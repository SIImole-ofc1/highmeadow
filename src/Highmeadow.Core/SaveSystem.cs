using System.Text.Json;

namespace Highmeadow.Core;

/// <summary>One map in a save: the valley, or the inside of a house.</summary>
public sealed class MapData
{
    public int BuildingId { get; set; }

    /// <summary>The first column: below 0 once the valley has grown west.</summary>
    public int MinX { get; set; }

    /// <summary>How many columns there are.</summary>
    public int Width { get; set; }
    public int Height { get; set; }
    public int Horizon { get; set; }
    public TileRect Farm { get; set; }
    public WorldLayout? Layout { get; set; }
    public string Ground { get; set; } = "";
    public string Level { get; set; } = "";
    public string Watered { get; set; } = "";
    public List<SavedObject> Objects { get; set; } = new();
    public List<SavedCrop> Crops { get; set; } = new();
    public List<Building> Buildings { get; set; } = new();
    public List<SavedChest> Chests { get; set; } = new();
    public List<OreBed> OreBeds { get; set; } = new();
    public List<GroundDrop> Drops { get; set; } = new();
    public int Theme { get; set; }
    public List<Lair> Lairs { get; set; } = new();
}

public sealed class SaveData
{
    public const int CurrentVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public string Name { get; set; } = "";
    public int Seed { get; set; }
    public int Year { get; set; }
    public Season Season { get; set; }
    public int Day { get; set; }
    public int Minutes { get; set; } = GameClock.DayStart;
    public int Gold { get; set; }
    public float Energy { get; set; }
    public int MaxEnergy { get; set; }
    /// <summary>-1 in worlds saved before hearts, which start with full health.</summary>
    public int Health { get; set; } = -1;
    /// <summary>-1 in saves from before magic: full.</summary>
    public float Mana { get; set; } = -1;
    public int MaxHealth { get; set; }
    public int Water { get; set; }
    public int CanCapacity { get; set; }
    public Weather Weather { get; set; }
    public int GoatHearts { get; set; }
    public bool GoatPettedToday { get; set; }
    public int Selected { get; set; }
    public List<ItemStack?> Slots { get; set; } = new();
    public ItemStack? Torch { get; set; }
    public List<ItemStack> Shipped { get; set; } = new();

    public Appearance Look { get; set; } = new();
    public List<string> OwnedClothes { get; set; } = new();
    public List<string> Favourites { get; set; } = new();
    public List<Animal> Animals { get; set; } = new();
    public List<Pet>? Pets { get; set; }
    public List<Steed>? Steeds { get; set; }
    public int SteedNow { get; set; }
    public MerchantVisit? Merchant { get; set; }
    public int DaysSinceMerchant { get; set; }
    public int FishCaught { get; set; }
    public int SlimesDefeated { get; set; }
    public int TotalEarned { get; set; }
    public int LandBought { get; set; }
    public Dictionary<string, int>? Works { get; set; }
    public Appearance? StatueOf { get; set; }
    public string? StatueName { get; set; }
    public int SnowmanCheerDay { get; set; }
    public int PresentYear { get; set; }
    public Dictionary<string, int> Counters { get; set; } = new();
    public Cheats? Cheats { get; set; }
    /// <summary>Potions still working.</summary>
    public List<Brew>? Brews { get; set; }
    public Dictionary<string, int> Achieved { get; set; } = new();
    public List<string> Visited { get; set; } = new();

    public int Level { get; set; }
    public int Xp { get; set; }
    public int SkillPoints { get; set; }
    /// <summary>The superpowers learned ("fire:2:1": twice quicker, once stronger), and what's on the four keys.</summary>
    public List<string>? Powers { get; set; }
    public List<string>? PowerSlots { get; set; }
    public List<string> Perks { get; set; } = new();

    /// <summary>Null in worlds saved before the new world choices: they play by the usual rules.</summary>
    public WorldRules? Rules { get; set; }

    /// <summary>Null in worlds saved before waystones, which get their home stone when loaded.</summary>
    public List<Waystone>? Waystones { get; set; }
    public List<Villager> Villagers { get; set; } = new();
    /// <summary>
    /// This farmer's friendships, by <see cref="Villager.BondKey"/>. The villagers are the world's, but every farmer
    /// playing in it has their own friends. Null in saves from before that: there they're on the villagers alone.
    /// </summary>
    public Dictionary<string, Bond>? Bonds { get; set; }
    /// <summary>How far Bruno and Baba Yaga have come (the others' is with them, in <see cref="Villagers"/>).</summary>
    public Dictionary<string, Standing>? Standings { get; set; }
    /// <summary>Null in worlds saved before the shops grew with the farmer's levels.</summary>
    public int? ShopLevel { get; set; }
    public int ShopGoal { get; set; }

    /// <summary>Where the farmer was standing: 0 outdoors or a building's id, and the position in pixels.</summary>
    public int Location { get; set; }

    /// <summary>Castles and crypts whose golem has been beaten.</summary>
    public List<int> BossesBeaten { get; set; } = new();
    /// <summary>Summoning items somebody holds, or whose boss is up.</summary>
    public List<SummonRecord> SummonLocks { get; set; } = new();
    public float PlayerX { get; set; } = -1;
    public float PlayerY { get; set; } = -1;

    public MapData Outdoors { get; set; } = new();
    public List<MapData> Interiors { get; set; } = new();
}

public sealed record SavedObject(int I, ObjType Type, byte Variant, sbyte Hp, string? Item);

public sealed record SavedCrop(int I, string CropId, int Stage, int DaysInStage, bool Dead);

public sealed record SavedChest(int I, List<ItemStack?> Slots);

/// <summary>Where the farmer is standing, kept with the save.</summary>
public readonly record struct SavedSpot(int Location, float X, float Y);

/// <summary>Saves a world as JSON.</summary>
public static class SaveSystem
{
    public static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    /// <summary>The game's folder for saves and settings.</summary>
    public static string AppDir => Elsewhere ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Highmeadow");

    /// <summary>A test run of the real game keeps its worlds and settings in a folder of its own, named by HIGHMEADOW_DIR.</summary>
    static readonly string? Elsewhere = Environment.GetEnvironmentVariable("HIGHMEADOW_DIR") is { Length: > 0 } dir ? dir : null;

    /// <summary>The single save file used before worlds existed (version 1.0.3 and older).</summary>
    public static string DefaultPath => Path.Combine(AppDir, "save.json");

    public static bool Exists(string? path = null) => File.Exists(path ?? DefaultPath);

    public static void Save(GameState s, string? path = null, SavedSpot? spot = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(ToData(s, spot), Options);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, path, overwrite: true);
    }

    public static GameState Load(string? path = null) => Load(path, out _);

    public static GameState Load(string? path, out SavedSpot? spot)
    {
        path ??= DefaultPath;
        var json = File.ReadAllText(path);
        using (var doc = JsonDocument.Parse(json))
        {
            if (!doc.RootElement.TryGetProperty("Version", out var v) || v.GetInt32() < 2)
            {
                spot = null;
                return FromVersion1(doc.RootElement);
            }
        }
        var data = JsonSerializer.Deserialize<SaveData>(json, Options) ?? throw new InvalidDataException("Save file is empty.");
        return FromData(data, out spot);
    }

    public static SaveData ToData(GameState s, SavedSpot? spot = null)
    {
        var d = new SaveData
        {
            Name = s.Name,
            Seed = s.Seed,
            Year = s.Clock.Year,
            Season = s.Clock.Season,
            Day = s.Clock.Day,
            Minutes = s.Clock.Minutes,
            Gold = s.Gold,
            Energy = s.Energy,
            MaxEnergy = s.MaxEnergy,
            Health = s.Health,
            Mana = s.Mana,
            MaxHealth = s.MaxHealth,
            Water = s.Water,
            CanCapacity = s.CanCapacity,
            Weather = s.Weather,
            GoatHearts = s.GoatHearts,
            GoatPettedToday = s.GoatPettedToday,
            Selected = s.Inventory.Selected,
            Slots = s.Inventory.Slots.Select(x => x?.Copy()).ToList(),
            Torch = s.Inventory.Torch?.Copy(),
            Shipped = s.Shipped.Select(x => x.Copy()).ToList(),
            Look = s.Look.Clone(),
            OwnedClothes = s.OwnedClothes.ToList(),
            Favourites = s.Favourites.ToList(),
            Animals = s.Animals.ToList(),
            Pets = s.Pets.Count > 0 ? s.Pets.ToList() : null,
            Steeds = s.Steeds.Count > 0 ? s.Steeds.ToList() : null,
            SteedNow = s.SteedNow,
            Merchant = s.Merchant,
            DaysSinceMerchant = s.DaysSinceMerchant,
            FishCaught = s.FishCaught,
            SlimesDefeated = s.SlimesDefeated,
            TotalEarned = s.TotalEarned,
            LandBought = s.LandBought,
            Works = s.Works.Count > 0 ? new Dictionary<string, int>(s.Works) : null,
            StatueOf = s.StatueOf?.Clone(),
            StatueName = s.StatueOf == null ? null : s.StatueName,
            SnowmanCheerDay = s.SnowmanCheerDay,
            PresentYear = s.PresentYear,
            Counters = new Dictionary<string, int>(s.Counters),
            Cheats = s.IsCreative ? s.Cheats.Clone() : null,
            Brews = s.Brews.Count > 0 ? s.Brews.Select(b => new Brew { Potion = b.Potion, Boost = b.Boost, Amount = b.Amount, Until = b.Until }).ToList() : null,
            Achieved = new Dictionary<string, int>(s.Achieved),
            Visited = s.Visited.ToList(),
            Rules = s.Rules.Clone(),
            Level = s.Level,
            Xp = s.Xp,
            SkillPoints = s.SkillPoints,
            Perks = s.Perks.ToList(),
            Powers = s.PowersKnown.Count > 0 ? s.PowersAsText() : null,
            PowerSlots = s.PowersKnown.Count > 0 ? s.SlotsAsText() : null,
            Waystones = s.Waystones.Select(w => new Waystone { X = w.X, Y = w.Y, Name = w.Name, Starred = w.Starred }).ToList(),
            Villagers = s.Villagers.ToList(),
            Standings = s.Loners.ToDictionary(v => v.BondKey, v => v.Standing),
            ShopLevel = s.ShopLevel,
            ShopGoal = s.ShopGoal,
            Bonds = s.Everybody.Concat(s.RoadFolk).Where(v => v.Bond.Any).DistinctBy(v => v.BondKey).ToDictionary(v => v.BondKey, v => v.Bond),
            Outdoors = ToMap(s.Outdoors),
            Interiors = s.Interiors.Values.Where(r => !r.IsSomebodys).Select(ToMap).ToList(), // (shops are always as they were)
            BossesBeaten = s.BossesBeaten.ToList(),
            SummonLocks = s.SummonLocks.Values.ToList(),
        };
        if (spot is { } p)
        {
            d.Location = p.Location;
            d.PlayerX = p.X;
            d.PlayerY = p.Y;
        }
        return d;
    }

    public static MapData ToMap(World w)
    {
        var m = new MapData
        {
            BuildingId = w.BuildingId,
            MinX = w.MinX,
            Width = w.Span,
            Height = w.Height,
            Horizon = w.Horizon,
            Farm = w.Farm,
            Layout = w.IsInterior ? null : w.Layout,
            Ground = Convert.ToBase64String(w.Ground.Select(g => (byte)g).ToArray()),
            Level = Convert.ToBase64String(w.Level),
            Watered = Convert.ToBase64String(w.Watered.Select(b => b ? (byte)1 : (byte)0).ToArray()),
            Buildings = w.Buildings.Select(b => new Building(b.Kind, b.X, b.Y, b.W, b.H)
            {
                Id = b.Id,
                Style = b.Style,
                Grown = b.Grown,
                ReadyOn = b.ReadyOn,
                Produce = b.Produce.Select(p => p.Copy()).ToList(),
                Home = b.Home?.Copy(),
            }).ToList(),
            Chests = w.Chests.Where(c => c.Value.Any(st => st != null))
                .Select(c => new SavedChest(c.Key, c.Value.Select(st => st?.Copy()).ToList())).ToList(),
            OreBeds = w.OreBeds.Select(b => new OreBed { X = b.X, Y = b.Y, Ore = b.Ore, Days = b.Days }).ToList(),
            Drops = w.Drops.Select(d => new GroundDrop { Id = d.Id, Count = d.Count, X = d.X, Y = d.Y }).ToList(),
            Theme = w.Theme,
            Lairs = w.Lairs.Select(l => new Lair { X = l.X, Y = l.Y, Kind = l.Kind, Guard = l.Guard }).ToList(),
        };
        for (int i = 0; i < w.Objects.Length; i++)
        {
            var o = w.Objects[i];
            if (!o.IsEmpty) m.Objects.Add(new SavedObject(i, o.Type, o.Variant, o.Hp, o.Item));
            var c = w.Crops[i];
            if (c != null) m.Crops.Add(new SavedCrop(i, c.CropId, c.Stage, c.DaysInStage, c.Dead));
        }
        return m;
    }

    public static World FromMap(MapData m)
    {
        var w = new World(m.Width, m.Height, m.Horizon, m.MinX) { Farm = m.Farm, BuildingId = m.BuildingId, Theme = m.Theme };
        w.Lairs.AddRange(m.Lairs);
        if (m.BuildingId == 0) w.Layout = m.Layout ?? WorldLayout.Legacy(m.Width, m.Farm);
        var ground = Convert.FromBase64String(m.Ground);
        var level = Convert.FromBase64String(m.Level);
        var watered = Convert.FromBase64String(m.Watered);
        if (ground.Length != w.Ground.Length || watered.Length != w.Watered.Length || level.Length != w.Level.Length)
            throw new InvalidDataException("Save file map size does not match.");
        for (int i = 0; i < ground.Length; i++)
        {
            w.Ground[i] = (Ground)ground[i];
            w.Level[i] = level[i];
            w.Watered[i] = watered[i] != 0;
        }
        foreach (var o in m.Objects.Where(o => o.I >= 0 && o.I < w.Objects.Length))
        {
            if (o.Type == ObjType.Placed && (o.Item == null || !ItemDb.Exists(o.Item))) continue;
            w.Objects[o.I] = new WorldObject { Type = o.Type, Variant = o.Variant, Hp = o.Hp, Item = o.Item };
        }
        foreach (var c in m.Crops.Where(c => CropDb.Exists(c.CropId) && c.I >= 0 && c.I < w.Crops.Length))
            w.Crops[c.I] = new Crop(c.CropId) { Stage = c.Stage, DaysInStage = c.DaysInStage, Dead = c.Dead };
        foreach (var b in m.Buildings)
            w.AddBuilding(new Building(b.Kind, b.X, b.Y, b.W, b.H)
            {
                Id = b.Id,
                Style = b.Style,
                Grown = b.Grown,
                ReadyOn = b.ReadyOn,
                Produce = b.Produce.Where(p => ItemDb.Exists(p.Id)).ToList(),
                Home = HomePlans.Checked(b.Home, b.Kind),
            });
        foreach (var chest in m.Chests)
        {
            var slots = new ItemStack?[Inventory.ChestSize];
            for (int i = 0; i < slots.Length && i < chest.Slots.Count; i++)
            {
                var st = chest.Slots[i];
                if (st != null && ItemDb.Exists(st.Id) && st.Count > 0) slots[i] = st.Copy();
            }
            w.Chests[chest.I] = slots;
        }
        w.OreBeds.AddRange(m.OreBeds.Where(b => ItemDb.Exists(b.Ore)));
        w.Drops.AddRange(m.Drops.Where(d => ItemDb.Exists(d.Id) && d.Count > 0));
        return w;
    }

    public static GameState FromData(SaveData d) => FromData(d, out _);

    public static GameState FromData(SaveData d, out SavedSpot? spot)
    {
        var s = new GameState(FromMap(d.Outdoors), d.Seed)
        {
            Name = string.IsNullOrWhiteSpace(d.Name) ? "Highmeadow" : d.Name,
            Gold = d.Gold,
            Energy = d.Energy,
            MaxEnergy = d.MaxEnergy,
            MaxHealth = d.MaxHealth > 0 ? d.MaxHealth : 100,
            Water = d.Water,
            CanCapacity = d.CanCapacity,
            Weather = d.Weather,
            GoatHearts = d.GoatHearts,
            GoatPettedToday = d.GoatPettedToday,
            Look = d.Look ?? new Appearance(),
            Merchant = d.Merchant,
            DaysSinceMerchant = d.DaysSinceMerchant,
            FishCaught = d.FishCaught,
            SlimesDefeated = d.SlimesDefeated,
            TotalEarned = d.TotalEarned,
            LandBought = d.LandBought,
            Works = d.Works ?? new(),
            StatueOf = d.StatueOf,
            StatueName = d.StatueName ?? "",
            SnowmanCheerDay = d.SnowmanCheerDay,
            PresentYear = d.PresentYear,
        };
        foreach (var m in d.Interiors)
        {
            if (m.Theme >= ShopRooms.ThemeBase) continue;
            // Castles and crypts from before they grew are built afresh, bigger and with a golem, the next
            // time they're entered (unless the farmer was saved standing in one).
            if (m.Theme is Dungeons.CastleTheme or Dungeons.CryptTheme && m.BuildingId != d.Location
                && m.Width < Dungeons.InteriorSize(m.Theme == Dungeons.CastleTheme).W) continue;
            var room = FromMap(m);
            // Houses from before they could have more than one room are laid out anew, with everything where it was.
            if (s.Outdoors.BuildingById(m.BuildingId) is { } house && HomePlans.IsOld(room, house))
            {
                room = HomePlans.Moved(room, house);
                if (d.Location == m.BuildingId && d.PlayerX >= 0)
                {
                    d.PlayerX += HomePlans.OldOffset.X * World.Tile;
                    d.PlayerY += HomePlans.OldOffset.Y * World.Tile;
                }
            }
            s.Interiors[m.BuildingId] = room;
        }
        s.BossesBeaten.UnionWith(d.BossesBeaten ?? new());
        foreach (var r in d.SummonLocks ?? new())
            if (Summons.IsSummon(r.Item)) s.SummonLocks[r.Item] = r;
        s.Health = d.Health < 0 ? s.MaxHealth : Math.Min(d.Health, s.MaxHealth);
        s.Clock.Year = d.Year;
        s.Clock.Season = d.Season;
        s.Clock.Day = d.Day;
        s.Clock.Minutes = Math.Clamp(d.Minutes, GameClock.DayStart, GameClock.NightEnd - GameClock.MinutesPerTick);
        RestoreBag(s, d.Slots, d.Selected);
        if (d.Torch is { Id: Inventory.TorchId, Count: > 0 } torch) s.Inventory.TorchSlot[0] = new ItemStack(torch.Id, Math.Min(torch.Count, torch.Def.MaxStack));
        foreach (var st in d.Shipped.Where(st => ItemDb.Exists(st.Id))) s.Shipped.Add(st.Copy());
        foreach (var c in d.OwnedClothes.Where(c => ClothingDb.Get(c) != null)) s.OwnedClothes.Add(c);
        foreach (var f in (d.Favourites ?? new()).Where(ItemDb.Exists).Distinct().Take(GameState.MaxFavourites)) s.Favourites.Add(f);
        foreach (var (k, n) in d.Counters ?? new()) if (n > 0) s.Counters[k] = n;
        if (d.Cheats is { } cheats) s.Cheats = cheats.Clone();
        if (d.Brews != null) s.Brews.AddRange(d.Brews.Where(b => b.Until > s.Now));
        // Worlds from the days without the torch box (1.0.69 to 1.0.73): torches in the bag move into it, once.
        if (s.Counter("torchbox") == 0)
        {
            for (int i = 0; i < s.Inventory.Slots.Length; i++) s.Inventory.StowTorches(i);
            s.Bump("torchbox");
        }
        // Worlds from before the accessories (1.0.77): the wardrobe gets the starter ones, once.
        if (s.Counter("accessories") == 0)
        {
            foreach (var c in ClothingDb.All.Where(c => c.Starter && c.Accessory)) s.OwnedClothes.Add(c.Id);
            s.Bump("accessories");
        }
        foreach (var (k, day) in d.Achieved ?? new()) if (Achievements.Get(k) != null) s.Achieved[k] = day;
        foreach (var v in d.Visited ?? new()) s.Visited.Add(v);
        s.Level = Math.Max(0, d.Level);
        s.Xp = Math.Max(0, d.Xp);
        s.SkillPoints = Math.Max(0, d.SkillPoints);
        foreach (var p in d.Perks ?? new()) if (Skills.Get(p) != null) s.Perks.Add(p);
        s.TakePowers(d.Powers, d.PowerSlots);
        s.SyncBag();
        s.Mana = d.Mana < 0 ? s.MaxMana : Math.Min(d.Mana, s.MaxMana); // after the perks: Deep Well holds more
        if (d.Rules is { } rules)
        {
            s.Rules = rules.Clone();
            if (!Enum.IsDefined(s.Rules.Difficulty)) s.Rules.Difficulty = Difficulty.Normal;
        }
        s.Animals.AddRange(d.Animals.Where(a => s.Outdoors.BuildingById(a.Home) != null));
        if (d.Pets != null) s.Pets.AddRange(d.Pets.Where(p => Pets.Exists(p.Breed)));
        if (d.Steeds != null) s.Steeds.AddRange(d.Steeds);
        s.SteedNow = d.SteedNow;
        s.Villagers.AddRange(d.Villagers.Where(v => s.Outdoors.BuildingById(v.HomeId) != null));
        // Every town has had a bakery since version 1.0.55: one opens in any town that hadn't.
        VillagerDb.OpenBakeries(s.Villagers, s.Outdoors.Layout);
        // Since 1.0.92 the farm has its own village down the road, with the market stand in place of the old box.
        if (!s.Outdoors.Layout.HomeVillage && GameState.CanGrow(s.Outdoors)
            && WorldGen.PlaceHomeVillage(s.Outdoors, s.Seed) is { } home)
        {
            WorldGen.TidyHomeVillage(s.Outdoors, s.Seed);
            s.Villagers.AddRange(VillagerDb.ForHomeVillage(home, s.Villagers));
        }
        // Since 1.0.93 it stands round the cabin: one built down the road moves there, if all of it fits.
        if (GameState.CanGrow(s.Outdoors) && WorldGen.MoveHomeVillage(s.Outdoors, s.Seed) is { } moved)
        {
            WorldGen.TidyHomeVillage(s.Outdoors, s.Seed);
            VillagerDb.MoveIn(s.Villagers, moved.Site);
            foreach (int id in moved.Gone) s.Interiors.Remove(id);
        }
        // Since 1.1.15 the farmer's house stands in the village, across the road from the fountain, and Bruno by it.
        var doorstep = GameState.CanGrow(s.Outdoors) ? WorldGen.MoveIntoVillage(s.Outdoors) : null;
        s.MovedIn = doorstep != null;
        // Since 1.1.27 Ilse and Vesna live there too.
        if (GameState.CanGrow(s.Outdoors) && WorldGen.JoinHomeVillage(s.Outdoors, s.Seed)) WorldGen.TidyHomeVillage(s.Outdoors, s.Seed);
        VillagerDb.Join(s.Villagers, s.Outdoors.Layout);
        // Everybody's friendships with this farmer.
        if (d.Bonds != null)
            foreach (var v in s.Everybody.Concat(s.RoadFolk)) v.Bond = d.Bonds.TryGetValue(v.BondKey, out var bond) && bond != null ? bond : new Bond();
        if (d.Standings != null)
            foreach (var v in s.Loners) if (d.Standings.TryGetValue(v.BondKey, out var st) && st != null) v.Standing = st;
        ShopGrowth.Begin(s, d.ShopLevel, d.ShopGoal);
        s.RefreshFriends();

        if (GameState.CanGrow(s.Outdoors)) Homestead.GrowPonds(s.Outdoors);
        // (A pond from before fish came by themselves may be standing empty.)
        foreach (var b in s.Outdoors.Buildings) if (b.Kind == BuildingKind.FishPond && b.Produce.Count == 0) Homestead.Stock(b, s.Rng, 5);
        spot = null;
        if (d.PlayerX >= 0 && d.PlayerY >= 0)
        {
            var b = d.Location == 0 ? null : s.Outdoors.BuildingById(d.Location);
            // (Not inside something built since, like the home village's houses.)
            if (d.Location == 0 && s.Outdoors.BuildingAt((int)MathF.Floor(d.PlayerX / World.Tile), (int)MathF.Floor(d.PlayerY / World.Tile)) == null)
                spot = new SavedSpot(0, d.PlayerX, d.PlayerY);
            else if (b != null && b.HasInterior) spot = new SavedSpot(b.Id, d.PlayerX, d.PlayerY);
            // In a shop: still there if it's open, or else just outside its door.
            else if (b != null && s.ShopKeeperOf(b) != null)
                spot = VillagerDb.ShopOpen(s.Clock.Minutes)
                    ? new SavedSpot(b.Id, d.PlayerX, d.PlayerY)
                    : new SavedSpot(0, b.DoorFront.X * World.Tile + 8, b.DoorFront.Y * World.Tile + 10);
        }
        var outdoors = s.Outdoors;
        // Villages from before the regional house styles take one each (names stay as they were).
        HouseStyles.Upgrade(outdoors);
        if (!outdoors.Layout.Ruins && GameState.CanGrow(outdoors))
        {
            // A world from before castles and crypts: some go up out in the wilds, clear of anything built
            // and of where the farmer was standing.
            int? standing = d.Location == 0 && d.PlayerX >= 0 ? (int)MathF.Floor(d.PlayerX / World.Tile) : null;
            Dungeons.PlaceRuins(outdoors, s.Seed, outdoors.MinX, outdoors.Width, intoOldWorld: true, keepClear: standing);
            outdoors.Layout.Ruins = true;
        }
        if (!outdoors.Layout.Witch && GameState.CanGrow(outdoors))
        {
            // A world from before the witch: her hut goes up in the marsh (or the deep woods), clear of the farmer.
            int? standing = d.Location == 0 && d.PlayerX >= 0 ? (int)MathF.Floor(d.PlayerX / World.Tile) : null;
            WitchHut.Place(outdoors, s.Seed, outdoors.MinX, outdoors.Width, intoOldWorld: true, anyWoods: true, keepClear: standing);
            outdoors.Layout.Witch = true;
        }
        if (!outdoors.Layout.Stables && GameState.CanGrow(outdoors))
        {
            // A world from before the horses: every village puts up a stand, clear of the farmer.
            Stables.Place(outdoors, keepClear: d.Location == 0 && d.PlayerX >= 0 ? (int)MathF.Floor(d.PlayerX / World.Tile) : null);
            outdoors.Layout.Stables = true;
        }
        HouseGrowth.Settle(s);
        Irrigation.Refresh(s.Outdoors);
        if (d.Waystones == null) Waystones.PlaceHome(s);
        else foreach (var w in d.Waystones) s.Waystones.Add(new Waystone { X = w.X, Y = w.Y, Name = w.Name ?? "", Starred = w.Starred });
        if (doorstep is { } from) Waystones.MoveHome(s, from);
        Waystones.Sync(s);
        foreach (var w in s.Waystones.Where(w => string.IsNullOrWhiteSpace(w.Name))) w.Name = Waystones.DefaultName(s, w.X, w.Y, w);
        s.ReseedRng();
        return s;
    }

    static void RestoreBag(GameState s, List<ItemStack?> slots, int selected)
    {
        s.Inventory.Grow(slots.Count);
        for (int i = 0; i < s.Inventory.Slots.Length && i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot != null && ItemDb.Exists(slot.Id) && slot.Count > 0)
                s.Inventory.Slots[i] = new ItemStack(slot.Id, Math.Min(slot.Count, slot.Def.MaxStack));
        }
        s.Inventory.Selected = selected;
    }

    /// <summary>
    /// A save from before worlds existed. Its map no longer fits the bigger valley, so the farmer
    /// starts a fresh valley from the same seed but keeps their gold, backpack, date and Pebble's friendship.
    /// </summary>
    static GameState FromVersion1(JsonElement root)
    {
        int Int(string name, int fallback) => root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : fallback;

        var s = GameState.NewGame(Int("Seed", 1), "My Farm");
        s.Gold = Int("Gold", s.Gold);
        s.GoatHearts = Int("GoatHearts", 0);
        s.Clock.Year = Math.Max(1, Int("Year", 1));
        s.Clock.Season = (Season)Math.Clamp(Int("Season", 0), 0, 3);
        s.Clock.Day = Math.Clamp(Int("Day", 1), 1, GameClock.DaysPerSeason);
        if (root.TryGetProperty("Slots", out var slots) && slots.ValueKind == JsonValueKind.Array)
        {
            var old = slots.Deserialize<List<ItemStack?>>() ?? new();
            foreach (var st in old.Where(st => st != null && ItemDb.Exists(st.Id) && st.Count > 0))
                if (s.Inventory.Count(st!.Id) == 0 || !st.Def.IsTool) s.Inventory.Add(st.Id, st.Count);
        }
        s.ReseedRng();
        return s;
    }
}

/// <summary>A world listed on the title screen.</summary>
public sealed class WorldInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Seed { get; set; }
    public int Year { get; set; }
    public Season Season { get; set; }
    public int Day { get; set; }
    public int Gold { get; set; }
    public DateTime LastPlayed { get; set; }
    public Appearance Look { get; set; } = new();
}

/// <summary>
/// The saved worlds. Each world has its own folder under Worlds/ with save.json and a small
/// info.json for the list on the title screen.
/// </summary>
public static class Worlds
{
    public static string Root => Path.Combine(SaveSystem.AppDir, "Worlds");

    static string Folder(string id) => Path.Combine(Root, id);
    static string SaveFile(string id) => Path.Combine(Folder(id), "save.json");
    static string InfoFile(string id) => Path.Combine(Folder(id), "info.json");

    /// <summary>All worlds, most recently played first.</summary>
    public static List<WorldInfo> List()
    {
        var list = new List<WorldInfo>();
        if (!Directory.Exists(Root)) return list;
        foreach (var dir in Directory.GetDirectories(Root))
        {
            string id = Path.GetFileName(dir);
            if (!File.Exists(SaveFile(id))) continue;
            try
            {
                var info = JsonSerializer.Deserialize<WorldInfo>(File.ReadAllText(InfoFile(id)));
                if (info == null) continue;
                info.Id = id;
                list.Add(info);
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            {
                list.Add(new WorldInfo { Id = id, Name = id, LastPlayed = Directory.GetLastWriteTime(dir) });
            }
        }
        return list.OrderByDescending(w => w.LastPlayed).ToList();
    }

    /// <summary>A folder name for a new world: its name made safe, plus a number if it's taken.</summary>
    public static string NewId(string name)
    {
        var chars = name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        string slug = new string(chars).Trim('-');
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        if (slug.Length == 0) slug = "world";
        if (slug.Length > 24) slug = slug[..24].Trim('-');
        string id = slug;
        for (int n = 2; Directory.Exists(Folder(id)); n++) id = $"{slug}-{n}";
        return id;
    }

    public static void Save(GameState s, string id, SavedSpot? spot = null)
    {
        Directory.CreateDirectory(Folder(id));
        SaveSystem.Save(s, SaveFile(id), spot);
        var info = new WorldInfo
        {
            Id = id,
            Name = s.Name,
            Seed = s.Seed,
            Year = s.Clock.Year,
            Season = s.Clock.Season,
            Day = s.Clock.Day,
            Gold = s.Gold,
            LastPlayed = DateTime.Now,
            Look = s.Look.Clone(),
        };
        File.WriteAllText(InfoFile(id), JsonSerializer.Serialize(info));
    }

    public static GameState Load(string id, out SavedSpot? spot) => SaveSystem.Load(SaveFile(id), out spot);

    public static void Delete(string id)
    {
        if (Directory.Exists(Folder(id))) Directory.Delete(Folder(id), recursive: true);
    }

    /// <summary>
    /// Brings a farm from the old single save file into the world list, once.
    /// The old file is renamed so it isn't imported twice. Returns the new world's id, or null.
    /// </summary>
    public static string? ImportOldSave()
    {
        var old = SaveSystem.DefaultPath;
        if (!File.Exists(old)) return null;
        try
        {
            var s = SaveSystem.Load(old);
            string id = NewId(s.Name);
            Save(s, id);
            File.Move(old, Path.Combine(SaveSystem.AppDir, "save-1.0.json"), overwrite: true);
            return id;
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException or KeyNotFoundException)
        {
            Console.WriteLine("Couldn't bring over the old save: " + e.Message);
            return null;
        }
    }
}
