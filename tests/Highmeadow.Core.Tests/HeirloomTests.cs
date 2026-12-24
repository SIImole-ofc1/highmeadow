using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The thirty-three things there's only one of, which the hardest quests pay: what each does, and that none of them can get lost.</summary>
public class HeirloomTests
{
    static readonly List<GameEvent> Ev = new();
    static GameState Fresh() => GameState.NewGame(1234);
    static GameState Reloaded(GameState s) =>
        SaveSystem.FromData(JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!);

    /// <summary>Puts something into the farmer's empty hands.</summary>
    static void Hold(GameState s, string id, int n = 1, params string[] carried)
    {
        Array.Clear(s.Inventory.Slots);
        s.Inventory.Slots[0] = new ItemStack(id, n);
        for (int i = 0; i < carried.Length; i++) s.Inventory.Slots[i + 1] = new ItemStack(carried[i], 1);
        s.Inventory.Selected = 0;
        (s.Energy, s.Health) = (s.MaxEnergy, s.MaxHealth);
    }

    /// <summary>A square of empty grass on the farm, and its middle.</summary>
    static (int X, int Y) Meadow(GameState s, int half = 1)
    {
        var w = s.Outdoors;
        for (int y = w.Farm.Y + half; y < w.Farm.Y + w.Farm.H - half; y++)
            for (int x = w.Farm.X + half; x < w.Farm.X + w.Farm.W - half; x++)
                if (Around(x, y, half).All(p => w.GroundAt(p.X, p.Y) == Ground.Grass && w.IsClear(p.X, p.Y) && w.CropAt(p.X, p.Y) == null)) return (x, y);
        throw new InvalidOperationException("no room");
    }

    static IEnumerable<(int X, int Y)> Around(int x, int y, int half = 1)
    {
        for (int dy = -half; dy <= half; dy++)
            for (int dx = -half; dx <= half; dx++) yield return (x + dx, y + dy);
    }

    static void To(GameState s, Season season)
    {
        while (s.Clock.Season != season) s.Clock.NextDay();
    }

    // ───────────────────────── None of them gets lost ─────────────────────────

    [Fact]
    public void They_cannot_be_sold_given_away_or_lost_but_may_go_into_a_chest()
    {
        var s = Fresh();
        var things = Quests.Unique.Where(id => ClothingDb.Get(id) == null).ToList();
        Assert.Equal(19, things.Count); // (the other fourteen are worn)
        foreach (var id in things)
        {
            var d = ItemDb.Get(id);
            Assert.True(d.SellPrice == 0, id);
            Assert.False(Bonds.CanGive(d), id);
            Assert.Equal(1, d.MaxStack);
            Assert.StartsWith("One of a kind, from", Heirlooms.GivenBy(id));
            foreach (var v in s.Villagers) Assert.False(s.SellTo(v, id, 1, Ev), id);
            foreach (var r in RecipeDb.All) Assert.DoesNotContain(r.Needs, n => n.Matches(d));
        }
        // Fainting on a world where that costs what's in the bag: they stay.
        Array.Clear(s.Inventory.Slots);
        s.Inventory.Slots[0] = new ItemStack("wood", 20);
        s.Inventory.Slots[1] = new ItemStack(Heirlooms.Moon, 1);
        s.Inventory.Slots[2] = new ItemStack(Heirlooms.Dawn, 1);
        s.DropSatchels(s.Outdoors.Farm.X + 5, s.Outdoors.Farm.Y + 5);
        Assert.Equal(0, s.Inventory.Count("wood"));
        Assert.True(s.Carries(Heirlooms.Moon) && s.Carries(Heirlooms.Dawn));
    }

    // ───────────────────────── In the fields ─────────────────────────

    [Fact]
    public void The_golden_turnip_grows_with_water_and_again_after_it_is_picked()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        Hold(s, Heirlooms.Turnip);
        s.UseSelected(x, y, Ev);
        Assert.Equal(Heirlooms.Turnip, s.World.ObjectAt(x, y).Item);
        Assert.False(s.Carries(Heirlooms.Turnip));

        Hold(s, "watering_can");
        s.Water = s.CanCapacity;
        for (int n = 0; n < Heirlooms.TurnipNights; n++)
        {
            Assert.False(Heirlooms.Ripe(s.World.ObjectAt(x, y)));
            if (!s.World.IsWatered(x, y)) s.UseSelected(x, y, Ev);
            Assert.True(s.World.IsWatered(x, y));
            DayCycle.EndDay(s, false);
        }
        Assert.True(Heirlooms.Ripe(s.World.ObjectAt(x, y)));
        s.Interact(x, y, Ev);
        Assert.Equal(1, s.Inventory.Count(Heirlooms.GoldenTurnip));
        Assert.Equal(0, s.World.ObjectAt(x, y).Variant);
        // A dry night does nothing for it, and it isn't lost when the game is saved.
        s.World.Watered[s.World.Idx(x, y)] = false;
        s.Weather = Weather.Sunny;
        DayCycle.EndDay(s, false);
        Assert.Equal(0, s.World.ObjectAt(x, y).Variant);
        Assert.Equal(Heirlooms.Turnip, Reloaded(s).Outdoors.ObjectAt(x, y).Item);
    }

    [Fact]
    public void The_beanstalk_needs_nobody_and_gives_beans_every_few_nights()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        Hold(s, Heirlooms.Bean);
        s.UseSelected(x, y, Ev);
        Assert.Equal(Heirlooms.Bean, s.World.ObjectAt(x, y).Item);
        int nights = 0;
        while (!Heirlooms.Ripe(s.World.ObjectAt(x, y)) && nights++ < 20) DayCycle.EndDay(s, false);
        Assert.Equal(Heirlooms.StalkNights + Heirlooms.BeanNights, nights);
        s.Interact(x, y, Ev);
        Assert.InRange(s.Inventory.Count(Heirlooms.GoldenBean), 2, 3);
        for (int n = 0; n < Heirlooms.BeanNights; n++) DayCycle.EndDay(s, false);
        Assert.True(Heirlooms.Ripe(s.World.ObjectAt(x, y)));
    }

    [Fact]
    public void Her_gloves_bring_in_nine_at_a_time_and_the_sowing_bag_sows_nine()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        foreach (var p in Around(x, y)) s.World.SetGround(p.X, p.Y, Ground.Tilled);

        // Without the bag: one.
        Hold(s, "radish_seeds", 12);
        s.UseSelected(x, y, Ev);
        Assert.Equal(1, Around(x, y).Count(p => s.World.CropAt(p.X, p.Y) != null));
        // With it: the other eight as well, and no more seeds than there are.
        Hold(s, "radish_seeds", 5, Heirlooms.Satchel);
        s.UseSelected(x - 1, y - 1, Ev); // (the corner: only what's near it)
        Assert.Equal(4, Around(x, y).Count(p => s.World.CropAt(p.X, p.Y) != null));
        Hold(s, "radish_seeds", 3, Heirlooms.Satchel);
        s.UseSelected(x + 1, y, Ev);
        Assert.Equal(7, Around(x, y).Count(p => s.World.CropAt(p.X, p.Y) != null));
        Assert.Equal(0, s.Inventory.Count("radish_seeds"));

        foreach (var p in Around(x, y)) s.World.Crops[s.World.Idx(p.X, p.Y)] = new Crop("radish") { Stage = CropDb.Get("radish").Stages };
        Hold(s, "wood", 1, Heirlooms.Gloves);
        s.Interact(x, y, Ev);
        Assert.True(s.Inventory.Count("radish") >= 9);
        Assert.DoesNotContain(Around(x, y), p => s.World.CropAt(p.X, p.Y) is { IsMature: true });
    }

    [Fact]
    public void Round_the_everbloom_it_is_never_the_wrong_season()
    {
        var s = Fresh();
        To(s, Season.Winter);
        var (x, y) = Meadow(s, 2);
        s.World.SetGround(x + 1, y, Ground.Tilled);
        var radish = CropDb.Get("radish");
        Assert.False(s.GrowsHere(radish, x + 1, y));
        Hold(s, "radish_seeds", 3);
        s.UseSelected(x + 1, y, Ev);
        Assert.Null(s.World.CropAt(x + 1, y));

        Hold(s, Heirlooms.Everbloom);
        s.UseSelected(x, y, Ev);
        Assert.Equal(Heirlooms.Everbloom, s.World.ObjectAt(x, y).Item);
        Assert.True(s.GrowsHere(radish, x + 1, y));
        Assert.False(s.GrowsHere(radish, x + Heirlooms.BloomReach + 2, y));
        Hold(s, "radish_seeds", 3);
        s.UseSelected(x + 1, y, Ev);
        Assert.NotNull(s.World.CropAt(x + 1, y));
        // There's dew on everything round it in the morning, so it grows by itself; and nothing withers.
        DayCycle.EndDay(s, false);
        Assert.True(s.World.IsWatered(x + 1, y));
        for (int n = 0; n < 40 && !s.World.CropAt(x + 1, y)!.IsMature; n++) DayCycle.EndDay(s, false);
        Assert.True(s.World.CropAt(x + 1, y) is { IsMature: true, Dead: false });
    }

    [Fact]
    public void The_crate_sells_what_is_put_into_it()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        Hold(s, Heirlooms.Crate);
        s.UseSelected(x, y, Ev);
        Hold(s, "radish", 6);
        s.Interact(x, y, Ev);
        Assert.True(s.Shipped.Sum(st => st.Count) > 0);
        int gold = s.Gold;
        DayCycle.EndDay(s, false);
        Assert.True(s.Gold > gold);
        // It goes back into the bag when it's knocked loose.
        Hold(s, "axe");
        for (int n = 0; n < 6 && !s.World.ObjectAt(x, y).IsEmpty; n++) s.UseSelected(x, y, Ev);
        Assert.True(s.Carries(Heirlooms.Crate));
    }

    // ───────────────────────── In the kitchen and the quarry ─────────────────────────

    [Fact]
    public void The_endless_loaf_is_one_slice_a_day_for_ever()
    {
        var s = Fresh();
        for (int day = 0; day < 3; day++)
        {
            Hold(s, Heirlooms.Loaf);
            s.Energy = 10;
            s.UseSelected(0, 0, Ev);
            Assert.Equal(s.MaxEnergy, s.Energy);
            Assert.True(s.Carries(Heirlooms.Loaf));
            s.Energy = 10;
            s.UseSelected(0, 0, Ev);
            Assert.Equal(10, s.Energy);
            DayCycle.EndDay(s, false);
        }
    }

    [Fact]
    public void The_little_oven_cooks_anywhere_and_has_something_in_it_every_morning()
    {
        var s = Fresh();
        var (x, y) = Meadow(s, 2);
        Hold(s, "wood", 5);
        Assert.DoesNotContain(Station.Campfire, s.StationsNear(x, y));
        s.Inventory.Slots[1] = new ItemStack(Heirlooms.Oven, 1);
        Assert.Contains(Station.Campfire, s.StationsNear(x, y));
        for (int day = 0; day < 5; day++)
        {
            int before = s.Inventory.Slots.Where(t => t?.Def.Kind == ItemKind.Food).Sum(t => t!.Count);
            DayCycle.EndDay(s, false);
            Assert.Equal(before + 1, s.Inventory.Slots.Where(t => t?.Def.Kind == ItemKind.Food).Sum(t => t!.Count));
        }
    }

    [Fact]
    public void One_blow_of_the_masterhammer_clears_a_square()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        foreach (var p in Around(x, y)) s.World.ObjectAt(p.X, p.Y) = new WorldObject { Type = ObjType.Rock, Hp = 3 };
        s.World.ObjectAt(x + 1, y) = new WorldObject { Type = ObjType.Ore, Hp = 5, Item = "gold_ore" };
        Hold(s, Heirlooms.Hammer);
        float energy = s.Energy;
        s.UseSelected(x, y, Ev);
        Assert.All(Around(x, y), p => Assert.True(s.World.ObjectAt(p.X, p.Y).IsEmpty));
        Assert.True(s.Inventory.Count("stone") >= 8 && s.Inventory.Count("gold_ore") >= 1);
        Assert.InRange(energy - s.Energy, 0.1f, GameState.ToolEnergy); // tired once, not nine times
    }

    // ───────────────────────── In the woods and the night ─────────────────────────

    [Fact]
    public void Wyns_shield_takes_one_blow_and_then_it_rests()
    {
        var s = Fresh();
        Hold(s, "wood", 1);
        Assert.False(s.ShieldTakes());
        s.Inventory.Slots[1] = new ItemStack(Heirlooms.Shield, 1);
        Assert.True(s.ShieldTakes());
        Assert.False(s.ShieldTakes());
        Assert.False(s.RestShield(Heirlooms.ShieldSeconds - 1));
        Assert.False(s.ShieldTakes());
        Assert.True(s.RestShield(1.5f));
        Assert.True(s.ShieldTakes());
    }

    [Fact]
    public void The_moon_and_the_badger_come_and_go_and_are_remembered()
    {
        var s = Fresh();
        Assert.False(s.MoonShines || s.BadgerAlong);
        Hold(s, Heirlooms.Moon, 1, Heirlooms.Whistle);
        Assert.True(s.MoonShines); // it's awake when it's given
        Assert.False(s.BadgerAlong);
        s.UseSelected(3, 3, Ev);
        Assert.False(s.MoonShines);
        s.Inventory.Selected = 1;
        s.UseSelected(3, 3, Ev);
        Assert.True(s.BadgerAlong);
        var back = Reloaded(s);
        Assert.True(!back.MoonShines && back.BadgerAlong);
        back.Inventory.Selected = 0;
        back.UseSelected(3, 3, Ev);
        Assert.True(back.MoonShines);
        // In a chest at home, they stay at home.
        Array.Clear(back.Inventory.Slots);
        Assert.False(back.MoonShines || back.BadgerAlong);
    }

    [Fact]
    public void The_badger_digs_up_eight_things_a_day()
    {
        var s = Fresh();
        Hold(s, Heirlooms.Whistle);
        for (int day = 0; day < 6; day++)
        {
            Assert.Equal(Heirlooms.DigsADay, s.DigsLeft);
            for (int n = 0; n < Heirlooms.DigsADay; n++) Assert.True(s.BadgerDigs(5, 5, Ev) is { } id && ItemDb.Exists(id));
            Assert.Equal(0, s.DigsLeft);
            Assert.Null(s.BadgerDigs(5, 5, Ev));
            DayCycle.EndDay(s, false);
        }
    }

    [Fact]
    public void Grandfathers_bow_wants_no_mana_and_dawnbreaker_is_the_best_blade_there_is()
    {
        var s = Fresh();
        var bow = Spells.Get(ItemDb.Get(Heirlooms.Bow).Spell);
        Assert.NotNull(bow);
        Assert.False(bow!.Magic);
        s.Mana = 0;
        Assert.True(s.SpendMana(bow));
        int cast = s.Counter(Achievements.Spells);
        Assert.Equal(0, cast);
        var dawn = ItemDb.Get(Heirlooms.Dawn);
        Assert.All(ItemDb.All.Where(d => d.Kind == ItemKind.Weapon && d.Id != dawn.Id && d.Tool == ToolType.Sword), d => Assert.True(d.Damage <= dawn.Damage, d.Id));
    }

    [Fact]
    public void The_nine_things_to_wear_fit_and_help()
    {
        var s = Fresh();
        foreach (var t in Quests.Treasures.Values)
        {
            Assert.DoesNotContain(t.Wear, s.OwnedClothes);
            var c = ClothingDb.Get(t.Wear)!;
            s.OwnedClothes.Add(t.Wear);
            s.Wear(t.Wear, Ev);
            Assert.True(c.Powers.Length > 0, t.Wear);
            foreach (var (boost, amount) in c.Powers) Assert.True(s.Gear(boost) >= amount - 0.0001f, t.Wear);
        }
    }

    // ───────────────────────── Ilse's and Vesna's ─────────────────────────

    [Fact]
    public void The_small_lighthouse_can_be_stood_in_a_field_and_taken_along_again()
    {
        var s = Fresh();
        var (x, y) = Meadow(s);
        Hold(s, Heirlooms.Lighthouse);
        s.UseSelected(x, y, Ev);
        Assert.Equal(Heirlooms.Lighthouse, s.World.ObjectAt(x, y).Item);
        Assert.True(s.CanInteract(x, y));
        Assert.True(ItemDb.Get(Heirlooms.Lighthouse).Place!.Light > 0);
        Assert.Equal(Heirlooms.Lighthouse, Reloaded(s).Outdoors.ObjectAt(x, y).Item);
    }

    [Fact]
    public void The_eleven_bells_want_their_breath_back()
    {
        var s = Fresh();
        Assert.False(s.ShakeBells()); // (there aren't any)
        Hold(s, Heirlooms.Bells);
        Assert.True(s.ShakeBells());
        Assert.False(s.ShakeBells());
        Assert.False(s.RestBells(Heirlooms.BellsRest - 1));
        Assert.True(s.RestBells(2));
        Assert.True(s.ShakeBells());
        Assert.True(Heirlooms.BellsRest > Heirlooms.BellsDance * 4, "nobody should be able to keep them dancing for ever");
    }

    [Fact]
    public void The_first_tune_of_the_day_fills_you_up_and_pleases_whoever_hears_it()
    {
        var s = Fresh();
        var hanne = s.Villagers.First(v => v.Folk == "hanne");
        Assert.False(s.PlayFiddle(new[] { hanne }, 0, 0, Ev));
        Hold(s, Heirlooms.Fiddle);
        (s.Energy, s.Health, s.Mana) = (5, 1, 0);
        int fond = hanne.Friendship;
        Assert.True(s.PlayFiddle(new[] { hanne }, 0, 0, Ev));
        Assert.Equal((s.MaxEnergy, s.MaxHealth, s.MaxMana), (s.Energy, s.Health, s.Mana));
        Assert.Equal(fond + 2, hanne.Friendship);
        Assert.True(s.Bonus(Boost.XpGain) > 0 && s.BrewLeft(Heirlooms.Fiddle) > 0);
        // Once a day, and saving the game doesn't change that.
        s.Energy = 5;
        Assert.False(s.PlayFiddle(new[] { hanne }, 0, 0, Ev));
        Assert.False(Reloaded(s).FiddleFresh);
        Assert.Equal(fond + 2, hanne.Friendship);
        DayCycle.EndDay(s, false);
        Assert.True(s.FiddleFresh);
    }

    [Fact]
    public void A_dance_in_the_red_boots_gives_some_energy_back_and_the_night_cloak_only_hides_at_night()
    {
        var s = Fresh();
        s.Energy = 20;
        Assert.Equal(0, s.DanceOn(60));
        s.Look.Shoes = Heirlooms.Boots;
        Assert.Equal(0, s.DanceOn(Heirlooms.DanceSeconds - 0.5f));
        Assert.Equal(Heirlooms.DanceEnergy, s.DanceOn(1));
        Assert.Equal(20 + Heirlooms.DanceEnergy, s.Energy);
        s.Energy = s.MaxEnergy;
        Assert.Equal(0, s.DanceOn(60));

        s.Look.Cloak = Heirlooms.Cloak;
        s.Clock.Minutes = 12 * 60;
        Assert.False(s.Unseen);
        s.Clock.Minutes = 23 * 60;
        Assert.True(s.Unseen);
        s.Look.Cloak = "";
        Assert.False(s.Unseen);
    }
}
