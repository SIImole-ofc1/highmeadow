using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What the home village's friends give at the end of their story: a prize ribbon, a pressed flower, a crock of
/// sourdough, a hunting knife, a small bell, the first page of a book and a notched sword.
/// </summary>
public static partial class Sprites
{
    static void BuildKeepsakes(Action<string, Canvas[]> add)
    {
        add("marens_ribbon", new[] { MakeRibbon() });
        add("pressed_flower", new[] { MakePressedFlower() });
        add("old_bertha", new[] { 0, 1, 2, 1 }.Select(MakeBertha).ToArray());
        add("hunters_knife", new[] { MakeHuntersKnife() });
        add("hand_bell", new[] { MakeHandBell() });
        add("first_page", new[] { MakeFirstPage() });
        add("wyns_sword", new[] { MakeWynsSword() });
        add("first_lens", new[] { MakeFirstLens() });
        add("half_a_tune", new[] { MakeHalfATune() });
    }

    /// <summary>A round lens in a brass ring on a hook, thick in the middle, with a star of light caught in it and a thumbprint at the edge.</summary>
    static Canvas MakeFirstLens()
    {
        var c = new Canvas(15, 19);
        c.Set(7, 0, GoldD); c.Set(6, 1, GoldD); c.Set(8, 1, GoldD); c.Set(7, 2, GoldM);
        c.Ellipse(7, 10.5f, 7.2f, 7.4f, GoldD);
        c.Ellipse(7, 10.3f, 6.6f, 6.8f, GoldM);
        Color deep = Hex(0x2C4A78), mid = Hex(0x5484B8), light = Hex(0x94C4E4), pale = Hex(0xE4F6FF);
        c.Ellipse(7, 10.5f, 5.4f, 5.6f, deep);
        c.Ellipse(7.4f, 10.9f, 4.6f, 4.8f, mid);
        c.Ellipse(8, 11.8f, 3.1f, 3.1f, light);
        c.Line(3, 9, 5, 6, pale);
        c.Set(4, 10, light);
        // The thumbprint, and the star.
        foreach (var (x, y) in new[] { (9, 6), (10, 7), (11, 8), (9, 8), (10, 9) }) c.Set(x, y, light.Mul(0.85f));
        c.Set(7, 12, Color.White);
        c.HLine(5, 9, 12, pale); c.VLine(7, 10, 14, pale); c.Set(7, 12, Color.White);
        c.Set(4, 4, GoldL); c.Set(5, 4, GoldL); c.Set(1, 8, GoldL); c.Set(1, 9, GoldL);
        return c;
    }

    /// <summary>A yellow page of music in a frame: the first lines in brown ink, small and upright, and the last ones in blue, leaning and in a hurry.</summary>
    static Canvas MakeHalfATune()
    {
        var c = new Canvas(16, 18);
        c.Rect(0, 0, 16, 18, WoodDark);
        c.Rect(1, 1, 14, 16, Hex(0x8A2E3A));
        c.HLine(1, 14, 1, Hex(0xC0525C));
        c.Rect(2, 2, 12, 14, Hex(0xF2E2BC));
        c.HLine(2, 13, 15, Hex(0xD8BE8C));
        c.Poly(Hex(0xD8BE8C), new Vector2(11, 2), new Vector2(14, 2), new Vector2(14, 5));
        Color line = Hex(0xC8AE84), old = Hex(0x5A3620), young = Hex(0x2A4AA0);
        for (int r = 0; r < 4; r++) c.HLine(3, 12, 4 + r * 3, line);
        foreach (var (x, y) in new[] { (4, 4), (6, 3), (8, 4), (4, 7), (6, 6), (8, 7), (9, 6) }) { c.Set(x, y, old); c.Set(x, y - 1, old.Mix(line, 0.45f)); }
        foreach (var (x, y) in new[] { (11, 6), (4, 10), (6, 9), (7, 9), (9, 10), (11, 9), (4, 13), (6, 12), (8, 13), (10, 11), (11, 12) }) { c.Set(x, y, young); c.Set(x + 1, y - 1, young.Mix(line, 0.45f)); }
        return c;
    }

    /// <summary>A rosette of pleated blue ribbon with a gold middle, and two tails cut in a V.</summary>
    static Canvas MakeRibbon()
    {
        var c = new Canvas(16, 20);
        Color deep = Hex(0x1E3A78), blue = Hex(0x3A68B8), light = Hex(0x74A4E4), pale = Hex(0xB8D8F8);
        // The tails.
        c.Poly(deep, new Vector2(5, 10), new Vector2(8, 10), new Vector2(7, 19), new Vector2(5, 17), new Vector2(3, 19));
        c.Poly(blue, new Vector2(8, 10), new Vector2(11, 10), new Vector2(13, 19), new Vector2(11, 17), new Vector2(9, 19));
        c.Line(9, 11, 10, 16, light);
        c.Line(6, 11, 5, 16, blue);
        // The pleats all round.
        for (int y = 0; y < 14; y++)
            for (int x = 0; x < 16; x++)
            {
                float dx = x - 7.5f, dy = y - 6.5f, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
                float edge = 6.2f + 0.6f * MathF.Cos(a * 12);
                if (d > edge) continue;
                bool fold = MathF.Cos(a * 12) > 0.1f;
                var col = fold ? (dy < -1 || dx < -3 ? light : blue) : deep;
                if (d > 5.2f && fold && dy < 0) col = pale;
                c.Set(x, y, col);
            }
        c.Ellipse(7.5f, 6.5f, 3.4f, 3.4f, GoldD);
        c.Ellipse(7.5f, 6.5f, 2.7f, 2.7f, GoldM);
        c.HLine(6, 8, 4, GoldL);
        // A 1 on it.
        c.VLine(8, 5, 8, Hex(0x7A4A12));
        c.Set(7, 6, Hex(0x7A4A12));
        return c;
    }

    /// <summary>A blue flower hanging its head, on cream paper between two panes in a wooden frame.</summary>
    static Canvas MakePressedFlower()
    {
        var c = new Canvas(14, 17);
        c.Rect(0, 0, 14, 17, WoodDark);
        c.Rect(1, 1, 12, 15, WoodLight);
        c.HLine(1, 12, 1, WoodHi);
        c.Rect(2, 2, 10, 13, Hex(0xF4EAD0));
        c.HLine(2, 11, 14, Hex(0xDCCBA4));
        Color stem = Hex(0x5C7A3A), leaf = Hex(0x7C9A4A);
        // The stem goes up, bends over, and the bell hangs from its end.
        c.VLine(5, 6, 13, stem);
        c.Set(6, 5, stem); c.Set(7, 4, stem); c.Set(8, 5, stem);
        c.Line(5, 11, 3, 9, leaf); c.Line(5, 12, 8, 10, leaf); c.Set(3, 8, leaf); c.Set(9, 10, leaf);
        Color b0 = Hex(0x2A4AA0), b1 = Hex(0x4C7CDC), b2 = Hex(0x9CC4FF);
        c.Rect(7, 6, 3, 2, b1);
        c.Rect(6, 8, 5, 2, b0);
        c.Set(7, 6, b2); c.Set(7, 7, b2); c.Set(6, 8, b1); c.Set(8, 8, b1); c.Set(10, 8, b1);
        c.Set(8, 10, GoldM);
        // The light on the glass.
        c.Line(3, 6, 6, 3, Hex(0xFFFDF4));
        return c;
    }

    /// <summary>A crock with a cloth over it, tied with string, and the dough pushing up under the cloth.</summary>
    static Canvas MakeBertha(int up)
    {
        var c = new Canvas(16, 19);
        Color clay = Hex(0xC8A070), clayL = Hex(0xE8CCA0), clayD = Hex(0x8E6840), band = Hex(0x4A6A9A);
        c.Ball(8, 13, 6.4f, 5.6f, clayL, clay, clayD);
        c.Rect(3, 17, 10, 1, clayD);
        c.HLine(2, 13, 12, band);
        c.HLine(3, 12, 14, band.Mul(0.8f));
        // The cloth, domed by what's under it.
        Color cloth = Hex(0xF4EEDF), shade = Hex(0xCFC2A8), check = Hex(0xC4483A);
        int top = 5 - up;
        c.Ellipse(8, 8 - up * 0.5f, 5.4f, 3.4f + up * 0.6f, cloth);
        c.Rect(3, 8, 11, 2, shade);
        for (int x = 3; x < 14; x += 3) c.VLine(x, top + 2, 9, check.Mix(cloth, 0.35f));
        c.HLine(4, 12, 7 - up / 2, check.Mix(cloth, 0.35f));
        c.HLine(3, 13, 9, Hex(0x8A6A3A));
        c.Set(13, 10, Hex(0x8A6A3A)); c.Set(14, 11, Hex(0x8A6A3A)); c.Set(12, 11, Hex(0x8A6A3A));
        // A bubble that got out.
        if (up == 2) { c.Set(5, 3, cloth); c.Set(11, 2, cloth); }
        return c;
    }

    /// <summary>A long knife over its sheath, on two pegs in a dark board.</summary>
    static Canvas MakeHuntersKnife()
    {
        var c = new Canvas(16, 15);
        c.Rect(0, 1, 16, 13, WoodDark);
        c.Rect(1, 2, 14, 11, Wood);
        c.HLine(1, 14, 2, WoodLight);
        c.HLine(2, 9, 6, Wood.Mul(0.86f)); c.HLine(6, 13, 10, Wood.Mul(0.86f));
        // The blade, clipped at its point.
        c.HLine(2, 9, 4, MetalLight);
        c.HLine(1, 9, 5, Metal);
        c.HLine(3, 9, 6, MetalDark);
        c.Rect(10, 3, 1, 5, GoldD);
        c.Rect(11, 4, 4, 2, Hex(0x6A3A1E)); c.HLine(11, 14, 4, Hex(0x9A5E34)); c.Set(12, 5, GoldM); c.Set(14, 5, GoldM);
        // The sheath under it.
        Color hide = Hex(0x7A4A2A), hideD = Hex(0x4E2C18);
        c.Poly(hide, new Vector2(2, 9), new Vector2(11, 9), new Vector2(11, 12), new Vector2(4, 12));
        c.HLine(4, 10, 11, hideD);
        for (int x = 4; x < 11; x += 2) c.Set(x, 9, Hex(0xD9B47A));
        c.Rect(11, 8, 2, 4, hideD);
        // The pegs.
        c.Set(4, 7, WoodHi); c.Set(9, 7, WoodHi);
        return c;
    }

    /// <summary>A small bronze bell on an iron bracket, with a cord to ring it by.</summary>
    static Canvas MakeHandBell()
    {
        var c = new Canvas(14, 19);
        Color iron = Hex(0x33343C), ironL = Hex(0x6A6C78);
        c.Rect(11, 0, 2, 9, iron);
        c.HLine(4, 11, 1, iron); c.HLine(4, 11, 0, ironL);
        c.Line(6, 4, 10, 7, iron);
        Color d = Hex(0x7A4A1A), m = Hex(0xC8882E), l = Hex(0xF2C862), h = Hex(0xFFF0B0);
        c.Rect(4, 2, 2, 2, d);
        c.Rect(3, 4, 4, 2, m);
        c.Rect(2, 6, 6, 3, m);
        c.Rect(1, 9, 8, 2, m);
        c.HLine(0, 9, 11, d);
        c.VLine(3, 5, 10, l); c.VLine(4, 5, 8, h);
        c.VLine(7, 6, 10, d); c.HLine(2, 7, 8, d.Mix(m, 0.5f));
        c.Rect(4, 12, 2, 2, d);
        c.VLine(5, 14, 17, Hex(0xB0402E)); c.Set(4, 18, Hex(0xB0402E)); c.Set(6, 18, Hex(0xB0402E));
        return c;
    }

    /// <summary>Old paper with a few brown lines on it, and two goats in the margin, in a gilt frame.</summary>
    static Canvas MakeFirstPage()
    {
        var c = new Canvas(16, 18);
        c.Rect(0, 0, 16, 18, GoldD);
        c.Rect(1, 1, 14, 16, GoldM);
        c.HLine(1, 14, 1, GoldL); c.VLine(1, 1, 16, GoldL);
        c.Rect(2, 2, 12, 14, Hex(0x3A2A1E));
        Color paper = Hex(0xEAD8AC), ink = Hex(0x6A4426);
        c.Rect(3, 3, 10, 12, paper);
        c.Set(3, 3, Hex(0x3A2A1E)); c.Set(12, 14, Hex(0x3A2A1E)); c.HLine(3, 12, 14, Hex(0xCDB680));
        // A big first letter in red, and three short lines.
        c.Rect(4, 4, 2, 3, Hex(0xA83A2A));
        c.HLine(7, 11, 4, ink); c.HLine(7, 10, 6, ink);
        c.HLine(4, 10, 8, ink);
        c.HLine(4, 7, 10, ink);
        // The goats.
        c.HLine(8, 9, 12, ink); c.Set(8, 13, ink); c.Set(10, 11, ink);
        c.HLine(5, 6, 12, ink); c.Set(6, 13, ink); c.Set(4, 11, ink);
        return c;
    }

    /// <summary>An old sword with a notched edge, hung slantwise from a nail by a green ribbon.</summary>
    static Canvas MakeWynsSword()
    {
        var c = new Canvas(16, 24);
        // Point down, a little askew.
        for (int i = 0; i < 15; i++)
        {
            int x = 9 - i / 5, y = 8 + i;
            c.Set(x, y, MetalLight);
            c.Set(x + 1, y, Metal);
            c.Set(x - 1, y, i % 4 == 1 ? Color.Transparent : MetalDark);
            if (i % 5 == 3) c.Set(x + 1, y, MetalDark);
        }
        c.Set(6, 23, MetalLight);
        // The guard and the grip, wound with leather.
        c.Line(5, 6, 14, 8, GoldD); c.Line(5, 7, 14, 9, Hex(0x7A5418));
        c.Set(5, 6, GoldM); c.Set(14, 8, GoldM);
        c.Rect(10, 2, 2, 5, Hex(0x5A3420)); c.Set(10, 3, Hex(0x8A5A38)); c.Set(11, 5, Hex(0x8A5A38));
        c.Rect(10, 0, 3, 2, GoldM); c.Set(12, 1, GoldD);
        // The ribbon it hangs by.
        Color g = Hex(0x3E8A4C), gl = Hex(0x74BC6C);
        c.Line(9, 6, 5, 10, g); c.Line(5, 10, 6, 15, g); c.Line(4, 10, 3, 14, gl); c.Set(9, 5, gl); c.Set(8, 6, gl);
        return c;
    }
}
