using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What each trade needs in its shop: see <see cref="Sprites.BuildShopFittings"/> for which is which.</summary>
public static partial class Sprites
{
    static partial class Shop
    {
        // ───────────────────────── The bakery ─────────────────────────

        /// <summary>A clay bread oven on a brick base, its chimney going up the wall, the fire at the back of its mouth and loaves in front of it.</summary>
        internal static Canvas BreadOven(int f)
        {
            var c = new Canvas(48, 62);
            Color clay = Hex(0xD6AE84), clayL = Hex(0xEFD0A8), clayD = Hex(0xA87E5A);
            c.Rect(19, 1, 11, 18, Brick);
            Bricks(c, 19, 1, 11, 18, 401);
            Face(c, 19, 1, 11, 18, false);
            // The dome.
            for (int y = 12; y < 44; y++)
                for (int x = 2; x < 46; x++)
                {
                    float dx = (x + 0.5f - 24) / 22f, dy = (y + 0.5f - 34) / 22f;
                    if (y < 34 ? dx * dx + dy * dy > 1 : MathF.Abs(dx) > 1) continue;
                    float l = -(dx * 0.7f + (y < 34 ? dy : 0) * 0.75f) + (H(x / 2, y / 2, 403) - 0.5f) * 0.14f;
                    c.Set(x, y, l > 0.52f ? clayL : l > 0.05f ? Lit(clay, 1.08f) : l > -0.35f ? clay : clayD);
                }
            // Its mouth: an arch of bricks, dark inside, the fire at the back.
            for (int y = 20; y < 44; y++)
                for (int x = 10; x < 38; x++)
                {
                    float dx = x + 0.5f - 24, dy = Math.Min(0, y + 0.5f - 35), d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < 9.5f)
                    {
                        float heat = 1 - MathF.Sqrt(dx * dx + (y - 39) * (y - 39)) / 13f + (H(x, y + f * 7, 405) - 0.5f) * 0.35f;
                        c.Set(x, y, heat > 0.78f ? FlameL : heat > 0.55f ? FlameM : heat > 0.3f ? FlameD : heat > 0.1f ? Hex(0x7A2A18) : Hex(0x2A1414));
                    }
                    else if (d < 13)
                    {
                        float turn = MathF.Atan2(dy, dx);
                        bool joint = dy < 0 ? (int)MathF.Floor(turn * 7) % 2 == 0 && d > 10.4f && H((int)MathF.Floor(turn * 7), 1, 407) < 0.8f : y % 4 == 3;
                        c.Set(x, y, joint ? Hex(0x8A3E30) : dx < 0 ? Hex(0xC66A50) : Hex(0xA84E3C));
                    }
                }
            // Loaves baking, dark against the fire.
            c.Ellipse(20, 41.5f, 3.4f, 2.2f, Hex(0x8A4A1E)); c.HLine(18, 21, 40, Hex(0xE09A48));
            c.Ellipse(28, 41.5f, 3.4f, 2.2f, Hex(0x7A4018)); c.HLine(26, 29, 40, Hex(0xD08A3C));
            // The slab, the brick base, and logs in the hole under it.
            Block(c, 1, 43, 46, 4, 14, StoneLight, Brick);
            Bricks(c, 1, 48, 46, 12, 409);
            Face(c, 1, 47, 46, 14);
            c.Rect(14, 51, 20, 9, Hex(0x1E1412));
            foreach (var (x, y) in new[] { (17, 57), (22, 57), (27, 57), (31, 57), (19, 53), (24, 53), (29, 53) })
            {
                c.Ellipse(x + 0.5f, y + 0.5f, 2.3f, 2, WoodDark);
                c.Ellipse(x + 0.5f, y + 0.5f, 1.6f, 1.3f, Hex(0xC8A070));
                c.Set(x, y, Hex(0x9C7448));
            }
            // The iron door, swung open, and the peel leaning by it.
            c.Ellipse(41, 38, 2.6f, 5, IronLo); c.Ellipse(40.4f, 37.5f, 1.8f, 4, Iron); c.Set(40, 35, IronHi);
            c.Line(4, 60, 5, 24, WoodLight, 1); c.Line(5, 60, 6, 24, Wood, 1);
            c.Rect(3, 15, 6, 10, WoodHi); c.VLine(3, 16, 24, Lit(WoodHi, 1.2f)); c.VLine(8, 16, 24, WoodLight); c.HLine(4, 7, 14, WoodHi);
            return c;
        }

        internal static Canvas BreadRack(int look)
        {
            var c = new Canvas(32, 46);
            var s = Case(c, 1, 1, 30, 44, Oak, 3);
            // Each shelf has a cloth under the loaves.
            foreach (int b in s) { c.HLine(3, 28, b, Hex(0xE8DCC4)); for (int x = 4; x < 28; x += 4) c.Set(x, b, Hex(0xD0584A)); }
            if (look == 0)
            {
                RoundLoaf(c, 3, s[0] - 1); RoundLoaf(c, 12, s[0] - 1, 8, false); RoundLoaf(c, 20, s[0] - 1);
                for (int i = 0; i < 5; i++) { c.Ball(5.5f + i * 5, s[1] - 2.5f, 2.6f, 3.2f, CrustL, Crust, CrustD); c.Set(5 + i * 5, s[1] - 4, Flour); }
                LongLoaf(c, 4, s[1] - 5, 22);
                for (int i = 0; i < 5; i++) Bun(c, 3 + i * 5, s[2] - 1);
                for (int i = 0; i < 4; i++) Bun(c, 5 + i * 5, s[2] - 4, Hex(0xF0C878));
            }
            else
            {
                LongLoaf(c, 3, s[0] - 1, 14); LongLoaf(c, 5, s[0] - 4, 13); RoundLoaf(c, 19, s[0] - 1, 10);
                // Rings, a hedgehog loaf, and a plaited one.
                foreach (int x in new[] { 6, 12 }) { c.Ball(x, s[1] - 2.5f, 3, 2.8f, CrustL, Crust, CrustD); c.Set(x - 1, s[1] - 3, OakD); c.Set(x, s[1] - 3, OakD); }
                c.Ball(22, s[1] - 2.5f, 5.4f, 3.6f, CrustL, Crust, CrustD);
                foreach (var (x, y) in new[] { (19, 5), (21, 6), (23, 6), (25, 5), (20, 3), (23, 4), (26, 3) }) c.Set(x, s[1] - y, CrustD);
                c.Set(17, s[1] - 2, Hex(0x2A1A12)); c.Set(16, s[1] - 1, Hex(0x2A1A12)); c.Set(18, s[1] - 4, Hex(0x2A1A12));
                for (int i = 0; i < 7; i++) c.Ball(4.5f + i * 2, s[2] - 2 - i % 2, 1.9f, 1.9f, CrustL, Crust, CrustD);
                RoundLoaf(c, 19, s[2] - 1, 9);
            }
            return c;
        }

        internal static Canvas KneadTable()
        {
            var c = new Canvas(32, 34);
            foreach (int x in new[] { 2, 27 }) { c.Rect(x, 22, 3, 11, Wood); c.VLine(x, 22, 32, WoodLight); c.VLine(x + 2, 22, 32, WoodDark); }
            c.Rect(5, 28, 22, 2, WoodDark); c.HLine(5, 26, 28, Wood);
            c.Ball(12, 26, 4, 3, Hex(0x8AB0C8), Hex(0x5E88A4), Hex(0x3E6480));    // a bowl under the table
            Block(c, 1, 11, 30, 9, 3, WoodHi, WoodLight);
            Grain(c, 1, 11, 30, 8, 411, 0.25f);
            for (int y = 12; y < 19; y++) for (int x = 2; x < 30; x++) if (H(x, y, 413) < 0.5f - MathF.Abs(x - 18) * 0.03f) c.Set(x, y, Flour);
            // Dough under a checked cloth, a rolling pin, eggs and a jug.
            c.Ball(8, 12, 5.4f, 4.6f, White, Hex(0xE8E0D2), Hex(0xC2B8A6));
            for (int y = 7; y < 15; y++) for (int x = 3; x < 14; x++) if (c.Get(x, y).A > 0 && (x % 4 == 0 || y % 4 == 1)) c.Tint(x, y, Lit(Hex(0x6A9AC8), y > 13 ? 0.9f : 1.1f));
            c.Ball(19, 15.5f, 4, 2.4f, Hex(0xF8EED6), Hex(0xEADDBE), Hex(0xCDBB94));
            c.HLine(15, 27, 18, WoodLight); c.HLine(15, 27, 17, Hex(0xD9A870)); c.Set(13, 18, WoodDark); c.Set(14, 18, WoodDark); c.Set(28, 18, WoodDark); c.Set(29, 18, WoodDark);
            c.Rect(24, 8, 5, 6, White); c.VLine(28, 8, 13, WhiteD); c.HLine(24, 28, 10, Hex(0x6A9AC8)); c.Set(29, 10, WhiteD); c.Set(29, 11, WhiteD);
            return c;
        }

        static void SackOf(Canvas c, int x, int b, int w, int h, Color? open, int seed)
        {
            for (int yy = 0; yy < h; yy++)
            {
                float t = yy / (float)h;
                float half = w / 2f * (0.8f + 0.2f * MathF.Sin(t * MathF.PI * 0.9f));
                for (int xx = 0; xx < w; xx++)
                {
                    float d = xx + 0.5f - w / 2f;
                    if (MathF.Abs(d) > half) continue;
                    c.Set(x + xx, b - h + 1 + yy, d < -half * 0.4f ? SackL : d > half * 0.45f ? SackD : H(x + xx, yy, seed) < 0.12f ? Lit(Sack, 0.9f) : Sack);
                }
            }
            if (open is { } fill)
            {
                // Its neck rolled down round what's in it.
                c.Ellipse(x + w / 2f, b - h + 1.5f, w / 2f, 2.6f, SackL);
                c.Ellipse(x + w / 2f, b - h + 1.2f, w / 2f - 1.4f, 1.8f, Lit(fill, 0.8f));
                c.Ellipse(x + w / 2f, b - h + 0.4f, w / 2f - 2, 1.6f, fill);
            }
            else
            {
                c.Rect(x + w / 2 - 1, b - h - 2, 3, 3, Sack);
                c.HLine(x + w / 2 - 1, x + w / 2 + 1, b - h, Hex(0x8C4A30));
                c.Set(x + w / 2 - 2, b - h - 3, SackL); c.Set(x + w / 2 + 2, b - h - 3, SackD); c.Set(x + w / 2, b - h - 3, Sack);
            }
        }

        internal static Canvas FlourSacks(int look)
        {
            var c = new Canvas(16, 26);
            if (look == 0)
            {
                SackOf(c, 5, 19, 10, 13, null, 415);
                SackOf(c, 1, 24, 11, 12, Flour, 417);
                c.Line(8, 12, 12, 8, WoodLight); c.Rect(5, 11, 3, 2, WoodHi);          // the scoop
                c.VLine(6, 18, 21, Hex(0x8A6A30)); c.Set(5, 18, Hex(0xC8983A)); c.Set(7, 18, Hex(0xC8983A)); c.Set(5, 20, Hex(0xC8983A)); c.Set(7, 20, Hex(0xC8983A));
            }
            else
            {
                SackOf(c, 1, 17, 10, 11, null, 419);
                SackOf(c, 4, 24, 11, 14, null, 421);
                c.VLine(9, 16, 20, Hex(0x8A6A30)); c.Set(8, 16, Hex(0xC8983A)); c.Set(10, 16, Hex(0xC8983A)); c.Set(8, 18, Hex(0xC8983A)); c.Set(10, 18, Hex(0xC8983A));
            }
            for (int x = 1; x < 15; x++) if (H(x, look, 423) < 0.45f) c.Set(x, 24, Flour);
            return c;
        }

        /// <summary>Cakes in a brass-edged glass case on a painted stand.</summary>
        internal static Canvas CakeCase()
        {
            var c = new Canvas(32, 46);
            Block(c, 1, 29, 30, 3, 13, Cream, Hex(0xE2A8A0));
            Panel(c, 4, 35, 11, 7, 1.05f); Panel(c, 17, 35, 11, 7, 1.05f);
            c.HLine(1, 30, 33, White);
            c.Rect(2, 4, 28, 26, Pane);
            for (int y = 4; y < 30; y++) for (int x = 2; x < 30; x++) if (x > 25 || y < 7) c.Set(x, y, Lit(PaneD, 1.08f));
            c.HLine(3, 28, 17, WhiteD); c.HLine(3, 28, 16, PaneHi);
            Cake(c, 5, 15, 9, 7, Hex(0xF4C8D2), White, Hex(0xD83A4A));
            Cake(c, 18, 15, 9, 6, Hex(0x6E3E24), Hex(0x8E5636), Hex(0xF6E8D0));
            Cake(c, 4, 28, 12, 8, Hex(0xF2DFA8), Hex(0xFBF6E8), Hex(0xE8862E));
            Cake(c, 19, 28, 8, 6, Hex(0xE8D0E8), Hex(0xB890D8), Hex(0x6A3A9A));
            // The glass: brass at its edges, a slant of light across it.
            c.HLine(1, 30, 3, BrassHi); c.HLine(1, 30, 4, BrassLo);
            c.VLine(1, 3, 29, BrassHi); c.VLine(30, 3, 29, BrassLo);
            for (int i = 0; i < 16; i++) { Shade(c, 4 + i / 2, 24 - i, 1.35f); Shade(c, 5 + i / 2, 24 - i, 1.35f); Shade(c, 22 + i / 3, 14 - i / 2, 1.25f); }
            c.Ellipse(16, 2, 2, 1.4f, Brass); c.Set(15, 1, BrassHi);
            return c;
        }

        internal static Canvas BreadBasket(int look)
        {
            var c = new Canvas(16, 30);
            // Long loaves standing up in it.
            foreach (var (x, top, lean) in look == 0 ? new[] { (3, 4, -1), (6, 2, 0), (9, 3, 0), (12, 6, 1) } : new[] { (4, 5, -1), (7, 3, 0), (11, 2, 1) })
                for (int y = top; y < 20; y++)
                {
                    int ox = x + (lean * (20 - y)) / 8;
                    c.Set(ox, y, CrustL); c.Set(ox + 1, y, y % 4 == 1 ? Flour : Crust); c.Set(ox + 2, y, CrustD);
                }
            for (int y = 16; y < 29; y++)
                for (int x = 1; x < 15; x++)
                {
                    int pull = y > 25 ? 2 : y > 21 ? 1 : 0;
                    if (x < 1 + pull || x > 14 - pull) continue;
                    var col = (x / 2 + y / 2) % 2 == 0 ? WickerL : Wicker;
                    c.Set(x, y, x > 11 ? Lit(col, 0.74f) : x < 4 ? Lit(col, 1.12f) : col);
                }
            c.HLine(1, 14, 16, Lit(WickerL, 1.15f)); c.HLine(1, 14, 17, WickerD); c.HLine(3, 12, 28, WickerD);
            return c;
        }

        // ───────────────────────── The smithy ─────────────────────────

        /// <summary>A stone hearth heaped with glowing coals under an iron hood, the bellows at its side.</summary>
        internal static Canvas Forge(int f)
        {
            var c = new Canvas(48, 62);
            // The flue and the hood.
            c.Rect(12, 1, 12, 14, StoneDark);
            for (int y = 1; y < 15; y++) for (int x = 12; x < 24; x++) c.Set(x, y, Stone);
            Bevel(c, 12, 1, 12, 14, 6, 4, 431);
            Face(c, 12, 1, 12, 14, false);
            for (int y = 14; y < 28; y++)
            {
                float t = (y - 14) / 13f;
                int x0 = (int)(11 - t * 9), x1 = (int)(24 + t * 9);
                for (int x = x0; x <= x1; x++)
                {
                    float k = (x - x0) / (float)(x1 - x0);
                    c.Set(x, y, k < 0.12f ? IronHi : k < 0.5f ? Lit(Iron, 1.08f) : k > 0.88f ? IronLo : Iron);
                }
            }
            c.HLine(2, 33, 27, IronHi); c.HLine(2, 33, 28, IronLo);
            for (int x = 5; x < 33; x += 7) c.Set(x, 25, MetalLight);
            // The back wall of the hearth, lit by the coals.
            for (int y = 29; y < 40; y++)
                for (int x = 3; x < 33; x++)
                {
                    float d = MathF.Abs(x + 0.5f - 18) / 15f + (40 - y) / 16f + (H(x, y + f * 5, 433) - 0.5f) * 0.2f;
                    c.Set(x, y, d < 0.45f ? Hex(0xD8622A) : d < 0.75f ? Hex(0x9A3E22) : d < 1.05f ? Hex(0x5A2A20) : Hex(0x32201F));
                }
            // The hearth of stone, and the coals heaped on it.
            Block(c, 1, 38, 34, 5, 18, StoneLight, Stone);
            Bevel(c, 1, 43, 34, 18, 8, 5, 435);
            Face(c, 1, 43, 34, 18);
            for (int y = 32; y < 43; y++)
                for (int x = 5; x < 31; x++)
                {
                    float dx = (x + 0.5f - 18) / 13f, dy = (y + 0.5f - 40) / (y < 40 ? 7f : 3f), d = dx * dx + dy * dy;
                    if (d > 1) continue;
                    float n = H(x / 2, y / 2, 437) * 0.7f + H(x, y + f * 11, 439) * 0.3f;
                    float heat = (1 - d) * 0.75f + n * 0.55f;
                    c.Set(x, y, heat > 0.95f ? FlameL : heat > 0.72f ? FlameM : heat > 0.52f ? FlameD : heat > 0.36f ? Hex(0x9A2E1A) : Hex(0x38242A));
                }
            PaintFlame(c, 14, 36, 0.7f, f);
            PaintFlame(c, 21, 35, 0.85f, 1 - f);
            // An iron in the fire, white-hot at its tip, and tongs on the front.
            c.Line(28, 41, 36, 36, Iron); c.Line(24, 42, 27, 41, FlameL);
            c.VLine(6, 45, 55, IronHi); c.VLine(9, 45, 55, IronLo); c.Set(7, 49, IronHi); c.Set(8, 49, IronLo); c.HLine(5, 10, 44, IronLo);
            c.VLine(28, 45, 57, WoodLight); c.Rect(26, 56, 5, 3, Iron);
            // The bellows on its stand: boards, leather in folds, and the nozzle.
            int puff = f;
            c.Rect(38, 48, 2, 12, WoodDark); c.Rect(44, 48, 2, 12, WoodDark); c.HLine(37, 46, 53, Wood);
            c.HLine(36, 46, 47, WoodDark); c.HLine(36, 46, 46, Wood);
            for (int y = 38 + puff; y < 46; y++)
            {
                int half = 3 + (y - 38) / 2;
                for (int x = 42 - half; x <= 41 + half && x < 47; x++) c.Set(x, y, y % 2 == 0 ? Leather : LeatherL);
            }
            c.HLine(37, 46, 37 + puff, WoodHi); c.HLine(37, 46, 38 + puff, WoodDark);
            c.HLine(34, 38, 45, IronHi); c.HLine(34, 38, 46, IronLo);
            return c;
        }

        internal static Canvas Anvil()
        {
            var c = new Canvas(18, 23);
            // The stump, its rings showing.
            c.Rect(4, 13, 10, 8, Wood); c.VLine(4, 13, 20, WoodLight); c.VLine(5, 13, 20, WoodLight); c.VLine(13, 13, 20, WoodDark); c.VLine(12, 13, 20, WoodDark);
            c.Ellipse(9, 21, 5, 1.4f, WoodDark);
            c.Ellipse(9, 13, 5, 1.8f, Hex(0xC8A070));
            c.HLine(4, 13, 17, Iron);
            // The anvil: its horn to the left.
            c.Rect(5, 9, 8, 4, Iron); c.Rect(6, 7, 6, 3, IronLo); c.HLine(5, 12, 12, IronLo); c.VLine(5, 10, 12, IronHi);
            c.Rect(4, 3, 12, 4, Iron); c.HLine(4, 15, 3, MetalLight); c.HLine(4, 15, 4, Metal); c.HLine(4, 15, 6, IronLo);
            c.HLine(1, 3, 4, Metal); c.HLine(2, 3, 5, Iron); c.Set(3, 3, MetalLight); c.Set(14, 4, IronLo);
            // A shoe half made on it, still red.
            c.Set(7, 2, FlameM); c.Set(8, 1, FlameL); c.Set(9, 1, FlameL); c.Set(10, 2, FlameM); c.Set(7, 3, FlameD); c.Set(10, 3, FlameD);
            return c;
        }

        internal static Canvas QuenchTub()
        {
            var c = new Canvas(16, 24);
            Barrel(c, 1, 9, 14, 14, Oak, Hex(0x24384E));
            c.HLine(4, 7, 10, Hex(0x6A94B4)); c.Set(9, 11, Hex(0x4A7496));
            // A blade cooling, its hilt out of the water.
            c.VLine(11, 4, 9, Metal); c.VLine(10, 5, 9, MetalLight); c.HLine(8, 13, 4, BrassLo); c.HLine(8, 12, 3, Brass); c.VLine(11, 1, 2, Leather); c.VLine(10, 1, 2, LeatherL);
            return c;
        }

        internal static Canvas ToolRack(int look)
        {
            var c = new Canvas(32, 48);
            // Two posts, a board between them, a shelf below with odds and ends.
            foreach (int x in new[] { 1, 28 }) { c.Rect(x, 2, 3, 45, Oak); c.VLine(x, 2, 46, OakL); c.VLine(x + 2, 2, 46, OakD); }
            c.Rect(4, 5, 24, 5, Oak); c.HLine(4, 27, 5, OakL); c.HLine(4, 27, 9, OakD);
            c.Rect(4, 10, 24, 20, Hex(0x3A2A22)); for (int x = 9; x < 28; x += 6) c.VLine(x, 10, 29, Hex(0x2C1F1A));
            c.HLine(4, 27, 10, Hex(0x241914));
            foreach (int x in new[] { 7, 12, 17, 22, 26 }) c.Set(x, 8, MetalLight);
            if (look == 0)
            {
                // Hammers big and small, tongs, and the outline where one is missing.
                c.VLine(7, 9, 26, WoodLight); c.Rect(4, 9, 7, 4, Iron); c.HLine(4, 10, 9, IronHi);
                c.VLine(12, 9, 24, WoodHi); c.Rect(11, 9, 4, 3, Metal); c.HLine(11, 14, 9, MetalLight);
                c.VLine(16, 10, 28, IronHi); c.VLine(19, 10, 28, Iron); c.Set(17, 14, IronHi); c.Set(18, 14, Iron); c.HLine(16, 19, 9, Metal);
                foreach (var (x, y) in new[] { (22, 10), (24, 10), (26, 10), (22, 13), (26, 13), (24, 15), (24, 18), (24, 21), (24, 24) }) c.Set(x, y, Hex(0xCDB890));
            }
            else
            {
                // A saw, chisels, a file, a coil of chain.
                c.Rect(5, 10, 4, 5, WoodLight); c.Set(6, 12, Hex(0x3A2A22)); for (int y = 15; y < 28; y++) { c.HLine(5, 8 - (y - 15) / 5, y, y % 2 == 0 ? MetalLight : Metal); }
                foreach (int x in new[] { 12, 15, 18 }) { c.Rect(x, 9, 2, 6, x == 15 ? Hex(0xB5452F) : WoodLight); c.VLine(x, 15, 22, MetalLight); c.VLine(x + 1, 15, 22, MetalDark); }
                for (int i = 0; i < 16; i++) c.Set(22 + (int)(3 + 2.6f * MathF.Sin(i * 0.4f + 4)), 10 + i, i % 2 == 0 ? Metal : IronHi);
                for (int i = 0; i < 16; i++) c.Set(24 + (int)(1 + 1.8f * MathF.Sin(i * 0.4f)), 10 + i, i % 2 == 0 ? MetalDark : Iron);
            }
            Block(c, 1, 31, 30, 4, 3, WoodLight, Wood);
            c.Rect(4, 38, 24, 8, Hex(0x2C1F1A));
            // A box of nails, a rag, a pail.
            Block(c, 4, 26, 9, 3, 5, WoodHi, WoodLight); for (int x = 5; x < 12; x++) c.Set(x, 26 + x % 2, x % 3 == 0 ? MetalLight : MetalDark);
            c.Rect(19, 28, 8, 5, Hex(0x9A3A30)); c.HLine(19, 26, 28, Hex(0xC05A48));
            c.Rect(6, 38, 9, 8, Metal); c.VLine(6, 38, 45, MetalLight); c.VLine(14, 38, 45, MetalDark); c.HLine(6, 14, 38, IronLo);
            for (int i = 0; i < 3; i++) { c.HLine(18, 27, 45 - i * 2, i % 2 == 0 ? Copper : Metal); c.HLine(18, 27, 44 - i * 2, i % 2 == 0 ? CopperLight : MetalLight); }
            return c;
        }

        internal static Canvas CoalBin()
        {
            var c = new Canvas(16, 26);
            for (int y = 5; y < 15; y++)
                for (int x = 1; x < 15; x++)
                {
                    float dx = (x + 0.5f - 7.5f) / 7f, dy = (y - 15) / 9f;
                    if (dx * dx + dy * dy > 1) continue;
                    float n = H(x / 2, y / 2, 441);
                    c.Set(x, y, n < 0.3f ? Hex(0x1E1C24) : n > 0.8f ? Hex(0x5A5866) : Hex(0x33313C));
                    if (H(x, y, 443) < 0.06f) c.Set(x, y, Hex(0x8E8C9C));
                }
            Block(c, 1, 14, 14, 1, 10, WoodLight, Wood);
            for (int y = 18; y < 25; y += 3) c.HLine(1, 14, y, WoodDark);
            c.VLine(2, 15, 24, IronHi); c.VLine(13, 15, 24, IronLo);
            c.Line(11, 9, 14, 1, WoodLight); c.Line(12, 9, 15, 1, WoodDark); c.Rect(8, 8, 5, 4, Iron); c.HLine(8, 12, 8, IronHi);
            return c;
        }

        internal static Canvas IngotPile(int look)
        {
            var c = new Canvas(16, 22);
            c.Rect(1, 18, 14, 3, WoodDark); c.HLine(1, 14, 18, Wood); foreach (int x in new[] { 1, 7, 13 }) c.Rect(x, 19, 2, 2, Wood);
            void Bar(int x, int y, Color col)
            {
                c.Rect(x, y, 6, 3, col); c.HLine(x + 1, x + 4, y - 1, Lit(col, 1.4f)); c.HLine(x, x + 5, y, Lit(col, 1.18f)); c.HLine(x, x + 5, y + 2, Lit(col, 0.62f)); c.VLine(x + 5, y, y + 2, Lit(col, 0.74f));
            }
            var steel = Hex(0xA8B0BE);
            if (look == 0) { Bar(1, 15, Copper); Bar(8, 15, Copper); Bar(1, 11, steel); Bar(8, 11, Copper); Bar(4, 7, steel); Bar(5, 3, GoldM); }
            else { Bar(1, 15, steel); Bar(8, 15, steel); Bar(1, 11, steel); Bar(8, 11, steel); Bar(3, 7, Copper); }
            return c;
        }

        internal static Canvas Grindstone()
        {
            var c = new Canvas(18, 26);
            c.Line(3, 24, 7, 11, WoodDark, 2); c.Line(15, 24, 11, 11, WoodDark, 2);
            c.Ball(9, 10, 7, 7.4f, StoneHi, StoneLight, Stone, 0.4f, -0.4f);
            c.Ellipse(9, 10, 5.4f, 5.8f, Lit(StoneLight, 0.94f)); c.Ellipse(9, 10, 1.8f, 1.8f, IronLo); c.Set(8, 9, IronHi);
            c.Line(9, 10, 14, 13, Iron); c.Rect(14, 13, 3, 2, WoodHi);
            c.Line(2, 24, 6, 12, Wood); c.Line(16, 24, 12, 12, Wood); c.HLine(4, 14, 20, Wood); c.HLine(4, 14, 21, WoodDark);
            c.Rect(5, 17, 8, 3, Metal); c.HLine(5, 12, 17, Hex(0x5A86A4)); c.VLine(5, 17, 19, MetalLight);
            return c;
        }

        /// <summary>A suit of mail on its stand, with a helmet, a tabard and a shield.</summary>
        internal static Canvas ArmourStand(int look)
        {
            var c = new Canvas(18, 42);
            var cloth = look == 0 ? Hex(0xA8323A) : Hex(0x3A5EA8);
            c.Rect(8, 32, 2, 7, WoodDark); c.HLine(4, 13, 39, Wood); c.HLine(4, 13, 40, WoodDark);
            // The coat: rings of mail, the tabard over it.
            for (int y = 14; y < 34; y++)
            {
                int half = y < 17 ? 7 : y < 24 ? 5 : 6;
                for (int x = 9 - half; x < 9 + half; x++) c.Set(x, y, (x + y) % 2 == 0 ? (x < 6 ? MetalLight : Metal) : x > 12 ? IronLo : MetalDark);
            }
            c.Rect(6, 15, 6, 18, cloth); c.VLine(6, 15, 32, Lit(cloth, 1.3f)); c.VLine(11, 15, 32, Lit(cloth, 0.7f)); c.HLine(4, 13, 25, Leather); c.Set(8, 25, GoldM); c.Set(9, 25, GoldL);
            c.Set(8, 19, GoldL); c.Set(9, 19, GoldM); c.Set(7, 20, GoldM); c.Set(10, 20, GoldM); c.Set(8, 21, GoldM); c.Set(9, 21, GoldD);
            // The helmet, with a plume.
            c.Ball(9, 9, 4.6f, 4.8f, MetalLight, Metal, MetalDark); c.Rect(5, 9, 8, 5, Metal); c.VLine(5, 9, 13, MetalLight); c.VLine(12, 9, 13, MetalDark);
            c.HLine(6, 11, 10, IronLo); c.VLine(8, 10, 13, IronLo); c.VLine(9, 5, 9, MetalLight);
            c.Ellipse(11, 4, 3.6f, 2.4f, cloth); c.HLine(9, 12, 2, Lit(cloth, 1.35f)); c.Set(14, 5, Lit(cloth, 0.7f)); c.Set(14, 6, cloth);
            // The shield leaning at its foot.
            c.Poly(cloth, new Vector2(1, 26), new Vector2(8, 26), new Vector2(8, 33), new Vector2(4.5f, 38), new Vector2(1, 33));
            c.HLine(1, 7, 26, MetalLight); c.VLine(1, 26, 33, MetalLight); c.VLine(4, 27, 36, GoldM); c.HLine(2, 7, 30, GoldM); c.VLine(7, 27, 33, MetalDark);
            return c;
        }

        internal static Canvas SwordBarrel()
        {
            var c = new Canvas(16, 32);
            void Hilt(int x, int top, Color grip, Color guard, int lean)
            {
                for (int y = top + 5; y < 20; y++) { c.Set(x + (y - top) * lean / 9, y, MetalLight); c.Set(x + 1 + (y - top) * lean / 9, y, MetalDark); }
                c.HLine(x - 2, x + 3, top + 4, guard); c.Set(x - 2, top + 4, Lit(guard, 1.3f));
                c.VLine(x, top + 1, top + 3, grip); c.VLine(x + 1, top + 1, top + 3, Lit(grip, 0.7f)); c.Set(x, top, guard); c.Set(x + 1, top, guard);
            }
            Hilt(4, 4, Hex(0xA83A30), Brass, 0); Hilt(11, 3, Hex(0x3A5EA8), Metal, 0); Hilt(7, 1, Leather, GoldM, 0);
            // An axe among them.
            c.VLine(13, 8, 20, WoodLight); c.Rect(12, 7, 3, 5, Metal); c.VLine(14, 6, 12, MetalLight);
            Barrel(c, 1, 17, 14, 14, Wood, IronLo);
            c.Rect(3, 23, 9, 4, Cream); c.HLine(4, 10, 24, Hex(0x8A3A30)); c.HLine(5, 9, 26, Hex(0x8A3A30));
            return c;
        }

        internal static Canvas WeaponTable()
        {
            var c = new Canvas(32, 28);
            foreach (int x in new[] { 3, 26 }) c.Rect(x, 20, 3, 7, WoodDark);
            Block(c, 1, 5, 30, 12, 5, Hex(0xA8323A), Hex(0x8A2630));
            for (int x = 1; x < 31; x++) { if (x % 4 == 1) c.VLine(x, 17, 21, Hex(0x6E1C26)); c.Set(x, 21, x % 2 == 0 ? GoldM : Hex(0x8A2630)); }
            void Blade(int y, Color grip, Color guard)
            {
                c.HLine(11, 27, y, MetalLight); c.HLine(11, 26, y + 1, Metal); c.Set(28, y, MetalLight);
                c.VLine(10, y - 1, y + 2, guard); c.HLine(6, 9, y, grip); c.HLine(6, 9, y + 1, Lit(grip, 0.7f)); c.Set(5, y, guard); c.Set(5, y + 1, guard);
            }
            Blade(7, Hex(0x3A5EA8), Metal); Blade(11, Leather, GoldM); c.HLine(14, 24, 11, Color.White);
            c.HLine(4, 15, 15, WoodHi); c.Rect(15, 13, 5, 3, Metal); c.HLine(15, 19, 13, MetalLight); c.Set(20, 14, MetalLight);
            return c;
        }

        // ───────────────────────── The flower shop ─────────────────────────

        /// <summary>Three steps of pots, the tallest at the back, in the season's colours.</summary>
        internal static Canvas FlowerStand(int season, int look)
        {
            var c = new Canvas(32, 46);
            var b = Blooms(season);
            for (int step = 0; step < 3; step++)
            {
                int y = 15 + step * 10;
                Block(c, 1, y, 30, 4, step == 2 ? 6 : 7, White, Hex(0xBFD8B4));
                for (int x = 6; x < 30; x += 8) { Shade(c, x, y + 6, 0.8f); Shade(c, x, y + 7, 0.8f); Shade(c, x, y + 8, 0.86f); }
                int pots = step == 0 ? 3 : 3 + (look + step) % 2;
                int w = 28 / pots;
                for (int i = 0; i < pots; i++)
                {
                    int px = 2 + i * w + (w - 8) / 2;
                    int k = (i * 2 + step + look * 2) % 5;
                    var pot = ((i + step + look) % 3) switch { 0 => Terra, 1 => Hex(0x6A9AC0), _ => Hex(0xE8DCC4) };
                    Potted(c, px, y + 3, pots == 4 ? 6 : 8, pot, b[k], 451 + step * 31 + i * 7 + look * 101, step == 0 ? 8 : 5);
                }
            }
            c.Rect(1, 44, 30, 1, Hex(0x7E9A74));
            return c;
        }

        internal static Canvas FlowerBucket(int season, int look)
        {
            var c = new Canvas(16, 32);
            var b = Blooms(season);
            for (int i = 0; i < 6; i++) c.Line(4 + i * 3 / 2, 21, 2 + i * 2 + (i > 2 ? 1 : 0), 9, i % 2 == 0 ? Green : GreenD);
            Leaves(c, 8, 13, 6.4f, 4.6f, 461 + look);
            foreach (var (x, y) in new[] { (4, 8), (8, 4), (12, 7), (6, 11), (10, 11), (13, 12), (3, 13), (8, 8) }) Bloom(c, x, y, b[(look * 2 + (x + y) % 2) % 5]);
            // A zinc bucket.
            for (int y = 18; y < 31; y++)
            {
                int pull = (y - 18) / 5;
                for (int x = 2 + pull; x < 14 - pull; x++) c.Set(x, y, x < 4 + pull ? MetalLight : x > 11 - pull ? MetalDark : x % 5 == 2 ? Lit(Metal, 0.94f) : Metal);
            }
            c.HLine(2, 13, 18, MetalLight); c.HLine(2, 13, 19, MetalDark); c.HLine(3, 12, 24, MetalDark); c.HLine(3, 12, 23, MetalLight);
            c.Rect(5, 25, 6, 4, Cream); c.HLine(6, 9, 26, Hex(0x5A5A5A)); c.HLine(6, 8, 28, Hex(0xB5452F));
            return c;
        }

        internal static Canvas PottingBench()
        {
            var c = new Canvas(32, 44);
            // A back with a shelf of pots.
            foreach (int x in new[] { 2, 28 }) { c.Rect(x, 4, 2, 20, Hex(0x7E9A74)); c.VLine(x, 4, 23, Hex(0xA8C49C)); }
            c.Rect(1, 13, 30, 2, Hex(0xA8C49C)); c.HLine(1, 30, 14, Hex(0x6A8460));
            foreach (var (x, h) in new[] { (4, 5), (10, 7), (16, 5) }) { Pot(c, x, 12, 6, h, Terra); if (h > 5) c.HLine(x, x + 5, 12 - 3, TerraL); }
            Potted(c, 22, 12, 6, Terra, Hex(0x7E8EE8), 471, 5);
            // The bench: soil in a heap, a trowel, seed trays under it.
            Block(c, 1, 22, 30, 8, 3, Hex(0xC0D4B4), Hex(0x8EA884));
            for (int y = 18; y < 29; y++)
                for (int x = 3; x < 18; x++)
                {
                    float dx = (x + 0.5f - 10) / 7f, dy = (y + 0.5f - 25) / (y < 25 ? 6f : 3f);
                    if (dx * dx + dy * dy > 1) continue;
                    float n = H(x, y, 473);
                    c.Set(x, y, n < 0.25f ? SoilD : n > 0.75f ? SoilL : Soil);
                }
            c.Line(13, 24, 17, 20, Metal, 2); c.Line(17, 19, 19, 17, Hex(0xB5452F), 1); c.Set(20, 16, Hex(0xB5452F));
            Pot(c, 20, 28, 8, 6, Terra); c.Rect(21, 23, 6, 1, Soil); c.VLine(24, 18, 22, Green); c.Set(23, 18, GreenL); c.Set(25, 17, GreenL); c.Set(22, 17, GreenL);
            foreach (int x in new[] { 2, 28 }) { c.Rect(x, 33, 2, 10, Hex(0x7E9A74)); c.VLine(x, 33, 42, Hex(0xA8C49C)); }
            c.Rect(4, 39, 24, 2, Hex(0x7E9A74));
            SackOf(c, 5, 39, 9, 7, Soil, 475);
            c.Rect(17, 34, 9, 5, Hex(0x5E8AA8)); c.VLine(17, 34, 38, Hex(0x8AB4CC)); c.Line(26, 35, 28, 33, Hex(0x5E8AA8)); c.HLine(18, 24, 33, Hex(0x3E6480));   // a watering can
            return c;
        }

        /// <summary>A tall plant in a glazed pot: a palm of split leaves, or a little orange tree.</summary>
        internal static Canvas TallPlant(int look)
        {
            var c = new Canvas(20, 46);
            var glaze = look == 0 ? Hex(0x4E86A8) : Hex(0xE0DCCB);
            for (int y = 32; y < 45; y++)
            {
                float t = (y - 32) / 12f;
                int half = (int)(6.4f + 1.2f * MathF.Sin(t * MathF.PI) - t * 2);
                for (int x = 10 - half; x < 10 + half; x++) c.Set(x, y, x < 10 - half / 2 ? Lit(glaze, 1.25f) : x > 9 + half / 2 ? Lit(glaze, 0.68f) : glaze);
            }
            c.HLine(4, 15, 32, Lit(glaze, 1.4f)); c.HLine(5, 14, 33, SoilD);
            if (look == 0)
            {
                foreach (var (x1, y1, bend) in new[] { (2, 16, -1), (17, 14, 1), (5, 7, -1), (14, 5, 1), (10, 2, 0), (1, 24, -1), (18, 23, 1) })
                {
                    c.Line(10, 32, (10 + x1) / 2 + bend, (32 + y1) / 2 - 3, GreenD); c.Line((10 + x1) / 2 + bend, (32 + y1) / 2 - 3, x1, y1, GreenD);
                    Leaves(c, x1 + (bend < 0 ? 1.5f : bend > 0 ? -0.5f : 0.5f), y1 + 2, 3.4f, 4.4f, 481 + x1, GreenL, Green, GreenD);
                    c.VLine(Math.Clamp(x1 + (bend < 0 ? 1 : bend > 0 ? -1 : 0), 1, 18), y1, y1 + 4, Lit(GreenL, 1.15f));
                }
            }
            else
            {
                c.Rect(9, 20, 2, 13, Wood); c.VLine(9, 20, 32, WoodLight);
                Leaves(c, 10, 12, 8.4f, 10.4f, 483, Hex(0x6AB04E), Hex(0x3F8A3E), Hex(0x25602E));
                foreach (var (x, y) in new[] { (5, 9), (11, 5), (14, 12), (8, 16), (4, 15), (12, 19) }) { c.Ball(x, y, 1.9f, 1.9f, Hex(0xFFC862), Hex(0xF09A2E), Hex(0xC06A1A)); }
            }
            return c;
        }

        // ───────────────────────── The tackle shop ─────────────────────────

        /// <summary>Half an old rowing boat stood on end, shelves across it: a lantern, shells, glass floats and a bottle with a ship in it.</summary>
        internal static Canvas BoatShelf()
        {
            var c = new Canvas(34, 62);
            float Half(int y) => y < 26 ? 15.5f * MathF.Sqrt(Math.Clamp((y - 1) / 25f, 0, 1)) : 15.5f - (y - 26) * 0.04f;
            for (int y = 1; y < 61; y++)
            {
                float h = Half(y);
                for (int x = 1; x < 33; x++)
                {
                    float d = x + 0.5f - 17, a = MathF.Abs(d);
                    if (a > h) continue;
                    bool hull = a > h - 3.2f || y < 7 || y > 58;
                    if (hull) c.Set(x, y, a > h - 1.2f ? (d < 0 ? Hex(0xF6F4EC) : Hex(0xB8B4A8)) : d < 0 ? Hex(0x4A80C4) : Hex(0x2E5A94));
                    else c.Set(x, y, (int)(x + 1) % 5 == 0 ? Hex(0x4A301E) : Hex(0x5E4028));
                }
            }
            int[] boards = { 22, 36, 49 };
            foreach (int y in boards)
            {
                int h = (int)Half(y) - 3;
                c.HLine(17 - h, 16 + h, y, WoodHi); c.HLine(17 - h, 16 + h, y + 1, Wood); c.HLine(17 - h, 16 + h, y + 2, Hex(0x38241A));
            }
            // The lantern on its hook at the top.
            c.VLine(17, 7, 9, Iron); c.Rect(14, 10, 7, 2, Iron); c.Rect(14, 19, 7, 2, IronLo); c.Rect(15, 12, 5, 7, FlameM); c.Rect(16, 13, 3, 5, FlameL); c.VLine(14, 12, 18, IronHi); c.VLine(20, 12, 18, IronLo);
            // Glass floats, a spiral shell, a starfish; a ship in a bottle; coils and a tin.
            foreach (var (x, col) in new[] { (8, Hex(0x5ABFA8)), (14, Hex(0x5A9AD8)) }) { c.Ball(x, 32, 3, 3.2f, Lit(col, 1.4f), col, Lit(col, 0.7f)); c.Set(x - 1, 30, White); }
            c.Ball(21, 33, 3, 2.4f, Hex(0xFBE4CC), Hex(0xEAB898), Hex(0xB87E62)); c.Set(24, 34, Hex(0xEAB898));
            foreach (var (x, y) in new[] { (27, 30), (25, 32), (26, 32), (27, 32), (28, 32), (29, 32), (26, 34), (28, 34), (27, 31), (27, 33) }) c.Set(x, y, Hex(0xE87A3A));
            c.Ellipse(12, 45, 5.6f, 3, Pane); c.Rect(17, 44, 4, 2, PaneD); c.Rect(21, 44, 2, 2, Hex(0xC8A070)); c.HLine(9, 14, 46, Wood); c.VLine(11, 42, 45, WoodDark); c.Rect(12, 42, 3, 3, White); c.HLine(8, 11, 42, PaneHi);
            Tin(c, 25, 48, 5, 6, Hex(0xC0483A));
            foreach (int x in new[] { 9, 24 }) { c.Ellipse(x, 56, 4.6f, 2.8f, Hex(0xB8965A)); c.Ellipse(x, 55, 4, 2, Hex(0xE8D098)); c.Ellipse(x, 55, 1.6f, 0.9f, Hex(0x5E4028)); }
            Tin(c, 15, 58, 5, 5, Hex(0x4E8A46));
            return c;
        }

        internal static Canvas RodRack(int look)
        {
            var c = new Canvas(32, 56);
            // Rods stood in a rack, a reel on each, their lines catching the light.
            Color[] woods = { Hex(0xC9853A), Hex(0x8A4A2A), Hex(0xD9B25A), Hex(0x5E7A3A), Hex(0xA8402F), Hex(0x4A6A9A) };
            for (int i = 0; i < 6; i++)
            {
                int x = 4 + i * 5, top = 2 + (i * 7 + look * 5) % 9;
                var col = woods[(i + look * 3) % 6];
                c.VLine(x, top, 48, col); c.VLine(x + 1, top + 14, 48, Lit(col, 0.68f)); c.Set(x, top, MetalLight);
                for (int y = top + 5; y < 36; y += 8) c.Set(x + 1, y, MetalLight);
                c.Rect(x, 40, 2, 9, Hex(0xD8B07A)); c.VLine(x + 1, 40, 48, Hex(0xA87E4C));
                c.Ball(x + 1.5f, 37.5f, 2.2f, 2.2f, MetalLight, Metal, MetalDark); c.Set(x + 1, 37, IronLo);
            }
            c.Rect(1, 24, 30, 3, Hex(0x5E88B0)); c.HLine(1, 30, 24, Hex(0x8AB0D0)); c.HLine(1, 30, 26, Hex(0x3E6488));
            foreach (int x in new[] { 1, 29 }) { c.Rect(x, 20, 2, 34, Hex(0x5E88B0)); c.VLine(x, 20, 53, Hex(0x8AB0D0)); }
            Block(c, 1, 47, 30, 3, 5, Hex(0x8AB0D0), Hex(0x5E88B0));
            for (int i = 0; i < 6; i++) c.Rect(4 + i * 5, 47, 2, 1, IronLo);
            return c;
        }

        /// <summary>A fish seen from its side, <paramref name="w"/> long, its tail to the right.</summary>
        static void Fish(Canvas c, int x, int y, int w, Color back, Color belly)
        {
            float h = Math.Max(2, w * 0.2f);
            c.Ellipse(x + w * 0.42f, y + 0.5f, w * 0.42f, h, back);
            for (int yy = y; yy <= y + (int)h; yy++) for (int xx = x; xx < x + (int)(w * 0.84f); xx++) if (c.Get(xx, yy) == back && yy > y) c.Set(xx, yy, belly);
            c.HLine(x + 2, x + (int)(w * 0.55f), y - (int)(h * 0.6f), Lit(back, 1.4f));
            int tx = x + (int)(w * 0.82f);
            for (int i = 0; i < 3; i++) { c.Set(tx + i, y - i, back); c.Set(tx + i, y + i, Lit(back, 0.8f)); c.Set(tx + i, y, Lit(back, 0.9f)); }
            c.Set(x + 2, y, Hex(0x1A1A22)); c.Set(x + 1, y, Lit(belly, 1.2f));
            c.VLine(x + 4, y - 1, y + 1, Lit(back, 0.7f));
        }

        internal static Canvas FishOnIce()
        {
            var c = new Canvas(32, 30);
            foreach (int x in new[] { 3, 27 }) c.Rect(x, 24, 2, 5, Hex(0x3E6488));
            Block(c, 1, 6, 30, 13, 6, Hex(0xDCEEF6), Hex(0x5E88B0));
            for (int y = 6; y < 18; y++)
                for (int x = 2; x < 30; x++)
                {
                    float n = H(x / 2, y / 2, 491);
                    c.Set(x, y, n < 0.3f ? Hex(0xB4D4E4) : n > 0.78f ? Color.White : Hex(0xDCEEF6));
                }
            Fish(c, 3, 9, 15, Hex(0x5A7E9A), Hex(0xD0DCE0)); Fish(c, 15, 12, 14, Hex(0xC87A58), Hex(0xF2D8C0)); Fish(c, 4, 15, 17, Hex(0x5E8A5A), Hex(0xDCDCA8));
            foreach (var (x, y) in new[] { (22, 7), (24, 8), (26, 7), (23, 16), (26, 17) }) { c.Set(x, y, GreenL); c.Set(x + 1, y, Green); }
            c.Ball(26, 9, 1.8f, 1.6f, Hex(0xFFF0A0), Hex(0xF2D040), Hex(0xC09A20));
            c.HLine(1, 30, 21, Hex(0x8AB0D0)); c.Rect(12, 20, 8, 4, Cream); c.HLine(13, 18, 21, Hex(0x4A5A78)); c.HLine(14, 17, 23, Hex(0xB5452F));
            return c;
        }

        internal static Canvas NetFrame()
        {
            var c = new Canvas(32, 50);
            foreach (var (x0, x1) in new[] { (3, 1), (28, 30) }) { c.Line(x0, 4, x1, 48, Wood, 1); c.Line(x0 + 1, 4, x1 + (x1 < 9 ? 1 : -1), 48, WoodLight, 1); }
            c.HLine(1, 30, 4, WoodHi); c.HLine(1, 30, 5, Wood);
            // The net, hung over the bar in a long loop.
            for (int x = 4; x < 28; x++)
            {
                int low = 34 + (int)(7 * MathF.Sin((x - 4) / 23f * MathF.PI));
                for (int y = 5; y <= low; y++)
                {
                    int sway = (int)(2 * MathF.Sin(y * 0.16f));
                    bool cord = (x + sway + y) % 5 == 0 || (x + sway - y + 200) % 5 == 0;
                    if (cord) c.Set(x, y, x < 14 ? Hex(0xD8C89A) : Hex(0xA89868));
                }
                c.Set(x, low, Hex(0xC8B47E)); c.Set(x, low + 1, Hex(0x7E6E44));
                if (x % 5 == 1) c.Ellipse(x, low + 1, 1.6f, 1.6f, x % 2 == 0 ? Hex(0xE8584E) : Hex(0xF0EADC));
            }
            // A small crab, still holding on.
            c.Ball(20, 21, 3.4f, 2.4f, Hex(0xF08A5E), Hex(0xD8502E), Hex(0x9A321C));
            c.Set(16, 19, Hex(0xD8502E)); c.Set(15, 18, Hex(0xF08A5E)); c.Set(24, 19, Hex(0xD8502E)); c.Set(25, 18, Hex(0xF08A5E));
            c.Set(19, 18, Hex(0x1A1A22)); c.Set(21, 18, Hex(0x1A1A22)); foreach (int x in new[] { 16, 17, 23, 24 }) c.Set(x, 23, Hex(0x9A321C));
            return c;
        }

        internal static Canvas FishBarrel(int f)
        {
            var c = new Canvas(16, 28);
            Barrel(c, 1, 12, 14, 15, Hex(0x5E88B0), Hex(0x2E5E7A));
            c.HLine(4, 7, 13, Hex(0x8AC0D8));
            // A tail out of the water, flicking.
            int s = f == 0 ? 0 : 1;
            c.VLine(9, 7, 12, Hex(0x6A8EAC)); c.VLine(10, 7, 12, Hex(0x4A6A88));
            c.Line(9, 7, 6 + s, 3, Hex(0x6A8EAC), 2); c.Line(10, 7, 13 + s, 3, Hex(0x4A6A88), 2);
            if (f == 1) { c.Set(4, 9, Hex(0xBFE4F2)); c.Set(13, 9, Hex(0xBFE4F2)); c.Set(6, 7, Hex(0xBFE4F2)); }
            return c;
        }

        internal static Canvas CrabPots()
        {
            var c = new Canvas(16, 30);
            void One(int y)
            {
                for (int yy = 0; yy < 12; yy++)
                {
                    int half = yy < 3 ? 4 + yy : 7;
                    for (int x = 8 - half; x < 8 + half; x++)
                    {
                        bool cord = x % 3 == 1 || yy % 3 == 2 || yy == 0 || yy == 11 || x == 8 - half || x == 7 + half;
                        c.Set(x, y + yy, cord ? (x < 6 ? WickerL : x > 11 ? WickerD : Wicker) : Hex(0x3A2A20));
                    }
                }
                c.Ellipse(8, y + 6, 2.4f, 2.4f, WickerD); c.Ellipse(8, y + 6, 1.5f, 1.5f, Hex(0x241812));
                c.HLine(6, 9, y - 1, Hex(0xE8D098));
            }
            One(3); One(17);
            return c;
        }

        internal static Canvas RopeCoil()
        {
            var c = new Canvas(16, 20);
            for (int k = 0; k < 4; k++)
            {
                int y = 16 - k * 3;
                c.Ellipse(7.5f, y, 6.6f - k * 0.3f, 2.8f, Hex(0x8E7040)); c.Ellipse(7.5f, y - 0.8f, 6.2f - k * 0.3f, 2.2f, Hex(0xCDB074));
                for (int x = 2 + k % 2; x < 14; x += 3) c.Tint(x, y + 1, Hex(0xE8D098));
            }
            c.Ellipse(7.5f, 6.4f, 3, 1.2f, Hex(0x4A3420));
            // The float, red and white with its number.
            c.Ball(12, 14, 3, 4, Hex(0xF47A6A), Hex(0xD8402E), Hex(0x962418)); c.HLine(10, 13, 14, White); c.Set(12, 9, Oak); c.Set(12, 10, Oak);
            return c;
        }

        internal static Canvas OldAnchor()
        {
            var c = new Canvas(18, 38);
            c.Ellipse(9, 4, 3, 3, IronHi); c.Ellipse(9, 4, 1.6f, 1.6f, Color.Transparent);
            c.Rect(8, 6, 3, 24, Iron); c.VLine(8, 6, 29, IronHi); c.VLine(10, 6, 29, IronLo);
            c.Rect(3, 9, 13, 2, Wood); c.HLine(3, 15, 9, WoodHi);
            for (int i = -7; i <= 7; i++) { int y = 33 - i * i / 10; c.Set(9 + i, y, i < 0 ? IronHi : Iron); c.Set(9 + i, y + 1, Iron); c.Set(9 + i, y + 2, IronLo); }
            c.Poly(Iron, new Vector2(1, 24), new Vector2(5, 28), new Vector2(1, 30)); c.Poly(IronLo, new Vector2(17, 24), new Vector2(13, 28), new Vector2(17, 30));
            // Its chain, and the rust.
            for (int i = 0; i < 9; i++) c.Set(11 + i % 2 + i / 3, 6 + i * 3, i % 2 == 0 ? Metal : MetalDark);
            foreach (var (x, y) in new[] { (9, 14), (9, 20), (8, 25), (5, 32), (13, 33) }) c.Set(x, y, RustL);
            return c;
        }

        // ───────────────────────── The general store ─────────────────────────

        internal static Canvas GoodsShelf(int look)
        {
            var c = new Canvas(32, 52);
            var s = Case(c, 1, 1, 30, 50, look == 1 ? Oak : Wood, 4);
            Color red = Hex(0xC0483A), blue = Hex(0x4A74B0), green = Hex(0x5E9A52), gold = Hex(0xE0A83A), plum = Hex(0x8A4A86), cream = Cream;
            switch (look)
            {
                case 0: // jam, soap and tins
                    for (int i = 0; i < 4; i++) Jar(c, 4 + i * 6, s[0], new[] { Hex(0xC8303A), Hex(0xE89A2E), Hex(0x6A3A8A), Hex(0xC8303A) }[i], i % 2 == 0 ? red : Hex(0xF2E6CC));
                    for (int i = 0; i < 5; i++) Tin(c, 3 + i * 5, s[1], 5, 7, new[] { green, gold, blue, green, red }[i]);
                    foreach (var (x, h, col) in new[] { (4, 5, Hex(0xF4D8E0)), (9, 5, Hex(0xD8E8F0)), (4, 9, Hex(0xE8F0D8)) }) { c.Rect(x, s[2] - h + 1, 5, 4, col); c.HLine(x, x + 4, s[2] - h + 1, White); }
                    c.Ball(18, s[2] - 2.5f, 3, 3, Hex(0xE8D8B0), Hex(0xCDB684), Hex(0x9A8252)); c.Ball(24, s[2] - 2.5f, 3, 3, Hex(0xF08A78), Hex(0xC8503E), Hex(0x8A2E22));
                    Carton(c, 4, s[3], 8, 7, gold, red); Carton(c, 13, s[3], 7, 8, blue, cream); Carton(c, 21, s[3], 7, 6, green, cream);
                    break;
                case 1: // bottles, candles and books
                    for (int i = 0; i < 6; i++) Bottle(c, 4 + i * 4, s[0], new[] { Hex(0x3E8A5A), Hex(0x8A4A2A), Hex(0x4A74B0), Hex(0x3E8A5A), Hex(0xC8803A), Hex(0x7A3A5A) }[i]);
                    for (int i = 0; i < 6; i++) { c.Rect(4 + i * 4, s[1] - 6, 2, 7, i % 3 == 1 ? Hex(0xE8A0A8) : cream); c.Set(4 + i * 4, s[1] - 7, OakD); c.VLine(5 + i * 4, s[1] - 5, s[1], WhiteD); }
                    for (int i = 0, x = 4; i < 9; i++) { int h = 6 + (int)(H(i, 1, 501) * 3); var col = new[] { red, blue, green, gold, plum }[(i * 3) % 5]; c.Rect(x, s[2] - h + 1, 2, h, col); c.Set(x, s[2] - h + 2, Lit(col, 1.5f)); x += i % 4 == 3 ? 4 : 2; }
                    Carton(c, 4, s[3], 10, 8, Hex(0xB98948), Hex(0x7E5828)); Jar(c, 16, s[3], Hex(0xE8C860), WoodDark); Jar(c, 22, s[3], Hex(0xF2EEE6), WoodDark);
                    break;
                default: // pots and pans, china, brushes
                    foreach (int x in new[] { 5, 13, 21 }) { c.Ellipse(x + 2.5f, s[0] - 3, 3.6f, 3.6f, x == 13 ? blue : White); c.Ellipse(x + 2.5f, s[0] - 3, 2.2f, 2.2f, x == 13 ? Hex(0x8AB0DC) : Hex(0xD8E4F0)); }
                    c.Rect(4, s[1] - 4, 9, 5, Copper); c.HLine(4, 12, s[1] - 4, CopperLight); c.VLine(12, s[1] - 3, s[1], CopperDark); c.HLine(13, 16, s[1] - 3, Iron);
                    c.Rect(19, s[1] - 6, 8, 7, Iron); c.HLine(19, 26, s[1] - 6, IronHi); c.VLine(26, s[1] - 5, s[1], IronLo); c.Set(22, s[1] - 7, IronHi); c.Set(23, s[1] - 7, IronHi);
                    for (int i = 0; i < 4; i++) { c.Rect(4 + i * 6, s[2] - 3, 4, 4, White); c.HLine(4 + i * 6, 7 + i * 6, s[2] - 2, i % 2 == 0 ? red : blue); c.Set(8 + i * 6, s[2] - 2, White); c.Set(8 + i * 6, s[2] - 1, WhiteD); }
                    c.Rect(4, s[3] - 3, 9, 4, WickerL); c.HLine(4, 12, s[3] - 3, Lit(WickerL, 1.2f)); for (int x = 5; x < 12; x++) c.VLine(x, s[3] - 6, s[3] - 4, x % 2 == 0 ? Hex(0xE8D098) : Hex(0xB98948));
                    Tin(c, 16, s[3], 5, 8, plum); Tin(c, 22, s[3], 6, 6, gold);
                    break;
            }
            // Something always ends up on top.
            if (look == 0) { Carton(c, 5, 3, 9, 2, Hex(0xB98948)); c.Ball(24, 2.6f, 3, 1.8f, WickerL, Wicker, WickerD); }
            return c;
        }

        internal static Canvas ClothShelf(int look)
        {
            var c = new Canvas(32, 52);
            var s = Case(c, 1, 1, 30, 50, Oak, 3);
            Color[] cols = { Hex(0xB5452F), Hex(0x4A74B0), Hex(0xE0B04A), Hex(0x5E9A52), Hex(0x8A5AA8), Hex(0xE8D8C0), Hex(0xD87A9A), Hex(0x3E8A8A) };
            // Bolts end on, wound round their boards.
            for (int i = 0; i < 4; i++)
                for (int row = 0; row < 2; row++)
                {
                    if (row == 1 && i == 3) continue;
                    var col = cols[(i * 3 + row * 5 + look * 2) % 8];
                    float cx = 6.5f + i * 6.2f + row * 3, cy = s[0] - 2.6f - row * 5;
                    c.Ball(cx, cy, 3, 3, Lit(col, 1.25f), col, Lit(col, 0.7f)); c.Set((int)cx, (int)cy, Cream); c.Set((int)cx - 1, (int)cy + 1, Lit(col, 0.6f)); c.Set((int)cx + 1, (int)cy - 1, Lit(col, 0.6f));
                }
            // Folded cloth in stacks, one with a pattern.
            for (int st = 0; st < 3; st++)
                for (int k = 0; k < 4; k++)
                {
                    var col = cols[(st * 2 + k + look * 3) % 8];
                    int y = s[1] - k * 3;
                    c.Rect(4 + st * 9, y - 2, 8, 3, col); c.HLine(4 + st * 9, 11 + st * 9, y - 2, Lit(col, 1.25f)); c.VLine(11 + st * 9, y - 2, y, Lit(col, 0.7f));
                    if (k == 1) for (int x = 5 + st * 9; x < 11 + st * 9; x += 2) c.Set(x, y - 1, Cream);
                }
            // Wool in skeins, a basket of buttons and ribbon.
            for (int i = 0; i < 3; i++) { var col = cols[(i * 2 + 1 + look) % 8]; c.Ball(6.5f + i * 6, s[2] - 2.5f, 3, 3, Lit(col, 1.25f), col, Lit(col, 0.7f)); c.Line(5 + i * 6, s[2] - 1, 8 + i * 6, s[2] - 4, Lit(col, 0.62f)); }
            c.Rect(21, s[2] - 4, 8, 5, Wicker); for (int x = 21; x < 29; x++) c.Set(x, s[2] - 4, x % 2 == 0 ? WickerL : WickerD); foreach (var (x, k) in new[] { (22, 0), (24, 2), (26, 4), (27, 6) }) c.Set(x, s[2] - 5, cols[k]);
            // A dressmaker's bolt leaning on top.
            c.Rect(4, 1, 14, 3, cols[(look * 3 + 6) % 8]); c.HLine(4, 17, 1, Lit(cols[(look * 3 + 6) % 8], 1.3f)); c.VLine(17, 1, 3, Cream);
            return c;
        }

        internal static Canvas ProduceBins(int look)
        {
            var c = new Canvas(32, 34);
            // Two tiers of tilted bins.
            for (int tier = 0; tier < 2; tier++)
            {
                int y = 5 + tier * 13;
                for (int bin = 0; bin < 2; bin++)
                {
                    int x = 2 + bin * 14, kind = (tier * 2 + bin + look * 2) % 4;
                    c.Rect(x, y, 14, 9, Hex(0x3A2618));
                    for (int i = 0; i < 9; i++)
                    {
                        int px = x + 1 + i % 4 * 3 + i / 4 % 2, py = y + 1 + i / 4 * 3 - (i % 2);
                        switch (kind)
                        {
                            case 0: Apple(c, px, py, i % 3 == 1 ? Hex(0xC8C04A) : Hex(0xD0382E)); break;
                            case 1: c.Ball(px + 1.5f, py + 1.5f, 2, 1.7f, Hex(0xD8B078), Hex(0xB08A52), Hex(0x7E5E34)); break;
                            case 2: c.Rect(px, py, 2, 4, Hex(0xF08A2E)); c.Set(px, py, Hex(0xFFB05A)); c.Set(px + 1, py + 3, Hex(0xC0601A)); c.Set(px, py - 1, GreenL); c.Set(px + 1, py - 1, Green); break;
                            default: Leaves(c, px + 1.5f, py + 1.5f, 2.6f, 2.2f, 511 + i); break;
                        }
                    }
                }
                c.Rect(1, y + 8, 30, 5, Wood); Face(c, 1, y + 8, 30, 5, false); c.HLine(1, 30, y + 8, WoodHi); c.VLine(15, y, y + 12, WoodLight); c.VLine(16, y, y + 12, WoodDark);
                c.VLine(1, y - 1, y + 12, WoodHi); c.VLine(30, y - 1, y + 12, WoodDark);
                foreach (int x in new[] { 5, 19 }) { c.Rect(x, y + 9, 7, 3, Cream); c.HLine(x + 1, x + 4, y + 10, Hex(0x5A5A5A)); }
            }
            c.Rect(2, 31, 2, 2, WoodDark); c.Rect(28, 31, 2, 2, WoodDark);
            return c;
        }

        /// <summary>A pot-bellied stove with its pipe up the wall, a kettle on top and the fire showing in its door.</summary>
        internal static Canvas IronStove(int f)
        {
            var c = new Canvas(18, 58);
            c.Rect(7, 1, 4, 32, Iron); c.VLine(7, 1, 32, IronHi); c.VLine(10, 1, 32, IronLo); c.HLine(6, 11, 12, IronHi); c.HLine(6, 11, 13, IronLo); c.HLine(6, 11, 25, IronHi); c.HLine(6, 11, 26, IronLo);
            c.Ellipse(9, 35, 7, 2.4f, IronHi); c.Ellipse(9, 35, 6, 1.7f, Iron);
            for (int y = 36; y < 53; y++)
            {
                float t = (y - 36) / 16f; int half = (int)(5.4f + 2.6f * MathF.Sin(t * MathF.PI));
                for (int x = 9 - half; x < 9 + half; x++) c.Set(x, y, x < 9 - half + 2 ? IronHi : x > 9 + half - 4 ? IronLo : Iron);
            }
            c.HLine(2, 15, 37, IronLo); c.HLine(3, 14, 51, IronLo);
            foreach (int x in new[] { 3, 13 }) c.Rect(x, 53, 2, 4, IronLo);
            // The door, its grate glowing.
            c.Rect(5, 40, 8, 8, IronLo); c.Rect(6, 41, 6, 6, f == 0 ? FlameD : FlameM); c.Rect(7, 43, 4, 4, f == 0 ? FlameM : FlameL); foreach (int x in new[] { 7, 9, 11 }) c.VLine(x, 41, 46, IronLo);
            c.Set(13, 44, BrassHi);
            // The kettle.
            c.Ball(12, 31.5f, 3.6f, 3, CopperLight, Copper, CopperDark); c.HLine(10, 13, 34, CopperDark); c.HLine(10, 13, 27, IronLo); c.Set(9, 28, IronLo); c.Set(14, 28, IronLo); c.Set(16, 30, Copper); c.Set(16, 29, CopperLight);
            return c;
        }

        internal static Canvas CheckerBarrel()
        {
            var c = new Canvas(18, 27);
            Barrel(c, 2, 12, 14, 14, Wood);
            // The board on top, seen from above, half played.
            c.Rect(1, 5, 16, 9, WoodDark);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 14; x++) c.Set(2 + x, 6 + y - (y > 6 ? 1 : 0), (x / 2 + y / 2) % 2 == 0 ? Hex(0xE8D4A8) : Hex(0x7A3E2A));
            c.HLine(1, 16, 13, WoodHi); c.HLine(1, 16, 14, Wood);
            foreach (var (x, y) in new[] { (3, 6), (7, 6), (11, 7), (6, 8), (13, 6) }) { c.Set(x, y, Hex(0x2A2830)); c.Set(x + 1, y, Hex(0x4A4852)); }
            foreach (var (x, y) in new[] { (4, 12), (9, 11), (12, 12) }) { c.Set(x, y, Hex(0xE8584E)); c.Set(x + 1, y, Hex(0xB8302A)); }
            return c;
        }

        internal static Canvas OldGlobe()
        {
            var c = new Canvas(18, 32);
            c.Line(9, 20, 4, 30, WoodDark); c.Line(9, 20, 14, 30, WoodDark); c.VLine(9, 19, 28, Wood); c.HLine(6, 12, 26, Wood);
            c.HLine(3, 15, 19, WoodLight); c.HLine(3, 15, 20, WoodDark);
            c.Ball(9, 10.5f, 7, 7.4f, Hex(0x9AC8D8), Hex(0x6AA0B8), Hex(0x3E708E), 0.4f, -0.35f);
            foreach (var (x, y, rx, ry) in new[] { (6f, 8f, 2.6f, 2.2f), (7.5f, 12.5f, 1.6f, 2.6f), (12f, 9f, 2f, 3f), (11.5f, 14.5f, 1.6f, 1.2f) }) c.Ellipse(x, y, rx, ry, Hex(0xD8B878));
            foreach (var (x, y) in new[] { (5, 7), (6, 7), (11, 8) }) c.Set(x, y, Hex(0x8AB060));
            c.Set(5, 5, White); c.Set(6, 4, White);
            for (int i = -8; i <= 8; i++) { float a = i / 8f * 1.35f; c.Set((int)MathF.Round(9 + 8 * MathF.Sin(a + 0.35f)) is var gx && gx > 16 ? 16 : gx, (int)MathF.Round(10.5f - 8.4f * MathF.Cos(a + 0.35f)), Brass); }
            c.Set(9, 1, BrassHi);
            return c;
        }

        internal static Canvas LanternStand()
        {
            var c = new Canvas(18, 46);
            c.Rect(8, 3, 2, 40, Oak); c.VLine(8, 3, 42, OakL); c.HLine(4, 13, 43, Oak); c.HLine(4, 13, 44, OakD); c.HLine(2, 15, 5, Oak); c.HLine(2, 15, 6, OakD); c.HLine(4, 13, 22, Oak);
            void Lamp(int x, int y, Color metal)
            {
                c.Set(x + 2, y - 2, IronLo); c.Set(x + 2, y - 1, IronLo); c.HLine(x + 1, x + 3, y, Lit(metal, 1.2f)); c.HLine(x, x + 4, y + 1, metal);
                c.Rect(x, y + 2, 5, 6, FlameM); c.Rect(x + 1, y + 3, 3, 4, FlameL); c.VLine(x, y + 2, y + 7, Lit(metal, 1.25f)); c.VLine(x + 4, y + 2, y + 7, Lit(metal, 0.7f)); c.HLine(x, x + 4, y + 8, metal); c.HLine(x, x + 4, y + 9, Lit(metal, 0.6f));
            }
            Lamp(1, 8, Iron); Lamp(12, 9, Brass); Lamp(2, 25, Hex(0xA83A30)); Lamp(11, 26, Hex(0x3E7A5A));
            return c;
        }

        // ───────────────────────── The butcher's ─────────────────────────

        /// <summary>An iron rail on two posts, hung with hams, bacon, sausages and salami.</summary>
        internal static Canvas MeatRail(int look)
        {
            var c = new Canvas(48, 50);
            foreach (int x in new[] { 2, 43 }) { c.Rect(x, 3, 3, 45, White); c.VLine(x, 3, 47, Color.White); c.VLine(x + 2, 3, 47, WhiteD); }
            c.HLine(1, 46, 5, MetalLight); c.HLine(1, 46, 6, Metal); c.HLine(1, 46, 7, IronLo);
            void Hook(int x) { c.VLine(x, 7, 10, MetalLight); c.Set(x + 1, 7, IronLo); }
            void Ham(int x, int y)
            {
                Hook(x + 4); c.Rect(x + 3, y, 3, 4, Hex(0xF4EAD8)); c.Set(x + 5, y + 1, Hex(0xD8CAB0));
                c.Ball(x + 4.5f, y + 9, 4.6f, 6.4f, Hex(0xD88858), Hex(0xB0603A), Hex(0x743820)); c.Ellipse(x + 3.6f, y + 12, 2.6f, 2.2f, Hex(0xE8A8A0)); c.Set(x + 3, y + 12, Hex(0xF8EEE4));
                c.HLine(x + 1, x + 7, y + 6, Hex(0xE8D8B0)); c.HLine(x, x + 8, y + 10, Hex(0xE8D8B0));
            }
            void Links(int x, int n, Color a, Color b)
            {
                Hook(x + 1);
                for (int i = 0; i < n; i++) { c.Ball(x + 1.5f + (i % 2), 13 + i * 5, 1.9f, 2.7f, Lit(a, 1.35f), a, b); c.Set(x + 1 + i % 2, 15 + i * 5, Cream); }
            }
            void Side(int x)
            {
                Hook(x + 4);
                for (int y = 10; y < 36; y++)
                {
                    int half = y < 14 ? 2 + (y - 10) / 2 : y > 32 ? 3 : 4;
                    for (int xx = x + 4 - half; xx <= x + 4 + half; xx++)
                    {
                        int band = (xx - x + (y / 7)) % 5;
                        c.Set(xx, y, band is 0 or 1 ? Hex(0xF4E2D4) : band == 2 ? Hex(0xE09A90) : Hex(0xB84A48));
                    }
                    c.Set(x + 4 + half, y, Hex(0x8A3034));
                }
            }
            void Salami(int x, int len, Color col)
            {
                Hook(x + 1);
                for (int y = 10; y < 10 + len; y++) { c.HLine(x, x + 3, y, col); c.Set(x, y, Lit(col, 1.35f)); c.Set(x + 3, y, Lit(col, 0.66f)); if ((y - 10) % 4 == 3) c.HLine(x, x + 3, y, Hex(0xE8D8B0)); }
                c.HLine(x + 1, x + 2, 10 + len, col);
            }
            if (look == 0) { Ham(6, 10); Links(17, 5, Hex(0xB85A40), Hex(0x74302A)); Side(22); Salami(33, 18, Hex(0x9A3A40)); Salami(38, 14, Hex(0x7A3A30)); }
            else { Salami(7, 16, Hex(0x9A3A40)); Links(13, 6, Hex(0xC87A50), Hex(0x8A4630)); Ham(18, 10); Ham(29, 11); Links(40, 5, Hex(0xB85A40), Hex(0x74302A)); }
            // A drip tray, very clean.
            c.HLine(5, 42, 45, MetalLight); c.HLine(5, 42, 46, Metal); c.HLine(5, 42, 47, MetalDark);
            return c;
        }

        internal static Canvas ChoppingBlock(bool inUse)
        {
            var c = new Canvas(18, 29);
            foreach (int x in new[] { 2, 13 }) { c.Rect(x, 21, 3, 7, Oak); c.VLine(x, 21, 27, OakL); }
            Block(c, 1, 8, 16, 6, 9, Hex(0xE0BC88), Hex(0xBE9058));
            for (int x = 4; x < 17; x += 4) for (int y = 14; y < 23; y++) Shade(c, x, y, 0.82f);
            c.HLine(1, 16, 18, Iron);
            foreach (var (x, y) in new[] { (4, 10), (7, 12), (12, 11), (14, 9) }) c.HLine(x, x + 2, y, Hex(0xC08E5C));
            if (inUse)
            {
                // A rack of chops being cut up.
                c.Ellipse(9, 10, 6, 2.6f, Hex(0x9A3A34)); c.Ellipse(9, 9, 5, 2, Hex(0xD8685C)); c.Ellipse(8, 9, 3, 1.1f, Hex(0xF0A098));
                foreach (int x in new[] { 4, 7, 10, 13 }) { c.VLine(x, 7, 9, White); c.Set(x, 6, Hex(0xE8DCC8)); }
                return c;
            }
            // The cleaver, standing in it.
            c.Rect(6, 3, 7, 8, Metal); c.HLine(6, 12, 3, MetalLight); c.VLine(6, 3, 10, MetalLight); c.HLine(6, 12, 10, Color.White); c.Set(11, 4, IronLo);
            c.Line(13, 4, 16, 1, Leather, 2);
            return c;
        }

        internal static Canvas IceChest(int look)
        {
            var c = new Canvas(32, 38);
            foreach (int x in new[] { 3, 27 }) c.Rect(x, 34, 2, 3, OakD);
            Block(c, 1, 7, 30, 6, 22, Hex(0xE8EEF0), look == 0 ? Hex(0xC79A62) : Hex(0xB8D0DA));
            foreach (int x in new[] { 3, 17 })
            {
                Panel(c, x, 16, 12, 16, 1.06f);
                c.Rect(x + (x < 9 ? 9 : 0), 22, 3, 4, Metal); c.HLine(x + (x < 9 ? 9 : 0), x + (x < 9 ? 11 : 2), 22, MetalLight);
                c.HLine(x + (x < 9 ? 0 : 9), x + (x < 9 ? 1 : 11), 18, MetalLight); c.HLine(x + (x < 9 ? 0 : 9), x + (x < 9 ? 1 : 11), 29, MetalLight);
            }
            c.VLine(16, 14, 33, Lit(OakD, 1.1f));
            // Frost creeping out round the lid, and a block of ice with the tongs in it.
            for (int x = 1; x < 31; x++) if (H(x, 1, 521) < 0.6f) { c.Set(x, 13, Color.White); if (H(x, 2, 521) < 0.4f) c.Set(x, 14, Hex(0xDCEEF6)); }
            if (look == 0) { Block(c, 6, 1, 11, 4, 6, Hex(0xF2FBFF), Hex(0xBCDDEC)); c.Set(8, 7, Color.White); c.Set(13, 8, Color.White); c.Line(20, 9, 25, 5, Iron); c.Line(20, 5, 25, 9, IronHi); }
            else { c.Ball(9, 7, 4, 3, Hex(0xE8A8A0), Hex(0xC05A54), Hex(0x8A3034)); c.Set(13, 6, White); c.Set(14, 5, White); c.Rect(18, 4, 9, 6, Hex(0xE8D8B0)); c.HLine(18, 26, 4, White); c.VLine(22, 4, 9, Hex(0xB5452F)); c.HLine(18, 26, 7, Hex(0xB5452F)); }
            return c;
        }

        internal static Canvas MeatCase()
        {
            var c = new Canvas(32, 38);
            Block(c, 1, 24, 30, 3, 10, White, Hex(0xF0EEE8));
            for (int x = 7; x < 30; x += 6) for (int y = 28; y < 36; y++) Shade(c, x, y, 0.84f);
            c.HLine(1, 30, 31, Hex(0xB23A36)); c.HLine(1, 30, 32, Hex(0x8A2A2A));
            c.Rect(2, 6, 28, 19, Pane); for (int y = 6; y < 25; y++) for (int x = 26; x < 30; x++) c.Set(x, y, Lit(PaneD, 1.05f));
            c.HLine(3, 28, 14, WhiteD); c.HLine(3, 28, 13, PaneHi);
            // Chops, a pie, salami in slices; sprigs of parsley.
            foreach (int x in new[] { 4, 11 }) { c.Ellipse(x + 2.5f, 11, 3, 2, Hex(0xD8706A)); c.Ellipse(x + 2.5f, 10.6f, 1.8f, 1.1f, Hex(0xF0A8A0)); c.Set(x + 5, 10, White); c.Set(x + 6, 9, White); }
            c.Rect(19, 10, 8, 3, Crust); c.HLine(19, 26, 9, CrustL); c.HLine(19, 26, 12, CrustD); c.Set(22, 8, CrustL); c.Set(23, 8, CrustL);
            for (int i = 0; i < 5; i++) { c.Ellipse(6 + i * 3, 21.5f - i % 2, 2.2f, 2.2f, Hex(0xA83A44)); c.Set(6 + i * 3, 21 - i % 2, Hex(0xF0C8C0)); c.Set(5 + i * 3, 22 - i % 2, Hex(0xF0C8C0)); }
            c.Ball(24, 21, 3.6f, 2.6f, Hex(0xE8A8A0), Hex(0xC05A54), Hex(0x8A3034));
            foreach (var (x, y) in new[] { (9, 12), (17, 12), (20, 23), (4, 23) }) { c.Set(x, y, GreenL); c.Set(x + 1, y, Green); c.Set(x, y - 1, Green); }
            c.HLine(1, 30, 5, MetalLight); c.HLine(1, 30, 6, MetalDark); c.VLine(1, 5, 24, MetalLight); c.VLine(30, 5, 24, MetalDark);
            for (int i = 0; i < 13; i++) { Shade(c, 4 + i / 2, 20 - i, 1.35f); Shade(c, 5 + i / 2, 20 - i, 1.35f); }
            // A china pig on top, for luck.
            c.Ball(16, 2.6f, 3.4f, 2.2f, Hex(0xF8C8CC), Hex(0xE89AA4), Hex(0xB86A78)); c.Set(12, 3, Hex(0xE89AA4)); c.Set(13, 1, Hex(0xE89AA4)); c.Set(14, 5, Hex(0xB86A78)); c.Set(18, 5, Hex(0xB86A78));
            return c;
        }

        internal static Canvas StandingScale()
        {
            var c = new Canvas(18, 42);
            Block(c, 2, 34, 14, 4, 3, Hex(0x5A3A34), Hex(0xB23A36)); for (int x = 4; x < 14; x += 2) c.HLine(x, x, 36, IronLo);
            c.Rect(7, 15, 4, 20, Hex(0xB23A36)); c.VLine(7, 15, 34, Hex(0xE0786A)); c.VLine(10, 15, 34, Hex(0x7E2424));
            c.Ellipse(9, 9, 7.4f, 7.6f, BrassLo); c.Ellipse(9, 9, 6.8f, 7, Brass); c.Ellipse(9, 9, 5.6f, 5.8f, White);
            for (int i = 0; i < 12; i++) c.Set((int)MathF.Round(8.6f + 4.6f * MathF.Sin(i * MathF.PI / 6)), (int)MathF.Round(8.6f - 4.8f * MathF.Cos(i * MathF.PI / 6)), Iron);
            c.Line(9, 9, 11, 5, Hex(0xC0392B)); c.Set(9, 9, IronLo); c.Set(4, 4, BrassHi); c.Set(5, 3, BrassHi);
            c.Rect(6, 22, 6, 4, Cream); c.HLine(7, 10, 23, Hex(0x5A5A5A)); c.HLine(7, 9, 25, Hex(0x5A5A5A));
            return c;
        }

        // ───────────────────────── The seed shop ─────────────────────────

        internal static Canvas SeedDrawers(int look)
        {
            var c = new Canvas(32, 52);
            Block(c, 1, 8, 30, 4, 39, PineL, Pine_);
            Color[] picks = { Hex(0xE8584E), Hex(0xF2C14E), Hex(0x6AA84A), Hex(0xE8862E), Hex(0x8A5AA8), Hex(0xF08AB0) };
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                {
                    int x = 2 + col * 7, y = 14 + row * 9;
                    Panel(c, x, y, 7, 8, 1.06f);
                    c.Rect(x + 1, y + 1, 4, 3, Cream);
                    var p = picks[(row * 3 + col * 2 + look) % 6]; c.Set(x + 2, y + 2, p); c.Set(x + 3, y + 2, Lit(p, 0.8f)); c.Set(x + 3, y + 1, Green);
                    c.Set(x + 3, y + 5, BrassHi); c.Set(x + 3, y + 6, BrassLo);
                }
            // One left open, packets sticking out; jars and a watering can along the top.
            int ox = look == 0 ? 16 : 9, oy = look == 0 ? 32 : 23;
            c.Rect(ox, oy + 2, 7, 7, PineL); c.HLine(ox, ox + 6, oy + 1, PineD); c.HLine(ox, ox + 6, oy + 2, SoilD); c.Rect(ox + 1, oy - 1, 2, 4, Cream); c.Rect(ox + 4, oy, 2, 3, White); c.Set(ox + 1, oy, picks[look]); c.Set(ox + 3, oy + 6, BrassHi);
            if (look == 0) { Jar(c, 3, 10, Hex(0xE8C860), WoodDark); Jar(c, 9, 10, Hex(0x6E4A2A), WoodDark); Jar(c, 15, 10, Hex(0xE8E0C8), WoodDark); Potted(c, 22, 10, 7, Terra, Hex(0xF6D64A), 531, 4); }
            else { c.Rect(4, 5, 9, 6, Hex(0x5E9A6A)); c.VLine(4, 5, 10, Hex(0x8EC49A)); c.Line(13, 7, 17, 4, Hex(0x5E9A6A)); c.HLine(5, 11, 3, Hex(0x3E7A4A)); c.Set(4, 4, Hex(0x3E7A4A)); c.Set(12, 4, Hex(0x3E7A4A)); Jar(c, 19, 10, Hex(0xC8703A), WoodDark); Jar(c, 25, 10, Hex(0x8AB060), WoodDark); }
            return c;
        }

        internal static Canvas PacketRack()
        {
            var c = new Canvas(18, 42);
            c.Rect(8, 2, 2, 36, Iron); c.VLine(8, 2, 37, IronHi); c.Ellipse(9, 39, 5, 1.8f, IronLo); c.Set(8, 1, BrassHi); c.Set(9, 1, Brass);
            Color[] picks = { Hex(0xE8584E), Hex(0xF2C14E), Hex(0x6AA84A), Hex(0xE8862E), Hex(0x8A5AA8), Hex(0xF08AB0), Hex(0x5A9AD8) };
            for (int row = 0; row < 4; row++)
            {
                int y = 4 + row * 8;
                for (int i = 0; i < 3; i++)
                {
                    int x = 1 + i * 5 + (i == 2 ? 1 : 0); var p = picks[(row * 2 + i * 3) % 7];
                    c.Rect(x, y, 5, 6, i == 2 ? WhiteD : White); c.Rect(x + 1, y + 2, 3, 2, p); c.Set(x + 2, y + 1, Green); c.HLine(x, x + 4, y, Lit(p, 1.1f)); c.VLine(x + 4, y, y + 5, WhiteD);
                }
                c.HLine(1, 16, y + 6, IronHi); c.HLine(1, 16, y + 7, IronLo);
            }
            return c;
        }

        internal static Canvas SeedSacks(int look)
        {
            var c = new Canvas(16, 26);
            var (a, b) = look == 0 ? (Hex(0xE8C860), Hex(0x4A3A34)) : (Hex(0x8AB060), Hex(0xC8703A));
            SackOf(c, 5, 17, 10, 11, b, 541);
            SackOf(c, 1, 24, 11, 12, a, 543);
            for (int x = 3; x < 10; x += 2) c.Set(x, 12 + x % 3 % 2, Lit(a, 1.3f));
            c.Rect(3, 18, 6, 4, Cream); c.HLine(4, 7, 19, Hex(0x5A5A5A)); c.HLine(4, 6, 21, a);
            c.Line(9, 12, 12, 9, WoodLight); c.Rect(7, 11, 3, 2, Metal);
            return c;
        }

        internal static Canvas SeedlingTable()
        {
            var c = new Canvas(32, 34);
            foreach (int x in new[] { 2, 28 }) { c.Rect(x, 25, 2, 8, Pine_); c.VLine(x, 25, 32, PineL); }
            c.HLine(4, 27, 30, PineD);
            Block(c, 1, 11, 30, 11, 3, PineL, Pine_);
            for (int tray = 0; tray < 2; tray++)
            {
                int x = 2 + tray * 14;
                c.Rect(x, 11, 14, 10, PineD); c.Rect(x + 1, 12, 12, 8, Soil);
                for (int y = 12; y < 20; y++) for (int xx = x + 1; xx < x + 13; xx++) if (H(xx, y, 551) < 0.25f) c.Set(xx, y, SoilL);
                // Rows of little green things, all leaning one way.
                for (int r = 0; r < 3; r++) for (int i = 0; i < 4; i++)
                {
                    int px = x + 2 + i * 3, py = 14 + r * 3; if (H(px, py, 553) < 0.1f) continue;
                    c.VLine(px, py - 2 - (tray == 1 ? 1 : 0), py, Green); c.Set(px + 1, py - 3 - (tray == 1 ? 1 : 0), GreenL); c.Set(px - 1, py - 2 - (tray == 1 ? 1 : 0), GreenL);
                    if (tray == 1 && (r + i) % 3 == 0) c.Set(px + 1, py - 5, Hex(0xF6D64A));
                }
                c.Rect(x + 1, 5 + tray * 2, 1, 7, WoodHi); c.Rect(x, 5 + tray * 2, 4, 3, Cream); c.Set(x + 1, 6 + tray * 2, Hex(0xE8584E));
            }
            return c;
        }

        internal static Canvas Wheelbarrow()
        {
            var c = new Canvas(34, 32);
            // The wheel at the left, the handles to the right, earth and pansies in it.
            c.Line(20, 22, 32, 16, WoodDark, 1); c.Line(20, 21, 32, 15, WoodLight, 1); c.Rect(25, 21, 2, 9, WoodDark); c.VLine(25, 21, 29, Wood);
            for (int y = 10; y < 17; y++)
                for (int x = 6; x < 27; x++)
                {
                    float dx = (x + 0.5f - 16) / 10.5f, dy = (y - 17) / 7f; if (dx * dx + dy * dy > 1) continue;
                    c.Set(x, y, H(x, y, 561) < 0.25f ? SoilL : Soil);
                }
            Leaves(c, 11, 10, 5, 3.4f, 563); Leaves(c, 20, 9, 6, 3.8f, 565);
            foreach (var (x, y, col) in new[] { (8, 9, Hex(0x8A5AC8)), (12, 7, Hex(0xF6D64A)), (14, 11, Hex(0xFBF6EC)), (17, 7, Hex(0xE8584E)), (21, 6, Hex(0x8A5AC8)), (24, 9, Hex(0xF6D64A)), (20, 11, Hex(0xF08AB0)) }) { Bloom(c, x, y, col); c.Set(x, y, Hex(0x3A2430)); }
            for (int y = 15; y < 25; y++)
            {
                int x0 = 5 + (y - 15) / 2, x1 = 28 - (y - 15) * 2 / 3;
                for (int x = x0; x <= x1; x++) c.Set(x, y, y == 15 ? Hex(0xF08A78) : x < x0 + 2 ? Hex(0xE0604E) : x > x1 - 3 ? Hex(0x8A2A22) : Hex(0xC0432F));
            }
            c.HLine(5, 28, 16, Hex(0x8A2A22));
            c.Ellipse(7, 26, 5, 4.8f, IronLo); c.Ellipse(7, 26, 3.6f, 3.4f, Wood); c.VLine(7, 23, 29, WoodDark); c.HLine(4, 10, 26, WoodDark); c.Set(7, 26, MetalLight); c.Line(8, 26, 16, 23, Iron);
            return c;
        }

        internal static Canvas OldScarecrow()
        {
            var c = new Canvas(22, 48);
            Color straw = Hex(0xE0BE6A), strawD = Hex(0xA88438), hat = Hex(0xD8B05A);
            c.Rect(10, 34, 2, 13, WoodDark); c.VLine(10, 34, 46, Wood); c.HLine(6, 15, 46, Wood);
            // Arms on a cross pole, straw at the cuffs; a patched coat.
            c.HLine(2, 19, 21, Wood);
            c.Rect(3, 19, 16, 5, Hex(0x4A6EA8)); c.HLine(3, 18, 19, Hex(0x7A9ACC)); c.HLine(3, 18, 23, Hex(0x34507E));
            foreach (int x in new[] { 1, 2, 19, 20 }) { c.Set(x, 20, straw); c.Set(x, 22, strawD); c.Set(x, 24, straw); }
            for (int y = 20; y < 38; y++) for (int x = 6; x < 16; x++) c.Set(x, y, x < 8 ? Hex(0x7A9ACC) : x > 13 ? Hex(0x34507E) : Hex(0x4A6EA8));
            c.Rect(8, 28, 4, 4, Hex(0xE0A83A)); c.Set(8, 28, Hex(0x8A5A2A)); c.Set(11, 31, Hex(0x8A5A2A)); c.Set(11, 28, Hex(0x8A5A2A)); c.Set(8, 31, Hex(0x8A5A2A)); c.VLine(13, 22, 34, GoldM);
            for (int x = 6; x < 16; x++) { c.Set(x, 38, x % 2 == 0 ? straw : strawD); if (x % 3 == 0) c.Set(x, 39, straw); }
            // A sack for a head, a kind face, and this spring's hat.
            c.Ball(11, 13, 5, 5, SackL, Sack, SackD); c.Set(9, 12, IronLo); c.Set(13, 12, IronLo); c.Set(9, 11, IronLo); c.Set(13, 11, IronLo); c.Set(11, 14, Hex(0xE8862E)); c.HLine(9, 13, 16, Hex(0x7E5828)); c.Set(8, 15, Hex(0x7E5828)); c.Set(14, 15, Hex(0x7E5828));
            c.Rect(8, 17, 6, 2, Hex(0xC0483A));
            c.Ellipse(11, 8, 9, 2.4f, hat); c.HLine(3, 18, 7, Lit(hat, 1.2f)); c.HLine(4, 17, 9, Lit(hat, 0.7f)); c.Ball(11, 4.5f, 4.6f, 3.8f, Lit(hat, 1.2f), hat, Lit(hat, 0.76f)); c.HLine(7, 15, 7, Hex(0xB5452F)); Bloom(c, 15, 6, Hex(0xF08AB0));
            return c;
        }
    }
}
