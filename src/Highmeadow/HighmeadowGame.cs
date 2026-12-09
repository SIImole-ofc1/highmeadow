using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Engine;
using Highmeadow.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow;

/// <summary>
/// The game window. Everything is drawn at 480x270 into an off-screen image,
/// which is then scaled up by a whole number to keep the pixels crisp.
/// </summary>
public sealed class HighmeadowGame : Game
{
    public const int ViewW = 480, ViewH = 270;

    readonly GraphicsDeviceManager _gdm;
    readonly DevOptions _dev;
    RenderTarget2D _view = null!;
    Rectangle _dest;
    int _frame;
    IScene _scene = null!;
    IScene? _nextScene;

    public SpriteBatch Batch { get; private set; } = null!;
    public Input Input { get; } = new();
    public AudioManager Audio { get; } = new();
    public DevOptions Dev => _dev;
    public float Time { get; private set; }
    public Settings Settings { get; }
    public Updater Updater { get; } = new();

    /// <summary>True when started for screenshots or testing: nothing gets written to disk.</summary>
    public bool IsDevRun => _dev.IsShot || _dev.Bot || _dev.Scene == "play";

    public HighmeadowGame(DevOptions dev)
    {
        _dev = dev;
        Settings = dev.IsShot || dev.Bot ? new Settings() : Settings.Load();
        _gdm = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = ViewW * 3,
            PreferredBackBufferHeight = ViewH * 3,
            SynchronizeWithVerticalRetrace = true,
            HardwareModeSwitch = false,
        };
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1 / 60.0);
        Window.AllowUserResizing = true;
        Window.Title = "Highmeadow";
    }

    protected override void LoadContent()
    {
        Batch = new SpriteBatch(GraphicsDevice);
        _view = new RenderTarget2D(GraphicsDevice, ViewW, ViewH);
        Gfx.Init(GraphicsDevice);
        Sprites.Build(GraphicsDevice);
        Audio.Init(_dev.Silent);
        ApplyAudioSettings();
        if (Settings.Fullscreen) SetFullscreen(true);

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

        _scene = _dev.Scene == "play" ? PlayScene.ForDev(this) : new TitleScene(this);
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
        _gdm.IsFullScreen = on;
        if (on)
        {
            _gdm.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
            _gdm.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
        }
        else
        {
            _gdm.PreferredBackBufferWidth = ViewW * 3;
            _gdm.PreferredBackBufferHeight = ViewH * 3;
        }
        _gdm.ApplyChanges();
    }

    void UpdateDest()
    {
        var pp = GraphicsDevice.PresentationParameters;
        int scale = Math.Max(1, Math.Min(pp.BackBufferWidth / ViewW, pp.BackBufferHeight / ViewH));
        int w = ViewW * scale, h = ViewH * scale;
        _dest = new Rectangle((pp.BackBufferWidth - w) / 2, (pp.BackBufferHeight - h) / 2, w, h);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_scene == null) return;
        float dt = Math.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        if (_dev.IsShot) dt = 1 / 60f;
        Time += dt;
        UpdateDest();

        Input.Update(dt, p =>
        {
            float scale = _dest.Width / (float)ViewW;
            var v = new Point((int)((p.X - _dest.X) / scale), (int)((p.Y - _dest.Y) / scale));
            bool inside = v.X >= 0 && v.Y >= 0 && v.X < ViewW && v.Y < ViewH;
            return (v, inside);
        }, IsActive && !_dev.IsShot);

        if (Input.Pressed(Keys.F11) || (Input.Pressed(Keys.Enter) && (Input.Down(Keys.LeftAlt) || Input.Down(Keys.RightAlt))))
        {
            SetFullscreen(!Fullscreen);
            Settings.Fullscreen = Fullscreen;
            SaveSettings();
        }
        if (Input.Pressed(Keys.M)) Audio.ToggleMute();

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
