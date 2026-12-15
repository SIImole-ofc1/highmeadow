using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The odds and ends round the villagers' cottages (woodpiles, a washing line, a water butt, a
/// bucket and a chopping block) and the road surfaces that change from place to place: cobbles
/// through the villages and flagstones over the high ground.
/// </summary>
public static partial class Sprites
{
    public static Sprite WoodPile = null!, WaterButt = null!, ChopBlock = null!, Bucket = null!, Sacks = null!;
    /// <summary>A washing line on two posts, its clothes in a few colourings, two frames of them flapping.</summary>
    public static Sprite[][] WashLine = null!;
    public static Sprite[][] RoadCobble = null!, RoadFlags = null!; // [season][variant]

    static void BuildYard()
    {
        WoodPile = Yard(MakeWoodPile(), "yard_woodpile");
        WaterButt = Yard(MakeWaterButt(), "yard_waterbutt");
        ChopBlock = Yard(MakeChopBlock(), "yard_chop");
        Bucket = Yard(MakeBucket(), "yard_bucket");
        Sacks = Yard(MakeSacks(), "yard_sacks");
        WashLine = new Sprite[3][];
        for (int k = 0; k < 3; k++)
            WashLine[k] = new[] { Yard(MakeWashLine(k, 0), $"yard_wash{k}0"), Yard(MakeWashLine(k, 1), $"yard_wash{k}1") };
        RoadCobble = new Sprite[4][];
        RoadFlags = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            RoadCobble[s] = new[] { Bake(MakeCobbles(s, 0), $"road_cobble{s}0"), Bake(MakeCobbles(s, 1), $"road_cobble{s}1") };
            RoadFlags[s] = new[] { Bake(MakeFlags(s, 0), $"road_flags{s}0"), Bake(MakeFlags(s, 1), $"road_flags{s}1") };
        }
    }

    static Sprite Yard(Canvas c, string name)
    {
        c.Outline(Outline);
        return Bake(c, name);
    }

    /// <summary>Split logs stacked against the wall, their cut ends showing rings.</summary>
    static Canvas MakeWoodPile()
    {
        var c = new Canvas(20, 14);
        // Three rows, each log end a little disc with a ring.
        int[][] rows = { new[] { 2, 7, 12, 17 }, new[] { 4, 9, 14 }, new[] { 7, 12 } };
        for (int r = 0; r < rows.Length; r++)
            foreach (int x in rows[r])
            {
                int y = 11 - r * 4;
                c.Ellipse(x, y, 2.6f, 2.3f, WoodDark);
                c.Ellipse(x, y, 2f, 1.7f, Hex(0xC8A070));
                c.Set(x, y, Hex(0x9C7448));
                c.Set(x - 1, y - 1, Hex(0xE0BE8C));
            }
        // A slant of bark down the side.
        for (int y = 4; y < 14; y++) c.Set(19 - (13 - y) / 3, y, Wood);
        return c;
    }

    static Canvas MakeWaterButt()
    {
        var c = new Canvas(12, 15);
        for (int y = 2; y < 15; y++)
            for (int x = 1; x < 11; x++)
            {
                Color col = x < 3 ? WoodLight : x > 8 ? WoodDark : Wood;
                if (x % 3 == 0) col = col.Mul(0.82f);
                c.Set(x, y, col);
            }
        foreach (int y in new[] { 4, 11 }) c.HLine(1, 10, y, Hex(0x4A4A54));
        // Dark water with a glint, inside the rim.
        c.Rect(1, 1, 10, 2, WoodDark);
        c.HLine(2, 9, 2, Hex(0x2E4A60));
        c.Set(4, 2, Hex(0x8AB4D0));
        return c;
    }

    static Canvas MakeChopBlock()
    {
        var c = new Canvas(12, 14);
        // A round stump with an axe sunk in its top.
        c.Rect(2, 6, 8, 7, Wood);
        c.VLine(2, 6, 12, WoodLight);
        c.VLine(9, 6, 12, WoodDark);
        c.Ellipse(6, 6, 4, 1.6f, Hex(0xC8A070));
        c.Set(6, 6, Hex(0x9C7448));
        c.Line(5, 6, 9, 0, WoodLight);
        c.Rect(8, 0, 3, 2, Hex(0xA8AEBA));
        c.Set(10, 2, Hex(0x6E7482));
        return c;
    }

    static Canvas MakeBucket()
    {
        var c = new Canvas(8, 9);
        c.Rect(1, 3, 6, 6, Hex(0x8C929E));
        c.VLine(1, 3, 8, Hex(0xB8BEC8));
        c.VLine(6, 3, 8, Hex(0x5E6470));
        c.HLine(1, 6, 5, Hex(0x5E6470));
        c.HLine(2, 5, 0, Hex(0x5E6470));
        c.Set(1, 1, Hex(0x5E6470));
        c.Set(6, 1, Hex(0x5E6470));
        return c;
    }

    static Canvas MakeSacks()
    {
        var c = new Canvas(16, 12);
        void Sack(int x, int y, int w, int h)
        {
            c.Ellipse(x, y, w, h, Hex(0xB89C6C));
            c.Ellipse(x - 1, y - 1, w - 2, h - 2, Hex(0xD4BC8A));
            c.Rect(x - 1, y - h - 1, 3, 2, Hex(0x8C7048));
        }
        Sack(5, 7, 4, 4);
        Sack(11, 8, 4, 3);
        return c;
    }

    /// <summary>A line between two posts with washing pegged out, swinging between two frames.</summary>
    static Canvas MakeWashLine(int look, int frame)
    {
        var c = new Canvas(30, 22);
        c.Rect(1, 3, 2, 19, WoodDark);
        c.Rect(27, 3, 2, 19, WoodDark);
        c.VLine(1, 3, 21, Wood);
        c.VLine(27, 3, 21, Wood);
        for (int x = 3; x < 27; x++) c.Set(x, 4 + (int)(MathF.Sin((x - 3) / 24f * MathF.PI) * 1.5f), Hex(0xE8E4DA));
        Color[][] looks =
        {
            new[] { Hex(0xF2EEE6), Hex(0x5A86C8), Hex(0xC84A3C) },
            new[] { Hex(0xE8D07A), Hex(0xF2EEE6), Hex(0x6AA05A) },
            new[] { Hex(0xB87AC8), Hex(0xE89A6A), Hex(0xF2EEE6) },
        };
        var cols = looks[look];
        int sway = frame == 0 ? 0 : 1;
        // A shirt, a sheet and a pair of socks.
        void Cloth(int x, int w, int h, Color col)
        {
            int y = 5 + (int)(MathF.Sin((x + w / 2f - 3) / 24f * MathF.PI) * 1.5f);
            for (int yy = 0; yy < h; yy++)
                for (int xx = 0; xx < w; xx++)
                {
                    int dx = yy > h / 2 ? sway : 0;
                    c.Set(x + xx + dx, y + yy, xx == w - 1 ? col.Mul(0.8f) : col);
                }
        }
        Cloth(5, 6, 7, cols[0]);
        Cloth(5 - 1, 2, 3, cols[0]); // sleeves
        Cloth(10, 2, 3, cols[0]);
        Cloth(13, 7, 10, cols[1]);
        Cloth(22, 2, 4, cols[2]);
        Cloth(25, 1, 4, cols[2]);
        return c;
    }

    /// <summary>Rounded cobbles of uneven sizes set in staggered rows, with dark joints, worn light tops and shaded feet.</summary>
    static Canvas MakeCobbles(int s, int v)
    {
        var c = new Canvas(16, 16);
        bool snow = Pal[s].Snow;
        var joint = snow ? Hex(0x9AA0AA) : Hex(0x6A645A);
        c.Rect(0, 0, 16, 16, joint);
        for (int row = 0; row < 4; row++)
        {
            int y0 = row * 4;
            // Stones 3 to 5 wide across the row, wrapping round so the tile repeats seamlessly.
            int x = (int)(H(row, v, 925 + s) * 4);
            int start = x;
            int i = 0;
            while (x < start + 16)
            {
                int w = 3 + (int)(H(row * 8 + i, v, 926) * 3);
                if (x + w > start + 16) w = start + 16 - x;
                if (w >= 2)
                {
                    float n = H(row * 8 + i, v, 920 + s);
                    Color stone = snow ? (n < 0.5f ? Hex(0xD8DEE6) : Hex(0xE8EDF3)) : n < 0.33f ? Hex(0x9C968A) : n < 0.66f ? Hex(0xACA698) : Hex(0x8E887C);
                    for (int yy = 0; yy < 3; yy++)
                        for (int xx = 0; xx < w - 1; xx++)
                        {
                            bool corner = (xx == 0 || xx == w - 2) && (yy == 0 || yy == 2) && w > 3;
                            if (corner) continue;
                            var col = yy == 0 ? stone.Mul(1.12f) : yy == 2 ? stone.Mul(0.84f) : stone;
                            if (xx == 0 && yy == 1) col = stone.Mul(1.05f);
                            c.Set((x + xx) % 16, y0 + yy, col);
                        }
                }
                x += w;
                i++;
            }
        }
        return c;
    }

    /// <summary>Big flat flagstones, uneven slabs with grassy cracks between, for the roads over high ground.</summary>
    static Canvas MakeFlags(int s, int v)
    {
        var c = new Canvas(16, 16);
        bool snow = Pal[s].Snow;
        var crack = snow ? Hex(0xA4AAB4) : Hex(0x5C6A4A);
        c.Rect(0, 0, 16, 16, crack);
        (int X, int Y, int W, int H)[] slabs = v == 0
            ? new[] { (0, 0, 9, 7), (10, 0, 6, 5), (10, 6, 6, 4), (0, 8, 6, 8), (7, 8, 9, 3), (7, 12, 9, 4) }
            : new[] { (0, 0, 5, 6), (6, 0, 10, 6), (0, 7, 8, 5), (9, 7, 7, 9), (0, 13, 8, 3) };
        for (int i = 0; i < slabs.Length; i++)
        {
            var (x0, y0, w, h) = slabs[i];
            float n = H(i, v, 940 + s);
            Color stone = snow ? Hex(0xE2E7EE) : n < 0.4f ? Hex(0xA49E90) : n < 0.75f ? Hex(0x948E82) : Hex(0xB0AA9C);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                {
                    float spot = H(x, y, 950 + v);
                    var col = y == y0 ? stone.Mul(1.1f) : x == x0 + w - 1 || y == y0 + h - 1 ? stone.Mul(0.85f) : stone;
                    if (!snow && spot < 0.05f) col = col.Mul(0.88f);
                    c.Set(x, y, col);
                }
        }
        return c;
    }
}
