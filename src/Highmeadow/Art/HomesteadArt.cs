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
    public static readonly Point MillHub = new(28, 35);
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
        BuildGrown();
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

    /// <summary>
    /// A house in the top of an oak, its roof running back into the leaves, with a deck all round it. With a room built on
    /// there's a second hut higher up, and with two a lookout beside that one, with a flag and a telescope.
    /// </summary>
    static Canvas MakeTreehouse(int s, bool glowOnly, int g = 0)
    {
        // Everything is measured from the ground; the crown has more height above it when there are huts up there.
        int o = g > 0 ? 50 : 24;
        var c = new Canvas(72, 104 + o);
        if (glowOnly)
        {
            foreach (int wx in new[] { 24, 43 }) { c.Rect(wx, 44 + o, 6, 6, Warm); c.Rect(wx, 44 + o, 3, 3, WarmHi); }
            c.Ellipse(20, 72 + o, 2, 2, WarmHi);
            if (g >= 1) { c.Rect(44, 1 + o, 5, 5, Warm); c.Rect(44, 1 + o, 2, 2, WarmHi); }
            if (g >= 2) c.Ellipse(9.5f, 2.5f + o, 1.5f, 1.5f, WarmHi);
            return c;
        }
        bool snow = Pal[s].Snow;
        var (l, m, d) = s switch
        {
            0 => (Hex(0xB6E07A), Hex(0x6CB850), Hex(0x3A8442)),
            1 => (Hex(0x8CCB5C), Hex(0x3F9444), Hex(0x22603A)),
            2 => (Hex(0xF6C05A), Hex(0xDC7A32), Hex(0x97422A)),
            _ => (Hex(0xFFFFFF), Hex(0x7FA892), Hex(0x33604A)),   // an evergreen's crown, with snow on it
        };
        void Leaves(float x, float y, float rx, float ry, int seed)
        {
            y += o;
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
        if (g > 0)
            foreach (var (x, y, rx, ry, k) in new[] { (36f, -26f, 25f, 20f, 11), (15f, -12f, 14f, 15f, 12), (57f, -12f, 14f, 15f, 13), (24f, -36f, 15f, 11f, 14), (49f, -35f, 15f, 11f, 15) }) Leaves(x, y, rx, ry, k);
        foreach (var (x, y, rx, ry, k) in new[] { (36f, 6f, 28f, 22f, 1), (14f, 26f, 13f, 16f, 2), (58f, 26f, 13f, 16f, 3), (19f, 2f, 17f, 15f, 4), (54f, 2f, 16f, 15f, 5) }) Leaves(x, y, rx, ry, k);

        // The trunk, round, wide at the foot and running out into roots, with a door in it.
        for (int y = 56; y < 104; y++)
        {
            float t = (y - 56) / 48f, half = 9.5f + (t > 0.62f ? MathF.Pow((t - 0.62f) / 0.38f, 2) * 8 : 0) + MathF.Sin(y * 0.4f) * 0.5f;
            for (int x = (int)(36 - half); x <= (int)(36 + half); x++)
            {
                float u = (x + 0.5f - 36) / half;
                var col = u < -0.45f ? TrunkLight : u > 0.5f ? TrunkDark : Trunk;
                if (H(x, y / 6, 5124) < 0.2f) col = Color.Lerp(col, TrunkDark, 0.7f);
                c.Set(x, y + o, Lit(col, u < -0.86f ? 0.92f : u < -0.5f ? 1.12f : u < 0.2f ? 1.02f : u < 0.7f ? 0.88f : 0.7f));
            }
        }
        // Two boughs under the deck, holding it up.
        c.Line(29, 73 + o, 14, 62 + o, Trunk, 4); c.Line(29, 72 + o, 14, 61 + o, TrunkLight);
        c.Line(43, 73 + o, 57, 62 + o, TrunkDark, 4); c.Line(43, 72 + o, 57, 61 + o, Trunk);

        // The house: boards up into the gable, and a roof of shingles running back from it into the leaves.
        Color Boards(int x, int y) => x % 5 == 0 ? WoodDark : x % 5 == 1 ? WoodHi : WoodLight;
        UnderRake(c, 36.5f, 20 + o, 39 + o, 24, 18, 54, 57 + o, Boards);
        Solid(c, 18, 54, 26 + o, 56 + o, 2);
        c.HLine(18, 54, 40 + o, Timber);
        for (int x = 18; x < 55; x++) Shade(c, x, 41 + o, 0.78f);
        foreach (int x in new[] { 18, 53 }) { c.VLine(x, 40 + o, 56 + o, Timber); c.VLine(x + 1, 40 + o, 56 + o, WoodDark); }
        c.Ellipse(36.5f, 33 + o, 4, 4, Timber); c.Ellipse(36.5f, 33 + o, 2.8f, 2.8f, Glass); c.Set(35, 32 + o, GlassHi); c.VLine(36, 30 + o, 35 + o, Timber);
        foreach (int wx in new[] { 24, 43 })
        {
            c.Rect(wx - 1, 43 + o, 8, 8, Timber); c.Rect(wx, 44 + o, 6, 6, Glass); c.Set(wx + 1, 45 + o, GlassHi); c.Set(wx + 2, 45 + o, GlassHi);
            c.VLine(wx + 3, 44 + o, 49 + o, Timber); c.HLine(wx, wx + 5, 47 + o, Timber);
            Inset(c, new Rectangle(wx, 44 + o, 6, 6), 1, 1);
            Ledge(c, wx - 1, wx + 6, 51 + o, snow ? Snow : WoodHi, WoodDark, 1);
        }
        c.Rect(33, 43 + o, 7, 14, Timber); c.Rect(34, 44 + o, 5, 13, Hex(0x4E8A6A)); c.VLine(36, 44 + o, 56 + o, Hex(0x3A6A52)); c.Set(38, 51 + o, GoldM);
        Inset(c, new Rectangle(34, 44 + o, 5, 13), 2, 1);
        var shingles = Shingles(Hex(0x7E382C), Hex(0xB4553F), Hex(0xD2714F), 5125);
        TreeRoof(c, 36.5f, 20 + o, 39 + o, 24, 30, shingles, snow);

        // The deck: planks seen from above, their front edge, and the rail standing on it.
        for (int x = 9; x < 64; x++)
        {
            int inset = Math.Min(Math.Min(x - 9, 63 - x), 3);
            for (int y = 60 - inset - (x is < 18 or > 54 ? 4 : 0); y < 62; y++) c.Set(x, y + o, snow && H(x, y, 5126) < 0.75f ? Snow : x % 4 == 0 ? Wood : y < 58 ? WoodLight : WoodHi);
            c.Set(x, 62 + o, Wood); c.Set(x, 63 + o, WoodDark);
            for (int i = 0; i < 5; i++) Shade(c, x, 64 + i + o, 0.55f + i * 0.09f);
        }
        for (int x = 9; x < 64; x += 6)
        {
            if (x is > 28 and < 42) continue;
            c.VLine(x, 53 + o, 61 + o, WoodHi); c.VLine(x + 1, 54 + o, 61 + o, WoodDark);
        }
        foreach (var (x0, x1) in new[] { (9, 28), (45, 64) }) { c.HLine(x0, x1, 53 + o, snow ? Snow : Lit(WoodHi, 1.1f)); c.HLine(x0, x1, 54 + o, Wood); c.HLine(x0, x1, 58 + o, WoodLight); }

        // A rope ladder down to the grass, and a lantern on a hook.
        c.VLine(54, 62 + o, 101 + o, Hex(0xC9A878)); c.VLine(60, 62 + o, 100 + o, Hex(0xA88858));
        for (int y = 67; y < 101; y += 5) { c.HLine(54, 60, y + o, WoodLight); c.HLine(54, 60, y + 1 + o, WoodDark); }
        c.VLine(20, 64 + o, 68 + o, MetalDark); c.Rect(18, 69 + o, 5, 6, MetalDark); c.Rect(19, 70 + o, 3, 4, Hex(0xFFE7A0));
        // The door in the trunk, arched, with a tiny window, a mat, and mushrooms beside it.
        c.Ellipse(36, 88 + o, 7, 9, Timber); c.Rect(29, 88 + o, 15, 15, Timber);
        c.Ellipse(36, 88 + o, 5.4f, 7.4f, Wood); c.Rect(31, 88 + o, 11, 15, Wood);
        for (int x = 31; x < 42; x += 3) c.VLine(x, 86 + o, 102 + o, WoodLight);
        c.Rect(34, 85 + o, 5, 4, Glass); c.Set(35, 86 + o, GlassHi); c.Set(40, 95 + o, GoldM);
        Inset(c, new Rectangle(31, 88 + o, 11, 15), 1, 1);
        c.HLine(29, 43, 103 + o, StoneLight);
        c.Ball(22, 99 + o, 3, 2.2f, Hex(0xF08A7A), Hex(0xC23E3A), Hex(0x7E2428)); c.Rect(21, 100 + o, 2, 3, Hex(0xF0E4D0)); c.Set(21, 98 + o, Color.White);
        c.Ball(51, 101 + o, 2.2f, 1.6f, Hex(0xF08A7A), Hex(0xC23E3A), Hex(0x7E2428)); c.Rect(50, 102 + o, 2, 2, Hex(0xF0E4D0));

        // Leaves over the back of the roof and in front, at the corners.
        Leaves(36, -10, 15, 8, 8); Leaves(7, 44, 7, 9, 6); Leaves(66, 43, 6, 9, 7);
        if (g >= 1)
        {
            // The second hut, small, up in the crown to the right, and the ladder to it.
            c.VLine(35, 9 + o, 20 + o, WoodHi); c.VLine(39, 9 + o, 20 + o, WoodDark);
            for (int y = 11; y < 20; y += 3) c.HLine(35, 39, y + o, WoodLight);
            UnderRake(c, 50, -13 + o, -1 + o, 13, 40, 59, 9 + o, Boards);
            Solid(c, 40, 59, -8 + o, 8 + o, 1);
            c.Rect(43, 0 + o, 7, 7, Timber); c.Rect(44, 1 + o, 5, 5, Glass); c.Set(45, 2 + o, GlassHi); c.VLine(46, 1 + o, 5 + o, Timber);
            c.Rect(52, 0 + o, 5, 9, Timber); c.Rect(53, 1 + o, 3, 8, Hex(0x3E7A8A)); c.Set(55, 5 + o, GoldM);
            TreeRoof(c, 50, -13 + o, -1 + o, 13, 20, Shingles(Hex(0x2E5A68), Hex(0x4A8494), Hex(0x6CA8B4), 5127), snow);
            HutDeck(33, 62, 9);
            Leaves(65, 5, 6, 7, 16); Leaves(50, -34, 9, 6, 17);
        }
        if (g >= 2)
        {
            // The lookout on the left: a round deck under a striped awning, with a telescope and a flag.
            HutDeck(5, 28, 9);
            c.VLine(7, -10 + o, 8 + o, WoodHi); c.VLine(26, -10 + o, 8 + o, WoodDark);
            for (int y = -19; y < -9; y++)
            {
                float w = 3 + (y + 19) * 1.05f;
                for (int x = (int)(16.5f - w); x < (int)(17.5f + w); x++)
                {
                    float u = (x + 0.5f - 17) / w;
                    var col = (int)MathF.Floor((u + 1) * 3.5f) % 2 == 0 ? Hex(0xF4E8CC) : Hex(0xD8584A);
                    c.Set(x, y + o, Lit(snow && y < -13 ? Snow : col, u < -0.4f ? 1.08f : u < 0.4f ? 1 : 0.78f));
                }
            }
            for (int x = 5; x < 29; x++) if (x % 4 < 3) c.Set(x, -9 + o, x / 4 % 2 == 0 ? Hex(0xF4E8CC) : Hex(0xB8443A));
            for (int x = 8; x < 26; x++) { Shade(c, x, -8 + o, 0.7f); Shade(c, x, -7 + o, 0.85f); }
            c.VLine(17, -26 + o, -20 + o, MetalDark); c.Rect(18, -26 + o, 6, 4, Hex(0xE8B23E)); c.Set(23, -25 + o, m); c.HLine(18, 22, -23 + o, Hex(0xC48A2A));
            // The telescope on its three legs.
            c.Line(17, 3 + o, 14, 8 + o, WoodDark); c.Line(17, 3 + o, 20, 8 + o, WoodDark);
            c.Line(13, 4 + o, 21, -1 + o, GoldM, 2); c.Line(20, -2 + o, 23, -4 + o, GoldL, 2);
            c.Rect(8, 1 + o, 4, 4, MetalDark); c.Rect(9, 2 + o, 2, 2, Hex(0xFFE7A0));
            Leaves(4, 13, 6, 6, 18);
        }
        return c;

        void HutDeck(int x0, int x1, int y)
        {
            y += o;
            for (int x = x0; x <= x1; x++)
            {
                for (int i = 0; i < 3; i++) c.Set(x, y + i, snow && H(x, y + i, 5128) < 0.7f ? Snow : x % 4 == 0 ? Wood : WoodHi);
                c.Set(x, y + 3, Wood); c.Set(x, y + 4, WoodDark);
                for (int i = 0; i < 4; i++) Shade(c, x, y + 5 + i, 0.58f + i * 0.1f);
            }
            for (int x = x0; x <= x1; x += 5) if (x is < 33 or > 40) { c.VLine(x, y - 3, y + 2, WoodHi); Shade(c, x + 1, y + 1, 0.8f); }
            c.HLine(x0 >= 33 ? 41 : x0, x1, y - 4, snow ? Snow : Lit(WoodHi, 1.1f)); c.HLine(x0 >= 33 ? 41 : x0, x1, y - 3, Wood);
        }
    }

    /// <summary>A roof put on where it is, over what's painted already and under what comes after it.</summary>
    static void TreeRoof(Canvas c, float cx, int apex, int eave, float half, int depth, RoofSkin skin, bool snow) =>
        GableRoof(c, cx, apex, eave, half, depth, snow ? Snowed(skin, half) : skin, WoodHi, Timber, 2);

    // ───────────────────────── Windmill ─────────────────────────

    /// <summary>
    /// The mill: a tower with eight sides, the front one towards us and one either side of it turning away, on a stone
    /// foot; a gallery round it seen from above; and a cap with a roof running back, as on the houses.
    /// </summary>
    static Canvas MakeWindmill(int s, bool glowOnly)
    {
        var c = new Canvas(56, 116);
        if (glowOnly)
        {
            c.Rect(25, 52, 6, 6, Warm); c.Rect(25, 52, 3, 3, WarmHi);
            c.Rect(14, 93, 5, 6, Warm); c.Rect(38, 93, 5, 6, Warm);
            return c;
        }
        bool snow = Pal[s].Snow;
        const float cx = 28, face = 0.52f;
        static float Half(float y) => 13 + (y - 40) / 76f * 9.5f;
        // How much higher a level line runs at the sides than in front: the tower is seen a little from above.
        static float Turn(float u) => MathF.Max(0, MathF.Abs(u) - face) * 11;
        void Tower(int y0, int y1)
        {
            for (int y = y0; y < y1; y++)
            {
                float half = Half(y);
                for (int x = (int)(cx - half); x < (int)(cx + half); x++)
                {
                    float u = (x + 0.5f - cx) / half, level = y + Turn(u);
                    if (level >= 116) continue;
                    Color col;
                    if (level >= 101)
                    {
                        int row = (int)(level - 101) / 4;
                        col = (int)(level - 101) % 4 == 3 || (x + row * 3) % 7 == 0 ? StoneDark : H((x + row * 3) / 7, row, 5130) < 0.5f ? Stone : StoneLight;
                    }
                    else col = H(x, y, 5131) < 0.07f ? PlasterShade : H(x / 5, y / 4, 5132) < 0.05f ? Hex(0xC4A890) : Plaster;
                    // Beams at the corners and round each floor.
                    bool corner = MathF.Abs(MathF.Abs(u) - face) * half < 0.95f;
                    if (level < 101 && (corner || MathF.Abs(level - 63) < 1 || MathF.Abs(level - 100) < 1)) col = Timber;
                    c.Set(x, y, Lit(col, u < -face ? 1.1f : u < face ? 1 - (u + face) * 0.05f : 0.7f));
                }
            }
        }
        Tower(38, 116);

        // The gallery: braces, a ring of planks seen from above, and its rail.
        float gw = Half(74) + 5.5f;
        for (int x = (int)(cx - gw); x < (int)(cx + gw); x++)
        {
            float u = (x + 0.5f - cx) / gw;
            int edge = (int)(80 - MathF.Max(0, MathF.Abs(u) - face) * 13);
            for (int y = edge - 5; y <= edge; y++)
                c.Set(x, y, snow && y < edge && H(x, y, 5134) < 0.8f ? (u > face ? SnowShade : Snow) : Lit(x % 4 == 0 ? Wood : WoodHi, u > face ? 0.82f : y < edge - 3 ? 0.86f : 1));
            c.Set(x, edge + 1, Wood); c.Set(x, edge + 2, WoodDark);
            for (int i = 0; i < 6; i++) Shade(c, x, edge + 3 + i, 0.55f + i * 0.075f);
        }
        foreach (int side in new[] { -1, 1 })
        {
            c.Line((int)cx + side * 9, 90, (int)cx + side * 12, 83, Timber, 2);
            c.Line((int)cx + side * 17, 86, (int)cx + side * 21, 79, Timber);
        }
        for (int x = (int)(cx - gw); x < (int)(cx + gw); x++)
        {
            float u = (x + 0.5f - cx) / gw;
            int edge = (int)(80 - MathF.Max(0, MathF.Abs(u) - face) * 13);
            if ((x - 4) % 5 == 0) c.VLine(x, edge - 7, edge, u > face ? Wood : WoodHi);
            c.Set(x, edge - 8, snow ? Snow : Lit(WoodHi, u > face ? 0.9f : 1.12f)); c.Set(x, edge - 7, Wood); c.Set(x, edge - 4, WoodLight);
        }

        // The cap: a boarded gable the sails turn in front of, and its roof running back from it.
        for (int x = 12; x < 45; x++) for (int i = 0; i < 4; i++) Shade(c, x, 45 + i, 0.56f + i * 0.11f);
        UnderRake(c, cx, 20, 40, 17, 14, 41, 45, (x, y) => x % 4 == 0 ? Hex(0x7E3A2E) : x % 4 == 1 ? Hex(0xCB6A4C) : Hex(0xAE5440));
        Solid(c, 14, 41, 24, 44, 1);
        c.Rect(13, 43, 30, 2, Timber); c.HLine(13, 42, 43, WoodHi);
        TreeRoof(c, cx, 20, 40, 18, 22, Shingles(Hex(0x4A3228), Hex(0x6E4C38), Hex(0x8E6A4C), 5133), snow);
        c.VLine(28, 14, 19, WoodDark); c.Ball(28.5f, 13, 2, 2, GoldL, GoldM, GoldD);

        // A window over the gallery with a door on to it, and two small ones below.
        c.Rect(24, 51, 8, 8, Timber); c.Rect(25, 52, 6, 6, Glass); c.Set(26, 53, GlassHi); c.Set(27, 53, GlassHi); c.VLine(28, 52, 57, Timber); c.HLine(25, 30, 55, Timber);
        Inset(c, new Rectangle(25, 52, 6, 6), 1, 1);
        Ledge(c, 23, 32, 59, snow ? Snow : WoodLight, WoodDark, 1);
        foreach (int wx in new[] { 14, 38 })
        {
            c.Rect(wx - 1, 92, 7, 8, Timber); c.Rect(wx, 93, 5, 6, Glass); c.Set(wx + 1, 94, GlassHi); c.VLine(wx + 2, 93, 98, Timber);
            Ledge(c, wx - 1, wx + 5, 100, StoneLight, StoneDark, 1);
        }
        // The door with a stone arch, and two sacks of flour.
        c.Ellipse(28.5f, 94, 7.5f, 5, StoneLight); c.Rect(21, 94, 15, 21, Stone);
        for (int y = 96; y < 115; y += 4) { c.HLine(21, 22, y, StoneDark); c.HLine(34, 35, y + 1, StoneDark); }
        c.Rect(23, 94, 11, 21, Timber); c.Ellipse(28.5f, 94, 5.5f, 3.6f, Timber);
        c.Rect(24, 94, 9, 21, Hex(0x3E7A8A)); c.Ellipse(28.5f, 95, 4.5f, 3, Hex(0x3E7A8A));
        c.VLine(26, 94, 114, Hex(0x5A9AAA)); c.VLine(29, 93, 114, Hex(0x2E5A68)); c.Set(31, 105, GoldM);
        Inset(c, new Rectangle(24, 95, 9, 20), 1, 1);
        c.HLine(21, 35, 115, Lit(StoneLight, 1.15f));
        c.Ball(43, 109, 5, 6, Hex(0xF4E8CC), Hex(0xD8C49A), Hex(0xA68C60)); c.Rect(41, 102, 4, 2, Hex(0xA68C60)); c.HLine(40, 45, 101, Hex(0xF4E8CC));
        c.HLine(41, 45, 109, Hex(0xB59A6C)); c.HLine(41, 44, 111, Hex(0xB59A6C));
        c.Ball(11, 111, 4.4f, 4.6f, Hex(0xF4E8CC), Hex(0xD8C49A), Hex(0xA68C60)); c.Set(11, 106, Hex(0xA68C60));
        // The axle the sails turn on.
        c.Ball(28, 35, 3.2f, 3.2f, WoodHi, Wood, WoodDark);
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
