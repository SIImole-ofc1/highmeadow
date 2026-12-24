using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The berries, on the bush and in the bag: both are painted in the colours the berry has, so what's picked is what was to be seen.</summary>
public static partial class Sprites
{
    /// <summary>[season][kind of berry]: a bush with those berries on it.</summary>
    public static Sprite[][] BerriesOn = null!;

    /// <summary>What a fish in the farmer's pond looks like from above: its back, and the patches on it.</summary>
    public static readonly Dictionary<string, (Color Back, Color Spot)> PondBacks = new()
    {
        ["goldfish"] = (Hex(0xF58A2C), Hex(0xFFC46A)),
        ["rudd"] = (Hex(0xA8B8B0), Hex(0xD8402F)),
        ["tench"] = (Hex(0x6E7A34), Hex(0x9AA84E)),
        ["mirror_carp"] = (Hex(0xB08A4A), Hex(0xF2E2B0)),
        ["snow_koi"] = (Hex(0xF6F4F0), Hex(0xE0402E)),
        ["ember_koi"] = (Hex(0xD9441E), Hex(0x2A2026)),
        ["golden_koi"] = (Hex(0xFFD23E), Hex(0xFFF4B0)),
        ["moonlight_koi"] = (Hex(0xA8D8FF), Hex(0xF2FBFF)),
        ["perch"] = (Hex(0x8A9A3A), Hex(0x4E5E22)),
        ["carp"] = (Hex(0x9A7434), Hex(0xC89A4A)),
    };

    static void BuildBerries()
    {
        BerriesOn = new Sprite[4][];
        for (int s = 0; s < 4; s++)
        {
            int season = s;
            BerriesOn[s] = Berries.All.Select(b => Whole(() => MakeBerryBush(season, b), $"berries{season}{b.Id}")).ToArray();
        }

        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        foreach (var b in Berries.All) Add(b.Id, c => PaintBerries(c, b));

        Add("berry_juice", c =>
        {
            Color glass = Hex(0xDCECF2), l = Hex(0xE86A9A), m = Hex(0xB02860), d = Hex(0x701440);
            c.Rect(4, 4, 8, 11, glass);
            c.Rect(5, 6, 6, 8, m);
            c.HLine(5, 10, 6, l);
            c.VLine(5, 7, 13, l);
            c.VLine(10, 7, 13, d);
            c.HLine(5, 10, 13, d);
            c.Line(9, 5, 12, 0, Hex(0xF5F0E0));
            c.Set(10, 3, Hex(0xE0384A));
            c.Set(11, 1, Hex(0xE0384A));
            // A berry on the rim.
            c.Ball(4.5f, 3.5f, 2, 2, Hex(0x7C88E8), Hex(0x3F4AB4), Hex(0x262C78));
            c.Set(5, 1, LeafG);
        });
        Add("forest_jam", c =>
        {
            Color l = Hex(0x9A5AB8), m = Hex(0x5A2A70), d = Hex(0x341444);
            c.Rect(4, 6, 8, 8, m);
            c.Rect(5, 5, 6, 1, m);
            c.VLine(5, 7, 12, l);
            c.VLine(11, 7, 13, d);
            c.Set(7, 7, Hex(0xE04878));
            c.Set(9, 13, Hex(0xF09A34));
            c.Set(6, 13, Hex(0xC9353A));
            c.Rect(3, 2, 10, 3, Hex(0x4E8A46));
            for (int y = 2; y < 5; y++)
                for (int x = 3; x < 13; x++)
                    if ((x + y) % 2 == 0) c.Set(x, y, Hex(0xF5EEDC));
            c.HLine(4, 11, 5, Hex(0x8A5A33));
            c.Rect(6, 9, 5, 3, Hex(0xF2E6C9));
            c.Set(7, 10, m);
            c.Set(8, 10, Hex(0xC9353A));
            c.Set(9, 10, Hex(0x3F4AB4));
        });
    }

    /// <summary>A handful of berries on their twig. Those that are made of little balls look it.</summary>
    static void PaintBerries(Canvas c, BerryDef b)
    {
        Color l = Hex(b.Light), m = Hex(b.Mid), d = Hex(b.Dark);
        bool bumpy = b.Id is "raspberry" or "blackberry" or "golden_raspberry" or "cloudberry";
        c.Line(2, 3, 12, 9, WoodDark);
        c.Set(5, 3, LeafG);
        c.Set(6, 3, LeafGL);
        c.Set(6, 2, LeafG);
        c.Set(11, 5, LeafG);
        c.Set(12, 5, LeafGL);
        if (bumpy)
        {
            foreach (var (x, y) in new[] { (5f, 9f), (11f, 11f) })
            {
                c.Ball(x, y, 2.9f, 3.1f, m, m, d);
                for (int j = -2; j <= 2; j++)
                    for (int i = -2; i <= 2; i++)
                        if (((i + j) & 1) == 0 && c.Get((int)x + i, (int)y + j) == m) c.Set((int)x + i, (int)y + j, i + j < 1 ? l : Color.Lerp(l, m, 0.5f));
                c.HLine((int)x - 1, (int)x + 1, (int)y - 3, LeafG);
                c.Set((int)x, (int)y - 4, LeafGL);
            }
            return;
        }
        foreach (var (x, y) in new[] { (5f, 8f), (8f, 7.5f), (11f, 11.5f), (8f, 11f), (12.5f, 8f) })
        {
            c.Ball(x, y, 1.9f, 1.9f, l, m, d);
            if (b.Id == "gooseberry") c.VLine((int)x, (int)y - 1, (int)y + 1, Color.Lerp(m, d, 0.6f));   // (stripes)
            if (b.Id == "bilberry") c.Set((int)x, (int)y + 1, d);                                         // (the little crown)
        }
    }
}
