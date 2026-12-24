using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

/// <summary>
/// The instruments people play themselves, a note at a time. What one sounds like is made the first time somebody takes it
/// up, on another thread; a note of a flute or a fiddle goes on until its key is let go, and one of a harp fades by itself.
/// </summary>
public sealed class Band
{
    /// <summary>A sample every so many half steps: those between are the nearest one, a little faster or slower.</summary>
    const int Apart = 3;
    const float HeldFor = 4.5f, RingsFor = 2.6f;

    readonly Dictionary<string, Task<(int Midi, float[] Data)[]>> _made = new();
    readonly Dictionary<string, SortedList<int, SoundEffect>> _ready = new();
    readonly List<Tone> _notes = new();
    int _next;

    sealed class Tone
    {
        public required SoundEffectInstance Inst;
        public required float Loud;
        public int Id;
        public float Left = 1, Falls;   // 1 while it's held; how fast it goes once it isn't
        public bool Holds;
        public float For = float.MaxValue;   // seconds until it lets go by itself
    }

    static (int Low, int High) RangeOf(Instrument i) => (i.Root - 12 * Minstrel.Shift, i.Root + 12 * Minstrel.Shift + Minstrel.Steps(Minstrel.Keys));

    /// <summary>Somebody's about to play it.</summary>
    public void TakeUp(Instrument i)
    {
        if (_made.ContainsKey(i.Id)) return;
        _made[i.Id] = Task.Run(() =>
        {
            var (low, high) = RangeOf(i);
            var notes = new List<int>();
            for (int m = low; m < high + Apart; m += Apart) notes.Add(m);
            return notes.Select(m => (m, Note(i, m))).ToArray();
        });
    }

    public bool Ready(Instrument i) => _made.TryGetValue(i.Id, out var task) && task.IsCompletedSuccessfully && _ready.TryGetValue(i.Id, out var all) && all.Count == task.Result.Length;

    /// <summary>How many notes sound now.</summary>
    public int Sounding => _notes.Count;

    /// <summary>One note of an instrument, as samples.</summary>
    public static float[] Note(Instrument i, int midi)
    {
        float seconds = i.Holds ? HeldFor : RingsFor;
        if (i.Voice == "drum") return Thump(midi);
        var mix = new Mix(seconds);
        var rng = new Rng(midi * 7 + 3);
        Composer.MakeVoice(i.Voice).Play(mix, new Hit(0.002, i.Holds ? seconds : seconds * 0.8, midi, 0.8f, 0, 0), ref rng);
        var b = Synth.Buffer(seconds);
        for (int k = 0; k < b.Length; k++)
        {
            double from = k * (double)Dsp.Rate / Synth.Rate;
            int a = (int)from;
            if (a + 1 >= mix.Length) break;
            float f = (float)(from - a);
            b[k] = (mix.L[a] + mix.R[a]) * 0.5f * (1 - f) + (mix.L[a + 1] + mix.R[a + 1]) * 0.5f * f;
        }
        Synth.Reverb(b, 0.12f);
        int fade = (int)(0.3f * Synth.Rate);
        for (int k = 0; k < fade; k++) b[^(k + 1)] *= k / (float)fade;
        // (A bow or a breath goes on and on: as loud at its loudest as a string, it would drown it.)
        Synth.Normalize(b, i.Holds ? 0.34f : 0.85f);
        return b;
    }

    /// <summary>A hand drum with a note to it: the palm in the middle, or, higher up, the fingers at the rim.</summary>
    static float[] Thump(int midi)
    {
        var b = Synth.Buffer(0.9f);
        float f = Synth.Midi(midi), high = Math.Clamp((midi - 40) / 40f, 0, 1);
        Synth.Tone(b, 0, 0.8f, f * 1.5f, f, 0.8f, attack: 0.001f, decay: 7 + high * 6);
        Synth.Tone(b, 0, 0.3f, f * 2.4f, f * 2.3f, 0.28f, Synth.Wave.Triangle, attack: 0.001f, decay: 22);
        Synth.Noise(b, 0, 0.05f, 0.3f + 0.4f * high, 1200 + 3200 * high, 500 + 900 * high, decay: 70, seed: midi);
        Synth.Reverb(b, 0.14f);
        Synth.Normalize(b, 0.8f);
        return b;
    }

    /// <summary>Starts a note. Returns what to stop it by, or 0 if there's nothing to hear.</summary>
    public int On(Instrument i, int midi, float loud, float pan)
    {
        TakeUp(i);
        if (loud < 0.01f || !Ready(i)) return 0;
        var all = _ready[i.Id];
        int near = all.Keys.MinBy(k => Math.Abs(k - midi));
        try
        {
            if (_notes.Count >= 24) End(_notes[0]);
            var inst = all[near].CreateInstance();
            inst.Volume = Math.Clamp(loud, 0, 1);
            inst.Pitch = Math.Clamp((midi - near) / 12f, -1, 1);
            inst.Pan = Math.Clamp(pan, -1, 1);
            inst.Play();
            var n = new Tone { Inst = inst, Loud = loud, Id = ++_next, Holds = i.Holds };
            _notes.Add(n);
            return n.Id;
        }
        catch (InstancePlayLimitException)
        {
            return 0;
        }
    }

    /// <summary>The key is let go. (Strings and bells take no notice.)</summary>
    public void Off(int id)
    {
        if (_notes.Find(n => n.Id == id) is { Holds: true } note) note.Falls = 9;
    }

    /// <summary>Lets a note go in so many seconds.</summary>
    public void OffIn(int id, float seconds)
    {
        if (_notes.Find(n => n.Id == id) is { } note) note.For = seconds;
    }

    /// <summary>The instrument is put away, or the next note comes on the same breath.</summary>
    public void Hush(int id)
    {
        if (_notes.Find(n => n.Id == id) is { } note) note.Falls = Math.Max(note.Falls, 16);
    }

    void End(Tone n)
    {
        n.Inst.Stop();
        n.Inst.Dispose();
        _notes.Remove(n);
    }

    public void Update(float dt)
    {
        foreach (var (id, task) in _made)
        {
            if (!task.IsCompletedSuccessfully) continue;
            if (!_ready.TryGetValue(id, out var all)) _ready[id] = all = new();
            if (all.Count == task.Result.Length) continue;
            // (Three a frame: nobody notices.)
            foreach (var (midi, data) in task.Result.Skip(all.Count).Take(3).ToList()) all[midi] = Synth.ToEffect(data);
        }
        for (int i = _notes.Count - 1; i >= 0; i--)
        {
            var n = _notes[i];
            if ((n.For -= dt) <= 0 && n.Falls <= 0 && n.Holds) n.Falls = 9;
            if (n.Falls > 0)
            {
                n.Left = Math.Max(0, n.Left - n.Falls * dt);
                n.Inst.Volume = Math.Clamp(n.Loud * n.Left * n.Left, 0, 1);
            }
            if (n.Left <= 0 || n.Inst.State == SoundState.Stopped) End(n);
        }
    }
}
