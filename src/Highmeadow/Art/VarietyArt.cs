using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Art for the variety update: better farm tools, the new crops, sugar and flour, and the new dishes and sweets.</summary>
public static partial class Sprites
{
    static readonly Color CrustL = Hex(0xF2C27A), CrustM = Hex(0xD08A3E), CrustD = Hex(0x9A5A26);
    static readonly Color CreamL = Hex(0xFFFDF5), CreamM = Hex(0xF5EEDC), CreamD = Hex(0xD6CBB2);
    static readonly Color BerryL = Hex(0xFF7A80), BerryM = Hex(0xE0384A), BerryD = Hex(0x9A1E30);
    static readonly Color TomL = Hex(0xFF8A6A), TomM = Hex(0xE04A32), TomD = Hex(0xA02A1E);
    static readonly Color BeetL = Hex(0xC0506E), BeetM = Hex(0x8A2A4E), BeetD = Hex(0x561632), BeetStem = Hex(0xB03050);
    static readonly Color EarL = Hex(0xFFE8A0), EarM = Hex(0xE8C46A), EarD = Hex(0xB08A30);

    static void BuildVarietyItems()
    {
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            KnowSword(id, c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // Tools.
        Add("copper_hoe", c => PaintHoe(c, CopperL, CopperM, CopperD));
        Add("iron_hoe", c => { PaintHoe(c, IronL, IronM, IronD); IronGrip(c, 6, 10, 10, 2); });
        Add("copper_can", c => PaintCan(c, CopperL, CopperM, CopperD));
        Add("iron_can", c => PaintCan(c, IronL, IronM, IronD));
        Add("iron_scythe", c => { PaintScythe(c, IronL, IronM, IronD); IronGrip(c, 7, 10, 6, 0); });
        Add("gold_axe", c => PaintAxe(c, GoldL, GoldM, GoldD));
        Add("gold_pickaxe", c => PaintPickaxe(c, GoldL, GoldM, GoldD));
        Add("gold_sword", c => PaintSword(c, GoldL, GoldM, GoldD, Hex(0x6A2A3A)));

        // Crops.
        Add("strawberry", c =>
        {
            c.Ball(8, 8, 5, 3.5f, BerryL, BerryM, BerryD);
            c.Poly(BerryM, new Vector2(3.5f, 8), new Vector2(12.5f, 8), new Vector2(8, 14.5f));
            c.Line(9, 9, 8, 14, BerryD);
            c.Set(5, 7, BerryL);
            foreach (var (x, y) in new[] { (6, 8), (9, 7), (11, 9), (7, 10), (10, 11), (8, 12) }) c.Set(x, y, Hex(0xFFE08A));
            c.Line(4, 4, 8, 5, LeafG);
            c.Line(12, 4, 8, 5, LeafG);
            c.Line(6, 6, 10, 6, LeafGD);
            c.VLine(8, 1, 5, LeafGD);
        });
        Add("tomato", c =>
        {
            c.Ball(8, 9.5f, 6, 5, TomL, TomM, TomD);
            c.Set(5, 8, Hex(0xFFC0A8));
            c.Set(6, 7, Hex(0xFFC0A8));
            c.Line(5, 5, 11, 5, LeafG);
            c.Set(6, 4, LeafG);
            c.Set(10, 4, LeafG);
            c.VLine(8, 2, 5, LeafGD);
        });
        Add("sugar_cane", c =>
        {
            Color l = Hex(0xD4E890), m = Hex(0xA8C860), d = Hex(0x6E8A3A);
            foreach (var (x, top) in new[] { (5, 2), (9, 4) })
            {
                c.Rect(x, top, 2, 15 - top, m);
                c.VLine(x, top, 14, l);
                for (int y = top + 3; y < 15; y += 4) c.HLine(x, x + 1, y, d);
            }
            c.Line(6, 5, 2, 1, LeafG);
            c.Line(10, 7, 14, 2, LeafGL);
            c.Line(5, 9, 2, 6, LeafGL);
        });
        Add("wheat", c =>
        {
            foreach (int tx in new[] { 3, 5, 8, 11, 13 })
            {
                c.Line(8, 11, tx, 4, Hex(0xD9B04E));
                c.Ball(tx, 3, 1.3f, 2.5f, EarL, EarM, EarD);
            }
            c.Line(8, 11, 6, 15, Hex(0xD9B04E));
            c.Line(8, 11, 10, 15, Hex(0xC99A3A));
            c.VLine(8, 11, 15, Hex(0xD9B04E));
            c.HLine(6, 10, 11, Hex(0x8A5A33));
        });
        Add("beet", c =>
        {
            c.Line(8, 6, 4, 2, BeetStem);
            c.Line(8, 6, 11, 2, BeetStem);
            c.Ball(4, 2.5f, 2.2f, 1.8f, LeafGL, LeafG, LeafGD);
            c.Ball(11.5f, 2, 2.2f, 1.8f, LeafGL, LeafG, LeafGD);
            c.Ball(8, 10, 4.8f, 4.5f, BeetL, BeetM, BeetD);
            c.Line(8, 14, 9, 15, BeetD);
            c.Set(6, 8, Hex(0xE07A90));
        });

        // Pantry.
        Add("sugar", c =>
        {
            void Cube(int x, int y)
            {
                c.Rect(x, y, 5, 2, Hex(0xFFFFFF));
                c.Rect(x, y + 2, 5, 3, Hex(0xE4E8EE));
                c.VLine(x + 4, y + 1, y + 4, Hex(0xB8C0CC));
            }
            Cube(5, 2);
            Cube(2, 8);
            Cube(9, 8);
            c.Set(3, 3, Hex(0xFFFFFF));
            c.Set(13, 4, Hex(0xFFFFFF));
        }, Hex(0x6E7486));
        Add("flour", c =>
        {
            c.Ball(8, 10, 5.5f, 4.5f, Hex(0xEDE0C0), Hex(0xD0BC94), Hex(0x9A855E));
            c.Rect(6, 3, 4, 4, Hex(0xD0BC94));
            c.Rect(6, 2, 4, 1, Hex(0xFFFFFF));
            c.HLine(5, 10, 5, Hex(0x8A5A33));
            c.VLine(8, 8, 13, Hex(0xC99A3A));
            foreach (var (x, y) in new[] { (7, 9), (9, 9), (7, 11), (9, 11) }) c.Set(x, y, Hex(0xE0B050));
        });

        // Dishes.
        Add("bread", c =>
        {
            c.Ball(8, 9, 6.5f, 4, CrustL, CrustM, CrustD);
            foreach (int x in new[] { 4, 7, 10 }) c.Line(x, 9, x + 2, 7, Hex(0xF5DDB0));
            c.HLine(3, 13, 13, CrustD);
        });
        Add("tomato_soup", c => PaintSoup(c, Hex(0xF27A5A), Hex(0xC8402A), (6, 7, CreamL), (7, 7, CreamM), (10, 8, LeafGL)));
        Add("beet_soup", c => PaintSoup(c, Hex(0xC0406A), Hex(0x8A1E42), (7, 7, CreamL), (8, 7, CreamM), (8, 8, CreamM), (11, 8, LeafGL)));
        Add("porridge", c => PaintSoup(c, Hex(0xF2E6C9), Hex(0xD9C49A), (6, 7, GoldM), (7, 8, GoldM), (10, 7, Hex(0x4A5FB5))));
        Add("garden_salad", c =>
        {
            c.Ball(5, 7, 2.6f, 2.2f, LeafGL, LeafG, LeafGD);
            c.Ball(9, 6, 2.8f, 2.4f, LeafGL, LeafG, LeafGD);
            c.Ball(12, 8, 2.2f, 1.8f, LeafGL, LeafG, LeafGD);
            c.Ball(7, 8, 1.4f, 1.3f, TomL, TomM, TomD);
            c.Set(11, 6, Hex(0xF08A2E));
            c.Set(12, 6, Hex(0xF08A2E));
            c.Set(4, 6, Hex(0xC9E08A));
            PaintBowlBody(c);
        });
        Add("dumplings", c =>
        {
            PaintPlate(c);
            foreach (var (x, y) in new[] { (5f, 10f), (11f, 10f), (8f, 7.5f) })
            {
                c.Ball(x, y, 3.2f, 2.2f, CreamL, Hex(0xF2E2BE), Hex(0xC9B088));
                for (int k = -2; k <= 2; k += 2) c.Set((int)x + k, (int)(y - 2), Hex(0xC9B088));
            }
            c.Set(7, 11, LeafGL);
            c.Set(10, 8, LeafGL);
        });
        Add("pancakes", c =>
        {
            PaintPlate(c);
            for (int i = 0; i < 3; i++)
            {
                float y = 10.5f - i * 2;
                c.Ellipse(8, y, 5.5f, 2f, Hex(0xB8783A));
                c.Ellipse(8, y - 0.7f, 5.5f, 1.6f, Hex(0xE8B060));
            }
            c.Ellipse(8, 5.6f, 4, 1, Hex(0xF2C88A));
            c.Ellipse(8, 5.5f, 3, 1.1f, Hex(0xB0601E));
            c.VLine(11, 6, 8, Hex(0xB0601E));
            c.Rect(7, 4, 3, 2, Hex(0xFFF0A0));
        });
        Add("fisher_pie", c =>
        {
            c.Poly(Hex(0x8A8C98), new Vector2(0.5f, 9), new Vector2(15.5f, 9), new Vector2(13.5f, 14.5f), new Vector2(2.5f, 14.5f));
            c.HLine(2, 13, 13, Hex(0x5E5F6B));
            c.Ellipse(8, 9, 7, 3, CrustM);
            c.Ellipse(8, 8.6f, 6, 2.3f, CrustL);
            for (int x = 3; x < 14; x += 3) c.Line(x, 11, x + 2, 7, CrustD);
            c.Poly(Hex(0xA8B0BE), new Vector2(9, 6), new Vector2(13, 1), new Vector2(14.5f, 5.5f));
            c.Set(12, 3, Hex(0xE2E8EE));
            c.Set(10, 5, Hex(0x66707E));
        });

        // Sweets.
        Add("sugar_candy", c =>
        {
            foreach (var (x, y, col) in new[] { (5, 5, BerryM), (11, 7, Hex(0x5AB858)), (7, 11, Hex(0x5A8FD8)) })
            {
                c.Set(x - 3, y - 1, col.Mul(1.2f));
                c.Set(x - 3, y + 1, col.Mul(1.2f));
                c.Set(x + 3, y - 1, col.Mul(1.2f));
                c.Set(x + 3, y + 1, col.Mul(1.2f));
                c.Ball(x, y, 2.5f, 2.5f, col.Mul(1.3f), col, col.Mul(0.7f));
                c.Line(x - 1, y + 1, x + 1, y - 1, CreamL);
            }
        });
        Add("toffee", c =>
        {
            Color paper = Hex(0xF2ECE2), paperD = Hex(0xD6CBB2);
            c.Poly(paper, new Vector2(0.5f, 3.5f), new Vector2(4.5f, 6.5f), new Vector2(0.5f, 9.5f));
            c.Poly(paper, new Vector2(15.5f, 3.5f), new Vector2(11.5f, 6.5f), new Vector2(15.5f, 9.5f));
            c.Set(1, 6, paperD);
            c.Set(14, 6, paperD);
            c.Ball(8, 6.5f, 4.2f, 3.4f, Hex(0xF0A850), Hex(0xC8782A), Hex(0x8A4A1A));
            c.Set(6, 5, Hex(0xFFD8A0));
            c.Rect(9, 11, 4, 3, Hex(0xC8782A));
            c.HLine(9, 12, 11, Hex(0xF0A850));
            c.VLine(12, 12, 13, Hex(0x8A4A1A));
        });
        Add("cookies", c =>
        {
            c.Ball(8, 8.5f, 6, 5.5f, Hex(0xF0C890), Hex(0xD49A58), Hex(0x9A6430));
            foreach (var (x, y) in new[] { (12.5f, 4f), (14f, 6.5f), (11.5f, 2.5f) }) c.Ellipse(x, y, 2.2f, 2.2f, Color.Transparent);
            foreach (var (x, y) in new[] { (4, 6), (8, 9), (4, 10), (10, 12), (7, 5), (11, 8) })
            {
                c.Set(x, y, Hex(0x4A2C18));
                c.Set(x + 1, y, Hex(0x5E3A20));
                c.Set(x, y + 1, Hex(0x2E1A10));
            }
        });
        Add("honey_cake", c =>
        {
            c.Poly(Hex(0xF8C860), new Vector2(1.5f, 7), new Vector2(14.5f, 7), new Vector2(14.5f, 3.5f));
            Color[] layers = { Hex(0xE8A040), Hex(0xE8A040), Hex(0xE8C08A), CreamM, Hex(0xE8C08A), CreamM, Hex(0xE8C08A) };
            for (int i = 0; i < layers.Length; i++) c.HLine(2, 14, 7 + i, layers[i]);
            c.VLine(14, 7, 13, Hex(0xB07A3A));
            c.Set(13, 8, Hex(0xE8A040));
        });
        Add("strawberry_jam", c =>
        {
            c.Rect(4, 6, 8, 8, Hex(0xC8243A));
            c.Rect(5, 5, 6, 1, Hex(0xC8243A));
            c.VLine(5, 7, 12, Hex(0xF06070));
            c.VLine(11, 7, 13, Hex(0x8A1424));
            c.Rect(3, 2, 10, 3, CreamM);
            for (int y = 2; y < 5; y++)
                for (int x = 3; x < 13; x++)
                    if ((x + y) % 2 == 0) c.Set(x, y, BerryM);
            c.HLine(4, 11, 5, Hex(0x8A5A33));
            c.Rect(6, 9, 5, 3, Hex(0xF2E6C9));
            c.Set(8, 10, BerryM);
        });
        Add("strawberry_cake", c =>
        {
            c.Rect(2, 7, 12, 7, Hex(0xF2D9A8));
            c.HLine(2, 13, 10, CreamL);
            c.HLine(2, 13, 13, Hex(0xC9A070));
            c.Ellipse(8, 7, 6, 2, CreamL);
            c.Set(4, 8, CreamL);
            c.Set(9, 9, CreamL);
            foreach (var (x, y) in new[] { (5f, 5f), (8f, 4f), (11f, 5f) }) c.Ball(x, y, 1.6f, 1.6f, BerryL, BerryM, BerryD);
            c.VLine(13, 8, 12, Hex(0xD9B880));
        });
        Add("pumpkin_pie", c =>
        {
            c.Poly(Hex(0xE0782A), new Vector2(8, 1.5f), new Vector2(1.5f, 13), new Vector2(14.5f, 13));
            c.Line(8, 2, 2, 12, Hex(0xF09A48));
            c.Line(9, 3, 13, 11, Hex(0xB85A1C));
            c.Rect(2, 12, 13, 3, CrustM);
            c.HLine(2, 14, 12, CrustL);
            c.HLine(2, 14, 14, CrustD);
            c.Ball(8, 8, 1.8f, 1.5f, CreamL, CreamM, CreamD);
        });
        Add("candied_hazelnuts", c =>
        {
            foreach (var (x, y) in new[] { (5f, 10f), (10.5f, 10.5f), (8f, 5.5f) })
            {
                c.Ball(x, y, 3, 2.8f, Hex(0xE8A060), Hex(0xB86A30), Hex(0x7A3E1A));
                c.Set((int)x - 1, (int)y - 1, CreamL);
            }
            c.Line(7, 8, 9, 9, Hex(0xF2C14E));
        });
        Add("snow_cream", c =>
        {
            c.Poly(Hex(0x7FA8D0), new Vector2(2.5f, 9), new Vector2(13.5f, 9), new Vector2(11, 14.5f), new Vector2(5, 14.5f));
            c.HLine(3, 12, 9, Hex(0xB8D4EC));
            c.Ball(8, 7.5f, 5, 3, CreamL, Hex(0xEEF4FA), Hex(0xC4D2E2));
            c.Ball(8, 4.5f, 2.6f, 2, CreamL, Hex(0xEEF4FA), Hex(0xC4D2E2));
            c.Set(8, 2, BerryM);
            c.Set(9, 2, BerryD);
        }, Hex(0x4A5A7A));
        Add("syrup_waffle", c =>
        {
            c.Ball(8, 8.5f, 6.5f, 6, CrustL, CrustM, CrustD);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    if ((x + y) % 3 == 0 || (x - y + 30) % 3 == 0) c.Tint(x, y, Hex(0xB87838));
            c.HLine(4, 12, 14, Hex(0x8A4A1A));
        });
        Add("berry_strudel", c =>
        {
            c.Ball(7.5f, 9, 6.5f, 3.8f, CrustL, CrustM, CrustD);
            c.Ellipse(13, 9, 2, 3.2f, Hex(0xF2E2BE));
            c.Set(13, 9, BerryD);
            c.Set(13, 8, BerryM);
            c.Set(12, 10, Hex(0x4A5FB5));
            foreach (int x in new[] { 4, 7, 10 }) c.Line(x, 11, x + 2, 7, CrustD);
            foreach (var (x, y) in new[] { (3, 7), (5, 6), (8, 6), (6, 8), (10, 6), (9, 8) }) c.Set(x, y, CreamL);
        });
        Add("sweet_bun", c =>
        {
            c.Ball(8, 9, 6, 4.5f, CrustL, CrustM, CrustD);
            c.Ellipse(8, 7.5f, 4.5f, 2.2f, CreamL);
            c.VLine(4, 8, 9, CreamL);
            c.VLine(11, 8, 10, CreamL);
            c.Line(6, 7, 9, 7, CreamD);
            c.Set(8, 6, Hex(0xD9435E));
            c.Set(9, 6, Hex(0xA82E46));
        });
        Add("panna_cotta", c =>
        {
            PaintPlate(c);
            c.Ball(8, 8.5f, 4.5f, 4, CreamL, CreamM, CreamD);
            c.Ellipse(8, 5.5f, 3, 1.4f, BerryM);
            c.VLine(6, 5, 8, BerryM);
            c.VLine(10, 6, 7, BerryD);
            c.Set(8, 4, BerryL);
        });
    }

    static void PaintHoe(Canvas c, Color l, Color m, Color d)
    {
        c.Line(3, 14, 11, 4, WoodLight);
        c.Line(4, 14, 12, 4, Wood);
        c.Rect(9, 2, 5, 2, m);
        c.HLine(9, 13, 2, l);
        c.Rect(12, 2, 2, 6, m);
        c.VLine(13, 3, 7, d);
    }

    static void PaintCan(Canvas c, Color l, Color m, Color d)
    {
        c.Line(4, 7, 4, 4, d);
        c.HLine(5, 8, 3, d);
        c.Line(9, 4, 9, 6, d);
        c.Line(10, 11, 13, 6, m, 2);
        c.Rect(12, 4, 3, 2, d);
        c.Rect(2, 7, 9, 7, m);
        c.HLine(2, 10, 7, l);
        c.VLine(2, 7, 13, l);
        c.HLine(2, 10, 13, d);
        c.HLine(4, 8, 10, m.Mul(0.85f));
    }

    static void PaintScythe(Canvas c, Color l, Color m, Color d)
    {
        c.Line(4, 15, 9, 2, WoodLight);
        c.Line(5, 15, 10, 2, Wood);
        c.HLine(5, 8, 9, WoodDark);
        c.Line(9, 2, 4, 1, m, 2);
        c.Line(4, 1, 1, 4, m);
        c.Line(9, 1, 4, 0, l);
        c.Set(1, 5, d);
    }

    static void PaintBowlBody(Canvas c)
    {
        for (int y = 9; y < 15; y++)
        {
            int half = (int)(7 * MathF.Sqrt(Math.Max(0, 1 - (y - 9) / 6.5f)));
            c.HLine(8 - half, 8 + half, y, y < 11 ? Hex(0xC98A50) : Hex(0x9A6236));
        }
    }

    static void PaintSoup(Canvas c, Color l, Color m, params (int X, int Y, Color C)[] garnish)
    {
        c.Ellipse(8, 8, 7, 2.6f, m);
        c.Ellipse(8, 7.6f, 5, 1.6f, l);
        PaintBowlBody(c);
        foreach (var (x, y, col) in garnish) c.Set(x, y, col);
    }

    /// <summary>Growing (stage 3) and ripe (stage 4) art for the variety crops.</summary>
    static void PaintVarietyCrop(Canvas c, string id, bool ripe)
    {
        switch (id)
        {
            case "hops":
            {
                // Bines climbing a pole, hung with green cones when ripe.
                int top = ripe ? Base - 19 : Base - 13;
                c.VLine(8, top - 1, Base, Wood);
                c.VLine(7, top - 1, Base, WoodLight);
                for (int y = Base - 2, k = 0; y > top; y -= 3, k++)
                {
                    c.Ball(k % 2 == 0 ? 5 : 11, y, 2.4f, 1.7f, LeafGL, LeafG, LeafGD);
                    c.Line(8, y + 1, k % 2 == 0 ? 6 : 10, y - 1, LeafGD);
                }
                if (ripe)
                    foreach (var (x, y) in new[] { (4f, Base - 7f), (12f, Base - 10f), (5f, Base - 13f), (11f, Base - 4f), (10f, Base - 16f) })
                        c.Ball(x, y, 1.5f, 2.1f, Hex(0xD8F0A0), Hex(0x9CD068), Hex(0x6A9A3E));
                break;
            }
            case "tobacco":
            {
                // Broad leaves in a rosette, a stalk of pink flowers on top when ripe.
                float s = ripe ? 1f : 0.75f;
                int stalk = ripe ? Base - 15 : Base - 9;
                c.VLine(8, stalk, Base, LeafGD);
                foreach (var (dx, dy, r) in new[] { (-4f, -2f, 3.4f), (4f, -3f, 3.4f), (-3f, -7f, 2.8f), (3f, -9f, 2.6f) })
                    c.Ball(8 + dx * s, Base + dy * s, r * s + 0.6f, r * 0.7f * s + 0.5f, ripe ? Hex(0xB8D070) : LeafGL, ripe ? Hex(0x8AAE48) : LeafG, LeafGD);
                if (ripe)
                    foreach (var (x, y) in new[] { (7, stalk - 1), (9, stalk), (8, stalk - 2) })
                    {
                        c.Set(x, y, Hex(0xF4A8CF));
                        c.Set(x, y + 1, Hex(0xD9607A));
                    }
                break;
            }
            case "strawberry":
                c.Ball(4.5f, Base - 3, 3, 2.4f, LeafGL, LeafG, LeafGD);
                c.Ball(11.5f, Base - 3, 3, 2.4f, LeafGL, LeafG, LeafGD);
                c.Ball(8, Base - 6, 3.2f, 2.6f, LeafGL, LeafG, LeafGD);
                if (ripe)
                {
                    foreach (var (x, y) in new[] { (3f, Base - 0.5f), (8f, Base - 1f), (13f, Base - 0.5f), (11f, Base - 5f) })
                    {
                        c.Ball(x, y, 1.6f, 1.8f, BerryL, BerryM, BerryD);
                        c.Set((int)x, (int)y, Hex(0xFFE08A));
                    }
                }
                else
                {
                    foreach (var (x, y) in new[] { (5, Base - 6), (11, Base - 7) })
                    {
                        c.Set(x, y, Hex(0xF2D04E));
                        c.Set(x - 1, y, CreamL);
                        c.Set(x + 1, y, CreamL);
                        c.Set(x, y - 1, CreamL);
                        c.Set(x, y + 1, CreamL);
                    }
                }
                break;
            case "tomato":
            {
                int top = ripe ? Base - 17 : Base - 13;
                c.VLine(13, top, Base, WoodLight);
                c.VLine(14, top, Base, Wood);
                c.Line(8, Base, 9, top + 2, LeafGD);
                for (int y = Base - 3, k = 0; y > top + 1; y -= 3, k++)
                    c.Ball(k % 2 == 0 ? 5.5f : 11, y, 2.6f, 1.9f, LeafGL, LeafG, LeafGD);
                c.Ball(9, top + 2, 2.2f, 1.8f, LeafGL, LeafG, LeafGD);
                if (ripe)
                {
                    foreach (var (x, y) in new[] { (6f, Base - 6f), (10f, Base - 9f), (7f, Base - 13f), (11f, Base - 3f) })
                    {
                        c.Ball(x, y, 2, 2, TomL, TomM, TomD);
                        c.Set((int)x - 1, (int)y - 1, Hex(0xFFC0A8));
                    }
                }
                else
                {
                    c.Ball(7, Base - 5, 1.5f, 1.5f, Hex(0xC9E08A), Hex(0x8AB850), Hex(0x5A8030));
                    c.Ball(10, Base - 8, 1.5f, 1.5f, Hex(0xC9E08A), Hex(0x8AB850), Hex(0x5A8030));
                    c.Set(8, top + 4, Hex(0xF2D04E));
                }
                break;
            }
            case "sugar_cane":
            {
                Color l = ripe ? Hex(0xD4E890) : Hex(0xA8D070), m = ripe ? Hex(0xA8C860) : Hex(0x7AB048), d = ripe ? Hex(0x6E8A3A) : Hex(0x4E7A30);
                int top = ripe ? 2 : 11;
                foreach (var (x, off) in new[] { (3, 3), (7, 0), (11, 2) })
                {
                    int t = top + off;
                    c.Rect(x, t, 2, Base - t + 1, m);
                    c.VLine(x, t, Base, l);
                    for (int y = t + 4; y < Base; y += 4) c.HLine(x, x + 1, y, d);
                    for (int y = t + 6; y < Base - 2; y += 8)
                    {
                        c.Line(x, y, x - 2, y - 3, LeafG);
                        c.Line(x + 1, y + 4, x + 3, y + 1, LeafGL);
                    }
                    c.Line(x, t, x - 1, t - 2, LeafGL);
                    c.Line(x + 1, t, x + 2, t - 2, LeafG);
                }
                break;
            }
            case "wheat":
            {
                Color stalk = ripe ? Hex(0xD9B04E) : LeafG;
                int i = 0;
                foreach (int tx in new[] { 3, 6, 9, 12 })
                {
                    int top = (ripe ? Base - 17 : Base - 12) + new[] { 2, 0, 3, 1 }[i++];
                    c.Line(8 + (tx - 8) / 3, Base, tx, top + 2, stalk);
                    if (ripe)
                    {
                        c.Ball(tx + 0.5f, top + 1, 1.3f, 3f, EarL, EarM, EarD);
                        c.Line(tx, top - 2, tx - 1, top - 4, EarL);
                        c.Line(tx + 1, top - 2, tx + 2, top - 4, EarL);
                    }
                    else c.Rect(tx, top, 1, 3, LeafGL);
                }
                break;
            }
            case "beet":
            {
                float s = ripe ? 1f : 0.75f;
                foreach (var (tx, ty) in new[] { (4f, 9f), (12f, 10f), (8f, 12f) })
                {
                    int ex = (int)(8 + (tx - 8) * s), ey = (int)(Base - 1 - ty * s);
                    c.Line(8, Base - 1, ex, ey, BeetStem);
                    c.Ball(ex, ey - 1, 2.4f * s + 0.4f, 3 * s, LeafGL, LeafG, LeafGD);
                    c.Line(ex, ey + 1, ex, ey - 2, BeetStem);
                }
                if (ripe)
                {
                    c.Ball(8, Base, 3.6f, 2.6f, BeetL, BeetM, BeetD);
                    c.HLine(5, 11, Base + 2, Hex(0x5A3D29));
                }
                break;
            }
            default:
                PaintRareCrop(c, id, ripe);
                break;
        }
    }
}
