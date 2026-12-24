using Highmeadow.Art.Scenery;
using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// What the title is played on, and everything that's opened from it: the valley as it lies below the old oak (see
/// <see cref="Overlook"/>), in the season of the world played last and in the light of this very hour, or the picture
/// the player has chosen instead (see <see cref="TitlePictures"/>) behind the oak's bough, or under a beam if it's
/// indoors; the menu on its ropes and the name above it; the music, the birds and the wind. One stage is handed on from
/// scene to scene, so that nothing jumps when a page is opened.
/// </summary>
public sealed class TitleStage
{
    /// <summary>What there is to see: whose farmer is in it, the time of year and of day, the weather, and which picture (-1: the valley).</summary>
    sealed record Look(Appearance Farmer, Season Season, Daylight Light, bool Rain, int Picture = -1)
    {
        public Scene? Scene => Picture < 0 ? null : Scenery.All[Picture];
        public OverlookView.Sight Sight => Scene is { } s ? new(Farmer, Season, Light, Rain, s.Inside ? Around.Beam : Around.Bough, s.Light) : new(Farmer, Season, Light, Rain);
    }

    static Look? _ready;
    /// <summary>The picture for "a new one every time", and whether it has been shown.</summary>
    static int _any = -1;
    static bool _anySeen;

    /// <summary>The valley, as it should look now.</summary>
    static Look Valley(HighmeadowGame g, Appearance? farmer, Season? season)
    {
        var d = g.Dev;
        var last = farmer == null && !g.IsDevRun ? Worlds.List().FirstOrDefault() : null;
        farmer ??= last?.Look ?? new Appearance();
        var s = d.Season ?? season ?? last?.Season ?? Season.Spring;
        var light = Overlook.At(d.Hour ?? (d.IsShot ? 10 : (float)DateTime.Now.TimeOfDay.TotalHours), s);
        if (_ready is { } was && was.Farmer.Key == farmer.Key && was.Season == s && was.Light == light && d.Weather == null) return was;
        // Now and then it rains (in winter it snows a little all the time).
        bool rain = d.Weather is { } w ? w == Weather.Rain : !d.IsShot && s != Season.Winter && Random.Shared.Next(6) == 0;
        return new Look(farmer.Clone(), s, light, rain);
    }

    /// <summary>The picture that has been chosen for behind the menu, or the valley.</summary>
    static Look Wished(Look valley, string wish)
    {
        int which = TitlePictures.Which(wish);
        if (wish == TitlePictures.Any)
        {
            if (_any < 0 || _anySeen) (_any, _anySeen) = (Scenery.Choose(valley.Season, null, Settings.Current.PicturesSeen, Random.Shared), false);
            which = _any;
        }
        if (which < 0) return valley;
        var of = Scenery.All[which];
        return new Look(valley.Farmer, of.Seasons.Contains(valley.Season) ? valley.Season : of.Seasons[0], of.Time, of.Of == Weather.Rain, which);
    }

    static Task Prepare(Look l)
    {
        HangingName.GetReady((int)l.Season);
        var sight = OverlookView.GetReady(l.Sight);
        return l.Picture < 0 ? sight : Task.WhenAll(sight, SceneryView.GetBehind(l.Picture, l.Farmer));
    }

    /// <summary>For screenshots, --menu behind:NAME (or its number); else what's in the settings.</summary>
    static string Wish(HighmeadowGame g) => g.Dev.Menu is { } m && m.StartsWith("behind:") ? TitlePictures.Named(m[7..]) : Settings.Current.TitlePicture;

    /// <summary>Has it painted while there's time: at the start of the game, or when it might soon be wanted again.</summary>
    public static void GetReady(HighmeadowGame g, Appearance? farmer = null, Season? season = null) =>
        Prepare(Wished(_ready = Valley(g, farmer, season), Wish(g)));

    readonly HighmeadowGame _g;
    readonly OverlookView _view = new();
    readonly SceneryView _scene = new();
    readonly BoughMenu _menu = new();
    readonly HangingName _name = new();
    readonly Look _home;
    Look _look;
    /// <summary>The valley outside a window, while a picture is behind the menu.</summary>
    OverlookView? _outside;
    string _wish;
    Look? _next;
    Task? _job;
    float _rest = -1, _dim, _aside, _t;
    bool _want, _hurried;
    float _toName, _toMenu, _fly = -1, _bird = 3;
    int _calls;   // how often the cuckoo has still to call

    public float Time => _t;
    public Season Season => _look.Season;
    /// <summary>The farmer who sits on the hill: the one played last.</summary>
    public Appearance Farmer => _look.Farmer;
    /// <summary>The picture is up.</summary>
    public bool Ready => _view.Ready && (_look.Picture < 0 || _scene.Ready);
    /// <summary>Another picture has been chosen, and it's still being painted.</summary>
    public bool Painting => _rest >= 0 || _next != null;
    /// <summary>The bough draws aside, for a look at the whole picture.</summary>
    public bool Bare { get; set; }

    bool AtOnce => _g.Dev.IsShot || _g.Dev.Perf > 0;

    /// <summary>arriving: it begins up in the sky, as when the game starts.</summary>
    public TitleStage(HighmeadowGame g, bool arriving = false)
    {
        _g = g;
        _home = _ready = Valley(g, null, null);
        _look = Wished(_home, _wish = Wish(g));
        Put(high: arriving);
    }

    // ───────────────────────── What's behind it ─────────────────────────

    void Put(bool high = false)
    {
        HangingName.GetReady(_name.Season = NoticeBoard.Season = (int)_look.Season);
        _view.Start(_look.Sight, now: AtOnce, high: high && _look.Picture < 0);
        if (_look.Picture < 0) { _scene.Drop(); return; }
        _scene.StartBehind(_look.Picture, _look.Farmer, now: AtOnce);
        if (_wish != TitlePictures.Any) return;
        _anySeen = true;
        Settings.Current.SawPicture(_look.Picture);
    }

    /// <summary>
    /// Something else has been chosen: once the choice has rested for a moment it's painted, one picture at a time, and
    /// when it's done it takes the place of what was there.
    /// </summary>
    void Follow(float dt)
    {
        if (Wish(_g) is var wish && wish != _wish) (_wish, _rest, _next) = (wish, 0.2f, null);
        if (_rest >= 0)
        {
            _rest -= dt;
            if (_rest >= 0) return;
            // (One that's still being painted is finished first.)
            if (_job is { IsCompleted: false }) { _rest = 0; return; }
            _next = Wished(_home, _wish);
            _job = Prepare(_next);
            if (AtOnce) (_, _dim) = (_job.Wait(60000), 1);
        }
        if (_next == null) { _dim = Math.Max(0, _dim - dt * 6); return; }
        if (_next == _look || _job is { IsFaulted: true }) { _next = null; return; }
        if (_job is { IsCompleted: false }) return;
        if ((_dim += dt * 6) < 1) return;
        (_look, _next, _dim) = (_next, null, 0);
        Put();
    }

    // ───────────────────────── The menu and the name ─────────────────────────

    /// <summary>What there is to choose from the boards (see <see cref="BoughMenu.Set"/>).</summary>
    internal void Set(params BoughMenu.Entry[] entries)
    {
        BoughMenu.GetReady((int)Season, Farmer, entries);
        _menu.Set((int)Season, Farmer, entries);
    }

    internal BoughMenu Menu => _menu;

    /// <summary>Lets the name and the menu down, as soon as we've arrived. atOnce: they hang there already.</summary>
    public void Show(bool atOnce = false)
    {
        if (_want) return;
        _want = true;
        (_toName, _toMenu) = _view.Height > 0 || _view.Shown < 1 ? (0.10f, 0.55f) : (0, 0.05f);
        if (!atOnce) return;
        (_toName, _toMenu) = (-1, -1);
        _name.Down(atOnce: true);
        _menu.Open(atOnce: true);
    }

    /// <summary>
    /// For a page: the menu is rolled up under its bough (or, away, pulled up into the crown of the tree), and the name
    /// goes up out of the picture.
    /// </summary>
    public void Clear(bool away = false)
    {
        if (away && !_menu.Down) _menu.Shut(atOnce: true, away: true);
        if (!_want) return;
        _want = false;
        if (_menu.Down) Say("boardsroll", 0.55f);
        _menu.Shut(away: away);
        _name.Up();
    }

    /// <summary>The menu hangs there and can be chosen from.</summary>
    public bool Open => _want && _menu.Down;

    /// <summary>We're still on our way down to the hill: any key gets us there sooner. True if this one did.</summary>
    public bool Hurry()
    {
        if (!_want || _menu.Down || !_view.Ready) return false;
        if (!_hurried && (_g.Input.AnyKeyPressed || _g.Input.LeftPressed))
        {
            _hurried = true;
            _view.Hurry();
            (_toName, _toMenu) = (0, 0.05f);
        }
        return true;
    }

    /// <summary>Which board has been chosen, or -1.</summary>
    public int Choose()
    {
        if (!Open) return -1;
        int c = _menu.Choose(_g.Input, _view, Say);
        if (c < 0 && _g.Input.LeftPressed && _g.Input.MouseInView) _name.Strike(_view, _g.Input.Mouse.ToVector2(), Say);
        return c;
    }

    // ───────────────────────── Setting off ─────────────────────────

    /// <summary>Off over the valley, or into the picture.</summary>
    public void SetOff()
    {
        if (_fly >= 0) return;
        _fly = 0;
        Say("setoff", 0.8f);
        _menu.Blow(-150);
        _name.Blow(-190);
    }

    /// <summary>Back on the hill: it came to nothing.</summary>
    public void Land()
    {
        _fly = -1;
        _view.SetFlight(0);
        _scene.Near = 0;
    }

    public bool Flying => _fly >= 0;
    /// <summary>How dark it has grown on the way: 1 once we're gone.</summary>
    public float Gone => Math.Clamp((_fly - 1.15f) / 0.55f, 0, 1);

    // ───────────────────────── Every frame ─────────────────────────

    void Say(string sound, float loud) => _g.Audio.Play(sound, loud, sound.StartsWith("chime") ? 0 : 0.06f);

    public void Update(float dt, float music = 1)
    {
        _t += dt;
        Vector2? pointer = _g.Input.MouseInView ? _g.Input.Mouse.ToVector2() : null;
        Point? at = _g.Input.MouseInView ? _g.Input.Mouse : null;
        if (_fly < 0) Follow(dt);
        _aside = Math.Clamp(_aside + (Bare ? dt : -dt) * 1.9f, 0, 1);
        _view.Aside = _aside;
        _view.Update(dt, at);
        _scene.Update(dt, at);
        _outside?.Update(dt, at);
        if (_want && _view.Ready && _view.Shown > 0.3f && _view.Height < 0.045f)
        {
            if (_toName >= 0 && (_toName -= dt) < 0) _name.Down();
            if (_toMenu >= 0 && (_toMenu -= dt) < 0) { _menu.Open(); Say("boardsfall", 0.6f); }
        }
        if (_fly >= 0)
        {
            _fly += dt;
            float k = Math.Min(1, _fly / 1.75f);
            _view.SetFlight(2.9f * MathF.Pow(k, 2.4f));
            _scene.Near = 0.55f * MathF.Pow(k, 2.2f);
        }
        _name.Update(dt, _view, _want ? pointer : null, Say);
        _menu.Update(dt, _view, _want ? pointer : null, Say);
        Listen(dt, music);
    }

    void Listen(float dt, float music)
    {
        bool night = _look.Light == Daylight.Night, winter = Season == Season.Winter, inside = _look.Scene is { Inside: true };
        float gust = _view.Ready ? _view.Gust(HighmeadowGame.ViewW * 0.3f) : 0;
        if (!inside)
        {
            _g.Audio.Loop("leaves", winter ? 0 : 0.05f + 0.15f * gust);
            if (winter) _g.Audio.Loop("wind", 0.07f + 0.13f * gust);
        }
        // (A picture brings its own water, fire and rain.)
        if (_look.Scene is { } of) foreach (var (loop, volume) in of.Sounds) _g.Audio.Loop(loop, volume * 0.75f * (1 - _dim));
        if (_fly >= 0) _g.Audio.Loop("wind", 0.5f * Math.Min(1, _fly) * (1 - Gone));
        // Somebody sings, or calls, now and then.
        if (_view.Ready && !_look.Rain && !inside && (_bird -= dt) < 0)
        {
            _bird = night ? 14 + 22 * Random.Shared.NextSingle() : 3 + 9 * Random.Shared.NextSingle();
            if (night) _g.Audio.Play("owl", 0.16f, 0.12f);
            else if (_calls > 0) { _calls--; _bird = 1.35f; _g.Audio.Play("cuckoo", 0.10f, 0); }
            else if (Season is Season.Spring or Season.Summer && Random.Shared.NextSingle() < 0.16f) { _calls = Random.Shared.Next(3, 8); _bird = 0.8f; }
            else if (!winter) _g.Audio.Play("chirp", 0.07f + 0.10f * Random.Shared.NextSingle(), 0.25f);
        }
        _g.Audio.Echo = false;
        bool valley = _look.Picture < 0;
        _g.Audio.Update(dt, new MusicContext(true, 9, Season, _look.Rain, winter, false), valley && _look.Rain, false, valley && _look.Light is Daylight.Night or Daylight.Evening && !winter && !_look.Rain, music);
    }

    /// <summary>Draws all of it on the window, under the game's view. It begins and ends the batch itself.</summary>
    public void Draw(SpriteBatch sb, Rectangle view)
    {
        float a = 1 - _dim;
        if (_look.Picture >= 0) _scene.Draw(sb, view, a);
        string over = Season == Season.Winter || _look.Scene is { Inside: true } ? "tree" : "leaves";
        _view.Draw(sb, view, a, layer =>
        {
            if (layer == "tree") _menu.Draw(sb, view, _view, _view.Shown * a);
            if (layer == over) _name.Draw(sb, view, _view, _view.Shown * a);
        });
    }

    /// <summary>There will be a window to look out of: the valley outside it, whatever is behind the menu.</summary>
    public void OpenWindow()
    {
        if (_look.Picture < 0 || _outside != null) return;
        _outside = new OverlookView();
        _outside.Start(_home.Sight, now: AtOnce);
    }

    /// <summary>The valley alone, as it's seen from a window: moved up by so much of the view's height.</summary>
    public void DrawOutside(SpriteBatch sb, Rectangle view, float up) =>
        (_outside ?? _view).Draw(sb, new Rectangle(view.X, view.Y - (int)(view.Height * up), view.Width, view.Height), 1, upTo: 0.5f);

    /// <summary>Lets go of its textures (the paintings are kept for the next time).</summary>
    public void Drop()
    {
        _view.Drop();
        _scene.Drop();
        _outside?.Drop();
        _outside = null;
    }
}
