using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The stone golem: a hulking heap of grey rock with great boulder fists, a small head sunk between
/// its shoulders, and two green eyes glowing under its brow. Moss has grown over its back and head,
/// with tufts of grass and little flowers (pink, yellow, white, blue and violet) that sway as it moves.
/// </summary>
public static partial class Sprites
{
    /// <summary>
    /// Golem frames, facing right: idle 0-3 (breathing, the flowers swaying), walk 4-7, both fists up 8,
    /// the slam 9, lifting a boulder 10, the throw 11, asleep as a mossy mound 12, rising 13-14, and
    /// crumbling 15-17 into a heap of rubble with its flowers still on top.
    /// </summary>
    public static Sprite Golem = null!;
    public const int GolemW = 48, GolemH = 48, GolemFeetX = 22, GolemFrames = 18;
    public const int GolemWalk = 4, GolemWindup = 8, GolemSlam = 9, GolemLift = 10, GolemHurl = 11, GolemSleep = 12, GolemRise = 13, GolemCrumble = 15;

    static readonly Color StoneL = Hex(0xB8B6A8), StoneM = Hex(0x908E82), StoneD = Hex(0x68665D), StoneDeep = Hex(0x4C4A44);
    static readonly Color MossL = Hex(0x93C452), MossM = Hex(0x6C9C3A), MossD = Hex(0x4B7428);
    static readonly Color GrassL = Hex(0xA8DC5A), GrassD = Hex(0x6FA83A);
    static readonly Color GolemEye = Hex(0xCCFF80), GolemCore = Hex(0xA4F060);

    static readonly (Color Petal, Color Heart)[] Blossoms =
    {
        (Hex(0xF48FB4), Hex(0xFFE06A)), (Hex(0xF6D64A), Hex(0xE8873A)), (Hex(0xF6F2E8), Hex(0xF2C94C)),
        (Hex(0x86AEF0), Hex(0xF6F2E8)), (Hex(0xB58AE8), Hex(0xFFE06A)),
    };

    static void BuildGolem()
    {
        var sheet = new Canvas(GolemW * GolemFrames, GolemH);
        for (int f = 0; f < GolemFrames; f++)
        {
            var c = MakeGolem(f);
            c.Outline(Night);
            sheet.Blit(c, f * GolemW, 0);
        }
        Golem = Bake(sheet, "golem");
    }

    /// <summary>Where each part of the golem is in a frame.</summary>
    struct GolemPose
    {
        public Vector2 Body, Head, BackFist, FrontFist, BackShoulder, FrontShoulder;
        public int BackLeg, FrontLeg, BackLift, FrontLift;
        public bool Eyes, Boulder;
        public Vector2 Rock;
    }

    static Canvas MakeGolem(int f)
    {
        var c = new Canvas(GolemW, GolemH);
        if (f >= GolemCrumble + 1) return GolemRubble(c, f - GolemCrumble - 1);
        if (f == GolemSleep) return GolemMound(c);
        int sway = f < 8 ? new[] { 0, 1, 0, -1 }[f % 4] : 0;
        PaintGolem(c, GolemPoseOf(f), sway, f);
        return c;
    }

    /// <summary>Where the golem's body, head, fists and legs are in a frame (the iron golem moves the same way).</summary>
    static GolemPose GolemPoseOf(int f)
    {
        int bob = f < 4 ? new[] { 0, -1, -1, 0 }[f] : f < 8 ? new[] { 0, -1, 0, -1 }[f - 4] : 0;
        var p = new GolemPose
        {
            Body = new(22, 28 + bob), Head = new(30, 15 + bob),
            BackShoulder = new(13, 22 + bob), FrontShoulder = new(31, 23 + bob),
            BackFist = new(10, 36 + bob), FrontFist = new(35, 37 + bob),
            BackLeg = 15, FrontLeg = 25, Eyes = true,
        };
        if (f >= GolemWalk && f < GolemWalk + 4)
        {
            // A heavy, rolling stomp: the legs swap over and the fists swing the other way.
            int k = f - GolemWalk;
            int step = k is 0 or 1 ? 1 : -1;
            p.BackLeg += step * 2;
            p.FrontLeg -= step * 2;
            p.BackLift = k == 1 ? 2 : 0;
            p.FrontLift = k == 3 ? 2 : 0;
            p.BackFist += new Vector2(-step * 2, 0);
            p.FrontFist += new Vector2(step * 2, 0);
        }
        switch (f)
        {
            case GolemWindup:
                // Rearing back with both fists high over its head.
                p.Body = new(21, 27);
                p.Head = new(28, 15);
                p.BackShoulder = new(14, 20);
                p.FrontShoulder = new(29, 21);
                p.BackFist = new(16, 5);
                p.FrontFist = new(29, 3);
                break;
            case GolemSlam:
                // Both fists down on the ground in front, the whole body thrown forward.
                p.Body = new(24, 31);
                p.Head = new(33, 21);
                p.BackShoulder = new(17, 25);
                p.FrontShoulder = new(32, 26);
                p.BackFist = new(32, 42);
                p.FrontFist = new(41, 42);
                p.BackLeg = 13;
                p.FrontLeg = 25;
                break;
            case GolemLift:
                // A boulder torn out of the floor, held high in the front fist.
                p.Body = new(21, 28);
                p.Head = new(29, 16);
                p.FrontShoulder = new(29, 21);
                p.FrontFist = new(25, 9);
                p.Boulder = true;
                p.Rock = new(25, 4);
                break;
            case GolemHurl:
                // The arm flung forward, the boulder gone.
                p.Body = new(24, 29);
                p.Head = new(32, 17);
                p.FrontShoulder = new(33, 23);
                p.FrontFist = new(43, 18);
                p.BackFist = new(12, 37);
                break;
            case GolemRise:
                // Pushing itself up off the floor, eyes still dim.
                p.Body = new(22, 36);
                p.Head = new(29, 27);
                p.BackShoulder = new(13, 31);
                p.FrontShoulder = new(30, 32);
                p.BackFist = new(8, 44);
                p.FrontFist = new(37, 44);
                p.Eyes = false;
                break;
            case GolemRise + 1:
                p.Body = new(22, 31);
                p.Head = new(30, 19);
                p.BackShoulder = new(13, 26);
                p.FrontShoulder = new(31, 27);
                p.BackFist = new(9, 40);
                p.FrontFist = new(36, 41);
                break;
            case GolemCrumble:
                // Cracked through and slumping, its eyes gone dark.
                p.Body = new(21, 33);
                p.Head = new(29, 26);
                p.BackShoulder = new(13, 29);
                p.FrontShoulder = new(29, 30);
                p.BackFist = new(9, 43);
                p.FrontFist = new(35, 43);
                p.Eyes = false;
                break;
        }
        return p;
    }

    static void PaintGolem(Canvas c, GolemPose p, int sway, int f)
    {
        const int ground = GolemH - 1;
        bool crumbling = f == GolemCrumble;

        // The back arm and fist, in shadow behind the body.
        c.Line((int)p.BackShoulder.X, (int)p.BackShoulder.Y, (int)p.BackFist.X, (int)p.BackFist.Y, StoneD, 5);
        c.Ball(p.BackFist.X, p.BackFist.Y, 5, 4.6f, StoneM, StoneD, StoneDeep);

        // Two stubby stone legs, each on a flat slab of a foot.
        void Leg(int x, int lift, Color l, Color m, Color d)
        {
            int top = (int)p.Body.Y + 6, foot = ground - lift;
            c.Rect(x, top, 6, foot - top, m);
            c.VLine(x, top, foot - 1, l);
            c.VLine(x + 5, top, foot - 1, d);
            c.Rect(x - 1, foot - 1, 8, 2, d);
            c.HLine(x - 1, x + 6, foot - 1, m);
        }
        Leg(p.BackLeg, p.BackLift, StoneM, StoneD, StoneDeep);

        // The great round body, mossy over the back, then the front leg in front of it.
        c.Ball(p.Body.X, p.Body.Y, 13.5f, 11.5f, StoneL, StoneM, StoneD);
        MossCap(c, p.Body.X, p.Body.Y, 13.5f, 11.5f, -0.25f, 11 + f);
        Leg(p.FrontLeg, p.FrontLift, StoneL, StoneM, StoneD);

        // Cracks across the body, and a green glow deep in the chest.
        int bx = (int)p.Body.X, by = (int)p.Body.Y;
        c.Line(bx - 5, by - 1, bx - 2, by + 3, StoneDeep);
        c.Line(bx - 2, by + 3, bx - 4, by + 7, StoneDeep);
        c.Line(bx + 6, by + 2, bx + 9, by + 5, StoneDeep);
        if (p.Eyes)
        {
            c.Rect(bx + 2, by + 1, 2, 3, GolemCore);
            c.Set(bx + 2, by + 1, Color.White);
        }
        else c.Rect(bx + 2, by + 1, 2, 3, StoneDeep);
        if (crumbling)
        {
            c.Line(bx - 9, by - 6, bx + 3, by + 9, StoneDeep);
            c.Line((int)p.Head.X - 4, (int)p.Head.Y - 3, (int)p.Head.X + 2, (int)p.Head.Y + 4, StoneDeep);
        }

        // The head, sunk low between the shoulders and jutting forward, with a shadow where it meets
        // the body, a cap of moss, a heavy brow and one glowing eye.
        int hx = (int)p.Head.X, hy = (int)p.Head.Y;
        c.Ball(p.Head.X, p.Head.Y + 1, 7.4f, 6.4f, StoneDeep, StoneDeep, StoneDeep);
        c.Ball(p.Head.X, p.Head.Y, 7, 6.2f, StoneL, StoneM, StoneD);
        MossCap(c, p.Head.X, p.Head.Y, 7, 6.2f, -0.5f, 23 + f);
        c.HLine(hx + 1, hx + 6, hy - 1, StoneDeep);
        c.HLine(hx + 1, hx + 6, hy - 2, StoneD);
        if (p.Eyes)
        {
            c.Rect(hx + 3, hy, 3, 2, GolemEye);
            c.Set(hx + 5, hy, Color.White);
        }
        else c.Rect(hx + 3, hy, 3, 2, StoneDeep);
        c.HLine(hx + 2, hx + 5, hy + 4, StoneDeep); // a grim crack of a mouth

        // Grass along its back and head, swaying.
        Tufts(c, p.Body, 13.5f, 11.5f, new[] { -11, -7, -3, 2 }, sway, 5 + f);

        // Flowers in the moss.
        Bloom(c, p.Body + new Vector2(-8, -9), 0, sway);
        Bloom(c, p.Body + new Vector2(-1, -11), 1, sway);
        Bloom(c, p.Body + new Vector2(6, -9), 2, -sway);
        Bloom(c, p.Body + new Vector2(-12, -3), 3, sway);
        Bloom(c, p.Head + new Vector2(-2, -6), 4, -sway);

        // The front arm and its huge fist, over the body.
        c.Line((int)p.FrontShoulder.X, (int)p.FrontShoulder.Y, (int)p.FrontFist.X, (int)p.FrontFist.Y, StoneM, 6);
        c.Ball(p.FrontShoulder.X, p.FrontShoulder.Y, 5, 4.5f, StoneL, StoneM, StoneD);
        c.Ball(p.FrontFist.X, p.FrontFist.Y, 6, 5.4f, StoneL, StoneM, StoneD);
        MossCap(c, p.FrontShoulder.X, p.FrontShoulder.Y, 5, 4.5f, -0.2f, 31 + f);
        c.Line((int)p.FrontFist.X - 2, (int)p.FrontFist.Y + 1, (int)p.FrontFist.X + 2, (int)p.FrontFist.Y + 1, StoneD); // knuckles
        if (p.Boulder)
        {
            c.Ball(p.Rock.X, p.Rock.Y, 6, 5, StoneL, StoneM, StoneD);
            MossCap(c, p.Rock.X, p.Rock.Y, 6, 5, -0.4f, 41);
        }
    }

    /// <summary>Asleep: a low mound of mossy rock, flowers and all, that you could walk right past.</summary>
    static Canvas GolemMound(Canvas c)
    {
        var body = new Vector2(23, 39);
        c.Ball(10, 43, 5, 4, StoneM, StoneD, StoneDeep);
        c.Ball(36, 43, 6, 4, StoneM, StoneD, StoneDeep);
        c.Ball(body.X, body.Y, 16, 8.5f, StoneL, StoneM, StoneD);
        MossCap(c, body.X, body.Y, 16, 8.5f, 0.05f, 51);
        c.Line(18, 38, 21, 43, StoneDeep);
        c.Line(28, 37, 31, 41, StoneDeep);
        Tufts(c, body, 16, 8.5f, new[] { -12, -7, -2, 3, 9, 13 }, 0, 52);
        Bloom(c, body + new Vector2(-9, -6), 0, 0);
        Bloom(c, body + new Vector2(-2, -8), 1, 0);
        Bloom(c, body + new Vector2(6, -7), 2, 0);
        Bloom(c, body + new Vector2(12, -4), 3, 0);
        Bloom(c, body + new Vector2(-13, -2), 4, 0);
        return c;
    }

    /// <summary>Crumbled: a heap of boulders, then flat rubble, its flowers still growing on top.</summary>
    static Canvas GolemRubble(Canvas c, int k)
    {
        (float X, float Y, float Rx, float Ry)[] rocks = k == 0
            ? new[] { (14f, 40f, 7f, 6f), (27f, 41f, 8f, 6f), (20f, 34f, 6.5f, 5f), (35f, 43f, 5f, 4f), (7f, 44f, 4f, 3f) }
            : new[] { (12f, 44f, 5f, 3f), (22f, 44f, 7f, 3f), (31f, 45f, 5f, 2.4f), (38f, 45f, 3f, 2f), (17f, 41f, 4f, 3f), (27f, 41f, 3.5f, 2.5f) };
        int seed = 60 + k;
        foreach (var (x, y, rx, ry) in rocks)
        {
            c.Ball(x, y, rx, ry, StoneL, StoneM, StoneD);
            MossCap(c, x, y, rx, ry, -0.3f, seed++);
        }
        var top = k == 0 ? new Vector2(20, 34) : new Vector2(22, 43);
        Bloom(c, top + new Vector2(-6, k == 0 ? 2 : -1), 0, 0);
        Bloom(c, top + new Vector2(1, k == 0 ? -4 : -3), 1, 0);
        Bloom(c, top + new Vector2(8, k == 0 ? 4 : -1), 3, 0);
        if (k == 1) Bloom(c, top + new Vector2(-12, 0), 2, 0);
        for (int i = 0; i < 4; i++) c.Line((int)top.X - 9 + i * 6, (int)top.Y + (k == 0 ? 3 : 0), (int)top.X - 9 + i * 6, (int)top.Y + (k == 0 ? 0 : -3), i % 2 == 0 ? GrassL : GrassD);
        return c;
    }

    /// <summary>Recolours the top of a stone shape with patchy moss: everything above a ragged line across it.</summary>
    static void MossCap(Canvas c, float cx, float cy, float rx, float ry, float cut, int seed)
    {
        for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
            for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
            {
                if (!c.Has(x, y)) continue;
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy > 1) continue;
                float edge = cut + (Noise.Hash(x, 0, seed) - 0.5f) * 0.35f;
                if (dy > edge) continue;
                // Lit from the top left, darker toward the bottom edge of the moss.
                float shade = -dx * 0.5f - dy * 0.6f;
                var col = dy > edge - 0.12f ? MossD : shade > 0.35f ? MossL : MossM;
                if (Noise.Hash(x, y, seed + 7) > 0.88f) col = MossL;
                c.Set(x, y, col);
            }
    }

    /// <summary>Little blades of grass standing up off the top of a shape, leaning with the sway.</summary>
    static void Tufts(Canvas c, Vector2 at, float rx, float ry, int[] offsets, int sway, int seed)
    {
        foreach (int ox in offsets)
        {
            float k = ox / rx;
            if (MathF.Abs(k) >= 1) continue;
            int x = (int)at.X + ox, y = (int)(at.Y - ry * MathF.Sqrt(1 - k * k));
            // A little clump: three short blades of two greens, the tallest only three pixels.
            int h = 1 + (int)(Noise.Hash(ox, 3, seed) * 2);
            c.Line(x, y, x + sway, y - h - 1, GrassL);
            c.Line(x - 1, y, x - 1, y - h, GrassD);
            c.Line(x + 1, y, x + 1 + (sway > 0 ? 1 : 0), y - h + 1, GrassD);
        }
    }

    /// <summary>A tiny five-petal flower on a stem.</summary>
    static void Bloom(Canvas c, Vector2 at, int kind, int sway)
    {
        var (petal, heart) = Blossoms[kind % Blossoms.Length];
        int x = (int)at.X + sway, y = (int)at.Y;
        c.Set(x - sway, y + 2, GrassD);
        c.Set(x, y + 1, GrassD);
        c.Set(x - 1, y, petal);
        c.Set(x + 1, y, petal);
        c.Set(x, y - 1, petal);
        c.Set(x - 1, y - 1, petal);
        c.Set(x + 1, y - 1, petal);
        c.Set(x, y, heart);
    }
}
