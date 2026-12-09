using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

public enum MusicMood { None, Day, Night }

/// <summary>
/// Plays sound effects and cross-fades the music and ambient loops.
/// If the machine has no audio device the game simply runs silently.
/// </summary>
public sealed class AudioManager
{
    readonly Dictionary<string, SoundEffect> _sfx = new();
    readonly Dictionary<string, SoundEffectInstance> _loops = new();
    readonly Dictionary<string, float> _loopVolume = new();
    readonly Dictionary<string, float> _loopTarget = new();
    readonly Random _rng = new();
    Task<(float[] Day, float[] Night)>? _musicTask;
    bool _ok;

    public bool Muted { get; private set; }
    public float MusicVolume { get; set; } = 0.55f;
    public float SfxVolume { get; set; } = 0.8f;

    public void Init(bool silent)
    {
        if (silent) return;
        try
        {
            foreach (var (name, data) in SoundBank.Effects()) _sfx[name] = Synth.ToEffect(data);
            AddLoop("rain", SoundBank.RainLoop(), 0.9f);
            AddLoop("wind", SoundBank.WindLoop(), 1f);
            AddLoop("crickets", SoundBank.CricketLoop(), 1f);
            _ok = true;
            // Music takes a moment to compose, so it is written in the background.
            _musicTask = Task.Run(() => (MusicGen.Generate(false, 11), MusicGen.Generate(true, 23)));
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or DllNotFoundException or TypeInitializationException)
        {
            Console.WriteLine("Audio unavailable: " + e.Message);
            _ok = false;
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

    /// <summary>Call every frame with what should be heard right now.</summary>
    public void Update(float dt, MusicMood mood, bool rain, bool wind, bool crickets, float musicDuck = 1f)
    {
        if (!_ok) return;

        if (_musicTask is { IsCompleted: true })
        {
            if (_musicTask.IsCompletedSuccessfully)
            {
                var (day, night) = _musicTask.Result;
                AddLoop("day", day, 1f);
                AddLoop("night", night, 1f);
            }
            _musicTask = null;
        }

        SetTarget("day", mood == MusicMood.Day ? MusicVolume * musicDuck : 0);
        SetTarget("night", mood == MusicMood.Night ? MusicVolume * 0.9f * musicDuck : 0);
        SetTarget("rain", rain ? 0.35f : 0);
        SetTarget("wind", wind ? 0.3f : 0);
        SetTarget("crickets", crickets ? 0.18f : 0);

        foreach (var (name, inst) in _loops)
        {
            float target = _loopTarget[name];
            float cur = _loopVolume[name];
            float speed = name is "day" or "night" ? 0.35f : 0.6f;
            cur = cur < target ? Math.Min(target, cur + dt * speed) : Math.Max(target, cur - dt * speed);
            _loopVolume[name] = cur;
            inst.Volume = Math.Clamp(cur, 0, 1);
            if (cur > 0.001f && inst.State == SoundState.Paused) inst.Resume();
            else if (cur > 0.001f && inst.State == SoundState.Stopped) inst.Play();
            else if (cur <= 0.001f && inst.State == SoundState.Playing) inst.Pause();
        }
    }

    void SetTarget(string name, float v)
    {
        if (_loopTarget.ContainsKey(name)) _loopTarget[name] = v;
    }
}
