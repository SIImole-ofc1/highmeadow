using Highmeadow.Core;
using Highmeadow.Play;

namespace Highmeadow.Scenes;

/// <summary>
/// A test run between two games (--summontest on both): the friend makes a summoning item (the host's records
/// mark it as theirs, and the host can't make one meanwhile), lifts it up out in the valley, sees the boss come up
/// in the host's game and over here with its bar and no stopping entrance, beats it, gets the hoard, and sees the
/// item freed. Each game prints what it saw.
/// </summary>
public sealed partial class PlayScene
{
    float _sumTestT, _sumTestEnd = -1;
    int _sumTestStep, _sumTestFails, _sumTestGold;
    string _sumTestSeen = "free";

    void SumTestCheck(bool ok, string what)
    {
        Console.WriteLine($"summontest: {(IsHosting ? "host " : "guest")} {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) _sumTestFails++;
    }

    void DevSummonTest(float dt)
    {
        if (!_g.Dev.SummonTest || _net == null) return;
        if (_sumTestEnd >= 0 && (_sumTestEnd += dt) > 2)
        {
            _g.Exit();
            return;
        }
        var sd = Summons.All[0];
        if (IsHosting) HostSummonTest(sd);
        else GuestSummonTest(dt, sd);
    }

    void SumTestDone()
    {
        Console.WriteLine($"summontest: {(IsHosting ? "host " : "guest")} done, problems {_sumTestFails}");
        _sumTestEnd = 0;
        _sumTestStep = 99;
    }

    /// <summary>The host follows the record of the item as it changes.</summary>
    void HostSummonTest(SummonDef sd)
    {
        string now = _s.SummonLocks.TryGetValue(sd.Item, out var r) ? $"{r.WhoName}{(r.Up ? " up" : "")}" : "free";
        if (now == _sumTestSeen) return;
        string was = _sumTestSeen;
        _sumTestSeen = now;
        Console.WriteLine($"summontest: host  the {sd.ItemName}: {now}");
        if (r is { Up: false, Who.Length: > 0 })
        {
            // A friend has it: none can be made here meanwhile.
            var recipe = RecipeDb.All.First(x => x.Output == sd.Item);
            foreach (var n in recipe.Needs) _s.Inventory.Add(n.Item, n.Count);
            var ev = new List<GameEvent>();
            bool made = _s.Craft(recipe, new HashSet<Station>(Enum.GetValues<Station>()), ev);
            SumTestCheck(!made && ev.Any(e => e.Text?.Contains(r.WhoName) == true), $"can't make one while {r.WhoName} has it: \"{ev.LastOrDefault().Text}\"");
        }
        if (r is { Up: true })
            SumTestCheck(ValleyMonsters.Any(m => m.Kind == sd.Boss) || _rites.Any(x => x.Def == sd), $"{sd.Name} is coming up in the host's game");
        if (now == "free" && was.EndsWith(" up"))
        {
            SumTestCheck(!ValleyMonsters.Any(m => m.Kind == sd.Boss && !m.Dead), $"{sd.Name} is beaten in the host's game, and the {sd.ItemName} is free");
            SumTestDone();
        }
    }

    /// <summary>The friend makes it, lifts it up, and beats its boss.</summary>
    void GuestSummonTest(float dt, SummonDef sd)
    {
        if (_mode is not (Mode.Playing or Mode.BossIntro)) return;
        _sumTestT += dt;
        var boss = _monsters.FirstOrDefault(m => m.Kind == sd.Boss && m.NetId != 0);
        void Next()
        {
            _sumTestStep++;
            _sumTestT = 0;
        }
        switch (_sumTestStep)
        {
            case 0:
                if (_sumTestT < 4) return;
                var recipe = RecipeDb.All.First(x => x.Output == sd.Item);
                foreach (var n in recipe.Needs) _s.Inventory.Add(n.Item, n.Count);
                SumTestCheck(_s.Craft(recipe, new HashSet<Station>(Enum.GetValues<Station>()), _ev), $"made a {sd.ItemName}");
                HandleEvents();
                Next();
                break;
            case 1:
                if (_sumTestT < 2) return;
                SumTestCheck(_s.SummonLocks.TryGetValue(sd.Item, out var mine) && mine.Who == GuestMe && !mine.Up, "the host's records say it's mine");
                BotSelect(sd.Item);
                _player.Dir = 0;
                _useCooldown = 0;
                UseSummon(ItemDb.Get(sd.Item), true);
                SumTestCheck(_s.Inventory.Count(sd.Item) == 0 && _rites.Count == 1, "lifted it up out in the valley, and the ground glowed");
                Next();
                break;
            case 2:
                if (boss is Titan copy)
                {
                    SumTestCheck(true, $"{copy.Title} came up, sent over from the host's game ({copy.MaxHp} health)");
                    Next();
                }
                else if (_sumTestT > 10)
                {
                    SumTestCheck(false, "the boss came up over here");
                    SumTestDone();
                }
                break;
            case 3:
                if (_sumTestT < 3) return;
                SumTestCheck(AwakeBoss() == boss && _bossBar > 0.3f && _mode == Mode.Playing, "its bar showed, and the game didn't stop for an entrance");
                SumTestCheck(_s.SummonLocks.TryGetValue(sd.Item, out var up) && up.Up, "the host's records say it's up");
                _sumTestGold = _s.Gold;
                Next();
                break;
            case 4:
                _s.Health = _s.MaxHealth;
                if (boss is { Dead: false })
                {
                    if (_sumTestT > 0.25f)
                    {
                        _sumTestT = 0;
                        HitMonsters(30, boss.Center, 40, 0);
                    }
                    if (_sumTestT > 30) SumTestDone();
                    return;
                }
                SumTestCheck(true, "beat it");
                Next();
                break;
            case 5:
                if (!_s.SummonLocks.ContainsKey(sd.Item))
                {
                    SumTestCheck(_s.Gold > _sumTestGold, $"the last blow was ours, so the hoard came here ({_sumTestGold} -> {_s.Gold} gold); the {sd.ItemName} is free again");
                    SumTestDone();
                }
                else if (_sumTestT > 6)
                {
                    SumTestCheck(false, "the item was freed");
                    SumTestDone();
                }
                break;
        }
    }
}
