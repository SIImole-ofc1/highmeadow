using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Spiders, side on and facing right with their feet on the bottom row: small quick ones in six colours
/// (black with a red hourglass, brown, forest green, cave pale, crimson, violet), and the big hairy weaver
/// that rears up to spit its web. Also spider silk and a spider eye for the backpack, and the journey book's icon.
/// </summary>
public static partial class Sprites
{
    public static readonly Sprite[] Spiders = new Sprite[Core.Monsters.SpiderColours];
    public const int SpiderW = 22, SpiderH = 12, SpiderFeetX = 10, SpiderFrames = 6, SpiderBite = 4, SpiderHurt = 5;
    public static Sprite Weaver = null!;
    public const int WeaverW = 36, WeaverH = 24, WeaverFeetX = 17, WeaverFrames = 7, WeaverRear = 4, WeaverSpit = 5, WeaverHurt = 6;

    /// <summary>Body light, middle and dark, the marking on its back, and its eyes.</summary>
    static readonly (uint L, uint M, uint D, uint Mark, uint Eye)[] SpiderLooks =
    {
        (0x4A4450, 0x2A2630, 0x16121A, 0xD83A3A, 0xFF4A4A),   // black, a red hourglass
        (0x9A7A56, 0x6E5236, 0x45321E, 0xD8B888, 0xFFD040),   // brown, pale stripes
        (0x8ABA5A, 0x5A8A36, 0x34561E, 0xD8E870, 0xFF6A3A),   // forest green
        (0xD8D8E0, 0xA8A8B8, 0x6E6E80, 0x7A9ACC, 0x5AC8FF),   // cave pale
        (0xD85A4A, 0xA0302A, 0x601818, 0xFFC060, 0xFFE060),   // crimson
        (0x9A6AC8, 0x6A3E96, 0x3E2260, 0xE09AF0, 0x7AFF9A),   // violet
    };

    static void BuildSpiders()
    {
        for (int v = 0; v < Spiders.Length; v++)
        {
            int look = v;
            Spiders[v] = Strip(SpiderW, SpiderH, SpiderFrames, f => MakeSpider(f, look), "spider " + v, outline: false);
        }
        Weaver = Strip(WeaverW, WeaverH, WeaverFrames, MakeWeaver, "weaver", outline: false);
    }

    /// <summary>Silk, a spider eye and the journey book, painted with the other icons (after they're cleared).</summary>
    static void BuildSpiderIcons()
    {

        var silk = new Canvas(16, 16);
        // A skein of white thread wound round two pegs.
        silk.Ellipse(8, 9, 5.5f, 4, Hex(0xE8E8F0));
        for (int y = 6; y <= 12; y += 2) silk.HLine(3, 13, y, Hex(0xC8C8D8));
        silk.Ellipse(8, 9, 2, 1.5f, Hex(0xFFFFFF));
        silk.Line(3, 5, 13, 13, Hex(0xF4F4FA));
        silk.Outline(Outline);
        Icons["silk"] = Bake(silk, "icon_silk");

        var eye = new Canvas(16, 16);
        eye.Ball(8, 8, 5, 5, Hex(0xE06A6A), Hex(0xA02A3A), Hex(0x5A1020));
        eye.Ellipse(8, 8, 2, 2.4f, Hex(0x1A0A10));
        eye.Rect(6, 5, 2, 2, Color.White);
        eye.Outline(Outline);
        Icons["spider_eye"] = Bake(eye, "icon_spider_eye");

        // The journey book: a thick leather book with cream page edges, a gold clasp and three claw marks.
        var book = new Canvas(16, 16);
        book.Rect(3, 2, 11, 13, Hex(0xE8D8B0));                 // the pages, seen at the edge
        for (int y = 4; y < 14; y += 2) book.HLine(12, 13, y, Hex(0xC8B488));
        book.Rect(2, 1, 10, 13, Hex(0x7A3E24));                 // the cover
        book.Rect(2, 1, 2, 13, Hex(0x5A2A16));                  // the spine
        book.HLine(4, 11, 1, Hex(0x9A5432));
        book.Rect(11, 6, 3, 3, Hex(0xD9B04E));                  // the clasp
        book.Set(12, 7, Hex(0x8A6A20));
        for (int i = 0; i < 3; i++) book.Line(5 + i * 2, 4, 7 + i * 2, 11, Hex(0xE8C878));   // claw marks
        book.Outline(Outline);
        Icons["journey_book"] = Bake(book, "icon_journey_book");

        // The guide: a slim blue book with a gold question mark on it and a red ribbon.
        var guide = new Canvas(16, 16);
        guide.Rect(3, 2, 11, 13, Hex(0xEADDBA));
        for (int y = 4; y < 14; y += 2) guide.HLine(12, 13, y, Hex(0xC8B488));
        guide.Rect(2, 1, 11, 13, Hex(0x2F5C94));
        guide.Rect(2, 1, 2, 13, Hex(0x1F3F6E));
        guide.HLine(4, 12, 1, Hex(0x5C8CC4));
        guide.HLine(4, 12, 13, Hex(0x234A7C));
        foreach (var (qx, qy) in new[] { (7, 3), (8, 3), (9, 3), (6, 4), (10, 4), (10, 5), (9, 6), (8, 7), (8, 8), (8, 10) }) guide.Set(qx, qy, Hex(0xFFD970));
        guide.Rect(5, 13, 2, 3, Hex(0xC8402E));
        guide.Outline(Outline);
        Icons["guide_book"] = Bake(guide, "icon_guide_book");
    }

    /// <summary>One leg: from the hip up to a high knee, then down to the foot.</summary>
    static void Leg(Canvas c, float hx, float hy, float kx, float ky, float fx, float fy, Color col, int thick = 1)
    {
        c.Line((int)MathF.Round(hx), (int)MathF.Round(hy), (int)MathF.Round(kx), (int)MathF.Round(ky), col, thick);
        c.Line((int)MathF.Round(kx), (int)MathF.Round(ky), (int)MathF.Round(fx), (int)MathF.Round(fy), col, 1);
    }

    /// <summary>
    /// Side on, raised up on eight thin legs that arch high over its back: a round abdomen behind, a small
    /// head in front. Four far legs (darker) behind the body, four near ones over it, stepping in two sets as
    /// it scuttles; front legs up and fangs out to bite; legs drawn in when hit.
    /// </summary>
    static Canvas MakeSpider(int f, int look)
    {
        var c = new Canvas(SpiderW, SpiderH);
        var (l, m, d, mark, eye) = SpiderLooks[look];
        Color L = Hex(l), M = Hex(m), D = Hex(d), Mk = Hex(mark), E = Hex(eye);
        const int ground = SpiderH - 1;
        bool bite = f == SpiderBite, hurt = f == SpiderHurt;
        float bob = bite ? -1 : hurt ? 1.5f : f % 2 == 1 ? -0.5f : 0;
        float ax = 6, ay = 6 + bob, hx = 11.5f, hy = 7 + bob;
        // Knee and foot of each leg, back to front.
        (float Kx, float Ky, float Fx)[] legs = { (6, 1.5f, 1), (9, 0.5f, 5), (14.5f, 0.5f, 16), (17, 1.5f, 20.5f) };
        void Legs(int far)
        {
            for (int i = 0; i < legs.Length; i++)
            {
                var (kx, ky, fx) = legs[i];
                bool setA = (i + far) % 2 == 0;
                float step = f < 4 ? MathF.Sin(f * MathF.PI / 2) * 1.6f * (setA ? 1 : -1) : 0;
                float hipX = hx - 1 + i * 0.7f, hipY = hy + 0.5f;
                float footX = fx + step + (far == 1 ? (i < 2 ? 1 : -1) : 0), footY = ground;
                float kneeX = kx + step * 0.4f, kneeY = ky + bob * 0.5f + (far == 1 ? 1 : 0) + (setA && f < 4 && f % 2 == 1 ? 0.5f : 0);
                if (hurt)
                {
                    // Curled in under itself.
                    footX = hipX + (fx - hipX) * 0.5f; kneeX = hipX + (kx - hipX) * 0.7f; kneeY = ky + 3;
                }
                if (bite && i == 3)
                {
                    // Front legs raised to strike.
                    kneeX = hipX + 3; kneeY = 0; footX = hipX + 6; footY = 2 + far;
                }
                else if (bite && i == 2) footX += 2;
                Leg(c, hipX, hipY, kneeX, kneeY, footX, footY, far == 1 ? D : M);
            }
        }
        Legs(1);
        // The abdomen, round and glossy, with its marking; the head in front.
        c.Ellipse(ax, ay, 4.8f, 4f, Outline);
        c.Ellipse(hx, hy, 3.3f, 2.9f, Outline);
        c.Ball(ax, ay, 3.8f, 3f, L, M, D, -0.3f, -0.6f);
        if (look == 0)
        {
            // A red hourglass on the belly.
            c.Set((int)ax - 1, (int)ay + 2, Mk); c.Set((int)ax, (int)ay + 2, Mk); c.Set((int)ax + 1, (int)ay + 2, Mk);
        }
        else
        {
            // A pale band along the back.
            c.HLine((int)ax - 2, (int)ax + 1, (int)ay - 2, Mk);
        }
        c.Ball(hx, hy, 2.3f, 1.9f, L, M, D);
        Legs(0);
        // Eyes and fangs.
        c.Set((int)hx + 1, (int)hy - 1, E);
        c.Set((int)hx + 2, (int)hy, E);
        var fang = bite ? Hex(0xF2E6D2) : D;
        c.Set((int)hx + 2, (int)hy + 2, fang);
        if (bite) c.Set((int)hx + 3, (int)hy + 2, fang);
        return c;
    }

    /// <summary>
    /// The weaver: twice the size, hairy, black-violet with red bands down its back and a cluster of red
    /// eyes, high on long bristling legs. It walks; rears up with its front legs high to spit (glowing red
    /// then, drawn by the game); thrusts its head forward as the web flies; and hunches when hit.
    /// </summary>
    static Canvas MakeWeaver(int f)
    {
        var c = new Canvas(WeaverW, WeaverH);
        Color L = Hex(0x5E4870), M = Hex(0x3C2A4C), D = Hex(0x1E1428), Mk = Hex(0xC8343A), E = Hex(0xFF3A3A),
            hair = Hex(0x8A74A0), fangC = Hex(0xF2E6D2);
        const int ground = WeaverH - 1;
        bool rear = f == WeaverRear, spit = f == WeaverSpit, hurt = f == WeaverHurt;
        float bob = hurt ? 2 : f < 4 && f % 2 == 1 ? -0.5f : 0;
        float ax = rear ? 9 : 10, ay = (rear ? 12 : 10) + bob;     // the abdomen sinks back when it rears
        float hx = rear ? 21 : spit ? 23 : 21.5f, hy = (rear ? 8 : 12) + bob;
        (float Kx, float Ky, float Fx)[] legs = { (9, 2, 1.5f), (14, 0.5f, 8), (24, 0.5f, 27), (28, 2.5f, 33.5f) };
        void Legs(int far)
        {
            for (int i = 0; i < legs.Length; i++)
            {
                var (kx, ky, fx) = legs[i];
                bool setA = (i + far) % 2 == 0;
                float step = f < 4 ? MathF.Sin(f * MathF.PI / 2) * 2.4f * (setA ? 1 : -1) : 0;
                float hipX = hx - 2 + i * 1.3f, hipY = hy + 1;
                float footX = fx + step + (far == 1 ? (i < 2 ? 2 : -2) : 0), footY = ground;
                float kneeX = kx + step * 0.4f, kneeY = ky + bob * 0.5f + (far == 1 ? 1.5f : 0);
                if (hurt) { footX = hipX + (fx - hipX) * 0.6f; kneeX = hipX + (kx - hipX) * 0.7f; kneeY = ky + 4; }
                if (rear && i >= 2)
                {
                    // Front legs reared high over its head.
                    kneeX = hipX + (i == 3 ? 5 : 2) + far; kneeY = i == 3 ? 0 : 1; footX = hipX + (i == 3 ? 10 : 7) - far; footY = i == 3 ? 4 : 6;
                }
                else if (rear) footX -= 2;   // back legs braced wide
                if (spit && i >= 2) { kneeX += 2; footX += 2; }
                var col = far == 1 ? D : M;
                Leg(c, hipX, hipY, kneeX, kneeY, footX, footY, col, far == 1 ? 1 : 2);
                if (far == 0)
                {
                    // Bristles along the upper leg and at the knee.
                    c.Set((int)MathF.Round(kneeX), (int)MathF.Round(kneeY) - 1, hair);
                    c.Set((int)MathF.Round((kneeX + footX) / 2) + 1, (int)MathF.Round((kneeY + footY) / 2), hair);
                }
            }
        }
        Legs(1);
        // The great abdomen: banded in red, with bristles along the top.
        c.Ellipse(ax, ay, 8.5f, 6.5f, Outline);
        c.Ellipse(hx, hy, 5f, 4.2f, Outline);
        c.Ball(ax, ay, 7.5f, 5.5f, L, M, D, -0.3f, -0.6f);
        // A red band along its back, narrowing to the tail.
        c.HLine((int)ax - 4, (int)ax + 4, (int)ay - 4, Mk);
        c.HLine((int)ax - 5, (int)ax + 2, (int)ay - 3, Hex(0x8A2430));
        c.Set((int)ax + 5, (int)ay - 4, Hex(0x8A2430));
        for (int i = 0; i < 7; i++) c.Set((int)ax - 6 + i * 2, (int)(ay - 5.5f + Math.Abs(i - 3) * 0.5f), hair);
        // The head, with its eyes and fangs.
        c.Ball(hx, hy, 4f, 3.2f, L, M, D);
        foreach (var (ex, ey) in new[] { (2, -2), (3, -1), (1, -1), (3, 0), (1, -2) }) c.Set((int)hx + ex, (int)hy + ey, E);
        c.Set((int)hx + 3, (int)hy + 2, fangC);
        c.Set((int)hx + 2, (int)hy + 3, fangC);
        if (spit) for (int x = 0; x < 5; x++) c.Set((int)hx + 4 + x, (int)hy + 1 - x / 2, Hex(0xF0F0F8));   // the web leaving its mouth
        Legs(0);
        return c;
    }
}
