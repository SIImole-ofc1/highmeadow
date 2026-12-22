using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;

namespace Highmeadow.Art;

/// <summary>
/// Little drawings in brown ink with a wash of watercolour, as somebody might leave in the margin of a page:
/// something that grows in each season.
/// </summary>
public static class Sketches
{
    public const int W = 92, H = 62;

    /// <summary>A pen that draws soft curves through points and a brush that lays thin colour a little beside the lines.</summary>
    sealed class Pen
    {
        readonly float[] _ink = new float[W * H];
        readonly Vector4[] _wash = new Vector4[W * H];
        int _n;

        void Dot(float x, float y, float a)
        {
            int px = (int)MathF.Round(x), py = (int)MathF.Round(y);
            if (px < 0 || py < 0 || px >= W || py >= H) return;
            _ink[py * W + px] = MathF.Max(_ink[py * W + px], a);
        }

        /// <summary>A line through the points (x, y, x, y, ...), thin where the pen lands and lifts.</summary>
        public void Line(float press, params float[] p)
        {
            int n = p.Length / 2;
            _n++;
            Vector2 At(int i) { i = Math.Clamp(i, 0, n - 1); return new Vector2(p[i * 2], p[i * 2 + 1]); }
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                int steps = (int)(Vector2.Distance(b, c) * 2.4f) + 2;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps, whole = (i + t) / (n - 1);
                    var q = Vector2.CatmullRom(a, b, c, d, t);
                    float lift = MathF.Min(1, MathF.Min(whole, 1 - whole) * 5 + 0.45f);
                    Dot(q.X, q.Y, press * lift * (0.72f + 0.28f * N.V(k * 0.2f, i, 30 + _n)));
                }
            }
        }

        public void Ring(float press, float cx, float cy, float rx, float ry)
        {
            var p = new float[18];
            for (int i = 0; i < 9; i++) (p[i * 2], p[i * 2 + 1]) = (cx + MathF.Cos(i * MathF.Tau / 8) * rx, cy + MathF.Sin(i * MathF.Tau / 8) * ry);
            Line(press, p);
        }

        /// <summary>A blot of thin colour, darker where it dried at its edge.</summary>
        public void Wash(uint colour, float a, float cx, float cy, float rx, float ry, float turn = 0)
        {
            var c = ColorX.Hex(colour).ToVector3();
            float cos = MathF.Cos(turn), sin = MathF.Sin(turn), r = MathF.Max(rx, ry) + 3;
            for (int y = Math.Max(0, (int)(cy - r)); y < Math.Min(H, cy + r); y++)
                for (int x = Math.Max(0, (int)(cx - r)); x < Math.Min(W, cx + r); x++)
                {
                    float dx = x - cx, dy = y - cy, u = (dx * cos + dy * sin) / rx, v = (dy * cos - dx * sin) / ry;
                    float d = MathF.Sqrt(u * u + v * v) + (N.V(x / 3.5f, y / 3.5f, 77) - 0.5f) * 0.5f;
                    if (d > 1) continue;
                    float k = a * (0.62f + 0.38f * N.V(x / 6f, y / 5f, 78)) * (d > 0.82f ? 1.25f : 1);
                    var old = _wash[y * W + x];
                    float all = old.W + k * (1 - old.W);
                    var mix = Vector3.Lerp(new Vector3(old.X, old.Y, old.Z), c, old.W <= 0 ? 1 : k / all);
                    _wash[y * W + x] = new Vector4(mix, MathF.Min(0.85f, all));
                }
        }

        public Canvas Done()
        {
            var c = new Canvas(W, H);
            var ink = ColorX.Hex(0x5A3820).ToVector3();
            for (int i = 0; i < _ink.Length; i++)
            {
                float k = _ink[i], w = _wash[i].W, a = k + w * (1 - k);
                if (a <= 0.01f) continue;
                var v = (ink * k + new Vector3(_wash[i].X, _wash[i].Y, _wash[i].Z) * w * (1 - k)) / a;
                c.Px[i] = new Color(v.X, v.Y, v.Z, a);
            }
            return c;
        }
    }

    public static Canvas Of(Season season)
    {
        var p = new Pen();
        switch (season)
        {
            case Season.Spring: Tulips(p); break;
            case Season.Summer: Sunflower(p); break;
            case Season.Fall: Pumpkin(p); break;
            default: FirTwig(p); break;
        }
        return p.Done();
    }

    static void Tulips(Pen p)
    {
        void Tulip(float x, float foot, float top, float lean, uint colour, float k)
        {
            float hx = x + lean;
            p.Wash(colour, 0.62f, hx, top + 8 * k, 6.5f * k, 8 * k);
            p.Wash(0x7FA04A, 0.5f, x - 5 * k, foot - 11 * k, 3 * k, 12 * k, -0.35f);
            p.Wash(0x7FA04A, 0.5f, x + 5 * k, foot - 9 * k, 2.6f * k, 10 * k, 0.4f);
            p.Line(0.85f, x, foot, x + lean * 0.35f + 0.6f, (foot + top + 16 * k) / 2, hx, top + 16 * k);
            // The cup: a petal at each side and one between them.
            p.Line(0.95f, hx, top + 16 * k, hx - 6 * k, top + 11 * k, hx - 6 * k, top + 4 * k, hx - 4.6f * k, top - 1);
            p.Line(0.95f, hx, top + 16 * k, hx + 6 * k, top + 11 * k, hx + 6 * k, top + 4 * k, hx + 4.4f * k, top - 1);
            p.Line(0.8f, hx - 4.6f * k, top - 1, hx - 2 * k, top + 4 * k, hx, top - 2, hx + 2 * k, top + 4 * k, hx + 4.4f * k, top - 1);
            p.Line(0.45f, hx - 2 * k, top + 5 * k, hx - 2.4f * k, top + 10 * k);
            p.Line(0.45f, hx + 2 * k, top + 5 * k, hx + 1.8f * k, top + 11 * k);
            // Its leaves.
            p.Line(0.8f, x, foot, x - 6 * k, foot - 9 * k, x - 9 * k, foot - 22 * k);
            p.Line(0.7f, x - 9 * k, foot - 22 * k, x - 3 * k, foot - 12 * k, x, foot - 3);
            p.Line(0.8f, x + 1, foot, x + 7 * k, foot - 8 * k, x + 10 * k, foot - 18 * k);
            p.Line(0.7f, x + 10 * k, foot - 18 * k, x + 4 * k, foot - 10 * k, x + 1, foot - 3);
        }
        Tulip(27, 57, 6, -2, 0xE0708A, 1);
        Tulip(50, 58, 15, 3, 0xE8B84A, 0.86f);
        // A snowdrop, hanging its head.
        p.Wash(0xD8E4F0, 0.6f, 79, 34, 4, 6);
        p.Line(0.85f, 71, 58, 70, 44, 72, 30, 77, 26, 79, 29);
        p.Line(0.8f, 79, 29, 75, 34, 76, 40, 79, 36, 82, 40, 83, 34, 79, 29);
        p.Line(0.7f, 71, 58, 66, 50, 64, 40);
        foreach (int x in new[] { 12, 16, 38, 41, 61, 84 }) p.Line(0.55f, x, 59, x + (x % 3 - 1) * 1.5f, 53, x + (x % 3 - 1) * 3, 49);
        p.Line(0.4f, 8, 59, 30, 60, 60, 59, 88, 60);
    }

    static void Sunflower(Pen p)
    {
        const float cx = 40, cy = 20;
        p.Wash(0xF0B83A, 0.68f, cx, cy, 16, 15.5f);
        p.Wash(0x8A5428, 0.7f, cx, cy, 6.5f, 6.5f);
        for (int i = 0; i < 15; i++)
        {
            float a = i * MathF.Tau / 15 + 0.1f, l = 15.5f + (i % 3) * 1.2f;
            Vector2 d = new(MathF.Cos(a), MathF.Sin(a)), s = new(-d.Y, d.X), c = new(cx, cy);
            Vector2 from = c + d * 7.4f - s * 1.7f, to = c + d * 7.4f + s * 1.7f, tip = c + d * l, l1 = c + d * 11.5f - s * 2.4f, l2 = c + d * 11.5f + s * 2.4f;
            p.Line(0.85f, from.X, from.Y, l1.X, l1.Y, tip.X, tip.Y, l2.X, l2.Y, to.X, to.Y);
        }
        p.Ring(0.9f, cx, cy, 6.8f, 6.8f);
        for (int i = -2; i <= 2; i++)
        {
            float half = MathF.Sqrt(40 - i * i * 6.2f);
            p.Line(0.5f, cx - half * 0.7f + i * 1.2f, cy - half * 0.7f - i * 1.2f, cx + half * 0.7f + i * 1.2f, cy + half * 0.7f - i * 1.2f);
            p.Line(0.5f, cx - half * 0.7f - i * 1.2f, cy + half * 0.7f - i * 1.2f, cx + half * 0.7f - i * 1.2f, cy - half * 0.7f - i * 1.2f);
        }
        p.Wash(0x86A84E, 0.55f, 30, 48, 9, 4, 0.5f);
        p.Wash(0x86A84E, 0.55f, 53, 45, 9, 4, -0.5f);
        p.Line(0.9f, 40, 36, 41.5f, 47, 41, 60);
        p.Line(0.7f, 42, 36, 43, 47, 43, 60);
        p.Line(0.85f, 41, 54, 32, 53, 22, 43, 32, 44, 41, 53);
        p.Line(0.5f, 40, 53, 31, 48, 24, 44);
        p.Line(0.85f, 43, 51, 52, 50, 62, 40, 51, 40, 43, 50);
        p.Line(0.5f, 44, 50, 53, 45, 60, 41);
        // A bee, and the way it came.
        p.Wash(0xF0C048, 0.8f, 76, 15, 4.5f, 3);
        p.Ring(0.9f, 76, 15, 4.4f, 2.8f);
        p.Line(0.9f, 75, 12.5f, 74.5f, 17.5f);
        p.Line(0.9f, 78, 12.8f, 77.5f, 17.2f);
        p.Line(0.7f, 75, 12, 72, 8, 76, 7, 76.5f, 12);
        p.Line(0.7f, 77, 12, 80, 8, 82, 10, 78, 13);
        foreach (var (x, y) in new[] { (70f, 17f), (66.5f, 20f), (66f, 25f), (70f, 28f), (75f, 27f), (76.5f, 31f), (73.5f, 35f) }) p.Line(0.6f, x, y, x - 1, y + 1);
    }

    static void Pumpkin(Pen p)
    {
        p.Wash(0xE0843A, 0.7f, 36, 40, 24, 16.5f);
        p.Line(0.95f, 34, 26, 22, 24, 12, 34, 13, 48, 24, 56, 36, 57, 50, 56, 60, 47, 60, 34, 50, 25, 38, 26);
        p.Line(0.7f, 34, 26, 24, 32, 23, 46, 29, 56);
        p.Line(0.6f, 36, 26, 33, 38, 36, 57);
        p.Line(0.7f, 38, 26, 48, 32, 49, 46, 43, 56);
        for (int i = 0; i < 6; i++) p.Line(0.4f, 53 + i * 0.6f, 50 - i * 3.4f, 57.5f + i * 0.2f, 46.5f - i * 3.2f);
        p.Wash(0x8A7A3A, 0.6f, 38, 21, 3.5f, 6, 0.3f);
        p.Line(0.95f, 34, 27, 35, 20, 40, 14);
        p.Line(0.95f, 39, 27, 39, 21, 44, 16, 40, 14);
        // A tendril and a leaf.
        p.Line(0.75f, 39, 22, 50, 14, 58, 17, 57, 22, 53, 21, 54, 17, 62, 13, 68, 16);
        p.Wash(0x7F9A46, 0.6f, 21, 17, 9, 6, 0.4f);
        p.Line(0.85f, 34, 22, 28, 22, 25, 24, 19, 22, 12, 21, 13, 15, 10, 10, 18, 11, 24, 9, 28, 14, 33, 21);
        p.Line(0.5f, 33, 21, 24, 17, 14, 13);
        // A mushroom and an acorn beside it.
        p.Wash(0xC8583A, 0.65f, 77, 45, 8.5f, 5);
        p.Line(0.9f, 68, 48, 71, 41, 77, 39, 83, 41, 87, 48, 77, 50, 68, 48);
        p.Line(0.85f, 75, 50, 74, 58, 80, 58, 79, 50);
        foreach (var (x, y) in new[] { (73f, 45f), (78f, 42f), (82f, 46f) }) p.Ring(0.6f, x, y, 1, 1);
        p.Line(0.4f, 6, 58, 34, 60, 62, 59, 90, 60);
    }

    static void FirTwig(Pen p)
    {
        // The branch, its needles thick on both sides.
        p.Wash(0x5E8A5A, 0.42f, 36, 19, 32, 9, 0.24f);
        p.Line(0.95f, 4, 10, 24, 14, 48, 21, 72, 30);
        for (int i = 0; i < 26; i++)
        {
            float t = i / 25f, x = 6 + t * 66, y = 10.5f + t * t * 9 + t * 10.5f, l = 9 - t * 2.5f;
            p.Line(0.72f, x, y, x + l * 0.62f, y - l * 0.86f);
            p.Line(0.72f, x, y, x + l * 0.42f, y + l * 0.92f);
        }
        void Cone(float x, float y)
        {
            p.Wash(0xA8743C, 0.66f, x, y + 10, 6, 10);
            p.Line(0.7f, x, y - 7, x, y);
            p.Line(0.9f, x, y, x - 6, y + 6, x - 5, y + 15, x, y + 21, x + 5, y + 15, x + 6, y + 6, x, y);
            for (int r = 0; r < 4; r++)
            {
                float w = r is 0 or 3 ? 3.4f : 5.4f, ry = y + 4 + r * 4.3f;
                p.Line(0.65f, x - w, ry, x - w / 2, ry + 2.4f, x, ry, x + w / 2, ry + 2.4f, x + w, ry);
            }
        }
        Cone(33, 30);
        Cone(50, 36);
        // Holly berries where the twig was cut, and snowflakes.
        p.Wash(0xD04A3A, 0.85f, 9, 19, 3, 3);
        p.Wash(0xD04A3A, 0.85f, 15, 23, 3, 3);
        p.Ring(0.85f, 9, 19, 2.6f, 2.6f);
        p.Ring(0.85f, 15, 23, 2.6f, 2.6f);
        void Flake(float x, float y, float r)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * MathF.PI / 3 + 0.26f, dx = MathF.Cos(a) * r, dy = MathF.Sin(a) * r;
                p.Line(0.8f, x - dx, y - dy, x + dx, y + dy);
            }
            if (r < 5) return;
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.PI / 3 + 0.26f;
                Vector2 m = new(x + MathF.Cos(a) * r * 0.62f, y + MathF.Sin(a) * r * 0.62f);
                foreach (int s in new[] { -1, 1 }) p.Line(0.65f, m.X, m.Y, m.X + MathF.Cos(a + s * 0.9f) * r * 0.36f, m.Y + MathF.Sin(a + s * 0.9f) * r * 0.36f);
            }
        }
        p.Wash(0xA8C4E0, 0.35f, 80, 14, 8, 8);
        Flake(80, 13, 8);
        Flake(68, 47, 3.4f);
        Flake(12, 45, 5.2f);
        Flake(84, 38, 3);
    }
}
