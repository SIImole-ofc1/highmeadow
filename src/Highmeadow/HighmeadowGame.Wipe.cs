using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow;

/// <summary>
/// The pixel wipe: the whole picture breaking up into bigger and bigger squares and going dark, in a
/// wave that rises from the bottom of the screen (going through a door). The scene sets how far it
/// has gone each frame; the picture is drawn at the game's own pixel size, halved again and again so
/// each level's pixels are the average of a square twice as wide as the last, and each band of the
/// screen is shown from the level the wave has reached there.
/// </summary>
public sealed partial class HighmeadowGame
{
    /// <summary>0 clear, 1 covered: set each frame by the scene (it goes back to 0 by itself).</summary>
    public float Wipe;

    /// <summary>True while the wipe clears again: then too the bottom of the screen goes first.</summary>
    public bool WipeClearing;

    /// <summary>Words over the covered screen (where the door leads), and how clearly they show.</summary>
    public string? WipeLabel;
    public float WipeLabelAlpha;

    /// <summary>A line of small words under the label while the screen is covered (waiting on the host).</summary>
    public string? WipeNote;

    const int WipeLevels = 5, WipeBand = 1 << WipeLevels;

    RenderTarget2D? _wipeSrc;
    readonly RenderTarget2D?[] _wipeMip = new RenderTarget2D?[WipeLevels + 1];
    static readonly RasterizerState Scissored = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    /// <summary>How far the wave has got at a row of the screen: 0 untouched, 1 big squares gone dark.</summary>
    float WipeAt(float y, float h)
    {
        const float spread = 0.7f;
        // Covering starts at the bottom; clearing also frees the bottom first, so the wave always rises.
        float d = WipeClearing ? y / h : 1 - y / h;
        return Math.Clamp((Wipe * (1 + spread) - d) / spread, 0, 1);
    }

    void EnsureWipeTargets(int w, int h)
    {
        if (_wipeSrc != null && _wipeSrc.Width == w && _wipeSrc.Height == h) return;
        _wipeSrc?.Dispose();
        _wipeSrc = new RenderTarget2D(GraphicsDevice, w, h);
        for (int k = 1; k <= WipeLevels; k++)
        {
            _wipeMip[k]?.Dispose();
            int b = 1 << k;
            _wipeMip[k] = new RenderTarget2D(GraphicsDevice, (w + b - 1) / b, (h + b - 1) / b);
        }
    }

    /// <summary>Draws the wiped picture into a target (null: the screen) at dest, scale screen pixels to a game pixel.</summary>
    void DrawWiped(RenderTarget2D? target, Rectangle dest, int scale)
    {
        int w = ViewW, h = ViewH;
        EnsureWipeTargets(w, h);
        var whole = new Rectangle(0, 0, w, h);
        GraphicsDevice.SetRenderTarget(_wipeSrc);
        GraphicsDevice.Clear(Color.Black);
        DrawPicture(whole, 1);
        DrawBrightness(whole, 1);
        Texture2D prev = _wipeSrc!;
        for (int k = 1; k <= WipeLevels; k++)
        {
            var t = _wipeMip[k]!;
            GraphicsDevice.SetRenderTarget(t);
            Batch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp);
            Batch.Draw(prev, new Rectangle(0, 0, t.Width, t.Height), new Rectangle(0, 0, t.Width * 2, t.Height * 2), Color.White);
            Batch.End();
            prev = t;
        }

        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(new Color(12, 10, 16));
        GraphicsDevice.ScissorRectangle = dest;
        Batch.Begin(samplerState: SamplerState.PointClamp, rasterizerState: Scissored);
        for (int y0 = 0; y0 < h; y0 += WipeBand)
        {
            float l = WipeAt(y0 + WipeBand / 2f, h);
            int k = (int)MathF.Round(l * WipeLevels), b = 1 << k;
            Texture2D src = k == 0 ? _wipeSrc! : _wipeMip[k]!;
            int cols = (w + b - 1) / b;
            var band = new Rectangle(dest.X, dest.Y + y0 * scale, cols * b * scale, WipeBand * scale);
            Batch.Draw(src, band, new Rectangle(0, y0 / b, cols, WipeBand / b), Color.White);
            float dark = Smooth(0.25f, 1f, l);
            if (dark > 0) Batch.Draw(Gfx.Pixel, band, Color.Black * dark);
        }
        Batch.End();

        if ((WipeLabel != null && WipeLabelAlpha > 0) || WipeNote != null)
        {
            Batch.Begin(samplerState: SamplerState.PointClamp,
                transformMatrix: Matrix.CreateScale(scale) * Matrix.CreateTranslation(dest.X, dest.Y, 0));
            if (WipeLabel != null && WipeLabelAlpha > 0) DrawDoorCard(Batch, WipeLabel, WipeLabelAlpha, Time, w, h);
            if (WipeNote != null)
            {
                var f = Gfx.Font;
                f.DrawOutlined(Batch, WipeNote, new Vector2(w / 2 - f.Measure(WipeNote) / 2, h / 2 + 37), Hex(0xFFF3D6), Hex(0x2A1E22));
            }
            Batch.End();
        }
    }

    /// <summary>Where a door leads, in the middle of the dark screen, with three dots running under it.</summary>
    public static void DrawDoorCard(SpriteBatch sb, string label, float a, float t, int w, int h)
    {
        int px = Lettering.Knows(label) ? Lettering.Fit(label, w - 80, Math.Clamp(h / 13, 20, 30), 13) : 0;
        if (px > 0) Lettering.Middle(sb, label, w / 2f, h / 2f, px, Lettering.Cream, a);
        else Gfx.Font.DrawCentered(sb, label, new Vector2(w / 2f, h / 2f - 16), Hex(0xFFF3D6) * a, 2);
        // A gold line opens out under it from a small diamond, thinning towards its ends.
        int half = (int)((Math.Max(60, (px > 0 ? Lettering.Measure(label, px) : Gfx.Font.Measure(label) * 2) / 2 + 14)) * a), y = h / 2 + 19;
        for (int i = 6; i < half; i++)
        {
            float on = a * (1 - i / (float)Math.Max(half, 1));
            sb.Fill(w / 2 + i, y, 1, 1, Hex(0xE8B83E) * on);
            sb.Fill(w / 2 - i, y, 1, 1, Hex(0xE8B83E) * on);
        }
        for (int i = -3; i <= 3; i++) sb.Fill(w / 2 - (3 - Math.Abs(i)), y + i, 7 - 2 * Math.Abs(i), 1, (i < 0 ? Hex(0xFFE08A) : Hex(0xC8862A)) * a);
        for (int i = 0; i < 3; i++)
        {
            float on = 0.3f + 0.7f * Math.Max(0, MathF.Sin(t * 7 - i * 0.9f));
            sb.Fill(w / 2 - 8 + i * 7, y + 9, 2, 2, Hex(0xE8B83E) * (a * on));
        }
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
