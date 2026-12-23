using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Bruno's seed stand on the village square, in the same fake depth as Tobiah's across the way: a red and
/// cream canvas roof seen from above, sagging a little between its rafters, with a painted board on the
/// ridge. Under it a cabinet of little seed drawers; in front a counter with its top in the sun, seed
/// packets in a rack on it, and open sacks and trays of seedlings standing before it. Bruno stands
/// between the back and the front. After hours the canvas is let down and the lantern stays lit.
/// </summary>
public static partial class Sprites
{
    public static Sprite[] SeedStandBack = null!;  // [season], behind Bruno
    public static Sprite[] SeedStandFront = null!; // [season], open
    public static Sprite[] SeedStandShut = null!;  // [season], after hours
    /// <summary>The stand's picture; its 3 by 2 tiles begin <see cref="SeedStandLeft"/> pixels in.</summary>
    public const int SeedStandW = 68, SeedStandH = 66, SeedStandLeft = 10;

    /// <summary>The flame of the lantern on its right post, in the picture.</summary>
    public static readonly Point SeedStandLamp = new(62, 34);

    static readonly Color CanvasRed = Hex(0xC4483A), SackCloth = Hex(0xC9A274), SackDark = Hex(0x9A7648), Brass = Hex(0xE0B050);

    static void BuildSeedStand()
    {
        SeedStandBack = new Sprite[4];
        SeedStandFront = new Sprite[4];
        SeedStandShut = new Sprite[4];
        for (int s = 0; s < 4; s++)
        {
            SeedStandBack[s] = Whole(() => MakeSeedStandBack(), $"seedstand_back{s}");
            SeedStandFront[s] = Whole(() => MakeSeedStand(s, shut: false), $"seedstand{s}");
            SeedStandShut[s] = Whole(() => MakeSeedStand(s, shut: true), $"seedstand_shut{s}");
        }
    }

    // The little letters on its boards, three pixels wide.
    static readonly Dictionary<char, string> StandLetters = new()
    {
        ['S'] = "###" + "#.." + "###" + "..#" + "###",
        ['E'] = "###" + "#.." + "##." + "#.." + "###",
        ['D'] = "##." + "#.#" + "#.#" + "#.#" + "##.",
        ['C'] = "###" + "#.." + "#.." + "#.." + "###",
        ['L'] = "#.." + "#.." + "#.." + "#.." + "###",
        ['O'] = "###" + "#.#" + "#.#" + "#.#" + "###",
    };

    static void StandWord(Canvas c, string word, int x, int y, Color ink, Color? under = null)
    {
        foreach (char ch in word)
        {
            var dots = StandLetters[ch];
            for (int i = 0; i < 15; i++)
                if (dots[i] == '#')
                {
                    c.Set(x + i % 3, y + i / 3, ink);
                    if (under is { } u && (i >= 12 || dots[i + 3] != '#')) c.Set(x + i % 3, y + i / 3 + 1, u);
                }
            x += 4;
        }
    }

    // ───────────────────────── Behind Bruno ─────────────────────────

    static Canvas MakeSeedStandBack()
    {
        var c = new Canvas(SeedStandW, SeedStandH);
        // The dusk under the canvas.
        for (int y = 21; y < 50; y++)
            for (int x = 12; x < 56; x++)
                c.Set(x, y, Lit(Hex(0x54382A), 0.55f + (y - 21) * 0.008f));
        // A cabinet with rows of little drawers, a coloured label and a brass knob on each.
        c.Rect(15, 28, 38, 20, Lit(WoodDark, 0.75f));
        c.HLine(14, 53, 27, Lit(WoodHi, 0.8f));
        c.HLine(14, 53, 28, Lit(WoodDark, 0.6f));
        var labels = new[] { 0xD9435E, 0x6DA24A, 0xF2C14E, 0x9067D6, 0xE0782A, 0xF2E6C9, 0x5A8AD0, 0xC9453A };
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 5; col++)
            {
                int x = 16 + col * 7 + (col > 2 ? 1 : 0), y = 30 + row * 6;
                float k = 0.86f - col * 0.03f - (row == 0 ? 0.08f : 0);
                c.Rect(x, y, 6, 4, Lit(Wood, k));
                c.HLine(x, x + 5, y, Lit(WoodLight, k));
                c.VLine(x + 5, y, y + 3, Lit(WoodDark, k));
                c.Rect(x + 1, y + 1, 3, 2, Lit(Hex((uint)labels[(row * 5 + col * 3) % labels.Length]), k));
                c.Set(x + 4, y + 2, Lit(Brass, k));
            }
        // Jars and a paper bag on top of it, up under the canvas.
        foreach (var (x, col) in new[] { (17, Hex(0xE0782A)), (22, Hex(0x6DA24A)), (43, Hex(0xF2C14E)), (48, Hex(0x9067D6)) })
        {
            c.Rect(x, 22, 4, 5, Lit(Hex(0xBFD8E0), 0.66f));
            c.Rect(x, 24, 4, 3, Lit(col, 0.7f));
            c.Set(x, 23, Lit(Hex(0xFFFFFF), 0.75f));
        }
        // The canvas roof's shade, darkest right under it.
        for (int x = 12; x < 56; x++)
            for (int y = 21; y < 30; y++) Shade(c, x, y, 0.62f + (y - 21) * 0.04f);
        // The two back posts.
        foreach (int x in new[] { 14, 52 })
        {
            c.Rect(x, 22, 2, 26, Lit(WoodDark, 0.75f));
            c.VLine(x, 24, 47, Lit(Wood, 0.75f));
        }
        return c;
    }

    // ───────────────────────── In front of him ─────────────────────────

    static Canvas MakeSeedStand(int s, bool shut)
    {
        var c = new Canvas(SeedStandW, SeedStandH);
        bool snow = Pal[s].Snow;
        const int L = 11, R = 56;          // outer edges of the front posts
        const int Top = 46, Edge = 51;     // the counter's top, from its back to its front edge
        const int Ground = SeedStandH - 2; // the last row things stand on

        if (shut) LetDown(c, L + 3, R - 3, 24, Top);

        // The two front posts, their left edges in the sun.
        foreach (int x in new[] { L, R - 2 })
        {
            c.Rect(x, 20, 3, Ground - 20, Wood);
            c.VLine(x, 20, Ground - 1, WoodHi);
            c.VLine(x + 2, 20, Ground - 1, Lit(WoodDark, 0.85f));
            // The shade of the roof on them, and a brace up to the front bar.
            for (int y = 20; y < 31; y++) for (int i = 0; i < 3; i++) Shade(c, x + i, y, 0.78f);
        }

        if (!shut) HangingThings(c, s);

        // The counter: planks on top in the sun, boards in front a step darker towards the right.
        for (int y = Top; y <= Edge; y++)
            for (int x = L - 2; x <= R + 2; x++)
            {
                float n = Noise.Hash(x / 5, y / 2, 611) * 0.08f;
                var col = y == Edge ? WoodLight : WoodHi;
                float k = 1.1f + n - (x - L) / 46f * 0.12f - (y == Top + 3 ? 0.13f : 0);
                c.Set(x, y, Lit(col, k));
            }
        c.HLine(L - 2, R + 2, Top, Lit(WoodHi, 1.24f));
        for (int y = Edge + 1; y < Ground; y++)
            for (int x = L; x <= R; x++)
            {
                bool joint = (x - L) % 6 == 5;
                float k = 1.0f - (x - L) / 46f * 0.16f - (y - Edge) * 0.012f;
                if (y <= Edge + 2) k -= 0.2f; // the shade under the counter's edge
                c.Set(x, y, Lit(joint ? Wood : WoodLight, joint ? k * 0.88f : k));
            }
        c.HLine(L, R, Ground - 1, Lit(WoodDark, 0.8f));

        // A slate with today's price, chalked by hand.
        c.Rect(28, 54, 13, 9, WoodDark);
        c.HLine(28, 40, 54, WoodHi);
        c.VLine(28, 54, 62, WoodLight);
        c.Rect(29, 55, 11, 7, Hex(0x35393C));
        var chalk = Hex(0xE8E4D8);
        c.Set(31, 57, Hex(0x9FD07A)); c.Set(33, 57, Hex(0x9FD07A)); c.Set(32, 58, Hex(0x9FD07A)); c.VLine(32, 59, 60, Hex(0x9FD07A));
        c.HLine(35, 38, 57, chalk);
        c.HLine(35, 37, 59, chalk.Mul(0.85f));
        c.Set(38, 60, Hex(0xF2C14E));

        // What stands on the counter.
        if (shut) CoveredRack(c);
        else
        {
            PacketRack(c, s);
            SeedBowl(c, 42, 48);
            FlowerPot(c, 50, 50, s);
        }

        // What stands on the ground before it: two sacks and a tray of seedlings.
        Sack(c, 15, Ground, 6, 13, shut, Hex(0xF2CE62), Hex(0xD8A838), Hex(0xA87820));
        Sack(c, 24, Ground, 4, 10, shut, Hex(0x7A6A62), Hex(0x4A3E3C), Hex(0x2E2628));
        SeedlingTray(c, 43, Ground, s, shut);

        Awning(c, s);
        RidgeBoard(c);
        FlowerBasket(c, 6, 27, s);
        PostLantern(c, R + 1, 27);
        c.Outline(Outline);
        if (snow) SnowOnStand(c, shut);
        return c;
    }

    /// <summary>The canvas roof: stripes running back, each bay sagging between two rafters, and a scalloped edge hanging down in front.</summary>
    static void Awning(Canvas c, int s)
    {
        const int X0 = 6, W = 56, Back = 6, Front = 21;
        for (int y = Back; y <= Front; y++)
        {
            float t = (y - Back) / (float)(Front - Back); // 0 at the ridge, 1 at the front bar
            float inset = (1 - t) * 3;
            for (int x = 0; x < W; x++)
            {
                if (x < inset || x > W - 1 - inset) continue;
                float u = (x + 0.5f - inset) / (W - 2 * inset);   // 0..1 across, the same stripe all the way back
                bool red = (int)(u * 8) % 2 == 0;
                float bay = u * 4 % 1;                             // 0..1 between two rafters
                float k = 1.12f - t * 0.1f - u * 0.12f;
                k += (bay - 0.5f) * 0.16f * (0.4f + 0.6f * t);     // it sags: the right half of a bay faces the sun
                if (bay < 0.09f) k += 0.1f;                        // the cloth stretched over the rafter
                if (y == Back) k += 0.1f;
                float seam = u * 8 % 1;
                if (seam < 0.12f) k -= 0.07f;                      // the stripes are sewn together
                c.Set(X0 + x, y, Lit(red ? CanvasRed : CanvasCream, k));
            }
        }
        // The front bar's shade, then the edge with its scallops, each hemmed in the other colour.
        for (int x = 0; x < W; x++)
        {
            bool red = x / 7 % 2 == 0;
            int k = x % 7;
            int drop = k is 0 or 6 ? 3 : k is 1 or 5 ? 4 : 5;
            var col = red ? CanvasRed : CanvasCream;
            for (int d = 0; d < drop; d++)
            {
                bool hem = d == drop - 1;
                float light = 0.86f - d * 0.035f - x / (float)W * 0.06f + (k is 1 or 2 ? 0.07f : 0);
                c.Set(X0 + x, Front + 1 + d, Lit(hem ? (red ? CanvasCream : CanvasRed) : col, light));
            }
        }
        c.HLine(X0, X0 + W - 1, Front + 1, Lit(WoodDark, 0.95f));
    }

    /// <summary>The board on the ridge: a sprout, and SEEDS in cream on green.</summary>
    static void RidgeBoard(Canvas c)
    {
        const int X = 16, W = 36;
        var green = Hex(0x3F6B45);
        c.Rect(X + 4, 8, 2, 3, WoodDark);
        c.Rect(X + W - 6, 8, 2, 3, WoodDark);
        c.Rect(X, 1, W, 9, WoodLight);
        c.HLine(X, X + W - 1, 1, WoodHi);
        c.HLine(X, X + W - 1, 9, WoodDark);
        c.VLine(X + W - 1, 1, 9, Wood);
        for (int y = 2; y < 9; y++)
            for (int x = X + 1; x < X + W - 1; x++)
                c.Set(x, y, Lit(green, 1.06f - (x - X) / (float)W * 0.12f - (y == 2 ? 0.14f : 0)));
        // The sprout.
        c.VLine(X + 6, 5, 7, Hex(0x9FD07A));
        c.Set(X + 5, 4, Hex(0xC8EC98)); c.Set(X + 4, 3, Hex(0xC8EC98)); c.Set(X + 5, 3, Hex(0x9FD07A)); c.Set(X + 4, 4, Hex(0x9FD07A));
        c.Set(X + 7, 4, Hex(0x9FD07A)); c.Set(X + 8, 3, Hex(0xB4E088)); c.Set(X + 8, 4, Hex(0x7AB45A));
        c.HLine(X + 4, X + 8, 8, Hex(0x7A4A2A));
        StandWord(c, "SEEDS", X + 13, 3, Hex(0xFFF3D6), Lit(green, 0.7f));
        // Two nails.
        c.Set(X + 1, 5, Hex(0xE8D8B0));
        c.Set(X + W - 2, 5, Hex(0xC8B890));
    }

    /// <summary>Bunches tied to the front bar, clear of Bruno's face: herbs and a plait of garlic, corn and chillies.</summary>
    static void HangingThings(Canvas c, int s)
    {
        // Lavender (in winter, bay leaves).
        var bud = s == 3 ? Hex(0x4E7A4A) : Hex(0x9A78D8);
        for (int i = -1; i <= 1; i++)
        {
            c.Line(18, 26, 18 + i, 30, Hex(0x6E8A4A));
            c.VLine(18 + i * 1, 31, 34 - Math.Abs(i), Lit(bud, i < 0 ? 1.15f : i == 0 ? 1f : 0.82f));
        }
        c.HLine(17, 19, 29, Hex(0xE8D8B0));
        // Garlic.
        c.VLine(23, 26, 28, Hex(0xC8B890));
        for (int i = 0; i < 3; i++)
        {
            int y = 29 + i * 2;
            c.Set(22, y, Hex(0xFFFDF4)); c.Set(23, y, Hex(0xF0E8E0)); c.Set(24, y, Hex(0xCDBFC8));
            c.Set(22 + (i & 1), y + 1, Hex(0xD8CCD0)); c.Set(23 + (i & 1), y + 1, Hex(0xBBAAB4));
        }
        // Two cobs of corn, their husks drawn up.
        foreach (int x in new[] { 45, 48 })
        {
            c.VLine(x, 26, 28, Hex(0xB8B06A));
            c.Set(x - 1, 28, Hex(0x9A9A4A)); c.Set(x + 1, 28, Hex(0x7E8238));
            c.Rect(x - 1, 29, 2, 5, Hex(0xF2C84E));
            c.VLine(x + 1, 29, 33, Hex(0xC8942A));
            c.Set(x - 1, 30, Hex(0xFFE890)); c.Set(x, 32, Hex(0xD8A838)); c.Set(x, 30, Hex(0xE8B840));
        }
        // Chillies.
        c.VLine(52, 26, 27, Hex(0x5E8A3A));
        for (int i = 0; i < 3; i++)
        {
            c.VLine(51 + i, 28 + i % 2, 32 - (i == 2 ? 1 : 0), i == 0 ? Hex(0xF0604A) : i == 1 ? Hex(0xD03A2E) : Hex(0x9A2A24));
        }
    }

    /// <summary>The rack of seed packets: two rows, each packet with a picture of what grows from it.</summary>
    static void PacketRack(Canvas c, int s)
    {
        uint[] kinds = s switch
        {
            0 => new uint[] { 0xD9435E, 0x7AB84A, 0xF0E8F4, 0xE0782A },
            1 => new uint[] { 0xE0402E, 0x5A72C8, 0xE8C040, 0xF090B0 },
            2 => new uint[] { 0xE0782A, 0x9067D6, 0xC9453A, 0xC8A274 },
            _ => new uint[] { 0xA8C88A, 0xE8F0F8, 0xD87830, 0xC9453A },
        };
        void Packet(int x, int y, uint kind, float k)
        {
            c.Rect(x, y, 4, 7, Lit(Hex(0xFFF6DC), k));
            c.HLine(x, x + 3, y, Lit(Hex(kind), k * 0.95f));
            c.Rect(x + 1, y + 3, 2, 2, Lit(Hex(kind), k));
            c.Set(x + 1, y + 2, Lit(Hex(0x5E9A3A), k));
            c.VLine(x + 3, y + 1, y + 6, Lit(Hex(0xD8C8A0), k));
        }
        for (int i = 0; i < 3; i++) Packet(14 + i * 4, 36, kinds[(i + 1) % 4], 0.86f);
        // A step down to the front row, its shade on the row behind.
        for (int i = 0; i < 3; i++) Packet(13 + i * 4 + (i > 1 ? 1 : 0), 40, kinds[i % 4], 1.06f - i * 0.03f);
        // The rack itself.
        c.Rect(12, 46, 15, 3, Wood);
        c.HLine(12, 26, 46, Lit(WoodHi, 1.1f));
        c.VLine(26, 46, 48, WoodDark);
        c.HLine(13, 27, 49, Lit(WoodLight, 0.72f)); // its shade on the counter
    }

    /// <summary>After hours: the rack and the bowl under one cloth.</summary>
    static void CoveredRack(Canvas c)
    {
        for (int x = 13; x < 28; x++)
        {
            float u = (x - 13) / 14f;
            int top = 41 + (int)MathF.Round(3 * MathF.Pow(MathF.Abs(u - 0.45f) * 2, 3)) + (x % 5 == 0 ? 1 : 0);
            for (int y = top; y < 50; y++)
                c.Set(x, y, Lit(CanvasCream, 1.02f - u * 0.22f - (x % 5 == 4 ? 0.12f : 0) - (y - top) * 0.012f));
        }
    }

    /// <summary>A wooden bowl of seeds with a scoop in it.</summary>
    static void SeedBowl(Canvas c, int cx, int cy)
    {
        c.Ellipse(cx, cy - 2, 4, 1.8f, Hex(0xE8C058));
        c.HLine(cx - 2, cx, cy - 3, Hex(0xFFE890));
        c.HLine(cx - 4, cx + 3, cy - 1, Lit(WoodHi, 1.1f));
        c.HLine(cx - 3, cx + 2, cy, Wood);
        c.HLine(cx - 2, cx + 1, cy + 1, WoodDark);
        c.Line(cx + 1, cy - 3, cx + 4, cy - 6, Metal);
        c.Set(cx + 4, cy - 6, MetalLight);
    }

    /// <summary>A clay pot with a flower of the season: a tulip, a sunflower, asters, or a sprig of holly.</summary>
    static void FlowerPot(Canvas c, int cx, int foot, int s)
    {
        var clay = Hex(0xC06A44);
        for (int y = foot - 5; y <= foot; y++)
        {
            int half = y < foot - 3 ? 3 : 2;
            for (int x = cx - half; x <= cx + half - 1; x++)
                c.Set(x, y, Lit(clay, 1.16f - (x - cx + half) / (2f * half) * 0.4f - (y == foot - 3 ? 0.2f : 0)));
        }
        var leaf = Hex(0x5E9A3A);
        switch (s)
        {
            case 0:
                foreach (var (dx, h, col) in new[] { (-2, 5, Hex(0xE85A6E)), (1, 7, Hex(0xF2C14E)) })
                {
                    c.VLine(cx + dx, foot - 6 - h, foot - 6, leaf);
                    c.Rect(cx + dx - 1, foot - 9 - h, 3, 3, col);
                    c.Set(cx + dx - 1, foot - 9 - h, Lit(col, 1.3f));
                    c.VLine(cx + dx + 1, foot - 9 - h, foot - 7 - h, Lit(col, 0.8f));
                }
                break;
            case 1:
                c.VLine(cx, foot - 13, foot - 6, leaf);
                c.HLine(cx - 2, cx - 1, foot - 8, Lit(leaf, 1.1f));
                c.HLine(cx + 1, cx + 2, foot - 9, Lit(leaf, 0.85f));
                c.Ball(cx + 0.5f, foot - 15.5f, 3.4f, 3.4f, Hex(0xFFE070), Hex(0xF2B830), Hex(0xC88420));
                c.Rect(cx - 1, foot - 17, 3, 3, Hex(0x6B4226));
                c.Set(cx - 1, foot - 17, Hex(0x8E5E38));
                break;
            case 2:
                foreach (var (dx, dy, col) in new[] { (-2, 8, Hex(0xB48AE8)), (1, 10, Hex(0xE88A4A)), (2, 7, Hex(0x9A6AD0)) })
                {
                    c.VLine(cx + dx, foot - dy, foot - 6, leaf);
                    c.Rect(cx + dx - 1, foot - dy - 2, 3, 2, col);
                    c.Set(cx + dx - 1, foot - dy - 2, Lit(col, 1.3f));
                    c.Set(cx + dx, foot - dy - 1, Hex(0xF2C14E));
                }
                break;
            default:
                foreach (var (dx, dy) in new[] { (-3, 7), (-1, 9), (1, 8), (2, 10), (3, 7) })
                {
                    c.Line(cx, foot - 6, cx + dx, foot - dy, Hex(0x2E5A4A));
                    c.Set(cx + dx, foot - dy - 1, Hex(0x3B7050));
                }
                c.Set(cx - 1, foot - 7, Hex(0xE04030)); c.Set(cx + 1, foot - 9, Hex(0xE04030)); c.Set(cx + 2, foot - 7, Hex(0xC03028));
                break;
        }
    }

    /// <summary>A burlap sack: open with its rim rolled down and heaped with seeds, or tied up for the night.</summary>
    static void Sack(Canvas c, int cx, int foot, int half, int tall, bool tied, Color light, Color mid, Color dark)
    {
        int top = foot - tall;
        // Its shade on the counter behind it, to the right.
        for (int y = top + 2; y < foot; y++) for (int x = cx + half; x < cx + half + 3; x++) Shade(c, x, y, 0.74f);
        for (int y = top + 2; y <= foot; y++)
        {
            float t = (y - top) / (float)tall;
            // It bulges towards its foot and stands flat on the ground.
            float w = half + (t > 0.35f ? 0.8f : 0) - (y == foot ? 1 : 0) - (tied && t < 0.35f ? (0.35f - t) * half * 2.2f : 0);
            for (int x = (int)MathF.Ceiling(cx - w); x <= (int)MathF.Floor(cx + w); x++)
            {
                float u = (x - cx) / (half + 1f);
                float k = 1.08f - (u + 1) * 0.2f - t * 0.08f;
                bool weave = (x + y) % 2 == 0;
                c.Set(x, y, Lit(weave ? SackCloth : SackCloth.Mix(SackDark, 0.18f), k));
            }
        }
        // A stamp on its belly: a leaf.
        if (half >= 5)
        {
            c.HLine(cx - 1, cx + 1, foot - 5, Hex(0x5E8A4A));
            c.HLine(cx - 1, cx, foot - 6, Hex(0x5E8A4A));
            c.Set(cx - 2, foot - 4, Hex(0x5E8A4A));
        }
        if (tied)
        {
            c.HLine(cx - 1, cx + 1, top + 2, Hex(0xE8D8B0));
            c.Set(cx - 2, top, SackCloth); c.Set(cx, top, Lit(SackCloth, 1.1f)); c.Set(cx + 2, top, SackDark);
            c.HLine(cx - 2, cx + 1, top + 1, SackCloth);
            return;
        }
        // The heap inside, then the rolled rim round it, thicker in front.
        c.Ellipse(cx + 0.5f, top + 2, half + 0.6f, 2.6f, Lit(SackCloth, 1.12f));
        c.Ellipse(cx + 0.5f, top + 1.6f, half - 1f, 1.8f, mid);
        c.Ellipse(cx, top + 0.6f, half - 2f, 1.4f, light);
        for (int x = cx - half + 2; x <= cx + half - 2; x++)
            for (int y = top - 1; y <= top + 3; y++)
                if (Noise.Hash(x, y, 77 + half) is var n && (c.Get(x, y) == mid || c.Get(x, y) == light))
                    if (n < 0.24f) c.Set(x, y, dark); else if (n > 0.86f) c.Set(x, y, Lit(light, 1.3f));
        c.HLine(cx - half + 1, cx + half - 1, top + 5, Lit(SackDark, 0.9f)); // the shade under the roll
    }

    /// <summary>A wooden tray with rows of seedlings in little peat pots.</summary>
    static void SeedlingTray(Canvas c, int x, int foot, int s, bool shut)
    {
        const int W = 13, H = 6;
        int y = foot - H + 1;
        for (int yy = y - 3; yy < foot; yy++) for (int i = 0; i < 2; i++) Shade(c, x + W + i, yy, 0.74f);
        // Looking down into it: dark earth, and the far edge.
        c.Rect(x, y - 3, W, 3, Hex(0x4A3022));
        c.HLine(x, x + W - 1, y - 3, WoodLight);
        for (int yy = y; yy <= foot; yy++)
            for (int xx = x; xx < x + W; xx++)
            {
                bool gap = (yy - y) % 3 == 2;
                c.Set(xx, yy, Lit(gap ? WoodDark : yy == y ? WoodHi : WoodLight, 1.06f - (xx - x) / (float)W * 0.24f));
            }
        c.VLine(x + 1, y + 1, foot - 1, WoodDark);
        c.VLine(x + W - 2, y + 1, foot - 1, Lit(WoodDark, 0.85f));
        if (shut)
        {
            // A piece of sacking laid over them against the night's cold.
            for (int xx = x; xx < x + W; xx++)
                for (int yy = y - 5 + (xx % 4 == 0 ? 1 : 0); yy < y + 1; yy++)
                    c.Set(xx, yy, Lit(SackCloth, 1.05f - (xx - x) / (float)W * 0.25f - (xx % 4 == 3 ? 0.1f : 0)));
            return;
        }
        var (leaf, tip) = s switch
        {
            0 => (Hex(0x6DB04A), Hex(0xB4E078)),
            1 => (Hex(0x4E9A3A), Hex(0xE85A4A)),
            2 => (Hex(0x6E8A3A), Hex(0xE8903A)),
            _ => (Hex(0x3B7050), Hex(0xE04030)),
        };
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 4 - row; i++)
            {
                int px = x + 1 + i * 3 + row * 2, py = y - 2 + row;
                float k = row == 0 ? 0.9f : 1.08f;
                int h = 3 + (int)(Noise.Hash(i, row, 41 + s) * 2.4f);
                c.VLine(px, py - h + 1, py, Lit(leaf, k * 0.88f));
                c.Set(px - 1, py - h, Lit(leaf, k * 1.12f));
                c.Set(px + 1, py - h, Lit(leaf, k));
                c.Set(px, py - h, (i + row) % 2 == 0 ? Lit(tip, k) : Lit(leaf, k * 1.12f));
                if (h > 3) c.Set(px - 1, py - 1, Lit(leaf, k));
            }
    }

    /// <summary>A basket of flowers hanging from the corner of the roof.</summary>
    static void FlowerBasket(Canvas c, int cx, int top, int s)
    {
        c.Line(cx, top, cx - 3, top + 5, Hex(0x8A7A5A));
        c.Line(cx, top, cx + 3, top + 5, Hex(0x6A5A42));
        for (int y = 0; y < 4; y++)
        {
            int half = 4 - y / 2 - (y == 3 ? 1 : 0);
            for (int x = -half; x <= half; x++)
                c.Set(cx + x, top + 7 + y, Lit((x + y) % 2 == 0 ? Hex(0xB08A5E) : Hex(0x957250), 1.1f - (x + half) * 0.05f));
        }
        var greens = s == 3 ? (Hex(0x2E5A4A), Hex(0x406E58)) : s == 2 ? (Hex(0x7A7A34), Hex(0xA69C4B)) : (Hex(0x4E8A38), Hex(0x7AB84A));
        var blooms = s switch
        {
            0 => new[] { Hex(0xF090B0), Hex(0xFFF3D6), Hex(0xC9A0F0) },
            1 => new[] { Hex(0xE85040), Hex(0xFFD860), Hex(0xF08AB0) },
            2 => new[] { Hex(0xE88A3A), Hex(0xC9453A), Hex(0xF2C14E) },
            _ => new[] { Hex(0xE04030), Hex(0xE04030), Hex(0xFFFFFF) },
        };
        for (int x = -5; x <= 5; x++)
        {
            int up = 6 - Math.Abs(x) * Math.Abs(x) / 7;
            for (int y = 0; y < up; y++)
            {
                float n = Noise.Hash(cx + x, y, 519 + s);
                var col = n < 0.5f ? greens.Item1 : greens.Item2;
                if (n > 0.72f) col = blooms[(int)(n * 100) % 3];
                c.Set(cx + x, top + 7 - y, Lit(col, 1.08f - (x + 5) * 0.03f));
            }
        }
        // It trails over the edge.
        foreach (var (dx, len) in new[] { (-5, 3), (-3, 2), (4, 4) })
            for (int y = 0; y < len; y++) c.Set(cx + dx, top + 8 + y, y == len - 1 ? blooms[(dx + 6) % 3] : greens.Item1);
    }

    /// <summary>The lantern on a bracket at the right post.</summary>
    static void PostLantern(Canvas c, int x, int y)
    {
        c.HLine(x, x + 5, y, MetalDark);
        c.Line(x, y + 4, x + 3, y + 1, MetalDark);
        c.Set(x + 5, y + 1, MetalDark);
        c.HLine(x + 4, x + 6, y + 2, MetalDark);
        c.HLine(x + 3, x + 7, y + 3, Hex(0x4A5058));
        for (int yy = y + 4; yy < y + 9; yy++)
        {
            c.Rect(x + 3, yy, 5, 1, Hex(0xF2C464));
            c.Set(x + 3, yy, Hex(0x4A5058));
            c.Set(x + 7, yy, Hex(0x363B42));
        }
        c.VLine(x + 5, y + 5, y + 7, Hex(0xFFF2B8));
        c.Set(x + 4, y + 5, Hex(0xFFE08A));
        c.HLine(x + 3, x + 7, y + 9, Hex(0x363B42));
    }

    /// <summary>The canvas let down between the posts, laced in the middle, with a board hung on it.</summary>
    static void LetDown(Canvas c, int x0, int x1, int y0, int y1)
    {
        for (int x = x0; x <= x1; x++)
        {
            float fold = MathF.Sin(x * 0.9f + MathF.Sin(x * 0.31f) * 1.4f);
            for (int y = y0; y < y1; y++)
            {
                float k = 0.84f + fold * 0.07f - (x - x0) / (float)(x1 - x0) * 0.1f - (y < y0 + 5 ? (y0 + 5 - y) * 0.05f : 0);
                c.Set(x, y, Lit(CanvasCream, k));
            }
        }
        int m = (x0 + x1) / 2;
        for (int y = y0; y < y1; y++)
        {
            c.Set(m, y, Lit(CanvasCream, 0.6f));
            if (y % 3 == 0) { c.Set(m - 1, y, Hex(0x8A6A44)); c.Set(m + 1, y + 1, Hex(0x8A6A44)); }
        }
        // CLOSED, on two cords.
        c.Line(m, y0 + 4, m - 10, y0 + 9, Hex(0x8A6A44));
        c.Line(m, y0 + 4, m + 10, y0 + 9, Hex(0x6A4E30));
        c.Rect(m - 13, y0 + 9, 28, 9, WoodLight);
        c.HLine(m - 13, m + 14, y0 + 9, WoodHi);
        c.HLine(m - 13, m + 14, y0 + 17, WoodDark);
        c.VLine(m + 14, y0 + 9, y0 + 17, Wood);
        for (int x = m - 12; x < m + 16; x++) Shade(c, x, y0 + 18, 0.75f);
        StandWord(c, "CLOSED", m - 11, y0 + 11, Hex(0x4A2814));
    }

    /// <summary>Snow lying on everything that faces the sky, with a garland of fir along the roof's edge.</summary>
    static void SnowOnStand(Canvas c, bool shut)
    {
        // On the roof: thick at the ridge, sliding down in tongues.
        for (int x = 0; x < SeedStandW; x++)
        {
            int depth = 8 + (int)(3.4f * Noise.Smooth(x * 0.22f, 3, 88)) + (x % 7 == 2 ? 2 : 0);
            for (int y = 5; y < 5 + depth; y++)
            {
                if (!c.Has(x, y) || c.Get(x, y) == Outline || y < 11 && x is > 15 and < 52) continue;
                c.Set(x, y, y >= 5 + depth - 2 ? SnowShade : Snow);
            }
        }
        for (int x = 16; x < 52; x++)
        {
            c.Set(x, 1, Snow);
            c.Set(x, 0, Snow);
            if (x % 5 is 1 or 2) c.Set(x, 2, SnowShade);
            if (x % 7 != 3) c.Set(x, 11, SnowShade);
        }
        // The counter's ends, the sacks' rims and the lantern's hat.
        for (int x = 9; x < 59; x++)
            if (c.Has(x, 46) && Noise.Hash(x / 3, 1, 90) > 0.35f && c.Get(x, 46).R > 190 && c.Get(x, 45).A == 0 | shut) c.Set(x, 46, Snow);
        for (int x = 60; x < 65; x++) c.Set(x, 29, Snow);
        // The garland: loops of fir between red bows.
        for (int x = 7; x < 61; x++)
        {
            float u = (x - 7) % 18 / 18f;
            int y = 23 + (int)MathF.Round(MathF.Sin(u * MathF.PI) * 3);
            for (int d = 0; d < 2; d++) c.Set(x, y + d, (x + d) % 3 == 0 ? Hex(0x406E58) : Hex(0x22463D));
            if (x % 6 == 1) c.Set(x, y + 1, Hex(0xF2C14E));
        }
        foreach (int x in new[] { 7, 25, 43, 60 })
        {
            c.Set(x - 1, 22, Hex(0xE04A3A)); c.Set(x + 1, 22, Hex(0xE04A3A)); c.Set(x, 23, Hex(0xA82A24));
            c.Set(x - 1, 24, Hex(0xC03028)); c.Set(x + 1, 24, Hex(0xC03028));
        }
    }
}
