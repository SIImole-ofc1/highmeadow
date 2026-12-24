using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The wilder plants of the valley, and the ore rocks of the quarry.</summary>
public static partial class Sprites
{
    public static Sprite[][] Oak = null!;          // [season][variant] 40x52
    public static Sprite[][] OakLook = null!;      // [TreeLook][variant]: buds, blossom, bare (index 0 unused)
    public static Sprite[][] Fern = null!;         // [season][variant] 16x16
    public static Sprite[][][] TallGrass = null!;  // [season][variant][sway frame] 16x20
    public static Sprite[] BerryBush = null!;    // [season], picked bare; with berries it is BerriesOn. 16x16
    public static Sprite[][] Reed = null!;         // [season][variant] 16x24
    public static Sprite[] Log = null!;            // [variant] 24x14
    public static Sprite[] Mushroom = null!;       // [variant] 16x16, variant 2 glows at night
    public static Sprite[][] TallFlower = null!;   // [season][variant] 16x28
    public static readonly Dictionary<string, Sprite[]> OreRock = new(); // [ore id][variant] 16x16

    static readonly Color[][] MoreFlowers =
    {
        new[] { Hex(0x9B7AD6), Hex(0xEFA3C8), Hex(0xFFFFFF), Hex(0x7FB6EB) },
        new[] { Hex(0xD8402F), Hex(0xF09A3A), Hex(0x7A4FB8), Hex(0xF5D142) },
        new[] { Hex(0x9A2F3A), Hex(0xD98B2E), Hex(0x7A5AA8), Hex(0xE3B23E) },
        new[] { Hex(0xFFFFFF), Hex(0xFFFFFF), Hex(0xFFFFFF), Hex(0xFFFFFF) },
    };

    static void BuildWilds()
    {
        Oak = new Sprite[4][];
        Fern = new Sprite[4][];
        TallGrass = new Sprite[4][][];
        BerryBush = new Sprite[4];
        Reed = new Sprite[4][];
        TallFlower = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            Oak[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeOak(s, v), $"oak{s}{v}")).ToArray();
            if (s == 0)
            {
                OakLook = new Sprite[4][];
                for (int l = 1; l < 4; l++)
                    OakLook[l] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeOak(l == 3 ? 2 : 0, v, (TreeLook)l), $"oaklook{l}{v}")).ToArray();
            }
            Fern[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeFern(s, v), $"fern{s}{v}")).ToArray();
            TallGrass[s] = Enumerable.Range(0, 3)
                .Select(v => Enumerable.Range(0, 2).Select(f => Bake(MakeTallGrass(s, v, f), $"tallgrass{s}{v}{f}")).ToArray()).ToArray();
            BerryBush[s] = Whole(() => MakeBerryBush(s, null), $"berrybush{s}");
            Reed[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeReed(s, v), $"reed{s}{v}")).ToArray();
            TallFlower[s] = Enumerable.Range(0, 4).Select(v => Whole(() => MakeTallFlower(s, v), $"tallflower{s}{v}")).ToArray();
        }
        Log = new[] { Whole(() => MakeLog(0), "log0"), Whole(() => MakeLog(1), "log1") };
        Mushroom = Enumerable.Range(0, 3).Select(v => Bake(MakeMushroom(v), $"mushroom{v}")).ToArray();
        foreach (var ore in Core.ItemDb.Ores)
            OreRock[ore] = Enumerable.Range(0, 2).Select(v => Whole(() => MakeOreRock(ore, v), $"ore_{ore}{v}")).ToArray();
        BuildMoreTrees();
        BuildPuffs();
    }

    // ───────────────────────── Flowers 4..7 ─────────────────────────

    static Canvas MakeFlowerMore(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        if (p.Snow)
        {
            // Snowdrops poking through.
            foreach (var (x, y) in new[] { (5, 9), (9, 8), (11, 10) })
            {
                c.Line(x, y, x, 14, Hex(0x5E8A5A));
                c.Set(x, y, Snow);
                c.Set(x - 1, y + 1, Snow);
                c.Set(x + 1, y + 1, SnowShade);
            }
            c.Ball(8, 14, 5, 1.5f, Snow, Snow, SnowShade);
            return c;
        }
        var col = MoreFlowers[s][v - 4];
        Color stem = s == 2 ? Hex(0x6E7434) : Hex(0x3F7A33), leaf = Hex(0x5A9A40);
        switch (v)
        {
            case 4: // spikes, like lavender
                foreach (int x in new[] { 5, 8, 11 })
                {
                    int top = 4 + (x % 3);
                    c.Line(x, top + 4, x, 14, stem);
                    for (int y = top; y < top + 5; y++) c.Set(x + ((y & 1) == 0 ? 0 : (x > 8 ? -1 : 1) * 0), y, y % 2 == 0 ? col : col.Mul(0.8f));
                    c.Set(x - 1, top + 1, col.Mul(0.85f));
                    c.Set(x + 1, top + 3, col.Mul(0.85f));
                }
                break;
            case 5: // big round cup, like a poppy
                c.Line(8, 9, 7, 14, stem);
                c.Line(11, 11, 10, 14, stem);
                c.Set(5, 12, leaf);
                c.Set(9, 12, leaf);
                c.Ball(8, 7, 3, 2.5f, col.Mul(1.15f), col, col.Mul(0.7f));
                c.Set(8, 7, Hex(0x2B1D2E));
                c.Ball(11.5f, 10, 1.6f, 1.4f, col, col, col.Mul(0.75f));
                break;
            case 6: // bells hanging from an arch
                c.Line(4, 14, 6, 6, stem);
                c.Line(6, 6, 11, 5, stem);
                foreach (var (x, y) in new[] { (7, 7), (9, 7), (11, 6) })
                {
                    c.Set(x, y, col.Mul(1.1f));
                    c.Set(x - 1, y + 1, col);
                    c.Set(x, y + 1, col);
                    c.Set(x + 1, y + 1, col.Mul(0.75f));
                }
                c.Set(6, 12, leaf);
                break;
            default: // a cluster of daisies
                foreach (var (x, y) in new[] { (5, 8), (9, 6), (11, 10), (7, 11) })
                {
                    c.Line(x, y, 8, 14, stem);
                    c.Set(x - 1, y, col);
                    c.Set(x + 1, y, col);
                    c.Set(x, y - 1, col);
                    c.Set(x, y + 1, col.Mul(0.85f));
                    c.Set(x, y, Hex(0xF2C14E));
                }
                break;
        }
        return c;
    }

    // ───────────────────────── Trees ─────────────────────────

    static Canvas MakeOak(int s, int v, TreeLook look = TreeLook.Normal)
    {
        var p = Pal[s];
        var c = new Canvas(40, 52);
        Color bark = Hex(0x5E4430), barkLight = Hex(0x7E5E40), barkDark = Hex(0x3E2C1E);
        // Trunk with roots.
        for (int y = 26; y <= 50; y++)
        {
            int half = y > 46 ? 4 + (y - 46) : 3;
            for (int x = 20 - half; x <= 19 + half; x++)
            {
                var col = x <= 18 - half / 2 ? barkLight : x >= 20 + half / 2 ? barkDark : bark;
                if (H(x, y, 3000 + v) < 0.12f) col = barkDark;
                c.Set(x, y, col);
            }
        }
        // Branches into the canopy.
        c.Line(19, 30, 12, 22, bark, 2);
        c.Line(20, 30, 28, 21, bark, 2);

        if (p.Snow || look is TreeLook.Buds or TreeLook.Bare)
        {
            c.Line(12, 22, 8, 14, bark);
            c.Line(28, 21, 32, 13, bark);
            c.Line(19, 26, 19, 12, bark, 2);
            c.Line(19, 16, 24, 9, bark);
            c.Line(10, 18, 6, 16, barkLight);
            c.Line(8, 14, 5, 10, bark);
            c.Line(32, 13, 35, 9, bark);
            c.Line(24, 9, 27, 5, bark);
            c.Line(19, 12, 16, 5, bark);
            c.Outline(Outline);
            if (look == TreeLook.Buds) Sprinkle(c, 0, 28, 0.24f, 3040 + v, onOutline: true, Hex(0x9BD06A), Hex(0xC8E68A));
            else if (look == TreeLook.Bare) Sprinkle(c, 0, 28, 0.14f, 3050 + v, onOutline: true, Hex(0xD9822E), Hex(0xB0582A), Hex(0xF0B04A));
            else SnowCap(c, 0, 0.5f, 3010 + v);
            return c;
        }

        // A big lumpy canopy made of balls.
        var lumps = new List<(float X, float Y, float R)>
        {
            (20, 17, 13), (10, 21, 8.5f), (30, 20, 9), (14, 10, 8), (26, 10, 8.5f), (20, 6, 7),
        };
        if (v == 1) lumps.Add((33, 13, 6));
        if (v == 2) lumps.Add((7, 13, 6));
        Color dark = p.LeafDark, mid = p.Leaf, light = p.LeafLight;
        foreach (var (lx, ly, r) in lumps) c.Ball(lx, ly, r, r * 0.85f, light, mid, dark, 0.45f, -0.2f);
        // Leaf texture.
        for (int y = 0; y < 34; y++)
            for (int x = 0; x < 40; x++)
                if (c.Has(x, y) && y < 32 && H(x, y, 3020 + v) < 0.08f) c.Set(x, y, dark);
        if (s == 2)
            for (int i = 0; i < 10; i++)
                c.Set(6 + (int)(H(i, v, 3030) * 28), 6 + (int)(H(i, v, 3031) * 22), Hex(0xF0B04A));
        c.Outline(Outline);
        if (look == TreeLook.Blossom) Sprinkle(c, 0, 32, 0.16f, 3060 + v, onOutline: false, Hex(0xF4A6C0), Hex(0xFBD3E0), Hex(0xFFF3F6));
        return c;
    }

    // ───────────────────────── Ground plants ─────────────────────────

    static Canvas MakeFern(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        Color dark = s == 2 ? Hex(0x9A6A2E) : p.Snow ? Hex(0x5E7A5A) : Hex(0x2F6A3A);
        Color mid = s == 2 ? Hex(0xC08A3A) : p.Snow ? Hex(0x7A9A74) : Hex(0x4A8A48);
        int fronds = 4 + v;
        for (int f = 0; f < fronds; f++)
        {
            float a = MathHelper.Pi + (f + 0.5f) / fronds * MathHelper.Pi;
            float len = 6 + H(f, v, 3100) * 2;
            for (float t = 0; t < len; t += 0.5f)
            {
                float bend = t * t * 0.03f;
                int x = (int)MathF.Round(8 + MathF.Cos(a) * t), y = (int)MathF.Round(14 + MathF.Sin(a) * t * 0.8f + bend);
                c.Set(x, y, mid);
                if ((int)(t * 2) % 3 == 0)
                {
                    c.Set(x + (MathF.Cos(a) > 0 ? 0 : 0), y - 1, dark);
                    c.Set(x, y + 1, dark);
                }
            }
        }
        c.Outline(p.Snow ? Hex(0x4A5A4A) : Hex(0x1E3A22));
        if (p.Snow) SnowCap(c, 0, 0.3f, 3110 + v);
        return c;
    }

    static Canvas MakeTallGrass(int s, int v, int frame)
    {
        var p = Pal[s];
        var c = new Canvas(16, 20);
        Color dark = s == 2 ? Hex(0x8A7A3A) : p.Snow ? Hex(0x9AA8B8) : p.GrassDark;
        Color light = s == 2 ? Hex(0xC4AE5C) : p.Snow ? Hex(0xDCE6F1) : p.GrassLight;
        Color tip = s == 2 ? Hex(0xE0C878) : p.Snow ? Snow : p.GrassHi;
        int blades = 7 + v * 2;
        float sway = frame == 0 ? 0 : 1.2f;
        for (int b = 0; b < blades; b++)
        {
            float bx = 3 + H(b, v, 3200) * 10;
            float len = 9 + H(b, v, 3201) * 8;
            float lean = (H(b, v, 3202) - 0.5f) * 3 + sway;
            for (int t = 0; t < (int)len; t++)
            {
                float k = t / len;
                int x = (int)MathF.Round(bx + lean * k * k), y = 18 - t;
                c.Set(x, y, t > len - 3 ? tip : b % 2 == 0 ? light : dark);
            }
            if (s == 1 && v == 2 && b % 3 == 0) c.Set((int)MathF.Round(bx + lean), 18 - (int)len, Hex(0xE8D6A0)); // seed heads
        }
        return c;
    }

    static Canvas MakeBerryBush(int s, Core.BerryDef? berries)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        if (p.Snow)
        {
            c.Line(8, 14, 4, 6, Hex(0x6B5444));
            c.Line(8, 14, 12, 5, Hex(0x6B5444));
            c.Line(8, 14, 8, 4, Hex(0x85695A));
            c.Outline(Hex(0x4A3E34));
            SnowCap(c, 0, 0.6f, 3300);
            return c;
        }
        Color dark = s == 2 ? Hex(0x7A4A2A) : Hex(0x2E5E2E), mid = s == 2 ? Hex(0xA8642E) : Hex(0x3F7A3A), light = s == 2 ? Hex(0xC8843E) : Hex(0x5A9A48);
        c.Ball(8, 10, 6.5f, 5, light, mid, dark);
        c.Ball(5, 8, 3.5f, 3, light, mid, dark);
        c.Ball(11, 7.5f, 3.5f, 3, light, mid, dark);
        if (berries != null)
            foreach (var (x, y) in new[] { (4, 9), (7, 6), (10, 9), (12, 7), (6, 12), (9, 12), (3, 7), (13, 10) })
            {
                c.Set(x, y, Hex(berries.Mid));
                c.Set(x + 1, y, Hex(berries.Light));
                c.Set(x, y + 1, Hex(berries.Dark));
                c.Set(x + 1, y + 1, Hex(berries.Mid));
            }
        c.Outline(Hex(0x1E3A22));
        return c;
    }

    static Canvas MakeReed(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 24);
        Color stalk = s == 2 ? Hex(0xA08A4A) : p.Snow ? Hex(0xA89A80) : Hex(0x5E8A3E);
        Color stalkLight = s == 2 ? Hex(0xC4AE68) : p.Snow ? Hex(0xC8BCA4) : Hex(0x7EAA52);
        Color head = Hex(0x6E4A2E);
        int n = 4 + v;
        for (int i = 0; i < n; i++)
        {
            int x = 3 + (int)(H(i, v, 3400) * 10);
            int top = 4 + (int)(H(i, v, 3401) * 8);
            float lean = (H(i, v, 3402) - 0.5f) * 2;
            for (int y = top; y <= 22; y++) c.Set(x + (int)MathF.Round(lean * (22 - y) / 18f), y, i % 2 == 0 ? stalk : stalkLight);
            if (i % 2 == 0 && !p.Snow)
            {
                int hx = x + (int)MathF.Round(lean * (22 - top) / 18f);
                c.Rect(hx, top, 2, 4, head);
                c.Set(hx, top, head.Mul(1.3f));
            }
        }
        if (p.Snow) SnowCap(c, 0, 0.2f, 3410 + v);
        return c;
    }

    static Canvas MakeLog(int v)
    {
        var c = new Canvas(24, 14);
        Color bark = Hex(0x5E4430), barkLight = Hex(0x7E5E40), barkDark = Hex(0x3E2C1E), ring = Hex(0xC79058), ringDark = Hex(0xA8723F);
        for (int x = 2; x < 20; x++)
            for (int y = 4; y < 11; y++)
                c.Set(x, y, y == 4 || y == 5 ? barkLight : y >= 9 ? barkDark : H(x, y, 3500 + v) < 0.15f ? barkDark : bark);
        c.Ellipse(20, 7.5f, 3, 3.5f, ring);
        c.Set(20, 7, ringDark);
        c.Set(21, 8, ringDark);
        c.Set(19, 6, ringDark);
        if (v == 1)
        {
            c.Set(8, 3, Hex(0x4A8A48));
            c.Set(9, 3, Hex(0x5A9A48));
            c.Set(13, 4, Hex(0xC4463A));
            c.Set(13, 3, Hex(0xE86A5A));
        }
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeMushroom(int v)
    {
        var c = new Canvas(16, 16);
        Color stem = Hex(0xEDE3C8), stemShade = Hex(0xC9BC9C);
        (Color cap, Color capLight, Color capDark, bool spots) = v switch
        {
            0 => (Hex(0xC43A2E), Hex(0xE85A4A), Hex(0x8A2420), true),
            1 => (Hex(0x9A6A3E), Hex(0xBA8A56), Hex(0x6E4A2A), false),
            _ => (Hex(0x3E9AC8), Hex(0x8AE0F7), Hex(0x2A6A9A), true),
        };
        void Shroom(int x, int y, float r)
        {
            c.Rect(x - 1, y, 2, 14 - y + 1, stem);
            c.Set(x, y + 1, stemShade);
            c.Ball(x, y, r, r * 0.65f, capLight, cap, capDark);
            if (spots)
            {
                c.Set(x - 1, y - 1, Color.White);
                c.Set(x + 1, y, Hex(0xF4E8E0));
            }
        }
        Shroom(6, 9, 3.5f);
        Shroom(11, 11, 2.5f);
        if (v != 0) Shroom(9, 12, 1.6f);
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeTallFlower(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 28);
        Color stem = s == 2 ? Hex(0x6E7434) : Hex(0x3F7A33), leaf = Hex(0x5A9A40);
        if (p.Snow)
        {
            c.Line(8, 26, 7, 10, Hex(0x8C7B66));
            c.Line(7, 14, 4, 11, Hex(0x8C7B66));
            c.Line(8, 18, 11, 15, Hex(0x8C7B66));
            c.Ball(7, 9, 2, 1.5f, Snow, Snow, SnowShade);
            c.Outline(Hex(0x6A6A70));
            return c;
        }
        var col = v < 2 ? p.Flowers[(v + s) % 4] : MoreFlowers[s][(v + 1) % 4];
        switch (v)
        {
            case 0: // lupine: tall spikes of little flowers
            case 2:
                foreach (int x in new[] { 6, 10 })
                {
                    int top = x == 6 ? 4 : 8;
                    c.Line(x, top, x, 26, stem);
                    for (int y = top; y < top + 10; y++)
                    {
                        var shade = y % 3 == 0 ? col.Mul(0.75f) : col;
                        c.Set(x, y, shade);
                        if (y > top + 1) { c.Set(x - 1, y, y % 2 == 0 ? col : shade); c.Set(x + 1, y, shade.Mul(0.9f)); }
                    }
                }
                c.Set(5, 22, leaf); c.Set(4, 21, leaf); c.Set(11, 23, leaf); c.Set(12, 22, leaf);
                break;
            case 1: // foxglove: bells down one side
                c.Line(8, 3, 8, 26, stem);
                for (int i = 0; i < 6; i++)
                {
                    int y = 5 + i * 3;
                    c.Set(9, y, col.Mul(1.1f));
                    c.Set(9, y + 1, col);
                    c.Set(10, y + 1, col.Mul(0.8f));
                    c.Set(10, y + 2, col.Mul(0.7f));
                }
                c.Set(7, 20, leaf); c.Set(6, 21, leaf); c.Set(9, 23, leaf);
                break;
            default: // a big daisy on a tall stem, like a mountain aster
                c.Line(8, 8, 7, 26, stem);
                c.Line(7, 18, 4, 14, stem);
                for (int a = 0; a < 8; a++)
                {
                    float ang = a * MathHelper.TwoPi / 8;
                    c.Set(8 + (int)MathF.Round(MathF.Cos(ang) * 2.5f), 7 + (int)MathF.Round(MathF.Sin(ang) * 2.5f), col);
                    c.Set(8 + (int)MathF.Round(MathF.Cos(ang) * 1.5f), 7 + (int)MathF.Round(MathF.Sin(ang) * 1.5f), col.Mul(0.9f));
                }
                c.Set(8, 7, Hex(0xF2C14E));
                c.Set(4, 13, col);
                c.Set(3, 13, col.Mul(0.8f));
                c.Set(5, 21, leaf);
                break;
        }
        return c;
    }

    // ───────────────────────── Ore rocks ─────────────────────────

    static Canvas MakeOreRock(string ore, int v)
    {
        var c = new Canvas(16, 16);
        Color dark = Hex(0x4E4F5A), mid = Hex(0x6E707C), light = Hex(0x9294A0);
        c.Ball(8, 10, 6.5f + v * 0.3f, 4.8f, light, mid, dark);
        c.Ball(6, 8, 3.5f, 3, light, mid, dark);
        (Color a, Color b) = ore switch
        {
            "coal" => (Hex(0x1E1C22), Hex(0x3A3742)),
            "copper_ore" => (Hex(0xD9783A), Hex(0xF0A060)),
            "iron_ore" => (Hex(0xB8A898), Hex(0xE0D6CC)),
            "gold_ore" => (Hex(0xE8B830), Hex(0xFFE27A)),
            "crystal" => (Hex(0x5FC8F0), Hex(0xC8F4FF)),
            _ => (StoneOf(ore).M, StoneOf(ore).L),
        };
        if (ore == "mithril_ore")
        {
            // A pale seam that shimmers, running right across the rock.
            c.Line(3, 11, 13, 7, a, 2);
            c.Line(4, 10, 12, 7, b);
            c.Set(8, 8, Color.White);
            c.Set(11, 7, Color.White);
        }
        else if (ore == "diamond")
        {
            // Little white stones winking out of dark rock.
            foreach (var (x, y) in new[] { (5, 8), (10, 9), (8, 11), (11, 6) })
            {
                c.Set(x, y, b);
                c.Set(x + 1, y, a);
                c.Set(x, y - 1, Color.White);
            }
        }
        else if (ItemDb.Gems.Contains(ore) || ore == "obsidian")
        {
            // Gems grow out of the rock as stubby crystals in their own colour.
            var d = StoneOf(ore).D;
            c.Line(6, 10, 5, 4, a, 2);
            c.Line(10, 10, 11, 3, a, 2);
            c.Line(5, 4, 5, 8, b);
            c.Line(11, 4, 11, 8, b);
            c.Set(6, 9, d);
            c.Set(12, 9, d);
            c.Set(8, 9, a);
        }
        else if (ore == "crystal")
        {
            // Shards sticking out of the rock.
            c.Line(6, 9, 4, 2, a, 2);
            c.Line(9, 9, 10, 1, a, 2);
            c.Line(11, 10, 13, 5, a, 2);
            c.Line(4, 3, 5, 7, b);
            c.Line(10, 2, 10, 7, b);
            c.Set(12, 6, b);
        }
        else
        {
            foreach (var (x, y) in new[] { (5, 8), (9, 9), (11, 11), (6, 11), (10, 7), (7, 12) })
            {
                if (H(x, y, 3600 + v) < 0.25f) continue;
                c.Set(x, y, a);
                c.Set(x + 1, y, b);
                c.Set(x, y + 1, a.Mul(0.8f));
            }
        }
        c.Outline(Hex(0x2E2F38));
        return c;
    }
}
