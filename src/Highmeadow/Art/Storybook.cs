using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Where everything lies in the open storybook, for a view this big. All but the book itself is measured from the book's corner.</summary>
public sealed class BookPlan
{
    public readonly int ViewW, ViewH;
    /// <summary>The whole book on the screen, its two pages, the pictures in them and the lines of writing under those.</summary>
    public readonly Rectangle Book, PageL, PageR, PicL, PicR, CapL, CapR;
    public readonly int Cover, Edge;
    /// <summary>How big the ornaments are: 1 on a view 400 high.</summary>
    public readonly float K;

    public BookPlan(int vw, int vh)
    {
        (ViewW, ViewH) = (vw, vh);
        int bh = Math.Min(vh - 26, (int)((vw - 18) / 1.64f)), bw = Math.Min(vw - 18, (int)(bh * 1.84f)) / 2 * 2;
        K = Math.Clamp(bh / 374f, 0.6f, 1.6f);
        Cover = Math.Max(5, (int)(7 * K));
        Edge = Math.Max(3, (int)(4 * K));
        Book = new Rectangle((vw - bw) / 2, (vh - bh) / 2, bw, bh);
        int pw = bw / 2 - Cover - Edge, ph = bh - 2 * Cover - Edge;
        PageL = new Rectangle(Cover + Edge, Cover, pw, ph);
        PageR = new Rectangle(bw / 2, Cover, pw, ph);
        int mo = Math.Max(13, (int)(16 * K)), mi = Math.Max(11, (int)(14 * K)), mt = Math.Max(12, (int)(14 * K)), cap = Math.Clamp((int)(ph * 0.18f), 40, 100);
        PicL = new Rectangle(PageL.X + mo, PageL.Y + mt, pw - mo - mi, ph - mt - cap);
        PicR = new Rectangle(PageR.X + mi, PageR.Y + mt, pw - mo - mi, ph - mt - cap);
        CapL = new Rectangle(PicL.X, PicL.Bottom, PicL.Width, cap);
        CapR = new Rectangle(PicR.X, PicR.Bottom, PicR.Width, cap);
    }
}

/// <summary>
/// The old storybook that opens when a boss wakes: its leather and gold, its yellowed pages with a painted border round
/// each picture (vines and flowers for the farmer, thorns for the boss), the wax seal on its spine, and the little
/// things that go with it. All painted on canvases, on any thread.
/// </summary>
public static class Storybook
{
    static readonly Color[] Leather = Steps(0x1A0A0A, 0x3A1512, 0x5E241B, 0x823A28, 0xA85A3A), Gilt = Steps(0x4A260C, 0x8A5416, 0xC98E2A, 0xF2CA5A, 0xFFF3B4), Paper = Steps(0x8E6E48, 0xC9AA78, 0xE8D2A2, 0xF6E8C4, 0xFFF8E2);

    /// <summary>A run of colours from the given ones, mixed evenly.</summary>
    static Color[] Steps(params uint[] stops)
    {
        var r = new Ramp(stops);
        return Enumerable.Range(0, 33).Select(i => { var c = r[i / 32f]; return new Color(c.X, c.Y, c.Z); }).ToArray();
    }

    static Color Of(Color[] ramp, float t) => ramp[(int)(Math.Clamp(t, 0, 1) * 32)];

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static float Dot(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;

    // ───────────────────────── The book ─────────────────────────

    /// <summary>The open book, with a hole where each picture goes.</summary>
    public static Canvas Open(BookPlan p, Season season, int seed = 3)
    {
        int W = p.Book.Width, H = p.Book.Height, mid = W / 2;
        float K = p.K;
        var c = new Canvas(W, H);
        Parallel.For(0, H, Easel.Hands, y =>
        {
            for (int x = 0; x < W; x++)
            {
                // Rounded corners.
                int cx = Math.Min(x, W - 1 - x), cy = Math.Min(y, H - 1 - y);
                float round = 6 * K;
                if (cx < round && cy < round && (cx - round) * (cx - round) + (cy - round) * (cy - round) > round * round) continue;
                int rim = Math.Min(cx, cy);
                int top = p.PageL.Y, bottom = p.PageL.Bottom, side = Math.Min(x, W - 1 - x);
                if (y >= top && y < bottom && side >= p.Cover + p.Edge)
                {
                    c.Set(x, y, PaperAt(x, y, mid, K, W, H, seed));
                    continue;
                }
                // The edges of all the pages under these.
                if (side >= p.Cover && y >= top && y < bottom + p.Edge)
                {
                    int lines = side < p.Cover + p.Edge ? side : y;
                    float shade = 0.52f + (lines % 2 == 0 ? 0.12f : -0.12f) + (N.V(x / 9f, y / 9f, 5) - 0.5f) * 0.2f - (y > bottom ? 0.1f : 0);
                    c.Set(x, y, Of(Paper, shade));
                    continue;
                }
                float t = 0.42f + (N.F(x / 3.2f, y / 3.2f, 7, 3) - 0.5f) * 0.5f + (N.V(x / 40f, y / 40f, 8) - 0.5f) * 0.2f;
                if (rim < 1) t = 0;
                else if (rim < 2) t += y < H / 2 ? 0.24f : -0.1f;
                else if (rim == (int)(p.Cover * 0.62f)) { c.Set(x, y, Of(Gilt, 0.5f + (N.V(x / 5f, y / 5f, 3) - 0.5f) * 0.5f)); continue; }
                // The hinge of the spine.
                if (Math.Abs(x - mid) < 5 * K) t -= 0.2f - Math.Abs(x - mid) / (5 * K) * 0.16f;
                c.Set(x, y, Of(Leather, t + (Dot(x, y) - 0.5f) * 0.06f));
            }
        });
        Border(c, K, p.PicL, false, season);
        Border(c, K, p.PicR, true, season);
        Window(c, p.PicL, K);
        Window(c, p.PicR, K);
        foreach (int fx in new[] { 0, 1 }) foreach (int fy in new[] { 0, 1 }) Corner(c, fx == 1, fy == 1, K);
        return c;
    }

    /// <summary>The closed book from the front: its spine at the left.</summary>
    public static Canvas Closed(BookPlan p)
    {
        int W = p.Book.Width / 2, H = p.Book.Height;
        float K = p.K;
        var c = new Canvas(W, H);
        float cx = W / 2f + 4 * K, cy = H * 0.40f, R = Math.Min(W * 0.30f, H * 0.24f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int far = W - 1 - x, cyy = Math.Min(y, H - 1 - y);
                float round = 6 * K;
                if (far < round && cyy < round && (far - round) * (far - round) + (cyy - round) * (cyy - round) > round * round) continue;
                float t = 0.46f + (N.F(x / 3.2f, y / 3.2f, 17, 3) - 0.5f) * 0.5f + (N.V(x / 46f, y / 46f, 18) - 0.5f) * 0.24f;
                // The spine's hinge, and ribs across it.
                float hinge = MathF.Abs(x - 15 * K) / (3.4f * K);
                if (hinge < 1) t -= 0.3f * (1 - hinge);
                if (x < 13 * K) t += 0.1f - MathF.Abs(x - 6 * K) / (13 * K) * 0.3f + (MathF.Abs((y / (H / 5f)) % 1 - 0.5f) < 0.05f ? 0.18f : 0);
                int rim = Math.Min(Math.Min(far, cyy), (int)(x - 21 * K));
                bool gilt = rim == (int)(8 * K) || rim == (int)(11 * K) || rim == (int)(12 * K);
                // The emblem: a ring with a sprout in it, rays round it.
                float dx = x - cx, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy) / R, a = MathF.Atan2(dy, dx);
                if (d is > 0.86f and < 0.93f or > 0.98f and < 1.01f) gilt = true;
                float ray = MathF.Abs(MathF.Sin(a * 12));
                if (d is > 1.06f && d < 1.12f + 0.16f * MathF.Pow(ray, 6)) gilt = ray > 0.86f || gilt;
                // Two leaves on a stem, over furrows.
                float u = dx / R, v = dy / R;
                if (MathF.Abs(u) < 0.035f && v is > -0.30f and < 0.40f) gilt = true;
                foreach (int s in new[] { -1, 1 })
                {
                    float lx = u * s, ly = -v, along = (lx * 0.78f + (ly - 0.06f) * 0.62f) / 0.72f, across = (-lx * 0.62f + (ly - 0.06f) * 0.78f);
                    if (along is > 0 and < 1 && MathF.Abs(across) < 0.19f * MathF.Sin(MathF.PI * MathF.Pow(along, 0.8f)) && MathF.Abs(across) > 0.018f) gilt = true;
                }
                if (d < 0.80f && v > 0.40f && MathF.Abs((v - 0.40f - u * u * 0.18f) / 0.13f % 1 - 0.5f) < 0.17f) gilt = true;
                if (rim < 1 && far < 1 || cyy < 1) t = 0.05f;
                c.Set(x, y, gilt ? Of(Gilt, 0.56f + (N.V(x / 5f, y / 5f, 3) - 0.5f) * 0.7f + (y < cy ? 0.1f : -0.06f)) : Of(Leather, t + (Dot(x, y) - 0.5f) * 0.06f));
            }
        // Its title in gold.
        void Title(string text, float line, float most)
        {
            int px = Lettering.Fit(text, (int)(W - 60 * K), (int)(most * K));
            var (pic, at) = Lettering.Paint(text, px, Lettering.Gold);
            var (x0, _, x1, _) = Bounds(pic);
            c.Blit(pic, (int)(cx - (x0 + x1) / 2f), (int)(H * line) - at);
        }
        Title("Tales of", 0.76f, 19);
        Title("Highmeadow", 0.86f, 30);
        foreach (bool low in new[] { false, true }) Corner(c, true, low, K);
        return c;
    }

    /// <summary>A page like those in between, with the lines of some other tale on it: it's only seen turning.</summary>
    public static Canvas Leaf(BookPlan p)
    {
        int W = p.PageR.Width, H = p.PageR.Height;
        var c = new Canvas(W, H);
        float K = p.K;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = 0.72f - 0.4f * MathF.Exp(-x / (12 * K)) + (N.F(x / 50f, y / 50f, 31, 3) - 0.5f) * 0.2f - 0.2f * MathF.Exp(-Math.Min(Math.Min(W - 1 - x, y), H - 1 - y) / (7 * K));
                c.Set(x, y, Of(Paper, t + (Dot(x, y) - 0.5f) * 0.045f));
            }
        var rng = new Random(4);
        int line = Math.Max(7, (int)(11 * K)), left = (int)(24 * K), right = W - (int)(20 * K);
        for (int y = (int)(30 * K), n = 0; y < H - 26 * K; y += line, n++)
            for (int x = left + (n == 0 ? (int)(30 * K) : 0); x < right - (n % 7 == 6 ? W / 3 : 0);)
            {
                int word = rng.Next((int)(8 * K), (int)(26 * K) + 1);
                for (int q = 0; q < word && x + q < right; q++) if (rng.NextDouble() < 0.86) c.Set(x + q, y + (rng.NextDouble() < 0.3 ? -1 : 0), Hex(0x7A5636));
                x += word + (int)(5 * K);
            }
        return c;
    }

    static Color PaperAt(int x, int y, int mid, float K, int W, int H, int seed)
    {
        float from = Math.Abs(x + 0.5f - mid), t = 0.70f;
        // It sinks into the fold, and the right page swells up beside it.
        t -= 0.60f * MathF.Exp(-from / (7 * K)) + 0.18f * MathF.Exp(-from / (30 * K));
        if (x > mid) t += 0.08f * MathF.Exp(-MathF.Pow((from - 30 * K) / (13 * K), 2));
        // Old paper: browner towards its edges, with fibres and a few stains.
        float edge = Math.Min(Math.Min(x, W - 1 - x), Math.Min(y, H - 1 - y));
        t -= 0.26f * MathF.Exp(-(edge - 8 * K) / (9 * K)) + (N.F(x / 60f, y / 60f, seed, 4) - 0.5f) * 0.24f + (N.V(x / 1.4f, y / 4f, seed + 2) - 0.5f) * 0.05f;
        float stain = N.F(x / 34f, y / 34f, seed + 9, 3);
        if (stain is > 0.70f and < 0.715f) t -= 0.05f;
        return Of(Paper, t + (Dot(x, y) - 0.5f) * 0.045f);
    }

    /// <summary>Cuts the picture's window into the page: a gilt edge round it and the shadow it throws inside.</summary>
    static void Window(Canvas c, Rectangle pic, float K)
    {
        int band = Math.Max(2, (int)(3 * K));
        for (int y = pic.Y - band - 1; y <= pic.Bottom + band; y++)
            for (int x = pic.X - band - 1; x <= pic.Right + band; x++)
            {
                int d = Math.Max(Math.Max(pic.X - x, x - pic.Right + 1), Math.Max(pic.Y - y, y - pic.Bottom + 1));
                if (d > band) { c.Set(x, y, Hex(0x4A2A16)); continue; }
                if (d > 0)
                {
                    bool upper = y < pic.Y || x < pic.X && y < pic.Bottom;
                    float gleam = N.V((x + y) / 11f, (x - y) / 40f, 4);
                    c.Set(x, y, d == 1 && band > 2 ? Hex(0x5A3010) : Of(Gilt, (upper ? 0.72f : 0.44f) + (gleam > 0.7f ? 0.24f : 0) + (d == band ? -0.12f : 0)));
                    continue;
                }
                int inTop = y - pic.Y, inSide = Math.Min(x - pic.X, pic.Right - 1 - x);
                float dark = Math.Max(0.5f * MathF.Exp(-inTop / (4 * K)), 0.4f * MathF.Exp(-inSide / (3 * K)));
                int a = (int)(MathF.Floor(dark * 6 + Dot(x, y)) / 6 * 255);
                c.Set(x, y, new Color(20, 8, 16, a));
            }
    }

    /// <summary>A gilt corner on the cover, with a rivet.</summary>
    static void Corner(Canvas c, bool right, bool low, float K)
    {
        int n = (int)(25 * K);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n, inner = u + v - 0.94f + 0.14f * MathF.Sin(MathF.Atan2(v, u) * 4 + 1.5f);
                if (inner > 0) continue;
                float round = 6 * K;
                if (x < round && y < round && (x - round) * (x - round) + (y - round) * (y - round) > round * round) continue;
                float t = 0.56f + (N.V(x / 4f, y / 4f, 6) - 0.5f) * 0.24f - (low ? 0.12f : 0) - (right ? 0.06f : 0);
                if (inner > -0.09f) t = 0.12f;
                else if (inner > -0.2f) t += 0.3f;
                if (x == 0 || y == 0) t = 0.1f;
                float rx = x - 7.5f * K, ry = y - 7.5f * K, r = MathF.Sqrt(rx * rx + ry * ry) / (2.8f * K);
                if (r < 1) t = 0.7f - (rx * (right ? -1 : 1) + ry * (low ? -1 : 1)) / (2.8f * K) * 0.34f;
                else if (r < 1.4f) t = 0.2f;
                c.Set(right ? c.W - 1 - x : x, low ? c.H - 1 - y : y, Of(Gilt, t));
            }
    }

    // ───────────────────────── The borders ─────────────────────────

    /// <summary>A vine in flower round the picture, or a bramble with thorns.</summary>
    internal static void Border(Canvas c, float K, Rectangle pic, bool thorns, Season season)
    {
        float off = 8.5f * K;
        var rng = new Random(thorns ? 5 : 9);
        float x0 = pic.X - off, y0 = pic.Y - off, x1 = pic.Right + off - 1, y1 = pic.Bottom + off - 1, w = x1 - x0, h = y1 - y0, all = 2 * (w + h);
        (Vector2 At, Vector2 Along, Vector2 Out) Path(float s)
        {
            s = (s % all + all) % all;
            if (s < w) return (new(x0 + s, y0), new(1, 0), new(0, -1));
            if ((s -= w) < h) return (new(x1, y0 + s), new(0, 1), new(1, 0));
            if ((s -= h) < w) return (new(x1 - s, y1), new(-1, 0), new(0, 1));
            s -= w;
            return (new(x0, y1 - s), new(0, -1), new(-1, 0));
        }
        float waves = MathF.Round(all / (30 * K)), swing = 2.6f * K;
        Vector2 Stem(float s) { var (at, _, side) = Path(s); return at + side * MathF.Sin(s / all * waves * MathF.Tau) * swing; }
        Color stemD = Hex(thorns ? 0x2C1014u : 0x24401Cu), stem = Hex(thorns ? 0x5C2026u : 0x4A7A2Cu), stemL = Hex(thorns ? 0x9A4038u : 0x8CB848u);
        // Leaves and thorns behind the stem.
        int leaves = (int)(all / (thorns ? 7.5f * K : 9.5f * K));
        for (int i = 0; i < leaves; i++)
        {
            float s = (i + 0.3f * (float)rng.NextDouble()) * all / leaves;
            var (_, along, side) = Path(s);
            var at = Stem(s);
            float dir = i % 2 == 0 ? 1 : -1;
            // (Nothing grows over the gilt edge.)
            if (thorns)
            {
                if (i % 9 == 4) Leaf(c, at, Vector2.Normalize(side * MathF.Abs(dir) + along * 0.8f), 7 * K, 2.6f * K, Hex(0x6A3A1C), Hex(0xB47A3C));
                else for (int q = 0; q < 3.6f * K; q++) { var t = at + side * dir * (1 + q) + along * q * 0.7f; c.Set((int)t.X, (int)t.Y, q < 1.6f * K ? stem : stemL); if (q < 1.4f * K) c.Set((int)(t.X - along.X), (int)(t.Y - along.Y), stemD); }
            }
            else Leaf(c, at, Vector2.Normalize(side * (dir > 0 ? 1 : -0.55f) + along * 0.75f), (dir > 0 ? 7.5f : 5.5f) * K, 2.4f * K, Hex(season == Season.Fall ? 0x8A4A1Cu : 0x2E5E24u), Hex(season == Season.Fall ? 0xE09A38u : season == Season.Winter ? 0x7CA88Cu : 0x86BA48u));
        }
        for (float s = 0; s < all; s += 0.4f)
        {
            var at = Stem(s);
            var (_, _, side) = Path(s);
            c.Set((int)at.X, (int)at.Y, stem);
            c.Set((int)(at.X + 0.9f), (int)(at.Y + 0.9f), stemD);
            if (K > 0.85f && (int)(s / 2) % 3 != 0) c.Set((int)at.X, (int)(at.Y - 0.9f), stemL);
        }
        // Blossoms (or drops of red) along it, bigger ones at the corners.
        var petals = thorns ? (Hex(0x5A0C12), Hex(0xB02824), Hex(0xF07058)) : season switch
        {
            Season.Spring => (Hex(0xA04870), Hex(0xF098B8), Hex(0xFFE4EC)), Season.Summer => (Hex(0xB8641A), Hex(0xF8C038), Hex(0xFFF3A8)), Season.Fall => (Hex(0x7E2C12), Hex(0xE06A24), Hex(0xFFC060)), _ => (Hex(0x7A1018), Hex(0xD83038), Hex(0xFFC8C0)),
        };
        int many = (int)(all / (46 * K));
        for (int i = 0; i < many; i++)
        {
            float s = (i + 0.5f) * all / many;
            var at = Stem(s);
            if (thorns) { Berry(c, at + Path(s).Out * 3 * K, 2.1f * K, petals); continue; }
            if (i % 2 == 0) Blossom(c, at, 3.7f * K, petals, i); else { Berry(c, at + Path(s).Out * 3.4f * K, 1.8f * K, petals); Berry(c, at + Path(s).Out * 2 * K + Path(s).Along * 3.4f * K, 1.7f * K, petals); }
        }
        foreach (var (x, y) in new[] { (x0, y0), (x1, y0), (x0, y1), (x1, y1) })
        {
            var at = new Vector2(x, y);
            if (thorns)
            {
                foreach (float a in new[] { 0.5f, 2.6f, 4.2f }) Leaf(c, at, new Vector2(MathF.Cos(a), MathF.Sin(a)), 8 * K, 3 * K, Hex(0x5A2C18), Hex(0xA4682E));
                Skull(c, at, 5.4f * K);
                continue;
            }
            for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5 + 0.3f; Leaf(c, at, new Vector2(MathF.Cos(a), MathF.Sin(a)), 9.5f * K, 3.4f * K, Hex(0x2E5E24), Hex(0x86BA48)); }
            Blossom(c, at, 5.6f * K, petals, 3);
        }
    }

    internal static void Leaf(Canvas c, Vector2 at, Vector2 dir, float len, float wide, Color dark, Color light)
    {
        var n = new Vector2(-dir.Y, dir.X);
        for (float t = 0; t <= 1; t += 0.5f / Math.Max(1, len))
        {
            float half = wide * MathF.Sin(MathF.PI * MathF.Pow(0.06f + t * 0.94f, 0.75f));
            for (float q = -half; q <= half; q += 0.5f)
            {
                var p = at + dir * (1.5f + t * len) + n * q;
                bool lit = q * (n.Y < 0 ? 1 : -1) > 0;
                c.Set((int)p.X, (int)p.Y, MathF.Abs(q) < 0.4f ? dark : lit ? light : Color.Lerp(dark, light, 0.45f));
            }
        }
    }

    static void Berry(Canvas c, Vector2 at, float r, (Color D, Color M, Color L) col)
    {
        for (int y = (int)-r - 1; y <= r + 1; y++)
            for (int x = (int)-r - 1; x <= r + 1; x++)
                if (x * x + y * y <= r * r + 0.3f) c.Set((int)at.X + x, (int)at.Y + y, x + y < -r * 0.6f ? col.L : x + y > r * 0.7f ? col.D : col.M);
    }

    static void Blossom(Canvas c, Vector2 at, float r, (Color D, Color M, Color L) col, int turn)
    {
        for (int y = (int)-r - 1; y <= r + 1; y++)
            for (int x = (int)-r - 1; x <= r + 1; x++)
            {
                float d = MathF.Sqrt(x * x + y * y) / r, a = MathF.Atan2(y, x) * 5 / MathF.Tau + turn * 0.3f, f = MathF.Abs(a - MathF.Floor(a) - 0.5f) * 2;
                if (d > 1.05f - 0.42f * MathF.Pow(1 - f, 2) * 1.2f) continue;
                c.Set((int)at.X + x, (int)at.Y + y, d < 0.32f ? Hex(0xFFE070) : d < 0.46f ? col.D : f < 0.24f ? col.D : x + y < 0 ? col.L : col.M);
            }
    }

    internal static void Skull(Canvas c, Vector2 at, float r)
    {
        for (int y = (int)-r - 1; y <= r * 1.4f; y++)
            for (int x = (int)-r - 1; x <= r + 1; x++)
            {
                float u = x / r, v = y / r;
                bool dome = u * u + v * v < 1.05f && v < 0.6f, jaw = MathF.Abs(u) < 0.6f && v is > 0.3f and < 1.25f;
                if (!dome && !jaw) continue;
                float ex = MathF.Abs(u) - 0.42f, ey = v - 0.14f;
                bool dark = ex * ex + ey * ey < 0.085f || MathF.Abs(u) < 0.12f && v is > 0.36f and < 0.6f || v > 0.84f && ((int)(x + 20) & 1) == 0;
                c.Set((int)at.X + x, (int)at.Y + y, dark ? Hex(0x24100E) : u + v < -0.6f ? Hex(0xFFF6DC) : u > 0.5f || v > 0.9f ? Hex(0xA88C64) : Hex(0xE2CCA0));
            }
    }

    // ───────────────────────── The writing ─────────────────────────

    /// <summary>How big the painted square of the first letter is, and where it goes on the page.</summary>
    public static int InitialSize(BookPlan p) => (int)Math.Min(p.CapL.Height - 15 * p.K, 58 * p.K);
    public static Point InitialAt(BookPlan p, bool right) => new((right ? p.CapR : p.CapL).X, p.CapL.Y + (int)(13.5f * p.K));

    /// <summary>The big first letter in its painted square.</summary>
    public static Canvas Initial(BookPlan p, bool right, char letter)
    {
        int size = InitialSize(p);
        var c = new Canvas(size, size);
        Color ground = Hex(right ? 0x5E1218u : 0x1E4A44u), ground2 = Hex(right ? 0x7E1E20u : 0x2A6658u), vein = Hex(right ? 0xA8402Cu : 0x5CA078u);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int d = Math.Min(Math.Min(x, size - 1 - x), Math.Min(y, size - 1 - y));
                if (d == 0) { c.Set(x, y, Hex(0x3A1C10)); continue; }
                if (d <= Math.Max(1, (int)(2 * p.K))) { c.Set(x, y, Of(Gilt, (x + y < size ? 0.74f : 0.44f))); continue; }
                if (d == Math.Max(1, (int)(2 * p.K)) + 1) { c.Set(x, y, Hex(right ? 0x2C080Cu : 0x0E2A28u)); continue; }
                // Curling tendrils on a checked ground.
                float u = (x - size / 2f) / size * 6, v = (y - size / 2f) / size * 6, swirl = MathF.Sin(MathF.Sqrt(u * u + v * v) * 3.4f + MathF.Atan2(v, u) * 2);
                c.Set(x, y, MathF.Abs(swirl) < 0.17f ? vein : ((x / 3 + y / 3) & 1) == 0 ? ground : ground2);
            }
        var (pic, line) = Lettering.Paint(letter.ToString(), (int)(size * 0.60f), Lettering.Gold);
        var (x0, y0, x1, y1) = Bounds(pic);
        c.Blit(pic, (size - (x1 - x0)) / 2 - x0, (size - (y1 - y0)) / 2 - y0);
        return c;
    }

    /// <summary>The part of a picture that has anything in it: left, top, right, bottom (the last two just past it).</summary>
    public static (int X0, int Y0, int X1, int Y1) Bounds(Canvas c)
    {
        int x0 = c.W, y0 = c.H, x1 = 0, y1 = 0;
        for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) if (c.Px[y * c.W + x].A > 0) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x + 1); y1 = Math.Max(y1, y + 1); }
        return x1 <= x0 ? (0, 0, c.W, c.H) : (x0, y0, x1, y1);
    }

    public static Canvas Crop(Canvas c)
    {
        var (x0, y0, x1, y1) = Bounds(c);
        var o = new Canvas(x1 - x0, y1 - y0);
        for (int y = 0; y < o.H; y++) Array.Copy(c.Px, (y0 + y) * c.W + x0, o.Px, y * o.W, o.W);
        return o;
    }

    // ───────────────────────── The seal ─────────────────────────

    /// <summary>Red wax pressed onto the spine, uneven at its rim, with VS in gold on it.</summary>
    public static Canvas Seal(float K)
    {
        float r = 41 * K;
        var (vs, _) = Lettering.Paint("VS", (int)(47 * K), Lettering.BigGold);
        vs = Crop(vs);
        int n = (int)Math.Max(r * 1.24f, vs.W / 2f + 2) + 1;
        var c = new Canvas(n * 2 + 1, n * 2 + 1);
        var wax = Steps(0x3A060C, 0x7A1016, 0xB4221E, 0xDC4A34, 0xFF9C78);
        float Rim(float a) => 1 + 0.11f * (N.F(MathF.Cos(a) * 1.7f + 5, MathF.Sin(a) * 1.7f + 5, 9, 3) - 0.5f) * 2 + 0.05f * MathF.Max(0, MathF.Sin(a * 3 + 0.6f));
        // Height: a swollen rim round a pressed disc.
        float High(float x, float y)
        {
            float d = MathF.Sqrt(x * x + y * y) / r / Rim(MathF.Atan2(y, x));
            if (d > 1) return 0;
            float rim = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((d - 0.86f) / 0.15f, 2))) * 7 * K;
            return d < 0.74f ? 1.6f * K + (MathF.Abs(d - 0.66f) < 0.03f ? 1.2f * K : 0) : Math.Max(rim, d < 0.86f ? 1.6f * K : 0);
        }
        for (int y = -n; y <= n; y++)
            for (int x = -n; x <= n; x++)
            {
                float h = High(x, y);
                if (h <= 0) continue;
                float gx = High(x + 1, y) - High(x - 1, y), gy = High(x, y + 1) - High(x, y - 1);
                float t = 0.42f + (gx + gy) * 0.24f + (N.F(x / 11f, y / 11f, 4, 3) - 0.5f) * 0.2f;
                c.Set(n + x, n + y, Of(wax, t + (Dot(x + 200, y + 200) - 0.5f) * 0.06f));
            }
        c.Outline(Hex(0x2A0408));
        // (A soft dark round the letters, as if they were pressed in.)
        int ox = n - vs.W / 2, oy = n - vs.H / 2;
        for (int y = 0; y < vs.H; y++) for (int x = 0; x < vs.W; x++) if (vs.Has(x, y)) for (int q = 1; q <= 2; q++) c.Tint(ox + x + q, oy + y + q, Hex(0x5A0A10));
        c.Blit(vs, ox, oy);
        return c;
    }

    /// <summary>Two ends of ribbon hanging from under the seal.</summary>
    public static Canvas Tails(float K)
    {
        int w = (int)(74 * K), h = (int)(82 * K);
        var c = new Canvas(w, h);
        var silk = Steps(0x3A0A14, 0x7A1A24, 0xB83430, 0xE8705A);
        foreach (int s in new[] { -1, 1 })
            for (int y = 0; y < h; y++)
                for (int q = (int)(-9 * K); q <= 9 * K; q++)
                {
                    float t = y / (float)h, u = q / (9 * K), cx = w / 2f + s * (7 + 20 * t + 3 * MathF.Sin(t * 5)) * K;
                    if (y > h - 1 - (1 - MathF.Abs(u)) * 9 * K) continue;
                    float fold = MathF.Sin(t * 7 + u * 1.4f + s) * 0.2f;
                    c.Set((int)(cx + q), y, MathF.Abs(MathF.Abs(u) - 0.72f) < 0.12f ? Of(Gilt, 0.56f + fold) : Of(silk, 0.5f + fold - t * 0.1f + (s < 0 ? 0.08f : -0.08f)));
                }
        c.Outline(Hex(0x24060C));
        return c;
    }

    /// <summary>A quill, its point at the lower left corner.</summary>
    public static Canvas Quill(float K)
    {
        int n = (int)(40 * K);
        var c = new Canvas(n + 8, n + 8);
        Vector2 a = new(1, n + 6), b = new(n * 0.8f, 2);
        var d = Vector2.Normalize(b - a);
        var side = new Vector2(-d.Y, d.X);
        float len = Vector2.Distance(a, b);
        for (float t = 0; t < 1; t += 0.4f / len)
        {
            var p = a + d * len * t + side * MathF.Sin(t * 2.4f) * -3 * K;
            float half = t < 0.3f ? 0 : 5.4f * K * MathF.Sin(MathF.PI * MathF.Pow((t - 0.3f) / 0.7f, 0.6f));
            for (float q = -half; q <= half * 0.62f; q += 0.5f)
            {
                var o = p + side * q - d * MathF.Abs(q) * 0.5f;
                bool gap = N.H((int)(t * 26), q > 0 ? 1 : 0, 3) < 0.14f && MathF.Abs(q) > half * 0.4f;
                if (!gap) c.Set((int)o.X, (int)o.Y, q < 0 ? Hex(0xFDF6E6) : Hex(0xCFC0A8));
            }
            c.Set((int)p.X, (int)p.Y, t < 0.1f ? Hex(0x2A1810) : Hex(0xA88A5C));
            if (t < 0.3f) c.Set((int)p.X + 1, (int)p.Y, t < 0.1f ? Hex(0x2A1810) : Hex(0xE8D0A0));
        }
        c.Outline(Hex(0x4A3020));
        return c;
    }

    // ───────────────────────── The farmer's sword ─────────────────────────

    public const int ArmW = 40, ArmH = 62;
    /// <summary>Where the elbow is on the arm's little picture (it swings round this), and the sword's point.</summary>
    public static readonly Vector2 Elbow = new(8, 61), SwordTip = new(30, 2);

    /// <summary>An arm holding up a sword (or, with no blade, a fist), without an outline: to be made big as a cut-out.</summary>
    public static Canvas SwordArm(Color skin, Color sleeve, (Color L, Color M, Color D, Color Grip)? sword)
    {
        var c = new Canvas(ArmW, ArmH);
        var hand = new Vector2(23.5f, 42);
        var up = Vector2.Normalize(SwordTip - hand);
        var side = new Vector2(-up.Y, up.X); // to the right of the blade
        Color skinD = Darken(skin, 0.70f), skinL = Color.Lerp(skin, Color.White, 0.25f), clothD = Darken(sleeve, 0.62f), clothL = Color.Lerp(sleeve, Color.White, 0.24f);
        Color gold = Hex(0xE0A83A), goldL = Hex(0xFFE896), goldD = Hex(0x8E5818);
        // The forearm comes up from the lower left: a sleeve with a cuff, then the wrist.
        var elbow = Elbow + new Vector2(-2, 4);
        var fore = Vector2.Normalize(hand - elbow);
        var off = new Vector2(-fore.Y, fore.X);
        float len = Vector2.Distance(hand, elbow);
        for (int y = 0; y < ArmH; y++)
            for (int x = 0; x < ArmW; x++)
            {
                var d = new Vector2(x + 0.5f, y + 0.5f) - elbow;
                float t = Vector2.Dot(d, fore) / len, q = Vector2.Dot(d, off);
                if (t is < -0.3f or > 1) continue;
                bool cuff = t is > 0.56f and < 0.70f, bare = t >= 0.70f;
                float half = bare ? 2.9f : cuff ? 5.0f : 5.4f - t * 1.2f;
                if (MathF.Abs(q) > half) continue;
                float u = q / half;
                Color tone(Color l, Color m, Color dk) => u < -0.4f ? l : u > 0.42f ? dk : m;
                c.Set(x, y, bare ? tone(skinL, skin, skinD) : cuff ? tone(Hex(0xFFF4DC), Hex(0xE8D4B0), Hex(0xB09470)) : MathF.Abs(t - 0.34f + u * 0.06f) < 0.025f ? clothD : tone(clothL, sleeve, clothD));
            }
        if (sword is { } s)
        {
            float blade = Vector2.Distance(SwordTip, hand);
            for (int y = 0; y < ArmH; y++)
                for (int x = 0; x < ArmW; x++)
                {
                    var d = new Vector2(x + 0.5f, y + 0.5f) - hand;
                    float t = Vector2.Dot(d, up), q = Vector2.Dot(d, side);
                    // The blade: two faces with a groove between them, running to a point.
                    if (t is > 7 && t < blade)
                    {
                        float half = MathF.Min(2.9f, (blade - t) * 0.52f);
                        if (MathF.Abs(q) <= half) c.Set(x, y, q < -1.4f ? s.L : q < 0.5f ? t is > 9 and < 28 && q > -0.6f ? Darken(s.M, 0.78f) : s.M : s.D);
                    }
                    // The guard, its ends curling up, with a stone; the grip; the pommel.
                    float bend = MathF.Abs(q) > 6 ? (MathF.Abs(q) - 6) * 0.7f : 0;
                    if (MathF.Abs(q) < 8.6f && MathF.Abs(t - 6 - bend) < 1.6f) c.Set(x, y, t - 6 - bend > 0.6f ? goldL : t - 6 - bend < -0.7f ? goldD : gold);
                    if (q * q + (t - 6) * (t - 6) < 4.4f) c.Set(x, y, q + (6 - t) < -1 ? Hex(0xFFA090) : Hex(0xC4303A));
                    if (MathF.Abs(q) < 1.7f && t is > -7 and < 4.6f) c.Set(x, y, ((int)(t + q * 0.7f + 40) & 1) == 0 ? s.Grip : Color.Lerp(s.Grip, Color.White, 0.2f));
                    if (q * q + (t + 8) * (t + 8) < 6.2f) c.Set(x, y, q - (t + 8) < -1 ? goldL : q - (t + 8) > 1.6f ? goldD : gold);
                }
        }
        // The fist round the grip: four fingers, one above the other, and the thumb across them.
        for (int y = 0; y < ArmH; y++)
            for (int x = 0; x < ArmW; x++)
            {
                var d = new Vector2(x + 0.5f, y + 0.5f) - hand;
                float t = Vector2.Dot(d, up), q = Vector2.Dot(d, side);
                float u = q / 4.6f, v = (t + 0.4f) / 4.7f;
                if (MathF.Pow(MathF.Abs(u), 3) + MathF.Pow(MathF.Abs(v), 3) > 1) continue;
                float finger = (t + 5.2f) / 2.35f, part = finger - MathF.Floor(finger);
                var col = q < -2.6f ? skinL : part < 0.36f ? skinD : q > 3.2f ? skinD : part > 0.8f ? skinL : skin;
                if (q < -1.2f && t is > 0.4f and < 3.4f) col = t > 2.4f ? skinL : t < 1.2f ? skinD : skin; // the thumb
                c.Set(x, y, col);
            }
        return c;
    }

    static Color Darken(Color c, float k) => new((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k), c.A);
}

/// <summary>Highmeadow --book OUT.png [WxH]: the storybook's parts side by side, to look at while working on them.</summary>
public static class BookProof
{
    public static int Run(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "book.png";
        int vw = 640, vh = 400;
        if (args.Length > 2 && args[2].Split('x') is { Length: 2 } wh) (vw, vh) = (int.Parse(wh[0]), int.Parse(wh[1]));
        var p = new BookPlan(vw, vh);
        Canvas open = Storybook.Open(p, Season.Spring), closed = Storybook.Closed(p), leaf = Storybook.Leaf(p), seal = Storybook.Seal(p.K), tails = Storybook.Tails(p.K), quill = Storybook.Quill(p.K);
        var o = new Canvas(open.W + closed.W + 24, open.H * 2 + 24);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(0x4A6A58);
        void Put(Canvas c, int x, int y)
        {
            for (int yy = 0; yy < c.H; yy++)
                for (int xx = 0; xx < c.W; xx++)
                {
                    var q = c.Get(xx, yy);
                    if (q.A > 0 && o.In(x + xx, y + yy)) o.Set(x + xx, y + yy, new Color(Vector3.Lerp(o.Get(x + xx, y + yy).ToVector3(), q.ToVector3(), q.A / 255f)));
                }
        }
        Put(open, 8, 8);
        Put(closed, open.W + 16, 8);
        Put(leaf, open.W + 16, open.H + 16);
        foreach (bool right in new[] { false, true })
        {
            var at = Storybook.InitialAt(p, right);
            Put(Storybook.Initial(p, right, right ? 'G' : 'Y'), 8 + at.X, 8 + at.Y);
        }
        Put(tails, 8 + open.W / 2 - tails.W / 2, 8 + open.H / 2);
        Put(seal, 8 + open.W / 2 - seal.W / 2, 8 + open.H / 2 - seal.H / 2);
        int x = 8;
        foreach (var (sword, skin, sleeve) in new[] { ((Hex(0xE8ECF4), Hex(0xB8C0D0), Hex(0x707A94), Hex(0x3A2A4A)), Hex(0xF0C8A0), Hex(0x4A78B8)), ((Hex(0xFFE88A), Hex(0xE8B83A), Hex(0x9A6418), Hex(0x6A2A3A)), Hex(0x9A6A48), Hex(0xB84A3A)) })
        {
            var arm = Cutouts.Of(Storybook.SwordArm(skin, sleeve, sword), 4, 4);
            Put(arm, x, open.H + 16);
            x += arm.W + 8;
        }
        Put(Cutouts.Of(Storybook.SwordArm(Hex(0xF0C8A0), Hex(0x5A8A4A), null), 4, 4), x, open.H + 16);
        Put(quill, x + 180, open.H + 30);
        Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }
}
