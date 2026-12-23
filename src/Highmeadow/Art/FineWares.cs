using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What only a shop that has come far makes: fine cakes and roasts, rare plants, brass and glass, and Bruno's two rare crops.</summary>
public static partial class Sprites
{
    static readonly Color PolishL = Hex(0xFFE9A8), PolishM = Hex(0xD9A441), PolishD = Hex(0x8E5F1E);
    static readonly Color RoseL = Hex(0xFF8A96), RoseM = Hex(0xD92E48), RoseD = Hex(0x8A1830);
    static readonly Color PinkL = Hex(0xFFDCE4), PinkM = Hex(0xF4A8BE), PinkD = Hex(0xC46E8C);
    static readonly Color NightL = Hex(0x6A7FD8), NightM = Hex(0x33408E), NightD = Hex(0x1C2256);

    /// <summary>A rose seen from above: petals, a dark heart, and a light on its edge.</summary>
    static void PaintRose(Canvas c, int x, int y, Color l, Color m, Color d)
    {
        c.Rect(x - 1, y - 1, 3, 3, m);
        c.Set(x, y, d);
        c.Set(x + 1, y + 1, d);
        c.Set(x - 1, y - 1, l);
        c.Set(x, y - 1, l);
    }

    static void BuildFineWares()
    {
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // ───── Out of the oven ─────
        Add("croissant", c =>
        {
            // A crescent with its horns down, rolled in seven turns.
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, a = MathF.PI * (1.08f - 1.16f * t), r = 1.4f + 2.3f * MathF.Sin(t * MathF.PI);
                c.Ball(8 + MathF.Cos(a) * 5.4f, 11 - MathF.Sin(a) * 5.2f, r, r, CrustL, CrustM, CrustD);
            }
            foreach (var (x0, y0, x1, y1) in new[] { (3, 7, 5, 10), (6, 3, 7, 8), (10, 3, 9, 8), (13, 7, 11, 10) }) c.Line(x0, y0, x1, y1, CrustD);
            c.Line(4, 5, 5, 4, Hex(0xFFE9BC));
            c.HLine(8, 9, 3, Hex(0xFFE9BC));
        });
        Add("walnut_torte", c =>
        {
            // A thin slice: three layers of dark sponge with cream between, glazed, a walnut half on top.
            c.Poly(Hex(0x5A3420), new Vector2(2, 7), new Vector2(14, 5), new Vector2(14, 13), new Vector2(2, 14.6f));
            foreach (int y in new[] { 9, 12 }) c.Line(2, y + 1, 13, y - 1, CreamM);
            c.Poly(Hex(0x7A4626), new Vector2(2, 7), new Vector2(9, 3.5f), new Vector2(14, 5));
            c.Line(2, 7, 13, 5, Hex(0x9E6236));
            c.Set(3, 8, Hex(0x7A4626));
            c.Set(7, 8, Hex(0x7A4626));
            c.Set(11, 7, Hex(0x7A4626));
            c.Ball(9, 3.6f, 2.4f, 1.9f, Hex(0xF0CF98), Hex(0xC79658), Hex(0x8A5E30));
            c.Set(9, 3, Hex(0x8A5E30));
            c.Set(8, 4, Hex(0x8A5E30));
        });
        Add("rose_cake", c =>
        {
            c.Ellipse(8, 14, 6.5f, 1.4f, Hex(0xE8ECF4));
            c.Rect(3, 6, 11, 7, PinkM);
            c.VLine(3, 6, 12, PinkL);
            c.VLine(4, 6, 12, PinkL);
            c.VLine(13, 7, 12, PinkD);
            c.HLine(3, 13, 13, PinkD);
            c.Ellipse(8.5f, 6, 5.5f, 1.8f, CreamL);
            // Piped swags round the side.
            foreach (int x in new[] { 4, 7, 10 })
            {
                c.HLine(x, x + 1, 9, CreamL);
                c.Set(x + 2, 8, CreamL);
            }
            PaintRose(c, 6, 4, RoseL, RoseM, RoseD);
            PaintRose(c, 10, 4, PinkL, Hex(0xF07C9C), PinkD);
            PaintRose(c, 8, 2, RoseL, RoseM, RoseD);
            c.Set(4, 5, LeafG);
            c.Set(12, 5, LeafG);
        });
        Add("crown_cake", c =>
        {
            // Four tiers, cream and gold, and a crown on the top one.
            foreach (var (y, half, h) in new[] { (12, 6, 3), (9, 5, 3), (6, 3, 3) })
            {
                c.Rect(8 - half, y, half * 2, h, CreamM);
                c.VLine(8 - half, y, y + h - 1, CreamL);
                c.VLine(7 + half, y, y + h - 1, CreamD);
                c.HLine(8 - half, 7 + half, y, PolishL);
                c.HLine(8 - half, 7 + half, y + h - 1, PolishM);
                for (int x = 9 - half; x < 7 + half; x += 2) c.Set(x, y + 1, RoseM);
            }
            c.HLine(6, 9, 5, PolishM);
            c.HLine(5, 10, 4, PolishM);
            foreach (int x in new[] { 5, 8, 10 }) c.Set(x, 3, PolishL);
            c.Set(5, 2, RoseM);
            c.Set(8, 2, Hex(0x7FD8F0));
            c.Set(10, 2, RoseM);
        });

        // ───── Out of the smokehouse ─────
        Add("boar_sausage", c =>
        {
            Color l = Hex(0xE08A5A), m = Hex(0xA84A2E), d = Hex(0x6A2818);
            foreach (var (x, y) in new[] { (5f, 5f), (10.5f, 8.5f), (5.5f, 12f) }) c.Ball(x, y, 4, 2.4f, l, m, d);
            c.Line(9, 5, 11, 6, Hex(0xE8D9B0));
            c.Line(6, 9, 5, 10, Hex(0xE8D9B0));
            c.Line(1, 3, 1, 1, Hex(0xE8D9B0));
            foreach (var (x, y) in new[] { (4, 4), (9, 7), (4, 11), (12, 9), (7, 12) }) c.Set(x, y, Hex(0xFFD0A0));
        });
        Add("smoked_ham", c =>
        {
            c.Ball(7, 9.5f, 5.8f, 5, Hex(0xD07A4A), Hex(0x9A4428), Hex(0x5E2416));
            c.Ellipse(4.5f, 11, 2.6f, 2.8f, Hex(0xF4A8A0));
            c.Ellipse(4.5f, 11, 1, 1, CreamL);
            c.Line(11, 5, 13, 3, CreamM, 2);
            c.Set(14, 2, CreamL);
            c.Set(13, 1, CreamL);
            c.Set(15, 4, CreamL);
            // The net it hung in.
            foreach (var (x0, y0, x1, y1) in new[] { (6, 5, 11, 12), (9, 5, 12, 9), (11, 6, 7, 13), (8, 5, 6, 8) }) c.Line(x0, y0, x1, y1, Hex(0xE8C890));
        });
        Add("hunters_platter", c =>
        {
            c.Ellipse(8, 11, 7.6f, 4, Hex(0x7A4E2A));
            c.Ellipse(8, 10.2f, 7, 3.4f, Hex(0xB07A44));
            c.HLine(4, 11, 13, Hex(0x8E5E32));
            // Slices, a sausage, a cheese and pickles.
            foreach (int x in new[] { 3, 5, 7 }) c.Ball(x, 9, 1.8f, 2.2f, Hex(0xF4A08C), Hex(0xC04A3E), Hex(0x7E2820));
            c.Ball(11.5f, 10.5f, 2.8f, 1.6f, Hex(0xE08A5A), Hex(0xA84A2E), Hex(0x6A2818));
            c.Poly(Hex(0xF6D25E), new Vector2(8.5f, 8), new Vector2(13, 5), new Vector2(13, 8.5f));
            c.Set(11, 7, Hex(0xC99A2E));
            foreach (var (x, y) in new[] { (6, 12), (8, 12) }) c.Rect(x, y, 2, 1, Hex(0x8AB850));
            c.Line(3, 5, 5, 3, LeafG);
            c.Set(4, 5, LeafGL);
        });
        Add("long_roast", c =>
        {
            // A whole joint on a silver dish, tied and glazed, with apples and herbs round it.
            c.Ellipse(8, 12.6f, 7.8f, 2.8f, Hex(0x8E9CB8));
            c.Ellipse(8, 12, 7, 2.2f, Hex(0xE4ECF6));
            c.Ball(8, 8, 6.2f, 4.4f, Hex(0xF0A85C), Hex(0xB0602A), Hex(0x6E3416));
            foreach (int x in new[] { 5, 8, 11 }) c.VLine(x, 4, 11, Hex(0xF2E2B8));
            c.Line(4, 6, 7, 4, Hex(0xFFE0A8));
            c.Ball(2.5f, 11.5f, 1.7f, 1.7f, Hex(0xFF9A8A), RoseM, RoseD);
            c.Ball(13.5f, 11.5f, 1.7f, 1.7f, Hex(0xFF9A8A), RoseM, RoseD);
            c.Set(6, 3, LeafGL);
            c.Set(7, 2, LeafG);
            c.Set(9, 2, LeafG);
            c.Set(10, 3, LeafGL);
            c.HLine(5, 11, 13, LeafG);
        });

        // ───── Out of the garden ─────
        Add("harvest_basket", c =>
        {
            Color wl = Hex(0xE8C088), wm = Hex(0xB9854A), wd = Hex(0x7E5428);
            c.Ellipse(8, 7, 6, 6, wd);
            c.Ellipse(8, 7.6f, 4.8f, 5, Color.Transparent);
            c.Ball(4.5f, 8, 2.4f, 2.2f, TomL, TomM, TomD);
            c.Ball(8, 7, 2.6f, 2.4f, Hex(0xF09A48), Hex(0xE0782A), Hex(0xB85A1C));
            c.Ball(11.5f, 8, 2.2f, 2, LeafGL, LeafG, LeafGD);
            c.Line(10, 6, 12, 3, Hex(0xF08A2E));
            c.Poly(wm, new Vector2(1, 9), new Vector2(15, 9), new Vector2(13, 15), new Vector2(3, 15));
            for (int y = 9; y < 15; y++)
                for (int x = 1; x < 15; x++)
                    if (c.Get(x, y) == wm) c.Set(x, y, ((x / 2 + y) & 1) == 0 ? wm : y < 11 ? wl : wd);
            c.HLine(1, 14, 9, wl);
            // A checked cloth over the edge.
            c.Poly(CreamL, new Vector2(3, 9), new Vector2(8, 9), new Vector2(5, 13));
            c.Set(4, 10, RoseM);
            c.Set(6, 10, RoseM);
            c.Set(5, 11, RoseM);
        });
        Add("golden_pear", c =>
        {
            c.Ball(8, 10.5f, 4.8f, 4.5f, Hex(0xFFF6B8), Hex(0xF6C83E), Hex(0xC08A1A));
            c.Ball(8.5f, 6, 2.8f, 3, Hex(0xFFF6B8), Hex(0xF6C83E), Hex(0xC08A1A));
            c.Rect(6, 7, 4, 3, Hex(0xF6C83E));
            c.Set(5, 9, Color.White);
            c.Set(6, 8, Color.White);
            c.Line(9, 3, 10, 1, Hex(0x6E4426));
            c.Line(11, 2, 13, 1, LeafG);
            c.Line(11, 3, 13, 2, LeafGL);
            c.Set(2, 4, Hex(0xFFF0A0));
            c.Set(13, 7, Hex(0xFFF0A0));
        });
        Add("rose_bouquet", c =>
        {
            c.Poly(CreamM, new Vector2(3, 7), new Vector2(13, 7), new Vector2(8, 15.6f));
            c.Line(4, 8, 8, 14, CreamL);
            c.Line(12, 8, 9, 14, CreamD);
            foreach (var (x, y) in new[] { (3, 6), (13, 6), (5, 2), (11, 2) }) c.Set(x, y, LeafG);
            foreach (var (x, y) in new[] { (5, 6), (8, 7), (11, 6), (6, 3), (10, 3) }) PaintRose(c, x, y, RoseL, RoseM, RoseD);
            c.HLine(6, 10, 11, Hex(0x4E7FC4));
            c.Set(5, 12, Hex(0x4E7FC4));
            c.Set(11, 12, Hex(0x8AB4F0));
            c.Set(10, 13, Hex(0x4E7FC4));
        });
        Add("starmelon", c =>
        {
            c.Ball(8, 9, 6.3f, 5.6f, NightL, NightM, NightD);
            foreach (int x in new[] { 4, 8, 12 }) c.Line(x, 5, x + (x - 8) / 3, 13, NightD.Mix(NightM, 0.4f));
            foreach (var (x, y) in new[] { (5, 7), (10, 6), (7, 11), (12, 10), (3, 10) }) c.Set(x, y, Hex(0xFFF4B0));
            c.Set(10, 5, Hex(0xBFD0FF));
            c.Set(9, 6, Hex(0xBFD0FF));
            c.Set(11, 6, Hex(0xBFD0FF));
            c.Set(10, 7, Hex(0xBFD0FF));
            c.Line(8, 3, 9, 1, LeafGD);
            c.Line(10, 2, 12, 2, LeafG);
        });
        Add("emberfruit", c =>
        {
            Color l = Hex(0xFFE680), m = Hex(0xFF8A2A), d = Hex(0xC03418);
            c.Ball(5.5f, 10.5f, 3.8f, 3.8f, l, m, d);
            c.Ball(11, 9, 3.6f, 3.6f, l, m, d);
            c.Line(6, 7, 8, 2, Hex(0x5A2A1E));
            c.Line(11, 6, 9, 2, Hex(0x5A2A1E));
            c.Line(9, 2, 13, 1, Hex(0x8A3A3A));
            c.Line(9, 3, 12, 3, Hex(0xB04A3A));
            c.Set(4, 9, Color.White);
            c.Set(10, 7, Color.White);
            c.Set(2, 5, Hex(0xFFC04A));
            c.Set(14, 4, Hex(0xFFC04A));
        }, Hex(0x4A1410));

        // ───── By the water ─────
        Add(Bait.SilverLure, c =>
        {
            var (l, m, d) = Stones["silver"];
            c.Ball(7, 7, 5.2f, 2.9f, l, m, d);
            c.Poly(m, new Vector2(11, 7), new Vector2(14.5f, 4), new Vector2(14.5f, 10));
            c.Line(12, 7, 14, 5, l);
            c.Set(4, 6, Hex(0x2A3A7A));
            c.Set(5, 5, Color.White);
            c.Line(7, 7, 9, 8, d);
            c.Set(8, 5, Hex(0x8AB4F0));
            c.Set(10, 6, Hex(0x8AB4F0));
            c.Set(1, 6, PolishL);
            // The hook.
            c.VLine(7, 10, 13, IronD);
            c.HLine(5, 6, 14, IronD);
            c.Set(4, 13, IronD);
            c.Set(4, 12, IronM);
        });
        Add("silver_rod", c =>
        {
            var (l, m, d) = Stones["silver"];
            c.Line(2, 14, 13, 1, m);
            c.Line(3, 14, 13, 2, d);
            c.Line(6, 9, 12, 2, l);
            c.Rect(2, 12, 3, 3, Hex(0x2C3F8A));
            c.Set(2, 12, Hex(0x6A86D8));
            c.Set(7, 8, PolishM);
            c.Set(10, 5, PolishM);
            c.Ball(5, 11, 1.8f, 1.8f, PolishL, PolishM, PolishD);
            c.VLine(14, 2, 9, Hex(0xE8F0F4));
            c.Ball(14, 11, 1.4f, 1.6f, Hex(0xBFD8FF), Hex(0x5A8AE0), Hex(0x2C3F8A));
            c.Set(4, 4, Color.White);
        });
    }

    // ───────────────────────── Placed things ─────────────────────────

    static void BuildFineThings(Action<string, Canvas[]> add)
    {
        add("orchid_pot", new[] { MakeOrchid() });
        add("moon_lily", Enumerable.Range(0, 4).Select(MakeMoonLily).ToArray());
        add("aquarium", Enumerable.Range(0, 4).Select(MakeAquarium).ToArray());
        add("music_box", Enumerable.Range(0, 4).Select(MakeMusicBox).ToArray());
        add("telescope", new[] { MakeTelescope() });
        add("star_globe", Enumerable.Range(0, 4).Select(MakeStarGlobe).ToArray());
        add("giant_pumpkin", new[] { MakeGiantPumpkin() });
        // Their icons are painted for themselves: shrunk, none of them would be told apart.
        void Icon(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }
        Icon("orchid_pot", c =>
        {
            c.Line(8, 11, 6, 5, LeafGD);
            c.Line(6, 5, 11, 2, LeafGD);
            foreach (var (x, y) in new[] { (5, 5), (8, 3), (12, 2) }) PaintOrchidFlower(c, x, y);
            c.Line(8, 11, 4, 9, LeafG);
            c.Line(8, 11, 12, 9, LeafGL);
            c.Poly(Hex(0x5A7FC8), new Vector2(4.5f, 11), new Vector2(11.5f, 11), new Vector2(10, 15.5f), new Vector2(6, 15.5f));
            c.HLine(5, 11, 11, Hex(0x9CC0F4));
        });
        Icon("moon_lily", c =>
        {
            c.Line(8, 15, 8, 8, LeafGD);
            c.Ball(5, 13, 2.8f, 1.5f, LeafGL, LeafG, LeafGD);
            c.Ball(11, 12, 2.8f, 1.5f, LeafGL, LeafG, LeafGD);
            PaintMoonFlower(c, 8, 6, 1);
        });
        Icon("aquarium", c =>
        {
            c.Rect(1, 3, 14, 11, Hex(0x3E8EC8));
            c.Rect(1, 3, 14, 2, Hex(0xA8E4FA));
            c.Rect(1, 12, 14, 2, Hex(0xE4C888));
            c.HLine(1, 14, 2, WoodDark);
            c.HLine(1, 14, 14, WoodDark);
            c.VLine(3, 8, 11, LeafGL);
            c.VLine(4, 9, 11, LeafG);
            c.Rect(6, 7, 3, 2, Hex(0xFF8A2A));
            c.Set(9, 7, Hex(0xFFC04A));
            c.Rect(11, 10, 2, 1, Hex(0xFFE060));
            c.VLine(13, 5, 9, Hex(0xD8F6FF));
        });
        Icon("music_box", c =>
        {
            c.Rect(2, 9, 12, 5, Hex(0x8A2E3E));
            c.HLine(2, 13, 9, Hex(0xC85A66));
            c.HLine(2, 13, 14, PolishD);
            c.Rect(7, 11, 2, 2, PolishL);
            c.Poly(Hex(0x6E2432), new Vector2(2, 9), new Vector2(3, 2), new Vector2(14, 2), new Vector2(14, 9));
            c.Rect(4, 3, 9, 5, Hex(0xBFD8F0));
            c.Set(8, 3, Hex(0xF4C8A0));
            c.VLine(8, 4, 5, PinkM);
            c.HLine(7, 9, 6, PinkL);
            c.VLine(8, 7, 8, Hex(0xF4C8A0));
        });
        Icon("telescope", c =>
        {
            c.Line(8, 9, 4, 15, WoodDark);
            c.Line(8, 9, 12, 15, WoodDark);
            c.Line(8, 9, 8, 14, Wood);
            c.Line(3, 9, 13, 3, PolishM, 3);
            c.Line(3, 8, 12, 3, PolishL);
            c.Line(12, 2, 14, 5, PolishD);
            c.Set(14, 3, Hex(0x9CD8FF));
        });
        Icon("star_globe", c =>
        {
            c.Ball(8, 7, 5.6f, 5.6f, NightL, NightM, NightD);
            c.Line(2, 9, 13, 4, PolishM);
            foreach (var (x, y) in new[] { (6, 4), (10, 7), (5, 7), (8, 10), (11, 4) }) c.Set(x, y, Hex(0xFFF4B0));
            c.Rect(7, 13, 3, 1, PolishM);
            c.HLine(5, 11, 14, PolishL);
        });
        Icon("giant_pumpkin", c =>
        {
            c.Ball(8, 9.5f, 7.4f, 5.6f, Hex(0xFFB868), Hex(0xE88030), Hex(0xB04E18));
            foreach (var (x, h) in new[] { (4, 3), (8, 4), (12, 3) }) c.VLine(x, 9 - h, 10 + h, Hex(0xC05E1E));
            c.Rect(7, 1, 3, 4, Hex(0x6B8E3A));
            c.Set(10, 1, Hex(0x6B8E3A));
            c.Set(4, 7, Hex(0xFFE0A8));
        });
    }

    static void PaintOrchidFlower(Canvas c, int x, int y)
    {
        c.Set(x, y - 1, Color.White);
        c.HLine(x - 1, x + 1, y, Color.White);
        c.Set(x, y, Hex(0xB04AB8));
        c.Set(x - 1, y + 1, Hex(0xE8DCF4));
        c.Set(x + 1, y + 1, Hex(0xE8DCF4));
        c.Set(x, y + 1, Hex(0xF2C14E));
    }

    /// <summary>A lily of moonlight: six petals open round a bright heart.</summary>
    static void PaintMoonFlower(Canvas c, int x, int y, float glow)
    {
        Color l = Hex(0xFFFFFF), m = Hex(0xBFD4FF), d = Hex(0x7E96E0);
        c.Poly(d, new Vector2(x - 6, y - 1), new Vector2(x + 0.5f, y + 4), new Vector2(x + 7, y - 1), new Vector2(x + 0.5f, y + 1));
        c.Poly(m, new Vector2(x - 4, y - 5), new Vector2(x + 0.5f, y + 3), new Vector2(x - 2, y + 2.5f));
        c.Poly(m, new Vector2(x + 5, y - 5), new Vector2(x + 0.5f, y + 3), new Vector2(x + 3, y + 2.5f));
        c.Poly(l, new Vector2(x - 1, y + 3), new Vector2(x + 0.5f, y - 6), new Vector2(x + 2, y + 3));
        c.Set(x, y, Hex(0xFFF4B0).Mix(Color.White, glow * 0.5f));
        c.Set(x, y + 1, Hex(0xFFE070));
        c.Set(x + 1, y, Hex(0xFFE070));
    }

    /// <summary>A white orchid on two long stems in a blue glazed pot.</summary>
    static Canvas MakeOrchid()
    {
        var c = new Canvas(16, 26);
        c.Line(8, 18, 5, 8, LeafGD);
        c.Line(5, 8, 9, 3, LeafGD);
        c.Line(9, 3, 13, 5, LeafGD);
        c.Line(8, 18, 11, 11, LeafGD);
        c.Line(11, 11, 14, 10, LeafGD);
        foreach (var (x, y) in new[] { (4, 9), (5, 5), (9, 3), (13, 5), (11, 11), (14, 10) }) PaintOrchidFlower(c, x, y);
        c.Poly(LeafG, new Vector2(8, 18), new Vector2(1, 15), new Vector2(3, 18));
        c.Poly(LeafGL, new Vector2(8, 18), new Vector2(15, 16), new Vector2(12, 18.5f));
        Color l = Hex(0x9CC0F4), m = Hex(0x5A7FC8), d = Hex(0x34508E);
        c.Poly(m, new Vector2(3, 18), new Vector2(13, 18), new Vector2(11, 25.5f), new Vector2(5, 25.5f));
        c.HLine(3, 12, 18, l);
        c.HLine(3, 12, 19, l.Mix(m, 0.5f));
        c.Line(4, 20, 5, 24, l);
        c.Line(11, 20, 10, 24, d);
        c.HLine(5, 10, 22, Color.White);
        return c;
    }

    /// <summary>A moon lily in a dark stone bowl; its light swells and sinks.</summary>
    static Canvas MakeMoonLily(int frame)
    {
        var c = new Canvas(18, 28);
        float glow = frame switch { 0 => 0, 2 => 1, _ => 0.5f };
        c.Line(9, 21, 9, 10, LeafGD);
        c.Line(9, 20, 4, 15, LeafGD);
        c.Line(9, 20, 14, 16, LeafGD);
        c.Poly(LeafG, new Vector2(9, 21), new Vector2(1, 18), new Vector2(5, 21.5f));
        c.Poly(LeafGL, new Vector2(9, 21), new Vector2(17, 19), new Vector2(13, 21.5f));
        PaintMoonFlower(c, 8, 7, glow);
        // Two buds, not open yet.
        c.Ball(4, 13.5f, 1.4f, 2, Color.White, Hex(0xBFD4FF), Hex(0x7E96E0));
        c.Ball(14, 14.5f, 1.4f, 2, Color.White, Hex(0xBFD4FF), Hex(0x7E96E0));
        c.Poly(Hex(0x4E5470), new Vector2(3, 21), new Vector2(15, 21), new Vector2(12.5f, 27.5f), new Vector2(5.5f, 27.5f));
        c.HLine(3, 14, 21, Hex(0x8A92B4));
        c.HLine(5, 12, 24, Hex(0x9CB4F0).Mul(0.7f + glow * 0.3f));
        // Motes of light over it.
        foreach (var (x, y, f) in new[] { (2, 8, 0), (15, 5, 1), (13, 11, 2), (4, 3, 3) })
            if ((f + frame) % 4 < 2) c.Set(x, y, Hex(0xE8F0FF));
        return c;
    }

    /// <summary>A tank on a wooden stand: sand, weed, a castle, and three fish on their rounds.</summary>
    static Canvas MakeAquarium(int frame)
    {
        var c = new Canvas(24, 26);
        const int left = 1, right = 22, top = 4, bottom = 18;
        for (int y = top; y <= bottom; y++) c.HLine(left, right, y, Hex(0x8ADCF6).Mix(Hex(0x1E5E9E), (y - top) / (float)(bottom - top)));
        c.HLine(left, right, top, Hex(0xE4FAFF));
        c.HLine(left, right, bottom, Hex(0xC9A860));
        c.HLine(left, right, bottom - 1, Hex(0xEED69C));
        for (int x = left; x < right; x += 3) c.Set(x, bottom - 2, Hex(0xEED69C));
        // The castle.
        c.Rect(15, 11, 6, 6, Hex(0xB8B4C8));
        c.Rect(14, 9, 2, 8, Hex(0xD4D0E0));
        c.Rect(20, 9, 2, 8, Hex(0x8E8AA4));
        c.Set(17, 10, Hex(0xB8B4C8));
        c.Set(19, 10, Hex(0xB8B4C8));
        c.Rect(17, 14, 2, 3, Hex(0x2E3A5E));
        // Weed, swaying.
        int sway = frame is 1 or 2 ? 1 : 0;
        c.Line(4, 16, 3 + sway, 8, LeafG);
        c.Line(6, 16, 7 - sway, 11, LeafGL);
        // The fish.
        void Fish(int x, int y, bool right_, Color body, Color fin)
        {
            c.Rect(x, y, 3, 2, body);
            c.Set(right_ ? x - 1 : x + 3, y, fin);
            c.Set(right_ ? x + 2 : x, y, Hex(0x2A1A1A));
        }
        Fish(8 + new[] { 0, 2, 4, 2 }[frame], 7, frame < 2, Hex(0xFF8A2A), Hex(0xFFD27A));
        Fish(13 - new[] { 0, 1, 2, 1 }[frame], 12, frame >= 2, Hex(0xF25A78), Hex(0xFFB0C0));
        Fish(9 + new[] { 1, 0, 0, 1 }[frame], 14, frame is 2 or 3, Hex(0xFFE060), Hex(0xFFF4B0));
        c.Set(11, 11 - frame, Hex(0xE4FAFF));
        c.Set(18, 8 - frame, Hex(0xE4FAFF));
        // Brass edges, a gleam on the glass, and the stand.
        c.VLine(0, top - 1, bottom + 1, PolishM);
        c.VLine(23, top - 1, bottom + 1, PolishD);
        c.HLine(0, 23, top - 1, PolishL);
        c.HLine(0, 23, bottom + 1, PolishM);
        c.Line(3, 9, 6, 6, Hex(0xD8F6FF));
        c.Rect(1, 20, 22, 3, Wood);
        c.HLine(1, 22, 20, WoodLight);
        c.Rect(2, 23, 2, 3, WoodDark);
        c.Rect(20, 23, 2, 3, WoodDark);
        return c;
    }

    /// <summary>A red box with its lid up and a mirror in it, and before the mirror a dancer turning on one toe.</summary>
    static Canvas MakeMusicBox(int frame)
    {
        var c = new Canvas(16, 20);
        c.Poly(Hex(0x6E2432), new Vector2(1, 13), new Vector2(2, 2), new Vector2(14, 2), new Vector2(15, 13));
        c.Rect(3, 3, 10, 9, Hex(0xA8C4E4));
        c.Line(4, 9, 9, 4, Hex(0xE4F0FF));
        c.HLine(2, 13, 2, PolishL);
        // The dancer: her skirt swings, her arms go up and out.
        Color skin = Hex(0xF4C8A0), dress = PinkM, light = PinkL;
        c.Rect(7, 4, 2, 2, skin);
        c.HLine(7, 8, 3, Hex(0x6E3A22));
        c.VLine(7, 6, 7, dress);
        c.VLine(8, 6, 7, light);
        switch (frame)
        {
            case 0: c.HLine(5, 10, 9, dress); c.HLine(6, 9, 8, light); c.Set(5, 5, skin); c.Set(10, 5, skin); c.Set(6, 6, skin); c.Set(9, 6, skin); break;
            case 1: c.HLine(6, 10, 9, dress); c.HLine(6, 9, 8, light); c.Set(9, 4, skin); c.Set(9, 5, skin); c.Set(5, 7, skin); c.Set(6, 6, skin); break;
            case 2: c.HLine(5, 10, 9, light); c.HLine(6, 9, 8, dress); c.Set(5, 7, skin); c.Set(10, 7, skin); c.Set(6, 6, skin); c.Set(9, 6, skin); break;
            default: c.HLine(5, 9, 9, dress); c.HLine(6, 9, 8, light); c.Set(6, 4, skin); c.Set(6, 5, skin); c.Set(10, 7, skin); c.Set(9, 6, skin); break;
        }
        c.VLine(frame % 2 == 0 ? 7 : 8, 10, 12, skin);
        // The box.
        c.Rect(0, 13, 16, 6, Hex(0x9A3446));
        c.HLine(0, 15, 13, Hex(0xD0687A));
        c.HLine(0, 15, 18, Hex(0x5E1C2A));
        c.HLine(1, 14, 16, PolishM);
        c.Rect(7, 15, 2, 3, PolishL);
        foreach (int x in new[] { 0, 15 }) c.VLine(x, 14, 18, PolishD);
        return c;
    }

    /// <summary>A brass telescope on three wooden legs, looking up.</summary>
    static Canvas MakeTelescope()
    {
        var c = new Canvas(24, 28);
        c.Line(11, 13, 4, 27, WoodDark, 2);
        c.Line(11, 13, 18, 27, WoodDark, 2);
        c.Line(11, 13, 11, 25, Wood, 2);
        c.Line(5, 25, 11, 13, WoodLight);
        c.HLine(8, 15, 20, PolishD);
        c.Line(3, 16, 19, 5, PolishM, 4);
        c.Line(3, 15, 18, 4, PolishL);
        c.Line(5, 18, 20, 8, PolishD);
        c.Line(9, 11, 12, 15, PolishD);
        c.Line(14, 7, 17, 11, PolishD);
        c.Line(18, 2, 22, 8, PolishL, 2);
        c.Line(20, 3, 22, 6, Hex(0x9CD8FF));
        c.Rect(1, 16, 3, 3, Hex(0x3A2A22));
        c.Ball(12, 13.5f, 2, 2, PolishL, PolishM, PolishD);
        return c;
    }

    /// <summary>The night sky in a ball of glass, turning in a brass ring.</summary>
    static Canvas MakeStarGlobe(int frame)
    {
        var c = new Canvas(20, 28);
        c.Ball(10, 10, 8.4f, 8.4f, NightL, NightM, NightD);
        // Stars that go round: those at the back are hidden.
        var rng = new Random(77);
        for (int i = 0; i < 22; i++)
        {
            float lat = (float)rng.NextDouble() * 2 - 1, lon = (float)rng.NextDouble() * MathF.Tau + frame * MathF.Tau / 16;
            float r = MathF.Sqrt(1 - lat * lat);
            if (MathF.Cos(lon) < 0.1f) continue;
            int x = (int)MathF.Round(9.5f + MathF.Sin(lon) * r * 7.2f), y = (int)MathF.Round(9.5f + lat * 7.2f);
            c.Set(x, y, i % 4 == 0 ? Color.White : i % 3 == 0 ? Hex(0xBFD8FF) : Hex(0xFFF0A0));
        }
        c.Line(5, 6, 7, 4, Hex(0xBFD0FF));
        // The ring, tilted, and the foot.
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * MathF.PI;
            c.Set((int)MathF.Round(9.5f - MathF.Cos(a) * 9.4f), (int)MathF.Round(11 + MathF.Sin(a) * 3.4f - MathF.Cos(a) * 1.5f), i < 14 ? PolishL : PolishM);
        }
        c.Set(9, 0, PolishL);
        c.Set(10, 0, PolishM);
        c.Rect(9, 19, 2, 5, PolishM);
        c.VLine(9, 19, 23, PolishL);
        c.Ellipse(10, 25.5f, 6, 1.8f, PolishD);
        c.Ellipse(10, 24.8f, 5.4f, 1.4f, PolishM);
        c.HLine(6, 12, 24, PolishL);
        return c;
    }

    /// <summary>The prize of the harvest: as high as a wheelbarrow and twice as heavy, with a blue ribbon on it.</summary>
    static Canvas MakeGiantPumpkin()
    {
        var c = new Canvas(30, 26);
        Color l = Hex(0xFFB868), m = Hex(0xE88030), d = Hex(0xB04E18), groove = Hex(0xBE5C1C);
        c.Ball(6.5f, 16, 6, 8, l, m, d);
        c.Ball(23.5f, 16, 6, 8, l, m, d);
        c.Ball(11, 15.5f, 6.4f, 9.4f, l, m, d);
        c.Ball(19, 15.5f, 6.4f, 9.4f, l, m, d);
        c.Ball(15, 15.5f, 5.4f, 9.8f, l, m, d);
        foreach (var (x, dx) in new[] { (10, -1), (20, 1) })
            for (int y = 8; y < 24; y++)
                c.Set(x + (int)MathF.Round(dx * MathF.Sin((y - 7) / 17f * MathF.PI) * 1.6f), y, groove);
        foreach (var (x, dx) in new[] { (6, -1), (24, 1) })
            for (int y = 10; y < 23; y++)
                c.Set(x + (int)MathF.Round(dx * MathF.Sin((y - 9) / 14f * MathF.PI) * 1.8f), y, groove);
        c.Line(5, 11, 4, 14, Hex(0xFFE0A8));
        c.Line(13, 9, 12, 13, Hex(0xFFE0A8));
        // The stalk and a leaf.
        c.Rect(13, 2, 4, 5, Hex(0x6B8E3A));
        c.VLine(13, 2, 6, Hex(0x9CC05A));
        c.Rect(16, 1, 3, 2, Hex(0x557F30));
        c.Ball(21, 5.5f, 3.6f, 2.2f, LeafGL, LeafG, LeafGD);
        c.Line(11, 5, 9, 3, LeafGD);
        c.Set(8, 4, LeafGD);
        // First prize.
        c.Ball(15, 15, 2.8f, 2.8f, Hex(0x9CC0FF), Hex(0x3E6AD0), Hex(0x22408A));
        c.Rect(14, 14, 2, 2, Color.White);
        c.Line(13, 18, 12, 22, Hex(0x3E6AD0), 2);
        c.Line(16, 18, 17, 22, Hex(0x3E6AD0), 2);
        return c;
    }

    // ───────────────────────── Bruno's rare crops ─────────────────────────

    /// <summary>Growing and ripe art for the crops only Bruno's drawer has the seeds of.</summary>
    static void PaintRareCrop(Canvas c, string id, bool ripe)
    {
        switch (id)
        {
            case "starmelon":
            {
                c.Line(1, Base - 1, 15, Base - 2, LeafGD);
                c.Ball(3.5f, Base - 5, 3.2f, 2.6f, Hex(0x7AB8A0), Hex(0x3E8A78), Hex(0x24584E));
                c.Ball(12.5f, Base - 6, 3.2f, 2.6f, Hex(0x7AB8A0), Hex(0x3E8A78), Hex(0x24584E));
                if (ripe)
                {
                    c.Ball(8, Base - 3, 6.4f, 5.2f, NightL, NightM, NightD);
                    foreach (var (x, y) in new[] { (4, -4), (7, -6), (11, -5), (6, -1), (10, -2), (13, -3), (8, 0) }) c.Set(x, Base + y, Hex(0xFFF4B0));
                    c.Set(7, Base - 7, Hex(0xBFD0FF));
                    c.Set(6, Base - 6, Hex(0xBFD0FF));
                    c.Set(8, Base - 6, Hex(0xBFD0FF));
                    c.Set(7, Base - 5, Hex(0xBFD0FF));
                    c.Line(8, Base - 9, 10, Base - 11, LeafGD);
                }
                else
                {
                    // A flower like a small star, and a melon that's still pale.
                    c.Ball(8, Base - 1, 2.8f, 2.2f, Hex(0xB8C8F4), Hex(0x7A8ED0), Hex(0x4A5A98));
                    c.HLine(11, 13, Base - 9, Hex(0xFFF4B0));
                    c.VLine(12, Base - 10, Base - 8, Hex(0xFFF4B0));
                }
                break;
            }
            case "emberfruit":
            {
                // A bush with dark red leaves on charred wood.
                Color ll = Hex(0xD8705A), lm = Hex(0x96383A), ld = Hex(0x561E2A), bark = Hex(0x3E2420);
                float s = ripe ? 1 : 0.75f;
                c.Line(8, Base, 8, Base - (int)(9 * s), bark, 2);
                c.Line(8, Base - 3, 4, Base - (int)(9 * s), bark);
                c.Line(9, Base - 3, 13, Base - (int)(10 * s), bark);
                foreach (var (dx, dy, r) in new[] { (-4.5f, -8f, 3f), (4.5f, -9f, 3f), (0f, -13f, 3.4f), (0f, -7f, 2.6f) }) c.Ball(8 + dx * s, Base + dy * s, r * s + 0.4f, r * 0.8f * s + 0.4f, ll, lm, ld);
                if (ripe)
                    foreach (var (x, y) in new[] { (3.5f, -5.5f), (12.5f, -6.5f), (8f, -10f), (5f, -11.5f), (11.5f, -12.5f) })
                    {
                        c.Ball(x, Base + y, 1.9f, 1.9f, Hex(0xFFF0A0), Hex(0xFF9A30), Hex(0xD8461C));
                        c.Set((int)x, (int)(Base + y) - 1, Color.White);
                    }
                else
                    foreach (var (x, y) in new[] { (5, -6), (10, -8), (8, -4) }) c.Set(x, Base + y, Hex(0xFFB050));
                break;
            }
        }
    }
}
