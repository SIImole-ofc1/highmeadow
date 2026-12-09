using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Ground that isn't grass: cliff faces, stone stairs, quarry gravel, and house floors and walls.</summary>
public static partial class Sprites
{
    public static Texture2D[][] Cliff = null!;   // [season][variant] 16x16 rock face
    public static Texture2D[] Stairs = null!;    // [season] 16x16
    public static Texture2D[][] Gravel = null!;  // [season][variant] 16x16
    public static Texture2D[] Floor = null!;     // [variant] 16x16 wooden planks
    public static Texture2D WallFace = null!, WallTop = null!, WallSide = null!, WallWindow = null!, DoorMat = null!;

    static readonly Color CragDark = Hex(0x4E4440), CragMid = Hex(0x6E625A), CragLight = Hex(0x8E8276), CragHi = Hex(0xAEA292);

    static void BuildLand()
    {
        Cliff = new Texture2D[4][];
        Stairs = new Texture2D[4];
        Gravel = new Texture2D[4][];
        for (int s = 0; s < 4; s++)
        {
            Cliff[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeCliff(s, v), $"cliff{s}{v}")).ToArray();
            Stairs[s] = Bake(MakeStairs(s), $"stairs{s}");
            Gravel[s] = Enumerable.Range(0, 2).Select(v => Bake(MakeGravel(s, v), $"gravel{s}{v}")).ToArray();
        }
        Floor = Enumerable.Range(0, 2).Select(v => Bake(MakeFloor(v), $"floor{v}")).ToArray();
        WallFace = Bake(MakeWall(false), "wall");
        WallWindow = Bake(MakeWall(true), "wallwindow");
        WallTop = Bake(MakeWallTop(), "walltop");
        WallSide = Bake(MakeWallSide(), "wallside");
        DoorMat = Bake(MakeDoorMat(), "doormat");
    }

    static Canvas MakeCliff(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                // Layered rock: bands of light and dark, a little cracked.
                float band = MathF.Sin((y + v * 2) * 0.9f + H(x / 4, y, 4000 + v) * 1.5f);
                var col = band > 0.5f ? CragLight : band < -0.6f ? CragDark : CragMid;
                if (H(x, y, 4010 + v) < 0.07f) col = CragDark;
                if (H(x, y, 4020 + v) < 0.04f) col = CragHi;
                // Darker towards the foot of the cliff.
                if (y > 12) col = col.Mul(0.85f);
                c.Set(x, y, col);
            }
        // A crack or two.
        int cx = 3 + (int)(H(v, 1, 4030) * 10);
        c.Line(cx, 3, cx + 1, 9, CragDark);
        c.Line(cx + 1, 9, cx - 1, 14, CragDark);
        // The grass of the plateau hangs over the top.
        Color lip = p.Snow ? Snow : p.Grass, lipDark = p.Snow ? SnowShade : p.GrassDark;
        for (int x = 0; x < 16; x++)
        {
            int hang = 1 + (H(x, v, 4040) < 0.35f ? 1 : 0) + (H(x, v, 4041) < 0.12f ? 1 : 0);
            for (int y = 0; y < hang; y++) c.Set(x, y, y == hang - 1 ? lipDark : lip);
        }
        if (!p.Snow && s != 3)
            for (int i = 0; i < 3; i++)
            {
                int vx = (int)(H(i, v, 4050) * 15);
                for (int y = 2; y < 4 + (int)(H(i, v, 4051) * 6); y++) c.Set(vx, y, i % 2 == 0 ? p.GrassDark : p.Grass);
            }
        return c;
    }

    static Canvas MakeStairs(int s)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        for (int step = 0; step < 4; step++)
        {
            int y0 = step * 4;
            for (int x = 0; x < 16; x++)
            {
                c.Set(x, y0, step == 0 ? (p.Snow ? Snow : p.GrassDark) : (p.Snow ? Snow : CragHi));
                c.Set(x, y0 + 1, p.Snow ? SnowShade : CragLight);
                c.Set(x, y0 + 2, Stone);
                c.Set(x, y0 + 3, CragDark);
            }
            c.Set(1 + step * 3, y0 + 2, CragDark);
        }
        // Rock walls at the sides of the stairs.
        for (int y = 0; y < 16; y++)
        {
            c.Set(0, y, CragDark);
            c.Set(15, y, CragDark);
        }
        return c;
    }

    static Canvas MakeGravel(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        Color baseC = p.Snow ? Hex(0xD6DEE8) : Hex(0x9A8E7C), dark = p.Snow ? Hex(0xB4C0CE) : Hex(0x7E7264), light = p.Snow ? Snow : Hex(0xB4A894);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float n = H(x, y, 4100 + v);
                c.Set(x, y, n < 0.15f ? dark : n > 0.88f ? light : baseC);
            }
        // A few pebbles.
        for (int i = 0; i < 3; i++)
        {
            int px = 2 + (int)(H(i, v, 4110) * 12), py = 2 + (int)(H(i, v, 4111) * 12);
            c.Set(px, py, p.Snow ? Snow : CragLight);
            c.Set(px + 1, py, p.Snow ? SnowShade : Stone);
            c.Set(px, py + 1, p.Snow ? SnowShade : CragDark);
        }
        return c;
    }

    static Canvas MakeFloor(int v)
    {
        var c = new Canvas(16, 16);
        Color plank = Hex(0xA8723F), plankLight = Hex(0xBD8650), plankDark = Hex(0x8A5A33), gap = Hex(0x5E3A20);
        for (int row = 0; row < 4; row++)
        {
            int y0 = row * 4;
            int joint = (row * 7 + v * 5) % 16;
            for (int x = 0; x < 16; x++)
            {
                c.Set(x, y0, plankLight);
                c.Set(x, y0 + 1, plank);
                c.Set(x, y0 + 2, H(x, row, 4200 + v) < 0.2f ? plankDark : plank);
                c.Set(x, y0 + 3, gap);
            }
            c.VLine(joint, y0, y0 + 2, gap);
        }
        return c;
    }

    static Canvas MakeWall(bool window)
    {
        var c = new Canvas(16, 16);
        Color paper = Hex(0xD9C49A), paperDark = Hex(0xC4AC80), stripe = Hex(0xB89A6E), trim = Hex(0x6E4426), trimLight = Hex(0x8A5A33);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, x % 4 == 1 ? stripe : (x + y) % 7 == 0 ? paperDark : paper);
        // Skirting board at the bottom.
        c.Rect(0, 13, 16, 3, trim);
        c.HLine(0, 15, 13, trimLight);
        if (window)
        {
            c.Rect(3, 2, 10, 9, trim);
            c.Rect(4, 3, 8, 7, Hex(0x8FC1DE));
            c.HLine(4, 11, 6, trim);
            c.VLine(7, 3, 9, trim);
            c.Set(5, 4, Hex(0xCFE8F5));
            c.Set(9, 4, Hex(0xCFE8F5));
            c.HLine(2, 13, 11, trimLight);
        }
        return c;
    }

    static Canvas MakeWallTop()
    {
        var c = new Canvas(16, 16);
        Color beam = Hex(0x5E3A20), beamLight = Hex(0x7A4A28), dark = Hex(0x2E1E14);
        c.Rect(0, 0, 16, 16, dark);
        c.Rect(0, 10, 16, 6, beam);
        c.HLine(0, 15, 10, beamLight);
        for (int x = 2; x < 16; x += 6) c.Set(x, 13, dark);
        return c;
    }

    static Canvas MakeWallSide()
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, Hex(0x2E1E14));
        c.Rect(0, 0, 4, 16, Hex(0x5E3A20));
        c.Rect(12, 0, 4, 16, Hex(0x5E3A20));
        return c;
    }

    static Canvas MakeDoorMat()
    {
        var c = new Canvas(16, 16);
        c.Rect(2, 4, 12, 9, Hex(0x8A3D31));
        c.Rect(3, 5, 10, 7, Hex(0xA34B3B));
        for (int x = 3; x < 13; x += 2) c.VLine(x, 5, 11, Hex(0x8A3D31));
        return c;
    }
}
