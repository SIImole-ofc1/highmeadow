using Microsoft.Xna.Framework;

namespace Highmeadow.Art;

/// <summary>
/// A canvas for the loading screen's paintings. Colour is kept in floats and laid on with soft shapes
/// shaded by the light, noise skies and mountains, glows and reflections; then the painting is finished
/// with a brushy oil filter, a bloom on the brightest light, a colour grade, grain and a vignette.
/// Everything is placed on a 640 by 480 sheet and scaled to the canvas, so a painting looks the same at
/// any size. Pure CPU work, safe to paint on a background thread.
/// </summary>
public sealed class Painting
{
    public const float SW = 640, SH = 480;
    public readonly int W, H;
    readonly float _k;
    readonly Vector3[] _px;
    /// <summary>The way to the light, on the sheet (x right, y down). Shapes are lit on that side.</summary>
    public Vector2 Light = Vector2.Normalize(new Vector2(-0.6f, -0.8f));

    public Painting(int w, int h)
    {
        W = w; H = h; _k = w / SW;
        _px = new Vector3[w * h];
    }

    public static Vector3 C(uint hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
    public static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    public static float Sat(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Smooth(float a, float b, float v) { float t = Sat((v - a) / (b - a)); return t * t * (3 - 2 * t); }

    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    public static float Noise(float x, float y, int s)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    public static float Fbm(float x, float y, int s, int oct = 4)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int i = 0; i < oct; i++)
        {
            sum += Noise(x, y, s + i * 17) * amp;
            norm += amp; amp *= 0.5f; x *= 2.03f; y *= 2.03f;
        }
        return sum / norm;
    }

    /// <summary>A bit over one real pixel, in sheet units: how soft an edge is.</summary>
    public float Soft => 1.3f / _k;
    static float Edge(float inside, float soft) => Sat(inside / soft + 0.5f);

    /// <summary>Paints every pixel of the box (sheet units) with how much of it is covered and the colour there.</summary>
    public void Shape(float x0, float y0, float x1, float y1, Func<float, float, float> cover, Func<float, float, Vector3> col, bool add = false)
    {
        int ax = Math.Max(0, (int)(x0 * _k) - 1), bx = Math.Min(W - 1, (int)(x1 * _k) + 1);
        int ay = Math.Max(0, (int)(y0 * _k) - 1), by = Math.Min(H - 1, (int)(y1 * _k) + 1);
        for (int py = ay; py <= by; py++)
        {
            float vy = (py + 0.5f) / _k;
            int row = py * W;
            for (int px = ax; px <= bx; px++)
            {
                float vx = (px + 0.5f) / _k;
                float a = cover(vx, vy);
                if (a <= 0.002f) continue;
                if (a > 1) a = 1;
                var c = col(vx, vy);
                ref var p = ref _px[row + px];
                if (add) p += c * a; else p += (c - p) * a;
            }
        }
    }

    public Vector3 At(float x, float y)
    {
        int px = Math.Clamp((int)(x * _k), 0, W - 1), py = Math.Clamp((int)(y * _k), 0, H - 1);
        return _px[py * W + px];
    }

    /// <summary>A sky: colours from top to bottom at the given heights.</summary>
    public void Sky(params (float Y, Vector3 Col)[] stops) => Shape(0, 0, SW, SH, (_, _) => 1, (x, y) =>
    {
        var c = stops[0].Col;
        for (int i = 1; i < stops.Length; i++)
            if (y > stops[i - 1].Y) c = Mix(stops[i - 1].Col, stops[i].Col, Smooth(stops[i - 1].Y, stops[i].Y, y));
        return c + new Vector3((Noise(x * 0.9f, y * 0.9f, 3) - 0.5f) * 0.012f);
    });

    /// <summary>Light added around a point, fading out to the edge (squash flattens it).</summary>
    public void Glow(float cx, float cy, float r, Vector3 col, float strength, float squash = 1) =>
        Shape(cx - r, cy - r * squash, cx + r, cy + r * squash, (x, y) =>
        {
            float dx = (x - cx) / r, dy = (y - cy) / (r * squash);
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d >= 1) return 0;
            float f = 1 - d;
            return f * f * strength;
        }, (_, _) => col, add: true);

    /// <summary>A flat ellipse.</summary>
    public void Ellipse(float cx, float cy, float rx, float ry, Vector3 col, float alpha = 1, float soft = 0) =>
        Shape(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) =>
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            return Edge((1 - d) * MathF.Min(rx, ry), Soft + soft) * alpha;
        }, (_, _) => col);

    /// <summary>
    /// A round, lit volume: dark on the side away from the light, light on the side facing it, with a
    /// rough edge and a little painted texture. A group centre lights a cluster of balls as one form.
    /// </summary>
    public void Ball(float cx, float cy, float rx, float ry, Vector3 dark, Vector3 lit, float rough = 0, int seed = 0,
        float tex = 0.12f, float alpha = 1, Vector2? group = null, float groupR = 0)
    {
        float m = 1 + rough;
        Shape(cx - rx * m, cy - ry * m, cx + rx * m, cy + ry * m, (x, y) =>
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (rough > 0)
            {
                float ang = MathF.Atan2(dy, dx);
                d /= 1 + rough * (Fbm(MathF.Cos(ang) * 2.2f + seed * 3.1f, MathF.Sin(ang) * 2.2f, seed, 3) - 0.5f) * 2;
            }
            return Edge((1 - d) * MathF.Min(rx, ry), Soft) * alpha;
        }, (x, y) =>
        {
            var n = new Vector2((x - cx) / rx, (y - cy) / ry);
            if (group is { } g) n = n * 0.45f + (new Vector2(x, y) - g) / groupR * 0.55f;
            float l = 0.5f + 0.62f * (n.X * Light.X + n.Y * Light.Y) + (Fbm(x * 0.09f, y * 0.09f, seed + 7, 3) - 0.5f) * tex * 2;
            return Mix(dark, lit, Sat(l));
        });
    }

    /// <summary>A polygon, coloured by a function of the point (or one colour).</summary>
    public void Poly(Vector2[] pts, Func<float, float, Vector3> col, float alpha = 1)
    {
        float x0 = pts.Min(p => p.X), x1 = pts.Max(p => p.X), y0 = pts.Min(p => p.Y), y1 = pts.Max(p => p.Y);
        Shape(x0, y0, x1, y1, (x, y) =>
        {
            bool inside = false;
            float best = float.MaxValue;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                var a = pts[j]; var b = pts[i];
                if ((b.Y > y) != (a.Y > y) && x < (a.X - b.X) * (y - b.Y) / (a.Y - b.Y) + b.X) inside = !inside;
                var ab = a - b; var pb = new Vector2(x, y) - b;
                float t = Sat(Vector2.Dot(pb, ab) / Math.Max(1e-5f, ab.LengthSquared()));
                best = MathF.Min(best, (pb - ab * t).LengthSquared());
            }
            float dist = MathF.Sqrt(best);
            return Edge(inside ? dist : -dist, Soft) * alpha;
        }, col);
    }

    public void Poly(Vector2[] pts, Vector3 col, float alpha = 1) => Poly(pts, (_, _) => col, alpha);

    public static Vector2[] Pts(params float[] xy)
    {
        var p = new Vector2[xy.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        return p;
    }

    /// <summary>A tapering brush stroke from one point to another, lit across its width if given a light colour.</summary>
    public void Stroke(float x0, float y0, float x1, float y1, float w0, float w1, Vector3 col, float alpha = 1, Vector3? lit = null, bool add = false)
    {
        var a = new Vector2(x0, y0); var ab = new Vector2(x1, y1) - a;
        float len2 = Math.Max(1e-5f, ab.LengthSquared());
        float pad = Math.Max(w0, w1) / 2 + 2;
        Shape(MathF.Min(x0, x1) - pad, MathF.Min(y0, y1) - pad, MathF.Max(x0, x1) + pad, MathF.Max(y0, y1) + pad, (x, y) =>
        {
            var ap = new Vector2(x, y) - a;
            float t = Sat(Vector2.Dot(ap, ab) / len2);
            float hw = (w0 + (w1 - w0) * t) / 2;
            float d = (ap - ab * t).Length();
            return Edge(hw - d, Soft) * alpha;
        }, (x, y) =>
        {
            if (lit is not { } l) return col;
            var ap = new Vector2(x, y) - a;
            float t = Sat(Vector2.Dot(ap, ab) / len2);
            float hw = Math.Max(0.3f, (w0 + (w1 - w0) * t) / 2);
            var n = (ap - ab * t) / hw;
            return Mix(col, l, Sat(0.5f + 0.7f * (n.X * Light.X + n.Y * Light.Y)));
        }, add);
    }

    /// <summary>A brush stroke along a path of points, its width running from w0 to w1.</summary>
    public void Path(Vector2[] pts, float w0, float w1, Vector3 col, Vector3? lit = null, float alpha = 1)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            float a = w0 + (w1 - w0) * i / (pts.Length - 1), b = w0 + (w1 - w0) * (i + 1) / (pts.Length - 1);
            Stroke(pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y, a, b, col, alpha, lit);
        }
    }

    /// <summary>
    /// A range of hills or mountains: everything below a noisy skyline, lit where its slopes face the light,
    /// with rocky facets, snow on the tops if asked, and haze. Returns the skyline's height at any x.
    /// </summary>
    public Func<float, float> Ridge(float baseY, float amp, float scale, int seed, Vector3 dark, Vector3 lit,
        float sharp = 0.5f, float snow = 0, Vector3? haze = null, float hazeAmt = 0, float baseFog = 0, Vector3? snowCol = null)
    {
        var sky = new float[W + 8];
        float Y(float x)
        {
            float n = Fbm(x / scale, 0.5f, seed, 5);
            float r = 1 - MathF.Abs(2 * Fbm(x / scale * 0.7f, 3.3f, seed + 5, 4) - 1);
            float crag = Fbm(x / scale * 6, 7.7f, seed + 6, 3) - 0.5f;
            return baseY - amp * Sat((n * (1 - sharp) + r * sharp - 0.28f) / 0.5f + crag * 0.12f * sharp);
        }
        for (int i = 0; i < sky.Length; i++) sky[i] = Y((i - 4 + 0.5f) / _k);
        float At(float x) => sky[Math.Clamp((int)(x * _k) + 4, 0, sky.Length - 1)];
        float top = sky.Min();
        var hz = haze ?? Vector3.Zero;
        var sc = snowCol ?? C(0xF2F6FA);
        Shape(0, top - 2, SW, SH, (x, y) => Edge(y - At(x), Soft), (x, y) =>
        {
            float s = (At(x + 3) - At(x - 3)) / 6;
            var n = Vector2.Normalize(new Vector2(s, -1));
            float dd = y - At(x);
            // Rocky facets running down the slopes both ways: one side of each fold catches the light.
            float f1 = Fbm((x + dd * 0.8f) / scale * 5, dd / scale * 4, seed + 9, 4);
            float f2 = Fbm((x - dd * 0.8f) / scale * 5, dd / scale * 4, seed + 19, 4);
            float fold = (f1 - f2) * MathF.Sign(Light.X == 0 ? 1 : -Light.X);
            float l = Sat(0.42f + 0.7f * (n.X * Light.X * 1.6f + n.Y * Light.Y * 0.4f) + fold * 2.2f + (f1 - 0.5f) * 0.3f - dd / (amp * 2.2f));
            var c = Mix(dark, lit, l);
            if (snow > 0)
            {
                float alt = Sat((baseY - At(x)) / amp);
                float depth = snow * amp * (0.25f + 0.9f * Fbm(x * 0.05f, y * 0.02f, seed + 3, 3)) * alt;
                float sn = Smooth(depth, depth * 0.6f, dd) * Smooth(0.35f, 0.6f, alt);
                c = Mix(c, sc * (0.62f + 0.45f * l), sn);
            }
            float f = hazeAmt + baseFog * Smooth(0, amp * 1.2f, dd);
            return Mix(c, hz, Sat(f));
        });
        return At;
    }

    /// <summary>A band of mist around a height, broken into wisps.</summary>
    public void Fog(float y, float h, Vector3 col, float alpha, int seed) =>
        Shape(0, y - h, SW, y + h, (x, yy) =>
        {
            float t = 1 - MathF.Abs(yy - y) / h;
            if (t <= 0) return 0;
            return t * t * alpha * (0.45f + 1.1f * Fbm(x * 0.008f + yy * 0.002f, yy * 0.03f, seed, 4));
        }, (_, _) => col);

    /// <summary>Clouds between two heights: lit on the edge toward the light, shadowed underneath.</summary>
    public void Clouds(float y0, float y1, Vector3 shade, Vector3 lit, float cover, int seed, float scale = 110, float alpha = 1)
    {
        float Dens(float x, float y)
        {
            float wx = Fbm(x / scale * 0.6f, y / scale, seed + 40, 3) * 1.6f;
            return Fbm(x / scale + wx, y / (scale * 0.38f), seed, 5);
        }
        float mid = (y0 + y1) / 2, half = (y1 - y0) / 2;
        Shape(0, y0, SW, y1, (x, y) =>
        {
            float band = 1 - MathF.Pow(MathF.Abs(y - mid) / half, 2);
            if (band <= 0) return 0;
            return Smooth(1 - cover, 1 - cover + 0.22f, Dens(x, y) * (0.75f + 0.25f * band)) * band * alpha;
        }, (x, y) =>
        {
            float here = Dens(x, y), toward = Dens(x + Light.X * 10, y + Light.Y * 10);
            float l = Sat(0.5f + (toward < here ? 1 : -1) * 0 + (here - toward) * 7 + (mid - y) / half * 0.25f);
            return Mix(shade, lit, l);
        });
    }

    /// <summary>Stars above a height, a few bright with little glows.</summary>
    public void Stars(int count, float maxY, int seed, float bright = 1)
    {
        var r = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = r.NextSingle() * SW, y = r.NextSingle() * r.NextSingle() * maxY;
            float b = (0.3f + r.NextSingle() * 0.7f) * bright * (1 - y / maxY * 0.6f);
            var c = Mix(C(0xCFE0FF), C(0xFFF0D0), r.NextSingle());
            Ellipse(x, y, 0.5f + b * 0.6f, 0.5f + b * 0.6f, c, b);
            if (r.NextSingle() < 0.08f) Glow(x, y, 6 + b * 6, c, 0.35f * b);
        }
    }

    /// <summary>Rays of light fanning out from a point (the sun behind clouds, a high window).</summary>
    public void Rays(float cx, float cy, float reach, Vector3 col, float strength, int seed, float x0 = 0, float x1 = SW, float y0 = 0, float y1 = SH) =>
        Shape(x0, y0, x1, y1, (x, y) =>
        {
            float dx = x - cx, dy = y - cy;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d >= reach) return 0;
            float ang = MathF.Atan2(dy, dx);
            float ray = Smooth(0.5f, 0.85f, Noise(ang * 14, 0.5f, seed)) * 0.8f + 0.2f;
            float f = 1 - d / reach;
            return ray * f * f * strength;
        }, (_, _) => col, add: true);

    /// <summary>
    /// Water from y0 down to y1: a broken, darkened mirror of what's above the waterline, tinted with
    /// depth, with glints where the light catches the ripples.
    /// </summary>
    public void Water(float y0, float y1, Vector3 tint, float tintAmt, int seed, Vector3 glint, float ripple = 2.5f, float x0 = 0, float x1 = SW) =>
        Shape(x0, y0, x1, y1, (x, y) => Edge(y - y0, Soft), (x, y) =>
        {
            float dy = y - y0;
            float wav = (Noise(x * 0.015f, y * 0.35f, seed) - 0.5f) * ripple * (1 + dy * 0.05f);
            var c = At(x + wav, y0 - dy * 1.05f - 1 + wav * 0.3f) * 0.78f;
            c = Mix(c, tint, Sat(tintAmt + dy / Math.Max(1, y1 - y0) * 0.35f));
            float g = Noise(x * 0.06f, y * 0.9f, seed + 3);
            c += glint * Smooth(0.72f, 0.9f, g) * 0.5f;
            float line = Smooth(1.6f, 0, dy);
            return c + glint * line * 0.25f;
        });

    /// <summary>Little things scattered in a box: blossoms, sparks, fireflies, snow.</summary>
    public void Dots(int count, int seed, float x0, float y0, float x1, float y1, Vector3 col, float rMin, float rMax, float alpha = 1, bool glow = false)
    {
        var r = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = x0 + r.NextSingle() * (x1 - x0), y = y0 + r.NextSingle() * (y1 - y0);
            float rad = rMin + r.NextSingle() * (rMax - rMin);
            if (glow) Glow(x, y, rad * 5, col, 0.4f * alpha);
            Ellipse(x, y, rad, rad * (0.7f + r.NextSingle() * 0.3f), col, alpha * (0.6f + r.NextSingle() * 0.4f));
        }
    }

    /// <summary>Darkens (or tints) the whole painting toward a colour, more toward the edges if asked.</summary>
    public void Wash(Vector3 col, float alpha, float edge = 0) =>
        Shape(0, 0, SW, SH, (x, y) =>
        {
            float dx = (x / SW - 0.5f) * 2, dy = (y / SH - 0.5f) * 2;
            return alpha + edge * Sat(dx * dx * 0.5f + dy * dy * 0.6f);
        }, (_, _) => col);

    /// <summary>
    /// Finishes the painting: an oil-brush filter (each pixel takes the calmest patch of its neighbours,
    /// so colours settle into strokes), bloom on the brightest light, contrast and saturation, warm
    /// highlights and cool shadows, grain and a vignette. Returns the pixels.
    /// </summary>
    public Color[] Finish(float bloom = 0.62f, float vignette = 0.62f, float contrast = 1.14f, float saturation = 1.18f,
        Vector3? shadowTint = null, Vector3? lightTint = null, int brush = -1)
    {
        int r = brush >= 0 ? brush : Math.Max(2, (int)MathF.Round(2.4f * _k));
        var src = Kuwahara(r);
        Dabs(src, Math.Max(2, W / 240));
        Bloom(src, bloom);
        var sh = shadowTint ?? C(0x1A2440);
        var hi = lightTint ?? C(0xFFE8C8);
        var outPx = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                var c = src[i];
                float lum = c.X * 0.299f + c.Y * 0.587f + c.Z * 0.114f;
                c = new Vector3(lum) + (c - new Vector3(lum)) * saturation;
                c = (c - new Vector3(0.5f)) * contrast + new Vector3(0.5f);
                c = Mix(c, c * (sh * 2.2f), Sat(1 - lum * 2.2f) * 0.35f);
                c = Mix(c, c * hi * 1.12f, Sat(lum * 1.4f - 0.5f) * 0.4f);
                float dx = (x / (float)W - 0.5f) * 2, dy = (y / (float)H - 0.5f) * 2;
                float v = 1 - vignette * Sat((dx * dx + dy * dy) * 0.42f);
                c *= v;
                c += new Vector3((Hash(x, y, 77) - 0.5f) * 0.03f);
                outPx[i] = new Color(Sat(c.X), Sat(c.Y), Sat(c.Z));
            }
        return outPx;
    }

    /// <summary>Lays the colour on in small square dabs, each a shade lighter or darker than the next, for a hand-placed pixel look.</summary>
    void Dabs(Vector3[] px, int c)
    {
        for (int by = 0; by < H; by += c)
            for (int bx = 0; bx < W; bx += c)
            {
                int x1 = Math.Min(W, bx + c), y1 = Math.Min(H, by + c);
                Vector3 sum = Vector3.Zero;
                for (int y = by; y < y1; y++)
                    for (int x = bx; x < x1; x++) sum += px[y * W + x];
                var avg = sum / ((x1 - bx) * (y1 - by)) * (1 + (Hash(bx, by, 41) - 0.5f) * 0.05f);
                for (int y = by; y < y1; y++)
                    for (int x = bx; x < x1; x++) px[y * W + x] = avg;
            }
    }

    /// <summary>Specks of light hanging in the air: dust where the light is bright, or, for fireflies, anywhere in the dark lower half.</summary>
    public void Motes(int count, int seed, Vector3 col, bool fireflies)
    {
        var rng = new Random(seed * 13 + 5);
        for (int i = 0, tries = 0; i < count && tries < count * 30; tries++)
        {
            float x = rng.NextSingle() * SW, y = fireflies ? SH * (0.35f + 0.65f * rng.NextSingle()) : rng.NextSingle() * SH;
            var c = _px[Math.Clamp((int)(y * _k), 0, H - 1) * W + Math.Clamp((int)(x * _k), 0, W - 1)];
            float lum = c.X * 0.299f + c.Y * 0.587f + c.Z * 0.114f;
            if (!fireflies && lum < 0.42f + rng.NextSingle() * 0.35f) continue;
            i++;
            float r = (fireflies ? 1.0f : 0.5f) + rng.NextSingle() * rng.NextSingle() * 1.6f;
            Glow(x, y, r * 9, col, fireflies ? 0.6f : 0.35f);
            Ellipse(x, y, r, r, Vector3.Min(Vector3.One, col * 1.15f + new Vector3(0.25f)), 0.95f);
        }
    }

    Vector3[] Kuwahara(int r)
    {
        int w1 = W + 1;
        var sr = new double[w1 * (H + 1)]; var sg = new double[sr.Length]; var sb = new double[sr.Length];
        var sl = new double[sr.Length]; var sl2 = new double[sr.Length];
        for (int y = 0; y < H; y++)
        {
            double rr = 0, gg = 0, bb = 0, ll = 0, l2 = 0;
            for (int x = 0; x < W; x++)
            {
                var c = _px[y * W + x];
                double l = c.X * 0.299 + c.Y * 0.587 + c.Z * 0.114;
                rr += c.X; gg += c.Y; bb += c.Z; ll += l; l2 += l * l;
                int i = (y + 1) * w1 + x + 1, up = y * w1 + x + 1;
                sr[i] = sr[up] + rr; sg[i] = sg[up] + gg; sb[i] = sb[up] + bb; sl[i] = sl[up] + ll; sl2[i] = sl2[up] + l2;
            }
        }
        double Box(double[] s, int x0, int y0, int x1, int y1) => s[(y1 + 1) * w1 + x1 + 1] - s[y0 * w1 + x1 + 1] - s[(y1 + 1) * w1 + x0] + s[y0 * w1 + x0];
        var outPx = new Vector3[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                double bestVar = double.MaxValue; Vector3 best = _px[y * W + x];
                for (int q = 0; q < 4; q++)
                {
                    int x0 = q % 2 == 0 ? x - r : x, x1 = q % 2 == 0 ? x : x + r;
                    int y0 = q < 2 ? y - r : y, y1 = q < 2 ? y : y + r;
                    x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W - 1, x1); y1 = Math.Min(H - 1, y1);
                    double n = (x1 - x0 + 1) * (y1 - y0 + 1);
                    double ml = Box(sl, x0, y0, x1, y1) / n;
                    double v = Box(sl2, x0, y0, x1, y1) / n - ml * ml;
                    if (v < bestVar)
                    {
                        bestVar = v;
                        best = new Vector3((float)(Box(sr, x0, y0, x1, y1) / n), (float)(Box(sg, x0, y0, x1, y1) / n), (float)(Box(sb, x0, y0, x1, y1) / n));
                    }
                }
                outPx[y * W + x] = best;
            }
        return outPx;
    }

    void Bloom(Vector3[] px, float strength)
    {
        if (strength <= 0) return;
        int bw = Math.Max(1, W / 4), bh = Math.Max(1, H / 4);
        var b = new Vector3[bw * bh];
        for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw; x++)
            {
                Vector3 sum = Vector3.Zero;
                for (int j = 0; j < 4; j++)
                    for (int i = 0; i < 4; i++)
                    {
                        var c = px[Math.Min(H - 1, y * 4 + j) * W + Math.Min(W - 1, x * 4 + i)];
                        float lum = c.X * 0.299f + c.Y * 0.587f + c.Z * 0.114f;
                        sum += c * Sat((lum - 0.8f) * 3f);
                    }
                b[y * bw + x] = sum / 16;
            }
        var tmp = new Vector3[b.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    Vector3 s = Vector3.Zero;
                    for (int d = -3; d <= 3; d++) s += b[y * bw + Math.Clamp(x + d, 0, bw - 1)];
                    tmp[y * bw + x] = s / 7;
                }
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    Vector3 s = Vector3.Zero;
                    for (int d = -3; d <= 3; d++) s += tmp[Math.Clamp(y + d, 0, bh - 1) * bw + x];
                    b[y * bw + x] = s / 7;
                }
        }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = Math.Clamp(x / 4f - 0.5f, 0, bw - 1), fy = Math.Clamp(y / 4f - 0.5f, 0, bh - 1);
                int ix = (int)fx, iy = (int)fy, jx = Math.Min(bw - 1, ix + 1), jy = Math.Min(bh - 1, iy + 1);
                float tx = fx - ix, ty = fy - iy;
                var top = Vector3.Lerp(b[iy * bw + ix], b[iy * bw + jx], tx);
                var bot = Vector3.Lerp(b[jy * bw + ix], b[jy * bw + jx], tx);
                px[y * W + x] += Vector3.Lerp(top, bot, ty) * strength * 2.2f;
            }
    }
}
