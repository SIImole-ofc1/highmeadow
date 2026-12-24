using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The things there's only one of (see <see cref="Heirlooms"/>): a picture of each for the bag, and how the crate, the
/// golden turnip, the everbloom and the beanstalk stand on the farm.
/// </summary>
public static partial class Sprites
{
    /// <summary>How many colours the everbloom goes through, and how far the turnip and the beanstalk have grown.</summary>
    public const int BloomFrames = 12, TurnipLooks = 5, StalkLooks = 5;

    static void BuildHeirloomIcons()
    {
        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        void Glint(Canvas c, int x, int y, Color col)
        {
            c.Set(x, y, Color.White);
            c.Set(x - 1, y, col); c.Set(x + 1, y, col); c.Set(x, y - 1, col); c.Set(x, y + 1, col);
        }

        // Marigold's grandmother's gloves: soft as butter, with a marigold stitched on each.
        Add(Heirlooms.Gloves, c =>
        {
            Color l = Hex(0xF6E4B0), m = Hex(0xDDBE7C), d = Hex(0xA9844A), cuff = Hex(0x6E9A4E);
            void Glove(int x, int y)
            {
                c.Rect(x + 1, y + 3, 5, 5, m);
                for (int i = 0; i < 3; i++) { c.VLine(x + 1 + i * 2, y, y + 3, i == 0 ? l : m); }
                c.Set(x + 6, y + 4, m); c.Set(x + 6, y + 5, d);
                c.VLine(x + 1, y + 3, y + 7, l);
                c.HLine(x + 2, x + 5, y + 7, d);
                c.Rect(x + 1, y + 8, 5, 3, cuff);
                c.HLine(x + 1, x + 5, y + 8, cuff.Mix(Color.White, 0.35f));
                c.Set(x + 3, y + 5, Hex(0xF2923A)); c.Set(x + 4, y + 5, Hex(0xF2C14E)); c.Set(x + 3, y + 4, Hex(0xF2C14E));
            }
            Glove(8, 1);
            Glove(1, 4);
        });

        // The sowing bag: canvas on a long strap, with seed running out at the mouth.
        Add(Heirlooms.Satchel, c =>
        {
            Color l = Hex(0xD9BE8C), m = Hex(0xB08E58), d = Hex(0x755A34);
            c.Line(3, 7, 8, 1, Hex(0x8A5A33), 2);
            c.Line(9, 1, 13, 7, Hex(0x6A4224), 2);
            c.Poly(m, new Vector2(2, 7), new Vector2(14, 7), new Vector2(14.5f, 13), new Vector2(12, 15), new Vector2(4, 15), new Vector2(1.5f, 13));
            c.VLine(3, 8, 13, l); c.HLine(3, 12, 14, d); c.VLine(13, 8, 13, d);
            c.Rect(3, 6, 10, 2, Hex(0x5A3A1E));
            foreach (var (x, y) in new[] { (4, 6), (6, 6), (7, 5), (9, 6), (11, 6), (8, 7), (5, 7), (10, 5) }) c.Set(x, y, Hex(0xF2D48A));
            c.Rect(3, 9, 2, 2, GoldM); c.Rect(11, 9, 2, 2, GoldD);
            c.Set(7, 11, Hex(0x5E8A3E)); c.Set(8, 10, Hex(0x7CB04E)); c.Set(9, 11, Hex(0x5E8A3E)); c.Set(8, 12, Hex(0x5E8A3E));
        });

        // The little oven: iron, a gold door, four little feet, and a fire in it.
        Add(Heirlooms.Oven, c =>
        {
            Color l = Hex(0x8A8F9A), m = Hex(0x565B68), d = Hex(0x33363F);
            c.Rect(11, 0, 2, 4, d); c.HLine(10, 13, 0, m);
            c.Rect(2, 4, 12, 9, m);
            c.HLine(1, 14, 3, l); c.HLine(1, 14, 4, d);
            c.VLine(2, 5, 12, l); c.VLine(13, 5, 12, d);
            c.Rect(4, 6, 8, 6, GoldD);
            c.Rect(5, 7, 6, 4, Hex(0x7A1E14));
            c.HLine(4, 11, 6, GoldL); c.VLine(4, 6, 11, GoldM);
            c.HLine(5, 10, 10, Hex(0xE8642A)); c.Set(6, 9, Hex(0xFFC24A)); c.Set(8, 9, Hex(0xFFC24A)); c.Set(7, 8, Hex(0xFFE08A)); c.Set(9, 9, Hex(0xE8642A));
            foreach (int x in new[] { 3, 6, 9, 12 }) { c.Set(x, 13, d); c.Set(x, 14, l); }
        });

        // Old Bertha's loaf: round and dark-crusted, floured, with a slice cut off that will be back by morning.
        Add(Heirlooms.Loaf, c =>
        {
            Color crust = Hex(0xB06A2E), light = Hex(0xE0A058), dark = Hex(0x6E3E1A), crumb = Hex(0xF6E2B4);
            c.Ball(7, 8.5f, 6, 5, light, crust, dark);
            c.Line(4, 6, 6, 9, Hex(0xF2D8A8)); c.Line(7, 5, 9, 8, Hex(0xF2D8A8));
            c.Set(3, 7, Color.White); c.Set(8, 4, Color.White); c.Set(5, 5, Hex(0xFFF2D8));
            c.Ellipse(12, 10, 2.6f, 4.2f, crust);
            c.Ellipse(12.3f, 10, 1.8f, 3.3f, crumb);
            c.Set(12, 9, Hex(0xD9B87C)); c.Set(13, 11, Hex(0xD9B87C)); c.Set(12, 12, Hex(0xD9B87C));
        });

        // The masterhammer: a head of old blue steel with a diamond in its heart.
        Add(Heirlooms.Hammer, c =>
        {
            Color l = Hex(0xDDE8F4), m = Hex(0x8E9DB8), d = Hex(0x4C5870);
            c.Line(2, 14, 9, 7, Hex(0x5E3A20), 2);
            c.Line(2, 13, 8, 7, Hex(0xA8723F));
            foreach (int k in new[] { 0, 2, 4 }) c.Set(3 + k, 12 - k, GoldM);
            c.Poly(m, new Vector2(4, 4), new Vector2(8, 0), new Vector2(15, 7), new Vector2(11, 11));
            c.Line(4, 4, 8, 0, l); c.Line(8, 0, 14, 6, l);
            c.Line(5, 6, 11, 11, d); c.Line(12, 10, 15, 7, d);
            c.Line(6, 3, 12, 9, GoldD);
            c.Rect(9, 4, 2, 3, Hex(0x9CE8FF)); c.Set(9, 4, Color.White); c.Set(10, 6, Hex(0x4CB0E0)); c.Set(8, 5, GoldL); c.Set(11, 5, GoldL);
            Glint(c, 13, 13, Hex(0xBFE8FF));
        });

        // The smallest of the waystones: it fits in a pocket, and its rune is awake.
        Add(Heirlooms.Stone, c =>
        {
            Color l = Hex(0xB4BAC8), m = Hex(0x858C9E), d = Hex(0x565C70);
            c.Poly(m, new Vector2(5, 3), new Vector2(8, 1), new Vector2(11, 3), new Vector2(13, 9), new Vector2(12, 14), new Vector2(4, 14), new Vector2(3, 9));
            c.Line(5, 3, 3, 9, l); c.Line(5, 3, 8, 1, l); c.VLine(4, 9, 12, l);
            c.Line(11, 4, 12, 9, d); c.HLine(5, 11, 13, d); c.VLine(12, 9, 13, d);
            Color rune = Hex(0x7FF0E0), hot = Hex(0xE4FFFA);
            c.VLine(8, 4, 11, rune); c.Line(8, 6, 6, 8, rune); c.Line(8, 6, 10, 8, rune); c.Set(8, 6, hot); c.Set(8, 5, hot); c.Set(6, 11, rune); c.Set(10, 11, rune);
        });

        // Grandfather's bow: dark yew, a silk string, and an arrow on it.
        Add(Heirlooms.Bow, c =>
        {
            Color l = Hex(0xC08A50), m = Hex(0x8A5428), d = Hex(0x55301A);
            c.Line(4, 1, 9, 2, m, 2); c.Line(9, 2, 13, 6, m, 2); c.Line(13, 6, 14, 11, m, 2);
            c.Line(5, 1, 9, 1, l); c.Line(10, 2, 13, 5, l);
            c.Set(3, 1, d); c.Set(14, 12, d); c.Set(14, 13, d);
            c.Rect(10, 4, 2, 2, Hex(0xB23A32));
            c.Line(4, 3, 13, 12, Hex(0xF4F0E6));
            c.Line(2, 14, 11, 5, Hex(0xD9B47A)); c.Set(12, 4, MetalLight); c.Set(13, 3, MetalLight); c.Set(13, 4, Metal);
            c.Set(1, 14, Hex(0xE8E0CF)); c.Set(2, 15, Hex(0xE8E0CF)); c.Set(3, 14, Hex(0xE8E0CF)); c.Set(2, 13, Hex(0xE8E0CF));
        });

        // The badger whistle: carved from a root, striped like whoever comes to it.
        Add(Heirlooms.Whistle, c =>
        {
            Color dark = Hex(0x3E3A40), pale = Hex(0xF2ECE2), wood = Hex(0xA8723F);
            c.Poly(wood, new Vector2(1, 8), new Vector2(9, 5), new Vector2(14, 6.5f), new Vector2(14, 10), new Vector2(9, 12), new Vector2(1, 11));
            c.Line(2, 8, 9, 5, WoodHi); c.HLine(9, 13, 11, WoodDark); c.HLine(2, 8, 11, WoodDark);
            c.Rect(9, 6, 5, 5, pale); c.HLine(9, 13, 7, dark); c.HLine(9, 13, 9, dark); c.Set(14, 8, dark); c.Set(12, 7, Color.White);
            c.Rect(4, 7, 2, 1, Hex(0x2A1A10));
            c.Line(2, 12, 5, 15, Hex(0xB23A32)); c.Line(6, 15, 9, 13, Hex(0xB23A32)); c.Set(1, 11, GoldM);
        });

        // Wyn's shield: blue and silver, and the dent.
        Add(Heirlooms.Shield, c =>
        {
            Color rim = Hex(0xD4DBE3), rimD = Hex(0x7E8896), blue = Hex(0x3E5E9E), blueL = Hex(0x6E92D0), blueD = Hex(0x28406E);
            c.Ellipse(7.5f, 7.5f, 7, 7, rimD);
            c.Ellipse(7.2f, 7.2f, 6.6f, 6.6f, rim);
            c.Ball(7.5f, 7.5f, 5.4f, 5.4f, blueL, blue, blueD);
            c.Line(7, 3, 7, 12, GoldM); c.Line(3, 7, 12, 7, GoldM); c.Line(8, 3, 8, 12, GoldD);
            c.Ball(7.5f, 7.5f, 2, 2, GoldL, GoldM, GoldD);
            // The dent, on the side where the blow came from.
            c.Ellipse(11.5f, 4, 1.8f, 1.5f, blueD); c.Set(12, 5, blueL); c.Set(13, 4, rimD); c.Set(11, 3, Hex(0x1E2E50)); c.Set(10, 5, blueL);
        });

        // Dawnbreaker: the blade is the sky just before the sun, and the sun is in its hilt.
        (Color L, Color M, Color D, Color Grip) dawn = (Hex(0xFFFDF0), Hex(0xFFE6A0), Hex(0xF2A860), Hex(0x7A3A4A));
        SwordColours[Heirlooms.Dawn] = dawn;
        Add(Heirlooms.Dawn, c =>
        {
            PaintSword(c, dawn.L, dawn.M, dawn.D, dawn.Grip);
            c.Ball(4.5f, 10.5f, 2, 2, Color.White, Hex(0xFFD86A), Hex(0xF08A3A));
            c.Set(1, 8, Hex(0xFFD86A)); c.Set(7, 14, Hex(0xFFD86A));
            Glint(c, 11, 4, Hex(0xFFF2B8));
        });

        // The little moon in its sling, with one eye open.
        Add(Heirlooms.Moon, c =>
        {
            PaintLittleMoon(c, 8, 7, 0);
            c.Line(1, 9, 5, 14, Hex(0xC9B8E8)); c.Line(14, 9, 11, 14, Hex(0x9E8AC8)); c.HLine(5, 11, 14, Hex(0xB8A6DC)); c.HLine(6, 10, 15, Hex(0x8A78B4));
        });

        // The broom: mithril in the stick, silk round the bristles, and all of them combed.
        Add(Heirlooms.Broom, c =>
        {
            // A long thin stick, and a wide fan of straw at the end of it.
            for (int i = 0; i < 8; i++)
            {
                c.Set(14 - i, 1 + i, i is 2 or 3 or 5 ? Hex(0xDFFBFF) : Hex(0xB88F60));
                c.Set(15 - i, 1 + i, Hex(0x7A5638));
            }
            Color s = Hex(0xE0B45A), sl = Hex(0xF8DC94), sd = Hex(0xA87A30);
            c.Poly(s, new Vector2(5.5f, 7), new Vector2(9, 10.5f), new Vector2(9.5f, 15), new Vector2(5, 15.5f), new Vector2(0.5f, 11), new Vector2(1, 6.5f));
            c.Line(5, 8, 1, 8, sl); c.Line(6, 9, 1, 11, sl); c.Line(6, 10, 3, 13, sd); c.Line(7, 10, 5, 14, sl); c.Line(8, 11, 7, 15, sd); c.Line(5, 9, 2, 10, sd);
            foreach (var (x, y) in new[] { (0, 9), (1, 12), (3, 14), (6, 15), (8, 15) }) c.Set(x, y, Color.Transparent);
            c.Line(5, 6, 9, 10, Hex(0xB39AE0)); c.Line(6, 6, 9, 9, Hex(0x8A6CC8)); c.Set(5, 6, Hex(0xE4D8FF)); c.Set(6, 7, Hex(0xE4D8FF));
        });

        // Eleven bells round a red hoop, no two the same, and silk stretched over it.
        Add(Heirlooms.Bells, c =>
        {
            Color red = Hex(0xC23A34), redL = Hex(0xE8685A), redD = Hex(0x7E1E22);
            c.Ellipse(7.5f, 7.5f, 6.4f, 6.4f, red);
            c.Ellipse(7.5f, 7.5f, 4.9f, 4.9f, Hex(0xF4E8CE));
            c.Ellipse(6.6f, 6.4f, 2.6f, 2.2f, Hex(0xFFF8E8));
            for (int i = 0; i < 40; i++)
            {
                float a = i * MathF.Tau / 40, up = MathF.Sin(a);
                c.Set((int)(7.5f + MathF.Cos(a) * 5.7f), (int)(7.5f + up * 5.7f), up < -0.4f ? redL : up > 0.5f ? redD : red);
            }
            for (int i = 0; i < 11; i++)
            {
                float a = i * MathF.Tau / 11 - 1.2f;
                int x = (int)(7.5f + MathF.Cos(a) * 6.4f), y = (int)(7.5f + MathF.Sin(a) * 6.4f);
                c.Set(x, y, i % 3 == 0 ? GoldL : i % 3 == 1 ? GoldM : Hex(0xE8EEF4));
                if (i % 2 == 0) c.Set(x, Math.Min(15, y + 1), GoldD);
            }
            c.Line(3, 13, 1, 15, Hex(0x3E78C0)); c.Line(5, 14, 5, 15, Hex(0xF2C14E));
        });

        // The second fiddle: three-quarter size, dark at the edges, with its bow, and teeth marks by the scroll.
        Add(Heirlooms.Fiddle, c =>
        {
            Color l = Hex(0xE09A54), m = Hex(0xB4602A), d = Hex(0x6E3216), ebony = Hex(0x2E1A10);
            c.Line(1, 3, 12, 14, Hex(0xF2E6C8)); c.Line(2, 3, 13, 14, Hex(0x6A3A1C));
            c.Ellipse(5, 11, 3.6f, 3.4f, d); c.Ellipse(8, 7.6f, 2.8f, 2.7f, d);
            c.Ellipse(4.8f, 10.8f, 2.9f, 2.7f, m); c.Ellipse(7.8f, 7.4f, 2.1f, 2, m);
            c.Set(3, 10, l); c.Set(4, 9, l); c.Set(7, 6, l); c.Set(4, 10, l);
            c.Line(7, 9, 12, 4, ebony, 2); c.Line(4, 12, 12, 4, Hex(0xE8DCC0));
            c.Set(13, 3, d); c.Set(14, 2, m); c.Set(13, 2, m); c.Set(14, 3, d); c.Set(12, 2, ebony); c.Set(14, 4, ebony);
            c.Set(5, 8, ebony); c.Set(7, 10, ebony);
        });

        // What grows on two of them.
        Add(Heirlooms.GoldenTurnip, c =>
        {
            PaintGoldenTurnip(c, 8, 9.5f, 1);
            Glint(c, 13, 5, GoldL);
        });
        Add(Heirlooms.GoldenBean, c =>
        {
            c.Ellipse(6.5f, 7.5f, 4.6f, 3.8f, GoldD); c.Ellipse(9.5f, 9.5f, 4.4f, 3.6f, GoldD);
            c.Ellipse(6.3f, 7.1f, 4.1f, 3.2f, GoldM); c.Ellipse(9.3f, 9.1f, 3.9f, 3, GoldM);
            c.Ellipse(9, 5.2f, 2, 1.2f, Color.Transparent);
            c.Line(4, 5, 6, 4, GoldL); c.Set(4, 6, Color.White); c.Set(5, 5, Color.White);
            c.HLine(7, 9, 11, GoldD); c.Set(7, 8, Hex(0x8A5A14)); c.Set(8, 7, Hex(0x8A5A14));
            Glint(c, 13, 4, GoldL);
        });
        Add("golden_beans", c =>
        {
            Color pot = Hex(0x9A4A2E), potL = Hex(0xC87048), potD = Hex(0x5E2A1A);
            c.Rect(2, 7, 12, 6, pot); c.HLine(3, 12, 13, potD); c.HLine(4, 11, 14, potD); c.VLine(2, 8, 11, potL); c.VLine(3, 8, 12, potL); c.VLine(13, 8, 11, potD);
            c.HLine(1, 14, 6, potL); c.HLine(1, 14, 7, potD);
            c.Ellipse(7.5f, 5, 5.5f, 2.4f, GoldD);
            foreach (var (x, y) in new[] { (4, 4), (7, 3), (10, 4), (6, 5), (9, 5), (12, 5), (3, 5) }) { c.Set(x, y, GoldM); c.Set(x + 1, y, GoldL); }
            c.Set(8, 1, Hex(0xE8E8F0)); c.Set(5, 2, Hex(0xE8E8F0)); c.Set(11, 1, Hex(0xE8E8F0));
        });
    }

    /// <summary>The little moon: a crescent with a shy face. lids: 0 awake, 1 blinking, 2 asleep.</summary>
    static void PaintLittleMoon(Canvas c, float cx, float cy, int lids)
    {
        Color l = Hex(0xFFFBE4), m = Hex(0xF6E8A8), d = Hex(0xD8BC6E);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy > 5.6f * 5.6f) continue;
                float ex = dx - 3.6f, ey = dy + 1.6f;
                if (ex * ex + ey * ey < 3.9f * 3.9f) continue;
                float light = -(dx * 0.6f + dy * 0.7f);
                c.Set(x, y, light > 2 ? l : light < -2.2f ? d : m);
            }
        int fx = (int)cx - 3, fy = (int)cy;
        var ink = Hex(0x6A4A2A);
        if (lids == 0) { c.Set(fx, fy, ink); c.Set(fx, fy + 1, ink); c.Set(fx + 2, fy + 1, ink); }
        else { c.HLine(fx - 1, fx, fy + 1, ink); if (lids == 1) c.Set(fx + 2, fy + 1, ink); }
        c.Set(fx + 1, fy + 3, Hex(0xC8784A));
        c.Set(fx - 1, fy + 2, Hex(0xF2A890)); c.Set(fx + 3, fy + 3, Hex(0xF2A890));
    }

    /// <summary>The little moon by the farmer's shoulder: awake, blinking, asleep.</summary>
    public static Sprite[] LittleMoon = Array.Empty<Sprite>();

    static void PaintGoldenTurnip(Canvas c, float cx, float cy, float size)
    {
        c.Ball(cx, cy, 5 * size, 4.6f * size, GoldL, GoldM, GoldD);
        c.VLine((int)cx, (int)(cy + 4 * size), (int)(cy + 5.6f * size), GoldD);
        c.Set((int)(cx - 2 * size), (int)(cy - 2 * size), Color.White);
        c.HLine((int)(cx - 2 * size), (int)(cx + 2 * size), (int)(cy - 4 * size), Hex(0xE88AC0));
        Color g = Hex(0x5EA84A), gl = Hex(0x9CDC6A);
        int top = (int)(cy - 4.6f * size);
        c.Line((int)cx, top, (int)cx - 3, top - 3, g); c.Line((int)cx, top, (int)cx, top - 4, gl); c.Line((int)cx, top, (int)cx + 3, top - 3, g);
        c.Set((int)cx - 4, top - 3, gl); c.Set((int)cx + 4, top - 3, gl);
    }

    // ───────────────────────── On the farm ─────────────────────────

    static void BuildHeirloomPlaceables(Action<string, Canvas[]> add)
    {
        add(Heirlooms.Crate, new[] { MakeOwnCrate() });
        add(Heirlooms.Turnip, Enumerable.Range(0, TurnipLooks * 2).Select(i => MakeTurnipPlant(i / 2, i % 2 == 1)).ToArray());
        add(Heirlooms.Everbloom, Enumerable.Range(0, BloomFrames).Select(MakeEverbloom).ToArray());
        add(Heirlooms.Bean, Enumerable.Range(0, StalkLooks * 2).Select(i => MakeBeanstalk(i / 2, i % 2)).ToArray());
        add(Heirlooms.Lighthouse, Enumerable.Range(0, LighthouseFrames).Select(MakeLighthouse).ToArray());

        // For the bag: a gold seed on a fold of paper, and a bean that's leaning.
        void Icon(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        Icon(Heirlooms.Turnip, c =>
        {
            c.Poly(Hex(0xEFE2C2), new Vector2(2, 5), new Vector2(12, 3), new Vector2(14, 13), new Vector2(4, 15));
            c.Line(7, 4, 9, 14, Hex(0xD0BE94)); c.Line(2, 5, 4, 14, Hex(0xFFF8E4));
            c.Ball(8, 9, 2.8f, 2.2f, GoldL, GoldM, GoldD);
            c.Set(7, 8, Color.White); c.Set(12, 6, GoldL); c.Set(4, 11, GoldL);
        });
        Icon(Heirlooms.Bean, c =>
        {
            Color g = Hex(0x5EA84A), gl = Hex(0x9CDC6A), gd = Hex(0x37702E);
            c.Ellipse(7, 10, 4.6f, 3.6f, gd); c.Ellipse(6.7f, 9.6f, 4, 3, g); c.Ellipse(8.5f, 8, 1.8f, 1, gd);
            c.Line(4, 8, 6, 7, gl); c.Set(4, 9, Color.White);
            c.Line(9, 7, 11, 3, gl); c.Set(12, 2, gl); c.Set(13, 3, g); c.Set(10, 4, g); c.Set(12, 5, gl);
        });

        Icon(Heirlooms.Lighthouse, c =>
        {
            Color w = Hex(0xF0EADC), ws = Hex(0xB8B4B8), b = Hex(0x3E6CA8), bs = Hex(0x274874);
            c.Poly(w, new Vector2(5.5f, 6), new Vector2(10.5f, 6), new Vector2(12, 15), new Vector2(4, 15));
            c.Rect(5, 8, 6, 2, b); c.Rect(4, 12, 8, 2, b); c.VLine(10, 7, 14, ws); c.VLine(10, 8, 9, bs); c.VLine(11, 12, 13, bs);
            c.Rect(5, 3, 6, 3, Hex(0xFFE9A0)); c.Set(7, 4, Color.White); c.Set(8, 4, Color.White); c.HLine(4, 11, 6, Hex(0x3A4254));
            c.HLine(5, 10, 2, b); c.HLine(6, 9, 1, b); c.Set(7, 0, GoldL); c.Set(8, 0, GoldM); c.Set(5, 3, Hex(0x3A4254)); c.Set(10, 3, Hex(0x3A4254));
            c.Set(7, 14, Hex(0x5A3A22)); c.Set(8, 14, Hex(0x5A3A22));
        });

        LittleMoon = Enumerable.Range(0, 3).Select(i =>
        {
            var c = new Canvas(14, 14);
            PaintLittleMoon(c, 7, 7, i);
            c.Outline(Hex(0x8A6E3A));
            return Bake(c, $"little_moon{i}");
        }).ToArray();
    }

    /// <summary>How many steps the lighthouse's lens goes round in, and how high up its light is, over the foot of it.</summary>
    public const int LighthouseFrames = 16, LighthouseLight = 62;

    /// <summary>The small lighthouse: ninety-one stones, whitewashed, with two blue bands, and a gold ball that isn't for anything.</summary>
    static Canvas MakeLighthouse(int turn)
    {
        const int w = 32, h = 78;
        var c = new Canvas(w, h);
        Color wall = Hex(0xECE6DA), wallL = Hex(0xFFFDF4), wallD = Hex(0xBDB6B8), wallDD = Hex(0x8C8896);
        Color blue = Hex(0x3E6CA8), blueL = Hex(0x6C98CE), blueD = Hex(0x284A78), iron = Hex(0x3A4254), ironL = Hex(0x66708A);
        const float mid = 16;
        // Rough stones at its foot, with grass between them.
        foreach (var (x, y, rx, ry) in new[] { (6f, 74f, 4.5f, 3f), (26f, 74f, 4.5f, 3f), (11f, 75.5f, 5f, 2.4f), (21f, 75.5f, 5f, 2.4f) })
        {
            c.Ellipse(x, y, rx, ry, Hex(0x6E6E7E)); c.Ellipse(x - 0.5f, y - 0.8f, rx - 1, ry - 1, Hex(0x9696A4)); c.Set((int)x - 2, (int)y - 2, Hex(0xBCBCC8));
        }
        // The tower, narrower the higher it goes.
        for (int y = 24; y <= 74; y++)
        {
            float half = 5.4f + (y - 24) * 0.082f;
            bool band = y is >= 34 and <= 42 or >= 54 and <= 62;
            for (int x = (int)MathF.Ceiling(mid - half); x < mid + half; x++)
            {
                float s = (x + 0.5f - mid) / half;
                var col = band ? (s < -0.55f ? blueL : s > 0.45f ? blueD : blue) : s < -0.6f ? wallL : s > 0.72f ? wallDD : s > 0.35f ? wallD : wall;
                // The courses of stone, seen a little through the wash.
                if ((y - 24) % 5 == 4) col = col.Mul(0.9f);
                else if (((int)(x + (y - 24) / 5 * 3) % 6) == 0 && Noise.Hash(x, y / 5, 9) > 0.45f) col = col.Mul(0.93f);
                c.Set(x, y, col);
            }
        }
        // Moss on the shaded side of its foot, a door with a lintel, and two small windows.
        foreach (var (x, y) in new[] { (9, 72), (10, 73), (22, 70), (23, 72), (21, 73), (22, 73) }) c.Set(x, y, Hex(0x6E9A54));
        c.Rect(13, 65, 6, 10, Hex(0x5A3A22)); c.VLine(15, 66, 74, Hex(0x7A5232)); c.VLine(17, 66, 74, Hex(0x432A18));
        c.HLine(12, 19, 64, wallDD); c.HLine(13, 18, 63, wallD); c.Set(17, 70, GoldL);
        foreach (int y in new[] { 47, 29 }) { c.Rect(15, y, 3, 4, Hex(0xFFD98A)); c.HLine(14, 18, y - 1, wallDD); c.VLine(16, y, y + 3, Hex(0x8A6A3A)); c.HLine(14, 18, y + 4, wallL); }
        // The gallery: a ledge on brackets, with a railing.
        c.Rect(8, 22, 16, 2, iron); c.HLine(8, 23, 22, ironL); c.Set(10, 24, iron); c.Set(21, 24, iron); c.Set(11, 25, iron); c.Set(20, 25, iron);
        c.HLine(8, 23, 18, ironL);
        // The lamp room: glass all round, and the lens in it, going round.
        c.Rect(11, 11, 10, 11, Hex(0xBFD8E4));
        float a = turn * MathF.Tau / LighthouseFrames, front = MathF.Sin(a), side = MathF.Cos(a);
        var glow = Color.Lerp(Hex(0xF2C870), Color.White, Math.Max(0, front));
        c.Rect(12, 12, 8, 9, Color.Lerp(Hex(0xD8B878), Hex(0xFFF2C0), 0.5f + 0.5f * front));
        float lx = mid + side * 2.6f, wide = 1.2f + 1.9f * MathF.Abs(front);
        c.Ellipse(lx, 16.5f, wide, 3.6f, front > -0.35f ? glow : Hex(0xE0A850));
        if (front > 0) c.Ellipse(lx, 16.5f, wide * 0.5f, 2.2f, Color.White);
        foreach (int x in new[] { 11, 20 }) c.VLine(x, 11, 21, iron);
        c.Set(14, 11, iron); c.Set(17, 11, iron); c.HLine(11, 20, 11, iron);
        for (int x = 8; x <= 23; x += 3) c.VLine(x, 18, 21, ironL);
        // The dome, and the ball he polished every Sunday.
        for (int y = 4; y <= 10; y++)
        {
            float half = 6.6f * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((10.5f - y) / 7.2f, 2)));
            for (int x = (int)MathF.Ceiling(mid - half); x < mid + half; x++) c.Set(x, y, x < mid - half * 0.4f ? blueL : x > mid + half * 0.4f ? blueD : blue);
        }
        c.HLine(9, 22, 10, blueD);
        c.Ball(16, 2.4f, 2.1f, 2.1f, GoldL, GoldM, GoldD);
        c.Set(15, 1, Color.White);
        c.Outline(Outline);
        return c;
    }

    /// <summary>A crate for the yard: dovetailed corners, brass hinges, and a turnip painted on its front.</summary>
    static Canvas MakeOwnCrate()
    {
        var c = new Canvas(22, 20);
        // The box, in three boards.
        c.Rect(1, 8, 20, 11, Wood);
        c.HLine(1, 20, 11, WoodDark); c.HLine(1, 20, 15, WoodDark);
        c.HLine(1, 20, 12, WoodLight); c.HLine(1, 20, 16, WoodLight); c.HLine(1, 20, 8, WoodLight);
        for (int x = 3; x < 20; x += 5) { c.Set(x, 10, Wood.Mul(0.86f)); c.Set(x + 2, 14, Wood.Mul(0.86f)); c.Set(x + 1, 18, WoodDark); }
        // Dovetails, light into dark, at both corners.
        for (int y = 8; y < 19; y++)
        {
            bool tail = y / 2 % 2 == 0;
            c.Set(1, y, tail ? WoodHi : WoodDark); c.Set(2, y, tail ? WoodHi : Wood);
            c.Set(20, y, tail ? WoodLight : WoodDark); c.Set(19, y, tail ? WoodLight : Wood.Mul(0.9f));
        }
        // The lid, standing over a little, with the light on it.
        c.Rect(0, 3, 22, 5, WoodLight);
        c.HLine(0, 21, 3, WoodHi); c.HLine(0, 21, 4, WoodHi); c.HLine(0, 21, 7, WoodDark);
        c.HLine(4, 17, 5, WoodLight.Mul(0.9f));
        // Maren's hinges, and a slot to drop things in.
        foreach (int x in new[] { 3, 16 }) { c.Rect(x, 3, 3, 4, GoldM); c.HLine(x, x + 2, 3, GoldL); c.Set(x + 1, 5, GoldD); }
        c.Rect(8, 4, 6, 1, Hex(0x3A2212));
        // The turnip on the front.
        c.Ball(10.8f, 13.6f, 3.2f, 2.9f, Color.White, Hex(0xF2E4EC), Hex(0xC8A8BC));
        c.HLine(9, 12, 11, Hex(0xC05A98)); c.HLine(8, 13, 12, Hex(0xD884B4));
        c.Set(10, 10, Hex(0x5EA84A)); c.Set(9, 9, Hex(0x5EA84A)); c.Set(11, 9, Hex(0x7CC45A)); c.Set(12, 10, Hex(0x5EA84A)); c.Set(10, 17, Hex(0xC8A8BC));
        return c;
    }

    /// <summary>The golden turnip in its own small mound of earth: from a seed to a gold crown pushing out of the ground.</summary>
    static Canvas MakeTurnipPlant(int look, bool wet)
    {
        var c = new Canvas(18, 24);
        Color earth = wet ? Hex(0x5A3A26) : Hex(0x8A6040), earthL = wet ? Hex(0x74503A) : Hex(0xAC8058), earthD = wet ? Hex(0x3E2618) : Hex(0x64432C);
        c.Ellipse(9, 20.5f, 8, 2.9f, earthD);
        c.Ellipse(9, 20, 7.4f, 2.5f, earth);
        c.HLine(4, 9, 18, earthL); c.Set(12, 19, earthL); c.Set(5, 21, earthD); c.Set(12, 21, earthD);
        Color g = Hex(0x4E9A44), gl = Hex(0x92D468), gd = Hex(0x2E6A30);
        void Leaf(float x1, float y1, int fat)
        {
            // An arching leaf from the crown, lighter along its rib, with gold at its tip.
            var a = new Vector2(9, 18); var b = new Vector2(x1, y1);
            var mid = (a + b) / 2 + new Vector2(0, -2.5f);
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                var p = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
                float w = fat * MathF.Sin(MathF.PI * Math.Clamp(t * 0.9f + 0.1f, 0, 1));
                c.Ellipse(p.X, p.Y, 0.6f + w * 0.55f, 0.6f + w * 0.45f, t > 0.55f ? g : gd);
            }
            for (int i = 3; i <= 13; i++)
            {
                float t = i / 14f;
                var p = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
                c.Set((int)p.X, (int)p.Y, gl);
            }
            c.Set((int)x1, (int)y1, GoldL);
        }
        switch (look)
        {
            case 0:
                c.Set(9, 18, GoldM); c.Set(10, 18, GoldD); c.Set(9, 17, GoldL);
                break;
            case 1:
                c.VLine(9, 14, 18, g); c.Line(9, 14, 6, 12, gl); c.Line(9, 14, 12, 12, g); c.Set(5, 12, gl); c.Set(13, 12, GoldL);
                break;
            case 2:
                Leaf(4, 10, 2); Leaf(14, 10, 2); Leaf(9, 7, 2);
                break;
            case 3:
                Leaf(2, 9, 3); Leaf(16, 9, 3); Leaf(6, 4, 3); Leaf(12, 4, 3);
                c.Ellipse(9, 18, 3.6f, 1.8f, GoldM); c.HLine(7, 10, 17, GoldL);
                break;
            default:
                Leaf(1, 7, 3); Leaf(17, 7, 3); Leaf(5, 2, 3); Leaf(13, 2, 3); Leaf(9, 1, 2);
                c.Ball(9, 17, 5.4f, 3.9f, GoldL, GoldM, GoldD);
                c.HLine(7, 11, 13, Hex(0xE88AC0));
                c.Set(6, 15, Color.White); c.Set(7, 15, Color.White); c.Set(6, 16, Color.White);
                c.Ellipse(9, 21, 7.2f, 1.5f, earth); c.HLine(4, 8, 20, earthL);
                break;
        }
        return c;
    }

    static Color Hue(float h, float s, float v)
    {
        h = (h - MathF.Floor(h)) * 6;
        int i = (int)h;
        float f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        var (r, g, b) = i switch { 0 => (v, t, p), 1 => (q, v, p), 2 => (p, v, t), 3 => (p, q, v), 4 => (t, p, v), _ => (v, p, q) };
        return new Color(r, g, b);
    }

    /// <summary>The colour the everbloom is at a moment, for its light as well.</summary>
    public static Color BloomColor(float time) => Hue(time / (BloomFrames * 0.55f), 0.42f, 1f);

    /// <summary>The everbloom in its pot. It isn't any colour: it's all of them, one after the other.</summary>
    static Canvas MakeEverbloom(int f)
    {
        var c = new Canvas(20, 27);
        // The pot, with the corner of a label.
        Color clay = Hex(0xB8623E), clayL = Hex(0xE08E62), clayD = Hex(0x7A3A24);
        c.Poly(clay, new Vector2(5, 19), new Vector2(15, 19), new Vector2(13.5f, 26), new Vector2(6.5f, 26));
        c.Rect(4, 18, 12, 2, clayL); c.HLine(4, 15, 20, clayD); c.VLine(6, 21, 24, clayL); c.VLine(13, 21, 25, clayD); c.HLine(7, 12, 25, clayD);
        c.Rect(14, 21, 3, 3, Hex(0xF4EAD0)); c.HLine(14, 16, 23, Hex(0xC8B890)); c.Set(13, 21, Hex(0xB23A32));
        c.HLine(5, 14, 18, Hex(0x4A2E1E));
        // Stem and leaves.
        Color g = Hex(0x4A9A56), gl = Hex(0x94DCA0), gd = Hex(0x2C6A40);
        c.VLine(10, 10, 18, g); c.VLine(9, 12, 18, gd);
        c.Line(10, 16, 14, 13, g); c.Line(11, 16, 15, 13, gl); c.Set(16, 12, gl);
        c.Line(9, 15, 5, 13, g); c.Line(9, 16, 5, 14, gd); c.Set(4, 12, gl); c.Set(5, 13, gl);
        // Eight petals, each a step further round the rainbow than the one before.
        float turn = f / (float)BloomFrames;
        for (int ring = 0; ring < 2; ring++)
            for (int k = 0; k < 8; k++)
            {
                float a = (k + ring * 0.5f) * MathF.Tau / 8;
                float r = ring == 0 ? 6 : 3.6f;
                var hue = Hue(turn + k / 24f + ring * 0.12f, ring == 0 ? 0.5f : 0.32f, ring == 0 ? 0.95f : 1);
                float px = 10 + MathF.Cos(a) * r, py = 7.8f + MathF.Sin(a) * r * 0.86f;
                c.Ellipse(px, py, 2.3f, 2, hue.Mul(MathF.Sin(a) > 0.3f ? 0.86f : 1));
                c.Set((int)(10 + MathF.Cos(a) * (r + 1)), (int)(7.8f + MathF.Sin(a) * (r + 1) * 0.86f), Color.Lerp(hue, Color.White, 0.55f));
            }
        c.Ball(10, 7.8f, 2.2f, 2, Color.White, Hex(0xFFF2B0), Hex(0xF2C14E));
        // A drop of dew that never quite falls.
        var (dx, dy) = (f % 4) switch { 0 => (4, 6), 1 => (15, 5), 2 => (7, 2), _ => (13, 11) };
        c.Set(dx, dy, Color.White);
        return c;
    }

    /// <summary>The beanstalk: a coil the first day, over your head the next, and past the roof on the third; then with gold in its pods.</summary>
    static Canvas MakeBeanstalk(int look, int sway)
    {
        int h = look switch { 0 => 16, 1 => 34, 2 => 66, _ => 118 };
        const int w = 34;
        var c = new Canvas(w, h);
        Color g = Hex(0x4E9A44), gl = Hex(0x8ED066), gd = Hex(0x2C6630), gdd = Hex(0x1E4A26);
        float mid = w / 2f;
        float thick = look switch { 0 => 1.1f, 1 => 1.8f, 2 => 2.6f, _ => 3.4f };
        // Where one strand of it is at a height (0 at the ground): two of them wind round each other.
        float Wind(float up, int strand)
        {
            float k = up / h, lean = sway == 0 ? 0 : MathF.Sin(k * 2.2f) * k * 1.6f;
            return mid + MathF.Sin(up * 0.16f + strand * MathF.PI) * (thick * 0.9f + 0.4f) * (1 - k * 0.45f) + MathF.Sin(up * 0.045f) * 2.2f * k + lean;
        }
        if (look == 0)
        {
            // A fat coil, just out of the ground.
            c.Ellipse(mid, 14, 6, 1.6f, Hex(0x64432C)); c.HLine(13, 18, 13, Hex(0x8A6040));
            c.VLine(17, 7, 13, g); c.VLine(16, 8, 13, gd);
            c.Line(17, 7, 20, 4, gl); c.Line(20, 4, 22, 6, g); c.Set(21, 7, g); c.Set(20, 6, gl);
            c.Line(16, 9, 12, 7, gl); c.Set(11, 7, g); c.Set(12, 8, g);
            return c;
        }
        // The roots, humped out of the earth.
        c.Ellipse(mid, h - 2, 9, 1.8f, Hex(0x64432C));
        foreach (int s in new[] { -1, 1 }) c.Line((int)mid, h - 5, (int)mid + s * (5 + look), h - 2, gd, 2);
        for (int back = 0; back < 2; back++)
            for (int y = h - 3; y >= 3; y--)
            {
                float up = h - y;
                for (int strand = 0; strand < 2; strand++)
                {
                    bool behind = MathF.Cos(up * 0.16f + strand * MathF.PI) < 0;
                    if (behind != (back == 0)) continue;
                    float x = Wind(up, strand), r = MathF.Max(0.9f, thick * 0.62f * (1 - up / h * 0.55f));
                    for (int px = (int)MathF.Floor(x - r); px <= (int)MathF.Ceiling(x + r); px++)
                    {
                        float d = (px + 0.5f - x) / r;
                        if (MathF.Abs(d) > 1) continue;
                        c.Set(px, y, behind ? (d < 0 ? gd : gdd) : d < -0.35f ? gl : d > 0.4f ? gd : g);
                    }
                }
            }
        // Leaves as big as plates, left and right in turn, hanging a little.
        int leaves = look switch { 1 => 3, 2 => 6, _ => 11 };
        for (int i = 0; i < leaves; i++)
        {
            float up = 8 + i * (h - 14f) / leaves;
            int side = i % 2 == 0 ? -1 : 1;
            float x0 = Wind(up, 0), y0 = h - up, size = (look == 1 ? 3.2f : 5) * (1 - up / h * 0.3f), droop = sway == 0 ? 0 : (i % 3 - 1) * 0.6f;
            float lx = x0 + side * (size + 2), ly = y0 - 1.5f + droop;
            c.Line((int)x0, (int)y0, (int)lx, (int)ly, gd);
            c.Poly(g, new Vector2(lx - side * size, ly), new Vector2(lx - side * size * 0.3f, ly - size * 0.62f), new Vector2(lx + side * size, ly + size * 0.35f), new Vector2(lx - side * size * 0.1f, ly + size * 0.6f));
            c.Line((int)(lx - side * size), (int)ly, (int)(lx + side * size * 0.8f), (int)(ly + size * 0.28f), gl);
            c.Set((int)(lx - side * size * 0.2f), (int)(ly - size * 0.45f), gl);
        }
        // The tip, still looking for something to hold on to.
        float tx = Wind(h - 3, 0);
        c.Line((int)tx, 4, (int)tx + 3, 1, gl); c.Set((int)tx + 4, 1, gl); c.Set((int)tx + 5, 2, g); c.Set((int)tx + 4, 3, g);
        if (look >= 3)
            for (int i = 0; i < 6; i++)
            {
                // The pods: green while they're filling, split and shining when they're ready.
                float up = 14 + i * 15;
                int side = i % 2 == 0 ? 1 : -1;
                int px = (int)(Wind(up, 1) + side * 5), py = (int)(h - up);
                c.Line((int)Wind(up, 1), py - 3, px, py - 3, gd);
                if (look == 3) { c.VLine(px, py - 2, py + 3, g); c.VLine(px + 1, py - 1, py + 3, gd); c.Set(px, py - 1, gl); }
                else
                {
                    c.VLine(px - 1, py - 2, py + 4, gd); c.VLine(px + 2, py - 1, py + 4, gd);
                    c.Rect(px, py - 1, 2, 2, GoldM); c.Rect(px, py + 2, 2, 2, GoldM);
                    c.Set(px, py - 1, Color.White); c.Set(px, py + 2, GoldL); c.Set(px + 1, py, GoldD); c.Set(px + 1, py + 3, GoldD);
                }
            }
        return c;
    }
}

/// <summary>The badger, the broom in the air and the bow in the hand: what's drawn of the special things while they're used.</summary>
public static partial class Sprites
{
    /// <summary>The young badger, facing right: standing, two steps of a trot, sitting, two of digging, and nose down.</summary>
    public static Sprite[] Badger = Array.Empty<Sprite>();

    /// <summary>The broom from the side (pointing right); and, seen from the front or behind, its far end, its nose and its bristles.</summary>
    public static Sprite BroomSide = null!, BroomFar = null!, BroomNose = null!, BroomTail = null!;

    /// <summary>The bow, pointing right and held by its middle: at rest, half drawn and drawn.</summary>
    public static Sprite[] BowDraw = Array.Empty<Sprite>();

    static void BuildHeirloomFigures()
    {
        Badger = Enumerable.Range(0, 7).Select(i => { var c = PaintBadger(i); c.Outline(Outline); return Bake(c, $"badger{i}"); }).ToArray();
        BowDraw = Enumerable.Range(0, 3).Select(i => Bake(PaintBow(i), $"bow{i}")).ToArray();
        Sprite Broom(string name, int w, int h, Action<Canvas> paint)
        {
            var c = new Canvas(w, h);
            paint(c);
            c.Outline(Outline);
            return Bake(c, name);
        }
        Color s = Hex(0xE0B45A), sl = Hex(0xF8DC94), sd = Hex(0x9A6E2A), wood = Hex(0x7A5438), woodL = Hex(0xB08860), silk = Hex(0xB39AE0), silkD = Hex(0x7A5AB8), silkL = Hex(0xE4D8FF), mith = Hex(0xBDEBF4);
        BroomSide = Broom("broom_side", 38, 13, c =>
        {
            // The stick, with a little rise to it, two mithril rings, and the bristles combed into a point.
            c.Line(11, 6, 26, 5, wood, 2); c.Line(26, 5, 36, 3, wood, 2);
            c.Line(11, 6, 26, 5, woodL); c.Line(26, 5, 35, 3, woodL);
            foreach (int x in new[] { 27, 31 }) { c.Set(x, 4, mith); c.Set(x, 5, mith); c.Set(x, 6, mith.Mul(0.7f)); }
            c.Poly(s, new Vector2(11, 3.5f), new Vector2(11, 9), new Vector2(6, 11), new Vector2(1, 10), new Vector2(0.5f, 7), new Vector2(2, 3), new Vector2(7, 2.5f));
            c.Line(10, 4, 3, 3, sl); c.Line(10, 5, 1, 6, sl); c.Line(10, 7, 2, 8, sd); c.Line(10, 8, 4, 10, sd);
            c.Rect(10, 3, 3, 7, silk); c.VLine(10, 3, 9, silkL); c.VLine(12, 3, 9, silkD);
        });
        BroomFar = Broom("broom_far", 17, 9, c =>
        {
            c.Poly(s, new Vector2(5, 8), new Vector2(12, 8), new Vector2(16, 2), new Vector2(11, 1), new Vector2(8, 0.5f), new Vector2(5, 1), new Vector2(1, 2));
            c.Line(6, 7, 3, 2, sl); c.Line(8, 7, 8, 1, sl); c.Line(10, 7, 13, 2, sd);
        });
        BroomNose = Broom("broom_nose", 7, 11, c =>
        {
            // Coming straight at us: short, thicker at the end, with the sawn face of it lit.
            c.Rect(2, 0, 3, 7, wood); c.VLine(2, 0, 6, woodL); c.HLine(2, 4, 3, mith.Mul(0.85f));
            c.Ellipse(3.5f, 7.5f, 2.4f, 2.2f, woodL); c.Ellipse(3.5f, 7.5f, 1.4f, 1.2f, Hex(0xE8CFA8)); c.Set(3, 7, wood);
        });
        BroomTail = Broom("broom_tail", 15, 12, c =>
        {
            c.Poly(s, new Vector2(5, 2), new Vector2(10, 2), new Vector2(13, 8), new Vector2(10, 11), new Vector2(4, 11), new Vector2(1.5f, 8));
            c.Line(6, 3, 3, 9, sl); c.Line(7, 3, 6, 10, sl); c.Line(8, 3, 9, 10, sd); c.Line(9, 3, 11, 8, sd);
            c.Rect(5, 0, 5, 3, silk); c.HLine(5, 9, 0, silkL); c.HLine(5, 9, 2, silkD);
        });
    }

    static Canvas PaintBow(int pull)
    {
        var c = new Canvas(16, 17);
        Color l = Hex(0xC08A50), m = Hex(0x8A5428), d = Hex(0x55301A), str = Hex(0xE4DCCB);
        // The harder it's pulled, the more the limbs give.
        int tip = pull == 0 ? 7 : pull == 1 ? 6 : 5, hand = pull == 0 ? tip : pull == 1 ? 4 : 1;
        c.Line(tip, 1, 9, 3, m, 2); c.Line(9, 3, 10, 6, m, 2); c.Line(10, 6, 10, 10, m, 2); c.Line(10, 10, 9, 13, m, 2); c.Line(9, 13, tip, 15, m, 2);
        c.Line(tip, 1, 9, 2, l); c.Line(10, 4, 11, 7, l);
        c.Set(tip, 1, d); c.Set(tip, 15, d);
        c.Rect(10, 7, 2, 3, Hex(0xB23A32));
        // Only the wood has a dark edge: the string and the arrow are too thin for one.
        c.Outline(Outline);
        c.Line(tip, 2, hand, 8, str); c.Line(hand, 8, tip, 14, str);
        if (pull > 0)
        {
            c.HLine(hand, 14, 8, Hex(0xE8C88C)); c.Set(15, 8, MetalLight); c.Set(14, 8, Metal);
            c.Set(hand, 7, Hex(0xF4EEE2)); c.Set(hand + 1, 7, Hex(0xF4EEE2)); c.Set(hand, 9, Hex(0xD8CEBC)); c.Set(hand + 1, 9, Hex(0xD8CEBC));
        }
        return c;
    }

    /// <summary>A young badger: low and round, grey as a stone wall, with his face striped black and white.</summary>
    static Canvas PaintBadger(int pose)
    {
        var c = new Canvas(24, 17);
        Color back = Hex(0x8A8692), light = Hex(0xC2BEC8), dark = Hex(0x2E2A34), white = Hex(0xFAF6EE), shade = Hex(0x5E5A68);
        void Leg(int x, int y0, int y1) { c.Rect(x, y0, 3, y1 - y0 + 1, dark); c.Set(x + 3, y1, dark); }
        void Head(int x, int y)
        {
            // A long white face, a black stripe through the eye right up to the ear, and a black nose at the end of it.
            c.Ellipse(x, y, 4.2f, 3.2f, white);
            c.Rect(x + 2, y, 5, 3, white);
            c.HLine(x + 2, x + 5, y + 3, Hex(0xD8D0C8));
            c.Line(x - 3, y - 2, x + 4, y, dark); c.Line(x - 3, y - 1, x + 3, y + 1, dark);
            c.Set(x + 2, y, Color.White);
            c.Set(x + 7, y, dark); c.Set(x + 7, y + 1, dark); c.Set(x + 6, y, dark);
            c.Rect(x - 3, y - 4, 2, 2, dark); c.Set(x - 3, y - 4, white);
        }
        switch (pose)
        {
            case 3:
                // Sitting up on his behind, front paws together.
                c.Ball(8, 11, 5.5f, 5, light, back, shade);
                c.Ball(11, 9.5f, 4, 5, light, back, shade);
                Leg(11, 12, 15); Leg(6, 14, 15);
                c.Set(2, 14, light); c.Set(1, 14, light); c.Set(2, 13, back);
                Head(14, 5);
                break;
            case 4 or 5:
                // Behind in the air, nose and paws in the hole.
                c.Ball(8, 8, 6.5f, 4.4f, light, back, shade);
                c.Ball(13, 10, 4.5f, 3.6f, light, back, shade);
                Leg(4, 11, 15); Leg(8, 11, 15);
                c.Set(1, 5, light); c.Set(0, 4, light); c.Set(1, 4, back);
                Head(16, pose == 4 ? 12 : 11);
                Leg(pose == 4 ? 14 : 17, 13, 15);
                break;
            default:
            {
                int step = pose is 1 or 2 ? pose : 0, bob = pose == 2 ? 1 : 0;
                c.Ball(9, 9 + bob, 7.6f, 4.4f, light, back, shade);
                c.HLine(4, 13, 13 + bob, dark);
                if (step == 0) { Leg(3, 12, 15); Leg(7, 13, 15); Leg(12, 13, 15); Leg(14, 12, 15); }
                else if (step == 1) { Leg(2, 12, 15); Leg(8, 12, 14); Leg(11, 12, 14); Leg(16, 12, 15); }
                else { Leg(5, 13, 15); Leg(7, 13, 15); Leg(12, 13, 15); Leg(13, 13, 15); }
                c.Set(1, 8 + bob, light); c.Set(0, 9 + bob, light); c.Set(1, 9 + bob, back);
                Head(16, pose == 6 ? 11 : 7 + bob);
                break;
            }
        }
        return c;
    }
}
