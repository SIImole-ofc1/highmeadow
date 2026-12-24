namespace Highmeadow.Core;

/// <summary>
/// One goal to reach in a world. Progress reads the world's state, so it always shows how far along
/// the farmer is; once reached it is kept, with the day it happened.
/// </summary>
public sealed record Achievement(string Id, string Name, string Description, string Icon, Func<GameState, (int Have, int Goal)> Progress)
{
    public bool Met(GameState s)
    {
        var (have, goal) = Progress(s);
        return have >= goal;
    }
}

/// <summary>
/// The achievements. Every world has the same list, and each world keeps its own progress,
/// so a fresh valley starts from nothing.
/// </summary>
/// <summary>What an achievement gives when it's reached: gold, experience, sometimes a thing or a skill point.</summary>
public readonly record struct Prize(int Gold, int Xp, string? Item, int Count, int Points)
{
    /// <summary>"300g, 60 XP, 3 iron bars and a skill point".</summary>
    public string Text
    {
        get
        {
            var parts = new List<string> { $"{Gold:N0}g" };
            if (Xp > 0) parts.Add($"{Xp} XP");
            if (Item != null && ItemDb.Exists(Item)) parts.Add(Count > 1 ? $"{Count} {ItemDb.Get(Item).Name.ToLowerInvariant()}s" : $"a {ItemDb.Get(Item).Name.ToLowerInvariant()}");
            if (Points > 0) parts.Add(Points > 1 ? $"{Points} skill points" : "a skill point");
            return parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1];
        }
    }
}

public static class Achievements
{
    // ───────────────────────── Prizes ─────────────────────────
    // Four sizes of prize, by how much an achievement asks. The big ones give a skill point too.

    static readonly HashSet<string> Epic = new()
    {
        "every_crop", "gem_hoard", "true_silver", "master_angler", "giantfeller", "kingslayer", "golem_gardener", "legend",
        "grandmaster", "five_years", "the_whole_album", "millionaire", "night_terror", "legendary_blade", "best_friends", "champion_hunter",
    };

    static readonly HashSet<string> Large = new()
    {
        "bumper", "woodsman", "rock_crusher", "diamond_rough", "deep_vein", "master_crafter", "valley_chef", "big_herd", "kindred",
        "pebbles_pal", "fortune", "nest_egg", "big_shipper", "estate", "crypt_delver", "castle_lord", "champion_bane",
        "monster_hunter", "thousand_spells", "big_game", "dungeon_crawler", "seasoned", "old_hand", "fashion_plate", "timber_baron",
        "mountain_mover", "fisher_king", "full_barn", "trade_empire", "jeweller", "diamond_edge", "slime_sweeper", "ruin_raider",
        "globetrotter", "well_travelled", "songbook", "twelve_horns", "social_butterfly", "master_tailor", "a_year", "all_ears",
    };

    static readonly HashSet<string> Small = new()
    {
        "first_sprout", "snow_day", "first_sale", "pocket_money", "a_gift", "night_owl", "take_a_seat", "hello_there", "home_cook",
    };

    /// <summary>How big an achievement's prize is: 0 small, 1 medium, 2 large, 3 the biggest.</summary>
    public static int PrizeTier(string id) => Epic.Contains(id) ? 3 : Large.Contains(id) ? 2 : Small.Contains(id) ? 0 : 1;

    /// <summary>
    /// The gift for reaching a level: some gold every time, gold bars every fifth level, and
    /// diamonds with a spare skill point every tenth.
    /// </summary>
    public static Prize GiftFor(int level)
    {
        int gold = 15 * level;
        if (level % 10 == 0) return new Prize(gold, 0, "diamond", Math.Min(level / 10, 5), 1);
        if (level % 5 == 0) return new Prize(gold, 0, "gold_bar", 3, 0);
        return new Prize(gold, 0, null, 0, 0);
    }

    /// <summary>The prize for an achievement, with the Prizes perks' bonus on the gold and XP.</summary>
    public static Prize PrizeFor(string id, float bonus = 0)
    {
        var p = PrizeTier(id) switch
        {
            3 => new Prize(1200, 300, "diamond", 1, 1),
            2 => new Prize(400, 150, "gold_bar", 2, 0),
            1 => new Prize(150, 60, "iron_bar", 3, 0),
            _ => new Prize(75, 25, null, 0, 0),
        };
        return p with { Gold = (int)MathF.Round(p.Gold * (1 + bonus)), Xp = (int)MathF.Round(p.Xp * (1 + bonus)) };
    }

    // Counter names, bumped from game events (and a few by the scene).
    public const string Planted = "planted", Harvested = "harvested", Foraged = "foraged", Watered = "watered";
    public const string Trees = "trees", Rocks = "rocks", Ore = "ore", Crafted = "crafted", Cooked = "cooked";
    public const string Built = "built", Snowmen = "snowmen", Shipped = "shipped", Talks = "talks", Sold = "sold";
    public const string Sat = "sat", Waved = "waved", Sprays = "sprays";
    /// <summary>Presents given, presents somebody loved, and heart scenes had with the home village's people.</summary>
    public const string Lights = "lights", Tunes = "tunes", Sweetheart = "sweetheart", TwoAtOnce = "two_at_once", Travels = "travels";
    /// <summary>Songs played to the end, instruments played, horns found and blown.</summary>
    public const string Songs = "songs", InstrumentsPlayed = "instruments", HornsFound = "horns_found", HornsBlown = "horns_blown";
    public const string Given = "given", LovedGifts = "loved_gifts", HeartScenes = "heart_scenes";
    /// <summary>Stories and answers heard: things talked about with somebody for the first time.</summary>
    public const string Heard = "heard";
    /// <summary>Quests handed in.</summary>
    public const string QuestsDone = "quests_done";
    /// <summary>Hidden places found out in the valley.</summary>
    public const string HiddenFound = "hidden_found";
    /// <summary>Shops gone into, one counter for each kind (the keeper's role on the end), and strokes given to their cats.</summary>
    public const string ShopVisit = "shop:", CatsPetted = "cats_petted";
    public const string Monsters = "monsters", Gnomes = "gnomes", Skeletons = "skeletons";
    public const string CastleChests = "castle_chests", CryptChests = "crypt_chests";
    public const string Spells = "spells", Champions = "champions", Golems = "golems", Kings = "kings", Hunted = "hunted";

    /// <summary>The icon is an item id, or "wheel:N" for one of the action wheel's pictures.</summary>
    public static readonly IReadOnlyList<Achievement> All = new Achievement[]
    {
        // Farming
        new("first_sprout", "First Sprout", "Plant your first seed.", "radish_seeds", s => (s.Counter(Planted), 1)),
        new("green_thumb", "Green Thumb", "Harvest 50 crops.", "carrot", s => (s.Counter(Harvested), 50)),
        new("bumper", "Bumper Year", "Harvest 2,000 crops.", "pumpkin", s => (s.Counter(Harvested), 2000)),
        new("bountiful", "Bountiful", "Harvest 500 crops.", "pumpkin", s => (s.Counter(Harvested), 500)),
        new("well_watered", "Well Watered", "Water 100 patches of soil.", "watering_can", s => (s.Counter(Watered), 100)),
        new("frost_farmer", "Frost Farmer", "Harvest frost kale in the snow.", "frost_kale", s => (s.Counter("crop:frost_kale"), 1)),
        new("hands_free", "Hands Free", "Get a sprinkler working.", "sprinkler", s => (s.Counter(Sprays), 1)),
        new("every_crop", "Full Pantry", "Harvest every kind of crop.", "sunflower",
            s => (CropDb.Usual.Count(c => s.Counter("crop:" + c.Id) > 0), CropDb.Usual.Count)),

        // Gathering
        new("lumberjack", "Lumberjack", "Fell 25 trees.", "axe", s => (s.Counter(Trees), 25)),
        new("woodsman", "Old Woodsman", "Fell 250 trees.", "iron_axe", s => (s.Counter(Trees), 250)),
        new("rock_crusher", "Rock Crusher", "Break 500 rocks.", "iron_pickaxe", s => (s.Counter(Rocks), 500)),
        new("diamond_rough", "Diamond in the Rough", "Dig a diamond out of the high rocks.", "diamond", s => (s.Counter("ore:diamond"), 1)),
        new("gem_hoard", "Gem Hoard", "Dig up every kind of gem.", "ruby", s => (ItemDb.Gems.Count(g => s.Counter("ore:" + g) > 0), ItemDb.Gems.Length)),
        new("true_silver", "True Silver", "Dig up mithril ore with a diamond pickaxe.", "mithril_ore", s => (s.Counter("ore:mithril_ore"), 1)),
        new("deep_vein", "Deep Vein", "Dig up 200 pieces of ore.", "iron_ore", s => (s.Counter(Ore), 200)),
        new("stonebreaker", "Stonebreaker", "Break 50 rocks.", "pickaxe", s => (s.Counter(Rocks), 50)),
        new("prospector", "Prospector", "Dig up 10 pieces of ore.", "copper_ore", s => (s.Counter(Ore), 10)),
        new("forager", "Forager", "Gather 30 wild things.", "wild_berries", s => (s.Counter(Foraged), 30)),

        // Making
        new("handy", "Handy", "Craft 10 things.", "workbench", s => (s.Counter(Crafted), 10)),
        new("master_crafter", "Master Crafter", "Craft 100 things.", "workbench", s => (s.Counter(Crafted), 100)),
        new("valley_chef", "Valley Chef", "Cook 50 meals.", "veggie_stew", s => (s.Counter(Cooked), 50)),
        new("home_cook", "Home Cook", "Cook 5 meals.", "veggie_stew", s => (s.Counter(Cooked), 5)),
        new("homesteader", "Homesteader", "Put up a building.", "wheel:3", s => (s.Counter(Built), 1)),
        new("snow_day", "Snow Day", "Build a snowman.", "snowman", s => (s.Counter(Snowmen), 1)),

        // Animals and neighbours
        new("animal_friend", "Animal Friend", "Raise 3 animals.", "egg", s => (s.Animals.Count, 3)),
        new("big_herd", "A Fine Herd", "Raise 12 animals.", "wool", s => (s.Animals.Count, 12)),
        new("chatterbox", "Chatterbox", "Chat with villagers 100 times.", "berry_tart", s => (s.Counter(Talks), 100)),
        new("pebbles_pal", "Pebble's Best Friend", "Fill all of Pebble's hearts.", "goat_milk", s => (s.GoatHearts, 10)),
        new("thoughtful", "Thoughtful", "Give 10 presents.", "strawberry_jam", s => (s.Counter(Given), 10)),
        new("good_listener", "Good Listener", "Talk about 40 different things.", "wheel:0", s => (s.Counter(Heard), 40)),
        new("all_ears", "All Ears", "Hear all that one of your village's people has to tell.", "hot_cocoa",
            s => s.Everybody.Where(v => v.Folk != null).Select(Conversation.Known).DefaultIfEmpty((0, 1)).MaxBy(k => k.Item1 / (float)k.Item2)),
        new("just_the_thing", "Just the Thing", "Give 5 presents that somebody loves.", "honey_cake", s => (s.Counter(LovedGifts), 5)),
        new("heart_to_heart", "Heart to Heart", "Say yes when a friend asks you.", "rocking_chair", s => (s.Counter(HeartScenes), 1)),
        new("whole_story", "The Whole Story", "Hear every friend's story to the end.", "old_bertha", s => (s.Counter(HeartScenes), Bonds.All.Sum(n => n.Scenes.Length))),
        new("first_song", "Play It Again", "Play one of the valley's songs.", "ocarina", s => (s.Counter(Songs), 1)),
        new("songbook", "Heard It All", "Play all twelve songs.", "lap_harp", s => (Minstrel.Songs.Count(x => s.Counter("played:" + x.Id) > 0), Minstrel.Songs.Length)),
        new("one_farmer_band", "One-Farmer Band", "Play ten different instruments.", "squeezebox", s => (s.Counter(InstrumentsPlayed), 10)),
        new("who_was_that", "Who Was That?", "Blow a horn.", "horn_bellow", s => (s.Counter(HornsBlown), 1)),
        new("twelve_horns", "All Twelve Horns", "Blow every horn there is.", "horn_first", s => (s.Counter(HornsBlown), Minstrel.Horns.Length)),
        new("wish_you_were_here", "Wish You Were Here", "Go away for a day with your sweetheart.", "potted_plant", s => (s.Counter(Travels), 1)),
        new("well_travelled", "Well Travelled", "See all 11 places that one of the four dreams of.", "painting", s => (Journeys.SeenWithOne(s), Journeys.All[0].Trips.Length)),
        new("the_whole_album", "The Whole Album", "Fill the album: all 44 places.", "moon_jar", s => (Journeys.SeenInAll(s), Journeys.Places)),
        new("small_favour", "A Small Favour", "Do a quest for somebody in your village.", "wheel:0", s => (s.Counter(QuestsDone), 1)),
        new("thirty_good_turns", "Thirty Good Turns", "Do 30 quests.", "bread", s => (s.Counter(QuestsDone), 30)),
        new("talk_of_village", "The Talk of the Village", "Do 100 quests.", "strawberry_cake", s => (s.Counter(QuestsDone), 100)),
        new("nose_to_ground", "Nose to the Ground", "Find 5 hidden places out in the valley.", "bone", s => (s.Counter(HiddenFound), 5)),
        new("what_the_valley_keeps", "What the Valley Keeps", "Find 60 hidden places out in the valley.", "crystal", s => (s.Counter(HiddenFound), 60)),
        new("three_hundred_turns", "Three Hundred Good Turns", "Do 300 quests.", "gold_bar", s => (s.Counter(QuestsDone), 300)),
        new("every_last_one", "Every Last One", "Do all 50 of somebody's quests.", "gold_ring", s => (Quests.Givers(s).Select(Quests.Done).DefaultIfEmpty(0).Max(), Quests.Each)),
        new("pillar_of_valley", "Pillar of the Valley", "Do every quest there is: all 550.", "highmeadow_crown", s => (Quests.DoneInAll(s), Quests.Each * Quests.Folk.Length)),
        new("neighbourly", "Neighbourly", "Make friends with 5 villagers.", "berry_tart", s => (s.Villagers.Count(v => v.Hearts >= 1), 5)),
        new("kindred", "Kindred Spirits", "Reach the tenth heart or clover leaf with somebody.", "hot_cocoa",
            s => (s.Villagers.Count == 0 ? 0 : s.Villagers.Max(v => v.Hearts), 10)),

        // Trade and land
        new("first_sale", "Open for Business", "Sell something at the market stand.", "potato", s => (s.Counter(Shipped), 1)),
        new("magnate", "Valley Magnate", "Earn 10,000g in all.", "gold_bar", s => (s.TotalEarned, 10000)),
        new("pocket_money", "Pocket Money", "Have 1,000g at once.", "copper_ore", s => (s.Gold, 1000)),
        new("savings", "Rainy Day Fund", "Have 10,000g at once.", "gold_ore", s => (s.Gold, 10000)),
        new("nest_egg", "Richest in the Valley", "Have 100,000g at once.", "gold_bar", s => (s.Gold, 100000)),
        new("fortune", "Made a Fortune", "Earn 100,000g in all.", "gold_bar", s => (s.TotalEarned, 100000)),
        new("big_shipper", "Wagonloads", "Sell 1,000 things at the market stand.", "potato", s => (s.Counter(Shipped), 1000)),
        new("landowner", "Landowner", "Buy a plot of land.", "fence", s => (Math.Min(s.LandBought, 1), 1)),
        new("estate", "Estate", "Buy 300 tiles of land.", "lamp_post", s => (s.LandBought, 300)),

        // Out and about
        new("angler", "Angler", "Catch 10 fish.", "trout", s => (s.FishCaught, 10)),
        new("master_angler", "Master Angler", "Catch every kind of fish.", "moonfish",
            s => (FishDb.All.Count(f => s.Counter("fish:" + f.Id) > 0), FishDb.All.Count)),
        new("into_the_wild", "Into the Wild", "Hunt 10 wild animals.", "venison", s => (s.Counter(Hunted), 10)),
        new("boar_hunter", "Boar Hunter", "Bring down a wild boar.", "boar_meat", s => (s.Counter("hunted:boar"), 1)),
        new("slime_slayer", "Slime Slayer", "Defeat 25 night slimes.", "copper_sword", s => (s.SlimesDefeated, 25)),
        new("gnome_chaser", "Gnome Chaser", "Send 20 night gnomes packing.", "gold_ore", s => (s.Counter(Gnomes), 20)),
        new("bone_collector", "Bone Collector", "Defeat 15 night skeletons.", "bone", s => (s.Counter(Skeletons), 15)),
        new("night_watch", "Night Watch", "Defeat 100 night monsters.", "iron_sword", s => (s.Counter(Monsters), 100)),
        new("crypt_delver", "Into the Dark", "Open the great chest at the bottom of a crypt.", "treasure_chest", s => (s.Counter(CryptChests), 1)),
        new("castle_lord", "Lord of the Castle", "Open the great chest of an old castle.", "throne", s => (s.Counter(CastleChests), 1)),
        new("spellbound", "Spellbound", "Cast 100 spells.", "spark_wand", s => (s.Counter(Spells), 100)),
        new("champion_bane", "Champion's Bane", "Defeat a champion: a bigger, fiercer monster with a red glow.", "gold_sword", s => (s.Counter(Champions), 1)),
        new("giantfeller", "Giantfeller", "Topple the stone golem sleeping at the heart of a castle or crypt.", "stone", s => (s.Counter(Golems), 1)),
        new("kingslayer", "Kingslayer", "Bring down the hollow king on the throne of an old castle.", "gold_sword", s => (s.Counter(Kings), 1)),
        new("golem_gardener", "Rock Garden", "Topple three stone golems.", "crystal", s => (s.Counter(Golems), 3)),
        new("lights_out", "Lights Out", "Swat 15 cave bats out of the night sky.", "shadow_essence", s => (s.Counter("beast:bat"), 15)),
        new("pack_breaker", "Pack Breaker", "Defeat 10 grey wolves.", "bone", s => (s.Counter("beast:wolf"), 10)),
        new("laid_to_rest", "Laid to Rest", "Send 10 wailing ghosts on their way.", "crystal", s => (s.Counter("beast:ghost"), 10)),
        new("spellbreaker", "Spellbreaker", "Defeat 5 hedge mages.", "spark_wand", s => (s.Counter("beast:mage"), 5)),
        new("monster_hunter", "Monster Hunter", "Defeat 500 night monsters.", "crystal_sword", s => (s.Counter(Monsters), 500)),
        new("thousand_spells", "Thousand Spells", "Cast 1,000 spells.", "fire_staff", s => (s.Counter(Spells), 1000)),
        new("big_game", "Big Game", "Hunt 50 wild animals.", "venison", s => (s.Counter(Hunted), 50)),
        new("dungeon_crawler", "Dungeon Crawler", "Go down into 10 crypts, castles or ruins.", "torch", s => (s.Counter("dungeon_visits"), 10)),
        new("wayfarer", "Wayfarer", "Travel by waystone 10 times.", "crystal", s => (s.Counter("teleports"), 10)),
        new("seasoned", "Seasoned", "Reach level 10.", "edelweiss", s => (s.Level, 10)),
        new("legend", "Legend of the Valley", "Reach level 25.", "gold_sword", s => (s.Level, 25)),
        new("wanderer", "Wanderer", "Visit 5 places in the valley.", "pine_cone", s => (s.Visited.Count, 5)),
        new("explorer", "Explorer", $"Visit {ExplorerVillages} villages and every kind of land.", "crystal",
            s => (Math.Min(ExplorerVillages, s.Visited.Count(k => k.StartsWith("village:")))
                + s.Visited.Count(k => k.StartsWith("land:")), ExplorerVillages + Enum.GetValues<Biome>().Length)),

        // The seasons
        new("four_seasons", "Through the Seasons", "Reach winter.", "winter_root",
            s => (s.Clock.Year > 1 ? 4 : (int)s.Clock.Season + 1, 4)),
        new("old_hand", "Old Hand", "Reach your third spring.", "pine_cone", s => (Math.Min(s.Clock.Year, 3), 3)),
        new("a_year", "A Year in the Valley", "Reach your second spring.", "edelweiss", s => (Math.Min(s.Clock.Year, 2), 2)),
        new("a_gift", "A Gift for You", "Find a present under the tree.", "winter_tree", s => (s.PresentYear > 0 ? 1 : 0, 1)),
        new("night_owl", "Night Owl", "Stay up past midnight.", "torch", s => (s.Counter("late"), 1)),

        // Taking it easy
        new("tailor", "Tailor", "Sew 5 pieces of clothing at the loom.", "wool", s => (s.Counter("sewn"), 5)),
        new("dressed_up", "Dressed Up", "Own 10 pieces of clothing.", "wheel:4", s => (s.OwnedClothes.Count, 10)),
        new("take_a_seat", "Take a Seat", "Sit down on a bench or chair.", "wheel:5", s => (s.Counter(Sat), 1)),
        new("fashion_plate", "Fashion Plate", "Own 40 pieces of clothing.", "wheel:4", s => (s.OwnedClothes.Count, 40)),
        new("timber_baron", "Timber Baron", "Fell 1,000 trees.", "gold_axe", s => (s.Counter(Trees), 1000)),
        new("mountain_mover", "Mountain Mover", "Break 2,000 rocks.", "gold_pickaxe", s => (s.Counter(Rocks), 2000)),
        new("fisher_king", "King of the Lake", "Catch 100 fish.", "moonfish", s => (s.FishCaught, 100)),
        new("full_barn", "Full Barns", "Raise 20 animals.", "milk", s => (s.Animals.Count, 20)),
        new("millionaire", "Millionaire", "Earn 1,000,000g in all.", "diamond_ring", s => (s.TotalEarned, 1000000)),
        new("trade_empire", "Trade Empire", "Sell 10,000 things at the market stand.", "gold_bar", s => (s.Counter(Shipped), 10000)),
        new("jeweller", "Jeweller", "Make a diamond ring.", "diamond_ring", s => (s.Counter("made:diamond_ring"), 1)),
        new("diamond_edge", "Diamond Edge", "Make a diamond pickaxe.", "diamond_pickaxe", s => (s.Counter("made:diamond_pickaxe"), 1)),
        new("legendary_blade", "Legendary Blade", "Forge a mithril sword.", "mithril_sword", s => (s.Counter("made:mithril_sword"), 1)),
        new("night_terror", "Terror of the Night", "Defeat 1,000 night monsters.", "mithril_sword", s => (s.Counter(Monsters), 1000)),
        new("champion_hunter", "Champion Hunter", "Defeat 10 champions.", "ruby_sword", s => (s.Counter(Champions), 10)),
        new("slime_sweeper", "Slime Sweeper", "Defeat 250 night slimes.", "shadow_essence", s => (s.SlimesDefeated, 250)),
        new("ruin_raider", "Ruin Raider", "Go down into 50 crypts, castles or ruins.", "treasure_chest", s => (s.Counter("dungeon_visits"), 50)),
        new("globetrotter", "Globetrotter", "Travel by waystone 50 times.", "waystone", s => (s.Counter("teleports"), 50)),
        new("social_butterfly", "Social Butterfly", "Chat with villagers 1,000 times.", "honey_cake", s => (s.Counter(Talks), 1000)),
        new("best_friends", "Friends for Life", "Reach the tenth heart or clover leaf with 5 villagers.", "strawberry_cake", s => (s.Villagers.Count(v => v.Hearts >= 10), 5)),
        new("five_years", "Five Winters", "Reach your sixth spring.", "winter_root", s => (Math.Min(s.Clock.Year, 6), 6)),
        new("grandmaster", "Grandmaster", "Reach level 50.", "crystal_sword", s => (s.Level, 50)),
        new("master_tailor", "Master Tailor", "Sew 15 pieces of clothing at the loom.", "loom", s => (s.Counter("sewn"), 15)),
        new("hello_there", "Hello There", "Wave to a neighbour.", "wheel:6", s => (s.Counter(Waved), 1)),
        new("round_the_shops", "Round the Shops", "Go into all seven kinds of village shop.", "bread",
            s => (ShopRooms.Roles.Count(r => s.Counter(ShopVisit + r) > 0), ShopRooms.Roles.Length)),
        new("cat_person", "Cat Person", "Pet the shop cats 10 times.", "milk", s => (s.Counter(CatsPetted), 10)),
    };

    public static Achievement? Get(string id) => All.FirstOrDefault(a => a.Id == id);

    /// <summary>Counts what just happened: crops picked, trees felled, fish caught and so on.</summary>
    public static void Observe(GameState s, IEnumerable<GameEvent> events)
    {
        foreach (var e in events)
        {
            switch (e.Kind)
            {
                case Fx.Till:
                    // (A pickaxe turning a bed back into grass sounds the same, but it isn't tilling.)
                    if (s.World.InBounds(e.X, e.Y) && s.World.GroundAt(e.X, e.Y) == Ground.Tilled) s.Signal("tilled");
                    break;
                case Fx.Cut: s.Signal("cut"); break;
                case Fx.Plant: s.Bump(Planted, 1, e.ItemId); break;
                case Fx.Water: s.Bump(Watered); break;
                case Fx.TreeFall: s.Bump(Trees); break;
                case Fx.RockBreak: s.Bump(Rocks); break;
                case Fx.Ore:
                    s.Bump(Ore, 1, e.ItemId);
                    if (e.ItemId != null) s.Bump("ore:" + e.ItemId);
                    break;
                case Fx.Build: s.Bump(Built); break;
                case Fx.Spray: s.Bump(Sprays); break;
                case Fx.Talk: s.Bump(Talks); break;
                case Fx.Sell: s.Bump(Sold, Math.Max(1, e.Amount)); break;
                case Fx.Ship: s.Bump(Shipped, Math.Max(1, e.Amount)); break;
                case Fx.Place when e.ItemId != null && e.Text == null: // (a fish hung up to dry has something to say, and isn't something set up)
                    if (e.ItemId == "snowman") s.Bump(Snowmen);
                    s.Signal("placed:" + e.ItemId);
                    if (ItemDb.Exists(e.ItemId) && ItemDb.Get(e.ItemId).Place is { Light: >= 50 } && !s.World.IsInterior)
                    {
                        s.Bump(Lights);
                        Courting.LightAt(s, e.X, e.Y);
                    }
                    break;
                case Fx.Catch when e.ItemId != null:
                    s.Bump("fish:" + e.ItemId, Math.Max(1, e.Amount));
                    s.Signal("fished", Math.Max(1, e.Amount), e.ItemId);
                    break;
                case Fx.Harvest when e.ItemId != null:
                    if (CropDb.Exists(e.ItemId))
                    {
                        s.Bump(Harvested, Math.Max(1, e.Amount), e.ItemId);
                        s.Bump("crop:" + e.ItemId, Math.Max(1, e.Amount));
                    }
                    else
                    {
                        s.Bump(Foraged, 1, e.ItemId);
                        s.Signal("forage:" + e.ItemId, Math.Max(1, e.Amount));
                    }
                    break;
                case Fx.Craft when e.ItemId != null:
                    s.Bump("made:" + e.ItemId);
                    s.Bump(ItemDb.Exists(e.ItemId) && ItemDb.Get(e.ItemId).Kind == ItemKind.Food ? Cooked : Crafted, 1, e.ItemId);
                    if (e.ItemId.EndsWith("_bar")) s.Signal("smelted", Math.Max(1, e.Amount), e.ItemId);
                    if (RecipeDb.IsBrew(e.ItemId)) s.Signal("brewed", 1, e.ItemId);
                    break;
                case Fx.Eat when e.ItemId != null && ItemDb.Exists(e.ItemId):
                    var gone = ItemDb.Get(e.ItemId);
                    if (gone.IsPotion || gone.Mana > 0)
                    {
                        s.Signal("drank", 1, e.ItemId);
                        s.Signal("drank:" + e.ItemId);
                    }
                    else if (gone.Kind == ItemKind.Food)
                    {
                        s.Signal("ate", 1, e.ItemId);
                        s.Signal("ate:" + e.ItemId);
                    }
                    break;
                case Fx.Pet: s.Signal("petted"); break;
                case Fx.Collect when e.ItemId != null: s.Signal("collected:" + e.ItemId, Math.Max(1, e.Amount)); break;
                case Fx.Land: s.Signal("bought_land"); break;
            }
        }
    }

    /// <summary>
    /// Marks every achievement that has just been reached and returns them, in list order.
    /// Also notes the things only the clock can tell, like being up past midnight.
    /// </summary>
    public static List<Achievement> CheckNew(GameState s)
    {
        if (s.Clock.Minutes >= 24 * 60 && s.Counter("late") == 0) s.Bump("late");
        var got = new List<Achievement>();
        // A creative world can have anything at once, so it earns no achievements.
        if (s.IsCreative) return got;
        foreach (var a in All)
        {
            if (s.Achieved.ContainsKey(a.Id) || !a.Met(s)) continue;
            s.Achieved[a.Id] = s.Clock.TotalDays;
            got.Add(a);
        }
        return got;
    }

    /// <summary>How many villages the explorer has to see: the valley never ends, so neither do its villages.</summary>
    public const int ExplorerVillages = 6;

    /// <summary>The name a stretch of valley is filed under: the village there, or the kind of land.</summary>
    public static string PlaceKey(WorldLayout l, int x)
    {
        foreach (var v in l.Villages)
            if (Math.Abs(x - v.X) < (v.Houses.Count > 1 ? 22 : 8)) return "village:" + v.Name;
        return "land:" + l.BiomeAt(x);
    }

    static readonly object KeysLock = new();
    static WorldLayout? _keysFor;
    static HashSet<string> _keys = new();

    /// <summary>Every place there is to visit in this valley.</summary>
    public static HashSet<string> PlaceKeys(WorldLayout l)
    {
        lock (KeysLock)
        {
            if (_keysFor == l) return _keys;
            var keys = new HashSet<string>();
            int width = Math.Max(1, l.Biomes.Length);
            for (int x = l.Start; x < l.Start + width; x++) keys.Add(PlaceKey(l, x));
            _keysFor = l;
            _keys = keys;
            return keys;
        }
    }
}
