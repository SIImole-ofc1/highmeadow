using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// A notice board, for the pages of the menus: a big sheet of old paper in a frame of four rough poles, lashed together
/// with rope at the corners, its name carved on a board of its own at the top, and what the season has left on it.
/// It hangs from two ropes. Painted to the size of the page, on any thread.
/// </summary>
public static class Notices
{
    /// <summary>The room round the page for the poles, their ends, and the name.</summary>
    public const int Side = 20, Above = 26, Below = 20;
    /// <summary>How far in from the page's sides the ropes are, as a part of its width.</summary>
    public const float RopeAt = 0.13f;
    const float Pole = 12, In_ = 2.5f;      // how thick a pole is, and how far its inner side reaches over the page

    static readonly Color[] Bark = Steps(0x140B06, 0x321D10, 0x57361D, 0x80552F, 0xAC7C48, 0xD8AE74);

    /// <summary>The paper by itself: cloudy, with fibres in it, darker towards its edges.</summary>
    static Color Paper_(int x, int y, int w, int h, int seed)
    {
        float e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
        return Frames.PaperOf(Frames.PaperTone(x, y, seed) - 0.17f * MathF.Exp(-e / 9f), x, y);
    }

    /// <summary>The whole board for a page of this size. The page's corner is at (<see cref="Side"/>, <see cref="Above"/>) of it.</summary>
    public static Canvas Board(int w, int h, string title, int season)
    {
        var c = new Canvas(w + 2 * Side, h + Above + Below);
        int seed = 1200 + w % 97 + h % 89, ox = Side, oy = Above;
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                var at = Paper_(x, y, w, h, seed);
                // The poles' shadow on it.
                float dark = 0.34f * MathF.Exp(-Math.Max(0, y - In_) / 3.4f) + 0.26f * MathF.Exp(-Math.Max(0, x - In_) / 2.6f) + 0.10f * MathF.Exp(-Math.Max(0, w - x - In_) / 2f);
                c.Set(ox + x, oy + y, at.Mix(Hex(0x4A2E1A), Math.Min(0.6f, dark)));
            }
        // The poles: the two upright ones, and the two across over them.
        float mid = Pole / 2 - In_;
        PoleAlong(c, oy - Pole - 5, oy + h + Pole + 3, ox - mid, true, seed + 11, 0.47f);
        PoleAlong(c, oy - Pole - 4, oy + h + Pole + 5, ox + w - 1 + mid, true, seed + 12, 0.45f);
        PoleAlong(c, ox - Pole - 6, ox + w + Pole + 5, oy - mid, false, seed + 13, 0.51f);
        PoleAlong(c, ox - Pole - 4, ox + w + Pole + 6, oy + h - 1 + mid, false, seed + 14, 0.47f);
        foreach (var (x, y) in new[] { (ox - mid, oy - mid), (ox + w - 1 + mid, oy - mid), (ox - mid, oy + h - 1 + mid), (ox + w - 1 + mid, oy + h - 1 + mid) }) Lashing(c, x, y);
        // The ropes it hangs by go three times round the upper pole.
        foreach (float at in new[] { w * RopeAt, w * (1 - RopeAt) })
            for (int turn = 0; turn < 3; turn++)
                for (int y = (int)(oy - mid - Pole / 2 - 1); y <= oy - mid + Pole / 2 + 1; y++)
                    for (int q = 0; q < 3; q++)
                    {
                        float v = (y - (oy - mid)) / (Pole / 2 + 1.5f);
                        if (MathF.Abs(v) > 1) continue;
                        int x = (int)(ox + at) - 4 + turn * 3 + q;
                        c.Set(x, y, q == 2 ? Of(Rope, 0.05f) : Of(Rope, 0.62f - v * 0.34f + ((y + q + turn) % 3 == 0 ? -0.16f : 0.06f)));
                    }
        Season(c, w, h, ox, oy, season, seed);
        Name(c, title, ox + w / 2, oy, season);
        return c;
    }

    /// <summary>A rough pole, from one end to the other along x (or y), its middle on the line at.</summary>
    static void PoleAlong(Canvas c, float from, float to, float at, bool down, int seed, float tone)
    {
        float Wob(float u) => (N.V(u / 41f, 1, seed) - 0.5f) * 1.8f;
        float Half(float u) => Pole / 2 + (N.V(u / 23f, 2, seed + 1) - 0.5f) * 1.5f - MathF.Max(0, 1.2f - Math.Min(u - from, to - u)) * 1.4f;
        int a0 = (int)from - 1, a1 = (int)to + 2, b0 = (int)(at - Pole / 2 - 3), b1 = (int)(at + Pole / 2 + 4);
        // Knots here and there, where branches were.
        var rng = new Random(seed);
        var knots = Enumerable.Range(0, 2 + (int)((to - from) / 110)).Select(_ => (U: from + 14 + (float)rng.NextDouble() * (to - from - 28), V: ((float)rng.NextDouble() - 0.5f) * 5)).ToArray();
        Relief(c, down ? b0 : a0, down ? a0 : b0, down ? b1 : a1, down ? a1 : b1, (x, y) =>
        {
            float u = down ? y : x, v = (down ? x : y) - at - Wob(u);
            if (u < from || u > to) return float.NaN;
            float half = Half(u);
            if (MathF.Abs(v) > half) return float.NaN;
            return half * MathF.Sqrt(1 - v * v / (half * half + 0.4f));
        }, Bark, tone, 0.17f, (x, y) =>
        {
            float u = down ? y : x, v = (down ? x : y) - at - Wob(u);
            float g = (N.F(u / 26f, v / 1.4f, seed + 3, 3) - 0.5f) * 0.36f + (N.V(u / 50f, v / 7f, seed + 4) - 0.5f) * 0.12f;
            foreach (var (ku, kv) in knots)
            {
                float d = MathF.Sqrt((u - ku) * (u - ku) * 0.5f + (v - kv) * (v - kv));
                if (d < 3.6f) g = MathF.Sin(d * 2.9f) * 0.16f - (d < 1.1f ? 0.34f : 0.02f);
            }
            if (u - from < 2 || to - u < 2) g += 0.16f;      // sawn off
            return g;
        });
    }

    /// <summary>Rope wound crosswise round two poles where they meet.</summary>
    static void Lashing(Canvas c, float cx, float cy)
    {
        const int r = 9;
        var on = new Dictionary<(int, int), float>();
        for (int layer = 0; layer < 2; layer++)
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    float along = layer == 0 ? x + y : x - y, across = layer == 0 ? x - y : x + y;
                    if (MathF.Abs(across) > 6 || MathF.Abs(along) > 15.5f) continue;
                    if (MathF.Abs(x) > 7.5f && MathF.Abs(y) > 7.5f) continue;
                    float strand = (across + 6.5f) / 4.34f, f = strand - MathF.Floor(strand);
                    float t = f < 0.2f ? 0.05f : 0.40f + 0.5f * MathF.Sin((f - 0.2f) / 0.8f * MathF.PI) - (x + y) * 0.012f + (((int)MathF.Floor(along / 2f) + (int)strand) % 2 == 0 ? 0.07f : -0.09f);
                    on[(x, y)] = t - MathF.Pow(MathF.Abs(along) / 15.5f, 4) * 0.35f;
                }
        foreach (var ((x, y), _) in on)
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (!on.ContainsKey((x + dx, y + dy)) && c.Has((int)cx + x + dx, (int)cy + y + dy)) c.Set((int)cx + x + dx, (int)cy + y + dy, Line);
        foreach (var ((x, y), t) in on) c.Set((int)cx + x, (int)cy + y, t < 0.1f ? Hex(0x2A1A0C) : Of(Rope, t));
    }

    public const int NameH = 27;

    /// <summary>The carved board with the page's name, over the upper pole.</summary>
    static void Name(Canvas c, string title, int cx, int oy, int season)
    {
        const int px = 15;
        int wide = Lettering.Measure(title, px), half = wide / 2 + 20, y0 = oy - 16, y1 = y0 + NameH;
        float Shape(float x, float y)
        {
            float dx = MathF.Abs(x - cx), t = (y - y0) / (float)(NameH - 1);
            // Its ends run out in a point between two curves.
            float reach = half - 9 * MathF.Pow(MathF.Abs(t - 0.5f) * 2, 1.4f) * (MathF.Abs(t - 0.5f) > 0.30f ? 0.45f : 1);
            float e = Math.Min(reach - dx, Math.Min(y - y0, y1 - 1 - y));
            return e < 0 ? float.NaN : e;
        }
        for (int y = y0 + 2; y < y1 + 4; y++)
            for (int x = cx - half; x < cx + half + 3; x++)
                if (!float.IsNaN(Shape(x - 1, y - 3)) && c.Has(x, y)) c.Set(x, y, c.Get(x, y).Mix(Hex(0x1E0F08), 0.42f));
        var dark = Steps(0x120806, 0x2A160C, 0x4A2A16, 0x6C4224, 0x94643A, 0xC49460);
        Relief(c, cx - half - 1, y0, cx + half + 2, y1, (x, y) => Pillow(Shape(x, y), 2.6f, 1.9f), dark, 0.46f, 0.22f, (x, y) => (N.F(x / 30f, y / 1.6f, 1301, 3) - 0.5f) * 0.32f + (N.V(x / 50f, y / 12f, 1302) - 0.5f) * 0.1f);
        for (int y = y0; y < y1; y++)
            for (int x = cx - half; x <= cx + half; x++)
            {
                float e = Shape(x, y);
                if (e is >= 3f and < 4f) c.Set(x, y, Of(Brass, 0.42f + (y < oy ? 0.16f : -0.06f) + (N.V(x / 3f, y / 3f, 1303) - 0.5f) * 0.3f));
            }
        foreach (int s in new[] { -1, 1 })
        {
            int x = cx + s * (half - 11), y = y0 + NameH / 2;
            c.Rect(x - 1, y - 2, 4, 4, Line);
            c.Set(x, y - 1, Of(Brass, 1));
            c.Set(x + 1, y - 1, Of(Brass, 0.75f));
            c.Set(x, y, Of(Brass, 0.6f));
            c.Set(x + 1, y, Of(Brass, 0.35f));
        }
        var (letters, line) = Lettering.Paint(title, px, Lettering.Gold);
        c.Blit(letters, cx - wide / 2 - 4 - Lettering.Gold.Round, y0 + 19 - line);
        if (season == 3) Snow(c, cx - half + 8, cx + half - 8, y0, 1310, 3.4f);
    }

    static void Snow(Canvas c, int x0, int x1, int top, int seed, float deep)
    {
        for (int x = x0; x <= x1; x++)
        {
            float lies = Math.Clamp((N.V(x / 26f, 5, seed) - 0.10f) / 0.16f, 0, 1);
            if (lies <= 0) continue;
            float d = deep * lies * MathF.Min(1, MathF.Min(x - x0 + 1, x1 - x + 1) / 6f) * (0.5f + 0.8f * N.F(x / 17f, 1, seed + 1, 2)), hang = lies * (0.6f + 2.2f * N.V(x / 6f, 7, seed + 2));
            for (int y = (int)MathF.Floor(top - d); y <= top + hang; y++)
                c.Set(x, y, Hex(y <= top - d + 1 ? 0xFFFFFFu : y > top + hang - 1.2f ? 0x9FB4D8u : 0xE4EDFAu));
        }
    }

    /// <summary>Ivy over one corner, green, in flower or red; or snow along the upper pole.</summary>
    static void Season(Canvas c, int w, int h, int ox, int oy, int season, int seed)
    {
        if (season < 0) return;
        int upper = (int)(oy - (Pole - In_)) + 1;
        if (season == 3)
        {
            Snow(c, ox - 14, ox + w + 14, upper, seed + 40, 4.4f);
            return;
        }
        var rng = new Random(seed + season);
        uint[] leaf = season == 2 ? new[] { 0x5E1812u, 0xA02E1Cu, 0xD05828u, 0xECA040u } : season == 1 ? new[] { 0x1C3216u, 0x33561Eu, 0x56802Eu, 0x86AE48u } : new[] { 0x22401Au, 0x3E6A26u, 0x68983Au, 0xA0C860u };
        // Along the upper pole from the left corner, and down the left one.
        void Grow(float x, float y, float dx, float dy, int n)
        {
            float a = 0;
            for (int i = 0; i < n; i++)
            {
                a += 0.5f;
                float px = x + dx * i * 3 + dy * MathF.Sin(a) * 3.4f, py = y + dy * i * 3 + dx * MathF.Sin(a) * 3.4f;
                c.Set((int)px, (int)py, Hex(0x3A2A18));
                c.Set((int)(px + dx), (int)(py + dy), Hex(0x3A2A18));
                if (rng.NextDouble() < i / (float)n * 0.5) continue;
                Ivy(c, (int)px + rng.Next(-3, 4), (int)py + rng.Next(-3, 4), leaf, rng);
                if (season < 2 && rng.Next(4) == 0)
                {
                    int bx = (int)px + rng.Next(-4, 5), by = (int)py + rng.Next(-4, 5);
                    var (petal, heart) = season == 0 ? (0xF6E8FFu, 0xB88AE0u) : (0xFFE27Au, 0xE08A2Au);
                    foreach (var (qx, qy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) }) c.Set(bx + qx, by + qy, Hex(petal).Mul(qx + qy > 0 ? 0.86f : 1));
                    c.Set(bx, by, Hex(heart));
                }
            }
        }
        Grow(ox - 8, oy - 5, 1, 0, 26);
        Grow(ox - 4, oy - 6, 0, 1, 20);
        Grow(ox + w + 8, oy + h + 2, -1, 0, 11);
        Grow(ox + w + 4, oy + h + 5, 0, -1, 9);
    }

    static void Ivy(Canvas c, int x, int y, uint[] tones, Random rng)
    {
        string[] rows = rng.Next(3) switch
        {
            0 => new[] { ".2.2.", "33232", "13231", ".121.", "..1.." },
            1 => new[] { "..2..", ".323.", "33231", ".121.", "....." },
            _ => new[] { ".23..", "3323.", ".2321", "..11.", "....." },
        };
        int lighter = rng.Next(3) == 0 ? 1 : 0;
        for (int j = 0; j < 5; j++)
            for (int i = 0; i < 5; i++)
                if (rows[j][i] != '.') c.Set(x - 2 + i, y - 2 + j, Hex(tones[Math.Clamp(rows[j][i] - '0' - 1 + lighter, 0, 3)]));
        // A line of shade under it, so it lies on the wood.
        for (int i = 0; i < 5; i++) if (c.Has(x - 2 + i, y + 3) && rows[3][i] != '.') c.Set(x - 2 + i, y + 3, c.Get(x - 2 + i, y + 3).Mul(0.6f));
    }

    /// <summary>The rope it hangs from, longer than any view is high.</summary>
    public static Canvas RopePiece()
    {
        var c = new Canvas(6, 620);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < 6; x++)
            {
                if (x is 0 or 5) { if ((y + x) % 6 != 0) c.Set(x, y, Hex(0x2A1A0C)); continue; }
                int twist = (y + x * 2) % 6;
                c.Set(x, y, twist == 0 ? Of(Rope, 0.12f) : Of(Rope, 0.74f - x * 0.09f - twist * 0.03f));
            }
        return c;
    }

    /// <summary>For a look at it: "--notices OUT.png" paints a board for each season to a file.</summary>
    public static int Proof(string[] args)
    {
        var c = new Canvas(860, 640);
        c.Rect(0, 0, c.W, c.H, Hex(0x34423A));
        string[] names = { "Settings", "Achievements", "Level-up tree", "Friends" };
        for (int s = 0; s < 4; s++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var b = Board(336, 248, names[s], s);
            Console.WriteLine($"{names[s]} in {watch.ElapsedMilliseconds} ms");
            int x = 22 + s % 2 * 420, y = 14 + s / 2 * 312;
            var rope = RopePiece();
            foreach (float at in new[] { 336 * RopeAt, 336 * (1 - RopeAt) }) c.Blit(rope, x + Side + (int)at - 3, y + 16 - rope.H);
            c.Blit(b, x, y);
        }
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "notices.png", c.W, c.H, c.Px);
        return 0;
    }
}
