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
            int season = s;
            Cabin[s] = Bake(Raised(() => MakeCabin(season, glowOnly: false)), $"cabin{s}");
            CabinChimney = _chimney;
            StallBack[s] = Bake(MakeStallBack(s), $"stallback{s}");
            StallFront[s] = Bake(MakeStallFront(s), $"stallfront{s}");
            ShippingBin[s] = Bake(MakeBin(s), $"bin{s}");
            Well[s] = Bake(Raised(() => MakeWell(season), rise: 12), $"well{s}");
        }
        CabinGlow = Bake(Raised(() => MakeCabin(0, glowOnly: true), glow: true), "cabinglow");
        BuildMarket();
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

        // Foundation stones, their top a ledge in the sun.
        for (int y = 58; y < 64; y++)
            for (int x = 3; x < 61; x++)
            {
                int row = (y - 58) / 3;
                int bx = (x + row * 3) / 6;
                bool mortar = (y - 58) % 3 == 2 || (x + row * 3) % 6 == 0;
                c.Set(x, y, mortar ? StoneDark : (bx + row) % 2 == 0 ? Stone : StoneLight);
            }
        Bevel(c, 3, 58, 58, 6, 6, 3, 2001);

        // Log walls: each log round, lit along its top, shaded underneath.
        for (int y = 34; y < 58; y++)
        {
            int r = (y - 34) % 4;
            for (int x = 6; x <= 57; x++)
            {
                Color col = r == 0 ? WoodHi : r == 3 ? WoodDark : r == 1 ? WoodLight : Wood;
                if (r is 1 or 2 && H(x / 4, (y - 34) / 4, 2002) < 0.18f) col = Color.Lerp(col, WoodDark, 0.25f);
                c.Set(x, y, col);
            }
        }
        // The gable: upright planks under the roof's edge.
        const float cx = 32, apex = 12, eave = 37, half = 36;
        float slope = (eave - apex) / half;
        for (int x = 6; x <= 57; x++)
        {
            float yf = apex + MathF.Abs(x + 0.5f - cx) * slope;
            for (int y = (int)yf; y < 34; y++)
            {
                int k = x % 4;
                c.Set(x, y, k == 0 ? WoodDark : k == 1 ? WoodHi : WoodLight);
            }
        }
        Solid(c, 6, 57, 14, 57, 0);

        // The roof: green standing-seam metal running back from the gable, edged with a green board.
        var metal = Seams(Hex(0x24502A), Hex(0x3C7A36), Hex(0x5E9E48));
        GableRoof(c, cx, (int)apex, (int)eave, half, 12, p.Snow ? Snowed(metal, half) : metal, Hex(0x6CAA4C), Hex(0x1E3E20), 3);

        // Log ends at the corners, standing out from the wall.
        for (int log = 0; log < 6; log++)
        {
            int y = 34 + log * 4;
            foreach (int x in new[] { 3, 57 })
            {
                c.Rect(x, y, 4, 4, WoodLight);
                c.Rect(x + 1, y + 1, 2, 2, Hex(0xD9AE78));
                c.Set(x + 1, y + 1, Hex(0xE8C89A));
                c.Set(x, y, Color.Transparent);
                c.Set(x + 3, y + 3, WoodDark);
                c.Set(x + 3, y, WoodDark);
                c.Set(x, y + 3, WoodDark);
                c.HLine(x + 1, x + 3, y + 3, WoodDark);
            }
        }
        // Under the eaves, the corners of the walls are in shade.
        Overhang(c, 3, 14, 34, 3, 0.62f);
        Overhang(c, 50, 60, 34, 3, 0.62f);

        // The chimney, a stone stack rising through the shingles.
        StackChimney(c, 13, 5, 9, StoneLight, StoneDark, p.Snow, brick: true);

        // Attic window, round, set into the gable.
        c.Ellipse(atticX, atticY, atticR + 1, atticR + 1, WoodHi);
        c.Ellipse(atticX, atticY, atticR - 1, atticR - 1, Glass);
        c.Set(31, 24, GlassHi);
        c.VLine(32, 22, 28, WoodHi);
        c.HLine(29, 35, 25, WoodHi);
        Inset(c, new Rectangle(29, 22, 7, 7), 1, 1);

        // Main window with shutters and a flower box
        c.Rect(window.X - 1, window.Y - 1, window.Width + 2, window.Height + 2, WoodHi);
        c.Rect(window.X, window.Y, window.Width, window.Height, Glass);
        for (int i = 0; i < 4; i++) c.Set(window.X + 2 + i, window.Y + 4 - i, GlassHi);
        c.Rect(window.X, window.Bottom - 2, window.Width, 2, GlassDark);
        c.VLine(window.X + window.Width / 2, window.Y, window.Bottom - 1, WoodHi);
        c.HLine(window.X, window.Right - 1, window.Y + window.Height / 2, WoodHi);
        Inset(c, window, 2, 1);
        Color shutter = Hex(0x3F6B45), shutterDark = Hex(0x2C4E33);
        foreach (int sx in new[] { window.X - 5, window.Right + 1 })
        {
            c.Rect(sx, window.Y - 1, 4, window.Height + 2, shutter);
            for (int y = window.Y; y < window.Bottom; y += 2) c.HLine(sx, sx + 3, y, shutterDark);
            c.VLine(sx, window.Y - 1, window.Bottom, Lit(shutter, 1.15f));
            for (int y = window.Y - 1; y <= window.Bottom; y++) Shade(c, sx + 4, y, 0.7f);
        }
        Ledge(c, window.X - 2, window.Right + 1, window.Bottom + 1, Wood, WoodDark, 2);
        if (!p.Snow)
        {
            Color[] blooms = s == 2 ? new[] { Hex(0xE08A3A), Hex(0xC9453A) } : new[] { Hex(0xE34B5F), Hex(0xF2A0C0) };
            for (int x = window.X - 1; x <= window.Right; x += 2)
            {
                c.Set(x, window.Bottom, Hex(0x3F7A33));
                c.Set(x + 1, window.Bottom - 1 + (x % 3 == 0 ? 0 : 1), blooms[(x / 2) % 2]);
            }
        }

        // Door, set back in its frame, with a stone step up to it.
        c.Rect(32, 40, 14, 18, WoodDark);
        c.Rect(33, 41, 12, 17, Hex(0x6B4426));
        for (int x = 35; x < 45; x += 3) c.VLine(x, 41, 57, Hex(0x553420));
        c.HLine(33, 44, 41, Hex(0x7E5230));
        c.Rect(doorWindow.X, doorWindow.Y, doorWindow.Width, doorWindow.Height, Glass);
        c.Set(doorWindow.X, doorWindow.Y, GlassHi);
        Inset(c, new Rectangle(33, 41, 12, 17), 2, 1);
        c.Set(42, 50, Gfx.Gold);
        c.HLine(31, 46, 39, Lit(WoodLight, 1.1f)); // the lintel
        Steps(c, 31, 46, 58, 2, StoneLight);

        // Wall lamp
        c.Rect(48, 41, 3, 4, Hex(0x3D3A3A));
        c.Set(49, 42, Hex(0xF7D57A));
        c.Set(49, 43, Hex(0xF7D57A));
        c.HLine(48, 50, 40, Hex(0x5A5656));

        c.Outline(Outline);

        if (p.Snow)
        {
            // Icicles along the eaves at the corners, and snow on the sill.
            for (int x = 1; x < 63; x += 3)
                if (!(x >= 8 && x <= 56) && H(x, 0, 2012) < 0.8f)
                {
                    int y = 34 + (x < 32 ? 0 : 0);
                    c.Set(x, y + 1, Hex(0xDDEAF5));
                    if (H(x, 1, 2012) < 0.5f) c.Set(x, y + 2, Hex(0xBBD3E8));
                }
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
        // The little roof: its open gable dark underneath, its two slopes running back.
        for (int y = 1; y < 10; y++)
            for (int x = 0; x < 32; x++)
                if (InTri(x + 0.5f, y + 0.5f, 16, 0, -1, 10, 33, 10)) c.Set(x, y, Hex(0x2A1C16));
        c.HLine(3, 28, 9, WoodDark);
        var tiles = Shingles(RoofDark, Roof, RoofLight);
        GableRoof(c, 16, 0, 10, 17, 4, Pal[s].Snow ? Snowed(tiles, 17) : tiles, WoodLight, WoodDark, 1);
        c.Outline(Outline);
        if (Pal[s].Snow) c.HLine(4, 27, 21, Snow);
        return c;
    }
}
