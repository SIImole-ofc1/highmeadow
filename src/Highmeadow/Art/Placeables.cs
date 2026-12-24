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
    public static readonly Dictionary<string, Sprite[]> Placed = new();

    /// <summary>The torch the farmer carries in their other hand: two flickers of flame.</summary>
    public static Sprite[] HandTorch = Array.Empty<Sprite>();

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

        BuildFurnishings((id, frames) => Add(id, frames));
        Add("torch", MakeTorch(0), MakeTorch(1));
        HandTorch = new[] { 0, 1 }.Select(f =>
        {
            var c = MakeHandTorch(f);
            c.Outline(Outline);
            return Bake(c, $"hand_torch{f}");
        }).ToArray();
        Add("campfire", MakeCampfire(0), MakeCampfire(1));
        Add("brazier", MakeBrazier(0), MakeBrazier(1));
        Add("waystone", MakeWaystone(0), MakeWaystone(1), MakeWaystone(2), MakeWaystone(1));
        Add("snowman", MakeSnowman(0), MakeSnowman(1), MakeSnowman(2));
        Add("winter_tree", MakeWinterTree());
        Add("chest", MakeChest());
        Add(Core.GameState.SatchelId, Enumerable.Range(0, 8).Select(MakeSatchel).ToArray());
        Add("workbench", MakeWorkbench());
        Add("furnace", MakeFurnace(0), MakeFurnace(1), MakeFurnace(2));
        Canvas.Roomy(0, () => Add("gate", MakeGate(false), MakeGate(true)));
        Add("bed", MakeBed());
        BuildBeds();
        BuildBardingIcons();
        Add("table", MakeTable());
        Add("chair", MakeChair());
        Add("bookshelf", MakeBookshelf());
        Add("rug", MakeRug());
        Add("potted_plant", MakePottedPlant());
        Add("floor_lamp", MakeFloorLamp());
        Add("fireplace", MakeFireplace(0), MakeFireplace(1));
        Add("wardrobe", MakeWardrobe());
        Add("painting", MakePainting());
        BuildIrrigation((id, frames) => Add(id, frames));
        Canvas.Roomy(0, BuildBridge);
        BuildDecor((id, frames) => Add(id, frames));
        BuildWitchcraftPlaceables((id, frames) => Add(id, frames));
        BuildWorkshop((id, frames) => Add(id, frames));
        BuildDungeonThings((id, frames) => Add(id, frames));
        BuildTreasurePlaceables((id, frames) => Add(id, frames));
        BuildShopFittings((id, frames) => Add(id, frames));
        BuildHomeFittings((id, frames) => Add(id, frames));
        BuildKeepsakes((id, frames) => Add(id, frames));
        BuildHeirloomPlaceables((id, frames) => Add(id, frames));
        BuildFineThings((id, frames) => Add(id, frames));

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
        var icon = Canvas.WithRoom(0, () => new Canvas(16, 16));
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

    /// <summary>A short torch for carrying: the grip is at (4, 12).</summary>
    static Canvas MakeHandTorch(int frame)
    {
        var c = new Canvas(9, 17);
        c.Rect(4, 9, 2, 8, Wood);
        c.VLine(4, 9, 16, WoodLight);
        c.Rect(3, 8, 4, 3, Hex(0x5A3E26));
        c.HLine(3, 6, 9, Hex(0x7A5A3A));
        PaintFlame(c, 5, 9, 0.8f, frame);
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

    /// <summary>An iron fire bowl on three legs, glowing coals and a flame.</summary>
    static Canvas MakeBrazier(int frame)
    {
        var c = new Canvas(16, 22);
        c.Line(4, 21, 6, 15, MetalDark);
        c.Line(11, 21, 9, 15, MetalDark);
        c.VLine(8, 15, 21, MetalDark);
        c.HLine(5, 10, 18, MetalDark);
        // The bowl, with a lit rim.
        for (int y = 11; y <= 15; y++)
        {
            int half = 6 - (y - 11);
            for (int x = 8 - half; x < 8 + half; x++) c.Set(x, y, x < 8 - half + 2 ? MetalLight : y == 15 ? MetalDark : Metal);
        }
        c.HLine(1, 14, 11, MetalLight);
        // Glowing coals.
        foreach (var (x, col) in new[] { (4, Hex(0xC0392B)), (6, Hex(0xF08A3A)), (8, Hex(0xE0533D)), (10, Hex(0xF5C842)), (11, Hex(0xC0392B)) })
            c.Set(x, 10, col);
        PaintFlame(c, 8, 11, 1.05f, frame);
        return c;
    }

    /// <summary>Three balls of snow, pebble eyes, a carrot nose and stick arms. 0: red scarf, 1: top hat, 2: bucket.</summary>
    static Canvas MakeSnowman(int look)
    {
        var c = new Canvas(20, 28);
        Color lit = Snow, mid = Hex(0xE6EEF6), shade = SnowShade;
        c.Ball(10, 22, 7, 5.5f, lit, mid, shade, 0.35f, -0.4f);
        c.Ball(10, 14, 5.2f, 4.5f, lit, mid, shade, 0.35f, -0.4f);
        c.Ball(10, 8, 4, 3.6f, lit, mid, shade, 0.35f, -0.4f);
        // Stick arms.
        c.Line(5, 14, 1, 10, Wood);
        c.Set(1, 9, Wood);
        c.Line(15, 14, 19, 11, Wood);
        c.Set(19, 10, Wood);
        // Pebble eyes and buttons, a carrot nose.
        c.Set(8, 7, StoneDark);
        c.Set(11, 7, StoneDark);
        c.Set(10, 13, StoneDark);
        c.Set(10, 16, StoneDark);
        c.Set(10, 20, StoneDark);
        c.HLine(10, 12, 9, Hex(0xE8822E));
        c.Set(10, 8, Hex(0xC0602A));
        switch (look)
        {
            case 0: // red scarf
                c.HLine(6, 14, 11, Hex(0xC0392B));
                c.HLine(7, 13, 12, Hex(0x8E2A20));
                c.VLine(13, 12, 15, Hex(0xC0392B));
                c.Set(13, 16, Hex(0xF2D14B));
                break;
            case 1: // top hat
                c.Rect(7, 1, 7, 4, Hex(0x2E2A33));
                c.HLine(5, 15, 5, Hex(0x2E2A33));
                c.HLine(7, 13, 4, Hex(0x8E2A20));
                c.HLine(7, 12, 1, Hex(0x4A4552));
                break;
            default: // an old bucket and a blue scarf
                c.Rect(7, 1, 7, 4, Hex(0x8A8C98));
                c.HLine(6, 14, 4, Hex(0x5E5F6B));
                c.HLine(7, 13, 1, Hex(0xAEB0BB));
                c.HLine(6, 14, 11, Hex(0x4A6FD1));
                c.VLine(7, 12, 15, Hex(0x4A6FD1));
                break;
        }
        return c;
    }

    /// <summary>A little fir in a wooden tub, hung with garlands, baubles, unlit bulbs and a star.</summary>
    static Canvas MakeWinterTree()
    {
        var c = new Canvas(24, 40);
        Color dark = Hex(0x1E4A3B), mid = Hex(0x2A5F47), light = Hex(0x3D7A55);
        // Tub.
        c.Rect(8, 34, 8, 5, Wood);
        c.HLine(8, 15, 34, WoodHi);
        c.HLine(8, 15, 37, WoodDark);
        // Three tiers of branches.
        foreach (var (top, bottom, half) in new[] { (4, 15, 6), (11, 24, 9), (19, 33, 11) })
            for (int y = top; y <= bottom; y++)
            {
                int w = (int)((y - top) / (float)(bottom - top) * half) + 1;
                for (int x = 12 - w; x <= 11 + w; x++)
                    c.Set(x, y, x < 12 - w / 2 ? light : x > 11 + w / 2 ? dark : mid);
            }
        // Snow on the tips.
        foreach (var (x, y) in new[] { (6, 15), (17, 15), (3, 24), (20, 24), (1, 33), (22, 33) }) c.Set(x, y, Snow);
        // Gold garlands swooping across.
        c.Line(8, 12, 15, 14, Hex(0xE8B83E));
        c.Line(5, 20, 18, 23, Hex(0xE8B83E));
        c.Line(3, 29, 20, 31, Hex(0xE8B83E));
        // Baubles.
        foreach (var (x, y, col) in TreeBaubles) c.Set(x, y, col);
        // The star.
        c.Set(12, 1, Hex(0xFFE08A));
        c.HLine(11, 13, 2, Hex(0xFFE08A));
        c.Set(12, 3, Hex(0xF5C842));
        c.Set(12, 2, Hex(0xFFFBEA));
        return c;
    }

    static readonly (int X, int Y, Color Col)[] TreeBaubles =
    {
        (10, 9, Hex(0xC0392B)), (14, 17, Hex(0x4A6FD1)), (7, 18, Hex(0xC0392B)), (12, 26, Hex(0xF5C842)), (17, 27, Hex(0xC0392B)), (6, 31, Hex(0x4A6FD1)),
    };

    /// <summary>Where the little bulbs hang on the Christmas tree, relative to its top-left corner.</summary>
    public static readonly (int X, int Y)[] TreeBulbs =
    {
        (12, 6), (9, 11), (15, 12), (7, 16), (12, 15), (16, 19), (5, 22), (10, 21), (14, 24), (19, 25),
        (4, 28), (9, 27), (15, 30), (20, 32), (7, 32), (12, 33),
    };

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

    /// <summary>
    /// A leather satchel with a brass buckle, left where the farmer fainted. Six plain frames, then a
    /// glint runs across the buckle so it catches the eye from a distance.
    /// </summary>
    static Canvas MakeSatchel(int frame)
    {
        var c = new Canvas(16, 16);
        Color leather = Hex(0x8A5A32), light = Hex(0xB07A44), dark = Hex(0x5E3A20);
        // The strap, looped up over the top.
        c.VLine(4, 4, 7, dark);
        c.VLine(11, 4, 7, dark);
        c.HLine(5, 10, 3, dark);
        // The bag.
        c.Rect(2, 7, 12, 8, leather);
        c.HLine(3, 12, 6, leather);
        c.VLine(2, 8, 13, light);
        c.HLine(2, 13, 14, dark);
        c.VLine(13, 8, 14, dark);
        // The flap, with a stitched edge and the buckle.
        c.Rect(3, 6, 10, 4, light);
        c.HLine(3, 12, 10, dark);
        for (int x = 4; x <= 11; x += 2) c.Set(x, 9, Hex(0xD9A86A));
        c.Rect(7, 9, 2, 3, GoldM);
        c.Set(7, 9, GoldL);
        if (frame >= 6)
        {
            // The glint.
            int gx = frame == 6 ? 7 : 8;
            c.Set(gx, 10, Color.White);
            c.Set(gx + 3, 4, Color.White);
            c.Set(gx + 2, 4, Hex(0xFFF3C0));
            c.Set(gx + 4, 4, Hex(0xFFF3C0));
            c.Set(gx + 3, 3, Hex(0xFFF3C0));
            c.Set(gx + 3, 5, Hex(0xFFF3C0));
        }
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
        if (frame == 2)
        {
            // Out: coals, with a red spot left in them.
            c.HLine(5, 10, 20, Hex(0x3A2E32));
            c.HLine(6, 9, 19, Hex(0x4A3A3C));
            c.Set(7, 20, Hex(0x9A3418));
            c.Set(9, 20, Hex(0x6E2A18));
        }
        else
        {
            c.Rect(5, 17, 6, 4, frame == 0 ? FlameD : FlameM);
            c.Rect(6, 18, 4, 3, frame == 0 ? FlameM : FlameL);
        }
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
