using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The beds. Each is painted from above and a little in front, on the same mattress: the pillow and the edge of the quilt are
/// in the same place in all of them, so whoever lies in one is tucked in properly.
/// </summary>
public static partial class Sprites
{
    /// <summary>How big a bed's picture is, and where the plain bed's sixteen by twenty-eight sit in it.</summary>
    const int BedPicW = 20, BedPicH = 36, BedOx = 2, BedOy = 8;
    /// <summary>How far down from the pillow end the quilt begins, counted from the foot of the picture.</summary>
    public const int BedQuilt = 15;

    static void BuildBeds()
    {
        void Add(string id, int frames = 1)
        {
            var c = Enumerable.Range(0, frames).Select(f => PaintBed(id, f)).ToArray();
            var icon = Canvas.WithRoom(0, () => new Canvas(16, 16));
            // The icon is the bed made short: head and pillow nearly whole, and only the top of the quilt.
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int from = y < 11 ? 2 + y * 2 : 24 + (y - 11) * 2;
                    var a = c[0].Get(x + BedOx, from);
                    icon.Set(x, y, a.A > 0 ? a : c[0].Get(x + BedOx, from + 1));
                }
            foreach (var f in c) f.Outline(Outline);
            Placed[id] = c.Select((f, i) => Bake(f, $"placed_{id}{i}")).ToArray();
            icon.Outline(Outline);
            Icons[id] = Bake(icon, "icon_" + id);
        }
        foreach (var b in Core.Beds.All.Skip(1)) Add(b.Id, b.Id switch { "bed_moon" => 4, "bed_dragon" => 2, _ => 1 });
    }

    static Canvas PaintBed(string id, int frame)
    {
        var c = new Canvas(BedPicW, BedPicH);
        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
        void R(int x, int y, int w, int h, Color k) => c.Rect(x + BedOx, y + BedOy, w, h, k);
        void P(int x, int y, Color k) => c.Set(x + BedOx, y + BedOy, k);
        void H(int x0, int x1, int y, Color k) => c.HLine(x0 + BedOx, x1 + BedOx, y + BedOy, k);
        void V(int x, int y0, int y1, Color k) => c.VLine(x + BedOx, y0 + BedOy, y1 + BedOy, k);
        void E(float x, float y, float rx, float ry, Color k) => c.Ellipse(x + BedOx, y + BedOy, rx, ry, k);

        // The mattress with its pillow, and the quilt with the sheet turned down over it.
        void Mattress(Color sheet, Color pillow, Color shade)
        {
            R(1, 6, 14, 20, sheet);
            R(3, 7, 10, 5, pillow);
            P(3, 7, sheet); P(12, 7, sheet);
            H(4, 11, 8, Mix(pillow, Color.White, 0.5f));
            H(3, 12, 11, shade);
        }
        void Cover(Func<int, int, Color> pattern, Color turned, float fold = 0.16f)
        {
            for (int y = 13; y < 26; y++)
                for (int x = 1; x < 15; x++)
                {
                    var k = pattern(x, y);
                    // Lit from the upper left, with a crease or two where it hangs over the edge.
                    if (x == 1 || y == 14) k = Mix(k, Color.White, fold);
                    else if (x == 14 || y == 25) k = Mix(k, Color.Black, fold * 1.8f);
                    else if ((x * 5 + y * 3) % 17 == 0) k = Mix(k, Color.Black, fold * 0.6f);
                    P(x, y, k);
                }
            H(1, 14, 13, turned);
        }
        void Feet(Color k) { R(1, 26, 2, 2, k); R(13, 26, 2, 2, k); }

        switch (id)
        {
            case "bed_hay":
            {
                Color dark = Hex(0xA87B2E), mid = Hex(0xD6A941), light = Hex(0xF0CF6E);
                E(8, 15, 9.4f, 12.6f, dark);
                E(8, 14, 8.6f, 11.8f, mid);
                // Straws every way, and a few sticking out.
                for (int i = 0; i < 70; i++)
                {
                    int x = (int)(Noise.Hash(i, 3, 71) * 17), y = 2 + (int)(Noise.Hash(i, 9, 72) * 24);
                    if (!c.Has(x + BedOx, y + BedOy)) continue;
                    var k = Noise.Hash(i, 5, 73) > 0.45f ? light : dark;
                    P(x, y, k);
                    P(x + 1, y + (i % 3 == 0 ? 1 : 0), k);
                }
                P(-2, 12, mid); P(-1, 13, mid); P(17, 9, mid); P(16, 10, mid); P(3, 1, mid); P(13, 0, mid); P(12, 1, mid); P(17, 20, dark); P(-2, 21, dark);
                R(3, 6, 10, 6, Hex(0xE9DFC6));
                H(4, 11, 7, Hex(0xFBF6E6));
                H(3, 12, 11, Hex(0xBFB08C));
                Cover((x, y) => (x + y) % 6 == 0 ? Hex(0x8E6B46) : (y - 13) % 5 == 4 ? Hex(0x9C7850) : Hex(0xB08A5C), Hex(0xE9DFC6));
                for (int x = 1; x < 15; x += 2) P(x, 26, Hex(0xB08A5C));
                break;
            }
            case "bed_blue":
            {
                for (int x = 1; x < 15; x++) V(x, x is 1 or 14 ? 0 : x is 2 or 13 ? -1 : -2, 7, x % 3 == 0 ? Hex(0xC3CFD6) : Hex(0xF4F7F6));
                H(2, 13, 3, Hex(0xC3CFD6)); H(2, 13, 2, Color.White);
                // The bird on the headboard.
                R(9, -5, 4, 3, Hex(0x3F7FC4)); P(12, -6, Hex(0x3F7FC4)); P(11, -6, Hex(0x3F7FC4)); P(13, -5, Hex(0xF2B23C)); P(12, -5, Hex(0x1C2A44));
                R(10, -3, 2, 1, Hex(0xE98A4E)); P(8, -4, Hex(0x2B5A96)); P(7, -5, Hex(0x2B5A96));
                Mattress(Hex(0xEAF2F6), Color.White, Hex(0xC2D2DC));
                Cover((x, y) => Mix(Hex(0x7CC0EC), Hex(0x4C93D0), (y - 13) / 12f), Color.White);
                // Three clouds.
                foreach (var (x, y) in new[] { (3, 17), (9, 19), (4, 22) })
                {
                    H(x, x + 3, y, Color.White); H(x + 1, x + 2, y - 1, Color.White); P(x + 4, y, Hex(0xD6EAF6));
                }
                Feet(Hex(0xB9C6CE));
                break;
            }
            case "bed_rose":
            {
                E(8, 4, 7.4f, 6.6f, Hex(0xD9CFC6));
                E(8, 4, 6.6f, 5.8f, Hex(0xFBF6EF));
                E(8, 5, 5, 4, Hex(0xE9DED3));
                E(8, 5, 4.4f, 3.4f, Hex(0xFBF6EF));
                R(1, 3, 1, 5, Hex(0xFBF6EF)); R(14, 3, 1, 5, Hex(0xD9CFC6));
                void Rose(int x, int y, Color k)
                {
                    R(x, y, 2, 2, k); P(x, y, Mix(k, Color.White, 0.45f)); P(x + 1, y + 1, Mix(k, Color.Black, 0.25f));
                    P(x - 1, y + 1, Hex(0x5E9A52)); P(x + 2, y, Hex(0x5E9A52));
                }
                Mattress(Hex(0xFBF1EF), Color.White, Hex(0xE4CFCF));
                Rose(7, 0, Hex(0xD8506A));
                Cover((x, y) => Hex(0xF6C3CB), Color.White, 0.12f);
                foreach (var (x, y) in new[] { (3, 16), (9, 15), (6, 19), (11, 20), (3, 22), (9, 23) }) Rose(x, y, (x + y) % 2 == 0 ? Hex(0xD8506A) : Hex(0xE87C62));
                Feet(Hex(0xD9CFC6));
                break;
            }
            case "bed_log":
            {
                Color bark = Hex(0x6B4326), light = Hex(0x9A6A3C), hi = Hex(0xBC8A52), ring = Hex(0xE2BE85);
                foreach (int y in new[] { -3, 1, 5 })
                {
                    R(-1, y, 18, 4, bark); H(-1, 16, y + 1, light); H(1, 12, y, hi);
                    E(-0.5f, y + 1.5f, 1.8f, 1.9f, ring); E(16.5f, y + 1.5f, 1.8f, 1.9f, ring);
                    P(-1, y + 1, light); P(16, y + 1, light);
                }
                Mattress(Hex(0xE9DFC6), Hex(0xF7F0DE), Hex(0xC4B592));
                R(0, 9, 1, 17, bark); R(15, 9, 1, 17, bark); V(0, 9, 25, light);
                // A checked blanket, red and black.
                Cover((x, y) => ((x - 1) / 3 % 2 == 0, (y - 13) / 3 % 2 == 0) switch { (true, true) => Hex(0x2E1C1C), (false, false) => Hex(0xC23B32), _ => Hex(0x7C2626) }, Hex(0xF0E2C4), 0.1f);
                R(0, 25, 16, 3, bark); H(0, 15, 25, hi); H(0, 15, 26, light);
                E(-0.2f, 26, 1.6f, 1.7f, ring); E(16.2f, 26, 1.6f, 1.7f, ring);
                break;
            }
            case "bed_sheep":
            {
                Color wool = Hex(0xF7F3E8), shade = Hex(0xD5CDBB), face = Hex(0x3A2F33);
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * MathF.Tau;
                    E(8 + MathF.Cos(a) * 6.4f, 15 + MathF.Sin(a) * 9.4f, 2.9f, 2.7f, i % 2 == 0 ? shade : wool);
                }
                R(2, 6, 12, 19, wool);
                // Its head looks over the pillow end, with an ear on each side.
                E(8, 0.5f, 3.6f, 4.2f, face); E(3.6f, 0, 2.2f, 1.2f, face); E(12.4f, 0, 2.2f, 1.2f, face);
                E(8, -3.6f, 3.6f, 2.2f, wool); E(6, -3, 1.8f, 1.6f, wool); E(10, -3, 1.8f, 1.6f, shade);
                P(6, 0, Color.White); P(10, 0, Color.White); P(7, 3, Hex(0xD98C94)); P(8, 3, Hex(0xD98C94));
                R(3, 7, 10, 5, Color.White); H(3, 12, 11, shade);
                Cover((x, y) => wool, Color.White, 0.06f);
                for (int i = 0; i < 16; i++)
                {
                    int x = 2 + i % 4 * 3 + i / 4 % 2, y = 15 + i / 4 * 3;
                    P(x, y, shade); P(x + 1, y + 1, shade); P(x + 1, y - 1, Color.White); P(x + 2, y, shade);
                }
                R(2, 26, 2, 2, face); R(12, 26, 2, 2, face);
                break;
            }
            case "bed_brass":
            {
                Color gold = Hex(0xD9A441), hi = Hex(0xFBE08A), dark = Hex(0x8E6420);
                Mattress(Hex(0xF2EBDA), Color.White, Hex(0xCFC5AE));
                V(1, -3, 8, gold); V(14, -3, 8, dark);
                H(2, 13, -1, gold); H(2, 13, 0, dark); H(2, 13, 5, dark);
                foreach (int x in new[] { 4, 6, 9, 11 }) V(x, 1, 4, gold);
                E(7.5f, -2.5f, 3.4f, 1.8f, gold); E(7.5f, -2.2f, 2, 0.9f, Color.Transparent);
                R(7, -4, 2, 2, hi);
                foreach (int x in new[] { 1, 14 }) { E(x, -4.5f, 1.4f, 1.4f, gold); P(x, -5, hi); }
                Cover((x, y) => (x - 1) % 4 < 2 ? Hex(0xF3EBD6) : Hex(0x5E9A78), Color.White, 0.12f);
                // The rail at the foot stands in front of the quilt.
                H(1, 14, 23, gold); H(1, 14, 24, dark);
                foreach (int x in new[] { 4, 7, 11 }) V(x, 25, 26, gold);
                V(1, 21, 27, gold); V(14, 21, 27, dark);
                foreach (int x in new[] { 1, 14 }) { E(x, 20.5f, 1.4f, 1.4f, gold); P(x, 20, hi); }
                break;
            }
            case "bed_shroom":
            {
                Color red = Hex(0xCC3B2E), dark = Hex(0x8E2424), light = Hex(0xEE6A4C), stem = Hex(0xF0E6CE);
                R(3, 0, 10, 8, stem); V(12, 0, 7, Hex(0xCDBE9C)); V(5, 1, 7, Hex(0xDDD0B0)); V(9, 1, 7, Hex(0xDDD0B0));
                for (int y = -8; y <= 2; y++)
                {
                    float half = 9.4f * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((y - 2) / 10.4f, 2)));
                    for (int x = (int)MathF.Ceiling(7.5f - half); x <= 7.5f + half; x++) P(x, y, y == 2 ? dark : x < 4 && y < -1 ? light : x > 13 || y > 0 ? Mix(red, dark, 0.6f) : red);
                }
                E(4, -3.5f, 1.8f, 1.5f, Color.White); E(10.5f, -5, 1.7f, 1.3f, Color.White); E(12.5f, -1, 1.5f, 1.2f, Hex(0xF1E3DC)); E(7.5f, -0.5f, 1.4f, 1, Color.White); P(1, 0, Color.White); P(1, -1, Color.White);
                Mattress(Hex(0xEFE7D2), Hex(0xFBF7EA), Hex(0xCBBF9E));
                Cover((x, y) => Noise.Hash(x, y, 81) is var n && n > 0.7f ? Hex(0x86B84E) : n > 0.35f ? Hex(0x5E9A3E) : Hex(0x47803A), Hex(0xA8CE6A), 0.1f);
                foreach (var (x, y, k) in new (int, int, uint)[] { (4, 17, 0xFFFFFF), (10, 16, 0xF6D860), (7, 21, 0xF29AB4), (12, 22, 0xFFFFFF), (3, 23, 0xF6D860) }) { P(x, y, Hex(k)); P(x + 1, y, Mix(Hex(k), Color.Black, 0.12f)); }
                E(2, 26, 1.7f, 1.6f, stem); E(14, 26, 1.7f, 1.6f, stem);
                break;
            }
            case "bed_pumpkin":
            {
                Color or = Hex(0xE58A2C), light = Hex(0xF7B04E), dark = Hex(0xB25A1C);
                E(8, 1.5f, 9.4f, 6.8f, dark);
                E(2.5f, 1.5f, 3.4f, 5.9f, or); E(13.5f, 1.5f, 3.4f, 5.9f, or);
                E(8, 1.5f, 5.2f, 6.6f, dark); E(8, 1.3f, 4.4f, 6.4f, or); E(5.6f, 0.4f, 1.2f, 4.2f, light); E(1.6f, 0.8f, 1, 3.4f, light);
                R(7, -8, 3, 4, Hex(0x5C7A34)); P(6, -8, Hex(0x5C7A34)); V(7, -7, -5, Hex(0x8AA84E));
                E(12, -5, 2.4f, 1.3f, Hex(0x6E9A3C)); H(11, 13, -5, Hex(0x8FBC52));
                Mattress(Hex(0xF7EBD2), Hex(0xFFFBF0), Hex(0xD8C49C));
                Cover((x, y) => (x is 4 or 8 or 11) ? dark : x is 5 or 9 or 2 ? light : or, Hex(0xFFF3D6), 0.12f);
                // A vine over the quilt.
                foreach (var (x, y) in new[] { (2, 19), (3, 18), (4, 18), (5, 19), (6, 20), (7, 20), (8, 19), (9, 18), (10, 18), (11, 19), (12, 20) }) P(x, y, Hex(0x4C6E2C));
                R(5, 21, 2, 2, Hex(0x7CA844)); R(10, 16, 2, 2, Hex(0x7CA844));
                Feet(Hex(0x7A4A24));
                break;
            }
            case "bed_boat":
            {
                Color plank = Hex(0x9A6238), dark = Hex(0x6B3F22), hi = Hex(0xC98E56), trim = Hex(0xF2E8D2);
                // The hull from above: a pointed bow behind the pillow, and the stern at the foot.
                for (int y = -7; y < 27; y++)
                {
                    float half = y < 6 ? 9.2f * MathF.Pow((y + 8) / 14f, 0.55f) : y > 22 ? 9.2f - (y - 22) * 0.35f : 9.2f;
                    int x0 = (int)MathF.Round(7.5f - half), x1 = (int)MathF.Round(7.5f + half);
                    for (int x = x0; x <= x1; x++) P(x, y, x == x0 ? hi : x == x1 ? dark : x == x0 + 1 || x == x1 - 1 ? trim : (y + 8) % 4 == 0 ? dark : plank);
                }
                R(7, -7, 2, 2, trim);
                Mattress(Hex(0xF0E8D4), Color.White, Hex(0xC9BE9F));
                Cover((x, y) => (y - 13) / 2 % 2 == 0 ? Hex(0x3C6EA8) : Hex(0xF3EFE2), Color.White, 0.1f);
                // An anchor on the blanket.
                R(7, 16, 1, 7, Hex(0xE2B34A)); H(6, 8, 17, Hex(0xE2B34A)); H(5, 9, 22, Hex(0xE2B34A)); P(4, 21, Hex(0xE2B34A)); P(10, 21, Hex(0xE2B34A)); P(7, 15, Hex(0xE2B34A));
                // The oar along the side.
                V(16, 6, 24, hi); R(15, 0, 3, 6, hi); V(17, 0, 5, plank);
                H(0, 15, 26, dark); H(1, 14, 27, dark);
                break;
            }
            case "bed_poster":
            {
                Color wood = Hex(0x5A3220), hi = Hex(0x8E5836), red = Hex(0x9A2438), dark = Hex(0x661628), light = Hex(0xC8485A), gold = Hex(0xE6B84C);
                R(1, -4, 14, 12, wood); R(2, -3, 12, 9, dark);
                for (int x = 3; x < 13; x += 3) V(x, -3, 5, Hex(0x7E1C30));
                Mattress(Hex(0xF4ECDD), Color.White, Hex(0xCDBFA8));
                Cover((x, y) => (Math.Abs((x - 1) % 6 - 3) + Math.Abs((y - 13) % 6 - 3)) == 3 ? Hex(0xC98A3C) : red, Hex(0xF4ECDD), 0.14f);
                // The curtains, tied back on either side, and the valance over them.
                for (int y = -5; y < 9; y++)
                {
                    int w = y < 3 ? 3 : y < 5 ? 2 : 3;
                    for (int k = 0; k < w; k++) { P(k, y, k == 0 ? light : k == 1 ? red : dark); P(15 - k, y, k == 0 ? dark : k == 1 ? red : light); }
                }
                H(0, 1, 4, gold); H(14, 15, 4, gold);
                R(-1, -8, 18, 3, red); H(-1, 16, -8, light); H(-1, 16, -6, gold);
                for (int x = -1; x < 17; x++) if ((x + 1) % 4 is 1 or 2) P(x, -5, red);
                V(-2, -8, 8, hi); V(17, -8, 8, wood); V(-1, 9, 19, wood); V(16, 9, 19, wood);
                // The posts at the foot, with a knob on each.
                foreach (int x in new[] { -1, 15 }) { R(x, 17, 2, 11, wood); V(x, 17, 27, hi); E(x + 0.5f, 16, 1.5f, 1.5f, gold); }
                R(1, 25, 14, 2, wood); H(1, 14, 25, hi);
                break;
            }
            case "bed_coffin":
            {
                Color wood = Hex(0x4A3040), hi = Hex(0x75506A), dark = Hex(0x2C1A28), satin = Hex(0xA51E34), light = Hex(0xD9485A), deep = Hex(0x6E1022);
                for (int y = -3; y < 28; y++)
                {
                    float half = y < 8 ? 5 + (y + 3) / 11f * 4 : 9 - (y - 8) / 20f * 3;
                    int x0 = (int)MathF.Round(7.5f - half), x1 = (int)MathF.Round(7.5f + half);
                    for (int x = x0; x <= x1; x++) P(x, y, y < -1 || y > 25 ? wood : x == x0 ? hi : x == x1 ? dark : x == x0 + 1 || x == x1 - 1 ? wood : deep);
                    if (y == -3) H(x0, x1, y, hi);
                }
                R(3, 0, 10, 12, satin);
                for (int y = 0; y < 7; y++) for (int x = 3; x < 13; x++) if ((x + y) % 4 == 0) P(x, y, deep); else if ((x + y) % 4 == 1) P(x, y, light);
                R(3, 6, 10, 6, Hex(0xE9DDE2)); H(4, 11, 7, Color.White); H(3, 12, 11, Hex(0xB59CA8));
                for (int y = 13; y < 26; y++)
                {
                    int half = (int)MathF.Round(9 - (y - 8) / 20f * 3) - 2;
                    for (int x = 8 - half; x < 8 + half; x++)
                    {
                        float sheen = MathF.Sin(x * 0.9f + y * 0.35f);
                        P(x, y, y == 13 ? Hex(0xE9DDE2) : sheen > 0.75f ? light : sheen < -0.7f ? deep : satin);
                    }
                }
                // A silver bat over the head, and handles.
                foreach (int x in new[] { 7, 8 }) P(x, -5, Hex(0xC9CDD8));
                H(5, 10, -4, Hex(0xC9CDD8)); H(3, 5, -5, Hex(0xC9CDD8)); H(10, 12, -5, Hex(0xC9CDD8)); P(3, -4, Hex(0x8C90A0)); P(12, -4, Hex(0x8C90A0)); P(6, -6, Hex(0xC9CDD8)); P(9, -6, Hex(0xC9CDD8));
                foreach (int y in new[] { 11, 19 }) { V(-1, y, y + 2, Hex(0xC9CDD8)); V(16, y, y + 2, Hex(0x8C90A0)); }
                break;
            }
            case "bed_ice":
            {
                Color ice = Hex(0x9AD6F0), light = Hex(0xDDF4FC), dark = Hex(0x5A9CC8), deep = Hex(0x3E78AC);
                foreach (var (x, top, w) in new[] { (0, -3, 3), (3, -7, 3), (6, -4, 3), (9, -8, 4), (13, -2, 3) })
                    for (int k = 0; k < w; k++)
                        for (int y = top + Math.Abs(k - w / 2) * 2; y < 8; y++) P(x + k, y, k == 0 ? light : k == w - 1 ? dark : ice);
                V(5, 0, 6, deep); V(12, 1, 6, deep); P(4, -3, Color.White); P(10, -4, Color.White); P(7, 0, Color.White); P(1, 1, Color.White);
                Mattress(Hex(0xC9ECF8), Hex(0xF6FCFF), Hex(0x9CC8E0));
                R(0, 9, 1, 18, light); R(15, 9, 1, 18, dark);
                // Furs, white and grey, with their hair all one way.
                Cover((x, y) => Noise.Hash(x, y / 2, 91) is var n && n > 0.66f ? Color.White : n > 0.3f ? Hex(0xE8E6E4) : Hex(0xC4C2C6), Hex(0xF8F6F2), 0.06f);
                for (int x = 1; x < 15; x += 2) P(x, 19, Hex(0xA9A6AE));
                for (int x = 2; x < 15; x += 3) P(x, 20, Hex(0x9A97A0));
                R(0, 26, 16, 2, ice); H(0, 15, 26, light); P(4, 27, deep); P(11, 27, deep);
                break;
            }
            case "bed_moon":
            {
                Color gold = Hex(0xF6E3A0), shade = Hex(0xC9A85A);
                R(1, 4, 14, 4, Hex(0x2B3160)); H(1, 14, 4, Hex(0x4A5290));
                for (int y = -8; y < 7; y++)
                    for (int x = -1; x < 16; x++)
                    {
                        float a = MathF.Pow(x - 7, 2) + MathF.Pow(y + 1, 2), b = MathF.Pow(x - 9.6f, 2) + MathF.Pow(y + 3, 2);
                        if (a <= 49 && b > 33) P(x, y, a > 40 && x < 7 ? Hex(0xFFF6CF) : b < 40 ? shade : gold);
                    }
                // Its sleeping face, and a star on a thread.
                P(2, -1, shade); P(3, 0, shade); P(4, -1, shade); P(3, 3, shade); P(4, 3, shade);
                var star = frame is 1 or 2 ? Color.White : gold;
                P(11, -3, star); H(10, 12, -2, star); P(11, -1, star);
                Mattress(Hex(0xD9DDF2), Hex(0xF6F7FF), Hex(0xA9B0D6));
                Cover((x, y) => Mix(Hex(0x39408A), Hex(0x1C2050), (y - 13) / 12f), Hex(0xE6E9FA), 0.1f);
                foreach (var ((x, y), i) in new[] { (3, 16), (8, 15), (12, 17), (5, 19), (10, 20), (3, 23), (7, 22), (12, 23) }.Select((p, i) => (p, i)))
                {
                    bool bright = (i + frame) % 4 == 0;
                    P(x, y, bright ? Color.White : gold);
                    if (bright) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) P(x + dx, y + dy, Hex(0x9AA4E0));
                }
                Feet(Hex(0x2B3160));
                break;
            }
            case "bed_dragon":
            {
                Color green = Hex(0x3E8E5A), light = Hex(0x74C47E), dark = Hex(0x235C44), belly = Hex(0xE6D79A), horn = Hex(0xF1E6C8);
                // Horns, the skull, ears like fins, and the snout resting on the pillow end.
                foreach (int s in new[] { -1, 1 })
                {
                    float m = 7.5f + s * 4;
                    for (int k = 0; k < 5; k++) R((int)(m + s * k * 0.7f), -3 - k, k < 3 ? 2 : 1, 1, k > 3 ? Hex(0xBFAE84) : horn);
                    for (int k = 0; k < 4; k++) V((int)MathF.Round(7.5f + s * (7 + k * 0.7f)), -2 + k, 2 + k / 2, k % 2 == 0 ? dark : Hex(0xC9583A));
                }
                E(7.5f, 0.5f, 7, 4.2f, dark); E(7.5f, 0, 6.4f, 3.8f, green); E(6, -1.4f, 3.4f, 1.6f, light);
                E(7.5f, 4, 4.8f, 2.8f, dark); E(7.5f, 3.7f, 4.2f, 2.4f, green); H(5, 9, 3, light);
                P(6, 4, dark); P(9, 4, dark);
                foreach (int x in new[] { 3, 11 })
                    if (frame == 0) { R(x, 0, 2, 2, Hex(0xFFD24A)); P(x + (x < 7 ? 1 : 0), 1, Hex(0x2A1408)); H(x, x + 1, -1, dark); }
                    else { H(x, x + 1, 1, dark); H(x, x + 1, 0, light); }
                Mattress(belly, Hex(0xFBF4DA), Hex(0xBFAE74));
                Cover((x, y) => (y % 3, (x + y / 3 * 2) % 4) switch { (0, 1 or 2) => light, (1, 0) or (2, 0) => dark, (2, 1 or 3) => dark, _ => green }, belly, 0.08f);
                // Claws at the corners, and the tail curled round the foot.
                foreach (int x in new[] { 0, 13 }) { R(x, 25, 3, 2, green); P(x, 27, horn); P(x + 1, 27, horn); P(x + 2, 27, horn); }
                V(16, 14, 24, green); V(17, 16, 24, dark); R(15, 24, 2, 2, green); P(16, 13, light); P(17, 13, Hex(0xC9583A)); P(16, 12, Hex(0xC9583A)); P(17, 12, Hex(0xC9583A));
                break;
            }
            default: // the king's
            {
                Color gold = Hex(0xE2AE3C), hi = Hex(0xFFE58E), dark = Hex(0x94661C), velvet = Hex(0x5A2A86), light = Hex(0x8650B4), deep = Hex(0x3A1860);
                R(0, -3, 16, 11, dark); R(0, -3, 15, 10, gold); R(2, -1, 12, 8, Hex(0xA8263C));
                for (int y = 0; y < 6; y += 2) for (int x = 3 + y / 2 % 2; x < 13; x += 3) { P(x, y, hi); P(x + 1, y + 1, Hex(0x781628)); }
                H(0, 14, -3, hi); V(0, -3, 6, hi);
                // The crown on top.
                R(4, -5, 8, 2, gold); H(4, 11, -5, hi);
                foreach (int x in new[] { 4, 7, 8, 11 }) V(x, -7, -6, gold);
                P(4, -8, hi); P(7, -8, hi); P(8, -8, hi); P(11, -8, hi);
                P(5, -4, Hex(0xD8324A)); P(10, -4, Hex(0x3C8ED8)); P(7, -4, Hex(0x3CB86A)); P(8, -4, Hex(0x3CB86A));
                Mattress(Hex(0xF6EEDC), Color.White, Hex(0xD2C2A0));
                H(4, 11, 11, gold);
                Cover((x, y) => (x % 4, y % 4) switch { (2, 1) => hi, (1, 2) or (3, 2) or (2, 2) => gold, _ => (x + y) % 9 == 0 ? light : velvet }, Color.White, 0.14f);
                // Ermine along the edge.
                R(1, 13, 14, 3, Hex(0xFBF8F2)); H(1, 14, 15, Hex(0xD8D0C8));
                for (int x = 2; x < 15; x += 3) { P(x, 14, Hex(0x2A2028)); P(x, 13, Hex(0x6A606A)); }
                R(0, 25, 16, 2, gold); H(0, 15, 25, hi); H(0, 15, 26, dark);
                E(1, 27, 1.6f, 1.4f, gold); E(14, 27, 1.6f, 1.4f, gold);
                V(1, 16, 24, deep);
                break;
            }
        }
        return c;
    }
}
