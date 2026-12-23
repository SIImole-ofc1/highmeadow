using System.Diagnostics;
using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>A scene that also draws over the upscaled screen at full resolution.</summary>
public interface IHiResScene
{
    /// <summary>Draws at full resolution; view is where the 480 by 270 screen landed on the window.</summary>
    void DrawHiRes(SpriteBatch sb, Rectangle view);
}

/// <summary>A scene with a big picture under everything else it draws: wherever it leaves the view clear, the picture shows.</summary>
public interface IPictureScene
{
    /// <summary>Draws at full resolution, before the view; view is where the view will land. It begins and ends the batch itself.</summary>
    void DrawUnder(SpriteBatch sb, Rectangle view);
}

/// <summary>
/// The loading screen: one of the valley's big pictures filling the whole screen, alive, with its own sounds, and along
/// the bottom the farm's soil, where the player's farmer waters a row of seeds that come up as the loading goes on (see
/// <see cref="GrowingRow"/>). A tip is written in the soil. It runs the loading work a little each frame, then waits
/// for any key.
/// </summary>
public sealed class LoadingScene : IScene, IPictureScene
{
    readonly HighmeadowGame _g;
    readonly IEnumerator<string> _steps;
    readonly int _total;
    readonly Func<IScene> _next;
    readonly Season? _season;
    readonly SceneryView _pic = new();
    readonly GrowingRow _row;
    int _tip, _done;
    bool _finished, _switched;
    float _t, _shown, _fadeOut = -1, _tipT, _ready;
    bool _upTold, _doneTold, _stillTold;
    readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>The shortest time the screen stays up, so it never just flashes by.</summary>
    static float MinTime => Settings.Current.ShortLoading ? 0.8f : 2.6f;
    /// <summary>How long each tip stays before the next comes in.</summary>
    const float TipTime = 9f;

    /// <summary>at: whose farmer it is, and the time of year and the weather where they're going, if that's known.</summary>
    public LoadingScene(HighmeadowGame g, IEnumerable<string> steps, int total, Func<IScene> next,
        (Appearance Look, Season? Season, Weather? Weather)? at = null, int? art = null)
    {
        _g = g;
        _steps = steps.GetEnumerator();
        _total = Math.Max(1, total);
        _next = next;
        _tip = Random.Shared.Next(Tips.All.Length);
        // At the start of the game: the farmer played last.
        var last = at == null && !g.IsDevRun ? Worlds.List().FirstOrDefault() : null;
        var look = at?.Look ?? last?.Look ?? new Appearance();
        _season = at?.Season ?? last?.Season;
        if (at == null && !g.IsDevRun) _pic.StartFromFile(look, _season, GrowingRow.Room);
        else _pic.Start(look, art, _season, at?.Weather, now: g.IsDevRun, cover: GrowingRow.Room);
        _row = new GrowingRow(look, _season, now: g.IsDevRun);
    }

    /// <summary>The loading screen on the way into a world that's already loaded.</summary>
    public static LoadingScene Showing(HighmeadowGame g, IScene next)
    {
        static IEnumerable<string> Nothing() { yield break; }
        return new LoadingScene(g, Nothing(), 1, () => next, (next as PlayScene)?.Setting);
    }

    /// <summary>Something else to have painted meanwhile, once this screen's own picture is up.</summary>
    public Action? Meanwhile { get; set; }

    /// <summary>Everything is ready, and it waits for a key.</summary>
    public bool Waiting => _ready > 0 && _fadeOut < 0;

    public void Update(float dt)
    {
        _t += dt;
        _pic.Update(dt, _g.Input.MouseInView ? _g.Input.Mouse : null);
        if (Meanwhile != null && (_pic.Ready || _t > 3)) { Meanwhile(); Meanwhile = null; }
        // Do some of the work, but leave time to draw the next frame.
        var sw = Stopwatch.StartNew();
        while (!_finished && sw.ElapsedMilliseconds < 14)
        {
            if (_steps.MoveNext()) _done++;
            else _finished = true;
        }
        float real = _finished ? 1 : _done / (float)_total;
        float target = Math.Min(real, _t / MinTime);
        _shown += (target - _shown) * Math.Min(1, dt * 6);
        bool ready = _finished && _t >= MinTime && _shown > 0.985f && (_pic.Ready || _t > 12);
        if (_g.Dev.Hitches)
        {
            // For a test run: when the picture came up, and when the loading was done.
            if (_pic.Up && !_stillTold) { _stillTold = true; Console.WriteLine($"loading: something to see after {_clock.Elapsed.TotalSeconds:0.00} s"); }
            if (_pic.Ready && !_upTold) { _upTold = true; Console.WriteLine($"loading: \"{_pic.Name}\" up after {_clock.Elapsed.TotalSeconds:0.00} s"); }
            if (_finished && !_doneTold) { _doneTold = true; Console.WriteLine($"loading: {_done} steps done after {_clock.Elapsed.TotalSeconds:0.00} s"); }
        }
        if (ready) _ready += dt;
        _row.Update(dt, ready ? 1 : _shown, ready);

        Listen(dt);
        // It waits for you: once everything is ready, any key (or a click) goes on.
        if (ready && _fadeOut < 0 && (_g.Input.AnyKeyPressed || _g.Input.LeftPressed)) _fadeOut = 0;
        _tipT += dt;
        if (_tipT > TipTime) { _tipT = 0; _tip = (_tip + 1) % Tips.All.Length; }
        if (_fadeOut < 0) return;
        _fadeOut += dt * 2.2f;
        if (_fadeOut < 1 || _switched) return;
        _switched = true;
        _pic.Drop();
        _row.LetGo();
        _g.SwitchTo(_next());
    }

    /// <summary>The title music goes on, softer, under the rain or the wind or the fire in the picture.</summary>
    void Listen(float dt)
    {
        if (_pic.Ready && _fadeOut < 0)
            foreach (var (loop, volume) in Scenery.All[_pic.Which].Sounds) _g.Audio.Loop(loop, volume);
        _g.Audio.Update(dt, new MusicContext(true, 9, _season ?? Season.Spring, false, false, false), false, false, false, 0.7f);
    }

    float Fade => Math.Max(1 - MathF.Min(1, _t * 3), Math.Max(0, _fadeOut));

    public void DrawUnder(SpriteBatch sb, Rectangle view) => _pic.Draw(sb, view, 1 - Fade);

    public void Draw(SpriteBatch sb)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        var f = Gfx.Font;
        sb.Begin(samplerState: SamplerState.PointClamp);
        _row.Draw(sb, _pic.Light, 1);

        var words = GrowingRow.Words;
        string AnyKey = Pads.InUse ? "Press any button" : "Press any key";
        Color shade = Hex(0x080404), cream = Hex(0xF8EBCB), gold = Hex(0xF2C14E);
        void Say(string text, float x, float y, Color c, float a)
        {
            f.Draw(sb, text, new Vector2(x + 1, y + 1), shade * (a * 0.85f));
            f.Draw(sb, text, new Vector2(x, y), c * a);
        }

        // How far it is, or that it's waiting, on the right.
        bool ready = _ready > 0;
        string status = ready ? AnyKey : $"{(int)(_shown * 100)}%";
        int sx = words.Right - f.Measure(status), mid = words.Center.Y - 4;
        Say(status, sx, mid, ready ? cream : gold, ready ? 0.76f + 0.24f * MathF.Cos(_ready * 3.6f) : 0.9f);

        // The tip on the left; the next one comes in after a while.
        float tipA = Math.Min(1, _t * 1.5f) * Math.Min(1, (TipTime - _tipT) * 3) * (_t < TipTime ? 1 : Math.Min(1, _tipT * 3));
        int tw = f.Measure("Tip") + 9;
        var lines = f.Wrap(PadMap.Words(Tips.All[_tip]), words.Width - tw - f.Measure(AnyKey) - 18);
        int step = lines.Count > 3 ? 9 : 11, ty = words.Center.Y - 4 - (lines.Count - 1) * step / 2;
        Say("Tip", words.X, ty, gold, tipA);
        for (int i = 0; i < lines.Count; i++) Say(lines[i], words.X + tw, ty + i * step, cream, tipA);

        // What the picture is called, up in the corner.
        float na = _pic.Up ? Math.Clamp(_t - 0.7f, 0, 1) * 0.92f : 0;
        if (na > 0)
        {
            f.DrawOutlined(sb, _pic.Name, new Vector2(16, 13), cream * na, shade * (na * 0.75f));
            sb.Fill(new Rectangle(16, 25, (int)(f.Measure(_pic.Name) * Math.Min(1, (_t - 0.7f) * 1.4f)), 1), gold * (na * 0.8f));
        }
        float fade = Fade;
        if (fade > 0) sb.Fill(new Rectangle(0, 0, w, h), Color.Black * fade);
        sb.End();
    }
}
