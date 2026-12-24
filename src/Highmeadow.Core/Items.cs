namespace Highmeadow.Core;

/// <summary>Heirloom: something there's only one of that's carried or used (see <see cref="Heirlooms"/>).</summary>
public enum ItemKind { Tool, Weapon, Seed, Crop, Resource, Forage, Food, AnimalProduct, Fish, Placeable, Clothing, Animal, Meat, Heirloom }

public enum ToolType { None, Hoe, WateringCan, Axe, Pickaxe, Scythe, FishingRod, Sword, Staff }

/// <summary>Where something can be put down.</summary>
public enum PlaceWhere { Anywhere, Outdoors, Indoors, Wall, Water }

/// <summary>How a placeable item behaves once it is on the ground.</summary>
public sealed record PlaceInfo(bool Solid, int Light = 0, PlaceWhere Where = PlaceWhere.Anywhere)
{
    /// <summary>Gates: interacting opens and closes them.</summary>
    public bool Opens { get; init; }

    /// <summary>Lies flat on the ground (rugs): drawn under everything else.</summary>
    public bool Flat { get; init; }

    /// <summary>Low enough to jump over, like a fence.</summary>
    public bool Low { get; init; }

    /// <summary>Built for looks: listed on the Decor tab.</summary>
    public bool Decor { get; init; }

    /// <summary>Walls and floors: drawn joined up with neighbours of the same kind.</summary>
    public bool Joins { get; init; }

    /// <summary>Furniture of a village shop (see <see cref="ShopRooms"/>): it stays where it is and nobody can have it.</summary>
    public bool Fixture { get; init; }
}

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
    /// <summary>Tool and sword strength: 0 basic, 1 copper, 2 iron, 3 gold (and crystal), 4 diamond, 5 mithril.</summary>
    public int Tier { get; init; }

    public int Damage { get; init; }
    public PlaceInfo? Place { get; init; }

    /// <summary>For a wand or staff: the id of the spell it casts (see <see cref="Spells"/>).</summary>
    public string? Spell { get; init; }

    /// <summary>Mana a drink gives back.</summary>
    public int Mana { get; init; }

    /// <summary>For the witch's tools: what the enchantment does.</summary>
    public Enchant Enchant { get; init; }

    /// <summary>Kept to the bag: it can't be dropped, put in a chest, thrown away or sold (the summoning items).</summary>
    public bool Bound { get; init; }

    /// <summary>A potion: drunk from the hotbar for a boost or a spell.</summary>
    public bool IsPotion => Witchcraft.Potion(Id) != null;

    public bool IsStaff => Spell != null;

    /// <summary>A bow: held and aimed like a staff, but it asks for no mana.</summary>
    public bool IsBow => Spell == "arrow";

    public bool IsTool => Kind is ItemKind.Tool or ItemKind.Weapon;
    public bool IsPlaceable => Place != null;
    public int MaxStack => IsTool || ItemDb.IsUnique(Id) ? 1 : Inventory.MaxStack;
    public bool Sellable => SellPrice > 0 && Tool is not (ToolType.WateringCan or ToolType.FishingRod) && Kind != ItemKind.Animal;
    public bool Edible => Energy > 0 || Mana > 0;

    /// <summary>Health a bite gives back, in whole hearts' worth: about one heart for every 20 energy.</summary>
    public int Heal => Energy > 0 ? HeartsFor(Energy) * GameState.HeartHp : 0;

    public static int HeartsFor(int energy) => Math.Max(1, (int)MathF.Round(energy / 20f, MidpointRounding.AwayFromZero));

    /// <summary>Tools you swing and hold down (hoe, axe...), as opposed to things used once per press.</summary>
    public bool Swings => Kind == ItemKind.Tool && Tool != ToolType.FishingRod || Kind == ItemKind.Weapon;
}

public static class ItemDb
{
    static readonly Dictionary<string, ItemDef> Items = new();

    public static IEnumerable<ItemDef> All => Items.Values;

    public static ItemDef Get(string id) =>
        Items.TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"Unknown item '{id}'");

    public static bool Exists(string id) => Items.ContainsKey(id);

    /// <summary>A summoning item: it stays in its farmer's bag (no chest, no ground, no trash, no selling).</summary>
    public static bool IsBound(string id) => Items.TryGetValue(id, out var d) && d.Bound;

    /// <summary>Something there's only one of, earned with a quest: it can go in a chest, but it's never sold, given away, dropped or lost.</summary>
    public static bool IsUnique(string id) => Quests.Unique.Contains(id);

    public static readonly string[] Ores =
    {
        "coal", "copper_ore", "tin_ore", "iron_ore", "silver_ore", "quartz", "gold_ore", "crystal", "amethyst", "topaz", "jade",
        "ruby", "sapphire", "emerald", "obsidian", "diamond", "mithril_ore",
    };

    /// <summary>The precious stones: cut and sold, set in rings, or worked into the finest tools.</summary>
    public static readonly string[] Gems = { "quartz", "amethyst", "topaz", "jade", "ruby", "sapphire", "emerald", "diamond" };

    /// <summary>What each tier of tool is made of, for descriptions.</summary>
    public static string TierName(int tier) => tier switch
    {
        0 => "Basic", 1 => "Copper", 2 => "Iron", 3 => "Gold", 4 => "Diamond", _ => "Mithril",
    };

    static ItemDb()
    {
        Tool("hoe", "Hoe", ToolType.Hoe, 0, "Turns grass into soil you can plant in.");
        Tool("watering_can", "Watering Can", ToolType.WateringCan, 0, "Water crops every day. Refill at the well or any water.");
        Tool("axe", "Axe", ToolType.Axe, 0, "Chops trees, stumps and logs into wood.");
        Tool("copper_axe", "Copper Axe", ToolType.Axe, 1, "Bites twice as deep as the old axe.");
        Tool("iron_axe", "Iron Axe", ToolType.Axe, 2, "Fells a pine in a few swings.");
        Tool("pickaxe", "Pickaxe", ToolType.Pickaxe, 0, "Breaks rocks, coal and copper. Also clears soil.");
        Tool("copper_pickaxe", "Copper Pickaxe", ToolType.Pickaxe, 1, "Strong enough for iron ore.");
        Tool("iron_pickaxe", "Iron Pickaxe", ToolType.Pickaxe, 2, "Cracks gold and crystal.");
        Tool("scythe", "Scythe", ToolType.Scythe, 0, "Cuts weeds, ferns and tall grass. Free to swing.");
        // (Nobody begins with one: it's made at a workbench, with copper for the hook and the rings, or bought from a fisher.)
        Add(new ItemDef("fishing_rod", "Fishing Rod", ItemKind.Tool, 12, 480, ToolType.FishingRod, null, 0, "Face the water and cast. Reel in when it bites!"));
        Tool("copper_hoe", "Copper Hoe", ToolType.Hoe, 1, "Quicker and lighter than the old one. One patch at a stroke.");
        Tool("iron_hoe", "Iron Hoe", ToolType.Hoe, 2, "Goes in easily and comes out clean. One patch at a stroke.");
        Tool("copper_can", "Copper Watering Can", ToolType.WateringCan, 1, "Waters two patches in a row, the way you face.");
        Tool("iron_can", "Iron Watering Can", ToolType.WateringCan, 2, "Waters three patches in a row, the way you face.");
        Tool("iron_scythe", "Iron Scythe", ToolType.Scythe, 2, "Cuts the patch you aim at and everything round it.");
        Tool("gold_axe", "Gold Axe", ToolType.Axe, 3, "Fells an oak in a couple of swings.");
        Tool("gold_pickaxe", "Gold Pickaxe", ToolType.Pickaxe, 3, "Splits boulders like bread, and digs out rubies, sapphires and diamonds.");
        Tool("copper_scythe", "Copper Scythe", ToolType.Scythe, 1, "A keener edge that never tires.");
        Tool("gold_hoe", "Gold Hoe", ToolType.Hoe, 3, "So light it nearly lifts itself. One patch at a stroke.");
        Tool("gold_can", "Gold Watering Can", ToolType.WateringCan, 3, "Waters four patches in a row, the way you face.");
        Tool("gold_scythe", "Gold Scythe", ToolType.Scythe, 3, "Sweeps the patch you aim at and everything round it.");
        Tool("diamond_axe", "Diamond Axe", ToolType.Axe, 4, "A diamond edge set in steel. Fells an oak in two swings.");
        Tool("diamond_pickaxe", "Diamond Pickaxe", ToolType.Pickaxe, 4, "Bites through anything, even mithril.");
        Tool("diamond_hoe", "Diamond Hoe", ToolType.Hoe, 4, "Cuts turf like butter, quick as you like. One patch at a stroke.");
        Tool("diamond_can", "Diamond Watering Can", ToolType.WateringCan, 4, "Waters five patches in a row, the way you face.");
        Tool("diamond_scythe", "Diamond Scythe", ToolType.Scythe, 4, "Cuts a wide swathe: everything within two tiles.");
        Tool("mithril_axe", "Mithril Axe", ToolType.Axe, 5, "Light as a feather and sharper than frost. Trees barely argue.");
        Tool("mithril_pickaxe", "Mithril Pickaxe", ToolType.Pickaxe, 5, "Rings like a bell. Boulders fall apart at a tap.");
        Tool("mithril_hoe", "Mithril Hoe", ToolType.Hoe, 5, "Weighs no more than a feather, and never slows down. One patch at a stroke.");
        Tool("mithril_can", "Mithril Watering Can", ToolType.WateringCan, 5, "Waters six patches in a row, the way you face.");
        Tool("mithril_scythe", "Mithril Scythe", ToolType.Scythe, 5, "Cuts everything within two tiles, without a sound.");

        Weapon("wooden_sword", "Wooden Sword", 0, 2, "Better than a stick. Just.");
        Weapon("copper_sword", "Copper Sword", 1, 4, "A bright blade for dark nights.");
        Weapon("iron_sword", "Iron Sword", 2, 6, "Heavy, honest steel.");
        Weapon("gold_sword", "Gold Sword", 3, 8, "Gleams even in the dark. Monsters notice.");
        Weapon("crystal_sword", "Crystal Sword", 3, 10, "Hums softly. Shadows fear it.");
        Weapon("silver_sword", "Silver Sword", 2, 7, "Bright as moonlight. A ghost's favourite thing to avoid.");
        Weapon("obsidian_blade", "Obsidian Blade", 3, 11, "Black volcanic glass, knapped to a cruel edge.");
        Weapon("ruby_sword", "Ruby Sword", 3, 12, "A gold blade with a ruby in the hilt that glows when it strikes.");
        Weapon("diamond_sword", "Diamond Sword", 4, 14, "Diamond along the edge, steel at the heart. Cuts clean through.");
        Weapon("mithril_sword", "Mithril Sword", 5, 18, "Forged from the rarest metal in the mountains. Barely weighs a thing.");

        // Magic: each wand or staff casts one spell, paid for with mana.
        Staff("spark_wand", "Spark Wand", Spells.Spark, 1, "Casts a quick crackling bolt where you aim. 4 mana.");
        Staff("frost_staff", "Frost Staff", Spells.Frost, 2, "Casts an icy shard that slows whatever it hits. 7 mana.");
        Staff("fire_staff", "Fire Staff", Spells.Fireball, 3, "Casts a fireball that bursts on everything nearby. 10 mana.");
        Staff("mending_staff", "Staff of Mending", Spells.Mend, 2, "Mends two of your hearts. 18 mana.");
        Staff("bloom_staff", "Bloom Staff", Spells.Bloom, 3, "Crops on and around the patch you aim at grow a step, each only once a day. 20 mana.");

        foreach (var crop in CropDb.All)
        {
            Add(new ItemDef(crop.SeedId, crop.Name + " Seeds", ItemKind.Seed, crop.SeedPrice / 2, crop.SeedPrice,
                ToolType.None, crop.Id, 0,
                $"{crop.SeasonText}. Ripe in {crop.DaysToMature} days." + (crop.Regrows ? $" Regrows every {crop.RegrowDays}." : "")));
            Add(new ItemDef(crop.Id, crop.Name, ItemKind.Crop, crop.SellPrice, 0, ToolType.None, crop.Id, 0, crop.Description));
        }

        Resource("wood", "Wood", 2, "Sturdy mountain pine.");
        Resource("stone", "Stone", 2, "Grey granite from the slopes.");
        Resource("fiber", "Fiber", 1, "Tough meadow grass.");
        Resource("coal", "Coal", 15, "Burns hot. Smelt ore with it.");
        Resource("copper_ore", "Copper Ore", 10, "Smelt 5 and a coal in a furnace for a bar.");
        Resource("iron_ore", "Iron Ore", 20, "Smelt 5 and a coal in a furnace for a bar.");
        Resource("gold_ore", "Gold Ore", 40, "Smelt 5 and a coal in a furnace for a bar.");
        Resource("crystal", "Crystal", 120, "A cold blue shard from the high quarry.");
        Resource("tin_ore", "Tin Ore", 8, "Soft and grey. Smelt 2 with 3 copper ore and a coal for a bronze bar.");
        Resource("silver_ore", "Silver Ore", 30, "Smelt 5 and a coal in a furnace for a bar.");
        Resource("mithril_ore", "Mithril Ore", 160, "A pale, shimmering ore from the deepest seams. Smelt 5 and 3 coal for a bar.");
        Resource("quartz", "Quartz", 40, "A clear, milky shard. Pretty, and common enough.");
        Resource("amethyst", "Amethyst", 90, "A deep violet gem.");
        Resource("topaz", "Topaz", 100, "A honey-gold gem that catches the sun.");
        Resource("jade", "Jade", 110, "Cool green stone, smooth as a pond.");
        Resource("ruby", "Ruby", 220, "A blood-red gem. Burns like a coal in the light.");
        Resource("sapphire", "Sapphire", 220, "A blue as deep as a mountain lake.");
        Resource("emerald", "Emerald", 240, "A green gem with a fire inside.");
        Resource("obsidian", "Obsidian", 140, "Black volcanic glass. Takes a wicked edge.");
        Resource("diamond", "Diamond", 500, "The hardest thing in the valley. Makes the finest tools.");
        Resource("bronze_bar", "Bronze Bar", 78, "Copper and tin. For lanterns, bells and fittings.");
        Resource("silver_bar", "Silver Bar", 205, "Bright and soft. For rings, swords and candlesticks.");
        Resource("mithril_bar", "Mithril Bar", 1000, "Light, bright and unbreakable. The very best tools are made of it.");
        // Jewellery: made at the workbench from bars and gems, worth a great deal more than its parts.
        Resource("silver_ring", "Silver Ring", 420, "A plain band of polished silver.");
        Resource("gold_ring", "Gold Ring", 650, "A heavy gold band.");
        Resource("amethyst_pendant", "Amethyst Pendant", 700, "A violet stone on a silver chain.");
        Resource("ruby_amulet", "Ruby Amulet", 1100, "A ruby in a gold setting, warm to the touch.");
        Resource("sapphire_brooch", "Sapphire Brooch", 1100, "A sapphire ringed with silver, for a cloak.");
        Resource("emerald_circlet", "Emerald Circlet", 1300, "A slim gold circlet set with an emerald.");
        Resource("diamond_ring", "Diamond Ring", 2400, "A diamond on a gold band. Someone will be very happy.");
        Resource("snowball", "Snowball", 0, "Packed snow from a winter drift. Three make a snowman. Melts in spring.");
        Resource("copper_bar", "Copper Bar", 80, "For tools, swords and lamps.");
        Resource("iron_bar", "Iron Bar", 140, "For better tools and swords.");
        Resource("gold_bar", "Gold Bar", 265, "Gleams even at night.");
        Resource("shadow_essence", "Shadow Essence", 45, "Left behind by a night slime. Faintly cold.");
        Resource("silk", "Spider Silk", 20, "Fine, strong and a little sticky. Spin two into three fibers by hand.");
        Resource("spider_eye", "Spider Eye", 35, "Glassy and unblinking. The witches are said to want them.");
        Resource("bone", "Bone", 15, "Dropped by a night skeleton. Two make a bone lantern.");
        Resource("sugar", "Sugar", 20, "Boiled down from sugar cane. For sweets and baking.");
        Resource("flour", "Flour", 25, "Wheat ground fine. For bread, cakes and pastry.");

        Forage("wild_leek", "Wild Leek", 45, 10, "Smells like spring. Edible.");
        Forage("morel", "Morel", 75, 15, "A wrinkly spring mushroom. Edible.");
        foreach (var b in Berries.All) Forage(b.Id, b.Name, b.Price, b.Energy, b.About + " Edible.");
        Forage("mint", "Mountain Mint", 35, 8, "Cool and fresh. Edible.");
        Forage("chanterelle", "Chanterelle", 65, 20, "A golden forest mushroom. Edible.");
        Forage("hazelnut", "Hazelnut", 45, 12, "Fell from the hazel by the road. Edible.");
        Forage("pine_cone", "Pine Cone", 20, 0, "A frosty souvenir from the pines.");
        Forage("winter_root", "Winter Root", 60, 18, "Dug from under the snow. Edible.");

        Food("hot_cocoa", "Hot Cocoa", 30, 60, 45, "Warms you right up.");
        Add(new ItemDef("mana_tonic", "Mana Tonic", ItemKind.Food, 50, 0, ToolType.None, null, 0,
            "Minty, fizzy and faintly glowing. Restores 40 mana.") { Mana = 40 });
        Food("honey", "Honey", 70, 0, 30, "A jar of golden honey from your own bees.");
        Food("trail_mix", "Trail Mix", 15, 30, 20, "Nuts and dried fruit.");
        Food("grilled_fish", "Grilled Fish", 75, 0, 50, "Crispy skin, smoky and warm.");
        Food(Bait.DriedFish, "Dried Fish", 70, 0, 30, "Salty, chewy and keeps for ever. The best bait there is: bites come sooner, and the rare fish come up.");
        Food("baked_potato", "Baked Potato", 130, 0, 40, "Straight from the embers.");
        Food("mushroom_soup", "Mushroom Soup", 230, 0, 60, "Earthy and rich.");
        Food("berry_tart", "Berry Tart", 175, 0, 55, "Sweet, sticky, perfect.");
        Food("veggie_stew", "Veggie Stew", 210, 0, 70, "A whole garden in a bowl.");
        Food("omelette", "Omelette", 150, 0, 45, "Fluffy and golden.");
        Food("bread", "Bread", 70, 0, 35, "A crusty loaf, good with everything.");
        Food("tomato_soup", "Tomato Soup", 140, 0, 50, "Bright red and warming.");
        Food("beet_soup", "Beet Soup", 350, 0, 65, "Deep red, with potato and a swirl of cream.");
        Food("dumplings", "Potato Dumplings", 105, 0, 60, "Little half-moons of dough stuffed with potato.");
        Food("pancakes", "Pancakes", 250, 0, 45, "A tall stack, still steaming.");
        Food("garden_salad", "Garden Salad", 95, 0, 35, "Crisp and fresh from the field.");
        Food("porridge", "Porridge", 200, 0, 35, "Warm wheat and milk for a long day.");
        Food("fisher_pie", "Fisher's Pie", 290, 0, 80, "Fish and potato under a golden crust.");

        // Sweets.
        Food("sugar_candy", "Sugar Candy", 30, 0, 15, "Little striped sweets that crack between your teeth.");
        Food("toffee", "Toffee", 90, 0, 25, "Chewy, buttery and gone too soon.");
        Food("cookies", "Cookies", 52, 0, 25, "Still warm. Crumbs everywhere.");
        Food("honey_cake", "Honey Cake", 280, 0, 70, "Thin layers of honey sponge and cream.");
        Food("berry_juice", "Berry Juice", 130, 0, 48, "Pressed from whatever the bushes had. It stains.");
        Food("forest_jam", "Forest Jam", 210, 0, 40, "All the berries of the wood in one jar.");
        Food("strawberry_jam", "Strawberry Jam", 270, 0, 35, "A jar of spring to open in winter.");
        Food("strawberry_cake", "Strawberry Cake", 340, 0, 90, "Cream, sponge and a crown of strawberries.");
        Food("pumpkin_pie", "Pumpkin Pie", 600, 0, 85, "Spiced and golden. Smells like fall.");
        Food("candied_hazelnuts", "Candied Hazelnuts", 240, 0, 30, "Glassy, crunchy and very hard to stop eating.");
        Food("snow_cream", "Snow Cream", 190, 0, 30, "Fresh snow stirred with milk and sugar. A winter treat.");
        Food("syrup_waffle", "Syrup Waffle", 65, 0, 35, "Two thin waffles with warm syrup in between.");
        Food("berry_strudel", "Berry Strudel", 200, 0, 60, "Paper-thin pastry rolled round tart berries.");
        Food("sweet_bun", "Sweet Bun", 105, 0, 30, "A soft twist of dough with a sugar crust.");
        Food("panna_cotta", "Panna Cotta", 300, 0, 40, "Sweet cream, set just enough to wobble.");

        // Hunted in the woods: raw, so cook it first.
        Meat("venison", "Venison", 50, "A lean cut from a forest deer. Cook it first.");
        Meat("boar_meat", "Boar Meat", 55, "Dark, rich meat from a wild boar. Cook it first.");
        Meat("rabbit_meat", "Rabbit Meat", 28, "A small, tender cut. Cook it first.");
        Meat("duck_meat", "Duck", 35, "A plump wild duck. Cook it first.");
        Meat("game_meat", "Small Game", 12, "A few bites from a squirrel or a songbird. Cook it first.");

        // Pastimes: a drink, a smoke, a song, and a stick to roast meat on over a campfire.
        Food("beer", "Beer", 80, 110, 20, "A frothy mug of hop beer, drunk with C. Leaves you a little tipsy.");
        Add(new ItemDef("cigarette", "Cigarette", ItemKind.Resource, 75, 450, ToolType.None, null, 0,
            "Rolled tobacco. Light one with C: it stays between your lips for a little over a minute. Rarely sold, and dear."));
        Add(new ItemDef("guitar", "Guitar", ItemKind.Resource, 380, 900, ToolType.None, null, 0,
            "Six strings and a hollow body. Press C to play it: your number keys are its notes."));
        Resource("roasting_stick", "Roasting Stick", 3, "Spear raw meat on it with C, then hold it by a campfire to roast it. C again takes it off.");
        Food("charred_meat", "Charred Meat", 2, 0, 6, "Left far too long over the fire. Crunchy.");

        // Hearty food from the hunt and the kitchen garden.
        Food("cheese", "Cheese", 140, 0, 30, "A little wheel, sharp and creamy.");
        Food("roast_meat", "Roast Meat", 55, 0, 40, "Plain meat browned over the fire.");
        Food("steak", "Venison Steak", 110, 0, 75, "Seared on the outside, pink in the middle.");
        Food("burger", "Burger", 270, 0, 90, "Bread, a thick patty and a slice of tomato.");
        Food("pizza", "Pizza", 340, 0, 85, "Bubbling cheese on tomato and a crisp crust.");
        Food("salami", "Salami", 65, 0, 30, "Cured, peppery and sliced thin.");
        Food("salami_pizza", "Salami Pizza", 440, 0, 110, "Pizza with a crown of crispy salami.");
        Food("sandwich", "Sandwich", 420, 0, 70, "Salami and cheese between two slices of bread.");
        Food("rabbit_stew", "Rabbit Stew", 290, 0, 90, "Rabbit, carrot and potato, slow cooked.");
        Food("hunters_stew", "Hunter's Stew", 380, 0, 110, "Two kinds of meat and forest mushrooms.");
        Food("roast_duck", "Roast Duck", 190, 0, 95, "Crisp skin and a sauce of wild berries.");
        Food("meat_pie", "Meat Pie", 270, 0, 95, "Meat and potato under a golden lid.");
        Food("goulash", "Goulash", 280, 0, 85, "A red, peppery stew of meat, tomato and potato.");
        Food("bacon_eggs", "Bacon and Eggs", 240, 0, 70, "Crispy boar bacon and two eggs, sunny side up.");
        Food("jerky", "Jerky", 35, 0, 20, "Dried strips of sweet, chewy meat.");
        Food("pumpkin_soup", "Pumpkin Soup", 600, 0, 70, "Smooth and orange, with a swirl of cream.");
        Food("carrot_soup", "Carrot Soup", 200, 0, 45, "Bright and sweet.");
        Food("kale_soup", "Kale Soup", 340, 0, 60, "Winter greens and potato. Warms your boots.");
        Food("leek_soup", "Leek Soup", 260, 0, 55, "Wild leeks and potato, creamy and green.");
        Food("fish_soup", "Fish Soup", 200, 0, 65, "Fish and carrot in a golden broth.");
        Food("fries", "Fries", 120, 0, 40, "Golden potato sticks. Salty and hot.");
        Food("blueberry_muffin", "Blueberry Muffin", 90, 0, 40, "Soft and sweet, bursting with berries.");

        Add(new ItemDef("goat_milk", "Goat Milk", ItemKind.AnimalProduct, 92, 0, ToolType.None, null, 25, "A gift from Pebble. Edible."));
        Add(new ItemDef("egg", "Egg", ItemKind.AnimalProduct, 40, 0, ToolType.None, null, 0, "Still warm from the coop."));
        Add(new ItemDef("wool", "Wool", ItemKind.AnimalProduct, 210, 0, ToolType.None, null, 0, "Soft and thick. Mountain sheep are the best."));
        Add(new ItemDef("milk", "Milk", ItemKind.AnimalProduct, 88, 0, ToolType.None, null, 20, "Creamy and fresh. Edible."));

        foreach (var f in FishDb.All.Concat(FishDb.Pond))
            Add(new ItemDef(f.Id, f.Name, ItemKind.Fish, f.Price, 0, ToolType.None, null, 0, f.Description));

        Placeable("torch", "Torch", 5, new PlaceInfo(false, 80), "Kept in the torch box, it's carried in your other hand and lit when it gets dark (T raises or lowers it). G sets one down where you aim. Night slimes keep away from it.");
        Placeable("campfire", "Campfire", 20, new PlaceInfo(true, 120, PlaceWhere.Outdoors), "Cook on it. Warm and bright: crops within 3 tiles grow even in winter.");
        Placeable("chest", "Chest", 30, new PlaceInfo(true) { Low = true }, "Holds 24 stacks of things.");
        // Made at the workbench once their plans are learned on the level-up tree.
        Placeable("scarecrow", "Scarecrow", 40, new PlaceInfo(true, 0, PlaceWhere.Outdoors), "Keeps watch over the crops in a borrowed hat.");
        Placeable("rain_barrel", "Rain Barrel", 60, new PlaceInfo(true) { Low = true }, "Catches the rain. Fill the watering can at it, wherever it stands.");
        Placeable("rocking_chair", "Rocking Chair", 50, new PlaceInfo(false), "Creaks pleasantly. Press E to sit and rock.");
        Placeable("cuckoo_clock", "Cuckoo Clock", 80, new PlaceInfo(true, 0, PlaceWhere.Indoors), "A little wooden bird pops out on the hour.");
        Placeable("bee_house", "Bee House", 90, new PlaceInfo(true, 0, PlaceWhere.Outdoors), $"Its bees make a jar of honey every {GameState.HoneyDays} nights, but not in winter. Press E to collect it.");
        Placeable(GameState.SatchelId, "Lost Satchel", 0, new PlaceInfo(true) { Low = true }, "What you carried when you fainted. Open it to take it all back.");
        // Found in castles and crypts.
        Placeable(Dungeons.TreasureChest, "Treasure Chest", 0, new PlaceInfo(true) { Low = true }, "An old iron-bound chest. What's inside?");
        Placeable(Dungeons.GoldPile, "Pile of Gold", 0, new PlaceInfo(false) { Low = true }, "Old coins, a little green. Press E to scoop them up.");
        Placeable(Dungeons.Sconce, "Wall Torch", 25, new PlaceInfo(false, 72, PlaceWhere.Wall), "An iron bracket with a torch that never quite goes out. Hangs on a wall.");
        Placeable(Dungeons.Cobweb, "Cobweb", 0, new PlaceInfo(false), "Dusty and long abandoned.");
        Placeable(Dungeons.BonePile, "Heap of Bones", 0, new PlaceInfo(false) { Low = true }, "Someone has been down here a long time.");
        Placeable(Dungeons.Coffin, "Coffin", 40, new PlaceInfo(true) { Low = true }, "Its lid is shut tight. Best leave it that way.");
        Placeable(Dungeons.Throne, "Throne", 300, new PlaceInfo(true), "Carved oak and faded velvet, fit for a forgotten king. Press E to sit.");
        Placeable(Dungeons.WeaponRack, "Weapon Rack", 60, new PlaceInfo(true), "Old spears and a shield, long past use.");
        Placeable("workbench", "Workbench", 40, new PlaceInfo(true), "Craft tools, swords and furniture next to it.");
        Placeable("furnace", "Furnace", 50, new PlaceInfo(true, 30), "Smelts ore into bars. Press E at it, put in ore and coal, and come back when they're done.");
        Placeable("fence", "Fence", 2, new PlaceInfo(true, 0, PlaceWhere.Outdoors) { Low = true }, "Keeps animals in. Joins up with its neighbours.");
        Placeable("gate", "Gate", 6, new PlaceInfo(true, 0, PlaceWhere.Outdoors) { Opens = true, Low = true }, "A fence you can open.");
        Placeable("lamp_post", "Lamp Post", 40, new PlaceInfo(true, 100, PlaceWhere.Outdoors), "A tall lamp for paths.");
        Placeable("snowman", "Snowman", 0, new PlaceInfo(true, 0, PlaceWhere.Outdoors), "Say hello to him now and then. He melts in spring.");
        Placeable("winter_tree", "Christmas Tree", 0, new PlaceInfo(true, 50, PlaceWhere.Outdoors), "Twinkling lights for the long winter nights.");
        Placeable("waystone", "Waystone", 60, new PlaceInfo(true, 40, PlaceWhere.Outdoors), "A standing stone with a glowing rune. Press E at any waystone to travel to another; rename and star them in the list.");
        Placeable("brazier", "Brazier", 45, new PlaceInfo(true, 100, PlaceWhere.Outdoors), "An iron fire bowl. Crops within 4 tiles stay warm enough to grow in winter.");
        Placeable("pump", "Water Pump", 40, new PlaceInfo(true, 0, PlaceWhere.Outdoors), "Set it beside a lake, a stream or the well. It fills the water channels joined to it.");
        Placeable("bridge", "Bridge", 6, new PlaceInfo(false, 0, PlaceWhere.Water) { Flat = true, Joins = true }, "Planks and rails to walk over deep water. Set it on a lake or a river; joins up with its neighbours.");
        Placeable("pipe", "Water Channel", 1, new PlaceInfo(false, 0, PlaceWhere.Outdoors) { Flat = true }, "A wooden channel that carries water from a pump. Joins up with its neighbours; you can walk over it.");
        Placeable("sprinkler", "Sprinkler", 30, new PlaceInfo(false, 0, PlaceWhere.Outdoors), "On a channel with water, it waters the 8 patches around it every morning.");
        Placeable("iron_sprinkler", "Iron Sprinkler", 70, new PlaceInfo(false, 0, PlaceWhere.Outdoors), "On a channel with water, it waters everything within 2 tiles (24 patches) every morning.");
        Placeable("bed", "Patchwork Bed", 60, new PlaceInfo(true, 0, PlaceWhere.Indoors) { Decor = true }, "Every patch was somebody's shirt once. Sleep here to end the day.");
        Placeable("table", "Table", 30, new PlaceInfo(true, 0, PlaceWhere.Indoors), "A solid pine table.");
        Placeable("chair", "Chair", 15, new PlaceInfo(false, 0, PlaceWhere.Indoors), "Has a cushion. Fancy.");
        Placeable("bookshelf", "Bookshelf", 45, new PlaceInfo(true, 0, PlaceWhere.Indoors), "Full of mountain stories.");
        Placeable("rug", "Rug", 30, new PlaceInfo(false, 0, PlaceWhere.Indoors) { Flat = true }, "A woven rug. Soft underfoot.");
        Placeable("potted_plant", "Potted Plant", 20, new PlaceInfo(true) { Low = true }, "A bit of the meadow indoors.");
        Placeable("floor_lamp", "Floor Lamp", 50, new PlaceInfo(true, 90, PlaceWhere.Indoors), "A warm reading light.");
        Placeable("fireplace", "Fireplace", 80, new PlaceInfo(true, 110, PlaceWhere.Indoors), "Crackles all night long.");
        Placeable("wardrobe", "Wardrobe", 50, new PlaceInfo(true, 0, PlaceWhere.Indoors), "Change your clothes here.");
        Placeable(Dungeons.Mimic, "Mimic Chest", 0, new PlaceInfo(true) { Low = true }, "A chest with teeth. It sits as still as any other chest, until someone opens it.");
        Placeable(Bait.Rack, "Drying Rack", 60, new PlaceInfo(true, 0, PlaceWhere.Outdoors), $"Hang up to {Bait.Hooks} fish on it with E. After {Bait.DryDays} nights in the open air they're dried fish. Outdoors only.");
        Placeable("keg", "Brewing Keg", 80, new PlaceInfo(true), "Brew beer from hops and wheat: press E at it, or open the Craft tab next to it.");
        Placeable("loom", "Tailor's Loom", 60, new PlaceInfo(true), "Weave wool from your sheep into clothes: press E at it, or open the Craft tab next to it.");
        Decor("gem_lamp", "Gem Lamp", 120, new PlaceInfo(true, 110), "Quartz and amethyst in a bronze cage, glowing a soft violet. Monsters keep out of its light.");
        Decor("candelabra", "Silver Candelabra", 150, new PlaceInfo(true, 90, PlaceWhere.Indoors), "Five candles on polished silver.");
        Placeable("painting", "Painting", 70, new PlaceInfo(false, 0, PlaceWhere.Wall), "The peaks at dawn. Hangs on a wall.");

        // What friends give at the end of their story (see Bonds.Keepsakes). Nobody would sell these.
        Placeable("marens_ribbon", "Maren's Ribbon", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "First prize for marrows, the third year running. From Tobiah. Hangs on a wall.");
        Placeable("pressed_flower", "Marigold's Flower", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "A blue flower that isn't in any book, pressed between two panes. Hangs on a wall.");
        Placeable("old_bertha", "Old Bertha", 0, new PlaceInfo(true, 0, PlaceWhere.Indoors) { Low = true }, "Half of a sixty-one-year-old sourdough, in a crock. From Hanne. Likes gossip.");
        Placeable("hunters_knife", "Grandfather's Knife", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "Brannock's grandfather's, for one hunt a year. Hangs on a wall.");
        Placeable("hand_bell", "Dorran's Bell", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "Cast from the same pour as the castle's. Ring it with E. Hangs on a wall.");
        Placeable("first_page", "The First Page", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "'Came over the pass. Valley green. Will stay.' From Aldous. Hangs on a wall.");
        Placeable(VillageWorks.StatueItem, "Golden Statue", 0, new PlaceInfo(true, 40), "Somebody the village owes a good deal.");
        Placeable("wyns_sword", "Wyn's Sword", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "Notched to bits, and home at last. From Ysolde. Hangs on a wall.");
        Placeable("first_lens", "Ilse's First Lens", 0, new PlaceInfo(false, 60, PlaceWhere.Wall), "The first one she ever ground, with her thumbprint in it. It keeps a little of whatever light it's shown. Hangs on a wall.");
        Placeable("half_a_tune", "Half a Tune", 0, new PlaceInfo(false, 0, PlaceWhere.Wall), "Nine bars in Vesna's grandmother's hand, and the rest in Vesna's. Hangs on a wall.");

        // Decorations.
        Decor("stone_wall", "Stone Wall", 4, Wall(), "Grey stone. Joins up into walls monsters can't get past.");
        Decor("brick_wall", "Brick Wall", 6, Wall(), "Fired red brick. Joins up into walls monsters can't get past.");
        Decor("timber_wall", "Timber Wall", 4, Wall(), "Planks on a frame. Joins up into walls monsters can't get past.");
        Decor("hedge", "Hedge", 3, Wall(), "A clipped hedge. Joins up with its neighbours; snowy in winter.");
        Decor("cobble_floor", "Cobblestones", 1, Floor(), "A path or a yard of stones. Joins up; walk right over it.");
        Decor("brick_floor", "Brick Paving", 2, Floor(), "Red brick paving. Joins up; walk right over it.");
        Decor("plank_floor", "Plank Floor", 1, Floor(), "Boards for a deck or a porch. Joins up; walk right over it.");
        Decor("stone_pillar", "Stone Pillar", 12, new PlaceInfo(true), "A carved column for gateways and porches.");
        Decor("owl_statue", "Owl Statue", 50, new PlaceInfo(true), "A stone owl keeps watch over the farm.");
        Decor("fountain", "Fountain", 80, new PlaceInfo(true, 0, PlaceWhere.Outdoors), "Splashes away all day long.");
        Decor("planter", "Flower Planter", 15, new PlaceInfo(true) { Low = true }, "A box of flowers that change with the seasons.");
        Decor("barrel", "Barrel", 10, new PlaceInfo(true) { Low = true }, "Oak staves and iron hoops.");
        Decor("crate", "Crate", 6, new PlaceInfo(true) { Low = true }, "A sturdy wooden crate.");
        Decor("garden_bench", "Garden Bench", 14, new PlaceInfo(true) { Low = true }, "A seat for watching the sunset.");
        Decor("banner", "Banner", 12, new PlaceInfo(true), "A red banner with a golden sun. Flutters in the breeze.");
        Decor("bone_lantern", "Bone Lantern", 30, new PlaceInfo(true, 70), "Bones round a cold green flame. Monsters keep out of its light.");
        Decor("shadow_lamp", "Shadow Lamp", 60, new PlaceInfo(true, 80), "A dark orb that glows violet. Monsters keep out of its light.");

        AddWitchcraft();
        AddHeirlooms();
        Summons.AddItems(Add);
        ShopRooms.AddItems(Add);
        ShopGrowth.AddItems(Add);
        Minstrel.Register(Add);
        Furnishings.AddItems(Add);
        foreach (var b in Steeds.Bardings) Resource(b.Id, b.Name, b.Price / 4, b.About);

        foreach (var c in ClothingDb.All)
            Add(new ItemDef(c.Id, c.Name, ItemKind.Clothing, c.Earned ? 0 : Math.Max(5, c.Price / 3), c.Price, ToolType.None, null, 0, c.Description));

        Add(new ItemDef("chick", "Chick", ItemKind.Animal, 0, 400, ToolType.None, null, 0, "Lays an egg every day. Needs a coop."));
        Add(new ItemDef("lamb", "Lamb", ItemKind.Animal, 0, 900, ToolType.None, null, 0, "Grows wool. Needs a barn."));
        Add(new ItemDef("calf", "Calf", ItemKind.Animal, 0, 1200, ToolType.None, null, 0, "Gives milk every day. Needs a barn."));
    }

    /// <summary>What a tool or weapon fetches, by how good it is: old ones for pennies, gold ones for a good sum.</summary>
    static int ToolPrice(int tier, int extra = 0) => tier switch { 0 => 12, 1 => 60, 2 => 160, 3 => 380, 4 => 900, _ => 1600 } + extra;

    static void Tool(string id, string name, ToolType tool, int tier, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Tool, ToolPrice(tier), 0, tool, null, 0, desc) { Tier = tier });

    static void Staff(string id, string name, SpellDef spell, int tier, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Weapon, ToolPrice(tier, 90), 0, ToolType.Staff, null, 0, desc) { Tier = tier, Damage = spell.Damage, Spell = spell.Id });

    static void Weapon(string id, string name, int tier, int damage, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Weapon, ToolPrice(tier, damage * 10), 0, ToolType.Sword, null, 0, desc) { Tier = tier, Damage = damage });

    static void Resource(string id, string name, int sell, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Resource, sell, 0, ToolType.None, null, 0, desc));

    static void Meat(string id, string name, int sell, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Meat, sell, 0, ToolType.None, null, 0, desc));

    static void Forage(string id, string name, int sell, int energy, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Forage, sell, 0, ToolType.None, null, energy, desc));

    static void Food(string id, string name, int sell, int buy, int energy, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Food, sell, buy, ToolType.None, null, energy,
            $"{desc} Restores {energy} energy and {ItemDef.HeartsFor(energy)} heart{(ItemDef.HeartsFor(energy) == 1 ? "" : "s")}."));

    static void Placeable(string id, string name, int sell, PlaceInfo place, string desc) =>
        Add(new ItemDef(id, name, ItemKind.Placeable, sell, 0, ToolType.None, null, 0, desc) { Place = place });

    static void Decor(string id, string name, int sell, PlaceInfo place, string desc) =>
        Placeable(id, name, sell, place with { Decor = true }, desc);

    /// <summary>The witch's wares: enchanted tools, potions, the cauldron and magic things to put about.</summary>
    static void AddWitchcraft()
    {
        void Enchanted(string id, string name, ToolType tool, int tier, Enchant how, int buy, string desc) =>
            Add(new ItemDef(id, name, ItemKind.Tool, buy / 6, buy, tool, null, 0, desc) { Tier = tier, Enchant = how });
        Enchanted("moon_hoe", "Moonsilver Hoe", ToolType.Hoe, 3, Enchant.Dew, 4200, "Silver as the moon. It never tires you, and what it tills is wet with dew already.");
        Enchanted("rain_can", "Rain Can", ToolType.WateringCan, 3, Enchant.Rain, 4800, "A little storm lives inside. Waters a square of nine patches and never runs dry.");
        Enchanted("thunder_axe", "Thunder Axe", ToolType.Axe, 5, Enchant.OneBlow, 5000, "Crackles when you lift it. Fells any tree, stump or log in one blow.");
        Enchanted("star_pick", "Star Pickaxe", ToolType.Pickaxe, 5, Enchant.OneBlow, 5400, "Forged from a fallen star. Breaks any rock or ore in one blow, and now and then turns up a gem.");
        Enchanted("wind_scythe", "Wind Scythe", ToolType.Scythe, 5, Enchant.Gale, 3600, "One sweep and the wind does the rest: cuts everything three paces round.");

        void Potion(string id, string name, int buy, string desc)
        {
            var p = Witchcraft.Potion(id)!;
            Add(new ItemDef(id, name, ItemKind.Food, buy / 4, buy, ToolType.None, null, 0, $"{desc} {p.Effect}"));
        }
        Potion("swift_draught", "Swiftness Draught", 240, "Fizzes like a mountain stream.");
        Potion("owl_tonic", "Owl-sight Tonic", 220, "Tastes of moss and midnight.");
        Potion("leap_potion", "Leaping Potion", 260, "Bubbles that float up out of the bottle.");
        Potion("luck_brew", "Lucky Brew", 320, "Golden, with a clover leaf floating in it.");
        Potion("giant_brew", "Giant's Brew", 300, "Thick, brown and frankly awful.");
        Potion("growth_elixir", "Growth Elixir", 400, "Green as a spring shoot.");
        Potion("rain_bottle", "Rain in a Bottle", 280, "Small, grey and grumbling, with a cork in it.");
        Potion("heal_draught", "Healing Draught", 250, "Warm and red, like a hearth.");

        Add(new ItemDef(Witchcraft.Cauldron, "Witch's Cauldron", ItemKind.Placeable, 120, 600, ToolType.None, null, 0,
            "An iron pot on three legs, bubbling green. Brew potions at it from what you forage and grow.")
            { Place = new PlaceInfo(true, 50) });

        void Magic(string id, string name, int buy, PlaceInfo place, string desc) =>
            Add(new ItemDef(id, name, ItemKind.Placeable, Math.Max(4, buy / 5), buy, ToolType.None, null, 0, desc) { Place = place with { Decor = true } });
        Magic("glow_mushrooms", "Glowing Mushrooms", 160, new PlaceInfo(false, 45) { Low = true }, "A clump of blue toadstools that glow softly after dark.");
        Magic("crystal_cluster", "Crystal Cluster", 280, new PlaceInfo(true, 70), "Violet crystals grown out of a stone, humming with light.");
        Magic("rune_stone", "Rune Stone", 240, new PlaceInfo(true, 55), "An old standing stone. Its runes glow green at night.");
        Magic("moon_jar", "Moon Jar", 200, new PlaceInfo(true, 60) { Low = true }, "A glass jar with a piece of moonlight caught inside.");
        Magic("star_lantern", "Star Lantern", 320, new PlaceInfo(true, 100), "A star hung from a crooked post. Monsters keep out of its light.");
        Magic("floating_candles", "Floating Candles", 260, new PlaceInfo(false, 85, PlaceWhere.Indoors), "Three candles that bob in the air all on their own.");
        Magic("crystal_ball", "Crystal Ball", 360, new PlaceInfo(true, 40), "Mist swirls inside it. Look into it with E, and it shows you tomorrow's weather.");
        Magic("spell_lectern", "Spellbook Lectern", 300, new PlaceInfo(true), "A heavy book of spells on a carved stand. Its pages turn by themselves.");
        Magic("owl_perch", "Owl Perch", 340, new PlaceInfo(true), "A wise old owl on a branch. It blinks at you.");
        Magic("toadstool_ring", "Toadstool Ring", 120, new PlaceInfo(false) { Flat = true }, "A fairy ring of red toadstools. Don't step inside after dark.");
        Magic("enchanted_rose", "Enchanted Rose", 380, new PlaceInfo(true, 35) { Low = true }, "A red rose under a glass dome. It never wilts.");
        Magic("witch_broom", "Witch's Broom", 220, new PlaceInfo(true), "Leans against nothing at all, and doesn't fall over.");
        Magic("moonstone_wall", "Moonstone Wall", 30, new PlaceInfo(true, 0, PlaceWhere.Outdoors) { Joins = true }, "Pale blue stone flecked with silver. Joins up into walls monsters can't get past.");
        Magic("rune_floor", "Rune Floor", 20, new PlaceInfo(false) { Flat = true, Joins = true }, "Dark slate tiles carved with faintly glowing runes.");
    }

    /// <summary>What there's only one of (see <see cref="Heirlooms"/>), and what grows on two of them.</summary>
    static void AddHeirlooms()
    {
        void Carried(string id, string name, string desc) => Add(new ItemDef(id, name, ItemKind.Heirloom, 0, 0, ToolType.None, null, 0, desc));
        void Stands(string id, string name, PlaceInfo place, string desc) =>
            Add(new ItemDef(id, name, ItemKind.Placeable, 0, 0, ToolType.None, null, 0, desc) { Place = place });

        Stands(Heirlooms.Crate, "A Crate of Your Own", new PlaceInfo(true, 0, PlaceWhere.Outdoors) { Low = true },
            "Dovetailed, with Maren's hinges. What you drop in is sold overnight, just as if you'd handed it to Tobiah.");
        Stands(Heirlooms.Turnip, "Golden Turnip Seed", new PlaceInfo(false, 0, PlaceWhere.Outdoors) { Low = true },
            $"Grows anywhere you can stand, any time of year. A golden turnip every {Heirlooms.TurnipNights} nights, for as long as you water it.");
        Stands(Heirlooms.Everbloom, "Everbloom", new PlaceInfo(true, 55, PlaceWhere.Outdoors) { Low = true },
            $"It's every colour, one after the other. Within {Heirlooms.BloomReach} paces of it everything grows, in any season, and there's dew on it every morning.");
        Stands(Heirlooms.Bean, "The Last Bean", new PlaceInfo(true, 0, PlaceWhere.Outdoors),
            $"Put it somewhere with a lot of sky, and stand back. Once it's past the roof there are golden beans every {Heirlooms.BeanNights} nights.");
        Add(new ItemDef(Heirlooms.GoldenTurnip, "Golden Turnip", ItemKind.Crop, 2600, 0, ToolType.None, null, 0, "Gold all the way through. Tobiah looked for one for forty years."));
        Add(new ItemDef(Heirlooms.GoldenBean, "Golden Bean", ItemKind.Crop, 420, 0, ToolType.None, null, 0, "Warm, and a little bit pleased with itself. Sell it, or bake it."));
        Food("golden_beans", "Golden Baked Beans", 1250, 0, 200, "Two golden beans and a jar of honey, baked until they shine.");

        Carried(Heirlooms.Gloves, "Her Gloves", "Marigold's grandmother's. While they're in your bag, reach out for one ripe crop and the eight round it come too.");
        Carried(Heirlooms.Satchel, "The Sowing Bag", "Bruno's mother's. While it's in your bag you sow nine at a go, three by three.");
        Carried(Heirlooms.Oven, "The Little Oven", "It's got little feet. While you've got it with you, you can cook wherever you are, and there's something fresh in it every morning.");
        Add(new ItemDef(Heirlooms.Loaf, "The Endless Loaf", ItemKind.Food, 0, 0, ToolType.None, null, 140,
            $"Old Bertha's best. A slice a day: 140 energy and {ItemDef.HeartsFor(140)} hearts, and in the morning it's whole again."));
        Add(new ItemDef(Heirlooms.Hammer, "The Masterhammer", ItemKind.Tool, 0, 0, ToolType.Pickaxe, null, 0,
            "The old smiths' own. One blow, and the rocks and ores all round what you hit go too.") { Tier = 4, Enchant = Enchant.Ring });
        Carried(Heirlooms.Stone, "The Smallest Waystone", "The first keeper kept it in her pocket. Use it, think of one of your waystones, and you're there, from wherever you are.");
        Add(new ItemDef(Heirlooms.Bow, "Grandfather's Bow", ItemKind.Weapon, 0, 0, ToolType.Staff, null, 0,
            "You look, you breathe out, you let go. It shoots a long way, and it doesn't want anything from you.") { Tier = 4, Damage = Spells.Arrow.Damage, Spell = Spells.Arrow.Id });
        Carried(Heirlooms.Whistle, "The Badger Whistle", "Blow it, and a small badger comes. He walks along behind you outdoors, and when he smells something good, he digs. Blow it again to send him home.");
        Carried(Heirlooms.Shield, "Wyn's Shield", $"Dorran left the dent in. While it's in your bag it takes a blow for you, and then it wants {(int)Heirlooms.ShieldSeconds} seconds to get its breath back.");
        Add(new ItemDef(Heirlooms.Dawn, "Dawnbreaker", ItemKind.Weapon, 0, 0, ToolType.Sword, null, 0,
            "It shines as if somebody had left a door open. Every swing sends a bit of the morning through a whole row of them.") { Tier = 5, Damage = 20 });
        Carried(Heirlooms.Moon, "The Little Moon", "It floats along by your shoulder and gives a good light, and outdoors the ones with teeth won't come into it. Use it to send it to bed, or to wake it.");
        Carried(Heirlooms.Broom, "The Broom", "It read your references, and it said yes. Use it outdoors to get on: over water, over fences, over the marsh. Use it again to get off.");

        Stands(Heirlooms.Lighthouse, "The Small Lighthouse", new PlaceInfo(true, 60, PlaceWhere.Outdoors),
            "Ninety-one stones, and a gold ball on top that isn't for anything. It lights itself, it goes round, and everything with teeth stays a long way off.");
        Carried(Heirlooms.Bells, "Eleven Bells", $"One for every village. Shake it, and whatever's come to eat you has to dance for {(int)Heirlooms.BellsDance} seconds. Then it wants {(int)Heirlooms.BellsRest} to get its breath back.");
        Carried(Heirlooms.Fiddle, "The Second Fiddle", "Three-quarter size, with teeth marks. The first tune of the day fills you right up, and puts you in high spirits: quicker on your feet, quicker to learn and easy to like for twelve hours.");
    }

    static PlaceInfo Wall() => new(true, 0, PlaceWhere.Outdoors) { Joins = true };
    static PlaceInfo Floor() => new(false) { Flat = true, Joins = true };

    static void Add(ItemDef def) => Items.Add(def.Id, def);
}
