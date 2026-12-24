using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>The superpowers' signs: each cut into a gem of its own colour, for the page they're learned on and for the keys beside the hotbar.</summary>
public static partial class Sprites
{
    public const int GemSize = 31, PowerTile = 18;
    static Sprite[] _gems = Array.Empty<Sprite>(), _gemsAsleep = Array.Empty<Sprite>(), _powerTiles = Array.Empty<Sprite>();

    /// <summary>The gem of a power: bright in gold once it's learned, dull in iron before.</summary>
    public static Sprite Gem(Power p, bool learned) => (learned ? _gems : _gemsAsleep)[(int)p];
    /// <summary>The small square one, for a key.</summary>
    public static Sprite PowerIcon(Power p) => _powerTiles[(int)p];

    static readonly string[][] PowerSigns =
    {
        new[] { "......#......", ".....##......", ".....+#......", "....++##.....", "...+++##.#...", "..-+++##.#...", "..-++####+#..", ".-++++###++#.", ".-+++##.##+#.", ".-++##..##+#.", ".-++##...#++.", "..-+++..#++..", "...--++++-..." },
        new[] { "......#......", "....#.#.#....", ".#...###...#.", ".##...#...##.", "..##..#..##..", "....#.#.#....", ".....###.....", "....#.#.#....", "..##..#..##..", ".##...#...##.", ".#...###...#.", "....#.#.#....", "......#......" },
        new[] { ".......###...", "......+##....", ".....+##.....", "....+##......", "...+##.......", "..+######....", ".....+##.....", "....+##......", "...+##.......", "..+##........", ".+##.........", ".+#..........", ".#..........." },
        new[] { ".....###.....", ".....###.....", ".....###.....", "..#..###..#..", "..#########..", "...#######...", "....#####....", ".....###.....", "+++++.#.+++++", "++++.+.+.++++", "---.--+--.---", "--.---.---.--", "-.----.----.-" },
        new[] { ".............", "-...+...#....", "--..++..##...", ".--..++..##..", "..--..++..##.", "...--..++..##", "..--..++..##.", ".--..++..##..", "--..++..##...", "-...+...#....", ".............", "...--.+++.##.", "............." },
        new[] { ".###########.", ".#+++++-----.", ".#+++++-----.", ".#+++++-----.", ".#+++++-----.", ".#+++++-----.", ".#+++++-----.", "..#++++----..", "..#++++----..", "...#+++---...", "....#++--....", ".....#+-.....", "......#......" },
        new[] { ".............", "..##.....##..", ".#+++...+++-.", "#+++++.+++++-", "#+++++#+++++-", "#+++++#+++++-", ".#++#####++-.", "..#+++#++++..", "...#++#++-...", "....#+++-....", ".....#+-.....", "......#......", "............." },
        new[] { "#...........#", "##.........##", ".##.......##.", "..##.....##..", "...##...##...", "....##.##....", ".....###.....", "....##.##....", "+..##...##..+", ".+##.....##+.", "..+.......+..", ".-.+.....+.-.", "-...........-" },
        new[] { ".........#...", ".........#...", ".......#####.", "........###..", ".......+#.#..", "......+......", "..#..+.......", ".###+........", "..#+.....#...", "..+.....###..", ".+.......#...", "-.......+....", ".......+....." },
        new[] { "..#########..", "..-+++++++-..", "...#.....#...", "...#+++++#...", "....#+++#....", ".....#+#.....", "......#......", ".....#+#.....", "....#.+.#....", "...#..+..#...", "...#+++++#...", "..-+++++++-..", "..#########.." },
        new[] { "....####.....", "..##++++#....", ".#+++++++##..", "#++++++++++#.", "#+++++++++++#", ".-----------.", ".............", "..#..#..#..#.", "..+..+..+..+.", ".............", "...#..#..#...", "...+..+..+...", "............." },
        new[] { ".............", ".....####....", "....#....#...", ".........#...", "#########....", ".............", "++++++++++##.", "............#", ".........#..#", "-------...##.", ".......-.....", "....-..-.....", ".....--......" },
    };

    static void BuildPowerArt()
    {
        int n = Powers.All.Length;
        (_gems, _gemsAsleep, _powerTiles) = (new Sprite[n], new Sprite[n], new Sprite[n]);
        foreach (var def in Powers.All)
        {
            int i = (int)def.Kind;
            _gems[i] = Bake(MakeGem(def, learned: true), "gem_" + def.Id);
            _gemsAsleep[i] = Bake(MakeGem(def, learned: false), "gemdim_" + def.Id);
            // The key's: a square of its dark, lighter from above, with the sign in the middle.
            var c = new Canvas(PowerTile, PowerTile);
            Color light = Hex(def.Colour), dark = Hex(def.Shade);
            for (int y = 0; y < PowerTile; y++)
                for (int x = 0; x < PowerTile; x++)
                {
                    float k = 1 - Vector2.Distance(new Vector2(x, y), new Vector2(8.5f, 7)) / 13f + ((x + y) % 2 == 0 ? 0.04f : -0.04f);
                    c.Set(x, y, dark.Mul(0.62f).Mix(dark.Mix(light, 0.30f), Math.Clamp(MathF.Round(k * 5) / 5, 0, 1)));
                }
            Sign(c, def, 3, 3, 1, true);
            _powerTiles[i] = Bake(c, "powerkey_" + def.Id);
        }
    }

    static void Sign(Canvas c, PowerDef def, int ox, int oy, float bright, bool shadow)
    {
        Color light = Hex(def.Colour), dark = Hex(def.Shade);
        var rows = PowerSigns[(int)def.Kind];
        if (shadow)
        {
            var under = dark.Mul(0.45f);
            c.Ascii(rows, new Dictionary<char, Color> { ['#'] = under, ['+'] = under, ['-'] = under }, ox + 1, oy + 1);
        }
        c.Ascii(rows, new Dictionary<char, Color> { ['#'] = light.Mix(Color.White, 0.72f).Mul(bright), ['+'] = light.Mul(bright), ['-'] = light.Mix(dark, 0.42f).Mul(bright) }, ox, oy);
    }

    static Canvas MakeGem(PowerDef def, bool learned)
    {
        var c = new Canvas(GemSize, GemSize);
        Color light = Hex(def.Colour), dark = Hex(def.Shade);
        if (!learned)
        {
            // Asleep: the same stone with no light in it.
            Color Dull(Color x) { float g = x.R * 0.3f + x.G * 0.55f + x.B * 0.15f; return new Color((int)g, (int)g, (int)(g * 1.08f)).Mix(x, 0.34f); }
            (light, dark) = (Dull(light).Mul(0.62f), Dull(dark).Mul(0.72f));
        }
        float m = GemSize / 2;
        for (int y = 0; y < GemSize; y++)
            for (int x = 0; x < GemSize; x++)
            {
                float dx = x - m, dy = y - m, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > 15.2f) continue;
                if (d > 12.6f)
                {
                    // The setting: gold, or iron.
                    float lit = (-dx - dy * 1.3f) / 22f;
                    Color hi = learned ? Hex(0xFFE9A0) : Hex(0x8A8880), mid = learned ? Hex(0xD69A34) : Hex(0x5C5A58), lo = learned ? Hex(0x7A4A16) : Hex(0x34343A);
                    c.Set(x, y, d > 14.4f ? lo.Mul(0.55f) : lit > 0.28f ? hi : lit > -0.25f ? mid : lo);
                    continue;
                }
                // Eight facets round a flat table.
                float a = MathF.Atan2(dy, dx);
                int facet = (int)MathF.Floor((a + MathF.PI) / (MathF.PI / 4)) & 7;
                float fa = -MathF.PI + (facet + 0.5f) * MathF.PI / 4, shine = MathF.Cos(fa + 2.2f);
                var col = d > 9.6f ? dark.Mix(light, 0.18f + 0.34f * shine) : dark.Mix(light, 0.10f + 0.22f * Math.Clamp((-dy - dx * 0.4f) / 11f + 0.4f + ((x + y) % 2 == 0 ? 0.05f : -0.05f), 0, 1));
                c.Set(x, y, d > 11.8f ? dark.Mul(0.6f) : col);
            }
        Sign(c, def, 9, 9, learned ? 1 : 0.72f, true);
        if (learned)
        {
            foreach (var (x, y) in new[] { (8, 6), (9, 6), (7, 7), (7, 8) }) c.Set(x, y, Color.White);
            c.Set(23, 23, light.Mix(Color.White, 0.5f));
        }
        return c;
    }

    /// <summary>The picture they hang in: a night over the hills, with the sky full of small stars.</summary>
    public static Canvas PowerSky(int w, int h)
    {
        var c = new Canvas(w, h);
        Color top = Hex(0x141A3E), mid = Hex(0x2A3270), low = Hex(0x6A4A8E), glow = Hex(0xC8708A);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float k = (float)y / h + (Noise.Hash(x, y, 3) - 0.5f) * 0.05f;
                k = MathF.Round(k * 18 + ((x + y) % 2 == 0 ? 0.25f : -0.25f)) / 18;
                var col = k < 0.5f ? top.Mix(mid, k * 2) : k < 0.8f ? mid.Mix(low, (k - 0.5f) / 0.3f) : low.Mix(glow, Math.Clamp((k - 0.8f) / 0.2f, 0, 1));
                // The Milky Way, aslant.
                float way = 1 - MathF.Abs(y - (h * 0.75f - x * 0.42f) + 12 * (Noise.Smooth(x * 0.05f, y * 0.05f, 9) - 0.5f)) / 24f;
                if (way > 0) col = col.Mix(Hex(0x8E9AE0), 0.22f * MathF.Round(way * 4) / 4);
                c.Set(x, y, col);
            }
        for (int i = 0; i < w * h / 130; i++)
        {
            int x = (int)(Noise.Hash(i, 1, 77) * w), y = (int)(Noise.Hash(i, 2, 77) * h * 0.86f);
            float b = Noise.Hash(i, 3, 77);
            c.Set(x, y, c.Get(x, y).Mix(Color.White, 0.25f + 0.6f * b));
            if (b > 0.93f) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) c.Set(x + dx, y + dy, c.Get(x + dx, y + dy).Mix(Color.White, 0.35f));
        }
        // Hills one behind the other, and the farmer's own roof with a light in it.
        for (int layer = 0; layer < 3; layer++)
        {
            var col = layer switch { 0 => Hex(0x3E3266), 1 => Hex(0x272450), _ => Hex(0x141430) };
            for (int x = 0; x < w; x++)
            {
                int y0 = (int)(h - 22 + layer * 7 - 7 * MathF.Sin(x * (0.021f + 0.011f * layer) + layer * 2.1f) - 5 * Noise.Smooth(x * 0.09f, layer, 31));
                for (int y = Math.Max(0, y0); y < h; y++) c.Set(x, y, col);
                if (layer == 2 && Noise.Hash(x, 9, 5) > 0.72f)
                    for (int t = 1; t < 3 + 5 * Noise.Hash(x, 10, 5); t++) c.Set(x, y0 - t, col);
            }
        }
        int hx = w - 46, hy = h - 13;
        c.Rect(hx, hy - 6, 14, 9, Hex(0x100E26));
        c.Poly(Hex(0x1A1638), new Vector2(hx - 3, hy - 5), new Vector2(hx + 7, hy - 13), new Vector2(hx + 17, hy - 5));
        c.Rect(hx + 4, hy - 3, 3, 3, Hex(0xFFC860));
        c.Set(hx + 5, hy - 3, Hex(0xFFF0B0));
        return c;
    }
}
