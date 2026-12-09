using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public const int GrassVariants = 4;

    public static Texture2D[][] Grass = null!;   // [season][variant]
    public static Texture2D[][] PathTile = null!; // [season][variant]
    public static Texture2D[][] Fringe = null!;  // [season][N,S,W,E]: grass from that neighbour hanging over this tile
    public static Texture2D[] GrassLip = null!;  // [season]: blades poking up at the meadow's far edge
    public static Texture2D TilledDry = null!, TilledWet = null!, TilledFrost = null!;
    public static Texture2D[] Water = null!;     // animation frames
    public static Texture2D Ice = null!;

    static void BuildTerrain()
    {
        Grass = new Texture2D[4][];
        PathTile = new Texture2D[4][];
        Fringe = new Texture2D[4][];
        GrassLip = new Texture2D[4];
        for (int s = 0; s < 4; s++)
        {
            Grass[s] = new Texture2D[GrassVariants];
            for (int v = 0; v < GrassVariants; v++) Grass[s][v] = Bake(MakeGrass(s, v), $"grass{s}{v}");
            PathTile[s] = new[] { Bake(MakePath(s, 0), $"path{s}0"), Bake(MakePath(s, 1), $"path{s}1") };
            Fringe[s] = new Texture2D[4];
            for (int d = 0; d < 4; d++) Fringe[s][d] = Bake(MakeFringe(s, d), $"fringe{s}{d}");
            GrassLip[s] = Bake(MakeLip(s), $"lip{s}");
        }

        TilledDry = Bake(MakeTilled(Hex(0x8A6042), Hex(0xA0744F), Hex(0x6E4A31), false), "tilled");
        TilledWet = Bake(MakeTilled(Hex(0x5A3D29), Hex(0x6C4B33), Hex(0x42301F), false), "tilledwet");
        TilledFrost = Bake(MakeTilled(Hex(0x8A6042), Hex(0xA0744F), Hex(0x6E4A31), true), "tilledfrost");

        Water = new Texture2D[4];
        for (int f = 0; f < 4; f++) Water[f] = Bake(MakeWater(f), $"water{f}");
        Ice = Bake(MakeIce(), "ice");
    }

    static Canvas MakeGrass(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        int seed = 100 + v * 7 + s * 31;
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float n = H(x, y, seed);
                c.Set(x, y, n < 0.10f ? p.GrassDark : n > 0.91f ? p.GrassLight : p.Grass);
            }

        if (p.Snow)
        {
            // Soft drifts: a few blue-shadowed dips and bright sparkles, and the odd grass tip poking through.
            for (int i = 0; i < 3; i++)
            {
                int bx = 1 + (int)(H(i, v, 400) * 12), by = 2 + (int)(H(i, v, 401) * 12);
                c.HLine(bx, bx + 2, by, p.GrassDark);
                c.Set(bx + 1, by - 1, p.GrassHi);
            }
            for (int i = 0; i < 4; i++) c.Set((int)(H(i, v, 402) * 16), (int)(H(i, v, 403) * 16), p.GrassHi);
            if (v == 3)
            {
                c.Set(5, 9, Hex(0x7E9479));
                c.Set(5, 8, Hex(0x95A88E));
                c.Set(11, 4, Hex(0x7E9479));
            }
            return c;
        }

        int blades = 6 + v % 2;
        for (int b = 0; b < blades; b++)
        {
            int bx = 1 + (int)(H(b, v, 200 + s) * 14);
            int by = 4 + (int)(H(b, v, 300 + s) * 11);
            int len = 2 + (int)(H(b, v, 500 + s) * 2);
            int lean = H(b, v, 600 + s) < 0.5f ? -1 : 1;
            c.Set(bx, by + 1, p.GrassDark);
            for (int i = 0; i < len; i++)
            {
                int xx = i == len - 1 && len > 2 ? bx + lean : bx;
                c.Set(xx, by - i, i == len - 1 ? p.GrassHi : p.GrassLight);
            }
        }

        if (v == 3)
        {
            // A couple of tiny meadow flowers.
            var f1 = p.Flowers[(s + 1) % 4];
            var f2 = p.Flowers[(s + 2) % 4];
            c.Set(4, 5, f1);
            c.Set(5, 5, f1);
            c.Set(4, 6, f1.Mul(0.8f));
            c.Set(11, 11, f2);
            c.Set(12, 11, f2);
            c.Set(11, 12, f2.Mul(0.8f));
        }
        return c;
    }

    static Canvas MakePath(int s, int v)
    {
        var c = new Canvas(16, 16);
        bool snow = Pal[s].Snow;
        Color baseC = snow ? Hex(0xCDD4DE) : Hex(0xB08A5E);
        Color dark = snow ? Hex(0xA99886) : Hex(0x957250);
        Color light = snow ? Hex(0xE6ECF3) : Hex(0xC7A276);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float n = H(x, y, 700 + v * 13 + s);
                c.Set(x, y, n < 0.13f ? dark : n > 0.86f ? light : baseC);
            }
        // Pebbles
        for (int i = 0; i < 3; i++)
        {
            int px = 1 + (int)(H(i, v, 710 + s) * 13), py = 1 + (int)(H(i, v, 711 + s) * 13);
            c.Set(px, py, snow ? Hex(0x9AA2AE) : Hex(0xD9D2C4));
            c.Set(px + 1, py, snow ? Hex(0x9AA2AE) : Hex(0xC4BCAE));
            c.Set(px, py + 1, snow ? Hex(0x7F8794) : Hex(0x8E8578));
            c.Set(px + 1, py + 1, snow ? Hex(0x7F8794) : Hex(0x8E8578));
        }
        return c;
    }

    // d: 0 = neighbour above (blades hang down from top), 1 = below, 2 = left, 3 = right.
    static Canvas MakeFringe(int s, int d)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        var shadow = new Color(0, 0, 0, 45);
        for (int i = 0; i < 16; i++)
        {
            int len = 1 + (H(i, d, 800 + s) > 0.45f ? 1 : 0) + (H(i, d, 801 + s) > 0.82f ? 1 : 0);
            if (p.Snow) len = 1 + (H(i / 3, d, 802) > 0.5f ? 1 : 0);
            for (int k = 0; k <= len; k++)
            {
                Color col = k == len ? shadow : (k == len - 1 && !p.Snow ? p.GrassLight : p.Grass);
                if (p.Snow && k < len) col = k == 0 ? p.Grass : p.GrassLight;
                var (x, y) = d switch
                {
                    0 => (i, k),
                    1 => (i, 15 - k),
                    2 => (k, i),
                    _ => (15 - k, i),
                };
                c.Set(x, y, col);
            }
        }
        return c;
    }

    static Canvas MakeLip(int s)
    {
        var p = Pal[s];
        var c = new Canvas(16, 6);
        for (int x = 0; x < 16; x++)
        {
            if (p.Snow)
            {
                int h = 1 + (int)(MathF.Sin(x * 0.8f) * 0.8f + 1);
                for (int k = 0; k < h; k++) c.Set(x, 5 - k, k == h - 1 ? p.GrassHi : p.Grass);
                continue;
            }
            int len = 1 + (int)(H(x, 0, 900 + s) * 4);
            for (int k = 0; k < len; k++)
                c.Set(x, 5 - k, k == len - 1 ? p.GrassHi : k == 0 ? p.Grass : p.GrassLight);
        }
        return c;
    }

    static Canvas MakeTilled(Color baseC, Color light, Color dark, bool frost)
    {
        var c = new Canvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int row = y % 4;
                Color col = row == 0 ? light : row == 3 ? dark : baseC;
                float n = H(x, y, 950);
                if (n < 0.08f) col = dark;
                else if (n > 0.94f) col = light;
                if (frost && row == 0 && H(x, y, 951) < 0.7f) col = Hex(0xE6ECF3);
                if (frost && row == 1 && H(x, y, 952) < 0.25f) col = Hex(0xC9D3DF);
                c.Set(x, y, col);
            }
        return c;
    }

    static Canvas MakeWater(int f)
    {
        var c = new Canvas(16, 16);
        Color deep = Hex(0x3C7DB0), mid = Hex(0x4B90C2), light = Hex(0x6CAEDC), sparkle = Hex(0xCFEAF8);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float a = MathF.Sin((x + f * 4) * MathHelper.TwoPi / 16f + MathF.Sin(y * MathHelper.TwoPi / 16f) * 1.5f);
                float b = MathF.Sin(y * MathHelper.TwoPi / 8f + f * MathHelper.PiOver2) * 0.5f;
                float v = a + b;
                Color col = v > 1.15f ? light : v < -1.05f ? deep : mid;
                c.Set(x, y, col);
            }
        for (int i = 0; i < 2; i++)
        {
            int sx = (int)(H(i, f, 960) * 14), sy = (int)(H(i, f, 961) * 15);
            c.Set(sx, sy, sparkle);
            c.Set(sx + 1, sy, light);
        }
        return c;
    }

    static Canvas MakeIce()
    {
        var c = new Canvas(16, 16);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float n = H(x, y, 970);
                c.Set(x, y, n < 0.12f ? Hex(0xA9CBE3) : n > 0.9f ? Hex(0xE0F0FA) : Hex(0xC3DDEF));
            }
        c.Line(2, 12, 6, 9, Hex(0xE8F4FC));
        c.Line(9, 5, 13, 2, Hex(0xE8F4FC));
        c.Line(5, 3, 8, 6, Hex(0x9EC2DB));
        c.Line(8, 6, 8, 9, Hex(0x9EC2DB));
        return c;
    }
}
