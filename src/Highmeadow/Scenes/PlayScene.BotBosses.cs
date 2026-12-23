using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot meets the nine newer bosses of the great chambers, one after another, down in a crypt: each wakes as
/// the farmer comes near, fights with its own moves (each one tried in turn), shows its bar, and once beaten
/// stays beaten and leaves its hoard.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotBosses()
    {
        // Every ruin has one of the ten, and all ten turn up somewhere.
        var kinds = Enumerable.Range(1, 400).Select(Monsters.VaultBoss).Distinct().Count();
        BotCheck(kinds == Monsters.VaultBosses.Length, $"all {kinds} bosses guard ruins somewhere, a different one in different ruins");
        var crypt = FindDungeon(BuildingKind.Crypt);
        if (crypt == null) yield break;
        _s.Enter(crypt);
        MonstersFollowWorld();
        var w = _s.World;
        bool introChecked = false, plainChecked = false;
        foreach (var kind in BotShare(Monsters.VaultBosses.Where(k => k != MonsterKind.Golem)))   // (the golem's met in the crypt already)
        {
            _monsters.Clear();
            ClearHostile();
            _webbed = 0;
            _devVaultBoss = kind;
            _s.BossesBeaten.Remove(w.BuildingId);
            SpawnLairs(w);
            var boss = _monsters.FirstOrDefault(m => m.Kind == kind);
            var called = Monsters.Name(kind);
            BotCheck(boss != null && boss.Lurking, $"{("aeiou".Contains(called[0]) ? "an" : "a")} {called} lies asleep in the great chamber");
            if (boss == null) continue;
            _monsters.RemoveAll(m => m != boss);
            // The first makes its whole entrance; the second does its show with the VS card switched off; the rest get straight to it.
            bool plain = introChecked && !plainChecked;
            if (plain) _g.Settings.BossIntros = false;
            else if (introChecked) _introduced.Add(boss);
            _s.Health = _s.MaxHealth;
            _player.PlaceAt((int)(boss.Pos.X / 16), (int)(boss.Pos.Y / 16) + 4, 1);
            SnapCamera();
            for (float t = 0; t < 3 && !((IBoss)boss).Awake; t += 0.05f) yield return 0.05f;
            var title = ((IBoss)boss).Title;
            BotCheck(((IBoss)boss).Awake, $"{title}, {((IBoss)boss).Epithet}, woke as the farmer came near");
            if (!introChecked)
            {
                introChecked = true;
                BotCheck(_mode == Mode.BossIntro, "it made its entrance");
                foreach (var x in BotWatchShow(boss)) yield return x;
            }
            if (plain)
            {
                plainChecked = true;
                foreach (var x in BotWatchShow(boss)) yield return x;
                _g.Settings.BossIntros = true;
            }
            yield return 0.5f;
            BotCheck(_bossBar > 0.3f, "its name and health bar showed across the top");

            if (boss is Golem iron)
            {
                // The iron golem: slag thrown or the floor slammed, then its forge fury: three slams and a rain of molten iron.
                bool attacked = false;
                for (float t = 0; t < 8 && !attacked; t += 0.05f)
                {
                    _s.Health = _s.MaxHealth;
                    attacked = _flying.Any(f => f.Kind is Missile.Quake or Missile.Slag);
                    yield return 0.05f;
                }
                BotCheck(attacked, $"{title} slammed the floor or hurled molten slag");
                iron.FuryNow();
                int rain = 0;
                bool glowed = iron.Furious;
                for (float t = 0; t < 4 && rain < 5; t += 0.05f)
                {
                    _s.Health = _s.MaxHealth;
                    rain = Math.Max(rain, _flying.Count(f => f.Kind == Missile.Slag));
                    yield return 0.05f;
                }
                BotCheck(glowed && rain >= 5, $"its forge fury: it blazed red-hot, then rained molten iron ({rain} gobs)");
                yield return 1.2f;
                BotCheck(_fires.Count > 0 && _fires.All(f => f.FarmerOnly), "the iron burned where it fell (and doesn't burn the golem)");
            }
            else if (boss is Titan titan)
            {
                foreach (var move in Enum.GetValues<TitanMove>())
                {
                    if (!titan.Has(move) || move == TitanMove.Bite) continue;
                    _flying.Clear();
                    _fires.Clear();
                    _webbed = 0;
                    var from = titan.Pos;
                    int flyingBefore = 0, brood = BroodOf(titan, titan.BroodKind);
                    titan.Minions = brood;
                    if (move == TitanMove.Summon) foreach (var m in _monsters.Where(m => m != titan)) m.Leaving = true;
                    // Stand off a little for the moves that need room.
                    if (move is TitanMove.Pounce or TitanMove.Charge or TitanMove.Volley or TitanMove.Lob)
                        PlaceClear(titan.Pos, 6);
                    titan.Force(move);
                    bool seen = false, leapt = false, dashed = false;
                    for (float t = 0; t < 3.5f && !seen; t += 0.05f)
                    {
                        _s.Health = _s.MaxHealth;
                        leapt |= titan.Leaping;
                        dashed |= titan.Dashing || titan.Crashed;
                        seen = move switch
                        {
                            TitanMove.Volley => _flying.Count(f => f.Kind is Missile.Web or Missile.Frost or Missile.Bolt) > flyingBefore + 1,
                            TitanMove.Lob => _flying.Any(f => f.Kind is Missile.Venom or Missile.Boulder or Missile.Molotov) || _fires.Count > 0,
                            TitanMove.Summon => BroodOf(titan, titan.BroodKind) > brood,
                            TitanMove.Pounce => leapt && _flying.Any(f => f.Kind == Missile.Quake),
                            TitanMove.Charge => dashed,
                            TitanMove.Slam => _flying.Any(f => f.Kind == Missile.Quake),
                            TitanMove.Blink => Vector2.Distance(from, titan.Pos) > 16,
                            _ => true,
                        };
                        yield return 0.05f;
                    }
                    BotCheck(seen, $"{title}: {Describe(move, titan.Kind)}");
                    yield return 1f;
                    _webbed = 0;
                }
            }

            // Beaten, it stays beaten and leaves its hoard.
            int before = _s.Counter("beast:" + kind.ToString().ToLowerInvariant()), gold = _s.Gold;
            int stuff = _s.Inventory.Slots.Where(st => st != null).Sum(st => st!.Count);
            boss.Hp = 1;
            HitMonsters(5, boss.Center, 4, 0);
            BotCheck(boss.Dead && _s.BossesBeaten.Contains(w.BuildingId) && _s.Counter("beast:" + kind.ToString().ToLowerInvariant()) == before + 1,
                $"beat {title}, and the journey book counted it");
            int after = _s.Inventory.Slots.Where(st => st != null).Sum(st => st!.Count);
            BotCheck(after > stuff || _s.Gold > gold, $"it left its hoard ({stuff} -> {after} things, {gold} -> {_s.Gold} gold)");
            yield return 1.2f;
            _monsters.Clear();
            ClearHostile();
            SpawnLairs(w);
            BotCheck(!_monsters.Any(m => m.Kind == kind), "coming back, the great chamber is empty: it stays beaten");
            _s.Health = _s.MaxHealth;
        }
        _devVaultBoss = null;
        _webbed = 0;
        _monsters.Clear();
        ClearHostile();
        _s.GoOutside();
        _player.PlaceAt(crypt.DoorFront.X, crypt.DoorFront.Y, 0);
        MonstersFollowWorld();
        SnapCamera();
        yield return 0.3f;
        BotCheck(!_s.World.IsInterior, "came back out of the crypt");
    }

    static string Describe(TitanMove move, MonsterKind kind) => move switch
    {
        TitanMove.Volley => kind switch { MonsterKind.FrostWidow => "a fan of ice shards", MonsterKind.BroodQueen => "a fan of webs", _ => "a volley of violet bolts" },
        TitanMove.Lob => kind switch { MonsterKind.VenomMother => "globs of venom", MonsterKind.BoneColossus => "a skull hurled", _ => "fire lobbed down" },
        TitanMove.Summon => "called its brood out of the dark",
        TitanMove.Pounce => "sprang, and the floor heaved where it landed",
        TitanMove.Charge => "charged with its head down",
        TitanMove.Slam => "smashed the floor",
        TitanMove.Blink => "vanished and came back somewhere else",
        _ => move.ToString(),
    };

    /// <summary>Puts the farmer on clear floor some tiles from a spot, with a clear line between.</summary>
    void PlaceClear(Vector2 from, int tiles)
    {
        var w = _s.World;
        int fx = (int)(from.X / 16), fy = (int)(from.Y / 16);
        foreach (var (dx, dy) in new[] { (tiles, 0), (-tiles, 0), (0, tiles - 2), (0, -(tiles - 2)), (tiles - 2, 2), (-(tiles - 2), 2) })
            if (w.CanStand(fx + dx, fy + dy, 0) && w.IsClear(fx + dx, fy + dy)
                && Physics.ClearShot(w, from.X, from.Y, (fx + dx) * 16 + 8, (fy + dy) * 16 + 10, lobbed: false))
            {
                _player.PlaceAt(fx + dx, fy + dy, 1);
                return;
            }
    }
}
