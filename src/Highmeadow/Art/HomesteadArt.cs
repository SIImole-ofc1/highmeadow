using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The bigger things to build on a farm: greenhouse, workshop, treehouse, windmill, fish pond, hot spring and watchtower.</summary>
public static partial class Sprites
{
    public static Sprite[] Greenhouse = null!, Workshop = null!, Treehouse = null!, Windmill = null!, Watchtower = null!; // [season]
    public static Sprite GreenhouseGlow = null!, WorkshopGlow = null!, TreehouseGlow = null!, WindmillGlow = null!, WatchtowerGlow = null!;
    /// <summary>[season][frame]: the water moves.</summary>
    public static Sprite[][] FishPond = null!, HotSpring = null!;
    /// <summary>[season]: what the pond's fish swim under: the jetty, the lily pads and the reeds. And a pond of the old size, for one that has no room to grow.</summary>
    public static Sprite[] PondOver = null!, SmallPondOver = null!;
    public static Sprite[][] SmallPond = null!;
    public const int WaterFrames = 4;
    /// <summary>The mill's four sails, turning through a quarter of a circle.</summary>
    public static Sprite[] MillSails = null!;
    public const int SailFrames = 14, SailSize = 66;
    /// <summary>Where the sails turn on the windmill's picture, where its smoke-free cap is, and where the workshop's chimney is.</summary>
    public static readonly Point MillHub = new(28, 34);
    public static Point WorkshopChimney;
    /// <summary>The archer on the watchtower: looking left and right, at rest and with the bow drawn.</summary>
    public static Sprite[] WoodenArcher = null!;
    /// <summary>Where the archer stands on the tower's picture (its feet).</summary>
    public static readonly Point ArcherAt = new(20, 33);

    static void BuildHomestead()
    {
        Greenhouse = new Sprite[4];
        Workshop = new Sprite[4];
        Treehouse = new Sprite[4];
        Windmill = new Sprite[4];
        Watchtower = new Sprite[4];
        FishPond = new Sprite[4][];
        SmallPond = new Sprite[4][];
        PondOver = new Sprite[4];
        SmallPondOver = new Sprite[4];
        HotSpring = new Sprite[4][];
        for (int i = 0; i < 4; i++)
        {
            int s = i;
            Greenhouse[s] = Bake(Raised(() => MakeGreenhouse(s, false)), $"greenhouse{s}");
            _chimney = new Point(-1, -1);
            Workshop[s] = Bake(Raised(() => MakeWorkshop(s, false)), $"workshop{s}");
            WorkshopChimney = _chimney;
            Treehouse[s] = Bake(Lined(MakeTreehouse(s, false)), $"treehouse{s}");
            Windmill[s] = Bake(Lined(MakeWindmill(s, false)), $"windmill{s}");
            Watchtower[s] = Bake(Lined(MakeWatchtower(s, false)), $"watchtower{s}");
            FishPond[s] = Enumerable.Range(0, WaterFrames).Select(f => Bake(MakeFishPond(s, f, 6, 5, false), $"pond{s}_{f}")).ToArray();
            SmallPond[s] = Enumerable.Range(0, WaterFrames).Select(f => Bake(MakeFishPond(s, f, 4, 3, false), $"smallpond{s}_{f}")).ToArray();
            PondOver[s] = Bake(MakeFishPond(s, 0, 6, 5, true), $"pondover{s}");
            SmallPondOver[s] = Bake(MakeFishPond(s, 0, 4, 3, true), $"smallpondover{s}");
            HotSpring[s] = Enumerable.Range(0, WaterFrames).Select(f => Bake(MakeSpring(s, f), $"spring{s}_{f}")).ToArray();
        }
        GreenhouseGlow = Bake(Raised(() => MakeGreenhouse(0, true), glow: true), "greenhouseglow");
        WorkshopGlow = Bake(Raised(() => MakeWorkshop(0, true), glow: true), "workshopglow");
        TreehouseGlow = Bake(MakeTreehouse(0, true), "treehouseglow");
        WindmillGlow = Bake(MakeWindmill(0, true), "windmillglow");
        WatchtowerGlow = Bake(MakeWatchtower(0, true), "watchtowerglow");
        MillSails = Enumerable.Range(0, SailFrames).Select(f => Bake(MakeSails(f * MathHelper.PiOver2 / SailFrames), $"sails{f}")).ToArray();
        WoodenArcher = Enumerable.Range(0, 4).Select(f => Bake(MakeArcher(f % 2 == 1, f >= 2), $"archer{f}")).ToArray();
    }

    static Canvas Lined(Canvas c)
    {
        c.Outline(Outline);
        return c;
    }

    // ───────────────────────── Greenhouse ─────────────────────────

    static readonly Color GhFrame = Hex(0xF4F2E8), GhFrameD = Hex(0x9DB0AA), GhGlassHi = Hex(0xE4F8F6), GhGlass = Hex(0xA9D8D4), GhGlassD = Hex(0x6FA8A6);

    static Canvas MakeGreenhouse(int s, bool glowOnly)
    {
        var c = new Canvas(80, 72);
        const float cx = 40;
        static float Rake(float ax) => 10 + ax * 0.62f;
        if (glowOnly)
        {
            // Lamplight behind all that glass.
            for (int y = 12; y < 60; y++)
                for (int x = 4; x < 76; x++)
                    if (y > Rake(MathF.Abs(x + 0.5f - cx)) + 3 && (x - 4) % 9 != 0 && y is not (36 or 49))
                        c.Set(x, y, y > 48 ? H(x / 2, y / 2, 5119) < 0.5f ? Hex(0x4E6A2C) : Hex(0x7C7434) : Color.Lerp(Hex(0x5E4A26), Hex(0xA88644), Math.Clamp((y - 14) / 34f, 0, 1)));
            return c;
        }
        // The front, all glass: the air inside is bright, and full of leaves lower down.
        for (int y = 10; y < 62; y++)
            for (int x = 3; x < 77; x++)
            {
                if (y < Rake(MathF.Abs(x + 0.5f - cx))) continue;
                c.Set(x, y, Color.Lerp(GhGlassHi, GhGlass, Math.Clamp((y - 12) / 34f, 0, 1)));
            }
        // Plants pressed up against it.
        for (int i = 0; i < 26; i++)
        {
            float px = 6 + i * 2.7f, h = 5 + H(i, 3, 5101) * 9;
            if (px is > 31 and < 49) continue;
            var (l, m, d) = i % 3 == 0 ? (Hex(0xA8DC7A), Hex(0x5CAE4C), Hex(0x2F7A3C)) : i % 3 == 1 ? (Hex(0x86CC68), Hex(0x449644), Hex(0x265F36)) : (Hex(0xC4E48A), Hex(0x7ABA54), Hex(0x3F8A40));
            c.Ball(px, 60 - h * 0.5f, 3.2f, h * 0.55f + 1, l, m, d);
        }
        foreach (var (x, y, col) in new[] { (8, 50, 0xE0483Au), (12, 53, 0xE0483Au), (15, 47, 0xF2C14Eu), (21, 51, 0xE0483Au), (26, 48, 0xF08AC0u), (29, 54, 0xE0483Au), (52, 49, 0xF2C14Eu), (57, 53, 0xE0483Au), (61, 47, 0xF08AC0u), (66, 51, 0xE0483Au), (71, 49, 0xF2C14Eu), (74, 54, 0xE0483Au) })
        {
            c.Rect(x, y, 2, 2, Hex(col));
            c.Set(x, y, Lit(Hex(col), 1.4f));
        }
        // The glass in front of them: a sheen, and a slanting glint on every other pane.
        for (int y = 10; y < 62; y++)
            for (int x = 3; x < 77; x++)
            {
                if (!c.Has(x, y)) continue;
                var col = Color.Lerp(c.Get(x, y), GhGlass, 0.16f);
                int slant = ((x + y) % 27 + 27) % 27;
                if (slant is 0 or 1 or 3) col = Color.Lerp(col, Color.White, 0.5f);
                c.Set(x, y, col);
            }
        // White iron bars.
        foreach (int y in new[] { 36, 49 }) { c.HLine(3, 76, y, GhFrame); for (int x = 3; x < 77; x++) Shade(c, x, y + 1, 0.8f); }
        for (int x = 4; x < 77; x += 9)
            for (int y = 12; y < 62; y++)
                if (y >= Rake(MathF.Abs(x + 0.5f - cx))) { c.Set(x, y, GhFrame); Shade(c, x + 1, y, 0.84f); }
        c.VLine(3, 34, 61, GhFrame);
        c.VLine(76, 34, 61, GhFrameD);
        // A low wall of brick to stand on.
        for (int y = 59; y < 72; y++)
            for (int x = 1; x < 79; x++)
            {
                int row = (y - 59) / 4, k = (y - 59) % 4;
                bool joint = k == 3 || (x + row * 4) % 8 == 0;
                c.Set(x, y, joint ? Hex(0x8A5A48) : k == 0 ? Hex(0xD08A6A) : H((x + row * 4) / 8, row, 5102) < 0.4f ? Hex(0xB06A50) : Hex(0xBE7658));
            }
        Ledge(c, 1, 78, 58, Hex(0xE8E2D2), Hex(0xBEB6A2), 1);
        Solid(c, 1, 78, 60, 71, 2);
        // The door, all glass too, with a brass handle.
        c.Rect(32, 42, 17, 28, GhFrameD);
        c.Rect(33, 43, 15, 27, GhFrame);
        c.Rect(35, 45, 11, 10, GhGlass);
        c.Rect(35, 57, 11, 11, Hex(0x5E9A6A));
        c.Rect(35, 57, 11, 2, Hex(0x8CC47C));
        c.Line(35, 53, 43, 45, GhGlassHi, 2);
        c.VLine(40, 45, 67, GhFrame);
        c.Rect(44, 56, 2, 2, GoldM);
        Inset(c, new Rectangle(35, 45, 11, 10), 1, 1);
        Steps(c, 32, 48, 70, 1, StoneLight);
        // A sprouting leaf over it, cut out of tin.
        c.Ball(37.5f, 27, 3.2f, 2.4f, Hex(0x9AD86A), Hex(0x4E9E48), Hex(0x2F7038));
        c.Ball(43.5f, 25.5f, 3.2f, 2.4f, Hex(0xB0E47C), Hex(0x5CB050), Hex(0x2F7038));
        c.VLine(40, 26, 32, Hex(0x2F7038));
        bool snow = Pal[s].Snow;
        // The roof: long panes between white bars, leaves dim underneath, and in winter the snow slides off all but the edges.
        RoofSkin panes = (down, back, side, x, y) =>
        {
            if ((int)down % 10 == 0 || (int)back % 12 == 0) return snow && H(x, y, 5103) < 0.6f ? Snow : GhFrame;
            if (snow && (down > 34 + H((int)back, 1, 5104) * 6 || H(x / 3, y / 2, 5105) < 0.12f)) return H(x, y, 5106) < 0.2f ? SnowShade : Snow;
            float leaves = Noise.Smooth(x * 0.16f, y * 0.2f, 5107);
            var col = Color.Lerp(GhGlass, leaves > 0.56f ? Hex(0x5CA45A) : GhGlassHi, leaves > 0.56f ? 0.5f : 0.35f);
            int slant = (int)(down + back * 0.8f) % 23;
            return slant is 2 or 3 or 5 ? Color.Lerp(col, Color.White, 0.55f) : col;
        };
        GableRoofBy(c, cx, 40, 14, Rake, panes, GhFrame, GhFrameD, 2, 0.8f);
        return c;
    }

    // ───────────────────────── Workshop ─────────────────────────

    static Canvas MakeWorkshop(int s, bool glowOnly)
    {
        var c = new Canvas(80, 72);
        var windows = new[] { new Rectangle(8, 46, 14, 10), new Rectangle(58, 46, 14, 10) };
        if (glowOnly)
        {
            foreach (var r in windows) { c.Rect(r.X, r.Y, r.Width, r.Height, Warm); c.Rect(r.X + 1, r.Y + 1, 4, 3, WarmHi); }
            c.Ellipse(40, 27, 4, 4, Warm);
            return c;
        }
        var p = Pal[s];
        // Brick below, dark boards in the gable.
        for (int y = 36; y < 66; y++)
            for (int x = 2; x < 78; x++)
            {
                int row = y / 3, k = y % 3;
                bool joint = k == 2 || (x + row % 2 * 3) % 7 == 0;
                float n = H((x + row % 2 * 3) / 7, row, 5110);
                c.Set(x, y, joint ? Hex(0x7E5A4A) : n < 0.25f ? Hex(0x9A5844) : n > 0.8f ? Hex(0xC07C5C) : Hex(0xAE6A50));
            }
        for (int y = 64; y < 72; y++)
            for (int x = 1; x < 79; x++)
                c.Set(x, y, (y - 64) % 4 == 3 || (x + (y - 64) / 4 * 3) % 7 == 0 ? StoneDark : (x / 7 + y / 4) % 2 == 0 ? Stone : StoneLight);
        Solid(c, 2, 77, 36, 65, 2);
        UnderRake(c, 40, 10, 40, 42, 2, 77, 36, (x, y) => x % 5 == 0 ? WoodDark : x % 5 == 1 ? WoodLight : Wood);
        c.Rect(2, 35, 76, 2, Timber);
        foreach (int x in new[] { 2, 24, 54, 76 }) c.Rect(x, 36, 2, 28, Timber);
        // A round window up there.
        c.Ellipse(40, 27, 5.5f, 5.5f, Timber);
        c.Ellipse(40, 27, 4, 4, Glass);
        c.Line(37, 27, 40, 24, GlassHi);
        c.VLine(40, 23, 31, Timber);
        c.HLine(36, 44, 27, Timber);
        var slate = Tiles(Hex(0x2F4A48), Hex(0x477068), Hex(0x64928A), 3, 5, 5111);
        GableRoof(c, 40, 10, 40, 42, 13, p.Snow ? Snowed(slate, 42) : slate, WoodLight, Timber, 2);
        StackChimney(c, 55, 4, 8, StoneLight, StoneDark, p.Snow, brick: true);
        foreach (var r in windows)
        {
            c.Rect(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2, Timber);
            c.Rect(r.X, r.Y, r.Width, r.Height, Glass);
            c.Line(r.X + 2, r.Bottom - 3, r.X + 8, r.Y + 1, GlassHi, 2);
            for (int x = r.X + 4; x < r.Right; x += 5) c.VLine(x, r.Y, r.Bottom - 1, Timber);
            c.HLine(r.X, r.Right - 1, r.Y + 5, Timber);
            Inset(c, r, 2, 1);
            Ledge(c, r.X - 2, r.Right + 1, r.Bottom + 1, StoneLight, StoneDark, 1);
        }
        // Wide double doors with iron straps.
        c.Rect(30, 44, 21, 28, Timber);
        c.Rect(32, 46, 17, 24, Wood);
        for (int x = 32; x < 49; x += 4) c.VLine(x, 46, 69, WoodLight);
        for (int x = 35; x < 49; x += 4) c.VLine(x, 46, 69, WoodDark);
        c.VLine(40, 46, 69, Timber);
        foreach (int y in new[] { 50, 63 }) { c.HLine(32, 38, y, MetalDark); c.HLine(42, 48, y, MetalDark); }
        c.Set(38, 57, GoldM); c.Set(42, 57, GoldM);
        Inset(c, new Rectangle(32, 46, 17, 24), 2, 1);
        c.HLine(30, 50, 44, Lit(Timber, 1.3f));
        // The sign: a hammer and a saw, crossed.
        c.Rect(32, 34, 17, 9, Hex(0xE8D8B0));
        c.HLine(32, 48, 42, Hex(0xB09A6A));
        c.Line(35, 41, 44, 35, WoodDark);
        c.Rect(43, 35, 4, 2, MetalDark);
        c.Line(45, 41, 37, 36, Metal);
        c.Line(44, 41, 36, 36, MetalLight);
        c.Rect(45, 40, 2, 2, Hex(0xB5452F));
        // Planks leaning on the wall, and an anvil on its block.
        c.Line(25, 70, 28, 47, WoodHi, 2);
        c.Line(27, 70, 29, 50, WoodLight, 1);
        c.Rect(60, 63, 8, 7, Wood); c.HLine(60, 67, 63, WoodHi); c.VLine(67, 64, 69, WoodDark);
        c.Rect(58, 59, 12, 2, MetalDark); c.HLine(57, 69, 58, Metal); c.HLine(59, 66, 58, MetalLight); c.Rect(62, 61, 4, 2, MetalDark);
        return c;
    }

    // ───────────────────────── Treehouse ─────────────────────────

    static Canvas MakeTreehouse(int s, bool glowOnly)
    {
        var c = new Canvas(72, 104);
        if (glowOnly)
        {
            c.Rect(24, 44, 6, 6, Warm); c.Rect(24, 44, 3, 3, WarmHi);
            c.Rect(43, 44, 6, 6, Warm); c.Rect(43, 44, 3, 3, WarmHi);
            c.Ellipse(20, 70, 2, 2, WarmHi);
            return c;
        }
        var (l, m, d) = s switch
        {
            0 => (Hex(0xB6E07A), Hex(0x6CB850), Hex(0x3A8442)),
            1 => (Hex(0x8CCB5C), Hex(0x3F9444), Hex(0x22603A)),
            2 => (Hex(0xF6C05A), Hex(0xDC7A32), Hex(0x97422A)),
            _ => (Hex(0xFFFFFF), Hex(0x7FA892), Hex(0x33604A)),   // an evergreen's crown, with snow on it
        };
        void Leaves(float x, float y, float rx, float ry, int seed)
        {
            c.Ball(x, y, rx, ry, l, m, d, 0.42f, -0.22f);
            for (int i = 0; i < rx * ry * 0.16f; i++)
            {
                float a = H(i, seed, 5120) * MathF.Tau, r = MathF.Sqrt(H(i, seed, 5121)) * 0.95f;
                int px = (int)(x + MathF.Cos(a) * rx * r), py = (int)(y + MathF.Sin(a) * ry * r);
                var col = r * MathF.Sin(a) < -0.2f ? l : H(i, seed, 5122) < 0.5f ? m : d;
                c.Tint(px, py, col); c.Tint(px + 1, py, col);
                if (s == 0 && H(i, seed, 5123) < 0.16f) c.Tint(px, py, Hex(0xFFD6E8));
            }
        }
        // The crown behind the house.
        foreach (var (x, y, rx, ry, k) in new[] { (36f, 20f, 22f, 17f, 1), (15f, 32f, 14f, 13f, 2), (57f, 32f, 14f, 13f, 3), (24f, 13f, 13f, 11f, 4), (49f, 13f, 13f, 11f, 5) }) Leaves(x, y, rx, ry, k);
        // The trunk, wide at the foot, with a door in it.
        for (int y = 52; y < 104; y++)
        {
            float t = (y - 52) / 52f, half = 9.5f + (t > 0.7f ? (t - 0.7f) * 24 : 0) + MathF.Sin(y * 0.4f) * 0.6f;
            for (int x = (int)(36 - half); x <= (int)(36 + half); x++)
            {
                float u = (x + 0.5f - 36) / half;
                var col = u < -0.45f ? TrunkLight : u > 0.5f ? TrunkDark : Trunk;
                if (H(x, y / 5, 5124) < 0.16f) col = TrunkDark;
                c.Set(x, y, col);
            }
        }
        // Two boughs under the floor.
        c.Line(30, 66, 14, 56, Trunk, 4); c.Line(30, 65, 14, 55, TrunkLight);
        c.Line(42, 66, 58, 56, Trunk, 4); c.Line(43, 69, 60, 58, TrunkDark);
        // The house: boards, two windows, a balcony all round.
        for (int y = 36; y < 56; y++)
            for (int x = 18; x < 55; x++)
                c.Set(x, y, x % 5 == 0 ? WoodDark : x % 5 == 1 ? WoodHi : WoodLight);
        Solid(c, 18, 54, 36, 55, 2);
        foreach (int wx in new[] { 24, 43 })
        {
            c.Rect(wx - 1, 43, 8, 8, Timber); c.Rect(wx, 44, 6, 6, Glass); c.Set(wx + 1, 45, GlassHi); c.Set(wx + 2, 45, GlassHi);
            c.VLine(wx + 3, 44, 49, Timber); c.HLine(wx, wx + 5, 47, Timber);
        }
        c.Rect(33, 42, 7, 14, Timber); c.Rect(34, 43, 5, 13, Hex(0x4E8A6A)); c.VLine(36, 43, 55, Hex(0x3A6A52)); c.Set(38, 50, GoldM);
        // Its roof, of shingles, sagging a little.
        for (int x = 12; x < 61; x++)
        {
            float ax = MathF.Abs(x + 0.5f - 36.5f), top = 20 + ax * 0.52f + MathF.Sin(ax * 0.13f) * 1.4f;
            for (int y = (int)top; y < top + 9 && y < 40; y++)
            {
                int row = (int)(y - top) / 3;
                var col = (int)(y - top) % 3 == 2 ? Hex(0x6A2F28) : (x + row * 2) % 4 == 0 ? Hex(0x8C4236) : x < 36 ? Hex(0xC9654A) : Hex(0xA84F3E);
                if (s == 3 && (row < 2 || H(x, y, 5125) < 0.4f)) col = H(x, y, 5126) < 0.15f ? SnowShade : Snow;
                c.Set(x, y, col);
            }
            for (int i = 0; i < 2; i++) Shade(c, x, (int)top + 9 + i, 0.68f);
        }
        // The balcony: a floor and its rail.
        c.Rect(11, 56, 51, 3, Wood); c.HLine(11, 61, 56, WoodHi); c.HLine(11, 61, 58, WoodDark);
        for (int x = 11; x < 62; x += 5) if (x is < 31 or > 41) { c.VLine(x, 50, 56, WoodLight); Shade(c, x + 1, 54, 0.8f); }
        c.HLine(11, 31, 50, WoodHi); c.HLine(41, 61, 50, WoodHi);
        for (int x = 28; x < 46; x++) { Shade(c, x, 59, 0.6f); Shade(c, x, 60, 0.72f); Shade(c, x, 61, 0.84f); }
        // A rope ladder down to the grass, and a lantern on a hook.
        c.VLine(54, 58, 101, Hex(0xC9A878)); c.VLine(60, 58, 100, Hex(0xA88858));
        for (int y = 62; y < 101; y += 5) { c.HLine(54, 60, y, WoodLight); c.HLine(54, 60, y + 1, WoodDark); }
        c.VLine(20, 59, 66, MetalDark); c.Rect(18, 67, 5, 6, MetalDark); c.Rect(19, 68, 3, 4, Hex(0xFFE7A0));
        // The door in the trunk, arched, with a tiny window, a mat, and mushrooms beside it.
        c.Ellipse(36, 88, 7, 9, Timber); c.Rect(29, 88, 15, 15, Timber);
        c.Ellipse(36, 88, 5.4f, 7.4f, Wood); c.Rect(31, 88, 11, 15, Wood);
        for (int x = 31; x < 42; x += 3) c.VLine(x, 86, 102, WoodLight);
        c.Rect(34, 85, 5, 4, Glass); c.Set(35, 86, GlassHi); c.Set(40, 95, GoldM);
        Inset(c, new Rectangle(31, 88, 11, 15), 1, 1);
        c.HLine(29, 43, 103, StoneLight);
        c.Ball(24, 99, 3, 2.2f, Hex(0xF08A7A), Hex(0xC23E3A), Hex(0x7E2428)); c.Rect(23, 100, 2, 3, Hex(0xF0E4D0)); c.Set(23, 98, Color.White);
        c.Ball(50, 101, 2.2f, 1.6f, Hex(0xF08A7A), Hex(0xC23E3A), Hex(0x7E2428)); c.Rect(49, 102, 2, 2, Hex(0xF0E4D0));
        // Leaves in front, at the corners.
        Leaves(9, 47, 8, 8, 6); Leaves(64, 46, 8, 8, 7); Leaves(36, 11, 11, 7, 8);
        return c;
    }

    // ───────────────────────── Windmill ─────────────────────────

    static Canvas MakeWindmill(int s, bool glowOnly)
    {
        var c = new Canvas(56, 96);
        if (glowOnly)
        {
            c.Rect(25, 51, 6, 7, Warm); c.Rect(25, 51, 3, 3, WarmHi);
            c.Rect(15, 74, 5, 6, Warm); c.Rect(36, 74, 5, 6, Warm);
            return c;
        }
        bool snow = Pal[s].Snow;
        // The tower: whitewashed, tapering, on a stone foot.
        for (int y = 30; y < 96; y++)
        {
            float half = 14 + (y - 30) / 66f * 9.5f;
            for (int x = (int)(28 - half); x < (int)(28 + half); x++)
            {
                float u = (x + 0.5f - 28) / half;
                bool stone = y >= 82;
                Color col;
                if (stone)
                {
                    int row = (y - 82) / 4;
                    col = (y - 82) % 4 == 3 || (x + row * 3) % 7 == 0 ? StoneDark : H((x + row * 3) / 7, row, 5130) < 0.5f ? Stone : StoneLight;
                }
                else col = H(x, y, 5131) < 0.07f ? PlasterShade : H(x / 5, y / 4, 5132) < 0.05f ? Hex(0xC4A890) : Plaster;
                float k = u < -0.75f ? 0.98f : u < -0.2f ? 1.12f : u < 0.25f ? 1f : u < 0.65f ? 0.86f : 0.72f;
                c.Set(x, y, Lit(col, k));
            }
        }
        // Beams round it, and the gallery.
        foreach (int y in new[] { 46, 82 })
        {
            float half = 14 + (y - 30) / 66f * 9.5f;
            c.HLine((int)(28 - half), (int)(28 + half) - 1, y, Timber);
            for (int x = (int)(28 - half); x < 28 + half; x++) Shade(c, x, y + 1, 0.78f);
        }
        // The cap: shingles, round, with a little ball on top.
        for (int y = 8; y < 32; y++)
        {
            float t = (y - 8) / 24f, half = 2 + 15.5f * MathF.Sin(MathF.Min(1, t * 1.05f) * MathF.PI / 2);
            for (int x = (int)(28 - half); x < (int)(28 + half); x++)
            {
                float u = (x + 0.5f - 28) / half;
                int row = (y - 8) / 3;
                var col = (y - 8) % 3 == 2 ? Hex(0x5E2C26) : (x + row * 2) % 4 == 0 ? Hex(0x7E3A2E) : u < -0.2f ? Hex(0xCB6A4C) : u < 0.4f ? Hex(0xAE5440) : Hex(0x8A4034);
                if (snow && (t < 0.75f || H(x, y, 5133) < 0.45f)) col = u > 0.35f ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        }
        for (int x = 12; x < 44; x++) for (int i = 0; i < 3; i++) Shade(c, x, 32 + i, 0.6f + i * 0.13f);
        c.VLine(28, 3, 8, WoodDark); c.Ball(28.5f, 3, 2, 2, GoldL, GoldM, GoldD);
        // A window halfway up, and two small ones by the door.
        c.Rect(24, 50, 8, 9, Timber); c.Rect(25, 51, 6, 7, Glass); c.Set(26, 52, GlassHi); c.Set(27, 52, GlassHi); c.VLine(28, 51, 57, Timber); c.HLine(25, 30, 54, Timber);
        Ledge(c, 23, 32, 59, WoodLight, WoodDark, 1);
        foreach (int wx in new[] { 15, 36 }) { c.Rect(wx - 1, 73, 7, 8, Timber); c.Rect(wx, 74, 5, 6, Glass); c.Set(wx + 1, 75, GlassHi); c.VLine(wx + 2, 74, 79, Timber); }
        // The door, and the hopper's chute with a sack under it.
        c.Rect(22, 73, 13, 23, Timber); c.Ellipse(28.5f, 74, 6.5f, 4, Timber);
        c.Rect(24, 74, 9, 21, Hex(0x3E7A8A)); c.Ellipse(28.5f, 75, 4.5f, 3, Hex(0x3E7A8A));
        c.VLine(26, 74, 94, Hex(0x5A9AAA)); c.VLine(29, 73, 94, Hex(0x2E5A68)); c.Set(31, 85, GoldM);
        Inset(c, new Rectangle(24, 76, 9, 19), 1, 1);
        c.Ball(42, 89, 5, 6, Hex(0xF4E8CC), Hex(0xD8C49A), Hex(0xA68C60)); c.Rect(40, 82, 4, 2, Hex(0xA68C60)); c.HLine(39, 44, 81, Hex(0xF4E8CC));
        c.HLine(40, 44, 89, Hex(0xB59A6C)); c.HLine(40, 43, 91, Hex(0xB59A6C));
        c.Ball(12, 91, 4.4f, 4.6f, Hex(0xF4E8CC), Hex(0xD8C49A), Hex(0xA68C60)); c.Set(12, 86, Hex(0xA68C60));
        // The axle the sails turn on.
        c.Ball(28, 34, 3.2f, 3.2f, WoodHi, Wood, WoodDark);
        return c;
    }

    /// <summary>Four sails of canvas on a lattice, turned by an angle.</summary>
    static Canvas MakeSails(float angle)
    {
        var c = new Canvas(SailSize, SailSize);
        const float mid = SailSize / 2f;
        for (int y = 0; y < SailSize; y++)
            for (int x = 0; x < SailSize; x++)
            {
                float dx = x + 0.5f - mid, dy = y + 0.5f - mid;
                for (int k = 0; k < 4; k++)
                {
                    float a = angle + k * MathHelper.PiOver2, ca = MathF.Cos(a), sa = MathF.Sin(a);
                    float along = dx * ca + dy * sa, across = -dx * sa + dy * ca;
                    if (along is < 1 or > 31.5f) continue;
                    if (MathF.Abs(across) < 0.95f) { c.Set(x, y, across < 0 ? WoodLight : WoodDark); break; }
                    if (along < 7 || across is < 0.9f or > 7.6f) continue;
                    // The lattice, with canvas stretched over it.
                    bool bar = across > 6.7f || along is < 8 or > 30.6f || (int)along % 6 == 0;
                    c.Set(x, y, bar ? Wood : across < 4 ? Hex(0xF6EEDC) : Hex(0xDCCFB4));
                    break;
                }
            }
        c.Ball(mid, mid, 3, 3, WoodHi, Wood, WoodDark);
        c.Set((int)mid, (int)mid, MetalDark);
        c.Outline(Outline);
        return c;
    }

    // ───────────────────────── Pond and spring ─────────────────────────

    /// <summary>
    /// A fish pond so many tiles wide and deep: water in a ring of stones, reeds, lily pads, and a jetty out to the middle.
    /// Painted twice: all of it, and (over) only what the fish swim under.
    /// </summary>
    static Canvas MakeFishPond(int s, int frame, int tw, int th, bool over)
    {
        int w = tw * 16, h = th * 16 + 2;
        var c = new Canvas(w, h);
        bool ice = Pal[s].Snow;
        float cx = w / 2f, cy = h / 2f, rx = w / 2f - 5, ry = h / 2f - 6;
        var (abyss, deep, water, shallow, light, glint) = ice
            ? (Hex(0x8CB4D4), Hex(0x9CC0DC), Hex(0xBCDCEE), Hex(0xCCE6F4), Hex(0xDCF0F8), Hex(0xFFFFFF))
            : (Hex(0x234E80), Hex(0x2C5F94), Hex(0x3F86BC), Hex(0x5CA6C8), Hex(0x64AEDA), Hex(0xD4F2FF));
        float Edge(float a) => 1 + 0.04f * MathF.Sin(a * 3) + 0.03f * MathF.Sin(a * 5 + 2);
        // The jetty's column of tiles, and where it ends out over the water.
        int jl = tw / 2 * 16, jr = jl + 15, end = th / 2 * 16 - 3;
        if (!over)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx), e = Edge(a);
                    if (r > e) continue;
                    float depth = 1 - r / e + (Noise.Smooth(x / 9f, y / 7f, 5144) - 0.5f) * 0.12f;
                    var col = depth > 0.62f ? abyss : depth > 0.4f ? deep : depth > 0.2f ? Color.Lerp(water, deep, 0.35f) : depth > 0.09f ? water : shallow;
                    if (dy < 0 && 1 - r / e < 0.11f) col = Lit(col, 0.7f);           // the bank's shadow on the far side
                    if (ice)
                    {
                        if (H(x / 6 + y / 5, y / 4, 5140) < 0.12f) col = light;
                        if ((x * 2 + y * 3) % 47 == 0) col = glint;
                        float hx = (x + 0.5f - jl - 8) / 9f, hy = (y - (end - 13)) / 5.4f, hole = hx * hx + hy * hy;
                        if (hole < 1) col = Hex(0x24507E); else if (hole < 1.5f) col = glint;     // a hole kept open off the end of the jetty
                    }
                    else
                    {
                        float wave = MathF.Sin((y + frame * 0.9f) * 1.35f + MathF.Sin(x * 0.2f + frame * MathF.Tau / WaterFrames) * 1.6f);
                        if (wave > 0.86f && H(x / 5, y, 5141) < 0.42f) col = light;
                        else if (depth < 0.2f && H(x / 2, y / 2, 5145) < 0.10f) col = Lit(col, 0.86f);   // pebbles in the shallows
                        if (H(x, y, 5142 + frame) < 0.005f) col = glint;
                        // Dark under the planks, and a little beyond them.
                        if (x >= jl - 2 && x <= jr + 3 && y >= end - 1) col = Lit(col, 0.72f);
                    }
                    c.Set(x, y, col);
                }
            // Stones all round, the near ones bigger.
            int n = (int)(MathF.PI * (rx + ry) / 6.2f);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.3f * H(i, 1, 5143)) / n * MathF.Tau - MathF.PI / 2, e = Edge(a) * 1.05f;
                float x = cx + MathF.Cos(a) * rx * e, y = cy + MathF.Sin(a) * ry * e, big = 3 + H(i, 2, 5143) * 1.5f + (MathF.Sin(a) > 0.4f ? 0.5f : 0);
                if (y > cy && x > jl - 3 && x < jr + 4) continue;                     // (the jetty's there)
                x = Math.Clamp(x, big * 1.1f, w - 1 - big * 1.1f);
                y = Math.Clamp(y, big, h - 2 - big * 0.7f);
                var (sl, sm, sd) = H(i, 3, 5143) < 0.5f ? (StoneHi, StoneLight, Stone) : (StoneLight, Stone, StoneDark);
                c.Ball(x, y, big * 1.1f, big * 0.82f, sl, sm, sd);
                if (ice) c.Ball(x, y - big * 0.42f, big * 0.9f, big * 0.4f, Snow, Snow, SnowShade);
                else if (H(i, 4, 5143) < 0.3f) c.Ball(x - 1, y - big * 0.4f, big * 0.55f, big * 0.3f, Hex(0x9CCB68), Hex(0x5C9A48), Hex(0x3C7038));
            }
        }
        // The planks, each a little different, on posts.
        for (int y = end; y < h; y++)
            for (int x = jl; x <= jr; x++)
            {
                int plank = (y - end) / 5, at = (y - end) % 5;
                bool shortOne = H(plank, 1, 5146) < 0.25f && (x == jl || x == jr);
                if (shortOne) continue;
                var col = at == 4 ? WoodDark : at == 0 ? WoodHi : H(plank, 2, 5146) < 0.35f ? Wood : WoodLight;
                if (at is 1 or 2 or 3 && H(x / 3, y, 5147) < 0.13f) col = Lit(col, 0.86f);
                if (at == 2 && (x == jl + 2 || x == jr - 2)) col = WoodDark;                 // nails
                if (ice && at < 2 && H(x / 2, plank, 5148) < 0.3f) col = Snow;
                c.Set(x, y, col);
            }
        c.VLine(jl, end, h - 1, WoodDark);
        c.VLine(jr, end, h - 1, WoodDark);
        foreach (int y in new[] { end - 3, (end + h) / 2 })
            foreach (int x in new[] { jl - 1, jr - 1 })
            {
                c.Rect(x, y, 3, 8, Wood); c.VLine(x, y, y + 7, WoodLight); c.VLine(x + 2, y, y + 7, WoodDark);
                c.HLine(x, x + 2, y, WoodHi);
                if (ice) c.HLine(x, x + 2, y - 1, Snow);
            }
        // Reeds at both sides, thickest at the back.
        var (rl, rd) = s switch { 2 => (Hex(0xD8B45A), Hex(0x9A7434)), 3 => (Hex(0xC8B890), Hex(0x8A7A5A)), _ => (Hex(0x86C25A), Hex(0x3F7E3E)) };
        foreach (var (u, v, tall) in new[] { (0.07f, 0.44f, 11), (0.10f, 0.36f, 14), (0.14f, 0.30f, 13), (0.18f, 0.25f, 10), (0.84f, 0.29f, 12), (0.88f, 0.35f, 14), (0.92f, 0.43f, 11) })
        {
            int x = (int)(u * w), y = (int)(v * h);
            c.Line(x, y, x + 1, y - tall, rl); c.VLine(x + 1, y - 3, y, rd);
            if (tall > 11) c.Rect(x + 1, y - tall - 3, 2, 4, Hex(0x6E4426));
        }
        if (!ice)
        {
            // Lily pads, more of them in a bigger pond, and somebody on one of them.
            var pads = new List<(float U, float V, bool Bloom)> { (0.22f, 0.66f, true), (0.33f, 0.77f, false), (0.83f, 0.58f, false), (0.33f, 0.27f, true) };
            if (tw > 4) pads.AddRange(new[] { (0.16f, 0.55f, false), (0.27f, 0.72f, false), (0.77f, 0.68f, true), (0.68f, 0.22f, false) });
            for (int i = 0; i < pads.Count; i++)
            {
                var (u, v, bloom) = pads[i];
                int x = (int)(u * w), y = (int)(v * h);
                c.Ball(x, y, 3.6f, 2.1f, Hex(0x9AD468), Hex(0x4FA04A), Hex(0x2E7040));
                c.Set(x + 2, y, Hex(0x2E7040));
                if (bloom && s < 2) { c.Set(x - 1, y - 1, Hex(0xFFD0E4)); c.Set(x, y - 2, Color.White); c.Set(x + 1, y - 1, Hex(0xF48AB8)); c.Set(x, y - 1, Hex(0xFFE08A)); }
                else if (tw > 4 && i == 2)
                {
                    c.Rect(x - 2, y - 3, 4, 3, Hex(0x6FBF4E)); c.HLine(x - 1, x, y - 1, Hex(0xE4F0B0));
                    c.Set(x - 2, y - 4, Hex(0xF6F0C0)); c.Set(x + 1, y - 4, Hex(0xF6F0C0)); c.Set(x + 2, y - 1, Hex(0x3F8A3A)); c.Set(x - 3, y - 1, Hex(0x3F8A3A));
                }
            }
        }
        if (!over) c.Outline(Outline);
        return c;
    }

    /// <summary>A hot spring among boulders, 4 tiles by 3.</summary>
    static Canvas MakeSpring(int s, int frame)
    {
        var c = new Canvas(64, 50);
        const float cx = 32, cy = 25;
        var (deep, water, light, glint) = (Hex(0x3E9CA8), Hex(0x62C4C8), Hex(0x96E2DC), Hex(0xE8FFFA));
        // The rim of a pool is never quite round.
        float Edge(float a) => 1 + 0.05f * MathF.Sin(a * 3 + 1) + 0.035f * MathF.Sin(a * 5 + 2);
        for (int y = 0; y < 50; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = (x + 0.5f - cx) / 27, dy = (y + 0.5f - cy) / 19, r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx), e = Edge(a);
                if (r > e) continue;
                float depth = 1 - r / e;
                var col = depth > 0.42f ? deep : depth > 0.2f ? Color.Lerp(water, deep, 0.35f) : water;
                if (dy < 0 && depth < 0.13f) col = Lit(col, 0.7f);           // the bank's shadow on the far side
                float wave = MathF.Sin((y + frame * 0.9f) * 1.35f + MathF.Sin(x * 0.22f + frame * MathF.Tau / WaterFrames) * 1.6f);
                if (wave > 0.86f && H(x / 4, y, 5141) < 0.5f) col = light;
                if (H(x, y, 5142 + frame) < 0.006f) col = glint;
                c.Set(x, y, col);
            }
        // Boulders all round.
        for (int i = 0; i < 17; i++)
        {
            float a = (i + 0.3f * H(i, 1, 5143)) / 17 * MathF.Tau - MathF.PI / 2, e = Edge(a) * 1.06f;
            float x = cx + MathF.Cos(a) * 27 * e, y = cy + MathF.Sin(a) * 19 * e, big = 4.4f + H(i, 2, 5143) * 2.2f;
            x = Math.Clamp(x, big, 63 - big);
            y = Math.Clamp(y, big, 48 - big * 0.7f);
            c.Ball(x, y, big * 1.1f, big * 0.82f, Hex(0xB8A894), Hex(0x8A7A6C), Hex(0x564A46));
            if (Pal[s].Snow && MathF.Sin(a) < -0.3f) c.Ball(x, y - big * 0.42f, big * 0.9f, big * 0.4f, Snow, Snow, SnowShade);
            else if (H(i, 4, 5143) < 0.3f) c.Ball(x - 1, y - big * 0.4f, big * 0.55f, big * 0.3f, Hex(0x9CCB68), Hex(0x5C9A48), Hex(0x3C7038));
        }
        // A bucket, a folded towel and a lantern on the flat stone by the way in.
        c.Rect(27, 42, 18, 6, Hex(0xA4988A)); c.HLine(27, 44, 42, Hex(0xCFC4B4)); c.HLine(27, 44, 47, Hex(0x5E544E)); c.HLine(29, 42, 45, Hex(0x8A7E72));
        c.Rect(47, 38, 7, 7, Wood); c.HLine(47, 53, 38, WoodHi); c.HLine(47, 53, 41, MetalDark); c.VLine(53, 39, 44, WoodDark); c.Line(47, 37, 53, 37, MetalDark);
        c.Rect(18, 42, 8, 4, Hex(0xF4F0E8)); c.HLine(18, 25, 43, Hex(0xD9663E)); c.HLine(18, 25, 45, Hex(0xC8C0B0));
        c.Outline(Outline);
        return c;
    }

    // ───────────────────────── Watchtower ─────────────────────────

    static Canvas MakeWatchtower(int s, bool glowOnly)
    {
        var c = new Canvas(40, 84);
        if (glowOnly)
        {
            c.Rect(33, 25, 3, 4, WarmHi);
            return c;
        }
        // Four legs, the back pair in shade, with crossed braces.
        foreach (var (x0, x1, col) in new[] { (12, 11, WoodDark), (26, 27, WoodDark) }) c.Line(x0, 38, x1, 76, col, 2);
        c.Line(8, 44, 31, 62, WoodDark); c.Line(31, 44, 8, 62, Wood);
        c.Line(6, 62, 32, 80, WoodDark); c.Line(32, 62, 6, 80, Wood);
        foreach (var (x0, x1) in new[] { (7, 4), (30, 33) }) { c.Line(x0, 38, x1, 83, Wood, 3); c.Line(x0, 38, x1, 83, WoodLight); }
        // The ladder.
        c.VLine(17, 40, 83, WoodLight); c.VLine(23, 40, 83, Wood);
        for (int y = 43; y < 83; y += 4) c.HLine(17, 23, y, WoodHi);
        // The platform.
        c.Rect(2, 34, 36, 5, Wood); c.HLine(2, 37, 34, WoodHi); c.HLine(2, 37, 38, WoodDark);
        for (int x = 5; x < 37; x += 6) c.VLine(x, 35, 37, WoodDark);
        for (int x = 4; x < 36; x++) { Shade(c, x, 39, 0.6f); Shade(c, x, 40, 0.75f); }
        // Posts and the roof.
        foreach (int x in new[] { 4, 33 }) { c.Rect(x, 13, 2, 22, Wood); c.VLine(x, 13, 34, WoodLight); }
        for (int y = 2; y < 15; y++)
        {
            float half = 3 + (y - 2) * 1.32f;
            for (int x = (int)(20 - half); x < (int)(20 + half); x++)
            {
                int row = (y - 2) / 3;
                var col = (y - 2) % 3 == 2 ? Hex(0x2F4A66) : (x + row * 2) % 4 == 0 ? Hex(0x3E628A) : x < 20 ? Hex(0x6A94BE) : Hex(0x4C769E);
                if (Pal[s].Snow && (y < 11 || H(x, y, 5150) < 0.4f)) col = x > 25 ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        }
        // A pennant on top, a rail in front, and a lantern on its hook.
        c.VLine(20, 0, 3, WoodDark);
        c.HLine(4, 34, 28, WoodHi); c.HLine(4, 34, 29, WoodDark);
        for (int x = 9; x < 33; x += 6) c.VLine(x, 29, 34, WoodLight);
        c.VLine(34, 22, 24, MetalDark); c.Rect(32, 24, 5, 6, MetalDark); c.Rect(33, 25, 3, 4, Hex(0xFFE7A0));
        return c;
    }

    /// <summary>An archer carved out of wood, joints and all, down to the belt (the rail hides the rest).</summary>
    static Canvas MakeArcher(bool left, bool drawn)
    {
        var c = new Canvas(18, 18);
        // Hat with a feather, round head, green tabard.
        c.Ball(8, 7, 3.4f, 3.4f, WoodHi, WoodLight, Wood);
        c.Set(9, 7, Outline); c.Set(11, 7, Outline); c.HLine(9, 10, 9, WoodDark);
        c.Rect(4, 3, 9, 2, Hex(0x3E7A4A)); c.Rect(6, 1, 5, 2, Hex(0x5C9A5A)); c.Line(5, 2, 2, 0, Hex(0xE0533D));
        c.Rect(5, 11, 7, 7, Hex(0x4E8A52)); c.VLine(5, 11, 17, Hex(0x74B06C)); c.VLine(11, 11, 17, Hex(0x356640)); c.HLine(5, 11, 16, WoodDark);
        // The arm out, the bow, and the string (drawn back to the cheek, or slack).
        c.Line(8, 12, 14, 11, WoodLight, 2);
        c.Line(14, 5, 16, 8, Hex(0x8A4A2A)); c.VLine(16, 8, 14, Hex(0x8A4A2A)); c.Line(16, 14, 14, 17, Hex(0x8A4A2A));
        if (drawn)
        {
            c.Line(14, 5, 9, 11, Hex(0xF0ECE0)); c.Line(14, 17, 9, 11, Hex(0xF0ECE0));
            c.HLine(9, 17, 11, Hex(0xE8C88A)); c.Set(17, 11, MetalLight);
        }
        else c.VLine(14, 6, 16, Hex(0xF0ECE0));
        c.Outline(Outline);
        if (!left) return c;
        var f = new Canvas(18, 18);
        f.Blit(c, 0, 0, true);
        return f;
    }
}
