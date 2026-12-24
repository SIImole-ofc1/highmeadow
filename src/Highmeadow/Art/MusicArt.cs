using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What the instruments and the horns look like in the bag. (How they're held is in <see cref="Play.HeldMusic"/>.)</summary>
public static partial class Sprites
{
    /// <summary>What a horn is made of, light to dark, and the band round it.</summary>
    public sealed record HornLook(int Shape, uint Light, uint Mid, uint Dark, uint Band, uint BandLight);

    static readonly Dictionary<string, HornLook> HornLooks = new()
    {
        ["horn_bellow"] = new(0, 0xF0DDB4, 0xC79A5E, 0x7C5430, 0x8A2E22, 0xE07A4E),
        ["horn_fog"] = new(1, 0xE4F0F2, 0x9CB8C4, 0x5C7888, 0x3E5A78, 0x9AD0E8),
        ["horn_boar"] = new(0, 0xFFF6DC, 0xDCC598, 0x8E7448, 0x4A3020, 0x9C6A40),
        ["horn_wolfmoon"] = new(2, 0xE8ECFA, 0xA0A8CC, 0x585E8C, 0x2E3260, 0xF4F0C8),
        ["horn_dragon"] = new(2, 0xF08A5A, 0xA83A2C, 0x561A20, 0xE0A83A, 0xFFE28A),
        ["horn_thunder"] = new(0, 0xA8A0B8, 0x625A78, 0x322C46, 0xE0B83A, 0xFFF0A0),
        ["horn_stag"] = new(0, 0xE8C08A, 0xA06C3C, 0x5E3A20, 0x3E7A3A, 0x9CD070),
        ["horn_ferry"] = new(1, 0xFFE8A8, 0xD0983C, 0x80561E, 0x28508C, 0x7CB4EC),
        ["horn_winter"] = new(2, 0xF6FFFF, 0xA8DCF0, 0x5A98C0, 0xE8F4FC, 0xFFFFFF),
        ["horn_king"] = new(0, 0x9A968C, 0x5C5850, 0x302C2A, 0x8C2A3C, 0xE8B83A),
        ["horn_giant"] = new(0, 0xD8E0A0, 0x94A85C, 0x546434, 0x6E4426, 0xD8A868),
        ["horn_first"] = new(1, 0xFFF6B8, 0xF2BC3E, 0xA86A1C, 0xD84A34, 0xFFA080),
    };

    public static HornLook LookOfHorn(string id) => HornLooks[id];

    static void PaintHorn(Canvas c, HornLook h)
    {
        Color l = Hex(h.Light), m = Hex(h.Mid), d = Hex(h.Dark), b = Hex(h.Band), bl = Hex(h.BandLight);
        // The middle of the horn from the mouthpiece to the bell, and how thick it is there.
        float Px(float t) => h.Shape switch { 1 => 1.5f + t * 11.5f, 2 => 8 + MathF.Cos(2.6f + t * 5.4f) * (1.6f + t * 5), _ => 1.5f + t * 10.5f };
        float Py(float t) => h.Shape switch { 1 => 12.5f - t * 9, 2 => 8.4f + MathF.Sin(2.6f + t * 5.4f) * (1.4f + t * 4.6f), _ => 4 + MathF.Sin(t * 2.2f) * 8 - t * 3 };
        const int N = 60;
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N, r = h.Shape == 1 ? 0.8f + (t > 0.72f ? (t - 0.72f) * 8.5f : t * 0.5f) : 0.8f + t * (h.Shape == 2 ? 1.9f : 2.5f);
            float x = Px(t), y = Py(t);
            bool band = t is > 0.24f and < 0.33f or > 0.62f and < 0.72f;
            c.Ball(x, y, r, r, band ? bl : l, band ? b : m, band ? Hex(h.Dark) : d, 0.45f, -0.25f);
        }
        // The dark of the bell, and the mouthpiece.
        if (h.Shape == 0) { c.Ellipse(12.5f, 6, 3, 4.2f, bl); c.Ellipse(12.9f, 5.6f, 2, 3, b); c.Ellipse(13, 5.4f, 1.3f, 2.2f, d.Mix(Color.Black, 0.5f)); }
        else c.Ellipse(Px(1), Py(1), h.Shape == 1 ? 1.5f : 1.4f, h.Shape == 1 ? 2 : 1.6f, d.Mix(Color.Black, 0.45f));
        c.Set((int)Px(0), (int)Py(0), bl);
        if (h.Shape == 1) { c.Line(4, 11, 4, 14, b); c.Line(5, 13, 7, 11, bl); }   // a pennant
    }

    static void BuildMusic()
    {
        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        Color wood = Hex(0xC07A3C), woodL = Hex(0xE8AE68), woodD = Hex(0x7A4622), dark = Hex(0x3A2216), string_ = Hex(0xF4ECD4),
            brass = Hex(0xF0BC40), brassL = Hex(0xFFF0A0), brassD = Hex(0xA8701E), red = Hex(0xC23A34), redL = Hex(0xEE7A5E), redD = Hex(0x7E1E22);

        foreach (var h in Minstrel.Horns) Add(h.Id, c => PaintHorn(c, HornLooks[h.Id]));

        Add("bard_lute", c =>
        {
            // A pear with a rose in it, and the pegbox bent right back.
            c.Ball(6, 10, 5, 4.6f, woodL, wood, woodD); c.Ball(8.6f, 7.4f, 2.8f, 2.8f, woodL, wood, woodD);
            c.Line(9, 7, 13, 3, dark, 2); c.Line(13, 3, 10, 1, woodD, 2); c.Line(4, 12, 13, 3, string_);
            c.Ellipse(7, 9, 1.5f, 1.5f, dark); c.Set(7, 9, brass); c.Line(3, 10, 5, 13, dark);
        });
        Add("lap_harp", c =>
        {
            c.Line(3, 14, 3, 5, brass, 2); c.Line(3, 14, 13, 8, wood, 2); c.Line(3, 14, 12, 9, woodL);
            c.Line(3, 4, 7, 2, brass, 2); c.Line(7, 2, 10, 4, brass, 2); c.Line(10, 4, 13, 3, brassL, 2); c.Line(13, 4, 13, 8, woodD, 2);
            for (int x = 6; x <= 12; x += 2) c.Line(x, x < 9 ? 4 : 5, x, 13 - (x - 4) / 2, string_);
            c.Set(3, 4, brassL); c.Set(4, 3, brassL);
        });
        Add("ocarina", c =>
        {
            Color b = Hex(0x3E88C4), bl = Hex(0x92D0F4), bd = Hex(0x1E4E86);
            c.Ball(8, 9, 6.2f, 4.4f, bl, b, bd); c.Rect(6, 2, 4, 4, b); c.VLine(6, 2, 5, bl); c.HLine(6, 9, 2, bl);
            foreach (var (x, y) in new[] { (5, 8), (8, 7), (11, 8), (6, 11), (10, 11) }) c.Rect(x, y, 1, 1, Hex(0x10284C));
            c.HLine(3, 13, 13, Hex(0xF2D88A));
        });
        Add("wooden_flute", c =>
        {
            c.Line(2, 13, 13, 2, woodD, 3); c.Line(2, 12, 12, 2, wood, 2); c.Line(2, 12, 12, 2, woodL);
            for (int i = 0; i < 5; i++) c.Set(4 + i * 2 - (i > 2 ? 0 : 0), 11 - i * 2, dark);
            c.Line(10, 3, 12, 5, red); c.Line(3, 10, 5, 12, red);
        });
        Add("panpipes", c =>
        {
            for (int i = 0; i < 6; i++)
            {
                int x = 2 + i * 2, bottom = 14 - i;
                c.VLine(x, 3, bottom, Hex(0xD8C070)); c.VLine(x + 1, 3, bottom, Hex(0xA8883E)); c.Set(x, 3, dark); c.Set(x + 1, 3, dark); c.Set(x, 4, Hex(0xF4E4A4));
            }
            c.Rect(2, 6, 12, 2, Hex(0x3E7A3A)); c.HLine(2, 13, 6, Hex(0x8CC45A));
        });
        Add("shawm", c =>
        {
            c.Line(3, 2, 10, 9, dark, 3); c.Line(3, 2, 10, 9, Hex(0x8A4A2A), 2); c.Line(2, 1, 3, 2, Hex(0xF0DCA0));
            c.Poly(wood, new Vector2(9, 10), new Vector2(12, 7), new Vector2(15, 12), new Vector2(12, 15)); c.Line(10, 10, 12, 14, woodL); c.Line(12, 14, 14, 12, brass, 2);
            c.Set(5, 5, string_); c.Set(7, 7, string_); c.Set(9, 9, string_);
        });
        Add("trumpet", c =>
        {
            c.Line(1, 7, 11, 7, brass, 2); c.HLine(1, 11, 7, brassL); c.Poly(brass, new Vector2(10, 6), new Vector2(15, 2), new Vector2(15, 13), new Vector2(10, 9)); c.VLine(14, 3, 12, brassL);
            c.Rect(4, 9, 6, 3, brassD); c.Rect(5, 10, 4, 1, Color.Transparent); c.HLine(4, 9, 12, brass);
            for (int x = 5; x <= 9; x += 2) { c.VLine(x, 4, 6, string_); c.Set(x, 4, redL); }
            c.Rect(0, 6, 2, 4, brassL);
        });
        Add("squeezebox", c =>
        {
            c.Rect(1, 3, 4, 10, red); c.VLine(1, 3, 12, redL); c.VLine(4, 3, 12, redD); c.Rect(11, 3, 4, 10, red); c.VLine(11, 3, 12, redL); c.VLine(14, 3, 12, redD);
            for (int x = 5; x <= 10; x++) c.VLine(x, x % 2 == 0 ? 3 : 4, x % 2 == 0 ? 12 : 11, x % 2 == 0 ? Hex(0xF6E8C8) : Hex(0x8A6A4A));
            for (int y = 5; y <= 11; y += 2) { c.Set(2, y, string_); c.Set(13, y, brassL); }
        });
        Add("thumb_piano", c =>
        {
            c.Rect(2, 4, 12, 11, wood); c.HLine(2, 13, 4, woodL); c.VLine(2, 4, 14, woodL); c.HLine(2, 13, 14, woodD);
            c.Ellipse(8, 11.5f, 2, 1.6f, dark); c.Rect(3, 6, 10, 1, Hex(0x5A5A66));
            for (int i = 0; i < 5; i++) c.VLine(4 + i * 2, 2 + Math.Abs(i - 2), 8 + (i % 2), Hex(0xDCE4EE));
        });
        Add("xylophone", c =>
        {
            c.Line(1, 5, 14, 7, woodD); c.Line(1, 13, 14, 11, woodD);
            uint[] bars = { 0xD84A3A, 0xE88A34, 0xF0C840, 0x7AB84A, 0x4A90D0, 0x8A62C0 };
            for (int i = 0; i < 6; i++) { int x = 1 + i * 2 + (i > 2 ? 1 : 0); c.Rect(x, 4 + i / 2, 2, 11 - i, Hex(bars[i])); c.VLine(x, 4 + i / 2, 13 - i / 2 - i % 2, Hex(bars[i]).Mix(Color.White, 0.4f)); }
            c.Line(5, 1, 12, 5, woodL); c.Rect(11, 5, 2, 2, string_);
        });
        Add("hand_bells", c =>
        {
            c.Line(1, 4, 5, 1, wood, 2); c.Line(5, 1, 11, 1, woodL, 2); c.Line(11, 1, 14, 4, wood, 2);
            foreach (var (x, y) in new[] { (2, 6), (7, 4), (12, 6), (4, 11), (10, 11) })
            {
                c.Line(x + 1, y, x + 1, y - 2, red); c.Ball(x + 1, y + 1.5f, 2, 2, brassL, brass, brassD); c.HLine(x - 1, x + 2, y + 3, brassD); c.Set(x + 1, y + 4, dark);
            }
        });
        Add("hand_drum", c =>
        {
            c.Ellipse(7.5f, 9, 7, 5.5f, redD); c.Ellipse(7.5f, 8, 7, 5.5f, red); c.Ellipse(7.5f, 7, 6.4f, 4.6f, Hex(0xC8AE80)); c.Ellipse(7, 6.6f, 5.6f, 3.8f, Hex(0xF6E8C8));
            for (int i = 0; i < 5; i++) c.Set(2 + i * 3, 12 + (i is 0 or 4 ? -2 : i == 2 ? 1 : 0), brassL);
            c.Line(4, 7, 9, 5, Hex(0xE0C89C));
        });
    }
}
