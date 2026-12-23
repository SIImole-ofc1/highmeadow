using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What a sign over somebody's head says about quests.</summary>
public enum QuestSign { None, Offer, Ready, Errand }

/// <summary>The pictures that go with the quests: the signs over people's heads, the rolled letter, and everybody's seal in their own wax.</summary>
public static partial class Sprites
{
    static readonly Dictionary<QuestSign, Sprite> QuestSigns = new();
    static readonly Dictionary<string, Sprite> Seals = new(), SmallSeals = new();

    static readonly string[] OfferRows =
    {
        "..kkkkk..",
        ".khhyyyk.",
        ".khyyyYk.",
        ".khyyyYk.",
        ".khyyyYk.",
        "..kyyYk..",
        "..kyyYk..",
        "..kkkkk..",
        "..khyYk..",
        "..kyYYk..",
        "..kkkkk..",
    };

    static readonly string[] ReadyRows =
    {
        ".kkkkkkk.",
        "khhyyyyYk",
        "khyykyyYk",
        "kkkkkyyYk",
        "..kyyyYk.",
        "..kyyYk..",
        "..kkkkk..",
        "..khyYk..",
        "..kyYYk..",
        "..kkkkk..",
        ".........",
    };

    static readonly string[] ErrandRows =
    {
        "..kk.kk....",
        ".krrkrrk...",
        "..krkrk....",
        "kkkkkkkkkkk",
        "knnnnrnnnNk",
        "knnnnrnnnNk",
        "krrrrrrrrrk",
        "knnnnrnnnNk",
        "knnnnrnnNNk",
        "kNNNNRNNNNk",
        "kkkkkkkkkkk",
    };

    /// <summary>The picture for a sign, 11 pixels high.</summary>
    public static Sprite QuestMark(QuestSign sign)
    {
        if (QuestSigns.TryGetValue(sign, out var have)) return have;
        var rows = sign switch { QuestSign.Ready => ReadyRows, QuestSign.Errand => ErrandRows, _ => OfferRows };
        var c = new Canvas(rows[0].Length, rows.Length);
        c.Ascii(rows, SignInks);
        return QuestSigns[sign] = c.ToTexture(_gd);
    }

    // ───────────────────────── The seals ─────────────────────────

    public const int SealSize = 34, SmallSealSize = 11;

    /// <summary>The colour of somebody's wax.</summary>
    public static Color WaxOf(string folk) => folk switch
    {
        "tobiah" => Hex(0xC98A24),
        "marigold" => Hex(0x5C9A3C),
        "hanne" => Hex(0xD4577A),
        "brannock" => Hex(0x8A5A34),
        "dorran" => Hex(0xC8501E),
        "aldous" => Hex(0x3E6CA8),
        "ysolde" => Hex(0xB02A2A),
        "bruno" => Hex(0x8C8A2A),
        "witch" => Hex(0x7A4AA0),
        _ => Hex(0xB03A2E),
    };

    /// <summary>What's pressed into it: a turnip, a daisy, a loaf, a paw, a hammer, a key, a shield, a sprout, a moon.</summary>
    static readonly Dictionary<string, string[]> SealSigns = new()
    {
        ["tobiah"] = new[]
        {
            "...#.#.#...",
            "....###....",
            ".....#.....",
            "..#######..",
            ".#########.",
            ".#########.",
            ".#########.",
            "..#######..",
            "....###....",
            ".....#.....",
            ".....#.....",
        },
        ["marigold"] = new[]
        {
            "....###....",
            "....###....",
            ".##.###.##.",
            ".####.####.",
            "..#.....#..",
            "###..#..###",
            "..#.....#..",
            ".####.####.",
            ".##.###.##.",
            "....###....",
            "....###....",
        },
        ["hanne"] = new[]
        {
            "...........",
            "...#####...",
            "..#######..",
            ".##.##.###.",
            "###.##.##.#",
            "##.##.##.##",
            "###########",
            "###########",
            ".#########.",
            "...........",
            "...........",
        },
        ["brannock"] = new[]
        {
            "...##.##...",
            "...##.##...",
            ".#.##.##.#.",
            "##.......##",
            "##..###..##",
            "...#####...",
            "..#######..",
            "..#######..",
            "..###.###..",
            "...........",
            "...........",
        },
        ["dorran"] = new[]
        {
            "...........",
            ".#########.",
            ".#########.",
            ".########..",
            "....###....",
            "....###....",
            "....###....",
            "....###....",
            "....###....",
            "....###....",
            "...........",
        },
        ["aldous"] = new[]
        {
            "....###....",
            "...#...#...",
            "...#...#...",
            "....###....",
            ".....#.....",
            ".....#.....",
            ".....#.....",
            ".....###...",
            ".....#.....",
            ".....###...",
            "...........",
        },
        ["ysolde"] = new[]
        {
            ".####.####.",
            ".####.####.",
            ".####.####.",
            ".####.####.",
            "...........",
            ".####.####.",
            "..###.###..",
            "..###.###..",
            "...##.##...",
            "....#.#....",
            "...........",
        },
        ["bruno"] = new[]
        {
            "..#.....#..",
            ".###...###.",
            ".####.####.",
            "..###.###..",
            "...##.##...",
            ".....#.....",
            ".....#.....",
            ".....#.....",
            "...#####...",
            "..#######..",
            "...........",
        },
        ["witch"] = new[]
        {
            "...####....",
            "..###......",
            ".###...#...",
            ".###..###..",
            ".###...#...",
            ".###.......",
            ".####......",
            "..####...#.",
            "...#######.",
            ".....###...",
            "...........",
        },
    };

    /// <summary>Somebody's seal, pressed into a lump of their wax.</summary>
    public static Sprite Seal(string folk)
    {
        if (Seals.TryGetValue(folk, out var have)) return have;
        const int n = SealSize;
        var c = new Canvas(n, n);
        Color wax = WaxOf(folk), dark = wax.Mul(0.62f), deep = wax.Mul(0.42f), light = wax.Mix(Hex(0xFFF0DC), 0.42f), shine = wax.Mix(Color.White, 0.72f);
        int seed = folk.Aggregate(7, (h, ch) => unchecked(h * 31 + ch)) & 0xffff;
        float mid = (n - 1) / 2f;
        // How far out the wax ran, all round: a lump with a few soft bulges.
        float Edge(float a) => 14.2f + 1.3f * MathF.Sin(a * 3 + seed) + 0.9f * MathF.Sin(a * 5 + seed * 1.7f) + 0.5f * MathF.Sin(a * 9 + seed * 0.3f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - mid, dy = y - mid, d = MathF.Sqrt(dx * dx + dy * dy), e = Edge(MathF.Atan2(dy, dx));
                if (d > e) continue;
                float sun = -(dx + dy) / (d + 0.01f) * 0.7071f; // 1 towards the light, at the upper left
                Color px;
                if (d > e - 1) px = deep;
                else if (d > 11.2f) px = sun > 0.45f ? (d > e - 2.2f ? shine : light) : sun < -0.45f ? dark : wax.Mul(1.04f);
                else if (d > 10.1f) px = sun > 0.3f ? deep : sun < -0.3f ? light : dark; // the rim of the stamp, let in
                else px = wax.Mul(0.93f);
                c.Set(x, y, px);
            }
        // The sign stands up out of the bottom of it: lit from the upper left, with a shadow at its lower right.
        if (SealSigns.TryGetValue(folk, out var sign))
        {
            int ox = (n - 11) / 2, oy = (n - 11) / 2;
            bool On(int x, int y) => y >= 0 && y < sign.Length && x >= 0 && x < sign[y].Length && sign[y][x] == '#';
            for (int y = 0; y < 13; y++)
                for (int x = 0; x < 13; x++)
                {
                    if (On(x, y)) c.Set(ox + x, oy + y, !On(x - 1, y - 1) ? shine : !On(x + 1, y + 1) ? wax : light);
                    else if (On(x - 1, y - 1)) c.Set(ox + x, oy + y, deep);
                }
        }
        return Seals[folk] = c.ToTexture(_gd);
    }

    /// <summary>A small drop of their wax, for lists; grey, for something that isn't done.</summary>
    public static Sprite SmallSeal(string folk)
    {
        if (SmallSeals.TryGetValue(folk, out var have)) return have;
        const int n = SmallSealSize;
        var c = new Canvas(n, n);
        var wax = folk == "" ? Hex(0xC4AE86) : WaxOf(folk);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - 5, dy = y - 5, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > 5.2f) continue;
                c.Set(x, y, d > 4.3f ? wax.Mul(0.5f) : d > 3.2f ? (dx + dy < -1 ? wax.Mix(Color.White, 0.5f) : dx + dy > 1 ? wax.Mul(0.7f) : wax) : d > 2.2f ? (dx + dy < 0 ? wax.Mul(0.62f) : wax.Mix(Color.White, 0.3f)) : wax.Mul(0.95f));
            }
        return SmallSeals[folk] = c.ToTexture(_gd);
    }

    // ───────────────────────── The rolled letter ─────────────────────────

    /// <summary>The Quests page's picture: a letter, rolled up and sealed.</summary>
    static void BuildQuestIcon()
    {
        var c = new Canvas(16, 16);
        Color paper = Hex(0xF6E7C2), shade = Hex(0xDCC290), roll = Hex(0xC8A868), ink = Hex(0x8A6A44);
        c.Rect(3, 3, 10, 10, paper);
        c.VLine(12, 3, 12, shade);
        // The two ends, rolled.
        foreach (int y in new[] { 1, 12 })
        {
            c.Rect(2, y, 12, 3, roll);
            c.HLine(2, 13, y, Hex(0xF2DCA8));
            c.HLine(2, 13, y + 2, Hex(0x9C7A48));
            c.Set(1, y + 1, Hex(0x9C7A48)); c.Set(14, y + 1, Hex(0x9C7A48));
        }
        c.HLine(5, 10, 5, ink); c.HLine(5, 9, 7, ink); c.HLine(5, 7, 9, ink);
        c.Ellipse(10, 10, 2.4f, 2.4f, Hex(0xB02A2A));
        c.Set(9, 9, Hex(0xF08A74)); c.Set(10, 9, Hex(0xD4504A)); c.Set(11, 11, Hex(0x7A1A1C));
        c.Outline(Outline);
        Icons["quest_letter"] = Bake(c, "icon_quest_letter");
    }

    /// <summary>All of it painted at the start, so that nobody has to wait for a seal.</summary>
    static void PrepareQuests()
    {
        foreach (var sign in new[] { QuestSign.Offer, QuestSign.Ready, QuestSign.Errand }) QuestMark(sign);
        foreach (var folk in Quests.Folk) { Seal(folk); SmallSeal(folk); }
        SmallSeal("");
    }
}
