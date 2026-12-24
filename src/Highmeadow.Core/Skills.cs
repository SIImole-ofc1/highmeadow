namespace Highmeadow.Core;

/// <summary>
/// What a perk improves, by how much its <see cref="Perk.Amount"/> says. Perks with the same boost add
/// up; <see cref="GameState.Bonus"/> gives the total for the perks learned.
/// </summary>
public enum Boost
{
    None,
    // Farming
    CropYield, CropGrowth, SeedSaver, WaterCan, FarmXp,
    // Crafting
    CraftExtra, CraftSave, SmeltExtra, ToolPower,
    // Gathering
    WoodYield, StoneYield, OreYield, ForageYield,
    // Vitality
    MaxHealth, MaxEnergy, EnergySaver, HealthRegen, FoodBoost, MoveSpeed,
    // Magic
    MaxMana, ManaRegen, ManaSaver, SpellPower, MendPower,
    // Combat
    MeleeDamage, CritChance, BossDamage, ShieldBreak, Lifesteal,
    // Defence
    Armor, Dodge, RollRest, FireWard, ArrowWard,
    // Country
    FishBite, FishZone, FishDouble, AnimalProduce, AnimalLove,
    // Trade
    SellPrice, Discount, Friendship, GoldFind, LootLuck,
    // Explorer
    XpGain, NightSight, TreasureGold,
    // Adventure
    BagRows, SwimSpeed, PrizeBonus, JumpPower,
    // Only from the witch's magic clothing
    WaterWalk, Glide, SpinPower, SpinRecharge,
    // Only from Brannock's boots
    SoftStep,
}

/// <summary>One step on the level-up tree, bought with a skill point.</summary>
/// <param name="Branch">Which page of the tree it's on (see <see cref="Skills.Branches"/>).</param>
/// <param name="Tier">Its row: a perk needs the one above it on its path first.</param>
/// <param name="Icon">The item whose picture stands for it.</param>
/// <param name="Path">Which of the branch's four paths (columns) it's on.</param>
/// <param name="Boost">What it improves; None for the perks with a special effect of their own.</param>
public sealed record Perk(string Id, string Name, int Branch, int Tier, string Icon, string Description,
    int Path = 0, Boost Boost = Boost.None, float Amount = 0)
{
    /// <summary>The last perk on its path: a bigger step than the ones before it.</summary>
    public bool Capstone => Tier == Skills.Tiers - 1;
}

/// <summary>
/// Experience and levels. Farm work, gathering, fishing, crafting and fighting earn XP; each level
/// gives a skill point (two every fifth level) to spend on the level-up tree: ten branches, each
/// with four paths of five perks, every perk needing the one above it.
/// </summary>
public static class Skills
{
    public const int Paths = 4, Tiers = 5;

    public static readonly string[] Branches =
        { "Farming", "Crafting", "Gathering", "Vitality", "Magic", "Combat", "Defence", "Country", "Trade", "Explorer", "Adventure" };

    /// <summary>The picture on each branch's tab.</summary>
    public static readonly string[] BranchIcons =
        { "watering_can", "workbench", "axe", "hot_cocoa", "fire_staff", "iron_sword", "horned_helm", "fishing_rod", "gold_bar", "waystone", "chest" };

    /// <summary>The name over each path, branch by branch.</summary>
    public static readonly string[][] PathNames =
    {
        new[] { "Watering", "Soil", "Harvest", "Seeds" },
        new[] { "Plans", "Workshop", "Furnace", "Tools" },
        new[] { "Woods", "Stone", "Ore", "Forage" },
        new[] { "Hearts", "Energy", "Recovery", "Speed" },
        new[] { "Mana", "Flow", "Power", "Grace" },
        new[] { "Blade", "Precision", "Slayer", "Warrior" },
        new[] { "Armour", "Evasion", "Rolling", "Wards" },
        new[] { "Angling", "Reeling", "Herding", "Outdoors" },
        new[] { "Selling", "Bargains", "Friends", "Fortune" },
        new[] { "Scholar", "Torchlight", "Treasure", "Wayfarer" },
        new[] { "Pockets", "Swimming", "Prizes", "Leaping" },
    };

    // One perk on a path: its tier is its place in the list.
    sealed record Step(string Id, string Name, string Icon, Boost Boost, float Amount, string? Desc = null);

    static Step S(string id, string name, string icon, Boost boost, float amount) => new(id, name, icon, boost, amount);

    // The perks that came before the big tree, kept under their old ids so saves keep them.
    static Step Old(string id, string name, string icon, string desc) => new(id, name, icon, Boost.None, 0, desc);

    static readonly Step[][][] Tree =
    {
        // ───────────── Farming ─────────────
        new[]
        {
            new[]
            {
                Old("swift_can", "Swift Can", "watering_can", "Watering is twice as quick and takes no energy."),
                Old("deep_can", "Deep Can", "copper_can", "The watering can holds twice as much water."),
                Old("wide_can", "Wide Can", "iron_can", "The watering can waters the soil either side too."),
                S("rain_cask", "Rain Cask", "rain_barrel", Boost.WaterCan, 20),
                S("morning_dew", "Morning Dew", "sprinkler", Boost.CropGrowth, 0.10f),
            },
            new[]
            {
                S("loam", "Loam", "hoe", Boost.CropGrowth, 0.04f),
                Old("rich_soil", "Rich Soil", "radish", "Watered crops sometimes grow two steps in a night."),
                S("compost", "Compost", "copper_hoe", Boost.CropGrowth, 0.05f),
                S("worm_farm", "Worm Farm", "iron_hoe", Boost.CropGrowth, 0.06f),
                S("verdant_touch", "Verdant Touch", "sunflower", Boost.CropGrowth, 0.10f),
            },
            new[]
            {
                S("full_basket", "Full Basket", "potato", Boost.CropYield, 0.05f),
                Old("big_harvest", "Big Harvest", "pumpkin", "Harvests sometimes give one more crop."),
                S("bumper_crop", "Bumper Crop", "tomato", Boost.CropYield, 0.08f),
                S("plenty", "Plenty", "wheat", Boost.CropYield, 0.08f),
                S("cornucopia", "Cornucopia", "strawberry", Boost.CropYield, 0.15f),
            },
            new[]
            {
                S("seed_saver", "Seed Saver", "carrot_seeds", Boost.SeedSaver, 0.08f),
                S("sower", "Sower", "scythe", Boost.FarmXp, 0.20f),
                S("seed_keeper", "Seed Keeper", "beet_seeds", Boost.SeedSaver, 0.10f),
                S("almanac", "Almanac", "bookshelf", Boost.FarmXp, 0.30f),
                S("heirloom_seeds", "Heirloom Seeds", "pumpkin_seeds", Boost.SeedSaver, 0.15f),
            },
        },
        // ───────────── Crafting ─────────────
        new[]
        {
            new[]
            {
                Old("garden_plans", "Garden Plans", "scarecrow", "The workbench makes a scarecrow and a rain barrel, which fills the watering can."),
                Old("cottage_plans", "Cottage Plans", "rocking_chair", "The workbench makes a rocking chair and a cuckoo clock."),
                Old("keeper_plans", "Keeper's Plans", "bee_house", "The workbench makes a bee house, which makes honey every few days."),
                S("tinker", "Tinker", "cuckoo_clock", Boost.CraftExtra, 0.06f),
                S("master_plans", "Master Plans", "painting", Boost.CraftExtra, 0.12f),
            },
            new[]
            {
                S("nimble_fingers", "Nimble Fingers", "table", Boost.CraftExtra, 0.04f),
                S("thrifty", "Thrifty", "chest", Boost.CraftSave, 0.04f),
                S("steady_hands", "Steady Hands", "chair", Boost.CraftExtra, 0.06f),
                S("waste_not", "Waste Not", "rug", Boost.CraftSave, 0.06f),
                S("artisan", "Artisan", "floor_lamp", Boost.CraftExtra, 0.10f),
            },
            new[]
            {
                S("bellows", "Bellows", "furnace", Boost.SmeltExtra, 0.08f),
                S("hot_coals", "Hot Coals", "coal", Boost.SmeltExtra, 0.08f),
                S("flux", "Flux", "copper_bar", Boost.SmeltExtra, 0.10f),
                S("crucible", "Crucible", "iron_bar", Boost.SmeltExtra, 0.10f),
                S("forge_master", "Forge Master", "gold_bar", Boost.SmeltExtra, 0.15f),
            },
            new[]
            {
                S("whetstone", "Whetstone", "stone", Boost.ToolPower, 0.08f),
                S("balanced_grip", "Balanced Grip", "copper_axe", Boost.ToolPower, 0.10f),
                S("tempered_head", "Tempered Head", "copper_pickaxe", Boost.ToolPower, 0.12f),
                S("true_swing", "True Swing", "iron_axe", Boost.ToolPower, 0.15f),
                S("mighty_blows", "Mighty Blows", "gold_pickaxe", Boost.ToolPower, 0.20f),
            },
        },
        // ───────────── Gathering ─────────────
        new[]
        {
            new[]
            {
                Old("woodcutter", "Woodcutter", "axe", "Trees and stumps give more wood, and fall in fewer chops."),
                S("timber", "Timber", "wood", Boost.WoodYield, 0.10f),
                S("feller", "Feller", "copper_axe", Boost.WoodYield, 0.12f),
                S("heartwood", "Heartwood", "iron_axe", Boost.WoodYield, 0.15f),
                S("forest_friend", "Forest Friend", "gold_axe", Boost.WoodYield, 0.25f),
            },
            new[]
            {
                Old("miner", "Miner", "pickaxe", "Rocks give more stone, and ore veins sometimes give more ore."),
                S("quarry", "Quarry", "stone", Boost.StoneYield, 0.15f),
                S("stonecutter", "Stonecutter", "copper_pickaxe", Boost.StoneYield, 0.15f),
                S("rockbreaker", "Rockbreaker", "iron_pickaxe", Boost.StoneYield, 0.20f),
                S("mountain_heart", "Mountain Heart", "gold_pickaxe", Boost.StoneYield, 0.30f),
            },
            new[]
            {
                S("ore_sense", "Ore Sense", "copper_ore", Boost.OreYield, 0.08f),
                S("vein_finder", "Vein Finder", "iron_ore", Boost.OreYield, 0.10f),
                S("deep_seams", "Deep Seams", "coal", Boost.OreYield, 0.10f),
                S("motherlode", "Motherlode", "gold_ore", Boost.OreYield, 0.12f),
                S("gold_fever", "Gold Fever", "crystal", Boost.OreYield, 0.20f),
            },
            new[]
            {
                Old("keen_eye", "Keen Eye", "wild_berries", "Forage and wild berries sometimes come in twos."),
                S("berry_picker", "Berry Picker", "berry_tart", Boost.ForageYield, 0.08f),
                S("mushroom_lore", "Mushroom Lore", "chanterelle", Boost.ForageYield, 0.10f),
                S("wild_harvest", "Wild Harvest", "morel", Boost.ForageYield, 0.12f),
                S("natures_bounty", "Nature's Bounty", "wild_leek", Boost.ForageYield, 0.20f),
            },
        },
        // ───────────── Vitality ─────────────
        new[]
        {
            new[]
            {
                Old("tough", "Tough", "bone", "One more heart."),
                S("sturdy", "Sturdy", "porridge", Boost.MaxHealth, 5),
                S("hardy", "Hardy", "veggie_stew", Boost.MaxHealth, 10),
                S("stout_heart", "Stout Heart", "fisher_pie", Boost.MaxHealth, 10),
                S("lionheart", "Lionheart", "honey_cake", Boost.MaxHealth, 20),
            },
            new[]
            {
                Old("stamina", "Stamina", "hot_cocoa", "20 more energy."),
                S("second_wind", "Second Wind", "trail_mix", Boost.MaxEnergy, 15),
                S("early_riser", "Early Riser", "cuckoo_clock", Boost.EnergySaver, 0.06f),
                S("tireless", "Tireless", "pancakes", Boost.MaxEnergy, 25),
                S("workhorse", "Workhorse", "dumplings", Boost.EnergySaver, 0.12f),
            },
            new[]
            {
                S("mending_rest", "Mending Rest", "bed", Boost.HealthRegen, 1),
                S("herbal_lore", "Herbal Lore", "mint", Boost.FoodBoost, 0.15f),
                S("quick_healer", "Quick Healer", "mushroom_soup", Boost.HealthRegen, 2),
                S("hearty_eater", "Hearty Eater", "bread", Boost.FoodBoost, 0.20f),
                S("troll_blood", "Troll Blood", "tomato_soup", Boost.HealthRegen, 4),
            },
            new[]
            {
                Old("fleet_foot", "Fleet Foot", "feather_cap", "Walk and run a little faster."),
                S("light_step", "Light Step", "boots_tan", Boost.MoveSpeed, 0.02f),
                S("long_stride", "Long Stride", "boots_brown", Boost.MoveSpeed, 0.03f),
                S("swift", "Swift", "boots_green", Boost.MoveSpeed, 0.03f),
                S("wind_runner", "Wind Runner", "boots_red", Boost.MoveSpeed, 0.05f),
            },
        },
        // ───────────── Magic ─────────────
        new[]
        {
            new[]
            {
                Old("deep_well", "Deep Well", "mana_tonic", "40 more mana."),
                S("wellspring", "Wellspring", "spark_wand", Boost.MaxMana, 15),
                S("deep_pool", "Deep Pool", "frost_staff", Boost.MaxMana, 20),
                S("moonwell", "Moonwell", "moonfish", Boost.MaxMana, 25),
                S("archmages_well", "Archmage's Well", "wizard_hat", Boost.MaxMana, 40),
            },
            new[]
            {
                Old("quick_mind", "Quick Mind", "spark_wand", "Mana fills back up twice as fast."),
                S("focus", "Focus", "silver_circlet", Boost.ManaRegen, 0.15f),
                S("meditation", "Meditation", "rocking_chair", Boost.ManaRegen, 0.20f),
                S("ley_lines", "Ley Lines", "waystone", Boost.ManaRegen, 0.25f),
                S("eternal_spring", "Eternal Spring", "crystal", Boost.ManaRegen, 0.40f),
            },
            new[]
            {
                Old("spellcraft", "Spellcraft", "fire_staff", "Spells hit 2 harder, and mending gives a heart more."),
                S("arcane_edge", "Arcane Edge", "spark_wand", Boost.SpellPower, 1),
                S("spell_weaver", "Spell Weaver", "frost_staff", Boost.SpellPower, 1),
                S("storm_caller", "Storm Caller", "fire_staff", Boost.SpellPower, 2),
                S("archmage", "Archmage", "robe_night", Boost.SpellPower, 3),
            },
            new[]
            {
                Old("frugal_casting", "Frugal Casting", "frost_staff", "Spells cost a third less mana."),
                S("healing_hands", "Healing Hands", "mending_staff", Boost.MendPower, 5),
                S("thrifty_spells", "Thrifty Spells", "mana_tonic", Boost.ManaSaver, 0.08f),
                S("gentle_light", "Gentle Light", "bloom_staff", Boost.MendPower, 10),
                S("effortless_magic", "Effortless Magic", "hood_shadow", Boost.ManaSaver, 0.12f),
            },
        },
        // ───────────── Combat ─────────────
        new[]
        {
            new[]
            {
                Old("swordplay", "Swordplay", "wooden_sword", "Every sword hits a little harder."),
                S("keen_blade", "Keen Blade", "copper_sword", Boost.MeleeDamage, 1),
                S("heavy_swing", "Heavy Swing", "iron_sword", Boost.MeleeDamage, 1),
                S("blade_dancer", "Blade Dancer", "gold_sword", Boost.MeleeDamage, 1),
                S("swordmaster", "Swordmaster", "crystal_sword", Boost.MeleeDamage, 2),
            },
            new[]
            {
                S("sharp_eye", "Sharp Eye", "copper_sword", Boost.CritChance, 0.05f),
                S("weak_spot", "Weak Spot", "bone", Boost.CritChance, 0.05f),
                S("precision", "Precision", "iron_sword", Boost.CritChance, 0.06f),
                S("deadly_aim", "Deadly Aim", "gold_sword", Boost.CritChance, 0.07f),
                S("executioner", "Executioner", "crystal_sword", Boost.CritChance, 0.10f),
            },
            new[]
            {
                S("giant_slayer", "Giant Slayer", "stone", Boost.BossDamage, 0.10f),
                S("hunter", "Hunter", "bone", Boost.BossDamage, 0.10f),
                S("brute_bane", "Brute Bane", "coal", Boost.BossDamage, 0.15f),
                S("golem_bane", "Golem Bane", "crystal", Boost.BossDamage, 0.15f),
                S("titan_slayer", "Titan Slayer", "horned_helm", Boost.BossDamage, 0.25f),
            },
            new[]
            {
                S("shield_splitter", "Shield Splitter", "wood", Boost.ShieldBreak, 0.15f),
                S("second_breath", "Second Breath", "hot_cocoa", Boost.Lifesteal, 2),
                S("shield_breaker", "Shield Breaker", "iron_axe", Boost.ShieldBreak, 0.20f),
                S("battle_spirit", "Battle Spirit", "sweet_bun", Boost.Lifesteal, 3),
                S("unstoppable", "Unstoppable", "gold_axe", Boost.ShieldBreak, 0.30f),
            },
        },
        // ───────────── Defence ─────────────
        new[]
        {
            new[]
            {
                S("thick_skin", "Thick Skin", "vest_brown", Boost.Armor, 0.04f),
                S("padded_coat", "Padded Coat", "sweater_nordic", Boost.Armor, 0.04f),
                S("guarded", "Guarded", "jerkin", Boost.Armor, 0.05f),
                S("stoneskin", "Stoneskin", "stone", Boost.Armor, 0.06f),
                S("ironclad", "Ironclad", "iron_bar", Boost.Armor, 0.10f),
            },
            new[]
            {
                S("nimble", "Nimble", "feather_cap", Boost.Dodge, 0.03f),
                S("quick_feet", "Quick Feet", "clogs", Boost.Dodge, 0.03f),
                S("sidestep", "Sidestep", "boots_black", Boost.Dodge, 0.04f),
                S("slippery", "Slippery", "cloak_forest", Boost.Dodge, 0.04f),
                S("shadow_step", "Shadow Step", "cloak_shadow", Boost.Dodge, 0.06f),
            },
            new[]
            {
                S("tumbler", "Tumbler", "boots_tan", Boost.RollRest, 0.10f),
                S("acrobat", "Acrobat", "cloak_red", Boost.RollRest, 0.10f),
                S("somersault", "Somersault", "cloak_ochre", Boost.RollRest, 0.10f),
                S("cartwheel", "Cartwheel", "cloak_plum", Boost.RollRest, 0.10f),
                S("whirlwind_roll", "Whirlwind Roll", "cloak_royal", Boost.RollRest, 0.15f),
            },
            new[]
            {
                S("fireproof", "Fireproof", "campfire", Boost.FireWard, 0.10f),
                S("arrow_ward", "Arrow Ward", "wood", Boost.ArrowWard, 0.10f),
                S("ember_skin", "Ember Skin", "brazier", Boost.FireWard, 0.15f),
                S("shield_arm", "Shield Arm", "fence", Boost.ArrowWard, 0.15f),
                S("bulwark", "Bulwark", "gate", Boost.Armor, 0.08f),
            },
        },
        // ───────────── Country ─────────────
        new[]
        {
            new[]
            {
                Old("quick_bite", "Quick Bite", "fishing_rod", "Fish bite twice as soon."),
                S("patient_angler", "Patient Angler", "perch", Boost.FishBite, 0.10f),
                S("lucky_lure", "Lucky Lure", "carp", Boost.FishBite, 0.10f),
                S("fish_whisperer", "Fish Whisperer", "trout", Boost.FishBite, 0.15f),
                S("legendary_angler", "Legendary Angler", "frostfin", Boost.FishBite, 0.20f),
            },
            new[]
            {
                S("steady_line", "Steady Line", "fishing_rod", Boost.FishZone, 0.08f),
                S("strong_wrist", "Strong Wrist", "pike", Boost.FishZone, 0.08f),
                S("double_hook", "Double Hook", "catfish", Boost.FishDouble, 0.10f),
                S("strong_line", "Strong Line", "alpine_char", Boost.FishZone, 0.10f),
                S("twin_catch", "Twin Catch", "grilled_fish", Boost.FishDouble, 0.20f),
            },
            new[]
            {
                S("gentle_hands", "Gentle Hands", "chick", Boost.AnimalLove, 0.20f),
                S("good_shepherd", "Good Shepherd", "wool", Boost.AnimalProduce, 0.10f),
                S("kind_keeper", "Kind Keeper", "lamb", Boost.AnimalLove, 0.25f),
                S("happy_barn", "Happy Barn", "milk", Boost.AnimalProduce, 0.15f),
                S("rancher", "Rancher", "egg", Boost.AnimalProduce, 0.25f),
            },
            new[]
            {
                S("fresh_air", "Fresh Air", "mint", Boost.EnergySaver, 0.04f),
                S("hiker", "Hiker", "alpine_hat", Boost.MaxEnergy, 10),
                S("trail_lore", "Trail Lore", "hazelnut", Boost.ForageYield, 0.06f),
                S("mountain_goat", "Mountain Goat", "goat_milk", Boost.MaxEnergy, 15),
                S("wild_spirit", "Wild Spirit", "edelweiss", Boost.EnergySaver, 0.08f),
            },
        },
        // ───────────── Trade ─────────────
        new[]
        {
            new[]
            {
                S("haggler", "Haggler", "potato", Boost.SellPrice, 0.03f),
                S("fair_trader", "Fair Trader", "honey", Boost.SellPrice, 0.03f),
                S("silver_tongue", "Silver Tongue", "strawberry_jam", Boost.SellPrice, 0.04f),
                S("merchant", "Merchant", "pumpkin_pie", Boost.SellPrice, 0.05f),
                S("golden_touch", "Golden Touch", "gold_bar", Boost.SellPrice, 0.08f),
            },
            new[]
            {
                S("bargain_hunter", "Bargain Hunter", "radish_seeds", Boost.Discount, 0.03f),
                S("regular", "Regular", "bread", Boost.Discount, 0.03f),
                S("good_customer", "Good Customer", "sweet_bun", Boost.Discount, 0.04f),
                S("wholesale", "Wholesale", "chest", Boost.Discount, 0.05f),
                S("friends_price", "Friend's Price", "honey_cake", Boost.Discount, 0.08f),
            },
            new[]
            {
                S("friendly", "Friendly", "cookies", Boost.Friendship, 1),
                S("good_neighbour", "Good Neighbour", "berry_tart", Boost.Friendship, 1),
                S("chatty", "Chatty", "sugar_candy", Boost.Friendship, 1),
                S("beloved", "Beloved", "flower_wreath", Boost.Friendship, 2),
                S("heart_of_the_valley", "Heart of the Valley", "strawberry_cake", Boost.Friendship, 3),
            },
            new[]
            {
                S("coin_finder", "Coin Finder", "copper_ore", Boost.GoldFind, 0.10f),
                S("lucky_charm", "Lucky Charm", "shadow_essence", Boost.LootLuck, 0.05f),
                S("treasure_nose", "Treasure Nose", "gold_ore", Boost.GoldFind, 0.15f),
                S("four_leaf_clover", "Four-Leaf Clover", "mint", Boost.LootLuck, 0.08f),
                S("midas", "Midas", "gold_bar", Boost.GoldFind, 0.25f),
            },
        },
        // ───────────── Explorer ─────────────
        new[]
        {
            new[]
            {
                S("curious", "Curious", "bookshelf", Boost.XpGain, 0.03f),
                S("studious", "Studious", "table", Boost.XpGain, 0.03f),
                S("well_read", "Well Read", "floor_lamp", Boost.XpGain, 0.04f),
                S("wise", "Wise", "wizard_hat", Boost.XpGain, 0.05f),
                S("sage", "Sage", "silver_circlet", Boost.XpGain, 0.08f),
            },
            new[]
            {
                S("bright_torch", "Bright Torch", "torch", Boost.NightSight, 0.10f),
                S("lantern_light", "Lantern Light", "lamp_post", Boost.NightSight, 0.10f),
                S("owl_eyes", "Owl Eyes", "hood_shadow", Boost.NightSight, 0.12f),
                S("cats_eyes", "Cat's Eyes", "moonfish", Boost.NightSight, 0.12f),
                S("beacon", "Beacon", "brazier", Boost.NightSight, 0.20f),
            },
            new[]
            {
                S("coin_hunter", "Coin Hunter", "copper_bar", Boost.TreasureGold, 0.15f),
                S("ruin_delver", "Ruin Delver", "bone", Boost.TreasureGold, 0.15f),
                S("old_coins", "Old Coins", "iron_bar", Boost.TreasureGold, 0.20f),
                S("hoarder", "Hoarder", "chest", Boost.TreasureGold, 0.20f),
                S("dragons_hoard", "Dragon's Hoard", "gold_bar", Boost.TreasureGold, 0.30f),
            },
            new[]
            {
                S("light_pack", "Light Pack", "trail_mix", Boost.EnergySaver, 0.03f),
                S("pathfinder", "Pathfinder", "boots_fur", Boost.MoveSpeed, 0.03f),
                S("endurance", "Endurance", "porridge", Boost.MaxEnergy, 10),
                S("rambler", "Rambler", "cloak_snow", Boost.MoveSpeed, 0.03f),
                S("wanderers_heart", "Wanderer's Heart", "alpine_hat_grey", Boost.MaxHealth, 10),
            },
        },
        // ───────────── Adventure ─────────────
        new[]
        {
            new[]
            {
                S("deep_pockets", "Deep Pockets", "wool", Boost.BagRows, 1),
                S("roomy_pack", "Roomy Pack", "chest", Boost.BagRows, 1),
                S("saddlebags", "Saddlebags", "iron_bar", Boost.BagRows, 1),
                S("packrat", "Packrat", "gold_bar", Boost.BagRows, 1),
                S("bottomless_bag", "Bottomless Bag", "diamond", Boost.BagRows, 2),
            },
            new[]
            {
                S("paddler", "Paddler", "catfish", Boost.SwimSpeed, 0.08f),
                S("strong_swimmer", "Strong Swimmer", "moonfish", Boost.SwimSpeed, 0.08f),
                S("otter", "Otter", "grilled_fish", Boost.SwimSpeed, 0.10f),
                S("lake_crosser", "Lake Crosser", "fish_soup", Boost.SwimSpeed, 0.10f),
                S("river_spirit", "River Spirit", "fishing_rod", Boost.SwimSpeed, 0.16f),
            },
            new[]
            {
                S("proud", "Proud", "silver_ring", Boost.PrizeBonus, 0.10f),
                S("trophy_case", "Trophy Case", "gold_ring", Boost.PrizeBonus, 0.10f),
                S("medallist", "Medallist", "amethyst_pendant", Boost.PrizeBonus, 0.15f),
                S("laurels", "Laurels", "ruby_amulet", Boost.PrizeBonus, 0.15f),
                S("hall_of_fame", "Hall of Fame", "diamond_ring", Boost.PrizeBonus, 0.30f),
            },
            new[]
            {
                S("spring_step", "Spring Step", "boots_green", Boost.JumpPower, 0.05f),
                Old("light_feet", "Double Jump", "feather_cap", "Press Space again in the air and jump once more, off nothing at all, over the treetops."),
                S("high_jumper", "High Jumper", "boots_red", Boost.JumpPower, 0.06f),
                S("grasshopper", "Grasshopper", "boots_black", Boost.JumpPower, 0.06f),
                S("sky_leaper", "Sky Leaper", "felt_boots", Boost.JumpPower, 0.10f),
            },
        },
    };

    public static readonly IReadOnlyList<Perk> All = Build();

    static readonly Dictionary<string, Perk> ById = All.ToDictionary(p => p.Id);

    static List<Perk> Build()
    {
        var list = new List<Perk>();
        for (int b = 0; b < Tree.Length; b++)
            for (int p = 0; p < Tree[b].Length; p++)
                for (int t = 0; t < Tree[b][p].Length; t++)
                {
                    var s = Tree[b][p][t];
                    list.Add(new Perk(s.Id, s.Name, b, t, s.Icon, s.Desc ?? Describe(s.Boost, s.Amount), p, s.Boost, s.Amount));
                }
        return list;
    }

    public static Perk? Get(string id) => ById.GetValueOrDefault(id);

    /// <summary>The perk at a branch, path and tier, if there is one.</summary>
    public static Perk? At(int branch, int path, int tier) =>
        branch >= 0 && branch < Tree.Length && path >= 0 && path < Paths && tier >= 0 && tier < Tiers
            ? ById[Tree[branch][path][tier].Id] : null;

    /// <summary>
    /// XP needed to go from this level to the next. The first ten come about one a day; after that each takes a good
    /// piece more than the last (about two days' work by the thirtieth), so that a level stays something to look forward to all through the first year; and from
    /// the fiftieth on it only grows gently, so the big tree keeps paying out.
    /// </summary>
    public static int XpToNext(int level) => level <= 10 ? 40 + level * 20 : level <= 50 ? 240 + (level - 10) * 45 : 2040 + (level - 50) * 15;

    /// <summary>Skill points for reaching a level: two every fifth level, otherwise one.</summary>
    public static int PointsFor(int level) => level > 0 && level % 5 == 0 ? 2 : 1;

    /// <summary>The perk above this one on its path, which must be learned first; null at the top.</summary>
    public static Perk? Before(Perk p) => At(p.Branch, p.Path, p.Tier - 1);

    static string Pct(float a) => $"{MathF.Round(a * 100):0}%";
    /// <summary>"A 5%", but "An 8%".</summary>
    static string Chance(float a) => (Pct(a)[0] == '8' || Pct(a) is "11%" or "18%" ? "An " : "A ") + Pct(a);

    /// <summary>What a boost does, said plainly.</summary>
    public static string Describe(Boost b, float a) => b switch
    {
        Boost.CropYield => $"Harvests have {Chance(a).ToLowerInvariant()} better chance of giving one more crop.",
        Boost.CropGrowth => $"Watered crops have {Chance(a).ToLowerInvariant()} better chance of growing two steps in a night.",
        Boost.SeedSaver => $"{Chance(a)} chance that planting doesn't use up the seed.",
        Boost.WaterCan => $"The watering can holds {a:0} more water.",
        Boost.FarmXp => $"{Pct(a)} more XP from planting and harvesting.",
        Boost.CraftExtra => $"{Chance(a)} chance that crafting makes one more.",
        Boost.CraftSave => $"{Chance(a)} chance that crafting uses none of the ingredients.",
        Boost.SmeltExtra => $"{Chance(a)} chance that the furnace makes one more.",
        Boost.ToolPower => $"{Chance(a)} chance that an axe or pickaxe blow counts twice.",
        Boost.WoodYield => $"{Chance(a)} chance of more wood from trees, stumps and logs.",
        Boost.StoneYield => $"{Chance(a)} chance of more stone from rocks and boulders.",
        Boost.OreYield => $"{Chance(a)} chance of one more ore from a vein.",
        Boost.ForageYield => $"Forage and wild berries come in twos {Pct(a)} more often.",
        Boost.MaxHealth => a >= GameState.HeartHp ? $"{GameState.HeartsText((int)a)} more." : "Half a heart more.",
        Boost.MaxEnergy => $"{a:0} more energy.",
        Boost.EnergySaver => $"Work takes {Pct(a)} less energy.",
        Boost.HealthRegen => $"Hearts mend by themselves: one every {(GameState.HeartHp / a):0.#} minutes.",
        Boost.FoodBoost => $"Food gives {Pct(a)} more energy and hearts.",
        Boost.MoveSpeed => $"Walk and run {Pct(a)} faster.",
        Boost.MaxMana => $"{a:0} more mana.",
        Boost.ManaRegen => $"Mana fills back up {Pct(a)} faster.",
        Boost.ManaSaver => $"Spells cost {Pct(a)} less mana.",
        Boost.SpellPower => $"Spells hit {a:0} harder.",
        Boost.MendPower => a >= GameState.HeartHp ? "Mending spells give one more heart." : "Mending spells give half a heart more.",
        Boost.MeleeDamage => $"Swords hit {a:0} harder.",
        Boost.CritChance => $"{Chance(a)} chance that a sword blow does double damage.",
        Boost.BossDamage => $"{Pct(a)} more damage to golems, brutes and champions.",
        Boost.ShieldBreak => $"{Chance(a)} chance to split a shield and hit in the same blow.",
        Boost.Lifesteal => $"Beating a monster mends {(a < 2.5f ? "a fifth" : "nearly a third")} of a heart.",
        Boost.Armor => $"Take {Pct(a)} less damage from every blow.",
        Boost.Dodge => $"{Chance(a)} chance to dodge a blow completely.",
        Boost.RollRest => $"Roll again {Pct(a)} sooner.",
        Boost.FireWard => $"Take {Pct(a)} less damage from fire and bombs.",
        Boost.ArrowWard => $"Take {Pct(a)} less damage from arrows and boulders.",
        Boost.FishBite => $"Fish bite {Pct(a)} sooner.",
        Boost.FishZone => $"The catch zone is {Pct(a)} bigger when reeling in.",
        Boost.FishDouble => $"{Chance(a)} chance to land two fish at once.",
        Boost.AnimalProduce => $"{Chance(a)} chance each animal makes one more each morning.",
        Boost.AnimalLove => $"{Chance(a)} chance that petting an animal gives an extra heart.",
        Boost.SellPrice => $"Everything sells for {Pct(a)} more.",
        Boost.Discount => $"Shops charge {Pct(a)} less.",
        Boost.Friendship => $"Friendships grow {a:0} more when you talk or trade.",
        Boost.GoldFind => $"Gnomes drop {Pct(a)} more gold, and other monsters have {Chance(a).ToLowerInvariant()} chance of coins.",
        Boost.LootLuck => $"{Chance(a)} chance that a monster drops twice the loot.",
        Boost.XpGain => $"{Pct(a)} more XP from everything.",
        Boost.NightSight => $"Your torch lights {Pct(a)} further.",
        Boost.TreasureGold => $"Old coins in ruins are worth {Pct(a)} more.",
        Boost.BagRows => $"{a * Inventory.HotbarSize:0} more slots in the backpack: {(a > 1 ? $"{a:0} more rows" : "another row")} (on the bag's next page once the first is full).",
        Boost.SwimSpeed => $"Swim {Pct(a)} faster.",
        Boost.PrizeBonus => $"Achievement prizes give {Pct(a)} more gold and XP.",
        Boost.JumpPower => $"Jump {Pct(a)} higher, and so a little further.",
        _ => "",
    };

    /// <summary>Which workbench recipes each set of plans unlocks.</summary>
    public static readonly IReadOnlyDictionary<string, string> PlansFor = new Dictionary<string, string>
    {
        ["scarecrow"] = "garden_plans",
        ["rain_barrel"] = "garden_plans",
        ["rocking_chair"] = "cottage_plans",
        ["cuckoo_clock"] = "cottage_plans",
        ["bee_house"] = "keeper_plans",
    };
}
