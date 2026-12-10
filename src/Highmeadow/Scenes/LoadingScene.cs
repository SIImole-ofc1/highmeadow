using System.Diagnostics;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The loading screen: one of the painted scenes, picked at random each time, with the game's
/// name, a tip and a progress bar. It runs the loading work a little each frame so the scene
/// keeps moving, stays up long enough to enjoy, then fades into what comes next.
/// </summary>
public sealed class LoadingScene : IScene
{
    readonly HighmeadowGame _g;
    readonly IEnumerator<string> _steps;
    readonly int _total;
    readonly Func<IScene> _next;
    readonly int _art, _seed;
    readonly string _tip;
    int _done;
    bool _finished, _switched;
    float _t, _shown, _fadeOut = -1;

    /// <summary>The shortest time the screen stays up, so it never just flashes by.</summary>
    const float MinTime = 2.6f;

    public LoadingScene(HighmeadowGame g, IEnumerable<string> steps, int total, Func<IScene> next, int? art = null)
    {
        _g = g;
        _steps = steps.GetEnumerator();
        _total = Math.Max(1, total);
        _next = next;
        var rng = new Random();
        _art = art ?? rng.Next(LoadingArt.Count);
        _seed = rng.Next(1000);
        _tip = LoadingArt.Tips[rng.Next(LoadingArt.Tips.Length)];
    }

    public void Update(float dt)
    {
        _t += dt;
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
        if (_finished && _t >= MinTime && _shown > 0.985f && _fadeOut < 0) _fadeOut = 0;
        // Once everything is ready, any key skips the wait.
        if (_finished && _fadeOut < 0 && (_g.Input.AnyKeyPressed || _g.Input.LeftPressed)) _fadeOut = 0;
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

    public void Draw(SpriteBatch sb)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        var f = Gfx.Font;
        sb.Begin(samplerState: SamplerState.PointClamp);
        LoadingArt.Draw(sb, _art, _t, w, h, _seed);

        // A soft dark band behind the words at the bottom.
        sb.Draw(Gfx.FadeDown, new Rectangle(0, h - 74, w, 74), null, Color.Black * 0.55f, 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);

        // The name, large, with the scene's title under it.
        float rise = MathF.Min(1, _t * 1.5f);
        f.DrawCentered(sb, "Highmeadow", new Vector2(w / 2f + 2, h * 0.16f + 2 + (1 - rise) * 6), Hex(0x2A1E22) * (0.6f * rise), 3);
        f.DrawCentered(sb, "Highmeadow", new Vector2(w / 2f, h * 0.16f + (1 - rise) * 6), Hex(0xFFF3D6) * rise, 3);
        f.DrawCentered(sb, LoadingArt.Names[_art % LoadingArt.Count], new Vector2(w / 2f, h * 0.16f + 30), Hex(0xFFF3D6) * (0.75f * rise));

        // The tip, wrapped to fit.
        var lines = f.Wrap(_tip, Math.Min(w - 40, 340));
        for (int i = 0; i < lines.Count; i++)
            f.DrawCentered(sb, lines[i], new Vector2(w / 2f, h - 42 + i * 10), Hex(0xE8DCC0) * 0.9f);

        // The progress bar, with a little light running along it.
        int bw = Math.Min(200, w - 60), bx = w / 2 - bw / 2, by = h - 16;
        sb.Fill(bx - 1, by - 1, bw + 2, 6, Hex(0x2A1E22) * 0.8f);
        sb.Fill(bx, by, bw, 4, Hex(0x4A3A30) * 0.8f);
        int fill = (int)(bw * _shown);
        sb.Fill(bx, by, fill, 4, Hex(0xE8B83E));
        sb.Fill(bx, by, fill, 1, Hex(0xFFE08A));
        float run = (_t * 0.8f) % 1;
        if (fill > 4) sb.Draw(Gfx.Glow, new Rectangle(bx + (int)(run * fill) - 6, by - 4, 12, 12), Hex(0xFFE08A) * 0.5f);

        float fade = Math.Max(1 - MathF.Min(1, _t * 3), Math.Max(0, _fadeOut));
        if (fade > 0) sb.Fill(new Rectangle(0, 0, w, h), Color.Black * fade);
        sb.End();
    }
}
