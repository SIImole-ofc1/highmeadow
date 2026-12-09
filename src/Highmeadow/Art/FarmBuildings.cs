using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Buildings the farmer can build: a second house, a chicken coop and a barn.</summary>
public static partial class Sprites
{
    public static Texture2D[] House = null!; // [season] 64x72
    public static Texture2D HouseGlow = null!;
    public static Texture2D[] Coop = null!;  // [season] 48x44
    public static Texture2D[] Barn = null!;  // [season] 64x66

    static readonly Color Plaster = Hex(0xEDE2C8), PlasterShade = Hex(0xD6C8A8), Timber = Hex(0x5E3A20);
    static readonly Color Slate = Hex(0x4A5A6E), SlateLight = Hex(0x62748A), SlateDark = Hex(0x34404E);
    static readonly Color BarnRed = Hex(0xA8402F), BarnRedLight = Hex(0xC4573E), BarnRedDark = Hex(0x7A2A22);

    static void BuildFarmhouses()
    {
        House = new Texture2D[4];
        Coop = new Texture2D[4];
        Barn = new Texture2D[4];
        for (int s = 0; s < 4; s++)
        {
            House[s] = Bake(MakeHouse(s, false), $"house{s}");
            Coop[s] = Bake(MakeCoop(s), $"coop{s}");
            Barn[s] = Bake(MakeBarn(s), $"barn{s}");
        }
        HouseGlow = Bake(MakeHouse(0, true), "houseglow");
    }

    /// <summary>Where each building's sprite sits, relative to the bottom-left of its footprint.</summary>
    public static (Texture2D Tex, int Height) BuildingSprite(BuildingKind kind, int season) => kind switch
    {
        BuildingKind.House => (House[season], 72),
        BuildingKind.Coop => (Coop[season], 44),
        BuildingKind.Barn => (Barn[season], 66),
        BuildingKind.Cabin => (Cabin[season], 64),
        _ => (Cabin[season], 64),
    };

    static void PaintGable(Canvas c, int left, int right, int top, int eave, Color dark, Color mid, Color light, bool snow)
    {
        float cx = (left + right) / 2f;
        for (int y = top; y <= eave; y++)
        {
            float t = (y - top) / (float)Math.Max(1, eave - top);
            int half = (int)MathF.Round(t * (right - left) / 2f);
            for (int x = (int)cx - half; x <= (int)cx + half; x++)
            {
                bool seam = (y - top) % 4 == 3;
                Color col = seam ? dark : x < cx ? light : mid;
                if (snow && (y - top) < 4 + (int)(Noise.Hash(x, 0, 77) * 3)) col = (y - top) % 4 == 3 ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        }
        c.HLine((int)cx - (right - left) / 2, (int)cx + (right - left) / 2, eave, dark);
        if (snow) c.HLine((int)cx - (right - left) / 2, (int)cx + (right - left) / 2, eave - 1, Snow);
    }

    static Canvas MakeHouse(int s, bool glowOnly)
    {
        var c = new Canvas(64, 72);
        var p = Pal[s];
        var windows = new[] { new Rectangle(8, 44, 10, 9), new Rectangle(48, 44, 10, 9), new Rectangle(28, 28, 8, 7) };
        if (glowOnly)
        {
            foreach (var r in windows)
            {
                c.Rect(r.X, r.Y, r.Width, r.Height, Warm);
                c.Rect(r.X + 1, r.Y + 1, 3, 3, WarmHi);
            }
            return c;
        }
        // Stone base.
        for (int y = 64; y < 72; y++)
            for (int x = 1; x < 63; x++)
                c.Set(x, y, (y - 64) % 4 == 3 || (x + (y - 64) / 4 * 3) % 7 == 0 ? StoneDark : (x / 7 + y / 4) % 2 == 0 ? Stone : StoneLight);
        // Plaster walls with a timber frame.
        c.Rect(3, 38, 58, 26, Plaster);
        for (int y = 38; y < 64; y++)
            for (int x = 3; x < 61; x++)
                if (Noise.Hash(x, y, 900) < 0.08f) c.Set(x, y, PlasterShade);
        c.Rect(3, 38, 58, 2, Timber);
        c.Rect(3, 62, 58, 2, Timber);
        foreach (int x in new[] { 3, 21, 42, 59 }) c.Rect(x, 38, 2, 26, Timber);
        c.Line(5, 62, 20, 40, Timber);
        c.Line(44, 40, 58, 62, Timber);
        // Upper gable wall and roof.
        PaintGable(c, 0, 63, 6, 38, SlateDark, Slate, SlateLight, p.Snow);
        for (int y = 22; y < 38; y++)
        {
            float t = (y - 22) / 16f;
            int half = (int)(t * 18);
            for (int x = 32 - half; x <= 31 + half; x++) c.Set(x, y, (x % 4 == 0) ? PlasterShade : Plaster);
        }
        // Chimney.
        c.Rect(46, 0, 7, 16, StoneDark);
        c.Rect(47, 1, 5, 14, Stone);
        c.HLine(45, 53, 0, StoneLight);
        // Windows with shutters.
        foreach (var r in windows)
        {
            c.Rect(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2, Timber);
            c.Rect(r.X, r.Y, r.Width, r.Height, Glass);
            c.Rect(r.X + 1, r.Y + 1, 3, 2, GlassHi);
            c.VLine(r.X + r.Width / 2, r.Y, r.Bottom - 1, Timber);
            c.HLine(r.X, r.Right - 1, r.Y + r.Height / 2, Timber);
            if (r.Y > 40)
            {
                c.Rect(r.X - 4, r.Y - 1, 3, r.Height + 2, Hex(0x3E6A55));
                c.Rect(r.Right + 1, r.Y - 1, 3, r.Height + 2, Hex(0x3E6A55));
                c.Rect(r.X - 1, r.Bottom + 1, r.Width + 2, 2, Hex(0xB5452F));
                c.Set(r.X + 1, r.Bottom + 1, Hex(0xF2C14E));
                c.Set(r.X + 5, r.Bottom + 1, Hex(0xEFA3C8));
            }
        }
        // Door, lined up with the door tile.
        c.Rect(33, 46, 14, 18, Timber);
        c.Rect(35, 48, 10, 16, WoodLight);
        for (int x = 37; x < 45; x += 3) c.VLine(x, 48, 63, Wood);
        c.Set(43, 56, GoldM);
        c.Rect(32, 64, 16, 2, StoneLight);
        return c;
    }

    static Canvas MakeCoop(int s)
    {
        var c = new Canvas(48, 44);
        var p = Pal[s];
        // Stilts and walls.
        c.Rect(4, 38, 3, 6, WoodDark);
        c.Rect(41, 38, 3, 6, WoodDark);
        c.Rect(3, 18, 42, 22, BarnRed);
        for (int x = 3; x < 45; x += 4) c.VLine(x, 18, 39, BarnRedDark);
        c.HLine(3, 44, 18, BarnRedLight);
        c.HLine(3, 44, 39, WoodDark);
        // A sloped roof with straw poking out.
        for (int y = 4; y < 20; y++)
        {
            int x0 = 1 + (y - 4) / 5, x1 = 47 - (y - 4) / 5;
            for (int x = x0; x < x1; x++)
            {
                Color col = (y % 3 == 0) ? WoodDark : (y < 8 ? WoodHi : WoodLight);
                if (p.Snow && y < 9) col = y % 3 == 0 ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        }
        c.HLine(0, 47, 19, WoodDark);
        foreach (int x in new[] { 6, 13, 30, 41 }) c.Line(x, 20, x - 1, 22, Hex(0xE8C860));
        // Round window and the little door with a ramp.
        c.Ellipse(36, 27, 4, 4, Timber);
        c.Ellipse(36, 27, 3, 3, Glass);
        c.Set(35, 26, GlassHi);
        c.Rect(18, 24, 12, 16, Timber);
        c.Rect(19, 25, 10, 15, Hex(0x3A2418));
        c.Line(18, 43, 24, 39, WoodLight, 2);
        c.Line(30, 43, 24, 39, WoodLight, 2);
        c.Rect(16, 42, 16, 2, WoodLight);
        return c;
    }

    static Canvas MakeBarn(int s)
    {
        var c = new Canvas(64, 66);
        var p = Pal[s];
        // Gambrel roof: steep lower slopes, shallow upper ones.
        var roof = new[] { new Vector2(32, 2), new Vector2(52, 10), new Vector2(63, 30), new Vector2(0, 30), new Vector2(12, 10) };
        c.Poly(SlateDark, roof);
        for (int y = 3; y < 30; y++)
            for (int x = 0; x < 64; x++)
            {
                if (!c.Has(x, y)) continue;
                Color col = y % 4 == 0 ? SlateDark : x < 32 ? SlateLight : Slate;
                if (p.Snow && (y < 12 || y % 4 == 1 && y < 20)) col = y % 4 == 0 ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        // Red walls with white trim.
        c.Rect(3, 30, 58, 34, BarnRed);
        for (int x = 3; x < 61; x += 4) c.VLine(x, 30, 63, BarnRedDark);
        c.HLine(3, 60, 30, Snow);
        // Loft door.
        c.Rect(26, 16, 12, 11, Snow);
        c.Rect(27, 17, 10, 9, BarnRedDark);
        c.Line(27, 17, 36, 25, Snow);
        c.Line(36, 17, 27, 25, Snow);
        // Big doors with white crosses, centred on the door tile.
        c.Rect(28, 40, 24, 24, Snow);
        c.Rect(29, 41, 22, 23, BarnRed);
        c.VLine(40, 41, 63, Snow);
        c.Line(29, 41, 39, 63, Snow);
        c.Line(39, 41, 29, 63, Snow);
        c.Line(41, 41, 51, 63, Snow);
        c.Line(51, 41, 41, 63, Snow);
        // Small window.
        c.Rect(8, 40, 10, 8, Snow);
        c.Rect(9, 41, 8, 6, Glass);
        c.Set(10, 42, GlassHi);
        c.Rect(0, 64, 64, 2, StoneDark);
        return c;
    }
}
