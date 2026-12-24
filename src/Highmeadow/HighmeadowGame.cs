using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Engine;
using Highmeadow.Net;
using Highmeadow.Play;
using Highmeadow.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow;

/// <summary>
/// The game window. Everything is drawn into an off-screen image of game pixels, which is then
/// scaled up by a whole number to fill the screen with crisp pixels. The size of the image follows
/// the window and the zoom setting, so the game always fills the screen with no black bars.
/// </summary>
public sealed partial class HighmeadowGame : Game
{
    /// <summary>The view used for screenshots and the app icon.</summary>
    const int FixedW = 480, FixedH = 270;

    /// <summary>Allowed view heights in game pixels: zooming stops before the world gets too small or too big.</summary>
    const int MinViewH = 270, MaxViewH = 600;

    /// <summary>"Auto" zoom picks the biggest pixels that still show at least this much of the valley.</summary>
    const int AutoViewH = 400;

    /// <summary>Size of the view in game pixels. Changes with the window and the zoom.</summary>
    public static int ViewW { get; private set; } = FixedW;
    public static int ViewH { get; private set; } = FixedH;

    /// <summary>Screen pixels per game pixel.</summary>
    public static int Scale { get; private set; } = 3;

    readonly GraphicsDeviceManager _gdm;
    readonly DevOptions _dev;
    readonly bool _fixedView;
    RenderTarget2D _view = null!;
    Rectangle _dest;
    int _frame;
    IScene _scene = null!;
    IScene? _pointerScene;
    bool _pointerActive;
    IScene? _nextScene;
    bool _resized;

    public SpriteBatch Batch { get; private set; } = null!;
    public Input Input { get; } = new();
    public AudioManager Audio { get; } = new();
    public DevOptions Dev => _dev;
    public float Time { get; private set; }
    public Settings Settings { get; }
    public Updater Updater { get; } = new();

    /// <summary>Friends on the meadow post: who's online, requests, private messages.</summary>
    public FriendsService Friends { get; private set; } = null!;

    /// <summary>The multiplayer connection, while playing together (closed when the game quits).</summary>
    public Highmeadow.Net.NetSession? Net { get; set; }

    protected override void OnExiting(object sender, Microsoft.Xna.Framework.ExitingEventArgs args)
    {
        Net?.Dispose();
        Net = null;
        Pads.Still();
        base.OnExiting(sender, args);
    }

    /// <summary>Set by a scene while a text field has focus, so typing doesn't trigger shortcuts like M for mute.</summary>
    public bool Typing { get; set; }

    /// <summary>The off-screen image the scenes draw into. Scenes that switch render targets switch back to this.</summary>
    public RenderTarget2D ViewTarget => _view;

    /// <summary>True when started for screenshots or testing: nothing gets written to disk.</summary>
    public bool IsDevRun => _dev.IsShot || _dev.Bot || _dev.Perf > 0 || _dev.Scene == "play";

    public HighmeadowGame(DevOptions dev)
    {
        _dev = dev;
        _fixedView = dev.IsShot || dev.IconPath != null || dev.InstallerArt != null || dev.SheetPath != null;
        Settings = dev.IsShot || dev.Bot || dev.Perf > 0 ? new Settings { Fullscreen = false, NoSave = true } : Settings.Load();
        if (dev.Login != null || dev.Owner) Settings = DevAccount(dev);
        else if (!dev.IsShot && !dev.Bot && dev.Perf == 0) AccountClient.Refresh(Settings);
        if (dev.Set != null && Settings.NoSave) ApplyDevSettings(Settings, dev.Set);
        Settings.Current = Settings;
        Friends = new FriendsService(Settings);
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = FixedW * 3,
            PreferredBackBufferHeight = FixedH * 3,
            SynchronizeWithVerticalRetrace = true,
            HardwareModeSwitch = false,
        };
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
        if (dev.Hitches) Prof.On = true;
        if (dev.GlSetData) GlUpload.Allowed = false;
        if (dev.Perf > 0)
        {
            Prof.On = true;
            // Run as fast as possible, so the frame times show what each frame really costs.
            IsFixedTimeStep = false;
            _gdm.SynchronizeWithVerticalRetrace = false;
        }
        // A screenshot counts drawn frames: one update for each, never a burst of catch-up updates after loading.
        if (dev.IsShot) IsFixedTimeStep = false;
        else if (dev.Perf == 0) ApplyVideoSettings(apply: false);
        Window.AllowUserResizing = true;
        Window.Title = "Highmeadow";
        Window.ClientSizeChanged += (_, _) => _resized = true;
        Window.TextInput += (_, e) => Input.AddChar(e.Character);
    }

    protected override void Initialize()
    {
        if (!_fixedView)
        {
            // A window most of the size of the screen, for when fullscreen is off.
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            _gdm.PreferredBackBufferWidth = Math.Max(640, (int)(mode.Width * 0.8f));
            _gdm.PreferredBackBufferHeight = Math.Max(360, (int)(mode.Height * 0.8f));
            _gdm.ApplyChanges();
        }
        base.Initialize();
    }

    protected override void LoadContent()
    {
        Batch = new SpriteBatch(GraphicsDevice);
        Gfx.Init(GraphicsDevice);
        PadSigns.Load(GraphicsDevice);
        if (_dev.Pad != null) Pads.Pretend(Enum.Parse<PadKind>(_dev.Pad, ignoreCase: true));
        Art.Frames.GetReady();
        Art.Toolbelt.GetReady();
        WorldShader.Init(GraphicsDevice);
        Puddles.Init(GraphicsDevice);
        WorldShader.Enabled = (Settings.Shaders || _dev.Pack > 0) && !_dev.Flat;
        WorldShader.Pack = Math.Clamp(_dev.Pack > 0 ? _dev.Pack : Settings.ShaderPack, 1, ShaderPacks.Count);
        WorldShader.Strength = ShaderPacks.StrengthOf(_dev.Strength >= 0 ? _dev.Strength : Settings.ShaderStrength);
        WorldShader.Sunbeams = Settings.Sunbeams;
        // A real start shows a loading screen while the art is painted; test runs paint it all at once.
        bool loadingScreen = !_dev.IsShot && !_dev.Bot && _dev.Perf == 0 && _dev.MapPath == null && _dev.IconPath == null && _dev.InstallerArt == null
            && _dev.SheetPath == null && _dev.Scene == "title";
        if (_dev.SheetPath != null) Sprites.CutOff = new();
        if (!loadingScreen) Sprites.Build(GraphicsDevice);
        ApplyAudioSettings();
        ApplyMiscSettings();
        Audio.Hushed = _dev.BotOnly == "music";
        Audio.Init(_dev.Silent);
        if (Settings.Fullscreen && !_fixedView) SetFullscreen(true);
        UpdateView(force: true);

        if (_dev.MapPath != null)
        {
            MapDump.Write(GraphicsDevice, _dev.MapPath, _dev.MapSeed, _dev.MapGrow, _dev.Lands);
            Exit();
            return;
        }
        if (_dev.IconPath != null)
        {
            IconMaker.Write(GraphicsDevice, Batch, _dev.IconPath);
            Exit();
            return;
        }
        if (_dev.InstallerArt != null)
        {
            InstallerArt.Write(GraphicsDevice, Batch, _dev.InstallerArt);
            Exit();
            return;
        }

        if (_dev.SheetPath != null)
        {
            SpriteSheetDump.Write(GraphicsDevice, Batch, _dev.SheetPath, _dev.SheetOnly);
            if (Sprites.CutOff is { } cut)
            {
                Console.WriteLine($"{cut.Count} pictures run into their own edge:");
                foreach (var line in cut) Console.WriteLine("  " + line);
            }
            Exit();
            return;
        }

        if (loadingScreen)
        {
            _scene = new LoadingScene(this, Sprites.BuildSteps(GraphicsDevice), Sprites.BuildStepCount, () => new TitleScene(this, arriving: true)) { Meanwhile = () => TitleStage.GetReady(this) };
            return;
        }
        _scene = _dev.Scene switch
        {
            "loading" => new LoadingScene(this, FakeSteps(), 40, () => new TitleScene(this), null, _dev.Menu is { } m && int.TryParse(m, out int art) ? art : null),
            "play" => PlayScene.ForDev(this),
            "newworld" => new NewWorldScene(this, new TitleStage(this)),
            "join" => new JoinScene(this, new TitleStage(this), _dev.JoinCode),
            _ => new TitleScene(this),
        };
    }

    public void SwitchTo(IScene scene) => _nextScene = scene;

    /// <summary>The scene on the screen, for a test run.</summary>
    public IScene? Now => _scene;
    Walkthrough? _walk;

    /// <summary>Slow pretend work for looking at the loading screen in a test run.</summary>
    static IEnumerable<string> FakeSteps()
    {
        for (int i = 0; i < 40; i++)
        {
            Thread.Sleep(5);
            yield return "step";
        }
    }

    /// <summary>Frame rate and vertical sync from the settings (apply: also tell the graphics card now).</summary>
    public void ApplyVideoSettings(bool apply = true)
    {
        _gdm.SynchronizeWithVerticalRetrace = Settings.VSync;
        IsFixedTimeStep = Settings.FrameCap > 0;
        if (Settings.FrameCap > 0) TargetElapsedTime = TimeSpan.FromSeconds(1.0 / Settings.FrameCap);
        if (apply) _gdm.ApplyChanges();
    }

    /// <summary>The settings the rest of the game reads as it goes: the clock, running, the pointer.</summary>
    public void ApplyMiscSettings()
    {
        Highmeadow.Core.GameClock.Clock24 = Settings.Clock24;
        Input.AlwaysRun = Settings.AlwaysRun;
        ApplyPadSettings();
        if (!_dev.IsShot) Pointer.Use(GraphicsDevice, Settings.CustomCursor, Math.Clamp(Scale * 2 / 3, 2, 4));
    }

    public void ApplyPadSettings()
    {
        Pads.Pictures = Settings.PadPictures;
        Pads.Strength = Settings.PadShake / (float)Settings.MaxLevel;
        Pads.DeadZone = 0.06f + 0.03f * Settings.PadDeadZone;
        Input.PointerSpeed = Settings.PadPointer / (float)Settings.MaxLevel;
        Input.SwapYes = Settings.PadSwapYes;
        PadMap.CrossWalks = Settings.PadCrossWalks;
        PadMap.Take(Settings.PadButtons);
    }

    /// <summary>What a controller does on the page that's open, the letters for its fields, and its pointer.</summary>
    void UpdatePadPage()
    {
        PadMap.Page = _scene.Pad;
        bool typing = Typing && PadMap.Page != null;
        if (typing && !Input.Typing) Input.BringBoard();
        Input.Typing = PadMap.Typing = typing;
        bool mouse = !Pads.InUse;
        if (!_dev.IsShot && IsMouseVisible != mouse) IsMouseVisible = mouse;
        if (!IsActive) Pads.Still();
    }

    public void ApplyAudioSettings()
    {
        Audio.MusicVolume = Settings.MusicVolume;
        Audio.SfxVolume = Settings.SoundVolume;
        Audio.Master = Settings.MasterVolume;
        Audio.AmbientVolume = Settings.AmbientVolume;
        Audio.UiVolume = Settings.UiVolume;
        Audio.Style = (Audio.Music.StylePick)Settings.MusicStyle;
        Audio.Repeat = Settings.MusicRepeat;
    }

    /// <summary>
    /// The finished picture: black, then the world at full resolution when the shaders made it,
    /// then the view (everything else: the HUD, menus, and the world itself without shaders).
    /// </summary>
    void DrawPicture(Rectangle dest, float scale)
    {
        Batch.Begin(samplerState: SamplerState.PointClamp);
        Batch.Draw(Gfx.Pixel, dest, Color.Black);
        Batch.End();
        WorldShader.DrawPending(Batch, dest, scale, Color.White, BlendState.Opaque);
        if (_scene is IPictureScene under) under.DrawUnder(Batch, dest);
        Batch.Begin(samplerState: SamplerState.PointClamp);
        Batch.Draw(_view, dest, Color.White);
        Batch.End();
    }

    /// <summary>Brighter: the picture added over itself; darker: a veil of black.</summary>
    void DrawBrightness(Rectangle dest, int scale)
    {
        int b = Settings.Brightness;
        if (b == 100 || _dev.IsShot) return;
        if (b > 100)
        {
            WorldShader.DrawPending(Batch, dest, scale, Color.White * ((b - 100) / 100f), BlendState.Additive);
            Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.PointClamp);
            Batch.Draw(_view, dest, Color.White * ((b - 100) / 100f));
        }
        else
        {
            Batch.Begin();
            Batch.Draw(Gfx.Pixel, dest, Color.Black * ((100 - b) / 100f));
        }
        Batch.End();
    }

    readonly System.Diagnostics.Stopwatch _fpsClock = System.Diagnostics.Stopwatch.StartNew();
    int _fpsFrames, _fps;
    readonly System.Diagnostics.Stopwatch _shotClock = System.Diagnostics.Stopwatch.StartNew();

    void DrawFps(GameTime gameTime)
    {
        _fpsFrames++;
        double secs = _fpsClock.Elapsed.TotalSeconds;
        if (secs >= 0.5) { _fps = (int)Math.Round(_fpsFrames / secs); _fpsFrames = 0; _fpsClock.Restart(); }
        Batch.Begin(samplerState: SamplerState.PointClamp);
        string s = $"{_fps} fps";
        Gfx.Font.DrawShadowed(Batch, s, new Vector2(ViewW - Gfx.Font.Measure(s) - 4, ViewH - 12), Color.White, Color.Black);
        Batch.End();
    }

    /// <summary>A test run's own account: signed in with --login, or a pretend owner with --owner.</summary>
    /// <summary>For screenshots: settings given on the command line, whole numbers or on/off (never saved).</summary>
    static void ApplyDevSettings(Settings s, string pairs)
    {
        foreach (var pair in pairs.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=');
            var prop = typeof(Settings).GetProperty(kv[0]);
            if (kv.Length == 2 && prop?.PropertyType == typeof(int) && int.TryParse(kv[1], out int v)) prop.SetValue(s, v);
            else if (kv.Length == 2 && prop?.PropertyType == typeof(bool) && kv[1] is "on" or "off") prop!.SetValue(s, kv[1] == "on");
            else Console.WriteLine($"--set: can't set {pair}");
        }
    }

    static Settings DevAccount(DevOptions dev)
    {
        var s = new Settings { Fullscreen = false, NoSave = true };
        if (dev.Login is { } login && login.IndexOf(':') is > 0 and var at)
        {
            var a = AccountClient.Login(login[..at], login[(at + 1)..]).GetAwaiter().GetResult();
            if (!a.Ok) Console.WriteLine("--login: " + a.Error);
            s.AccountName = a.Text("name") ?? "";
            s.AccountToken = a.Text("token") ?? "";
            s.AccountOwner = a.Flag("owner");
        }
        if (dev.Owner)
        {
            s.AccountName = s.AccountName.Length > 0 ? s.AccountName : "Admin";
            s.AccountToken = s.AccountToken.Length > 0 ? s.AccountToken : "dev";
            s.AccountOwner = true;
        }
        return s;
    }

    public void SaveSettings()
    {
        if (!_dev.IsShot && !_dev.Bot && _dev.Perf == 0) Settings.Save();
    }

    public bool Fullscreen => _gdm.IsFullScreen;

    public void SetFullscreen(bool on)
    {
        if (_gdm.IsFullScreen == on) return;
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        _gdm.IsFullScreen = on;
        _gdm.PreferredBackBufferWidth = on ? mode.Width : Math.Max(640, (int)(mode.Width * 0.8f));
        _gdm.PreferredBackBufferHeight = on ? mode.Height : Math.Max(360, (int)(mode.Height * 0.8f));
        _gdm.ApplyChanges();
        UpdateView(force: true);
    }

    // ───────────────────────── View size and zoom ─────────────────────────

    /// <summary>The zoom levels this screen allows, and the one "Auto" picks.</summary>
    public (int Min, int Max, int Auto) ZoomRange()
    {
        int h = Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferHeight);
        int min = Math.Max(1, (int)Math.Ceiling(h / (double)MaxViewH));
        int max = Math.Max(min, h / MinViewH);
        int auto = Math.Clamp(h / AutoViewH, min, max);
        return (min, max, auto);
    }

    /// <summary>Applies the zoom setting right away.</summary>
    public void ApplyZoom() => UpdateView(force: true);

    void UpdateView(bool force = false)
    {
        var pp = GraphicsDevice.PresentationParameters;
        int bw = Math.Max(1, pp.BackBufferWidth), bh = Math.Max(1, pp.BackBufferHeight);
        int w, h, scale;
        if (_fixedView)
        {
            (w, h) = (FixedW, FixedH);
            // Screenshots can ask for a bigger view, like a real screen, with --view 720x450.
            if (_dev.Zoom?.Split('x') is [var sw, var sh] && int.TryParse(sw, out int vw) && int.TryParse(sh, out int vh))
                (w, h) = (Math.Clamp(vw, 320, 1600), Math.Clamp(vh, 200, 900));
            scale = Math.Max(1, Math.Min(bw / w, bh / h));
        }
        else
        {
            var (min, max, auto) = ZoomRange();
            scale = Settings.Zoom == 0 ? auto : Math.Clamp(Settings.Zoom, min, max);
            w = (bw + scale - 1) / scale;
            h = (bh + scale - 1) / scale;
        }

        if (force || _view == null || w != _view.Width || h != _view.Height)
        {
            _view?.Dispose();
            _view = new RenderTarget2D(GraphicsDevice, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0,
                RenderTargetUsage.PreserveContents);
        }
        ViewW = w;
        ViewH = h;
        Scale = scale;
        if (!_dev.IsShot && Settings.CustomCursor) Pointer.Apply(GraphicsDevice, Math.Clamp(scale * 2 / 3, 2, 4));
        // Centre the scaled image; it is at most one game pixel bigger than the screen.
        _dest = new Rectangle((bw - w * scale) / 2, (bh - h * scale) / 2, w * scale, h * scale);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_scene == null) return;
        if (_dev.Hitches) _hitchPart.Restart();
        Audio.Pump();
        Art.Prepaint.Upload();
        Play.Print.UploadOne();
        float dt = Math.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        if (_dev.IsShot) dt = 1 / 60f;
        Time += dt;
        Play.NoticeBoard.Update(dt, (name, volume) => Audio.Play(name, volume));
        if (!_dev.IsShot || _dev.Login != null) Friends.Update(dt);

        if (_resized && !_gdm.IsFullScreen && !_fixedView)
        {
            _resized = false;
            var b = Window.ClientBounds;
            if (b.Width > 0 && b.Height > 0 &&
                (b.Width != _gdm.PreferredBackBufferWidth || b.Height != _gdm.PreferredBackBufferHeight))
            {
                _gdm.PreferredBackBufferWidth = b.Width;
                _gdm.PreferredBackBufferHeight = b.Height;
                _gdm.ApplyChanges();
            }
        }
        UpdateView();

        if (_dev.Walk != null) (_walk ??= new Walkthrough(this, _dev.Walk)).Update(dt);
        Input.Update(dt, p =>
        {
            var v = new Point((int)MathF.Floor((p.X - _dest.X) / (float)Scale), (int)MathF.Floor((p.Y - _dest.Y) / (float)Scale));
            bool inside = v.X >= 0 && v.Y >= 0 && v.X < ViewW && v.Y < ViewH;
            return (v, inside);
        }, IsActive && !_dev.IsShot && !_dev.Bot && _dev.ShopTest == null && _dev.Walk == null); // screenshots and the bot ignore the real keyboard and mouse
        if (_dev.MousePos is { } fake) Input.FakeMouse(new Point(fake.X, fake.Y));
        if (_walk?.PointAt is { } at) Input.FakeMouse(new Point((int)at.X, (int)at.Y));
        Pointer.Update(dt);
        // Keep the game's pointer: put it back after a scene change, on getting focus back, and now and then.
        if (!_dev.IsShot && Settings.CustomCursor)
        {
            bool fresh = _scene != _pointerScene || IsActive != _pointerActive;
            _pointerScene = _scene;
            _pointerActive = IsActive;
            Pointer.Reassert(dt, fresh);
        }
        Audio.Unfocused = !IsActive && Settings.MuteUnfocused && !_dev.IsShot && !_dev.Bot;
        if (IsActive && !_dev.IsShot && Settings.ClickSparks && (Input.LeftPressed || Input.RightPressed) && (Input.Pointing || !Pads.InUse))
            Pointer.Click(Input.Pointing ? OnScreen(Input.Mouse) : Mouse.GetState().Position.ToVector2(), Math.Clamp(Scale * 2 / 3, 2, 4), Input.RightPressed);

        if (Input.Pressed(Keys.F11) || (Input.Pressed(Keys.Enter) && (Input.Down(Keys.LeftAlt) || Input.Down(Keys.RightAlt))))
        {
            SetFullscreen(!Fullscreen);
            Settings.Fullscreen = Fullscreen;
            SaveSettings();
        }
        if (Input.Pressed(Keys.M) && !Typing) Audio.ToggleMute();

        // A downloaded update is waiting: quit so it can be put in place, and the game starts again.
        if (Updater.ReadyToQuit)
        {
            Exit();
            return;
        }

        if (_dev.Perf > 0)
        {
            // Walk east for three seconds, then west, through the busiest part of the farm.
            Input.ForcedMove = new Vector2(((int)(Time / 3) % 2 == 0) ? 1 : -1, 0);
            _perfWatch.Restart();
        }
        // Paused while the window is behind another, if asked (the farm only).
        if (!(Settings.PauseUnfocused && !IsActive && _scene is PlayScene && !_dev.IsShot && !_dev.Bot)) _scene.Update(dt);
        if (_dev.Perf > 0)
        {
            _perfUpdate = _perfWatch.Elapsed.TotalMilliseconds;
            _perfUpdateReport = Prof.Report();
        }
        if (_nextScene != null)
        {
            _scene = _nextScene;
            _nextScene = null;
        }
        UpdatePadPage();
        base.Update(gameTime);
        if (_dev.Hitches)
        {
            _hitchUpdate += _hitchPart.Elapsed.TotalMilliseconds;
            _hitchUpdates++;
            _hitchReport = Prof.Report();
        }
    }

    // --hitches: every frame that takes long, with what it spent the time on.
    readonly System.Diagnostics.Stopwatch _hitchFrame = new(), _hitchPart = new();
    double _hitchUpdate;
    int _hitchUpdates, _hitchGc0, _hitchGc1, _hitchGc2, _hitchAtlas;
    string _hitchReport = "", _hitchDrawReport = "";

    double _hitchPresent;
    int _hitchPages;

    /// <summary>Times the hand-over of the finished picture to the screen (it waits there when the graphics card is behind).</summary>
    protected override void EndDraw()
    {
        if (!_dev.Hitches)
        {
            base.EndDraw();
            return;
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        base.EndDraw();
        _hitchPresent = sw.Elapsed.TotalMilliseconds;
    }

    void HitchRecord(double draw)
    {
        double frame = _hitchFrame.Elapsed.TotalMilliseconds;
        _hitchFrame.Restart();
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        if (_frame > 30 && frame > _dev.HitchMs)
            Console.WriteLine($"HITCH {frame:0} ms: update {_hitchUpdate:0} (x{_hitchUpdates}), draw {draw:0}, present before {_hitchPresent:0}, pages {Atlas.PageCount - _hitchPages:+0;-0;0}, gc {g0 - _hitchGc0}/{g1 - _hitchGc1}/{g2 - _hitchGc2}, " +
                $"new sprites {Atlas.Added - _hitchAtlas}, {_scene?.GetType().Name} {Prof.Note} [{_hitchReport}] draw [{_hitchDrawReport}]" +
                (Atlas.Callers.Count > 0 ? " {" + string.Join(", ", Atlas.Callers.Distinct()) + "}" : ""));
        Atlas.Callers.Clear();
        Prof.NewFrame();
        (_hitchGc0, _hitchGc1, _hitchGc2, _hitchAtlas, _hitchPages) = (g0, g1, g2, Atlas.Added, Atlas.PageCount);
        _hitchUpdate = 0;
        _hitchUpdates = 0;
    }

    readonly System.Diagnostics.Stopwatch _perfWatch = new(), _perfFrame = new();
    double _perfUpdate;
    long _perfAlloc;
    int _perfGc0, _perfGc2;
    readonly List<(double Update, double Draw, double Frame, long Alloc)> _perfLog = new();
    long _perfDraws, _perfSprites, _perfTargets;
    int _perfAtlas, _perfGcSeen;
    string _perfUpdateReport = "";

    void PerfRecord(double draw)
    {
        double frame = _perfFrame.Elapsed.TotalMilliseconds;
        _perfFrame.Restart();
        long alloc = GC.GetAllocatedBytesForCurrentThread();
        if (_frame == 120)
        {
            _perfLog.Clear();
            _perfGc0 = GC.CollectionCount(0);
            _perfGcSeen = _perfGc0;
            _perfAtlas = Atlas.Added;
            _perfGc2 = GC.CollectionCount(2);
        }
        else if (_frame > 120)
        {
            _perfLog.Add((_perfUpdate, draw, frame, alloc - _perfAlloc));
            int gcs = GC.CollectionCount(0);
            if (frame > 12)
                Console.WriteLine($"  slow frame {_frame}: frame {frame:0.0} ms, update {_perfUpdate:0.0}, draw {draw:0.0}, " +
                    $"new sprites {Atlas.Added - _perfAtlas}, gc {(gcs != _perfGcSeen ? "yes" : "no")}" +
                    (_perfUpdate > 3 ? "  [" + _perfUpdateReport + "]" : ""));
            _perfGcSeen = gcs;
            _perfAtlas = Atlas.Added;
            var m = GraphicsDevice.Metrics;
            _perfDraws += m.DrawCount;
            _perfSprites += m.SpriteCount;
            _perfTargets += m.TargetCount;
        }
        _perfAlloc = alloc;
        if (_perfLog.Count < _dev.Perf) return;

        static string Stat(IEnumerable<double> xs)
        {
            var a = xs.OrderBy(x => x).ToArray();
            return $"avg {a.Average(),6:0.00} ms   p95 {a[(int)(a.Length * 0.95)],6:0.00}   max {a[^1],6:0.00}";
        }
        Console.WriteLine($"perf: view {ViewW}x{ViewH}, {_perfLog.Count} frames");
        Console.WriteLine("  update " + Stat(_perfLog.Select(p => p.Update)));
        Console.WriteLine("  draw   " + Stat(_perfLog.Select(p => p.Draw)));
        Console.WriteLine("  frame  " + Stat(_perfLog.Select(p => p.Frame)) + $"   ({1000 / _perfLog.Average(p => p.Frame):0} fps)");
        Console.WriteLine($"  alloc  {_perfLog.Average(p => p.Alloc) / 1024:0.0} KB/frame   gen0 GCs {GC.CollectionCount(0) - _perfGc0}   gen2 GCs {GC.CollectionCount(2) - _perfGc2}");
        int n = _perfLog.Count;
        Console.WriteLine($"  gpu    {_perfDraws / n} draw calls, {_perfSprites / n} sprites, {_perfTargets / n} target switches per frame");
        Console.WriteLine($"  upload {(GlUpload.Direct ? "straight to OpenGL" : "through SetData")}, {Art.Prepaint.Painted} pictures painted ahead");
        Exit();
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_scene == null) return;
        if (_dev.Perf > 0) _perfWatch.Restart();
        if (_dev.Hitches) _hitchPart.Restart();
        // The view starts clear: when the shaders finish the world at full resolution, it waits
        // to be shown under the view instead of inside it.
        GraphicsDevice.SetRenderTarget(_view);
        GraphicsDevice.Clear(Color.Transparent);
        WorldShader.NewFrame();
        WorldShader.NoCloseUp();
        Play.Ui.NewFrame();
        if (_dev.Hitches) Prof.Start();
        _scene.Draw(Batch);
        if (_dev.Hitches)
        {
            Prof.Mark("rest");
            _hitchDrawReport = Prof.Report();
        }
        if (Input.Board.Shown)
        {
            Batch.Begin(samplerState: SamplerState.PointClamp);
            Input.Board.Draw(Batch, PadMap.Page?.BoardLift ?? 0);
            Batch.End();
        }
        if (Settings.ShowFps) DrawFps(gameTime);
        GraphicsDevice.SetRenderTarget(null);

        GraphicsDevice.Clear(new Color(12, 10, 16));
        bool wiped = Wipe > 0.002f;
        if (wiped) DrawWiped(null, _dest, Scale);
        else
        {
            DrawPicture(_dest, Scale);
            DrawBrightness(_dest, Scale);
        }
        if (_scene is IHiResScene hi)
        {
            Batch.Begin(samplerState: SamplerState.LinearClamp);
            hi.DrawHiRes(Batch, _dest);
            Batch.End();
        }
        Pointer.Draw(Batch, Math.Clamp(Scale * 2 / 3, 2, 4));
        if (Input.Pointing) Pointer.DrawAt(Batch, OnScreen(Input.Mouse), Math.Clamp(Scale * 2 / 3, 1, 4));

        _frame++;
        if (_dev.Perf > 0) PerfRecord(_perfWatch.Elapsed.TotalMilliseconds);
        if (_dev.Hitches) HitchRecord(_hitchPart.Elapsed.TotalMilliseconds);
        if (_dev.IsShot && _frame >= _dev.Frames + _filmed * _dev.Film.Every && (_dev.ShotSeconds <= 0 || _shotClock.Elapsed.TotalSeconds >= _dev.ShotSeconds))
        {
            string path = _dev.ShotPath!;
            if (_dev.Film.Shots > 1) path = Path.Combine(Path.GetDirectoryName(path) ?? "", $"{Path.GetFileNameWithoutExtension(path)}_{_filmed:00}.png");
            SaveShot(path, wiped, _dev.Film.Shots > 1 ? _filmed : -1);
            Console.WriteLine("screenshot: " + path);
            if (++_filmed >= _dev.Film.Shots)
            {
                if (_reel != null)
                {
                    using var fs = File.Create(Path.ChangeExtension(_dev.ShotPath!, null) + "_sheet.png");
                    _reel.SaveAsPng(fs, _reel.Width, _reel.Height);
                }
                Exit();
            }
        }
        if (SaveNext is { } to)
        {
            SaveNext = null;
            SaveShot(to, wiped);
        }
        Wipe = 0;
        WipeLabel = WipeNote = null;
        base.Draw(gameTime);
    }

    /// <summary>Where a spot of the view is in the window.</summary>
    Vector2 OnScreen(Point p) => new(_dest.X + (p.X + 0.5f) * Scale, _dest.Y + (p.Y + 0.5f) * Scale);

    int _filmed;   // shots taken so far (one, or --film's many)
    RenderTarget2D? _reel;   // a film's shots side by side, small, on one sheet

    /// <summary>Where the next picture drawn is to be saved, for a test run between two games.</summary>
    public string? SaveNext;

    void SaveShot(string path, bool wiped, int frame = -1)
    {
        // Full-resolution art goes on top of the screen, so then the shot is taken at twice the size with it.
        int scale = _scene is IHiResScene or IPictureScene ? 2 : 1;
        using var pic = new RenderTarget2D(GraphicsDevice, ViewW * scale, ViewH * scale);
        GraphicsDevice.SetRenderTarget(pic);
        var whole = new Rectangle(0, 0, ViewW * scale, ViewH * scale);
        if (wiped) DrawWiped(pic, whole, scale);
        else DrawPicture(whole, scale);
        if (Input.Pointing) Pointer.DrawAt(Batch, new Vector2(Input.Mouse.X + 0.5f, Input.Mouse.Y + 0.5f) * scale, Math.Max(1, scale * 2 / 3));
        if (_scene is IHiResScene hi)
        {
            Batch.Begin(samplerState: SamplerState.LinearClamp);
            hi.DrawHiRes(Batch, whole);
            Batch.End();
        }
        var part = _dev.Cut is { Length: 5 } c ? new Rectangle(c[0], c[1], c[2], c[3]) : (Rectangle?)null;
        if (frame >= 0)
        {
            int cols = part == null ? 6 : 4;
            const int gap = 2;
            int w = Math.Min(ViewW, 400), h = ViewH * w / ViewW;
            if (part is { } bit) (w, h) = (bit.Width * _dev.Cut![4], bit.Height * _dev.Cut[4]);
            _reel ??= new RenderTarget2D(GraphicsDevice, cols * (w + gap), (_dev.Film.Shots + cols - 1) / cols * (h + gap), false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            GraphicsDevice.SetRenderTarget(_reel);
            Batch.Begin(samplerState: part == null ? SamplerState.LinearClamp : SamplerState.PointClamp, blendState: BlendState.Opaque);
            Batch.Draw(pic, new Rectangle(frame % cols * (w + gap), frame / cols * (h + gap), w, h), part, Color.White);
            Batch.End();
        }
        else if (part is { } bit)
        {
            using var big = new RenderTarget2D(GraphicsDevice, bit.Width * _dev.Cut![4], bit.Height * _dev.Cut[4]);
            GraphicsDevice.SetRenderTarget(big);
            Batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
            Batch.Draw(pic, big.Bounds, bit, Color.White);
            Batch.End();
            GraphicsDevice.SetRenderTarget(null);
            using var cut = File.Create(Path.ChangeExtension(path, null) + "_cut.png");
            big.SaveAsPng(cut, big.Width, big.Height);
        }
        GraphicsDevice.SetRenderTarget(null);
        using var fs = File.Create(path);
        pic.SaveAsPng(fs, pic.Width, pic.Height);
    }
}
