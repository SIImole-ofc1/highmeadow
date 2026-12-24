using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The rooms of the four who can be courted, each painted whole like the shops' (see ShopRoomArt.cs): Marigold's green
/// one with vines painted up the wall, Hanne's with timbers and gingham, Ilse's the colour of the sky just after
/// sunset with a chart of the stars on it, and Vesna's, warm and red and full of what she brought from the road.
/// </summary>
public static partial class Sprites
{
    /// <summary>The picture of a home, painted when it's first wanted.</summary>
    public static Sprite HomeRoom(int who)
    {
        var key = HomeKey(who);
        return ShopRoomsPainted.TryGet(key, out var had) ? had : ShopRoomsPainted.Keep(_gd, key, PaintHomeRoom(who));
    }

    public static string HomeKey(int who) => "home" + who;

    /// <summary>The panes of a home's windows, in pixels from the room's top left.</summary>
    public static Rectangle[] HomeWindows(int who) => who switch
    {
        0 => new[] { new Rectangle(20, 14, 24, 19), new Rectangle(225, 15, 13, 17) },
        1 => new[] { new Rectangle(228, 14, 24, 19), new Rectangle(167, 15, 30, 19) },
        2 => new[] { new Rectangle(34, 13, 28, 21) },
        _ => new[] { new Rectangle(228, 14, 24, 19), new Rectangle(180, 15, 24, 19) },
    };

    /// <summary>The middle of a home's clock, in pixels from the room's top left.</summary>
    public static Point HomeClock(int who) => who switch { 0 => new(104, 25), 1 => new(120, 25), 2 => new(120, 25), _ => new(88, 25) };

    internal static Canvas PaintHomeRoom(int who)
    {
        var c = new Canvas(RoomW, RoomH);
        Shop.PaintHomeFloor(c, who);
        Shop.PaintHomeWalls(c, who);
        Shop.PaintHomeWindows(c, who);
        Shop.PaintClock(c, HomeClock(who), VillagerRole.Trader);
        return c;
    }

    static partial class Shop
    {
        internal static void PaintHomeFloor(Canvas c, int who)
        {
            // Boards, honey-coloured, scrubbed pale, grey as a jetty or dark and waxed.
            var wood = who switch { 0 => Hex(0xC8985E), 1 => Hex(0xD8B684), 2 => Hex(0x8E8A94), _ => Hex(0x94583A) };
            for (int y = FloorY; y < RoomH; y++)
                for (int x = InL; x < InR; x++)
                {
                    if (y >= FloorEnd && (x < DoorL || x >= DoorR)) continue;
                    const int bh = 8, len = 62;
                    int row = y / bh, iy = y % bh, off = (int)(H(row, 3, 901 + who) * 60), ix = (x + off) % len;
                    var b = Lit(wood, 0.94f + H((x + off) / len, row, 905 + who) * 0.12f); float g = H(x / 4, y, 909);
                    c.Set(x, y, iy == bh - 1 ? Lit(wood, 0.66f) : ix == 0 ? Lit(wood, 0.72f) : iy == 0 ? Lit(b, 1.1f) : (ix == 2 || ix == len - 3) && iy is 2 or 5 && ix is 2 or len - 3 ? Lit(wood, 0.66f) : g < 0.12f ? Lit(b, 0.94f) : b);
                }
            // The rug under the table for two.
            var table = HomeRooms.PlanFor(HomeRooms.Keys[who]).Things.First(t => t.Id == "home_table");
            int cx = table.X * 16 + 8, cy = table.Y * 16 + 12;
            switch (who)
            {
                case 0: RoundRug(c, cx, cy, 38, 17, Hex(0xF6EFD8), Hex(0xF2C84E), Hex(0xF6EFD8), Hex(0x9CC48E), Hex(0xE8A8BC), Hex(0xF6EFD8), Hex(0x6E9E68)); break;
                case 1: RoundRug(c, cx, cy, 38, 17, Cream, Hex(0xC8503E), Hex(0xE8C07A), Cream, Hex(0x4E7EA4), Cream, Hex(0xC8503E)); break;
                case 2: WovenRug(c, cx, cy, 78, 34, Hex(0x26305C), Hex(0x4A5C9A), Hex(0xB8C4E4), Hex(0xF0DC90), false); break;
                default: WovenRug(c, cx, cy, 86, 36, Hex(0x5E1E22), Hex(0xB83A38), Hex(0xF0C060), Hex(0x2E7A7A), true); break;
            }
            // And one by the bed, for cold mornings.
            var bed = HomeRooms.PlanFor(HomeRooms.Keys[who]).Things.First(t => t.Id == "home_bed");
            int bx = bed.X * 16 + 16, by = (bed.Y + 1) * 16 + 7;
            RoundRug(c, bx, by, 15, 5.4f, who switch { 0 => new[] { Hex(0xFBF6E8), Hex(0xE8E0CC) }, 1 => new[] { Hex(0xE8B0A0), Cream }, 2 => new[] { Hex(0xF2F0EC), Hex(0xD8D8E0) }, _ => new[] { Hex(0xE8A848), Hex(0x4A8A86) } });
            if (who == 0) for (int i = 0; i < 26; i++) Petal(c, InL + 6 + (int)(H(i, 1, 911) * 224), FloorY + 8 + (int)(H(i, 2, 911) * 98), Blooms(i % 3)[i % 5]);
            if (who == 1) for (int i = 0; i < 70; i++) { int x = 30 + (int)(H(i, 1, 912) * 70), y = 66 + (int)(H(i, 2, 912) * 26); c.Set(x, y, Color.Lerp(c.Get(x, y), Flour, 0.6f)); }
            DoorMat(c, who switch { 0 => Hex(0x6E8E62), 1 => Hex(0xA8685A), 2 => Hex(0x4A5C8A), _ => Hex(0xA8783A) });
        }

        internal static void PaintHomeWalls(Canvas c, int who)
        {
            for (int y = WallTopY; y < FloorY; y++)
                for (int x = InL; x < InR; x++)
                {
                    float n = H(x, y, 921), blot = Noise.Smooth(x * 0.07f, y * 0.12f, 923);
                    Color p;
                    switch (who)
                    {
                        case 0: p = Lit(Hex(0xDCE8C4), 0.96f + blot * 0.07f); break;
                        case 1: p = Lit(Hex(0xF6E6CC), 0.95f + blot * 0.08f - (n < 0.03f ? 0.05f : 0)); break;
                        case 2:
                            // Dusk: darker towards the beam, with stars stencilled on it.
                            p = Color.Lerp(Hex(0x465694), Hex(0x8494C8), (y - WallTopY) / 30f);
                            int sx = (x + y / 9 % 2 * 9) % 18, sy = y % 9;
                            if (sx == 6 && sy == 4) p = Hex(0xF6E6A0); else if (sx == 14 && sy == 2 && H(x / 18, y / 9, 925) < 0.6f) p = Hex(0xC4CCEC);
                            break;
                        default: p = Lit(Hex(0xE09468), 0.95f + blot * 0.09f); break;
                    }
                    c.Set(x, y, p);
                }
            const int rail = 37;
            switch (who)
            {
                case 0:
                {
                    // White boards to the height of a chair, and vines painted up from them by hand.
                    Wainscot(Hex(0xF6F2E2));
                    foreach (var (vx, seed) in new[] { (50, 1), (94, 2), (114, 3), (147, 4), (220, 5), (243, 6) })
                        for (int i = 0; i < 24; i++)
                        {
                            int y = rail - 1 - i, x = vx + (int)MathF.Round(2.6f * MathF.Sin(i * 0.36f + seed)); if (y < WallTopY + 3) break;
                            c.Set(x, y, Hex(0x7EA868)); if (i % 4 == 1) { c.Set(x + 1, y, Hex(0x9CC47E)); c.Set(x + 2, y - 1, Hex(0x9CC47E)); } if (i % 4 == 3) { c.Set(x - 1, y, Hex(0x8AB46E)); c.Set(x - 2, y - 1, Hex(0x8AB46E)); }
                            if (i % 8 == 5) Bloom(c, x + 2, y, seed % 2 == 0 ? Hex(0xF08AB0) : Hex(0xF2B83A));
                        }
                    break;
                }
                case 1:
                    foreach (int x in new[] { InL, 78, 110, 162, 206, InR - 5 }) { c.Rect(x, WallTopY, 4, FloorY - WallTopY, Hex(0x8A5A3A)); c.VLine(x, WallTopY, FloorY - 1, Hex(0xB07C52)); c.VLine(x + 3, WallTopY, FloorY - 1, Hex(0x5E3A26)); for (int y = WallTopY; y < FloorY; y++) Shade(c, x + 4, y, 0.88f); }
                    // Hearts stencilled between the timbers.
                    for (int x = InL + 9; x < InR - 8; x += 11) { if (H(x, 1, 927) < 0.2f) continue; c.Set(x - 1, 41, Hex(0xD87A6A)); c.Set(x + 1, 41, Hex(0xD87A6A)); c.HLine(x - 1, x + 1, 42, Hex(0xD87A6A)); c.Set(x, 43, Hex(0xD87A6A)); }
                    break;
                case 2: Wainscot(Hex(0xE6E8F0)); break;
                default:
                    // A band of leaves and birds, the way they paint them where she comes from.
                    for (int x = InL; x < InR; x++)
                    {
                        int k = (x - InL) % 14; c.Set(x, 34, Hex(0x7A2A2E)); c.Set(x, 44, Hex(0x7A2A2E)); for (int y = 35; y < 44; y++) c.Set(x, y, Hex(0xF2DCB0));
                        if (k is 6 or 7) c.Set(x, 36, Hex(0xC8463C)); if (k is >= 5 and <= 8) c.Rect(x, 37, 1, 2, k is 5 or 8 ? Hex(0xC8463C) : Hex(0xF0B040)); if (k is 6 or 7) { c.Set(x, 39, Hex(0xC8463C)); c.VLine(x, 40, 42, Hex(0x4E7E4A)); }
                        if (k is 3 or 10) c.VLine(x, 38, 41, Hex(0x5E9A56)); if (k is 4 or 9) c.VLine(x, 40, 42, Hex(0x5E9A56)); if (k is 0 or 13) c.VLine(x, 39, 40, Hex(0x2E7A7A));
                    }
                    break;
            }
            void Wainscot(Color wood)
            {
                c.Rect(InL, rail, InR - InL, FloorY - rail, wood);
                for (int x = InL; x < InR; x++) { int k = (x - InL) % 8; for (int y = rail + 2; y < FloorY - 2; y++) if (k == 7) Shade(c, x, y, 0.8f); }
                c.HLine(InL, InR - 1, rail, Lit(wood, 1.2f)); c.HLine(InL, InR - 1, rail + 1, Lit(wood, 0.74f)); for (int x = InL; x < InR; x++) Shade(c, x, rail - 1, 0.9f);
            }
            var (top, front) = who switch { 0 => (Hex(0x5E7050), Hex(0x8AA072)), 1 => (Hex(0x5E3A28), Hex(0x8A5638)), 2 => (Hex(0x2E3656), Hex(0x4E5C8A)), _ => (Hex(0x4E2422), Hex(0x84403A)) };
            Enclose(c, top, front, who switch { 0 => Hex(0xDCD8C6), 2 => Hex(0xC8CCDA), _ => Lit(front, 0.8f) });
            PaintHomeHangings(c, who);
        }

        static void PaintHomeHangings(Canvas c, int who)
        {
            void Shadow(int x, int y, int w, int h) { for (int yy = y + 1; yy <= y + h; yy++) for (int xx = x + 1; xx <= x + w; xx++) Shade(c, xx, yy, 0.8f); }
            void Frame(int x, int y, int w, int h, Color wood, Color paper) { Shadow(x, y, w, h); c.Rect(x, y, w, h, wood); c.HLine(x, x + w - 1, y, Lit(wood, 1.3f)); c.VLine(x + w - 1, y, y + h - 1, Lit(wood, 0.7f)); c.HLine(x, x + w - 1, y + h - 1, Lit(wood, 0.6f)); c.Rect(x + 1, y + 1, w - 2, h - 2, paper); }
            switch (who)
            {
                case 0:
                {
                    // Bunches drying from the beam over the kitchen, and pressed flowers under glass.
                    foreach (var (x, a) in new[] { (150, Hex(0x9A7AC0)), (156, Hex(0xE8B04A)) })
                    {
                        c.VLine(x, WallTopY, 12, Hex(0x8A6A3A));
                        for (int y = 13; y < 23; y++) { int half = y < 16 ? 1 : 1 + (y - 14) / 4; for (int xx = x - half; xx <= x + half; xx++) c.Set(xx, y, H(xx, y, 931) < 0.4f ? Lit(a, 1.25f) : H(xx, y, 933) < 0.3f ? GreenD : a); }
                        c.HLine(x - 1, x + 1, 15, Hex(0xC0483A));
                    }
                    break;
                }
                case 1:
                {
                    // Copper moulds: a fish, a heart and a ring; and a gingerbread heart from the fair on its ribbon.
                    foreach (var (x, kind) in new[] { (210, 0), (218, 1) })
                    {
                        Shadow(x, 14, 6, 6); c.Ball(x + 3, 17, 3.4f, 3.2f, Lit(Copper, 1.4f), Copper, Lit(Copper, 0.7f)); if (kind == 1) { c.Set(x + 3, 17, Lit(Copper, 0.5f)); c.Set(x + 2, 17, Lit(Copper, 0.5f)); }
                    }
                    int h = 213; c.Line(h, 23, h + 3, 21, Hex(0xE8584E)); c.Line(h + 3, 21, h + 6, 23, Hex(0xE8584E));
                    Shadow(h - 1, 24, 8, 7); foreach (var (y, x0, x1) in new[] { (24, 0, 2), (24, 5, 7), (25, -1, 8), (26, -1, 8), (27, -1, 8), (28, 0, 7), (29, 1, 6), (30, 2, 5), (31, 3, 4) }) c.HLine(h + x0, h + x1, y, Hex(0xA86434));
                    c.HLine(h + 1, h + 6, 27, White); c.Set(h, 25, White); c.Set(h + 7, 25, White); c.Set(h + 3, 30, White); c.Set(h + 4, 30, White);
                    break;
                }
                case 2:
                {
                    // Her chart of the stars: nineteen years of it, and one corner that's still bare.
                    Frame(204, 11, 48, 23, Hex(0x8A6A4A), Hex(0xF2E8CC));
                    for (int y = 12; y < 33; y++) for (int x = 205; x < 251; x++) { if (x > 240 && y < 19) continue; if (H(x, y, 941) < 0.05f) c.Set(x, y, Hex(0xE4D6B0)); }
                    void Ring(float r) { for (int i = 0; i < 90; i++) { float a = i * MathF.Tau / 90; int x = (int)(226 + r * 1.9f * MathF.Cos(a)), y = (int)(22.5f + r * MathF.Sin(a)); if (x > 240 && y < 19 || i % 3 == 0) continue; if (x is > 205 and < 250 && y is > 12 and < 32) c.Set(x, y, Hex(0xC8B488)); } }
                    Ring(4); Ring(9);
                    var stars = new (int X, int Y)[] { (209, 15), (213, 17), (217, 15), (221, 18), (223, 23), (229, 24), (230, 18), (210, 27), (214, 25), (218, 29), (235, 28), (240, 25), (245, 28), (236, 14), (232, 30), (246, 23) };
                    foreach (var (a, b) in new[] { (0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (6, 3), (7, 8), (8, 9), (10, 11), (11, 12) }) c.Line(stars[a].X, stars[a].Y, stars[b].X, stars[b].Y, Hex(0x9AA4C8));
                    foreach (var (x, y) in stars) { c.Set(x, y, Hex(0x2E3A6E)); c.Set(x + 1, y, Hex(0x5A68A8)); }
                    c.Rect(242, 13, 7, 5, Hex(0xFBF6E6)); c.Set(248, 13, Hex(0xC0392B));
                    // A paper moon on a thread.
                    c.VLine(72, WallTopY, 14, Hex(0xC4CCEC)); c.Ellipse(72, 19, 4.4f, 4.4f, Hex(0xF8ECC0)); c.Ellipse(74.4f, 18, 3.8f, 3.8f, Hex(0x5464A2)); c.Set(76, 24, Hex(0xF6E6A0)); c.Set(71, 27, Hex(0xF6E6A0));
                    break;
                }
                default:
                {
                    // Paper lanterns along the beam, and a bill for a concert.
                    foreach (var (x, col) in new[] { (132, Hex(0xE8584E)), (212, Hex(0x3E8A8A)), (219, Hex(0xF0B040)) })
                    {
                        c.VLine(x, WallTopY, 11, Hex(0x5A3A2A)); c.Ball(x + 0.5f, 15, 3.4f, 3.6f, Lit(col, 1.4f), Lit(col, 1.1f), Lit(col, 0.8f)); c.HLine(x - 1, x + 1, 11, IronLo); c.HLine(x - 1, x + 1, 19, IronLo); c.Set(x, 20, BrassHi); c.VLine(x, 13, 17, Lit(col, 1.5f));
                    }
                    Frame(136, 13, 8, 18, Hex(0xE8D8B0), Hex(0xF6EAC8)); c.HLine(138, 141, 15, Hex(0xC8303A)); c.HLine(137, 142, 17, IronLo); c.Ellipse(139.5f, 22, 1.8f, 2, Hex(0xB4562A)); c.VLine(139, 18, 22, Hex(0x5A3A26)); c.HLine(138, 141, 27, Hex(0x8A7A60)); c.HLine(138, 140, 29, Hex(0x8A7A60));
                    break;
                }
            }
        }

        internal static void PaintHomeWindows(Canvas c, int who)
        {
            var (frame, cloth) = who switch { 0 => (Hex(0xF6F2E2), Hex(0xF2C84E)), 1 => (Hex(0xA06C46), Hex(0x4E7EA4)), 2 => (Hex(0xE6E8F0), Hex(0x2E3A6E)), _ => (Hex(0x7A3A2E), Hex(0x2E7A7A)) };
            var all = HomeWindows(who);
            for (int i = 0; i < all.Length; i++)
            {
                var r = all[i]; Window(c, r, frame, cloth, who == 1);
                if (who == 0 && r.Width > 20) for (int k = 0; k < 2; k++) Potted(c, r.X + 3 + k * 11, r.Bottom + 1, 7, k == 0 ? Terra : Hex(0x6A9AC0), Blooms(k)[k + 1], 951 + k, 3);
                else if (who == 1 && i == 1) { RoundLoaf(c, r.X + 4, r.Bottom, 9); Potted(c, r.X + 18, r.Bottom + 1, 7, Terra, Hex(0xE8584E), 953, 3); }
                else if (who == 3 && i == 1) { c.Ball(r.X + 7, r.Bottom - 2, 2.4f, 2.6f, BrassHi, Brass, BrassLo); Potted(c, r.X + 13, r.Bottom + 1, 7, Hex(0x2E7A7A), Hex(0xE8584E), 954, 3); }
                // The lamp that stands in Ilse's window, every night.
                else if (who == 2) { int x = r.X + 19; c.Rect(x, r.Bottom - 6, 5, 6, Color.Lerp(Pane, FlameL, 0.6f)); c.VLine(x + 2, r.Bottom - 4, r.Bottom - 2, FlameM); c.Set(x + 2, r.Bottom - 5, FlameL); c.HLine(x - 1, x + 5, r.Bottom, Brass); c.HLine(x, x + 4, r.Bottom - 7, BrassHi); c.Set(x + 2, r.Bottom - 8, Brass); }
            }
        }
    }
}
