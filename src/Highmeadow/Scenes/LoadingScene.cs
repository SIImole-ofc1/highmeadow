using System.Diagnostics;
using Highmeadow.Art;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>A scene that also draws over the upscaled screen at full resolution (for smooth paintings).</summary>
public interface IHiResScene
{
    /// <summary>Draws at full resolution; view is where the 480 by 270 screen landed on the window.</summary>
    void DrawHiRes(SpriteBatch sb, Rectangle view);
}

/// <summary>
/// The loading screen: one of the valley's paintings filling the right of the screen, painted while you
/// wait, drifting slowly closer and melting into the dark on its left; a big "Tip:" and a tip on the left
/// (the next tip comes in if the wait is long); and along the bottom a white progress bar with the little
/// farmer walking along it, who taps a foot, looks about, yawns and sits down whenever the loading stalls,
/// and jumps for joy when it's done. It runs the loading work a little each frame, then waits for any key.
/// </summary>
public sealed class LoadingScene : IScene, IHiResScene
{
    readonly HighmeadowGame _g;
    readonly IEnumerator<string> _steps;
    readonly int _total;
    readonly Func<IScene> _next;
    readonly int _art;
    int _tip;
    int _done;
    bool _finished, _switched;
    float _t, _shown, _fadeOut = -1, _tipT;
    // The little farmer: where along the bar, how long it has stood still, its hop and its landing squash.
    float _figX, _still, _hop, _hopV, _squash;
    int _hops;
    bool _cheered;

    /// <summary>The painting on the right, melting into the dark.</summary>
    readonly PaintingFrame _pic = new();

    /// <summary>The shortest time the screen stays up, so it never just flashes by.</summary>
    static float MinTime => Settings.Current.ShortLoading ? 0.8f : 2.6f;
    /// <summary>How long each tip stays before the next comes in.</summary>
    const float TipTime = 9f;
    const int BarX = 14;
    static int BarY => HighmeadowGame.ViewH - 26;
    static int BarW => PaintingFrame.Region.X - BarX - 8;

    public LoadingScene(HighmeadowGame g, IEnumerable<string> steps, int total, Func<IScene> next, int? art = null)
    {
        _g = g;
        _steps = steps.GetEnumerator();
        _total = Math.Max(1, total);
        _next = next;
        var rng = new Random();
        _art = ((art ?? rng.Next(Paintings.Count)) % Paintings.Count + Paintings.Count) % Paintings.Count;
        _tip = rng.Next(Tips.All.Length);
        _figX = BarX + 4;
        // Painted on another thread, so the screen keeps moving.
        _pic.Start(_art, now: g.IsDevRun);
    }

    /// <summary>The loading screen on the way into a world that's already loaded: the painting, a tip and the walk along the bar.</summary>
    public static LoadingScene Showing(HighmeadowGame g, IScene next)
    {
        static IEnumerable<string> Nothing() { yield break; }
        return new LoadingScene(g, Nothing(), 1, () => next);
    }

    bool Painted => _pic.Ready;

    public void Update(float dt)
    {
        _t += dt;
        _pic.Update(dt, _g.GraphicsDevice);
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
        bool done = _finished && _t >= MinTime && _shown > 0.985f && Painted;
        UpdateFigure(dt, done);
        // It waits for you: once everything is ready, any key (or a click) goes on.
        if (done && _fadeOut < 0 && (_g.Input.AnyKeyPressed || _g.Input.LeftPressed)) _fadeOut = 0;
        _tipT += dt;
        if (_tipT > TipTime) { _tipT = 0; _tip = (_tip + 1) % Tips.All.Length; }
        if (_fadeOut >= 0)
        {
            _fadeOut += dt * 2.2f;
            if (_fadeOut >= 1 && !_switched)
            {
                _switched = true;
                _g.SwitchTo(_next());
            }
        }
    }

    /// <summary>The farmer walks to where the bar has filled to, idles when it stalls, and hops for joy at the end.</summary>
    void UpdateFigure(float dt, bool done)
    {
        float goal = BarX + 4 + (BarW - 8) * _shown;
        // It walks, or breaks into a run to keep up with a quick bar.
        float step = (40 + MathF.Abs(goal - _figX) * 4) * dt;
        if (MathF.Abs(goal - _figX) > 0.5f)
        {
            _figX += Math.Clamp(goal - _figX, -step, step);
            _still = 0;
        }
        else _still += dt;
        if (done && !_cheered) { _cheered = true; _hopV = -95; }
        if (_hop < 0 || _hopV != 0)
        {
            _hopV += 380 * dt;
            _hop += _hopV * dt;
            if (_hop >= 0)
            {
                _hop = 0;
                _hopV = 0;
                _squash = 1;
                // A second, smaller hop, then it stands and waves its hat.
                if (_cheered && _hops++ < 1) _hopV = -70;
            }
        }
        _squash = Math.Max(0, _squash - dt * 5);
    }

    public void Draw(SpriteBatch sb)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        var f = Gfx.Font;
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Fill(new Rectangle(0, 0, w, h), Color.Black);
        _pic.DrawBack(sb, 1);

        // The tip: a big orange "Tip:" with the words under it in white; the next one comes in after a while.
        float rise = MathF.Min(1, _t * 1.5f);
        float tipA = rise * Math.Min(1, (TipTime - _tipT) * 3) * (_t < TipTime ? 1 : Math.Min(1, _tipT * 3));
        var lines = f.Wrap(Tips.All[_tip], PaintingFrame.Region.X - 34);
        int tx = 16 - (int)((1 - tipA) * 4), ty = (int)(h * 0.42f) - lines.Count * 5 - 10;
        f.Draw(sb, "Tip:", new Vector2(tx + 1, ty + 2), Hex(0x6A3200) * tipA, 2);
        f.Draw(sb, "Tip:", new Vector2(tx, ty), Hex(0xF5A623) * tipA, 2);
        for (int i = 0; i < lines.Count; i++)
            f.Draw(sb, lines[i], new Vector2(tx, ty + 24 + i * 11), Color.White * tipA);

        // The bar: a white outline filling with white, the little farmer walking along its top.
        sb.Fill(BarX, BarY, BarW, 9, Color.White);
        sb.Fill(BarX + 1, BarY + 1, BarW - 2, 7, Color.Black);
        sb.Fill(BarX + 2, BarY + 2, (int)((BarW - 4) * _shown), 5, Color.White);
        bool ready = _finished && _shown > 0.985f && Painted && _t >= MinTime;
        string status = ready ? "Press any key to continue" : $"Loading {(int)(_shown * 100)}%";
        float sa = ready ? 0.65f + 0.35f * MathF.Sin(_t * 4) : 0.55f;
        f.Draw(sb, status, new Vector2(BarX, BarY + 13), Color.White * sa);
        DrawFigure(sb, _figX, BarY - 1 + _hop);

        float fade = Math.Max(1 - MathF.Min(1, _t * 3), Math.Max(0, _fadeOut));
        if (fade > 0) sb.Fill(new Rectangle(0, 0, w, h), Color.Black * fade);
        sb.End();
    }

    /// <summary>
    /// The little farmer, feet at (x, y): straw hat, red shirt, blue overalls. Walks while the bar moves;
    /// standing, it breathes, then taps a foot, looks about, yawns and stretches, and at last sits on the
    /// bar and nods off; when everything is ready it jumps and waves its hat.
    /// </summary>
    void DrawFigure(SpriteBatch sb, float x, float y)
    {
        var hat = Hex(0xE8C46A); var hatDark = Hex(0xB8903A); var skin = Hex(0xF0C8A0); var hair = Hex(0x6A4026);
        var shirt = Hex(0xC0402E); var pants = Hex(0x3A5A9A); var boot = Hex(0x3A2A20); var eye = Hex(0x201418);
        bool walking = _still < 0.15f && !_cheered;
        float pace = 12;
        float idle = _still - 0.6f;
        int act = _cheered ? 5 : walking || idle < 0 ? 0 : (int)(idle / 3.2f) % 4 + 1; // 1 tap, 2 look, 3 yawn, 4 sit
        float at = idle < 0 ? 0 : idle % 3.2f;
        bool sit = act == 4 && at > 0.3f;
        int ix = (int)MathF.Round(x), iy = (int)MathF.Round(y);
        // Squash on landing, stretch in the air.
        int stretch = _hopV < 0 ? 1 : _squash > 0.4f ? -1 : 0;
        int bodyTop = iy - 17 - stretch + (sit ? 5 : 0);
        int b = walking ? (MathF.Sin(_t * 24) > 0 ? -1 : 0) : (MathF.Sin(_t * 2.2f) > 0.6f ? -1 : 0);
        // Legs.
        if (sit)
        {
            sb.Fill(ix - 3, iy - 6, 3, 3, pants); sb.Fill(ix + 1, iy - 6, 3, 3, pants);
            sb.Fill(ix - 3, iy - 3, 2, 4, pants); sb.Fill(ix + 2, iy - 3, 2, 4, pants);
            bool swing = MathF.Sin(_t * 4) > 0;
            sb.Fill(ix - 4 + (swing ? 1 : 0), iy + 1, 3, 2, boot); sb.Fill(ix + 2 + (swing ? 0 : 1), iy + 1, 3, 2, boot);
        }
        else
        {
            int la = 0, lb = 0;
            if (walking) { float s = MathF.Sin(_t * pace); la = s > 0.3f ? -1 : 0; lb = s < -0.3f ? -1 : 0; }
            if (act == 1 && MathF.Sin(at * 14) > 0) lb = -1;
            int legTop = iy - 6 - Math.Max(0, stretch);
            sb.Fill(ix - 3, legTop + la, 2, iy - legTop - la, pants);
            sb.Fill(ix + 1, legTop + lb, 2, iy - legTop - lb, pants);
            sb.Fill(ix - 4, iy - 1 + la, 3, 2, boot);
            sb.Fill(ix + 1, iy - 1 + lb, 3, 2, boot);
        }
        // Body: overalls over a shirt, wider when squashed.
        int wide = _squash > 0.4f ? 1 : 0;
        sb.Fill(ix - 4 - wide, bodyTop + 6 + b, 8 + wide * 2, 6, shirt);
        sb.Fill(ix - 3 - wide, bodyTop + 8 + b, 6 + wide * 2, 4, pants);
        sb.Fill(ix - 2, bodyTop + 6 + b, 1, 2, pants); sb.Fill(ix + 1, bodyTop + 6 + b, 1, 2, pants);
        // Arms: swinging as it walks, up in a stretch when it yawns, up in the air when it cheers.
        bool yawn = act == 3 && at > 0.4f && at < 1.8f;
        if (yawn || _cheered)
        {
            sb.Fill(ix - 6, bodyTop + 1 + b, 2, 6, shirt); sb.Fill(ix + 4, bodyTop + 1 + b, 2, 6, shirt);
            sb.Fill(ix - 6, bodyTop + b, 2, 1, skin); sb.Fill(ix + 4, bodyTop + b, 2, 1, skin);
        }
        else
        {
            int sa = walking && MathF.Sin(_t * pace) > 0 ? 1 : 0;
            sb.Fill(ix - 6, bodyTop + 7 + b + sa, 2, 4, shirt); sb.Fill(ix + 4, bodyTop + 7 + b - sa, 2, 4, shirt);
            sb.Fill(ix - 6, bodyTop + 11 + b + sa, 2, 1, skin); sb.Fill(ix + 4, bodyTop + 11 + b - sa, 2, 1, skin);
        }
        // Head, looking about when idle; eyes blink, shut for a yawn or a nap.
        int look = act == 2 ? (at < 1.1f ? -1 : at < 2.2f ? 1 : 0) : walking ? 1 : 0;
        sb.Fill(ix - 3, bodyTop + b, 6, 6, skin);
        sb.Fill(ix - 3, bodyTop + b, 6, 2, hair);
        sb.Fill(look > 0 ? ix - 3 : ix + 2, bodyTop + 2 + b, 1, 2, hair);
        bool shut = (_t % 3.7f) < 0.12f || yawn || sit && at > 1.4f;
        var eyeCol = shut ? Hex(0xC89880) : eye;
        sb.Fill(ix - 1 + look, bodyTop + 3 + b, 1, 1, eyeCol);
        sb.Fill(ix + 1 + look, bodyTop + 3 + b, 1, 1, eyeCol);
        if (yawn) sb.Fill(ix + look, bodyTop + 4 + b, 1, 2, Hex(0x6A2A2A));
        // The straw hat (waved overhead when cheering).
        if (_cheered)
        {
            int wave = MathF.Sin(_t * 10) > 0 ? 1 : 0;
            sb.Fill(ix + 3 + wave, bodyTop - 5 + b, 6, 1, hatDark);
            sb.Fill(ix + 4 + wave, bodyTop - 7 + b, 4, 2, hat);
            Gfx.Font.Draw(sb, "!", new Vector2(ix - 1, bodyTop - 14 + b), Hex(0xFFE08A));
        }
        else
        {
            sb.Fill(ix - 5, bodyTop - 1 + b, 10, 1, hatDark);
            sb.Fill(ix - 3, bodyTop - 3 + b, 6, 2, hat);
            sb.Fill(ix - 3, bodyTop - 2 + b, 6, 1, Hex(0xA03A2A));
        }
        // A little "z" drifting up once it has dozed off.
        if (sit && at > 1.6f)
        {
            float zt = (at - 1.6f) % 1.6f;
            Gfx.Font.Draw(sb, "z", new Vector2(ix + 6 + zt * 4, bodyTop - 4 - zt * 8), Hex(0xE8DCC0) * (1 - zt / 1.6f));
        }
    }

    public void DrawHiRes(SpriteBatch sb, Rectangle view)
    {
        float fade = Math.Max(1 - MathF.Min(1, _t * 3), Math.Max(0, _fadeOut));
        _pic.DrawHiRes(sb, view, 1 - fade, Color.Black);
    }
}
