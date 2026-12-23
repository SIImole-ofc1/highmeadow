using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The great bosses of the ruins (all but the golems and the king), each on a sheet with the same frames so
/// one kind of boss can move any of them: standing 0-1, walking 2-5, gathering itself for an attack 6, the
/// blow itself 7, rearing up to cast, call or howl 8, asleep 9, getting up 10, and going down 11-13.
/// This file has the giant spiders (three of them, one shape in three colourings), the slime sovereign and
/// the dire alpha; <c>TitanArt2.cs</c> has the bone colossus, the wraith lord and the archmage.
/// </summary>
public static partial class Sprites
{
    public const int TitanFrames = 14, TitanWalk = 2, TitanWindup = 6, TitanStrike = 7, TitanCast = 8, TitanSleep = 9, TitanRise = 10, TitanDie = 11;
    /// <summary>Two more that only the clockwork knight has: its hand on the hilt at its side, and its sword held straight up.</summary>
    public const int KnightDraw = 14, KnightSalute = 15;

    /// <summary>A boss's sheet, the size of each frame, and where its feet are across a frame.</summary>
    public readonly record struct TitanSheet(Sprite Sheet, int W, int H, int FeetX);

    static readonly Dictionary<MonsterKind, TitanSheet> Titans = new();

    /// <summary>How each boss is painted, for painting one of its frames again somewhere else.</summary>
    static readonly Dictionary<MonsterKind, (Func<int, Canvas> Make, int Feet)> TitanMakers = new();

    /// <summary>For painting bosses to files without the game (and its graphics card) running.</summary>
    public static void KnowBosses()
    {
        if (TitanMakers.Count > 0) return;
        BuildTitans();
        BuildSummoned();
    }

    /// <summary>
    /// One frame of any boss as a picture of its own, without its dark outline, and where its feet are across it:
    /// 0 standing, 1 roaring (or howling, or casting). Safe on any thread.
    /// </summary>
    public static (Canvas Picture, int Feet) BossFrame(MonsterKind kind, int which) => kind switch
    {
        MonsterKind.King => (MakeKing(which == 0 ? 0 : KingWindup), KingW / 2),
        MonsterKind.Golem => (MakeGolem(which == 0 ? 0 : GolemWindup), GolemW / 2),
        MonsterKind.IronGolem => (MakeIronGolem(which == 0 ? 0 : GolemWindup), GolemW / 2),
        _ => (TitanMakers[kind].Make(which == 0 ? 0 : TitanCast), TitanMakers[kind].Feet),
    };

    /// <summary>The sheet for one of the great bosses (not the golems or the king, which have their own).</summary>
    public static TitanSheet Titan(MonsterKind kind) => Titans[kind];

    public const int QueenW = 64, QueenH = 40, SovereignW = 58, SovereignH = 46, AlphaW = 62, AlphaH = 40;

    static void BuildTitans()
    {
        void Add(MonsterKind kind, int w, int h, int feet, Func<int, Canvas> make, bool outline = true)
        {
            TitanMakers[kind] = (make, feet);
            if (_gd != null) Titans[kind] = BigSheet(w, h, feet, TitanFrames, make, "titan " + kind.ToString().ToLowerInvariant(), outline);
        }
        Add(MonsterKind.BroodQueen, QueenW, QueenH, 31, f => MakeQueen(f, 0));
        Add(MonsterKind.FrostWidow, QueenW, QueenH, 31, f => MakeQueen(f, 1));
        Add(MonsterKind.VenomMother, QueenW, QueenH, 31, f => MakeQueen(f, 2));
        Add(MonsterKind.SlimeSovereign, SovereignW, SovereignH, 29, MakeSovereign);
        Add(MonsterKind.DireAlpha, AlphaW, AlphaH, 31, MakeAlpha);
        Add(MonsterKind.BoneColossus, ColossusW, ColossusH, 24, MakeColossus);
        Add(MonsterKind.WraithLord, WraithW, WraithH, 22, MakeWraith);
        Add(MonsterKind.Archmage, ArchmageW, ArchmageH, 17, MakeArchmage);
    }

    // ---------------------------------------------------------------- the giant spiders

    /// <summary>Light, middle and dark body, the marking and its shadow, eyes, and bristles, for each of the three.</summary>
    static readonly (uint L, uint M, uint D, uint Mark, uint MarkD, uint Eye, uint Hair)[] QueenLooks =
    {
        (0x564A6A, 0x332A46, 0x1A1426, 0xE0383E, 0x8A1E2A, 0xFF4040, 0x8A7AA4),   // the brood queen: black, a crimson hourglass
        (0xF0F6FC, 0xB8CCE2, 0x7088AC, 0x4C9CEC, 0x2A5C9E, 0x70ECFF, 0xFFFFFF),   // the frost widow: pale as frost, blue bands
        (0x8EC256, 0x5A8A30, 0x30521C, 0xAE5CDC, 0x6C2E98, 0xF2FF5C, 0xCCEA94),   // the venom mother: green with violet
    };

    /// <summary>A thick spider leg: up from the hip to a high knee, then down to the foot, with a knob at the knee.</summary>
    static void QueenLeg(Canvas c, float hx, float hy, float kx, float ky, float fx, float fy, Color col, Color hi, int upper, int lower)
    {
        int Hx = (int)MathF.Round(hx), Hy = (int)MathF.Round(hy), Kx = (int)MathF.Round(kx), Ky = (int)MathF.Round(ky), Fx = (int)MathF.Round(fx), Fy = (int)MathF.Round(fy);
        c.Line(Hx, Hy, Kx, Ky, col, upper);
        c.Line(Kx, Ky, Fx, Fy, col, lower);
        if (upper > 1) c.Line(Hx, Hy - 1, Kx, Ky - 1, hi);
        c.Rect(Kx - 1, Ky - 1, 2, 2, col);
        c.Set(Kx - 1, Ky - 1, hi);
    }

    /// <summary>
    /// A giant spider, three times the weaver's size: a great glossy abdomen behind, a thorax and head in front
    /// with a cluster of eyes and two curved fangs, high on eight thick legs. Crouched to pounce (6), lunging with
    /// its front legs up and fangs open (7), reared up to spit or call (8), legs folded under it asleep (9),
    /// and on its back with its legs curled up when beaten.
    /// </summary>
    static Canvas MakeQueen(int f, int look)
    {
        var c = new Canvas(QueenW, QueenH);
        var (l, m, d, mk, mkd, ey, hr) = QueenLooks[look];
        Color L = Hex(l), M = Hex(m), D = Hex(d), Mk = Hex(mk), MkD = Hex(mkd), E = Hex(ey), Hair = Hex(hr), Fang = look == 1 ? Hex(0xBCEFFF) : Hex(0xF2E6D2);
        const int ground = QueenH - 1;
        if (f >= TitanDie + 1) return QueenDead(c, f - TitanDie - 1, L, M, D, Mk, Hair);

        bool walk = f is >= TitanWalk and < TitanWindup, crouch = f == TitanWindup, lunge = f == TitanStrike, rear = f == TitanCast;
        bool sleep = f == TitanSleep, rise = f == TitanRise, hurt = f == TitanDie;
        float bob = f == 1 ? -1 : walk && (f - TitanWalk) % 2 == 1 ? -1 : 0;
        float ax = 17, ay = 19 + bob, hx = 37, hy = 24 + bob;
        if (crouch) { ay += 5; hy += 5; ax -= 1; }
        if (lunge) { ax += 3; ay -= 1; hx += 6; hy -= 2; }
        if (rear) { ax -= 1; ay += 4; hx -= 1; hy -= 5; }
        if (sleep) { ay = 30; hy = 33; }
        if (rise) { ay = 25; hy = 29; }
        if (hurt) { ay = 24; hy = 27; ax += 1; }

        // Knee and foot of each leg, back to front.
        (float Kx, float Ky, float Fx)[] legs = { (17, 6, 3), (27, 3, 19), (46, 3, 47), (55, 6, 61) };
        void Legs(int far)
        {
            for (int i = 0; i < legs.Length; i++)
            {
                var (kx, ky, fx) = legs[i];
                bool setA = (i + far) % 2 == 0;
                float step = walk ? MathF.Sin((f - TitanWalk) * MathF.PI / 2) * 3.2f * (setA ? 1 : -1) : f == 1 ? (setA ? 0.5f : -0.5f) : 0;
                float hipX = hx - 6 + i * 2.6f, hipY = hy - 1;
                float footX = fx + step + (far == 1 ? (i < 2 ? 3 : -3) : 0), footY = ground;
                float kneeX = kx + step * 0.4f + (far == 1 ? (i < 2 ? 2 : -2) : 0), kneeY = ky + bob * 0.5f + (far == 1 ? 2 : 0) + (walk && setA && (f - TitanWalk) % 2 == 1 ? 1 : 0);
                if (crouch) { kneeY = ky - 1 + (far == 1 ? 2 : 0); kneeX += i < 2 ? -2 : 2; footX += i < 2 ? -2 : 2; }
                if (lunge)
                {
                    if (i >= 2) { kneeX = hipX + (i == 3 ? 9 : 6) - far; kneeY = hy - (i == 3 ? 14 : 11) + far; footX = hipX + (i == 3 ? 17 : 13) - far * 2; footY = hy - 3 + far; }
                    else { footX -= 3; kneeX -= 2; }
                }
                if (rear)
                {
                    if (i >= 2) { kneeX = hipX + (i == 3 ? 6 : 3) + far; kneeY = 1 + (i == 3 ? 0 : 2) + far; footX = hipX + (i == 3 ? 13 : 9) - far; footY = (i == 3 ? 7 : 10) + far; }
                    else footX -= 3;
                }
                if (sleep || rise || hurt)
                {
                    // Drawn in under the body: short bent stubs.
                    float fold = sleep ? 0.45f : rise ? 0.7f : 0.55f;
                    footX = hipX + (fx - hipX) * fold;
                    kneeX = hipX + (kx - hipX) * fold;
                    kneeY = (sleep ? hy - 4 : rise ? 14 : 18) + (far == 1 ? 2 : 0);
                }
                QueenLeg(c, hipX, hipY, kneeX, kneeY, footX, footY, far == 1 ? D : M, far == 1 ? M : L, far == 1 ? 2 : 3, far == 1 ? 1 : 2);
                if (far == 0 && !sleep)
                {
                    // Bristles along the legs.
                    c.Set((int)MathF.Round((hipX + kneeX) / 2), (int)MathF.Round((hipY + kneeY) / 2) - 2, Hair);
                    c.Set((int)MathF.Round((kneeX * 2 + footX) / 3) + 1, (int)MathF.Round((kneeY * 2 + footY) / 3), Hair);
                }
            }
        }
        Legs(1);

        // The abdomen: big, round and glossy, with its markings.
        c.Ball(ax, ay, 14, 10.5f, L, M, D, 0.3f, -0.35f);
        c.Rect((int)ax - 8, (int)ay - 8, 3, 2, Color.White * 0.8f);
        c.Set((int)ax - 9, (int)ay - 6, L);
        int axi = (int)ax, ayi = (int)ay;
        switch (look)
        {
            case 0:
                // A crimson band along her back, notched, and a red hourglass underneath.
                for (int x = -9; x <= 9; x++)
                {
                    float t = x / 14f;
                    int y = ayi - (int)(10.5f * MathF.Sqrt(1 - t * t)) + 2;
                    c.Set(axi + x, y, Mk);
                    if (Math.Abs(x) < 7 && (x + 9) % 4 != 0) c.Set(axi + x, y + 1, Mk);
                    c.Set(axi + x, y + 2, MkD);
                }
                c.Poly(Mk, new Vector2(axi - 3, ayi + 4), new Vector2(axi + 3, ayi + 4), new Vector2(axi, ayi + 7));
                c.Poly(Mk, new Vector2(axi - 3, ayi + 10), new Vector2(axi + 3, ayi + 10), new Vector2(axi, ayi + 7));
                break;
            case 1:
                // Blue bands, and spikes of ice standing up along her back.
                for (int k = -1; k <= 1; k++) c.HLine(axi - 9 + Math.Abs(k) * 2, axi + 8 - Math.Abs(k) * 2, ayi + k * 4, k == 0 ? Mk : MkD);
                foreach (int sx in new[] { -8, -3, 2, 7 })
                {
                    int sy = ayi - (int)(10.5f * MathF.Sqrt(Math.Max(0, 1 - sx * sx / 196f))) + 1;
                    c.Poly(Hex(0x8AD4F6), new Vector2(axi + sx - 2f, sy + 2), new Vector2(axi + sx + 2f, sy + 2), new Vector2(axi + sx, sy - 5));
                    c.VLine(axi + sx, sy - 3, sy + 1, Color.White);
                    c.Set(axi + sx + 1, sy + 1, Hex(0x3C8AC8));
                }
                break;
            default:
                // Violet stripes and pale pustules.
                for (int k = 0; k < 4; k++) c.Line(axi - 9 + k * 5, ayi - 8 + Math.Abs(k - 1), axi - 7 + k * 5, ayi + 6, k % 2 == 0 ? Mk : MkD);
                foreach (var (px, py) in new[] { (-5, -3), (4, -5), (7, 2), (-2, 5), (-9, 1) })
                {
                    c.Set(axi + px, ayi + py, Hex(0xE8FFB0));
                    c.Set(axi + px + 1, ayi + py + 1, D);
                }
                break;
        }
        // Bristles along the top.
        for (int i = 0; i < 9; i++)
        {
            float k = (i - 4) / 5f;
            c.Set(axi + (int)(k * 12), (int)(ay - 10.5f * MathF.Sqrt(1 - k * k * 0.9f)) - 1, Hair);
        }

        Legs(0);

        // The thorax and head over the tops of the legs, with its eyes and fangs.
        c.Ball(hx - 2, hy, 8, 6.5f, L, M, D, 0.3f, -0.35f);
        c.Ball(hx + 5, hy + 1, 4.5f, 4, L, M, D);
        int hxi = (int)hx, hyi = (int)hy;
        bool eyesShut = sleep;
        foreach (var (ex, ey2, big) in new[] { (4, -2, true), (6, -2, true), (3, -4, false), (5, -4, false), (7, 0, false), (2, -1, false), (7, -3, false), (8, -1, false) })
        {
            if (eyesShut) { if (big) c.Set(hxi + ex, hyi + ey2, D); continue; }
            c.Set(hxi + ex, hyi + ey2, E);
            if (big) c.Set(hxi + ex, hyi + ey2 - 1, Color.White);
        }
        // Fangs: curved down, opened wide when it lunges or rears.
        bool open = lunge || rear || crouch;
        int fx0 = hxi + 7, fy0 = hyi + 3;
        foreach (int side in new[] { 0, 1 })
        {
            int ox = side == 0 ? 0 : -2;
            if (open)
            {
                c.Line(fx0 + ox, fy0, fx0 + ox + 3, fy0 + 2, Fang);
                c.Set(fx0 + ox + 3, fy0 + 3, Fang);
            }
            else
            {
                c.Line(fx0 + ox, fy0, fx0 + ox + 1, fy0 + 3, Fang);
                c.Set(fx0 + ox, fy0 + 4, Fang);
            }
        }
        if (look == 2 && !sleep) c.VLine(fx0 + 1, fy0 + 4, fy0 + 6, Hex(0xB8F05A));   // venom dripping
        if (look == 1 && open) c.Set(fx0 + 4, fy0 + 2, Color.White);
        return c;
    }

    /// <summary>Beaten: curled up, then over on its back with its legs drawn up, then shrivelled.</summary>
    static Canvas QueenDead(Canvas c, int k, Color L, Color M, Color D, Color Mk, Color Hair)
    {
        const int ground = QueenH - 1;
        float cy = k == 0 ? 31 : 34, ry = k == 0 ? 8 : 5.5f, rx = k == 0 ? 13 : 14;
        // Legs curled up in the air, over the belly.
        for (int i = 0; i < 8; i++)
        {
            float bx = 14 + i * 4.5f, curl = k == 0 ? 12 : 8;
            int kx = (int)(bx + (i % 2 == 0 ? -2 : 2)), ky = (int)(cy - ry - curl + (i % 3));
            c.Line((int)bx, (int)(cy - ry + 2), kx, ky, i % 2 == 0 ? D : M, 2);
            c.Line(kx, ky, kx + (i < 4 ? 3 : -3), ky + 3, i % 2 == 0 ? D : M);
        }
        c.Ball(24, cy, rx, ry, L, M, D);
        c.Ball(40, cy + 1, 6, ry * 0.8f, L, M, D);
        c.HLine(16, 30, (int)cy + 1, Mk);
        c.HLine(10, 52, ground, D);
        if (k == 1)
        {
            c.Set(43, (int)cy, Hair);
            c.Set(45, (int)cy + 1, Hair);
        }
        return c;
    }

    // ---------------------------------------------------------------- the slime sovereign

    /// <summary>
    /// The slime sovereign: a great wobbling dome of green slime, glossy and full of bubbles, a dark heart
    /// floating inside, an angry royal face and a little gold crown with a ruby. It hops (2-5), squashes flat
    /// to spring (6), stretches tall as it leaps (7), puffs up with its mouth wide to call slimes (8), sleeps
    /// as a puddle with its crown slipping (9), and melts away when beaten, leaving the crown.
    /// </summary>
    static Canvas MakeSovereign(int f)
    {
        var c = new Canvas(SovereignW, SovereignH);
        Color L = Hex(0x9AEA7A), M = Hex(0x5CB84A), D = Hex(0x2E7A32), Deep = Hex(0x1C4E26);
        Color gold = Hex(0xF2C94C), goldD = Hex(0xB08420), gem = Hex(0xE8344A);
        const int ground = SovereignH - 1;
        (float rx, float ry, float lift) = f switch
        {
            0 => (22f, 17f, 0f), 1 => (22.5f, 16.5f, 0f),
            2 => (24, 15, 0), 3 => (20, 19, 2), 4 => (21, 18, 5), 5 => (25, 14, 0),
            TitanWindup => (27, 12, 0), TitanStrike => (18, 22, 3), TitanCast => (23.5f, 19, 0),
            TitanSleep => (26, 9, 0), TitanRise => (24, 14, 0),
            TitanDie => (25, 12, 0), TitanDie + 1 => (27, 7, 0), _ => (27, 4, 0),
        };
        float cx = 29, cy = ground + 1 - lift - ry * 0.82f;
        float top = cy - ry, bottom = Math.Min(ground - lift, cy + ry);
        bool dying = f >= TitanDie, flat = f == TitanDie + 2;

        // The body: a dome cut flat where it sits, lit from the upper left, darker at the rim.
        void Dome(float r, float s, Color col)
        {
            for (int y = (int)(cy - s); y <= (int)bottom; y++)
                for (int x = (int)(cx - r); x <= (int)(cx + r); x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - cy) / s;
                    if (dx * dx + dy * dy <= 1) c.Set(x, y, col);
                }
        }
        Dome(rx, ry, D);
        Dome(rx - 1.5f, ry - 1.5f, M);
        // The light side, and a glossy shine.
        for (int y = (int)top; y <= (int)bottom; y++)
            for (int x = (int)(cx - rx); x <= (int)cx; x++)
            {
                if (c.Get(x, y) != M) continue;
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (-(dx * 0.6f + dy * 0.8f) > 0.45f) c.Set(x, y, L);
            }
        // A dark heart floating inside, and bubbles rising through it.
        if (!flat)
        {
            // A darker heart deep inside, seen faintly through the slime.
            c.Ball(cx - 2, cy + ry * 0.3f, rx * 0.22f, ry * 0.2f, D, D, Deep);
            foreach (var (bx, by, br) in new[] { (-10f, 0.1f, 1.5f), (8f, 0.35f, 1f), (-4f, 0.5f, 1f), (12f, -0.1f, 1.5f), (2f, -0.3f, 1f) })
            {
                int x = (int)(cx + bx * rx / 22), y = (int)(cy + by * ry + (f % 4 == 1 ? -1 : 0));
                if (c.Get(x, y).A == 0) continue;
                c.Set(x, y, L);
                if (br > 1) { c.Set(x + 1, y, L); c.Set(x, y - 1, Color.White); }
            }
            c.Rect((int)(cx - rx * 0.55f), (int)(top + ry * 0.25f), 4, 2, Color.White);
            c.Rect((int)(cx - rx * 0.55f) - 1, (int)(top + ry * 0.25f) + 2, 2, 2, Color.White * 0.85f);
            c.Set((int)(cx - rx * 0.3f), (int)(top + ry * 0.18f), Color.White);
        }
        if (dying)
        {
            // Melting: drips running down and a spreading puddle.
            for (int i = 0; i < 6; i++)
            {
                int x = (int)(cx - rx + 4 + i * rx / 3), len = 2 + (i * 5 + f) % 4;
                c.VLine(x, ground - len, ground, D);
            }
            c.HLine((int)(cx - rx - 2), (int)(cx + rx + 2), ground, D);
        }

        // The face, on the side it faces: big angry eyes under heavy brows, and a grin with two fangs.
        int ex = (int)(cx + rx * 0.25f), eyY = (int)(cy - ry * 0.25f);
        if (!flat)
        {
            bool shut = f == TitanSleep, half = f == TitanRise, xEyes = dying;
            foreach (int ox in new[] { 0, 8 })
            {
                int x = ex + ox;
                if (shut) { c.HLine(x - 1, x + 2, eyY + 1, Deep); continue; }
                if (xEyes)
                {
                    c.Line(x - 1, eyY - 1, x + 2, eyY + 2, Deep);
                    c.Line(x + 2, eyY - 1, x - 1, eyY + 2, Deep);
                    continue;
                }
                c.Rect(x - 1, eyY - (half ? 0 : 2), 4, half ? 2 : 5, Color.White);
                c.Rect(x + 1, eyY - (half ? 0 : 1), 2, half ? 2 : 3, Hex(0x1A1020));
                c.Set(x + 1, eyY - (half ? 0 : 1), Color.White);
                // Brows slanting down toward the middle: cross.
                bool angry = f is TitanWindup or TitanStrike or TitanCast || f < TitanWindup;
                if (angry)
                {
                    if (ox == 0) c.Line(x - 2, eyY - 4, x + 3, eyY - 3, Deep);
                    else c.Line(x - 2, eyY - 3, x + 3, eyY - 4, Deep);
                }
            }
            int my = eyY + 5;
            if (f == TitanCast)
            {
                // Mouth wide open: calling its brood.
                c.Ellipse(ex + 5, my + 2, 5, 3.5f, Hex(0x1A1020));
                c.Ellipse(ex + 5, my + 4, 3, 1.5f, Hex(0xC83A5A));
                c.Set(ex + 2, my - 1, Color.White);
                c.Set(ex + 8, my - 1, Color.White);
            }
            else if (!shut && !dying)
            {
                c.HLine(ex, ex + 10, my, Deep);
                c.Set(ex - 1, my - 1, Deep);
                c.Set(ex + 11, my - 1, Deep);
                c.Set(ex + 2, my + 1, Color.White);
                c.Set(ex + 8, my + 1, Color.White);
            }
        }

        // The crown: a gold band with three points and a ruby, sitting a little askew (slipping off as it sleeps).
        int crx = (int)(cx + rx * 0.1f) + (f == TitanSleep ? 6 : 0), cry = (int)top - 4 + (f == TitanSleep ? 2 : 0);
        if (flat) { crx = (int)cx + 18; cry = ground - 5; }
        if (dying && !flat) cry += 1;
        c.Rect(crx - 5, cry + 2, 11, 3, gold);
        c.HLine(crx - 5, crx + 5, cry + 4, goldD);
        foreach (int px in new[] { -5, 0, 5 })
        {
            c.VLine(crx + px, cry - 1, cry + 1, gold);
            c.Set(crx + px, cry - 2, Hex(0xFFF0A0));
        }
        c.Set(crx - 3, cry + 1, gold);
        c.Set(crx + 3, cry + 1, gold);
        c.Rect(crx - 1, cry + 2, 2, 2, gem);
        c.Set(crx - 1, cry + 2, Hex(0xFFB0B8));
        return c;
    }

    // ---------------------------------------------------------------- the dire alpha

    /// <summary>
    /// The dire alpha: a wolf as big as a horse, side on and facing right. A deep chest under a shaggy ruff,
    /// a long scarred head with yellow eyes, a bushy tail. It trots (2-5), drops low snarling with its hackles up
    /// (6), springs with its jaws wide and forelegs reaching (7), sits back and howls at the roof (8), sleeps
    /// curled nose to tail (9), and goes down on its side when beaten.
    /// </summary>
    static Canvas MakeAlpha(int f)
    {
        var c = new Canvas(AlphaW, AlphaH);
        Color L = Hex(0x9C9CA8), M = Hex(0x62626E), D = Hex(0x3C3C46), Deep = Hex(0x22222A), Belly = Hex(0xC4C0B6);
        Color eye = Hex(0xFFD040), mouth = Hex(0x8A2A2A), tooth = Hex(0xF2E6D2), scar = Hex(0xD8B0A8);
        const int ground = AlphaH - 1;
        if (f >= TitanDie + 1 || f == TitanSleep) return AlphaDown(c, f, L, M, D, Deep, Belly, scar);

        bool walk = f is >= TitanWalk and < TitanWindup, crouch = f == TitanWindup, leap = f == TitanStrike, howl = f == TitanCast;
        bool rise = f == TitanRise, stagger = f == TitanDie;
        int k = f - TitanWalk;
        float bob = f == 1 || walk && k % 2 == 1 ? -1 : 0;
        // Where the hips, chest and head are.
        Vector2 hip = new(19, 21 + bob), chest = new(39, 21 + bob), head = new(50, 13 + bob);
        if (crouch) { hip += new Vector2(0, 4); chest += new Vector2(0, 5); head = new(51, 21); }
        if (leap) { hip = new(17, 15); chest = new(39, 13); head = new(52, 9); }
        if (howl) { hip = new(20, 27); chest = new(35, 17); head = new(42, 6); }
        if (rise) { hip = new(20, 27); chest = new(38, 20); head = new(49, 13); }
        if (stagger) { hip += new Vector2(0, 2); chest += new Vector2(0, 4); head = new(51, 20); }

        // Legs: back legs bend at the hock, front legs straight down; the far pair darker, behind.
        void Leg(Vector2 top, Vector2 knee, Vector2 paw, Color col, int thick)
        {
            c.Line((int)top.X, (int)top.Y, (int)knee.X, (int)knee.Y, col, thick + 1);
            c.Line((int)knee.X, (int)knee.Y, (int)paw.X, (int)paw.Y, col, thick);
            c.Rect((int)paw.X - 1, (int)paw.Y - 1, 4, 2, col);
        }
        float s = walk ? MathF.Sin(k * MathF.PI / 2) * 4 : 0;
        Vector2[] backPaw = { new(15 - s, ground), new(19 + s, ground) }, frontPaw = { new(40 + s, ground), new(44 - s, ground) };
        if (crouch) { backPaw = new Vector2[] { new(12, ground), new(16, ground) }; frontPaw = new Vector2[] { new(44, ground), new(48, ground) }; }
        if (leap) { backPaw = new Vector2[] { new(2, 25), new(6, 28) }; frontPaw = new Vector2[] { new(57, 20), new(54, 24) }; }
        if (howl || rise) { backPaw = new Vector2[] { new(24, ground), new(28, ground) }; frontPaw = new Vector2[] { new(38, ground), new(41, ground) }; }
        for (int far = 1; far >= 0; far--)
        {
            var col = far == 1 ? D : M;
            var bp = backPaw[far == 1 ? 1 : 0];
            var bt = hip + new Vector2(far == 1 ? 3 : 0, 3);
            var hock = leap ? Vector2.Lerp(bt, bp, 0.55f) + new Vector2(0, -2) : new Vector2((bt.X + bp.X) / 2 + 3, (bt.Y + bp.Y) / 2 + 2);
            if (howl || rise) hock = new Vector2(bt.X + 9, ground - 3);
            if (far == 1) Leg(bt, hock, bp, col, 2);
            var fp = frontPaw[far == 1 ? 1 : 0];
            var ft = chest + new Vector2(far == 1 ? 2 : -1, 5);
            var elbow = leap ? Vector2.Lerp(ft, fp, 0.5f) + new Vector2(0, 2) : new Vector2((ft.X + fp.X) / 2, (ft.Y + fp.Y) / 2);
            if (far == 1) Leg(ft, elbow, fp, col, 2);
            if (far == 0)
            {
                // The near legs go on after the body; remember them.
                _alphaNear = (bt, hock, bp, ft, elbow, fp);
            }
        }

        // The tail: bushy, swaying, streaming out behind in a leap.
        int sway = f == 1 ? 1 : walk ? (k % 2 == 0 ? 1 : -1) : 0;
        var tailRoot = hip + new Vector2(-6, -2);
        var tailTip = leap ? tailRoot + new Vector2(-14, -3) : howl ? tailRoot + new Vector2(-12, 9) : crouch ? tailRoot + new Vector2(-11, 7) : tailRoot + new Vector2(-12, 7 + sway);
        c.Line((int)tailRoot.X, (int)tailRoot.Y, (int)tailTip.X, (int)tailTip.Y, M, 5);
        c.Line((int)tailRoot.X, (int)tailRoot.Y - 2, (int)tailTip.X, (int)tailTip.Y - 2, L, 2);
        c.Rect((int)tailTip.X - 2, (int)tailTip.Y - 1, 3, 3, Belly);

        // The body: haunches, a long back and a deep chest, pale underneath, darker along the spine.
        var mid = Vector2.Lerp(hip, chest, 0.5f);
        c.Ball(hip.X, hip.Y, 9, 7.5f, L, M, D);
        c.Ball(mid.X, mid.Y, 11, 7, L, M, D);
        c.Ball(chest.X, chest.Y, 9, 9, L, M, D);
        for (float t = 0; t <= 1; t += 0.05f)
        {
            var p = Vector2.Lerp(hip, chest, t);
            c.Set((int)p.X, (int)(p.Y + 5 + 2 * MathF.Sin(t * MathF.PI)), Belly);
            c.Set((int)p.X, (int)(p.Y - 6.5f - MathF.Sin(t * MathF.PI)), Deep);
        }
        // The near legs, over the body.
        {
            var (bt, hock, bp, ft, elbow, fp) = _alphaNear;
            Leg(bt, hock, bp, M, 2);
            c.Ball(bt.X, bt.Y - 1, 6, 6, L, M, D);
            Leg(ft, elbow, fp, M, 2);
            c.Set((int)fp.X + 2, (int)fp.Y - 1, Belly);
        }

        // The ruff: shaggy fur standing up round the neck, higher when its hackles are up.
        float ruff = crouch ? 10 : 8;
        var neck = Vector2.Lerp(chest, head, 0.45f);
        c.Ball(neck.X, neck.Y, 7, ruff, L, M, D);
        for (int i = 0; i < 7; i++)
        {
            float a = MathF.PI * (0.9f + i * 0.17f);
            var tip = neck + new Vector2(MathF.Cos(a) * 8.5f, MathF.Sin(a) * (ruff + 2));
            c.Line((int)neck.X, (int)neck.Y, (int)tip.X, (int)tip.Y, i % 2 == 0 ? L : M);
        }

        // The head: a broad skull, ears up (flat back when snarling), a long muzzle, open when it bites or howls.
        float hxx = head.X, hyy = head.Y;
        Vector2 dir = howl ? Vector2.Normalize(new Vector2(0.45f, -1)) : crouch ? Vector2.Normalize(new Vector2(1, 0.25f)) : Vector2.UnitX;
        var muzzle = head + dir * 8;
        c.Ball(hxx, hyy, 6.5f, 5.5f, L, M, D);
        bool open = leap || howl || crouch;
        c.Line((int)(hxx + dir.X * 3), (int)(hyy + dir.Y * 3 - 1), (int)muzzle.X, (int)muzzle.Y - 1, M, 4);
        c.Line((int)(hxx + dir.X * 3), (int)(hyy + dir.Y * 3 - 3), (int)muzzle.X, (int)muzzle.Y - 2, L);
        c.Rect((int)muzzle.X, (int)muzzle.Y - 2, 2, 2, Deep);                        // the nose
        var jawEnd = open ? muzzle + (howl ? new Vector2(3, 2) : new Vector2(-1, 5)) : muzzle + new Vector2(-1, 2);
        c.Line((int)(hxx + 1), (int)(hyy + 3), (int)jawEnd.X, (int)jawEnd.Y, M, 2);
        if (open)
        {
            c.Line((int)(hxx + 2), (int)(hyy + 2), (int)(muzzle.X - 1), (int)(muzzle.Y + 1), mouth);
            c.Set((int)muzzle.X - 1, (int)muzzle.Y, tooth);
            c.Set((int)jawEnd.X, (int)jawEnd.Y - 1, tooth);
            c.Set((int)(hxx + 4), (int)(hyy + 2), tooth);
        }
        // Ears: pricked up, or laid flat back in a snarl.
        var ear = crouch || leap ? new Vector2(-6, -2) : new Vector2(-2, -7);
        c.Poly(D, head + new Vector2(-4, -3), head + new Vector2(0, -4), head + ear);
        c.Poly(M, head + new Vector2(-1, -3), head + new Vector2(2, -4), head + ear + new Vector2(3, 0));
        // A yellow eye, with an old scar across it.
        int ex = (int)(hxx + 2 + dir.X), eyy = (int)(hyy - 1 + dir.Y);
        c.Rect(ex, eyy, 2, 1, eye);
        c.Set(ex + 1, eyy, Color.White);
        c.Line(ex - 1, eyy - 3, ex + 2, eyy + 3, scar);
        c.Set(ex, eyy, eye);
        return c;
    }

    static (Vector2, Vector2, Vector2, Vector2, Vector2, Vector2) _alphaNear;

    /// <summary>Lying down: curled up asleep, or on its side when beaten.</summary>
    static Canvas AlphaDown(Canvas c, int f, Color L, Color M, Color D, Color Deep, Color Belly, Color scar)
    {
        const int ground = AlphaH - 1;
        bool asleep = f == TitanSleep;
        if (asleep)
        {
            // Curled nose to tail.
            c.Ball(28, 31, 18, 7, L, M, D);
            for (int x = 14; x < 42; x += 2) c.Set(x, 24 + Math.Abs(x - 28) / 6, Deep);
            c.Line(10, 33, 2, 36, M, 5);
            c.Line(4, 35, 30, 37, M, 4);                     // the tail wrapped round the front
            c.Line(6, 34, 28, 36, Belly);
            c.Ball(44, 32, 7, 5.5f, L, M, D);              // the head resting on its paws
            c.Line(48, 33, 56, 34, M, 4);
            c.Rect(56, 32, 2, 2, Deep);
            c.Poly(D, new Vector2(40, 28), new Vector2(43, 27), new Vector2(38, 23));
            c.HLine(45, 47, 31, Deep);                       // its eye, shut
            c.Rect(46, 36, 8, 2, M);
            return c;
        }
        int k = f - TitanDie - 1;
        float cy = k == 0 ? 30 : 32;
        // On its side, its legs out stiff towards us.
        foreach (var (x, len) in new[] { (17, 7), (22, 6), (37, 7), (42, 6) })
        {
            c.Line(x, (int)cy + 3, x + 6, Math.Min(ground, (int)cy + 3 + len / 2 + 2), M, 3);
            c.Rect(x + 6, Math.Min(ground - 1, (int)cy + 4 + len / 2), 3, 2, D);
        }
        c.Ball(30, cy, 18, k == 0 ? 7 : 6, L, M, D);
        for (int x = 15; x < 45; x++) c.Set(x, (int)cy + 5, Belly);
        c.Line(12, (int)cy, 2, (int)cy + 4, M, 4);
        c.Ball(50, cy, 6.5f, 5, L, M, D);
        c.Line(54, (int)cy + 1, 60, (int)cy + 2, M, 3);
        c.Rect(59, (int)cy, 2, 2, Deep);
        c.Line(49, (int)cy - 2, 51, (int)cy, Deep);
        c.Line(51, (int)cy - 2, 49, (int)cy, Deep);
        c.Line(48, (int)cy - 4, 51, (int)cy + 2, scar);
        return c;
    }
}
