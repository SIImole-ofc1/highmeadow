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
/// The loading screen: one of the valley's paintings in a gilt frame on the right, painted while you wait
/// and slowly drifting closer, with its name beneath; the game's name and a tip on the left (the next tip
/// comes in if the wait is long); and along the bottom a progress bar with the little farmer walking along
/// it, who taps a foot, looks about, yawns and sits down whenever the loading stalls, and jumps for joy when
/// it's done. It runs the loading work a little each frame, stays up long enough to enjoy, then fades into
/// what comes next.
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
    float _t, _shown, _fadeOut = -1, _tipT, _paintIn;
    // The little farmer: where along the bar, how long it has stood still, its hop and its landing squash.
    float _figX, _still, _hop, _hopV, _squash;
    int _hops;
    bool _cheered;

    Task<Color[]>? _painting;
    Texture2D? _tex;
    readonly int _pw, _ph;
    /// <summary>The last painting's texture, let go when the next loading screen paints its own.</summary>
    static Texture2D? _lastTex;

    /// <summary>The shortest time the screen stays up, so it never just flashes by.</summary>
    static float MinTime => Settings.Current.ShortLoading ? 0.8f : 2.6f;
    /// <summary>How long each tip stays before the next comes in.</summary>
    const float TipTime = 9f;
    /// <summary>Where the painting sits: right of the tips, as big as the screen allows at 4:3.</summary>
    static Rectangle Frame
    {
        get
        {
            int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
            int fw = Math.Min(w - 204 - 16, (int)((h - 75) * 4f / 3)), fh = fw * 3 / 4;
            int fx = 204 + (w - 204 - 16 - fw) / 2, fy = 22 + Math.Max(0, (h - 75 - fh) / 2);
            return new Rectangle(fx, fy, fw, fh);
        }
    }
    const int BarX = 16;
    static int BarY => HighmeadowGame.ViewH - 16;
    static int BarW => HighmeadowGame.ViewW - 32;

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
        // Paint at about the size it will show at, on another thread so the screen keeps moving.
        int scale = Math.Max(2, HighmeadowGame.Scale);
        _pw = Math.Clamp(Frame.Width * scale, 520, 1100);
        _ph = _pw * 3 / 4;
        int which = _art, pw = _pw, ph = _ph;
        _painting = g.IsDevRun ? Task.FromResult(Paintings.Paint(which, pw, ph)) : Task.Run(() => Paintings.Paint(which, pw, ph));
    }

    /// <summary>The loading screen on the way into a world that's already loaded: the painting, a tip and the walk along the bar.</summary>
    public static LoadingScene Showing(HighmeadowGame g, IScene next)
    {
        static IEnumerable<string> Nothing() { yield break; }
        return new LoadingScene(g, Nothing(), 1, () => next);
    }

    bool Painted => _tex != null || _painting == null;

    public void Update(float dt)
    {
        _t += dt;
        if (_tex == null && _painting is { IsCompleted: true })
        {
            if (_painting.IsCompletedSuccessfully)
            {
                _lastTex?.Dispose();
                _tex = _lastTex = new Texture2D(_g.GraphicsDevice, _pw, _ph);
                _tex.SetData(_painting.Result);
            }
            _painting = null;
        }
        if (_tex != null) _paintIn = Math.Min(1, _paintIn + dt * 1.5f);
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
        if (done && _fadeOut < 0 && _t >= MinTime + (Settings.Current.ShortLoading ? 0.3f : 0.9f)) _fadeOut = 0;
        // Once everything is ready, any key skips the wait.
        if (_finished && Painted && _fadeOut < 0 && (_g.Input.AnyKeyPressed || _g.Input.LeftPressed)) _fadeOut = 0;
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
        // A dark, warm backdrop with a soft light behind the painting.
        sb.Fill(new Rectangle(0, 0, w, h), Hex(0x14100E));
        sb.Draw(Gfx.FadeDown, new Rectangle(0, 0, w, h / 2), Hex(0x2A1E18) * 0.8f);
        sb.Draw(Gfx.Glow, new Rectangle(Frame.X - 60, Frame.Y - 50, Frame.Width + 120, Frame.Height + 100), Hex(0xFFD8A0) * 0.08f);

        // The frame: a shadow, dark wood, a thin gold line, and a dim canvas until the painting is ready.
        var fr = Frame;
        sb.Fill(new Rectangle(fr.X - 3, fr.Y + 1, fr.Width + 10, fr.Height + 8), Color.Black * 0.5f);
        sb.Fill(new Rectangle(fr.X - 6, fr.Y - 6, fr.Width + 12, fr.Height + 12), Hex(0x3A2418));
        sb.Fill(new Rectangle(fr.X - 6, fr.Y - 6, fr.Width + 12, 1), Hex(0x6A4A30));
        sb.Fill(new Rectangle(fr.X - 3, fr.Y - 3, fr.Width + 6, fr.Height + 6), Hex(0xC89A40));
        sb.Fill(new Rectangle(fr.X - 2, fr.Y - 2, fr.Width + 4, fr.Height + 4), Hex(0x5A3A20));
        sb.Fill(fr, Hex(0x221A16));
        if (_paintIn < 1)
        {
            // Brush marks while it paints.
            float a = 1 - _paintIn;
            for (int i = 0; i < 6; i++)
            {
                float y = fr.Y + 20 + i * 28, run = (_t * 0.6f + i * 0.17f) % 1;
                sb.Fill(new Rectangle(fr.X + 20, (int)y, (int)((fr.Width - 40) * run), 2), Hex(0x3A2E26) * a);
            }
            f.DrawCentered(sb, "painting...", new Vector2(fr.Center.X, fr.Bottom - 14), Hex(0x8A7A66) * a);
        }
        // Its name on a little brass plate.
        string name = Paintings.All[_art].Name;
        int nw = f.Measure(name) + 14;
        var plate = new Rectangle(fr.Center.X - nw / 2, fr.Bottom + 8, nw, 13);
        sb.Fill(plate, Hex(0x8A6A30));
        sb.Fill(new Rectangle(plate.X + 1, plate.Y + 1, plate.Width - 2, plate.Height - 2), Hex(0xC8A050));
        sb.Fill(new Rectangle(plate.X + 1, plate.Y + 1, plate.Width - 2, 1), Hex(0xF0D890));
        f.Draw(sb, name, new Vector2(plate.Center.X - f.Measure(name) / 2, plate.Y + 2), Hex(0x3A2410));

        // The name of the game, and the tip.
        float rise = MathF.Min(1, _t * 1.5f);
        f.Draw(sb, "Highmeadow", new Vector2(18, 26 + (1 - rise) * 6), Hex(0x0A0806) * (0.6f * rise), 2);
        f.Draw(sb, "Highmeadow", new Vector2(16, 24 + (1 - rise) * 6), Hex(0xFFF3D6) * rise, 2);
        sb.Fill(new Rectangle(16, 48, 170, 1), Hex(0xC89A40) * (0.7f * rise));
        float tipA = rise * Math.Min(1, (TipTime - _tipT) * 3) * (_t < TipTime ? 1 : Math.Min(1, _tipT * 3));
        f.Draw(sb, "Did you know?", new Vector2(16, 64), Hex(0xE8B83E) * tipA);
        var lines = f.Wrap(Tips.All[_tip], 172);
        for (int i = 0; i < lines.Count; i++)
            f.Draw(sb, lines[i], new Vector2(16 - (1 - tipA) * 4, 80 + i * 11), Hex(0xE8DCC0) * tipA);
        f.Draw(sb, $"Tip {_tip + 1} of {Tips.All.Length}", new Vector2(16, 86 + lines.Count * 11), Hex(0x8A7A66) * tipA);

        // The progress bar, a light running along it, and the farmer on it.
        sb.Fill(BarX - 1, BarY - 1, BarW + 2, 6, Hex(0x2A1E22));
        sb.Fill(BarX, BarY, BarW, 4, Hex(0x4A3A30));
        int fill = (int)(BarW * _shown);
        sb.Fill(BarX, BarY, fill, 4, Hex(0xE8B83E));
        sb.Fill(BarX, BarY, fill, 1, Hex(0xFFE08A));
        float run2 = (_t * 0.8f) % 1;
        if (fill > 4) sb.Draw(Gfx.Glow, new Rectangle(BarX + (int)(run2 * fill) - 6, BarY - 4, 12, 12), Hex(0xFFE08A) * 0.5f);
        bool ready = _finished && _shown > 0.985f && Painted;
        string status = ready ? "Press any key" : $"Loading {(int)(_shown * 100)}%";
        float sa = ready ? 0.6f + 0.4f * MathF.Sin(_t * 5) : 0.8f;
        f.Draw(sb, status, new Vector2(BarX + BarW - f.Measure(status), BarY - 13), Hex(0xE8DCC0) * sa);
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
        sb.Fill(ix - 4, BarY + 4, 9, 1, Color.Black * 0.35f);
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
        if (_tex == null) return;
        float sx = view.Width / (float)HighmeadowGame.ViewW, sy = view.Height / (float)HighmeadowGame.ViewH;
        var dest = new Rectangle(view.X + (int)MathF.Round(Frame.X * sx), view.Y + (int)MathF.Round(Frame.Y * sy),
            (int)MathF.Round(Frame.Width * sx), (int)MathF.Round(Frame.Height * sy));
        // A slow drift closer, so the painting feels alive.
        float zoom = 1 + 0.07f * Math.Min(1, _t / 30f);
        int cw = (int)(_pw / zoom), ch = (int)(_ph / zoom);
        float pan = MathF.Sin(_t * 0.05f) * 0.5f + 0.5f;
        var src = new Rectangle((int)((_pw - cw) * pan), (_ph - ch) / 2, cw, ch);
        float fade = Math.Max(1 - MathF.Min(1, _t * 3), Math.Max(0, _fadeOut));
        sb.Draw(_tex, dest, src, Color.White * (_paintIn * (1 - fade)));
    }
}
