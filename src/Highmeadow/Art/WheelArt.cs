using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The action wheel: round buttons and the little pictures on them.</summary>
public static partial class Sprites
{
    /// <summary>Two round buttons side by side: plain, and lit up under the mouse.</summary>
    public static Sprite WheelDisc = null!;
    /// <summary>One 12x12 picture per action, in a row: interact, bag, craft, build, clothes, sit, wave, menu.</summary>
    public static Sprite WheelIcons = null!;
    public const int WheelDiscSize = 26, WheelIconSize = 12;

    static readonly string[][] WheelPictures =
    {
        new[] // interact: a reaching hand
        {
            "............", "....ss......", "....ss......", "....ss......", "....sssss...", "..s.ssssss..",
            "..ssssssss..", "..ssssssss..", "...sssssss..", "....sssss...", "....SSSSS...", "............",
        },
        new[] // bag
        {
            "............", "....wwww....", "...w....w...", "..wwwwwwww..", "..wllllllw..", "..wllyyllw..",
            "..wwwwwwww..", "..wllllllw..", "..wllllllw..", "..wwwwwwww..", "............", "............",
        },
        new[] // craft: a hammer
        {
            "............", ".kkkkkk.....", ".kKKKKk.....", ".kkkkkk.....", "....ww......", ".....ww.....",
            "......ww....", ".......ww...", "........ww..", ".........w..", "............", "............",
        },
        new[] // build: a little house
        {
            "............", ".....rr.....", "....rrrr....", "...rrrrrr...", "..rrrrrrrr..", ".rrrrrrrrrr.",
            "..cccccccc..", "..cbbcccwc..", "..cbbcccwc..", "..ccccccwc..", "............", "............",
        },
        new[] // clothes: a shirt
        {
            "............", "...gg..gg...", "..gggggggg..", ".gggggggggg.", ".gg.gggg.gg.", "....gggg....",
            "....gGGg....", "....gggg....", "....gggg....", "............", "............", "............",
        },
        new[] // sit: a chair
        {
            "............", "...w........", "...w........", "...w........", "...w........", "...wwwwwww..",
            "...wbbbbbw..", "...w.....w..", "...w.....w..", "...w.....w..", "............", "............",
        },
        new[] // wave: an open hand
        {
            "............", "..s.s.s.....", "..s.s.s.s...", "..s.s.s.s.y.", "..sssssss...", "s.sssssss.y.",
            ".ssssssss...", "..sssssss.y.", "...sssss....", "...SSSSS....", "............", "............",
        },
        new[] // menu: a cog
        {
            "............", ".....kk.....", "..k.kkkk.k..", "..kkkkkkkk..", "...kk..kk...", ".kkk....kkk.",
            ".kkk....kkk.", "...kk..kk...", "..kkkkkkkk..", "..k.kkkk.k..", ".....kk.....", "............",
        },
    };

    static void BuildWheel()
    {
        var pal = new Dictionary<char, Color>
        {
            ['s'] = Hex(0xF2C29B), ['S'] = Hex(0x5C8F3E), ['w'] = Hex(0x8A5A33), ['l'] = Hex(0xC79058), ['y'] = Hex(0xF5C842),
            ['k'] = Hex(0x6E7480), ['K'] = Hex(0xB8C0CC), ['r'] = Hex(0xC9453A), ['c'] = Hex(0xF4E4C1), ['b'] = Hex(0x6FA8DC),
            ['g'] = Hex(0x5C8F3E), ['G'] = Hex(0x7DB356),
        };
        var icons = new Canvas(WheelIconSize * WheelPictures.Length, WheelIconSize);
        for (int i = 0; i < WheelPictures.Length; i++)
        {
            var c = new Canvas(WheelIconSize, WheelIconSize);
            c.Ascii(WheelPictures[i], pal);
            c.Outline(Outline);
            icons.Blit(c, i * WheelIconSize, 0);
        }
        WheelIcons = Bake(icons, "wheel icons");

        var discs = new Canvas(WheelDiscSize * 2, WheelDiscSize);
        for (int lit = 0; lit < 2; lit++)
        {
            var c = new Canvas(WheelDiscSize, WheelDiscSize);
            float r = WheelDiscSize / 2f - 1;
            Color rim = lit == 1 ? Hex(0xD9A441) : Hex(0xC9AE7C), face = lit == 1 ? Hex(0xFFF0C4) : Hex(0xF4E4C1);
            c.Ellipse(WheelDiscSize / 2f, WheelDiscSize / 2f, r, r, rim);
            c.Ellipse(WheelDiscSize / 2f, WheelDiscSize / 2f, r - 2, r - 2, face);
            // A soft shade along the bottom of the face.
            for (int y = WheelDiscSize / 2 + 3; y < WheelDiscSize; y++)
                for (int x = 0; x < WheelDiscSize; x++)
                    if (c.Get(x, y) == face) c.Set(x, y, face.Mul(0.93f));
            c.Outline(Outline);
            discs.Blit(c, lit * WheelDiscSize, 0);
        }
        WheelDisc = Bake(discs, "wheel disc");
    }
}
