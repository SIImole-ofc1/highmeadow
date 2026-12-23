using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public static readonly Dictionary<string, Sprite> Icons = new();
    public static readonly Dictionary<string, Sprite[]> CropStages = new(); // 5 stages, 16x32 each
    public static Sprite DeadCrop = null!;

    /// <summary>Signature colour of each crop: seed packet labels, particles.</summary>
    public static readonly Dictionary<string, Color> CropColor = new()
    {
        ["radish"] = Hex(0xD9435E), ["potato"] = Hex(0xB98A55), ["edelweiss"] = Hex(0xE9E6DA),
        ["blueberry"] = Hex(0x4A5FB5), ["sunflower"] = Hex(0xF2C14E), ["pumpkin"] = Hex(0xE0782A),
        ["carrot"] = Hex(0xF08A2E), ["frost_kale"] = Hex(0x5F9E8E),
        ["strawberry"] = Hex(0xE0384A), ["tomato"] = Hex(0xE04A32), ["sugar_cane"] = Hex(0xA8C860),
        ["wheat"] = Hex(0xE8C46A), ["beet"] = Hex(0x8A2A4E), ["hops"] = Hex(0x8CC45A), ["tobacco"] = Hex(0xC89A3E),
        ["starmelon"] = Hex(0x4A5CC0), ["emberfruit"] = Hex(0xFF7A2A),
    };

    static readonly Color LeafG = Hex(0x4E9A3C), LeafGL = Hex(0x78C055), LeafGD = Hex(0x2F6A2C);

    public static Sprite Icon(string id) => Icons.TryGetValue(id, out var t) ? t : Icons["stone"];

    static void BuildItems()
    {
        Icons.Clear();
        void Add(string id, Action<Canvas> paint, Color? outline = null)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(outline ?? Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // The tools the farm started with: old, dull heads, chipped and lashed on with rope.
        Color oldL = Hex(0xA89C8C), old = Hex(0x7E7062), oldD = Hex(0x4C4036), rope = Hex(0xD2B47A);
        Add("hoe", c =>
        {
            c.Line(3, 14, 11, 4, WoodLight);
            c.Line(4, 14, 12, 4, Wood);
            c.Rect(9, 2, 5, 2, old);
            c.HLine(9, 13, 2, oldL);
            c.Rect(12, 2, 2, 6, old);
            c.VLine(13, 3, 7, oldD);
            c.Set(13, 7, Color.Transparent);   // a chip out of the blade
            c.Set(10, 5, rope);
            c.Set(11, 5, rope);
        });
        Add("watering_can", c =>
        {
            Color l = Hex(0x8FCFC0), m = Hex(0x4FA593), d = Hex(0x2F7466);
            c.Line(4, 7, 4, 4, d);
            c.HLine(5, 8, 3, d);
            c.Line(9, 4, 9, 6, d);
            c.Line(10, 11, 13, 6, m, 2);
            c.Rect(12, 4, 3, 2, d);
            c.Rect(2, 7, 9, 7, m);
            c.HLine(2, 10, 7, l);
            c.VLine(2, 7, 13, l);
            c.HLine(2, 10, 13, d);
            c.HLine(4, 8, 10, Hex(0x3F8A7A));
        });
        Add("axe", c =>
        {
            c.Line(4, 14, 10, 4, WoodLight);
            c.Line(5, 14, 11, 4, Wood);
            c.Poly(old, new Vector2(9, 2), new Vector2(14, 0.5f), new Vector2(15, 7.5f), new Vector2(10, 6));
            c.VLine(14, 1, 7, oldL);
            c.Rect(9, 2, 2, 4, oldD);
            c.Set(15, 4, Color.Transparent);
            c.Set(9, 6, rope);
            c.Set(10, 6, rope);
        });
        Add("pickaxe", c =>
        {
            c.Line(4, 14, 10, 4, WoodLight);
            c.Line(5, 14, 11, 4, Wood);
            c.Line(2, 7, 5, 4, old, 2);
            c.Line(5, 4, 9, 3, old, 2);
            c.Line(9, 3, 12, 4, old, 2);
            c.Line(12, 4, 14, 8, old, 2);
            c.Line(5, 3, 9, 2, oldL);
            c.Set(1, 8, oldD);
            c.Set(14, 9, oldD);
            c.Set(9, 5, rope);
            c.Set(10, 5, rope);
        });
        Add("scythe", c =>
        {
            c.Line(4, 15, 9, 2, WoodLight);
            c.Line(5, 15, 10, 2, Wood);
            c.HLine(5, 8, 9, WoodDark);
            c.Line(9, 2, 4, 1, old, 2);
            c.Line(4, 1, 1, 4, old);
            c.Line(9, 1, 4, 0, oldL);
            c.Set(1, 5, oldD);
            c.Set(8, 4, rope);
            c.Set(9, 4, rope);
        });

        foreach (var crop in CropDb.All)
        {
            var col = CropColor[crop.Id];
            Add(crop.SeedId, c => PaintSeedPacket(c, col));
        }

        Add("radish", c =>
        {
            c.Line(8, 7, 5, 2, LeafG, 2);
            c.Line(8, 7, 8, 1, LeafGL, 2);
            c.Line(8, 7, 11, 2, LeafG, 2);
            c.Ball(8, 10, 4, 3.6f, Hex(0xF27A8A), Hex(0xD9435E), Hex(0xA82E46));
            c.Line(8, 13, 9, 15, Hex(0xF2D9DC));
            c.Set(6, 9, Hex(0xFFC4CC));
        });
        Add("potato", c =>
        {
            c.Ball(8, 9, 5.5f, 4.2f, Hex(0xD4A56E), Hex(0xB98A55), Hex(0x8E6A3E));
            c.Set(6, 8, Hex(0x7A5A34));
            c.Set(10, 10, Hex(0x7A5A34));
            c.Set(8, 11, Hex(0x7A5A34));
            c.Set(5, 7, Hex(0xE8C08A));
        });
        Add("edelweiss", c => PaintEdelweiss(c, 8, 7, true), Hex(0x6E7466));
        Add("blueberry", c =>
        {
            c.Line(9, 4, 12, 1, LeafG, 2);
            foreach (var (x, y) in new[] { (6f, 10f), (10.5f, 10f), (8f, 6.5f) })
            {
                c.Ball(x, y, 2.8f, 2.8f, Hex(0x8EA2E8), Hex(0x4A5FB5), Hex(0x2E3F80));
                c.Set((int)x, (int)y - 1, Hex(0x24305E));
            }
        });
        Add("sunflower", c => PaintSunflowerHead(c, 8, 8, 6.5f));
        Add("pumpkin", c =>
        {
            c.Ball(8, 10, 6.5f, 4.8f, Hex(0xF09A48), Hex(0xE0782A), Hex(0xB85A1C));
            c.VLine(5, 7, 13, Hex(0xC9631F));
            c.VLine(11, 7, 13, Hex(0xC9631F));
            c.VLine(8, 6, 14, Hex(0xD06A22));
            c.Rect(7, 3, 2, 3, Hex(0x6B8E3A));
            c.Set(9, 3, Hex(0x4E9A3C));
            c.Set(10, 4, Hex(0x4E9A3C));
        });
        Add("carrot", c =>
        {
            c.Line(4, 4, 1, 1, LeafG);
            c.Line(5, 3, 4, 0, LeafGL);
            c.Line(6, 3, 8, 0, LeafG);
            c.Poly(Hex(0xF08A2E), new Vector2(2.5f, 5.5f), new Vector2(6.5f, 2.5f), new Vector2(14.5f, 14.5f));
            c.Line(4, 5, 12, 13, Hex(0xF7AE5C));
            c.Set(7, 7, Hex(0xC9631F));
            c.Set(9, 10, Hex(0xC9631F));
        });
        Add("frost_kale", c => PaintKale(c, 8, 9, 1f));

        Add("wood", c =>
        {
            c.Rect(2, 5, 11, 7, Wood);
            c.HLine(2, 12, 5, WoodLight);
            c.HLine(2, 12, 11, WoodDark);
            c.HLine(4, 9, 8, WoodDark);
            c.Ellipse(12.5f, 8.5f, 2.6f, 3.6f, Hex(0xD9AE78));
            c.Ellipse(12.5f, 8.5f, 1.2f, 1.8f, Hex(0xB08A5E));
        });
        Add("snowball", c =>
        {
            c.Ball(8, 9, 5.2f, 5, Snow, Hex(0xE6EEF6), SnowShade);
            c.Set(6, 7, Hex(0xFFFFFF));
            c.Set(10, 11, Hex(0xB4C4D8));
        }, Hex(0x7A8CA6));
        Add("stone", c =>
        {
            c.Ball(8, 9.5f, 5.8f, 4.6f, StoneLight, Stone, StoneDark);
            c.Set(6, 7, StoneHi);
            c.Set(7, 7, StoneHi);
            c.Set(10, 11, StoneDark);
        });
        Add("fiber", c =>
        {
            foreach (var (x, y, col) in new[] { (4, 2, Hex(0x8FAE4A)), (7, 1, Hex(0xB5C96A)), (9, 1, Hex(0x8FAE4A)), (12, 3, Hex(0xB5C96A)) })
                c.Line(8, 14, x, y, col);
            c.Line(7, 14, 5, 3, Hex(0xA4BC5A));
            c.Rect(6, 10, 5, 2, Hex(0xC9A274));
        });
        Add("wild_leek", c =>
        {
            c.Line(7, 13, 3, 2, LeafG);
            c.Line(8, 13, 8, 1, LeafGL);
            c.Line(9, 13, 12, 2, LeafG);
            c.Rect(6, 10, 4, 5, Hex(0xF2F0E6));
            c.VLine(9, 10, 14, Hex(0xD6D2C2));
            c.Set(7, 15, Hex(0xC9B48A));
        });
        Add("wild_berries", c =>
        {
            c.Line(2, 3, 12, 9, WoodDark);
            c.Set(5, 3, LeafG);
            c.Set(6, 3, LeafGL);
            c.Set(6, 2, LeafG);
            foreach (var (x, y) in new[] { (5f, 8f), (8f, 7.5f), (11f, 11.5f), (8f, 11f), (12.5f, 8f) })
                c.Ball(x, y, 1.9f, 1.9f, Hex(0xF27A6E), Hex(0xC9353A), Hex(0x8A2230));
        });
        Add("chanterelle", c =>
        {
            c.Rect(7, 9, 3, 5, Hex(0xE8A73A));
            c.VLine(9, 9, 13, Hex(0xC9862A));
            c.Poly(Hex(0xF2B53A), new Vector2(2.5f, 4.5f), new Vector2(13.5f, 4.5f), new Vector2(10.5f, 9.5f), new Vector2(6.5f, 9.5f));
            c.HLine(3, 13, 4, Hex(0xFFD36E));
            c.Set(5, 5, Hex(0xC9862A));
            c.Set(11, 5, Hex(0xC9862A));
        });
        Add("pine_cone", c =>
        {
            c.Ball(8, 9, 4.2f, 5.5f, Hex(0xA8723F), Hex(0x8A5A33), Hex(0x5E3A20));
            for (int y = 5; y < 15; y += 2)
                for (int x = 5 + (y / 2) % 2; x < 12; x += 2) c.Tint(x, y, Hex(0xC79058));
            c.VLine(8, 2, 3, WoodDark);
            c.Set(9, 5, Snow);
            c.Set(6, 4, Snow);
        });
        Add("hot_cocoa", c =>
        {
            c.Rect(3, 6, 9, 8, Hex(0xF2ECE2));
            c.HLine(3, 11, 9, Hex(0xC0493A));
            c.HLine(3, 11, 10, Hex(0xC0493A));
            c.VLine(11, 6, 13, Hex(0xC9BFB0));
            c.Rect(12, 8, 2, 1, Hex(0xF2ECE2));
            c.Rect(13, 8, 1, 4, Hex(0xF2ECE2));
            c.Rect(12, 11, 2, 1, Hex(0xF2ECE2));
            c.HLine(4, 10, 6, Hex(0x6B4226));
            c.Set(6, 6, Hex(0xFFFFFF));
            c.Set(7, 6, Hex(0xF2ECE2));
            c.Set(5, 3, Hex(0xD8DEE6));
            c.Set(6, 2, Hex(0xD8DEE6));
            c.Set(8, 4, Hex(0xD8DEE6));
            c.Set(9, 3, Hex(0xD8DEE6));
        });
        Add("honey", PaintHoneyIcon);
        Add("trail_mix", c =>
        {
            c.Rect(4, 5, 8, 9, Hex(0xC9A274));
            c.VLine(11, 5, 13, Hex(0xA8834E));
            for (int x = 4; x < 12; x += 2) c.Set(x, 4, Hex(0xC9A274));
            c.Set(6, 4, Hex(0x8A5A33));
            c.Set(8, 3, Hex(0xC9453A));
            c.Set(9, 4, Hex(0xE8C08A));
            c.Rect(5, 8, 6, 3, Hex(0xF2E6C9));
            c.HLine(6, 9, 9, Hex(0x7A5636));
        });
        Add("goat_milk", c =>
        {
            c.Rect(5, 5, 6, 9, Hex(0xF5F2EA));
            c.Rect(6, 3, 4, 2, Hex(0xF5F2EA));
            c.Rect(6, 1, 4, 2, Hex(0x5A8FC2));
            c.HLine(5, 10, 9, Hex(0x5A8FC2));
            c.HLine(5, 10, 10, Hex(0x5A8FC2));
            c.VLine(6, 6, 12, Hex(0xFFFFFF));
            c.VLine(10, 5, 13, Hex(0xD6D2C2));
        });
    }

    static void PaintSeedPacket(Canvas c, Color col)
    {
        Color paper = Hex(0xF2E6C9), paperDark = Hex(0xD9C9A6);
        c.Rect(3, 2, 10, 12, paper);
        c.Rect(3, 2, 10, 2, paperDark);
        for (int x = 3; x < 13; x += 2) c.Set(x, 1, paperDark);
        c.VLine(12, 4, 13, paperDark);
        c.Ball(8, 8.5f, 3.4f, 3.2f, col.Mul(1.25f), col, col.Mul(0.72f));
        c.Set(5, 12, Hex(0x8A6A44));
        c.Set(7, 12, Hex(0x8A6A44));
        c.Set(9, 12, Hex(0x8A6A44));
        c.Set(11, 12, Hex(0x8A6A44));
    }

    static void PaintEdelweiss(Canvas c, int cx, int cy, bool withStem)
    {
        if (withStem) c.Line(cx, cy + 8, cx, cy + 2, Hex(0x8A9A7A));
        for (int k = 0; k < 6; k++)
        {
            float a = k * MathHelper.TwoPi / 6 - MathHelper.PiOver2;
            c.Ball(cx + MathF.Cos(a) * 3.2f, cy + MathF.Sin(a) * 3.2f, 1.8f, 1.8f, Hex(0xFFFFFF), Hex(0xEDEBE2), Hex(0xC9C7BC));
        }
        c.Ball(cx, cy, 1.8f, 1.8f, Hex(0xE8E2A0), Hex(0xC9C27A), Hex(0xA8A260));
    }

    static void PaintSunflowerHead(Canvas c, float cx, float cy, float r)
    {
        for (int k = 0; k < 12; k++)
        {
            float a = k * MathHelper.TwoPi / 12;
            c.Ball(cx + MathF.Cos(a) * (r - 2), cy + MathF.Sin(a) * (r - 2), 2f, 2f, Hex(0xFFE08A), Hex(0xF2C14E), Hex(0xD99A2E));
        }
        c.Ball(cx, cy, r * 0.48f, r * 0.48f, Hex(0x8A5A33), Hex(0x6B4226), Hex(0x4A2C18));
        c.Set((int)cx - 1, (int)cy - 1, Hex(0xA8723F));
    }

    static void PaintKale(Canvas c, float cx, float cy, float size)
    {
        Color l = Hex(0x9FD0BE), m = Hex(0x5F9E8E), d = Hex(0x3E7568);
        c.Ball(cx, cy + 1, 6 * size, 4.5f * size, l, m, d);
        c.Ball(cx - 3 * size, cy - 2 * size, 3.5f * size, 3f * size, l, m, d);
        c.Ball(cx + 3 * size, cy - 2 * size, 3.5f * size, 3f * size, l, m, d);
        c.Ball(cx, cy - 4 * size, 3f * size, 3f * size, l, m, d);
        c.Line((int)cx, (int)(cy + 3 * size), (int)(cx - 3 * size), (int)(cy - 3 * size), Hex(0x7A5A9A));
        c.Line((int)cx, (int)(cy + 3 * size), (int)(cx + 3 * size), (int)(cy - 3 * size), Hex(0x7A5A9A));
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Has(x, y) && !c.Has(x, y - 1) && H(x, y, 3000) < 0.6f) c.Set(x, y, Hex(0xF4F8FC));
    }

    // ───────────────────────── Growing crops ─────────────────────────

    static void BuildCrops()
    {
        CropStages.Clear();
        foreach (var crop in CropDb.All)
        {
            var stages = new Sprite[5];
            for (int st = 0; st < 5; st++)
            {
                var c = Canvas.WithRoom(2, () => new Canvas(16, 32));
                PaintCrop(c, crop.Id, st);
                if (st > 0) c.Outline(Hex(0x1E3A1A));
                stages[st] = Bake(c, $"crop_{crop.Id}{st}");
            }
            CropStages[crop.Id] = stages;
        }

        var dead = new Canvas(16, 32);
        dead.Line(8, 27, 6, 21, Hex(0x8C7055));
        dead.Line(6, 21, 3, 23, Hex(0x8C7055));
        dead.Line(8, 27, 10, 22, Hex(0x6E5A44));
        dead.Line(10, 22, 13, 24, Hex(0x6E5A44));
        dead.Line(8, 27, 8, 23, Hex(0x7A644C));
        dead.Outline(Hex(0x3A2E24));
        DeadCrop = Bake(dead, "crop_dead");
    }

    const int Base = 27; // y of the plant's base inside its 16x32 sprite

    /// <summary>
    /// A row of crops for the loading screen: one kind to a line, its five stages across, each 16x32. It touches nothing
    /// shared, so it can be painted on another thread and before the other pictures are made.
    /// </summary>
    public static Canvas PaintCropRows(IReadOnlyList<string> ids)
    {
        var all = new Canvas(16 * 5, 32 * ids.Count);
        for (int i = 0; i < ids.Count; i++)
            for (int st = 0; st < 5; st++)
            {
                var c = Canvas.WithRoom(2, () => new Canvas(16, 32));
                PaintCrop(c, ids[i], st);
                if (st > 0) c.Outline(Hex(0x1E3A1A));
                all.Blit(c, st * 16, i * 32);
            }
        return all;
    }

    static void PaintCrop(Canvas c, string id, int stage)
    {
        if (stage == 0)
        {
            c.Ellipse(8, Base, 3.5f, 1.6f, Hex(0x5A3D29));
            c.Set(6, Base - 1, Hex(0xE8D9A8));
            c.Set(9, Base, Hex(0xE8D9A8));
            c.Set(11, Base - 1, Hex(0xE8D9A8));
            return;
        }
        if (stage == 1)
        {
            c.VLine(8, Base - 3, Base, LeafG);
            c.Set(7, Base - 4, LeafGL);
            c.Set(6, Base - 4, LeafG);
            c.Set(9, Base - 4, LeafGL);
            c.Set(10, Base - 5, LeafG);
            return;
        }
        if (stage == 2)
        {
            c.VLine(8, Base - 6, Base, LeafG);
            c.Line(8, Base - 2, 5, Base - 4, LeafGL);
            c.Line(8, Base - 2, 11, Base - 4, LeafG);
            c.Line(8, Base - 5, 6, Base - 8, LeafG);
            c.Line(8, Base - 5, 10, Base - 8, LeafGL);
            return;
        }

        bool ripe = stage == 4;
        var col = CropColor[id];
        switch (id)
        {
            case "radish":
            case "carrot":
            {
                bool feathery = id == "carrot";
                int top = ripe ? Base - 12 : Base - 9;
                foreach (int tx in new[] { 3, 6, 8, 10, 13 })
                {
                    c.Line(8, Base - 1, tx, top + Math.Abs(8 - tx) / 2, tx % 2 == 0 ? LeafGL : LeafG);
                    if (feathery) c.Set(tx + (tx < 8 ? 1 : -1), top + 2 + Math.Abs(8 - tx) / 2, LeafGL);
                }
                if (ripe)
                {
                    c.Ball(8, Base, 3.5f, 2.4f, col.Mul(1.25f), col, col.Mul(0.75f));
                    c.HLine(5, 11, Base + 2, Hex(0x5A3D29));
                }
                break;
            }
            case "potato":
                c.Ball(8, Base - 5, ripe ? 6 : 5, ripe ? 5 : 4, LeafGL, LeafG, LeafGD);
                c.Ball(5, Base - 7, 3, 2.5f, LeafGL, LeafG, LeafGD);
                c.Ball(11, Base - 7, 3, 2.5f, LeafGL, LeafG, LeafGD);
                if (ripe)
                {
                    foreach (var (fx, fy) in new[] { (5, Base - 10), (9, Base - 11), (12, Base - 8) })
                    {
                        c.Set(fx, fy, Hex(0xF7F4EA));
                        c.Set(fx + 1, fy, Hex(0xC9A8E0));
                    }
                    c.Ball(4, Base, 2.2f, 1.6f, Hex(0xD4A56E), Hex(0xB98A55), Hex(0x8E6A3E));
                    c.Ball(12, Base, 2.2f, 1.6f, Hex(0xD4A56E), Hex(0xB98A55), Hex(0x8E6A3E));
                }
                break;
            case "edelweiss":
                foreach (int tx in new[] { 3, 6, 10, 13 }) c.Line(8, Base, tx, Base - 2, Hex(0x8A9A7A));
                c.Line(8, Base, 8, Base - 4, Hex(0x9AAA8A));
                if (ripe)
                {
                    c.Line(8, Base, 5, Base - 9, Hex(0x8A9A7A));
                    c.Line(8, Base, 11, Base - 11, Hex(0x8A9A7A));
                    c.Line(8, Base, 8, Base - 6, Hex(0x8A9A7A));
                    PaintEdelweiss(c, 5, Base - 10, false);
                    PaintEdelweiss(c, 11, Base - 12, false);
                }
                else
                {
                    c.Line(8, Base, 6, Base - 7, Hex(0x8A9A7A));
                    c.Line(8, Base, 10, Base - 8, Hex(0x8A9A7A));
                    c.Ball(6, Base - 8, 1.5f, 1.5f, Hex(0xF2F0E6), Hex(0xD9D6C8), Hex(0xB5B2A4));
                    c.Ball(10, Base - 9, 1.5f, 1.5f, Hex(0xF2F0E6), Hex(0xD9D6C8), Hex(0xB5B2A4));
                }
                break;
            case "sunflower":
            {
                int top = ripe ? 9 : 13;
                c.Rect(7, top, 2, Base - top + 1, LeafG);
                c.VLine(7, top, Base, LeafGL);
                for (int y = Base - 4; y > top + 3; y -= 5)
                {
                    c.Ball(4, y, 3, 1.6f, LeafGL, LeafG, LeafGD);
                    c.Ball(12, y - 2, 3, 1.6f, LeafGL, LeafG, LeafGD);
                }
                if (ripe) PaintSunflowerHead(c, 8, 7, 6.5f);
                else c.Ball(8, top - 1, 2.5f, 2.5f, LeafGL, LeafG, LeafGD);
                break;
            }
            case "blueberry":
                c.Ball(8, Base - 5, 6.5f, 5.5f, LeafGL, LeafG, LeafGD);
                c.Ball(4, Base - 3, 3, 3, LeafGL, LeafG, LeafGD);
                c.Ball(12, Base - 3, 3, 3, LeafGL, LeafG, LeafGD);
                if (ripe)
                {
                    foreach (var (bx, by) in new[] { (5, Base - 7), (9, Base - 9), (11, Base - 4), (6, Base - 3), (10, Base - 6), (3, Base - 4), (13, Base - 6) })
                    {
                        c.Set(bx, by, Hex(0x4A5FB5));
                        c.Set(bx + 1, by, Hex(0x2E3F80));
                        c.Set(bx, by - 1, Hex(0x8EA2E8));
                    }
                }
                else
                {
                    c.Set(6, Base - 7, Hex(0xC9E0A0));
                    c.Set(10, Base - 5, Hex(0xC9E0A0));
                }
                break;
            case "pumpkin":
                c.Line(1, Base - 1, 15, Base - 2, LeafGD);
                c.Ball(4, Base - 5, 3.5f, 3, LeafGL, LeafG, LeafGD);
                c.Ball(12, Base - 6, 3.5f, 3, LeafGL, LeafG, LeafGD);
                if (ripe)
                {
                    c.Ball(8, Base - 2, 6.5f, 4.5f, Hex(0xF09A48), Hex(0xE0782A), Hex(0xB85A1C));
                    c.VLine(5, Base - 5, Base + 1, Hex(0xC9631F));
                    c.VLine(11, Base - 5, Base + 1, Hex(0xC9631F));
                    c.Rect(7, Base - 8, 2, 3, Hex(0x6B8E3A));
                }
                else
                {
                    c.Ball(8, Base - 1, 3, 2.4f, Hex(0xA8D06A), Hex(0x7AAE48), Hex(0x557F30));
                }
                break;
            case "frost_kale":
                PaintKale(c, 8, Base - (ripe ? 5 : 3), ripe ? 1f : 0.7f);
                break;
            default:
                PaintVarietyCrop(c, id, ripe);
                break;
        }
    }
}
