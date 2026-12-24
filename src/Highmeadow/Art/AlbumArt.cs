using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;
using Highmeadow.Art.Scenery;

namespace Highmeadow.Art;

/// <summary>Where everything is in the photograph album when it lies open, this wide and high with its boards.</summary>
public sealed class AlbumPlan
{
    /// <summary>Room round the album in its picture; how far the boards stick out under the pages; the pages' edges; a photograph's white border.</summary>
    public const int Margin = 6, Board = 6, Edge = 3, White = 3;
    /// <summary>Photographs on an open pair of pages: a big one and two small ones on the left, two small ones and a big one on the right.</summary>
    public const int Slots = 6;
    const int CapLarge = 13, CapSmall = 23, Gap = 5;

    public readonly int W, H;
    public readonly Rectangle PageL, PageR;
    readonly Rectangle[] _slots = new Rectangle[Slots];
    public int Mid => W / 2;

    public AlbumPlan(int w, int h)
    {
        (W, H) = (w & ~1, h);
        int wide = Mid - Board - Edge, tall = H - 2 * Board;
        PageL = new Rectangle(Board + Edge, Board, wide, tall);
        PageR = new Rectangle(Mid, Board, wide, tall);
        const int out_ = 8, fold = 11, top = 7;
        int room = wide - out_ - fold, sw = (room - Gap) / 2, sh = (sw - 2 * White) * 5 / 8 + 2 * White;
        int left = tall - 2 * top - sh - CapSmall - Gap - CapLarge, lh = Math.Min(left, (room - 2 * White) * 5 / 8 + 2 * White), lw = Math.Min(room, (lh - 2 * White) * 8 / 5 + 2 * White);
        int spare = left - lh, xl = PageL.X + out_, xr = PageR.X + fold;
        // On the left the big one's on top, on the right it's at the bottom.
        int y0 = Board + top + spare / 3, y1 = y0 + lh + CapLarge + Gap + spare / 3;
        _slots[0] = new Rectangle(xl + (room - lw) / 2, y0, lw, lh);
        _slots[1] = new Rectangle(xl, y1, sw, sh);
        _slots[2] = new Rectangle(xl + room - sw, y1 + 2, sw, sh);
        _slots[3] = new Rectangle(xr, y0 + 2, sw, sh);
        _slots[4] = new Rectangle(xr + room - sw, y0, sw, sh);
        _slots[5] = new Rectangle(xr + (room - lw) / 2, y0 + sh + CapSmall + Gap + spare / 3, lw, lh);
    }

    /// <summary>A photograph with its white border, counted from the corner of the boards.</summary>
    public Rectangle Slot(int i) => _slots[i];
    public static bool Large(int i) => i is 0 or 5;
}

/// <summary>
/// The photograph album: red leather with a brass heart on it, pages of dark card that white ink shows up on, held by a
/// cord. Everything of it is painted here; <see cref="Play.Album"/> lays it open and turns its pages.
/// </summary>
public static class AlbumArt
{
    static readonly Color[] Hide_ = Steps(0x1C080A, 0x43141A, 0x74282A, 0x9E4238, 0xC87052, 0xE8A47A);
    static readonly Color[] Card = Steps(0x0E0B10, 0x221B22, 0x362C31, 0x4A3E40, 0x62544F, 0x857462);

    static float LeatherOf(int x, int y, int seed) => Hide(x, y, seed) * 0.8f;

    /// <summary>The album lying open, with nothing on its pages.</summary>
    public static Canvas Open(AlbumPlan p)
    {
        const int M = AlbumPlan.Margin;
        int W = p.W, H = p.H, mid = p.Mid;
        var c = new Canvas(W + 2 * M, H + 2 * M);
        Relief(c, M, M, M + W, M + H, (x, y) =>
        {
            float e = In(x, y, M, M, M + W - 1, M + H - 1, 4);
            return float.IsNaN(e) ? e : Math.Min(3, e) * 0.7f;
        }, Hide_, 0.46f, 0.20f, (x, y) => LeatherOf(x, y, 611) - (Math.Abs(x - M - mid) < 8 ? 0.16f * (1 - Math.Abs(x - M - mid) / 8f) : 0));
        // The pages: thick card, its fibres, a line pressed in all round, dark into the fold.
        int top = p.PageL.Y, bottom = p.PageL.Bottom, wide = p.PageL.Width;
        for (int y = top; y < bottom + 2; y++)
            for (int x = mid - wide - AlbumPlan.Edge; x < mid + wide + AlbumPlan.Edge; x++)
            {
                float far = MathF.Abs(x + 0.5f - mid), t;
                if (far > wide || y >= bottom)
                {
                    int line = far > wide ? (int)(far - wide) : y - bottom;
                    t = line % 2 == 0 ? 0.62f : 0.20f;
                }
                else
                {
                    float e = Math.Min(wide - far, Math.Min(y - top + 0.5f, bottom - y - 0.5f));
                    t = 0.52f + (N.F(x / 40f, y / 40f, 612, 3) - 0.5f) * 0.12f + (N.V(x / 1.3f, y / 6f, 613) - 0.5f) * 0.07f + (N.V(x / 6f, y / 1.3f, 614) - 0.5f) * 0.05f;
                    if (e is > 4 and < 5) t -= 0.12f;
                    else if (e is > 5 and < 6) t += 0.07f;
                    if (e < 1) t += 0.14f;
                    t -= 0.44f * MathF.Exp(-far / 4.5f) + 0.16f * MathF.Exp(-far / 22);
                    // It bends towards the cord in a crease.
                    if (far is > 8.5f and < 9.5f) t -= 0.16f;
                    else if (far is > 9.5f and < 10.5f) t += 0.08f;
                }
                c.Set(M + x, M + y, Of(Card, t + Dot(x, y) * 0.05f));
            }
        // The cord, through four holes, with its bow in the middle.
        foreach (float at in new[] { 0.16f, 0.38f, 0.62f, 0.84f })
        {
            int y = M + top + (int)((bottom - top) * at);
            for (int q = -4; q <= 4; q++)
                for (int r = -1; r <= 1; r++) c.Set(M + mid + q, y + r, Of(Rope, (q + r + 12) % 3 == 0 ? 0.35f : 0.76f - r * 0.18f));
            foreach (int s in new[] { -1, 1 }) for (int r = -1; r <= 1; r++) c.Set(M + mid + s * 5, y + r, Hex(0x0E0B10));
        }
        foreach (int fx in new[] { 0, 1 }) foreach (int fy in new[] { 0, 1 }) Corner(c, fx == 0 ? M : M + W - 1, fy == 0 ? M : M + H - 1, fx == 0 ? 1 : -1, fy == 0 ? 1 : -1, 13);
        return c;
    }

    /// <summary>A little cap of brass on a corner, with a pin in it.</summary>
    static void Corner(Canvas c, int x, int y, int sx, int sy, int n)
    {
        for (int b = 0; b < n; b++)
            for (int a = 0; a < n - b; a++)
            {
                if (a + b < 2) continue;
                bool rim = a == 0 || b == 0 || a + b >= n - 1;
                float t = rim ? 0.24f : 0.70f - (a * sx + b * sy) / (float)n * 0.16f + (a + b == 4 ? 0.24f : 0);
                c.Set(x + a * sx, y + b * sy, a + b >= n - 1 ? Line : Of(Brass, t + Dot(a, b) * 0.1f));
            }
        c.Set(x + 3 * sx, y + 3 * sy, Hex(0xFFF6CC));
        c.Set(x + 4 * sx, y + 4 * sy, Hex(0x5A3A0C));
    }

    /// <summary>The front of it when it's shut, its spine at the left.</summary>
    public static Canvas Front(AlbumPlan p)
    {
        int W = p.Mid, H = p.H;
        var c = new Canvas(W, H);
        Relief(c, 0, 0, W, H, (x, y) =>
        {
            float e = In(x, y, -8, 0, W - 1, H - 1, 4);
            if (float.IsNaN(e)) return e;
            float high = Math.Min(3, e) * 0.7f, rim = Math.Min(Math.Min(W - 1 - x, x - 16), Math.Min(y, H - 1 - y));
            if (x is > 12 and < 16) high -= 1.0f;
            if (rim is > 9 and < 11 or > 13 and < 14) high -= 0.8f;
            return high;
        }, Hide_, 0.48f, 0.24f, (x, y) => LeatherOf(x, y, 621));
        // The cord comes out through the spine, and is tied there.
        foreach (float at in new[] { 0.16f, 0.38f, 0.62f, 0.84f })
            for (int x = 0; x < 9; x++) for (int r = -1; r <= 1; r++) c.Set(x, (int)(H * at) + r, x == 8 ? Hex(0x0E0B10) : Of(Rope, (x + r + 9) % 3 == 0 ? 0.35f : 0.76f - r * 0.18f));
        // A heart of brass, and the world going round it.
        float cx = (W + 16) / 2f, cy = H * 0.40f, big = Math.Min(W / 200f, H / 212f) * 30;
        for (int y = (int)(-big * 1.7f); y <= big * 1.7f; y++)
            for (int x = (int)(-big * 1.7f); x <= big * 1.7f; x++)
            {
                float u = x / big, v = y / big, r = MathF.Sqrt(u * u + v * v);
                float hx = u * 1.25f, hy = -v * 1.25f + 0.12f, k = hx * hx + hy * hy - 1, heart = k * k * k - hx * hx * hy * hy * hy;
                if (heart < 0) c.Set((int)(cx + x), (int)(cy + y), Of(Brass, (heart > -0.06f ? 0.30f : 0.62f - (u + v) * 0.20f + (N.V(x / 3f, y / 3f, 622) - 0.5f) * 0.10f) + Dot(x + 99, y + 99) * 0.08f));
                else if (r is > 1.28f and < 1.36f && !(MathF.Abs(u) < 0.2f && v < 0)) c.Set((int)(cx + x), (int)(cy + y), Of(Brass, 0.62f - (u + v) * 0.18f));
            }
        void Title(string text, float line, int most)
        {
            int px = Lettering.Fit(text, W - 50, most);
            var (pic, at) = Lettering.Paint(text, px, Lettering.Gold);
            var (x0, _, x1, _) = Storybook.Bounds(pic);
            c.Blit(pic, (int)(cx - (x0 + x1) / 2f), (int)(H * line) - at);
        }
        Title("Travels", 0.76f, 28);
        Title("the two of us, far away", 0.87f, 12);
        foreach (int y in new[] { 0, 1 }) Corner(c, W - 1, y == 0 ? 0 : H - 1, -1, y == 0 ? 1 : -1, 18);
        return c;
    }

    /// <summary>The inside of the front board: paper with little compass roses on it.</summary>
    public static Canvas Inside(AlbumPlan p)
    {
        int W = p.Mid, H = p.H;
        var c = new Canvas(W, H);
        Relief(c, 0, 0, W, H, (x, y) =>
        {
            float e = In(x, y, 0, 0, W + 8, H - 1, 4);
            return float.IsNaN(e) ? e : Math.Min(3, e) * 0.7f;
        }, Hide_, 0.46f, 0.20f, (x, y) => LeatherOf(x, y, 611));
        for (int y = 7; y < H - 7; y++)
            for (int x = 7; x < W; x++)
            {
                int gx = (x + (y / 22 % 2) * 11) % 22 - 11, gy = y % 22 - 11;
                bool star = Math.Abs(gx) + Math.Abs(gy) < 5 && Math.Abs(gx * gy) < 2;
                c.Set(x, y, star ? Hex(0xD9A860) : Hex(0x2E4A58).Mul(0.92f + 0.12f * N.V(x / 9f, y / 9f, 623)));
            }
        return c;
    }

    /// <summary>A ribbon that sticks out of the album at the side, in the colour of whoever is on the pages by it.</summary>
    public static readonly uint[] Ribbons = { 0x4E8A3C, 0xC8742E, 0x3E64A8, 0xB03A4A };
}
