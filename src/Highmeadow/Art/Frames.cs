using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What all the game's windows are made of: rails of oak with their grain, brass on the corners, old paper or a plank
/// between them, and red silk ribbons with a name on them. The wood, the paper and the brass are painted once, on one
/// sheet, and every window is put together from pieces of it.
/// </summary>
public static class Frames
{
    // Where things are on the sheet.
    const int PaperW = 640, PaperH = 440, PlankY = 440, PlankH = 64, RailY = 506, SideX = 642, Long = 500, CapX = 668, CapSize = 15;
    /// <summary>How thick the rails of a big window and of a small one are.</summary>
    const int Big = 7, Small = 4;

    static Play.Print? _sheet;

    /// <summary>Starts painting the sheet, on another thread.</summary>
    public static void GetReady() => _sheet ??= new Play.Print(Sheet, ahead: true);

    // ───────────────────────── Painting it ─────────────────────────

    static readonly Color[] Sheet_ = Steps(0x9A7A4C, 0xD0B07A, 0xE6CF9E, 0xF2E1BC, 0xFAEFD6);

    /// <summary>Old paper: cloudy, with fibres in it. 0 is brown, 1 nearly white; about 0.74 without its edges.</summary>
    internal static float PaperTone(int x, int y, int seed)
    {
        float t = 0.735f + (N.F(x / 64f, y / 48f, seed, 3) - 0.5f) * 0.16f + (N.F(x / 9f, y / 7f, seed + 1, 2) - 0.5f) * 0.045f;
        float fibre = N.V(x / 7f + y * 0.21f, y / 0.9f, seed + 2);
        return fibre > 0.86f ? t - 0.035f : fibre < 0.10f ? t + 0.025f : t;
    }

    internal static Color PaperOf(float tone, int x, int y) => Of(Sheet_, tone + Dot(x, y) * 0.035f);

    static Canvas Sheet()
    {
        var c = new Canvas(CapX + CapSize + 1, RailY + 26);
        for (int y = 0; y < PaperH; y++)
            for (int x = 0; x < PaperW; x++)
                c.Set(x, y, PaperOf(PaperTone(x, y, 1401) + 0.03f, x, y));
        // A dark plank, for the bars on the screen.
        for (int y = 0; y < PlankH; y++)
            for (int x = 0; x < PaperW; x++)
                c.Set(x, PlankY + y, Of(Oak, 0.27f + (N.F(x / 40f, y / 1.7f, 1411, 3) - 0.5f) * 0.20f + (N.V(x / 90f, y / 9f, 1412) - 0.5f) * 0.08f + Dot(x, y) * 0.05f));
        // The rails: above and below, left and right, for big windows and small ones.
        Rail(c, 0, RailY, PaperW, Big, false, true, 1421);
        Rail(c, 0, RailY + 8, PaperW, Big, false, false, 1422);
        Rail(c, 0, RailY + 16, PaperW, Small, false, true, 1423);
        Rail(c, 0, RailY + 21, PaperW, Small, false, false, 1424);
        Rail(c, SideX, 0, Long, Big, true, true, 1425);
        Rail(c, SideX + 8, 0, Long, Big, true, false, 1426);
        Rail(c, SideX + 16, 0, Long, Small, true, true, 1427);
        Rail(c, SideX + 21, 0, Long, Small, true, false, 1428);
        for (int corner = 0; corner < 4; corner++) Cap(c, CapX, corner * (CapSize + 1), corner % 2 == 1, corner >= 2);
        return c;
    }

    /// <summary>A rail of oak. First: the upper one, or the left one, whose outer rim is in the light.</summary>
    static void Rail(Canvas c, int x0, int y0, int len, int thick, bool down, bool first, int seed)
    {
        // From the outside to the paper.
        float[] face = (thick, first) switch
        {
            (Big, true) => new[] { -1, 0.88f, 0.66f, 0.58f, 0.52f, 0.34f, -1 },
            (Big, false) => new[] { -1, 0.30f, 0.44f, 0.52f, 0.58f, 0.80f, -1 },
            (_, true) => new[] { -1, 0.80f, 0.56f, -2 },
            _ => new[] { -1, 0.38f, 0.54f, -2 },
        };
        for (int u = 0; u < len; u++)
            for (int v = 0; v < thick; v++)
            {
                float t = face[first ? v : thick - 1 - v];
                int x = down ? x0 + v : x0 + u, y = down ? y0 + u : y0 + v;
                if (t < 0) { c.Set(x, y, t < -1.5f ? Hex(0x3E2412) : Hex(0x1E1009)); continue; }
                t += (N.F(u / 30f, v / 1.4f, seed, 3) - 0.5f) * 0.40f + (N.V(u / 70f, 3, seed + 1) - 0.5f) * 0.12f;
                // A knot now and then.
                float k = (N.V(MathF.Floor(u / 47f), 9, seed + 2) * 30 + 8 - u % 47) / 2.6f, d = MathF.Sqrt(k * k + (v - thick / 2f + 0.5f) * (v - thick / 2f + 0.5f) / 2.2f);
                if (thick == Big && d < 1.7f && N.V(MathF.Floor(u / 47f), 11, seed + 3) > 0.45f) t -= d < 0.8f ? 0.34f : 0.12f;
                c.Set(x, y, Of(Oak, t + Dot(x, y) * 0.05f));
            }
    }

    /// <summary>A brass corner with two arms, engraved, and a rivet in it.</summary>
    static void Cap(Canvas c, int x0, int y0, bool right, bool low)
    {
        const int n = CapSize;
        // How far a spot is from the window's corner, along both of its sides.
        (float A, float B) From(float x, float y) => (right ? x0 + n - 1 - x : x - x0, low ? y0 + n - 1 - y : y - y0);
        float Shape(float x, float y)
        {
            var (a, b) = From(x, y);
            if (a < 0 || b < 0 || a > n - 1 || b > n - 1) return float.NaN;
            // Each arm runs out in a small point.
            float armA = Math.Min(8 - b, n - 1 - a - MathF.Abs(b - 4) * 0.7f), armB = Math.Min(8 - a, n - 1 - b - MathF.Abs(a - 4) * 0.7f);
            float e = Math.Min(Math.Max(armA, armB), a + b < 2 ? a + b - 1 : 9);
            e = Math.Min(e, Math.Min(a, b));
            return e < 0 ? float.NaN : e;
        }
        Relief(c, x0, y0, x0 + n, y0 + n, (x, y) => Pillow(Shape(x, y), 2.2f, 1.5f), Brass, 0.56f, 0.24f, (x, y) =>
        {
            float e = Shape(x, y);
            var (a, b) = From(x, y);
            float groove = e is >= 2.4f and < 3.4f && Math.Max(a, b) > 6 ? -0.20f : 0;
            return groove + (N.V(x / 2.6f, y / 2.6f, 1431) - 0.5f) * 0.14f;
        });
        int rx = right ? x0 + n - 6 : x0 + 4, ry = low ? y0 + n - 6 : y0 + 4;
        c.Rect(rx - 1, ry - 1, 4, 4, Of(Brass, 0.22f));
        c.Set(rx, ry, Of(Brass, 1));
        c.Set(rx + 1, ry, Of(Brass, 0.85f));
        c.Set(rx, ry + 1, Of(Brass, 0.75f));
        c.Set(rx + 1, ry + 1, Of(Brass, 0.45f));
    }

    // ───────────────────────── Putting a window together ─────────────────────────

    /// <summary>Draws a window. False if the sheet isn't painted yet.</summary>
    public static bool Draw(SpriteBatch sb, Rectangle r, bool paper)
    {
        GetReady();
        if (_sheet!.Tex is not { } tex) return false;
        bool big = paper && r.Width >= 120 && r.Height >= 64;
        int t = big ? Big : Small, grow = t - 4;
        // Never the same piece of paper and wood for windows of another size, always the same for this one.
        int bit = r.Width * 7 + r.Height * 13;
        var inner = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
        Lay(sb, tex, inner, paper ? new Rectangle(0, 0, PaperW, PaperH) : new Rectangle(0, PlankY, PaperW, PlankH), bit);
        if (paper)
        {
            // The rails' shadow on it, and a little more brown towards the other two sides.
            var brown = Hex(0x4A2E1A);
            for (int k = 0; k < (big ? 4 : 2); k++) sb.Fill(new Rectangle(inner.X, inner.Y + k, inner.Width, 1), brown * (big ? 0.26f / (1 + k * k * 0.8f) : 0.14f / (1 + k)));
            for (int k = 0; k < (big ? 3 : 1); k++) sb.Fill(new Rectangle(inner.X + k, inner.Y, 1, inner.Height), brown * (0.16f / (1 + k)));
            if (inner.Width > 24 && inner.Height > 24)
                for (int k = 0; k < 4; k++)
                {
                    sb.Fill(new Rectangle(inner.X + k, inner.Bottom - 1 - k, inner.Width - 2 * k, 1), brown * (0.10f / (1 + k)));
                    sb.Fill(new Rectangle(inner.Right - 1 - k, inner.Y + k, 1, inner.Height - 2 * k), brown * (0.10f / (1 + k)));
                }
        }
        else for (int k = 0; k < 2; k++) sb.Fill(new Rectangle(inner.X, inner.Y + k, inner.Width, 1), Color.Black * (0.30f / (1 + k)));
        var o = new Rectangle(r.X - grow, r.Y - grow, r.Width + 2 * grow, r.Height + 2 * grow);
        int row = big ? RailY : RailY + 16, step = big ? 8 : 5, col = big ? SideX : SideX + 16;
        // The rails at the sides reach right into the corners, and the other two lie over them there, without their last
        // pixel, so that the corners are closed and a little round (in a big window brass lies over all that).
        Upright(sb, tex, o.X, o.Y + 1, o.Height - 2, t, col, bit + 29, big ? t - 1 : 1);
        Upright(sb, tex, o.Right - t, o.Y + 1, o.Height - 2, t, col + step, bit + 53, big ? t - 1 : 1);
        Along(sb, tex, o.X + 1, o.Y, o.Width - 2, t, row, bit);
        Along(sb, tex, o.X + 1, o.Bottom - t, o.Width - 2, t, row + step, bit + 71);
        if (big)
            for (int i = 0; i < 4; i++)
                sb.Draw(tex, new Vector2(i % 2 == 0 ? o.X - 1 : o.Right + 1 - CapSize, i < 2 ? o.Y - 1 : o.Bottom + 1 - CapSize), new Rectangle(CapX, i * (CapSize + 1), CapSize, CapSize), Color.White);
        return true;
    }

    /// <summary>A piece of the old paper, bit says which. False if the sheet isn't painted yet.</summary>
    public static bool Paper(SpriteBatch sb, Rectangle r, int bit)
    {
        GetReady();
        if (_sheet!.Tex is not { } tex) return false;
        Lay(sb, tex, r, new Rectangle(0, 0, PaperW, PaperH), 40 + bit * 29);
        return true;
    }

    static void Lay(SpriteBatch sb, Texture2D tex, Rectangle to, Rectangle from, int bit)
    {
        int ox = to.Width < from.Width ? bit * 5 % (from.Width - to.Width + 1) : 0, oy = to.Height < from.Height ? bit * 3 % (from.Height - to.Height + 1) : 0;
        for (int y = 0; y < to.Height; y += from.Height)
            for (int x = 0; x < to.Width; x += from.Width)
            {
                int w = Math.Min(from.Width, to.Width - x), h = Math.Min(from.Height, to.Height - y);
                sb.Draw(tex, new Vector2(to.X + x, to.Y + y), new Rectangle(from.X + ox, from.Y + oy, w, h), Color.White);
            }
    }

    static void Along(SpriteBatch sb, Texture2D tex, int x, int y, int len, int thick, int row, int bit)
    {
        int off = len < PaperW ? bit % (PaperW - len + 1) : 0;
        for (int u = 0; u < len; u += PaperW) sb.Draw(tex, new Vector2(x + u, y), new Rectangle(off, row, Math.Min(PaperW, len - u), thick), Color.White);
    }

    /// <summary>A rail at the side: between the other two, whose ends lie over it.</summary>
    static void Upright(SpriteBatch sb, Texture2D tex, int x, int y, int len, int thick, int col, int bit, int inset)
    {
        y += inset - 1;
        len -= 2 * (inset - 1);
        int off = len < Long ? bit % (Long - len + 1) : 0;
        for (int v = 0; v < len; v += Long) sb.Draw(tex, new Vector2(x, y + v), new Rectangle(col, off, thick, Math.Min(Long, len - v)), Color.White);
    }

    // ───────────────────────── Ribbons ─────────────────────────

    /// <summary>The size of the names on ribbons, and how high a ribbon is and how far its ends reach out.</summary>
    const int Px = 12;
    public const int RibbonH = 17, RibbonEnd = 13;
    static readonly Color[] Silk = Steps(0x2E0A0E, 0x64181A, 0x9C2C26, 0xC04A36, 0xE28064, 0xF6B898);
    static readonly Dictionary<string, Play.Print> Ribbons = new();

    /// <summary>How wide a ribbon with this name is, without the ends that hang out at both sides.</summary>
    public static int RibbonW(string text) => Lettering.Measure(text, Px) + 24;

    /// <summary>A ribbon with a name on it, its middle at cx. False if it can't be drawn (yet).</summary>
    public static bool DrawRibbon(SpriteBatch sb, int cx, int y, string text)
    {
        if (!Lettering.Knows(text) || text.Length == 0) return false;
        if (!Ribbons.TryGetValue(text, out var pic))
        {
            // (People's names come and go: not more of them than a shelf will hold.)
            if (Ribbons.Count > 60)
            {
                foreach (var old in Ribbons.Values) old.Dispose();
                Ribbons.Clear();
            }
            Ribbons[text] = pic = new Play.Print(() => Ribbon(text));
        }
        if (pic.Tex is not { } tex) return false;
        var at = new Vector2(cx - tex.Width / 2, y);
        sb.Draw(tex, at + new Vector2(1, 2), Color.Black * 0.22f);
        sb.Draw(tex, at, Color.White);
        return true;
    }

    /// <summary>Red silk with two gold threads in it, folded back at both ends, and a name written on it by hand.</summary>
    public static Canvas Ribbon(string text)
    {
        int tw = Lettering.Measure(text, Px), w = RibbonW(text), all = w + 2 * RibbonEnd;
        var c = new Canvas(all, RibbonH + 5);
        void Cloth(int x, int y, float tone) =>
            c.Set(x, y, Of(Silk, tone + (N.V(x / 7f, y / 1.1f, 1441) - 0.5f) * 0.07f + Dot(x, y) * 0.05f));
        float Fold(float x) => MathF.Sin(x / 8.3f + 1.2f * MathF.Sin(x / 23f)) * 0.045f;
        foreach (int side in new[] { -1, 1 })
        {
            // Its end: behind, a little lower, notched, and dark where the fold lies on it.
            for (int k = 0; k < RibbonEnd + 6; k++)
                for (int y = 0; y < RibbonH; y++)
                {
                    float cut = 5 - MathF.Abs(y - (RibbonH - 1) / 2f) * 5 / ((RibbonH - 1) / 2f);
                    if (k < cut) continue;
                    int x = side < 0 ? k : all - 1 - k;
                    bool rim = k < cut + 1 || y == 0 || y == RibbonH - 1;
                    if (rim) c.Set(x, y + 4, Line);
                    else if (y is 2 or RibbonH - 3) c.Set(x, y + 4, Of(Brass, 0.42f - 0.02f * k + (x % 3 == 0 ? -0.14f : 0)));
                    else Cloth(x, y + 4, 0.40f - 0.30f * MathF.Pow(k / (RibbonEnd + 5f), 2) + Fold(x * 1.6f));
                }
            // The fold between them.
            for (int k = 0; k < 6; k++)
                for (int y = 0; y < 5 - k * 5 / 6; y++)
                {
                    int x = side < 0 ? RibbonEnd + k : all - 1 - RibbonEnd - k;
                    if (RibbonH - 1 + y < c.H) c.Set(x, RibbonH - 1 + y, y == 0 || k == 0 ? Line : Of(Silk, 0.10f));
                }
        }
        for (int y = 0; y < RibbonH; y++)
            for (int x = RibbonEnd; x < all - RibbonEnd; x++)
            {
                int e = Math.Min(x - RibbonEnd, all - RibbonEnd - 1 - x);
                if (e == 0 || y == 0 || y == RibbonH - 1) { c.Set(x, y, Line); continue; }
                float v = y / (RibbonH - 1f), sheen = 0.13f * MathF.Exp(-MathF.Pow((v - 0.24f) / 0.20f, 2)) - 0.10f * v;
                float tone = 0.50f + sheen + Fold(x) - 0.22f * MathF.Exp(-e / 4f);
                if (y == 1) tone += 0.10f;
                if (y is 3 or RibbonH - 4) c.Set(x, y, Of(Brass, 0.62f + sheen + Fold(x) * 2 - 0.3f * MathF.Exp(-e / 4f) + (x % 3 == 0 ? -0.20f : 0)));
                else Cloth(x, y, tone);
            }
        // The gold threads make room for the name.
        var (letters, line) = Lettering.Paint(text, Px, Lettering.Cream);
        c.Blit(letters, all / 2 - tw / 2 - 4 - Lettering.Cream.Round, 13 - line);
        return c;
    }

    /// <summary>For a look at it: "--windows OUT.png" paints the sheet and some ribbons to a file.</summary>
    public static int Proof(string[] args)
    {
        var c = new Canvas(700, 700);
        c.Rect(0, 0, c.W, c.H, Hex(0x34423A));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        c.Blit(Sheet(), 2, 2);
        Console.WriteLine($"the sheet in {watch.ElapsedMilliseconds} ms");
        int x = 8, y = 548;
        foreach (string name in new[] { "Bruno's Seeds", "Marigold", "Selling to Hanne", "The Wandering Wagon", "New account", "Ysolde", "Eichenau Bakery" })
        {
            watch.Restart();
            var r = Ribbon(name);
            Console.WriteLine($"{name} in {watch.ElapsedMilliseconds} ms");
            if (x + r.W > c.W) (x, y) = (8, y + 30);
            c.Blit(r, x, y);
            x += r.W + 10;
        }
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "frames.png", c.W, c.H, c.Px);
        return 0;
    }
}
