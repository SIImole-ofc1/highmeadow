using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Icons for the hunt: raw cuts of meat, and the hearty dishes cooked from them and the garden.</summary>
public static partial class Sprites
{
    static readonly Color BoneL = Hex(0xFFFBF0), BoneM = Hex(0xEDE2CC);
    static readonly Color RoastL = Hex(0xE0A060), RoastM = Hex(0xB0682E), RoastD = Hex(0x74401C);
    static readonly Color CheeseL = Hex(0xFFE890), CheeseM = Hex(0xF2C64A), CheeseD = Hex(0xC08E22);
    static readonly Color SalamiL = Hex(0xD8606A), SalamiM = Hex(0xA83442), SalamiD = Hex(0x6A1C2A);

    static void BuildHuntItems()
    {
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // ── Raw meat ──
        Add("venison", c =>
        {
            c.Ball(8, 9, 6.5f, 4.6f, Hex(0xD0505A), Hex(0xA8323E), Hex(0x6E1C28));
            c.Line(4, 8, 11, 6, Hex(0xF2D8D0));
            c.Line(6, 11, 12, 10, Hex(0xE8C4BC));
            c.Ball(12, 8, 1.6f, 1.6f, BoneL, BoneM, Hex(0xC8BCA4));
        });
        Add("boar_meat", c =>
        {
            c.Ball(8, 9.5f, 6.5f, 4.3f, Hex(0xE07880), Hex(0xB84C58), Hex(0x7A2C36));
            c.Ellipse(8, 6.2f, 6, 1.6f, Hex(0xFFF2E2)); // a thick rim of fat
            c.Line(4, 10, 12, 9, Hex(0xF6D6CC));
        });
        Add("rabbit_meat", c => PaintDrumstick(c, Hex(0xF4B0A8), Hex(0xDC8480), Hex(0xA45452), 0.85f));
        Add("duck_meat", c => PaintDrumstick(c, Hex(0xF09A92), Hex(0xCC6C6A), Hex(0x8E4040), 1.05f));
        Add("game_meat", c =>
        {
            c.Ball(6, 10, 3.4f, 2.8f, Hex(0xE88A88), Hex(0xC05A5C), Hex(0x803438));
            c.Ball(11, 8, 3f, 2.5f, Hex(0xE88A88), Hex(0xC05A5C), Hex(0x803438));
            c.Set(5, 9, Hex(0xF6D6CC));
            c.Set(10, 7, Hex(0xF6D6CC));
        });

        // ── Cooked ──
        Add("cheese", c =>
        {
            c.Poly(CheeseM, new Vector2(1, 12), new Vector2(14, 6), new Vector2(15, 13), new Vector2(2, 14));
            c.Poly(CheeseL, new Vector2(1, 12), new Vector2(14, 6), new Vector2(11, 6), new Vector2(3, 10));
            c.HLine(2, 14, 13, CheeseD);
            foreach (var (x, y) in new[] { (6, 11), (10, 10), (12, 12), (8, 12) }) c.Set(x, y, CheeseD);
        });
        Add("roast_meat", c => PaintDrumstick(c, RoastL, RoastM, RoastD, 1.1f));
        Add("steak", c =>
        {
            PaintPlate(c);
            c.Ball(8, 9.5f, 5.6f, 3.4f, Hex(0x9A5A36), Hex(0x6E3A20), Hex(0x4A2414));
            for (int x = 5; x <= 11; x += 3) c.Line(x, 11, x + 2, 8, Hex(0x3A1C10));
            c.Ellipse(11.5f, 8, 1.6f, 1, Hex(0xF2E2CC)); // the fat edge
            c.Set(4, 8, LeafGL);
            c.Set(5, 7, LeafG);
        });
        Add("burger", c =>
        {
            c.Ball(8, 5.5f, 6.5f, 3.6f, CrustL, CrustM, CrustD);   // top bun
            foreach (var (x, y) in new[] { (5, 4), (8, 3), (11, 4), (7, 5) }) c.Set(x, y, Hex(0xFFF4D8));
            c.HLine(1, 14, 8, LeafG);                               // lettuce
            c.Set(2, 9, LeafGD);
            c.Set(13, 9, LeafGD);
            c.HLine(2, 13, 9, TomM);                                // tomato
            c.Rect(2, 10, 12, 2, Hex(0x5A3220));                    // patty
            c.HLine(3, 12, 10, CheeseM);
            c.Rect(2, 12, 12, 2, CrustM);                           // bottom bun
            c.HLine(3, 12, 14, CrustD);
        });
        Add("pizza", c => PaintPizza(c, false));
        Add("salami_pizza", c => PaintPizza(c, true));
        Add("salami", c =>
        {
            c.Line(2, 12, 11, 4, SalamiM, 4);
            c.Line(2, 11, 10, 4, SalamiL);
            foreach (var (x, y) in new[] { (5, 10), (7, 8), (9, 7), (4, 12) }) c.Set(x, y, Hex(0xF6E0D8));
            c.Ellipse(12.5f, 4, 2.4f, 2.4f, SalamiM);                // the cut end
            c.Ellipse(12.5f, 4, 1.6f, 1.6f, SalamiL);
            c.Set(12, 4, Hex(0xF6E0D8));
            c.Set(13, 3, Hex(0xF6E0D8));
            c.Line(1, 13, 0, 15, Hex(0xC8BCA4));                       // the string
        });
        Add("sandwich", c =>
        {
            c.Poly(CrustM, new Vector2(1, 13), new Vector2(14, 13), new Vector2(8, 3));
            c.Poly(Hex(0xF6E6C4), new Vector2(3, 12), new Vector2(12, 12), new Vector2(8, 5));
            c.HLine(2, 13, 10, LeafG);
            c.HLine(3, 12, 11, SalamiM);
            c.HLine(3, 12, 12, CheeseM);
            c.HLine(1, 14, 13, CrustD);
            c.Rect(1, 14, 14, 1, CrustM);
        });
        Add("rabbit_stew", c => PaintSoup(c, Hex(0xB88A5A), Hex(0x8A5E36), (5, 7, Hex(0xF08A2E)), (9, 8, Hex(0xF08A2E)),
            (7, 7, Hex(0xF2E2B0)), (11, 7, Hex(0xD89090)), (10, 7, LeafGL)));
        Add("hunters_stew", c => PaintSoup(c, Hex(0x8E5A34), Hex(0x5E3A20), (5, 7, Hex(0xE8B050)), (6, 7, Hex(0xE8B050)),
            (9, 8, Hex(0x3A2016)), (10, 7, Hex(0x3A2016)), (12, 8, LeafGL), (8, 7, Hex(0xF2E2B0))));
        Add("goulash", c => PaintSoup(c, Hex(0xE0603A), Hex(0xA83A22), (5, 8, Hex(0x5A3220)), (8, 7, Hex(0x5A3220)),
            (10, 8, Hex(0xF2E2B0)), (11, 7, LeafGL), (7, 8, Hex(0x5A3220))));
        Add("pumpkin_soup", c => PaintSoup(c, Hex(0xFFAA4A), Hex(0xE07A1E), (6, 7, CreamL), (7, 7, CreamL), (8, 8, CreamM), (11, 8, Hex(0x5E8A3A))));
        Add("carrot_soup", c => PaintSoup(c, Hex(0xFFC070), Hex(0xF08A2E), (7, 7, CreamL), (10, 8, LeafGL), (11, 7, LeafG)));
        Add("kale_soup", c => PaintSoup(c, Hex(0x8CC870), Hex(0x4E8A3A), (5, 8, Hex(0x2E5A2A)), (9, 7, Hex(0x2E5A2A)), (11, 8, Hex(0xF2E2B0))));
        Add("leek_soup", c => PaintSoup(c, Hex(0xE6EEC0), Hex(0xB8C890), (6, 7, LeafGL), (9, 8, LeafG), (11, 7, LeafGL)));
        Add("fish_soup", c => PaintSoup(c, Hex(0xF2D488), Hex(0xD0A848), (5, 8, Hex(0xFFF6EA)), (6, 8, Hex(0xFFF6EA)),
            (9, 7, Hex(0xF08A2E)), (11, 8, LeafGL)));
        Add("roast_duck", c =>
        {
            PaintPlate(c);
            c.Ball(7.5f, 8.5f, 5.2f, 3.6f, RoastL, RoastM, RoastD);
            c.Line(11, 9, 13, 7, RoastM, 2);
            c.Set(14, 6, BoneL);
            c.Set(14, 7, BoneM);
            foreach (var (x, y) in new[] { (3, 11), (4, 12), (12, 11), (11, 12) }) c.Set(x, y, BerryM);
            c.Set(6, 7, Hex(0xF6D090));
        });
        Add("meat_pie", c =>
        {
            c.Poly(Hex(0x8A8C98), new Vector2(0.5f, 9), new Vector2(15.5f, 9), new Vector2(13.5f, 14.5f), new Vector2(2.5f, 14.5f));
            c.HLine(2, 13, 13, Hex(0x5E5F6B));
            c.Ellipse(8, 8.5f, 7, 3.4f, CrustD);
            c.Ellipse(8, 8.2f, 6.2f, 2.8f, CrustM);
            c.Ellipse(8, 7.8f, 4.5f, 1.8f, CrustL);
            c.Line(6, 9, 10, 7, CrustD);    // a cross cut in the lid
            c.Line(6, 7, 10, 9, CrustD);
            c.Set(8, 8, Hex(0x5A3220));
            c.Set(4, 4, Hex(0xE8E4DA));     // a wisp of steam
            c.Set(5, 3, Hex(0xE8E4DA));
            c.Set(11, 3, Hex(0xE8E4DA));
        });
        Add("bacon_eggs", c =>
        {
            PaintPlate(c);
            foreach (var x in new[] { 5.5f, 10.5f })
            {
                c.Ellipse(x, 10, 3, 2.2f, Hex(0xFFFFFF));
                c.Ball(x, 9.6f, 1.2f, 1.1f, Hex(0xFFE27A), Hex(0xF2A81E), Hex(0xC07A10));
            }
            for (int i = 0; i < 2; i++)
            {
                int y = 6 + i * 2;
                for (int x = 3; x <= 13; x++) c.Set(x, y + ((x / 2) % 2), x % 3 == 0 ? Hex(0xF6D6CC) : Hex(0xC04A4A));
            }
        });
        Add("jerky", c =>
        {
            for (int i = 0; i < 3; i++)
            {
                int o = i * 3;
                c.Line(2 + o, 13, 6 + o, 3, Hex(0x6E3A20), 2);
                c.Line(2 + o, 12, 5 + o, 4, Hex(0x9A5A30));
            }
        });
        Add("fries", c =>
        {
            for (int i = 0; i < 6; i++)
            {
                int x = 3 + i * 2;
                c.VLine(x, 2 + (i % 2) * 2, 8, Hex(0xFFD860));
                c.Set(x, 2 + (i % 2) * 2, Hex(0xFFF0A8));
            }
            c.Poly(Hex(0xD8402E), new Vector2(2, 7), new Vector2(14, 7), new Vector2(12.5f, 15), new Vector2(3.5f, 15));
            c.Poly(Hex(0xF26A4E), new Vector2(2, 7), new Vector2(8, 7), new Vector2(7, 15), new Vector2(3.5f, 15));
            c.Rect(6, 10, 4, 2, Hex(0xFFE27A));
        });
        Add("blueberry_muffin", c =>
        {
            c.Poly(Hex(0xF2E6D0), new Vector2(3, 8), new Vector2(13, 8), new Vector2(11.5f, 15), new Vector2(4.5f, 15));
            for (int x = 4; x <= 12; x += 2) c.VLine(x, 9, 14, Hex(0xD8C4A0));
            c.Ball(8, 6.5f, 6, 4, CrustL, CrustM, CrustD);
            foreach (var (x, y) in new[] { (5, 6), (8, 4), (10, 7), (7, 7), (11, 5) })
                c.Set(x, y, Hex(0x3A3A8A));
        });
    }

    /// <summary>A leg of meat on the bone.</summary>
    static void PaintDrumstick(Canvas c, Color l, Color m, Color d, float size)
    {
        c.Line(9, 10, 13, 14, BoneM, 2);
        c.Ball(13.5f, 13, 1.3f, 1.3f, BoneL, BoneM, Hex(0xC8BCA4));
        c.Ball(12.5f, 14.5f, 1.3f, 1.2f, BoneL, BoneM, Hex(0xC8BCA4));
        c.Ball(7, 7.5f, 5.2f * size, 4.4f * size, l, m, d);
        c.Set(5, 5, Color.White * 0.7f);
    }

    static void PaintPizza(Canvas c, bool salami)
    {
        c.Ellipse(8, 9, 7.5f, 5.5f, CrustM);
        c.Ellipse(8, 8.6f, 6.4f, 4.5f, Hex(0xD8402E));
        c.Ellipse(7.5f, 8.4f, 5.2f, 3.6f, CheeseL);
        foreach (var (x, y) in new[] { (5, 9), (10, 7), (8, 11), (11, 10) }) c.Set(x, y, CheeseM);
        if (salami)
            foreach (var (x, y) in new[] { (5f, 7.5f), (10f, 9.5f), (7.5f, 10.5f), (10.5f, 6.5f) })
            {
                c.Ellipse(x, y, 1.4f, 1.1f, SalamiM);
                c.Set((int)x, (int)y, SalamiL);
            }
        else
        {
            c.Set(6, 7, LeafG);
            c.Set(9, 10, LeafG);
            c.Set(11, 8, LeafG);
        }
        c.HLine(3, 13, 14, CrustD);
    }
}
