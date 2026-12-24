using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What a house looks like from outside once rooms have been built on to it. There's no more ground for it to stand
/// on, so it grows upwards, and every room shows: with the first a second storey, with the next a balcony on it (or
/// a hoist, on a workshop), then a roof over the front door with a lantern under it and roses up the corner, and last
/// of all a little tower on the ridge with a weathercock. Coops and barns grow by a loft at a time.
/// </summary>
public static partial class Sprites
{
    /// <summary>The most a building grows: four rooms on a house, two on a treehouse, two lofts on a coop or a barn.</summary>
    public const int MostGrown = 4;

    /// <summary>[kind][how much it has grown][season], and its lit windows [kind][how much it has grown].</summary>
    static readonly Dictionary<BuildingKind, Sprite[][]> Grown = new();
    static readonly Dictionary<BuildingKind, Sprite[]> GrownGlow = new();

    /// <summary>How much a building of the farmer's has grown: the rooms built on to a house, the lofts on a coop or a barn.</summary>
    public static int GrownBy(Building b) => b.HoldsAnimals ? b.Lofts : b.Home?.Extra ?? 0;

    /// <summary>A building's lit windows, or null if it has none.</summary>
    public static Sprite? GlowOf(Building b) =>
        GrownGlow.TryGetValue(b.Kind, out var g) ? g[Math.Clamp(GrownBy(b), 0, g.Length - 1)] : null;

    /// <summary>How one kind of house grows: where it's cut to put a storey in, and what that storey is made of.</summary>
    sealed record Storey(int Cut, int Add, int X0, int X1, Func<int, int, Color> Wall, Rectangle[] Windows, Color Frame, Color Shutter)
    {
        /// <summary>Beams, posts and log ends, over the wall and under the windows.</summary>
        public Action<Canvas>? Trim;
        /// <summary>The balcony: its middle, and the row of its floor. A workshop has a hoist there instead.</summary>
        public int BalconyX = 32, BalconyY;
        public bool Hoist;
        /// <summary>The front door, on the picture as it was: its middle and the row over its frame.</summary>
        public int DoorX = 40, DoorTop;
        public RoofSkin Roof = null!;
        public float RidgeX = 32;
        public int Apex = 12;
        public Color Fascia = Timber;
    }

    static List<Action<Canvas, int>>? _tops;

    static void BuildGrown()
    {
        void Kind(BuildingKind kind, int most, Func<int, bool, int, Canvas> paint, int rise = RoofRise, bool glows = true)
        {
            var all = Grown[kind] = new Sprite[most + 1][];
            for (int g = 0; g <= most; g++)
            {
                int n = g;
                all[g] = g == 0
                    ? Enumerable.Range(0, 4).Select(s => BuildingSprite(kind, s).Tex).ToArray()
                    : Enumerable.Range(0, 4).Select(s => Bake(Raised(() => paint(s, false, n), rise: rise), $"{kind}{n}_{s}")).ToArray();
            }
            if (glows) GrownGlow[kind] = Enumerable.Range(0, most + 1).Select(g => Bake(Raised(() => paint(0, true, g), glow: true, rise: rise), $"{kind}{g}glow")).ToArray();
        }
        Kind(BuildingKind.Cabin, MostGrown, (s, glow, g) => Grow(MakeCabin(s, glow), CabinStorey, g, s, glow));
        Kind(BuildingKind.House, MostGrown, (s, glow, g) => Grow(MakeHouse(s, glow), HouseStorey, g, s, glow));
        Kind(BuildingKind.Workshop, MostGrown, (s, glow, g) => Grow(MakeWorkshop(s, glow), WorkshopStorey, g, s, glow));
        Kind(BuildingKind.Coop, 2, (s, _, g) => MakeLofts(MakeCoop(s), g, 22, 16, 3, 44, 24, 0), rise: 16, glows: false);
        Kind(BuildingKind.Barn, 2, (s, _, g) => MakeLofts(MakeBarn(s), g, 39, 20, 3, 60, 32, 1), glows: false);
        // The treehouse is a picture of its own at each size: huts in the crown, not storeys.
        Grown[BuildingKind.Treehouse] = Enumerable.Range(0, 3).Select(g =>
            g == 0 ? Treehouse : Enumerable.Range(0, 4).Select(s => Bake(Lined(MakeTreehouse(s, false, g)), $"treehouse{g}_{s}")).ToArray()).ToArray();
        GrownGlow[BuildingKind.Treehouse] = Enumerable.Range(0, 3).Select(g => Bake(MakeTreehouse(0, true, g), $"treehouse{g}glow")).ToArray();
        GrownGlow[BuildingKind.Greenhouse] = new[] { GreenhouseGlow };
        GrownGlow[BuildingKind.Windmill] = new[] { WindmillGlow };
        GrownGlow[BuildingKind.Watchtower] = new[] { WatchtowerGlow };
    }

    static Storey CabinStorey => new(34, 28, 6, 57, (x, y) =>
        {
            int r = (y - 34) % 4;
            var col = r == 0 ? WoodHi : r == 3 ? WoodDark : r == 1 ? WoodLight : Wood;
            return r is 1 or 2 && H(x / 4, (y - 34) / 4, 2032) < 0.18f ? Color.Lerp(col, WoodDark, 0.25f) : col;
        }, new[] { new Rectangle(11, 41, 8, 8), new Rectangle(45, 41, 8, 8) }, WoodHi, Hex(0x3F6B45))
    {
        BalconyX = 32, BalconyY = 53, DoorX = 39, DoorTop = 39, Apex = 12, Fascia = Hex(0x1E3E20),
        Roof = Seams(Hex(0x24502A), Hex(0x3C7A36), Hex(0x5E9E48)),
        Trim = c =>
        {
            for (int y = 34; y < 62; y += 4)
                foreach (int x in new[] { 3, 57 })
                {
                    c.Rect(x, y, 4, 4, WoodLight);
                    c.Rect(x + 1, y + 1, 2, 2, Hex(0xD9AE78));
                    c.Set(x + 1, y + 1, Hex(0xE8C89A));
                    c.Set(x, y, Color.Transparent);
                    c.Set(x + 3, y, WoodDark);
                    c.HLine(x, x + 3, y + 3, WoodDark);
                }
        },
    };

    static Storey HouseStorey => new(38, 24, 3, 60, (x, y) => Noise.Hash(x, y, 902) < 0.08f ? PlasterShade : Plaster,
        new[] { new Rectangle(9, 44, 9, 9), new Rectangle(46, 44, 9, 9) }, Timber, Hex(0x3E6A55))
    {
        BalconyX = 32, BalconyY = 55, DoorX = 40, DoorTop = 46, Apex = 12,
        Roof = Tiles(SlateDark, Slate, SlateLight, 3, 5, 906),
        Trim = c =>
        {
            c.Rect(3, 38, 58, 2, Timber);
            foreach (int x in new[] { 3, 21, 42, 59 }) c.Rect(x, 38, 2, 24, Timber);
        },
    };

    static Storey WorkshopStorey => new(43, 24, 2, 77, (x, y) =>
        {
            int row = y / 3, k = y % 3;
            bool joint = k == 2 || (x + row % 2 * 3) % 7 == 0;
            float n = H((x + row % 2 * 3) / 7, row, 5110);
            return joint ? Hex(0x7E5A4A) : n < 0.25f ? Hex(0x9A5844) : n > 0.8f ? Hex(0xC07C5C) : Hex(0xAE6A50);
        }, new[] { new Rectangle(8, 48, 13, 9), new Rectangle(59, 48, 13, 9) }, Timber, Color.Transparent)
    {
        BalconyX = 40, BalconyY = 62, Hoist = true, DoorX = 40, DoorTop = 44, RidgeX = 40, Apex = 10,
        Roof = Tiles(Hex(0x2F4A48), Hex(0x477068), Hex(0x64928A), 3, 5, 5111),
        Trim = c =>
        {
            foreach (int x in new[] { 2, 24, 54, 76 }) c.Rect(x, 43, 2, 24, Timber);
            c.Rect(2, 64, 76, 2, Timber);
            for (int x = 4; x < 76; x++) Shade(c, x, 66, 0.72f);
        },
    };

    /// <summary>A house with so many rooms built on (see above), painted from the picture of it as it was.</summary>
    static Canvas Grow(Canvas body, Storey k, int g, int s, bool glowOnly)
    {
        if (g <= 0) return body;
        bool snow = Pal[s].Snow;
        var c = Cut(body, k.Cut, k.Add);
        int foot = k.Cut + k.Add;
        var french = k.Hoist ? new Rectangle(k.BalconyX - 6, k.BalconyY - 15, 12, 15) : new Rectangle(k.BalconyX - 5, k.BalconyY - 13, 10, 13);
        int doorTop = k.DoorTop + k.Add, half = k.Hoist ? 15 : 11;
        // The little tower stands a third of the way back along the ridge; the picture is moved down under it later.
        int towerFoot = k.Apex - 6, towerX = (int)k.RidgeX;
        if (glowOnly)
        {
            foreach (var r in k.Windows) { c.Rect(r.X, r.Y, r.Width, r.Height, Warm); c.Rect(r.X + 1, r.Y + 1, 3, 3, WarmHi); }
            if (g >= 2 && !k.Hoist) { c.Rect(french.X + 1, french.Y + 1, french.Width - 2, 6, Warm); c.Rect(french.X + 1, french.Y + 1, 2, 3, WarmHi); }
            if (g >= 3) c.Rect(k.DoorX + half - 3, doorTop, 3, 4, WarmHi);
            if (g >= 4) c.Rect(towerX - 2, towerFoot - 7, 4, 4, Warm);
            return c;
        }

        // The wall, with the shadow of the eaves on it.
        for (int y = k.Cut; y < foot; y++)
            for (int x = k.X0; x <= k.X1; x++) c.Set(x, y, k.Wall(x, y));
        k.Trim?.Invoke(c);
        Solid(c, k.X0, k.X1, k.Cut, foot - 1, 0);
        if (!k.Hoist) Overhang(c, k.X0, k.X1, k.Cut, 3, 0.66f);

        foreach (var r in k.Windows) UpperWindow(c, r, k.Frame, k.Shutter, s);
        if (g >= 2)
        {
            if (k.Hoist) HoistDoor(c, french, snow);
            else Balcony(c, french, k.BalconyX, k.BalconyY, s);
        }
        if (g >= 3)
        {
            DoorRoof(c, k.DoorX, doorTop, half, snow ? Snowed(k.Roof, 30) : k.Roof, k.Fascia);
            Climber(c, k.X0, k.Hoist ? k.X0 + 4 : k.X0 + 5, k.Cut + 4, c.H - 3, s);
        }
        if (g >= 4) _tops?.Add((t, rise) => Tower(t, towerX, towerFoot + rise, k, s, snow));
        return c;
    }

    /// <summary>A picture cut across at a row, with the lower part moved down.</summary>
    static Canvas Cut(Canvas body, int cut, int add)
    {
        var c = new Canvas(body.W, body.H + add);
        for (int y = body.Y0; y < body.Y1; y++)
            for (int x = body.X0; x < body.X1; x++)
                if (body.Has(x, y)) c.Set(x, y < cut ? y : y + add, body.Get(x, y));
        return c;
    }

    static void UpperWindow(Canvas c, Rectangle r, Color frame, Color shutter, int s)
    {
        bool snow = Pal[s].Snow;
        c.Rect(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2, frame);
        c.Rect(r.X, r.Y, r.Width, r.Height, Glass);
        for (int i = 0; i < 4; i++) c.Set(r.X + 1 + i, r.Y + 4 - i, GlassHi);
        c.VLine(r.X + r.Width / 2, r.Y, r.Bottom - 1, frame);
        c.HLine(r.X, r.Right - 1, r.Y + r.Height / 2, frame);
        Inset(c, r, 2, 1);
        if (shutter.A > 0)
            foreach (int sx in new[] { r.X - 4, r.Right + 1 })
            {
                c.Rect(sx, r.Y - 1, 3, r.Height + 2, shutter);
                for (int y = r.Y; y < r.Bottom; y += 2) c.HLine(sx, sx + 2, y, Lit(shutter, 0.7f));
                c.VLine(sx, r.Y - 1, r.Bottom, Lit(shutter, 1.15f));
                for (int y = r.Y - 1; y <= r.Bottom; y++) Shade(c, sx + 3, y, 0.72f);
            }
        Ledge(c, r.X - 1, r.Right, r.Bottom + 1, snow ? Snow : Wood, WoodDark, 1);
        if (!snow) Blooms(c, r.X - 1, r.Right, r.Bottom, s);
    }

    /// <summary>A row of flowers along a box: red and pink, gold and russet in the autumn.</summary>
    static void Blooms(Canvas c, int x0, int x1, int y, int s)
    {
        var blooms = s == 2 ? new[] { Hex(0xE08A3A), Hex(0xC9453A) } : new[] { Hex(0xE34B5F), Hex(0xF2A0C0) };
        for (int x = x0; x <= x1; x++)
        {
            c.Set(x, y, x % 2 == 0 ? Hex(0x3F7A33) : Hex(0x5E9E48));
            if (x % 2 == 0) c.Set(x, y - 1 + (x % 3 == 0 ? 0 : 1), blooms[(x / 2) % 2]);
        }
    }

    /// <summary>Glass doors on to a balcony: a floor of planks seen from above, its rail in front with flowers on it, and two braces under it.</summary>
    static void Balcony(Canvas c, Rectangle door, int cx, int floor, int s)
    {
        bool snow = Pal[s].Snow;
        c.Rect(door.X - 1, door.Y - 1, door.Width + 2, door.Height + 1, Timber);
        c.Rect(door.X, door.Y, door.Width, door.Height, WoodLight);
        c.Rect(door.X + 1, door.Y + 1, 3, 7, Glass); c.Rect(door.Right - 4, door.Y + 1, 3, 7, Glass);
        c.Line(door.X + 1, door.Y + 4, door.X + 3, door.Y + 2, GlassHi); c.Line(door.Right - 4, door.Y + 4, door.Right - 2, door.Y + 2, GlassHi);
        c.VLine(cx, door.Y, door.Bottom - 1, Timber);
        Inset(c, door, 2, 1);
        int l = cx - 14, r = cx + 13;
        for (int x = l; x <= r; x++)
        {
            for (int y = floor - 2; y < floor + 1; y++) c.Set(x, y, snow && y < floor ? Snow : x % 4 == 0 ? Wood : WoodHi);
            c.Set(x, floor + 1, WoodDark); c.Set(x, floor + 2, Timber);
            for (int i = 0; i < 4; i++) Shade(c, x, floor + 3 + i, 0.58f + i * 0.1f);
        }
        c.Line(l + 1, floor + 6, l + 4, floor + 3, Timber); c.Line(r - 1, floor + 6, r - 4, floor + 3, Timber);
        // The rail stands on the front edge.
        for (int x = l; x <= r; x += 3) { c.VLine(x, floor - 6, floor, WoodHi); Shade(c, x + 1, floor - 1, 0.8f); }
        c.VLine(r, floor - 6, floor, Wood);
        c.HLine(l, r, floor - 7, snow ? Snow : Lit(WoodHi, 1.12f)); c.HLine(l, r, floor - 6, Wood);
        if (snow) return;
        foreach (int x in new[] { l + 1, r - 8 }) { c.HLine(x, x + 7, floor - 4, Wood); c.HLine(x, x + 7, floor - 3, WoodDark); Blooms(c, x, x + 7, floor - 5, s); }
    }

    /// <summary>A loading door up in the wall, with a beam over it, a pulley, and a crate on its way up.</summary>
    static void HoistDoor(Canvas c, Rectangle door, bool snow)
    {
        c.Rect(door.X - 1, door.Y - 1, door.Width + 2, door.Height + 1, Timber);
        for (int y = door.Y; y < door.Bottom; y++)
            for (int x = door.X; x < door.Right; x++) c.Set(x, y, x % 3 == 0 ? WoodDark : WoodLight);
        c.Line(door.X, door.Y, door.X + 5, door.Bottom - 1, Wood); c.Line(door.Right - 1, door.Y, door.X + 6, door.Bottom - 1, Wood);
        c.VLine(door.X + 6, door.Y, door.Bottom - 1, Timber);
        Inset(c, door, 2, 1);
        int bx = door.Right + 5, by = door.Y - 1;
        c.Rect(door.X + 3, by - 2, bx - door.X, 3, Wood); c.HLine(door.X + 3, bx + 2, by - 2, snow ? Snow : WoodHi); c.HLine(door.X + 3, bx + 2, by, WoodDark);
        for (int x = door.X + 3; x < bx + 3; x++) Shade(c, x, by + 1, 0.7f);
        c.Rect(bx, by + 1, 3, 3, MetalDark); c.Set(bx + 1, by + 2, MetalLight);
        c.VLine(bx + 1, by + 4, door.Bottom - 6, Hex(0xE0C48C));
        c.Rect(bx - 2, door.Bottom - 6, 7, 6, WoodHi); c.Rect(bx - 1, door.Bottom - 5, 5, 4, Wood); c.Line(bx - 1, door.Bottom - 5, bx + 3, door.Bottom - 2, WoodHi);
        c.VLine(bx + 4, door.Bottom - 6, door.Bottom - 1, WoodDark); c.HLine(bx - 2, bx + 4, door.Bottom - 1, WoodDark);
    }

    /// <summary>A little lean-to roof over the front door on two braces, with a lantern hanging from it.</summary>
    static void DoorRoof(Canvas c, int cx, int top, int half, RoofSkin skin, Color fascia)
    {
        const int deep = 7;
        for (int y = 0; y < deep; y++)
        {
            int w = half - (deep - 1 - y) / 2;
            for (int x = cx - w; x < cx + w; x++)
            {
                var col = skin(MathF.Abs(x + 0.5f - cx), y, x < cx ? -1 : 1, x, y + top - deep);
                c.Set(x, top - deep + y, Lit(col, y == 0 ? 1.2f : x == cx - w ? 1.15f : x == cx + w - 1 ? 0.72f : 1.02f - y * 0.02f));
            }
        }
        c.HLine(cx - half, cx + half - 1, top, fascia);
        for (int i = 0; i < 4; i++)
            for (int x = cx - half + 1; x < cx + half + 1; x++) Shade(c, x, top + 1 + i, 0.56f + i * 0.11f);
        c.Line(cx - half + 1, top + 1, cx - half + 1, top + 6, Timber); c.Set(cx - half + 2, top + 1, WoodLight);
        c.Line(cx + half - 5, top + 1, cx + half - 5, top + 3, MetalDark);
        c.Rect(cx + half - 4, top - 1, 5, 6, MetalDark); c.Rect(cx + half - 3, top, 3, 4, Hex(0xFFE7A0)); c.HLine(cx + half - 4, cx + half, top - 2, Metal);
    }

    /// <summary>Roses climbing the corner of the house: in flower, in autumn colours, or bare with snow on them.</summary>
    static void Climber(Canvas c, int x0, int x1, int y0, int y1, int s)
    {
        for (int y = y1; y >= y0; y--)
        {
            float t = (y1 - y) / (float)(y1 - y0);
            int x = (int)(x0 + (x1 - x0) * (0.5f + 0.5f * MathF.Sin(y * 0.23f)));
            c.Set(x, y, Hex(0x5A4028));
            if (s == 3) { if (H(x, y, 2040) < 0.3f) { c.Set(x + 1, y, Snow); c.Set(x + 1, y + 1, Hex(0x5A4028)); } continue; }
            int wide = (int)(3.4f - t * 1.6f);
            for (int dx = -wide; dx <= wide; dx++)
            {
                float n = H(x + dx, y, 2041);
                if (n < 0.34f || x + dx < x0 - 1) continue;
                var leaf = s == 2 ? (n < 0.6f ? Hex(0xB8482E) : n < 0.85f ? Hex(0xD9772F) : Hex(0xEFA94A)) : (n < 0.6f ? Hex(0x2F6A34) : n < 0.85f ? Hex(0x478C40) : Hex(0x74B653));
                c.Set(x + dx, y, leaf);
                if (s < 2 && H(x + dx, y, 2042) < 0.1f) c.Set(x + dx, y, s == 0 ? Hex(0xFFD0DE) : Hex(0xF06A86));
            }
        }
    }

    /// <summary>A little square tower standing on the ridge, with a window, a steep roof and a weathercock.</summary>
    static void Tower(Canvas c, int cx, int foot, Storey k, int s, bool snow)
    {
        // The walls: one in the light, a narrow one turning away.
        for (int y = foot - 10; y <= foot + 3; y++)
            for (int x = cx - 5; x < cx + 5; x++)
            {
                // Its foot follows the two slopes.
                if (y > foot + MathF.Abs(x + 0.5f - cx) * 0.7f - 1) continue;
                var col = k.Hoist ? (x % 3 == 0 ? WoodDark : WoodLight) : k.Wall(x, 34 + (y - foot + 40) % 4);
                c.Set(x, y, Lit(col, x == cx - 5 ? 1.12f : x == cx + 4 ? 0.72f : x == cx + 3 ? 0.86f : 1));
            }
        c.Rect(cx - 3, foot - 8, 6, 6, Timber); c.Rect(cx - 2, foot - 7, 4, 4, Glass); c.Set(cx - 2, foot - 6, GlassHi); c.Set(cx - 1, foot - 7, GlassHi);
        // The roof: a steep pyramid, one side of it in the sun.
        var skin = snow ? Snowed(k.Roof, 12) : k.Roof;
        for (int y = 0; y < 11; y++)
        {
            float w = 0.8f + y * 0.68f;
            for (int x = (int)MathF.Floor(cx - w); x < MathF.Ceiling(cx + w); x++)
            {
                float u = (x + 0.5f - cx) / (w + 0.5f);
                c.Set(x, foot - 20 + y, Lit(skin(MathF.Abs(x + 0.5f - cx), y, u < 0 ? -1 : 1, x, foot - 20 + y), u < -0.3f ? 1.16f : u < 0.35f ? 1 : 0.74f));
            }
        }
        c.HLine(cx - 8, cx + 7, foot - 9, k.Fascia);
        for (int x = cx - 5; x < cx + 5; x++) { Shade(c, x, foot - 8, 0.62f); Shade(c, x, foot - 7, 0.8f); }
        // The weathercock.
        c.VLine(cx, foot - 25, foot - 20, MetalDark);
        c.HLine(cx - 2, cx + 2, foot - 23, MetalDark);
        c.Rect(cx - 2, foot - 28, 4, 3, GoldM); c.Set(cx + 2, foot - 29, GoldL); c.Set(cx + 2, foot - 28, GoldL); c.Set(cx + 3, foot - 28, Hex(0xD8483A)); c.Set(cx - 3, foot - 29, GoldM); c.Set(cx - 3, foot - 28, GoldD);
    }

    /// <summary>A coop or barn with one or two lofts more under its roof: red boards, a row of windows, and a hatch for the hay.</summary>
    static Canvas MakeLofts(Canvas body, int lofts, int cut, int add, int x0, int x1, int cx, int kind)
    {
        for (int i = 0; i < lofts; i++)
        {
            var c = Cut(body, cut, add);
            for (int y = cut; y < cut + add; y++)
                for (int x = x0; x <= x1; x++) c.Set(x, y, x % 4 == 3 ? BarnRedDark : x % 4 == 0 ? BarnRedLight : BarnRed);
            Solid(c, x0, x1, cut, cut + add - 1, 0);
            var beam = kind == 0 ? WoodLight : Snow;
            Ledge(c, x0, x1, cut + add - 3, beam, Lit(beam, 0.8f), 1);
            if (kind == 0)
                foreach (int wx in i == 0 ? new[] { 12, 36 } : new[] { 24 })
                {
                    c.Ellipse(wx, cut + 6, 4, 4, Timber); c.Ellipse(wx, cut + 6, 3, 3, Glass); c.Set(wx - 1, cut + 5, GlassHi);
                    Inset(c, new Rectangle(wx - 3, cut + 3, 7, 7), 1, 1);
                }
            else
                foreach (int wx in i == 0 ? new[] { 9, 27, 45 } : new[] { 9, 45 })
                {
                    c.Rect(wx, cut + 4, 10, 9, Snow); c.Rect(wx + 1, cut + 5, 8, 7, Glass); c.Line(wx + 2, cut + 9, wx + 5, cut + 6, GlassHi);
                    c.VLine(wx + 5, cut + 5, cut + 11, Snow); c.HLine(wx + 1, wx + 8, cut + 8, Snow);
                    Inset(c, new Rectangle(wx + 1, cut + 5, 8, 7), 1, 1);
                }
            if (kind == 1 && i == 1)
            {
                // The hay comes in up here.
                c.Rect(cx - 6, cut + 2, 13, 14, Snow); c.Rect(cx - 5, cut + 3, 11, 13, Hex(0x3A2418));
                for (int x = cx - 5; x < cx + 6; x++)
                    for (int y = cut + 9 + (int)(H(x, 3, 2050) * 3); y < cut + 16; y++) c.Set(x, y, H(x, y, 2051) < 0.3f ? Hex(0xB88A34) : H(x, y, 2052) < 0.4f ? Hex(0xF2D478) : Hex(0xDDB452));
                Inset(c, new Rectangle(cx - 5, cut + 3, 11, 13), 2, 1);
            }
            body = c;
        }
        return body;
    }
}
