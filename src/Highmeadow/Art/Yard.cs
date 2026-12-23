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
        BuildShops();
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
            RoadCobble[s] = new[] { Whole(() => MakeCobbles(s, 0), $"road_cobble{s}0", 0), Whole(() => MakeCobbles(s, 1), $"road_cobble{s}1", 0) };
            RoadFlags[s] = new[] { Whole(() => MakeFlags(s, 0), $"road_flags{s}0", 0), Whole(() => MakeFlags(s, 1), $"road_flags{s}1", 0) };
        }
    }

    // ── Shopfronts: an awning over the shop window, a sign hung out on a bracket, goods on the counter
    //    and a chalkboard by the door. Index: 0 bakery, 1 smithy, 2 flower shop, 3 tackle shop, 4 general store,
    //    5 butcher's, 6 seed shop.
    public const int ShopKinds = 7;
    public static Sprite[] ShopAwning = null!, ShopAwningRolled = null!, ShopSign = null!, ShopGoods = null!;
    public static Sprite ShopBoardOpen = null!, ShopBoardClosed = null!;

    static readonly (Color Stripe, Color Light)[] AwningColours =
    {
        (Hex(0xC0483A), Hex(0xF2E6CC)), // bakery: red and cream
        (Hex(0x4A4E5A), Hex(0xE08A3A)), // smithy: soot and orange
        (Hex(0xD86A9A), Hex(0xFAF0F2)), // flowers: pink and white
        (Hex(0x3A6AAE), Hex(0xEEF2F6)), // tackle: blue and white
        (Hex(0x4E8A46), Hex(0xF0E8C8)), // general store: green and cream
        (Hex(0x8A2430), Hex(0xF4EEE4)), // butcher's: oxblood and white
        (Hex(0x6A8A2E), Hex(0xF0D878)), // seed shop: leaf green and straw
    };

    static void BuildShops()
    {
        ShopAwning = new Sprite[ShopKinds];
        ShopAwningRolled = new Sprite[ShopKinds];
        ShopSign = new Sprite[ShopKinds];
        ShopGoods = new Sprite[ShopKinds];
        for (int k = 0; k < ShopKinds; k++)
        {
            ShopAwning[k] = Yard(MakeAwning(k, false), $"shop_awning{k}");
            ShopAwningRolled[k] = Yard(MakeAwning(k, true), $"shop_awningr{k}");
            ShopSign[k] = Bake(MakeShopSign(k), $"shop_sign{k}");
            ShopGoods[k] = Yard(MakeShopGoods(k), $"shop_goods{k}");
        }
        BuildShopTrim();
        ShopBoardOpen = Yard(MakeChalkboard(true), "shop_board_open");
        ShopBoardClosed = Yard(MakeChalkboard(false), "shop_board_closed");
    }

    /// <summary>A striped canvas awning with a scalloped edge, or rolled up tight against the wall when the shop is shut.</summary>
    static Canvas MakeAwning(int k, bool rolled)
    {
        var (stripe, light) = AwningColours[k];
        var c = new Canvas(20, rolled ? 3 : 8);
        if (rolled)
        {
            for (int x = 0; x < 20; x++)
            {
                var col = (x / 3) % 2 == 0 ? stripe : light;
                c.Set(x, 0, col.Mul(1.1f));
                c.Set(x, 1, col);
                c.Set(x, 2, col.Mul(0.75f));
            }
            return c;
        }
        for (int y = 0; y < 6; y++)
            for (int x = 0; x < 20; x++)
            {
                var col = (x / 3) % 2 == 0 ? stripe : light;
                c.Set(x, y, y == 0 ? col.Mul(0.8f) : col.Mul(1 - y * 0.03f));
            }
        // Scallops along the hem.
        for (int x = 0; x < 20; x++)
            if (x % 3 != 2) c.Set(x, 6, ((x / 3) % 2 == 0 ? stripe : light).Mul(0.85f));
        for (int x = 0; x < 20; x += 3) c.Set(x + 1, 7, ((x / 3) % 2 == 0 ? stripe : light).Mul(0.7f));
        return c;
    }

    /// <summary>An iron bracket with a little painted board hung from it, showing what the shop sells.</summary>
    static Canvas MakeShopSign(int k)
    {
        var c = new Canvas(14, 17);
        var iron = Hex(0x2E2A2E);
        c.HLine(0, 13, 0, iron);
        c.Set(12, 1, iron);
        c.Set(11, 2, iron);
        c.Set(10, 3, iron); // the brace back to the wall
        c.Set(2, 1, iron);
        c.Set(9, 1, iron);
        // The board.
        c.Rect(0, 2, 12, 11, Outline);
        c.Rect(1, 3, 10, 9, Hex(0xE8D8B0));
        c.HLine(1, 10, 3, Hex(0xF6EAC8));
        c.HLine(1, 10, 11, Hex(0xC8B488));
        switch (k)
        {
            case 0: // a loaf with slashes across its crust
                c.Ellipse(6, 8, 4, 2.2f, Hex(0x9A5A26));
                c.Ellipse(6, 7, 3, 1.4f, Hex(0xC88440));
                c.Set(4, 7, Hex(0xF0C878)); c.Set(6, 6, Hex(0xF0C878)); c.Set(8, 7, Hex(0xF0C878));
                break;
            case 1: // an anvil
                c.Rect(2, 6, 8, 2, Hex(0x3A3E48));
                c.Rect(4, 8, 4, 1, Hex(0x3A3E48));
                c.Rect(3, 9, 6, 2, Hex(0x2A2E36));
                c.HLine(2, 9, 6, Hex(0x8A90A0));
                break;
            case 2: // a flower
                foreach (var (dx, dy) in new[] { (0, -2), (2, 0), (0, 2), (-2, 0) }) c.Ellipse(6 + dx, 7 + dy, 1.4f, 1.4f, Hex(0xE86A9A));
                c.Set(6, 7, Hex(0xF6D64A));
                c.VLine(6, 9, 11, Hex(0x4E8A3A));
                break;
            case 3: // a fish
                c.Ellipse(5, 7, 3.4f, 1.8f, Hex(0x4A7AB8));
                c.Set(9, 6, Hex(0x4A7AB8)); c.Set(9, 8, Hex(0x4A7AB8)); c.Set(10, 5, Hex(0x4A7AB8)); c.Set(10, 9, Hex(0x4A7AB8));
                c.Set(3, 6, Hex(0x1A1A22));
                c.HLine(4, 7, 8, Hex(0xA8C8E8));
                break;
            case 5: // a ham on the bone
                c.Ellipse(5, 8, 3.6f, 2.6f, Hex(0xB8484A));
                c.Ellipse(4, 7, 2.2f, 1.4f, Hex(0xE07A78));
                c.Line(8, 8, 10, 6, Hex(0xF4EEE4));
                c.Set(10, 5, Hex(0xF4EEE4)); c.Set(11, 6, Hex(0xF4EEE4));
                break;
            case 6: // a sprout from a mound of earth
                c.Ellipse(6, 10, 3.6f, 1.4f, Hex(0x6A4A2A));
                c.VLine(6, 6, 9, Hex(0x4E8A3A));
                c.Ellipse(4, 6, 1.8f, 1.1f, Hex(0x7AB84A));
                c.Ellipse(8, 5, 1.8f, 1.1f, Hex(0x8AC85A));
                c.Set(3, 5, Hex(0xB8E07A));
                break;
            default: // a coin purse
                c.Ellipse(6, 8, 3.4f, 2.8f, Hex(0x8A6A3A));
                c.Rect(5, 4, 3, 2, Hex(0x6A4E2A));
                c.Set(6, 8, Hex(0xF6D04A)); c.Set(5, 9, Hex(0xF6D04A));
                break;
        }
        return c;
    }

    /// <summary>What's set out on the counter under the shop window.</summary>
    static Canvas MakeShopGoods(int k)
    {
        var c = new Canvas(20, 9);
        // The counter board, on two brackets.
        c.Rect(0, 5, 20, 2, WoodLight);
        c.HLine(0, 19, 5, WoodHi);
        c.HLine(0, 19, 6, Wood);
        c.Set(2, 7, WoodDark); c.Set(2, 8, WoodDark); c.Set(17, 7, WoodDark); c.Set(17, 8, WoodDark);
        switch (k)
        {
            case 0: // loaves, a round pie and a pile of buns
                c.Ellipse(3, 3, 2.6f, 1.6f, Hex(0xA8662C)); c.Set(2, 2, Hex(0xE0A458)); c.Set(4, 2, Hex(0xE0A458));
                c.Ellipse(9, 3, 3f, 1.4f, Hex(0xC8843A)); c.HLine(7, 11, 3, Hex(0x8A4E22)); c.Set(9, 2, Hex(0xF0C070));
                c.Ellipse(15, 4, 1.6f, 1.2f, Hex(0xC88440)); c.Ellipse(18, 4, 1.6f, 1.2f, Hex(0xB87438)); c.Ellipse(16, 2, 1.6f, 1.2f, Hex(0xD89450));
                c.Set(16, 1, Hex(0xFFF0D0));
                break;
            case 1: // ingots, a horseshoe and a hammer
                c.Rect(1, 3, 4, 2, Hex(0xC87A4A)); c.HLine(1, 4, 3, Hex(0xE8A070));
                c.Rect(5, 3, 4, 2, Hex(0xA8AEBA)); c.HLine(5, 8, 3, Hex(0xD8DEE8));
                c.Set(11, 1, Hex(0x6A6E7A)); c.Set(14, 1, Hex(0x6A6E7A)); c.VLine(11, 1, 4, Hex(0x6A6E7A)); c.VLine(14, 1, 4, Hex(0x6A6E7A)); c.HLine(11, 14, 4, Hex(0x6A6E7A));
                c.HLine(15, 19, 4, Wood); c.Rect(17, 1, 2, 3, Hex(0x4A4E5A));
                break;
            case 2: // pots of flowers
                foreach (var (x, col) in new[] { (3, Hex(0xE86A9A)), (9, Hex(0xF6D64A)), (15, Hex(0x8A7AE8)) })
                {
                    c.Rect(x - 2, 3, 4, 2, Hex(0xB8603A));
                    c.Ellipse(x, 1, 2f, 1.2f, Hex(0x4E8A3A));
                    c.Set(x - 1, 1, col); c.Set(x + 1, 0, col); c.Set(x, 2, col);
                }
                break;
            case 3: // fish laid out, and a coil of line
                c.Ellipse(4, 4, 3f, 1f, Hex(0x8AA8C8)); c.Set(7, 3, Hex(0x8AA8C8)); c.Set(7, 5, Hex(0x8AA8C8));
                c.Ellipse(10, 3, 3f, 1f, Hex(0xC89A6A)); c.Set(13, 2, Hex(0xC89A6A)); c.Set(13, 4, Hex(0xC89A6A));
                c.Ellipse(16, 3, 2f, 1.6f, Hex(0xE8E0C8)); c.Set(16, 3, WoodLight);
                break;
            case 5: // a ham, a coil of sausages and a cleaver stuck in the block
                c.Ellipse(4, 3, 3.2f, 2f, Hex(0xB8484A)); c.Ellipse(3, 2, 1.8f, 1f, Hex(0xE07A78)); c.Set(7, 2, Hex(0xF4EEE4));
                foreach (int x in new[] { 9, 11, 13 }) c.Ellipse(x, 3, 1.2f, 1.6f, Hex(0x9A3A2A));
                c.Set(9, 2, Hex(0xC86A4A)); c.Set(11, 2, Hex(0xC86A4A)); c.Set(13, 2, Hex(0xC86A4A));
                c.Rect(15, 3, 4, 2, Wood); c.HLine(15, 18, 3, WoodHi);
                c.Rect(16, 0, 3, 3, Hex(0xC8CED8)); c.HLine(16, 18, 0, Hex(0xF0F4F8)); c.Set(18, 2, Hex(0x2E2A2E));
                break;
            case 6: // seed packets in a row, a pot with a seedling and a little sack
                foreach (var (x, col) in new[] { (1, Hex(0xD9435E)), (4, Hex(0xF2C14E)), (7, Hex(0x6DA24A)) })
                {
                    c.Rect(x, 1, 3, 4, Hex(0xF2E6C9));
                    c.Rect(x, 2, 3, 2, col);
                }
                c.Rect(11, 3, 4, 2, Hex(0xB8603A)); c.HLine(11, 14, 3, Hex(0xD8805A));
                c.VLine(13, 1, 2, Hex(0x4E8A3A)); c.Set(12, 1, Hex(0x7AB84A)); c.Set(14, 0, Hex(0x8AC85A));
                c.Ellipse(17, 3, 2.2f, 1.8f, Hex(0xD4BC8A)); c.Set(17, 1, Hex(0x8C7048)); c.Set(16, 2, Hex(0xE8D8A8));
                break;
            default: // jars, a crate and a sack
                c.Rect(1, 1, 3, 4, Hex(0xA8C8B8)); c.Rect(1, 0, 3, 1, WoodDark); c.Set(2, 2, Hex(0xE89A4A));
                c.Rect(5, 2, 3, 3, Hex(0xA8C8B8)); c.Rect(5, 1, 3, 1, WoodDark); c.Set(6, 3, Hex(0xC84A4A));
                c.Rect(9, 1, 5, 4, Wood); c.HLine(9, 13, 1, WoodLight); c.HLine(9, 13, 3, WoodDark);
                c.Ellipse(17, 3, 2.4f, 2f, Hex(0xD4BC8A)); c.Set(17, 1, Hex(0x8C7048));
                break;
        }
        return c;
    }

    /// <summary>A little A-frame chalkboard by the door: chalk writing when the shop is open, turned to bare wood when it's shut.</summary>
    static Canvas MakeChalkboard(bool open)
    {
        var c = new Canvas(9, 12);
        c.Line(1, 11, 3, 0, WoodDark);
        c.Line(7, 11, 5, 0, WoodDark);
        c.Rect(1, 1, 7, 8, Wood);
        if (open)
        {
            c.Rect(2, 2, 5, 6, Hex(0x2E3A34));
            c.HLine(3, 5, 3, Hex(0xE8ECE8));
            c.HLine(2, 6, 5, Hex(0xC8D0CC));
            c.Set(4, 7, Hex(0xF6D04A));
        }
        else
        {
            c.HLine(2, 6, 3, WoodDark);
            c.HLine(2, 6, 6, WoodDark);
        }
        return c;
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
