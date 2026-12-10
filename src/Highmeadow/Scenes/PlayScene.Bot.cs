using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// A scripted player for testing (run with --scene play --bot). It plays several days through
/// the same code paths as a real player: swings, auto-watering, the backpack, crafting, fishing,
/// the sword, doors, sleeping, passing out and waking up. It never saves.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerator<float>? _bot;
    float _botWait;
    int _botFailures;

    void UpdateBot(float dt)
    {
        if (_bot == null) return;
        _botWait -= dt;
        if (_botWait > 0) return;
        if (!_bot.MoveNext())
        {
            _bot = null;
            Console.WriteLine($"bot: done. {_s.Clock.Season} {_s.Clock.Day}, gold {_s.Gold}, radish {_s.Inventory.Count("radish")}, " +
                              $"wood {_s.Inventory.Count("wood")}, goat hearts {_s.GoatHearts}, fish {_s.FishCaught}, " +
                              $"slimes {_s.SlimesDefeated}, problems {_botFailures}");
            _g.Exit();
            return;
        }
        _botWait = _bot.Current;
    }

    void BotCheck(bool ok, string what)
    {
        Console.WriteLine($"bot: {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) _botFailures++;
    }

    bool BotSelect(string id)
    {
        int i = Array.FindIndex(_s.Inventory.Slots, st => st?.Id == id);
        if (i < 0) return false;
        _s.Inventory.Selected = i;
        return true;
    }

    void BotSwing(Point t)
    {
        var item = _s.SelectedItem!;
        _player.FaceTile(t);
        _player.StartSwing(item.Id, item.Tool);
        _impact = ImpactDelay;
        _impactTile = t;
    }

    void BotInteract(Point t)
    {
        _target = t;
        Interact();
    }

    IEnumerable<float> WaitForMode(Mode mode, float timeout = 20)
    {
        for (float waited = 0; _mode != mode && waited < timeout; waited += 0.1f) yield return 0.1f;
    }

    IEnumerator<float> BotScript()
    {
        var w = _s.Outdoors;
        var field = _s.Outdoors.Layout.PreTilled;
        int days = 0;
        BotCheck(WorldShader.Available, "the light and colour shaders built and passed their self-test");

        while (days < 5)
        {
            foreach (var x in WaitForMode(Mode.Playing)) yield return x;
            if (_s.World.IsInterior)
            {
                ExitBuilding();
                foreach (var x in WaitForMode(Mode.Playing)) yield return x;
            }
            BotCheck(!_s.World.IsInterior, $"outside on the morning of {_s.Clock.Season} {_s.Clock.Day} ({_s.Weather})");
            if (_s.Clock.Minutes < 9 * 60) _s.Clock.Minutes = 9 * 60;

            // Refill at the well.
            var well = w.FindBuilding(BuildingKind.Well)!;
            _player.PlaceAt(well.X, well.Y + 1, 1);
            BotSelect("watering_can");
            _s.Water = 0;
            BotSwing(new Point(well.X, well.Y));
            yield return 0.35f;
            BotCheck(_s.Water == _s.CanCapacity, "refilled the can at the well");

            // Harvest, till and sow the starter field.
            for (int y = field.Y; y < field.Y + field.H; y++)
                for (int x = field.X; x < field.X + field.W; x++)
                {
                    var t = new Point(x, y);
                    _player.PlaceAt(x, y - 1, 0);
                    if (w.CropAt(x, y) is { IsMature: true })
                    {
                        BotInteract(t);
                        yield return 0.1f;
                    }
                    if (w.CropAt(x, y) == null)
                    {
                        if (w.GroundAt(x, y) != Ground.Tilled)
                        {
                            BotSelect("hoe");
                            BotSwing(t);
                            yield return 0.32f;
                        }
                        if (BotSelect("radish_seeds") || BotSelect("potato_seeds"))
                        {
                            _s.UseSelected(x, y, _ev);
                            yield return 0.05f;
                        }
                    }
                }

            // Auto-water: stand in the middle of the field and keep watering while there's dry soil.
            if (_s.Weather != Weather.Rain)
            {
                _player.PlaceAt(field.X + field.W / 2, field.Y + field.H, 1);
                BotSelect("watering_can");
                int dryBefore = DrySoil(field);
                int waterBefore = _s.Water;
                for (int i = 0; i < 40 && DrySoil(field) > 0; i++)
                {
                    _target = _player.Facing;
                    Water(_s.SelectedItem!, pressed: i == 0, held: true);
                    yield return 0.34f;
                }
                BotCheck(DrySoil(field) == 0, $"auto-watered {dryBefore} dry patches");
                BotCheck(waterBefore - _s.Water == dryBefore, $"each patch took water once ({waterBefore - _s.Water} used)");
                int again = _s.Water;
                _target = _player.Facing;
                Water(_s.SelectedItem!, pressed: true, held: true);
                yield return 0.34f;
                BotCheck(_s.Water == again, "watered soil isn't watered twice");
            }

            if (days == 0)
            {
                // Chop the nearest pine down to nothing, break a rock, and ship the wood.
                var tree = Nearest(ObjType.Pine, _player.Tile);
                if (tree is { } tr)
                {
                    _player.PlaceAt(tr.X, tr.Y + 1, 1);
                    BotSelect("axe");
                    for (int i = 0; i < 20 && w.ObjectAt(tr.X, tr.Y).Type != ObjType.None; i++)
                    {
                        BotSwing(tr);
                        yield return 0.32f;
                    }
                    BotCheck(_s.Inventory.Count("wood") > 0, $"tree cleared, wood {_s.Inventory.Count("wood")}");
                }
                var rock = Nearest(ObjType.Rock, _player.Tile);
                if (rock is { } rk)
                {
                    _player.PlaceAt(rk.X, rk.Y + 1, 1);
                    BotSelect("pickaxe");
                    BotSwing(rk);
                    yield return 0.4f;
                }

                // Craft torches at hand: they go to the torch slot, and using one from the hotbar stows it there too.
                _s.Inventory.Add("fiber", 4);
                int torches = _s.Inventory.Count("torch");
                _s.Craft(RecipeDb.All.First(r => r.Output == "torch"), new HashSet<Station> { Station.Hand }, _ev);
                HandleEvents();
                BotCheck(_s.Inventory.Count("torch") == torches + 2, "crafted two torches");
                BotCheck(_s.Inventory.Torch?.Count == torches + 2, "new torches went into the torch slot");
                _player.PlaceAt(well.X + 3, well.Y + 3, 3);
                int free = Array.FindIndex(_s.Inventory.Slots, 0, Inventory.HotbarSize, st => st == null);
                if (free >= 0)
                {
                    _s.Inventory.Slots[free] = new ItemStack("torch", 1);
                    _s.Inventory.Torch!.Count--;
                    _s.Inventory.Selected = free;
                    _target = _player.Facing;
                    _s.UseSelected(_target.X, _target.Y, _ev);
                    HandleEvents();
                    BotCheck(_s.Inventory.Slots[free] == null && _s.Inventory.Torch?.Count == torches + 2
                             && w.ObjectAt(_target.X, _target.Y).Item != "torch", "using a torch stows it instead of placing it");
                }

                // Make a waystone at the workbench, set it by the well, and travel to it from the home stone.
                _s.Inventory.Add("stone", 20);
                _s.Inventory.Add("copper_bar", 2);
                _s.Inventory.Add("coal", 2);
                _s.Craft(RecipeDb.All.First(r => r.Output == Waystones.Id), new HashSet<Station> { Station.Workbench }, _ev);
                HandleEvents();
                BotCheck(_s.Inventory.Count(Waystones.Id) == 1, "crafted a waystone at the workbench");
                var homeStone = _s.Waystones.FirstOrDefault(ws => ws.Name == "Home");
                BotCheck(homeStone != null, "the home waystone stands by the cabin");
                Point? stoneSpot = null;
                for (int r = 2; r < 12 && stoneSpot == null; r++)
                    for (int dx = -r; dx <= r && stoneSpot == null; dx++)
                    {
                        var p = new Point(well.X + dx, well.Y + r);
                        if (_s.CantPlace(ItemDb.Get(Waystones.Id), p.X, p.Y) == null && !w.IsSolid(p.X, p.Y + 1)) stoneSpot = p;
                    }
                if (homeStone != null && stoneSpot is { } spot && BotSelect(Waystones.Id))
                {
                    _player.PlaceAt(spot.X, spot.Y + 1, 1);
                    _target = spot;
                    _s.UseSelected(spot.X, spot.Y, _ev);
                    string why = string.Join("; ", _ev.Where(e => e.Kind == Fx.Fail).Select(e => e.Text));
                    HandleEvents();
                    var placedStone = Waystones.At(_s, spot.X, spot.Y);
                    BotCheck(placedStone != null, "placed a waystone and it joined the list" + (why.Length > 0 ? $" ({why})" : ""));
                    _player.PlaceAt(homeStone.X, homeStone.Y + 1, 1);
                    BotInteract(new Point(homeStone.X, homeStone.Y));
                    BotCheck(_mode == Mode.Waystones, "pressing E at the home stone opens the waystone list");
                    if (placedStone != null && _mode == Mode.Waystones)
                    {
                        StartTeleport(placedStone);
                        foreach (var x in WaitForMode(Mode.Playing, 5)) yield return x;
                        var (lx, ly) = Waystones.Landing(_s.Outdoors, placedStone);
                        BotCheck(_player.Tile == new Point(lx, ly) && _player.Vanish == 0, "travelled to the new waystone and stepped out of the light");
                    }
                    else _mode = Mode.Playing;
                }

                // The backpack opens and closes.
                OpenBackpack(Backpack.Tab.Craft, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
                yield return 0.3f;
                BotCheck(_mode == Mode.Backpack, "backpack opened on the craft tab");
                _backpack.Close(_s);
                _mode = Mode.Playing;

                var bin = w.FindBuilding(BuildingKind.ShippingBin)!;
                _player.PlaceAt(bin.X, bin.Y + 1, 1);
                if (BotSelect("wood")) BotInteract(new Point(bin.X, bin.Y));
                yield return 0.3f;

                // Visit Bruno and buy potatoes.
                var stall = w.FindBuilding(BuildingKind.Stall)!;
                _player.PlaceAt(stall.X + 1, stall.Y + stall.H, 1);
                BotInteract(new Point(stall.X + 1, stall.Y + stall.H - 1));
                yield return 0.5f;
                BotCheck(_mode == Mode.Shop, "Bruno's shop opened");
                _s.Buy("potato_seeds", 3, _ev);
                HandleEvents();
                yield return 0.5f;
                _mode = Mode.Playing;

                // Go fishing at the nearest water: cast, then land a fish straight away.
                var water = NearestGround(Ground.Water, _player.Tile);
                if (water is { } wt && BotSelect("fishing_rod"))
                {
                    _player.PlaceAt(wt.X, wt.Y - 1, 0);
                    _target = wt;
                    StartFishing(_s.SelectedItem!);
                    yield return 0.6f;
                    BotCheck(_fishing.Active, "cast a line");
                    _s.Catch(FishDb.All[0], _ev);
                    StopFishing();
                    HandleEvents();
                    BotCheck(_s.FishCaught == 1, "caught a fish");
                }

                // The pause menu and the controls page.
                OpenPause();
                yield return 0.3f;
                _mode = Mode.Controls;
                yield return 0.3f;
                OpenAchievements();
                BotCheck(_s.Achieved.ContainsKey("first_sprout"), "earned First Sprout for planting");
                yield return 0.3f;
                _mode = Mode.Playing;
            }

            // Pet Pebble.
            _player.Pos = _goat.Pos + new Vector2(0, 10);
            _target = _player.Facing;
            Interact();
            yield return 0.4f;

            // Eat something on day two.
            if (days == 1 && BotSelect("hot_cocoa"))
            {
                _s.Energy = 50;
                _s.UseSelected(0, 0, _ev);
                yield return 0.3f;
            }

            if (days == 1)
            {
                // A night out with a sword: a slime appears and is beaten.
                _s.Clock.Minutes = 22 * 60;
                BotSelect("wooden_sword");
                _player.PlaceAt(60, 16, 3);
                var sl = new Slime(_player.Pos + new Vector2(14, 0), 2, 9);
                _slimes.Add(sl);
                for (int i = 0; i < 6 && !sl.Dead; i++)
                {
                    sl.Pos = _player.Pos + new Vector2(14, 0);
                    Slash(_s.SelectedItem!);
                    yield return 0.35f;
                }
                BotCheck(sl.Dead && _s.SlimesDefeated == 1, "beat a night slime with the sword");
            }

            if (days == 2)
            {
                // Stay out far too late.
                _s.Clock.Minutes = GameClock.PassOutTime - 10;
                Console.WriteLine("bot: staying up late");
            }
            else
            {
                // Walk home, go in, and use the bed.
                var cabin = w.FindBuilding(BuildingKind.Cabin)!;
                _player.PlaceAt(_s.Outdoors.Layout.CabinDoorFront.X, _s.Outdoors.Layout.CabinDoorFront.Y, 1);
                BotInteract(new Point(cabin.Door.X, cabin.Door.Y));
                foreach (var x in WaitForMode(Mode.Playing)) yield return x;
                BotCheck(_s.World.IsInterior, "went into the cabin");
                var bed = FindPlaced(_s.World, "bed");
                if (bed is { } bd)
                {
                    _player.PlaceAt(bd.X + 1, bd.Y, 2);
                    BotInteract(bd);
                }
                BotCheck(_mode == Mode.SleepConfirm, "the bed asks to sleep");
                yield return 0.3f;
                StartSleep(passedOut: false);
            }

            foreach (var x in WaitForMode(Mode.Summary)) yield return x;
            yield return 0.8f;
            BotCheck(_s.World.IsInterior, "woke up indoors");
            StartMorning();
            days++;
        }
    }

    int DrySoil(TileRect r)
    {
        int n = 0;
        for (int y = r.Y; y < r.Y + r.H; y++)
            for (int x = r.X; x < r.X + r.W; x++)
                if (_s.NeedsWater(x, y)) n++;
        return n;
    }

    static Point? FindPlaced(World w, string item)
    {
        for (int y = 0; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
                if (w.ObjectAt(x, y) is { Type: ObjType.Placed } o && o.Item == item) return new Point(x, y);
        return null;
    }

    Point? Nearest(ObjType type, Point from)
    {
        var w = _s.Outdoors;
        Point? best = null;
        int bestD = int.MaxValue;
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
            {
                if (w.ObjectAt(x, y).Type != type || w.IsSolid(x, y + 1)) continue;
                int d = Math.Abs(x - from.X) + Math.Abs(y - from.Y);
                if (d < bestD) (best, bestD) = (new Point(x, y), d);
            }
        return best;
    }

    Point? NearestGround(Ground g, Point from)
    {
        var w = _s.Outdoors;
        Point? best = null;
        int bestD = int.MaxValue;
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
            {
                if (w.GroundAt(x, y) != g || !w.CanStand(x, y - 1, w.LevelAt(x, y - 1))) continue;
                int d = Math.Abs(x - from.X) + Math.Abs(y - from.Y);
                if (d < bestD) (best, bestD) = (new Point(x, y), d);
            }
        return best;
    }
}
