using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The "fake 3D" kit for buildings. Everything is lit from the upper left, the way the sun's shadows fall
/// in the world, and seen from above at an angle. So a roof whose gable faces us shows its two slopes
/// running back from the gable, the left one in the sun and the right in shade; a roof whose long side
/// faces us shows its front slope with the hipped ends either side. Eaves and bargeboards throw a
/// shadow on the wall under them, windows and doors sit back in the wall (shade along their top and
/// left), and sills, ledges and steps stand out with a lit top and a dark front. Chimneys are little
/// boxes with a top you can see into.
/// </summary>
public static partial class Sprites
{
    /// <summary>
    /// A roof's covering at a point: <paramref name="down"/> is how many pixels down the slope from the
    /// ridge, <paramref name="back"/> how many along the slope (back from the front edge, or across).
    /// <paramref name="side"/> is -1 for a slope facing left, 1 facing right, 0 facing us.
    /// </summary>
    delegate Color RoofSkin(float down, float back, int side, int x, int y);

    static readonly Color ShadowTint = Hex(0x2A2036), SunTint = Hex(0xFFF4DA);

    /// <summary>A colour in the sun (k above 1) or in shade (k below 1).</summary>
    static Color Lit(Color c, float k) =>
        k < 1 ? Color.Lerp(c, ShadowTint, Math.Clamp(1 - k, 0, 1)) : Color.Lerp(c, SunTint, Math.Clamp(k - 1, 0, 1));

    /// <summary>Shades (or lights) a pixel already drawn; nothing where nothing is.</summary>
    static void Shade(Canvas c, int x, int y, float k)
    {
        if (!c.Has(x, y)) return;
        var col = c.Get(x, y);
        c.Set(x, y, Lit(col, k));
    }

    // ───────────────────────── Roof coverings ─────────────────────────

    /// <summary>Clay or slate tiles in courses, each course's lower lip in shadow, joints staggered.</summary>
    static RoofSkin Tiles(Color dark, Color mid, Color light, int course = 3, int tile = 4, int seed = 900) => (down, back, side, x, y) =>
    {
        int row = (int)(down / course);
        float inRow = down - row * course;
        if (inRow >= course - 1) return dark;                       // the shadow under the next course
        int joint = (int)MathF.Floor(back + row * (tile / 2f));
        if (((joint % tile) + tile) % tile == 0) return Color.Lerp(mid, dark, 0.55f);
        float n = Noise.Hash((joint - ((joint % tile) + tile) % tile) / tile, row, seed);
        var col = n < 0.18f ? Color.Lerp(mid, dark, 0.3f) : n > 0.8f ? light : mid;
        return inRow < 1 ? Color.Lerp(col, light, 0.45f) : col;     // each tile's upper edge catches the light
    };

    /// <summary>Wooden shingles: like tiles but narrower, with a little grain.</summary>
    static RoofSkin Shingles(Color dark, Color mid, Color light, int seed = 901) => (down, back, side, x, y) =>
    {
        int row = (int)(down / 3);
        float inRow = down - row * 3;
        if (inRow >= 2) return dark;
        int joint = (int)MathF.Floor(back + row * 1.5f);
        if (((joint % 3) + 3) % 3 == 0) return Color.Lerp(mid, dark, 0.6f);
        float n = Noise.Hash(joint / 3, row, seed);
        var col = n < 0.25f ? Color.Lerp(mid, dark, 0.35f) : n > 0.75f ? light : mid;
        return inRow < 1 ? Color.Lerp(col, light, 0.35f) : col;
    };

    /// <summary>Straw thatch: streaks running down the slope, tied on in bands, the ends cut ragged.</summary>
    static RoofSkin Thatch(Color dark, Color mid, Color light, Color hi, int seed = 902) => (down, back, side, x, y) =>
    {
        float n = Noise.Hash((int)MathF.Floor(back), (int)(down / 3), seed);
        var col = n < 0.22f ? dark : n > 0.75f ? light : mid;
        if (((int)down % 9) == 8) col = Color.Lerp(col, dark, 0.7f);  // where each course is tied on
        if (Noise.Hash(x, y, seed + 1) < 0.08f) col = hi;
        return col;
    };

    /// <summary>Living turf, following the seasons, with flowers in it.</summary>
    static RoofSkin Turf(SeasonPalette p, int s) => (down, back, side, x, y) =>
    {
        float n = Noise.Hash(x, y, 903);
        if (!p.Snow && n < 0.025f) return s == 2 ? Hex(0xC9A456) : p.Flowers[(x + y) % p.Flowers.Length];
        return n < 0.25f ? p.GrassDark : n > 0.8f ? p.GrassLight : p.Grass;
    };

    /// <summary>Half-round clay tiles in long rows running down the slope, their round ends along the eave.</summary>
    static RoofSkin ClayRolls(Color dark, Color mid, Color light) => (down, back, side, x, y) =>
    {
        int k = ((int)MathF.Floor(back) % 4 + 4) % 4;
        var col = k == 3 ? dark : k == 0 ? light : mid;
        if ((int)down % 5 == 4) col = Color.Lerp(col, dark, 0.45f);
        return col;
    };

    /// <summary>A snowy version of any roof: deep snow, a few tiles showing near the eaves.</summary>
    static RoofSkin Snowed(RoofSkin under, float eaveDown) => (down, back, side, x, y) =>
    {
        float bare = down > eaveDown - 2 ? 0.35f : 0f;
        if (Noise.Hash(x, y, 904) < bare) return under(down, back, side, x, y);
        return Noise.Hash(x / 2, y / 2, 905) < 0.15f ? SnowShade : Snow;
    };

    // ───────────────────────── Roofs ─────────────────────────

    /// <summary>
    /// A roof with its gable towards us, seen from above: its two slopes run back from the gable as planes.
    /// The front edge (with its bargeboards) runs from the apex at (<paramref name="cx"/>, <paramref name="apex"/>)
    /// down to the eaves <paramref name="half"/> pixels either side at <paramref name="eave"/>; the slopes reach
    /// <paramref name="depth"/> pixels back (up the picture). Draw the walls and the gable first: the shadow of
    /// the bargeboards falls on them.
    /// </summary>
    static void GableRoof(Canvas c, float cx, int apex, int eave, float half, int depth, RoofSkin skin,
        Color board, Color boardDark, int boardW = 2, float shadow = 0.62f, bool hipTop = false)
    {
        float slope = (eave - apex) / half;
        GableRoofBy(c, cx, half, depth, ax => apex + ax * slope, skin, board, boardDark, boardW, shadow);
        // A little hip at the very top (a jerkinhead), as on the highland houses.
        if (hipTop)
            for (int y = apex - 1; y < apex + 5; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float ax = MathF.Abs(x + 0.5f - cx), yf = apex + ax * slope;
                    if (y + 0.5f > yf - 0.5f && y - apex < 5 - ax * 0.9f && ax < 5) c.Set(x, y, Lit(skin(ax, 0, 0, x, y), 0.92f));
                }
    }

    /// <summary>
    /// Like <see cref="GableRoof"/>, for a front edge of any shape: <paramref name="rake"/> gives the edge's
    /// height at each distance from the ridge (a barn's gambrel bends halfway down).
    /// </summary>
    static void GableRoofBy(Canvas c, float cx, float half, int depth, Func<float, float> rake, RoofSkin skin,
        Color board, Color boardDark, int boardW = 2, float shadow = 0.62f)
    {
        // The two slopes.
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float dx = x + 0.5f - cx, ax = MathF.Abs(dx);
                if (ax > half) continue;
                int side = dx < 0 ? -1 : 1;
                float yf = rake(ax), py = y + 0.5f;
                if (py > yf || py < yf - depth) continue;
                float back = yf - py;
                var col = skin(ax, back, side, x, y);
                float k = side < 0 ? 1.06f : 0.72f;
                if (ax > half - 3) k *= 0.88f;                                   // the eave, turning away
                if (back > depth - 1.2f) k *= 0.82f;                             // the far edge
                if (ax < 1.2f) k = side < 0 ? 1.18f : 0.9f;                     // the ridge cap
                c.Set(x, y, Lit(col, k));
            }
        // The bargeboards along the front edge, lit on top, and their shadow on the gable under them.
        for (int x = 0; x < c.W; x++)
        {
            float dx = x + 0.5f - cx, ax = MathF.Abs(dx);
            if (ax > half) continue;
            float yf = rake(ax);
            int y0 = (int)MathF.Floor(yf);
            bool left = dx < 0;
            for (int i = 0; i < boardW; i++)
                c.Set(x, y0 + i, i == 0 ? Lit(board, left ? 1.15f : 0.95f) : i == boardW - 1 ? boardDark : board);
            for (int i = 0; i < 3; i++) Shade(c, x, y0 + boardW + i, shadow + i * 0.13f);
        }
        // The roof's thickness at the eaves, seen edge on.
        foreach (int side in new[] { -1, 1 })
        {
            int ex = side < 0 ? (int)MathF.Ceiling(cx - half) : (int)MathF.Floor(cx + half - 1);
            if (ex < 0 || ex >= c.W) continue;
            float yf = rake(half - 0.5f);
            for (int y = (int)(yf - depth); y <= (int)yf; y++) if (c.Has(ex, y)) c.Set(ex, y, boardDark);
        }
    }

    /// <summary>
    /// A roof with its long side towards us: the front slope from the ridge (<paramref name="ridgeHalf"/> either
    /// side of <paramref name="cx"/>, at <paramref name="ridge"/>) down to the eave (<paramref name="half"/> either
    /// side, at <paramref name="eave"/>), with the hipped ends showing either side, the left one in the sun.
    /// <paramref name="round"/> softens the bottom corners, as thatch is.
    /// </summary>
    static void HipRoof(Canvas c, float cx, int ridge, int eave, float ridgeHalf, float half, RoofSkin skin,
        Color fascia, float shadow = 0.6f, int round = 0, int endDepth = 12)
    {
        int h = Math.Max(1, eave - ridge);
        var low = new int[c.W];
        Array.Fill(low, -1);
        for (int y = ridge; y <= eave; y++)
        {
            float t = (y - ridge) / (float)h;
            float edge = ridgeHalf + (half - ridgeHalf) * t;                // where the front slope meets the hips
            for (int x = 0; x < c.W; x++)
            {
                float dx = x + 0.5f - cx, ax = MathF.Abs(dx);
                if (ax > half) continue;
                bool hip = ax > edge;
                if (hip)
                {
                    // The hipped end: a triangle from the ridge's end out to the eave's corner, endDepth back.
                    float yBack = ridge + (ax - ridgeHalf) / Math.Max(1, half - ridgeHalf) * (eave - endDepth - ridge);
                    if (y < yBack) continue;
                }
                if (round > 0 && y > eave - round && ax > half - (y - (eave - round)) * 1.6f) continue;
                int side = hip ? (dx < 0 ? -1 : 1) : 0;
                var col = skin(y - ridge, hip ? ax : x, side, x, y);
                float k = side < 0 ? 1.1f : side > 0 ? 0.68f : 0.96f - 0.1f * t;
                if (!hip && ax > edge - 1) k *= dx < 0 ? 1.1f : 0.85f;            // the hip line
                if (y - ridge < 1 && !hip) k = 1.16f;                            // the ridge
                c.Set(x, y, Lit(col, k));
                low[x] = y;
            }
        }
        // The eave: a dark lip, and the shadow it throws on the wall.
        for (int x = 0; x < c.W; x++)
        {
            if (low[x] < 0) continue;
            int y = low[x];
            c.Set(x, y, fascia);
            for (int i = 1; i <= 3; i++) Shade(c, x, y + i, shadow + (i - 1) * 0.13f);
        }
    }

    // ───────────────────────── Walls ─────────────────────────

    /// <summary>A window or door set back in the wall: its frame's shadow along the top and down the left.</summary>
    static void Inset(Canvas c, Rectangle r, int top = 2, int left = 1)
    {
        for (int y = r.Y; y < r.Y + top && y < r.Bottom; y++)
            for (int x = r.X; x < r.Right; x++) Shade(c, x, y, 0.55f + (y - r.Y) * 0.15f);
        for (int x = r.X; x < r.X + left; x++)
            for (int y = r.Y + top; y < r.Bottom; y++) Shade(c, x, y, 0.7f);
    }

    /// <summary>A sill, ledge or step standing out of the wall: a lit top, a darker front, a shadow under it.</summary>
    static void Ledge(Canvas c, int x0, int x1, int y, Color top, Color front, int frontRows = 1, float shadow = 0.66f)
    {
        c.HLine(x0, x1, y, Lit(top, 1.1f));
        for (int i = 1; i <= frontRows; i++) c.HLine(x0, x1, y + i, front);
        for (int x = x0; x <= x1; x++)
        {
            Shade(c, x, y + frontRows + 1, shadow);
            Shade(c, x, y + frontRows + 2, shadow + 0.18f);
        }
        Shade(c, x1 + 1, y + 1, 0.75f);
    }

    /// <summary>Steps up to a door: each a lit tread and a shaded riser.</summary>
    static void Steps(Canvas c, int x0, int x1, int y, int count, Color stone)
    {
        for (int i = 0; i < count; i++)
        {
            int sx0 = x0 - i, sx1 = x1 + i, sy = y + i * 2;
            c.HLine(sx0, sx1, sy, Lit(stone, 1.15f));
            c.HLine(sx0, sx1, sy + 1, Lit(stone, 0.78f));
            c.Set(sx1, sy, Lit(stone, 0.9f));
        }
    }

    /// <summary>
    /// Makes a stretch of wall read as solid: the left edge catches the sun, the right edge turns into
    /// shade, and the bottom darkens where it meets the ground.
    /// </summary>
    static void Solid(Canvas c, int x0, int x1, int y0, int y1, int ground = 3)
    {
        for (int y = y0; y <= y1; y++)
        {
            Shade(c, x0, y, 1.12f);
            Shade(c, x1, y, 0.7f);
            Shade(c, x1 - 1, y, 0.86f);
        }
        for (int i = 0; i < ground; i++)
            for (int x = x0; x <= x1; x++) Shade(c, x, y1 - i, 0.72f + i * 0.09f);
    }

    /// <summary>A shadow band falling down a wall from an overhang at row y.</summary>
    static void Overhang(Canvas c, int x0, int x1, int y, int rows = 3, float k = 0.6f)
    {
        for (int i = 0; i < rows; i++)
            for (int x = x0; x <= x1; x++) Shade(c, x, y + i, k + i * (1 - k) / (rows + 0.5f));
    }

    /// <summary>
    /// A chimney seen from above: a stack with a sunlit left side and a shaded right one, carried down
    /// until it meets the roof, and its top (with the dark flue) showing.
    /// </summary>
    static void StackChimney(Canvas c, int left, int top, int width, Color light, Color dark, bool snow, bool brick = false)
    {
        _chimney = new Point(left + width / 2, top);
        var mid = Color.Lerp(light, dark, 0.35f);
        for (int x = left; x < left + width; x++)
            for (int y = top + 2; y < c.H && !c.Has(x, y); y++)
            {
                var col = x == left ? Lit(light, 1.08f) : x >= left + width - 2 ? (x == left + width - 1 ? dark : Color.Lerp(mid, dark, 0.5f)) : mid;
                if (brick && ((y - top) % 3 == 2 || ((x - left + (y - top) / 3 % 2 * 2) % 4 == 0 && x != left))) col = Color.Lerp(col, dark, 0.4f);
                c.Set(x, y, col);
            }
        // The cap: a lit rim round a dark flue.
        c.HLine(left - 1, left + width, top, Lit(light, 1.12f));
        c.HLine(left - 1, left + width, top + 1, light);
        c.HLine(left, left + width - 1, top + 2, dark);
        c.HLine(left + 1, left + width - 2, top + 1, Hex(0x1E1820));
        c.Set(left + width, top + 1, dark);
        if (snow)
        {
            c.HLine(left - 1, left + width, top, Snow);
            c.Set(left - 1, top + 1, SnowShade);
            c.Set(left + width, top + 1, SnowShade);
        }
        // Its shadow on the roof below, to the right.
        for (int y = top + 3; y < top + 9; y++)
            for (int x = left + width; x < left + width + 2; x++)
                if (c.Has(x, y)) Shade(c, x, y, 0.75f);
    }

    /// <summary>Blocks of stone with a lit top-left bevel and a shaded bottom-right one, so each stands out.</summary>
    static void Bevel(Canvas c, int x0, int y0, int w, int h, int bw, int bh, int seed, float top = 1.14f, float bottom = 0.74f)
    {
        for (int y = y0; y < y0 + h; y++)
        {
            int row = (y - y0) / bh, ry = (y - y0) % bh;
            int off = row % 2 == 0 ? 0 : bw / 2;
            for (int x = x0; x < x0 + w; x++)
            {
                if (!c.Has(x, y)) continue;
                int rx = (x - x0 + off) % bw;
                if (ry == bh - 1 || rx == 0) continue;                // the mortar
                if (ry == 0 || rx == 1) Shade(c, x, y, top);
                else if (ry == bh - 2 || rx == bw - 1) Shade(c, x, y, bottom);
                else if (Noise.Hash(x, y, seed) < 0.06f) Shade(c, x, y, 0.88f);
            }
        }
    }
}
