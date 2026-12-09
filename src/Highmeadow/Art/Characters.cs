using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public static Texture2D Bruno = null!;      // 2 frames (blink) of 16x24
    public static Texture2D Goat = null!;       // 2 frames of 20x16, facing right
    public static Texture2D Butterflies = null!; // 4 colours x 2 frames of 5x4
    public static Texture2D Heart = null!;      // 7x6

    static readonly Dictionary<char, Color> BrunoPal = new()
    {
        ['g'] = Hex(0x3F6B45), ['G'] = Hex(0x2C4E33), ['n'] = Hex(0x6B4226), ['x'] = Hex(0xE8D27A),
        ['d'] = Hex(0x9C8C7A), ['D'] = Hex(0x7A6C5C), ['s'] = Hex(0xEBB48E), ['S'] = Hex(0xC98E6A),
        ['k'] = Hex(0xD9786E), ['e'] = Hex(0x2B1D2E), ['w'] = Hex(0xEDE0C4), ['v'] = Hex(0x7A3B2E),
        ['V'] = Hex(0x4E2A20), ['b'] = Hex(0x6B4A32), ['f'] = Hex(0x3A2A22), ['y'] = Hex(0xF2C14E),
    };

    static readonly string[] BrunoArt =
    {
        "................",
        "...........x....",
        "......gggg.x....",
        ".....gggggx.....",
        ".....nnnnnn.....",
        "...GggggggggG...",
        "...dssssssssd...",
        "...dssessessd...",
        "...dssskksssd...",
        "...dddddddddd...",
        "...dddDDDDddd...",
        "...dddddddddd...",
        ".wwvvddddddvvww.",
        ".wwvvwddddwvvww.",
        ".wwvvwwddwwvvww.",
        ".wwvyvwwwwvyvww.",
        ".wwvvwwwwwwvvww.",
        ".ssvvwwwwwwvvss.",
        "...VVVVVVVVVV...",
        "....bbbbbbbb....",
        "....bbb..bbb....",
        "....bbb..bbb....",
        "...fff....fff...",
        "...fff....fff...",
    };

    static readonly Dictionary<char, Color> GoatPal = new()
    {
        ['w'] = Hex(0xEDE6D6), ['W'] = Hex(0xCFC5B0), ['g'] = Hex(0xA39B90), ['h'] = Hex(0x8A7A66),
        ['f'] = Hex(0x4A3B30), ['e'] = Hex(0x2B1D2E), ['n'] = Hex(0xE8A0A0), ['b'] = Hex(0xD9D0BE),
        ['l'] = Hex(0xDCD3C0),
    };

    static readonly string[] GoatTop =
    {
        "....................",
        "..............hh....",
        ".............h.www..",
        "..............wwwww.",
        "..............wwewww",
        "..............wwwwwn",
        "..ww.........wwwbb..",
        "...wwwwwwwwwwwwwb...",
        "...wwggwwwwwwwww....",
        "...wwgggwwwwwwww....",
        "...WwwwwwwwwwwwW....",
        "....WWWWWWWWWWW.....",
    };

    static readonly string[][] GoatLegs =
    {
        new[]
        {
            "....ll.l....l.ll....",
            "....ll.l....l.ll....",
            "....ff.f....f.ff....",
        },
        new[]
        {
            "....l.ll....ll.l....",
            "....l.ll....ll.l....",
            "....f.ff....ff.f....",
        },
    };

    static void BuildCharacters()
    {
        var bruno = new Canvas(32, 24);
        for (int f = 0; f < 2; f++)
        {
            var c = new Canvas(16, 24);
            c.Ascii(BrunoArt, BrunoPal);
            if (f == 1)
            {
                c.Set(6, 7, BrunoPal['S']);
                c.Set(9, 7, BrunoPal['S']);
            }
            c.Outline(Outline);
            bruno.Blit(c, f * 16, 0);
        }
        Bruno = Bake(bruno, "bruno");

        var goat = new Canvas(40, 16);
        for (int f = 0; f < 2; f++)
        {
            var c = new Canvas(20, 16);
            c.Ascii(GoatTop, GoatPal);
            c.Ascii(GoatLegs[f], GoatPal, 0, 12);
            c.Outline(Hex(0x4A3F38));
            goat.Blit(c, f * 20, 0);
        }
        Goat = Bake(goat, "goat");

        Color[] wings = { Hex(0xF7F4EA), Hex(0xF2D14B), Hex(0x6E9BE0), Hex(0xF09A48) };
        var bf = new Canvas(10, 16);
        for (int i = 0; i < 4; i++)
        {
            var pal = new Dictionary<char, Color> { ['c'] = wings[i], ['d'] = wings[i].Mul(0.75f), ['b'] = Hex(0x2B1D2E) };
            bf.Ascii(new[] { "cc.cc", "cdbdc", ".cbc.", "..b.." }, pal, 0, i * 4);
            bf.Ascii(new[] { ".c.c.", ".cbc.", "..b..", "....." }, pal, 5, i * 4);
        }
        Butterflies = Bake(bf, "butterflies");

        var heart = new Canvas(7, 6);
        heart.Ascii(new[] { ".rr.rr.", "rhrrrrr", "rrrrrrr", ".rrrrr.", "..rrr..", "...r..." },
            new Dictionary<char, Color> { ['r'] = Hex(0xE34B5F), ['h'] = Hex(0xFFB3BE) });
        Heart = Bake(heart, "heart");
    }
}
