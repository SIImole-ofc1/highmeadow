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
/// <see cref="Overlook"/>), in the season of the world played last and in the light of this very hour; the menu on its
/// ropes and the name above it; the music, the birds and the wind. One stage is handed on from scene to scene, so that
/// nothing jumps when a page is opened.
/// </summary>
public sealed class TitleStage
{
    /// <summary>What there is to see: whose farmer sits on the hill, the time of year and of day, and the weather.</summary>
    sealed record Look(Appearance Farmer, Season Season, Daylight Light, bool Rain);

    static Look? _ready;

    static Look Choose(HighmeadowGame g, Appearance? farmer, Season? season)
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

    /// <summary>Has it painted while there's time: at the start of the game, or when it might soon be wanted again.</summary>
    public static void GetReady(HighmeadowGame g, Appearance? farmer = null, Season? season = null)
    {
        var l = _ready = Choose(g, farmer, season);
        OverlookView.GetReady(l.Farmer, l.Season, l.Light, l.Rain);
        HangingName.GetReady((int)l.Season);
    }

    readonly HighmeadowGame _g;
    readonly OverlookView _view = new();
    readonly BoughMenu _menu = new();
    readonly HangingName _name = new();
    readonly Look _look;
    bool _want, _hurried;
    float _toName, _toMenu, _fly = -1, _bird = 3;

    public float Time => _view.Time;
    public Season Season => _look.Season;
    /// <summary>The farmer who sits on the hill: the one played last.</summary>
    public Appearance Farmer => _look.Farmer;
    /// <summary>The picture is up.</summary>
    public bool Ready => _view.Ready;

    /// <summary>arriving: it begins up in the sky, as when the game starts.</summary>
    public TitleStage(HighmeadowGame g, bool arriving = false)
    {
        _g = g;
        _look = _ready = Choose(g, null, null);
        HangingName.GetReady(_name.Season = (int)_look.Season);
        _view.Start(_look.Farmer, _look.Season, _look.Light, _look.Rain, now: g.Dev.IsShot || g.Dev.Perf > 0, high: arriving);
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

    /// <summary>Off over the valley.</summary>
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
    }

    public bool Flying => _fly >= 0;
    /// <summary>How dark it has grown on the way: 1 once we're gone.</summary>
    public float Gone => Math.Clamp((_fly - 1.15f) / 0.55f, 0, 1);

    // ───────────────────────── Every frame ─────────────────────────

    void Say(string sound, float loud) => _g.Audio.Play(sound, loud, sound.StartsWith("chime") ? 0 : 0.06f);

    public void Update(float dt, float music = 1)
    {
        Vector2? pointer = _g.Input.MouseInView ? _g.Input.Mouse.ToVector2() : null;
        _view.Update(dt, _g.Input.MouseInView ? _g.Input.Mouse : null);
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
        }
        _name.Update(dt, _view, _want ? pointer : null, Say);
        _menu.Update(dt, _view, _want ? pointer : null, Say);
        Listen(dt, music);
    }

    void Listen(float dt, float music)
    {
        bool night = _look.Light == Daylight.Night, winter = Season == Season.Winter;
        float gust = _view.Ready ? _view.Gust(HighmeadowGame.ViewW * 0.3f) : 0;
        _g.Audio.Loop("leaves", winter ? 0 : 0.05f + 0.15f * gust);
        if (winter) _g.Audio.Loop("wind", 0.07f + 0.13f * gust);
        if (_fly >= 0) _g.Audio.Loop("wind", 0.5f * Math.Min(1, _fly) * (1 - Gone));
        // Somebody sings, or calls, now and then.
        if (_view.Ready && !_look.Rain && (_bird -= dt) < 0)
        {
            _bird = night ? 14 + 22 * Random.Shared.NextSingle() : 3 + 9 * Random.Shared.NextSingle();
            if (night) _g.Audio.Play("owl", 0.16f, 0.12f);
            else if (!winter) _g.Audio.Play("chirp", 0.07f + 0.10f * Random.Shared.NextSingle(), 0.25f);
        }
        _g.Audio.Echo = false;
        _g.Audio.Update(dt, new MusicContext(true, 9, Season, _look.Rain, winter, false), _look.Rain, false, _look.Light is Daylight.Night or Daylight.Evening && !winter && !_look.Rain, music);
    }

    /// <summary>Draws all of it on the window, under the game's view. It begins and ends the batch itself.</summary>
    public void Draw(SpriteBatch sb, Rectangle view)
    {
        string over = Season == Season.Winter ? "tree" : "leaves";
        _view.Draw(sb, view, 1, layer =>
        {
            if (layer == "tree") _menu.Draw(sb, view, _view, _view.Shown);
            if (layer == over) _name.Draw(sb, view, _view, _view.Shown);
        });
    }

    /// <summary>The valley alone, as it's seen from a window: moved up by so much of the view's height.</summary>
    public void DrawOutside(SpriteBatch sb, Rectangle view, float up) => _view.Draw(sb, new Rectangle(view.X, view.Y - (int)(view.Height * up), view.Width, view.Height), 1, upTo: 0.5f);

    /// <summary>Lets go of its textures (the painting is kept for the next time).</summary>
    public void Drop() => _view.Drop();
}
