using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The iron golem: a boxy furnace of riveted plate, square-shouldered, with great cube fists and a small
/// box of a head with a visor slit and two red eyes. Its chest is a grate with fire behind it, a short
/// smokestack stands up off its back, rust runs from the rivets, and molten iron drips from its seams.
/// It moves exactly like the stone golem, frame for frame, so it uses the same frame numbers.
/// </summary>
public static partial class Sprites
{
    public static Sprite IronGolem = null!;

    static readonly Color GIronL = Hex(0xB4BCC8), GIronM = Hex(0x7C8694), GIronD = Hex(0x4E5664), GIronDeep = Hex(0x2E333C);
    static readonly Color RustL = Hex(0xC07444), RustM = Hex(0x8C4A2A);
    static readonly Color MoltenL = Hex(0xFFE27A), Molten = Hex(0xFF9A2E), MoltenD = Hex(0xD0481A), IronEye = Hex(0xFF3A2A);

    static void BuildIronGolem()
    {
        var sheet = new Canvas(GolemW * GolemFrames, GolemH);
        for (int f = 0; f < GolemFrames; f++)
        {
            var c = MakeIronGolem(f);
            c.Outline(Night);
            sheet.Blit(c, f * GolemW, 0);
        }
        IronGolem = Bake(sheet, "iron golem");
    }

    static Canvas MakeIronGolem(int f)
    {
        var c = new Canvas(GolemW, GolemH);
        if (f >= GolemCrumble + 1) return IronScrap(c, f - GolemCrumble - 1);
        if (f == GolemSleep) return IronSlumped(c);
        PaintIronGolem(c, GolemPoseOf(f), f);
        return c;
    }

    /// <summary>A box of plate: lit along the top and left, dark along the bottom and right.</summary>
    static void Plate(Canvas c, int x, int y, int w, int h, Color l, Color m, Color d)
    {
        c.Rect(x, y, w, h, m);
        c.HLine(x, x + w - 1, y, l);
        c.VLine(x, y, y + h - 1, l);
        c.HLine(x, x + w - 1, y + h - 1, d);
        c.VLine(x + w - 1, y + 1, y + h - 1, d);
    }

    /// <summary>A rivet: a bright head with a dark shadow under it, and now and then a streak of rust below.</summary>
    static void Rivet(Canvas c, int x, int y, bool rust = false)
    {
        c.Set(x, y, GIronL);
        c.Set(x, y + 1, GIronDeep);
        if (rust)
        {
            c.Set(x, y + 2, RustM);
            c.Set(x, y + 3, RustM);
        }
    }

    /// <summary>A drop of molten iron hanging from a seam: a thread of orange with a bright bead at the end.</summary>
    static void Drip(Canvas c, int x, int y, int len)
    {
        for (int i = 0; i < len; i++) c.Set(x, y + i, i == 0 ? MoltenD : Molten);
        c.Set(x, y + len, MoltenL);
    }

    static void PaintIronGolem(Canvas c, GolemPose p, int f)
    {
        const int ground = GolemH - 1;
        bool hot = p.Eyes, cracked = f == GolemCrumble;
        int bx = (int)p.Body.X, by = (int)p.Body.Y;

        // The back arm: a dark iron girder down to a cube of a fist.
        c.Line((int)p.BackShoulder.X, (int)p.BackShoulder.Y, (int)p.BackFist.X, (int)p.BackFist.Y, GIronDeep, 5);
        Plate(c, (int)p.BackFist.X - 5, (int)p.BackFist.Y - 4, 10, 9, GIronM, GIronD, GIronDeep);

        // Square legs on flat iron feet.
        void Leg(int x, int lift, Color l, Color m, Color d)
        {
            int top = by + 6, foot = ground - lift;
            Plate(c, x, top, 7, foot - top - 1, l, m, d);
            c.HLine(x + 1, x + 5, top + (foot - top) / 2, d);          // a knee joint
            Plate(c, x - 1, foot - 2, 9, 3, l, m, d);
        }
        Leg(p.BackLeg, p.BackLift, GIronM, GIronD, GIronDeep);

        // The smokestack on its back, glowing inside.
        Plate(c, bx - 9, by - 17, 5, 7, GIronM, GIronD, GIronDeep);
        c.HLine(bx - 10, bx - 4, by - 17, GIronL);
        if (hot) c.HLine(bx - 8, bx - 6, by - 17, Molten);

        // The body: a great box, wider at the shoulders than at the hips, banded with plates and rivets.
        var top = by - 11;
        c.Poly(GIronM, new Vector2(bx - 13, top), new Vector2(bx + 13, top), new Vector2(bx + 10, by + 10), new Vector2(bx - 10, by + 10));
        c.Line(bx - 13, top, bx - 10, by + 9, GIronL);
        c.HLine(bx - 13, bx + 12, top, GIronL);
        c.Line(bx + 12, top + 1, bx + 9, by + 9, GIronD);
        c.HLine(bx - 10, bx + 9, by + 9, GIronD);
        c.Poly(GIronD, new Vector2(bx + 7, top + 1), new Vector2(bx + 12, top + 1), new Vector2(bx + 9, by + 9), new Vector2(bx + 6, by + 9));
        // Seams between the plates.
        c.HLine(bx - 12, bx + 11, by - 3, GIronDeep);
        c.HLine(bx - 12, bx + 11, by - 2, GIronL);
        c.VLine(bx - 4, top + 1, by - 4, GIronDeep);
        c.VLine(bx - 3, top + 1, by - 4, GIronL);
        foreach (var (rx, ry, rust) in new[] { (-11, -9, false), (-6, -9, true), (3, -9, false), (9, -9, false), (-10, 0, false), (-6, 6, true), (8, 1, false) })
            Rivet(c, bx + rx, by + ry, rust);
        // A patch of rust low on the belly.
        c.Set(bx - 8, by + 4, RustM); c.Set(bx - 7, by + 4, RustL); c.Set(bx - 7, by + 5, RustM); c.Set(bx - 9, by + 6, RustM);

        // The furnace grate in its chest: bars with fire behind them, and iron dripping from under it.
        int gx = bx, gy = by - 1;
        c.Rect(gx - 1, gy - 1, 10, 8, GIronDeep);
        for (int i = 0; i < 3; i++)
        {
            var glow = hot ? (i == 1 ? MoltenL : Molten) : Hex(0x5A2A22);
            c.HLine(gx, gx + 7, gy + i * 2, glow);
            c.HLine(gx, gx + 7, gy + i * 2 + 1, hot ? MoltenD : GIronDeep);
        }
        c.VLine(gx + 2, gy, gy + 5, GIronD);
        c.VLine(gx + 5, gy, gy + 5, GIronD);
        if (hot) Drip(c, gx + 3 + f % 3, gy + 7, 1 + (f * 3 + 1) % 4);
        if (cracked)
        {
            c.Line(bx - 11, top + 2, bx + 2, by + 8, GIronDeep);
            c.Line(bx - 10, top + 3, bx + 3, by + 8, Molten);
        }

        Leg(p.FrontLeg, p.FrontLift, GIronL, GIronM, GIronD);
        if (hot && f % 4 == 1) Drip(c, p.FrontLeg + 6, by + 8, 2);

        // The head: a small box sunk between the shoulders, a visor slit with two red eyes, a grille for a mouth.
        int hx = (int)p.Head.X, hy = (int)p.Head.Y;
        c.Rect(hx - 6, hy - 4, 13, 11, GIronDeep);
        Plate(c, hx - 6, hy - 5, 13, 11, GIronL, GIronM, GIronD);
        c.HLine(hx - 5, hx + 5, hy - 5, GIronL);
        c.Rect(hx - 1, hy - 1, 8, 3, GIronDeep);                     // the visor slit
        if (hot)
        {
            c.Rect(hx + 1, hy - 1, 2, 2, IronEye);
            c.Rect(hx + 4, hy - 1, 2, 2, IronEye);
            c.Set(hx + 2, hy - 1, Hex(0xFFD0B0));
            c.Set(hx + 5, hy - 1, Hex(0xFFD0B0));
        }
        else
        {
            c.Rect(hx + 1, hy, 2, 1, Hex(0x5A2A22));
            c.Rect(hx + 4, hy, 2, 1, Hex(0x5A2A22));
        }
        for (int gx2 = hx; gx2 <= hx + 5; gx2 += 2) c.VLine(gx2, hy + 3, hy + 4, GIronDeep);   // the grille
        Rivet(c, hx - 4, hy - 3);
        Rivet(c, hx - 4, hy + 2, true);
        // Two bolts standing up off the top like stubby horns.
        c.Rect(hx - 3, hy - 7, 2, 2, GIronD);
        c.Rect(hx + 3, hy - 7, 2, 2, GIronD);
        c.Set(hx - 3, hy - 7, GIronL);
        c.Set(hx + 3, hy - 7, GIronL);

        // The front arm: a shoulder plate, a girder of an arm with a piston along it, and a huge cube fist.
        c.Line((int)p.FrontShoulder.X, (int)p.FrontShoulder.Y, (int)p.FrontFist.X, (int)p.FrontFist.Y, GIronD, 6);
        c.Line((int)p.FrontShoulder.X, (int)p.FrontShoulder.Y - 1, (int)p.FrontFist.X, (int)p.FrontFist.Y - 1, GIronM, 3);
        c.Line((int)p.FrontShoulder.X - 1, (int)p.FrontShoulder.Y - 2, (int)p.FrontFist.X - 1, (int)p.FrontFist.Y - 2, GIronL);
        int sx = (int)p.FrontShoulder.X, sy = (int)p.FrontShoulder.Y;
        Plate(c, sx - 6, sy - 5, 12, 9, GIronL, GIronM, GIronD);
        c.HLine(sx - 5, sx + 4, sy - 1, GIronDeep);
        Rivet(c, sx - 4, sy - 4);
        Rivet(c, sx + 3, sy - 4);
        int fx = (int)p.FrontFist.X, fy = (int)p.FrontFist.Y;
        Plate(c, fx - 6, fy - 5, 12, 11, GIronL, GIronM, GIronD);
        for (int k = 0; k < 3; k++) c.VLine(fx - 2 + k * 3, fy - 4, fy - 2, GIronD);      // the knuckles
        c.HLine(fx - 5, fx + 4, fy + 1, GIronDeep);
        Rivet(c, fx - 4, fy + 2);
        Rivet(c, fx + 3, fy + 2, true);
        if (hot && f is < 8 or GolemLift or GolemWindup) Drip(c, fx - 1 + f % 2 * 3, fy + 6, 1 + f % 3);

        // Lifting: a glowing lump of molten slag held high, cracked and crusted.
        if (p.Boulder)
        {
            c.Ball(p.Rock.X, p.Rock.Y, 6, 5, MoltenL, Molten, MoltenD);
            c.Line((int)p.Rock.X - 4, (int)p.Rock.Y - 1, (int)p.Rock.X - 1, (int)p.Rock.Y + 2, GIronDeep);
            c.Line((int)p.Rock.X + 1, (int)p.Rock.Y - 3, (int)p.Rock.X + 4, (int)p.Rock.Y, GIronDeep);
            c.Set((int)p.Rock.X - 2, (int)p.Rock.Y - 3, Color.White);
        }
    }

    /// <summary>Asleep: slumped down on its knees, cold, a dull red glimmer behind the grate, the eyes dark.</summary>
    static Canvas IronSlumped(Canvas c)
    {
        const int g = GolemH - 1;
        Plate(c, 4, g - 8, 11, 9, GIronM, GIronD, GIronDeep);          // the back fist on the floor
        c.Poly(GIronM, new Vector2(10, g - 22), new Vector2(36, g - 22), new Vector2(34, g), new Vector2(12, g));
        c.HLine(10, 35, g - 22, GIronL);
        c.Line(10, g - 22, 12, g - 1, GIronL);
        c.Poly(GIronD, new Vector2(31, g - 21), new Vector2(36, g - 21), new Vector2(34, g), new Vector2(30, g));
        c.HLine(11, 34, g - 14, GIronDeep);
        c.HLine(11, 34, g - 13, GIronL);
        foreach (var (x, y, rust) in new[] { (13, g - 20, true), (19, g - 20, false), (27, g - 20, true), (14, g - 10, false) }) Rivet(c, x, y, rust);
        c.Rect(21, g - 11, 9, 6, GIronDeep);
        for (int i = 0; i < 3; i++) c.HLine(22, 28, g - 10 + i * 2, Hex(0x5A2A22));
        Plate(c, 6, g - 27, 9, 6, GIronM, GIronD, GIronDeep);           // the smokestack, cold
        // The head bowed forward onto its chest, and the front fist resting on the floor.
        Plate(c, 30, g - 18, 12, 10, GIronL, GIronM, GIronD);
        c.Rect(34, g - 13, 7, 2, GIronDeep);
        Plate(c, 34, g - 9, 12, 10, GIronL, GIronM, GIronD);
        for (int k = 0; k < 3; k++) c.VLine(37 + k * 3, g - 8, g - 6, GIronD);
        c.Set(16, g - 3, RustL); c.Set(17, g - 3, RustM); c.Set(16, g - 2, RustM);
        return c;
    }

    /// <summary>Beaten: a heap of plates and bolts, then scrap spread flat, still glowing where the furnace was.</summary>
    static Canvas IronScrap(Canvas c, int k)
    {
        const int g = GolemH - 1;
        (int X, int Y, int W, int H)[] plates = k == 0
            ? new[] { (6, g - 9, 12, 9), (17, g - 13, 14, 13), (30, g - 8, 11, 8), (12, g - 18, 10, 7), (24, g - 19, 9, 7) }
            : new[] { (4, g - 5, 11, 5), (15, g - 6, 13, 6), (29, g - 5, 12, 5), (39, g - 3, 6, 3), (20, g - 10, 9, 5) };
        foreach (var (x, y, w, h) in plates)
        {
            Plate(c, x, y, w, h, GIronL, GIronM, GIronD);
            Rivet(c, x + 2, y + 1);
            if (w > 10) Rivet(c, x + w - 3, y + 1, true);
        }
        // The grate, still glowing a little, and a puddle of cooling iron.
        int gx = k == 0 ? 19 : 17, gy = k == 0 ? g - 9 : g - 4;
        c.Rect(gx, gy, 8, 4, GIronDeep);
        c.HLine(gx + 1, gx + 6, gy + 1, Molten);
        c.HLine(gx + 1, gx + 6, gy + 3, MoltenD);
        c.HLine(gx - 3, gx + 10, g, MoltenD);
        c.HLine(gx - 1, gx + 7, g, Molten);
        c.Set(gx + 3, g, MoltenL);
        // The head, lying on its side, its eyes out.
        int hx = k == 0 ? 31 : 33, hy = k == 0 ? g - 16 : g - 9;
        Plate(c, hx, hy, 10, 8, GIronL, GIronM, GIronD);
        c.Rect(hx + 3, hy + 3, 5, 2, GIronDeep);
        return c;
    }
}
