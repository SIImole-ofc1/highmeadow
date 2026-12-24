using Highmeadow.Engine;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// The brushes the pictures are painted with: skies and clouds, light and mist, land and water, leaves, grass,
/// stone and wood. They all lay down small flat dabs of colour in clumps, the way pixel art is painted by hand.
/// </summary>
public static class Brush
{
    // ───────────────────────── Sky ─────────────────────────

    /// <summary>A sky from its top down to the horizon, in soft bands that waver a little.</summary>
    public static void Sky(Sheet s, float horizon, Ramp r, int seed, float waver = 0.05f)
    {
        s.Each(0, 0, s.W, (int)horizon + 2, (x, y) =>
        {
            float t = y / horizon + (N.F(x / 150f, y / 14f, seed, 3) - 0.5f) * waver;
            return r[t];
        });
    }

    public static void Stars(Sheet s, float horizon, int count, Random rng, uint colour = 0xF4F0E0)
    {
        var c = Tone.Rgb(colour);
        for (int i = 0; i < count; i++)
        {
            int x = rng.Next(s.W), y = (int)(rng.NextDouble() * horizon);
            float k = (0.25f + 0.75f * MathF.Pow((float)rng.NextDouble(), 3)) * (1 - 0.8f * y / horizon);
            s.Tint(x, y, c, k);
            if (k > 0.8f && rng.NextDouble() < 0.4)
            {
                s.Tint(x - 1, y, c, 0.35f); s.Tint(x + 1, y, c, 0.35f); s.Tint(x, y - 1, c, 0.35f); s.Tint(x, y + 1, c, 0.35f);
            }
        }
    }

    /// <summary>The sun or the moon: a disc with light round it.</summary>
    public static void Disc(Sheet s, float cx, float cy, float r, uint colour, uint glow, float reach, float k)
    {
        var c = Tone.Rgb(colour);
        Glow(s, cx, cy, reach, reach, glow, k);
        for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
            for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                if (V2.Distance(new(x + 0.5f, y + 0.5f), new(cx, cy)) < r) s.Tint(x, y, c, 1);
    }

    /// <summary>Light added round a point: brightest in the middle, gone at the edge.</summary>
    public static void Glow(Sheet s, float cx, float cy, float rx, float ry, uint colour, float k, float power = 2)
    {
        var c = Tone.Rgb(colour);
        s.Over((int)(cx - rx), (int)(cy - ry), (int)(cx + rx) + 1, (int)(cy + ry) + 1, (x, y, was) =>
        {
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, d = 1 - MathF.Sqrt(dx * dx + dy * dy);
            if (d <= 0) return was;
            d = MathF.Pow(d, power) * k;
            return was + (V3.One - was) * c * d;
        });
    }

    /// <summary>Lamplight falling on what's painted: it brings out the things' own colours, warmed by the lamp.</summary>
    public static void Lamp(Sheet s, float cx, float cy, float rx, float ry, uint colour, float k, Func<int, int, float>? shade = null)
    {
        var c = Tone.Rgb(colour);
        s.Over((int)(cx - rx), (int)(cy - ry), (int)(cx + rx) + 1, (int)(cy + ry) + 1, (x, y, was) =>
        {
            float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, d = 1 - MathF.Sqrt(dx * dx + dy * dy);
            if (d <= 0) return was;
            d = d * d * (3 - 2 * d) * k * (shade?.Invoke(x, y) ?? 1);
            return V3.Min(V3.One, was + (was * 2.4f + new V3(0.05f)) * c * d);
        });
    }

    /// <summary>
    /// A heaped summer cloud: big puffs with smaller ones growing out of them, lit from one side, its underside in
    /// shadow and flat. The colours of the ramp run from the shadow to the light.
    /// </summary>
    public static void Cumulus(Sheet s, float x0, float x1, float baseY, float topY, Ramp r, V3 light, int seed, float puff, int tones = 7, float solid = 1)
    {
        var rng = new Random(seed);
        float Rnd() => (float)rng.NextDouble();
        light = V3.Normalize(light);
        float w = x1 - x0, h = baseY - topY, mx = (x0 + x1) / 2, my = (topY + baseY) / 2;
        // Two or three towers of different heights make the outline.
        var towers = Enumerable.Range(0, 2 + rng.Next(3)).Select(i => (At: 0.24f + 0.52f * Rnd(), Wide: 0.16f + 0.2f * Rnd(), High: i == 0 ? 1 : 0.45f + 0.45f * Rnd())).ToArray();
        float Top(float u)
        {
            float best = 0.22f * MathF.Sin(MathF.PI * Math.Clamp(u, 0, 1));
            foreach (var t in towers)
            {
                float d = (u - t.At) / t.Wide;
                best = Math.Max(best, t.High * MathF.Exp(-d * d * 1.3f));
            }
            // (Rounded off at both ends, or it would look cut.)
            float End(float v) { v = 1 - Math.Clamp(v / 0.34f, 0, 1); return MathF.Pow(1 - v * v, 0.8f); }
            return best * End(u) * End(1 - u);
        }
        var ps = new List<(float X, float Y, float Z, float R)>();
        for (float y = baseY; y > topY - puff; y -= puff * 0.6f)
            for (float x = x0; x < x1; x += puff * 0.75f)
            {
                float px = x + (Rnd() - 0.5f) * puff, py = y + (Rnd() - 0.5f) * puff * 0.8f, u = (px - x0) / w;
                float top = baseY - h * Top(u);
                if (py < top + puff * 0.35f) continue;
                float inside = Math.Clamp((py - top) / (puff * 2.5f), 0, 1);
                ps.Add((px, py, (py - topY) / h * puff * 1.6f + Rnd() * puff * 0.9f, puff * (0.5f + 0.35f * inside + 0.35f * Rnd())));
            }
        int big = ps.Count;
        for (int gen = 0, from = 0; gen < 2; gen++)
        {
            int to = ps.Count;
            for (int i = from; i < to; i++)
            {
                var p = ps[i];
                if (p.R < 2.4f) continue;
                for (int k = 0; k < 4; k++)
                {
                    float a = -MathF.PI * (0.02f + 0.96f * Rnd()), far = p.R * (0.7f + 0.25f * Rnd());
                    ps.Add((p.X + MathF.Cos(a) * far, p.Y + MathF.Sin(a) * far * 0.95f, p.Z + p.R * (0.1f + 0.35f * Rnd()), p.R * (0.3f + 0.25f * Rnd())));
                }
            }
            from = to;
        }
        int bw = s.W, bh = s.H;
        var zb = new float[bw * bh];
        var tn = new float[bw * bh];
        Array.Fill(zb, float.MinValue);
        foreach (var p in ps)
        {
            int ax = Math.Max(0, (int)(p.X - p.R - 3)), bx = Math.Min(bw - 1, (int)(p.X + p.R + 3)), ay = Math.Max(0, (int)(p.Y - p.R - 3)), by = Math.Min(bh - 1, (int)(p.Y + p.R + 3));
            float wob = Math.Min(3.5f, p.R * 0.35f);
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    float qx = x + (N.V(x / 3.4f, y / 3.4f, seed + 5) - 0.5f) * 2 * wob, qy = y + (N.V(x / 3.4f, y / 3.4f, seed + 6) - 0.5f) * 2 * wob;
                    float nx = (qx - p.X) / p.R, ny = (qy - p.Y) / p.R, d = nx * nx + ny * ny;
                    if (d >= 1) continue;
                    float nz = MathF.Sqrt(1 - d), z = p.Z + nz * p.R;
                    int i = y * bw + x;
                    if (z <= zb[i]) continue;
                    zb[i] = z;
                    float local = nx * light.X + ny * light.Y + nz * light.Z * 0.6f;
                    float whole = (x - mx) / (w / 2) * light.X + (y - my) / (h / 2) * light.Y;
                    float under = N.Smooth(baseY - h * 0.34f, baseY + puff * 0.3f, y);
                    tn[i] = 0.44f + local * 0.34f + whole * 0.24f - under * 0.34f;
                }
        }
        // The underside is nearly flat and closed: no holes between the lowest puffs.
        float Under(int x) => baseY + (N.F(x / (puff * 2.2f), 3, seed, 3) - 0.5f) * puff * 0.8f;
        for (int x = Math.Max(0, (int)x0); x < Math.Min(bw, x1); x++)
        {
            int first = -1, last = -1;
            for (int y = 0; y < Math.Min(bh, baseY + 1); y++) if (zb[y * bw + x] > float.MinValue) { if (first < 0) first = y; last = y; }
            if (first < 0) continue;
            for (int y = first; y < Math.Min(bh, Under(x) + 1); y++)
                if (zb[y * bw + x] == float.MinValue) { zb[y * bw + x] = 0; tn[y * bw + x] = 0.16f + (N.V(x / 9f, y / 3f, seed + 12) - 0.5f) * 0.2f; }
        }
        for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw; x++)
            {
                int i = y * bw + x;
                if (zb[i] == float.MinValue || y > Under(x)) continue;
                float t = tn[i] + (N.V(x / 2.2f, y / 2.2f, seed + 9) - 0.5f) * 0.12f;
                t = (MathF.Floor(Math.Clamp(t, 0, 0.999f) * tones) + 0.5f) / tones;
                s.Lay(x, y, r[t], solid);
            }
    }

    /// <summary>
    /// A sky full of torn cloud: dark overhead, thinning towards the horizon, with the light catching the edges.
    /// </summary>
    public static void Overcast(Sheet s, float horizon, Ramp r, int seed, float scale = 1, float contrast = 0.55f, float light = 0, V2? sun = null, float reach = 1)
    {
        s.Each(0, 0, s.W, (int)horizon + 2, (x, y) =>
        {
            float down = y / horizon;
            // Clouds get smaller and flatter towards the horizon.
            float persp = 0.55f + 1.6f * down;
            float wx = x / (96f * scale), wy = (float)Math.Pow(down, 1.5) * horizon / (34f * scale);
            float bend = N.F(wx * 1.3f, wy * 1.1f, seed + 31, 3) - 0.5f;
            float d = N.F(wx * persp + bend * 1.2f, wy + bend * 0.9f, seed, 5);
            float under = N.F(wx * persp + bend * 1.2f, wy + bend * 0.9f + 0.16f, seed, 5);
            float t = 0.06f + 0.86f * MathF.Pow(down, 1.35f) + (0.5f - d) * contrast * (0.55f + 0.9f * MathF.Sin(down * MathF.PI)) + (d - under) * 1.1f * (0.3f + down) + light;
            if (sun is { } at)
            {
                float sd = V2.Distance(new(x, y * 1.25f), new(at.X, at.Y * 1.25f)) / (s.W * 0.42f * reach);
                t += Math.Max(0, 1 - sd) * (0.62f - d) * 1.6f;
            }
            t += (N.V(x / 2.6f, y / 1.7f, seed + 77) - 0.5f) * 0.035f;
            return r[t];
        });
    }

    /// <summary>
    /// Long thin clouds lying across an evening or morning sky, their undersides lit by a sun that's below them (or
    /// their tops, with lit less than 0). The ramp runs from their shaded to their lit side.
    /// </summary>
    public static void Streaks(Sheet s, float y0, float y1, Ramp r, int seed, float cover = 0.5f, float lit = 1, float wide = 120, float thick = 9)
    {
        s.Over(0, (int)y0, s.W, (int)y1, (x, y, was) =>
        {
            float down = (y - y0) / (y1 - y0), flat = thick * (1.5f - down);
            float bend = (N.F(x / (wide * 1.7f), y / (flat * 5), seed + 3, 3) - 0.5f) * 1.7f;
            float Dense(float yy) => N.F(x / wide + bend, yy / flat + bend * 0.7f, seed, 5) - (1 - cover) * 0.62f - 0.1f - 0.2f * MathF.Pow(MathF.Abs(down * 2 - 1), 3);
            float d = Dense(y);
            if (d <= 0) return was;
            float edge = d - Dense(y + lit * flat * 0.4f);
            float t = 0.32f + edge * 3.1f - d * 0.8f + down * 0.24f + (N.V(x / 3f, y / 1.5f, seed + 5) - 0.5f) * 0.1f;
            return Tone.Mix(was, r[t], N.Smooth(0, 0.1f, d));
        });
    }

    /// <summary>A crescent (or, with bite 0, a full) moon with its seas and a ring of light round it.</summary>
    public static void Moon(Sheet s, float cx, float cy, float r, uint colour, uint glow, float reach, float k, float bite = 0.5f, float lean = 0.5f)
    {
        Glow(s, cx, cy, reach, reach, glow, k, 2.4f);
        var c = Tone.Rgb(colour);
        float bx = cx + MathF.Cos(lean) * r * 1.5f * (1.35f - bite), by = cy - MathF.Sin(lean) * r * 1.5f * (1.35f - bite);
        for (int y = (int)(cy - r); y <= cy + r; y++)
            for (int x = (int)(cx - r); x <= cx + r; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy > r * r) continue;
                bool dark = bite > 0 && (x - bx) * (x - bx) + (y - by) * (y - by) < r * r * 1.1f;
                float sea = N.F(x / (r * 0.5f), y / (r * 0.5f), 61, 3);
                s.Set(x, y, dark ? Tone.Mix(s.Get(x, y), c, 0.1f) : Tone.Mix(c, Tone.Rgb(glow) * 0.8f, sea > 0.56f ? 0.34f : 0));
            }
    }

    /// <summary>Shafts of light from a point: brighter and darker ones side by side, fading as they go.</summary>
    public static void Rays(Sheet s, float sx, float sy, float from, float to, float reach, uint colour, float k, int seed, float fine = 9)
    {
        var c = Tone.Rgb(colour);
        s.Over((x, y, was) =>
        {
            float dx = x - sx, dy = y - sy, d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > reach || d < 1) return was;
            float a = MathF.Atan2(dy, dx);
            if (a < from || a > to) return was;
            float edge = N.Smooth(from, from + 0.12f, a) * N.Smooth(to, to - 0.12f, a);
            float v = N.Smooth(0.42f, 0.72f, N.F(a * fine, 0.5f, seed, 3)) * edge * (1 - d / reach) * N.Smooth(0, reach * 0.12f, d);
            return was + (V3.One - was) * c * (v * k);
        });
    }

    /// <summary>Mist lying over what's painted, thickest in the middle of a band.</summary>
    public static void Haze(Sheet s, float y0, float y1, uint colour, float k, int seed, float patchy = 0.6f)
    {
        var c = Tone.Rgb(colour);
        s.Over(0, (int)y0, s.W, (int)y1, (x, y, was) =>
        {
            float v = MathF.Sin(Math.Clamp((y - y0) / (y1 - y0), 0, 1) * MathF.PI);
            float n = 1 - patchy + patchy * 2 * N.F(x / 70f, y / 13f, seed, 4);
            return Tone.Mix(was, c, Math.Clamp(v * k * n, 0, 1));
        });
    }

    /// <summary>Colour thickening downwards from one height to another: deep valleys, the foot of a hill, the dark at the bottom.</summary>
    public static void Sink(Sheet s, float y0, float y1, uint colour, float k, float power = 1)
    {
        var c = Tone.Rgb(colour);
        s.Over(0, (int)Math.Min(y0, y1), s.W, s.H, (x, y, was) =>
        {
            float t = Math.Clamp((y - y0) / (y1 - y0), 0, 1);
            return Tone.Mix(was, c, MathF.Pow(t, power) * k);
        });
    }

    // ───────────────────────── Land ─────────────────────────

    /// <summary>
    /// Land under a skyline, painted in flat dabs: the shade of each comes from tone (0 dark to 1 light), and dabs grow
    /// from fine at the top to broad at the bottom.
    /// </summary>
    public static void Slope(Sheet s, Func<float, float> top, float bottom, Ramp r, Func<float, float, float> tone, Random rng, float dab0 = 2, float dab1 = 6, float rough = 0.2f, float slant = 0)
    {
        int h = s.H, w = s.W;
        var line = new float[w];
        float min = float.MaxValue;
        for (int x = 0; x < w; x++) min = Math.Min(min, line[x] = top(x));
        for (int x = 0; x < w; x++)
            for (int y = Math.Max(0, (int)line[x]); y < Math.Min(h, bottom); y++)
                s.Set(x, y, r[tone(x, y)]);
        float area = Math.Max(1, (bottom - min) * w), size = (dab0 + dab1) / 2;
        int n = (int)(area / (size * 1.1f));
        for (int i = 0; i < n; i++)
        {
            float x = (float)rng.NextDouble() * w, y = min + (float)rng.NextDouble() * (bottom - min);
            int cx = Math.Clamp((int)x, 0, w - 1);
            if (y < line[cx]) continue;
            float down = Math.Clamp((y - line[cx]) / Math.Max(1, bottom - line[cx]), 0, 1);
            float len = (dab0 + (dab1 - dab0) * down) * (0.6f + 0.8f * (float)rng.NextDouble());
            var c = r[tone(x, y) + ((float)rng.NextDouble() - 0.5f) * rough];
            int thick = len > 7 && rng.NextDouble() < 0.4 ? 2 : 1;
            for (int k = 0; k < len; k++)
            {
                int px = (int)(x - len / 2 + k), py = (int)(y + (k - len / 2) * slant);
                if (px < 0 || px >= w) continue;
                for (int q = 0; q < thick; q++) if (py + q >= line[px] && py + q < bottom) s.Set(px, py + q, c);
            }
        }
    }

    /// <summary>
    /// The skyline of a mountain range: summits (where, how high above the base, how wide at the foot), their ridges
    /// broken up. A pointed top, steeper near it, as real ones are.
    /// </summary>
    public static Func<float, float> Range(float baseY, int seed, float rough, params (float X, float High, float Wide)[] tops) => x =>
    {
        float best = 0;
        foreach (var (px, high, wide) in tops)
        {
            float d = MathF.Abs(x - px) / wide;
            if (d >= 1) continue;
            float slope = MathF.Pow(1 - d, 1.35f);
            slope += (N.R(x / (wide * 0.34f), px, seed, 4) - 0.5f) * rough * d * (1 - d) * 3.2f;
            best = MathF.Max(best, high * slope);
        }
        return baseY - best - (N.V(x / 3.4f, 7, seed + 5) - 0.5f) * 2.4f;
    };

    /// <summary>
    /// Mountains under a skyline: spurs and gullies running down from it, one side in the light and the other in shade,
    /// and snow lying on what isn't too steep above a height.
    /// </summary>
    public static void Peaks(Sheet s, Func<float, float> top, float bottom, Ramp rock, Ramp snow, V2 light, int seed, float snowTo, float scale = 40, float tone = 0.5f)
    {
        var line = new float[s.W];
        for (int x = 0; x < s.W; x++) line[x] = top(x);
        // The summits: every place on the skyline that nothing nearby stands above.
        var tops = new List<(float X, float Y)>();
        int near = Math.Max(4, (int)(scale * 0.42f));
        for (int x = 0; x < s.W; x++)
        {
            bool best = true;
            for (int k = Math.Max(0, x - near); k <= Math.Min(s.W - 1, x + near) && best; k++) best = line[k] > line[x] || line[k] == line[x] && k >= x;
            if (best) tops.Add((x, line[x]));
        }
        s.Each(0, 0, s.W, (int)bottom, (x, y) =>
        {
            if (y < line[x]) return null;
            // Which summit's slope this is: the one it lies most steeply under.
            float px = 0, py = 0, least = float.MaxValue;
            foreach (var (tx, ty) in tops)
            {
                float d = MathF.Abs(x - tx) / (y - ty + scale * 0.5f);
                if (y - ty > -scale * 0.4f && d < least) (least, px, py) = (d, tx, ty);
            }
            if (least == float.MaxValue) (px, py) = (x, line[x]);
            float down = MathF.Max(0, y - py) + scale * 0.32f;
            // Spurs run down from it and spread; two smaller sets of ribs ride on them. All of them break here and there.
            float jag = (N.L(x / (scale * 0.55f) + 0.3f * y / scale, y / (scale * 0.42f), seed + 4) - 0.5f) * 0.62f + (N.L(x / (scale * 0.2f), y / (scale * 0.17f), seed + 5) - 0.5f) * 0.3f;
            float u = (x - px) / (down * 0.62f + scale * 0.25f);
            float side = 0, h = 0;
            for (int k = 0; k < 3; k++)
            {
                float w = u * (1.25f + k * 1.9f) + jag * (1 + k * 0.7f) + N.H((int)px, k, seed) * 3 + (k == 0 ? 0 : down / (scale * (3.4f - k)) * (k == 1 ? 1 : -1));
                float f = w - MathF.Floor(w), ridge = 0.42f + 0.2f * (N.H((int)MathF.Floor(w), k, seed + 6) - 0.5f);
                // A face towards the light and one away from it, meeting in a sharp edge.
                float face = f < ridge ? -1 : 1;
                float amp = (k == 0 ? 1 : k == 1 ? 0.52f : 0.30f) * Math.Min(1, down / (scale * (0.9f - k * 0.2f)));
                side += face * light.X * amp;
                h += (f < ridge ? f / ridge : (1 - f) / (1 - ridge)) * amp;
            }
            float lean = Math.Clamp((x - px) / down, -1, 1) * light.X;
            float t = tone + side * 0.155f + lean * 0.17f + (N.V(x / 1.7f, y / 1.7f, seed + 9) - 0.5f) * 0.07f;
            // Snow keeps to the gentler ground and the hollows; rock stands out on the ribs and steep faces, in ledges.
            float ledge = N.F(x / (scale * 0.34f), (y + (x - px) * 0.35f) / (scale * 0.11f), seed + 11, 3) - 0.5f;
            float melt = (y - snowTo) / (scale * 1.7f) + ledge * 2.1f + (h - 1.0f) * 0.34f - side * 0.20f - 0.12f;
            return melt < 0 ? snow[t + 0.10f] : rock[t - 0.04f + ledge * 0.3f];
        });
    }

    /// <summary>
    /// Bare rock: broken into blocks, each with faces of its own turned to the light or away from it, and dark cracks
    /// between. tall stretches the blocks upright (cliffs) or flat (ledges).
    /// </summary>
    public static void Rock(Sheet s, int x0, int y0, int x1, int y1, Func<int, int, bool> inside, Ramp r, Func<int, int, float> tone, V2 light, int seed, float size = 22, float tall = 1.6f)
    {
        (float Near, float Next, int Id, float Dx, float Dy) Cell(float x, float y, int sd)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float d1 = 9, d2 = 9, bx = 0, by = 0;
            int id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float cx = ix + i + 0.15f + 0.7f * N.H(ix + i, iy + j, sd), cy = iy + j + 0.15f + 0.7f * N.H(ix + i, iy + j, sd + 1);
                    // (Measured along slanting axes, so the blocks have straight sides.)
                    float ex = x - cx, ey = y - cy, d = MathF.Max(MathF.Abs(ex * 0.94f + ey * 0.34f), MathF.Abs(ey * 0.94f - ex * 0.34f)) * 0.75f + (MathF.Abs(ex) + MathF.Abs(ey)) * 0.22f;
                    if (d < d1) { (d2, d1) = (d1, d); (bx, by) = (ex, ey); id = (ix + i) * 7919 + (iy + j) * 104729; }
                    else if (d < d2) d2 = d;
                }
            return (d1, d2, id, bx, by);
        }
        s.Each(x0, y0, x1, y1, (x, y) =>
        {
            if (!inside(x, y)) return null;
            float wx = x / size + (N.F(x / (size * 0.9f), y / (size * 0.9f), seed + 1, 3) - 0.5f) * 0.7f, wy = y / (size * tall) + (N.F(x / (size * 0.9f) + 9, y / (size * 0.9f), seed + 2, 3) - 0.5f) * 0.7f;
            var a = Cell(wx, wy, seed);
            var b = Cell(wx * 2.6f + 3, wy * 2.8f, seed + 7);
            float t = tone(x, y) + ((N.H(a.Id, 1, seed) - 0.5f) * light.X + (N.H(a.Id, 2, seed) - 0.7f) * light.Y) * 0.42f + ((N.H(b.Id, 1, seed) - 0.5f) * light.X + (N.H(b.Id, 2, seed) - 0.5f) * light.Y) * 0.30f;
            t += (a.Dx * light.X + a.Dy * light.Y) * 0.24f + (b.Dx * light.X + b.Dy * light.Y) * 0.12f + (N.V(x / 1.8f, y / 1.8f, seed + 9) - 0.5f) * 0.07f;
            if (a.Next - a.Near < 0.055f) t -= 0.2f;
            else if (b.Next - b.Near < 0.06f) t -= 0.09f;
            return r[t];
        });
    }

    /// <summary>A line of hills across the picture.</summary>
    public static Func<float, float> Ridge(float baseY, float amp, float width, int seed, int octaves = 4, float gain = 0.5f)
        => x => baseY - (N.F(x / width, 0.5f, seed, octaves, gain) - 0.5f) * 2 * amp;

    /// <summary>
    /// A wide valley seen from above: fields in a patchwork that shrinks away to the horizon, hedges and trees along
    /// them, and cloud shadows lying across (light says how sunny a spot is: 0 to 1).
    /// </summary>
    public static void Fields(Sheet s, float horizon, float bottom, float vx, float tall, Ramp[] crops, Ramp hedge, Func<float, float, float> light, int seed, float size = 60, uint air = 0x8FA0B0, float airK = 0.75f)
    {
        var a = Tone.Rgb(air);
        float Cell(float wx, float wz, out float edge, out int id)
        {
            // Rows of fields of uneven width, each row pushed along a little.
            float jz = wz / (size * 0.8f) + (N.V(wx / 230f, wz / 230f, seed + 3) - 0.5f) * 1.4f;
            int row = (int)MathF.Floor(jz);
            float jx = wx / (size * (0.9f + 0.9f * N.H(row, 7, seed))) + N.H(row, 3, seed) * 9 + (N.V(wx / 180f + 9, wz / 180f, seed + 4) - 0.5f) * 1.2f;
            int col = (int)MathF.Floor(jx);
            float ex = Math.Min(jx - col, 1 - (jx - col)), ez = Math.Min(jz - row, 1 - (jz - row));
            edge = Math.Min(ex, ez);
            id = row * 131 + col;
            return N.H(col, row, seed + 9);
        }
        s.Each(0, (int)horizon, s.W, (int)bottom, (x, y) =>
        {
            float dy = y + 0.5f - horizon;
            float z = tall / dy * 100, wx = (x - vx) * z / 100;
            float v = Cell(wx, z * 1.6f, out float edge, out int id);
            var crop = crops[(int)(N.H(id, 11, seed) * crops.Length) % crops.Length];
            float lit = light(x, y);
            // Furrows, once they're near enough to see.
            float near = N.Smooth(0.16f, 0.5f, dy / (bottom - horizon));
            float rows = N.H(id, 5, seed) < 0.5 ? wx : wx * 0.4f + z * 1.3f;
            float t = 0.22f + 0.6f * lit + (v - 0.5f) * 0.16f + (MathF.Sin(rows * 0.9f) > 0.2f ? 0.05f : -0.05f) * near + (N.V(x / 3f, y / 1.5f, seed + 21) - 0.5f) * 0.1f;
            var c = crop[t];
            float wide = 0.035f + 0.05f * N.V(wx / 9f, z / 9f, seed + 14);
            if (edge < wide) c = hedge[0.1f + 0.55f * lit + (N.V(x / 1.6f, y / 1.6f, seed + 22) - 0.5f) * 0.4f];
            return Tone.Mix(c, a, airK * MathF.Exp(-dy / ((bottom - horizon) * 0.24f)));
        });
    }

    // ───────────────────────── Leaves and grass ─────────────────────────

    static readonly (int X, int Y)[][] LeafShapes =
    {
        new[] { (0, 0) },
        new[] { (0, 0), (1, 0) },
        new[] { (0, 0), (0, 1) },
        new[] { (0, 0), (1, 0), (0, 1) },
        new[] { (0, 0), (1, 0), (1, 1) },
        new[] { (0, 0), (1, 0), (0, 1), (1, 1) },
        new[] { (0, 0), (1, 0), (2, 0), (1, 1) },
        new[] { (0, 0), (1, 1), (1, 0), (2, 1) },
        new[] { (0, 1), (1, 0), (1, 1), (2, 0) },
        new[] { (0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1), (1, 2) },
        new[] { (1, 0), (0, 1), (1, 1), (2, 1), (1, 2), (3, 1), (2, 2) },
    };

    /// <summary>One leaf, or a few together, as big as asked (0 a speck, 1 a broad leaf).</summary>
    public static void Leaf(Sheet s, float x, float y, V3 c, Random rng, float size)
    {
        int most = (int)Math.Clamp(2 + size * 9, 1, LeafShapes.Length), least = (int)Math.Clamp(size * 7 - 1, 0, most - 1);
        var shape = LeafShapes[rng.Next(least, most)];
        bool flip = rng.Next(2) == 0;
        foreach (var (dx, dy) in shape) s.Set((int)x + (flip ? -dx : dx), (int)y + dy, c);
    }

    /// <summary>
    /// A clump of leaves: the dark ones at the back first, then lighter and lighter ones towards the light. rag makes
    /// its edge uneven, lo and hi are the darkest and lightest of the ramp it uses.
    /// </summary>
    public static void Clump(Sheet s, float cx, float cy, float rx, float ry, Ramp r, V2 light, Random rng, float leaf = 0.4f, float lo = 0, float hi = 1, float dense = 1, float rag = 0.35f)
    {
        const int passes = 6;
        int seed = rng.Next(9999);
        float each = 1.6f + leaf * 4.5f;
        int n = (int)(rx * ry * MathF.PI * 2.1f * dense / each / passes) + 1;
        for (int p = 0; p < passes; p++)
        {
            float k = p / (passes - 1f), tone = lo + (hi - lo) * k;
            // Each lighter layer is smaller and sits further towards the light.
            float shrink = 1 - 0.55f * k, ox = light.X * rx * 0.42f * k, oy = light.Y * ry * 0.42f * k;
            int m = (int)(n * (1 - 0.45f * k));
            for (int i = 0; i < m; i++)
            {
                float a = (float)rng.NextDouble() * MathF.Tau, d = MathF.Sqrt((float)rng.NextDouble());
                float edge = 1 - rag * N.V(MathF.Cos(a) * 2 + 5, MathF.Sin(a) * 2 + 5, seed) - rag * 0.5f * N.V(MathF.Cos(a) * 6 + 9, MathF.Sin(a) * 6 + 9, seed + 1);
                float x = cx + ox + MathF.Cos(a) * d * rx * shrink * edge, y = cy + oy + MathF.Sin(a) * d * ry * shrink * edge;
                Leaf(s, x, y, r[tone + ((float)rng.NextDouble() - 0.5f) * 0.14f], rng, leaf);
            }
        }
    }

    /// <summary>A round tree or a bush: clumps heaped into a crown, lit from one side.</summary>
    public static void Crown(Sheet s, float cx, float cy, float rx, float ry, Ramp r, V2 light, Random rng, float leaf = 0.35f, float lo = 0, float hi = 1, int clumps = 9)
    {
        var at = new List<(float X, float Y, float K)>();
        for (int i = 0; i < clumps; i++)
        {
            float a = (float)rng.NextDouble() * MathF.Tau, d = MathF.Sqrt((float)rng.NextDouble()) * 0.72f;
            at.Add((MathF.Cos(a) * d, MathF.Sin(a) * d, 0));
        }
        // Dark ones behind, those towards the light last.
        foreach (var (x, y, _) in at.OrderBy(p => p.X * light.X + p.Y * light.Y))
        {
            float to = Math.Clamp(0.5f + (x * light.X + y * light.Y) * 0.75f, 0, 1);
            Clump(s, cx + x * rx, cy + y * ry, rx * 0.5f, ry * 0.46f, r, light, rng, leaf, lo + (hi - lo) * to * 0.35f, lo + (hi - lo) * (0.45f + 0.55f * to));
        }
    }

    /// <summary>A small tree far away: a few round tufts and the shadow under them.</summary>
    public static void FarTree(Sheet s, float x, float y, float size, Ramp r, V2 light, Random rng)
    {
        int n = 2 + (int)(size / 4);
        for (int i = 0; i < n; i++)
        {
            float ox = ((float)rng.NextDouble() - 0.5f) * size * 0.9f, oy = -(float)rng.NextDouble() * size * 0.7f - size * 0.2f, q = size * (0.28f + 0.2f * (float)rng.NextDouble());
            for (int yy = (int)(-q); yy <= q; yy++)
                for (int xx = (int)(-q); xx <= q; xx++)
                {
                    float d = (xx * xx + yy * yy) / (q * q + 0.1f);
                    if (d > 1 || d > 0.7f && rng.NextDouble() < 0.4) continue;
                    float t = 0.42f + (xx * light.X + yy * light.Y) / (q + 0.5f) * 0.4f + ((float)rng.NextDouble() - 0.5f) * 0.16f;
                    s.Set((int)(x + ox + xx), (int)(y + oy + yy), r[t]);
                }
        }
    }

    /// <summary>A spruce, its branches in tiers that droop, with snow on them if there's any.</summary>
    public static void Spruce(Sheet s, float cx, float foot, float h, Ramp r, V2 light, int seed, float snow = 0, Ramp? white = null, float fat = 0.21f)
    {
        if (h > s.H * 0.36f) { BigSpruce(s, cx, foot, h, r, light, seed, snow, white, fat); return; }
        int tiers = Math.Max(4, (int)(h / 8.5f));
        var bark = r[0.05f];
        for (int y = (int)(foot - h * 0.1f); y < foot; y++) for (int k = -(int)(h * 0.012f); k <= h * 0.012f; k++) s.Set((int)cx + k, y, bark);
        for (int y = (int)(foot - h); y < foot - h * 0.045f; y++)
        {
            float t = (y - (foot - h)) / h, tier = t * tiers;
            float f = tier - MathF.Floor(tier);
            int ti = (int)tier;
            float half = (0.8f + MathF.Pow(t, 0.82f) * h * fat) * (0.52f + 0.48f * f);
            for (int side = -1; side <= 1; side += 2)
            {
                float reach = half * (0.8f + 0.4f * N.H(ti, side + 5, seed)) + (N.H(y, side + 9, seed) - 0.5f) * Math.Min(4, half * 0.5f);
                for (int k = side < 0 ? 0 : 1; k <= reach; k++)
                {
                    int x = (int)cx + side * k;
                    float u = k / (half + 0.1f);
                    // Needles hang down from the tips.
                    if (u > 0.55f && N.H(x, y, seed + 3) < (u - 0.55f) * 0.9f) continue;
                    float tone = 0.34f + side * u * light.X * 0.34f + (0.42f - f) * 0.45f * (0.4f - light.Y * 0.5f) + (N.H(x / 2, y, seed + 4) - 0.5f) * 0.3f;
                    var c = r[tone];
                    if (snow > 0 && white != null && f < 0.18f + 0.42f * snow * N.V(x / 3f, ti * 3, seed + 8))
                        c = white[0.55f + side * u * light.X * 0.4f + (N.H(x, y, seed + 5) - 0.5f) * 0.2f];
                    s.Set(x, y, c);
                }
            }
        }
    }

    /// <summary>One that's close by: bough over bough, each with its needles hanging from it and snow lying along it.</summary>
    static void BigSpruce(Sheet s, float cx, float foot, float h, Ramp r, V2 light, int seed, float snow, Ramp? white, float fat)
    {
        const int tiers = 15;
        float thick = h / tiers;
        for (int y = (int)(foot - h * 0.97f); y < foot; y++) { float w = h * (0.004f + 0.016f * (y - foot + h) / h); for (int k = (int)-w; k <= w; k++) s.Set((int)cx + k, y, r[0.10f - k / (w + 1) * 0.08f]); }
        for (int tier = tiers; tier >= 0; tier--)
        {
            float t = (tier + 0.35f) / (tiers + 1f), y0 = foot - h + t * h * 0.97f, half = MathF.Pow(t, 0.88f) * h * fat * 1.12f;
            int boughs = 3 + tier / 2;
            // Those at the sides first, those that come towards us last.
            foreach (int b in Enumerable.Range(0, boughs).OrderByDescending(i => MathF.Abs(i - (boughs - 1) / 2f)))
            {
                float u = boughs == 1 ? 0 : (b / (boughs - 1f) * 2 - 1) * (0.92f + 0.16f * N.H(tier, b, seed)), near = 1 - MathF.Abs(u), lift = thick * (0.9f - 0.5f * near);
                float x1 = cx + u * half, y1 = y0 + thick * (0.35f + 0.95f * near) + (N.H(tier, b, seed + 1) - 0.5f) * thick * 0.5f, wide = MathF.Max(2, MathF.Min(thick * (0.60f + 0.35f * near), half * 0.55f));
                float from = MathF.Min(cx, x1) - wide, to = MathF.Max(cx, x1) + wide, way = x1 < cx ? -1 : 1;
                for (int x = (int)from; x <= to; x++)
                {
                    float q = MathF.Abs(x1 - cx) < 1 ? 0.5f : Math.Clamp((x - cx) / (x1 - cx), 0, 1), past = MathF.Max(0, MathF.Max((x - MathF.Max(cx, x1)) / wide, (MathF.Min(cx, x1) - x) / wide));
                    if (past >= 1) continue;
                    // Down from the trunk, and up again a little at its tip.
                    float top = MathHelperLerpF(y0 - lift, y1, MathF.Pow(q, 0.8f)) - MathF.Pow(q, 5) * thick * 0.22f + past * past * thick * 0.6f;
                    float deep = thick * (1.05f - 0.45f * q) * MathF.Sqrt(1 - past * past) * (0.62f + 0.75f * N.H(x, tier * 9 + b, seed + 2));
                    float lit = 0.40f + way * MathF.Abs(u) * light.X * 0.30f + near * 0.05f + (N.V(x / (thick * 0.4f), tier, seed + 6) - 0.5f) * 0.16f;
                    float cap = white == null || snow <= 0 ? 0 : thick * MathF.Min(0.62f, snow * 1.5f) * MathF.Max(0, N.V(x / (thick * 0.55f), tier * 3 + b, seed + 8) * 1.5f - 0.34f) * MathF.Sqrt(1 - past * past);
                    for (int y = 0; y < deep; y++) s.Set(x, (int)top + y, y < cap ? white![0.74f - y / (cap + 1) * 0.30f + way * MathF.Abs(u) * light.X * 0.24f] : r[lit - y / deep * 0.30f + (N.H(x, y / 3, seed + 4) - 0.5f) * 0.20f]);
                }
            }
        }
        static float MathHelperLerpF(float a, float b, float t) => a + (b - a) * t;
    }

    /// <summary>
    /// Grass from the back to the front, blade by blade, higher and broader the nearer it stands. tone says how light
    /// each spot is; top where it starts across the picture.
    /// </summary>
    public static void Grass(Sheet s, Func<float, float> top, float bottom, float h0, float h1, Ramp r, Func<float, float, float> tone, Random rng, float lean = 0.2f, float dense = 1, Func<float, float, bool>? where = null)
    {
        int seed = rng.Next(9999);
        float min = float.MaxValue;
        for (int x = 0; x < s.W; x += 4) min = Math.Min(min, top(x));
        for (float y = min; y < bottom; y += Math.Max(0.8f, (h0 + (h1 - h0) * (y - min) / (bottom - min)) * 0.13f))
        {
            float t = (y - min) / Math.Max(1, bottom - min), h = h0 + (h1 - h0) * t;
            for (float x = -6; x < s.W + 6; x += (1.1f + h * 0.1f) * (0.5f + (float)rng.NextDouble()) / dense)
            {
                float line = top(x);
                if (y < line || where != null && !where(x, y)) continue;
                // It grows in tufts: some spots high, some short.
                float tuft = N.V(x / (6 + h * 0.6f), y / (4 + h * 0.4f), seed);
                float hh = h * (0.45f + 0.85f * tuft) * (0.7f + 0.5f * (float)rng.NextDouble());
                float bend = lean + (N.V(x / 34f, y / 22f, seed + 1) - 0.5f) * 0.9f + ((float)rng.NextDouble() - 0.5f) * 0.7f;
                Blade(s, x, y, hh, bend, r, tone(x, y) + (tuft - 0.5f) * 0.3f + ((float)rng.NextDouble() - 0.5f) * 0.12f, h > 26);
            }
        }
    }

    /// <summary>One blade: dark at its foot, lightest near the tip, bending over.</summary>
    public static void Blade(Sheet s, float x, float y, float h, float bend, Ramp r, float tone, bool broad = false)
    {
        int n = Math.Max(1, (int)h);
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            int px = (int)(x + bend * k * k * h * 0.62f), py = (int)(y - i * (1 - 0.2f * k * MathF.Abs(bend)));
            var c = r[tone * (0.42f + 0.72f * k)];
            s.Set(px, py, c);
            if (broad && k < 0.55f) s.Set(px + 1, py, r[tone * (0.32f + 0.6f * k)]);
        }
    }

    /// <summary>Ripe corn: stalks with heavy ears.</summary>
    public static void Wheat(Sheet s, Func<float, float> top, float bottom, float h0, float h1, Ramp r, Func<float, float, float> tone, Random rng, float lean = 0.3f, float dense = 1, Func<float, float, bool>? where = null)
    {
        int seed = rng.Next(9999);
        float min = float.MaxValue;
        for (int x = 0; x < s.W; x += 4) min = Math.Min(min, top(x));
        for (float y = min; y < bottom; y += Math.Max(0.8f, (h0 + (h1 - h0) * (y - min) / (bottom - min)) * 0.15f))
        {
            float t = (y - min) / Math.Max(1, bottom - min), h = h0 + (h1 - h0) * t;
            for (float x = -6; x < s.W + 6; x += (1.2f + h * 0.12f) * (0.5f + (float)rng.NextDouble()) / dense)
            {
                if (y < top(x) || where != null && !where(x, y)) continue;
                float hh = h * (0.8f + 0.35f * (float)rng.NextDouble());
                float bend = lean + (N.V(x / 40f, y / 18f, seed) - 0.5f) * 0.8f + ((float)rng.NextDouble() - 0.5f) * 0.3f;
                float k0 = tone(x, y) + ((float)rng.NextDouble() - 0.5f) * 0.16f;
                Blade(s, x, y, hh, bend, r, k0 * 0.85f);
                float ex = x + bend * hh * 0.62f, ey = y - hh * (1 - 0.2f * MathF.Abs(bend));
                int ear = Math.Max(1, (int)(hh * 0.26f));
                for (int i = 0; i < ear; i++)
                {
                    int px = (int)(ex + bend * i * 0.55f), py = (int)(ey - i * 0.7f + bend * bend * i * 0.4f);
                    s.Set(px, py, r[k0 + 0.2f - i * 0.02f]);
                    if (hh > 11) s.Set(px + (i % 2 == 0 ? 1 : -1), py, r[k0 + 0.08f]);
                }
            }
        }
    }

    /// <summary>A rose (or any round blossom): petals round a darker heart, light on one side.</summary>
    public static void Rose(Sheet s, float x, float y, float q, Ramp r, V2 light, Random rng, float tone = 0.62f)
    {
        int turn = rng.Next(9999);
        for (int yy = (int)-q - 1; yy <= q + 1; yy++)
            for (int xx = (int)-q - 1; xx <= q + 1; xx++)
            {
                float d = MathF.Sqrt(xx * xx + yy * yy) / q;
                if (d > 1.02f) continue;
                float a = MathF.Atan2(yy, xx);
                float petal = MathF.Sin(a * 2.5f + d * 6.5f + turn);
                float t = tone + (xx * light.X + yy * light.Y) / q * 0.26f + (petal > 0.25f ? 0.13f : petal < -0.55f ? -0.2f : 0) - (d < 0.28f ? 0.2f : 0);
                s.Set((int)x + xx, (int)y + yy, r[t]);
            }
    }

    // ───────────────────────── Stone and wood ─────────────────────────

    /// <summary>
    /// Stones laid in rows within a shape: each with its own shade, lit along its top and one side, dark in the gaps.
    /// inside says which pixels belong to the wall, shade how light a spot is.
    /// </summary>
    public static void Masonry(Sheet s, int x0, int y0, int x1, int y1, Func<int, int, bool> inside, Ramp r, Func<int, int, float> shade, int seed, float rowH = 7, float stoneW = 13, float rough = 0.22f, float side = -1, Func<int, int, (float X, float Y)>? map = null)
    {
        s.Each(x0, y0, x1, y1, (x, y) =>
        {
            if (!inside(x, y)) return null;
            var (u, v) = map?.Invoke(x, y) ?? (x, y);
            v += (N.V(u / 14f, v / 14f, seed + 2) - 0.5f) * rowH * 0.28f;
            int row = (int)MathF.Floor(v / rowH);
            float wide = stoneW * (0.8f + 0.5f * N.H(row, 1, seed));
            float uu = u + N.H(row, 2, seed) * wide + (N.V(u / 11f, v / 11f, seed + 3) - 0.5f) * 1.6f;
            int col = (int)MathF.Floor(uu / wide);
            // Now and then two stones are one long one.
            if (N.H(col >> 1, row, seed + 5) < 0.24f) { col >>= 1; col += 7000; wide *= 2; uu = u + N.H(row, 2, seed) * wide / 2; }
            float fu = uu - MathF.Floor(uu / wide) * wide, fv = v - row * rowH;
            float l = shade(x, y), own = N.H(col, row, seed + 7) - 0.5f;
            if (fv < 0.9f || fu < 0.9f) return r[l * 0.35f - 0.02f];
            float t = l + own * rough + (N.V(x / 2f, y / 2f, seed + 11) - 0.5f) * 0.1f;
            if (fv < 2) t += 0.1f;
            else if (fv > rowH - 1.2f) t -= 0.1f;
            if (side < 0 ? fu < 2 : fu > wide - 1.4f) t += 0.07f;
            return r[t];
        });
    }

    /// <summary>A wall of field stones laid dry, rounded and uneven, with dark gaps between.</summary>
    public static void DryStone(Sheet s, Func<float, float> top, Func<float, float> foot, int x0, int x1, Ramp r, Func<float, float, float> shade, V2 light, int seed, float size = 13)
    {
        for (int x = Math.Max(0, x0); x < Math.Min(s.W, x1); x++)
            for (int y = (int)top(x); y < foot(x); y++) s.Set(x, y, r[shade(x, y) * 0.16f]);
        var rng = new Random(seed);
        float hi = float.MaxValue, lo = 0;
        for (int x = x0; x < x1; x += 3) { hi = Math.Min(hi, top(x)); lo = Math.Max(lo, foot(x)); }
        int row = 0;
        for (float y = hi - size; y < lo + size; y += size * 0.52f, row++)
            for (float x = x0 - size + (row % 2) * size * 0.5f; x < x1 + size;)
            {
                float w = size * (0.7f + 0.9f * (float)rng.NextDouble()), h = size * (0.5f + 0.28f * (float)rng.NextDouble());
                float cx = x + w / 2, cy = y + (float)(rng.NextDouble() - 0.5) * size * 0.25f;
                x += w * 0.94f;
                if (cy < top(cx) + h * 0.35f || cy > foot(cx) + h * 0.2f) continue;
                float own = ((float)rng.NextDouble() - 0.5f) * 0.3f, turn = ((float)rng.NextDouble() - 0.5f) * 0.35f;
                int sd = rng.Next(9999);
                for (int yy = (int)(-h * 0.62f); yy <= h * 0.62f; yy++)
                    for (int xx = (int)(-w * 0.56f); xx <= w * 0.56f; xx++)
                    {
                        float qx = (xx + yy * turn) / (w * 0.51f), qy = (yy - xx * turn * 0.4f) / (h * 0.55f);
                        float d = MathF.Pow(MathF.Abs(qx), 2.7f) + MathF.Pow(MathF.Abs(qy), 2.7f) + (N.V((cx + xx) / 3.5f, (cy + yy) / 3.5f, sd) - 0.5f) * 0.4f;
                        if (d > 1) continue;
                        int px = (int)cx + xx, py = (int)cy + yy;
                        if (px < x0 || px >= x1 || py > foot(px) + 1) continue;
                        float t = shade(px, py) + own + (qx * light.X + qy * light.Y) * 0.24f + (N.F(px / 5f, py / 4f, sd + 1, 3) - 0.5f) * 0.42f - (d > 0.8f ? 0.1f : 0);
                        s.Set(px, py, r[t]);
                    }
            }
    }

    /// <summary>Boards side by side: across (down false) or upright, with their grain, knots and the dark between them.</summary>
    public static void Planks(Sheet s, int x0, int y0, int x1, int y1, Ramp r, Func<int, int, float> shade, int seed, float board = 9, bool upright = true, Func<int, int, bool>? inside = null, Func<int, int, (float U, float V)>? map = null)
    {
        s.Each(x0, y0, x1, y1, (x, y) =>
        {
            if (inside != null && !inside(x, y)) return null;
            var (u, v) = map?.Invoke(x, y) ?? (upright ? (x, y) : ((float)y, (float)x));
            int b = (int)MathF.Floor(u / board);
            float f = u - b * board, own = N.H(b, 3, seed) - 0.5f;
            float grain = N.F(u / 1.7f + b * 13, v / 26f, seed + b * 7, 3) - 0.5f;
            float t = shade(x, y) + own * 0.2f + grain * 0.34f;
            if (f < 1) t = t * 0.4f - 0.04f;
            else if (f < 2) t += 0.09f;
            // The end of one board and the start of the next.
            float cut = v + N.H(b, 9, seed) * 90;
            if (cut - MathF.Floor(cut / 90) * 90 < 1) t *= 0.45f;
            return r[t];
        });
    }

    /// <summary>A beam or a post: a straight piece of timber between two points, lit along one edge.</summary>
    public static void Beam(Sheet s, V2 a, V2 b, float wide, Ramp r, float tone, float side, int seed)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 1) return;
        d /= len;
        var n = new V2(-d.Y, d.X);
        int x0 = (int)(Math.Min(a.X, b.X) - wide), x1 = (int)(Math.Max(a.X, b.X) + wide), y0 = (int)(Math.Min(a.Y, b.Y) - wide), y1 = (int)(Math.Max(a.Y, b.Y) + wide);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new V2(x + 0.5f, y + 0.5f) - a;
                float u = V2.Dot(p, d), v = V2.Dot(p, n) / (wide / 2);
                if (u < 0 || u > len || MathF.Abs(v) > 1) continue;
                float t = tone + v * side * 0.24f + (N.F(v * wide / 3f, u / 22f, seed, 3) - 0.5f) * 0.34f;
                if (MathF.Abs(v) > 1 - 2 / wide) t += v * side > 0 ? 0.12f : -0.16f;
                s.Set(x, y, r[t]);
            }
    }

    // ───────────────────────── Water ─────────────────────────

    /// <summary>
    /// Still or moving water: the picture above it upside down, broken up by ripples, darker and in the water's colour.
    /// </summary>
    public static void Water(Sheet s, Sheet[] above, float shore, float bottom, Ramp r, int seed, float stir = 1, float mirror = 0.6f, Func<int, int, bool>? inside = null, float squeeze = 1)
    {
        var from = above.Select(a => (a.C.ToArray(), a.A.ToArray())).ToArray();
        int w = s.W, h = s.H;
        s.Each(0, (int)shore, w, (int)bottom, (x, y) =>
        {
            if (inside != null && !inside(x, y)) return null;
            float down = y - shore, wave = N.F(x / 26f, y / (1.2f + down * 0.03f), seed, 3) - 0.5f;
            int rx = Math.Clamp((int)(x + wave * (3 + down * 0.09f) * stir * 2), 0, w - 1);
            int ry = Math.Clamp((int)(shore - down * squeeze - wave * 4 * stir), 0, h - 1);
            var c = r[0.2f + 0.6f * down / Math.Max(1, bottom - shore)];
            for (int k = from.Length - 1; k >= 0; k--)
                if (from[k].Item2[ry * w + rx] > 0.5f) { c = Tone.Mix(c, from[k].Item1[ry * w + rx], mirror); break; }
            float line = N.F(x / 34f, y / 1.3f, seed + 8, 2);
            if (line > 0.68f) c = Tone.Mix(c, r[1], 0.3f * stir);
            else if (line < 0.33f) c = Tone.Mix(c, r[0], 0.35f);
            return c;
        });
    }
}
