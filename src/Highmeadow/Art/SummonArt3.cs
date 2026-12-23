using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The magma salamander and the crystal basilisk (one lizard, two hides), the clockwork knight, the shadow stag and
/// the amber scorpion, and the icons of the fifteen summoning items (see <c>SummonArt.cs</c>).
/// </summary>
public static partial class Sprites
{
    public const int LizardW = 64, LizardH = 36, KnightW = 44, KnightH = 58, StagW = 64, StagH = 58, ScorpionW = 62, ScorpionH = 40;

    // ---------------------------------------------------------------- the magma salamander and the crystal basilisk

    static readonly Color LavaL = Hex(0x5E4E4A), LavaM = Hex(0x3C3230), LavaD = Hex(0x241C1C), LavaCrack = Hex(0xFF8A2A), LavaHot = Hex(0xFFD868), LavaCold = Hex(0x6A5A56);
    static readonly Color CbStoneL = Hex(0x92A2AC), CbStoneM = Hex(0x66767E), CbStoneD = Hex(0x404C56), CbCrystal = Hex(0xE6A6FF), CbCrystalL = Hex(0xFFF0FF), CbCrystalD = Hex(0xA45ADC), CbCyan = Hex(0x9AEAFF);

    /// <summary>
    /// A great low lizard: a long body on four splayed legs, a long tail, a broad head. As the magma salamander it is
    /// a crust of cooling lava cracked through with glowing orange, with burning spines; as the crystal basilisk it is
    /// grey stone grown over with a ridge of violet crystals and a crystal horn. It crouches with its head down (6),
    /// lunges with its jaws open (7), rears its head up with its mouth glowing (8), lies curled with its eyes shut (9)
    /// as it comes, and ends flat and dull.
    /// </summary>
    static Canvas MakeLizard(int f, bool crystal)
    {
        var c = new Canvas(LizardW, LizardH);
        var s = new Stance(f);
        const int g = LizardH - 1;
        Color L = crystal ? CbStoneL : LavaL, M = crystal ? CbStoneM : LavaM, D = crystal ? CbStoneD : LavaD;
        bool dull = s.Down;
        float drop = s.Sleep ? 4 : s.Dying || s.Dead ? 5 : s.Windup ? 2 : 0;
        float bx = 32 + (s.Strike ? 3 : 0), by = 24 + drop + s.Bob;
        float hx = bx + 18 + (s.Strike ? 3 : 0), hy = by - 2 + (s.Windup ? 3 : s.Cast ? -8 : s.Sleep ? 2 : 0);

        // Legs: the far pair first.
        void Leg(float hipX, bool far, int phase)
        {
            float step = s.Walk ? ((s.Step + phase) % 2 == 0 ? 3 : -3) : 0;
            var hip = new Vector2(hipX, by + 2);
            var knee = new Vector2(hipX + step * 0.5f + (far ? -1 : 1), by + (s.Down ? 4 : 1) + (far ? -1 : 2));
            var foot = new Vector2(hipX + step + (far ? -2 : 2), s.Sleep || s.Down ? by + 6 : g);
            c.Line(R(hip.X), R(hip.Y), R(knee.X - (far ? 3 : -3)), R(knee.Y), far ? D : M, 3);
            c.Line(R(knee.X - (far ? 3 : -3)), R(knee.Y), R(foot.X), R(foot.Y), far ? D : M, 3);
            c.HLine(R(foot.X) - 2, R(foot.X) + 2, R(foot.Y), far ? D : L);
        }
        if (!s.Sleep) { Leg(bx - 9, true, 1); Leg(bx + 9, true, 0); }

        // The tail: a tapering curve behind, curled round in front when it sleeps.
        var tailPts = new List<Vector2>();
        for (int i = 0; i <= 10; i++)
        {
            float t = i / 10f;
            float sway = s.Walk ? MathF.Sin(t * 3 + s.Step * 1.6f) * 2 : 0;
            var p = s.Sleep
                ? new Vector2(bx - 12 - MathF.Sin(t * 2.6f) * 12, by + 2 + (1 - MathF.Cos(t * 2.6f)) * 4)
                : new Vector2(bx - 13 - t * 18, by + 1 + t * 5 + sway - (crystal ? 0 : t * t * 4));
            tailPts.Add(p);
        }
        for (int i = 0; i < tailPts.Count - 1; i++)
        {
            int thick = Math.Max(1, 5 - i / 2);
            c.Line(R(tailPts[i].X), R(tailPts[i].Y), R(tailPts[i + 1].X), R(tailPts[i + 1].Y), M, thick);
            c.Line(R(tailPts[i].X), R(tailPts[i].Y) - thick / 2, R(tailPts[i + 1].X), R(tailPts[i + 1].Y) - thick / 2, L);
        }

        // The body and neck.
        c.Ball(bx, by, 15, 7, L, M, D, 0.45f, -0.25f);
        c.Line(R(bx + 10), R(by - 1), R(hx - 4), R(hy), M, 7);
        c.Line(R(bx + 10), R(by - 4), R(hx - 4), R(hy - 3), L, 1);

        // The head: broad and flat, the jaw dropping open on a lunge or a cast.
        bool open = s.Strike || s.Cast;
        c.Ball(hx, hy, 8, 4.6f, L, M, D);
        c.Poly(M, new Vector2(hx + 2, hy - 2), new Vector2(hx + 11, hy), new Vector2(hx + 8, hy + 2), new Vector2(hx + 2, hy + 3));
        if (open)
        {
            c.Poly(crystal ? Hex(0x3A2040) : LavaHot, new Vector2(hx + 1, hy + 2), new Vector2(hx + 10, hy + 1), new Vector2(hx + 9, hy + 6), new Vector2(hx + 1, hy + 4));
            c.Poly(D, new Vector2(hx, hy + 4), new Vector2(hx + 9, hy + 6), new Vector2(hx + 1, hy + 6));
            for (int i = 0; i < 3; i++) c.Set(R(hx + 3 + i * 2), R(hy + 2), Color.White);
        }
        else c.Line(R(hx + 1), R(hy + 2), R(hx + 9), R(hy + 1), D);
        // The eye.
        var eye = crystal ? Hex(0xFF7AE0) : LavaHot;
        if (s.Sleep || dull) c.HLine(R(hx + 1), R(hx + 3), R(hy - 2), D);
        else { c.Rect(R(hx + 1), R(hy - 3), 3, 2, eye); c.Set(R(hx + 2), R(hy - 3), Color.White); }

        if (crystal)
        {
            // A ridge of crystals along the back and up the tail, and a horn on the snout.
            (float X, float H, bool Cyan)[] ridge = { (-14, 4, true), (-10, 6, false), (-5, 9, false), (0, 11, true), (5, 8, false), (10, 6, false), (14, 4, true) };
            foreach (var (x, h, cyan) in ridge)
            {
                float rx = bx + x, ry = by - 6 + MathF.Abs(x) * 0.12f;
                var top = new Vector2(rx + 1, ry - h);
                Color face = dull ? CbStoneM : cyan ? CbCyan : CbCrystal;
                c.Poly(dull ? CbStoneD : CbCrystalD, new Vector2(rx - 2, ry + 1), top, new Vector2(rx + 3, ry + 1));
                c.Poly(face, new Vector2(rx - 1, ry), top, new Vector2(rx + 1, ry));
                if (!dull) c.Set(R(top.X), R(top.Y) + 1, CbCrystalL);
            }
            foreach (int i in new[] { 2, 5, 8 })
            {
                var p = tailPts[i];
                c.Poly(dull ? CbStoneD : CbCrystal, new Vector2(p.X - 2, p.Y - 1), new Vector2(p.X, p.Y - 5 + i * 0.25f), new Vector2(p.X + 2, p.Y - 1));
            }
            c.Poly(dull ? CbStoneM : CbCyan, new Vector2(hx + 5, hy - 3), new Vector2(hx + 9, hy - 9), new Vector2(hx + 8, hy - 2));
            if (!dull) c.Set(R(hx + 8), R(hy - 7), CbCrystalL);
        }
        else
        {
            // Glowing cracks through the crust, and burning tips on the spines along the back.
            var crack = dull ? LavaCold : LavaCrack;
            var hot = dull ? LavaCold : LavaHot;
            foreach (var (x0, y0, x1, y1) in new[] { (-12, -2, -7, 3), (-7, 3, -3, -1), (-3, -1, 3, 4), (3, 4, 9, -2), (9, -2, 13, 2), (-9, -4, -5, -6), (4, -4, 8, -5) })
                c.Line(R(bx + x0), R(by + y0), R(bx + x1), R(by + y1), crack);
            c.Set(R(bx - 3), R(by - 1), hot);
            c.Set(R(bx + 3), R(by + 4), hot);
            for (int i = 0; i < 7; i++)
            {
                float x = bx - 12 + i * 4, y = by - 7 + MathF.Abs(i - 3) * 0.6f;
                c.Line(R(x), R(y), R(x - 1), R(y - 3 - (i % 2)), M, 2);
                c.Set(R(x - 1), R(y - 4 - (i % 2)), i % 2 == 0 ? hot : crack);
            }
            for (int i = 3; i < 10; i += 2) c.Set(R(tailPts[i].X), R(tailPts[i].Y), crack);
            c.Line(R(hx - 4), R(hy - 1), R(hx + 2), R(hy + 1), crack);
        }

        // The near legs, over the body.
        if (!s.Sleep) { Leg(bx - 7, false, 0); Leg(bx + 11, false, 1); }
        return c;
    }

    // ---------------------------------------------------------------- the clockwork knight

    static readonly Color BrassL = Hex(0xF4D48C), BrassM = Hex(0xCA9C4A), BrassD = Hex(0x8C6428), BrassDeep = Hex(0x543A16);
    static readonly Color SteelL = Hex(0xE8EEF6), SteelM = Hex(0xAAB4C4), SteelD = Hex(0x6A7486), VisorGlow = Hex(0x7AE6FF), Plume = Hex(0xE0503A), PlumeD = Hex(0xA02E24);

    /// <summary>A gear: a disc with teeth round it that turn a notch from one frame to the next.</summary>
    static void Gear(Canvas c, float x, float y, float r, int turn, Color body, Color teeth, Color hub)
    {
        c.Ellipse(x, y, r, r, body);
        for (int i = 0; i < 8; i++)
        {
            float a = (i + turn * 0.5f) * MathF.PI / 4;
            c.Set(R(x + MathF.Cos(a) * (r + 1)), R(y + MathF.Sin(a) * (r + 1)), teeth);
        }
        c.Ellipse(x, y, r * 0.4f, r * 0.4f, hub);
    }

    /// <summary>
    /// A knight of brass and gears: a round helm with a visor slit glowing blue and a red plume, a barrel chest with a
    /// turning gear on it, a great winding key turning in its back, and a long steel sword. It draws the sword back
    /// (6) and thrusts it out like a lance (7), throws an arm forward with the gear in its chest blazing to loose its
    /// bolts (8), kneels wound down with its head bowed (9) as it comes, and ends a heap of plates and springs.
    /// </summary>
    static Canvas MakeKnight(int f)
    {
        var c = new Canvas(KnightW, KnightH);
        var s = new Stance(f);
        const int g = KnightH - 1;
        if (s.Dead)
        {
            c.Ball(20, g - 5, 13, 5, BrassL, BrassM, BrassD);
            c.Ball(9, g - 4, 5, 4, BrassL, BrassM, BrassD);
            c.HLine(6, 12, g - 4, BrassDeep);
            Gear(c, 33, g - 4, 3.5f, 0, BrassM, BrassD, BrassDeep);
            c.Line(24, g - 1, 42, g - 3, SteelM, 2);
            for (int i = 0; i < 4; i++) c.Set(14 + i * 2, g - 10 - (i % 2) * 2, SteelL);   // a sprung spring
            return c;
        }
        int kneel = s.Sleep ? 10 : s.Rise ? 5 : s.Dying ? 12 : 0;
        float lean = s.Strike ? 4 : s.Hurt ? -2 : 0;
        float hx = 21 + lean, hy = 10 + kneel + s.Bob, cx = 21 + lean * 0.6f, cy = 25 + kneel + s.Bob, hip = 35 + kneel;

        // Legs, jointed at the knee with a little gear.
        for (int leg = 0; leg < 2; leg++)
        {
            float x = cx - 4 + leg * 7;
            float step = s.Walk ? s.Swing * (leg == 0 ? 3 : -3) : 0;
            Vector2 knee, foot;
            if (kneel > 0 && leg == 1) { knee = new(x + 5, g - 6); foot = new(x + 4, g); }
            else if (kneel > 0) { knee = new(x - 2, hip + 4); foot = new(x - 7, g); }
            else { knee = new(x + step * 0.4f + 1, (hip + g) / 2f); foot = new(x + step, g - 1); }
            Limb(c, new Vector2(x, hip), knee, foot, leg == 0 ? BrassD : BrassM, BrassL, 4);
            Gear(c, knee.X, knee.Y, 1.6f, s.F + leg, BrassM, BrassDeep, BrassDeep);
            c.Rect(R(foot.X) - 3, R(foot.Y) - 1, 7, 2, leg == 0 ? BrassDeep : BrassD);
        }

        // The winding key in its back, turning: seen flat, then edge on.
        bool flat = s.Down || s.Sleep || s.F % 2 == 0;
        float kx = cx - 11, ky = cy - 2;
        c.Line(R(cx - 8), R(ky), R(kx), R(ky), BrassD, 2);
        if (flat) { c.Ellipse(kx - 3, ky - 3, 2.6f, 2.6f, BrassM); c.Ellipse(kx - 3, ky + 3, 2.6f, 2.6f, BrassM); c.Set(R(kx - 3), R(ky - 3), BrassDeep); c.Set(R(kx - 3), R(ky + 3), BrassDeep); }
        else c.Rect(R(kx - 4), R(ky - 6), 2, 12, BrassL);

        // The back arm.
        var bhand = s.Cast ? new Vector2(cx - 10, cy + 6) : s.Windup ? new Vector2(cx - 12, cy - 4) : s.Sleep ? new Vector2(cx - 6, g - 4) : new Vector2(cx - 10, cy + 10 + s.Swing);
        Limb(c, new Vector2(cx - 7, cy - 6), new Vector2(cx - 10, (cy - 6 + bhand.Y) / 2), bhand, BrassD, BrassM, 3);

        // The plate skirt and the barrel chest with its gear.
        c.Poly(BrassD, new Vector2(cx - 8, hip - 4), new Vector2(cx + 8, hip - 4), new Vector2(cx + 10, hip + 2), new Vector2(cx - 10, hip + 2));
        for (int x = R(cx - 9); x <= R(cx + 9); x += 4) c.VLine(x, R(hip - 3), R(hip + 1), BrassDeep);
        c.Ball(cx, cy, 10, 10, BrassL, BrassM, BrassD);
        c.HLine(R(cx - 8), R(cx + 8), R(cy + 6), BrassDeep);
        foreach (var (dx, dy) in new[] { (-7, -5), (7, -5), (-8, 3), (8, 3) }) c.Set(R(cx + dx), R(cy + dy), BrassDeep);   // rivets
        bool blaze = s.Cast;
        Gear(c, cx + 2, cy - 1, 4, s.Down || s.Sleep ? 0 : s.F, blaze ? Hex(0xFFF2B0) : BrassD, BrassDeep, blaze ? VisorGlow : BrassDeep);
        // Pauldrons.
        c.Ball(cx - 8, cy - 7, 5, 4, BrassL, BrassM, BrassD);
        c.Ball(cx + 8, cy - 7, 5, 4, BrassL, BrassM, BrassD);

        // The helm, the visor slit (dark when wound down), and the plume.
        float bow = s.Sleep ? 3 : 0;
        c.Ball(hx, hy + bow, 7, 7.5f, BrassL, BrassM, BrassD);
        c.Rect(R(hx - 2), R(hy + bow - 1), 9, 3, BrassDeep);
        bool lit = !s.Sleep && !s.Down;
        c.HLine(R(hx), R(hx + 6), R(hy + bow), lit ? VisorGlow : BrassDeep);
        if (lit) c.Set(R(hx + 5), R(hy + bow), Color.White);
        for (int i = 0; i < 3; i++) c.Set(R(hx + 1 + i * 2), R(hy + bow + 4), BrassDeep);   // breathing holes
        c.Line(R(hx - 1), R(hy + bow - 7), R(hx - 8), R(hy + bow - 9), Plume, 3);
        c.Line(R(hx - 3), R(hy + bow - 8), R(hx - 10), R(hy + bow - 7), PlumeD, 2);

        // The front arm and the sword.
        var fs = new Vector2(cx + 7, cy - 6);
        Vector2 hand, tip;
        if (s.Windup) { hand = new(cx + 2, cy - 14); tip = new(cx - 14, cy - 20); }
        else if (s.Strike) { hand = new(cx + 15, cy); tip = new(KnightW - 1, cy - 1); }
        else if (s.Cast) { hand = new(cx + 16, cy - 7); tip = new(cx + 13, cy + 16); }
        else if (s.Sleep) { hand = new(cx + 9, cy + 8); tip = new(cx + 12, g); }
        else if (f == KnightDraw) { hand = new(cx + 9, cy + 7); tip = new(cx + 13, g - 6); }
        else if (f == KnightSalute) { hand = new(cx + 13, cy + 1); tip = new(cx + 13, 1); }
        else { hand = new(cx + 11, cy + 8 - s.Swing); tip = new(cx + 19, cy - 14 - s.Swing); }
        Limb(c, fs, new Vector2((fs.X + hand.X) / 2 + 2, (fs.Y + hand.Y) / 2 + 2), hand, BrassM, BrassL, 3);
        if (!s.Cast)
        {
            c.Line(R(hand.X), R(hand.Y), R(tip.X), R(tip.Y), SteelM, 2);
            c.Line(R(hand.X), R(hand.Y) - 1, R(tip.X), R(tip.Y) - 1, SteelL);
            var cross = Vector2.Normalize(new Vector2(tip.Y - hand.Y, hand.X - tip.X)) * 3;
            c.Line(R(hand.X - cross.X), R(hand.Y - cross.Y), R(hand.X + cross.X), R(hand.Y + cross.Y), BrassD, 2);
        }
        else
        {
            // The sword hangs at its side; its open hand looses the bolts.
            c.Line(R(cx + 9), R(cy + 6), R(cx + 13), g - 6, SteelM, 2);
            c.Ellipse(hand.X + 1, hand.Y, 2.5f, 2.5f, Hex(0xFFF2B0));
            c.Set(R(hand.X + 2), R(hand.Y), Color.White);
        }
        c.Rect(R(hand.X) - 1, R(hand.Y) - 1, 3, 3, BrassD);
        return c;
    }

    // ---------------------------------------------------------------- the shadow stag

    static readonly Color StagL = Hex(0x4C4C6E), StagM = Hex(0x30304C), StagD = Hex(0x1C1C30), StagDeep = Hex(0x0E0E1C), Wisp = Hex(0x6A5AA0);
    static readonly Color AntlerL = Hex(0xD4FFEA), AntlerM = Hex(0x7AF0B8), AntlerD = Hex(0x3AA880), StagEye = Hex(0x9AFFD0);

    /// <summary>One antler: a beam sweeping back and up from the head, with tines off it.</summary>
    static void Antler(Canvas c, Vector2 root, Vector2 dir, bool near, bool blaze)
    {
        var beamEnd = root + dir * 14;
        Color m = blaze ? AntlerL : near ? AntlerM : AntlerD;
        c.Line(R(root.X), R(root.Y), R(beamEnd.X), R(beamEnd.Y), m, near ? 2 : 1);
        var up = new Vector2(dir.Y, -dir.X);
        if (up.Y > 0) up = -up;
        for (int i = 1; i <= 3; i++)
        {
            var p = Vector2.Lerp(root, beamEnd, i / 3.6f);
            var t = p + up * (4 + i) + dir * 2;
            c.Line(R(p.X), R(p.Y), R(t.X), R(t.Y), m);
            if (near) c.Set(R(t.X), R(t.Y), AntlerL);
        }
        c.Set(R(beamEnd.X), R(beamEnd.Y), AntlerL);
    }

    /// <summary>
    /// A great black stag: shadow for a hide, with wisps of it trailing off, long legs, and tall branching antlers
    /// glowing pale green over burning green eyes. It lowers its antlers (6) and lunges with them (7), rears up on
    /// its hind legs with its antlers blazing (8), lies with its legs folded and its eyes shut (9) as it steps out of
    /// the dusk, and ends lying on its side with its antlers gone dim.
    /// </summary>
    static Canvas MakeStag(int f)
    {
        var c = new Canvas(StagW, StagH);
        var s = new Stance(f);
        const int g = StagH - 1;
        if (s.Dead)
        {
            c.Ball(26, g - 7, 17, 7, StagL, StagM, StagD);
            c.Ellipse(46, g - 5, 6, 4, StagM);
            for (int i = 0; i < 2; i++) Limb(c, new Vector2(18 + i * 14, g - 5), new Vector2(14 + i * 14, g - 2), new Vector2(8 + i * 14, g - 1), StagD, StagM, 2);
            Antler(c, new Vector2(46, g - 8), Vector2.Normalize(new Vector2(-1, -0.5f)), true, false);
            c.Set(48, g - 6, StagDeep);
            return c;
        }
        bool rear = s.Cast, low = s.Windup || s.Strike;
        float drop = s.Sleep ? 16 : s.Rise ? 8 : s.Dying ? 10 : 0;
        float bx = 26 + (s.Strike ? 4 : 0), by = 31 + drop + s.Bob;
        float tilt = rear ? -7 : 0;   // the front rises when it rears
        Vector2 head = low ? new(bx + 24, by + 1) : rear ? new(bx + 15, 8 + drop) : new(bx + 19, by - 15 + (s.Sleep ? 3 : 0));

        // Legs: the far pair, then the body, then the near pair.
        void Legs(bool far)
        {
            for (int pair = 0; pair < 2; pair++)
            {
                bool front = pair == 1;
                float hipX = bx + (front ? 10 : -9) + (far ? -2 : 0), hipY = by + 4 + (front ? tilt : 0);
                float step = s.Walk ? ((s.Step + pair + (far ? 1 : 0)) % 2 == 0 ? 4 : -4) : 0;
                Vector2 knee, hoof;
                if (s.Sleep || s.Dying) { knee = new(hipX + (front ? 6 : -4), g - 3); hoof = new(hipX + (front ? 10 : 2), g - 1); }
                else if (rear && front) { knee = new(hipX + 6, hipY - 2); hoof = new(hipX + 4, hipY + 6); }
                else if (low && front) { knee = new(hipX + 6, (hipY + g) / 2); hoof = new(hipX + 9, g); }
                else { knee = new(hipX + step * 0.5f + (front ? 1 : -2), (hipY + g) / 2 + 1); hoof = new(hipX + step, g); }
                Limb(c, new Vector2(hipX, hipY), knee, hoof, far ? StagD : StagM, far ? StagM : StagL, 2);
                c.Rect(R(hoof.X) - 1, R(hoof.Y) - 1, 3, 2, StagDeep);
                // Wisps of shadow trailing off the leg.
                c.Set(R(knee.X) - 2, R(knee.Y) + 1, Wisp);
                c.Set(R(knee.X) - 3, R(knee.Y) + 3, Wisp * 0.7f);
            }
        }
        Legs(true);

        // The body, the neck and the head.
        if (rear)
        {
            c.Ball(bx - 2, by, 12, 8, StagL, StagM, StagD);
            c.Ball(bx + 9, by - 6, 9, 8, StagL, StagM, StagD);
        }
        else c.Ball(bx, by, 16, 8, StagL, StagM, StagD, 0.45f, -0.25f);
        c.Line(R(bx + 11), R(by - 3 + tilt), R(head.X - 2), R(head.Y + 2), StagM, 6);
        c.Line(R(bx + 10), R(by - 6 + tilt), R(head.X - 3), R(head.Y - 1), StagL);
        // A short tail and wisps trailing off the back.
        c.Line(R(bx - 15), R(by - 4), R(bx - 18), R(by - 6), StagM, 2);
        foreach (var (dx, dy) in new[] { (-12, -8), (-6, -9), (-16, -10), (0, -9) }) c.Set(R(bx + dx), R(by + dy), Wisp);
        // The head: long, the muzzle pointing ahead (down when it charges).
        var muzzle = low ? head + new Vector2(6, 4) : head + new Vector2(7, 3);
        c.Ball(head.X, head.Y, 5, 4, StagL, StagM, StagD);
        c.Line(R(head.X + 2), R(head.Y + 1), R(muzzle.X), R(muzzle.Y), StagM, 3);
        c.Set(R(muzzle.X) + 1, R(muzzle.Y), StagDeep);
        c.Poly(StagM, new Vector2(head.X - 3, head.Y - 2), new Vector2(head.X - 7, head.Y - 6), new Vector2(head.X - 2, head.Y - 4));   // an ear
        bool awake = !s.Sleep && !s.Down;
        if (awake) { c.Rect(R(head.X + 1), R(head.Y - 1), 2, 1, StagEye); c.Set(R(head.X + 2), R(head.Y - 1), Color.White); }
        else c.HLine(R(head.X), R(head.X + 2), R(head.Y - 1), StagDeep);

        // The antlers: back and up, thrust forward when it charges, blazing when it rears.
        var aroot = head + new Vector2(-1, -4);
        var dirFar = low ? Vector2.Normalize(new Vector2(1, -0.35f)) : Vector2.Normalize(new Vector2(-0.55f, -1));
        var dirNear = low ? Vector2.Normalize(new Vector2(1, -0.7f)) : Vector2.Normalize(new Vector2(0.15f, -1));
        Antler(c, aroot + new Vector2(-1, 0), dirFar, false, rear);
        Antler(c, aroot, dirNear, true, rear);

        Legs(false);
        return c;
    }

    // ---------------------------------------------------------------- the amber scorpion

    static readonly Color AmberL = Hex(0xFFDA7A), AmberM = Hex(0xE8A83A), AmberD = Hex(0xB06E1C), AmberDeep = Hex(0x6A3E0E);
    static readonly Color StingerTip = Hex(0x3A2410), StingGlow = Hex(0xFF6A30), Sand = Hex(0xD8C08E), SandD = Hex(0xB09A6A);

    /// <summary>A pincer: an arm out to a big claw, its two jaws open or shut.</summary>
    static void Pincer(Canvas c, Vector2 from, Vector2 claw, bool open, bool near)
    {
        Color m = near ? AmberM : AmberD, l = near ? AmberL : AmberM;
        var elbow = (from + claw) / 2 + new Vector2(0, -3);
        Limb(c, from, elbow, claw, m, l, near ? 3 : 2);
        c.Ball(claw.X, claw.Y, near ? 4 : 3, near ? 3 : 2.5f, l, m, AmberD);
        int gap = open ? 3 : 1;
        c.Line(R(claw.X + 2), R(claw.Y - 1), R(claw.X + 7), R(claw.Y - 1 - gap), m, 2);
        c.Line(R(claw.X + 2), R(claw.Y + 1), R(claw.X + 7), R(claw.Y + 1 + gap / 2), m, 2);
        c.Set(R(claw.X + 7), R(claw.Y - 1 - gap), AmberDeep);
    }

    /// <summary>
    /// A giant golden scorpion: an amber body in plates, two big pincers, eight legs, and a long tail curled up over
    /// its back to a dark stinger with a burning tip. It cocks its tail high with its pincers open (6) and stabs it
    /// forward over its head (7), arches it dripping venom (8), lies half dug into the sand (9) as it comes, and ends
    /// on its back with its legs curled.
    /// </summary>
    static Canvas MakeScorpion(int f)
    {
        var c = new Canvas(ScorpionW, ScorpionH);
        var s = new Stance(f);
        const int g = ScorpionH - 1;
        if (s.Dead)
        {
            c.Ball(30, g - 6, 17, 6, AmberL, AmberM, AmberD);
            for (int i = 0; i < 4; i++) Limb(c, new Vector2(22 + i * 6, g - 10), new Vector2(20 + i * 6, g - 15), new Vector2(23 + i * 6, g - 17), AmberD, AmberM, 1);
            for (int i = 0; i < 6; i++) c.Ellipse(12 - i * 1.5f, g - 5 - i * 0.5f, 3, 2, AmberM);
            c.Line(2, g - 8, 0, g - 11, StingerTip, 2);
            Pincer(c, new Vector2(44, g - 6), new Vector2(52, g - 4), false, true);
            return c;
        }
        float sink = s.Sleep ? 10 : s.Rise ? 5 : s.Dying ? 3 : 0;
        float bx = 30 + (s.Strike ? 2 : 0), by = 28 + sink + s.Bob;

        // Legs, far side first: four bent legs each side.
        void Legs(bool far)
        {
            for (int i = 0; i < 4; i++)
            {
                float hipX = bx - 9 + i * 6 + (far ? -1 : 1);
                float step = s.Walk ? ((s.Step + i + (far ? 1 : 0)) % 2 == 0 ? 2.5f : -2.5f) : 0;
                var hip = new Vector2(hipX, by + 1);
                var knee = new Vector2(hipX + step * 0.5f + (i < 2 ? -3 : 3), by - 3 + (far ? 1 : 0));
                var foot = new Vector2(hipX + step + (i < 2 ? -5 : 5), s.Sleep ? by + 4 : g);
                Limb(c, hip, knee, foot, far ? AmberD : AmberM, far ? AmberM : AmberL, far ? 1 : 2);
            }
        }
        if (!s.Sleep) Legs(true);

        // The tail: segments curling up over the back to the stinger, cocked or stabbing or dripping.
        Vector2[] tail;
        if (s.Windup) tail = new Vector2[] { new(bx - 14, by - 1), new(bx - 18, by - 9), new(bx - 16, by - 18), new(bx - 9, by - 24), new(bx - 1, by - 26), new(bx + 5, by - 23) };
        else if (s.Strike) tail = new Vector2[] { new(bx - 14, by - 1), new(bx - 14, by - 10), new(bx - 7, by - 17), new(bx + 3, by - 20), new(bx + 13, by - 18), new(bx + 21, by - 12) };
        else if (s.Cast) tail = new Vector2[] { new(bx - 14, by - 1), new(bx - 19, by - 10), new(bx - 17, by - 20), new(bx - 10, by - 26), new(bx - 2, by - 27), new(bx + 3, by - 22) };
        else tail = new Vector2[] { new(bx - 14, by - 1), new(bx - 17, by - 8), new(bx - 14, by - 15), new(bx - 8, by - 19), new(bx - 1, by - 19), new(bx + 4, by - 15 + s.Bob) };
        for (int i = 0; i < tail.Length - 1; i++)
        {
            float r = 3.6f - i * 0.35f;
            c.Ball(tail[i].X, tail[i].Y, r, r, AmberL, AmberM, AmberD);
            c.Line(R(tail[i].X), R(tail[i].Y), R(tail[i + 1].X), R(tail[i + 1].Y), AmberM, 3);
        }
        // The stinger: a dark bulb with a curved burning tip.
        var bulb = tail[^1];
        var prev = tail[^2];
        var dir = Vector2.Normalize(bulb - prev);
        c.Ball(bulb.X, bulb.Y, 2.8f, 2.6f, AmberD, StingerTip, StingerTip);
        var tip = bulb + dir * 4 + new Vector2(0, 2);
        c.Line(R(bulb.X), R(bulb.Y), R(tip.X), R(tip.Y), StingerTip, 2);
        c.Set(R(tip.X), R(tip.Y), s.Sleep || s.Down ? StingerTip : StingGlow);
        if (s.Cast)
            for (int i = 1; i <= 3; i++) c.Set(R(tip.X), R(tip.Y) + i * 2, Hex(0x9AE04A));   // venom dripping

        // The body: a long plated back, darker seams between the plates.
        c.Ball(bx, by, 15, 6.5f, AmberL, AmberM, AmberD, 0.45f, -0.25f);
        for (int i = 0; i < 5; i++) c.VLine(R(bx - 10 + i * 5), R(by - 5), R(by + 3), AmberD);
        // The head end and its eyes.
        c.Ball(bx + 12, by - 1, 6, 4.5f, AmberL, AmberM, AmberD);
        if (!s.Sleep && !s.Down) { c.Set(R(bx + 13), R(by - 4), Hex(0xFF3A2A)); c.Set(R(bx + 15), R(by - 4), Hex(0xFF3A2A)); }

        // Pincers: the far one, then the near one, open when it gathers itself.
        bool open = s.Windup || s.Cast;
        float reach = s.Strike ? 4 : 0;
        Pincer(c, new Vector2(bx + 14, by - 2), new Vector2(bx + 20 + reach, by - 6), open, false);
        if (!s.Sleep) Legs(false);
        Pincer(c, new Vector2(bx + 15, by + 1), new Vector2(bx + 22 + reach, by + 2), open, true);

        // Half dug into the sand as it comes.
        if (s.Sleep || s.Rise)
        {
            float mh = s.Sleep ? 9 : 5;
            c.Ellipse(31, g - 1, 30, mh, Sand);
            for (int i = 0; i < 10; i++) c.Set(4 + i * 6, g - 1 - (i % 3), SandD);
        }
        return c;
    }

    // ---------------------------------------------------------------- the summoning items

    /// <summary>The fifteen summoning items, each a little picture of what it calls (painted after the icons are cleared).</summary>
    static void BuildSummonIcons()
    {
        Canvas Icon(Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            return c;
        }
        void Put(string id, Action<Canvas> paint) => Icons[id] = Bake(Icon(paint), "icon_" + id);

        Put("harvest_lantern", c =>
        {
            // A carved pumpkin with a coal glowing inside, and a wire handle.
            c.Line(4, 4, 8, 1, Hex(0x8A8A94)); c.Line(8, 1, 12, 4, Hex(0x8A8A94));
            c.Ball(8, 10, 6, 5, PkL, PkM, PkD);
            c.VLine(6, 6, 14, PkRib); c.VLine(10, 6, 14, PkDeep);
            c.Rect(7, 4, 2, 2, PkStem);
            c.Poly(PkGlow, new Vector2(4, 10), new Vector2(7, 10), new Vector2(5.5f, 7.5f));
            c.Poly(PkGlow, new Vector2(9, 10), new Vector2(12, 10), new Vector2(10.5f, 7.5f));
            c.HLine(5, 11, 12, PkGlow); c.Set(8, 12, PkM);
        });
        Put("straw_effigy", c =>
        {
            // A little straw man bound with twine.
            c.Ball(8, 4, 3, 3, ScStraw, ScStraw, ScStrawD);
            c.Rect(6, 7, 5, 6, ScStraw);
            c.VLine(7, 7, 12, ScStrawD);
            c.Line(2, 8, 13, 8, ScStrawD, 2);
            c.Line(6, 13, 4, 15, ScStraw); c.Line(10, 13, 12, 15, ScStraw);
            c.HLine(5, 11, 10, Twine); c.HLine(6, 10, 6, Twine);
            c.Set(7, 4, Stitch); c.Set(9, 4, Stitch);
        });
        Put("heartwood_seed", c =>
        {
            // A big wooden seed veined with green, beating.
            c.Ball(8, 9, 5, 6, BarkL, BarkM, BarkD);
            c.Line(8, 4, 8, 14, TrMossL);
            c.Line(8, 8, 5, 6, TrMossM); c.Line(8, 10, 11, 8, TrMossM);
            c.Ellipse(8, 9, 1.5f, 1.5f, TreeEye);
            SmallLeaf(c, 8, 3, 4, -2, CanopyL, CanopyD);
        });
        Put("royal_jelly", c =>
        {
            // A little gold-lidded jar of glowing jelly.
            c.Rect(4, 6, 8, 8, Jelly);
            c.Rect(5, 7, 6, 6, BeeGold);
            c.VLine(5, 7, 12, Hex(0xFFF6D0));
            c.Rect(3, 4, 10, 2, PkCrown);
            c.HLine(3, 12, 5, PkCrownD);
            c.Set(10, 9, BeeGoldM); c.Set(7, 11, BeeGoldM);
        });
        Put("golden_trowel", c =>
        {
            // A trowel of solid gold with a wooden handle.
            c.Poly(Hex(0xFFD84A), new Vector2(3, 2), new Vector2(10, 4), new Vector2(11, 9), new Vector2(5, 9));
            c.Line(4, 3, 9, 5, Hex(0xFFF2A0));
            c.Line(9, 8, 12, 11, Hex(0xB08A20), 2);
            c.Line(12, 11, 14, 14, Haft, 3);
        });
        Put("bog_lily", c =>
        {
            // A dark lily on a pad, wet.
            c.Ellipse(8, 12, 6.5f, 2.5f, Pad);
            c.HLine(3, 13, 11, PadL);
            c.Poly(Hex(0x6A3A8A), new Vector2(4, 10), new Vector2(12, 10), new Vector2(11, 4), new Vector2(8, 7), new Vector2(5, 4));
            c.Poly(Hex(0x9A5AC0), new Vector2(6, 9), new Vector2(10, 9), new Vector2(8, 3));
            c.Set(8, 8, Hex(0xFFE070));
        });
        Put("storm_feather", c =>
        {
            // A silver feather crackling.
            c.Line(3, 14, 12, 2, Hex(0x9AA4B4), 1);
            c.Poly(Hex(0xE2E8F2), new Vector2(4, 12), new Vector2(12, 2), new Vector2(13, 6), new Vector2(7, 13));
            c.Poly(Hex(0xC4CCDA), new Vector2(4, 12), new Vector2(12, 2), new Vector2(8, 5), new Vector2(3, 9));
            c.Line(9, 6, 11, 9, Bolt); c.Line(11, 9, 10, 11, Bolt);
        });
        Put("ember_egg", c =>
        {
            // An egg baked hard, glowing through its cracks.
            c.Ball(8, 9, 5, 6, LavaL, LavaM, LavaD);
            c.Line(5, 6, 8, 9, LavaCrack); c.Line(8, 9, 7, 13, LavaCrack); c.Line(8, 9, 11, 8, LavaCrack);
            c.Set(8, 9, LavaHot); c.Set(6, 7, LavaHot);
        });
        Put("snow_globe", c =>
        {
            // A glass ball on a wooden foot, snow swirling.
            c.Rect(4, 13, 8, 2, Haft);
            c.Ball(8, 8, 5.5f, 5.5f, Hex(0xEAF6FF), Hex(0xBEE0F6), Hex(0x8AB8DC));
            c.Ellipse(8, 11, 4, 1.5f, Color.White);
            foreach (var (x, y) in new[] { (6, 5), (9, 6), (7, 8), (10, 9), (5, 9) }) c.Set(x, y, Color.White);
            c.Set(5, 4, Color.White);
        });
        Put("glowcap_spore", c =>
        {
            // A glowing spore the size of a fist.
            c.Ball(8, 8, 5.5f, 5.5f, Hex(0xE8FFC0), ShroomEye, Hex(0x7AC04A));
            foreach (var (x, y) in new[] { (5, 6), (10, 5), (11, 10), (6, 11) }) c.Set(x, y, CapM);
            c.Set(7, 6, Color.White);
        });
        Put("brass_key", c =>
        {
            // A big brass winding key.
            c.Ellipse(5, 5, 3, 3, BrassM); c.Ellipse(5, 5, 1.2f, 1.2f, Color.Transparent);
            c.Set(5, 5, BrassDeep);
            c.Line(7, 7, 13, 13, BrassL, 2);
            c.Line(11, 13, 13, 11, BrassD, 2);
            c.Line(9, 11, 11, 9, BrassD, 1);
        });
        Put("moon_lantern", c =>
        {
            // A silk lantern with moonlight in it.
            c.Line(8, 1, 8, 3, Hex(0x8A8A94));
            c.Ball(8, 9, 5, 6, MothL, MothM, MothD);
            for (int y = 5; y <= 13; y += 3) c.HLine(4, 12, y, MothD);
            c.Ellipse(8, 9, 2.5f, 2.5f, MoonMark);
            c.Set(7, 8, Color.White);
        });
        Put("prism_shard", c =>
        {
            // A crystal shard throwing a rainbow.
            c.Poly(CbCrystal, new Vector2(8, 1), new Vector2(12, 8), new Vector2(8, 15), new Vector2(4, 8));
            c.Poly(CbCrystalL, new Vector2(8, 1), new Vector2(8, 15), new Vector2(4, 8));
            c.Line(8, 3, 8, 13, CbCrystalD);
            c.Set(12, 3, Hex(0xFF6A6A)); c.Set(13, 4, Hex(0xFFD84A)); c.Set(14, 5, Hex(0x6AD8FF));
        });
        Put("antler_charm", c =>
        {
            // A charm of bone tied with dark thread, a green glow in it.
            c.Line(4, 14, 9, 4, Hex(0xE8DCC0), 2);
            c.Line(7, 8, 3, 4, Hex(0xE8DCC0));
            c.Line(8, 6, 12, 2, Hex(0xE8DCC0));
            c.HLine(5, 9, 11, Hex(0x3A2A4A)); c.HLine(5, 9, 12, Hex(0x3A2A4A));
            c.Ellipse(11, 10, 2.5f, 2.5f, AntlerM);
            c.Set(11, 9, AntlerL);
        });
        Put("amber_idol", c =>
        {
            // A little scorpion set in a drop of amber.
            c.Ball(8, 8, 6, 6, Hex(0xFFE09A), AmberL, AmberM);
            c.Rect(6, 8, 5, 2, AmberDeep);
            c.Line(6, 8, 5, 5, AmberDeep); c.Line(5, 5, 8, 4, AmberDeep);
            c.Set(12, 8, AmberDeep); c.Set(12, 10, AmberDeep);
            c.Set(6, 5, Color.White);
        });
    }
}
