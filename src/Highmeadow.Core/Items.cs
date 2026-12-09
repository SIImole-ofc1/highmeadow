namespace Highmeadow.Core;

public enum ItemKind { Tool, Seed, Crop, Resource, Forage, Food, AnimalProduct }

public enum ToolType { None, Hoe, WateringCan, Axe, Pickaxe, Scythe }

public sealed record ItemDef(
    string Id,
    string Name,
    ItemKind Kind,
    int SellPrice,
    int BuyPrice,
    ToolType Tool,
    string? CropId,
    int Energy,
    string Description)
{
    public bool IsTool => Kind == ItemKind.Tool;
    public int MaxStack => IsTool ? 1 : Inventory.MaxStack;
    public bool Sellable => SellPrice > 0 && !IsTool;
    public bool Edible => Energy > 0;
}

public static class ItemDb
{
    static readonly Dictionary<string, ItemDef> Items = new();

    public static IEnumerable<ItemDef> All => Items.Values;

    public static ItemDef Get(string id) =>
        Items.TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"Unknown item '{id}'");

    public static bool Exists(string id) => Items.ContainsKey(id);

    static ItemDb()
    {
        AddTool("hoe", "Hoe", ToolType.Hoe, "Turns grass into soil you can plant in.");
        AddTool("watering_can", "Watering Can", ToolType.WateringCan, "Water crops every day. Refill at the well or pond.");
        AddTool("axe", "Axe", ToolType.Axe, "Chops trees, stumps and twigs into wood.");
        AddTool("pickaxe", "Pickaxe", ToolType.Pickaxe, "Breaks rocks. Also clears tilled soil.");
        AddTool("scythe", "Scythe", ToolType.Scythe, "Cuts weeds and flowers. Free to swing.");

        foreach (var crop in CropDb.All)
        {
            Add(new ItemDef(crop.SeedId, crop.Name + " Seeds", ItemKind.Seed, crop.SeedPrice / 2, crop.SeedPrice,
                ToolType.None, crop.Id, 0,
                $"{crop.SeasonText}. Ripe in {crop.DaysToMature} days." + (crop.Regrows ? $" Regrows every {crop.RegrowDays}." : "")));
            Add(new ItemDef(crop.Id, crop.Name, ItemKind.Crop, crop.SellPrice, 0, ToolType.None, crop.Id, 0, crop.Description));
        }

        Add(new ItemDef("wood", "Wood", ItemKind.Resource, 2, 0, ToolType.None, null, 0, "Sturdy mountain pine."));
        Add(new ItemDef("stone", "Stone", ItemKind.Resource, 2, 0, ToolType.None, null, 0, "Grey granite from the slopes."));
        Add(new ItemDef("fiber", "Fiber", ItemKind.Resource, 1, 0, ToolType.None, null, 0, "Tough meadow grass."));

        Add(new ItemDef("wild_leek", "Wild Leek", ItemKind.Forage, 60, 0, ToolType.None, null, 10, "Smells like spring. Edible."));
        Add(new ItemDef("wild_berries", "Wild Berries", ItemKind.Forage, 45, 0, ToolType.None, null, 15, "Tart little berries. Edible."));
        Add(new ItemDef("chanterelle", "Chanterelle", ItemKind.Forage, 90, 0, ToolType.None, null, 20, "A golden forest mushroom. Edible."));
        Add(new ItemDef("pine_cone", "Pine Cone", ItemKind.Forage, 35, 0, ToolType.None, null, 0, "A frosty souvenir from the pines."));

        Add(new ItemDef("hot_cocoa", "Hot Cocoa", ItemKind.Food, 30, 60, ToolType.None, null, 45, "Warms you right up. Restores 45 energy."));
        Add(new ItemDef("trail_mix", "Trail Mix", ItemKind.Food, 15, 30, ToolType.None, null, 20, "Nuts and dried fruit. Restores 20 energy."));
        Add(new ItemDef("goat_milk", "Goat Milk", ItemKind.AnimalProduct, 125, 0, ToolType.None, null, 25, "A gift from Pebble. Edible."));
    }

    static void AddTool(string id, string name, ToolType tool, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Tool, 0, 0, tool, null, 0, desc));

    static void Add(ItemDef def) => Items.Add(def.Id, def);
}
