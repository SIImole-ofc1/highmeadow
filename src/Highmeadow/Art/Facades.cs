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

    /// <summary>Standing-seam metal: long sheets running from the ridge to the eave, each seam a raised rib.</summary>
    static RoofSkin Seams(Color dark, Color mid, Color light, int seed = 906) => (down, back, side, x, y) =>
    {
        int k = ((int)MathF.Floor(down) % 4 + 4) % 4;
        var col = k == 0 ? dark : k == 1 ? light : mid;
        if (k > 1 && Noise.Hash((int)down / 4, (int)(back / 6), seed) < 0.2f) col = Color.Lerp(col, dark, 0.2f);
        return col;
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

    // ───────────────────────── Tall roofs ─────────────────────────
    // A house is painted in two goes. First its body (walls, gable, door and windows) on a picture the size
    // of its old self, with every roof and chimney it asks for only noted down. Then that picture is set at
    // the bottom of a taller one, and the roofs are put on running far back up the picture, the way a roof
    // is seen from above at an angle: the gable towards us, the ridge running straight away, both slopes
    // showing as long planes, and the chimney a box standing up out of the slope with its top showing.

    /// <summary>How many pixels taller a house becomes: its roof runs this much further back.</summary>
    const int RoofRise = 26;
    /// <summary>How far a roof may reach out over the walls, and back over the top of the picture, without being cut off.</summary>
    const int Eaves = 24;

    static List<Action<Canvas, int>>? _roofs;
    static List<(int Left, int Width, Color Light, Color Dark, bool Snow, bool Brick)>? _chimneys;
    /// <summary>The first roof put on: where its front edge runs, and how deep it is, for chimneys to stand on.</summary>
    static (float Cx, Func<float, float> Front, float Depth, float Half)? _mainRoof;

    /// <summary>Paints a building's body, then puts its roofs on, tall, as described above.</summary>
    static Canvas Raised(Func<Canvas> paint, bool glow = false, int rise = RoofRise)
    {
        var roofs = _roofs = new List<Action<Canvas, int>>();
        var chimneys = _chimneys = new List<(int, int, Color, Color, bool, bool)>();
        var tops = _tops = new List<Action<Canvas, int>>();
        Canvas body;
        try { body = Canvas.WithRoom(Eaves, paint); }
        finally { _roofs = null; _chimneys = null; _tops = null; }
        var c = Canvas.WithRoom(Eaves, () => new Canvas(body.W, body.H + rise));
        c.Blit(body, 0, rise);
        if (glow) return c;
        _mainRoof = null;
        foreach (var roof in roofs) roof(c, rise);
        foreach (var (left, width, light, dark, snow, brick) in chimneys) BoxChimney(c, left, width, light, dark, snow, brick);
        foreach (var top in tops) top(c, rise);
        c.Outline(Outline);
        return c;
    }

    /// <summary>
    /// A chimney standing up out of the main roof, halfway back along its slope: a front face of stone or
    /// brick whose foot follows the slope, a top you can see down into, and its shadow across the roof.
    /// </summary>
    static void BoxChimney(Canvas c, int left, int width, Color light, Color dark, bool snow, bool brick)
    {
        width = Math.Max(width, 7);
        var (cx, front, depth, half) = _mainRoof ?? (c.W / 2f, ax => c.H * 0.5f, 20f, c.W / 2f);
        var mid = Color.Lerp(light, dark, 0.35f);
        float back = depth * 0.42f;
        var foot = new int[width];
        int highest = int.MaxValue;
        for (int i = 0; i < width; i++)
        {
            float ax = MathF.Min(MathF.Abs(left + i + 0.5f - cx), half);
            foot[i] = (int)MathF.Round(front(ax) - back);
            highest = Math.Min(highest, foot[i]);
        }
        int face = highest - 11, topH = 4;
        // The front face, down to where it meets the slope.
        for (int i = 0; i < width; i++)
        {
            int x = left + i;
            for (int y = face; y <= foot[i]; y++)
            {
                var col = i == 0 ? Lit(light, 1.05f) : i == width - 1 ? dark : i == width - 2 ? Color.Lerp(mid, dark, 0.45f) : mid;
                int row = (y - face) / 3;
                if (brick ? ((y - face) % 3 == 2 || ((i + row % 2 * 2) % 4 == 0 && i != 0)) : ((y - face) % 4 == 3 || ((i + row % 2 * 3) % 5 == 0 && i != 0)))
                    col = Color.Lerp(col, dark, 0.45f);
                c.Set(x, y, col);
            }
            // Its shadow on the roof where it stands.
            Shade(c, x, foot[i] + 1, 0.78f);
        }
        // A band of darker stone where the stack narrows to its cap.
        c.HLine(left, left + width - 1, face, dark);
        // The top: a lit rim round the dark flue, seen from above.
        int t0 = face - topH;
        for (int y = t0; y < face; y++)
            for (int x = left - 1; x <= left + width; x++)
            {
                bool rim = y == t0 || y == face - 1 || x <= left || x >= left + width - 1;
                var col = rim ? (y == t0 ? Lit(light, 1.18f) : x <= left ? Lit(light, 1.1f) : light) : Hex(0x161218);
                if (!rim && y == t0 + 1) col = Hex(0x0C0A0E);
                c.Set(x, y, col);
            }
        c.HLine(left - 1, left + width, face, Lit(dark, 0.9f));
        if (snow)
        {
            c.HLine(left - 1, left + width, t0, Snow);
            c.Set(left - 1, t0 + 1, SnowShade);
            c.Set(left + width, t0 + 1, SnowShade);
            c.HLine(left - 1, left + width, face - 1, SnowShade);
        }
        // Its shadow falls across the slope to the right.
        for (int y = face; y <= foot[width - 1] + 2; y++)
            for (int x = left + width; x < left + width + 2; x++)
                if (c.Has(x, y)) Shade(c, x, y, 0.72f + (x - left - width) * 0.1f);
        _chimney = new Point(left + width / 2, t0 + 1);
    }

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
        if (hipTop && _roofs == null)
            for (int y = apex - 1; y < apex + 5; y++)
                for (int x = c.X0; x < c.X1; x++)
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
        if (_roofs != null)
        {
            // Painting the body: put this roof on afterwards, running far back.
            _roofs.Add((t, rise) => GableRoofBy(t, cx, half, depth + rise, ax => rake(ax) + rise, skin, board, boardDark, boardW, shadow));
            return;
        }
        _mainRoof ??= (cx, rake, depth, half);
        // The two slopes.
        for (int y = c.Y0; y < c.Y1; y++)
            for (int x = c.X0; x < c.X1; x++)
            {
                float dx = x + 0.5f - cx, ax = MathF.Abs(dx);
                if (ax > half) continue;
                int side = dx < 0 ? -1 : 1;
                float yf = rake(ax), py = y + 0.5f;
                if (py > yf || py < yf - depth) continue;
                float back = yf - py;
                var col = skin(ax, back, side, x, y);
                float k = side < 0 ? 1.04f : 0.8f;
                k *= 1.04f - 0.12f * back / depth;                               // further back, a little duskier
                if (ax > half - 2) k *= 0.86f;                                   // the eave, turning away
                if (back > depth - 1.2f) k *= 0.8f;                              // the far edge
                if (ax < 1.5f) k = side < 0 ? 1.16f : 0.92f;                    // the ridge cap
                else if (ax < 2.5f) k *= 0.82f;                                  // its shadow
                c.Set(x, y, Lit(col, k));
            }
        // The bargeboards along the front edge, lit on top, and their shadow on the gable under them.
        for (int x = c.X0; x < c.X1; x++)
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
            if (ex < c.X0 || ex >= c.X1) continue;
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
        if (_roofs != null)
        {
            // Painting the body: the roof goes on afterwards with its gable to the front like the others, the
            // gable filled in to match the wall under it.
            float slope = (eave - ridge) / half;
            _roofs.Add((t, rise) =>
            {
                float apex = ridge + rise, foot = eave + rise;
                FillGable(t, cx, apex, foot, half);
                GableRoofBy(t, cx, half, endDepth + rise + 4, ax => apex + ax * slope, skin, Lit(fascia, 1.25f), fascia, 2, shadow);
            });
            return;
        }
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

    /// <summary>
    /// Fills a gable that a hipped roof used to cover: upright boards in the colour of the wall below it,
    /// and a small vent near the top.
    /// </summary>
    static void FillGable(Canvas c, float cx, float apex, float foot, float half)
    {
        // The wall's commonest colour, just under the eave.
        var counts = new Dictionary<Color, int>();
        for (int y = (int)foot + 3; y < (int)foot + 12; y++)
            for (int x = (int)(cx - half + 2); x < (int)(cx + half - 2); x++)
            {
                var px = c.Get(x, y);
                if (px.A == 0 || px.R + px.G + px.B < 200) continue;
                counts[px] = counts.TryGetValue(px, out int n) ? n + 1 : 1;
            }
        var wall = counts.Count > 0 ? counts.MaxBy(kv => kv.Value).Key : Hex(0xD8CCB0);
        float slope = (foot - apex) / half;
        for (int x = c.X0; x < c.X1; x++)
        {
            float ax = MathF.Abs(x + 0.5f - cx);
            if (ax > half) continue;
            for (int y = (int)(apex + ax * slope); y <= foot; y++)
            {
                if (c.Has(x, y)) continue;
                int k = ((x % 4) + 4) % 4;
                c.Set(x, y, k == 0 ? Lit(wall, 0.84f) : k == 1 ? Lit(wall, 1.06f) : wall);
            }
        }
        // A beam where the gable sits on the wall, and a little vent.
        c.HLine((int)(cx - half + 1), (int)(cx + half - 1), (int)foot, Lit(wall, 0.62f));
        int vy = (int)(apex + (foot - apex) * 0.45f);
        c.Rect((int)cx - 3, vy, 6, 5, Lit(wall, 0.5f));
        for (int y = vy + 1; y < vy + 5; y += 2) c.HLine((int)cx - 2, (int)cx + 1, y, Lit(wall, 0.3f));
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
        if (_chimneys != null)
        {
            _chimneys.Add((left, width, light, dark, snow, brick));
            return;
        }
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
