using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The night monsters besides the slime: a gnome in a drooping nightcap who darts in with a thorn,
/// and a skeleton in a tattered scarf who swings a bone club. Also the hearts on the HUD.
/// </summary>
public static partial class Sprites
{
    /// <summary>Gnome frames, facing right: walk 0-3, wind-up, dash, hurt.</summary>
    public static Sprite Gnome = null!;
    public const int GnomeW = 18, GnomeH = 19, GnomeFeetX = 7, GnomeFrames = 7;
    public const int GnomeWindup = 4, GnomeDash = 5, GnomeHurt = 6;

    /// <summary>Skeleton frames, facing right: walk 0-3, wind-up, swing, recover, then falling apart 7-9.</summary>
    public static Sprite Skeleton = null!;
    public const int SkeletonW = 26, SkeletonH = 27, SkeletonFeetX = 11, SkeletonFrames = 10;
    public const int SkeletonWindup = 4, SkeletonSwing = 5, SkeletonRecover = 6, SkeletonFall = 7;

    /// <summary>The HUD's hearts, 7x6 each: full, half, empty.</summary>
    public static Sprite Hearts = null!;
    public const int HeartW = 7, HeartH = 6;

    static readonly Color Night = Hex(0x120A1C);

    static void BuildMonsters()
    {
        var gnome = new Canvas(GnomeW * GnomeFrames, GnomeH);
        for (int f = 0; f < GnomeFrames; f++)
        {
            var c = MakeGnome(f);
            c.Outline(Night);
            gnome.Blit(c, f * GnomeW, 0);
        }
        Gnome = Bake(gnome, "gnome");

        var skel = new Canvas(SkeletonW * SkeletonFrames, SkeletonH);
        for (int f = 0; f < SkeletonFrames; f++)
        {
            var c = MakeSkeleton(f);
            c.Outline(Night);
            skel.Blit(c, f * SkeletonW, 0);
        }
        Skeleton = Bake(skel, "skeleton");

        var hearts = new Canvas(HeartW * 3, HeartH);
        string[] shape = { ".xx.xx.", "xxxxxxx", "xxxxxxx", ".xxxxx.", "..xxx..", "...x..." };
        Color red = Hex(0xE34B5F), shine = Hex(0xFFB3BE), deep = Hex(0xA8293F), empty = Hex(0x5A3C34), emptyLo = Hex(0x47302A);
        for (int f = 0; f < 3; f++)
            for (int y = 0; y < HeartH; y++)
                for (int x = 0; x < HeartW; x++)
                {
                    if (shape[y][x] != 'x') continue;
                    bool filled = f == 0 || (f == 1 && x < 3);
                    var col = filled ? (y >= 3 ? deep : red) : (y >= 3 ? emptyLo : empty);
                    if (filled && y == 1 && x == 1) col = shine;
                    hearts.Set(f * HeartW + x, y, col);
                }
        Hearts = Bake(hearts, "hearts");
    }

    static void PaintBone(Canvas c)
    {
        Color l = Hex(0xF4F0E0), m = Hex(0xD9D1B8), d = Hex(0xA39A80);
        c.Line(5, 11, 11, 5, m, 2);
        c.Line(5, 10, 10, 5, l);
        foreach (var (x, y) in new[] { (3.5f, 11f), (5f, 12.5f), (11f, 3.5f), (12.5f, 5f) })
            c.Ball(x, y, 1.8f, 1.8f, l, m, d);
    }

    /// <summary>One frame of the night gnome, facing right, feet on the bottom row.</summary>
    static Canvas MakeGnome(int f)
    {
        var c = new Canvas(GnomeW, GnomeH);
        Color capL = Hex(0x7278D8), capM = Hex(0x4A50AE), capD = Hex(0x2E3176), bobble = Hex(0xF6EBB4);
        Color beardL = Hex(0xF6F2E8), beardM = Hex(0xD8D2C4), beardD = Hex(0xA69E8E);
        Color skin = Hex(0xE9B596), noseL = Hex(0xF4A898), noseM = Hex(0xDA7E70), noseD = Hex(0xA8564C);
        Color coatL = Hex(0x86A45A), coatM = Hex(0x5E7C3C), coatD = Hex(0x3C5428);
        Color boot = Hex(0x5A3A28), bootBack = Hex(0x3E281C), shaft = Hex(0x7A5A3A), tip = Hex(0xD4DAE0);
        Color eye = Hex(0xFFE46A);

        bool walk = f < 4;
        int dy = walk ? (f % 2 == 1 ? -1 : 0) : f == GnomeWindup ? 2 : 0;
        int dx = f == GnomeDash ? 2 : f == GnomeHurt ? -1 : 0;
        const int ground = GnomeH - 1;

        // Boots: a little trot, both feet planted for the wind-up, stretched out for the dash.
        (int back, int front) feet = f switch
        {
            0 => (3, 8), 1 => (5, 6), 2 => (7, 4), 3 => (5, 6),
            GnomeWindup => (3, 8), GnomeDash => (1, 10), _ => (4, 7),
        };
        bool backUp = walk && f == 3, frontUp = walk && f == 1;
        c.Rect(feet.back, ground - 1 - (backUp ? 1 : 0), 3, 2, bootBack);
        c.Rect(feet.front, ground - 1 - (frontUp ? 1 : 0), 3, 2, boot);

        // The thorn spear: slung behind on the walk, drawn back for the wind-up, thrust out in the dash.
        if (f == GnomeDash)
        {
            c.Line(8, 13, 16, 12, shaft);
            c.Line(16, 12, 17, 12, tip);
        }
        else if (f == GnomeWindup)
        {
            c.Line(9, 14 + dy - 2, 1, 15 + dy - 2, shaft);
            c.Set(10, 14 + dy - 2, tip);
        }
        else c.Line(2, 9 + dy, 4, 16 + dy, shaft);

        // The round body in a moss-green coat, with a belt.
        c.Ball(7 + dx * 0.5f, 13.5f + dy, 4.6f, 3.6f, coatL, coatM, coatD);
        c.Rect(3 + dx / 2, 14 + dy, 9, 1, Hex(0x3A2A20));
        c.Set(9 + dx / 2, 14 + dy, Hex(0xF2C14E));

        // Beard, face and a big rosy nose.
        int hx = dx, hy = dy;
        c.Ball(9 + hx, 11.5f + hy, 2.8f, 2.6f, beardL, beardM, beardD);
        c.Poly(beardM, new Vector2(7 + hx, 12 + hy), new Vector2(11.5f + hx, 12 + hy), new Vector2(9.5f + hx, 16.5f + hy));
        c.Set(9 + hx, 13 + hy, beardL);
        c.Rect(7 + hx, 8 + hy, 4, 2, skin);
        c.Ball(11.6f + hx, 9.8f + hy, 1.5f, 1.4f, noseL, noseM, noseD);
        if (f == GnomeHurt)
        {
            c.Set(9 + hx, 9 + hy, Hex(0x2A1E22));
            c.Set(10 + hx, 9 + hy, Hex(0x2A1E22));
        }
        else
        {
            c.Set(9 + hx, 9 + hy, eye);
            c.Set(10 + hx, 9 + hy, Hex(0xFFFFFF));
        }

        // The nightcap: a cone over the eyes whose tip flops back, with a bobble on the end.
        int lean = f == GnomeWindup ? -1 : f == GnomeDash ? -2 : 0;
        int sway = walk ? (f == 1 ? -1 : f == 3 ? 1 : 0) : 0;
        c.Poly(capM, new Vector2(3 + hx, 8 + hy), new Vector2(12.5f + hx, 8 + hy), new Vector2(9 + hx, 2 + hy), new Vector2(6 + hx, 1.5f + hy));
        c.Poly(capD, new Vector2(6 + hx, 1.5f + hy), new Vector2(8 + hx, 3 + hy), new Vector2(3 + hx + lean + sway, 1 + hy), new Vector2(2 + hx + lean + sway, -0.5f + hy));
        c.Line(9 + hx, 3 + hy, 11 + hx, 7 + hy, capL);
        c.Rect(3 + hx, 7 + hy, 10, 1, capD);
        c.Ball(1.6f + hx + lean + sway, 0.8f + hy, 1.3f, 1.3f, bobble, bobble, Hex(0xC9B97A));
        return c;
    }

    /// <summary>One frame of the night skeleton, facing right, feet on the bottom row.</summary>
    static Canvas MakeSkeleton(int f)
    {
        var c = new Canvas(SkeletonW, SkeletonH);
        Color l = Hex(0xF4F0E0), m = Hex(0xD9D1B8), d = Hex(0xA39A80);
        Color socket = Hex(0x2A2230), glow = Hex(0x8AF4E6);
        Color scarf = Hex(0x8A5A72), scarfD = Hex(0x5E3A50);
        const int ground = SkeletonH - 1;

        if (f >= SkeletonFall)
        {
            // Falling apart into a heap of bones (and, played backwards, rising from one).
            int k = f - SkeletonFall; // 0 slumping, 1 tumbling, 2 a heap
            int sy = 8 + k * 6;
            if (k < 2)
            {
                c.Line(9, 16 + k * 3, 13, ground - 1, m);
                c.Line(11, 18 + k * 2, 15, ground, d);
                for (int i = 0; i < 3; i++) c.Line(7 + k, 14 + i * 2 + k * 3, 12 + k, 14 + i * 2 + k * 4, i % 2 == 0 ? l : m);
            }
            else
            {
                c.Line(4, ground, 10, ground - 2, m);
                c.Line(12, ground - 1, 19, ground, l);
                c.Line(7, ground - 1, 15, ground - 3, d);
                c.Rect(16, ground - 2, 3, 2, m);
            }
            c.Line(5, ground - 1, 9, ground - 1 - k, scarf, 2);
            c.Ball(12 + k * 2, sy - (k == 2 ? 1 : 0), 4.2f, 3.9f, l, m, d);
            c.Rect(14 + k * 2, sy - 1, 2, 2, socket);
            c.Set(15 + k * 2, sy - 1, k == 2 ? socket : glow);
            return c;
        }

        bool walk = f < 4;
        int bob = walk && f % 2 == 1 ? -1 : 0;
        int lean = f == SkeletonWindup ? -1 : f == SkeletonSwing ? 1 : 0;
        int hx = 11 + lean, top = 1 + bob + (f == SkeletonRecover ? 1 : 0);

        // Legs: a stiff, jerky walk.
        int[][] legs = { new[] { 8, 14 }, new[] { 10, 12 }, new[] { 14, 8 }, new[] { 12, 10 } };
        int[] lx = walk ? legs[f] : f == SkeletonSwing ? new[] { 7, 15 } : new[] { 9, 13 };
        int hipY = top + 19;
        c.Line(10, hipY, lx[0], ground - 1, d);
        c.Rect(lx[0] - 1, ground, 3, 1, d);
        c.Line(12, hipY, lx[1], ground - 1, l);
        c.Rect(lx[1], ground, 3, 1, m);

        // The back arm, then spine, pelvis and ribs, with gaps you can see through.
        c.Line(hx - 2, top + 12, hx - 4, top + 17, d);
        c.Rect(9 + lean, hipY - 1, 5, 2, m);
        c.Line(hx - 1, top + 10, hx - 1, hipY, m);
        for (int i = 0; i < 3; i++)
        {
            int ry = top + 12 + i * 2;
            int w = i == 2 ? 3 : 5;
            c.Line(hx - 3, ry, hx - 3 + w, ry, i == 0 ? l : m);
        }

        // The scarf at the neck, its ragged tail blowing back.
        int flap = walk ? f % 2 : 0;
        c.Rect(hx - 3, top + 9, 6, 2, scarf);
        c.Poly(scarfD, new Vector2(hx - 3, top + 9), new Vector2(hx - 8, top + 12 + flap), new Vector2(hx - 7, top + 13 + flap), new Vector2(hx - 2, top + 11));
        c.Set(hx - 7, top + 12 + flap, scarf);

        // The skull: big and round, a glowing eye in its socket, and a grinning jaw.
        c.Ball(hx + 1, top + 4.5f, 4.6f, 4.3f, l, m, d);
        c.Rect(hx - 1, top + 8, 5, 2, m);
        c.Set(hx, top + 9, socket);
        c.Set(hx + 2, top + 9, socket);
        c.Rect(hx + 2, top + 3, 2, 2, socket);
        c.Set(hx + 3, top + 3, glow);
        c.Set(hx + 5, top + 6, socket);
        if (f == SkeletonWindup) c.Set(hx + 2, top + 3, glow);

        // The front arm and its bone club.
        var shoulder = new Point(hx + 1, top + 12);
        (Point hand, Point end) club = f switch
        {
            SkeletonWindup => (new Point(hx - 1, top + 6), new Point(hx - 6, top - 1)),
            SkeletonSwing => (new Point(hx + 6, top + 14), new Point(hx + 13, top + 18)),
            SkeletonRecover => (new Point(hx + 4, top + 18), new Point(hx + 8, ground - 1)),
            _ => (new Point(hx + 4, top + 15), new Point(hx + 9, top + 18 + (f % 2))),
        };
        c.Line(shoulder.X, shoulder.Y, club.hand.X, club.hand.Y, l);
        c.Line(club.hand.X, club.hand.Y, club.end.X, club.end.Y, m, 2);
        c.Ball(club.end.X + 0.5f, club.end.Y + 0.5f, 1.8f, 1.8f, l, m, d);
        return c;
    }
}
