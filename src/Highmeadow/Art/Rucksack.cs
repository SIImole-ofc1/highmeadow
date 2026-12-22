using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The traveller's rucksack that the backpack's pages are in: waxed canvas and saddle leather, brass buckles, a striped
/// blanket rolled up on top, a map and a rope in its side pockets, and patches from the road sewn inside its flap. It's
/// painted in the pieces it opens by, in the view's own pixels, on any thread.
/// </summary>
public static class Rucksack
{
    /// <summary>The inside of the pack, where the pages go, and how far the rest of it reaches round that.</summary>
    public const int W = 280, H = 262, Side = 46, Over = 86, Under = 10;
    /// <summary>The flap as it lies closed, all the way down the front to its buckles, and folded back over the top.</summary>
    public const int FlapW = 292, FlapH = 266, BackH = 74;
    /// <summary>The flap with the ends of its straps, how far from its hinge it folds over when it's thrown back, and how deep the pack is.</summary>
    public const int FlapTall = FlapH + 14, Fold = 80, Deep = 90;
    /// <summary>The strip of leather along the top of the open pack, and the cloth below it that everything is on.</summary>
    public const int Band = 30, Cloth = 50;

    static readonly Color[] Canvas_ = Steps(0x16180F, 0x2C2F1C, 0x474B2B, 0x666A3E, 0x8A8C58, 0xB4B07C);
    internal static readonly Color[] Leather = Steps(0x1C0E08, 0x3C1F10, 0x643719, 0x8E5426, 0xB87A3E, 0xE0AE6C);
    static readonly Color[] Dark = Steps(0x120806, 0x25130B, 0x3C2012, 0x57311A, 0x7A4A2A, 0xA06C40);
    internal static readonly Color[] Brass = Steps(0x3A2208, 0x7E5414, 0xC08C2A, 0xEAC25A, 0xFFF2B4);
    internal static readonly Color[] Linen = Steps(0x8A7048, 0xC4A874, 0xDEC898, 0xEADAB4, 0xF4E8CA);
    static readonly Color[] Inner = Steps(0x1C0C10, 0x3E1820, 0x5E2630, 0x80363E, 0xA85450);
    internal static readonly Color[] Rope = Steps(0x4A3014, 0x8A6430, 0xC09A58, 0xE8CC8C);
    internal static readonly Color[] Paper = Steps(0x7A5A34, 0xC4A06A, 0xE6CE9A, 0xFAEECB);
    static readonly Color[] Red = Steps(0x3A0E12, 0x6E1C1E, 0xA6342C, 0xCE5A42, 0xEE9272);
    static readonly Color[] Cream = Steps(0x6E5A42, 0xAE9670, 0xDCC8A0, 0xF4E6C6, 0xFFF9E6);
    internal static readonly Color Thread = Hex(0xE2C48A), Line = Hex(0x140A06);

    internal static Color[] Steps(params uint[] stops)
    {
        var r = new Ramp(stops);
        return Enumerable.Range(0, 25).Select(i => { var c = r[i / 24f]; return new Color(c.X, c.Y, c.Z); }).ToArray();
    }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    internal static float Dot(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 - 0.5f;
    internal static Color Of(Color[] ramp, float t) => ramp[(int)(Math.Clamp(t, 0, 1) * 24)];

    /// <summary>
    /// Paints a thing given as a height for each of its pixels (NaN where it isn't), lit from the upper left, with a
    /// dark line round it.
    /// </summary>
    internal static void Relief(Canvas c, int x0, int y0, int x1, int y1, Func<float, float, float> high, Color[] ramp, float tone, float bump, Func<int, int, float>? grain = null, bool line = true)
    {
        for (int y = Math.Max(0, y0); y < Math.Min(c.H, y1); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(c.W, x1); x++)
            {
                float h = high(x, y);
                if (float.IsNaN(h)) continue;
                float l = high(x - 1, y), r = high(x + 1, y), u = high(x, y - 1), d = high(x, y + 1);
                if (line && (float.IsNaN(l) || float.IsNaN(r) || float.IsNaN(u) || float.IsNaN(d)))
                {
                    c.Set(x, y, Line);
                    continue;
                }
                float dx = (float.IsNaN(r) ? h - 1 : r) - (float.IsNaN(l) ? h - 1 : l), dy = (float.IsNaN(d) ? h - 1 : d) - (float.IsNaN(u) ? h - 1 : u);
                float t = tone + (dx * 0.42f + dy * 0.62f) * bump + (grain?.Invoke(x, y) ?? 0);
                c.Set(x, y, Of(ramp, t + Dot(x, y) * 0.07f));
            }
    }

    /// <summary>How far inside a rounded box a spot is; NaN outside it.</summary>
    internal static float In(float x, float y, float x0, float y0, float x1, float y1, float round)
    {
        float cx = Math.Clamp(x, x0 + round, x1 - round), cy = Math.Clamp(y, y0 + round, y1 - round);
        float far = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
        if (far > round) return float.NaN;
        return Math.Min(Math.Min(x - x0, x1 - x), Math.Min(y - y0, y1 - y)) is var e && (cx != x && cy != y) ? round - far : e;
    }

    /// <summary>A cushion: high in the middle, falling away over its last few pixels.</summary>
    internal static float Pillow(float inside, float soft, float high) =>
        float.IsNaN(inside) ? float.NaN : high * MathF.Sqrt(Math.Clamp(1 - MathF.Pow(1 - Math.Min(1, (inside + 0.5f) / soft), 2), 0, 1));

    static float Weave(int x, int y) => ((x & 1) == (y & 1) ? 0.018f : -0.018f) + ((x + y) % 4 == 0 ? 0.012f : 0);
    internal static float Hide(int x, int y, int seed) => (N.F(x / 3.1f, y / 3.1f, seed, 3) - 0.5f) * 0.20f + (N.V(x / 24f, y / 24f, seed + 1) - 0.5f) * 0.14f;

    internal static void Stitch(Canvas c, int x0, int y0, int x1, int y1, bool along = true, float a = 0.85f)
    {
        int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        for (int i = 0; i <= n; i++)
        {
            if (i % 5 > 2) continue;
            int x = x0 + (x1 - x0) * i / Math.Max(1, n), y = y0 + (y1 - y0) * i / Math.Max(1, n);
            if (c.Has(x, y)) c.Set(x, y, c.Get(x, y).Mix(Thread, i % 5 == 1 ? a : a * 0.78f));
            if (c.Has(x, y + 1)) c.Set(x, y + 1, c.Get(x, y + 1).Mul(0.8f));
        }
    }

    internal static void Rivet(Canvas c, int x, int y)
    {
        c.Rect(x - 1, y - 1, 4, 4, Line);
        c.Set(x, y, Of(Brass, 0.95f));
        c.Set(x + 1, y, Of(Brass, 0.7f));
        c.Set(x, y + 1, Of(Brass, 0.6f));
        c.Set(x + 1, y + 1, Of(Brass, 0.35f));
    }

    /// <summary>A leather strap hanging down, with holes in it.</summary>
    internal static void Strap(Canvas c, int x, int y0, int y1, int w, bool tip, int seed, float tone = 0.52f)
    {
        Relief(c, x, y0, x + w, y1, (px, py) =>
        {
            float ex = Math.Min(px - x, x + w - 1 - px);
            if (ex < 0 || py < y0 || py >= y1) return float.NaN;
            if (tip && y1 - 1 - py < w / 2f && ex < w / 2f - (y1 - 1 - py) - 0.5f) return float.NaN;
            return Math.Min(2, ex) * 0.6f;
        }, Leather, tone, 0.26f, (px, py) => Hide(px, py, seed));
        for (int y = y0 + 3; y < y1 - 3; y++)
            if (y % 4 != 3)
            {
                c.Set(x + 2, y, c.Get(x + 2, y).Mix(Thread, 0.5f));
                c.Set(x + w - 3, y, c.Get(x + w - 3, y).Mix(Thread, 0.42f));
            }
    }

    /// <summary>A brass buckle, this wide and high.</summary>
    internal static void Buckle(Canvas c, int x, int y, int w, int h, bool pin = true)
    {
        Relief(c, x, y, x + w, y + h, (px, py) =>
        {
            float e = In(px, py, x, y, x + w - 1, y + h - 1, 2.5f);
            if (float.IsNaN(e) || e > 3.4f) return float.NaN;
            return 1.4f - MathF.Abs(e - 1.7f) * 0.7f;
        }, Brass, 0.62f, 0.34f);
        if (pin) for (int py = y + 2; py < y + h - 1; py++) c.Set(x + w / 2, py, Of(Brass, py % 3 == 0 ? 0.9f : 0.7f));
    }

    // ───────────────────────── The pieces ─────────────────────────

    /// <summary>A piece of the pack, and where its corner is from the corner of the opening.</summary>
    public readonly record struct Piece(Canvas Picture, Point At);

    /// <summary>Paints on a canvas <see cref="Side"/> and <see cref="Over"/> bigger than the opening all round, and cuts out what's been painted.</summary>
    static Piece Cut(Action<Canvas, int, int> paint)
    {
        var c = new Canvas(W + 2 * Side, Over + H + Under);
        paint(c, Side, Over);
        int x0 = c.W, y0 = c.H, x1 = 0, y1 = 0;
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Has(x, y)) (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x + 1), Math.Max(y1, y + 1));
        var cut = new Canvas(x1 - x0, y1 - y0);
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (c.Has(x, y)) cut.Set(x - x0, y - y0, c.Get(x, y));
        return new Piece(cut, new Point(x0 - Side, y0 - Over));
    }

    /// <summary>The pack lying open: its handle, its sides, the band along its top, and the linen everything is on.</summary>
    public static Piece Body() => Cut(Body);
    /// <summary>The two maps that stand in its left pocket, and the pocket.</summary>
    public static Piece Maps() => Cut((c, bx, by) =>
    {
        Scroll(c, bx - 24, by + 58, 13, 84, -0.05f, 0.60f, 71);
        Scroll(c, bx - 35, by + 74, 11, 70, 0.07f, 0.52f, 72);
    });
    public static Piece LeftPocket() => Cut((c, bx, by) => Pocket(c, bx, by, -1));
    /// <summary>The flask in its right pocket, the pocket, and the rope that hangs from it.</summary>
    public static Piece Flask() => Cut(Flask);
    public static Piece RightPocket() => Cut((c, bx, by) => Pocket(c, bx, by, 1));
    public static Piece Coil() => Cut(Coil);

    static void Body(Canvas c, int bx, int by)
    {
        ShoulderStraps(c, bx, by);
        // The body: canvas gathered at its sides, a leather foot.
        Relief(c, bx - 9, by - 6, bx + W + 9, by + H + 8, (x, y) =>
        {
            float belly = 5.5f * MathF.Sin(Math.Clamp((y - by + 6) / (H + 14f), 0, 1) * MathF.PI * 0.8f + 0.3f);
            float e = In(x, y, bx - 2 - belly, by - 5, bx + W + 1 + belly, by + H + 7, 15);
            if (float.IsNaN(e)) return float.NaN;
            return Pillow(e, 13, 7) + (N.F(x / 9f, y / 30f, 4, 3) - 0.5f) * 5;
        }, Canvas_, 0.47f, 0.16f, Weave_);
        // The foot of it, in leather.
        Relief(c, bx - 9, by + H - 12, bx + W + 9, by + H + 8, (x, y) =>
        {
            float belly = 5.5f * MathF.Sin(Math.Clamp((y - by + 6) / (H + 14f), 0, 1) * MathF.PI * 0.8f + 0.3f);
            float e = In(x, y, bx - 2 - belly, by - 5, bx + W + 1 + belly, by + H + 7, 15);
            float brim = by + H - 12;
            if (float.IsNaN(e) || y < brim) return float.NaN;
            return Pillow(Math.Min(e, y - brim), 6, 3);
        }, Leather, 0.44f, 0.2f, (x, y) => Hide(x, y, 21));
        Stitch(c, bx + 4, by + H - 9, bx + W - 5, by + H - 9);
        foreach (int s in new[] { bx + 1, bx + W - 4 }) Rivet(c, s, by + H - 6);

        // The mouth: a band of leather across the top, with the linen's edge sewn into it.
        Relief(c, bx + 3, by + 1, bx + W - 3, by + Band, (x, y) => Pillow(In(x, y, bx + 3, by + 1, bx + W - 4, by + Band - 1, 6), 5, 3), Leather, 0.40f, 0.2f, (x, y) => Hide(x, y, 31));
        Stitch(c, bx + 9, by + 5, bx + W - 10, by + 5);
        Stitch(c, bx + 9, by + Band - 6, bx + W - 10, by + Band - 6);
        foreach (int s in new[] { bx + 8, bx + W - 10 }) Rivet(c, s, by + Band / 2 - 1);

        // A dark well behind the tabs, then the linen: woven, shaded towards its edges, under the shadow of the band.
        Lining(c, bx, by, Band, Cloth);
    }

    /// <summary>One side of the pack, seen as it turns: canvas with a seam down it, and the leather foot. Its left edge is the front.</summary>
    public static Canvas Flank()
    {
        const int w = Deep, h = H + 14;
        var c = new Canvas(w, h);
        Relief(c, 0, 0, w, h, (x, y) => Pillow(Math.Min(Math.Min(x + 4, w + 3 - x), Math.Min(y + 1, h - y)), 18, 9) + (N.F(x / 14f, y / 34f, 501, 3) - 0.5f) * 8, Canvas_, 0.40f, 0.15f, Weave_, line: false);
        Relief(c, 0, h - 22, w, h, (x, y) => y < h - 21 ? float.NaN : Pillow(Math.Min(y - h + 22, h - y), 6, 3), Leather, 0.38f, 0.2f, (x, y) => Hide(x, y, 511));
        for (int y = 4; y < h - 24; y++) c.Set(w / 2, y, c.Get(w / 2, y).Mul(y % 5 < 3 ? 1.35f : 0.7f));
        return c;
    }

    /// <summary>The dark inside of the pack from the first line down, and the linen from the second.</summary>
    static void Lining(Canvas c, int bx, int by, int from, int cloth)
    {
        for (int y = by + from; y < by + H - 12; y++)
            for (int x = bx + 11; x < bx + W - 11; x++)
            {
                bool linen = x >= bx + 14 && x < bx + W - 14 && y >= by + cloth;
                if (!linen)
                {
                    int e = Math.Min(Math.Min(x - bx - 11, bx + W - 12 - x), by + H - 13 - y);
                    c.Set(x, y, e < 1 ? Line : Of(Dark, 0.30f + Hide(x, y, 41) * 0.8f - (y < by + from + 5 ? 0.12f : 0)));
                    continue;
                }
                float in_ = Math.Min(Math.Min(x - bx - 14, bx + W - 15 - x), Math.Min(y - by - cloth, by + H - 13 - y));
                float t = 0.74f + (N.F(x / 60f, y / 60f, 51, 3) - 0.5f) * 0.14f + ((x + (y >> 1)) % 3 == 0 ? 0.012f : 0) + ((y & 1) == 0 ? 0.010f : -0.010f);
                t -= 0.30f * MathF.Exp(-(y - by - cloth) / 3.2f) + 0.16f * MathF.Exp(-in_ / 2.4f) + 0.10f * MathF.Exp(-in_ / 11f);
                c.Set(x, y, Of(Linen, t + Dot(x, y) * 0.05f));
            }
    }

    static float Weave_(int x, int y) => Weave(x, y) + (N.V(x / 30f, y / 22f, 9) - 0.5f) * 0.12f + (N.V(x / 2.2f, y / 2.2f, 10) - 0.5f) * 0.06f;

    /// <summary>The shoulder straps, seen over the top from behind it.</summary>
    static void ShoulderStraps(Canvas c, int bx, int by)
    {
        // The handle.
        int mid = bx + W / 2;
        Relief(c, mid - 26, by - 18, mid + 26, by + 2, (x, y) =>
        {
            float dx = (x - mid) / 22f, dy = (y - by) / 15f, d = MathF.Sqrt(dx * dx + dy * dy);
            return y > by || d is < 0.66f or > 1 ? float.NaN : 2 - MathF.Abs(d - 0.83f) * 12;
        }, Leather, 0.42f, 0.2f, (x, y) => Hide(x, y, 61));
    }

    /// <summary>A round tin flask in a red felt cover, with a cork.</summary>
    static void Flask(Canvas c, int bx, int by)
    {
        int fx = bx + W + 19, fy = by + 92;
        Relief(c, fx - 5, fy - 30, fx + 6, fy - 14, (x, y) => MathF.Abs(x - fx) > 4 ? float.NaN : 3 - MathF.Abs(x - fx) * 0.7f, Rope, 0.45f, 0.24f);
        Relief(c, fx - 7, fy - 20, fx + 8, fy - 10, (x, y) => MathF.Abs(x - fx) > 6 ? float.NaN : 3 - MathF.Abs(x - fx) * 0.5f, Brass, 0.5f, 0.24f);
        Relief(c, fx - 18, fy - 14, fx + 19, fy + 26, (x, y) =>
        {
            float dx = (x - fx) / 17f, dy = (y - fy - 5) / 18f, d = dx * dx + dy * dy;
            return d > 1 ? float.NaN : 9 * MathF.Sqrt(1 - d);
        }, Red, 0.46f, 0.15f, (x, y) => (N.V(x / 1.6f, y / 1.6f, 81) - 0.5f) * 0.14f);
    }

    /// <summary>The pocket on one of its sides (-1 the left, 1 the right): canvas, a leather hem and foot, and a strap with a little buckle over it.</summary>
    static void Pocket(Canvas c, int bx, int by, int s)
    {
        int top = by + 104, foot = by + 226;
        Relief(c, s < 0 ? bx - 40 : bx + W - 4, top, s < 0 ? bx + 4 : bx + W + 40, foot, (x, y) =>
        {
            float x0 = s < 0 ? bx - 38 : bx + W - 8, x1 = s < 0 ? bx + 8 : bx + W + 37;
            float e = In(x, y, x0, top + 1, x1, foot - 1, 9);
            return float.IsNaN(e) ? float.NaN : Pillow(e, 11, 7) + (N.F(x / 8f, y / 24f, 90 + s, 3) - 0.5f) * 5;
        }, Canvas_, 0.42f, 0.17f, Weave_);
        int l = s < 0 ? bx - 38 : bx + W + 2, r = s < 0 ? bx - 3 : bx + W + 37;
        Relief(c, l - 1, top, r + 1, top + 13, (x, y) => Pillow(In(x, y, l - 1, top, r, top + 12, 4), 4, 2.4f), Leather, 0.46f, 0.2f, (x, y) => Hide(x, y, 101));
        Stitch(c, l + 3, top + 9, r - 4, top + 9);
        int sx = (l + r) / 2 - 4;
        Strap(c, sx, top - 4, top + 34, 9, true, 111 + s, 0.42f);
        Buckle(c, sx - 2, top + 15, 13, 10);
        Relief(c, l - 1, foot - 14, r + 1, foot, (x, y) => Pillow(In(x, y, l - 1, foot - 14 - 8, r, foot - 1, 8), 5, 2.4f) is var h && y < foot - 13 ? float.NaN : h, Leather, 0.40f, 0.2f, (x, y) => Hide(x, y, 121));
    }

    /// <summary>The rope: three turns of it, tied at the top.</summary>
    static void Coil(Canvas c, int bx, int by)
    {
        int rx = bx + W + 22, ry = by + 170;
        for (int k = 0; k < 3; k++)
        {
            float a = 11 + k * 2.6f, b = 21 + k * 3.2f;
            Relief(c, rx - 20, ry - 32, rx + 21, ry + 33, (x, y) =>
            {
                float d = MathF.Sqrt((x - rx) * (x - rx) / (a * a) + (y - ry) * (y - ry) / (b * b));
                float off = (d - 1) * a;
                return MathF.Abs(off) > 2.1f ? float.NaN : 2 - MathF.Abs(off) + (MathF.Sin(MathF.Atan2(y - ry, x - rx) * (17 + k * 2) + off * 1.5f) > 0.2f ? 0.7f : 0);
            }, Rope, 0.52f, 0.26f);
        }
        Relief(c, rx - 6, ry - 28, rx + 6, ry - 12, (x, y) => In(x, y, rx - 5, ry - 27, rx + 5, ry - 13, 3) is var e && float.IsNaN(e) ? float.NaN : Pillow(e, 4, 2) + (((int)y) % 3 == 0 ? 0.6f : 0), Rope, 0.5f, 0.24f);
    }

    /// <summary>A rolled-up paper standing in a pocket.</summary>
    static void Scroll(Canvas c, int x, int y, int w, int h, float lean, float tone, int seed)
    {
        Relief(c, x - 10, y - 4, x + w + 12, y + h, (px, py) =>
        {
            float at = px - x - (py - y) * lean, e = Math.Min(at, w - at);
            if (e < 0 || py < y - 3 * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((at - w / 2f) / (w / 2f), 2))) || py >= y + h) return float.NaN;
            return 4 * MathF.Sqrt(Math.Clamp(1 - MathF.Pow((at - w / 2f) / (w / 2f + 0.5f), 2), 0, 1));
        }, Paper, tone, 0.2f, (px, py) => (N.F(px / 5f, py / 9f, seed, 3) - 0.5f) * 0.18f);
        // The curl in its end, and a ribbon round it.
        int cx = x + w / 2;
        for (float a = 0; a < 9; a += 0.2f)
        {
            float r = a / 9 * (w / 2f - 1.5f);
            c.Set((int)(cx + MathF.Cos(a) * r), (int)(y + MathF.Sin(a) * r * 0.45f), Of(Paper, 0.1f));
        }
        for (int px = 0; px < w; px++)
            for (int q = 0; q < 4; q++)
            {
                int py = y + 24 + q, at = (int)(x + px + (py - y) * lean);
                if (c.Has(at, py) && px > 0 && px < w - 1) c.Set(at, py, q == 3 ? Line : Of(Red, 0.7f - MathF.Abs(px - w * 0.35f) / w));
            }
    }

    /// <summary>The blanket rolled up on top, with its two straps.</summary>
    public static Canvas Roll()
    {
        const int w = 250, h = 40;
        var c = new Canvas(w, h);
        Relief(c, 0, 0, w, h, (x, y) =>
        {
            float end = Math.Min(x, w - 1 - x), r = 18 - 3 * MathF.Exp(-end / 6f), cy = 20;
            // Pinched where the straps go round it.
            foreach (int s in new[] { 58, 192 }) r -= 2.6f * MathF.Exp(-MathF.Pow((x - s) / 9f, 2));
            float d = (y - cy) / r;
            if (end < 1 || MathF.Abs(d) > 1) return float.NaN;
            return r * MathF.Sqrt(1 - d * d) * 0.55f + (N.F(x / 16f, y / 5f, 131, 3) - 0.5f) * 3;
        }, Cream, 0.50f, 0.15f, (x, y) => Weave(x, y) * 1.5f);
        // Woven stripes round it, red and moss.
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!c.Has(x, y) || c.Get(x, y) == Line) continue;
                int from = Math.Min(x, w - 1 - x) + (int)(2 * MathF.Sin(y / 40f * MathF.PI));
                Color[]? dye = from switch { >= 12 and < 22 => Red, >= 25 and < 28 => Canvas_, >= 32 and < 35 => Red, >= 84 and < 90 => Red, >= 93 and < 96 => Canvas_, >= 99 and < 105 => Red, _ => null };
                if (dye == null) continue;
                var at = c.Get(x, y);
                c.Set(x, y, Of(dye, Tone.Lum(Tone.Rgb(at)) * 0.78f - 0.02f));
            }
        // The rolled ends.
        foreach (int s in new[] { 5, w - 6 })
            for (float a = 0; a < 16; a += 0.12f)
            {
                float r = a / 16;
                int px = (int)(s + MathF.Cos(a) * r * 4.5f), py = (int)(20 + MathF.Sin(a) * r * 15);
                if (c.Has(px, py)) c.Set(px, py, Of(Cream, 0.16f));
            }
        foreach (int s in new[] { 53, 187 }) Strap(c, s, 1, h - 1, 11, false, 141, 0.46f);
        return c;
    }

    /// <summary>
    /// The flap, closed: it hangs from the top of the pack all the way down its front to the two buckles at the foot, with
    /// the farm's own sign burnt into a leather patch and a pocket sewn on. It opens by its lower edge, up and over the top.
    /// </summary>
    public static Canvas Flap()
    {
        const int w = FlapW, h = FlapH + 14;
        var c = new Canvas(w, h);
        float Brim(float x) => FlapH - 1 - MathF.Floor(7 * MathF.Pow(MathF.Abs(x - w / 2f) / (w / 2f), 7));
        bool Off(float x, float y)
        {
            float cx = Math.Min(x, w - 1 - x);
            return cx < 0 || y > Brim(x) || cx < 10 && y < 10 && (cx - 10) * (cx - 10) + (y - 10) * (y - 10) > 100;
        }
        Relief(c, 0, 0, w, FlapH, (x, y) => Off(x, y) ? float.NaN
            : Pillow(Math.Min(Math.Min(x, w - 1 - x), Math.Min(y + 3, Brim(x) - y)), 26, 13) + (N.F(x / 30f, y / 24f, 201, 4) - 0.5f) * 11, Canvas_, 0.54f, 0.13f, Weave_);
        // Its edge bound in leather, sewn.
        Relief(c, 0, 0, w, FlapH, (x, y) =>
        {
            float e = Math.Min(Math.Min(x, w - 1 - x), Brim(x) - y);
            return Off(x, y) || e > 12 ? float.NaN : Pillow(Math.Min(e, 12 - e), 5, 3);
        }, Leather, 0.50f, 0.2f, (x, y) => Hide(x, y, 211));
        for (int x = 16; x < w - 16; x++) if (x % 5 < 3) { int y = (int)Brim(x) - 6; c.Set(x, y, c.Get(x, y).Mix(Thread, 0.8f)); }
        foreach (int x in new[] { 6, w - 7 }) for (int y = 14; y < FlapH - 16; y++) if (y % 5 < 3) c.Set(x, y, c.Get(x, y).Mix(Thread, 0.8f));
        // A round patch of leather with a sprout on it.
        int mx = w / 2, my = 60;
        Relief(c, mx - 30, my - 30, mx + 31, my + 31, (x, y) =>
        {
            float d = MathF.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my));
            if (d > 27.7f) return float.NaN;
            float u = (x - mx) / 28f, v = (y - my) / 28f, cut = 0;
            if (MathF.Abs(u) < 0.05f && v is > -0.30f and < 0.42f) cut = 1.4f;
            foreach (int s in new[] { -1, 1 })
            {
                float lx = u * s, ly = -v, along = (lx * 0.78f + (ly - 0.06f) * 0.62f) / 0.68f, across = -lx * 0.62f + (ly - 0.06f) * 0.78f;
                if (along is > 0 and < 1 && MathF.Abs(across) < 0.20f * MathF.Sin(MathF.PI * MathF.Pow(along, 0.8f)) && MathF.Abs(across) > 0.03f) cut = 1.4f;
            }
            if (v > 0.42f && d < 21 && MathF.Abs((v - 0.42f - u * u * 0.18f) / 0.15f % 1 - 0.5f) < 0.2f) cut = 1.2f;
            return Pillow(28 - d, 5, 3) - cut;
        }, Leather, 0.60f, 0.24f, (x, y) => Hide(x, y, 221) * 0.7f);
        for (int i = 0; i < 60; i++)
            if (i % 3 != 2)
            {
                float a = i / 60f * MathF.Tau;
                c.Set((int)(mx + 0.5f + MathF.Cos(a) * 24.5f), (int)(my + 0.5f + MathF.Sin(a) * 24.5f), Thread);
            }
        // The pocket on it, with a flap and a toggle of its own.
        const int px0 = 90, px1 = w - 90, py0 = 116, py1 = 218;
        Relief(c, px0, py0, px1, py1, (x, y) =>
        {
            float e = In(x, y, px0, py0, px1 - 1, py1 - 1, 10);
            return float.IsNaN(e) ? float.NaN : Pillow(e, 14, 9) + (N.F(x / 18f, y / 26f, 171, 3) - 0.5f) * 8;
        }, Canvas_, 0.58f, 0.15f, Weave_);
        Relief(c, px0 - 3, py0 - 2, px1 + 3, py0 + 36, (x, y) =>
        {
            float mid = (px0 + px1) / 2f, dip = 32 - 9 * MathF.Pow(MathF.Abs(x - mid) / ((px1 - px0) / 2f + 3), 2.4f);
            float e = Math.Min(Math.Min(x - px0 + 3, px1 + 2 - x), Math.Min(y - py0 + 2, py0 + dip - y));
            return e < 0 ? float.NaN : Pillow(e, 6, 3.4f);
        }, Leather, 0.50f, 0.18f, (x, y) => Hide(x, y, 181));
        Relief(c, mx - 12, py0 + 26, mx + 13, py0 + 37, (x, y) => In(x, y, mx - 11, py0 + 27, mx + 11, py0 + 35, 4) is var e && float.IsNaN(e) ? float.NaN : Pillow(e, 4, 3), Rope, 0.56f, 0.24f, (x, y) => (N.V(x / 6f, y / 1.5f, 191) - 0.5f) * 0.2f);
        c.VLine(mx, py0 + 28, py0 + 34, Line);
        c.VLine(mx - 1, py0 + 28, py0 + 34, Of(Leather, 0.7f));
        // The two straps, down to their buckles by the foot.
        foreach (int s in new[] { 44, w - 44 - 15 })
        {
            Strap(c, s, 4, h - 1, 15, true, 231, 0.50f);
            Buckle(c, s - 3, FlapH - 30, 21, 15);
            for (int k = 0; k < 3; k++) c.Rect(s + 7, FlapH - 11 + k * 6, 1, 2, Line);
        }
        return c;
    }

    /// <summary>
    /// The inside of the flap, all the length of it, as it's seen thrown back over the top: its foot is the hinge. Wine-red
    /// quilting with patches from the road, bound in leather, with a leather band across where it folds over.
    /// </summary>
    public static Canvas FlapInside()
    {
        const int w = FlapW, h = FlapTall;
        var c = new Canvas(w, h);
        // How far from the hinge a row is, and where the flap ends.
        float From(float y) => h - 1 - y;
        float Brim(float x) => FlapH - 1 - MathF.Floor(7 * MathF.Pow(MathF.Abs(x - w / 2f) / (w / 2f), 7));
        Relief(c, 0, 0, w, h, (x, y) =>
        {
            float e = Math.Min(Math.Min(x, w - 1 - x), Brim(x) - From(y));
            return e < 0 || From(y) < 0 ? float.NaN : Pillow(e, 5, 3);
        }, Leather, 0.46f, 0.2f, (x, y) => Hide(x, y, 241));
        // Quilted: seams crossing, each square a little cushion.
        Relief(c, 0, 0, w, h, (x, y) =>
        {
            float e = Math.Min(Math.Min(x - 10, w - 11 - x), Brim(x) - From(y) - 11);
            if (e < 0 || From(y) < 0) return float.NaN;
            float u = (x + y) / 17f % 1, v = (x - y + 400) / 17f % 1;
            return Pillow(e, 4, 2) + 2.2f * MathF.Sqrt(MathF.Sin(u * MathF.PI) * MathF.Sin(v * MathF.PI));
        }, Inner, 0.52f, 0.20f, (x, y) => (N.F(x / 30f, y / 30f, 251, 3) - 0.5f) * 0.2f);
        foreach (int x in new[] { 5, w - 6 }) for (int y = 14; y < h - 4; y++) if (y % 5 < 3) c.Set(x, y, c.Get(x, y).Mix(Thread, 0.8f));
        // The band where it folds.
        int fold = h - 1 - Fold;
        Relief(c, 0, fold - 9, w, fold + 9, (x, y) => Pillow(Math.Min(y - fold + 8, fold + 8 - y), 5, 3) is var p && MathF.Abs(y - fold) > 8 ? float.NaN : p, Leather, 0.50f, 0.2f, (x, y) => Hide(x, y, 271));
        Stitch(c, 6, fold - 5, w - 7, fold - 5);
        Stitch(c, 6, fold + 5, w - 7, fold + 5);
        Patches(c, h - BackH);
        // The ends of the two straps, over the lower edge.
        foreach (int s in new[] { 44, w - 44 - 15 }) Strap(c, s, 0, 15, 15, false, 261, 0.50f);
        return c;
    }

    /// <summary>Both sides of the flap in one picture: the outside on the left, the inside on the right.</summary>
    public static Canvas FlapBothSides()
    {
        var c = new Canvas(FlapW * 2, FlapTall);
        c.Blit(Flap(), 0, 0);
        c.Blit(FlapInside(), FlapW, 0);
        return c;
    }

    /// <summary>Patches sewn on along the way: a mountain, a toadstool, a star over water and a heart.</summary>
    static void Patches(Canvas c, int from)
    {
        void Round(int cx, int cy, int r, uint field, uint edge, Action<int, int> on)
        {
            cy += from;
            for (int y = -r - 1; y <= r + 1; y++)
                for (int x = -r - 1; x <= r + 1; x++)
                {
                    float d = MathF.Sqrt(x * x + y * y);
                    if (d > r + 0.9f) continue;
                    c.Set(cx + x, cy + y, d > r ? Line : d > r - 2 ? Hex(edge).Mul(((x + y) & 1) == 0 ? 1.08f : 0.9f) : Hex(field).Mul(((x & 1) == (y & 1)) ? 1.04f : 0.97f));
                }
            on(cx, cy);
        }
        Round(44, 44, 13, 0x86B4C8, 0xE8D8A8, (x, y) =>
        {
            for (int i = 0; i < 11; i++) for (int q = -i; q <= i; q++) if (Math.Abs(q) < 10) c.Set(x + q, y - 5 + i, i < 4 + (q & 1) ? Hex(0xFFF8EC) : Hex(q < 0 ? 0x7A7088u : 0x574E68u));
            for (int q = -9; q <= 9; q++) for (int k = 0; k < 3; k++) if (q * q + (6 + k) * (6 + k) < 118) c.Set(x + q, y + 6 + k, Hex(0x4E7A3E));
        });
        Round(108, 38, 12, 0x2E4A34, 0xD9A441, (x, y) =>
        {
            for (int i = 0; i < 6; i++) { int hw = i switch { 0 => 3, 1 => 5, 2 => 6, _ => 7 }; for (int q = -hw; q <= hw; q++) c.Set(x + q, y - 6 + i, Hex(i < 2 ? 0xE2553Eu : 0xC23A2Eu)); }
            foreach (var (dx, dy) in new[] { (-3, -4), (2, -5), (4, -2), (-5, -2), (0, -2) }) c.Rect(x + dx, y + dy, 2, 1, Hex(0xFFF4DC));
            c.Rect(x - 2, y, 5, 7, Hex(0xF0E0BC));
            c.VLine(x + 2, y, y + 6, Hex(0xC4AE84));
        });
        Round(172, 46, 11, 0x23305A, 0xC8CCD8, (x, y) =>
        {
            foreach (var (dx, dy) in new[] { (0, -6), (0, -5), (-1, -4), (0, -4), (1, -4), (-1, -3), (0, -3), (1, -3), (-4, -2), (-3, -2), (-2, -2), (-1, -2), (0, -2), (1, -2), (2, -2), (3, -2), (4, -2), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (-2, 0), (-1, 0), (1, 0), (2, 0), (-3, 1), (3, 1) }) c.Set(x + dx, y + dy, Hex(0xFFE08A));
            for (int q = -7; q <= 7; q++) { c.Set(x + q, y + 4 + ((q + 8) / 2 % 2), Hex(0x7AA8D8)); if (Math.Abs(q) < 5) c.Set(x + q, y + 7 + ((q + 8) / 2 % 2), Hex(0x5A86BE)); }
        });
        Round(256, 44, 12, 0xF0DCB0, 0xB23A2E, (x, y) =>
        {
            string[] rows = { ".xx...xx.", "xxxx.xxxx", "xxxxxxxxx", "xxxxxxxxx", ".xxxxxxx.", "..xxxxx..", "...xxx...", "....x...." };
            for (int i = 0; i < rows.Length; i++) for (int q = 0; q < 9; q++) if (rows[i][q] == 'x') c.Set(x - 4 + q, y - 4 + i, Hex(i < 2 ? 0xE0503Eu : 0xC0342Cu));
        });
    }

    /// <summary>The little lantern that hangs from the pack's left side by a ring, its flame this bright.</summary>
    public static Canvas Lantern(float flame = 1)
    {
        const int w = 17, h = 30, m = 8;
        var c = new Canvas(w, h);
        // Ring, cap, glass and foot.
        for (float a = 0; a < MathF.Tau; a += 0.1f) c.Set((int)MathF.Round(m + MathF.Cos(a) * 3.4f), (int)MathF.Round(4 + MathF.Sin(a) * 3.6f), Of(Brass, 0.4f - MathF.Sin(a) * 0.3f));
        Relief(c, 0, 7, w, 14, (x, y) => MathF.Abs(x - m) > 2.5f + (y - 7) * 0.9f ? float.NaN : 4 - MathF.Abs(x - m) * 0.6f, Brass, 0.42f, 0.22f);
        for (int y = 13; y < 24; y++)
            for (int x = m - 5; x <= m + 5; x++)
            {
                float bulge = 5.4f - MathF.Abs(y - 18) * 0.12f;
                if (MathF.Abs(x - m) > bulge) continue;
                bool bar = MathF.Abs(x - m) > bulge - 1 || x == m && y < 14;
                c.Set(x, y, bar ? Line : Hex(0x6A5A3A).Mix(Hex(0xFFE29A), Math.Clamp(1 - MathF.Sqrt((x - m) * (x - m) * 1.3f + (y - 19) * (y - 19) * 0.6f) / (3.6f + 2.4f * flame), 0, 1)));
            }
        foreach (int x in new[] { m - 3, m + 3 }) for (int y = 13; y < 24; y++) c.Set(x, y, c.Get(x, y).Mix(Of(Brass, 0.3f), 0.55f));
        c.Set(m - 2, 15, Hex(0xFFFBE6));
        c.Set(m - 2, 16, Hex(0xFFF2C0));
        Relief(c, 0, 23, w, 29, (x, y) => MathF.Abs(x - m) > 6 ? float.NaN : 4 - MathF.Abs(x - m) * 0.5f - (y - 23) * 0.3f, Brass, 0.44f, 0.22f);
        return c;
    }

    /// <summary>A place to keep one thing, 18 pixels square: a pocket sewn on the linen, or one of a chest's wooden pigeonholes.</summary>
    public static Canvas Slot(bool wood)
    {
        const int s = 18;
        var c = new Canvas(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int e = Math.Min(Math.Min(x, s - 1 - x), Math.Min(y, s - 1 - y));
                bool corner = Math.Min(x, s - 1 - x) + Math.Min(y, s - 1 - y) == 0;
                if (corner) continue;
                if (wood)
                {
                    float t = e == 0 ? (y == 0 || x == 0 ? 0.10f : 0.62f) : 0.30f + (N.F(x / 9f, y / 1.6f, 441, 3) - 0.5f) * 0.16f - 0.10f * MathF.Exp(-(y - 1) / 2.4f);
                    c.Set(x, y, Of(Oak, t));
                    continue;
                }
                // A darker cloth, its hem turned in and sewn round with a brown thread.
                bool sewn = e == 0 && (x + y) % 4 < 2;
                float v = e == 0 ? 0.36f : 0.58f + ((x + y) % 2 == 0 ? 0.014f : -0.014f) - 0.13f * MathF.Exp(-(y - 1) / 2.2f) + (y == s - 2 ? 0.10f : 0);
                c.Set(x, y, sewn ? Hex(0x8E6A3C) : Of(Linen, v));
            }
        return c;
    }

    /// <summary>A photograph of a spot on the farm in this season, for the farmer to stand in, with its white edge.</summary>
    public static Canvas Photo(int season, int w = 48, int h = 60)
    {
        float k = h / 60f;
        var c = new Canvas(w, h);
        var sky = season switch { 0 => Steps(0x6FB2DA, 0xA6D4E8, 0xF2E8C8), 1 => Steps(0x4E9ED8, 0x8CCBEC, 0xDFF0E4), 2 => Steps(0x7A86B8, 0xD8A888, 0xF6D8A0), _ => Steps(0x7E96BE, 0xB4C6DC, 0xEAE6E4) };
        var hill = season switch { 0 => Steps(0x3E6A3A, 0x6FA050, 0xA4C86C), 1 => Steps(0x2E6234, 0x559444, 0x92BE58), 2 => Steps(0x7A3A20, 0xB4662C, 0xDC9E48), _ => Steps(0x8094B4, 0xC4D2E4, 0xF4F8FC) };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                if (e == 0) { if (Math.Min(x, w - 1 - x) + Math.Min(y, h - 1 - y) > 0) c.Set(x, y, Hex(0x7E6440)); continue; }
                if (e < 4) { c.Set(x, y, Of(Linen, 0.94f + (N.V(x / 2f, y / 2f, 451) - 0.5f) * 0.08f - (e == 3 && (y < h / 2 || x < w / 2) ? 0.14f : 0))); continue; }
                float far = k * (32 + 3.4f * MathF.Sin(x * 0.16f / k + 1) + 2 * MathF.Sin(x * 0.37f / k)), near = k * (41 + 2 * MathF.Sin(x * 0.12f / k + 3));
                Color at;
                if (y < far)
                {
                    float cloud = N.F(x / 13f / k, y / 5f / k, 452, 4) - 0.56f;
                    at = Of(sky, (y - 4) / 30f / k + Dot(x, y) * 0.10f);
                    if (cloud > 0 && y > 7) at = at.Mix(Hex(0xFFFAF0), Math.Min(0.8f, cloud * 6));
                }
                else if (y < near) at = Of(hill, 0.30f + (N.V(x / 3f, y / 2f, 453) - 0.5f) * 0.4f + Dot(x, y) * 0.1f).Mix(Of(sky, 0.5f), 0.28f);
                else at = Of(hill, 0.62f - (y - near) * 0.012f + (N.V(x / 1.5f, y / 2.5f, 454) - 0.5f) * 0.34f + Dot(x, y) * 0.12f);
                c.Set(x, y, at);
            }
        // A fence across the meadow.
        int rail = (int)(37 * k);
        for (int x = 7; x < w - 4; x += 12) { c.VLine(x, rail - 2, rail + 6, Hex(0x5A3A22)); c.VLine(x - 1, rail - 2, rail + 6, Hex(0x9A7248)); }
        foreach (int y in new[] { rail, rail + 3 }) for (int x = 4; x < w - 4; x++) c.Set(x, y, Hex(x % 12 == 7 ? 0x5A3A22u : 0x8A6440u));
        return c;
    }

    /// <summary>The frame round the chosen place: a brass one with a stud at each corner, 22 pixels square.</summary>
    public static Canvas Chosen()
    {
        const int s = 22;
        var c = new Canvas(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int e = Math.Min(Math.Min(x, s - 1 - x), Math.Min(y, s - 1 - y)), cut = Math.Min(x, s - 1 - x) + Math.Min(y, s - 1 - y);
                if (e > 1 || cut < 1) continue;
                float lit = (x < s / 2 ? 0.08f : -0.06f) + (y < s / 2 ? 0.12f : -0.10f);
                c.Set(x, y, e == 0 || cut == 1 ? Line : Of(Brass, 0.62f + lit));
            }
        foreach (int y in new[] { 0, s - 4 })
            foreach (int x in new[] { 0, s - 4 })
            {
                c.Rect(x, y, 4, 4, Line);
                c.Set(x + 1, y + 1, Of(Brass, 1));
                c.Set(x + 2, y + 1, Of(Brass, 0.8f));
                c.Set(x + 1, y + 2, Of(Brass, 0.7f));
                c.Set(x + 2, y + 2, Of(Brass, 0.45f));
            }
        return c;
    }

    // ───────────────────────── A chest, open above the bag ─────────────────────────

    /// <summary>Where the chest's front board begins and ends, and where the linen of the bag below it begins.</summary>
    public const int BoardTop = 108, BoardFoot = 128, ChestCloth = 134;

    internal static readonly Color[] Oak = Steps(0x1A0D06, 0x3A2010, 0x5E3719, 0x865228, 0xAE753E, 0xD8A866);
    internal static readonly Color[] Iron = Steps(0x0C0D12, 0x23262E, 0x40454E, 0x686F78, 0x9CA4A8, 0xD4D8D4);

    /// <summary>Boards of oak lying across, this many pixels high each.</summary>
    internal static void Boards(Canvas c, int x0, int y0, int x1, int y1, Func<float, float, float> inside, float tone, int board, int seed, float curve = 0) =>
        Relief(c, x0, y0, x1, y1, (x, y) =>
        {
            float e = inside(x, y);
            if (float.IsNaN(e)) return float.NaN;
            float at = (y - y0) % board, edge = Math.Min(at, board - at);
            return Pillow(e, 4, 2.4f) + Math.Min(1.6f, edge * 0.8f) + curve * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((y - (y0 + y1) / 2f) / ((y1 - y0) / 2f + 2), 2)));
        }, Oak, tone, 0.20f, (x, y) => (N.F(x / 30f, y / 1.7f, seed + (y - y0) / board, 3) - 0.5f) * 0.26f + (N.V(x / 60f, (y - y0) / board * 7.7f, seed + 9) - 0.5f) * 0.12f);

    /// <summary>An iron band standing up, with nails in it.</summary>
    internal static void IronBand(Canvas c, int x, int y0, int y1, int w, int seed)
    {
        Relief(c, x, y0, x + w, y1, (px, py) => px < x || px >= x + w || py < y0 || py >= y1 ? float.NaN : Math.Min(2, Math.Min(px - x, x + w - 1 - px)) * 0.8f, Iron, 0.44f, 0.22f, (px, py) => (N.F(px / 2.4f, py / 2.4f, seed, 3) - 0.5f) * 0.24f);
        for (int y = y0 + 6; y < y1 - 4; y += 14)
        {
            c.Rect(x + w / 2 - 1, y - 1, 3, 3, Of(Iron, 0.12f));
            c.Set(x + w / 2 - 1, y - 1, Of(Iron, 0.95f));
            c.Set(x + w / 2, y - 1, Of(Iron, 0.7f));
            c.Set(x + w / 2 - 1, y, Of(Iron, 0.7f));
            c.Set(x + w / 2, y, Of(Iron, 0.5f));
        }
    }

    /// <summary>A chest lying open, and the bag in front of it.</summary>
    public static Piece ChestOpen() => Cut((c, _, _) => c.Blit(ChestAndBag(), 0, 0));

    static Canvas ChestAndBag()
    {
        var c = new Canvas(W + 2 * Side, Over + H + Under);
        int bx = Side, by = Over;
        // The bag, low in front.
        Relief(c, bx - 9, by + BoardFoot - 12, bx + W + 9, by + H + 8, (x, y) =>
        {
            float e = In(x, y, bx - 6, by + BoardFoot - 10, bx + W + 5, by + H + 7, 14);
            return float.IsNaN(e) ? float.NaN : Pillow(e, 13, 7) + (N.F(x / 9f, y / 30f, 4, 3) - 0.5f) * 5;
        }, Canvas_, 0.47f, 0.16f, Weave_);
        Relief(c, bx - 9, by + H - 12, bx + W + 9, by + H + 8, (x, y) =>
        {
            float e = In(x, y, bx - 6, by + BoardFoot - 10, bx + W + 5, by + H + 7, 14);
            return float.IsNaN(e) || y < by + H - 12 ? float.NaN : Pillow(Math.Min(e, y - by - H + 12), 6, 3);
        }, Leather, 0.44f, 0.2f, (x, y) => Hide(x, y, 21));
        Stitch(c, bx + 4, by + H - 9, bx + W - 5, by + H - 9);
        // The chest: its sides, the dark inside, and the front board.
        Boards(c, bx - 6, by - 4, bx + W + 6, by + BoardFoot, (x, y) => In(x, y, bx - 6, by - 4, bx + W + 5, by + BoardFoot - 1, 3), 0.40f, 16, 301);
        for (int y = by + 4; y < by + BoardTop; y++)
            for (int x = bx + 6; x < bx + W - 6; x++)
            {
                int e = Math.Min(x - bx - 6, bx + W - 7 - x);
                int row = (y - by - 4) / 21;
                float seam = Math.Min((y - by - 4) % 21, 20 - (y - by - 4) % 21) < 1 ? -0.14f : 0;
                float t = 0.36f + seam + (N.F(x / 34f, y / 2f, 311 + row, 3) - 0.5f) * 0.18f - 0.24f * MathF.Exp(-(y - by - 4) / 14f) - 0.20f * MathF.Exp(-e / 7f);
                c.Set(x, y, e < 1 || y == by + 4 ? Line : Of(Oak, t + Dot(x, y) * 0.06f));
            }
        Boards(c, bx - 9, by + BoardTop, bx + W + 9, by + BoardFoot, (x, y) => In(x, y, bx - 8, by + BoardTop, bx + W + 7, by + BoardFoot - 1, 2), 0.50f, 20, 321);
        for (int x = bx - 7; x < bx + W + 7; x++) c.Set(x, by + BoardTop + 1, c.Get(x, by + BoardTop + 1).Mix(Of(Oak, 0.95f), 0.5f));
        foreach (int x in new[] { bx - 8, bx + W - 6 }) IronBand(c, x, by - 4, by + BoardFoot, 14, 331);
        foreach (int x in new[] { bx + 74, bx + W - 88 }) IronBand(c, x, by + BoardTop, by + BoardFoot, 14, 341);
        // Its lock.
        int m = bx + W / 2;
        Relief(c, m - 13, by + BoardTop - 3, m + 14, by + BoardFoot + 2, (x, y) => In(x, y, m - 12, by + BoardTop - 2, m + 12, by + BoardFoot, 4) is var e && float.IsNaN(e) ? float.NaN : Pillow(e, 3, 2), Brass, 0.46f, 0.22f, (x, y) => (N.F(x / 4f, y / 4f, 351, 3) - 0.5f) * 0.2f);
        c.Rect(m - 1, by + BoardTop + 5, 3, 4, Line);
        c.Rect(m, by + BoardTop + 9, 1, 5, Line);
        Lining(c, bx, by, BoardFoot, ChestCloth);
        // The bag's hem along the board.
        Relief(c, bx + 3, by + BoardFoot - 1, bx + W - 3, by + ChestCloth, (x, y) => Pillow(In(x, y, bx + 3, by + BoardFoot - 1, bx + W - 4, by + ChestCloth - 1, 2), 3, 2), Leather, 0.44f, 0.2f, (x, y) => Hide(x, y, 361));
        return c;
    }

    /// <summary>The chest's lid, shut, seen from the front: it covers the inside of the chest.</summary>
    public static Canvas Lid()
    {
        const int w = W + 20, h = BoardTop + 12;
        var c = new Canvas(w, h);
        Boards(c, 0, 0, w, h, (x, y) => In(x, y, 0, 0, w - 1, h - 1, 16), 0.46f, 20, 371, 9);
        foreach (int x in new[] { 1, 84, w - 98, w - 15 }) IronBand(c, x, x is 1 or w - 15 ? 10 : 1, h - 1, 14, 381);
        for (int x = 2; x < w - 2; x++) for (int q = 0; q < 4; q++) c.Set(x, h - 5 + q, Of(Iron, 0.5f - q * 0.1f + (N.V(x / 3f, q, 391) - 0.5f) * 0.2f));
        int m = w / 2;
        Relief(c, m - 10, h - 20, m + 11, h, (x, y) => In(x, y, m - 9, h - 19, m + 9, h - 1, 5) is var e && float.IsNaN(e) ? float.NaN : Pillow(e, 3, 2), Brass, 0.5f, 0.22f);
        return c;
    }

    /// <summary>The lid thrown back, its inside to us: old blue paper with stars, in a frame of oak.</summary>
    public static Canvas LidBack()
    {
        const int w = W + 20, h = BackH;
        var c = new Canvas(w, h);
        float Brim(float x) => 2 + MathF.Floor(8 * MathF.Pow(MathF.Abs(x - w / 2f) / (w / 2f), 3));
        Boards(c, 0, 0, w, h, (x, y) => Math.Min(Math.Min(x, w - 1 - x), y - Brim(x)) is var e && e < 0 ? float.NaN : e, 0.44f, 24, 401);
        var night = Steps(0x0E1428, 0x1C2846, 0x2C3E66, 0x44588A);
        for (int y = 0; y < h; y++)
            for (int x = 14; x < w - 14; x++)
            {
                float e = Math.Min(Math.Min(x - 14, w - 15 - x), y - Brim(x) - 11);
                if (e < 0) continue;
                float t = 0.52f + (N.F(x / 40f, y / 40f, 411, 4) - 0.5f) * 0.5f - 0.24f * MathF.Exp(-e / 3f) - Math.Max(0, y - h + 22) * 0.014f;
                c.Set(x, y, e < 1 ? Line : Of(night, t + Dot(x, y) * 0.08f));
            }
        var rng = new Random(5);
        for (int i = 0; i < 46; i++)
        {
            int x = rng.Next(20, w - 20), y = rng.Next(18, h - 8);
            var gold = Of(Brass, 0.5f + (float)rng.NextDouble() * 0.4f);
            c.Set(x, y, gold);
            if (i % 4 != 0) continue;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) c.Set(x + dx, y + dy, gold.Mul(0.8f));
        }
        // A moon with a face, in the middle of it.
        int mx = w / 2, my = 40;
        for (int y = -15; y <= 15; y++)
            for (int x = -15; x <= 15; x++)
            {
                float d = MathF.Sqrt(x * x + y * y), bite = MathF.Sqrt((x - 7) * (x - 7) + (y + 3) * (y + 3));
                if (d < 14 && bite > 11) c.Set(mx + x, my + y, Of(Brass, 0.70f - d * 0.012f + (N.V(x / 3f, y / 3f, 421) - 0.5f) * 0.2f));
            }
        foreach (int x in new[] { 84, w - 98 }) IronBand(c, x, (int)Brim(x) + 1, h, 14, 431);
        return c;
    }

    /// <summary>For a look at it all: "--rucksack OUT.png" paints the pack open and closed to a file.</summary>
    public static int Proof(string[] args)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Canvas roll = Roll(), inside = FlapInside(), flap = Flap(), lamp = Lantern(), lid = Lid(), lidBack = LidBack(), flank = Flank();
        Piece body = Body(), maps = Maps(), flask = Flask(), left = LeftPocket(), right = RightPocket(), coil = Coil(), chest = ChestOpen();
        Console.WriteLine($"painted in {watch.ElapsedMilliseconds} ms");
        int fw = W + 2 * Side, fh = Over + H + Under, ox = fw, mid = Side + W / 2;
        var c = new Canvas(fw * 2, fh * 2);
        void Put(Piece p, int x, int y) => c.Blit(p.Picture, x + Side + p.At.X, y + Over + p.At.Y);
        c.Rect(0, 0, c.W, c.H, Hex(0x3C4A34));
        for (int k = 0; k < 4; k++)
        {
            int x = k % 2 * ox, y = k / 2 * fh, down = k / 2 * 24;
            if (k == 0) for (int r = 0; r < Fold + 6; r++) for (int q = 0; q < inside.W; q++) c.Set(mid - inside.W / 2 + q, Over - r, inside.Get(q, inside.H - 1 - r));
            if (k == 1) c.Blit(roll, x + mid - roll.W / 2, Over - 34);
            if (k == 2) c.Blit(lidBack, x + mid - lidBack.W / 2, y + Over - BackH);
            Put(maps, x, y + down);
            Put(flask, x, y + down);
            Put(left, x, y + down);
            Put(right, x, y + down);
            Put(k < 2 ? body : chest, x, y);
            Put(coil, x, y + down);
            c.Blit(lamp, x + 16, y + Over + 136 + down);
            if (k == 1) c.Blit(flap, x + mid - flap.W / 2, Over - 8);
            if (k == 3) c.Blit(lid, x + mid - lid.W / 2, y + Over - 8);
        }
        for (int r = 0; r < flank.H; r++) for (int q = 0; q < 12; q++) c.Set(c.W - 13 + q, r + 4, flank.Get(q * 7, r));
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "rucksack.png", c.W, c.H, c.Px);
        return 0;
    }
}
