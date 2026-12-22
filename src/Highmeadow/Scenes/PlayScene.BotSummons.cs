using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot calls up the bosses of the valley. A summoning item made at its station is the only one: a second
/// can't be made, it stays in the bag, and lifted up indoors it does nothing. Out in the open the ground glows,
/// the boss comes up and makes its entrance, stays out in broad daylight, and no other of its item can be made
/// while it's up. Then each of the fifteen in turn: its moves, beaten for its hoard and counted in the journey
/// book, and its item free to be made again.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotSummons()
    {
        if (_s.World.IsInterior)
        {
            ExitBuilding();
            foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        }
        // What the rest of the day expects is put back afterwards: the bag, the purse and the hour.
        var keptBag = _s.Inventory.Slots.Select(st => st?.Copy()).ToArray();
        int keptGold = _s.Gold, keptMinutes = _s.Clock.Minutes;
        _s.Clock.Minutes = 12 * 60;
        _monsters.Clear();
        ClearHostile();
        _rites.Clear();
        _s.SummonLocks.Clear();
        var near = new HashSet<Station> { Station.Hand, Station.Workbench, Station.Furnace, Station.Cauldron };

        // Made at its station: the only one in the world.
        var sd = Summons.All[0];
        var recipe = RecipeDb.All.First(r => r.Output == sd.Item);
        void Stock()
        {
            foreach (var n in recipe.Needs) _s.Inventory.Add(n.Item, n.Count);
        }
        Stock();
        _ev.Clear();
        BotCheck(_s.Craft(recipe, near, _ev) && _s.Inventory.Count(sd.Item) == 1 && _s.SummonLocks.ContainsKey(sd.Item),
            $"made a {sd.ItemName} at the {recipe.Station.ToString().ToLowerInvariant()}");
        HandleEvents();
        Stock();
        BotCheck(!_s.Craft(recipe, near, _ev) && _ev.Any(e => e.Kind == Fx.Fail && e.Text?.Contains("already have") == true),
            "a second can't be made while the first is about");
        _ev.Clear();
        var def = ItemDb.Get(sd.Item);
        BotCheck(def.Bound && !def.Sellable, "it stays in its farmer's bag: it can't be sold, dropped, put in a chest or thrown away");

        // Lifted up indoors: nothing.
        BotSelect(sd.Item);
        var crypt = FindDungeon(BuildingKind.Crypt);
        if (crypt != null)
        {
            _s.Enter(crypt);
            MonstersFollowWorld();
            UseSummon(def, true);
            BotCheck(_s.Inventory.Count(sd.Item) == 1 && _rites.Count == 0, "lifted up down in a crypt, nothing happens: it only works out in the valley");
            _s.GoOutside();
            _player.PlaceAt(crypt.DoorFront.X, crypt.DoorFront.Y + 2, 0);
            MonstersFollowWorld();
            SnapCamera();
            yield return 0.3f;
        }

        // Out in the open: the rite, then up it comes, and makes its entrance.
        _player.Dir = 0;
        _useCooldown = 0;
        UseSummon(def, true);
        BotCheck(_s.Inventory.Count(sd.Item) == 0 && _rites.Count == 1 && _s.SummonLocks.TryGetValue(sd.Item, out var rec) && rec.Up,
            "lifted up out in the valley: the ground glows and trembles where it will come");
        Monster? boss = null;
        for (float t = 0; t < 4 && boss == null; t += 0.05f)
        {
            boss = ValleyMonsters.FirstOrDefault(m => m.Kind == sd.Boss);
            yield return 0.05f;
        }
        BotCheck(boss is Titan, $"up came {sd.Name}, {sd.Epithet}");
        if (boss is not Titan first) yield break;
        for (float t = 0; t < 1 && _mode != Mode.BossIntro; t += 0.05f) yield return 0.05f;
        BotCheck(_mode == Mode.BossIntro, "it made its entrance, with its words and the VS card");
        foreach (var x in WaitForMode(Mode.Playing, 10)) yield return x;
        yield return 0.5f;
        BotCheck(_bossBar > 0.3f && AwakeBoss() == first, "its name and health bar showed across the top, out in the valley");
        BotCheck(!first.Leaving && first.Summoned, "it stays out in broad daylight");
        Stock();
        BotCheck(!_s.Craft(recipe, near, _ev) && _ev.Any(e => e.Kind == Fx.Fail && e.Text?.Contains("is out in the valley") == true),
            "no other can be made while it's up");
        _ev.Clear();

        // Each of the fifteen: its moves, beaten, its hoard, and its item free again. (Up already, the first is in every share.)
        foreach (var called in BotShare(Summons.All.Skip(1)).Prepend(sd))
        {
            _monsters.RemoveAll(m => m.Kind != called.Boss);
            ClearHostile();
            _webbed = 0;
            _s.Health = _s.MaxHealth;
            var titan = ValleyMonsters.OfType<Titan>().FirstOrDefault(m => m.Kind == called.Boss && !m.Dead);
            if (titan == null)
            {
                Summons.Raised(_s, called.Item);
                titan = (Titan)RaiseCalled(called, SummonSpot(_player.Pos) ?? _player.Pos + new Vector2(0, 64), null);
                _introduced.Add(titan);
                for (float t = 0; t < 2 && !titan.Awake; t += 0.05f) yield return 0.05f;
                yield return Titan.RiseTime + 0.1f;
            }
            var title = titan.Title;
            foreach (var move in Enum.GetValues<TitanMove>())
            {
                if (!titan.Has(move) || titan.Dead) continue;
                // Out in the valley a tree can stand in the way: a second go from somewhere else.
                bool seen = false;
                for (int attempt = 0; attempt < 2 && !seen; attempt++)
                {
                    _flying.Clear();
                    _fires.Clear();
                    _webbed = 0;
                    var from = titan.Pos;
                    // Its brood from before goes first, so the count shows the new ones.
                    if (move == TitanMove.Summon) foreach (var m in _monsters.Where(m => m != titan)) m.Leaving = true;
                    int brood = BroodOf(titan, titan.BroodKind);
                    titan.Minions = brood;
                    if (move is TitanMove.Pounce or TitanMove.Charge or TitanMove.Volley or TitanMove.Lob) PlaceClear(titan.Pos, attempt == 0 ? 6 : 5);
                    else if (move is TitanMove.Bite or TitanMove.Slam) PlaceClear(titan.Pos, 3);
                    titan.Force(move);
                    int hurt = _s.Health;
                    bool leapt = false, dashed = false;
                    for (float t = 0; t < 3.5f && !seen; t += 0.05f)
                    {
                        leapt |= titan.Leaping;
                        dashed |= titan.Dashing || titan.Crashed;
                        seen = move switch
                        {
                            TitanMove.Volley => _flying.Count(f => f.Kind is Missile.Bolt or Missile.Sting or Missile.Frost or Missile.Web) > 1,
                            TitanMove.Lob => _flying.Any(f => f.Kind is Missile.Venom or Missile.Boulder or Missile.Molotov or Missile.Slag) || _fires.Count > 0,
                            TitanMove.Summon => BroodOf(titan, titan.BroodKind) > brood,
                            TitanMove.Pounce => leapt && _flying.Any(f => f.Kind == Missile.Quake),
                            TitanMove.Charge => dashed,
                            TitanMove.Slam => _flying.Any(f => f.Kind == Missile.Quake),
                            TitanMove.Blink => Vector2.Distance(from, titan.Pos) > 16,
                            TitanMove.Bite => _s.Health < hurt || titan.Biting,
                            _ => true,
                        };
                        _s.Health = Math.Max(_s.Health, _s.MaxHealth / 2);
                        yield return 0.05f;
                    }
                    if (!seen) yield return 1f;
                }
                BotCheck(seen, $"{title}: {CalledMove(move, called)}");
                yield return 0.8f;
                _webbed = 0;
            }

            // Beaten: its hoard, the journey book, and its item free to be made again.
            string beast = "beast:" + called.Boss.ToString().ToLowerInvariant();
            int before = _s.Counter(beast), gold = _s.Gold;
            int stuff = _s.Inventory.Slots.Where(st => st != null).Sum(st => st!.Count);
            titan.Hp = 1;
            HitMonsters(5, titan.Center, 6, 0);
            int after = _s.Inventory.Slots.Where(st => st != null).Sum(st => st!.Count);
            BotCheck(titan.Dead && _s.Counter(beast) == before + 1 && (after > stuff || _s.Gold > gold),
                $"beat {title}: it left its hoard ({stuff} -> {after} things, {gold} -> {_s.Gold} gold) and the journey book counted it");
            BotCheck(!_s.SummonLocks.ContainsKey(called.Item), $"the {called.ItemName} can be made again");
            yield return 1.2f;
        }

        // The first item, made again now its boss is beaten (in a bag emptied of all the hoards).
        _ev.Clear();
        Array.Clear(_s.Inventory.Slots);
        Stock();
        BotCheck(_s.Craft(recipe, near, _ev) && _s.Inventory.Count(sd.Item) == 1, $"made a new {sd.ItemName}");
        HandleEvents();
        Array.Copy(keptBag, _s.Inventory.Slots, keptBag.Length);
        _s.Gold = keptGold;
        _s.Clock.Minutes = keptMinutes;
        _s.SummonLocks.Clear();
        _monsters.Clear();
        ClearHostile();
        _webbed = 0;
        _s.Health = _s.MaxHealth;
    }

    static string CalledMove(TitanMove move, SummonDef sd) => move switch
    {
        TitanMove.Volley => sd.Boss switch
        {
            MonsterKind.ScarecrowBaron => "flung a flock of crows",
            MonsterKind.HiveEmpress => "a fan of stingers",
            MonsterKind.StormRoc => "a fan of lightning",
            MonsterKind.Yeti => "a spray of ice shards",
            MonsterKind.ClockworkKnight => "a fan of brass darts",
            MonsterKind.MoonMoth => "a volley of moonbeams",
            MonsterKind.CrystalBasilisk => "a fan of crystal spines",
            MonsterKind.ShadowStag => "a volley of shadow bolts",
            _ => "a volley",
        },
        TitanMove.Lob => sd.Boss switch
        {
            MonsterKind.PumpkinKing => "flaming pumpkins lobbed",
            MonsterKind.ElderTreant => "logs hurled",
            MonsterKind.MoleTyrant or MonsterKind.Yeti => "rocks hurled",
            MonsterKind.MagmaSalamander => "molten rock lobbed",
            _ => "venom lobbed",
        },
        TitanMove.Summon => "called its brood",
        TitanMove.Pounce => "sprang, and the ground heaved where it landed",
        TitanMove.Charge => "charged",
        TitanMove.Slam => "smashed the ground",
        TitanMove.Blink => sd.Boss == MonsterKind.MoleTyrant ? "dug down and burst up somewhere else" : "vanished and came back somewhere else",
        TitanMove.Bite => "struck at the farmer up close",
        _ => move.ToString(),
    };
}
