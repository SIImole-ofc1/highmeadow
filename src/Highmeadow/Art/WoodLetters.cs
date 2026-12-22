using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;
using V2 = System.Numerics.Vector2;

namespace Highmeadow.Art;

/// <summary>
/// The game's name for the title: every letter sawn out of a thick plank, its edges cut slanting so that they catch the
/// light, and the meadow growing on it (snow lies on it in winter, leaves in autumn). The dot of the i is a flower of
/// the season that grows out of it. Each is a picture of its own, to hang on its two ropes. Safe on any thread.
/// </summary>
public static class WoodLetters
{
    public const string Text = "Highmeadow";

    /// <summary>One letter: its picture, where the middle of its foot is in it, where its ropes are tied, and how wide it is without what grows on it.</summary>
    public sealed record Letter(Canvas Pic, V2 Foot, V2 Left, V2 Right, float Wide, float High);

    // ───────────────────────── Their shapes ─────────────────────────

    // In a measure where capitals are 100 high and small letters 70. Every function says how far outside a shape a spot is.

    static float Box(V2 p, float cx, float cy, float hw, float hh, float round = 3)
    {
        float x = MathF.Abs(p.X - cx) - hw + round, y = MathF.Abs(p.Y - cy) - hh + round;
        return new V2(MathF.Max(x, 0), MathF.Max(y, 0)).Length() + MathF.Min(MathF.Max(x, y), 0) - round;
    }

    static float Oval(V2 p, float cx, float cy, float rx, float ry)
    {
        var q = new V2(p.X - cx, p.Y - cy);
        float f = new V2(q.X / rx, q.Y / ry).Length();
        if (f < 0.001f) return -MathF.Min(rx, ry);
        return f * (f - 1) / new V2(q.X / (rx * rx), q.Y / (ry * ry)).Length();
    }

    /// <summary>A round with a round hole in it, which needn't be in its middle.</summary>
    static float Ring(V2 p, float cx, float cy, float rx, float ry, float hx, float hy, float hrx, float hry) => MathF.Max(Oval(p, cx, cy, rx, ry), -Oval(p, hx, hy, hrx, hry));

    /// <summary>A slanting stroke, cut off level at its foot and its top.</summary>
    static float Slant(V2 p, float x0, float y0, float x1, float y1, float hw)
    {
        var d = V2.Normalize(new V2(x1 - x0, y1 - y0));
        float across = MathF.Abs((p.X - x0) * d.Y - (p.Y - y0) * d.X) - hw;
        return MathF.Max(across, MathF.Max(p.Y - MathF.Max(y0, y1), MathF.Min(y0, y1) - p.Y));
    }

    /// <summary>Two shapes grown together, the corner between them a little filled.</summary>
    static float Join(float a, float b, float k = 4)
    {
        float h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0, 1);
        return b + (a - b) * h - k * h * (1 - h);
    }

    static float All(params float[] d)
    {
        float r = d[0];
        for (int i = 1; i < d.Length; i++) r = Join(r, d[i]);
        return r;
    }

    const float Stem = 13.5f, Foot = 5.5f;

    static (float Wide, Func<V2, float> Shape) ShapeOf(char c) => c switch
    {
        'H' => (106, p => All(
            Box(p, 24, 50, 14.5f, 50), Box(p, 82, 50, 14.5f, 50), Box(p, 53, 51, 30, 7.5f),
            Box(p, 24, Foot, 24, Foot), Box(p, 24, 100 - Foot, 24, Foot), Box(p, 82, Foot, 24, Foot), Box(p, 82, 100 - Foot, 24, Foot))),
        'i' => (46, p => All(Box(p, 24, 35, Stem, 35), Box(p, 24, Foot, 22, Foot), Box(p, 15, 70 - Foot, 15, Foot))),
        'g' => (82, p => All(
            Ring(p, 36, 37, 36, 34, 37, 37, 14.5f, 21), Box(p, 60, 30, Stem - 1, 40), Box(p, 68, 70 - Foot, 14, Foot),
            MathF.Max(Ring(p, 38, -6, 35.5f, 24, 34, 0, 15, 12), p.Y + 5), Oval(p, 11, -9, 9.5f, 9.5f))),
        'h' => (98, p => All(
            Box(p, 24, 52, Stem, 52), Box(p, 24, Foot, 22, Foot), Box(p, 15, 104 - Foot, 15, Foot),
            MathF.Max(Ring(p, 52, 40, 36.5f, 32, 47, 37, 13, 19), 40 - p.Y), Box(p, 75, 21, Stem, 21), Box(p, 75, Foot, 22, Foot))),
        'm' => (146, p => All(
            Box(p, 24, 35, Stem, 35), Box(p, 24, Foot, 21, Foot), Box(p, 15, 70 - Foot, 15, Foot),
            MathF.Max(Ring(p, 51, 40, 35.5f, 32, 47, 37, 12, 19), 40 - p.Y), Box(p, 73, 21, Stem, 21), Box(p, 73, Foot, 20, Foot),
            MathF.Max(Ring(p, 100, 40, 35.5f, 32, 96, 37, 12, 19), 40 - p.Y), Box(p, 122, 21, Stem, 21), Box(p, 122, Foot, 21, Foot))),
        'e' => (74, p => All(
            MathF.Max(Ring(p, 36, 35, 36, 36.5f, 38, 35, 15, 23), -Box(p, 62, 23, 30, 6.5f, 2)), MathF.Max(Box(p, 38, 36.5f, 32, 6.5f, 2), Oval(p, 36, 35, 36, 36.5f)))),
        'a' => (84, p => All(
            Ring(p, 30, 22, 30, 24, 33, 21.5f, 12, 12), Box(p, 57, 24, Stem - 1, 24), Box(p, 68, Foot, 16, Foot),
            MathF.Max(Ring(p, 37, 45, 32.5f, 26.5f, 32, 41, 13.5f, 16), 44 - p.Y), Oval(p, 12, 50, 10.5f, 10.5f))),
        'd' => (90, p => All(
            Ring(p, 36, 35, 36, 36.5f, 38, 35, 14.5f, 23), Box(p, 62, 52, Stem - 0.5f, 52), Box(p, 54, 104 - Foot, 14, Foot), Box(p, 73, Foot, 17, Foot))),
        'o' => (78, p => Ring(p, 39, 35, 39, 37, 39, 35, 16.5f, 24)),
        'w' => (124, p => All(
            Slant(p, 17, 70, 40, 0, 12.5f), Slant(p, 40, 0, 62, 62, 9), Slant(p, 62, 62, 84, 0, 12.5f), Slant(p, 84, 0, 107, 70, 9),
            Box(p, 19, 70 - Foot, 19, Foot), Box(p, 106, 70 - Foot, 17, Foot))),
        _ => throw new ArgumentOutOfRangeException(nameof(c)),
    };

    /// <summary>How wide the whole name is, in pixels, at so many pixels to a measure.</summary>
    public static float Measure(float scale, float gap) => Text.Sum(c => ShapeOf(c).Wide) * scale + gap * (Text.Length - 1);

    // ───────────────────────── Painting them ─────────────────────────

    static readonly Color[] Face = Steps(0x6A3A14, 0xA4622A, 0xD8963E, 0xF2C46A, 0xFFE6A6, 0xFFF8DC), Side = Steps(0x1E0E0A, 0x3E2012, 0x643818, 0x8E5826);
    static readonly Color[] Moss = Steps(0x1C3414, 0x35601F, 0x5C9030, 0x92C048, 0xCCE878), Straw = Steps(0x4A3010, 0x86601E, 0xC09234, 0xE8C860, 0xFFEEA0);

    public static Letter[] Paint(float scale, int season) => Enumerable.Range(0, Text.Length).AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(i => One(Text[i], i, scale, season)).ToArray();

    static Letter One(char ch, int index, float scale, int season)
    {
        var (wide, shape) = ShapeOf(ch);
        bool tail = ch == 'g';
        float high = ch is 'H' ? 100 : ch is 'h' or 'd' ? 104 : 70;
        int side = 8, over = (int)(MathF.Max(12, 15 * scale / 0.37f)) + (ch == 'i' ? (int)(26 * scale) : 0), deep = Math.Max(4, (int)MathF.Round(16 * scale));
        int w = (int)MathF.Ceiling(wide * scale) + side * 2, h = (int)MathF.Ceiling((high + (tail ? 32 : 0)) * scale) + over + deep + 12;
        float bx = side, by = over + high * scale;     // where its corner on the line is
        var c = new Canvas(w, h);
        V2 At(float x, float y) => new((x - bx) / scale, (by - y) / scale);
        float D(float x, float y) => shape(At(x, y)) * scale;
        bool In(int x, int y) => D(x + 0.5f, y + 0.5f) < 0;
        var inside = new bool[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) inside[y * w + x] = In(x, y);
        bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && inside[y * w + x];

        // The thickness of the plank, seen from a little below.
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (On(x, y)) continue;
                int k = 0;
                while (++k <= deep && !On(x, y - k)) { }
                if (k > deep) continue;
                float t = 0.92f - 0.62f * k / deep + (N.V(x / 1.7f, y / 14f, 31 + index) - 0.5f) * 0.34f;
                c.Set(x, y, Of(Side, t + Dot(x, y) * 0.10f));
            }
        // Its face, with the slanting edges.
        float bevel = MathF.Max(2, 7.5f * scale);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!On(x, y)) continue;
                float d = D(x + 0.5f, y + 0.5f), e = -d;
                var n = new V2(D(x + 1.5f, y + 0.5f) - D(x - 0.5f, y + 0.5f), D(x + 0.5f, y + 1.5f) - D(x + 0.5f, y - 0.5f));
                if (n.LengthSquared() > 0.0001f) n = V2.Normalize(n);
                float light = n.X * -0.52f + n.Y * -0.85f;
                float up = (by - y) / (high * scale);
                float grain = N.F(x / 21f + index * 9, y / 1.5f, 41 + index, 3) - 0.5f;
                // A knot that the grain runs round, in some of them.
                float kx = side + wide * scale * (0.2f + 0.6f * N.H(index, 1, 5)), ky = by - high * scale * (0.2f + 0.6f * N.H(index, 2, 5)), kd = MathF.Sqrt((x - kx) * (x - kx) * 0.22f + (y - ky) * (y - ky));
                if (kd < 5) grain = MathF.Sin(kd * 2.5f) * 0.24f - (kd < 1.2f ? 0.3f : 0);
                float tone = 0.50f + 0.34f * Math.Clamp(up, 0, 1) + grain * 0.34f + (N.V(x / 16f, y / 12f, 47) - 0.5f) * 0.10f;
                if (e < bevel) tone = 0.60f + light * 0.40f + (up - 0.5f) * 0.14f + grain * 0.14f;
                else if (e < bevel + 1) tone += light > 0 ? -0.16f : 0.12f;       // the line where the slant ends
                // A crack from its edge.
                if (N.H(index, 3, 5) < 0.6f && MathF.Abs(y - (by - high * scale * 0.34f) - (N.V(x / 5f, 2, 51 + index) - 0.5f) * 5) < 0.6f && e < 9 * scale / 0.37f && N.V(x / 9f, 3, 52 + index) > 0.42f) tone = 0.10f;
                c.Set(x, y, Of(Face, tone + Dot(x, y) * 0.06f));
            }
        Round(c, Hex(0x2A130B), scale > 0.33f ? 2 : 1);

        var rng = new Random(900 + index * 17 + season);
        if (season == 3) Snow(c, On, rng, scale, deep, index);
        else Meadow(c, On, rng, scale, season, index);
        if (ch == 'i') Dotted(c, bx + 24 * scale, by - 70 * scale, scale, season);

        // Its ropes are tied to the top of it, left and right of its middle.
        float middle = bx + wide * scale / 2, reach = ch == 'i' ? 11 * scale : wide * scale * (ch is 'o' or 'e' ? 0.24f : 0.33f);
        if (ch == 'd') middle += 5 * scale;
        V2 Hook(float x)
        {
            int px = Math.Clamp((int)x, 0, w - 1);
            for (int y = 0; y < h; y++) if (On(px, y)) return new V2(px + 0.5f, y + 1.5f);
            return new V2(px, by - high * scale);
        }
        return new Letter(c, new V2(bx + wide * scale / 2, by), Hook(middle - reach), Hook(middle + reach), wide * scale, high * scale);
    }

    /// <summary>A dark line round everything, so that it's read against any sky.</summary>
    static void Round(Canvas c, Color line, int thick)
    {
        for (int k = 0; k < thick; k++)
        {
            var was = (Color[])c.Px.Clone();
            bool Has(int x, int y) => x >= 0 && y >= 0 && x < c.W && y < c.H && was[y * c.W + x].A > 0;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (!Has(x, y) && (Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1) || (k == 0 && (Has(x - 1, y - 1) || Has(x + 1, y - 1) || Has(x - 1, y + 1) || Has(x + 1, y + 1))))) c.Px[y * c.W + x] = line;
        }
    }

    /// <summary>Grass along everything that faces up, and small flowers in it; in autumn it's dry, and leaves lie on it.</summary>
    static void Meadow(Canvas c, Func<int, int, bool> on, Random rng, float scale, int season, int index)
    {
        float s = MathF.Max(0.75f, scale / 0.37f);
        var blades = season == 2 ? Straw : Moss;
        uint[] petals = season switch { 0 => new[] { 0xFFFFFFu, 0xFFE060u, 0xF7A8C4u, 0x9CC0FFu }, 1 => new[] { 0xF04A3Au, 0xFFFFFFu, 0x6C8CFFu, 0xFFC93Cu }, _ => new[] { 0xF08A30u, 0xC05AA0u, 0xFFD060u } };
        for (int x = 1; x < c.W - 1; x++)
        {
            int highest = -1;
            for (int y = 1; y < c.H; y++)
            {
                if (!on(x, y) || on(x, y - 1)) continue;
                // The upper edges of the letter's own holes get only a little.
                bool top = highest < 0;
                if (top) highest = y;
                float thick = N.F(x / 13f, y / 30f, 61 + index, 3);
                if (!top) thick -= 0.24f;
                float level = MathF.Abs(Edge(on, x - 2, y) - Edge(on, x + 2, y));
                if (level > 3) thick -= 0.14f;
                if (thick < 0.36f) continue;
                // A cushion of moss on the edge, with blades standing up out of it.
                int over = (int)MathF.Round((1.2f + 3.4f * (thick - 0.36f)) * s), blade = (int)MathF.Round((1 + 7 * (thick - 0.33f) + 3.5f * (float)rng.NextDouble()) * s);
                for (int q = 0; q < over; q++) c.Set(x, y + 1 - over + q + 1, Of(blades, 0.62f - q * 0.16f + (N.H(x, q, 63) - 0.5f) * 0.3f));
                if (N.V(x / 3f, 5, 64) > 0.4f) c.Set(x, y + 2, Of(blades, 0.22f));
                if (rng.NextDouble() < 0.66)
                {
                    int lean = rng.Next(3) - 1;
                    for (int q = 0; q < blade; q++) c.Set(x + (q > blade / 2 ? lean : 0), y - over - q + 1, Of(blades, 0.36f + 0.60f * q / blade));
                }
                if (top && rng.NextDouble() < 0.10 && thick > 0.44f)
                {
                    uint petal = petals[rng.Next(petals.Length)];
                    int fx = x, fy = y - over - blade - 1;
                    for (int q = fy; q < y - over + 1; q++) c.Set(fx, q, Of(blades, 0.45f));
                    foreach (var (dx, dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) }) c.Set(fx + dx, fy + dy, Hex(petal).Mul(dy > 0 ? 0.8f : 1));
                    c.Set(fx, fy, petal == 0xFFE060u || petal == 0xFFC93Cu || petal == 0xFFD060u ? Hex(0xC8762A) : Hex(0xFFD84A));
                }
                else if (season == 2 && top && rng.NextDouble() < 0.085) Signpost.Leaf(c, x, y - over, rng);
            }
        }
        // Here and there something trails down over the face.
        if (season == 2 || rng.NextDouble() < 0.35) return;
        int tx = rng.Next(c.W / 4, c.W * 3 / 4);
        for (int y = 0; y < c.H; y++)
        {
            if (!on(tx, y)) continue;
            float x = tx;
            int len = (int)((12 + rng.Next(12)) * s);
            for (int q = 0; q < len; q++)
            {
                x += (N.V(q / 4f, 1, 71 + index) - 0.5f) * 0.9f;
                if (!on((int)x, y + q)) continue;
                c.Set((int)x, y + q, Of(Moss, 0.16f));
                if (q % 3 != 1) continue;
                int way = q % 2 == 0 ? 1 : -1;
                float t = 0.72f - 0.3f * q / len;
                c.Set((int)x + way, y + q, Of(Moss, t));
                c.Set((int)x + way * 2, y + q, Of(Moss, t - 0.12f));
                c.Set((int)x + way, y + q + 1, Of(Moss, t - 0.24f));
            }
            break;
        }
    }

    /// <summary>Where the letter begins near a spot of its edge, looking up and down from there.</summary>
    static int Edge(Func<int, int, bool> on, int x, int y)
    {
        for (int d = 0; d < 9; d++)
        {
            if (on(x, y + d) && !on(x, y + d - 1)) return y + d;
            if (on(x, y - d) && !on(x, y - d - 1)) return y - d;
        }
        return y + 9;
    }

    /// <summary>Snow lying on everything that faces up, blown a little to one side, and icicles under it.</summary>
    static void Snow(Canvas c, Func<int, int, bool> on, Random rng, float scale, int deep, int index)
    {
        float s = MathF.Max(0.75f, scale / 0.37f);
        for (int x = 0; x < c.W; x++)
        {
            bool first = true;
            for (int y = 1; y < c.H; y++)
            {
                if (!on(x, y) || on(x, y - 1)) continue;
                float slope = MathF.Abs(Edge(on, x - 2, y) - Edge(on, x + 2, y));
                float ends = MathF.Min(1, 0.4f + 0.2f * MathF.Min(Run(on, x, y, -1), Run(on, x, y, 1)));
                float high = (first ? 5.4f : 2.6f) * (0.55f + 0.8f * N.F(x / 12f, y / 40f, 81 + index, 2)) * ends * MathF.Max(0.25f, 1 - slope / 9) * s;
                float hang = (0.5f + 2.2f * N.V(x / 5f, y / 9f, 82 + index)) * s;
                first = false;
                for (int q = (int)MathF.Floor(y - high); q <= y + hang; q++)
                {
                    float t = (q - (y - high)) / MathF.Max(1, high + hang);
                    c.Set(x, q, Hex(q > y + hang - 1.1f ? 0x94AEDAu : t < 0.24f ? 0xFFFFFFu : (N.V(x / 6f, q / 4f, 83) + Dot(x, q) * 0.3f) > 0.62f ? 0xD6E4F8u : 0xEEF5FEu));
                }
            }
        }
        for (int i = 0; i < c.W / 5; i++)
        {
            int x = rng.Next(4, c.W - 4);
            for (int y = c.H - 12; y > 4; y--)
            {
                if (!on(x, y)) continue;
                int from = y + deep + 2, len = (int)((2 + rng.Next(6)) * s);
                if (c.Has(x, from + 1)) break;
                for (int q = 0; q < len; q++)
                {
                    c.Set(x, from + q, Hex(q < len / 2 ? 0xCFE4F8u : 0xF6FCFFu));
                    if (q < len / 2) c.Set(x + 1, from + q, Hex(0x9CBEE4));
                }
                break;
            }
        }
    }

    /// <summary>How far the edge goes on to one side before it falls away.</summary>
    static int Run(Func<int, int, bool> on, int x, int y, int way)
    {
        for (int d = 1; d < 5; d++) if (!on(x + way * d, y + 1) && !on(x + way * d, y) && !on(x + way * d, y - 1) && !on(x + way * d, y + 2)) return d - 1;
        return 5;
    }

    /// <summary>The dot of the i: something of the season on a short stalk (a daisy, a sunflower, a pumpkin), or a snowball.</summary>
    static void Dotted(Canvas c, float x, float foot, float scale, int season)
    {
        float r = MathF.Max(5, 17 * scale), cy = foot - 21 * scale;
        if (season != 3) for (int y = (int)cy; y < foot + 1; y++) for (int q = -1; q <= 1; q++) c.Set((int)x + q, y, q is -1 or 1 ? Hex(0x1C3414) : Of(Moss, 0.62f));
        for (int y = (int)(cy - r - 3); y <= cy + r + 3; y++)
            for (int px = (int)(x - r - 4); px <= x + r + 4; px++)
            {
                float dx = (px + 0.5f - x) / r, dy = (y + 0.5f - cy) / r, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx), lit = -dx * 0.5f - dy * 0.8f;
                switch (season)
                {
                    case 0 or 1:
                    {
                        // Petals round a heart; a sunflower has more of them, and a bigger heart.
                        int n = season == 0 ? 9 : 14;
                        float leaf = 0.5f + 0.5f * MathF.Cos(a * n), rim = 0.74f + 0.32f * MathF.Pow(leaf, 0.6f), heart = season == 0 ? 0.36f : 0.50f;
                        if (d > rim + 0.13f) break;
                        if (d > rim) { c.Set(px, y, Hex(0x3A1C10)); break; }
                        if (d < heart) { c.Set(px, y, season == 0 ? Hex(0xFFC93C).Mul(1.02f + lit * 0.3f) : Hex(0x7A421C).Mul(1 + lit * 0.5f + (N.H(px, y, 5) - 0.5f) * 0.6f)); break; }
                        float t = 0.55f + leaf * 0.3f + lit * 0.22f + (d - heart) * 0.2f;
                        c.Set(px, y, season == 0 ? Hex(0xB9A8CE).Mix(Hex(0xFFFFFF), Math.Clamp(t * 1.15f, 0, 1)) : Hex(0xC86A12).Mix(Hex(0xFFE05A), Math.Clamp(t, 0, 1)));
                        break;
                    }
                    case 2:
                    {
                        // A pumpkin: ribs that run from its stalk.
                        float px1 = dx / 1.08f, py1 = (dy - 0.06f) / 0.88f, q = MathF.Sqrt(px1 * px1 + py1 * py1);
                        if (dy < -0.72f && MathF.Abs(dx - 0.05f + (dy + 0.72f) * 0.4f) < 0.17f && dy > -1.22f) { c.Set(px, y, Hex(dx < 0 ? 0x7C9A3Au : 0x4C6A24u)); break; }
                        if (q > 1.10f) break;
                        if (q > 0.98f) { c.Set(px, y, Hex(0x3A160C)); break; }
                        float rib = MathF.Abs(MathF.Sin(MathF.Asin(Math.Clamp(px1 / MathF.Sqrt(MathF.Max(0.05f, 1 - py1 * py1)), -1, 1)) * 3));
                        c.Set(px, y, Of(Pumpkin, 0.40f + 0.30f * rib + lit * 0.36f + Dot(px, y) * 0.08f));
                        break;
                    }
                    default:
                    {
                        // A snowball, pressed by hand: not quite round.
                        float q = d * (1 + 0.05f * MathF.Sin(a * 3 + 1));
                        if (q > 1.10f) break;
                        if (q > 0.96f) { c.Set(px, y, Hex(0x2A3C64)); break; }
                        float t = 0.66f + lit * 0.52f + (N.H(px, y, 5) - 0.5f) * 0.10f + Dot(px, y) * 0.14f;
                        c.Set(px, y, Hex(t > 0.72f ? 0xFFFFFFu : t > 0.48f ? 0xE6F0FCu : t > 0.26f ? 0xC2D6F0u : 0x94B0DAu));
                        break;
                    }
                }
            }
        if (season is 0 or 1)
            // A leaf on the stalk.
            for (int q = 1; q < 6 * scale / 0.37f; q++) { c.Set((int)x + 1 + q, (int)(foot - 3 * scale / 0.37f - q * 0.5f), Of(Moss, 0.8f)); c.Set((int)x + 1 + q, (int)(foot - 3 * scale / 0.37f - q * 0.5f) + 1, Of(Moss, 0.4f)); }
    }

    static readonly Color[] Pumpkin = Steps(0x6A2208, 0xB04A10, 0xE67A1E, 0xFCA83C, 0xFFDC84);
}
