using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The greenhouse from inside: panes with the meadow behind them, and a stone floor with moss in the cracks.</summary>
public static partial class Sprites
{
    public static Sprite[] GlassTop = null!, GlassSide = null!, GlassFloor = null!;
    public static Sprite[][] GlassFace = null!; // [season][left or right pane]
    public static Sprite GlassFoot = null!;

    static void BuildGlassRoom()
    {
        GlassFace = Enumerable.Range(0, 4).Select(s => Enumerable.Range(0, 2).Select(v => Bake(MakeGlassFace(s, v), $"glassface{s}{v}")).ToArray()).ToArray();
        GlassTop = Enumerable.Range(0, 4).Select(s => Bake(MakeGlassTop(s), $"glasstop{s}")).ToArray();
        GlassSide = Enumerable.Range(0, 4).Select(s => Bake(MakeGlassSide(s), $"glassside{s}")).ToArray();
        GlassFloor = Enumerable.Range(0, 3).Select(v => Bake(MakeGlassFloor(v), $"glassfloor{v}")).ToArray();
        var foot = new Canvas(16, 16);
        foot.Rect(0, 0, 16, 16, Hex(0x5E6E6A));
        foot.HLine(0, 15, 0, GhFrameD); foot.HLine(0, 15, 1, GhFrame); foot.HLine(0, 15, 2, GhFrame); foot.HLine(0, 15, 3, GhFrameD);
        for (int y = 4; y < 16; y++)
            for (int x = 0; x < 16; x++) foot.Set(x, y, (y - 4) % 4 == 3 || (x + (y - 4) / 4 * 4) % 8 == 7 ? Hex(0x6E3A30) : y == 4 ? BrickLight : Brick);
        GlassFoot = Bake(foot, "glassfoot");
    }

    /// <summary>What's to be seen through a pane at a height (0 the sky, 1 the grass).</summary>
    static Color Beyond(int s, int x, float k)
    {
        var (sky, hill, grass) = s switch
        {
            0 => (Hex(0x9CD0EA), Hex(0x6CAE84), Hex(0x74B850)),
            1 => (Hex(0x8CC8EC), Hex(0x569C6C), Hex(0x55A040)),
            2 => (Hex(0xB4CCD8), Hex(0xC4844A), Hex(0xB0943E)),
            _ => (Hex(0xA8C6E0), Hex(0x8CA8C6), Hex(0xE2ECF6)),
        };
        float ridge = 0.5f + 0.1f * MathF.Sin(x * 0.5f);
        return k < ridge ? sky : k < 0.74f ? hill : grass;
    }

    static Canvas MakeGlassFace(int s, int v)
    {
        var c = new Canvas(16, 16);
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 16; x++)
            {
                var col = Color.Lerp(Beyond(s, x + v * 16, y / 11f), GhGlass, 0.12f);
                int glint = (x + y + v * 7) % 23;
                if (glint is 4 or 5) col = Color.Lerp(col, Color.White, 0.55f);
                c.Set(x, y, col);
            }
        // White frames, and a brick footing for the panes to stand on.
        c.VLine(v == 0 ? 0 : 15, 0, 11, GhFrame); c.VLine(v == 0 ? 1 : 14, 0, 11, GhFrameD);
        c.HLine(0, 15, 4, GhFrame); c.HLine(0, 15, 5, GhFrameD);
        c.HLine(0, 15, 0, GhFrameD);
        c.HLine(0, 15, 10, GhFrame); c.HLine(0, 15, 11, GhFrameD);
        for (int y = 12; y < 16; y++)
            for (int x = 0; x < 16; x++) c.Set(x, y, y == 15 || (x + v * 8 + (y == 14 ? 4 : 0)) % 8 == 7 ? Hex(0x6E3A30) : y == 12 ? BrickLight : Brick);
        return c;
    }

    static Canvas MakeGlassTop(int s)
    {
        var c = new Canvas(16, 16);
        // The roof's lowest panes, seen from below: sky, and a beam every tile.
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++) c.Set(x, y, Color.Lerp(Beyond(s, x, 0), GhGlassD, y < 8 ? 0.6f : 0.35f));
        c.Line(3, 11, 9, 5, GhGlassHi); c.Line(4, 11, 10, 5, GhGlassHi);
        if (s == 3) { c.Rect(0, 0, 16, 4, Snow); c.HLine(0, 15, 4, SnowShade); c.Rect(5, 5, 5, 1, Snow); }
        c.VLine(0, 0, 15, GhFrame); c.VLine(1, 0, 15, GhFrameD);
        c.HLine(0, 15, 13, GhFrame); c.HLine(0, 15, 14, GhFrame); c.HLine(0, 15, 15, GhFrameD);
        return c;
    }

    static Canvas MakeGlassSide(int s)
    {
        var c = new Canvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++) c.Set(x, y, Color.Lerp(Beyond(s, y, x is > 5 and < 11 ? 0 : 0.6f), GhGlassD, 0.4f));
        c.Line(5, 12, 10, 7, GhGlassHi);
        c.VLine(1, 0, 15, GhFrameD); c.VLine(2, 0, 15, GhFrame); c.VLine(3, 0, 15, GhFrame);
        c.VLine(12, 0, 15, GhFrame); c.VLine(13, 0, 15, GhFrame); c.VLine(14, 0, 15, GhFrameD);
        c.VLine(0, 0, 15, Hex(0x6E3A30)); c.VLine(15, 0, 15, Hex(0x6E3A30));
        c.HLine(1, 14, 0, GhFrame); c.HLine(1, 14, 1, GhFrameD);
        return c;
    }

    static Canvas MakeGlassFloor(int v)
    {
        var c = new Canvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                // Big slabs, two to a tile, with moss between.
                bool joint = y is 7 or 15 || (y < 7 ? x == 10 : x == 4);
                float r = H(x, y, 5200 + v), slab = H(y < 7 ? x > 10 ? 1 : 0 : x > 4 ? 3 : 2, v, 5203);
                var col = Color.Lerp(Hex(0xC2BAA8), Hex(0xA9A394), slab);
                if (r < 0.06f) col = Hex(0xD6CEBC);
                else if (r > 0.95f) col = Hex(0x968F80);
                if (joint) col = H(x, y, 5204 + v) < 0.45f ? Hex(0x6E9A52) : Hex(0x7C7668);
                c.Set(x, y, col);
            }
        return c;
    }
}
