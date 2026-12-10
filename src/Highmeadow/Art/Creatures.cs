using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Farm animals, night slimes, and the travelling merchants' horse and wagon.</summary>
public static partial class Sprites
{
    /// <summary>[kind][0 grown, 1 baby]: two walking frames side by side, facing right.</summary>
    public static Sprite[][] Animal = null!;
    public static readonly Point[][] AnimalSize =
    {
        new[] { new Point(16, 16), new Point(10, 10) }, // chicken, chick
        new[] { new Point(24, 20), new Point(18, 15) }, // sheep, lamb
        new[] { new Point(30, 22), new Point(20, 17) }, // cow, calf
    };

    public static Sprite Slime = null!;   // 3 frames of 16x14
    public static Sprite Horse = null!;   // 2 frames of 32x26, facing right
    public static Sprite Wagon = null!;   // 2 frames of 52x44, facing right
    public const int SlimeW = 16, SlimeH = 14, HorseW = 32, HorseH = 26, WagonW = 52, WagonH = 44;

    static void BuildCreatures()
    {
        Animal = new Sprite[3][];
        for (int k = 0; k < 3; k++)
        {
            Animal[k] = new Sprite[2];
            for (int baby = 0; baby < 2; baby++)
            {
                var size = AnimalSize[k][baby];
                var sheet = new Canvas(size.X * 2, size.Y);
                for (int f = 0; f < 2; f++)
                {
                    var c = k switch
                    {
                        0 => MakeChicken(baby == 1, f),
                        1 => MakeSheep(baby == 1, f),
                        _ => MakeCow(baby == 1, f),
                    };
                    c.Outline(Outline);
                    sheet.Blit(c, f * size.X, 0);
                }
                Animal[k][baby] = Bake(sheet, $"animal{k}{baby}");
            }
        }

        var slime = new Canvas(SlimeW * 3, SlimeH);
        for (int f = 0; f < 3; f++)
        {
            var c = MakeSlime(f);
            c.Outline(Hex(0x120A1C));
            slime.Blit(c, f * SlimeW, 0);
        }
        Slime = Bake(slime, "slime");

        var horse = new Canvas(HorseW * 2, HorseH);
        for (int f = 0; f < 2; f++)
        {
            var c = MakeHorse(f);
            c.Outline(Outline);
            horse.Blit(c, f * HorseW, 0);
        }
        Horse = Bake(horse, "horse");

        var wagon = new Canvas(WagonW * 2, WagonH);
        for (int f = 0; f < 2; f++)
        {
            var c = MakeWagon(f);
            c.Outline(Outline);
            wagon.Blit(c, f * WagonW, 0);
        }
        Wagon = Bake(wagon, "wagon");
        BuildWildlife();
    }

    static void Legs(Canvas c, int y0, int y1, int[] xs, int frame, Color col)
    {
        for (int i = 0; i < xs.Length; i++)
        {
            int lift = (i + frame) % 2 == 0 ? 0 : 1;
            c.Rect(xs[i], y0, 2, y1 - y0 - lift, col);
        }
    }

    static Canvas MakeChicken(bool baby, int f)
    {
        if (baby)
        {
            var b = new Canvas(10, 10);
            b.Ball(4.5f, 6, 3.8f, 3.2f, Hex(0xFFF3A0), Hex(0xF2D84E), Hex(0xC9A42E));
            b.Ball(6.5f, 3.5f, 2.3f, 2.3f, Hex(0xFFF3A0), Hex(0xF2D84E), Hex(0xC9A42E));
            b.Set(7, 3, Hex(0x2A1E22));
            b.Set(9, 4, Hex(0xE0782A));
            b.Set(3, 9 - f, Hex(0xE0782A));
            b.Set(6, 9 - (1 - f), Hex(0xE0782A));
            return b;
        }
        var c = new Canvas(16, 16);
        Legs(c, 12, 16, new[] { 6, 9 }, f, Hex(0xE0A03A));
        c.Ball(7, 9, 5.5f, 4, Hex(0xFFFFFF), Hex(0xEDE6DA), Hex(0xBFB4A4));
        c.Poly(Hex(0xD6CDBC), new Vector2(1, 5), new Vector2(4, 8), new Vector2(2, 10)); // tail
        c.Ball(11, 5, 2.8f, 3, Hex(0xFFFFFF), Hex(0xEDE6DA), Hex(0xBFB4A4));
        c.Rect(10, 1, 3, 2, Hex(0xD9432F)); // comb
        c.Set(12, 4, Hex(0x2A1E22));
        c.Rect(14, 5, 2, 1, Hex(0xE8A03A));
        c.Set(13, 7, Hex(0xD9432F));
        c.Line(5, 9, 9, 10, Hex(0xD6CDBC)); // wing
        return c;
    }

    static Canvas MakeSheep(bool baby, int f)
    {
        var size = AnimalSize[1][baby ? 1 : 0];
        var c = new Canvas(size.X, size.Y);
        float s = baby ? 0.72f : 1f;
        int legTop = (int)(13 * s) + 1, bottom = size.Y;
        Legs(c, legTop, bottom, new[] { (int)(5 * s), (int)(9 * s), (int)(14 * s), (int)(17 * s) }, f, Hex(0x3A302A));
        Color w1 = Hex(0xFFFFFF), w2 = Hex(0xEAE4DA), w3 = Hex(0xBFB6A8);
        foreach (var (x, y) in new[] { (5f, 9f), (10f, 7f), (15f, 8f), (8f, 11f), (13f, 11f), (17f, 10f) })
            c.Ball(x * s + 1, y * s + 1, 4 * s, 3.6f * s, w1, w2, w3);
        c.Ball(20 * s + 1, 7 * s + 1, 2.8f * s, 3.2f * s, Hex(0x5E5048), Hex(0x4A3E38), Hex(0x2E2622));
        c.Set((int)(21 * s) + 1, (int)(6 * s) + 1, Hex(0xFFFFFF));
        c.Ball(18 * s + 1, 4 * s + 1, 1.6f * s, 1.2f * s, w1, w2, w3);
        return c;
    }

    static Canvas MakeCow(bool baby, int f)
    {
        var size = AnimalSize[2][baby ? 1 : 0];
        var c = new Canvas(size.X, size.Y);
        float s = baby ? 0.68f : 1f;
        int legTop = (int)(14 * s) + 1, bottom = size.Y;
        Legs(c, legTop, bottom, new[] { (int)(4 * s), (int)(8 * s), (int)(17 * s), (int)(21 * s) }, f, Hex(0xD6CDBC));
        c.Ball(13 * s + 1, 11 * s, 11 * s, 5.5f * s, Hex(0xFFFFFF), Hex(0xEDE6DA), Hex(0xBFB4A4));
        // Brown patches.
        c.Ball(9 * s + 1, 9 * s, 3.5f * s, 2.8f * s, Hex(0x7A5440), Hex(0x5E3E2E), Hex(0x3E2820));
        c.Ball(17 * s + 1, 12 * s, 3 * s, 2.5f * s, Hex(0x7A5440), Hex(0x5E3E2E), Hex(0x3E2820));
        // Head with horns and a pink nose.
        c.Ball(25 * s + 1, 8 * s, 3.8f * s, 4 * s, Hex(0xFFFFFF), Hex(0xEDE6DA), Hex(0xBFB4A4));
        c.Rect((int)(26 * s), (int)(10 * s), Math.Max(2, (int)(4 * s)), Math.Max(2, (int)(3 * s)), Hex(0xE8A0A0));
        c.Set((int)(25 * s) + 1, (int)(7 * s), Hex(0x2A1E22));
        if (!baby)
        {
            c.Line(23, 4, 22, 2, Hex(0xE8DAC4));
            c.Line(27, 4, 28, 2, Hex(0xE8DAC4));
            c.Rect(12, 16, 4, 2, Hex(0xE8A0A0));
        }
        c.Line(1, (int)(9 * s), 2, (int)(14 * s), Hex(0x3E2820)); // tail
        return c;
    }

    static Canvas MakeSlime(int f)
    {
        var c = new Canvas(SlimeW, SlimeH);
        float squash = f switch { 0 => 1f, 1 => 0.8f, _ => 1.12f };
        float ry = 5.5f * squash, rx = 7 / MathF.Sqrt(squash);
        float cy = SlimeH - ry - 0.5f;
        c.Ball(8, cy, rx, ry, Hex(0x8A5AC8), Hex(0x5A3492), Hex(0x2E1A4E));
        c.Set(5, (int)(cy - ry * 0.5f), Hex(0xD8C0FF));
        c.Set(6, (int)(cy - ry * 0.6f), Hex(0xB898E8));
        // Glowing eyes.
        int ey = (int)cy - 1;
        c.Rect(5, ey, 2, 2, Hex(0xFFE070));
        c.Rect(10, ey, 2, 2, Hex(0xFFE070));
        c.Set(5, ey, Hex(0xFFFFFF));
        c.Set(10, ey, Hex(0xFFFFFF));
        return c;
    }

    static Canvas MakeHorse(int f)
    {
        var c = new Canvas(HorseW, HorseH);
        Color l = Hex(0xA8703F), m = Hex(0x8A5530), d = Hex(0x5E3620), mane = Hex(0x2E1E14);
        int[] legX = { 5, 9, 19, 23 };
        for (int i = 0; i < 4; i++)
        {
            int lift = (i + f) % 2 == 0 ? 0 : 2;
            c.Rect(legX[i], 15, 2, 10 - lift, i % 2 == 0 ? m : d);
            c.Rect(legX[i], 25 - lift, 2, 1, mane);
        }
        c.Ball(14, 12, 10.5f, 5, l, m, d);
        // Neck and head.
        c.Poly(m, new Vector2(20, 11), new Vector2(25, 3), new Vector2(29, 4), new Vector2(26, 13));
        c.Ball(28, 5, 3.6f, 2.4f, l, m, d);
        c.Set(28, 4, mane);
        c.Line(21, 9, 25, 2, mane, 2); // mane
        c.Line(2, 9, 0, 17, mane, 2);  // tail
        // Harness.
        c.Line(14, 7, 14, 16, Hex(0x3A2418));
        c.Rect(13, 8, 3, 2, GoldM);
        return c;
    }

    static Canvas MakeWagon(int f)
    {
        var c = new Canvas(WagonW, WagonH);
        // A painted house on wheels with a curved roof.
        Color body = Hex(0x3E6A55), bodyLight = Hex(0x5A8A70), bodyDark = Hex(0x2A4A3C), trim = Hex(0xE8B04E);
        c.Rect(4, 12, 40, 22, body);
        for (int x = 4; x < 44; x += 4) c.VLine(x, 13, 33, bodyDark);
        c.HLine(4, 43, 12, trim);
        c.HLine(4, 43, 33, trim);
        // Roof.
        for (int x = 1; x < 47; x++)
        {
            float t = (x - 24f) / 23f;
            int top = (int)MathF.Round(4 + t * t * 7);
            for (int y = top; y < 13; y++) c.Set(x, y, y == top ? bodyLight : y < top + 2 ? Hex(0xB5452F) : Hex(0x8A3D31));
        }
        // Chimney pipe and a window with a curtain.
        c.Rect(34, 0, 3, 6, MetalDark);
        c.Rect(10, 17, 10, 8, Hex(0x5E3A20));
        c.Rect(11, 18, 8, 6, Hex(0xFFD98A));
        c.Rect(11, 18, 3, 6, Hex(0xD9435E));
        // Back door and steps.
        c.Rect(30, 16, 9, 17, Hex(0x5E3A20));
        c.Rect(31, 17, 7, 16, Hex(0x8A5A33));
        c.Set(36, 25, GoldM);
        // Lantern hanging at the front.
        c.Line(45, 13, 47, 15, MetalDark);
        c.Rect(46, 15, 3, 4, Hex(0xFFE7A0));
        // Shafts to the horse.
        c.Line(44, 30, 51, 28, WoodDark);
        // Wheels, the spokes turn between frames.
        foreach (int wx in new[] { 12, 36 })
        {
            c.Ellipse(wx, 36, 7, 7, WoodDark);
            c.Ellipse(wx, 36, 5.5f, 5.5f, Hex(0x3A2418));
            for (int k = 0; k < 4; k++)
            {
                float a = k * MathF.PI / 4 + f * MathF.PI / 8;
                c.Line(wx, 36, (int)MathF.Round(wx + MathF.Cos(a) * 5), (int)MathF.Round(36 + MathF.Sin(a) * 5), Wood);
                c.Line(wx, 36, (int)MathF.Round(wx - MathF.Cos(a) * 5), (int)MathF.Round(36 - MathF.Sin(a) * 5), Wood);
            }
            c.Rect(wx - 1, 35, 2, 2, GoldM);
        }
        return c;
    }
}
