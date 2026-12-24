using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The rooms of the farmer's own houses, each painted whole: a beam, the papered wall with its windows, the floor, and
/// the other walls seen from above with the doorways to the next rooms. The panes are left clear for the sky behind them.
/// </summary>
public static partial class Sprites
{
    static readonly PaintedCache HouseRoomsPainted = new(48);

    /// <summary>Which sides of a room have a wall of their own, and which of those a doorway in them.</summary>
    public readonly record struct RoomSides(bool Left, bool Right, bool LeftDoor, bool RightDoor, bool Exit);

    const int HouseBeam = 9, HouseFloorY = HomePlans.WallRows * 16;

    /// <summary>The panes of a window, in pixels from the left end of the room's wall and the top of the room.</summary>
    public static Rectangle HousePane(RoomWindow w)
    {
        var kind = HomePlans.Window(w.Style);
        return new Rectangle(w.X * 8 - kind.W / 2, 27 - kind.H / 2, kind.W, kind.H);
    }

    /// <summary>The picture of a room, painted when it's first wanted.</summary>
    public static Sprite HouseRoom(RoomFit fit, int cols, int rows, RoomSides sides)
    {
        var key = $"{fit.Paper}|{fit.Floor}|{cols}x{rows}|{(sides.Left ? 'l' : '-')}{(sides.Right ? 'r' : '-')}{(sides.LeftDoor ? 'd' : '-')}{(sides.RightDoor ? 'd' : '-')}{(sides.Exit ? 'e' : '-')}"
            + string.Concat(fit.Windows.OrderBy(w => w.X).Select(w => $"|{w.X}{w.Style}"));
        return HouseRoomsPainted.TryGet(key, out var had) ? had : HouseRoomsPainted.Keep(_gd, key, PaintHouseRoom(fit, cols, rows, sides));
    }

    /// <summary>A little square of a wallpaper with a strip of its skirting, or of a floor, to choose by.</summary>
    public static Sprite HouseSwatch(bool floor, string id)
    {
        var key = $"swatch:{(floor ? "floor" : "paper")}:{id}";
        if (HouseRoomsPainted.TryGet(key, out var had)) return had;
        const int w = 34, h = 30;
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) c.Set(x, y, floor ? HouseFloorAt(id, x + 3, y + 48) : HousePaperAt(id, x + (id is "stars" or "sunset" ? 40 : 2), y + HouseBeam + (id == "sunset" ? 9 : 2)));
        if (!floor)
        {
            var skirt = HouseWood(id).Skirt;
            c.HLine(0, w - 1, h - 4, Lit(skirt, 1.2f)); c.Rect(0, h - 3, w, 2, skirt); c.HLine(0, w - 1, h - 1, Lit(skirt, 0.5f));
        }
        return HouseRoomsPainted.Keep(_gd, key, c);
    }

    /// <summary>How far a window's frame, sill and curtains reach out past its panes in <see cref="HouseWindow"/>.</summary>
    public const int HouseWindowRim = 7;

    /// <summary>One window by itself, with a bit of sky in it: to choose by, and to carry along the wall.</summary>
    public static Sprite HouseWindow(string style)
    {
        var key = $"window:{style}";
        if (HouseRoomsPainted.TryGet(key, out var had)) return had;
        var kind = HomePlans.Window(style);
        int w = kind.W + 2 * HouseWindowRim, h = kind.H + 2 * HouseWindowRim;
        // Painted on a wall of a colour no window has, which is then taken away.
        var none = new Color(255, 0, 255);
        var c = new Canvas(w, h);
        c.Rect(0, 0, w, h, none);
        var r = new Rectangle(HouseWindowRim, HouseWindowRim, kind.W, kind.H);
        PaintHouseWindow(c, r, style);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var col = c.Get(x, y);
                if (col.G < 40 && col.R > 90 && col.B > 90 && Math.Abs(col.R - col.B) < 70) { c.Set(x, y, Color.Transparent); continue; }
                if (col.A == 255) continue;
                var sky = y > r.Bottom - 5 ? Hex(0x82BE5C) : Color.Lerp(Hex(0x78B4E0), Hex(0xCFE8F5), (y - r.Y) / (float)r.Height);
                c.Set(x, y, Color.Lerp(sky, new Color(col.R, col.G, col.B), col.A / 255f));
            }
        return HouseRoomsPainted.Keep(_gd, key, c);
    }

    internal static Canvas PaintHouseRoom(RoomFit fit, int cols, int rows, RoomSides sides)
    {
        int inL = sides.Left ? 16 : 0, inR = inL + cols * 16, w = inR + (sides.Right ? 16 : 0), floorEnd = HouseFloorY + rows * 16, h = floorEnd + 16;
        var c = new Canvas(w, h);
        var (top, front, skirt) = HouseWood(fit.Paper);
        for (int y = HouseFloorY; y < floorEnd; y++)
            for (int x = inL; x < inR; x++) c.Set(x, y, HouseFloorAt(fit.Floor, x - inL, y));
        for (int y = HouseBeam; y < HouseFloorY; y++)
            for (int x = inL; x < inR; x++) c.Set(x, y, HousePaperAt(fit.Paper, x - inL, y));
        // The skirting, the shadow under the beam, and where the wall meets the floor.
        c.HLine(inL, inR - 1, HouseFloorY - 4, Lit(skirt, 1.22f)); c.Rect(inL, HouseFloorY - 3, inR - inL, 2, skirt); c.HLine(inL, inR - 1, HouseFloorY - 1, Lit(skirt, 0.5f));
        for (int x = inL; x < inR; x++)
        {
            for (int i = 0; i < 4; i++) Shade(c, x, HouseBeam + i, 0.64f + i * 0.1f);
            for (int i = 0; i < 5; i++) Shade(c, x, HouseFloorY + i, 0.68f + i * 0.07f);
        }
        for (int y = HouseBeam; y < floorEnd; y++)
            for (int i = 0; i < 6; i++) { Shade(c, inL + i, y, 0.8f + i * 0.034f); Shade(c, inR - 1 - i, y, 0.76f + i * 0.038f); }

        // The beam, with the ends of the rafters showing under it.
        c.Rect(0, 0, w, HouseBeam, top);
        for (int x = 0; x < w; x++) if (H(x / 5, 1, 951) < 0.2f) for (int y = 0; y < 4; y++) Shade(c, x, y, 0.9f);
        c.HLine(0, w - 1, 4, Lit(front, 1.16f)); c.Rect(0, 5, w, 3, front); c.HLine(0, w - 1, 8, Lit(front, 0.56f));
        for (int x = inL + 13; x < inR - 8; x += 32)
        {
            c.Rect(x, 5, 6, 7, front); c.HLine(x, x + 5, 5, Lit(front, 1.24f)); c.VLine(x, 5, 11, Lit(front, 1.12f)); c.VLine(x + 5, 5, 11, Lit(front, 0.66f)); c.HLine(x, x + 5, 11, Lit(front, 0.6f));
            for (int i = 0; i < 6; i++) { Shade(c, x + i, 12, 0.76f); Shade(c, x + i, 13, 0.88f); }
        }

        // The side walls and the front one, seen from above.
        void Post(int x, int y, int pw, int ph) { for (int yy = y; yy < y + ph; yy++) for (int xx = x; xx < x + pw; xx++) c.Set(xx, yy, H(xx, yy / 6, 953) < 0.12f ? Lit(top, 0.86f) : top); }
        int doorL = sides.Exit ? inL + (cols + 2) / 2 * 16 - 16 : w, doorR = sides.Exit ? doorL + 16 : w;
        Post(0, floorEnd, w, 16);
        if (sides.Left) Post(0, HouseBeam, 16, h - HouseBeam);
        if (sides.Right) Post(inR, HouseBeam, 16, h - HouseBeam);
        if (sides.Left) { c.VLine(inL - 1, HouseBeam, floorEnd - 1, Lit(front, 0.7f)); c.VLine(inL - 2, HouseBeam, floorEnd, front); c.VLine(inL - 3, HouseBeam, floorEnd, Lit(front, 1.14f)); }
        if (sides.Right) { c.VLine(inR, HouseBeam, floorEnd - 1, Lit(front, 1.18f)); c.VLine(inR + 1, HouseBeam, floorEnd, front); c.VLine(inR + 2, HouseBeam, floorEnd, Lit(front, 0.8f)); }
        for (int x = Math.Max(0, inL - 3); x < Math.Min(w, inR + 3); x++) { c.Set(x, floorEnd, Lit(front, 1.18f)); c.Set(x, floorEnd + 1, front); c.Set(x, floorEnd + 2, Lit(front, 0.8f)); }
        // The other edge of a wall with a room behind it, too.
        if (sides.LeftDoor) { c.VLine(0, HouseBeam, floorEnd, Lit(front, 1.18f)); c.VLine(1, HouseBeam, floorEnd, front); c.VLine(2, HouseBeam, floorEnd, Lit(front, 0.8f)); Doorway(0); }
        if (sides.RightDoor) { c.VLine(w - 1, HouseBeam, floorEnd, Lit(front, 0.7f)); c.VLine(w - 2, HouseBeam, floorEnd, front); c.VLine(w - 3, HouseBeam, floorEnd, Lit(front, 1.14f)); Doorway(inR); }

        // A doorway through a side wall: the end of the wall above it, in boards, a threshold, and a post either side.
        void Doorway(int x0)
        {
            int y0 = HomePlans.DoorTop * 16, y1 = y0 + HomePlans.DoorRows * 16;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x0 + 16; x++) c.Set(x, y, HouseFloorAt(fit.Floor, x + 16 * 7, y));
            for (int y = y0 - 6; y < y0 + 9; y++)
                for (int x = x0; x < x0 + 16; x++) c.Set(x, y, (x - x0) % 5 == 4 ? Lit(front, 0.5f) : Lit(front, (x - x0) % 5 == 0 ? 0.84f : H(x, y / 4, 955) < 0.2f ? 0.68f : 0.76f));
            c.Rect(x0, y0 - 8, 16, 2, front); c.HLine(x0, x0 + 15, y0 - 8, Lit(front, 1.25f));
            c.HLine(x0, x0 + 15, y0 + 9, Lit(front, 0.4f));
            for (int x = x0; x < x0 + 16; x++) for (int i = 0; i < 4; i++) Shade(c, x, y0 + 10 + i, 0.72f + i * 0.07f);
            foreach (int x in new[] { x0, x0 + 14 }) { c.Rect(x, y0 - 7, 2, 17, front); c.VLine(x, y0 - 7, y0 + 9, Lit(front, 1.18f)); }
            c.HLine(x0, x0 + 15, y1, Lit(front, 1.3f)); c.HLine(x0, x0 + 15, y1 + 1, front);
        }

        // The way out, with a mat on the floor in front of it.
        if (sides.Exit)
        {
            for (int y = floorEnd; y < h; y++) for (int x = doorL; x < doorR; x++) c.Set(x, y, HouseFloorAt(fit.Floor, x - inL, y));
            foreach (int x in new[] { doorL - 2, doorR }) { c.Rect(x, floorEnd, 2, 16, front); c.VLine(x, floorEnd, h - 1, Lit(front, 1.2f)); c.HLine(x, x + 1, floorEnd, Lit(front, 1.3f)); }
            c.Rect(doorL + 1, floorEnd + 3, 14, 9, Hex(0x8A3D31)); c.Rect(doorL + 2, floorEnd + 4, 12, 7, Hex(0xA34B3B));
            for (int x = doorL + 2; x < doorL + 14; x += 2) c.VLine(x, floorEnd + 4, floorEnd + 10, Hex(0x8A3D31));
            c.HLine(doorL, doorR - 1, h - 1, Lit(front, 0.5f)); c.HLine(doorL, doorR - 1, h - 2, Lit(front, 0.7f));
        }
        foreach (var window in fit.Windows)
        {
            var r = HousePane(window);
            r.Offset(inL, 0);
            PaintHouseWindow(c, r, window.Style);
        }
        return c;
    }

    // ───────────────────────── Windows ─────────────────────────

    internal static void PaintHouseWindow(Canvas c, Rectangle r, string style)
    {
        Color oak = Hex(0x8E5E38), white = Hex(0xF4F2EA), dark = Hex(0x5A4232);
        switch (style)
        {
            case "round":
            {
                float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, rad = r.Width / 2f;
                for (int y = r.Y - 4; y < r.Bottom + 4; y++)
                    for (int x = r.X - 4; x < r.Right + 4; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d <= rad) c.Set(x, y, Math.Abs(dx) < 1 || Math.Abs(dy) < 1 ? oak : Color.Transparent);
                        else if (d < rad + 2.6f) c.Set(x, y, Lit(oak, dx + dy < -2 ? 1.25f : dx + dy > 5 ? 0.78f : 1));
                        else if (d < rad + 3.6f) c.Set(x, y, Lit(oak, 0.55f));
                    }
                Glint(c, r);
                return;
            }
            case "arch" or "stained":
            {
                float cx = r.X + r.Width / 2f, rad = r.Width / 2f, spring = r.Y + rad;
                var frame = style == "stained" ? Hex(0x9A948C) : white;
                for (int y = r.Y - 4; y < r.Bottom + 3; y++)
                    for (int x = r.X - 4; x < r.Right + 4; x++)
                    {
                        float dx = MathF.Abs(x + 0.5f - cx), out_ = y + 0.5f < spring ? MathF.Sqrt(dx * dx + (y + 0.5f - spring) * (y + 0.5f - spring)) - rad : dx - rad;
                        if (y >= r.Bottom) out_ = Math.Max(out_, y - r.Bottom + 1);
                        if (out_ <= 0) c.Set(x, y, Color.Transparent);
                        else if (out_ <= 2.4f) c.Set(x, y, Lit(frame, x < cx ? 1.1f : 0.84f));
                        else if (out_ <= 3.4f) c.Set(x, y, Lit(frame, 0.5f));
                    }
                if (style == "stained")
                {
                    // A rose over three lights, leaded, with the day coming through the colours.
                    var glass = new[] { Hex(0xC8384A), Hex(0x3A6EC0), Hex(0xE8B23A), Hex(0x3E9A5E), Hex(0x8A4AA8) };
                    for (int y = r.Y; y < r.Bottom; y++)
                        for (int x = r.X; x < r.Right; x++)
                        {
                            if (c.Get(x, y).A != 0) continue;
                            float dx = x + 0.5f - cx, dy = y + 0.5f - spring, d = MathF.Sqrt(dx * dx + dy * dy);
                            Color col;
                            bool lead;
                            if (y < spring + 6)
                            {
                                float a = (MathF.Atan2(dy, dx) / MathF.Tau + 1) * 8;
                                lead = Math.Abs(d - 3) < 0.5f || Math.Abs(d - 7.4f) < 0.5f || d > 3 && a - MathF.Floor(a) < 0.12f;
                                col = d < 3 ? glass[2] : d < 7.4f ? glass[(int)a % 2 == 0 ? 0 : 1] : glass[(int)a % 2 == 0 ? 3 : 4];
                            }
                            else
                            {
                                int k = (x - r.X) / 6, row = (y - r.Y) / 5;
                                lead = (x - r.X) % 6 == 5 || (y - r.Y) % 5 == 4;
                                col = glass[(k * 2 + row) % 5];
                            }
                            c.Set(x, y, lead ? Hex(0x3A3438) : new Color(col.R, col.G, col.B, (byte)176));
                        }
                }
                else
                {
                    c.VLine((int)cx - 1, r.Y, r.Bottom - 1, Lit(frame, 0.92f)); c.VLine((int)cx, r.Y, r.Bottom - 1, Lit(frame, 0.8f));
                    c.HLine(r.X, r.Right - 1, (int)spring + 2, Lit(frame, 0.88f));
                    Glint(c, r);
                }
                Ledge(c, r.X - 4, r.Right + 3, r.Bottom + 2, frame, Lit(frame, 0.8f), 1);
                return;
            }
            case "lattice":
            {
                Shop.Window(c, r, dark, default);
                for (int y = r.Y; y < r.Bottom; y++)
                    for (int x = r.X; x < r.Right; x++)
                    {
                        int a = (x - r.X + y - r.Y) % 7, b = ((x - r.X - (y - r.Y)) % 7 + 7) % 7;
                        c.Set(x, y, a == 0 || b == 0 ? Hex(0x4A4448) : Color.Transparent);
                    }
                Glint(c, r);
                return;
            }
            case "flowers":
            {
                Shop.Window(c, r, white, default);
                // A box of geraniums on the ledge.
                int y0 = r.Bottom + 1;
                c.Rect(r.X - 2, y0, r.Width + 4, 5, Hex(0x8E5E38)); c.HLine(r.X - 2, r.Right + 1, y0, Hex(0xB8834E)); c.HLine(r.X - 2, r.Right + 1, y0 + 4, Hex(0x5E3A22));
                for (int x = r.X - 2; x < r.Right + 2; x++)
                    for (int i = 0; i < 4; i++)
                    {
                        float n = H(x, i, 957);
                        if (n < 0.25f + i * 0.16f) c.Set(x, y0 - 4 + i, n < 0.12f ? (x / 5 % 2 == 0 ? Hex(0xE8566A) : Hex(0xF6B7C8)) : n < 0.3f ? Hex(0x5E9E48) : Hex(0x3C7A36));
                    }
                return;
            }
            case "small": Shop.Window(c, r, oak, default); return;
            case "wide": Shop.Window(c, r, oak, default); return;
            case "tall": Shop.Window(c, r, white, default); return;
            case "red_curtain": Shop.Window(c, r, oak, Hex(0xB83E3A)); return;
            case "blue_curtain": Shop.Window(c, r, white, Hex(0x3E6EA8)); return;
            case "lace": Shop.Window(c, r, white, Hex(0xF6F0E4)); return;
            case "gingham": Shop.Window(c, r, oak, Hex(0x4E8A52), gingham: true); return;
            default: Shop.Window(c, r, oak, default); return;
        }
    }

    static void Glint(Canvas c, Rectangle r)
    {
        for (int i = 0; i < Math.Min(r.Height - 3, 10); i++)
            foreach (int o in new[] { 4, 5, 11 })
            {
                int x = r.X + o + r.Height / 2 - i, y = r.Y + 2 + i;
                if (x > r.X && x < r.Right && c.Get(x, y).A == 0) c.Set(x, y, new Color(255, 255, 255, 58));
            }
    }

    // ───────────────────────── Wallpapers ─────────────────────────

    /// <summary>The tops of the walls are the same dark timber all through the house.</summary>
    static readonly Color HouseTimber = Hex(0x33221A);

    /// <summary>The colours of the beam (its top and its front) and the skirting that go with a wallpaper.</summary>
    static (Color Top, Color Front, Color Skirt) HouseWood(string paper) => paper switch
    {
        "blue_boards" or "lemon" or "sky_cloud" or "strawberry" or "gingham" => (HouseTimber, Hex(0xE4E2D6), Hex(0xE4E2D6)),
        "rose_sprig" or "sage_sprig" or "hearts" or "paws" => (HouseTimber, Hex(0xEADFC8), Hex(0xEADFC8)),
        "stone" or "brick" => (HouseTimber, Hex(0x4E423A), Hex(0x3E3430)),
        "stars" or "snowflake" or "fish" => (HouseTimber, Hex(0x3A4662), Hex(0x2C3650)),
        "damask" or "green_damask" or "gold_leaf" or "sunset" => (HouseTimber, Hex(0x6A3A24), Hex(0x56301E)),
        "logs" => (HouseTimber, Hex(0x7A5230), Hex(0x6A4426)),
        _ => (HouseTimber, Hex(0x86583A), Hex(0x74492C)),
    };

    sealed record Motif(int CellW, int CellH, string[] Rows, Dictionary<char, Color> Inks);

    static readonly Dictionary<string, Motif> HouseMotifs = new()
    {
        ["sage_sprig"] = new(14, 14, new[] { "..p..", ".pyp.", "..p..", "..g..", "g.g.g", ".ggg.", "..g.." }, new() { ['p'] = Hex(0xFFFFFF), ['y'] = Hex(0xF0C850), ['g'] = Hex(0x6E9468) }),
        ["rose_sprig"] = new(14, 14, new[] { ".rrr.", "rRrRr", "rrRrr", ".rrr.", "..g..", "gg.gg", "..g.." }, new() { ['r'] = Hex(0xD8607E), ['R'] = Hex(0xA83A5A), ['g'] = Hex(0x7AA470) }),
        ["lemon"] = new(18, 16, new[] { "....gg..", "...ggG..", "..yyyy..", ".yhyyyy.", "yyhyyyyy", ".yyyyyo.", "..yyoo.." }, new() { ['y'] = Hex(0xF6D23E), ['h'] = Hex(0xFFF2A0), ['o'] = Hex(0xD8A028), ['g'] = Hex(0x5E9E48), ['G'] = Hex(0x3C7A36) }),
        ["strawberry"] = new(16, 16, new[] { "..g.g..", ".ggggg.", "rrrgrrr", "rwrrrwr", "rrrwrrR", ".rwrrR.", "..rrR..", "...R..." }, new() { ['r'] = Hex(0xDE3E4A), ['R'] = Hex(0xA82436), ['w'] = Hex(0xFFE8B0), ['g'] = Hex(0x4E9440) }),
        ["mushroom"] = new(18, 16, new[] { "..rrrr..", ".rwrrwr.", "rrrrrrrr", "rwrrwrrR", "RRRRRRRR", "..cccd..", "..cccd..", "...cc..." }, new() { ['r'] = Hex(0xD0423A), ['R'] = Hex(0x962A2A), ['w'] = Hex(0xFFF6E8), ['c'] = Hex(0xF0E4D0), ['d'] = Hex(0xC8B498) }),
        ["paws"] = new(16, 14, new[] { ".d..d.", ".d..d.", "d.dd.d", "..dd..", ".dddd.", ".dddd." }, new() { ['d'] = Hex(0xB08A74) }),
        ["fish"] = new(18, 12, new[] { "...bbb...", ".bbbbbb.b", "bwbBbbbbb", ".bbbbbb.b", "...bbb..." }, new() { ['b'] = Hex(0xF0A050), ['B'] = Hex(0xFFD8A0), ['w'] = Hex(0x26303E) }),
        ["damask"] = new(16, 20, new[] { "...a...", "..aaa..", ".aa.aa.", "aa.a.aa", "a.aaa.a", "aa.a.aa", ".aaaaa.", "..a.a..", ".aa.aa.", "aa...aa", ".a.a.a.", "...a..." }, new() { ['a'] = Hex(0xC04A4E) }),
        ["green_damask"] = new(16, 20, new[] { "...a...", "..aaa..", ".aa.aa.", "aa.a.aa", "a.aaa.a", "aa.a.aa", ".aaaaa.", "..a.a..", ".aa.aa.", "aa...aa", ".a.a.a.", "...a..." }, new() { ['a'] = Hex(0x5E9474) }),
        ["snowflake"] = new(18, 16, new[] { "...w...", ".w.w.w.", "..www..", "wwwWwww", "..www..", ".w.w.w.", "...w..." }, new() { ['w'] = Hex(0xDCEBF8), ['W'] = Hex(0xFFFFFF) }),
        ["hearts"] = new(14, 14, new[] { ".rr.rr.", "rwrrrrr", "rrrrrrr", ".rrrrr.", "..rrr..", "...r..." }, new() { ['r'] = Hex(0xE0607A), ['w'] = Hex(0xFBC8D0) }),
        ["gold_leaf"] = new(20, 20, new[] { "....g....", "...gGg...", "..g.G.g..", ".g..G..g.", "g.ggGgg.g", ".g..G..g.", "..g.G.g..", "...gGg...", "....g...." }, new() { ['g'] = Hex(0xE8B83E), ['G'] = Hex(0xFFE08A) }),
    };

    static Color HouseGround(string id) => id switch
    {
        "sage_sprig" => Hex(0xC2D6B8), "rose_sprig" => Hex(0xF6E4E0), "lemon" => Hex(0xF6F2DE), "strawberry" => Hex(0xFBEFE6), "mushroom" => Hex(0xCBD8B0), "paws" => Hex(0xF0E0CC),
        "fish" => Hex(0x2E5A78), "damask" => Hex(0x8E2A34), "green_damask" => Hex(0x2E5E4A), "snowflake" => Hex(0x4E78A8), "hearts" => Hex(0xFBE4E4), _ => Hex(0x5A1E2A),
    };

    static Color HousePaperAt(string id, int x, int y)
    {
        float n = H(x, y, 961), blot = Noise.Smooth(x * 0.07f, y * 0.12f, 963);
        if (HouseMotifs.TryGetValue(id, out var m))
        {
            var bg = Lit(HouseGround(id), 0.97f + blot * 0.06f);
            if (id is "damask" or "green_damask" && x % 16 is 0 or 8 && y % 2 == 0) bg = Lit(bg, 1.08f);
            int col = x / m.CellW, lx = x % m.CellW, ly = (y + col % 2 * m.CellH / 2) % m.CellH;
            int mx = lx - (m.CellW - m.Rows[0].Length) / 2, my = ly - (m.CellH - m.Rows.Length) / 2;
            return my >= 0 && my < m.Rows.Length && mx >= 0 && mx < m.Rows[my].Length && m.Inks.TryGetValue(m.Rows[my][mx], out var ink) ? ink : bg;
        }
        switch (id)
        {
            case "plaster": return Lit(Hex(0xF2EADA), 0.95f + blot * 0.08f - (n < 0.03f ? 0.05f : 0));
            case "logs":
            {
                int k = (y - HouseBeam) % 8, row = (y - HouseBeam) / 8;
                if (k == 7) return Hex(0x5A3A22);
                var b = Lit(Hex(0xC08E5A), 0.94f + H((x + row * 37) / 46, row, 965) * 0.12f);
                if ((x + row * 37) % 46 == 0) return Hex(0x6A4426);
                b = Lit(b, k == 0 ? 1.2f : k == 1 ? 1.1f : k == 5 ? 0.88f : k == 6 ? 0.74f : 1);
                return H(x / 5, y, 967) < 0.12f ? Lit(b, 0.9f) : b;
            }
            case "brick":
            {
                int row = y / 5, off = row % 2 * 5, ix = (x + off) % 11, iy = y % 5;
                if (iy == 4 || ix == 10) return Hex(0xC4AC98);
                var b = Lit(Hex(0xB06248), 0.86f + H((x + off) / 11, row, 969) * 0.26f);
                return iy == 0 ? Lit(b, 1.12f) : iy == 3 ? Lit(b, 0.86f) : b;
            }
            case "stone":
            {
                int row = y / 9, off = (int)(H(row, 0, 971) * 14), ix = (x + off) % 19, iy = y % 9;
                if (iy == 8 || ix == 18) return Hex(0x54505A);
                var s = Lit(Hex(0x908C96), 0.88f + H((x + off) / 19, row, 973) * 0.2f);
                return iy == 0 || ix == 0 ? Lit(s, 1.14f) : iy == 7 ? Lit(s, 0.84f) : n < 0.05f ? Lit(s, 0.9f) : s;
            }
            case "wainscot":
            {
                if (y < 25) return Lit(Hex(0xE8DCBC), 0.96f + blot * 0.07f);
                var wood = Hex(0x9A6236);
                if (y is 25 or 26) return y == 25 ? Lit(wood, 1.35f) : Lit(wood, 0.7f);
                int ix = x % 16, iy = y - 27;
                bool edge = ix is 3 or 12 && iy is >= 2 and <= 14 || iy is 2 or 14 && ix is >= 3 and <= 12;
                if (edge) return Lit(wood, ix == 3 || iy == 2 ? 0.68f : 1.24f);
                return ix is 0 ? Lit(wood, 0.72f) : ix is > 3 and < 12 && iy is > 2 and < 14 ? Lit(wood, H(x, y / 4, 975) < 0.2f ? 1.02f : 1.1f) : wood;
            }
            case "blue_boards":
            {
                int ix = x % 9;
                var b = Lit(Hex(0x8CB8CE), 0.95f + H(x / 9, 0, 977) * 0.1f);
                return ix == 8 ? Lit(b, 0.7f) : ix == 0 ? Lit(b, 1.25f) : H(x, y / 5, 979) < 0.06f ? Lit(b, 1.12f) : b;
            }
            case "gingham":
            {
                bool a = x / 5 % 2 == 0, b = y / 5 % 2 == 0;
                return a && b ? Hex(0xE07A6A) : a || b ? Hex(0xF2B8AC) : Hex(0xFBF0E6);
            }
            case "sky_cloud":
            {
                var sky = Color.Lerp(Hex(0x9CCBE8), Hex(0xD4EAF6), Math.Clamp((y - HouseBeam) / 38f, 0, 1));
                int col = x / 34, cx = col * 34 + 9 + (int)(H(col, 0, 981) * 14), cy = 18 + (int)(H(col, 1, 981) * 16);
                foreach (var (ox, oy, rx, ry) in new[] { (0, 0, 7f, 3.4f), (-4, 1, 4.5f, 2.6f), (5, 1, 5f, 2.8f), (1, -2, 4f, 3.2f) })
                {
                    float dx = (x - cx - ox) / rx, dy = (y - cy - oy) / ry;
                    if (dx * dx + dy * dy < 1) return y > cy + 1 ? Hex(0xDCE8F2) : Color.White;
                }
                return sky;
            }
            case "birch":
            {
                int col = x / 15, cx = col * 15 + 4 + (int)(H(col, 0, 983) * 6), half = 2 + (int)(H(col, 1, 983) * 2);
                var bg = Color.Lerp(Hex(0xC8DCA8), Hex(0xE6EECC), Noise.Smooth(x * 0.12f, y * 0.12f, 985));
                if (Math.Abs(x - cx) <= half)
                {
                    float u = (x - cx) / (float)half;
                    if (H(x / 2, y / 2, 987) < 0.14f && Math.Abs(u) > 0.2f) return Hex(0x4A4640);
                    return u > 0.5f ? Hex(0xC8C4B8) : Hex(0xF4F0E4);
                }
                return H(x / 2, y / 2, 989) < 0.2f - (y - 9) * 0.004f ? (H(x, y, 990) < 0.5f ? Hex(0x86B45A) : Hex(0xA6C870)) : bg;
            }
            case "stars":
            {
                var sky = Color.Lerp(Hex(0x1C2450), Hex(0x3E4886), Math.Clamp((y - HouseBeam) / 38f, 0, 1));
                int k = x % 128, dx = k - 52, dy = y - 21;
                if (dx * dx + dy * dy < 50) return (dx - 3) * (dx - 3) + (dy + 1) * (dy + 1) < 38 ? sky : Hex(0xF8E8A8);
                int gx = x / 9, gy = y / 9, sx = (int)(H(gx, gy, 991) * 9), sy = (int)(H(gx, gy, 992) * 9);
                float big = H(gx, gy, 993);
                int ax = Math.Abs(x % 9 - sx), ay = Math.Abs(y % 9 - sy);
                if (big < 0.6f && ax + ay == 0) return big < 0.2f ? Hex(0xFFF2B0) : Hex(0xC8D4F4);
                return big < 0.12f && ax + ay == 1 ? Hex(0xA89C80) : sky;
            }
            case "sunset":
            {
                float t = Math.Clamp((y - HouseBeam) / 38f, 0, 1);
                var sky = t < 0.5f ? Color.Lerp(Hex(0x6A4A8E), Hex(0xE8806A), t * 2) : Color.Lerp(Hex(0xE8806A), Hex(0xFCD08A), t * 2 - 1);
                int k = x % 144, dx = k - 62, dy = y - 30;
                if (dx * dx + dy * dy < 36) sky = Hex(0xFFF0C0);
                float far = 31 + 5 * MathF.Sin(x * 0.0873f) + 2.4f * MathF.Sin(x * 0.218f + 1), near = 38 + 3 * MathF.Sin(x * 0.131f + 2) + 1.5f * MathF.Sin(x * 0.3f);
                if (y > near) return (int)(x * 0.7f + H(x / 3, 0, 995) * 4) % 5 == 0 && y < near + 3 ? Hex(0x2A2244) : Hex(0x332A50);
                return y > far ? y < far + 2 ? Hex(0xC88AA0) : Hex(0x6A5486) : sky;
            }
            default:
            {
                // Straw stripes: the paper that's always been there.
                var p = Lit(Hex(0xE2CB9C), 0.97f + blot * 0.06f);
                int k = x % 12;
                return k is 0 or 1 ? Hex(0xC4A06C) : k is 6 ? Lit(p, 0.86f) : k is 3 or 9 && y % 6 == 2 ? Hex(0xCF9A62) : p;
            }
        }
    }

    // ───────────────────────── Floors ─────────────────────────

    static Color HouseFloorAt(string id, int x, int y)
    {
        float n = H(x, y, 1001);
        Color Boards(Color wood, int bh = 8, int len = 58)
        {
            int row = y / bh, iy = y % bh, off = (int)(H(row, 3, 1003) * 60), ix = (x + off) % len;
            if (iy == bh - 1) return Lit(wood, 0.64f);
            if (ix == 0) return Lit(wood, 0.7f);
            var b = Lit(wood, 0.93f + H((x + off) / len, row, 1005) * 0.13f);
            if (iy == 0) return Lit(b, 1.12f);
            if ((ix == 2 || ix == len - 3) && (iy == 2 || iy == bh - 3)) return Lit(wood, 0.62f);
            float grain = H(x / 4, y, 1007);
            return grain < 0.14f ? Lit(b, 0.93f) : grain > 0.95f ? Lit(b, 1.06f) : b;
        }
        Color Tile(Color a, Color b, Color grout, int size)
        {
            int tx = x / size, ty = y / size, ix = x % size, iy = y % size;
            if (ix == size - 1 || iy == size - 1) return grout;
            var col = Lit((tx + ty) % 2 == 0 ? a : b, 0.97f + H(tx, ty, 1009) * 0.07f);
            return ix == 0 || iy == 0 ? Lit(col, 1.14f) : ix == size - 2 || iy == size - 2 ? Lit(col, 0.92f) : col;
        }
        Color Carpet(Color wool, Color thread)
        {
            var w = Lit(wool, 0.94f + n * 0.1f);
            int ix = x % 16, iy = (y + x / 16 % 2 * 8) % 16, d = Math.Abs(ix - 8) + Math.Abs(iy - 8);
            return d == 3 || d == 0 ? thread : (x + y) % 2 == 0 ? w : Lit(w, 0.95f);
        }
        switch (id)
        {
            case "oak_boards": return Boards(Hex(0x7A4E30));
            case "ash_boards": return Boards(Hex(0xD6BE94), 9, 64);
            case "flagstones":
            {
                int row = y / 12, off = (int)(H(row, 0, 1011) * 18), ix = (x + off) % 22, iy = y % 12, k = (x + off) / 22;
                bool half = H(k, row, 1013) < 0.4f;
                if (iy == 11 || ix == 21 || half && ix == 10) return Hex(0x54504E);
                var s = Lit(Hex(0x96908A), 0.92f + H(k * 2 + (half && ix > 10 ? 1 : 0), row, 1015) * 0.16f);
                return iy == 0 || ix == 0 ? Lit(s, 1.1f) : iy == 10 ? Lit(s, 0.9f) : n < 0.05f ? Lit(s, 0.9f) : s;
            }
            case "herringbone":
            {
                // Blocks of four by twelve laid in a zigzag.
                int u = x + y, v = x - y + 4096, a = u / 16 % 2;
                int along = u % 16, across = v % 8;
                var wood = Lit(a == 0 ? Hex(0xB88450) : Hex(0xA0703E), 0.94f + H(u / 16, v / 8, 1017) * 0.14f);
                return across == 0 || along == 0 ? Lit(wood, 0.66f) : across == 1 ? Lit(wood, 1.12f) : wood;
            }
            case "terracotta": return Tile(Hex(0xC87850), Hex(0xD68C62), Hex(0x8E5A40), 16);
            case "check": return Tile(Hex(0xEFEAE0), Hex(0x3A363E), Hex(0x8A8488), 16);
            case "blue_tile":
            {
                int ix = x % 16, iy = y % 16, d = Math.Abs(ix - 7) + Math.Abs(iy - 7);
                if (ix == 15 || iy == 15) return Hex(0xA8B4BE);
                return d is 5 or 1 ? Hex(0x3E6EA8) : d == 9 && (ix + iy) % 2 == 0 ? Hex(0x7AA0CC) : Lit(Hex(0xEEF0EC), 0.98f + H(x / 16, y / 16, 1019) * 0.04f);
            }
            case "red_carpet": return Carpet(Hex(0x9E3038), Hex(0xE0A850));
            case "green_carpet": return Carpet(Hex(0x4E7A4A), Hex(0xB8D088));
            case "blue_carpet": return Carpet(Hex(0x34467E), Hex(0xE4D28A));
            case "tatami":
            {
                int tx = x / 32, ty = (y + tx % 2 * 16) / 32, iy = (y + tx % 2 * 16) % 32, ix = x % 32;
                if (ix is 0 or 31 || iy is 0) return Hex(0x4A5E3E);
                bool across = (tx + ty) % 2 == 0;
                return Lit(Hex(0xCDBE82), (across ? y : x) % 2 == 0 ? 0.92f : 1.02f + n * 0.03f);
            }
            case "mosaic":
            {
                int ix = x % 48 - 24, iy = y % 48 - 24;
                float d = MathF.Sqrt(ix * ix + iy * iy), a = (MathF.Atan2(iy, ix) / MathF.Tau + 1) * 12;
                if (x % 4 == 3 || y % 4 == 3) return Hex(0xB09A7C);
                return Lit(d < 6 ? Hex(0xF0B840) : d < 14 && (int)a % 2 == 0 ? Hex(0xE0803E) : d < 17 ? Hex(0xF4E4C0) : d < 21 ? Hex(0x3E8A92) : Hex(0xEADCC0), 0.95f + H(x / 4, y / 4, 1021) * 0.12f);
            }
            case "marble":
            {
                int ix = x % 24, iy = y % 24;
                if (ix == 23 || iy == 23) return Hex(0xB8B4BC);
                float vein = MathF.Abs(Noise.Smooth(x * 0.09f, y * 0.09f, 1023) - 0.5f);
                return ix + iy is 0 or 1 ? Color.White : vein < 0.022f ? Hex(0xC4BEC8) : vein < 0.05f ? Hex(0xDEDAE0) : Hex(0xF2F0F0);
            }
            case "parquet_star":
            {
                int ix = Math.Abs(x % 32 - 16), iy = Math.Abs(y % 32 - 16);
                bool star = ix + iy < 9 || ix < 11 - iy / 0.6f || iy < 11 - ix / 0.6f;
                var wood = star ? Hex(0xE0B474) : ix + iy > 24 ? Hex(0x7A4A2C) : Hex(0xA87040);
                return Lit(wood, (H(x / 2, y / 7, 1025) < 0.3f ? 0.94f : 1) * (ix == iy ? 0.9f : 1));
            }
            case "grass": return n < 0.02f ? (x % 3 == 0 ? Color.White : Hex(0xF6D24A)) : n < 0.25f ? Hex(0x5C9C42) : n > 0.8f ? Hex(0x86C25C) : Hex(0x70B04E);
            default: return Boards(Hex(0xC08850));
        }
    }
}
