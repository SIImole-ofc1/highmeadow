using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The trees of the newer lands: maples, red and orange all year, in the maple woods; cherries in pink
/// blossom in the blossom groves; and weeping willows, their long fronds trailing, in the marshes.
/// A maple and a willow are kinds of oak (the same size and wood), a cherry a kind of birch.
/// </summary>
public static partial class Sprites
{
    public static Sprite[][] Maple = null!;    // [season][variant] 40x52
    public static Sprite[][] Willow = null!;   // [season][variant] 40x52
    public static Sprite[][] Cherry = null!;   // [season][variant] 32x48

    /// <summary>Leaves through the year: dark, mid, light.</summary>
    static readonly Color[][] MapleLeaves =
    {
        new[] { Hex(0x8E2A2A), Hex(0xC8463A), Hex(0xE8785A) },
        new[] { Hex(0x8A2424), Hex(0xB8382E), Hex(0xDE6040) },
        new[] { Hex(0xA04A14), Hex(0xE07A1E), Hex(0xF8B040) },
        new[] { Hex(0x8A2424), Hex(0xB8382E), Hex(0xDE6040) },
    };
    static readonly Color[][] CherryLeaves =
    {
        new[] { Hex(0xD87A9A), Hex(0xF4A6C0), Hex(0xFFD6E4) },
        new[] { Hex(0xCC6C90), Hex(0xEC98B8), Hex(0xFBC8DA) },
        new[] { Hex(0xB0402E), Hex(0xD86A3A), Hex(0xF0A050) },
        new[] { Hex(0xCC6C90), Hex(0xEC98B8), Hex(0xFBC8DA) },
    };
    static readonly Color[][] WillowLeaves =
    {
        new[] { Hex(0x5E8A2E), Hex(0x8DB84A), Hex(0xBEDC78) },
        new[] { Hex(0x4E7A2A), Hex(0x7AA83E), Hex(0xA8CC5E) },
        new[] { Hex(0x8A7A22), Hex(0xC0A83C), Hex(0xE2CC6A) },
        new[] { Hex(0x7A6A3A), Hex(0x9A8A4A), Hex(0xB8A868) },
    };

    static void BuildMoreTrees()
    {
        Maple = new Sprite[4][];
        Willow = new Sprite[4][];
        Cherry = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            var p = Pal[s];
            Maple[s] = Enumerable.Range(0, 3).Select(v => Whole(() => Recolor(MakeOak(s, v), new()
            {
                [p.LeafDark] = MapleLeaves[s][0], [p.Leaf] = MapleLeaves[s][1], [p.LeafLight] = MapleLeaves[s][2],
            }), $"maple{s}{v}")).ToArray();
            Cherry[s] = Enumerable.Range(0, 3).Select(v => Whole(() => Recolor(MakeBirch(s, v), new()
            {
                [p.LeafDark] = CherryLeaves[s][0], [p.Leaf] = CherryLeaves[s][1], [p.LeafLight] = CherryLeaves[s][2],
                // Dark red-brown bark instead of white.
                [Hex(0xE8E4DA)] = Hex(0x6E4A42), [Hex(0xF6F3EC)] = Hex(0x8C6458), [Hex(0xBDB6A8)] = Hex(0x4C3230), [Hex(0x3A3530)] = Hex(0x3A2422),
                [Hex(0x8C7E72)] = Hex(0x6E4A42), [Hex(0x1E3A1A)] = Hex(0x5A2236),
            }), $"cherry{s}{v}")).ToArray();
            Willow[s] = Enumerable.Range(0, 3).Select(v => Whole(() => MakeWillow(s, v), $"willow{s}{v}")).ToArray();
        }
    }

    static Canvas Recolor(Canvas c, Dictionary<Color, Color> map)
    {
        c.ForEach((_, _, col) => map.TryGetValue(col, out var to) ? to : col);
        return c;
    }

    /// <summary>A weeping willow: a short, leaning trunk, a low dome, and long fronds hanging nearly to the ground.</summary>
    static Canvas MakeWillow(int s, int v)
    {
        var c = new Canvas(40, 52);
        Color bark = Hex(0x6A5A44), barkLight = Hex(0x8A7856), barkDark = Hex(0x44382A);
        int lean = v - 1;
        for (int y = 24; y <= 50; y++)
        {
            int half = y > 46 ? 4 + (y - 46) : 3;
            int cx = 20 + (int)MathF.Round(lean * (50 - y) / 26f * 2);
            for (int x = cx - half; x <= cx - 1 + half; x++)
            {
                var col = x <= cx - 2 - half / 2 ? barkLight : x >= cx + half / 2 ? barkDark : bark;
                if (H(x, y, 3400 + v) < 0.14f) col = barkDark;
                c.Set(x, y, col);
            }
        }
        var leaves = WillowLeaves[s];
        bool bare = s == 3;
        int top = 20 + lean * 2;
        c.Line(top - 1, 26, 10, 14, bark, 2);
        c.Line(top, 26, 30, 13, bark, 2);
        c.Line(top, 24, top + 1, 6, bark, 2);
        if (!bare)
        {
            foreach (var (lx, ly, rx, ry) in new[] { (20f + lean, 11f, 14f, 9f), (10f, 15f, 8f, 6f), (30f, 14f, 8f, 6f), (20f + lean, 5f, 8f, 5f) })
                c.Ball(lx, ly, rx, ry, leaves[2], leaves[1], leaves[0], 0.4f, -0.2f);
        }
        // The fronds: long strands from the edge of the dome, swaying a little at the ends.
        for (int i = 0; i < 17; i++)
        {
            int x = 4 + i * 2 + (H(i, v, 3410) < 0.5f ? 0 : 1);
            float edge = MathF.Abs(x - 20) / 16f;
            int from = (int)(8 + edge * 10), to = (int)(30 + H(i, v, 3411) * 12 - edge * 6);
            int sway = H(i, v, 3412) < 0.5f ? -1 : 1;
            var col = bare ? (i % 2 == 0 ? leaves[1] : leaves[0]) : i % 3 == 0 ? leaves[2] : i % 3 == 1 ? leaves[1] : leaves[0];
            c.Line(x, from, x, to - 3, col);
            c.Line(x, to - 3, x + sway, to, col);
            if (!bare && H(i, v, 3413) < 0.6f) c.Set(x + sway, to, leaves[0]);
        }
        if (s == 2)
            for (int i = 0; i < 8; i++)
                c.Set(6 + (int)(H(i, v, 3420) * 28), 10 + (int)(H(i, v, 3421) * 24), Hex(0xF0B04A));
        c.Outline(Outline);
        if (s == 3) SnowCap(c, 0, 0.35f, 3430 + v);
        return c;
    }
}
