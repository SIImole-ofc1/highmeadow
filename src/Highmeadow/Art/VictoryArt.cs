using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What a boss's fall is made of: the stroke of the brush that strikes it out, the rays that break out of it, the great
/// silk ribbon with its name, the seal with a skull (and a crown, for the greatest), the golden laurels round VICTORY.
/// All painted on canvases, on any thread. What's meant to be coloured when it's drawn is painted in white.
/// </summary>
public static class VictoryArt
{
    static readonly Color[] Silk = Steps(0x2E0A0E, 0x64181A, 0x9C2C26, 0xC04A36, 0xE28064, 0xF6B898),
        Gilt = Steps(0x4A260C, 0x8A5416, 0xC98E2A, 0xF2CA5A, 0xFFF3B4),
        Wax = Steps(0x3A060C, 0x7A1016, 0xB4221E, 0xDC4A34, 0xFF9C78);
    static readonly Color Line = Hex(0x2A0A0C);

    static Color[] Steps(params uint[] stops)
    {
        var r = new Ramp(stops);
        return Enumerable.Range(0, 33).Select(i => { var c = r[i / 32f]; return new Color(c.X, c.Y, c.Z); }).ToArray();
    }

    static Color Of(Color[] ramp, float t) => ramp[(int)(Math.Clamp(t, 0, 1) * 32)];

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Dot(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
    static Color White(float bright, float alpha) { byte v = (byte)(Math.Clamp(bright, 0, 1) * 255); return new Color(v, v, v, (byte)(Math.Clamp(alpha, 0, 1) * 255)); }

    // ───────────────────────── Ink and light ─────────────────────────

    /// <summary>One stroke of a broad wet brush, from left to right: it lands heavy, runs dry and frays towards its end.</summary>
    public static Canvas Stroke(int w, int h, int seed = 1)
    {
        var c = new Canvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)w, body = MathF.Pow(MathF.Min(1, t / 0.34f), 0.85f) * MathF.Pow(1 - t, 0.50f) * 1.15f;
            float half = h * 0.40f * body * (0.88f + 0.24f * N.F(x / 17f, 3, seed, 3)), mid = h * (0.60f - 0.16f * MathF.Sin(t * 3.1f));
            if (half < 0.4f) continue;
            for (int y = (int)(mid - half) - 1; y <= mid + half + 1; y++)
            {
                float u = (y + 0.5f - mid) / half;
                if (MathF.Abs(u) > 1) continue;
                // The hairs of the brush: some run out of ink before others.
                float hair = N.H((int)MathF.Round(u * h * 0.42f), 7, seed) * 0.7f + N.V(x / 26f, u * h * 0.5f, seed + 9) * 0.5f;
                if (hair < (t - 0.46f) * 1.5f || t < 0.10f && hair < 0.4f - t * 4) continue;
                float wet = 0.80f - 0.22f * u + (N.V(x / 9f, y / 2f, seed + 4) - 0.5f) * 0.24f;
                c.Set(x, y, White(wet, 1));
            }
        }
        // Drops that flew off it.
        for (int i = 0; i < 16; i++)
        {
            float t = 0.12f + 0.86f * N.H(i, 1, seed + 20), r = 0.6f + 2.2f * N.H(i, 2, seed + 20) * h / 40f;
            c.Ellipse(w * t, h * (0.5f + (N.H(i, 3, seed + 20) < 0.5f ? -1 : 1) * (0.32f + 0.17f * N.H(i, 4, seed + 20))), r * 1.5f, r, White(0.8f, 1));
        }
        return c;
    }

    /// <summary>A ray of light from its point at the left, opening out, solid at first and then scattering into dots.</summary>
    public static Canvas Ray()
    {
        const int w = 220, h = 43, mid = h / 2;
        var c = new Canvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float t = x / (float)w, half = 0.9f + t * 20;
            for (int y = 0; y < h; y++)
            {
                float q = MathF.Abs(y - mid) / half;
                if (q > 1) continue;
                float a = 1.45f * MathF.Pow(1 - t, 0.9f) - 0.35f * q * t;
                if (a > Dot(x, y)) c.Set(x, y, White(q < 0.62f ? 1 : 0.86f, a > 0.9f ? 1 : 0.88f));
            }
        }
        return c;
    }

    /// <summary>A long wedge, broad at the left and running out to a point: one of the lines drawn round a great blow.</summary>
    public static Canvas Spike()
    {
        const int w = 150, h = 17;
        var c = new Canvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float half = (1 - x / (float)w) * h * 0.5f * (0.86f + 0.28f * N.F(x / 11f, 3, 91, 2));
            for (int y = 0; y < h; y++)
                if (MathF.Abs(y + 0.5f - h * 0.5f) <= half) c.Set(x, y, White(1, 1));
        }
        return c;
    }

    /// <summary>Stripes of light going out from the middle, as behind a saint: to be added, and slowly turned.</summary>
    public static Canvas Sunburst(int size, int stripes = 22)
    {
        var c = new Canvas(size, size);
        float m = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - m, dy = y + 0.5f - m, d = MathF.Sqrt(dx * dx + dy * dy) / m;
                if (d >= 1) continue;
                float turn = (MathF.Atan2(dy, dx) / MathF.Tau + 1) * stripes, part = turn - MathF.Floor(turn);
                // Every other one is narrower and shorter.
                bool wide = ((int)turn & 1) == 0;
                if (MathF.Abs(part - 0.5f) > (wide ? 0.27f : 0.15f)) continue;
                float a = MathF.Pow(Math.Max(0, 1 - d / (wide ? 1 : 0.74f)), 1.1f);
                a = MathF.Floor(a * 6 + Dot(x, y)) / 6;
                if (a > 0) c.Set(x, y, White(1, a));
            }
        return c;
    }

    // ───────────────────────── Silk ─────────────────────────

    /// <summary>Green silk, for what has to do with growing.</summary>
    internal static readonly Color[] Meadow = Steps(0x0C2414, 0x184A24, 0x2C7034, 0x4A9444, 0x86C266, 0xD2EEA2);

    /// <summary>How wide a ribbon is without its folded ends.</summary>
    public static int RibbonMiddle(string text, int px) => RibbonSize(text, px).W;

    /// <summary>How wide a ribbon is before its ends, how high, how far the ends reach out.</summary>
    static (int W, int H, int End) RibbonSize(string text, int px) => (Lettering.Measure(text, px) + px * 2, (int)MathF.Round(px * 1.62f), (int)MathF.Round(px * 1.35f));

    /// <summary>
    /// A broad ribbon of silk (red, if nothing else is said) with gold threads, swelling in the middle like an arch, its ends folded back and
    /// notched, and gold letters on it. Its middle is the picture's middle.
    /// </summary>
    internal static Canvas Ribbon(string text, int px, int arch, Ink? letters = null, Color[]? silk = null)
    {
        silk ??= Silk;
        var (w, h, end) = RibbonSize(text, px);
        int tw = Lettering.Measure(text, px), all = w + 2 * end, drop = Math.Max(3, h / 4), edge = Math.Max(2, h / 7), fold = Math.Max(5, end * 2 / 5);
        var c = new Canvas(all, h + drop + 1);
        void Cloth(int x, int y, float tone) =>
            c.Set(x, y, Of(silk, tone + (N.V(x / 9f, y / 1.3f, 1441) - 0.5f) * 0.07f + Dot(x, y) * 0.05f));
        float Wave(float x) => MathF.Sin(x / (px * 0.72f) + 1.2f * MathF.Sin(x / (px * 2f))) * 0.05f;
        foreach (int side in new[] { -1, 1 })
        {
            for (int k = 0; k < end + fold; k++)
                for (int y = 0; y < h; y++)
                {
                    float notch = h * 0.34f * (1 - MathF.Abs(y - (h - 1) / 2f) / ((h - 1) / 2f));
                    if (k < notch) continue;
                    int x = side < 0 ? k : all - 1 - k;
                    if (k < notch + 1 || y == 0 || y == h - 1) c.Set(x, y + drop, Line);
                    else if (y == edge || y == h - 1 - edge) c.Set(x, y + drop, Of(Gilt, 0.40f - 0.2f * k / end + (x % 3 == 0 ? -0.14f : 0)));
                    else Cloth(x, y + drop, 0.42f - 0.32f * MathF.Pow(k / (float)(end + fold), 2) + Wave(x * 1.6f));
                }
            for (int k = 0; k < fold; k++)
                for (int y = 0; y < drop + 1 - k * (drop + 1) / fold; y++)
                {
                    int x = side < 0 ? end + k : all - 1 - end - k;
                    c.Set(x, h - 1 + y, y == 0 || k == 0 ? Line : Of(silk, 0.09f));
                }
        }
        for (int y = 0; y < h; y++)
            for (int x = end; x < all - end; x++)
            {
                int e = Math.Min(x - end, all - end - 1 - x);
                if (e == 0 || y == 0 || y == h - 1) { c.Set(x, y, Line); continue; }
                float v = y / (h - 1f), sheen = 0.14f * MathF.Exp(-MathF.Pow((v - 0.24f) / 0.18f, 2)) - 0.12f * v;
                float tone = 0.50f + sheen + Wave(x) - 0.24f * MathF.Exp(-e / (px * 0.4f));
                if (y == 1) tone += 0.12f;
                if (y == edge || y == h - 1 - edge) c.Set(x, y, Of(Gilt, 0.64f + sheen + Wave(x) * 2 - 0.3f * MathF.Exp(-e / (px * 0.4f)) + (x % 3 == 0 ? -0.20f : 0)));
                else Cloth(x, y, tone);
            }
        var ink = letters ?? Lettering.Gold;
        var (pic, line) = Lettering.Paint(text, px, ink);
        int ox = all / 2 - tw / 2 - 4 - ink.Round, oy = (int)MathF.Round(h * 0.70f) - line;
        // (A soft dark under the letters, as if they were stitched on.)
        for (int y = 0; y < pic.H; y++) for (int x = 0; x < pic.W; x++) if (pic.Has(x, y)) c.Tint(ox + x + 1, oy + y + 2, Of(silk, 0.16f));
        c.Blit(pic, ox, oy);
        return Arched(c, arch);
    }

    /// <summary>The same picture with its ends hanging lower than its middle.</summary>
    static Canvas Arched(Canvas c, int by)
    {
        if (by <= 0) return c;
        var o = new Canvas(c.W, c.H + by);
        for (int x = 0; x < c.W; x++)
        {
            float u = (x + 0.5f) / c.W * 2 - 1;
            int down = (int)MathF.Round(by * u * u);
            for (int y = 0; y < c.H; y++) if (c.Has(x, y)) o.Set(x, y + down, c.Get(x, y));
        }
        return o;
    }

    // ───────────────────────── Wax ─────────────────────────

    /// <summary>A great seal with a skull pressed into it, and for the greatest a crown on the skull.</summary>
    public static Canvas Seal(float K, bool crown)
    {
        float r = 46 * K;
        int n = (int)(r * 1.24f) + 1;
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        float Rim(float a) => 1 + 0.12f * (N.F(MathF.Cos(a) * 1.7f + 5, MathF.Sin(a) * 1.7f + 5, 29, 3) - 0.5f) * 2 + 0.05f * MathF.Max(0, MathF.Sin(a * 3 + 2.1f));
        float size = r * (crown ? 0.40f : 0.45f), low = crown ? 0.20f : 0.02f;
        float Skull(float x, float y)
        {
            float u = x / size, v = y / size - low;
            if (crown)
            {
                // Five points with a ball on each, and a band under them.
                float cv = v + 1.00f, wide = 0.92f - cv * 0.30f;
                if (MathF.Abs(u) < wide && cv is > -0.24f and < 0.04f) return cv is > -0.17f and < -0.03f ? 1.6f : 2.6f;
                float point = (u / wide + 1) * 1.5f, part = point - MathF.Floor(point);
                if (MathF.Abs(u) < wide && cv <= -0.24f && cv > -0.24f - 0.52f * (1 - MathF.Abs(part - 0.5f) * 2)) return 2.2f;
                for (int i = 0; i < 3; i++)
                {
                    float bx = ((i + 0.5f) / 1.5f - 1) * 1.12f, by = -0.86f;
                    if ((u - bx) * (u - bx) + (cv - by) * (cv - by) < 0.020f) return 2.9f;
                }
            }
            bool bone = u * u + v * v < 1 && v < 0.55f || MathF.Abs(u) < 0.60f && v is > 0.2f and < 1.10f;
            if (!bone) return 0;
            float ex = MathF.Abs(u) - 0.42f, ey = v - 0.12f - ex * 0.25f;
            if (ex * ex + ey * ey < 0.072f) return -0.9f;                                             // eyes
            if (MathF.Abs(u) < 0.13f * (v - 0.32f) / 0.24f && v is > 0.34f and < 0.58f) return -0.6f;  // nose
            if (v > 0.76f && MathF.Abs(MathF.IEEERemainder(u, 0.24f)) < 0.036f) return 0.1f;           // between the teeth
            // Swelling towards its middle, so it catches the light like a dome.
            return 1.5f + 1.5f * MathF.Sqrt(Math.Max(0, 1 - u * u * 0.9f - v * v * 0.7f));
        }
        float High(float x, float y)
        {
            float d = MathF.Sqrt(x * x + y * y) / r / Rim(MathF.Atan2(y, x));
            if (d > 1) return 0;
            float rim = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((d - 0.88f) / 0.13f, 2))) * 7 * K;
            if (d >= 0.80f) return Math.Max(rim, d < 0.88f ? 1.6f * K : 0.01f);
            // A ring of small beads round the picture.
            float ring = MathF.Abs(d - 0.74f) < 0.028f && MathF.Sin(MathF.Atan2(y, x) * 36) > -0.2f ? 1.4f * K : 0;
            return Math.Max(0.02f, 1.6f * K + ring + Skull(x, y) * 1.5f * K);
        }
        for (int y = -n; y <= n; y++)
            for (int x = -n; x <= n; x++)
            {
                float h = High(x, y);
                if (h <= 0) continue;
                float gx = High(x + 1, y) - High(x - 1, y), gy = High(x, y + 1) - High(x, y - 1);
                float t = 0.42f + (gx + gy) * 0.20f / MathF.Max(0.7f, K) + (h - 1.6f * K) / K * 0.03f + (N.F(x / 12f, y / 12f, 14, 3) - 0.5f) * 0.18f;
                c.Set(n + x, n + y, Of(Wax, t + (Dot(x + 200, y + 200) - 0.5f) * 0.06f));
            }
        c.Outline(Hex(0x2A0408));
        return c;
    }

    // ───────────────────────── Laurels ─────────────────────────

    /// <summary>A golden branch of laurel curving round what stands to the right of it, h high; the other side is its mirror image.</summary>
    public static Canvas Laurel(int h)
    {
        int w = (int)(h * 0.52f);
        var c = new Canvas(w, h);
        Vector2 Stem(float t)
        {
            // From the bottom, out to the left, and in again at the top.
            float a = MathHelper.Lerp(0.56f, 1.36f, t) * MathF.PI;
            return new Vector2(w * 1.04f + MathF.Cos(a) * w * 0.72f, h * 0.51f + MathF.Sin(a) * h * 0.44f);
        }
        Vector2 Way(float t) => Vector2.Normalize(Stem(t + 0.02f) - Stem(t - 0.02f));
        void Leaf(Vector2 from, Vector2 d, float len, float wide, float lit)
        {
            var side = new Vector2(-d.Y, d.X);
            int reach = (int)len + 2;
            for (int y = (int)from.Y - reach; y <= from.Y + reach; y++)
                for (int x = (int)from.X - reach; x <= from.X + reach; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - from;
                    float a = Vector2.Dot(p, d) / len, q = Vector2.Dot(p, side);
                    if (a is < 0 or > 1) continue;
                    float half = wide * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(a, 0.8f)), 0.8f);
                    if (MathF.Abs(q) > half) continue;
                    bool rim = MathF.Abs(q) > half - 1f || a > 0.95f;
                    float tone = MathF.Abs(q) < 0.5f && a < 0.86f ? 0.34f : q * MathF.Sign(side.X + side.Y + 0.001f) < 0 ? 0.80f : 0.52f;
                    c.Set(x, y, rim ? Hex(0x4A260C) : Of(Gilt, tone * lit + 0.06f * a + (Dot(x, y) - 0.5f) * 0.08f));
                }
        }
        const int pairs = 9;
        for (int i = 0; i < pairs; i++)
        {
            float t = 0.10f + 0.80f * i / (pairs - 1);
            var at = Stem(t);
            var d = Way(t);
            float len = h * (0.185f - 0.055f * MathF.Abs(t - 0.4f)), wide = h * 0.034f;
            foreach (int s in new[] { 1, -1 })
            {
                float turn = s * (0.72f + 0.12f * N.H(i, s + 2, 77));
                Leaf(at + d * h * 0.012f * s, new Vector2(d.X * MathF.Cos(turn) - d.Y * MathF.Sin(turn), d.X * MathF.Sin(turn) + d.Y * MathF.Cos(turn)), len, wide, s > 0 ? 0.86f : 1.04f);
            }
        }
        Leaf(Stem(0.92f), Way(0.95f), h * 0.17f, h * 0.034f, 1.05f);
        for (float t = 0; t < 0.93f; t += 0.5f / h)
        {
            var p = Stem(t);
            c.Set((int)p.X, (int)p.Y, Of(Gilt, 0.72f));
            c.Set((int)p.X + 1, (int)p.Y, Of(Gilt, 0.30f));
        }
        c.Outline(Hex(0x2A1408));
        // Berries here and there.
        for (int i = 0; i < 6; i++)
        {
            var p = Stem(0.18f + 0.13f * i) + new Vector2(i % 2 == 0 ? 3 : -3, 1) * (h / 130f);
            float r = h * 0.014f;
            c.Ball(p.X, p.Y, r, r, Of(Gilt, 0.98f), Of(Gilt, 0.66f), Of(Gilt, 0.30f));
        }
        return c;
    }

    // ───────────────────────── Paper ─────────────────────────

    /// <summary>The way a paper figure is cut in two: down to the right, through a little above its middle.</summary>
    public static readonly Vector2 CutWay = Vector2.Normalize(new Vector2(1, 0.50f));

    /// <summary>One half of a picture on paper that has been cut through, with the bare paper showing at the edge.</summary>
    public static Canvas Half(Canvas whole, bool upper, float rim)
    {
        var o = new Canvas(whole.W, whole.H);
        var mid = new Vector2(whole.W * 0.5f, whole.H * 0.46f);
        var side = new Vector2(-CutWay.Y, CutWay.X);
        for (int y = 0; y < whole.H; y++)
            for (int x = 0; x < whole.W; x++)
            {
                var c = whole.Get(x, y);
                if (c.A == 0) continue;
                var p = new Vector2(x, y) - mid;
                float along = Vector2.Dot(p, CutWay), d = Vector2.Dot(p, side) + (N.F(along / 13f, 5, 61, 3) - 0.5f) * rim * 2.4f;
                if (upper ? d >= 0 : d < 0) continue;
                float far = MathF.Abs(d) + (N.V(along / 3f, upper ? 2 : 9, 62) - 0.5f) * rim * 0.7f;
                o.Set(x, y, far < rim ? (far < rim * 0.35f ? Hex(0xD8C4A0) : Hex(0xFFF6E2)) : c);
            }
        return o;
    }

    /// <summary>Highmeadow --victoryart OUT.png: the pieces side by side, to look at while working on them.</summary>
    public static int Proof(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "victory.png";
        var pics = new List<Canvas>
        {
            Ribbon("Gourdolph is beaten!", 22, 9), Ribbon("by a hair's breadth", 26, 10), Ribbon("one for the songs", 16, 6),
            Seal(1, false), Seal(1, true), Seal(0.65f, true), Laurel(150), Laurel(96), Stroke(230, 44), Stroke(230, 44, 2), Ray(), Sunburst(200),
        };
        int width = 900, x = 6, y = 6, row = 0;
        var o = new Canvas(width, 900);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(0x4A5A48);
        foreach (var p in pics)
        {
            if (x + p.W > width) { x = 6; y += row + 8; row = 0; }
            for (int yy = 0; yy < p.H; yy++) for (int xx = 0; xx < p.W; xx++) { var c = p.Get(xx, yy); if (c.A > 0 && o.In(x + xx, y + yy)) o.Set(x + xx, y + yy, Color.Lerp(o.Get(x + xx, y + yy), new Color(c.R, c.G, c.B), c.A / 255f)); }
            x += p.W + 8;
            row = Math.Max(row, p.H);
        }
        Scenery.Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }
}
