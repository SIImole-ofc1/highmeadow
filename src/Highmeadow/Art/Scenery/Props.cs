using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Things that stand about in the storybook's pictures: pumpkins and sunflowers, webs and crystals, gears, skulls and toadstools.</summary>
public static class Props
{
    static V2 V(float x, float y) => new(x, y);

    /// <summary>A thin line, as solid as asked.</summary>
    public static void Line(Sheet s, V2 a, V2 b, V3 c, float k = 1, float wide = 1)
    {
        float n = Math.Max(1, V2.Distance(a, b) * 1.2f);
        for (int i = 0; i <= n; i++)
        {
            var p = V2.Lerp(a, b, i / n);
            for (int q = 0; q < Math.Max(1, (int)MathF.Round(wide)); q++)
                if (MathF.Abs(b.X - a.X) > MathF.Abs(b.Y - a.Y)) s.Lay((int)p.X, (int)p.Y + q, c, k);
                else s.Lay((int)p.X + q, (int)p.Y, c, k);
        }
    }

    /// <summary>A shape round a middle, painted from how each spot of it lies (-1 to 1 both ways).</summary>
    static void Ball(Sheet s, float cx, float cy, float rx, float ry, Func<float, float, V3?> paint)
    {
        for (int y = (int)MathF.Floor(cy - ry); y <= cy + ry; y++)
            for (int x = (int)MathF.Floor(cx - rx); x <= cx + rx; x++)
            {
                float u = (x + 0.5f - cx) / rx, v = (y + 0.5f - cy) / ry;
                if (u * u + v * v > 1) continue;
                if (paint(u, v) is { } c) s.Set(x, y, c);
            }
    }

    /// <summary>How light a round thing is at a spot, lit from one side.</summary>
    static float Turn(float u, float v, V2 light) => u * light.X + v * light.Y + 0.35f * MathF.Sqrt(MathF.Max(0, 1 - u * u - v * v));

    public static readonly Ramp Gourd = new(0x3A1210, 0x7E2C12, 0xC85A16, 0xF08C28, 0xFFBE54, 0xFFE8A0);
    static readonly Ramp Stalk = new(0x141C10, 0x2E3E1C, 0x5C6C2C, 0x9CA04A);

    /// <summary>A pumpkin with its ribs and stalk; with a face it's a lantern.</summary>
    public static void Pumpkin(Sheet s, float cx, float foot, float r, V2 light, int seed, Ramp? skin = null, bool face = false, float tone = 0.4f)
    {
        var p = skin ?? Gourd;
        float ry = r * (0.74f + 0.12f * N.H(seed, 1, 3)), cy = foot - ry * 0.94f;
        Ball(s, cx, cy, r, ry, (u, v) =>
        {
            float round = MathF.Sqrt(MathF.Max(0.02f, 1 - v * v)), a = MathF.Asin(Math.Clamp(u / round, -1, 1)), rib = MathF.Abs(MathF.Sin(a * 3.6f + 1.57f));
            // Nicks at the top and the foot where the ribs meet.
            if (v < -0.8f && rib < 0.24f) return null;
            float t = tone + Turn(u, v, light) * 0.4f + (rib - 0.55f) * 0.3f + (N.V(u * 7, v * 7, seed) - 0.5f) * 0.12f;
            if (face)
            {
                float fu = MathF.Abs(u + light.X * 0.08f), fv = v + 0.02f;
                bool eye = fu is > 0.18f and < 0.5f && fv is > -0.42f and < -0.06f && fv > -0.42f + MathF.Abs(fu - 0.3f) * 1.5f;
                float grin = 0.24f + 0.16f * (1 - fu * fu * 2.4f);
                bool mouth = fu < 0.62f && fv > grin - 0.1f && fv < grin + 0.17f - fu * 0.2f && !(MathF.Abs(MathF.Sin(u * 9)) > 0.86f && fv < grin + 0.02f);
                if (eye || mouth) return Tone.Mix(Tone.Rgb(0xFFF0A0), Tone.Rgb(0xFF9A2A), Math.Clamp(MathF.Abs(fv) * 1.6f, 0, 1));
            }
            return p[t];
        });
        Brush.Beam(s, V(cx, cy - ry * 0.8f), V(cx + r * 0.16f * (N.H(seed, 2, 3) < 0.5f ? -1 : 1), cy - ry * 1.32f), Math.Max(2, r * 0.2f), Stalk, 0.5f, -1, seed);
    }

    /// <summary>A sunflower on its stalk, looking at us.</summary>
    public static void Sunflower(Sheet s, float x, float foot, float h, float r, V2 light, Random rng, Ramp? petals = null, Ramp? green = null)
    {
        var yellow = petals ?? new Ramp(0x6A2E10, 0xB8641A, 0xF0A428, 0xFFD24A, 0xFFF3A8);
        var leaf = green ?? new Ramp(0x10201A, 0x20402A, 0x3E7034, 0x78A840, 0xC8DC70);
        float bend = ((float)rng.NextDouble() - 0.5f) * h * 0.16f;
        V2 Stem(float t) => V(x + bend * t * t, foot - h * t);
        for (int i = 0; i < 12; i++) Brush.Beam(s, Stem(i / 12f), Stem((i + 1.2f) / 12f), Math.Max(2, r * 0.18f), leaf, 0.44f, light.X, 3);
        foreach (var (t, side) in new[] { (0.36f, -1), (0.54f, 1), (0.7f, -1) })
        {
            var at = Stem(t);
            float len = r * 1.1f;
            for (int i = 0; i < len; i++)
            {
                float k = i / len, half = r * 0.42f * MathF.Sin(MathF.PI * MathF.Pow(k, 0.7f)) + 0.6f;
                for (int q = (int)-half; q <= half; q++) s.Set((int)(at.X + side * i), (int)(at.Y - len * 0.34f * k + k * k * len * 0.5f + q), leaf[0.42f - q / (half + 0.5f) * 0.24f + (q == 0 ? 0.2f : 0) + side * light.X * 0.1f]);
            }
        }
        var c = Stem(1);
        float turn = (float)rng.NextDouble();
        for (int y = (int)(-r * 1.05f); y <= r * 1.05f; y++)
            for (int xx = (int)(-r * 1.05f); xx <= r * 1.05f; xx++)
            {
                float d = MathF.Sqrt(xx * xx + y * y) / r, a = MathF.Atan2(y, xx) / MathF.Tau * 13 + turn;
                float back = MathF.Abs((a + 0.5f) - MathF.Floor(a + 0.5f) - 0.5f) * 2, front = MathF.Abs(a - MathF.Floor(a) - 0.5f) * 2;
                float lit = (xx * light.X + y * light.Y) / r * 0.2f;
                if (d < 0.40f) s.Set((int)c.X + xx, (int)c.Y + y, new Ramp(0x1E0E0A, 0x4A2412, 0x7E461C, 0xB87A30)[0.4f + lit * 1.6f + (N.H(xx, y, 3) - 0.5f) * 0.4f + (d > 0.3f ? 0.14f : 0)]);
                else if (d < 0.64f + 0.36f * (1 - front * front)) s.Set((int)c.X + xx, (int)c.Y + y, yellow[0.70f + lit - front * 0.24f - (0.56f - d) * 0.5f]);
                else if (d < 0.6f + 0.36f * (1 - back * back)) s.Set((int)c.X + xx, (int)c.Y + y, yellow[0.40f + lit]);
            }
    }

    /// <summary>A tulip: broad leaves, a stalk and its cup.</summary>
    public static void Tulip(Sheet s, float x, float foot, float h, Ramp cup, Ramp green, V2 light, Random rng)
    {
        float bend = ((float)rng.NextDouble() - 0.5f) * 0.5f;
        for (int i = 0; i < 3; i++) Leaf(s, V(x + (i - 1) * 2, foot), h * (0.55f + 0.25f * (float)rng.NextDouble()), (i - 1) * 0.6f + bend * 0.5f, h * 0.085f, green, 0.42f + 0.1f * (i - 1) * light.X);
        for (int i = 0; i < h; i++) { float k = i / h; s.Set((int)(x + bend * k * k * h * 0.3f), (int)(foot - i), green[0.5f]); s.Set((int)(x + bend * k * k * h * 0.3f) + 1, (int)(foot - i), green[0.3f]); }
        float cx = x + bend * h * 0.3f, cy = foot - h, r = h * 0.17f;
        for (int y = (int)(-r * 1.5f); y <= r; y++)
            for (int q = (int)-r; q <= r; q++)
            {
                float u = q / r, v = y / r;
                float half = v > 0 ? MathF.Sqrt(MathF.Max(0, 1 - v * v)) : 1 - 0.10f * v * v, tip = -1.05f - 0.45f * MathF.Abs(MathF.Cos(u * 3.4f));
                if (MathF.Abs(u) > half || v < tip) continue;
                s.Set((int)cx + q, (int)cy + y, cup[0.52f + Turn(u, v * 0.4f, light) * 0.3f + (MathF.Abs(MathF.Abs(u) - 0.42f) < 0.12f ? -0.12f : 0)]);
            }
    }

    /// <summary>One long broad leaf, bending over.</summary>
    static void Leaf(Sheet s, V2 at, float h, float bend, float wide, Ramp r, float tone)
    {
        for (int i = 0; i < h; i++)
        {
            float k = i / h, half = wide * MathF.Sin(MathF.PI * MathF.Min(1, 0.16f + k * 0.84f)) + 0.4f, cx = at.X + bend * k * k * h * 0.7f, cy = at.Y - i * (1 - 0.18f * k * MathF.Abs(bend));
            for (int q = (int)-half; q <= half; q++) s.Set((int)(cx + q), (int)cy, r[tone * (0.6f + 0.6f * k) + q / (half + 0.5f) * 0.1f]);
        }
    }

    /// <summary>A toadstool: its stalk with a ring, the cap with gills under it and spots on it.</summary>
    public static void Toadstool(Sheet s, float x, float foot, float h, float cap, Ramp skin, Ramp stalk, V2 light, int seed, float glow = 0)
    {
        float lean = (N.H(seed, 4, 9) - 0.5f) * h * 0.24f, cx = x + lean, cy = foot - h, ry = cap * 0.72f;
        for (int i = 0; i < h; i++)
        {
            float k = i / h, half = cap * (0.24f - 0.10f * MathF.Sin(k * MathF.PI) + 0.05f * (1 - k)), at = x + lean * k * k;
            for (int q = (int)-half; q <= half; q++) s.Set((int)(at + q), (int)(foot - i), stalk[0.46f + q / (half + 0.5f) * light.X * 0.3f - (k > 0.8f ? 0.2f : 0) + (N.V(q, i / 4f, seed) - 0.5f) * 0.14f]);
        }
        // Gills: the cap's underside, seen a little from below.
        Ball(s, cx, cy + ry * 0.05f, cap * 0.96f, ry * 0.34f, (u, v) => v < 0 ? null : stalk[(glow > 0 ? 0.86f : 0.34f) - v * 0.3f + (MathF.Sin(MathF.Atan2(v + 0.4f, u) * 26) > 0 ? 0.1f : -0.08f)]);
        Ball(s, cx, cy, cap, ry, (u, v) =>
        {
            if (v > 0.10f * (1 - u * u)) return null;
            float t = 0.36f + Turn(u, v, light) * 0.42f + (N.V(u * 4, v * 4, seed) - 0.5f) * 0.1f;
            // Spots, flatter towards the edge.
            for (int i = 0; i < 9; i++)
            {
                float a = N.H(i, 1, seed) * 2 - 1, b = -N.H(i, 2, seed) * 0.92f, q = 0.08f + 0.10f * N.H(i, 3, seed), sq = MathF.Sqrt(MathF.Max(0.1f, 1 - a * a));
                if ((u - a) * (u - a) / (q * q * sq) + (v - b * sq) * (v - b * sq) / (q * q * 0.7f) < 1) return Tone.Mix(skin[t + 0.36f], Tone.Rgb(0xFFF6E0), 0.62f);
            }
            return skin[t];
        });
    }

    /// <summary>A crystal: a six-sided shard with a light face, a dark one and a bright edge between.</summary>
    public static void Shard(Sheet s, V2 foot, V2 tip, float wide, Ramp r, V2 light, float tone = 0.5f)
    {
        var d = tip - foot;
        float len = d.Length();
        d /= len;
        var n = V(-d.Y, d.X);
        float side = V2.Dot(n, light) > 0 ? 1 : -1;
        for (int y = (int)(Math.Min(foot.Y, tip.Y) - wide); y <= Math.Max(foot.Y, tip.Y) + wide; y++)
            for (int x = (int)(Math.Min(foot.X, tip.X) - wide); x <= Math.Max(foot.X, tip.X) + wide; x++)
            {
                var p = V(x + 0.5f, y + 0.5f) - foot;
                float u = V2.Dot(p, d) / len, v = V2.Dot(p, n) / (wide / 2);
                if (u is < 0 or > 1) continue;
                float half = u > 0.74f ? (1 - u) / 0.26f : 0.82f + 0.18f * u / 0.74f;
                if (MathF.Abs(v) > half) continue;
                float w = v * side / half, t = tone + (w > 0.34f ? 0.30f : w > -0.3f ? 0.06f : -0.22f) + u * 0.18f;
                if (MathF.Abs(w - 0.34f) < 1.6f / wide) t += 0.3f;
                if (u > 0.74f && w <= 0.34f) t += 0.12f;
                s.Set(x, y, r[t]);
            }
    }

    /// <summary>A bunch of crystals growing out of one spot.</summary>
    public static void Cluster(Sheet s, float x, float y, float size, float up, Ramp r, V2 light, Random rng, int count = 6, float tone = 0.5f)
    {
        foreach (var (a, k) in Enumerable.Range(0, count).Select(i => (A: up + ((float)rng.NextDouble() - 0.5f) * 1.9f, K: 0.45f + 0.55f * (float)rng.NextDouble())).OrderBy(p => p.K))
            Shard(s, V(x + MathF.Cos(a + 1.57f) * size * 0.2f * ((float)rng.NextDouble() - 0.5f), y), V(x + MathF.Cos(a) * size * k, y + MathF.Sin(a) * size * k), size * (0.2f + 0.1f * (float)rng.NextDouble()), r, light, tone + ((float)rng.NextDouble() - 0.5f) * 0.14f);
    }

    /// <summary>A spider's wheel web, its threads sagging between the spokes.</summary>
    public static void Web(Sheet s, float cx, float cy, float r, uint colour, float k, int seed, int spokes = 15, float squash = 1)
    {
        var c = Tone.Rgb(colour);
        V2 At(float i, float d) { float a = (i + (N.H((int)i % spokes, 1, seed) - 0.5f) * 0.5f) / spokes * MathF.Tau; return V(cx + MathF.Cos(a) * d, cy + MathF.Sin(a) * d * squash); }
        for (int i = 0; i < spokes; i++) Line(s, V(cx, cy), At(i, r * (1.05f + 0.3f * N.H(i, 2, seed))), c, k);
        for (float d = r * 0.07f; d < r; d += r * (0.055f + 0.02f * d / r))
            for (int i = 0; i < spokes; i++)
            {
                // Torn here and there.
                if (N.H(i, (int)d, seed + 4) < 0.07f) continue;
                V2 a = At(i, d), b = At((i + 1) % spokes, d + r * 0.012f), m = (a + b) / 2;
                m += (V(cx, cy) - m) * 0.13f;
                Line(s, a, m, c, k * 0.8f);
                Line(s, m, b, c, k * 0.8f);
            }
    }

    /// <summary>A toothed wheel with spokes, turned a part of a tooth (0 to 1).</summary>
    public static void Gear(Sheet s, float cx, float cy, float r, int teeth, Ramp metal, V2 light, float turn = 0, float tone = 0.45f, int spokes = 5)
    {
        for (int y = (int)-r - 1; y <= r + 1; y++)
            for (int x = (int)-r - 1; x <= r + 1; x++)
            {
                float d = MathF.Sqrt(x * x + y * y) / r, a = MathF.Atan2(y, x) / MathF.Tau * teeth + turn;
                float f = MathF.Abs(a - MathF.Floor(a) - 0.5f) * 2;
                if (d > (f > 0.52f ? 1 : f > 0.38f ? 0.94f : 0.86f)) continue;
                float sp = (a / teeth + turn * 0) * spokes, g = MathF.Abs(sp - MathF.Floor(sp) - 0.5f) * 2;
                bool hole = d is > 0.30f and < 0.66f && (1 - g) * d > 0.12f;
                if (hole || d < 0.08f) continue;
                float lit = (x * light.X + y * light.Y) / (r * d + 0.01f);
                float t = tone + (d > 0.8f ? lit * 0.16f : d > 0.62f ? -lit * 0.12f + 0.05f : lit * 0.08f) + (N.V(x / 3f, y / 3f, 5) - 0.5f) * 0.14f;
                if (d is > 0.64f and < 0.70f || d is > 0.28f and < 0.33f) t += 0.16f;
                s.Set((int)cx + x, (int)cy + y, metal[t]);
            }
    }

    /// <summary>A skull looking at us, a little sunk in shadow.</summary>
    public static void Skull(Sheet s, float cx, float cy, float r, Ramp bone, V2 light, float tone = 0.55f, uint eyes = 0)
    {
        for (int y = (int)-r; y <= r * 1.25f; y++)
            for (int x = (int)-r; x <= r; x++)
            {
                float u = x / r, v = y / r;
                bool dome = u * u + v * v < 1 && v < 0.62f, jaw = MathF.Abs(u) < 0.56f && v is >= 0.4f and < 1.2f;
                if (!dome && !jaw) continue;
                float ex = MathF.Abs(u) - 0.42f, ey = v - 0.16f;
                bool socket = ex * ex + ey * ey < 0.075f, nose = MathF.Abs(u) < 0.13f * (v - 0.3f) / 0.2f && v is > 0.34f and < 0.56f, teeth = v > 0.8f && (MathF.Abs(u * 5) - MathF.Floor(MathF.Abs(u * 5)) < 0.28f || v < 0.88f);
                if (socket && eyes != 0 && ex * ex + ey * ey < 0.02f) { s.Set((int)cx + x, (int)cy + y, Tone.Rgb(eyes)); continue; }
                s.Set((int)cx + x, (int)cy + y, bone[socket || nose || teeth ? 0.04f : tone + Turn(u, v, light) * 0.34f]);
            }
    }

    /// <summary>A mossy boulder.</summary>
    public static void Boulder(Sheet s, float cx, float foot, float rx, float ry, Ramp rock, V2 light, int seed, float tone = 0.4f, Ramp? moss = null)
    {
        bool In(float x, float y)
        {
            float u = (x - cx) / rx, v = (y - foot + ry * 0.8f) / ry, a = MathF.Atan2(v, u);
            return y <= foot && u * u + v * v < 0.72f + 0.36f * N.L(MathF.Cos(a) * 2 + 4, MathF.Sin(a) * 2 + 4, seed);
        }
        Brush.Rock(s, (int)(cx - rx * 1.2f), (int)(foot - ry * 2.2f), (int)(cx + rx * 1.2f), (int)foot + 1, (x, y) => In(x, y), rock, (x, y) => tone + Turn((x - cx) / rx, (y - foot + ry * 0.8f) / ry, light) * 0.3f, light, seed, Math.Max(5, rx * 0.8f), 0.9f);
        if (moss != null)
            for (int x = (int)(cx - rx * 1.2f); x < cx + rx * 1.2f; x++)
            {
                int y = (int)(foot - ry * 2.2f);
                while (y < foot && !In(x, y)) y++;
                for (int k = 0; k < ry * (0.2f + 0.5f * N.V(x / 5f, 2, seed)); k++) if (In(x, y + k)) s.Set(x, y + k, moss[0.62f - k / ry * 0.6f + (N.H(x, y + k, seed) - 0.5f) * 0.2f]);
            }
    }
}
