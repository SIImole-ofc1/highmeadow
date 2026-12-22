using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The boards of the title's menu, which hang from the bough of the old oak on two ropes, one under the other: planks in
/// old paint, each with its little picture and its name. The first is the biggest, and has a window for the farmer's
/// face. Painted in the view's own pixels, on any thread.
/// </summary>
public static class BoughBoards
{
    /// <summary>How big everything is on a screen this high.</summary>
    public sealed record Sizes(int W, int H, int BigW, int BigH, int Gap, int First, int Letter, int BigLetter, int Hole)
    {
        /// <summary>Room above each board for what lies on it, and the edge of it that's seen from below.</summary>
        public const int Cap = 7, Edge = 3;
        /// <summary>The window for a face on the big board: how far from its left end, and how big.</summary>
        public int Window => Math.Min(36, BigH - Edge - 10);

        public static Sizes For(int viewH)
        {
            float s = Math.Clamp(viewH / 400f, 0.68f, 1.5f);
            int R(float v, int least) => Math.Max(least, (int)MathF.Round(v * s));
            return new Sizes(R(164, 138), R(25, 20), R(194, 156), R(54, 38), R(6, 3), R(17, 9), R(12.5f, 10), R(18, 14), R(15, 12));
        }
    }

    /// <summary>Which picture stands on a board (see <see cref="Signpost.Marks"/>; -1 for none), and which paint is on it.</summary>
    public readonly record struct Kind(int Mark, int Paint);

    public static Kind KindOf(string name) => name switch
    {
        "Continue" => new(0, 0), "Worlds" => new(8, 1), "New world" => new(0, 5), "Join a friend" => new(10, 4), "Friends" => new(1, 2), "Settings" => new(6, 6), "Quit" => new(9, 8),
        "Play" => new(0, 0), "Delete" => new(-1, 8), "Back" => new(-1, 3), _ => new(4, 3),
    };

    /// <summary>
    /// A board, twice one above the other: as it is, and lit up when it's chosen. Each is <see cref="Sizes.Cap"/> pixels
    /// higher than the board itself. note is a line of small writing under the name, on a big board.
    /// </summary>
    public static Canvas Board(string name, string? note, bool big, bool window, int season, Sizes z)
    {
        int w = big ? z.BigW : z.W, high = big ? z.BigH : z.H, row = high + Sizes.Cap, face = high - Sizes.Edge;
        var kind = KindOf(name);
        int seed = 1300 + name.Sum(c => c) % 97 * 13;
        var paint = Signpost.Paints[kind.Paint % Signpost.Paints.Length];
        var c = new Canvas(w, row * 2);
        // How far inside the front of the board a spot is: its ends are sawn a little askew, its corners worn off.
        float Front(float x, float y)
        {
            float wob = (N.V(x / 13f, 3, seed) - 0.5f) * 2.0f, wob2 = (N.V(x / 11f, 8, seed + 1) - 0.5f) * 2.0f;
            float lean = (y - face / 2f) / face;
            float from = 0.6f + N.V(y / 2.6f, 5, seed + 2) * 1.9f + lean * 1.5f, to = w - 1.6f - N.V(y / 2.4f, 6, seed + 3) * 1.9f + lean * 1.2f;
            float left = x - from, right = to - x, up = y - Math.Max(0, wob), down = face - 1 + Math.Min(0, wob2) - y;
            float e = Math.Min(Math.Min(left, right), Math.Min(up, down));
            if (e < 0) return float.NaN;
            float cx = Math.Min(left, right), cy = Math.Min(up, down);
            return cx + cy < 1.6f ? float.NaN : e;
        }
        int m = z.Hole;
        for (int r = 0; r < 2; r++)
        {
            int oy = r * row + Sizes.Cap;
            for (int y = 0; y < high; y++)
                for (int x = 0; x < w; x++)
                {
                    float e = Front(x, y);
                    if (float.IsNaN(e))
                    {
                        int k = 1;
                        while (k <= Sizes.Edge && float.IsNaN(Front(x, y - k))) k++;
                        if (k > Sizes.Edge) continue;
                        c.Set(x, oy + y, k == Sizes.Edge ? Line : Of(Oak, (k == 1 ? 0.22f : 0.13f) + (N.F(x / 14f, y, seed + 5, 2) - 0.5f) * 0.14f));
                        continue;
                    }
                    if (e < 0.9f && (float.IsNaN(Front(x - 1, y)) || float.IsNaN(Front(x + 1, y)) || float.IsNaN(Front(x, y - 1)))) { c.Set(x, oy + y, Line); continue; }
                    float grain = N.F(x / 30f, y / 1.5f, seed + 6, 3) - 0.5f;
                    float kx = w * (0.55f + 0.35f * N.H(seed, 1, 77)), ky = face * (0.25f + 0.5f * N.H(seed, 2, 77)), kd = MathF.Sqrt((x - kx) * (x - kx) * 0.14f + (y - ky) * (y - ky));
                    if (kd < 5) grain = MathF.Sin(kd * 2.6f) * 0.22f - (kd < 1.2f ? 0.3f : 0);
                    // A big one is two planks side by side.
                    float seam = big ? MathF.Abs(y - face * 0.52f - (N.V(x / 30f, 9, seed + 12) - 0.5f) * 1.6f) : 9;
                    float bevel = e < 2.6f ? (y < face / 2f ? 0.17f : -0.13f) * (1 - e / 3f) : seam < 1.6f ? (y < face * 0.52f ? -0.09f : 0.08f) : 0;
                    float tone = 0.53f + bevel - (y / (float)face - 0.5f) * 0.12f;
                    float worn = N.F(x / 13f, y / 2.5f, seed + 9, 4) + 0.24f * MathF.Exp(-e / 1.6f) - (N.V(x / 22f, y / 10f, seed + 10) - 0.5f) * 0.22f + 0.10f * MathF.Exp(-seam / 1.2f);
                    bool wood = paint == null || worn > 0.67f;
                    Color at = wood ? Of(Oak, tone - 0.02f + grain * 0.44f + Dot(x, y) * 0.07f) : Of(paint!, tone + 0.02f + grain * 0.20f + (worn > 0.62f ? 0.10f : 0) + Dot(x, y) * 0.07f);
                    bool split = MathF.Abs(y - face * (0.3f + 0.4f * N.H(seed, 4, 77)) - (N.V(x / 7f, 2, seed + 8) - 0.5f) * 3) < 0.55f && w - x < 9 + 20 * N.H(seed, 5, 77);
                    if (split || seam < 0.5f) at = Of(Oak, 0.07f);
                    if (r == 1)
                    {
                        at = at.Mul(1.24f).Mix(Hex(0xFFD27A), 0.10f);
                        if (e is >= 0.9f and < 2f) at = at.Mix(Hex(0xFFDF8A), y < face / 2f ? 0.85f : 0.5f);
                    }
                    c.Set(x, oy + y, at);
                }
            // The holes the ropes go through, worn dark, and the knots that hold it.
            foreach (int hx in new[] { m, w - 1 - m })
            {
                Knot(c, hx, oy + 3, true);
                Knot(c, hx, oy + face - 5, false);
            }
            Names(c, name, note, big, window, z, w, face, oy, r == 1);
            Dress(c, season, w, oy, seed, big, Front);
        }
        return c;
    }

    static void Knot(Canvas c, int x, int y, bool upper)
    {
        for (int j = -1; j <= 3; j++) for (int i = -2; i <= 2; i++) if (Math.Abs(i) + Math.Abs(j - 1) < 4) c.Set(x + i, y + j, Hex(0x1C0F08));
        for (int j = 0; j < 3; j++)
            for (int i = -1; i <= 1; i++)
                c.Set(x + i, y + j, Of(Rope, 0.86f - (i + 1) * 0.16f - j * 0.16f - (upper == ((i + j) % 2 == 0) ? 0.14f : 0)));
        for (int i = -1; i <= 1; i++) c.Set(x + i, y + 4, c.Get(x + i, y + 4).Mul(0.62f));
    }

    /// <summary>The picture of the key: you need your friend's code to come in.</summary>
    static readonly string[] Key = { ".............", "...####......", "..######.....", ".###..###....", ".##....##....", ".##....##....", ".###..###....", "..##########.", "...##########", ".........#.##", ".........#.##", ".........#...", "............." };

    static void Names(Canvas c, string name, string? note, bool big, bool window, Sizes z, int w, int face, int oy, bool lit)
    {
        var ink = lit ? Signpost.Lit : Signpost.Painted;
        int px = big ? z.BigLetter : z.Letter, from = z.Hole + 6;
        if (window)
        {
            // A square window, carved round, for the face.
            int s = z.Window, x0 = from, y0 = oy + (face - s) / 2;
            for (int y = -3; y < s + 3; y++)
                for (int x = -3; x < s + 3; x++)
                {
                    int e = Math.Min(Math.Min(x + 3, s + 2 - x), Math.Min(y + 3, s + 2 - y));
                    if (e == 0) { if (x is not -3 || y is not -3) c.Set(x0 + x, y0 + y, Line); continue; }
                    if (e < 3) c.Set(x0 + x, y0 + y, Of(Brass, (y < x == y < s - x ? 0.30f : 0.62f) + (e == 1 ? 0.24f : 0) + (lit ? 0.12f : 0) + Dot(x, y) * 0.1f));
                    else c.Set(x0 + x, y0 + y, Hex(0x1A2436));
                }
            from += s + 8;
        }
        else
        {
            var kind = KindOf(name);
            int at = oy + (face - 13) / 2;
            if (kind.Mark < 0) from = (w - Lettering.Measure(name, px)) / 2;
            else
            {
                Signpost.Picture(c, kind.Mark == 10 ? Key : Signpost.Marks[kind.Mark % Signpost.Marks.Length], from, at, lit);
                from += 13 + 6;
            }
        }
        var (letters, line) = Lettering.Paint(name, px, ink);
        bool two = note != null;
        // (Letters stand on their line; the middle of a small letter is a third of the pen's size above it.)
        int foot = oy + (two ? NameLine(z) : (int)MathF.Round(face / 2f + px * 0.36f));
        c.Blit(letters, from - 4 - ink.Round, foot - line);
    }

    /// <summary>The line the big board's name stands on, and where the small writing under it goes (two lines, if there's room for them).</summary>
    static int NameLine(Sizes z) => (int)MathF.Round(z.BigLetter * 0.78f) + (Two(z) ? 9 : 6);
    public static Point NoteAt(Sizes z) => new(z.Hole + 6 + z.Window + 9, NameLine(z) + (Two(z) ? 6 : 5));
    public static bool Two(Sizes z) => z.BigH >= 50;

    /// <summary>What the season has left on a board: snow, leaves, or ivy that has begun to climb over its end.</summary>
    static void Dress(Canvas c, int season, int w, int oy, int seed, bool big, Func<float, float, float> front)
    {
        var rng = new Random(seed + season * 7);
        float Top(int x) { for (int y = 0; y < 12; y++) if (!float.IsNaN(front(x, y))) return y; return -1; }
        if (season == 3)
        {
            for (int x = 1; x < w - 1; x++)
            {
                float top = Top(x);
                if (top < 0) continue;
                float deep = (big ? 5.2f : 4.2f) * MathF.Min(1, MathF.Min(x, w - 1 - x) / 5f) * (0.4f + 0.85f * N.F(x / 17f, 1, seed + 20, 2)), hang = 0.2f + 1.7f * N.V(x / 5f, 7, seed + 21);
                if (N.V(x / 19f, 3, seed + 22) < 0.20f) continue;
                for (int y = (int)MathF.Floor(top - deep); y <= top + hang; y++)
                    c.Set(x, oy + y, Hex(y <= top - deep + 1 ? 0xFFFFFFu : y > top + hang - 1.2f ? 0x9FB4D8u : 0xE4EDFAu));
            }
            return;
        }
        if (season == 2)
        {
            for (int i = 0; i < (big ? 5 : 2); i++)
            {
                int x = rng.Next(6, w - 8);
                Signpost.Leaf(c, x, oy + (int)Top(x) - 1, rng);
            }
        }
        // Ivy (red in autumn) over one end of it; on the big one over both.
        for (int end = 0; end < 2; end++)
        {
            if (!big && (end == 1 || rng.NextDouble() < 0.45)) continue;
            bool right = big ? end == 1 : rng.Next(2) == 0;
            int len = big ? 20 + rng.Next(14) : 9 + rng.Next(9);
            uint[] tones = season == 2 ? new[] { 0x6A1C1Cu, 0xA8342Au, 0xD8603Au } : new[] { 0x1E4420u, 0x3E7A30u, 0x78B044u };
            for (int i = 0; i < len * 2; i++)
            {
                double q = rng.NextDouble();
                int x = (int)(q * q * len), y = (int)(rng.NextDouble() * 6 * (1 - q) * (big ? 1.6 : 1)) - 2;
                if (right) x = w - 1 - x;
                int t = rng.Next(3);
                foreach (var (dx, dy, d) in new[] { (0, 0, 1), (1, 0, 1), (0, 1, 0), (1, 1, 0), (0, -1, 2) }) c.Set(x + dx, oy + y + dy, Hex(tones[Math.Clamp(d + t - 1, 0, 2)]));
            }
            if (season is 0 or 1)
                for (int i = 0; i < (big ? 4 : 1); i++)
                {
                    int x = 2 + rng.Next(len), y = rng.Next(3) - 2;
                    if (right) x = w - 3 - x;
                    uint petal = season == 0 ? rng.Next(2) == 0 ? 0xFFFFFFu : 0xF7B4CCu : rng.Next(2) == 0 ? 0xFFD84Au : 0xF05A4Au;
                    foreach (var (dx, dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) }) c.Set(x + dx, oy + y + dy, Hex(petal));
                    c.Set(x, oy + y, Hex(season == 0 ? 0xFFC93Cu : 0x8A4A1Cu));
                }
        }
    }

    /// <summary>The small board under the name: a thin plank of plain oak, with what the game is on it.</summary>
    public static Canvas Strip(string text, int season, float u)
    {
        int px = Math.Max(10, (int)MathF.Round(11.5f * u)), high = Math.Max(14, (int)MathF.Round(17 * u)), face = high - 2;
        var (letters, line) = Lettering.Paint(text, px, Lettering.Cream);
        int w = letters.W + (int)(22 * MathF.Max(0.8f, u));
        const int seed = 1811;
        var c = new Canvas(w, high + Sizes.Cap);
        float Front(float x, float y)
        {
            // Its ends are cut to points, like a ribbon's the other way round.
            float half = MathF.Abs(y - face / 2f), from = 0.8f + half * 0.55f + (N.V(y / 2f, 1, seed) - 0.5f) * 1.2f, wob = (N.V(x / 12f, 3, seed) - 0.5f) * 1.4f;
            float e = Math.Min(Math.Min(x - from, w - 1 - from - x), Math.Min(y - Math.Max(0, wob), face - 1 + Math.Min(0, wob) - y));
            return e < 0 ? float.NaN : e;
        }
        for (int y = 0; y < high; y++)
            for (int x = 0; x < w; x++)
            {
                float e = Front(x, y);
                if (float.IsNaN(e))
                {
                    int k = 1;
                    while (k <= 2 && float.IsNaN(Front(x, y - k))) k++;
                    if (k <= 2) c.Set(x, Sizes.Cap + y, k == 2 ? Line : Of(Oak, 0.18f));
                    continue;
                }
                if (e < 0.9f) { c.Set(x, Sizes.Cap + y, Line); continue; }
                float grain = N.F(x / 26f, y / 1.4f, seed + 6, 3) - 0.5f;
                c.Set(x, Sizes.Cap + y, Of(Oak, 0.42f + (e < 2 ? (y < face / 2f ? 0.18f : -0.10f) : 0) + grain * 0.40f + Dot(x, y) * 0.07f));
            }
        // (The words come last: the board is so thin that snow or leaves would lie on them.)
        Dress(c, season, w, Sizes.Cap, seed, false, Front);
        c.Blit(letters, (w - letters.W) / 2, Sizes.Cap + (int)MathF.Round(face / 2f + px * 0.34f) - line);
        return c;
    }

    // ───────────────────────── Ropes ─────────────────────────

    /// <summary>A rope this thick, longer than any view is high.</summary>
    public static Canvas RopePiece(int thick)
    {
        var c = new Canvas(thick + 2, 640);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                if (x == 0 || x == c.W - 1) { c.Set(x, y, Hex(0x2A1A0C)); continue; }
                int twist = (y + x * 2) % 5;
                c.Set(x, y, twist == 0 ? Of(Rope, 0.10f) : Of(Rope, 0.78f - (x - 1) * 0.36f / thick - twist * 0.03f));
            }
        return c;
    }

    /// <summary>Rope wound round the bough, this thick there: three turns and a knot, where a rope hangs from.</summary>
    public static Canvas Winding(int thick)
    {
        const int w = 15;
        var c = new Canvas(w, thick + 9);
        for (int turn = 0; turn < 3; turn++)
            for (int y = 0; y < thick + 3; y++)
            {
                // Round the wood: steep in the middle, bending away at its upper and lower edge.
                float t = (y - (thick + 3) / 2f) / ((thick + 3) / 2f), x = 2 + turn * 3.6f + t * 1.6f, lit = 0.80f - 0.42f * MathF.Max(0, t) - (t < -0.8f ? 0.1f : 0);
                for (int q = -1; q <= 3; q++)
                {
                    int px = (int)MathF.Round(x) + q, py = y + 1;
                    if (q is -1 or 3) { if (!c.Has(px, py)) c.Set(px, py, Hex(0x20120A)); }
                    else c.Set(px, py, Of(Rope, lit - q * 0.13f - ((y + q) % 4 == 0 ? 0.30f : 0)));
                }
            }
        // The knot, with its two short ends.
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
            {
                float d = MathF.Sqrt((x - 3) * (x - 3) + (y - 3) * (y - 3));
                if (d < 3.6f) c.Set(4 + x, thick + 1 + y, d > 2.7f ? Hex(0x20120A) : Of(Rope, 0.86f - (x + y) * 0.075f - ((x + y) % 3 == 0 ? 0.2f : 0)));
            }
        return c;
    }

    // ───────────────────────── To look at them ─────────────────────────

    /// <summary>"--titleart OUT.png [height of the view]" paints the carved name and the boards for every season to a file.</summary>
    public static int Proof(string[] args)
    {
        int high = args.Length > 2 ? int.Parse(args[2]) : 400;
        var z = Sizes.For(high);
        float u = high / 400f, scale = 0.37f * u;
        var c = new Canvas(760, 760);
        uint[] skies = { 0x8CC4EE, 0x58A0E2, 0x101C40, 0xB8D8EC };
        string[] names = { "Worlds", "New world", "Join a friend", "Friends", "Settings", "Quit" };
        for (int s = 0; s < 4; s++)
        {
            int x0 = s % 2 * 380, y0 = s / 2 * 380;
            c.Rect(x0, y0, 380, 380, Hex(skies[s]));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var letters = WoodLetters.Paint(scale, s);
            long a = clock.ElapsedMilliseconds;
            float x = x0 + 12;
            foreach (var l in letters)
            {
                c.Blit(l.Pic, (int)MathF.Round(x + l.Wide / 2 - l.Foot.X), y0 + 74 - (int)l.Foot.Y);
                x += l.Wide + 2;
            }
            int by = y0 + 96;
            var big = Board("Continue", "Highmeadow", true, true, s, z);
            void Put(Canvas b, int px, int py, int row) { int h = b.H / 2; for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < b.W; xx++) if (b.Has(xx, yy + row * h)) c.Set(px + xx, py + yy, b.Get(xx, yy + row * h)); }
            Put(big, x0 + 8, by, 0);
            Put(big, x0 + 196, by, 1);
            by += z.BigH + z.Gap + 4;
            for (int i = 0; i < names.Length; i++)
            {
                var b = Board(names[i], null, false, false, s, z);
                Put(b, x0 + 20, by, 0);
                Put(b, x0 + 210, by, 1);
                by += z.H + z.Gap;
            }
            Console.WriteLine($"letters in {a} ms, boards in {clock.ElapsedMilliseconds - a} ms");
        }
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "titleart.png", c.W, c.H, c.Px);
        return 0;
    }
}
