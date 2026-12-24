namespace Highmeadow.Core;

/// <summary>
/// What there is to know for a quest, for whoever wants to read more about it: where a thing grows or is dug up and what
/// it's made of, when a fish bites, where a beast lives and how to beat it, which way something hidden lies. All of it is
/// read off the game itself, so it's always true.
/// </summary>
public static partial class Quests
{
    static string Lower(string item) => ItemDb.Get(item).Name.ToLowerInvariant();
    static string Hour(float h) => h is 0 or 24 ? "midnight" : h == 12 ? "noon" : h < 12 ? $"{h:0} in the morning" : h < 18 ? $"{h - 12:0} in the afternoon" : $"{h - 12:0} at night";
    static string SeasonsOf(IEnumerable<Season> seasons)
    {
        var l = seasons.Distinct().OrderBy(x => x).ToList();
        return l.Count == 4 ? "all year round" : "in " + Hearsay.List(l.Select(x => x.ToString().ToLowerInvariant()));
    }

    static string At(Station st) => st switch
    {
        Station.Workbench => "at a workbench", Station.Furnace => "in a furnace", Station.Campfire => "over a campfire", Station.Loom => "at a loom",
        Station.Cauldron => "in a witch's cauldron", Station.Keg => "in a keg", _ => "by hand",
    };

    /// <summary>Everything a goal could need telling, a line or a few. Empty when the words say it all.</summary>
    public static List<string> HelpFor(GameState s, Quest q, QuestRun? run, int i)
    {
        var g = q.Goals[i];
        var help = new List<string>();
        switch (g.Kind)
        {
            case GoalKind.Bring:
                help.AddRange(SourceOf(s, g.Key));
                break;
            case GoalKind.See:
                if (s.Somebody(g.Key) is { } who) help.Add(WhereIs(s, who));
                break;
            case GoalKind.Have:
                if (OfBeing(s, g.Key) is { } be) help.Add(be);
                break;
            case GoalKind.Find:
                help.AddRange(OfHunt(s, g, run, i));
                break;
            default:
                if (g.Key.StartsWith("beast:")) help.AddRange(OfBeast(s, g.Key));
                else if (OfDeed(s, g.Key) is { } how) help.Add(how);
                break;
        }
        if (g.When.HasFlag(During.Dark)) help.Add("Only after ten at night.");
        else if (g.When.HasFlag(During.Night)) help.Add("Only when it's dark: from eight in the evening on.");
        if (g.When.HasFlag(During.Morning)) help.Add("Only before ten in the morning.");
        if (g.When.HasFlag(During.Rain)) help.Add("Only while it's raining. Tobiah's knees know a day ahead, and so does a telescope.");
        if (g.When.HasFlag(During.Snow)) help.Add("Only while it's snowing.");
        if (g.OneDay) help.Add("All of it in one day: the morning puts it back to nothing.");
        if (g.Unhurt) help.Add("One scratch, and it starts again from nothing. Roll, keep moving, and eat before you need to.");
        return help;
    }

    /// <summary>Where somebody of the village is to be found, and when.</summary>
    public static string WhereIs(GameState s, Villager v) => v.Folk switch
    {
        "bruno" => "Bruno is at his seed stand by the fountain, from eight till six.",
        "tobiah" => "Tobiah is at his market stand by the road, or on his way home.",
        "aldous" => "Aldous is in the hall with his books from eight till five, and out and about after that.",
        "ysolde" => "Ysolde is at the training yard from eight till five, and out and about after that.",
        "ilse" => "Ilse sleeps till two. She goes round with her ladder at dusk, and she's up and about all night.",
        "vesna" => "Vesna plays by the fountain most of the day, and she's about in the village till late.",
        "witch" => WitchHut.Nearest(s.Outdoors, s.Outdoors.Layout.CabinDoorX) is { } hut ? $"Baba Yaga's hut stands in the marsh, {Hearsay.Way(s, hut.X)}." : "Baba Yaga's hut stands somewhere in a marsh nobody has seen yet. Walk on, east or west.",
        _ => $"{v.Name} is in the shop from eight till five, and out and about in {v.Village} after that.",
    };

    // ───────────────────────── Things to bring ─────────────────────────

    static readonly Dictionary<string, string> Plain = new()
    {
        ["wood"] = "Fell trees with an axe. A big oak gives the most, and a sharper axe is quicker.",
        ["stone"] = "Break rocks with a pickaxe. They lie all over the valley, and most of all in quarries.",
        ["fiber"] = "Cut tall grass and weeds. Two pieces of spider silk also make three, by hand.",
        ["egg"] = "From your own hens (a coop, some straw, and a chick from Tobiah's or a farm animal merchant), or bought.",
        ["wool"] = "From your own sheep, or left behind by a wolf now and then.",
        ["milk"] = "From your own cows.", ["goat_milk"] = "From goats.",
        ["silk"] = "Spiders leave it, the big weavers most of all: in crypts and castles, and in the woods after dark.",
        ["spider_eye"] = "Weaver spiders and the great spiders leave them.",
        ["bone"] = "Skeletons leave them: late at night in the valley, or at any hour in a castle or a crypt.",
        ["shadow_essence"] = "Night slimes and bats leave it. Out after dark, and there'll be some.",
        ["honey"] = "A bee house gives a jar every three nights, except in winter. Its plans are on the level-up page.",
        ["snowball"] = "Roll one from a snow drift, in winter.",
        ["game_meat"] = "Hunt squirrels and songbirds with a bow or a quick blade.", ["venison"] = "Hunt deer: they're shy, so go slowly.",
        ["boar_meat"] = "Hunt boar in the woods. They don't run away. They run at you.", ["rabbit_meat"] = "Hunt rabbits, with a bow if you can.",
        ["duck_meat"] = "Hunt ducks by the lakes.",
    };

    /// <summary>Where something is to be had.</summary>
    static IEnumerable<string> SourceOf(GameState s, string item)
    {
        if (item == "gold")
        {
            yield return "Sell what you've grown, caught and made. Tobiah buys everything, and the shops pay more for what they need themselves.";
            yield break;
        }
        if (item[0] == '#')
        {
            if (OfKind(s, item) is { } kind) yield return kind;
            yield break;
        }
        var d = ItemDb.Get(item);
        if (Plain.TryGetValue(item, out var plain)) yield return plain;
        if (CropDb.All.FirstOrDefault(c => c.Id == item) is { } crop)
            yield return $"Grow it {SeasonsOf(crop.Seasons)}: it's ripe after {crop.DaysToMature} days with water{(crop.Regrows ? $", and then again every {crop.RegrowDays}" : "")}. Bruno has the seeds in its season. Next to a fire it grows in the cold, too.";
        if (FishDb.All.FirstOrDefault(f => f.Id == item) is { } fish) yield return OfFish(fish) + Rod(s);
        if (ItemDb.Ores.Contains(item)) yield return OfOre(item);
        else if (item is "obsidian") yield return "Magma leaves it behind, and it lies deep in quarries. The Magma Salamander has some.";
        var forage = Enum.GetValues<Season>().Where(x => DayCycle.ForageFor(x) == item || DayCycle.WoodForageFor(x) == item).ToList();
        if (forage.Count > 0) yield return $"It grows wild {SeasonsOf(forage)}{(Enum.GetValues<Season>().Any(x => DayCycle.WoodForageFor(x) == item) ? ", in the woods" : "")}. Look about as you walk.";
        if (RecipeDb.All.FirstOrDefault(r => r.Output == item) is { } how)
            yield return $"Make it {At(how.Station)} from {Hearsay.List(how.Needs.Select(n => n.IsTag ? $"{n.Count} of: {n.Name.ToLowerInvariant()}" : $"{n.Count} {Lower(n.Item)}"))}.";
        if (WhoSells(s, item) is { } sells) yield return sells;
        else if (s.Villagers.Where(v => v.Folk != null).SelectMany(v => ShopGrowth.OffersOf(v).Where(o => o.Id == item && o.Rank > ShopGrowth.Rank(v)).Select(o => (v, o))).FirstOrDefault() is { v: { } later } it)
            yield return $"{later.Name} will have it once the shop has grown a bit: {ShopGrowth.SignOf(later, it.o.Rank)}.";
        else if (item == "hot_cocoa") yield return "Bruno has it at his stand, and in winter the travelling merchants bring some.";
        else if (Bestiary.All.Where(b => !b.Boss && b.Drops.Contains(d.Name, StringComparison.OrdinalIgnoreCase)).Select(b => b.Name.ToLowerInvariant()).Take(2).ToList() is { Count: > 0 } from && !Plain.ContainsKey(item))
            yield return $"Now and then there's one on a {Hearsay.List(from, "or a")}.";
    }

    /// <summary>Who in the village has it on the shelf just now.</summary>
    static string? WhoSells(GameState s, string item)
    {
        if (s.ShopStock().Any(d => d.Id == item)) return "Bruno has it at his stand just now.";
        foreach (var v in s.Villagers.Where(v => v.Folk != null && v.Sells))
            if (VillagerDb.Stock(v, s.Clock.Season, s.Clock.TotalDays).Any(d => d.Id == item)) return $"{v.Name} has it on the shelf just now.";
        return null;
    }

    static string OfFish(FishDef f) =>
        $"It bites {SeasonsOf(f.Seasons)}{(f.FromHour <= 6 && f.ToHour >= 24 ? ", at any hour" : $", from {Hour(f.FromHour)} till {Hour(f.ToHour)}")}{(f.RainOnly ? ", and only in the rain" : "")}. Put bread, a vegetable or dried fish on the hook first.";

    /// <summary>Nobody begins with a rod: for whoever hasn't got one yet, how to come by it.</summary>
    static string Rod(GameState s) =>
        s.Inventory.Slots.Any(st => st != null && ItemDb.Get(st.Id).Tool == ToolType.FishingRod) ? ""
        : $" You've no rod yet: make one at a workbench from {Hearsay.List(RecipeDb.All.First(r => r.Output == "fishing_rod").Needs.Select(n => $"{n.Count} {Lower(n.Item)}"))}, or buy one from a fisher in another village.";

    static string OfOre(string item)
    {
        if (item == "coal") return "Dark lumps in ordinary rocks, all over the valley. Any pickaxe will do.";
        int tier = WorldGen.OreTier(item);
        return tier == 0 ? "It sits in rocks all over the valley. Any pickaxe will do."
            : $"It's in the rocks on high ground and in quarries, and wants {(ItemDb.TierName(tier)[0] is 'I' ? "an" : "a")} {ItemDb.TierName(tier).ToLowerInvariant()} pickaxe or better.";
    }

    static string? OfKind(GameState s, string tag) => tag switch
    {
        "#fish" => $"Anything that bites. Just now that would be {Hearsay.List(FishDb.All.Where(f => f.Seasons.Contains(s.Clock.Season)).OrderByDescending(f => f.Weight).Take(3).Select(f => f.Name.ToLowerInvariant()), "or")}. Put something on the hook first.{Rod(s)}",
        "#milk" => "From your own cows or goats. The goat merchant has kids now and then.",
        "#meat" => "Hunt for it, or ask Brannock for a cut.",
        "#gem" => "Quartz, amethyst, topaz and the rest: in quarries and on high ground, with an iron pickaxe or better. The great chests have some, too.",
        "#sweet" => "Buns, cookies, cakes, jam, honey: ask Hanne, or bake it yourself.",
        "#flower" => "Cut wild flowers, or grow sunflowers. The flower field is full of them.",
        "#potion" => "Brewed in a witch's cauldron. Baba Yaga sells you one, and a potion or two.",
        "#cooked" => "Anything off a campfire or out of a kitchen.",
        "#crop" => "Anything that has grown in your field.",
        "#forage" => $"Whatever grows wild: just now that's {Lower(DayCycle.ForageFor(s.Clock.Season))} and, in the woods, {Lower(DayCycle.WoodForageFor(s.Clock.Season))}.",
        "#animal" => "Whatever your animals give: eggs, milk, wool.",
        "#bar" => "Smelted in a furnace, from ore and coal.",
        "#ore" => "Dug out of rocks with a pickaxe.",
        "#jewel" => "Rings and the like: made at a workbench from bars and gems, or bought from a trader.",
        "#seed" => "Bruno has all the season's seeds.",
        "#home" => "Anything that belongs in a house: made at a workbench, or bought.",
        "#junk" => "Bones, fibers, sticks and other odds and ends.",
        _ => null,
    };

    // ───────────────────────── Things to do ─────────────────────────

    static readonly Dictionary<string, string> How = new()
    {
        ["walked"] = "On your own two feet. Everywhere counts.", ["rolled"] = "A quick roll out of the way. Nobody has to be after you.", ["jumped"] = "Up, and down again. Anywhere will do.",
        ["cut"] = "Tall grass and weeds: with a scythe, or with whatever is sharp.", ["ate"] = "Take it in your hand, and eat it.", ["nights"] = "In your own bed, when it's late.",
        [Achievements.Talks] = "Go up to anybody, in the street or in a shop. Everybody counts once a day.", [Achievements.Sat] = "On a chair, a bench, a sofa, or a log by the fire.",
        [Achievements.Planted] = "Till the ground first, and then the seeds. Bruno has them, always the right ones for the season.",
        [Achievements.Harvested] = "Whatever is ripe in your field.", [Achievements.Watered] = "With a watering can. Fill it at any water. When it rains, the rain does it, and it doesn't count.",
        [Achievements.Foraged] = "Whatever grows wild. Look about as you walk, in the woods most of all.", [Achievements.Trees] = "With an axe. A sharper one is quicker.",
        [Achievements.Rocks] = "With a pickaxe. They lie all over the valley, and most of all in quarries.", [Achievements.Ore] = "The rocks with something shiny in them. Quarries and high ground have the most.",
        [Achievements.Cooked] = "Over a campfire, or in your own kitchen.", [Achievements.Crafted] = "By hand, or at a workbench, a furnace or a loom.", [Achievements.Built] = "From the building page, on your own land.",
        [Achievements.Shipped] = "Put it in the box by his stand, or hand it over. He's there from six in the morning.", [Achievements.Sold] = "To anybody who buys.",
        [Achievements.Given] = "Talk to them, and say Give. Two a week for each of them, and never mind if it's a radish.",
        [Achievements.Golems] = "Stone golems sleep in the last rooms of some castles and crypts, and one of iron does, too. Stay behind them.",
        [Achievements.Skeletons] = "Late at night in the valley, or at any hour in a castle or a crypt. Step aside when they swing, and then it's your turn.",
        [Achievements.Gnomes] = "They come out after dark, and they'd like your crops. They're quick, and they don't stand much.",
        [Achievements.CatsPetted] = "Most of the shops have one. Look by the window, or on the counter.",
        ["fished"] = "A rod in your hand, something on the hook, and a lake or a river. Every kind has its own season and its own hours.",
        ["tilled"] = "With a hoe, on your own land. A better hoe is quicker, and less tiring.",
        ["petted"] = "Every animal on your farm likes it once a day.",
        ["vault"] = "In the last room of a castle or a crypt, in front of the great chest, something big is asleep. Wake it, and beat it.",
        ["boss"] = "In the last room of every castle and crypt; a king on every castle's throne; and the ones that can be called. The black book of beasts has them all.",
        ["summoned"] = "Fifteen of them can be called with something you make yourself. What each one wants, and how to fight it, is in the black book of beasts.",
        ["earned"] = "Only what you sell counts.",
        ["in:castle"] = "Castles stand out in the valley, with towers you can see from far away. Take food and light.",
        ["in:crypt"] = "A crypt is a low stone door in the ground, with steps behind it. Take food and light.",
        ["village"] = "Follow the road, east or west, until there's smoke. Your own village doesn't count.",
        ["lands"] = "Each kind of land has its own trees and its own light. Walk on until the name on the screen changes.",
        ["teleports"] = "Stand at a waystone and touch it. You need two that know each other.",
        ["bought_land"] = "Aldous sells it, a piece at a time.", ["land"] = "Aldous sells it, a piece at a time.",
        ["treasure"] = "Chests stand in the rooms of castles and crypts. (Some of them bite.)",
        ["bloomed"] = "The bloom staff does it, or an elixir of growth.",
        ["brewed"] = "In a witch's cauldron. Baba Yaga sells you one.", ["drank"] = "Take the bottle in your hand and drink.",
        ["swim_seconds"] = "Walk into a lake until you float.", ["dives"] = "While you're swimming.",
        ["roasted"] = "Meat on a roasting stick, by a campfire. Take it off when it's golden, and before it's black.",
        ["song"] = "With a guitar in your hand.", ["spun"] = "Any superpower will do. You learn one with a spark, on the page of superpowers (P); your second level brings the first.",
        ["smelted"] = "In a furnace, from ore and coal.", ["woods"] = "Pines, birches, oaks or maples: any of them will do.",
        [Achievements.Kings] = "He sits on his throne in a castle. Every castle has one of its own, and one that has fallen stays down.",
        [Achievements.CastleChests] = "It stands in the last room, behind whatever sleeps there.", [Achievements.CryptChests] = "It stands in the last room, behind whatever sleeps there.",
        [Achievements.Monsters] = "After dark they come by themselves. Castles and crypts are never empty.",
        [Achievements.Champions] = "One in a few comes out red and twice as tough. That's a champion.",
        [Achievements.Hunted] = "Deer, boar, rabbits, ducks: go slowly, or take a bow.",
        [Achievements.Spells] = "With a staff in your hand, for as long as there's mana.",
        [Achievements.LovedGifts] = "What each of them loves stands on their page under People, as far as you know it. Everybody knows something about somebody else.",
        [Achievements.Heard] = "Say 'Talk' and ask something you haven't asked yet. New things have a star.",
        [Achievements.HiddenFound] = "What people ask you to look for out in the valley.",
    };

    static string? OfDeed(GameState s, string key)
    {
        if (How.TryGetValue(key, out var how)) return key is "in:castle" or "in:crypt" ? how + " " + NearestRuin(s, key == "in:castle" ? BuildingKind.Castle : BuildingKind.Crypt) : key == "fished" ? how + Rod(s) : how;
        int colon = key.IndexOf(':');
        if (colon < 0) return null;
        string what = key[..colon], of = key[(colon + 1)..];
        switch (what)
        {
            case "land":
                return Hearsay.LandAt(s, Enum.Parse<Biome>(of)) is { } way ? $"The nearest is {way}." : "Nobody has seen one yet. Walk on past the end of the known valley, east or west.";
            case "hunted":
                return Plain.GetValueOrDefault(of + "_meat") ?? Plain.GetValueOrDefault(of == "deer" ? "venison" : "game_meat");
            case "emote":
                return "Open the action wheel, and pick it. Stand close by if it's for somebody.";
            case "ate" or "drank" or "made" or "crop" or "fish" or "ore" or "forage" or "collected" or "placed" when ItemDb.Exists(of):
                return SourceOf(s, of).FirstOrDefault();
            default:
                return null;
        }
    }

    static string NearestRuin(GameState s, BuildingKind kind) =>
        Hearsay.Ruin(s, kind) is { } b ? $"The nearest is {Hearsay.Way(s, b.Door.X)}." : "There's none in the valley as far as you know it: walk on, east or west.";

    /// <summary>Where a beast is met, and how it's beaten.</summary>
    static IEnumerable<string> OfBeast(GameState s, string key)
    {
        if (Bestiary.All.FirstOrDefault(b => b.Counter == key) is not { } page) yield break;
        yield return Monsters.IsVaultBoss(page.Kind) ? WhereSleeps(s, page.Kind) : page.Where;
        yield return page.Fight;
    }

    /// <summary>Which of the valley's castles and crypts one of the great ones sleeps in.</summary>
    static string WhereSleeps(GameState s, MonsterKind kind)
    {
        var at = Hearsay.Nearest(s, b => b.Kind is BuildingKind.Castle or BuildingKind.Crypt && Monsters.VaultBoss(b.Id) == kind && !s.BossesBeaten.Contains(b.Id));
        return at == null ? "It sleeps in the last room of a castle or a crypt, but none that you know of. Walk on past the end of the known valley."
            : $"One sleeps in the last room of the {(at.Kind == BuildingKind.Castle ? "castle" : "crypt")} {Hearsay.Way(s, at.Door.X)}.";
    }

    static string? OfBeing(GameState s, string key)
    {
        int colon = key.IndexOf(':');
        string what = colon < 0 ? key : key[..colon], of = colon < 0 ? "" : key[(colon + 1)..];
        return what switch
        {
            "level" => "Everything you do teaches you something, and quests most of all.",
            "learned" => "With skill points, on the level-up page.",
            "hearts" or "friends" => "Talk with people every day, do things for them, and give them what they love, twice a week at most.",
            "animals" => "A coop or a barn first, and then somebody to live in it.",
            "waystones" => "Set them up out in the valley, wherever you'd like to be again.",
            "clothes" => "From merchants, from chests, and off your own loom.",
            "growing" => of.Length == 0 ? "All at once, on your own land. Sprinklers help." : SourceOf(s, of).FirstOrDefault(),
            "stands" => SourceOf(s, of).FirstOrDefault(),
            "tool" or "weapon" => "Make it at a workbench, or buy it from Dorran when his forge has come that far.",
            "beasts" => "Every kind you've beaten once has its page filled in.",
            _ => null,
        };
    }

    // ───────────────────────── Things hidden ─────────────────────────

    static IEnumerable<string> OfHunt(GameState s, Goal g, QuestRun? run, int i)
    {
        var hunt = g.Hunt!;
        string land = LandWords(g.Key), look = MarkWords(hunt.Mark);
        if (run == null) yield return $"It's hidden {land}. Look for {look}.";
        else if (SpotOf(run, i) is { } at)
        {
            yield return $"It's {land}, {Hearsay.Way(s, at.X)}. Look for {look}: it glints when you're near, and there's a ring on your map round where it must be.";
        }
        else if (Have0(run, i) < g.Count) yield return $"It must be {land}, and there's none in the valley as far as you know it. Walk on, east or west, and more of it will open up.";
        if (g.Count > 1) yield return "There's more than one place. When you've found the first, you'll know where to look for the next.";
        if (hunt.Boss is { } boss && Bestiary.All.FirstOrDefault(b => b.Kind == boss) is { } page)
        {
            yield return $"{(page.Name.StartsWith("The ") ? page.Name : "The " + page.Name)} sleeps there, and looking wakes it.";
            yield return page.Fight;
            yield return "Go by day, eat first, and take more food with you. If it's too much for you, run: it'll be back in its place when you are.";
        }
        else if (hunt.Guards is { } guards) yield return $"You may not be the only one there. {Bestiary.All.First(b => b.Kind == guards.Kind).Fight}";
    }

    static int Have0(QuestRun run, int i) => i < run.Have.Length ? run.Have[i] : 0;
}
