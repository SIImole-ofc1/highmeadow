using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Horses to ride: any of the colours in any of the armours, from the side, from the front and from behind. A sheet has a row
/// for each side; seen from the front the head and neck are a row of their own, because they go in front of the rider.
/// </summary>
public static partial class Sprites
{
    public const int SteedW = 60, SteedH = 50, SteedGround = 47, SteedMid = 27;
    /// <summary>How high above the ground the seat of the saddle is.</summary>
    public const int SteedSeat = 28;
    /// <summary>Frames: standing, the tail flicked, two of grazing, eight of walking, six of a gallop.</summary>
    public const int SteedFrames = 18, SteedSwish = 1, SteedGraze = 2, SteedWalk = 4, SteedWalks = 8, SteedRun = 12, SteedRuns = 6;
    public const int SteedSide = 0, SteedFront = 1, SteedHead = 2, SteedBack = 3;

    enum Hide { Plain, Pied, Dapple, Spotted, Roan, Stars, Shine }
    sealed record CoatLook(uint Base, uint Mane, uint Sock, int Socks, Hide Hide = Hide.Plain, uint Second = 0xFFFFFF, bool Blaze = false, uint Nose = 0x3A2A28, uint Eye = 0x1A1210);

    static readonly Dictionary<string, CoatLook> CoatLooks = new()
    {
        ["bay"] = new(0x8E5430, 0x2A1C1C, 0x2E201E, 7),
        ["chestnut"] = new(0xB45E2E, 0xC87038, 0xF4EBDC, 4, Blaze: true, Nose: 0x7A4838),
        ["piebald"] = new(0xF6F3EE, 0x2C2A32, 0xF6F3EE, 0, Hide.Pied, 0x2C2A32),
        ["skewbald"] = new(0xF6F0E6, 0x7A4426, 0xF6F0E6, 0, Hide.Pied, 0x9A5630, Nose: 0xC08878),
        ["grey"] = new(0xA9AEBB, 0x5C6070, 0x5C6070, 5, Hide.Dapple, 0xD6DAE2),
        ["dun"] = new(0xCBA468, 0x3E2E26, 0x4A382C, 6),
        ["black"] = new(0x33303A, 0x1E1C26, 0x33303A, 0),
        ["white"] = new(0xF6F4F0, 0xE2DCD4, 0xF6F4F0, 0, Nose: 0x9A8888),
        ["palomino"] = new(0xE2AC54, 0xFBF1DA, 0xFBF4E4, 4, Blaze: true, Nose: 0x9A6A4A),
        ["cream"] = new(0xF4E4C6, 0xFFF9EC, 0xF4E4C6, 0, Nose: 0xE8A8A0, Eye: 0x4AA0E0),
        ["roan"] = new(0x7C8AA4, 0x2A2C3A, 0x2E303E, 7, Hide.Roan, 0xA9B5C9),
        ["strawberry"] = new(0xD89A8E, 0x9A4A38, 0x9A4A38, 5, Hide.Roan, 0xF0C4B8),
        ["spotted"] = new(0xF4EFE6, 0x5A3A2A, 0xF4EFE6, 0, Hide.Spotted, 0x5A3A2A),
        ["silver"] = new(0x5C4A48, 0xE8ECF4, 0xD8DCE6, 4, Hide.Dapple, 0x786462),
        ["golden"] = new(0xF0BC3E, 0xFFF0B0, 0xFFF0B0, 3, Hide.Shine, 0xFFE88C, Nose: 0xA8702C),
        ["night"] = new(0x2C3264, 0x8C7CE0, 0x8C7CE0, 3, Hide.Stars, 0xFFF2B4, Eye: 0x9CF0FF),
    };

    enum Make { Cloth, Plaid, Quilt, Checks, Velvet, Plate, Scales, Ribs, Flowers, Bark, Crystal, Ember }
    /// <summary>What an armour looks like. Drop: how far it hangs below the belly; Neck and Face: whether it goes on up over those.</summary>
    sealed record BardLook(Make Make, uint Main, uint Trim, int Drop, bool Neck, bool Face, uint Plume = 0);

    static readonly Dictionary<string, BardLook> BardLooks = new()
    {
        ["barding_plaid"] = new(Make.Plaid, 0xB83A34, 0x2E6A48, 0, false, false),
        ["barding_garland"] = new(Make.Flowers, 0x5C9A48, 0xF07A9C, 0, true, false),
        ["barding_quilt"] = new(Make.Quilt, 0x3E6CB0, 0xF0D488, 2, true, false),
        ["barding_wood"] = new(Make.Bark, 0x7A5636, 0x8CB04A, 0, true, true),
        ["barding_copper"] = new(Make.Plate, 0xC87444, 0x6FAE94, 0, false, true),
        ["barding_bronze"] = new(Make.Scales, 0xB08440, 0x6A4420, 1, true, true),
        ["barding_bone"] = new(Make.Ribs, 0xE8DEC4, 0x3A3036, 0, true, true),
        ["barding_iron"] = new(Make.Plate, 0x9298A6, 0x5A3E30, 1, true, true),
        ["barding_tourney"] = new(Make.Checks, 0xC83A3A, 0xF8F2E6, 9, true, true, 0xF8F2E6),
        ["barding_silver"] = new(Make.Plate, 0xD4DCE8, 0x5878B0, 1, true, true, 0x5878B0),
        ["barding_gold"] = new(Make.Plate, 0xF0BE44, 0xA83A34, 1, true, true, 0xC83E38),
        ["barding_ember"] = new(Make.Ember, 0x34303A, 0xFF8A34, 1, true, true, 0xFF6A28),
        ["barding_ice"] = new(Make.Crystal, 0x9CDCF4, 0xE8FAFF, 1, true, true, 0xBCECFF),
        ["barding_diamond"] = new(Make.Crystal, 0x7CE8E0, 0xFFFFFF, 1, true, true, 0xFFFFFF),
        ["barding_mithril"] = new(Make.Scales, 0x8CA4DC, 0xD8E6FF, 2, true, true, 0x7A6CE0),
        ["barding_royal"] = new(Make.Velvet, 0x2C3F96, 0xF4C64C, 9, true, true, 0xF8F4EC),
    };

    enum HorseBit : byte { None, Far, Leg, Hoof, Body, Neck, Head, Nose, Ear, Mane, Tail, Drape }

    static readonly PaintedCache SteedSheets = new(48);

    /// <summary>A horse's whole sheet, painted when it's first wanted. (There are never many about at once.)</summary>
    public static Sprite SteedSheet(string coat, string? barding)
    {
        coat = Steeds.CoatOf(coat).Id;
        if (!Steeds.IsBarding(barding)) barding = null;
        string key = coat + "|" + barding;
        return SteedSheets.TryGet(key, out var have) ? have : SteedSheets.Keep(_gd, key, PaintSteedSheet(coat, barding));
    }

    public static Rectangle SteedFrame(int row, int frame) => new(frame * SteedW, row * SteedH, SteedW, SteedH);

    static Canvas PaintSteedSheet(string coat, string? barding)
    {
        var sheet = new Canvas(SteedW * SteedFrames, SteedH * 4);
        for (int f = 0; f < SteedFrames; f++)
            for (int row = 0; row < 4; row++)
            {
                if (row != SteedSide && f is SteedGraze or SteedGraze + 1) continue;
                var c = PaintSteed(CoatLooks[coat], barding != null ? BardLooks[barding] : null, row, f, coat.Length * 131 + coat[0]);
                c.Outline(Outline);
                sheet.Blit(c, f * SteedW, row * SteedH);
            }
        return sheet;
    }

    /// <summary>A barding by itself, for the bag: the coat of it over a stand.</summary>
    static void BuildBardingIcons()
    {
        foreach (var b in Steeds.Bardings)
        {
            var look = BardLooks[b.Id];
            var c = Canvas.WithRoom(0, () => new Canvas(16, 16));
            for (int y = 3; y < 14; y++)
                for (int x = 1; x < 15; x++)
                {
                    float w = 6.6f - MathF.Max(0, 6 - y) * 0.9f + (y > 11 ? -0.6f : 0);
                    if (MathF.Abs(x - 7.5f) > w) continue;
                    bool edge = y >= 13 || MathF.Abs(x - 7.5f) > w - 1;
                    var k = Stuff(look, x + 14, y + 16, 5, edge);
                    c.Set(x, y, y < 5 ? k.Mix(Color.White, 0.22f) : x > 11 ? k.Mul(0.78f) : k);
                }
            c.Rect(6, 2, 4, 2, Hex(0x6A4228));
            c.HLine(5, 10, 4, Hex(0x8A5A36));
            if (look.Plume != 0) { c.Set(8, 0, Hex(look.Plume)); c.Rect(8, 1, 2, 1, Hex(look.Plume)); }
            c.Outline(Outline);
            Icons[b.Id] = Bake(c, "icon_" + b.Id);
        }
    }

    /// <summary>What a barding is made of, at a spot on the horse. Up: how far down from the top of the back.</summary>
    static Color Stuff(BardLook b, int x, int y, int up, bool edge)
    {
        Color main = Hex(b.Main), trim = Hex(b.Trim);
        switch (b.Make)
        {
            case Make.Plaid: return edge ? main.Mul(0.6f) : x % 5 == 0 || y % 5 == 0 ? x % 5 == 0 && y % 5 == 0 ? Hex(0xF4E4B8) : trim : (x + y) % 2 == 0 && (x % 5 == 1 || y % 5 == 1) ? trim.Mix(main, 0.5f) : main;
            case Make.Quilt: return edge ? trim : (x + y) % 5 == 0 || (x - y + 100) % 5 == 0 ? main.Mul(0.72f) : (x + y) % 5 == 2 && (x - y + 100) % 5 == 2 ? main.Mix(Color.White, 0.35f) : main;
            case Make.Checks: return edge ? Hex(0xF0C048) : (x / 4 + y / 4) % 2 == 0 ? main : trim;
            case Make.Velvet:
                if (edge) return trim;
                int px = x % 8, py = (y + x / 8 * 4) % 8;
                return px == 3 && py is 2 or 3 or 4 || px is 2 or 4 && py == 3 ? trim : main;
            case Make.Plate: return edge ? trim : y % 5 == 0 ? main.Mul(0.62f) : y % 5 == 1 ? main.Mix(Color.White, 0.45f) : y % 5 == 3 && x % 6 == 2 ? main.Mul(0.5f) : main;
            case Make.Scales:
                int sx = (x + y / 3 % 2 * 2) % 4, sy = y % 3;
                return edge ? trim : sy == 2 && sx is 0 or 3 || sy == 2 && sx is 1 or 2 && b.Trim < 0x800000 ? main.Mul(0.62f) : sy == 0 && sx == 1 ? main.Mix(Color.White, 0.55f) : main;
            case Make.Ribs: return x % 4 == 0 ? Hex(b.Main) : x % 4 == 1 ? Hex(b.Main).Mul(0.74f) : up < 2 ? main : trim;
            case Make.Flowers:
                float h = Noise.Hash(x / 2, y / 2, 77);
                return h < 0.2f ? trim : h < 0.36f ? Hex(0xFFF2F0) : h < 0.5f ? Hex(0xF6C846) : (x + y) % 3 == 0 ? main.Mul(0.72f) : main;
            case Make.Bark: return Noise.Hash(x, y / 4, 31) < 0.22f ? main.Mul(0.6f) : Noise.Hash(x / 2, y / 2, 33) < 0.13f ? trim : y % 6 == 0 ? main.Mul(0.75f) : main;
            case Make.Crystal:
                int d = (x * 2 + y * 3) % 11;
                return edge ? trim.Mix(main, 0.25f) : d == 0 ? trim : d is 1 or 2 ? main.Mix(trim, 0.45f) : d > 7 ? main.Mul(0.76f) : main;
            case Make.Ember:
                float n = Noise.Smooth(x * 0.42f, y * 0.42f, 91);
                return MathF.Abs(n - 0.5f) < 0.035f ? Hex(0xFFE08A) : MathF.Abs(n - 0.5f) < 0.08f ? trim : edge ? main.Mul(0.6f) : y % 5 == 1 ? main.Mix(Color.White, 0.18f) : main;
            default: return edge ? trim : main;
        }
    }

    static Canvas PaintSteed(CoatLook p, BardLook? bard, int row, int f, int seed)
    {
        const int W = SteedW, H = SteedH, G = SteedGround;
        var c = new Canvas(W, H);
        var shade = new byte[W * H];
        var bit = new HorseBit[W * H];
        Color one = Hex(1), two = Hex(2), three = Hex(3);
        void Lay(HorseBit b, Action<Canvas> paint)
        {
            var t = new Canvas(W, H);
            paint(t);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (t.Has(x, y)) (shade[y * W + x], bit[y * W + x]) = (t.Get(x, y).B, b);
        }
        void Lump(HorseBit b, float x, float y, float rx, float ry) => Lay(b, t => t.Ball(x, y, rx, ry, one, two, three, 0.34f, -0.4f));
        void Stroke(HorseBit b, float x0, float y0, float x1, float y1, int w = 2, int s = 2) => Lay(b, t => t.Line((int)MathF.Round(x0), (int)MathF.Round(y0), (int)MathF.Round(x1), (int)MathF.Round(y1), s == 1 ? one : s == 2 ? two : three, w));
        void Shape(HorseBit b, int s, params (float X, float Y)[] pts) => Lay(b, t => t.Poly(s == 1 ? one : s == 2 ? two : three, pts.Select(q => new Vector2(q.X, q.Y)).ToArray()));

        bool walks = f is >= SteedWalk and < SteedRun, runs = f >= SteedRun, grazes = f is SteedGraze or SteedGraze + 1;
        float phase = walks ? (f - SteedWalk) * MathF.Tau / SteedWalks : runs ? (f - SteedRun) * MathF.Tau / SteedRuns : 0;
        // At a gallop the whole horse rises and falls, and rocks a little.
        float rise = runs ? MathF.Sin(phase + 0.6f) * 1.8f : walks ? MathF.Abs(MathF.Sin(phase * 2)) * 0.7f : 0;
        float by = G - 19 - rise, rock = runs ? MathF.Cos(phase + 0.6f) * 1.4f : 0;
        int top = (int)MathF.Round(by - 6);
        (int X, int Y) eye = (0, 0), nostril = (0, 0);
        bool bridle = true;

        void Hang(float x, float dirOut, int len)
        {
            // The tail: a lock that swings, streaming out behind at a gallop.
            float sway = f == SteedSwish ? -5 : runs ? -8 + MathF.Sin(phase) * 1.5f : walks ? MathF.Sin(phase) * 1.4f : 0;
            float ty = by - 3 - rock * 0.6f;
            Shape(HorseBit.Tail, 2, (x, ty - 1), (x + 3, ty), (x + 1 + sway * 0.5f, ty + len * (runs ? 0.45f : 0.7f)), (x - 1 + sway, ty + len * (runs ? 0.55f : 1f)), (x - 4 + sway * 0.8f, ty + len * (runs ? 0.4f : 0.6f)), (x - 3, ty + 2));
            Stroke(HorseBit.Tail, x - 1, ty + 2, x - 2 + sway * 0.8f, ty + len * (runs ? 0.45f : 0.8f), 1, 3);
        }

        if (row == SteedSide)
        {
            float hind = SteedMid - 10, fore = SteedMid + 9;
            void Leg(float x, float beat, bool near, bool back)
            {
                float a = phase + beat, reach = runs ? 8.5f : 3.6f;
                float step = walks || runs ? -MathF.Cos(a) * reach : 0, lift = walks || runs ? MathF.Max(0, MathF.Sin(a)) * (runs ? 6 : 3) : 0;
                float hip = by + 3 + (back ? -rock : rock) * 0.5f, foot = G - 1 - lift, knee = (hip + foot) / 2 + 0.5f;
                float kx = x + step * 0.5f + (back ? -1.2f : lift > 0.5f ? 2 : 0.4f), fx = x + step - (lift > 0.5f ? back ? 1.5f : 1 : 0);
                var b = near ? HorseBit.Leg : HorseBit.Far;
                Shape(b, near ? 2 : 3, (x - 2.6f, hip - 1), (x + 2.8f, hip - 1), (kx + 2, knee), (kx - 1, knee));
                Stroke(b, kx, knee, fx, foot - 1, near ? 3 : 2, near ? 2 : 3);
                Lay(near ? HorseBit.Hoof : HorseBit.Far, t => t.Rect((int)MathF.Round(fx) - 1, (int)MathF.Round(foot) - 1, near ? 4 : 3, 2, three));
            }
            Leg(hind + 3, runs ? 0.7f : MathF.PI, false, true);
            Leg(fore + 2, runs ? MathF.PI + 0.7f : MathF.PI * 1.5f, false, false);
            Hang(hind - 7, -1, 18);
            Lump(HorseBit.Body, SteedMid, by + 0.2f, 13, 6);
            Lump(HorseBit.Body, hind - 0.4f, by - 0.4f - rock * 0.4f, 6.4f, 6.6f);
            Lump(HorseBit.Body, fore + 0.6f, by - 0.2f + rock * 0.4f, 6, 6.6f);
            Leg(hind, 0, true, true);
            Leg(fore, runs ? MathF.PI : MathF.PI * 0.5f, true, false);

            if (grazes)
            {
                float chew = f == SteedGraze + 1 ? 0.8f : 0;
                Shape(HorseBit.Neck, 2, (fore - 3, by - 6), (fore + 6, by - 3), (fore + 13, G - 10), (fore + 8, G - 7), (fore + 2, by + 4));
                Shape(HorseBit.Mane, 2, (fore - 3, by - 7), (fore + 4, by - 6), (fore + 12, G - 13), (fore + 10, G - 12), (fore + 3, by - 3));
                Lump(HorseBit.Head, fore + 12, G - 7 + chew, 3.4f, 3.6f);
                Lump(HorseBit.Nose, fore + 14, G - 3.4f + chew, 2.6f, 2.4f);
                Stroke(HorseBit.Ear, fore + 10, G - 11, fore + 8, G - 13, 2);
                eye = ((int)fore + 13, (int)(G - 8 + chew));
                nostril = ((int)fore + 15, (int)(G - 3 + chew));
            }
            else
            {
                float nod = walks ? MathF.Sin(phase * 2) * 0.8f : runs ? rock * 1.1f : 0, ahead = runs ? 3 : 0, down = runs ? 3.4f : 0;
                float px = fore + 10 + ahead, py = by - 15 + nod + down;
                Shape(HorseBit.Neck, 2, (fore - 4, by - 5.5f), (px - 5, py - 1.5f), (px + 1, py + 4), (fore + 6.5f, by + 2), (fore + 1, by + 3));
                Shape(HorseBit.Neck, 1, (px - 3, py + 1), (px + 0, py + 4), (fore + 6, by - 1), (fore + 4, by - 3));
                Lump(HorseBit.Head, px, py, 3.8f, 3.4f);
                Shape(HorseBit.Head, 2, (px - 1, py - 3), (px + 3, py - 2), (px + 8, py + 3), (px + 7, py + 6), (px + 3, py + 5), (px - 2, py + 3));
                Lump(HorseBit.Nose, px + 6.6f, py + 4, 2.5f, 2.2f);
                Shape(HorseBit.Ear, 2, (px - 3, py - 2), (px - 2.2f - (runs ? 1.5f : 0), py - 6.5f), (px + 0.4f, py - 2));
                float wind = runs ? 2.5f : walks ? 0.5f : 0;
                Shape(HorseBit.Mane, 2, (px - 1, py - 4), (px - 3, py - 3.5f), (px - 6 - wind, py), (fore - 3 - wind, by - 6), (fore - 1, by - 4), (px - 4, py + 3));
                for (int i = 0; i < 4; i++) Stroke(HorseBit.Mane, px - 4 - i * 1.7f, py + i * 2.4f, px - 5 - wind - i * 1.6f, py + 3 + i * 2.4f, 1, i % 2 == 0 ? 3 : 1);
                Stroke(HorseBit.Mane, px - 0.5f, py - 3.5f, px + 2, py - 1.5f, 2);
                eye = ((int)MathF.Round(px + 1.6f), (int)MathF.Round(py - 0.4f));
                nostril = ((int)MathF.Round(px + 8), (int)MathF.Round(py + 3.6f));
            }
            if (bard is { Drop: > 0 }) Drape(hind - 6, fore + 6);
        }
        else
        {
            const int mx = SteedW / 2;
            float sway = walks ? MathF.Sin(phase) * 0.8f : 0;
            void Post(int x, float beat, bool near, float from)
            {
                float a = phase + beat, lift = walks || runs ? MathF.Max(0, MathF.Sin(a)) * (runs ? 6 : 3) : 0;
                Stroke(near ? HorseBit.Leg : HorseBit.Far, x, from, x, G - 3 - lift, near ? 3 : 2, near ? 2 : 3);
                Lay(near ? HorseBit.Hoof : HorseBit.Far, t => t.Rect(x - 1, (int)MathF.Round(G - 2 - lift), near ? 4 : 3, 2, three));
            }
            if (row == SteedFront)
            {
                Post(mx - 3, 0, false, by + 3);
                Post(mx + 2, MathF.PI, false, by + 3);
                Lump(HorseBit.Body, mx + sway * 0.5f, by - 0.5f, 7.6f, 7.4f);
                Post(mx - 5, MathF.PI, true, by + 2);
                Post(mx + 3, 0, true, by + 2);
                Lump(HorseBit.Body, mx + sway * 0.5f, by + 0.6f, 6.6f, 6.6f);
                if (bard is { Drop: > 0 }) Drape(mx - 8, mx + 8);
                bridle = false;
            }
            else if (row == SteedHead)
            {
                float px = mx + sway, py = by - 8 + (runs ? rock : walks ? MathF.Sin(phase * 2) * 0.7f : 0);
                Shape(HorseBit.Neck, 2, (px - 4, py - 3), (px + 4, py - 3), (mx + 5.5f, by + 2), (mx - 5.5f, by + 2));
                Shape(HorseBit.Ear, 2, (px - 4.5f, py - 5), (px - 4, py - 11), (px - 1, py - 6));
                Shape(HorseBit.Ear, 2, (px + 1, py - 6), (px + 4, py - 11), (px + 4.5f, py - 5));
                Lump(HorseBit.Head, px, py - 3, 4.2f, 4.4f);
                Lump(HorseBit.Head, px, py + 2, 3.4f, 5);
                Lump(HorseBit.Nose, px, py + 6, 3.4f, 2.6f);
                Shape(HorseBit.Mane, 2, (px - 2.4f, py - 8), (px + 2.4f, py - 8), (px + 1.4f, py - 2), (px, py - 0.5f), (px - 1.4f, py - 2));
                eye = ((int)MathF.Round(px - 3), (int)MathF.Round(py - 1.6f));
                nostril = ((int)MathF.Round(px - 1.5f), (int)MathF.Round(py + 6));
            }
            else
            {
                float px = mx - sway, py = by - 12 + (runs ? rock : 0);
                Shape(HorseBit.Neck, 3, (px - 3.5f, py - 2), (px + 3.5f, py - 2), (mx + 4.5f, by), (mx - 4.5f, by));
                Shape(HorseBit.Ear, 2, (px - 4, py - 3), (px - 3.8f, py - 9), (px - 0.8f, py - 4));
                Shape(HorseBit.Ear, 2, (px + 0.8f, py - 4), (px + 3.8f, py - 9), (px + 4, py - 3));
                Lump(HorseBit.Head, px, py - 2.4f, 4, 3.8f);
                Shape(HorseBit.Mane, 2, (px - 2, py - 6.5f), (px + 2, py - 6.5f), (mx + 2, by - 2), (mx - 2, by - 2));
                Post(mx - 3, 0, false, by + 3);
                Post(mx + 2, MathF.PI, false, by + 3);
                Lump(HorseBit.Body, mx, by - 0.8f, 7.8f, 7.6f);
                Post(mx - 6, MathF.PI, true, by + 2);
                Post(mx + 4, 0, true, by + 2);
                Lump(HorseBit.Body, mx - 2.6f, by + 0.8f, 5.2f, 6.6f);
                Lump(HorseBit.Body, mx + 2.6f, by + 0.8f, 5.2f, 6.6f);
                if (bard is { Drop: > 0 }) Drape(mx - 8, mx + 8);
                float swing = f == SteedSwish ? 4 : walks || runs ? MathF.Sin(phase) * 2 : 0;
                Shape(HorseBit.Tail, 2, (mx - 1.6f, by - 5), (mx + 1.6f, by - 5), (mx + 2.4f + swing * 0.5f, by + 5), (mx + 0.8f + swing, by + 12), (mx - 1.6f + swing, by + 11), (mx - 2.4f + swing * 0.3f, by + 4));
                Stroke(HorseBit.Tail, mx, by - 2, mx + swing * 0.8f, by + 9, 1, 3);
                bridle = false;
            }
        }

        // Cloth that hangs below the belly, in folds, over the tops of the legs.
        void Drape(float x0, float x1)
        {
            int drop = bard!.Drop;
            Lay(HorseBit.Drape, t =>
            {
                for (int x = (int)x0; x <= (int)x1; x++)
                {
                    float wave = MathF.Sin(x * 0.9f + phase) * (drop > 4 ? 1.1f : 0.5f) + (runs ? MathF.Sin(phase) * 1.2f : 0);
                    int y1 = (int)MathF.Round(by + 5 + drop + wave);
                    int y0 = (int)MathF.Round(by + (x - x0 < 2 || x1 - x < 2 ? 0 : 2));
                    for (int y = y0; y <= y1; y++) t.Set(x, y, MathF.Sin(x * 0.9f + phase) > 0.55f ? one : MathF.Sin(x * 0.9f + phase) < -0.6f ? three : two);
                }
            });
        }

        Color coat = Hex(p.Base), second = Hex(p.Second), mane = Hex(p.Mane), sock = Hex(p.Sock), nose = Hex(p.Nose);
        Color Hairs(HorseBit b, int x, int y)
        {
            int ax = row == SteedSide ? x : x + 40 * row;
            switch (p.Hide)
            {
                case Hide.Pied: return Noise.Smooth(ax * 0.13f + 2, y * 0.15f + 9, seed) > 0.53f ? second : coat;
                case Hide.Dapple: return b == HorseBit.Body && (x + y / 3 * 2) % 4 is 0 or 1 && y % 3 != 2 && Noise.Hash((x + y / 3 * 2) / 4, y / 3, seed) < 0.6f ? second : coat;
                case Hide.Spotted: return Noise.Hash((ax + y / 3) / 3, y / 3, seed) < (row == SteedSide && x < SteedMid + 4 ? 0.42f : 0.2f) && (ax + y / 3) % 3 < 2 && y % 3 < 2 ? second : coat;
                case Hide.Roan: return b is HorseBit.Head or HorseBit.Ear ? sock.Mix(coat, 0.25f) : Noise.Hash(ax, y, seed) < 0.3f ? second : coat;
                case Hide.Stars: return Noise.Hash(ax, y, seed) < 0.05f ? second : coat;
                case Hide.Shine: return (x + y) % 13 is 0 or 1 && b == HorseBit.Body ? second : coat;
                default: return coat;
            }
        }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                var b = bit[i];
                if (b == HorseBit.None) continue;
                int s = shade[i], low = G - y;
                Color k = b switch
                {
                    HorseBit.Hoof => Hex(0x4A3A34),
                    HorseBit.Mane or HorseBit.Tail => mane,
                    HorseBit.Nose => nose,
                    HorseBit.Leg or HorseBit.Far => low <= p.Socks + 1 ? sock : Hairs(b, x, y),
                    _ => Hairs(b, x, y),
                };
                bool worn = false;
                if (bard != null)
                {
                    bool body = b == HorseBit.Drape || b == HorseBit.Body && (bard.Drop > 0 || y < by + 3.4f);
                    if (body || bard.Neck && b == HorseBit.Neck || bard.Face && b is HorseBit.Head && (row != SteedSide || y < eye.Y + 4))
                    {
                        // Its hem is where the horse begins again (or nothing does).
                        var under = y + 1 < H ? bit[i + W] : HorseBit.None;
                        bool edge = b == HorseBit.Drape ? under != HorseBit.Drape : b == HorseBit.Body && bard.Drop == 0 && y >= by + 2.4f;
                        k = Stuff(bard, x, y, y - top, edge);
                        worn = true;
                    }
                }
                bool pale = k.R + k.G + k.B > 620;
                if (b == HorseBit.Far) s = 4;
                if (worn && bard!.Make == Make.Ember && k.R > 240) s = 2;
                c.Set(x, y, s switch
                {
                    1 => k.Mix(Color.White, pale ? 0.55f : 0.2f),
                    3 => k.Mix(pale ? Hex(0x8A7EA0) : Hex(0x1C1028), pale ? 0.3f : 0.32f),
                    4 => k.Mix(pale ? Hex(0x786C90) : Hex(0x1C1028), pale ? 0.42f : 0.5f),
                    _ => k,
                });
            }

        bool Is(int x, int y, HorseBit b) => x >= 0 && y >= 0 && x < W && y < H && bit[y * W + x] == b;
        Color strap = Hex(0x4A2C1C), buckle = Hex(0xF0C24C);
        if (row == SteedSide)
        {
            if (p.Blaze && !grazes) { c.Line(eye.X + 1, eye.Y - 1, eye.X + 4, eye.Y + 2, Hex(0xFFF8EC), 1); }
            // The saddle, on its cloth, with the girth and a stirrup.
            int sy = top + 1;
            if (bard == null) { c.Rect(SteedMid - 6, sy, 13, 6, Hex(0x9A3A34)); c.HLine(SteedMid - 6, SteedMid + 6, sy + 5, buckle); c.VLine(SteedMid + 1, sy + 6, (int)by + 5, strap); }
            c.Rect(SteedMid - 5, sy - 1, 11, 3, Hex(0x7A4A2C));
            c.HLine(SteedMid - 5, SteedMid + 5, sy - 1, Hex(0xA86C40));
            c.Rect(SteedMid - 6, sy - 3, 3, 3, Hex(0x8A5632));
            c.Rect(SteedMid + 4, sy - 2, 2, 2, Hex(0x8A5632));
            c.Rect(SteedMid - 2, sy + 2, 5, 3, Hex(0x6A3E24));
            c.VLine(SteedMid, sy + 5, sy + 8, strap);
            c.HLine(SteedMid - 1, SteedMid + 1, sy + 9, Hex(0xC8CCD4));
            if (bridle && !grazes)
            {
                c.Line(eye.X - 1, eye.Y - 2, eye.X + 1, eye.Y + 5, strap);
                c.Line(eye.X + 3, eye.Y, eye.X + 2, eye.Y + 5, strap);
                c.Set(eye.X + 2, eye.Y + 5, buckle);
                c.Line(eye.X + 1, eye.Y + 5, SteedMid + 7, sy - 3, strap);
            }
        }
        else if (row == SteedHead)
        {
            int px = eye.X + 3;
            if (p.Blaze) c.VLine(px, eye.Y, eye.Y + 6, Hex(0xFFF8EC));
            for (int x = px - 4; x <= px + 4; x++) if (Is(x, eye.Y + 4, HorseBit.Head) || Is(x, eye.Y + 4, HorseBit.Nose)) c.Set(x, eye.Y + 4, strap);
            c.Set(px - 4, eye.Y + 4, buckle);
            c.Set(px + 4, eye.Y + 4, buckle);
        }
        // Eyes and nostrils.
        if (row is SteedSide or SteedHead)
        {
            c.Rect(eye.X, eye.Y, 1, 2, Hex(p.Eye));
            c.Set(eye.X, eye.Y - 1, Hex(p.Eye).Mix(Color.White, 0.25f));
            c.Set(nostril.X, nostril.Y, Hex(0x1C1214));
            if (row == SteedHead)
            {
                c.Rect(eye.X + 6, eye.Y, 1, 2, Hex(p.Eye));
                c.Set(eye.X + 6, eye.Y - 1, Hex(p.Eye).Mix(Color.White, 0.25f));
                c.Set(nostril.X + 3, nostril.Y, Hex(0x1C1214));
            }
        }
        // A plume between the ears.
        if (bard is { Plume: not 0 } && row != SteedFront && !grazes)
        {
            var q = Hex(bard.Plume);
            int ax = row == SteedSide ? eye.X - 2 : SteedW / 2, ay = row == SteedSide ? eye.Y - 5 : row == SteedHead ? eye.Y - 8 : (int)by - 20;
            float wind = runs ? 3 : 0;
            c.Ellipse(ax - 0.5f - wind * 0.4f, ay - 1.5f + wind * 0.3f, 1.7f, 2.6f, q);
            c.Ellipse(ax - 2 - wind, ay - 3.2f + wind * 0.7f, 1.7f, 1.4f, q.Mix(Color.White, 0.3f));
            c.Set(ax, ay + 1, q.Mul(0.7f));
        }
        return c;
    }
}
