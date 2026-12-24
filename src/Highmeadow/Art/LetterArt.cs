using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What the four of them write on: an envelope with a seal of wax, and a sheet with something of its writer's on it. A
/// pressed flower from Marigold, butter and flour from Hanne, a corner of the sky from Ilse, and from Vesna a tune, a
/// ring of wine and a drawing.
/// </summary>
public static class LetterArt
{
    public const int EnvW = 140, EnvH = 88, FlapH = 50, SealW = 25;

    static float H(int x, int y, int seed) => Noise.Hash(x, y, seed);

    /// <summary>The colour of her wax, and the paper she writes on.</summary>
    public static (Color Wax, Color Paper, Color Ink, Color Faint) Of(string who) => who switch
    {
        "marigold" => (Hex(0xD98A2B), Hex(0xF6EFD2), Hex(0x3E4A20), Hex(0x8A9460)),
        "hanne" => (Hex(0xB5432F), Hex(0xFBEFD6), Hex(0x55301C), Hex(0xA88460)),
        "ilse" => (Hex(0x3C4C9A), Hex(0xE8ECF2), Hex(0x232E5C), Hex(0x8490B4)),
        _ => (Hex(0x9A2440), Hex(0xFAEBDC), Hex(0x6E1C28), Hex(0xB98078)),
    };

    static void Grain(Canvas c, int seed, float how = 0.035f) => c.ForEach((x, y, p) =>
        p.A == 0 ? p : p.Mul(1 - how * H(x / 2, y, seed) - (H(x, y, seed + 9) < 0.012f ? 0.07f : 0)));

    /// <summary>The inside of the envelope, seen while it's open: the back, with a coloured lining.</summary>
    public static Canvas Back(string who)
    {
        var (wax, paper, _, _) = Of(who);
        var c = new Canvas(EnvW, EnvH);
        c.Rect(0, 0, EnvW, EnvH, paper.Mul(0.42f));
        c.Rect(1, 1, EnvW - 2, EnvH - 2, paper.Mul(0.74f));
        for (int y = 2; y < 48; y++)
            for (int x = 2; x < EnvW - 2; x++)
            {
                var lining = wax.Mix(paper, 0.45f).Mul(0.62f + 0.004f * y);
                c.Set(x, y, (x + y) % 8 == 0 || (x - y + 400) % 8 == 0 ? lining.Mul(1.16f) : lining);
            }
        return c;
    }

    /// <summary>The front of it: three corners folded in, with the slip showing above them.</summary>
    public static Canvas Pocket(string who)
    {
        var (_, paper, _, _) = Of(who);
        var c = new Canvas(EnvW, EnvH);
        Color line = paper.Mul(0.42f), fold = paper.Mul(0.8f), light = paper.Mix(Color.White, 0.5f);
        int mid = EnvW / 2;
        for (int x = 0; x < EnvW; x++)
        {
            // The two sides run in to the middle; the bottom one lies over them.
            int side = (int)(Math.Min(x, EnvW - 1 - x) * 0.72f);
            for (int y = side; y < EnvH; y++) c.Set(x, y, paper.Mul(0.95f));
            if (side < EnvH) c.Set(x, side, fold);
            int bottom = EnvH - 4 - (int)(Math.Min(x, EnvW - 1 - x) * 0.62f);
            for (int y = Math.Max(bottom, 0); y < EnvH; y++) c.Set(x, y, y == bottom ? light : y == bottom - 1 ? fold : paper);
            if (bottom - 1 > side) c.Set(x, bottom - 1, fold);
        }
        c.VLine(0, 0, EnvH - 1, line);
        c.VLine(EnvW - 1, 0, EnvH - 1, line);
        c.HLine(0, EnvW - 1, EnvH - 1, line);
        c.HLine(1, EnvW - 2, EnvH - 2, paper.Mul(0.86f));
        _ = mid;
        Grain(c, 61);
        return c;
    }

    /// <summary>The flap, hanging down; opened, it's the same one upside down, with its lining to the front.</summary>
    public static Canvas Flap(string who, bool inside)
    {
        var (wax, paper, _, _) = Of(who);
        var c = new Canvas(EnvW, FlapH);
        Color line = paper.Mul(0.42f);
        for (int x = 0; x < EnvW; x++)
        {
            int end = 2 + (int)(Math.Min(x, EnvW - 1 - x) * 0.66f);
            // (Round at the point.)
            end = Math.Min(end, FlapH - 3 - Math.Abs(x - EnvW / 2) / 9);
            for (int y = 0; y <= end; y++)
            {
                var lining = wax.Mix(paper, 0.45f);
                var p = inside && y < end - 3 ? (x + y) % 8 == 0 || (x - y + 400) % 8 == 0 ? lining.Mul(1.1f) : lining : paper;
                c.Set(x, y, y == end ? line : y == end - 1 ? paper.Mul(inside ? 0.96f : 0.84f) : p);
            }
        }
        c.HLine(0, EnvW - 1, 0, inside ? line : paper.Mul(0.9f));
        Grain(c, 67);
        return c;
    }

    /// <summary>The wax, with something pressed into it: a leaf, an ear of wheat, a star or a note.</summary>
    public static Canvas Seal(string who)
    {
        var wax = Of(who).Wax;
        var c = new Canvas(SealW, SealW);
        float m = (SealW - 1) / 2f;
        for (int y = 0; y < SealW; y++)
            for (int x = 0; x < SealW; x++)
            {
                float dx = x - m, dy = y - m, a = MathF.Atan2(dy, dx), d = MathF.Sqrt(dx * dx + dy * dy);
                float edge = m - 0.6f + 0.9f * MathF.Sin(a * 5 + who.Length) + 0.6f * MathF.Sin(a * 3 + 1);
                if (d > edge) continue;
                float lit = (-dx - dy) / (edge * 1.5f);
                var p = d > edge - 1.1f ? wax.Mul(0.5f) : d > 7.6f ? wax.Mul(1 + 0.28f * lit) : d > 6.7f ? wax.Mul(0.72f - 0.2f * lit) : wax.Mul(0.92f - 0.1f * lit);
                c.Set(x, y, p);
            }
        c.Set(6, 5, wax.Mix(Color.White, 0.7f)); c.Set(7, 4, wax.Mix(Color.White, 0.6f)); c.Set(5, 6, wax.Mix(Color.White, 0.4f));
        string[] sign = who switch
        {
            "marigold" => new[] { "....#....", "..#.#.#..", ".##.#.##.", "..#####..", "####o####", "..#####..", ".##.#.##.", "..#.#.#..", "....#...." },
            "hanne" => new[] { "....#....", "...#.#...", "..#.#.#..", "...#.#...", "..#.#.#..", "...#.#...", "....#....", "....#....", "....#...." },
            "ilse" => new[] { "....#....", "....#....", "...###...", "..#####..", "#########", "..#####..", "...###...", "....#....", "....#...." },
            _ => new[] { "...#####.", "...#...#.", "...#####.", "...#...#.", "...#...#.", "...#...#.", ".###.###.", ".###.###.", "........." },
        };
        c.Ascii(sign, new Dictionary<char, Color> { ['#'] = wax.Mix(Color.White, 0.34f), ['o'] = wax.Mul(0.55f) }, 8, 8);
        return c;
    }

    /// <summary>The sheet it's written on, in this size. <paramref name="doodle"/>: how far down there's room for a drawing, or 0.</summary>
    public static Canvas Sheet(string who, int which, int w, int h, int doodle)
    {
        var (wax, paper, ink, faint) = Of(who);
        var c = new Canvas(w, h);
        int seed = who.Length * 31 + which * 7;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // The edge is a little uneven, as paper made by hand is.
                int l = H(0, y / 3, seed) < 0.3f ? 1 : 0, r = H(1, y / 3, seed) < 0.3f ? 1 : 0, t = H(x / 4, 2, seed) < 0.3f ? 1 : 0, b = H(x / 4, 3, seed) < 0.3f ? 1 : 0;
                if (x < l || x >= w - r || y < t || y >= h - b) continue;
                int near = Math.Min(Math.Min(x - l, w - 1 - r - x), Math.Min(y - t, h - 1 - b - y));
                var p = paper;
                if (near == 0) p = paper.Mul(0.6f);
                else if (near < 9) p = paper.Mul(0.93f + 0.0078f * near);
                float cloud = Noise.Smooth(x / 38f, y / 30f, seed);
                p = p.Mul(0.975f + 0.03f * cloud);
                c.Set(x, y, p);
            }
        // Folded twice to go into the envelope.
        for (int k = 1; k < 3; k++)
        {
            int y = h * k / 3;
            for (int x = 2; x < w - 2; x++)
            {
                c.Tint(x, y, c.Get(x, y).Mul(0.92f));
                c.Tint(x, y + 1, c.Get(x, y + 1).Mix(Color.White, 0.35f));
            }
        }
        Grain(c, seed, 0.03f);
        switch (who)
        {
            case "marigold": Pressed(c, w - 25, 22, which); Sprig(c, 9, h - 12, faint); Thumb(c, w - 20, h - 20, Hex(0x7A5230)); break;
            case "hanne": Butter(c, w - 34, 24, seed); Wheat(c, w - 17, h - 11, faint); Flour(c, seed); break;
            case "ilse": Stars(c, w, h, which, ink, faint); break;
            default:
                Wine(c, w - 30, 27, wax);
                Tune(c, 14, h - 23, w - 28, which, faint);
                if (doodle > 0) Doodle(c, 18, doodle, ink, wax);
                break;
        }
        return c;
    }

    static void Rub(Canvas c, int x, int y, Color with, float how)
    {
        if (c.Has(x, y)) c.Tint(x, y, c.Get(x, y).Mix(with, how));
    }

    /// <summary>A flower that has lain in a heavy book for a while, under a strip of gummed paper.</summary>
    static void Pressed(Canvas c, int x, int y, int which)
    {
        Color petal = Hex(new uint[] { 0xE0912E, 0xC9739A, 0x7E86C8, 0xDDB63C, 0xCF5A3C }[which % 5]), heart = Hex(0x8A5A22), stem = Hex(0x6F8240);
        c.Line(x, y + 4, x - 3, y + 24, stem);
        c.Line(x - 2, y + 15, x - 8, y + 11, stem); c.Line(x - 8, y + 11, x - 6, y + 14, stem.Mul(1.15f));
        c.Line(x - 2, y + 18, x + 5, y + 14, stem); c.Line(x + 5, y + 14, x + 3, y + 17, stem.Mul(1.15f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.PI / 4 + 0.2f;
            for (float d = 2; d < 7.6f; d += 0.5f)
                for (float s = -1.4f; s <= 1.4f; s += 0.7f)
                {
                    int px = (int)MathF.Round(x + MathF.Cos(a) * d - MathF.Sin(a) * s), py = (int)MathF.Round(y + (MathF.Sin(a) * d + MathF.Cos(a) * s) * 0.9f);
                    c.Tint(px, py, petal.Mul(d > 6.4f ? 0.8f : Math.Abs(s) < 0.4f ? 0.9f : 1.05f));
                }
        }
        c.Ellipse(x, y, 2.4f, 2.2f, heart);
        c.Set(x - 1, y - 1, heart.Mul(1.5f));
        for (int yy = 0; yy < 5; yy++)
            for (int xx = -8; xx < 6; xx++) Rub(c, x - 1 + xx, y + 19 + yy, Color.White, yy is 0 or 4 ? 0.3f : 0.45f);
    }

    static void Sprig(Canvas c, int x, int y, Color ink)
    {
        c.Line(x, y + 4, x + 26, y, ink);
        for (int i = 0; i < 5; i++)
        {
            int bx = x + 4 + i * 5, by = y + 3 - i * 4 / 5;
            c.Line(bx, by, bx + 3, by - 4, ink); c.Line(bx + 3, by - 4, bx + 4, by - 1, ink);
            c.Line(bx, by, bx + 4, by + 3, ink);
        }
    }

    /// <summary>A thumb that has been in the garden.</summary>
    static void Thumb(Canvas c, int x, int y, Color earth)
    {
        for (int yy = -7; yy <= 7; yy++)
            for (int xx = -5; xx <= 5; xx++)
            {
                float d = xx * xx / 28f + yy * yy / 52f;
                if (d > 1) continue;
                float ring = MathF.Sin(MathF.Sqrt(xx * xx * 1.4f + (yy + 2) * (yy + 2) * 0.8f) * 2.5f);
                Rub(c, x + xx, y + yy, earth, ring > 0 ? 0.3f * (1 - d * 0.6f) : 0.05f);
            }
    }

    static void Butter(Canvas c, int x, int y, int seed)
    {
        for (int yy = -13; yy <= 13; yy++)
            for (int xx = -17; xx <= 17; xx++)
            {
                float d = MathF.Sqrt(xx * xx / 240f + yy * yy / 130f) + 0.16f * Noise.Smooth((x + xx) / 5f, (y + yy) / 5f, seed);
                if (d < 1) Rub(c, x + xx, y + yy, Hex(0xE0B04E), d > 0.9f ? 0.34f : 0.2f);
            }
    }

    static void Flour(Canvas c, int seed)
    {
        for (int i = 0; i < 130; i++)
        {
            int x = (int)(H(i, 1, seed) * c.W), y = (int)(H(i, 2, seed) * H(i, 3, seed) * c.H);
            Rub(c, x, c.H - 1 - y, Color.White, 0.75f);
        }
    }

    static void Wheat(Canvas c, int x, int y, Color ink)
    {
        c.Line(x, y + 4, x - 4, y - 26, ink);
        for (int i = 0; i < 6; i++)
        {
            int by = y - 26 + i * 3, bx = x - 4 + i / 3;
            c.Line(bx, by + 3, bx - 4, by, ink); c.Line(bx, by + 3, bx + 4, by - 1, ink);
            c.Set(bx - 3, by + 2, ink); c.Set(bx + 3, by + 1, ink);
        }
        c.Line(x - 4, y - 26, x - 5, y - 33, ink);
    }

    /// <summary>Some stars down the side, and a few of them joined up: another figure on every letter.</summary>
    static void Stars(Canvas c, int w, int h, int which, Color ink, Color faint)
    {
        for (int i = 0; i < 46; i++)
        {
            int x = (int)(H(i, 5, 311 + which) * w), y = (int)(H(i, 6, 311 + which) * h);
            if (x > 12 && x < w - 58 || x < 4 || x > w - 5 || y < 4 || y > h - 5) continue;
            Rub(c, x, y, faint, H(i, 7, 311) < 0.4f ? 0.9f : 0.5f);
        }
        var figures = new (int X, int Y)[][]
        {
            new[] { (4, 8), (14, 3), (24, 9), (34, 6), (36, 20), (24, 22), (24, 9) },                                  // the ladle
            new[] { (6, 26), (14, 12), (22, 20), (30, 4), (38, 16) },                                                  // the zigzag
            new[] { (18, 2), (20, 14), (8, 20), (20, 14), (34, 18), (20, 14), (22, 28) },                               // the crossing
            new[] { (4, 4), (12, 14), (24, 18), (36, 12), (40, 24), (24, 30), (10, 26), (12, 14) },                     // the boat
            new[] { (20, 28), (6, 14), (10, 4), (20, 10), (30, 4), (36, 14), (20, 28) },                                // the heart
        };
        var f = figures[which % figures.Length];
        int ox = w - 52, oy = 9;
        for (int i = 1; i < f.Length; i++)
        {
            // Dotted lines, with a ruler.
            int n = Math.Max(Math.Abs(f[i].X - f[i - 1].X), Math.Abs(f[i].Y - f[i - 1].Y));
            for (int k = 0; k <= n; k++)
                if (k % 3 != 2) c.Tint(ox + f[i - 1].X + (f[i].X - f[i - 1].X) * k / n, oy + f[i - 1].Y + (f[i].Y - f[i - 1].Y) * k / n, faint);
        }
        foreach (var (x, y) in f)
        {
            c.Rect(ox + x - 1, oy + y, 3, 1, ink); c.Rect(ox + x, oy + y - 1, 1, 3, ink);
        }
    }

    /// <summary>Where a glass stood.</summary>
    static void Wine(Canvas c, int x, int y, Color wine)
    {
        for (int yy = -17; yy <= 17; yy++)
            for (int xx = -17; xx <= 17; xx++)
            {
                float d = MathF.Sqrt(xx * xx + yy * yy), a = MathF.Atan2(yy, xx);
                if (Math.Abs(d - 14.5f) < 1.1f + 0.5f * MathF.Sin(a * 2)) Rub(c, x + xx, y + yy, wine, 0.26f + 0.12f * MathF.Sin(a + 1));
            }
        Rub(c, x - 20, y + 9, wine, 0.35f); Rub(c, x - 19, y + 9, wine, 0.35f); Rub(c, x - 20, y + 10, wine, 0.35f);
    }

    /// <summary>Along the bottom, five lines and a tune on them.</summary>
    static void Tune(Canvas c, int x, int y, int w, int which, Color ink)
    {
        for (int l = 0; l < 5; l++)
            for (int i = 0; i < w; i++) Rub(c, x + i, y + l * 3 + (int)MathF.Round(0.6f * MathF.Sin(i / 41f + which)), ink, 0.5f);
        int[] steps = { 3, 2, 4, 1, 0, 2, 3, 5, 4, 2, 1, 3, 0, 1, 2, 4 };
        for (int i = 0, at = x + 16; at < x + w - 8; i++, at += i % 4 == 0 ? 17 : 12)
        {
            int ny = y + 11 - steps[(i * 3 + which * 5) % steps.Length] * 2 + (i == 0 ? 0 : 1);
            c.Rect(at, ny, 3, 2, ink); c.VLine(at + 3, ny - 7, ny + 1, ink);
            if (i % 3 == 1) { c.Set(at + 4, ny - 6, ink); c.Set(at + 5, ny - 5, ink); }
        }
        // The squiggle they all begin with.
        c.Line(x + 4, y - 2, x + 4, y + 14, ink); c.Line(x + 4, y - 2, x + 7, y + 1, ink); c.Line(x + 7, y + 1, x + 1, y + 7, ink);
        c.Line(x + 1, y + 7, x + 4, y + 11, ink); c.Line(x + 4, y + 11, x + 7, y + 8, ink);
    }

    /// <summary>"That's you, the one with the elbow. That's me. That's the fountain. That's a dog."</summary>
    static void Doodle(Canvas c, int x, int y, Color ink, Color red)
    {
        void L(int ax, int ay, int bx, int by, Color? k = null) => c.Line(x + ax, y + ay, x + bx, y + by, k ?? ink);
        void Round(int cx, int cy, float r)
        {
            for (float a = 0; a < MathF.Tau; a += 0.12f) c.Set(x + cx + (int)MathF.Round(MathF.Cos(a) * r), y + cy + (int)MathF.Round(MathF.Sin(a) * r), ink);
        }
        // You, and a great deal of elbow.
        Round(14, 7, 4.4f); c.Set(x + 12, y + 6, ink); c.Set(x + 16, y + 6, ink); L(12, 9, 16, 9);
        L(8, 3, 20, 3); L(11, 3, 11, 0); L(11, 0, 17, 0); L(17, 0, 17, 3);
        L(14, 12, 14, 24); L(14, 24, 9, 34); L(14, 24, 19, 34); L(14, 15, 0, 11); L(0, 11, 5, 22); L(14, 15, 22, 20);
        // Me, dancing.
        Round(42, 9, 4.4f); c.Set(x + 40, y + 8, ink); c.Set(x + 44, y + 8, ink); L(40, 11, 42, 12); L(42, 12, 44, 11);
        L(37, 7, 33, 16); L(47, 7, 52, 15); L(38, 5, 34, 12); L(46, 5, 50, 12);
        L(42, 14, 42, 20); L(42, 20, 33, 30, red); L(42, 20, 53, 28, red); L(33, 30, 53, 28, red); L(38, 30, 34, 35); L(47, 29, 53, 33);
        L(42, 16, 30, 8); L(42, 16, 54, 6);
        c.Set(x + 57, y + 4, red); c.Set(x + 59, y + 4, red); L(56, 5, 60, 5, red); L(57, 6, 59, 6, red); c.Set(x + 58, y + 7, red);
        // The fountain.
        L(72, 28, 104, 28); L(72, 28, 76, 35); L(76, 35, 100, 35); L(100, 35, 104, 28); L(86, 28, 86, 14); L(90, 28, 90, 14); L(80, 14, 96, 14);
        for (int s = -1; s <= 1; s += 2) { L(88, 12, 88 + s * 6, 6); L(88 + s * 6, 6, 88 + s * 11, 12); L(88 + s * 11, 12, 88 + s * 12, 24); }
        // A dog. It might be a table.
        L(120, 22, 138, 22); L(120, 22, 120, 34); L(124, 23, 124, 34); L(134, 23, 134, 34); L(138, 22, 138, 34); L(120, 22, 115, 14); L(120, 27, 134, 27);
        Round(142, 17, 4.6f); L(139, 13, 137, 18); c.Set(x + 143, y + 16, ink); L(146, 18, 149, 18); L(146, 21, 146, 24, red);
    }
}
