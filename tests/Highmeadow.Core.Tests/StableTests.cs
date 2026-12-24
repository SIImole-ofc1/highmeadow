using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class StableTests
{
    static List<Building> Stands(World w) => w.Buildings.Where(b => b.Kind == BuildingKind.HorseStand).ToList();

    [Fact]
    public void Twenty_cats_twenty_dogs_sixteen_horses_and_sixteen_sorts_of_armour()
    {
        Assert.Equal(20, Pets.Kind(PetKind.Cat).Count());
        Assert.Equal(20, Pets.Kind(PetKind.Dog).Count());
        Assert.Equal(40, Pets.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(40, Pets.All.Select(p => p.Name).Distinct().Count());
        Assert.Equal(16, Steeds.Coats.Select(c => c.Id).Distinct().Count());
        Assert.Equal(16, Steeds.Bardings.Select(b => b.Name).Distinct().Count());
        foreach (var b in Steeds.Bardings)
        {
            Assert.True(ItemDb.Exists(b.Id), b.Id);
            Assert.Equal(b.Name, ItemDb.Get(b.Id).Name);
            foreach (var (item, count) in b.Needs) Assert.True(ItemDb.Exists(item) && count > 0, $"{b.Id}: {item}");
            Assert.Contains(RecipeDb.All, r => r.Output == b.Id);
            Assert.InRange(b.Guard, 1, 50);
        }
    }

    [Fact]
    public void Armour_sells_for_less_than_it_costs()
    {
        foreach (var b in Steeds.Bardings) Assert.InRange(ItemDb.Get(b.Id).SellPrice, 1, b.Price / 2);
    }

    [Theory]
    [InlineData(1)] [InlineData(7)] [InlineData(42)] [InlineData(1234)] [InlineData(99)] [InlineData(2024)]
    public void Every_new_valley_has_a_stand_in_the_home_village_that_can_be_walked_up_to(int seed)
    {
        var s = GameState.NewGame(seed);
        var w = s.Outdoors;
        var stands = Stands(w);
        Assert.NotEmpty(stands);
        var home = w.Layout.Villages.First(v => v.Home).Houses.Select(w.BuildingById).OfType<Building>().ToList();
        Assert.Contains(stands, b => b.X > home.Min(h => h.X) - 60 && b.X < home.Max(h => h.X) + 60);
        foreach (var b in stands)
        {
            for (int y = b.Y; y < b.Y + b.H; y++)
                for (int x = b.X; x < b.X + b.W; x++)
                    Assert.Same(b, w.BuildingAt(x, y));
            Assert.All(Enumerable.Range(b.X, b.W), x => Assert.False(w.IsSolid(x, b.Y + b.H), $"seed {seed}: something stands before it at {x}"));
            Assert.Equal(InteractResult.OpenStables, s.Interact(b.X + 2, b.Y + b.H - 1, new List<GameEvent>()));
            Assert.NotEmpty(Stables.Board(s.Clock.TotalDays));
            var (left, right) = Stables.Tied(b, 5);
            Assert.NotEqual(left.Id, right.Id);
        }
    }

    [Fact]
    public void The_same_seed_puts_it_in_the_same_place() =>
        Assert.Equal(Stands(GameState.NewGame(42).Outdoors).Select(b => (b.X, b.Y)), Stands(GameState.NewGame(42).Outdoors).Select(b => (b.X, b.Y)));

    [Fact]
    public void The_valley_grows_and_so_do_the_stands_one_to_a_village()
    {
        var s = GameState.NewGame(42);
        for (int i = 0; i < 4; i++)
        {
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
        }
        var stands = Stands(s.Outdoors).OrderBy(b => b.X).ToList();
        int villages = s.Outdoors.Layout.Villages.Count(v => v.Houses.Count >= 3 || v.Home);
        Assert.InRange(stands.Count, 2, villages);
        for (int i = 1; i < stands.Count; i++) Assert.True(stands[i].X - stands[i - 1].X > 20, "two of them next to each other");
    }

    [Fact]
    public void An_older_world_gets_its_stands_and_nothing_of_the_farmers_is_touched()
    {
        var s = GameState.NewGame(42);
        var w = s.Outdoors;
        // As it was before: no stands, and the farmer has fenced and planted along the road where one would stand.
        var was = Stands(w);
        w.SetBuildings(w.Buildings.Where(b => b.Kind != BuildingKind.HorseStand).ToList());
        w.Layout.Stables = false;
        var first = was.OrderBy(b => Math.Abs(b.X - w.Layout.CabinDoorX)).First();
        var mine = new List<(int X, int Y)>();
        for (int x = first.X; x < first.X + 4; x++)
        {
            w.ObjectAt(x, first.Y) = WorldObject.Placed("fence");
            mine.Add((x, first.Y));
        }
        var data = SaveSystem.ToData(s);
        var back = SaveSystem.FromData(data);
        Assert.NotEmpty(Stands(back.Outdoors));
        Assert.All(mine, p => Assert.Equal("fence", back.Outdoors.ObjectAt(p.X, p.Y).Item));
        Assert.All(mine, p => Assert.Null(back.Outdoors.BuildingAt(p.X, p.Y)));
        // And only once.
        int n = Stands(back.Outdoors).Count;
        Assert.Equal(n, Stands(SaveSystem.FromData(SaveSystem.ToData(back)).Outdoors).Count);
    }

    [Fact]
    public void A_horse_is_paid_for_named_dressed_and_undressed()
    {
        var s = GameState.NewGame(42);
        s.Gold = 100;
        Assert.Null(Steeds.Buy(s, Steeds.Coats[0]));
        s.Gold = 7000;
        var bay = Steeds.Buy(s, Steeds.CoatOf("bay"))!;
        var black = Steeds.Buy(s, Steeds.CoatOf("chestnut"))!;
        Assert.Equal(1000, s.Gold);
        Assert.NotEqual(bay.Name, black.Name);
        Assert.Same(black, Steeds.Now(s));
        s.SteedNow = bay.Id;
        Assert.Same(bay, Steeds.Now(s));

        Assert.False(Steeds.Dress(s, bay, "barding_iron"));
        s.Inventory.Add("barding_iron", 1);
        s.Inventory.Add("barding_gold", 1);
        Assert.True(Steeds.Dress(s, bay, "barding_iron"));
        Assert.True(Steeds.Dress(s, bay, "barding_gold"));
        Assert.Equal((1, 0), (s.Inventory.Count("barding_iron"), s.Inventory.Count("barding_gold")));
        Assert.True(Steeds.Undress(s, bay));
        Assert.Null(bay.Wears);
        Assert.Equal(1, s.Inventory.Count("barding_gold"));
    }

    [Fact]
    public void Armour_takes_part_of_a_blow_but_never_all_of_it()
    {
        var horse = new Steed { Coat = "bay", Barding = "barding_royal" };
        Assert.Equal(20, Steeds.Through(null, 20));
        Assert.Equal(20, Steeds.Through(new Steed { Coat = "bay" }, 20));
        Assert.Equal(10, Steeds.Through(horse, 20));
        Assert.Equal(1, Steeds.Through(horse, 1));
        Assert.Equal(0, Steeds.Through(horse, 0));
    }

    [Fact]
    public void Three_come_along_and_the_rest_stay_at_home()
    {
        var s = GameState.NewGame(42);
        s.Gold = 100000;
        for (int i = 0; i < Pets.Most; i++) Assert.NotNull(Pets.Buy(s, Pets.All[i * 3]));
        Assert.Null(Pets.Buy(s, Pets.All[0]));
        Assert.Equal(Pets.MostAlong, s.Pets.Count(p => p.Along));
        Assert.Equal(Pets.Most, s.Pets.Select(p => p.Name).Distinct().Count());
        Assert.False(Pets.Ask(s, s.Pets[5], along: true));
        Assert.True(Pets.Ask(s, s.Pets[0], along: false));
        Assert.True(Pets.Ask(s, s.Pets[5], along: true));
    }

    [Fact]
    public void One_stroke_a_day_counts_and_a_fond_one_brings_something_now_and_then()
    {
        var s = GameState.NewGame(42);
        s.Gold = 5000;
        var cat = Pets.Buy(s, Pets.Of("cat_tabby"))!;
        Assert.True(Pets.Stroke(s, cat));
        Assert.False(Pets.Stroke(s, cat));
        Assert.Equal(6, cat.Love);
        for (int i = 0; i < 40; i++) Assert.Empty(Pets.Morning(s));
        cat.Love = 100;
        int gifts = 0;
        for (int i = 0; i < 100; i++) gifts += Pets.Morning(s).Count;
        Assert.InRange(gifts, 12, 50);
    }

    [Fact]
    public void Friends_are_told_about_the_horse_and_the_dogs()
    {
        var m = new MemoryStream();
        new Net.PlayerState { X = 5, Horse = "bay,barding_iron", Pets = "dog_pug,cat_bald", Extra = 3 }.Write(new BinaryWriter(m));
        m.Position = 0;
        var back = Net.PlayerState.Read(new BinaryReader(m));
        Assert.Equal(("bay,barding_iron", "dog_pug,cat_bald", (byte)3), (back.Horse, back.Pets, back.Extra));
        Assert.Equal(m.Length, m.Position);
    }

    [Fact]
    public void A_save_keeps_them_and_so_does_a_friends_own_farmer()
    {
        var s = GameState.NewGame(42);
        s.Gold = 50000;
        Steeds.Buy(s, Steeds.CoatOf("night"))!.Barding = "barding_ember";
        Steeds.Buy(s, Steeds.CoatOf("dun"));
        s.SteedNow = s.Steeds[0].Id;
        Pets.Buy(s, Pets.Of("dog_wolf"))!.Love = 44;
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(s.Steeds.Select(h => (h.Id, h.Coat, h.Name, h.Barding)), back.Steeds.Select(h => (h.Id, h.Coat, h.Name, h.Barding)));
        Assert.Equal("night", Steeds.Now(back)!.Coat);
        var wolf = Assert.Single(back.Pets);
        Assert.Equal(("dog_wolf", 44, true, 4), (wolf.Breed, wolf.Love, wolf.Along, wolf.Hearts));
    }
}
