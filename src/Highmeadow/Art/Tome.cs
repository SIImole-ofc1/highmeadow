using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Where everything is in the book of beasts when it lies open, this wide and high with its boards.</summary>
public sealed class TomePlan
{
    /// <summary>Room round the book in its picture, for the clasps; how far the boards stick out under the pages; and the pages' edges.</summary>
    public const int Margin = 16, Board = 7, Edge = 5;
    /// <summary>How far the picture's frame reaches out round it.</summary>
    public const int Around = 15;

    public readonly int W, H;
    public readonly Rectangle PageL, PageR, InL, InR, Pic;
    public int Mid => W / 2;

    public TomePlan(int w, int h)
    {
        (W, H) = (w & ~1, h);
        int tall = H - 2 * Board - 2, wide = Mid - Board - Edge;
        PageL = new Rectangle(Board + Edge, Board, wide, tall);
        PageR = new Rectangle(Mid, Board, wide, tall);
        InL = new Rectangle(PageL.X + 13, PageL.Y + 9, wide - 28, tall - 20);
        InR = new Rectangle(PageR.X + 15, PageR.Y + 9, wide - 30, tall - 20);
        int pw = InL.Width - 14;
        Pic = new Rectangle(InL.X + 7, InL.Y + 33, pw, Math.Min((int)(pw * 0.62f), InL.Height - 33 - 58));
    }
}

/// <summary>
/// The book of beasts: an old hunter's book in cracked black leather with iron on its corners, its pages of skin gone
/// brown, burnt at the edges and stained, with thorns and roses in the margins. Everything in it is painted here;
/// <see cref="Play.Journal"/> turns its pages.
/// </summary>
public static class Tome
{
    static readonly Color[] Black = Steps(0x050304, 0x140D0D, 0x271A18, 0x3E2A26, 0x624840, 0x937264);
    static readonly Color[] Vellum = Steps(0x120805, 0x3A2212, 0x76522E, 0xAC8856, 0xCDAF7E, 0xE4CE9E);
    static readonly Color[] Steel = Steps(0x08080C, 0x1E1E26, 0x3C3E46, 0x686C72, 0xA09E94, 0xE8DEC0);
    static readonly Color[] Blood = Steps(0x1E0408, 0x4C0A10, 0x8A1A1A, 0xC23C2A, 0xF08A64);
    static readonly Color[] Bone = Steps(0x3A281A, 0x7E6244, 0xBCA078, 0xE6D2A6, 0xFFF6DA);
    static readonly Color[] Moss = Steps(0x10160C, 0x26321A, 0x46562C, 0x74824A, 0xB0B47C);
    static readonly Color[] Dusk = Steps(0x0C0E1A, 0x20263C, 0x3E4866, 0x6C7A98, 0xACB8C8);

    static float Leather(int x, int y, int seed)
    {
        float crack = MathF.Abs(N.F(x / 9f, y / 9f, seed + 5, 3) - 0.5f);
        return Hide(x, y, seed) * 0.9f - (crack < 0.014f ? 0.17f : crack < 0.026f ? -0.05f : 0);
    }

    // ───────────────────────── The open book ─────────────────────────

    /// <summary>The book lying open with nothing on its pages yet, and <see cref="TomePlan.Margin"/> round it.</summary>
    public static Canvas Open(TomePlan p)
    {
        const int M = TomePlan.Margin;
        int W = p.W, H = p.H, mid = p.Mid;
        var c = new Canvas(W + 2 * M, H + 2 * M);
        // The boards.
        Relief(c, M, M, M + W, M + H, (x, y) =>
        {
            float e = In(x, y, M, M, M + W - 1, M + H - 1, 5);
            return float.IsNaN(e) ? e : Math.Min(3, e) * 0.7f;
        }, Black, 0.40f, 0.20f, (x, y) => Leather(x, y, 501) - (Math.Abs(x - M - mid) < 9 ? 0.16f * (1 - Math.Abs(x - M - mid) / 9f) : 0));
        Pages(c, p, M, M);
        // Threads of red and bone hold the pages at the top and bottom of the spine.
        foreach (int y in new[] { p.PageL.Y - 3, p.PageL.Bottom - 1 })
            for (int q = -13; q <= 13; q++)
                for (int r = 0; r < 4; r++)
                {
                    bool rim = r is 0 or 3 || Math.Abs(q) == 13;
                    c.Set(M + mid + q, M + y + r, rim ? Line : (q + r + 30) / 3 % 2 == 0 ? Of(Blood, 0.62f - r * 0.1f) : Of(Bone, 0.62f - r * 0.12f));
                }
        foreach (int fx in new[] { 0, 1 }) foreach (int fy in new[] { 0, 1 }) Corner(c, fx == 0 ? M : M + W - 1, fy == 0 ? M : M + H - 1, fx == 0 ? 1 : -1, fy == 0 ? 1 : -1, 27, false);
        foreach (float at in new[] { 0.27f, 0.73f })
        {
            Clasp(c, M + W - 8, M + (int)(H * at));
            Pin(c, M - 1, M + (int)(H * at));
        }
        return c;
    }

    static void Pages(Canvas c, TomePlan p, int ox, int oy)
    {
        int mid = p.Mid, top = p.PageL.Y, bottom = p.PageL.Bottom, wide = p.PageL.Width;
        // The burnt bites out of their edges: where from the fold (left is less than nothing), how far down, how big.
        var bites = new (float X, float Y, float R)[]
        {
            (-wide, p.H * 0.62f, 9), (-wide + 30, bottom, 7), (-wide * 0.36f, top - 1, 5), (wide, p.H * 0.24f, 8), (wide - 3, bottom - 2, 13), (wide * 0.44f, bottom + 1, 6), (-wide + 2, top, 8), (wide, p.H * 0.70f, 5),
        };
        for (int y = top; y < bottom + 3; y++)
            for (int x = mid - wide - TomePlan.Edge; x < mid + wide + TomePlan.Edge; x++)
            {
                float from = x + 0.5f - mid, far = MathF.Abs(from);
                bool under = far > wide || y >= bottom;
                float e = Math.Min(wide - far, Math.Min(y - top + 0.5f, bottom - y - 0.5f));
                float rag = (N.F(x / 7f, y / 7f, 81, 3) - 0.5f) * 8f + (N.V(x / 2.1f, y / 2.1f, 82) - 0.5f) * 1.8f;
                e = under ? -1 : e + Math.Min(0.6f, rag * 0.7f);
                foreach (var b in bites)
                    e = Math.Min(e, MathF.Sqrt((from - b.X) * (from - b.X) + (y - b.Y) * (y - b.Y)) - b.R + rag * 0.5f);
                float t;
                if (e < 0)
                {
                    // The pages under it: their edges, one below the other.
                    int line = far > wide ? (int)(far - wide) : y >= bottom ? y - bottom : (int)(-e * 0.8f);
                    t = 0.40f - line * 0.035f + (line % 2 == 0 ? 0.07f : -0.05f) + (N.V(x / 9f, y / 9f, 83) - 0.5f) * 0.22f - (e > -1.6f && !under ? 0.16f : 0);
                    if (far > wide + TomePlan.Edge - 1 || y == bottom + 2) t = 0.08f;
                }
                else
                {
                    t = 0.86f;
                    // Into the fold, and the right page swells up beside it.
                    t -= 0.62f * MathF.Exp(-far / 5.5f) + 0.20f * MathF.Exp(-far / 26);
                    if (from > 0) t += 0.05f * MathF.Exp(-MathF.Pow((far - 30) / 13, 2));
                    // Burnt at the edge, brown further in.
                    t -= 0.80f * MathF.Exp(-e / 1.7f) + 0.25f * MathF.Exp(-e / 9);
                    t -= (N.F(x / 52f, y / 52f, 84, 4) - 0.5f) * 0.30f + (N.V(x / 1.5f, y / 5f, 85) - 0.5f) * 0.05f;
                    float stain = N.F(x / 30f, y / 30f, 86, 3);
                    if (stain is > 0.66f and < 0.68f) t -= 0.055f;
                    else if (stain >= 0.68f) t -= 0.025f;
                }
                c.Set(ox + x, oy + y, Of(Vellum, t + Dot(x, y) * 0.05f));
            }
        // Something has spattered here once.
        var rng = new Random(9);
        foreach (var (sx, sy, many, reach) in new[] { (mid - wide * 0.60f, bottom - 6f, 14, 10f), (mid + wide - 16f, top + 13f, 13, 14f) })
            for (int i = 0; i < many; i++)
            {
                float a = (float)rng.NextDouble() * MathF.Tau, d = MathF.Pow((float)rng.NextDouble(), 1.4f) * reach, r = i == 0 ? 2.4f : 0.5f + 1.2f * (float)rng.NextDouble() * (1 - d / reach);
                float bx = sx + MathF.Cos(a) * d, by = sy + MathF.Sin(a) * d * 0.8f;
                for (int y = (int)(by - r - 1); y <= by + r + 1; y++)
                    for (int x = (int)(bx - r - 1); x <= bx + r + 1; x++)
                        if ((x - bx) * (x - bx) + (y - by) * (y - by) <= r * r + 0.2f && y > top + 3 && y < bottom - 3) c.Set(ox + x, oy + y, c.Get(ox + x, oy + y).Mix(Hex(0x5E120F), 0.72f));
            }
    }

    /// <summary>
    /// An iron corner: a cap over both edges with a thorn that points out, or (on the closed book's front) a whole plate.
    /// (x, y) is the corner itself, (sx, sy) the way into the book.
    /// </summary>
    static void Corner(Canvas c, int x, int y, int sx, int sy, int n, bool plate)
    {
        float High(float u, float v)
        {
            // The thorn at the corner.
            float along = -(u + v) * 0.707f, across = MathF.Abs(u - v) * 0.707f;
            float thorn = along is > -4 and < 7 ? 2.6f * (1 - along / 7) - across : -1;
            float inside;
            if (plate)
            {
                float a = MathF.Atan2(Math.Max(0.01f, v), Math.Max(0.01f, u)), r = n * (0.62f + 0.26f * MathF.Pow(MathF.Abs(MathF.Cos(a * 2)), 1.6f) + 0.26f * MathF.Exp(-MathF.Pow((a - MathF.PI / 4) / 0.16f, 2)));
                inside = u < -1 || v < -1 ? -1 : Math.Min(r - MathF.Sqrt(u * u + v * v), Math.Min(u + 1.5f, v + 1.5f));
            }
            else
            {
                // Two arms along the edges, each running out in a point.
                float Arm(float l, float w) => l < -1 || l > n || w < -1 ? -1 : Math.Min((l > n - 8 ? (n - l) / 8 * 4.4f : 4.4f) - MathF.Abs(w - 3.4f), l + 1.5f);
                inside = Math.Max(Arm(u, v), Arm(v, u));
            }
            float all = Math.Max(inside, thorn);
            return all < 0 ? float.NaN : Math.Min(2.2f, all) * 0.9f + (thorn > inside ? 0.6f : 0);
        }
        int m = 7;
        int x0 = Math.Min(x - sx * m, x + sx * n), x1 = Math.Max(x - sx * m, x + sx * n), y0 = Math.Min(y - sy * m, y + sy * n), y1 = Math.Max(y - sy * m, y + sy * n);
        Relief(c, x0, y0, x1 + 1, y1 + 1, (px, py) => High((px - x) * sx, (py - y) * sy), Steel, 0.46f, 0.30f, (px, py) => (N.F(px / 4f, py / 4f, 511, 3) - 0.5f) * 0.34f);
        void Nail(int u, int v)
        {
            int nx = x + sx * u, ny = y + sy * v;
            for (int q = -2; q <= 2; q++)
                for (int r = -2; r <= 2; r++)
                    if (q * q + r * r <= 5) c.Set(nx + q, ny + r, q * q + r * r >= 4 ? Of(Steel, 0.06f) : Of(Steel, 0.62f - (q + r) * 0.16f));
        }
        if (plate) { Nail(6, 6); Nail((int)(n * 0.62f), 5); Nail(5, (int)(n * 0.62f)); }
        else { Nail(4, 4); Nail(n - 11, 3); Nail(3, n - 11); }
    }

    /// <summary>A clasp hanging open at the right edge: a leather tongue with an iron hook.</summary>
    static void Clasp(Canvas c, int x, int y)
    {
        Relief(c, x, y - 6, x + 13, y + 7, (px, py) => { float e = Math.Min(Math.Min(py - y + 6, y + 6 - py), x + 12 - px); return e < 0 ? float.NaN : Math.Min(2, e) * 0.6f; }, Black, 0.56f, 0.26f, (px, py) => Leather(px, py, 521));
        Relief(c, x + 9, y - 5, x + 23, y + 6, (px, py) =>
        {
            float u = px - x - 9, v = MathF.Abs(py - y), half = u < 8 ? 5 : 5 - (u - 8) * 0.95f;
            float hole = MathF.Sqrt((u - 5) * (u - 5) + v * v) - 1.9f;
            float e = Math.Min(Math.Min(half - v, u + 0.5f), hole);
            return e < 0 ? float.NaN : Math.Min(1.8f, e);
        }, Steel, 0.5f, 0.32f, (px, py) => (N.V(px / 3f, py / 3f, 522) - 0.5f) * 0.2f);
    }

    /// <summary>The iron pin on the other board that the hook goes over.</summary>
    static void Pin(Canvas c, int x, int y)
    {
        Relief(c, x, y - 7, x + 9, y + 8, (px, py) => { float e = In(px, py, x, y - 7, x + 8, y + 7, 3); return float.IsNaN(e) ? e : Math.Min(1.6f, e); }, Steel, 0.44f, 0.3f, (px, py) => (N.V(px / 3f, py / 3f, 523) - 0.5f) * 0.2f);
        for (int q = -2; q <= 2; q++) for (int r = -2; r <= 2; r++) if (q * q + r * r <= 5) c.Set(x + 4 + q, y + r, q * q + r * r >= 4 ? Line : Of(Steel, 0.74f - (q + r) * 0.16f));
    }

    // ───────────────────────── What lies on the pages ─────────────────────────

    /// <summary>The frame of a beast's picture, <see cref="TomePlan.Around"/> wider on every side: iron, with brambles grown all round it.</summary>
    public static Canvas Frame(TomePlan p)
    {
        const int A = TomePlan.Around;
        var pic = new Rectangle(A, A, p.Pic.Width, p.Pic.Height);
        var c = new Canvas(pic.Width + 2 * A, pic.Height + 2 * A);
        Storybook.Border(c, 0.92f, pic, true, Season.Fall);
        for (int y = pic.Y - 4; y < pic.Bottom + 4; y++)
            for (int x = pic.X - 4; x < pic.Right + 4; x++)
            {
                int d = Math.Max(Math.Max(pic.X - x, x - pic.Right + 1), Math.Max(pic.Y - y, y - pic.Bottom + 1));
                if (d > 0)
                {
                    bool upper = y < pic.Y || x < pic.X && y < pic.Bottom;
                    c.Set(x, y, d is 1 or 4 ? Of(Steel, 0.03f) : Of(Steel, (upper ? 0.56f : 0.34f) + (d == 3 ? 0.10f : 0) + (N.V(x / 6f, y / 6f, 531) - 0.5f) * 0.24f));
                    continue;
                }
                // The shadow it throws on the picture.
                float dark = Math.Max(0.62f * MathF.Exp(-(y - pic.Y) / 5f), Math.Max(0.46f * MathF.Exp(-Math.Min(x - pic.X, pic.Right - 1 - x) / 5f), 0.36f * MathF.Exp(-(pic.Bottom - 1 - y) / 3f)));
                int a = (int)(MathF.Floor(dark * 6 + Dot(x, y) + 0.5f) / 6 * 255);
                c.Set(x, y, new Color(14, 6, 8, Math.Clamp(a, 0, 255)));
            }
        foreach (var (x, y) in new[] { (pic.Center.X, pic.Y - 3), (pic.Center.X, pic.Bottom + 2), (pic.X - 3, pic.Center.Y), (pic.Right + 2, pic.Center.Y) })
            for (int q = -2; q <= 2; q++) for (int r = -2; r <= 2; r++) if (q * q + r * r <= 5) c.Set(x + q, y + r, q * q + r * r >= 4 ? Line : Of(Steel, 0.8f - (q + r) * 0.18f));
        return c;
    }

    /// <summary>A bramble that climbs the outer margin of a page, with a rose or two.</summary>
    public static Canvas Vine(int high)
    {
        var c = new Canvas(16, high);
        var rng = new Random(23);
        Vector2 At(float y) => new(7.5f + 2.6f * MathF.Sin(y / 9.5f) * Math.Min(1, (high - y) / 14f + 0.2f), y);
        for (int i = 0; i < high / 6; i++)
        {
            float y = 5 + i * 6 + (float)rng.NextDouble() * 2;
            int side = i % 2 == 0 ? 1 : -1;
            var at = At(y);
            if (i % 3 == 1) Storybook.Leaf(c, at, Vector2.Normalize(new Vector2(side, -0.8f)), 5.5f, 1.9f, Hex(0x39421F), Hex(0x7A7C40));
            else for (int q = 1; q < 4; q++) c.Set((int)(at.X + side * q), (int)(at.Y - q * 0.6f), Hex(q == 3 ? 0x8E4A3Cu : 0x4C1C1Au));
        }
        for (float y = 1; y < high - 1; y += 0.4f)
        {
            var at = At(y);
            c.Set((int)at.X, (int)at.Y, Hex(0x5C2422));
            c.Set((int)at.X + 1, (int)at.Y, Hex(0x2E100F));
        }
        foreach (var (k, r) in new[] { (0.10f, 3.6f), (0.52f, 4.4f), (0.93f, 5f) }) Rose(c, At(high * k), r);
        return c;
    }

    public static void Rose(Canvas c, Vector2 at, float r)
    {
        foreach (float a in new[] { 0.4f, 2.4f, 4.3f }) Storybook.Leaf(c, at, new Vector2(MathF.Cos(a), MathF.Sin(a)), r * 1.25f, r * 0.42f, Hex(0x39421F), Hex(0x7A7C40));
        for (int y = (int)-r - 1; y <= r + 1; y++)
            for (int x = (int)-r - 1; x <= r + 1; x++)
            {
                float d = MathF.Sqrt(x * x + y * y) / r, a = MathF.Atan2(y, x);
                if (d > 1.02f + 0.08f * MathF.Sin(a * 5)) continue;
                // Petals wound round each other.
                float turn = (a / MathF.Tau + 1 + d * 1.7f) * 2 % 1;
                c.Set((int)at.X + x, (int)at.Y + y, d > 0.86f ? Of(Blood, 0.16f) : Of(Blood, 0.40f + (turn < 0.24f ? -0.2f : turn * 0.32f) - (x + y) / r * 0.12f));
            }
    }

    /// <summary>Wax with a skull pressed into it: this beast has been beaten.</summary>
    public static Canvas Seal()
    {
        const float r = 14;
        const int n = 17;
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        float Rim(float a) => 1 + 0.16f * (N.F(MathF.Cos(a) * 1.6f + 5, MathF.Sin(a) * 1.6f + 5, 19, 3) - 0.5f) * 2;
        float High(float x, float y)
        {
            float d = MathF.Sqrt(x * x + y * y) / r / Rim(MathF.Atan2(y, x));
            if (d > 1) return float.NaN;
            float rim = MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((d - 0.86f) / 0.16f, 2))) * 2.6f;
            float skull = 0, u = x / 7.4f, v = (y + 1) / 7.4f;
            bool bone = u * u + v * v < 1 && v < 0.55f || MathF.Abs(u) < 0.58f && v is > 0.2f and < 1.12f;
            float eye = (MathF.Abs(u) - 0.42f) * (MathF.Abs(u) - 0.42f) + (v - 0.12f) * (v - 0.12f);
            if (bone) skull = eye < 0.075f || MathF.Abs(u) < 0.13f && v is > 0.36f and < 0.58f || v > 0.78f && ((int)(x + 40) & 1) == 0 ? 0.2f : 1.7f;
            return Math.Max(d < 0.74f ? 0.5f + skull : 0.5f, rim);
        }
        Relief(c, 0, 0, c.W, c.H, (x, y) => High(x - n, y - n), Blood, 0.46f, 0.26f, (x, y) => (N.F(x / 9f, y / 9f, 4, 3) - 0.5f) * 0.16f);
        return c;
    }

    // ───────────────────────── Marks between the pages ─────────────────────────

    public const int MarkW = 30, MarkH = 17;

    static readonly string[][] Signs =
    {
        new[] { "##.######", ".........", ".........", "##.######", ".........", ".........", "##.######" },
        new[] { "..#...#..", ".##..##..", ".##..##.#", "##..##.##", "#..##.##.", "..##..##.", "..#..##..", ".....#..." },
        new[] { "#..###..#", "#..###..#", "##.###.##", "#########", "#########", ".#######.", "........." , ".#######." },
        new[] { ".......##", ".....####", "..######.", ".#####...", "####.....", "####...#.", ".######..", "...###..." },
    };

    /// <summary>A leather mark sticking out from between the pages, its sign on what's to be seen of it: 0 what's in the book, 1 beasts, 2 the lords of the ruins, 3 those that are called.</summary>
    public static Canvas Mark(int which)
    {
        var c = new Canvas(MarkW, MarkH);
        var ramp = which switch { 0 => Bone, 1 => Moss, 2 => Dusk, _ => Blood };
        Relief(c, 0, 0, MarkW, MarkH, (x, y) =>
        {
            float e = In(x, y, -9, 0, MarkW - 1, MarkH - 1, 5);
            return float.IsNaN(e) ? e : Math.Min(2, e) * 0.7f;
        }, ramp, which == 0 ? 0.58f : 0.46f, 0.24f, (x, y) => Hide(x, y, 541 + which) * 0.8f);
        var sign = Signs[which];
        int sx = MarkW - 13, sy = (MarkH - sign.Length) / 2;
        for (int y = 0; y < sign.Length; y++)
            for (int x = 0; x < sign[y].Length; x++)
                if (sign[y][x] == '#')
                {
                    c.Set(sx + x, sy + y + 1, Of(ramp, 0.12f));
                    c.Set(sx + x, sy + y, which == 0 ? Of(Bone, 0.02f) : Of(Bone, 0.86f));
                }
        return c;
    }

    static readonly string[][] Drawn =
    {
        // A heart.
        new[] { "..rr...rr..", ".rRRr.rrrr.", "rRRrrrrrrrd", "rRrrrrrrrrd", "rrrrrrrrrdd", ".rrrrrrrdd.", "..rrrrrdd..", "...rrrdd...", "....rdd....", ".....d....." },
        // What claws leave.
        new[] { "...r...r..r", "..rr..rr.rr", "..rr..rr.rr", ".rr..rr.rr.", ".rr..rr.rr.", ".rr..rd.rd.", "rr..rr.rd..", "rd..rd.rd..", "r...r..r...", "..........." },
        // A paw.
        new[] { "...##.##...", "..###.###..", "..###.###..", "##.##.##.##", "###.....###", "##.#####.##", "..#######..", ".#########.", ".#########.", "..###.###.." },
        // A skull.
        new[] { "..wwwwwww..", ".wwwwwwwwb.", "wwwwwwwwwbb", "ww##www##bb", "w###www###b", "ww##w#w##bb", ".wwwwwwwbb.", "..wwwwwbb..", "..w#w#b#b..", "..w#w#b#b.." },
    };

    /// <summary>A little drawing beside a number: 0 how much it can take, 1 how hard it hits, 2 how quick it is, 3 how many have been beaten.</summary>
    public static Canvas Drawing(int which)
    {
        var rows = Drawn[which];
        var c = new Canvas(rows[0].Length + 2, rows.Length + 2);
        c.Ascii(rows, new Dictionary<char, Color>
        {
            ['r'] = Of(Blood, 0.52f), ['R'] = Of(Blood, 0.86f), ['d'] = Of(Blood, 0.30f), ['#'] = Hex(0x2A1610), ['w'] = Of(Bone, 0.86f), ['b'] = Of(Bone, 0.52f),
        }, 1, 1);
        if (which != 2) c.Outline(Hex(0x2A1610));
        return c;
    }

    /// <summary>One link of the chain it once hung by: lying flat, or seen on its edge.</summary>
    public static Canvas Link(bool edge)
    {
        var c = new Canvas(edge ? 5 : 8, 11);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float u = MathF.Abs(x - (c.W - 1) / 2f), v = Math.Max(0, MathF.Abs(y - 5) - (edge ? 3.6f : 2.2f)), d = MathF.Sqrt(u * u + v * v), r = edge ? 1.2f : 3.1f;
                if (edge ? d > r : MathF.Abs(d - r + 0.6f) > 0.95f) continue;
                c.Set(x, y, Of(Steel, 0.66f - (x - c.W / 2f) * 0.07f - y * 0.02f));
            }
        c.Outline(Line);
        return c;
    }

    // ───────────────────────── Shut ─────────────────────────

    /// <summary>The front of the book when it's shut, its spine at the left: a horned skull under a moon in old silver.</summary>
    public static Canvas Front(TomePlan p)
    {
        int W = p.Mid, H = p.H;
        var c = new Canvas(W, H);
        float cx = W / 2f + 4, cy = H * 0.44f;
        Relief(c, 0, 0, W, H, (x, y) =>
        {
            float e = In(x, y, -8, 0, W - 1, H - 1, 5);
            if (float.IsNaN(e)) return e;
            float high = Math.Min(3, e) * 0.7f, rim = Math.Min(Math.Min(W - 1 - x, x - 17), Math.Min(y, H - 1 - y));
            // Ribs across the spine, its hinge, and a frame pressed into the leather.
            if (x < 13) high += 1.6f * MathF.Exp(-MathF.Pow((y % (H / 5f) - H / 10f) / 3.4f, 2)) + 1.2f * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((x - 5) / 9f, 2)));
            else if (x < 18) high -= 1.1f;
            if (rim is > 12 and < 15) high -= 0.9f;
            return high;
        }, Black, 0.42f, 0.26f, (x, y) => Leather(x, y, 551));
        // Antlers, each a bough with tines.
        void Bough(float x0, float y0, float x1, float y1, float x2, float y2, float thick)
        {
            for (float t = 0; t <= 1; t += 0.01f)
            {
                float x = (1 - t) * (1 - t) * x0 + 2 * t * (1 - t) * x1 + t * t * x2, y = (1 - t) * (1 - t) * y0 + 2 * t * (1 - t) * y1 + t * t * y2, r = thick * (1 - t * 0.72f);
                for (int q = (int)(-r - 1); q <= r + 1; q++)
                    for (int w = (int)(-r - 1); w <= r + 1; w++)
                        if (q * q + w * w <= r * r + 0.4f) c.Set((int)(x + q), (int)(y + w), Of(Steel, 0.70f - (q + w) / (r + 0.8f) * 0.18f - t * 0.06f));
            }
        }
        float k = Math.Min(W / 200f, H / 210f);
        foreach (int s in new[] { -1, 1 })
        {
            Bough(cx + s * 8 * k, cy - 8 * k, cx + s * 48 * k, cy - 12 * k, cx + s * 42 * k, cy - 52 * k, 3.4f * k);
            Bough(cx + s * 30 * k, cy - 19 * k, cx + s * 26 * k, cy - 34 * k, cx + s * 19 * k, cy - 42 * k, 2.2f * k);
            Bough(cx + s * 38 * k, cy - 27 * k, cx + s * 52 * k, cy - 30 * k, cx + s * 57 * k, cy - 43 * k, 2.2f * k);
        }
        // The skull, long like a stag's.
        for (int y = (int)(-22 * k); y <= 38 * k; y++)
            for (int x = (int)(-17 * k); x <= 17 * k; x++)
            {
                float u = x / k, v = y / k, half = v < 0 ? 15 * MathF.Sqrt(Math.Max(0, 1 - v * v / 420)) : v < 10 ? 15 - v * 0.55f : Math.Max(5.2f, 9.5f - (v - 10) * 0.26f);
                if (MathF.Abs(u) > half || v > 36 - MathF.Abs(u) * 0.5f) continue;
                float ex = MathF.Abs(u) - 8, ey = v - 3 - ex * 0.3f, eye = ex * ex / 14 + ey * ey / 9;
                float t = 0.70f - u / 15 * 0.18f - v / 40 * 0.16f + (N.F(u / 7, v / 7, 561, 3) - 0.5f) * 0.24f;
                if (eye < 1) t = 0.03f;
                else if (eye < 1.6f) t -= 0.16f;
                if (v > 26 && MathF.Abs(MathF.Abs(u) - 2.4f) < 1.1f && v < 32) t = 0.06f;
                if (MathF.Abs(u) < 0.6f && v is > 6 and < 25) t -= 0.12f;
                if (MathF.Abs(u) > half - 1.2f) t -= 0.24f;
                c.Set((int)(cx + x), (int)(cy + y), Of(Steel, t + Dot(x + 99, y + 99) * 0.07f));
            }
        // A thin moon between the antlers.
        for (int y = -13; y <= 13; y++)
            for (int x = -13; x <= 13; x++)
                if (x * x + y * y < 121 * k * k && (x - 4 * k) * (x - 4 * k) + (y + 3 * k) * (y + 3 * k) > 84 * k * k) c.Set((int)(cx + x), (int)(cy - 45 * k + y), Of(Bone, 0.78f - (x + y) * 0.012f));
        void Title(string text, float line, int most)
        {
            text = Lettering.Gothic(text);
            int px = Lettering.Fit(text, W - 52, most);
            var (pic, at) = Lettering.Paint(text, px, Silver);
            var (x0, _, x1, _) = Storybook.Bounds(pic);
            c.Blit(pic, (int)(cx - (x0 + x1) / 2f), (int)(H * line) - at);
        }
        Title("Beasts", 0.77f, 26);
        Title("of the long night", 0.875f, 15);
        foreach (int y in new[] { 0, 1 }) Corner(c, W - 1, y == 0 ? 0 : H - 1, -1, y == 0 ? 1 : -1, 34, true);
        return c;
    }

    /// <summary>Old silver, for the title.</summary>
    static readonly Ink Silver = new("silver", 0xF2EAD0, 0x9C968C, 0x0E090A, 1, 0xFFFFF2, 0x5E5A58);

    /// <summary>The inside of the front board: dark red paper in a rim of leather. Its left edge is the board's outer edge.</summary>
    public static Canvas Inside(TomePlan p)
    {
        int W = p.Mid, H = p.H;
        var c = new Canvas(W, H);
        Relief(c, 0, 0, W, H, (x, y) =>
        {
            float e = In(x, y, 0, 0, W + 8, H - 1, 5);
            return float.IsNaN(e) ? e : Math.Min(3, e) * 0.7f;
        }, Black, 0.40f, 0.20f, (x, y) => Leather(x, y, 501));
        for (int y = 8; y < H - 8; y++)
            for (int x = 8; x < W; x++)
            {
                // Marbled: combed waves of colour.
                float w = N.F(x / 30f + 0.5f * MathF.Sin(y / 13f), y / 9f, 571, 3) * 5;
                float t = 0.24f + 0.13f * MathF.Abs(w - MathF.Floor(w) - 0.5f) * 2 - 0.22f * MathF.Exp(-Math.Min(Math.Min(x - 8, W - 1 - x), Math.Min(y - 8, H - 9 - y)) / 6f);
                c.Set(x, y, Of(Blood, t + Dot(x, y) * 0.06f));
            }
        foreach (int y in new[] { 0, 1 }) Corner(c, 0, y == 0 ? 0 : H - 1, 1, y == 0 ? 1 : -1, 27, false);
        return c;
    }

    // ───────────────────────── Pictures in ink ─────────────────────────

    static readonly Color[] Ink = Steps(0x1C0F0B, 0x3E2616, 0x745232, 0xAC885A, 0xD6BA8A);

    /// <summary>
    /// The same picture as an engraving: dark ink on the old page, its shadows hatched. What's darkest and brightest in it
    /// is found first, so that a scene in the dead of night can still be read.
    /// </summary>
    public static List<Color[]> Engrave(Picture pic)
    {
        var count = new int[256];
        int all = 0;
        foreach (var s in pic.Sheets)
            for (int i = 0; i < s.Px!.Length; i += 5)
                if (s.Px[i].A > 200) { count[(int)(Bright(s.Px[i]) * 255)]++; all++; }
        int Share(float part) { int n = 0, i = 0; while (i < 255 && (n += count[i]) < all * part) i++; return i; }
        float lo = Share(0.04f) / 255f, hi = Math.Max(lo + 0.12f, Share(0.965f) / 255f);
        return pic.Sheets.Select(s =>
        {
            var px = new Color[s.Px!.Length];
            for (int y = 0; y < pic.H; y++)
                for (int x = 0; x < pic.W; x++)
                {
                    var c = s.Px[y * pic.W + x];
                    if (c.A == 0) continue;
                    float t = MathF.Pow(Math.Clamp((Bright(c) * 255 / c.A - lo) / (hi - lo), 0, 1), 0.8f);
                    // The lines of the hatching run one way in the light and cross in the dark.
                    float hatch = ((x + y) & 3) / 4f + 0.125f;
                    if (t < 0.34f) hatch = (hatch + ((x - y + 400) & 3) / 4f + 0.125f) / 2;
                    t = MathF.Floor(t * 4 + hatch) / 4;
                    var k = Of(Ink, t);
                    float a = c.A / 255f;
                    px[y * pic.W + x] = c.A == 255 ? k : new Color(k.R / 255f * a, k.G / 255f * a, k.B / 255f * a, a);
                }
            return px;
        }).ToList();
    }

    static float Bright(Color c) => (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f;

    /// <summary>One colour as ink, for what moves in an engraving.</summary>
    public static Color Inked(Color c) => c.A == 0 ? c : Of(Ink, MathF.Pow(Bright(c) * 255 / c.A, 0.8f)) * (c.A / 255f);

    // ───────────────────────── A look at it ─────────────────────────

    /// <summary>"--tome OUT.png" paints the book open (with a page's frame, vine, marks and seal) and shut to a file.</summary>
    public static int Proof(string[] args)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        TomePlan big = new(468, 262), small = new(412, 204);
        var o = new Canvas(1010, 860);
        o.Rect(0, 0, o.W, o.H, Hex(0x3C4A34));
        void Spread(TomePlan p, int x, int y, MonsterKind kind)
        {
            const int M = TomePlan.Margin, A = TomePlan.Around;
            o.Blit(Open(p), x, y);
            var pic = Lairs.Of(kind, p.Pic.Width, p.Pic.Height);
            var ink = Engrave(pic);
            for (int q = 0; q < p.Pic.Height; q++)
                for (int r = 0; r < p.Pic.Width; r++)
                    foreach (var s in ink) if (s[q * pic.W + r + Easel.Margin] is { A: 255 } c) o.Set(x + M + p.Pic.X + r, y + M + p.Pic.Y + q, c);
            var f = Frame(p);
            for (int q = 0; q < f.H; q++) for (int r = 0; r < f.W; r++) if (f.Get(r, q) is { A: > 0 } c) { int px = x + M + p.Pic.X - A + r, py = y + M + p.Pic.Y - A + q; o.Set(px, py, o.Get(px, py).Mix(new Color(c.R, c.G, c.B), c.A / 255f)); }
            o.Blit(Vine(p.InR.Height + 4), x + M + p.InR.Right - 1, y + M + p.InR.Y - 2);
            for (int i = 0; i < 4; i++) o.Blit(Mark(i), x + M + p.W - TomePlan.Board - 9, y + M + 40 + i * 21);
            o.Blit(Seal(), x + M + p.Pic.Right - 26, y + M + p.Pic.Bottom - 26);
            string name = Lettering.Gothic(kind == MonsterKind.King ? "The Hollow King" : "Frost Widow");
            int px2 = Lettering.Fit(name, p.InL.Width - 10, 22);
            var (pen, line) = Lettering.Paint(name, px2, Lettering.Brown);
            o.Blit(pen, x + M + p.InL.Center.X - Lettering.Measure(name, px2) / 2 - 4, y + M + p.InL.Y + 17 - line);
        }
        Spread(big, 0, 0, MonsterKind.King);
        Spread(small, 0, 300, MonsterKind.FrostWidow);
        o.Blit(Front(big), 510, 16);
        o.Blit(Inside(big), 760, 16);
        o.Blit(Front(small), 460, 320);
        o.Blit(Seal(), 700, 330);
        for (int i = 0; i < 4; i++) o.Blit(Mark(i), 700, 380 + i * 22);
        Console.WriteLine($"painted in {watch.ElapsedMilliseconds} ms");
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "tome.png", o.W, o.H, o.Px);
        return 0;
    }
}
