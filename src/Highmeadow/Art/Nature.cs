using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public static Sprite[][] Pine = null!;    // [season][variant] 32x48
    public static Sprite[][] Birch = null!;   // [season][variant] 32x48
    public static Sprite[][] BirchLook = null!; // [TreeLook][variant]: buds, blossom, bare (index 0 unused)
    public static Sprite[] SnowPatch = null!;   // melting snow on grass, [variant] 16x16
    public static Sprite[] LeafLitter = null!;  // fallen leaves on grass, [variant] 16x16
    public static Sprite[] SnowPile = null!;    // a winter drift to scoop snowballs from, [variant] 16x16
    public static Sprite[] SnowFringe = null!;  // a snowfield's ragged edge reaching into the next tile: [up, down, left, right]
    public static Sprite[] Stump = null!;     // [pine, birch] 16x16
    public static Sprite[][] Rock = null!;    // [season][variant] 16x16
    public static Sprite[] Boulder = null!;   // [season] 24x22
    public static Sprite[][] Weed = null!;    // [season][variant]
    public static Sprite[] Twig = null!;      // [variant]
    public static Sprite[][] Flower = null!;  // [season][variant]
    public static Sprite[] Fence = null!;     // [season]
    public static Sprite[][] FenceJoin = null!; // [season][join mask: 1 north, 2 east, 4 south, 8 west]
    public static Sprite[] Lantern = null!;   // [season] 16x32
    public static Sprite[][] Bush = null!;    // [season][variant]
    public static Sprite[] Bench = null!;     // [season] 32x16
    public static Sprite[] Lilypad = null!;   // [variant]

    static readonly Color TrunkDark = Hex(0x3E2716), Trunk = Hex(0x5A3B24), TrunkLight = Hex(0x7A5233);

    static void BuildNature()
    {
        Pine = new Sprite[4][];
        Birch = new Sprite[4][];
        Rock = new Sprite[4][];
        Boulder = new Sprite[4];
        Weed = new Sprite[4][];
        Flower = new Sprite[4][];
        Fence = new Sprite[4];
        FenceJoin = new Sprite[4][];
        Lantern = new Sprite[4];
        Bush = new Sprite[4][];
        Bench = new Sprite[4];
        for (int s = 0; s < 4; s++)
        {
            Pine[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakePine(s, v), $"pine{s}{v}")).ToArray();
            Birch[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeBirch(s, v), $"birch{s}{v}")).ToArray();
            Rock[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeRock(s, v), $"rock{s}{v}")).ToArray();
            Boulder[s] = Whole(() => MakeBoulder(s), $"boulder{s}");
            Weed[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeWeed(s, v), $"weed{s}{v}")).ToArray();
            Flower[s] = Enumerable.Range(0, 8).Select(v => Bake(v < 4 ? MakeFlower(s, v) : MakeFlowerMore(s, v), $"flower{s}{v}")).ToArray();
            Fence[s] = Bake(MakeFence(s), $"fence{s}");
            FenceJoin[s] = Enumerable.Range(0, 16).Select(m => Bake(MakeFence(s, m), $"fence{s}_{m}")).ToArray();
            Lantern[s] = Whole(() => MakeLantern(s), $"lantern{s}");
            Bush[s] = Enumerable.Range(0, BushKinds).Select(v => Whole(() => MakeBush(s, v), $"bush{s}{v}")).ToArray();
            Bench[s] = Whole(() => MakeBench(s), $"bench{s}");
        }
        BirchLook = new Sprite[4][];
        for (int l = 1; l < 4; l++)
            BirchLook[l] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeBirch(l == 3 ? 2 : 0, v, (TreeLook)l), $"birchlook{l}{v}")).ToArray();
        SnowPatch = Enumerable.Range(0, 6).Select(v => Bake(MakeSnowPatch(v), $"snowpatch{v}")).ToArray();
        LeafLitter = Enumerable.Range(0, 4).Select(v => Bake(MakeLeafLitter(v), $"litter{v}")).ToArray();
        SnowFringe = Enumerable.Range(0, 4).Select(d => Bake(MakeSnowFringe(d), $"snowfringe{d}")).ToArray();
        SnowPile = Enumerable.Range(0, 2).Select(v => Bake(MakeSnowPile(v), $"snowpile{v}")).ToArray();
        Stump = new[] { Whole(() => MakeStump(false), "stump0"), Whole(() => MakeStump(true), "stump1") };
        Twig = new[] { Bake(MakeTwig(0), "twig0"), Bake(MakeTwig(1), "twig1") };
        Lilypad = Enumerable.Range(0, 3).Select(v => Bake(MakeLilypad(v), $"lily{v}")).ToArray();
    }

    /// <summary>Adds snow on every painted pixel that has open sky above it.</summary>
    static void SnowCap(Canvas c, int minY = 0, float drip = 0.5f, int seed = 0)
    {
        var top = new List<(int, int)>();
        for (int y = minY == 0 ? c.Y0 : minY; y < c.Y1; y++)
            for (int x = c.X0; x < c.X1; x++)
                if (c.Has(x, y) && !c.Has(x, y - 1)) top.Add((x, y));
        foreach (var (x, y) in top)
        {
            c.Set(x, y, Snow);
            if (H(x, y, seed + 77) < drip) c.Tint(x, y + 1, SnowShade);
        }
    }

    static Canvas MakePine(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(32, 48);

        // Trunk with a little root flare.
        c.Rect(14, 38, 4, 9, Trunk);
        c.VLine(14, 38, 46, TrunkLight);
        c.VLine(17, 38, 46, TrunkDark);
        c.Set(13, 46, Trunk);
        c.Set(18, 46, TrunkDark);

        int j = v - 1;
        var tiers = new (int Top, int Bottom, int Half)[]
        {
            (22, 41, 14 + (v == 2 ? -1 : 0)),
            (14, 32, 11 + j),
            (7, 23, 8),
            (1, 14, 5),
        };

        for (int t = 0; t < tiers.Length; t++)
        {
            var (top, bottom, half) = tiers[t];
            for (int y = top; y <= bottom; y++)
            {
                float k = (y - top) / (float)(bottom - top);
                int hw = (int)MathF.Round(1 + k * (half - 1));
                if ((y + v + t) % 3 == 0 && hw > 2) hw--;
                for (int x = 16 - hw; x <= 15 + hw; x++)
                {
                    float rel = (x - 15.5f) / (hw + 0.5f);
                    Color col = rel < -0.3f ? p.PineLight : rel > 0.4f ? p.PineDark : p.Pine;
                    float n = H(x, y, 1000 + v);
                    if (n < 0.08f) col = p.PineDark;
                    else if (n > 0.93f && rel < 0.2f) col = p.PineLight;
                    c.Set(x, y, col);
                }
            }
            // Ragged hanging needles along the bottom edge.
            for (int x = 16 - half + 1; x <= 15 + half - 1; x += 2)
                if (H(x, t, 1010 + v) > 0.35f) c.Set(x, bottom + 1, (x - 15.5f) < 0 ? p.Pine : p.PineDark);

            // Shadow cast onto the tier below.
            if (t > 0)
            {
                for (int x = 16 - half; x <= 15 + half; x++)
                    for (int dy = 2; dy <= 3; dy++)
                        c.Tint(x, bottom + dy, p.PineDark);
            }
        }

        if (s == 0)
        {
            // Fresh spring tips.
            for (int y = 0; y < 42; y++)
                for (int x = 0; x < 32; x++)
                    if (c.Has(x, y) && !c.Has(x, y - 1) && H(x, y, 1020) < 0.5f) c.Set(x, y, Hex(0x6DA867));
        }

        c.Outline(Hex(0x14291F));
        if (p.Snow) SnowCap(c, 0, 0.6f, 1030 + v);
        return c;
    }

    static Canvas MakeBirch(int s, int v, TreeLook look = TreeLook.Normal)
    {
        var p = Pal[s];
        var c = new Canvas(32, 48);
        Color bark = Hex(0xE8E4DA), barkLight = Hex(0xF6F3EC), barkShade = Hex(0xBDB6A8), mark = Hex(0x3A3530);

        bool bare = p.Snow || look is TreeLook.Buds or TreeLook.Bare;
        int trunkTop = bare ? 6 : 20;
        for (int y = trunkTop; y <= 46; y++)
        {
            bool thin = y < 18;
            c.Set(15, y, barkLight);
            c.Set(16, y, bark);
            if (!thin) c.Set(17, y, barkShade);
        }
        for (int y = trunkTop + 2; y <= 45; y += 1)
        {
            if (H(y, v, 1100) < 0.22f)
            {
                int mx = H(y, v, 1101) < 0.5f ? 15 : 16;
                c.Set(mx, y, mark);
                c.Set(mx + 1, y, mark);
            }
        }
        c.Set(14, 46, barkShade);
        c.Set(18, 46, barkShade);

        if (bare)
        {
            Color twig = Hex(0x8C7E72);
            var branches = new (int, int, int, int)[]
            {
                (16, 22, 8, 13), (16, 20, 24, 12), (16, 15, 10, 7), (16, 13, 22, 6), (15, 26, 10, 22), (17, 25, 23, 21),
            };
            foreach (var (x0, y0, x1, y1) in branches) c.Line(x0, y0, x1 + v - 1, y1, twig);
            c.Line(9, 13, 7, 10, twig);
            c.Line(23, 12, 26, 10, twig);
            c.Line(10, 7, 9, 4, twig);
            c.Line(22, 6, 24, 3, twig);
            c.Outline(Hex(0x3A302A));
            if (look == TreeLook.Buds) Sprinkle(c, 0, 30, 0.2f, 1150 + v, onOutline: true, Hex(0x9BD06A), Hex(0xC8E68A));
            else if (look == TreeLook.Bare) Sprinkle(c, 0, 30, 0.1f, 1160 + v, onOutline: true, Hex(0xD9822E), Hex(0xB0582A), Hex(0xF0B04A));
            else SnowCap(c, 0, 0.3f, 1110 + v);
            return c;
        }

        c.Line(17, 30, 21, 26, barkShade);

        var blobs = new (float X, float Y, float Rx, float Ry)[]
        {
            (16, 10, 7, 6), (10, 16, 6.5f, 5.5f), (22, 15, 6.5f, 5.5f), (12, 22, 6, 4.5f), (20, 22, 6, 4.5f), (16, 17, 7.5f, 6.5f),
        };
        foreach (var (bx, by, rx, ry) in blobs)
        {
            float jx = (H((int)bx, v, 1120) - 0.5f) * 2, jy = (H((int)by, v, 1121) - 0.5f) * 2;
            c.Ball(bx + jx, by + jy, rx, ry, p.LeafLight, p.Leaf, p.LeafDark, 0.3f, -0.25f);
        }
        // Leaf texture
        for (int y = 0; y < 30; y++)
            for (int x = 0; x < 32; x++)
            {
                if (!c.Has(x, y) || x is >= 15 and <= 17 && y > 24) continue;
                float n = H(x, y, 1130 + v);
                if (n < 0.07f) c.Set(x, y, p.LeafDark);
                else if (n > 0.94f) c.Set(x, y, p.LeafLight);
            }
        if (s == 2)
        {
            // A few leaves already on their way down.
            c.Set(7, 28, p.LeafLight);
            c.Set(25, 30, p.Leaf);
        }
        c.Outline(s == 2 ? Hex(0x5A2A14) : Hex(0x1E3A1A));
        // Catkins and little white flowers all over the fresh leaves.
        if (look == TreeLook.Blossom) Sprinkle(c, 0, 28, 0.13f, 1170 + v, onOutline: false, Hex(0xFFF8EC), Hex(0xF3E7A0), Hex(0xF7D8E0));
        return c;
    }

    /// <summary>
    /// Dots colour over a sprite: on the painted pixels (blossom on leaves), or on the outline
    /// (buds and the last leaves on bare twigs).
    /// </summary>
    static void Sprinkle(Canvas c, int minY, int maxY, float chance, int seed, bool onOutline, params Color[] colors)
    {
        var outline = c.W > 0 ? c.Get(0, 0) : Color.Transparent;
        for (int y = minY == 0 ? c.Y0 : minY; y < Math.Min(maxY, c.Y1); y++)
            for (int x = c.X0; x < c.X1; x++)
            {
                if (!c.Has(x, y)) continue;
                bool edge = !c.Has(x, y - 1) || !c.Has(x - 1, y) || !c.Has(x + 1, y);
                if (onOutline != edge) continue;
                float n = H(x, y, seed);
                if (n < chance) c.Set(x, y, colors[(int)(H(x, y, seed + 1) * colors.Length) % colors.Length]);
            }
    }

    /// <summary>
    /// Old snow lying on the grass, melting at the edges. Variants 0-1 are small patches, 2-5 big
    /// ones that cover most of the tile but leave ragged edges, so no square corners show.
    /// </summary>
    static Canvas MakeSnowPatch(int v)
    {
        var c = new Canvas(16, 16);
        bool big = v >= 2;
        int n = big ? 1 : 2 + v % 2;
        for (int i = 0; i < n; i++)
        {
            float cx = big ? 7.5f + (H(i, v, 1185) - 0.5f) * 2 : 3 + H(i, v, 1180) * 10;
            float cy = big ? 7.5f + (H(i, v, 1186) - 0.5f) * 2 : 4 + H(i, v, 1181) * 9;
            float rx = big ? 8.6f : 3 + H(i, v, 1182) * 3, ry = big ? 8.4f : 2 + H(i, v, 1183) * 2;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                    float ragged = (H(x, y, 1184 + v) - 0.5f) * (big ? 0.5f : 0.6f) + (big ? MathF.Sin(x * 1.7f + y * 0.9f + v) * 0.12f : 0);
                    if (d > 1 + ragged) continue;
                    c.Set(x, y, d > 0.78f ? SnowShade : y < cy - ry * 0.3f ? Snow : Hex(0xE6EEF6));
                }
        }
        // Grass poking through.
        if (big)
            for (int k = 0; k < 3; k++)
            {
                int x = 3 + (int)(H(k, v, 1187) * 10), y = 4 + (int)(H(k, v, 1188) * 9);
                c.Set(x, y, Hex(0x7DBD55));
                c.Set(x, y - 1, Hex(0xA3D46E));
            }
        return c;
    }

    /// <summary>
    /// The edge of a snowfield spilling a few ragged pixels into the grass next to it, so melting
    /// snow has soft, uneven borders instead of tile corners. d: the side the snow is on.
    /// </summary>
    static Canvas MakeSnowFringe(int d)
    {
        var c = new Canvas(16, 16);
        for (int i = 0; i < 16; i++)
        {
            int depth = 1 + (int)(MathF.Sin(i * 0.9f + d) * 1.5f + 1.5f + H(i, d, 1195) * 2.2f);
            for (int k = 0; k < depth; k++)
            {
                var col = k == depth - 1 ? SnowShade : Snow;
                switch (d)
                {
                    case 0: c.Set(i, k, col); break;
                    case 1: c.Set(i, 15 - k, col); break;
                    case 2: c.Set(k, i, col); break;
                    default: c.Set(15 - k, i, col); break;
                }
            }
        }
        return c;
    }

    /// <summary>A soft heap of drifted snow with a blue shadow.</summary>
    static Canvas MakeSnowPile(int v)
    {
        var c = new Canvas(16, 16);
        c.Ball(8, 11.5f, 6.5f, 3.6f, Snow, Hex(0xE6EEF6), SnowShade, 0.3f, -0.5f);
        c.Ball(v == 0 ? 6 : 10, 9.5f, 3.6f, 2.8f, Snow, Hex(0xEEF3F9), SnowShade, 0.3f, -0.5f);
        c.Set(v == 0 ? 5 : 9, 8, Hex(0xFFFFFF));
        c.Outline(Hex(0x8FA4BE));
        return c;
    }

    /// <summary>A few fallen leaves: orange, red and brown.</summary>
    static Canvas MakeLeafLitter(int v)
    {
        var c = new Canvas(16, 16);
        Color[] cols = { Hex(0xD9822E), Hex(0xB0582A), Hex(0xF0B04A), Hex(0x8A4A26) };
        int n = 4 + v;
        for (int i = 0; i < n; i++)
        {
            int x = 1 + (int)(H(i, v, 1190) * 13), y = 1 + (int)(H(i, v, 1191) * 13);
            var col = cols[(int)(H(i, v, 1192) * cols.Length) % cols.Length];
            c.Set(x, y, col);
            c.Set(x + 1, y, col);
            if (H(i, v, 1193) < 0.5f) c.Set(x, y + 1, Hex(0x6B3A1E));
        }
        return c;
    }

    static Canvas MakeStump(bool birch)
    {
        var c = new Canvas(16, 16);
        Color side = birch ? Hex(0xE2DDD2) : Trunk, sideDark = birch ? Hex(0xB5AE9F) : TrunkDark;
        c.Rect(3, 8, 10, 6, side);
        c.VLine(3, 8, 13, birch ? Hex(0xF6F3EC) : TrunkLight);
        c.VLine(12, 8, 13, sideDark);
        if (birch)
        {
            c.Set(5, 10, Hex(0x3A3530));
            c.Set(6, 10, Hex(0x3A3530));
            c.Set(9, 12, Hex(0x3A3530));
        }
        c.Set(2, 13, side);
        c.Set(13, 13, sideDark);
        c.Ellipse(8, 8, 5, 2.6f, Hex(0xC9A274));
        c.Ellipse(8, 8, 3, 1.4f, Hex(0xB08A5E));
        c.Set(8, 8, Hex(0x9B7652));
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeRock(int s, int v)
    {
        var c = new Canvas(16, 16);
        float rx = 5.2f + v * 0.6f, ry = 4f + (v == 2 ? -0.6f : 0.2f);
        c.Ball(8, 10.5f, rx, ry, StoneLight, Stone, StoneDark);
        c.Set(6, 8, StoneHi);
        c.Set(7, 8, StoneHi);
        c.Set(5, 9, StoneHi);
        if (v != 1)
        {
            c.Set(9, 10, StoneDark);
            c.Set(10, 11, StoneDark);
        }
        if (s is 0 or 1)
        {
            c.Set(10, 8, Hex(0x6E9A4A));
            c.Set(11, 8, Hex(0x6E9A4A));
        }
        c.Outline(Hex(0x3A3B46));
        if (Pal[s].Snow) SnowCap(c, 0, 0.5f, 1200 + v);
        return c;
    }

    static Canvas MakeBoulder(int s)
    {
        var c = new Canvas(24, 22);
        c.Ball(12, 14, 10.5f, 7, StoneLight, Stone, StoneDark);
        c.Ball(8, 10, 6, 5.5f, StoneLight, Stone, StoneDark);
        c.Ball(15, 9.5f, 6, 5, StoneLight, Stone, StoneDark);
        c.Line(12, 9, 13, 14, StoneDark);
        c.Line(13, 14, 11, 18, StoneDark);
        c.Set(6, 7, StoneHi);
        c.Set(7, 6, StoneHi);
        c.Set(14, 6, StoneHi);
        c.Set(13, 7, StoneHi);
        if (s is 0 or 1)
        {
            for (int x = 6; x < 18; x++)
                if (H(x, 0, 1300) < 0.4f) c.Tint(x, 6 + (int)(H(x, 1, 1301) * 2), Hex(0x6E9A4A));
        }
        c.Outline(Hex(0x3A3B46));
        if (Pal[s].Snow) SnowCap(c, 0, 0.6f, 1310);
        return c;
    }

    static Canvas MakeWeed(int s, int v)
    {
        var c = new Canvas(16, 16);
        Color dark, mid, light;
        switch (s)
        {
            case 2: dark = Hex(0x6E5E2E); mid = Hex(0x8F7C3C); light = Hex(0xB09A52); break;
            case 3: dark = Hex(0x7A6A58); mid = Hex(0x8C7B66); light = Hex(0xA69580); break;
            default: dark = Hex(0x3C7431); mid = Hex(0x55933F); light = Hex(0x78B556); break;
        }
        int blades = 5 + v;
        for (int b = 0; b < blades; b++)
        {
            float a = -MathHelper.PiOver2 + (b - (blades - 1) / 2f) * 0.42f + (H(b, v, 1400) - 0.5f) * 0.3f;
            float len = 5 + H(b, v, 1401) * 4;
            int tx = (int)MathF.Round(8 + MathF.Cos(a) * len), ty = (int)MathF.Round(14 + MathF.Sin(a) * len);
            c.Line(8, 14, tx, ty, b % 2 == 0 ? mid : light);
            c.Set(tx, ty, light);
        }
        c.Set(7, 14, dark);
        c.Set(8, 14, dark);
        c.Set(9, 14, dark);
        if (v == 1 && s is 0 or 1)
        {
            c.Rect(10, 5, 2, 2, Hex(0xF2D14B));
            c.Set(11, 5, Hex(0xFFF0A0));
        }
        c.Outline(s == 3 ? Hex(0x4A3E34) : Hex(0x24421C));
        if (Pal[s].Snow) SnowCap(c, 0, 0.2f, 1410 + v);
        return c;
    }

    static Canvas MakeTwig(int v)
    {
        var c = new Canvas(16, 16);
        if (v == 0)
        {
            c.Line(3, 12, 12, 8, Wood, 2);
            c.Line(3, 12, 12, 8, WoodLight);
            c.Line(8, 10, 10, 6, Wood);
        }
        else
        {
            c.Line(2, 10, 13, 11, Wood, 2);
            c.Line(2, 10, 13, 11, WoodLight);
            c.Line(6, 10, 5, 7, Wood);
            c.Line(10, 11, 12, 8, Wood);
        }
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeFlower(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        Color stem = s == 2 ? Hex(0x6E7434) : Hex(0x3F7A33);
        if (p.Snow)
        {
            c.Ball(8, 12, 5, 3, Snow, Hex(0xE2EAF3), SnowShade);
            c.Line(8, 9, 7, 5, Hex(0x8C7B66));
            c.Line(7, 5, 6, 4, Hex(0x8C7B66));
            c.Outline(Hex(0x9AA9BF));
            return c;
        }
        var heads = v switch
        {
            0 => new[] { (5, 7), (9, 5), (12, 9) },
            1 => new[] { (6, 6), (10, 8) },
            2 => new[] { (4, 9), (8, 5), (11, 7), (8, 10) },
            _ => new[] { (7, 6), (11, 5), (5, 10) },
        };
        var color = p.Flowers[v % 4];
        foreach (var (hx, hy) in heads) c.Line(hx, hy, 8, 14, stem);
        c.Set(6, 12, Hex(0x5A9A40));
        c.Set(10, 12, Hex(0x5A9A40));
        foreach (var (hx, hy) in heads)
        {
            c.Set(hx - 1, hy, color);
            c.Set(hx + 1, hy, color);
            c.Set(hx, hy - 1, color);
            c.Set(hx, hy + 1, color.Mul(0.8f));
            c.Set(hx, hy, color == Hex(0xF7F4EA) || v == 2 ? Hex(0xF2C14E) : color.Mul(1.2f));
        }
        return c;
    }

    /// <summary>
    /// A fence post with rails out to the neighbours it joins: two rails left and right, and a plank running
    /// up or down the screen to a fence above or below, so a fence can turn corners and run any way.
    /// Mask 10 (east and west) is the plain straight fence.
    /// </summary>
    static Canvas MakeFence(int s, int mask)
    {
        var c = new Canvas(16, 16);
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, so = (mask & 4) != 0, wst = (mask & 8) != 0;
        // Rails along the screen: from the post out to each side that joins.
        int l = wst ? 0 : 6, r = e ? 15 : 8;
        if (wst || e)
        {
            c.HLine(l, r, 5, WoodLight);
            c.HLine(l, r, 6, Wood);
            c.HLine(l, r, 10, WoodLight);
            c.HLine(l, r, 11, Wood);
        }
        // Planks up and down the screen, to a post in the row above or below.
        if (n)
        {
            c.Rect(6, 0, 3, 4, Wood);
            c.VLine(6, 0, 3, WoodLight);
            c.VLine(8, 0, 3, WoodDark);
        }
        if (so)
        {
            c.Rect(6, 13, 3, 3, Wood);
            c.VLine(6, 13, 15, WoodLight);
            c.VLine(8, 13, 15, WoodDark);
            c.HLine(6, 8, 14, WoodDark);
        }
        // Post
        c.Rect(6, 3, 3, 12, Wood);
        c.VLine(6, 3, 14, WoodHi);
        c.VLine(8, 3, 14, WoodDark);
        c.Set(7, 2, WoodLight);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            if (wst || e) c.HLine(l, r, 4, Snow);
            c.HLine(6, 8, 1, Snow);
            c.Set(7, 0, Snow);
        }
        return c;
    }

    static Canvas MakeFence(int s)
    {
        var c = new Canvas(16, 16);
        // Rails
        c.HLine(0, 15, 5, WoodLight);
        c.HLine(0, 15, 6, Wood);
        c.HLine(0, 15, 10, WoodLight);
        c.HLine(0, 15, 11, Wood);
        // Post
        c.Rect(6, 3, 3, 12, Wood);
        c.VLine(6, 3, 14, WoodHi);
        c.VLine(8, 3, 14, WoodDark);
        c.Set(7, 2, WoodLight);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(0, 15, 4, Snow);
            c.HLine(6, 8, 1, Snow);
            c.Set(7, 0, Snow);
        }
        return c;
    }

    static Canvas MakeLantern(int s)
    {
        var c = new Canvas(16, 32);
        Color iron = Hex(0x3D3A3A), ironLight = Hex(0x5C5858);
        c.Rect(7, 12, 2, 17, iron);
        c.VLine(7, 12, 28, ironLight);
        c.Rect(5, 28, 6, 3, StoneDark);
        c.HLine(5, 10, 28, Stone);
        // Lamp box
        c.Rect(4, 4, 8, 9, iron);
        c.Rect(5, 5, 6, 7, Hex(0xF7D57A));
        c.Rect(5, 5, 2, 3, Hex(0xFFF1C2));
        c.VLine(7, 5, 11, iron);
        c.VLine(8, 5, 11, iron);
        // Roof
        c.Poly(iron, new Vector2(3, 4.5f), new Vector2(8, 0), new Vector2(13, 4.5f));
        c.Set(7, 0, ironLight);
        c.Outline(Outline);
        if (Pal[s].Snow) SnowCap(c, 0, 0.2f, 1500);
        return c;
    }

    /// <summary>
    /// Kinds of bush: two plain green ones, then lilac, white-flowered, holly (dark, with red berries even in
    /// the snow), and a golden one.
    /// </summary>
    public const int BushKinds = 6;

    static Canvas MakeBush(int s, int v)
    {
        var c = new Canvas(16, 16);
        var p = Pal[s];
        if (v >= 2) return MakeFancyBush(c, s, v);
        if (p.Snow)
        {
            c.Ball(8, 10, 7, 5.5f, Snow, Hex(0xE2EAF3), SnowShade);
            c.Line(4, 7, 3, 4, Hex(0x6B5444));
            c.Line(11, 6, 13, 3, Hex(0x6B5444));
            c.Outline(Hex(0x8D9BB3));
            return c;
        }
        Color dark, mid, light;
        if (s == 2)
        {
            dark = Hex(0x8A3524);
            mid = Hex(0xB54E33);
            light = Hex(0xD9774A);
        }
        else
        {
            dark = Hex(0x2F6A2C);
            mid = Hex(0x438A3A);
            light = Hex(0x62A84C);
        }
        c.Ball(8, 10, 7, 5.5f, light, mid, dark);
        c.Ball(5, 9, 3.5f, 3, light, mid, dark);
        c.Ball(11, 8.5f, 3.5f, 3, light, mid, dark);
        for (int i = 0; i < 10; i++)
        {
            int x = 2 + (int)(H(i, v, 1600) * 12), y = 5 + (int)(H(i, v, 1601) * 9);
            c.Tint(x, y, H(i, v, 1602) < 0.5f ? dark : light);
        }
        if (s == 1)
        {
            foreach (var (bx, by) in new[] { (5, 9), (9, 7), (11, 11), (7, 12) })
            {
                c.Set(bx + v, by, Hex(0xD93B3B));
                c.Set(bx + v, by - 1, Hex(0xF27A6E));
            }
        }
        if (s == 0)
        {
            foreach (var (bx, by) in new[] { (6, 7), (10, 9), (8, 12) })
                c.Set(bx + v, by, Hex(0xFBF3F6));
        }
        c.Outline(Hex(0x1C3A1A));
        return c;
    }

    static Canvas MakeFancyBush(Canvas c, int s, int v)
    {
        bool snow = Pal[s].Snow, fall = s == 2;
        (Color D, Color M, Color L) leaf = v switch
        {
            4 => (Hex(0x1E4A2A), Hex(0x2C6236), Hex(0x3E7C44)),                                 // holly: dark and glossy
            5 => fall ? (Hex(0x9A5A1A), Hex(0xC88A2A), Hex(0xEABA4A)) : (Hex(0x6A8A22), Hex(0x96B83A), Hex(0xC6DA5E)),   // golden
            _ => fall ? (Hex(0x7A4A2A), Hex(0xA86A3A), Hex(0xC88E52)) : (Hex(0x2F6A2C), Hex(0x438A3A), Hex(0x62A84C)),
        };
        if (snow && v != 4)
        {
            c.Ball(8, 10, 7, 5.5f, Snow, Hex(0xE2EAF3), SnowShade);
            c.Line(4, 7, 3, 4, Hex(0x6B5444));
            c.Line(11, 6, 13, 3, Hex(0x6B5444));
            c.Outline(Hex(0x8D9BB3));
            return c;
        }
        // Lilac and the white one grow taller and more upright; holly and the golden one round.
        if (v is 2 or 3)
        {
            c.Ball(8, 9, 6, 6.5f, leaf.L, leaf.M, leaf.D);
            c.Ball(5, 11, 3.5f, 3.5f, leaf.L, leaf.M, leaf.D);
            c.Ball(11, 11, 3.5f, 3.5f, leaf.L, leaf.M, leaf.D);
        }
        else
        {
            c.Ball(8, 10, 7, 5.5f, leaf.L, leaf.M, leaf.D);
            c.Ball(4, 10, 3, 3, leaf.L, leaf.M, leaf.D);
            c.Ball(12, 9, 3, 3, leaf.L, leaf.M, leaf.D);
        }
        for (int i = 0; i < 12; i++)
        {
            int x = 2 + (int)(H(i, v, 1610) * 12), y = 4 + (int)(H(i, v, 1611) * 10);
            c.Tint(x, y, H(i, v, 1612) < 0.5f ? leaf.D : leaf.L);
        }
        if (s is 0 or 1 && v is 2 or 3)
        {
            // Clusters of flowers: lilac spikes, or white blossom.
            var (f1, f2) = v == 2 ? (Hex(0xB58AE8), Hex(0xD8B8F6)) : (Hex(0xF6F2E8), Hex(0xFFFFFF));
            foreach (var (fx, fy) in new[] { (5, 6), (9, 4), (12, 8), (7, 10), (4, 11), (10, 12) })
            {
                c.Set(fx, fy, f1);
                c.Set(fx, fy - 1, f2);
                c.Set(fx + 1, fy, f1);
            }
        }
        if (v == 4)
        {
            if (snow) c.Ball(8, 6, 6, 2.2f, Snow, Hex(0xE2EAF3), SnowShade);
            foreach (var (bx, by) in new[] { (5, 9), (9, 8), (11, 11), (7, 12), (12, 7) })
            {
                c.Set(bx, by, Hex(0xD92B2B));
                c.Set(bx, by - 1, Hex(0xF27A6E));
            }
        }
        c.Outline(v == 4 ? Hex(0x10261A) : fall ? Hex(0x3A2414) : Hex(0x1C3A1A));
        return c;
    }

    static Canvas MakeBench(int s)
    {
        var c = new Canvas(32, 16);
        // Legs and back posts
        c.Rect(4, 2, 2, 13, WoodDark);
        c.Rect(26, 2, 2, 13, WoodDark);
        // Backrest
        c.Rect(2, 3, 28, 2, WoodLight);
        c.HLine(2, 29, 4, Wood);
        c.Rect(2, 6, 28, 2, WoodLight);
        c.HLine(2, 29, 7, Wood);
        // Seat
        c.Rect(1, 9, 30, 3, WoodHi);
        c.HLine(1, 30, 11, Wood);
        c.HLine(1, 30, 12, WoodDark);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(2, 29, 2, Snow);
            c.HLine(1, 30, 8, Snow);
        }
        return c;
    }

    static Canvas MakeLilypad(int v)
    {
        var c = new Canvas(16, 16);
        c.Ball(8, 9, 5.5f, 3.6f, Hex(0x6DB85E), Hex(0x4E9A48), Hex(0x3A7A38));
        // Notch
        c.Set(9, 8, Color.Transparent);
        c.Set(10, 7, Color.Transparent);
        c.Set(11, 7, Color.Transparent);
        c.Set(10, 8, Color.Transparent);
        c.Set(9, 9, Hex(0x3A7A38));
        c.Outline(Hex(0x2C5E2E));
        if (v == 2)
        {
            c.Set(6, 7, Hex(0xF2A0C0));
            c.Set(5, 8, Hex(0xF2A0C0));
            c.Set(7, 8, Hex(0xF2A0C0));
            c.Set(6, 9, Hex(0xE07AA0));
            c.Set(6, 8, Hex(0xF2D14B));
        }
        return c;
    }
}
