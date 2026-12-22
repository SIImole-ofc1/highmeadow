using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The deep treasures of the mountains: new ores and gems, bronze, silver and mithril, the diamond and
/// mithril tools, jewellery, and the loom, gem lamp and candelabra.
/// </summary>
public static partial class Sprites
{
    /// <summary>Light, middle and dark of each new metal and stone.</summary>
    static readonly Dictionary<string, (Color L, Color M, Color D)> Stones = new()
    {
        ["tin"] = (Hex(0xEDEDE4), Hex(0xB4B4AA), Hex(0x6E6E68)),
        ["silver"] = (Hex(0xFFFFFF), Hex(0xC8D0DC), Hex(0x7A8696)),
        ["mithril"] = (Hex(0xF0FFFF), Hex(0x9EE8E0), Hex(0x3E8494)),
        ["bronze"] = (Hex(0xF4CC90), Hex(0xC08A40), Hex(0x7A5220)),
        ["quartz"] = (Hex(0xFFFFFF), Hex(0xDADCEC), Hex(0x9A9CB4)),
        ["amethyst"] = (Hex(0xEED2FF), Hex(0xA86AE0), Hex(0x5E2E9E)),
        ["topaz"] = (Hex(0xFFEAA6), Hex(0xF0A830), Hex(0xA0601A)),
        ["jade"] = (Hex(0xBDF2CC), Hex(0x4EB878), Hex(0x25704A)),
        ["ruby"] = (Hex(0xFFA8B0), Hex(0xD9304A), Hex(0x7A1028)),
        ["sapphire"] = (Hex(0xB0CCFF), Hex(0x3A5FD0), Hex(0x1A2A7A)),
        ["emerald"] = (Hex(0xB0FFC8), Hex(0x2EB860), Hex(0x0E6A34)),
        ["diamond"] = (Hex(0xFFFFFF), Hex(0xC8F2FF), Hex(0x6AAED0)),
        ["obsidian"] = (Hex(0x8A7A9E), Hex(0x2E2838), Hex(0x120E18)),
    };

    /// <summary>The colours of an ore or gem as it shows in a rock: the gem's own, or its metal's.</summary>
    public static (Color L, Color M, Color D) StoneOf(string ore) =>
        Stones.TryGetValue(ore.Replace("_ore", ""), out var s) ? s : (Hex(0xC8F4FF), Hex(0x5FC8F0), Hex(0x3A8EB8));

    static void BuildTreasures()
    {
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            KnowSword(id, c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // Ores and gems.
        foreach (var metal in new[] { "tin", "silver", "mithril" })
        {
            var (l, m, _) = Stones[metal];
            Add(metal + "_ore", c => PaintOre(c, l, m));
            var bar = Stones[metal];
            Add(metal + "_bar", c => PaintBar(c, bar.L, bar.M, bar.D));
        }
        Add("bronze_bar", c => PaintBar(c, Stones["bronze"].L, Stones["bronze"].M, Stones["bronze"].D));
        foreach (var gem in ItemDb.Gems) Add(gem, c => PaintGem(c, Stones[gem], gem == "diamond"));
        Add("obsidian", c =>
        {
            var (l, m, d) = Stones["obsidian"];
            c.Poly(m, new Vector2(3, 13), new Vector2(6, 3), new Vector2(11, 1), new Vector2(14, 9), new Vector2(10, 14));
            c.Poly(d, new Vector2(10, 14), new Vector2(11, 1), new Vector2(14, 9));
            c.Line(6, 4, 10, 2, l);
            c.Line(5, 6, 4, 11, l);
            c.Set(8, 6, Hex(0xC8B8E8));
        });

        // Tools: gold for the rest of the set, then diamond (a pale edge on steel) and mithril.
        Add("copper_scythe", c => PaintScythe(c, CopperL, CopperM, CopperD));
        Add("gold_hoe", c => PaintHoe(c, GoldL, GoldM, GoldD));
        Add("gold_can", c => PaintCan(c, GoldL, GoldM, GoldD));
        Add("gold_scythe", c => PaintScythe(c, GoldL, GoldM, GoldD));
        foreach (var (metal, grip) in new[] { ("diamond", GoldM), ("mithril", Hex(0x3A6A8A)) })
        {
            var (l, m, d) = Stones[metal];
            void Shine(Canvas c, int x, int y)
            {
                c.Set(x, y, Color.White);
                c.Set(x - 1, y, l);
                c.Set(x + 1, y, l);
            }
            Add(metal + "_axe", c => { PaintAxe(c, l, m, d); c.Set(9, 3, grip); c.Set(10, 4, grip); Shine(c, 13, 2); });
            Add(metal + "_pickaxe", c => { PaintPickaxe(c, l, m, d); c.Set(9, 4, grip); Shine(c, 7, 2); });
            Add(metal + "_hoe", c => { PaintHoe(c, l, m, d); c.Set(10, 4, grip); });
            Add(metal + "_can", c => { PaintCan(c, l, m, d); c.Rect(5, 9, 2, 2, grip); });
            Add(metal + "_scythe", c => { PaintScythe(c, l, m, d); c.Set(8, 2, grip); });
            Add(metal + "_sword", c => { PaintSword(c, l, m, d, metal == "diamond" ? Hex(0x2A4A7A) : Hex(0x1E4A5A)); c.Set(11, 3, Color.White); });
        }
        Add("silver_sword", c => PaintSword(c, Stones["silver"].L, Stones["silver"].M, Stones["silver"].D, Hex(0x2C3566)));
        Add("obsidian_blade", c =>
        {
            var (l, m, d) = Stones["obsidian"];
            PaintSword(c, l, m, d, Hex(0x5A2A2A));
            c.Set(9, 6, Hex(0xC8B8E8));
        });
        Add("ruby_sword", c =>
        {
            PaintSword(c, GoldL, GoldM, GoldD, Hex(0x5A1A2A));
            var (l, m, _) = Stones["ruby"];
            c.Set(4, 11, m);
            c.Set(5, 10, l);
        });

        // Jewellery.
        Add("silver_ring", c => PaintRing(c, Stones["silver"], null));
        Add("gold_ring", c => PaintRing(c, (GoldL, GoldM, GoldD), null));
        Add("diamond_ring", c => PaintRing(c, (GoldL, GoldM, GoldD), Stones["diamond"]));
        Add("amethyst_pendant", c => PaintPendant(c, Stones["silver"], Stones["amethyst"], 3.2f));
        Add("ruby_amulet", c => PaintPendant(c, (GoldL, GoldM, GoldD), Stones["ruby"], 3.8f));
        Add("sapphire_brooch", c =>
        {
            var (sl, sm, sd) = Stones["silver"];
            c.Ball(8, 8, 6.5f, 6.5f, sl, sm, sd);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * MathF.Tau;
                c.Set((int)MathF.Round(8 + MathF.Cos(a) * 5.5f), (int)MathF.Round(8 + MathF.Sin(a) * 5.5f), Color.White);
            }
            var (l, m, d) = Stones["sapphire"];
            c.Ball(8, 8, 3.6f, 3.6f, l, m, d);
            c.Set(7, 6, Color.White);
        });
        Add("emerald_circlet", c =>
        {
            c.Ellipse(8, 10, 7, 4, GoldM);
            c.Ellipse(8, 10, 5.5f, 2.6f, Color.Transparent);
            c.HLine(2, 13, 7, GoldL);
            c.Poly(GoldM, new Vector2(5, 8), new Vector2(8, 2), new Vector2(11, 8));
            var (l, m, d) = Stones["emerald"];
            c.Ball(8, 6, 2, 2.4f, l, m, d);
        });
    }

    /// <summary>A cut gem: a flat table on top, facets down to a point, and a glint.</summary>
    static void PaintGem(Canvas c, (Color L, Color M, Color D) s, bool sparkle)
    {
        c.Poly(s.M, new Vector2(2, 6), new Vector2(5, 2), new Vector2(11, 2), new Vector2(14, 6), new Vector2(8, 14.5f));
        c.Poly(s.L, new Vector2(5, 2), new Vector2(11, 2), new Vector2(10, 5), new Vector2(6, 5));
        c.Poly(s.D, new Vector2(8, 14.5f), new Vector2(14, 6), new Vector2(10, 6));
        c.HLine(2, 13, 6, s.L);
        c.Line(6, 7, 8, 13, s.L);
        c.Set(6, 3, Color.White);
        if (!sparkle) return;
        c.Set(13, 1, Color.White);
        c.Set(12, 1, s.L);
        c.Set(13, 0, s.L);
    }

    static void PaintRing(Canvas c, (Color L, Color M, Color D) band, (Color L, Color M, Color D)? gem)
    {
        c.Ellipse(8, 10, 6, 4.5f, band.M);
        c.Ellipse(8, 10.5f, 4, 2.6f, Color.Transparent);
        c.HLine(4, 11, 6, band.L);
        c.Line(2, 11, 4, 14, band.D);
        if (gem is { } g)
        {
            c.Ball(8, 4.5f, 2.8f, 2.8f, g.L, g.M, g.D);
            c.Set(7, 3, Color.White);
            c.Set(12, 2, Color.White);
        }
        else c.Set(6, 7, Color.White);
    }

    static void PaintPendant(Canvas c, (Color L, Color M, Color D) metal, (Color L, Color M, Color D) gem, float size)
    {
        for (int i = 0; i <= 10; i++)
        {
            float t = i / 10f, x = 2 + t * 12, y = 2 + MathF.Sin(t * MathF.PI) * 5;
            c.Set((int)MathF.Round(x), (int)MathF.Round(y), i % 2 == 0 ? metal.M : metal.D);
        }
        c.Ball(8, 11, size + 1, size + 1, metal.L, metal.M, metal.D);
        c.Ball(8, 11, size, size, gem.L, gem.M, gem.D);
        c.Set(7, 10, Color.White);
    }

    // ───────────────────────── Placed things ─────────────────────────

    static void BuildTreasurePlaceables(Action<string, Canvas[]> add)
    {
        add("loom", new[] { MakeLoom(0), MakeLoom(1) });
        add("keg", new[] { MakeKeg(0), MakeKeg(1) });
        BuildFishingThings(add);
        add("gem_lamp", Enumerable.Range(0, 4).Select(MakeGemLamp).ToArray());
        add("candelabra", new[] { MakeCandelabra(0), MakeCandelabra(1) });
    }

    /// <summary>A wooden frame loom with a half-woven cloth on it and a ball of wool at its foot.</summary>
    static Canvas MakeLoom(int frame)
    {
        var c = new Canvas(16, 24);
        // Uprights and beams.
        c.Rect(1, 2, 2, 22, Wood);
        c.Rect(13, 2, 2, 22, Wood);
        c.VLine(1, 2, 23, WoodLight);
        c.Rect(0, 1, 16, 2, WoodDark);
        c.Rect(1, 15, 14, 2, Wood);
        c.HLine(1, 14, 15, WoodLight);
        // Warp threads from the top beam down to the cloth.
        for (int x = 4; x <= 11; x += 1) c.VLine(x, 3, 7, x % 2 == 0 ? Hex(0xF2ECE0) : Hex(0xD8CCB8));
        // The cloth so far: a woollen weave with a band of colour.
        c.Rect(3, 8, 10, 7, Hex(0xE9DFC8));
        c.HLine(3, 12, 10, Hex(0xB23A32));
        c.HLine(3, 12, 12, Hex(0x4E7FC4));
        for (int y = 8; y < 15; y++)
            for (int x = 3 + y % 2; x < 13; x += 2) c.Set(x, y, c.Px[y * 16 + x].Mul(0.92f));
        // The shuttle, moved along a little in the second frame.
        int sx = frame == 0 ? 5 : 9;
        c.Rect(sx, 7, 3, 1, WoodDark);
        // A ball of wool by the foot.
        c.Ball(8, 21, 2.6f, 2.4f, Hex(0xFFFFFF), Hex(0xE6DCC8), Hex(0xB9A98A));
        c.Line(10, 21, 13, 19, Hex(0xE6DCC8));
        return c;
    }

    /// <summary>A bronze cage on a post holding a cluster of quartz and amethyst that glows and pulses.</summary>
    static Canvas MakeGemLamp(int frame)
    {
        var c = new Canvas(12, 24);
        var (bl, bm, bd) = Stones["bronze"];
        c.Rect(5, 12, 2, 10, bm);
        c.VLine(5, 12, 21, bl);
        c.Rect(2, 21, 8, 3, bm);
        c.HLine(2, 9, 21, bl);
        // The cage.
        c.Rect(2, 2, 8, 1, bd);
        c.Rect(2, 11, 8, 1, bd);
        c.VLine(2, 2, 11, bm);
        c.VLine(9, 2, 11, bd);
        // Gems inside, their light swelling.
        var (al, am, ad) = Stones["amethyst"];
        var (ql, qm, _) = Stones["quartz"];
        c.Poly(am, new Vector2(3, 10.5f), new Vector2(4.5f, 4), new Vector2(6, 10.5f));
        c.Poly(qm, new Vector2(5, 10.5f), new Vector2(7, 3), new Vector2(8.5f, 10.5f));
        c.Line(4, 6, 4, 9, al);
        c.Line(7, 4, 7, 9, ql);
        float glow = frame switch { 0 => 0, 1 => 0.4f, 2 => 0.8f, _ => 0.4f };
        if (glow > 0.3f) c.Set(6, 7, Color.White);
        if (glow > 0.6f)
        {
            c.Set(4, 5, Color.White);
            c.Set(8, 8, al);
        }
        c.VLine(6, 0, 1, bd);
        c.Set(6, 0, bl);
        return c;
    }

    /// <summary>Five candles on a silver stand, their flames leaning one way and then the other.</summary>
    static Canvas MakeCandelabra(int frame)
    {
        var c = new Canvas(14, 22);
        var (sl, sm, sd) = Stones["silver"];
        c.Rect(6, 9, 2, 11, sm);
        c.VLine(6, 9, 19, sl);
        c.Ellipse(7, 20.5f, 4.5f, 1.5f, sm);
        c.HLine(3, 10, 20, sl);
        // Arms.
        c.Line(1, 6, 6, 10, sm);
        c.Line(12, 6, 7, 10, sd);
        c.Line(4, 6, 6, 9, sm);
        c.Line(9, 6, 7, 9, sd);
        foreach (int x in new[] { 1, 4, 7, 9, 12 })
        {
            int top = x == 7 ? 3 : 4;
            c.Rect(x, top, 1, 3, Hex(0xF6F0E0));
            int lean = (frame + x) % 2 == 0 ? 0 : (x < 7 ? -1 : 1);
            c.Set(x + lean, top - 1, Hex(0xFFD27A));
            c.Set(x, top - 2, Hex(0xFFF4C8));
        }
        return c;
    }
}
