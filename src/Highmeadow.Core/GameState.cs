namespace Highmeadow.Core;

/// <summary>What happened as the result of an action, so the game can play sounds and effects.</summary>
public enum Fx
{
    Till, Water, Chop, TreeFall, StumpBreak, Mine, RockBreak, Cut, Plant, Harvest, Pickup, Refill, Fail, Ship, Eat, Buy, Pet, Message,
}

public readonly record struct GameEvent(Fx Kind, int X, int Y, string? Text = null, string? ItemId = null, int Amount = 0);

public enum InteractResult { None, Handled, OpenShop, AskSleep }

/// <summary>Everything that gets saved: the meadow, the bag, the calendar and the farmer's stats.</summary>
public sealed class GameState
{
    public const float ToolEnergy = 2f;
    public const int StallOpens = 9 * 60;
    public const int StallCloses = 18 * 60;

    public World World { get; set; }
    public Inventory Inventory { get; } = new();
    public GameClock Clock { get; } = new();

    public int Seed { get; set; }
    public int Gold { get; set; }
    public float Energy { get; set; }
    public int MaxEnergy { get; set; } = 100;
    public int Water { get; set; }
    public int CanCapacity { get; set; } = 40;
    public Weather Weather { get; set; } = Weather.Sunny;
    public List<ItemStack> Shipped { get; } = new();
    public int GoatHearts { get; set; }
    public bool GoatPettedToday { get; set; }

    /// <summary>Randomness for today's actions. Re-seeded each morning so a day replays the same way.</summary>
    public Random Rng { get; private set; }

    public GameState(World world, int seed)
    {
        World = world;
        Seed = seed;
        Rng = new Random(seed);
    }

    public static GameState NewGame(int seed)
    {
        var s = new GameState(WorldGen.Create(seed), seed)
        {
            Gold = 500,
            Energy = 100,
            Water = 40,
        };
        foreach (var id in new[] { "hoe", "watering_can", "axe", "pickaxe", "scythe" }) s.Inventory.Add(id, 1);
        s.Inventory.Add("radish_seeds", 15);
        s.Inventory.Add("hot_cocoa", 2);
        s.ReseedRng();
        return s;
    }

    public void ReseedRng() => Rng = new Random(Seeds.Mix(Seed, Clock.TotalDays, 7919));

    public ItemDef? SelectedItem => Inventory.SelectedStack?.Def;

    public bool StallOpen => Clock.Minutes >= StallOpens && Clock.Minutes < StallCloses;

    void Spend(float energy) => Energy = Math.Max(0, Energy - energy);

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
                return UseTool(def.Tool, x, y, ev);
            case ItemKind.Seed:
                Plant(def, x, y, ev);
                return false;
            default:
                if (def.Edible) Eat(def, ev);
                else if (def.Sellable) ev.Add(new(Fx.Message, x, y, $"Put {def.Name} in the shipping bin to sell it."));
                return false;
        }
    }

    bool UseTool(ToolType tool, int x, int y, List<GameEvent> ev)
    {
        if (tool != ToolType.Scythe && tool != ToolType.WateringCan && Energy < 1f)
        {
            ev.Add(new(Fx.Fail, x, y, "You're too tired. Have a snack or head to bed."));
            return false;
        }
        if (!World.InBounds(x, y)) return true;

        switch (tool)
        {
            case ToolType.Hoe: UseHoe(x, y, ev); break;
            case ToolType.WateringCan: UseWateringCan(x, y, ev); break;
            case ToolType.Axe: UseAxe(x, y, ev); break;
            case ToolType.Pickaxe: UsePickaxe(x, y, ev); break;
            case ToolType.Scythe: UseScythe(x, y, ev); break;
        }
        return true;
    }

    void UseHoe(int x, int y, List<GameEvent> ev)
    {
        var g = World.GroundAt(x, y);
        if (!World.IsClear(x, y) || (g != Ground.Grass && g != Ground.Path)) return;
        World.SetGround(x, y, Ground.Tilled);
        if (Weather == Weather.Rain) World.Watered[World.Idx(x, y)] = true;
        Spend(ToolEnergy);
        ev.Add(new(Fx.Till, x, y));
    }

    void UseWateringCan(int x, int y, List<GameEvent> ev)
    {
        if (World.GroundAt(x, y) == Ground.Water || World.BuildingAt(x, y)?.Kind == BuildingKind.Well)
        {
            Refill(x, y, ev);
            return;
        }
        if (Water <= 0)
        {
            ev.Add(new(Fx.Fail, x, y, "The watering can is empty. Refill it at the well or the pond."));
            return;
        }
        if (Energy < 1f)
        {
            ev.Add(new(Fx.Fail, x, y, "You're too tired. Have a snack or head to bed."));
            return;
        }
        Water--;
        Spend(1);
        if (World.GroundAt(x, y) == Ground.Tilled) World.Watered[World.Idx(x, y)] = true;
        ev.Add(new(Fx.Water, x, y));
    }

    void Refill(int x, int y, List<GameEvent> ev)
    {
        Water = CanCapacity;
        ev.Add(new(Fx.Refill, x, y, "Watering can filled."));
    }

    void UseAxe(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        switch (obj.Type)
        {
            case ObjType.Pine:
            case ObjType.Birch:
                Spend(ToolEnergy);
                obj.Hp--;
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Chop, x, y));
                    return;
                }
                int wood = 5 + Rng.Next(3);
                if (!Inventory.CanAdd("wood", wood))
                {
                    obj.Hp = 1;
                    ev.Add(new(Fx.Fail, x, y, "Your bag is full."));
                    return;
                }
                var kind = obj.Type;
                obj = WorldObject.Of(ObjType.Stump, kind == ObjType.Birch ? 1 : 0, 3);
                ev.Add(new(Fx.TreeFall, x, y, Amount: (int)kind));
                Give("wood", wood, x, y, ev);
                return;

            case ObjType.Stump:
                Spend(ToolEnergy);
                obj.Hp--;
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Chop, x, y));
                    return;
                }
                if (!TryGiveAndClear(ref obj, "wood", 2, x, y, ev)) return;
                ev.Add(new(Fx.StumpBreak, x, y));
                return;

            case ObjType.Twig:
            case ObjType.Bush:
                Spend(ToolEnergy / 2);
                if (TryGiveAndClear(ref obj, "wood", 1, x, y, ev)) ev.Add(new(Fx.Chop, x, y));
                return;
        }
    }

    void UsePickaxe(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        switch (obj.Type)
        {
            case ObjType.Rock:
                Spend(ToolEnergy);
                if (TryGiveAndClear(ref obj, "stone", 1 + (Rng.NextDouble() < 0.5 ? 1 : 0), x, y, ev))
                    ev.Add(new(Fx.RockBreak, x, y));
                return;
            case ObjType.Boulder:
                Spend(ToolEnergy);
                obj.Hp--;
                if (obj.Hp > 0)
                {
                    ev.Add(new(Fx.Mine, x, y));
                    return;
                }
                if (TryGiveAndClear(ref obj, "stone", 6 + Rng.Next(3), x, y, ev))
                    ev.Add(new(Fx.RockBreak, x, y, Amount: 1));
                else obj.Hp = 1;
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

    void UseScythe(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        switch (obj.Type)
        {
            case ObjType.Weed:
                obj = default;
                ev.Add(new(Fx.Cut, x, y));
                if (Rng.NextDouble() < 0.5) Give("fiber", 1, x, y, ev);
                return;
            case ObjType.Flower:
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
            ev.Add(new(Fx.Fail, x, y, "Your bag is full."));
            return false;
        }
        obj = default;
        Give(item, count, x, y, ev);
        return true;
    }

    void Give(string item, int count, int x, int y, List<GameEvent> ev)
    {
        int left = Inventory.Add(item, count);
        int got = count - left;
        if (got > 0) ev.Add(new(Fx.Pickup, x, y, $"+{got} {ItemDb.Get(item).Name}", item, got));
        if (left > 0) ev.Add(new(Fx.Fail, x, y, "Your bag is full."));
    }

    void Plant(ItemDef seed, int x, int y, List<GameEvent> ev)
    {
        var crop = CropDb.Get(seed.CropId!);
        if (World.GroundAt(x, y) != Ground.Tilled || !World.IsClear(x, y)) return;
        if (!crop.GrowsIn(Clock.Season))
        {
            ev.Add(new(Fx.Fail, x, y, $"{crop.Name} won't grow in {Clock.Season}. It needs {crop.SeasonText}."));
            return;
        }
        World.Crops[World.Idx(x, y)] = new Crop(crop.Id);
        Inventory.RemoveFromSlot(Inventory.Selected, 1);
        ev.Add(new(Fx.Plant, x, y));
    }

    void Eat(ItemDef food, List<GameEvent> ev)
    {
        if (Energy >= MaxEnergy)
        {
            ev.Add(new(Fx.Message, 0, 0, "You're already full of energy."));
            return;
        }
        Energy = Math.Min(MaxEnergy, Energy + food.Energy);
        Inventory.RemoveFromSlot(Inventory.Selected, 1);
        ev.Add(new(Fx.Eat, 0, 0, $"Ate {food.Name}. +{food.Energy} energy", food.Id));
    }

    // ───────────────────────── Interacting ─────────────────────────

    public InteractResult Interact(int x, int y, List<GameEvent> ev)
    {
        var b = World.BuildingAt(x, y);
        if (b != null)
        {
            switch (b.Kind)
            {
                case BuildingKind.Cabin:
                    return InteractResult.AskSleep;
                case BuildingKind.Stall:
                    if (StallOpen) return InteractResult.OpenShop;
                    ev.Add(new(Fx.Message, x, y, Clock.Minutes < StallOpens
                        ? "Bruno's stall opens at 9:00 am."
                        : "Bruno has gone home. The stall opens again at 9:00 am."));
                    return InteractResult.Handled;
                case BuildingKind.ShippingBin:
                    ShipSelected(x, y, ev);
                    return InteractResult.Handled;
                case BuildingKind.Well:
                    if (SelectedItem?.Tool == ToolType.WateringCan) Refill(x, y, ev);
                    else ev.Add(new(Fx.Message, x, y, "Cold, clear snowmelt. Hold your watering can to refill it."));
                    return InteractResult.Handled;
            }
        }

        if (World.CropAt(x, y) is { IsMature: true })
        {
            Harvest(x, y, ev);
            return InteractResult.Handled;
        }

        if (World.InBounds(x, y) && World.ObjectAt(x, y).Type == ObjType.Forage)
        {
            PickForage(x, y, ev);
            return InteractResult.Handled;
        }

        if (World.InBounds(x, y) && World.GroundAt(x, y) == Ground.Water && SelectedItem?.Tool == ToolType.WateringCan)
        {
            Refill(x, y, ev);
            return InteractResult.Handled;
        }

        return InteractResult.None;
    }

    /// <summary>True when interacting with this tile would do something. Used to show the prompt.</summary>
    public bool CanInteract(int x, int y)
    {
        if (World.BuildingAt(x, y) != null) return true;
        if (World.CropAt(x, y) is { IsMature: true }) return true;
        return World.InBounds(x, y) && World.ObjectAt(x, y).Type == ObjType.Forage;
    }

    void Harvest(int x, int y, List<GameEvent> ev)
    {
        int i = World.Idx(x, y);
        var crop = World.Crops[i]!;
        var def = crop.Def;
        int qty = def.Yield + (Rng.NextDouble() < 0.1 ? 1 : 0);
        if (!Inventory.CanAdd(def.Id, qty))
        {
            ev.Add(new(Fx.Fail, x, y, "Your bag is full."));
            return;
        }
        if (def.Regrows) crop.ResetForRegrow();
        else World.Crops[i] = null;
        Inventory.Add(def.Id, qty);
        ev.Add(new(Fx.Harvest, x, y, $"+{qty} {def.Name}", def.Id, qty));
    }

    void PickForage(int x, int y, List<GameEvent> ev)
    {
        ref var obj = ref World.ObjectAt(x, y);
        string item = obj.Item ?? "wild_leek";
        if (!Inventory.CanAdd(item, 1))
        {
            ev.Add(new(Fx.Fail, x, y, "Your bag is full."));
            return;
        }
        obj = default;
        Inventory.Add(item, 1);
        ev.Add(new(Fx.Harvest, x, y, $"+1 {ItemDb.Get(item).Name}", item, 1));
    }

    void ShipSelected(int x, int y, List<GameEvent> ev)
    {
        var stack = Inventory.SelectedStack;
        if (stack == null)
        {
            ev.Add(new(Fx.Message, x, y, "Hold something to ship it. Items sell overnight."));
            return;
        }
        var def = stack.Def;
        if (!def.Sellable)
        {
            ev.Add(new(Fx.Fail, x, y, $"You can't ship your {def.Name}."));
            return;
        }
        var existing = Shipped.FirstOrDefault(s => s.Id == def.Id);
        if (existing != null) existing.Count += stack.Count;
        else Shipped.Add(new ItemStack(def.Id, stack.Count));
        int count = stack.Count;
        Inventory.Slots[Inventory.Selected] = null;
        ev.Add(new(Fx.Ship, x, y, $"Shipped {count} {def.Name} ({count * def.SellPrice}g tonight)", def.Id, count));
    }

    /// <summary>Total the shipping bin will pay out tonight.</summary>
    public int ShippedValue => Shipped.Sum(s => s.Count * s.Def.SellPrice);

    // ───────────────────────── Shop ─────────────────────────

    public IReadOnlyList<ItemDef> ShopStock()
    {
        var list = CropDb.All.Where(c => c.GrowsIn(Clock.Season)).Select(c => ItemDb.Get(c.SeedId)).ToList();
        list.Add(ItemDb.Get("hot_cocoa"));
        list.Add(ItemDb.Get("trail_mix"));
        return list;
    }

    public bool Buy(string itemId, int qty, List<GameEvent> ev)
    {
        var def = ItemDb.Get(itemId);
        int price = def.BuyPrice * qty;
        if (Gold < price)
        {
            ev.Add(new(Fx.Fail, 0, 0, "Not enough gold."));
            return false;
        }
        if (!Inventory.CanAdd(itemId, qty))
        {
            ev.Add(new(Fx.Fail, 0, 0, "Your bag is full."));
            return false;
        }
        Gold -= price;
        Inventory.Add(itemId, qty);
        ev.Add(new(Fx.Buy, 0, 0, $"Bought {qty} {def.Name}", itemId, qty));
        return true;
    }

    // ───────────────────────── Pebble the goat ─────────────────────────

    public void PetGoat(List<GameEvent> ev)
    {
        if (GoatPettedToday)
        {
            ev.Add(new(Fx.Message, 0, 0, "Pebble is happily chewing on some clover."));
            return;
        }
        GoatPettedToday = true;
        GoatHearts = Math.Min(10, GoatHearts + 1);
        ev.Add(new(Fx.Pet, 0, 0, GoatHearts >= 3 ? "Pebble nuzzles your hand." : "Pebble bleats happily."));
        if (GoatHearts >= 3) Give("goat_milk", 1, 0, 0, ev);
    }
}
