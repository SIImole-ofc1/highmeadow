namespace Highmeadow.Core;

/// <summary>What the one-of-a-kind things do (see <see cref="Heirlooms"/>).</summary>
public sealed partial class GameState
{
    /// <summary>Whether the farmer has something with them, in the bag or in the hand.</summary>
    public bool Carries(string id) => Inventory.Count(id) > 0;

    // ───────────────────────── In the fields ─────────────────────────

    /// <summary>Whether this crop grows on this patch now: in its season, by a fire in winter, or in any season near the everbloom.</summary>
    public bool GrowsHere(CropDef crop, int x, int y) =>
        crop.GrowsIn(Clock.Season) || Clock.Season == Season.Winter && World.IsHeated(x, y) || World.EverBlooms(x, y);

    /// <summary>Marigold's gloves: reach out for one, and what's ripe on the eight patches round it comes too.</summary>
    void HarvestRound(int x, int y, List<GameEvent> ev)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dy != 0) && World.CropAt(x + dx, y + dy) is { IsMature: true } && !Harvest(x + dx, y + dy, ev)) return;
    }

    /// <summary>The seed satchel: the eight patches round the one just sown, for as long as there are seeds.</summary>
    void SowRound(ItemDef seed, CropDef crop, int x, int y, List<GameEvent> ev)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0 || Inventory.SelectedStack?.Id != seed.Id) continue;
                if (World.InBounds(x + dx, y + dy) && CanSow(crop, x + dx, y + dy)) Sow(crop, x + dx, y + dy, ev);
            }
    }

    /// <summary>The masterhammer: one blow for what's aimed at, and every rock and vein round it goes too.</summary>
    void BreakRound(int tier, int x, int y, List<GameEvent> ev)
    {
        bool rock = World.ObjectAt(x, y).Type is ObjType.Rock or ObjType.Boulder or ObjType.Ore;
        UsePickaxe(tier, x, y, ev, oneBlow: true);
        if (!rock || !World.ObjectAt(x, y).IsEmpty) return; // too hard, or no room in the bag for it
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int tx = x + dx, ty = y + dy;
                if (dx == 0 && dy == 0 || !World.InBounds(tx, ty)) continue;
                var o = World.ObjectAt(tx, ty);
                if (o.Type is ObjType.Rock or ObjType.Boulder || o.Type == ObjType.Ore && WorldGen.OreTier(o.Item ?? "coal") <= tier)
                    UsePickaxe(tier, tx, ty, ev, oneBlow: true, free: true);
            }
    }

    /// <summary>The great axe and the sledgehammer: what's aimed at, and what stands on either side of it, for the effort of one blow.</summary>
    void BothSides(ItemDef tool, int x, int y, List<GameEvent> ev)
    {
        bool axe = tool.Tool == ToolType.Axe;
        bool Fits(in WorldObject o) => axe
            ? o.Type is ObjType.Pine or ObjType.Birch or ObjType.Oak or ObjType.Stump or ObjType.Log or ObjType.Twig
            : o.Type is ObjType.Rock or ObjType.Boulder || o.Type == ObjType.Ore && WorldGen.OreTier(o.Item ?? "coal") <= tool.Tier;
        void Hit(int tx, int ty)
        {
            if (axe) UseAxe(tool.Tier, tx, ty, ev);
            else UsePickaxe(tool.Tier, tx, ty, ev);
        }
        bool sides = Fits(World.ObjectAt(x, y));
        Hit(x, y);
        if (!sides) return;
        float left = Energy;
        var (ax, ay) = Ahead;
        foreach (int side in new[] { -1, 1 })
        {
            int tx = x + ay * side, ty = y + ax * side;
            if (World.InBounds(tx, ty) && Fits(World.ObjectAt(tx, ty))) Hit(tx, ty);
        }
        Energy = left;
    }

    /// <summary>The harvest sickle: whatever is ripe two paces round, and the same again in the ground if there's seed for it in the bag.</summary>
    void Reap(int x, int y, List<GameEvent> ev)
    {
        CutOne(x, y, ev);
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int tx = x + dx, ty = y + dy;
                if (World.CropAt(tx, ty) is not { IsMature: true, Dead: false } crop) continue;
                string id = crop.Def.Id;
                if (!Harvest(tx, ty, ev)) return;
                if (World.CropAt(tx, ty) != null || !GrowsHere(CropDb.Get(id), tx, ty)) continue;
                int slot = Array.FindIndex(Inventory.Slots, st => st?.Def is { Kind: ItemKind.Seed } seed && seed.CropId == id);
                if (slot < 0) continue;
                Inventory.RemoveFromSlot(slot, 1);
                World.Crops[World.Idx(tx, ty)] = new Crop(id);
                ev.Add(new(Fx.Plant, tx, ty, ItemId: id));
            }
    }

    /// <summary>The golden turnip and the golden beans, when they're ready.</summary>
    void PickGolden(int x, int y, List<GameEvent> ev)
    {
        ref var o = ref World.ObjectAt(x, y);
        if (!Heirlooms.Ripe(o))
        {
            ev.Add(new(Fx.Message, x, y, Heirlooms.NotYet(o, World.IsWatered(x, y))));
            return;
        }
        bool bean = o.Item == Heirlooms.Bean;
        string id = bean ? Heirlooms.GoldenBean : Heirlooms.GoldenTurnip;
        int n = bean ? 2 + Rng.Next(2) : 1;
        if (!Inventory.CanAdd(id, n))
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        o.Variant = (byte)(bean ? Heirlooms.StalkNights : 0);
        Inventory.Add(id, n);
        ev.Add(new(Fx.Collect, x, y, $"+{n} {ItemDb.Get(id).Name}", id, n));
        GainXp(FarmXp(bean ? 10 : 30), x, y, ev);
    }

    // ───────────────────────── In the kitchen ─────────────────────────

    const string LoafDay = "loaf_day";

    /// <summary>Today's slice of Old Bertha's loaf has been eaten: it's whole again in the morning.</summary>
    public bool SliceEaten => Counter(LoafDay) == Clock.TotalDays + 1;

    /// <summary>What was in the little oven this morning, if it's carried and there's room in the bag for it.</summary>
    internal ItemDef? FreshFromTheOven()
    {
        if (!Carries(Heirlooms.Oven)) return null;
        var baked = RecipeDb.All.Where(r => r.Station == Station.Campfire && r.Def is { Kind: ItemKind.Food, Energy: >= 40 and <= 130 }).ToList();
        var fresh = baked[Rng.Next(baked.Count)].Def;
        return Inventory.CanAdd(fresh.Id, 1) && Inventory.Add(fresh.Id, 1) == 0 ? fresh : null;
    }

    // ───────────────────────── From the hand ─────────────────────────

    const string MoonAsleep = "moon_asleep", BadgerOut = "badger_out", BadgerDay = "badger_day";

    /// <summary>The little moon is along, and shining.</summary>
    public bool MoonShines => Counter(MoonAsleep) == 0 && Carries(Heirlooms.Moon);

    /// <summary>The young badger has been whistled for.</summary>
    public bool BadgerAlong => Counter(BadgerOut) > 0 && Carries(Heirlooms.Whistle);

    /// <summary>
    /// Uses something there's only one of. The ones that take the farmer somewhere (the travelling stone, the broom)
    /// are the scene's to do; the rest either do it here or work by themselves.
    /// </summary>
    void UseHeirloom(ItemDef def, int x, int y, List<GameEvent> ev)
    {
        switch (def.Id)
        {
            case Heirlooms.Moon:
                Counters[MoonAsleep] = MoonShines ? 1 : 0;
                ev.Add(new(Fx.Twinkle, x, y, MoonShines ? "The little moon yawns, and comes up over your shoulder." : "The little moon goes to bed in its sling. Use it again to wake it.", def.Id));
                break;
            case Heirlooms.Whistle:
                Counters[BadgerOut] = BadgerAlong ? 0 : 1;
                ev.Add(new(Fx.Twinkle, x, y, BadgerAlong ? World.IsInterior ? "He's heard you. He'll be waiting outside." : "Somebody's coming, low down and in a hurry." : "Off he trots, home to the stove. Whistle, and he'll come back.", def.Id));
                break;
            case Heirlooms.Oven:
                ev.Add(new(Fx.Message, x, y, "While you've got it with you, you can cook wherever you are: open the Craft tab."));
                break;
            case Heirlooms.Gloves:
                ev.Add(new(Fx.Message, x, y, "They're best left where they are: while they're in your bag, a whole square comes in at one go."));
                break;
            case Heirlooms.Satchel:
                ev.Add(new(Fx.Message, x, y, "Leave it over your shoulder, and take the seeds in your hand: it sows three by three."));
                break;
            case Heirlooms.Shield:
                ev.Add(new(Fx.Message, x, y, "You needn't hold it up. When something gets through, it'll be there."));
                break;
        }
    }

    // ───────────────────────── Vesna's three ─────────────────────────

    /// <summary>Seconds until the eleven bells will make anybody dance again.</summary>
    public float BellsRest { get; private set; }

    /// <summary>Shakes the eleven bells: true if everything near has to dance now. False if they only jingle, and want their breath back.</summary>
    public bool ShakeBells()
    {
        if (BellsRest > 0 || !Carries(Heirlooms.Bells)) return false;
        BellsRest = Heirlooms.BellsRest;
        return true;
    }

    /// <summary>Time goes by for the bells. True at the moment they're ready again.</summary>
    public bool RestBells(float seconds)
    {
        if (BellsRest <= 0) return false;
        BellsRest = Math.Max(0, BellsRest - seconds);
        return BellsRest <= 0 && Carries(Heirlooms.Bells);
    }

    const string FiddleDay = "fiddle_day";

    /// <summary>The first tune of the day hasn't been played yet.</summary>
    public bool FiddleFresh => Counter(FiddleDay) != Clock.TotalDays + 1;

    /// <summary>
    /// The first tune of the day on the second fiddle: hearts, energy and mana are full, it's a good day, and everybody
    /// who heard it is a bit fonder of the farmer. False if today's has been played (it's still nice to listen to).
    /// </summary>
    public bool PlayFiddle(IEnumerable<Villager> listeners, int x, int y, List<GameEvent> ev)
    {
        if (!FiddleFresh || !Carries(Heirlooms.Fiddle)) return false;
        Counters[FiddleDay] = Clock.TotalDays + 1;
        (Health, Energy, Mana) = (MaxHealth, MaxEnergy, MaxMana);
        Brewing(ShopGrowth.Treat(Heirlooms.Fiddle)!);
        int heard = 0;
        foreach (var v in listeners.Where(v => v.Bond.Hurt == 0))
        {
            Befriend(v, 2);
            heard++;
        }
        ev.Add(new(Fx.Twinkle, x, y, heard switch
        {
            0 => "On four! You feel as if you'd slept for a week.",
            1 => "On four! You feel as if you'd slept for a week, and you're not the only one tapping a foot.",
            _ => $"On four! You feel as if you'd slept for a week. {heard} pairs of feet are tapping.",
        }, Heirlooms.Fiddle));
        return true;
    }

    /// <summary>Dancing in the red boots: a little less tired than before, every few seconds. Returns the energy it gave.</summary>
    public int DanceOn(float seconds)
    {
        if (Look.Shoes != Heirlooms.Boots || Energy >= MaxEnergy)
        {
            _danced = 0;
            return 0;
        }
        _danced += seconds;
        if (_danced < Heirlooms.DanceSeconds) return 0;
        _danced -= Heirlooms.DanceSeconds;
        int gives = (int)MathF.Ceiling(Math.Min(Heirlooms.DanceEnergy, MaxEnergy - Energy));
        Energy = Math.Min(MaxEnergy, Energy + gives);
        return gives;
    }

    float _danced;

    /// <summary>The night cloak is on and it's dark out: whoever's in it is hard to see (see <see cref="Heirlooms.CloakSight"/>).</summary>
    public bool Unseen => Clock.IsNight && !World.IsInterior && Look.Cloak == Heirlooms.Cloak;

    // ───────────────────────── In a fight ─────────────────────────

    /// <summary>Seconds until Wyn's shield has its breath back.</summary>
    public float ShieldRest { get; private set; }

    /// <summary>A blow is coming: true if Wyn's shield is there to take it. Then it rests a while.</summary>
    public bool ShieldTakes()
    {
        if (ShieldRest > 0 || !Carries(Heirlooms.Shield)) return false;
        ShieldRest = Heirlooms.ShieldSeconds;
        return true;
    }

    /// <summary>Time goes by for the shield. True at the moment it's ready again.</summary>
    public bool RestShield(float seconds)
    {
        if (ShieldRest <= 0) return false;
        ShieldRest = Math.Max(0, ShieldRest - seconds);
        return ShieldRest <= 0 && Carries(Heirlooms.Shield);
    }

    // ───────────────────────── The small badger ─────────────────────────

    /// <summary>How many more times he feels like digging today.</summary>
    public int DigsLeft => Heirlooms.DigsADay - (Counter(BadgerDay) is var n && n / 100 == Clock.TotalDays ? n % 100 : 0);

    /// <summary>The badger has dug something up at (x, y). Null when he's had enough for one day, or there's no room for it.</summary>
    public string? BadgerDigs(int x, int y, List<GameEvent> ev)
    {
        if (DigsLeft <= 0) return null;
        var season = Clock.Season;
        double r = Rng.NextDouble();
        string id = r < 0.30 ? DayCycle.ForageFor(season)
            : r < 0.52 ? DayCycle.WoodForageFor(season)
            : r < 0.68 ? "coal"
            : r < 0.80 ? new[] { "copper_ore", "tin_ore", "iron_ore" }[Rng.Next(3)]
            : r < 0.93 ? new[] { "quartz", "amethyst", "topaz", "jade", "crystal" }[Rng.Next(5)]
            : r < 0.98 ? new[] { "silver_ore", "gold_ore" }[Rng.Next(2)]
            : new[] { "ruby", "sapphire", "emerald" }[Rng.Next(3)];
        int n = r < 0.68 ? 1 + Rng.Next(2) : 1;
        if (!Inventory.CanAdd(id, n)) return null;
        Counters[BadgerDay] = Clock.TotalDays * 100 + Heirlooms.DigsADay - DigsLeft + 1;
        Give(id, n, x, y, ev);
        GainXp(2, x, y, ev);
        return id;
    }
}
