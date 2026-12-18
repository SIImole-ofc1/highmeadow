using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Pastimes: beer, cigarettes, the guitar and the roasting stick, the brewing keg, hops and
/// tobacco in the field, and the little pictures that float over a head during an emote.
/// </summary>
public static partial class Sprites
{
    /// <summary>
    /// Emote pictures, 7x7 each in a row: heart, note, two notes, sparkle, tear, anger mark, Z, dot,
    /// !, ?, a puff of steam, a light bulb, a drop of sweat, and a mug of beer held in hand.
    /// </summary>
    public static Sprite EmoteBits = null!;
    public const int EmoteBitSize = 9;

    /// <summary>The guitar held in the hands, lying along its length (neck to the left).</summary>
    public static Sprite Guitar = null!;

    /// <summary>The roasting stick held out (pointing right), and the meat on its tip, raw to charred.</summary>
    public static Sprite RoastStick = null!;

    static readonly string[][] EmotePictures =
    {
        new[] { "..rr.rr..", ".rwrrrrR.", ".rrrrrRR.", "..rrrRR..", "...rRR...", "....R....", ".........", ".........", "........." },
        new[] { "....kk...", "....kKk..", "....k.Kk.", "....k..k.", "..kkk....", ".kKKk....", "..kk.....", ".........", "........." },
        new[] { ".kkkkkkk.", ".kKKKKKk.", ".k.....k.", ".k.....k.", "kkk...kkk", "kKk..kKKk", ".k....kk.", ".........", "........." },
        new[] { "....y....", "....y....", "...ywy...", ".yywwwyy.", "...ywy...", "....y....", "....y....", ".........", "........." },
        new[] { "....b....", "...bb....", "..bbwb...", "..bbbb...", "...bb....", ".........", ".........", ".........", "........." },
        new[] { ".r.....r.", ".rr...rr.", "..rr.rr..", ".........", "..rr.rr..", ".rr...rr.", ".r.....r.", ".........", "........." },
        new[] { ".kkkkkk..", ".kwwwwk..", ".kkkwkk..", "..kwkk...", ".kwkkkk..", ".kwwwwk..", ".kkkkkk..", ".........", "........." },
        new[] { ".........", "...kk....", "..kwwk...", "..kwwk...", "...kk....", ".........", ".........", ".........", "........." },
        new[] { "...kkk...", "...kyk...", "...kyk...", "...kyk...", "...kkk...", "...kyk...", "...kkk...", ".........", "........." },
        new[] { "..kkkkk..", "..kyyyk..", "..kkkyk..", "...kyyk..", "...kkkk..", "...kyk...", "...kkk...", ".........", "........." },
        new[] { "...gg....", "..gggg...", ".gggggg..", ".gGggGg..", "..gGGg...", ".........", ".........", ".........", "........." },
        new[] { "...kkk...", "..kyyyk..", "..kywyk..", "..kyyyk..", "...kyk...", "...kGk...", "...kkk...", ".........", "........." },
        new[] { "....b....", "...bb....", "..bbwb...", "..bbbb...", "...bb....", ".........", ".........", ".........", "........." },
        new[] { "..wwwww..", ".wwWwwWw.", ".aaaaaaHH", ".aAaaaaH.H", ".aAaaaaH.H", ".aAaaaaHH.", ".aAaaaaH.", ".HHHHHHH.", "........." },
    };

    static void BuildPastimes()
    {
        var pal = new Dictionary<char, Color>
        {
            ['r'] = Hex(0xE0405A), ['R'] = Hex(0x9A2038), ['w'] = Hex(0xFFFBF0), ['W'] = Hex(0xE8E0CC), ['k'] = Hex(0x2B1D14), ['K'] = Hex(0x5A4636),
            ['y'] = Hex(0xFFD860), ['b'] = Hex(0x7FC4F2), ['g'] = Hex(0xF2ECEC), ['G'] = Hex(0xB8B4B8),
            ['a'] = Hex(0xE8A63A), ['A'] = Hex(0xF6CC6A), ['H'] = Hex(0x8A5A33),
        };
        var bits = new Canvas(EmoteBitSize * EmotePictures.Length, EmoteBitSize);
        for (int i = 0; i < EmotePictures.Length; i++)
        {
            var c = new Canvas(EmoteBitSize, EmoteBitSize);
            c.Ascii(EmotePictures[i].Select(r => r.Length > EmoteBitSize ? r[..EmoteBitSize] : r).ToArray(), pal);
            if (i is 0 or 3 or 4 or 5 or 10 or 12 or 13) c.Outline(Outline);
            bits.Blit(c, i * EmoteBitSize, 0);
        }
        EmoteBits = Bake(bits, "emote bits");
        EmoteIcons = Bake(PaintEmoteIcons(pal), "emote icons");

        Guitar = Bake(PaintGuitar(), "guitar held");
        RoastStick = Bake(PaintRoastStick(), "roasting stick held");

        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        Add("beer", c =>
        {
            // A wooden tankard with a foaming head.
            c.Rect(3, 5, 8, 10, Hex(0xE8A63A));
            c.VLine(4, 5, 14, Hex(0xF6CC6A));
            c.VLine(10, 5, 14, Hex(0xB8761E));
            c.HLine(3, 10, 8, Hex(0x8A5A33));
            c.HLine(3, 10, 13, Hex(0x8A5A33));
            c.Rect(11, 7, 3, 1, Hex(0x8A5A33));
            c.Rect(13, 7, 1, 5, Hex(0x8A5A33));
            c.Rect(11, 11, 3, 1, Hex(0x8A5A33));
            c.Ellipse(7, 4, 4.5f, 2, Hex(0xFFFBF0));
            c.Ellipse(5, 3, 2, 1.4f, Hex(0xFFFBF0));
            c.Ellipse(9, 3, 2, 1.4f, Hex(0xF4ECDC));
            c.Set(3, 6, Hex(0xFFFBF0));
            c.Set(3, 7, Hex(0xFFFBF0));
        });
        Add("cigarette", c =>
        {
            c.Line(2, 12, 12, 6, Hex(0xF4F0E6), 2);
            c.Line(2, 12, 4, 11, Hex(0xC8963E), 2);
            c.Rect(12, 5, 2, 2, Hex(0xE8642A));
            c.Set(13, 5, Hex(0xFFC24A));
            c.Set(13, 3, Hex(0xC8C8CC));
            c.Set(14, 2, Hex(0xC8C8CC));
            c.Set(13, 1, Hex(0xDCDCE0));
        });
        Add("guitar", c =>
        {
            var g = PaintGuitar();
            // Stood up on its end, shrunk to fit: the body below, the neck rising to the head.
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int sx = (15 - y) * g.W / 16, sy = x * g.H / 16;
                    var p = g.Get(sx, sy);
                    if (p.A > 0) c.Set(x, y, p);
                }
        });
        Add("roasting_stick", c =>
        {
            c.Line(2, 14, 13, 3, Hex(0x8A5A33), 2);
            c.Line(2, 14, 13, 3, Hex(0xB07A48));
            c.Set(14, 2, Hex(0xC8A070));
            c.Set(5, 10, Hex(0x5C8F3E));
            c.Set(6, 10, Hex(0x78C055));
        });
        Add("charred_meat", c =>
        {
            c.Ball(8, 9, 6, 4.2f, Hex(0x4A3428), Hex(0x2E2018), Hex(0x18100C));
            c.Set(6, 8, Hex(0xE8642A));
            c.Set(10, 10, Hex(0xB3461E));
            c.Set(5, 5, Hex(0x9A9AA0));
            c.Set(4, 3, Hex(0xB8B8BE));
        });
        Add("hops", c =>
        {
            // Two green cones on a sprig.
            c.Line(3, 2, 10, 6, LeafGD);
            c.Ball(5, 9, 3, 4, Hex(0xC8E890), Hex(0x8CC45A), Hex(0x5A8A32));
            c.Ball(11, 10, 2.6f, 3.6f, Hex(0xC8E890), Hex(0x8CC45A), Hex(0x5A8A32));
            foreach (var (x, y) in new[] { (4, 8), (6, 10), (4, 11), (10, 9), (12, 11) }) c.Set(x, y, Hex(0x5A8A32));
            c.Ball(12, 4, 2.4f, 1.6f, LeafGL, LeafG, LeafGD);
        });
        Add("tobacco", c =>
        {
            // A broad leaf going golden brown.
            c.Poly(Hex(0xB8862E), new Vector2(8, 1), new Vector2(14, 6), new Vector2(12, 13), new Vector2(7, 15), new Vector2(3, 11), new Vector2(2, 5));
            c.Poly(Hex(0xD8A84E), new Vector2(8, 1), new Vector2(8, 15), new Vector2(3, 11), new Vector2(2, 5));
            c.Line(8, 2, 7, 15, Hex(0x8A5A22));
            c.Line(7, 6, 4, 4, Hex(0x8A5A22));
            c.Line(8, 9, 12, 7, Hex(0x8A5A22));
            c.Line(7, 11, 4, 10, Hex(0x8A5A22));
        });
    }

    /// <summary>The emote wheel's pictures, 12x12 in a row in the order of Play.Emotes.Wheel, then a smiley for "Emotes".</summary>
    public static Sprite EmoteIcons = null!;

    static Canvas PaintEmoteIcons(Dictionary<char, Color> pal)
    {
        const int S = WheelIconSize;
        Color skin = Hex(0xF2C29B), shade = Hex(0xD9A577), dark = Hex(0x2B1D14), mouth = Hex(0x7A2E2E), blush = Hex(0xF29AAE);
        var sheet = new Canvas(S * 17, S);
        Canvas Bit(int i)
        {
            var c = new Canvas(S, S);
            var b = new Canvas(EmoteBitSize, EmoteBitSize);
            b.Ascii(EmotePictures[i].Select(r => r.Length > EmoteBitSize ? r[..EmoteBitSize] : r).ToArray(), pal);
            c.Blit(b, 2, 2);
            return c;
        }
        Canvas Face(Action<Canvas> features, Color? tint = null)
        {
            var c = new Canvas(S, S);
            c.Ball(5.5f, 5.5f, 5, 5, Color.Lerp(skin, Color.White, 0.2f), tint ?? skin, shade);
            features(c);
            return c;
        }
        Canvas Hand(int ox)
        {
            var c = new Canvas(S, S);
            foreach (int x in new[] { 1, 3, 5, 7 }) c.VLine(ox + x, 1 + (x == 1 || x == 7 ? 1 : 0), 6, skin);
            c.Rect(ox + 1, 5, 8, 5, skin);
            c.VLine(ox + 9, 5, 7, skin);
            c.HLine(ox + 2, ox + 8, 9, shade);
            return c;
        }
        var icons = new List<Canvas>
        {
            Hand(1),                                                         // wave
            Bit(2),                                                          // dance
            Face(c => { c.Set(3, 4, dark); c.Set(2, 5, dark); c.Set(4, 5, dark); c.Set(8, 4, dark); c.Set(7, 5, dark); c.Set(9, 5, dark); c.Rect(4, 7, 4, 3, mouth); c.HLine(4, 7, 7, Color.White); }), // cheer
            Face(c => { c.Set(3, 4, dark); c.Set(8, 4, dark); c.Set(2, 6, blush); c.Set(9, 6, blush); c.HLine(4, 7, 8, dark); c.Set(3, 7, dark); c.Set(8, 7, dark); }), // happy
            Bit(3),                                                          // high five: a star where hands meet
            Hand(1),                                                         // clap
            Face(c => { c.Set(2, 4, dark); c.Set(3, 5, dark); c.Set(9, 4, dark); c.Set(8, 5, dark); c.Rect(3, 7, 6, 3, mouth); c.HLine(3, 8, 7, Color.White); }), // laugh
            Bit(0),                                                          // love
            Face(c => { c.HLine(2, 4, 6, dark); c.HLine(7, 9, 6, dark); c.HLine(4, 7, 9, shade); }), // bow
            Face(c => { c.Set(3, 5, dark); c.Set(8, 5, dark); c.HLine(4, 7, 8, dark); c.Rect(8, 1, 4, 3, skin); c.HLine(8, 11, 1, shade); }), // salute
            Bit(9),                                                          // shrug
            Bit(11),                                                         // think
            Face(c => { c.Set(3, 5, dark); c.Set(8, 5, dark); c.HLine(4, 7, 9, dark); c.Set(3, 8, Hex(0x7FC4F2)); c.Set(3, 9, Hex(0x7FC4F2)); c.Set(8, 7, Hex(0x7FC4F2)); c.Set(8, 8, Hex(0x7FC4F2)); }), // cry
            Face(c => { c.Line(2, 3, 4, 4, dark); c.Line(9, 3, 7, 4, dark); c.Set(3, 5, dark); c.Set(8, 5, dark); c.HLine(4, 7, 9, dark); c.Set(4, 8, dark); c.Set(7, 8, dark); }, Hex(0xE88A72)), // angry
            Bit(3),                                                          // flex
            Bit(6),                                                          // doze
            Face(c => { c.Set(3, 4, dark); c.Set(8, 4, dark); c.Set(3, 5, dark); c.Set(8, 5, dark); c.HLine(4, 7, 8, dark); c.Set(3, 7, dark); c.Set(8, 7, dark); }), // emotes
        };
        // A flexed arm for "flex": the upper arm out, the forearm up, a fist on top.
        icons[14] = new Canvas(S, S);
        icons[14].Line(1, 9, 6, 9, skin, 2);
        icons[14].Line(6, 9, 8, 3, skin, 2);
        icons[14].Ball(8.5f, 2.5f, 2, 2, skin, skin, shade);
        icons[14].Ball(4, 7.5f, 2.4f, 1.6f, skin, skin, shade);
        // Two palms meeting for "clap".
        icons[5] = new Canvas(S, S);
        icons[5].Rect(2, 3, 3, 7, skin);
        icons[5].Rect(7, 3, 3, 7, skin);
        icons[5].VLine(5, 4, 9, shade);
        icons[5].Set(0, 3, Hex(0xFFF3D6)); icons[5].Set(11, 3, Hex(0xFFF3D6)); icons[5].Set(6, 0, Hex(0xFFF3D6)); icons[5].Set(6, 1, Hex(0xFFF3D6));
        for (int i = 0; i < icons.Count; i++)
        {
            icons[i].Outline(Outline);
            sheet.Blit(icons[i], i * S, 0);
        }
        return sheet;
    }

    static Canvas PaintGuitar()
    {
        // Lying along its length: head at the left, the neck, then the body with its sound hole.
        var c = new Canvas(22, 10);
        Color body = Hex(0xE8A63A), bodyL = Hex(0xF6CC6A), bodyD = Hex(0xB8761E), neck = Hex(0x6E4426), head = Hex(0x4A2C18);
        c.Ball(14.5f, 5, 3.6f, 4.4f, bodyL, body, bodyD);
        c.Ball(19, 5, 3, 4.6f, bodyL, body, bodyD);
        c.Rect(1, 4, 13, 2, neck);
        c.Rect(0, 3, 3, 4, head);
        c.Set(0, 3, Hex(0xE8E0CC));
        c.Set(0, 6, Hex(0xE8E0CC));
        c.Set(2, 3, Hex(0xE8E0CC));
        c.Set(2, 6, Hex(0xE8E0CC));
        c.Ellipse(15.5f, 5, 1.6f, 1.6f, Hex(0x2B1D14));
        c.Rect(19, 4, 1, 3, head);
        // Strings.
        for (int x = 3; x < 20; x++) { c.Set(x, 4, Hex(0xE8E0CC)); c.Set(x, 5, Hex(0xC8C0AC)); }
        c.Outline(Outline);
        return c;
    }

    static Canvas PaintRoastStick()
    {
        var c = new Canvas(18, 4);
        c.Rect(0, 1, 18, 2, Hex(0x8A5A33));
        c.HLine(0, 17, 1, Hex(0xC08A58));
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeKeg(int frame)
    {
        // A barrel on a low wooden cradle, a brass tap at the front, a drip now and then.
        var c = new Canvas(16, 18);
        c.Rect(1, 15, 14, 3, Hex(0x6E4426));
        c.HLine(1, 14, 15, Hex(0x8A5A33));
        c.Ball(8, 9, 6.5f, 7, Hex(0xC08048), Hex(0x9A6034), Hex(0x6E4426), 0.25f, -0.35f);
        for (int x = 3; x <= 13; x += 3) c.Line(x, 3, x, 15, Hex(0x7A4A28));
        c.HLine(2, 14, 5, Hex(0x5A5A64));
        c.HLine(2, 14, 13, Hex(0x5A5A64));
        c.HLine(2, 14, 6, Hex(0x8A8A94));
        c.HLine(2, 14, 14, Hex(0x8A8A94));
        c.Ellipse(8, 3, 4.6f, 1.6f, Hex(0xD8A060));
        c.Ellipse(8, 3, 2.6f, 0.8f, Hex(0xB07A48));
        c.Rect(7, 9, 3, 2, Hex(0xD9B45C));
        c.Set(9, 11, Hex(0xD9B45C));
        if (frame == 1) c.Set(9, 12, Hex(0xF6CC6A));
        return c;
    }
}
