using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Icons for the newer items: better tools, swords, ores, fish, cooking, animals and clothes.</summary>
public static partial class Sprites
{
    static readonly Color CopperL = Hex(0xF0A878), CopperM = Hex(0xC8743E), CopperD = Hex(0x8A4A26);
    static readonly Color IronL = Hex(0xF2F8FF), IronM = Hex(0x9CB8DE), IronD = Hex(0x435C86);
    static readonly Color Leather = Hex(0x5A2E24), LeatherL = Hex(0x8A4A36);

    /// <summary>Leather wound round the handle of an iron tool, and a gleam on the steel.</summary>
    static void IronGrip(Canvas c, int x, int y, int gx, int gy)
    {
        c.Set(x, y, Leather);
        c.Set(x + 1, y, LeatherL);
        c.Set(x - 1, y + 2, Leather);
        c.Set(x, y + 2, LeatherL);
        c.Set(gx, gy, Color.White);
    }
    static readonly Color GoldL = Hex(0xFFF0A0), GoldM = Hex(0xF2C14E), GoldD = Hex(0xB07A1E);
    static readonly Color CrystalL = Hex(0xD8FAFF), CrystalM = Hex(0x7FD8F0), CrystalD = Hex(0x3A8EB8);

    static void BuildMoreItems()
    {
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            KnowSword(id, c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        Add("copper_axe", c => PaintAxe(c, CopperL, CopperM, CopperD));
        Add("iron_axe", c => { PaintAxe(c, IronL, IronM, IronD); IronGrip(c, 7, 10, 13, 2); });
        Add("copper_pickaxe", c => PaintPickaxe(c, CopperL, CopperM, CopperD));
        Add("iron_pickaxe", c => { PaintPickaxe(c, IronL, IronM, IronD); IronGrip(c, 7, 10, 7, 2); });

        Add("fishing_rod", c =>
        {
            c.Line(2, 14, 13, 1, Hex(0x8A5A33));
            c.Line(3, 14, 13, 2, Hex(0xA8723F));
            c.Rect(2, 12, 3, 3, Hex(0x3A2A22));
            c.Ball(5, 11, 1.6f, 1.6f, IronL, IronM, IronD);
            c.VLine(14, 2, 9, Hex(0xE8F0F4));
            c.Ball(14, 11, 1.4f, 1.6f, Hex(0xFF8A7A), Hex(0xD9435E), Hex(0x8A2A3A));
        });

        Add("wooden_sword", c => PaintSword(c, Hex(0xC79058), Hex(0xA8723F), Hex(0x6E4426), Hex(0x5E3A20)));
        Add("copper_sword", c => PaintSword(c, CopperL, CopperM, CopperD, Hex(0x5E3A20)));
        Add("iron_sword", c => PaintSword(c, IronL, IronM, IronD, Hex(0x3A2A4A)));
        Add("crystal_sword", c => PaintSword(c, CrystalL, CrystalM, CrystalD, Hex(0x4A3A7A)));

        Add("coal", c =>
        {
            c.Ball(6, 10, 4.5f, 3.8f, Hex(0x5A5560), Hex(0x34303A), Hex(0x1C1A20));
            c.Ball(11, 9, 3.6f, 3.4f, Hex(0x5A5560), Hex(0x34303A), Hex(0x1C1A20));
            c.Set(5, 8, Hex(0x8A8592));
            c.Set(10, 7, Hex(0x8A8592));
        });
        Add("copper_ore", c => PaintOre(c, CopperL, CopperM));
        Add("iron_ore", c => PaintOre(c, IronL, Hex(0xC9A890)));
        Add("gold_ore", c => PaintOre(c, GoldL, GoldM));
        Add("crystal", c =>
        {
            c.Poly(CrystalM, new Vector2(4, 14), new Vector2(6, 4), new Vector2(9, 1), new Vector2(10, 14));
            c.Poly(CrystalD, new Vector2(9, 14), new Vector2(11, 6), new Vector2(13, 5), new Vector2(13, 14));
            c.Poly(CrystalL, new Vector2(6, 13), new Vector2(7, 5), new Vector2(9, 2), new Vector2(8, 13));
            c.Rect(3, 13, 11, 2, Hex(0x6E7466));
        });
        Add("copper_bar", c => PaintBar(c, CopperL, CopperM, CopperD));
        Add("iron_bar", c => PaintBar(c, IronL, IronM, IronD));
        Add("gold_bar", c => PaintBar(c, GoldL, GoldM, GoldD));
        Add("shadow_essence", c =>
        {
            c.Ball(8, 9, 5, 5, Hex(0xB48AE8), Hex(0x6A3EA8), Hex(0x2E1A4E));
            c.Ball(8, 4, 2, 2.5f, Hex(0xB48AE8), Hex(0x6A3EA8), Hex(0x2E1A4E));
            c.Set(6, 8, Hex(0xF0E0FF));
            c.Set(10, 10, Hex(0xF0E0FF));
        }, Hex(0x1A0E2A));
        Add("bone", PaintBone);

        Add("morel", c =>
        {
            c.Rect(7, 11, 3, 4, Hex(0xEDE2C8));
            c.Ball(8.5f, 7, 3.6f, 5, Hex(0xC9A070), Hex(0x8A6440), Hex(0x5A3E26));
            for (int y = 3; y < 12; y += 2)
                for (int x = 5 + y % 4 / 2; x < 12; x += 2)
                    if (c.Has(x, y)) c.Set(x, y, Hex(0x4A321E));
        });
        Add("mint", c =>
        {
            c.Line(8, 15, 8, 5, Hex(0x3E7A3A));
            foreach (var (x, y, f) in new[] { (5, 6, -1), (11, 6, 1), (5, 10, -1), (11, 10, 1), (8, 3, 0) })
                c.Ball(x, y, 2.8f, 2f, Hex(0xA8E8A0), Hex(0x5AB858), Hex(0x2F7A34));
        });
        Add("hazelnut", c =>
        {
            c.Ball(8, 10, 5, 4.6f, Hex(0xC98A50), Hex(0x9A6236), Hex(0x6A3E1E));
            c.Ball(8, 5, 4, 2.4f, Hex(0xA8B878), Hex(0x7A8A4A), Hex(0x4E5A2E));
            c.Set(6, 9, Hex(0xE8B080));
        });
        Add("winter_root", c =>
        {
            c.Line(4, 4, 12, 13, Hex(0xC9B8A0), 3);
            c.Line(5, 4, 12, 12, Hex(0xE8DAC4));
            c.Line(4, 3, 2, 1, Hex(0x5F9E8E));
            c.Line(5, 3, 6, 0, Hex(0x5F9E8E));
            c.Set(12, 14, Hex(0xA89878));
        });

        Add("grilled_fish", c =>
        {
            PaintPlate(c);
            PaintFishShape(c, 8, 9, Hex(0xE0A060), Hex(0xB06A30), Hex(0x7A4220), 0.85f);
            c.Line(4, 9, 11, 9, Hex(0x5A3218));
        });
        Add("baked_potato", c =>
        {
            c.Ball(8, 9, 6, 4.5f, IronL, IronM, IronD);
            c.Ball(8, 8, 3.5f, 2.5f, Hex(0xFFF3C0), Hex(0xF2D88A), Hex(0xC9A860));
            c.Rect(7, 7, 2, 1, Hex(0xFFFFF0));
        });
        Add("mushroom_soup", c => PaintBowl(c, Hex(0xC9A070), Hex(0x8A6440), true));
        Add("veggie_stew", c => PaintBowl(c, Hex(0xF0A050), Hex(0xC86A2A), false));
        Add("berry_tart", c =>
        {
            c.Ball(8, 10, 6.5f, 4, Hex(0xF2C88A), Hex(0xD9A060), Hex(0xA8703A));
            c.Ball(8, 9, 4.8f, 2.6f, Hex(0x8A9AE8), Hex(0x4A5FB5), Hex(0x2E3A7A));
            c.Set(6, 8, Hex(0xD0D8FF));
            c.Set(10, 9, Hex(0xD9435E));
        });
        Add("omelette", c =>
        {
            PaintPlate(c);
            c.Ball(8, 9, 5, 3, Hex(0xFFF0A0), Hex(0xF2D04E), Hex(0xC99A2E));
            c.Set(6, 8, Hex(0x5AB858));
            c.Set(10, 9, Hex(0xD9435E));
        });

        Add("egg", c =>
        {
            c.Ball(8, 9, 4.2f, 5.2f, Hex(0xFFFFFF), Hex(0xF2E6D2), Hex(0xC9B898));
            c.Set(6, 6, Hex(0xFFFFFF));
        });
        Add("wool", c =>
        {
            foreach (var (x, y) in new[] { (5, 9), (11, 9), (8, 6), (8, 11), (6, 6), (10, 6) })
                c.Ball(x, y, 3.2f, 3, Hex(0xFFFFFF), Hex(0xEAE4DA), Hex(0xBFB6A8));
        });
        Add("milk", c =>
        {
            c.Rect(5, 5, 6, 9, Hex(0xFFFFFF));
            c.Rect(6, 3, 4, 2, Hex(0xFFFFFF));
            c.Rect(6, 2, 4, 1, Hex(0xC9A070));
            c.HLine(5, 10, 9, Hex(0x7A9AC2));
            c.HLine(5, 10, 10, Hex(0x7A9AC2));
            c.VLine(10, 5, 13, Hex(0xD6D2C2));
        });

        var fishColors = new Dictionary<string, (Color L, Color M, Color D)>
        {
            ["perch"] = (Hex(0xD8E070), Hex(0x9AAA3A), Hex(0x5A6A22)),
            ["carp"] = (Hex(0xE8C070), Hex(0xB88A3A), Hex(0x7A5422)),
            ["trout"] = (Hex(0xE8B8C0), Hex(0x9A9AA8), Hex(0x5A5A6E)),
            ["pike"] = (Hex(0xB8D890), Hex(0x6A9A4A), Hex(0x3A5A2A)),
            ["alpine_char"] = (Hex(0xFFA880), Hex(0xD9603A), Hex(0x7A2E1E)),
            ["catfish"] = (Hex(0xA89A8A), Hex(0x6E6258), Hex(0x3E3630)),
            ["frostfin"] = (CrystalL, CrystalM, CrystalD),
            ["moonfish"] = (Hex(0xF0F0FF), Hex(0xB8B8E8), Hex(0x6A6AB8)),
            ["goldfish"] = (Hex(0xFFD07A), Hex(0xF58A2C), Hex(0xB8501A)),
            ["rudd"] = (Hex(0xF0F4EC), Hex(0xB4C0B4), Hex(0xC8402E)),
            ["tench"] = (Hex(0xB0B860), Hex(0x747E38), Hex(0x434C20)),
            ["mirror_carp"] = (Hex(0xE8CC8A), Hex(0xB8904E), Hex(0x745428)),
            ["snow_koi"] = (Hex(0xFFFFFF), Hex(0xF0ECE6), Hex(0xBDB6B2)),
            ["ember_koi"] = (Hex(0xFF8A4A), Hex(0xD9441E), Hex(0x7A2014)),
            ["golden_koi"] = (Hex(0xFFF2A0), Hex(0xFFD23E), Hex(0xC08A1E)),
            ["moonlight_koi"] = (Hex(0xF2FBFF), Hex(0xB0DAFA), Hex(0x6A9AD0)),
        };
        foreach (var f in FishDb.All.Concat(FishDb.Pond))
        {
            var (l, m, d) = fishColors.TryGetValue(f.Id, out var col) ? col : (IronL, IronM, IronD);
            Add(f.Id, c =>
            {
                PaintFishShape(c, 8, 8, l, m, d, 1f);
                if (f.Id == "trout") c.HLine(4, 10, 8, Hex(0xE88A9A));
                if (f.Id == "perch") for (int x = 5; x < 11; x += 2) c.VLine(x, 6, 10, d);
                if (f.Id == "catfish") { c.Line(12, 9, 15, 11, d); c.Line(12, 8, 15, 6, d); }
                if (f.Id == "moonfish") c.Set(7, 7, Color.White);
                switch (f.Id)
                {
                    case "goldfish": c.Line(12, 8, 15, 12, l); c.Line(12, 8, 15, 4, l); c.HLine(4, 8, 7, l); break;
                    case "rudd": c.HLine(6, 8, 11, d); c.HLine(6, 9, 4, d); break;
                    case "mirror_carp": foreach (var (x, y) in new[] { (5, 7), (8, 7), (6, 9), (9, 9) }) { c.Set(x, y, Hex(0xFFF6D8)); c.Set(x + 1, y, Hex(0xFFF6D8)); } break;
                    case "snow_koi": c.Rect(3, 6, 3, 2, Hex(0xE0402E)); c.Set(9, 7, Hex(0xE0402E)); break;
                    case "ember_koi": c.Rect(5, 6, 2, 3, Hex(0x2A2026)); c.Rect(9, 8, 2, 2, Hex(0x2A2026)); c.Set(8, 6, Hex(0x2A2026)); break;
                    case "golden_koi": for (int x = 4; x < 11; x += 2) c.Set(x, 8, Hex(0xFFFBE0)); break;
                    case "moonlight_koi": c.Set(5, 7, Color.White); c.Set(8, 6, Color.White); c.Set(7, 9, Color.White); c.Set(10, 8, Color.White); break;
                }
            });
        }

        Add("chick", c =>
        {
            c.Ball(8, 9, 5, 4.6f, Hex(0xFFF3A0), Hex(0xF2D84E), Hex(0xC9A42E));
            c.Ball(10, 5, 3, 3, Hex(0xFFF3A0), Hex(0xF2D84E), Hex(0xC9A42E));
            c.Set(11, 4, Hex(0x2A1E22));
            c.Rect(13, 5, 2, 1, Hex(0xE0782A));
        });
        Add("lamb", c =>
        {
            foreach (var (x, y) in new[] { (5, 8), (9, 8), (7, 6), (11, 7) })
                c.Ball(x, y, 3.2f, 3, Hex(0xFFFFFF), Hex(0xEAE4DA), Hex(0xBFB6A8));
            c.Ball(12, 9, 2.4f, 2.6f, Hex(0x8A7A6E), Hex(0x5E5048), Hex(0x3A302A));
            c.VLine(5, 11, 14, Hex(0x5E5048));
            c.VLine(9, 11, 14, Hex(0x5E5048));
        });
        Add("calf", c =>
        {
            c.Ball(7, 9, 5.5f, 3.8f, Hex(0xFFFFFF), Hex(0xEAE4DA), Hex(0xBFB6A8));
            c.Ball(6, 8, 2, 1.6f, Hex(0x5E4436), Hex(0x4A3428), Hex(0x2E2018));
            c.Ball(12, 7, 2.6f, 2.6f, Hex(0xF2E2D2), Hex(0xD9C4B0), Hex(0xA8907A));
            c.Rect(13, 9, 2, 1, Hex(0xE8A0A0));
            c.VLine(4, 12, 15, Hex(0x8A7A6E));
            c.VLine(9, 12, 15, Hex(0x8A7A6E));
        });

        foreach (var cl in ClothingDb.All) Icons[cl.Id] = ClothingIcon(cl.Id);
    }

    static void PaintAxe(Canvas c, Color l, Color m, Color d)
    {
        c.Line(4, 14, 10, 4, WoodLight);
        c.Line(5, 14, 11, 4, Wood);
        c.Poly(m, new Vector2(9, 2), new Vector2(14, 0.5f), new Vector2(15, 7.5f), new Vector2(10, 6));
        c.VLine(14, 1, 7, l);
        c.Rect(9, 2, 2, 4, d);
    }

    static void PaintPickaxe(Canvas c, Color l, Color m, Color d)
    {
        c.Line(4, 14, 10, 4, WoodLight);
        c.Line(5, 14, 11, 4, Wood);
        c.Line(2, 7, 5, 4, m, 2);
        c.Line(5, 4, 9, 3, m, 2);
        c.Line(9, 3, 12, 4, m, 2);
        c.Line(12, 4, 14, 8, m, 2);
        c.Line(5, 3, 9, 2, l);
        c.Set(1, 8, d);
        c.Set(14, 9, d);
    }

    /// <summary>What each sword is made of: its bright edge, its middle, its dark edge and its grip, for a big picture of it.</summary>
    static readonly Dictionary<string, (Color L, Color M, Color D, Color Grip)> SwordColours = new();

    public static (Color L, Color M, Color D, Color Grip) SwordOf(string id) => SwordColours.GetValueOrDefault(id, (IronL, IronM, IronD, Hex(0x3A2A4A)));

    /// <summary>Notes a sword's colours from its icon, at places <see cref="PaintSword"/> always paints.</summary>
    static void KnowSword(string id, Canvas c)
    {
        if (id.EndsWith("_sword") || id == "obsidian_blade") SwordColours[id] = (c.Get(8, 6), c.Get(8, 7), c.Get(9, 8), c.Get(3, 13));
    }

    static void PaintSword(Canvas c, Color l, Color m, Color d, Color grip)
    {
        c.Line(5, 10, 13, 2, m, 2);
        c.Line(5, 9, 12, 2, l);
        c.Set(14, 1, l);
        c.Line(6, 11, 13, 4, d);
        c.Line(2, 8, 7, 13, GoldM, 2);
        c.Line(2, 14, 4, 12, grip, 2);
        c.Set(1, 15, GoldD);
    }

    static void PaintOre(Canvas c, Color fleck, Color fleck2)
    {
        c.Ball(8, 9, 6, 5, Hex(0xAEB0BB), Hex(0x8A8C98), Hex(0x5E5F6B));
        foreach (var (x, y) in new[] { (5, 7), (9, 6), (11, 10), (6, 11), (8, 9) })
        {
            c.Set(x, y, fleck);
            c.Set(x + 1, y, fleck2);
            c.Set(x, y + 1, fleck2);
        }
    }

    static void PaintBar(Canvas c, Color l, Color m, Color d)
    {
        c.Poly(m, new Vector2(2, 12), new Vector2(5, 6), new Vector2(15, 6), new Vector2(14, 12));
        c.Poly(l, new Vector2(5, 6), new Vector2(15, 6), new Vector2(13, 9), new Vector2(4, 9));
        c.HLine(2, 13, 12, d);
        c.HLine(6, 9, 7, Color.White);
    }

    static void PaintPlate(Canvas c)
    {
        c.Ellipse(8, 11, 7.5f, 3.5f, Hex(0xE8E4DA));
        c.Ellipse(8, 11, 5.5f, 2.2f, Hex(0xF8F6F0));
    }

    static void PaintBowl(Canvas c, Color soupL, Color soup, bool mushrooms)
    {
        c.Ellipse(8, 8, 7, 2.6f, soup);
        c.Ellipse(8, 7.6f, 5, 1.6f, soupL);
        for (int y = 9; y < 15; y++)
        {
            int half = (int)(7 * MathF.Sqrt(Math.Max(0, 1 - (y - 9) / 6.5f)));
            c.HLine(8 - half, 8 + half, y, y < 11 ? Hex(0xC98A50) : Hex(0x9A6236));
        }
        if (mushrooms)
        {
            c.Set(6, 7, Hex(0x5A3E26));
            c.Set(10, 8, Hex(0x5A3E26));
        }
        else
        {
            c.Set(5, 8, Hex(0x5AB858));
            c.Set(9, 7, Hex(0xD9435E));
            c.Set(11, 8, Hex(0xF2D04E));
        }
    }

    static void PaintFishShape(Canvas c, float cx, float cy, Color l, Color m, Color d, float size)
    {
        c.Ball(cx - 1, cy, 5.5f * size, 3.2f * size, l, m, d);
        c.Poly(d, new Vector2(cx + 4 * size, cy), new Vector2(cx + 7.5f * size, cy - 3.5f * size), new Vector2(cx + 7.5f * size, cy + 3.5f * size));
        c.Set((int)(cx - 4 * size), (int)(cy - 1), Hex(0x1A1418));
        c.HLine((int)(cx - 2), (int)(cx + 1), (int)(cy - 3 * size), d);
    }
}
