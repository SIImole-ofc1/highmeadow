using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>The lairs under the ground, in the woods and out in the wild.</summary>
public static partial class Lairs
{
    // ───────────────────────── Caves ─────────────────────────

    /// <summary>
    /// A cave from inside: light at its far end and rock closing round it, ring by ring, each nearer one darker. open
    /// leaves the top off, for a canyon. paint can lay something else than rock on a ring.
    /// </summary>
    static Sheet[] Cave(Easel e, Ramp glow, Ramp rock, uint air, int seed, bool open = false, float spikes = 1, float size = 22, Func<int, int, float, int, V3>? paint = null)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var mid = V(e.X(0.5f), e.Y(0.36f));
        var back = e.Sheet(0);
        back.Each((x, y) => glow[1.02f - V2.Distance(V(x, y), mid) / (215 * U) + (N.F(x / (46 * U), y / (30 * U), seed + 40, 4) - 0.5f) * 0.34f]);
        var rings = new Sheet[3];
        for (int i = 0; i < 3; i++)
        {
            var s = rings[i] = e.Sheet(0.14f + 0.2f * i);
            float rx = (0.30f + 0.105f * i) * W, ry = (0.29f + 0.095f * i) * H, cy = e.Y(0.40f);
            int sd = seed + i * 17;
            var rng = new Random(sd);
            float Floor(float x) => e.Y(0.68f + 0.085f * i) + (N.F(x / (24 * U), 5, sd, 3) - 0.5f) * 15 * U + 12 * U * MathF.Pow(MathF.Abs(x / W - 0.5f) * 2, 2);
            var teeth = Enumerable.Range(0, (int)((7 - i) * spikes)).Select(_ =>
            {
                float x = e.X(0.5f) + ((float)rng.NextDouble() * 2 - 1) * rx * 0.94f, u = (x - e.X(0.5f)) / rx;
                return (X: x, Y: cy - ry * MathF.Sqrt(MathF.Max(0, 1 - u * u)) - 8 * U, Long: (26 + 46 * (float)rng.NextDouble()) * U * (0.7f + 0.2f * i), Wide: (5 + 6 * (float)rng.NextDouble()) * U * (0.8f + 0.2f * i));
            }).ToArray();
            float Far(int x, int y)
            {
                float u = (x - e.X(0.5f)) / rx, v = open && y < cy ? 0 : (y - cy) / ry;
                return MathF.Sqrt(u * u + v * v) + (N.F(x / (30 * U), y / (30 * U), sd + 3, 4) - 0.5f) * 0.62f;
            }
            bool Inside(int x, int y)
            {
                if (y > Floor(x) || Far(x, y) >= 1) return true;
                if (open) return false;
                foreach (var t in teeth)
                {
                    float k = (y - t.Y) / t.Long;
                    if (k is > -0.5f and < 1 && MathF.Abs(x - t.X + MathF.Sin(k * 5) * U) < t.Wide * MathF.Pow(1 - MathF.Max(0, k), 0.8f)) return true;
                }
                return false;
            }
            var r = rock.Through(air, 0.46f - 0.2f * i);
            float Tone_(int x, int y)
            {
                float d = Far(x, y), f = y - Floor(x);
                float rim = f > 0 ? 0.30f * MathF.Exp(-f / (13 * U)) : 0.26f * MathF.Exp(-Math.Max(0, d - 1) * 7);
                return 0.32f - 0.05f * i + rim - Math.Max(0, f > 0 ? f / H : d - 1) * 0.3f;
            }
            if (paint != null) s.Each((x, y) => Inside(x, y) ? paint(x, y, Tone_(x, y), i) : null);
            else Brush.Rock(s, 0, 0, W, H, Inside, r, Tone_, V(0, 0.8f), sd, size * U * (0.7f + 0.25f * i), 1.3f);
            // Loose stones where the floor meets the walls.
            if (paint == null)
                for (int k = 0; k < 5; k++)
                {
                    float x = e.X((float)rng.NextDouble());
                    if (MathF.Abs(x / W - 0.5f) < 0.2f) continue;
                    Props.Boulder(s, x, Floor(x) + 6 * U, (7 + 9 * (float)rng.NextDouble()) * U * (0.6f + 0.3f * i), (6 + 6 * (float)rng.NextDouble()) * U * (0.6f + 0.3f * i), r, V(x < W / 2 ? 0.7f : -0.7f, -0.4f), rng.Next(999), 0.36f);
                }
        }
        return rings;
    }

    static void Webs(Easel e, int which)
    {
        float U = e.U;
        var rng = e.Rng;
        var glow = new[] { new Ramp(0x12060E, 0x3A1226, 0x8C2E40, 0xE08058, 0xFFD090), new Ramp(0x0A1C44, 0x1E5090, 0x64ACDC, 0xD0F4FF, 0xFFFFFF), new Ramp(0x08180A, 0x1E4A18, 0x5C9424, 0xC4DC4C, 0xFAFFB0) }[which];
        var rock = new[] { new Ramp(0x0C0810, 0x1E1420, 0x3C2838, 0x664854, 0x9C7470, 0xD8A890), new Ramp(0x0A1834, 0x1E3C68, 0x4474A8, 0x88BCE0, 0xD4F2FF, 0xFFFFFF), new Ramp(0x080E0A, 0x162216, 0x2C4228, 0x527040, 0x8CA45C, 0xD0DC88) }[which];
        uint silk = new[] { 0xF0DCD8u, 0xF4FCFFu, 0xE4F4B8u }[which];
        var ring = Cave(e, glow, rock, new[] { 0x7A2C40u, 0x7CB8E0u, 0x5C8C2Cu }[which], 31 + which * 9, spikes: which == 1 ? 2 : 1);
        // The great web across the far end, and torn ones in the corners.
        var web = e.Sheet(0.5f);
        web.Soft = true;
        Props.Web(web, e.X(0.5f), e.Y(0.33f), 132 * U, silk, 0.62f, 5 + which, 17, 0.94f);
        Props.Web(web, e.X(-0.02f), e.Y(-0.03f), 92 * U, silk, 0.8f, 9 + which, 24);
        Props.Web(web, e.X(1.03f), e.Y(0.0f), 78 * U, silk, 0.8f, 12 + which, 22);
        // What it has caught hangs from the roof, well wrapped.
        var hang = e.Sheet(0.6f);
        var wrap = new Ramp(0x3A2C34, 0x84707C, 0xC8B8BC, 0xF8F0EC).Through(silk, 0.16f);
        foreach (var (x, len, r) in new[] { (0.15f, 0.34f, 13f), (0.87f, 0.27f, 15f), (0.26f, 0.13f, 8f), (0.95f, 0.50f, 10f) })
        {
            float cx = e.X(x), cy = e.Y(len);
            Props.Line(hang, V(cx, -2), V(cx, cy - r * 1.4f * U), Tone.Rgb(silk), 1);
            for (int y = (int)(-r * 1.6f * U); y <= r * 1.6f * U; y++)
                for (int xx = (int)(-r * U); xx <= r * U; xx++)
                {
                    float u = xx / (r * U), v = y / (r * 1.6f * U), wide = MathF.Sqrt(MathF.Max(0, 1 - v * v)) * (0.72f + 0.2f * v);
                    if (MathF.Abs(u) > wide) continue;
                    float band = MathF.Sin((v * 9 + u * 1.6f + MathF.Sin(v * 21)) * 2.2f);
                    hang.Set((int)cx + xx, (int)cy + y, wrap[0.5f + (x < 0.5f ? u : -u) / (wide + 0.1f) * 0.3f + band * 0.12f]);
                }
        }
        for (int i = 0; i < 5; i++) Dangling(e, e.X(0.08f + 0.88f * i / 4f + 0.05f * (float)rng.NextDouble()), e.Y(0.10f + 0.34f * (float)rng.NextDouble()), (2.6f + 2 * (float)rng.NextDouble()) * U, new[] { 0x180C14u, 0x204878u, 0x182410u }[which], new[] { 0xFF5040u, 0xB0F0FFu, 0xE0FF50u }[which], silk, i);
        if (which == 1) e.Stir(new Falling(e, 34, new uint[] { 0xFFFFFF, 0xD8F0FF }, 14, 4, 8, 2));
        if (which == 2) e.Stir(new Fireflies(e, 16, e.X(0), e.Y(0.3f), e.X(1), e.Y(0.95f), 0xF0FF90, 0x90D030, 7));
        e.Stir(new Motes(e, 24, e.X(0.2f), e.Y(0.1f), e.X(0.8f), e.Y(0.8f), (_, _) => 0.8f, silk));
        // Eggs in front.
        var front = e.Sheet(1);
        var egg = new Ramp(0x2C1C20, 0x7E6660, 0xCDB8A4, 0xFFF6E4).Through(silk, 0.2f);
        foreach (var (x, y, r) in new[] { (0.03f, 0.95f, 17f), (0.12f, 0.985f, 14f), (0.0f, 0.86f, 10f), (0.98f, 0.95f, 19f), (0.88f, 0.985f, 13f), (1.02f, 0.84f, 12f), (0.20f, 1.0f, 9f), (0.80f, 1.0f, 9f) })
            for (int yy = (int)(-r * U * 1.2f); yy <= r * U * 1.2f; yy++) for (int xx = (int)(-r * U); xx <= r * U; xx++)
                {
                    float u = xx / (r * U), v = yy / (r * U * 1.2f);
                    if (u * u + v * v > 1) continue;
                    front.Set((int)e.X(x) + xx, (int)e.Y(y) + yy, egg[0.44f + (x < 0.5f ? u : -u) * 0.3f - v * 0.22f + (N.V(u * 6, v * 6, (int)r) - 0.5f) * 0.14f]);
                }
        Props.Web(front, e.X(-0.06f), e.Y(1.04f), 74 * U, silk, 1, 21, 17);
        Props.Web(front, e.X(1.06f), e.Y(1.04f), 78 * U, silk, 1, 22, 17);
    }

    /// <summary>A small spider on its thread, going up and down a little.</summary>
    static void Dangling(Easel e, float x, float y, float r, uint body, uint eyes, uint silk, int seed)
    {
        int n = (int)(r * 3.4f) + 2, reach = (int)(y + n);
        var frames = Enumerable.Range(0, 8).Select(i =>
        {
            var t = new Sheet(n * 2 + 1, reach + n, 0);
            float cy = y - 2 + MathF.Sin(i / 8f * MathF.Tau) * r * 1.2f;
            Props.Line(t, V(n, 0), V(n, cy), Tone.Rgb(silk), 1);
            var c = Tone.Rgb(body);
            for (int k = 0; k < 4; k++) foreach (int d in new[] { -1, 1 }) { var knee = V(n + d * r * 1.9f, cy + (k - 2.2f) * r * 0.8f - r * 0.5f); Props.Line(t, V(n, cy), knee, c); Props.Line(t, knee, knee + V(d * r * 0.7f, r * 1.2f), c); }
            for (int yy = (int)(-r * 1.3f); yy <= r * 1.3f; yy++) for (int xx = (int)-r; xx <= r; xx++) if (xx * xx + yy * yy * 0.6f <= r * r) t.Set(n + xx, (int)cy + yy, Tone.Mix(c, Tone.Rgb(eyes), xx * xx + yy * yy < r * r * 0.1f ? 0.7f : 0.1f));
            t.Set(n - 1, (int)(cy + r * 1.4f), Tone.Rgb(eyes)); t.Set(n + 1, (int)(cy + r * 1.4f), Tone.Rgb(eyes));
            return e.Colour(t);
        }).ToArray();
        e.Stir(new Frames(x - n, 0, n * 2 + 1, reach + n, frames, 2.2f + seed * 0.3f));
    }

    static void Slimes(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var goo = new Ramp(0x0C3A2C, 0x1E7A44, 0x4CC850, 0xA4F060, 0xF0FFB8);
        var ring = Cave(e, new Ramp(0x08201E, 0x0E4A40, 0x2C9468, 0x98E888, 0xF0FFC0), new Ramp(0x080E14, 0x142228, 0x283E44, 0x486464, 0x7C9688, 0xC4D4B4), 0x3C8C6C, 61, spikes: 0.5f);
        // It drips from the roof and stands in pools.
        void Drips(Sheet s, float from, float most, int seed)
        {
            for (int x = 0; x < e.W; x++)
            {
                float d = MathF.Abs(x / (float)e.W - 0.5f) * 2, len = (from + most * MathF.Pow(N.R(x / (30 * U), 3, seed, 2), 3) + 10 * N.V(x / (7 * U), 5, seed)) * U * (0.5f + 0.8f * d);
                for (int y = 0; y < len; y++)
                {
                    float edge = (len - y) / (9 * U);
                    s.Set(x, y, goo[0.36f + 0.2f * N.V(x / (5 * U), y / (22 * U), seed) + (edge < 1 ? 0.3f * (1 - edge) : 0) + (N.V(x / (3 * U), 1, seed + 1) > 0.72f ? 0.26f : 0)]);
                }
            }
        }
        Drips(ring[1], 6, 86, 5);
        Drips(ring[2], 4, 74, 8);
        foreach (var (s, y0, k) in new[] { (ring[1], 0.80f, 0.5f), (ring[2], 0.89f, 0.7f) })
            foreach (float px in new[] { 0.16f, 0.82f })
                for (int y = (int)(-9 * U * k * 2); y <= 9 * U * k * 2; y++) for (int x = (int)(-60 * U * k * 1.3f); x <= 60 * U * k * 1.3f; x++)
                    {
                        float u = x / (60 * U * k * 1.3f), v = y / (9 * U * k * 2);
                        if (u * u + v * v + (N.V(x / (9 * U), y / (4 * U), 4) - 0.5f) * 0.4f > 0.9f) continue;
                        s.Set((int)e.X(px) + x, (int)e.Y(y0) + y, goo[0.52f - v * 0.24f + (N.F(x / (14 * U), y / (3 * U), 6, 3) - 0.5f) * 0.6f]);
                    }
        e.Stir(new Fireflies(e, 24, e.X(0), e.Y(0.2f), e.X(1), e.Y(1), 0xE8FFB0, 0x50E070, 7));
        e.Stir(new Flicker(new[] { (e.X(0.16f), e.Y(0.86f), 70 * U), (e.X(0.84f), e.Y(0.86f), 70 * U) }, 0x40E070, 0.16f, 0.3f, 2));
        var front = e.Sheet(1);
        foreach (var (x, r) in new[] { (0.03f, 30f), (0.14f, 18f), (0.98f, 32f), (0.86f, 19f), (0.24f, 9f), (0.76f, 9f) })
            for (int y = (int)(-r * U); y <= 8; y++) for (int xx = (int)(-r * 1.1f * U); xx <= r * 1.1f * U; xx++)
                {
                    float u = xx / (r * 1.1f * U), v = y / (r * U);
                    if (u * u + v * v > 1) continue;
                    float shine = (u + 0.4f * (x < 0.5f ? -1 : 1)) * (u + 0.4f * (x < 0.5f ? -1 : 1)) * 3 + (v + 0.62f) * (v + 0.62f) * 5;
                    front.Set((int)e.X(x) + xx, e.H + y + (int)(5 * U), goo[(shine < 0.12f ? 1 : 0.42f - v * 0.22f) + (u * u + v * v > 0.84f ? -0.2f : 0)]);
                }
    }

    static void Magma(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var ring = Cave(e, new Ramp(0x3A0A08, 0x9A200C, 0xE8501A, 0xFFA838, 0xFFF4B0), new Ramp(0x0A0608, 0x1C1012, 0x36201E, 0x5E342A, 0xA05230, 0xF09A4C), 0xB03818, 44, spikes: 1.3f);
        void Pour(Sheet s, float x, float y0, float y1, float w, int seed)
        {
            for (int y = (int)y0; y < y1; y++)
            {
                float k = (y - y0) / (y1 - y0), half = w * (0.8f + 0.5f * k) + 2 * MathF.Sin(y / (7 * U) + seed);
                for (int q = (int)-half; q <= half; q++) s.Set((int)x + q, y, Molten[0.86f - MathF.Abs(q) / half * 0.42f + (N.V(q / 2f, y / (14 * U), seed) - 0.5f) * 0.4f]);
            }
            e.Stir(new Fall(e, x, y0, y1, w * 1.4f, w * 2, 0xFFF4B0));
        }
        Pour(ring[1], e.X(0.175f), e.Y(0.10f), e.Y(0.80f), 6 * U, 3);
        Pour(ring[1], e.X(0.845f), e.Y(0.16f), e.Y(0.82f), 5 * U, 5);
        // The floor is a crust with fire in its cracks.
        foreach (var (s, y0) in new[] { (ring[1], 0.785f), (ring[2], 0.87f) })
            s.Over(0, (int)e.Y(y0), e.W, e.H, (x, y, was) =>
            {
                float c = N.R(x / (34 * U), y / (12 * U), 21, 3), d = (y - e.Y(y0)) / (e.H * 0.1f);
                return c > 0.66f ? Molten[0.34f + (c - 0.66f) * 3.4f] : Tone.Mix(was, Tone.Rgb(0x7A2010), 0.2f * MathF.Max(0, 1 - d));
            });
        e.Stir(new Flicker(new[] { (e.X(0.175f), e.Y(0.6f), 90 * U), (e.X(0.845f), e.Y(0.6f), 86 * U), (e.X(0.5f), e.Y(0.5f), 150 * U) }, 0xFF6A20, 0.16f, 0.3f, 4));
        e.Stir(new Sparks(e, e.X(0.5f), e.H, e.W, 70, 34, 0, 0xFFF4B0, 0xFFB040, 0xFF5A1C));
        var front = Rubble(e, new Ramp(0x0A0608, 0x1E1012, 0x3C1E1A, 0x7A3420, 0xD86A2C, 0xFFC060), 0.24f, 12, null, 1.2f);
        Brush.Glow(front, e.X(0.5f), e.H, 170 * U, 66 * U, 0xFF7A20, 0.36f);
    }

    static void Burrow(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var earth = new Ramp(0x140A08, 0x321C10, 0x5E3A20, 0x926238, 0xC8965A, 0xF4CC90);
        var ring = Cave(e, new Ramp(0x2A160C, 0x6A3C1C, 0xB87A34, 0xF4C468, 0xFFF4C0), earth, 0x8A5828, 52, spikes: 0, size: 13);
        // Roots come through the roof, and the farm's carrots and turnips, seen from below.
        for (int i = 0; i < 26; i++)
        {
            int k = i < 12 ? 1 : 2;
            float x = e.X((float)rng.NextDouble()), y = -4, a = 1.57f, w = (2 + 4 * (float)rng.NextDouble()) * U;
            int n = (int)((22 + 60 * (float)rng.NextDouble() * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 0.6f)) * U / 5);
            for (int j = 0; j < n; j++)
            {
                a += ((float)rng.NextDouble() - 0.5f) * 0.7f + (1.57f - a) * 0.2f;
                var to = V(x + MathF.Cos(a) * 5, y + MathF.Sin(a) * 5);
                Brush.Beam(ring[k], V(x, y), to + V(0, 1), Math.Max(1.4f, w * (1 - j / (float)n)), earth, 0.56f, 1, i);
                (x, y) = (to.X, to.Y);
            }
        }
        var carrot = new Ramp(0x6A240C, 0xC4541A, 0xF48C2C, 0xFFC468);
        var turnip = new Ramp(0x5A2850, 0xA05C98, 0xE8C0DC, 0xFFFAF4);
        for (int i = 0; i < 11; i++)
        {
            float x = e.X(0.02f + 0.96f * (i + 0.5f * (float)rng.NextDouble()) / 10.6f), r = (6 + 3 * (float)rng.NextDouble()) * U, len = (26 + 18 * (float)rng.NextDouble()) * U, top = (6 + 5 * (float)rng.NextDouble()) * U;
            bool round = i % 3 == 1;
            for (int y = 0; y < (round ? r * 3.4f : len); y++)
            {
                float k = y / (round ? r * 3.4f : len), half = round ? r * 1.5f * MathF.Sqrt(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Pow(k, 0.62f)))) * (k > 0.8f ? 0.5f : 1) : r * MathF.Pow(1 - k, 0.62f);
                for (int q = (int)-half; q <= half; q++)
                    ring[2].Set((int)x + q, (int)(top + y), round ? turnip[0.9f - k * 0.2f - MathF.Max(0, 0.35f - k) * 1.6f + (q < 0 ? 0.06f : -0.12f)] : carrot[0.62f - q / (half + 0.5f) * 0.24f - (N.H(y / 3, i, 4) < 0.24f ? 0.2f : 0)]);
            }
        }
        var gold = new List<(float, float)>();
        for (int i = 0; i < 24; i++)
        {
            var s = ring[rng.Next(1, 3)];
            float x = e.X((float)rng.NextDouble()), y = e.Y(0.15f + 0.8f * (float)rng.NextDouble()), r = (2 + 3 * (float)rng.NextDouble()) * U;
            if (!s.Has((int)x, (int)y)) continue;
            bool nugget = i % 2 == 0;
            for (int yy = (int)-r; yy <= r; yy++) for (int xx = (int)-r; xx <= r; xx++) if (xx * xx + yy * yy * 1.4f < r * r && s.Has((int)x + xx, (int)y + yy)) s.Set((int)x + xx, (int)y + yy, (nugget ? new Ramp(0x7A4A10, 0xE8A828, 0xFFF0A0) : Build.Stone)[0.55f - (xx + yy) / r * 0.24f]);
            if (nugget) gold.Add((x, y));
        }
        e.Stir(new Glitter(e, gold, 0xFFF8D0, 1, 1.2f, 3, 9));
        foreach (var (x, y) in new[] { (0.13f, 0.40f), (0.88f, 0.34f) })
        {
            float cx = e.X(x), cy = e.Y(y);
            Props.Line(ring[2], V(cx, 0), V(cx, cy - 10 * U), earth[0.1f], 1, 1);
            for (int yy = (int)(-10 * U); yy <= 10 * U; yy++) for (int xx = (int)(-6 * U); xx <= 6 * U; xx++)
                {
                    bool iron = MathF.Abs(yy) > 7 * U || MathF.Abs(xx) > 4.8f * U;
                    if (yy < -7 * U && MathF.Abs(xx) > (yy + 11 * U) * 1.2f) continue;
                    ring[2].Set((int)cx + xx, (int)cy + yy, iron ? Build.Iron[0.4f] : new Ramp(0xFF9A30, 0xFFD870, 0xFFFFE0)[0.9f - MathF.Abs(xx) / (6 * U) * 0.6f]);
                }
            Brush.Lamp(ring[1], cx, cy, 120 * U, 120 * U, 0xFFB050, 0.4f);
            Brush.Lamp(ring[2], cx, cy, 110 * U, 110 * U, 0xFFB050, 0.6f);
            e.Stir(new Flicker(new[] { (cx, cy, 26 * U), (cx, cy, 80 * U) }, 0xFFB050, 0.26f, 0.2f, 3));
        }
        var front = Rubble(e, earth, 0.36f, 15, null, 0.9f);
        Brush.Clump(front, e.X(0.04f), e.Y(1.0f), 40 * U, 24 * U, earth, V(0.5f, -0.7f), rng, 0.5f, 0.1f, 0.7f);
        Brush.Clump(front, e.X(0.97f), e.Y(1.0f), 42 * U, 26 * U, earth, V(-0.5f, -0.7f), rng, 0.5f, 0.1f, 0.7f);
    }

    static void Crystals(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var ring = Cave(e, new Ramp(0x140A34, 0x3C1E7A, 0x9848C0, 0xF090D0, 0xFFF0F4), new Ramp(0x0C0A1C, 0x1E1A3A, 0x3A3464, 0x645C98, 0xA094CC, 0xE4DCFA), 0x6A3CA0, 71, spikes: 0.6f);
        var gems = new[] { new Ramp(0x0E3A6A, 0x2494C8, 0x7CE4F4, 0xF4FFFF), new Ramp(0x4A0E5A, 0xB834B0, 0xFF8CD8, 0xFFF0FC), new Ramp(0x2A1A7A, 0x6A5AE0, 0xB4B0FF, 0xFAF8FF) };
        var glints = new List<(float, float)>();
        for (int i = 0; i < 3; i++)
            for (int k = 0; k < 9 + i; k++)
            {
                // Round the edge of each ring, all pointing inwards.
                float a = (k + 0.5f * (float)rng.NextDouble()) / (9 + i) * MathF.Tau, x = e.X(0.5f) + MathF.Cos(a) * (0.33f + 0.115f * i) * e.W, y = e.Y(0.40f) + MathF.Sin(a) * (0.31f + 0.105f * i) * e.H;
                if (MathF.Sin(a) > 0.75f) continue;
                Props.Cluster(ring[i], x, y, (26 + 20 * i) * U * (0.6f + 0.6f * (float)rng.NextDouble()), a + MathF.PI, gems[rng.Next(3)], V(-MathF.Cos(a), -MathF.Sin(a)), rng, 4 + i, 0.42f + 0.06f * (2 - i));
                glints.Add((x - MathF.Cos(a) * 24 * U, y - MathF.Sin(a) * 24 * U));
            }
        Brush.Glow(ring[1], e.X(0.5f), e.Y(0.4f), 190 * U, 190 * U, 0xC060E0, 0.24f);
        e.Stir(new Glitter(e, glints, 0xFFFFFF, 1, 0.8f, 6, 10));
        e.Stir(new Fireflies(e, 18, e.X(0), e.Y(0.05f), e.X(1), e.Y(0.95f), 0xFFE8FF, 0xC060F0, 6));
        var front = e.Sheet(1);
        foreach (var (x, size, g) in new[] { (0.01f, 62f, 0), (0.13f, 34f, 1), (1.0f, 66f, 1), (0.88f, 38f, 2), (0.24f, 16f, 2), (0.77f, 16f, 0) })
            Props.Cluster(front, e.X(x), e.H + 6 * U, size * U, -1.57f + (x < 0.5f ? 0.2f : -0.2f), gems[g], V(x < 0.5f ? 0.7f : -0.7f, -0.5f), rng, 7, 0.42f);
    }

    static void Hive(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var wax = new Ramp(0x2C1206, 0x6A3410, 0xB06A1C, 0xE8A430, 0xFFD868, 0xFFF8C8);
        var honey = new Ramp(0x7A3408, 0xD07A14, 0xFFB428, 0xFFE678, 0xFFFFE8);
        var ring = Cave(e, new Ramp(0x4A1E08, 0xA85A14, 0xF0A42C, 0xFFE07C, 0xFFFFE4), wax, 0xE09028, 82, paint: (x, y, tone, i) =>
        {
            // Six-sided cells: the nearest of two interleaved grids of middles.
            float size = (9 + 5 * i) * U, h = size * 1.732f;
            float bx = x + (N.V(x / (40 * U), y / (40 * U), 5) - 0.5f) * 9 * U, by = y + (N.V(x / (40 * U), y / (40 * U), 6) - 0.5f) * 9 * U;
            float ax = bx - MathF.Round(bx / (size * 3)) * size * 3, ay = by - MathF.Round(by / h) * h;
            float cx = bx - size * 1.5f - MathF.Round((bx - size * 1.5f) / (size * 3)) * size * 3, cy = by - h / 2 - MathF.Round((by - h / 2) / h) * h;
            bool first = ax * ax + ay * ay < cx * cx + cy * cy;
            float px = first ? ax : cx, py = first ? ay : cy;
            float d = Math.Max(MathF.Abs(py), MathF.Abs(px) * 0.866f + MathF.Abs(py) * 0.5f) / (h / 2);
            int id = (int)MathF.Round((bx - px) * 0.37f) * 31 + (int)MathF.Round((by - py) * 0.41f);
            float own = N.H(id, i, 7);
            if (d > 0.80f) return wax[tone + 0.24f + (d > 0.93f ? -0.16f : 0.1f)];
            if (own < 0.5f) return honey[tone + 0.26f + own * 0.4f - py / h * 0.3f + (px * px + (py + size * 0.4f) * (py + size * 0.4f) < size * size * 0.05f ? 0.5f : 0)];
            return wax[tone - 0.16f + py / h * 0.3f + (own > 0.86f ? 0.24f : 0)];
        });
        // Honey running down in long threads.
        for (int i = 0; i < 12; i++)
        {
            float x = e.X((i + 0.3f + 0.4f * (float)rng.NextDouble()) / 12f), len = (20 + 90 * (float)rng.NextDouble() * MathF.Abs(x / e.W - 0.5f) * 2) * U, w = (2 + 2.4f * (float)rng.NextDouble()) * U;
            for (int y = 0; y < len; y++)
            {
                float k = y / len, half = w * (1.4f - k) * 0.7f + (k > 0.86f ? w * MathF.Sin((k - 0.86f) / 0.14f * MathF.PI) * 0.9f : 0) + 0.5f;
                for (int q = (int)-half; q <= half; q++) ring[2].Set((int)x + q, y, honey[0.62f - q / (half + 0.5f) * 0.3f]);
            }
        }
        e.Stir(new Flicker(new[] { (e.X(0.5f), e.Y(0.36f), 150 * U) }, 0xFFB030, 0.14f, 0.2f, 2));
        e.Stir(new Fireflies(e, 26, e.X(0), e.Y(0.04f), e.X(1), e.Y(0.95f), 0x3A1C08, 0xFFC840, 4));
        var front = e.Sheet(1);
        for (int x = 0; x < e.W; x++)
        {
            float d = MathF.Abs(x / (float)e.W - 0.5f) * 2, top = e.H - (6 + 34 * d * d * d + 6 * N.V(x / (11 * U), 3, 4)) * U;
            for (int y = (int)top; y < e.H; y++) front.Set(x, y, honey[0.66f - (y - top) / (40 * U) * 0.5f + (y - top < 2 * U ? 0.3f : 0) + (N.F(x / (16 * U), y / (4 * U), 8, 3) - 0.5f) * 0.3f]);
        }
    }

    static void Canyon(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var sand = new Ramp(0x2A100C, 0x6A2A18, 0xB05A28, 0xE89440, 0xFFC870, 0xFFF0B8);
        var ring = Cave(e, new Ramp(0x5A2A5A, 0xB04A5C, 0xF08048, 0xFFC45C, 0xFFF6C0), sand, 0xE0784C, 91, open: true, paint: (x, y, tone, i) =>
        {
            // Bands of stone laid down one on the other, worn by the wind.
            float v = y / ((9 + 4 * i) * U) + (N.F(x / (60 * U), y / (60 * U), 12 + i, 3) - 0.5f) * 3.4f;
            int b = (int)MathF.Floor(v);
            float f = v - b;
            var r = sand.Through(0xE0784C, 0.4f - 0.19f * i);
            bool floor = y > e.Y(0.655f + 0.085f * i);
            return r[(floor ? Math.Max(tone, 0.34f) : tone) + (floor ? 0.24f + (N.F(x / (30 * U), y / (3 * U), 7, 3) - 0.5f) * 0.3f : (N.H(b, i, 5) - 0.5f) * 0.36f + (f < 0.18f ? -0.14f : f > 0.8f ? 0.1f : 0) + (N.F(x / (7 * U), y / (40 * U), 9, 3) - 0.5f) * 0.34f)];
        });
        var back = e.Sheets[0];
        Brush.Disc(back, e.X(0.5f), e.Y(0.30f), 40 * U, 0xFFFCE0, 0xFFE890, 130 * U, 0.6f);
        Brush.Streaks(back, e.Y(0.02f), e.Y(0.5f), new Ramp(0x8A3A5A, 0xD86050, 0xFFA858, 0xFFE8A0), 14, 0.44f, 1, 90 * U, 7 * U);
        e.Stir(new Birds(e, 3, e.X(0.5f), e.Y(0.12f), 60 * U, 0x4A1A2A));
        var amber = new Ramp(0x5A1E08, 0xC05C10, 0xFFA428, 0xFFE07C, 0xFFFFE8);
        foreach (var (s, x, y, size, a) in new[] { (ring[1], 0.16f, 0.80f, 40f, -1.3f), (ring[1], 0.86f, 0.80f, 36f, -1.9f), (ring[2], 0.05f, 0.88f, 60f, -1.2f), (ring[2], 0.96f, 0.88f, 64f, -1.95f) })
            Props.Cluster(s, e.X(x), e.Y(y), size * U, a, amber, V(x < 0.5f ? 0.7f : -0.7f, -0.5f), rng, 6, 0.46f);
        e.Stir(new Glitter(e, Enumerable.Range(0, 14).Select(i => (e.X(i % 2 == 0 ? 0.02f + 0.18f * (float)rng.NextDouble() : 0.98f - 0.18f * (float)rng.NextDouble()), e.Y(0.68f + 0.24f * (float)rng.NextDouble()))).ToList(), 0xFFFFE0, 1, 1, 4, 9));
        e.Stir(new Falling(e, 30, new uint[] { 0xFFD890, 0xE8A050 }, 5, 34, 4, 2));
        var front = e.Sheet(1);
        float Dune(float x) => e.H - (8 + 30 * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2.4f)) * U + MathF.Sin(x / (24 * U)) * 2 * U;
        Brush.Slope(front, Dune, e.H, sand, (x, y) => 0.62f - (y - Dune(x)) / (50 * U) + MathF.Sin((y + x * 0.2f) / (2.4f * U)) * 0.08f, rng, 3, 9, 0.12f);
        foreach (var (x, size) in new[] { (0.03f, 34f), (0.97f, 36f) }) Props.Cluster(front, e.X(x), e.H + 4 * U, size * U, -1.57f, amber, V(x < 0.5f ? 0.7f : -0.7f, -0.5f), rng, 5, 0.5f);
    }

    // ───────────────────────── Woods ─────────────────────────

    /// <summary>
    /// Great trunks one beside the other, going up out of the picture, their roots spreading over the ground; the
    /// light from the clearing in the middle catches their edges.
    /// </summary>
    static void Trunks(Easel e, Sheet s, Ramp bark, float foot, float wide, float gap, int count, int seed, float tone = 0.3f, float rim = 0.36f, Ramp? moss = null)
    {
        float U = e.U;
        var rng = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            int k = i % 2 == 0 ? -1 : 1;
            float x0 = 0.5f + k * (gap + (0.56f - gap) * (i / 2 + 0.5f * (float)rng.NextDouble()) / Math.Max(1, count / 2f)), w = wide * (0.7f + 0.6f * (float)rng.NextDouble()) * U, lean = ((float)rng.NextDouble() - 0.5f) * 26 * U, at = e.X(x0), low = foot + 10 * U * (float)rng.NextDouble();
            int sd = rng.Next(9999);
            for (int y = 0; y < low + 8 * U; y++)
            {
                float up = (low - y) / (30 * U), flare = 1 + 1.5f * MathF.Exp(-Math.Max(0, up) * 2.2f), half = w * flare * (0.94f + 0.12f * N.V(1, y / (12 * U), sd)), cx = at + lean * (y / low - 1) * (y / low - 1);
                for (int q = (int)-half; q <= half; q++)
                {
                    // (At the foot it breaks up into roots.)
                    if (up < 0.24f && y > low - 7 * U + 14 * U * N.V((cx + q) / (6 * U), 3, sd)) continue;
                    float u = q / half, grain = N.F((cx + q) / (3.2f * U) / flare, y / (34 * U), sd, 3) - 0.5f, edge = N.Smooth(0.42f, 1, u * -k);
                    float t = tone + grain * 0.5f + edge * rim - (1 - MathF.Abs(u) < 0.06f ? 0.06f : 0);
                    var c = bark[t];
                    if (moss != null && N.F((cx + q) / (12 * U), y / (22 * U), sd + 3, 3) + (y / low - 0.5f) * 0.24f > 0.62f) c = moss[t + 0.12f];
                    s.Set((int)(cx + q), y, c);
                }
            }
            // A broken bough or two.
            for (int b = 0; b < 2; b++)
            {
                float y = low * (0.08f + 0.4f * (float)rng.NextDouble()), dir = rng.Next(2) == 0 ? -1 : 1;
                var p = V(at + dir * w * 0.6f, y);
                Brush.Beam(s, p, p + V(dir * w * (1.6f + 2 * (float)rng.NextDouble()), -w * (0.6f + (float)rng.NextDouble())), Math.Max(2, w * 0.4f), bark, tone, k, sd + b);
            }
        }
    }

    /// <summary>Leaves hanging in from above, thick at the corners and thin in the middle.</summary>
    static void Canopy(Easel e, Sheet s, Ramp leaves, float deep, int seed, float hi = 0.8f, float leaf = 0.3f)
    {
        var rng = new Random(seed);
        for (int i = 0; i < 26; i++)
        {
            float x = (float)rng.NextDouble(), d = MathF.Abs(x - 0.5f) * 2, y = (float)rng.NextDouble() * deep * (0.14f + 0.9f * d * d);
            Brush.Clump(s, e.X(x), e.Y(y), (15 + 13 * (float)rng.NextDouble()) * e.U, (10 + 9 * (float)rng.NextDouble()) * e.U, leaves, V(x < 0.5f ? 0.6f : -0.6f, 0.5f), rng, leaf, 0.02f, hi, 0.9f, 0.5f);
        }
    }

    /// <summary>Ferns: arching fronds from one spot.</summary>
    static void Fern(Sheet s, float x, float y, float size, Ramp r, Random rng, float tone)
    {
        for (int i = 0; i < 7; i++)
        {
            float a = -1.57f + (i - 3) * 0.36f + ((float)rng.NextDouble() - 0.5f) * 0.2f, len = size * (0.7f + 0.4f * (float)rng.NextDouble());
            var p = V(x, y);
            for (float t = 0; t < 1; t += 1.6f / len)
            {
                float b = a + (i - 3) * 0.26f * t * 1.4f + (i < 3 ? -0.4f : i > 3 ? 0.4f : 0) * t * t;
                p += V(MathF.Cos(b), MathF.Sin(b)) * 1.6f;
                float leaf = size * 0.2f * MathF.Sin(MathF.PI * MathF.Min(1, 0.12f + t * 0.88f));
                s.Set((int)p.X, (int)p.Y, r[tone * 0.7f]);
                if ((int)(t * len / 1.6f) % 2 != 0) continue;
                foreach (int k in new[] { -1, 1 })
                    for (int q = 1; q < leaf; q++) s.Set((int)(p.X + MathF.Cos(b + k * 1.1f) * q), (int)(p.Y + MathF.Sin(b + k * 1.1f) * q), r[tone * (0.7f + 0.5f * t) + (k < 0 ? 0.1f : -0.04f)]);
            }
        }
    }

    static void GreatWood(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var sky = e.Sheet(0);
        sky.Each((x, y) => new Ramp(0x123022, 0x2A6034, 0x78A840, 0xE0E878, 0xFFFFDC)[1 - V2.Distance(V(x, y), V(e.X(0.5f), e.Y(0.26f))) / (230 * U) + (N.F(x / (30 * U), y / (22 * U), 4, 4) - 0.5f) * 0.5f]);
        var bark = new Ramp(0x0C1210, 0x20281C, 0x443E26, 0x7A6838, 0xBCA458, 0xF4E49C);
        var moss = new Ramp(0x0C1E12, 0x1E4420, 0x46782C, 0x94B848, 0xE4F080);
        var leaves = new Ramp(0x081A12, 0x16381E, 0x34682A, 0x7CA83C, 0xD8E86C);
        var far = e.Sheet(0.12f);
        Trunks(e, far, bark.Through(0x88B050, 0.52f), e.Y(0.70f), 6, 0.10f, 12, 3, 0.4f, 0.3f);
        Brush.Slope(far, x => e.Y(0.70f), e.H, moss.Through(0x88B050, 0.36f), (x, y) => 0.6f, rng, 2, 6, 0.3f);
        Brush.Haze(far, e.Y(0.4f), e.Y(0.84f), 0xD8E888, 0.4f, 5);
        var mid = e.Sheet(0.36f);
        Trunks(e, mid, bark, e.Y(0.80f), 12, 0.26f, 6, 8, 0.34f, 0.5f, moss);
        Brush.Slope(mid, x => e.Y(0.795f) + (N.V(x / (20 * U), 1, 4) - 0.5f) * 9 * U, e.H, moss, (x, y) => 0.6f - MathF.Abs(x / e.W - 0.5f) * 0.6f + (N.F(x / (24 * U), y / (7 * U), 9, 3) - 0.5f) * 0.5f, rng, 2, 6, 0.24f);
        Canopy(e, mid, leaves, 0.34f, 5, 0.95f);
        Brush.Rays(mid, e.X(0.62f), e.Y(-0.2f), 1.1f, 2.4f, 460 * U, 0xFFFCC0, 0.5f, 6, 5);
        Brush.Rays(far, e.X(0.62f), e.Y(-0.2f), 1.1f, 2.4f, 460 * U, 0xFFFCC0, 0.4f, 6, 5);
        var near = e.Sheet(0.6f);
        Trunks(e, near, bark, e.Y(0.93f), 24, 0.46f, 2, 12, 0.22f, 0.6f, moss);
        Canopy(e, near, leaves, 0.22f, 9, 0.6f, 0.42f);
        foreach (var (x, y, h) in new[] { (0.12f, 0.92f, 20f), (0.19f, 0.95f, 13f), (0.87f, 0.93f, 22f), (0.80f, 0.96f, 12f) }) Props.Toadstool(near, e.X(x), e.Y(y), h * U, h * 0.66f * U, new Ramp(0x5A1410, 0xB4302A, 0xF06A4C, 0xFFC8A0), new Ramp(0x4A4430, 0xA89C78, 0xF4ECD0), V(x < 0.5f ? 0.7f : -0.7f, -0.6f), (int)(x * 99));
        e.Stir(new Motes(e, 40, e.X(0.1f), e.Y(0), e.X(0.9f), e.Y(0.95f), (_, _) => 0.9f, 0xFFFFC8));
        e.Stir(new Falling(e, 12, new uint[] { 0xD8E060, 0xA8C848 }, 13, 6, 10, 2, turning: true));
        var front = e.Sheet(1);
        foreach (var (x, size) in new[] { (0.03f, 60f), (0.15f, 38f), (0.98f, 62f), (0.86f, 40f), (0.27f, 20f), (0.73f, 20f) }) Fern(front, e.X(x), e.H + 4 * U, size * U, moss, rng, 0.56f);
        Brush.Grass(front, x => e.Y(0.975f), e.H + 12 * U, 8 * U, 16 * U, moss, (x, y) => 0.5f, rng, 0.1f, 0.7f);
    }

    static void NightWood(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var moon = V(e.X(0.5f), e.Y(0.27f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.H, new Ramp(0x0A0C2C, 0x1C1E58, 0x3E3A8C, 0x7A68B4, 0xB49CCC), 5, 0.06f);
        Brush.Stars(sky, e.Y(0.6f), 90, rng);
        Brush.Moon(sky, moon.X, moon.Y, 62 * U, 0xF4F0FF, 0xB0A0F0, 220 * U, 0.8f, 0);
        Brush.Streaks(sky, e.Y(0.1f), e.Y(0.6f), new Ramp(0x1C1A4C, 0x443E88, 0x9088C8, 0xE4DCF8), 9, 0.36f, -1, 90 * U, 7 * U);
        var bark = new Ramp(0x06081A, 0x101432, 0x222656, 0x424684, 0x7E7CBC, 0xCCC4F0);
        var ground = new Ramp(0x080A20, 0x161C44, 0x2C3870, 0x5A68A4, 0xA8B0DC);
        var far = e.Sheet(0.12f);
        Trunks(e, far, bark.Through(0x7A70BC, 0.46f), e.Y(0.70f), 5, 0.14f, 14, 4, 0.36f, 0.3f);
        Brush.Slope(far, x => e.Y(0.70f), e.H, ground.Through(0x7A70BC, 0.36f), (x, y) => 0.6f, rng, 2, 6, 0.24f);
        Brush.Haze(far, e.Y(0.45f), e.Y(0.86f), 0xA8A0E0, 0.46f, 5);
        var mid = e.Sheet(0.36f);
        Trunks(e, mid, bark, e.Y(0.80f), 11, 0.28f, 6, 6, 0.24f, 0.55f);
        Brush.Slope(mid, x => e.Y(0.80f) + (N.V(x / (20 * U), 1, 4) - 0.5f) * 8 * U, e.H, ground, (x, y) => 0.56f - MathF.Abs(x / e.W - 0.5f) * 0.7f + (N.F(x / (24 * U), y / (6 * U), 9, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.2f);
        e.Stir(new MistBanks(e, 10, e.Y(0.66f), e.Y(0.95f), 0xB4ACF0, 0.18f, 5, 40 * U));
        var near = e.Sheet(0.6f);
        Trunks(e, near, bark, e.Y(0.94f), 25, 0.47f, 2, 3, 0.14f, 0.7f);
        Canopy(e, near, new Ramp(0x04061A, 0x0C1030, 0x1C2454, 0x3C4688, 0x8084C8), 0.30f, 7, 0.7f, 0.4f);
        e.Stir(new Fireflies(e, 18, e.X(0), e.Y(0.3f), e.X(1), e.Y(0.95f), 0xE8E0FF, 0x9080FF, 7));
        var front = e.Sheet(1);
        foreach (var (x, size) in new[] { (0.03f, 54f), (0.15f, 34f), (0.98f, 58f), (0.86f, 36f) }) Fern(front, e.X(x), e.H + 4 * U, size * U, ground, rng, 0.36f);
        Brush.Grass(front, x => e.Y(0.97f), e.H + 12 * U, 8 * U, 18 * U, ground, (x, y) => 0.36f, rng, -0.2f, 0.8f);
        e.Stir(new MistBanks(e, 4, e.Y(0.94f), e.Y(1.02f), 0xB4ACF0, 0.16f, -5, 30 * U));
    }

    static void MoonGlade(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var moon = V(e.X(0.5f), e.Y(0.33f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.H, new Ramp(0x0C1440, 0x22307C, 0x4C5CB4, 0x94A0E0, 0xE0D4F4), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.7f), 160, rng);
        Brush.Moon(sky, moon.X, moon.Y, 94 * U, 0xFFFCE8, 0xD8D0FF, 250 * U, 0.7f, 0);
        var hill = new Ramp(0x0C1C3C, 0x1C3C64, 0x34688C, 0x70A8B4, 0xC8ECDC);
        var far = e.Sheet(0.14f);
        Brush.Slope(far, Brush.Ridge(e.Y(0.70f), 14 * U, 90 * U, 5), e.H, hill.Through(0x8C9CDC, 0.44f), (x, y) => 0.6f, rng, 2, 6, 0.16f);
        for (int i = 0; i < 40; i++) { float x = (float)rng.NextDouble(); if (MathF.Abs(x - 0.5f) < 0.16f) continue; Brush.Spruce(far, e.X(x), e.Y(0.74f), (22 + 40 * MathF.Abs(x - 0.5f)) * U, hill.Through(0x6A7CC8, 0.36f), V(x < 0.5f ? 0.7f : -0.7f, -0.4f), i); }
        Brush.Haze(far, e.Y(0.56f), e.Y(0.86f), 0xC0C8F8, 0.4f, 4);
        var mid = e.Sheet(0.4f);
        float Lawn(float x) => e.Y(0.80f) + (N.V(x / (26 * U), 3, 4) - 0.5f) * 7 * U;
        Brush.Slope(mid, Lawn, e.H, hill, (x, y) => 0.62f - MathF.Abs(x / e.W - 0.5f) * 0.6f + (N.F(x / (24 * U), y / (6 * U), 9, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.2f);
        // Two old willows, their twigs hanging like curtains.
        var bark = new Ramp(0x0A1030, 0x1C2858, 0x3C5088, 0x8098C8, 0xD8E4F8);
        foreach (int k in new[] { -1, 1 })
        {
            float x = 0.5f + k * 0.46f;
            var foot = V(e.X(x), e.Y(0.90f));
            for (int i = 0; i < 9; i++) Brush.Beam(mid, foot + V(-k * 26 * U * MathF.Pow(i / 9f, 2), -i * 24 * U), foot + V(-k * 26 * U * MathF.Pow((i + 1.3f) / 9f, 2), -(i + 1.4f) * 24 * U), (26 - 1.7f * i) * U, bark, 0.3f, -k, 5);
            for (int i = 0; i < 46; i++)
            {
                float x0 = foot.X - k * (46 - 78 * (float)rng.NextDouble()) * U, y0 = e.Y(0.02f + 0.13f * (float)rng.NextDouble()), len = (50 + 110 * (float)rng.NextDouble()) * U, t0 = 0.3f + 0.5f * (float)rng.NextDouble();
                for (int y = 0; y < len; y++)
                {
                    float px = x0 + MathF.Sin(y / (30 * U) + i) * 3 * U;
                    mid.Set((int)px, (int)(y0 + y), hill[t0]);
                    if (y % 3 != 0) mid.Set((int)px + (y / 3 % 2 == 0 ? 1 : -1), (int)(y0 + y), hill[t0 + 0.14f]);
                }
            }
            for (int i = 0; i < 14; i++) Brush.Clump(mid, foot.X - k * (50 - 84 * (float)rng.NextDouble()) * U, e.Y(0.10f * (float)rng.NextDouble()), 18 * U, 10 * U, hill, V(-k * 0.6f, -0.3f), rng, 0.24f, 0.1f, 0.9f);
        }
        e.Stir(new Fireflies(e, 30, e.X(0), e.Y(0.1f), e.X(1), e.Y(0.95f), 0xFFFFF0, 0xC8C0FF, 7));
        e.Stir(new Shooting(e, e.W, e.Y(0.4f), 0xFFFFFF));
        var front = e.Sheet(1);
        Brush.Grass(front, x => e.Y(0.95f) - 14 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2), e.H + 14 * U, 12 * U, 26 * U, hill, (x, y) => 0.5f, rng, 0.2f, 0.8f);
        var bloom = new[] { new Ramp(0x5A5AB0, 0xA8A8F0, 0xF0F0FF, 0xFFFFFF), new Ramp(0x7A4AA0, 0xC890E0, 0xFFD8FF, 0xFFFFFF) };
        var lights = new List<(float, float, float)>();
        for (int i = 0; i < 30; i++)
        {
            float x = (float)rng.NextDouble(), d = MathF.Abs(x - 0.5f) * 2, y = e.H - (4 + 36 * d * d * (float)rng.NextDouble()) * U, r = (3.4f + 3 * (float)rng.NextDouble()) * U;
            Brush.Blade(front, e.X(x), e.H, e.H - y, 0, hill, 0.5f);
            Brush.Rose(front, e.X(x), y, r, bloom[i % 2], V(0, -0.8f), rng, 0.6f);
            if (i % 3 == 0) lights.Add((e.X(x), y, r * 4));
        }
        e.Stir(new Flicker(lights, 0xC0B8FF, 0.3f, 0.3f, 1.6f));
    }

    static readonly Ramp SnowRamp = new(0x34487C, 0x6A84B8, 0xA8C0E4, 0xE0ECFA, 0xFFFFFF);

    static void WinterWood(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var moon = V(e.X(0.60f), e.Y(0.20f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.H, new Ramp(0x101C3C, 0x223C68, 0x4A74A0, 0x94B8D0, 0xDCE8EC), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.5f), 60, rng);
        Brush.Moon(sky, moon.X, moon.Y, 44 * U, 0xFFFFF4, 0xC0E0F8, 200 * U, 0.7f, 0);
        Brush.Streaks(sky, e.Y(0.05f), e.Y(0.55f), new Ramp(0x2A4470, 0x5C84AC, 0xA8CCE0, 0xF4FCFF), 9, 0.42f, -1, 90 * U, 8 * U);
        var fir = new Ramp(0x081420, 0x122A38, 0x244A54, 0x487874, 0x90B4A4);
        for (int layer = 0; layer < 3; layer++)
        {
            var s = e.Sheet(0.12f + 0.2f * layer);
            float foot = 0.66f + 0.085f * layer;
            float Drift(float x) => e.Y(foot) + (N.F(x / (50 * U), layer, 6, 3) - 0.5f) * 14 * U + 6 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2);
            for (int i = 0; i < 17 - layer * 4; i++)
            {
                float x = (float)rng.NextDouble() * 1.1f - 0.05f, d = MathF.Abs(x - 0.5f) * 2;
                if (d < 0.30f + 0.2f * layer) continue;
                Brush.Spruce(s, e.X(x), Drift(e.X(x)) + 4 * U, (70 + 60 * layer) * U * (0.6f + 0.5f * (float)rng.NextDouble()) * (0.6f + 0.5f * d), fir.Through(0x7CA4C0, 0.42f - 0.18f * layer), V(x < 0.6f ? 0.7f : -0.7f, -0.5f), i + layer * 50, 0.8f, SnowRamp, 0.25f);
            }
            Brush.Slope(s, Drift, e.H, SnowRamp, (x, y) => 0.72f - 0.10f * (2 - layer) - (y - Drift(x)) / (90 * U) * 0.3f + (N.F(x / (30 * U), y / (6 * U), 12 + layer, 3) - 0.5f) * 0.4f, rng, 3, 9, 0.12f);
            if (layer < 2) Brush.Haze(s, e.Y(foot - 0.2f), e.Y(foot + 0.12f), 0xB8D4E8, 0.36f, 4 + layer);
        }
        e.Stir(new Falling(e, 60, new uint[] { 0xFFFFFF, 0xE0F0FF }, 26, 10, 10, 2));
        var front = e.Sheet(1);
        float Bank(float x) => e.H - (7 + 34 * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2.6f)) * U;
        Brush.Slope(front, Bank, e.H, SnowRamp, (x, y) => 0.86f - (y - Bank(x)) / (46 * U) * 0.6f, rng, 3, 8, 0.1f);
        for (int i = 0; i < 26; i++) { float x = e.X(i % 2 == 0 ? 0.22f * (float)rng.NextDouble() : 1 - 0.22f * (float)rng.NextDouble()); Brush.Blade(front, x, Bank(x) + 6 * U, (16 + 22 * (float)rng.NextDouble()) * U, ((float)rng.NextDouble() - 0.5f) * 1.2f, new Ramp(0x2A2030, 0x5A4A50, 0xA89080, 0xF0E0D0), 0.5f); }
        e.Stir(new Falling(e, 14, new uint[] { 0xFFFFFF }, 40, 16, 12, 3));
    }

    static void Glowcaps(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var sky = e.Sheet(0);
        sky.Each((x, y) => new Ramp(0x061420, 0x0C3440, 0x1E6C70, 0x64C0A0, 0xD8FFD8)[0.94f - V2.Distance(V(x, y), V(e.X(0.5f), e.Y(0.36f))) / (210 * U) + (N.F(x / (30 * U), y / (24 * U), 4, 4) - 0.5f) * 0.4f]);
        var bark = new Ramp(0x040C14, 0x0C2028, 0x1C4048, 0x3C7874, 0x90D0B0);
        var far = e.Sheet(0.12f);
        Trunks(e, far, bark.Through(0x3C9C90, 0.36f), e.Y(0.72f), 6, 0.16f, 12, 4, 0.36f, 0.3f);
        var stalk = new Ramp(0x1A4A54, 0x4CA49C, 0xB0F0D0, 0xF8FFF0);
        var caps = new[] { new Ramp(0x1A2A7A, 0x3C6AD0, 0x70C8F8, 0xE8FFFF), new Ramp(0x5A1A6A, 0xB044B4, 0xFF90D8, 0xFFF0FF), new Ramp(0x0E5A54, 0x24B08C, 0x90FFC0, 0xF8FFF0) };
        var glow = new List<(float, float, float)>();
        void Caps(Sheet s, int seed, params (float X, float Y, float H, float Cap, int C)[] at)
        {
            foreach (var (x, y, h, cap, c) in at.OrderBy(a => a.Y))
            {
                Props.Toadstool(s, e.X(x), e.Y(y), h * U, cap * U, caps[c], stalk, V(x < 0.5f ? 0.5f : -0.5f, -0.6f), seed + (int)(x * 90), 1);
                glow.Add((e.X(x), e.Y(y) - h * U + 4 * U, cap * 1.7f * U));
            }
        }
        Caps(far, 3, (0.28f, 0.76f, 70, 24, 2), (0.72f, 0.75f, 84, 27, 0), (0.38f, 0.75f, 34, 12, 1), (0.62f, 0.76f, 30, 11, 2));
        var ground = new Ramp(0x06141C, 0x0E3038, 0x1E5C5C, 0x4CA088, 0xB8F0C0);
        Brush.Slope(far, x => e.Y(0.745f), e.H, ground, (x, y) => 0.6f, rng, 2, 6, 0.24f);
        Brush.Haze(far, e.Y(0.5f), e.Y(0.86f), 0x70D8B8, 0.3f, 5);
        var mid = e.Sheet(0.4f);
        Trunks(e, mid, bark, e.Y(0.82f), 13, 0.36f, 4, 6, 0.24f, 0.5f);
        Caps(mid, 7, (0.17f, 0.85f, 120, 40, 1), (0.85f, 0.85f, 146, 46, 0), (0.06f, 0.87f, 66, 24, 0), (0.95f, 0.88f, 60, 22, 2), (0.27f, 0.86f, 40, 15, 2), (0.75f, 0.87f, 44, 16, 1));
        Brush.Slope(mid, x => e.Y(0.835f) + (N.V(x / (20 * U), 1, 4) - 0.5f) * 8 * U, e.H, ground, (x, y) => 0.5f + (N.F(x / (24 * U), y / (6 * U), 9, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.24f);
        e.Stir(new Flicker(glow, 0x60F0D0, 0.22f, 0.3f, 1.4f));
        e.Stir(new Fireflies(e, 40, e.X(0), e.Y(0.05f), e.X(1), e.Y(0.98f), 0xF0FFE0, 0x50F0C0, 6));
        var front = e.Sheet(1);
        glow.Clear();
        Caps(front, 11, (0.03f, 1.03f, 58, 26, 2), (0.14f, 1.03f, 32, 15, 0), (0.97f, 1.03f, 62, 28, 1), (0.86f, 1.03f, 34, 15, 2), (0.24f, 1.02f, 15, 8, 1), (0.76f, 1.02f, 15, 8, 0));
        Brush.Grass(front, x => e.Y(0.975f), e.H + 10 * U, 7 * U, 15 * U, ground, (x, y) => 0.5f, rng, 0.1f, 0.6f);
        e.Stir(new Flicker(glow, 0x60F0D0, 0.22f, 0.3f, 1.8f));
    }

    // ───────────────────────── Out in the open ─────────────────────────

    /// <summary>A bare crooked tree, for dark skies.</summary>
    static void Bare(Sheet s, V2 at, float angle, float len, float wide, Ramp r, Random rng, float tone, float side, int deep = 0)
    {
        int n = Math.Max(2, (int)(len / 7));
        for (int i = 0; i < n; i++)
        {
            angle += ((float)rng.NextDouble() - 0.5f) * 0.6f;
            var to = at + V(MathF.Cos(angle), MathF.Sin(angle)) * (len / n);
            float w = wide * (1 - 0.6f * i / n);
            Brush.Beam(s, at, to + (to - at) * 0.24f, Math.Max(1.3f, w), r, tone, side, 7);
            if (deep < 4 && i > 0 && rng.NextDouble() < 0.6) Bare(s, to, angle + (rng.Next(2) == 0 ? -1 : 1) * (0.5f + 0.7f * (float)rng.NextDouble()), len * 0.5f, w * 0.6f, r, rng, tone, side, deep + 1);
            at = to;
        }
    }

    static void PumpkinField(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        float hz = e.Y(0.60f);
        var moon = V(e.X(0.57f), e.Y(0.29f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1A1240, 0x3E2060, 0x7E3468, 0xD05C50, 0xFF9C48, 0xFFD070), 5, 0.06f);
        sky.Each(0, (int)hz, e.W, e.H, (_, _) => Tone.Rgb(0x6A2C3C));
        Brush.Stars(sky, e.Y(0.24f), 40, rng);
        Brush.Moon(sky, moon.X, moon.Y, 66 * U, 0xFFE8A8, 0xFF9C48, 210 * U, 0.7f, 0);
        Brush.Streaks(sky, e.Y(0.08f), hz, new Ramp(0x2C1848, 0x6A2C5C, 0xC8504C, 0xFFA850, 0xFFE49C), 8, 0.42f, 1, 90 * U, 8 * U);
        e.Stir(new Birds(e, 9, moon.X, moon.Y - 10 * U, 110 * U, 0x1C0E28));
        var dark = new Ramp(0x0E0A1C, 0x241630, 0x4A2838, 0x864440, 0xD87A48, 0xFFC070);
        var far = e.Sheet(0.14f);
        float Hill(float x) => hz + 4 * U - 24 * U * N.Smooth(0.44f, 0.96f, x / e.W) - 12 * U * N.Smooth(0.4f, 0.0f, x / e.W);
        Brush.Slope(far, Hill, e.H, dark, (x, y) => 0.44f - (y - Hill(x)) / e.H * 0.3f + (N.F(x / (30 * U), y / (8 * U), 5, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.2f);
        // A crooked house on the hill, one window lit.
        var house = V(e.X(0.885f), Hill(e.X(0.885f)) + 4 * U);
        Build.Poly(far, (x, y) => dark[0.22f + (x - house.X) / (90 * U)], house + V(-22, 0) * U, house + V(-17, -46) * U, house + V(19, -50) * U, house + V(22, 0) * U);
        Build.Poly(far, (x, y) => dark[0.12f + ((y / 3) % 2) * 0.05f], house + V(-28, -42) * U, house + V(-4, -84) * U, house + V(6, -98) * U, house + V(10, -80) * U, house + V(28, -46) * U);
        foreach (var (x, y) in new[] { (-9f, -34f), (8f, -36f), (0f, -62f) }) for (int yy = 0; yy < 9 * U; yy++) for (int xx = 0; xx < 6 * U; xx++) far.Set((int)(house.X + x * U) + xx, (int)(house.Y + y * U) + yy, xx == (int)(3 * U) || yy == (int)(4 * U) ? dark[0] : Tone.Rgb(0xFFD060));
        Bare(far, V(e.X(0.10f), Hill(e.X(0.10f)) + 6 * U), -1.4f, 120 * U, 17 * U, dark, rng, 0.14f, 1);
        Brush.Haze(far, hz - 10 * U, hz + 40 * U, 0xE07050, 0.26f, 5);
        var mid = e.Sheet(0.45f);
        float Field(float x) => e.Y(0.72f) + (N.V(x / (24 * U), 1, 4) - 0.5f) * 6 * U;
        Brush.Slope(mid, Field, e.H, dark, (x, y) => 0.42f + (MathF.Sin((x - e.X(0.5f)) / (y - e.Y(0.5f)) * 9) > 0.3f ? 0.12f : -0.05f) + (N.F(x / (20 * U), y / (6 * U), 9, 3) - 0.5f) * 0.3f, rng, 2, 6, 0.2f);
        Build.Fence(mid, V(e.X(-0.06f), e.Y(0.75f)), V(e.X(0.36f), e.Y(0.72f)), 26 * U, 20 * U, 7, 0.24f, 9, dark);
        Build.Fence(mid, V(e.X(0.68f), e.Y(0.72f)), V(e.X(1.06f), e.Y(0.76f)), 20 * U, 28 * U, 6, 0.24f, 11, dark);
        var glow = new List<(float, float, float)>();
        foreach (var (x, y, r, lit) in Enumerable.Range(0, 26).Select(_ => (X: (float)rng.NextDouble(), Y: 0.75f + 0.2f * (float)rng.NextDouble(), R: 0f, Lit: rng.NextDouble() < 0.34)).Select(p => (p.X, p.Y, (p.Y - 0.66f) * 74, p.Lit)).OrderBy(p => p.Y))
        {
            Props.Pumpkin(mid, e.X(x), e.Y(y), r * U, V(0.1f, -0.7f), rng.Next(999), null, lit, 0.3f);
            if (lit) glow.Add((e.X(x), e.Y(y) - r * 0.6f * U, r * 2 * U));
        }
        e.Stir(new Flicker(glow, 0xFFA030, 0.3f, 0.3f, 5));
        e.Stir(new Fireflies(e, 10, e.X(0), e.Y(0.5f), e.X(1), e.Y(0.95f), 0xFFE890, 0xFF9030, 6));
        var front = e.Sheet(1);
        Brush.Grass(front, x => e.Y(0.96f) - 12 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2), e.H + 12 * U, 9 * U, 22 * U, dark, (x, y) => 0.44f, rng, 0.3f, 0.8f);
        glow.Clear();
        foreach (var (x, r, lit) in new[] { (0.13f, 19f, true), (0.86f, 20f, true), (0.01f, 33f, true), (0.99f, 35f, true), (0.24f, 10f, false), (0.76f, 11f, false) })
        {
            Props.Pumpkin(front, e.X(x), e.H + 4 * U, r * U, V(x < 0.5f ? 0.5f : -0.5f, -0.6f), (int)(x * 77) + 5, null, lit, 0.36f);
            if (lit) glow.Add((e.X(x), e.H - r * 0.7f * U, r * 1.8f * U));
        }
        e.Stir(new Flicker(glow, 0xFFA030, 0.32f, 0.3f, 6));
    }

    static void CornField(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        float hz = e.Y(0.60f);
        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz, new Ramp(0x1E1A2C, 0x3C3444, 0x6E5A54, 0xB08C54, 0xF0CC70, 0xFFF4B8), 23, U * 0.9f, 0.6f, 0.04f, V(e.X(0.5f), e.Y(0.42f)), 1.3f);
        sky.Each(0, (int)hz, e.W, e.H, (_, _) => Tone.Rgb(0xA07838));
        Brush.Glow(sky, e.X(0.5f), e.Y(0.44f), 180 * U, 120 * U, 0xFFF0A0, 0.6f);
        Brush.Rays(sky, e.X(0.5f), e.Y(0.5f), -2.9f, -0.2f, 260 * U, 0xFFF0B0, 0.36f, 6, 4);
        e.Stir(new Lightning(e, e.X(0.8f), e.Y(0.2f), 150 * U, 0xFFF4D0, 2));
        e.Stir(new Birds(e, 10, e.X(0.5f), e.Y(0.18f), 130 * U, 0x1A141C));
        var gold = new Ramp(0x1E1210, 0x54341A, 0x966424, 0xD89E38, 0xFFD868, 0xFFF8C0);
        var stalk = new Ramp(0x1A1810, 0x3C3C1C, 0x6E6C2C, 0xB4A848, 0xF0E080);
        var far = e.Sheet(0.14f);
        Brush.Wheat(far, x => hz + 4 * U, e.Y(0.80f), 4 * U, 13 * U, gold, (x, y) => 0.7f, rng, 0.2f, 0.9f);
        // A barn, dark against the light.
        var barn = V(e.X(0.13f), hz + 10 * U);
        var wood = new Ramp(0x140C10, 0x301A1C, 0x5C2E28, 0x984A34, 0xE08850);
        Build.Poly(far, (x, y) => wood[0.34f + (x % (int)(5 * U) < 1.2f ? -0.14f : 0) + (x - barn.X) / (90 * U) * 0.3f], barn + V(-30, 0) * U, barn + V(-30, -38) * U, barn + V(-18, -62) * U, barn + V(0, -74) * U, barn + V(18, -62) * U, barn + V(30, -38) * U, barn + V(30, 0) * U);
        Build.Poly(far, (_, _) => wood[0.04f], barn + V(-11, 0) * U, barn + V(-11, -27) * U, barn + V(11, -27) * U, barn + V(11, 0) * U);
        Build.Poly(far, (_, _) => wood[0.7f], barn + V(-33, -38) * U, barn + V(-20, -66) * U, barn + V(0, -78) * U, barn + V(20, -66) * U, barn + V(33, -38) * U, barn + V(29, -38) * U, barn + V(17, -62) * U, barn + V(0, -73) * U, barn + V(-17, -62) * U, barn + V(-29, -38) * U);
        // Tall corn closing in on both sides.
        void Corn(Sheet s, float x, float foot, float h, float tone)
        {
            float lean = ((float)rng.NextDouble() - 0.5f) * 0.24f;
            V2 At(float t) => V(x + lean * h * t * t, foot - h * t);
            for (int i = 0; i < 8; i++) Brush.Beam(s, At(i / 8f), At((i + 1.2f) / 8f), Math.Max(1.6f, h * 0.024f), stalk, tone, 1, 4);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.12f + 0.09f * i, dir = i % 2 == 0 ? -1 : 1, len = h * (0.30f - 0.012f * i);
                var p = At(t);
                for (int q = 0; q < len; q++)
                {
                    float k = q / len, half = h * 0.022f * MathF.Sin(MathF.PI * MathF.Min(1, 0.1f + k)) + 0.4f;
                    float py = p.Y - len * 0.62f * MathF.Sin(k * 2.2f) + len * 0.44f * k * k;
                    for (int w = (int)-half; w <= half; w++) s.Set((int)(p.X + dir * q * 0.86f), (int)(py + w), stalk[tone + 0.16f - w / (half + 0.5f) * 0.14f - k * 0.1f + (w == 0 ? 0.12f : 0)]);
                }
            }
            foreach (float t in new[] { 0.44f, 0.58f })
            {
                var p = At(t) + V(h * 0.03f, 0);
                for (int y = (int)(-h * 0.13f); y <= 0; y++) for (int q = (int)(-h * 0.028f); q <= h * 0.028f; q++) { float v = -y / (h * 0.13f); if (MathF.Abs(q) < h * 0.03f * MathF.Sqrt(MathF.Max(0, 1 - v * v * v))) s.Set((int)p.X + q, (int)p.Y + y, gold[0.66f + ((q + y) % 2 == 0 ? 0.14f : -0.04f) - q / (h * 0.03f) * 0.1f]); }
            }
            for (int i = 0; i < 9; i++) Brush.Blade(s, At(1).X, At(1).Y + 2, h * 0.13f, (i - 4) * 0.4f, gold, 0.8f);
        }
        var mid = e.Sheet(0.4f);
        Brush.Slope(mid, x => e.Y(0.80f), e.H, gold, (x, y) => 0.36f + (N.F(x / (20 * U), y / (5 * U), 9, 3) - 0.5f) * 0.4f, rng, 2, 7, 0.24f);
        foreach (float x in Enumerable.Range(0, 34).Select(_ => (float)rng.NextDouble()).Where(x => MathF.Abs(x - 0.5f) > 0.22f)) Corn(mid, e.X(x), e.Y(0.86f) + 6 * U * (float)rng.NextDouble(), (110 + 90 * (MathF.Abs(x - 0.5f) - 0.2f) * 3) * U, 0.42f);
        e.Stir(new Falling(e, 18, new uint[] { 0xF0D070, 0xC89038 }, 9, 30, 8, 2, turning: true));
        var front = e.Sheet(1);
        foreach (var (x, h) in new[] { (0.0f, 190f), (0.09f, 130f), (1.0f, 200f), (0.92f, 140f) }) Corn(front, e.X(x), e.H + 6 * U, h * U, 0.24f);
        Brush.Wheat(front, x => e.Y(0.97f) - 10 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2), e.H + 18 * U, 14 * U, 26 * U, gold, (x, y) => 0.56f, rng, 0.3f, 0.8f);
        Build.Crow(front, e.X(0.90f), e.Y(0.90f), 1.5f * U, true, 0.3f);
    }

    static void Bog(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        float shore = e.Y(0.66f);
        var moon = V(e.X(0.40f), e.Y(0.23f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, shore, new Ramp(0x0A1C24, 0x143C3C, 0x2E6C54, 0x74A868, 0xD0DC90), 5, 0.06f);
        Brush.Moon(sky, moon.X, moon.Y, 44 * U, 0xFCFCD8, 0xB8E890, 200 * U, 0.7f, 0);
        Brush.Streaks(sky, e.Y(0.06f), e.Y(0.6f), new Ramp(0x103034, 0x24584C, 0x5C9468, 0xBCD890, 0xF8FCC8), 7, 0.42f, -1, 90 * U, 8 * U);
        var wood = new Ramp(0x060E10, 0x122222, 0x2A3C30, 0x546444, 0x98A468, 0xE0E4A0);
        var back = e.Sheet(0.14f);
        for (int i = 0; i < 12; i++) { float x = (float)rng.NextDouble(); if (MathF.Abs(x - 0.42f) < 0.12f) continue; Bare(back, V(e.X(x), shore + 4), -1.57f + ((float)rng.NextDouble() - 0.5f) * 0.4f, (60 + 40 * (float)rng.NextDouble()) * U, 6 * U, wood.Through(0x5C9468, 0.36f), rng, 0.36f, x < 0.4f ? 1 : -1, 2); }
        Brush.Slope(back, x => shore - 6 * U * N.V(x / (26 * U), 4, 2), shore + 3, wood.Through(0x5C9468, 0.3f), (x, y) => 0.4f, rng, 2, 5, 0.3f);
        Brush.Haze(back, shore - 70 * U, shore + 6, 0xA0CC88, 0.44f, 3);
        var mid = e.Sheet(0.4f);
        Brush.Water(mid, new[] { sky, back }, shore, e.H, new Ramp(0x0C2424, 0x1E4C40, 0x6CA070), 8, 1, 0.6f);
        // Lilies on the water.
        var leaf = new Ramp(0x0C2A1C, 0x20542C, 0x4C8C3C, 0xA0CC5C);
        for (int i = 0; i < 30; i++)
        {
            float t = MathF.Pow((float)rng.NextDouble(), 0.8f), x = e.X((float)rng.NextDouble()), y = shore + (6 + t * 90) * U, r = (4 + 15 * t) * U, cut = (float)rng.NextDouble() * MathF.Tau;
            for (int yy = (int)(-r * 0.4f); yy <= r * 0.4f; yy++) for (int xx = (int)-r; xx <= r; xx++)
                {
                    float u = xx / r, v = yy / (r * 0.4f), a = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(v, u) - cut, MathF.Tau));
                    if (u * u + v * v > 1 || a < 0.3f) continue;
                    mid.Set((int)x + xx, (int)y + yy, leaf[0.56f - v * 0.24f + (v > 0.7f ? -0.2f : 0) + (N.V(u * 3, v * 3, i) - 0.5f) * 0.2f]);
                }
            if (i % 4 == 0) Brush.Rose(mid, x, y - r * 0.24f, r * 0.36f + 1.4f, new Ramp(0x8A4A7A, 0xE8A0C8, 0xFFE8F4, 0xFFFFFF), V(-0.3f, -0.8f), rng, 0.66f);
        }
        Bare(mid, V(e.X(0.03f), e.Y(0.90f)), -1.25f, 190 * U, 25 * U, wood, rng, 0.26f, 1);
        Bare(mid, V(e.X(0.97f), e.Y(0.92f)), -1.9f, 200 * U, 27 * U, wood, rng, 0.24f, -1);
        for (int i = 0; i < 30; i++) { float x = e.X(i % 2 == 0 ? 0.3f * (float)rng.NextDouble() : 1 - 0.3f * (float)rng.NextDouble()), y = e.Y(0.05f + 0.3f * (float)rng.NextDouble()); if (!mid.Has((int)x, (int)y)) continue; for (int k = 0; k < (14 + 30 * rng.NextDouble()) * U; k++) mid.Set((int)(x + MathF.Sin(k * 0.2f)), (int)y + k, leaf[0.24f + 0.3f * N.H(k, i, 3)]); }
        e.Stir(new MistBanks(e, 12, shore, e.Y(0.98f), 0xC0E8A0, 0.16f, 6, 40 * U));
        e.Stir(new Fireflies(e, 30, e.X(0), e.Y(0.3f), e.X(1), e.Y(0.95f), 0xF8FFB0, 0xA0E040, 7));
        var front = e.Sheet(1);
        var reed = new Ramp(0x08161A, 0x163430, 0x34603C, 0x84A050, 0xE4E890);
        foreach (int k in new[] { 0, 1 })
            for (int i = 0; i < 26; i++)
            {
                float t = MathF.Pow((float)rng.NextDouble(), 1.4f) * 0.24f, x = e.X(k == 0 ? t - 0.02f : 1.02f - t), h = (50 + 70 * (float)rng.NextDouble()) * (1 - t * 2.4f) * U, bend = (k == 0 ? 1 : -1) * 0.3f * (float)rng.NextDouble();
                Brush.Blade(front, x, e.H + 4 * U, h, bend, reed, 0.5f, true);
                if (i % 4 != 0) continue;
                float cx = x + bend * h * 0.62f, cy = e.H + 4 * U - h * (1 - 0.2f * MathF.Abs(bend));
                for (int y = (int)(-14 * U); y < 0; y++) for (int q = (int)(-2.4f * U); q <= 2.4f * U; q++) front.Set((int)cx + q, (int)cy + y, new Ramp(0x20100A, 0x5A3018, 0xA86838)[0.5f - q / (2.4f * U) * 0.3f]);
            }
        Brush.Grass(front, x => e.Y(0.985f), e.H + 12 * U, 7 * U, 16 * U, reed, (x, y) => 0.4f, rng, 0.2f, 0.7f);
    }

    static void Eyrie(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var sky = e.Sheet(0);
        Brush.Overcast(sky, e.H, new Ramp(0x10142C, 0x222C4C, 0x445478, 0x7C90AC, 0xC4D4DC, 0xF8FCF4), 23, U * 1.0f, 0.75f, -0.06f, V(e.X(0.5f), e.Y(0.34f)), 1.2f);
        Brush.Glow(sky, e.X(0.5f), e.Y(0.32f), 170 * U, 150 * U, 0xE8F4FF, 0.5f);
        e.Stir(new Bolt(e, e.X(0.20f), 0, e.Y(0.62f), 0xE8F0FF));
        e.Stir(new Lightning(e, e.X(0.76f), e.Y(0.16f), 170 * U, 0xD8E4FF, 1.4f));
        var rock = new Ramp(0x0C0E1C, 0x1E2236, 0x3C4258, 0x68708A, 0xA0ACBC, 0xE4ECEC);
        for (int layer = 0; layer < 3; layer++)
        {
            var s = e.Sheet(0.12f + 0.2f * layer);
            // Needles of rock at both sides, the nearer ones bigger.
            var tops = Enumerable.Range(0, 7 - layer).Select(i => { int k = i % 2 == 0 ? -1 : 1; float d = 0.26f + 0.08f * layer + 0.3f * (float)rng.NextDouble(); return (X: e.X(0.5f + k * d), Y: e.Y(0.62f - (0.3f + 0.2f * layer) * d - 0.24f * (float)rng.NextDouble()), Wide: (15 + 11 * layer + 10 * (float)rng.NextDouble()) * U); }).ToArray();
            float foot = e.Y(0.72f + 0.08f * layer);
            Brush.Rock(s, 0, 0, e.W, e.H, (x, y) => y > foot + (N.F(x / (30 * U), 3, layer, 3) - 0.5f) * 22 * U || tops.Any(t => y > t.Y && MathF.Abs(x - t.X) < t.Wide * (0.16f + 0.95f * MathF.Pow((y - t.Y) / (e.H * 0.5f), 0.7f)) * (0.8f + 0.4f * N.V(y / (9 * U), t.X, 5))),
                rock.Through(0x90A4BC, 0.46f - 0.2f * layer), (x, y) => 0.40f + 0.24f * MathF.Exp(-Math.Max(0, y - foot) / (18 * U)) * (y > foot ? 1 : 0) - 0.05f * layer, V(0, -0.8f), 31 + layer, (15 + 5 * layer) * U, 1.8f);
            if (layer < 2) Brush.Haze(s, e.Y(0.55f), e.Y(0.9f), 0xA8B8CC, 0.5f, 4 + layer);
        }
        e.Stir(new Rain(e, 110, 0.5f, 0xC8D8EC, 380, 11, 0.4f));
        e.Stir(new Falling(e, 7, new uint[] { 0xF4F8FF, 0xA8C0E0 }, 26, 24, 16, 3, turning: true));
        // A nest of whole branches in front, a feather or two in it.
        var front = e.Sheet(1);
        var twig = new Ramp(0x120C10, 0x32241E, 0x644A32, 0xA07E54, 0xE4C890);
        for (int i = 0; i < 70; i++)
        {
            float x = (float)rng.NextDouble(), d = MathF.Abs(x - 0.5f) * 2, y = e.H - (2 + 46 * d * d * (float)rng.NextDouble()) * U, len = (26 + 40 * (float)rng.NextDouble()) * U, a = ((float)rng.NextDouble() - 0.5f) * 1.0f + (x < 0.5f ? 0.3f : -0.3f);
            Brush.Beam(front, V(e.X(x) - MathF.Cos(a) * len / 2, y - MathF.Sin(a) * len / 2), V(e.X(x) + MathF.Cos(a) * len / 2, y + MathF.Sin(a) * len / 2), (2.4f + 3 * (float)rng.NextDouble()) * U, twig, 0.3f + 0.3f * (float)rng.NextDouble(), -1, i);
        }
        e.Stir(new Rain(e, 40, 0.5f, 0xE0ECFF, 470, 15, 0.4f));
    }

    static void Glacier(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        float hz = e.Y(0.66f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x080E30, 0x142860, 0x2C5490, 0x6CA0C4, 0xC4E4EC), 5, 0.04f);
        sky.Each(0, (int)hz, e.W, e.H, (_, _) => Tone.Rgb(0x88B0D0));
        Brush.Stars(sky, e.Y(0.5f), 200, rng);
        // Northern lights: curtains hanging from a line that winds over the sky.
        sky.Over(0, 0, e.W, (int)hz, (x, y, was) =>
        {
            var c = was;
            for (int k = 0; k < 3; k++)
            {
                float line = e.Y(0.34f - 0.09f * k) + MathF.Sin(x / (46 * U) + k * 2.1f) * 22 * U + (N.F(x / (30 * U), k, 5, 3) - 0.5f) * 30 * U, up = (line - y) / ((80 + 30 * k) * U);
                if (up is < 0 or > 1) continue;
                float v = MathF.Pow(1 - up, 1.7f) * MathF.Min(1, up * 14) * (0.35f + 0.9f * N.V(x / (3.4f * U), k * 7, 9));
                c += (V3.One - c) * Tone.Mix(Tone.Rgb(0x50F0B0), Tone.Rgb(0xA060F0), up) * v * 0.85f;
            }
            return c;
        });
        var far = e.Sheet(0.12f);
        var rock = new Ramp(0x182448, 0x2C4474, 0x5074A4, 0x8CB0CC);
        Brush.Peaks(far, Brush.Range(hz + 8 * U, 5, 0.5f, (e.X(0.06f), 130 * U, 110 * U), (e.X(0.30f), 90 * U, 80 * U), (e.X(0.58f), 80 * U, 84 * U), (e.X(0.86f), 150 * U, 120 * U)), e.H, rock, SnowRamp, V(-0.6f, -0.5f), 5, hz + 30 * U, 30 * U, 0.5f);
        Brush.Haze(far, hz - 40 * U, hz + 30 * U, 0xB0D4E8, 0.5f, 5);
        var mid = e.Sheet(0.4f);
        float Drift(float x) => e.Y(0.76f) + (N.F(x / (40 * U), 1, 6, 3) - 0.5f) * 16 * U - 16 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2);
        var ice = new Ramp(0x1C4C8C, 0x3C8CC8, 0x8CD8F0, 0xE8FFFF, 0xFFFFFF);
        foreach (var (x, size, a) in new[] { (0.06f, 96f, -1.3f), (0.18f, 60f, -1.5f), (0.95f, 104f, -1.85f), (0.82f, 58f, -1.6f) }) Props.Cluster(mid, e.X(x), Drift(e.X(x)) + 12 * U, size * U, a, ice, V(x < 0.5f ? 0.6f : -0.6f, -0.6f), rng, 6, 0.46f);
        Brush.Slope(mid, Drift, e.H, SnowRamp, (x, y) => 0.74f - (y - Drift(x)) / (110 * U) * 0.4f + (N.F(x / (30 * U), y / (6 * U), 12, 3) - 0.5f) * 0.36f, rng, 3, 9, 0.12f);
        e.Stir(new Falling(e, 90, new uint[] { 0xFFFFFF, 0xD8ECFF }, 34, 46, 10, 2));
        e.Stir(new MistBanks(e, 8, e.Y(0.74f), e.Y(0.98f), 0xF0F8FF, 0.16f, 22, 40 * U));
        var front = e.Sheet(1);
        float Bank(float x) => e.H - (7 + 32 * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2.6f)) * U;
        foreach (var (x, size) in new[] { (0.03f, 60f), (0.97f, 64f), (0.14f, 34f), (0.87f, 34f) }) Props.Cluster(front, e.X(x), e.H + 2 * U, size * U, -1.57f, ice, V(x < 0.5f ? 0.6f : -0.6f, -0.6f), rng, 6, 0.4f);
        Brush.Slope(front, Bank, e.H, SnowRamp, (x, y) => 0.88f - (y - Bank(x)) / (46 * U) * 0.6f, rng, 3, 8, 0.1f);
        e.Stir(new Falling(e, 24, new uint[] { 0xFFFFFF }, 50, 70, 12, 3));
    }

    /// <summary>Highmeadow --lairs OUT.png [NAME,NAME... or all] [WxH] [ACROSS]: the storybook's pictures side by side.</summary>
    public static int Show(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "lairs.png", which = args.Length > 2 ? args[2] : "all";
        var size = (args.Length > 3 ? args[3] : "271x283").Split('x').Select(int.Parse).ToArray();
        int cols = args.Length > 4 ? int.Parse(args[4]) : 6;
        var names = Enumerable.Range(0, 4).Select(i => "farm" + i).Concat(Paints.Keys.Select(k => k.ToString())).ToList();
        if (which != "all") names = which.Split(',').Select(w => names.FirstOrDefault(n => n.Contains(w, StringComparison.OrdinalIgnoreCase)) ?? names[0]).ToList();
        int rows = (names.Count + cols - 1) / cols, w = size[0], h = size[1];
        var all = new Microsoft.Xna.Framework.Color[(w + 6) * cols * (h + 6) * rows];
        for (int i = 0; i < names.Count; i++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var pic = names[i].StartsWith("farm") ? Farm((Core.Season)(names[i][4] - '0'), w, h, new Core.Appearance()) : Of(Enum.Parse<Core.MonsterKind>(names[i]), w, h);
            Console.WriteLine($"{names[i]}: {clock.ElapsedMilliseconds} ms, {pic.Sheets.Count} sheets");
            var px = Proof.Show(pic, w, h, 2);
            for (int y = 0; y < h; y++) Array.Copy(px, y * w, all, ((i / cols) * (h + 6) + y) * (w + 6) * cols + i % cols * (w + 6), w);
        }
        Proof.Save(path, (w + 6) * cols, (h + 6) * rows, all);
        return 0;
    }
}
