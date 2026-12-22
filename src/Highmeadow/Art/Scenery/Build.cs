using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>What people have built: cottages, the farm's cabin, towers and castles, the mill, walls, lamps and wagons.</summary>
public static class Build
{
    public static readonly Ramp Stone = new(0x16181E, 0x33373E, 0x575A5C, 0x82817A, 0xB0A996, 0xDCD2B4);
    public static readonly Ramp Timber = new(0x140C08, 0x35200F, 0x5E3C20, 0x8A6034, 0xB88A52, 0xE2BE80);
    public static readonly Ramp Plaster = new(0x3A3430, 0x766A5A, 0xB4A486, 0xE0D0A8, 0xFAF0CE);
    public static readonly Ramp Tiles = new(0x1E0C0C, 0x4C1E18, 0x86382A, 0xB85A3C, 0xE08A58);
    public static readonly Ramp Slates = new(0x10131C, 0x262C3A, 0x424A5A, 0x6A7280, 0x98A0A8);
    public static readonly Ramp Thatch = new(0x241808, 0x54401C, 0x8C6E34, 0xC09E54, 0xECCE84);
    public static readonly Ramp Iron = new(0x0A0B10, 0x1E2028, 0x3A3E48, 0x646A74, 0x989EA4);
    public static readonly V3 Lit = Tone.Rgb(0xFFC65A), Bright = Tone.Rgb(0xFFEFB0);

    /// <summary>Fills a shape: tone from a function of the spot.</summary>
    public static void Poly(Sheet s, Func<int, int, V3?> paint, params V2[] p)
    {
        float y0 = p.Min(q => q.Y), y1 = p.Max(q => q.Y);
        var cut = new List<float>();
        for (int y = Math.Max(0, (int)MathF.Floor(y0)); y <= Math.Min(s.H - 1, y1 + 0.5f); y++)
        {
            float sy = y + 0.5f;
            cut.Clear();
            for (int i = 0; i < p.Length; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % p.Length];
                if (a.Y <= sy && b.Y > sy || b.Y <= sy && a.Y > sy) cut.Add(a.X + (sy - a.Y) / (b.Y - a.Y) * (b.X - a.X));
            }
            cut.Sort();
            for (int i = 0; i + 1 < cut.Count; i += 2)
                for (int x = Math.Max(0, (int)MathF.Round(cut[i])); x < Math.Min(s.W, MathF.Round(cut[i + 1])); x++)
                    if (paint(x, y) is { } c) s.Set(x, y, c);
        }
    }

    /// <summary>A house far off in a valley, a dozen pixels wide: its lit side, its shaded side, a roof and a window or two.</summary>
    public static void Cottage(Sheet s, float x, float foot, float w, Ramp wall, Ramp roof, float sun, float tone, bool lamps, Random rng)
    {
        float h = w * 0.42f, up = w * 0.52f, side = w * 0.62f;
        int seed = rng.Next(9999);
        bool front = rng.NextDouble() < 0.6;
        float near = sun < 0 ? 0.24f : -0.08f, far = sun < 0 ? -0.1f : 0.24f;
        if (front)
        {
            // The gable to us and the long side running off to the right.
            Poly(s, (px, py) => wall[tone + near + (N.H(px, py, seed) - 0.5f) * 0.1f], new(x, foot), new(x, foot - h), new(x + w * 0.24f, foot - h - up * 0.8f), new(x + w * 0.48f, foot - h), new(x + w * 0.48f, foot));
            Poly(s, (px, py) => wall[tone + far], new(x + w * 0.48f, foot), new(x + w * 0.48f, foot - h), new(x + w * 0.48f + side, foot - h), new(x + w * 0.48f + side, foot - 1));
            Poly(s, (px, py) => roof[tone + far * 0.9f + 0.06f + (py % 2 == 0 ? 0.04f : -0.04f) + (N.H(px / 2, py, seed) - 0.5f) * 0.16f], new(x + w * 0.24f, foot - h - up), new(x + w * 0.24f + side, foot - h - up), new(x + w * 0.54f + side, foot - h + 1), new(x + w * 0.5f, foot - h + 1));
        }
        else
        {
            Poly(s, (px, py) => wall[tone + near * 0.6f + (N.H(px, py, seed) - 0.5f) * 0.1f], new(x, foot), new(x, foot - h), new(x + w, foot - h), new(x + w, foot));
            Poly(s, (px, py) => roof[tone + near * 0.7f + (py % 2 == 0 ? 0.04f : -0.04f) + (N.H(px / 2, py, seed) - 0.5f) * 0.16f], new(x + w * 0.1f, foot - h - up * 0.8f), new(x + w * 0.9f, foot - h - up * 0.8f), new(x + w + 1, foot - h + 1), new(x - 1, foot - h + 1));
        }
        // A chimney.
        int cx = (int)(x + w * (front ? 0.7f : 0.72f));
        for (int k = 0; k < Math.Max(2, w * 0.2f); k++) s.Set(cx, (int)(foot - h - up * (front ? 1 : 0.8f)) - k + 1, wall[tone - 0.05f]);
        if (!lamps) return;
        for (int i = 0; i < 1 + (int)(w / 9); i++)
        {
            int px = (int)(x + w * (0.16f + 0.6f * (float)rng.NextDouble())), py = (int)(foot - h * (0.35f + 0.3f * (float)rng.NextDouble()));
            s.Set(px, py, Lit);
            if (w > 11) { s.Set(px, py - 1, Bright); s.Set(px + 1, py, Lit); s.Set(px + 1, py - 1, Lit); }
        }
    }

    /// <summary>A round stone tower with battlements, or a pointed roof; lamps in some of its windows.</summary>
    public static void Tower(Sheet s, float cx, float foot, float w, float h, Ramp r, float tone, float sun, int seed, bool roofed = false, Ramp? roof = null, float lamps = 0.4f, float ruin = 0)
    {
        float half = w / 2, top = foot - h;
        float Shade(float x) { float u = (x - cx) / half; return tone + (sun < 0 ? -u : u) * 0.2f - MathF.Abs(u) * 0.05f; }
        float row = Math.Max(2.4f, w * 0.085f), wide = Math.Max(3.6f, w * 0.15f);
        // (Stones look narrower towards the edges of a round wall.)
        (float, float) Round(int x, int y) => (MathF.Asin(Math.Clamp((x + 0.5f - cx) / half, -1, 1)) * half, y + 0.25f * MathF.Pow((x - cx) / half, 2) * w * 0.12f);
        float Edge(int x) => top + (ruin > 0 ? N.F(x / (w * 0.22f), 1, seed, 3) * h * ruin : 0);
        Brush.Masonry(s, (int)(cx - half), (int)top, (int)(cx + half) + 1, (int)foot + 1, (x, y) => MathF.Abs(x + 0.5f - cx) <= half && y >= Edge(x), r, (x, y) => Shade(x), seed, row, wide, 0.16f, sun, Round);
        if (ruin <= 0)
        {
            // The crown: a ledge standing out, and battlements on it.
            float out_ = half * 1.14f, lh = Math.Max(3, w * 0.16f);
            for (int y = (int)(top - lh); y <= top + 1; y++)
                for (int x = (int)(cx - out_); x <= cx + out_; x++)
                {
                    float d = N.H(x / 3, (int)(y / 2.4f), seed + 4) - 0.5f;
                    s.Set(x, y, r[Shade(x) + d * 0.14f + (y < top - lh + 1.5f ? 0.12f : y > top - 0.5f ? -0.22f : 0)]);
                }
            if (!roofed)
            {
                float mer = Math.Max(2, w * 0.13f);
                for (float x = cx - out_; x < cx + out_ - mer * 0.4f; x += mer * 1.75f)
                    for (int yy = 0; yy < mer * 1.15f; yy++)
                        for (int xx = 0; xx < mer; xx++) s.Set((int)(x + xx), (int)(top - lh - yy), r[Shade(x + xx) + (yy > mer * 0.9f ? 0.14f : 0)]);
            }
            else
            {
                var rf = roof ?? Slates;
                float rh = w * 1.5f, rb = out_ * 1.12f;
                for (int y = 0; y < rh; y++)
                {
                    float q = y / rh, hw = rb * MathF.Pow(q, 1.12f) + 0.4f;
                    for (int x = (int)(cx - hw); x <= cx + hw; x++)
                    {
                        float u = (x - cx) / (hw + 0.1f);
                        s.Set(x, (int)(top - lh - rh + y), rf[tone + (sun < 0 ? -u : u) * 0.3f + (N.H(x / 2, y / 2, seed + 6) - 0.5f) * 0.14f + (y % 4 == 0 ? -0.1f : 0)]);
                    }
                }
                s.Set((int)cx, (int)(top - lh - rh - 1), rf[0.8f]); s.Set((int)cx, (int)(top - lh - rh - 2), rf[0.6f]);
            }
        }
        // Slit windows, some with a lamp behind.
        int n = Math.Max(1, (int)(h / (w * 0.75f)));
        for (int i = 0; i < n; i++)
        {
            float px = cx + (N.H(i, 1, seed) - 0.5f) * w * 0.55f, py = top + h * (0.12f + 0.76f * (i + 0.3f * N.H(i, 2, seed)) / n) + (ruin > 0 ? h * ruin : 0);
            if (py > foot - w * 0.35f) continue;
            bool on = N.H(i, 3, seed) < lamps;
            int wh = Math.Max(2, (int)(w * 0.13f)), ww = Math.Max(1, (int)(w * 0.055f));
            for (int yy = -1; yy <= wh; yy++)
                for (int xx = -1; xx <= ww; xx++)
                    s.Set((int)px + xx, (int)py + yy, yy < 0 || xx < 0 || yy == wh || xx == ww ? r[Shade(px) - 0.26f] : on ? (yy < wh / 2 ? Bright : Lit) : r[0.03f]);
        }
    }

    /// <summary>A stretch of wall with battlements between two towers.</summary>
    public static void Curtain(Sheet s, float x0, float x1, float foot0, float foot1, float h, Ramp r, float tone, int seed, float row = 4)
    {
        float Foot(float x) => foot0 + (foot1 - foot0) * (x - x0) / (x1 - x0);
        Brush.Masonry(s, (int)x0, (int)(Math.Min(foot0, foot1) - h), (int)x1, (int)Math.Max(foot0, foot1), (x, y) => y >= Foot(x) - h && y <= Foot(x), r, (x, y) => tone, seed, row, row * 1.9f, 0.16f, -1, (x, y) => (x, y - Foot(x)));
        float mer = Math.Max(2, row * 0.9f);
        for (float x = x0; x < x1 - 1; x += mer * 1.8f)
            for (int yy = 0; yy < mer * 1.1f; yy++)
                for (int xx = 0; xx < mer; xx++) s.Set((int)(x + xx), (int)(Foot(x) - h - yy), r[tone + (yy > mer * 0.8f ? 0.14f : 0.02f)]);
    }

    /// <summary>
    /// The farm's log cabin, its gable to us and its long side running off to the right: a stone chimney, a porch
    /// lamp, and light in the windows. k is its size (1 is about 100 pixels wide). Returns where the smoke comes out.
    /// </summary>
    public static V2 Cabin(Sheet s, float x, float foot, float k, float tone, float sun, int seed, bool lamps, Ramp? roof = null, float snow = 0)
    {
        var rf = roof ?? Tiles;
        V2 P(float px, float py) => new(x + px * k, foot + py * k);
        float front = tone + (sun < 0 ? 0.1f : -0.04f), side = tone + (sun < 0 ? -0.1f : 0.1f);
        V3 Logs(int px, int py, float t, int sd)
        {
            float v = (foot - py) / (5.2f * k), f = v - MathF.Floor(v);
            float round = MathF.Sin(f * MathF.PI);
            return Timber[t + round * 0.24f - 0.14f + (N.F(px / (9 * k), v * 3, sd, 3) - 0.5f) * 0.22f - (f < 0.14f ? 0.16f : 0)];
        }
        // The chimney stands behind the roof.
        Brush.Masonry(s, (int)P(74, 0).X, (int)P(0, -74).Y, (int)P(86, 0).X, (int)P(0, -40).Y, (a, b) => true, Stone, (a, b) => tone + (sun < 0 ? -1 : 1) * ((a - P(80, 0).X) / (6 * k)) * 0.14f, seed + 3, 3.4f * k, 5 * k, 0.24f, sun);
        for (int a = (int)P(72.6f, 0).X; a <= P(87, 0).X; a++) for (int b = 0; b < 3 * k; b++) s.Set(a, (int)P(0, -76).Y + b, Stone[tone + 0.14f - b * 0.08f]);
        // The long side and its windows.
        Poly(s, (a, b) => Logs(a, b, side, seed), P(46, 0), P(46, -30), P(110, -27), P(110, -2));
        // The gable.
        Poly(s, (a, b) => Logs(a, b, front, seed + 1), P(0, 0), P(0, -31), P(23, -62), P(46, -31), P(46, 0));
        // The roof: rows of shingles, over the side, with the gable's edge boards.
        var up = P(23, -66);
        Poly(s, (a, b) =>
        {
            float v = (b - up.Y) / (4.4f * k);
            int row = (int)MathF.Floor(v);
            int col = (int)MathF.Floor((a + (row & 1) * 2.4f * k) / (5 * k));
            float f = v - row, own = N.H(col, row, seed + 5) - 0.5f;
            float t = side + 0.12f + own * 0.26f - (f > 0.76f ? 0.2f : 0) + (f < 0.2f ? 0.06f : 0) - v * 0.012f;
            if (snow > 0 && N.F(a / (13f * k), b / (7f * k), seed + 8, 3) < snow) return new Ramp(0x5A6C92, 0xA8BAD8, 0xF4F8FF)[side + 0.4f + own * 0.1f];
            return rf[t];
        }, P(22, -67), P(90, -63), P(117, -25), P(50, -27));
        Brush.Beam(s, P(23, -67), P(-5, -27), 4 * k, Timber, front + 0.1f, -1, seed);
        Brush.Beam(s, P(23, -67), P(51, -27), 4 * k, Timber, front + 0.02f, 1, seed + 2);
        if (snow > 0)
            for (float t = 0; t < 1; t += 0.5f / (40 * k)) { var q = V2.Lerp(P(23, -70), P(-6, -29), t); for (int i = 0; i < 2 * k + 1; i++) s.Set((int)q.X, (int)q.Y - i, Tone.Rgb(0xE4ECF8)); }
        // The door, and windows either side of the corner.
        Brush.Planks(s, (int)P(16, 0).X, (int)P(0, -23).Y, (int)P(30, 0).X, (int)P(0, 0).Y, Timber, (a, b) => front - 0.1f, seed + 9, 3.4f * k);
        s.Set((int)P(27.4f, 0).X, (int)P(0, -11).Y, Bright);
        void Window(float px, float py, float w, float h, float slant, float t)
        {
            Poly(s, (a, b) => Timber[t - 0.24f], P(px - 1.6f, py + 1.4f), P(px - 1.6f, py - h - 1.4f), P(px + w + 1.6f, py - h - 1.4f + slant), P(px + w + 1.6f, py + 1.4f + slant));
            Poly(s, (a, b) =>
            {
                float fx = (a - P(px, 0).X) / (w * k), fy = (P(0, py).Y - b) / (h * k);
                if (MathF.Abs(fx - 0.5f) < 0.5f / (w * k) + 0.02f || MathF.Abs(fy - 0.52f) < 0.5f / (h * k) + 0.02f) return Timber[t - 0.1f];
                return lamps ? Tone.Mix(Lit, Bright, Math.Clamp(1.1f - MathF.Abs(fx - 0.45f) * 1.4f - MathF.Abs(fy - 0.45f), 0, 1)) : new Ramp(0x1A2430, 0x4A6478, 0x9CC0CC)[t + (fx + fy) * 0.14f - 0.1f];
            }, P(px, py), P(px, py - h), P(px + w, py - h + slant), P(px + w, py + slant));
        }
        Window(4, -10, 7.5f, 10, 0, front); Window(35, -10, 7.5f, 10, 0, front);
        Window(18.4f, -40, 9, 8, 0, front);
        Window(57, -9, 10, 10.4f, 0.4f, side); Window(83, -8.6f, 10, 10, 0.4f, side);
        return P(80, -77);
    }

    /// <summary>The round tower of a windmill, narrowing upwards, with its cap and gallery. The sails turn in front of it (see Sails).</summary>
    public static V2 Mill(Sheet s, float cx, float foot, float h, float tone, float sun, int seed, Ramp? wall = null)
    {
        var r = wall ?? Plaster;
        float w0 = h * 0.4f, w1 = h * 0.25f;
        for (int y = (int)(foot - h); y <= foot; y++)
        {
            float t = (foot - y) / h, half = (w0 + (w1 - w0) * MathF.Pow(t, 0.85f)) / 2;
            for (int x = (int)(cx - half); x <= cx + half; x++)
            {
                float u = (x + 0.5f - cx) / half, l = tone + (sun < 0 ? -u : u) * 0.27f - MathF.Abs(u * u) * 0.06f;
                float peel = N.F(x / 9f, y / 7f, seed, 4);
                // Old plaster, with the stones showing where it has come off.
                s.Set(x, y, peel > 0.64f ? Stone[l - 0.06f + (N.H(x / 3, y / 2, seed) - 0.5f) * 0.2f] : r[l + (N.V(x / 2.4f, y / 5f, seed + 2) - 0.5f) * 0.12f - t * 0.02f]);
            }
        }
        // The gallery round its waist.
        float gy = foot - h * 0.4f, gw = (w0 + (w1 - w0) * 0.42f) / 2 + h * 0.075f;
        for (int x = (int)(cx - gw); x <= cx + gw; x++)
        {
            float u = (x - cx) / gw, l = tone + (sun < 0 ? -u : u) * 0.2f;
            for (int q = 0; q < Math.Max(2, h * 0.018f); q++) s.Set(x, (int)gy + q, Timber[l + 0.1f - q * 0.12f]);
            s.Set(x, (int)(gy - h * 0.055f), Timber[l + 0.05f]);
            if ((x - (int)(cx - gw)) % Math.Max(3, (int)(h * 0.03f)) == 0) for (int q = 0; q < h * 0.055f; q++) s.Set(x, (int)gy - q, Timber[l - 0.02f]);
            if ((x - (int)(cx - gw)) % Math.Max(6, (int)(h * 0.09f)) == 2) for (int q = 0; q < h * 0.05f; q++) s.Set((int)(x - MathF.Sign(u) * q * 0.7f), (int)gy + 2 + q, Timber[l - 0.18f]);
        }
        // The cap: a wooden boat turned upside down.
        float ch = h * 0.2f, cw = w1 * 0.66f;
        for (int y = 0; y < ch; y++)
        {
            float q = y / ch, hw = cw * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(1 - q, 2.4f)));
            for (int x = (int)(cx - hw); x <= cx + hw; x++)
            {
                float u = (x - cx) / (hw + 0.1f);
                s.Set(x, (int)(foot - h - ch + y + 1), Timber[tone + (sun < 0 ? -u : u) * 0.3f + 0.02f - (y % 4 == 3 ? 0.14f : 0) + (N.H(x / 3, y / 4, seed + 4) - 0.5f) * 0.14f]);
            }
        }
        // A door and little windows.
        void Hole(float px, float py, float w, float hh, bool on)
        {
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < w; x++)
                {
                    bool rim = x == 0 || y == 0 || x >= w - 1;
                    s.Set((int)(px - w / 2) + x, (int)(py - hh) + y, rim ? Timber[tone - 0.05f] : on ? Tone.Mix(Lit, Bright, 1 - y / hh) : Timber[0.06f]);
                }
        }
        Hole(cx - h * 0.01f, foot, h * 0.09f, h * 0.17f, false);
        Hole(cx + h * 0.05f, foot - h * 0.52f, h * 0.045f, h * 0.06f, true);
        Hole(cx - h * 0.045f, foot - h * 0.76f, h * 0.04f, h * 0.05f, true);
        return new V2(cx, foot - h - ch * 0.42f);
    }

    /// <summary>The four lattice sails of a mill, turning, as frames to play in front of it.</summary>
    public static Frames Sails(float cx, float cy, float reach, Ramp wood, Ramp cloth, float tone, float speed = 0.35f)
    {
        const int n = 36;
        int size = (int)(reach * 2) + 6, m = size / 2;
        var all = new Color[n][];
        Parallel.For(0, n, Easel.Hands, f =>
        {
            var px = new Color[size * size];
            float turn = f / (float)n * MathF.PI / 2;
            float ca = MathF.Cos(turn), sa = MathF.Sin(turn);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m;
                    // Into the measure of whichever sail this is.
                    for (int a = 0; a < 4; a++)
                    {
                        float c = a switch { 0 => ca, 1 => -sa, 2 => -ca, _ => sa }, q = a switch { 0 => sa, 1 => ca, 2 => -sa, _ => -ca };
                        float u = dx * c + dy * q, v = -dx * q + dy * c;
                        if (u < 0 || u > reach) continue;
                        V3? col = null;
                        float light = tone + (-q * 0.5f - c * 0.25f) * 0.16f;
                        if (MathF.Abs(v) < Math.Max(0.8f, reach * 0.014f)) col = wood[light + 0.08f];
                        else if (u > reach * 0.2f && v > 0 && v < reach * 0.19f)
                        {
                            float gu = (u - reach * 0.2f) / (reach * 0.8f) * 9, gv = v / (reach * 0.19f) * 2;
                            bool bar = gu - MathF.Floor(gu) < 9 / (reach * 0.8f) * 1.1f || MathF.Abs(gv - 1) < 0.5f / (reach * 0.095f) || v > reach * 0.19f - 1.1f;
                            if (bar) col = wood[light];
                            else if (gu < 7) col = cloth[light + 0.12f - (gv - 1) * 0.06f];
                        }
                        if (col is { } k) { px[y * size + x] = new Color((byte)(k.X * 255), (byte)(k.Y * 255), (byte)(k.Z * 255)); break; }
                    }
                    if (dx * dx + dy * dy < reach * reach * 0.0016f + 2) { var k = wood[tone - 0.1f]; px[y * size + x] = new Color((byte)(k.X * 255), (byte)(k.Y * 255), (byte)(k.Z * 255)); }
                }
            all[f] = px;
        });
        return new Frames(cx - m, cy - m, size, size, all, n / (MathF.PI / 2) * speed);
    }

    /// <summary>A lamp on a post, lit; returns where its light is.</summary>
    public static V2 LampPost(Sheet s, float x, float foot, float h, float tone, uint lamp = 0xFFDE88)
    {
        int w = Math.Max(1, (int)(h * 0.035f));
        for (int y = (int)(foot - h); y < foot; y++) for (int k = 0; k < w; k++) s.Set((int)x + k, y, Iron[tone + (k == 0 ? 0.14f : -0.08f)]);
        for (int k = -w * 2; k < w * 3; k++) { s.Set((int)x + k, (int)foot - 1, Iron[tone]); s.Set((int)x + k, (int)foot - 2, Iron[tone + 0.08f]); }
        float lh = h * 0.17f, lw = h * 0.11f, ly = foot - h;
        for (int y = 0; y < lh; y++)
        {
            float hw = lw * (0.36f + 0.2f * y / lh);
            for (int k = (int)-hw - 1; k <= hw + 1; k++)
                s.Set((int)x + k, (int)(ly - lh + y), MathF.Abs(k) >= hw || y == 0 || y >= lh - 1 ? Iron[tone] : Tone.Mix(Tone.Rgb(lamp), Tone.Rgb(0xFFFBE0), 1 - MathF.Abs(k) / hw));
        }
        for (int y = 0; y < lh * 0.5f; y++) for (int k = -(int)(lw * 0.6f * y / (lh * 0.5f)); k <= lw * 0.6f * y / (lh * 0.5f); k++) s.Set((int)x + k, (int)(ly - lh * 1.5f + y), Iron[tone + 0.04f]);
        return new V2(x, ly - lh / 2);
    }

    /// <summary>A fence running from one point to another, its posts leaning a little.</summary>
    public static void Fence(Sheet s, V2 a, V2 b, float h0, float h1, int posts, float tone, int seed, Ramp? wood = null, int rails = 2)
    {
        var r = wood ?? Timber;
        for (int q = 0; q < rails; q++)
        {
            float up = 0.42f + q * 0.38f;
            Brush.Beam(s, a - new V2(0, h0 * up), b - new V2(0, h1 * up), Math.Max(1.6f, (h0 + h1) * 0.05f), r, tone + 0.04f, -1, seed + q);
        }
        for (int i = 0; i < posts; i++)
        {
            float t = posts == 1 ? 0 : i / (posts - 1f);
            // (Nearer posts stand further apart.)
            t = h1 < h0 ? 1 - MathF.Pow(1 - t, 1.5f) : MathF.Pow(t, 1.5f);
            var p = V2.Lerp(a, b, t);
            float h = h0 + (h1 - h0) * t, lean = (N.H(i, 3, seed) - 0.5f) * h * 0.14f;
            Brush.Beam(s, p, p - new V2(lean, h * (0.95f + 0.12f * N.H(i, 5, seed))), Math.Max(2, h * 0.13f), r, tone, -1, seed + i * 3);
        }
    }

    /// <summary>A sleeping or sitting cat, the size of a loaf or bigger.</summary>
    public static void Cat(Sheet s, float x, float y, float k, Ramp fur, float tone, V2 light, bool asleep)
    {
        void Blob(float cx, float cy, float rx, float ry, float t)
        {
            for (int yy = (int)(cy - ry); yy <= cy + ry; yy++)
                for (int xx = (int)(cx - rx); xx <= cx + rx; xx++)
                {
                    float dx = (xx + 0.5f - cx) / rx, dy = (yy + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy > 1) continue;
                    s.Set(xx, yy, fur[tone + t + (dx * light.X + dy * light.Y) * 0.26f + (N.H(xx, yy / 2, 5) - 0.5f) * 0.1f + (MathF.Sin(xx * 1.1f / k) > 0.72f ? -0.1f : 0)]);
                }
        }
        void Ear(float ex, float ey) { for (int q = 0; q < 3 * k; q++) for (int xx = 0; xx <= (3 * k - q) * 0.6f; xx++) s.Set((int)(ex + xx), (int)(ey - q), fur[tone + 0.04f]); }
        if (asleep)
        {
            Blob(x, y - 4.4f * k, 9 * k, 4.8f * k, 0);
            Blob(x - 6.6f * k, y - 3.6f * k, 4 * k, 3.4f * k, 0.08f);
            Ear(x - 9.4f * k, y - 6 * k); Ear(x - 6 * k, y - 6.4f * k);
            for (float a = 0.2f; a < 2.4f; a += 0.1f / k) s.Set((int)(x + MathF.Cos(a) * 9 * k), (int)(y - 2.4f * k + MathF.Sin(a) * 2.4f * k), fur[tone + 0.12f]);
        }
        else
        {
            Blob(x, y - 6 * k, 4.6f * k, 6 * k, 0);
            Blob(x + 0.6f * k, y - 13.6f * k, 3.7f * k, 3.4f * k, 0.06f);
            Ear(x - 2.6f * k, y - 15.4f * k); Ear(x + 1.6f * k, y - 15.4f * k);
            for (float t = 0; t < 1; t += 0.06f / k) for (int q = 0; q < 1.6f * k; q++) s.Set((int)(x - 4 * k - MathF.Sin(t * 3) * 5 * k), (int)(y - 1 - t * 5 * k) - q, fur[tone]);
        }
    }

    /// <summary>
    /// A cat asleep on something, near enough to see its stripes and whiskers: curled round, its tail over its paws. Its
    /// side goes up and down as it breathes (breath, 0 to 1). It lies with its feet at y; k is about a centimetre.
    /// </summary>
    public static void CatNapping(Sheet s, float x, float y, float k, Ramp fur, Ramp pale, V3 light, float breath = 0)
    {
        light = V3.Normalize(light);
        void Blob(float cx, float cy, float rx, float ry, float lift, Ramp of, Func<float, float, float>? mark = null)
        {
            for (int yy = (int)(y + (cy - ry) * k); yy <= y + (cy + ry) * k; yy++)
                for (int xx = (int)(x + (cx - rx) * k); xx <= x + (cx + rx) * k; xx++)
                {
                    float dx = ((xx + 0.5f - x) / k - cx) / rx, dy = ((yy + 0.5f - y) / k - cy) / ry, d = dx * dx + dy * dy;
                    // (Fur: the edge isn't quite even.)
                    if (d > 1 - 0.12f * N.H(xx, yy, 7)) continue;
                    var n = new V3(dx, dy, MathF.Sqrt(MathF.Max(0, 1 - d)));
                    float lit = MathF.Max(0, V3.Dot(n, light)), t = 0.16f + 0.62f * lit + lift + (N.F(xx / (1.3f * k), yy / (2.6f * k), 5, 2) - 0.5f) * 0.16f;
                    if (d > 0.80f) t -= 0.10f;
                    if (mark != null) t += mark((xx + 0.5f - x) / k, (yy + 0.5f - y) / k);
                    s.Set(xx, yy, of[t]);
                }
        }
        void Ear(float ex, float ey, float lean, float tone)
        {
            for (int q = 0; q <= 5.2f * k; q++)
            {
                float v = q / (5.2f * k), half = (1 - v) * 2.7f * k, mid = x + (ex + lean * v) * k;
                for (int xx = (int)MathF.Round(mid - half); xx <= mid + half; xx++)
                    s.Set(xx, (int)(y + ey * k) - q, MathF.Abs(xx - mid) < half * 0.5f && v < 0.62f ? Tone.Mix(Tone.Rgb(0xC87868), fur[0.4f], 0.3f) : fur[tone + 0.1f * v]);
            }
        }
        float up = 0.5f * breath;
        float Stripes(float px, float py) => MathF.Sin(px * 1.25f + MathF.Sin(py * 0.5f) * 0.9f) > 0.45f && py < -5.5f ? -0.17f : 0;
        // Its back and side, the hind leg folded against it, the chest.
        Blob(2, -8.6f - up * 0.5f, 16, 9 + up, 0, fur, Stripes);
        Blob(10, -6.6f, 8.6f, 7 + up * 0.4f, 0.05f, fur, (px, py) => MathF.Sin((px - 10) * (px - 10) * 0.12f + py * 1.1f) > 0.6f ? -0.13f : 0);
        Blob(-6, -4.6f, 7, 4.6f, 0.03f, pale);
        // The head on its paws.
        Ear(-18.2f, -12.4f, -1.2f, 0.42f);
        Ear(-9.6f, -13, 1.4f, 0.5f);
        Blob(-13.6f, -8.4f, 7.8f, 6.6f, 0.06f, fur, (px, py) => py < -11 && MathF.Abs(MathF.Sin((px + 13.6f) * 1.35f)) > 0.86f ? -0.18f : 0);
        Blob(-14.4f, -5.4f, 4.4f, 3, 0.10f, pale);
        Blob(-17, -1.7f, 3.8f, 1.9f, 0.10f, pale);
        Blob(-9.6f, -1.6f, 4, 1.8f, 0.06f, pale);
        // The tail comes round from behind and lies along the front, ringed, its tip pale.
        for (float t = 0; t <= 1; t += 0.012f / MathF.Max(1, k))
        {
            float a = t * 2.5f - 0.35f, px = 2.5f + MathF.Cos(a) * 15.6f, py = -4.2f + MathF.Sin(a) * 2.9f, r = 1.9f - 0.5f * t;
            var of = t > 0.86f ? pale : fur;
            float ring = t < 0.86f && MathF.Sin(t * 34) > 0.35f ? -0.16f : 0;
            for (int yy = (int)(-r * k); yy <= r * k; yy++)
                for (int xx = (int)(-r * k); xx <= r * k; xx++)
                    if (xx * xx + yy * yy <= r * r * k * k) s.Set((int)(x + px * k) + xx, (int)(y + py * k) + yy, of[0.50f - yy / (r * k) * 0.26f + ring]);
        }
        // Shut eyes, a pink nose, the line of the mouth, whiskers.
        void Dot(float px, float py, V3 c, float a = 1) => s.Tint((int)MathF.Floor(x + px * k), (int)MathF.Floor(y + py * k), c, a);
        var ink = fur[0.02f];
        foreach (float ex in new[] { -17.4f, -11.4f })
            for (float t = -1; t <= 1; t += 0.3f / k) Dot(ex + t * 1.7f, -8.2f + (1 - t * t) * 0.9f, ink);
        for (float px = -0.9f; px <= 0.9f; px += 0.4f / k) for (float py = 0; py < 1.1f; py += 0.5f / k) if (MathF.Abs(px) < 1 - py * 0.8f) Dot(-14.6f + px, -6.4f + py, Tone.Rgb(0xD07A70));
        for (float t = 0; t <= 1; t += 0.25f / k) { Dot(-14.6f - t * 1.5f, -4.9f + MathF.Sin(t * 3) * 0.5f, ink, 0.8f); Dot(-14.6f + t * 1.5f, -4.9f + MathF.Sin(t * 3) * 0.5f, ink, 0.8f); }
        for (int w = 0; w < 3; w++)
            for (float t = 0; t < 1; t += 0.12f / k) { Dot(-17.4f - t * 5, -5.6f + w * 0.8f + t * (w - 1) * 1.6f, Tone.Rgb(0xFFF4DC), 0.55f); Dot(-11.8f + t * 4.4f, -5.6f + w * 0.8f + t * (w - 1) * 1.6f, Tone.Rgb(0xFFF4DC), 0.5f); }
    }

    /// <summary>A crow (or any perched bird) as big as asked.</summary>
    public static void Crow(Sheet s, float x, float y, float k, bool left, float tone = 0.4f)
    {
        var r = new Ramp(0x08090E, 0x1A1E2A, 0x3C465C, 0x76849C);
        int d = left ? -1 : 1;
        void Dot(float px, float py, float t) => s.Set((int)MathF.Round(x + px * d * k), (int)MathF.Round(y + py * k), r[t + tone - 0.4f]);
        for (float py = -9; py <= 0; py += 0.5f / k)
            for (float px = -9; px <= 7; px += 0.5f / k)
            {
                float bx = (px + 0.5f) * 0.9f + (py + 4.5f) * 0.55f, by = py + 4.6f - px * 0.2f;
                if (bx * bx / 20 + by * by / 7.4f < 1) Dot(px, py, 0.32f - by * 0.06f);
                float hx = px - 3.2f, hy = py + 7.6f;
                if (hx * hx + hy * hy < 4.4f) Dot(px, py, 0.4f - hy * 0.08f);
                if (px < -2 && px > -9 && MathF.Abs(py + 2.4f - px * 0.22f) < 1) Dot(px, py, 0.24f);
                if (px > 4.6f && px < 7.4f && MathF.Abs(py + 7.2f) < 1 - (px - 4.6f) * 0.3f) Dot(px, py, 0.2f);
            }
        Dot(3.8f, -8, 1.2f); Dot(0, 0.6f, 0.2f); Dot(1, 0.6f, 0.2f);
    }
}
