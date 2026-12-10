using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

public enum MusicMood { None, Day, Night }

/// <summary>
/// Plays sound effects, the ambient loops, and the music. Music comes as whole tracks: each one
/// fades away at its end, the valley is quiet for ten seconds, and then a new track begins.
/// If the machine has no audio device the game simply runs silently.
/// </summary>
public sealed class AudioManager
{
    /// <summary>Seconds of quiet between two tracks.</summary>
    public const float GapSeconds = 10f;

    readonly Dictionary<string, SoundEffect> _sfx = new();
    readonly Dictionary<string, SoundEffectInstance> _loops = new();
    readonly Dictionary<string, float> _loopVolume = new();
    readonly Dictionary<string, float> _loopTarget = new();
    readonly Dictionary<string, float> _asked = new();
    readonly Random _rng = new();
    bool _ok;

    // Music: the track playing now, and the next one being composed in the background.
    SoundEffect? _track;
    SoundEffectInstance? _trackInst;
    float _trackFade = 1;
    Task<float[]>? _composing;
    bool _composingNight;
    float[]? _ready;
    bool _readyNight;
    int _trackNo;
    readonly int _seedBase = Environment.TickCount & 0xFFFF;
    float _silence = 1.5f;

    public bool Muted { get; private set; }
    public float MusicVolume { get; set; } = 0.55f;
    public float SfxVolume { get; set; } = 0.8f;

    /// <summary>Why sound is off, if it is: shown in the settings.</summary>
    public string? Problem { get; private set; }

    // The sounds are worked out on another thread while the game loads, then handed to the
    // sound device on the main thread by Pump.
    Task<(Dictionary<string, float[]> Effects, (string Name, float[] Data, float Gain)[] Loops)>? _prep;

    public void Init(bool silent)
    {
        if (silent) return;
        _prep = Task.Run(() =>
        {
            var effects = SoundBank.Effects();
            var loops = new (string, float[], float)[]
            {
                ("rain", NatureSounds.RainLoop(), 0.8f),
                ("roofrain", NatureSounds.RoofRainLoop(), 0.8f),
                ("water", NatureSounds.WaterLoop(), 0.8f),
                ("leaves", NatureSounds.LeavesLoop(), 0.8f),
                ("sprinkler", NatureSounds.SprinklerLoop(), 0.7f),
                ("wind", SoundBank.WindLoop(), 1f),
                ("crickets", SoundBank.CricketLoop(), 1f),
            };
            return (effects, loops);
        });
    }

    Queue<(string Name, float[] Data, float Gain, bool Loop)>? _todo;

    /// <summary>
    /// Call every frame: once the sounds are made, hands them to the sound device a few at a time,
    /// so the loading screen keeps moving.
    /// </summary>
    public void Pump()
    {
        if (_prep is { IsCompleted: true } prep)
        {
            _prep = null;
            if (!prep.IsCompletedSuccessfully)
            {
                Problem = "The sounds couldn't be made.";
                Log("Couldn't make the sounds: " + prep.Exception?.GetBaseException());
                return;
            }
            var (effects, loops) = prep.Result;
            _todo = new();
            foreach (var (name, data) in effects) _todo.Enqueue((name, data, 1, false));
            foreach (var (name, data, gain) in loops) _todo.Enqueue((name, data, gain, true));
        }
        if (_todo == null) return;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            while (_todo.Count > 0 && clock.Elapsed.TotalMilliseconds < 6)
            {
                var (name, data, gain, loop) = _todo.Dequeue();
                if (loop) AddLoop(name, data, gain);
                else _sfx[name] = Synth.ToEffect(data);
            }
            if (_todo.Count > 0) return;
            _todo = null;
            SoundEffect.MasterVolume = Muted ? 0 : 1;
            _ok = true;
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or DllNotFoundException
                                       or TypeInitializationException or EntryPointNotFoundException)
        {
            Problem = "No sound device was found.";
            Log("Audio unavailable: " + e);
            _todo = null;
            _ok = false;
        }
    }

    static void Log(string text)
    {
        Console.WriteLine(text);
        try
        {
            var dir = Core.SaveSystem.AppDir;
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "audio.log"), $"{DateTime.Now:u} {text}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nowhere to write the note; the console has it.
        }
    }

    void AddLoop(string name, float[] data, float gain)
    {
        var inst = Synth.ToEffect(data, gain).CreateInstance();
        inst.IsLooped = true;
        inst.Volume = 0;
        _loops[name] = inst;
        _loopVolume[name] = 0;
        _loopTarget[name] = 0;
    }

    /// <summary>Plays a sound at a set pitch (-1 is an octave down, 1 an octave up) and pan (-1 left, 1 right).</summary>
    public void PlayAt(string name, float volume, float pitch, float pan = 0)
    {
        if (!_ok || Muted || !_sfx.TryGetValue(name, out var fx)) return;
        try
        {
            fx.Play(Math.Clamp(volume * SfxVolume, 0, 1), Math.Clamp(pitch, -1, 1), Math.Clamp(pan, -1, 1));
        }
        catch (InstancePlayLimitException)
        {
        }
    }

    public void Play(string name, float volume = 1f, float pitchJitter = 0f)
    {
        if (!_ok || Muted || !_sfx.TryGetValue(name, out var fx)) return;
        float pitch = pitchJitter > 0 ? ((float)_rng.NextDouble() * 2 - 1) * pitchJitter : 0;
        try
        {
            fx.Play(Math.Clamp(volume * SfxVolume, 0, 1), pitch, 0);
        }
        catch (InstancePlayLimitException)
        {
            // Too many sounds at once; skipping one is fine.
        }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        if (_ok) SoundEffect.MasterVolume = Muted ? 0 : 1;
    }

    /// <summary>
    /// Asks for an ambient loop at a volume for this frame. Loops nobody asks for fade away,
    /// so call this every frame before <see cref="Update"/> for each loop that should be heard.
    /// </summary>
    public void Loop(string name, float volume)
    {
        if (volume > 0) _asked[name] = Math.Max(volume, _asked.GetValueOrDefault(name));
    }

    /// <summary>Call every frame with what should be heard right now.</summary>
    public void Update(float dt, MusicMood mood, bool rain, bool wind, bool crickets, float musicDuck = 1f)
    {
        if (!_ok)
        {
            _asked.Clear();
            return;
        }
        UpdateMusic(dt, mood, musicDuck);

        if (rain) Loop("rain", 0.35f);
        if (wind) Loop("wind", 0.3f);
        if (crickets) Loop("crickets", 0.18f);
        foreach (var name in _loops.Keys) _loopTarget[name] = _asked.GetValueOrDefault(name);
        _asked.Clear();

        foreach (var (name, inst) in _loops)
        {
            float target = _loopTarget[name];
            float cur = _loopVolume[name];
            cur = cur < target ? Math.Min(target, cur + dt * 0.6f) : Math.Max(target, cur - dt * 0.6f);
            _loopVolume[name] = cur;
            inst.Volume = Math.Clamp(cur, 0, 1);
            if (cur > 0.001f && inst.State == SoundState.Paused) inst.Resume();
            else if (cur > 0.001f && inst.State == SoundState.Stopped) inst.Play();
            else if (cur <= 0.001f && inst.State == SoundState.Playing) inst.Pause();
        }
    }

    void UpdateMusic(float dt, MusicMood mood, float duck)
    {
        bool night = mood == MusicMood.Night;

        // Keep the next track composing for the time of day it will play in.
        if (_composing is { IsCompleted: true })
        {
            if (_composing.IsCompletedSuccessfully)
            {
                _ready = _composing.Result;
                _readyNight = _composingNight;
            }
            else Log("Couldn't compose a track: " + _composing.Exception?.GetBaseException().Message);
            _composing = null;
        }
        if (_composing == null && mood != MusicMood.None && (_ready == null || _readyNight != night))
        {
            _composingNight = night;
            int seed = _seedBase + _trackNo++ * 7919;
            _composing = Task.Run(() => DarkMusic.Compose(night, seed));
        }

        if (_trackInst != null)
        {
            // A track plays to its own end. Going to sleep or leaving the game fades it early.
            _trackFade = mood == MusicMood.None ? Math.Max(0, _trackFade - dt * 0.4f) : Math.Min(1, _trackFade + dt * 0.5f);
            _trackInst.Volume = Math.Clamp(MusicVolume * duck * _trackFade, 0, 1);
            if (_trackInst.State == SoundState.Stopped || _trackFade <= 0)
            {
                _trackInst.Dispose();
                _track?.Dispose();
                _trackInst = null;
                _track = null;
                _silence = GapSeconds;
            }
            return;
        }

        _silence -= dt;
        if (_silence > 0 || mood == MusicMood.None || _ready == null || _readyNight != night) return;
        try
        {
            _track = Synth.ToEffect(_ready);
            _trackInst = _track.CreateInstance();
            _trackInst.Volume = Math.Clamp(MusicVolume * duck, 0, 1);
            _trackInst.Play();
            _trackFade = 1;
        }
        catch (Exception e) when (e is InvalidOperationException or InstancePlayLimitException or ArgumentException)
        {
            Log("Couldn't play a track: " + e.Message);
            _silence = GapSeconds;
        }
        _ready = null;
    }
}
