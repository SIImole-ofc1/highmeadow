using Highmeadow.Audio;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>The title screen: the meadow drifting by under the peaks, and a small menu.</summary>
public sealed class TitleScene : IScene
{
    readonly HighmeadowGame _g;
    readonly GameState _s;
    readonly MeadowView _view = new();
    readonly ChoiceBox _confirm = new();
    readonly SettingsMenu _settings;
    bool _inSettings;
    readonly List<string> _options = new();
    readonly bool _hasSave;
    int _sel;
    bool _confirming;
    string? _error;
    float _t;
    float _fadeIn = 1;
    float _fadeOut = -1;
    Func<IScene>? _next;

    public TitleScene(HighmeadowGame g)
    {
        _g = g;
        _s = GameState.NewGame(77);
        var d = g.Dev;
        _s.Clock.Minutes = d.Hour is { } h ? (int)(h * 6) * 10 : 8 * 60;
        if (d.Season is { } season) _s.Clock.Season = season;
        if (d.Weather is { } weather) _s.Weather = weather;
        if (d.IsShot) _fadeIn = 0;

        _hasSave = SaveSystem.Exists();
        if (_hasSave) _options.Add("Continue");
        _options.Add("New farm");
        _options.Add("Settings");
        _options.Add("Quit");
        _view.Ambient.Reset(Cam(0));

        _settings = new SettingsMenu(g, inGame: false);
        if (d.Menu == "settings")
        {
            _settings.Open();
            _inSettings = true;
        }

        // The installed game looks for a new version once per start, without bothering anyone if it can't.
        if (!d.IsShot && Updater.AppBundlePath != null && g.Updater.Stage == UpdateStage.Idle)
            g.Updater.Check(quiet: true);
    }

    static Vector2 Cam(float t)
    {
        // A slow drift along the meadow, from the cabin to the pond and back.
        float span = WorldGen.Width * World.Tile - HighmeadowGame.ViewW;
        float x = span * (0.5f - 0.5f * MathF.Cos(t * 0.018f));
        return new Vector2(MathF.Round(x * 0.75f), 0);
    }

    static readonly Rectangle MenuBox = new(186, 150, 108, 0);

    Rectangle Row(int i) => new(MenuBox.X + 8, MenuBox.Y + 9 + i * 15, MenuBox.Width - 16, 14);

    public void Update(float dt)
    {
        _t += dt;
        _fadeIn = Math.Max(0, _fadeIn - dt * 1.2f);
        _view.Update(dt, _s, Cam(_t), Vector2.Zero);
        _g.Audio.Update(dt, MusicMood.Day, _s.Weather == Weather.Rain, _s.Weather == Weather.Snow, false,
            _fadeOut >= 0 ? 1 - _fadeOut : 1);

        if (_fadeOut >= 0)
        {
            _fadeOut += dt * 2.2f;
            if (_fadeOut >= 1 && _next != null)
            {
                try
                {
                    _g.SwitchTo(_next());
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
                {
                    _error = "That save couldn't be read: " + ex.Message;
                    _fadeOut = -1;
                }
                _next = null;
            }
            return;
        }

        var input = _g.Input;
        if (_inSettings)
        {
            _inSettings = _settings.Update(dt);
            return;
        }
        if (_confirming)
        {
            int c = _confirm.Update(input, n => _g.Audio.Play(n));
            if (c == 0) Start(() => PlayScene.NewGame(_g));
            if (c != -1) _confirming = false;
            return;
        }

        if (input.MenuUp) { _sel = (_sel + _options.Count - 1) % _options.Count; _g.Audio.Play("select"); }
        if (input.MenuDown) { _sel = (_sel + 1) % _options.Count; _g.Audio.Play("select"); }
        bool pick = input.Confirm || input.InteractPressed;
        for (int i = 0; i < _options.Count; i++)
        {
            if (!Row(i).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f && _sel != i) { _sel = i; _g.Audio.Play("select"); }
            if (input.LeftPressed) pick = true;
        }
        if (!pick) return;

        _g.Audio.Play("menu");
        _error = null;
        switch (_options[_sel])
        {
            case "Continue":
                Start(() => PlayScene.Continue(_g));
                break;
            case "New farm":
                if (_hasSave)
                {
                    _confirm.Open("Start a new farm? Your saved one will be replaced.", 1, "Start over", "Keep my farm");
                    _confirming = true;
                }
                else Start(() => PlayScene.NewGame(_g));
                break;
            case "Settings":
                _settings.Open(_g.Updater.Stage == UpdateStage.Available ? 3 : 0);
                _inSettings = true;
                break;
            case "Quit":
                _g.Exit();
                break;
        }
    }

    void Start(Func<IScene> next)
    {
        _next = next;
        _fadeOut = 0;
    }

    public void Draw(SpriteBatch sb)
    {
        var f = Gfx.Font;
        _view.Draw(sb, _s, Cam(_t), _t, null, null, brunoHere: false);

        sb.Begin(samplerState: SamplerState.PointClamp);

        // Title.
        const string title = "Highmeadow";
        const int scale = 4;
        int tw = f.Measure(title) * scale;
        float bob = MathF.Round(MathF.Sin(_t * 1.2f) * 1.5f);
        var pos = new Vector2(240 - tw / 2, 34 + bob);
        f.Draw(sb, title, pos + new Vector2(2, 3 * 1), new Color(20, 30, 60) * 0.45f, scale);
        f.DrawOutlined(sb, title, pos, Hex(0xFFF6DE), Hex(0x3A2A3A), scale);
        string sub = "a cozy farm in the mountains";
        f.DrawOutlined(sb, sub, new Vector2(240 - f.Measure(sub) / 2, pos.Y + 42), Hex(0xFFE7A8), Hex(0x3A2A3A));

        // Menu.
        var box = new Rectangle(MenuBox.X, MenuBox.Y, MenuBox.Width, 14 + _options.Count * 15);
        sb.Panel(box);
        for (int i = 0; i < _options.Count; i++)
        {
            var r = Row(i);
            bool sel = i == _sel;
            if (sel)
            {
                sb.Fill(r, Hex(0xFFE7A8));
                f.Draw(sb, "►", new Vector2(r.X + 3 + MathF.Round(MathF.Sin(_t * 8)), r.Y + 3), Hex(0xD9502F));
            }
            f.DrawCentered(sb, _options[i], new Vector2(r.Center.X + 4, r.Y + 3), sel ? Gfx.TextDark : Gfx.TextMid);
        }

        if (_error != null)
        {
            foreach (var (line, i) in f.Wrap(_error, 300).Select((l, i) => (l, i)))
                f.DrawOutlined(sb, line, new Vector2(240 - f.Measure(line) / 2, box.Bottom + 8 + i * 10), Hex(0xFFB3A0), Hex(0x3A1A1A));
        }

        string hint = "M mute  ·  F11 fullscreen";
        f.DrawOutlined(sb, hint, new Vector2(240 - f.Measure(hint) / 2, 256), Hex(0xFFF3D6) * 0.85f, Hex(0x2A1E22) * 0.85f);
        f.DrawOutlined(sb, "v" + Updater.VersionText(Updater.CurrentVersion), new Vector2(5, 256), Hex(0xFFF3D6) * 0.7f, Hex(0x2A1E22) * 0.7f);

        if (_g.Updater.Stage == UpdateStage.Available && !_inSettings && _error == null)
        {
            string news = $"Version {Updater.VersionText(_g.Updater.Latest!.Version)} is out! Open Settings to update.";
            int nw = f.Measure(news) + 16;
            var banner = new Rectangle(240 - nw / 2, box.Bottom + 7, nw, 15);
            sb.Fill(new Rectangle(banner.X + 1, banner.Y, banner.Width - 2, banner.Height), Hex(0x2A1E22));
            sb.Fill(new Rectangle(banner.X, banner.Y + 1, banner.Width, banner.Height - 2), Hex(0x2A1E22));
            sb.Fill(new Rectangle(banner.X + 1, banner.Y + 1, banner.Width - 2, banner.Height - 2), Hex(0x3F8236));
            f.Draw(sb, news, new Vector2(banner.X + 8, banner.Y + 4), Hex(0xFFF3D6));
        }

        if (_inSettings) _settings.Draw(sb, _t);

        if (_confirming) _confirm.Draw(sb, _t, 0.5f);

        float fade = Math.Max(_fadeIn, Math.Max(0, _fadeOut));
        if (fade > 0) sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), Color.Black * Math.Min(1, fade));
        sb.End();
    }
}
