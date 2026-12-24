using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

/// <summary>
/// Plays sound effects, the ambient loops, and the music. Music comes as whole tracks, picked
/// from the <see cref="Library"/> to suit the hour, season and weather, and composed in the
/// background while the previous one plays. Each track ends on its own, the valley is quiet for
/// ten seconds, and then a new one begins. In a castle or a crypt there's only the dark music made
/// for them (<see cref="Dread"/>): it's made ready while the farmer is still walking up to the
/// door, everything else fades as they go in, and it hardly ever stops. If the machine has no
/// audio device the game simply runs silently.
/// </summary>
public sealed class AudioManager
{
    /// <summary>Seconds of quiet between two tracks.</summary>
    public const float GapSeconds = 10f;

    /// <summary>Under old stone there's only a breath between two pieces.</summary>
    public const float DungeonGap = 2.5f;

    readonly Dictionary<string, SoundEffect> _sfx = new();
    readonly Dictionary<string, float[]> _raw = new();
    readonly Dictionary<string, SoundEffect> _hall = new();

    /// <summary>In a castle or a crypt: everything heard in the world rings round the stone halls.</summary>
    public bool Echo { get; set; }

    /// <summary>Sounds that are the game talking to the player, not things happening in the halls: never echoed.</summary>
    static readonly HashSet<string> Dry = new()
    {
        "menu", "select", "page", "blip", "coin", "xp", "levelup", "levelup5", "slicefall", "slicecatch", "slicespin", "sliceup", "shopgrew", "brand", "sprout", "perkgrow", "leafturn", "placegrow", "placebell", "placewater", "placeblow", "achieve", "fail", "craft", "nomana", "sleep", "morning",
        "wear", "ship", "build", "arrive", "teleport", "heartbreak", "heartmend", "rip", "stitch", "needle", "deathsting", "vhs", "heartbeat", "pickup", "place", "remove", "vs", "fight", "bookopen", "quill", "bookburn", "heartup", "chapter", "unwrap", "shutter",
        "lastblow", "bosscrack", "bossgather", "bossburst", "victory1", "victory2", "victory3", "letterfall", "bookmend", "papercut", "ribbon", "bookshut",
    };

    /// <summary>How many hall versions of sounds have been made (for the bot).</summary>
    public int HallSounds => _hall.Count;

    SoundEffect? Effect(string name)
    {
        if (!_sfx.TryGetValue(name, out var fx)) return null;
        if (!Echo || Dry.Contains(name) || !_raw.TryGetValue(name, out var raw)) return fx;
        if (!_hall.TryGetValue(name, out var wet)) _hall[name] = wet = Synth.ToEffect(Hall.Reverb(raw));
        return wet;
    }
    readonly Dictionary<string, SoundEffectInstance> _loops = new();
    readonly Dictionary<string, float> _loopVolume = new();
    readonly Dictionary<string, float> _loopTarget = new();
    readonly Dictionary<string, float> _asked = new();
    readonly Random _rng = new();
    bool _ok;

    // Music: the track playing now, and the next one being composed in the background.
    SoundEffect? _track;
    SoundEffectInstance? _trackInst;
    TrackSpec? _trackSpec;
    float _trackFade = 1;
    Task<(TrackSpec Spec, byte[] Pcm)>? _composing;
    TrackSpec? _readySpec;
    byte[]? _ready;
    readonly List<string> _recent = new();
    float _silence = 1.5f;
    bool _skipping;

    /// <summary>Which styles of music to play.</summary>
    public StylePick Style { get; set; }

    /// <summary>The track playing now, if any.</summary>
    public TrackSpec? NowPlaying => _trackInst != null ? _trackSpec : null;

    /// <summary>Play each song again when it ends, instead of moving on.</summary>
    public bool Repeat { get; set; }

    /// <summary>The player has paused the music.</summary>
    public bool Paused { get; private set; }

    /// <summary>A song the player picked from the list, still being composed.</summary>
    public TrackSpec? Wanted { get; private set; }

    /// <summary>How far into the song playing now, and how long it is, in seconds.</summary>
    public float TrackTime { get; private set; }
    public float TrackLength { get; private set; }

    Task<byte[]>? _wanted;
    // The dark piece kept ready for the castle or crypt the farmer is close to, or in.
    Task<(TrackSpec Spec, byte[] Pcm)>? _summoning;
    (TrackSpec Spec, byte[] Pcm)? _dread;
    // A song the player picked, waiting for them to come out into the light again.
    (TrackSpec Spec, byte[] Pcm)? _above;
    // Whether the song waiting to play, and the one playing, were picked by the player (they play
    // wherever you are, and come round again when Repeat is on).
    bool _readyChosen, _trackChosen;
    byte[]? _trackPcm;

    /// <summary>Plays a song from the list: it's composed now, then the song playing fades out and this one begins.</summary>
    public void PlaySong(TrackSpec spec)
    {
        Wanted = spec;
        _wanted = Task.Run(() => Composer.Compose(spec).Render());
    }

    /// <summary>Pauses the song playing, or carries on with it.</summary>
    public void TogglePause()
    {
        if (_trackInst == null) return;
        Paused = !Paused;
        if (Paused) _trackInst.Pause();
        else _trackInst.Resume();
    }

    /// <summary>In a castle or a crypt, where only their own music plays: a song picked from the list waits until the farmer is out again.</summary>
    public bool Below { get; private set; }

    /// <summary>The song waiting for that, if any.</summary>
    public TrackSpec? Waiting => _above?.Spec;

    /// <summary>For the self-play: whether there's anything to play sound on, and whether a dark piece lies ready for the ruin close by.</summary>
    public bool Works => _ok;
    public bool DreadReady => _dread != null;

    /// <summary>Goes up by one each time a track begins, so the game can show its name.</summary>
    public int TracksStarted { get; private set; }

    public bool Muted { get; private set; }
    public float MusicVolume { get; set; } = 0.55f;
    public float SfxVolume { get; set; } = 0.8f;
    /// <summary>Everything together.</summary>
    public float Master { get; set; } = 1f;
    /// <summary>The air: wind, rain, crickets, the halls of a ruin.</summary>
    public float AmbientVolume { get; set; } = 0.8f;
    /// <summary>Menu clicks and ticks.</summary>
    public float UiVolume { get; set; } = 0.8f;
    /// <summary>The window isn't in front and the player asked for quiet then.</summary>
    public bool Unfocused { get; set; }

    static readonly HashSet<string> UiSounds = new() { "menu", "select", "tab", "click", "page", "open", "close", "packopen", "packshut", "chestopen", "chestshut", "signdown", "signup", "signturn", "signtick", "signpick", "boarddown", "boardup", "tomefall", "tomepage", "tomepage2", "tomepages", "tomeaway", "tomeink", "boardclack", "boardsfall", "boardsroll", "lineslip" };

    /// <summary>Why sound is off, if it is: shown in the settings.</summary>
    public string? Problem { get; private set; }

    // The sounds are worked out on another thread while the game loads, then handed to the
    // sound device on the main thread by Pump.
    Task<(Dictionary<string, float[]> Effects, (string Name, float[] Data, float Gain)[] Loops)>? _prep;

    public void Init(bool silent)
    {
        if (silent) return;
        // The first track starts composing now, so it is ready by the time the title appears.
        StartComposing(new MusicContext(true, 9, Season.Spring, false, false, false));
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
                ("secondfiddle", HeartSounds.SecondFiddle(), 1f),
                ("candles", NatureSounds.CandleLoop(), 0.9f),
                ("castleair", DarkSounds.CastleLoop(), 0.9f),
                ("cryptair", DarkSounds.CryptLoop(), 0.9f),
                ("bossfight", BossSounds.FightLoop(), 1f),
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
                else
                {
                    _sfx[name] = Synth.ToEffect(data);
                    _raw[name] = data;
                }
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

    /// <summary>For test runs: everything is played, and nothing is heard.</summary>
    public bool Hushed { get; set; }

    /// <summary>The instruments people play themselves.</summary>
    public Band Band { get; } = new();

    /// <summary>A note on one of them, as loud as other sounds. Returns what to stop it by.</summary>
    public int NoteOn(Core.Instrument i, int midi, float volume, float pan = 0) => !_ok || Muted ? 0 : Band.On(i, midi, volume * SfxVolume, pan);

    readonly Dictionary<string, Task<float[]>> _making = new();
    readonly List<(string Name, float Volume, float Pan)> _whenMade = new();

    /// <summary>Has a big sound made on another thread that's seldom wanted (see <see cref="PlayMade"/>).</summary>
    public void GetReady(string name, Func<float[]> make)
    {
        if (!_sfx.ContainsKey(name) && !_making.ContainsKey(name)) _making[name] = Task.Run(make);
    }

    /// <summary>Plays such a sound, as soon as it's there.</summary>
    public void PlayMade(string name, Func<float[]> make, float volume, float pan = 0)
    {
        GetReady(name, make);
        if (_ok) _whenMade.Add((name, volume, pan));
    }

    /// <summary>Whether a sound is there to be played.</summary>
    public bool Has(string name) => _sfx.ContainsKey(name);

    void UpdateMade()
    {
        foreach (var (name, task) in _making.ToList())
        {
            if (!task.IsCompleted) continue;
            _making.Remove(name);
            if (task.IsCompletedSuccessfully) { _sfx[name] = Synth.ToEffect(task.Result); _raw[name] = task.Result; }
        }
        foreach (var w in _whenMade.ToList())
            if (_sfx.ContainsKey(w.Name)) { _whenMade.Remove(w); PlayAt(w.Name, w.Volume, 0, w.Pan); }
            else if (!_making.ContainsKey(w.Name)) _whenMade.Remove(w);
    }

    /// <summary>Plays a sound at a set pitch (-1 is an octave down, 1 an octave up) and pan (-1 left, 1 right).</summary>
    public void PlayAt(string name, float volume, float pitch, float pan = 0)
    {
        if (!_ok || Muted || Effect(name) is not { } fx) return;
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
        if (!_ok || Muted || Effect(name) is not { } fx) return;
        float pitch = pitchJitter > 0 ? ((float)_rng.NextDouble() * 2 - 1) * pitchJitter : 0;
        try
        {
            fx.Play(Math.Clamp(volume * (UiSounds.Contains(name) ? UiVolume : SfxVolume), 0, 1), pitch, 0);
        }
        catch (InstancePlayLimitException)
        {
            // Too many sounds at once; skipping one is fine.
        }
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        ApplyMaster();
    }

    void ApplyMaster()
    {
        if (_ok) SoundEffect.MasterVolume = Muted || Unfocused || Hushed ? 0 : Math.Clamp(Master, 0, 1);
    }

    /// <summary>
    /// Asks for an ambient loop at a volume for this frame. Loops nobody asks for fade away,
    /// so call this every frame before <see cref="Update"/> for each loop that should be heard.
    /// </summary>
    public void Loop(string name, float volume)
    {
        if (volume > 0) _asked[name] = Math.Max(volume, _asked.GetValueOrDefault(name));
    }

    /// <summary>
    /// Call every frame with what should be heard right now. <paramref name="music"/> describes
    /// the moment for choosing tracks; null fades the music away (asleep, or leaving).
    /// </summary>
    public void Update(float dt, MusicContext? music, bool rain, bool wind, bool crickets, float musicDuck = 1f)
    {
        if (!_ok)
        {
            _asked.Clear();
            return;
        }
        ApplyMaster();
        Band.Update(dt);
        UpdateMade();
        UpdateMusic(dt, music, musicDuck);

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
            inst.Volume = Math.Clamp(cur * AmbientVolume, 0, 1);
            if (cur > 0.001f && inst.State == SoundState.Paused) inst.Resume();
            else if (cur > 0.001f && inst.State == SoundState.Stopped) inst.Play();
            else if (cur <= 0.001f && inst.State == SoundState.Playing) inst.Pause();
        }
    }

    /// <summary>Fades out the track playing now and moves on to the next one soon after.</summary>
    public void Skip()
    {
        if (_trackInst != null) _skipping = true;
        else _silence = Math.Min(_silence, 0.5f);
    }

    void StartComposing(MusicContext ctx)
    {
        var spec = Library.Pick(ctx, Style, _recent, _rng);
        _composing = Task.Run(() => (spec, Composer.Compose(spec).Render()));
    }

    /// <summary>
    /// The music of the castles and crypts: a piece is made as soon as one is close by, and the next while one plays.
    /// Going in, whatever was playing makes way for it, a song the player picked too; that one waits, and comes back when they do.
    /// </summary>
    void UpdateDread(MusicContext? ctx)
    {
        if (_summoning is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully) _dread = done.Result;
            else Log("Couldn't compose a track: " + done.Exception?.GetBaseException());
            _summoning = null;
        }
        if (ctx == null) return;
        var below = ctx.Dungeon ? ctx : ctx.Ahead is { Dungeon: true } near ? near : null;
        if (_dread is { } kept && below != null && Library.Score(kept.Spec, below) <= 0) _dread = null;
        if (below != null && _dread == null && _summoning == null)
        {
            var spec = Library.Pick(below, Style, _recent, _rng);
            _summoning = Task.Run(() => (spec, Composer.Compose(spec).Render()));
        }

        if (ctx.Dungeon && !Below)
        {
            Below = true;
            _silence = Math.Min(_silence, 0.6f);
            if (_ready != null && _readyChosen && !_readySpec!.Moods.HasFlag(Moods.Dungeon)) _above = (_readySpec, _ready);
            else if (_trackInst != null && _trackChosen && _trackPcm != null && !_trackSpec!.Moods.HasFlag(Moods.Dungeon)) _above = (_trackSpec, _trackPcm);
            _ready = null;
            _readySpec = null;
            _readyChosen = false;
        }
        else if (!ctx.Dungeon && Below)
        {
            Below = false;
            _silence = Math.Min(_silence, 3);
            if (_above is { } song)
            {
                (_readySpec, _ready) = song;
                _readyChosen = true;
                _above = null;
            }
        }
        if (Below && _ready == null && _dread is { } dark)
        {
            (_readySpec, _ready) = dark;
            _dread = null;
        }
        // Out from under the stone, or into the other kind of ruin, a piece of the wrong place fades quickly.
        if (_trackInst != null && _trackSpec != null && (Below ? Library.Score(_trackSpec, ctx) <= 0 && !(_trackChosen && _trackSpec.Moods.HasFlag(Moods.Dungeon))
                : _trackSpec.Moods.HasFlag(Moods.Dungeon) && !_trackChosen)) _skipping = true;
    }

    // What was going on when the music was last chosen; what's going on now instead, and for how long; and the piece for it.
    string? _setting, _turning;
    float _turningT;
    (string Setting, TrackSpec Spec, byte[] Pcm)? _cue;
    Task<(string, TrackSpec, byte[])>? _cueing;

    /// <summary>What the music has been chosen for (for the self-play).</summary>
    public string? Setting => _setting;

    /// <summary>
    /// The music goes with what's going on. When that changes (it begins to rain, somebody comes along for a walk, a village is
    /// in sight, night falls), a piece for it is made, and once that's there, the one that's playing fades out for it. Company
    /// and the weather are followed at once; places only when the farmer stays a while, and not before a piece has had its time.
    /// A song the player has picked is left alone.
    /// </summary>
    void UpdateSetting(float dt, MusicContext? ctx)
    {
        const float Patience = 9, Hearing = 45;
        if (_cueing is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully) _cue = done.Result;
            else Log("Couldn't compose a track: " + done.Exception?.GetBaseException());
            _cueing = null;
        }
        if (ctx == null || ctx.Dungeon || Below)
        {
            (_setting, _turning) = (null, null);
            return;
        }
        string now = ctx.Setting;
        _setting ??= now;
        // (An outing that's about to begin: its tune can be made while they're still talking about it.)
        var soon = ctx.Ahead is { Dungeon: false } next ? next : null;
        if (now == _setting)
        {
            _turning = null;
            if (soon != null && soon.Setting != _setting) MakeCue(soon);
            return;
        }
        if (_turning != now) (_turning, _turningT) = (now, 0);
        _turningT += dt;
        bool quick = ctx.Pressing || _setting.StartsWith("trip") || _setting.StartsWith("with");
        if (_turningT < (quick ? 1 : Patience) || !quick && _trackInst != null && TrackTime < Hearing) return;
        if (_trackInst != null && _trackChosen || _readyChosen)
        {
            _setting = now;
            return;
        }
        if (_cue is not { } cue || cue.Setting != now)
        {
            MakeCue(ctx);
            return;
        }
        (_setting, _turning, _cue) = (now, null, null);
        (_readySpec, _ready) = (cue.Spec, cue.Pcm);
        if (_trackInst != null) (_skipping, _cued) = (true, true);
        else _silence = Math.Min(_silence, 0.4f);
    }

    /// <summary>The piece that's playing makes way for one that fits what's going on now.</summary>
    bool _cued;

    void MakeCue(MusicContext ctx)
    {
        if (_cueing != null || _cue?.Setting == ctx.Setting) return;
        string setting = ctx.Setting;
        var spec = Library.Pick(ctx, Style, _recent, _rng);
        _cueing = Task.Run(() => (setting, spec, Composer.Compose(spec).Render()));
    }

    void UpdateMusic(float dt, MusicContext? ctx, float duck)
    {
        UpdateDread(ctx);
        UpdateSetting(dt, ctx);
        // A song picked from the list takes the place of whatever was going to play next, and the one playing now fades out for it.
        if (_wanted is { IsCompleted: true } want)
        {
            if (want.IsCompletedSuccessfully && Wanted != null && Below && !Wanted.Moods.HasFlag(Moods.Dungeon)) _above = (Wanted, want.Result);
            else if (want.IsCompletedSuccessfully && Wanted != null)
            {
                _ready = want.Result;
                _readySpec = Wanted;
                _readyChosen = true;
                if (_trackInst != null) _skipping = true;
                else _silence = 0;
            }
            else Log("Couldn't compose a track: " + want.Exception?.GetBaseException());
            _wanted = null;
            Wanted = null;
        }
        if (_composing is { IsCompleted: true } done)
        {
            if (!done.IsCompletedSuccessfully) Log("Couldn't compose a track: " + done.Exception?.GetBaseException());
            else if (_ready == null && !_readyChosen && !Below) (_readySpec, _ready) = done.Result;
            _composing = null;
        }
        // A track composed for the morning is thrown away if night has fallen (or the style changed) before it played.
        if (_ready != null && ctx != null && !_readyChosen && !Library.Suits(_readySpec!, ctx, Style))
        {
            _ready = null;
            _readySpec = null;
        }
        if (_composing == null && _cueing == null && _ready == null && ctx != null && !Below && _turning == null) StartComposing(ctx);

        if (_trackInst != null)
        {
            // A track plays to its own end. Going to sleep, leaving the game or skipping fades it early.
            bool fading = ctx == null || _skipping;
            _trackFade = fading ? Math.Max(0, _trackFade - dt * (_skipping ? 0.9f : 0.4f)) : Math.Min(1, _trackFade + dt * 0.5f);
            _trackInst.Volume = Math.Clamp(MusicVolume * duck * _trackFade, 0, 1);
            if (_trackInst.State == SoundState.Playing) TrackTime = Math.Min(TrackLength, TrackTime + dt);
            if (_trackInst.State == SoundState.Stopped || _trackFade <= 0)
            {
                bool ended = _trackInst.State == SoundState.Stopped && !_skipping && ctx != null;
                _trackInst.Dispose();
                _track?.Dispose();
                _trackInst = null;
                _track = null;
                Paused = false;
                _silence = _readyChosen || Below && _skipping || _cued ? 0.25f : _skipping ? 1f : Below ? DungeonGap : GapSeconds;
                _skipping = _cued = false;
                // On repeat, the song comes round again after a breath.
                if (ended && Repeat && _trackPcm != null && !_readyChosen)
                {
                    _ready = _trackPcm;
                    _readySpec = _trackSpec;
                    _readyChosen = true;
                    _silence = 1.2f;
                }
            }
            return;
        }

        _silence -= dt;
        if (_silence > 0 || ctx == null || _ready == null) return;
        try
        {
            _track = Dsp.ToEffect(_ready);
            _trackInst = _track.CreateInstance();
            _trackInst.Volume = Math.Clamp(MusicVolume * duck, 0, 1);
            _trackInst.Play();
            _trackFade = 1;
            _trackSpec = _readySpec;
            _trackPcm = _ready;
            _trackChosen = _readyChosen;
            TrackTime = 0;
            TrackLength = _ready.Length / (4f * Dsp.Rate);
            Paused = false;
            _recent.Add(_readySpec!.Name);
            if (_recent.Count > 30) _recent.RemoveAt(0);
            TracksStarted++;
        }
        catch (Exception e) when (e is InvalidOperationException or InstancePlayLimitException or ArgumentException)
        {
            Log("Couldn't play a track: " + e.Message);
            _silence = GapSeconds;
        }
        _ready = null;
        _readySpec = null;
        _readyChosen = false;
    }
}
