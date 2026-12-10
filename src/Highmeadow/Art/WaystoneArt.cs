using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The waystone: a tall weathered standing stone on a low plinth, moss at its foot, with a rune
/// carved down its face that breathes a cool blue-green light.
/// </summary>
public static partial class Sprites
{
    public static readonly Color RuneDim = Hex(0x2F7F86), RuneMid = Hex(0x4FC6C4), RuneBright = Hex(0x9EF2E6), RuneCore = Hex(0xE8FFF9);
    static readonly Color Moss = Hex(0x5E8F3E), MossLight = Hex(0x86B456);

    /// <summary>Where the rune's light comes from, from the stone's top-left: for glows and particles.</summary>
    public static readonly Vector2 RuneCentre = new(8, 14);

    // The rune, carved from x 5 and y 9: a ring over a stem with two arms.
    static readonly string[] Rune =
    {
        "..###..",
        ".#...#.",
        ".#.#.#.",
        ".#...#.",
        "..###..",
        "...#...",
        "#..#..#",
        ".#.#.#.",
        "..###..",
        "...#...",
    };

    /// <param name="glow">0 dim, 1 lit, 2 at its brightest.</param>
    static Canvas MakeWaystone(int glow)
    {
        var c = new Canvas(16, 30);

        // The plinth: two flat stones.
        for (int y = 26; y < 30; y++)
            for (int x = 1; x < 15; x++)
                c.Set(x, y, y == 26 ? StoneLight : y == 29 ? StoneDark : (x + y) % 5 == 0 ? StoneDark : Stone);
        c.HLine(1, 14, 27, StoneHi);

        // The standing stone, wider at the foot, with a rounded crown.
        for (int y = 1; y < 26; y++)
        {
            float t = (y - 1) / 24f;
            float half = 3.6f + t * 2.4f;
            if (y < 4) half -= (4 - y) * 0.9f;
            int l = (int)MathF.Round(7.5f - half), r = (int)MathF.Round(7.5f + half);
            for (int x = l; x <= r; x++)
            {
                float n = H(x, y, 4401);
                Color col = x <= l + 1 ? StoneLight : x >= r - 1 ? StoneDark : n < 0.18f ? StoneDark : n > 0.86f ? StoneLight : Stone;
                if (x == l + 1 && y < 6) col = StoneHi;
                c.Set(x, y, col);
            }
        }
        // A crack and a chip, so it looks old.
        c.Line(10, 4, 11, 8, StoneDark);
        c.Set(4, 21, StoneDark);
        c.Set(5, 22, StoneDark);

        // The rune: a dark carved groove, lit from inside.
        var lit = glow switch { 0 => RuneDim, 1 => RuneMid, _ => RuneBright };
        for (int ry = 0; ry < Rune.Length; ry++)
            for (int rx = 0; rx < Rune[ry].Length; rx++)
                if (Rune[ry][rx] == '#') c.Set(6 + rx, 10 + ry, Hex(0x4A4B55)); // the groove's shadow
        // The light over its own shadow, and a white-hot heart in the brightest frame.
        for (int ry = 0; ry < Rune.Length; ry++)
            for (int rx = 0; rx < Rune[ry].Length; rx++)
                if (Rune[ry][rx] == '#') c.Set(5 + rx, 9 + ry, lit);
        if (glow == 2)
        {
            c.Set(8, 11, RuneCore);
            c.Set(8, 15, RuneCore);
            c.Set(8, 16, RuneCore);
        }

        // Moss creeping up the shady side and along the plinth.
        foreach (var (x, y) in new[] { (11, 24), (12, 24), (12, 23), (11, 25), (3, 25), (4, 25), (12, 20), (2, 26), (3, 26), (13, 26) })
            c.Set(x, y, (x + y) % 2 == 0 ? Moss : MossLight);
        return c;
    }
}
