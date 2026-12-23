using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What's to be seen when the last heart is gone: a heart of red cloth, stuffed and sewn, that tears in two and is mended
/// with a needle and golden thread; and brambles that grow in from the corners, with roses on them that open when it's
/// whole again. All of it is painted on canvases, on any thread.
/// </summary>
public static class DeathArt
{
    static readonly Color[]
        Cloth = Steps(0x24050E, 0x560E1C, 0x92192A, 0xC4323C, 0xE4605C, 0xFFA894),
        Fluff = Steps(0x8A7056, 0xCDB690, 0xEFE0C2, 0xFFFBEC),
        Bark = Steps(0x0A0509, 0x1E0F16, 0x3A2126, 0x5E3C38, 0x8C6654, 0xC6A284),
        Steel = Steps(0x2A2E3A, 0x646E7E, 0xA8B4C0, 0xE8F0F4, 0xFFFFFF);

    // ───────────────────────── The heart ─────────────────────────

    /// <summary>Half as wide as the heart is, on a view this high.</summary>
    public static int HeartSize(int viewH) => (int)MathF.Round(33 * Math.Clamp(viewH / 270f, 1, 1.5f));
    /// <summary>Its pictures are squares of this size, side by side, with the heart in the middle: the left half, the right half, the whole, and its shape in white.</summary>
    public static int HeartCell(int r) => r * 2 + 15;

    static Vector2[] Shape(int r)
    {
        var p = new Vector2[120];
        for (int i = 0; i < p.Length; i++)
        {
            float t = i * MathF.Tau / p.Length, s = MathF.Sin(t);
            p[i] = new Vector2(16 * s * s * s, -(13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t)) - 2.4f) * (r / 16f);
        }
        return p;
    }

    /// <summary>How far inside the shape a spot is; less than nothing outside it.</summary>
    static float Inside(Vector2[] shape, float x, float y)
    {
        float best = 1e9f;
        bool inside = false;
        for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
        {
            Vector2 a = shape[j], b = shape[i], d = b - a;
            if (a.Y > y != b.Y > y && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
            float t = Math.Clamp(((x - a.X) * d.X + (y - a.Y) * d.Y) / Math.Max(1e-6f, d.LengthSquared()), 0, 1), ex = a.X + d.X * t - x, ey = a.Y + d.Y * t - y;
            best = MathF.Min(best, ex * ex + ey * ey);
        }
        best = MathF.Sqrt(best);
        return inside ? best : -best;
    }

    /// <summary>Where it's torn at this height, counted from the heart's middle: a zigzag from the notch to the tip.</summary>
    public static float Tear(int r, float y)
    {
        const int nodes = 9;
        float top = -0.52f * r, foot = 0.93f * r, u = Math.Clamp((y - top) / (foot - top), 0, 1) * nodes;
        int i = Math.Min(nodes - 1, (int)u);
        float At(int k) => k is 0 or nodes ? 0 : (k % 2 == 0 ? 1 : -1) * (0.075f + 0.085f * N.H(k, 7, 1201)) * r * (1.1f - 0.5f * k / nodes);
        return MathHelper.Lerp(At(i), At(i + 1), u - i);
    }

    public const int Stitches = 7;
    /// <summary>The two ends of a golden stitch, counted from the middle of the whole heart.</summary>
    public static (Vector2 Left, Vector2 Right) Stitch(int r, int i)
    {
        float y = MathHelper.Lerp(-0.34f, 0.70f, i / (Stitches - 1f)) * r, half = r * (0.17f - 0.05f * i / (Stitches - 1));
        float x = Tear(r, y);
        return (new Vector2(x - half, y - r * 0.035f), new Vector2(x + half, y + r * 0.035f));
    }

    public static Canvas Heart(int r)
    {
        int cell = HeartCell(r), m = cell / 2;
        var c = new Canvas(cell * 4, cell);
        var shape = Shape(r);
        float k = r / 33f;
        var deep = new float[cell * cell];
        for (int y = 0; y < cell; y++) for (int x = 0; x < cell; x++) deep[y * cell + x] = Inside(shape, x - m, y - m);
        float Deep(float x, float y) => x < 0 || y < 0 || x >= cell || y >= cell ? -9 : deep[(int)y * cell + (int)x];
        for (int part = 0; part < 3; part++)
        {
            var one = new Canvas(cell, cell);
            // Which side of the tear it is, and how far from it: 99 for the whole one.
            float Off(float x, float y) => part == 2 ? 99 : (part == 0 ? -1 : 1) * (x - m - Tear(r, y - m));
            float High(float x, float y)
            {
                float d = Deep(x, y), off = Off(x, y);
                if (d < 0 || off < 0) return float.NaN;
                return MathF.Min(Pillow(d, 15 * k, 11 * k), Pillow(off, 5 * k, 11 * k));
            }
            Relief(one, 0, 0, cell, cell, High, Cloth, 0.50f, 0.36f, (x, y) =>
            {
                // Woven, a little worn, and drawn into folds where it's stuffed.
                float weave = ((x ^ y) & 1) == 0 ? 0.022f : -0.022f, a = MathF.Atan2(y - m, x - m);
                return weave + (N.F(x / 9f, y / 9f, 1210, 3) - 0.5f) * 0.20f + 0.035f * MathF.Sin(a * 17) * Math.Clamp(1 - Deep(x, y) / (9 * k), 0, 1);
            });
            // The seam it's sewn with, all along its edge.
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float d = Deep(x, y);
                    if (!one.Has(x, y) || MathF.Abs(d - 4.6f * k) > 0.62f || Off(x, y) < 4 * k) continue;
                    float run = MathF.Atan2(y - m + 4, x - m) * r * 0.92f;
                    if ((run % 6 + 6) % 6 < 3.7f) { one.Set(x, y, Hex(0xFFC9A8)); if (one.Has(x, y + 1)) one.Set(x, y + 1, one.Get(x, y + 1).Mul(0.72f)); }
                }
            Patch(one, m + (int)(13 * k), m + (int)(1 * k), k, (x, y) => Off(x, y) > 3 * k);
            if (part < 2)
            {
                // What it's stuffed with looks out where it's torn, and threads hang from the edge.
                int side = part == 0 ? 1 : -1;
                for (int y = 0; y < cell; y++)
                {
                    float edge = m + Tear(r, y - m);
                    if (Deep((int)edge, y) < 2) continue;
                    int out_ = (int)MathF.Round(1.2f + 2.6f * N.V(y / 2.3f, part, 1221) * k), in_ = (int)MathF.Round(1.2f + 1.8f * N.V(y / 3f, part + 4, 1222) * k);
                    for (int q = -in_; q <= out_; q++)
                    {
                        int x = (int)MathF.Round(edge) + q * side;
                        one.Set(x, y, q == out_ ? Hex(0x5A4030) : Of(Fluff, 0.80f - 0.14f * MathF.Abs(q) + (N.H(x, y, 1223) - 0.5f) * 0.3f));
                    }
                    if (N.H(y, part, 1224) > 0.80f)
                        for (int q = 0; q < 3 + 4 * N.H(y, 9, 1224); q++) one.Set((int)MathF.Round(edge) + (out_ + q) * side, y + (int)(q * q * 0.12f), Hex(q % 2 == 0 ? 0xD8545Au : 0xA82A38u));
                }
            }
            c.Blit(one, part * cell, 0);
        }
        for (int y = 0; y < cell; y++) for (int x = 0; x < cell; x++) if (Deep(x, y) >= 0) c.Set(cell * 3 + x, y, Color.White);
        return c;
    }

    /// <summary>A patch of checked cloth: it has been mended before.</summary>
    static void Patch(Canvas c, int cx, int cy, float k, Func<float, float, bool> on)
    {
        float half = 7.4f * k, cos = MathF.Cos(0.22f), sin = MathF.Sin(0.22f);
        for (int y = (int)(-half * 1.5f); y <= half * 1.5f; y++)
            for (int x = (int)(-half * 1.5f); x <= half * 1.5f; x++)
            {
                float u = x * cos + y * sin, v = -x * sin + y * cos, e = half - MathF.Max(MathF.Abs(u), MathF.Abs(v));
                int px = cx + x, py = cy + y;
                if (e < 0 || !c.Has(px, py) || !on(px, py)) continue;
                int checks = (((int)MathF.Floor(u / 3) & 1) == 0 ? 1 : 0) + (((int)MathF.Floor(v / 3) & 1) == 0 ? 1 : 0);
                var col = checks switch { 0 => Hex(0xF4E2C0), 1 => Hex(0xDDA288), _ => Hex(0xB85A50) };
                float shade = 1.04f - 0.16f * (u + v) / half * 0.5f;
                if (e < 1) col = Hex(0x5E2420);
                else if (e is > 1.2f and < 2.3f && ((int)MathF.Floor((MathF.Abs(u) > MathF.Abs(v) ? v : u) / 1.6f) & 1) == 0) { col = Hex(0xFFF3CC); shade = 1; }
                c.Set(px, py, col.Mul(shade));
            }
    }

    public const int NeedleCell = 41, NeedleTurns = 24;

    /// <summary>A darning needle, turned all the ways: its point leads, and its eye is at the other end.</summary>
    public static Canvas Needle()
    {
        var c = new Canvas(NeedleCell * NeedleTurns, NeedleCell);
        const int m = NeedleCell / 2;
        for (int i = 0; i < NeedleTurns; i++)
        {
            var one = new Canvas(NeedleCell, NeedleCell);
            float a = i * MathF.Tau / NeedleTurns, dx = MathF.Cos(a), dy = MathF.Sin(a);
            for (float s = -12; s <= 12; s += 0.3f)
            {
                float half = s < -7 ? 1.25f : 0.95f * MathF.Min(1, (12.6f - s) / 9);
                for (float w = -half; w <= half; w += 0.3f)
                {
                    int x = (int)MathF.Round(m + dx * s - dy * w), y = (int)MathF.Round(m + dy * s + dx * w);
                    float lit = (-dy * -0.6f + dx * -0.8f) * w;
                    one.Set(x, y, s is > -10.6f and < -8 && MathF.Abs(w) < 0.45f ? Hex(0x2A1810) : Of(Steel, 0.64f + 0.30f * lit + (s > 6 ? 0.12f : 0)));
                }
            }
            one.Outline(Hex(0x140A10));
            c.Blit(one, i * NeedleCell, 0);
        }
        return c;
    }

    // ───────────────────────── The brambles ─────────────────────────

    /// <summary>A rose (or its bud) on a bramble; Born: when the bramble has come so far, 0 to 1.</summary>
    public readonly record struct Rose(Vector2 At, float Born, int Kind);
    public readonly record struct Sprig(Vector2 At, float Way, float Born, int Kind);

    /// <summary>
    /// The brambles for a view of this size. In the picture, a pixel's alpha isn't how solid it is but how soon it's
    /// there: 255 at once, 1 at the very last, 0 never.
    /// </summary>
    public sealed record Hedge(Canvas Picture, Rose[] Roses, Sprig[] Leaves);

    public static Hedge Brambles(int w, int h, int seed)
    {
        float k = Math.Clamp(h / 270f, 1, 1.5f);
        var c = new Canvas(w, h);
        var born = new float[w * h];
        Array.Fill(born, 9);
        var rng = new Random(seed);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var roses = new List<Rose>();
        var leaves = new List<Sprig>();
        void Put(int x, int y, Color col, float when)
        {
            if (!c.In(x, y)) return;
            c.Set(x, y, col);
            born[y * w + x] = when;
        }
        // How far from the nearest edge they may come: far in the corners, hardly at all in the middle of the sides.
        float Room(Vector2 p)
        {
            float u = MathF.Abs(p.X - w / 2f) / (w / 2f);
            return h * (0.09f + (p.Y < h * 0.45f ? 0.20f : 0.36f) * MathF.Pow(u, 2.4f));
        }
        float Edge(Vector2 p) => MathF.Min(MathF.Min(p.X, w - p.X), MathF.Min(p.Y, h - p.Y));

        void Vine(Vector2 p, float angle, float len, float thick, float from, float until, int curl, bool shoots, int id)
        {
            var way = new List<(Vector2 P, float A)>();
            for (float s = 0; s < len; s++)
            {
                float u = s / len;
                angle += (N.V(s / 15f, id, seed + 5) - 0.5f) * 0.25f + 0.026f * MathF.Sin(s / 8.5f + id);
                // Too far in: it turns back to the edge it came from.
                float over = Edge(p) - Room(p) * (shoots ? 1 : 1.25f);
                if (over > 0)
                {
                    var middle = new Vector2(w / 2f, h / 2f) - p;
                    float home = MathF.Atan2(-middle.Y * w / h, -middle.X), off = MathF.IEEERemainder(home - angle, MathF.Tau);
                    angle += Math.Clamp(off, -1, 1) * Math.Min(0.09f, over * 0.008f);
                }
                if (u > 0.72f) angle += curl * (0.02f + 0.17f * (u - 0.72f) / 0.28f) / MathF.Sqrt(k);
                p += new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                way.Add((p, angle));
            }
            float When(float u) => MathHelper.Lerp(from, until, u);
            // Its shoots first, so that they come out from behind it.
            if (shoots)
                for (int i = 0; i < 4; i++)
                {
                    float u = 0.20f + 0.18f * i + R(-0.05f, 0.05f);
                    var (q, a) = way[(int)(u * way.Count)];
                    int side = i % 2 == 0 ? 1 : -1;
                    Vine(q, a + side * R(0.7f, 1.15f), R(26, 58) * k, 1.5f * k, When(u), Math.Min(1, When(u) + 0.30f), -side, false, id * 10 + i + 1);
                }
            float along = 0;
            int thorns = 0;
            float next = R(5, 9);
            for (int i = 0; i < way.Count; i++)
            {
                var (q, a) = way[i];
                float u = i / (float)way.Count, r = thick * (1 - 0.78f * MathF.Pow(u, 1.3f)) * (0.9f + 0.2f * N.V(i / 7f, id, seed + 8));
                var side = new Vector2(-MathF.Sin(a), MathF.Cos(a));
                for (float o = -r; o <= r; o += 0.45f)
                {
                    float v = o / MathF.Max(0.6f, r), lit = -(side.X * v * 0.6f + side.Y * v * 0.75f);
                    int x = (int)MathF.Round(q.X + side.X * o), y = (int)MathF.Round(q.Y + side.Y * o);
                    float grain = r < 1.4f ? 0 : (N.V(o * 1.4f + 30, i / 6f, seed + id) - 0.5f) * 0.34f;
                    Put(x, y, Of(Bark, 0.40f + 0.34f * lit + grain + Dot(x & 63, y & 63) * 0.05f), When(u));
                }
                along++;
                if (along < next || u > 0.95f) continue;
                // A thorn: broad at its foot, leaning the way it grows.
                along = 0;
                next = R(6.5f, 11) * MathF.Sqrt(k);
                int to = thorns++ % 2 == 0 ? 1 : -1;
                float length = (shoots ? R(4.2f, 6) : R(2.8f, 4)) * k * (1 - 0.35f * u), lean = a + to * 1.18f;
                var foot = q + side * (to * r * 0.6f);
                for (float s = 0; s <= length; s += 0.35f)
                {
                    float wide = 1.5f * k * (1 - s / length);
                    for (float o = -wide; o <= wide; o += 0.45f)
                        Put((int)MathF.Round(foot.X + MathF.Cos(lean) * s - MathF.Sin(lean) * o), (int)MathF.Round(foot.Y + MathF.Sin(lean) * s + MathF.Cos(lean) * o), Of(Bark, 0.44f + 0.56f * s / length - 0.10f * o), Math.Min(1, When(u) + 0.02f + 0.03f * s / length));
                }
            }
            // Leaves for when it's all over, and the roses.
            for (float s = 9; s < way.Count - 4; s += R(8, 15))
            {
                var (q, a) = way[(int)s];
                leaves.Add(new Sprig(q, a + (leaves.Count % 2 == 0 ? 0.9f : -0.9f), When(s / way.Count), rng.Next(3)));
            }
            if (!shoots || rng.Next(3) == 0) roses.Add(new Rose(way[^3].P, When(1), rng.Next(3) == 0 ? 1 : 0));
            if (shoots) roses.Add(new Rose(way[(int)(way.Count * R(0.42f, 0.62f))].P, When(0.6f), rng.Next(3) == 0 ? 1 : 0));
        }

        // From the corners along the sides, the lower ones longer.
        int n = 0;
        foreach (bool low in new[] { false, true })
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < (low ? 6 : 3); i++)
                {
                    bool flat = i % 2 == 0;
                    float x = side < 0 ? -3 : w + 3, y = low ? h + 3 : -3, len = (low ? R(0.26f, 0.47f) : R(0.18f, 0.32f)) * w;
                    // Flat ones run along the floor (or under the ceiling), the others up (or down) the side.
                    var p = flat ? new Vector2(x, low ? h - R(6, 20) * k - i * 5 : R(4, 16) * k) : new Vector2(side < 0 ? R(4, 24) * k + i * 4 : w - R(4, 24) * k - i * 4, y);
                    float a = flat ? (side < 0 ? 0 : MathF.PI) + (low ? -side : side) * -R(0.05f, 0.28f) : (low ? -MathF.PI / 2 : MathF.PI / 2) + side * -R(0.02f, 0.22f);
                    Vine(p, a, flat ? len : len * 0.72f, (low ? R(2.7f, 3.6f) : R(2.1f, 2.8f)) * k, 0.02f + 0.05f * i, R(0.78f, 1), (flat ? 1 : -1) * side * (low ? 1 : -1) * (i / 2 % 2 == 0 ? 1 : -1), true, ++n);
                }

        // A dark line round it all, that comes together with what it's round.
        var line = new List<(int X, int Y, float When)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (c.Has(x, y)) continue;
                float when = 9;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (c.Has(x + dx, y + dy)) when = MathF.Min(when, born[(y + dy) * w + x + dx]);
                if (when < 9) line.Add((x, y, when));
            }
        foreach (var (x, y, when) in line) Put(x, y, Hex(0x060308), when);
        for (int i = 0; i < c.Px.Length; i++)
            if (c.Px[i].A > 0) c.Px[i] = new Color(c.Px[i].R, c.Px[i].G, c.Px[i].B, (byte)Math.Clamp(255 - (int)(born[i] * 254), 1, 255));
        // (No two roses on top of each other.)
        var apart = new List<Rose>();
        foreach (var r in roses)
            if (r.At.X > 5 && r.At.Y > 5 && r.At.X < w - 5 && r.At.Y < h - 5 && apart.All(o => Vector2.DistanceSquared(o.At, r.At) > 15 * 15)) apart.Add(r);
        return new Hedge(c, apart.ToArray(), leaves.ToArray());
    }

    public const int RoseCell = 19, RoseSteps = 5, RoseKinds = 2;

    /// <summary>Roses, from the closed bud to the open flower: red ones, and cream ones under them.</summary>
    public static Canvas Roses()
    {
        var c = new Canvas(RoseCell * RoseSteps, RoseCell * RoseKinds);
        var ramps = new[] { Steps(0x32040E, 0x740E22, 0xB82034, 0xE84E54, 0xFFA898), Steps(0x6A3C34, 0xC08A78, 0xF0CBB0, 0xFFEBD4, 0xFFFFF6) };
        var green = Steps(0x122A14, 0x2E5A26, 0x5E9A3E, 0xA6D46A);
        const int m = RoseCell / 2;
        for (int kind = 0; kind < RoseKinds; kind++)
            for (int step = 0; step < RoseSteps; step++)
            {
                var one = new Canvas(RoseCell, RoseCell);
                if (step < 2)
                {
                    // A bud, held by its green leaves.
                    float rx = step == 0 ? 2.5f : 3.3f, ry = step == 0 ? 3.6f : 4.2f;
                    for (int y = -m; y <= m; y++)
                        for (int x = -m; x <= m; x++)
                        {
                            float d = x * x / (rx * rx) + y * y / (ry * ry);
                            if (d > 1) continue;
                            float lit = -(x / rx * 0.6f + y / ry * 0.6f);
                            bool held = y > (step == 0 ? -1 : 1) + MathF.Abs(x) * 0.6f;
                            one.Set(m + x, m + y, held ? Of(green, 0.45f + 0.3f * lit) : Of(ramps[kind], 0.46f + 0.32f * lit + (x == 0 ? -0.14f : 0)));
                        }
                }
                else
                {
                    float r = step == 2 ? 4.6f : step == 3 ? 6.2f : 7.4f;
                    for (int y = -m; y <= m; y++)
                        for (int x = -m; x <= m; x++)
                        {
                            float d = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x);
                            if (d > r * (0.90f + 0.10f * MathF.Cos(a * 5 + step))) continue;
                            // The petals lie round each other like a snail's house.
                            float turn = d / 2.15f + a / MathF.Tau + 0.4f, leaf = turn - MathF.Floor(turn);
                            float lit = -(MathF.Cos(a) * 0.55f + MathF.Sin(a) * 0.83f);
                            float tone = 0.30f + 0.52f * leaf + 0.13f * lit * d / r - (d < 1.2f ? 0.18f : 0) + 0.06f * MathF.Sin(a * 5 + d);
                            one.Set(m + x, m + y, Of(ramps[kind], tone));
                        }
                }
                one.Outline(Of(ramps[kind], 0).Mul(0.55f));
                c.Blit(one, step * RoseCell, kind * RoseCell);
            }
        return c;
    }

    // ───────────────────────── To look at them ─────────────────────────

    /// <summary>Highmeadow --deathart OUT.png [WxH]: all of it on one sheet, to look at while working on it.</summary>
    public static int Proof(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "death.png";
        int w = 480, h = 270;
        if (args.Length > 2 && args[2].Split('x') is [var a, var b]) (w, h) = (int.Parse(a), int.Parse(b));
        var hedge = Brambles(w, h, 1);
        int r = HeartSize(h), cell = HeartCell(r);
        var o = new Canvas(Math.Max(w, NeedleCell * NeedleTurns / 2), h + cell + 90);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(0x2C2228);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (hedge.Picture.Get(x, y) is { A: > 0 } p) o.Set(x, y, new Color(p.R, p.G, p.B));
        var roses = Roses();
        foreach (var rose in hedge.Roses)
            for (int y = 0; y < RoseCell; y++)
                for (int x = 0; x < RoseCell; x++)
                    if (roses.Has(RoseCell * 4 + x, rose.Kind * RoseCell + y)) o.Set((int)rose.At.X + x - RoseCell / 2, (int)rose.At.Y + y - RoseCell / 2, roses.Get(RoseCell * 4 + x, rose.Kind * RoseCell + y));
        o.Blit(Heart(r), 4, h + 4);
        o.Blit(roses, cell * 4 + 12, h + 10);
        var needle = Needle();
        for (int i = 0; i < 2; i++)
            for (int y = 0; y < NeedleCell; y++)
                for (int x = 0; x < NeedleCell * NeedleTurns / 2; x++)
                    if (needle.Has(x + i * NeedleCell * NeedleTurns / 2, y)) o.Set(x, h + cell + 4 + i * NeedleCell + y, needle.Get(x + i * NeedleCell * NeedleTurns / 2, y));
        Scenery.Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }
}
