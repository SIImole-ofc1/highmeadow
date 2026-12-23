using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What comes up out of the ground round the name of a place: pines for the pine forest, reeds and water for the
/// lakes, peaks for the highlands, a village's own houses with their lamps lit at night. Small pictures with a dark line
/// round them, each to be seen on top of the world, in the colours of the season.
/// </summary>
public static partial class PlaceArt
{
    public enum Land { Meadow, Pines, Birches, Oaks, Lake, Highlands, Quarry, Flowers, Marsh, Maples, Blossom, Home, Fields, Hut, Village, Castle, Crypt }

    /// <summary>A castle or a crypt: the same at every hour and season, and nothing green about it.</summary>
    public static bool Ruin(Land l) => l is Land.Castle or Land.Crypt;

    /// <param name="Region">For a village, whose houses it has (<see cref="Core.HouseStyles.Regions"/>), or -1.</param>
    /// <param name="Lone">Only the one house.</param>
    public readonly record struct Look(Land Land, int Season, bool Night, int Region = -1, bool Lone = false, int Seed = 1);

    /// <summary>One of the pictures: where it is on the sheet, where its upper left corner stands (measured from the middle of the line), and how soon it comes up.</summary>
    public sealed record Piece(Rectangle Src, int X, int Y, float At, bool Front, Point? Smoke = null);

    public sealed record Sheet(Canvas Picture, Piece[] Pieces, Rectangle Ground);

    const uint Line = 0x2A1712;
    // Windows with somebody at home: they stay as bright at night.
    const uint Lit = 0xFFD873, LitUp = 0xFFF2B4, LitLow = 0xF0A840;

    // ───────────────────────── Colours, dark to light ─────────────────────────

    static readonly uint[] Spring = { 0x1F4A2A, 0x2F6E34, 0x4C9A3E, 0x7CC352, 0xB9E27A }, Summer = { 0x183F24, 0x26602E, 0x3C8436, 0x64A945, 0x9CCE62 },
        Rust = { 0x5A2A12, 0x8E4A1A, 0xC4742A, 0xE8A23C, 0xFBD070 }, Red = { 0x5C1418, 0x94241E, 0xCC4226, 0xEE7434, 0xFFB35A },
        Yellow = { 0x7A5414, 0xB0821E, 0xDDB034, 0xF6D75A, 0xFFF0A0 }, Pink = { 0x9A4468, 0xCC6A8E, 0xEE9AB4, 0xFBC6D4, 0xFFEAF0 },
        Needles = { 0x10302A, 0x1B4A38, 0x2A6A46, 0x46905A, 0x7CBA78 }, Stone = { 0x33373E, 0x575A60, 0x82858A, 0xB0B2B0, 0xDCDCD4 },
        Bark = { 0x3A2114, 0x5E3820, 0x8A5A34, 0xB48250 }, Snow = { 0x8FA6C4, 0xC2D4E6, 0xE8F1F8, 0xFFFFFF },
        Water = { 0x1F5C8A, 0x2F86B8, 0x58B4DC, 0xA6E0F2, 0xFFFFFF }, Straw = { 0x6A4A18, 0xA07828, 0xD0A444, 0xF0CC70, 0xFFEBA8 };

    static uint[] Leaves(int season) => season switch { 0 => Spring, 2 => Rust, _ => Summer };
    static float H(int x, int y, int seed) => Noise.Hash(x, y, seed);
    static Color Of(uint[] ramp, float tone) => Hex(ramp[Math.Clamp((int)(tone * ramp.Length), 0, ramp.Length - 1)]);

    // ───────────────────────── Trees ─────────────────────────

    /// <summary>A crown out of round clumps, lit from the upper left.</summary>
    static void Crown(Canvas c, float cx, float cy, float rx, float ry, uint[] ramp, int seed, float size)
    {
        var rng = new Random(seed);
        var clumps = new List<(float X, float Y)>();
        for (int i = 0; i < (int)(rx * ry / size * 0.62f) + 5; i++)
        {
            float a = (float)rng.NextDouble() * MathF.Tau, d = MathF.Sqrt((float)rng.NextDouble());
            clumps.Add((cx + MathF.Cos(a) * (rx - size * 0.8f) * d, cy + MathF.Sin(a) * (ry - size * 0.8f) * d));
        }
        foreach (var (x, y) in clumps.OrderByDescending(p => p.Y + p.X * 0.35f))
        {
            float r = size * (0.85f + 0.35f * (float)rng.NextDouble());
            for (int py = (int)(y - r); py <= y + r; py++)
                for (int px = (int)(x - r); px <= x + r; px++)
                {
                    float dx = (px - x) / r, dy = (py - y) / r;
                    if (dx * dx + dy * dy > 1) continue;
                    float tone = 0.46f - dx * 0.17f - dy * 0.27f - (y - cy) / ry * 0.2f - (x - cx) / rx * 0.1f + (H(px, py, seed) - 0.5f) * 0.14f;
                    c.Set(px, py, Of(ramp, tone));
                }
        }
    }

    /// <summary>Bare branches, one out of another.</summary>
    static void Branch(Canvas c, float x, float y, float angle, float len, int thick, Random rng)
    {
        float x1 = x + MathF.Cos(angle) * len, y1 = y + MathF.Sin(angle) * len;
        c.Line((int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(x1), (int)MathF.Round(y1), Hex(thick > 1 ? 0x6A4428u : 0x7E5636u), thick);
        if (len < 4) return;
        int n = rng.Next(2, 4);
        for (int i = 0; i < n; i++)
            Branch(c, x + (x1 - x) * (0.55f + 0.45f * i / Math.Max(1, n - 1)), y + (y1 - y) * (0.55f + 0.45f * i / Math.Max(1, n - 1)), angle + (i % 2 == 0 ? -1 : 1) * (0.4f + 0.4f * (float)rng.NextDouble()), len * (0.56f + 0.14f * (float)rng.NextDouble()), Math.Max(1, thick - 1), rng);
    }

    /// <summary>A broad tree; without a ramp it stands bare.</summary>
    static Canvas Broad(int h, uint[]? leaves, int seed, float wide = 0.92f, uint[]? bark = null)
    {
        int w = (int)(h * wide) | 1;
        var c = new Canvas(w, h);
        var wood = bark ?? Bark;
        int mid = w / 2, trunk = Math.Max(2, h / 9);
        for (int y = (int)(h * 0.45f); y < h; y++)
        {
            int flare = y > h - 3 ? y - (h - 3) : 0;
            for (int x = mid - trunk / 2 - flare; x <= mid + (trunk - 1) / 2 + flare; x++) c.Set(x, y, Of(wood, 0.8f - (x - mid + trunk / 2f) / trunk * 0.7f));
        }
        if (leaves == null)
        {
            var rng = new Random(seed);
            foreach (float a in new[] { -2.2f, -1.75f, -1.3f, -0.9f }) Branch(c, mid, h * 0.55f, a + 0.2f * (float)rng.NextDouble(), h * 0.24f, 2, rng);
            return c;
        }
        c.Line(mid, (int)(h * 0.66f), mid - w / 5, (int)(h * 0.5f), Of(wood, 0.4f));
        c.Line(mid, (int)(h * 0.62f), mid + w / 5, (int)(h * 0.48f), Of(wood, 0.1f));
        Crown(c, w / 2f - 0.5f, h * 0.35f, w / 2f, h * 0.35f, leaves, seed, Math.Max(3, h / 8.5f));
        return c;
    }

    static Canvas Birch(int h, int season, int seed)
    {
        int w = (int)(h * 0.5f) | 1, mid = w / 2;
        var c = new Canvas(w, h);
        for (int y = (int)(h * 0.3f); y < h; y++)
        {
            c.Set(mid, y, Hex(0xF4F0E4));
            c.Set(mid + 1, y, Hex(0xBDB8AC));
            if (H(1, y / 2, seed) < 0.3f) c.Set(mid + (y & 1), y, Hex(0x3A3632));
        }
        if (season == 3)
        {
            var rng = new Random(seed);
            for (int i = 0; i < 5; i++) Branch(c, mid, h * (0.62f - i * 0.1f), i % 2 == 0 ? -2.3f : -0.85f, h * (0.24f - i * 0.02f), 1, rng);
            c.VLine(mid, 2, (int)(h * 0.3f), Hex(0xD8D2C4));
            return c;
        }
        var ramp = season switch { 0 => Spring, 2 => Yellow, _ => Summer };
        Crown(c, mid, h * 0.24f, w * 0.38f, h * 0.24f, ramp, seed, h / 10f);
        Crown(c, mid - 1, h * 0.46f, w * 0.48f, h * 0.17f, ramp, seed + 1, h / 11f);
        for (int y = (int)(h * 0.34f); y < h * 0.6f; y++) if (H(3, y / 3, seed) < 0.4f) c.Set(mid, y, Hex(0xF4F0E4));
        return c;
    }

    static Canvas Pine(int h, int season, int seed)
    {
        int w = (int)(h * 0.6f) | 1, mid = w / 2, foot = h - Math.Max(2, h / 11), tiers = h > 26 ? 5 : 4;
        var c = new Canvas(w, h);
        for (int y = foot - 2; y < h; y++) { c.Set(mid - 1, y, Hex(0x8A5A34)); c.Set(mid, y, Hex(0x6A4022)); c.Set(mid + 1, y, Hex(0x3A2114)); }
        for (int y = 0; y < foot; y++)
        {
            float t = (y + 1f) / foot, tier = t * tiers % 1;
            float half = (0.12f + 0.88f * t) * (w / 2f) * (0.62f + 0.38f * tier);
            for (int x = 0; x < w; x++)
            {
                float dx = x - mid, edge = half + (H(x, y / 2, seed) - 0.5f) * 1.8f;
                if (MathF.Abs(dx) > edge) continue;
                float tone = 0.60f - dx / (half + 1) * 0.24f - tier * 0.30f + (H(x, y, seed) - 0.5f) * 0.2f;
                c.Set(x, y, season == 3 && tier < 0.42f && H(x, y / 2, seed + 3) < 0.75f ? Of(Snow, 0.85f - dx / (half + 1) * 0.3f) : Of(Needles, tone));
            }
        }
        return c;
    }

    static Canvas Willow(int h, int season, int seed)
    {
        int w = (int)(h * 1.05f) | 1, mid = w / 2;
        var c = new Canvas(w, h);
        for (int y = (int)(h * 0.4f); y < h; y++) for (int x = mid - 1; x <= mid + 1; x++) c.Set(x + (y < h * 0.7f ? 1 : 0), y, Of(Bark, 0.75f - (x - mid + 1) * 0.3f));
        var ramp = season switch { 0 => Spring, 2 => Yellow, 3 => new uint[] { 0x4A3A26, 0x6E5638, 0x8E7450, 0xAA9068, 0xC8B088 }, _ => Summer };
        for (int x = 0; x < w; x++)
        {
            float u = (x - mid) / (w / 2f), top = h * (0.06f + 0.30f * u * u), low = h * (0.62f + 0.28f * H(x / 2, 1, seed));
            if (season == 3 && x % 2 == 1) continue;
            for (int y = (int)top; y < low; y++)
            {
                if (y > h * 0.45f && H(x, 7, seed) < 0.28f) break;
                c.Set(x, y, Of(ramp, 0.82f - (y - top) / h * 0.55f - u * 0.2f + (H(x, y / 3, seed) - 0.5f) * 0.4f));
            }
        }
        return c;
    }

    // ───────────────────────── Small green things ─────────────────────────

    static Canvas Grass(int w, int h, int season, int seed, uint[]? ramp = null)
    {
        var c = new Canvas(w, h);
        ramp ??= season == 3 ? Straw : Leaves(season == 2 ? 1 : season);
        for (int x = 0; x < w; x += 1)
        {
            int tall = 2 + (int)(H(x, 0, seed) * (h - 2) * (0.5f + 0.5f * MathF.Sin((x + 0.5f) / w * MathF.PI))), lean = (int)((H(x, 1, seed) - 0.5f) * 3);
            for (int y = 0; y < tall; y++) c.Set(x + lean * y / Math.Max(1, tall), h - 1 - y, Of(ramp, 0.3f + 0.6f * y / tall));
        }
        return c;
    }

    /// <summary>Reeds, some with their brown heads on.</summary>
    static Canvas Reeds(int w, int h, int season, int seed)
    {
        var c = new Canvas(w, h);
        var ramp = season is 2 or 3 ? Straw : Summer;
        for (int i = 0; i < w / 2; i++)
        {
            int x = i * 2 + (int)(H(i, 0, seed) * 2), tall = (int)(h * (0.5f + 0.48f * H(i, 1, seed))), lean = (int)((H(i, 2, seed) - 0.5f) * 4);
            for (int y = 0; y < tall; y++) c.Set(x + lean * y / tall, h - 1 - y, Of(ramp, 0.25f + 0.6f * y / tall));
            if (H(i, 3, seed) > 0.55f) continue;
            int top = h - tall, hx = x + lean;
            for (int y = Math.Max(1, top); y < top + 5; y++) { c.Set(hx, y, Hex(0x8A4E24)); c.Set(hx + 1, y, Hex(0x5A2E14)); }
            c.Set(hx, Math.Max(0, top - 1), Hex(0xC8A05A));
        }
        return c;
    }

    enum Bloom { Tulip, Poppy, Corn, Daisy, Sun, Lavender, Aster, Snowdrop, Seed }

    static void Flower(Canvas c, int x, int foot, int h, Bloom kind, uint petal, bool snow)
    {
        var stem = Hex(kind == Bloom.Seed ? 0x8A6A3Au : 0x3C8436u);
        c.VLine(x, foot - h + 1, foot, stem);
        int top = foot - h;
        void P(int dx, int dy, uint col) => c.Set(x + dx, top + dy, Hex(col));
        uint dark = Shade(petal, 0.72f), light = Shade(petal, 1.25f);
        if (h > 6 && kind != Bloom.Seed) { c.Set(x - 1, foot - 2, Hex(0x64A945)); c.Set(x + 1, foot - 3, Hex(0x26602E)); }
        switch (kind)
        {
            case Bloom.Tulip:
                P(-1, -2, light); P(1, -2, dark); P(-1, -1, light); P(0, -1, petal); P(1, -1, dark); P(-1, 0, petal); P(0, 0, petal); P(1, 0, dark); P(0, -2, petal);
                break;
            case Bloom.Poppy:
                P(-1, -1, light); P(0, -1, petal); P(1, -1, petal); P(-2, 0, petal); P(-1, 0, petal); P(0, 0, 0x2A1414); P(1, 0, dark); P(2, 0, dark); P(-1, 1, dark); P(0, 1, dark); P(1, 1, dark);
                break;
            case Bloom.Corn or Bloom.Aster:
                P(-1, -1, light); P(1, -1, petal); P(0, 0, kind == Bloom.Aster ? 0xFFD24Au : light); P(-1, 1, petal); P(1, 1, dark); P(0, -1, petal); P(-1, 0, petal); P(1, 0, petal); P(0, 1, dark); P(0, -2, light); P(-2, 0, light); P(2, 0, dark);
                break;
            case Bloom.Daisy:
                P(0, -1, 0xFFFFFF); P(-1, 0, 0xFFFFFF); P(1, 0, 0xE4E4F0); P(0, 1, 0xD4D4E4); P(0, 0, 0xFFC93A);
                break;
            case Bloom.Sun:
                for (int a = 0; a < 12; a++) c.Set(x + (int)MathF.Round(MathF.Cos(a * MathF.Tau / 12) * 3), top + (int)MathF.Round(MathF.Sin(a * MathF.Tau / 12) * 3), Hex(a % 2 == 0 ? 0xFFC72Eu : 0xF2A01Eu));
                c.Ball(x, top, 2.2f, 2.2f, Hex(0x9A5A24), Hex(0x6E3A16), Hex(0x3E1E0C));
                break;
            case Bloom.Lavender:
                for (int y = 0; y < Math.Min(6, h - 1); y++) { P(0, y - 1, y % 2 == 0 ? light : petal); P(y % 2 == 0 ? -1 : 1, y, petal); }
                break;
            case Bloom.Snowdrop:
                P(1, 0, 0x4C9A3E); P(1, 1, 0xFFFFFF); P(0, 2, 0xE8F1F8); P(1, 2, 0xFFFFFF); P(2, 2, 0xC2D4E6);
                break;
            case Bloom.Seed:
                P(-1, 0, 0x8A6A3A); P(0, 0, 0x6A4A24); P(1, 0, 0x5A3A1C); P(0, -1, snow ? 0xFFFFFFu : 0x8A6A3Au); P(-1, -1, snow ? 0xE8F1F8u : 0xA8844Eu); P(1, -1, snow ? 0xC2D4E6u : 0x6A4A24u);
                break;
        }
    }

    static uint Shade(uint rgb, float f)
    {
        var c = Hex(rgb).Mul(f);
        return (uint)(c.R << 16 | c.G << 8 | c.B);
    }

    static readonly uint[] Bright = { 0xE8402E, 0xF7B32B, 0xF078A8, 0x8C5AD0, 0xF4F0F8, 0x4C78D8, 0xFF7A3A };

    /// <summary>A bed of flowers in the colours of the season: tulips, then poppies and cornflowers, then asters, and what stands up through the snow.</summary>
    static Canvas Bed(int w, int h, int season, int seed, Bloom? only = null)
    {
        var c = new Canvas(w, h);
        c.Blit(Grass(w, Math.Max(4, h / 2), season, seed + 9), 0, h - Math.Max(4, h / 2));
        int n = Math.Max(2, w / 4);
        for (int i = 0; i < n; i++)
        {
            int x = Math.Clamp((int)((i + 0.5f) * w / n + (H(i, 0, seed) - 0.5f) * 2), 2, w - 3);
            float roll = H(i, 1, seed);
            var kind = only ?? season switch
            {
                0 => roll < 0.55f ? Bloom.Tulip : Bloom.Daisy,
                1 => roll < 0.4f ? Bloom.Poppy : roll < 0.7f ? Bloom.Corn : Bloom.Daisy,
                2 => roll < 0.75f ? Bloom.Aster : Bloom.Seed,
                _ => roll < 0.5f ? Bloom.Snowdrop : Bloom.Seed,
            };
            if (season == 3 && kind is not (Bloom.Snowdrop or Bloom.Seed)) kind = Bloom.Seed;
            uint petal = kind switch
            {
                Bloom.Poppy => 0xE23C2A, Bloom.Corn => 0x5A80E8, Bloom.Lavender => 0x9A70D8, Bloom.Aster => new[] { 0xA064D0u, 0xE070A8u, 0xF08A3Au }[(int)(H(i, 2, seed) * 3)],
                _ => Bright[(int)(H(i, 2, seed) * 4)],
            };
            int head = kind == Bloom.Sun ? 5 : 3;
            Flower(c, x, h - 1, Math.Clamp((int)(h * (0.45f + 0.55f * H(i, 3, seed))), 3, h - head), kind, petal, season == 3);
        }
        return c;
    }

    static Canvas Toadstool(int h, uint cap)
    {
        var c = new Canvas(h + 1 | 1, h);
        int mid = c.W / 2;
        for (int y = h / 2; y < h; y++) { c.Set(mid - 1, y, Hex(0xF6EBD2)); c.Set(mid, y, Hex(0xE0CCA8)); c.Set(mid + 1, y, Hex(0xB89C78)); }
        for (int y = 0; y <= h / 2; y++)
        {
            float half = c.W / 2f * MathF.Sqrt(1 - MathF.Pow(1 - (y + 0.5f) / (h / 2f + 1), 2));
            for (int x = 0; x < c.W; x++) if (MathF.Abs(x - mid) <= half) c.Set(x, y, Hex(Shade(cap, x < mid - half * 0.3f ? 1.2f : x > mid + half * 0.4f ? 0.7f : 1)));
        }
        c.Set(mid - 1, 1, Hex(0xFFFFFF)); c.Set(mid + 2, h / 4 + 1, Hex(0xFFFFFF)); c.Set(mid - 3, h / 2 - 1, Hex(0xFFFFFF));
        return c;
    }

    // ───────────────────────── Stone and water ─────────────────────────

    static Canvas Peak(int w, int h, int season, int seed)
    {
        var c = new Canvas(w, h);
        float top = w * (0.42f + 0.16f * H(1, 1, seed));
        int snow = (int)(h * (season == 3 ? 0.72f : season == 1 ? 0.24f : 0.38f));
        for (int x = 0; x < w; x++)
        {
            float u = x < top ? x / top : (w - x) / (w - top);
            float ridge = h * (1 - MathF.Pow(u, 0.92f)) + (H(x / 2, 3, seed) - 0.5f) * 3;
            // (Where its shaded side begins: a crooked line down from the top.)
            for (int y = Math.Max(0, (int)ridge); y < h; y++)
            {
                float split = top + (y - 0f) * 0.12f + (Noise.Smooth(y * 0.3f, 2, seed) - 0.5f) * 9;
                bool sun = x < split;
                float low = snow + (Noise.Smooth(x * 0.45f, 5, seed) - 0.5f) * h * 0.34f;
                if (y < low) c.Set(x, y, sun ? Hex(0xFFFFFF) : Hex(0xA9BEDA));
                else
                {
                    float tone = (sun ? 0.62f : 0.26f) + (Noise.Smooth(x * 0.5f, y * 0.35f, seed + 4) - 0.5f) * 0.5f;
                    c.Set(x, y, y > h * 0.84f && season != 3 ? Of(Leaves(season == 2 ? 1 : season), sun ? 0.5f : 0.2f) : Of(new uint[] { 0x39415A, 0x57617C, 0x7C869C, 0xA7AEB8, 0xD0D2CE }, tone));
                }
            }
        }
        return c;
    }

    static Canvas Rock(int w, int h, int seed, bool crystal)
    {
        var c = new Canvas(w, h);
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w * 2 - 1, top = h * (1 - MathF.Pow(1 - MathF.Pow(MathF.Abs(u), 2.4f), 0.6f) * (0.82f + 0.18f * H(x / 3, 1, seed)));
            for (int y = (int)top; y < h; y++)
                c.Set(x, y, Of(Stone, 0.78f - (y - top) / h * 0.5f - u * 0.2f + (Noise.Smooth(x * 0.5f, y * 0.5f, seed) - 0.5f) * 0.45f));
        }
        if (!crystal) return c;
        foreach (var (at, tall, tint) in new[] { (0.3f, 0.95f, 0x7FD8F0u), (0.55f, 0.7f, 0xB78CF0u), (0.75f, 0.5f, 0x7FD8F0u) })
        {
            int x = (int)(w * at), t = (int)(h * tall);
            for (int y = h - t; y < h - h / 5; y++)
            {
                int half = Math.Min(2, y - (h - t));
                for (int d = -half; d <= half; d++) c.Set(x + d, y, Hex(d < 0 ? Shade(tint, 1.3f) : d == 0 ? 0xFFFFFFu : Shade(tint, d == half ? 0.6f : 0.85f)));
            }
        }
        return c;
    }

    /// <summary>A quarry cart with a load of ore on its rail.</summary>
    static Canvas OreCart()
    {
        var c = new Canvas(23, 17);
        for (int i = 0; i < 6; i++) c.Ball(4 + i * 3, 4 - (i % 3 == 1 ? 1 : 0), 2.6f, 2.4f, Hex(i % 2 == 0 ? 0xF0A860u : 0xC4C8CCu), Hex(i % 2 == 0 ? 0xC06A32u : 0x82858Au), Hex(i % 2 == 0 ? 0x6E3216u : 0x44484Eu));
        for (int y = 5; y < 13; y++)
        {
            int inset = (y - 5) / 3;
            for (int x = 1 + inset; x < 22 - inset; x++) c.Set(x, y, Hex(y == 5 ? 0xB8BCC0u : x < 3 + inset ? 0xB48250u : x > 18 - inset ? 0x4A2C18u : (x + 2) % 5 == 0 ? 0x5E3820u : 0x8A5A34u));
        }
        foreach (int x in new[] { 6, 16 }) { c.Ball(x, 14, 2.4f, 2.4f, Hex(0xB0B2B0), Hex(0x575A60), Hex(0x2A2C32)); c.Set(x, 14, Hex(0xDCDCD4)); }
        return c;
    }

    static Canvas Lily(int w, bool flower)
    {
        var c = new Canvas(w, 6);
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w * 2 - 1;
            if (MathF.Abs(u) < 0.95f) { c.Set(x, 4, Hex(x < w / 2 ? 0x7CC352u : 0x4C9A3Eu)); if (MathF.Abs(u) < 0.7f) c.Set(x, 3, Hex(0x9CCE62)); c.Set(x, 5, Hex(0x26602E)); }
        }
        if (!flower) return c;
        int m = w / 2;
        foreach (var (dx, y, col) in new[] { (-2, 2, 0xFBC6D4u), (2, 2, 0xEE9AB4u), (-1, 1, 0xFFEAF0u), (0, 1, 0xFFFFFFu), (1, 1, 0xFBC6D4u), (0, 0, 0xFFEAF0u), (-1, 2, 0xFBC6D4u), (0, 2, 0xFFD24Au), (1, 2, 0xEE9AB4u), (-1, 3, 0xEE9AB4u), (0, 3, 0xCC6A8Eu), (1, 3, 0xCC6A8Eu) }) c.Set(m + dx, y, Hex(col));
        return c;
    }

    /// <summary>A little boat pulled up in the reeds.</summary>
    static Canvas Boat()
    {
        var c = new Canvas(25, 17);
        for (int y = 9; y < 17; y++)
        {
            int inset = (y - 9) * (y - 9) / 9;
            for (int x = inset; x < 25 - inset; x++) c.Set(x, y, Hex(y == 9 ? 0xE0B070u : y % 3 == 0 ? 0x5E3820u : x < 6 ? 0xB48250u : x > 18 ? 0x6A4022u : 0x8A5A34u));
        }
        c.Line(8, 9, 19, 0, Hex(0xC89A5C));
        c.Line(18, 1, 20, 0, Hex(0xE8C890), 2);
        return c;
    }

    // ───────────────────────── Houses ─────────────────────────

    static void Window(Canvas c, int x, int y, int w, int h, bool lit, uint frame)
    {
        c.Rect(x - 1, y - 1, w + 2, h + 2, Hex(frame));
        for (int py = 0; py < h; py++) for (int px = 0; px < w; px++) c.Set(x + px, y + py, Hex(lit ? py == 0 ? LitUp : py == h - 1 ? LitLow : Lit : px + py == 0 ? 0xF0FAFFu : px + py < 3 ? 0xA9D4EAu : 0x6CA0C4u));
        if (w > 2) c.VLine(x + w / 2, y, y + h - 1, Hex(frame));
    }

    readonly record struct Style(uint[] Wall, uint[] Roof, uint Frame, uint Door);

    static Style StyleOf(int region, int variant) => region switch
    {
        0 => new(new uint[] { 0x9C8A6C, 0xC8B894, 0xEADDBC, 0xFBF3DC }, variant == 0 ? new uint[] { 0x5E1E18, 0x8E3226, 0xBE4E36, 0xE27A54 } : new uint[] { 0x3A2430, 0x5A3A48, 0x7E5462, 0xA67A84 }, 0x6A4022, 0x3E7A46),
        1 => new(new uint[] { 0xA8AEB8, 0xD0D6DC, 0xF0F2F0, 0xFFFFFF }, Straw, 0x3A78C0, 0x3A78C0),
        2 => new(new uint[] { 0x4A2A16, 0x74462A, 0x9C683E, 0xC08C58 }, variant == 0 ? new uint[] { 0x2E2A2E, 0x4C444A, 0x6E626A, 0x948890 } : new uint[] { 0x3E2616, 0x5E3C22, 0x846038, 0xA88452 }, 0xF0E4C8, 0x8E3226),
        3 => new(variant == 0 ? new uint[] { 0x5A2018, 0x863426, 0xB04E38, 0xCE7454 } : new uint[] { 0x2E4A44, 0x46706A, 0x6A9A90, 0x9CC4B6 }, new uint[] { 0x3A2430, 0x5A3A48, 0x7E5462, 0xA67A84 }, 0xF6F0E0, 0x1E4A3E),
        4 => new(variant == 0 ? new uint[] { 0x5A1614, 0x86241E, 0xB23A2C, 0xD05A42 } : new uint[] { 0x9A6A1C, 0xC8922E, 0xEAB84C, 0xFADA84 }, new uint[] { 0x24282E, 0x3C434A, 0x5C656C, 0x868F94 }, 0xF8F6F0, 0xF0E4C8),
        5 => new(new uint[] { 0x4E2E18, 0x7C4E2C, 0xA87242, 0xCC985E }, new uint[] { 0x4A3222, 0x6E4C32, 0x946C48, 0xBA9266 }, 0xF6EEDC, 0x5E3820),
        6 => new(variant == 0 ? new uint[] { 0xA0602C, 0xD0904A, 0xF0BC74, 0xFFDDA4 } : new uint[] { 0xA8605A, 0xD48E7E, 0xF2B8A2, 0xFFDCCC }, new uint[] { 0x7A3018, 0xAA4C26, 0xD87A40, 0xF4A868 }, 0x3E7A5A, 0x2E6048),
        _ => new(new uint[] { 0x6A4022, 0x8A5A34, 0xB48250, 0xD8AC74 }, new uint[] { 0x1E4A2A, 0x2F6E3A, 0x4C9450, 0x7CB870 }, 0xE8D4A8, 0x5E3820),
    };

    /// <summary>A house of the region, with its gable to us or its roof.</summary>
    static (Canvas Picture, Point Smoke) House(int region, int variant, bool lit, int seed)
    {
        var s = StyleOf(region, variant);
        if (region == 3) return Canal(s, lit, seed);
        bool gable = region switch { 0 => variant == 0, 2 => true, 5 => true, 6 => false, _ => variant == 1 };
        int w = gable ? 19 : 24, wall = region == 5 ? 12 : 10, eave = region is 5 ? 4 : 2;
        int up = region switch { 0 => gable ? 14 : 11, 1 => 11, 2 => 16, 5 => 8, 6 => 6, _ => 10 };
        int W = w + eave * 2, h = wall + up + 3, x0 = eave, y0 = h - wall;
        var c = new Canvas(W, h);
        // The chimney first: the roof goes in front of it.
        int cx = x0 + (gable ? w - 5 : w - 7), ctop = Math.Max(0, 3 + (gable ? up / 2 - 4 : -1));
        for (int y = ctop; y < y0; y++) for (int x = cx; x < cx + 3; x++) c.Set(x, y, Hex(y == ctop ? 0xD8C8B0u : x == cx ? 0xB0705Au : x == cx + 1 ? 0x8E4E3Eu : 0x5E2E26u));
        for (int y = y0; y < h; y++)
            for (int x = x0; x < x0 + w; x++)
                c.Set(x, y, WallAt(x - x0, y - y0));
        Color WallAt(int x, int y)
        {
            float tone = 0.74f - x / (float)w * 0.42f - (y < 2 ? 0.22f : 0) + (H(x, y, seed) - 0.5f) * 0.12f;
            // Logs, boards, or plaster.
            if (region is 2 or -1 && y % 3 == 2) tone -= 0.3f;
            if (region == 4 && x % 3 == 2) tone -= 0.2f;
            if (region == 5 && y >= 7) return Of(new uint[] { 0xB0AAA0, 0xD8D2C6, 0xF4F0E6 }, tone);
            if (region == 5 && y % 3 == 2) tone -= 0.25f;
            return Of(s.Wall, tone);
        }
        if (gable)
        {
            int mid = x0 + w / 2;
            for (int y = 0; y <= up; y++)
            {
                float half = (w / 2f + eave) * (y + 0.6f) / up;
                for (int x = (int)MathF.Ceiling(mid - half); x <= mid + half; x++)
                {
                    if (x < 0 || x >= W) continue;
                    float inside = half - MathF.Abs(x - mid);
                    int py = 3 + y;
                    if (inside < (region == 5 ? 4.6f : 2.8f)) c.Set(x, py, Of(s.Roof, (x < mid ? 0.82f : 0.36f) - (inside > 1.6f ? 0.24f : 0) + (H(x, y, seed) - 0.5f) * 0.1f));
                    else c.Set(x, py, WallAt(x - x0, y + 20));
                }
            }
            if (region == 0) Timber(mid);
            if (region != 5) Window(c, mid - 1, 3 + up - (region == 2 ? 6 : 5), 3, 3, lit && H(5, 5, seed) < 0.6f, s.Frame);
        }
        else
        {
            for (int y = 0; y <= up; y++)
            {
                float inset = region == 1 ? 7 * MathF.Pow(1 - (y + 0.5f) / up, 2) : 4.5f * (1 - (y + 0.5f) / up);
                for (int x = 0; x < W; x++)
                {
                    if (x < inset - 0.5f || x > W - 0.5f - inset) continue;
                    float tone = 0.9f - y / (float)up * 0.42f - x / (float)W * 0.24f;
                    tone += region == 1 ? (H(x, y / 3, seed) - 0.5f) * 0.4f : (y % 3 == 2 ? -0.22f : 0) + (H((x + y / 3 * 2) / 3, y / 3, seed) - 0.5f) * 0.24f;
                    c.Set(x, 3 + y, Of(s.Roof, tone));
                }
            }
            c.HLine(1, W - 2, 3 + up, Of(s.Roof, 0.05f));
            if (region == 0) for (int x = x0; x < x0 + w; x += 6) c.VLine(x, y0, h - 1, Hex(s.Frame));
        }
        void Timber(int mid)
        {
            var wood = Hex(s.Frame);
            c.HLine(x0, x0 + w - 1, y0 - 1, wood);
            c.HLine(x0, x0 + w - 1, y0 + 4, wood);
            c.VLine(x0, y0, h - 1, wood);
            c.VLine(x0 + w - 1, y0, h - 1, wood);
            c.Line(x0 + 1, h - 2, x0 + 5, y0 + 5, wood);
            c.Line(x0 + w - 2, h - 2, x0 + w - 6, y0 + 5, wood);
        }
        // A door and what's beside it.
        int dx = gable ? x0 + w / 2 - 2 : x0 + (variant == 0 ? 4 : w - 9), dh = region == 5 ? 5 : 7;
        for (int y = h - dh; y < h; y++) for (int x = dx; x < dx + 4; x++) c.Set(x, y, Hex(Shade(s.Door, x == dx ? 1.25f : x == dx + 3 ? 0.7f : 1)));
        if (region == 6) c.HLine(dx + 1, dx + 2, h - dh - 1, Hex(s.Door));
        c.Set(dx + 3, h - 3, Hex(0xF0C860));
        int wy = h - 7;
        if (gable) { Window(c, x0 + 2, wy, 3, 3, lit, s.Frame); Window(c, x0 + w - 5, wy, 3, 3, lit, s.Frame); }
        else
        {
            int left = variant == 0 ? dx + 7 : x0 + 2;
            Window(c, left, wy, 3, 3, lit, s.Frame);
            Window(c, left + 7, wy, 3, 3, lit && H(6, 6, seed) < 0.7f, s.Frame);
        }
        if (region == 5)
        {
            // The balcony, with geraniums on it.
            c.HLine(x0 - 1, x0 + w, y0 + 4, Hex(0x5E3820));
            for (int x = x0 - 1; x <= x0 + w; x++) { if (x % 2 == 0) c.Set(x, y0 + 3, Hex(0x8A5A34)); c.Set(x, y0 + 2, Hex(H(x, 1, seed) < 0.55f ? 0xE8402Eu : 0x4C9A3Eu)); }
            Window(c, x0 + w / 2 - 1, y0 - 3, 3, 3, lit, s.Frame);
        }
        if (region is 0 or 6) { c.HLine(x0 + 1, x0 + 5, wy + 4, Hex(0xE8402E)); c.Set(x0 + 2, wy + 4, Hex(0x4C9A3E)); c.Set(x0 + 4, wy + 4, Hex(0xFFC6D0)); }
        return (c, new Point(cx + 1, ctop));
    }

    /// <summary>Tall, narrow and with steps up to the top.</summary>
    static (Canvas, Point) Canal(Style s, bool lit, int seed)
    {
        var c = new Canvas(15, 31);
        for (int y = 0; y < 31; y++)
        {
            int half = y < 10 ? 1 + y / 2 : 7;
            if (y < 10 && y % 2 == 1) half--;
            half = Math.Min(7, half + (y < 10 ? 1 : 0));
            for (int x = 7 - half; x <= 7 + half; x++)
            {
                bool cap = y < 11 && (!c.Has(x, y - 1));
                float tone = 0.72f - x / 15f * 0.4f - ((y % 3 == 2) ? 0.1f : 0) + (H(x, y, seed) - 0.5f) * 0.16f;
                c.Set(x, y, cap ? Hex(s.Frame) : Of(s.Wall, tone));
            }
        }
        Window(c, 6, 7, 3, 3, lit && H(1, 1, seed) < 0.6f, s.Frame);
        Window(c, 3, 14, 3, 4, lit, s.Frame);
        Window(c, 9, 14, 3, 4, lit && H(2, 1, seed) < 0.7f, s.Frame);
        Window(c, 9, 23, 3, 4, lit, s.Frame);
        for (int y = 23; y < 31; y++) for (int x = 3; x < 7; x++) c.Set(x, y, Hex(Shade(s.Door, x == 3 ? 1.5f : x == 6 ? 0.8f : 1.1f)));
        c.HLine(3, 6, 22, Hex(s.Frame));
        c.Set(6, 27, Hex(0xF0C860));
        return (c, new Point(-1, -1));
    }

    /// <summary>What a village of that country is known by from afar.</summary>
    static Canvas Landmark(int region, bool lit, int season, int seed)
    {
        switch (region)
        {
            case 0 or 4 or 2:
            {
                // A church: white with a slate spire, or dark wood in tiers.
                bool wood = region != 0;
                var wall = wood ? StyleOf(2, 1).Wall : StyleOf(1, 0).Wall;
                var roof = region == 0 ? new uint[] { 0x2A3444, 0x44546A, 0x687C90, 0x98AABA } : new uint[] { 0x2E2A2E, 0x4C444A, 0x6E626A, 0x948890 };
                var c = new Canvas(17, 42);
                for (int y = 0; y < 18; y++)
                {
                    float half = region == 0 ? 0.4f + y * 0.30f : y % 9 / 9f * 3.4f + (y < 9 ? 0.4f : 2.8f);
                    for (int x = 0; x < 17; x++) if (MathF.Abs(x - 8) <= half) c.Set(x, y, Of(roof, x < 8 ? 0.8f : x == 8 ? 0.6f : 0.25f));
                }
                for (int y = 18; y < 42; y++) for (int x = 3; x < 14; x++) c.Set(x, y, Of(wall, 0.8f - (x - 3) / 11f * 0.5f - (y == 18 ? 0.3f : 0) - (wood && y % 3 == 2 ? 0.25f : 0)));
                Window(c, 7, 22, 3, 4, lit, wood ? 0xF0E4C8u : 0x8A7A62u);
                c.Rect(6, 34, 5, 8, Hex(0x5E3820)); c.VLine(8, 34, 41, Hex(0x3A2114)); c.HLine(7, 9, 33, Hex(0x5E3820));
                if (region == 0) { c.Ball(8, 30, 1.8f, 1.8f, Hex(0xFFF8E6), Hex(0xF0E4C8), Hex(0xC8B894)); c.Set(8, 30, Hex(0x2A1712)); c.Set(8, 29, Hex(0x2A1712)); c.Set(9, 30, Hex(0x2A1712)); }
                return c;
            }
            case 3:
            {
                // The mill.
                var c = new Canvas(35, 41);
                for (int y = 14; y < 41; y++)
                {
                    float half = 4.2f + (y - 14) * 0.15f;
                    for (int x = 0; x < 35; x++) if (MathF.Abs(x - 17) <= half) c.Set(x, y, y < 18 ? Of(StyleOf(3, 0).Roof, x < 17 ? 0.7f : 0.3f) : Of(StyleOf(3, 0).Wall, 0.78f - (x - 17 + half) / (half * 2) * 0.55f - (y % 3 == 2 ? 0.08f : 0)));
                }
                for (int x = 12; x < 23; x++) c.Set(x, 13, x is > 13 and < 21 ? Of(StyleOf(3, 0).Roof, 0.7f) : default);
                c.HLine(9, 25, 29, Hex(0xF6F0E0)); c.HLine(9, 25, 30, Hex(0x8A7A62));
                Window(c, 16, 22, 3, 3, lit, 0xF6F0E0);
                c.Rect(15, 34, 5, 7, Hex(0x1E4A3E)); c.VLine(15, 34, 40, Hex(0x3E7A66));
                for (int k = 0; k < 4; k++)
                {
                    float a = 0.55f + k * MathF.PI / 2;
                    float ax = MathF.Cos(a), ay = MathF.Sin(a);
                    for (float t = 2; t < 16.5f; t += 0.5f)
                        for (int side = 0; side <= (t > 4 ? 4 : 0); side++)
                        {
                            int px = (int)MathF.Round(17 + ax * t - ay * side), py = (int)MathF.Round(16 + ay * t + ax * side);
                            c.Set(px, py, side == 0 ? Hex(0x5E3820) : (int)t % 4 == 0 || side == 4 ? Hex(0xC8A878) : Hex(0xFFF6DC));
                        }
                }
                c.Ball(17, 16, 1.6f, 1.6f, Hex(0xB48250), Hex(0x8A5A34), Hex(0x3A2114));
                return c;
            }
            case 1:
            {
                // The well with its long crane, and sunflowers by it.
                var c = new Canvas(27, 35);
                c.Line(9, 34, 9, 12, Hex(0x8A5A34), 2);
                c.Line(1, 20, 23, 5, Hex(0xB48250), 2);
                c.VLine(23, 6, 22, Hex(0xE0CCA8));
                c.Rect(1, 20, 3, 4, Hex(0x82858A));
                c.Rect(21, 22, 5, 4, Hex(0x8A5A34)); c.HLine(21, 25, 22, Hex(0xC4C8CC));
                for (int y = 28; y < 35; y++) for (int x = 17; x < 27; x++) c.Set(x, y, Of(StyleOf(2, 0).Wall, 0.85f - (x - 17) / 10f * 0.5f - (y % 3 == 0 ? 0.3f : 0)));
                return c;
            }
            case 5:
                return Peak(40, 38, Math.Max(season, 0), seed);
            case 6:
            {
                // A bell tower the colour of sand.
                var c = new Canvas(13, 42);
                var wall = StyleOf(6, 0).Wall;
                for (int y = 0; y < 6; y++) for (int x = 6 - y; x <= 6 + y; x++) c.Set(x, y, Of(StyleOf(6, 0).Roof, x < 6 ? 0.8f : 0.35f));
                for (int y = 6; y < 42; y++) for (int x = 2; x < 11; x++) c.Set(x, y, Of(wall, 0.82f - (x - 2) / 9f * 0.5f - (y is 6 or 17 ? 0.3f : 0) + (H(x, y / 2, seed) - 0.5f) * 0.12f));
                for (int y = 9; y < 16; y++) for (int x = 5; x < 8; x++) c.Set(x, y, Hex(0x3A2430));
                c.Rect(5, 11, 3, 3, Hex(0xE8B83E)); c.Set(6, 14, Hex(0xA8701E)); c.HLine(5, 7, 8, Of(wall, 0.2f));
                Window(c, 5, 23, 3, 3, lit, 0x3E7A5A);
                return c;
            }
            default: return Broad(34, season == 3 ? null : Leaves(season), seed);
        }
    }

    static Canvas Cypress(int h, int seed)
    {
        int w = Math.Max(5, h / 5) | 1;
        var c = new Canvas(w, h);
        for (int y = 0; y < h - 2; y++)
        {
            float t = y / (float)h, half = w / 2f * MathF.Pow(MathF.Sin(MathF.Min(1, t * 1.25f + 0.06f) * MathF.PI * 0.62f), 0.8f);
            for (int x = 0; x < w; x++) if (MathF.Abs(x - w / 2) <= half) c.Set(x, y, Of(Needles, 0.66f - (x - w / 2f) / w * 0.7f + (H(x, y, seed) - 0.5f) * 0.3f));
        }
        c.VLine(w / 2, h - 2, h - 1, Hex(0x5E3820));
        return c;
    }

    /// <summary>The farm's cabin.</summary>
    static (Canvas Picture, Point Smoke) Cabin(bool lit)
    {
        var c = new Canvas(38, 32);
        var roof = StyleOf(-1, 0).Roof;
        for (int y = 2; y < 14; y++) for (int x = 27; x < 31; x++) c.Set(x, y, Hex(y == 2 ? 0xDCDCD4u : (x + y / 2 * 2) % 3 == 0 ? 0x575A60u : x < 29 ? 0xB0B2B0u : 0x82858Au));
        for (int y = 19; y < 32; y++) for (int x = 4; x < 34; x++) c.Set(x, y, Of(Bark, 0.92f - (x - 4) / 30f * 0.45f - (y % 3 == 0 ? 0.32f : 0) - (y < 21 ? 0.2f : 0)));
        for (int y = 5; y < 20; y++)
        {
            float inset = (20 - y) * 0.42f;
            for (int x = 0; x < 38; x++)
                if (x >= inset && x <= 37 - inset) c.Set(x, y, Of(roof, 0.95f - (y - 5) / 15f * 0.42f - x / 38f * 0.25f - (y % 3 == 1 ? 0.2f : 0) + (H((x + y / 3 * 2) / 3, y / 3, 3) - 0.5f) * 0.22f));
        }
        Window(c, 8, 23, 4, 4, lit, 0xE8D4A8);
        Window(c, 26, 23, 4, 4, lit, 0xE8D4A8);
        for (int y = 22; y < 32; y++) for (int x = 16; x < 22; x++) c.Set(x, y, Hex(x == 16 ? 0xC08050u : x == 21 ? 0x5E2E1Au : 0x96542Eu));
        c.Set(20, 27, Hex(0xF0C860));
        c.HLine(14, 23, 21, Hex(0xE8D4A8));
        return (c, new Point(28, 2));
    }

    /// <summary>Baba Yaga's hut on its chicken legs.</summary>
    static (Canvas Picture, Point Smoke) Hut(bool lit)
    {
        var c = new Canvas(31, 40);
        c.Rect(21, 3, 3, 10, Hex(0x5A5662)); c.HLine(20, 24, 3, Hex(0x8A8694));
        for (int y = 0; y < 17; y++)
        {
            float half = 1 + y * 0.86f, lean = (16 - y) * 0.22f;
            for (int x = 0; x < 31; x++)
                if (MathF.Abs(x - 15 + lean) <= half) c.Set(x, y + 2, Of(new uint[] { 0x2A2436, 0x443A56, 0x645678, 0x8E7EA0 }, (x < 15 - lean ? 0.78f : 0.4f) - (y % 3 == 2 ? 0.2f : 0) + (H(x / 2, y / 3, 6) - 0.5f) * 0.3f));
        }
        for (int y = 19; y < 30; y++) for (int x = 4; x < 27; x++) c.Set(x, y, Of(new uint[] { 0x2E2018, 0x4C3626, 0x6E5238, 0x8E7050 }, 0.8f - (x - 4) / 23f * 0.45f - (y % 3 == 1 ? 0.25f : 0)));
        Window(c, 7, 22, 4, 4, true, 0x2E2018);
        Window(c, 14, 8, 3, 3, lit, 0x2E2018);
        c.Rect(17, 22, 5, 8, Hex(0x3A2A4A)); c.VLine(17, 22, 29, Hex(0x5E4678)); c.Set(20, 26, Hex(0xF0C860));
        foreach (int x in new[] { 9, 20 })
        {
            var leg = Hex(0xE0A040);
            c.VLine(x, 30, 37, leg); c.VLine(x + 1, 30, 37, Hex(0x9A6420));
            c.Line(x - 3, 39, x, 37, leg); c.Line(x + 4, 39, x + 1, 37, Hex(0x9A6420)); c.VLine(x, 37, 39, leg);
        }
        return (c, new Point(22, 3));
    }

    /// <summary>A scarecrow with a crow on its arm.</summary>
    static Canvas Scarecrow()
    {
        var c = new Canvas(23, 31);
        c.VLine(11, 12, 30, Hex(0x8A5A34)); c.VLine(12, 12, 30, Hex(0x5E3820));
        c.HLine(1, 21, 14, Hex(0x8A5A34));
        for (int y = 12; y < 23; y++) for (int x = 8 - (y > 18 ? 1 : 0); x < 16 + (y > 18 ? 1 : 0); x++) c.Set(x, y, Hex(x < 10 ? 0x6C9AD0u : x > 13 ? 0x2E5486u : 0x4674AAu));
        for (int x = 3; x < 21; x++) for (int y = 13; y < 16; y++) if (x is < 8 or > 15) c.Set(x, y, Hex(y == 13 ? 0x6C9AD0u : 0x2E5486u));
        foreach (int x in new[] { 1, 2, 21, 22 }) { c.Set(x, 13 + x % 2, Hex(0xF0CC70)); c.Set(x, 15, Hex(0xD0A444)); }
        c.Ball(11.5f, 8.5f, 3.6f, 3.4f, Hex(0xFBE6B8), Hex(0xE8C88A), Hex(0xB08A50));
        c.Set(10, 8, Hex(Line)); c.Set(13, 8, Hex(Line)); c.HLine(10, 13, 10, Hex(0x8E3226));
        c.HLine(5, 18, 5, Hex(0xD0A444)); c.HLine(6, 17, 4, Hex(0xF0CC70)); c.Rect(9, 1, 6, 3, Hex(0xD0A444)); c.HLine(9, 14, 3, Hex(0xB8402E));
        c.Rect(18, 10, 4, 3, Hex(0x2A2A3A)); c.Set(17, 10, Hex(0xE8A03A)); c.Set(18, 10, Hex(0xFFFFFF)); c.Set(22, 12, Hex(0x2A2A3A));
        return c;
    }

    /// <summary>A row of what grows on a farm just now.</summary>
    static Canvas Crops(int w, int season, int seed)
    {
        const int h = 13;
        var c = new Canvas(w, h);
        for (int i = 0; i * 7 + 3 < w; i++)
        {
            int x = i * 7 + 3;
            switch (season)
            {
                case 0: // sprouts and turnips
                    c.Ball(x, 11, 2.4f, 2, Hex(0xF6A0C0), Hex(0xD8588A), Hex(0x8E2E58));
                    foreach (int d in new[] { -2, 0, 2 }) c.Line(x, 9, x + d, 4 + Math.Abs(d), Hex(d < 1 ? 0x7CC352u : 0x4C9A3Eu));
                    break;
                case 1: // corn
                    c.VLine(x, 0, 12, Hex(0x4C9A3E)); c.Line(x, 8, x - 3, 4, Hex(0x7CC352)); c.Line(x, 10, x + 3, 6, Hex(0x3C8436));
                    c.Rect(x, 4, 2, 5, Hex(0xF7C83A)); c.Set(x, 4, Hex(0xFFEFA0)); c.Set(x, 0, Hex(0xE8C070));
                    break;
                case 2: // pumpkins
                    c.Ball(x, 10, 3.2f, 2.8f, Hex(0xFFB44E), Hex(0xEE7E22), Hex(0xAE4A12)); c.VLine(x, 8, 12, Hex(0xC05A16)); c.VLine(x, 5, 7, Hex(0x3C8436)); c.Set(x + 1, 5, Hex(0x64A945));
                    break;
                default: // kale in the snow
                    c.Ball(x, 10, 3, 2.6f, Hex(0x9CC8A8), Hex(0x4E8A6E), Hex(0x2A5A48)); c.HLine(x - 2, x + 1, 8, Hex(0xFFFFFF));
                    break;
            }
        }
        return c;
    }

    static Canvas Fence(int w)
    {
        var c = new Canvas(w, 11);
        for (int x = 1; x < w; x += 7) { c.Rect(x, 0, 2, 11, Hex(0xD8AC74)); c.VLine(x + 1, 1, 10, Hex(0x8A5A34)); c.Set(x, 0, Hex(0xF4D8A8)); }
        foreach (int y in new[] { 3, 7 }) for (int x = 0; x < w; x++) if (x % 7 is not (1 or 2)) { c.Set(x, y, Hex(0xC89A5C)); c.Set(x, y + 1, Hex(0x7E5636)); }
        return c;
    }

    // ───────────────────────── The ground it all stands on ─────────────────────────

    /// <summary>A strip of the ground, thick in the middle and drawn out to a point at both ends; its first four rows stick up over the line.</summary>
    static Canvas Ground(int w, Look look)
    {
        const int up = 4;
        var c = new Canvas(w, 14);
        bool wet = look.Land is Land.Lake or Land.Marsh, stone = look.Land is Land.Quarry || Ruin(look.Land);
        var flags = look.Land switch { Land.Castle => Dark, Land.Crypt => Grave, _ => Stone };
        var turf = look.Season == 3 ? Snow : look.Season == 2 ? new uint[] { 0x4A5A20, 0x7A7E2C, 0xA89C3C, 0xD0BC58 } : Leaves(look.Season);
        for (int x = 0; x < w; x++)
        {
            float t = MathF.Abs((x + 0.5f) / w * 2 - 1), thick = 0.8f + 7.2f * MathF.Pow(1 - t, 0.55f) + (Noise.Smooth(x * 0.2f, 1, look.Seed) - 0.5f) * 1.6f;
            for (int y = 0; y < thick; y++)
            {
                Color col;
                if (wet)
                {
                    float wave = MathF.Sin(x * 0.35f + y * 1.9f) + (H(x / 3, y, look.Seed) - 0.5f) * 1.2f;
                    var ramp = look.Land == Land.Marsh ? new uint[] { 0x1E3A34, 0x2F5A4C, 0x4C7E66, 0x86B08C, 0xC8DCB0 } : Water;
                    col = y == 0 ? Of(ramp, 0.75f) : wave > 1.05f ? Of(ramp, 0.9f) : Of(ramp, 0.55f - y * 0.06f);
                    if (look.Season == 3) col = col.Mix(Hex(0xE4F2FA), y == 0 ? 0.85f : 0.45f);
                }
                else if (stone) col = Of(flags, 0.85f - y * 0.1f - ((x + y * 3) % 9 == 0 ? 0.25f : 0) + (H(x / 2, y, look.Seed) - 0.5f) * 0.2f);
                else if (y < 2 || y == 2 && H(x, 2, look.Seed) < 0.5f) col = Of(turf, 0.85f - y * 0.22f + (H(x, y, look.Seed) - 0.5f) * 0.2f);
                else
                {
                    col = Of(new uint[] { 0x3A2114, 0x573420, 0x7A4C2C, 0x986640 }, 0.8f - y * 0.09f + (H(x, y, look.Seed) - 0.5f) * 0.2f);
                    if (H(x / 2, y, look.Seed + 5) < 0.035f) col = Hex(0xB0A08A);
                }
                c.Set(x, up + y, col);
            }
            if (!wet && !stone && t < 0.97f && H(x, 9, look.Seed) < 0.34f)
                for (int y = 1; y <= 1 + (int)(H(x, 8, look.Seed) * 2.4f); y++) c.Set(x, up - y, Of(turf, 0.7f + y * 0.1f));
        }
        // What has come down from the trees.
        uint? fallen = look.Land switch { Land.Blossom when look.Season < 2 => 0xFBC6D4u, Land.Maples when look.Season == 2 => 0xEE7434u, Land.Birches when look.Season == 2 => 0xF6D75Au, Land.Oaks when look.Season == 2 => 0xE8A23Cu, _ => null };
        if (fallen is { } petal) for (int x = 3; x < w - 3; x++) if (H(x, 11, look.Seed) < 0.16f) c.Set(x, up + (int)(H(x, 12, look.Seed) * 2), Hex(petal));
        return c;
    }

    // ───────────────────────── All of it together ─────────────────────────

    /// <summary>What drifts about it while it stands there: petals, leaves, snow, lights over the marsh.</summary>
    public static (uint Color, int Count, bool Glows)? Drifts(Look l) => l.Land switch
    {
        Land.Blossom when l.Season < 2 => (0xFBC6D4, 9, false),
        Land.Maples when l.Season == 2 => (0xEE7434, 8, false),
        Land.Birches when l.Season == 2 => (0xF6D75A, 8, false),
        Land.Oaks when l.Season == 2 => (0xE8A23C, 7, false),
        Land.Marsh or Land.Hut => (0xB8F06A, 6, true),
        Land.Quarry => (0xFFF2C0, 4, true),
        Land.Castle => (0xFF9A3C, 9, true),
        Land.Crypt => (0x7CF0A4, 7, true),
        _ when l.Season == 3 => (0xFFFFFF, 9, false),
        Land.Meadow or Land.Flowers when l.Night && l.Season == 1 => (0xE8F070, 6, true),
        _ => null,
    };

    /// <summary>Where the wind takes it all when the farmer has read it.</summary>
    public static uint Blown(Look l) => Ruin(l.Land) ? l.Land == Land.Castle ? 0x6A5F78u : 0x7F958Au : l.Season == 3 ? 0xFFFFFF : l.Land switch { Land.Blossom => 0xFBC6D4, Land.Maples => l.Season == 2 ? 0xEE7434u : 0x64A945u, Land.Quarry or Land.Highlands => 0xD0D2CE, Land.Lake => 0xA6E0F2, _ => l.Season == 2 ? 0xE8A23Cu : 0x7CC352u };

    /// <summary>Paints everything for a name this many pixels wide.</summary>
    /// <param name="most">How far it may reach to either side.</param>
    public static Sheet Paint(Look l, int nameW, int most)
    {
        int s = l.Season, seed = l.Seed;
        var pieces = new List<(Canvas Pic, int X, float At, bool Front, Point? Smoke)>();
        int half = nameW / 2 + 5, reach = half;
        uint[]? Crowned(uint[] autumn) => s == 3 ? null : s == 2 ? autumn : Leaves(s);

        // Outwards from the name, on either side; each a little over the last one.
        void Beside(int side, params (Canvas Pic, Point? Smoke)[] row)
        {
            float x = half;
            foreach (var (pic, smoke) in row)
            {
                if (x + pic.W > most + 6) continue;
                int left = side < 0 ? -(int)x - pic.W : (int)x;
                pieces.Add((pic, left, x / most, false, smoke));
                x += pic.W * 0.8f;
                reach = Math.Max(reach, (int)x + 4);
            }
        }
        (Canvas, Point?) Just(Canvas c) => (c, null);
        (Canvas, Point?) At((Canvas Picture, Point Smoke) h) => (h.Picture, h.Smoke.X < 0 ? null : h.Smoke);
        void Behind(Canvas pic, int x) => pieces.Add((pic, x - pic.W / 2, 0.05f + MathF.Abs(x) / most * 0.8f, false, null));
        void Before(Canvas pic, int x) => pieces.Add((pic, x - pic.W / 2, 0.35f + MathF.Abs(x) / most * 0.6f, true, null));

        switch (l.Land)
        {
            case Land.Pines:
                Beside(-1, Just(Pine(40, s, seed)), Just(Pine(29, s, seed + 1)), Just(Pine(20, s, seed + 2)), Just(Grass(9, 7, s, seed)));
                Beside(1, Just(Pine(33, s, seed + 3)), Just(Pine(42, s, seed + 4)), Just(Pine(23, s, seed + 5)), Just(Toadstool(8, 0xD8402E)));
                break;
            case Land.Birches:
                Beside(-1, Just(Birch(36, s, seed)), Just(Birch(42, s, seed + 1)), Just(Birch(27, s, seed + 2)), Just(Grass(10, 8, s, seed)));
                Beside(1, Just(Birch(41, s, seed + 3)), Just(Birch(31, s, seed + 4)), Just(Birch(24, s, seed + 5)), Just(Toadstool(8, 0xA8683A)));
                break;
            case Land.Oaks:
                Beside(-1, Just(Broad(42, Crowned(Rust), seed, 1.02f)), Just(Broad(24, Crowned(Yellow), seed + 1)), Just(Toadstool(8, 0xA8683A)));
                Beside(1, Just(Broad(37, Crowned(Rust), seed + 3, 1.05f)), Just(Broad(27, Crowned(Rust), seed + 4)), Just(Grass(9, 7, s, seed)));
                break;
            case Land.Maples:
                Beside(-1, Just(Broad(40, Crowned(Red), seed, 0.9f)), Just(Broad(28, Crowned(Rust), seed + 1)), Just(Grass(9, 7, s, seed)));
                Beside(1, Just(Broad(34, Crowned(Rust), seed + 3, 0.9f)), Just(Broad(39, Crowned(Red), seed + 4, 0.85f)), Just(Toadstool(8, 0xD8402E)));
                break;
            case Land.Blossom:
            {
                var bloom = s switch { 0 => Pink, 1 => Pink, 2 => Rust, _ => null };
                Beside(-1, Just(Broad(39, bloom, seed, 1.02f)), Just(Broad(26, bloom, seed + 1)), Just(Bed(11, 9, s, seed)));
                Beside(1, Just(Broad(33, bloom, seed + 3, 1.05f)), Just(Broad(37, bloom, seed + 4, 0.95f)), Just(Bed(11, 9, s, seed + 1)));
                break;
            }
            case Land.Lake:
                Beside(-1, Just(Reeds(17, 31, s, seed)), Just(Boat()), Just(Reeds(12, 19, s, seed + 1)));
                Beside(1, Just(Willow(37, s, seed)), Just(Reeds(15, 25, s, seed + 3)), Just(Lily(11, s != 3)));
                if (s != 3) Before(Lily(13, true), -nameW / 4);
                break;
            case Land.Marsh:
                Beside(-1, Just(Willow(40, s, seed)), Just(Reeds(15, 24, s, seed)), Just(Toadstool(10, 0x9A5AC0)));
                Beside(1, Just(Reeds(17, 29, s, seed + 2)), Just(Broad(32, null, seed + 3)), Just(Reeds(11, 17, s, seed + 4)));
                if (s != 3) Before(Lily(11, false), nameW / 5);
                break;
            case Land.Highlands:
                Behind(Peak(62, 46, s, seed), -nameW / 2 - 12);
                Behind(Peak(54, 38, s, seed + 1), nameW / 2 + 14);
                Beside(-1, Just(Pine(21, s, seed)), Just(Rock(15, 9, seed, false)), Just(Pine(15, s, seed + 1)));
                Beside(1, Just(Rock(12, 8, seed + 4, false)), Just(Pine(24, s, seed + 2)), Just(Pine(16, s, seed + 3)));
                reach = Math.Max(reach, nameW / 2 + 44);
                break;
            case Land.Quarry:
                Beside(-1, Just(Rock(31, 29, seed, false)), Just(OreCart()), Just(Rock(11, 7, seed + 1, false)));
                Beside(1, Just(Rock(24, 27, seed + 2, true)), Just(Rock(26, 19, seed + 3, false)), Just(Rock(13, 10, seed + 4, true)));
                break;
            case Land.Flowers:
                Beside(-1, Just(Bed(15, 29, s, seed, s is 1 or 2 ? Bloom.Sun : null)), Just(Bed(17, 21, s, seed + 1, s == 1 ? Bloom.Lavender : null)), Just(Bed(15, 13, s, seed + 2)));
                Beside(1, Just(Bed(17, 23, s, seed + 3)), Just(Bed(15, 28, s, seed + 4, s is 1 or 2 ? Bloom.Sun : null)), Just(Bed(17, 14, s, seed + 5)));
                Before(Bed(13, 8, s, seed + 6), -nameW / 4);
                Before(Bed(11, 8, s, seed + 7), nameW / 3);
                break;
            case Land.Home:
                Beside(-1, At(Cabin(l.Night)), Just(Fence(16)));
                Beside(1, Just(Broad(36, s == 3 ? null : s == 0 ? Pink : Leaves(s), seed, 0.95f)), Just(Bed(15, 14, s, seed + 1, s == 1 ? Bloom.Sun : null)), Just(Fence(16)));
                break;
            case Land.Fields:
                Beside(-1, Just(Scarecrow()), Just(Crops(29, s, seed)));
                Beside(1, Just(Crops(29, s, seed + 1)), Just(Fence(23)));
                break;
            case Land.Hut:
                Beside(-1, At(Hut(l.Night)), Just(Reeds(13, 21, s, seed)), Just(Toadstool(9, 0x9A5AC0)));
                Beside(1, Just(Broad(35, null, seed + 1)), Just(Toadstool(12, 0x9A5AC0)), Just(Fence(16)));
                break;
            case Land.Village when l.Lone:
                Beside(-1, At(House(l.Region, 0, l.Night, seed)), Just(Fence(16)));
                Beside(1, Just(l.Region == 6 ? Cypress(33, seed) : Broad(33, Crowned(Rust), seed)), Just(Bed(15, 12, s, seed)));
                break;
            case Land.Village:
                Beside(-1, Just(Landmark(l.Region, l.Night, s, seed)), At(House(l.Region, 0, l.Night, seed)), At(House(l.Region, 1, l.Night, seed + 1)));
                Beside(1, At(House(l.Region, 1, l.Night, seed + 2)), At(House(l.Region, 0, l.Night, seed + 3)), Just(l.Region == 6 ? Cypress(29, seed) : l.Region is 4 or 5 or 2 ? Pine(27, s, seed) : l.Region == 1 ? Bed(13, 23, s, seed, s == 3 ? null : Bloom.Sun) : l.Region == 3 ? Bed(13, 11, s, seed) : Broad(25, Crowned(Rust), seed)));
                break;
            case Land.Castle:
                Beside(-1, Just(Tower(13, 45, true, false, seed)), Just(Brazier(24)), Just(Pennant(27)), Just(Tower(10, 30, false, true, seed + 1)));
                Beside(1, Just(Gate(seed)), Just(Tower(11, 38, false, false, seed + 2)));
                break;
            case Land.Crypt:
                Beside(-1, Just(Mausoleum(seed)), Just(Headstone(16, 1, seed)), Just(Broad(31, null, seed + 1)));
                Beside(1, Just(Broad(41, null, seed)), Just(Headstone(17, 0, seed + 1)), Just(Headstone(14, 2, seed + 2)), Just(Skull(true)));
                break;
            default:
                Beside(-1, Just(Broad(34, Crowned(Rust), seed)), Just(Bed(17, 15, s, seed)), Just(Grass(11, 8, s, seed)));
                Beside(1, Just(Bed(15, 18, s, seed + 1)), Just(Broad(26, Crowned(Yellow), seed + 1)), Just(Bed(13, 11, s, seed + 2)));
                break;
        }
        // A little of it in front of the letters' feet.
        if (l.Land is not (Land.Lake or Land.Marsh or Land.Quarry or Land.Flowers) && !Ruin(l.Land))
        {
            Before(Grass(9, 6, s, seed + 20), -nameW * 3 / 8);
            Before(l.Land is Land.Village or Land.Meadow or Land.Home or Land.Blossom ? Bed(9, 7, s, seed + 21) : Grass(10, 6, s, seed + 21), nameW / 3);
        }

        if (Ruin(l.Land))
        {
            Before(Skull(false), -nameW / 2 - 4);
            Before(Rock(9, 5, seed + 2, false), nameW / 2 + 3);
        }

        var ground = Edge(Ground(Math.Min(most * 2, reach * 2 + 26), l), l, snow: false);
        var done = pieces.Select(p => (Pic: Edge(p.Pic, l, l.Season == 3 && l.Land is not (Land.Pines or Land.Highlands)), p)).ToList();
        int wide = ground.W + 1 + done.Sum(d => d.Pic.W + 1), high = Math.Max(ground.H, done.Max(d => d.Pic.H));
        // In rows, so that the sheet doesn't get too wide.
        int rows = 1 + wide / 900, per = wide / rows + 60;
        var sheet = new Canvas(Math.Max(per + 60, ground.W), (high + 1) * (rows + 1));
        int sx = 0, sy = 0;
        Rectangle Put(Canvas c)
        {
            if (sx + c.W > sheet.W) (sx, sy) = (0, sy + high + 1);
            sheet.Blit(c, sx, sy);
            var r = new Rectangle(sx, sy, c.W, c.H);
            sx += c.W + 1;
            return r;
        }
        var floor = Put(ground);
        var set = done.Select(d => new Piece(Put(d.Pic), d.p.X - 1, -d.Pic.H, d.p.At, d.p.Front,
            d.p.Smoke is { } k ? new Point(k.X + 1, k.Y + 1) : null)).ToArray();
        return new Sheet(sheet, set, floor);
    }

    /// <summary>The dark line round a picture; snow lying on it; and at night its colours sink, all but what's lit.</summary>
    static Canvas Edge(Canvas pic, Look l, bool snow)
    {
        var c = new Canvas(pic.W + 2, pic.H + 1);
        c.Blit(pic, 1, 1);
        if (snow)
        {
            var white = new List<(int X, int Y, bool Low)>();
            for (int y = 1; y < c.H - 2; y++)
                for (int x = 1; x < c.W - 1; x++)
                    if (c.Has(x, y) && !c.Has(x, y - 1) && c.Has(x, y + 1)) { white.Add((x, y, false)); if (H(x / 2, y, l.Seed) < 0.6f) white.Add((x, y + 1, true)); }
            foreach (var (x, y, low) in white) c.Set(x, y, Hex(low ? 0xC2D4E6u : 0xFFFFFFu));
        }
        if (l.Night)
        {
            Color a = Hex(Lit), b = Hex(LitUp), d = Hex(LitLow);
            c.ForEach((_, _, p) => p.A == 0 || p == a || p == b || p == d ? p : new Color((byte)(p.R * 0.62f), (byte)(p.G * 0.70f), (byte)Math.Min(255, p.B * 0.86f + 14), p.A));
        }
        c.Outline(Hex(Line));
        return c;
    }

    /// <summary>Highmeadow --placeart OUT.png: every kind of land by day and night, to look at while working on them.</summary>
    public static int Proof(string[] args)
    {
        string path = args.Length > 1 ? args[1] : "places.png";
        var all = new List<(Look Look, string Name)>();
        foreach (var land in Enum.GetValues<Land>().Where(l => l != Land.Village && !Ruin(l)))
            for (int s = 0; s < 4; s++) all.Add((new Look(land, s, s == 1 && land is Land.Home or Land.Hut), land.ToString()));
        for (int r = 0; r < 7; r++) for (int s = 0; s < 4; s++) all.Add((new Look(Land.Village, s, s is 1 or 3, r, false, r * 5 + s), "Eichenau"));
        for (int i = 0; i < 4; i++) all.Add((new Look(i % 2 == 0 ? Land.Castle : Land.Crypt, 1, false, Seed: 5 + i * 31), new[] { "Rookhaven Castle", "The Mossy Barrow", "Ashfell Castle", "The Old Tomb" }[i]));
        const int cw = 270, ch = 62;
        var page = new Canvas(cw * 4, ch * (all.Count / 4));
        for (int i = 0; i < page.Px.Length; i++) page.Px[i] = Hex((i % page.W / cw) switch { 0 => 0x6CB04Au, 1 => 0x4E9040u, 2 => 0xA89A4Cu, _ => 0xDCE6F0u });
        for (int i = 0; i < all.Count; i++)
        {
            int nameW = Lettering.Measure(all[i].Name, 18), mx = i % 4 * cw + cw / 2, my = i / 4 * ch + 50;
            var sheet = Paint(all[i].Look, nameW, 134);
            void Put(Rectangle src, int x, int y)
            {
                for (int py = 0; py < src.Height; py++) for (int px = 0; px < src.Width; px++) if (sheet.Picture.Has(src.X + px, src.Y + py)) page.Set(x + px, y + py, sheet.Picture.Get(src.X + px, src.Y + py));
            }
            foreach (var p in sheet.Pieces.Where(p => !p.Front).Reverse()) Put(p.Src, mx + p.X, my + p.Y);
            Put(sheet.Ground, mx - sheet.Ground.Width / 2, my - 5);
            var (letters, line) = Lettering.Paint(all[i].Name, 18, Lettering.Cream);
            for (int py = 0; py < letters.H; py++) for (int px = 0; px < letters.W; px++) if (letters.Has(px, py)) page.Set(mx - nameW / 2 - 5 + px, my - 2 - line + py, letters.Get(px, py));
            foreach (var p in sheet.Pieces.Where(p => p.Front)) Put(p.Src, mx + p.X, my + p.Y);
        }
        Scenery.Proof.Save(path, page.W, page.H, page.Px);
        return 0;
    }
}
