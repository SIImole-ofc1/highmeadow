using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The horse stand: an open shed under a thatched roof, straw on the ground, saddles and armour on its back wall, a rail to
/// tie horses to, a basket for the small ones, and a tin for the gold. The horses are drawn live, between the back and the front.
/// </summary>
public static partial class Sprites
{
    /// <summary>For each season: the shed with everything in it; and what's in front of the horses.</summary>
    public static Sprite[] StableBack = null!, StableFront = null!;
    public const int StableW = 116, StableH = 92, StableLeft = 10;
    /// <summary>Where in the picture the lantern hangs.</summary>
    public static readonly Point StableLamp = new(58, 45);

    static void BuildStables()
    {
        StableBack = new Sprite[4];
        StableFront = new Sprite[4];
        for (int s = 0; s < 4; s++)
        {
            int season = s;
            StableBack[s] = Whole(() => MakeStables(season), $"stables{s}");
            StableFront[s] = Whole(() => MakeStableRail(season), $"stables_rail{s}");
        }
    }

    static Canvas MakeStables(int s)
    {
        var c = new Canvas(StableW, StableH);
        bool snow = Pal[s].Snow;
        const int L = 9, R = 106, Eave = 38, Floor = 72;
        // The back wall: upright boards in the shade of the roof, lighter towards the ground.
        for (int y = Eave - 4; y < Floor; y++)
            for (int x = L + 2; x < R - 1; x++)
            {
                int board = (x - L) / 6;
                bool gap = (x - L) % 6 == 0;
                float k = 0.42f + (y - Eave) * 0.011f + Noise.Hash(board, 3, 41) * 0.1f;
                c.Set(x, y, Lit(gap ? WoodDark : Noise.Hash(x, y / 7, 43) < 0.12f ? Wood : WoodLight, gap ? k * 0.72f : k));
            }
        c.HLine(L + 2, R - 2, Eave + 12, Lit(WoodHi, 0.62f));
        c.HLine(L + 2, R - 2, Eave + 13, Lit(WoodDark, 0.6f));

        // On the pegs: a saddle, a bridle, a plate from a suit of horse armour, and a blanket.
        void Peg(int x) { c.Rect(x, Eave + 13, 2, 3, Lit(WoodHi, 0.8f)); }
        foreach (int x in new[] { 20, 36, 76, 94 }) Peg(x);
        c.Ball(21, Eave + 19, 6, 3.4f, Lit(Hex(0xB07040), 0.9f), Lit(Hex(0x8A5230), 0.9f), Lit(Hex(0x5A3420), 0.9f));
        c.Rect(18, Eave + 21, 6, 6, Lit(Hex(0x74462A), 0.9f));
        c.VLine(20, Eave + 27, Eave + 30, Hex(0x3A2418));
        c.HLine(19, 22, Eave + 31, Hex(0xC0C4CC));
        c.Line(37, Eave + 15, 33, Eave + 24, Hex(0x5A3420));
        c.Line(37, Eave + 15, 41, Eave + 24, Hex(0x5A3420));
        c.HLine(33, 41, Eave + 24, Hex(0x5A3420));
        c.Set(33, Eave + 24, GoldM); c.Set(41, Eave + 24, GoldM);
        c.Ball(77, Eave + 21, 5.5f, 6, Hex(0xC4CCD8), Hex(0x8C96A8), Hex(0x565E70));
        for (int y = Eave + 17; y < Eave + 27; y += 3) c.HLine(73, 81, y, Hex(0x5E6678));
        c.Rect(76, Eave + 15, 2, 12, GoldM);
        for (int y = 0; y < 14; y++)
            for (int x = 0; x < 12; x++) c.Set(89 + x, Eave + 15 + y, Lit(x % 4 == 0 && y % 4 == 0 ? Hex(0xF4E4B8) : x % 4 == 0 || y % 4 == 0 ? Hex(0x2E6A48) : Hex(0xB83A34), 0.86f));
        // Straw underfoot, and a pile of bales in the corner.
        for (int y = Floor - 6; y < StableH - 4; y++)
            for (int x = L; x < R + 1; x++)
            {
                float edge = Noise.Smooth(x * 0.3f, y * 0.4f, 47);
                if (y > StableH - 12 && edge < 0.35f + (y - StableH + 12) * 0.06f) continue;
                float n = Noise.Hash(x / 2, y, 48);
                c.Set(x, y, n < 0.18f ? Hex(0xA8843C) : n < 0.5f ? Hex(0xD2AE58) : n < 0.88f ? Hex(0xE2C46E) : Hex(0xF4E09A));
            }
        void Bale(int x, int y)
        {
            c.Rect(x, y, 14, 9, Hex(0xD8B454));
            for (int i = 0; i < 40; i++) c.Set(x + (int)(Noise.Hash(i, x, 51) * 14), y + (int)(Noise.Hash(i, y, 52) * 9), i % 2 == 0 ? Hex(0xF0D88A) : Hex(0xAE8638));
            c.HLine(x, x + 13, y, Hex(0xF4E09A));
            c.HLine(x, x + 13, y + 8, Hex(0x94702E));
            c.VLine(x + 3, y, y + 8, Hex(0x8A4A30));
            c.VLine(x + 10, y, y + 8, Hex(0x8A4A30));
        }
        Bale(L + 3, Floor - 9);
        Bale(R - 17, Floor - 9);
        Bale(R - 14, Floor - 17);

        // Posts, with the sun on their left edge.
        foreach (int x in new[] { L, 56, R - 3 })
        {
            c.Rect(x, Eave - 2, 4, StableH - 7 - Eave, Wood);
            c.VLine(x, Eave - 2, StableH - 10, WoodHi);
            c.VLine(x + 3, Eave - 2, StableH - 10, WoodDark);
            c.Rect(x - 1, StableH - 11, 6, 3, Hex(0x8C8890));
            c.HLine(x - 1, x + 4, StableH - 11, Hex(0xB8B4BC));
        }
        // The thatch: a hipped roof, straw laid in rows, with a ridge of its own and a shadow under the eave.
        for (int y = 6; y <= Eave; y++)
        {
            float down = (y - 6f) / (Eave - 6);
            int x0 = (int)MathF.Round(MathHelper.Lerp(24, 1, down)), x1 = (int)MathF.Round(MathHelper.Lerp(StableW - 25, StableW - 2, down));
            for (int x = x0; x <= x1; x++)
            {
                float n = Noise.Hash(x, y / 3, 61), row = (y + (int)(Noise.Smooth(x * 0.4f, 0, 62) * 3)) % 8;
                var k = row == 0 ? Hex(0x7E5E2C) : row == 1 ? Hex(0xF0D488) : n < 0.24f ? Hex(0xA8823E) : n < 0.7f ? Hex(0xC8A254) : Hex(0xDEBE70);
                k = Lit(k, x < x0 + 7 ? 1.08f : x > x1 - 16 ? 0.8f : 1);
                if (y >= Eave - 1 && Noise.Hash(x, 7, 63) < 0.3f) continue;
                if (y == Eave) k = Lit(k, 0.6f);
                if (snow && (y < 12 + Noise.Smooth(x * 0.2f, 3, 64) * 14 || Noise.Smooth(x * 0.14f, y * 0.2f, 65) > 0.52f)) k = y % 7 == 0 ? Hex(0xD4E0EE) : Hex(0xF4F8FC);
                else if (!snow && Noise.Smooth(x * 0.12f, y * 0.16f, 66) > 0.72f) k = k.Mix(Hex(0x7E9A44), 0.55f);
                c.Set(x, y, k);
            }
        }
        for (int x = 23; x < StableW - 23; x++)
        {
            c.Rect(x, 3, 1, 5, x % 7 is 0 or 1 ? Hex(0x8A5A34) : snow ? Hex(0xF8FBFF) : x % 2 == 0 ? Hex(0xE2C274) : Hex(0xB48E48));
            if (x % 14 == 3) c.Line(x, 2, x + 4, 8, Hex(0x6E4628));
        }
        for (int x = L + 4; x < R - 3; x++) if (c.Has(x, Eave + 1)) c.Tint(x, Eave + 1, Color.Black.Alpha(0.4f));
        for (int x = L + 4; x < R - 3; x++) if (c.Has(x, Eave + 2)) c.Tint(x, Eave + 2, Color.Black.Alpha(0.22f));

        // The sign on the roof: a horse's head on a board, with a horseshoe either side.
        c.Rect(43, 14, 30, 17, Hex(0x5A3620));
        c.Rect(44, 15, 28, 15, Hex(0xF2E2BC));
        c.HLine(44, 71, 15, Hex(0xFFF6DC));
        c.HLine(44, 71, 29, Hex(0xC8AE7C));
        Color ink = Hex(0x7A3A24);
        c.Poly(ink, new Vector2(53, 29), new Vector2(54, 21), new Vector2(57, 17), new Vector2(60, 18), new Vector2(65, 23), new Vector2(63, 26), new Vector2(60, 24), new Vector2(60, 29));
        c.Line(57, 18, 57, 16, ink);
        c.Set(59, 20, Hex(0xF2E2BC));
        foreach (int x in new[] { 46, 67 })
        {
            c.VLine(x, 19, 24, Hex(0x8C96A8)); c.VLine(x + 3, 19, 24, Hex(0x5E6678));
            c.HLine(x + 1, x + 2, 18, Hex(0xC4CCD8)); c.HLine(x + 1, x + 2, 19, Hex(0x8C96A8));
        }
        c.VLine(48, 9, 14, Hex(0x3A2418)); c.VLine(67, 9, 14, Hex(0x3A2418));
        // A lantern on the middle post.
        c.HLine(56, 60, 41, Hex(0x3A3440));
        c.Rect(StableLamp.X - 2, StableLamp.Y - 2, 5, 6, Hex(0x3A3440));
        c.Rect(StableLamp.X - 1, StableLamp.Y - 1, 3, 4, Hex(0xFFD878));
        c.Set(StableLamp.X, StableLamp.Y, Hex(0xFFF8DC));
        c.Outline(Outline);
        return c;
    }

    /// <summary>The rail with the trough under it, the basket, the board, and the tin on its post.</summary>
    static Canvas MakeStableRail(int s)
    {
        var c = new Canvas(StableW, StableH);
        const int G = StableH - 3;
        bool snow = Pal[s].Snow;
        void Post(int x, int top)
        {
            c.Rect(x, top, 3, G - top, Wood);
            c.VLine(x, top, G - 1, WoodHi);
            c.VLine(x + 2, top, G - 1, WoodDark);
            if (snow) c.HLine(x, x + 2, top - 1, Hex(0xF4F8FC));
        }
        foreach (int x in new[] { 34, 78 }) Post(x, G - 17);
        for (int i = 0; i < 2; i++)
        {
            int y = G - 14 + i * 5;
            c.Rect(32, y, 51, 2, WoodLight);
            c.HLine(32, 82, y, snow && i == 0 ? Hex(0xF4F8FC) : WoodHi);
            c.HLine(32, 82, y + 2, WoodDark);
        }
        // The trough, full of hay.
        c.Rect(41, G - 7, 33, 6, Wood);
        c.HLine(40, 74, G - 7, WoodHi);
        c.HLine(41, 73, G - 2, WoodDark);
        for (int x = 42; x < 73; x++) c.VLine(x, G - 8 - (int)(Noise.Hash(x, 1, 71) * 3), G - 8, x % 3 == 0 ? Hex(0xF4E09A) : x % 3 == 1 ? Hex(0xD2AE58) : Hex(0x9CB04A));
        // A blackboard on the left.
        c.Line(6, G - 1, 8, G - 17, WoodDark); c.Line(20, G - 1, 18, G - 17, WoodDark);
        c.Rect(5, G - 18, 17, 13, WoodLight);
        c.Rect(6, G - 17, 15, 11, Hex(0x2E3A36));
        foreach (var (x, y, w) in new[] { (8, -15, 9), (8, -13, 6), (8, -11, 10), (8, -9, 5) }) c.HLine(x, x + w, G + y, Hex(0xD8DED4));
        // On the right the basket of kittens and puppies, and the tin with a slot in its lid.
        c.Ellipse(92, G - 4, 9, 4, Hex(0x8A5A30));
        for (int x = 83; x < 102; x++) for (int y = G - 6; y < G - 1; y++) if (c.Has(x, y)) c.Set(x, y, (x + y * 2) % 4 < 2 ? Hex(0xC08A4C) : Hex(0x94622F));
        c.Ellipse(92, G - 7, 9, 2.4f, Hex(0x6A4224));
        c.Ellipse(92, G - 7, 7.6f, 1.7f, Hex(0xE8D8B4));
        void Head(int x, int y, Color fur, bool cat)
        {
            c.Ball(x, y, 2.7f, 2.4f, fur.Mix(Color.White, 0.25f), fur, fur.Mul(0.74f));
            if (cat) { c.Set(x - 2, y - 3, fur); c.Set(x + 2, y - 3, fur); c.Set(x - 2, y - 2, fur); c.Set(x + 2, y - 2, fur); }
            else { c.Rect(x - 3, y - 1, 1, 3, fur.Mul(0.6f)); c.Rect(x + 3, y - 1, 1, 3, fur.Mul(0.6f)); }
            c.Set(x - 1, y, Hex(0x1C1218)); c.Set(x + 1, y, Hex(0x1C1218)); c.Set(x, y + 1, cat ? Hex(0xE88C94) : Hex(0x1C1218));
        }
        Head(87, G - 10, Hex(0xE8944A), true);
        Head(93, G - 11, Hex(0xF4E8D8), false);
        Head(98, G - 10, Hex(0x4A4654), true);
        c.Rect(107, G - 11, 3, 10, WoodDark);
        c.Rect(105, G - 17, 7, 6, Hex(0x5C8AC0));
        c.HLine(105, 111, G - 17, Hex(0x9CC0E8));
        c.HLine(107, 109, G - 17, Hex(0x1C2434));
        c.HLine(105, 111, G - 14, GoldM);
        c.Outline(Outline);
        return c;
    }
}
