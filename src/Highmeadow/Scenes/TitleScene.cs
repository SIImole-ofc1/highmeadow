using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The title. The view sinks out of the sky to a hill above the valley, where your farmer sits under an old oak with the
/// cat; the name comes down letter by letter, and the menu tumbles from its bough. Its pages open over the same view,
/// and when a world is opened, we fly off over the valley towards the village.
/// </summary>
public sealed class TitleScene : IScene, IPictureScene
{
    enum Page { Menu, Worlds, Settings, Friends, Pictures }

    readonly HighmeadowGame _g;
    readonly TitleStage _stage;
    readonly ChoiceBox _confirm = new();
    readonly SettingsMenu _settings;
    readonly FriendsPanel _friends;
    readonly WorldLine _line;
    readonly PictureShelf _shelf;
    List<WorldInfo> _worlds = new();
    Page _page;
    bool _confirmDelete;
    string? _error, _note;
    float _noteT, _fadeIn = 1, _pictureT, _small;
    bool _pictured, _printed;
    int _devFly, _devStep;
    Func<IScene>? _next;

    /// <summary>arriving: at the start of the game, when there's time for a look at the sky first.</summary>
    public TitleScene(HighmeadowGame g, TitleStage? stage = null, bool arriving = false)
    {
        _g = g;
        // Bring a farm from before worlds existed into the list, once.
        if (!g.IsDevRun && Worlds.ImportOldSave() != null)
            _note = "Your farm from before is waiting in the world list.";
        _stage = stage ?? new TitleStage(g, arriving || g.Dev.Menu == "arrive");
        if (stage != null || g.Dev.IsShot) _fadeIn = 0;
        NoticeBoard.Season = (int)_stage.Season;
        _line = new WorldLine(g);
        _shelf = new PictureShelf(g, new(_stage.Farmer, _stage.Season));
        RefreshWorlds();

        _settings = new SettingsMenu(g, inGame: false);
        SettingsMenu.GetReady();
        FriendsPanel.GetReady();
        _friends = new FriendsPanel(g) { JoinWorld = code => { _stage.Clear(); _g.SwitchTo(new JoinScene(_g, _stage, code)); } };
        g.Friends.World = "";
        g.Friends.Code = "";
        DevPage(g.Dev.Menu);
        if (g.Dev.Menu == "fly") _devFly = 40;
        if (_page == Page.Menu) _stage.Show(atOnce: (g.Dev.IsShot || g.Dev.Perf > 0) && g.Dev.Menu is not ("arrive" or "drop"));
        _small = _stage.Open ? 1 : 0;

        // The installed game looks for a new version once per start, without bothering anyone if it can't.
        if (!g.Dev.IsShot && Updater.AppBundlePath != null && g.Updater.Stage == UpdateStage.Idle)
            g.Updater.Check(quiet: true);
    }

    /// <summary>For screenshots: straight to one of the pages.</summary>
    void DevPage(string? menu)
    {
        switch (menu)
        {
            case { } m when m.StartsWith("pictures"):
                if (m.Length > 9) Settings.Current.TitlePicture = TitlePictures.Named(m[9..]);
                OpenPictures();
                break;
            case "friends":
                _friends.Open();
                _page = Page.Friends;
                break;
            case "worlds" or "worlds2" or "worlddelete":
                OpenWorlds();
                if (menu == "worlds2") _line.Go(2);
                if (menu == "worlddelete") AskDelete();
                break;
            case "settings" or "account" or "accounttab" or "screentab" or "soundtab" or "songs" or "chattab" or "envtab" or "mictab":
                _settings.Open();
                _page = Page.Settings;
                if (menu is "account" or "accounttab") _settings.DevAccount(menu == "account");
                if (menu == "screentab") _settings.DevTab(1);
                if (menu == "chattab") _settings.DevTab(SettingsMenu.OnlineTab, 10);
                if (menu == "envtab") _settings.DevTab(SettingsMenu.EnvironmentTab);
                if (menu == "mictab") _settings.DevTab(SettingsMenu.OnlineTab, 4);
                if (menu == "songs") _settings.OpenSongs();
                break;
        }
    }

    void RefreshWorlds()
    {
        _worlds = _g.IsDevRun ? new List<WorldInfo>() : Worlds.List();
        if (_g.Dev.IsShot && _g.Dev.Menu != "noworlds")
        {
            // Sample worlds, so that they can be seen in screenshots.
            _worlds = new List<WorldInfo>
            {
                new() { Id = "a", Name = "Highmeadow", Year = 1, Season = _stage.Season, Day = 12, Gold = 2140, LastPlayed = DateTime.Now },
                new() { Id = "b", Name = "Frostpine Hollow", Year = 2, Season = Season.Winter, Day = 3, Gold = 8800, LastPlayed = DateTime.Now.AddDays(-2), Look = Appearance.Random(new Random(4)) },
                new() { Id = "c", Name = "Ember Vale", Year = 1, Season = Season.Fall, Day = 21, Gold = 500, LastPlayed = DateTime.Now.AddDays(-9), Look = Appearance.Random(new Random(9)) },
                new() { Id = "d", Name = "Tillie's Rest", Year = 4, Season = Season.Spring, Day = 1, Gold = 31250, LastPlayed = DateTime.Now.AddDays(-40), Look = Appearance.Random(new Random(12)) },
            };
        }
        _line.Set(_worlds);
        SetMenu();
    }

    static readonly PadPage WorldsPad = new(LB: Microsoft.Xna.Framework.Input.Keys.Left, RB: Microsoft.Xna.Framework.Input.Keys.Right, Y: Microsoft.Xna.Framework.Input.Keys.Delete);
    public PadPage? Pad => _page switch { Page.Friends => _friends.Pad, Page.Settings => _settings.Pad, Page.Worlds when !_confirmDelete => WorldsPad, Page.Pictures => PicturesPad, Page.Menu => MenuPad, _ => PadPage.Menu };
    static readonly PadPage PicturesPad = new(LB: Microsoft.Xna.Framework.Input.Keys.PageUp, RB: Microsoft.Xna.Framework.Input.Keys.PageDown), MenuPad = new(Y: Microsoft.Xna.Framework.Input.Keys.B);

    /// <summary>What's on the boards: the world played last is on the big one, if there is any.</summary>
    void SetMenu()
    {
        var all = new List<BoughMenu.Entry>();
        if (_worlds.FirstOrDefault() is { } last)
        {
            all.Add(new("Continue", last.Name, $"{last.Season} {last.Day}, year {last.Year}"));
            all.Add(new("Worlds"));
        }
        all.Add(new("New world"));
        all.Add(new("Join a friend"));
        all.Add(new("Friends", Count: _g.Friends.UnreadAll + _g.Friends.Incoming.Count));
        all.Add(new("Settings", Count: _g.Updater.Stage == UpdateStage.Available ? 1 : 0));
        all.Add(new("Quit"));
        _stage.Set(all.ToArray());
    }

    public void Update(float dt)
    {
        _fadeIn = Math.Max(0, _fadeIn - dt * 1.6f);
        _g.Typing = false;
        _stage.Update(dt, 1 - _stage.Gone);
        GetPicturesReady(dt);
        _small = Math.Clamp(_small + dt * (_page == Page.Menu && _stage.Open && !_stage.Flying ? 1.6f : -4), 0, 1);
        while (_g.Friends.News.TryDequeue(out var news)) Tell(news.Text);
        if (_note != null && (_noteT += dt) > 9 && _page == Page.Menu) _note = null;
        _shelfUp = _shelf.Update(dt, _stage.Painting, (name, volume) => _g.Audio.Play(name, volume, 0.06f));
        _line.Update(dt, _page == Page.Worlds && !_confirmDelete, (name, volume) => _g.Audio.Play(name, volume, 0.06f));

        if (_devFly > 0 && --_devFly == 0) _stage.SetOff();
        if (_g.Dev.Menu == "toworlds")
        {
            // (To the worlds and back again, for films.)
            if (++_devStep == 10) Pick("Worlds");
            if (_devStep == 130) { _line.Shut(); BackToMenu(); }
        }
        if (_stage.Flying)
        {
            if (_stage.Gone >= 1 && _next != null) SetOff();
            return;
        }
        switch (_page)
        {
            case Page.Friends:
                _friends.Update(dt);
                if (!_friends.IsOpen) BackToMenu();
                return;
            case Page.Settings:
                if (!_settings.Update(dt)) BackToMenu();
                return;
            case Page.Worlds:
                UpdateWorlds();
                return;
            case Page.Pictures:
                if (_shelfUp) return;
                _stage.Bare = false;
                BackToMenu();
                return;
        }
        SetMenu();
        // On the way down to the hill, any key gets us there sooner.
        if (_stage.Hurry()) return;
        if (_stage.Open)
        {
            bool over = _g.Input.MouseInView && PicturesButton.Contains(_g.Input.Mouse);
            if (over && !_overButton) _g.Audio.Play("signtick", 0.35f, 0.06f);
            _overButton = over;
            if (_g.Input.Pressed(Keys.B) || over && _g.Input.LeftPressed) { OpenPictures(); return; }
        }
        int c = _stage.Choose();
        if (c >= 0) Pick(_stage.Menu[c].Name);
    }

    // ───────────────────────── What's behind the menu ─────────────────────────

    /// <summary>What has been chosen for behind the menu is still being painted.</summary>
    public bool Painting => _stage.Painting;
    /// <summary>The time of year on the title just now.</summary>
    public Season Season => _stage.Season;
    bool _shelfUp, _overButton;
    const string ButtonText = "Background";
    /// <summary>The small board in the corner that opens the shelf of pictures.</summary>
    static Rectangle PicturesButton
    {
        get
        {
            int w = 6 + 15 + 4 + Gfx.Font.Measure(ButtonText) + 5 + Gfx.KeyCapWidth("B") + 6;
            return new Rectangle(HighmeadowGame.ViewW - 8 - w, HighmeadowGame.ViewH - 34, w, 17);
        }
    }

    void OpenPictures()
    {
        _page = Page.Pictures;
        _stage.Clear(away: true);
        _stage.Bare = true;
        _shelf.Open();
        _g.Audio.Play("signpick", 0.5f, 0.06f);
    }

    void DrawButton(SpriteBatch sb, float a)
    {
        var r = PicturesButton;
        Ui.Plank(sb, r, a);
        if (_overButton) sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xFFD890) * (0.16f * a));
        // A small picture in a gilded frame: sky, sun, a hill.
        int x = r.X + 6, y = r.Y + 3;
        sb.Fill(new Rectangle(x, y, 15, 11), Hex(0x2A170D) * a);
        sb.Fill(new Rectangle(x + 1, y + 1, 13, 9), Hex(0xE0A63C) * a);
        sb.Fill(new Rectangle(x + 2, y + 2, 11, 7), Hex(0x8CC8EC) * a);
        sb.Fill(new Rectangle(x + 9, y + 3, 2, 2), Hex(0xFFF2B0) * a);
        sb.Fill(new Rectangle(x + 2, y + 7, 11, 2), Hex(0x5C9A3E) * a);
        sb.Fill(new Rectangle(x + 3, y + 6, 5, 1), Hex(0x5C9A3E) * a);
        Gfx.Font.Draw(sb, ButtonText, new Vector2(x + 19, r.Y + 5), Hex(_overButton ? 0xFFFFFFu : 0xFFF3D6) * a);
        if (a > 0.6f) sb.KeyCap(new Vector2(r.Right - 6 - Gfx.KeyCapWidth("B"), r.Y + 3), "B");
    }

    void Tell(string text) => (_note, _noteT) = (text, 0);

    void BackToMenu()
    {
        _page = Page.Menu;
        _stage.Show();
    }

    void Pick(string name)
    {
        _error = null;
        switch (name)
        {
            case "Continue":
                Play(_worlds[0]);
                break;
            case "Worlds":
                OpenWorlds();
                break;
            case "New world":
                _stage.Clear();
                _g.SwitchTo(new NewWorldScene(_g, _stage));
                break;
            case "Join a friend":
                _stage.Clear();
                _g.SwitchTo(new JoinScene(_g, _stage));
                break;
            case "Friends":
                _stage.Clear();
                _friends.Open();
                _page = Page.Friends;
                break;
            case "Settings":
                _stage.Clear();
                _settings.Open(_g.Updater.Stage == UpdateStage.Available ? SettingsMenu.UpdateRow : 0);
                _page = Page.Settings;
                break;
            case "Quit":
                _g.Exit();
                break;
        }
    }

    // ───────────────────────── Off into a world ─────────────────────────

    void Play(WorldInfo world)
    {
        var id = world.Id;
        _next = () => PlayScene.LoadWorld(_g, id);
        if (_g.IsDevRun) _next = null;
        else SceneryView.GetReady(world.Look, world.Season, cover: GrowingRow.Room);
        _stage.SetOff();
    }

    void SetOff()
    {
        try
        {
            var to = LoadingScene.Showing(_g, _next!());
            _stage.Drop();
            _g.SwitchTo(to);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException
                                       or InvalidDataException or KeyNotFoundException)
        {
            _error = "That world couldn't be read: " + ex.Message;
            _stage.Land();
        }
        _next = null;
    }

    /// <summary>The picture for the way into the world played last is painted while the title is up.</summary>
    void GetPicturesReady(float dt)
    {
        if (_g.IsDevRun || !_stage.Ready) return;
        _pictureT += dt;
        var last = _worlds.FirstOrDefault();
        if (_pictureT > 0.6f && !_pictured)
        {
            _pictured = true;
            SceneryView.GetReady(last?.Look ?? new Appearance(), last?.Season, cover: GrowingRow.Room);
        }
        // Then the photographs of the worlds; and with nothing else to do, the picture for the next start of the game.
        if (_pictureT > 1.2f && !_printed) { _printed = true; _line.GetReady(); }
        if (_pictureT > 2) SceneryView.KeepForNextStart(last?.Look ?? new Appearance(), last?.Season, GrowingRow.Room);
    }

    // ───────────────────────── The worlds ─────────────────────────

    void OpenWorlds()
    {
        _page = Page.Worlds;
        _stage.Clear(away: true);
        _line.Open();
    }

    void AskDelete()
    {
        _confirm.Open($"Delete {_worlds[_line.Selected].Name} for good?", 1, "Delete", "Keep it");
        _confirmDelete = true;
        _g.Audio.Play("menu");
    }

    void UpdateWorlds()
    {
        if (_confirmDelete)
        {
            int c = _confirm.Update(_g.Input, n => _g.Audio.Play(n));
            if (c == 0 && _line.Selected < _worlds.Count)
            {
                try
                {
                    if (!_g.IsDevRun) Worlds.Delete(_worlds[_line.Selected].Id);
                    Tell($"{_worlds[_line.Selected].Name} was deleted.");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _error = "Couldn't delete it: " + ex.Message;
                }
                RefreshWorlds();
                if (_worlds.Count == 0) { _line.Shut(); BackToMenu(); }
            }
            if (c != -1) _confirmDelete = false;
            return;
        }
        switch (_line.Choose(_g.Input, (name, volume) => _g.Audio.Play(name, volume, 0.06f)))
        {
            case WorldLine.Wish.Play:
                _line.Shut();
                Play(_worlds[_line.Selected]);
                break;
            case WorldLine.Wish.Delete:
                AskDelete();
                break;
            case WorldLine.Wish.Back:
                _line.Shut();
                BackToMenu();
                break;
        }
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void DrawUnder(SpriteBatch sb, Rectangle view)
    {
        _stage.Draw(sb, view);
        _line.Draw(sb, view);
    }

    public void Draw(SpriteBatch sb)
    {
        var f = Gfx.Font;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        sb.Begin(samplerState: SamplerState.PointClamp);
        // Small print in the corner, notes above it.
        var dark = Hex(0x1C1218);
        float small = 0.86f * _small;
        string print = $"v{Updater.VersionText(Updater.CurrentVersion)}   ·   {(Pads.InUse ? "Mute and fullscreen are in the settings" : "M mute   ·   F11 fullscreen")}";
        if (_small > 0 && !_stage.Flying) DrawButton(sb, _small);
        f.DrawOutlined(sb, print, new Vector2(vw - 8 - f.Measure(print), vh - 13), Hex(0xFFF3D6) * small, dark * small);
        string? line = _error ?? _note ?? (_g.Updater.Stage == UpdateStage.Available ? $"Version {Updater.VersionText(_g.Updater.Latest!.Version)} is out! Open Settings to update." : null);
        if (line != null && !_stage.Flying && _page != Page.Pictures)
        {
            var color = _error != null ? Hex(0xFFB3A0) : _note != null ? Hex(0xFFF3D6) : Hex(0xFFD86A);
            var ls = f.Wrap(line, 240);
            for (int i = 0; i < ls.Count; i++) f.DrawOutlined(sb, ls[i], new Vector2(vw - 8 - f.Measure(ls[i]), vh - (_page == Page.Menu ? 48 : 28) - (ls.Count - 1 - i) * 11), color, dark);
        }
        if (_page == Page.Worlds) _line.DrawWords(sb);
        _shelf.Draw(sb, _stage.Painting, _stage.Time);
        if (_page == Page.Settings) _settings.Draw(sb, _stage.Time);
        if (_page == Page.Friends) _friends.Draw(sb, _stage.Time);
        NoticeBoard.Finish(sb);
        if (_confirmDelete) _confirm.Draw(sb, _stage.Time, 0.5f);
        float fade = Math.Max(_fadeIn, _stage.Gone);
        if (fade > 0) sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * Math.Min(1, fade));
        sb.End();
    }
}
