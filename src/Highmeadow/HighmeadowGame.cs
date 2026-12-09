using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Engine;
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
public sealed class HighmeadowGame : Game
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
    IScene? _nextScene;
    bool _resized;

    public SpriteBatch Batch { get; private set; } = null!;
    public Input Input { get; } = new();
    public AudioManager Audio { get; } = new();
    public DevOptions Dev => _dev;
    public float Time { get; private set; }
    public Settings Settings { get; }
    public Updater Updater { get; } = new();

    /// <summary>Set by a scene while a text field has focus, so typing doesn't trigger shortcuts like M for mute.</summary>
    public bool Typing { get; set; }

    /// <summary>The off-screen image the scenes draw into. Scenes that switch render targets switch back to this.</summary>
    public RenderTarget2D ViewTarget => _view;

    /// <summary>True when started for screenshots or testing: nothing gets written to disk.</summary>
    public bool IsDevRun => _dev.IsShot || _dev.Bot || _dev.Scene == "play";

    public HighmeadowGame(DevOptions dev)
    {
        _dev = dev;
        _fixedView = dev.IsShot || dev.IconPath != null || dev.SheetPath != null;
        Settings = dev.IsShot || dev.Bot ? new Settings { Fullscreen = false } : Settings.Load();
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
        Sprites.Build(GraphicsDevice);
        Audio.Init(_dev.Silent);
        ApplyAudioSettings();
        if (Settings.Fullscreen && !_fixedView) SetFullscreen(true);
        UpdateView(force: true);

        if (_dev.IconPath != null)
        {
            IconMaker.Write(GraphicsDevice, Batch, _dev.IconPath);
            Exit();
            return;
        }

        if (_dev.SheetPath != null)
        {
            SpriteSheetDump.Write(GraphicsDevice, Batch, _dev.SheetPath);
            Exit();
            return;
        }

        _scene = _dev.Scene switch
        {
            "play" => PlayScene.ForDev(this),
            "newworld" => new NewWorldScene(this, new TitleBackdrop(this)),
            _ => new TitleScene(this),
        };
    }

    public void SwitchTo(IScene scene) => _nextScene = scene;

    public void ApplyAudioSettings()
    {
        Audio.MusicVolume = Settings.MusicVolume;
        Audio.SfxVolume = Settings.SoundVolume;
    }

    public void SaveSettings()
    {
        if (!_dev.IsShot && !_dev.Bot) Settings.Save();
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
        // Centre the scaled image; it is at most one game pixel bigger than the screen.
        _dest = new Rectangle((bw - w * scale) / 2, (bh - h * scale) / 2, w * scale, h * scale);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_scene == null) return;
        float dt = Math.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        if (_dev.IsShot) dt = 1 / 60f;
        Time += dt;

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

        Input.Update(dt, p =>
        {
            var v = new Point((int)MathF.Floor((p.X - _dest.X) / (float)Scale), (int)MathF.Floor((p.Y - _dest.Y) / (float)Scale));
            bool inside = v.X >= 0 && v.Y >= 0 && v.X < ViewW && v.Y < ViewH;
            return (v, inside);
        }, IsActive && !_dev.IsShot);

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

        _scene.Update(dt);
        if (_nextScene != null)
        {
            _scene = _nextScene;
            _nextScene = null;
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_scene == null) return;
        GraphicsDevice.SetRenderTarget(_view);
        GraphicsDevice.Clear(Color.Black);
        _scene.Draw(Batch);
        GraphicsDevice.SetRenderTarget(null);

        GraphicsDevice.Clear(new Color(12, 10, 16));
        Batch.Begin(samplerState: SamplerState.PointClamp);
        Batch.Draw(_view, _dest, Color.White);
        Batch.End();

        _frame++;
        if (_dev.IsShot && _frame >= _dev.Frames)
        {
            using (var fs = File.Create(_dev.ShotPath!)) _view.SaveAsPng(fs, ViewW, ViewH);
            Console.WriteLine("screenshot: " + _dev.ShotPath);
            Exit();
        }
        base.Draw(gameTime);
    }
}
