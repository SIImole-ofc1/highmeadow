using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// A scripted player for testing (run with --scene play --bot). It plays several days through
/// the same code paths as a real player: swings, auto-watering, the backpack, crafting, fishing,
/// the sword, doors, sleeping, passing out and waking up. It never saves.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerator<float>? _bot;
    Vector2? _botMove;   // the bot's hands on the keys: a direction to walk, and a jump
    bool _botJump, _botRoll;
    float _botWait;
    float _botClock;     // game seconds since the bot started, for timing things exactly
    int _botFailures;

    void UpdateBot(float dt)
    {
        if (_bot == null) return;
        _botClock += dt;
        _botWait -= dt;
        if (_botWait > 0) return;
        if (!_bot.MoveNext())
        {
            _bot = null;
            if (_g.Audio.TracksStarted > 0) Console.WriteLine($"bot: music played {_g.Audio.TracksStarted} track(s), now \"{_g.Audio.NowPlaying?.Name}\"");
            Console.WriteLine($"bot: done. {_s.Clock.Season} {_s.Clock.Day}, gold {_s.Gold}, radish {_s.Inventory.Count("radish")}, " +
                              $"wood {_s.Inventory.Count("wood")}, goat hearts {_s.GoatHearts}, fish {_s.FishCaught}, " +
                              $"monsters {_s.Counter(Achievements.Monsters)}, hearts {_s.Health / (float)GameState.HeartHp:0.#}, problems {_botFailures}");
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

    int _botPics;

    /// <summary>A picture of this moment, if they were asked for (--botpics FOLDER).</summary>
    void BotPicture(string name)
    {
        if (_g.Dev.BotPics is not { } to) return;
        Directory.CreateDirectory(to);
        _g.SaveNext = Path.Combine(to, $"{++_botPics:00}_{name}.png");
    }

    /// <summary>Presses a key and lets it go again. From the first one on, the real keyboard is left out of it.</summary>
    IEnumerable<float> BotPress(Keys k)
    {
        _g.Input.Script = new[] { k };
        yield return 0.03f;
        _g.Input.Script = Array.Empty<Keys>();
        yield return 0.05f;
    }

    bool BotSelect(string id)
    {
        var slots = _s.Inventory.Slots;
        int i = Array.FindIndex(slots, st => st?.Id == id);
        if (i < 0) return false;
        if (i >= Inventory.HotbarSize)
        {
            // Only the hotbar can be picked: swap it down into the slot in hand, as a player would.
            int h = _s.Inventory.Selected;
            (slots[h], slots[i]) = (slots[i], slots[h]);
            i = h;
        }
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

    /// <summary>Holds a direction and presses jump, then lets go once the farmer is down again.</summary>
    IEnumerable<float> BotJump(Vector2 dir, float hold = 0.7f)
    {
        _botMove = dir;
        _botJump = true;
        for (float t = 0; t < hold; t += 0.05f) yield return 0.05f;
        _botMove = null;
        for (float t = 0; t < 1 && _player.InAir; t += 0.05f) yield return 0.05f;
    }

    /// <summary>A bush or rock near the cabin with open ground either side of it, east to west.</summary>
    Point? BushToJump(bool bushOnly = false)
    {
        var w = _s.Outdoors;
        var home = w.Layout.CabinDoorFront;
        bool open(int x, int y, int level) => w.InBounds(x, y) && w.IsClear(x, y) && !w.IsSolid(x, y) && w.LevelAt(x, y) == level
            && w.GroundAt(x, y) is Ground.Grass or Ground.Path;
        for (int r = 2; r < 80; r++)
            for (int dy = -r; dy <= r; dy++)
                foreach (int dx in new[] { -r, r })
                {
                    int x = home.X + dx, y = home.Y + dy;
                    if (!w.InBounds(x, y) || w.ObjectAt(x, y).Type is not (ObjType.Bush or ObjType.Rock) || bushOnly && w.ObjectAt(x, y).Type != ObjType.Bush) continue;
                    int l = w.LevelAt(x, y);
                    if (open(x - 1, y, l) && open(x + 1, y, l) && open(x + 2, y, l) && !w.IsSolid(x - 1, y - 1) && !w.IsSolid(x - 1, y + 1))
                        return new Point(x, y);
                }
        return null;
    }

    IEnumerable<float> BotJumps()
    {
        var w = _s.Outdoors;
        var home = w.Layout.CabinDoorFront;
        bool open(int x, int y, int level) => w.InBounds(x, y) && w.IsClear(x, y) && !w.IsSolid(x, y) && w.LevelAt(x, y) == level
            && w.GroundAt(x, y) is Ground.Grass or Ground.Path;

        // Over a bush (or a rock), from the west.
        var bush = BushToJump();
        BotCheck(bush != null, "found a bush to jump over");
        if (bush is { } b)
        {
            _player.PlaceAt(b.X - 1, b.Y, 3);
            foreach (var x in BotJump(new Vector2(1, 0), 0.8f)) yield return x;
            BotCheck(_player.Tile.X > b.X && _player.Tile.Y == b.Y && !_player.InAir, $"jumped over the {w.ObjectAt(b.X, b.Y).Type.ToString().ToLower()} at {b.X},{b.Y}");
        }

        // Straight through a bush on foot, no jump needed, and it wobbles like jelly.
        if (BushToJump(bushOnly: true) is { } through)
        {
            _player.PlaceAt(through.X - 1, through.Y, 3);
            _botMove = new Vector2(1, 0);
            bool wobbled = false;
            for (float wt = 0; wt < 0.6f; wt += 0.05f)
            {
                yield return 0.05f;
                wobbled |= _view.Renderer.Wobbling > 0;
            }
            _botMove = null;
            BotCheck(_player.Tile.X > through.X && _player.Tile.Y == through.Y, $"walked straight through the bush at {through.X},{through.Y} (now at {_player.Tile.X},{_player.Tile.Y})");
            BotCheck(wobbled, "the bush wobbled like jelly");
        }
        else BotCheck(false, "found a bush to walk through");

        // Down a ledge and back up.
        Point? cliff = null;
        for (int r = 2; r < 120 && cliff == null; r++)
            foreach (int dx in new[] { -r, r })
            {
                int x = home.X + dx;
                for (int y = w.Horizon + 2; y < w.Height - 2; y++)
                {
                    if (w.GroundAt(x, y) != Ground.Cliff) continue;
                    int low = w.LevelAt(x, y);
                    bool ok = true;
                    for (int k = -1; k <= 1; k++)
                        ok &= w.GroundAt(x + k, y) == Ground.Cliff && open(x + k, y - 1, low + 1) && open(x + k, y + 1, low);
                    if (ok) { cliff = new Point(x, y); break; }
                }
                if (cliff != null) break;
            }
        BotCheck(cliff != null, "found a ledge to jump from");
        if (cliff is { } c)
        {
            int low = w.LevelAt(c.X, c.Y);
            _player.PlaceAtPixel(new Vector2(c.X * 16 + 8, c.Y * 16 - 4), 0);
            foreach (var x in BotJump(new Vector2(0, 1))) yield return x;
            BotCheck(_player.Foot.Level == low && _player.Tile.Y > c.Y, $"jumped down the ledge at {c.X},{c.Y} (level {_player.Foot.Level}, row {_player.Tile.Y})");
            _player.PlaceAtPixel(new Vector2(c.X * 16 + 8, (c.Y + 1) * 16 + 4), 1); // at the foot of the cliff
            foreach (var x in BotJump(new Vector2(0, -1))) yield return x;
            BotCheck(_player.Foot.Level == low + 1 && _player.Tile.Y < c.Y, $"jumped back up onto the ledge (level {_player.Foot.Level}, row {_player.Tile.Y})");
        }

        // Bare tilled soil turns back to grass under a landing.
        var soil = w.Layout.PreTilled;
        Point? bare = null;
        for (int y = soil.Y; y < soil.Y + soil.H && bare == null; y++)
            for (int x = soil.X; x < soil.X + soil.W && bare == null; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y) && w.Layout.Owns(x, y)) bare = new Point(x, y);
        for (int r = 2; r < 30 && bare == null; r++)
            for (int dy = -r; dy <= r && bare == null; dy++)
                for (int dx = -r; dx <= r && bare == null; dx++)
                {
                    var p = new Point(home.X + dx, home.Y + dy);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && w.GroundAt(p.X, p.Y) == Ground.Grass && w.IsClear(p.X, p.Y)
                        && w.IsClear(p.X, p.Y - 1) && w.Layout.Owns(p.X, p.Y)) bare = p;
                }
        if (bare is { } t && BotSelect("hoe"))
        {
            _player.PlaceAt(t.X, t.Y - 1, 0);
            BotSwing(t);
            yield return 0.35f;
            BotCheck(w.GroundAt(t.X, t.Y) == Ground.Tilled, "tilled a patch to jump on");
            _player.PlaceAt(t.X, t.Y, 0);
            foreach (var x in BotJump(Vector2.Zero, 0.1f)) yield return x;
            BotCheck(w.GroundAt(t.X, t.Y) == Ground.Grass, "landing on the bare soil trod it back to grass");
        }
        else BotCheck(false, "found grass to till for the landing test");
    }

    IEnumerable<float> WaitForMode(Mode mode, float timeout = 20)
    {
        for (float waited = 0; _mode != mode && waited < timeout; waited += 0.1f) yield return 0.1f;
    }

    /// <summary>
    /// The longer parts of the bot's days. They can each run on their own too ("--botonly fights"), side by side
    /// with "--botonly days", which leaves them all out.
    /// </summary>
    IEnumerable<float>[] BotPart(string name) => name switch
    {
        "shops" => new[] { BotShops() },
        "friends" => new[] { BotFriends() },
        "talks" => new[] { BotTalks() },
        "quests" => new[] { BotQuests() },
        "fights" => new[] { BotNightFight(), BotMagic(), BotFoes(), BotPerks(), BotHunt(), BotDepth(), BotMoves() },
        "brews" => new[] { BotWitch(), BotBrews(), BotOnTheGo(), BotCreative(), BotLooks() },
        "ruins" => new[] { BotRuins() },
        "bosses" => new[] { BotBosses() },
        "victories" => new[] { BotVictories() },
        "growth" => new[] { BotGrowth() },
        "powers" => new[] { BotPowers() },
        "pad" => new[] { BotPad() },
        "ranks" => new[] { BotRanks() },
        "works" => new[] { BotWorks() },
        "summons" => new[] { BotSummons() },
        "girls" => new[] { BotGirls() },
        "music" => new[] { BotMusic() },
        "homestead" => new[] { BotHomestead() },
        "guide" => new[] { BotGuide() },
        "stables" => new[] { BotStables() },
        "onthego" => new[] { BotOnTheGo() },   // (by itself; it's part of "brews" too)
        _ => Array.Empty<IEnumerable<float>>(),
    };

    IEnumerable<float> BotRuins()
    {
        _devVaultBoss = MonsterKind.Golem;   // these two checks meet the stone golem in every great chamber
        foreach (var x in BotCrypt()) yield return x;
        BotLands();
        foreach (var x in BotPlaces()) yield return x;
        foreach (var x in BotKing()) yield return x;
        _devVaultBoss = null;
    }

    /// <summary>Which of a part's bosses this run takes: all, or with "--botonly summons:2/3" the second of every three.</summary>
    IEnumerable<T> BotShare<T>(IEnumerable<T> all)
    {
        if (_g.Dev.BotOnly?.Split(':', '/') is not [_, var share, var of]) return all;
        int k = int.Parse(share) - 1, n = int.Parse(of);
        return all.Where((_, i) => i % n == k);
    }

    IEnumerator<float> BotScript()
    {
        string? only = _g.Dev.BotOnly?.Split(':')[0];
        if (only is not (null or "days"))
        {
            foreach (var x in WaitForMode(Mode.Playing)) yield return x;
            if (_s.World.IsInterior)
            {
                ExitBuilding();
                foreach (var x in WaitForMode(Mode.Playing)) yield return x;
            }
            foreach (var x in BotPart(only).SelectMany(part => part)) yield return x;
            yield break;
        }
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

                // Craft torches at hand: they go in the torch box; one put on the hotbar is held lit, and using it sets it down.
                _s.Inventory.Add("fiber", 4);
                int torches = _s.Inventory.Count("torch");
                int boxed = _s.Inventory.Torch?.Count ?? 0;
                _s.Craft(RecipeDb.All.First(r => r.Output == "torch"), new HashSet<Station> { Station.Hand }, _ev);
                HandleEvents();
                BotCheck(_s.Inventory.Count("torch") == torches + 2, "crafted two torches");
                BotCheck(_s.Inventory.Torch?.Count == boxed + 2, "new torches went into the torch box");
                _player.PlaceAt(well.X + 3, well.Y + 3, 3);
                int free = Array.FindIndex(_s.Inventory.Slots, Inventory.HotbarSize, st => st == null);
                if (free >= 0 && _s.Inventory.Torch is { Count: > 1 } box)
                {
                    _s.Inventory.Slots[free] = new ItemStack(Inventory.TorchId, 1);
                    box.Count--;
                }
                int before = _s.Inventory.Count("torch");
                if (BotSelect("torch"))
                {
                    int held = _s.Inventory.Selected;
                    yield return 0.1f;
                    BotCheck(_player.TorchLit, "holding torches on the hotbar lights one");
                    _target = _player.Facing;
                    _s.World.ObjectAt(_target.X, _target.Y) = default;
                    _s.UseSelected(_target.X, _target.Y, _ev);
                    HandleEvents();
                    BotCheck(_s.Inventory.Count("torch") == before - 1 && _s.World.HasPlaced(_target.X, _target.Y, "torch"), "using a torch sets it down");
                    _s.World.ObjectAt(_target.X, _target.Y) = default;
                    _s.Inventory.Selected = held + 1;
                    yield return 0.1f;
                    BotCheck(!_player.TorchLit || _s.SelectedItem?.Id == "torch", "no torch is held once something else is picked");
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

                // Jumping: over a bush, down a ledge and back up it, and treading bare soil back to grass.
                foreach (var x in BotJumps()) yield return x;

                // The backpack opens and closes.
                OpenBackpack(Backpack.Tab.Craft, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
                yield return 0.3f;
                BotCheck(_mode == Mode.Backpack, "backpack opened on the craft tab");
                _backpack.Close(_s);
                _mode = Mode.Playing;

                // Dropping: three stones tossed down land on the ground, and walking over them picks them up.
                _s.Inventory.Add("stone", 3);
                int stones = _s.Inventory.Count("stone");
                _s.Inventory.Remove("stone", 3);
                DropStack("stone", 3);
                var tossed = _s.World.Drops[^1];
                yield return 1.4f;
                BotCheck(_s.World.Drops.Contains(tossed) && _s.Inventory.Count("stone") == stones - 3,
                    $"dropped three stones: they lie on the ground {Vector2.Distance(_player.Pos, new Vector2(tossed.X, tossed.Y)):0} px away");
                // (They stay put till you've stepped away from them once.)
                _player.PlaceAtPixel(new Vector2(tossed.X, tossed.Y) + new Vector2(40, 0), _player.Dir);
                yield return 0.1f;
                _player.PlaceAtPixel(new Vector2(tossed.X, tossed.Y) + new Vector2(10, 0), _player.Dir);
                for (float t = 0; t < 1.5f && _s.World.Drops.Contains(tossed); t += 0.1f) yield return 0.1f;
                BotCheck(!_s.World.Drops.Contains(tossed) && _s.Inventory.Count("stone") == stones, "walked over them and picked them back up");

                // Leave some wood in Tobiah's crate at the market stand: it sells overnight.
                var stand = w.FindBuilding(BuildingKind.ShippingBin)!;
                BotCheck(stand.W == 3 && stand.H == 2, $"the market stand stands in the home village ({stand.W}x{stand.H}), not a box");
                // (The stand is in the village street now: the folk are let get where they're going first,
                // so nobody walking past is the one in reach.)
                foreach (var a in _villagerActors.Where(a => a.Data.Folk != null)) a.SnapToWork(_s.Clock.Minutes);
                _player.PlaceAt(stand.X + 1, stand.Y + stand.H, 1);
                if (BotSelect("wood"))
                {
                    BotInteract(new Point(stand.X + 1, stand.Y + stand.H - 1));
                    HandleEvents();
                    BotCheck(_s.Shipped.Any(st => st.Id == "wood"), "left wood in the stand's crate, to sell overnight");
                }
                yield return 0.3f;

                // Visit Bruno and buy potatoes.
                var stall = w.FindBuilding(BuildingKind.Stall)!;
                _player.PlaceAt(stall.X + 1, stall.Y + stall.H, 1);
                // (A goat or a cow that wanders within reach is petted first, so try again once it has moved on.)
                for (int i = 0; i < 6 && _mode != Mode.Shop; i++)
                {
                    if (Conversing)
                    {
                        // Meeting Bruno for the first time: he says who he is. Then to his seeds.
                        BotCheck(_with?.Who.Name == "Bruno" && _mode == Mode.Cutscene, $"Bruno introduced himself ({_with?.Who.Name}, {_mode})");
                        foreach (var x in BotHearOut()) yield return x;
                        if (_with is { } bruno) Choose(bruno, TalkChoice.Buy);
                        yield return 0.3f;
                        continue;
                    }
                    BotInteract(new Point(stall.X + 1, stall.Y + stall.H - 1));
                    yield return 0.5f;
                }
                BotCheck(_mode == Mode.Shop, $"Bruno's shop opened ({_mode} at {_s.Clock.Minutes / 60}:{_s.Clock.Minutes % 60:00}, stall open {_s.StallOpen})");
                _s.Buy("potato_seeds", 3, _ev);
                HandleEvents();
                yield return 0.5f;
                BackFromShop(true);
                yield return 0.4f;
                BotCheck(_mode == Mode.Villager && _box.Shown.Length > 0, $"and he had a word about it: \"{_box.Shown}\"");
                EndTalk();
                foreach (var step in BotHomeVillage()) yield return step;
                if (only == null)
                    foreach (var step in BotShops()) yield return step;

                // Go fishing at the nearest water: cast, then land a fish straight away.
                var water = NearestGround(Ground.Water, _player.Tile);
                BotCheck(_s.Inventory.Count("fishing_rod") == 0, "nobody begins with a fishing rod");
                _s.Inventory.Add("fishing_rod", 1);
                if (water is { } wt && BotSelect("fishing_rod"))
                {
                    _player.PlaceAt(wt.X, wt.Y - 1, 0);
                    _target = wt;
                    // No bait, no cast.
                    var baits = Bait.Breads.Concat(Bait.Vegetables).Append(Bait.DriedFish).ToDictionary(b => b, b => _s.Inventory.Count(b));
                    foreach (var (b, n) in baits) _s.Inventory.Remove(b, n);
                    StartFishing(_s.SelectedItem!);
                    HandleEvents();
                    BotCheck(!_fishing.Active, "no bait, no cast");
                    _s.Inventory.Add("bread", 3);
                    _useCooldown = 0;
                    StartFishing(_s.SelectedItem!);
                    BotCheck(_fishing.Active && _s.Inventory.Count("bread") == 2 && _fishing.BaitId == "bread", "baited the hook with bread and cast");
                    foreach (var (b, n) in baits) if (n > 0) _s.Inventory.Add(b, n);
                    yield return 0.6f;
                    BotCheck(_fishing.Active, "cast a line");
                    _s.Catch(FishDb.All[0], _ev);
                    StopFishing();
                    HandleEvents();
                    BotCheck(_s.FishCaught == 1, "caught a fish");
                }

                // Walking in from the bank: the water lets the farmer in, to wade and then swim.
                {
                    var from = _player.Tile;
                    Point? bank = null;
                    Point step = default;
                    for (int r = 1; r < 90 && bank == null; r++)
                        for (int y = from.Y - r; y <= from.Y + r && bank == null; y++)
                            for (int x = from.X - r; x <= from.X + r; x++)
                            {
                                if (Math.Max(Math.Abs(x - from.X), Math.Abs(y - from.Y)) != r || !w.InBounds(x, y) || w.GroundAt(x, y) == Ground.Water
                                    || !w.CanStand(x, y, w.LevelAt(x, y)) || !w.ObjectAt(x, y).IsEmpty) continue;
                                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                                    if (w.InBounds(x + dx * 3, y + dy * 3) && w.IsDeep(x + dx * 3, y + dy * 3) && w.Swimmable(x + dx, y + dy, w.LevelAt(x, y)))
                                    { bank = new Point(x, y); step = new Point(dx, dy); break; }
                                if (bank != null) break;
                            }
                    if (bank is { } bk)
                    {
                        _player.PlaceAt(bk.X, bk.Y, 0);
                        yield return 0.2f;
                        _botMove = new Vector2(step.X, step.Y);
                        yield return 0.9f;
                        _botMove = null;
                        BotCheck(_player.Wading || _player.Swimming, $"walked off the bank at {bk.X},{bk.Y} into the water ({(_player.Swimming ? "swimming" : _player.Wading ? "wading" : "still dry")})");
                        _player.PlaceAt(from.X, from.Y, 0);
                        yield return 0.2f;
                    }
                }

                // Swimming: out in open water the farmer swims (not rescued back to the bank) and can move about.
                var home = _player.Tile;
                Point? deep = null;
                for (int r = 1; r < 90 && deep == null; r++)
                    for (int dy = -r; dy <= r && deep == null; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = home.X + dx, y = home.Y + dy;
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && w.IsDeep(x, y) && w.IsDeep(x - 1, y) && w.IsDeep(x + 1, y)) { deep = new Point(x, y); break; }
                        }
                if (deep is { } dp)
                {
                    _player.PlaceAt(dp.X, dp.Y, 2);
                    yield return 0.3f;
                    var at = _player.Pos;
                    BotCheck(_player.Swimming && _player.Tile == dp, $"swimming in deep water at {dp.X},{dp.Y}");
                    _botMove = new Vector2(-1, 0);
                    yield return 0.25f;
                    _botMove = null;
                    BotCheck(_player.Pos.X < at.X - 3, $"swam {at.X - _player.Pos.X:0} px across the water");
                    _player.PlaceAt(home.X, home.Y, 0);
                    yield return 0.2f;
                }

                // The pause menu and the controls page.
                OpenPause();
                yield return 0.3f;
                _mode = Mode.Controls;
                yield return 0.3f;
                OpenAchievements();
                BotCheck(_s.Achieved.ContainsKey("first_sprout"), "earned First Sprout for planting");
                yield return 0.3f;
                BotCheck(_s.PrizeClaimed("first_sprout"), "First Sprout's prize was given");

                // The Adventure branch: Deep Pockets makes the bag bigger.
                int bagWas = _s.Inventory.Slots.Length;
                _s.SkillPoints++;
                bool pockets = _s.Learn("deep_pockets");
                BotCheck(pockets && _s.Inventory.Slots.Length > bagWas, $"Deep Pockets grew the bag from {bagWas} to {_s.Inventory.Slots.Length} slots");

                // The level-up tree: a day's work earns XP, and a point is spent if there is one.
                BotCheck(_s.Level > 0 || _s.Xp > 0, "earned XP from the day's work");
                OpenTree(fromPause: true);
                yield return 0.3f;
                if (_s.SkillPoints > 0 && Skills.All.FirstOrDefault(_s.CanLearn) is { } perk)
                    BotCheck(_s.Learn(perk.Id), $"learned {perk.Name}");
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

            if (days == 1 && only == null)
                foreach (var x in new[] { "fights", "brews", "ruins", "bosses", "summons", "victories", "growth" }.SelectMany(BotPart).SelectMany(part => part)) yield return x;

            Vector2 upAt = default;
            int upHealth = 0;
            if (days == 2)
            {
                // Stay up all night, out in the field: past 2 am nothing happens, and at 6 the day turns over right here.
                _s.Clock.Minutes = GameClock.PassOutTime - 10;
                Console.WriteLine("bot: staying up all night");
                for (float t = 0; t < 25 && _s.Clock.Minutes < GameClock.PassOutTime + 10; t += 0.1f) yield return 0.1f;
                BotCheck(_mode == Mode.Playing && _s.Clock.Minutes >= GameClock.PassOutTime, "still up and about after 2 am");
                _s.Health = _s.MaxHealth - 30;
                upHealth = _s.Health;
                upAt = _player.Pos;
                _s.Clock.Minutes = GameClock.NightEnd - 10;
                // Past 5 am no more come out; the night's last ones are sent off so their blows can't shove the farmer about.
                _monsters.Clear();
            }
            else if (days == 3)
            {
                // Down to the last half heart, with a skeleton close by.
                _s.Clock.Minutes = 23 * 60;
                BotSelect("wooden_sword");
                StandAtFightSpot();
                _s.Health = 5;
                _monsters.Add(MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(14, 0), type: SkeletonType.Club));
                Console.WriteLine("bot: letting a skeleton win");
                foreach (var x in WaitForMode(Mode.Dead, 30)) yield return x; // a slow skeleton can take a while to land its blow
                BotCheck(_fainted && _s.Health == 0, "fainted when the last heart ran out");
                if (_dead is { } dead)
                {
                    yield return 1.0f;
                    BotCheck(!dead.TryMend((_, _) => { }) && !dead.Broken, "the faint screen fades in before the heart can be mended");
                    BotPicture("dead-1");
                    yield return 2.0f;
                    BotPicture("dead-2");
                    BotCheck(dead.Broken && dead.TryMend((n, v) => Sfx(n, v)), "the heart broke, and clicking it mends it");
                    yield return 0.6f;
                    BotPicture("dead-3");
                    BotCheck(dead.Mending && !dead.Done, "it's sewn up stitch by stitch");
                    yield return 1.2f;
                    BotPicture("dead-4");
                    foreach (var x in WaitForMode(Mode.FadeOut, 10)) yield return x;
                    BotCheck(_dead == null, "the farmer wakes again once the heart is mended");
                }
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

            foreach (var x in WaitForMode(Mode.Summary, 30)) yield return x;
            yield return 0.8f;
            if (days == 2)
            {
                // (Within four tiles: a night monster or two may have knocked the farmer about a little; being sent home would be far further.)
                BotCheck(!_s.World.IsInterior && Vector2.Distance(_player.Pos, upAt) < 64 && _s.Clock.Minutes == GameClock.DayStart,
                    $"dawn turned the day over where the farmer stood (moved {Vector2.Distance(_player.Pos, upAt):0.0}, at {_s.Clock.Minutes}, inside {_s.World.IsInterior})");
                BotCheck(_s.Health <= upHealth && _s.Energy >= _s.MaxEnergy / 2, "no sleep, so no hearts mended (energy back to half)");
            }
            else
            {
                BotCheck(_s.World.IsInterior, "woke up indoors");
                if (days == 3) BotCheck(_s.Health == _s.MaxHealth / 2 && !_fainted, "woke from fainting with half the hearts");
                else BotCheck(_s.Health == _s.MaxHealth, "a night's sleep mended the hearts");
            }
            StartMorning();
            days++;
        }
    }

    /// <summary>
    /// A night out with a sword: the farmer walks while slashing, beats one of each monster, gets
    /// hurt by a gnome's dart (hearts, not energy), and eats to mend it.
    /// </summary>
    IEnumerable<float> BotNightFight()
    {
        _s.Clock.Minutes = 22 * 60;
        BotSelect("wooden_sword");
        StandAtFightSpot();
        yield return 0.2f;

        // A dodge roll: two tiles the way the farmer faces, and blows pass over it.
        _player.Dir = 3;
        var rollFrom = _player.Pos;
        _botRoll = true;
        yield return 0.1f;
        BotCheck(_player.Rolling, "Ctrl starts a dodge roll");
        for (float t = 0; t < 1 && _player.Rolling; t += 0.05f) yield return 0.05f;
        float rolled = _player.Pos.X - rollFrom.X;
        BotCheck(rolled > 24 && rolled <= Player.RollDistance + 0.5f, $"the roll carried the farmer {rolled:0} pixels");
        StandAtFightSpot();
        yield return 0.6f;

        _botMove = new Vector2(-1, 0);
        var from = _player.Pos;
        Slash(_s.SelectedItem!);
        yield return 0.15f;
        BotCheck(_player.Slashing && Vector2.Distance(from, _player.Pos) > 3, "walks while slashing");
        _botMove = null;
        yield return 0.3f;
        StandAtFightSpot();

        foreach (var kind in new[] { MonsterKind.Slime, MonsterKind.Gnome, MonsterKind.Skeleton })
        {
            var m = MakeMonster(kind, _player.Pos + new Vector2(16, 0), forceChampion: false, type: SkeletonType.Club);
            _monsters.Add(m);
            yield return 0.6f;
            int before = _s.Counter(Achievements.Monsters), swings = 0;
            // Held down, the sword slashes again as soon as each swing ends.
            for (float t = 0; t < 6 && !m.Dead; t += 0.05f)
            {
                m.Pos = _player.Pos + new Vector2(16, 0);
                if (!_player.Busy && _slash < 0)
                {
                    Slash(_s.SelectedItem!);
                    swings++;
                }
                yield return 0.05f;
            }
            BotCheck(m.Dead && _s.Counter(Achievements.Monsters) == before + 1, $"beat a {Monsters.Name(kind)} in {swings} swings");
        }
        BotCheck(_s.SlimesDefeated == 1 && _s.Counter(Achievements.Gnomes) == 1 && _s.Inventory.Count("bone") > 0,
            "each monster left its loot");

        // A gnome left alone (no other monster wandering in) darts in and takes half a heart, not energy.
        _monsters.Clear();
        _s.Health = _s.MaxHealth;
        float energy = _s.Energy;
        var g = MakeMonster(MonsterKind.Gnome, _player.Pos + new Vector2(50, 0), forceChampion: false);
        _monsters.Add(g);
        for (float t = 0; t < 12 && _s.Health == _s.MaxHealth; t += 0.1f)
        {
            _spawnTimer = 5;
            yield return 0.1f;
        }
        int dart = Math.Max(1, (int)MathF.Round(Monsters.Damage(MonsterKind.Gnome) * Monsters.DamageGrowth(MonsterLevel)));
        BotCheck(_s.Health == _s.MaxHealth - dart && _s.Energy == energy, $"a gnome's dart took half a heart and no energy (hearts {_s.Health}/{_s.MaxHealth}, energy {energy} -> {_s.Energy}, {_monsters.Count(m => m.Active)} about)");
        g.Leaving = true;

        // Food mends hearts (eaten from the first hotbar slot, borrowed for a moment).
        var kept = _s.Inventory.Slots[0];
        _s.Inventory.Slots[0] = new ItemStack("trail_mix", 1);
        _s.Inventory.Selected = 0;
        int health = _s.Health;
        _s.UseSelected(0, 0, _ev);
        HandleEvents();
        _s.Inventory.Slots[0] = kept;
        BotCheck(_s.Health == Math.Min(_s.MaxHealth, health + 10), "trail mix mended a heart");
        yield return 0.5f;
    }

    /// <summary>
    /// Magic: a spark wand beats a slime from a distance, a fireball bursts on two gnomes at once,
    /// frost slows a skeleton, mending gives hearts back, and an empty mana bar refuses a spell
    /// until it trickles back.
    /// </summary>
    IEnumerable<float> BotMagic()
    {
        _monsters.Clear();
        _s.Clock.Minutes = 22 * 60;
        foreach (var id in new[] { "spark_wand", "fire_staff", "frost_staff", "mending_staff" })
            if (_s.Inventory.Count(id) == 0) _s.Inventory.Add(id, 1);
        BotCheck(_s.KnowsMagic, "carrying a staff shows the mana bar");
        // Each staff is held in the last hotbar slot, borrowed for the while.
        var kept = _s.Inventory.Slots[Inventory.HotbarSize - 1];
        void Hold(string id)
        {
            _s.Inventory.Slots[Inventory.HotbarSize - 1] = new ItemStack(id, 1);
            _s.Inventory.Selected = Inventory.HotbarSize - 1;
        }
        StandAtFightSpot();
        _s.Mana = _s.MaxMana;
        _botAim = Vector2.UnitX;
        yield return 0.2f;

        // Sparks, held down, until the slime is gone.
        Hold("spark_wand");
        var slime = MakeMonster(MonsterKind.Slime, _player.Pos + new Vector2(44, 0), forceChampion: false);
        _monsters.Add(slime);
        yield return 0.5f;
        float mana = _s.Mana;
        int casts = 0;
        for (float t = 0; t < 6 && !slime.Dead; t += 0.05f)
        {
            slime.Pos = _player.Pos + new Vector2(44, 0);
            if (!_player.Busy && _cast < 0 && _useCooldown <= 0 && _s.Mana >= _s.ManaCost(Spells.Spark))
            {
                Cast(_s.SelectedItem!);
                casts++;
            }
            yield return 0.05f;
        }
        BotCheck(slime.Dead, $"sparks beat a slime from {44} pixels away in {casts} casts");
        BotCheck(_s.Mana < mana, $"the sparks cost mana ({mana:0} -> {_s.Mana:0})");

        // One fireball, two gnomes.
        _monsters.Clear();
        _s.Mana = _s.MaxMana;
        Hold("fire_staff");
        var g1 = MakeMonster(MonsterKind.Gnome, _player.Pos + new Vector2(46, -7), forceChampion: false);
        var g2 = MakeMonster(MonsterKind.Gnome, _player.Pos + new Vector2(50, 8), forceChampion: false);
        g1.Hp = g2.Hp = 50;
        _monsters.Add(g1);
        _monsters.Add(g2);
        yield return 0.5f;
        g1.Pos = _player.Pos + new Vector2(46, -7);
        g2.Pos = _player.Pos + new Vector2(50, 8);
        Cast(_s.SelectedItem!);
        for (float t = 0; t < 1.2f && (g1.Hp == 50 || g2.Hp == 50); t += 0.05f)
        {
            g1.Pos = _player.Pos + new Vector2(46, -7);
            g2.Pos = _player.Pos + new Vector2(50, 8);
            yield return 0.05f;
        }
        BotCheck(g1.Hp < 50 && g2.Hp < 50, $"one fireball burst on both gnomes ({g1.Hp}, {g2.Hp})");

        // Frost slows.
        _monsters.Clear();
        Hold("frost_staff");
        var sk = MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(44, 0), forceChampion: false, type: SkeletonType.Club);
        sk.Hp = 50;
        _monsters.Add(sk);
        yield return 0.5f;
        sk.Pos = _player.Pos + new Vector2(44, 0);
        Cast(_s.SelectedItem!);
        for (float t = 0; t < 1f && sk.Chill <= 0; t += 0.05f)
        {
            sk.Pos = _player.Pos + new Vector2(44, 0);
            yield return 0.05f;
        }
        BotCheck(sk.Chill > 0 && sk.Hp < 50, "a frost shard chilled a skeleton");
        _monsters.Clear();

        // Mending.
        _s.Health = 50;
        Hold("mending_staff");
        Cast(_s.SelectedItem!);
        yield return 0.4f;
        BotCheck(_s.Health == 50 + Spells.MendHp, $"mending gave two hearts back ({_s.Health})");

        // Out of mana: refused, then it trickles back.
        _s.Mana = 0;
        Hold("fire_staff");
        _useCooldown = 0;
        Cast(_s.SelectedItem!);
        yield return 0.3f;
        BotCheck(_bolts.Count == 0 && _s.Mana > 0, $"an empty mana bar refused the fireball, and is filling again ({_s.Mana:0.0})");
        _botAim = null;
        _s.Inventory.Slots[Inventory.HotbarSize - 1] = kept;
        _s.Health = _s.MaxHealth;
        _s.Mana = _s.MaxMana;
        yield return 0.3f;
    }

    /// <summary>
    /// The harder skeletons: a shield takes the first blow and breaks, an archer's arrow finds the
    /// farmer from a distance, a brute glows red for two seconds and then lobs something at the
    /// farmer's feet, and with two skeletons about, the second goes round behind the farmer.
    /// </summary>
    IEnumerable<float> BotFoes()
    {
        _monsters.Clear();
        ClearHostile();
        _s.Clock.Minutes = 22 * 60;
        StandAtFightSpot();
        _s.Health = _s.MaxHealth;
        yield return 0.2f;
        Skeleton Foe(SkeletonType type, Vector2 off)
        {
            var m = (Skeleton)MakeMonster(MonsterKind.Skeleton, _player.Pos + off, forceChampion: false, type: type);
            m.ShowNow();
            _monsters.Add(m);
            return m;
        }

        // A shield takes the first blow and splits apart; the second gets through.
        var sh = Foe(SkeletonType.Shield, new Vector2(40, 0));
        int hp = sh.Hp;
        HitMonsters(2, sh.Center, 4, 60);
        BotCheck(!sh.Shielded && sh.Hp == hp, $"the shield took the first blow and broke ({sh.Hp}/{hp})");
        yield return 0.4f;
        HitMonsters(2, sh.Center, 4, 60);
        BotCheck(sh.Hp == hp - 2, $"the second blow got through ({sh.Hp}/{hp})");
        _monsters.Clear();

        // An archer keeps its distance and shoots.
        StandAtFightSpot();
        _s.Health = _s.MaxHealth;
        var archer = Foe(SkeletonType.Archer, new Vector2(80, 0));
        bool shot = false;
        for (float t = 0; t < 8 && _s.Health == _s.MaxHealth; t += 0.05f)
        {
            shot |= _flying.Any(f => f.Kind is Missile.Arrow or Missile.Bolt);
            yield return 0.05f;
        }
        BotCheck(shot && _s.Health < _s.MaxHealth, $"an archer shot the farmer from {Vector2.Distance(archer.Pos, _player.Pos):0} pixels (hearts {_s.Health}/{_s.MaxHealth})");
        _monsters.Clear();
        ClearHostile();

        // A brute glows red for two seconds, then lobs a bomb or a fire bottle at the farmer's feet.
        StandAtFightSpot();
        _s.Health = _s.MaxHealth;
        var brute = Foe(SkeletonType.Brute, new Vector2(90, 0));
        float warnAt = -1, thrownAt = -1, start = _botClock;
        Vector2 aimed = default, stood = default;
        while (_botClock - start < 10 && thrownAt < 0)
        {
            if (warnAt < 0)
            {
                brute.Pos = _player.Pos + new Vector2(90, 0); // held at a throwing distance until it starts
                if (brute.Warning) warnAt = _botClock;
            }
            if (_flying.FirstOrDefault(f => f.Kind is not (Missile.Arrow or Missile.Bolt)) is { } lob)
            {
                thrownAt = _botClock;
                aimed = lob.To;
                stood = _player.Pos;
            }
            yield return 0.05f;
        }
        float glowed = thrownAt - warnAt;
        BotCheck(warnAt >= 0 && thrownAt > 0 && MathF.Abs(glowed - Skeleton.WarnTime) < 0.1f, $"a brute glowed red for {glowed:0.00}s, then threw");
        BotCheck(Vector2.Distance(aimed, stood) < 3, "it threw at the farmer's feet");
        for (float t = 0; t < 3 && _s.Health == _s.MaxHealth; t += 0.05f) yield return 0.05f;
        BotCheck(_s.Health < _s.MaxHealth, $"standing still under it hurt (hearts {_s.Health}/{_s.MaxHealth}, fires {_fires.Count})");
        _monsters.Clear();
        ClearHostile();

        // Two at once: the nearer keeps the farmer busy in front, the other goes round behind.
        StandAtFightSpot();
        var front = Foe(SkeletonType.Club, new Vector2(30, 0));
        var other = Foe(SkeletonType.Club, new Vector2(46, 12));
        _front = null;
        bool round = false, roles = false;
        var stand = _player.Pos;
        for (float t = 0; t < 10 && !round; t += 0.05f)
        {
            _player.Dir = 3; // facing the first one, to the east
            _player.Pos = stand; // held where they stand: the blows mustn't knock them back past the one going round
            _s.Health = _s.MaxHealth;
            _spawnTimer = 99; // just these two: no night arrivals joining in
            _monsters.RemoveAll(m => m != front && m != other);
            // Whichever of the two got the job of going round (the first one may not have woken first).
            var flanker = front.Flank != Vector2.Zero ? front : other.Flank != Vector2.Zero ? other : null;
            var keeper = flanker == front ? other : front;
            roles = flanker != null && keeper.Flank == Vector2.Zero;
            round = roles && flanker!.Pos.X < _player.Pos.X - 4;
            yield return 0.05f;
        }
        _spawnTimer = 4;
        BotCheck(round && roles,
            $"with two skeletons about, one kept the farmer busy in front and the other went round behind ({other.Pos.X - _player.Pos.X:0} px)");
        _monsters.Clear();
        _s.Health = _s.MaxHealth;
        yield return 0.3f;
    }

    /// <summary>
    /// Down a crypt and back: in through its door, its monsters waiting in their lairs, the torch
    /// lighting itself, the great chest at the bottom, a guard waking, and out again to the night.
    /// </summary>
    IEnumerable<float> BotCrypt()
    {
        var crypt = FindDungeon(BuildingKind.Crypt);
        BotCheck(crypt != null, "found a crypt out in the valley");
        if (crypt == null) yield break;
        _s.Health = _s.MaxHealth;
        _player.PlaceAt(crypt.DoorFront.X, crypt.DoorFront.Y, 1);
        SnapCamera();
        yield return 0.2f;
        // Its music is made while the farmer is still outside, so it's there as soon as they go in.
        float made = 0;
        for (; made < 25 && _g.Audio.Works && !_g.Audio.DreadReady; made += 0.1f) yield return 0.1f;
        if (_g.Audio.Works) BotCheck(_g.Audio.DreadReady, $"a dark piece was made ready outside the crypt ({made:0.0} s)");
        _botMove = new Vector2(0, -1);
        for (float t = 0; t < 3 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        var w = _s.World;
        BotCheck(w.IsDungeon && w.Theme == Dungeons.CryptTheme, $"walked into {(crypt != null ? Dungeons.Name(crypt) : "")}");
        yield return 0.3f;
        BotCheck(_monsters.Count >= w.Lairs.Count / 2 && _monsters.All(m => m.Lurking), $"{_monsters.Count} monsters lie waiting in their lairs");
        foreach (var x in BotMusic(dark: true, within: 4)) yield return x;
        BotCheck(_player.TorchLit == (_s.Inventory.Torch != null || _s.SelectedItem?.Id == Inventory.TorchId), "the torch from the torch box lights itself down in the dark");
        _ruinNoise = 0;
        int noises = RuinNoisesHeard;
        yield return 0.2f;
        BotCheck(RuinNoisesHeard > noises, "something far off echoed through the crypt");
        _ruinScream = 0;
        int screams = RuinScreamsHeard;
        yield return 0.2f;
        BotCheck(RuinScreamsHeard > screams, "a scream rang out somewhere deep in the crypt");
        BotCheck(_g.Audio.Echo, "steps and blows ring round the crypt's stone halls");

        // A mimic: a chest with teeth. Opened, it bites (the whole screen), then drops down to fight.
        {
            var at = new[] { new Point(0, -1), new Point(1, 0), new Point(-1, 0), new Point(0, 1) }.Select(d => _player.Tile + d)
                .FirstOrDefault(p => w.CanStand(p.X, p.Y, 0) && w.IsClear(p.X, p.Y) && w.ObjectAt(p.X, p.Y).IsEmpty, _player.Tile + new Point(0, -1));
            w.ObjectAt(at.X, at.Y) = WorldObject.Placed(Dungeons.Mimic);
            _s.Health = _s.MaxHealth;
            int before = _s.Health;
            BotInteract(at);
            BotCheck(Ambushed && w.ObjectAt(at.X, at.Y).IsEmpty, "the chest was a mimic: its lid came up full of teeth");
            yield return MimicDone + 0.2f;
            BotCheck(_s.Health < before || _player.HurtFlash > 0, "it bit the farmer");
            var mimic = _monsters.OfType<Mimic>().FirstOrDefault();
            BotCheck(mimic != null && !Ambushed, "then it dropped to the floor as a monster");
            if (mimic != null)
            {
                int gold = _s.Gold;
                mimic.Hp = 1;
                HitMonsters(5, mimic.Center, 4, 0);
                HandleEvents();
                BotCheck(mimic.Dead && _s.Gold > gold, "beaten, it gave up its hoard");
            }
            _s.Health = _s.MaxHealth;
        }

        // Spiders: a small one skitters in and bites; a weaver rears up glowing red and spits a web that
        // holds the farmer fast for two seconds.
        {
            // An open stretch of floor beside the farmer, for them to come along.
            var side = new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) }
                .FirstOrDefault(d => Enumerable.Range(1, 4).All(k => w.CanStand(_player.Tile.X + d.X * k, _player.Tile.Y + d.Y * k, 0)
                    && w.IsClear(_player.Tile.X + d.X * k, _player.Tile.Y + d.Y * k)), new Point(1, 0));
            var dir = new Vector2(side.X, side.Y);
            _s.Health = _s.MaxHealth;
            int silk = _s.Inventory.Count("silk");
            var spider = (Spider)MakeMonster(MonsterKind.Spider, _player.Pos + dir * 40, forceChampion: false);
            spider.ShowNow();
            spider.Noticed = true;
            _monsters.Add(spider);
            int before = _s.Health;
            for (float t = 0; t < 4 && _s.Health >= before; t += 0.05f)
            {
                _player.HurtFlash = 0;
                yield return 0.05f;
            }
            BotCheck(_s.Health < before, "a spider skittered in and bit the farmer");
            spider.Hp = 1;
            HitMonsters(5, spider.Center, 6, 0);
            HandleEvents();
            BotCheck(spider.Dead && _s.Inventory.Count("silk") > silk, "beaten, it left a tuft of silk");

            _s.Health = _s.MaxHealth;
            var weaver = (Weaver)MakeMonster(MonsterKind.Weaver, _player.Pos + dir * 56, forceChampion: false);
            weaver.ShowNow();
            weaver.Noticed = true;
            weaver.DevCharge(0.85f);
            _monsters.Add(weaver);
            yield return 0.05f;
            BotCheck(weaver.Charging, "a weaver reared up, glowing red");
            bool spat = false;
            for (float t = 0; t < 1.5f && !spat; t += 0.05f)
            {
                spat = _flying.Any(f => f.Kind == Missile.Web);
                yield return 0.05f;
            }
            BotCheck(spat, "then spat a web");
            for (float t = 0; t < 2 && !Webbed; t += 0.02f)
            {
                _player.HurtFlash = 0;
                yield return 0.02f;
            }
            BotCheck(Webbed, "the web caught the farmer");
            var held = _player.Pos;
            _botMove = -dir;
            yield return 1.0f;
            BotCheck(Webbed && Vector2.Distance(held, _player.Pos) < 1, "stuck fast: the farmer can't move or do a thing");
            for (float t = 0; t < 2 && Webbed; t += 0.05f) yield return 0.05f;
            _botMove = null;
            BotCheck(!Webbed, "and broke free after two seconds");
            weaver.Hp = 1;
            HitMonsters(5, weaver.Center, 8, 0);
            HandleEvents();
            BotCheck(weaver.Dead && _s.Inventory.Count("spider_eye") > 0, "a beaten weaver left its eyes behind");
            BotCheck(_s.Counter("beast:spider") > 0 && _s.Counter("beast:weaver") > 0, "both went down in the journey book");
            _s.Health = _s.MaxHealth;
        }

        // The great chest, at the far end.
        Point? chest = null;
        for (int y = 0; y < w.Height && chest == null; y++)
            for (int x = 0; x < w.Width; x++)
                if (w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: Dungeons.TreasureChest, Variant: 2 }) { chest = new Point(x, y); break; }
        BotCheck(chest != null, "the crypt has a great chest");
        if (chest is { } c)
        {
            var (sx, sy) = new[] { (0, 1), (1, 1), (-1, 1), (0, 2) }.FirstOrDefault(d => w.CanStand(c.X + d.Item1, c.Y + d.Item2, 0) && w.IsClear(c.X + d.Item1, c.Y + d.Item2), (0, 1));
            _player.PlaceAt(c.X + sx, c.Y + sy, 1);
            BotInteract(c);
            yield return 0.3f;
            BotCheck(w.ObjectAt(c.X, c.Y).Variant == 3 && _s.Counter(Achievements.CryptChests) == 1, "opened the great chest");
            BotCheck(_mode == Mode.Backpack && _s.ChestAt(c.X, c.Y) is { } box && box.Any(st => st != null), "the chest has treasure in it");
            _backpack.Close(_s);
            _mode = Mode.Playing;
            yield return 0.4f;
            BotCheck(_monsters.Any(m => !m.Lurking), "its guards woke when the farmer came close");
        }

        // The golem in the great chamber: up off its mound, it slams or throws; toppled, it stays down.
        var golem = _monsters.OfType<Golem>().FirstOrDefault();
        BotCheck(golem != null, "a stone golem sleeps in the crypt's great chamber");
        if (golem != null)
        {
            bool attacked = false;
            bool early = false;
            for (float t = 0; t < 20 && !attacked; t += 0.05f)
            {
                _s.Health = _s.MaxHealth;
                attacked = _flying.Any(f => f.Kind is Missile.Quake or Missile.Boulder);
                early |= attacked && (_mode == Mode.BossIntro || golem.Showing);
                yield return 0.05f;
            }
            BotCheck(golem.Awake && attacked, $"{golem.Title} rose and attacked ({Vector2.Distance(golem.Pos, _player.Pos):0} px away)");
            BotCheck(_introduced.Contains(golem) && golem.Beats >= 2 && !early, $"it pounded the floor for show ({golem.Beats} beats), and fought only after the VS card and FIGHT!");
            BotCheck(!_monsters.OfType<King>().Any(), "no king in a crypt: kings sit only in castles");
            BotCheck(_bossBar > 0.5f, "its name and health bar showed across the top");
            int beaten = _s.Counter(Achievements.Golems), stone = _s.Inventory.Count("stone");
            golem.Hp = 1;
            HitMonsters(5, golem.Center, 4, 0);
            BotCheck(golem.Dead && _s.BossesBeaten.Contains(w.BuildingId) && _s.Counter(Achievements.Golems) == beaten + 1,
                $"toppled {golem.Title}, and it stays toppled");
            BotCheck(_s.Inventory.Count("stone") > stone, $"it left a heap of stone ({stone} -> {_s.Inventory.Count("stone")})");
            yield return 1.5f;
            _monsters.Clear();
            ClearHostile();
            SpawnLairs(w);
            BotCheck(!_monsters.OfType<Golem>().Any() && _monsters.Count > 0, "coming back, the other monsters are there again but the golem isn't");
            _s.Health = _s.MaxHealth;
        }

        // Back out the way in.
        var e = WorldGen.RoomEntry(w);
        _player.PlaceAt(e.X, e.Y, 0);
        _botMove = new Vector2(0, 1);
        for (float t = 0; t < 3 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        yield return 0.3f;
        BotCheck(!_s.World.IsInterior && _monsters.All(m => !m.Lurking), "came back out, leaving the crypt's monsters down there");
        _s.Health = _s.MaxHealth;
        foreach (var x in BotMusic(dark: false, within: 25)) yield return x;
    }

    /// <summary>Waits for the music that belongs where the farmer is: the ruins' own down there, the valley's outside.</summary>
    IEnumerable<float> BotMusic(bool dark, float within)
    {
        if (!_g.Audio.Works) yield break;
        bool Right() => _g.Audio.NowPlaying is { } song && song.Moods.HasFlag(Highmeadow.Audio.Music.Moods.Dungeon) == dark;
        float t = 0;
        for (; t < within && !Right(); t += 0.05f) yield return 0.05f;
        BotCheck(Right(), $"{(dark ? "the dark music of the ruins" : "the valley's own music")} came in after {t:0.0} s ({_g.Audio.NowPlaying?.Name ?? "silence"})");
    }

    /// <summary>Coming into a village or another kind of land, its name grows out of the ground, and the wind takes it away again.</summary>
    IEnumerable<float> BotPlaces()
    {
        var w = _s.Outdoors;
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        var village = w.Layout.Villages.FirstOrDefault(v => !v.Home && v.Houses.Count > 1);
        int wild = Enumerable.Range(w.MinX + 20, w.Width - w.MinX - 40).FirstOrDefault(x => w.Layout.BiomeAt(x) != Biome.Meadow && !w.Layout.Owns(x, w.Layout.RoadAt(x)) && !w.Layout.Villages.Any(v => Math.Abs(v.X - x) < 40));
        foreach (int at in new[] { village?.X ?? wild, wild })
        {
            for (float t = 0; t < 30 && (_levelUp.Busy || _shopNews.Busy || _heartToast.Busy); t += 0.1f) yield return 0.1f;   // (names wait for those)
            _player.PlaceAt(at, w.Layout.RoadAt(at), 1);
            SnapCamera();
            _monsters.Clear();
            string? name = CurrentPlace();
            for (float t = 0; t < 12 && !(_placeTitle.Busy && _placeTitle.Shown == name); t += 0.05f) yield return 0.05f;
            BotCheck(_placeTitle.Busy && _placeTitle.Shown == name, $"the name of {name} came up out of the ground ({SubtitleFor(name ?? "") ?? "no second line"}; {_mode}, up {_placeTitle.Shown ?? "nothing"}{(_placeTitle.Busy ? ", one waiting" : "")}{(_heartToast.Busy ? ", friends' banner" : "")}{(_levelUp.Busy ? ", new level" : "")}{(_shopNews.Busy ? ", shop news" : "")}{(_enterFade > 0 ? ", coming out" : "")}{(_bossBar > 0.05f ? ", boss" : "")})");
            yield return 2f;
            BotPicture("place_" + (at == wild ? "land" : "village"));
            yield return 0.15f;
            for (float t = 0; t < 5 && _placeTitle.Busy; t += 0.05f) yield return 0.05f;
            BotCheck(!_placeTitle.Busy, "and the wind took it away");
            yield return 6f;   // (a new name isn't shown within a few seconds of the last)
        }
    }

    /// <summary>The newer lands: a marsh, a maple wood or a blossom grove somewhere in the valley, each with its own trees.</summary>
    void BotLands()
    {
        var w = _s.Outdoors;
        var lands = Enumerable.Range(w.MinX, w.Width - w.MinX).Select(x => w.Layout.BiomeAt(x)).Where(b => b is Biome.Marsh or Biome.MapleWood or Biome.BlossomGrove).Distinct().ToList();
        int willows = 0, maples = 0, cherries = 0;
        foreach (var o in w.Objects)
        {
            if (o.Type == ObjType.Oak && o.Variant >= WorldGen.WillowVariant) willows++;
            else if (o.Type == ObjType.Oak && o.Variant >= WorldGen.MapleVariant) maples++;
            else if (o.Type == ObjType.Birch && o.Variant >= WorldGen.CherryVariant) cherries++;
        }
        BotCheck(lands.Count > 0 && willows + maples + cherries > 10,
            $"the valley has {string.Join(", ", lands)}, with {willows} willows, {maples} maples and {cherries} cherry trees");
    }

    /// <summary>
    /// The hollow king on his castle throne: he wakes as the farmer comes up the hall, makes his entrance,
    /// the fight music comes in, he braces blazing red and charges, and once beaten he stays beaten.
    /// </summary>
    IEnumerable<float> BotKing()
    {
        var castle = FindDungeon(BuildingKind.Castle);
        BotCheck(castle != null, "found a castle out in the valley");
        if (castle == null) yield break;
        _s.Health = _s.MaxHealth;
        _player.PlaceAt(castle.DoorFront.X, castle.DoorFront.Y, 1);
        SnapCamera();
        yield return 0.2f;
        _botMove = new Vector2(0, -1);
        for (float t = 0; t < 3 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        var w = _s.World;
        foreach (var x in BotMusic(dark: true, within: 20)) yield return x;
        var king = _monsters.OfType<King>().FirstOrDefault();
        BotCheck(king != null && king.Lurking, "a king sits slumped on the castle's throne");
        if (king == null) yield break;
        _monsters.RemoveAll(m => m is not (King or Golem));
        _player.PlaceAt((int)(king.Pos.X / 16), (int)(king.Pos.Y / 16) + 5, 1);
        SnapCamera();
        for (float t = 0; t < 3 && _mode != Mode.BossIntro; t += 0.05f) yield return 0.05f;
        BotCheck(_mode == Mode.BossIntro && king.Awake, $"{king.Title} rose, and his entrance began");
        foreach (var x in BotWatchShow(king)) yield return x;
        _s.Health = _s.MaxHealth;
        yield return 1f;
        BotCheck(_bossMusic > 0.5f && _bossBar > 0.5f, $"the fight music came in ({_bossMusic:0.00}) and his health bar showed");

        // The charge: still and red for three seconds, then straight at the farmer.
        king.BraceNow();
        yield return 0.3f;
        BotCheck(king.Bracing, "he stood blazing red, gathering himself to charge");
        var from = king.Pos;
        bool dashed = false;
        for (float t = 0; t < 4 && !dashed; t += 0.05f)
        {
            _s.Health = _s.MaxHealth;
            dashed = king.Dashing || king.Crashed;
            yield return 0.05f;
        }
        BotCheck(dashed, "then he charged");
        yield return 0.5f;
        BotCheck(Vector2.Distance(from, king.Pos) > 40 || king.Crashed, $"and covered ground fast ({Vector2.Distance(from, king.Pos):0} px)");
        _s.Health = _s.MaxHealth;

        int beaten = _s.Counter(Achievements.Kings), gold = _s.Gold;
        king.Hp = 1;
        HitMonsters(5, king.Center, 4, 0);
        BotCheck(king.Dead && _s.BossesBeaten.Contains(Monsters.KingKey(w.BuildingId)) && _s.Counter(Achievements.Kings) == beaten + 1,
            $"brought down {king.Title}");
        BotCheck(_s.Gold > gold, $"his hoard of gold ({gold} -> {_s.Gold})");
        yield return 2f;
        BotCheck(_bossMusic < 0.6f, "the fight music fades once he's down");
        _monsters.Clear();
        ClearHostile();
        SpawnLairs(w);
        BotCheck(!_monsters.OfType<King>().Any() && _monsters.OfType<Golem>().Any(), "coming back, the throne is empty but the golem still sleeps below");
        _monsters.Clear();

        var e = WorldGen.RoomEntry(w);
        _player.PlaceAt(e.X, e.Y, 0);
        _botMove = new Vector2(0, 1);
        for (float t = 0; t < 3 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        yield return 0.3f;
        BotCheck(!_s.World.IsInterior, "came back out of the castle");
        _s.Health = _s.MaxHealth;
    }

    /// <summary>
    /// Open, unlit grass for a night fight, as near the west end of the first valley as it can be:
    /// clear for a few tiles all round, with no castle or crypt on it and no lamp to keep monsters off.
    /// </summary>
    void StandAtFightSpot()
    {
        var p = FightSpot();
        _player.PlaceAt(p.X, p.Y, 3);
    }

    Point FightSpot()
    {
        var w = _s.Outdoors;
        bool Open(int x, int y)
        {
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -5; dx <= 5; dx++)
                {
                    int tx = x + dx, ty = y + dy;
                    if (!w.InBounds(tx, ty) || w.GroundAt(tx, ty) is not (Ground.Grass or Ground.Path) || !w.IsClear(tx, ty)
                        || w.BuildingAt(tx, ty) != null || w.LevelAt(tx, ty) != w.LevelAt(x, y)) return false;
                }
            var at = new Vector2(x * 16 + 8, y * 16 + 8);
            return !_safeLights.Any(l => Vector2.Distance(at, l.Pos) < l.Radius + 90);
        }
        for (int r = 0; r < 240; r++)
            foreach (int x in new[] { 60 + r, 60 - r })
                for (int y = 16; y < w.Height - 4; y++)
                    if (Open(x, y)) return new Point(x, y);
        return new Point(60, 16);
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
            for (int x = w.MinX; x < w.Width; x++)
                if (w.ObjectAt(x, y) is { Type: ObjType.Placed } o && o.Item == item) return new Point(x, y);
        return null;
    }

    Point? Nearest(ObjType type, Point from)
    {
        var w = _s.Outdoors;
        Point? best = null;
        int bestD = int.MaxValue;
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = w.MinX; x < w.Width; x++)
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
            for (int x = w.MinX; x < w.Width; x++)
            {
                if (w.GroundAt(x, y) != g || !w.CanStand(x, y - 1, w.LevelAt(x, y - 1))) continue;
                int d = Math.Abs(x - from.X) + Math.Abs(y - from.Y);
                if (d < bestD) (best, bestD) = (new Point(x, y), d);
            }
        return best;
    }
}
