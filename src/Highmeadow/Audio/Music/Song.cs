namespace Highmeadow.Audio.Music;

/// <summary>A note in a part, in beats from the start of the song.</summary>
public readonly record struct Ev(double Beat, double Len, double Pitch, float Vel, float Pan);

/// <summary>One player in the band: an instrument (or a drum kit), where it sits in the mix, and what it plays.</summary>
public sealed class Part
{
    public readonly string Name;
    public readonly Voice? Voice;
    public readonly Drums? Kit;
    public float Pan, Send = 0.25f, Gain = 1;
    /// <summary>Random timing looseness (seconds) and a constant lean behind the beat.</summary>
    public float Humanize = 0.006f, Late;
    public float VelJitter = 0.05f;
    /// <summary>A quieter repeat of every note this many beats later (the old consoles' echo trick).</summary>
    public double EchoBeats;
    public float EchoGain;
    public readonly List<Ev> Events = new();

    public Part(string name, Voice voice)
    {
        Name = name;
        Voice = voice;
    }

    public Part(string name, Drums kit)
    {
        Name = name;
        Kit = kit;
        Humanize = 0.004f;
    }

    public void Add(double beat, double len, double pitch, float vel, float pan = 0) =>
        Events.Add(new Ev(beat, len, pitch, Math.Clamp(vel, 0.05f, 1f), pan));

    public void Hit(Drum d, double beat, float vel, float pan = 0, double len = 0.25) =>
        Events.Add(new Ev(beat, len, (int)d, Math.Clamp(vel, 0.05f, 1f), pan));

    /// <summary>A timpani stroke tuned to a pitch (kept apart from the other drums by adding 1000).</summary>
    public void Timpani(double beat, int midi, float vel) => Events.Add(new Ev(beat, 1, 1000 + midi, Math.Clamp(vel, 0.05f, 1f), 0));

    /// <summary>Shortens any earlier note still sounding at <paramref name="beat"/>, so a new phrase can begin cleanly.</summary>
    public void CutAt(double beat)
    {
        for (int i = Events.Count - 1; i >= 0 && i >= Events.Count - 6; i--)
        {
            var e = Events[i];
            if (e.Beat < beat && e.Beat + e.Len > beat) Events[i] = e with { Len = Math.Max(0.1, beat - e.Beat - 0.02) };
        }
    }
}

/// <summary>
/// Turns beats into seconds: the tempo, a swing that pushes every other note late, and a
/// slowing down at the very end.
/// </summary>
public sealed class TimeMap
{
    readonly double[] _sec;
    readonly double _swing, _unit;

    /// <param name="bpm">Beats per minute.</param>
    /// <param name="beats">How long the song is.</param>
    /// <param name="slow">How much slower than the tempo each beat is played (1 = in tempo).</param>
    /// <param name="swing">Where the off-beat lands within its pair, 0.5 straight to 0.67 a full triplet swing.</param>
    /// <param name="unit">The length of a swung pair in beats: 1 swings eighths, 0.5 swings sixteenths.</param>
    public TimeMap(double bpm, double beats, Func<double, double> slow, double swing, double unit)
    {
        _swing = swing;
        _unit = unit;
        int steps = (int)Math.Ceiling(beats * 4) + 64;
        _sec = new double[steps + 1];
        double perStep = 60.0 / bpm / 4;
        for (int i = 0; i < steps; i++) _sec[i + 1] = _sec[i] + perStep * slow(i / 4.0);
    }

    public double Swung(double beat)
    {
        if (_swing <= 0.501) return beat;
        double cell = Math.Floor(beat / _unit) * _unit;
        double x = (beat - cell) / _unit;
        double y = x < 0.5 ? x * 2 * _swing : _swing + (x - 0.5) * 2 * (1 - _swing);
        return cell + y * _unit;
    }

    public double Seconds(double beat)
    {
        double b = Math.Max(0, Swung(beat)) * 4;
        int i = (int)b;
        if (i >= _sec.Length - 1) return _sec[^1] + (b - (_sec.Length - 1)) * (_sec[^1] - _sec[^2]);
        double f = b - i;
        return _sec[i] + (_sec[i + 1] - _sec[i]) * f;
    }
}

/// <summary>A composed song: its parts and its timing, ready to be played into a mix.</summary>
public sealed class Song
{
    public required TrackSpec Spec { get; init; }
    public required TimeMap Map { get; init; }
    public required double Beats { get; init; }
    public readonly List<Part> Parts = new();

    /// <summary>The chord chart: which chord sounds from which beat, for checking the melodies against.</summary>
    public readonly List<(double Beat, double Len, Chord Chord)> Chart = new();

    public Chord? ChordAt(double beat)
    {
        foreach (var (b, len, c) in Chart)
            if (beat >= b - 0.001 && beat < b + len - 0.001) return c;
        return null;
    }

    public double Seconds => Map.Seconds(Beats);

    /// <summary>Leading quiet before the first note, in seconds.</summary>
    public const double LeadIn = 0.3;

    /// <summary>Plays every part into a stereo mix and masters it; returns 16-bit stereo sound.</summary>
    public byte[] Render(Dictionary<string, double>? timings = null)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        float length = (float)(Seconds + LeadIn + 5.5);
        var mix = Mix.Rent(length);
        foreach (var p in Parts)
        {
            var rng = new Rng(StableHash(Spec.Name + p.Name));
            foreach (var e in p.Events)
            {
                double t0 = Map.Seconds(e.Beat) + LeadIn + p.Late + Gauss(ref rng) * p.Humanize;
                double t1 = Map.Seconds(e.Beat + e.Len) + LeadIn + p.Late;
                float vel = Math.Clamp(e.Vel * (1 + rng.White() * p.VelJitter), 0.03f, 1f);
                float pan = Math.Clamp(p.Pan + e.Pan, -1, 1);
                Play(mix, p, t0, t1, e, vel, pan, p.Gain, ref rng);
                if (p.EchoGain > 0)
                {
                    double d = Map.Seconds(e.Beat + p.EchoBeats) - Map.Seconds(e.Beat);
                    Play(mix, p, t0 + d, t1 + d, e, vel, -pan * 0.8f - 0.15f, p.Gain * p.EchoGain, ref rng);
                }
            }
            if (timings != null)
            {
                timings[p.Name] = clock.Elapsed.TotalMilliseconds;
                clock.Restart();
            }
        }
        var style = Spec.Style;
        var (wet, room, damp) = style switch
        {
            Style.Orchestral => (0.5f, 0.84f, 0.35f),
            // A great dark hall: long, soft and a little dull at the top.
            Style.Dark => (0.6f, 0.93f, 0.55f),
            Style.Chiptune => (0.16f, 0.35f, 0.55f),
            Style.Lofi => (0.3f, 0.55f, 0.6f),
            // A big, soft room for the quiet piano.
            Style.Calm => (0.42f, 0.9f, 0.5f),
            _ => (0.3f, 0.62f, 0.45f),
        };
        // The quiet piano sits a little lower, so its hammers never reach the limiter.
        Dsp.Master(mix, wet, room, damp, style == Style.Lofi, StableHash(Spec.Name), 0.05f, 1.2f, style == Style.Calm ? 0.14f : 0.17f, Dread.Has(Spec.Name) ? 62 : 32);
        if (timings != null) timings["master"] = clock.Elapsed.TotalMilliseconds;
        var pcm = Dsp.ToPcm(mix);
        Mix.Return(mix);
        return pcm;
    }

    static void Play(Mix mix, Part p, double t0, double t1, in Ev e, float vel, float pan, float amp, ref Rng rng)
    {
        if (p.Voice != null)
            p.Voice.Play(mix, new Hit(t0, Math.Max(0.03, t1 - t0), e.Pitch, vel, pan, p.Send, amp), ref rng);
        else if (e.Pitch >= 1000)
            p.Kit?.Play(mix, Drum.Timpani, t0, vel, pan, p.Send, e.Pitch - 1000, t1 - t0, amp, ref rng);
        else
            p.Kit?.Play(mix, (Drum)(int)e.Pitch, t0, vel, pan, p.Send, 45, t1 - t0, amp, ref rng);
    }

    static float Gauss(ref Rng r) => (r.White() + r.White() + r.White()) * 0.58f;

    /// <summary>A hash that stays the same from run to run (string.GetHashCode doesn't).</summary>
    public static int StableHash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) h = (h ^ c) * 16777619;
        return (int)(h & 0x7FFFFFFF);
    }
}
