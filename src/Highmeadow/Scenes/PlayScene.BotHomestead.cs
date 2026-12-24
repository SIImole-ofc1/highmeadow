using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>The bot builds a greenhouse and the rest, and tries what they do; and it swings each of the new swords.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotHomestead()
    {
        _monsters.Clear();
        ClearHostile();
        var w = _s.Outdoors;
        var f = w.Farm;
        int x0 = f.X, y0 = f.Y + 1;
        _s.Weather = Weather.Sunny;
        _s.Clock.Minutes = 10 * 60;
        ClearLand(x0 - 2, y0 - 2, 34, 18);
        _s.Gold = Math.Max(_s.Gold, 30000);
        void Give(string id, int n = 1)
        {
            if (!_s.Inventory.CanAdd(id, n))
                for (int i = Inventory.HotbarSize; i < _s.Inventory.Slots.Length; i++) _s.Inventory.Slots[i] = null;
            _s.Inventory.Add(id, n);
        }

        // Choosing the spot with the keys, and up it goes.
        var bp = BlueprintDb.Get(BuildingKind.Greenhouse);
        foreach (var n in bp.Needs) Give(n.Item, n.Count);
        _player.PlaceAt(x0 + 6, y0 + 7, 0);
        SnapCamera();
        yield return 0.3f;
        int before = w.Buildings.Count;
        StartBuilding(bp);
        yield return 0.3f;
        BotPicture("ghost");
        for (int i = 0; i < 2; i++) foreach (var x in BotPress(Keys.Left)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        yield return 0.4f;
        var glass = w.Buildings.LastOrDefault(b => b.Kind == BuildingKind.Greenhouse);
        BotCheck(w.Buildings.Count == before + 1 && glass != null, $"a greenhouse built with the keys ({_s.CantBuild(bp, _ghost.X, _ghost.Y) ?? "it fits"})");
        if (glass == null) yield break;

        // Winter outside, and tomatoes inside. (Straight there: what winter does to the valley is the days' business.)
        var season = _s.Clock.Season;
        _s.Clock.Season = Season.Winter;
        BotCheck(!_s.GrowsHere(CropDb.Get("tomato"), x0 + 8, y0 + 9), "nobody could grow tomatoes out here now");
        EnterBuilding(glass);
        for (float t = 0; t < 6 && !(_s.World.IsGreenhouse && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
        BotCheck(_s.World.IsGreenhouse, "in at the glass door");
        var room = _s.World;
        Give("tomato_seeds", 4);
        BotCheck(BotSelect("tomato_seeds"), "tomato seeds in hand");
        for (int i = 0; i < 4; i++) _s.UseSelected(2 + i, 4, _ev);
        HandleEvents();
        int sown = Enumerable.Range(2, 4).Count(x => room.CropAt(x, 4) != null);
        BotCheck(sown == 4, $"four tomato plants in the middle of winter ({sown})");
        for (int day = 0; day < 40 && room.CropAt(2, 4) is { IsMature: false }; day++)
        {
            for (int x = 2; x < 6; x++) room.Watered[room.Idx(x, 4)] = true;
            DayCycle.EndDay(_s, passedOut: false);
        }
        BotCheck(room.CropAt(2, 4) is { IsMature: true, Dead: false }, "watered every day, they're ripe");
        _player.PlaceAt(4, 9, 3);
        SnapCamera();
        yield return 0.5f;
        BotPicture("glasshouse");
        _s.Clock.Season = season;
        _s.Clock.Minutes = 10 * 60;
        ExitBuilding();
        for (float t = 0; t < 6 && !(!_s.World.IsInterior && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
        BotCheck(!_s.World.IsInterior, "and out again");

        // The other two with a room in them.
        foreach (var (kind, along) in new[] { (BuildingKind.Treehouse, 9), (BuildingKind.Workshop, 14) })
        {
            var b = Raise(kind, x0 + along, y0 + 2);
            _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y, 1);
            SnapCamera();
            yield return 0.2f;
            BotInteract(new Point(b.Door.X, b.Door.Y));
            for (float t = 0; t < 6 && !(_s.World.BuildingId == b.Id && _s.World.IsInterior && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
            BotCheck(_s.World.IsInterior && _s.World.BuildingId == b.Id, $"in at the {kind.ToString().ToLowerInvariant()}'s door");
            yield return 0.4f;
            BotPicture(kind.ToString().ToLowerInvariant());
            ExitBuilding();
            for (float t = 0; t < 6 && !(!_s.World.IsInterior && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
        }

        foreach (var x in BotDoUpHouse(x0 + 27, y0 + 2)) yield return x;

        // Wheat into the mill, and flour in the morning.
        _s.Clock.Minutes = 10 * 60;
        var mill = Raise(BuildingKind.Windmill, x0 + 21, y0 + 2);
        _player.PlaceAt(mill.DoorFront.X, mill.DoorFront.Y, 1);
        SnapCamera();
        Give("wheat", 10);
        BotSelect("wheat");
        yield return 0.2f;
        BotInteract(new Point(mill.Door.X, mill.Door.Y));
        yield return 0.4f;
        BotCheck(Homestead.Holds(mill, "wheat")?.Count == 10, "ten wheat in the hopper");
        DayCycle.EndDay(_s, passedOut: false);
        int flour = _s.Inventory.Count("flour");
        BotInteract(new Point(mill.Door.X, mill.Door.Y));
        yield return 0.3f;
        BotCheck(_s.Inventory.Count("flour") == flour + 20, $"twenty flour the morning after ({_s.Inventory.Count("flour") - flour})");

        // Ore into a furnace: the window, the time it takes, and out again with E.
        var oven = new Point(x0 + 12, y0 + 10);
        ClearLand(oven.X - 1, oven.Y - 1, 4, 5);
        _s.Outdoors.ObjectAt(oven.X, oven.Y) = WorldObject.Placed(Smelting.Furnace);
        _player.PlaceAt(oven.X, oven.Y + 1, 1);
        SnapCamera();
        var smelt = RecipeDb.All.First(r => r.Output == "copper_bar");
        foreach (var n in smelt.Needs) Give(n.Item, n.Count * 3);
        int barsHad = _s.Inventory.Count("copper_bar");
        BotInteract(oven);
        yield return 0.4f;
        BotCheck(_mode == Mode.Furnace, "E at a furnace opens it");
        foreach (var x in BotPress(Keys.Right)) yield return x;
        foreach (var x in BotPress(Keys.Right)) yield return x;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.3f;
        var fire = Smelting.Look(_s.World, oven.X, oven.Y, _s.Clock);
        BotCheck(fire is { Left: 3, Burning: true } && fire.Making == smelt, $"three copper bars in the fire ({fire.Left} of {fire.Making?.Output})");
        BotCheck(_s.Inventory.Count("copper_bar") == barsHad, "and none of them at once");
        yield return 1.5f;
        BotCheck(Smelting.Look(_s.World, oven.X, oven.Y, _s.Clock).Progress > fire.Progress, "the arrow fills up while the window's open");
        BotPicture("furnace");
        _s.Clock.Advance(Smelting.RealSeconds(smelt) * 3.2f);
        yield return 0.3f;
        foreach (var x in BotPress(Keys.F)) yield return x;
        yield return 0.2f;
        BotCheck(_s.Inventory.Count("copper_bar") >= barsHad + 3, $"three bars out of it ({_s.Inventory.Count("copper_bar") - barsHad})");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.3f;
        BotCheck(_mode == Mode.Playing, "and Esc closes it");

        // The pond has fish of its own, and nobody else's go in.
        _s.Clock.Minutes = 10 * 60;
        var pond = Raise(BuildingKind.FishPond, x0 + 2, y0 + 8);
        _player.PlaceAt(pond.DoorFront.X, pond.DoorFront.Y, 1);
        SnapCamera();
        Give("trout", 2);
        BotSelect("trout");
        BotInteract(new Point(pond.Door.X, pond.Door.Y));
        yield return 0.3f;
        BotCheck(_s.Inventory.Count("trout") == 2 && Homestead.Holds(pond, "trout") == null, "a trout of the farmer's doesn't go into the pond");
        if (Homestead.FishCount(pond) == 0) Homestead.Stock(pond, _rng, 5);
        BotCheck(Homestead.FishCount(pond) >= 5, $"but it has fish of its own ({string.Join(", ", Homestead.Fish(pond).Select(f => f.Count + " " + f.Id))})");
        Homestead.Stock(pond, _rng, 3);
        // Out onto the jetty on foot, as far as it goes.
        _player.PlaceAt(pond.DoorFront.X, pond.DoorFront.Y, 1);
        var shore = _player.Pos;
        _botMove = new Vector2(0, -1);
        yield return 1.8f;
        _botMove = null;
        yield return 0.2f;
        BotCheck(_s.World.OnJetty(_player.Tile.X, _player.Tile.Y) && shore.Y - _player.Pos.Y > 36, $"walked out on the jetty ({shore.Y - _player.Pos.Y:0} pixels), and stopped at its end");
        // And fish there: cast with the key, wait for a bite, strike, and reel it in.
        if (_s.Inventory.Count("fishing_rod") == 0) Give("fishing_rod", 1);
        Give("bread", 6);
        BotSelect("fishing_rod");
        bool landed = false;
        int inside = Homestead.FishCount(pond);
        var lives = Homestead.Fish(pond).Select(f => f.Id).ToHashSet();
        int Caught() => lives.Sum(id => _s.Inventory.Count(id));
        int had = Caught();
        for (int go = 0; go < 5 && !landed; go++)
        {
            yield return 0.5f;
            foreach (var x in BotPress(Keys.C)) yield return x;
            yield return 0.3f;
            if (go == 0)
            {
                BotCheck(_fishing.Active && Homestead.PondWater(pond, _fishing.Bobber.X, _fishing.Bobber.Y), "the line's out in the farmer's own pond");
                yield return 0.8f;
                BotCheck(_view.Renderer.PondFloat != null, "and the fish have come to look at it");
                BotPicture("pond");
            }
            for (float t = 0; t < 14 && _fishing.State is FishingGame.Stage.Casting or FishingGame.Stage.Waiting; t += 0.05f) yield return 0.05f;
            if (_fishing.State != FishingGame.Stage.Bite) continue;
            foreach (var x in BotPress(Keys.C)) yield return x;
            BotCheck(_fishing.Fish is { } bit && lives.Contains(bit.Id), $"what bites is one of those that live there ({_fishing.Fish?.Id})");
            _fishing.DevSure = true;
            for (float t = 0; t < 6 && _fishing.Active; t += 0.05f) yield return 0.05f;
            landed = Caught() > had;
        }
        BotCheck(landed && Homestead.FishCount(pond) == inside - 1, $"landed one, and there's one fewer in the pond ({inside} -> {Homestead.FishCount(pond)})");
        _fishing.DevSure = false;
        StopFishing();

        // Into the hot spring, tired, and out again as good as new.
        var spring = Raise(BuildingKind.HotSpring, x0 + 8, y0 + 8);
        _player.PlaceAt(spring.DoorFront.X, spring.DoorFront.Y, 1);
        SnapCamera();
        _s.Energy = 10;
        _s.Health = 20;
        BotInteract(new Point(spring.Door.X, spring.Door.Y));
        yield return 1.6f;
        BotCheck(Soaking && !_actors.Contains(_player), "up to the neck in hot water");
        BotCheck(_s.Health == _s.MaxHealth && _s.Energy > 60, $"every heart's back, and energy too ({_s.Energy:0})");
        BotPicture("soak");
        for (float t = 0; t < 5 && Soaking; t += 0.1f) yield return 0.1f;
        yield return 0.3f;
        BotCheck(!Soaking && _actors.Contains(_player), "out again");

        // Night: the wooden archer deals with a wolf by itself.
        _s.Clock.Minutes = 22 * 60;
        var tower = Raise(BuildingKind.Watchtower, x0 + 16, y0 + 8);
        _player.PlaceAt(tower.X + 1, tower.Y + 4, 0);
        SnapCamera();
        var wolf = MakeMonster(MonsterKind.Wolf, new Vector2(tower.X * 16 + 100, tower.Y * 16 + 20), forceChampion: false);
        wolf.ShowNow();
        _monsters.Add(wolf);
        int whole = wolf.Hp;
        for (float t = 0; t < 5 && wolf.Hp == whole; t += 0.1f)
        {
            _s.Health = _s.MaxHealth;
            if (_bolts.Count > 0 && t > 0.3f && _botPics < 90) BotPicture("archer");
            yield return 0.1f;
        }
        BotCheck(wolf.Hp < whole, $"the archer hit a wolf ({whole} to {wolf.Hp})");
        _monsters.Clear();
        _bolts.Clear();

        // The swords' tricks, each on something that can take a blow.
        StandAtFightSpot();
        _s.Health = _s.MaxHealth;
        yield return 0.2f;
        Monster Foe(MonsterKind kind, float dx)
        {
            _monsters.Clear();
            var m = MakeMonster(kind, _player.Pos + new Vector2(dx, 0), forceChampion: false);
            m.ShowNow();
            m.Hp = 500;
            m.Freeze(9);
            _monsters.Add(m);
            return m;
        }
        void Cut(string sword)
        {
            _player.FaceTile(new Point(_player.Tile.X + 1, _player.Tile.Y));
            Slash(ItemDb.Get(sword));
            _player.FaceTile(new Point(_player.Tile.X + 1, _player.Tile.Y));
        }
        var cold = Foe(MonsterKind.Wolf, 18);
        Cut("frost_sword");
        yield return 0.4f;
        BotCheck(cold.Hp < 500 && cold.Chill > 0, "Frostbite chills what it hits");
        var lit = Foe(MonsterKind.Wolf, 18);
        Cut("ember_sword");
        yield return 0.4f;
        int cut = lit.Hp;
        yield return 2.4f;
        BotCheck(cut < 500 && lit.Hp <= cut - 4, $"and an Emberblade's cut goes on burning ({cut} to {lit.Hp})");
        var plain = Foe(MonsterKind.Wolf, 18);
        Cut("sun_sword");
        yield return 0.4f;
        int onWolf = 500 - plain.Hp;
        var dark = Foe(MonsterKind.Ghost, 18);
        Cut("sun_sword");
        yield return 0.4f;
        BotCheck(onWolf > 0 && 500 - dark.Hp > onWolf, $"the Sunblade does {onWolf} to a wolf and {500 - dark.Hp} to a ghost");
        var away = Foe(MonsterKind.Wolf, 38);
        Cut("candy_sword");
        yield return 0.4f;
        bool missed = away.Hp == 500;
        Cut("great_sword");
        yield return 0.6f;
        BotCheck(missed && away.Hp < 500, "a greatsword reaches what a candy cane can't");
        Foe(MonsterKind.Wolf, 18);
        Cut("rapier_sword");
        yield return 0.17f;
        BotCheck(!_player.Busy, "a rapier's drawn back in no time");
        _monsters.Clear();
        _burning.Clear();

        // Something to try out, and a seat.
        _s.Clock.Minutes = 12 * 60;
        var at = _player.Tile;
        w.ObjectAt(at.X + 1, at.Y) = WorldObject.Placed("wind_chimes");
        BotInteract(new Point(at.X + 1, at.Y));
        BotCheck(w.ObjectAt(at.X + 1, at.Y).Item == "wind_chimes", "the chimes ring, and stay where they are");
        w.ObjectAt(at.X + 1, at.Y) = WorldObject.Placed("garden_gnome");
        BotInteract(new Point(at.X + 1, at.Y));
        yield return 0.2f;
        BotCheck(_hud.Noticing, "the gnome has an opinion");
        w.ObjectAt(at.X + 1, at.Y) = default;

        // Every building on its page, down to the last.
        OpenBackpack(Backpack.Tab.Build, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
        yield return 0.8f;
        for (int i = 1; i < BlueprintDb.All.Count; i++) foreach (var x in BotPress(Keys.Down)) yield return x;
        yield return 0.4f;
        BotPicture("buildpage");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.5f;
        BotCheck(_mode == Mode.Playing, "and closed again");
    }

    /// <summary>A house done up by hand: wallpaper, a floor, a window moved, a room built on and walked into; and a loft on a coop.</summary>
    IEnumerable<float> BotDoUpHouse(int hx, int hy)
    {
        var b = Raise(BuildingKind.House, hx, hy);
        _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y, 1);
        SnapCamera();
        yield return 0.2f;
        BotInteract(new Point(b.Door.X, b.Door.Y));
        for (float t = 0; t < 6 && !(_s.World.BuildingId == b.Id && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
        BotCheck(OwnHouse != null, "in the new house");
        int gold = _s.Gold = 20000;
        var wall = WorldGen.RoomEntry(_s.World);
        _player.PlaceAt(wall.X, HomePlans.WallRows, 1);
        yield return 0.2f;
        BotInteract(new Point(wall.X, HomePlans.WallRows - 1));
        yield return 0.4f;
        BotCheck(_mode == Mode.Fitting && _fitter.Now == HomeFitter.Page.Paper, "E at the back wall: the wallpapers are out");
        RoomFit Main() => HomePlans.Of(b).Of(Wing.Main)!;
        string paper = Main().Paper, floor = Main().Floor;
        for (int i = 0; i < 6; i++) foreach (var x in BotPress(Keys.D)) yield return x;
        BotCheck(Main().Paper == paper, "nothing's put up by looking");
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotCheck(Main().Paper != paper && _s.Gold <= gold, $"new wallpaper: {Main().Paper}");
        foreach (var x in BotPress(Keys.E)) yield return x;
        for (int i = 0; i < 4; i++) foreach (var x in BotPress(Keys.D)) yield return x;
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotCheck(Main().Floor != floor, $"a new floor: {Main().Floor}");
        yield return 0.3f;
        BotPicture("doing_up");

        // A window: picked up, carried along the wall and put down again.
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_fitter.Now == HomeFitter.Page.Windows, "the windows");
        var before = Main().Windows.Select(w => w.X).OrderBy(x => x).ToList();
        for (int i = 0; i < 40 && Main().Windows.Count == before.Count; i++)
        {
            foreach (var x in BotPress(_fitter.OverWindow(b) ? Keys.C : Keys.D)) yield return x;
        }
        BotCheck(Main().Windows.Count == before.Count - 1, "one window is in the farmer's hands");
        for (int i = 0; i < 12 && Main().Windows.Count < before.Count; i++)
        {
            for (int k = 0; k < 2; k++) foreach (var x in BotPress(i < 6 ? Keys.A : Keys.D)) yield return x;
            foreach (var x in BotPress(Keys.C)) yield return x;
        }
        var after = Main().Windows.Select(w => w.X).OrderBy(x => x).ToList();
        BotCheck(after.Count == before.Count && !after.SequenceEqual(before), $"and it's somewhere else now ({string.Join(" ", before)} to {string.Join(" ", after)})");

        // Another bed: only looked at first, then bought, and it stands where the old one did. (A new house has none yet.)
        _s.World.ObjectAt(wall.X - 4, HomePlans.WallRows + 2) = WorldObject.Placed(Beds.Plain);
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_fitter.Now == HomeFitter.Page.Beds, "the beds");
        var beds = Beds.In(_s.World, b.Kind);
        string slept = beds.Count > 0 ? _s.World.ObjectAt(beds[0].X, beds[0].Y).Item! : "";
        for (int i = 0; i < 3; i++) foreach (var x in BotPress(Keys.D)) yield return x;
        BotCheck(beds.Count > 0 && _s.World.ObjectAt(beds[0].X, beds[0].Y).Item == slept, "the old one's still there while looking");
        gold = _s.Gold;
        foreach (var x in BotPress(Keys.C)) yield return x;
        yield return 0.3f;
        string nowBed = beds.Count > 0 ? _s.World.ObjectAt(beds[0].X, beds[0].Y).Item! : "";
        BotCheck(nowBed != slept && Beds.All.FirstOrDefault(o => o.Id == nowBed) is { } bought && _s.Gold == gold - bought.Price, $"a {nowBed} for {gold - _s.Gold}g");
        BotPicture("new_bed");

        // A room on to the west, paid for.
        foreach (var x in BotPress(Keys.E)) yield return x;
        Array.Clear(_s.Inventory.Slots);
        foreach (var need in HomePlans.Cost(b.Kind, 0).Needs) _s.Inventory.Add(need.Item, need.Count);
        gold = _s.Gold;
        foreach (var x in BotPress(Keys.C)) yield return x;
        yield return 0.4f;
        BotCheck(HomePlans.Of(b).Extra == 1 && _s.Gold == gold - HomePlans.Cost(b.Kind, 0).Gold, $"a room more for {gold - _s.Gold}g");
        BotPicture("new_room");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.3f;
        BotCheck(_mode == Mode.Playing, "done");
        var wing = HomePlans.Of(b).Rooms.First(r => r.Wing != Wing.Main).Wing;
        int door = HomePlans.DoorColumn(b.Kind, wing), side = wing == Wing.West ? 1 : -1;
        _player.PlaceAt(door + side * 2, HomePlans.DoorTop, 1);
        _botMove = new Vector2(-side, 0);
        yield return 1.4f;
        _botMove = null;
        yield return 0.2f;
        BotCheck(HomePlans.WingAt(b.Kind, _player.Tile.X) == wing && _player.Tile.X != door, "through the doorway into it on foot");
        ExitBuilding();
        for (float t = 0; t < 6 && !(!_s.World.IsInterior && _mode == Mode.Playing); t += 0.1f) yield return 0.1f;
        yield return 0.3f;
        BotCheck(Highmeadow.Art.Sprites.GrownBy(b) == 1, "and the house has a storey more outside");
        BotPicture("house_grown");

        // A loft on a coop.
        var coop = Raise(BuildingKind.Coop, hx, hy + 7);
        _player.PlaceAt(coop.DoorFront.X, coop.DoorFront.Y, 1);
        SnapCamera();
        Array.Clear(_s.Inventory.Slots);
        foreach (var need in GameState.LoftCost(coop).Needs) _s.Inventory.Add(need.Item, need.Count);
        yield return 0.2f;
        BotInteract(new Point(coop.Door.X, coop.Door.Y));
        yield return 0.3f;
        BotCheck(_mode == Mode.LoftConfirm, "the coop asks about a loft");
        BotPicture("loft");
        foreach (var x in BotPress(Keys.Down)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        yield return 0.4f;
        BotCheck(coop.Lofts == 1 && coop.AnimalRoom == 8, "and has room for eight now");
        BotPicture("coop_grown");
    }
}
