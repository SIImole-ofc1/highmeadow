using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The wild animals of the valley: rabbits, squirrels, songbirds, ducks and deer. All face right.</summary>
public static partial class Sprites
{
    /// <summary>4 frames (sit, nibble, crouch, leap) in two rows: the brown summer coat and the white winter one.</summary>
    public static Sprite Rabbit = null!;
    /// <summary>4 frames: sitting up, running, running, nibbling.</summary>
    public static Sprite Squirrel = null!;
    /// <summary>4 frames: standing, pecking, wings up, wings down.</summary>
    public static Sprite Sparrow = null!;
    /// <summary>3 frames (floating, looking round, dabbling) in two rows: drake and hen.</summary>
    public static Sprite Duck = null!;
    /// <summary>4 frames: alert, grazing, walking, leaping.</summary>
    public static Sprite Deer = null!;
    /// <summary>4 frames: alert, head down (rooting or pawing), trotting, trotting.</summary>
    public static Sprite Boar = null!;

    public const int RabbitW = 13, RabbitH = 11, SquirrelW = 13, SquirrelH = 11, SparrowW = 9, SparrowH = 8;
    public const int DuckW = 14, DuckH = 10, DeerW = 28, DeerH = 25, BoarW = 25, BoarH = 17;

    static void BuildWildlife()
    {
        Rabbit = Sheet("rabbit", RabbitW, RabbitH, 4, 2, (f, row) => MakeRabbit(f, row == 1));
        Squirrel = Sheet("squirrel", SquirrelW, SquirrelH, 4, 1, (f, _) => MakeSquirrel(f));
        Sparrow = Sheet("sparrow", SparrowW, SparrowH, 4, SparrowKinds, (f, kind) => MakeSparrow(f, kind));
        Duck = Sheet("duck", DuckW, DuckH, 3, 2, (f, row) => MakeDuck(f, row == 1));
        Deer = Sheet("deer", DeerW, DeerH, 4, 1, (f, _) => MakeDeer(f));
        Boar = Sheet("boar", BoarW, BoarH, 4, 1, (f, _) => MakeBoar(f));
    }

    static Sprite Sheet(string name, int w, int h, int frames, int rows, Func<int, int, Canvas> make)
    {
        var sheet = new Canvas(w * frames, h * rows);
        for (int row = 0; row < rows; row++)
            for (int f = 0; f < frames; f++)
            {
                var c = make(f, row);
                c.Outline(Outline);
                sheet.Blit(c, f * w, row * h);
            }
        return Bake(sheet, name);
    }

    static Canvas MakeRabbit(int f, bool winter)
    {
        var c = new Canvas(RabbitW, RabbitH);
        Color l = winter ? Hex(0xFFFFFF) : Hex(0xB8916A), m = winter ? Hex(0xE6ECF3) : Hex(0x94704F), d = winter ? Hex(0xB4C0CF) : Hex(0x6C4E37);
        Color tail = Hex(0xF6F2EA), ear = Hex(0xE3A3A0), eye = Hex(0x1E1614), nose = Hex(0xD98A8A);
        switch (f)
        {
            case 0: // sitting, ears up
            case 1: // nibbling: head down, ears laid back
                bool nib = f == 1;
                c.Ball(5.5f, 7, 4.2f, 3.1f, l, m, d);
                c.Rect(7, 9, 3, 1, d); // front paws
                float hy = nib ? 5.6f : 4.6f;
                c.Ball(9, hy, 2.5f, 2.2f, l, m, d);
                if (nib)
                {
                    c.Line(8, 4, 6, 2, m);
                    c.Line(9, 4, 7, 2, l);
                }
                else
                {
                    c.Rect(7, 0, 1, 3, m);
                    c.Rect(9, 0, 1, 3, l);
                    c.Set(9, 1, ear);
                }
                c.Set(10, (int)hy - 1, eye);
                c.Set(11, (int)hy, nose);
                c.Ball(1.8f, 6.5f, 1.4f, 1.3f, tail, tail, Hex(0xD8D0C4));
                break;
            case 2: // gathering for a hop
                c.Ball(5.5f, 7.6f, 4.4f, 2.5f, l, m, d);
                c.Ball(9.4f, 6.2f, 2.4f, 2.1f, l, m, d);
                c.Line(8, 5, 5, 3, m);
                c.Line(9, 5, 6, 3, l);
                c.Set(10, 5, eye);
                c.Set(11, 6, nose);
                c.Ball(1.6f, 7, 1.3f, 1.2f, tail, tail, Hex(0xD8D0C4));
                break;
            default: // stretched out in the air
                c.Ball(6, 5.6f, 5, 2.3f, l, m, d);
                c.Ball(10.4f, 4.4f, 2.2f, 2, l, m, d);
                c.Line(9, 3, 6, 1, m);
                c.Line(10, 3, 7, 1, l);
                c.Set(11, 3, eye);
                c.Line(2, 7, 1, 9, d);  // hind legs kicking back
                c.Line(10, 7, 11, 8, d); // front paws reaching
                c.Ball(1.4f, 4.8f, 1.2f, 1.2f, tail, tail, Hex(0xD8D0C4));
                break;
        }
        return c;
    }

    static Canvas MakeSquirrel(int f)
    {
        var c = new Canvas(SquirrelW, SquirrelH);
        Color l = Hex(0xD7854A), m = Hex(0xB0602F), d = Hex(0x7C3F20), belly = Hex(0xF0DCC0), eye = Hex(0x1E1614);
        switch (f)
        {
            case 0: // sitting up, tail curled behind
            case 3: // nibbling a nut
                Color tl = Hex(0xE8A46A), tm = Hex(0xC97E48), td = Hex(0x93522C);
                c.Ball(3.0f, 5.4f, 2.4f, 3.8f, tl, tm, td);  // tail, a shade paler than the body
                c.Ball(3.8f, 2.0f, 1.8f, 1.5f, tl, tm, td);  // its curl
                c.Ball(7.4f, 7, 2.3f, 2.8f, l, m, d);        // body
                for (int y = 5; y <= 9; y++) c.Set(5, y, d);  // where the body meets the tail
                c.Rect(8, 6, 1, 3, belly);
                c.Ball(8.4f, 3.6f, 1.9f, 1.8f, l, m, d);     // head
                c.Set(7, 1, m);                               // ear
                c.Set(9, 3, eye);
                c.Rect(7, 10, 3, 1, d);                       // feet
                if (f == 3)
                {
                    c.Set(10, 5, Hex(0x8A5A33));
                    c.Set(9, 5, d);
                }
                else c.Set(9, 6, d);
                break;
            default: // bounding along, tail streaming
                bool b = f == 2;
                c.Ball(2.6f, b ? 4.6f : 3.8f, 2.4f, 1.8f, l, m, d);
                c.Ball(6.4f, 6.8f, b ? 3.6f : 3.1f, 1.9f, l, m, d);
                c.Ball(9.8f, 5.6f, 1.8f, 1.6f, l, m, d);
                c.Set(9, 4, m);
                c.Set(10, 5, eye);
                c.Set(7, 8, belly);
                if (b)
                {
                    c.Set(3, 9, d);
                    c.Set(10, 9, d);
                }
                else
                {
                    c.Set(5, 9, d);
                    c.Set(8, 9, d);
                }
                break;
        }
        return c;
    }

    /// <summary>Little birds on the ground, a row each: a house sparrow, a robin with its red breast, and a blue tit.</summary>
    public const int SparrowKinds = 3;

    static Canvas MakeSparrow(int f, int kind = 0)
    {
        var c = new Canvas(SparrowW, SparrowH);
        Color l = Hex(0xB08B62), m = Hex(0x8C6844), d = Hex(0x5E4430), breast = Hex(0xE0CFB2), cap = Hex(0x7A4E34);
        if (kind == 1) (l, m, d, breast, cap) = (Hex(0x9A8460), Hex(0x7A6648), Hex(0x4E4030), Hex(0xE8663A), Hex(0x7A6648));
        else if (kind == 2) (l, m, d, breast, cap) = (Hex(0x8AB060), Hex(0x6A9048), Hex(0x3E5A30), Hex(0xF2D84E), Hex(0x4A7AD0));
        Color beak = Hex(0x3A2A20), eye = Hex(0x120C0A), bar = Hex(0xEADCC4);
        switch (f)
        {
            case 0: // standing
                c.Ball(3.8f, 4.4f, 2.5f, 1.8f, l, m, d);
                c.Ball(4.9f, 5f, 1.4f, 1.1f, breast, breast, Hex(0xC4B294));
                c.Line(1, 3, 2, 4, d);       // tail
                c.Ball(5.6f, 2.6f, 1.5f, 1.4f, cap, cap, d);
                c.Set(6, 3, breast);
                c.Set(6, 2, eye);
                c.Set(7, 3, beak);
                c.Set(3, 4, bar);
                c.Set(3, 6, beak);
                c.Set(5, 6, beak);
                break;
            case 1: // head down, pecking
                c.Ball(3.8f, 4.4f, 2.5f, 1.8f, l, m, d);
                c.Line(1, 2, 2, 3, d);
                c.Ball(5.8f, 4.8f, 1.4f, 1.3f, cap, cap, d);
                c.Set(6, 5, eye);
                c.Set(7, 6, beak);
                c.Set(3, 4, bar);
                c.Set(3, 6, beak);
                c.Set(4, 6, beak);
                break;
            case 2: // wings up
                c.Ball(4, 4.6f, 2.6f, 1.5f, l, m, d);
                c.Line(1, 4, 2, 4, d);
                c.Ball(6, 3.8f, 1.3f, 1.2f, cap, cap, d);
                c.Set(7, 4, beak);
                c.Set(6, 3, eye);
                c.Poly(m, new Vector2(3, 4), new Vector2(5, 4), new Vector2(3, 1), new Vector2(2, 1));
                c.Set(3, 1, l);
                break;
            default: // wings down
                c.Ball(4, 3.6f, 2.6f, 1.5f, l, m, d);
                c.Line(1, 3, 2, 3, d);
                c.Ball(6, 2.8f, 1.3f, 1.2f, cap, cap, d);
                c.Set(7, 3, beak);
                c.Set(6, 2, eye);
                c.Poly(m, new Vector2(3, 4), new Vector2(5, 4), new Vector2(4, 7), new Vector2(3, 7));
                c.Set(4, 4, bar);
                break;
        }
        return c;
    }

    static Canvas MakeDuck(int f, bool hen)
    {
        var c = new Canvas(DuckW, DuckH);
        Color bl = hen ? Hex(0xB08C66) : Hex(0xC4C4BA), bm = hen ? Hex(0x8E6C4C) : Hex(0x9E9E94), bd = hen ? Hex(0x664A34) : Hex(0x6E6E66);
        Color hl = hen ? Hex(0xA4805C) : Hex(0x3F8A52), hm = hen ? Hex(0x80603F) : Hex(0x2C6A3D), hd = hen ? Hex(0x5E4430) : Hex(0x1C4A2A);
        Color bill = hen ? Hex(0xE0903A) : Hex(0xE8C040), chest = hen ? Hex(0x8E6C4C) : Hex(0x7A4A30), eye = Hex(0x120C0A);
        Color speculum = Hex(0x4060B0), tail = hen ? Hex(0x664A34) : Hex(0x2E2E2C);
        if (f == 2)
        {
            // Dabbling: head under, tail up.
            c.Ball(6.5f, 6.6f, 4.8f, 2.4f, bl, bm, bd);
            c.Poly(tail, new Vector2(2, 6), new Vector2(4, 4), new Vector2(3, 2), new Vector2(1, 4));
            c.Set(9, 6, speculum);
            c.Ball(10.8f, 8.2f, 1.6f, 0.9f, hl, hm, hd);
            return c;
        }
        c.Ball(6.2f, 6.8f, 5, 2.3f, bl, bm, bd);              // body on the water
        c.Poly(tail, new Vector2(1, 6), new Vector2(3, 5), new Vector2(2, 4));
        c.Ball(9.2f, 6.4f, 1.8f, 1.6f, chest, chest, bd);     // chest
        c.Set(6, 6, speculum);
        c.Set(7, 6, speculum);
        bool look = f == 1;
        float hx = look ? 9.6f : 10.2f;
        c.Rect((int)hx - 1, 3, 2, 2, hm);                      // neck
        if (!hen) c.Rect((int)hx - 1, 4, 2, 1, Hex(0xF4F4F0)); // the white collar
        c.Ball(hx, 2.4f, 1.9f, 1.7f, hl, hm, hd);
        if (look) c.Set((int)hx - 1, 2, eye);
        else
        {
            c.Set((int)hx + 1, 2, eye);
            c.Rect((int)hx + 2, 3, 2, 1, bill);
        }
        return c;
    }

    static Canvas MakeBoar(int f)
    {
        var c = new Canvas(BoarW, BoarH);
        Color l = Hex(0x8A6A52), m = Hex(0x634A3A), d = Hex(0x3E2C24), bristle = Hex(0x2A1E1A);
        Color snout = Hex(0xB08878), hoof = Hex(0x1E1614), tusk = Hex(0xF6F0E2), eye = Hex(0x120C0A);
        int ground = 16;
        void Leg(int x0, int x1, Color col)
        {
            c.Line(x0, 11, x1, ground - 1, col);
            c.Line(x0 + 1, 11, x1 + 1, ground - 1, col);
            c.Set(x1, ground - 1, hoof);
            c.Set(x1 + 1, ground - 1, hoof);
        }
        // Legs: still, or swinging in a trot.
        int sw = f == 2 ? 1 : f == 3 ? -1 : 0;
        Leg(5, 5 - sw, d);
        Leg(8, 8 + sw, m);
        Leg(14, 14 + sw, d);
        Leg(17, 17 - sw, m);
        // A deep, bristly body, higher at the shoulders.
        c.Ball(11, 8.5f, 8.6f, 4.4f, l, m, d);
        c.Ball(14, 7.4f, 5.4f, 4.2f, l, m, d);
        for (int x = 6; x <= 17; x += 2) c.Set(x, x > 12 ? 3 : 4, bristle);
        for (int x = 7; x <= 16; x += 2) c.Set(x, x > 12 ? 2 : 3, bristle);
        c.HLine(5, 15, 12, d);
        // A curly tail.
        c.Set(2, 6, d);
        c.Set(1, 5, d);
        c.Set(2, 4, d);
        // The head: a long wedge ending in a pink snout, with tusks.
        int hy = f == 1 ? 3 : 0;
        c.Poly(m, new Vector2(17, 4 + hy), new Vector2(21, 6 + hy), new Vector2(23.5f, 9 + hy), new Vector2(23, 12 + hy), new Vector2(17, 12 + hy));
        c.Poly(l, new Vector2(17, 4 + hy), new Vector2(20, 5.5f + hy), new Vector2(19, 8 + hy), new Vector2(17, 8 + hy));
        c.Rect(22, 9 + hy, 2, 3, snout);
        c.Set(23, 10 + hy, d);
        c.Set(21, 11 + hy, tusk);
        c.Set(21, 10 + hy, tusk);
        c.Set(19, 7 + hy, eye);
        c.Poly(d, new Vector2(16, 2 + hy), new Vector2(18, 5 + hy), new Vector2(15.5f, 5 + hy)); // ear
        return c;
    }

    static Canvas MakeDeer(int f)
    {
        var c = new Canvas(DeerW, DeerH);
        Color l = Hex(0xC08C58), m = Hex(0x9C6A3E), d = Hex(0x6E4628), pale = Hex(0xF2E8D8), hoof = Hex(0x2E2018), eye = Hex(0x120C0A);
        Color nose = Hex(0x2E2018);

        // Legs first, so the body sits over their tops.
        void Leg(int x0, int y0, int x1, int y1, Color col)
        {
            c.Line(x0, y0, x1, y1, col);
            c.Line(x0 + 1, y0, x1 + 1, y1, col);
            c.Set(x1, y1, hoof);
            c.Set(x1 + 1, y1, hoof);
        }
        int top = 14, ground = 23;
        switch (f)
        {
            case 3: // leaping
                Leg(6, 13, 1, 17, d);
                Leg(8, 13, 3, 18, m);
                Leg(17, 12, 23, 14, d);
                Leg(16, 13, 21, 16, m);
                c.Ball(12, 11, 7.5f, 3.4f, l, m, d);
                c.Ball(9, 13, 4, 1.4f, pale, pale, Hex(0xD8CCBA));
                c.Poly(m, new Vector2(17, 10), new Vector2(19, 9), new Vector2(22, 4), new Vector2(20, 3));
                c.Ball(22, 3.6f, 2.4f, 2f, l, m, d);
                c.Rect(24, 4, 2, 2, m);
                c.Set(25, 4, nose);
                c.Poly(m, new Vector2(20, 2), new Vector2(19, 0), new Vector2(21, 1));
                c.Set(22, 3, eye);
                c.Rect(3, 8, 2, 2, pale); // the white tail flashes as it runs
                return c;
            case 2: // walking
                Leg(6, top, 5, ground - 1, d);
                Leg(9, top, 10, ground - 1, m);
                Leg(15, top, 16, ground - 1, d);
                Leg(18, top, 17, ground - 1, m);
                break;
            default:
                Leg(6, top, 6, ground - 1, d);
                Leg(9, top, 9, ground - 1, m);
                Leg(15, top, 15, ground - 1, d);
                Leg(18, top, 18, ground - 1, m);
                break;
        }
        c.Ball(12, 11.5f, 7.6f, 3.6f, l, m, d);
        c.Ball(11, 13.6f, 5, 1.3f, pale, pale, Hex(0xD8CCBA));
        c.Set(4, 9, pale);
        c.Set(4, 10, pale);
        if (f == 1)
        {
            // Grazing: neck down to the grass.
            c.Poly(m, new Vector2(16, 9), new Vector2(19, 9), new Vector2(23, 17), new Vector2(20, 18));
            c.Ball(22, 18.4f, 2.2f, 1.9f, l, m, d);
            c.Rect(23, 19, 2, 2, m);
            c.Set(24, 20, nose);
            c.Poly(m, new Vector2(20, 16), new Vector2(18, 14), new Vector2(20, 15));
            c.Set(22, 18, eye);
        }
        else
        {
            c.Poly(m, new Vector2(16, 10), new Vector2(19, 9), new Vector2(22, 4), new Vector2(19, 3));
            c.Ball(21.4f, 3.8f, 2.4f, 2.1f, l, m, d);
            c.Rect(23, 4, 2, 2, m);
            c.Set(24, 4, nose);
            c.Poly(m, new Vector2(19, 2), new Vector2(18, 0), new Vector2(20, 1)); // ears
            c.Poly(d, new Vector2(21, 2), new Vector2(21, 0), new Vector2(22, 1));
            c.Set(22, 3, eye);
        }
        return c;
    }
}
