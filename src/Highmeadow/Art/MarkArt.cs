using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What marks the hidden places out in the valley (see <see cref="Quests.Hidden"/>): a mound, a hollow log, an upturned
/// boat, the lairs of the great ones; each as it's found, and as it's left when it has been searched. Every picture is
/// <see cref="W"/> by <see cref="H"/>, and stands with its foot on row <see cref="Foot"/>, its middle at <see cref="Mid"/>.
/// </summary>
static class MarkArt
{
    public const int W = 48, H = 44, Foot = 38, Mid = 24;

    static readonly Dictionary<(Mark, bool, int), Print> Prints = new();

    /// <summary>The picture of a place, painted on another thread the first time it's asked for.</summary>
    public static Print Of(Mark m, bool searched, int season)
    {
        var key = (m, searched, season);
        if (!Prints.TryGetValue(key, out var p)) Prints[key] = p = new Print(() => Paint(m, searched, season));
        return p;
    }

    static readonly Color Ink = Hex(0x2A1E1C);
    static readonly Color[] Earth = { Hex(0x4A3020), Hex(0x6E4A2C), Hex(0x94683E), Hex(0xB88A56) };
    static readonly Color[] Wood = { Hex(0x4A2E1C), Hex(0x74492A), Hex(0x9C6A3C), Hex(0xC2915A) };
    static readonly Color[] Old = { Hex(0x4C4640), Hex(0x76695A), Hex(0x9C8E78), Hex(0xC0B49A) };
    static readonly Color[] Rocky = { Hex(0x4E4E5A), Hex(0x737480), Hex(0x9A9CA4), Hex(0xC4C6C8) };
    static readonly Color[] Moss = { Hex(0x35531F), Hex(0x557A2C), Hex(0x86A840) };
    static readonly Color[] Cloth = { Hex(0x8A7A5C), Hex(0xB8A680), Hex(0xDCCDA6), Hex(0xF4E9CC) };
    static readonly Color[] Leather = { Hex(0x4E2A18), Hex(0x7C4626), Hex(0xA66838), Hex(0xCF9250) };
    static readonly Color[] Brass = { Hex(0x6A4818), Hex(0xA87A28), Hex(0xDCAE48), Hex(0xFFE59A) };

    static Color[] Grass(int season) => season switch
    {
        1 => new[] { Hex(0x35702A), Hex(0x57973A), Hex(0x86BE4E) },
        2 => new[] { Hex(0x7A6426), Hex(0xA88C38), Hex(0xCFB655) },
        3 => new[] { Hex(0x9DB4C6), Hex(0xC6D8E4), Hex(0xF2F8FC) },
        _ => new[] { Hex(0x3D7E32), Hex(0x62A844), Hex(0x96CF60) },
    };

    static float Rnd(int a, int b) => Noise.Hash(a, b, 733);

    public static Canvas Paint(Mark m, bool open, int season)
    {
        var c = new Canvas(W, H);
        Body(c, m, open, season);
        c.Outline(Ink);
        After(c, m, open, season);
        if (open) Dug(c, m);
        Tufts(c, (int)m, season);
        return c;
    }

    /// <summary>A few blades of grass (or a little snow) round its foot, so it stands in the meadow and not on it.</summary>
    static void Tufts(Canvas c, int seed, int season)
    {
        var g = Grass(season);
        int left = W, right = 0;
        for (int x = 0; x < W; x++)
            for (int y = Foot - 7; y <= Foot + 1; y++)
                if (c.Has(x, y)) { left = Math.Min(left, x); right = Math.Max(right, x); }
        if (right <= left) return;
        for (int x = left - 1; x <= right + 1; x++)
        {
            float r = Rnd(x, seed);
            if (r < 0.52f) continue;
            int high = 1 + (int)((r - 0.52f) * 8), y = Foot + 1 + (int)(Rnd(x, seed + 9) * 2);
            for (int k = 0; k < high; k++) c.Set(x + (k == high - 1 && r > 0.8f ? (x % 2 == 0 ? 1 : -1) : 0), y - k, g[k == 0 ? 0 : k == high - 1 ? 2 : 1]);
        }
    }

    /// <summary>Earth thrown up in front, where somebody has been looking.</summary>
    static void Dug(Canvas c, Mark m)
    {
        for (int i = 0; i < 26; i++)
        {
            float a = Rnd(i, 3) * MathF.Tau, r = MathF.Sqrt(Rnd(i, 4));
            int x = Mid + (int)(MathF.Cos(a) * r * 15), y = Foot + 2 + (int)(MathF.Sin(a) * r * 2.4f);
            c.Set(x, y, Earth[1 + (int)(Rnd(i, 5) * 2.9f)]);
            if (i % 3 == 0) c.Set(x + 1, y, Earth[1]);
        }
    }

    static void Stone(Canvas c, float cx, float cy, float rx, float ry, int seed, Color[]? ramp = null, bool moss = true)
    {
        ramp ??= Rocky;
        c.Ball(cx, cy, rx, ry, ramp[3], ramp[2], ramp[1]);
        for (int y = (int)(cy - ry); y <= cy + ry; y++)
            for (int x = (int)(cx - rx); x <= cx + rx; x++)
            {
                if (!c.Has(x, y) || MathF.Pow((x - cx) / rx, 2) + MathF.Pow((y - cy) / ry, 2) > 1) continue;
                float n = Noise.Smooth(x / 2.6f, y / 2.6f, seed);
                if (n > 0.70f) c.Set(x, y, c.Get(x, y).Mix(ramp[0], 0.35f));
                if (moss && n < 0.34f && y < cy) c.Set(x, y, Moss[x % 3 == 0 ? 2 : 1]);
            }
    }

    /// <summary>A board, its light edge up.</summary>
    static void Board(Canvas c, int x, int y, int w, int h, Color[] ramp, int seed = 0)
    {
        c.Rect(x, y, w, h, ramp[2]);
        bool lies = w >= h;
        for (int i = 0; i < (lies ? w : h); i++)
        {
            if (lies) { c.Set(x + i, y, ramp[3]); c.Set(x + i, y + h - 1, ramp[1]); }
            else { c.Set(x, y + i, ramp[3]); c.Set(x + w - 1, y + i, ramp[1]); }
            if (Rnd(i, seed + 21) > 0.72f && h > 2 && w > 2) c.Set(lies ? x + i : x + w / 2, lies ? y + h / 2 : y + i, ramp[1]);
        }
    }

    static void Heap(Canvas c, int cx, int foot, int rx, int ry, Color[] ramp, int seed)
    {
        for (int x = -rx; x <= rx; x++)
        {
            float u = x / (float)rx;
            int high = (int)MathF.Round((1 - u * u) * ry + (Noise.Smooth(x / 2.4f + 40, 1, seed) - 0.5f) * 2.4f);
            for (int k = 0; k < high; k++)
            {
                float lit = k / (float)Math.Max(1, high) * 0.62f - u * 0.30f + (Rnd(x, k + seed) - 0.5f) * 0.42f + 0.12f;
                c.Set(cx + x, foot - k, ramp[Math.Clamp((int)(lit * 4), 0, 3)]);
            }
        }
    }

    static void Flower(Canvas c, int x, int foot, int high, Color petal, Color eye)
    {
        c.VLine(x, foot - high, foot, Hex(0x4A7A30));
        if (high > 4) c.Set(x + (x % 2 == 0 ? 1 : -1), foot - high / 2, Hex(0x74A844));
        c.Set(x - 1, foot - high, petal); c.Set(x + 1, foot - high, petal); c.Set(x, foot - high - 1, petal.Mix(Color.White, 0.3f)); c.Set(x, foot - high + 1, petal.Mul(0.8f));
        c.Set(x, foot - high, eye);
    }

    static void Mushroom(Canvas c, int x, int foot, int r, Color cap)
    {
        c.Rect(x - Math.Max(0, r / 3), foot - r - 1, 1 + 2 * (r / 3), r + 2, Hex(0xE9DDC6));
        for (int dy = 0; dy <= r; dy++)
        {
            int half = (int)MathF.Round(MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((r - dy) / (r + 0.5f), 2))) * (r + 1));
            c.HLine(x - half, x + half, foot - r - 1 - r + dy, dy == 0 ? cap.Mix(Color.White, 0.35f) : dy == r ? cap.Mul(0.72f) : cap);
        }
        c.Set(x - r / 2, foot - r - r / 2 - 1, Hex(0xF6E8FF)); if (r > 2) c.Set(x + r / 2, foot - r - 2, Hex(0xF6E8FF));
    }

    static void Shard(Canvas c, int x, int foot, int w, int h, int lean, Color[] ramp)
    {
        for (int k = 0; k < h; k++)
        {
            float u = k / (float)h;
            float half = w / 2f * (u > 0.72f ? (1 - u) / 0.28f : 1);
            int mid = x + (int)MathF.Round(lean * u);
            for (int d = (int)-half; d <= half; d++) c.Set(mid + d, foot - k, d < 0 ? ramp[u > 0.72f ? 3 : 2] : ramp[d >= half - 1 ? 0 : 1]);
        }
    }

    static void Bone(Canvas c, int x0, int y0, int x1, int y1)
    {
        Color light = Hex(0xF2EAD2), shade = Hex(0xC9BC9A);
        c.Line(x0, y0 + 1, x1, y1 + 1, shade);
        c.Line(x0, y0, x1, y1, light);
        foreach (var (x, y) in new[] { (x0, y0), (x1, y1) }) { c.Set(x, y - 1, light); c.Set(x, y + 1, light); c.Set(x + (x == x0 ? -1 : 1), y, light); }
    }

    static void Skull(Canvas c, int cx, int cy, int r)
    {
        c.Ball(cx, cy, r, r * 0.92f, Hex(0xFBF5E0), Hex(0xE6DBBC), Hex(0xBBAE8C));
        c.Rect(cx - r / 2, cy + r - 2, r + 1, 3, Hex(0xD9CDAA));
        c.Rect(cx - r / 2 - 1, cy, Math.Max(2, r / 2), Math.Max(2, r / 2), Ink);
        c.Rect(cx + Math.Max(1, r / 4), cy, Math.Max(2, r / 2), Math.Max(2, r / 2), Ink);
    }

    static void Gear(Canvas c, float cx, float cy, float r, float turn)
    {
        for (int y = (int)(cy - r - 2); y <= cy + r + 2; y++)
            for (int x = (int)(cx - r - 2); x <= cx + r + 2; x++)
            {
                float dx = x - cx, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx) + turn;
                float rim = r + (MathF.Sin(a * 8) > 0 ? 1.6f : 0);
                if (d > rim || d < r * 0.28f) continue;
                if (d > r * 0.42f && d < r * 0.70f && MathF.Abs(MathF.Sin(a * 2)) > 0.42f) continue;
                float lit = 0.5f - (dx * 0.5f + dy * 0.8f) / r * 0.42f;
                c.Set(x, y, Brass[Math.Clamp((int)(lit * 4), 0, 3)]);
            }
    }

    static void Body(Canvas c, Mark m, bool open, int season)
    {
        int f = Foot, x = Mid;
        switch (m)
        {
            case Mark.Mound:
                Heap(c, x, f, 13, open ? 5 : 9, Earth, 5);
                if (open) { c.Ellipse(x, f - 3, 7, 3, Hex(0x2C1C14)); c.Ellipse(x, f - 2, 6, 2, Hex(0x1C1210)); }
                else { c.Line(x - 5, f - 7, x + 4, f - 10, Wood[2], 2); c.Line(x - 3, f - 11, x + 1, f - 5, Wood[1], 2); }
                break;
            case Mark.Log:
                c.Rect(x - 17, f - 11, 30, 11, Wood[2]);
                for (int i = 0; i < 30; i++)
                {
                    c.Set(x - 17 + i, f - 11, Wood[3]); c.Set(x - 17 + i, f - 1, Wood[0]); c.Set(x - 17 + i, f - 2, Wood[1]);
                    if (Rnd(i, 1) > 0.5f) c.HLine(x - 17 + i, x - 14 + i, f - 4 - (int)(Rnd(i, 2) * 5), Wood[1]);
                    if (Rnd(i / 4, 7) > 0.5f) c.Rect(x - 17 + i, f - 12, 1, 2 + (int)(Rnd(i, 3) * 2), Moss[i % 3 == 0 ? 2 : 1]);
                }
                c.Ball(x + 13, f - 6, 5, 6, Hex(0xE2BC84), Hex(0xC2915A), Hex(0x9C6A3C));
                c.Ellipse(x + 13, f - 6, 3.4f, 4.3f, Hex(0x20140F));
                c.Line(x - 9, f - 11, x - 12, f - 16, Wood[1], 2);
                break;
            case Mark.Satchel:
                c.Rect(x - 9, f - 11, 19, 11, Leather[2]);
                c.Rect(x - 9, f - 2, 19, 2, Leather[0]);
                c.HLine(x - 9, x + 9, f - 11, Leather[3]);
                if (open) { c.Rect(x - 8, f - 13, 17, 3, Hex(0x1E120D)); c.Rect(x - 9, f - 18, 19, 5, Leather[1]); }
                else for (int k = 0; k < 7; k++) c.HLine(x - 9 + k / 3, x + 9 - k / 3, f - 11 + k, Leather[k == 6 ? 0 : k == 0 ? 3 : 1]);
                c.Rect(x - 5, f - 6, 2, 4, Brass[2]); c.Rect(x + 4, f - 6, 2, 4, Brass[2]);
                c.Line(x - 9, f - 9, x - 15, f - 1, Leather[1], 1); c.Line(x - 15, f - 1, x - 8, f - 1, Leather[1], 1);
                break;
            case Mark.Bottle:
                for (int k = 0; k < 12; k++) { int bx = x - 6 + k; c.VLine(bx, f - 6 - (k + 1) / 4, f - (k + 1) / 5, k % 5 == 1 ? Hex(0xD6F4E4) : k > 9 ? Hex(0x3E8A74) : Hex(0x6CBFA0)); }
                c.Rect(x + 6, f - 8, 5, 3, Hex(0x4E9E84)); c.Rect(x + 11, f - 9, 3, 4, Hex(0xC89A62));
                if (!open) { c.Rect(x - 3, f - 6, 7, 3, Cloth[3]); c.Set(x - 1, f - 5, Hex(0xB0402E)); }
                Heap(c, x - 8, f, 7, 2, new[] { Hex(0xB89A62), Hex(0xD8BE86), Hex(0xE9D6A2), Hex(0xF6EAC2) }, 3);
                break;
            case Mark.Nest:
                for (int i = 0; i < 70; i++)
                {
                    float a = Rnd(i, 1) * MathF.Tau;
                    int nx = x + (int)(MathF.Cos(a) * 11), ny = f - 4 + (int)(MathF.Sin(a) * 3.4f);
                    c.Line(nx, ny, nx + (int)(Rnd(i, 2) * 6) - 3, ny + (int)(Rnd(i, 3) * 3) - 1, Rnd(i, 4) > 0.5f ? Wood[2] : Hex(0xC9A862));
                }
                c.Ellipse(x, f - 5, 8, 2.6f, Wood[0]);
                if (!open) foreach (int i in new[] { -4, 0, 4 }) c.Ball(x + i, f - 7 - (i == 0 ? 1 : 0), 2.4f, 3, Hex(0xF4FBFF), Hex(0xBFE0E8), Hex(0x86B0C0));
                break;
            case Mark.Bones:
                Bone(c, x - 14, f - 3, x + 9, f - 1); Bone(c, x - 8, f - 8, x + 13, f - 2); Bone(c, x - 4, f - 1, x + 15, f - 7);
                Bone(c, x - 12, f - 9, x - 3, f - 3); Bone(c, x + 3, f - 12, x + 11, f - 8);
                for (int i = 0; i < 4; i++) { c.Line(x - 10 + i * 3, f - 4, x - 12 + i * 3, f - 12 + i, Hex(0xE6DBBC)); c.Set(x - 11 + i * 3, f - 13 + i, Hex(0xFBF5E0)); }
                Skull(c, x + 1, f - 12, 5);
                break;
            case Mark.Grave:
                for (int k = 0; k < 20; k++)
                {
                    int half = k > 14 ? (int)MathF.Round(MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((k - 14) / 6f, 2))) * 8) : 8;
                    c.HLine(x - half, x + half, f - k, Rocky[2]);
                    c.Set(x - half, f - k, Rocky[3]); c.Set(x + half, f - k, Rocky[1]); c.Set(x + half - 1, f - k, Rocky[1]);
                }
                for (int i = 0; i < 9; i++) if (i != 4) c.Set(x - 4 + i, f - 13, Rocky[0]);
                for (int i = 0; i < 7; i++) if (i % 3 != 2) c.Set(x - 3 + i, f - 10, Rocky[0]);
                for (int i = 0; i < 26; i++) { int mx = x - 8 + (int)(Rnd(i, 1) * 9), my = f - (int)(Rnd(i, 2) * 8); c.Set(mx, my, Moss[i % 3]); }
                Heap(c, x + 1, f + 1, 12, open ? 4 : 3, Earth, 8);
                break;
            case Mark.Cart:
                for (int k = 0; k < 9; k++) c.Line(x - 15, f - 10 - k, x + 14, f - 3 - k, Wood[k == 8 ? 3 : k % 3 == 0 ? 1 : 2]);
                c.Line(x + 14, f - 4, x + 21, f, Wood[1], 2);
                foreach (var (wx, wy, r) in new[] { (x - 8, f - 6, 7), (x + 16, f - 14, 0) })
                {
                    if (r == 0) continue;
                    for (int a = 0; a < 44; a++) { float t = a * MathF.Tau / 44; c.Rect(wx + (int)MathF.Round(MathF.Cos(t) * r), wy + (int)MathF.Round(MathF.Sin(t) * r) - 1, 2, 2, Wood[a > 22 ? 2 : 0]); }
                    for (int a = 0; a < 4; a++) { float t = a * MathF.PI / 4 + 0.2f; c.Line(wx - (int)(MathF.Cos(t) * r), wy - (int)(MathF.Sin(t) * r), wx + (int)(MathF.Cos(t) * r), wy + (int)(MathF.Sin(t) * r), Wood[1]); }
                    c.Rect(wx - 1, wy - 1, 3, 3, Brass[1]);
                }
                if (!open) { c.Ball(x + 3, f - 16, 5, 4, Cloth[3], Cloth[2], Cloth[1]); c.Ball(x - 5, f - 18, 4, 3.4f, Hex(0xD9A860), Hex(0xB88446), Hex(0x8A5E30)); }
                break;
            case Mark.Tent:
                for (int k = 0; k < 24; k++)
                {
                    int half = 1 + k * 15 / 24;
                    for (int d = -half; d <= half; d++) c.Set(x + d, f - 24 + k, (d + 40) / 5 % 2 == 0 ? (d < 0 ? Cloth[3] : Cloth[2]) : d < 0 ? Hex(0xC8604A) : Hex(0xA64634));
                }
                for (int k = 0; k < 17; k++) c.HLine(x - k * 5 / 17, x + k * 4 / 17, f - 17 + k, Hex(0x2B1C1A));
                c.Line(x + 8, f - 14, x + 12, f - 8, Hex(0x2B1C1A), 2); c.Line(x + 10, f - 14, x + 7, f - 9, Hex(0x5A3428));
                c.Line(x, f - 24, x - 2, f - 28, Wood[2], 2); c.Line(x, f - 24, x + 3, f - 27, Wood[1], 1);
                if (open) c.Line(x - 5, f - 1, x - 8, f - 12, Cloth[1], 2);
                break;
            case Mark.Stump:
                c.Rect(x - 9, f - 12, 19, 12, Wood[1]);
                for (int i = 0; i < 19; i++) { c.VLine(x - 9 + i, f - 12, f, i < 5 ? Wood[2] : Rnd(i, 1) > 0.5f ? Wood[1] : Wood[0]); }
                c.Line(x - 9, f - 3, x - 14, f, Wood[2], 2); c.Line(x + 9, f - 3, x + 14, f, Wood[0], 2);
                c.Ellipse(x, f - 12, 9.6f, 3.4f, Hex(0xE4C08A)); c.Ellipse(x, f - 12, 6, 2, Hex(0xCDA068)); c.Ellipse(x, f - 12, 3, 1, Hex(0xE4C08A));
                foreach (int k in new[] { 0, 3, 6 }) c.VLine(x - 4 + k, f - 7, f - 3, Hex(0xF2D8A4));
                c.Line(x - 5, f - 3, x + 4, f - 7, Hex(0xF2D8A4));
                if (open) c.Ellipse(x + 1, f - 12, 4, 1.4f, Hex(0x20140F));
                break;
            case Mark.Stone:
                for (int k = 0; k < 27; k++)
                {
                    float u = k / 27f;
                    int l = (int)(8 - u * 3 + (Noise.Smooth(k / 3f, 2, 5) - 0.5f) * 2), r = (int)(8 - u * 4.6f + (Noise.Smooth(k / 3f, 9, 5) - 0.5f) * 2);
                    if (k > 23) { l -= (k - 23) * 2; r -= k - 23; }
                    for (int d = -l; d <= r; d++) c.Set(x + d, f - k, Rocky[Math.Clamp((int)((0.62f - d / 15f + (Noise.Smooth((x + d) / 2.5f, k / 2.5f, 8) - 0.5f) * 0.6f) * 4), 0, 3)]);
                }
                for (int i = 0; i < 34; i++) { int mx = x - 8 + (int)(Rnd(i, 1) * 8), my = f - (int)(Rnd(i, 2) * 9); if (c.Has(mx, my)) c.Set(mx, my, Moss[i % 3]); }
                foreach (var (dx, dy) in new[] { (0, 0), (-1, 1), (1, 1), (-2, 2), (2, 2), (0, 3), (0, 4), (0, 5), (0, 1), (0, 2) }) c.Set(x - 1 + dx, f - 19 + dy, Hex(0x3C3A46));
                break;
            case Mark.Crate:
                Board(c, x - 11, f - 15, 22, 15, Wood);
                for (int i = 0; i < 4; i++) c.HLine(x - 10, x + 9, f - 12 + i * 4, Wood[0]);
                Board(c, x - 11, f - 15, 3, 15, Wood); Board(c, x + 8, f - 15, 3, 15, Wood);
                if (open) { c.Rect(x - 8, f - 15, 16, 3, Hex(0x1C110D)); for (int k = 0; k < 4; k++) c.Line(x + 9, f - 2 + k - 3, x + 20, f - 13 + k, Wood[k == 0 ? 3 : 2]); }
                else { c.Line(x - 8, f - 13, x + 7, f - 2, Wood[3], 2); }
                for (int i = 0; i < 24; i++) c.Set(x - 12 + i, f - (int)(Rnd(i, 6) * 3), Earth[1 + (int)(Rnd(i, 7) * 2)]);
                break;
            case Mark.Shrine:
                Board(c, x - 9, f - 4, 19, 4, Rocky); Board(c, x - 7, f - 18, 4, 14, Rocky); Board(c, x + 4, f - 18, 4, 14, Rocky);
                c.Rect(x - 3, f - 17, 7, 13, Hex(0x2C2A38));
                for (int k = 0; k < 8; k++) c.HLine(x - 12 + k * 3 / 2, x + 12 - k * 3 / 2, f - 18 - k, Rocky[k == 0 ? 0 : k > 5 ? 3 : 2]);
                c.Rect(x - 1, f - 11, 3, 7, Rocky[2]); c.Rect(x - 1, f - 13, 3, 2, Rocky[3]);
                if (open) { c.Rect(x + 9, f - 3, 3, 3, Cloth[3]); }
                for (int i = 0; i < 12; i++) { int mx = x - 9 + (int)(Rnd(i, 1) * 18), my = f - 20 + (int)(Rnd(i, 2) * 3); if (c.Has(mx, my)) c.Set(mx, my, Moss[i % 3]); }
                break;
            case Mark.Boat:
                for (int k = 0; k < 13; k++)
                {
                    int half = (int)MathF.Round(MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(k / 13.5f, 2))) * 20);
                    c.HLine(x - half, x + half, f - k, k is 4 or 8 ? Wood[0] : k > 10 ? Hex(0xD8E2DC) : k > 4 ? Hex(0x6E98A4) : Hex(0x4E7684));
                    c.HLine(x - half, x - half + 4, f - k, k is 4 or 8 ? Wood[1] : Hex(0x98BEC4));
                }
                c.Line(x - 11, f - 13, x + 11, f - 13, Wood[2], 2);
                c.Rect(x + 5, f - 8, 5, 4, Hex(0x24303A));
                if (open) c.Line(x + 12, f + 1, x + 21, f - 11, Wood[2], 2);
                break;
            case Mark.Basket:
                c.Rect(x - 9, f - 10, 19, 10, Hex(0xB98A4E));
                for (int k = 0; k < 10; k++) for (int i = 0; i < 19; i++) c.Set(x - 9 + i, f - 9 + k, ((i / 2 + k / 2) % 2 == 0) ? Hex(0xD6AA68) : Hex(0x946A38));
                c.HLine(x - 10, x + 10, f - 10, Hex(0xE8C484)); c.HLine(x - 10, x + 10, f - 9, Hex(0x7A5228));
                for (int a = 0; a < 26; a++) { float t = MathF.PI * a / 25; c.Rect(x + (int)MathF.Round(MathF.Cos(t) * 9), f - 10 - (int)MathF.Round(MathF.Sin(t) * 9), 2, 1, Hex(0xA8783E)); }
                if (open) c.Rect(x - 7, f - 12, 15, 2, Hex(0x3A2414));
                else for (int i = 0; i < 17; i++) c.VLine(x - 8 + i, f - 13 + (i is < 2 or > 14 ? 1 : 0), f - 9 + (i % 5 == 0 ? 2 : 0), (i / 3) % 2 == 0 ? Hex(0xD8483C) : Hex(0xF7EEDC));
                break;
            case Mark.Flowers:
            {
                uint[] tones = { 0xF08CB4, 0xF6D050, 0x8CA8F0, 0xF4F0E4, 0xE4604C };
                for (int i = 0; i < 16; i++)
                {
                    float a = i * MathF.Tau / 16;
                    int fx = x + (int)MathF.Round(MathF.Cos(a) * 16), fy = f - 5 + (int)MathF.Round(MathF.Sin(a) * 5);
                    Flower(c, fx, fy, season == 3 ? 3 : 4 + i % 3, Hex(tones[i % 5]), Hex(0xFFE48A));
                }
                if (open) c.Ellipse(x, f - 5, 5, 2, Earth[0]);
                break;
            }
            case Mark.Pot:
                c.Ball(x, f - 8, 11, 8.4f, Hex(0x7C7E8C), Hex(0x50525F), Hex(0x33343F));
                c.Ellipse(x, f - 14, 9, 2.6f, Hex(0x6E707E)); c.Ellipse(x, f - 14, 7.4f, 1.8f, open ? Hex(0x15121A) : Hex(0x59763A));
                c.Line(x - 9, f, x - 7, f - 3, Hex(0x33343F), 2); c.Line(x + 8, f, x + 6, f - 3, Hex(0x33343F), 2);
                for (int a = 3; a < 23; a++) { float t = MathF.PI * a / 25; c.Set(x + (int)MathF.Round(MathF.Cos(t) * 11), f - 13 - (int)MathF.Round(MathF.Sin(t) * 9), Hex(0x50525F)); }
                break;
            case Mark.Post:
                c.Line(x + 2, f, x - 2, f - 29, Wood[2], 3); c.Line(x + 3, f, x, f - 28, Wood[0], 1);
                for (int k = 0; k < 7; k++) { c.Line(x - 15 + Math.Abs(k - 3), f - 24 + k - 2, x + 7, f - 22 + k - 3, Wood[k == 0 ? 3 : k == 6 ? 0 : 2]); }
                for (int k = 0; k < 6; k++) c.Line(x - 5, f - 15 + k, x + 16 - Math.Abs(k - 2), f - 17 + k, Wood[k == 0 ? 3 : k == 5 ? 0 : 2]);
                c.HLine(x - 9, x - 3, f - 23, Wood[0]); c.HLine(x + 1, x + 9, f - 13, Wood[0]);
                break;
            case Mark.Fire:
                for (int i = 0; i < 11; i++) { float a = i * MathF.Tau / 11; Stone(c, x + MathF.Cos(a) * 12, f - 4 + MathF.Sin(a) * 4, 3.2f, 2.6f, i, null, false); }
                c.Ellipse(x, f - 4, 9, 2.6f, Hex(0x3A3438)); c.Ellipse(x + 1, f - 4, 6, 1.6f, Hex(0x8C8890));
                c.Line(x - 7, f - 3, x + 5, f - 8, Hex(0x2A2224), 2); c.Line(x + 7, f - 3, x - 3, f - 8, Hex(0x453434), 2);
                break;
            case Mark.Hollow:
                Stone(c, x, f - 9, 16, 4.6f, 14); Stone(c, x - 11, f - 3, 5, 4, 15); Stone(c, x + 11, f - 3, 5, 4, 16);
                c.Ellipse(x, f - 3, 8, 3.4f, Hex(0x1A1218));
                break;
            case Mark.Pumpkins:
                foreach (var (px, py, r) in new[] { (x - 12, f - 5, 6f), (x + 11, f - 4, 5f), (x, f - 9, 9f) })
                {
                    c.Ball(px, py, r * 1.12f, r * 0.9f, Hex(0xFFB44E), Hex(0xEC8228), Hex(0xB8541A));
                    for (int k = -2; k <= 2; k++) { int rx = px + (int)(k * r * 0.42f); for (int dy = (int)(-r * 0.7f); dy < r * 0.75f; dy++) if (c.Has(rx, py + dy) && k != 0) c.Set(rx, py + dy, c.Get(rx, py + dy).Mul(0.82f)); }
                    c.Rect(px - 1, (int)(py - r * 0.9f) - 2, 2, 3, Hex(0x5E7A30));
                }
                break;
            case Mark.Scarecrow:
                Board(c, x - 1, f - 32, 3, 32, Wood); Board(c, x - 13, f - 23, 27, 3, Wood);
                c.Rect(x - 7, f - 23, 15, 14, Hex(0x7A2E36)); c.Rect(x - 7, f - 23, 4, 14, Hex(0x9C4048)); c.VLine(x, f - 23, f - 10, Hex(0x4A1A22));
                foreach (int k in new[] { 0, 4, 8 }) c.Set(x - 1, f - 20 + k, Brass[2]);
                for (int i = 0; i < 15; i++) c.VLine(x - 7 + i, f - 9, f - 8 + (int)(Rnd(i, 1) * 5), Hex(i % 2 == 0 ? 0xE8C868u : 0xC09A40u));
                for (int i = 0; i < 6; i++) { c.Line(x - 13, f - 22, x - 16, f - 24 + i, Hex(0xE0BC5A)); c.Line(x + 13, f - 22, x + 16, f - 24 + i, Hex(0xC09A40)); }
                c.Ball(x, f - 28, 5, 4.6f, Hex(0xF2DDA8), Hex(0xDDBE80), Hex(0xB08E54));
                c.Set(x - 2, f - 29, Ink); c.Set(x + 2, f - 29, Ink); c.HLine(x - 2, x + 2, f - 26, Ink); c.Set(x - 3, f - 27, Ink); c.Set(x + 3, f - 27, Ink);
                c.Rect(x - 8, f - 33, 17, 2, Hex(0x3C3040)); c.Rect(x - 4, f - 39, 9, 6, Hex(0x4E4054)); c.HLine(x - 4, x + 4, f - 34, Hex(0xB0402E));
                break;
            case Mark.Roots:
                for (int i = 0; i < 9; i++)
                {
                    float a = MathF.PI * (0.04f + 0.92f * i / 8f), px = x, py = f - 9;
                    for (int k = 0; k < 20; k++)
                    {
                        a += (Rnd(i, k) - 0.5f) * 0.5f;
                        px += MathF.Cos(a); py = MathF.Min(f, py + MathF.Sin(a) * 0.5f - (k < 7 ? 0.8f : -0.5f));
                        int t = Math.Max(1, 4 - k / 5);
                        c.Rect((int)px, (int)py, t, t, Wood[k % 5 == 0 ? 3 : i % 2 == 0 ? 2 : 1]);
                    }
                }
                Stone(c, x, f - 11, 8, 8, 31, Wood);
                c.Ellipse(x, f - 9, 3, 4.4f, Hex(0x160E0C));
                break;
            case Mark.Hive:
                for (int k = 0; k < 27; k++)
                {
                    float half = 14 * MathF.Sin(MathF.PI * (0.16f + 0.78f * (k / 27f))) + (k % 5 == 0 ? -1.2f : 0);
                    for (int d = (int)-half; d <= half; d++) c.Set(x + d, f - k, Hex(k % 5 == 0 ? 0x9C6A20u : d < -half * 0.35f ? 0xF6CC62u : d > half * 0.5f ? 0xB8822Cu : 0xDFA63Eu));
                }
                c.Ellipse(x + 1, f - 8, 4.4f, 3.6f, Hex(0x2A1608));
                c.Rect(x - 6, f - 2, 2, 3, Hex(0xFFC83A)); c.Rect(x + 7, f - 13, 2, 5, Hex(0xFFC83A));
                break;
            case Mark.Burrow:
                Heap(c, x, f, 20, 15, Earth, 12);
                c.Ellipse(x, f - 5, 9, 6.4f, Hex(0x120C0E)); c.Ellipse(x, f - 3, 8, 4, Hex(0x1E1414));
                Stone(c, x - 13, f - 3, 3.4f, 2.8f, 3); Stone(c, x + 13, f - 2, 3, 2.4f, 4);
                break;
            case Mark.Lily:
                c.Ellipse(x, f - 3, 21, 5.4f, Hex(0x2E6A44)); c.Ellipse(x, f - 4, 20, 4.8f, Hex(0x5BA04E)); c.Ellipse(x - 4, f - 5, 12, 2.4f, Hex(0x84C862));
                for (int i = 0; i < 9; i++) c.Line(x, f - 4, x + (int)(MathF.Cos(i * MathF.Tau / 9) * 18), f - 4 + (int)(MathF.Sin(i * MathF.Tau / 9) * 4), Hex(0x478A46));
                for (int i = 0; i < 5; i++) { float a = MathF.PI * (0.1f + 0.2f * i); c.Ball(x + 7 + MathF.Cos(a) * 5, f - 9 - MathF.Sin(a) * 4, 2.6f, 4, Hex(0xFFE6F2), Hex(0xF6B0D0), Hex(0xD07AA8)); }
                c.Ball(x + 7, f - 9, 2, 2.4f, Hex(0xFFF2A0), Hex(0xF2CC4A), Hex(0xC89A2C));
                break;
            case Mark.Feathers:
                for (int i = 0; i < 12; i++)
                {
                    float a = i * MathF.Tau / 12;
                    int fx = x + (int)MathF.Round(MathF.Cos(a) * 17), fy = f - 4 + (int)MathF.Round(MathF.Sin(a) * 4.5f), lean = (int)(MathF.Cos(a) * 4);
                    for (int k = 0; k < 11; k++) { int w = k is > 2 and < 9 ? 1 : 0; c.HLine(fx + lean * k / 10 - w, fx + lean * k / 10 + w, fy - k, k > 8 ? Hex(0xE4F0FF) : Hex(i % 2 == 0 ? 0x4A78D0u : 0x6E9CE8u)); c.Set(fx + lean * k / 10, fy - k, Hex(0xCFE2FF)); }
                }
                break;
            case Mark.Embers:
                foreach (var (sx, sy, r, s) in new[] { (x - 11, f - 4, 6f, 1), (x + 11, f - 4, 6.4f, 2), (x, f - 8, 9f, 3) }) Stone(c, sx, sy, r, r * 0.85f, s, new[] { Hex(0x1E1618), Hex(0x35282A), Hex(0x4C3A3A), Hex(0x6A5250) }, false);
                break;
            case Mark.Ice:
            {
                var ice = new[] { Hex(0x5A94C4), Hex(0x8CC4E8), Hex(0xBCE4F8), Hex(0xF4FCFF) };
                Shard(c, x - 11, f, 8, 14, -4, ice); Shard(c, x + 11, f, 8, 17, 4, ice); Shard(c, x + 5, f, 7, 12, 2, ice); Shard(c, x - 2, f, 10, 27, -1, ice);
                break;
            }
            case Mark.Mushrooms:
                for (int i = 0; i < 9; i++) { float a = MathF.PI + i * MathF.PI / 8; Mushroom(c, x + (int)(MathF.Cos(a) * 17), f - 4 + (int)(MathF.Sin(a) * 6), 2 + i % 2, Hex(i % 2 == 0 ? 0x9A58C8u : 0xB878DCu)); }
                Mushroom(c, x - 9, f, 3, Hex(0xB878DC)); Mushroom(c, x + 10, f, 4, Hex(0x8A48B8)); Mushroom(c, x, f - 1, 6, Hex(0x9A58C8));
                break;
            case Mark.Gears:
                Heap(c, x, f, 17, 5, Brass, 20);
                Gear(c, x + 10, f - 8, 7, 0.3f); Gear(c, x - 9, f - 8, 8, 0.1f); Gear(c, x + 1, f - 15, 9, 0.5f);
                break;
            case Mark.Lantern:
                c.Line(x + 8, f, x + 8, f - 30, Wood[1], 2); c.Line(x + 8, f - 30, x - 3, f - 30, Wood[2], 2); c.Line(x + 7, f - 24, x + 2, f - 30, Wood[1]);
                c.VLine(x - 3, f - 28, f - 26, Hex(0x50525F));
                c.Rect(x - 7, f - 26, 9, 2, Hex(0x50525F)); c.Rect(x - 6, f - 24, 7, 9, open ? Hex(0x8C94A4) : Hex(0xE6F0FF)); c.Rect(x - 7, f - 15, 9, 2, Hex(0x3C3E4A));
                c.VLine(x - 6, f - 24, f - 16, Hex(0x50525F)); c.VLine(x, f - 24, f - 16, Hex(0x50525F));
                break;
            case Mark.Crystals:
            {
                var q = new[] { Hex(0x6A3AA8), Hex(0x9A5CE0), Hex(0xC48CF8), Hex(0xF2DCFF) };
                Shard(c, x - 14, f, 6, 11, -5, q); Shard(c, x + 14, f, 6, 12, 5, q); Shard(c, x - 7, f, 8, 20, -4, q); Shard(c, x + 8, f, 8, 22, 4, q); Shard(c, x, f, 9, 29, 0, q);
                break;
            }
            case Mark.Antlers:
                foreach (int side in new[] { -1, 1 })
                {
                    var tone = Hex(side < 0 ? 0x4A4460u : 0x362F4C);
                    c.Line(x + side * 2, f - 3, x + side * 12, f - 20, tone, 3); c.Line(x + side * 12, f - 20, x + side * 9, f - 33, tone, 2);
                    c.Line(x + side * 8, f - 13, x + side * 17, f - 18, tone, 2); c.Line(x + side * 12, f - 21, x + side * 20, f - 28, tone, 2); c.Line(x + side * 11, f - 26, x + side * 4, f - 32, tone, 1);
                }
                Stone(c, x, f - 3, 7, 4, 3, new[] { Hex(0x231E30), Hex(0x362F4C), Hex(0x4A4460), Hex(0x6E6890) }, false);
                break;
            case Mark.Amber:
                c.Ball(x, f - 10, 14, 11, Hex(0xFFE08A), Hex(0xF0A93A), Hex(0xB06A1C));
                for (int i = 0; i < 20; i++) { int ax = x - 12 + (int)(Rnd(i, 1) * 24), ay = f - 19 + (int)(Rnd(i, 2) * 17); if (c.Has(ax, ay)) c.Set(ax, ay, Hex(0xFFF2B8)); }
                c.Ball(x + 1, f - 9, 5, 3, Hex(0x8A4E18), Hex(0x6E3A12), Hex(0x52280C)); c.Line(x + 5, f - 10, x + 8, f - 15, Hex(0x6E3A12)); c.Line(x + 8, f - 15, x + 5, f - 17, Hex(0x6E3A12));
                foreach (int k in new[] { -2, 0, 2 }) c.Line(x + k, f - 7, x + k - 2, f - 4, Hex(0x6E3A12));
                break;
            case Mark.Cocoon:
                c.Ball(x, f - 11, 9, 12, Color.White, Hex(0xE4E6EE), Hex(0xAEB4C6));
                for (int k = 0; k < 9; k++) c.Line(x - 8, f - 3 - k * 2, x + 8, f - 6 - k * 2 + (k % 2) * 4, Hex(k % 2 == 0 ? 0xC4CADAu : 0xF8FAFFu));
                foreach (var (tx, ty) in new[] { (x - 20, f), (x + 20, f), (x - 17, f - 20), (x + 18, f - 22) }) c.Line(x, f - 12, tx, ty, Hex(0xD8DCE8));
                c.Ball(x, f - 11, 6, 9, Color.White, Hex(0xE4E6EE), Hex(0xBCC2D2));
                break;
            case Mark.Slime:
                c.Ellipse(x, f - 3, 19, 5, Hex(0x3E8A38)); c.Ellipse(x, f - 4, 18, 4.4f, Hex(0x62C250)); c.Ellipse(x - 5, f - 5, 9, 2, Hex(0x9CEC7C));
                c.Ball(x + 7, f - 7, 5, 4, Hex(0xB4F896), Hex(0x6CCC58), Hex(0x3E8A38)); c.Ball(x - 9, f - 6, 3, 2.6f, Hex(0xB4F896), Hex(0x6CCC58), Hex(0x3E8A38));
                c.Set(x + 6, f - 10, Color.White);
                break;
            case Mark.Den:
                Stone(c, x, f - 13, 20, 12, 40); Stone(c, x - 15, f - 5, 7, 6, 41); Stone(c, x + 15, f - 5, 7, 6, 42);
                c.Ellipse(x, f - 5, 9, 6.6f, Hex(0x100C12)); c.Rect(x - 9, f - 4, 18, 4, Hex(0x100C12));
                Bone(c, x + 6, f, x + 14, f - 2);
                break;
            default:
                // A circle of burnt runes.
                c.Ellipse(x, f - 6, 21, 7.4f, Hex(0x2C2430)); c.Ellipse(x, f - 6, 17, 5.4f, Hex(0x43384A));
                for (int i = 0; i < 5; i++) { float a = i * MathF.Tau * 2 / 5 - 1.57f, b = a + MathF.Tau * 2 / 5; c.Line(x + (int)(MathF.Cos(a) * 17), f - 6 + (int)(MathF.Sin(a) * 5.4f), x + (int)(MathF.Cos(b) * 17), f - 6 + (int)(MathF.Sin(b) * 5.4f), Hex(0x2C2430)); }
                break;
        }
    }

    /// <summary>What has no dark edge of its own: what glows, and what lies in front.</summary>
    static void After(Canvas c, Mark m, bool open, int season)
    {
        int f = Foot, x = Mid;
        switch (m)
        {
            case Mark.Pumpkins when !open:
            {
                // Lit from inside, and grinning.
                Color fire = Hex(0xFFE46A);
                c.Rect(x - 5, f - 12, 3, 2, fire); c.Rect(x + 3, f - 12, 3, 2, fire); c.Set(x - 4, f - 13, fire); c.Set(x + 4, f - 13, fire);
                c.HLine(x - 5, x + 5, f - 7, fire); c.HLine(x - 4, x + 4, f - 6, fire); c.Set(x - 2, f - 7, Hex(0xB8541A)); c.Set(x + 2, f - 6, Hex(0xB8541A));
                break;
            }
            case Mark.Embers:
                for (int y = f - 17; y < f; y++)
                    for (int k = x - 18; k < x + 18; k++)
                        if (c.Has(k, y) && c.Get(k, y) != Ink && MathF.Abs(Noise.Smooth(k / 3.4f, y / 3.4f, 9) - 0.5f) < (open ? 0.018f : 0.05f)) c.Set(k, y, open ? Hex(0x9A4A2A) : Hex(y % 2 == 0 ? 0xFFB040u : 0xFF7A2Au));
                break;
            case Mark.Circle:
                for (int i = 0; i < 10; i++)
                {
                    float a = i * MathF.Tau / 10;
                    int rx = x + (int)(MathF.Cos(a) * 19), ry = f - 6 + (int)(MathF.Sin(a) * 6.2f);
                    var glow = open ? Hex(0x6A5A78) : Hex(0xF07AE8);
                    c.Set(rx, ry, glow); c.Set(rx + 1, ry - 1, glow); c.Set(rx - 1, ry, glow); if (i % 2 == 0) c.Set(rx, ry - 1, glow); else c.Set(rx + 1, ry, glow);
                }
                break;
            case Mark.Antlers when !open:
                foreach (int side in new[] { -1, 1 }) { c.Set(x + side * 9, f - 34, Hex(0x9AFFDC)); c.Set(x + side * 20, f - 29, Hex(0x9AFFDC)); c.Set(x + side * 17, f - 19, Hex(0x9AFFDC)); }
                c.Set(x - 3, f - 4, Hex(0x9AFFDC)); c.Set(x + 3, f - 4, Hex(0x9AFFDC));
                break;
            case Mark.Den when !open:
                c.Rect(x - 5, f - 7, 2, 1, Hex(0xFFD24A)); c.Rect(x + 3, f - 7, 2, 1, Hex(0xFFD24A));
                break;
            case Mark.Shrine:
                Flower(c, x - 6, f, 3, Hex(0xF6F0FF), Hex(0xFFE48A));
                if (!open) c.Rect(x, f - 6, 1, 2, Hex(0xFFD86A));
                break;
            case Mark.Hive when !open:
                foreach (var (bx, by) in new[] { (x - 17, f - 20), (x + 16, f - 25), (x + 18, f - 10) }) { c.Set(bx, by, Hex(0xF2C230)); c.Set(bx + 1, by, Hex(0x2A2020)); c.Set(bx, by - 1, Hex(0xE8F4FF)); }
                break;
            case Mark.Grave:
                Flower(c, x + 10, f, 5, Hex(0xE4604C), Hex(0xFFE48A));
                break;
            case Mark.Lantern when !open:
                c.Rect(x - 4, f - 22, 3, 5, Color.White); c.Set(x - 3, f - 23, Hex(0xBFD6FF));
                break;
        }
        if (season != 3 || open) return;
        // Snow lies on top of whatever stands still.
        for (int k = 0; k < W; k++)
        {
            int top = 0;
            while (top < H && !c.Has(k, top)) top++;
            if (top > Foot - 5 || m is Mark.Embers or Mark.Fire or Mark.Circle) continue;
            c.Set(k, top, Hex(0xF4FAFF)); if (Rnd(k / 2, 88) > 0.4f) c.Set(k, top + 1, Hex(0xD6E6F2));
        }
    }

    /// <summary>What light comes off a place in the dark, if any does.</summary>
    public static (Color Light, float Size, float High)? Light(Mark m) => m switch
    {
        Mark.Pumpkins => (new Color(255, 180, 70), 40, 10), Mark.Embers => (new Color(255, 120, 50), 42, 8), Mark.Circle => (new Color(235, 120, 235), 38, 6),
        Mark.Lantern => (new Color(205, 220, 255), 52, 20), Mark.Crystals => (new Color(200, 140, 255), 38, 14), Mark.Ice => (new Color(160, 220, 255), 34, 12),
        Mark.Antlers => (new Color(120, 255, 200), 30, 20), Mark.Mushrooms => (new Color(200, 140, 255), 30, 8), Mark.Shrine => (new Color(255, 214, 120), 22, 6), _ => null,
    };

    /// <summary>Highmeadow --markart OUT.png: all of them on one sheet, to look at while working on them.</summary>
    public static int Proof(string[] args)
    {
        var c = Sheet();
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "marks.png", c.W, c.H, c.Px);
        return 0;
    }

    public static Canvas Sheet()
    {
        var all = Enum.GetValues<Mark>();
        const int across = 13;
        int rows = (all.Length + across - 1) / across;
        var c = new Canvas(across * W, rows * 3 * H);
        c.Rect(0, 0, c.W, c.H, Hex(0x74B04C));
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < all.Length; i++) c.Blit(Paint(all[i], k == 1, k == 2 ? 3 : 0), i % across * W, (k * rows + i / across) * H);
        return c;
    }
}
