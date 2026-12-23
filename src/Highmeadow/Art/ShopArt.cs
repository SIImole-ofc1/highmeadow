using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The furniture inside the village shops: ovens and forges, counters, racks, cases, sacks and seats.
/// Like the buildings, it's lit from the upper left and seen from above at an angle, so a box shows
/// its top and its front. Each piece is as wide as its tiles and stands on the bottom of its row.
/// (The rooms themselves are painted in ShopRoomArt.cs.)
/// </summary>
public static partial class Sprites
{
    /// <summary>How many pictures each of these has per look, when its frames are looks and not a movement.</summary>
    public const int CatFrames = 4, CatLooks = 4;

    static void BuildShopFittings(Action<string, Canvas[]> add)
    {
        static Canvas[] Of(int n, Func<int, Canvas> make) => Enumerable.Range(0, n).Select(make).ToArray();

        add(ShopRooms.Filler, new[] { new Canvas(2, 2) });
        add(ShopRooms.ChairRight, new[] { Shop.Chair(false) });
        add(ShopRooms.ChairLeft, new[] { Shop.Chair(true) });
        add("shop_table", Of(3, Shop.Table));
        add("barrel_table", new[] { Shop.BarrelTable() });
        add(ShopRooms.Cat, Of(CatFrames * CatLooks, f => Shop.CatBasket(f / CatFrames, f % CatFrames)));

        add(ShopRooms.Showcase, new[] { Shop.Showcase() });
        ShowcaseGlass = Bake(Shop.ShowcaseGlass(), "showcase_glass");
        add("counter_baker", new[] { Shop.BakerCounter() });
        add("bread_oven", Of(2, Shop.BreadOven));
        add("bread_rack", Of(2, Shop.BreadRack));
        add("knead_table", new[] { Shop.KneadTable() });
        add("flour_sacks", Of(2, Shop.FlourSacks));
        add("cake_stand", new[] { Shop.CakeCase() });
        add("bread_basket", Of(2, Shop.BreadBasket));

        add("counter_smith", new[] { Shop.SmithCounter() });
        add("shop_forge", Of(2, Shop.Forge));
        add("shop_anvil", new[] { Shop.Anvil() });
        add("quench_tub", new[] { Shop.QuenchTub() });
        add("tool_rack", Of(2, Shop.ToolRack));
        add("coal_bin", new[] { Shop.CoalBin() });
        add("ingot_pile", Of(2, Shop.IngotPile));
        add("grindstone", new[] { Shop.Grindstone() });
        add("armour_stand", Of(2, Shop.ArmourStand));
        add("sword_barrel", new[] { Shop.SwordBarrel() });
        add("weapon_table", new[] { Shop.WeaponTable() });

        add("counter_florist", Of(4, Shop.FloristCounter));
        add("flower_stand", Of(12, f => Shop.FlowerStand(f % 4, f / 4)));
        add("flower_bucket", Of(12, f => Shop.FlowerBucket(f % 4, f / 4)));
        add("potting_bench", new[] { Shop.PottingBench() });
        add("tall_plant", Of(2, Shop.TallPlant));

        add("counter_fisher", new[] { Shop.FisherCounter() });
        add("boat_shelf", new[] { Shop.BoatShelf() });
        add("rod_rack", Of(2, Shop.RodRack));
        add("fish_ice", new[] { Shop.FishOnIce() });
        add("net_frame", new[] { Shop.NetFrame() });
        add("fish_barrel", new[] { Shop.FishBarrel(0), Shop.FishBarrel(1) });
        add("crab_pots", new[] { Shop.CrabPots() });
        add("rope_coil", new[] { Shop.RopeCoil() });
        add("old_anchor", new[] { Shop.OldAnchor() });

        add("counter_trader", new[] { Shop.TraderCounter() });
        add("goods_shelf", Of(3, Shop.GoodsShelf));
        add("cloth_shelf", Of(2, Shop.ClothShelf));
        add("produce_bins", Of(2, Shop.ProduceBins));
        add("iron_stove", Of(2, Shop.IronStove));
        add("checker_barrel", new[] { Shop.CheckerBarrel() });
        add("old_globe", new[] { Shop.OldGlobe() });
        add("lantern_stand", new[] { Shop.LanternStand() });

        add("counter_butcher", new[] { Shop.ButcherCounter() });
        add("meat_rail", Of(2, Shop.MeatRail));
        add("chopping_block", new[] { Shop.ChoppingBlock(false), Shop.ChoppingBlock(true) });
        add("ice_chest", Of(2, Shop.IceChest));
        add("meat_case", new[] { Shop.MeatCase() });
        add("shop_scale", new[] { Shop.StandingScale() });

        add("counter_seeds", new[] { Shop.SeedCounter() });
        add("seed_drawers", Of(2, Shop.SeedDrawers));
        add("packet_rack", new[] { Shop.PacketRack() });
        add("seed_sacks", Of(2, Shop.SeedSacks));
        add("seedling_table", new[] { Shop.SeedlingTable() });
        add("wheelbarrow", new[] { Shop.Wheelbarrow() });
        add("shop_scarecrow", new[] { Shop.OldScarecrow() });
    }

    static partial class Shop
    {
        // ───────────────────────── Paints ─────────────────────────

        static readonly Color Crust = Hex(0xC88440), CrustL = Hex(0xEAB868), CrustD = Hex(0x96561F), Flour = Hex(0xF8EEDC);
        static readonly Color Pane = Hex(0xD2E8EE), PaneD = Hex(0x9FC6D4), PaneHi = Hex(0xF6FDFF);
        static readonly Color Brass = Hex(0xD9A441), BrassHi = Hex(0xF8DC90), BrassLo = Hex(0x946628);
        static readonly Color Iron = Hex(0x4A4C58), IronHi = Hex(0x7E8292), IronLo = Hex(0x2C2D37);
        static readonly Color Wicker = Hex(0xB98948), WickerL = Hex(0xDDB374), WickerD = Hex(0x7E5828);
        static readonly Color Sack = Hex(0xCDB382), SackL = Hex(0xE6D2A6), SackD = Hex(0x9A7F50);
        static readonly Color Oak = Hex(0x7A4E2C), OakL = Hex(0x9C6A3E), OakD = Hex(0x4E2F1A), Pine_ = Hex(0xC2935A), PineL = Hex(0xDDB57C), PineD = Hex(0x8E6636);
        static readonly Color Soil = Hex(0x5A3B26), SoilL = Hex(0x7A5538), SoilD = Hex(0x3C2618);
        static readonly Color Terra = Hex(0xC0663C), TerraL = Hex(0xE08C5E), TerraD = Hex(0x8A4326);
        static readonly Color Cream = Hex(0xF2E6CC), White = Hex(0xF7F5EE), WhiteD = Hex(0xCFCBC0);
        static readonly Color Green = Hex(0x4E9A3C), GreenL = Hex(0x7FC45A), GreenD = Hex(0x2F6A2C);

        // ───────────────────────── Carpentry ─────────────────────────

        /// <summary>The front of a box: lit down its left edge, dark down its right, with the shadow of its lip along the top.</summary>
        static void Face(Canvas c, int x, int y, int w, int h, bool lip = true)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                Shade(c, x, yy, 1.14f);
                Shade(c, x + w - 1, yy, 0.68f);
                Shade(c, x + w - 2, yy, 0.87f);
            }
            for (int xx = x; xx < x + w; xx++)
            {
                if (lip)
                {
                    Shade(c, xx, y, 0.66f);
                    Shade(c, xx, y + 1, 0.84f);
                }
                Shade(c, xx, y + h - 1, 0.74f);
            }
        }

        /// <summary>A box seen from above at an angle: its top, <paramref name="deep"/> rows of it, then its front.</summary>
        static void Block(Canvas c, int x, int y, int w, int deep, int front, Color top, Color face)
        {
            for (int yy = 0; yy < deep; yy++) c.HLine(x, x + w - 1, y + yy, Lit(top, 0.93f + 0.1f * yy / Math.Max(1, deep - 1)));
            c.VLine(x, y, y + deep - 1, Lit(top, 1.12f));
            c.HLine(x, x + w - 1, y + deep - 1, Lit(top, 1.24f));
            c.Rect(x, y + deep, w, front, face);
            Face(c, x, y + deep, w, front);
        }

        /// <summary>Upright boards: a dark joint every few pixels, and a lit edge beside it.</summary>
        static void Planks(Canvas c, int x, int y, int w, int h, int step, float dark = 0.7f)
        {
            for (int xx = x + step - 1; xx < x + w - 1; xx += step)
                for (int yy = y; yy < y + h; yy++)
                {
                    Shade(c, xx, yy, dark);
                    Shade(c, xx + 1, yy, 1.08f);
                }
        }

        /// <summary>A little grain, so wide boards aren't one flat colour.</summary>
        static void Grain(Canvas c, int x, int y, int w, int h, int seed, float amount = 0.16f)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    if (H(xx / 3, yy, seed) < amount) Shade(c, xx, yy, 0.9f);
        }

        /// <summary>A panel let into a front: shaded along its top and left, a lit line below it.</summary>
        static void Panel(Canvas c, int x, int y, int w, int h, float inside = 0.93f)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Shade(c, xx, yy, yy == y || xx == x ? 0.72f : yy == y + h - 1 || xx == x + w - 1 ? 1.12f : inside);
        }

        /// <summary>Bricks laid in courses, over whatever is already painted there.</summary>
        static void Bricks(Canvas c, int x, int y, int w, int h, int seed, Color? mortar = null)
        {
            var joint = mortar ?? Hex(0x6E3A2C);
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                {
                    if (!c.Has(xx, yy)) continue;
                    int row = (yy - y) / 3, ry = (yy - y) % 3, rx = (xx - x + row % 2 * 3) % 6;
                    if (ry == 2 || rx == 5) { c.Set(xx, yy, joint); continue; }
                    float n = H((xx - x + row % 2 * 3) / 6, row, seed);
                    var col = n < 0.3f ? Hex(0x9A4636) : n > 0.75f ? Hex(0xC4654C) : Hex(0xAE5240);
                    c.Set(xx, yy, ry == 0 ? Lit(col, 1.1f) : col);
                }
        }

        /// <summary>
        /// An open case of shelves: its top seen from above, its sides, and dark inside. Gives back the row
        /// that things on each shelf stand on, from the top shelf down.
        /// </summary>
        static int[] Case(Canvas c, int x, int y, int w, int h, Color wood, int shelves, int deep = 4)
        {
            for (int yy = 0; yy < deep; yy++) c.HLine(x, x + w - 1, y + yy, Lit(wood, 1.06f + 0.05f * yy));
            c.HLine(x, x + w - 1, y + deep - 1, Lit(wood, 1.32f));
            c.Rect(x, y + deep, w, h - deep, wood);
            int ix = x + 2, iw = w - 4, top = y + deep + 2, room = h - deep - 4;
            c.Rect(ix, top, iw, room, Lit(wood, 0.36f));
            // The back is boarded, just visible in the dark.
            for (int xx = ix + 4; xx < ix + iw; xx += 5) for (int yy = top; yy < top + room; yy++) Shade(c, xx, yy, 0.84f);
            var rows = new int[shelves];
            for (int i = 0; i < shelves; i++)
            {
                int by = top + (i + 1) * room / shelves - (i == shelves - 1 ? 0 : 1);
                rows[i] = by - 1;
                if (i == shelves - 1) break;
                c.HLine(ix, ix + iw - 1, by, Lit(wood, 1.24f));
                c.HLine(ix, ix + iw - 1, by + 1, Lit(wood, 0.86f));
                c.HLine(ix, ix + iw - 1, by + 2, Lit(wood, 0.24f));
            }
            // The top rail throws a shadow inside.
            c.HLine(ix, ix + iw - 1, top, Lit(wood, 0.22f));
            for (int yy = y + deep; yy < y + h; yy++)
            {
                c.Set(x, yy, Lit(wood, 1.2f));
                c.Set(x + w - 1, yy, Lit(wood, 0.66f));
            }
            c.HLine(x, x + w - 1, y + deep, Lit(wood, 0.8f));
            c.HLine(x, x + w - 1, y + h - 1, Lit(wood, 0.66f));
            c.HLine(x + 1, x + w - 2, y + h - 2, Lit(wood, 1.12f));
            return rows;
        }

        /// <summary>A barrel standing up: staves bulging a little in the middle, two iron hoops, and its top.</summary>
        static void Barrel(Canvas c, int x, int y, int w, int h, Color wood, Color? inside = null)
        {
            for (int yy = 0; yy < h; yy++)
            {
                float t = yy / (float)(h - 1);
                int pull = t < 0.14f || t > 0.9f ? 1 : 0;
                for (int xx = pull; xx < w - pull; xx++)
                {
                    float k = xx / (float)(w - 1);
                    var col = Lit(wood, k < 0.2f ? 1.2f : k < 0.55f ? 1.05f : k > 0.85f ? 0.66f : 0.86f);
                    if (xx % 3 == 2) col = Lit(col, 0.82f);
                    c.Set(x + xx, y + yy, col);
                }
            }
            foreach (int hy in new[] { y + h / 4, y + h - 1 - h / 5 })
                for (int xx = 0; xx < w; xx++)
                    if (c.Has(x + xx, hy)) c.Set(x + xx, hy, xx < w / 4 ? IronHi : xx > w * 3 / 4 ? IronLo : Iron);
            // The top: a rim round the lid, or round what's in it.
            c.Ellipse(x + w / 2f, y + 1, w / 2f - 0.5f, 2.6f, Lit(wood, 1.28f));
            c.Ellipse(x + w / 2f, y + 1.2f, w / 2f - 1.6f, 1.7f, inside ?? Lit(wood, 0.92f));
        }

        // ───────────────────────── Goods ─────────────────────────
        // Each stands on row b (its lowest row), its left side at x.

        static void Jar(Canvas c, int x, int b, Color fill, Color? lid = null)
        {
            c.Rect(x, b - 5, 5, 6, Lit(PaneD, 0.95f));
            c.Rect(x, b - 3, 5, 4, fill);
            c.VLine(x, b - 5, b, Lit(fill, 1.3f));
            c.VLine(x + 4, b - 4, b, Lit(fill, 0.68f));
            c.HLine(x, x + 4, b, Lit(fill, 0.76f));
            c.HLine(x, x + 4, b - 6, lid ?? Hex(0xB5452F));
            c.HLine(x + 1, x + 3, b - 7, Lit(lid ?? Hex(0xB5452F), 1.25f));
            c.Set(x + 1, b - 4, PaneHi);
            c.Set(x + 1, b - 3, Lit(fill, 1.5f));
        }

        static void Bottle(Canvas c, int x, int b, Color col, int h = 9)
        {
            c.Rect(x, b - h + 5, 3, h - 4, col);
            c.VLine(x + 1, b - h + 2, b - h + 4, Lit(col, 0.92f));
            c.Set(x + 1, b - h + 1, Hex(0xC8A070));
            c.VLine(x, b - h + 5, b, Lit(col, 1.35f));
            c.VLine(x + 2, b - h + 5, b, Lit(col, 0.68f));
            c.HLine(x, x + 2, b - 2, Cream);
        }

        static void Tin(Canvas c, int x, int b, int w, int h, Color col)
        {
            c.Rect(x, b - h + 1, w, h, col);
            c.HLine(x, x + w - 1, b - h + 1, MetalLight);
            c.HLine(x, x + w - 1, b, Metal);
            c.VLine(x, b - h + 2, b - 1, Lit(col, 1.25f));
            c.VLine(x + w - 1, b - h + 2, b - 1, Lit(col, 0.7f));
            if (w > 3 && h > 4) c.Rect(x + 1, b - h / 2 - 1, w - 2, 2, Cream);
        }

        static void Carton(Canvas c, int x, int b, int w, int h, Color col, Color? band = null)
        {
            c.Rect(x, b - h + 1, w, h, col);
            c.HLine(x, x + w - 1, b - h + 1, Lit(col, 1.25f));
            c.VLine(x + w - 1, b - h + 1, b, Lit(col, 0.72f));
            if (band is { } bc) c.HLine(x, x + w - 1, b - h / 2, bc);
        }

        static void RoundLoaf(Canvas c, int x, int b, int w = 9, bool cross = true)
        {
            c.Ball(x + w / 2f, b - 2, w / 2f, 3.4f, CrustL, Crust, CrustD, 0.3f, -0.35f);
            int m = x + w / 2;
            if (cross) { c.HLine(m - 2, m + 2, b - 4, Flour); c.Set(m, b - 5, Flour); c.Set(m, b - 3, Flour); }
            else { c.Set(m - 2, b - 4, Flour); c.Set(m, b - 4, Flour); c.Set(m + 2, b - 4, Flour); }
        }

        static void LongLoaf(Canvas c, int x, int b, int w)
        {
            c.Ball(x + w / 2f, b - 1, w / 2f, 2.4f, CrustL, Crust, CrustD, 0.25f, -0.35f);
            for (int i = 2; i < w - 2; i += 3) { c.Set(x + i, b - 2, Flour); c.Set(x + i + 1, b - 3, Lit(CrustL, 1.2f)); }
        }

        static void Bun(Canvas c, int x, int b, Color? glaze = null)
        {
            c.Ball(x + 2.5f, b - 1, 2.6f, 2.2f, glaze ?? CrustL, glaze is { } g ? Lit(g, 0.88f) : Crust, CrustD, 0.2f, -0.45f);
            c.Set(x + 1, b - 2, Lit(CrustL, 1.5f));
        }

        /// <summary>A cake on its board: sides, icing running over the edge, and something on top.</summary>
        static void Cake(Canvas c, int x, int b, int w, int h, Color side, Color icing, Color top)
        {
            c.HLine(x - 1, x + w, b, Lit(Metal, 1.1f));
            c.Rect(x, b - h + 1, w, h - 1, side);
            for (int yy = b - h + 1; yy < b; yy++) { Shade(c, x, yy, 1.15f); Shade(c, x + w - 1, yy, 0.72f); }
            if (h > 5) c.HLine(x, x + w - 1, b - h / 2 + 1, icing);
            c.Ellipse(x + w / 2f, b - h + 1, w / 2f, 1.7f, icing);
            for (int i = 0; i < w; i++) if (H(i, w, 61) < 0.5f) c.Set(x + i, b - h + 3, icing);
            c.HLine(x + 1, x + w - 3, b - h, Lit(icing, 1.3f));
            for (int i = 1; i < w - 1; i += 3) c.Set(x + i, b - h, top);
        }

        static void Apple(Canvas c, int x, int y, Color col)
        {
            c.Rect(x, y, 3, 3, col);
            c.Set(x, y, Lit(col, 1.45f));
            c.Set(x + 2, y + 2, Lit(col, 0.66f));
            c.Set(x + 1, y - 1, GreenD);
        }

        // ───────────────────────── Leaves and flowers ─────────────────────────

        /// <summary>A mound of leaves, lit from the upper left.</summary>
        static void Leaves(Canvas c, float cx, float cy, float rx, float ry, int seed, Color light, Color mid, Color dark)
        {
            for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, d = dx * dx + dy * dy;
                    if (d > 1 || (d > 0.7f && H(x, y, seed) < 0.35f)) continue;
                    float l = -(dx * 0.6f + dy * 0.8f) + (H(x, y, seed + 1) - 0.5f) * 0.9f;
                    c.Set(x, y, l > 0.35f ? light : l < -0.3f ? dark : mid);
                }
        }

        static void Leaves(Canvas c, float cx, float cy, float rx, float ry, int seed) => Leaves(c, cx, cy, rx, ry, seed, GreenL, Green, GreenD);

        /// <summary>A flower head: petals round a middle, 3 pixels across, or a single bright dot when small.</summary>
        static void Bloom(Canvas c, int x, int y, Color col, bool small = false)
        {
            if (small) { c.Set(x, y, col); c.Set(x + 1, y, Lit(col, 0.8f)); return; }
            c.Set(x, y - 1, Lit(col, 1.25f));
            c.Set(x - 1, y, Lit(col, 1.1f));
            c.Set(x + 1, y, col);
            c.Set(x, y + 1, Lit(col, 0.78f));
            c.Set(x, y, col.R > 200 && col.G > 190 ? Hex(0xE8A030) : Hex(0xF8DC6A));
        }

        /// <summary>The flowers a flower shop has in each season: forced bulbs and berries keep it bright in winter.</summary>
        static Color[] Blooms(int season) => season switch
        {
            0 => new[] { Hex(0xF6D64A), Hex(0xF08AB0), Hex(0xFBF6EC), Hex(0x7E8EE8), Hex(0xE8584E) },
            1 => new[] { Hex(0xE8483E), Hex(0xF8C83A), Hex(0x9A6EE0), Hex(0xFBF6EC), Hex(0xF07AA8) },
            2 => new[] { Hex(0xE8862E), Hex(0xC8402E), Hex(0xF0C048), Hex(0x9A5AA8), Hex(0xF4E2C0) },
            _ => new[] { Hex(0xD83A44), Hex(0xFBF8F2), Hex(0xF4A8C0), Hex(0xE8D8F4), Hex(0xC02A3A) },
        };

        static void Pot(Canvas c, int x, int b, int w, int h, Color col)
        {
            for (int yy = 0; yy < h; yy++)
            {
                int pull = yy < 2 ? 0 : 1;
                for (int xx = pull; xx < w - pull; xx++)
                    c.Set(x + xx, b - h + 1 + yy, Lit(col, xx <= pull ? 1.22f : xx >= w - 1 - pull ? 0.68f : 1));
            }
            c.HLine(x, x + w - 1, b - h + 1, Lit(col, 1.25f));
            c.HLine(x + 1, x + w - 2, b - h + 3, Lit(col, 0.72f));
        }

        /// <summary>A pot of flowers: a pot, a mound of leaves and blooms of one colour in it.</summary>
        static void Potted(Canvas c, int x, int b, int w, Color pot, Color bloom, int seed, int up = 6)
        {
            Pot(c, x, b, w, 5, pot);
            float cx = x + w / 2f;
            Leaves(c, cx, b - 6 - up * 0.3f, w / 2f + 0.8f, up * 0.7f, seed);
            for (int i = 0; i < 3 + w / 3; i++)
            {
                int fx = (int)(cx + (H(i, 1, seed) - 0.5f) * (w + 0.5f)), fy = (int)(b - 6 - H(i, 2, seed) * up);
                Bloom(c, fx, fy, bloom, i % 3 == 2);
            }
        }

        // ───────────────────────── Seats, tables and the cat ─────────────────────────

        /// <summary>A chair seen from its side, facing right (or left, turned round): a curved back, a cushion, and four legs.</summary>
        internal static Canvas Chair(bool flip)
        {
            var c = new Canvas(16, 23);
            // The far legs, then the back post, the seat and the near legs.
            c.VLine(4, 14, 18, OakD);
            c.VLine(12, 14, 18, OakD);
            c.Line(3, 2, 2, 13, Oak, 1);
            c.Line(4, 1, 4, 13, OakL, 1);
            c.VLine(3, 3, 13, OakL);
            c.Set(3, 1, OakL);
            c.Set(5, 1, Lit(OakL, 1.2f));
            c.VLine(5, 4, 6, Oak);
            c.VLine(5, 9, 11, Oak);
            c.Rect(3, 12, 11, 2, Hex(0xB5452F));            // the cushion
            c.HLine(3, 13, 12, Hex(0xD9663E));
            c.Rect(2, 14, 12, 2, Oak);
            c.HLine(2, 13, 14, OakL);
            c.HLine(2, 13, 15, OakD);
            c.VLine(3, 16, 21, Oak);
            c.VLine(2, 16, 21, OakL);
            c.VLine(12, 16, 21, Oak);
            c.VLine(13, 16, 21, OakD);
            c.HLine(4, 11, 18, OakD);
            if (!flip) return c;
            var m = new Canvas(16, 23);
            m.Blit(c, 0, 0, flipX: true);
            return m;
        }

        /// <summary>A small round table under a cloth. 0: a teapot and a cup, 1: flowers in a jug and two cups, 2: a crossword, a cup and a bun.</summary>
        internal static Canvas Table(int look)
        {
            var c = new Canvas(18, 27);
            // The foot and the pillar.
            c.Ellipse(9, 24, 5, 1.8f, OakD);
            c.Rect(8, 18, 3, 6, Oak);
            c.VLine(8, 18, 23, OakL);
            // The cloth: the round top, and its hem hanging in folds.
            var (cloth, check) = look switch { 0 => (Hex(0xF4EBDA), Hex(0xD0584A)), 1 => (Hex(0xE8EEF4), Hex(0x5A86C0)), _ => (Hex(0xF2E8D2), Hex(0x6E9A5A)) };
            for (int y = 14; y < 21; y++)
                for (int x = 1; x < 17; x++)
                {
                    float d = (x + 0.5f - 9) / 8f;
                    if (y > 17 + 3.4f * MathF.Sqrt(Math.Max(0, 1 - d * d)) - (x % 4 == 1 ? 1 : 0)) continue;
                    var col = (x / 2 + y / 2) % 2 == 0 ? cloth : Color.Lerp(cloth, check, 0.35f);
                    c.Set(x, y, Lit(col, x % 4 == 1 ? 0.76f : x % 4 == 2 ? 0.94f : 0.88f));
                }
            for (int y = 10; y < 18; y++)
                for (int x = 1; x < 17; x++)
                {
                    float dx = (x + 0.5f - 9) / 8f, dy = (y + 0.5f - 14) / 4f;
                    if (dx * dx + dy * dy > 1) continue;
                    c.Set(x, y, (x / 2 + y / 2) % 2 == 0 ? Lit(cloth, 1.05f) : Color.Lerp(cloth, check, 0.55f));
                }
            void Cup(int x, int y)
            {
                c.HLine(x - 1, x + 3, y + 2, WhiteD);
                c.Rect(x, y, 3, 2, White);
                c.HLine(x, x + 2, y, Hex(0x6E4426));
                c.Set(x + 3, y + 1, White);
            }
            switch (look)
            {
                case 0:
                    c.Ball(7, 10.5f, 3.2f, 2.8f, Hex(0x8AC0D8), Hex(0x5A94B8), Hex(0x3A6A90));
                    c.Set(3, 9, Hex(0x5A94B8)); c.Set(2, 8, Hex(0x5A94B8));
                    c.Set(6, 7, Hex(0x8AC0D8)); c.Set(7, 6, BrassHi);
                    c.Set(10, 9, Hex(0x3A6A90)); c.Set(11, 10, Hex(0x3A6A90)); c.Set(10, 11, Hex(0x3A6A90));
                    Cup(11, 13);
                    break;
                case 1:
                    c.Rect(7, 8, 4, 5, White); c.VLine(10, 8, 12, WhiteD); c.HLine(7, 10, 10, Hex(0x5A86C0));
                    c.VLine(8, 5, 7, GreenD); c.VLine(10, 5, 7, Green);
                    Bloom(c, 7, 4, Hex(0xF08AB0)); Bloom(c, 10, 3, Hex(0xF6D64A)); Bloom(c, 12, 6, Hex(0xE8584E), true);
                    Cup(3, 13); Cup(12, 13);
                    break;
                default:
                    c.Poly(White, new Vector2(3, 12), new Vector2(9, 11), new Vector2(10, 15), new Vector2(4, 16));
                    foreach (var (x, y) in new[] { (5, 13), (7, 12), (6, 14), (8, 13), (8, 14) }) c.Set(x, y, Hex(0x3A3A44));
                    c.Line(10, 12, 12, 10, Hex(0xE0A030));
                    Cup(12, 13);
                    Bun(c, 7, 10);
                    break;
            }
            return c;
        }

        /// <summary>A barrel for a table, with a tankard, dice and a candle stuck in a bottle.</summary>
        internal static Canvas BarrelTable()
        {
            var c = new Canvas(16, 27);
            Barrel(c, 1, 12, 14, 14, Wood);
            c.Ellipse(8, 12.5f, 7, 3.2f, WoodHi);
            c.Ellipse(8, 12, 6.4f, 2.6f, WoodLight);
            c.HLine(3, 12, 12, Lit(WoodLight, 0.85f));
            // The tankard.
            c.Rect(3, 8, 4, 5, Metal); c.VLine(3, 8, 12, MetalLight); c.VLine(6, 8, 12, MetalDark);
            c.HLine(3, 6, 7, Color.White); c.Set(7, 9, MetalDark); c.Set(7, 10, MetalDark);
            // The candle in its bottle.
            c.Rect(10, 8, 3, 4, Hex(0x3E6A4A)); c.VLine(10, 8, 11, Hex(0x6E9A74));
            c.VLine(11, 4, 7, Cream); c.Set(10, 7, Cream);
            c.Set(11, 3, FlameM); c.Set(11, 2, FlameL);
            c.Set(8, 13, White); c.Set(9, 14, White);
            return c;
        }

        /// <summary>
        /// The shop's cat curled up in its basket: breathing in, breathing out, one eye open, and its tail
        /// lifted. Ginger, grey tabby, black with white socks, or calico.
        /// </summary>
        internal static Canvas CatBasket(int look, int frame)
        {
            var c = new Canvas(18, 17);
            var (fur, stripe, pale) = look switch
            {
                0 => (Hex(0xE8944A), Hex(0xB8622A), Hex(0xFBE2C0)),
                1 => (Hex(0x9A98A0), Hex(0x64626E), Hex(0xE4E2E6)),
                2 => (Hex(0x3C3842), Hex(0x24222A), Hex(0xF2F0EE)),
                _ => (Hex(0xF4EEE4), Hex(0xD8823E), Hex(0x4A4048)),
            };
            // The basket's far rim and its cushion.
            c.Ellipse(9, 11, 8, 4.4f, WickerD);
            c.Ellipse(9, 11, 6.8f, 3.4f, Hex(0xA84A50));
            // The cat: a round back, a head to the left with its ears up, the tail round the front.
            float swell = frame == 1 ? 0.6f : 0;
            c.Ball(10, 8.5f - swell * 0.5f, 5.4f, 3.8f + swell, Lit(fur, 1.15f), fur, Lit(fur, 0.76f), 0.35f, -0.3f);
            foreach (int x in new[] { 9, 11, 13 }) { c.Tint(x, 5 - (frame == 1 ? 1 : 0), stripe); c.Tint(x, 6, stripe); c.Tint(x + (x > 10 ? 1 : 0), 7, stripe); }
            if (look == 3) { c.Ellipse(12, 7, 2.2f, 2, stripe); c.Ellipse(8.5f, 6, 1.6f, 1.4f, pale); }
            c.Ball(5, 9, 3.2f, 2.8f, Lit(fur, 1.15f), fur, Lit(fur, 0.8f));
            c.Set(2, 6, fur); c.Set(3, 6, fur); c.Set(3, 5, fur);
            c.Set(7, 6, fur); c.Set(6, 6, fur); c.Set(7, 5, fur);
            c.Set(3, 6, Hex(0xE8A0A0)); c.Set(6, 6, Hex(0xE8A0A0));
            if (look is 0 or 1) { c.Set(5, 6, stripe); c.Set(5, 7, stripe); }
            if (look == 3) { c.Set(2, 6, stripe); c.Set(3, 5, stripe); c.Set(7, 5, pale); c.Set(6, 7, pale); }
            c.HLine(4, 6, 11, look == 3 ? fur : pale);
            c.Set(5, 10, Hex(0xE07A80));
            if (frame == 2) { c.Set(3, 9, Hex(0xB8E05A)); c.HLine(6, 7, 9, Lit(fur, 0.4f)); }
            else { c.HLine(3, 4, 9, Lit(fur, 0.4f)); c.HLine(6, 7, 9, Lit(fur, 0.4f)); }
            if (frame == 3) { c.VLine(16, 5, 9, fur); c.Set(15, 4, look == 2 ? pale : stripe); c.Set(15, 10, fur); }
            else { c.HLine(9, 14, 12, fur); c.Set(15, 11, fur); c.Set(8, 12, look == 2 ? pale : stripe); }
            // The basket's near side, woven.
            for (int y = 11; y < 16; y++)
                for (int x = 1; x < 17; x++)
                {
                    float d = (x + 0.5f - 9) / 8f, arc = MathF.Sqrt(Math.Max(0, 1 - d * d));
                    if (y < 10.6f + arc * 2.4f || y > 11.4f + arc * 3.8f) continue;
                    c.Set(x, y, (x + y * 2) % 4 < 2 ? WickerL : y > 13 ? WickerD : Wicker);
                }
            return c;
        }

        // ───────────────────────── Counters ─────────────────────────
        // Seven tiles wide: goods on rows 1 to 14, the top (which the keeper leans on) from 14, the front from 22.
        // Tall things stand at the ends, so the keeper's face shows wherever they stand.

        const int CounterH = 46, CTop = 16, CDeep = 8, CFront = CTop + CDeep, CFrontH = CounterH - 1 - CFront;

        static Canvas CounterBase(Color top, Color face)
        {
            var c = new Canvas(112, CounterH);
            Block(c, 1, CTop, 110, CDeep, CFrontH, top, face);
            // The plinth it stands on.
            c.Rect(1, CounterH - 4, 110, 3, Lit(face, 0.6f));
            c.HLine(1, 110, CounterH - 4, Lit(face, 0.42f));
            return c;
        }

        /// <summary>A brass till: a drawer, keys, and a flag with the price.</summary>
        static void Till(Canvas c, int x, int b)
        {
            c.Rect(x, b - 8, 11, 9, Brass);
            c.Rect(x + 1, b - 11, 9, 4, BrassLo);
            c.Rect(x + 2, b - 11, 7, 2, Cream);
            c.Set(x + 3, b - 11, Iron); c.Set(x + 5, b - 11, Iron); c.Set(x + 7, b - 11, Iron);
            c.HLine(x, x + 10, b - 8, BrassHi);
            c.VLine(x, b - 8, b, BrassHi);
            c.VLine(x + 10, b - 8, b, BrassLo);
            for (int i = 0; i < 4; i++) { c.Set(x + 2 + i * 2, b - 6, White); c.Set(x + 2 + i * 2, b - 4, White); }
            c.Rect(x + 1, b - 2, 9, 2, BrassLo);
            c.Set(x + 5, b - 2, BrassHi);
        }

        /// <summary>A little brass bell to ring for service.</summary>
        static void Bell(Canvas c, int x, int b)
        {
            c.HLine(x, x + 4, b, IronLo);
            c.HLine(x, x + 4, b - 1, Brass);
            c.HLine(x + 1, x + 3, b - 2, BrassHi);
            c.Set(x + 2, b - 3, Iron);
        }

        internal static Canvas BakerCounter()
        {
            var c = CounterBase(Hex(0xEADBC0), Hex(0xE8D6B4));
            // Glass in the front, in three bays, with trays of pastry behind it, lit from inside.
            for (int bay = 0; bay < 3; bay++)
            {
                int x = 5 + bay * 35, w = 32, y = CFront + 3, h = 13;
                c.Rect(x - 1, y - 1, w + 2, h + 2, WoodDark);
                c.Rect(x, y, w, h, Hex(0xFBE8BE));
                for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) if (yy > y + 8) c.Set(xx, yy, Hex(0xF2D49A));
                c.HLine(x, x + w - 1, y + 6, Hex(0xC79A62));
                c.HLine(x, x + w - 1, y + 7, Hex(0xE0B67E));
                for (int i = 0; i < 6; i++)
                {
                    int px = x + 1 + i * 5;
                    switch ((bay + (i > 2 ? 1 : 0)) % 4)
                    {
                        case 0: // tarts with fruit in them
                            c.HLine(px, px + 3, y + 5, CrustD); c.HLine(px, px + 3, y + 4, CrustL);
                            c.HLine(px + 1, px + 2, y + 3, i % 2 == 0 ? Hex(0xD83A4A) : Hex(0x7A4AB0));
                            break;
                        case 1: // cupcakes
                            c.Rect(px + 1, y + 4, 3, 2, Hex(0xD8705A)); c.HLine(px, px + 4, y + 3, i % 2 == 0 ? Hex(0xF8B8CC) : White); c.HLine(px + 1, px + 3, y + 2, i % 2 == 0 ? Hex(0xF8B8CC) : White);
                            c.Set(px + 2, y + 1, Hex(0xD83A4A));
                            break;
                        case 2: // crescents
                            c.HLine(px, px + 4, y + 4, Crust); c.HLine(px + 1, px + 3, y + 3, CrustL); c.Set(px, y + 5, CrustD); c.Set(px + 4, y + 5, CrustD);
                            break;
                        default: // slices of cake
                            c.Rect(px, y + 3, 4, 3, Hex(0x6E3E24)); c.HLine(px, px + 3, y + 4, Hex(0xF8E8D0)); c.HLine(px, px + 3, y + 2, Hex(0xF8E8D0));
                            break;
                    }
                    Bun(c, px, y + 11, i % 3 == 0 ? Hex(0xF4D890) : null);
                    c.HLine(px, px + 4, y + 12, Hex(0xC79A62));
                }
                // The glass catching the light.
                for (int i = 0; i < 9; i++) { Shade(c, x + 3 + i, y + 9 - i, 1.32f); Shade(c, x + 4 + i, y + 9 - i, 1.2f); Shade(c, x + 24 + i / 2, y + 11 - i, 1.22f); }
            }
            // A scalloped red and cream edge under the top.
            for (int x = 1; x < 111; x++)
            {
                var col = (x / 4) % 2 == 0 ? Hex(0xC0483A) : Cream;
                c.Set(x, CFront, Lit(col, 0.86f));
                if (x % 4 != 3) c.Set(x, CFront + 1, col);
            }
            // On top: a basket of rolls, tongs, and the till at the end.
            c.Rect(4, 13, 15, 7, Wicker);
            for (int y = 13; y < 20; y++) for (int x = 4; x < 19; x++) c.Set(x, y, (x + y * 2) % 4 < 2 ? WickerL : y > 17 ? WickerD : Wicker);
            c.HLine(4, 18, 13, WickerL);
            Bun(c, 4, 12); Bun(c, 9, 12); Bun(c, 13, 12); Bun(c, 6, 9); Bun(c, 11, 9);
            c.Line(23, 20, 29, 18, Metal); c.Line(23, 21, 29, 20, MetalDark);
            // A tray of biscuits to try, with a little flag in it.
            c.Rect(66, 18, 17, 3, Metal); c.HLine(66, 82, 18, MetalLight); c.HLine(66, 82, 20, MetalDark);
            for (int i = 0; i < 4; i++) { c.HLine(67 + i * 4, 69 + i * 4, 17, CrustL); c.HLine(67 + i * 4, 69 + i * 4, 18, Crust); c.Set(68 + i * 4, 17, Hex(0x6E3E24)); }
            Till(c, 97, 20);
            return c;
        }

        internal static Canvas SmithCounter()
        {
            var c = CounterBase(Hex(0x7A5230), Hex(0x5E3C22));
            Grain(c, 1, CTop, 110, CDeep, 301, 0.3f);
            Planks(c, 1, CFront, 110, CFrontH - 3, 9);
            // Iron straps, riveted.
            foreach (int y in new[] { CFront + 4, CFront + 13 })
            {
                c.HLine(1, 110, y, IronHi); c.HLine(1, 110, y + 1, Iron); c.HLine(1, 110, y + 2, IronLo);
                for (int x = 5; x < 110; x += 9) { c.Set(x, y + 1, MetalLight); }
            }
            foreach (int x in new[] { 1, 105 }) { c.Rect(x, CTop + 1, 5, CounterH - 5 - CTop, Iron); c.VLine(x, CTop + 1, CounterH - 5, IronHi); c.VLine(x + 4, CTop + 1, CounterH - 5, IronLo); c.Set(x + 2, CTop + 4, MetalLight); c.Set(x + 2, CFront + 9, MetalLight); }
            // Dents in the top, a hammer, tongs, horseshoes on a peg and a row of nails.
            foreach (var (x, y) in new[] { (30, 19), (41, 21), (57, 18), (72, 20), (80, 18), (50, 20) }) { c.Set(x, y, OakD); c.Set(x + 1, y, Hex(0x9A6E44)); }
            c.HLine(12, 26, 20, WoodLight); c.HLine(12, 26, 21, WoodDark);
            c.Rect(22, 16, 6, 6, Iron); c.HLine(22, 27, 16, IronHi); c.VLine(22, 16, 21, IronHi); c.VLine(27, 17, 21, IronLo);
            for (int i = 0; i < 5; i++) { c.VLine(62 + i * 3, 17, 19, Metal); c.HLine(61 + i * 3, 63 + i * 3, 17, MetalLight); }
            // The strongbox at the end, and a stack of horseshoes.
            Block(c, 92, 9, 14, 3, 9, Iron, Lit(Iron, 0.9f));
            c.Rect(98, 13, 3, 4, Brass); c.Set(99, 15, IronLo);
            foreach (int x in new[] { 93, 104 }) c.VLine(x, 12, 20, IronLo);
            foreach (int k in new[] { 0, 1, 2 })
            {
                int y = 19 - k * 2;
                c.HLine(82, 88, y, k == 2 ? MetalLight : Metal); c.HLine(82, 88, y + 1, MetalDark);
            }
            c.Set(84, 15, IronLo); c.Set(86, 15, IronLo);
            return c;
        }

        internal static Canvas FloristCounter(int season)
        {
            var c = CounterBase(Hex(0xF4F0E4), Hex(0xA8CBA0));
            for (int i = 0; i < 6; i++) Panel(c, 5 + i * 18, CFront + 4, 13, 11, 1.06f);
            for (int i = 0; i < 6; i++)
            {
                // A posy painted on each panel.
                int x = 11 + i * 18, y = CFront + 9;
                c.VLine(x, y, y + 3, GreenD); c.Set(x - 1, y + 2, Green); c.Set(x + 1, y + 1, Green);
                Bloom(c, x, y - 1, Blooms(season)[i % 5]);
            }
            c.HLine(1, 110, CFront + 1, White);
            var b = Blooms(season);
            // Paper on a roller, ribbon on spools, scissors.
            c.Rect(5, 13, 18, 5, Hex(0xD8B88A)); c.HLine(5, 22, 13, Hex(0xF0D8B0)); c.HLine(5, 22, 17, Hex(0xA8865A));
            c.VLine(5, 13, 17, WoodDark); c.VLine(22, 13, 17, WoodDark);
            c.Poly(Hex(0xE8CDA0), new Vector2(8, 17), new Vector2(20, 17), new Vector2(23, 22), new Vector2(11, 22));
            foreach (var (x, col) in new[] { (27, b[1]), (32, b[0]), (37, b[3]) })
            {
                c.Rect(x, 16, 4, 4, col); c.HLine(x, x + 3, 15, WoodHi); c.HLine(x, x + 3, 20, Wood); c.VLine(x + 3, 16, 19, Lit(col, 0.72f)); c.VLine(x, 16, 19, Lit(col, 1.25f));
            }
            c.Line(64, 18, 69, 21, MetalLight); c.Line(64, 21, 69, 18, Metal); c.Set(63, 17, Hex(0xC0392B)); c.Set(63, 22, Hex(0xC0392B));
            // A bunch half tied, lying in its paper.
            c.Poly(White, new Vector2(74, 21), new Vector2(84, 17), new Vector2(87, 23));
            Leaves(c, 88, 19, 4.5f, 3.4f, 71);
            foreach (var (x, y, k) in new[] { (86, 18, 0), (89, 17, 1), (90, 20, 2), (87, 21, 4) }) Bloom(c, x, y, b[k]);
            // A tall vase at the end.
            c.Ball(103, 16, 4.6f, 4.8f, Hex(0x9AD0E0), Hex(0x5EA6C0), Hex(0x3A7898));
            c.Rect(101, 10, 5, 3, Hex(0x5EA6C0));
            Leaves(c, 103, 7, 7, 4.4f, 73);
            foreach (var (x, y, k) in new[] { (98, 7, 0), (102, 4, 1), (106, 6, 2), (104, 9, 3), (100, 10, 4), (108, 9, 0) }) Bloom(c, x, y, b[k]);
            return c;
        }

        internal static Canvas FisherCounter()
        {
            // Built from the side of an old boat: lapped planks, a blue band, and a rope looped along it.
            var c = CounterBase(Hex(0xA9794A), Hex(0xEEF0EA));
            Grain(c, 1, CTop, 110, CDeep, 311, 0.25f);
            for (int y = CFront; y < CounterH - 4; y++)
                for (int x = 1; x < 111; x++)
                {
                    int row = (y - CFront) % 5;
                    var col = y < CFront + 5 ? Hex(0x3A6AAE) : Hex(0xEEF0EA);
                    c.Set(x, y, Lit(col, row == 4 ? 0.66f : row == 0 ? 1.1f : 1));
                }
            Face(c, 1, CFront, 110, CFrontH - 3);
            for (int x = 3; x < 109; x++)
            {
                float d = ((x - 3) % 21) / 21f, sag = 5 * MathF.Sin(d * MathF.PI);
                int y = CFront + 5 + (int)MathF.Round(sag);
                c.Set(x, y, x % 3 == 0 ? Hex(0xA88850) : Hex(0xE8D098));
                c.Set(x, y + 1, Hex(0x8E7040));
            }
            for (int x = 3; x < 110; x += 21) { c.Rect(x - 1, CFront + 3, 3, 4, Brass); c.Set(x - 1, CFront + 3, BrassHi); }
            // A tackle box standing open, reels, floats on a card, and a ship's bell.
            Block(c, 5, 14, 18, 3, 5, Hex(0x4E7A5A), Hex(0x3E6A4A));
            c.Rect(5, 9, 18, 5, Hex(0x5E8E6A)); c.HLine(5, 22, 9, Hex(0x8AB896));
            for (int i = 0; i < 5; i++) { c.Set(7 + i * 3, 11, new[] { Hex(0xE8483E), Hex(0xF6D04A), White, Hex(0x5A9AD8), Hex(0xE8862E) }[i]); c.Set(7 + i * 3, 12, MetalLight); }
            foreach (int x in new[] { 29, 37 })
            {
                c.Ball(x, 18, 3.2f, 3.2f, MetalLight, Metal, MetalDark);
                c.Ellipse(x, 18, 1.4f, 1.4f, Hex(0xE8E0C8)); c.HLine(x + 2, x + 4, 19, Oak);
            }
            for (int i = 0; i < 4; i++) { c.Ellipse(66 + i * 5, 18, 1.8f, 2.2f, Hex(0xE8483E)); c.HLine(65 + i * 5, 67 + i * 5, 19, White); c.VLine(66 + i * 5, 14, 16, Oak); }
            c.Rect(99, 7, 2, 14, Oak); c.HLine(99, 107, 7, Oak); c.HLine(99, 107, 8, OakD);
            c.Ball(105, 13, 3.4f, 3.6f, BrassHi, Brass, BrassLo); c.Rect(101, 15, 8, 2, Brass); c.HLine(101, 108, 16, BrassLo); c.VLine(105, 17, 19, Hex(0xE8D098));
            return c;
        }

        internal static Canvas TraderCounter()
        {
            var c = CounterBase(Hex(0x9A6A3C), Hex(0x5E7A4E));
            Grain(c, 1, CTop, 110, CDeep, 321, 0.25f);
            for (int i = 0; i < 5; i++)
            {
                Panel(c, 5 + i * 21, CFront + 4, 17, 11);
                Panel(c, 8 + i * 21, CFront + 6, 11, 7, 1.04f);
            }
            for (int x = 3; x < 110; x += 21) { c.VLine(x, CFront + 2, CounterH - 6, Lit(Hex(0x5E7A4E), 1.2f)); }
            c.HLine(1, 110, CFront + 1, Brass);
            c.HLine(1, 110, CFront + 2, BrassLo);
            Till(c, 5, 20);
            // An open ledger and a pencil, the bell, and jars of sweets.
            c.Poly(Hex(0xF6EED8), new Vector2(66, 18), new Vector2(74, 17), new Vector2(74, 21), new Vector2(65, 22));
            c.Poly(Hex(0xFBF6E8), new Vector2(74, 17), new Vector2(83, 18), new Vector2(84, 22), new Vector2(74, 21));
            for (int i = 0; i < 2; i++) { c.HLine(67, 72, 19 + i, Hex(0xA8A090)); c.HLine(76, 81, 19 + i, Hex(0xA8A090)); }
            c.VLine(74, 17, 21, Hex(0x8A7A60));
            Bell(c, 28, 20);
            foreach (var (x, a, d) in new[] { (88, Hex(0xE8483E), Hex(0xFBF6EC)), (95, Hex(0xF6C83A), Hex(0xE8862E)), (102, Hex(0x7AC86A), Hex(0xF08AB0)) })
            {
                c.Rect(x, 10, 6, 11, PaneD);
                for (int yy = 13; yy < 20; yy++) for (int xx = x; xx < x + 6; xx++) c.Set(xx, yy, H(xx, yy, 323) < 0.5f ? a : d);
                c.VLine(x, 11, 19, PaneHi); c.VLine(x + 5, 11, 19, Lit(PaneD, 0.8f)); c.HLine(x, x + 5, 20, Lit(PaneD, 0.7f));
                c.Rect(x, 8, 6, 2, Oak); c.HLine(x + 1, x + 4, 8, OakL); c.HLine(x + 2, x + 3, 7, OakL);
            }
            return c;
        }

        internal static Canvas ButcherCounter()
        {
            var c = CounterBase(Hex(0xF2F2EE), Hex(0xF0EEE8));
            // Marble, faintly veined; white tiles on the front with a red band.
            for (int x = 1; x < 111; x++) for (int y = CTop; y < CFront - 1; y++) if (MathF.Abs(MathF.Sin(x * 0.13f + y * 0.9f) + MathF.Sin(x * 0.05f)) < 0.07f) Shade(c, x, y, 0.88f);
            for (int y = CFront; y < CounterH - 4; y++)
                for (int x = 1; x < 111; x++)
                {
                    int ty = (y - CFront) / 6, ry = (y - CFront) % 6, rx = (x - 1) % 7;
                    var col = ty == 1 ? Hex(0xB23A36) : White;
                    c.Set(x, y, ry == 5 || rx == 6 ? Hex(0xBDB6AA) : ry == 0 || rx == 0 ? Lit(col, 1.2f) : col);
                }
            Face(c, 1, CFront, 110, CFrontH - 3);
            // A scale with its pan, sausages, paper on a roller and string.
            c.Rect(8, 12, 9, 8, Hex(0xB23A36)); c.VLine(8, 12, 19, Hex(0xD8645A)); c.VLine(16, 12, 19, Hex(0x7E2424));
            c.Ellipse(12.5f, 14.5f, 3.2f, 3, White); c.VLine(12, 12, 14, Iron); c.Set(13, 14, Hex(0xC0392B));
            c.HLine(5, 19, 11, MetalLight); c.HLine(5, 19, 10, Metal); c.HLine(6, 18, 9, Lit(Metal, 0.9f)); c.Rect(9, 7, 6, 3, Hex(0xC25A54)); c.HLine(9, 14, 7, Hex(0xE8908A)); c.VLine(14, 7, 9, White);
            for (int i = 0; i < 5; i++)
            {
                c.Ball(29.5f + i * 5, 19 + (i % 2) * 0.8f, 2.8f, 1.8f, Hex(0xD88070), Hex(0xA84A40), Hex(0x74282A));
                c.Set(27 + i * 5, 19, Cream);
            }
            c.Rect(86, 14, 20, 6, Hex(0xC79A62)); c.HLine(86, 105, 14, Hex(0xE6C290)); c.HLine(86, 105, 19, Hex(0x94693A));
            c.VLine(86, 13, 20, IronLo); c.VLine(105, 13, 20, IronLo); c.HLine(86, 105, 13, IronHi);
            c.Poly(Hex(0xD8B07A), new Vector2(89, 20), new Vector2(103, 20), new Vector2(101, 24), new Vector2(91, 24));
            c.Ball(80, 18.5f, 2.6f, 2.6f, White, Hex(0xE0D8C4), Hex(0xB0A890));
            return c;
        }

        internal static Canvas SeedCounter()
        {
            var c = CounterBase(PineL, Pine_);
            Grain(c, 1, CTop, 110, CDeep, 331, 0.25f);
            // Little drawers all along the front, each with a label and a knob.
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 9; i++)
                {
                    int x = 3 + i * 12, y = CFront + 3 + row * 8;
                    Panel(c, x, y, 10, 7, 1.05f);
                    c.Rect(x + 3, y + 2, 4, 2, Cream);
                    c.Set(x + 4, y + 2, Blooms(1)[(i * 2 + row) % 5]);
                    c.Set(x + 5, y + 5, BrassLo); c.Set(x + 4, y + 5, BrassHi);
                }
            // Packets in a row on a little stand, a scoop, a balance, and a seedling.
            for (int i = 0; i < 5; i++)
            {
                int x = 5 + i * 4;
                c.Rect(x, 11, 4, 7, Cream); c.VLine(x + 3, 11, 17, WhiteD);
                c.Rect(x, 13, 3, 3, Blooms(i % 3)[i]);
                c.Set(x + 1, 12, Green);
            }
            c.Rect(4, 18, 22, 3, Oak); c.HLine(4, 25, 18, OakL);
            foreach (var (x, y) in new[] { (34, 20), (37, 19), (39, 21), (43, 20), (70, 21), (74, 19), (79, 20) }) c.Set(x, y, x < 50 ? Hex(0xE8C860) : Soil);
            c.Ellipse(66, 19.5f, 3, 1.8f, Metal); c.HLine(64, 67, 18, MetalLight); c.HLine(69, 72, 19, Oak);
            c.VLine(91, 9, 20, Brass); c.HLine(88, 94, 21, BrassLo); c.HLine(84, 98, 10, BrassHi); c.Set(91, 8, BrassHi);
            c.VLine(84, 11, 14, BrassLo); c.VLine(98, 11, 13, BrassLo);
            c.HLine(81, 87, 15, Brass); c.HLine(82, 86, 16, BrassLo); c.HLine(95, 101, 14, Brass); c.HLine(96, 100, 15, BrassLo);
            c.HLine(82, 86, 14, Hex(0x8A5A2A)); c.Set(84, 13, Hex(0xA87440));
            Pot(c, 103, 20, 6, 5, Terra);
            c.VLine(106, 11, 15, Green); c.HLine(103, 105, 11, GreenL); c.HLine(107, 109, 10, GreenL); c.Set(104, 10, GreenL); c.Set(108, 9, GreenL);
            return c;
        }
    }
}
