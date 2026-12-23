using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The home village's market stand, where Tobiah sits and buys from the farm, and the fountain in its
/// square. Both are drawn in the same fake depth as the houses: lit from the upper left, with top faces
/// in the sun and front faces a step darker.
/// </summary>
public static partial class Sprites
{
    /// <summary>The market stand: [season], 64 by 56. The left 48 pixels stand on its 3 by 2 tiles; Tobiah's stool is in the last 16.</summary>
    public static Sprite[] MarketStand = null!;
    public const int StandSpriteW = 64, StandSpriteH = 56;

    /// <summary>Where Tobiah sits, from the stand's bottom-left corner on the ground: the middle of the stool.</summary>
    public static readonly Point StandSeat = new(56, 0);

    /// <summary>The fountain: [season][frame], 48 by 52, its basin round the middle of its 2 by 2 tiles.</summary>
    public static Sprite[][] Fountain = null!;
    public const int FountainFrames = 4, FountainW = 48, FountainH = 52;

    static void BuildMarket()
    {
        MarketStand = new Sprite[4];
        Fountain = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            MarketStand[s] = Whole(() => MakeMarketStand(s), $"market_stand{s}");
            Fountain[s] = new Sprite[FountainFrames];
            for (int f = 0; f < FountainFrames; f++) Fountain[s][f] = Whole(() => MakeVillageFountain(s, f), $"village_fountain{s}{f}");
        }
    }

    // ───────────────────────── The market stand ─────────────────────────

    static readonly Color CanvasGreen = Hex(0x4E7A3A), CanvasCream = Hex(0xF2E6C4);

    static Canvas MakeMarketStand(int s)
    {
        const int W = StandSpriteW, H = StandSpriteH;
        var c = new Canvas(W, H);
        bool snow = Pal[s].Snow;

        // The dark inside under the awning, and the back shelf with jars and a sack.
        for (int y = 18; y < 36; y++)
            for (int x = 4; x < 44; x++)
                c.Set(x, y, Lit(Hex(0x5A3E2A), 0.62f + (y - 18) * 0.008f));
        c.Rect(5, 27, 38, 2, Lit(WoodLight, 0.8f));
        c.HLine(5, 42, 27, Lit(WoodHi, 0.85f));
        foreach (var (x, col) in new[] { (7, Hex(0xE0782A)), (12, Hex(0x6DA24A)), (30, Hex(0xC9453A)), (35, Hex(0xF2C14E)) })
        {
            c.Rect(x, 22, 4, 5, Lit(Hex(0xBFD8E0), 0.8f));
            c.Rect(x, 24, 4, 3, Lit(col, 0.8f));
            c.HLine(x, x + 3, 21, Lit(WoodLight, 0.8f));
            c.Set(x, 23, Lit(Hex(0xFFFFFF), 0.85f));
        }
        c.Ellipse(21, 24, 4, 3, Lit(Hex(0xC9A274), 0.78f));
        c.HLine(19, 23, 21, Lit(Hex(0x8A6A44), 0.8f));

        // Four posts: the back two stand in the dark, the front two in the sun on their left edge.
        foreach (int x in new[] { 6, 40 })
            c.Rect(x, 16, 2, 14, Lit(WoodDark, 0.8f));
        foreach (int x in new[] { 2, 44 })
        {
            c.Rect(x, 14, 3, H - 15, Wood);
            c.VLine(x, 14, H - 2, WoodHi);
            c.VLine(x + 2, 14, H - 2, Lit(WoodDark, 0.85f));
        }

        // The awning: a canvas roof seen from above, sloping down to us, its stripes running back.
        for (int y = 5; y < 18; y++)
            for (int x = 0; x < 48; x++)
            {
                // The back edge sits a little in from the front: the roof leans out over the counter.
                float back = (y - 5) / 12f;
                int inset = (int)MathF.Round((1 - back) * 2);
                if (x < inset || x > 47 - inset) continue;
                bool green = ((x - 24) * (1 + (1 - back) * 0.12f) + 48) / 6 % 2 < 1;
                var col = green ? CanvasGreen : CanvasCream;
                float k = 1.14f - back * 0.16f - x / 48f * 0.12f;
                if (y == 5) k += 0.08f;
                c.Set(x, y, Lit(col, k));
            }
        // A seam where the canvas folds over the front bar, then the scalloped valance in the shade.
        c.HLine(0, 47, 17, Lit(WoodDark, 0.9f));
        for (int x = 0; x < 48; x++)
        {
            bool green = (x / 6) % 2 == 0;
            var col = green ? CanvasGreen : CanvasCream;
            int k = x % 6, depth = k is 0 or 5 ? 1 : k is 1 or 4 ? 2 : 3;
            for (int d = 0; d < 2 + depth; d++) c.Set(x, 18 + d, Lit(col, 0.82f - d * 0.04f));
        }
        // The awning's shadow falling across the back shelf.
        for (int x = 4; x < 44; x++)
            for (int y = 21; y < 21 + 2 + (x % 6 is 2 or 3 ? 1 : 0); y++) Shade(c, x, y, 0.72f);

        // A little painted sign on the ridge: a gold coin and a carrot. Tobiah buys!
        c.Rect(15, 0, 18, 6, WoodLight);
        c.HLine(15, 32, 0, WoodHi);
        c.HLine(15, 32, 5, WoodDark);
        c.VLine(17, 6, 6, WoodDark);
        c.VLine(30, 6, 6, WoodDark);
        c.Ball(20, 3, 2, 2, Hex(0xFFE08A), Gfx.Gold, Hex(0xC9932E));
        c.Line(25, 4, 29, 2, Hex(0xE0782A));
        c.Line(25, 3, 28, 2, Hex(0xF09A48));
        c.Set(29, 1, Hex(0x5E9A3A));
        c.Set(30, 1, Hex(0x5E9A3A));

        // A brass scale hung from the front bar, catching the light.
        c.VLine(36, 20, 24, Lit(Metal, 0.9f));
        c.HLine(32, 40, 25, Hex(0xC9A048));
        c.Set(32, 26, Hex(0x8A6A2A));
        c.Set(40, 26, Hex(0x8A6A2A));
        c.HLine(31, 34, 28, Hex(0xE8C870));
        c.HLine(38, 41, 28, Hex(0xC9A048));
        c.Line(32, 26, 31, 28, Hex(0x8A6A2A));
        c.Line(40, 26, 41, 28, Hex(0x8A6A2A));
        c.Set(31, 28, Hex(0xFFF0B0));

        // The counter: its top in the sun, its plank front a step darker, the right end in shade.
        c.Rect(3, 33, 43, 3, WoodHi);
        c.HLine(3, 45, 33, Lit(WoodHi, 1.15f));
        c.HLine(3, 45, 35, WoodLight);
        for (int y = 36; y < H - 1; y++)
            for (int x = 4; x < 44; x++)
            {
                bool joint = (x - 4) % 5 == 0;
                float k = 0.98f - (x - 4) / 40f * 0.12f - (y - 36) * 0.006f;
                c.Set(x, y, Lit(joint ? Wood : WoodLight, joint ? k * 0.9f : k));
            }
        c.HLine(4, 43, 36, Lit(WoodDark, 0.9f)); // the counter top's shadow on its own front
        c.HLine(4, 43, H - 2, Lit(WoodDark, 0.8f));

        // What's on the counter today: three crates of what's in season.
        Crate(c, 6, 28, 11, s, 0);
        Crate(c, 18, 28, 11, s, 1);
        Crate(c, 30, 28, 12, s, 2);

        // Tobiah's crate on the ground in front of the counter: open at the top, its lid leaning back,
        // a gold coin painted on its front. It stands out from the counter, with its shadow to the right.
        int bx = 1, by = 44;
        var crate = Hex(0x7A5236);
        for (int y = by - 2; y < H - 1; y++)
            for (int x = bx + 16; x < bx + 19; x++) Shade(c, x, y, 0.7f);  // its shadow on the counter
        // The lid, leaning back against the counter: its underside in shade.
        c.Rect(bx + 1, by - 7, 14, 4, Lit(crate, 0.78f));
        c.HLine(bx + 1, bx + 14, by - 7, Lit(crate, 1.1f));
        // The top: the near rim in the sun, the dark inside with a few things already in it.
        c.Rect(bx, by - 3, 16, 3, Lit(Hex(0x2E1C14), 1f));
        c.HLine(bx, bx + 15, by - 3, Lit(crate, 1.2f));
        c.VLine(bx, by - 3, by - 1, Lit(crate, 1.2f));
        c.VLine(bx + 15, by - 3, by - 1, Lit(crate, 0.8f));
        c.Ball(bx + 5, by - 2, 1.6f, 1.2f, Hex(0xF8A860), Hex(0xE0782A), Hex(0xB85A1C));
        c.Ball(bx + 9, by - 2, 1.4f, 1.1f, Hex(0xB8E07A), Hex(0x7AB84A), Hex(0x4E8A2E));
        c.Ball(bx + 12, by - 1, 1.2f, 1f, Hex(0xFFFFFF), Hex(0xEDE4D2), Hex(0xC8B89A));
        // The front: slats lit on the left, an iron band, and the coin.
        for (int y = by; y < H - 1; y++)
            for (int x = bx; x < bx + 16; x++)
            {
                bool slat = (y - by) % 4 == 3;
                c.Set(x, y, Lit(slat ? Lit(crate, 0.8f) : crate, 1.12f - (x - bx) / 16f * 0.3f));
            }
        c.HLine(bx, bx + 15, by, Lit(crate, 1.25f));
        c.HLine(bx, bx + 15, H - 2, Lit(crate, 0.7f));
        c.VLine(bx + 3, by, H - 2, Lit(Metal, 0.8f));
        c.VLine(bx + 12, by, H - 2, Lit(Metal, 0.7f));
        c.Ball(bx + 8, by + 5, 2.6f, 2.6f, Hex(0xFFE08A), Gfx.Gold, Hex(0xC9932E));
        // Tobiah's stool and a basket by it.
        c.Line(51, H - 1, 53, H - 9, WoodDark);
        c.Line(61, H - 1, 59, H - 9, Lit(WoodDark, 0.8f));
        c.VLine(56, H - 8, H - 3, Wood);
        c.Ellipse(56, H - 10, 6, 2, WoodHi);
        c.HLine(51, 61, H - 9, Wood);
        c.HLine(52, 60, H - 11, Lit(WoodHi, 1.12f));
        c.Rect(47, H - 6, 6, 5, Hex(0xB08A5E));
        for (int x = 47; x < 53; x += 2) c.VLine(x, H - 6, H - 2, Hex(0x957250));
        c.Ball(49, H - 7, 1.6f, 1.4f, Hex(0xF27A6E), Hex(0xD93B3B), Hex(0xA82A2A));
        c.Ball(52, H - 7, 1.6f, 1.4f, Hex(0xB8D86A), Hex(0x8AB84A), Hex(0x5E8A2E));

        c.Outline(Outline);
        if (snow)
        {
            for (int x = 0; x < 48; x++)
                for (int y = 5; y < 9 + (x % 5 == 0 ? 2 : 0); y++)
                    if (c.Has(x, y) && c.Get(x, y) != Outline) c.Set(x, y, y > 7 ? SnowShade : Snow);
            c.HLine(15, 32, 0, Snow);
            c.HLine(3, 45, 33, Snow);
            c.HLine(bx + 1, bx + 14, by - 7, Snow);
            c.HLine(52, 60, H - 11, Snow);
        }
        return c;
    }

    /// <summary>A low crate on the counter, heaped with the season's crop (in winter, roots and cabbages under a dusting of snow).</summary>
    static void Crate(Canvas c, int x, int y, int w, int s, int which)
    {
        c.Rect(x, y + 2, w, 4, Wood);
        c.HLine(x, x + w - 1, y + 2, WoodHi);
        c.HLine(x, x + w - 1, y + 5, Lit(WoodDark, 0.9f));
        c.VLine(x + w - 1, y + 2, y + 5, Lit(WoodDark, 0.85f));
        var (light, mid, dark) = (s, which) switch
        {
            (0, 0) => (Hex(0xF27A8E), Hex(0xD9435E), Hex(0x9A2A3E)), // radishes
            (0, 1) => (Hex(0xB8E07A), Hex(0x7AB84A), Hex(0x4E8A2E)), // spring greens
            (0, _) => (Hex(0xFFFFFF), Hex(0xEDE4D2), Hex(0xC8B89A)), // eggs
            (1, 0) => (Hex(0xFF8A6E), Hex(0xE0402E), Hex(0xA82A1E)), // tomatoes
            (1, 1) => (Hex(0xA8C0F0), Hex(0x5A72C8), Hex(0x3A4A8A)), // blueberries
            (1, _) => (Hex(0xF8E07A), Hex(0xE8C040), Hex(0xB8902A)), // corn
            (2, 0) => (Hex(0xF8A860), Hex(0xE0782A), Hex(0xB85A1C)), // pumpkins
            (2, 1) => (Hex(0xF27A6E), Hex(0xD93B3B), Hex(0xA82A2A)), // apples
            (2, _) => (Hex(0xE8D0A8), Hex(0xC8A274), Hex(0x8A6A44)), // mushrooms
            (_, 0) => (Hex(0xD8E8B8), Hex(0xA8C88A), Hex(0x6E8A5A)), // cabbages
            (_, 1) => (Hex(0xD8B080), Hex(0xB08050), Hex(0x7A5030)), // potatoes
            _ => (Hex(0xF0A060), Hex(0xD87830), Hex(0x9A4E1E)),        // carrots
        };
        bool big = (s, which) is (2, 0) or (3, 0);
        float r = big ? 2.4f : 1.7f;
        int step = big ? 4 : 3;
        for (int i = 0; x + 2 + i * step <= x + w - 2; i++)
            c.Ball(x + 2 + i * step, y + 1, r, r * 0.85f, light, mid, dark);
        for (int i = 0; x + 3 + i * step <= x + w - 3; i++)
            c.Ball(x + 3 + i * step, y - 1, r, r * 0.85f, light, mid, dark);
        if (s == 0 && which == 0)
            for (int i = 0; x + 2 + i * step <= x + w - 2; i++) c.Set(x + 2 + i * step, y - 1, Hex(0x5E9A3A));
        if (s == 2 && which == 0)
            for (int i = 0; x + 2 + i * step <= x + w - 2; i++) c.Set(x + 2 + i * step, y - 2, Hex(0x3F7A33));
    }

    // ───────────────────────── The fountain ─────────────────────────

    static readonly Color PoolDeep = Hex(0x2E5E7A), Pool = Hex(0x4A8AAE), PoolHi = Hex(0xA8DCF0), Spray = Hex(0xE4F6FF);
    static readonly Color PoolIce = Hex(0xCFE6F2), PoolIceDark = Hex(0x9EC4DA);

    static Canvas MakeVillageFountain(int s, int frame)
    {
        const int W = FountainW, H = FountainH;
        var c = new Canvas(W, H);
        bool frozen = s == 3;
        const float cx = 24, cy = 38, rx = 22, ry = 8.5f;
        const int wall = 6;

        // The basin's wall: a ring of dressed stone, lit on the left, turning into the shade on the right.
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy0 = (y + 0.5f - cy) / ry, dyb = (y + 0.5f - cy - wall) / ry;
                bool inTop = dx * dx + dy0 * dy0 <= 1, inBottom = dx * dx + dyb * dyb <= 1;
                bool front = !inTop && (inBottom || (y >= cy && y <= cy + wall && Math.Abs(dx) <= 1));
                if (!front) continue;
                int course = (int)((y - cy) / 3);
                bool joint = (int)(y - cy) % 3 == 2 || ((int)(x * 0.5f) + course * 2) % 5 == 0;
                float k = 1.08f - (x / (float)W) * 0.4f - (y - cy) * 0.015f;
                c.Set(x, y, Lit(joint ? StoneDark : (x / 5 + course) % 2 == 0 ? Stone : StoneLight, k));
            }
        // The rim, seen from above: a band of pale stone round the water.
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                float d = dx * dx + dy * dy;
                if (d > 1) continue;
                float ix = (x + 0.5f - cx) / (rx - 3), iy = (y + 0.5f - cy) / (ry - 1.6f);
                bool water = ix * ix + iy * iy <= 1;
                if (!water)
                {
                    // The near rim faces the sun more than the far one; the right side turns away.
                    float k = 1.12f - (x / (float)W) * 0.22f + (y > cy ? 0.04f : -0.04f);
                    c.Set(x, y, Lit(StoneHi, k));
                    continue;
                }
                if (frozen)
                {
                    float crack = Noise.Hash(x / 3, y / 2, 4411);
                    c.Set(x, y, crack > 0.86f ? PoolIceDark : Lit(PoolIce, 1.02f - (y - cy + 6) * 0.01f));
                    continue;
                }
                // Water: deep under the far rim's shadow, lighter towards us, with the sky caught in it.
                float t = (y - (cy - ry)) / (2 * ry);
                var col = Color.Lerp(PoolDeep, Pool, Math.Clamp(t * 1.3f, 0, 1));
                c.Set(x, y, col);
            }
        // The far rim's shadow on the water.
        if (!frozen)
            for (int x = 4; x < W - 4; x++)
                for (int y = (int)(cy - ry + 2); y < cy - ry + 4; y++)
                    if (c.Get(x, y) is var col && (col == PoolDeep || col.B > 0 && col.R < 0x60)) Shade(c, x, y, 0.75f);

        // Ripples spreading out from where the water falls, one ring per frame.
        if (!frozen)
        {
            for (int ring = 0; ring < 2; ring++)
            {
                float rr = 3 + ((frame + ring * 2) % 4) * 3.2f;
                for (int a = 0; a < 48; a++)
                {
                    float ang = a / 48f * MathF.Tau;
                    int px = (int)MathF.Round(cx + MathF.Cos(ang) * rr * 1.7f), py = (int)MathF.Round(cy + 1 + MathF.Sin(ang) * rr * 0.55f);
                    float ix = (px + 0.5f - cx) / (rx - 4), iy = (py + 0.5f - cy) / (ry - 2.4f);
                    if (ix * ix + iy * iy <= 1 && (a + frame) % 3 != 0) c.Set(px, py, PoolHi.Mul(ring == 0 ? 1 : 0.85f));
                }
            }
            // The sky's glint on the left.
            c.HLine(8, 12, (int)cy - 2, PoolHi);
            c.HLine(10, 11, (int)cy - 1, Spray);
        }

        // The column in the middle, round: bright on its left, dark on its right.
        for (int y = 17; y < (int)cy + 1; y++)
            for (int x = 21; x <= 27; x++)
            {
                float u = (x - 21) / 6f;
                float k = 1.18f - u * 0.62f;
                if (y > cy - 3) k -= 0.12f;
                c.Set(x, y, Lit(StoneLight, k));
            }
        c.HLine(20, 28, 30, Lit(StoneHi, 1.0f));
        c.HLine(20, 28, 31, Lit(StoneDark, 0.9f));

        // The bowl up top: its rim from above, its underside in shade, water brimming over.
        for (int y = 9; y < 20; y++)
            for (int x = 10; x < 39; x++)
            {
                float dx = (x + 0.5f - 24) / 13f, dyt = (y + 0.5f - 13) / 3.6f, dyb = (y + 0.5f - 16) / 3.6f;
                bool top = dx * dx + dyt * dyt <= 1, under = !top && dx * dx + dyb * dyb <= 1 && y >= 13;
                if (top)
                {
                    float ix = (x + 0.5f - 24) / 10.5f, iy = (y + 0.5f - 13) / 2.4f;
                    bool inner = ix * ix + iy * iy <= 1;
                    c.Set(x, y, inner ? frozen ? PoolIce : Pool : Lit(StoneHi, 1.1f - (x - 10) / 29f * 0.25f));
                }
                else if (under) c.Set(x, y, Lit(Stone, 0.92f - (x - 10) / 29f * 0.3f));
            }
        // The spout and a little finial on top.
        c.Rect(23, 5, 3, 8, Lit(StoneLight, 1.05f));
        c.VLine(25, 5, 12, Lit(StoneDark, 0.95f));
        c.Ball(24, 4, 2, 1.6f, StoneHi, StoneLight, Stone);

        if (!frozen)
        {
            // A jet from the spout, falling back into the bowl, and threads of water over its lip into the basin.
            for (int i = 0; i < 4; i++)
            {
                int sx = 19 + i * 3, phase = (frame + i) % 4;
                c.Set(sx + (i < 2 ? -1 : 1), 2 + phase, Spray);
            }
            c.VLine(24, 0, 3, Spray);
            foreach (int lx in new[] { 11, 37 })
                for (int y = 16; y < cy - 2; y++)
                {
                    bool drop = (y + frame * 2) % 5 == 0;
                    c.Set(lx + (lx < 24 ? -(y - 16) / 9 : (y - 16) / 9), y, drop ? Spray : PoolHi.Mul(0.95f));
                }
            // Splashes where the streams land.
            foreach (int lx in new[] { 9, 39 })
            {
                c.Set(lx - 1 + frame % 2, (int)cy - 3, Spray);
                c.Set(lx + 1 - frame % 2, (int)cy - 4, Spray);
            }
        }
        else
        {
            // Icicles hanging from the bowl's lip, snow on the rims.
            foreach (int x in new[] { 12, 15, 19, 29, 33, 36 })
                c.VLine(x, 17, 17 + 2 + x % 3, PoolIceDark);
        }

        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - cx) / rx;
                if (Math.Abs(dx) > 1) continue;
                int yTop = (int)MathF.Ceiling(cy - ry * MathF.Sqrt(1 - dx * dx));
                c.Set(x, yTop, Snow);
                if (x % 4 != 0) c.Set(x, yTop + 1, Snow);
            }
            c.HLine(13, 35, 10, Snow);
            c.HLine(11, 37, 11, SnowShade);
            c.Set(24, 2, Snow);
            c.Set(23, 3, Snow);
            c.Set(25, 3, Snow);
        }
        return c;
    }
}
