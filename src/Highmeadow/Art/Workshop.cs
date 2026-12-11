using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Things the workbench makes once their plans are learned on the level-up tree: a scarecrow, a
/// rain barrel, a rocking chair, a cuckoo clock and a bee house.
/// </summary>
public static partial class Sprites
{
    static readonly Color StrawL = Hex(0xF2D98A), StrawM = Hex(0xD9B45C), StrawD = Hex(0xA8823A);
    static readonly Color Burlap = Hex(0xC9A97A), BurlapDark = Hex(0x9C7E55);
    static readonly Color HoneyL = Hex(0xFFD56A), HoneyM = Hex(0xE8A630), HoneyD = Hex(0xA8681E);

    /// <summary>How many frames the bee house has: four of bees buzzing, then the same four with honey ready.</summary>
    public const int BeeFrames = 4;

    static void BuildWorkshop(Action<string, Canvas[]> add)
    {
        add("scarecrow", new[] { MakeScarecrow() });
        add("rain_barrel", new[] { MakeRainBarrel() });
        add("rocking_chair", new[] { MakeRockingChair() });
        add("cuckoo_clock", new[] { 0, 1, 2, 1 }.Select(MakeCuckooClock).ToArray());
        add("bee_house", Enumerable.Range(0, BeeFrames * 2).Select(f => MakeBeeHouse(f % BeeFrames, f >= BeeFrames)).ToArray());
    }

    /// <summary>A post in a plaid shirt with straw hands, a sacking head and a wide straw hat.</summary>
    static Canvas MakeScarecrow()
    {
        var c = new Canvas(16, 28);
        // The post and the cross-bar.
        c.Rect(7, 12, 2, 16, Wood);
        c.VLine(7, 12, 27, WoodLight);
        c.HLine(1, 14, 13, WoodDark);
        // The shirt, red plaid.
        Color shirt = Hex(0xB5452F), shirtDark = Hex(0x7E2A22), check = Hex(0xE07A5A);
        c.Rect(4, 12, 8, 8, shirt);
        c.Rect(2, 12, 2, 3, shirt);
        c.Rect(12, 12, 2, 3, shirt);
        for (int y = 13; y < 20; y += 2) c.HLine(4, 11, y, shirtDark);
        for (int x = 5; x < 12; x += 3) c.VLine(x, 12, 19, check);
        c.HLine(4, 11, 20, shirtDark);
        // Straw hands, and straw poking out at the hem.
        c.Set(1, 13, StrawM); c.Set(0, 14, StrawL); c.Set(1, 15, StrawD);
        c.Set(14, 13, StrawM); c.Set(15, 14, StrawL); c.Set(14, 15, StrawD);
        c.Set(5, 21, StrawM); c.Set(8, 21, StrawL); c.Set(10, 21, StrawD);
        // The head: a sack with a stitched smile.
        c.Ball(8, 8.5f, 3.6f, 3.4f, Burlap, Burlap, BurlapDark);
        c.Set(6, 8, Hex(0x2A1E22));
        c.Set(9, 8, Hex(0x2A1E22));
        c.HLine(6, 9, 10, BurlapDark);
        c.Set(6, 11, StrawM); c.Set(9, 12, StrawL);
        // The hat.
        c.HLine(2, 13, 5, StrawD);
        c.HLine(3, 12, 4, StrawM);
        c.Rect(5, 1, 6, 3, StrawM);
        c.HLine(5, 10, 1, StrawL);
        c.HLine(5, 10, 3, Hex(0x5C8F3E));
        return c;
    }

    /// <summary>A hooped wooden barrel brimming with rain water, with a tap at the front.</summary>
    static Canvas MakeRainBarrel()
    {
        var c = new Canvas(16, 18);
        c.Rect(2, 4, 12, 13, Wood);
        for (int x = 4; x < 14; x += 3) c.VLine(x, 5, 16, WoodDark);
        c.VLine(2, 4, 16, WoodLight);
        c.VLine(3, 4, 16, WoodHi);
        c.VLine(13, 4, 16, WoodDark);
        // Hoops.
        c.HLine(2, 13, 6, MetalDark);
        c.HLine(2, 13, 13, MetalDark);
        c.Set(3, 6, Metal); c.Set(3, 13, Metal);
        // The open top, full of water.
        c.Ellipse(8, 4, 6, 2.2f, WoodDark);
        c.Ellipse(8, 4, 4.8f, 1.4f, Hex(0x4B90C2));
        c.HLine(6, 9, 3, Hex(0x9FD0F0));
        // The tap.
        c.Rect(7, 10, 3, 1, MetalDark);
        c.Set(9, 11, MetalDark);
        c.Set(9, 12, Hex(0x9FD0F0));
        c.HLine(2, 13, 17, WoodDark);
        return c;
    }

    /// <summary>A rocking chair seen from the front, with a green cushion and curved rockers.</summary>
    static Canvas MakeRockingChair()
    {
        var c = new Canvas(16, 22);
        // The back: two posts and slats.
        c.Rect(3, 1, 2, 13, Wood);
        c.Rect(11, 1, 2, 13, Wood);
        c.VLine(3, 1, 13, WoodLight);
        c.VLine(11, 1, 13, WoodLight);
        c.HLine(3, 12, 1, WoodHi);
        for (int x = 6; x <= 9; x += 3) c.Rect(x, 2, 1, 8, WoodLight);
        c.HLine(4, 11, 5, WoodDark);
        // Arms.
        c.HLine(1, 4, 9, WoodLight);
        c.HLine(11, 14, 9, WoodLight);
        c.VLine(1, 9, 14, Wood);
        c.VLine(14, 9, 14, Wood);
        // The seat and cushion.
        c.Rect(3, 11, 10, 3, Hex(0x5C8F3E));
        c.HLine(3, 12, 11, Hex(0x7DB35A));
        c.HLine(2, 13, 14, WoodDark);
        // Legs and the rockers.
        c.VLine(3, 15, 18, Wood);
        c.VLine(12, 15, 18, Wood);
        c.HLine(1, 14, 19, WoodLight);
        c.Set(0, 18, WoodLight);
        c.Set(15, 18, WoodLight);
        c.HLine(2, 13, 20, WoodDark);
        return c;
    }

    /// <summary>
    /// A cuckoo clock on its stand: a little carved house with a pitched roof, a round face, the
    /// bird's door and pine-cone weights, and a pendulum swinging (frame 0 left, 1 middle, 2 right).
    /// </summary>
    static Canvas MakeCuckooClock(int frame)
    {
        var c = new Canvas(16, 30);
        // The stand.
        c.Rect(7, 18, 2, 11, WoodDark);
        c.HLine(4, 11, 29, WoodDark);
        c.HLine(5, 10, 28, Wood);
        // The pendulum, behind the weights.
        int swing = frame - 1;
        c.Line(8, 15, 8 + swing * 2, 22, Hex(0xB07A1E));
        c.Ellipse(8 + swing * 2, 23, 1.6f, 1.6f, GoldM);
        // Weights on chains.
        c.VLine(5, 15, 19, MetalDark);
        c.VLine(11, 15, 17, MetalDark);
        c.Rect(4, 20, 3, 4, WoodDark);
        c.Rect(10, 18, 3, 4, WoodDark);
        c.Set(5, 20, Wood); c.Set(11, 18, Wood);
        // The house.
        c.Rect(3, 6, 10, 10, Wood);
        c.VLine(3, 6, 15, WoodLight);
        c.VLine(12, 6, 15, WoodDark);
        c.HLine(3, 12, 15, WoodDark);
        // The roof, with carved leaves on top.
        for (int i = 0; i < 6; i++) c.HLine(7 - i, 8 + i, 1 + i, i % 2 == 0 ? WoodDark : Wood);
        c.Set(7, 0, Hex(0x5C8F3E)); c.Set(8, 0, Hex(0x5C8F3E));
        // The bird's door, and the face.
        c.Rect(7, 7, 2, 2, WoodDark);
        c.Set(7, 7, Hex(0x3A2416));
        c.Ellipse(8, 12, 2.8f, 2.6f, Hex(0xF2ECE2));
        c.VLine(8, 10, 12, Hex(0x2A1E22));
        c.HLine(8, 9, 12, Hex(0x2A1E22));
        return c;
    }

    /// <summary>A white bee box on legs under a little roof, bees about it; with honey ready, a jar on top.</summary>
    static Canvas MakeBeeHouse(int frame, bool honey)
    {
        var c = new Canvas(16, 24);
        Color white = Hex(0xEDE6D6), shade = Hex(0xC9BFA8), roof = Hex(0x7E4A30);
        // Legs.
        c.VLine(4, 18, 23, WoodDark);
        c.VLine(11, 18, 23, WoodDark);
        // The box, in two layers, with the entrance slit at the bottom.
        c.Rect(2, 9, 12, 10, white);
        c.VLine(13, 9, 18, shade);
        c.HLine(2, 13, 13, shade);
        c.HLine(2, 13, 18, shade);
        c.HLine(5, 10, 17, Hex(0x2A1E22));
        // The roof.
        c.HLine(1, 14, 8, roof);
        c.HLine(2, 13, 7, roof);
        c.HLine(3, 12, 6, Hex(0x9A5E3E));
        if (honey)
        {
            // A jar of honey waiting on the roof.
            c.Rect(6, 1, 4, 5, HoneyM);
            c.VLine(6, 2, 5, HoneyL);
            c.HLine(6, 9, 1, Hex(0xF2ECE2));
            c.Set(9, 5, HoneyD);
        }
        // The bees: a few yellow and black specks circling.
        for (int b = 0; b < 3; b++)
        {
            float a = frame * MathF.PI / 2 + b * 2.1f;
            int bx = (int)MathF.Round(8 + MathF.Cos(a) * (6 - b)), by = (int)MathF.Round(13 + MathF.Sin(a) * 3 - b * 2);
            if (bx < 0 || bx > 14 || by < 0) continue;
            c.Set(bx, by, Hex(0xF2C14E));
            c.Set(bx + 1, by, Hex(0x2A1E22));
        }
        return c;
    }

    /// <summary>A jar of honey with a cloth lid tied on.</summary>
    static void PaintHoneyIcon(Canvas c)
    {
        c.Rect(4, 5, 8, 9, HoneyM);
        c.VLine(4, 6, 13, HoneyL);
        c.VLine(5, 6, 12, HoneyL);
        c.VLine(11, 6, 13, HoneyD);
        c.HLine(4, 11, 14, HoneyD);
        c.Rect(3, 3, 10, 2, Hex(0xE8DCC0));
        c.HLine(3, 12, 5, Hex(0xB5452F));
        c.Set(8, 2, Hex(0xE8DCC0));
        c.Rect(6, 8, 4, 3, Hex(0xF2ECE2));
        c.Set(7, 9, HoneyD);
        c.Set(8, 9, HoneyD);
    }
}
