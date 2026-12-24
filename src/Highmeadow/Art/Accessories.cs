using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The accessories painted over the farmer: glasses on the face, jewellery at the neck, a watch or a
/// bracelet on the wrist, a pack on the back, and capes that swing as the farmer walks and billow in a jump.
/// Each is a handful of pixels set straight onto the frame, using the piece's two colours.
/// </summary>
public static partial class Sprites
{
    /// <summary>Glasses, over the eyes: from the front at (6, 8) and (9, 8) of the head, from the side at (12, 8).</summary>
    static void PaintGlasses(Canvas c, ClothingDef g, int dir, int head)
    {
        var f = Hex(g.Main);
        var lens = Hex(g.Trim);
        void P(int x, int y, Color col) => c.Set(x, head + y, col);
        if (dir == 1)
        {
            // From behind only a goggle strap shows, across the back of the head.
            if (g.Style == ClothingDb.Goggles) for (int x = 3; x <= 12; x++) P(x, 8, f.Mul(0.8f));
            return;
        }
        if (dir == 0)
        {
            switch (g.Style)
            {
                case ClothingDb.RoundGlasses:
                    foreach (int x in new[] { 5, 7, 8, 10 }) P(x, 8, f);
                    P(6, 9, f); P(9, 9, f);
                    break;
                case ClothingDb.SquareGlasses:
                    for (int x = 5; x <= 10; x++) P(x, 7, f);
                    foreach (int x in new[] { 5, 7, 8, 10 }) P(x, 8, f);
                    break;
                case ClothingDb.Shades:
                    for (int x = 5; x <= 10; x++) P(x, 8, lens);
                    P(5, 8, Color.Lerp(lens, Color.White, 0.45f)); P(8, 8, f);
                    P(4, 8, f); P(11, 8, f);
                    P(6, 9, lens.Mul(0.8f)); P(9, 9, lens.Mul(0.8f));
                    break;
                case ClothingDb.Monocle:
                    P(8, 8, f); P(10, 8, f); P(9, 7, f); P(9, 9, f);
                    P(10, 9, f.Mul(0.8f)); P(11, 10, f.Mul(0.8f));
                    break;
                case ClothingDb.Goggles:
                    P(3, 8, lens.Mul(0.6f)); P(12, 8, lens.Mul(0.6f)); P(4, 8, f.Mul(0.8f)); P(11, 8, f.Mul(0.8f));
                    foreach (int x in new[] { 5, 7, 8, 10 }) P(x, 8, f);
                    P(6, 7, f); P(9, 7, f); P(6, 9, f); P(9, 9, f);
                    P(6, 8, lens); P(9, 8, lens);
                    break;
                case ClothingDb.HalfMoon:
                    for (int x = 5; x <= 10; x++) P(x, 9, f);
                    P(6, 9, lens); P(9, 9, lens);
                    break;
                case ClothingDb.StarGlasses:
                    P(6, 7, lens); P(9, 7, lens);
                    foreach (int x in new[] { 5, 7, 8, 10 }) P(x, 8, f);
                    P(5, 9, f); P(7, 9, f); P(8, 9, f); P(10, 9, f);
                    break;
            }
            return;
        }
        // From the side, facing right: the lens before the eye and an arm back to the ear.
        switch (g.Style)
        {
            case ClothingDb.Shades:
                P(12, 8, lens); P(13, 8, lens.Mul(0.8f));
                for (int x = 9; x <= 11; x++) P(x, 8, f);
                break;
            case ClothingDb.Monocle:
                P(11, 8, f); P(13, 8, f); P(12, 7, f); P(12, 9, f); P(11, 10, f.Mul(0.8f));
                break;
            case ClothingDb.Goggles:
                for (int x = 4; x <= 10; x++) P(x, 8, f.Mul(0.8f));
                P(11, 8, f); P(13, 8, f); P(12, 7, f); P(12, 9, f); P(12, 8, lens);
                break;
            case ClothingDb.HalfMoon:
                P(12, 9, f); P(13, 9, f); for (int x = 9; x <= 11; x++) P(x, 8, f);
                break;
            default:
                P(11, 8, f); P(13, 8, f);
                if (g.Style == ClothingDb.SquareGlasses) { P(12, 7, f); P(13, 7, f); }
                if (g.Style == ClothingDb.StarGlasses) P(12, 7, lens);
                for (int x = 9; x <= 10; x++) P(x, 8, f);
                break;
        }
    }

    /// <summary>Jewellery or a scarf at the neck. y is the shoulders: the top's collar row.</summary>
    static void PaintNeck(Canvas c, ClothingDef n, int dir, int y)
    {
        var m = Hex(n.Main);
        var t = Hex(n.Trim);
        void P(int x, int yy, Color col) => c.Set(x, y + yy, col);
        if (dir == 1)
        {
            if (n.Style == ClothingDb.Scarf) { for (int x = 4; x <= 11; x++) P(x, 0, m); for (int x = 5; x <= 10; x++) P(x, 1, m.Mul(0.85f)); }
            else if (n.Style != ClothingDb.Torc) { P(7, 0, m.Mul(0.85f)); P(8, 0, m.Mul(0.85f)); }
            return;
        }
        if (dir >= 2)
        {
            // From the side the front of it shows under the chin.
            switch (n.Style)
            {
                case ClothingDb.Scarf:
                    for (int x = 5; x <= 10; x++) P(x, 0, m);
                    P(9, 1, m); P(10, 1, m); P(10, 2, t); P(10, 3, m);
                    break;
                case ClothingDb.Torc:
                    P(9, 1, m); P(10, 1, t);
                    break;
                default:
                    P(9, 1, m); P(10, 2, m);
                    if (n.Style is ClothingDb.Pendant or ClothingDb.Amulet or ClothingDb.Locket) P(10, 3, t);
                    break;
            }
            return;
        }
        switch (n.Style)
        {
            case ClothingDb.Scarf:
                for (int x = 4; x <= 11; x++) P(x, 0, m);
                for (int x = 5; x <= 10; x++) P(x, 1, x % 2 == 0 ? m : m.Mul(0.85f));
                P(9, 2, m); P(9, 3, m); P(10, 3, m.Mul(0.85f)); P(9, 4, t); P(10, 4, t);
                break;
            case ClothingDb.Torc:
                for (int x = 5; x <= 10; x++) P(x, 1, m);
                P(7, 2, t); P(8, 2, t);
                break;
            default:
                // A chain hanging in a U from the collar.
                var links = new[] { (5, 1), (6, 2), (7, 2), (8, 2), (9, 2), (10, 1) };
                for (int i = 0; i < links.Length; i++)
                {
                    var (x, yy) = links[i];
                    var col = n.Style switch
                    {
                        ClothingDb.Beads => i % 2 == 0 ? m : t,
                        ClothingDb.Pearls => i % 2 == 0 ? m : m.Mul(0.86f),
                        _ => m,
                    };
                    P(x, yy, col);
                }
                if (n.Style == ClothingDb.Pendant) { P(7, 3, t); P(8, 3, t.Mul(0.8f)); }
                if (n.Style == ClothingDb.Locket) { P(7, 3, m); P(8, 3, m.Mul(0.8f)); P(7, 4, m.Mul(0.8f)); P(8, 4, t); }
                if (n.Style == ClothingDb.Amulet)
                {
                    P(7, 3, m); P(8, 3, m); P(6, 4, m); P(9, 4, m); P(7, 4, t); P(8, 4, Color.Lerp(t, Color.White, 0.4f));
                    P(7, 5, m.Mul(0.8f)); P(8, 5, m.Mul(0.8f));
                }
                break;
        }
    }

    /// <summary>
    /// A watch or bracelet on the wrist, just above the hand. pose: 0 the arm hangs, 1 held out with
    /// a torch (side), 2 raised in a wave (side), 3 hidden.
    /// </summary>
    static void PaintWrist(Canvas c, ClothingDef w, int dir, int y, int pose)
    {
        if (pose == 3) return;
        var m = Hex(w.Main);
        var t = Hex(w.Trim);
        if (w.Style == ClothingDb.Gauntlets)
        {
            // Both hands, plated, with a cuff above.
            void Hand(int x0, int yy, bool cuff)
            {
                for (int x = x0; x <= x0 + 1; x++)
                {
                    if (c.Get(x, yy).A == 0) continue;
                    c.Set(x, yy, x == x0 ? Color.Lerp(m, Color.White, 0.3f) : m);
                    if (cuff && c.Get(x, yy - 1).A > 0) c.Set(x, yy - 1, x == x0 ? t : t.Mul(0.8f));
                }
            }
            if (dir <= 1) { Hand(2, y + 6, true); Hand(12, y + 6, true); }
            else if (pose == 1) Hand(12, y + 3, false);
            else if (pose == 2) Hand(12, y - 1, false);
            else Hand(7, y + 6, true);
            return;
        }
        void Band(int x0, int x1, int yy)
        {
            switch (w.Style)
            {
                case ClothingDb.Watch: c.Set(x0, yy, t); c.Set(x1, yy, m); break;
                case ClothingDb.Bangles: c.Set(x0, yy, m); c.Set(x1, yy, t); c.Set(x0, yy - 1, t); c.Set(x1, yy - 1, m); break;
                case ClothingDb.Charm: c.Set(x0, yy, m); c.Set(x1, yy, m); c.Set(x0, yy + 1, t); break;
                case ClothingDb.Cuff: c.Set(x0, yy, m); c.Set(x1, yy, m); c.Set(x0, yy - 1, t); c.Set(x1, yy - 1, m.Mul(0.8f)); break;
                default: c.Set(x0, yy, m); c.Set(x1, yy, m.Mul(0.85f)); break;
            }
        }
        if (dir <= 1) { Band(2, 3, y + 5); return; }
        if (pose == 1) { c.Set(12, y + 3, w.Style == ClothingDb.Watch ? t : m); return; }
        if (pose == 2) { c.Set(12, y - 1, w.Style == ClothingDb.Watch ? t : m); return; }
        Band(7, 8, y + 5);
    }

    /// <summary>A pack on the back. Behind: the whole pack. Side: sticking out behind. Front: the straps.</summary>
    static void PaintBack(Canvas c, ClothingDef b, int dir, int y, bool behind)
    {
        var pal = ClothPal(b, Color.Transparent);
        string[]? rows = (b.Style, dir) switch
        {
            (ClothingDb.Wings, 0) => behind ? WingsFront : null,
            (ClothingDb.Wings, 1) => behind ? null : WingsBack,
            (ClothingDb.Wings, _) => behind ? WingsSide : null,
            (_, 0) => behind ? PackBehindFront(b.Style) : PackStraps(b.Style),
            (_, 1) => behind ? null : PackBack(b.Style),
            _ => behind ? PackSide(b.Style) : null,
        };
        if (rows != null) c.Ascii(rows, pal, 0, y - 4);
    }

    // Packs: rows start 4 above the shoulders, so a lute's neck or a quiver's arrows can rise past them.
    static string[] PackBack(int style) => style switch
    {
        ClothingDb.Satchel => new[]
        {
            "................", "................", "................", "................",
            "...........n....", "..........n.....", ".........n......", "........n.......",
            ".......n........", "......n.mmmm....", ".....n..mnnm....", "........MMMM....",
        },
        ClothingDb.Basket => new[]
        {
            "................", "................", "................", "................",
            "....nnnnnnnn....", "....mMmMmMmM....", "....MmMmMmMm....", "....mMmMmMmM....",
            "....MmMmMmMm....", "....mMmMmMmM....", ".....MMMMMM.....",
        },
        ClothingDb.Bedroll => new[]
        {
            "................", "................", "................", "...nnnnnnnnnn...",
            "...nNnNnNnNnN...", ".....mmmmmm.....", "....mmnnnnmm....", "....mmmmmmmm....",
            "....mmMnnMmm....", "....mmMnnMmm....", ".....MMMMMM.....",
        },
        ClothingDb.Quiver => new[]
        {
            "...........w.w..", "..........w.w...", "..........nnn...", ".........mmm....",
            "........mmm.....", ".......mmm......", "......mmm.......", ".....mmM........",
            "....mmM.........", "....nM..........",
        },
        ClothingDb.Lute => new[]
        {
            ".........MM.....", "..........m.....", "..........m.....", ".........m......",
            ".........m......", "........m.......", "......mmmm......", ".....mmmmmm.....",
            ".....mmNNmm.....", ".....mmNNmm.....", "......mmmm......",
        },
        _ => new[]
        {
            "................", "................", "................", "................",
            "................", ".....nmmmmn.....", "....mmnnnnmm....", "....mmmmmmmm....",
            "....mmMnnMmm....", "....mmMnnMmm....", ".....MMMMMM.....",
        },
    };

    static string[] PackSide(int style) => style switch
    {
        ClothingDb.Satchel => new[] { "", "", "", "", "", "", "", "", "....mmm.........", "....mnm.........", "....MMM........." },
        ClothingDb.Quiver => new[] { "..w.............", "...w............", "...n............", "...m............", "...m............", "...mm...........", "....m...........", "....mM..........", "....mM..........", },
        ClothingDb.Lute => new[] { "......MM........", ".....m..........", ".....m..........", "....m...........", "....m...........", "...mm...........", "..mmmm..........", "..mmmm..........", "..mNmm..........", "..mmmm..........", "...mm..........." },
        ClothingDb.Bedroll => new[] { "", "", "", "..nnnn..........", "..nNnN..........", "..mmmm..........", "..mnmm..........", "..mmmm..........", "..mnmm..........", "..mmmm..........", "...MM..........." },
        _ => new[] { "", "", "", "", "", "...mmm..........", "..mmnm..........", "..mmmm..........", "..mMnm..........", "..mMmm..........", "...MM..........." },
    };

    /// <summary>From the front, what of the pack rises behind the farmer: a bedroll's ends, arrows, a lute's neck.</summary>
    static string[]? PackBehindFront(int style) => style switch
    {
        ClothingDb.Bedroll => new[] { "", "", "", "..nn........nn..", "..nN........Nn.." },
        ClothingDb.Quiver => new[] { "...........w.w..", "..........w.w...", "..........nnn..." },
        ClothingDb.Lute => new[] { ".....MM.........", "......m.........", "......m........." },
        _ => null,
    };

    static string[]? PackStraps(int style) => style switch
    {
        ClothingDb.Satchel => new[] { "", "", "", "", "....n...........", ".....n..........", "......n.........", ".......n........", "........n.......", ".........n.mmm..", "..........nmnm..", "...........MMM.." },
        ClothingDb.Quiver => new[] { "", "", "", "", "....n...........", ".....n..........", "......n.........", ".......n........", "........n......." },
        ClothingDb.Lute => new[] { "", "", "", "", "...........n....", "..........n.....", ".........n......", "........n.......", ".......n........" },
        _ => new[] { "", "", "", "", "....n......n....", "....n......n....", "....N......N....", "....N......N...." },
    };

    static readonly string[] WingsFront =
    {
        "", "", "", "",
        "ll............ll", "lmm..........mml", "lmmm........mmml", ".lmm........mml.",
        "..lm........ml..", "..lm........ml..", "...l........l...",
    };

    static readonly string[] WingsBack =
    {
        "", "", "", "",
        "ll............ll", "lmmn........nmml", "lmmmn......nmmml", ".lmmmn....nmmml.",
        "..lmmn....nmml..", "..lmn......nml..", "...l........l...",
    };

    static readonly string[] WingsSide =
    {
        "", "", "", "",
        ".l..............", "lmm.............", "lmmm............", ".lmmm...........",
        "..lmm...........", "..lm............", "...l............",
    };
    // ───────────────────────── Capes ─────────────────────────

    /// <summary>
    /// A cloak or cape. Behind (front and side views) it hangs at the back; from behind it covers the back.
    /// The hem swings one way on one step and the other way on the next, trails out behind when walking
    /// sideways, and billows up and out in a jump. over: the pass after the top, for a mantle's fur collar
    /// and the clasp.
    /// </summary>
    static void PaintCape(Canvas c, ClothingDef cape, int dir, int walk, bool air, int y, bool over)
    {
        var pal = ClothPal(cape, Color.Transparent);
        int style = cape.Style;
        if (over)
        {
            if (style == ClothingDb.FurMantle)
            {
                string[] collar = dir switch
                {
                    0 => new[] { "...nNnNnnNnNn...", "..nNnnNnnNnnNn.." },
                    1 => new[] { "...nNnNnnNnNn...", "..nNnnNnnNnnNn.." },
                    _ => new[] { ".....nNnNn......", "....nNnnN......." },
                };
                c.Ascii(collar, pal, 0, y - 1);
            }
            else if (style == ClothingDb.HoodedCape && dir != 0)
            {
                // The hood lies in folds at the nape, over the hair.
                var hood = dir == 1 ? HoodedCapeBack : HoodedCapeSide;
                c.Ascii(hood.Take(2).ToArray(), pal, 0, y - 2);
            }
            else if (dir == 0)
            {
                c.Set(7, y, pal['n']);
                c.Set(8, y, pal['n']);
            }
            return;
        }
        var rows = CapeRows(style, dir);
        int top = style == ClothingDb.HoodedCape && dir != 0 ? y - 2 : y;
        rows = Animate(rows, dir, walk, air, style == ClothingDb.HoodedCape && dir != 0 ? 2 : 0);
        c.Ascii(rows, pal, 0, top);
    }

    /// <summary>Moves the lower part of a cape for a step or a jump. head: rows of hood above the shoulders, which stay put.</summary>
    static string[] Animate(string[] rows, int dir, int walk, bool air, int head)
    {
        int n = rows.Length - head;
        bool longCape = n >= 11;
        var outRows = new List<string>(rows.Length);
        for (int i = 0; i < rows.Length; i++)
        {
            string r = rows[i].PadRight(16, '.');
            int k = i - head; // 0 at the shoulders
            if (k <= 0) { outRows.Add(r); continue; }
            float down = (float)k / Math.Max(1, n - 1); // 0 at the shoulders, 1 at the hem
            int shift = 0;
            if (dir >= 2)
            {
                // Sideways the cape streams out behind (to the left: the farmer faces right).
                float trail = air ? 3 : walk == 0 ? 0 : walk == 1 ? (longCape ? 2 : 1) : (longCape ? 3 : 2);
                shift = -(int)MathF.Round(trail * down * down);
                if (air && k >= n - 2) continue; // blown up: the last rows lift away
            }
            else
            {
                // Front and back the hem swings a pixel or two one way, then the other.
                if (down > 0.5f)
                {
                    float sway = walk == 1 ? 1 : walk == 2 ? -1 : 0;
                    if (longCape) sway *= down > 0.8f ? 2 : 1;
                    shift = (int)sway;
                }
                if (air)
                {
                    if (k == n - 1) continue;          // the hem rises in the jump
                    if (down > 0.55f) r = Flare(r);    // and spreads out
                }
            }
            outRows.Add(Shift(r, shift));
        }
        return outRows.ToArray();
    }

    static string Shift(string r, int s)
    {
        if (s == 0) return r;
        return s > 0 ? new string('.', s) + r[..^s] : r[(-s)..] + new string('.', -s);
    }

    /// <summary>A row one pixel wider on each side, the edge colour carried out.</summary>
    static string Flare(string r)
    {
        int a = r.IndexOfAny("mMnNl".ToCharArray()), b = r.LastIndexOfAny("mMnNl".ToCharArray());
        if (a < 0) return r;
        var ch = r.ToCharArray();
        if (a > 0) ch[a - 1] = ch[a];
        if (b < ch.Length - 1) ch[b + 1] = ch[b];
        return new string(ch);
    }

    static string[] CapeRows(int style, int dir) => (style, dir) switch
    {
        (ClothingDb.ShortCape or ClothingDb.FurMantle, 0) => ShortCapeFront,
        (ClothingDb.ShortCape or ClothingDb.FurMantle, 1) => ShortCapeBack,
        (ClothingDb.ShortCape or ClothingDb.FurMantle, _) => ShortCapeSide,
        (ClothingDb.NightCape, 0) => LongCapeFront,
        (ClothingDb.NightCape, 1) => NightCapeBack,
        (ClothingDb.NightCape, _) => NightCapeSide,
        (ClothingDb.LongCape, 0) => LongCapeFront,
        (ClothingDb.LongCape, 1) => LongCapeBack,
        (ClothingDb.LongCape, _) => LongCapeSide,
        (ClothingDb.HoodedCape, 0) => CloakFront,
        (ClothingDb.HoodedCape, 1) => HoodedCapeBack,
        (ClothingDb.HoodedCape, _) => HoodedCapeSide,
        (ClothingDb.Tattered, 0) => TatteredFront,
        (ClothingDb.Tattered, 1) => TatteredBack,
        (ClothingDb.Tattered, _) => TatteredSide,
        (_, 0) => CloakFront,
        (_, 1) => CloakBack,
        _ => CloakSide,
    };

    static readonly string[] ShortCapeFront =
    {
        "...MMMMMMMMMM...", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", "..m..........m..",
    };

    static readonly string[] ShortCapeBack =
    {
        "...nmmmmmmmmn...", "..mmmmmmmmmmmm..", "..mmmmmmmmmmmm..", "..mmmmmmmmmmmm..", "..mMmmmmmmmmMm..", "..MMmMMmmMMmMM..",
    };

    static readonly string[] ShortCapeSide =
    {
        ".....nmm........", "....mmmm........", "...mmmmm........", "...mmmmm........", "...Mmmmm........", "....MMM.........",
    };

    static readonly string[] LongCapeFront =
    {
        "...MMMMMMMMMM...", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.",
        ".mMMMMMMMMMMMMm.", "mMMMMMMMMMMMMMMm", "mMMMMMMMMMMMMMMm", "mMMMMMMMMMMMMMMm", "mMMMMMMMMMMMMMMm", ".mmmmmmmmmmmmmm.",
    };

    static readonly string[] LongCapeBack =
    {
        "...nmmmmmmmmn...", "..mmmmmmmmmmmm..", "..mmmmmmmmmmmm..", "..mmmmmMmmmmmm..", "..mmmmmMmmmmmm..", ".mmmmmmMmmmmmmm.",
        ".mmmmmmMmmmmmmm.", ".mmmmmMmMmmmmmm.", "mmmmmmMmMmmmmmmm", "mmmmmMmmmMmmmmmm", "MmmmmMmmmmMmmmmM", ".MMMMMMMMMMMMMM.",
    };

    static readonly string[] LongCapeSide =
    {
        ".....nmm........", "....mmmm........", "...mmmmm........", "...mmmmm........", "..mmmmmm........", "..mmmmmm........",
        "..mmmmmm........", ".mmmmmmm........", ".mmmmmmm........", ".mmmmmmm........", ".Mmmmmmm........", "..nnnnnn........",
    };

    // The night cloak: the stars are in it, and a thin new moon.
    static readonly string[] NightCapeBack =
    {
        "...nmmmmmmmmn...", "..mmmmmmmmmmmm..", "..mmnmmmmmmnmm..", "..mmmmmMmmmmmm..", "..mmmmmMmnnmmm..", ".mmnmmmMmmmnmmm.",
        ".mmmmmmMmnnmmmm.", ".mmmmnMmMmmmmnm.", "mmnmmmMmMmmmmmmm", "mmmmmMmmmMmmnmmm", "MmmnmMmmnMmmmmmM", ".MMMMMMMMMMMMMM.",
    };

    static readonly string[] NightCapeSide =
    {
        ".....nmm........", "....mmmm........", "...mnmmm........", "...mmmmm........", "..mmmmnm........", "..mnmmmm........",
        "..mmmmmm........", ".mmmmnmm........", ".mnmmmmm........", ".mmmmmmm........", ".MmmnmMm........", "..MMMMMM........",
    };

    static readonly string[] HoodedCapeBack =
    {
        ".....mmmmmm.....", "....mnnnnnnm....",
        "...nmmmmmmmmn...", "..mmmmmmmmmmmm..", "..mmmmmmmmmmmm..", "..mmmmmMmmmmmm..", "..mmmmmMmmmmmm..",
        "..mmmmmMmmmmmm..", "..mmmmmMmmmmmm..", "..mmmmmMmmmmmm..", "..MmmmmMmmmmmM..", "...MMMMMMMMMM...",
    };

    static readonly string[] HoodedCapeSide =
    {
        "....mmm.........", "....mnm.........",
        ".....nmm........", "....mmmm........", "...mmmmm........", "...mmmmm........", "..mmmmmm........",
        "..mmmmmm........", "..mmmmmm........", "..Mmmmmm........", "..MMmmmm........", "...MMMM.........",
    };

    static readonly string[] TatteredFront =
    {
        "...MMMMMMMMMM...", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.", ".mMMMMMMMMMMMMm.",
        ".mMMMMMMMMMMMMm.", ".m.MMMMMMMMMM.m.", ".m..........m...", "................",
    };

    static readonly string[] TatteredBack =
    {
        "...nmmmmmmmmn...", "..mmmmmmmmmmmm..", "..mmmmmmmmmmmm..", "..mmmmmMmmm.mm..", "..mmmmmMmmmmmm..", "..mm.mmMmmmmmm..",
        "..mmmmmMmmmmmm..", "..mMmmmMmmm.mm..", "..m.mm.Mmm.m.M..", "..m..m..m..m....",
    };

    static readonly string[] TatteredSide =
    {
        ".....nmm........", "....mmmm........", "...mmmmm........", "...mm.mm........", "..mmmmmm........", "..mmmmmm........",
        "..mmm.mm........", "..Mmmmmm........", "..M.mm.m........", "..m..m..........",
    };

    // ───────────────────────── Icons ─────────────────────────

    /// <summary>The picture for an accessory in the wardrobe and the shops: the thing itself, drawn large.</summary>
    static void AccessoryIcon(Canvas c, ClothingDef d, Dictionary<char, Color> pal)
    {
        string[] rows = d.Slot switch
        {
            ClothingSlot.Glasses => d.Style switch
            {
                ClothingDb.Shades => new[] { "", "", "", "", "", "mmmmmmmmmmmmmmmm", ".nnnnnm..mnnnnn.", ".nnnnnm..mnnnnn.", "..nnnm....mnnn..", "", },
                ClothingDb.Monocle => new[] { "", "", "", "", ".....mmmm.......", "....mnnnnm......", "....mnnnnm......", "....mnnnnm......", ".....mmmm.......", "........m.......", ".........m......", "..........m.....", },
                ClothingDb.Goggles => new[] { "", "", "", "", "", "NNmmmmNNNNmmmmNN", "NmnnnnmNNmnnnnmN", "NmnnnnmNNmnnnnmN", "..mmmm....mmmm..", "", },
                ClothingDb.StarGlasses => new[] { "", "", "", "", "...n......n.....", "..mmm....mmm....", "mmmnmmmmmmnmmm..", "..mmm....mmm....", ".m...m..m...m...", "", },
                ClothingDb.HalfMoon => new[] { "", "", "", "", "", "", "m..............m", ".mnnnnmmmmnnnnm.", "..mmmm....mmmm..", "", },
                ClothingDb.SquareGlasses => new[] { "", "", "", "", "", "mmmmmmmmmmmmmmmm", "mnnnnm....mnnnnm", "mnnnnm....mnnnnm", "mmmmmm....mmmmmm", "", },
                _ => new[] { "", "", "", "", "", "..mmmm....mmmm..", "mmnnnnmmmmnnnnmm", ".mnnnnm..mnnnnm.", "..mmmm....mmmm..", "", },
            },
            ClothingSlot.Neck => d.Style switch
            {
                ClothingDb.Scarf => new[] { "", "", "", "..mmmmmmmmmmmm..", ".mMmMmMmMmMmMmm.", "..mmmmmmmmmmmm..", "..........mm....", "..........mm....", "..........mm....", ".........mmmm...", ".........nnnn...", "", },
                ClothingDb.Torc => new[] { "", "", "", "", "....mmmmmmmm....", "...m........m...", "..m..........m..", "..m..........m..", "...m........m...", "....nn....nn....", "", },
                _ => new[] { "", "", "", "..m..........m..", "..m..........m..", "...m........m...", "....m......m....", ".....m....m.....", "......mmmm......",
                    d.Style is ClothingDb.Pendant or ClothingDb.Amulet or ClothingDb.Locket ? ".......nn......." : "",
                    d.Style is ClothingDb.Amulet or ClothingDb.Locket ? "......nnnn......" : "",
                    d.Style == ClothingDb.Amulet ? ".......nn......." : "" },
            },
            ClothingSlot.Wrist => d.Style switch
            {
                ClothingDb.Watch => new[] { "", "", "", "......mmmm......", "......mmmm......", ".....MnnnnM.....", ".....nnNnnn.....", ".....nnnNnn.....", ".....MnnnnM.....", "......mmmm......", "......mmmm......", },
                ClothingDb.Gauntlets => new[] { "", "....l.l.l.......", "....m.m.m.......", "....m.m.m.l.....", "....mmmmm.m.....", "....mMMMMmm.....", "....mmmmmm......", ".....nnnn.......", "....nnnnnn......", "....NNNNNN......", },
                ClothingDb.Bangles => new[] { "", "", "", "", "....mmmmmmmm....", "...n........n...", "...nmmmmmmmmn...", "...m........m...", "....nnnnnnnn....", },
                _ => new[] { "", "", "", "", "....mmmmmmmm....", "...m........m...", "...m........m...", "...m........m...", "....mmmmmmmm....", d.Style == ClothingDb.Charm ? ".....n..n..n...." : "", },
            },
            ClothingSlot.Back => d.Style == ClothingDb.Wings
                ? new[] { "", "", "ll..........ll..", "lmm........mml..", "lmmm......mmml..", ".lmmm....mmml...", "..lmm....mml....", "..lm......ml....", "...l......l....." }
                : PackBack(d.Style).Skip(1).ToArray(),
            _ => CapeRows(d.Style, 1).Take(13).ToArray(),
        };
        c.Ascii(rows, pal, 0, d.Slot == ClothingSlot.Cloak ? 2 : 1);
    }
}
