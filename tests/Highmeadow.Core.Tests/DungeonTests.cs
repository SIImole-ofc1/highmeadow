using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Castles and crypts out in the wilds, and what's inside them.</summary>
public class DungeonTests
{
    static List<Building> Ruins(World w) => w.Buildings.Where(b => Dungeons.IsDungeon(b.Kind)).ToList();

    [Fact]
    public void A_new_valley_has_castles_and_crypts_away_from_home_and_the_villages()
    {
        var s = GameState.NewGame(11);
        var w = s.Outdoors;
        var ruins = Ruins(w);
        Assert.Contains(ruins, b => b.Kind == BuildingKind.Castle);
        Assert.True(ruins.Count(b => b.Kind == BuildingKind.Crypt) >= 2);
        int home = w.Layout.CabinDoorX;
        foreach (var b in ruins)
        {
            Assert.True(Math.Abs(b.X - home) >= 60, $"{b.Kind} at {b.X} is too close to home");
            Assert.DoesNotContain(w.Layout.Villages, v => Math.Abs(v.X - b.X) < 20);
            Assert.True(b.HasInterior);
            var (fx, fy) = b.DoorFront;
            Assert.False(w.IsSolid(fx, fy), $"{Dungeons.Name(b)}: the way in is blocked");
            Assert.False(string.IsNullOrWhiteSpace(Dungeons.Name(b)));
        }
    }

    [Fact]
    public void The_same_seed_puts_them_in_the_same_places()
    {
        var a = Ruins(GameState.NewGame(23).Outdoors).Select(b => (b.Kind, b.X, b.Y));
        var b = Ruins(GameState.NewGame(23).Outdoors).Select(b => (b.Kind, b.X, b.Y));
        Assert.Equal(a, b);
    }

    [Fact]
    public void New_stretches_of_valley_get_ruins_too()
    {
        var s = GameState.NewGame(31);
        var w = s.Outdoors;
        int before = Ruins(w).Count;
        for (int i = 0; i < 3; i++) WorldGen.Extend(w, s.Seed, east: true);
        Assert.True(Ruins(w).Count > before);
    }

    static (GameState S, Building B, World Inside) GoInto(BuildingKind kind, int seed = 11)
    {
        var s = GameState.NewGame(seed);
        var b = Ruins(s.Outdoors).First(r => r.Kind == kind);
        s.Enter(b);
        return (s, b, s.World);
    }

    [Theory]
    [InlineData(BuildingKind.Castle)]
    [InlineData(BuildingKind.Crypt)]
    public void Every_room_can_be_reached_from_the_way_in(BuildingKind kind)
    {
        var (_, _, w) = GoInto(kind);
        Assert.True(w.IsDungeon);
        var entry = WorldGen.RoomEntry(w);
        Assert.Equal(Ground.Floor, w.GroundAt(entry.X, entry.Y));
        var exit = WorldGen.RoomExit(w);
        Assert.Equal(Ground.Floor, w.GroundAt(exit.X, exit.Y));
        var d = Dungeons.Distances(w, entry);
        for (int y = 0; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
                if (w.GroundAt(x, y) == Ground.Floor) Assert.True(d[w.Idx(x, y)] >= 0, $"floor at {x},{y} can't be reached");
    }

    [Theory]
    [InlineData(BuildingKind.Castle)]
    [InlineData(BuildingKind.Crypt)]
    public void Inside_are_monsters_gold_chests_and_one_great_chest_full_of_loot(BuildingKind kind)
    {
        var (_, _, w) = GoInto(kind);
        var placed = Enumerable.Range(0, w.Objects.Length).Where(i => w.Objects[i].Type == ObjType.Placed).ToList();
        var great = placed.Where(i => w.Objects[i].Item == Dungeons.TreasureChest && w.Objects[i].Variant == 2).ToList();
        Assert.Single(great);
        Assert.True(w.Chests[great[0]].Count(st => st != null) >= 4);
        Assert.True(placed.Count(i => w.Objects[i].Item is Dungeons.TreasureChest or Dungeons.Mimic) >= 2);   // some may be mimics
        Assert.True(placed.Count(i => w.Objects[i].Item == Dungeons.GoldPile) >= 2);
        Assert.True(w.Lairs.Count >= 6);
        Assert.Contains(w.Lairs, l => l.Guard);
        foreach (var l in w.Lairs) Assert.Equal(Ground.Floor, w.GroundAt(l.X, l.Y));
        // Torches hang on the walls, over the floor.
        var sconces = placed.Where(i => w.Objects[i].Item == Dungeons.Sconce).ToList();
        Assert.NotEmpty(sconces);
        foreach (int i in sconces) Assert.Equal(Ground.Wall, w.Ground[i]);
    }

    [Fact]
    public void Nothing_inside_blocks_the_way_in()
    {
        foreach (var kind in new[] { BuildingKind.Castle, BuildingKind.Crypt })
        {
            var (_, _, w) = GoInto(kind);
            var entry = WorldGen.RoomEntry(w);
            Assert.False(w.IsSolid(entry.X, entry.Y));
            Assert.False(w.IsSolid(entry.X, entry.Y - 1));
        }
    }

    [Fact]
    public void The_great_chest_gives_xp_and_something_rare_to_wear_the_first_time()
    {
        var (s, _, w) = GoInto(BuildingKind.Crypt);
        int i = Enumerable.Range(0, w.Objects.Length).First(i => w.Objects[i].Item == Dungeons.TreasureChest && w.Objects[i].Variant == 2);
        int x = i % w.Width, y = i / w.Width;
        var ev = new List<GameEvent>();
        Assert.Equal(InteractResult.OpenChest, s.Interact(x, y, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Xp && e.Amount == 30);
        Assert.True(s.OwnedClothes.Overlaps(Dungeons.CryptClothes));
        Assert.Equal(1, s.Counter(Achievements.CryptChests));

        ev.Clear();
        Assert.Equal(InteractResult.OpenChest, s.Interact(x, y, ev));
        Assert.DoesNotContain(ev, e => e.Kind == Fx.Xp);
        Assert.Equal(1, s.Counter(Achievements.CryptChests));
    }

    [Fact]
    public void A_pile_of_gold_is_scooped_up_with_e()
    {
        var (s, _, w) = GoInto(BuildingKind.Castle);
        int i = Enumerable.Range(0, w.Objects.Length).First(i => w.Objects[i].Item == Dungeons.GoldPile);
        int x = i % w.Width, y = i / w.Width;
        int gold = s.Gold;
        s.Interact(x, y, new List<GameEvent>());
        Assert.True(s.Gold > gold);
        Assert.True(w.ObjectAt(x, y).IsEmpty);
    }

    [Fact]
    public void Treasure_chests_cant_be_carried_off()
    {
        var (s, _, w) = GoInto(BuildingKind.Crypt);
        int i = Enumerable.Range(0, w.Objects.Length).First(i => w.Objects[i].Item == Dungeons.TreasureChest);
        int x = i % w.Width, y = i / w.Width;
        s.Inventory.Add("pickaxe", 1);
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == "pickaxe");
        s.UseSelected(x, y, new List<GameEvent>());
        Assert.Equal(Dungeons.TreasureChest, w.ObjectAt(x, y).Item);
    }

    [Fact]
    public void An_inside_keeps_its_look_its_monsters_and_its_loot_when_saved()
    {
        var (s, b, w) = GoInto(BuildingKind.Castle);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        var room = back.Interiors[b.Id];
        Assert.Equal(Dungeons.CastleTheme, room.Theme);
        Assert.Equal(w.Lairs.Select(l => (l.X, l.Y, l.Kind, l.Guard)), room.Lairs.Select(l => (l.X, l.Y, l.Kind, l.Guard)));
        Assert.Equal(w.Chests.Count, room.Chests.Count);
    }

    [Fact]
    public void A_world_from_before_ruins_gets_some_without_touching_anything_built()
    {
        var s = GameState.NewGame(41);
        var data = SaveSystem.ToData(s);
        // As it would have been saved before there were castles and crypts.
        data.Outdoors.Buildings.RemoveAll(b => Dungeons.IsDungeon(b.Kind));
        data.Outdoors.Layout!.Ruins = false;
        var chestSpots = new List<int>();
        var w0 = s.Outdoors;
        for (int x = w0.MinX + 10; x < w0.Width - 10; x += 23)
        {
            int y = w0.Layout.RoadAt(x) - 4;
            if (w0.GroundAt(x, y) != Ground.Grass || w0.BuildingAt(x, y) != null) continue;
            int i = w0.Idx(x, y);
            data.Outdoors.Objects.RemoveAll(o => o.I == i);
            data.Outdoors.Objects.Add(new SavedObject(i, ObjType.Placed, 0, 2, "chest"));
            chestSpots.Add(i);
        }

        var back = SaveSystem.FromData(data);
        var w = back.Outdoors;
        Assert.True(w.Layout.Ruins);
        Assert.NotEmpty(Ruins(w));
        Assert.True(chestSpots.Count > 10);
        foreach (int i in chestSpots)
        {
            Assert.Equal("chest", w.Objects[i].Item);
            Assert.Null(Ruins(w).FirstOrDefault(b => b.Contains(i % w.Span + w.MinX, i / w.Span)));
        }
        foreach (var b in Ruins(w))
            for (int y = b.Y; y < b.Y + b.H; y++)
                for (int x = b.X; x < b.X + b.W; x++)
                    Assert.False(w.Layout.Owns(x, y));
    }

    [Fact]
    public void Ruins_are_never_put_on_the_farmers_land()
    {
        var s = GameState.NewGame(7);
        foreach (var b in Ruins(s.Outdoors))
            Assert.False(s.Outdoors.Layout.Owns(b.X, b.Y));
    }
}
