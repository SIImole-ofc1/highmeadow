using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What a shop's room gets as its keeper gets on: a garland, gilding, glass cases, a runner on the floor, and a crest.</summary>
public static partial class Sprites
{
    public static Sprite ShowcaseGlass = null!;

    static partial class Shop
    {
        static readonly Color Gilt = Hex(0xF2C14E), GiltL = Hex(0xFFF0A8), GiltD = Hex(0xA8661E);

        /// <summary>From the door to the counter: blue with a silver edge at the fourth rank, red and gold at the fifth.</summary>
        internal static void PaintRunner(Canvas c, int rank)
        {
            if (rank < 4) return;
            var (main, dark, edge, thread) = rank >= 5 ? (Hex(0xB82236), Hex(0x7A1422), Gilt, Hex(0xCE3E50)) : (Hex(0x2E5E8E), Hex(0x1C3A5E), Hex(0xD8E0EA), Hex(0x4076A8));
            const int x0 = DoorL - 3, x1 = DoorR + 2;
            for (int y = (ShopRooms.CounterRow + 1) * 16 + 2; y < FloorEnd; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int e = Math.Min(x - x0, x1 - x), k = Math.Abs(x - (x0 + x1) / 2), d = (y + k) % 14;
                    var col = e == 0 ? dark : e is 1 or 3 ? edge : e == 2 ? dark : d == 0 && k < 7 ? edge : d is 1 or 13 && k < 7 ? thread : (x + y) % 2 == 0 ? main : Lit(main, 0.93f);
                    c.Set(x, y, col);
                }
                Shade(c, x1 + 1, y, 0.82f);
            }
        }

        /// <summary>Greenery along the beam, then gold on it, and over it all the arms of a shop that has nothing left to prove.</summary>
        internal static void PaintFinery(Canvas c, VillagerRole role, int rank)
        {
            if (rank >= 3)
            {
                for (int x = InL - 2; x < InR + 2; x++)
                {
                    c.Set(x, 6, x % 9 == 0 ? GiltL : Gilt);
                    c.Set(x, 7, GiltD);
                }
                for (int x = InL; x < InR; x++) if (c.Get(x, FloorY - 2).A > 0) c.Set(x, FloorY - 2, x % 7 == 0 ? GiltL : Gilt.Mix(GiltD, 0.3f));
            }
            if (rank >= 2)
            {
                // Swags, thirty-odd pixels each, with a bow where they're tied up.
                const int n = 7;
                float each = (InR - InL) / (float)n;
                var blooms = role switch
                {
                    VillagerRole.Baker => new[] { Hex(0xF2C14E), Hex(0xE8783A) }, VillagerRole.Smith => new[] { Hex(0xD8E0EA), Hex(0xF2C14E) },
                    VillagerRole.Butcher => new[] { Hex(0xE0384A), Hex(0xFFF6DC) }, VillagerRole.Fisher => new[] { Hex(0x8AC0F0), Hex(0xFFF6DC) },
                    _ => new[] { Hex(0xF6A8C8), Hex(0xFFF0A0) },
                };
                for (int i = 0; i < n; i++)
                    for (int x = 0; x < each; x++)
                    {
                        float t = x / each;
                        int px = InL + (int)(i * each) + x, y = 8 + (int)MathF.Round(16 * t * (1 - t));
                        c.Set(px, y, x % 3 == 0 ? LeafGL : LeafG);
                        c.Set(px, y + 1, x % 4 == 1 ? LeafG : LeafGD);
                        if (x % 3 == 1) c.Set(px, y - 1, LeafG);
                        if (x % 7 == 3) { c.Set(px, y, blooms[x / 7 % 2]); c.Set(px + 1, y, blooms[x / 7 % 2].Mul(0.82f)); }
                    }
                for (int i = 0; i <= n; i++)
                {
                    int x = Math.Clamp(InL + (int)(i * each), InL + 2, InR - 3);
                    var bow = rank >= 5 ? Hex(0xC02A3C) : rank == 4 ? Hex(0x2E6AA8) : rank == 3 ? Gilt : Hex(0xE8DCC0);
                    c.Rect(x - 2, 7, 2, 2, bow);
                    c.Rect(x + 1, 7, 2, 2, bow);
                    c.Set(x, 8, bow.Mul(0.7f));
                    c.VLine(x - 1, 9, 11, bow.Mul(0.86f));
                    c.VLine(x + 1, 9, 12, bow);
                }
            }
            if (rank < 5) return;
            // The arms: a shield with the trade's colour under a crown, between two gilt branches.
            const int m = RoomW / 2;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 9; i++)
                {
                    int x = m + s * (9 + i), y = 9 - i / 2 + (i > 6 ? 1 : 0);
                    c.Set(x, y, Gilt);
                    c.Set(x, y - 1 - i % 2, i % 2 == 0 ? GiltL : GiltD);
                    c.Set(x, y + 1, GiltD);
                }
            var field = AwningColours[role switch { VillagerRole.Baker => 0, VillagerRole.Smith => 1, VillagerRole.Florist => 2, VillagerRole.Fisher => 3, VillagerRole.Butcher => 5, VillagerRole.Seeds => 6, _ => 4 }].Stripe;
            c.Poly(Outline, new Vector2(m - 7.5f, 4), new Vector2(m + 8.5f, 4), new Vector2(m + 8, 11), new Vector2(m + 0.5f, 17), new Vector2(m - 7, 11));
            c.Poly(Gilt, new Vector2(m - 6, 5), new Vector2(m + 7, 5), new Vector2(m + 6.6f, 10.6f), new Vector2(m + 0.5f, 15.6f), new Vector2(m - 5.6f, 10.6f));
            c.Poly(field, new Vector2(m - 4.4f, 6.4f), new Vector2(m + 5.4f, 6.4f), new Vector2(m + 5.2f, 10), new Vector2(m + 0.5f, 14), new Vector2(m - 4.2f, 10));
            TinyStar(c, m - 1, 8, GiltL, Gilt);
            c.Rect(m - 6, 0, 13, 5, Outline);
            c.HLine(m - 5, m + 5, 3, GiltD);
            c.HLine(m - 5, m + 5, 2, GiltL);
            foreach (int x in new[] { m - 5, m - 2, m, m + 3, m + 5 }) c.Set(x, 1, GiltL);
            c.Set(m, 0, Hex(0xE0384A));
        }

        /// <summary>A case on a turned foot: the wood, the brass and the cushion. What's in it, and the glass, go on top.</summary>
        internal static Canvas Showcase()
        {
            var c = new Canvas(18, 30);
            // The back of the glass box.
            c.Rect(1, 1, 16, 19, Hex(0x3A4A5E));
            for (int y = 2; y < 19; y++) c.HLine(2, 15, y, Hex(0x5E7A94).Mix(Hex(0xC4DCEA), (y - 2) / 20f));
            // The cushion.
            c.Ellipse(9, 18, 6.5f, 2.4f, Hex(0x7A1422));
            c.Ellipse(9, 17.4f, 6, 1.8f, Hex(0xC02A3C));
            c.HLine(5, 11, 16, Hex(0xE0606C));
            // The stand.
            c.Rect(0, 20, 18, 3, Hex(0x7A4A2A));
            c.HLine(0, 17, 20, Gilt);
            c.HLine(0, 17, 22, Hex(0x4A2A18));
            c.Rect(2, 23, 14, 5, Hex(0x5E3820));
            c.VLine(2, 23, 27, Hex(0x8A5A38));
            c.Rect(5, 24, 8, 3, Hex(0x7A4A2A));
            c.Set(9, 25, Gilt);
            c.Rect(1, 28, 16, 2, Hex(0x4A2A18));
            c.HLine(1, 16, 28, Hex(0x7A4A2A));
            return c;
        }

        internal static Canvas ShowcaseGlass()
        {
            var c = new Canvas(18, 30);
            c.HLine(1, 16, 0, GiltL);
            c.HLine(1, 16, 1, GiltD);
            foreach (int x in new[] { 1, 16 }) c.VLine(x, 1, 19, x == 1 ? Gilt : GiltD);
            c.Line(3, 9, 7, 3, new Color(255, 255, 255, 110));
            c.Line(3, 11, 8, 3, new Color(255, 255, 255, 70));
            c.Line(12, 18, 15, 14, new Color(255, 255, 255, 60));
            return c;
        }
    }
}
