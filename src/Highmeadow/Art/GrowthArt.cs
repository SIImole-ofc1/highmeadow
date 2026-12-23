using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What growing looks like: the slice of a tree trunk with a year ring for every level and the number burnt into it, the
/// leaves, flowers and berries that sprout round it, the paper lanterns of the big levels; and the tree on the level-up
/// page, with the discs of wood its perks are carved on. All of it is painted on canvases, on any thread.
/// </summary>
public static class GrowthArt
{
    static readonly Color[]
        Sap = Steps(0x4E2E16, 0x8E6032, 0xC0904C, 0xDDB36E, 0xF0D49C, 0xFBECC8),
        Heart = Steps(0x32170C, 0x663418, 0x97572C, 0xBE7E46, 0xDBA568, 0xF0CC98),
        Bark = Steps(0x140B06, 0x321D10, 0x55361F, 0x7A5232, 0xA2784A, 0xCDA873),
        Grey = Steps(0x3A342C, 0x6E6658, 0x9C9482, 0xBEB6A2, 0xD4CCB6, 0xE6DECA),
        GreyBark = Steps(0x2A241E, 0x4A4238, 0x6C6254, 0x8C8272, 0xA89E8C, 0xC4BAA6),
        Snow = Steps(0x7E9CC4, 0xA8C2E0, 0xD2E2F2, 0xF0F7FC, 0xFFFFFF);

    // ───────────────────────── The slice of a trunk ─────────────────────────

    const float Skin = 0.135f;

    /// <summary>How big a slice is on a view this high, for this level: the trunk gets a little thicker every year.</summary>
    public static int SliceSize(int viewH, int level) => (int)MathF.Round(Math.Clamp(viewH / 270f, 1, 1.45f) * (23 + 5 * MathF.Min(1, level / 40f)));

    /// <summary>The slice's picture is this many pixels to each side of its middle.</summary>
    public static int SliceHalf(int r) => r + 4;

    /// <summary>How far out the trunk reaches in this direction: no tree is quite round.</summary>
    static float Girth(float a, int seed) => 0.985f + 0.15f * (N.F(MathF.Cos(a) * 1.5f + 5, MathF.Sin(a) * 1.5f + 5, seed, 3) - 0.5f);

    /// <summary>Where every ring ends, from the middle (0) to the bark (1): good years are broad, bad ones narrow.</summary>
    static float[] Ends(int rings, int seed)
    {
        var e = new float[rings];
        float sum = 0;
        for (int i = 0; i < rings; i++) e[i] = sum += (0.62f + 0.76f * N.H(i, 5, seed)) * (1.15f - 0.35f * i / rings);
        for (int i = 0; i < rings; i++) e[i] /= sum;
        return e;
    }

    /// <summary>As many rings as can be told apart on a slice of this size.</summary>
    static int Rings(int r, int level) => Math.Clamp(level, 1, Math.Max(3, (int)(r * (1 - Skin) / 1.8f)));

    /// <summary>What's at a spot of the slice, counted from its middle.</summary>
    /// <param name="Out">1 and more: beside it.</param>
    /// <param name="Wood">Up to 1 it's wood, further out it's bark.</param>
    /// <param name="Deep">How far from the pith, 0 to 1.</param>
    /// <param name="Late">How far on in its ring: every ring ends in dark wood.</param>
    /// <param name="Wide">How wide that ring is, in pixels.</param>
    readonly record struct Spot(float Out, float Wood, float Deep, float Late, float Wide, float Angle);

    static Spot At(float x, float y, int r, float[] ends, int seed, float skin)
    {
        float d = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x), u = d / (r * Girth(a, seed));
        if (u > 1) return new Spot(u, 9, 1, 0, 0, a);
        float inner = 1 - skin * (0.80f + 0.4f * N.V(a * 4 + 20, 2, seed + 3)), v = u / inner;
        if (v > 1) return new Spot(u, v, 1, 0, 0, a);
        // (The pith isn't quite in the middle, and the rings wave a little.)
        float px = x / (r * inner) + 0.11f * (1 - v), py = y / (r * inner) - 0.07f * (1 - v);
        float q = MathF.Sqrt(px * px + py * py) + (N.F(x / 8f, y / 8f, seed + 6, 2) - 0.5f) * 0.09f * (1 - v) * MathF.Min(1, v * 3);
        q = Math.Clamp(q, 0, 0.9999f);
        int i = 0;
        while (i < ends.Length - 1 && ends[i] < q) i++;
        float from = i == 0 ? 0 : ends[i - 1], wide = ends[i] - from;
        return new Spot(u, v, q, Math.Clamp((q - from) / wide, 0, 1), wide * r * inner, a);
    }

    static void Cut(Canvas c, int cx, int cy, int r, int rings, int seed, float skin, Color[] sap, Color[] heart, Color[] bark, float shade = 0)
    {
        var ends = Ends(rings, 872);
        int n = r + 3;
        for (int y = -n; y <= n; y++)
            for (int x = -n; x <= n; x++)
            {
                var s = At(x, y, r, ends, seed, skin);
                if (s.Out > 1) continue;
                float lit = -(MathF.Cos(s.Angle) * 0.55f + MathF.Sin(s.Angle) * 0.83f);
                if (s.Wood > 1)
                {
                    float t = (s.Wood - 1) / (1 / (1 - skin) - 1), furrow = N.V(s.Angle * r / 2.1f + 90, t * 1.7f, seed + 4);
                    float tone = 0.42f + 0.24f * lit + (furrow - 0.5f) * 0.46f + (t < 0.22f ? -0.20f : t > 0.78f ? -0.06f : 0.05f);
                    c.Set(cx + x, cy + y, Of(bark, tone + shade + Dot(x + 64, y + 64) * 0.06f));
                    continue;
                }
                float late = MathF.Pow(s.Late, 2.6f) * Math.Clamp(0.12f + s.Wide * 0.055f, 0.12f, 0.34f);
                float wood = 0.78f - late + (N.V(s.Angle * 26 + 100, s.Deep * 2, seed + 8) - 0.5f) * 0.08f + (N.F(x / 4f, y / 4f, seed + 9, 2) - 0.5f) * 0.07f;
                wood -= (x * 0.5f + y * 0.8f) / r * 0.10f;
                if (s.Wood > 0.90f) wood -= 0.13f * MathF.Max(0, lit) + 0.02f;
                if (s.Deep < 0.045f) wood -= 0.30f;
                // A few cracks from the middle outwards, where it dried.
                for (int k = 0; k < 5; k++)
                {
                    float way = k * 1.31f + 0.5f + N.H(k, 2, seed) * 0.7f, to = k == 1 ? 0.99f : 0.30f + 0.45f * N.H(k, 3, seed);
                    float off = MathF.IEEERemainder(s.Angle - way - (N.V(s.Deep * 5, k, seed + 10) - 0.5f) * 0.22f, MathF.Tau);
                    if (MathF.Abs(off) < 1 && s.Deep > (k == 1 ? 0.55f : 0.05f) && s.Deep < to && MathF.Abs(off) * s.Deep * r < (k == 1 ? 0.35f + 1.1f * (s.Deep - 0.55f) : 0.45f)) wood = k == 1 ? 0.10f : wood - 0.30f;
                }
                float core = N.Smooth(0.62f, 0.44f, s.Deep + (N.V(s.Angle * 1.6f + 9, 4, seed + 11) - 0.5f) * 0.12f);
                float at = wood + shade + Dot(x + 64, y + 64) * 0.05f;
                c.Set(cx + x, cy + y, Of(sap, at).Mix(Of(heart, at), core * 0.75f));
            }
    }

    /// <summary>A slice of a trunk with this many years in it, or its back.</summary>
    public static Canvas Slice(int r, int level, int season, bool back = false)
    {
        int n = SliceHalf(r);
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        Cut(c, n, n, r, Rings(r, level), 872, Skin, Sap, Heart, Bark, back ? -0.13f : 0);
        // What the season left on the bark.
        for (int x = 0; x < c.W; x++)
        {
            int top = 0;
            while (top < c.H && !c.Has(x, top)) top++;
            float u = MathF.Abs(x - n) / (float)r;
            if (top >= c.H || u > 0.80f) continue;
            if (season == 3)
            {
                int deep = (int)MathF.Round((1 - u * u) * 2.2f + N.V(x / 3f, 1, 41) * 1.6f);
                for (int k = -1; k < deep; k++) c.Set(x, top + k, Of(Snow, 0.92f - k * 0.16f - (k == deep - 1 ? 0.25f : 0)));
            }
            else if (season is 0 or 1 && N.V(x / 4f, 3, 47) > 0.52f)
                for (int k = 0; k < 2 + (int)(N.H(x, 4, 47) * 2); k++) c.Set(x, top + k, Of(Moss, 0.70f - k * 0.17f + N.H(x, k, 48) * 0.18f));
        }
        c.Outline(Line);
        return c;
    }

    static readonly Color[] Moss = Steps(0x1C2E12, 0x36541E, 0x5E8230, 0x94B24A, 0xCCDC80);

    /// <summary>The same shape, all bark: what's seen of its thickness when it's turned.</summary>
    public static Canvas SliceEdge(int r)
    {
        int n = SliceHalf(r);
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        for (int y = -n; y <= n; y++)
            for (int x = -n; x <= n; x++)
            {
                float a = MathF.Atan2(y, x), d = MathF.Sqrt(x * x + y * y);
                if (d <= r * Girth(a, 872)) c.Set(n + x, n + y, Of(Bark, 0.40f - y / (float)r * 0.22f + (N.V(y / 1.3f, 3, 55) - 0.5f) * 0.4f));
            }
        c.Outline(Line);
        return c;
    }

    /// <summary>The small slice over the bar of experience that the level is written on: round for one figure or two, longer for three.</summary>
    public static Canvas Medal(bool wide)
    {
        int rx = wide ? 13 : 9;
        const int ry = 8;
        var c = new Canvas(rx * 2 + 3, ry * 2 + 3);
        for (int y = -ry; y <= ry; y++)
            for (int x = -rx; x <= rx; x++)
            {
                float ax = x / (rx + 0.3f), ay = y / (ry + 0.3f), a = MathF.Atan2(ay, ax), d = MathF.Sqrt(ax * ax + ay * ay) / Girth(a, 872);
                if (d > 1) continue;
                float lit = -(MathF.Cos(a) * 0.55f + MathF.Sin(a) * 0.83f);
                if (d > 0.80f) { c.Set(rx + 1 + x, ry + 1 + y, Of(Bark, 0.46f + 0.28f * lit + (N.V(a * 5 + 90, 2, 56) - 0.5f) * 0.3f)); continue; }
                float late = MathF.Pow(d * 3.1f % 1, 2.4f);
                c.Set(rx + 1 + x, ry + 1 + y, Of(Sap, 0.84f - late * 0.13f - (x * 0.5f + y * 0.8f) / 90f + Dot(x + 64, y + 64) * 0.04f));
            }
        c.Outline(Line);
        return c;
    }

    static readonly Ink Mask = new("mask", 0xFFFFFF, 0xFFFFFF);

    /// <summary>How big the number is written on a slice of this size.</summary>
    static int NumberSize(int r, string number) => (int)MathF.Round(r * (number.Length switch { 1 => 1.02f, 2 => 0.88f, _ => 0.60f }));

    /// <summary>
    /// The number, in a picture as big as the slice: burnt into the wood with a scorch round it, or hot, the way it glows
    /// while the iron is on it (to be laid over the burnt one, and to fade).
    /// </summary>
    public static Canvas Brand(int r, int level, bool hot)
    {
        int n = SliceHalf(r);
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        string number = level.ToString();
        int px = NumberSize(r, number);
        var (pic, line) = Lettering.Paint(number, px, Mask);
        // Its own middle on the slice's middle.
        int x0 = pic.W, x1 = 0, y0 = pic.H, y1 = 0;
        for (int y = 0; y < pic.H; y++) for (int x = 0; x < pic.W; x++) if (pic.Has(x, y)) (x0, x1, y0, y1) = (Math.Min(x0, x), Math.Max(x1, x), Math.Min(y0, y), Math.Max(y1, y));
        int ox = n - (x0 + x1 + 1) / 2, oy = n - (y0 + y1 + 1) / 2;
        bool On(int x, int y) => pic.In(x - ox, y - oy) && pic.Has(x - ox, y - oy);
        float Far(int x, int y)
        {
            float best = 9;
            for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) if (On(x + i, y + j)) best = MathF.Min(best, MathF.Sqrt(i * i + j * j));
            return best;
        }
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float far = Far(x, y), wob = (N.V(x / 2.3f, y / 2.3f, 61) - 0.5f) * 1.4f;
                if (hot)
                {
                    if (far <= 0) c.Set(x, y, Far2(On, x, y) > 1.4f ? Hex(0xFFFBE0) : Hex(0xFFDD7A));
                    else if (far <= 1.5f) c.Set(x, y, Hex(0xFF8A24).Alpha(0.92f));
                    else if (far + wob <= 3.1f) c.Set(x, y, Hex(0xF05A14).Alpha(0.55f));
                    else if (far + wob <= 4.8f) c.Set(x, y, Hex(0xD03A0C).Alpha(0.24f));
                    continue;
                }
                if (far <= 0)
                {
                    // Pressed in: its upper left lies in shadow, its lower right catches the light.
                    bool shade = !On(x - 1, y - 1), light = !On(x + 1, y + 1);
                    c.Set(x, y, shade ? Hex(0x160A05) : light ? Hex(0x50301A) : Hex(0x2C170C).Mul(0.9f + 0.3f * N.H(x, y, 62)));
                }
                else if (On(x - 1, y - 1) && !On(x + 1, y + 1) && far <= 1.5f) c.Set(x, y, Hex(0xFFEFC8).Alpha(0.55f));
                else if (far <= 1.5f) c.Set(x, y, Hex(0x5A2C12).Alpha(0.62f));
                else if (far + wob <= 2.7f) c.Set(x, y, Hex(0x6E3A18).Alpha(0.30f));
            }
        return c;
    }

    /// <summary>How deep inside a letter a pixel lies.</summary>
    static float Far2(Func<int, int, bool> on, int x, int y)
    {
        for (int k = 1; k < 4; k++) if (!on(x + k, y) || !on(x - k, y) || !on(x, y + k) || !on(x, y - k)) return k;
        return 4;
    }

    public const int PulseSteps = 9;

    /// <summary>The rings alone, lit one after another from the pith to the bark: nine pictures side by side, in white.</summary>
    public static Canvas Pulse(int r, int level)
    {
        int n = SliceHalf(r), w = n * 2 + 1;
        var c = new Canvas(w * PulseSteps, w);
        var ends = Ends(Rings(r, level), 872);
        for (int y = -n; y <= n; y++)
            for (int x = -n; x <= n; x++)
            {
                var s = At(x, y, r, ends, 872, Skin);
                if (s.Out > 1) continue;
                float ring = s.Wood > 1 ? 0.75f : MathF.Pow(s.Late, 1.8f), at = s.Wood > 1 ? 1.02f : s.Deep;
                for (int k = 0; k < PulseSteps; k++)
                {
                    float a = ring * Math.Clamp(1.15f - MathF.Abs(at - k / (PulseSteps - 1f)) / 0.15f, 0, 1);
                    if (a > 0.06f) c.Set(k * w + n + x, n + y, Color.White.Alpha(a));
                }
            }
        return c;
    }

    // ───────────────────────── Leaves and flowers ─────────────────────────

    public const int LeafCell = 23, LeafTurns = 16, LeafSteps = 4, LeafKinds = 3;

    static readonly Color[][][] Greens =
    {
        new[] { Steps(0x1C4A1E, 0x3C8630, 0x78C048, 0xC6EE86), Steps(0x245A22, 0x54A03A, 0x9AD65A, 0xE0F8A4), Steps(0x143C22, 0x2C7038, 0x5CA84C, 0xA8DC78) },
        new[] { Steps(0x123A1C, 0x27692A, 0x4E9A3A, 0x98CE5E), Steps(0x1A4A20, 0x3A8230, 0x6CB444, 0xB8E27A), Steps(0x0E2E1C, 0x1E5830, 0x3E8440, 0x7CB860) },
        new[] { Steps(0x4A1410, 0x9A2E1A, 0xD8602A, 0xF8B058), Steps(0x5A3410, 0xB4761E, 0xE8AC34, 0xFBE080), Steps(0x4E2810, 0xA04C1A, 0xE08430, 0xFCC468) },
        new[] { Steps(0x0C2A24, 0x1C4E3C, 0x3A7A58, 0x9ED0B4), Steps(0x10342A, 0x26604A, 0x4C906A, 0xC4E6D2), Steps(0x0A221E, 0x163E34, 0x2E664C, 0x7CB89C) },
    };

    /// <summary>
    /// The leaves of a season: three kinds, one under the other; each at four stages of growing and turned sixteen ways.
    /// The foot of each is the middle of its field.
    /// </summary>
    public static Canvas Leaves(int season)
    {
        var c = new Canvas(LeafCell * LeafTurns * LeafSteps, LeafCell * LeafKinds);
        for (int kind = 0; kind < LeafKinds; kind++)
            for (int step = 0; step < LeafSteps; step++)
                for (int turn = 0; turn < LeafTurns; turn++)
                {
                    float grown = step switch { 0 => 0.38f, 1 => 0.62f, 2 => 0.84f, _ => 1 };
                    c.Blit(Leaf(turn * MathF.Tau / LeafTurns, 9.4f * grown, 2.7f * MathF.Pow(grown, 0.7f), Greens[season][kind], season == 3), (step * LeafTurns + turn) * LeafCell, kind * LeafCell);
                }
        return c;
    }

    static Canvas Leaf(float angle, float len, float half, Color[] green, bool holly)
    {
        var c = new Canvas(LeafCell, LeafCell);
        const int m = LeafCell / 2;
        float dx = MathF.Cos(angle), dy = MathF.Sin(angle);
        // Which half of it faces the light.
        float side = -dy * -0.5f + dx * -0.8f < 0 ? -1 : 1;
        for (int y = -m + 1; y < m; y++)
            for (int x = -m + 1; x < m; x++)
            {
                float s = (x * dx + y * dy) / len, w = -x * dy + y * dx;
                if (s is < -0.02f or > 1.02f) continue;
                float wide = half * MathF.Sin(MathF.PI * MathF.Pow(Math.Clamp(s, 0.001f, 0.999f), 0.74f));
                if (holly) wide *= 0.72f + 0.55f * MathF.Abs(MathF.Sin(s * MathF.PI * 2.5f));
                if (MathF.Abs(w) > wide + 0.32f) continue;
                float tone = 0.56f + (w * side > 0 ? 0.17f : -0.15f) + (s - 0.4f) * 0.22f + Dot(x + 64, y + 64) * 0.08f;
                if (MathF.Abs(w) < 0.5f && len > 5 && s < 0.86f) tone = 0.93f;
                if (holly && s > 0.80f) c.Set(m + x, m + y, Hex(0xEAF4F6));
                else c.Set(m + x, m + y, Of(green, tone));
            }
        c.Outline(Of(green, 0).Mul(0.62f));
        return c;
    }

    public const int BloomCell = 15, BloomSteps = 4, BloomKinds = 3;

    enum Sort { Blossom, Daisy, Berries, Crystal, Hips }

    /// <summary>What blooms (or ripens) in a season: three kinds, one under the other, each at four stages.</summary>
    public static Canvas Blooms(int season)
    {
        var kinds = season switch
        {
            0 => new[] { (Sort.Blossom, 0xFFE6EEu, 0xF096B4u, 0xF2C84Au), (Sort.Blossom, 0xFFFDF4u, 0xD8DCC0u, 0xE8B83Au), (Sort.Daisy, 0xF4D6FFu, 0xB67ADCu, 0xFFE27Au) },
            1 => new[] { (Sort.Daisy, 0xFFFFF6u, 0xCED6CCu, 0xF2BE36u), (Sort.Daisy, 0xFFE25Au, 0xE09A1Eu, 0x7A4418u), (Sort.Blossom, 0xFF7A54u, 0xC02E22u, 0x2E1A18u) },
            2 => new[] { (Sort.Berries, 0xFF7A4Au, 0xB8261Cu, 0u), (Sort.Hips, 0xF6A23Au, 0xB4561Au, 0u), (Sort.Berries, 0x8E8ED8u, 0x3C3C80u, 0u) },
            _ => new[] { (Sort.Berries, 0xFF6A5Au, 0xB01E24u, 0u), (Sort.Crystal, 0xFFFFFFu, 0x9CC4EAu, 0u), (Sort.Berries, 0xFF6A5Au, 0xB01E24u, 0u) },
        };
        var c = new Canvas(BloomCell * BloomSteps, BloomCell * BloomKinds);
        for (int k = 0; k < kinds.Length; k++)
            for (int step = 0; step < BloomSteps; step++)
                c.Blit(Bloom(kinds[k].Item1, step, Hex(kinds[k].Item2), Hex(kinds[k].Item3), Hex(kinds[k].Item4)), step * BloomCell, k * BloomCell);
        return c;
    }

    /// <summary>The blossom of each branch of the level-up tree has a colour of its own: petals, their shade, the eye.</summary>
    static readonly (uint Petal, uint Shade, uint Eye)[] BranchBlooms =
    {
        (0xFFE6EE, 0xF096B4, 0xF2C84A), (0xFFCB88, 0xE0862E, 0x7A4A1E), (0xFFFDF2, 0xCCD4B0, 0xD8A83A), (0xFFA6A8, 0xD8485A, 0xFFE08A),
        (0xDCBCFF, 0x8E5AD0, 0xFFF0A0), (0xFF7E5E, 0xB8282A, 0xFFD060), (0xBEE0FF, 0x4E86CC, 0xFFF2B0), (0xB8F2E0, 0x3EA68C, 0xFFE88A),
        (0xFFEE94, 0xDCA224, 0xA8601A), (0xCECEFF, 0x6A68C8, 0xFFFFFF), (0xFFB4DC, 0xC8489A, 0xFFF0B0),
    };

    public static Color BranchColour(int branch) => Hex(BranchBlooms[branch % BranchBlooms.Length].Petal);
    public static Color BranchShade(int branch) => Hex(BranchBlooms[branch % BranchBlooms.Length].Shade);

    /// <summary>The blossoms of all the branches of the level-up tree, one under the other, each at four stages.</summary>
    public static Canvas Blossoms()
    {
        var c = new Canvas(BloomCell * BloomSteps, BloomCell * BranchBlooms.Length);
        for (int k = 0; k < BranchBlooms.Length; k++)
            for (int step = 0; step < BloomSteps; step++)
                c.Blit(Bloom(Sort.Blossom, step, Hex(BranchBlooms[k].Petal), Hex(BranchBlooms[k].Shade), Hex(BranchBlooms[k].Eye)), step * BloomCell, k * BloomCell);
        return c;
    }

    static Canvas Bloom(Sort sort, int step, Color petal, Color shade, Color eye)
    {
        var c = new Canvas(BloomCell, BloomCell);
        const int m = BloomCell / 2;
        float grown = step switch { 0 => 0.34f, 1 => 0.58f, 2 => 0.82f, _ => 1 };
        switch (sort)
        {
            case Sort.Blossom or Sort.Daisy:
            {
                float r = (sort == Sort.Daisy ? 5.4f : 5.1f) * grown, petals = sort == Sort.Daisy ? 4 : 2.5f;
                for (int y = -m; y <= m; y++)
                    for (int x = -m; x <= m; x++)
                    {
                        float d = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x) + 0.32f, lobe = MathF.Pow(MathF.Abs(MathF.Cos(a * petals)), sort == Sort.Daisy ? 0.8f : 0.55f);
                        float edge = r * (sort == Sort.Daisy ? 0.48f + 0.52f * lobe : 0.60f + 0.40f * lobe);
                        if (d > edge + 0.2f) continue;
                        bool eyed = step > 0 && d < (step == 3 ? 1.6f : 1.1f);
                        var col = eyed ? (x + y > 0 ? eye.Mul(0.82f) : eye) : Color.Lerp(petal, shade, Math.Clamp((lobe < 0.45f ? 0.55f : 0) + (d < 2.6f * grown ? 0.35f : 0) + (x * 0.5f + y * 0.8f) / 14f, 0, 1));
                        c.Set(m + x, m + y, col);
                    }
                c.Outline(shade.Mul(0.42f));
                break;
            }
            case Sort.Berries or Sort.Hips:
            {
                float r = (sort == Sort.Hips ? 3.0f : 1.7f) * MathF.Max(0.6f, grown);
                var at = sort == Sort.Hips ? new[] { (0f, 0f) } : new[] { (-3f, 1f), (3f, 0f), (0f, -3f), (0f, 3f) };
                foreach (var (bx, by) in at.Take(step == 0 ? 1 : 4))
                {
                    var one = new Canvas(BloomCell, BloomCell);
                    for (int y = -m; y <= m; y++)
                        for (int x = -m; x <= m; x++)
                        {
                            float dx = x - bx * grown, dy = y - by * grown, d = MathF.Sqrt(dx * dx + dy * dy * (sort == Sort.Hips ? 0.72f : 1));
                            if (d > r) continue;
                            float lit = -(dx * 0.6f + dy * 0.8f) / r;
                            one.Set(m + x, m + y, lit > 0.45f ? Color.Lerp(petal, Color.White, 0.5f) : lit > -0.25f ? petal : shade);
                        }
                    one.Outline(shade.Mul(0.36f));
                    c.Blit(one, 0, 0);
                }
                break;
            }
            default:
            {
                float r = 5.6f * grown;
                for (int arm = 0; arm < 6; arm++)
                {
                    float a = arm * MathF.PI / 3 + MathF.PI / 2, dx = MathF.Cos(a), dy = MathF.Sin(a);
                    for (float s = 0; s <= r; s += 0.5f)
                    {
                        c.Set((int)MathF.Round(m + dx * s), (int)MathF.Round(m + dy * s), s > r * 0.6f ? petal : Color.Lerp(petal, shade, 0.25f));
                        if (step == 3 && s is >= 3.5f and < 4 && arm % 2 == 0)
                            foreach (float b in new[] { a - 1.05f, a + 1.05f })
                                for (float q = 0.6f; q < 2f; q += 0.5f) c.Set((int)MathF.Round(m + dx * s + MathF.Cos(b) * q), (int)MathF.Round(m + dy * s + MathF.Sin(b) * q), petal);
                    }
                }
                c.Outline(shade.Mul(0.55f));
                break;
            }
        }
        return c;
    }

    public const int LanternW = 17, LanternH = 23, LanternKinds = 3;

    /// <summary>Three paper lanterns, as they're let go on feast days: a bag of paper with a small flame under it.</summary>
    public static Canvas Lanterns()
    {
        var c = new Canvas(LanternW * LanternKinds, LanternH);
        var papers = new[] { Steps(0x8A2E12, 0xD8682A, 0xF8A83E, 0xFFDC7A, 0xFFF8D0), Steps(0x8A1E32, 0xD04A5A, 0xF48A7A, 0xFFC8A0, 0xFFF4D8), Steps(0x9A5A20, 0xE0A050, 0xF8D07E, 0xFFEEB4, 0xFFFDE8) };
        for (int k = 0; k < LanternKinds; k++)
        {
            var one = new Canvas(LanternW, LanternH);
            for (int y = 1; y < 18; y++)
            {
                float v = (y - 1) / 16f, half = 3.6f + 3.2f * MathF.Sin(MathF.Min(1, v * 1.25f + 0.12f) * MathF.PI * 0.62f) - 1.6f * v * v;
                for (int x = 0; x < LanternW; x++)
                {
                    float u = (x - 8) / half;
                    if (MathF.Abs(u) > 1) continue;
                    float tone = 0.42f + 0.62f * MathF.Pow(v, 1.3f) * (1 - 0.45f * u * u) - 0.20f * MathF.Pow(MathF.Abs(u), 3);
                    if (MathF.Abs(MathF.Abs(u) - 0.46f) < 0.09f) tone -= 0.13f;
                    if (y is 1 or 17) tone = 0.12f;
                    one.Set(x, y, Of(papers[k], tone + Dot(x, y) * 0.07f));
                }
            }
            for (int x = 7; x < 10; x++) for (int y = 18; y < 21; y++) if (x == 8 || y < 20) one.Set(x, y, y == 18 ? Hex(0xFFFBE0) : Hex(0xFFB23A));
            one.Outline(Of(papers[k], 0).Mul(0.7f));
            c.Blit(one, k * LanternW, 0);
        }
        return c;
    }

    // ───────────────────────── The tree ─────────────────────────

    public const int TreeW = 232, TreeH = 192;
    static readonly float[][] BoughX = { new[] { 66f, 48, 38, 33, 31 }, new[] { 98f, 90, 86, 85, 86 }, new[] { 134f, 142, 146, 147, 146 }, new[] { 166f, 184, 194, 199, 201 } };
    static readonly float[] TierY = { 140, 112, 84, 56, 28 };
    static readonly Vector2 Fork = new(116, 166);

    static Vector2 Joint(int path, int i) => i switch
    {
        < -1 => new Vector2(116, 190),
        -1 => Fork,
        > 4 => new Vector2(BoughX[path][4] + (BoughX[path][4] - BoughX[path][3]) * 0.6f, TierY[4] - 22),
        _ => new Vector2(BoughX[path][i], TierY[i]),
    };

    /// <summary>The middle of a bough: -1 where they part, 0 to 4 at the height of each of its perks.</summary>
    public static Vector2 Bough(int path, float t)
    {
        int i = (int)MathF.Floor(t);
        float f = t - i;
        Vector2 a = Joint(path, i - 1), b = Joint(path, i), c = Joint(path, i + 1), d = Joint(path, i + 2);
        // (The outer ones leave the trunk low, and turn up.)
        if (i == -1 && path is 0 or 3) { var m = new Vector2(path == 0 ? -10 : 10, 9); a += m * -2; }
        // No bough is straight.
        float bend = MathF.Min(1, MathF.Max(0, t + 0.8f)) * ((N.V(t * 1.9f + 20, path, 331) - 0.5f) * 5.0f + (N.V(t * 4.3f + 20, path, 332) - 0.5f) * 2.4f);
        return Vector2.CatmullRom(a, b, c, d, f) + new Vector2(bend, 0);
    }

    /// <summary>On which side of its bough a perk grows; the last of a path sits on its tip.</summary>
    public static int Side(int path, int tier) => tier == 4 ? 0 : (tier % 2 == 0 ? 1 : -1) * (path < 2 ? -1 : 1);

    /// <summary>The middle of a perk's disc, in the tree's picture.</summary>
    public static Vector2 Perch(int path, int tier) => new(MathF.Round(BoughX[path][tier] + Side(path, tier) * 7), TierY[tier]);

    /// <summary>The small twigs along the bough on its way to this perk: where they leave it, which way, and how long. Their leaves come with the perk.</summary>
    public static (Vector2 At, float Angle, float Long)[] Twigs(int path, int tier)
    {
        int side = tier == 4 ? (path < 2 ? 1 : -1) : -Side(path, tier), seed = path * 16 + tier;
        float R(int k) => N.H(seed, k, 321) - 0.5f;
        var list = new List<(Vector2, float, float)>();
        void Add(float t, int way, float lean, float len)
        {
            var at = Bough(path, t);
            var d = Bough(path, t + 0.06f) - Bough(path, t - 0.06f);
            list.Add((at, MathF.Atan2(d.Y, d.X) + way * lean, len));
        }
        Add(tier - 0.62f + R(1) * 0.12f, side, 0.82f + R(2) * 0.3f, 13 + R(3) * 4);
        Add(tier - 0.16f + R(4) * 0.12f, side, 0.95f + R(5) * 0.3f, tier == 4 ? 9 : 13.5f + R(6) * 4);
        if (tier == 4) Add(tier - 0.30f, -side, 0.95f + R(7) * 0.3f, 11);
        return list.ToArray();
    }

    /// <summary>A spot along a twig (0 at the bough, 1 at its tip): they all turn up a little to the light.</summary>
    public static Vector2 Twig(Vector2 at, float angle, float len, float s) => at + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * len * s + new Vector2(0, -2.4f * s * s);

    static readonly Color[] Wood = Steps(0x1C120C, 0x38261A, 0x5A4230, 0x80644A, 0xAA8C68, 0xD4BC94);

    static void Limb(Canvas c, Func<float, Vector2> at, float t0, float t1, Func<float, float> half, int seed, float tone = 0)
    {
        float len = 0, step = (t1 - t0) / 240;
        var last = at(t0);
        for (int i = 1; i <= 240; i++) { var p = at(t0 + step * i); len += Vector2.Distance(p, last); last = p; }
        int n = Math.Max(2, (int)(len / 0.45f));
        for (int i = 0; i <= n; i++)
        {
            float k = i / (float)n, t = t0 + (t1 - t0) * k, along = k * len;
            var p = at(t);
            var d = at(t + 0.01f) - at(t - 0.01f);
            d = d.LengthSquared() < 1e-9f ? -Vector2.UnitY : Vector2.Normalize(d);
            var across = new Vector2(-d.Y, d.X);
            float r = half(k) * (1 + (N.V(along / 9f, 1, seed) - 0.5f) * 0.18f);
            for (float o = -r; o <= r; o += 0.45f)
            {
                float u = o / MathF.Max(0.6f, r);
                // Round, with the light from the upper left; long furrows along it.
                float lit = -(across.X * u * 0.62f + across.Y * u * 0.72f) + 0.42f * MathF.Sqrt(MathF.Max(0, 1 - u * u));
                float grain = r < 1.6f ? 0 : (N.F(u * r * 0.62f + 30, along / 8f, seed + 1, 3) - 0.5f) * 0.62f;
                int x = (int)MathF.Round(p.X + across.X * o), y = (int)MathF.Round(p.Y + across.Y * o);
                c.Set(x, y, Of(Wood, 0.32f + tone + 0.40f * lit + grain + Dot(x, y) * 0.06f));
            }
        }
    }

    /// <summary>
    /// The tree of the level-up page as it stands before anything is learned: an old one with four boughs, bare but for its
    /// buds, on a mound of grass, with the land behind it in thin washes. The season is in the air, in the grass and on the boughs.
    /// </summary>
    public static Canvas Tree(int season)
    {
        var c = new Canvas(TreeW, TreeH);
        // ── The air behind it, as if it were laid on the paper with a wet brush ──
        var (high, low, hill, near) = season switch
        {
            0 => (0x8FC4D8u, 0xE4EED0u, 0x7FB08Au, 0x8FBE62u),
            1 => (0x7FBCE0u, 0xF6E8B4u, 0x6FA68Au, 0x86AE4Eu),
            2 => (0xE0A878u, 0xF8DCA0u, 0xA88A78u, 0xC09A4Au),
            _ => (0x9CB6D6u, 0xE6ECF4u, 0x94A8C4u, 0xE2ECF6u),
        };
        for (int y = 0; y < TreeH; y++)
            for (int x = 0; x < TreeW; x++)
            {
                float ex = (x - 116) / 114f, ey = (y - 96) / 100f, e = ex * ex * ex * ex + ey * ey * ey * ey;
                float wet = N.Smooth(1.0f, 0.30f, e + (N.F(x / 24f, y / 24f, 401, 3) - 0.5f) * 1.1f);
                if (wet <= 0.02f) continue;
                float v = y / 150f;
                var air = Hex(high).Mix(Hex(low), Math.Clamp(v, 0, 1));
                float cloud = N.F(x / 34f, y / 13f, 402, 4);
                if (cloud > 0.54f) air = air.Mix(Hex(0xFFFBF0), Math.Clamp((cloud - 0.54f) * 6, 0, 0.75f));
                float a = 0.50f;
                float far = 126 - 16 * N.F(x / 40f, 3, 403, 3) + 6, mid = 146 - 14 * N.F(x / 30f + 9, 6, 404, 3) + 4;
                // Two rows of hills, with woods on their backs and strips of field on their sides.
                far -= 3.4f * MathF.Max(0, N.V(x / 3.1f, 4, 406) - 0.42f) * (N.V(x / 26f, 5, 407) > 0.5f ? 2.2f : 0.4f);
                mid -= 4.4f * MathF.Max(0, N.V(x / 4.3f, 7, 408) - 0.38f) * (N.V(x / 30f + 4, 8, 409) > 0.46f ? 2.4f : 0.3f);
                if (y > far) { air = Hex(hill).Mix(Hex(low), 0.45f - (y - far) * 0.004f); a = y < far + 3 ? 0.72f : 0.56f; }
                if (y > mid)
                {
                    float strip = (y - mid) * 0.9f + (x - 116) * 0.10f * MathF.Sign(x - 116);
                    air = Hex(hill).Mix(Hex(near), y < mid + 3 ? 0.15f : ((int)(strip / 5) & 1) == 0 ? 0.42f : 0.70f);
                    a = y < mid + 3 ? 0.78f : 0.62f;
                }
                // Where the water dried, the colour gathers at its edge.
                float rim = wet is > 0.08f and < 0.30f ? 0.10f : 0;
                float grainy = (N.H(x, y, 405) - 0.5f) * 0.05f;
                c.Set(x, y, air.Alpha(MathF.Round((a * MathF.Min(1, wet * 1.3f) + rim + grainy) * 12) / 12));
            }
        // ── The tree itself ──
        var t = new Canvas(TreeW, TreeH);
        // The trunk, with its roots.
        foreach (var (dx, dy, w) in new[] { (-27f, 16f, 3.6f), (26f, 17f, 3.8f), (-13f, 18f, 4.4f), (14f, 18f, 4.2f) })
            Limb(t, s => Fork + new Vector2(dx * s * s, dy * MathF.Pow(s, 0.8f)), 0, 1, k => MathHelper.Lerp(8, w * 0.45f, k), 600 + (int)dx, -0.04f);
        Limb(t, s => Fork + new Vector2(0, 18 * s), 0, 1, k => 9.5f - 2.2f * MathF.Sin(k * MathF.PI) + 1.6f * k, 620, 0.02f);
        for (int path = 0; path < 4; path++)
            for (int tier = 0; tier < 4; tier++)
            {
                int side = Side(path, tier);
                Vector2 from = Bough(path, tier - 0.34f), to = Perch(path, tier);
                Limb(t, s => Vector2.Lerp(from, to, s) + new Vector2(side * 1.5f * MathF.Sin(s * MathF.PI), 0), 0, 1, k => 1.3f - 0.4f * k, 540 + path * 9 + tier);
            }
        foreach (int path in new[] { 1, 2, 0, 3 })
            Limb(t, k => Bough(path, k), -1.22f, 4.25f, k => MathHelper.Lerp(path is 0 or 3 ? 6.4f : 6.0f, 1.0f, MathF.Pow(k, 0.52f)), 460 + path * 7);
        // A knothole, where somebody lives.
        for (int y = -4; y <= 4; y++)
            for (int x = -3; x <= 3; x++)
            {
                float d = x * x / 6.5f + y * y / 12f;
                if (d < 1.5f) t.Set(118 + x, 173 + y, d > 0.95f ? Of(Wood, y < 0 ? 0.28f : 0.72f) : Hex(0x120A07));
            }
        t.Set(117, 173, Hex(0xFFE9A0));
        t.Set(119, 173, Hex(0xFFE9A0));
        // What lies on its boughs.
        for (int x = 0; x < TreeW; x++)
            for (int y = 1; y < TreeH - 14; y++)
            {
                if (!t.Has(x, y) || t.Has(x, y - 1)) continue;
                int thick = 0;
                while (thick < 6 && t.Has(x, y + thick)) thick++;
                if (thick < 4) continue;
                if (season == 3)
                {
                    int deep = 1 + (N.V(x / 4f, y / 9f, 71) > 0.40f ? 1 : 0) + (N.V(x / 5f, y / 9f, 72) > 0.66f ? 1 : 0);
                    for (int k = -1; k < deep; k++) t.Set(x, y + k, Of(Snow, 0.95f - k * 0.18f));
                }
                else if (N.V(x / 5f, y / 7f, 73) > (y > 140 ? 0.45f : 0.70f))
                    for (int k = 0; k < 2; k++) t.Set(x, y + k, Of(Moss, 0.68f - k * 0.2f + N.H(x, y, 74) * 0.16f));
            }
        t.Outline(Hex(0x1C100A));
        // The twigs are too thin for a dark line round them: they are one, with their buds.
        for (int path = 0; path < 4; path++)
            for (int tier = 0; tier < 5; tier++)
                foreach (var (at, angle, len) in Twigs(path, tier))
                {
                    for (float s = 0; s <= len; s += 0.4f)
                    {
                        var q = Twig(at, angle, len, s / len);
                        int x = (int)MathF.Round(q.X), y = (int)MathF.Round(q.Y);
                        c.Set(x, y, Of(Wood, 0.14f + 0.12f * s / len));
                        if (s < len * 0.45f) c.Set(x, y + 1, Of(Wood, 0.06f));
                    }
                    foreach (var (s, way) in new[] { (0.45f, 1), (0.70f, -1), (1f, 0) })
                    {
                        var q = Twig(at, angle, len, s) + new Vector2(-MathF.Sin(angle), MathF.Cos(angle)) * way * 1.4f;
                        c.Set((int)MathF.Round(q.X), (int)MathF.Round(q.Y), season == 3 ? Hex(0xEAF4FA) : Hex(0x8A5A34));
                    }
                }
        c.Blit(t, 0, 0);
        Mound(c, season);
        return c;
    }

    /// <summary>The ground it stands on: grass and what grows in it, fallen leaves, or snow.</summary>
    static void Mound(Canvas c, int season)
    {
        var rng = new Random(77 + season);
        var grass = season switch { 0 => Steps(0x1E4A22, 0x3E7E30, 0x76B244, 0xB8DE70), 1 => Steps(0x1C4220, 0x3A722C, 0x6CA03C, 0xACCE62), 2 => Steps(0x4A3414, 0x86621E, 0xBE9436, 0xE8CC70), _ => Snow };
        float Top(float x) => 180 + MathF.Pow(MathF.Abs(x - 116) / 104, 2.2f) * 9 + (N.V(x / 14f, 2, 81) - 0.5f) * 3;
        for (int x = 8; x < TreeW - 8; x++)
        {
            float end = Math.Min(x - 8, TreeW - 9 - x) / 26f;
            for (int y = (int)Top(x); y < TreeH; y++)
            {
                float gone = MathF.Min(end, (TreeH - y) / 5f);
                if (gone < 1 && gone < 0.5f + Dot(x, y)) continue;
                c.Set(x, y, Of(grass, 0.62f - (y - Top(x)) * 0.035f + (N.F(x / 7f, y / 2.4f, 82, 3) - 0.5f) * 0.42f + Dot(x, y) * 0.10f));
            }
        }
        if (season != 3)
            for (int i = 0; i < 150; i++)
            {
                float x = 12 + (float)rng.NextDouble() * (TreeW - 24), foot = Top(x) + 1 + (float)rng.NextDouble() * 6, h = 3 + (float)rng.NextDouble() * 5, bend = ((float)rng.NextDouble() - 0.5f) * 3;
                if (Math.Min(x - 8, TreeW - 9 - x) < 10) h *= 0.6f;
                float tone = 0.45f + (float)rng.NextDouble() * 0.45f;
                for (float s = 0; s <= h; s += 0.7f) c.Set((int)MathF.Round(x + bend * s * s / (h * h)), (int)MathF.Round(foot - s), Of(grass, tone - 0.2f + 0.3f * s / h));
            }
        // What stands and lies in it.
        for (int i = 0; i < 26; i++)
        {
            int x = 18 + rng.Next(TreeW - 36), y = (int)Top(x) + rng.Next(6);
            if (Math.Abs(x - 116) < 17) continue;
            switch (season)
            {
                case 0 or 1:
                {
                    var col = (season == 0 ? new[] { 0xFFFDF4u, 0xF6A8C4u, 0xF2D24Au } : new[] { 0xFFFDF4u, 0xE8503Au, 0x7A8EE8u })[rng.Next(3)];
                    c.Set(x, y - 1, Hex(0x3E7E30));
                    c.Set(x, y - 2, Hex(0x3E7E30));
                    foreach (var (dx, dy) in new[] { (0, -4), (-1, -3), (1, -3), (0, -2) }) c.Set(x + dx, y + dy, Hex(col));
                    c.Set(x, y - 3, Hex(season == 1 && col == 0xE8503A ? 0x2A1410u : 0xE8A83Au));
                    break;
                }
                case 2:
                    foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (1, -1), (2, -1) }) c.Set(x + dx, y + dy, Hex(new[] { 0xC8421Eu, 0xE89A2Eu, 0xF0C04Au, 0x9A3418u }[rng.Next(4)]));
                    break;
                default:
                    if (i % 3 == 0) for (int k = 0; k < 6; k++) c.Set(x + (k == 3 ? 1 : 0), y - k, Hex(0x6A5238));
                    break;
            }
        }
        // Two toadstools on the right, whenever there's no snow.
        if (season == 3) return;
        foreach (var (mx, my, s) in new[] { (163, 184, 1f), (171, 187, 0.7f) })
        {
            for (int y = 0; y < 5 * s + 1; y++) for (int x = -1; x <= 1; x++) c.Set(mx + x, my - y, x > 0 ? Hex(0xCDB694) : Hex(0xF6EBD0));
            for (int y = 0; y < 5 * s; y++)
            {
                int half = (int)MathF.Round(5.6f * s * MathF.Sqrt(1 - MathF.Pow(y / (5f * s), 2)));
                for (int x = -half; x <= half; x++) c.Set(mx + x, my - (int)(5 * s) - y, y == 0 ? Hex(0x6E1414) : (x + 2 + y * 2) % 5 == 0 && y % 2 == 1 ? Hex(0xFFF4E0) : x < 0 && y > 1 ? Hex(0xE8543A) : Hex(0xC22E26));
            }
        }
    }

    // ───────────────────────── The discs the perks are carved on ─────────────────────────

    public const int DiscCell = 35;
    public const int Learned = 0, Ready = 1, Asleep = 2, Chosen = 3;

    /// <summary>
    /// The discs: learned, ready to be learned, and not yet, and the ring of gold round the chosen one. Above for the
    /// steps of a path, below, bigger and in a golden rim, for the last of it.
    /// </summary>
    public static Canvas Discs()
    {
        var c = new Canvas(DiscCell * 4, DiscCell * 2);
        const int m = DiscCell / 2;
        for (int big = 0; big < 2; big++)
        {
            int r = big == 1 ? 12 : 11, cy = big * DiscCell + m;
            for (int kind = 0; kind < 3; kind++)
            {
                var one = new Canvas(DiscCell, DiscCell);
                if (kind == Asleep) Cut(one, m, m, r, 4, 880 + big, 0.17f, Grey, Grey, GreyBark, 0.02f);
                else Cut(one, m, m, r, 5, 880 + big, 0.17f, Sap, Heart, Bark, kind == Learned ? 0.02f : 0.06f);
                one.Outline(kind == Asleep ? Hex(0x5A4C3C) : Line);
                if (big == 1)
                    for (int y = -m; y <= m; y++)
                        for (int x = -m; x <= m; x++)
                        {
                            float d = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x);
                            if (MathF.Abs(d - 13.9f) > 1.5f) continue;
                            float lit = -(MathF.Cos(a) * 0.55f + MathF.Sin(a) * 0.83f), tone = 0.50f + 0.30f * lit - (d - 13.9f) * 0.12f;
                            // Eight studs round it.
                            if (MathF.Abs(MathF.IEEERemainder(a, MathF.Tau / 8)) < 0.12f) tone += 0.24f;
                            one.Set(m + x, m + y, MathF.Abs(d - 13.9f) > 1.05f ? (kind == Asleep ? Hex(0x5A4C3C) : Hex(0x3A2208)) : kind == Asleep ? Of(Grey, tone) : Of(Brass, tone));
                        }
                c.Blit(one, kind * DiscCell, big * DiscCell);
            }
            float ring = big == 1 ? 15.6f : 13.4f;
            for (int y = -m; y <= m; y++)
                for (int x = -m; x <= m; x++)
                {
                    float d = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x), off = MathF.Abs(d - ring);
                    if (off > 1.7f) continue;
                    // Twisted like a cord of gold.
                    float twist = MathF.Sin(a * 22 + (d - ring) * 1.6f);
                    c.Set(3 * DiscCell + m + x, cy + y, off > 1.05f ? Hex(0x4A1E08) : twist > -0.1f ? Hex(0xFFE98E) : Hex(0xD88A22));
                }
        }
        return c;
    }

    // ───────────────────────── What hangs and stands about on the page ─────────────────────────

    public const int TagW = 29, TagH = 21, TagKinds = 3;

    /// <summary>The wooden tags the branches of the tree are written on: three to choose from, and beside each what it looks like when it's the chosen one.</summary>
    public static Canvas Tags()
    {
        var c = new Canvas(TagW * 2, TagH * TagKinds);
        for (int kind = 0; kind < TagKinds; kind++)
            for (int on = 0; on < 2; on++)
            {
                var one = new Canvas(TagW, TagH);
                var ramp = on == 1 ? Sap : Oak;
                int seed = 910 + kind * 7;
                for (int y = 1; y < TagH - 1; y++)
                    for (int x = 1; x < TagW - 1; x++)
                    {
                        // Its corners are cut off, the upper ones more.
                        int ex = Math.Min(x - 1, TagW - 2 - x), ey = Math.Min(y - 1, TagH - 2 - y);
                        if (ex + ey < (y < TagH / 2 ? 4 : 2)) continue;
                        float tone = (on == 1 ? 0.74f : 0.52f) + (N.F(x / 11f + 40, y / 1.6f, seed, 3) - 0.5f) * (on == 1 ? 0.30f : 0.36f) - (y - TagH / 2f) * 0.008f;
                        if (ey == 0 || ex + ey < (y < TagH / 2 ? 5 : 3)) tone += y < TagH / 2 ? 0.20f : -0.20f;
                        else if (ex == 0) tone += x < TagW / 2 ? 0.12f : -0.14f;
                        one.Set(x, y, Of(ramp, tone + Dot(x, y) * 0.05f));
                    }
                one.Outline(Line);
                // The hole its string goes through.
                for (int x = -1; x <= 1; x++) one.Set(TagW / 2 + x, 2, Hex(0x1C0E08));
                c.Blit(one, on * TagW, kind * TagH);
            }
        return c;
    }

    public const int SignW = 82, SignH = 40, SignName = 10, SignCount = 26;

    /// <summary>A sign in the grass beside the trunk: a board for a name, and a smaller one under it.</summary>
    public static Canvas Sign(int season)
    {
        var c = new Canvas(SignW, SignH);
        void Board(int x0, int y0, int x1, int y1, int seed)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    // Its ends are broken off, not sawn.
                    int ragged = (int)(N.H(y / 2, x < SignW / 2 ? 1 : 2, seed) * 2.6f);
                    if (x < x0 + ragged || x > x1 - ragged) continue;
                    float tone = 0.50f + (N.F(x / 15f + 10, y / 1.7f, seed, 3) - 0.5f) * 0.40f + (y == y0 ? 0.24f : y == y1 ? -0.22f : 0) + (N.V(x / 9f, y / 3f, seed + 2) > 0.80f ? -0.12f : 0);
                    c.Set(x, y, Of(Oak, tone + Dot(x, y) * 0.05f));
                }
        }
        for (int y = 1; y < SignH - 2; y++)
            for (int x = -2; x <= 2; x++) c.Set(SignW / 2 + x, y, Of(Bark, 0.46f - x * 0.08f + (N.V(x * 1.3f + 9, y / 5f, 921) - 0.5f) * 0.4f));
        Board(1, 3, SignW - 2, 18, 922);
        Board(14, 21, SignW - 15, 31, 925);
        c.Outline(Line);
        foreach (var (x, y) in new[] { (SignW / 2 - 4, 5), (SignW / 2 + 4, 16), (SignW / 2, 23) })
        {
            c.Set(x, y, Of(Rucksack.Iron, 0.85f));
            c.Set(x + 1, y + 1, Of(Rucksack.Iron, 0.1f));
        }
        if (season == 3)
            foreach (int row in new[] { 3, 21 })
                for (int x = row == 3 ? 3 : 16; x < SignW - (row == 3 ? 3 : 16); x++)
                {
                    int deep = 1 + (N.V(x / 4f, row, 931) > 0.45f ? 1 : 0);
                    for (int k = -1; k < deep; k++) c.Set(x, row + k, Of(Snow, 0.94f - k * 0.2f));
                }
        // The grass at its foot.
        var grass = season switch { 2 => Steps(0x4A3414, 0x86621E, 0xBE9436, 0xE8CC70), 3 => Snow, _ => Steps(0x1E4A22, 0x3E7E30, 0x76B244, 0xB8DE70) };
        for (int i = 0; i < 9; i++)
        {
            float x = SignW / 2 - 7 + i * 1.8f, h = 4 + 4 * N.H(i, 1, 933), bend = (N.H(i, 2, 933) - 0.5f) * 4;
            for (float s = 0; s <= h; s += 0.6f) c.Set((int)MathF.Round(x + bend * s * s / (h * h)), (int)MathF.Round(SignH - 1 - (season == 3 ? s * 0.4f : s)), Of(grass, 0.40f + 0.35f * s / h + 0.2f * N.H(i, 3, 933)));
        }
        return c;
    }

    /// <summary>An acorn for every point there is to plant.</summary>
    public static Canvas Acorn()
    {
        var c = new Canvas(11, 13);
        c.Ascii(new[]
        {
            ".....s.....",
            "....ss.....",
            "...CCccc...",
            "..CcCcCcc..",
            ".CcCcCcCcd.",
            ".ddcdcdcdd.",
            "..NNnnnnm..",
            "..NLnnnnm..",
            "..NLnnnnm..",
            "...NnnnmM..",
            "....nnm....",
            ".....m.....",
        }, new Dictionary<char, Color>
        {
            ['s'] = Hex(0x7A5230), ['C'] = Hex(0xC89A5C), ['c'] = Hex(0x9A6C38), ['d'] = Hex(0x6A4422),
            ['N'] = Hex(0xF0C878), ['L'] = Hex(0xFFF0C0), ['n'] = Hex(0xCE9440), ['m'] = Hex(0x9A6224), ['M'] = Hex(0x9A6224),
        }, 0, 1);
        c.Outline(Line);
        return c;
    }

    public const int StepW = 11, StepH = 10;

    /// <summary>A small leaf for each step of a path: taken, the next one, and not yet.</summary>
    public static Canvas StepLeaves()
    {
        var c = new Canvas(StepW * 3, StepH);
        var ramps = new[] { Greens[0][0], Steps(0x8A5A14, 0xD8962A, 0xF8CC5A, 0xFFF0B0), Steps(0xA08A64, 0xC4AE84, 0xDCC9A0, 0xEBDCB8) };
        for (int k = 0; k < 3; k++)
        {
            var one = new Canvas(StepW, StepH);
            one.Blit(Leaf(-0.62f, 8.4f, 2.6f, ramps[k], false), 1 - LeafCell / 2, StepH - 3 - LeafCell / 2);
            c.Blit(one, k * StepW, 0);
        }
        return c;
    }

    // ───────────────────────── To look at them ─────────────────────────

    /// <summary>Highmeadow --growthart OUT.png: all of it on one sheet, to look at while working on it.</summary>
    public static int Proof(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "growth.png";
        var pics = new List<Canvas>();
        foreach (int level in new[] { 1, 3, 8, 23, 47, 100 })
        {
            int r = SliceSize(270, level);
            var s = Slice(r, level, pics.Count / 2 % 4);
            Over(s, Brand(r, level, pics.Count / 2 % 2 == 1));
            pics.Add(s);
            pics.Add(SliceEdge(r));
        }
        pics.Add(Slice(33, 12, 3));
        pics.Add(Slice(33, 12, 0, back: true));
        pics.Add(Lanterns());
        pics.Add(Discs());
        pics.Add(Blossoms());
        pics.Add(Medal(false));
        pics.Add(Medal(true));
        pics.Add(Tags());
        pics.Add(Sign(0));
        pics.Add(Sign(3));
        pics.Add(Acorn());
        pics.Add(StepLeaves());
        for (int s = 0; s < 4; s++) pics.Add(Blooms(s));
        var pulse = Pulse(26, 8);
        var dark = new Canvas(pulse.W, pulse.H);
        for (int i = 0; i < dark.Px.Length; i++) dark.Px[i] = Hex(0x3A2414);
        Over(dark, pulse);
        pics.Add(dark);
        for (int s = 0; s < 4; s++)
        {
            var all = Leaves(s);
            var part = new Canvas(LeafCell * 16, LeafCell * 3);
            for (int y = 0; y < part.H; y++) for (int x = 0; x < part.W; x++) part.Set(x, y, all.Get(x + LeafCell * 48, y));
            pics.Add(part);
        }
        for (int s = 0; s < 4; s++)
        {
            var page = new Canvas(TreeW, TreeH);
            for (int i = 0; i < page.Px.Length; i++) page.Px[i] = Hex(0xF4E6C4);
            Over(page, Tree(s));
            pics.Add(page);
        }
        int width = 980, px = 6, py = 6, row = 0;
        var o = new Canvas(width, 1200);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(0x5A7A4A);
        foreach (var p in pics)
        {
            if (px + p.W > width) { px = 6; py += row + 6; row = 0; }
            Over(o, p, px, py);
            px += p.W + 6;
            row = Math.Max(row, p.H);
        }
        Scenery.Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }

    static void Over(Canvas to, Canvas pic, int ox = 0, int oy = 0)
    {
        for (int y = 0; y < pic.H; y++)
            for (int x = 0; x < pic.W; x++)
            {
                var c = pic.Get(x, y);
                if (c.A > 0 && to.In(ox + x, oy + y)) to.Set(ox + x, oy + y, Color.Lerp(to.Get(ox + x, oy + y), new Color(c.R, c.G, c.B), c.A / 255f));
            }
    }
}
