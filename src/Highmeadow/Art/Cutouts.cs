using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;

namespace Highmeadow.Art;

/// <summary>
/// Paper cut-outs for the pop-up storybook: a little sprite made big, its steps smoothed into curves, rounded by a light
/// from one side, with a rim of cream paper left where it was cut out.
/// </summary>
public static class Cutouts
{
    static readonly Color Ink = ColorX.Hex(0x2A1712);

    /// <summary>Twice the size, with the corners between two colours rounded instead of doubled.</summary>
    public static Canvas Double(Canvas c)
    {
        var o = new Canvas(c.W * 2, c.H * 2);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                Color p = c.Get(x, y), up = c.Get(x, y - 1), right = c.Get(x + 1, y), left = c.Get(x - 1, y), down = c.Get(x, y + 1);
                Color a = p, b = p, d = p, e = p;
                if (left == up && left != down && up != right) a = up;
                if (up == right && up != left && right != down) b = right;
                if (down == left && down != right && left != up) d = left;
                if (right == down && right != up && down != left) e = down;
                o.Set(x * 2, y * 2, a);
                o.Set(x * 2 + 1, y * 2, b);
                o.Set(x * 2, y * 2 + 1, d);
                o.Set(x * 2 + 1, y * 2 + 1, e);
            }
        return o;
    }

    /// <summary>Three times the size, with rounded corners again.</summary>
    public static Canvas Triple(Canvas s)
    {
        var o = new Canvas(s.W * 3, s.H * 3);
        for (int y = 0; y < s.H; y++)
            for (int x = 0; x < s.W; x++)
            {
                Color a = s.Get(x - 1, y - 1), b = s.Get(x, y - 1), c = s.Get(x + 1, y - 1), d = s.Get(x - 1, y), e = s.Get(x, y), f = s.Get(x + 1, y), g = s.Get(x - 1, y + 1), h = s.Get(x, y + 1), i = s.Get(x + 1, y + 1);
                for (int q = 0; q < 9; q++) o.Set(x * 3 + q % 3, y * 3 + q / 3, e);
                if (b == h || d == f) continue;
                if (d == b) o.Set(x * 3, y * 3, d);
                if (d == b && e != c || b == f && e != a) o.Set(x * 3 + 1, y * 3, b);
                if (b == f) o.Set(x * 3 + 2, y * 3, f);
                if (d == b && e != g || d == h && e != a) o.Set(x * 3, y * 3 + 1, d);
                if (b == f && e != i || h == f && e != c) o.Set(x * 3 + 2, y * 3 + 1, f);
                if (d == h) o.Set(x * 3, y * 3 + 2, d);
                if (d == h && e != i || h == f && e != g) o.Set(x * 3 + 1, y * 3 + 2, h);
                if (h == f) o.Set(x * 3 + 2, y * 3 + 2, f);
            }
        return o;
    }

    /// <summary>The sizes a sprite can be made, in how many times its own.</summary>
    public static readonly int[] Sizes = { 1, 2, 3, 4, 6, 8, 9 };

    /// <summary>The biggest of those that still fits.</summary>
    public static int Fit(int w, int h, float most, float high) => Sizes.LastOrDefault(k => w * k <= most && h * k <= high, 1);

    static Canvas Grown(Canvas c, int times)
    {
        for (int k = times; k > 1;)
        {
            if (k % 3 == 0) { c = Triple(c); k /= 3; }
            else { c = Double(c); k /= 2; }
        }
        return c;
    }

    /// <summary>How far each pixel lies inside the shape, up to a few pixels.</summary>
    static float[] Depths(Canvas c, int most)
    {
        var d = new float[c.W * c.H];
        for (int i = 0; i < d.Length; i++) d[i] = c.Px[i].A > 0 ? most : 0;
        const float diag = 1.41f;
        float At(int x, int y) => c.In(x, y) ? d[y * c.W + x] : 0;
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (d[y * c.W + x] > 0) d[y * c.W + x] = MathF.Min(d[y * c.W + x], MathF.Min(MathF.Min(At(x - 1, y), At(x, y - 1)) + 1, MathF.Min(At(x - 1, y - 1), At(x + 1, y - 1)) + diag));
        for (int y = c.H - 1; y >= 0; y--)
            for (int x = c.W - 1; x >= 0; x--)
                if (d[y * c.W + x] > 0) d[y * c.W + x] = MathF.Min(d[y * c.W + x], MathF.Min(MathF.Min(At(x + 1, y), At(x, y + 1)) + 1, MathF.Min(At(x + 1, y + 1), At(x - 1, y + 1)) + diag));
        return d;
    }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    /// <summary>
    /// The cut-out of a sprite painted without an outline: this many times as big (one of <see cref="Sizes"/>), with this
    /// many pixels of paper round it (the picture grows by a pixel of the sprite's and by that rim on every side). light is
    /// the light's side: -1 left, 1 right; warm tints it.
    /// </summary>
    public static Canvas Of(Canvas sprite, int times, int rim, float light = -1, uint warm = 0xFFE0A8, uint cool = 0x3A2C5C)
    {
        var small = new Canvas(sprite.W + 2, sprite.H + 2);
        small.Blit(sprite, 1, 1);
        small.Outline(Ink);
        var big = Grown(small, times);
        int k = times, w = big.W + rim * 2, h = big.H + rim * 2;
        // Rounded by the light: what turns towards it is warmer and brighter, what turns away cooler and darker.
        var depth = Depths(big, 5 * k / 2 + 2);
        Vector3 lit = ColorX.Hex(warm).ToVector3(), dim = ColorX.Hex(cool).ToVector3();
        var o = new Canvas(w, h);
        for (int y = 0; y < big.H; y++)
            for (int x = 0; x < big.W; x++)
            {
                var p = big.Get(x, y);
                if (p.A == 0) continue;
                float D(int xx, int yy) => big.In(xx, yy) ? depth[yy * big.W + xx] : 0;
                int r = Math.Max(1, k / 2);
                float gx = (D(x - r, y) - D(x + r, y)) / (2f * r), gy = (D(x, y - r) - D(x, y + r)) / (2f * r);
                // (Depth grows away from the edge: at an edge that faces the light it grows away from the light.)
                float turn = (gx * light - gy) * 0.62f;
                // In a few steps, dithered, like everything the game paints.
                float dot = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
                float step = MathF.Floor(Math.Clamp(turn, -1, 1) * 4 + dot) / 4;
                var c = p.ToVector3();
                c = step > 0 ? Vector3.Lerp(c, Vector3.Min(Vector3.One, c * 1.25f + lit * 0.10f), step) : Vector3.Lerp(c, c * 0.62f + dim * 0.10f, -step);
                o.Set(x + rim, y + rim, new Color(c));
            }
        if (rim <= 0) return o;
        // The paper round it, a little uneven as scissors leave it, its lower edge in shadow.
        var cut = new Canvas(w, h);
        Color paper = ColorX.Hex(0xFBF1D8), under = ColorX.Hex(0xCDB48A);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (o.Has(x, y)) { cut.Set(x, y, o.Get(x, y)); continue; }
                float reach = rim - 0.4f + (N.V(x / 9f, y / 9f, 3) - 0.5f) * 1.2f, best = 99;
                for (int dy = -rim; dy <= rim && best > 1; dy++)
                    for (int dx = -rim; dx <= rim; dx++)
                        if (o.Has(x + dx, y + dy)) best = MathF.Min(best, MathF.Sqrt(dx * dx + dy * dy));
                if (best > reach) continue;
                cut.Set(x, y, best > reach - 1.1f && Lower(o, x, y, rim) ? under : paper);
            }
        return cut;
    }

    /// <summary>Whether a rim pixel lies below what it was cut round.</summary>
    static bool Lower(Canvas o, int x, int y, int rim)
    {
        for (int dy = 1; dy <= rim; dy++) if (o.Has(x, y + dy)) return false;
        for (int dy = 1; dy <= rim; dy++) if (o.Has(x, y - dy)) return true;
        return false;
    }
}

/// <summary>Highmeadow --cutouts OUT.png: some cut-outs side by side, to look at while working on them.</summary>
public static class CutoutProof
{
    public static int Run(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "cutouts.png";
        Sprites.KnowBosses();
        var all = new List<Canvas>();
        var farmer = Sprites.PaintFarmerSheet(new Core.Appearance());
        var one = new Canvas(Sprites.FarmerW, Sprites.FarmerH);
        var src = Sprites.FarmerFrame(3, 0);
        for (int y = 0; y < one.H; y++) for (int x = 0; x < one.W; x++) one.Set(x, y, farmer.Get(src.X + x, src.Y + y));
        all.Add(Cutouts.Of(one, 4, 4));
        Canvas Part(Canvas c, int x0, int y0, int w, int h) { var q = new Canvas(w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) q.Set(x, y, c.Get(x0 + x, y0 + y)); return q; }
        for (int i = 0; i < 3; i++)
        {
            var look = i == 0 ? new Core.Appearance() : Core.Appearance.Random(new Random(3 + i));
            var bust = Sprites.PaintBust(new BustLook("farmer", look, BustScene.Adventurer), Core.Mood.Cross);
            all.Add(Cutouts.Of(Part(bust, 0, 0, Sprites.BustW, Sprites.BustH), 4, 4));
        }
        foreach (var k in new[] { Core.MonsterKind.Yeti, Core.MonsterKind.ClockworkKnight, Core.MonsterKind.CrystalBasilisk, Core.MonsterKind.WraithLord })
            all.Add(Cutouts.Of(Sprites.BossFrame(k, 1).Picture, 4, 4, 1));
        int w = all.Take(4).Sum(c => c.W + 8), w2 = all.Skip(4).Sum(c => c.W + 8), h1 = all.Take(4).Max(c => c.H), h2 = all.Skip(4).Max(c => c.H);
        var o = new Canvas(Math.Max(w, w2), h1 + h2 + 12);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = ColorX.Hex(0x5A7A66);
        int at = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (i == 4) at = 0;
            var c = all[i];
            for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) if (c.Has(x, y)) o.Set(at + x, (i < 4 ? h1 - c.H : h1 + 12 + h2 - c.H) + y, c.Get(x, y));
            at += c.W + 8;
        }
        Proof.Save(path, o.W, o.H, o.Px);
        return 0;
    }
}
