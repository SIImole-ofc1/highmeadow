namespace Highmeadow.Core;

/// <summary>What happened as the result of an action, so the game can play sounds and effects.</summary>
public enum Fx
{
    Till, Water, Chop, TreeFall, StumpBreak, Mine, RockBreak, Cut, Plant, Harvest, Pickup, Refill, Fail, Ship, Eat, Buy, Pet, Message,
    Place, Remove, Craft, Build, Collect, Gate, Catch, Wear, Ore, Talk, Sell, Land, Snowman, Twinkle, Spray, Stow, Tread, Loot,
    /// <summary>XP earned (Amount) at a tile, or at the farmer when X and Y are both 0.</summary>
    Xp,
    /// <summary>The farmer reached a new level (Amount).</summary>
    LevelUp,
    /// <summary>A bloom spell grew the crop on this patch.</summary>
    Bloom,
    /// <summary>The farmer stops at something a friend gave them (ItemId).</summary>
    Keepsake,
    /// <summary>Wheat goes into the windmill's hopper.</summary>
    Mill,
    /// <summary>The farmer gets into the hot spring.</summary>
    Soak,
    /// <summary>Ore and coal go into a furnace.</summary>
    Stoke,
}

public readonly record struct GameEvent(Fx Kind, int X, int Y, string? Text = null, string? ItemId = null, int Amount = 0);

/// <summary>What pressing E did. Mimic: a mimic chest was opened, and is now a monster for the scene to bring to life.</summary>
public enum InteractResult { None, Handled, OpenShop, AskSleep, OpenChest, OpenCrafting, OpenWardrobe, Enter, Exit, Sit, OpenWaystones, Mimic, PetCat, DoUp, AskLoft, OpenFurnace, OpenStables }

/// <summary>
/// Everything that gets saved: the valley and the houses, the backpack, the calendar,
/// the farmer's look and stats, the animals, and today's merchant.
/// </summary>
public sealed partial class GameState
{
    public const float ToolEnergy = 2f;
    /// <summary>Points of health in one heart.</summary>
    public const int HeartHp = 10;
    public const int StallOpens = 8 * 60;
    public const int StallCloses = 18 * 60;

    /// <summary>The map the farmer is on right now: the valley, or the inside of a house.</summary>
    public World World { get; private set; }

    public World Outdoors { get; }
    public Dictionary<int, World> Interiors { get; } = new();

    public Inventory Inventory { get; } = new();
    public GameClock Clock { get; } = new();

    public string Name { get; set; } = "Highmeadow";
    public int Seed { get; set; }
    public int Gold { get; set; }
    public float Energy { get; set; }
    public int MaxEnergy { get; set; } = 100;
    /// <summary>Health, ten points to a heart. Night monsters take it; food and sleep give it back.</summary>
    public int Health { get; set; }
    public int MaxHealth { get; set; } = 100;

    /// <summary>What spells are paid with. It fills back up by itself, and all the way overnight.</summary>
    public float Mana { get; set; } = Spells.BaseMana;
    public int MaxMana => Spells.BaseMana + (Has("deep_well") ? 40 : 0) + (int)Bonus(Boost.MaxMana);

    /// <summary>Patches a bloom spell has already grown today (each crop only once a day).</summary>
    public HashSet<int> BloomedToday { get; } = new();
    public int Water { get; set; }
    public int CanCapacity { get; set; } = 40;
    public Weather Weather { get; set; } = Weather.Sunny;
    public List<ItemStack> Shipped { get; } = new();
    public int GoatHearts { get; set; }
    public bool GoatPettedToday { get; set; }

    public Appearance Look { get; set; } = new();
    public HashSet<string> OwnedClothes { get; } = new();

    /// <summary>
    /// Puts things down on the ground at (x, y), in pixels. Past the most a map keeps, the oldest
    /// thing lying about goes to the shipping bin rather than vanishing.
    /// </summary>
    public GroundDrop Drop(string id, int count, float x, float y)
    {
        var d = new GroundDrop { Id = id, Count = count, X = x, Y = y };
        var where = World;
        if (World.IsShop && Inside is { } shop)
        {
            // A shop's floor isn't kept: it goes outside its door.
            where = Outdoors;
            (d.X, d.Y) = (shop.DoorFront.X * World.Tile + 8, shop.DoorFront.Y * World.Tile + 14);
        }
        where.Drops.Add(d);
        while (where.Drops.Count > World.MaxDrops)
        {
            var old = where.Drops[0];
            Shipped.Add(new ItemStack(old.Id, old.Count));
            where.Drops.RemoveAt(0);
        }
        Bump("dropped", count);
        return d;
    }

    /// <summary>Picks up as much of a dropped stack as fits in the bag. Returns how many were taken.</summary>
    public int PickUp(GroundDrop d)
    {
        int left = Inventory.Add(d.Id, d.Count);
        int took = d.Count - left;
        d.Count = left;
        if (left <= 0) World.Drops.Remove(d);
        return took;
    }

    /// <summary>Items starred in the backpack: they sit round the outside of the action wheel.</summary>
    public List<string> Favourites { get; } = new();
    public const int MaxFavourites = 8;

    /// <summary>Stars or unstars an item. Returns false if eight are starred already.</summary>
    public bool ToggleFavourite(string itemId)
    {
        if (Favourites.Remove(itemId)) return true;
        if (Favourites.Count >= MaxFavourites) return false;
        Favourites.Add(itemId);
        return true;
    }
    public List<Animal> Animals { get; } = new();
    /// <summary>This farmer's cats and dogs, and their horses; and which horse comes when it's whistled for.</summary>
    public List<Pet> Pets { get; } = new();
    public List<Steed> Steeds { get; } = new();
    public int SteedNow { get; set; }
    /// <summary>The horse the farmer's on just now: what it wears keeps off some of a blow.</summary>
    public Steed? Mounted { get; set; }

    /// <summary>In a friend's world: whose farm the animals belong to (only they buy more). Null at home.</summary>
    public string? AnimalsKeptBy { get; set; }
    public List<Villager> Villagers { get; } = new();

    /// <summary>Bruno at his stand and Baba Yaga by her cauldron: they have no house of their own in the village, but they're friends to be made like everybody else.</summary>
    public IReadOnlyList<Villager> Loners { get; } = VillagerDb.MakeLoners();

    /// <summary>The merchants of the road, who remember what they've told (see <see cref="VillagerDb.MakeRoadFolk"/>).</summary>
    public IReadOnlyList<Villager> RoadFolk { get; } = VillagerDb.MakeRoadFolk();

    /// <summary>Everybody there is to be friends with.</summary>
    public IEnumerable<Villager> Everybody => Villagers.Concat(Loners);

    /// <summary>One of the farmer's village by who they are ("hanne", "bruno", "witch"), or null.</summary>
    public Villager? Somebody(string folk) => Loners.FirstOrDefault(v => v.Folk == folk) ?? Villagers.FirstOrDefault(v => v.Folk == folk);
    public MerchantVisit? Merchant { get; set; }

    /// <summary>Whoever drives the wagon that's here today, as somebody to talk with.</summary>
    public Villager? Driver => Merchant is not { } visit ? null
        : RoadFolk.FirstOrDefault(v => v.Name == visit.Name) ?? (_stranger?.Name == visit.Name ? _stranger : _stranger = VillagerDb.OnTheRoad(visit.Name));
    Villager? _stranger;
    public int DaysSinceMerchant { get; set; }
    public int FishCaught { get; set; }
    public int SlimesDefeated { get; set; }
    public int TotalEarned { get; set; }
    public int LandBought { get; set; }

    /// <summary>Gold given towards each of the village's works, by id (see <see cref="VillageWorks"/>).</summary>
    public Dictionary<string, int> Works { get; set; } = new();
    /// <summary>Whose statue stands on the square: the farmer who paid the last of it.</summary>
    public Appearance? StatueOf { get; set; }
    public string StatueName { get; set; } = "";
    public int SnowmanCheerDay { get; set; }   // the day a snowman last cheered you up
    public int PresentYear { get; set; }       // the year you last found a present under the tree

    /// <summary>Running counts for achievements: crops harvested, trees felled, times sat down.</summary>
    public Dictionary<string, int> Counters { get; } = new();
    /// <summary>The achievements reached in this world, with the day each was reached.</summary>
    public Dictionary<string, int> Achieved { get; } = new();
    /// <summary>The villages and kinds of land the farmer has walked through.</summary>
    public HashSet<string> Visited { get; } = new();

    /// <summary>The waystones standing in the valley, with their names and stars.</summary>
    public List<Waystone> Waystones { get; } = new();

    public int Counter(string key) => Counters.TryGetValue(key, out var n) ? n : 0;
    /// <param name="what">Which one it was (the crop, the fish, the person), for quests that ask for different ones.</param>
    public void Bump(string key, int by = 1, string? what = null)
    {
        Counters[key] = Counter(key) + by;
        Bonds.Deed(this, key, by); // somebody may be glad to hear of it
        Courting.Deed(this, key, what);
        Quests.Note(this, key, by, what);
    }

    /// <summary>Something that only the quests count: a step walked, a somersault, a dish eaten.</summary>
    public void Signal(string key, int by = 1, string? what = null)
    {
        Quests.Note(this, key, by, what);
        Courting.Deed(this, key, what);
    }

    /// <summary>Things done that matter to somebody the farmer could fall in love with, and not been shown yet.</summary>
    public Queue<(Villager Who, CourtStep Step)> CourtSteps { get; } = new();

    /// <summary>Quests that have come a step further (or been put back) and not been shown yet: whose, which, and which of its goals.</summary>
    public Queue<(Villager Who, Quest What, int Goal)> QuestSteps { get; } = new();
    /// <summary>What has been found for quests and not been shown yet.</summary>
    public Queue<QuestFind> QuestFinds { get; } = new();
    /// <summary>What came of something that happened by the way: the scene shows it with the next lot.</summary>
    public List<GameEvent> LateEvents { get; } = new();

    // ───────────────────────── Friendships ─────────────────────────

    Dictionary<Boost, float>? _friendGains;
    /// <summary>Hearts won and not told about yet: who, and how many they have now. The scene shows them when there's a quiet moment.</summary>
    public Queue<(Villager Who, int Hearts)> NewHearts { get; } = new();

    /// <summary>Makes somebody a better friend, or a worse one. (Everything that changes a friendship goes through here.)</summary>
    public void Befriend(Villager v, int points)
    {
        if (v.Passing) return;
        int before = v.Hearts;
        v.Friendship = Math.Clamp(v.Friendship + points, 0, 100);
        if (v.Hearts == before) return;
        _friendGains = null;
        if (v.Hearts > before) NewHearts.Enqueue((v, v.Hearts));
    }

    /// <summary>Works out again what friends do for the farmer (after loading a game).</summary>
    public void RefreshFriends() => _friendGains = null;

    /// <summary>What the home village's friends add to a boost.</summary>
    public float FriendBonus(Boost b) => (_friendGains ??= Bonds.Gains(this)).GetValueOrDefault(b);

    /// <summary>Randomness for today's actions. Re-seeded each morning so a day replays the same way.</summary>
    public Random Rng { get; private set; }

    public GameState(World world, int seed)
    {
        World = world;
        Outdoors = world;
        Seed = seed;
        Rng = new Random(seed);
    }

    public static GameState NewGame(int seed, string name = "Highmeadow", Appearance? look = null, WorldRules? rules = null)
    {
        rules = rules?.Clone() ?? new WorldRules();
        var s = new GameState(WorldGen.Create(seed, rules.HouseRegion, rules.Lands, rules), seed) { Name = name };
        s.Clock.Season = rules.StartSeason;
        rules.StartDay = s.Clock.TotalDays;
        s.GiveStarterKit(rules, look);
        s.Villagers.AddRange(VillagerDb.Create(s.Outdoors, seed));
        HouseGrowth.Settle(s);
        Core.Waystones.PlaceHome(s);
        if (rules.StartSeason != Season.Spring) DayCycle.ApplySeasonDecor(s);
        s.ReseedRng();
        return s;
    }

    /// <summary>
    /// What a new farmer starts with: the world's starting gold, full energy and hearts, their clothes and
    /// the starter tools, seeds, torches and cocoa. Also used for a friend's new farmer in multiplayer.
    /// </summary>
    public void GiveStarterKit(WorldRules rules, Appearance? look)
    {
        Rules = rules;
        Gold = rules.StartGold;
        Energy = 100;
        Health = 100;
        Water = 40;
        if (rules.Creative) Gold = Math.Max(Gold, Creative.Gold);
        if (look != null) Look = look.Clone();
        foreach (var slot in Enum.GetValues<ClothingSlot>())
            if (Look.Worn(slot) is { Length: > 0 } c) OwnedClothes.Add(c);
        Bump("accessories");

        foreach (var id in new[] { "hoe", "watering_can", "axe", "pickaxe", "scythe", "wooden_sword" })
            Inventory.Add(rules.HandyStart && id == "hoe" ? "copper_hoe" : id, 1);
        var (seeds, count) = WorldRules.StarterSeeds(rules.StartSeason);
        Inventory.Add(seeds, count);
        Inventory.Add("torch", 5); // into the torch box
        Bump("torchbox");
        Inventory.Add("hot_cocoa", 2);
        if (rules.HandyStart)
        {
            Inventory.Add("wood", 30);
            Inventory.Add("stone", 30);
        }
    }

    /// <summary>The choices made when this world began: its season, gold, difficulty and what fainting costs.</summary>
    public WorldRules Rules
    {
        get => _rules;
        set
        {
            _rules = value;
            Clock.Pace = value.ClockPace;
            Inventory.Endless = value.Creative;
            if (value.Creative) Gold = Math.Max(Gold, Creative.Gold);
        }
    }
    WorldRules _rules = new();

    /// <summary>A creative world: everything is free and never runs out (see <see cref="Cheats"/>).</summary>
    public bool IsCreative => _rules.Creative;

    /// <summary>The cheat window's switches, for a creative world.</summary>
    public Cheats Cheats { get; set; } = new();

    /// <summary>How many days this world has run, counting the first as 1, whatever season it began in.</summary>
    public int DaysPlayed => Math.Max(1, Clock.TotalDays - Rules.StartDay + 1);

    public void ReseedRng() => Rng = new Random(Seeds.Mix(Seed, Clock.TotalDays, 7919));

    /// <summary>
    /// The endless valley: when the farmer comes near an end of the map, another stretch grows there,
    /// and any villages in it get their villagers. Returns true if the valley grew.
    /// </summary>
    public bool GrowValleyNear(int x)
    {
        var w = Outdoors;
        if (!CanGrow(w)) return false;
        bool grew = false;
        for (int i = 0; i < 4 && x > w.Width - WorldGen.GrowWithin; i++, grew = true) GrowValley(east: true);
        for (int i = 0; i < 4 && x < w.MinX + WorldGen.GrowWithin; i++, grew = true) GrowValley(east: false);
        return grew;
    }

    /// <summary>
    /// Only a generated valley grows: maps from before version 1.0.7 have no road or villages to
    /// carry on from, so they keep their size.
    /// </summary>
    public static bool CanGrow(World w) =>
        w.Layout is { Villages.Count: > 0 } && w.Height == WorldGen.Height && w.Horizon == WorldGen.Horizon;

    /// <summary>
    /// Multiplayer: a friend's copy grows the valley only when the host's did, the same stretches in the
    /// same order, so buildings and villagers get the same ids.
    /// </summary>
    public void GrowValleyAsHost(bool east, int times = 1)
    {
        if (!CanGrow(Outdoors)) return;
        for (int i = 0; i < times; i++) GrowValley(east);
    }

    void GrowValley(bool east)
    {
        var sites = WorldGen.Extend(Outdoors, Seed, east);
        var newcomers = VillagerDb.ForNewVillages(sites, Seed, Villagers);
        Villagers.AddRange(newcomers);
        ShopGrowth.Settle(this, newcomers);
        HouseGrowth.Settle(this);
    }

    public ItemDef? SelectedItem => Inventory.SelectedStack?.Def;

    /// <summary>Just loaded from a version before the farmer's house stood in the village: it has moved there (not saved; the play scene tells the farmer).</summary>
    public bool MovedIn { get; set; }

    public bool StallOpen => Clock.Minutes >= StallOpens && Clock.Minutes < StallCloses;

    public bool MerchantHere => Merchant != null && Clock.Minutes >= MerchantVisit.Arrives && Clock.Minutes < MerchantVisit.Leaves;

    void Spend(float energy)
    {
        if (IsCreative) return;
        Energy = Math.Max(0, Energy - energy * Rules.Tiring * (1 - Capped(Boost.EnergySaver, 0.5f)));
    }

    // ───────────────────────── Going in and out ─────────────────────────

    /// <summary>The building whose room the farmer is in, or null outdoors.</summary>
    public Building? Inside => World.IsInterior ? Outdoors.BuildingById(World.BuildingId) : null;

    /// <summary>The castles and crypts whose stone golem has been toppled: it doesn't come back.</summary>
    public HashSet<int> BossesBeaten { get; } = new();

    /// <summary>The world's summoning items that somebody holds, or whose boss is up, by item (see <see cref="Summons"/>).</summary>
    public Dictionary<string, SummonRecord> SummonLocks { get; } = new();

    /// <summary>Who this game's farmer is to the world, for the summoning items: a friend's id, or "" for the host's own.</summary>
    public string FarmerId { get; set; } = "";
    public string FarmerName { get; set; } = "";

    public World InteriorOf(Building b)
    {
        // (A shop that has grown since is furnished again, once nobody's in it.)
        if (!Interiors.TryGetValue(b.Id, out var room) || room.IsShop && World != room && ShopKeeperOf(b) is { } grown && ShopGrowth.Rank(grown) != room.ShopRank)
        {
            room = ShopKeeperOf(b) is { } keeper ? ShopRooms.Create(b, keeper.Role, ShopGrowth.Rank(keeper)) : WorldGen.CreateInterior(b);
            Interiors[b.Id] = room;
        }
        return room;
    }

    /// <summary>Whose shop a building is, or null if it isn't one.</summary>
    public Villager? ShopKeeperOf(Building b) =>
        b.Kind == BuildingKind.VillagerHouse ? Villagers.FirstOrDefault(v => v.HomeId == b.Id && v.KeepsShop) : null;

    /// <summary>Whether a building has an inside to go into: the farm's own, a castle, a crypt, a village shop or the home of somebody who can be courted.</summary>
    public bool CanGoInto(Building b) => b.HasInterior || ShopKeeperOf(b) != null || HostessOf(b) != null;

    public void Enter(Building b) => World = InteriorOf(b);

    readonly Dictionary<int, World> _homes = new();

    /// <summary>Whose home a building is, if it's one of those the farmer may be asked into.</summary>
    public Villager? HostessOf(Building b) =>
        b.Kind == BuildingKind.VillagerHouse ? Villagers.FirstOrDefault(v => v.HomeId == b.Id && HomeRooms.Has(v)) : null;

    /// <summary>In at the door of somebody's home, rather than of the shop under it.</summary>
    public void Visit(Building b, Villager who)
    {
        if (!_homes.TryGetValue(b.Id, out var room)) _homes[b.Id] = room = HomeRooms.Create(b, who.Folk!);
        World = room;
    }

    /// <summary>The pillow end of a bed: what's said about the bed.</summary>
    string? FittingBelow(int x, int y) => World.InBounds(x, y + 1) && ShopRooms.FittingAt(World, x, y + 1) is { Id: "home_bed" } f ? HomeRooms.Look(World, f.Id, Rng) : null;

    public void GoOutside() => World = Outdoors;

    // ───────────────────────── Using the held item ─────────────────────────

    /// <summary>
    /// Uses the held item on a tile. Returns true when the farmer swings a tool
    /// (so the game can animate it), even if nothing was hit.
    /// </summary>
    public bool UseSelected(int x, int y, List<GameEvent> ev)
    {
        var def = SelectedItem;
        if (def == null) return false;

        switch (def.Kind)
        {
            case ItemKind.Tool:
                return UseTool(def, x, y, ev);
            case ItemKind.Weapon:
                return true;
            case ItemKind.Seed:
                Plant(def, x, y, ev);
                return false;
            case ItemKind.Placeable:
                Place(def, x, y, ev);
                return false;
            case ItemKind.Heirloom:
                UseHeirloom(def, x, y, ev);
                return false;
            default:
                if (Witchcraft.Potion(def.Id) is { } potion) Drink(def, potion, x, y, ev);
                else if (def.Edible) Eat(def, ev);
                else if (def.Sellable) ev.Add(new(Fx.Message, x, y, $"Sell {def.Name} to Tobiah at the market stand, down the road in the village."));
                return false;
        }
    }

    bool UseTool(ItemDef tool, int x, int y, List<GameEvent> ev)
    {
        if (tool.Tool == ToolType.FishingRod) return false;
        if (tool.Tool != ToolType.Scythe && tool.Tool != ToolType.WateringCan && Energy < 1f)
        {
            ev.Add(new(Fx.Fail, x, y, "You're too tired. Have a snack or head to bed."));
            return false;
        }
        if (!World.InBounds(x, y)) return true;

        switch (tool.Tool)
        {
            case ToolType.WateringCan when tool.Enchant == Enchant.Rain: RainOn(x, y, 1, ev, fromCan: true); break;
            case ToolType.Hoe: UseHoe(tool, x, y, ev); break;
            case ToolType.WateringCan: UseWateringCan(tool.Tier, x, y, ev); break;
            case ToolType.Axe or ToolType.Pickaxe when tool.Enchant == Enchant.Twin: BothSides(tool, x, y, ev); break;
            case ToolType.Scythe when tool.Enchant == Enchant.Reap: Reap(x, y, ev); break;
            case ToolType.Axe: UseAxe(tool.Tier, x, y, ev, tool.Enchant == Enchant.OneBlow); break;
            case ToolType.Pickaxe when tool.Enchant == Enchant.Ring: BreakRound(tool.Tier, x, y, ev); break;
            case ToolType.Pickaxe: UsePickaxe(tool.Tier, x, y, ev, tool.Enchant == Enchant.OneBlow, gems: tool.Enchant == Enchant.OneBlow); break;
            case ToolType.Scythe: UseScythe(tool.Enchant == Enchant.Gale ? 6 : tool.Tier, x, y, ev); break;
        }
        return true;
    }

    // ───────────────────────── Witchcraft ─────────────────────────

    /// <summary>
    /// Waters every dry patch within reach of (x, y) for nothing: the Rain Can (reach 1, the square of
    /// nine, a little energy) and Rain in a Bottle (reach 5). Returns how many patches got wet.
    /// </summary>
    int RainOn(int x, int y, int reach, List<GameEvent> ev, bool fromCan = false)
    {
        if (fromCan && Energy < 1f)
        {
            ev.Add(new(Fx.Fail, x, y, "You're too tired. Have a snack or head to bed."));
            return 0;
        }
        int wet = 0;
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                int tx = x + dx, ty = y + dy;
                if (!World.InBounds(tx, ty) || !NeedsWater(tx, ty)) continue;
                World.Watered[World.Idx(tx, ty)] = true;
                ev.Add(new(Fx.Water, tx, ty));
                wet++;
            }
        if (fromCan && wet > 0 && !Has("swift_can")) Spend(1);
        return wet;
    }

    /// <summary>The minute of the calendar, for potions wearing off.</summary>
    public int Now => Clock.TotalDays * 1440 + Clock.Minutes;

    /// <summary>The potions working on the farmer now, and how long each has left.</summary>
    public List<Brew> Brews { get; } = new();

    /// <summary>A boost's total from the potions still working.</summary>
    public float BrewBonus(Boost b)
    {
        float sum = 0;
        int now = Now;
        foreach (var brew in Brews)
            if (brew.Boost == b && brew.Until > now) sum += brew.Amount;
        return sum;
    }

    /// <summary>Minutes left on a potion, 0 when it has worn off.</summary>
    public int BrewLeft(string potion) => Math.Max(0, Brews.Where(b => b.Potion == potion).Select(b => b.Until).DefaultIfEmpty(0).Max() - Now);

    /// <summary>Forgets the potions that have worn off.</summary>
    public void PruneBrews()
    {
        int now = Now;
        Brews.RemoveAll(b => b.Until <= now);
    }

    /// <summary>Drinks a potion from the hotbar: a boost for some hours, or its spell at once at (x, y).</summary>
    void Brewing(PotionDef potion)
    {
        PruneBrews();
        Brews.RemoveAll(b => b.Potion == potion.Id); // another one starts the clock again
        int until = Now + potion.Minutes;
        foreach (var (boost, amount) in potion.Boosts)
            Brews.Add(new Brew { Potion = potion.Id, Boost = boost, Amount = amount, Until = until });
    }

    void Drink(ItemDef def, PotionDef potion, int x, int y, List<GameEvent> ev)
    {
        string said;
        switch (potion.Instant)
        {
            case Witchcraft.Grow:
            {
                int grown = 0;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                        if (World.InBounds(x + dx, y + dy) && World.CropAt(x + dx, y + dy) is { Dead: false, IsMature: false } crop)
                        {
                            int stage = crop.Stage;
                            crop.DaysInStage = Math.Max(crop.DaysInStage, crop.Def.StageDays[crop.Stage] - 1);
                            crop.Grow();
                            grown++;
                            ev.Add(new(Fx.Twinkle, x + dx, y + dy));
                        }
                if (grown == 0)
                {
                    ev.Add(new(Fx.Fail, x, y, "Nothing growing here. Drink it in the middle of your crops."));
                    return;
                }
                said = $"Drank the {def.Name}. {grown} crop{(grown == 1 ? "" : "s")} shot up!";
                Signal("bloomed", grown);
                break;
            }
            case Witchcraft.Rain:
            {
                int wet = RainOn(x, y, 5, ev);
                if (wet == 0)
                {
                    ev.Add(new(Fx.Fail, x, y, "No dry soil here for the cloud to water."));
                    return;
                }
                said = $"Uncorked the {def.Name}. A little cloud rains on {wet} patch{(wet == 1 ? "" : "es")}.";
                break;
            }
            case Witchcraft.Mend:
                if (Health >= MaxHealth)
                {
                    ev.Add(new(Fx.Message, 0, 0, "You're not hurt. Keep it for a bad day."));
                    return;
                }
                Health = MaxHealth;
                said = $"Drank the {def.Name}. Every heart mended.";
                break;
            default:
            {
                Brewing(potion);
                said = $"Drank the {def.Name}. {potion.Effect}";
                break;
            }
        }
        Inventory.RemoveFromSlot(Inventory.Selected, 1);
        ev.Add(new(Fx.Eat, 0, 0, said, def.Id, 0));
    }

    /// <summary>
    /// A jump came down here. Bare tilled soil (nothing planted, nothing standing on it) is trodden
    /// back into grass. Returns true if it was.
    /// </summary>
    public bool TreadDown(int x, int y, List<GameEvent> ev)
    {
        var w = World;
        if (w.IsInterior || !w.InBounds(x, y) || w.GroundAt(x, y) != Ground.Tilled || !w.IsClear(x, y)) return false;
        w.SetGround(x, y, Ground.Grass);
        w.Watered[w.Idx(x, y)] = false;
        ev.Add(new(Fx.Tread, x, y));
        return true;
    }

    /// <summary>One step the way the farmer faces: down, up, left or right.</summary>
    (int X, int Y) Ahead => Facing switch { 0 => (0, 1), 1 => (0, -1), 2 => (-1, 0), _ => (1, 0) };

    /// <summary>What one stroke with a hoe costs: a better one is lighter work, and the Moonsilver Hoe is none at all.</summary>
    public static float HoeEnergy(ItemDef hoe) => hoe.Enchant == Enchant.Dew ? 0 : ToolEnergy * (1 - 0.15f * Math.Clamp(hoe.Tier, 0, 5));

    /// <summary>How much quicker than a plain one a hoe is swung.</summary>
    public static float HoeSpeed(ItemDef hoe) => 1 + 0.15f * Math.Clamp(hoe.Tier, 0, 5);

    /// <summary>One stroke, one patch, whatever the hoe is made of: the one aimed at. (Better hoes are quicker and lighter, never wider.)</summary>
    void UseHoe(ItemDef hoe, int x, int y, List<GameEvent> ev)
    {
        if (!World.InBounds(x, y)) return;
        var g = World.GroundAt(x, y);
        if (World.IsInterior && !World.IsGreenhouse || !World.IsClear(x, y) || g is not (Ground.Grass or Ground.Path) && !(World.IsGreenhouse && g == Ground.Floor && (x, y) != WorldGen.RoomExit(World))) return;
        if (!World.IsGreenhouse && !World.Layout.Owns(x, y))
        {
            ev.Add(new(Fx.Fail, x, y, "This isn't your land. A village elder can sell you a plot."));
            return;
        }
        World.SetGround(x, y, Ground.Tilled);
        if (Weather == Weather.Rain && !World.IsInterior || hoe.Enchant == Enchant.Dew) World.Watered[World.Idx(x, y)] = true;
        Spend(HoeEnergy(hoe));
        ev.Add(new(Fx.Till, x, y));
    }

    void UseWateringCan(int tier, int x, int y, List<GameEvent> ev)
    {
        if (CanRefillAt(x, y))
        {
            Refill(x, y, ev);
            return;
        }
        // Each patch of soil is watered once a day: watered soil and plain ground cost nothing.
        if (!NeedsWater(x, y)) return;
        if (Water <= 0)
        {
            ev.Add(new(Fx.Fail, x, y, "The watering can is empty. Refill it at the well or any water."));
            return;
        }
        if (Energy < 1f)
        {
            ev.Add(new(Fx.Fail, x, y, "You're too tired. Have a snack or head to bed."));
            return;
        }
        if (!IsCreative) Water--;
        if (!Has("swift_can")) Spend(1);
        World.Watered[World.Idx(x, y)] = true;
        ev.Add(new(Fx.Water, x, y));
        var more = new List<(int, int)>();
        // The wide can waters the soil either side of the target too, across the way the farmer faces.
        if (Has("wide_can")) more.AddRange(Facing >= 2 ? new[] { (x, y - 1), (x, y + 1) } : new[] { (x - 1, y), (x + 1, y) });
        // A bigger can pours on along the row, the way the farmer faces.
        var (dx, dy) = Ahead;
        for (int i = 1; i <= tier; i++) more.Add((x + dx * i, y + dy * i));
        foreach (var (sx, sy) in more)
        {
            if (Water <= 0 || !NeedsWater(sx, sy)) continue;
            if (!IsCreative) Water--;
            World.Watered[World.Idx(sx, sy)] = true;
            ev.Add(new(Fx.Water, sx, sy));
        }
    }

    /// <summary>How far away, in tiles, the farmer can work and interact.</summary>
    public const int Reach = 4;

    /// <summary>Dry tilled soil (or a thirsty golden turnip): the only ground the watering can pours on.</summary>
    public bool NeedsWater(int x, int y) =>
        (!World.IsInterior || World.IsGreenhouse) && World.InBounds(x, y) && World.Drinks(World.Idx(x, y)) && !World.Watered[World.Idx(x, y)];

    /// <summary>Water or the well, where the watering can fills up.</summary>
    public bool CanRefillAt(int x, int y) =>
        World.GroundAt(x, y) == Ground.Water || World.BuildingAt(x, y)?.Kind == BuildingKind.Well
        || World.InBounds(x, y) && World.ObjectAt(x, y) is { Type: ObjType.Placed, Item: "rain_barrel" };

    /// <summary>
    /// The dry soil the watering can should go to next when the use button is held: the target
    /// itself if it is dry, otherwise the closest dry patch within reach, crops first. Null when
    /// everything in reach is watered.
    /// </summary>
    public (int X, int Y)? NextDrySoil(int fromX, int fromY, int targetX, int targetY, int reach = Reach)
    {
        if (NeedsWater(targetX, targetY)) return (targetX, targetY);
        (int X, int Y)? best = null;
        float bestScore = float.MaxValue;
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                int x = fromX + dx, y = fromY + dy;
                if (!NeedsWater(x, y)) continue;
                float score = dx * dx + dy * dy + (World.CropAt(x, y) == null ? 40 : 0)
                              + 0.5f * ((x - targetX) * (x - targetX) + (y - targetY) * (y - targetY));
                if (score < bestScore)
                {
                    bestScore = score;
                    best = (x, y);
                }
            }
        return best;
    }

    void Refill(int x, int y, List<GameEvent> ev)
    {
        Water = CanCapacity;
        ev.Add(new(Fx.Refill, x, y, "Watering can filled."));
    }

    void UseAxe(int tier, int x, int y, List<GameEvent> ev, bool oneBlow = false)
    {
        ref var obj = ref World.ObjectAt(x, y);
        bool woodcutter = Has("woodcutter");
        int hit = oneBlow ? 120 : (1 + tier + (woodcutter ? 1 : 0)) * (1 + Lucky(Boost.ToolPower));
        switch (obj.Type)
        {
            case ObjType.Pine:
            case ObjType.Birch:
            case ObjType.Oak:
                Spend(ToolEnergy);
                obj.Hp = (sbyte)Math.Max(0, obj.Hp - hit);
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Chop, x, y));
                    return;
                }
                int wood = (obj.Type == ObjType.Oak ? 8 : 5) + Rng.Next(3) + (woodcutter ? 2 : 0) + Lucky(Boost.WoodYield) * 2;
                if (!Inventory.CanAdd("wood", wood))
                {
                    obj.Hp = 1;
                    ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                    return;
                }
                var kind = obj.Type;
                int variant = obj.Variant;
                obj = WorldObject.Of(ObjType.Stump, kind == ObjType.Birch ? 1 : 0, 3);
                ev.Add(new(Fx.TreeFall, x, y, Amount: (int)kind | variant << 8)); // which tree, and which kind of it
                Give("wood", wood, x, y, ev);
                GainXp(5, x, y, ev);
                if (kind == ObjType.Oak && Rng.NextDouble() < 0.5) Give("hazelnut", 1, x, y, ev);
                return;

            case ObjType.Stump:
            case ObjType.Log:
                Spend(ToolEnergy);
                obj.Hp = (sbyte)Math.Max(0, obj.Hp - hit);
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Chop, x, y));
                    return;
                }
                if (!TryGiveAndClear(ref obj, "wood", (obj.Type == ObjType.Log ? 5 : 2) + (woodcutter ? 1 : 0) + Lucky(Boost.WoodYield), x, y, ev)) return;
                ev.Add(new(Fx.StumpBreak, x, y));
                GainXp(2, x, y, ev);
                return;

            case ObjType.Twig:
            case ObjType.Bush:
            case ObjType.BerryBush:
                Spend(ToolEnergy / 2);
                if (TryGiveAndClear(ref obj, "wood", 1, x, y, ev)) ev.Add(new(Fx.Chop, x, y));
                return;

            case ObjType.Placed:
                PickUpPlaced(x, y, ev);
                return;
        }
    }

    /// <param name="gems">The Star Pickaxe: a gem turns up now and then.</param>
    /// <param name="free">It costs no energy: one of the rocks round the one the masterhammer was swung at.</param>
    void UsePickaxe(int tier, int x, int y, List<GameEvent> ev, bool oneBlow = false, bool gems = false, bool free = false)
    {
        ref var obj = ref World.ObjectAt(x, y);
        int hit = oneBlow ? 120 : (1 + tier) * (1 + Lucky(Boost.ToolPower));
        float effort = free ? 0 : ToolEnergy;
        // The Star Pickaxe turns up a gem now and then from any rock or ore.
        if (gems && obj.Type is ObjType.Rock or ObjType.Boulder or ObjType.Ore && Rng.NextDouble() < 0.15)
        {
            var gem = new[] { "quartz", "amethyst", "topaz", "jade" }[Rng.Next(4)];
            if (ItemDb.Exists(gem) && Inventory.CanAdd(gem, 1)) Give(gem, 1, x, y, ev);
        }
        switch (obj.Type)
        {
            case ObjType.Rock:
                Spend(effort);
                int rockLook = obj.Variant;
                if (TryGiveAndClear(ref obj, "stone", 1 + (Rng.NextDouble() < 0.5 ? 1 : 0) + (Has("miner") ? 1 : 0) + Lucky(Boost.StoneYield), x, y, ev))
                {
                    ev.Add(new(Fx.RockBreak, x, y, Amount: rockLook << 8)); // which rock, for the pieces it breaks into
                    GainXp(2, x, y, ev);
                    if (Rng.NextDouble() < 0.12) Give("coal", 1, x, y, ev);
                }
                return;
            case ObjType.Boulder:
                Spend(effort);
                obj.Hp = (sbyte)Math.Max(0, obj.Hp - hit);
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Mine, x, y));
                    return;
                }
                if (TryGiveAndClear(ref obj, "stone", 6 + Rng.Next(3) + (Has("miner") ? 2 : 0) + Lucky(Boost.StoneYield) * 3, x, y, ev))
                {
                    ev.Add(new(Fx.RockBreak, x, y, Amount: 1));
                    GainXp(5, x, y, ev);
                }
                else obj.Hp = 1;
                return;
            case ObjType.Ore:
            {
                string ore = obj.Item ?? "coal";
                int need = WorldGen.OreTier(ore);
                Spend(effort);
                if (tier < need)
                {
                    ev.Add(new(Fx.Fail, x, y, $"Too hard! You need a {ItemDb.TierName(need).ToLowerInvariant()} pickaxe or better for {ItemDb.Get(ore).Name.ToLowerInvariant()}."));
                    return;
                }
                obj.Hp = (sbyte)Math.Max(0, obj.Hp - hit);
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Mine, x, y));
                    return;
                }
                bool gem = ore == "crystal" || ItemDb.Gems.Contains(ore) || ore == "obsidian";
                int count = gem ? 1 : 1 + Rng.Next(2) + (ore is "copper_ore" or "tin_ore" ? 1 : 0);
                if (Has("miner") && Rng.NextDouble() < 0.35) count++;
                count += Lucky(Boost.OreYield);
                if (!Inventory.CanAdd(ore, count))
                {
                    obj.Hp = 1;
                    ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                    return;
                }
                obj = default;
                World.OreBeds.Add(new OreBed { X = x, Y = y, Ore = ore, Days = WorldGen.OreRegrowDays(ore) });
                ev.Add(new(Fx.Ore, x, y, ItemId: ore));
                Give(ore, count, x, y, ev);
                Give("stone", 1, x, y, ev);
                GainXp(gem ? 6 + WorldGen.OreTier(ore) * 4 : 3 + WorldGen.OreTier(ore) * 2, x, y, ev);
                return;
            }
            case ObjType.Placed:
                PickUpPlaced(x, y, ev);
                return;
        }

        if (World.GroundAt(x, y) != Ground.Tilled) return;
        int i = World.Idx(x, y);
        var crop = World.Crops[i];
        if (crop != null && !crop.Dead) return; // never dig up a living crop by accident
        World.Crops[i] = null;
        World.Watered[i] = false;
        World.SetGround(x, y, Ground.Grass);
        Spend(ToolEnergy);
        ev.Add(new(Fx.Till, x, y));
    }

    /// <summary>Cuts the patch aimed at; the iron scythe sweeps through everything round it too.</summary>
    void UseScythe(int tier, int x, int y, List<GameEvent> ev)
    {
        CutOne(x, y, ev);
        if (tier < 2) return;
        int reach = tier >= 6 ? 3 : tier >= 4 ? 2 : 1; // the Wind Scythe (6) cuts three paces round
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
                if ((dx != 0 || dy != 0) && World.InBounds(x + dx, y + dy)) CutOne(x + dx, y + dy, ev);
    }

    void CutOne(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        switch (obj.Type)
        {
            case ObjType.Weed:
            case ObjType.TallGrass:
            case ObjType.Fern:
            case ObjType.Reed:
                obj = default;
                ev.Add(new(Fx.Cut, x, y));
                if (Rng.NextDouble() < 0.6) Give("fiber", 1, x, y, ev);
                return;
            case ObjType.Flower:
            case ObjType.TallFlower:
            case ObjType.Mushroom:
                obj = default;
                ev.Add(new(Fx.Cut, x, y));
                return;
            case ObjType.Forage:
                PickForage(x, y, ev);
                return;
        }

        var crop = World.CropAt(x, y);
        if (crop == null) return;
        if (crop.Dead)
        {
            World.Crops[World.Idx(x, y)] = null;
            ev.Add(new(Fx.Cut, x, y));
        }
        else if (crop.IsMature)
        {
            Harvest(x, y, ev);
        }
    }

    bool TryGiveAndClear(ref WorldObject obj, string item, int count, int x, int y, List<GameEvent> ev)
    {
        if (!Inventory.CanAdd(item, count))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return false;
        }
        obj = default;
        Give(item, count, x, y, ev);
        return true;
    }

    /// <summary>Puts items in the backpack and reports it.</summary>
    public void Give(string item, int count, int x, int y, List<GameEvent> ev)
    {
        int left = Inventory.Add(item, count);
        int got = count - left;
        if (got > 0) ev.Add(new(Fx.Pickup, x, y, $"+{got} {ItemDb.Get(item).Name}", item, got));
        if (left > 0) ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
    }

    void Plant(ItemDef seed, int x, int y, List<GameEvent> ev)
    {
        var crop = CropDb.Get(seed.CropId!);
        if (World.GroundAt(x, y) != Ground.Tilled || !World.IsClear(x, y)) return;
        // (In winter, anything grows next to a fire.)
        if (!GrowsHere(crop, x, y))
        {
            ev.Add(new(Fx.Fail, x, y, Clock.Season == Season.Winter
                ? $"Too cold for {crop.Name.ToLowerInvariant()}. Plant it near a brazier or a campfire, or grow frost kale."
                : $"{crop.Name} won't grow in {Clock.Season}. It needs {crop.SeasonText}."));
            return;
        }
        Sow(crop, x, y, ev);
        if (Carries(Heirlooms.Satchel)) SowRound(seed, crop, x, y, ev);
    }

    bool CanSow(CropDef crop, int x, int y) => World.GroundAt(x, y) == Ground.Tilled && World.IsClear(x, y) && GrowsHere(crop, x, y);

    /// <summary>One seed out of the hand and into the soil.</summary>
    void Sow(CropDef crop, int x, int y, List<GameEvent> ev)
    {
        World.Crops[World.Idx(x, y)] = new Crop(crop.Id);
        if (Lucky(Boost.SeedSaver) == 0) Inventory.RemoveFromSlot(Inventory.Selected, 1);
        ev.Add(new(Fx.Plant, x, y, ItemId: crop.Id));
        GainXp(FarmXp(1), x, y, ev);
    }

    /// <summary>XP from farm work, with the Seeds path's extra.</summary>
    int FarmXp(int xp) => xp + (int)MathF.Round(xp * Bonus(Boost.FarmXp));

    /// <summary>Eating gives back energy and health. It is turned down only when both are full.</summary>
    void Eat(ItemDef food, List<GameEvent> ev)
    {
        if (food.Mana > 0 && food.Energy == 0)
        {
            if (Mana >= MaxMana)
            {
                ev.Add(new(Fx.Message, 0, 0, "Your mana is already full."));
                return;
            }
            int got = (int)MathF.Ceiling(Math.Min(MaxMana, Mana + food.Mana) - Mana);
            Mana = Math.Min(MaxMana, Mana + food.Mana);
            Inventory.RemoveFromSlot(Inventory.Selected, 1);
            ev.Add(new(Fx.Eat, 0, 0, $"Drank {food.Name}. +{got} mana", food.Id, 0));
            return;
        }
        if (Energy >= MaxEnergy && Health >= MaxHealth && food.Id == "beer")
        {
            // There's always room for a beer.
            Inventory.RemoveFromSlot(Inventory.Selected, 1);
            ev.Add(new(Fx.Eat, 0, 0, "Drank a Beer. Cheers!", food.Id, 0));
            return;
        }
        bool loaf = food.Id == Heirlooms.Loaf;
        if (loaf && SliceEaten)
        {
            ev.Add(new(Fx.Message, 0, 0, "You've had today's slice. Give Old Bertha a night, and there'll be another."));
            return;
        }
        if (Energy >= MaxEnergy && Health >= MaxHealth && ShopGrowth.Treat(food.Id) == null)
        {
            ev.Add(new(Fx.Message, 0, 0, "You're already full of energy, and not hurt."));
            return;
        }
        float hearty = 1 + Bonus(Boost.FoodBoost);
        float gives = food.Energy * hearty;
        int energy = (int)MathF.Ceiling(Math.Min(MaxEnergy, Energy + gives) - Energy);
        int heal = Math.Min(MaxHealth, Health + (int)MathF.Round(food.Heal * hearty)) - Health;
        Energy = Math.Min(MaxEnergy, Energy + gives);
        Health += heal;
        if (loaf) Counters[LoafDay] = Clock.TotalDays + 1;
        else Inventory.RemoveFromSlot(Inventory.Selected, 1);
        var gains = new List<string>();
        if (energy > 0) gains.Add($"+{energy} energy");
        if (heal > 0) gains.Add($"+{HeartsText(heal)}");
        // The finest things do something for a while, too.
        if (ShopGrowth.Treat(food.Id) is { } treat)
        {
            Brewing(treat);
            gains.Add(treat.Effect.TrimEnd('.'));
        }
        ev.Add(new(Fx.Eat, 0, 0, $"{(food.Id == "beer" ? "Drank" : "Ate")} {(loaf ? "a slice of the Endless Loaf" : food.Name)}. {string.Join(", ", gains)}", food.Id, heal));
    }

    /// <summary>"1 heart", "2 hearts", "half a heart", "1.5 hearts".</summary>
    public static string HeartsText(int hp)
    {
        if (hp == HeartHp / 2) return "half a heart";
        float hearts = hp / (float)HeartHp;
        string n = hearts == MathF.Floor(hearts) ? ((int)hearts).ToString() : hearts.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return n + (hearts == 1 ? " heart" : " hearts");
    }

    // ───────────────────────── Placing things ─────────────────────────

    /// <summary>Why the held item can't go on this tile, or null if it can. An empty reason means "just not there".</summary>
    public string? CantPlace(ItemDef def, int x, int y)
    {
        var place = def.Place;
        if (place == null || !World.InBounds(x, y)) return "";
        if (World.IsHome) return "This is her home. Your things go in yours.";
        if (World.IsShop) return "This is somebody's shop. Your things go at home.";
        var g = World.GroundAt(x, y);
        if (place.Where == PlaceWhere.Wall)
        {
            if (!World.IsInterior || g != Ground.Wall || !World.ObjectAt(x, y).IsEmpty) return "That hangs on the back wall of a room.";
            if (!World.IsOwnHouse || Inside is not { } house) return y == 1 ? null : "That hangs on the back wall of a room.";
            // In a house of the farmer's own: on the wall of any of its rooms, wherever there isn't a window.
            if (y is < 1 or >= HomePlans.WallRows || World.GroundAt(x, HomePlans.WallRows) != Ground.Floor) return "That hangs on the back wall of a room.";
            return HomePlans.WindowAt(house, x) == null ? null : "There's a window there. It hangs on a bare piece of wall.";
        }
        if (place.Where == PlaceWhere.Indoors && !World.IsInterior) return $"The {def.Name.ToLowerInvariant()} belongs inside a house.";
        if (place.Where == PlaceWhere.Outdoors && World.IsInterior && !(World.IsGreenhouse && (place.Decor || Irrigation.IsPart(def.Id) || def.Id is "scarecrow" or "fence"))) return $"The {def.Name.ToLowerInvariant()} belongs outside.";
        if (place.Where == PlaceWhere.Water)
            return g == Ground.Water && World.IsClear(x, y) ? null : $"A {def.Name.ToLowerInvariant()} goes on water: a lake, a pond or a river.";
        // Channels and sprinklers can also go on tilled soil, among the crops, and so can what grows there.
        bool soilOk = g == Ground.Tilled && (Irrigation.IsPart(def.Id) || Heirlooms.Grows(def.Id) || def.Id == Heirlooms.Everbloom);
        if (g is not (Ground.Grass or Ground.Path or Ground.Sand or Ground.Floor) && !soilOk) return "";
        if (!World.IsClear(x, y)) return "";
        if (def.Id == Irrigation.Pump && !Irrigation.HasSource(World, x, y)) return World.IsGreenhouse ? "A pump in here has to stand right beside the rain barrel." : "A pump has to stand right beside a lake, a stream or the well.";
        if (World.IsInterior && (x, y) == WorldGen.RoomExit(World)) return "";
        return null;
    }

    string? _shipAsked;

    /// <summary>Sets one torch down on a tile, where it burns all night: from the torch box first, then the bag.</summary>
    public bool PlaceTorch(int x, int y, List<GameEvent> ev)
    {
        int slot = Array.FindIndex(Inventory.Slots, st => st?.Id == Inventory.TorchId);
        if (Inventory.Torch == null && slot < 0)
        {
            ev.Add(new(Fx.Fail, x, y, "You have no torches to set down. Make them by hand from wood and fiber."));
            return false;
        }
        var def = ItemDb.Get(Inventory.TorchId);
        var why = CantPlace(def, x, y);
        if (why != null)
        {
            if (why.Length > 0) ev.Add(new(Fx.Fail, x, y, why));
            return false;
        }
        World.ObjectAt(x, y) = WorldObject.Placed(def.Id);
        if (Inventory.Torch is { } box)
        {
            box.Count--;
            if (box.Count <= 0) Inventory.TorchSlot[0] = null;
        }
        else Inventory.RemoveFromSlot(slot, 1);
        ev.Add(new(Fx.Place, x, y, ItemId: def.Id));
        return true;
    }

    void Place(ItemDef def, int x, int y, List<GameEvent> ev)
    {
        var why = CantPlace(def, x, y);
        if (why != null)
        {
            if (why.Length > 0) ev.Add(new(Fx.Fail, x, y, why));
            return;
        }
        World.ObjectAt(x, y) = WorldObject.Placed(def.Id);
        if (def.Id == "snowman") World.ObjectAt(x, y).Variant = (byte)Rng.Next(3); // a scarf, a hat, or a bucket
        Inventory.RemoveFromSlot(Inventory.Selected, 1);
        ev.Add(new(Fx.Place, x, y, ItemId: def.Id));
        if (Irrigation.IsPart(def.Id)) RefreshIrrigation(ev);
        if (def.Id == Core.Waystones.Id && !World.IsInterior)
        {
            var ws = new Waystone { X = x, Y = y, Name = Core.Waystones.DefaultName(this, x, y) };
            Waystones.Add(ws);
            ev.Add(new(Fx.Message, x, y, $"The {ws.Name} waystone hums awake. Press E at any waystone to travel."));
        }
    }

    /// <summary>
    /// Lets the water find its way after a pump, channel or sprinkler is placed or taken away.
    /// A sprinkler that has just got water gives a first spray, watering its soil there and then.
    /// </summary>
    void RefreshIrrigation(List<GameEvent> ev)
    {
        foreach (var (sx, sy) in Irrigation.Refresh(World))
        {
            int n = Irrigation.WaterAround(World, sx, sy, Irrigation.Reach(World.ObjectAt(sx, sy).Item));
            ev.Add(new(Fx.Spray, sx, sy, Amount: n));
        }
    }

    void PickUpPlaced(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        string item = obj.Item ?? "";
        if (World.IsSomebodys)
        {
            ev.Add(new(Fx.Fail, x, y, World.IsHome ? "That's hers." : "That belongs to the shop."));
            return;
        }
        if (!ItemDb.Exists(item))
        {
            obj = default;
            return;
        }
        int i = World.Idx(x, y);
        if (item == SatchelId)
        {
            ev.Add(new(Fx.Fail, x, y, "Open the satchel (E) to take your things back."));
            return;
        }
        if (item is Dungeons.TreasureChest or Dungeons.Mimic)
        {
            ev.Add(new(Fx.Fail, x, y, "It's bolted to the floor. Open it (E) to see what's inside."));
            return;
        }
        if (VillageWorks.Owns(this, x, y))
        {
            ev.Add(new(Fx.Fail, x, y, "That belongs to the village."));
            return;
        }
        if (item is Dungeons.GoldPile)
        {
            TakeGold(x, y, ev);
            return;
        }
        if (item is Dungeons.BonePile)
        {
            PickBones(x, y, ev);
            return;
        }
        if (item is Dungeons.Cobweb)
        {
            obj = default;
            ev.Add(new(Fx.Cut, x, y));
            return;
        }
        if (item == Bait.Rack && World.Chests.TryGetValue(i, out var hung) && !TakeDownFish(hung, x, y, ev)) return;
        if (item == Smelting.Furnace && !Smelting.Look(World, x, y, Clock).Empty)
        {
            ev.Add(new(Fx.Fail, x, y, "There's something in the fire. Empty the furnace before you move it."));
            return;
        }
        if (item == "chest" && World.Chests.TryGetValue(i, out var slots) && slots.Any(s => s != null))
        {
            ev.Add(new(Fx.Fail, x, y, "Empty the chest before you move it."));
            return;
        }
        if (!Inventory.CanAdd(item, 1))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        obj = default;
        World.Chests.Remove(i);
        Inventory.Add(item, 1);
        ev.Add(new(Fx.Remove, x, y, ItemId: item));
        if (Irrigation.IsPart(item)) RefreshIrrigation(ev);
        if (item == Core.Waystones.Id && !World.IsInterior) Waystones.RemoveAll(w => w.X == x && w.Y == y);
    }

    // ───────────────────────── Waystones ─────────────────────────

    /// <summary>Takes a waystone out of the valley and back into the backpack, from the travel list.</summary>
    public bool RemoveWaystone(Waystone ws, List<GameEvent> ev)
    {
        var w = Outdoors;
        if (!Inventory.CanAdd(Core.Waystones.Id, 1))
        {
            ev.Add(new(Fx.Fail, ws.X, ws.Y, "Your backpack is full."));
            return false;
        }
        if (w.InBounds(ws.X, ws.Y) && w.ObjectAt(ws.X, ws.Y) is { Type: ObjType.Placed, Item: Core.Waystones.Id })
            w.ObjectAt(ws.X, ws.Y) = default;
        Waystones.Remove(ws);
        Inventory.Add(Core.Waystones.Id, 1);
        ev.Add(new(Fx.Message, ws.X, ws.Y, $"The {ws.Name} waystone is back in your backpack."));
        return true;
    }

    // ───────────────────────── Interacting ─────────────────────────

    /// <summary>Whether there's something to sit on at a tile: a bench, a chair, a throne.</summary>
    public static bool IsSeat(World w, int x, int y) => w.InBounds(x, y) && w.ObjectAt(x, y) is var o
        && (o.Type == ObjType.Bench
            || o.Type == ObjType.Placed && o.Item is "chair" or "rocking_chair" or "armchair" or ShopRooms.ChairRight or ShopRooms.ChairLeft or Dungeons.Throne);

    public InteractResult Interact(int x, int y, List<GameEvent> ev)
    {
        if (World.IsInterior && (x, y) == WorldGen.RoomExit(World)) return InteractResult.Exit;

        var b = World.BuildingAt(x, y);
        if (b != null)
        {
            switch (b.Kind)
            {
                case BuildingKind.Cabin:
                case BuildingKind.House:
                case BuildingKind.Castle:
                case BuildingKind.Crypt:
                case BuildingKind.Greenhouse:
                case BuildingKind.Workshop:
                case BuildingKind.Treehouse:
                    return InteractResult.Enter;
                case BuildingKind.Windmill:
                case BuildingKind.FishPond:
                case BuildingKind.HotSpring:
                case BuildingKind.Watchtower:
                    Homestead.Use(this, b, x, y, ev);
                    return InteractResult.Handled;
                case BuildingKind.VillagerHouse:
                    // (A shop's door opens; at anybody else's you can only knock.)
                    if (CanGoInto(b)) return InteractResult.Enter;
                    if (b.ReadyOn > 0)
                    {
                        ev.Add(new(Fx.Message, x, y, $"Mind the ladder! {HouseGrowth.Whose(this, b)} is getting {HouseGrowth.What(b)}. They'll be done {HouseGrowth.When(this, b)}."));
                        return InteractResult.Handled;
                    }
                    string whose = Villagers.FirstOrDefault(v => v.HomeId == b.Id)?.Name is { } n ? $"{n}'s door" : "the door";
                    string[] knocks =
                    {
                        $"You knock on {whose}. Nobody answers, but something smells good in there.",
                        $"You knock on {whose}. A curtain moves, and that's all.",
                        $"You knock on {whose}. \"Just a minute!\" says somebody. It's a long minute.",
                    };
                    ev.Add(new(Fx.Message, x, y, knocks[Rng.Next(knocks.Length)]));
                    return InteractResult.Handled;
                case BuildingKind.WitchHut:
                    ev.Add(new(Fx.Message, x, y, "The hut creaks and shifts on its chicken legs. Baba Yaga keeps her wares out by the cauldron."));
                    return InteractResult.Handled;
                case BuildingKind.HorseStand:
                    return InteractResult.OpenStables;
                case BuildingKind.Stall:
                    if (StallOpen) return InteractResult.OpenShop;
                    ev.Add(new(Fx.Message, x, y, Clock.Minutes < StallOpens
                        ? "Bruno's stall opens at 8:00 am."
                        : "Bruno has gone home. The stall opens again at 8:00 am."));
                    return InteractResult.Handled;
                case BuildingKind.ShippingBin:
                    ShipSelected(x, y, ev);
                    return InteractResult.Handled;
                case BuildingKind.Fountain:
                    string[] wishes =
                    {
                        "You make a wish. The fountain burbles something back.",
                        "Coins glint at the bottom: a whole village's worth of wishes.",
                        "Cold, bright water. A sparrow is having a bath on the rim.",
                        "Someone has carved a little heart into the stone, very small.",
                    };
                    ev.Add(new(Fx.Twinkle, x, y, wishes[Rng.Next(wishes.Length)]));
                    return InteractResult.Handled;
                case BuildingKind.Well:
                    if (SelectedItem?.Tool == ToolType.WateringCan) Refill(x, y, ev);
                    else ev.Add(new(Fx.Message, x, y, "Cold, clear snowmelt. Hold your watering can to refill it."));
                    return InteractResult.Handled;
                case BuildingKind.Coop:
                case BuildingKind.Barn:
                    // With nothing waiting in it, it can be made bigger.
                    if (b.Produce.Count == 0 && b.Lofts < Building.MostLofts) return InteractResult.AskLoft;
                    Collect(b, x, y, ev);
                    return InteractResult.Handled;
            }
        }

        if (!World.InBounds(x, y)) return InteractResult.None;
        ref var obj = ref World.ObjectAt(x, y);

        if (IsSeat(World, x, y)) return InteractResult.Sit;
        if (obj.Type == ObjType.Placed)
        {
            switch (obj.Item)
            {
                case "chest":
                case SatchelId: return InteractResult.OpenChest;
                case Smelting.Furnace:
                    // What's finished comes out first; with nothing to fetch, there's the furnace to look after.
                    return Smelting.Fetch(this, World, x, y, ev) ? InteractResult.Handled : InteractResult.OpenFurnace;
                case "workbench":
                case "campfire":
                case "loom":
                case Witchcraft.Cauldron:
                case "stove":
                case "fireplace": return InteractResult.OpenCrafting;
                case { } sleeper when Beds.Is(sleeper): return InteractResult.AskSleep;
                case "wardrobe": return InteractResult.OpenWardrobe;
                case "gate" or "picket_gate" or "iron_gate":
                    obj.Variant = (byte)(obj.Variant == 0 ? 1 : 0);
                    ev.Add(new(Fx.Gate, x, y, Amount: obj.Variant));
                    return InteractResult.Handled;
                case "snowman":
                    GreetSnowman(x, y, ev);
                    return InteractResult.Handled;
                case "winter_tree":
                    AdmireTree(x, y, ev);
                    return InteractResult.Handled;
                case "crystal_ball":
                    ev.Add(new(Fx.Twinkle, x, y, DayCycle.Tomorrow(this) switch
                    {
                        Weather.Rain => "The mist goes grey and runs down the inside of the glass. It will rain tomorrow.",
                        Weather.Snow => "The mist breaks up into flakes, going round and round. It will snow tomorrow.",
                        _ => "The mist parts, and there's a sun in it, no bigger than a pea. Tomorrow will be fine.",
                    }));
                    return InteractResult.Handled;
                case ShopGrowth.Telescope:
                    ev.Add(new(Fx.Keepsake, x, y, DayCycle.Tomorrow(this) switch
                    {
                        Weather.Rain => "Far out over the sea there's a grey wall of cloud, and it's coming this way. It will rain tomorrow.",
                        Weather.Snow => "Behind the last mountains the sky is white and very low. It will snow tomorrow.",
                        _ => "Nothing out there but sky, right to the edge of the world. Tomorrow will be fine.",
                    }, ShopGrowth.Telescope));
                    return InteractResult.Handled;
                case ShopGrowth.MusicBox:
                    ev.Add(new(Fx.Keepsake, x, y, null, ShopGrowth.MusicBox));
                    return InteractResult.Handled;
                case ShopRooms.Cat: return InteractResult.PetCat;
                case { } nice when Furnishings.Word(this, nice) is { } word:
                    ev.Add(new(Fx.Twinkle, x, y, word, nice));
                    return InteractResult.Handled;
                case Dungeons.TreasureChest:
                    OpenTreasure(ref obj, x, y, ev);
                    return InteractResult.OpenChest;
                case Dungeons.GoldPile:
                    TakeGold(x, y, ev);
                    return InteractResult.Handled;
                case Dungeons.Mimic:
                    obj = default;
                    Bump("mimics_opened");
                    return InteractResult.Mimic;
                case Bait.Rack:
                    UseRack(x, y, ev);
                    return InteractResult.Handled;
                case Dungeons.BonePile:
                    PickBones(x, y, ev);
                    return InteractResult.Handled;
                case "bee_house":
                    CollectHoney(x, y, ev);
                    return InteractResult.Handled;
                case Heirlooms.Turnip or Heirlooms.Bean:
                    PickGolden(x, y, ev);
                    return InteractResult.Handled;
                case Heirlooms.Crate:
                    ShipSelected(x, y, ev);
                    return InteractResult.Handled;
                case Heirlooms.Everbloom:
                    ev.Add(new(Fx.Twinkle, x, y, string.IsNullOrWhiteSpace(FarmerName)
                        ? "On the side that goes against the pot, very small: 'Us'."
                        : $"On the side that goes against the pot, very small: '{FarmerName} and me'."));
                    return InteractResult.Handled;
                case Heirlooms.Lighthouse:
                    ev.Add(new(Fx.Twinkle, x, y, Clock.IsNight ? "There's somebody up." : "Over the door, about as high as your knee: 'Number fifteen'."));
                    return InteractResult.Handled;
                case Core.Waystones.Id when !World.IsInterior: return InteractResult.OpenWaystones;
                case { } kept when Bonds.Remember(kept, Rng) is { } memory:
                    ev.Add(new(Fx.Keepsake, x, y, memory, kept));
                    return InteractResult.Handled;
            }
            // Something in a shop: a word or two about it.
            if (World.IsSomebodys && ShopRooms.FittingAt(World, x, y) is { Looks.Length: > 0 } thing)
            {
                string say = World.IsHome ? HomeRooms.Look(World, thing.Id, Rng)! : thing.Looks[Rng.Next(thing.Looks.Length)];
                ev.Add(new(Fx.Message, x, y, say.Replace("{village}", Outdoors.Layout.Villages.FirstOrDefault(v => v.Home)?.Name ?? "Home")));
                return InteractResult.Handled;
            }
            if (World.IsHome && obj.Type == ObjType.Placed && FittingBelow(x, y) is { } bed)
            {
                ev.Add(new(Fx.Message, x, y, bed));
                return InteractResult.Handled;
            }
        }

        if (obj.Type == ObjType.SnowPile)
        {
            if (!Inventory.CanAdd("snowball", 2))
            {
                ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                return InteractResult.Handled;
            }
            obj = default;
            Inventory.Add("snowball", 2);
            ev.Add(new(Fx.Pickup, x, y, "+2 Snowball", "snowball", 2));
            return InteractResult.Handled;
        }

        if (obj.Type == ObjType.BerryBush && obj.Hp > 0)
        {
            var fruit = Berries.At(World, x, y);
            if (!Inventory.CanAdd(fruit.Id, 2))
            {
                ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                return InteractResult.Handled;
            }
            double more = (Has("keen_eye") ? 0.35 : 0) + Bonus(Boost.ForageYield);
            int berries = more > 0 && Rng.NextDouble() < more ? 3 : 2;
            obj.Hp = 0;
            Inventory.Add(fruit.Id, berries);
            ev.Add(new(Fx.Harvest, x, y, $"+{berries} {fruit.Name}", fruit.Id, berries));
            GainXp(1, x, y, ev);
            return InteractResult.Handled;
        }

        if (World.CropAt(x, y) is { IsMature: true })
        {
            if (Harvest(x, y, ev) && Carries(Heirlooms.Gloves)) HarvestRound(x, y, ev);
            return InteractResult.Handled;
        }

        if (obj.Type == ObjType.Forage)
        {
            PickForage(x, y, ev);
            return InteractResult.Handled;
        }

        if (World.GroundAt(x, y) == Ground.Water && SelectedItem?.Tool == ToolType.WateringCan)
        {
            Refill(x, y, ev);
            return InteractResult.Handled;
        }

        return AtOwnWall(x, y) ? InteractResult.DoUp : InteractResult.None;
    }

    /// <summary>Whether this is a bare piece of the back wall in a house of the farmer's own: where it's done up from.</summary>
    bool AtOwnWall(int x, int y) => World.IsOwnHouse && y == HomePlans.WallRows - 1 && World.GroundAt(x, y) == Ground.Wall && World.GroundAt(x, y + 1) == Ground.Floor && World.ObjectAt(x, y).IsEmpty;

    /// <summary>True when interacting with this tile would do something. Used to show the prompt.</summary>
    public bool CanInteract(int x, int y)
    {
        if (!World.InBounds(x, y)) return false;
        if (World.IsInterior && (x, y) == WorldGen.RoomExit(World) || AtOwnWall(x, y)) return true;
        if (World.BuildingAt(x, y) != null) return true;
        if (World.CropAt(x, y) is { IsMature: true }) return true;
        var o = World.ObjectAt(x, y);
        if (o.Type is ObjType.Forage or ObjType.SnowPile || IsSeat(World, x, y)) return true;
        if (o.Type == ObjType.BerryBush && o.Hp > 0) return true;
        return o.Type == ObjType.Placed && o.Item is "chest" or SatchelId or "workbench" or "furnace" or "campfire" or "loom" or Witchcraft.Cauldron or "fireplace" or "stove" or "wardrobe" or "gate" or "picket_gate" or "iron_gate"
            or ShopGrowth.MusicBox or ShopGrowth.Telescope or "snowman" or "winter_tree" or "crystal_ball" or "bee_house" or "rain_barrel" or Core.Waystones.Id
            or Heirlooms.Turnip or Heirlooms.Bean or Heirlooms.Crate or Heirlooms.Everbloom or Heirlooms.Lighthouse
            or ShopRooms.Cat or Dungeons.TreasureChest or Dungeons.GoldPile or Dungeons.BonePile
            || o.Type == ObjType.Placed && o.Item != null && (Beds.Is(o.Item) || Bonds.Keepsakes.Contains(o.Item) || Furnishings.Talks(o.Item));
    }

    /// <summary>Picks a ripe crop. False when there's no room for it in the bag.</summary>
    bool Harvest(int x, int y, List<GameEvent> ev)
    {
        int i = World.Idx(x, y);
        var crop = World.Crops[i]!;
        var def = crop.Def;
        int qty = def.Yield + (Rng.NextDouble() < 0.1 ? 1 : 0) + (Has("big_harvest") && Rng.NextDouble() < 0.2 ? 1 : 0) + Lucky(Boost.CropYield);
        if (!Inventory.CanAdd(def.Id, qty))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return false;
        }
        if (def.Regrows) crop.ResetForRegrow();
        else World.Crops[i] = null;
        Inventory.Add(def.Id, qty);
        ev.Add(new(Fx.Harvest, x, y, $"+{qty} {def.Name}", def.Id, qty));
        GainXp(FarmXp(Math.Max(2, ItemDb.Get(def.Id).SellPrice * qty / 25)), x, y, ev);
        return true;
    }

    void PickForage(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        string item = obj.Item ?? "wild_leek";
        if (!Inventory.CanAdd(item, 1))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        double twos = (Has("keen_eye") ? 0.3 : 0) + Bonus(Boost.ForageYield);
        int n = twos > 0 && Rng.NextDouble() < twos && Inventory.CanAdd(item, 2) ? 2 : 1;
        obj = default;
        Inventory.Add(item, n);
        ev.Add(new(Fx.Harvest, x, y, $"+{n} {ItemDb.Get(item).Name}", item, n));
        GainXp(2, x, y, ev);
    }

    void ShipSelected(int x, int y, List<GameEvent> ev)
    {
        var stack = Inventory.SelectedStack;
        if (stack == null)
        {
            ev.Add(new(Fx.Message, x, y, "Hold something to leave it in Tobiah's crate. It sells overnight."));
            return;
        }
        var def = stack.Def;
        if (!def.Sellable)
        {
            ev.Add(new(Fx.Fail, x, y, $"You can't ship your {def.Name}."));
            return;
        }
        // A tool or a weapon goes only when asked twice, so one isn't sold by accident.
        if (def.IsTool && _shipAsked != def.Id)
        {
            _shipAsked = def.Id;
            ev.Add(new(Fx.Message, x, y, $"Sell your {def.Name} for {(int)MathF.Round(def.SellPrice * ShipRate)}g? Use the crate again to ship it."));
            return;
        }
        _shipAsked = null;
        int worth = ShippedValue;
        var existing = Shipped.FirstOrDefault(s => s.Id == def.Id);
        if (existing != null) existing.Count += stack.Count;
        else Shipped.Add(new ItemStack(def.Id, stack.Count));
        int count = stack.Count;
        Inventory.Slots[Inventory.Selected] = null;
        ev.Add(new(Fx.Ship, x, y, $"Shipped {count} {def.Name} ({ShippedValue - worth}g tonight)", def.Id, count));
    }

    /// <summary>Total the market stand's crate will pay out tonight.</summary>
    public int ShippedValue => CrateSales().Sum(l => l.Total);

    // ───────────────────────── Crafting and building ─────────────────────────

    /// <summary>The crafting stations within reach of a tile on the current map.</summary>
    public HashSet<Station> StationsNear(int x, int y, int radius = 2)
    {
        var set = new HashSet<Station> { Station.Hand };
        _furnaces.Clear();
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int tx = x + dx, ty = y + dy;
                if (!World.InBounds(tx, ty)) continue;
                var o = World.ObjectAt(tx, ty);
                if (o.Type == ObjType.Placed && o.Item != null) set.Add(RecipeDb.StationFor(o.Item));
                if (o is { Type: ObjType.Placed, Item: Smelting.Furnace }) _furnaces.Add((tx, ty));
            }
        if (Carries(Heirlooms.Oven)) set.Add(Station.Campfire); // with the little oven along, it's a kitchen wherever you are
        return set;
    }

    /// <summary>The furnaces within reach when the farmer last looked round for something to work at.</summary>
    readonly List<(int X, int Y)> _furnaces = new();

    /// <summary>The furnace something from the craft page goes into: one that's making it already, or else an empty one.</summary>
    public (int X, int Y)? FurnaceFor(Recipe r)
    {
        if (r.Station != Station.Furnace) return null;
        var there = _furnaces.Where(f => Smelting.Is(World, f.X, f.Y)).ToList();
        if (there.Count == 0) return null;
        return there.OrderBy(f => Smelting.Look(World, f.X, f.Y, Clock).Making is not { } m ? 1 : m == r ? 0 : 2).First();
    }

    /// <summary>A thrifty farmer's luck: what this would have taken is spared.</summary>
    internal bool Spares() => Lucky(Boost.CraftSave) > 0;

    /// <summary>One more than there should be, now and then, for farmers who have learned how.</summary>
    internal int Extra(Recipe r) => Lucky(Boost.CraftExtra) + (r.Station == Station.Furnace ? Lucky(Boost.SmeltExtra) : 0);

    public bool HasIngredients(Recipe r) => IsCreative || r.Needs.All(n => Inventory.Count(n) >= n.Count);

    /// <summary>Whether the farmer knows how to make this: some workbench things need plans from the level-up tree.</summary>
    public bool Knows(Recipe r) => IsCreative || !Skills.PlansFor.TryGetValue(r.Output, out var plans) || Has(plans);

    public bool Craft(Recipe r, ISet<Station> near, List<GameEvent> ev)
    {
        if (!Knows(r))
        {
            ev.Add(new(Fx.Fail, 0, 0, $"You need the {Skills.Get(Skills.PlansFor[r.Output])!.Name} from the level-up tree."));
            return false;
        }
        if (!near.Contains(r.Station))
        {
            ev.Add(new(Fx.Fail, 0, 0, $"You need to be next to a {r.Station.ToString().ToLowerInvariant()}."));
            return false;
        }
        if (!HasIngredients(r))
        {
            ev.Add(new(Fx.Fail, 0, 0, "You don't have everything for that yet."));
            return false;
        }
        // What's made in a furnace goes in now and comes out when it's ready.
        if (!IsCreative && FurnaceFor(r) is { } oven) return Smelting.Load(this, World, oven.X, oven.Y, r, 1, ev);
        // Only one of each summoning item in the world at a time.
        if (Summons.Locked(this, r.Output, FarmerId) is { } locked)
        {
            ev.Add(new(Fx.Fail, 0, 0, locked));
            return false;
        }
        if (r.Def.Kind == ItemKind.Clothing)
        {
            // Clothes go straight to the wardrobe, and one of each is plenty.
            if (OwnedClothes.Contains(r.Output))
            {
                ev.Add(new(Fx.Fail, 0, 0, "You already have one of those."));
                return false;
            }
            foreach (var n in r.Needs) Inventory.Remove(n);
            OwnedClothes.Add(r.Output);
            Bump("sewn");
            ev.Add(new(Fx.Craft, 0, 0, $"Sewed the {r.Def.Name}! Wear it from the Clothes tab of your backpack.", r.Output, 1));
            GainXp(4, 0, 0, ev);
            return true;
        }
        // Check the result will fit once the ingredients are gone.
        var trial = Inventory.Slots.Select(s => s?.Copy()).ToArray();
        foreach (var n in r.Needs) RemoveFrom(trial, n);
        if (!Inventory.CanAddTo(trial, r.Output, r.Count))
        {
            ev.Add(new(Fx.Fail, 0, 0, "Your backpack is full."));
            return false;
        }
        // Workshop perks: now and then the ingredients are spared, or one more comes out.
        bool spared = Lucky(Boost.CraftSave) > 0;
        if (!spared) foreach (var n in r.Needs) Inventory.Remove(n);
        int made = r.Def.Bound ? r.Count : r.Count + Lucky(Boost.CraftExtra) + (r.Station == Station.Furnace ? Lucky(Boost.SmeltExtra) : 0);
        if (made > r.Count && !Inventory.CanAdd(r.Output, made)) made = r.Count;
        Inventory.Add(r.Output, made);
        string extra = made > r.Count ? " (one extra!)" : "";
        if (spared) extra += " and kept the ingredients!";
        ev.Add(new(Fx.Craft, 0, 0, $"Made {(made > 1 ? made + " " : "")}{r.Def.Name}{extra}", r.Output, made));
        if (Summons.IsSummon(r.Output)) Summons.Claim(this, r.Output, FarmerId, FarmerName);
        GainXp(2, 0, 0, ev);
        return true;
    }

    static void RemoveFrom(ItemStack?[] slots, Need n)
    {
        int left = n.Count;
        for (int i = slots.Length - 1; i >= 0 && left > 0; i--)
        {
            var s = slots[i];
            if (s == null || !n.Matches(s.Def)) continue;
            int take = Math.Min(left, s.Count);
            s.Count -= take;
            left -= take;
            if (s.Count == 0) slots[i] = null;
        }
    }

    public bool CanAfford(Blueprint bp) => IsCreative || Gold >= bp.Gold && bp.Needs.All(n => Inventory.Count(n) >= n.Count);

    /// <summary>Why a building can't go with its top-left corner here, or null if it can.</summary>
    public string? CantBuild(Blueprint bp, int x, int y)
    {
        var w = Outdoors;
        if (World != Outdoors) return "Build outside, on the meadow.";
        if (x < w.MinX + 1 || y < w.Horizon + 1 || x + bp.W > w.Width - 1 || y + bp.H > w.Height - 2) return "Too close to the edge.";
        int level = w.LevelAt(x, y);
        for (int ty = y; ty < y + bp.H + 1; ty++)
            for (int tx = x; tx < x + bp.W; tx++)
            {
                if (ty == y + bp.H)
                {
                    // the tile in front of the door has to be walkable
                    if (tx == x + bp.W / 2 && (w.IsSolid(tx, ty) || w.LevelAt(tx, ty) != level)) return "Leave room in front of the door.";
                    continue;
                }
                var g = w.GroundAt(tx, ty);
                if (g is not (Ground.Grass or Ground.Path or Ground.Sand)) return "The ground there isn't flat and clear.";
                if (w.LevelAt(tx, ty) != level) return "The ground there isn't level.";
                if (!w.IsClear(tx, ty)) return "Clear the space first.";
                if (!w.Layout.Owns(tx, ty)) return "Build on your own land.";
            }
        return null;
    }

    public bool Build(Blueprint bp, int x, int y, List<GameEvent> ev)
    {
        var why = CantBuild(bp, x, y);
        if (why != null)
        {
            ev.Add(new(Fx.Fail, x, y, why));
            return false;
        }
        if (!CanAfford(bp))
        {
            ev.Add(new(Fx.Fail, x, y, "You can't afford that yet."));
            return false;
        }
        Gold -= bp.Gold;
        foreach (var n in bp.Needs) Inventory.Remove(n);
        var b = new Building(bp.Kind, x, y, bp.W, bp.H);
        Outdoors.AddBuilding(b);
        if (b.Kind == BuildingKind.FishPond) Homestead.Stock(b, Rng, 5);
        for (int ty = y; ty < y + bp.H; ty++)
            for (int tx = x; tx < x + bp.W; tx++)
                if (Outdoors.GroundAt(tx, ty) == Ground.Path) Outdoors.SetGround(tx, ty, Ground.Grass);
        ev.Add(new(Fx.Build, x + bp.W / 2, y + bp.H - 1, $"Built a {bp.Name.ToLowerInvariant()}!"));
        GainXp(25, x + bp.W / 2, y + bp.H - 1, ev);
        return true;
    }

    // ───────────────────────── Chests ─────────────────────────

    public ItemStack?[] ChestAt(int x, int y) => World.ChestAt(x, y);

    // ───────────────────────── Fishing and fighting ─────────────────────────

    public void Catch(FishDef fish, List<GameEvent> ev)
    {
        FishCaught++;
        int left = Inventory.Add(fish.Id, 1);
        if (left > 0)
        {
            ev.Add(new(Fx.Fail, 0, 0, $"You caught a {fish.Name}, but your backpack is full. You let it go."));
            return;
        }
        if (Lucky(Boost.FishDouble) > 0 && Inventory.Add(fish.Id, 1) == 0)
        {
            FishCaught++;
            ev.Add(new(Fx.Catch, 0, 0, $"Caught two {fish.Name}s at once!", fish.Id, 2));
        }
        else ev.Add(new(Fx.Catch, 0, 0, $"Caught a {fish.Name}!", fish.Id, 1));
        GainXp(5 + fish.Price / 25, 0, 0, ev);
    }

    /// <summary>A night slime was beaten: it leaves something behind.</summary>
    public void SlimeDefeated(List<GameEvent> ev) => MonsterDefeated(MonsterKind.Slime, ev);

    /// <summary>
    /// A night monster was beaten, and leaves something behind: shadow essence from a slime,
    /// a few coins from a gnome's pockets, bones from a skeleton.
    /// </summary>
    /// <summary>Wild animals that can be hunted, and how many hits' worth of health each has.</summary>
    public static int GameHealth(string animal) => animal switch
    {
        "deer" => 5, "boar" => 10, "rabbit" or "duck" => 2, _ => 1,
    };

    /// <summary>
    /// A wild animal brought down: a little experience and its meat (deer and boar give the most).
    /// Returns the meat's id.
    /// </summary>
    public string Hunted(string animal, List<GameEvent> ev)
    {
        Bump(Achievements.Hunted);
        Bump("hunted:" + animal);
        GainXp(animal switch { "boar" => 14, "deer" => 10, "rabbit" or "duck" => 3, _ => 2 }, 0, 0, ev);
        _lootTimes = 1 + Lucky(Boost.LootLuck);
        var (meat, n) = animal switch
        {
            "deer" => ("venison", 2 + Rng.Next(2)),
            "boar" => ("boar_meat", 2 + Rng.Next(2)),
            "rabbit" => ("rabbit_meat", 1 + (Rng.NextDouble() < 0.3 ? 1 : 0)),
            "duck" => ("duck_meat", 1 + (Rng.NextDouble() < 0.3 ? 1 : 0)),
            _ => ("game_meat", 1),
        };
        n += Lucky(Boost.ForageYield);
        Loot(meat, n, ev);
        _lootTimes = 1;
        return meat;
    }

    public void MonsterDefeated(MonsterKind kind, List<GameEvent> ev, SkeletonType type = SkeletonType.Club)
    {
        Bump(Achievements.Monsters, 1, kind.ToString());
        Bump("beast:" + kind.ToString().ToLowerInvariant());
        if (kind == MonsterKind.Skeleton && type != SkeletonType.Club) Bump("beast:skeleton:" + type.ToString().ToLowerInvariant());
        if (Monsters.IsBoss(kind))
        {
            Bonds.BossDown(this);
            Counters["bossday"] = Clock.TotalDays + 1;
            Signal("boss", 1, kind.ToString());
            if (Monsters.IsVaultBoss(kind)) Signal("vault", 1, kind.ToString());
            if (Summons.IsSummoned(kind)) Signal("summoned", 1, kind.ToString());
            MaybeHorn(0.35, ev);
        }
        int xp = kind switch
        {
            MonsterKind.Golem => 120, MonsterKind.King => 200, MonsterKind.Skeleton => 8, MonsterKind.Gnome => 6,
            MonsterKind.Wolf => 9, MonsterKind.Ghost => 10, MonsterKind.Mage => 14, MonsterKind.Mimic => 30, MonsterKind.Spider => 5, MonsterKind.Weaver => 16,
            MonsterKind.IronGolem => 170, MonsterKind.Archmage => 170, MonsterKind.WraithLord => 150, MonsterKind.BoneColossus => 150,
            MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother or MonsterKind.DireAlpha => 135,
            MonsterKind.SlimeSovereign => 125,
            _ when Summons.IsSummoned(kind) => 160,
            _ => 4,
        };
        if (kind == MonsterKind.Skeleton) xp = type switch { SkeletonType.Brute => 24, SkeletonType.Archer or SkeletonType.Shield => 10, _ => xp };
        GainXp(xp, 0, 0, ev);
        // Fortune perks: sometimes twice the loot, and coins from monsters that don't carry them.
        _lootTimes = 1 + Lucky(Boost.LootLuck);
        if (kind != MonsterKind.Gnome && Lucky(Boost.GoldFind) > 0)
        {
            int found = 2 + Rng.Next(5) + (kind == MonsterKind.King ? 60 : Monsters.IsBoss(kind) ? 30 : 0);
            Gold += found;
            ev.Add(new(Fx.Loot, 0, 0, $"+{found}g", null, found));
        }
        switch (kind)
        {
            case MonsterKind.Bat:
                Loot("shadow_essence", 1, ev);
                break;
            case MonsterKind.Wolf:
                Loot("bone", 1, ev);
                if (Rng.NextDouble() < 0.5) Loot("wool", 1 + Rng.Next(2), ev);
                break;
            case MonsterKind.Ghost:
                Loot("shadow_essence", 2, ev);
                if (Rng.NextDouble() < 0.2) Loot("crystal", 1, ev);
                break;
            case MonsterKind.Mage:
            {
                int purse = (int)MathF.Round((10 + Rng.Next(15) + (Clock.Year - 1) * 6) * (1 + Bonus(Boost.GoldFind)));
                Gold += purse;
                ev.Add(new(Fx.Loot, 0, 0, $"+{purse}g", null, purse));
                if (Rng.NextDouble() < 0.4) Loot("crystal", 1, ev);
                Loot("shadow_essence", 1, ev);
                break;
            }
            case MonsterKind.Slime:
                SlimesDefeated++;
                Loot("shadow_essence", 1 + (Rng.NextDouble() < 0.3 ? 1 : 0), ev);
                if (Rng.NextDouble() < 0.12) Loot("coal", 1, ev);
                break;
            case MonsterKind.Spider:
                Loot("silk", 1, ev);
                if (Rng.NextDouble() < 0.15) Loot("spider_eye", 1, ev);
                break;
            case MonsterKind.Weaver:
                Loot("silk", 2 + Rng.Next(2), ev);
                Loot("spider_eye", 1 + (Rng.NextDouble() < 0.4 ? 1 : 0), ev);
                break;
            case MonsterKind.Mimic:
            {
                // Everything it swallowed: a chest's worth of loot, and a purse of old coins.
                var where = Inside;
                bool castle = where?.Kind == BuildingKind.Castle;
                int tier = where == null ? 0 : Dungeons.Tier(where);
                int purse = (int)MathF.Round(Dungeons.GoldIn(Rng, castle, 0, tier) * (1 + Bonus(Boost.TreasureGold)));
                Gold += purse;
                TotalEarned += purse;
                ev.Add(new(Fx.Loot, 0, 0, $"+{purse}g", null, purse));
                foreach (var st in Dungeons.Loot(Rng, castle, big: false, tier)) Loot(st.Id, st.Count, ev);
                if (Rng.NextDouble() < 0.35) Loot("crystal", 1, ev);
                break;
            }
            case MonsterKind.Gnome:
                Bump(Achievements.Gnomes);
                int coins = (int)MathF.Round((4 + Rng.Next(9) + (Clock.Year - 1) * 4) * (1 + Bonus(Boost.GoldFind)));
                Gold += coins;
                ev.Add(new(Fx.Loot, 0, 0, $"+{coins}g", null, coins));
                if (Rng.NextDouble() < 0.15) Loot(Rng.NextDouble() < 0.7 ? "copper_ore" : "iron_ore", 1, ev);
                break;
            case MonsterKind.Skeleton:
                Bump(Achievements.Skeletons);
                Loot("bone", 1 + (Rng.NextDouble() < 0.4 ? 1 : 0) + (type == SkeletonType.Brute ? 2 : 0), ev);
                if (Rng.NextDouble() < (type == SkeletonType.Brute ? 1 : 0.25)) Loot("coal", type == SkeletonType.Brute ? 3 : 1, ev);
                if (Rng.NextDouble() < (type == SkeletonType.Brute ? 0.6 : 0.08)) Loot("iron_ore", 1, ev);
                // A shield leaves its splintered planks; a cutthroat sometimes a bit of copper.
                if (type == SkeletonType.Shield) Loot("wood", 2, ev);
                if (type == SkeletonType.Knife && Rng.NextDouble() < 0.3) Loot("copper_ore", 1, ev);
                break;
            case MonsterKind.Golem:
                // It breaks up into a heap of good stone, with ore and crystal in its heart.
                Bump(Achievements.Golems);
                Loot("stone", 15 + Rng.Next(11), ev);
                Loot("iron_ore", 3 + Rng.Next(3), ev);
                Loot("gold_ore", 2 + Rng.Next(2), ev);
                Loot("crystal", 1 + Rng.Next(2), ev);
                Loot("coal", 4, ev);
                break;
            case MonsterKind.IronGolem:
                // Plates of good iron, the coal in its furnace of a chest, and the ruby that was its eye.
                Bump(Achievements.Golems);
                Loot("iron_bar", 4 + Rng.Next(3), ev);
                Loot("iron_ore", 4, ev);
                Loot("coal", 6, ev);
                Loot("gold_ore", 2 + Rng.Next(2), ev);
                Loot("ruby", 1, ev);
                break;
            case MonsterKind.BroodQueen:
                Loot("silk", 8 + Rng.Next(4), ev);
                Loot("spider_eye", 3 + Rng.Next(2), ev);
                Loot("ruby", 1, ev);
                BossPurse(60, ev);
                break;
            case MonsterKind.FrostWidow:
                Loot("silk", 7 + Rng.Next(3), ev);
                Loot("spider_eye", 2 + Rng.Next(2), ev);
                Loot("sapphire", 1 + Rng.Next(2), ev);
                Loot("crystal", 1, ev);
                break;
            case MonsterKind.VenomMother:
                Loot("silk", 7 + Rng.Next(3), ev);
                Loot("spider_eye", 3, ev);
                Loot("emerald", 1 + Rng.Next(2), ev);
                Loot("jade", 1, ev);
                break;
            case MonsterKind.BoneColossus:
                Loot("bone", 12 + Rng.Next(5), ev);
                Loot("coal", 4, ev);
                Loot("iron_ore", 3, ev);
                Loot("gold_ore", 2, ev);
                Loot("topaz", 1, ev);
                break;
            case MonsterKind.SlimeSovereign:
                // Its crown, melted down to a purse of gold, and the gem that was set in it.
                Loot("shadow_essence", 6 + Rng.Next(3), ev);
                Loot(Rng.NextDouble() < 0.5 ? "jade" : "amethyst", 1, ev);
                Loot("coal", 2, ev);
                BossPurse(90, ev);
                break;
            case MonsterKind.WraithLord:
                Loot("shadow_essence", 8 + Rng.Next(3), ev);
                Loot("crystal", 2 + Rng.Next(2), ev);
                Loot("amethyst", 2, ev);
                Loot("silver_bar", 1 + Rng.Next(2), ev);
                break;
            case MonsterKind.DireAlpha:
                Loot("game_meat", 3, ev);
                Loot("wool", 4 + Rng.Next(3), ev);
                Loot("bone", 4, ev);
                Loot("topaz", 1, ev);
                break;
            case MonsterKind.Archmage:
                // A purse of old gold, his crystals and gems, and now and then the staff itself.
                BossPurse(110, ev);
                Loot("shadow_essence", 5, ev);
                Loot("crystal", 3, ev);
                Loot("sapphire", 1, ev);
                Loot("amethyst", 1, ev);
                if (Rng.NextDouble() < 0.3) Loot(Rng.NextDouble() < 0.5 ? "frost_staff" : "fire_staff", 1, ev);
                break;
            case var called when Summons.ForBoss(called) is { } sd:
                // A summoned boss: a purse of gold and its own hoard.
                BossPurse(80, ev);
                foreach (var (item, n) in Summons.Hoard(called)) Loot(item, n, ev);
                break;
            case MonsterKind.King:
                // The king's hoard: a purse of gold, with gold and gems from his crown.
                Bump(Achievements.Kings);
                int hoard = 150 + Rng.Next(101) + (Clock.Year - 1) * 50;
                Gold += hoard;
                ev.Add(new(Fx.Loot, 0, 0, $"+{hoard}g", null, hoard));
                Loot("gold_ore", 4 + Rng.Next(3), ev);
                Loot("crystal", 2 + Rng.Next(2), ev);
                Loot("iron_ore", 4, ev);
                break;
        }
        _lootTimes = 1;
    }

    int _lootTimes = 1;

    /// <summary>A boss's purse of gold: more in later years, and more again with the gold-finding perk.</summary>
    void BossPurse(int at, List<GameEvent> ev)
    {
        int purse = (int)MathF.Round((at + Rng.Next(at / 2 + 1) + (Clock.Year - 1) * 30) * (1 + Bonus(Boost.GoldFind)));
        Gold += purse;
        TotalEarned += purse;
        ev.Add(new(Fx.Loot, 0, 0, $"+{purse}g", null, purse));
    }

    void Loot(string id, int n, List<GameEvent> ev)
    {
        n *= _lootTimes;
        int got = n - Inventory.Add(id, n);
        if (got > 0) ev.Add(new(Fx.Loot, 0, 0, $"+{got} {ItemDb.Get(id).Name}", id, got));
    }

    /// <summary>A monster's blow, softer or harder with the world's difficulty. Returns true if the farmer faints.</summary>
    public bool Hurt(int damage)
    {
        if (IsCreative && Cheats.Unhurt) return false;
        damage = Core.Steeds.Through(Mounted, damage);
        int felt = Math.Max(1, (int)MathF.Ceiling(damage * Rules.MonsterDamage * (1 - Capped(Boost.Armor, 0.5f))));
        Health = Math.Max(0, Health - felt);
        Quests.Hurt(this);
        return Health <= 0;
    }

    /// <summary>Health back, up to the most there is. Returns how much was given.</summary>
    public int Heal(int hp)
    {
        int got = Math.Clamp(MaxHealth - Health, 0, Math.Max(0, hp));
        Health += got;
        return got;
    }

    /// <summary>The Recovery path: health comes back slowly on its own. Returns the health given.</summary>
    public int Regen(float seconds)
    {
        float rate = Bonus(Boost.HealthRegen);
        if (rate <= 0 || Health <= 0 || Health >= MaxHealth) return 0;
        _regenPart += rate * seconds / 60f;
        int whole = (int)(_regenPart + 1e-4f);
        _regenPart -= whole;
        return Heal(whole);
    }

    // ───────────────────────── Magic ─────────────────────────

    /// <summary>Does the farmer carry anything that casts spells? Then the mana bar shows.</summary>
    public bool KnowsMagic => Inventory.Slots.Any(st => st?.Def is { IsStaff: true, IsBow: false });

    /// <summary>Mana trickles back over time: all of it in 40 seconds, or 20 with Quick Mind.</summary>
    public void RefillMana(float seconds)
    {
        float rate = MaxMana / Spells.RefillSeconds * (Has("quick_mind") ? 2 : 1) * (1 + Bonus(Boost.ManaRegen));
        Mana = Math.Min(MaxMana, Mana + rate * seconds);
    }

    /// <summary>What a spell costs: a third less with Frugal Casting.</summary>
    public int ManaCost(SpellDef spell) =>
        (int)MathF.Ceiling(spell.Cost * (Has("frugal_casting") ? 2 / 3f : 1) * (1 - Capped(Boost.ManaSaver, 0.5f)) - 0.001f);

    /// <summary>How hard a spell hits: Spellcraft adds 2. (An arrow, or the light off a sword, goes by the arm behind it.)</summary>
    public int SpellDamage(SpellDef spell) => !spell.Magic ? spell.Damage + (Has("swordplay") ? 1 : 0) + (int)Bonus(Boost.MeleeDamage) : spell.Damage + (spell.Damage > 0 ? (Has("spellcraft") ? 2 : 0) + (int)Bonus(Boost.SpellPower) : 0);

    /// <summary>Pays for a spell, if there's mana enough. Counts towards the spellcasting achievement.</summary>
    public bool SpendMana(SpellDef spell)
    {
        if (!spell.Magic) return true;
        int cost = ManaCost(spell);
        if (IsCreative) cost = 0;
        if (Mana < cost) return false;
        Mana -= cost;
        Bump(Achievements.Spells);
        return true;
    }

    /// <summary>A mending spell: two hearts back (three with Spellcraft). Returns the health given.</summary>
    public int MendSpell()
    {
        int heal = Math.Min(MaxHealth, Health + Spells.MendHp + (Has("spellcraft") ? HeartHp : 0) + (int)Bonus(Boost.MendPower)) - Health;
        Health += heal;
        return heal;
    }

    /// <summary>
    /// A bloom spell on a patch: the crops on it and the eight around it grow a step, each only once a
    /// day. Returns how many grew.
    /// </summary>
    public int BloomSpell(int x, int y, List<GameEvent> ev)
    {
        int grown = 0;
        if (World.IsInterior) return 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = x + dx, cy = y + dy;
                if (!World.InBounds(cx, cy) || World.CropAt(cx, cy) is not { Dead: false, IsMature: false } crop) continue;
                if (!BloomedToday.Add(World.Idx(cx, cy))) continue;
                crop.Grow();
                grown++;
                ev.Add(new(Fx.Bloom, cx, cy));
            }
        if (grown > 0) GainXp(grown, x, y, ev);
        Signal("bloomed", grown);
        return grown;
    }

    // ───────────────────────── Castles and crypts ─────────────────────────

    /// <summary>The first time a treasure chest is opened: XP, and from a great chest something rare to wear.</summary>
    void OpenTreasure(ref WorldObject chest, int x, int y, List<GameEvent> ev)
    {
        if ((chest.Variant & 1) != 0) return;
        chest.Variant |= 1;
        Signal("treasure");
        bool great = chest.Variant >= 2;
        bool castle = Inside?.Kind == BuildingKind.Castle;
        GainXp(great ? 30 : 10, x, y, ev);
        if (!great)
        {
            // Now and then an ordinary chest holds a trinket: a watch, a necklace, a pair of glasses.
            if (Dungeons.Finds(castle).FirstOrDefault(c => !OwnedClothes.Contains(c)) is { } find && Rng.NextDouble() < 0.25)
            {
                OwnedClothes.Add(find);
                ev.Add(new(Fx.Twinkle, x, y, $"Tucked in the corner of the chest: the {ItemDb.Get(find).Name}. Wear it from the Clothes tab.", find, 1));
            }
            return;
        }
        Bump(castle ? Achievements.CastleChests : Achievements.CryptChests);
        var clothes = castle ? Dungeons.CastleClothes : Dungeons.CryptClothes;
        var prize = clothes.FirstOrDefault(c => !OwnedClothes.Contains(c) && ItemDb.Exists(c));
        if (prize != null)
        {
            OwnedClothes.Add(prize);
            ev.Add(new(Fx.Twinkle, x, y, $"The great chest! And under the treasure, the {ItemDb.Get(prize).Name}. Wear it from the Clothes tab.", prize, 1));
        }
        else ev.Add(new(Fx.Twinkle, x, y, "The great chest!"));
        MaybeHorn(0.5, ev);
    }

    /// <summary>Scoops up a pile of old coins.</summary>
    void TakeGold(int x, int y, List<GameEvent> ev)
    {
        ref var pile = ref World.ObjectAt(x, y);
        var where = Inside;
        int gold = (int)MathF.Round(Dungeons.GoldIn(Rng, where?.Kind == BuildingKind.Castle, pile.Variant, where == null ? 0 : Dungeons.Tier(where))
            * (1 + Bonus(Boost.TreasureGold)));
        pile = default;
        Gold += gold;
        TotalEarned += gold;
        ev.Add(new(Fx.Loot, x, y, $"+{gold}g in old coins"));
        GainXp(3, x, y, ev);
    }

    /// <summary>A heap of old bones: a bone or two for the backpack.</summary>
    void PickBones(int x, int y, List<GameEvent> ev)
    {
        int n = 1 + Rng.Next(2);
        if (!Inventory.CanAdd("bone", n))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        World.ObjectAt(x, y) = default;
        Inventory.Add("bone", n);
        ev.Add(new(Fx.Pickup, x, y, $"+{n} Bone", "bone", n));
    }

    // ───────────────────────── Bee houses ─────────────────────────

    /// <summary>Nights a bee house takes to fill with honey (counted in its Variant).</summary>
    public const int HoneyDays = 3;

    void CollectHoney(int x, int y, List<GameEvent> ev)
    {
        ref var o = ref World.ObjectAt(x, y);
        if (o.Variant < HoneyDays)
        {
            int left = HoneyDays - o.Variant;
            ev.Add(new(Fx.Message, x, y, $"The bees are busy. Honey in {left} more night{(left == 1 ? "" : "s")}."));
            return;
        }
        if (!Inventory.CanAdd("honey", 1))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        o.Variant = 0;
        Inventory.Add("honey", 1);
        ev.Add(new(Fx.Collect, x, y, "+1 Honey", "honey", 1));
        GainXp(3, x, y, ev);
    }

    // ───────────────────────── Bait and the drying rack ─────────────────────────

    /// <summary>
    /// Takes one bait from the bag for a cast: dried fish first, then the cheapest bread or vegetable.
    /// Null, with a word about it, when there's none.
    /// </summary>
    public string? TakeBait(List<GameEvent> ev)
    {
        var bait = Bait.Pick(Inventory);
        if (bait == null)
        {
            ev.Add(new(Fx.Fail, 0, 0, "Nothing bites a bare hook. Bring bait: bread, a vegetable, or dried fish."));
            return null;
        }
        Inventory.Remove(bait, 1);
        return bait;
    }

    /// <summary>
    /// E at a drying rack: dried fish come down into the bag; otherwise a fish from the bag goes up on
    /// an empty hook (the one in hand, if it's a fish), or a word on how long the ones there have left.
    /// </summary>
    void UseRack(int x, int y, List<GameEvent> ev)
    {
        var hooks = World.ChestAt(x, y);
        int dry = Enumerable.Range(0, Bait.Hooks).Count(k => Bait.Hook(hooks[k]) == 2);
        if (dry > 0)
        {
            if (!Inventory.CanAdd(Bait.DriedFish, dry))
            {
                ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                return;
            }
            for (int k = 0; k < Bait.Hooks; k++)
                if (Bait.Hook(hooks[k]) == 2) hooks[k] = null;
            Inventory.Add(Bait.DriedFish, dry);
            World.ObjectAt(x, y).Variant = Bait.Look(hooks);
            ev.Add(new(Fx.Collect, x, y, $"+{dry} Dried Fish", Bait.DriedFish, dry));
            GainXp(2 * dry, x, y, ev);
            return;
        }
        int free = Array.FindIndex(hooks, 0, Bait.Hooks, h => h == null);
        int soonest = Enumerable.Range(0, Bait.Hooks).Where(k => hooks[k] != null).Select(k => Bait.DryDays + 1 - hooks[k]!.Count).DefaultIfEmpty(0).Min();
        string wait = soonest <= 0 ? "" : $" The next is dry in {soonest} more night{(soonest == 1 ? "" : "s")}.";
        if (free < 0)
        {
            ev.Add(new(Fx.Message, x, y, "Every hook has a fish on it." + wait));
            return;
        }
        var held = Inventory.SelectedStack;
        string? fish = held != null && held.Def.Kind == ItemKind.Fish ? held.Id
            : Inventory.Slots.FirstOrDefault(s => s != null && s.Def.Kind == ItemKind.Fish)?.Id;
        if (fish == null)
        {
            ev.Add(new(Fx.Message, x, y, (soonest > 0 ? "The fish are drying in the wind." : $"Hang fish here with E. They dry in {Bait.DryDays} nights.") + wait));
            return;
        }
        Inventory.Remove(fish, 1);
        hooks[free] = new ItemStack(fish, 1);
        World.ObjectAt(x, y).Variant = Bait.Look(hooks);
        ev.Add(new(Fx.Place, x, y, $"Hung up a {ItemDb.Get(fish).Name} to dry. Ready in {Bait.DryDays} nights.", Bait.Rack));
    }

    /// <summary>Picking up a rack: the fish on it come down first, dried or not. False when they don't fit in the bag.</summary>
    bool TakeDownFish(ItemStack?[] hooks, int x, int y, List<GameEvent> ev)
    {
        var down = Enumerable.Range(0, Bait.Hooks).Where(k => hooks[k] != null)
            .Select(k => Bait.Hook(hooks[k]) == 2 ? Bait.DriedFish : hooks[k]!.Id).ToList();
        if (down.GroupBy(d => d).Any(g => !Inventory.CanAdd(g.Key, g.Count())))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return false;
        }
        foreach (var d in down) Inventory.Add(d, 1);
        for (int k = 0; k < Bait.Hooks; k++) hooks[k] = null;
        World.ObjectAt(x, y).Variant = 0;
        return true;
    }

    // ───────────────────────── Levels ─────────────────────────

    public int Level { get; set; }

    /// <summary>XP gathered towards the next level.</summary>
    public int Xp { get; set; }

    /// <summary>Points from levelling up, not yet spent on the level-up tree.</summary>
    public int SkillPoints { get; set; }

    /// <summary>The level up to which the shops have grown with the farmer (see <see cref="ShopGrowth.LevelUp"/>). It's the world's: with friends, the one who has come furthest counts.</summary>
    public int ShopLevel { get; set; }

    /// <summary>The highest level anybody has reached who farms here: the shops have still to grow up to it, if <see cref="ShopLevel"/> is behind (they do it one at a time, a day apart).</summary>
    public int ShopGoal { get; set; }

    /// <summary>The perks learned on the level-up tree.</summary>
    public HashSet<string> Perks { get; } = new();

    public bool Has(string perk) => Perks.Contains(perk);

    /// <summary>The total of a boost over the perks learned (0 when none give it). Summed afresh each time: it's cheap.</summary>
    /// <summary>A boost's total: from the perks learned, the magic clothes worn, and what good friends do for you.</summary>
    public float Bonus(Boost b) => PerkBonus(b) + Gear(b) + FriendBonus(b) + VillageWorks.Bonus(this, b);

    /// <summary>A boost's total from the perks learned alone.</summary>
    public float PerkBonus(Boost b)
    {
        float sum = 0;
        foreach (var id in Perks)
            if (Skills.Get(id) is { } p && p.Boost == b) sum += p.Amount;
        return sum;
    }

    /// <summary>A boost's total from magic: the magic clothes being worn and the potions still working.</summary>
    public float Gear(Boost b)
    {
        float sum = Brews.Count > 0 ? BrewBonus(b) : 0;
        foreach (var slot in Slots)
            if (ClothingDb.Get(Look.Worn(slot)) is { Magic: true } c)
                foreach (var (boost, amount) in c.Powers)
                    if (boost == b) sum += amount;
        return sum;
    }

    static readonly ClothingSlot[] Slots = Enum.GetValues<ClothingSlot>();

    /// <summary>1 if a boost's chance comes up, else 0. Rolls nothing without the boost, so luck stays as it was.</summary>
    int Lucky(Boost b) => Bonus(b) is > 0 and var c && Rng.NextDouble() < c ? 1 : 0;

    /// <summary>A boost's total, held under a cap.</summary>
    /// <summary>The perks' share held under a cap, with the magic clothes on top.</summary>
    public float Capped(Boost b, float most) => Math.Min(most, PerkBonus(b)) + Gear(b);

    float _xpPart, _regenPart;

    /// <summary>Which way the farmer faces (0 down, 1 up, 2 left, 3 right): set by the scene, for the wide can.</summary>
    public int Facing { get; set; }

    /// <summary>
    /// Earns XP for something done at a tile (or at the farmer, when x and y are both 0), and
    /// levels up as often as it fills the bar: each level is a skill point.
    /// </summary>
    public void GainXp(int amount, int x, int y, List<GameEvent> ev)
    {
        if (amount <= 0) return;
        if (Bonus(Boost.XpGain) > 0)
        {
            // Scholarly perks: the extra builds up in fractions until it makes a whole point.
            _xpPart += amount * Bonus(Boost.XpGain);
            int more = (int)(_xpPart + 1e-4f);
            _xpPart -= more;
            amount += more;
        }
        Xp += amount;
        ev.Add(new(Fx.Xp, x, y, Amount: amount));
        while (Xp >= Skills.XpToNext(Level))
        {
            Xp -= Skills.XpToNext(Level);
            Level++;
            SkillPoints += Skills.PointsFor(Level);
            var gift = Achievements.GiftFor(Level);
            Give(gift);
            ev.Add(new(Fx.LevelUp, 0, 0, gift.Text, Amount: Level));
        }
    }

    /// <summary>True once an achievement's prize has been given.</summary>
    public bool PrizeClaimed(string id) => Counter("prize:" + id) > 0;

    /// <summary>
    /// Gives an achievement's prize: the gold, the experience, the thing (into the bag, or to the
    /// shipping bin when the bag is full) and any skill point. Each prize is given once.
    /// </summary>
    public Prize ClaimPrize(Achievement a, List<GameEvent> ev)
    {
        var p = Achievements.PrizeFor(a.Id, Bonus(Boost.PrizeBonus));
        if (PrizeClaimed(a.Id)) return p;
        Counters["prize:" + a.Id] = 1;
        Give(p);
        GainXp(p.Xp, -1, -1, ev);
        return p;
    }

    /// <summary>Hands over a prize's gold, thing and skill points (not its XP).</summary>
    void Give(Prize p)
    {
        Gold += p.Gold;
        if (p.Item != null && p.Count > 0)
        {
            int left = Inventory.Add(p.Item, p.Count);
            if (left > 0) Shipped.Add(new ItemStack(p.Item, left));
        }
        SkillPoints += p.Points;
    }

    /// <summary>Makes the bag as big as the Deep Pockets perks learned say.</summary>
    public void SyncBag() => Inventory.Grow(Inventory.Size + Inventory.HotbarSize * (int)MathF.Round(Bonus(Boost.BagRows)));

    public bool CanLearn(Perk p) => SkillPoints > 0 && !Has(p.Id) && (Skills.Before(p) is not { } before || Has(before.Id));

    /// <summary>Spends a skill point on a perk. Returns false if it can't be learned yet.</summary>
    public bool Learn(string id)
    {
        if (Skills.Get(id) is not { } p || !CanLearn(p)) return false;
        SkillPoints--;
        Perks.Add(id);
        switch (id)
        {
            case "deep_can":
                CanCapacity *= 2;
                Water = CanCapacity;
                break;
            case "stamina":
                MaxEnergy += 20;
                Energy += 20;
                break;
            case "tough":
                MaxHealth += HeartHp;
                Health += HeartHp;
                break;
        }
        int more = (int)p.Amount;
        switch (p.Boost)
        {
            case Boost.BagRows:
                SyncBag();
                break;
            case Boost.WaterCan:
                CanCapacity += more;
                Water += more;
                break;
            case Boost.MaxEnergy:
                MaxEnergy += more;
                Energy += more;
                break;
            case Boost.MaxHealth:
                MaxHealth += more;
                Health += more;
                break;
        }
        return true;
    }

    // ───────────────────────── Lost satchels ─────────────────────────

    public const string SatchelId = "lost_satchel";

    /// <summary>
    /// When fainting costs the farmer their things (see <see cref="WorldRules.KeepItems"/>): everything
    /// in the backpack, the hotbar and the torch slot is left in satchels on the ground near where they
    /// fell, 24 stacks to a satchel. Returns where the satchels went.
    /// </summary>
    public List<(int X, int Y)> DropSatchels(int x, int y)
    {
        var stacks = new List<ItemStack>();
        for (int i = 0; i < Inventory.Slots.Length; i++)
        {
            if (Inventory.Slots[i] is not { } st) continue;
            // A summoning item stays in the bag: there's only ever the one, and it's its farmer's.
            if (ItemDb.IsBound(st.Id) || ItemDb.IsUnique(st.Id)) continue;
            stacks.Add(st);
            Inventory.Slots[i] = null;
        }
        if (Inventory.TorchSlot[0] is { } torch) stacks.Add(torch);
        Inventory.TorchSlot[0] = null;

        var placed = new List<(int, int)>();
        var w = Outdoors;
        for (int start = 0; start < stacks.Count; start += Inventory.ChestSize)
        {
            if (SatchelSpot(w, x, y) is not { } spot)
            {
                // Nowhere to leave them: put the rest back rather than lose them.
                foreach (var st in stacks.Skip(start)) Inventory.Add(st.Id, st.Count);
                break;
            }
            w.ObjectAt(spot.X, spot.Y) = WorldObject.Placed(SatchelId);
            var slots = w.ChestAt(spot.X, spot.Y);
            Array.Clear(slots);
            for (int k = 0; k < Inventory.ChestSize && start + k < stacks.Count; k++) slots[k] = stacks[start + k];
            placed.Add(spot);
        }
        return placed;
    }

    /// <summary>The nearest free patch of open ground to (x, y), searching outwards.</summary>
    static (int X, int Y)? SatchelSpot(World w, int x, int y)
    {
        for (int r = 0; r <= 10; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int tx = x + dx, ty = y + dy;
                    if (!w.InBounds(tx, ty) || ty <= w.Horizon) continue;
                    if (w.GroundAt(tx, ty) is not (Ground.Grass or Ground.Path or Ground.Sand or Ground.Tilled)) continue;
                    if (w.ObjectAt(tx, ty).Type != ObjType.None || w.BuildingAt(tx, ty) != null || w.CropAt(tx, ty) != null) continue;
                    return (tx, ty);
                }
        return null;
    }

    /// <summary>Satchels that have been emptied crumble away.</summary>
    public void TidySatchels()
    {
        var w = World;
        foreach (var (i, slots) in w.Chests.ToList())
        {
            int x = w.XOf(i), y = w.YOf(i);
            if (w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: SatchelId } && slots.All(st => st == null))
            {
                w.ObjectAt(x, y) = default;
                w.Chests.Remove(i);
            }
        }
    }

    // ───────────────────────── Winter ─────────────────────────

    static readonly string[] SnowmanLines =
    {
        "The snowman grins his pebble grin.",
        "\"Cold out, isn't it? I love it.\"",
        "The snowman looks very proud of his stick arms.",
        "A bit of snow slides off his head. He doesn't seem to mind.",
        "\"Don't tell anyone, but I'm scared of spring.\"",
        "You straighten his scarf. He looks happier already.",
    };

    void GreetSnowman(int x, int y, List<GameEvent> ev)
    {
        string line = SnowmanLines[Rng.Next(SnowmanLines.Length)];
        // Once a day his grin lifts your spirits a little.
        if (SnowmanCheerDay != Clock.TotalDays && Energy < MaxEnergy)
        {
            SnowmanCheerDay = Clock.TotalDays;
            Energy = Math.Min(MaxEnergy, Energy + 8);
            line += " You feel a little warmer inside. (+8 energy)";
        }
        ev.Add(new(Fx.Snowman, x, y, line));
    }

    void AdmireTree(int x, int y, List<GameEvent> ev)
    {
        // A present waits under the tree from the 25th of winter.
        if (Clock.Season == Season.Winter && Clock.Day >= 25 && PresentYear != Clock.Year)
        {
            string[] gifts = { "hot_cocoa", "berry_tart", "trail_mix" };
            if (Inventory.CanAdd("hot_cocoa", 3))
            {
                PresentYear = Clock.Year;
                foreach (var g in gifts)
                    if (ItemDb.Exists(g)) Inventory.Add(g, g == "hot_cocoa" ? 3 : 1);
                Gold += 250;
                ev.Add(new(Fx.Twinkle, x, y, "A present under the tree! Hot cocoa, a berry tart, trail mix and 250g. Happy winter!", "hot_cocoa", 3));
                return;
            }
        }
        string[] lines =
        {
            "The little lights twinkle in the cold air.",
            "It smells of pine and warm wax.",
            Clock.Day < 25 ? $"{25 - Clock.Day} more days until the winter feast. Something might turn up under the tree..." : "Happy winter!",
        };
        ev.Add(new(Fx.Twinkle, x, y, lines[Rng.Next(lines.Length)]));
    }

    // ───────────────────────── Villagers ─────────────────────────

    /// <summary>Says hello. The first chat each day makes you better friends, and good friends sometimes have a gift.</summary>
    public string TalkTo(Villager v, List<GameEvent> ev)
    {
        Courting.Talked(this, v);
        string line = Bonds.HandOver(this, v, ev) ?? VillagerDb.Greeting(v, this, Rng);
        Courting.Greeted(this, v);
        // Ilse reads tomorrow's weather off tonight's sky, for a friend.
        if (Courting.SkyTonight(this, v) is { } sky) line += sky;
        bool hurt = Courting.IsHurt(v);
        // (Every hello counts for who was talked with, not only the day's first.)
        Signal(Achievements.Talks, 1, v.BondKey);
        if (!v.TalkedToday)
        {
            GainXp(2, 0, 0, ev);
            v.TalkedToday = true;
            Befriend(v, hurt ? 0 : Bonds.ForTalking(v) + (int)Bonus(Boost.Friendship));
            ev.Add(new(Fx.Talk, 0, 0, ItemId: v.Name, Amount: v.Id));
            // Hanne has a bun ready for a friend, every morning, and Bruno's drawers leak.
            if (!hurt && !v.GiftToday && Bonds.FavoursOf(v).FirstOrDefault(f => f.Daily != null && v.Hearts >= f.Hearts) is { Daily: { } daily })
            {
                bool seeds = daily == "#seeds";
                int count = seeds ? 3 : 1;
                if (seeds) daily = Bonds.SeedsToday(this);
                if (Inventory.CanAdd(daily, count))
                {
                    v.GiftToday = true;
                    Inventory.Add(daily, count);
                    string name = ItemDb.Get(daily).Name;
                    line += seeds ? $" {{wink}}And look, some {name.ToLowerInvariant()} have fallen out of a drawer. They always do, when you come by."
                        : $" {{happy}}And here's your {name.ToLowerInvariant()}, still warm.";
                    ev.Add(new(Fx.Pickup, 0, 0, $"+{count} {name}", daily, count));
                }
            }
            if (!hurt && v.Hearts >= 2 && !v.GiftToday && Rng.NextDouble() < 0.25)
            {
                v.GiftToday = true;
                string[] gifts = v.Folk == "witch" ? new[] { "mana_tonic", "dumplings", "heal_draught" } : v.Role switch
                {
                    VillagerRole.Baker => new[] { "berry_tart", "baked_potato" },
                    VillagerRole.Smith => new[] { "copper_bar", "coal" },
                    VillagerRole.Florist => new[] { "edelweiss_seeds", "sunflower_seeds" },
                    VillagerRole.Fisher => new[] { "grilled_fish" },
                    VillagerRole.Butcher => new[] { "jerky", "salami", "roast_meat" },
                    VillagerRole.Seeds => VillagerDb.Garden(Clock.Season).ToArray(),
                    VillagerRole.Buyer => new[] { "egg", "honey", "wild_berries" },
                    _ => new[] { "hot_cocoa", "trail_mix", "wild_berries" },
                };
                string gift = gifts[Rng.Next(gifts.Length)];
                if (ItemDb.Exists(gift) && Inventory.Add(gift, 1) == 0)
                {
                    line += $" Oh, and here, take this {ItemDb.Get(gift).Name.ToLowerInvariant()}. I {(v.Role is VillagerRole.Seeds or VillagerRole.Buyer ? "have" : "made")} too many.";
                    ev.Add(new(Fx.Pickup, 0, 0, $"+1 {ItemDb.Get(gift).Name}", gift, 1));
                }
            }
        }
        return line;
    }

    public bool SellTo(Villager v, string itemId, int qty, List<GameEvent> ev)
    {
        var def = ItemDb.Get(itemId);
        qty = Math.Min(qty, Inventory.Count(itemId));
        if (qty <= 0 || OfferFor(v, def) <= 0) return false;
        int pays = OfferFor(v, def, qty);
        // (A day's trade makes friends once, however many times things change hands.)
        bool first = !Counters.Any(c => c.Key.StartsWith($"sold:v{v.Id}:") && c.Value / SoldDay == Clock.TotalDays);
        Counters[$"sold:v{v.Id}:{itemId}"] = Clock.TotalDays * SoldDay + Math.Min(SoldDay - 1, Math.Max(1, SoldToday(v, itemId) + def.SellPrice * qty));
        Inventory.Remove(itemId, qty);
        Gold += pays;
        TotalEarned += pays;
        Signal("earned", pays);
        if (first) Befriend(v, 1 + (int)Bonus(Boost.Friendship));
        if (v.KeepsStand) Bump(Achievements.Shipped, qty); // selling at the stand counts as shipping
        ev.Add(new(Fx.Sell, 0, 0, $"Sold {qty} {def.Name} for {pays}g.", itemId, qty));
        return true;
    }

    /// <summary>What a piece of land costs. (Aldous finds a friend a better price.)</summary>
    public int LandPrice(TileRect r) => (int)MathF.Round(r.W * r.H * VillagerDb.LandPricePerTile(Outdoors, r) * (1 - Bonds.LandCheaper(this)) * (1 - ShopGrowth.LandARank * (Somebody("aldous") is { } a ? ShopGrowth.Rank(a) - 1 : 0)));

    public bool BuyLand(TileRect r, List<GameEvent> ev)
    {
        var problem = VillagerDb.LandProblem(Outdoors, r);
        if (problem != null)
        {
            ev.Add(new(Fx.Fail, 0, 0, problem));
            return false;
        }
        int price = LandPrice(r);
        if (Gold < price)
        {
            ev.Add(new(Fx.Fail, 0, 0, $"That plot costs {price}g."));
            return false;
        }
        Gold -= price;
        Outdoors.Layout.Owned.Add(r);
        LandBought += r.W * r.H;
        ev.Add(new(Fx.Land, r.X, r.Y, $"The land is yours! {r.W} by {r.H} tiles for {price}g.", Amount: r.W * r.H));
        return true;
    }

    // ───────────────────────── Shops ─────────────────────────

    /// <summary>In the last week of a season, Bruno has the next one's seeds too.</summary>
    public bool NextSeedsIn => Clock.Day > GameClock.DaysPerSeason - 7;

    /// <summary>What Bruno has at his stand. (While it's still small: two seeds of the season, a scarecrow and something to nibble.)</summary>
    public IReadOnlyList<ItemDef> ShopStock()
    {
        var bruno = Somebody("bruno")!;
        // The rare seeds first, if he's come that far.
        bool begun = ShopGrowth.Rank(bruno) > 1;
        var list = CropDb.All.Where(c => c.Rank > 0 && c.Rank <= ShopGrowth.Rank(bruno) && c.GrowsIn(Clock.Season)).OrderByDescending(c => c.Rank).Select(c => ItemDb.Get(c.SeedId)).ToList();
        list.AddRange(CropDb.Usual.Where(c => c.GrowsIn(Clock.Season)).OrderBy(c => begun ? 0 : c.SeedPrice).Take(begun ? 99 : 2).Select(c => ItemDb.Get(c.SeedId)));
        // In winter, spring seeds for beds kept warm by a fire; and in the last week of a season the next one's, to plan ahead.
        if (begun && (Clock.Season == Season.Winter || NextSeedsIn))
            list.AddRange(CropDb.Usual.Where(c => c.GrowsIn(Clock.Season.Next()) && !c.GrowsIn(Clock.Season)).Select(c => ItemDb.Get(c.SeedId)));
        list.Add(ItemDb.Get("scarecrow"));
        if (begun)
        {
            list.Add(ItemDb.Get("sprinkler"));
            list.Add(ItemDb.Get("iron_sprinkler"));
        }
        list.AddRange(ShopGrowth.Now(bruno).Select(o => ItemDb.Get(o.Id)));
        if (begun) list.Add(ItemDb.Get("hot_cocoa"));
        list.Add(ItemDb.Get("trail_mix"));
        if (Outdoors.FindBuilding(BuildingKind.Coop) != null) list.Add(ItemDb.Get("chick"));
        if (Outdoors.FindBuilding(BuildingKind.Barn) != null)
        {
            list.Add(ItemDb.Get("lamb"));
            list.Add(ItemDb.Get("calf"));
        }
        return list;
    }

    public IReadOnlyList<ItemDef> MerchantStock() =>
        Merchant?.Stock.Where(ItemDb.Exists).Select(ItemDb.Get).ToList() ?? new List<ItemDef>();

    /// <summary>What Bruno or a travelling merchant asks. (Bruno buys in his sprinklers, so they've no price of their own.)</summary>
    public static int PriceOf(ItemDef def, bool merchant) => merchant ? MerchantVisit.PriceOf(def) : VillagerDb.PriceOf(def);

    /// <summary>What the farmer pays here, after the Bargains path.</summary>
    public int Cost(int price) => price <= 0 ? price : Math.Max(1, (int)MathF.Round(price * (1 - Capped(Boost.Discount, 0.5f))));

    /// <summary>What the farmer pays in somebody's shop: good friends charge less.</summary>
    public int Cost(int price, Villager v, bool cross = true) => Cost((int)MathF.Round(price * (1 - Bonds.Cheaper(v, cross)) * (ShopGrowth.OpensAgain(v, Clock.TotalDays) ? 1 - ShopGrowth.OpeningOff : 1)));

    /// <summary>How many of something a villager still has today: what's picked in the morning runs out (see <see cref="VillagerDb.Picked"/>).</summary>
    public int LeftAt(Villager v, ItemDef def)
    {
        if (GoneToTheCity(v, def)) return 0;
        int all = VillagerDb.Picked(v, def, Clock.TotalDays);
        return all == int.MaxValue ? all : Math.Max(0, all - TakenToday(v, def.Id));
    }

    /// <summary>What Tobiah pays extra for today can't be had from the garden shop next door: he has been there first.</summary>
    public bool GoneToTheCity(Villager v, ItemDef def) => v.Role == VillagerRole.Seeds && Somebody("tobiah") is { } t && IsWanted(t, def);

    // (The day it was and how many, in one number: yesterday's doesn't count any more.)
    int TakenToday(Villager v, string id) => Counter($"took:v{v.Id}:{id}") is var n && n / 100 == Clock.TotalDays ? n % 100 : 0;

    /// <summary>Buys something in a villager's shop, at the price the farmer gets there; no more than there is.</summary>
    public bool BuyFrom(Villager v, string itemId, int qty, List<GameEvent> ev)
    {
        var def = ItemDb.Get(itemId);
        int left = LeftAt(v, def);
        if (left <= 0)
        {
            ev.Add(new(Fx.Fail, 0, 0, GoneToTheCity(v, def) ? "Tobiah has had all of those today, for the city." : "Sold out for today."));
            return false;
        }
        qty = Math.Min(qty, left);
        if (!Buy(itemId, qty, ev, unitPrice: Cost(VillagerDb.PriceAt(v, def), v))) return false;
        if (left != int.MaxValue) Counters[$"took:v{v.Id}:{itemId}"] = Clock.TotalDays * 100 + TakenToday(v, itemId) + qty;
        return true;
    }

    // ── Nobody can use sixty radishes: the first of a thing fetch the full price, and after a while each a little less, until the morning ──

    /// <summary>However many they've had, they never pay less than this much of the price.</summary>
    public const float PaysAtLeast = 0.6f;
    const int SoldDay = 100_000;

    /// <summary>What somebody takes of one thing in a day at the full price, in gold's worth of it. It grows with their shop.</summary>
    public int Appetite(Villager? v) => (int)((v is { KeepsStand: false } ? 700 : 900) * (VillageWorks.Done(this, VillageWorks.Market) ? 1.5f : 1) * (1 + 0.5f * ((v == null ? 1 : ShopGrowth.Rank(v)) - 1)));

    // (The day it was and what it was worth, in one number, as with what's been bought.)
    int SoldToday(Villager v, string id) => Counter($"sold:v{v.Id}:{id}") is var n && n / SoldDay == Clock.TotalDays ? n % SoldDay : 0;

    static float Rate(int had, int appetite) => had < appetite ? 1 : Math.Max(PaysAtLeast, 1 - (1 - PaysAtLeast) * (had - appetite) / (3f * appetite));

    /// <summary>How much of the price somebody still pays for the next one of these today: 1 until they've had their fill. What the city is crying out for never gets too much.</summary>
    public float MarketRate(Villager v, ItemDef def) => IsCreative || IsWanted(v, def) ? 1 : Rate(SoldToday(v, def.Id), Appetite(v));

    /// <summary>What a villager pays for the next one of something, today; 0 if they don't want it.</summary>
    public int OfferFor(Villager v, ItemDef def) => OfferFor(v, def, 1);

    /// <summary>What a villager pays for so many of something at once.</summary>
    public int OfferFor(Villager v, ItemDef def, int qty)
    {
        int full = FullOfferFor(v, def), sum = 0;
        if (full <= 0 || IsCreative || IsWanted(v, def)) return full * qty;
        int had = SoldToday(v, def.Id), appetite = Appetite(v);
        for (int i = 0; i < qty; i++) sum += Math.Max(1, (int)MathF.Round(full * Rate(had + i * def.SellPrice, appetite)));
        return sum;
    }

    /// <summary>What the crate by the stand brings overnight. It goes the same way as what Tobiah buys, so he has had his fill of the same things.</summary>
    public List<SaleLine> CrateSales()
    {
        var stand = Somebody("tobiah");
        var had = new Dictionary<string, int>();
        var lines = new List<SaleLine>();
        foreach (var st in Shipped)
        {
            var def = st.Def;
            int before = had.TryGetValue(st.Id, out int n) ? n : stand == null ? 0 : SoldToday(stand, st.Id), appetite = Appetite(stand);
            bool always = IsCreative || stand != null && IsWanted(stand, def);
            float sum = 0;
            for (int i = 0; i < st.Count; i++) sum += def.SellPrice * ShipRate * (always ? 1 : Rate(before + i * def.SellPrice, appetite));
            had[st.Id] = before + st.Count * def.SellPrice;
            lines.Add(new SaleLine(st.Id, st.Count, (int)MathF.Round(sum)));
        }
        return lines;
    }

    /// <summary>What a villager pays for something, after the Selling path, before they've had their fill of it; 0 if they don't want it.</summary>
    public int FullOfferFor(Villager v, ItemDef def) => v.KeepsStand
        // Tobiah pays what the crate would, the world's shipping rate included, but on the spot.
        ? VillagerDb.BuyFactor(v, def) > 0 ? (int)MathF.Round(def.SellPrice * ShipRate * (1 + Bonds.Pays(v) + ShopGrowth.PaysARank * (ShopGrowth.Rank(v) - 1) + (IsWanted(v, def) ? ShopGrowth.WantedPays(v) : 0))) : 0
        : (int)MathF.Round(VillagerDb.OfferFor(v, def) * (1 + Bonus(Boost.SellPrice) + Bonds.Pays(v)));

    /// <summary>The city asked for this today: Tobiah pays a good deal more for it.</summary>
    public bool IsWanted(Villager v, ItemDef def) => v.KeepsStand && ShopGrowth.Wanted(v, Clock.Season, Clock.TotalDays).Contains(def.Id);

    /// <summary>What the shipping bin pays for each gold of an item's price.</summary>
    public float ShipRate => Rules.ShippingPays * (1 + Bonus(Boost.SellPrice));

    public bool Buy(string itemId, int qty, List<GameEvent> ev, bool merchant = false, int? unitPrice = null)
    {
        var def = ItemDb.Get(itemId);
        if (def.Kind is ItemKind.Clothing or ItemKind.Animal) qty = 1;
        int price = (unitPrice ?? Cost(PriceOf(def, merchant))) * qty;
        if (Gold < price)
        {
            ev.Add(new(Fx.Fail, 0, 0, "Not enough gold."));
            return false;
        }

        switch (def.Kind)
        {
            case ItemKind.Clothing:
                if (!OwnedClothes.Add(itemId))
                {
                    ev.Add(new(Fx.Fail, 0, 0, "You already have that."));
                    return false;
                }
                Gold -= price;
                ev.Add(new(Fx.Buy, 0, 0, $"Bought the {def.Name}. Wear it from the Clothes tab of your backpack.", itemId, 1));
                return true;

            case ItemKind.Animal:
            {
                if (AnimalsKeptBy != null)
                {
                    ev.Add(new(Fx.Fail, 0, 0, $"Only {AnimalsKeptBy} can buy animals for this farm."));
                    return false;
                }
                var kind = Animal.KindFor(itemId)!.Value;
                var home = HomeWithRoom(kind);
                if (home == null)
                {
                    ev.Add(new(Fx.Fail, 0, 0, kind == AnimalKind.Chicken ? "Your coops are full." : "Your barns are full."));
                    return false;
                }
                Gold -= price;
                var a = new Animal
                {
                    Id = Animals.Count == 0 ? 1 : Animals.Max(x => x.Id) + 1,
                    Kind = kind,
                    Home = home.Id,
                    Name = Animal.RandomName(Rng, Animals),
                };
                Animals.Add(a);
                ev.Add(new(Fx.Buy, 0, 0, $"{a.Name} the {def.Name.ToLowerInvariant()} moved into your {BlueprintDb.Get(home.Kind).Name.ToLowerInvariant()}!", itemId, 1));
                return true;
            }
        }

        if (!Inventory.CanAdd(itemId, qty))
        {
            ev.Add(new(Fx.Fail, 0, 0, "Your backpack is full."));
            return false;
        }
        Gold -= price;
        Inventory.Add(itemId, qty);
        ev.Add(new(Fx.Buy, 0, 0, $"Bought {qty} {def.Name}", itemId, qty));
        return true;
    }

    Building? HomeWithRoom(AnimalKind kind)
    {
        var homeKind = kind == AnimalKind.Chicken ? BuildingKind.Coop : BuildingKind.Barn;
        return Outdoors.Buildings.FirstOrDefault(b => b.Kind == homeKind && Animals.Count(a => a.Home == b.Id) < b.AnimalRoom);
    }

    /// <summary>What a loft more on a coop or a barn costs: room for as many animals again.</summary>
    public static (int Gold, Need[] Needs) LoftCost(Building b) => (b.Kind, b.Lofts) switch
    {
        (BuildingKind.Coop, 0) => (600, new[] { new Need("wood", 100), new Need("stone", 30) }),
        (BuildingKind.Coop, _) => (1200, new[] { new Need("wood", 160), new Need("stone", 60), new Need("iron_bar", 4) }),
        (_, 0) => (900, new[] { new Need("wood", 140), new Need("stone", 60) }),
        _ => (1800, new[] { new Need("wood", 220), new Need("stone", 100), new Need("iron_bar", 6) }),
    };

    /// <summary>Why a loft can't be built on, or null if it can.</summary>
    public string? CantAddLoft(Building b)
    {
        if (!b.HoldsAnimals || b.Lofts >= Building.MostLofts) return "It's as tall as it can be.";
        var (gold, needs) = LoftCost(b);
        if (IsCreative) return null;
        if (Gold < gold) return $"The builders want {gold}g.";
        return needs.FirstOrDefault(n => Inventory.Count(n) < n.Count) is { Item: { } missing } ? $"There isn't enough {ItemDb.Get(missing).Name.ToLowerInvariant()}." : null;
    }

    public bool AddLoft(Building b)
    {
        if (CantAddLoft(b) != null) return false;
        var (gold, needs) = LoftCost(b);
        if (!IsCreative)
        {
            Gold -= gold;
            foreach (var n in needs) Inventory.Remove(n);
        }
        b.Style = b.Lofts + 1;
        return true;
    }

    // ───────────────────────── Clothes ─────────────────────────

    /// <summary>Puts on an owned piece of clothing. Wearing a hat or cloak again takes it off.</summary>
    public void Wear(string clothingId, List<GameEvent> ev)
    {
        var c = ClothingDb.Get(clothingId);
        if (c == null || !OwnedClothes.Contains(clothingId)) return;
        // Hats, cloaks and the accessories come off again; tops, bottoms and shoes are only swapped.
        bool off = Look.Worn(c.Slot) == clothingId && c.Slot is not (ClothingSlot.Top or ClothingSlot.Bottom or ClothingSlot.Shoes);
        Look.Wear(c.Slot, off ? "" : clothingId);
        if (c.Powers.Any(p => p.Boost == Boost.BagRows)) SyncBag();
        ev.Add(new(Fx.Wear, 0, 0, ItemId: clothingId));
    }

    // ───────────────────────── Animals ─────────────────────────

    public void PetGoat(List<GameEvent> ev)
    {
        if (GoatPettedToday)
        {
            ev.Add(new(Fx.Message, 0, 0, "Pebble is happily chewing on some clover."));
            return;
        }
        GoatPettedToday = true;
        GoatHearts = Math.Min(10, GoatHearts + 1 + Lucky(Boost.AnimalLove));
        ev.Add(new(Fx.Pet, 0, 0, GoatHearts >= 3 ? "Pebble nuzzles your hand." : "Pebble bleats happily."));
        if (GoatHearts >= 3) Give("goat_milk", 1, 0, 0, ev);
    }

    public void Pet(Animal a, List<GameEvent> ev)
    {
        if (a.PettedToday)
        {
            ev.Add(new(Fx.Message, 0, 0, $"{a.Name} looks content."));
            return;
        }
        a.PettedToday = true;
        a.Hearts = Math.Min(10, a.Hearts + 1 + Lucky(Boost.AnimalLove));
        string sound = a.Kind switch { AnimalKind.Chicken => "clucks", AnimalKind.Sheep => "baas", _ => "moos" };
        ev.Add(new(Fx.Pet, 0, 0, $"{a.Name} {sound} happily.", Amount: (int)a.Kind + 1));
    }

    void Collect(Building b, int x, int y, List<GameEvent> ev)
    {
        if (b.Produce.Count == 0)
        {
            int n = Animals.Count(a => a.Home == b.Id);
            string what = b.Kind == BuildingKind.Coop ? "chickens" : "animals";
            ev.Add(new(Fx.Message, x, y, n == 0
                ? $"It's empty. Bruno sells {(b.Kind == BuildingKind.Coop ? "chicks" : "lambs and calves")} at his stall."
                : $"Nothing to collect yet. Your {what} make something each morning."));
            return;
        }
        foreach (var st in b.Produce.ToList())
        {
            int left = Inventory.Add(st.Id, st.Count);
            int got = st.Count - left;
            if (got > 0)
            {
                ev.Add(new(Fx.Collect, x, y, $"+{got} {st.Def.Name}", st.Id, got));
                GainXp(got, x, y, ev);
            }
            st.Count = left;
            if (left > 0)
            {
                ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
                break;
            }
        }
        b.Produce.RemoveAll(st => st.Count <= 0);
    }
}
