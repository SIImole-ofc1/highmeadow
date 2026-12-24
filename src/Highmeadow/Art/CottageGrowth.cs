using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The villagers' houses with a second floor (see <see cref="HouseGrowth"/>): each built the way its country builds,
/// so there's a jettied half-timbered floor on a German house, another row of logs on a Polish one, brick on brick on a
/// canal house and a second balcony on a chalet. And the best of them, with a balcony, a porch and roses up the corner.
/// Then the builders' scaffolding, and the stone they lay on the village's roads.
/// </summary>
public static partial class Sprites
{
    /// <summary>[style][how big: 1 or 2][season] and their lit windows; the small ones are in <see cref="Cottage"/>.</summary>
    static Sprite[][][] _tall = null!;
    static Sprite[][] _tallGlow = null!;

    /// <summary>A villager's house: its style, how far it has grown, the season.</summary>
    public static Sprite CottageOf(int style, int grown, int season)
    {
        style = Math.Clamp(style, 0, CottageStyles - 1);
        return grown <= 0 ? Cottage[style][season] : _tall[style][Math.Min(grown, HouseGrowth.Most)][season];
    }

    public static Sprite CottageGlowOf(int style, int grown)
    {
        style = Math.Clamp(style, 0, CottageStyles - 1);
        return grown <= 0 ? CottageGlow[style] : _tallGlow[style][Math.Min(grown, HouseGrowth.Most)];
    }

    /// <summary>How much higher a grown house is than a small one.</summary>
    public static int CottageRise(int style, int grown) => grown <= 0 ? 0 : CottageOf(style, grown, 0).Height - Cottage[Math.Clamp(style, 0, CottageStyles - 1)][0].Height;

    /// <summary>Paints a few houses at a time, so the loading screen keeps moving: this many times.</summary>
    const int TallSteps = 6;

    static IEnumerable<int> BuildTallCottages()
    {
        int n = CottageStyles;
        (_tall, _tallGlow) = (new Sprite[n][][], new Sprite[n][]);
        for (int st = 0; st < n; st++)
        {
            int style = st;
            _tall[st] = new Sprite[HouseGrowth.Most + 1][];
            _tallGlow[st] = new Sprite[HouseGrowth.Most + 1];
            for (int g = 1; g <= HouseGrowth.Most; g++)
            {
                int grown = g;
                _tall[st][g] = Enumerable.Range(0, 4).Select(s => Bake(Raised(() => TallCottage(style, grown, s, false)), $"cottage{style}_{grown}_{s}")).ToArray();
                _tallGlow[st][g] = Bake(Raised(() => TallCottage(style, grown, 0, true), glow: true), $"cottageglow{style}_{grown}");
            }
            if ((st + 1) * TallSteps / n > st * TallSteps / n) yield return st;
        }
    }

    static Canvas TallCottage(int style, int grown, int s, bool glow)
    {
        int region = HouseStyles.RegionOf(style), v = HouseStyles.VariantOf(style);
        var body = region < 0 ? MakeCottage(style, s, glow) : MakeRegionalCottage(region, v, s, glow);
        var storey = region < 0 ? MixedStorey(style) : RegionalStorey(region, v);
        // (Where the balcony comes, there's a window until then.)
        if (grown == 1) storey = storey with { Windows = storey.Windows.Append(new Rectangle(28, storey.Windows[0].Y, 8, storey.Windows[0].Height)).ToArray() };
        return Grow(body, storey, grown == 1 ? 1 : 3, s, glow);
    }

    static Storey UpperFloor(int cut, int add, Func<int, int, Color> wall, Color frame, Color shutter, RoofSkin roof, Color fascia, Action<Canvas>? trim = null) =>
        new(cut, add, 4, 59, wall, new[] { new Rectangle(9, cut + 8, 8, 8), new Rectangle(47, cut + 8, 8, 8) }, frame, shutter)
        {
            BalconyX = 32, BalconyY = cut + 18, DoorX = 40, DoorTop = 40, Roof = roof, Fascia = fascia, Trim = trim,
        };

    /// <summary>The four old mixed looks: plaster with beams, logs, stone, and warm plaster under thatch.</summary>
    static Storey MixedStorey(int style)
    {
        var (rd, rm, rl) = CottageRoofs[style];
        RoofSkin skin = style == 3 ? Thatch(rd, rm, rl, Color.Lerp(rl, Color.White, 0.3f)) : style == 1 ? Shingles(rd, rm, rl) : Tiles(rd, rm, rl);
        Color Wall(int x, int y) => style switch
        {
            1 => (y - 30) % 5 == 4 ? WoodDark : (y - 30) % 5 == 0 ? WoodLight : Wood,
            2 => (y % 5 == 4 || (x + y / 5 * 4) % 9 == 0) ? StoneDark : Noise.Hash(x / 3, y / 5, 31) < 0.5f ? Stone : StoneLight,
            3 => Noise.Hash(x, y, 902) < 0.1f ? Hex(0xD9C48E) : Hex(0xEBDAA6),
            _ => Noise.Hash(x, y, 901) < 0.09f ? PlasterShade : Plaster,
        };
        var shutter = style switch { 0 => Hex(0x3E6A55), 1 => Hex(0x8A3A2E), 2 => Hex(0x5A4A8A), _ => Hex(0x46728E) };
        return UpperFloor(30, 25, Wall, Timber, shutter, skin, style == 3 ? rd : Timber, c =>
        {
            if (style is 0 or 3)
            {
                c.Rect(4, 30, 56, 2, Timber);
                foreach (int x in new[] { 4, 22, 40, 58 }) c.Rect(x, 30, 2, 25, Timber);
                // Braces in the corners.
                c.Line(6, 40, 8, 32, Timber); c.Line(57, 40, 55, 32, Timber);
            }
            if (style == 1) for (int y = 30; y < 55; y += 5) { c.Set(3, y + 2, WoodDark); c.Set(60, y + 2, WoodDark); }
        });
    }

    static Storey RegionalStorey(int region, int v)
    {
        switch (region)
        {
            case HouseStyles.German:
            {
                var plaster = v == 0 ? Hex(0xF2EEE4) : Hex(0xEBD9A2);
                var shade = v == 0 ? Hex(0xDCD6C8) : Hex(0xD6C283);
                var beam = v == 0 ? Hex(0x4A2E1E) : Hex(0x6A2E22);
                var (rd, rm, rl) = v == 0 ? (Hex(0x8E2F22), Hex(0xB0402C), Hex(0xC95A3E)) : (Hex(0x43363A), Hex(0x584850), Hex(0x6E5C64));
                return UpperFloor(30, 24, (x, y) => Noise.Hash(x, y, 811) < 0.08f ? shade : plaster, WhiteTrim, Color.Transparent, Tiles(rd, rm, rl), beam, c =>
                {
                    c.Rect(4, 30, 56, 2, beam); c.Rect(4, 47, 56, 2, beam);
                    foreach (int x in new[] { 4, 21, 41, 58 }) c.Rect(x, 30, 2, 24, beam);
                    // The "wild man": braces crossed under the windows, and leaning out to the posts.
                    foreach (var (x0, x1) in new[] { (6, 20), (43, 57) }) { c.Line(x0, 53, x1, 49, beam); c.Line(x0, 49, x1, 53, beam); }
                    c.Line(23, 53, 26, 49, beam); c.Line(40, 53, 37, 49, beam);
                    // The upper floor stands out a little over the lower one, on the ends of its beams.
                    for (int x = 4; x < 60; x++) { c.Set(x, 52, x % 5 < 2 ? Lit(beam, 1.2f) : beam); c.Set(x, 53, Lit(beam, 0.75f)); }
                });
            }
            case HouseStyles.Ukrainian:
            {
                var (tl, tm, td, th) = v == 0 ? (Hex(0xC9A458), Hex(0xB08A42), Hex(0x8A6A30), Hex(0xE0C47A)) : (Hex(0xA89068), Hex(0x8E7650), Hex(0x6E5A3A), Hex(0xC2AC82));
                var trim = v == 0 ? Hex(0x3F6FB8) : Hex(0x3E8A5A);
                return UpperFloor(36, 24, (x, y) => Noise.Hash(x, y, 813) < 0.07f ? Hex(0xE2E4E6) : Whitewash, trim, Color.Lerp(trim, Color.White, 0.25f), Thatch(td, tm, tl, th), td, c =>
                {
                    // A painted band with flowers along it, between the two floors.
                    c.Rect(4, 57, 56, 2, trim);
                    for (int x = 6; x < 58; x += 6) { c.Set(x, 57, Geranium); c.Set(x + 1, 57, Hex(0xF2C14E)); c.Set(x + 3, 58, Hex(0xBFE08A)); }
                });
            }
            case HouseStyles.Polish:
            {
                var (ll, lm, ld) = v == 0 ? (Hex(0xD9A464), Hex(0xBF8A4C), Hex(0x7A4E26)) : (Hex(0xB8875A), Hex(0x9A6E44), Hex(0x5E3E22));
                var (sl, sm, sd) = v == 0 ? (Hex(0x86603E), Hex(0x6E4A32), Hex(0x4A3022)) : (Hex(0x948E86), Hex(0x7A746E), Hex(0x55504C));
                return UpperFloor(32, 24, (x, y) =>
                {
                    int k = (y - 32) % 4;
                    return k == 3 ? ld : k == 0 ? ll : Noise.Hash(x / 5, (y - 32) / 4, 814) < 0.2f ? Color.Lerp(lm, ld, 0.3f) : lm;
                }, WhiteTrim, Color.Transparent, Shingles(sd, sm, sl, 816), ld, c =>
                {
                    for (int y = 32; y < 56; y += 4)
                        foreach (int x0 in new[] { 1, 60 })
                        {
                            c.Rect(x0, y, 3, 3, Hex(0xE6BE84));
                            c.Set(x0 + 1, y + 1, Color.Lerp(lm, ld, 0.4f));
                            c.HLine(x0, x0 + 2, y + 3, ld);
                        }
                });
            }
            case HouseStyles.Dutch:
            {
                var (bl, bm, bd, mortar) = v == 0 ? (Hex(0xA04A36), Hex(0x8A3A2A), Hex(0x74301F), Hex(0xCFC3B0)) : (Hex(0xC9A26A), Hex(0xB48C54), Hex(0x9A7444), Hex(0xE8DCC6));
                return UpperFloor(31, 24, (x, y) =>
                {
                    int row = y / 3;
                    if (y % 3 == 2 || (x + row % 2 * 3) % 6 == 0) return mortar;
                    float n = Noise.Hash((x + row % 2 * 3) / 6, row, 817);
                    return n < 0.25f ? bd : n < 0.85f ? bm : bl;
                }, WhiteTrim, v == 0 ? Hex(0x2E6A44) : Hex(0xA8322A), Tiles(Hex(0x2E3238), Hex(0x3E434C), Hex(0x50565F), 3, 5, 817), Hex(0x2E3238), c =>
                {
                    // A course of white stone between the floors.
                    c.HLine(4, 59, 52, Hex(0xFFFAF0)); c.HLine(4, 59, 53, Hex(0xCFC8BA));
                    for (int x = 4; x < 60; x++) Shade(c, x, 54, 0.75f);
                });
            }
            case HouseStyles.Nordic:
            {
                var (wl, wm, wd) = v == 0 ? (Hex(0xB8392F), Hex(0x9E2B25), Hex(0x7A1F1C)) : (Hex(0xE8B85A), Hex(0xD9A441), Hex(0xB8862E));
                return UpperFloor(31, 24, (x, y) => x % 4 == 0 ? wd : x % 4 == 1 ? wl : wm, WhiteTrim, Color.Transparent,
                    Tiles(Hex(0x2B2D33), Hex(0x3A3D45), Hex(0x4C505A), 3, 4, 818), WhiteTrim, c =>
                {
                    c.Rect(4, 31, 2, 24, WhiteTrim); c.Rect(58, 31, 2, 24, WhiteTrim);
                    c.VLine(4, 31, 54, Hex(0xFFFFFF)); c.VLine(59, 31, 54, Hex(0xC8C2B6));
                    c.HLine(4, 59, 53, WhiteTrim); c.HLine(4, 59, 54, Hex(0xC8C2B6));
                });
            }
            case HouseStyles.Alpine:
            {
                var (wl, wm, wd) = v == 0 ? (Hex(0x84583A), Hex(0x6E4628), Hex(0x4E301A)) : (Hex(0xB88456), Hex(0x9A6A3E), Hex(0x6E4A28));
                var boards = v == 0 ? Shingles(Hex(0x4A3424), Hex(0x5E4632), Hex(0x765A40), 819) : Tiles(Hex(0x5E6068), Hex(0x7A7C84), Hex(0x9496A0), 3, 4, 819);
                return UpperFloor(25, 24, (x, y) => (y - 22) % 3 == 2 ? wd : x < 32 ? wl : wm, WhiteTrim, v == 0 ? Hex(0x2E6A44) : Hex(0xA8322A), boards, wd, c =>
                {
                    c.Rect(4, 47, 56, 2, wd);
                    c.HLine(4, 59, 47, wl);
                });
            }
            default:
            {
                var (st, stShade) = v == 0 ? (Hex(0xF4ECDC), Hex(0xE2D6BE)) : (Hex(0xE6B86E), Hex(0xD09E54));
                return UpperFloor(33, 24, (x, y) => Noise.Smooth(x / 7f, y / 6f, 822) < 0.3f ? stShade : st, WhiteTrim, v == 0 ? Hex(0x3A78B0) : Hex(0x4E8A5E),
                    ClayRolls(Hex(0x8E3E28), Hex(0xB8573A), Hex(0xD06E48)), Hex(0x8E3E28), c =>
                {
                    // A ledge of plaster between the floors.
                    c.HLine(4, 59, 54, Lit(st, 1.2f)); c.HLine(4, 59, 55, stShade); c.HLine(4, 59, 56, Lit(stShade, 0.72f));
                });
            }
        }
    }

    // ───────────────────────── The builders ─────────────────────────

    /// <summary>The scaffolding round a house that's being built on, and how far it stands out to the left of it.</summary>
    public static Sprite Scaffold = null!;
    public const int ScaffoldLeft = 5;

    static Canvas MakeScaffold()
    {
        var c = new Canvas(74, 104);
        var (pole, poleHi, poleLo) = (Hex(0xB98A52), Hex(0xD8AE74), Hex(0x7E5A32));
        // Boards at three heights, seen a little from above, on poles with their feet on the ground.
        foreach (int y in new[] { 72, 44, 18 })
        {
            for (int x = 2; x < 72; x++)
            {
                c.Set(x, y - 2, x % 12 == 0 ? poleLo : Hex(0xE4C08A)); c.Set(x, y - 1, x % 12 == 6 ? poleLo : Hex(0xD0A56A));
                c.Set(x, y, Hex(0x9A7040)); c.Set(x, y + 1, Hex(0x6E4C28));
            }
            c.HLine(2, 71, y - 11, pole); c.HLine(2, 71, y - 10, poleLo);
        }
        foreach (int x in new[] { 3, 25, 47, 69 })
        {
            c.VLine(x, 4, 103, pole); c.VLine(x + 1, 4, 103, poleLo); c.VLine(x - 1, 6, 103, poleHi);
            foreach (int y in new[] { 72, 44, 18 }) { c.Rect(x - 1, y - 1, 3, 2, Hex(0xE8DCC0)); c.Set(x + 1, y, Hex(0xB8A888)); }   // tied with rope
        }
        c.Line(5, 100, 24, 74, pole); c.Line(49, 70, 68, 46, pole);
        // A ladder up to the first boards, and one on.
        void Ladder(int x, int top, int bottom)
        {
            for (int y = top; y <= bottom; y++) { c.Set(x, y, poleHi); c.Set(x + 6, y, poleLo); if ((bottom - y) % 5 == 3) { c.HLine(x + 1, x + 5, y, pole); c.HLine(x + 1, x + 5, y + 1, Hex(0x5E4226)); } }
        }
        Ladder(12, 66, 103); Ladder(55, 38, 71);
        // Buckets, a stack of tiles and planks, and a sheet hung over the top.
        void Bucket(int x, int y) { c.Rect(x, y, 6, 5, Hex(0x7A8492)); c.HLine(x, x + 5, y, Hex(0xAEB8C4)); c.VLine(x + 5, y + 1, y + 4, Hex(0x545C68)); c.HLine(x + 1, x + 4, y, Hex(0xE8E2D4)); }
        Bucket(32, 65); Bucket(10, 37);
        for (int i = 0; i < 4; i++) { c.HLine(33, 43, 41 - i * 2, i % 2 == 0 ? Hex(0xC4603E) : Hex(0xA84A30)); c.HLine(33, 43, 40 - i * 2, Hex(0xE08058)); }
        for (int i = 0; i < 3; i++) { c.HLine(52, 66, 15 - i * 2, Hex(0xE4C08A)); c.HLine(52, 66, 14 - i * 2, Hex(0xB98A52)); }
        for (int x = 5; x < 24; x++)
        {
            int hem = 28 + (int)(MathF.Sin(x * 0.7f) * 1.6f);
            for (int y = 7; y < hem; y++) c.Set(x, y, Lit(Hex(0xE8DEC6), 0.86f + 0.2f * MathF.Sin(x * 0.7f + y * 0.05f)));
            c.Set(x, 7, Hex(0xC8BCA0));
        }
        c.Outline(Outline);
        return c;
    }

    // ───────────────────────── Stone on the roads ─────────────────────────

    /// <summary>[season][variant]: cut stone in courses for the road, and for the square and the paths eight-sided slabs with a small dark stone between them.</summary>
    public static Sprite[][] RoadTiles = null!, RoadSlabs = null!;
    /// <summary>[season]: the kerb along the far side of the road (0) and the near one (1).</summary>
    public static Sprite[][] RoadKerb = null!;

    /// <summary>A small house with two floors, for lists.</summary>
    public static Sprite SmallHouse = null!;

    static Canvas MakeSmallHouse()
    {
        var c = new Canvas(16, 16);
        var (wall, beam, roof, roofHi) = (Hex(0xF2E6C8), Hex(0x5E3A20), Hex(0xB0402C), Hex(0xD8644A));
        c.Rect(3, 7, 10, 8, wall); c.VLine(12, 7, 14, Hex(0xD0BE98)); c.HLine(3, 12, 10, beam);
        for (int y = 0; y < 7; y++) { c.HLine(7 - y, 8 + y, y + 1, y == 6 ? Hex(0x7E2A20) : roof); c.Set(7 - y, y + 1, roofHi); }
        c.Rect(11, 1, 2, 4, Hex(0x8C8478)); c.Set(11, 1, Hex(0xB8B0A2));
        c.Rect(4, 7, 2, 2, Hex(0x7FC4E0)); c.Rect(10, 7, 2, 2, Hex(0x7FC4E0)); c.Rect(7, 5, 2, 2, Hex(0x7FC4E0));
        c.Rect(7, 11, 3, 4, Hex(0x3E6A55)); c.Set(9, 13, Hex(0xF2C14E)); c.Rect(4, 12, 2, 2, Hex(0x7FC4E0)); c.Rect(11, 12, 1, 2, Hex(0x7FC4E0));
        c.Outline(Outline);
        return c;
    }

    static void BuildPaving()
    {
        SmallHouse = Bake(MakeSmallHouse(), "small_house");
        Scaffold = Bake(MakeScaffold(), "scaffold");
        RoadTiles = new Sprite[4][]; RoadSlabs = new Sprite[4][]; RoadKerb = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            int season = s;
            RoadTiles[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeRoadTiles(season, v), $"road_tiles{season}{v}")).ToArray();
            RoadSlabs[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeSlabs(season, v), $"road_slabs{season}{v}")).ToArray();
            RoadKerb[s] = new[] { Bake(MakeKerb(season, false), $"road_kerb{season}0"), Bake(MakeKerb(season, true), $"road_kerb{season}1") };
        }
    }

    static Color PaveStone(int s, float n) => Pal[s].Snow
        ? n < 0.34f ? Hex(0xDDE3EB) : n < 0.67f ? Hex(0xE9EEF4) : Hex(0xD2D9E3)
        : n < 0.25f ? Hex(0xC9BCA4) : n < 0.5f ? Hex(0xD6CAB2) : n < 0.75f ? Hex(0xBFB49E) : Hex(0xCDC3B0);

    static Color PaveJoint(int s) => Pal[s].Snow ? Hex(0xA8B0BC) : Hex(0x857B6A);

    /// <summary>One stone with its upper left edges in the light.</summary>
    static void Slab(Canvas c, int x0, int y0, int w, int h, Color stone, int seed)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var col = y == 0 || x == 0 ? stone.Mul(1.1f) : y == h - 1 || x == w - 1 ? stone.Mul(0.86f) : stone;
                if (y > 0 && x > 0 && y < h - 1 && x < w - 1 && H(x0 + x, y0 + y, seed) < 0.09f) col = stone.Mul(0.93f);
                c.Set(((x0 + x) % 16 + 16) % 16, y0 + y, col);
            }
    }

    static Canvas MakeRoadTiles(int s, int v)
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, PaveJoint(s));
        // Two courses of stones as long as they please, the joints never one over the other.
        (int X, int W)[][] rows = v switch
        {
            0 => new[] { new[] { (0, 7), (8, 7) }, new[] { (4, 9), (14, 5) } },
            1 => new[] { new[] { (2, 9), (12, 5) }, new[] { (0, 6), (7, 8) } },
            _ => new[] { new[] { (0, 5), (6, 9) }, new[] { (3, 6), (10, 8) } },
        };
        for (int r = 0; r < 2; r++)
            foreach (var (x, w) in rows[r]) Slab(c, x, r * 8, w, 7, PaveStone(s, H(x + v * 16, r, 931)), 932 + v);
        return c;
    }

    static Canvas MakeSlabs(int s, int v)
    {
        var c = new Canvas(16, 16);
        var joint = PaveJoint(s);
        c.Rect(0, 0, 16, 16, joint);
        for (int by = 0; by < 2; by++)
            for (int bx = 0; bx < 2; bx++) Slab(c, bx * 8, by * 8, 7, 7, PaveStone(s, H(bx + v * 2, by, 933)), 934 + v);
        // The corners cut off, and a small dark stone set in where four of them meet.
        var dot = Pal[s].Snow ? Hex(0xB4BECC) : Hex(0x8C6A58);
        foreach (int cy in new[] { 7, 15 })
            foreach (int cx in new[] { 7, 15 })
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int far = Math.Abs(dx) + Math.Abs(dy), x = (cx + dx + 16) % 16, y = (cy + dy + 16) % 16;
                        if (far <= 1) c.Set(x, y, dx + dy < 0 ? dot.Mul(1.18f) : dot);
                        else if (far == 2) c.Set(x, y, joint);
                    }
        return c;
    }

    static Canvas MakeKerb(int s, bool near)
    {
        var c = new Canvas(16, 4);
        bool snow = Pal[s].Snow;
        var (top, face, joint) = snow ? (Hex(0xF4F7FB), Hex(0xB8C2D0), Hex(0x98A2B0)) : (Hex(0xE2D8C2), Hex(0x9A8E7A), Hex(0x6E6454));
        for (int x = 0; x < 16; x++)
        {
            bool gap = x is 7 or 15;
            if (near) { c.Set(x, 0, gap ? joint : top); c.Set(x, 1, gap ? joint : top.Mul(0.93f)); c.Set(x, 2, gap ? joint : face); c.Set(x, 3, joint); }
            else { c.Set(x, 0, gap ? joint : top); c.Set(x, 1, gap ? joint : top.Mul(0.94f)); c.Set(x, 2, joint); c.Set(x, 3, Color.Black * 0.18f); }
        }
        return c;
    }
}
