using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Villagers' cottages in the styles of Europe's regions: German half-timbering, a whitewashed
/// Ukrainian khata under thatch, a Polish highland log house, a Dutch brick house with a stepped
/// gable, a red Nordic board house, an Alpine chalet with its balcony, and Mediterranean stucco
/// under curved clay tiles. All share the old cottage's footprint, and its windows, door and
/// lantern sit in the same places, so the lights at night line up whatever the style.
/// </summary>
public static partial class Sprites
{
    static readonly Rectangle CottageWinL = new(8, 38, 9, 8), CottageWinR = new(49, 38, 9, 8);
    static readonly Color Leafy = Hex(0x4E8A3A), Geranium = Hex(0xD8342C), Whitewash = Hex(0xF7F6F0), WhiteTrim = Hex(0xF2EEE6);

    /// <summary>The little window high in the gable, where one is lit at night; none under a hipped or low roof.</summary>
    static Rectangle? GableWindow(int region) => region switch
    {
        HouseStyles.German => new Rectangle(28, 15, 8, 6),
        HouseStyles.Polish => new Rectangle(28, 25, 8, 5),
        HouseStyles.Dutch => new Rectangle(28, 17, 8, 7),
        HouseStyles.Nordic => new Rectangle(28, 16, 8, 7),
        HouseStyles.Alpine => new Rectangle(29, 13, 6, 5),
        _ => null,
    };

    static Canvas MakeRegionalCottage(int region, int variant, int s, bool glowOnly)
    {
        var c = new Canvas(64, 64);
        var p = Pal[s];
        if (glowOnly)
        {
            foreach (var r in new[] { CottageWinL, CottageWinR })
            {
                c.Rect(r.X, r.Y, r.Width, r.Height, Warm);
                c.Rect(r.X + 1, r.Y + 1, 3, 3, WarmHi);
            }
            if (GableWindow(region) is { } g) c.Rect(g.X + 1, g.Y + 1, g.Width - 2, g.Height - 2, Warm);
            return c;
        }
        switch (region)
        {
            case HouseStyles.German: German(c, variant, s, p); break;
            case HouseStyles.Ukrainian: Ukrainian(c, variant, s, p); break;
            case HouseStyles.Polish: Polish(c, variant, s, p); break;
            case HouseStyles.Dutch: Dutch(c, variant, s, p); break;
            case HouseStyles.Nordic: Nordic(c, variant, s, p); break;
            case HouseStyles.Alpine: Alpine(c, variant, s, p); break;
            default: Mediterranean(c, variant, s, p); break;
        }
        return c;
    }

    // ───────────────────────── Shared pieces ─────────────────────────

    /// <summary>Courses of stone along the bottom.</summary>
    static void Footing(Canvas c, Color light, Color mid, Color dark, int top = 56)
    {
        for (int y = top; y < 64; y++)
            for (int x = 2; x < 62; x++)
                c.Set(x, y, (y - top) % 4 == 3 || (x + (y - top) / 4 * 3) % 6 == 0 ? dark : (x / 6 + y / 4) % 2 == 0 ? mid : light);
    }

    /// <summary>A glazed window with its frame, a glint, a middle bar and, if asked, a cross bar.</summary>
    static void Pane(Canvas c, Rectangle r, Color frame, bool cross = true)
    {
        c.Rect(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2, frame);
        c.Rect(r.X, r.Y, r.Width, r.Height, Glass);
        c.Rect(r.X + 1, r.Y + 1, 3, 2, GlassHi);
        c.VLine(r.X + r.Width / 2, r.Y, r.Bottom - 1, frame);
        if (cross) c.HLine(r.X, r.Right - 1, r.Y + r.Height / 2 - 1, frame);
    }

    /// <summary>A box under the window; flowering except in winter.</summary>
    static void FlowerBox(Canvas c, Rectangle r, Color box, int s, params Color[] flowers)
    {
        c.Rect(r.X - 1, r.Bottom + 1, r.Width + 2, 2, box);
        if (s == 3) return;
        for (int x = r.X - 1, i = 0; x <= r.Right; x++, i++)
            c.Set(x, r.Bottom, i % 2 == 0 ? flowers[i / 2 % flowers.Length] : Leafy);
    }

    /// <summary>A plank door on the door tile, square or round-topped, with a step in front.</summary>
    static void Door(Canvas c, Color frame, Color wood, Color seam, bool arch = false, Color? step = null)
    {
        c.Rect(33, 40, 14, 16, frame);
        c.Rect(35, 42, 10, 14, wood);
        for (int x = 37; x < 45; x += 3) c.VLine(x, 42, 55, seam);
        if (arch)
        {
            // Round off the top corners of the frame and the door.
            foreach (var (x, y) in new[] { (33, 40), (34, 40), (33, 41), (46, 40), (45, 40), (46, 41) }) c.Set(x, y, Color.Transparent);
            foreach (var (x, y) in new[] { (35, 42), (36, 42), (35, 43), (44, 42), (43, 42), (44, 43) }) c.Set(x, y, frame);
        }
        c.Set(43, 49, GoldM);
        c.Rect(32, 56, 16, 2, step ?? StoneLight);
    }

    static void DoorLantern(Canvas c)
    {
        c.Rect(49, 46, 3, 4, Hex(0x3A2A22));
        c.Set(50, 47, WarmHi);
    }

    /// <summary>
    /// Fills a triangle centred on the house, from a point at <paramref name="top"/> to
    /// <paramref name="half"/> pixels either side at <paramref name="bottom"/>.
    /// </summary>
    static void Triangle(Canvas c, int top, int bottom, int half, Func<int, int, Color> fill)
    {
        for (int y = top; y <= bottom; y++)
        {
            int h = (int)MathF.Round((y - top) / (float)Math.Max(1, bottom - top) * half);
            for (int x = 31 - h; x <= 32 + h; x++)
                if (x is >= 0 and < 64) c.Set(x, y, fill(x, y));
        }
    }

    /// <summary>Snow lying along the top of whatever is drawn between two rows: roofs, sills, chimney caps.</summary>
    static void SnowOnTop(Canvas c, int top, int bottom, int depth = 2)
    {
        for (int x = 0; x < 64; x++)
            for (int y = top; y <= bottom; y++)
            {
                if (!c.Has(x, y)) continue;
                int d = depth + (Noise.Hash(x, 3, 88) < 0.3f ? 1 : 0);
                for (int k = 0; k < d && c.Has(x, y + k); k++) c.Set(x, y + k, k == d - 1 ? SnowShade : Snow);
                break;
            }
    }

    /// <summary>A small chimney of the given colours, standing behind the roof.</summary>
    static void ClayChimney(Canvas c, int left, int top, int width, Color light, Color dark, bool snow)
    {
        _chimney = new Point(left + width / 2, top);
        for (int x = left; x < left + width; x++)
            for (int y = top + 1; y < c.H && !c.Has(x, y); y++)
                c.Set(x, y, x == left ? light : x == left + width - 1 ? dark : Color.Lerp(light, dark, 0.35f));
        c.Rect(left - 1, top, width + 2, 2, dark);
        c.HLine(left, left + width - 1, top, Hex(0x2A2226));
        if (snow) c.HLine(left - 1, left + width, top, Snow);
    }

    // ───────────────────────── Germany: half-timbering ─────────────────────────

    static void German(Canvas c, int v, int s, SeasonPalette p)
    {
        var plaster = v == 0 ? Hex(0xF2EEE4) : Hex(0xEBD9A2);
        var shade = v == 0 ? Hex(0xDCD6C8) : Hex(0xD6C283);
        var beam = v == 0 ? Hex(0x4A2E1E) : Hex(0x6A2E22);
        var (rd, rm, rl) = v == 0 ? (Hex(0x8E2F22), Hex(0xB0402C), Hex(0xC95A3E)) : (Hex(0x43363A), Hex(0x584850), Hex(0x6E5C64));

        Footing(c, Hex(0xC47A5E), Hex(0xA8644A), Hex(0x7E4636)); // red sandstone
        Color Wall(int x, int y) => Noise.Hash(x, y, 811) < 0.08f ? shade : plaster;
        for (int y = 30; y < 56; y++)
            for (int x = 4; x < 60; x++) c.Set(x, y, Wall(x, y));

        // The roof: tiled in rows with a scalloped edge to every course.
        PaintGable(c, 0, 63, 2, 30, rd, rm, rl, false);
        for (int y = 5; y < 30; y += 4)
            for (int x = 0; x < 64; x++)
                if (c.Has(x, y) && (x + y) % 4 == 0) c.Set(x, y + 1, rd);
        ClayChimney(c, 45, 1, 5, Hex(0xB0402C), Hex(0x7E2A20), p.Snow);
        // The gable end facing the road is half-timbered too.
        Triangle(c, 9, 29, 22, Wall);
        c.Line(31, 9, 9, 29, beam);
        c.Line(32, 9, 54, 29, beam);
        c.VLine(31, 9, 14, beam); c.VLine(32, 9, 14, beam);
        c.HLine(10, 53, 23, beam);
        c.VLine(19, 23, 29, beam); c.VLine(44, 23, 29, beam);
        c.Line(20, 29, 26, 23, beam); c.Line(43, 29, 37, 23, beam);
        c.Line(24, 23, 30, 21, beam); c.Line(39, 23, 33, 21, beam);
        Pane(c, GableWindow(HouseStyles.German)!.Value, beam);

        // Beams: sill, posts and the crosses under the windows.
        c.Rect(4, 30, 56, 2, beam);
        c.Rect(4, 34, 56, 1, beam);
        c.Rect(4, 49, 56, 2, beam);
        foreach (int x in new[] { 4, 20, 31, 47, 58 }) c.Rect(x, 30, 2, 26, beam);
        foreach (var (x0, x1) in new[] { (6, 19), (49, 57) })
        {
            c.Line(x0, 51, x1, 55, beam);
            c.Line(x0, 55, x1, 51, beam);
        }
        c.Line(22, 35, 30, 48, beam);
        c.Line(30, 35, 22, 48, beam);
        if (p.Snow) SnowOnTop(c, 0, 30, 3);

        foreach (var r in new[] { CottageWinL, CottageWinR })
        {
            Pane(c, r, WhiteTrim);
            FlowerBox(c, r, beam, s, Geranium, Hex(0xF07070));
        }
        Door(c, beam, v == 0 ? Hex(0x2E5A44) : Hex(0x7A3A26), v == 0 ? Hex(0x234536) : Hex(0x5E2A1C), arch: true, step: Hex(0xC47A5E));
        DoorLantern(c);
    }

    // ───────────────────────── Ukraine: the whitewashed khata ─────────────────────────

    static void Ukrainian(Canvas c, int v, int s, SeasonPalette p)
    {
        var (tl, tm, td, th) = v == 0
            ? (Hex(0xC9A458), Hex(0xB08A42), Hex(0x8A6A30), Hex(0xE0C47A))
            : (Hex(0xA89068), Hex(0x8E7650), Hex(0x6E5A3A), Hex(0xC2AC82));
        var trim = v == 0 ? Hex(0x3F6FB8) : Hex(0x3E8A5A);
        var band = v == 0 ? Hex(0x9C5B32) : Hex(0x5B7FA8);

        // A clay ledge along the bottom, and whitewashed walls with a painted band.
        for (int y = 56; y < 64; y++)
            for (int x = 2; x < 62; x++) c.Set(x, y, y == 56 ? Hex(0xC9A47C) : Noise.Hash(x, y, 812) < 0.15f ? Hex(0x9A7650) : Hex(0xB08A62));
        for (int y = 34; y < 56; y++)
            for (int x = 4; x < 60; x++)
                c.Set(x, y, y >= 51 ? (y == 51 ? Color.Lerp(band, Color.Black, 0.25f) : band)
                    : Noise.Hash(x, y, 813) < 0.07f ? Hex(0xE2E4E6) : Whitewash);
        // A little white clay chimney, then the thatch: a hipped roof, deep and rounded at the eaves.
        ClayChimney(c, 40, 0, 5, Whitewash, Hex(0xC8CAD0), p.Snow);
        for (int y = 5; y <= 37; y++)
        {
            float half = 13 + (y - 5) / 32f * 20;
            for (int x = 0; x < 64; x++)
            {
                float dx = MathF.Abs(x + 0.5f - 32);
                if (dx > half) continue;
                if (y > 33 && dx > half - (y - 33) * 1.6f) continue; // rounded corners
                Color col = x < 32 ? tl : tm;
                if (Noise.Hash(x, y / 4, 61) < 0.22f) col = td;
                if (y is 14 or 23) col = td; // where each course is tied on
                if (y <= 8) col = y == 5 ? th : td; // the rolled ridge
                if (y >= 34) col = y == 37 || Noise.Hash(x, y, 62) < 0.15f ? td : th; // cut ends of the straw
                c.Set(x, y, col);
            }
        }
        if (p.Snow) SnowOnTop(c, 0, 37, 4);

        // Windows with painted frames, and folk flowers painted on the wall above them.
        foreach (var r in new[] { CottageWinL, CottageWinR })
        {
            Pane(c, r, trim);
            c.HLine(r.X - 1, r.Right, r.Bottom + 1, trim);
            for (int i = 0, x = r.X - 2; x <= r.Right + 1; x += 2, i++)
                c.Set(x, r.Y - 3 + (i % 2), i % 3 == 0 ? Geranium : i % 3 == 1 ? Hex(0xF2C14E) : Leafy);
            c.Set(r.X + r.Width / 2, r.Bottom + 3, Leafy);
            c.Set(r.X + r.Width / 2 - 1, r.Bottom + 4, Leafy);
            c.Set(r.X + r.Width / 2 + 1, r.Bottom + 4, Leafy);
        }
        Door(c, trim, v == 0 ? Hex(0x5A86C4) : Hex(0x8A5A36), v == 0 ? Hex(0x3F6FB8) : Hex(0x6A4428), step: Hex(0xC9A47C));
        // A painted flower over the door.
        c.Set(39, 37, Geranium); c.Set(40, 37, Geranium); c.Set(39, 36, Hex(0xF2C14E)); c.Set(40, 38, Leafy); c.Set(38, 38, Leafy); c.Set(41, 38, Leafy);
        DoorLantern(c);

        // Hollyhocks by the wall in spring and summer, a sunflower in summer and fall.
        if (s is 0 or 1)
        {
            c.VLine(2, 40, 63, Leafy);
            for (int y = 41; y < 58; y += 3)
            {
                c.Set(1, y + 1, Leafy); c.Set(3, y, Leafy);
                if (s == 1 && y < 52) { c.Set(1, y, Hex(0xE86A9A)); c.Set(3, y + 1, Hex(0xF4A0C0)); c.Set(2, y - 1, Hex(0xE86A9A)); }
            }
        }
        if (s is 1 or 2)
        {
            c.VLine(61, 38, 63, Hex(0x5E7A2E));
            c.Set(60, 48, Leafy); c.Set(59, 47, Leafy); c.Set(62, 52, Leafy); c.Set(63, 51, Leafy);
            var petal = s == 1 ? Hex(0xF2C14E) : Hex(0xD9A030);
            c.Ellipse(61, 36, 3.5f, 3.5f, petal);
            c.Ellipse(61, 36, 1.6f, 1.6f, Hex(0x5A3A1E));
        }
    }

    // ───────────────────────── Poland: a highland log house ─────────────────────────

    static void Polish(Canvas c, int v, int s, SeasonPalette p)
    {
        var (ll, lm, ld) = v == 0 ? (Hex(0xD9A464), Hex(0xBF8A4C), Hex(0x7A4E26)) : (Hex(0xB8875A), Hex(0x9A6E44), Hex(0x5E3E22));
        var (sl, sm, sd) = v == 0 ? (Hex(0x86603E), Hex(0x6E4A32), Hex(0x4A3022)) : (Hex(0x948E86), Hex(0x7A746E), Hex(0x55504C));

        // Walls of squared logs, their ends standing out at the corners.
        for (int y = 32; y < 56; y++)
            for (int x = 4; x < 60; x++)
            {
                int k = (y - 32) % 4;
                c.Set(x, y, k == 3 ? ld : k == 0 ? ll : Noise.Hash(x / 5, (y - 32) / 4, 814) < 0.2f ? Color.Lerp(lm, ld, 0.3f) : lm);
            }
        for (int y = 32; y < 56; y += 4)
            foreach (int x0 in new[] { 1, 60 })
            {
                c.Rect(x0, y, 3, 3, Hex(0xE6BE84));
                c.Set(x0 + 1, y + 1, Color.Lerp(lm, ld, 0.4f));
                c.HLine(x0, x0 + 2, y + 3, ld);
            }
        // A high foundation of fieldstone.
        for (int y = 54; y < 64; y++)
            for (int x = 2; x < 62; x++)
            {
                int bx = (x + (y / 4 % 2) * 3) / 6;
                float n = Noise.Hash(bx, y / 4, 815);
                bool gap = (x + (y / 4 % 2) * 3) % 6 == 0 || y % 4 == 3;
                c.Set(x, y, gap ? StoneDark : n < 0.4f ? Stone : StoneLight);
            }

        // A very steep roof of wooden shingles, laid like scales.
        for (int y = 0; y <= 33; y++)
        {
            int h = (int)MathF.Round(y / 33f * 31) + 1;
            for (int x = 31 - h; x <= 32 + h; x++)
            {
                if (x is < 0 or >= 64) continue;
                int row = y / 3, ry = y % 3, off = row % 2 * 2;
                int sx = (x + off) / 4;
                Color col = ry == 2 ? sd : (x + off) % 4 == 3 ? Color.Lerp(sm, sd, 0.5f) : x < 32 ? sl : sm;
                if (ry != 2 && Noise.Hash(sx, row, 816) < 0.15f) col = Color.Lerp(col, sd, 0.4f);
                c.Set(x, y, col);
            }
        }
        // Below the little hip at the top, the gable is boarded, with a carved sun.
        Triangle(c, 13, 31, 22, (x, y) => (x - 1) % 3 == 0 ? ld : x < 32 ? ll : lm);
        c.Line(31, 13, 9, 31, ld);
        c.Line(32, 13, 54, 31, ld);
        var carve = Hex(0xF0CC90);
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.PI / 4;
            c.Line((int)MathF.Round(31.5f + MathF.Cos(a) * 1.5f), (int)MathF.Round(19 + MathF.Sin(a) * 1.5f),
                (int)MathF.Round(31.5f + MathF.Cos(a) * 3.5f), (int)MathF.Round(19 + MathF.Sin(a) * 3.5f), carve);
        }
        c.Set(31, 19, carve); c.Set(32, 19, carve);
        Pane(c, GableWindow(HouseStyles.Polish)!.Value, WhiteTrim, cross: false);
        c.HLine(0, 63, 33, sd);
        if (p.Snow) SnowOnTop(c, 0, 33, 4);

        foreach (var r in new[] { CottageWinL, CottageWinR })
        {
            Pane(c, r, WhiteTrim);
            // A little carved pediment over the window.
            c.Line(r.X - 1, r.Y - 2, r.X + r.Width / 2, r.Y - 5, ld);
            c.Line(r.Right, r.Y - 2, r.X + r.Width / 2, r.Y - 5, ld);
            c.HLine(r.X - 1, r.Right, r.Bottom + 1, ld);
            if (p.Snow) c.HLine(r.X - 1, r.Right, r.Bottom + 1, Snow);
        }
        Door(c, ld, ll, lm, arch: true, step: StoneLight);
        // Studs in a sun pattern on the door.
        foreach (var (x, y) in new[] { (39, 45), (40, 45), (37, 47), (42, 47), (39, 49), (40, 49) }) c.Set(x, y, Hex(0x4A3022));
        DoorLantern(c);
    }

    // ───────────────────────── The Netherlands: brick and a stepped gable ─────────────────────────

    static void Dutch(Canvas c, int v, int s, SeasonPalette p)
    {
        var (bl, bm, bd, mortar) = v == 0
            ? (Hex(0xA04A36), Hex(0x8A3A2A), Hex(0x74301F), Hex(0xCFC3B0))
            : (Hex(0xC9A26A), Hex(0xB48C54), Hex(0x9A7444), Hex(0xE8DCC6));
        var shutter = v == 0 ? Hex(0x2E6A44) : Hex(0xA8322A);
        Color Brick(int x, int y)
        {
            int row = y / 3;
            if (y % 3 == 2 || (x + row % 2 * 3) % 6 == 0) return mortar;
            float n = Noise.Hash((x + row % 2 * 3) / 6, row, 817);
            return n < 0.25f ? bd : n < 0.85f ? bm : bl;
        }

        // A dark bluestone plinth and brick walls.
        for (int y = 56; y < 64; y++)
            for (int x = 2; x < 62; x++) c.Set(x, y, y == 56 ? Hex(0x6A707A) : (x + y) % 7 == 0 ? Hex(0x3A3E46) : Hex(0x4A4E56));
        for (int y = 30; y < 56; y++)
            for (int x = 4; x < 60; x++) c.Set(x, y, Brick(x, y));

        // The slate roof behind, seen only between the steps of the gable in front of it.
        PaintGable(c, 0, 63, 2, 30, Hex(0x2E3238), Hex(0x3E434C), Hex(0x50565F), false);
        var steps = new[] { (2, 61, 26, 30), (9, 54, 21, 25), (16, 47, 16, 20), (23, 40, 11, 15), (27, 36, 5, 10) };
        foreach (var (x0, x1, y0, y1) in steps)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) c.Set(x, y, Brick(x, y));
        // White stone caps on every step, and a little pointed top.
        foreach (var (x0, x1, y0, _) in steps)
        {
            c.HLine(x0 - 1, x1 + 1, y0 - 1, Hex(0xEDE6DA));
            c.Set(x0 - 1, y0, Hex(0xB9B2A4)); c.Set(x1 + 1, y0, Hex(0xB9B2A4));
        }
        c.Poly(Hex(0xEDE6DA), new Vector2(27, 4), new Vector2(32, 0.5f), new Vector2(37, 4));
        // The hoist beam that carries goods up to the loft.
        c.Rect(30, 4, 4, 2, Hex(0x4A3022));
        c.VLine(33, 6, 8, Hex(0x2A2226));
        Pane(c, GableWindow(HouseStyles.Dutch)!.Value, WhiteTrim);
        // Iron wall anchors.
        foreach (int x in new[] { 12, 51 }) { c.VLine(x, 27, 29, Hex(0x2A2226)); c.Set(x - 1, 28, Hex(0x2A2226)); c.Set(x + 1, 28, Hex(0x2A2226)); }
        if (p.Snow) SnowOnTop(c, 0, 30, 2);

        foreach (var (r, outer) in new[] { (CottageWinL, -1), (CottageWinR, 1) })
        {
            Pane(c, r, WhiteTrim);
            c.HLine(r.X, r.Right - 1, r.Y + 2, WhiteTrim); // small panes
            c.HLine(r.X - 1, r.Right, r.Bottom + 1, WhiteTrim);
            // One shutter on the outside, painted in a diagonal with white.
            int sx = outer < 0 ? r.X - 5 : r.Right + 1;
            for (int y = r.Y - 1; y <= r.Bottom; y++)
                for (int x = sx; x < sx + 4; x++)
                    c.Set(x, y, (x - sx + y) % 4 == 0 ? WhiteTrim : shutter);
        }
        Door(c, WhiteTrim, v == 0 ? Hex(0x2E5A44) : Hex(0x2C3E66), v == 0 ? Hex(0x234536) : Hex(0x22304E), step: Hex(0x6A707A));
        c.Rect(35, 37, 10, 3, Glass); // the fanlight over the door
        c.HLine(34, 45, 36, WhiteTrim);
        DoorLantern(c);
    }

    // ───────────────────────── The North: red boards and white trim ─────────────────────────

    static void Nordic(Canvas c, int v, int s, SeasonPalette p)
    {
        var (wl, wm, wd) = v == 0 ? (Hex(0xB8392F), Hex(0x9E2B25), Hex(0x7A1F1C)) : (Hex(0xE8B85A), Hex(0xD9A441), Hex(0xB8862E));
        Color Board(int x, int y) => x % 4 == 0 ? wd : x % 4 == 1 ? wl : wm;

        Footing(c, StoneLight, Stone, StoneDark);
        for (int y = 30; y < 56; y++)
            for (int x = 4; x < 60; x++) c.Set(x, y, Board(x, y));
        // A roof of dark tiles, or for the second look, living turf that follows the seasons.
        if (v == 0) PaintGable(c, 0, 63, 2, 30, Hex(0x2B2D33), Hex(0x3A3D45), Hex(0x4C505A), false);
        else
        {
            PaintGable(c, 0, 63, 2, 30, p.GrassDark, p.Grass, p.GrassLight, false);
            if (!p.Snow)
                for (int i = 0; i < 14; i++)
                {
                    int x = 6 + (int)(Noise.Hash(i, 1, 818) * 52), y = 8 + (int)(Noise.Hash(i, 2, 818) * 20);
                    if (c.Has(x, y) && Math.Abs(x - 31.5f) < (y - 2) * 1.1f) c.Set(x, y, s == 2 ? Hex(0xC9A456) : p.Flowers[i % p.Flowers.Length]);
                }
        }
        ClayChimney(c, 44, 1, 5, Hex(0xE8E2D6), Hex(0xB9B2A4), p.Snow);
        Triangle(c, 10, 29, 21, Board);
        // White bargeboards along both slopes, and white corner boards.
        c.Line(31, 3, 0, 30, WhiteTrim); c.Line(31, 4, 1, 30, WhiteTrim);
        c.Line(32, 3, 63, 30, WhiteTrim); c.Line(32, 4, 62, 30, WhiteTrim);
        c.HLine(4, 59, 30, WhiteTrim);
        c.Rect(4, 30, 2, 26, WhiteTrim);
        c.Rect(58, 30, 2, 26, WhiteTrim);
        Pane(c, GableWindow(HouseStyles.Nordic)!.Value, WhiteTrim);
        if (p.Snow) SnowOnTop(c, 0, 30, v == 1 ? 5 : 3);

        foreach (var r in new[] { CottageWinL, CottageWinR })
        {
            c.Rect(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4, WhiteTrim);
            Pane(c, r, WhiteTrim);
            c.HLine(r.X - 2, r.Right + 1, r.Bottom + 2, Hex(0xD8D2C6));
        }
        Door(c, WhiteTrim, v == 0 ? Hex(0x2E5A5E) : Hex(0x9E2B25), v == 0 ? Hex(0x234548) : Hex(0x7A1F1C));
        DoorLantern(c);
    }

    // ───────────────────────── The Alps: a chalet with a balcony ─────────────────────────

    static void Alpine(Canvas c, int v, int s, SeasonPalette p)
    {
        var (wl, wm, wd) = v == 0 ? (Hex(0x84583A), Hex(0x6E4628), Hex(0x4E301A)) : (Hex(0xB88456), Hex(0x9A6A3E), Hex(0x6E4A28));
        var plaster = v == 0 ? Whitewash : Hex(0xE2DCCF);
        var (sh1, sh2) = v == 0 ? (Hex(0x2E6A44), WhiteTrim) : (Hex(0xA8322A), WhiteTrim);

        Footing(c, StoneLight, Stone, StoneDark);
        // Plaster below, dark timber above.
        for (int y = 22; y < 56; y++)
            for (int x = 4; x < 60; x++)
                c.Set(x, y, y >= 36 ? (Noise.Hash(x, y, 819) < 0.07f ? Hex(0xD6D0C2) : plaster)
                    : (y - 22) % 3 == 2 ? wd : x < 32 ? wl : wm);
        // A wide, shallow roof with deep eaves.
        if (v == 0) PaintGable(c, 0, 63, 3, 22, Hex(0x4A3424), Hex(0x5E4632), Hex(0x765A40), false);
        else PaintGable(c, 0, 63, 3, 22, Hex(0x5E6068), Hex(0x7A7C84), Hex(0x9496A0), false);
        c.HLine(0, 63, 22, wd);
        c.HLine(0, 63, 23, Color.Lerp(wd, Color.Black, 0.3f));
        Triangle(c, 9, 21, 17, (x, y) => (x - 1) % 3 == 0 ? wd : x < 32 ? wl : wm);
        Pane(c, GableWindow(HouseStyles.Alpine)!.Value, WhiteTrim, cross: false);
        if (p.Snow) SnowOnTop(c, 0, 22, 5);

        // The balcony across the front: boards with little heart cut-outs, and geraniums on the rail.
        for (int y = 29; y <= 35; y++)
            for (int x = 3; x <= 60; x++)
            {
                bool rail = y == 29 || y == 35;
                int k = (x - 3) % 4;
                Color col = rail ? wl : k == 3 ? wd : wm;
                if (!rail && k == 1 && y is 31 or 32) col = Color.Lerp(wd, Color.Black, 0.4f);
                c.Set(x, y, col);
            }
        c.HLine(3, 60, 36, Color.Lerp(wd, Color.Black, 0.35f));
        if (s != 3)
            for (int x = 4; x < 60; x++)
                if (x % 2 == 0) c.Set(x, 28, x % 4 == 0 ? Geranium : Hex(0xF07070));
                else c.Set(x, 28, Leafy);
        else if (p.Snow) c.HLine(3, 60, 28, Snow);

        foreach (var (r, outer) in new[] { (CottageWinL, -1), (CottageWinR, 1) })
        {
            Pane(c, r, wd);
            int sx = outer < 0 ? r.X - 5 : r.Right + 1;
            // A shutter painted in chevrons.
            for (int y = r.Y - 1; y <= r.Bottom; y++)
                for (int x = sx; x < sx + 4; x++)
                    c.Set(x, y, ((y - r.Y + Math.Abs(x - sx - 1)) / 2) % 2 == 0 ? sh1 : sh2);
            FlowerBox(c, r, wd, s, Geranium, Hex(0xF07070));
        }
        Door(c, wd, wl, wm);
        DoorLantern(c);
    }

    // ───────────────────────── The Mediterranean: stucco and curved clay tiles ─────────────────────────

    static void Mediterranean(Canvas c, int v, int s, SeasonPalette p)
    {
        var (st, stShade) = v == 0 ? (Hex(0xF4ECDC), Hex(0xE2D6BE)) : (Hex(0xE6B86E), Hex(0xD09E54));
        var shutter = v == 0 ? Hex(0x3A78B0) : Hex(0x4E8A5E);
        var (tl, tm, td) = (Hex(0xD06E48), Hex(0xB8573A), Hex(0x8E3E28));

        for (int y = 56; y < 64; y++)
            for (int x = 2; x < 62; x++) c.Set(x, y, y == 56 ? stShade : Noise.Hash(x, y, 820) < 0.2f ? Color.Lerp(stShade, Color.Black, 0.12f) : stShade);
        for (int y = 26; y < 56; y++)
            for (int x = 4; x < 60; x++)
            {
                // Plaster with soft patches where it has been mended over the years.
                float n = Noise.Smooth(x / 7f, y / 6f, 821);
                c.Set(x, y, n < 0.3f ? stShade : st);
            }
        ClayChimney(c, 46, 6, 5, st, stShade, p.Snow);
        // A low roof of half-round clay tiles in long rows, their round ends along the eave.
        for (int y = 12; y <= 28; y++)
        {
            int h = 22 + (int)MathF.Round((y - 12) / 16f * 11);
            for (int x = 31 - h; x <= 32 + h; x++)
            {
                if (x is < 0 or >= 64) continue;
                int k = (x + 64) % 4;
                Color col = k == 3 ? td : k == 0 ? tl : tm;
                if ((y - 12) % 5 == 4) col = Color.Lerp(col, td, 0.5f);
                c.Set(x, y, col);
            }
        }
        for (int x = 0; x < 64; x++)
            if ((x + 64) % 4 is 0 or 1 or 2) c.Set(x, 29, (x + 64) % 4 == 1 ? tm : td);
        c.HLine(10, 53, 12, tl);
        if (p.Snow) SnowOnTop(c, 0, 29, 2);

        foreach (var r in new[] { CottageWinL, CottageWinR })
        {
            Pane(c, r, WhiteTrim, cross: false);
            // Louvred shutters either side, folded back.
            foreach (int sx in new[] { r.X - 4, r.Right + 1 })
            {
                if (sx is > 30 and < 47) continue; // not over the door
                for (int y = r.Y - 1; y <= r.Bottom; y++)
                    for (int x = sx; x < sx + 3; x++) c.Set(x, y, y % 2 == 0 ? shutter : Color.Lerp(shutter, Color.Black, 0.25f));
            }
            c.HLine(r.X - 1, r.Right, r.Bottom + 1, WhiteTrim);
        }
        Door(c, stShade, Hex(0x7A4A2A), Hex(0x5E3820), arch: true, step: stShade);
        // Pots by the door, and bougainvillea climbing the corner (bare stems in winter).
        foreach (int px in new[] { 29, 31 })
        {
            c.Rect(px - 1, 52, 3, 4, Hex(0xB8573A));
            c.HLine(px - 1, px + 1, 52, Hex(0xD06E48));
            if (s != 3) { c.Set(px, 51, Leafy); c.Set(px - 1, 50, Leafy); c.Set(px + 1, 50, s == 2 ? Hex(0xE0A040) : Hex(0xE04A8A)); }
        }
        for (int y = 28; y < 56; y++)
        {
            int x = 5 + (int)(MathF.Sin(y * 0.5f) * 1.5f);
            c.Set(x, y, Hex(0x5A3A22));
            if (s == 3) continue;
            if (Noise.Hash(x, y, 822) < 0.6f) c.Set(x + 1, y, y < 44 ? Hex(0xD8388A) : Leafy);
            if (Noise.Hash(x, y, 823) < 0.5f) c.Set(x - 1, y, y < 40 ? Hex(0xE85AA0) : Leafy);
            if (y < 36 && Noise.Hash(x, y, 824) < 0.6f) c.Set(x + 2, y, Hex(0xD8388A));
        }
        DoorLantern(c);
    }
}
