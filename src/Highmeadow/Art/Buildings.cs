using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public static Sprite[] Cabin = null!;      // [season] 64x64
    public static Sprite CabinGlow = null!;    // window light, drawn on top at night
    public static Sprite[] StallBack = null!;  // [season] 48x48
    public static Sprite[] StallFront = null!; // [season] 48x48
    public static Sprite[] ShippingBin = null!; // [season] 18x18
    public static Sprite[] Well = null!;       // [season] 32x40

    static readonly Color RoofDark = Hex(0x5E2822), Roof = Hex(0x8A3D31), RoofLight = Hex(0xA34B3B), RoofHi = Hex(0xBD6250);
    static readonly Color Glass = Hex(0x8FC1DE), GlassHi = Hex(0xCFE8F5), GlassDark = Hex(0x5E8FB0);
    static readonly Color Warm = Hex(0xFFD98A), WarmHi = Hex(0xFFF0C4);

    static void BuildBuildings()
    {
        Cabin = new Sprite[4];
        StallBack = new Sprite[4];
        StallFront = new Sprite[4];
        ShippingBin = new Sprite[4];
        Well = new Sprite[4];
        for (int s = 0; s < 4; s++)
        {
            Cabin[s] = Bake(MakeCabin(s, glowOnly: false), $"cabin{s}");
            StallBack[s] = Bake(MakeStallBack(s), $"stallback{s}");
            StallFront[s] = Bake(MakeStallFront(s), $"stallfront{s}");
            ShippingBin[s] = Bake(MakeBin(s), $"bin{s}");
            Well[s] = Bake(MakeWell(s), $"well{s}");
        }
        CabinGlow = Bake(MakeCabin(0, glowOnly: true), "cabinglow");
    }

    static bool InTri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
    {
        float d1 = (x - bx) * (ay - by) - (ax - bx) * (y - by);
        float d2 = (x - cx) * (by - cy) - (bx - cx) * (y - cy);
        float d3 = (x - ax) * (cy - ay) - (cx - ax) * (y - ay);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    static Canvas MakeCabin(int s, bool glowOnly)
    {
        var c = new Canvas(64, 64);
        var p = Pal[s];

        // Window rectangles (shared with the glow overlay).
        var window = new Rectangle(13, 41, 12, 9);
        var doorWindow = new Rectangle(36, 43, 6, 4);
        const float atticX = 32, atticY = 25, atticR = 3.5f;

        if (glowOnly)
        {
            c.Rect(window.X, window.Y, window.Width, window.Height, Warm);
            c.Rect(window.X + 1, window.Y + 1, 4, 3, WarmHi);
            c.VLine(window.X + window.Width / 2, window.Y, window.Bottom - 1, Hex(0xC98A4A));
            c.HLine(window.X, window.Right - 1, window.Y + window.Height / 2, Hex(0xC98A4A));
            c.Rect(doorWindow.X, doorWindow.Y, doorWindow.Width, doorWindow.Height, Warm);
            c.Ellipse(atticX, atticY, atticR - 1, atticR - 1, Warm);
            return c;
        }

        // Foundation stones
        for (int y = 58; y < 64; y++)
            for (int x = 3; x < 61; x++)
            {
                int row = (y - 58) / 3;
                int bx = (x + row * 3) / 6;
                bool mortar = (y - 58) % 3 == 2 || (x + row * 3) % 6 == 0;
                c.Set(x, y, mortar ? StoneDark : (bx + row) % 2 == 0 ? Stone : StoneLight);
            }

        // Log walls
        for (int y = 34; y < 58; y++)
        {
            int r = (y - 34) % 4;
            Color col = r == 0 ? WoodHi : r == 3 ? WoodDark : r == 1 ? WoodLight : Wood;
            c.HLine(6, 57, y, col);
        }
        // Log ends at the corners
        for (int log = 0; log < 6; log++)
        {
            int y = 34 + log * 4;
            foreach (int x in new[] { 3, 57 })
            {
                c.Rect(x, y, 4, 4, WoodLight);
                c.Rect(x + 1, y + 1, 2, 2, Hex(0xD9AE78));
                c.Set(x, y, Color.Transparent);
                c.Set(x + 3, y + 3, WoodDark);
                c.Set(x + 3, y, WoodDark);
                c.Set(x, y + 3, WoodDark);
            }
        }

        // Roof and gable
        for (int y = 0; y < 36; y++)
            for (int x = 0; x < 64; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                bool outer = InTri(fx, fy, 32, 0, -3, 35, 67, 35);
                bool inner = InTri(fx, fy, 32, 12, 9, 35, 55, 35);
                if (inner && y >= 13)
                {
                    // Gable wall: vertical planks
                    int k = x % 4;
                    c.Set(x, y, k == 0 ? WoodDark : k == 1 ? WoodHi : WoodLight);
                }
                else if (outer && y < 35)
                {
                    int stripe = x < 32 ? (x + y) / 3 : (y - x + 96) / 3;
                    bool seam = x < 32 ? (x + y) % 3 == 0 : (y - x + 96) % 3 == 0;
                    Color col = seam ? RoofDark : stripe % 2 == 0 ? Roof : RoofLight;
                    if (x < 32 && (x + y) % 6 == 4 && H(x, y, 2000) < 0.3f) col = RoofHi;
                    c.Set(x, y, col);
                }
            }
        // Barge boards along the gable
        for (int y = 12; y < 35; y++)
        {
            float t = (y - 12) / 23f;
            int lx = (int)MathF.Round(32 - t * 23), rx = (int)MathF.Round(31 + t * 23);
            c.Set(lx, y, WoodHi);
            c.Set(lx + 1, y, WoodLight);
            c.Set(rx, y, WoodHi);
            c.Set(rx - 1, y, WoodLight);
        }
        // Eave trim
        for (int x = 0; x < 64; x++)
            if (c.Has(x, 34) && !(x >= 10 && x <= 54)) c.Set(x, 34, RoofDark);
        // Ridge cap
        c.Set(31, 1, RoofHi);
        c.Set(32, 1, RoofHi);
        c.Set(31, 0, RoofLight);
        c.Set(32, 0, RoofLight);

        // Chimney
        c.Rect(46, 7, 6, 11, Stone);
        c.VLine(46, 7, 17, StoneLight);
        c.VLine(51, 7, 17, StoneDark);
        for (int y = 9; y < 18; y += 3) c.HLine(46, 51, y, StoneDark);
        c.Rect(45, 5, 8, 2, StoneDark);
        c.HLine(45, 52, 5, StoneLight);
        // Carry the stack down to the slope, so no sky shows under its far corner.
        for (int x = 46; x <= 51; x++)
            for (int y = 18; y < 36 && !c.Has(x, y); y++)
                c.Set(x, y, x == 46 ? StoneLight : x == 51 ? StoneDark : Stone);

        // Attic window
        c.Ellipse(atticX, atticY, atticR + 1, atticR + 1, WoodHi);
        c.Ellipse(atticX, atticY, atticR - 1, atticR - 1, Glass);
        c.Set(31, 24, GlassHi);
        c.VLine(32, 22, 28, WoodHi);
        c.HLine(29, 35, 25, WoodHi);

        // Main window with shutters and a flower box
        c.Rect(window.X - 1, window.Y - 1, window.Width + 2, window.Height + 2, WoodHi);
        c.Rect(window.X, window.Y, window.Width, window.Height, Glass);
        for (int i = 0; i < 4; i++) c.Set(window.X + 1 + i, window.Y + 3 - i, GlassHi);
        c.Rect(window.X, window.Bottom - 2, window.Width, 2, GlassDark);
        c.VLine(window.X + window.Width / 2, window.Y, window.Bottom - 1, WoodHi);
        c.HLine(window.X, window.Right - 1, window.Y + window.Height / 2, WoodHi);
        Color shutter = Hex(0x3F6B45), shutterDark = Hex(0x2C4E33);
        foreach (int sx in new[] { window.X - 5, window.Right + 1 })
        {
            c.Rect(sx, window.Y - 1, 4, window.Height + 2, shutter);
            for (int y = window.Y; y < window.Bottom; y += 2) c.HLine(sx, sx + 3, y, shutterDark);
        }
        c.Rect(window.X - 2, window.Bottom + 1, window.Width + 4, 3, WoodDark);
        c.HLine(window.X - 2, window.Right + 1, window.Bottom + 1, Wood);
        if (!p.Snow)
        {
            Color[] blooms = s == 2 ? new[] { Hex(0xE08A3A), Hex(0xC9453A) } : new[] { Hex(0xE34B5F), Hex(0xF2A0C0) };
            for (int x = window.X - 1; x <= window.Right; x += 2)
            {
                c.Set(x, window.Bottom, Hex(0x3F7A33));
                c.Set(x + 1, window.Bottom - 1 + (x % 3 == 0 ? 0 : 1), blooms[(x / 2) % 2]);
            }
        }

        // Door
        c.Rect(32, 40, 14, 18, WoodDark);
        c.Rect(33, 41, 12, 17, Hex(0x6B4426));
        for (int x = 35; x < 45; x += 3) c.VLine(x, 41, 57, Hex(0x553420));
        c.Rect(doorWindow.X, doorWindow.Y, doorWindow.Width, doorWindow.Height, Glass);
        c.Set(doorWindow.X, doorWindow.Y, GlassHi);
        c.Set(42, 50, Gfx.Gold);
        c.Rect(31, 58, 16, 2, StoneLight);
        c.HLine(31, 46, 60, Stone);

        // Wall lamp
        c.Rect(48, 41, 3, 4, Hex(0x3D3A3A));
        c.Set(49, 42, Hex(0xF7D57A));
        c.Set(49, 43, Hex(0xF7D57A));

        c.Outline(Outline);

        if (p.Snow)
        {
            // Snow on the roof planes and icicles along the eaves.
            for (int y = 0; y < 35; y++)
                for (int x = 0; x < 64; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    bool roof = InTri(fx, fy, 32, 0, -3, 35, 67, 35) && !InTri(fx, fy, 32, 12, 9, 35, 55, 35);
                    if (!roof) continue;
                    float depth = x < 32 ? (x + y - 32) : (y - x + 32); // distance from the ridge line
                    if (depth < 5 + H(x, y, 2010) * 2) c.Set(x, y, H(x, y, 2011) < 0.15f ? SnowShade : Snow);
                }
            for (int x = 1; x < 63; x += 3)
                if (!(x >= 10 && x <= 54) && H(x, 0, 2012) < 0.8f)
                {
                    c.Set(x, 35, Hex(0xDDEAF5));
                    if (H(x, 1, 2012) < 0.5f) c.Set(x, 36, Hex(0xBBD3E8));
                }
            c.Rect(46, 4, 7, 2, Snow);
            c.HLine(window.X - 2, window.Right + 1, window.Bottom + 1, Snow);
            c.HLine(window.X - 2, window.Right + 1, window.Bottom, Snow);
        }
        return c;
    }

    static Canvas MakeStallBack(int s)
    {
        var c = new Canvas(48, 48);
        // Posts
        c.Rect(3, 10, 3, 37, WoodDark);
        c.VLine(3, 10, 46, Wood);
        c.Rect(42, 10, 3, 37, WoodDark);
        c.VLine(42, 10, 46, Wood);
        // Back shelf with jars and sacks
        c.Rect(6, 25, 36, 2, Wood);
        c.HLine(6, 41, 25, WoodLight);
        foreach (var (x, col) in new[] { (8, Hex(0xE0782A)), (13, Hex(0x6DA24A)), (18, Hex(0xC9453A)), (29, Hex(0xF2C14E)), (34, Hex(0x9067D6)) })
        {
            c.Rect(x, 20, 4, 5, Hex(0xCFE3EA));
            c.Rect(x, 22, 4, 3, col);
            c.HLine(x, x + 3, 19, WoodLight);
        }
        c.Rect(23, 18, 5, 7, Hex(0xC9A274));
        c.HLine(23, 27, 18, Hex(0xB08A5E));
        c.Set(25, 17, Hex(0x8A6A44));
        // Awning
        for (int y = 3; y < 15; y++)
            for (int x = 0; x < 48; x++)
            {
                bool red = (x / 6) % 2 == 0;
                Color col = red ? Hex(0xC0493A) : Hex(0xF2E6C9);
                if (y < 5) col = red ? Hex(0xD8654F) : Hex(0xFFF6E0);
                if (y > 12) col = red ? Hex(0x9A3428) : Hex(0xD9C9A6);
                c.Set(x, y, col);
            }
        // Scalloped edge
        for (int x = 0; x < 48; x++)
        {
            int k = x % 6;
            bool red = (x / 6) % 2 == 0;
            int depth = k is 0 or 5 ? 0 : k is 1 or 4 ? 1 : 2;
            for (int d = 0; d <= depth; d++) c.Set(x, 15 + d, red ? Hex(0x9A3428) : Hex(0xD9C9A6));
        }
        c.Rect(0, 1, 48, 2, WoodDark);
        c.HLine(0, 47, 1, Wood);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.Rect(0, 0, 48, 2, Snow);
            c.HLine(0, 47, 2, SnowShade);
        }
        return c;
    }

    static Canvas MakeStallFront(int s)
    {
        var c = new Canvas(48, 48);
        // Counter
        c.Rect(2, 31, 44, 16, WoodLight);
        for (int x = 2; x < 46; x += 4) c.VLine(x, 32, 46, Wood);
        c.Rect(1, 28, 46, 3, WoodHi);
        c.HLine(1, 46, 30, WoodDark);
        c.HLine(2, 45, 46, WoodDark);
        // Crate of pumpkins
        c.Rect(5, 24, 11, 5, WoodDark);
        c.HLine(5, 15, 24, Wood);
        if (s != 3)
        {
            c.Ball(8, 23, 2.5f, 2, Hex(0xF09A48), Hex(0xE0782A), Hex(0xB85A1C));
            c.Ball(13, 23, 2.5f, 2, Hex(0xF09A48), Hex(0xE0782A), Hex(0xB85A1C));
            c.Set(8, 21, Hex(0x3F7A33));
            c.Set(13, 21, Hex(0x3F7A33));
        }
        // Seed packets standing in a box
        c.Rect(19, 25, 10, 4, WoodDark);
        foreach (var (x, col) in new[] { (20, Hex(0xD9435E)), (23, Hex(0x6DA24A)), (26, Hex(0xF2C14E)) })
        {
            c.Rect(x, 20, 3, 5, Hex(0xF2E6C9));
            c.Rect(x, 22, 3, 2, col);
        }
        // Basket of berries / apples
        c.Rect(32, 24, 11, 5, Hex(0xB08A5E));
        for (int x = 32; x < 43; x += 2) c.VLine(x, 25, 28, Hex(0x957250));
        foreach (int x in new[] { 34, 37, 40 })
        {
            c.Ball(x, 23, 1.8f, 1.6f, Hex(0xF27A6E), Hex(0xD93B3B), Hex(0xA82A2A));
        }
        // Little price board
        c.Rect(18, 35, 12, 7, Hex(0x3D3A3A));
        c.HLine(20, 27, 37, Hex(0xF2E6C9));
        c.HLine(20, 25, 39, Hex(0xF2E6C9));
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(1, 46, 27, Snow);
            c.HLine(5, 15, 23, Snow);
            c.HLine(32, 42, 23, Snow);
        }
        return c;
    }

    static Canvas MakeBin(int s)
    {
        var c = new Canvas(18, 18);
        c.Rect(1, 6, 16, 11, WoodLight);
        for (int y = 6; y < 17; y += 3) c.HLine(1, 16, y, Wood);
        c.HLine(1, 16, 16, WoodDark);
        c.VLine(1, 6, 16, WoodDark);
        c.VLine(16, 6, 16, WoodDark);
        // Lid
        c.Rect(0, 2, 18, 4, Hex(0x6B4426));
        c.HLine(0, 17, 2, WoodLight);
        c.HLine(0, 17, 5, WoodDark);
        // Metal corners and a coin badge
        c.Rect(1, 6, 2, 2, Metal);
        c.Rect(15, 6, 2, 2, Metal);
        c.Ball(9, 11, 2.5f, 2.5f, Hex(0xFFE08A), Gfx.Gold, Hex(0xC9932E));
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(0, 17, 1, Snow);
            c.HLine(0, 17, 2, Snow);
        }
        return c;
    }

    static Canvas MakeWell(int s)
    {
        var c = new Canvas(32, 40);
        // Stone body
        for (int y = 26; y < 38; y++)
            for (int x = 2; x < 30; x++)
            {
                int row = (y - 26) / 3;
                bool mortar = (y - 26) % 3 == 2 || (x + row * 2) % 5 == 0;
                c.Set(x, y, mortar ? StoneDark : (x / 5 + row) % 2 == 0 ? Stone : StoneLight);
            }
        c.VLine(2, 26, 37, StoneDark);
        c.VLine(29, 26, 37, StoneDark);
        // Rim and water
        c.Ellipse(16, 26, 14, 4, StoneHi);
        c.Ellipse(16, 26, 11, 2.6f, Hex(0x22384A));
        c.HLine(10, 13, 26, Hex(0x4E7A99));
        // Posts and crossbar
        c.Rect(4, 7, 2, 19, WoodDark);
        c.VLine(4, 7, 25, Wood);
        c.Rect(26, 7, 2, 19, WoodDark);
        c.VLine(26, 7, 25, Wood);
        c.HLine(5, 26, 11, WoodLight);
        c.HLine(5, 26, 12, WoodDark);
        c.VLine(16, 13, 18, Hex(0xC9B48A));
        c.Rect(14, 18, 5, 4, Wood);
        c.HLine(14, 18, 18, WoodHi);
        c.Set(19, 19, MetalLight);
        // Little roof
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 32; x++)
                if (InTri(x + 0.5f, y + 0.5f, 16, -1, -1, 9.5f, 33, 9.5f))
                    c.Set(x, y, (x + y) % 3 == 0 ? RoofDark : y < 3 ? RoofLight : Roof);
        c.HLine(0, 31, 8, RoofDark);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 32; x++)
                    if (c.Has(x, y) && InTri(x + 0.5f, y + 0.5f, 16, -1, -1, 9.5f, 33, 9.5f) && y < 4 + (x % 3 == 0 ? 1 : 0))
                        c.Set(x, y, Snow);
            c.HLine(4, 27, 21, Snow);
        }
        return c;
    }
}
