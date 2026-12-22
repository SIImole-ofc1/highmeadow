using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;
using V2 = System.Numerics.Vector2;

namespace Highmeadow.Art;

/// <summary>
/// The signpost at the crossroads that is the pause menu: an oak post on a little hill, a name board under a shingle
/// roof, and an arrow board in old paint for everything there is to choose. It's dressed for the season. Painted in the
/// view's own pixels, on any thread.
/// </summary>
public static class Signpost
{
    public const int PostW = 18, PostH = 420;
    /// <summary>
    /// A board is this high, with room above it for snow. Its blunt end reaches this far past the middle of the post,
    /// and its other end runs out into a point.
    /// </summary>
    public const int BoardH = 25, Cap = 4, Row = BoardH + Cap, Stub = 14, Tip = 14;
    const int Mark = 13, Gap = 5, LetterPx = 12;
    /// <summary>The name board with its roof, and the hill.</summary>
    public const int HeadW = 206, HeadH = 70, HillW = 420, HillH = 92, HillTop = 26;

    static readonly V2 Sun = new(-0.55f, -0.83f);

    /// <summary>The paint on the boards, in their order.</summary>
    internal static readonly Color[]?[] Paints =
    {
        Steps(0x14200F, 0x2C4420, 0x4C6E30, 0x729848, 0xA0C06A), // moss green
        Steps(0x0E1A26, 0x1E3A52, 0x34607E, 0x5688A4, 0x8CB8C8), // dusty blue
        Steps(0x260E16, 0x521E30, 0x86384E, 0xB25C6C, 0xDC949A), // rose
        Steps(0x2C1A06, 0x5E3C0E, 0x94661E, 0xC0903A, 0xE4C070), // ochre
        Steps(0x1C1228, 0x3A2850, 0x5E4478, 0x86689C, 0xB498C0), // plum
        Steps(0x0C2220, 0x1A4640, 0x2E6E60, 0x4E9882, 0x84C2A8), // sea green
        Steps(0x14181C, 0x2C343C, 0x4C5860, 0x748084, 0xA6B0AE), // slate
        null,                                                    // bare oak
        Steps(0x2A1008, 0x582412, 0x8C4220, 0xB86A38, 0xDC9C66), // rust
        Steps(0x140E0E, 0x2C2020, 0x4A3634, 0x6E524C, 0x987A6E), // old brown
    };

    internal static readonly string[][] Marks =
    {
        new[] { ".............", "..........##.", ".##.....####.", ".####..#####.", ".#####.#####.", "..#####.###..", "...####.#....", ".....####....", "......##.....", "......##.....", "......##.....", ".##########..", "############." }, // a sprout
        new[] { "...###.......", "..#####..##..", "..#####.####.", "..#####.####.", "...###..####.", ".........##..", ".#######.....", "#########.##.", "#########.###", "#########.###", "#########.###", "#########.###", "............." }, // two people
        new[] { ".............", ".###########.", "#+#########+#", "##+#######+##", "###+#####+###", "####+###+####", "#####+#+#####", "######+######", "#############", "#############", "#############", ".###########.", "............." }, // a letter
        new[] { "..........##.", "........#####", ".......#+###.", "......#+####.", ".....#+####..", "....#+####...", "....+####....", "...#+##......", "...##........", "..#..........", "..#..#######.", ".#...........", "............." }, // a quill
        new[] { ".###########.", "#.#########.#", "#.#+#######.#", "#.#+#######.#", ".#.#######.#.", "..##+####.#..", "....#####....", ".....###.....", ".....###.....", "....#####....", "...#######...", "...#######...", "............." }, // a cup
        new[] { ".....###.....", "...#######...", "..###+#####..", ".######+####.", ".##+########.", ".#######+###.", "..####.####..", "...##.#.##...", ".....###.....", ".....###.....", "....#####....", "..#########..", "............." }, // a tree
        new[] { ".....###.....", ".##..###..##.", ".###########.", "..#########..", "..###...###..", "####.....####", "####.....####", "####.....####", "..###...###..", "..#########..", ".###########.", ".##..###..##.", ".....###....." }, // a cog
        new[] { ".............", "..##.....##..", ".###########.", "#############", "##+######+###", "#+++####+##+#", "##+######+###", "#############", "#############", "####.....####", "###.......###", ".#.........#.", "............." }, // a gamepad
        new[] { "......#......", ".....###.....", "....#####....", "...#######...", "..#########..", ".###########.", "#############", "..#########..", "..###+++###..", "..###+++###..", "..###+++###..", "..###+++###..", "............." }, // a house
        new[] { "....####.....", "..#####...#..", ".####....###.", ".###......#..", "####.........", "####.........", "####....#....", "####.........", ".####.......#", ".#####....##.", "..##########.", "....######...", "............." }, // the moon
    };

    public static readonly Ink Painted = new("signcream", 0xFFF8E2, 0xEAD2A0, 0x21120C, 1), Lit = new("signlit", 0xFFF6B8, 0xF0AE3C, 0x2A120A, 1, 0xFFFFF0);

    public static int BoardW(string text) => Stub + PostW / 2 + Gap + Mark + Gap + Lettering.Measure(text, LetterPx) + 7 + Tip;

    /// <summary>
    /// An arrow board, three times one above the other: as it is, lit up when it's chosen, and its bare back (the same
    /// way round, as if the wood were glass). The middle of the post is <see cref="Stub"/> pixels from its blunt end.
    /// </summary>
    public static Canvas Board(string text, int what, bool left, int season)
    {
        int w = BoardW(text), seed = 700 + what * 31;
        var c = new Canvas(w, Row * 3);
        var paint = Paints[what % Paints.Length];
        var bare = Oak;
        const int face = BoardH - 3;
        // How far inside the front of the board a spot is, before it's turned to point left.
        float Front(float x, float y)
        {
            float half = (face - 1) / 2f, mid = half, wob = (N.V(x / 11f, 3, seed) - 0.5f) * 1.7f, wob2 = (N.V(x / 9f, 8, seed + 1) - 0.5f) * 1.7f;
            float from = 0.4f + N.V(y / 2.2f, 5, seed + 2) * 1.8f + (y - mid) * 0.05f, to = w - 1.6f;
            float point = x > w - Tip ? half * (1 - (x - (w - Tip)) / (Tip + 1.5f)) : half;
            float top = mid - point + Math.Max(0, wob), foot = mid + point + Math.Min(0, wob2);
            float e = Math.Min(Math.Min(x - from, to - x), Math.Min(y - top, foot - y));
            return e < 0 ? float.NaN : e;
        }
        int seat = w - 1;
        for (int row = 0; row < 3; row++)
        {
            int oy = row * Row + Cap;
            for (int y = 0; y < BoardH; y++)
                for (int px = 0; px < w; px++)
                {
                    int x = left ? seat - px : px;
                    float e = Front(x, y);
                    if (float.IsNaN(e))
                    {
                        // The board's lower edge, in the shade: we look up at it a little.
                        bool under = !float.IsNaN(Front(x, y - 1)) || !float.IsNaN(Front(x, y - 2)), last = float.IsNaN(Front(x, y - 1));
                        if (!float.IsNaN(Front(x, y - 3)) && !under) c.Set(px, oy + y, Line);
                        else if (under) c.Set(px, oy + y, Front(x - 2, y - 1) is float.NaN && Front(x - 2, y - 2) is float.NaN ? Line : Of(bare, (last ? 0.13f : 0.20f) + (N.F(x / 14f, y, seed + 5, 2) - 0.5f) * 0.12f));
                        continue;
                    }
                    if (e < 0.9f && (float.IsNaN(Front(x - 1, y)) || float.IsNaN(Front(x + 1, y)) || float.IsNaN(Front(x, y - 1)))) { c.Set(px, oy + y, Line); continue; }
                    float grain = N.F(x / 26f, y / 1.5f + (x > w * 0.6f ? 0.3f : 0), seed + 6, 3) - 0.5f;
                    // A knot or two that the grain runs round.
                    float kx = w * (0.30f + 0.4f * N.H(what, 1, 77)), ky = 6 + 9 * N.H(what, 2, 77), kd = MathF.Sqrt((x - kx) * (x - kx) * 0.16f + (y - ky) * (y - ky));
                    if (kd < 5) grain = MathF.Sin(kd * 2.6f) * 0.22f - (kd < 1.2f ? 0.3f : 0);
                    float bevel = e < 2.2f ? (y < face / 2f ? 0.16f : -0.13f) * (1 - e / 2.6f) : 0;
                    float tone = 0.53f + bevel - (y - face / 2f) * 0.007f;
                    bool split = MathF.Abs(y - (8 + 5 * N.H(what, 4, 77)) - (N.V(x / 7f, 2, seed + 8) - 0.5f) * 3) < 0.55f && x < 11 + 16 * N.H(what, 5, 77);
                    float worn = N.F(x / 12f, y / 2.4f, seed + 9, 4) + 0.24f * MathF.Exp(-e / 1.5f) + 0.10f * MathF.Exp(-(w - x) / 14f) - (N.V(x / 20f, y / 9f, seed + 10) - 0.5f) * 0.22f;
                    bool wood = row == 2 || paint == null || worn > 0.67f;
                    Color at = wood
                        ? Of(bare, tone - 0.03f + grain * 0.44f - (row == 2 ? 0.10f : 0) + Dot(px, y) * 0.07f)
                        : Of(paint!, tone + 0.02f + grain * 0.20f + (worn > 0.62f ? 0.10f : 0) + Dot(px, y) * 0.07f);
                    if (split) at = Of(bare, 0.08f);
                    if (row == 1)
                    {
                        // Lit: the paint glows in the lantern's light, and its edge is gilded.
                        at = at.Mul(1.26f).Mix(Hex(0xFFD27A), 0.10f);
                        if (e is >= 0.9f and < 2f) at = at.Mix(Hex(0xFFDF8A), y < face / 2f ? 0.85f : 0.5f);
                    }
                    c.Set(px, oy + y, at);
                }
            // The nails it hangs from.
            foreach (var (nx, ny) in row == 2 ? new[] { (9, 7), (18, 14) } : new[] { (8, 6), (19, 14) })
            {
                int x = (left ? seat - nx : nx) - 1, y = oy + ny;
                c.Rect(x, y, 3, 3, Of(Iron, 0.08f));
                c.Set(x, y, Of(Iron, 0.95f));
                c.Set(x + 1, y, Of(Iron, 0.65f));
                c.Set(x, y + 1, Of(Iron, 0.6f));
                c.Set(x + 1, y + 1, Of(Iron, 0.4f));
                c.Set(x, y + 3, c.Get(x, y + 3).Mul(0.7f));
                c.Set(x + 1, y + 3, c.Get(x + 1, y + 3).Mul(0.6f));
            }
            if (row < 2)
            {
                // The little picture, and the name.
                var ink = row == 0 ? Painted : Lit;
                int from = Stub + PostW / 2 + Gap, wide = Lettering.Measure(text, LetterPx);
                Picture(c, Marks[what % Marks.Length], left ? seat - from - Mark + 1 : from, oy + 4, row == 1);
                var (letters, line) = Lettering.Paint(text, LetterPx, ink);
                int tx = left ? seat - from - Mark - Gap - wide + 1 : from + Mark + Gap;
                c.Blit(letters, tx - 4 - ink.Round, oy + 16 - line);
            }
            Weather(c, season, w, oy, seed, left, row, Front);
        }
        return c;
    }

    internal static void Picture(Canvas c, string[] rows, int ox, int oy, bool lit)
    {
        bool Has(int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < Mark && rows[y][x] == '#';
        for (int y = -1; y <= rows.Length; y++)
            for (int x = -1; x <= Mark; x++)
            {
                if (Has(x, y))
                {
                    float t = y / 12f;
                    c.Set(ox + x, oy + y, lit ? Hex(0xFFF6B8).Mix(Hex(0xF0AE3C), t) : Hex(0xFFF8E2).Mix(Hex(0xE4CA96), t));
                }
                else if (Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1)) c.Set(ox + x, oy + y, Hex(0x21120C));
            }
    }

    /// <summary>What the season has left on a board: snow lying on it, a few leaves, or moss at its end.</summary>
    static void Weather(Canvas c, int season, int w, int oy, int seed, bool left, int row, Func<float, float, float> front)
    {
        var rng = new Random(seed + season * 7 + (row == 2 ? 1 : 0));
        int At(int x) => left ? w - 1 - x : x;
        float Top(int x) { for (int y = 0; y < BoardH; y++) if (!float.IsNaN(front(x, y))) return y; return -1; }
        if (season == 3)
        {
            for (int x = 1; x < w - 6; x++)
            {
                float top = Top(x);
                if (top < 0) continue;
                float deep = 3.4f * MathF.Min(1, MathF.Min(x, w - 7 - x) / 5f) * (0.45f + 0.8f * N.F(x / 15f, 1, seed + 20, 2)), hang = 0.2f + 1.5f * N.V(x / 5f, 7, seed + 21);
                if (N.V(x / 17f, 3, seed + 22) < 0.24f) continue;   // blown off here
                for (int y = (int)MathF.Floor(top - deep); y <= top + hang; y++)
                    c.Set(At(x), oy + y, Hex(y <= top - deep + 1 ? 0xFFFFFFu : y > top + hang - 1.2f ? 0x9FB4D8u : 0xE4EDFAu));
            }
        }
        else if (season == 2)
        {
            for (int i = 0; i < 2; i++)
            {
                if (rng.NextDouble() < 0.35) continue;
                int x = rng.Next(30, w - 20);
                Leaf(c, At(x), oy + (int)Top(x) - 1, rng);
            }
        }
        else
        {
            // Moss, where the water runs down at the post.
            for (int i = 0; i < 15; i++)
            {
                int x = (int)(rng.NextDouble() * rng.NextDouble() * 22), y = (int)(BoardH - 4 - rng.NextDouble() * rng.NextDouble() * 10);
                if (float.IsNaN(front(x, y))) continue;
                c.Set(At(x), oy + y, Hex(rng.Next(2) == 0 ? 0x6A8E38u : 0x86A848u));
                if (!float.IsNaN(front(x + 1, y))) c.Set(At(x + 1), oy + y, Hex(0x4A6A2A));
            }
        }
    }

    internal static void Leaf(Canvas c, int x, int y, Random rng)
    {
        uint a = rng.Next(4) switch { 0 => 0xC8502Au, 1 => 0xE08A2Eu, 2 => 0xD8B040u, _ => 0xA8402Au };
        string[] rows = rng.Next(2) == 0 ? new[] { "..#..", ".###.", "#####", ".###.", "..o.." } : new[] { "##...", "####.", ".####", "..##o", "....." };
        for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) if (rows[j][i] != '.') c.Set(x - 2 + i, y - 2 + j, rows[j][i] == 'o' ? Hex(0x5A2A16) : Hex(a).Mul(j < 2 ? 1.12f : 0.86f));
    }

    // ───────────────────────── The name board under its roof ─────────────────────────

    /// <summary>The board at the top with what's written on it, under a little shingle roof.</summary>
    public static Canvas Head(string title, int season)
    {
        var c = new Canvas(HeadW, HeadH);
        const int eave = 29, roofTop = 6, m = HeadW / 2, half = 82, foot = HeadH - 2;
        // The board, its ends cut in curves.
        float Shape(float x, float y)
        {
            float dx = MathF.Abs(x - m), t = (y - eave) / (foot - eave);
            float reach = half - 7 * MathF.Pow(MathF.Abs(t - 0.42f) * 1.9f, 2) - (t > 0.80f ? (t - 0.80f) * 60 : 0);
            float lower = foot - 5 + 5 * MathF.Cos(dx / half * 4.2f) * (dx < half * 0.74f ? 1 : 0.4f);
            float e = Math.Min(reach - dx, Math.Min(y - eave + 4, lower - y));
            return e < 0 ? float.NaN : e;
        }
        Relief(c, 0, eave - 4, HeadW, HeadH, (x, y) => Pillow(Shape(x, y), 2.4f, 1.7f), Oak, 0.50f, 0.22f, (x, y) =>
            (N.F(x / 34f, y / 1.7f, 811, 3) - 0.5f) * 0.36f - 0.30f * MathF.Exp(-(y - eave) / 3.2f) + (N.V(x / 40f, y / 14f, 812) - 0.5f) * 0.10f);
        // A line cut into it all round, a little way in.
        for (int y = eave; y < HeadH; y++)
            for (int x = 0; x < HeadW; x++)
            {
                float e = Shape(x, y);
                if (e is >= 4f and < 5f && y > eave + 5) c.Set(x, y, c.Get(x, y).Mul(0.55f));
                else if (e is >= 5f and < 6f && y > eave + 5) c.Set(x, y, c.Get(x, y).Mix(Of(Oak, 1), 0.35f));
            }
        var (letters, line) = Lettering.Paint(title, 19, Lettering.Gold);
        c.Blit(letters, m - Lettering.Measure(title, 19) / 2 - 4 - Lettering.Gold.Round, 55 - line);
        // The roof: three rows of shingles from the ridge to the eaves.
        var wood = Steps(0x17100C, 0x33241A, 0x57412E, 0x7E644A, 0xA88C6C, 0xD2BC9A);
        const float rowH = (eave - roofTop) / 3f;
        for (int y = roofTop - 2; y < eave + 3; y++)
        {
            float k = Math.Clamp((y - roofTop) / (float)(eave - roofTop), 0, 1);
            float reach = 84 + 18 * k;
            for (int x = 0; x < HeadW; x++)
            {
                float dx = MathF.Abs(x - m);
                if (dx > reach) continue;
                if (y < roofTop) { c.Set(x, y, y == roofTop - 2 || dx > reach - 1 ? Line : Of(wood, 0.72f + (N.V(x / 6f, 1, 821) - 0.5f) * 0.2f)); continue; }
                if (y >= eave)
                {
                    c.Set(x, y, y == eave + 2 || dx > reach - 1 ? Line : Of(wood, (y == eave ? 0.34f : 0.20f) + (N.V(x / 9f, 2, 822) - 0.5f) * 0.16f));
                    continue;
                }
                int row = Math.Min(2, (int)((y - roofTop) / rowH));
                float inRow = y - roofTop - row * rowH;
                // (Shingles narrow towards the ridge, all turned to one spot above it.)
                float along = (x - m) / reach * 92 + row * 5.5f, shingle = MathF.Floor(along / 11), f = along - shingle * 11;
                float own = N.H((int)shingle, row, 823) - 0.5f, longer = N.H((int)shingle, row, 824) * 1.6f;
                float t = 0.50f + own * 0.26f + (N.F(along / 1.6f, y / 7f, 825 + row, 3) - 0.5f) * 0.30f - inRow * 0.012f;
                if (f < 1) t = 0.12f;
                else if (inRow > rowH - 1.2f - longer * 0.5f) t *= 0.42f;
                else if (inRow < 1.6f) t -= 0.14f;
                else if (f < 2) t += 0.10f;
                if (dx > reach - 1) t = 0;
                var at = t <= 0.001f ? Line : Of(wood, t + Dot(x, y) * 0.06f);
                float moss = N.F(x / 9f, y / 4f, 826, 4) + k * 0.10f;
                if (season is 0 or 1 && moss > 0.60f && t > 0.2f) at = at.Mix(Hex(moss > 0.68f ? 0x86A848u : 0x5C7E32u), 0.75f);
                c.Set(x, y, at);
            }
        }
        if (season == 3)
        {
            // Snow, a hand deep, sliding down over the eaves.
            for (int x = 4; x < HeadW - 4; x++)
            {
                float dx = MathF.Abs(x - m), low = 17 + 9 * N.F(x / 19f, 2, 831, 3) + (dx > 88 ? (dx - 88) * 0.7f : 0);
                float top = roofTop - 5 + Math.Max(0, dx - 70) * Math.Max(0, dx - 70) * 0.022f + 1.2f * N.V(x / 13f, 4, 832);
                if (dx > 84 + 18 * (low - roofTop) / (eave - roofTop) + 1) continue;
                for (int y = (int)top; y < low; y++)
                {
                    float t = (y - top) / (low - top);
                    c.Set(x, Math.Max(0, y), Hex(y > low - 2 ? 0x8FA6CEu : t < 0.18f ? 0xFFFFFFu : (N.V(x / 7f, y / 4f, 833) + Dot(x, y) * 0.4f) > 0.56f ? 0xDCE7F7u : 0xEEF4FDu));
                }
            }
        }
        else if (season == 2)
        {
            var rng = new Random(841);
            for (int i = 0; i < 15; i++) Leaf(c, rng.Next(16, HeadW - 16), rng.Next(roofTop + 1, eave), rng);
        }
        else if (season == 0)
        {
            var rng = new Random(851);
            for (int i = 0; i < 7; i++) { int x = rng.Next(20, HeadW - 20), y = rng.Next(roofTop + 2, eave - 2); c.Set(x, y, Hex(0xFFF4F6)); c.Set(x + 1, y, Hex(0xFFD6E2)); c.Set(x, y + 1, Hex(0xF4B8CC)); }
        }
        return c;
    }

    // ───────────────────────── The post, and what hangs from its roof ─────────────────────────

    /// <summary>The post: a squared beam, grey with age, cracked, and something growing up it.</summary>
    public static Canvas Post(int season)
    {
        const int w = PostW + 12, x0 = 6;
        var c = new Canvas(w, PostH);
        var wood = Steps(0x140C08, 0x2E2018, 0x503A2A, 0x765A42, 0x9E8060, 0xC8AC88);
        Relief(c, x0, 0, x0 + PostW, PostH, (x, y) =>
        {
            float e = Math.Min(x - x0, x0 + PostW - 1 - x);
            return e < 0 ? float.NaN : Math.Min(3, e) * 0.9f;
        }, wood, 0.47f, 0.22f, (x, y) =>
        {
            float g = (N.F(x / 1.5f, y / 30f, 861, 4) - 0.5f) * 0.44f + (N.V(x / 9f, y / 60f, 862) - 0.5f) * 0.14f;
            float knot = MathF.Sqrt((x - x0 - 11) * (x - x0 - 11) + MathF.Pow((y % 113 - 60) * 0.55f, 2));
            if (knot < 4.5f) g = MathF.Sin(knot * 2.4f) * 0.2f - (knot < 1.3f ? 0.3f : 0);
            float crack = MathF.Abs(x - x0 - 6 - 3 * (N.V(y / 24f, 1, 863) - 0.5f));
            if (crack < 0.6f && N.V(y / 37f, 2, 864) > 0.45f) g -= 0.32f;
            return g;
        });
        var rng = new Random(871 + season);
        if (season == 3)
        {
            for (int y = 0; y < PostH; y++)
                for (int x = 0; x < 5; x++)
                    if (N.F(x / 3f, y / 9f, 872, 3) > 0.50f + x * 0.055f) c.Set(x0 + 1 + x, y, Hex(x == 0 ? 0xFFFFFFu : 0xD6E2F4u));
            return c;
        }
        // A vine that winds up it, wild and red in autumn.
        uint[] green = season == 2 ? new[] { 0x6E1E16u, 0xA8341Eu, 0xD85E2Au, 0xE89A3Au } : new[] { 0x26401Cu, 0x3E6428u, 0x64903Au, 0x96BE58u };
        for (float y = PostH; y > 0; y -= 0.5f)
        {
            float x = x0 + PostW / 2f + MathF.Sin(y / 21f) * 9.4f;
            if (MathF.Cos(y / 21f) > 0.1f) c.Set((int)x, (int)y, Hex(0x3A2A1A));
            if (y % 5 != 0 || y < 60 && rng.Next(60) > y) continue;
            for (int i = 0; i < 2; i++)
            {
                float lx = x + rng.Next(-5, 6), ly = y + rng.Next(-3, 4);
                if (MathF.Cos(y / 21f) <= 0.1f && lx > x0 + 1 && lx < x0 + PostW - 2) continue;
                uint a = green[rng.Next(1, 4)], d = green[0];
                foreach (var (dx, dy, dark) in new[] { (0, 0, false), (1, 0, false), (0, 1, false), (1, 1, true), (-1, 0, false), (0, -1, false), (2, 0, true), (0, 2, true) })
                    c.Set((int)lx + dx, (int)ly + dy, Hex(dark ? d : a).Mul(dy < 0 ? 1.15f : 1));
                if (season == 0 && rng.Next(4) == 0) { c.Set((int)lx, (int)ly, Hex(0xF4ECFF)); c.Set((int)lx + 1, (int)ly, Hex(0xC8A8E8)); c.Set((int)lx, (int)ly + 1, Hex(0xC8A8E8)); }
            }
        }
        return c;
    }

    /// <summary>What hangs from the eaves on the other side from the lantern: a basket of flowers, lavender, corn, or a fir twig with a bow.</summary>
    public static Canvas Bunch(int season)
    {
        const int w = 27, h = 40;
        var s = new Sheet(w, h, 0);
        var rng = new Random(881 + season);
        float m = w / 2f;
        for (int y = 0; y < 13; y++) s.Set((int)m, y, Tone.Rgb(y % 2 == 0 ? 0xB89458u : 0x7E5E30u));
        var green = season == 3 ? new Ramp(0x0C1C16, 0x1C3A2C, 0x2E5E44, 0x4E8A60, 0x86B88A) : new Ramp(0x16260F, 0x2C4A1E, 0x4C7A30, 0x7CAA48, 0xB4D47A);
        switch (season)
        {
            case 0:
                for (int y = 4; y < 20; y++) foreach (int side in new[] { -1, 1 }) s.Set((int)(m + side * (y - 4) * 0.55f), y, Tone.Rgb(0x8A6434));
                for (int y = 20; y < 33; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = MathF.Abs(x + 0.5f - m), reach = 11.5f * MathF.Sqrt(1 - MathF.Pow((y - 20) / 14f, 2));
                        if (dx > reach) continue;
                        bool over = (x / 2 + y / 2) % 2 == 0;
                        s.Set(x, y, dx > reach - 1 || y == 32 ? Tone.Rgb(0x2A180C) : new Ramp(0x3A2410, 0x7E5628, 0xB88A48, 0xE4C07C)[(over ? 0.66f : 0.36f) - (x - m) * 0.018f]);
                    }
                Brush.Clump(s, m, 19, 12, 5.5f, green, Sun, rng, 0.2f);
                foreach (var (x, y, a, b) in new[] { (5, 18, 0xF4A8C0u, 0xD8587Eu), (11, 14, 0xFFF0B0u, 0xE8A83Au), (17, 15, 0xFFFFFFu, 0xC8B8E0u), (22, 19, 0xF08A9Au, 0xC04060u), (14, 19, 0xB890E0u, 0x7850B0u), (8, 22, 0xFFFFFFu, 0xD8C8E8u) }) Blossom(s, x, y, a, b);
                break;
            case 1:
                for (int i = 0; i < 17; i++)
                {
                    float at = (i - 8) / 8f, len = 21 + rng.Next(5) - MathF.Abs(at) * 3;
                    for (float t = 0; t < len; t += 0.5f)
                    {
                        float x = m + at * (1.5f + t * 0.40f), y = 12 + t;
                        s.Set((int)x, (int)y, t < len * 0.45f ? green[0.35f + 0.3f * (float)rng.NextDouble()] : new Ramp(0x2A1A4A, 0x54389A, 0x8060C4, 0xB49AE8)[0.25f + 0.6f * (float)rng.NextDouble()]);
                    }
                }
                for (int x = -3; x <= 3; x++) for (int y = 0; y < 3; y++) s.Set((int)m + x, 14 + y, Tone.Rgb(y == 0 ? 0xF0DCA8u : y == 1 ? 0xD0AC68u : 0x8A6430u));
                break;
            case 2:
                foreach (var (dx, lean) in new[] { (-5.5f, -0.18f), (5.5f, 0.18f), (0f, 0f) })
                    for (int y = 0; y < 21; y++)
                        for (int x = -4; x <= 4; x++)
                        {
                            float t = y / 20f, r = 3.7f * MathF.Sqrt(Math.Clamp(1 - MathF.Pow((t - 0.42f) * 1.62f, 2), 0, 1));
                            if (MathF.Abs(x) > r) continue;
                            bool seam = (x + 4 + y % 2) % 2 == 0;
                            s.Set((int)(m + dx + lean * y + x), 15 + y, MathF.Abs(x) > r - 1 ? Tone.Rgb(0x5A3410) : new Ramp(0x8A4A14, 0xC8801E, 0xECB43A, 0xFFE28A)[0.62f - x * 0.09f + (seam ? 0.10f : -0.12f)]);
                        }
                for (int i = 0; i < 9; i++)
                {
                    float at = (i - 4) / 4f;
                    for (float t = 0; t < 12; t += 0.5f) s.Set((int)(m + at * (2 + t * 0.95f)), (int)(12 + t * (1 - MathF.Abs(at) * 0.5f) - MathF.Sin(t * 0.26f) * 3 * MathF.Abs(at)), new Ramp(0x6E5A2A, 0xB49A54, 0xE4D092)[0.3f + 0.5f * (float)rng.NextDouble()]);
                }
                for (int x = -3; x <= 3; x++) { s.Set((int)m + x, 12, Tone.Rgb(0xC03A2A)); s.Set((int)m + x, 13, Tone.Rgb(0x7E2018)); }
                break;
            default:
                foreach (var (ex, ey) in new[] { (-9f, 15f), (-5f, 21f), (0f, 24f), (5f, 21f), (9f, 15f) })
                    for (float t = 0; t < 1; t += 0.05f)
                    {
                        float x = m + ex * t, y = 12 + ey * t * (0.7f + 0.3f * t);
                        s.Set((int)x, (int)y, Tone.Rgb(0x4A3018));
                        foreach (int side in new[] { -1, 1 })
                            for (int q = 1; q < 5 - (int)(t * 2); q++) s.Set((int)(x + side * q * 0.8f + ex * 0.02f * q), (int)(y + q * 0.7f), green[0.30f + 0.5f * (float)rng.NextDouble() - side * 0.08f]);
                    }
                foreach (var (x, y) in new[] { (9, 24), (18, 22), (13, 29), (15, 20) }) { s.Set(x, y, Tone.Rgb(0xE84A3A)); s.Set(x + 1, y, Tone.Rgb(0xB82A24)); s.Set(x, y + 1, Tone.Rgb(0xB82A24)); s.Set(x + 1, y + 1, Tone.Rgb(0x74141A)); }
                foreach (var (dx, dy) in new[] { (-5, 0), (-4, -1), (-3, -1), (-2, 0), (-5, 1), (-4, 2), (-3, 1), (-2, 1), (5, 0), (4, -1), (3, -1), (2, 0), (5, 1), (4, 2), (3, 1), (2, 1), (-1, 0), (0, 0), (1, 0), (0, 1), (-2, 3), (-2, 4), (-3, 5), (2, 3), (2, 4), (3, 5), (-3, 0), (-4, 0), (-4, 1), (3, 0), (4, 0), (4, 1) })
                    s.Set((int)m + dx, 13 + dy, Tone.Rgb(dy < 0 ? 0xF07058u : dx > 1 || dy > 2 ? 0xA8241Eu : 0xD03A2Eu));
                break;
        }
        return Edge(s);
    }

    static void Blossom(Sheet s, int x, int y, uint light, uint dark)
    {
        foreach (var (dx, dy) in new[] { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1), (0, -2), (-2, 0), (2, 0), (0, 2) })
            s.Set(x + dx, y + dy, Tone.Mix(Tone.Rgb(light), Tone.Rgb(dark), Math.Clamp(0.35f + (dx + dy) * 0.22f, 0, 1)));
        s.Set(x, y, Tone.Rgb(0xFFD84A));
    }

    /// <summary>A sheet as a canvas, with a thin dark line round what's on it.</summary>
    static Canvas Edge(Sheet s)
    {
        var c = new Canvas(s.W, s.H);
        for (int y = 0; y < s.H; y++)
            for (int x = 0; x < s.W; x++)
            {
                if (s.Has(x, y)) { var v = s.Get(x, y); c.Set(x, y, new Color(v.X, v.Y, v.Z)); }
                else if (y > 12 && (s.Has(x - 1, y) || s.Has(x + 1, y) || s.Has(x, y - 1) || s.Has(x, y + 1))) c.Set(x, y, Hex(0x140E0C));
            }
        return c;
    }

    // ───────────────────────── The hill it stands on ─────────────────────────

    /// <summary>
    /// The hill, its top <see cref="HillTop"/> pixels down in the middle (what stands up from it needs the room), with
    /// stones round the post's foot and what grows in this season.
    /// </summary>
    public static Canvas Hill(int season)
    {
        var s = new Sheet(HillW, HillH, 0);
        var rng = new Random(901 + season);
        float m = HillW / 2f;
        float Top(float x) => HillTop + 62 * MathF.Pow(MathF.Abs(x - m) / m, 1.9f) + 3 * (N.V(x / 26f, 1, 902) - 0.5f) * 2;
        float Lit(float x, float y) => 0.58f - (x - m) / HillW * 0.34f - (y - Top(x)) * 0.0050f - 0.22f * MathF.Exp(-MathF.Pow((x - m - 9) / 13f, 2)) * MathF.Exp(-MathF.Abs(y - Top(x) - 8) / 9f);
        var grass = season switch
        {
            0 => new Ramp(0x14240E, 0x27461A, 0x477A2A, 0x78AC40, 0xB4DA6A),
            1 => new Ramp(0x122010, 0x23421A, 0x3E6E28, 0x6C9C38, 0xB0CC5C),
            2 => new Ramp(0x2A1C0C, 0x523A16, 0x8A6A26, 0xBC9A3C, 0xE8CC70),
            _ => new Ramp(0x5E74A0, 0x92A8CC, 0xC2D2E8, 0xE6EEF9, 0xFFFFFF),
        };
        var stone = new Ramp(0x14161A, 0x30343A, 0x565A5E, 0x84867E, 0xB4AE9C, 0xE0D8C0);
        var moss = season == 3 ? new Ramp(0xA8BCDC, 0xDCE7F7, 0xFFFFFF) : season == 2 ? new Ramp(0x4A3A1A, 0x8A6E2E, 0xC4A04A) : new Ramp(0x22381A, 0x4A6E2C, 0x86AC48);
        Brush.Slope(s, Top, HillH, grass, (x, y) => Lit(x, y) - 0.10f, rng, 2, 6, season == 3 ? 0.10f : 0.24f);
        var green = season == 2 ? new Ramp(0x2A2A10, 0x5A5A1E, 0x949034, 0xC8BC58) : new Ramp(0x14260F, 0x2A4E1C, 0x4C822E, 0x84B84A, 0xBEE078);
        if (season == 3)
        {
            // Dry stalks through the snow, a young fir, and holly at the stones.
            Brush.Spruce(s, m - 74, Top(m - 74) + 5, 46, new Ramp(0x0A1A18, 0x16332C, 0x28543F, 0x4A8058, 0x86B07E), Sun, 905, 0.55f, new Ramp(0xA8BCDC, 0xDCE7F7, 0xFFFFFF), 0.30f);
            Brush.Spruce(s, m + 96, Top(m + 96) + 5, 32, new Ramp(0x0A1A18, 0x16332C, 0x28543F, 0x4A8058, 0x86B07E), Sun, 906, 0.60f, new Ramp(0xA8BCDC, 0xDCE7F7, 0xFFFFFF), 0.32f);
            for (int i = 0; i < 60; i++)
            {
                float x = rng.Next(20, HillW - 20), y = Top(x) + 2 + (float)rng.NextDouble() * 34;
                Brush.Blade(s, x, y, 4 + rng.Next(8), (float)rng.NextDouble() * 1.2f - 0.6f, new Ramp(0x4A3A22, 0x8A7044, 0xC4AA74), 0.55f);
            }
        }
        else
        {
            Brush.Grass(s, x => Top(x) + 1, HillH - 2, 6, 13, grass, Lit, rng, 0.12f, 0.9f);
        }
        // Stones wedged round the foot of the post.
        foreach (var (dx, dy, rx, ry, seed) in new[] { (-17f, 9f, 11f, 8f, 1), (15f, 10f, 13f, 9f, 2), (-3f, 14f, 9f, 6f, 3), (32f, 13f, 7f, 5f, 4), (-33f, 13f, 6f, 4.5f, 5) })
            Props.Boulder(s, m + dx, Top(m + dx) + dy, rx, ry, stone, Sun, 910 + seed, 0.46f, moss);
        if (season != 3) Brush.Grass(s, x => Top(x) + 13, HillH - 2, 7, 13, grass, Lit, rng, 0.12f, 0.55f, (x, _) => MathF.Abs(x - m) < 60);
        switch (season)
        {
            case 0:
            {
                Ramp[] cups = { new(0x5A0E16, 0xA8222C, 0xE04A44, 0xFF9A84), new(0x8A4A0E, 0xDC941E, 0xFFD04A, 0xFFF2A8), new(0x7A3A5A, 0xC87AA0, 0xF4B4CC, 0xFFE8F0), new(0x3A1E5A, 0x6E44A4, 0xA87CD4, 0xD8BCF4) };
                foreach (var (dx, dy, h, cup) in new[] { (-60f, 15f, 21f, 0), (-52f, 21f, 23f, 1), (-68f, 23f, 19f, 2), (-44f, 27f, 18f, 0), (48f, 18f, 21f, 3), (57f, 22f, 23f, 0), (66f, 20f, 19f, 1), (74f, 29f, 17f, 2), (-90f, 23f, 17f, 3), (94f, 26f, 16f, 1) })
                    Props.Tulip(s, m + dx, Top(m + dx) + dy, h, cups[cup], green, Sun, rng);
                for (int i = 0; i < 46; i++) Daisy(s, rng, m, Top, 0xFFFFFF, 0xFFD24A);
                break;
            }
            case 1:
                Props.Sunflower(s, m - 66, Top(m - 66) + 20, 40, 9, Sun, rng);
                Props.Sunflower(s, m - 84, Top(m - 84) + 20, 30, 7.5f, Sun, rng);
                foreach (var (dx, dy, q) in new[] { (46f, 7f, 4.2f), (55f, 12f, 4.6f), (64f, 5f, 3.8f), (74f, 13f, 4.2f), (-46f, 12f, 3.6f), (84f, 8f, 3.4f) })
                {
                    float x = m + dx, y = Top(x) + dy;
                    Brush.Blade(s, x, y + 14, 13, 0.1f, green, 0.6f);
                    Brush.Rose(s, x, y, q, new Ramp(0x4A0A10, 0x9E1E1C, 0xE0442C, 0xFF8A5A), Sun, rng, 0.66f);
                    s.Set((int)x, (int)y, Tone.Rgb(0x1C1014));
                    s.Set((int)x + 1, (int)y, Tone.Rgb(0x1C1014));
                }
                for (int i = 0; i < 40; i++) Daisy(s, rng, m, Top, 0x7C9CEC, 0x4A62C8);
                break;
            case 2:
                Props.Pumpkin(s, m - 60, Top(m - 60) + 19, 14, Sun, 921);
                Props.Pumpkin(s, m - 82, Top(m - 82) + 21, 9, Sun, 922);
                foreach (var (dx, dy, h, cap) in new[] { (48f, 14f, 13f, 7f), (59f, 18f, 17f, 9f), (68f, 19f, 10f, 5.5f) })
                    Props.Toadstool(s, m + dx, Top(m + dx) + dy, h, cap, new Ramp(0x4A0E10, 0x9A2420, 0xD8483A, 0xFF9A7A), new Ramp(0x6A5A46, 0xB8A688, 0xF0E4C8), Sun, 930 + (int)dx);
                for (int i = 0; i < 120; i++)
                {
                    float x = (float)rng.NextDouble() * HillW, y = Top(x) + 2 + (float)rng.NextDouble() * 60;
                    Brush.Leaf(s, x, y, Tone.Rgb(rng.Next(5) switch { 0 => 0xC8502Au, 1 => 0xE08A2Eu, 2 => 0xE4BC48u, 3 => 0x9A3420u, _ => 0xB46A2Au }), rng, 0.45f);
                }
                break;
            default:
                // Holly.
                foreach (int side in new[] { -1, 1 })
                {
                    float x = m + side * 38, y = Top(x) + 7;
                    Brush.Clump(s, x, y, 11, 7, new Ramp(0x0A1E16, 0x14392A, 0x246044, 0x4E9468, 0x9CC8A0), Sun, rng, 0.35f);
                    for (int i = 0; i < 7; i++) { int bx = (int)x + rng.Next(-8, 9), by = (int)y + rng.Next(-5, 5); s.Set(bx, by, Tone.Rgb(0xF05A48)); s.Set(bx + 1, by, Tone.Rgb(0xC02C28)); s.Set(bx, by + 1, Tone.Rgb(0xA01E20)); s.Set(bx + 1, by + 1, Tone.Rgb(0x6A1014)); }
                }
                break;
        }
        var c = new Canvas(HillW, HillH);
        for (int y = 0; y < HillH; y++)
            for (int x = 0; x < HillW; x++)
                if (s.Has(x, y)) { var v = s.Get(x, y); c.Set(x, y, new Color(v.X, v.Y, v.Z)); }
        return c;
    }

    static void Daisy(Sheet s, Random rng, float m, Func<float, float> top, uint petal, uint heart)
    {
        float x = m + ((float)rng.NextDouble() - 0.5f) * (HillW - 30);
        if (MathF.Abs(x - m) < 22) return;
        int px = (int)x, py = (int)(top(x) + 4 + (float)rng.NextDouble() * 44);
        foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) }) s.Set(px + dx, py + dy, Tone.Mix(Tone.Rgb(petal), Tone.Rgb(0x4A5A6A), dy > 0 || dx > 0 ? 0.22f : 0));
        s.Set(px, py, Tone.Rgb(heart));
    }

    // ───────────────────────── The bird ─────────────────────────

    public const int BirdW = 18, BirdH = 16;

    static readonly string[][] Birds =
    {
        // Sitting, looking ahead.
        new[]
        {
            "..................", ".......ooooo......", "......obBBBbo.....", ".....obBBBBbbo....", ".....obBBrkwro....", ".....obbrrrrryy...",
            "....obbbrRRRro....", "...obbdbrRRRRro...", "..obbdddbrRRRro...", "..obdddddbrRRro...", ".oobddddbbrrggo...", "oddobddbbgggGo....", "oddddoobGGGGo.....", ".oodo..ooooo......", "...o....l..l......", "........ll.ll.....",
        },
        // Sitting, looking up, its breast puffed out: singing.
        new[]
        {
            ".......oooooyy....", "......obBBBrky....", ".....obBBBBrro....", ".....obBBbrrry....", ".....obbbrRRRro...", "....obbbrRRRRRo...",
            "....obbbrRRRRRro..", "...obbdbrRRRRRro..", "..obbdddbrRRRRro..", "..obdddddbrRRro...", ".oobddddbbrrggo...", "oddobddbbgggGo....", "oddddoobGGGGo.....", ".oodo..ooooo......", "...o....l..l......", "........ll.ll.....",
        },
        // Flying, its wings up.
        new[]
        {
            ".....oo...........", "....obdo..........", "....obddo.........", "....obBddo........", ".....obBddo.......", ".....obBBdooooo...",
            "oo....obBbdbBBbo..", "obboooobbbbBBkwo..", ".obbbbbbbbbrrrryy.", "..oobbbbbbrRRRro..", "....oobggrRRRRo...", "......oGGgrrro....", ".......oooooo.....", "..................", "..................", "..................",
        },
        // Flying, its wings down.
        new[]
        {
            "..................", "..................", "..................", "..................", "..................", "..........ooooo...",
            "oo......oobBBBbo..", "obboooobbbbBBkwo..", ".obbbbbbbbbrrrryy.", "..oobbdBBbrRRRro..", "....odddBBrRRRo...", "....oddbbbrrro....", ".....oddbooooo....", ".....odddo........", "......odo.........", ".......o..........",
        },
    };

    /// <summary>The little bird that sits on whatever is chosen, in its four pictures: a tit in spring, a finch in summer, else a robin. Looking right.</summary>
    public static Canvas Bird(int season)
    {
        var c = new Canvas(BirdW * Birds.Length, BirdH);
        var (back, breast) = season switch
        {
            0 => (new uint[] { 0x2E5478, 0x4A7CA8, 0x7CAED0 }, new uint[] { 0xD8A82A, 0xF6D858 }),
            1 => (new uint[] { 0x4A5A22, 0x74863A, 0xA4B45A }, new uint[] { 0xD0B02E, 0xF4E06A }),
            _ => (new uint[] { 0x4E3622, 0x76563A, 0xA07C56 }, new uint[] { 0xC84A22, 0xF07E3E }),
        };
        for (int f = 0; f < Birds.Length; f++)
            for (int y = 0; y < BirdH; y++)
                for (int x = 0; x < BirdW; x++)
                {
                    uint? at = Birds[f][y][x] switch
                    {
                        'o' => 0x1A110Eu, 'd' => back[0], 'b' => back[1], 'B' => back[2], 'r' => breast[0], 'R' => breast[1],
                        'g' => 0xE6DCCAu, 'G' => 0xB8AC9Au, 'k' => 0x0C0809u, 'w' => 0xFFFFFFu, 'y' => 0x6A5038u, 'l' => 0x7A4430u, _ => null,
                    };
                    if (at is { } a) c.Set(f * BirdW + x, y, Hex(a));
                }
        return c;
    }

    /// <summary>For a look at it all: "--signpost OUT.png" paints the signpost in the four seasons to a file.</summary>
    public static int Proof(string[] args)
    {
        const int w = 640, h = 400;
        var names = new[] { "Resume", "Invite friends", "Friends", "Save game", "Achievements", "Level-up tree", "Settings", "Controls", "To the title", "Quit the game" };
        var c = new Canvas(w * 2, h * 2);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int season = 0; season < 4; season++)
        {
            var p = new Canvas(w, h);
            p.Rect(0, 0, w, h, Hex(season == 3 ? 0x4A5470u : 0x3A4A38u));
            int m = w / 2, top = 30;
            var post = Post(season);
            for (int y = top + 30; y < h - 40; y++) for (int x = 0; x < post.W; x++) if (post.Has(x, y - top)) p.Set(m - post.W / 2 + x, y, post.Get(x, y - top));
            for (int i = names.Length - 1; i >= 0; i--)
            {
                bool left = i % 2 == 1;
                var b = Board(names[i], i, left, season);
                int bw = b.W, x0 = left ? m + Stub - bw : m - Stub, y0 = top + HeadH + 2 + i * 19, row = i == 3 ? 1 : 0;
                for (int y = 0; y < Row; y++) for (int x = 0; x < bw; x++) if (b.Has(x, y + row * Row)) { p.Set(x0 + x, y0 - Cap + y, b.Get(x, y + row * Row)); }
            }
            p.Blit(Head("Paused", season), m - HeadW / 2, top);
            p.Blit(Bunch(season), m - 92 - 13, top + 28);
            p.Blit(Lantern(), m + 92 - 8, top + 30);
            p.Blit(Hill(season), m - HillW / 2, h - HillH + 14);
            var bird = Bird(season);
            for (int f = 0; f < 4; f++) for (int y = 0; y < BirdH; y++) for (int x = 0; x < BirdW; x++) if (bird.Has(f * BirdW + x, y)) p.Set(20 + f * 24 + x, 20 + y, bird.Get(f * BirdW + x, y));
            c.Blit(p, season % 2 * w, season / 2 * h);
        }
        Console.WriteLine($"painted in {watch.ElapsedMilliseconds} ms");
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "signpost.png", c.W, c.H, c.Px);
        return 0;
    }
}
