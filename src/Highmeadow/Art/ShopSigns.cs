using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The big boards over a shop's door, a finer one for every rank: rough planks, painted oak, walnut edged with brass,
/// green lacquer with gilt corners, and red lacquer under a crown. Painted on a worker thread: nothing shared is touched.
/// </summary>
public static class ShopSigns
{
    /// <summary>How big the letters are, and the room round them.</summary>
    const int Most = 17, Side = 13, IconRoom = 40, CrownRoom = 13;
    public const int BoardH = 42;

    /// <summary>What's painted on a board beside its name.</summary>
    public static string Mark(Villager v) => v.Folk switch
    {
        "bruno" => "starmelon_seeds", "witch" => "cauldron", "aldous" => "bookshelf", "ysolde" => "iron_sword", "tobiah" => "gold_bar",
        _ => v.Role switch
        {
            VillagerRole.Baker => "bread", VillagerRole.Smith => "iron_pickaxe", VillagerRole.Florist => "rose_bouquet", VillagerRole.Fisher => "fishing_rod",
            VillagerRole.Butcher => "smoked_ham", VillagerRole.Seeds => "harvest_basket", _ => "chest",
        },
    };

    /// <summary>The board (its top edge is <see cref="CrownRoom"/> down, to leave room for a crown), and where the picture on it goes.</summary>
    public static Canvas Board(string name, int rank)
    {
        int px = Lettering.Fit(name, 164, Most, 12), text = Lettering.Measure(name, px), w = Math.Max(120, text + IconRoom + Side * 2 + 6), h = BoardH, top = CrownRoom;
        var c = new Canvas(w + 4, h + top + 3);
        var (wood, light, dark) = rank switch
        {
            1 => (Hex(0x8A7862), Hex(0xB4A48A), Hex(0x5A4C3C)),
            2 => (Hex(0xA06A38), Hex(0xCE9656), Hex(0x6A421E)),
            3 => (Hex(0x5E3A24), Hex(0x8A5A38), Hex(0x3A2014)),
            4 => (Hex(0x1F5450), Hex(0x3E8A80), Hex(0x103430)),
            _ => (Hex(0x8A1F2E), Hex(0xC04A54), Hex(0x541020)),
        };
        Color gold = Hex(0xF2BE3E), goldL = Hex(0xFFF2B0), goldD = Hex(0x9C5E1A), ink = Hex(0x1E100A);

        // The outline of the board: rough ends, then cut corners, then a scroll at either end.
        int Cut(int y)
        {
            int e = Math.Min(y, h - 1 - y);
            return rank switch
            {
                1 => (int)(Noise.Hash(y / 3, 5, 91) * 4),
                2 => Math.Max(0, 4 - e),
                3 => e < 7 ? 7 - (int)MathF.Sqrt(49 - (7 - e) * (7 - e)) : 0,
                _ => e < 9 ? 8 - (int)MathF.Sqrt(Math.Max(0, 64 - (8 - e) * (8 - e))) + (e < 2 ? 2 : 0) : Math.Max(0, 3 - Math.Abs(h / 2 - y) / 2),
            };
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int cut = Cut(y), e = Math.Min(x - cut, w - 1 - cut - x);
                if (e < 0) continue;
                int ey = Math.Min(y, h - 1 - y);
                bool rim = e == 0 || ey == 0 || Math.Min(x - Cut(Math.Max(0, y - 1)), w - 1 - Cut(Math.Max(0, y - 1)) - x) < 0 || Math.Min(x - Cut(Math.Min(h - 1, y + 1)), w - 1 - Cut(Math.Min(h - 1, y + 1)) - x) < 0;
                float grain = Noise.Hash(x / 11 + y * 7, y, 17) * 0.5f + Noise.Hash(x / 4, y * 3, 23) * 0.3f + 0.2f * MathF.Sin(y * 1.1f + MathF.Sin(x * 0.05f) * 2.4f);
                var col = wood.Mix(dark, Math.Clamp(grain - 0.34f, 0, 1) * (rank >= 4 ? 0.45f : 0.9f)).Mix(light, y < 4 ? 0.45f : 0);
                // The planks of the first two.
                if (rank <= 2 && (y == h / 3 || y == h * 2 / 3)) col = dark;
                if (rank <= 2 && (y == h / 3 + 1 || y == h * 2 / 3 + 1)) col = col.Mix(light, 0.5f);
                if (y > h - 5) col = col.Mix(dark, 0.5f);
                c.Set(x + 2, top + y, rim ? ink : col);
            }
        void Edge(int inset, Color bright, Color deep)
        {
            for (int y = inset; y < h - inset; y++)
            {
                int cut = Cut(y);
                foreach (int x in new[] { cut + inset, w - 1 - cut - inset }) c.Set(x + 2, top + y, y < h / 2 ? bright : deep);
                if (y == inset || y == h - 1 - inset) c.HLine(cut + inset + 2, w + 1 - cut - inset, top + y, y == inset ? bright : deep);
            }
        }
        if (rank == 2) Edge(3, Hex(0xF6E4B8), Hex(0xCFAE74));
        if (rank >= 3) Edge(3, goldL, gold);
        if (rank >= 3) Edge(4, gold, goldD);
        if (rank >= 5) Edge(6, gold.Mix(wood, 0.25f), goldD);
        if (rank == 1)
        {
            // Nails, and a crack.
            foreach (var (x, y) in new[] { (8, 7), (w - 9, 7), (8, h - 8), (w - 9, h - 8) }) { c.Rect(x + 2, top + y, 2, 2, ink); c.Set(x + 2, top + y, Hex(0xC8C0B4)); }
            c.Line(w - 30, top + h - 2, w - 24, top + h - 11, dark);
            c.Line(w - 24, top + h - 11, w - 26, top + h - 16, dark);
        }
        if (rank >= 4)
        {
            // Gilt leaves in the corners.
            foreach (var (sx, sy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) })
            {
                int x = sx > 0 ? 12 : w - 9, y = sy > 0 ? top + 8 : top + h - 9;
                for (int i = 0; i < 3; i++)
                {
                    c.Ellipse(x + sx * i * 4, y + sy * (i == 0 ? 0 : -1), 1.8f, 1.1f, i == 1 ? goldL : gold);
                    if (i == 0) c.Ellipse(x, y + sy * 3, 1.1f, 1.8f, goldD);
                }
            }
        }
        // The round field for the picture.
        float cx = 2 + Side + IconRoom / 2f - 2, cy = top + h / 2f - 0.5f;
        c.Ellipse(cx, cy, 18.5f, 18.5f, ink);
        c.Ellipse(cx, cy, 17.6f, 17.6f, rank >= 3 ? gold : rank == 2 ? Hex(0xF6E4B8) : dark);
        c.Ellipse(cx, cy, 16, 16, rank >= 3 ? goldD : dark);
        c.Ellipse(cx, cy, 15.4f, 15.4f, rank switch { 1 => Hex(0xC8B898), 2 => Hex(0xF2DFB0), 3 => Hex(0xF6E6BE), 4 => Hex(0xE4F0DC), _ => Hex(0xFFF0CC) });
        // The name, painted on, or in gold.
        var (word, line) = Lettering.Paint(name, px, rank >= 3 ? Lettering.Gold : Lettering.Cream);
        c.Blit(word, 2 + Side + IconRoom + 2 + (w - Side - IconRoom - Side - text) / 2 - 2, top + h / 2 + 6 - line);
        if (rank >= 5)
        {
            // A crown on top of it all, between two scrolls.
            int m = w / 2 + 2, b = top + 1;
            c.Poly(ink, new Vector2(m - 13, b + 2), new Vector2(m - 14, b - 9), new Vector2(m - 7, b - 5), new Vector2(m, b - 13), new Vector2(m + 7, b - 5), new Vector2(m + 14, b - 9), new Vector2(m + 13, b + 2));
            c.Poly(gold, new Vector2(m - 11, b + 1), new Vector2(m - 12, b - 6), new Vector2(m - 6, b - 3), new Vector2(m, b - 11), new Vector2(m + 6, b - 3), new Vector2(m + 12, b - 6), new Vector2(m + 11, b + 1));
            c.HLine(m - 11, m + 10, b, goldD);
            c.HLine(m - 11, m + 10, b - 1, goldL);
            foreach (var (x, y, col) in new[] { (m - 13, b - 9, 0xE0384A), (m - 1, b - 13, 0x5AB0F0), (m + 11, b - 9, 0xE0384A) })
            {
                c.Rect(x - 1, y - 1, 4, 4, ink);
                c.Rect(x, y, 2, 2, Hex((uint)col));
                c.Set(x, y, Color.White);
            }
        }
        return c;
    }

    /// <summary>Where the picture on the board has its middle.</summary>
    public static readonly Vector2 MarkAt = new(2 + Side + IconRoom / 2f - 2, CrownRoom + BoardH / 2f - 0.5f);
    public const int Top = CrownRoom;

    /// <summary>Highmeadow --shopsigns OUT.png: every board there is, one under another.</summary>
    public static int Proof(string[] args)
    {
        string[] names = { "Bakery", "Busy Bakery", "Fine Flower Shop", "Grand General Store", "Royal Butcher's Shop" };
        var sheet = new Canvas(560, 5 * 62 + 8);
        sheet.Rect(0, 0, sheet.W, sheet.H, Hex(0x5E7A54));
        for (int i = 0; i < 5; i++)
        {
            sheet.Blit(Board(names[i], i + 1), 6, 4 + i * 62);
            sheet.Blit(Board("Smithy", i + 1), 330, 4 + i * 62);
        }
        Scenery.Proof.Save(args.Length > 1 ? args[1] : "shopsigns.png", sheet.W, sheet.H, sheet.Px);
        return 0;
    }
}
