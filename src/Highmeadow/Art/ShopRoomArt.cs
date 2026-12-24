using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The rooms the shops are in, each painted whole: a beam, the back wall with its windows and what
/// hangs on it, the floor with its rug, and the other walls seen from above. The panes are left
/// clear, for the sky to be drawn behind them.
/// </summary>
public static partial class Sprites
{
    /// <summary>How many colourings each kind of shop has.</summary>
    public const int ShopLooks = 2;

    static readonly PaintedCache ShopRoomsPainted = new(10);

    static string ShopKey(VillagerRole role, bool mirrored, int look, int rank) => $"{(int)role}{(mirrored ? 'm' : 'n')}{look}r{rank}";

    /// <summary>The picture of a shop's room, painted when it's first wanted.</summary>
    public static Sprite ShopRoom(VillagerRole role, bool mirrored, int look, int rank)
    {
        var key = ShopKey(role, mirrored, look, rank);
        return ShopRoomsPainted.TryGet(key, out var had) ? had : ShopRoomsPainted.Keep(_gd, key, PaintShopRoom(role, mirrored, look, rank));
    }

    public static bool HasShopRoom(string key) => ShopRoomsPainted.Has(key);
    public static void KeepShopRoom(string key, Canvas picture) => ShopRoomsPainted.Keep(_gd, key, picture);
    public static string ShopRoomKey(VillagerRole role, bool mirrored, int look, int rank) => ShopKey(role, mirrored, look, rank);

    const int RoomW = ShopRooms.Width * 16, RoomH = ShopRooms.Height * 16;

    /// <summary>The panes of a shop's windows, in pixels from the room's top left.</summary>
    public static Rectangle[] ShopWindows(VillagerRole role, bool mirrored)
    {
        var panes = role switch
        {
            VillagerRole.Baker => new[] { new Rectangle(100, 15, 24, 19) },
            VillagerRole.Smith => new[] { new Rectangle(228, 16, 22, 12) },
            VillagerRole.Florist => new[] { new Rectangle(99, 14, 26, 24), new Rectangle(212, 14, 22, 15) },
            VillagerRole.Fisher => new[] { new Rectangle(113, 17, 14, 14), new Rectangle(230, 15, 20, 15) },
            VillagerRole.Butcher => new[] { new Rectangle(69, 13, 22, 10), new Rectangle(213, 15, 22, 17) },
            VillagerRole.Seeds => new[] { new Rectangle(99, 13, 26, 16) },
            _ => new[] { new Rectangle(115, 14, 26, 21) },
        };
        return mirrored ? panes.Select(p => new Rectangle(RoomW - p.Right, p.Y, p.Width, p.Height)).ToArray() : panes;
    }

    /// <summary>The middle of the shop's clock, in pixels from the room's top left.</summary>
    public static Point ShopClock(VillagerRole role, bool mirrored)
    {
        var p = role switch
        {
            VillagerRole.Baker => new Point(208, 24),
            VillagerRole.Smith => new Point(88, 26),
            VillagerRole.Florist => new Point(200, 26),
            VillagerRole.Fisher => new Point(216, 24),
            VillagerRole.Butcher => new Point(104, 25),
            VillagerRole.Seeds => new Point(136, 25),
            _ => new Point(216, 25),
        };
        return mirrored ? new Point(RoomW - 1 - p.X, p.Y) : p;
    }

    internal static Canvas PaintShopRoom(VillagerRole role, bool mirrored, int look, int rank)
    {
        var c = new Canvas(RoomW, RoomH);
        Shop.PaintFloor(c, role, look, mirrored);
        Shop.PaintRug(c, role, look);
        Shop.PaintRunner(c, rank);
        Shop.PaintWalls(c, role, look);
        Shop.PaintHangings(c, role, look, mirrored);
        foreach (var pane in ShopWindows(role, mirrored)) Shop.PaintWindow(c, pane, role, look);
        Shop.PaintClock(c, ShopClock(role, mirrored), role);
        Shop.PaintFinery(c, role, rank);
        return c;
    }

    static partial class Shop
    {
        // The beam runs along rows 0 to 8, the wall from 9 to 47, the floor from 48 to 159.
        const int WallTopY = 9, FloorY = ShopRooms.FloorTop * 16, FloorEnd = (ShopRooms.Height - 1) * 16, InL = 16, InR = RoomW - 16;
        const int DoorL = 128, DoorR = 144;

        /// <summary>The timber round the top of the walls: the frame of the whole picture.</summary>
        static (Color Top, Color Front) Beam(VillagerRole role) => role switch
        {
            VillagerRole.Baker => (Hex(0x5E3A28), Hex(0x8A5638)),
            VillagerRole.Smith => (Hex(0x3A322E), Hex(0x5A4A40)),
            VillagerRole.Florist => (Hex(0x5A7058), Hex(0xE8E4D4)),
            VillagerRole.Fisher => (Hex(0x34506E), Hex(0x5E84A8)),
            VillagerRole.Butcher => (Hex(0x5A2A2A), Hex(0x8E3A38)),
            VillagerRole.Seeds => (Hex(0x6A4A2A), Hex(0xA87A48)),
            _ => (Hex(0x4A3424), Hex(0x7A5534)),
        };

        // ───────────────────────── Floors ─────────────────────────

        internal static void PaintFloor(Canvas c, VillagerRole role, int look, bool mirrored)
        {
            for (int y = FloorY; y < RoomH; y++)
                for (int x = InL; x < InR; x++)
                {
                    if (y >= FloorEnd && (x < DoorL || x >= DoorR)) continue;
                    c.Set(x, y, FloorAt(role, look, x, y));
                }
            // Soot by the forge, flour by the oven, sawdust at the butcher's, earth in the seed shop.
            int Side(int x) => mirrored ? RoomW - 1 - x : x;
            for (int y = FloorY; y < FloorEnd; y++)
                for (int x = InL; x < InR; x++)
                {
                    int ux = Side(x);
                    float n = H(x, y, 601);
                    switch (role)
                    {
                        case VillagerRole.Smith:
                            float soot = 1 - MathF.Sqrt((ux - 56) * (ux - 56) + (y - 70) * (y - 70) * 2.4f) / 80f;
                            if (soot > 0) Shade(c, x, y, 1 - soot * 0.34f);
                            if (soot > 0.35f && n < 0.012f) c.Set(x, y, n < 0.005f ? Hex(0xF0A050) : Hex(0xB8502A));
                            break;
                        case VillagerRole.Baker:
                            if (n < 0.16f * Math.Max(0, 1 - MathF.Abs(ux - 160) / 60f) && y < 92) c.Set(x, y, Color.Lerp(c.Get(x, y), Flour, 0.55f));
                            break;
                        case VillagerRole.Butcher:
                            if (n < 0.05f && y > 98) c.Set(x, y, Color.Lerp(c.Get(x, y), Hex(0xD8B074), 0.65f));
                            break;
                        case VillagerRole.Seeds:
                            if (n < 0.012f) c.Set(x, y, n < 0.004f ? Hex(0xE8C860) : Soil);
                            break;
                        case VillagerRole.Florist:
                            if (n < 0.0022f) Petal(c, x, y, Blooms(look * 2)[(x + y) % 5]);
                            break;
                    }
                }
        }

        static void Petal(Canvas c, int x, int y, Color col) { c.Set(x, y, col); c.Set(x + 1, y, Lit(col, 1.2f)); }

        static Color FloorAt(VillagerRole role, int look, int x, int y)
        {
            float grain = H(x / 4, y, 611);
            switch (role)
            {
                case VillagerRole.Baker:
                {
                    // Big clay tiles, two warm colours in a check, worn paler down the middle.
                    int tx = x / 16, ty = y / 16, ix = x % 16, iy = y % 16;
                    if (ix == 15 || iy == 15) return Hex(0x94684A);
                    var a = (tx + ty) % 2 == 0 ? (look == 0 ? Hex(0xC4865E) : Hex(0xB87A5E)) : Hex(0xDDB488);
                    a = Lit(a, 0.97f + H(tx, ty, 613) * 0.07f);
                    return ix == 0 || iy == 0 ? Lit(a, 1.12f) : ix == 14 || iy == 14 ? Lit(a, 0.93f) : H(x, y, 615) < 0.04f ? Lit(a, 0.93f) : a;
                }
                case VillagerRole.Smith:
                {
                    // Uneven flagstones.
                    int row = y / 12, off = (int)(H(row, 0, 617) * 18), ix = (x + off) % 22, iy = y % 12, k = (x + off) / 22;
                    bool half = H(k, row, 619) < 0.4f;
                    if (iy == 11 || ix == 21 || (half && ix == 10)) return Hex(0x4A4442);
                    var s = Lit(look == 0 ? Hex(0x8A8078) : Hex(0x7E7E84), 0.92f + H(k * 2 + (half && ix > 10 ? 1 : 0), row, 621) * 0.16f);
                    return iy == 0 || ix == 0 ? Lit(s, 1.1f) : iy == 10 ? Lit(s, 0.9f) : H(x, y, 623) < 0.05f ? Lit(s, 0.9f) : s;
                }
                case VillagerRole.Florist:
                {
                    // Pale tiles with a little green lozenge where the corners meet.
                    int ix = x % 16, iy = y % 16, d = Math.Min(ix, 16 - ix) + Math.Min(iy, 16 - iy);
                    if (d < 3) return look == 0 ? Hex(0x86B088) : Hex(0xC890A4);
                    if (d == 3 || ix == 0 || iy == 0) return Hex(0xC6C2AE);
                    return Lit(Hex(0xE6E0CC), 0.97f + H(x / 16, y / 16, 625) * 0.06f);
                }
                case VillagerRole.Butcher:
                {
                    int ix = x % 12, iy = y % 12, d = Math.Min(ix, 12 - ix) + Math.Min(iy, 12 - iy);
                    if (d < 3) return look == 0 ? Hex(0xB4544C) : Hex(0x5E7488);
                    if (d == 3 || ix == 0 || iy == 0) return Hex(0xB4AEA2);
                    return Lit(Hex(0xDAD5C8), 0.97f + H(x / 12, y / 12, 627) * 0.06f);
                }
                default:
                {
                    // Boards, their ends staggered: bleached at the tackle shop, honey-coloured at the others.
                    var wood = role switch
                    {
                        VillagerRole.Fisher => look == 0 ? Hex(0xB4A488) : Hex(0xA89C8C),
                        VillagerRole.Seeds => look == 0 ? Hex(0xCB9C64) : Hex(0xC08E5E),
                        _ => look == 0 ? Hex(0xA87444) : Hex(0x9A6840),
                    };
                    int bh = role == VillagerRole.Fisher ? 10 : 8, row = y / bh, iy = y % bh, off = (int)(H(row, 3, 629) * 60), len = 58, ix = (x + off) % len;
                    if (iy == bh - 1) return Lit(wood, 0.62f);
                    if (ix == 0) return Lit(wood, 0.68f);
                    var b = Lit(wood, 0.93f + H((x + off) / len, row, 631) * 0.13f);
                    if (iy == 0) return Lit(b, 1.12f);
                    if ((ix == 2 || ix == len - 3) && (iy == 2 || iy == bh - 3)) return Lit(wood, 0.6f);
                    return grain < 0.14f ? Lit(b, 0.93f) : grain > 0.95f ? Lit(b, 1.06f) : b;
                }
            }
        }

        // ───────────────────────── Rugs ─────────────────────────

        /// <summary>A woven rug: a border, and lozenges along its middle.</summary>
        static void WovenRug(Canvas c, int cx, int cy, int w, int h, Color edge, Color main, Color band, Color dot, bool fringe)
        {
            int x0 = cx - w / 2, y0 = cy - h / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                    int dx = Math.Abs(x - w / 2), dy = Math.Abs(y - h / 2);
                    var col = e < 2 ? edge : e < 5 ? band : e == 5 ? edge : main;
                    if (e is 3 && (x + y) % 4 == 0) col = main;
                    if (e > 6)
                    {
                        // Lozenges along the middle.
                        int lx = (dx + 10) % 20 - 10, l = Math.Abs(lx) + dy;
                        if (l is 6 or 7) col = band;
                        else if (l < 3) col = dot;
                        else if (l == 4) col = edge;
                        else if ((x + y * 3) % 13 == 0) col = Color.Lerp(main, band, 0.35f);
                    }
                    c.Set(x0 + x, y0 + y, (x + y) % 2 == 0 ? col : Lit(col, 0.95f));
                }
            if (fringe) for (int y = 0; y < h; y += 2) { c.Set(x0 - 1, y0 + y, band); c.Set(x0 - 2, y0 + y, Lit(band, 0.9f)); c.Set(x0 + w, y0 + y, band); c.Set(x0 + w + 1, y0 + y, Lit(band, 0.86f)); }
            for (int x = 0; x < w; x++) Shade(c, x0 + x, y0 + h, 0.76f);
        }

        /// <summary>A round rug, plaited in rings from the middle out.</summary>
        static void RoundRug(Canvas c, int cx, int cy, float rx, float ry, params Color[] rings)
        {
            for (int y = (int)(cy - ry); y <= cy + ry; y++)
                for (int x = (int)(cx - rx); x <= cx + rx; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 1) continue;
                    var col = rings[Math.Min(rings.Length - 1, (int)(d * rings.Length))];
                    float turn = MathF.Atan2(dy, dx) * 14 + d * 20;
                    c.Set(x, y, (int)MathF.Floor(turn) % 2 == 0 ? col : Lit(col, 0.92f));
                }
            for (int x = (int)(cx - rx * 0.86f); x <= cx + rx * 0.86f; x++) { float dx = (x + 0.5f - cx) / rx; Shade(c, x, (int)(cy + ry * MathF.Sqrt(1 - dx * dx)) + 1, 0.8f); }
        }

        /// <summary>The mat at the door.</summary>
        static void DoorMat(Canvas c, Color mat)
        {
            for (int y = 161; y < 173; y++)
                for (int x = DoorL + 1; x < DoorR - 1; x++)
                    c.Set(x, y, y is 161 or 172 || x == DoorL + 1 || x == DoorR - 2 ? Lit(mat, 0.62f) : (x + y) % 2 == 0 ? mat : Lit(mat, 1.16f));
        }

        internal static void PaintRug(Canvas c, VillagerRole role, int look)
        {
            const int cx = 136, cy = 128;
            void Woven(int w, int h, Color edge, Color main, Color band, Color dot, bool fringe) => WovenRug(c, cx, cy, w, h, edge, main, band, dot, fringe);
            void Round(float rx, float ry, params Color[] rings) => RoundRug(c, cx, cy, rx, ry, rings);
            switch (role)
            {
                case VillagerRole.Baker:
                    var warm = look == 0 ? Hex(0xB8483A) : Hex(0x4E7EA4);
                    Round(43, 17, Cream, warm, Hex(0xE8C07A), Cream, warm, Hex(0xE8C07A), warm);
                    break;
                case VillagerRole.Smith:
                    // Dark and hard-wearing, with a burn or two.
                    Woven(80, 28, Hex(0x2E2A2C), look == 0 ? Hex(0x6E3A2E) : Hex(0x3E4A5E), Hex(0xA08A6A), Hex(0xD08A3A), true);
                    foreach (var (dx, dy) in new[] { (-24, 6), (17, -7), (29, 5) }) { c.Set(cx + dx, cy + dy, Hex(0x1E1A1A)); c.Set(cx + dx + 1, cy + dy, Hex(0x2A2220)); c.Set(cx + dx, cy + dy + 1, Hex(0x2A2220)); }
                    break;
                case VillagerRole.Florist:
                    Round(40, 17, Hex(0xF6EFD8), Hex(0xF2C84E), Hex(0xF6EFD8), look == 0 ? Hex(0x9CC48E) : Hex(0xE8A8BC), look == 0 ? Hex(0x9CC48E) : Hex(0xE8A8BC), Hex(0xF6EFD8), look == 0 ? Hex(0x6E9E68) : Hex(0xC87A94));
                    break;
                case VillagerRole.Fisher:
                    Round(41, 16, Hex(0xD8C496), Hex(0xC4AC78), Hex(0xD8C496), look == 0 ? Hex(0x4E7EB0) : Hex(0xB85248), Hex(0xD8C496), Hex(0xC4AC78), Hex(0xAA9260));
                    break;
                case VillagerRole.Butcher:
                    break;
                case VillagerRole.Seeds:
                    Woven(84, 32, look == 0 ? Hex(0x5E7E3E) : Hex(0x9A5A2E), Hex(0xE0C890), Hex(0xCDB074), look == 0 ? Hex(0x7EA050) : Hex(0xD8823E), false);
                    break;
                default:
                    if (look == 0) Woven(92, 36, Hex(0x6E2024), Hex(0xA8343A), Hex(0xE0B25A), Hex(0x2E5A7A), true);
                    else Woven(92, 36, Hex(0x24405E), Hex(0x3A648C), Hex(0xE4C880), Hex(0xB8443C), true);
                    break;
            }
            DoorMat(c, role switch { VillagerRole.Florist => Hex(0x6E8E62), VillagerRole.Butcher => Hex(0x7A3230), VillagerRole.Fisher => Hex(0x4A6888), _ => Hex(0x8A6A42) });
        }

        // ───────────────────────── Walls ─────────────────────────

        internal static void PaintWalls(Canvas c, VillagerRole role, int look)
        {
            for (int y = WallTopY; y < FloorY; y++)
                for (int x = InL; x < InR; x++)
                    c.Set(x, y, WallAt(role, look, x, y));
            // Timbers in the bakery, posts in the smithy, a rail and panelling in the others.
            int rail = 36;
            switch (role)
            {
                case VillagerRole.Baker:
                    foreach (int x in new[] { InL, 94, 126, 174, 220, InR - 5 }) { c.Rect(x, WallTopY, 4, FloorY - WallTopY, Hex(0x7A4E32)); c.VLine(x, WallTopY, FloorY - 1, Hex(0xA06C46)); c.VLine(x + 3, WallTopY, FloorY - 1, Hex(0x543422)); for (int y = WallTopY; y < FloorY; y++) Shade(c, x + 4, y, 0.86f); }
                    break;
                case VillagerRole.Smith:
                    foreach (int x in new[] { 92, 178 }) { c.Rect(x, WallTopY, 5, FloorY - WallTopY, Hex(0x5A4232)); c.VLine(x, WallTopY, FloorY - 1, Hex(0x7E5E48)); c.VLine(x + 4, WallTopY, FloorY - 1, Hex(0x38281E)); }
                    break;
                case VillagerRole.Butcher:
                    // A band of oxblood tiles.
                    for (int x = InL; x < InR; x++) for (int y = rail - 2; y < rail + 3; y++) if (c.Get(x, y) is var p && p.R > 200) c.Set(x, y, look == 0 ? Hex(0xA83C38) : Hex(0x4E6C88));
                    break;
                default:
                {
                    var wood = role switch { VillagerRole.Florist => Hex(0xF2EEDF), VillagerRole.Fisher => Hex(0xF0F0E8), VillagerRole.Seeds => Hex(0xB98850), _ => look == 0 ? Hex(0x5E7A4E) : Hex(0x7A4E3A) };
                    c.Rect(InL, rail, InR - InL, FloorY - rail, wood);
                    for (int x = InL; x < InR; x++)
                    {
                        int k = (x - InL) % 8;
                        for (int y = rail + 2; y < FloorY - 2; y++) if (k == 7) Shade(c, x, y, 0.76f); else if (k == 0) Shade(c, x, y, 1.1f);
                    }
                    c.HLine(InL, InR - 1, rail, Lit(wood, 1.24f)); c.HLine(InL, InR - 1, rail + 1, Lit(wood, 0.72f));
                    for (int x = InL; x < InR; x++) Shade(c, x, rail - 1, 0.9f);
                    break;
                }
            }
            var (top, front) = Beam(role);
            Enclose(c, top, front, role is VillagerRole.Florist or VillagerRole.Fisher ? Hex(0xD8D4C4) : Lit(front, 0.8f));
        }

        /// <summary>What every room has, whatever its walls are like: a skirting, the beam along the top, and the other walls seen from above.</summary>
        static void Enclose(Canvas c, Color top, Color front, Color skirt)
        {
            // The skirting, the shadow under the beam, and where the wall meets the floor.
            c.HLine(InL, InR - 1, FloorY - 3, Lit(skirt, 1.2f)); c.HLine(InL, InR - 1, FloorY - 2, skirt); c.HLine(InL, InR - 1, FloorY - 1, Lit(skirt, 0.5f));
            for (int x = InL; x < InR; x++)
            {
                Shade(c, x, WallTopY, 0.62f); Shade(c, x, WallTopY + 1, 0.76f); Shade(c, x, WallTopY + 2, 0.88f); Shade(c, x, WallTopY + 3, 0.95f);
                Shade(c, x, FloorY, 0.66f); Shade(c, x, FloorY + 1, 0.74f); Shade(c, x, FloorY + 2, 0.82f); Shade(c, x, FloorY + 3, 0.9f); Shade(c, x, FloorY + 4, 0.95f);
            }
            // The corners of the room are a little duskier than its middle.
            for (int y = WallTopY; y < FloorEnd; y++)
                for (int i = 0; i < 6; i++) { Shade(c, InL + i, y, 0.78f + i * 0.035f); Shade(c, InR - 1 - i, y, 0.74f + i * 0.04f); }

            // The beam, with the ends of the rafters showing under it.
            c.Rect(0, 0, RoomW, WallTopY, top);
            for (int x = 0; x < RoomW; x++) { if (H(x / 5, 1, 651) < 0.2f) for (int y = 0; y < 4; y++) Shade(c, x, y, 0.9f); }
            c.HLine(0, RoomW - 1, 4, Lit(front, 1.16f)); c.Rect(0, 5, RoomW, 3, front); c.HLine(0, RoomW - 1, 8, Lit(front, 0.56f));
            for (int x = InL + 14; x < InR - 8; x += 30)
            {
                c.Rect(x, 5, 6, 7, front); c.HLine(x, x + 5, 5, Lit(front, 1.24f)); c.VLine(x, 5, 11, Lit(front, 1.12f)); c.VLine(x + 5, 5, 11, Lit(front, 0.66f)); c.HLine(x, x + 5, 11, Lit(front, 0.6f));
                for (int i = 0; i < 6; i++) { Shade(c, x + i, 12, 0.76f); Shade(c, x + i, 13, 0.88f); }
            }

            // The side walls and the front one, seen from above: dark timber, its inner edge catching the light.
            void Post(int x, int y, int w, int h) { for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) c.Set(xx, yy, H(xx, yy / 6, 653) < 0.12f ? Lit(top, 0.86f) : top); }
            Post(0, WallTopY, InL, RoomH - WallTopY); Post(InR, WallTopY, RoomW - InR, RoomH - WallTopY);
            Post(InL, FloorEnd, DoorL - InL, 16); Post(DoorR, FloorEnd, InR - DoorR, 16);
            c.VLine(InL - 1, WallTopY, FloorEnd - 1, Lit(front, 0.7f)); c.VLine(InL - 2, WallTopY, FloorEnd, front); c.VLine(InL - 3, WallTopY, FloorEnd, Lit(front, 1.14f));
            c.VLine(InR, WallTopY, FloorEnd - 1, Lit(front, 1.18f)); c.VLine(InR + 1, WallTopY, FloorEnd, front); c.VLine(InR + 2, WallTopY, FloorEnd, Lit(front, 0.8f));
            for (int x = InL - 3; x < InR + 3; x++)
            {
                if (x >= DoorL && x < DoorR) continue;
                c.Set(x, FloorEnd, Lit(front, 1.18f)); c.Set(x, FloorEnd + 1, front); c.Set(x, FloorEnd + 2, Lit(front, 0.8f));
            }
            // The door posts, and the light under the door.
            foreach (int x in new[] { DoorL - 2, DoorR }) { c.Rect(x, FloorEnd, 2, 16, front); c.VLine(x, FloorEnd, RoomH - 1, Lit(front, 1.2f)); c.HLine(x, x + 1, FloorEnd, Lit(front, 1.3f)); }
            for (int x = DoorL; x < DoorR; x++) { c.Set(x, RoomH - 1, Lit(front, 0.5f)); c.Set(x, RoomH - 2, Lit(front, 0.7f)); }
        }

        static Color WallAt(VillagerRole role, int look, int x, int y)
        {
            float n = H(x, y, 661), blot = Noise.Smooth(x * 0.07f, y * 0.12f, 663);
            switch (role)
            {
                case VillagerRole.Baker:
                {
                    var p = look == 0 ? Hex(0xF0E0C0) : Hex(0xF2D4B4);
                    return Lit(p, 0.95f + blot * 0.09f - (n < 0.03f ? 0.05f : 0));
                }
                case VillagerRole.Smith:
                {
                    int row = y / 6, off = row % 2 * 6, ix = (x + off) % 13, iy = y % 6;
                    if (iy == 5 || ix == 12) return Hex(0x3E3836);
                    var s = Lit(look == 0 ? Hex(0x746A64) : Hex(0x686870), 0.88f + H((x + off) / 13, row, 665) * 0.22f);
                    return iy == 0 ? Lit(s, 1.12f) : iy == 4 ? Lit(s, 0.86f) : s;
                }
                case VillagerRole.Butcher:
                {
                    int row = y / 5, off = row % 2 * 5, ix = (x + off) % 10, iy = y % 5;
                    if (iy == 4 || ix == 9) return Hex(0xC4BEB2);
                    return iy == 0 || ix == 0 ? Color.White : Lit(Hex(0xF2EFE8), 0.98f + H((x + off) / 10, row, 667) * 0.04f);
                }
                case VillagerRole.Florist:
                {
                    // Papered: fine stripes and tiny sprigs.
                    var p = look == 0 ? Hex(0xD6E6CC) : Hex(0xF4DCE2);
                    if (x % 12 is 0 or 1) p = Lit(p, 1.35f);
                    int sx = x % 12 - 6, sy = (y + x / 12 % 2 * 6) % 12 - 5;
                    if (sx == 0 && sy == 0) return look == 0 ? Hex(0xE88AA8) : Hex(0xD8607E);
                    if ((sx, sy) is (0, 1) or (-1, 2) or (1, 2)) return Hex(0x8AB07A);
                    return p;
                }
                case VillagerRole.Fisher:
                {
                    // Lapped boards, painted sea-blue.
                    var p = look == 0 ? Hex(0x9CC0D4) : Hex(0xA8CCC0);
                    int iy = y % 7;
                    return iy == 6 ? Lit(p, 0.72f) : iy == 0 ? Lit(p, 1.3f) : n < 0.05f ? Lit(p, 0.94f) : p;
                }
                case VillagerRole.Seeds:
                {
                    var p = look == 0 ? Hex(0xEAD9A8) : Hex(0xDCE2B4);
                    return Lit(p, 0.95f + blot * 0.1f);
                }
                default:
                {
                    // The general store: warm paper with a broad stripe.
                    var p = look == 0 ? Hex(0xE6CF9C) : Hex(0xDCC8B0);
                    return x / 6 % 2 == 0 ? p : Lit(p, 0.9f);
                }
            }
        }

        // ───────────────────────── Windows and the clock ─────────────────────────

        internal static void PaintWindow(Canvas c, Rectangle r, VillagerRole role, int look)
        {
            var frame = role switch { VillagerRole.Baker => Hex(0xA06C46), VillagerRole.Smith => Hex(0x5A4232), VillagerRole.Seeds or VillagerRole.Trader => Hex(0x9A6A3C), _ => Hex(0xF4F2EA) };
            bool porthole = role == VillagerRole.Fisher && r.Width == r.Height;
            if (porthole)
            {
                float cx = r.Center.X, cy = r.Center.Y, rad = r.Width / 2f;
                for (int y = r.Y - 4; y < r.Bottom + 4; y++)
                    for (int x = r.X - 4; x < r.Right + 4; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d <= rad) c.Set(x, y, Color.Transparent);
                        else if (d < rad + 3) c.Set(x, y, dx + dy < -2 ? BrassHi : dx + dy > 5 ? BrassLo : Brass);
                        else if (d < rad + 4) c.Set(x, y, Lit(BrassLo, 0.7f));
                    }
                for (int i = 0; i < 8; i++) c.Set((int)(cx + (rad + 1.4f) * MathF.Cos(i * MathF.PI / 4)), (int)(cy + (rad + 1.4f) * MathF.Sin(i * MathF.PI / 4)), Lit(BrassLo, 0.8f));
                for (int i = 0; i < 5; i++) c.Set((int)cx - 4 + i, (int)cy + 1 - i, new Color(255, 255, 255, 90));
                return;
            }
            // Curtains, tied back, in the cosier shops; flower pots on the ledge at the florist's.
            var cloth = role switch
            {
                VillagerRole.Baker => look == 0 ? Hex(0xC8503E) : Hex(0x4E7EA4), VillagerRole.Seeds => look == 0 ? Hex(0x7EA050) : Hex(0xD8823E),
                VillagerRole.Trader => look == 0 ? Hex(0xA8343A) : Hex(0x3A648C), VillagerRole.Florist => Hex(0xFBF6EC), _ => default,
            };
            Window(c, r, frame, cloth, role == VillagerRole.Baker, role == VillagerRole.Smith);
            if (role == VillagerRole.Florist)
                for (int i = 0; i < r.Width / 9; i++) Potted(c, r.X + 2 + i * 9, r.Bottom + 1, 6, i % 2 == 0 ? Terra : Hex(0x6A9AC0), Blooms(i % 3)[(i * 2 + look) % 5], 671 + i, 3);
            else if (role is VillagerRole.Baker or VillagerRole.Seeds && r.Height > 14)
                Potted(c, r.Center.X - 3, r.Bottom + 1, 6, Terra, role == VillagerRole.Baker ? Hex(0xE8584E) : Hex(0xF6D64A), 675, 3);
        }

        /// <summary>The frame, the panes left clear with the bars across them, a ledge, and curtains if there's cloth for them.</summary>
        internal static void Window(Canvas c, Rectangle r, Color frame, Color cloth, bool gingham = false, bool iron = false)
        {
            c.Rect(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 5, Lit(frame, 0.62f));
            c.Rect(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4, frame);
            c.HLine(r.X - 2, r.Right + 1, r.Y - 2, Lit(frame, 1.22f)); c.VLine(r.X - 2, r.Y - 2, r.Bottom + 1, Lit(frame, 1.12f)); c.VLine(r.Right + 1, r.Y - 1, r.Bottom + 1, Lit(frame, 0.76f));
            c.Rect(r.X, r.Y, r.Width, r.Height, Color.Transparent);
            int bars = r.Width > 18 ? 2 : 1;
            if (iron)
                for (int x = r.X + 4; x < r.Right - 1; x += 5) { c.VLine(x, r.Y, r.Bottom - 1, IronLo); c.VLine(x + 1, r.Y, r.Bottom - 1, Iron); }
            else
            {
                for (int i = 1; i <= bars; i++) { int x = r.X + r.Width * i / (bars + 1); c.VLine(x, r.Y, r.Bottom - 1, Lit(frame, 0.9f)); }
                if (r.Height > 12) c.HLine(r.X, r.Right - 1, r.Y + r.Height / 2, Lit(frame, 0.9f));
            }
            // Its shade along the top and left, and a slant of light on the glass.
            c.HLine(r.X, r.Right - 1, r.Y, new Color(30, 24, 40, 90));
            c.VLine(r.X, r.Y + 1, r.Bottom - 1, new Color(30, 24, 40, 60));
            for (int i = 0; i < Math.Min(r.Height - 3, 11); i++)
                foreach (int o in new[] { 5, 6, 15 })
                {
                    int x = r.X + o + r.Height / 2 - i, y = r.Y + 2 + i;
                    if (x > r.X && x < r.Right && c.Get(x, y).A == 0) c.Set(x, y, new Color(255, 255, 255, 58));
                }
            Ledge(c, r.X - 4, r.Right + 3, r.Bottom + 1, frame, Lit(frame, 0.8f), 1);

            if (cloth != default)
            {
                for (int side = 0; side < 2; side++)
                    for (int y = r.Y - 1; y < r.Bottom + 1; y++)
                    {
                        float t = (y - r.Y) / (float)r.Height;
                        int w = (int)(t < 0.62f ? 7.5f - t * 6 : 3.6f + (t - 0.62f) * 3);
                        for (int i = 0; i < w; i++)
                        {
                            int x = side == 0 ? r.X - 2 + i : r.Right + 1 - i;
                            var col = i % 3 == 2 ? Lit(cloth, 0.78f) : i % 3 == 0 ? Lit(cloth, 1.14f) : cloth;
                            if (gingham && (y / 2 + i / 2) % 2 == 0) col = Color.Lerp(col, Cream, 0.6f);
                            if (Math.Abs(t - 0.62f) < 0.035f) col = BrassHi;
                            c.Set(x, y, col);
                        }
                    }
                c.HLine(r.X - 4, r.Right + 3, r.Y - 3, Brass); c.HLine(r.X - 4, r.Right + 3, r.Y - 2, BrassLo); c.Set(r.X - 5, r.Y - 3, BrassHi); c.Set(r.Right + 4, r.Y - 3, BrassHi);
            }
        }

        /// <summary>The clock's case and face; its hands are drawn over it, showing the time.</summary>
        internal static void PaintClock(Canvas c, Point p, VillagerRole role)
        {
            var (rim, rimHi, rimLo) = role switch
            {
                VillagerRole.Smith => (Iron, IronHi, IronLo),
                VillagerRole.Butcher or VillagerRole.Florist => (Hex(0xE8E4D8), Color.White, Hex(0xA8A294)),
                _ => (Hex(0x8A5630), Hex(0xB87E4C), Hex(0x553218)),
            };
            float cx = p.X + 0.5f, cy = p.Y + 0.5f;
            if (role == VillagerRole.Fisher)
            {
                // Set in a ship's wheel.
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4;
                    c.Line((int)(cx + 6 * MathF.Cos(a)), (int)(cy + 6 * MathF.Sin(a)), (int)(cx + 11 * MathF.Cos(a)), (int)(cy + 11 * MathF.Sin(a)), i is 0 or 1 or 2 ? rimLo : rimHi);
                    c.Set((int)(cx + 11.4f * MathF.Cos(a)), (int)(cy + 11.4f * MathF.Sin(a)), Brass);
                }
            }
            for (int y = p.Y - 9; y <= p.Y + 9; y++)
                for (int x = p.X - 9; x <= p.X + 9; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 8.4f) { if (d < 9.2f && dx + dy > 3) Shade(c, x, y, 0.78f); continue; }
                    c.Set(x, y, d > 6.2f ? (dx + dy < -3 ? rimHi : dx + dy > 4 ? rimLo : rim) : d > 5.5f ? Lit(Cream, 0.8f) : Hex(0xFBF6E8));
                }
            for (int i = 0; i < 12; i += 3) c.Set((int)MathF.Round(p.X + 4.6f * MathF.Sin(i * MathF.PI / 6)), (int)MathF.Round(p.Y - 4.6f * MathF.Cos(i * MathF.PI / 6)), Hex(0x5A4A40));
        }

        // ───────────────────────── What hangs on the walls ─────────────────────────

        internal static void PaintHangings(Canvas c, VillagerRole role, int look, bool mirrored)
        {
            int At(int x, int w) => mirrored ? RoomW - x - w : x;
            // Its shadow on the wall behind something w across and h high.
            void Shadow(int x, int y, int w, int h) { for (int yy = y + 1; yy <= y + h; yy++) for (int xx = x + 1; xx <= x + w; xx++) Shade(c, xx, yy, 0.8f); }
            void Shelf(int x, int y, int w, Color wood)
            {
                Shadow(x, y, w, 3);
                c.HLine(x, x + w - 1, y, Lit(wood, 1.28f)); c.HLine(x, x + w - 1, y + 1, wood); c.HLine(x, x + w - 1, y + 2, Lit(wood, 0.6f));
                foreach (int bx in new[] { x + 3, x + w - 5 }) { c.Rect(bx, y + 3, 2, 3, Lit(wood, 0.7f)); }
            }
            void Chalk(int x, int y, int w, int h, int rows, Color accent)
            {
                Shadow(x, y, w, h);
                c.Rect(x, y, w, h, WoodLight); c.HLine(x, x + w - 1, y, WoodHi); c.VLine(x + w - 1, y, y + h - 1, Wood); c.HLine(x, x + w - 1, y + h - 1, WoodDark);
                c.Rect(x + 1, y + 1, w - 2, h - 2, Hex(0x2E3A34));
                c.HLine(x + w / 2 - 3, x + w / 2 + 2, y + 3, accent); c.HLine(x + w / 2 - 2, x + w / 2 + 1, y + 4, Lit(accent, 0.8f));
                for (int i = 0; i < rows; i++) { int len = 4 + (int)(H(i, x, 681) * (w - 11)); c.HLine(x + 3, x + 2 + len, y + 7 + i * 3, Hex(0xD0D8D2)); c.HLine(x + w - 5, x + w - 4, y + 7 + i * 3, Hex(0xF6E08A)); }
            }
            void Poster(int x, int y, int w, int h, Action paint) { Shadow(x, y, w, h); c.Rect(x, y, w, h, Hex(0xF4EAD0)); c.VLine(x + w - 1, y, y + h - 1, Hex(0xD0C4A4)); c.HLine(x, x + w - 1, y + h - 1, Hex(0xD0C4A4)); c.Set(x + w / 2, y, Hex(0xC0392B)); paint(); }
            void Bunting(int x0, int x1, params Color[] flags)
            {
                for (int x = x0; x < x1; x++)
                {
                    float t = (x - x0) / (float)(x1 - x0); int y = 11 + (int)MathF.Round(4 * MathF.Sin(t * MathF.PI));
                    if (c.Has(x, y)) c.Set(x, y, Hex(0x7A6A58));
                    int k = (x - x0) % 8; if (k is < 1 or > 6) continue;
                    var col = flags[(x - x0) / 8 % flags.Length]; int drop = 4 - Math.Abs(k * 2 - 7) / 2;
                    for (int i = 1; i <= drop; i++) c.Set(x, y + i, k < 3 ? Lit(col, 1.12f) : k > 5 ? Lit(col, 0.8f) : col);
                }
            }
            switch (role)
            {
                case VillagerRole.Baker:
                {
                    Bunting(At(178, 38), At(178, 38) + 38, look == 0 ? Hex(0xC0483A) : Hex(0x4E7EA4), Cream, Hex(0xE8B04A));
                    // Over the kneading table: jars on a shelf, and whisks and a ladle hung under it.
                    int s = At(131, 40); Shelf(s, 24, 40, Hex(0xA06C46));
                    Jar(c, s + 2, 23, Hex(0xE8D8A8), WoodDark); Jar(c, s + 8, 23, Hex(0x8A4A2A), WoodDark); Jar(c, s + 14, 23, Hex(0xC8303A), Cream); Carton(c, s + 21, 23, 6, 7, Hex(0x5E88A8), Cream); Bottle(c, s + 29, 23, Hex(0xE8C060), 8); Jar(c, s + 34, 23, White, WoodDark);
                    foreach (var (x, col) in new[] { (12, Metal), (19, WoodLight), (26, Copper) }) { c.VLine(s + x, 27, 33, col); c.Ellipse(s + x + 0.5f, 34, 2, 2, col); c.Set(s + x, 33, Lit(col, 1.4f)); }
                    // What there is today.
                    Chalk(At(225, 17), 16, 17, 21, 4, Hex(0xF08A78));
                    break;
                }
                case VillagerRole.Smith:
                {
                    // Crossed swords behind a shield, horseshoes, and a row of keys.
                    int s = At(130, 28) + 14;
                    Shadow(s - 9, 13, 18, 22);
                    foreach (int d in new[] { -1, 1 })
                    {
                        c.Line(s - d * 12, 13, s + d * 8, 36, MetalLight); c.Line(s - d * 12, 14, s + d * 8, 37, MetalDark);
                        c.Line(s + d * 6, 38, s + d * 11, 33, Brass); c.Line(s + d * 9, 37, s + d * 11, 40, Leather, 2);
                    }
                    var paint = look == 0 ? Hex(0xA83A30) : Hex(0x3A5EA8);
                    for (int y = 15; y < 35; y++)
                    {
                        float half = y < 25 ? 8 : 8 * MathF.Sqrt(Math.Max(0, 1 - (y - 25) * (y - 25) / 100f));
                        for (int x = (int)(s - half); x < s + half; x++) { bool rim = x < s - half + 1.5f || x > s + half - 2.5f || y == 15 || y > 32; c.Set(x, y, rim ? (x < s ? MetalLight : Metal) : x < s ? Lit(paint, 1.12f) : Lit(paint, 0.86f)); }
                    }
                    c.VLine(s - 1, 17, 31, GoldM); c.VLine(s, 17, 31, GoldD); c.HLine(s - 6, s + 5, 22, GoldM); c.HLine(s - 6, s + 5, 23, GoldD); c.Ellipse(s, 22.5f, 2.4f, 2.4f, GoldL);
                    foreach (int x in new[] { 208, 217 })
                    {
                        int hx = At(x, 7); Shadow(hx, 15, 6, 7);
                        for (int i = 0; i < 7; i++) { c.Set(hx, 14 + i, Metal); c.Set(hx + 6, 14 + i, MetalDark); c.Set(hx + 1, 14 + i, MetalLight); c.Set(hx + 5, 14 + i, Metal); }
                        c.HLine(hx + 1, hx + 5, 21, Metal); c.HLine(hx + 2, hx + 4, 22, MetalDark); c.Set(hx, 16, IronLo); c.Set(hx + 6, 18, IronLo); c.Set(hx + 3, 21, IronLo);
                    }
                    break;
                }
                case VillagerRole.Florist:
                {
                    // Baskets hung from the beam, spilling over, and dried bunches between them.
                    foreach (var (x, k) in new[] { (78, 1), (190, 3), (244, 0) })
                    {
                        int bx = At(x, 12) + 6; c.Line(bx - 5, 17, bx, 9, Wicker); c.Line(bx + 5, 17, bx, 9, Wicker);
                        c.Ellipse(bx, 19, 6, 3.2f, WickerD); c.Ellipse(bx, 18.5f, 5.6f, 2.6f, Wicker);
                        Leaves(c, bx, 17, 7.5f, 3.4f, 691 + k); foreach (int d in new[] { -6, -3, 5, 7 }) { int len = 3 + Math.Abs(d * k) % 4; for (int i = 0; i < len; i++) c.Set(bx + d, 19 + i, i % 2 == 0 ? Green : GreenL); }
                        foreach (var (dx, dy) in new[] { (-4, 16), (0, 15), (4, 17), (-1, 18) }) Bloom(c, bx + dx, dy, Blooms(look * 2)[(k + dx + 8) % 5], dx == -1);
                    }
                    break;
                }
                case VillagerRole.Fisher:
                {
                    // The biggest one anybody ever caught, on its board; and a life ring.
                    int s = At(80, 32); Shadow(s + 1, 16, 30, 13);
                    for (int y = 14; y < 29; y++) for (int x = 0; x < 32; x++) { float dx = (x - 15.5f) / 16f, dy = (y - 21) / 7.6f; if (dx * dx * dx * dx + dy * dy * dy * dy <= 1) c.Set(s + x, y, y == 14 || x < 2 ? WoodLight : y > 26 || x > 29 ? WoodDark : Wood); }
                    Fish(c, s + 3, 20, 27, Hex(0x5E8A6A), Hex(0xE0DCB0)); c.Rect(s + 11, 26, 10, 2, Brass); c.HLine(s + 12, s + 18, 26, BrassLo);
                    int rx = At(161, 14) + 7;
                    for (int y = 16; y < 32; y++) for (int x = rx - 8; x < rx + 8; x++) { float dx = x + 0.5f - rx, dy = y + 0.5f - 24, d = MathF.Sqrt(dx * dx + dy * dy); if (d is > 3.2f and < 7.4f) { bool red = MathF.Abs(MathF.Abs(dx) - MathF.Abs(dy)) < 2.4f; var col = red ? Hex(0xD8483A) : White; c.Set(x, y, dx + dy < -4 ? Lit(col, 1.15f) : dx + dy > 5 ? Lit(col, 0.76f) : col); } else if (d is >= 7.4f and < 8.4f && dx + dy > 3) Shade(c, x, y, 0.8f); }
                    break;
                }
                case VillagerRole.Butcher:
                {
                    // The chart every butcher has, and strings of garlic and peppers.
                    int s = At(180, 24);
                    Poster(s, 11, 24, 15, () =>
                    {
                        c.Rect(s + 5, 15, 13, 6, Hex(0xD88A7A)); c.Rect(s + 17, 14, 4, 4, Hex(0xD88A7A)); c.Set(s + 21, 16, Hex(0xB86A5A)); c.Set(s + 17, 13, Hex(0xB86A5A)); foreach (int lx in new[] { 6, 9, 14, 17 }) c.VLine(s + lx, 21, 22, Hex(0xB86A5A)); c.Set(s + 4, 15, Hex(0xB86A5A)); c.Set(s + 3, 16, Hex(0xB86A5A));
                        foreach (int lx in new[] { 8, 11, 14 }) c.VLine(s + lx, 15, 20, Hex(0x8A3A34)); c.HLine(s + 5, s + 17, 18, Hex(0x8A3A34));
                    });
                    int g = At(162, 12);
                    for (int i = 0; i < 6; i++) { c.Ball(g + 2.5f + i % 2 * 2, 15 + i * 3.4f, 2, 1.9f, Color.White, Hex(0xF0E8DC), Hex(0xC4B4B8)); }
                    for (int i = 0; i < 8; i++) { c.Set(g + 9 + i % 2 * 2, 13 + i * 2, Hex(0xD8382C)); c.Set(g + 9 + i % 2 * 2, 14 + i * 2, Hex(0xA02420)); c.Set(g + 10, 13 + i * 2, Hex(0x4E7A3A)); }
                    Bunting(At(208, 32), At(208, 32) + 32, look == 0 ? Hex(0xA83C38) : Hex(0x4E6C88), White);
                    break;
                }
                case VillagerRole.Seeds:
                {
                    // Bunches drying from the beam, a poster of prize vegetables, and tools on pegs.
                    foreach (var (x, a, b) in new[] { (81, Hex(0xC8A84A), Hex(0xE8D07A)), (88, Hex(0x8A6AB0), Hex(0xB89AD8)), (95, Hex(0x7E9A4E), Hex(0xA8C070)) })
                    {
                        int bx = At(x, 5); c.VLine(bx + 2, 9, 12, Hex(0x8A6A3A));
                        for (int y = 13; y < 25; y++) { int half = y < 16 ? 1 : 1 + (y - 14) / 4; for (int xx = bx + 2 - half; xx <= bx + 2 + half; xx++) c.Set(xx, y, H(xx, y, 695) < 0.4f ? b : H(xx, y, 697) < 0.2f ? Lit(a, 0.7f) : a); }
                        c.HLine(bx + 1, bx + 3, 15, Hex(0xC0483A));
                    }
                    int s = At(225, 14);
                    Poster(s, 14, 14, 20, () =>
                    {
                        c.Ball(s + 7, 23, 4.6f, 3.6f, Hex(0xFFB05A), Hex(0xF08A2E), Hex(0xC0601A)); c.VLine(s + 7, 17, 19, GreenD); c.VLine(s + 5, 21, 25, Hex(0xD0701E)); c.VLine(s + 9, 21, 25, Hex(0xD0701E));
                        c.HLine(s + 2, s + 11, 29, Hex(0x6E9A4E)); c.HLine(s + 4, s + 9, 31, Hex(0x5A5A5A));
                    });
                    break;
                }
                default:
                {
                    // The general store: a stag's-head hat rack, a map of the valley, bunting over the shelves.
                    int s = At(225, 14);
                    Poster(s, 14, 14, 19, () =>
                    {
                        c.Rect(s + 1, 16, 11, 14, Hex(0xE6D8AC)); c.Line(s + 1, 24, s + 5, 21, Hex(0x5A9AC8)); c.Line(s + 5, 21, s + 11, 26, Hex(0x5A9AC8)); foreach (var (x, y) in new[] { (3, 18), (8, 18), (9, 29), (4, 28) }) { c.Set(s + x, y, Hex(0x5E8A4A)); c.Set(s + x + 1, y, Hex(0x5E8A4A)); }
                        c.Set(s + 7, 27, Hex(0xC0392B)); c.Set(s + 6, 26, Hex(0xC0392B)); c.Set(s + 8, 26, Hex(0xC0392B)); c.Set(s + 6, 28, Hex(0xC0392B)); c.Set(s + 8, 28, Hex(0xC0392B));
                    });
                    Bunting(At(206, 48), At(206, 48) + 48, Hex(0xC0483A), Hex(0xE0B04A), Hex(0x4E8A46), Hex(0x4A74B0));
                    break;
                }
            }
        }
    }
}
