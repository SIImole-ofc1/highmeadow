using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Things the farmer can place: torches, campfires, chests, crafting stations, fences and furniture.
/// Each sprite stands on the bottom of its tile, centred; flat ones (the rug) lie centred on it.
/// </summary>
public static partial class Sprites
{
    /// <summary>World sprites by item id: animation frames, or [closed, open] for the gate.</summary>
    public static readonly Dictionary<string, Texture2D[]> Placed = new();

    static readonly Color FlameL = Hex(0xFFF6C0), FlameM = Hex(0xFFC24A), FlameD = Hex(0xE8642A);
    static readonly Color Quilt = Hex(0xB5452F), QuiltLight = Hex(0xD9663E), QuiltDark = Hex(0x7A2A22);

    static void BuildPlaceables()
    {
        Placed.Clear();
        void Add(string id, params Canvas[] frames)
        {
            foreach (var f in frames) f.Outline(Outline);
            Placed[id] = frames.Select((f, i) => Bake(f, $"placed_{id}{i}")).ToArray();
            Icons[id] = Bake(IconOf(frames[0]), "icon_" + id);
        }

        Add("torch", MakeTorch(0), MakeTorch(1));
        Add("campfire", MakeCampfire(0), MakeCampfire(1));
        Add("chest", MakeChest());
        Add("workbench", MakeWorkbench());
        Add("furnace", MakeFurnace(0), MakeFurnace(1));
        Add("gate", MakeGate(false), MakeGate(true));
        Add("bed", MakeBed());
        Add("table", MakeTable());
        Add("chair", MakeChair());
        Add("bookshelf", MakeBookshelf());
        Add("rug", MakeRug());
        Add("potted_plant", MakePottedPlant());
        Add("floor_lamp", MakeFloorLamp());
        Add("fireplace", MakeFireplace(0), MakeFireplace(1));
        Add("wardrobe", MakeWardrobe());
        Add("painting", MakePainting());

        // Fences and lamp posts reuse the meadow's own fence and lantern.
        var fence = new Canvas(16, 16);
        PaintFencePost(fence);
        fence.Outline(Outline);
        Icons["fence"] = Bake(fence, "icon_fence");
        var lamp = MakeLampPost();
        lamp.Outline(Outline);
        Placed["lamp_post"] = new[] { Bake(lamp, "placed_lamp_post") };
        Icons["lamp_post"] = Bake(IconOf(lamp), "icon_lamp_post");
    }

    /// <summary>Shrinks a world sprite to fit a 16x16 icon, keeping the pixels crisp.</summary>
    static Canvas IconOf(Canvas src)
    {
        var icon = new Canvas(16, 16);
        int scale = Math.Max(1, (int)MathF.Ceiling(Math.Max(src.W, src.H) / 16f));
        int w = src.W / scale, h = src.H / scale;
        int ox = (16 - w) / 2, oy = (16 - h) / 2;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Take the first solid pixel in each block, so outlines survive the shrink.
                Color best = Color.Transparent;
                for (int by = 0; by < scale && best.A == 0; by++)
                    for (int bx = 0; bx < scale && best.A == 0; bx++)
                        best = src.Get(x * scale + bx, y * scale + by);
                if (best.A > 0) icon.Set(ox + x, oy + y, best);
            }
        return icon;
    }

    static void PaintFlame(Canvas c, float cx, float bottom, float size, int frame)
    {
        float sway = frame == 0 ? -0.6f : 0.6f;
        c.Ball(cx, bottom - 3 * size, 3.2f * size, 3.6f * size, FlameM, FlameD, FlameD);
        c.Ball(cx + sway, bottom - 4.4f * size, 2.2f * size, 3.2f * size, FlameL, FlameM, FlameM);
        c.Ball(cx + sway * 1.5f, bottom - 6.5f * size, 1.1f * size, 1.8f * size, FlameL, FlameL, FlameM);
    }

    static Canvas MakeTorch(int frame)
    {
        var c = new Canvas(16, 26);
        c.Rect(7, 10, 2, 16, Wood);
        c.VLine(7, 10, 25, WoodLight);
        c.Rect(6, 9, 4, 3, Hex(0x5A3E26));
        c.HLine(6, 9, 10, Hex(0x7A5A3A));
        PaintFlame(c, 8, 10, 1f, frame);
        return c;
    }

    static Canvas MakeCampfire(int frame)
    {
        var c = new Canvas(20, 20);
        // Stones around the fire.
        foreach (var (x, y) in new[] { (3, 16), (7, 18), (12, 18), (16, 16), (5, 14), (14, 14) })
            c.Ball(x, y, 2.2f, 1.6f, StoneLight, Stone, StoneDark);
        // Crossed logs.
        c.Line(4, 17, 15, 13, WoodDark, 2);
        c.Line(4, 13, 15, 17, Wood, 2);
        c.Set(4, 13, WoodHi);
        c.Set(15, 13, WoodHi);
        PaintFlame(c, 10, 16, 1.25f, frame);
        return c;
    }

    static Canvas MakeChest()
    {
        var c = new Canvas(16, 16);
        c.Rect(1, 5, 14, 10, Wood);
        c.Rect(1, 3, 14, 4, WoodLight);
        c.HLine(2, 13, 3, WoodHi);
        c.HLine(1, 14, 7, WoodDark);
        for (int x = 4; x < 14; x += 5) c.VLine(x, 8, 14, WoodDark);
        c.VLine(1, 3, 14, MetalDark);
        c.VLine(14, 3, 14, MetalDark);
        c.Rect(7, 6, 2, 3, GoldM);
        c.Set(7, 6, GoldL);
        c.HLine(1, 14, 14, WoodDark);
        return c;
    }

    static Canvas MakeWorkbench()
    {
        var c = new Canvas(20, 20);
        c.Rect(1, 8, 18, 4, WoodLight);
        c.HLine(1, 18, 8, WoodHi);
        c.HLine(1, 18, 11, WoodDark);
        c.Rect(2, 12, 2, 8, Wood);
        c.Rect(16, 12, 2, 8, Wood);
        c.Rect(4, 15, 12, 2, WoodDark);
        // A saw and a hammer on top.
        c.Rect(3, 5, 7, 2, IronM);
        c.HLine(3, 9, 5, IronL);
        c.Rect(10, 4, 2, 3, Wood);
        c.Rect(13, 6, 5, 2, Wood);
        c.Rect(13, 3, 2, 4, IronD);
        c.Set(13, 3, IronL);
        return c;
    }

    static Canvas MakeFurnace(int frame)
    {
        var c = new Canvas(16, 24);
        c.Ball(8, 13, 7, 9, StoneLight, Stone, StoneDark);
        c.Rect(1, 13, 14, 10, Stone);
        c.VLine(1, 13, 22, StoneLight);
        c.VLine(14, 13, 22, StoneDark);
        for (int y = 9; y < 23; y += 4)
            for (int x = 3 + (y / 4 % 2) * 2; x < 14; x += 4) c.Set(x, y, StoneDark);
        c.Rect(6, 1, 4, 5, StoneDark);
        // The glowing mouth.
        c.Rect(4, 15, 8, 6, Hex(0x2A1414));
        c.Rect(5, 17, 6, 4, frame == 0 ? FlameD : FlameM);
        c.Rect(6, 18, 4, 3, frame == 0 ? FlameM : FlameL);
        c.HLine(3, 12, 14, StoneDark);
        return c;
    }

    static Canvas MakeGate(bool open)
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 3, 2, 13, Wood);
        c.Rect(14, 3, 2, 13, Wood);
        c.Set(0, 3, WoodHi);
        c.Set(14, 3, WoodHi);
        if (open)
        {
            // Swung open towards the viewer: a narrow door against the left post.
            c.Rect(2, 4, 3, 11, WoodLight);
            c.VLine(4, 4, 14, WoodDark);
        }
        else
        {
            c.Rect(2, 6, 12, 2, WoodLight);
            c.Rect(2, 11, 12, 2, WoodLight);
            c.Line(3, 12, 12, 7, Wood, 2);
            c.Rect(11, 8, 2, 2, MetalDark);
        }
        return c;
    }

    static void PaintFencePost(Canvas c)
    {
        c.Rect(2, 6, 12, 2, WoodLight);
        c.Rect(2, 11, 12, 2, WoodLight);
        c.Rect(3, 3, 3, 13, Wood);
        c.Rect(10, 3, 3, 13, Wood);
        c.VLine(3, 3, 15, WoodHi);
        c.VLine(10, 3, 15, WoodHi);
    }

    static Canvas MakeLampPost()
    {
        var c = new Canvas(16, 34);
        c.Rect(7, 10, 2, 22, MetalDark);
        c.VLine(7, 10, 31, Metal);
        c.Rect(5, 31, 6, 3, MetalDark);
        c.Rect(4, 2, 8, 9, MetalDark);
        c.Rect(5, 3, 6, 7, Hex(0xFFE7A0));
        c.Rect(6, 4, 4, 5, Hex(0xFFF6D0));
        c.Rect(3, 1, 10, 2, MetalDark);
        c.Set(7, 0, MetalDark);
        c.Set(8, 0, MetalDark);
        return c;
    }

    static Canvas MakeBed()
    {
        var c = new Canvas(16, 28);
        // Headboard.
        c.Rect(1, 0, 14, 8, Wood);
        c.Rect(2, 1, 12, 5, WoodLight);
        c.HLine(2, 13, 1, WoodHi);
        // Mattress and pillow.
        c.Rect(1, 6, 14, 20, Hex(0xF2E6D2));
        c.Rect(3, 7, 10, 5, Hex(0xFFFFFF));
        c.HLine(3, 12, 11, Hex(0xD6CDBC));
        // Quilt with a patchwork pattern.
        c.Rect(1, 13, 14, 13, Quilt);
        for (int y = 13; y < 26; y++)
            for (int x = 1; x < 15; x++)
                if ((x / 3 + y / 3) % 2 == 0) c.Set(x, y, QuiltLight);
        c.HLine(1, 14, 13, Hex(0xF2E6D2));
        c.HLine(1, 14, 25, QuiltDark);
        c.Rect(1, 26, 2, 2, WoodDark);
        c.Rect(13, 26, 2, 2, WoodDark);
        return c;
    }

    static Canvas MakeTable()
    {
        var c = new Canvas(16, 18);
        c.Rect(0, 4, 16, 6, WoodLight);
        c.HLine(0, 15, 4, WoodHi);
        c.HLine(0, 15, 9, WoodDark);
        c.Rect(1, 10, 2, 8, Wood);
        c.Rect(13, 10, 2, 8, Wood);
        // A mug and a candle.
        c.Rect(3, 1, 3, 4, Hex(0xE8E4DA));
        c.Set(6, 2, Hex(0xE8E4DA));
        c.Rect(11, 1, 2, 4, Hex(0xF2E6D2));
        c.Set(11, 0, FlameM);
        return c;
    }

    static Canvas MakeChair()
    {
        var c = new Canvas(16, 18);
        c.Rect(3, 0, 10, 9, Wood);
        c.Rect(4, 1, 8, 6, WoodLight);
        c.Rect(2, 9, 12, 3, WoodLight);
        c.Rect(3, 8, 10, 2, Hex(0x5A8FC2));
        c.Rect(3, 12, 2, 6, WoodDark);
        c.Rect(11, 12, 2, 6, WoodDark);
        return c;
    }

    static Canvas MakeBookshelf()
    {
        var c = new Canvas(16, 30);
        c.Rect(0, 0, 16, 30, WoodDark);
        c.Rect(1, 1, 14, 28, Hex(0x3A2418));
        Color[] books = { Hex(0xB5452F), Hex(0x4A5FB5), Hex(0x5AAE4A), Hex(0xF2C14E), Hex(0x8A5AA8), Hex(0xE8E4DA) };
        for (int shelf = 0; shelf < 3; shelf++)
        {
            int y0 = 1 + shelf * 9, y1 = y0 + 8;
            c.HLine(0, 15, y1, Wood);
            int x = 1;
            int k = shelf * 3;
            while (x < 15)
            {
                int bw = 1 + (int)(H(x, shelf, 4300) * 2.5f);
                int bh = 5 + (int)(H(x, shelf, 4301) * 3);
                var col = books[k++ % books.Length];
                c.Rect(x, y1 - bh, Math.Min(bw, 15 - x), bh, col);
                if (bw > 1) c.Set(x, y1 - bh + 1, col.Mul(1.3f));
                x += bw + (H(x, shelf, 4302) < 0.2f ? 1 : 0);
            }
        }
        return c;
    }

    static Canvas MakeRug()
    {
        var c = new Canvas(36, 24);
        Color edge = Hex(0x7A2A22), main = Hex(0xB5452F), band = Hex(0xE8B04E), centre = Hex(0x3E6A8A);
        c.Ellipse(18, 12, 17.5f, 11.5f, edge);
        c.Ellipse(18, 12, 16, 10, main);
        c.Ellipse(18, 12, 12.5f, 7.5f, band);
        c.Ellipse(18, 12, 11, 6.5f, main);
        c.Ellipse(18, 12, 7, 4, centre);
        for (int x = 6; x < 31; x += 4) c.Set(x, 12, band);
        return c;
    }

    static Canvas MakePottedPlant()
    {
        var c = new Canvas(16, 22);
        c.Poly(Hex(0xC86A3A), new Vector2(4, 14), new Vector2(12, 14), new Vector2(11, 21), new Vector2(5, 21));
        c.Rect(3, 13, 10, 2, Hex(0xE0824A));
        foreach (var (x, y, rx) in new[] { (8f, 7f, 4f), (5f, 10f, 3f), (11f, 10f, 3f), (8f, 3f, 2.5f) })
            c.Ball(x, y, rx, rx * 0.9f, LeafGL, LeafG, LeafGD);
        c.VLine(8, 9, 13, LeafGD);
        return c;
    }

    static Canvas MakeFloorLamp()
    {
        var c = new Canvas(16, 30);
        c.Rect(7, 10, 2, 18, WoodDark);
        c.Rect(4, 28, 8, 2, WoodDark);
        c.Poly(Hex(0xF2D8A0), new Vector2(4, 10), new Vector2(12, 10), new Vector2(10, 2), new Vector2(6, 2));
        c.HLine(4, 11, 10, Hex(0xC9A860));
        c.Rect(6, 4, 4, 5, Hex(0xFFF0C0));
        return c;
    }

    static Canvas MakeFireplace(int frame)
    {
        var c = new Canvas(32, 36);
        // Stone chimney breast up the wall.
        c.Rect(6, 0, 20, 14, StoneDark);
        for (int y = 0; y < 14; y += 3)
            for (int x = 6 + (y / 3 % 2) * 2; x < 26; x += 5) c.Rect(x, y, 4, 2, Stone);
        // Mantel.
        c.Rect(1, 13, 30, 4, Wood);
        c.HLine(1, 30, 13, WoodHi);
        c.HLine(1, 30, 16, WoodDark);
        // Hearth.
        c.Rect(2, 17, 28, 19, Stone);
        for (int y = 18; y < 36; y += 3)
            for (int x = 2 + (y / 3 % 2) * 2; x < 30; x += 5) c.Rect(x, y, 4, 2, StoneLight);
        c.Rect(8, 20, 16, 14, Hex(0x1E1214));
        c.Ball(16, 21, 8, 2.5f, Hex(0x1E1214), Hex(0x1E1214), Hex(0x1E1214));
        c.Line(10, 32, 22, 30, WoodDark, 2);
        c.Line(10, 30, 22, 32, Wood, 2);
        PaintFlame(c, 16, 31, 1.6f, frame);
        c.Rect(0, 34, 32, 2, StoneDark);
        // A candle and a little frame on the mantel.
        c.Rect(4, 10, 2, 3, Hex(0xF2E6D2));
        c.Set(4, 9, FlameM);
        c.Rect(24, 9, 5, 4, GoldD);
        c.Rect(25, 10, 3, 2, Hex(0x8FC1DE));
        return c;
    }

    static Canvas MakeWardrobe()
    {
        var c = new Canvas(16, 30);
        c.Rect(0, 1, 16, 29, Wood);
        c.Rect(0, 0, 16, 2, WoodDark);
        c.Rect(1, 3, 6, 24, WoodLight);
        c.Rect(9, 3, 6, 24, WoodLight);
        c.VLine(8, 3, 26, WoodDark);
        c.Rect(2, 4, 4, 9, Wood);
        c.Rect(10, 4, 4, 9, Wood);
        c.Rect(2, 15, 4, 10, Wood);
        c.Rect(10, 15, 4, 10, Wood);
        c.Set(6, 14, GoldM);
        c.Set(10, 14, GoldM);
        c.Rect(1, 28, 2, 2, WoodDark);
        c.Rect(13, 28, 2, 2, WoodDark);
        return c;
    }

    static Canvas MakePainting()
    {
        var c = new Canvas(16, 13);
        c.Rect(0, 0, 16, 13, GoldD);
        c.Rect(1, 1, 14, 11, GoldM);
        c.Rect(2, 2, 12, 9, Hex(0xF8C8A0));
        c.Rect(2, 2, 12, 3, Hex(0xE8A0A0));
        c.Poly(Hex(0x6A7A9A), new Vector2(2, 10), new Vector2(7, 4), new Vector2(10, 7), new Vector2(12, 5), new Vector2(14, 10));
        c.Poly(Snow, new Vector2(6, 5.5f), new Vector2(7, 4), new Vector2(8.4f, 5.5f));
        c.Rect(2, 9, 12, 2, Hex(0x5AAE4A));
        return c;
    }
}
