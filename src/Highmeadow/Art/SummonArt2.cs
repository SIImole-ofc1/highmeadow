using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The hive empress, the mole tyrant, the storm roc, the moon moth and the mountain yeti (see <c>SummonArt.cs</c>).</summary>
public static partial class Sprites
{
    public const int BeeW = 54, BeeH = 46, MoleW = 60, MoleH = 42, RocW = 64, RocH = 50, MothW = 64, MothH = 48, YetiW = 50, YetiH = 62;

    // ---------------------------------------------------------------- the hive empress

    static readonly Color BeeGold = Hex(0xFFD24A), BeeGoldM = Hex(0xE8A82A), BeeGoldD = Hex(0xB07418), BeeBlack = Hex(0x2C2018), BeeBlackL = Hex(0x4A3A2A);
    static readonly Color BeeFuzz = Hex(0xD89A3A), BeeFuzzL = Hex(0xF2C060), BeeEye = Hex(0x5A1E1A), BeeEyeL = Hex(0xA84A3A);
    static readonly Color WingL = Hex(0xF4FAFF), WingM = Hex(0xCCE2F4), WingVein = Hex(0x8AA8C8), Stinger = Hex(0x1A1410), Jelly = Hex(0xFFE9A0);

    /// <summary>A striped ball: the shading of a ball, with dark bands across it every few pixels.</summary>
    static void Striped(Canvas c, float cx, float cy, float rx, float ry, int band, Color l, Color m, Color d, Color stripe, Color stripeL)
    {
        for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy > 1) continue;
                float lit = -(dx * 0.6f + dy * 0.8f);
                bool dark = ((int)MathF.Floor((x - (cx - rx)) / band) & 1) == 1;
                c.Set(x, y, dark ? (lit > 0.4f ? stripeL : stripe) : lit > 0.4f ? l : lit < -0.3f ? d : m);
            }
    }

    /// <summary>A translucent wing: a pale oval with veins, its tip at (tx, ty).</summary>
    static void BeeWing(Canvas c, float rootX, float rootY, float tipX, float tipY, float width)
    {
        var along = new Vector2(tipX - rootX, tipY - rootY);
        var side = Vector2.Normalize(new Vector2(-along.Y, along.X)) * width;
        var mid = new Vector2(rootX, rootY) + along * 0.55f;
        c.Poly(WingM, new Vector2(rootX, rootY), mid + side, new Vector2(tipX, tipY), mid - side * 0.6f);
        c.Poly(WingL, new Vector2(rootX, rootY), mid + side * 0.6f, new Vector2(tipX, tipY), mid);
        c.Line(R(rootX), R(rootY), R(tipX), R(tipY), WingVein);
        c.Line(R(mid.X), R(mid.Y), R(mid.X + side.X * 0.8f), R(mid.Y + side.Y * 0.8f), WingVein);
    }

    /// <summary>
    /// A giant crowned bee, hovering: a great striped body with a black stinger, a fuzzy golden middle, a dark head
    /// with big red-brown eyes, antennae and a little gold crown, and two pairs of glassy wings beating. It curls its
    /// stinger under (6) and dives with it out (7), curls it forward to loose a fan of stingers (8), rests on the
    /// ground with its wings folded (9) as it comes down, and ends on its back with its legs curled.
    /// </summary>
    static Canvas MakeBee(int f)
    {
        var c = new Canvas(BeeW, BeeH);
        var s = new Stance(f);
        const int g = BeeH - 1;
        if (s.Dead)
        {
            Striped(c, 22, g - 8, 13, 8, 4, BeeGold, BeeGoldM, BeeGoldD, BeeBlack, BeeBlackL);
            c.Ball(37, g - 8, 7, 7, BeeFuzzL, BeeFuzz, BeeGoldD);
            c.Ball(45, g - 6, 5, 5, BeeBlackL, BeeBlack, BeeBlack);
            for (int i = 0; i < 3; i++) Limb(c, new Vector2(33 + i * 3, g - 14), new Vector2(31 + i * 3, g - 19), new Vector2(34 + i * 3, g - 22), BeeBlack, BeeBlackL, 1);
            BeeWing(c, 30, g - 4, 14, g, 3);
            c.Set(46, g - 7, Hex(0x2A0A0A));
            return c;
        }
        bool up = s.F % 2 == 0;
        float drop = s.Sleep ? 12 : s.Rise ? 6 : s.Dying ? 9 : 0;
        float ax = 17, ay = 23 + drop + s.Bob, tx = 31, ty = 21 + drop + s.Bob, hx = 41, hy = 22 + drop + s.Bob;
        if (s.Strike) { ax += 4; ay -= 4; tx += 4; hx += 5; hy += 2; ty += 1; }
        if (s.Hurt) { hy -= 3; ay += 2; }
        bool curl = s.Windup || s.Cast;

        // The far pair of wings, beating behind it (folded flat back when it rests).
        if (s.Sleep || s.Dying) BeeWing(c, tx - 2, ty - 6, ax - 10, ay - 4, 3);
        else BeeWing(c, tx - 1, ty - 6, up ? tx - 14 : tx - 18, up ? 1 : ty + 2, 5);

        // The body: striped, with the stinger at its tip; curled under and forward when it gathers itself or casts.
        if (curl)
        {
            Striped(c, ax + 4, ay + 6, 12, 9, 4, BeeGold, BeeGoldM, BeeGoldD, BeeBlack, BeeBlackL);
            c.Line(R(ax + 12), R(ay + 13), R(ax + 18), R(ay + 18), Stinger, 2);
            c.Set(R(ax + 19), R(ay + 19), Stinger);
        }
        else
        {
            Striped(c, ax, ay, 13, 10, 4, BeeGold, BeeGoldM, BeeGoldD, BeeBlack, BeeBlackL);
            c.Line(R(ax - 12), R(ay + 3), R(ax - 17), R(ay + (s.Strike ? 2 : 6)), Stinger, 2);
            c.Set(R(ax - 18), R(ay + (s.Strike ? 2 : 7)), Stinger);
        }

        // Legs dangling under the middle, or standing on the ground as it rests.
        for (int i = 0; i < 3; i++)
        {
            float lx = tx - 3 + i * 4, ly = ty + 6;
            var foot = s.Sleep ? new Vector2(lx - 2 + i, g) : new Vector2(lx - 2 + i * 0.5f + (s.Strike ? 5 : 0), ly + 10 - (i == 1 ? 1 : 0));
            Limb(c, new Vector2(lx, ly), new Vector2(lx + 2, (ly + foot.Y) / 2), foot, BeeBlack, BeeBlackL, 1);
        }

        // The fuzzy middle and the head.
        c.Ball(tx, ty, 8, 8, BeeFuzzL, BeeFuzz, BeeGoldD);
        for (int i = 0; i < 9; i++) c.Set(R(tx - 6 + i * 1.6f), R(ty - 8 + (i % 2)), BeeFuzzL);
        c.Ball(hx, hy, 6, 6, BeeBlackL, BeeBlack, BeeBlack);
        // The big eye.
        c.Ellipse(hx + 1.5f, hy - 1, 3.4f, 4.4f, BeeEye);
        c.Ellipse(hx + 1, hy - 2, 1.6f, 2, BeeEyeL);
        if (!s.Sleep) c.Set(R(hx + 1), R(hy - 3), Color.White);
        // Mandibles.
        c.Line(R(hx + 4), R(hy + 4), R(hx + 6), R(hy + (s.Strike ? 7 : 5)), BeeBlack);
        // Antennae, and the little crown.
        c.Line(R(hx + 1), R(hy - 5), R(hx + 4), R(hy - 11), BeeBlack);
        c.Line(R(hx + 4), R(hy - 11), R(hx + 7), R(hy - 11), BeeBlack);
        c.Line(R(hx - 1), R(hy - 5), R(hx), R(hy - 12), BeeBlackL);
        int kx = R(hx - 4), ky = R(hy - 8);
        c.Rect(kx, ky, 6, 2, PkCrown);
        c.Set(kx, ky - 1, PkCrown); c.Set(kx + 3, ky - 2, PkCrown); c.Set(kx + 5, ky - 1, PkCrown);
        c.Set(kx + 3, ky, PkJewel);

        // The near pair of wings, over the body.
        if (s.Sleep || s.Dying) BeeWing(c, tx - 1, ty - 5, ax - 8, ay - 2, 4);
        else BeeWing(c, tx, ty - 6, up ? tx - 10 : tx - 16, up ? 0 : ty + 4, 6);

        // A drop of royal jelly glinting on the stinger as it casts.
        if (s.Cast) c.Set(R(ax + 20), R(ay + 20), Jelly);
        return c;
    }

    // ---------------------------------------------------------------- the mole tyrant

    static readonly Color MoleL = Hex(0x7E6E72), MoleM = Hex(0x56484E), MoleD = Hex(0x3A3036), MoleDeep = Hex(0x231B20);
    static readonly Color MolePink = Hex(0xF2A8B0), MolePinkD = Hex(0xC8707E), MoleClaw = Hex(0xF2EAD8), MoleClawD = Hex(0xB8AE98);
    static readonly Color MoleEye = Hex(0xFF5A5A), GoldTooth = Hex(0xFFD84A), Dirt = Hex(0x6A4A2E), DirtL = Hex(0x8A6440), DirtD = Hex(0x4A321E);

    /// <summary>A great digging hand: a pink palm and five long pale claws fanned the way it points.</summary>
    static void MolePaw(Canvas c, Vector2 at, Vector2 dir, bool near)
    {
        dir = Vector2.Normalize(dir);
        var side = new Vector2(-dir.Y, dir.X);
        c.Ellipse(at.X, at.Y, 4, 3.4f, near ? MolePink : MolePinkD);
        for (int i = -2; i <= 2; i++)
        {
            var root = at + dir * 2.5f + side * i * 1.6f;
            var tip = root + dir * 6 + side * i * 0.8f;
            c.Line(R(root.X), R(root.Y), R(tip.X), R(tip.Y), near ? MoleClaw : MoleClawD);
        }
    }

    /// <summary>
    /// A huge mole: a great velvet-dark body, a pink star of a nose, tiny red eyes, a gold tooth, and two huge
    /// spade hands with long pale claws. It rears up with its claws raised (6) and rakes them down (7), scoops earth
    /// flying back over itself (8), pokes up out of a heap of earth (9-10) as it comes, and ends on its back.
    /// </summary>
    static Canvas MakeMole(int f)
    {
        var c = new Canvas(MoleW, MoleH);
        var s = new Stance(f);
        const int g = MoleH - 1;
        if (s.Dead)
        {
            c.Ball(28, g - 9, 21, 9, MoleL, MoleM, MoleD);
            c.Ellipse(28, g - 13, 13, 4, MoleL);
            MolePaw(c, new Vector2(40, g - 20), new Vector2(0.3f, -1), true);
            MolePaw(c, new Vector2(18, g - 19), new Vector2(-0.3f, -1), false);
            c.Ellipse(50, g - 8, 5, 4, MoleM);
            c.Ellipse(56, g - 8, 2.5f, 2, MolePink);
            c.Set(48, g - 10, MoleDeep);
            return c;
        }
        float sink = s.Sleep ? 14 : s.Rise ? 7 : s.Dying ? 4 : 0;
        float bx = 27, by = 25 + sink + s.Bob;
        bool rear = s.Windup;
        float hx = rear ? 44 : 46 + (s.Strike ? 3 : 0), hy = rear ? 15 + sink : 26 + sink + s.Bob;

        // The far paw and back feet.
        if (!s.Sleep)
        {
            var farPaw = rear ? new Vector2(44, 6 + sink) : s.Strike ? new Vector2(55, by + 8) : s.Cast ? new Vector2(36, by + 10) : new Vector2(42 + s.Swing * 2, g - 3);
            MolePaw(c, farPaw, rear ? new Vector2(0.4f, -1) : s.Cast ? new Vector2(-1, 0.2f) : new Vector2(1, 0.5f), false);
            c.Ellipse(12 - s.Swing * 2, g - 1, 4, 2, MoleD);
        }

        // The body, tilted up when it rears; velvet with a sheen.
        if (rear)
        {
            c.Ball(bx - 2, by + 2, 18, 12, MoleL, MoleM, MoleD);
            c.Ball(bx + 10, by - 6, 12, 12, MoleL, MoleM, MoleD);
        }
        else c.Ball(bx, by, 22, 13, MoleL, MoleM, MoleD, 0.45f, -0.25f);
        for (int i = 0; i < 7; i++) c.Line(R(bx - 14 + i * 4), R(by - 9 + (i % 2)), R(bx - 16 + i * 4), R(by - 6 + (i % 2)), MoleL);

        // The head and the pink star of a nose.
        c.Ball(hx, hy, 9, 7, MoleL, MoleM, MoleD);
        float nx = hx + 9, ny = hy + (rear ? -2 : 1);
        c.Ellipse(nx - 1, ny, 3, 2.6f, MolePink);
        foreach (var (dx, dy) in new[] { (3, 0), (2, -2), (2, 2), (0, -3), (0, 3) }) c.Set(R(nx + dx), R(ny + dy), MolePinkD);
        c.Set(R(nx), R(ny - 1), Color.White);
        // A tiny red eye, and a gold tooth.
        if (!s.Sleep) { c.Rect(R(hx + 2), R(hy - 3), 2, 1, MoleEye); c.Set(R(hx + 2), R(hy - 3), Color.White); }
        else c.HLine(R(hx + 1), R(hx + 3), R(hy - 3), MoleDeep);
        c.Rect(R(hx + 6), R(hy + 4), 2, 2, GoldTooth);
        if (s.Strike || s.Cast) c.HLine(R(hx + 2), R(hx + 8), R(hy + 4), MoleDeep);

        // The near paw, over everything.
        if (!s.Sleep)
        {
            var paw = rear ? new Vector2(50, 9 + sink) : s.Strike ? new Vector2(57, by + 12) : s.Cast ? new Vector2(30, by + 11) : new Vector2(46 - s.Swing * 2, g - 2);
            var shoulder = new Vector2(hx - 4, hy + 4);
            c.Line(R(shoulder.X), R(shoulder.Y), R(paw.X), R(paw.Y), MoleM, 4);
            MolePaw(c, paw, rear ? new Vector2(0.3f, -1) : s.Cast ? new Vector2(-1, 0.3f) : new Vector2(1, 0.6f), true);
        }

        // Earth: flung back over it as it digs, heaped round it as it comes up.
        if (s.Cast)
            foreach (var (x, y) in new[] { (8, 6), (13, 3), (4, 12), (18, 8), (10, 15) })
            {
                c.Rect(x, y, 3, 2, Dirt);
                c.Set(x, y, DirtL);
            }
        if (s.Sleep || s.Rise)
        {
            float mh = s.Sleep ? 11 : 6;
            c.Ellipse(30, g - 1, 29, mh, Dirt);
            c.Ellipse(26, g - mh + 2, 20, 3, DirtL);
            for (int i = 0; i < 9; i++) c.Set(6 + i * 6, g - 2 - (i % 3), DirtD);
        }
        return c;
    }

    // ---------------------------------------------------------------- the storm roc

    static readonly Color RocL = Hex(0x6A8AB8), RocM = Hex(0x46628E), RocD = Hex(0x2C4066), RocDeep = Hex(0x1A2642);
    static readonly Color RocBelly = Hex(0xA4BCDC), Beak = Hex(0xF2C24A), BeakD = Hex(0xB0801C), Bolt = Hex(0xFFF09A), BoltHot = Hex(0xFFFFE8);

    /// <summary>A great wing from the shoulder to a tip, its trailing edge in long jagged feathers with a lightning streak.</summary>
    static void RocWing(Canvas c, Vector2 root, Vector2 tip, Vector2 back, bool near)
    {
        Color m = near ? RocM : RocD, l = near ? RocL : RocM;
        c.Poly(m, root, tip, back);
        c.Line(R(root.X), R(root.Y), R(tip.X), R(tip.Y), l, 2);
        // Feathers along the trailing edge.
        for (int i = 1; i <= 5; i++)
        {
            var p = Vector2.Lerp(tip, back, i / 6f);
            var dir = Vector2.Normalize(back - root) * 4;
            c.Line(R(p.X), R(p.Y), R(p.X + dir.X), R(p.Y + dir.Y), near ? RocD : RocDeep, 2);
        }
        if (near)
        {
            var a = Vector2.Lerp(root, tip, 0.25f); var b = Vector2.Lerp(root, tip, 0.5f) + new Vector2(0, 3); var e = Vector2.Lerp(root, tip, 0.8f);
            c.Line(R(a.X), R(a.Y + 2), R(b.X), R(b.Y), Bolt);
            c.Line(R(b.X), R(b.Y), R(e.X), R(e.Y + 1), Bolt);
        }
    }

    /// <summary>
    /// A giant storm bird hovering on great slate-blue wings streaked with lightning: a hooked gold beak, a swept-back
    /// crest, pale burning eyes and talons hanging. It pulls its wings back to dive (6) and dives with its talons out
    /// (7), throws its wings wide with lightning cracking between them (8), sits folded on the ground (9) as it comes
    /// down, and ends sprawled with its wings flat.
    /// </summary>
    static Canvas MakeRoc(int f)
    {
        var c = new Canvas(RocW, RocH);
        var s = new Stance(f);
        const int g = RocH - 1;
        if (s.Dead)
        {
            RocWing(c, new Vector2(30, g - 6), new Vector2(4, g - 2), new Vector2(20, g), false);
            c.Ball(32, g - 6, 14, 6, RocL, RocM, RocD);
            RocWing(c, new Vector2(34, g - 7), new Vector2(60, g - 1), new Vector2(42, g), true);
            c.Ellipse(48, g - 4, 5, 4, RocM);
            c.Poly(Beak, new Vector2(52, g - 5), new Vector2(57, g - 3), new Vector2(52, g - 2));
            c.HLine(46, 48, g - 5, RocDeep);
            return c;
        }
        bool up = s.F % 2 == 0;
        float drop = s.Sleep ? 14 : s.Rise ? 8 : s.Dying ? 10 : 0;
        float bx = 30 + (s.Strike ? 4 : 0), by = 26 + drop + s.Bob;
        float hx = bx + 15 + (s.Windup ? 2 : 0), hy = by - 8 + (s.Windup || s.Strike ? 4 : 0) + (s.Sleep ? 4 : 0);
        var shoulder = new Vector2(bx + 2, by - 5);

        // The wings: up, down, pulled back, spread wide, or folded along the body.
        Vector2 farTip, nearTip, farBack, nearBack;
        if (s.Sleep || s.Dying) { farTip = new(bx - 18, by - 3); nearTip = new(bx - 20, by + 1); farBack = new(bx - 6, by + 2); nearBack = new(bx - 4, by + 5); }
        else if (s.Windup || s.Strike) { farTip = new(bx - 22, by - 16); nearTip = new(bx - 24, by - 10); farBack = new(bx - 8, by); nearBack = new(bx - 6, by + 2); }
        else if (s.Cast) { farTip = new(bx - 20, 3); nearTip = new(bx + 14, 3); farBack = new(bx - 8, by - 2); nearBack = new(bx + 4, by - 2); }
        else if (up) { farTip = new(bx - 17, 5); nearTip = new(bx - 5, 3); farBack = new(bx - 14, by - 1); nearBack = new(bx - 12, by - 1); }
        else { farTip = new(bx - 20, by + 14); nearTip = new(bx - 6, by + 17); farBack = new(bx - 12, by + 2); nearBack = new(bx - 8, by + 4); }
        RocWing(c, shoulder + new Vector2(-2, -1), farTip, farBack, false);

        // Talons hanging (gripping the ground when it sits).
        for (int i = 0; i < 2; i++)
        {
            var hip = new Vector2(bx - 2 + i * 5, by + 6);
            var foot = s.Sleep ? new Vector2(hip.X + 1, g) : s.Strike ? new Vector2(hip.X + 13 + i * 2, hip.Y + 9) : new Vector2(hip.X + 2, hip.Y + 10);
            c.Line(R(hip.X), R(hip.Y), R(foot.X), R(foot.Y), BeakD, 2);
            c.Line(R(foot.X), R(foot.Y), R(foot.X + 3), R(foot.Y + 1), Beak);
            c.Line(R(foot.X), R(foot.Y), R(foot.X - 2), R(foot.Y + 1), Beak);
        }

        // The tail fan, the body and the pale breast.
        float tilt = s.Strike ? -3 : 0;
        c.Poly(RocD, new Vector2(bx - 10, by - 2), new Vector2(bx - 24, by + 2 + tilt), new Vector2(bx - 22, by + 8 + tilt), new Vector2(bx - 9, by + 4));
        c.Line(R(bx - 11), R(by + 1), R(bx - 22), R(by + 5 + tilt), Bolt);
        c.Ball(bx, by, 14, 8, RocL, RocM, RocD, 0.45f, -0.25f);
        c.Ellipse(bx + 6, by + 3, 7, 4, RocBelly);

        // The head: a crest swept back, a burning eye, the hooked beak (open as it screams lightning).
        c.Line(R(hx - 2), R(hy - 3), R(hx - 9), R(hy - 7), RocD, 2);
        c.Line(R(hx - 1), R(hy - 4), R(hx - 7), R(hy - 10), RocM, 2);
        c.Set(R(hx - 10), R(hy - 7), Bolt); c.Set(R(hx - 8), R(hy - 11), Bolt);
        c.Line(R(bx + 8), R(by - 4), R(hx - 2), R(hy + 2), RocM, 5);   // the neck
        c.Ball(hx, hy, 6, 5, RocL, RocM, RocD);
        c.Rect(R(hx + 1), R(hy - 2), 2, 2, s.Sleep ? RocDeep : Bolt);
        if (!s.Sleep) c.Set(R(hx + 1), R(hy - 2), BoltHot);
        bool open = s.Cast || s.Strike;
        c.Poly(Beak, new Vector2(hx + 4, hy - 2), new Vector2(hx + 11, hy), new Vector2(hx + 9, hy + 3), new Vector2(hx + 4, hy + 1));
        c.Set(R(hx + 10), R(hy + 3), BeakD);
        if (open) c.Poly(BeakD, new Vector2(hx + 4, hy + 2), new Vector2(hx + 9, hy + 5), new Vector2(hx + 4, hy + 4));

        // The near wing, over the body.
        RocWing(c, shoulder, nearTip, nearBack, true);

        // Lightning cracking between its wingtips as it casts.
        if (s.Cast)
        {
            var a = farTip + new Vector2(2, 2); var b = nearTip + new Vector2(-2, 2);
            var p = a;
            for (int i = 1; i <= 5; i++)
            {
                var q = Vector2.Lerp(a, b, i / 5f) + new Vector2(0, i % 2 == 0 ? -3 : 3);
                c.Line(R(p.X), R(p.Y), R(q.X), R(q.Y), i % 2 == 0 ? BoltHot : Bolt);
                p = q;
            }
        }
        return c;
    }

    // ---------------------------------------------------------------- the moon moth

    static readonly Color MothL = Hex(0xF4F0FF), MothM = Hex(0xD6CEF2), MothD = Hex(0xA89CD2), MothEdge = Hex(0x8AA2E2);
    static readonly Color MoonMark = Hex(0xFFF2B0), MothFur = Hex(0xFAF8FF), MothFurD = Hex(0xC8C0E0), MothEye = Hex(0x2A3C8A), Feather = Hex(0xE8D49A);

    /// <summary>A crescent moon: a disc with a bite out of it.</summary>
    static void Crescent(Canvas c, float x, float y, float r, Color col, bool glow)
    {
        for (int yy = R(y - r); yy <= R(y + r); yy++)
            for (int xx = R(x - r); xx <= R(x + r); xx++)
            {
                float dx = xx + 0.5f - x, dy = yy + 0.5f - y;
                if (dx * dx + dy * dy > r * r) continue;
                float ex = dx - r * 0.5f, ey = dy + r * 0.2f;
                if (ex * ex + ey * ey < r * r * 0.7f) continue;
                if (c.Has(xx, yy)) c.Set(xx, yy, glow ? Color.White : col);
            }
    }

    /// <summary>
    /// A giant pale moth facing out: broad lavender-white wings edged in soft blue with a crescent moon on each,
    /// eyespots on the hind wings, a fuzzy white body, feathery antennae and big dark eyes. Its wings beat up and
    /// down; it lifts them high (6) and sweeps them down and forward (7), spreads them wide with the moons blazing
    /// (8), rests with them folded into a tent (9), and ends lying flat with them spread on the ground.
    /// </summary>
    static Canvas MakeMoth(int f)
    {
        var c = new Canvas(MothW, MothH);
        var s = new Stance(f);
        const int g = MothH - 1;
        const float cx = 32;
        if (s.Dead)
        {
            c.Ellipse(cx - 14, g - 3, 14, 3.5f, MothM);
            c.Ellipse(cx + 14, g - 3, 14, 3.5f, MothM);
            c.Ellipse(cx - 14, g - 4, 10, 2, MothL);
            c.Ellipse(cx + 14, g - 4, 10, 2, MothL);
            Crescent(c, cx - 16, g - 4, 3, MoonMark, false);
            Crescent(c, cx + 12, g - 4, 3, MoonMark, false);
            c.Ellipse(cx, g - 3, 3, 4, MothFur);
            return c;
        }
        float drop = s.Sleep ? 14 : s.Rise ? 7 : s.Dying ? 12 : 0;
        float by = 25 + drop + s.Bob;
        bool up = s.F % 2 == 0;
        // Wing tips: how high the fore wings reach, and how far out.
        float tipY = s.Windup ? 1 : s.Strike ? by + 2 : s.Cast ? by - 18 : up ? by - 20 : by - 8;
        float tipX = s.Cast ? 31 : s.Strike ? 24 : s.Windup ? 22 : up ? 26 : 30;

        if (s.Sleep || s.Dying)
        {
            // Folded into a tent over its back.
            c.Poly(MothD, new Vector2(cx, by - 10), new Vector2(cx - 20, by + 8), new Vector2(cx + 20, by + 8));
            c.Poly(MothM, new Vector2(cx, by - 9), new Vector2(cx - 17, by + 7), new Vector2(cx, by + 7));
            c.Poly(MothL, new Vector2(cx, by - 9), new Vector2(cx + 17, by + 7), new Vector2(cx + 2, by + 7));
            c.HLine(R(cx - 20), R(cx + 20), R(by + 8), MothEdge);
            Crescent(c, cx - 8, by + 1, 3, MoonMark, false);
            Crescent(c, cx + 8, by + 1, 3, MoonMark, false);
        }
        else
        {
            foreach (int side in new[] { -1, 1 })
            {
                // Hind wing, then fore wing.
                var hRoot = new Vector2(cx + side * 2, by + 2);
                c.Poly(MothD, hRoot, new Vector2(cx + side * 20, by + 10 + (up ? 0 : 3)), new Vector2(cx + side * 12, by + 17), new Vector2(cx + side * 3, by + 10));
                c.Poly(MothM, hRoot, new Vector2(cx + side * 17, by + 10 + (up ? 0 : 3)), new Vector2(cx + side * 11, by + 15), new Vector2(cx + side * 3, by + 9));
                c.Ellipse(cx + side * 11, by + 10, 2.4f, 2.2f, MothEdge);
                c.Set(R(cx + side * 11), R(by + 10), MothEye);
                var fRoot = new Vector2(cx + side * 2, by - 4);
                var tip = new Vector2(cx + side * tipX, tipY);
                var lower = new Vector2(cx + side * (tipX - 4), (tipY + by + 6) / 2 + 4);
                c.Poly(MothEdge, fRoot, tip, lower, new Vector2(cx + side * 4, by + 4));
                c.Poly(side < 0 ? MothM : MothL, fRoot + new Vector2(side, 0), tip - new Vector2(side * 2, -2), lower - new Vector2(side * 2, 1), new Vector2(cx + side * 4, by + 3));
                var moon = Vector2.Lerp(fRoot, tip, 0.55f) + new Vector2(0, 3);
                Crescent(c, moon.X, moon.Y, 3.4f, MoonMark, s.Cast);
                // Fine veins.
                c.Line(R(fRoot.X), R(fRoot.Y), R(tip.X - side * 3), R(tip.Y + 3), MothD);
            }
        }

        // The body: fuzzy, white, banded.
        c.Ellipse(cx, by + 2, 3.6f, 9, MothFurD);
        c.Ellipse(cx - 0.5f, by + 1, 3, 8, MothFur);
        for (int i = 0; i < 3; i++) c.HLine(R(cx - 2), R(cx + 2), R(by + 3 + i * 3), MothFurD);
        // The head, the big dark eyes, and feathery antennae.
        float hy = by - 9;
        c.Ball(cx, hy, 4.5f, 4, MothFur, MothFur, MothFurD);
        bool shut = s.Sleep || s.Dying;
        foreach (int side in new[] { -1, 1 })
        {
            c.Ellipse(cx + side * 2.4f, hy, 1.8f, 2.2f, shut ? MothFurD : MothEye);
            if (!shut) c.Set(R(cx + side * 2.4f - 0.5f), R(hy - 1), Color.White);
            var a = new Vector2(cx + side * 1.5f, hy - 3);
            var b = new Vector2(cx + side * 8, hy - 12);
            c.Line(R(a.X), R(a.Y), R(b.X), R(b.Y), Feather);
            for (int i = 1; i <= 4; i++)
            {
                var p = Vector2.Lerp(a, b, i / 5f);
                c.Set(R(p.X + side), R(p.Y), Feather);
                c.Set(R(p.X - side), R(p.Y - 1), Feather);
            }
        }
        // Moon dust sparkling round it as it casts.
        if (s.Cast)
            foreach (var (x, y) in new[] { (8, 6), (56, 8), (14, 30), (50, 32), (32, 3), (4, 18), (60, 20) })
            {
                c.Set(x, y, Color.White);
                c.Set(x - 1, y, MoonMark); c.Set(x + 1, y, MoonMark); c.Set(x, y - 1, MoonMark); c.Set(x, y + 1, MoonMark);
            }
        return c;
    }

    // ---------------------------------------------------------------- the mountain yeti

    static readonly Color YetiL = Hex(0xF6FAFF), YetiM = Hex(0xD4DEEE), YetiD = Hex(0xA6B4CC), YetiDeep = Hex(0x76849E);
    static readonly Color YetiSkin = Hex(0x6A7C9C), YetiSkinD = Hex(0x4A5A78), YetiHorn = Hex(0x5A8ADA), YetiHornL = Hex(0x9AC4F4), YetiEye = Hex(0x80F0FF);

    /// <summary>Shaggy fur along the edge of a ball: little tufts poking out round its lower half.</summary>
    static void Shag(Canvas c, float cx, float cy, float rx, float ry, Color col)
    {
        for (int i = 0; i < 14; i++)
        {
            float a = MathF.PI * (0.05f + i / 14f * 0.9f);
            int x = R(cx + MathF.Cos(a) * rx), y = R(cy + MathF.Sin(a) * ry);
            c.Set(x, y + 1, col);
            c.Set(x + (i % 2 == 0 ? 1 : -1), y + 2, col);
        }
    }

    /// <summary>
    /// A huge shaggy white ape of the high peaks: a great furred body, long arms with blue-grey fists, a blue-grey
    /// face with burning cyan eyes and fangs, and two small blue horns. It heaves both fists up (6) and pounds the
    /// ground (7), swings back an arm with a great snowball (8), sits hunched like a drift of snow (9) as it comes,
    /// and ends flat on its back.
    /// </summary>
    static Canvas MakeYeti(int f)
    {
        var c = new Canvas(YetiW, YetiH);
        var s = new Stance(f);
        const int g = YetiH - 1;
        if (s.Dead)
        {
            c.Ball(24, g - 8, 19, 8, YetiL, YetiM, YetiD);
            Shag(c, 24, g - 8, 19, 8, YetiD);
            c.Ball(42, g - 6, 6, 5, YetiM, YetiD, YetiDeep);
            c.Ellipse(44, g - 5, 3.5f, 3, YetiSkin);
            c.HLine(43, 45, g - 6, YetiSkinD);
            c.Line(40, g - 11, 43, g - 15, YetiHorn, 2);
            c.Rect(4, g - 4, 6, 4, YetiSkin);
            return c;
        }
        float drop = s.Sleep ? 14 : s.Rise ? 7 : s.Dying ? 9 : 0;
        float lean = s.Strike ? 4 : s.Hurt ? -3 : 0;
        const int top = YetiH - 56;   // headroom above the raised fists and the snowball
        float bx = 24 + lean * 0.5f, by = 32 + top + drop + s.Bob;
        float hx = 28 + lean, hy = 14 + top + drop + s.Bob + (s.Strike ? 5 : 0) + (s.Sleep ? 4 : 0);

        // Legs: short and wide with big flat feet.
        if (!s.Sleep)
            for (int leg = 0; leg < 2; leg++)
            {
                int lx = R(bx - 8 + leg * 11 + (s.Walk ? s.Swing * (leg == 0 ? 2 : -2) : 0));
                c.Rect(lx - 3, R(by + 8), 8, R(g - by - 8), leg == 0 ? YetiD : YetiM);
                c.Rect(lx - 4, g - 2, 10, 3, YetiSkinD);
                c.HLine(lx - 4, lx + 5, g - 2, YetiSkin);
            }

        // The back arm.
        var bs = new Vector2(bx - 10, by - 10);
        var bhand = s.Windup ? new Vector2(bx - 12, 4 + top + drop) : s.Strike ? new Vector2(bx + 14, g - 3) : s.Cast ? new Vector2(bx - 18, by - 22)
            : s.Sleep ? new Vector2(bx - 4, by + 6) : new Vector2(bx - 15, by + 14 + s.Swing);
        Limb(c, bs, new Vector2((bs.X + bhand.X) / 2 - 3, (bs.Y + bhand.Y) / 2), bhand, YetiD, YetiM, 6);
        c.Ball(bhand.X, bhand.Y, 4, 3.6f, YetiSkin, YetiSkin, YetiSkinD);
        if (s.Cast)
        {
            // A great snowball, held back to throw.
            c.Ball(bhand.X - 2, bhand.Y - 5, 6, 6, Color.White, YetiL, YetiM);
        }

        // The body: a great shaggy mound of fur.
        c.Ball(bx, by, 14, 15, YetiL, YetiM, YetiD, 0.45f, -0.25f);
        Shag(c, bx, by, 14, 15, YetiD);
        for (int i = 0; i < 8; i++) c.Line(R(bx - 9 + i * 2.5f), R(by - 6 + (i % 3) * 3), R(bx - 10 + i * 2.5f), R(by - 3 + (i % 3) * 3), YetiD);

        // The head: fur round a blue-grey face, horns, burning eyes, fangs when it roars.
        c.Ball(hx, hy, 9, 8, YetiL, YetiM, YetiD);
        Shag(c, hx, hy, 9, 8, YetiM);
        foreach (int side in new[] { -1, 1 })
        {
            var root = new Vector2(hx + side * 5, hy - 6);
            c.Line(R(root.X), R(root.Y), R(root.X + side * 3), R(root.Y - 4), YetiHorn, 2);
            c.Set(R(root.X + side * 3), R(root.Y - 5), YetiHornL);
            c.Set(R(root.X + side * 2 - 1), R(root.Y - 3), YetiHornL);
        }
        c.Ellipse(hx + 3, hy + 1, 5, 5, YetiSkin);
        c.HLine(R(hx), R(hx + 6), R(hy - 3), YetiSkinD);   // a heavy brow
        bool awake = !s.Sleep && !s.Down;
        foreach (float ex in new[] { hx + 1, hx + 5 })
        {
            if (awake) { c.Set(R(ex), R(hy - 1), YetiEye); c.Set(R(ex), R(hy - 2), Color.White); }
            else c.Set(R(ex), R(hy - 1), YetiSkinD);
        }
        bool roar = s.Windup || s.Cast || s.Strike;
        if (roar)
        {
            c.Ellipse(hx + 3, hy + 4, 3, 2.4f, Hex(0x2A2240));
            c.Set(R(hx + 1), R(hy + 3), Color.White); c.Set(R(hx + 5), R(hy + 3), Color.White);
            c.Set(R(hx + 2), R(hy + 6), Color.White); c.Set(R(hx + 4), R(hy + 6), Color.White);
        }
        else c.HLine(R(hx + 1), R(hx + 5), R(hy + 4), YetiSkinD);

        // The front arm, over the body.
        var fs = new Vector2(bx + 9, by - 10);
        var fhand = s.Windup ? new Vector2(bx + 14, 3 + top + drop) : s.Strike ? new Vector2(YetiW - 4, g - 2) : s.Cast ? new Vector2(bx + 18, by - 2)
            : s.Sleep ? new Vector2(bx + 6, by + 8) : new Vector2(bx + 15, by + 14 - s.Swing);
        Limb(c, fs, new Vector2((fs.X + fhand.X) / 2 + 3, (fs.Y + fhand.Y) / 2), fhand, YetiM, YetiL, 6);
        c.Ball(fhand.X, fhand.Y, 4.5f, 4, YetiSkin, YetiSkin, YetiSkinD);
        if (s.Strike)
            for (int i = 0; i < 6; i++) c.Set(YetiW - 12 + i * 2, g - (i % 2), Color.White);   // snow kicked up
        return c;
    }
}
