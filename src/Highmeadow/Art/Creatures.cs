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
    /// <summary>[kind][coat][baby]: coat 0 is the plain one; hens come brown or black, sheep black or fawn, cows brown or red.</summary>
    public static Sprite[][][] AnimalCoats = null!;
    public const int Coats = 3;
    public static readonly Point[][] AnimalSize =
    {
        new[] { new Point(16, 16), new Point(10, 10) }, // chicken, chick
        new[] { new Point(24, 20), new Point(18, 15) }, // sheep, lamb
        new[] { new Point(30, 22), new Point(20, 17) }, // cow, calf
    };

    public static Sprite Slime = null!;   // 3 frames of 16x14
    public static Sprite Horse = null!;        // HorseFrames frames of 36x28, facing right
    public static Sprite Wagon = null!;        // the wagon without its wheels, 60x44, facing right
    public static Sprite WagonWheel = null!;   // 4 frames of 17x17: the spokes a sixteenth of a turn apart
    public static Sprite WagonLantern = null!; // 5x8, hung from the front of the roof
    public const int SlimeW = 16, SlimeH = 14, HorseW = 36, HorseH = 28, WagonW = 60, WagonH = 44, WheelSize = 17, WheelR = 7;
    /// <summary>Horse frames: 0-7 walking (a four-beat walk), then standing, swishing the tail, grazing (two), and tossing the head.</summary>
    public const int HorseWalkFrames = 8, HorseStand = 8, HorseSwish = 9, HorseGrazeA = 10, HorseGrazeB = 11, HorseToss = 12, HorseFrames = 13;
    /// <summary>Where things are on the wagon picture: the wheel hubs, the lantern hook, the driver's seat, the chimney top.</summary>
    public static readonly Point[] WagonWheels = { new(13, 36), new(37, 36) };
    public static readonly Point WagonHook = new(57, 13), WagonSeat = new(50, 27), WagonPipe = new(35, 0);

    static Dictionary<Color, Color> CoatColours(int kind, int coat)
    {
        Color[] white = { Hex(0xFFFFFF), Hex(0xEDE6DA), Hex(0xBFB4A4), Hex(0xEAE4DA), Hex(0xBFB6A8), Hex(0xD6CDBC) };
        Color[] to = (kind, coat) switch
        {
            (0, 1) => new[] { Hex(0xD8A46A), Hex(0xB87A44), Hex(0x8A5430), Hex(0xB87A44), Hex(0x8A5430), Hex(0x9A6438) },
            (0, _) => new[] { Hex(0x6A6A78), Hex(0x4A4A56), Hex(0x2E2E38), Hex(0x4A4A56), Hex(0x2E2E38), Hex(0x3A3A46) },
            (1, 1) => new[] { Hex(0x6A6268), Hex(0x5A5258), Hex(0x3A3438), Hex(0x5A5258), Hex(0x3A3438), Hex(0x4A4248) },
            (1, _) => new[] { Hex(0xF6E8CA), Hex(0xE2CCA2), Hex(0xB89E74), Hex(0xE2CCA2), Hex(0xB89E74), Hex(0xCCB48A) },
            (_, 1) => new[] { Hex(0xD8985A), Hex(0xB8763C), Hex(0x8A5428), Hex(0xB8763C), Hex(0x8A5428), Hex(0xA06838) },
            _ => new[] { Hex(0xE8844A), Hex(0xC8622E), Hex(0x94421E), Hex(0xC8622E), Hex(0x94421E), Hex(0xB05A2E) },
        };
        var map = new Dictionary<Color, Color>();
        for (int i = 0; i < white.Length; i++) map.TryAdd(white[i], to[i]);
        // A brown cow's patches go darker still.
        if (kind == 2) { map[Hex(0x7A5440)] = Hex(0x4E3424); map[Hex(0x5E3E2E)] = Hex(0x3A2618); map[Hex(0x3E2820)] = Hex(0x241810); }
        return map;
    }

    static void BuildCreatures()
    {
        Animal = new Sprite[3][];
        AnimalCoats = new Sprite[3][][];
        for (int k = 0; k < 3; k++)
        {
            Animal[k] = new Sprite[2];
            AnimalCoats[k] = new Sprite[Coats][];
            for (int coat = 0; coat < Coats; coat++) AnimalCoats[k][coat] = new Sprite[2];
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
                AnimalCoats[k][0][baby] = Animal[k][baby];
                for (int coat = 1; coat < Coats; coat++)
                {
                    var map = CoatColours(k, coat);
                    var dyed = new Canvas(sheet.W, sheet.H);
                    dyed.Blit(sheet, 0, 0);
                    dyed.ForEach((_, _, col) => map.TryGetValue(col, out var to) ? to : col);
                    AnimalCoats[k][coat][baby] = Bake(dyed, $"animal{k}{baby}c{coat}");
                }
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

        var horse = new Canvas(HorseW * HorseFrames, HorseH);
        for (int f = 0; f < HorseFrames; f++)
        {
            var c = MakeHorse(f);
            c.Outline(Outline);
            horse.Blit(c, f * HorseW, 0);
        }
        Horse = Bake(horse, "horse");

        var wagon = Canvas.WithRoom(3, MakeWagon);
        wagon.Outline(Outline);
        Wagon = Bake(wagon, "wagon");

        var wheels = new Canvas(WheelSize * 4, WheelSize);
        for (int f = 0; f < 4; f++)
        {
            var c = MakeWheel(f);
            c.Outline(Outline);
            wheels.Blit(c, f * WheelSize, 0);
        }
        WagonWheel = Bake(wheels, "wagon_wheel");

        var lantern = new Canvas(5, 8);
        lantern.Rect(2, 0, 1, 1, MetalDark);
        lantern.Rect(1, 1, 3, 1, MetalDark);
        lantern.Rect(1, 2, 3, 4, Hex(0xFFE7A0));
        lantern.Set(2, 3, Hex(0xFFFFFF));
        lantern.Rect(1, 6, 3, 1, MetalDark);
        lantern.Outline(Outline);
        WagonLantern = Bake(lantern, "wagon_lantern");
        BuildWildlife();
        BuildMonsters();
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

    /// <summary>
    /// One frame of the merchant's horse. The walk is four-beat, each hoof a quarter of a stride after
    /// the last (back left, front left, back right, front right): a hoof swings forward lifted, then
    /// slides back under the horse while it carries the weight. The head nods twice a stride.
    /// </summary>
    static Canvas MakeHorse(int f)
    {
        var c = new Canvas(HorseW, HorseH);
        Color l = Hex(0xA8703F), m = Hex(0x8A5530), d = Hex(0x5E3620), far = Hex(0x4A2A18), mane = Hex(0x2E1E14);
        Color hoof = Hex(0x2A1A12), sock = Hex(0xEDE3D0), blanket = Hex(0xB5452F), blanketDark = Hex(0x8A3D31);
        bool walking = f < HorseWalkFrames;
        float phase = walking ? f * MathF.Tau / HorseWalkFrames : 0;
        int bodyDrop = walking && (f % 4 == 1 || f % 4 == 2) ? 1 : 0; // the back dips as the weight shifts
        int nod = walking ? (f % 4 == 2 ? 1 : 0) : 0;
        const int ground = 26;

        // Legs: hip x, which beat of the stride, near side (light) or far side (dark), front or back.
        (int x, float beat, bool near, bool front)[] legs =
        {
            (7, MathF.PI, false, false),            // back right (far side)
            (21, MathF.PI * 1.5f, false, true),     // front right (far side)
            (10, 0, true, false),                   // back left (near side)
            (24, MathF.PI * 0.5f, true, true),      // front left (near side)
        };
        void Leg((int x, float beat, bool near, bool front) leg)
        {
            float a = phase + leg.beat;
            float swing = MathF.Max(0, MathF.Sin(a));          // off the ground for half the stride
            int dx = walking ? (int)MathF.Round(-MathF.Cos(a) * 2) : 0;
            int lift = walking ? (int)MathF.Round(swing * 2) : 0;
            int hipY = 16 + bodyDrop, kneeY = 21 - lift / 2;
            int kneeX = leg.x + dx / 2 + (lift > 0 ? (leg.front ? 1 : -1) : 0); // a lifted leg folds at the knee
            var col = leg.near ? m : far;
            c.Line(leg.x, hipY, kneeX, kneeY, col, 2);
            c.Line(kneeX, kneeY, leg.x + dx, ground - 2 - lift, col, 2);
            int hx = leg.x + dx;
            if (leg.near && !leg.front) { c.Rect(hx, ground - 3 - lift, 2, 2, sock); }
            c.Rect(hx, ground - 1 - lift, 2, 1, hoof);
        }
        Leg(legs[0]);
        Leg(legs[1]);

        // Tail, behind the body: hanging, or flicked out to the side.
        bool swish = f == HorseSwish || (walking && f % 4 == 3);
        if (swish)
        {
            c.Line(5, 9 + bodyDrop, 1, 12, mane, 2);
            c.Line(1, 12, 1, 18, mane, 2);
        }
        else
        {
            c.Line(5, 9 + bodyDrop, 2, 13, mane, 2);
            c.Line(2, 13, 3, 20, mane, 2);
        }

        // Body, with a red saddle blanket like the wagon's roof.
        c.Ball(15, 12 + bodyDrop, 10.5f, 5.2f, l, m, d);
        c.Rect(11, 7 + bodyDrop, 7, 6, blanket);
        c.HLine(11, 17, 12 + bodyDrop, blanketDark);
        c.HLine(11, 17, 7 + bodyDrop, Hex(0xE8B04E));

        Leg(legs[2]);
        Leg(legs[3]);

        // Neck and head: up and nodding, down in the grass, or tossed up.
        bool graze = f is HorseGrazeA or HorseGrazeB;
        bool toss = f == HorseToss;
        if (graze)
        {
            int chew = f == HorseGrazeB ? 1 : 0;
            c.Poly(m, new Vector2(20, 9 + bodyDrop), new Vector2(25, 10), new Vector2(31, 20), new Vector2(27, 22), new Vector2(21, 15));
            c.Ball(30, 22 + chew, 3.6f, 2.4f, l, m, d);
            c.Set(32, 23 + chew, d);
            c.Set(29, 21 + chew, mane);                               // eye
            c.Line(22, 9, 27, 13, mane, 2);                           // mane
            c.Set(27, 19 + chew, d);                                  // ear
            c.Rect(31, 24, 2, 1, Hex(0x4E8A3C));                      // a mouthful of grass
        }
        else
        {
            int up = toss ? -2 : nod;
            c.Poly(m, new Vector2(19, 11 + bodyDrop), new Vector2(25, 3 + up), new Vector2(30, 4 + up), new Vector2(26, 14 + bodyDrop));
            c.Ball(30, 6 + up, 4f, 2.6f, l, m, d);
            c.Rect(32, 7 + up, 2, 2, d);                              // muzzle
            c.Set(33, 7 + up, hoof);                                  // nostril
            c.Set(29, 5 + up, mane);                                  // eye
            c.Set(30, 4 + up, sock);                                  // blaze
            c.Set(31, 5 + up, sock);
            c.Line(27, 3 + up, 27, 1 + up, d);                        // ear
            c.Line(21, 9 + bodyDrop, 26, 2 + up, mane, 2);            // mane
            // Collar and reins.
            c.Line(22, 7 + up / 2 + bodyDrop, 24, 13 + bodyDrop, Hex(0x3A2418), 2);
            c.Set(23, 10 + bodyDrop, GoldM);
        }
        // Belly band and the traces back to the wagon.
        c.VLine(14, 13 + bodyDrop, 17 + bodyDrop, Hex(0x3A2418));
        c.Set(14, 15 + bodyDrop, GoldM);
        return c;
    }

    /// <summary>The painted wagon without its wheels, which are drawn on top so they can turn.</summary>
    static Canvas MakeWagon()
    {
        var c = new Canvas(WagonW, WagonH);
        Color body = Hex(0x3E6A55), bodyLight = Hex(0x5A8A70), bodyDark = Hex(0x2A4A3C), trim = Hex(0xE8B04E);
        Color under = Hex(0x2E1E14), seat = Hex(0x8A5A33);
        // The chassis between the wheels, in shadow.
        c.Rect(6, 33, 40, 4, under);
        c.Rect(4, 12, 42, 22, body);
        for (int x = 5; x < 46; x += 4) c.VLine(x, 13, 33, bodyDark);
        c.HLine(4, 45, 12, trim);
        c.HLine(4, 45, 33, trim);
        // Roof: a curved barrel top in red.
        for (int x = 1; x < 49; x++)
        {
            float t = (x - 25f) / 24f;
            int top = (int)MathF.Round(4 + t * t * 7);
            for (int y = top; y < 13; y++) c.Set(x, y, y == top ? bodyLight : y < top + 2 ? Hex(0xB5452F) : Hex(0x8A3D31));
        }
        // Chimney pipe with a little cap.
        c.Rect(WagonPipe.X - 1, WagonPipe.Y + 1, 3, 5, MetalDark);
        c.Rect(WagonPipe.X - 2, WagonPipe.Y, 5, 1, MetalDark);
        // A window with a curtain.
        c.Rect(10, 17, 10, 8, Hex(0x5E3A20));
        c.Rect(11, 18, 8, 6, Hex(0xFFD98A));
        c.Rect(11, 18, 3, 6, Hex(0xD9435E));
        c.Set(15, 20, Hex(0xFFF4D0));
        // The front door the merchant climbs in by.
        c.Rect(30, 16, 9, 17, Hex(0x5E3A20));
        c.Rect(31, 17, 7, 16, Hex(0x8A5A33));
        c.Set(36, 25, GoldM);
        // The driver's box at the front: a footboard and a bench with a backrest.
        c.Rect(45, 28, 9, 2, seat);
        c.HLine(45, 53, 30, under);
        c.Rect(46, 30, 2, 4, under);
        c.Rect(52, 30, 2, 4, under);
        c.Rect(44, 22, 2, 7, seat);
        c.Set(44, 21, trim);
        // An iron arm out over the driver's head for the lantern to hang from.
        c.Line(46, 8, WagonHook.X - 1, 10, MetalDark);
        c.Line(WagonHook.X - 1, 10, WagonHook.X, WagonHook.Y - 1, MetalDark);
        // Shafts out to the horse.
        c.Line(50, 32, 59, 29, WoodDark, 2);
        return c;
    }

    /// <summary>A spoked wheel with an iron tyre. Eight spokes, so a sixteenth of a turn per frame covers a spoke gap in four frames.</summary>
    static Canvas MakeWheel(int f)
    {
        var c = new Canvas(WheelSize, WheelSize);
        int cx = WheelSize / 2, cy = WheelSize / 2;
        c.Ellipse(cx, cy, WheelR + 0.4f, WheelR + 0.4f, MetalDark);
        c.Ellipse(cx, cy, WheelR - 0.6f, WheelR - 0.6f, WoodDark);
        c.Ellipse(cx, cy, WheelR - 1.8f, WheelR - 1.8f, Hex(0x3A2418));
        for (int k = 0; k < 4; k++)
        {
            float a = k * MathF.PI / 4 + f * MathF.PI / 16;
            int ex = (int)MathF.Round(MathF.Cos(a) * (WheelR - 1.5f)), ey = (int)MathF.Round(MathF.Sin(a) * (WheelR - 1.5f));
            c.Line(cx - ex, cy - ey, cx + ex, cy + ey, Wood);
        }
        c.Rect(cx - 1, cy - 1, 3, 3, GoldM);
        c.Set(cx, cy, Hex(0x5E3A20));
        return c;
    }
}
