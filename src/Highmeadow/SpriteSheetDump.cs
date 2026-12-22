using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow;

/// <summary>Development helper: writes every sprite, labelled, to a set of PNG pages.</summary>
public static class SpriteSheetDump
{
    /// <param name="only">Comma-separated sprite names to show alone, drawn big; null for all of them.</param>
    public static void Write(GraphicsDevice gd, SpriteBatch sb, string outPath, string? only = null)
    {
        var names = only?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        int width = 1600, scale = names == null ? 2 : 6, pageH = names == null ? 640 : 1400;
        var placed = new List<(Sprite T, string N, int X, int Y)>();
        int x = 8, y = 8, rowH = 0;
        var sprites = Sprites.Catalog.ToList();
        if (names != null && names.Contains("farmer"))
        {
            // Farmer sheets are painted per look; show two different ones with all their poses.
            sprites.Add(("farmer", Sprites.FarmerSheet(new Core.Appearance())));
            sprites.Add(("farmer2", Sprites.FarmerSheet(new Core.Appearance
            {
                Skin = 3, HairStyle = 1, HairColor = 4, Top = "dress_rose", Bottom = "shorts_tan", Cloak = "cloak_forest",
            })));
            names = names.Append("farmer2").ToArray();
        }
        if (names != null && names.Contains("hats"))
        {
            // Every hair style under every kind of hat, to see that no hair pokes through.
            string?[] hats = { null, "cap_red", "beanie_blue", "straw_hat", "star_hat", "owl_hood", "beret_red", "horned_helm", "flower_wreath", "headscarf_red", "alpine_hat", "feather_cap", "silver_circlet" };
            hats = hats.Where(h => h == null || Core.ClothingDb.Get(h) != null).ToArray();
            var list = new List<string>();
            for (int style = 0; style < Core.Appearance.HairStyleCount; style++)
                foreach (var h in hats)
                {
                    string n = $"{Sprites.HairStyleNames[style]}/{h ?? "none"}";
                    sprites.Add((n, Sprites.FarmerPreview(new Core.Appearance { HairStyle = style, HairColor = 2 + style % 5, Hat = h ?? "" })));
                    list.Add(n);
                }
            names = list.ToArray();
            scale = 3;
            pageH = 1200;
        }
        if (names != null && names.Contains("hair2"))
        {
            // The newer hair styles bare and under a few hats, and the faces: lashes, make-up, freckles.
            string?[] hats = { null, "cap_red", "straw_hat", "star_hat", "owl_hood", "silver_circlet" };
            hats = hats.Where(h => h == null || Core.ClothingDb.Get(h) != null).ToArray();
            var list = new List<string>();
            for (int style = 9; style < Core.Appearance.HairStyleCount; style++)
                foreach (var h in hats)
                {
                    string n = $"{Sprites.HairStyleNames[style]}/{h ?? "none"}";
                    sprites.Add((n, Sprites.FarmerPreview(new Core.Appearance
                    {
                        HairStyle = style, HairColor = 9 + style % 11, Hat = h ?? "", Body = style % 2,
                        Lips = style % 8, Shadow = (style + 3) % 8, Blush = style % 5, Marks = style % 4,
                    })));
                    list.Add(n);
                }
            names = list.ToArray();
            scale = 6;
            pageH = 1000;
        }
        if (names != null && (names.Contains("acc") || names.Contains("capes")))
        {
            // acc: every accessory, front, back and side. capes: each kind of cape with all its frames.
            bool capes = names.Contains("capes");
            var list = new List<string>();
            foreach (var d in Core.ClothingDb.All.Where(c => c.Accessory))
            {
                if (capes && (d.Slot != Core.ClothingSlot.Cloak || list.Any(n => Core.ClothingDb.Get(n)?.Style == d.Style))) continue;
                var look = new Core.Appearance { HairStyle = 1, HairColor = 2, Hat = "" };
                look.Wear(d.Slot, d.Id);
                sprites.Add((d.Id, capes ? Sprites.FarmerSheet(look) : Sprites.FarmerPreview(look)));
                list.Add(d.Id);
            }
            if (capes)
            {
                var plain = new Core.Appearance { HairStyle = 1, HairColor = 2, Hat = "", Cloak = "cloak_red" };
                sprites.Add(("cloak_red", Sprites.FarmerSheet(plain)));
                list.Add("cloak_red");
            }
            names = list.ToArray();
            scale = capes ? 4 : 4;
            pageH = 1000;
        }
        if (names != null && names.Contains("magic"))
        {
            // The witch's craft: enchanted tools, potions, the cauldron and the ornaments, every frame.
            var ids = Core.Witchcraft.Tools.Concat(Core.Witchcraft.Potions.Select(p => p.Id)).Append(Core.Witchcraft.Cauldron).Concat(Core.Witchcraft.Decor).ToList();
            names = sprites.Select(t => t.Name)
                .Where(n => ids.Any(id => n == "icon_" + id || (n.StartsWith("placed_" + id) && char.IsDigit(n[^1]) && n.Length <= ("placed_" + id).Length + 2)))
                .ToArray();
            scale = 5;
            pageH = 1100;
        }
        if (names != null && names.Any(n => n.StartsWith("bust")))
        {
            // busts: the valley's named people; busthair: every hair style; bustwear: one of each kind of clothes;
            // bustmoods: a few people in every mood; bustfolk: neighbours from all over the valley; bustscenes: every backdrop.
            var list = new List<string>();
            void Add(string n, BustLook b)
            {
                sprites.Add((n, Sprites.BustPreview(b)));
                list.Add(n);
            }
            if (names.Contains("busts"))
            {
                Add("bruno", Play.Portraits.Bruno);
                Add("witch", Play.Portraits.Witch);
                foreach (var f in Core.VillagerDb.Folk)
                {
                    var v = new Core.Villager { Id = 1, Name = f.Name, Role = f.Role, Folk = f.Key };
                    Add(f.Key, Play.Portraits.Of(v, f.Look.Clone()));
                }
                foreach (var role in Enum.GetValues<Core.VillagerRole>().Where(r => r != Core.VillagerRole.Neighbor))
                {
                    var v = new Core.Villager { Id = 50 + (int)role, LookSeed = 777 + (int)role * 31, Role = role, Name = role.ToString() };
                    Add(role.ToString().ToLowerInvariant(), Play.Portraits.Of(v, Core.VillagerDb.LookOf(v)));
                }
                for (int i = 0; i < Core.VillagerDb.Merchants.Count; i++)
                    Add($"merchant{i}", Play.Portraits.Merchant(new Core.MerchantVisit { Name = Core.VillagerDb.Merchants[i].Name }));
            }
            if (names.Contains("busthair"))
                for (int style = 0; style < Core.Appearance.HairStyleCount; style++)
                    Add(Sprites.HairStyleNames[style].ToLowerInvariant(), new BustLook($"hair{style}", new Core.Appearance
                    {
                        HairStyle = style, HairColor = (style * 3) % Core.Appearance.HairColorCount, Body = style % 2, Skin = style % 6,
                        Eyes = style % 5, Hat = "", Top = "tunic_blue", Lips = style % 3, Blush = style % 2, Marks = style % 4,
                    }, BustScene.Village));
            if (names.Contains("bustwear"))
            {
                var slots = new[] { Core.ClothingSlot.Hat, Core.ClothingSlot.Top, Core.ClothingSlot.Cloak, Core.ClothingSlot.Glasses, Core.ClothingSlot.Neck, Core.ClothingSlot.Back };
                foreach (var d in Core.ClothingDb.All.Where(c => slots.Contains(c.Slot)).GroupBy(c => (c.Slot, c.Style)).Select(g => g.First()))
                {
                    var look = new Core.Appearance { HairStyle = 0, HairColor = 1, Hat = "", Top = "tunic_green", Body = d.Id.Length % 2 };
                    look.Wear(d.Slot, d.Id);
                    Add(d.Id, new BustLook("wear" + d.Id, look, BustScene.Village));
                }
            }
            if (names.Contains("bustmoods"))
            {
                var moods = Enum.GetValues<Core.Mood>();
                void AddMoods(string n, BustLook b)
                {
                    sprites.Add((n, Sprites.BustPreview(b, moods)));
                    list.Add(n);
                }
                AddMoods("bruno", Play.Portraits.Bruno);
                AddMoods("witch", Play.Portraits.Witch);
                foreach (var key in new[] { "marigold", "tobiah", "ysolde", "dorran" })
                {
                    var f = Core.VillagerDb.FolkByKey(key)!;
                    AddMoods(key, Play.Portraits.Of(new Core.Villager { Id = 1, Name = f.Name, Role = f.Role, Folk = f.Key }, f.Look.Clone()));
                }
            }
            if (names.Contains("bustfolk"))
                for (int i = 0; i < 30; i++)
                {
                    var v = new Core.Villager { Id = 100 + i, LookSeed = 9001 + i * 977, Name = new[] { "Agna", "Bertil", "Cora", "Edvin", "Frida", "Gunnar", "Hedda", "Kasimir", "Ilse", "Magnus" }[i % 10] };
                    Add($"{v.Name}{i}", Play.Portraits.Of(v, Core.VillagerDb.LookOf(v)));
                }
            if (names.Contains("bustscenes"))
                foreach (var scene in Enum.GetValues<BustScene>())
                {
                    sprites.Add((scene.ToString(), Sprites.BustBackdrop(scene)));
                    list.Add(scene.ToString());
                }
            names = list.ToArray();
            scale = 3;
            pageH = 1400;
        }
        if (names != null && names.Contains("outfits"))
        {
            // The newer clothes, one look each, with all their poses.
            var looks = new (string Hat, string Top, string Bottom, string Shoes)[]
            {
                ("flower_wreath", "bodice_green", "long_skirt_red", "boots_tan"),
                ("headscarf_red", "embroidered_shirt", "long_skirt_black", "boots_red"),
                ("alpine_hat", "overalls_denim", "trousers_blue", "clogs"),
                ("beret_red", "embroidered_blue", "shorts_navy", "boots_green"),
                ("headscarf_blue", "overalls_brown", "long_skirt_blue", "clogs"),
            };
            for (int i = 0; i < looks.Length; i++)
            {
                var l = looks[i];
                sprites.Add(($"outfit{i}", Sprites.FarmerSheet(new Core.Appearance
                {
                    Skin = i % 6, HairStyle = i % 6, HairColor = (i * 3) % 8, Hat = l.Hat, Top = l.Top, Bottom = l.Bottom, Shoes = l.Shoes,
                })));
                names = names.Append($"outfit{i}").ToArray();
            }
        }
        foreach (var (name, tex) in sprites)
        {
            if (names != null && !names.Contains(name)) continue;
            int s = tex.Width > 300 ? 1 : scale;
            int w = Math.Max(tex.Width * s, Gfx.Font.Measure(name)) + 8;
            int h = tex.Height * s + 14;
            if (x + w > width)
            {
                x = 8;
                y += rowH;
                rowH = 0;
            }
            placed.Add((tex, name, x, y));
            x += w;
            rowH = Math.Max(rowH, h);
        }
        int height = y + rowH + 8;
        for (int page = 0; page * pageH < height; page++)
        {
            using var rt = new RenderTarget2D(gd, width, pageH);
            gd.SetRenderTarget(rt);
            gd.Clear(new Color(110, 140, 120));
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(0, -page * pageH, 0));
            foreach (var (t, n, px, py) in placed)
            {
                int s = t.Width > 300 ? 1 : scale;
                sb.Draw(t, new Rectangle(px, py, t.Width * s, t.Height * s), Color.White);
                Gfx.Font.Draw(sb, n, new Vector2(px, py + t.Height * s + 2), Color.Black);
            }
            sb.End();
            gd.SetRenderTarget(null);
            var path = outPath.Replace(".png", $"_{page}.png");
            using var fs = File.Create(path);
            rt.SaveAsPng(fs, width, pageH);
            Console.WriteLine("wrote " + path);
        }
    }
}
