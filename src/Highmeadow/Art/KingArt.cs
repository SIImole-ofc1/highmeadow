using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The hollow king: a giant in old dark plate under a crimson cape and an ermine collar, a gold crown on
/// his great helm, two red embers for eyes behind the visor, and a sword as long as a man is tall.
/// </summary>
public static partial class Sprites
{
    /// <summary>
    /// King frames, facing right: idle 0-1, walk 2-5, the sword raised 6, the swing 7, crouched to charge 8,
    /// slumped on his throne 9, staggered with the sword in the floor 10, falling 11-13, pulling his sword out of the floor 14 and holding it up 15.
    /// </summary>
    public static Sprite King = null!;
    public const int KingW = 72, KingH = 64, KingFeetX = 28, KingFrames = 16;
    public const int KingWalk = 2, KingWindup = 6, KingSwing = 7, KingCharge = 8, KingThrone = 9, KingStagger = 10, KingFall = 11, KingDraw = 14, KingSalute = 15;
    /// <summary>Where the point of his sword is in the frame where he holds it straight up.</summary>
    public static readonly Point KingBlade = new(41, 4);

    static readonly Color PlateL = Hex(0x9AA2B4), PlateM = Hex(0x646C80), PlateD = Hex(0x3C4252), PlateDeep = Hex(0x262A36);
    static readonly Color CapeL = Hex(0xD24456), CapeM = Hex(0xA02636), CapeD = Hex(0x661424);
    static readonly Color Crown = Hex(0xF4CC52), CrownD = Hex(0xB8862A), Ruby = Hex(0xE8304A);
    static readonly Color Ermine = Hex(0xF2EEE6), ErmineD = Hex(0xC8C2B6);
    static readonly Color BladeL = Hex(0xF2F6FF), BladeM = Hex(0xB4C0D4), BladeD = Hex(0x6C7890);
    static readonly Color KingEye = Hex(0xFF5A3A);

    static void BuildKing()
    {
        var sheet = new Canvas(KingW * KingFrames, KingH);
        for (int f = 0; f < KingFrames; f++)
        {
            var c = MakeKing(f);
            c.Outline(Night);
            sheet.Blit(c, f * KingW, 0);
        }
        King = Bake(sheet, "king");
    }

    struct KingPose
    {
        public Vector2 Body, Head, Hand, BackHand;
        public float Sword;          // the blade's angle: 0 points ahead, a half-turn up is -pi/2
        public int BackLeg, FrontLeg, BackLift, FrontLift, Bend, Cape;
        public bool Seated, Bowed;
    }

    static Canvas MakeKing(int f)
    {
        var c = new Canvas(KingW, KingH);
        if (f == KingFall + 2) return KingFallen(c);
        int bob = f < 2 ? f : f < 6 ? (f % 2) : 0;
        var p = new KingPose
        {
            Body = new(27, 40 + bob), Head = new(30, 24 + bob),
            Hand = new(36, 46 + bob), BackHand = new(18, 47 + bob),
            Sword = 1.2f, BackLeg = 22, FrontLeg = 32, Cape = 0,
        };
        if (f >= KingWalk && f < KingWalk + 4)
        {
            int k = f - KingWalk, step = k < 2 ? 1 : -1;
            p.BackLeg -= step * 3;
            p.FrontLeg += step * 3;
            p.BackLift = k == 1 ? 2 : 0;
            p.FrontLift = k == 3 ? 2 : 0;
            p.Hand += new Vector2(step, 0);
            p.Sword = 1.05f + step * 0.12f;
            p.Cape = -step * 2;
        }
        switch (f)
        {
            case KingWindup:
                // Both hands on the hilt high over his shoulder, the blade laid back behind his head.
                p.Body = new(25, 40);
                p.Head = new(27, 24);
                p.Hand = new(27, 20);
                p.BackHand = new(24, 22);
                p.Sword = -2.35f;
                p.BackLeg = 19;
                p.FrontLeg = 33;
                p.Cape = 2;
                break;
            case KingSwing:
                // Thrown forward behind the blade, the sword swept down and out in front of him.
                p.Body = new(30, 41);
                p.Head = new(35, 26);
                p.Hand = new(45, 41);
                p.BackHand = new(41, 42);
                p.Sword = 0.3f;
                p.BackLeg = 20;
                p.FrontLeg = 38;
                p.Cape = -4;
                break;
            case KingCharge:
                // Head down, the blade held level like a lance, the cape streaming out behind.
                p.Body = new(29, 43);
                p.Head = new(35, 29);
                p.Hand = new(40, 46);
                p.BackHand = new(36, 46);
                p.Sword = 0.02f;
                p.BackLeg = 19;
                p.FrontLeg = 36;
                p.Bend = 3;
                p.Cape = -6;
                break;
            case KingThrone:
                // Slumped on his throne, both hands on the pommel of the sword planted before him.
                p.Body = new(27, 45);
                p.Head = new(29, 31);
                p.Hand = new(34, 47);
                p.BackHand = new(31, 47);
                p.Sword = MathHelper.PiOver2;
                p.BackLeg = 31;
                p.FrontLeg = 35;
                p.Seated = true;
                p.Bowed = true;
                break;
            case KingDraw:
                // Both hands on the hilt, leaning back, and the blade coming up out of the stones.
                p.Body = new(24, 41);
                p.Head = new(27, 26);
                p.Hand = new(38, 37);
                p.BackHand = new(35, 40);
                p.Sword = 1.5f;
                p.BackLeg = 17;
                p.FrontLeg = 34;
                p.Bend = 2;
                p.Cape = 1;
                break;
            case KingSalute:
                // Drawn up to his full height, the sword held straight up before his face.
                p.Body = new(27, 39);
                p.Head = new(30, 23);
                p.Hand = new(41, 32);
                p.BackHand = new(17, 46);
                p.Sword = -MathHelper.PiOver2;
                p.BackLeg = 20;
                p.FrontLeg = 34;
                p.Cape = -3;
                break;
            case KingStagger:
            case KingFall:
                // Leaning on the sword stuck in the floor, head hung; then down on one knee.
                bool knee = f == KingFall;
                p.Body = new(26, knee ? 47 : 43);
                p.Head = new(31, knee ? 33 : 29);
                p.Hand = new(38, knee ? 49 : 47);
                p.BackHand = new(34, knee ? 49 : 47);
                p.Sword = 1.5f;
                p.BackLeg = 20;
                p.FrontLeg = 33;
                p.Bend = knee ? 6 : 2;
                p.Bowed = true;
                p.Cape = 2;
                break;
            case KingFall + 1:
                // Pitching forward onto his hands.
                p.Body = new(30, 52);
                p.Head = new(39, 44);
                p.Hand = new(44, 58);
                p.BackHand = new(40, 59);
                p.Sword = 0.15f;
                p.BackLeg = 18;
                p.FrontLeg = 27;
                p.Bend = 8;
                p.Bowed = true;
                p.Cape = 4;
                break;
        }
        PaintKing(c, p);
        return c;
    }

    static void PaintKing(Canvas c, KingPose p)
    {
        const int ground = KingH - 1;
        int bx = (int)p.Body.X, by = (int)p.Body.Y;

        // The cape, hanging from the shoulders and flowing out behind.
        int capeX = bx - 6 + p.Cape;
        c.Poly(CapeD, new(bx - 8, by - 10), new(bx + 3, by - 10), new(capeX + 4, ground - 1), new(capeX - 12, ground - 2), new(capeX - 10, by + 2));
        c.Poly(CapeM, new(bx - 6, by - 9), new(bx + 1, by - 9), new(capeX + 2, ground - 2), new(capeX - 9, ground - 3));
        c.Line(bx - 5, by - 8, capeX - 7, ground - 4, CapeL);

        // Legs: armoured, bent at the knee (forward when he sits on his throne).
        int hip = by + 8;
        foreach (var (lx, lift, dark) in new[] { (p.BackLeg, p.BackLift, true), (p.FrontLeg, p.FrontLift, false) })
        {
            int foot = ground - lift;
            int hx = bx + (dark ? -3 : 3);
            int kx = p.Seated ? lx + 3 : (hx + lx) / 2 + 1 + p.Bend / 2, ky = p.Seated ? hip + 2 : (hip + foot) / 2 + p.Bend / 2;
            c.Line(hx, hip, kx, ky, dark ? PlateDeep : PlateD, 6);
            c.Line(kx, ky, lx, foot - 3, dark ? PlateDeep : PlateM, 5);
            c.Rect(kx - 2, ky - 1, 4, 3, dark ? PlateD : PlateL);                       // the knee cop
            c.Rect(lx - 3, foot - 3, 8, 4, dark ? PlateDeep : PlateD);                   // the sabaton
            c.HLine(lx - 2, lx + 4, foot - 3, dark ? PlateD : PlateM);
        }

        // The arm behind, reaching for the hilt or hanging at his side.
        var backShoulder = new Vector2(bx - 6, by - 6);
        c.Line((int)backShoulder.X, (int)backShoulder.Y, (int)p.BackHand.X, (int)p.BackHand.Y, PlateDeep, 5);
        c.Ball(p.BackHand.X, p.BackHand.Y, 2.6f, 2.6f, PlateM, PlateD, PlateDeep);

        // The body: a barrel of plate, a crimson tabard with gold edging down the front, and a sword belt.
        c.Ball(bx, by, 10, 12, PlateL, PlateM, PlateD);
        c.Rect(bx - 3, by - 6, 7, 15, CapeM);
        c.VLine(bx - 3, by - 6, by + 8, Crown);
        c.VLine(bx + 3, by - 6, by + 8, CrownD);
        c.Rect(bx - 1, by - 2, 3, 3, Crown);                                             // a gold sun on the tabard
        c.Set(bx, by - 1, Ruby);
        c.Rect(bx - 10, by + 6, 20, 2, PlateDeep);
        c.Rect(bx - 1, by + 6, 3, 2, Crown);
        // Faulds over the hips.
        c.Rect(bx - 9, by + 8, 18, 3, PlateD);
        c.HLine(bx - 8, bx + 8, by + 8, PlateM);

        // The ermine collar: white fur with black tails.
        c.Ellipse(bx + 1, by - 10, 10, 3.5f, Ermine);
        c.HLine(bx - 7, bx + 9, by - 8, ErmineD);
        foreach (int sx in new[] { -6, -1, 4, 8 }) c.Set(bx + sx, by - 10 + (sx & 1), Night);

        // The great helm, sunk in the collar; eyes like embers behind the visor slit.
        int hx2 = (int)p.Head.X, hy = (int)p.Head.Y;
        c.Ball(hx2, hy, 6, 7, PlateL, PlateM, PlateD);
        c.Rect(hx2 - 1, hy - 1, 7, 2, PlateDeep);
        c.Set(hx2 + 2, hy - 1, KingEye);
        c.Set(hx2 + 4, hy - 1, KingEye);
        if (!p.Bowed) c.Set(hx2 + 3, hy, PlateDeep);
        c.VLine(hx2 + 2, hy + 2, hy + 5, PlateD);                                         // breathing holes
        c.VLine(hx2 + 4, hy + 2, hy + 4, PlateD);
        // The crown: a gold band with three points and a ruby.
        int cy = hy - 7;
        c.Rect(hx2 - 5, cy, 11, 3, Crown);
        c.HLine(hx2 - 5, hx2 + 5, cy + 2, CrownD);
        foreach (int px in new[] { -5, 0, 5 })
        {
            c.VLine(hx2 + px, cy - 3, cy, Crown);
            c.Set(hx2 + px, cy - 4, CrownD);
        }
        c.VLine(hx2 - 3, cy - 1, cy, Crown);
        c.VLine(hx2 + 3, cy - 1, cy, Crown);
        c.Set(hx2, cy + 1, Ruby);
        c.Set(hx2 - 3, cy + 1, BladeL);
        c.Set(hx2 + 3, cy + 1, BladeL);

        // The sword: a long blade with a fuller, a gold crossguard, a dark grip and a ruby pommel.
        PaintGreatsword(c, p.Hand, p.Sword);

        // The sword arm, in front of it all, with a great pauldron on the shoulder.
        var shoulder = new Vector2(bx + 6, by - 7);
        c.Line((int)shoulder.X, (int)shoulder.Y, (int)p.Hand.X, (int)p.Hand.Y, PlateM, 5);
        c.Ball(shoulder.X, shoulder.Y, 5, 4, PlateL, PlateM, PlateD);
        c.HLine((int)shoulder.X - 4, (int)shoulder.X + 4, (int)shoulder.Y + 3, Crown);
        c.Ball(p.Hand.X, p.Hand.Y, 3, 3, PlateL, PlateM, PlateD);
    }

    static void PaintGreatsword(Canvas c, Vector2 hand, float angle)
    {
        var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var side = new Vector2(-dir.Y, dir.X);
        var guard = hand + dir * 3;
        var tip = hand + dir * 28;
        var pommel = hand - dir * 5;
        c.Line((int)hand.X, (int)hand.Y, (int)pommel.X, (int)pommel.Y, Hex(0x4A2E24), 2);
        c.Ball(pommel.X, pommel.Y, 1.6f, 1.6f, Ruby, Ruby, CapeD);
        c.Line((int)guard.X, (int)guard.Y, (int)tip.X, (int)tip.Y, BladeM, 3);
        var edge = side * 1;
        c.Line((int)(guard.X + edge.X), (int)(guard.Y + edge.Y), (int)(tip.X + edge.X), (int)(tip.Y + edge.Y), BladeD);
        c.Line((int)(guard.X - edge.X), (int)(guard.Y - edge.Y), (int)(tip.X - edge.X * 0.5f), (int)(tip.Y - edge.Y * 0.5f), BladeL);
        var g1 = guard + side * 5;
        var g2 = guard - side * 5;
        c.Line((int)g1.X, (int)g1.Y, (int)g2.X, (int)g2.Y, Crown, 2);
        c.Set((int)g1.X, (int)g1.Y, CrownD);
        c.Set((int)g2.X, (int)g2.Y, CrownD);
    }

    /// <summary>Fallen for good: the cape spread over a heap of plate, the sword beside him, the crown rolled off.</summary>
    static Canvas KingFallen(Canvas c)
    {
        const int ground = KingH - 1;
        c.Ellipse(30, ground - 3, 19, 4, CapeD);
        c.Ellipse(28, ground - 4, 15, 3, CapeM);
        c.Ball(32, ground - 6, 9, 5, PlateL, PlateM, PlateD);
        c.Rect(26, ground - 8, 7, 3, CapeM);
        c.Ellipse(33, ground - 10, 7, 2.5f, Ermine);
        c.Ball(43, ground - 6, 5, 4.5f, PlateL, PlateM, PlateD);                           // the helm, face down
        c.Ball(20, ground - 4, 3, 2.5f, PlateM, PlateD, PlateDeep);                        // a gauntlet
        PaintGreatsword(c, new Vector2(14, ground - 1), 0.02f);
        // The crown, rolled away on its side.
        c.Rect(54, ground - 3, 7, 3, Crown);
        c.HLine(54, 60, ground - 1, CrownD);
        c.VLine(54, ground - 5, ground - 3, Crown);
        c.VLine(60, ground - 5, ground - 3, Crown);
        c.Set(57, ground - 2, Ruby);
        return c;
    }
}
