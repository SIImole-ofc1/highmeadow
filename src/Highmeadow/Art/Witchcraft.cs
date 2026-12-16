using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The witch's craft: enchanted tools that sparkle, potion bottles, the bubbling cauldron, and magic
/// ornaments to put about the farm, most of them glowing after dark.
/// </summary>
public static partial class Sprites
{
    /// <summary>The colour each magic thing lights the dark with, and how high its light sits.</summary>
    public static readonly Dictionary<string, (Color Col, float Height)> MagicGlow = new()
    {
        ["cauldron"] = (new Color(140, 255, 150), 10),
        ["glow_mushrooms"] = (new Color(110, 190, 255), 4),
        ["crystal_cluster"] = (new Color(200, 150, 255), 10),
        ["rune_stone"] = (new Color(130, 255, 170), 14),
        ["moon_jar"] = (new Color(200, 225, 255), 7),
        ["star_lantern"] = (new Color(255, 235, 160), 26),
        ["floating_candles"] = (new Color(255, 200, 130), 22),
        ["crystal_ball"] = (new Color(170, 200, 255), 12),
        ["enchanted_rose"] = (new Color(255, 140, 170), 8),
    };

    static readonly Color Spark = Hex(0xFFF6C8);

    // ───────────────────────── Icons: tools and potions ─────────────────────────

    static void BuildWitchcraftIcons()
    {
        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        void Sparkle(Canvas c, int x, int y, Color col)
        {
            c.Set(x, y, Color.White);
            c.Set(x - 1, y, col);
            c.Set(x + 1, y, col);
            c.Set(x, y - 1, col);
            c.Set(x, y + 1, col);
        }

        // Moonsilver: pale lilac silver.
        Color moonL = Hex(0xF4F0FF), moonM = Hex(0xC4B8EC), moonD = Hex(0x7A6AB0);
        Add("moon_hoe", c => { PaintHoe(c, moonL, moonM, moonD); Sparkle(c, 4, 3, moonM); c.Set(6, 9, Hex(0x9E8AE0)); });
        // The rain can: slate blue, a little cloud over the spout.
        Color rainL = Hex(0xBFD8F2), rainM = Hex(0x6E94C4), rainD = Hex(0x3A5A8A);
        Add("rain_can", c =>
        {
            PaintCan(c, rainL, rainM, rainD);
            c.Ball(13, 1.5f, 2.2f, 1.4f, Color.White, Hex(0xD8E4F0), Hex(0xA8B8CC));
            c.Set(12, 4, Hex(0x7FB8E8));
            c.Set(14, 5, Hex(0x7FB8E8));
        });
        // Thunder: storm-dark steel with a yellow bolt on the blade.
        Color thL = Hex(0xA8B4CC), thM = Hex(0x5A6680), thD = Hex(0x2E3448);
        Add("thunder_axe", c =>
        {
            PaintAxe(c, thL, thM, thD);
            c.Set(13, 2, Hex(0xFFE04A)); c.Set(12, 3, Hex(0xFFE04A)); c.Set(13, 4, Hex(0xFFE04A)); c.Set(12, 5, Hex(0xFFF6A0));
        });
        // The star pickaxe: gold with a white star in the head.
        Add("star_pick", c =>
        {
            PaintPickaxe(c, Hex(0xFFF0B0), Hex(0xF2C14E), Hex(0xA87A1E));
            Sparkle(c, 8, 3, Hex(0xFFE88A));
            Sparkle(c, 13, 12, Spark);
        });
        // The wind scythe: green-white blade with wisps of air off it.
        Color wiL = Hex(0xE8FFF0), wiM = Hex(0x8ED4B4), wiD = Hex(0x3E8A6A);
        Add("wind_scythe", c =>
        {
            PaintScythe(c, wiL, wiM, wiD);
            c.HLine(11, 14, 5, Hex(0xC8F0E0));
            c.HLine(12, 15, 7, Hex(0xA8E0C8));
        });

        // Potions: a round bottle, its colour, a cork and a glint.
        void Bottle(Canvas c, Color liquid, Color dark, bool tall = false)
        {
            var glass = Hex(0xDCEAF0);
            if (tall)
            {
                c.Rect(5, 5, 6, 10, glass.Mul(0.9f));
                c.Rect(6, 7, 4, 7, liquid);
                c.HLine(6, 9, 13, dark);
            }
            else
            {
                c.Ball(8, 10.5f, 5, 4.5f, glass, glass.Mul(0.9f), glass.Mul(0.75f));
                c.Ball(8, 11, 4, 3.5f, liquid, liquid, dark);
            }
            c.Rect(6, 2, 4, 4, glass.Mul(0.85f));
            c.Rect(6, 1, 4, 2, Hex(0xB07A4A));
            c.HLine(6, 9, 1, Hex(0xD8A870));
            c.Set(5, tall ? 7 : 9, Color.White);
            c.Set(5, tall ? 8 : 10, Hex(0xF0F8FF));
        }
        Add("swift_draught", c => { Bottle(c, Hex(0x5AD0F0), Hex(0x2A8AB0)); c.Set(9, 9, Color.White); c.Set(10, 12, Color.White); });
        Add("owl_tonic", c => { Bottle(c, Hex(0x6A9A4A), Hex(0x3A5A2A)); c.Set(7, 10, Hex(0xF2C14E)); c.Set(9, 10, Hex(0xF2C14E)); });
        Add("leap_potion", c => { Bottle(c, Hex(0xB8E86A), Hex(0x6AA03A), tall: true); c.Set(8, 8, Color.White); c.Set(7, 11, Color.White); });
        Add("luck_brew", c => { Bottle(c, Hex(0xF2C14E), Hex(0xB0801E)); c.Set(8, 10, Hex(0x3E8A3E)); c.Set(7, 11, Hex(0x3E8A3E)); c.Set(9, 11, Hex(0x3E8A3E)); });
        Add("giant_brew", c => Bottle(c, Hex(0x8A5A2A), Hex(0x4A2E14)));
        Add("growth_elixir", c => { Bottle(c, Hex(0x4EC878), Hex(0x1E7A44), tall: true); c.Set(8, 9, Hex(0xC8F0A0)); c.Set(9, 8, Hex(0x8AD86A)); });
        Add("rain_bottle", c =>
        {
            Bottle(c, Hex(0xC8D8E8), Hex(0x8AA0B8));
            c.Ball(8, 10, 3, 1.6f, Color.White, Hex(0xE0E8F0), Hex(0xA8B8C8));
            c.Set(7, 12, Hex(0x6FA8DC)); c.Set(9, 13, Hex(0x6FA8DC));
        });
        Add("heal_draught", c => { Bottle(c, Hex(0xE0405A), Hex(0x8A1E30)); c.Set(8, 10, Color.White); c.Set(7, 11, Hex(0xFFC8D0)); c.Set(9, 11, Hex(0xFFC8D0)); });
    }

    // ───────────────────────── Placed: the cauldron and the ornaments ─────────────────────────

    static void BuildWitchcraftPlaceables(Action<string, Canvas[]> add)
    {
        add("cauldron", Enumerable.Range(0, 4).Select(MakeBrewCauldron).ToArray());
        // Its icon: the pot without the steam above it, so it fills the slot.
        var icon = new Canvas(16, 16);
        var pot = MakeBrewCauldron(0);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                icon.Set(x, y, pot.Get(x, y + 2));
        icon.Outline(Outline);
        Icons["cauldron"] = Bake(icon, "icon_cauldron");
        add("glow_mushrooms", new[] { MakeGlowMushrooms(0), MakeGlowMushrooms(1) });
        add("crystal_cluster", Enumerable.Range(0, 4).Select(MakeCrystalCluster).ToArray());
        add("rune_stone", Enumerable.Range(0, 4).Select(MakeRuneStone).ToArray());
        add("moon_jar", Enumerable.Range(0, 4).Select(MakeMoonJar).ToArray());
        add("star_lantern", Enumerable.Range(0, 4).Select(MakeStarLantern).ToArray());
        add("floating_candles", Enumerable.Range(0, 4).Select(MakeFloatingCandles).ToArray());
        add("crystal_ball", Enumerable.Range(0, 4).Select(MakeCrystalBall).ToArray());
        add("spell_lectern", Enumerable.Range(0, 3).Select(MakeLectern).ToArray());
        add("owl_perch", Enumerable.Range(0, 4).Select(MakeOwlPerch).ToArray());
        add("toadstool_ring", new[] { MakeToadstoolRing() });
        add("enchanted_rose", new[] { MakeEnchantedRose(0), MakeEnchantedRose(1) });
        add("witch_broom", new[] { MakeBroom() });
    }

    /// <summary>An iron pot on three legs over embers, green brew bubbling and a wisp of steam.</summary>
    static Canvas MakeBrewCauldron(int frame)
    {
        var c = new Canvas(16, 18);
        Color iron = Hex(0x3A3A44), ironL = Hex(0x5E5E6C), ironD = Hex(0x22222A);
        c.Rect(3, 15, 2, 3, ironD);
        c.Rect(11, 15, 2, 3, ironD);
        // Embers under it.
        c.HLine(5, 10, 16, frame % 2 == 0 ? Hex(0xF07A2A) : Hex(0xD9502F));
        c.Set(7, 17, Hex(0xFFC84A));
        c.Ball(8, 11, 7, 5, ironL, iron, ironD);
        c.HLine(1, 14, 7, ironL);
        c.HLine(2, 13, 8, ironD);
        // The brew.
        Color brew = Hex(0x5AD06A), brewL = Hex(0xB8F0A0), brewD = Hex(0x2E8A44);
        c.HLine(3, 12, 7, brew);
        c.HLine(4, 11, 6, brewD);
        int b = frame;
        c.Set(4 + b * 2, 6, brewL);
        c.Set(5 + b * 2, 5, brewL);
        c.Set(11 - b, 6, brewL);
        // Bubbles and steam rising.
        int up = frame;
        c.Set(6, 3 - up / 2, brewL);
        c.Set(10, 2 - (up + 1) % 3, Hex(0xD8F8D0));
        c.Set(8, 1 - up % 2, Hex(0xE8FFE8));
        return c;
    }

    static Canvas MakeGlowMushrooms(int frame)
    {
        var c = new Canvas(16, 12);
        Color cap = frame == 0 ? Hex(0x6FB8F0) : Hex(0x8ACBFF), capD = Hex(0x3A6AB0), stem = Hex(0xE8F0F4);
        void Shroom(int x, int y, int r)
        {
            c.VLine(x, y, 11, stem);
            c.Ball(x, y, r, r * 0.7f, Hex(0xC8E8FF), cap, capD);
            c.Set(x - 1, y - 1, Color.White);
        }
        Shroom(4, 6, 3);
        Shroom(10, 4, 4);
        Shroom(13, 8, 2);
        c.HLine(1, 15, 11, Hex(0x3E6A3A));
        return c;
    }

    static Canvas MakeCrystalCluster(int frame)
    {
        var c = new Canvas(16, 20);
        c.Ball(8, 17, 7, 3, Hex(0x8A8478), Hex(0x6E6A62), Hex(0x4A4640));
        Color l = Hex(0xEED2FF), m = Hex(0xA86AE0), d = Hex(0x5E2E9E);
        void Shard(int x, int top, int w)
        {
            c.Poly(m, new Vector2(x - w, 17), new Vector2(x, top), new Vector2(x + w, 17));
            c.Line(x, top, x - w + 1, 16, l);
            c.Line(x + 1, top + 2, x + w, 16, d);
        }
        Shard(5, 7, 2);
        Shard(10, 2, 3);
        Shard(13, 10, 2);
        // A glint that runs up and down the tallest crystal.
        c.Set(10, 4 + frame * 3, Color.White);
        return c;
    }

    static Canvas MakeRuneStone(int frame)
    {
        var c = new Canvas(12, 24);
        Color s = Hex(0x8A8A86), sl = Hex(0xB0B0A8), sd = Hex(0x5A5A56);
        c.Rect(2, 3, 8, 20, s);
        c.Rect(3, 1, 6, 3, s);
        c.VLine(2, 3, 22, sl);
        c.VLine(9, 3, 22, sd);
        c.HLine(3, 8, 1, sl);
        c.HLine(1, 10, 23, Hex(0x3E6A3A));
        // Moss at the foot.
        c.HLine(2, 5, 22, Hex(0x5E8A3E));
        // Runes that breathe green.
        var glow = Color.Lerp(Hex(0x3E8A5A), Hex(0xA8FFC8), frame switch { 0 => 0.3f, 1 => 0.65f, 2 => 1f, _ => 0.65f });
        foreach (var (x, y) in new[] { (5, 5), (6, 6), (5, 7), (6, 10), (5, 11), (6, 12), (5, 13), (6, 16), (5, 17), (6, 18) })
            c.Set(x, y, glow);
        return c;
    }

    static Canvas MakeMoonJar(int frame)
    {
        var c = new Canvas(12, 15);
        var glass = Hex(0xDCEAF0);
        Color night = Hex(0x24304E);
        // A round-shouldered jar with the night caught inside.
        c.Ball(6, 9.5f, 5.5f, 5, glass, glass.Mul(0.85f), glass.Mul(0.7f));
        c.Ball(6, 9.5f, 4.5f, 4, Hex(0x34466E), night, Hex(0x18203A));
        c.Rect(4, 3, 4, 3, glass.Mul(0.85f));
        c.Rect(3, 1, 6, 3, Hex(0x9A7A5A));
        c.HLine(3, 8, 1, Hex(0xC8A070));
        // A crescent moon drifting up and down, and stars that come and go.
        int dy = frame % 2;
        c.Ball(6, 9 + dy, 2.6f, 2.6f, Color.White, Hex(0xF0F4FF), Hex(0xC8D8F0));
        c.Ball(7.4f, 8.2f + dy, 2.1f, 2.1f, night, night, night);
        c.Set(3, 12, frame % 2 == 0 ? Hex(0xFFF0A0) : night);
        c.Set(9, 11, frame % 2 == 1 ? Hex(0xFFF0A0) : night);
        c.Set(4, 7, frame == 2 ? Color.White : Hex(0x5A6A9A));
        c.Set(1, 8, Color.White);
        c.Set(1, 9, Hex(0xF0F8FF));
        return c;
    }

    static Canvas MakeStarLantern(int frame)
    {
        var c = new Canvas(14, 30);
        // A crooked post with a hook.
        c.Rect(2, 6, 2, 24, Wood);
        c.VLine(2, 6, 29, WoodLight);
        c.HLine(2, 9, 5, WoodDark);
        c.HLine(2, 9, 6, Wood);
        c.VLine(9, 7, 8, MetalDark);
        // The star, gently swinging.
        int sx = 9 + (frame == 1 ? 1 : frame == 3 ? -1 : 0);
        Color l = Color.White, m = Hex(0xFFE88A), d = Hex(0xE0A83A);
        c.Poly(m, new Vector2(sx, 9), new Vector2(sx + 1.6f, 12.5f), new Vector2(sx + 4.5f, 13), new Vector2(sx + 2, 15),
            new Vector2(sx + 3, 18.5f), new Vector2(sx, 16.5f), new Vector2(sx - 3, 18.5f), new Vector2(sx - 2, 15),
            new Vector2(sx - 4.5f, 13), new Vector2(sx - 1.6f, 12.5f));
        c.Set(sx, 13, l);
        c.Set(sx, 14, l);
        c.Set(sx + 1, 16, d);
        c.Set(sx - 2, 17, d);
        c.Rect(0, 28, 6, 2, WoodDark);
        return c;
    }

    static Canvas MakeFloatingCandles(int frame)
    {
        var c = new Canvas(16, 26);
        Color wax = Hex(0xF4ECD8), waxD = Hex(0xC8BC9E);
        foreach (var (x, top, ph) in new[] { (3, 8, 0), (8, 3, 1), (13, 9, 2) })
        {
            int y = top + ((frame + ph) % 4 is 1 or 2 ? 1 : 0);
            c.Rect(x - 1, y, 3, 7, wax);
            c.VLine(x + 1, y, y + 6, waxD);
            c.Set(x, y - 1, Hex(0x4A3A2A));
            c.Set(x, y - 2, (frame + ph) % 2 == 0 ? Hex(0xFFD86A) : Hex(0xFFB84A));
            c.Set(x, y - 3, Hex(0xFFF0B0));
            c.Set(x - 1, y + 2, Color.White);
        }
        return c;
    }

    static Canvas MakeCrystalBall(int frame)
    {
        var c = new Canvas(14, 18);
        // A carved wooden stand.
        c.Rect(3, 13, 8, 2, Wood);
        c.Rect(2, 15, 10, 3, WoodDark);
        c.HLine(2, 11, 15, WoodLight);
        c.Ball(7, 7, 6, 6, Hex(0xE8F0FF), Hex(0xA8C0E8), Hex(0x5A6AA0));
        // Violet mist turning inside.
        for (int k = 0; k < 4; k++)
        {
            float a = (frame + k * 0.35f) / 4f * MathF.Tau;
            var col = k < 2 ? Hex(0xE8D0FF) : Hex(0xB890F0);
            c.Set((int)MathF.Round(7 + MathF.Cos(a) * 3.2f), (int)MathF.Round(7.5f + MathF.Sin(a) * 2), col);
            c.Set((int)MathF.Round(7 - MathF.Cos(a) * 1.8f), (int)MathF.Round(7.5f - MathF.Sin(a) * 1.2f), Hex(0xC8A8F0));
        }
        c.Set(4, 4, Color.White);
        c.Set(5, 3, Color.White);
        return c;
    }

    static Canvas MakeLectern(int frame)
    {
        var c = new Canvas(16, 22);
        c.Rect(7, 10, 3, 11, WoodDark);
        c.VLine(7, 10, 20, Wood);
        c.Rect(4, 20, 9, 2, WoodDark);
        // The slanted stand.
        c.Poly(Wood, new Vector2(1, 8), new Vector2(15, 5), new Vector2(15, 9), new Vector2(1, 12));
        // The open book, a page lifting and turning.
        Color page = Hex(0xF4ECD8), ink = Hex(0x6A4A8A);
        c.Poly(page, new Vector2(2, 6), new Vector2(8, 5), new Vector2(8, 9), new Vector2(2, 10));
        c.Poly(page.Mul(0.92f), new Vector2(8, 5), new Vector2(14, 3), new Vector2(14, 7), new Vector2(8, 9));
        c.HLine(3, 6, 7, ink);
        c.HLine(10, 13, 5, ink);
        c.HLine(10, 12, 6, ink);
        if (frame > 0) c.Line(8, 5, 8 + frame * 2, 1, page);
        c.Set(9 + frame * 2, 1, Hex(0xC8A8F0));
        return c;
    }

    static Canvas MakeOwlPerch(int frame)
    {
        var c = new Canvas(14, 26);
        // The perch: a post with a branch across.
        c.Rect(6, 12, 2, 14, WoodDark);
        c.VLine(6, 12, 25, Wood);
        c.HLine(1, 12, 12, Wood);
        c.HLine(1, 12, 13, WoodDark);
        // The owl.
        Color f = Hex(0x8A6A4A), fl = Hex(0xC8A882), fd = Hex(0x5A4230);
        c.Ball(7, 7, 4.5f, 5, fl, f, fd);
        c.Set(4, 2, fd); c.Set(10, 2, fd);   // ear tufts
        c.Rect(5, 9, 5, 3, fl);
        bool blink = frame == 3;
        c.Set(5, 6, blink ? fd : Hex(0xF2C14E));
        c.Set(9, 6, blink ? fd : Hex(0xF2C14E));
        if (!blink) { c.Set(5, 7, Hex(0x2B2329)); c.Set(9, 7, Hex(0x2B2329)); }
        c.Set(7, 8, Hex(0xE0A83A));
        c.Set(6, 12, Hex(0xE0A83A)); c.Set(8, 12, Hex(0xE0A83A));
        return c;
    }

    static Canvas MakeToadstoolRing()
    {
        var c = new Canvas(16, 16);
        Color cap = Hex(0xD9402E), capD = Hex(0x8A2018), dot = Hex(0xF4F0E6);
        foreach (var (x, y) in new[] { (8, 2), (13, 5), (13, 11), (8, 14), (3, 11), (3, 5) })
        {
            c.Set(x, y + 1, dot);
            c.Rect(x - 1, y - 1, 3, 2, cap);
            c.Set(x + 1, y, capD);
            c.Set(x, y - 1, dot);
        }
        return c;
    }

    static Canvas MakeEnchantedRose(int frame)
    {
        var c = new Canvas(12, 18);
        // The base and the glass dome.
        c.Rect(1, 15, 10, 3, WoodDark);
        c.HLine(1, 10, 15, WoodLight);
        var glass = Hex(0xDCEAF0);
        c.Ball(6, 8, 5, 7, glass, glass.Mul(0.92f), glass.Mul(0.8f));
        c.Rect(1, 8, 10, 7, glass.Mul(0.92f));
        c.VLine(2, 5, 13, Color.White);
        // The rose.
        c.VLine(6, 8, 14, Hex(0x3E8A3E));
        c.Set(7, 11, Hex(0x3E8A3E));
        c.Ball(6, 6, 2, 2, Hex(0xF07A8A), Hex(0xD9304A), Hex(0x8A1028));
        if (frame == 1) c.Set(9, 3, Hex(0xFFD8E0));
        c.Set(4, 13 - frame, Hex(0xD9304A)); // a fallen petal glinting
        return c;
    }

    static Canvas MakeBroom()
    {
        var c = new Canvas(12, 26);
        c.Line(8, 1, 4, 18, Wood);
        c.Line(9, 1, 5, 18, WoodLight);
        // The bristles, bound with twine.
        Color straw = Hex(0xD8B45C), strawD = Hex(0xA8823A);
        c.Poly(straw, new Vector2(3, 17), new Vector2(7, 17), new Vector2(10, 25), new Vector2(0, 25));
        c.HLine(3, 7, 18, Hex(0x8A3A2A));
        c.HLine(3, 7, 19, Hex(0x8A3A2A));
        foreach (int x in new[] { 1, 4, 6, 8 }) c.Line(x + 1, 21, x, 25, strawD);
        return c;
    }
}
