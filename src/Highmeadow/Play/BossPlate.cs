using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The plate across the top of the screen while a boss is up: its name in black letters, and under it a bar forged of iron
/// and gold with a skull at one end and a jewel in the boss's own colour at the other. The skull's eyes light up when the
/// boss is roused, and embers come off what's left of its health. With two bosses up at once the plates are smaller.
/// </summary>
static class BossPlate
{
    /// <summary>How far the iron reaches past the health at either end, and above it.</summary>
    const int Cap = 24, Over = 9, High = 27, Thick = 8;

    static readonly Dictionary<(int W, uint Jewel), Print> Frames = new();

    /// <summary>How long the health is: shorter in a narrow window, and when two bosses share the top of the screen.</summary>
    public static int Width(bool two) => HighmeadowGame.ViewW < 560 ? 156 : two ? 180 : 232;
    /// <summary>From one plate to the next.</summary>
    static int Row(bool two) => two ? 37 : 46;
    /// <summary>Where the room under so many plates begins.</summary>
    public static int Bottom(int count) => count == 0 ? 8 : 8 + Row(count > 1) * count;

    /// <summary>One boss's plate, the row-th from the top.</summary>
    /// <param name="shown">The health it's seen to have, easing down after a blow; real is what it has.</param>
    public static void Draw(SpriteBatch sb, string name, string epithet, Color color, float real, float shown, bool angry, float slide, int row, bool two, float t)
    {
        int w = Width(two), mid = HighmeadowGame.ViewW / 2, x = mid - w / 2;
        float ease = 1 - MathF.Pow(1 - slide, 3);
        int top = 8 + row * Row(two) - (int)((1 - ease) * 30), y = top + (two ? 18 : 21);
        uint jewel = (uint)(color.R << 16 | color.G << 8 | color.B);
        if (!Frames.TryGetValue((w, jewel), out var print)) Frames[(w, jewel)] = print = new Print(() => Paint(w, color));

        // The health, with what the last blows took in pale gold behind it.
        sb.Fill(new Rectangle(x, y, w, Thick), Hex(0x1C1216) * slide);
        int full = (int)MathF.Ceiling(w * Math.Clamp(real, 0, 1)), was = (int)(w * Math.Clamp(shown, 0, 1));
        if (was > full) sb.Fill(new Rectangle(x + full, y, was - full, Thick), Hex(0xF6E2A0) * slide);
        var fill = angry ? Color.Lerp(Hex(0xD8402A), Hex(0xFF8A3A), 0.5f + 0.5f * MathF.Sin(t * 8)) : color;
        for (int i = 0; i < Thick; i++)
        {
            float lit = i switch { 0 => 1.3f, 1 => 1.5f, 2 => 1.15f, 3 or 4 => 1, 5 => 0.86f, 6 => 0.7f, _ => 0.55f };
            sb.Fill(new Rectangle(x, y + i, full, 1), (lit > 1 ? Color.Lerp(fill, Color.White, lit - 1) : fill.Mul(lit)) * slide);
        }
        // A gleam goes along it every few seconds, and its end is bright.
        int gleam = (int)(t * 90 % (w * 2.4f));
        for (int i = 0; i < Thick; i++)
        {
            int at = gleam - i, wide = Math.Min(5, full - at);
            if (at >= 0 && wide > 0) sb.Fill(new Rectangle(x + at, y + i, wide, 1), Color.White * (0.22f * slide));
        }
        if (full > 1 && full < w) sb.Fill(new Rectangle(x + full - 1, y, 1, Thick), Color.White * (0.6f * slide));

        if (print.Tex is { } frame)
        {
            sb.Draw(frame, new Vector2(x - Cap, y - Over), Color.White * slide);
            if (angry)
            {
                // Roused: fire in the skull's eyes, and embers off the health that's left.
                float glow = 0.7f + 0.3f * MathF.Sin(t * 11);
                foreach (int ex in new[] { -16, -11 })
                {
                    sb.Fill(new Rectangle(x + ex, y + 2, 2, 2), Hex(0xFF4A26) * (glow * slide));
                    sb.Fill(new Rectangle(x + ex, y + 2, 1, 1), Hex(0xFFE08A) * (glow * slide));
                }
                for (int i = 0; i < 9 && full > 8; i++)
                {
                    float life = (t * 0.9f + i * 0.37f) % 1;
                    int seed = i * 31 + (int)(t * 0.9f + i * 0.37f) * 17;
                    float ex = x + Noise.Hash(seed, i, 5) * full + MathF.Sin(t * 5 + i) * 2;
                    sb.Fill(new Rectangle((int)ex, (int)(y - life * 13), 1, life < 0.5f ? 2 : 1), Color.Lerp(Hex(0xFFD86A), Hex(0xE0401E), life) * ((1 - life) * slide));
                }
            }
        }

        // The name over it in black letters, and what it is beside or under it.
        int px = Lettering.Knows(name) ? Lettering.Fit(name, w, two ? 14 : 17, 11) : 0;
        if (px > 0) Lettering.Middle(sb, name, mid, y - 8, px, Lettering.Cream, slide);
        else Gfx.Font.DrawOutlined(sb, name, new Vector2(mid - Gfx.Font.Measure(name) / 2, y - 17), Hex(0xFFF3D6) * slide, Hex(0x1A1214) * slide);
        Gfx.Font.DrawOutlined(sb, epithet, new Vector2(mid - Gfx.Font.Measure(epithet) / 2, y + Thick + 4), Color.Lerp(color, Hex(0xFFF3D6), 0.72f) * slide, Hex(0x1A1214) * slide);
    }

    /// <summary>The iron round the health: a hole of the health's size, a skull in a ring left of it, a jewel right of it.</summary>
    static Canvas Paint(int w, Color jewel)
    {
        var c = new Canvas(w + Cap * 2, High);
        Color ink = Hex(0x140E10), dark = Hex(0x332A2C), iron = Hex(0x544A4A), light = Hex(0x857874), gold = Hex(0xD8A648), deep = Hex(0x8A5C24), shine = Hex(0xFFE9A0);
        int x0 = Cap, x1 = Cap + w - 1, y0 = Over, y1 = Over + Thick - 1;

        // Two rails, the upper one catching the light, with rivets.
        c.Rect(x0 - 6, y0 - 4, w + 12, 4, iron);
        c.Rect(x0 - 6, y1 + 1, w + 12, 4, dark);
        c.HLine(x0 - 6, x1 + 6, y0 - 4, light);
        c.HLine(x0 - 6, x1 + 6, y1 + 4, Hex(0x231B1D));
        c.HLine(x0 - 1, x1 + 1, y0 - 1, deep);
        c.HLine(x0 - 1, x1 + 1, y1 + 1, gold);
        for (int x = x0 + 10; x < x1 - 4; x += 14) { c.Set(x, y0 - 3, Hex(0xA89A92)); c.Set(x, y1 + 3, Hex(0x6A5E5C)); }
        // Marks at the quarters, and a bigger one in the middle: that's where most of them lose their temper.
        for (int q = 1; q < 4; q++)
        {
            int x = x0 + w * q / 4, big = q == 2 ? 3 : 2;
            for (int i = 0; i < big + 1; i++)
            {
                c.HLine(x - big + i, x + big - i, y0 - 2 + i, i == 0 ? shine : gold);
                c.HLine(x - big + i, x + big - i, y1 + 2 - i, i == 0 ? deep : gold);
            }
        }

        // Left: thorns, a gold ring, and in it the skull.
        int sx = x0 - 13, sy = Over + 4;
        c.Poly(iron, new Vector2(sx - 6, sy - 6), new Vector2(sx - 11, sy), new Vector2(sx - 6, sy + 6));
        foreach (int up in new[] { -1, 1 })
            c.Poly(iron, new Vector2(sx - 3, sy + up * 8), new Vector2(sx + 1, sy + up * 13), new Vector2(sx + 4, sy + up * 8));
        c.Ellipse(sx + 0.5f, sy + 0.5f, 10.5f, 10.5f, deep);
        c.Ellipse(sx, sy, 9.6f, 9.6f, gold);
        c.Ellipse(sx + 0.5f, sy + 0.5f, 7.8f, 7.8f, Color.Lerp(jewel, Hex(0x120A10), 0.78f));
        for (int a = 0; a < 5; a++) c.Set((int)(sx - 8.6f + a * 0.6f), sy - 1 - a, shine);
        c.Ball(sx + 0.5f, sy - 1, 5.4f, 4.8f, Hex(0xFBF5E0), Hex(0xE2D6B4), Hex(0xAFA17E));
        c.Rect(sx - 2, sy + 3, 6, 3, Hex(0xD0C39E));
        foreach (int tooth in new[] { sx - 1, sx + 1, sx + 3 }) c.Set(tooth, sy + 5, ink);
        c.Rect(sx - 3, sy - 2, 3, 3, ink);
        c.Rect(sx + 2, sy - 2, 3, 3, ink);
        c.Rect(sx, sy + 2, 2, 1, ink);

        // Right: the jewel, cut to a point, in a setting that ends in a spike.
        int jx = x1 + 11, jy = Over + 4;
        c.Poly(iron, new Vector2(jx + 4, jy - 5), new Vector2(jx + 12, jy), new Vector2(jx + 4, jy + 5));
        foreach (int up in new[] { -1, 1 })
            c.Poly(iron, new Vector2(jx - 3, jy + up * 6), new Vector2(jx, jy + up * 12), new Vector2(jx + 3, jy + up * 6));
        for (int y = -9; y <= 9; y++)
            for (int x = -9; x <= 9; x++)
            {
                int d = Math.Abs(x) + Math.Abs(y);
                if (d > 9) continue;
                Color at = d > 7 ? (x + y < 0 ? gold : deep) : d > 6 ? ink
                    : x < 0 && y < 0 ? Color.Lerp(jewel, Color.White, 0.55f) : y < 0 ? Color.Lerp(jewel, Color.White, 0.2f) : x < 0 ? jewel : jewel.Mul(0.62f);
                c.Set(jx + x, jy + y, at);
            }
        c.Set(jx - 2, jy - 2, Color.White);
        c.Set(jx - 3, jy - 1, Color.White);

        // The hole for the health, and a line of ink round the whole of it.
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if ((y > y0 && y < y1) || c.Get(x, y) != gold) c.Set(x, y, Color.Transparent);
        var copy = c.Px.ToArray();
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                if (copy[y * c.W + x].A > 0 || x >= x0 && x <= x1 && y >= y0 && y <= y1) continue;
                bool by = x > 0 && copy[y * c.W + x - 1].A > 0 || x < c.W - 1 && copy[y * c.W + x + 1].A > 0 || y > 0 && copy[(y - 1) * c.W + x].A > 0 || y < c.H - 1 && copy[(y + 1) * c.W + x].A > 0;
                if (by) c.Set(x, y, ink);
            }
        return c;
    }
}
