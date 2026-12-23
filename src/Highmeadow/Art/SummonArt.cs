using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The fifteen bosses called up with summoning items, on the same fourteen frames as the bosses of the ruins:
/// standing 0-1, walking 2-5, gathering itself 6, the blow 7, rearing up to cast or call 8, coming up out of the
/// ground (or down out of the sky) 9-10, hurt 11, and going down 12-13. This file has the pumpkin king, the
/// scarecrow baron, the elder treant, the mushroom matriarch and the bog monarch; <c>SummonArt2.cs</c> and
/// <c>SummonArt3.cs</c> have the rest.
/// </summary>
public static partial class Sprites
{
    public const int PumpkinW = 52, PumpkinH = 50, ScarecrowW = 40, ScarecrowH = 62, TreantW = 72, TreantH = 64;
    public const int MatriarchW = 60, MatriarchH = 54, ToadW = 60, ToadH = 44;

    static void BuildSummoned()
    {
        void Add(MonsterKind kind, int w, int h, int feet, Func<int, Canvas> make)
        {
            TitanMakers[kind] = (make, feet);
            if (_gd != null) Titans[kind] = BigSheet(w, h, feet, kind == MonsterKind.ClockworkKnight ? KnightSalute + 1 : TitanFrames, make, "titan " + kind.ToString().ToLowerInvariant());
        }
        Add(MonsterKind.PumpkinKing, PumpkinW, PumpkinH, 26, MakePumpkinKing);
        Add(MonsterKind.ScarecrowBaron, ScarecrowW, ScarecrowH, 20, MakeScarecrow);
        Add(MonsterKind.ElderTreant, TreantW, TreantH, 36, MakeTreant);
        Add(MonsterKind.MushroomMatriarch, MatriarchW, MatriarchH, 30, MakeMatriarch);
        Add(MonsterKind.BogMonarch, ToadW, ToadH, 30, MakeToad);
        Add(MonsterKind.HiveEmpress, BeeW, BeeH, 27, MakeBee);
        Add(MonsterKind.MoleTyrant, MoleW, MoleH, 30, MakeMole);
        Add(MonsterKind.StormRoc, RocW, RocH, 32, MakeRoc);
        Add(MonsterKind.MoonMoth, MothW, MothH, 32, MakeMoth);
        Add(MonsterKind.Yeti, YetiW, YetiH, 25, MakeYeti);
        Add(MonsterKind.MagmaSalamander, LizardW, LizardH, 32, f => MakeLizard(f, crystal: false));
        Add(MonsterKind.CrystalBasilisk, LizardW, LizardH, 32, f => MakeLizard(f, crystal: true));
        Add(MonsterKind.ClockworkKnight, KnightW, KnightH, 22, MakeKnight);
        Add(MonsterKind.ShadowStag, StagW, StagH, 28, MakeStag);
        Add(MonsterKind.AmberScorpion, ScorpionW, ScorpionH, 31, MakeScorpion);
    }

    /// <summary>The frame, read as a pose: which of the fourteen it is, and the bob of a step.</summary>
    readonly record struct Stance(int F)
    {
        public bool Walk => F is >= TitanWalk and < TitanWindup;
        public int Step => F - TitanWalk;
        public bool Windup => F == TitanWindup;
        public bool Strike => F == TitanStrike;
        public bool Cast => F == TitanCast;
        public bool Sleep => F == TitanSleep;
        public bool Rise => F == TitanRise;
        public bool Hurt => F == TitanDie;
        public bool Dying => F == TitanDie + 1;
        public bool Dead => F == TitanDie + 2;
        public bool Down => F is > TitanDie and < TitanFrames;
        /// <summary>Up a pixel on the second standing frame and on every other step.</summary>
        public float Bob => F == 1 ? -1 : Walk && Step % 2 == 1 ? -1 : 0;
        /// <summary>A swing of -1 or 1 with each step (0 standing).</summary>
        public int Swing => Walk ? (Step % 2 == 0 ? 1 : -1) : 0;
    }

    static int R(float v) => (int)MathF.Round(v);

    /// <summary>A small leaf: a pointed oval with a light side and a dark midrib.</summary>
    static void SmallLeaf(Canvas c, float x, float y, float dx, float dy, Color light, Color dark)
    {
        var tip = new Vector2(x + dx, y + dy);
        var side = new Vector2(-dy, dx) * 0.35f;
        c.Poly(light, new Vector2(x, y), new Vector2(x + dx * 0.5f + side.X, y + dy * 0.5f + side.Y), tip, new Vector2(x + dx * 0.5f - side.X, y + dy * 0.5f - side.Y));
        c.Line(R(x), R(y), R(tip.X), R(tip.Y), dark);
    }

    /// <summary>A thick bending limb: a line from a to b through a bend, dark under, light along the top.</summary>
    static void Limb(Canvas c, Vector2 a, Vector2 bend, Vector2 b, Color mid, Color light, int thick)
    {
        c.Line(R(a.X), R(a.Y), R(bend.X), R(bend.Y), mid, thick);
        c.Line(R(bend.X), R(bend.Y), R(b.X), R(b.Y), mid, thick);
        if (thick > 1)
        {
            c.Line(R(a.X), R(a.Y) - thick / 2, R(bend.X), R(bend.Y) - thick / 2, light);
            c.Line(R(bend.X), R(bend.Y) - thick / 2, R(b.X), R(b.Y) - thick / 2, light);
        }
    }

    // ---------------------------------------------------------------- the pumpkin king

    static readonly Color PkL = Hex(0xFFB447), PkM = Hex(0xF0861C), PkD = Hex(0xB85A12), PkDeep = Hex(0x6E3008), PkRib = Hex(0xCC6A16);
    static readonly Color PkGlow = Hex(0xFFE070), PkHot = Hex(0xFFF8D0), PkGlowD = Hex(0xF09A28);
    static readonly Color VineM = Hex(0x3E7A2E), VineL = Hex(0x6CAE48), VineD = Hex(0x23501C), PkStem = Hex(0x6A5A2A);
    static readonly Color PkCrown = Hex(0xF2CC48), PkCrownD = Hex(0xA8801C), PkJewel = Hex(0xD02838);

    /// <summary>
    /// A giant jack-o'-lantern, ribbed and glowing, crowned in gold on its curling stem, walking on a writhing mass of
    /// vines with leafy vine arms. It squashes down to spring (6), lashes out stretched with a vine arm (7), throws its
    /// arms up with its face blazing to lob or call (8), sits dark and low on curled vines (9) before it wakes, cracks
    /// when it's beaten, and lies in pieces at the end.
    /// </summary>
    static Canvas MakePumpkinKing(int f)
    {
        var c = new Canvas(PumpkinW, PumpkinH);
        var s = new Stance(f);
        const int g = PumpkinH - 1;
        if (s.Dead) return PumpkinSmashed(c);
        float cx = 26, cy = 25 + s.Bob, rx = 17, ry = 13;
        if (s.Windup) { cy += 5; ry -= 2; rx += 1.5f; }
        if (s.Strike) { cy -= 4; ry += 1; rx -= 1; cx += 2; }
        if (s.Cast) cy -= 2;
        if (s.Sleep) { cy = 36; ry = 11.5f; }
        if (s.Rise) cy = 31;
        if (s.Hurt) { cx -= 2; cy += 1; }
        if (s.Dying) { cy = 37; ry = 10.5f; rx = 18; }
        float bottom = cy + ry - 2;

        // The vines it walks on: five tendrils from under the pumpkin to the ground, curling at the tips.
        for (int i = 0; i < 5; i++)
        {
            float rootX = cx - 10 + i * 5;
            float footX = cx - 18 + i * 9 + (s.Walk ? ((i + s.Step) % 2 == 0 ? 2.5f : -2.5f) * (i % 2 == 0 ? 1 : -1) : 0);
            float footY = g;
            if (s.Strike) { footX = rootX - 8 + i; footY = bottom + 9 + (i % 2) * 3; }
            if (s.Sleep || s.Dying) { footX = cx - 20 + i * 10; footY = g; }
            var bend = new Vector2((rootX + footX) / 2 + (i % 2 == 0 ? -3 : 3), (bottom + footY) / 2);
            Limb(c, new Vector2(rootX, bottom), bend, new Vector2(footX, footY - 1), i % 2 == 0 ? VineD : VineM, VineL, 3);
            // The curl.
            int dir = i < 2 ? -1 : 1;
            c.Set(R(footX) + dir, R(footY) - 1, VineM);
            c.Set(R(footX) + dir * 2, R(footY) - 2, VineM);
            c.Set(R(footX) + dir, R(footY) - 3, VineL);
        }

        // The back arm, behind the pumpkin.
        var backHand = s.Cast ? new Vector2(cx - rx - 3, cy - 17) : s.Windup ? new Vector2(cx - rx - 5, cy + 2) : new Vector2(cx - rx - 3, cy + 10 + s.Swing);
        Limb(c, new Vector2(cx - rx + 3, cy + 2), new Vector2(cx - rx - 3, (cy + backHand.Y) / 2), backHand, VineD, VineM, 2);
        SmallLeaf(c, backHand.X, backHand.Y, -4, -2, VineL, VineD);
        SmallLeaf(c, backHand.X, backHand.Y, -2, 4, VineM, VineD);

        // The pumpkin: a ribbed ball, lit from the upper left.
        c.Ball(cx, cy, rx, ry, PkL, PkM, PkD, 0.45f, -0.25f);
        foreach (float rib in new[] { -0.72f, -0.38f, 0.02f, 0.4f, 0.74f })
        {
            for (int y = R(cy - ry + 2); y <= R(cy + ry - 2); y++)
            {
                float dy = (y + 0.5f - cy) / ry;
                float w = MathF.Sqrt(Math.Max(0, 1 - dy * dy));
                int x = R(cx + rib * rx * w);
                c.Set(x, y, rib > 0.3f ? PkDeep : PkRib);
            }
        }
        // Squashed shading at the base, and a shine.
        c.HLine(R(cx - rx * 0.6f), R(cx + rx * 0.6f), R(cy + ry - 1), PkDeep);
        c.Set(R(cx - rx * 0.55f), R(cy - ry * 0.55f), PkHot);
        c.Set(R(cx - rx * 0.5f), R(cy - ry * 0.6f), PkHot);

        // The carved face, set toward the way it looks; glowing from inside, dark while it sleeps.
        bool lit = !s.Sleep && !s.Down;
        bool blaze = s.Cast || s.Windup;
        var fill = lit ? (blaze ? PkHot : PkGlow) : PkDeep;
        var heart = lit ? (blaze ? Color.White : PkHot) : PkDeep;
        float fx = cx + 4;
        void Hole(params Vector2[] pts)
        {
            c.Poly(PkDeep, pts.Select(p => p + new Vector2(-1, -1)).ToArray());
            c.Poly(fill, pts);
        }
        float ey = cy - 2 + (s.Windup ? 1 : 0);
        Hole(new Vector2(fx - 9, ey), new Vector2(fx - 2, ey), new Vector2(fx - 5, ey - 6));
        Hole(new Vector2(fx + 2, ey), new Vector2(fx + 9, ey), new Vector2(fx + 6, ey - 6));
        c.Set(R(fx - 5), R(ey - 2), heart);
        c.Set(R(fx + 6), R(ey - 2), heart);
        // The grin: wide and jagged; wide open when it casts or lunges.
        float my = cy + 3, open = s.Cast || s.Strike ? 3 : 0;
        Hole(new Vector2(fx - 11, my), new Vector2(fx + 11, my - 1), new Vector2(fx + 8, my + 5 + open), new Vector2(fx - 8, my + 5 + open));
        if (lit) c.HLine(R(fx - 6), R(fx + 6), R(my + 2 + open / 2), heart);
        // (The teeth are what the knife left standing: three above, two below.)
        int tall = open > 0 ? 3 : 2;
        void Tooth(float x, float y, int way)
        {
            for (int i = 0; i < tall; i++) c.HLine(R(x) - (tall - 1 - i), R(x) + (tall - 1 - i), R(y) + i * way, i == tall - 1 ? PkD : PkM);
        }
        Tooth(fx - 6, my, 1);
        Tooth(fx + 1, my, 1);
        Tooth(fx + 7, my - 1, 1);
        Tooth(fx - 3, my + 4 + open, -1);
        Tooth(fx + 4, my + 4 + open, -1);

        // The stem, curling, and the little gold crown round its foot.
        float top = cy - ry;
        float tilt = s.Hurt ? -2 : s.Strike ? 1 : 0;
        c.Line(R(cx - 1), R(top + 1), R(cx - 2 + tilt), R(top - 6), PkStem, 2);
        c.Line(R(cx - 2 + tilt), R(top - 6), R(cx + 3 + tilt), R(top - 8), PkStem);
        c.Set(R(cx + 4 + tilt), R(top - 7), PkStem);
        SmallLeaf(c, cx + 2, top - 1, 7, -3, VineL, VineD);
        if (!s.Dying)
        {
            int kx = R(cx - 6 + tilt), ky = R(top - 3);
            c.Rect(kx, ky, 11, 3, PkCrown);
            c.HLine(kx, kx + 10, ky + 2, PkCrownD);
            foreach (int sx in new[] { 0, 5, 10 })
            {
                c.Set(kx + sx, ky - 1, PkCrown);
                c.Set(kx + sx, ky - 2, PkCrown);
            }
            c.Set(kx + 5, ky - 3, PkCrown);
            c.Set(kx + 3, ky + 1, PkJewel);
            c.Set(kx + 8, ky + 1, PkJewel);
        }

        // The front arm: hanging, drawn back, lashing out, or flung up.
        var hand = s.Strike ? new Vector2(PumpkinW - 2, cy + 4) : s.Cast ? new Vector2(cx + rx + 2, cy - 18)
            : s.Windup ? new Vector2(cx + rx - 2, cy - 8) : new Vector2(cx + rx + 4, cy + 10 - s.Swing);
        var elbow = s.Strike ? new Vector2(cx + rx + 6, cy + 1) : new Vector2(cx + rx + 3, (cy + 2 + hand.Y) / 2);
        Limb(c, new Vector2(cx + rx - 3, cy + 3), elbow, hand, VineM, VineL, 2);
        SmallLeaf(c, hand.X, hand.Y, 4, -2, VineL, VineD);
        SmallLeaf(c, hand.X, hand.Y, 2, 4, VineM, VineD);

        // Cracked when beaten.
        if (s.Hurt || s.Dying)
        {
            c.Line(R(cx - 4), R(cy - ry + 2), R(cx), R(cy - 2), PkDeep);
            c.Line(R(cx), R(cy - 2), R(cx - 3), R(cy + 4), PkDeep);
        }
        return c;
    }

    /// <summary>The pumpkin king beaten: smashed in three pieces, its vines limp and its crown tumbled off.</summary>
    static Canvas PumpkinSmashed(Canvas c)
    {
        const int g = PumpkinH - 1;
        for (int i = 0; i < 5; i++) c.HLine(6 + i * 8, 12 + i * 8, g - (i % 2), i % 2 == 0 ? VineD : VineM);
        c.Ball(14, g - 5, 9, 6, PkL, PkM, PkD);
        c.Ball(33, g - 6, 11, 7, PkL, PkM, PkD);
        c.Ball(46, g - 3, 5, 3, PkL, PkM, PkD);
        c.Line(26, g - 10, 30, g - 2, PkDeep);
        c.Poly(PkDeep, new Vector2(30, g - 8), new Vector2(36, g - 9), new Vector2(34, g - 5));
        c.Poly(PkDeep, new Vector2(9, g - 7), new Vector2(15, g - 7), new Vector2(12, g - 10));
        for (int i = 0; i < 5; i++) c.Set(20 + i * 3, g - 1 - (i % 2), Hex(0xF2E6B0));   // seeds
        c.Rect(40, g - 9, 9, 3, PkCrown);
        c.HLine(40, 48, g - 7, PkCrownD);
        c.Set(40, g - 10, PkCrown); c.Set(44, g - 10, PkCrown); c.Set(48, g - 10, PkCrown);
        c.Line(31, g - 13, 30, g - 18, PkStem, 2);
        return c;
    }

    // ---------------------------------------------------------------- the scarecrow baron

    static readonly Color SackL = Hex(0xDCC28C), SackM = Hex(0xB8986A), SackD = Hex(0x86704C), Stitch = Hex(0x3A2A1A);
    static readonly Color CoatL = Hex(0x8A4238), CoatM = Hex(0x642C2E), CoatD = Hex(0x3E1A22), Patch = Hex(0x5A6A3A);
    static readonly Color HatM = Hex(0x2C2634), HatL = Hex(0x4A4256), ScStraw = Hex(0xF2D474), ScStrawD = Hex(0xC29A40);
    static readonly Color TrouserM = Hex(0x4A5A6E), TrouserD = Hex(0x323E4E), ButtonEye = Hex(0xFFDA4A), Twine = Hex(0xA8884A);
    static readonly Color SickleL = Hex(0xDCE2EC), SickleD = Hex(0x7A8494), Haft = Hex(0x6A4A2A), CrowBlack = Hex(0x23202E), CrowBeak = Hex(0xF0B030);

    /// <summary>A few stalks of straw sticking out of a cuff or a hem.</summary>
    static void StrawTuft(Canvas c, int x, int y, int dir)
    {
        c.Line(x, y, x + dir * 2, y + 3, ScStraw);
        c.Line(x + dir, y, x + dir * 3, y + 2, ScStrawD);
        c.Line(x - dir, y, x - dir, y + 3, ScStraw);
    }

    /// <summary>
    /// A tall ragged scarecrow: a stitched sack head with glowing button eyes under a crooked black hat, a patched
    /// long coat with straw at every cuff, a sickle in its hand and a crow on its shoulder. It draws the sickle back
    /// (6) and sweeps it low (7), flings its arms wide with crows bursting off it (8), hangs slumped as if on its pole
    /// (9) before it wakes, and ends a heap of coat and straw with the hat on top.
    /// </summary>
    static Canvas MakeScarecrow(int f)
    {
        var c = new Canvas(ScarecrowW, ScarecrowH);
        var s = new Stance(f);
        const int g = ScarecrowH - 1;
        if (s.Dead) return ScarecrowHeap(c);
        int drop = s.Sleep ? 7 : s.Rise ? 3 : s.Dying ? 12 : 0;
        int lean = s.Strike ? 3 : s.Hurt ? -2 : s.Windup ? -1 : 0;
        float hx = 20 + lean, hy = 12 + drop + s.Bob;
        float hip = 43 + drop * 0.6f;

        // Legs: thin, in ragged trousers, straw at the ankles.
        for (int leg = 0; leg < 2; leg++)
        {
            float x0 = hx - 3 + leg * 5 - lean * 0.5f;
            float step = s.Walk ? s.Swing * (leg == 0 ? 3 : -3) : 0;
            var knee = new Vector2(x0 + step * 0.5f + (drop > 0 ? 3 : 0), (hip + g) / 2 + (drop > 0 ? -1 : 0));
            var foot = new Vector2(x0 + step, g - 2);
            Limb(c, new Vector2(x0, hip), knee, foot, leg == 0 ? TrouserD : TrouserM, TrouserM, 3);
            StrawTuft(c, R(foot.X), R(foot.Y) - 1, leg == 0 ? -1 : 1);
        }

        // The back arm.
        var sh = new Vector2(hx - 6, hy + 10);
        var backHand = s.Cast ? new Vector2(2, hy + 6) : s.Sleep ? new Vector2(hx - 8, hy + 26) : new Vector2(hx - 9, hy + 24 - s.Swing);
        Limb(c, sh, new Vector2((sh.X + backHand.X) / 2 - 1, (sh.Y + backHand.Y) / 2), backHand, CoatD, CoatM, 3);
        StrawTuft(c, R(backHand.X), R(backHand.Y), -1);

        // The coat: shoulders to a ragged hem, patched, with a rope belt.
        float hem = hip + 4;
        var sl = new Vector2(hx - 7, hy + 9); var sr = new Vector2(hx + 6, hy + 9);
        float flare = s.Cast ? 4 : 0;
        c.Poly(CoatM, sl, sr, new Vector2(hx + 9 + flare, hem), new Vector2(hx - 10 - flare, hem));
        c.Poly(CoatL, sl, new Vector2(hx - 3, hy + 9), new Vector2(hx - 5, hem), new Vector2(hx - 10 - flare, hem));
        c.Poly(CoatD, new Vector2(hx + 3, hy + 9), sr, new Vector2(hx + 9 + flare, hem), new Vector2(hx + 5, hem));
        for (int x = R(hx - 10 - flare); x <= R(hx + 9 + flare); x += 3)
        {
            c.Set(x, R(hem) + 1, CoatD);
            c.Set(x + 1, R(hem) + 2, CoatD);
        }
        c.Rect(R(hx - 6), R(hy + 22), 4, 4, Patch);
        c.Set(R(hx - 6), R(hy + 22), Stitch); c.Set(R(hx - 3), R(hy + 25), Stitch);
        c.HLine(R(hx - 8), R(hx + 7), R(hy + 19), Twine);
        StrawTuft(c, R(hx - 9), R(hem), -1);
        StrawTuft(c, R(hx + 7), R(hem), 1);
        // ScStraw spilling from the collar.
        c.Line(R(hx - 3), R(hy + 8), R(hx - 5), R(hy + 5), ScStraw);
        c.Line(R(hx + 3), R(hy + 8), R(hx + 5), R(hy + 5), ScStrawD);

        // The crow on its shoulder (gone when it flings its arms out: it's flown).
        if (!s.Cast && !s.Down)
        {
            int bx = R(hx - 9), by = R(hy + 5);
            c.Ellipse(bx, by, 3, 2, CrowBlack);
            c.Ellipse(bx + 2, by - 2, 1.6f, 1.6f, CrowBlack);
            c.Set(bx + 4, by - 2, CrowBeak);
            c.Set(bx + 2, by - 3, Hex(0xFF5A40));
            c.Line(bx - 3, by, bx - 5, by + 2, CrowBlack);
        }

        // The head: a stuffed sack tied at the neck, stitched mouth, two glowing button eyes.
        c.Ball(hx, hy, 6.5f, 7, SackL, SackM, SackD);
        c.HLine(R(hx - 3), R(hx + 3), R(hy + 6), Twine);
        bool awake = !s.Sleep && !s.Down;
        var eye = awake ? ButtonEye : Stitch;
        c.Rect(R(hx), R(hy - 2), 2, 2, eye);
        c.Rect(R(hx + 4), R(hy - 2), 2, 2, eye);
        if (awake) { c.Set(R(hx), R(hy - 2), Color.White); c.Set(R(hx + 4), R(hy - 2), Color.White); }
        for (int i = 0; i < 6; i++) c.Set(R(hx - 1 + i), R(hy + 3 + (i % 2)), Stitch);
        if (s.Cast || s.Strike) c.HLine(R(hx), R(hx + 4), R(hy + 4), Hex(0x1A1010));

        // The hat: a wide floppy brim and a crooked crown with a feather.
        float tilt = s.Hurt ? -2 : s.Sleep ? 2 : 0;
        c.Ellipse(hx + 1, hy - 5, 11, 2.2f, HatM);
        c.HLine(R(hx - 9), R(hx + 11), R(hy - 6), HatL);
        c.Set(R(hx + 11), R(hy - 4), HatM);
        c.Set(R(hx - 10), R(hy - 4), HatM);
        c.Poly(HatM, new Vector2(hx - 5, hy - 5), new Vector2(hx + 6, hy - 5), new Vector2(hx + 4 + tilt, hy - 14), new Vector2(hx - 4 + tilt, hy - 13));
        c.Line(R(hx - 4 + tilt), R(hy - 13), R(hx - 4), R(hy - 6), HatL);
        c.HLine(R(hx - 5), R(hx + 6), R(hy - 7), CoatD);
        c.Line(R(hx + 5), R(hy - 8), R(hx + 9), R(hy - 15), CrowBlack);

        // The front arm, and the sickle in its hand.
        var fs = new Vector2(hx + 5, hy + 10);
        Vector2 hand, tip, heel;
        if (s.Windup) { hand = new(hx - 4, hy - 6); heel = hand + new Vector2(-3, -5); tip = hand + new Vector2(-9, 2); }
        else if (s.Strike) { hand = new(ScarecrowW - 6, hy + 22); heel = hand + new Vector2(4, 3); tip = hand + new Vector2(-2, 12); }
        else if (s.Cast) { hand = new(ScarecrowW - 2, hy + 6); heel = hand + new Vector2(0, -5); tip = hand + new Vector2(-6, -9); }
        else { hand = new(hx + 9, hy + 24 + s.Swing); heel = hand + new Vector2(0, 5); tip = hand + new Vector2(6, 9); }
        Limb(c, fs, new Vector2((fs.X + hand.X) / 2 + 1, (fs.Y + hand.Y) / 2), hand, CoatM, CoatL, 3);
        StrawTuft(c, R(hand.X), R(hand.Y), 1);
        if (!s.Down)
        {
            c.Line(R(hand.X), R(hand.Y), R(heel.X), R(heel.Y), Haft, 2);
            // The blade: a curve from the heel round to the tip.
            var mid = (heel + tip) / 2 + new Vector2(heel.Y - tip.Y, tip.X - heel.X) * 0.35f;
            c.Line(R(heel.X), R(heel.Y), R(mid.X), R(mid.Y), SickleD, 2);
            c.Line(R(mid.X), R(mid.Y), R(tip.X), R(tip.Y), SickleD, 2);
            c.Line(R(heel.X), R(heel.Y), R(mid.X), R(mid.Y), SickleL);
            c.Line(R(mid.X), R(mid.Y), R(tip.X), R(tip.Y), SickleL);
        }

        // Crows bursting off it as it casts.
        if (s.Cast)
            foreach (var (x, y) in new[] { (6, 6), (14, 2), (30, 4), (35, 14), (4, 20) })
            {
                c.HLine(x - 2, x + 2, y, CrowBlack);
                c.Set(x - 2, y - 1, CrowBlack); c.Set(x + 2, y - 1, CrowBlack);
                c.Set(x + 3, y, CrowBeak);
            }
        return c;
    }

    /// <summary>The scarecrow beaten: a heap of coat and straw, the sack head rolled aside, the hat on top.</summary>
    static Canvas ScarecrowHeap(Canvas c)
    {
        const int g = ScarecrowH - 1;
        c.Poly(CoatM, new Vector2(4, g), new Vector2(34, g), new Vector2(30, g - 7), new Vector2(10, g - 8));
        c.Poly(CoatL, new Vector2(10, g - 8), new Vector2(18, g - 9), new Vector2(16, g - 2), new Vector2(6, g - 1));
        for (int i = 0; i < 8; i++) c.Line(3 + i * 4, g, 5 + i * 4, g - 3 - (i % 3), i % 2 == 0 ? ScStraw : ScStrawD);
        c.Ball(31, g - 5, 5, 5, SackL, SackM, SackD);
        c.Rect(31, g - 7, 2, 2, Stitch); c.Rect(34, g - 7, 2, 2, Stitch);
        c.Ellipse(17, g - 9, 9, 2, HatM);
        c.Poly(HatM, new Vector2(12, g - 9), new Vector2(22, g - 9), new Vector2(20, g - 15), new Vector2(14, g - 14));
        c.Line(26, g - 2, 37, g - 6, SickleD, 2);
        return c;
    }

    // ---------------------------------------------------------------- the elder treant

    static readonly Color BarkL = Hex(0x8C6C4A), BarkM = Hex(0x6A4E34), BarkD = Hex(0x4A3422), BarkDeep = Hex(0x2C1E12);
    static readonly Color TrMossL = Hex(0x92C258), TrMossM = Hex(0x6A9A3A), TreeEye = Hex(0xB0FF80);
    static readonly Color CanopyL = Hex(0x72C24C), CanopyM = Hex(0x4C9A38), CanopyD = Hex(0x2E6A26), CanopyDeep = Hex(0x1E4A1C);

    /// <summary>The treant's crown of leaves: a cluster of shaded balls with dark gaps and a few bright leaves.</summary>
    static void Canopy(Canvas c, float cx, float cy, float shake)
    {
        (float X, float Y, float Rx, float Ry)[] balls = { (-13, 6, 10, 8), (13, 6, 10, 8), (-7, -5, 9, 7), (8, -5, 9, 7), (0, 2, 15, 10) };
        foreach (var (x, y, rx, ry) in balls) c.Ball(cx + x + shake, cy + y, rx, ry, CanopyL, CanopyM, CanopyD, 0.5f, -0.2f);
        // Leaf texture: dark nicks and bright flecks.
        for (int i = 0; i < 26; i++)
        {
            int x = R(cx - 20 + (i * 37 % 41) + shake), y = R(cy - 9 + (i * 23 % 19));
            if (!c.Has(x, y)) continue;
            c.Set(x, y, i % 3 == 0 ? CanopyL : CanopyDeep);
        }
    }

    /// <summary>
    /// A walking oak: a broad barked trunk with a mossy face and two green-glowing eyes deep in the knots, a crown of
    /// leaves, branch arms with twig fingers and two root feet. It heaves both arms up (6) and drives them into the
    /// ground (7), swings one arm back with a log or flings them wide (8), stands still as any tree with its eyes shut
    /// (9) until it wakes, leans, and falls full length at the end.
    /// </summary>
    static Canvas MakeTreant(int f)
    {
        var c = new Canvas(TreantW, TreantH);
        var s = new Stance(f);
        const int g = TreantH - 1;
        if (s.Dead) return TreantFallen(c);
        float lean = s.Strike ? 4 : s.Hurt ? -3 : s.Dying ? -7 : s.Windup ? -1 : 0;
        float tx = 36, top = 24 + s.Bob, bottom = 52;

        // Root feet: two thick stumps, roots splayed at the toes.
        for (int leg = 0; leg < 2; leg++)
        {
            float x = tx - 7 + leg * 10;
            float lift = s.Walk && (s.Step % 2 == leg) ? 2 : 0;
            float fwd = s.Walk ? s.Swing * (leg == 0 ? -2 : 2) : 0;
            c.Rect(R(x - 3 + fwd), R(bottom - 2), 7, R(g - bottom - lift + 1), leg == 0 ? BarkD : BarkM);
            c.VLine(R(x - 2 + fwd), R(bottom - 2), R(g - lift - 1), BarkL);
            int toeY = R(g - lift);
            c.Line(R(x - 3 + fwd), toeY, R(x - 7 + fwd), toeY, BarkD, 2);
            c.Line(R(x + 3 + fwd), toeY, R(x + 7 + fwd), toeY, BarkD, 2);
            c.Set(R(x - 8 + fwd), toeY, BarkDeep);
            c.Set(R(x + 8 + fwd), toeY, BarkDeep);
        }

        // The back arm, a branch behind the trunk.
        var bs = new Vector2(tx - 9 + lean * 0.5f, top + 9);
        var bh = s.Windup ? new Vector2(tx - 16, 3) : s.Strike ? new Vector2(tx + 14, g - 3) : s.Cast ? new Vector2(tx - 22, top + 2)
            : s.Sleep ? new Vector2(tx - 22, top - 4) : new Vector2(tx - 20, top + 22 + s.Swing);
        Limb(c, bs, new Vector2((bs.X + bh.X) / 2 - 3, (bs.Y + bh.Y) / 2), bh, BarkD, BarkM, 4);
        foreach (var (dx, dy) in new[] { (-4, -2), (-3, 3), (1, 4) }) c.Line(R(bh.X), R(bh.Y), R(bh.X + dx), R(bh.Y + dy), BarkD);

        // The trunk: wider at the foot, grooved bark, moss on the shoulders.
        var tl = new Vector2(tx - 9 + lean, top); var tr = new Vector2(tx + 9 + lean, top);
        var bl = new Vector2(tx - 12, bottom); var br = new Vector2(tx + 12, bottom);
        c.Poly(BarkM, tl, tr, br, bl);
        c.Poly(BarkL, tl, new Vector2(tx - 3 + lean, top), new Vector2(tx - 5, bottom), bl);
        c.Poly(BarkD, new Vector2(tx + 4 + lean, top), tr, br, new Vector2(tx + 6, bottom));
        for (int i = 0; i < 5; i++)
        {
            float gx = tx - 8 + i * 4;
            c.Line(R(gx + lean * 0.9f), R(top + 3 + (i % 2) * 3), R(gx - 1 + (i - 2) * 0.6f), R(bottom - 2 - (i % 3) * 2), BarkDeep);
        }
        c.Ellipse(tx - 6 + lean, top + 3, 5, 2.5f, TrMossM);
        c.Ellipse(tx + 7 + lean, top + 2, 4, 2, TrMossM);
        c.HLine(R(tx - 9 + lean), R(tx - 4 + lean), R(top + 2), TrMossL);

        // The face: two knots with eyes glowing in them (shut while it stands as a tree), and a crack of a mouth.
        float fx = tx + 3 + lean * 0.8f, fy = top + 11;
        bool open = !s.Sleep && !s.Down;
        foreach (float ex in new[] { fx - 4, fx + 4 })
        {
            c.Ellipse(ex, fy, 2.6f, 2.2f, BarkDeep);
            if (open) { c.Rect(R(ex - 1), R(fy - 1), 2, 2, TreeEye); c.Set(R(ex - 1), R(fy - 1), Color.White); }
            else c.HLine(R(ex - 1), R(ex + 1), R(fy), BarkL);
        }
        c.Line(R(fx - 2), R(fy - 4), R(fx - 6), R(fy - 3), BarkDeep);   // a heavy brow
        c.Line(R(fx + 2), R(fy - 4), R(fx + 6), R(fy - 3), BarkDeep);
        int mouthOpen = s.Cast || s.Windup ? 3 : 1;
        c.Poly(BarkDeep, new Vector2(fx - 5, fy + 6), new Vector2(fx + 6, fy + 5), new Vector2(fx + 3, fy + 6 + mouthOpen), new Vector2(fx - 3, fy + 6 + mouthOpen));
        c.Rect(R(fx - 1), R(fy + 2), 2, 3, BarkL);   // a knobbly nose

        // The crown of leaves, shaking as it moves.
        float shake = s.Walk ? s.Swing : s.Hurt ? -2 : 0;
        Canopy(c, tx + lean * 1.2f, top - 9, shake);

        // The front arm, over everything: hanging, heaved up, driven down, or swung back with a log in it.
        var fsh = new Vector2(tx + 9 + lean, top + 9);
        var fh = s.Windup ? new Vector2(tx + 16, 2) : s.Strike ? new Vector2(tx + 26, g - 2) : s.Cast ? new Vector2(tx + 6, 3)
            : s.Sleep ? new Vector2(tx + 23, top - 5) : new Vector2(tx + 21, top + 22 - s.Swing);
        Limb(c, fsh, new Vector2((fsh.X + fh.X) / 2 + 3, (fsh.Y + fh.Y) / 2), fh, BarkM, BarkL, 4);
        foreach (var (dx, dy) in new[] { (4, -2), (3, 3), (-1, 4) }) c.Line(R(fh.X), R(fh.Y), R(fh.X + dx), R(fh.Y + dy), BarkD);
        if (s.Cast)
        {
            // A log, held up to throw.
            c.Rect(R(fh.X - 7), R(fh.Y - 4), 14, 5, BarkM);
            c.HLine(R(fh.X - 7), R(fh.X + 6), R(fh.Y - 4), BarkL);
            c.Ellipse(fh.X + 7, fh.Y - 2, 1.8f, 2.5f, Hex(0xC8A070));
        }
        if (s.Strike)
            for (int i = 0; i < 4; i++) c.Set(R(tx + 21 + i * 2), g - (i % 2), BarkDeep);   // the ground split
        return c;
    }

    /// <summary>The treant beaten: fallen full length, its crown on the ground and its roots in the air.</summary>
    static Canvas TreantFallen(Canvas c)
    {
        const int g = TreantH - 1;
        c.Poly(BarkM, new Vector2(30, g - 12), new Vector2(63, g - 10), new Vector2(63, g), new Vector2(30, g));
        c.HLine(30, 63, g - 11, BarkL);
        c.HLine(30, 63, g, BarkD);
        for (int i = 0; i < 5; i++) c.HLine(34 + i * 6, 38 + i * 6, g - 6 + (i % 2) * 2, BarkDeep);
        c.Ellipse(49, g - 7, 2.5f, 2, BarkDeep);
        c.HLine(48, 50, g - 7, BarkL);
        c.Ellipse(57, g - 7, 2.5f, 2, BarkDeep);
        c.HLine(56, 58, g - 7, BarkL);
        foreach (var (dx, dy) in new[] { (5, -9), (6, -3), (5, 3) }) c.Line(63, g - 5, 63 + dx, g - 5 + dy, BarkD, 2);
        Canopy(c, 25, g - 10, 0);
        return c;
    }

    // ---------------------------------------------------------------- the mushroom matriarch

    static readonly Color CapL = Hex(0xB47EDC), CapM = Hex(0x8A54B8), CapD = Hex(0x5E348A), CapDeep = Hex(0x3C2062);
    static readonly Color CapSpot = Hex(0xF4F8D0), Gill = Hex(0xE8D6C0), GillD = Hex(0xB4A08A);
    static readonly Color StalkL = Hex(0xF4EAD8), StalkM = Hex(0xD8C8AE), StalkD = Hex(0xA8967C), ShroomEye = Hex(0xC8FF8A), ShroomNose = Hex(0xE0B8A0);

    /// <summary>
    /// A great old mushroom: a wide violet cap with glowing spots and pale gills under it, a thick stalk with a droopy,
    /// grumpy old face and a big nose, little root feet and thin pale arms, and small mushrooms growing round its
    /// foot. It tips its cap back (6) and brings it down hard (7), puffs spores up into the air (8), stands still as
    /// any mushroom with its eyes shut (9), and wilts, its cap tumbling off, when it's beaten.
    /// </summary>
    static Canvas MakeMatriarch(int f)
    {
        var c = new Canvas(MatriarchW, MatriarchH);
        var s = new Stance(f);
        const int g = MatriarchH - 1;
        float sx = 30 + s.Swing * 0.5f + (s.Strike ? 2 : s.Hurt ? -2 : 0), top = 26 + s.Bob;
        if (s.Dying) top += 6;

        // Little mushrooms round its foot.
        void Tiny(int x, int h, Color cap)
        {
            c.Rect(x, g - h, 2, h, StalkM);
            c.Ellipse(x + 1, g - h, 3, 1.6f, cap);
            c.Set(x, g - h - 1, CapSpot);
        }
        Tiny(9, 4, CapM);
        Tiny(48, 3, CapL);
        Tiny(14, 2, CapD);

        // Root feet.
        for (int leg = 0; leg < 2; leg++)
        {
            int footX = R(sx - 6 + leg * 10 + (s.Walk ? (s.Step % 2 == leg ? 2 : -1) : 0));
            c.Rect(footX - 2, g - 3, 6, 4, leg == 0 ? StalkD : StalkM);
            c.Set(footX - 3, g, StalkD);
            c.Set(footX + 4, g, StalkD);
        }

        if (s.Dead)
        {
            // Slumped stalk, cap fallen beside it.
            c.Poly(StalkM, new Vector2(12, g - 2), new Vector2(36, g - 6), new Vector2(38, g), new Vector2(12, g));
            c.HLine(14, 35, g - 4, StalkL);
            c.HLine(18, 22, g - 2, Hex(0x5A4A3A));
            c.Ball(44, g - 6, 12, 7, CapL, CapM, CapD);
            c.HLine(33, 55, g, GillD);
            foreach (var (x, y) in new[] { (39, g - 10), (46, g - 9), (51, g - 6) }) c.Set(x, y, CapSpot);
            return c;
        }

        // The stalk: thick, wider at the foot, with the face on it.
        float bottom = g - 2;
        c.Poly(StalkM, new Vector2(sx - 8, top), new Vector2(sx + 8, top), new Vector2(sx + 11, bottom), new Vector2(sx - 11, bottom));
        c.Poly(StalkL, new Vector2(sx - 8, top), new Vector2(sx - 3, top), new Vector2(sx - 5, bottom), new Vector2(sx - 11, bottom));
        c.Poly(StalkD, new Vector2(sx + 4, top), new Vector2(sx + 8, top), new Vector2(sx + 11, bottom), new Vector2(sx + 6, bottom));
        // A frilly ring round the stalk.
        c.HLine(R(sx - 9), R(sx + 9), R(top + 4), Gill);
        for (int x = R(sx - 9); x <= R(sx + 9); x += 2) c.Set(x, R(top + 5), GillD);

        // The arms: thin pale threads ending in little root fingers.
        var lh = s.Windup || s.Cast ? new Vector2(sx - 16, top - 2) : new Vector2(sx - 15, top + 16 + s.Swing);
        var rh = s.Windup || s.Cast ? new Vector2(sx + 16, top - 2) : s.Strike ? new Vector2(sx + 18, top + 10) : new Vector2(sx + 15, top + 16 - s.Swing);
        Limb(c, new Vector2(sx - 8, top + 9), new Vector2(sx - 13, (top + 9 + lh.Y) / 2), lh, StalkD, StalkM, 2);
        Limb(c, new Vector2(sx + 8, top + 9), new Vector2(sx + 13, (top + 9 + rh.Y) / 2), rh, StalkM, StalkL, 2);

        // The face: heavy-lidded eyes glowing green (shut while it stands still), a big round nose, a frown.
        float fx = sx + 3, fy = top + 12;
        bool awake = !s.Sleep && !s.Down;
        foreach (float ex in new[] { fx - 4, fx + 3 })
        {
            c.HLine(R(ex - 1), R(ex + 2), R(fy - 2), StalkD);   // droopy lid
            if (awake) { c.Rect(R(ex - 1), R(fy - 1), 3, 2, Hex(0x2A3A1A)); c.Rect(R(ex), R(fy - 1), 2, 1, ShroomEye); }
            else c.HLine(R(ex - 1), R(ex + 2), R(fy), StalkD);
        }
        c.Ball(fx, fy + 3, 2.6f, 2.4f, ShroomNose, ShroomNose, StalkD);
        bool open = s.Cast || s.Strike;
        if (open) c.Ellipse(fx, fy + 8, 3, 2, Hex(0x3A2A20));
        else { c.HLine(R(fx - 3), R(fx + 3), R(fy + 8), Hex(0x5A4A3A)); c.Set(R(fx - 4), R(fy + 9), Hex(0x5A4A3A)); c.Set(R(fx + 4), R(fy + 9), Hex(0x5A4A3A)); }

        // The cap: a wide dome, tipped back to strike or forward as it strikes, with glowing spots and gills under it.
        float ccx = sx + (s.Windup ? -4 : s.Strike ? 5 : s.Hurt ? -3 : s.Dying ? 7 : 0);
        float ccy = top - 4 + (s.Windup ? -4 : s.Strike ? 5 : s.Cast ? -3 : s.Dying ? 4 : 0);
        float crx = 24, cry = 15;
        // Gills: a pale band under the cap's rim.
        c.Ellipse(ccx, ccy + 1, crx - 2, 4, GillD);
        c.Ellipse(ccx, ccy, crx - 3, 3, Gill);
        for (int x = R(ccx - crx + 4); x < R(ccx + crx - 4); x += 2) c.Set(x, R(ccy + 2), GillD);
        // The dome itself (the top half of a ball).
        for (int y = R(ccy - cry); y <= R(ccy - 1); y++)
            for (int x = R(ccx - crx); x <= R(ccx + crx); x++)
            {
                float dx = (x + 0.5f - ccx) / crx, dy = (y + 0.5f - ccy) / cry;
                if (dx * dx + dy * dy > 1) continue;
                float l = -(dx * 0.6f + dy * 0.8f);
                c.Set(x, y, l > 0.75f ? CapL : l < 0.15f ? CapD : CapM);
            }
        c.HLine(R(ccx - crx + 1), R(ccx + crx - 1), R(ccy - 1), CapDeep);
        foreach (var (dx, dy, r) in new[] { (-14f, -4f, 2.6f), (-4f, -11f, 2.8f), (8f, -8f, 2.4f), (16f, -3f, 2f), (-2f, -4f, 1.6f), (2f, -13f, 1.4f) })
            c.Ellipse(ccx + dx, ccy + dy, r, r * 0.8f, CapSpot);

        // Spores puffing up as it casts.
        if (s.Cast)
            for (int i = 0; i < 12; i++)
            {
                int x = R(ccx - 18 + i * 3.3f), y = R(ccy - cry - 2 - (i * 7 % 9));
                c.Set(x, y, i % 2 == 0 ? ShroomEye : CapSpot);
            }
        return c;
    }

    // ---------------------------------------------------------------- the bog monarch

    static readonly Color ToadL = Hex(0x9EB24C), ToadM = Hex(0x708A34), ToadD = Hex(0x4A6222), ToadDeep = Hex(0x2E4218);
    static readonly Color ToadBelly = Hex(0xEAD88C), ToadBellyD = Hex(0xC2AE62), Wart = Hex(0xBACA6C);
    static readonly Color ToadEye = Hex(0xFFD040), ToadEyeD = Hex(0xC08A10), Tongue = Hex(0xE86A8A), TongueD = Hex(0xB04060);
    static readonly Color Pad = Hex(0x4E9A3A), PadL = Hex(0x76C252), Lily = Hex(0xF6BCD8), LilyD = Hex(0xD88AB0), Mud = Hex(0x3E3424);

    /// <summary>
    /// A giant warty toad: a squat olive body with dark blotches and a pale belly, great golden eyes with slit pupils,
    /// a wide mouth, and a lily pad on its head for a crown with a pink lily on it. It squashes down (6), lunges
    /// stretched out with its tongue lashing (7), swells a great throat sac (8), sits sunk in the mud with its eyes shut
    /// (9) until it wakes, and ends belly up.
    /// </summary>
    static Canvas MakeToad(int f)
    {
        var c = new Canvas(ToadW, ToadH);
        var s = new Stance(f);
        const int g = ToadH - 1;
        if (s.Dead) return ToadBellyUp(c);
        float bx = 26 + (s.Strike ? 3 : 0), by = 30 + s.Bob, brx = 20, bry = 11;
        if (s.Windup) { by += 3; bry -= 2; brx += 2; }
        if (s.Strike) { by -= 2; }
        if (s.Sleep) by += 6;
        if (s.Rise) by += 3;
        if (s.Dying) { by += 4; bry -= 3; brx += 2; }
        float hx = bx + 14, hy = by - 6;

        // The back leg, folded big at the hip; stretched out behind on a lunge.
        if (s.Strike)
        {
            Limb(c, new Vector2(bx - 12, by + 2), new Vector2(bx - 20, by + 4), new Vector2(2, by + 7), ToadD, ToadM, 5);
            c.Rect(0, R(by + 6), 5, 3, ToadM);
        }
        else
        {
            c.Ball(bx - 13, by + 4, 9, 7, ToadL, ToadM, ToadD);
            int fx = R(bx - 19 + (s.Walk ? s.Swing * 2 : 0));
            c.Rect(fx - 3, g - 2, 10, 3, ToadM);
            c.Set(fx - 4, g, ToadD); c.Set(fx + 7, g, ToadD);
        }

        // The body and head, warty and blotched, pale underneath.
        c.Ball(bx, by, brx, bry, ToadL, ToadM, ToadD, 0.45f, -0.25f);
        c.Ball(hx, hy, 13, 9, ToadL, ToadM, ToadD, 0.45f, -0.25f);
        c.Ellipse(bx + 8, by + bry - 3, brx * 0.6f, 4, ToadBelly);
        c.HLine(R(bx - 2), R(bx + 18), R(by + bry - 1), ToadBellyD);
        foreach (var (dx, dy, r) in new[] { (-12f, -4f, 3f), (-4f, -7f, 2.2f), (-15f, 3f, 2f), (2f, -2f, 2.4f), (8f, -10f, 1.8f) })
            c.Ellipse(bx + dx, by + dy, r, r * 0.7f, ToadDeep);
        foreach (var (dx, dy) in new[] { (-8, -8), (-16, -2), (-2, -9), (5, -5), (-10, 2), (12, -13) }) c.Set(R(bx + dx), R(by + dy), Wart);

        // The mouth: a long line, open on a lunge or a croak.
        bool open = s.Strike;
        if (open)
        {
            c.Poly(Hex(0x3A1A20), new Vector2(hx - 2, hy + 3), new Vector2(hx + 13, hy + 1), new Vector2(hx + 12, hy + 7), new Vector2(hx, hy + 6));
            // The tongue, lashing out to the edge of the frame with a sticky tip.
            c.Line(R(hx + 6), R(hy + 4), ToadW - 4, R(hy + 3), Tongue, 2);
            c.Line(R(hx + 6), R(hy + 5), ToadW - 4, R(hy + 4), TongueD);
            c.Ellipse(ToadW - 3, hy + 3, 2.5f, 2.2f, Tongue);
        }
        else c.Line(R(hx - 4), R(hy + 3), R(hx + 12), R(hy + 1), ToadDeep);

        // The throat sac, swollen as it croaks and calls.
        if (s.Cast)
        {
            c.Ball(hx + 4, hy + 9, 8, 6, Hex(0xFFF2C0), ToadBelly, ToadBellyD);
            c.Set(R(hx + 1), R(hy + 6), Color.White);
        }

        // The eyes: two great bumps on top of the head, gold with a slit, shut under lids while it sleeps.
        bool awake = !s.Sleep && !s.Down;
        foreach (float ex in new[] { hx - 3, hx + 6 })
        {
            float ey = hy - 7;
            c.Ball(ex, ey, 4, 3.6f, ToadL, ToadM, ToadD);
            if (awake)
            {
                c.Ellipse(ex + 0.5f, ey, 2.8f, 2.6f, ToadEye);
                c.Set(R(ex), R(ey) + 1, ToadEyeD);
                c.VLine(R(ex + 1), R(ey - 1), R(ey + 1), Hex(0x14100A));
                c.Set(R(ex - 1), R(ey - 1), Color.White);
            }
            else c.HLine(R(ex - 2), R(ex + 2), R(ey), ToadDeep);
        }

        // The lily pad crown, and the lily on it.
        float px = hx + 1, py = hy - 11;
        c.Ellipse(px, py, 9, 2.6f, Pad);
        c.HLine(R(px - 7), R(px + 7), R(py - 1), PadL);
        c.Set(R(px + 6), R(py), Hex(0x2E6A26)); c.Set(R(px + 7), R(py), Color.Transparent);
        c.Poly(Lily, new Vector2(px - 3, py - 1), new Vector2(px + 3, py - 1), new Vector2(px + 2, py - 5), new Vector2(px, py - 3), new Vector2(px - 2, py - 5));
        c.Set(R(px), R(py - 2), Hex(0xFFE070));
        c.Set(R(px - 2), R(py - 4), LilyD); c.Set(R(px + 2), R(py - 4), LilyD);

        // The front leg, short, with splayed fingers.
        int lx = R(hx + 2 + (s.Walk ? -s.Swing * 2 : 0) + (s.Strike ? 4 : 0));
        c.Rect(lx, R(by + 3), 4, R(g - by - 3), ToadM);
        c.VLine(lx, R(by + 3), g - 1, ToadL);
        c.HLine(lx - 2, lx + 6, g, ToadD);

        // Sunk in the bog: mud over its feet.
        if (s.Sleep || s.Rise) c.Ellipse(30, g - 1, 28, s.Sleep ? 5 : 3, Mud);
        return c;
    }

    /// <summary>The bog monarch beaten: belly up, legs in the air, its lily pad fallen off.</summary>
    static Canvas ToadBellyUp(Canvas c)
    {
        const int g = ToadH - 1;
        c.Ball(30, g - 9, 20, 9, ToadBelly, ToadBelly, ToadBellyD);
        c.Ball(30, g - 3, 21, 4, ToadM, ToadD, ToadDeep);
        foreach (var (x0, x1) in new[] { (16, 10), (24, 22), (38, 40), (44, 50) }) Limb(c, new Vector2(x0, g - 14), new Vector2((x0 + x1) / 2f, g - 20), new Vector2(x1, g - 22), ToadM, ToadL, 3);
        c.HLine(46, 52, g - 9, ToadDeep);
        c.Ellipse(52, g - 1, 7, 2, Pad);
        c.Set(52, g - 3, Lily); c.Set(53, g - 3, Lily);
        return c;
    }
}
