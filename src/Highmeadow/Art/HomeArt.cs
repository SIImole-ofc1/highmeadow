using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The furniture in the homes of the four who can be courted (see <see cref="HomeRooms"/>). The bed, the kitchen, the
/// bookshelf, the table, the bedside lamp and the armchair come in four looks, one for each of them, in the order of
/// <see cref="HomeRooms.Keys"/>; the rest only one of them has.
/// </summary>
public static partial class Sprites
{
    /// <summary>The pictures the bag of mice has: nobody looking out, one, and three of them.</summary>
    public const int MiceFrames = 3;

    static void BuildHomeFittings(Action<string, Canvas[]> add)
    {
        static Canvas[] Each(Func<int, Canvas> make) => Enumerable.Range(0, HomeRooms.Keys.Length).Select(make).ToArray();
        add("home_bed", Each(Shop.HomeBed));
        add("home_night", Each(Shop.HomeNight));
        add("home_kitchen", Each(Shop.HomeKitchen));
        add("home_shelf", Each(Shop.HomeShelf));
        add("home_table", Each(Shop.HomeTable));
        add("home_chair", Each(Shop.HomeChair));
        add("home_packets", new[] { Shop.HomePackets() });
        add("home_bean", new[] { Shop.HomeBean() });
        add("home_plates", new[] { Shop.HomePlates() });
        add("home_bertha", new[] { Shop.HomeBertha(0), Shop.HomeBertha(1) });
        add("home_lens", new[] { Shop.HomeLens() });
        add("home_telescope", new[] { Shop.HomeTelescope() });
        add("home_band", new[] { Shop.HomeBand() });
        add("home_fiddle", new[] { Shop.HomeFiddle() });
        add("home_mice", Enumerable.Range(0, MiceFrames).Select(Shop.HomeMice).ToArray());
        add("home_trunk", new[] { Shop.HomeTrunk() });
    }

    static partial class Shop
    {
        // 0 Marigold, 1 Hanne, 2 Ilse, 3 Vesna.
        static Color HomeWood(int who) => who switch { 0 => Hex(0xC2935A), 1 => Hex(0x9C6A3E), 2 => Hex(0x5E6478), _ => Hex(0x8A4632) };

        // ───────────────────────── What all of them have ─────────────────────────

        /// <summary>A bed for one and a bit, its head against the wall: the headboard, a pillow or two, and a quilt.</summary>
        internal static Canvas HomeBed(int who)
        {
            var c = new Canvas(32, 45);
            var wood = HomeWood(who);
            // The headboard.
            for (int x = 1; x < 31; x++)
            {
                float t = (x - 15.5f) / 15f; int top = who switch { 0 => 3 + (int)(4 * t * t), 1 => 4, 2 => 2 + (int)(5 * Math.Abs(t)), _ => 3 + (int)(3 * MathF.Abs(MathF.Sin(t * 4.7f))) };
                for (int y = top; y < 18; y++) c.Set(x, y, y == top ? Lit(wood, 1.34f) : y == top + 1 ? Lit(wood, 1.14f) : wood);
            }
            Planks(c, 3, 7, 26, 10, 5, 0.8f);
            foreach (int x in new[] { 0, 29 }) { c.Rect(x, 3, 3, 20, wood); c.VLine(x, 3, 22, Lit(wood, 1.28f)); c.VLine(x + 2, 3, 22, Lit(wood, 0.7f)); c.HLine(x, x + 2, 2, Lit(wood, 1.4f)); c.Rect(x, 42, 3, 3, Lit(wood, 0.7f)); c.VLine(x, 42, 44, wood); }
            switch (who)
            {
                case 0: Bloom(c, 15, 8, Hex(0xF6D64A)); Leaves(c, 11, 9, 2.4f, 1.6f, 801); Leaves(c, 20, 9, 2.4f, 1.6f, 802); break;
                case 1: c.Set(14, 8, Hex(0x6A3A22)); c.Set(16, 8, Hex(0x6A3A22)); c.HLine(13, 17, 9, Hex(0x6A3A22)); c.HLine(14, 16, 10, Hex(0x6A3A22)); c.Set(15, 11, Hex(0x6A3A22)); break;
                case 2: c.Set(15, 6, BrassHi); c.HLine(14, 16, 7, BrassHi); c.Set(15, 8, BrassHi); foreach (var (x, y) in new[] { (8, 10), (22, 9), (12, 12), (19, 12) }) c.Set(x, y, Brass); break;
                default: foreach (int x in new[] { 8, 15, 22 }) { Bloom(c, x, 9, Hex(0xF2C84E)); c.Set(x - 2, 11, GreenL); c.Set(x + 2, 11, GreenL); } break;
            }
            // The sheet and the pillows.
            c.Rect(3, 13, 26, 12, Hex(0xF4F0E6));
            c.HLine(3, 28, 13, Hex(0xC8C0B0));
            var slip = who switch { 0 => Hex(0xFBF4DC), 1 => White, 2 => Hex(0xDCE4F2), _ => Hex(0xF6E2CC) };
            void Pillow(float cx, float rx)
            {
                c.Ellipse(cx, 18.6f, rx, 3.9f, Lit(slip, 0.74f)); c.Ellipse(cx, 17.8f, rx, 3.7f, slip); c.Ellipse(cx - 1, 16.8f, rx - 2, 2.1f, Lit(slip, 1.08f));
                c.Set((int)cx - 1, 18, Lit(slip, 0.84f)); c.HLine((int)cx - 3, (int)cx + 1, 19, Lit(slip, 0.88f));
            }
            Pillow(9.8f, 6.2f); Pillow(22.2f, 6.2f);
            // The quilt: over the bed, and hanging down at its foot.
            for (int y = 22; y < 43; y++)
                for (int x = 0; x < 32; x++)
                {
                    if (y == 42 && x is 0 or 31) continue;
                    bool hem = y >= 36;
                    var col = Quilt(who, x - 2, y - 22);
                    float edge = x < 2 ? 1.12f : x > 29 ? 0.72f : x > 27 ? 0.88f : 1;
                    c.Set(x, y, Lit(col, edge * (hem ? 0.8f - (y - 36) * 0.02f : 1.02f - 0.1f * MathF.Pow((x - 15.5f) / 14f, 2))));
                }
            c.HLine(1, 30, 22, Hex(0xFBF8EE)); c.HLine(0, 31, 23, Hex(0xE6DECE)); c.HLine(0, 31, 24, Hex(0xC2B8A6));
            for (int x = 0; x < 32; x++) { Shade(c, x, 25, 0.84f); Shade(c, x, 36, 1.2f); if (x % 7 == 3) for (int y = 37; y < 43; y++) Shade(c, x, y, 0.8f); }
            return c;
        }

        static Color Quilt(int who, int x, int y)
        {
            switch (who)
            {
                case 0:
                {
                    // Patches, each with a flower on it.
                    int px = x / 7, py = y / 7, ix = x % 7, iy = y % 7;
                    var cloth = ((px + py * 2) % 4) switch { 0 => Hex(0x9CC47E), 1 => Hex(0xF6E2A0), 2 => Hex(0xF0B8C4), _ => Hex(0xFBF4E0) };
                    if (ix == 0 || iy == 0) return Lit(cloth, 0.84f);
                    int d = Math.Abs(ix - 3) + Math.Abs(iy - 3);
                    return d == 0 ? Hex(0xE8A030) : d == 1 ? ((px + py) % 2 == 0 ? Hex(0xE86A5A) : Hex(0xF2B83A)) : cloth;
                }
                case 1:
                {
                    // Blue and white squares.
                    bool a = x / 4 % 2 == 0, b = y / 4 % 2 == 0;
                    return a && b ? Hex(0x3E6EA0) : a || b ? Hex(0x8AB0D0) : Hex(0xF4F2EA);
                }
                case 2:
                {
                    // The night sky, with the stars where they belong and thread between them.
                    var night = y > 13 ? Hex(0x26305C) : Hex(0x2E3A6E);
                    foreach (var (sx, sy) in new[] { (4, 4), (8, 6), (12, 5), (16, 7), (17, 11), (22, 11), (22, 6), (6, 12), (11, 16), (25, 3), (2, 17), (19, 16) }) if (x == sx && y == sy) return Hex(0xFBEFB8);
                    foreach (var (sx, sy) in new[] { (6, 5), (10, 5), (14, 6), (17, 9), (19, 11), (22, 9), (19, 7) }) if (x == sx && y == sy) return Hex(0x7E8CC4);
                    return (x + y) % 9 == 0 ? Lit(night, 1.12f) : night;
                }
                default:
                {
                    // A patch from every village she has played in, and no two of them alike.
                    int row = y / 5, off = row * 3, px = (x + off) / 6, ix = (x + off) % 6, iy = y % 5;
                    var all = new[] { Hex(0xC8463C), Hex(0x3E6E8E), Hex(0xE8B04A), Hex(0x6E8E4E), Hex(0x8A4A7A), Hex(0xE8DCC0), Hex(0xD87A3E), Hex(0x4A8A86) };
                    var cloth = all[(px * 3 + row * 5) % 8];
                    if (ix == 0 || iy == 0) return Lit(cloth, 0.76f);
                    return ((px + row) % 3) switch { 0 => (ix + iy) % 3 == 0 ? Lit(cloth, 1.26f) : cloth, 1 => iy == 2 ? Lit(cloth, 1.3f) : cloth, _ => ix == 3 && iy == 2 ? Cream : cloth };
                }
            }
        }

        /// <summary>A small cabinet by the bed with a lamp on it, lit.</summary>
        internal static Canvas HomeNight(int who)
        {
            var c = new Canvas(16, 33);
            var wood = HomeWood(who);
            Block(c, 1, 17, 14, 5, 10, wood, Lit(wood, 0.92f));
            Panel(c, 3, 24, 10, 6); c.Set(8, 27, BrassHi); c.Rect(2, 31, 2, 2, Lit(wood, 0.5f)); c.Rect(12, 31, 2, 2, Lit(wood, 0.5f));
            if (who == 3)
            {
                // A candle in a bottle, wax down its sides, and a comb.
                c.Rect(6, 12, 5, 8, Hex(0x3E6A4A)); c.VLine(6, 12, 19, Hex(0x6E9A74)); c.VLine(10, 12, 19, Hex(0x28482F)); c.Rect(7, 9, 3, 3, Hex(0x3E6A4A));
                c.Rect(7, 5, 3, 5, Cream); c.VLine(9, 5, 9, Lit(Cream, 0.82f)); c.VLine(6, 9, 11, Cream); c.VLine(10, 9, 13, Cream);
                c.Set(8, 4, Hex(0x3A2A20)); c.Set(8, 3, FlameM); c.Set(8, 2, FlameL); c.Set(8, 1, FlameL); c.Set(7, 3, FlameM);
                c.HLine(2, 5, 20, Hex(0xE8C88A)); c.Set(2, 21, Hex(0xE8C88A)); c.Set(4, 21, Hex(0xE8C88A));
                return c;
            }
            // The foot and the shade.
            c.Ellipse(8, 19.4f, 3, 1.3f, who == 2 ? Brass : Terra); c.VLine(7, 12, 18, who == 2 ? BrassHi : TerraL); c.VLine(8, 12, 18, who == 2 ? BrassLo : TerraD);
            var shade = who switch { 0 => Hex(0xFBE08A), 1 => Hex(0xF8E4C0), _ => Hex(0xF4DCA0) };
            for (int y = 3; y < 13; y++)
            {
                int half = 3 + (y - 3) * 3 / 9;
                for (int x = 8 - half; x < 8 + half; x++)
                {
                    var col = Lit(shade, 1.1f - MathF.Abs(x + 0.5f - 7.5f) / 18f);
                    if (who == 0 && (x * 3 + y * 5) % 11 == 0) col = Hex(0xE8923A);
                    if (who == 1 && (x / 2 + y / 2) % 2 == 0) col = Hex(0xE88A78);
                    if (who == 2 && H(x, y, 807) < 0.09f) col = Hex(0x5A6AA8);
                    c.Set(x, y, y == 12 ? Lit(col, 0.8f) : col);
                }
            }
            c.HLine(6, 9, 2, Lit(shade, 0.8f));
            if (who == 0) { c.Rect(2, 16, 3, 4, Hex(0x5E8A6A)); c.HLine(2, 4, 16, Hex(0x8ABA90)); c.Set(5, 17, Hex(0x5E8A6A)); }     // (a can of oil)
            if (who == 1) { c.Ellipse(12.5f, 18, 2.4f, 2.4f, Hex(0xC8483A)); c.Ellipse(12.5f, 18, 1.5f, 1.5f, White); c.Set(11, 15, BrassHi); c.Set(14, 15, BrassHi); c.Set(12, 18, IronLo); c.Set(12, 17, IronLo); } // (the alarm clock)
            if (who == 2) { c.HLine(10, 14, 20, Hex(0x8A4A42)); c.HLine(10, 14, 19, Cream); c.HLine(10, 13, 18, Hex(0x3E5E8E)); }     // (what she's reading)
            return c;
        }

        /// <summary>A cupboard with a basin and a worktop, and a shelf on the wall over it.</summary>
        internal static Canvas HomeKitchen(int who)
        {
            var c = new Canvas(48, 52);
            var (face, top) = who switch { 0 => (Hex(0x8FB07E), Hex(0xDDB57C)), 1 => (Hex(0xF0E6D2), Hex(0xC2935A)), 2 => (Hex(0x7E92B4), Hex(0xD8D4CC)), _ => (Hex(0xC46A4A), Hex(0xB98948)) };
            Block(c, 1, 27, 46, 8, 16, top, face);
            for (int i = 0; i < 3; i++) { int x = 3 + i * 15; Panel(c, x, 38, 12, 10); c.Set(i == 2 ? x + 2 : x + 9, 42, BrassHi); c.Set(i == 2 ? x + 2 : x + 9, 43, BrassLo); }
            c.Rect(1, 49, 46, 2, Lit(face, 0.52f));
            if (who == 3) foreach (int x in new[] { 9, 24, 39 }) { Bloom(c, x, 44, Hex(0xF6DC8A)); c.Set(x - 2, 45, GreenL); c.Set(x + 2, 45, GreenL); }
            // The basin, with a pump.
            c.Ellipse(11, 31, 7, 2.6f, WhiteD); c.Ellipse(11, 31, 6, 1.9f, Hex(0x8AB4C8)); c.HLine(7, 11, 30, Hex(0xC8E4EC));
            c.VLine(5, 22, 30, IronHi); c.VLine(6, 22, 30, IronLo); c.HLine(6, 9, 22, IronHi); c.Set(9, 23, IronLo); c.Line(3, 20, 5, 23, Iron);
            // The shelf on the wall, with cups on hooks under it.
            var wood = HomeWood(who);
            c.HLine(2, 45, 13, Lit(wood, 1.3f)); c.HLine(2, 45, 14, wood); c.HLine(2, 45, 15, Lit(wood, 0.62f)); foreach (int x in new[] { 6, 40 }) c.Rect(x, 16, 2, 3, Lit(wood, 0.7f));
            void Cup(int x, int y, Color col, Color? mark = null) { c.Set(x + 1, y - 1, Brass); c.Rect(x, y, 4, 4, col); c.VLine(x, y, y + 3, Lit(col, 1.2f)); c.VLine(x + 3, y, y + 3, Lit(col, 0.74f)); c.Set(x + 4, y + 1, col); c.Set(x + 4, y + 2, Lit(col, 0.8f)); if (mark is { } m) c.Rect(x + 1, y + 1, 2, 2, m); }
            switch (who)
            {
                case 0:
                    Jar(c, 4, 12, Hex(0x8AB05A), WoodDark); Jar(c, 11, 12, Hex(0xE8A838), WoodDark); Potted(c, 18, 12, 6, Terra, Hex(0xF0A0B8), 811, 3); Jar(c, 27, 12, Hex(0xC8483A), Cream); Potted(c, 34, 12, 7, Hex(0x6A9AC0), Hex(0xFBF6EC), 812, 3);
                    foreach (var (x, col) in new[] { (12, Hex(0xF2E2B0)), (20, Hex(0xE8A090)), (28, Hex(0xA8CC98)) }) Cup(x, 17, col);
                    // Two soup bowls, a trowel in with the spoons.
                    foreach (int x in new[] { 24, 34 }) { c.Ellipse(x, 29.6f, 4, 1.8f, White); c.Ellipse(x, 29.3f, 3, 1.1f, WhiteD); c.HLine(x - 3, x + 2, 32, WhiteD); c.Set(x, 31, Hex(0xD8486A)); }
                    c.Rect(41, 25, 4, 5, Terra); c.VLine(41, 25, 29, TerraL); c.VLine(42, 20, 24, Metal); c.VLine(44, 21, 24, WoodLight); c.Rect(43, 17, 3, 4, Metal); c.Set(44, 16, MetalLight);
                    break;
                case 1:
                    foreach (var (x, h, col) in new[] { (4, 8, Hex(0xF4F2EA)), (11, 7, Hex(0xF4F2EA)), (18, 6, Hex(0xF4F2EA)) }) { c.Rect(x, 13 - h, 6, h, col); c.VLine(x, 13 - h, 12, White); c.VLine(x + 5, 13 - h, 12, WhiteD); c.HLine(x + 1, x + 4, 12 - h, Hex(0x3E6EA0)); c.HLine(x + 1, x + 4, 15 - h, Hex(0x3E6EA0)); }
                    Bottle(c, 27, 12, Hex(0xE8C060), 8); Jar(c, 32, 12, Hex(0x8A3A4A), Hex(0xE8E0D0)); Jar(c, 39, 12, Hex(0xE8A838), Hex(0xE8E0D0));
                    foreach (var (x, r) in new[] { (15, 2.6f), (23, 2.2f), (31, 1.8f) }) { c.VLine(x, 16, 18, Copper); c.Ellipse(x + 0.5f, 20, r, r, Copper); c.Ellipse(x, 19.4f, r - 1, r - 1, Lit(Copper, 1.35f)); }
                    // Tomorrow's sugar and a bowl under a cloth.
                    c.Rect(22, 24, 6, 7, Hex(0xE8E0CC)); c.VLine(22, 24, 30, White); c.HLine(23, 26, 23, Hex(0xE8E0CC)); c.HLine(23, 26, 27, Hex(0x4E7EA4));
                    c.Ball(37, 29, 6, 3.6f, Hex(0xF0C8A0), Hex(0xD89A6A), Hex(0xA0663E)); c.Ellipse(37, 26.6f, 5.4f, 1.9f, White); for (int x = 33; x < 42; x += 2) c.Set(x, 27, Hex(0xE86A5A));
                    break;
                case 2:
                    // Two cups and the tea; one of them with a sheep on it, its handle on the left.
                    Tin(c, 4, 12, 6, 8, Hex(0x3E5E8E)); Tin(c, 12, 12, 6, 7, Hex(0xB8483A)); c.Rect(22, 8, 5, 5, Hex(0x6A7EB4)); c.VLine(22, 8, 12, Hex(0x94A6D4)); c.Set(27, 9, Hex(0x6A7EB4)); c.Set(27, 11, Hex(0x6A7EB4)); c.Set(24, 10, Hex(0xFBEFB8));
                    c.Rect(33, 8, 5, 5, Hex(0xF4F0E4)); c.VLine(37, 8, 12, WhiteD); c.Set(32, 9, Hex(0xF4F0E4)); c.Set(32, 11, Hex(0xF4F0E4)); c.HLine(34, 36, 10, White); c.Set(34, 9, White); c.Set(36, 10, IronLo); c.Set(34, 11, IronLo);
                    foreach (var (x, h) in new[] { (13, 5), (17, 7), (21, 4), (28, 6) }) { c.VLine(x, 16, 16 + h, MetalLight); c.Rect(x - 1, 17 + h, 3, 2, Metal); }
                    c.Ball(27, 28, 4.4f, 3.6f, Hex(0x9ABAE0), Hex(0x5A7EB0), Hex(0x3A5480)); c.Set(27, 24, BrassHi); c.Set(32, 27, Hex(0x5A7EB0)); c.Set(33, 26, Hex(0x5A7EB0)); c.Set(22, 27, Hex(0x3A5480)); c.Set(22, 29, Hex(0x3A5480));
                    RoundLoaf(c, 37, 31, 8);
                    break;
                default:
                    // Eleven bowls in a pile, one leaning on the next, and strings of peppers and garlic.
                    foreach (var (x, n) in new[] { (5, 4), (15, 4), (25, 3) }) for (int i = 0; i < n; i++) { var col = new[] { Hex(0xE8DCC0), Hex(0x4A8A86), Hex(0xD87A3E), Hex(0xE8B04A) }[(i + x) % 4]; c.HLine(x, x + 7, 11 - i * 2, Lit(col, 1.1f)); c.HLine(x + 1, x + 6, 12 - i * 2, Lit(col, 0.8f)); }
                    Bottle(c, 36, 12, Hex(0x7A2A3A), 10); Bottle(c, 41, 12, Hex(0x3E6A4A), 8);
                    for (int i = 0; i < 5; i++) { c.Set(13 + i % 2, 17 + i, Hex(0xD8382C)); c.Set(14 + i % 2, 18 + i, Hex(0xA02420)); c.Ball(24.5f + i % 2, 18 + i * 1.8f, 1.6f, 1.4f, White, Hex(0xF0E8DC), Hex(0xC4B4B8)); }
                    c.Ball(27, 28.5f, 5, 3.6f, Hex(0x6A6C78), Iron, IronLo); c.Ellipse(27, 26, 4.6f, 1.6f, Hex(0xC8703A)); c.Set(26, 26, Hex(0xF0B060)); c.Set(29, 25, Hex(0x7AA050)); c.Set(21, 27, IronHi); c.Set(33, 27, IronLo);
                    c.Rect(36, 28, 9, 2, Pine_); c.HLine(36, 44, 28, PineL); c.HLine(38, 42, 27, Hex(0xE86A3A)); c.HLine(38, 40, 26, Hex(0x7AA050));
                    break;
            }
            return c;
        }

        /// <summary>A case of books, and of what else she keeps on it.</summary>
        internal static Canvas HomeShelf(int who)
        {
            var c = new Canvas(32, 52);
            var s = Case(c, 1, 1, 30, 50, HomeWood(who), 4);
            void Books(int x, int b, int n, int seed, params Color[] cols)
            {
                for (int i = 0; i < n; i++)
                {
                    int w = H(i, 1, seed) < 0.35f ? 3 : 2, h = 6 + (int)(H(i, 2, seed) * 3); if (x + w > 29) break;
                    var col = cols[(int)(H(i, 3, seed) * cols.Length) % cols.Length];
                    c.Rect(x, b - h + 1, w, h, col); c.VLine(x, b - h + 1, b, Lit(col, 1.24f)); c.HLine(x, x + w - 1, b - h + 3, Lit(col, 1.5f)); c.HLine(x, x + w - 1, b - 1, Lit(col, 0.72f));
                    x += w;
                }
            }
            switch (who)
            {
                case 0:
                    // Seeds in jars; the garden book, thick, with flowers sticking out; bulbs, a pot, and books about beans.
                    foreach (var (x, col) in new[] { (4, Hex(0x8A5A30)), (10, Hex(0xE8D07A)), (16, Hex(0x4E6A3A)), (22, Hex(0xC8583A)) }) Jar(c, x, s[0], col, Cream);
                    c.Rect(4, s[1] - 6, 13, 7, Hex(0x3E6A44)); c.HLine(4, 16, s[1] - 6, Hex(0x5E9A62)); c.Rect(15, s[1] - 5, 2, 5, Cream); c.HLine(6, 12, s[1] - 3, BrassHi); c.Set(8, s[1] - 7, Hex(0xF08AB0)); c.Set(11, s[1] - 7, Hex(0xF6D64A)); c.Set(14, s[1] - 7, Hex(0x9A6EE0));
                    Potted(c, 21, s[1], 7, Terra, Hex(0xF6D64A), 821, 3);
                    Books(4, s[2], 7, 822, Hex(0x6E9A4E), Hex(0xC8783A), Hex(0xE8D8A8), Hex(0x4A7E8A)); foreach (int x in new[] { 21, 25 }) c.Ball(x + 1, s[2] - 1.4f, 2.2f, 2, Hex(0xE8B880), Hex(0xC08A50), Hex(0x8A5A30));
                    c.Rect(4, s[3] - 4, 12, 5, WickerD); for (int x = 4; x < 16; x++) c.Set(x, s[3] - x % 2, WickerL); Leaves(c, 10, s[3] - 5, 5, 2, 823); Books(19, s[3], 5, 824, Hex(0xC8586A), Hex(0x6E9A4E), Hex(0xE8D8A8));
                    break;
                case 1:
                    Books(4, s[0], 9, 831, Hex(0xC8503E), Hex(0xE8DCC4), Hex(0x4E7EA4), Hex(0xE8A838));
                    RoundLoaf(c, 4, s[1], 9); foreach (int x in new[] { 15, 19, 23 }) c.Ball(x + 1.5f, s[1] - 1.5f, 1.8f, 2.2f, White, Hex(0xF0DCC4), Hex(0xC8A888));
                    Books(4, s[2], 5, 832, Hex(0xE8DCC4), Hex(0x8A5630), Hex(0xC8503E)); c.Rect(17, s[2] - 4, 11, 5, Hex(0xC2935A)); c.HLine(17, 27, s[2] - 4, PineL); c.HLine(19, 25, s[2] - 2, Hex(0x7A5028)); // (the recipe box)
                    Jar(c, 4, s[3], Hex(0xF8EEDC), WoodDark); Jar(c, 10, s[3], Hex(0x8A4A2A), WoodDark); Books(17, s[3], 3, 834, Hex(0x4E7EA4), Hex(0x8A5630)); c.Rect(26, s[3] - 6, 2, 7, Hex(0xF08AA8)); c.Set(26, s[3] - 4, Hex(0xC03A5A)); // (the love story, right at the back)
                    break;
                case 2:
                    // Nineteen years of notebooks, all the same; the letters from her father; a globe of the sky.
                    for (int i = 0; i < 12; i++) { int x = 4 + i * 2; c.VLine(x, s[0] - 7, s[0], Hex(0x3E5288)); c.VLine(x + 1, s[0] - 7, s[0], Hex(0x2C3A66)); c.Set(x, s[0] - 5, Cream); }
                    for (int i = 0; i < 7; i++) { int x = 4 + i * 2; c.VLine(x, s[1] - 7, s[1], Hex(0x3E5288)); c.VLine(x + 1, s[1] - 7, s[1], Hex(0x2C3A66)); c.Set(x, s[1] - 5, Cream); }
                    c.Rect(20, s[1] - 4, 8, 5, Hex(0xF0E6CC)); for (int y = s[1] - 3; y < s[1]; y += 2) c.HLine(20, 27, y, Hex(0xC8BC9C)); c.VLine(23, s[1] - 4, s[1], Hex(0xB8483A)); c.Set(22, s[1] - 5, Hex(0xB8483A)); c.Set(24, s[1] - 5, Hex(0xB8483A));
                    c.Ball(9, s[2] - 4, 3.8f, 3.8f, Hex(0x5A6EB0), Hex(0x34427A), Hex(0x20284E)); foreach (var (x, y) in new[] { (7, -5), (10, -3), (9, -6), (11, -5) }) c.Set(x, s[2] + y, Hex(0xFBEFB8)); c.HLine(7, 11, s[2], Brass); Books(16, s[2], 6, 842, Hex(0x5E6478), Hex(0x8A5630), Hex(0x3E6E6A), Hex(0xC8A858));
                    c.Ellipse(8, s[3] - 3, 3.6f, 3.6f, Brass); c.Ellipse(8, s[3] - 3, 2.6f, 2.6f, Pane); c.Set(7, s[3] - 4, PaneHi); c.Ellipse(16, s[3] - 2, 2.6f, 2.6f, BrassLo); c.Ellipse(16, s[3] - 2, 1.7f, 1.7f, PaneD); c.Set(15, s[3] - 3, PaneHi); Tin(c, 21, s[3], 7, 6, Hex(0x8A3A3A));
                    break;
                default:
                    // Tunes on rolls of paper, a drum, bells, programmes, and a pebble from every road.
                    for (int i = 0; i < 5; i++) { int x = 6 + i * 5; c.Ellipse(x, s[0] - 2, 2.2f, 2.2f, Hex(0xF0E2C0)); c.Set(x, s[0] - 2, Hex(0xA08A60)); c.Set(x - 1, s[0] - 3, White); if (i < 4) { c.Ellipse(x + 2.5f, s[0] - 5.4f, 2, 1.8f, Hex(0xE4D2A8)); c.Set(x + 2, s[0] - 6, Hex(0xA08A60)); } }
                    c.Rect(4, s[1] - 6, 10, 7, Hex(0xC8463C)); c.HLine(4, 13, s[1] - 6, Cream); c.HLine(4, 13, s[1], Cream); for (int x = 4; x < 14; x += 3) c.Line(x, s[1] - 5, x + 2, s[1] - 1, BrassHi); foreach (int x in new[] { 18, 24 }) { c.Ball(x + 1, s[1] - 2.5f, 2.6f, 2.8f, BrassHi, Brass, BrassLo); c.Set(x + 1, s[1] - 6, BrassLo); c.Set(x + 1, s[1], IronLo); }
                    Books(4, s[2], 9, 852, Hex(0xE8B04A), Hex(0x4A8A86), Hex(0xC8463C), Hex(0xE8DCC0), Hex(0x8A4A7A));
                    for (int i = 0; i < 9; i++) { int x = 4 + i * 5 % 23, up = i > 5 ? 2 : 0; var col = new[] { Hex(0x9A9AA4), Hex(0xC8B8A0), Hex(0x7A8A8E), Hex(0xB88A78) }[i % 4]; c.Ball(x + 1.5f, s[3] - 0.8f - up, 1.9f, 1.4f, Lit(col, 1.25f), col, Lit(col, 0.7f)); }
                    break;
            }
            return c;
        }

        /// <summary>A small table with a cloth on it, laid for two, with a light in the middle.</summary>
        internal static Canvas HomeTable(int who)
        {
            var c = new Canvas(18, 31);
            c.Ellipse(9, 28, 5, 1.8f, OakD); c.Rect(8, 22, 3, 6, Oak); c.VLine(8, 22, 27, OakL);
            var (cloth, mark) = who switch { 0 => (Hex(0xFBF2DA), Hex(0xE8B04A)), 1 => (Hex(0xF8F4EC), Hex(0xD0584A)), 2 => (Hex(0x3E4E86), Hex(0xE8D89A)), _ => (Hex(0xB8443A), Hex(0xF0C860)) };
            Color At(int x, int y) => who switch
            {
                0 => (x * 5 + y * 3) % 13 == 0 ? mark : cloth,
                1 => (x / 2 + y / 2) % 2 == 0 ? cloth : Color.Lerp(cloth, mark, 0.5f),
                2 => H(x, y, 861) < 0.07f ? mark : cloth,
                _ => (x + y * 2) % 8 == 0 ? mark : (x + y * 2) % 8 == 4 ? Lit(cloth, 0.8f) : cloth,
            };
            for (int y = 18; y < 25; y++)
                for (int x = 1; x < 17; x++)
                {
                    float d = (x + 0.5f - 9) / 8f;
                    if (y > 21 + 3.4f * MathF.Sqrt(Math.Max(0, 1 - d * d)) - (x % 4 == 1 ? 1 : 0)) continue;
                    c.Set(x, y, Lit(At(x, y), x % 4 == 1 ? 0.72f : x % 4 == 2 ? 0.9f : 0.82f));
                }
            for (int y = 14; y < 22; y++)
                for (int x = 1; x < 17; x++) { float dx = (x + 0.5f - 9) / 8f, dy = (y + 0.5f - 18) / 4f; if (dx * dx + dy * dy <= 1) c.Set(x, y, At(x, y)); }
            void Cup(int x, int y, Color col) { c.Rect(x, y, 3, 2, col); c.HLine(x, x + 2, y, Hex(0x6E4426)); c.HLine(x, x + 2, y + 2, Lit(col, 0.76f)); }
            void Candle(int x, int b, int h) { c.Rect(x, b - h + 1, 2, h, Cream); c.VLine(x + 1, b - h + 1, b, Lit(Cream, 0.8f)); c.Set(x, b - h, Hex(0x3A2A20)); c.Set(x, b - h - 1, FlameM); c.Set(x, b - h - 2, FlameL); c.Set(x + 1, b - h - 1, FlameM); c.Set(x, b - h - 3, FlameL); }
            switch (who)
            {
                case 0: // a jam jar with this morning's flowers in it
                    Jar(c, 6, 17, Hex(0xA8D0DC), PaneHi); c.VLine(7, 7, 10, Green); c.VLine(9, 6, 10, GreenD); c.VLine(10, 8, 10, Green);
                    Bloom(c, 6, 6, Hex(0xF08AB0)); Bloom(c, 9, 4, Hex(0xF6D64A)); Bloom(c, 12, 7, Hex(0x7E8EE8)); Candle(13, 18, 3); Cup(2, 17, Hex(0xF2E2B0)); Cup(9, 19, Hex(0xA8CC98));
                    break;
                case 1: // the good candle, and a loaf in case anybody's hungry
                    c.HLine(6, 11, 17, Brass); c.HLine(7, 10, 18, BrassLo); Candle(8, 16, 8); RoundLoaf(c, 1, 19, 7, false); Cup(12, 17, White); Cup(9, 19, Hex(0x6A94C0));
                    break;
                case 2: // a lamp with its wick turned down, a letter and a pen
                    c.Ellipse(9, 17, 3, 1.4f, BrassLo); c.Rect(8, 14, 3, 3, Brass); c.VLine(8, 14, 16, BrassHi); c.Rect(7, 7, 5, 7, Color.Lerp(Pane, FlameL, 0.35f)); c.VLine(7, 8, 13, PaneHi); c.VLine(11, 8, 13, PaneD); c.HLine(8, 10, 6, Pane); c.Set(9, 12, FlameM); c.Set(9, 11, FlameL); c.Set(9, 10, FlameL);
                    c.Poly(Hex(0xF6EFDC), new Vector2(2, 17), new Vector2(6, 16), new Vector2(7, 20), new Vector2(3, 21)); c.HLine(4, 5, 18, Hex(0x5A5A72)); c.HLine(4, 5, 19, Hex(0x5A5A72)); c.Line(11, 20, 14, 17, Hex(0xE8E4DC)); c.Set(11, 20, IronLo);
                    break;
                default: // cards, and a candle stuck in a bottle
                    c.Rect(8, 11, 3, 6, Hex(0x3E6A4A)); c.VLine(8, 11, 16, Hex(0x6E9A74)); Candle(9, 11, 5);
                    foreach (var (x, y, red) in new[] { (3, 17, true), (5, 18, false), (12, 16, true), (13, 18, false) }) { c.Rect(x, y, 3, 3, Hex(0xFBF6EA)); c.Set(x + 1, y + 1, red ? Hex(0xD0302E) : IronLo); c.VLine(x + 2, y, y + 2, Hex(0xD0C8B4)); }
                    break;
            }
            return c;
        }

        /// <summary>An armchair seen from the front, with a cushion and a stool for tired feet.</summary>
        internal static Canvas HomeChair(int who)
        {
            var c = new Canvas(18, 29);
            var cloth = who switch { 0 => Hex(0x86A86A), 1 => Hex(0xC8604E), 2 => Hex(0x4E629A), _ => Hex(0xA8563A) };
            c.Ellipse(9, 7, 7.4f, 5.6f, Lit(cloth, 1.12f)); c.Rect(2, 7, 14, 12, cloth); for (int y = 7; y < 18; y++) { c.Set(1, y, Lit(cloth, 1.2f)); c.Set(16, y, Lit(cloth, 0.7f)); }
            for (int i = 0; i < 6; i++) c.Set(5 + i % 3 * 4, 6 + i / 3 * 4, Lit(cloth, 0.7f));
            c.Rect(3, 15, 12, 5, Lit(cloth, 1.16f)); c.HLine(3, 14, 15, Lit(cloth, 1.36f)); c.HLine(3, 14, 20, Lit(cloth, 0.6f)); c.Rect(3, 21, 12, 3, Lit(cloth, 0.88f));
            foreach (int x in new[] { 0, 14 }) { c.Rect(x, 13, 4, 11, cloth); c.HLine(x, x + 3, 12, Lit(cloth, 1.35f)); c.HLine(x, x + 3, 13, Lit(cloth, 1.22f)); c.VLine(x, 13, 23, Lit(cloth, 1.12f)); c.VLine(x + 3, 14, 23, Lit(cloth, 0.7f)); }
            c.Rect(1, 24, 2, 2, OakD); c.Rect(15, 24, 2, 2, OakD);
            var cushion = who == 1 ? Hex(0x4E7EA4) : Hex(0xF0D08A); c.Ball(9, 13, 4, 3.2f, Lit(cushion, 1.2f), cushion, Lit(cushion, 0.74f)); c.Set(9, 13, Lit(cushion, 0.6f));
            c.Ellipse(9, 25, 4.6f, 2, Lit(cloth, 1.2f)); c.HLine(5, 12, 26, Lit(cloth, 0.7f)); c.Set(6, 27, OakD); c.Set(11, 27, OakD); c.Set(6, 28, OakD); c.Set(11, 28, OakD);
            return c;
        }

        // ───────────────────────── Marigold's ─────────────────────────

        /// <summary>A rack of pigeonholes with two hundred packets of seeds, and a marrow with a nose on top.</summary>
        internal static Canvas HomePackets()
        {
            var c = new Canvas(32, 48);
            var s = Case(c, 1, 9, 30, 38, Pine_, 4);
            for (int r = 0; r < 4; r++)
                for (int i = 0; i < 6; i++)
                {
                    int x = 3 + i * 4 + (i > 2 ? 1 : 0), y = s[r]; if (H(i, r, 871) < 0.1f) continue;
                    c.Rect(x, y - 5, 4, 6, H(i, r, 872) < 0.5f ? Cream : Hex(0xE8DCB8)); c.VLine(x + 3, y - 5, y, Hex(0xB8A880)); c.HLine(x, x + 3, y - 5, White);
                    var col = new[] { Hex(0xE8584E), Hex(0xF0A030), Hex(0x9A6EE0), Hex(0x6EA84A), Hex(0xF08AB0) }[(int)(H(i, r, 873) * 5) % 5]; c.Rect(x + 1, y - 3, 2, 2, col); c.Set(x + 1, y - 1, GreenD);
                }
            // The marrow with the nose, looking pleased.
            c.Ball(13, 7, 9, 4, Hex(0xA8C860), Hex(0x6E9A3E), Hex(0x46702A)); for (int x = 6; x < 21; x += 4) c.Line(x, 5, x + 1, 9, Hex(0xC8DC8A)); c.Rect(21, 6, 3, 2, Hex(0x5A7A34));
            c.Ball(9, 8, 1.6f, 1.6f, Hex(0xC8DC8A), Hex(0x9ABC58), Hex(0x6E9A3E)); c.Set(7, 5, IronLo); c.Set(11, 5, IronLo); c.HLine(7, 11, 10, Hex(0x2E4A1C)); c.Set(6, 9, Hex(0x2E4A1C)); c.Set(12, 9, Hex(0x2E4A1C));
            c.Rect(24, 6, 5, 4, Terra); c.HLine(24, 28, 6, TerraL); c.Set(25, 5, Green); c.Set(27, 4, GreenL); c.Set(26, 5, GreenL);
            return c;
        }

        /// <summary>The bean: up its stick, along the beam, and on its way to somewhere else.</summary>
        internal static Canvas HomeBean()
        {
            var c = new Canvas(22, 56);
            c.VLine(10, 5, 46, WoodLight); c.VLine(11, 5, 46, WoodDark);
            Pot(c, 4, 54, 14, 11, Terra); c.Ellipse(11, 44.5f, 5.6f, 1.6f, Soil); c.Rect(7, 48, 8, 4, Cream); c.HLine(8, 13, 49, Hex(0x6A5A48)); c.HLine(8, 11, 51, Hex(0x6A5A48));
            for (int y = 44; y > 2; y--) { float a = y * 0.42f; int x = 10 + (int)MathF.Round(2.4f * MathF.Sin(a)); c.Set(x, y, GreenL); c.Set(x + 1, y, Green); }
            for (int i = 0; i < 11; i++)
            {
                int y = 41 - i * 4, side = i % 2 == 0 ? -1 : 1; float cx = 11 + side * (4.6f + H(i, 1, 881) * 2.4f);
                Leaves(c, cx, y, 3.2f, 2.3f, 882 + i); c.Set((int)cx - side * 3, y + 1, GreenD);
                if (i % 3 == 1) { c.VLine((int)cx + side, y + 2, y + 6, GreenL); c.VLine((int)cx + side + 1, y + 3, y + 6, GreenD); } // (a bean)
                if (i % 3 == 2) { c.Set((int)cx, y - 2, Hex(0xF0483A)); c.Set((int)cx + 1, y - 2, Hex(0xF88A6A)); c.Set((int)cx, y - 3, Hex(0xF88A6A)); }
            }
            c.Line(11, 3, 17, 1, GreenL); c.Set(18, 2, Green); c.Set(19, 3, GreenL);
            return c;
        }

        // ───────────────────────── Hanne's ─────────────────────────

        /// <summary>A dresser with plates standing in it, no two of them alike; the blue one's rim is wonky.</summary>
        internal static Canvas HomePlates()
        {
            var c = new Canvas(32, 52);
            var s = Case(c, 1, 1, 30, 34, Hex(0xE8DCC4), 3);
            var cols = new[] { Hex(0xE88A78), Hex(0xF2E2B0), Hex(0x8AB88A), Hex(0xF6F2E8), Hex(0x4A7EC0), Hex(0xE8B04A), Hex(0xC8A0C8), Hex(0xF6F2E8), Hex(0xD8705A) };
            for (int i = 0; i < 9; i++)
            {
                int cx = 7 + i % 3 * 9, b = s[i / 3]; var col = cols[i]; bool wonky = i == 4;
                c.Ellipse(cx, b - 3, 3.9f, 4, Lit(col, 0.8f)); c.Ellipse(cx, b - 3.2f, 3.5f, 3.6f, col); c.Ellipse(cx, b - 3, 2, 2.1f, Lit(col, 1.16f)); c.Set(cx - 2, b - 5, White);
                if (i % 2 == 1) for (int k = 0; k < 6; k++) c.Set((int)(cx + 2.9f * MathF.Cos(k * 1.05f)), (int)(b - 3 + 2.9f * MathF.Sin(k * 1.05f)), Hex(0x3E6EA0));
                if (wonky) { c.Set(cx + 4, b - 5, col); c.Set(cx + 4, b - 6, Lit(col, 1.2f)); c.Set(cx - 3, b - 6, Color.Transparent); c.Set(cx, b - 3, White); }
            }
            Block(c, 0, 34, 32, 4, 13, PineL, Hex(0xF0E6D2)); Panel(c, 2, 40, 13, 9); Panel(c, 17, 40, 13, 9); c.Set(13, 44, Brass); c.Set(18, 44, Brass); c.HLine(0, 31, 50, Hex(0x8A7A62));
            c.Rect(3, 32, 9, 4, WickerD); for (int x = 3; x < 12; x++) c.Set(x, 34 + x % 2, WickerL); Bun(c, 4, 33); Bun(c, 8, 33); c.Rect(22, 31, 4, 5, Hex(0x4E7EA4)); c.VLine(22, 31, 35, Hex(0x8AB0D0)); c.Set(26, 32, Hex(0x4E7EA4)); Bloom(c, 24, 29, Hex(0xE8584E));
            return c;
        }

        /// <summary>Old Bertha in her crock under a cloth, on a stool by the stove. She bubbles.</summary>
        internal static Canvas HomeBertha(int frame)
        {
            var c = new Canvas(18, 30);
            c.HLine(2, 15, 20, PineL); c.HLine(2, 15, 21, Pine_); c.HLine(2, 15, 22, PineD); foreach (int x in new[] { 3, 13 }) { c.VLine(x, 23, 28, Pine_); c.VLine(x + 1, 23, 28, PineD); } c.HLine(5, 12, 26, PineD);
            var clay = Hex(0xD8C4A0); c.Ball(9, 14, 6.6f, 6.4f, Lit(clay, 1.16f), clay, Lit(clay, 0.7f)); c.HLine(4, 13, 20, Lit(clay, 0.6f)); c.HLine(3, 14, 12, Hex(0x4E6E9A)); c.HLine(3, 14, 16, Hex(0x4E6E9A));
            // The dough, risen over the rim, and the cloth on top of it, lifted a little.
            int up = frame; c.Ellipse(9, 8.4f - up, 5.6f, 2.8f + up * 0.6f, Hex(0xF6EAD0)); c.HLine(6, 11, 6 - up, White);
            for (int x = 3; x < 15; x++) { int y = 6 - up + Math.Abs(x - 9) / 2; if ((x / 2) % 2 == 0) c.Set(x, y, Hex(0xE86A5A)); else c.Set(x, y, White); c.Set(x, y + 1, (x / 2) % 2 == 0 ? White : Hex(0xF0C0B4)); }
            if (frame == 1) { c.Set(6, 9, White); c.Set(5, 10, Hex(0xE8D8B4)); c.Set(12, 8, White); } else c.Set(11, 9, Hex(0xE8D8B4));
            c.Rect(6, 13, 7, 3, Cream); c.HLine(7, 11, 14, Hex(0x6A5A48));
            return c;
        }

        // ───────────────────────── Ilse's ─────────────────────────

        /// <summary>The bench she grinds her lenses at: one of them in its ring on velvet, the tools beside it, and a lamp.</summary>
        internal static Canvas HomeLens()
        {
            var c = new Canvas(32, 41);
            Block(c, 0, 20, 32, 8, 6, Hex(0x9A7A5A), Hex(0x7A5E46)); foreach (int x in new[] { 1, 27 }) { c.Rect(x, 34, 4, 6, Hex(0x7A5E46)); c.VLine(x, 34, 39, Hex(0xA88A68)); c.VLine(x + 3, 34, 39, Hex(0x4E3C2C)); } c.Rect(11, 29, 10, 3, Hex(0x6A503A)); c.Set(16, 30, BrassHi);
            c.Poly(Hex(0x7A2A46), new Vector2(7, 22), new Vector2(22, 22), new Vector2(24, 27), new Vector2(5, 27)); c.HLine(7, 21, 22, Hex(0xA84A68));
            // The lens, in its brass ring on a foot, with the room in it upside down.
            c.VLine(15, 18, 24, Brass); c.VLine(16, 18, 24, BrassLo); c.HLine(12, 19, 25, BrassLo); c.HLine(13, 18, 24, Brass);
            c.Ellipse(16, 10, 8, 8.4f, BrassLo); c.Ellipse(15.6f, 9.6f, 7.6f, 8, Brass); c.Ellipse(15.8f, 9.8f, 6.2f, 6.6f, Hex(0x8AC0DC)); c.Ellipse(15.4f, 8.6f, 5, 4.4f, Hex(0xC4E6F2));
            c.Line(11, 12, 16, 5, White); c.Line(12, 13, 17, 6, Hex(0xE8F8FF)); c.HLine(13, 18, 14, Hex(0x5A8AAC)); c.Set(19, 7, White); foreach (int a in new[] { 0, 1, 2, 3 }) c.Set((int)(15.6f + 7 * MathF.Cos(a * 1.57f + 0.78f)), (int)(9.6f + 7.4f * MathF.Sin(a * 1.57f + 0.78f)), BrassHi);
            // A spoon, a cloth, a little lamp.
            c.HLine(1, 5, 23, Metal); c.Set(0, 23, MetalLight); c.Set(0, 22, MetalLight); c.Rect(2, 25, 4, 2, Cream);
            c.Rect(27, 16, 3, 7, Color.Lerp(Pane, FlameL, 0.5f)); c.Set(28, 20, FlameM); c.Set(28, 19, FlameL); c.Set(28, 18, FlameL); c.HLine(26, 30, 23, Brass); c.HLine(26, 30, 24, BrassLo); c.HLine(27, 29, 15, BrassHi); c.Set(28, 14, Brass);
            return c;
        }

        /// <summary>A brass telescope on three legs, pointing up at the corner of the sky that isn't drawn yet.</summary>
        internal static Canvas HomeTelescope()
        {
            var c = new Canvas(24, 44);
            foreach (var (x, dark) in new[] { (12, true), (4, false), (19, false) }) { c.Line(12, 23, x, dark ? 40 : 43, dark ? OakD : Oak, 1); c.Line(13, 23, x + 1, dark ? 40 : 43, dark ? OakD : OakL, 1); }
            c.HLine(8, 16, 33, BrassLo); c.Ball(12.5f, 22, 2.6f, 2.4f, BrassHi, Brass, BrassLo);
            // The tube, from the eyepiece at the lower left to the wide end at the upper right.
            c.Line(2, 27, 7, 23, Iron, 2); c.Line(1, 28, 3, 27, IronLo, 2);
            for (int y = 2; y < 30; y++)
                for (int x = 2; x < 24; x++)
                {
                    // (How far along it, and how far across.)
                    float dx = x + 0.5f - 5, dy = y + 0.5f - 25, along = dx * 0.68f - dy * 0.73f, across = dx * 0.73f + dy * 0.68f, half = along < 9 ? 2.1f : 3.1f;
                    if (along is < 0 or > 21 || MathF.Abs(across) > half) continue;
                    bool ring = along is < 1.4f or > 19.6f || MathF.Abs(along - 9) < 0.8f;
                    c.Set(x, y, across < -half * 0.4f ? (ring ? White : BrassHi) : across > half * 0.45f ? BrassLo : ring ? BrassHi : Brass);
                }
            return c;
        }

        // ───────────────────────── Vesna's ─────────────────────────

        /// <summary>A low shelf of instruments: a drum, a squeeze box, a flute, a tambourine and a pair of spoons.</summary>
        internal static Canvas HomeBand()
        {
            var c = new Canvas(32, 48);
            // On pegs over it: a tambourine with ribbons, and a flute.
            c.Ellipse(9, 9, 7, 7, Hex(0x8A4A2A)); c.Ellipse(9, 9, 5.6f, 5.6f, Hex(0xF4E8CC)); c.Ellipse(8, 8, 3, 3, Hex(0xFBF6EA)); for (int i = 0; i < 6; i++) c.Rect((int)(8.4f + 6.2f * MathF.Cos(i * 1.05f)), (int)(8.4f + 6.2f * MathF.Sin(i * 1.05f)), 2, 1, BrassHi);
            foreach (var (x, col) in new[] { (5, Hex(0xC8463C)), (7, Hex(0x3E6E8E)), (11, Hex(0xE8B04A)) }) c.VLine(x, 15, 19 + x % 3, col);
            c.Line(19, 14, 29, 4, Hex(0xC89A58), 2); c.Line(19, 13, 28, 4, Hex(0xE8C488)); for (int i = 0; i < 4; i++) c.Set(21 + i * 2, 12 - i * 2, OakD);
            var s = Case(c, 0, 20, 32, 27, Hex(0x8A4632), 2);
            // The squeeze box.
            c.Rect(3, s[0] - 7, 3, 8, Hex(0xB8303A)); c.Rect(13, s[0] - 7, 3, 8, Hex(0xB8303A)); for (int x = 6; x < 13; x++) c.VLine(x, s[0] - 6, s[0] - 1, x % 2 == 0 ? Cream : Hex(0x2A2430)); c.Set(4, s[0] - 5, White); c.Set(4, s[0] - 3, White); c.Set(14, s[0] - 5, White); c.Set(14, s[0] - 3, White);
            foreach (int x in new[] { 20, 24 }) { c.Ellipse(x, s[0] - 5, 1.8f, 2.4f, WoodHi); c.VLine(x, s[0] - 3, s[0], WoodLight); }
            // The drum, with its sticks on it.
            c.Rect(4, s[1] - 6, 13, 7, Hex(0x3E6E8E)); c.VLine(4, s[1] - 6, s[1], Hex(0x6A9ABA)); c.VLine(16, s[1] - 6, s[1], Hex(0x28485E)); c.HLine(4, 16, s[1] - 7, Hex(0xF4E8CC)); c.HLine(4, 16, s[1] - 6, Brass); c.HLine(4, 16, s[1], Brass); for (int x = 5; x < 16; x += 3) c.Line(x, s[1] - 5, x + 1, s[1] - 1, Cream); c.Line(6, s[1] - 8, 14, s[1] - 9, WoodHi);
            c.Rect(20, s[1] - 5, 8, 6, Hex(0xF0E2C0)); for (int y = s[1] - 4; y < s[1]; y += 2) c.HLine(21, 26, y, Hex(0x8A7A60)); c.Set(22, s[1] - 3, IronLo); c.Set(25, s[1] - 2, IronLo);
            return c;
        }

        /// <summary>The fiddle on its stand, with the bow.</summary>
        internal static Canvas HomeFiddle()
        {
            var c = new Canvas(18, 38);
            c.Line(9, 20, 3, 36, OakD, 1); c.Line(9, 20, 15, 36, OakD, 1); c.Line(8, 20, 2, 36, OakL, 1); c.HLine(4, 14, 30, Oak);
            c.VLine(8, 1, 16, Hex(0x3A2418)); c.VLine(9, 1, 16, Hex(0x5A3A26)); c.Rect(7, 1, 4, 3, Hex(0x5A3A26)); c.Set(6, 2, IronLo); c.Set(11, 3, IronLo); c.Set(8, 0, Hex(0x7A5236));
            Color red = Hex(0xB4562A), hi = Hex(0xE8924E), lo = Hex(0x7A3216);
            c.Ball(9, 17, 5, 4.4f, hi, red, lo); c.Ball(9, 25, 6, 5.4f, hi, red, lo); c.Rect(5, 19, 8, 4, red); c.Set(4, 21, Color.Transparent); c.Set(13, 21, lo); c.VLine(5, 19, 22, hi);
            c.VLine(8, 14, 26, Hex(0x2A1C14)); c.VLine(9, 14, 28, Hex(0x4A3A30)); c.HLine(7, 11, 24, Cream); c.VLine(5, 22, 25, lo); c.VLine(12, 22, 25, lo); c.Rect(8, 27, 3, 3, Hex(0x2A1C14));
            c.Line(15, 6, 13, 34, Hex(0x8A5A34)); c.Line(16, 6, 14, 34, Hex(0xF0E8D8)); c.Set(13, 33, IronLo);
            return c;
        }

        /// <summary>An old carpet bag with a family of mice living in it.</summary>
        internal static Canvas HomeMice(int frame)
        {
            var c = new Canvas(18, 22);
            var cloth = Hex(0x8A4A6A);
            c.Line(4, 9, 6, 4, OakD); c.HLine(6, 11, 4, Oak); c.Line(11, 4, 13, 9, OakD);
            void Mouse(int x, int y, Color fur, Color? scarf)
            {
                c.Ball(x, y, 2.4f, 2.2f, Lit(fur, 1.2f), fur, Lit(fur, 0.76f)); c.Set(x - 2, y - 2, Hex(0xE8A8A8)); c.Set(x + 1, y - 2, Hex(0xE8A8A8)); c.Set(x - 2, y - 3, fur); c.Set(x + 1, y - 3, fur);
                c.Set(x - 1, y, IronLo); c.Set(x + 1, y, IronLo); c.Set(x, y + 1, Hex(0xF08A98)); if (scarf is { } s) c.HLine(x - 2, x + 1, y + 2, s);
            }
            if (frame > 0) Mouse(9, 9, Hex(0xA8A0A4), Hex(0xE8E0D0));
            if (frame > 1) { Mouse(5, 10, Hex(0xB89A7A), Hex(0xD8382C)); Mouse(13, 10, Hex(0x8A8088), null); }
            c.Ellipse(9, 11.6f, 7.4f, 1.8f, Lit(cloth, 0.4f)); if (frame > 0) c.HLine(7, 10, 11, Hex(0xA8A0A4));
            for (int y = 11; y < 21; y++) for (int x = 1; x < 17; x++) { float d = (x + 0.5f - 9) / (y < 13 ? 7.4f : 8f); if (Math.Abs(d) > 1 || y > 20 - (Math.Abs(d) > 0.88f ? 1 : 0)) continue; var col = (x / 3 + y / 3) % 2 == 0 ? cloth : (x + y) % 3 == 0 ? Hex(0xE8B04A) : Lit(cloth, 0.82f); c.Set(x, y, Lit(col, d < -0.7f ? 1.2f : d > 0.7f ? 0.7f : 1)); }
            c.HLine(2, 15, 12, Brass); c.HLine(2, 15, 13, BrassLo); c.Rect(8, 12, 2, 3, BrassHi);
            if (frame == 0) { c.Line(3, 9, 15, 11, Lit(cloth, 1.2f)); c.HLine(3, 14, 11, Lit(cloth, 1.1f)); }
            return c;
        }

        /// <summary>A trunk that has been everywhere, with the labels to show for it.</summary>
        internal static Canvas HomeTrunk()
        {
            var c = new Canvas(18, 24);
            var hide = Hex(0x7A4A30);
            Block(c, 0, 4, 18, 6, 12, Lit(hide, 1.08f), hide); foreach (int x in new[] { 2, 14 }) { c.Rect(x, 4, 2, 18, Hex(0x4E2E1C)); c.VLine(x, 4, 21, Hex(0x6E4630)); } c.HLine(0, 17, 13, IronLo); c.Rect(7, 12, 4, 4, Brass); c.Set(8, 14, IronLo); c.HLine(7, 10, 12, BrassHi);
            foreach (var (x, y) in new[] { (0, 10), (16, 10), (0, 20), (16, 20) }) c.Rect(x, y, 2, 2, Brass);
            foreach (var (x, y, w, h, col) in new[] { (5, 5, 4, 3, Hex(0xE8DCC0)), (10, 6, 3, 2, Hex(0x4A8A86)), (4, 17, 5, 3, Hex(0xE8B04A)), (10, 17, 4, 4, Hex(0xC8463C)), (8, 7, 3, 2, Hex(0xD87A3E)), (12, 14, 2, 2, Hex(0xE8DCC0)) }) { c.Rect(x, y, w, h, col); c.HLine(x + 1, x + w - 2, y + h / 2, Lit(col, 0.6f)); }
            c.HLine(1, 16, 22, Lit(hide, 0.45f));
            return c;
        }
    }
}
