using Highmeadow.Audio;
using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The title screen: the valley drifting by under the peaks, a small menu, and the list of
/// saved worlds to continue, load or delete.
/// </summary>
public sealed class TitleScene : IScene, IHiResScene
{
    const int ListRows = 6;

    readonly HighmeadowGame _g;
    readonly TitleBackdrop _bg;
    readonly ChoiceBox _confirm = new();
    readonly SettingsMenu _settings;
    readonly List<string> _options = new();
    List<WorldInfo> _worlds = new();
    bool _inSettings, _inWorlds, _confirmDelete;
    int _sel, _worldSel, _worldScroll;
    /// <summary>Where the world list is drawn, gliding after _worldScroll.</summary>
    float _worldScrollF;
    string? _error, _note;
    float _fadeIn = 1;
    float _fadeOut = -1;
    /// <summary>How far each menu book is drawn out of the shelf, and how clearly the logo shows.</summary>
    readonly float[] _pull = new float[8];
    readonly FriendsPanel _friends;
    float _logoA = 1;
    float _pictureT;
    bool _pictured;
    Func<IScene>? _next;

    public TitleScene(HighmeadowGame g, TitleBackdrop? bg = null)
    {
        _g = g;
        _bg = bg ?? new TitleBackdrop(g);
        _bg.Lift = 0.62f;
        if (g.Dev.IsShot || bg != null) _fadeIn = 0;

        // Bring a farm from before worlds existed into the list, once.
        if (!g.IsDevRun && Worlds.ImportOldSave() != null)
            _note = "Your farm from before is waiting in the world list.";
        RefreshWorlds();

        _settings = new SettingsMenu(g, inGame: false);
        NoticeBoard.Season = -1;      // we're indoors: nothing grows on the boards here
        SettingsMenu.GetReady();
        FriendsPanel.GetReady();
        _friends = new FriendsPanel(g) { JoinWorld = code => _g.SwitchTo(new JoinScene(_g, _bg, code)) };
        g.Friends.World = "";
        g.Friends.Code = "";
        if (g.Dev.Menu == "friends") _friends.Open();
        if (g.Dev.Menu is "settings" or "account" or "accounttab" or "screentab" or "soundtab" or "songs" or "chattab" or "envtab" or "mictab")
        {
            _settings.Open();
            _inSettings = true;
            if (g.Dev.Menu is "account" or "accounttab") _settings.DevAccount(g.Dev.Menu == "account");
            if (g.Dev.Menu == "screentab") _settings.DevTab(1);
            if (g.Dev.Menu == "chattab") _settings.DevTab(SettingsMenu.OnlineTab, 10);
            if (g.Dev.Menu == "envtab") _settings.DevTab(SettingsMenu.EnvironmentTab);
            if (g.Dev.Menu == "mictab") _settings.DevTab(SettingsMenu.OnlineTab, 4);
            if (g.Dev.Menu == "songs") _settings.OpenSongs();
        }
        if (g.Dev.Menu == "worlds") _inWorlds = true;

        // The installed game looks for a new version once per start, without bothering anyone if it can't.
        if (!g.Dev.IsShot && Updater.AppBundlePath != null && g.Updater.Stage == UpdateStage.Idle)
            g.Updater.Check(quiet: true);
    }

    void RefreshWorlds()
    {
        _worlds = _g.IsDevRun ? new List<WorldInfo>() : Worlds.List();
        if (_g.Dev.IsShot && _g.Dev.Menu == "worlds")
        {
            // Sample worlds, so the list can be seen in screenshots.
            _worlds = new List<WorldInfo>
            {
                new() { Id = "a", Name = "Highmeadow", Year = 1, Season = Season.Summer, Day = 12, Gold = 2140, LastPlayed = DateTime.Now },
                new() { Id = "b", Name = "Frostpine Hollow", Year = 2, Season = Season.Winter, Day = 3, Gold = 8800, LastPlayed = DateTime.Now.AddDays(-2),
                        Look = Appearance.Random(new Random(4)) },
                new() { Id = "c", Name = "Ember Vale", Year = 1, Season = Season.Spring, Day = 1, Gold = 500, LastPlayed = DateTime.Now.AddDays(-9),
                        Look = Appearance.Random(new Random(9)) },
            };
        }
        _options.Clear();
        if (_worlds.Count > 0)
        {
            _options.Add("Continue");
            _options.Add("Worlds");
        }
        _options.Add("New world");
        _options.Add("Join a friend");
        _options.Add("Friends");
        _options.Add("Settings");
        _options.Add("Quit");
        _sel = Math.Clamp(_sel, 0, _options.Count - 1);
        _worldSel = Math.Clamp(_worldSel, 0, Math.Max(0, _worlds.Count - 1));
    }

    static int Cx => HighmeadowGame.ViewW / 2;

    /// <summary>Menu book i on the shelf.</summary>
    Rectangle Row(int i) => TitleRoom.Book(i, _options.Count);

    static Rectangle WorldsBox => Ui.Center(300, 196);

    static Rectangle WorldRow(int i) => new(WorldsBox.X + 12, WorldsBox.Y + 30 + i * 24, WorldsBox.Width - 24, 22);

    static Rectangle DeleteButton => new(WorldsBox.X + 12, WorldsBox.Bottom - 22, 70, 14);
    static Rectangle BackButton => new(WorldsBox.Right - 82, WorldsBox.Bottom - 22, 70, 14);

    public void Update(float dt)
    {
        _fadeIn = Math.Max(0, _fadeIn - dt * 1.2f);
        // The picture for the way into the world played last is painted while the title is up.
        if (_fadeIn <= 0) _pictureT += dt;
        if (!_g.IsDevRun && _pictureT > 0.6f && !_pictured)
        {
            _pictured = true;
            var last = _worlds.FirstOrDefault();
            SceneryView.GetReady(last?.Look ?? new Appearance(), last?.Season, cover: GrowingRow.Room);
        }
        // Then, with nothing else to do, the one for the next start of the game.
        if (!_g.IsDevRun && _pictureT > 2)
        {
            var last = _worlds.FirstOrDefault();
            SceneryView.KeepForNextStart(last?.Look ?? new Appearance(), last?.Season, GrowingRow.Room);
        }
        bool onShelf = !_inWorlds && !_inSettings && !_confirmDelete && !_friends.IsOpen;
        for (int i = 0; i < _pull.Length; i++)
            _pull[i] += ((i == _sel && onShelf ? 1 : 0) - _pull[i]) * Math.Min(1, dt * 14);
        _logoA += ((onShelf ? 1 : 0) - _logoA) * Math.Min(1, dt * 10);
        _bg.Update(dt, _fadeOut >= 0 ? 1 - _fadeOut : 1);
        _g.Typing = false;

        if (_fadeOut >= 0)
        {
            _fadeOut += dt * 2.2f;
            if (_fadeOut >= 1 && _next != null)
            {
                try
                {
                    _g.SwitchTo(LoadingScene.Showing(_g, _next()));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException
                                               or InvalidDataException or KeyNotFoundException)
                {
                    _error = "That world couldn't be read: " + ex.Message;
                    _fadeOut = -1;
                }
                _next = null;
            }
            return;
        }

        var input = _g.Input;
        while (_g.Friends.News.TryDequeue(out var news)) _note = news.Text;
        if (_friends.IsOpen)
        {
            _friends.Update(dt);
            return;
        }
        if (_inSettings)
        {
            _inSettings = _settings.Update(dt);
            return;
        }
        if (_confirmDelete)
        {
            int c = _confirm.Update(input, n => _g.Audio.Play(n));
            if (c == 0 && _worldSel < _worlds.Count)
            {
                try
                {
                    if (!_g.IsDevRun) Worlds.Delete(_worlds[_worldSel].Id);
                    _note = $"{_worlds[_worldSel].Name} was deleted.";
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _error = "Couldn't delete it: " + ex.Message;
                }
                RefreshWorlds();
                if (_worlds.Count == 0) _inWorlds = false;
            }
            if (c != -1) _confirmDelete = false;
            return;
        }
        if (_inWorlds)
        {
            UpdateWorlds();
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
                var latest = _worlds[0].Id;
                Start(() => PlayScene.LoadWorld(_g, latest), _worlds[0]);
                break;
            case "Worlds":
                _inWorlds = true;
                _worldSel = 0;
                _worldScroll = 0;
                _worldScrollF = 0;
                break;
            case "New world":
                _g.SwitchTo(new NewWorldScene(_g, _bg));
                break;
            case "Join a friend":
                _g.SwitchTo(new JoinScene(_g, _bg));
                break;
            case "Friends":
                _friends.Open();
                break;
            case "Settings":
                _settings.Open(_g.Updater.Stage == UpdateStage.Available ? SettingsMenu.UpdateRow : 0);
                _inSettings = true;
                break;
            case "Quit":
                _g.Exit();
                break;
        }
    }

    void UpdateWorlds()
    {
        var input = _g.Input;
        if (input.Cancel || (input.LeftPressed && BackButton.Contains(input.Mouse)))
        {
            _inWorlds = false;
            _g.Audio.Play("menu");
            return;
        }
        int before = _worldSel;
        if (input.MenuUp) _worldSel = Math.Max(0, _worldSel - 1);
        if (input.MenuDown) _worldSel = Math.Min(_worlds.Count - 1, _worldSel + 1);
        if (input.Wheel != 0) _worldScroll = Math.Clamp(_worldScroll - input.Wheel, 0, Math.Max(0, _worlds.Count - ListRows));
        bool pick = input.Confirm || input.InteractPressed;
        for (int i = 0; i < Math.Min(ListRows, _worlds.Count - _worldScroll); i++)
        {
            if (!WorldRow(i).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _worldSel = _worldScroll + i;
            if (input.LeftPressed) pick = true;
        }
        if (_worldSel < _worldScroll) _worldScroll = _worldSel;
        if (_worldSel >= _worldScroll + ListRows) _worldScroll = _worldSel - ListRows + 1;
        if (_worldSel != before) _g.Audio.Play("select");
        Scroller.Ease(ref _worldScrollF, _worldScroll, 1 / 60f);

        bool delete = input.Pressed(Keys.Delete) || input.Pressed(Keys.Back) || (input.LeftPressed && DeleteButton.Contains(input.Mouse));
        if (delete && _worlds.Count > 0)
        {
            _confirm.Open($"Delete {_worlds[_worldSel].Name} for good?", 1, "Delete", "Keep it");
            _confirmDelete = true;
            _g.Audio.Play("menu");
            return;
        }
        if (pick && _worlds.Count > 0)
        {
            _g.Audio.Play("menu");
            var id = _worlds[_worldSel].Id;
            Start(() => PlayScene.LoadWorld(_g, id), _worlds[_worldSel]);
        }
    }

    void Start(Func<IScene> next, WorldInfo world)
    {
        _next = next;
        _fadeOut = 0;
        if (!_g.IsDevRun) SceneryView.GetReady(world.Look, world.Season, cover: GrowingRow.Room);
    }

    public void Draw(SpriteBatch sb)
    {
        var f = Gfx.Font;
        float t = _bg.Time;
        _bg.Draw(sb);

        sb.Begin(samplerState: SamplerState.PointClamp);
        TitleRoom.Draw(sb, t, _options, _sel, _pull, !_inWorlds && !_inSettings && !_confirmDelete && !_friends.IsOpen, _bg.Sky);
        int vw = HighmeadowGame.ViewW;

        if (_inWorlds) DrawWorlds(sb);
        else
        {
            // Notes and news down in the bottom right, under the window.
            string? line = _error ?? _note;
            int noteY = HighmeadowGame.ViewH - 40;
            if (line != null)
            {
                var color = _error != null ? Hex(0xFFB3A0) : Hex(0xFFF3D6);
                var ls = f.Wrap(line, 240);
                for (int i = 0; i < ls.Count; i++)
                    f.DrawOutlined(sb, ls[i], new Vector2(vw - 8 - f.Measure(ls[i]), noteY - (ls.Count - 1 - i) * 10), color, Hex(0x3A1A1A));
            }
            else if (_g.Updater.Stage == UpdateStage.Available && !_inSettings)
            {
                string news = $"Version {Updater.VersionText(_g.Updater.Latest!.Version)} is out! Open Settings to update.";
                int nw = f.Measure(news) + 16;
                var banner = new Rectangle(vw - 8 - nw, noteY - 4, nw, 15);
                sb.Fill(new Rectangle(banner.X + 1, banner.Y, banner.Width - 2, banner.Height), Hex(0x2A1E22));
                sb.Fill(new Rectangle(banner.X, banner.Y + 1, banner.Width, banner.Height - 2), Hex(0x2A1E22));
                sb.Fill(new Rectangle(banner.X + 1, banner.Y + 1, banner.Width - 2, banner.Height - 2), Hex(0x3F8236));
                f.Draw(sb, news, new Vector2(banner.X + 8, banner.Y + 4), Hex(0xFFF3D6));
            }
        }

        int vh = HighmeadowGame.ViewH;
        string hint = "M mute  ·  F11 fullscreen";
        string ver = "Highmeadow v" + Updater.VersionText(Updater.CurrentVersion);
        f.Draw(sb, hint, new Vector2(vw - 8 - f.Measure(hint), vh - 24), Color.White * 0.75f);
        f.Draw(sb, ver, new Vector2(vw - 8 - f.Measure(ver), vh - 13), Color.White * 0.9f);

        if (_inSettings) _settings.Draw(sb, t);
        _friends.Draw(sb, t);
        NoticeBoard.Finish(sb);
        if (_confirmDelete) _confirm.Draw(sb, t, 0.5f);

        float fade = Math.Max(_fadeIn, Math.Max(0, _fadeOut));
        if (fade > 0) sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, vh), Color.Black * Math.Min(1, fade));
        sb.End();
    }

    void DrawWorlds(SpriteBatch sb)
    {
        var f = Gfx.Font;
        var box = WorldsBox;
        Ui.Dim(sb, 0.25f);
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 3, "Your worlds");
        Ui.Rule(sb, box.X + 12, box.Y + 22, box.Width - 24);
        // The rows glide as the list scrolls, cut off cleanly at its edges.
        Scroller.BeginClip(sb, new Rectangle(box.X, WorldRow(0).Y - 1, box.Width, ListRows * 24));
        int from = Math.Max(0, (int)MathF.Floor(_worldScrollF));
        for (int idx = from; idx < Math.Min(_worlds.Count, from + ListRows + 1); idx++)
        {
            var w = _worlds[idx];
            var r = WorldRow(0);
            r.Y += (int)MathF.Round((idx - _worldScrollF) * 24);
            bool sel = idx == _worldSel;
            if (sel) sb.Fill(r, Hex(0xFFE7A8));
            // A little portrait of the farmer who lives there: head and shoulders.
            sb.Draw(Art.Sprites.FarmerSheet(w.Look), new Vector2(r.X + 3, r.Y + 1), CropHead(Art.Sprites.FarmerFrame(0, 0)), Color.White);
            f.Draw(sb, w.Name, new Vector2(r.X + 24, r.Y + 2), Gfx.TextDark);
            string when = $"Year {w.Year}, {w.Season} {w.Day}  ·  {w.Gold}g";
            f.Draw(sb, when, new Vector2(r.X + 24, r.Y + 12), Gfx.TextMid);
            string played = Ago(w.LastPlayed);
            f.Draw(sb, played, new Vector2(r.Right - 4 - f.Measure(played), r.Y + 2), Ui.Muted);
        }
        Scroller.EndClip(sb);
        Scroller.Bar(sb, new Rectangle(box.Right - 10, WorldRow(0).Y, 3, ListRows * 24 - 2), _worldScrollF, ListRows, _worlds.Count);

        Button(sb, DeleteButton, "Delete", Hex(0xC0392B));
        Button(sb, BackButton, "Back", Gfx.TextDark);
        Ui.Hints(sb, box.Right - 12, box.Bottom + 6, ("Enter", "Play"), ("Del", "Delete"), ("Esc", "Back"));
    }

    static Rectangle CropHead(Rectangle frame) => new(frame.X, frame.Y, frame.Width, Math.Min(frame.Height, 20));

    /// <summary>Nothing extra at full resolution: the logo is the game's icon now, and the top shelf holds keepsakes.</summary>
    /// <summary>
    /// The game's name on the top shelf, in the old title's colours: cream letters, a dark outline and a soft navy
    /// shadow. It tilts slowly from side to side and now and then swells and settles, drawn at full resolution with
    /// crisp pixels. It fades while a panel is open over the shelf.
    /// </summary>
    public void DrawHiRes(SpriteBatch sb, Rectangle view)
    {
        float a = _logoA * (1 - Math.Min(1, Math.Max(_fadeIn, Math.Max(0, _fadeOut))));
        if (a <= 0.01f) return;
        const string name = "Highmeadow";
        var area = TitleRoom.TitleArea;
        var f = Gfx.Font;
        float sx = view.Width / (float)HighmeadowGame.ViewW, sy = view.Height / (float)HighmeadowGame.ViewH;
        // As big as the shelf allows, in view pixels per font pixel.
        float fit = Math.Min(area.Width * 0.88f / f.Measure(name), (area.Height - 16) / 9f);
        float t = _bg.Time;
        float turn = MathF.Sin(t * 0.55f) * 0.06f;
        float zoom = 1 + 0.05f * MathF.Sin(t * 0.31f) + 0.03f * MathF.Sin(t * 0.83f + 1);
        var mid = new Vector2(view.X + (area.X + area.Width / 2f) * sx, view.Y + (area.Y + (area.Height - 12) / 2f + 1) * sy);
        float scale = fit * zoom * sx;
        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp);
        f.DrawTurned(sb, name, mid + new Vector2(2, 3) * fit * sx * 0.5f, scale, turn, new Color(20, 30, 60) * (0.45f * a));
        f.DrawTurned(sb, name, mid, scale, turn, Hex(0xFFF6DE) * a, Hex(0x3A2A3A) * a);
        sb.End();
        sb.Begin(samplerState: SamplerState.LinearClamp);
    }

    void Button(SpriteBatch sb, Rectangle r, string text, Color color)
    {
        bool hover = r.Contains(_g.Input.Mouse);
        sb.Fill(r, hover ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
        sb.Border(r, Hex(0x7A5636));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 3), color);
    }

    static string Ago(DateTime when)
    {
        var d = DateTime.Now - when;
        if (d.TotalMinutes < 2) return "just now";
        if (d.TotalHours < 1) return $"{(int)d.TotalMinutes} min ago";
        if (d.TotalDays < 1) return $"{(int)d.TotalHours} h ago";
        if (d.TotalDays < 2) return "yesterday";
        return $"{(int)d.TotalDays} days ago";
    }
}

/// <summary>The drifting valley behind the title screen and the new-world screens, with the music.</summary>
public sealed class TitleBackdrop
{
    readonly HighmeadowGame _g;
    readonly GameState _s;
    readonly MeadowView _view = new();
    public float Time { get; private set; }
    /// <summary>The weather outside: 1 rain, 2 snow, 0 neither.</summary>
    public int Sky => _s.Weather == Weather.Rain ? 1 : _s.Weather == Weather.Snow ? 2 : 0;
    /// <summary>How high the view sits over the horizon (the title room lifts it, so its window shows more peaks and sky).</summary>
    public float Lift { get; set; } = 0.45f;

    public TitleBackdrop(HighmeadowGame g)
    {
        _g = g;
        _s = GameState.NewGame(77);
        var d = g.Dev;
        _s.Clock.Minutes = d.Hour is { } h ? (int)(h * 6) * 10 : 8 * 60;
        // Outside the title room's window it's sometimes raining, sometimes snowing (in winter).
        if (!d.IsShot)
        {
            int roll = Random.Shared.Next(8);
            if (roll < 2) { _s.Weather = Weather.Rain; _s.Clock.Season = (Season)Random.Shared.Next(3); }
            else if (roll < 4) { _s.Weather = Weather.Snow; _s.Clock.Season = Season.Winter; }
            else _s.Clock.Season = (Season)Random.Shared.Next(3);
        }
        if (d.Season is { } season) _s.Clock.Season = season;
        if (d.Weather is { } weather) _s.Weather = weather;
        _view.Ambient.Reset(Cam(0));
    }

    /// <summary>A slow drift along the valley, high enough to see the peaks.</summary>
    Vector2 Cam(float t)
    {
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        float span = WorldGen.Width * World.Tile - vw;
        float x = span * (0.5f - 0.5f * MathF.Cos(t * 0.018f));
        float horizon = _s.World.Horizon * World.Tile;
        float y = Math.Min(WorldGen.Height * World.Tile - vh, horizon - vh * Lift);
        return new Vector2(MathF.Round(x * 0.75f), MathF.Round(y));
    }

    public void Update(float dt, float musicLevel)
    {
        Time += dt;
        _view.Backdrop.Look = SkyLook.From(Settings.Current);
        _view.Update(dt, _s, Cam(Time), Vector2.Zero);
        _g.Audio.Echo = false;
        _g.Audio.Update(dt, new MusicContext(true, 9, _s.Clock.Season, _s.Weather == Weather.Rain, _s.Weather == Weather.Snow, false),
            _s.Weather == Weather.Rain, _s.Weather == Weather.Snow, false, musicLevel);
    }

    public void Draw(SpriteBatch sb) => _view.Draw(sb, _s, Cam(Time), Time, Array.Empty<IActor>(), null, brunoHere: false);

    public static void DrawTitle(SpriteBatch sb, float t)
    {
        var f = Gfx.Font;
        int cx = HighmeadowGame.ViewW / 2;
        const string title = "Highmeadow";
        const int scale = 4;
        int tw = f.Measure(title) * scale;
        float bob = MathF.Round(MathF.Sin(t * 1.2f) * 1.5f);
        var pos = new Vector2(cx - tw / 2, (int)(HighmeadowGame.ViewH * 0.14f) + bob);
        f.Draw(sb, title, pos + new Vector2(2, 3), new Color(20, 30, 60) * 0.45f, scale);
        f.DrawOutlined(sb, title, pos, Hex(0xFFF6DE), Hex(0x3A2A3A), scale);
        string sub = "a cozy farm in the mountains";
        f.DrawOutlined(sb, sub, new Vector2(cx - f.Measure(sub) / 2, pos.Y + 42), Hex(0xFFE7A8), Hex(0x3A2A3A));
    }
}
