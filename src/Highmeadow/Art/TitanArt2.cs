using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The bone colossus, the wraith lord and the archmage, on the same frames as the other great bosses.</summary>
public static partial class Sprites
{
    public const int ColossusW = 54, ColossusH = 60, WraithW = 46, WraithH = 58, ArchmageW = 38, ArchmageH = 54;

    // ---------------------------------------------------------------- the bone colossus

    static readonly Color CBoneL = Hex(0xF4ECD8), CBoneM = Hex(0xD6CAAA), CBoneD = Hex(0x9C8E6E), CBoneDeep = Hex(0x5E5240), BoneGap = Hex(0x3A2E2A);
    static readonly Color SoulL = Hex(0xD8FFFF), Soul = Hex(0x7AF0FF), SoulD = Hex(0x2A9AB8), Horn = Hex(0x8A7A5E), HornD = Hex(0x5E5040);

    /// <summary>A bone: a thick bar lit along its top, dark beneath, with a knob at each end.</summary>
    static void CBone(Canvas c, float x0, float y0, float x1, float y1, int thick, bool knobs = true)
    {
        int ax = (int)MathF.Round(x0), ay = (int)MathF.Round(y0), bx = (int)MathF.Round(x1), by = (int)MathF.Round(y1);
        c.Line(ax, ay + 1, bx, by + 1, CBoneD, thick);
        c.Line(ax, ay, bx, by, CBoneM, thick);
        if (thick > 2) c.Line(ax, ay - thick / 2, bx, by - thick / 2, CBoneL);
        if (!knobs) return;
        float r = thick * 0.75f + 0.5f;
        c.Ball(ax, ay, r, r, CBoneL, CBoneM, CBoneD);
        c.Ball(bx, by, r, r, CBoneL, CBoneM, CBoneD);
    }

    struct ColossusPose
    {
        public Vector2 Pelvis, Chest, Skull, BackShoulder, FrontShoulder, BackElbow, BackHand, FrontElbow, FrontHand, ClubEnd;
        public Vector2 BackKnee, BackFoot, FrontKnee, FrontFoot;
        public bool Jaw, Bright;
    }

    /// <summary>
    /// The bone colossus: a giant of stacked bones three times a skeleton's height, with a horned skull, a great
    /// ribcage with a cold blue soul glowing inside it, and a club made from some huge thigh bone. It strides (2-5),
    /// heaves the club up over its head (6), smashes it down on the floor (7), raises its arms to call up skeletons
    /// (8), lies as a heap of bones (9), kneels as it pulls itself together (10), and falls apart when beaten.
    /// </summary>
    static Canvas MakeColossus(int f)
    {
        var c = new Canvas(ColossusW, ColossusH);
        const int g = ColossusH - 1;
        if (f == TitanSleep || f >= TitanDie + 1) return BoneHeap(c, f == TitanSleep ? 0 : f - TitanDie);
        bool walk = f is >= TitanWalk and < TitanWindup;
        int k = f - TitanWalk;
        float bob = f == 1 || walk && k % 2 == 1 ? -1 : 0;
        var p = new ColossusPose
        {
            Pelvis = new(24, 37 + bob), Chest = new(25, 26 + bob), Skull = new(33, 11 + bob),
            BackShoulder = new(15, 19 + bob), FrontShoulder = new(34, 19 + bob),
            BackElbow = new(11, 29 + bob), BackHand = new(12, 38 + bob),
            FrontElbow = new(40, 28 + bob), FrontHand = new(43, 31 + bob), ClubEnd = new(49, 15 + bob),
            BackKnee = new(20, 48), BackFoot = new(17, g - 1), FrontKnee = new(30, 48), FrontFoot = new(32, g - 1),
        };
        if (walk)
        {
            int step = k is 0 or 1 ? 1 : -1;
            p.BackFoot.X += step * 4; p.FrontFoot.X -= step * 4;
            p.BackKnee.X += step * 2; p.FrontKnee.X -= step * 2;
            if (k == 1) p.BackFoot.Y -= 3;
            if (k == 3) p.FrontFoot.Y -= 3;
            p.BackHand.X -= step * 2; p.ClubEnd.Y += step;
        }
        switch (f)
        {
            case TitanWindup:
                // The club heaved up and back over its head, both hands on it.
                p.Skull = new(31, 12); p.Chest = new(24, 27);
                p.FrontElbow = new(36, 9); p.FrontHand = new(30, 4); p.ClubEnd = new(12, 3);
                p.BackElbow = new(19, 11); p.BackHand = new(27, 5);
                break;
            case TitanStrike:
                // Smashed down on the floor in front, bent over behind it.
                p.Pelvis = new(25, 39); p.Chest = new(28, 30); p.Skull = new(38, 17);
                p.BackShoulder = new(19, 23); p.FrontShoulder = new(37, 23);
                p.FrontElbow = new(43, 31); p.FrontHand = new(45, 38); p.ClubEnd = new(51, g - 2);
                p.BackElbow = new(30, 33); p.BackHand = new(42, 37);
                p.BackKnee = new(18, 49); p.FrontKnee = new(33, 49); p.BackFoot = new(13, g - 1); p.FrontFoot = new(36, g - 1);
                break;
            case TitanCast:
                // Arms flung up, jaw dropped, its soul blazing: calling the dead up out of the floor.
                p.BackElbow = new(9, 13); p.BackHand = new(6, 4);
                p.FrontElbow = new(41, 12); p.FrontHand = new(44, 6); p.ClubEnd = new(48, 1);
                p.Jaw = true; p.Bright = true;
                break;
            case TitanRise:
            case TitanDie:
                // Down on one knee, leaning on the club.
                p.Pelvis = new(24, 46); p.Chest = new(26, 35); p.Skull = new(34, 22 + (f == TitanDie ? 4 : 0));
                p.BackShoulder = new(16, 28); p.FrontShoulder = new(35, 28);
                p.BackElbow = new(12, 38); p.BackHand = new(16, 46);
                p.FrontElbow = new(41, 36); p.FrontHand = new(43, 42); p.ClubEnd = new(45, g - 1);
                p.BackKnee = new(16, g - 3); p.BackFoot = new(8, g - 1); p.FrontKnee = new(33, 50); p.FrontFoot = new(33, g - 1);
                p.Jaw = f == TitanDie;
                break;
        }
        PaintColossus(c, p, f);
        return c;
    }

    static void PaintColossus(Canvas c, ColossusPose p, int f)
    {
        bool dim = f == TitanDie;
        // The back arm and leg, darker, behind everything.
        CBone(c, p.BackShoulder.X, p.BackShoulder.Y, p.BackElbow.X, p.BackElbow.Y, 3);
        CBone(c, p.BackElbow.X, p.BackElbow.Y, p.BackHand.X, p.BackHand.Y, 2);
        c.Ball(p.BackHand.X, p.BackHand.Y, 2.5f, 2.5f, CBoneM, CBoneD, CBoneDeep);
        CBone(c, p.Pelvis.X - 3, p.Pelvis.Y + 2, p.BackKnee.X, p.BackKnee.Y, 3);
        CBone(c, p.BackKnee.X, p.BackKnee.Y, p.BackFoot.X, p.BackFoot.Y, 3);
        c.Rect((int)p.BackFoot.X - 3, (int)p.BackFoot.Y - 1, 7, 2, CBoneD);

        // The spine, the pelvis, and the great ribcage with the soul glowing through the gaps.
        CBone(c, p.Pelvis.X, p.Pelvis.Y, p.Chest.X - 1, p.Chest.Y - 8, 2, knobs: false);
        for (float t = 0; t < 1; t += 0.2f)
        {
            var v = Vector2.Lerp(p.Pelvis, p.Chest - new Vector2(1, 8), t);
            c.Rect((int)v.X - 1, (int)v.Y, 3, 1, CBoneL);
        }
        int px = (int)p.Pelvis.X, py = (int)p.Pelvis.Y;
        c.Ball(px, py, 7, 3.5f, CBoneL, CBoneM, CBoneD);
        c.Rect(px - 2, py - 1, 4, 2, BoneGap);
        int cx = (int)p.Chest.X, cy = (int)p.Chest.Y;
        c.Ellipse(cx, cy, 10.5f, 8, BoneGap);
        c.Ball(cx - 1, cy + 1, 3.5f, 3.5f, p.Bright ? SoulL : dim ? SoulD : Soul, dim ? SoulD : Soul, SoulD);
        for (int i = 0; i < 5; i++)
        {
            int y = cy - 7 + i * 3;
            float t = (y + 0.5f - cy) / 8f;
            int half = (int)(10.5f * MathF.Sqrt(Math.Max(0, 1 - t * t)));
            c.HLine(cx - half, cx + half - 1, y, CBoneM);
            c.HLine(cx - half + 1, cx + half - 2, y - 1 < cy - 8 ? y : y, CBoneM);
            c.HLine(cx - half, cx - half + 2, y, CBoneL);
            c.Set(cx + half - 1, y, CBoneD);
            c.HLine(cx - half + 1, cx + half - 2, y + 1, CBoneD);
        }
        c.VLine(cx + 5, cy - 7, cy + 5, CBoneM);                // the breastbone
        c.VLine(cx + 6, cy - 7, cy + 5, CBoneD);
        // Collarbones across the shoulders.
        CBone(c, p.BackShoulder.X, p.BackShoulder.Y, p.FrontShoulder.X, p.FrontShoulder.Y, 2, knobs: false);
        c.Ball(p.BackShoulder.X, p.BackShoulder.Y, 3.5f, 3, CBoneM, CBoneD, CBoneDeep);

        // The front leg.
        CBone(c, p.Pelvis.X + 3, p.Pelvis.Y + 2, p.FrontKnee.X, p.FrontKnee.Y, 3);
        CBone(c, p.FrontKnee.X, p.FrontKnee.Y, p.FrontFoot.X, p.FrontFoot.Y, 3);
        c.Rect((int)p.FrontFoot.X - 3, (int)p.FrontFoot.Y - 1, 8, 2, CBoneM);
        c.HLine((int)p.FrontFoot.X - 3, (int)p.FrontFoot.X + 4, (int)p.FrontFoot.Y - 1, CBoneL);

        // The skull: big and horned, a dark socket with a cold blue eye, a jaw of square teeth.
        int sx = (int)p.Skull.X, sy = (int)p.Skull.Y;
        // Two great horns curving up and forward off the crown, the far one darker.
        c.Line(sx - 5, sy - 3, sx - 8, sy - 9, HornD, 3);
        c.Line(sx - 8, sy - 9, sx - 5, sy - 13, HornD, 2);
        c.Set(sx - 3, sy - 14, HornD);
        c.Line(sx - 2, sy - 4, sx - 3, sy - 10, Horn, 3);
        c.Line(sx - 3, sy - 10, sx + 1, sy - 13, Horn, 2);
        c.Set(sx + 3, sy - 14, Horn);
        c.Set(sx + 4, sy - 14, HornD);
        c.Line(sx - 2, sy - 5, sx - 3, sy - 9, CBoneL);
        c.Ball(sx, sy, 7, 6.2f, CBoneL, CBoneM, CBoneD);
        c.Ball(sx + 3, sy + 3, 4.5f, 3.5f, CBoneL, CBoneM, CBoneD);   // the face, jutting forward
        c.Ellipse(sx + 3, sy, 2.2f, 2.2f, BoneGap);
        if (!dim)
        {
            c.Rect(sx + 3, sy - 1, 2, 2, p.Bright ? SoulL : Soul);
            c.Set(sx + 4, sy - 1, Color.White);
        }
        else c.Set(sx + 3, sy, SoulD);
        c.Rect(sx + 6, sy + 2, 1, 2, BoneGap);                      // the nose
        int jy = sy + 5 + (p.Jaw ? 3 : 0);
        if (p.Jaw) c.Rect(sx + 1, sy + 6, 7, 3, BoneGap);
        c.Rect(sx, jy, 8, 3, CBoneM);
        c.HLine(sx, sx + 7, jy + 2, CBoneD);
        for (int tx = sx + 1; tx <= sx + 7; tx += 2) c.Set(tx, jy, CBoneL);
        for (int tx = sx + 2; tx <= sx + 7; tx += 2) c.Set(tx, jy, BoneGap);
        c.HLine(sx + 1, sx + 7, sy + 5, CBoneL);                     // the upper teeth

        // The front arm and the club: a huge thigh bone, knobbed at both ends.
        CBone(c, p.FrontHand.X, p.FrontHand.Y, p.ClubEnd.X, p.ClubEnd.Y, 4);
        c.Ball(p.ClubEnd.X, p.ClubEnd.Y, 4.2f, 4.2f, CBoneL, CBoneM, CBoneD);
        c.Set((int)p.ClubEnd.X + 1, (int)p.ClubEnd.Y + 1, CBoneDeep);
        c.Set((int)p.ClubEnd.X - 2, (int)p.ClubEnd.Y + 2, CBoneDeep);
        CBone(c, p.FrontShoulder.X, p.FrontShoulder.Y, p.FrontElbow.X, p.FrontElbow.Y, 3);
        CBone(c, p.FrontElbow.X, p.FrontElbow.Y, p.FrontHand.X, p.FrontHand.Y, 2);
        c.Ball(p.FrontShoulder.X, p.FrontShoulder.Y, 4, 3.5f, CBoneL, CBoneM, CBoneD);
        c.Ball(p.FrontHand.X, p.FrontHand.Y, 2.8f, 2.8f, CBoneL, CBoneM, CBoneD);
        if (p.Bright)
        {
            // Cold blue light at its fingertips.
            c.Set((int)p.BackHand.X, (int)p.BackHand.Y - 3, SoulL);
            c.Set((int)p.FrontHand.X + 1, (int)p.FrontHand.Y - 3, SoulL);
        }
    }

    /// <summary>A heap of bones with the horned skull on top: asleep (0), falling apart (1, 2), scattered flat (3).</summary>
    static Canvas BoneHeap(Canvas c, int k)
    {
        const int g = ColossusH - 1;
        float spread = k == 0 ? 1 : k == 1 ? 0.8f : k == 2 ? 1.05f : 1.25f;
        int rise = k == 1 ? 6 : 0;
        // The ribcage lying on its back.
        c.Ellipse(26, g - 6 - rise, 12 * spread, 5, BoneGap);
        for (int i = 0; i < 5; i++)
        {
            int x = (int)(26 - 10 * spread + i * 5 * spread);
            c.Line(x, g - 2, x + 2, g - 10 - rise, CBoneM, 2);
            c.Set(x + 1, g - 10 - rise, CBoneL);
        }
        // Long bones crossed over each other.
        CBone(c, 8 * spread, g - 2, 22 * spread, g - 8, 3);
        CBone(c, 30, g - 9 - rise, 46 * Math.Min(1, spread), g - 2, 3);
        CBone(c, 12, g - 9, 40, g - 3, 2);
        // The club, lying in front.
        CBone(c, 6, g - 1, 40 * Math.Min(1.15f, spread), g - 1, 3);
        // The skull, on top or rolled off, its horns up, eye dark.
        int sx = k >= 2 ? 44 : 30, sy = k >= 2 ? g - 6 : g - 16 - rise;
        c.Line(sx - 3, sy - 4, sx - 7, sy - 8, Horn, 3);
        c.Line(sx - 7, sy - 8, sx - 6, sy - 11, Horn, 2);
        c.Ball(sx, sy, 6.5f, 5.8f, CBoneL, CBoneM, CBoneD);
        c.Ball(sx + 3, sy + 3, 4, 3, CBoneL, CBoneM, CBoneD);
        c.Ellipse(sx + 3, sy, 2, 2, BoneGap);
        if (k == 1) c.Set(sx + 3, sy, SoulD);
        c.Rect(sx, sy + 5, 7, 2, CBoneM);
        for (int tx = sx + 1; tx <= sx + 6; tx += 2) c.Set(tx, sy + 5, BoneGap);
        return c;
    }

    // ---------------------------------------------------------------- the wraith lord

    static readonly Color CloakL = Hex(0x5E5680), CloakM = Hex(0x3A3352), CloakD = Hex(0x231E36), CloakDeep = Hex(0x141020), Void = Hex(0x07050C);
    static readonly Color WraithEye = Hex(0xB4F0FF), WraithHand = Hex(0xDAD6EA), WCrown = Hex(0x2C2C36), WCrownL = Hex(0x76768A);
    static readonly Color Shaft = Hex(0x4A3A2C), WBladeL = Hex(0xE2E8F0), WBladeM = Hex(0x9AA4B6), WBladeD = Hex(0x5E6678);

    /// <summary>
    /// The wraith lord: a tall shadow in a tattered cloak that trails off into rags where its legs should be, a
    /// crown of black iron spikes on its hood, nothing in the hood but two cold eyes, and a scythe in bony hands.
    /// It glides (2-5, its rags streaming back), raises the scythe high behind it (6), sweeps it low in front (7),
    /// flings its arms wide with its hands blazing to cast (8), lies as an empty cloak with the crown on it (9),
    /// and thins away to nothing but the crown and the scythe when beaten.
    /// </summary>
    static Canvas MakeWraith(int f)
    {
        var c = new Canvas(WraithW, WraithH);
        const int g = WraithH - 1;
        if (f == TitanSleep || f >= TitanDie + 1) return WraithHeap(c, f == TitanSleep ? 0 : f - TitanDie);
        bool walk = f is >= TitanWalk and < TitanWindup, cast = f == TitanCast, rise = f == TitanRise, fading = f == TitanDie;
        int k = f - TitanWalk;
        float lean = walk ? 1 : f == TitanStrike ? 3 : f == TitanWindup ? -1 : 0;
        int top = rise ? 22 : fading ? 10 : 0;
        float hx = 22 + lean, hy = 11 + top;
        // The cloak: shoulders to a wide hem, then rags hanging off it, streaming back as it glides.
        float hemY = 47, flare = cast ? 4 : 0, shoulderY = hy + 7;
        var sl = new Vector2(hx - 8, shoulderY); var sr = new Vector2(hx + 8, shoulderY);
        var hl = new Vector2(8 - flare, hemY); var hr = new Vector2(36 + flare, hemY);
        c.Poly(CloakM, sl, sr, hr, hl);
        c.Poly(CloakL, sl, new Vector2(hx - 3, shoulderY), new Vector2(hl.X + 7, hemY), hl);
        c.Poly(CloakD, new Vector2(hx + 4, shoulderY), sr, hr, new Vector2(hr.X - 8, hemY));
        // Folds running down.
        foreach (float fx in new[] { -2f, 3f })
            c.Line((int)(hx + fx), (int)shoulderY + 3, (int)(hx + fx * 2.6f), (int)hemY - 1, CloakD);
        int sweep = walk ? -3 - (k % 2) : f == 1 ? 1 : 0;
        for (int i = 0; i < 6; i++)
        {
            float x0 = hl.X + i * (hr.X - hl.X) / 6f, w = (hr.X - hl.X) / 6f;
            int len = 5 + (i * 7 + f * 3) % 5 + (walk ? 1 : 0);
            var tip = new Vector2(x0 + w * 0.5f + sweep - (walk ? i * 0.4f : 0), hemY + len);
            c.Poly(i % 2 == 0 ? CloakM : CloakD, new Vector2(x0, hemY - 1), new Vector2(x0 + w, hemY - 1), tip);
        }
        // Thin wisps of shadow at the ends of the rags.
        for (int i = 0; i < 5; i++) c.Set((int)(hl.X + 3 + i * 6 + sweep * 1.5f), g - (i * 3) % 3, CloakDeep);

        // The back arm: a bony hand out of a ragged sleeve.
        var backHand = cast ? new Vector2(hx - 17, hy - 7) : f == TitanWindup ? new Vector2(hx + 3, hy - 2) : f == TitanStrike ? new Vector2(hx + 6, hy + 14) : new Vector2(hx - 11, hy + 21);
        c.Line((int)sl.X + 1, (int)sl.Y + 2, (int)backHand.X, (int)backHand.Y, CloakD, 4);
        c.Rect((int)backHand.X - 1, (int)backHand.Y - 1, 3, 3, WraithHand);
        c.Set((int)backHand.X + 2, (int)backHand.Y, WraithHand);

        // The hood, with only darkness and two eyes inside, and the iron crown on it.
        c.Ball(hx, hy, 8, 8, CloakL, CloakM, CloakD);
        c.Ellipse(hx + 3, hy + 1.5f, 4.6f, 5.2f, Void);
        if (!fading || f % 2 == 0)
        {
            var e = fading ? WraithEye * 0.5f : WraithEye;
            c.Rect((int)hx + 2, (int)hy, 2, 1, e);
            c.Rect((int)hx + 5, (int)hy, 2, 1, e);
            if (!fading) { c.Set((int)hx + 2, (int)hy, Color.White); c.Set((int)hx + 5, (int)hy, Color.White); }
        }
        int cy0 = (int)hy - 7;
        c.Rect((int)hx - 6, cy0, 13, 2, WCrown);
        c.HLine((int)hx - 6, (int)hx + 6, cy0, WCrownL);
        foreach (int sx in new[] { -6, -2, 2, 6 })
        {
            int h = sx is -2 or 2 ? 4 : 3;
            c.VLine((int)hx + sx, cy0 - h, cy0, WCrown);
            c.Set((int)hx + sx, cy0 - h, WCrownL);
        }
        c.Set((int)hx, cy0 + 1, Hex(0x9A2AE8));                      // a violet stone in the crown

        // The front arm and the scythe.
        Vector2 hand, shaftTop, shaftEnd;
        switch (f)
        {
            case TitanWindup:
                hand = new(hx + 6, hy + 4); shaftTop = new(hx - 14, hy - 8); shaftEnd = new(hx + 12, hy + 10);
                break;
            case TitanStrike:
                hand = new(hx + 10, hy + 18); shaftTop = new(hx + 21, hy + 33); shaftEnd = new(hx - 4, hy + 10);
                break;
            case TitanCast:
                hand = new(hx + 16, hy - 8); shaftTop = new(hx + 17, hy - 11); shaftEnd = new(hx + 15, hy + 30);
                break;
            default:
                hand = new(hx + 11, hy + 19); shaftTop = new(hx + 13, hy - 6); shaftEnd = new(hx + 9, g - 4);
                break;
        }
        c.Line((int)shaftEnd.X, (int)shaftEnd.Y, (int)shaftTop.X, (int)shaftTop.Y, Shaft, 2);
        // The blade: a long curve off the top of the shaft, pointing the way it faces (back over it when raised).
        var along = Vector2.Normalize(shaftTop - shaftEnd);
        var side = f == TitanWindup ? new Vector2(-along.Y, along.X) : new Vector2(along.Y, -along.X);
        if (side.X < 0 && f != TitanWindup) side = -side;
        var b0 = shaftTop; var b1 = shaftTop + side * 8 - along * 1; var b2 = shaftTop + side * 11 - along * 5;
        c.Poly(WBladeM, b0, b1, b2, b0 + side * 6 - along * 1.5f);
        c.Line((int)b0.X, (int)b0.Y, (int)b1.X, (int)b1.Y, WBladeL);
        c.Line((int)b1.X, (int)b1.Y, (int)b2.X, (int)b2.Y, WBladeL);
        c.Set((int)b2.X, (int)b2.Y, Color.White);
        c.Line((int)(b0.X + side.X * 4 - along.X), (int)(b0.Y + side.Y * 4 - along.Y), (int)(b2.X - side.X), (int)(b2.Y - side.Y), WBladeD);
        c.Line((int)sr.X - 1, (int)sr.Y + 2, (int)hand.X, (int)hand.Y, CloakM, 4);
        c.Rect((int)hand.X - 1, (int)hand.Y - 1, 3, 3, WraithHand);
        if (cast)
        {
            // Hands blazing with cold light.
            foreach (var h in new[] { hand, backHand })
            {
                c.Set((int)h.X, (int)h.Y - 2, WraithEye);
                c.Set((int)h.X - 2, (int)h.Y, WraithEye);
                c.Set((int)h.X + 2, (int)h.Y - 1, Color.White);
            }
        }
        return c;
    }

    /// <summary>An empty cloak in a heap with the crown on top (asleep, or as it thins away), then only the crown and scythe.</summary>
    static Canvas WraithHeap(Canvas c, int k)
    {
        const int g = WraithH - 1;
        // The scythe, lying along the floor.
        c.Line(3, g - 1, 38, g - 2, Shaft, 2);
        c.Poly(WBladeM, new Vector2(38, g - 2), new Vector2(44, g - 5), new Vector2(43, g - 1));
        c.Line(38, g - 3, 44, g - 5, WBladeL);
        if (k < 3)
        {
            float h = k == 0 ? 11 : k == 1 ? 15 : 7;
            c.Poly(CloakM, new Vector2(7, g), new Vector2(38, g), new Vector2(26, g - h), new Vector2(17, g - h - 1));
            c.Poly(CloakL, new Vector2(7, g), new Vector2(17, g - h - 1), new Vector2(19, g - h + 2), new Vector2(13, g));
            c.Poly(CloakD, new Vector2(30, g), new Vector2(38, g), new Vector2(26, g - h));
            for (int i = 0; i < 4; i++) c.Line(10 + i * 7, g, 12 + i * 7, g - 3, CloakD);
        }
        int cy = k == 3 ? g - 3 : k == 0 ? g - 13 : k == 1 ? g - 17 : g - 9;
        c.Rect(18, cy, 11, 2, WCrown);
        c.HLine(18, 28, cy, WCrownL);
        foreach (int sx in new[] { 18, 21, 25, 28 })
        {
            c.VLine(sx, cy - 3, cy, WCrown);
            c.Set(sx, cy - 3, WCrownL);
        }
        c.Set(23, cy + 1, Hex(0x9A2AE8));
        return c;
    }

    // ---------------------------------------------------------------- the archmage

    static readonly Color AmRobeL = Hex(0x5A48A8), AmRobeM = Hex(0x3A2A7C), AmRobeD = Hex(0x22165A), AmRobeDeep = Hex(0x140C36);
    static readonly Color AmGold = Hex(0xEAC45A), AmGoldD = Hex(0xA8802C), AmRune = Hex(0x9AE8FF), AmBeard = Hex(0xEEEAE2), AmBeardD = Hex(0xB8B4AC);
    static readonly Color AmStaff = Hex(0x5A3A24), AmStaffL = Hex(0x8A603C), AmGem = Hex(0xFF5AE0), AmGemL = Hex(0xFFD8F8), AmGemD = Hex(0xA8208C);

    /// <summary>
    /// The archmage: an old master of the dark mages in a deep indigo robe trimmed with gold and stitched with
    /// glowing runes, a long white beard, a tall crooked hat with a broad brim, and a staff topped with a burning
    /// crystal held in iron claws. It walks (2-5), raises the staff high, the crystal flaring (6), thrusts it
    /// forward to loose its bolts (7), flings its arms wide to call (8), sits bowed in thought with the staff across
    /// its knees (9), and when beaten crumples until only its robe, hat and staff are left on the floor.
    /// </summary>
    static Canvas MakeArchmage(int f)
    {
        var c = new Canvas(ArchmageW, ArchmageH);
        const int g = ArchmageH - 1;
        if (f == TitanSleep) return ArchmageSitting(c);
        if (f >= TitanDie + 1) return ArchmageFallen(c, f - TitanDie - 1);
        bool walk = f is >= TitanWalk and < TitanWindup, cast = f == TitanCast, windup = f == TitanWindup, thrust = f == TitanStrike;
        bool rise = f == TitanRise, stagger = f == TitanDie;
        int k = f - TitanWalk;
        int sway = walk ? (k % 2 == 0 ? 1 : -1) : f == 1 ? 1 : 0;
        int lean = thrust ? 2 : stagger ? -2 : 0;
        int drop = rise ? 6 : 0;
        float hx = 17 + lean, hy = 14 + drop;
        float flare = cast ? 3 : 0;

        // The robe: a long cone from the shoulders to the floor, flared when it casts, the hem swaying.
        var sl = new Vector2(hx - 6, hy + 6); var sr = new Vector2(hx + 6, hy + 6);
        var hl = new Vector2(4 - flare + sway, g + 1); var hr = new Vector2(30 + flare + sway, g + 1);
        c.Poly(AmRobeM, sl, sr, hr, hl);
        c.Poly(AmRobeL, sl, new Vector2(hx - 2, hy + 6), new Vector2(hl.X + 7, g + 1), hl);
        c.Poly(AmRobeD, new Vector2(hx + 3, hy + 6), sr, hr, new Vector2(hr.X - 6, g + 1));
        // Boots peeking out under the hem as it walks.
        if (walk) c.Rect((int)(hx + 2 + sway * 3), g - 1, 4, 2, AmRobeDeep);
        // Gold trim along the hem and down the front, runes glowing between, and a belt.
        c.HLine((int)hl.X, (int)hr.X - 1, g - 2, AmGold);
        c.HLine((int)hl.X, (int)hr.X - 1, g - 1, AmGoldD);
        c.Line((int)hx + 3, (int)hy + 8, (int)(hx + 6 + sway), g - 3, AmGold);
        var rune = cast ? Color.White : AmRune;
        for (int i = 0; i < 4; i++)
        {
            int rx = (int)hl.X + 4 + i * 6, ry = g - 6 - (i % 2) * 2;
            c.Set(rx, ry, rune); c.Set(rx + 1, ry - 1, rune); c.Set(rx, ry - 2, rune);
        }
        c.HLine((int)hx - 5, (int)hx + 6, (int)hy + 18, AmGoldD);
        c.HLine((int)hx - 5, (int)hx + 6, (int)hy + 17, AmGold);
        c.Rect((int)hx + 1, (int)hy + 16, 3, 3, AmGem);                 // a gem on the belt

        // The back arm: a wide bell sleeve.
        var backHand = cast ? new Vector2(hx - 14, hy - 4) : windup ? new Vector2(hx - 3, hy + 2) : new Vector2(hx - 9, hy + 19);
        c.Line((int)sl.X + 1, (int)sl.Y + 1, (int)backHand.X, (int)backHand.Y, AmRobeD, 5);
        c.Rect((int)backHand.X - 1, (int)backHand.Y, 3, 2, AmGold);
        c.Rect((int)backHand.X - 1, (int)backHand.Y + 2, 2, 2, Hex(0xD8B8A0));
        if (cast) { c.Set((int)backHand.X - 2, (int)backHand.Y - 2, AmGemL); c.Set((int)backHand.X, (int)backHand.Y - 3, AmGem); }

        // The beard, flowing down the chest.
        c.Poly(AmBeard, new Vector2(hx - 2, hy + 3), new Vector2(hx + 5, hy + 3), new Vector2(hx + 2 + sway * 0.5f, hy + 16));
        c.Line((int)hx + 2, (int)hy + 5, (int)hx + 2, (int)hy + 13, AmBeardD);
        // The face, in the shadow of the brim, with two pale glowing eyes and a long nose.
        c.Ball(hx + 1, hy + 1, 4, 3.6f, AmRobeDeep, AmRobeDeep, AmRobeDeep);
        c.Set((int)hx + 1, (int)hy + 1, stagger ? AmRune * 0.5f : AmRune);
        c.Set((int)hx + 4, (int)hy + 1, stagger ? AmRune * 0.5f : AmRune);
        c.Set((int)hx + 5, (int)hy + 2, Hex(0xC8A890));
        // The hat: a broad brim, a gold band, and a tall crooked crown with a star on it.
        float tilt = stagger ? -3 : 0;
        c.Ellipse(hx + 1, hy - 3, 10, 2.2f, AmRobeD);
        c.HLine((int)hx - 8, (int)hx + 10, (int)hy - 3, AmRobeM);
        c.Poly(AmRobeM, new Vector2(hx - 5, hy - 3), new Vector2(hx + 7, hy - 3), new Vector2(hx - 1 + tilt, hy - 12), new Vector2(hx - 6 + tilt, hy - 14));
        c.Poly(AmRobeL, new Vector2(hx - 4, hy - 4), new Vector2(hx, hy - 4), new Vector2(hx - 5 + tilt, hy - 13));
        c.HLine((int)hx - 5, (int)hx + 6, (int)hy - 5, AmGold);
        c.Set((int)(hx + 1 + tilt / 2), (int)hy - 9, AmGold);
        c.Set((int)(hx + tilt / 2), (int)hy - 10, AmGold);
        c.Set((int)(hx + 2 + tilt / 2), (int)hy - 10, AmGold);
        c.Set((int)(hx + 1 + tilt / 2), (int)hy - 11, AmGold);

        // The staff, and the crystal burning at its top.
        Vector2 hand, top, foot;
        if (windup) { hand = new(hx + 8, hy - 3); top = new(hx + 12, hy - 13); foot = new(hx + 2, hy + 24); }
        else if (thrust) { hand = new(hx + 10, hy + 12); top = new(ArchmageW - 3, hy + 6); foot = new(hx - 10, hy + 19); }
        else if (cast) { hand = new(hx + 13, hy - 2); top = new(hx + 14, 3); foot = new(hx + 12, hy + 30); }
        else { hand = new(hx + 12, hy + 15); top = new(hx + 13, hy - 9 + drop * 0.3f); foot = new(hx + 12 + sway * 0.5f, g); }
        c.Line((int)foot.X, (int)foot.Y, (int)top.X, (int)top.Y, AmStaff, 2);
        c.Line((int)foot.X - 1, (int)foot.Y, (int)top.X - 1, (int)top.Y, AmStaffL);
        bool blaze = windup || cast || thrust;
        float gr = blaze ? 3.2f : 2.4f;
        int gx = (int)top.X, gy = (int)top.Y - 2;
        c.Line(gx - 2, gy + 3, gx - 3, gy - 1, WCrownL);                // the iron claws round it
        c.Line(gx + 2, gy + 3, gx + 3, gy - 1, WCrownL);
        c.Poly(AmGemD, new Vector2(gx, gy - gr - 1), new Vector2(gx + gr, gy), new Vector2(gx, gy + gr), new Vector2(gx - gr, gy));
        c.Poly(AmGem, new Vector2(gx, gy - gr), new Vector2(gx + gr - 1, gy), new Vector2(gx, gy + gr - 1), new Vector2(gx - gr + 1, gy));
        c.Set(gx - 1, gy - 1, AmGemL);
        c.Set(gx, gy - 1, f % 2 == 0 || blaze ? Color.White : AmGemL);
        if (blaze) { c.Set(gx, gy - 5, AmGemL); c.Set(gx + 4, gy - 3, AmGem); c.Set(gx - 4, gy - 2, AmGem); }
        // The front sleeve to the hand on the staff.
        c.Line((int)sr.X - 1, (int)sr.Y + 1, (int)hand.X, (int)hand.Y, AmRobeL, 4);
        c.Rect((int)hand.X - 1, (int)hand.Y - 1, 3, 1, AmGold);
        c.Rect((int)hand.X, (int)hand.Y, 2, 2, Hex(0xD8B8A0));
        return c;
    }

    /// <summary>Asleep: sitting bowed with the staff across its knees, the hat tipped down over its face, the crystal dim.</summary>
    static Canvas ArchmageSitting(Canvas c)
    {
        const int g = ArchmageH - 1;
        c.Poly(AmRobeM, new Vector2(10, 34), new Vector2(22, 34), new Vector2(32, g + 1), new Vector2(2, g + 1));
        c.Poly(AmRobeL, new Vector2(10, 34), new Vector2(13, 34), new Vector2(8, g + 1), new Vector2(2, g + 1));
        c.Poly(AmRobeD, new Vector2(20, 34), new Vector2(22, 34), new Vector2(32, g + 1), new Vector2(26, g + 1));
        c.HLine(2, 31, g - 1, AmGold);
        c.Poly(AmBeard, new Vector2(15, 38), new Vector2(21, 38), new Vector2(19, 46));
        c.Ball(18, 36, 4, 3.5f, AmRobeDeep, AmRobeDeep, AmRobeDeep);
        c.Ellipse(18, 33, 10, 2.2f, AmRobeD);
        c.Poly(AmRobeM, new Vector2(12, 33), new Vector2(24, 33), new Vector2(15, 23), new Vector2(10, 22));
        c.HLine(12, 23, 31, AmGold);
        c.Line(1, 47, 36, 45, AmStaff, 2);
        c.Poly(AmGemD, new Vector2(36, 42), new Vector2(38, 45), new Vector2(36, 47), new Vector2(34, 45));
        c.Rect(6, 44, 3, 2, Hex(0xD8B8A0));
        c.Rect(27, 43, 3, 2, Hex(0xD8B8A0));
        return c;
    }

    /// <summary>Crumpling to its knees (0), then only the robe, hat and staff left on the floor (1).</summary>
    static Canvas ArchmageFallen(Canvas c, int k)
    {
        const int g = ArchmageH - 1;
        c.Line(2, g - 1, 34, g - 2, AmStaff, 2);
        c.Poly(AmGemD, new Vector2(34, g - 5), new Vector2(36, g - 2), new Vector2(34, g), new Vector2(32, g - 2));
        int h = k == 0 ? 16 : 7;
        c.Poly(AmRobeM, new Vector2(4, g + 1), new Vector2(30, g + 1), new Vector2(20, g - h), new Vector2(12, g - h));
        c.Poly(AmRobeD, new Vector2(24, g + 1), new Vector2(30, g + 1), new Vector2(20, g - h));
        c.HLine(4, 29, g - 1, AmGold);
        if (k == 0) c.Poly(AmBeard, new Vector2(15, g - h + 2), new Vector2(20, g - h + 2), new Vector2(17, g - h + 8));
        int hy = g - h - 2;
        c.Ellipse(16 + k * 6, hy + 1, 9, 2, AmRobeD);
        c.Poly(AmRobeM, new Vector2(11 + k * 6, hy), new Vector2(21 + k * 6, hy), new Vector2(10 + k * 10, hy - 8 + k * 4));
        c.HLine(11 + k * 6, 20 + k * 6, hy - 1, AmGold);
        return c;
    }
}
