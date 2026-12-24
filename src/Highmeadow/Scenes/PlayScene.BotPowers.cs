using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>The bot learns the superpowers: none to begin with, the first with a spark on their page, and then what each of the twelve does.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotPowers()
    {
        _monsters.Clear();
        ClearHostile();
        (_s.Level, _s.Xp) = (1, 0);
        _s.PowersKnown.Clear();
        Array.Clear(_s.PowerSlots);
        foreach (var k in _s.Counters.Keys.Where(k => k.StartsWith("beast:")).ToList()) _s.Counters.Remove(k);
        _s.Clock.Minutes = 22 * 60;
        StandAtFightSpot();
        SnapCamera();
        yield return 0.4f;

        // Nobody begins with one, and the ground is as high as anybody jumps from.
        foreach (var x in BotPress(Keys.F)) yield return x;
        BotCheck(!Spinning && _shows.Count == 0 && _s.Sparks == 0 && _hud.PowerKeys.All(p => p == null), "a new farmer has no superpower, and F does nothing");
        _botJump = true;
        yield return 0.12f;
        _botJump = true;
        yield return 0.05f;
        BotCheck(_player.InAir && !_player.Soaring, "nor can they jump again in the air");
        yield return 0.8f;

        // The first spark, and the page.
        _s.Level = 2;
        BotCheck(_s.Sparks == 1, "the second level brings a spark");
        foreach (var x in BotPress(Keys.P)) yield return x;
        yield return 0.6f;
        BotCheck(_mode == Mode.Skills && _onPowers, "P opened the page of superpowers");
        BotPicture("page");
        _powersPage.Show(Power.Fire);
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_s.Knows(Power.Fire) && _s.PowerSlots[0] == Power.Fire && _s.Sparks == 0, "learned the Fire Whirl for it, and it's on F");
        foreach (var x in BotPress(Keys.D)) yield return x;
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_powersPage.Chosen == Power.Frost && !_s.Knows(Power.Frost), "a second one wants a second spark");
        foreach (var x in BotPress(Keys.K)) yield return x;
        BotCheck(_mode == Mode.Skills && !_onPowers, "K turned over to the level-up tree");
        foreach (var x in BotPress(Keys.P)) yield return x;
        BotCheck(_mode == Mode.Skills && _onPowers, "and P back again");
        yield return 0.3f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        BotCheck(_mode == Mode.Playing, "Esc closed it");
        yield return 0.2f;

        // The whirl, with a minute's rest after it.
        var ring = BotRing();
        yield return 0.1f;
        var hp = ring.Select(m => m.Hp).ToList();
        foreach (var x in BotPress(Keys.F)) yield return x;
        BotCheck(Spinning, "F started the Fire Whirl");
        yield return 0.8f;
        BotCheck(ring.Where((m, i) => m.Hp < hp[i]).Count() == ring.Count, $"it burnt all {ring.Count} round the farmer (for {SpinDamage()})");
        BotCheck(_powerWait[0] is > 58 and <= 60, $"then it rests for a minute ({_powerWait[0]:0} s to go)");
        foreach (var x in BotPress(Keys.F)) yield return x;
        BotCheck(!Spinning, "and can't be used again straight away");

        // Bettered: quicker four times, stronger twice, and never more than there are sparks.
        _s.Level = 80;
        while (_s.Quicken(Power.Fire)) { }
        while (_s.Strengthen(Power.Fire)) { }
        BotCheck(_s.RestOf(Power.Fire) == 20 && _s.Strength(Power.Fire) == 2, "with sparks it comes back after 20 seconds, and hits harder");
        foreach (var d in Powers.All) _s.LearnPower(d.Kind);
        BotCheck(_s.PowersKnown.Count == 12 && _s.PowerSlots.All(p => p != null), "all twelve learned, and four of them on the keys");
        foreach (var x in BotPress(Keys.P)) yield return x;
        yield return 0.5f;
        _powersPage.Show(Power.Heal);
        foreach (var x in BotPress(Keys.D2)) yield return x;
        BotCheck(_s.PowerSlots[1] == Power.Heal && !_s.PowerSlots.Contains(Power.Frost), "2 put the Healing Light on R instead of Winter's Breath");
        BotPicture("page all");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.2f;
        _s.Health = 1;
        _monsters.Clear();
        foreach (var x in BotPress(Keys.R)) yield return x;
        BotCheck(_s.Health > _s.MaxHealth / 3, $"R: the light gave back hearts ({_s.Health} of {_s.MaxHealth})");
        yield return 0.5f;
        BotPicture("heal");

        // The others, one after another.
        foreach (var def in Powers.All)
        {
            if (def.Kind is Power.Fire or Power.Heal) continue;
            _s.Health = _s.MaxHealth;
            _player.HurtFlash = 0;
            foreach (var x in BotPower(def.Kind)) yield return x;
        }
        _monsters.Clear();
        _shows.Clear();
        _stoneT = 0;
        _s.Health = _s.MaxHealth;
    }

    /// <summary>Four that can take a good deal, close round the farmer.</summary>
    List<Monster> BotRing()
    {
        StandAtFightSpot();
        SnapCamera();
        _monsters.Clear();
        var ring = new List<Monster>();
        foreach (var off in new[] { new Vector2(34, 2), new Vector2(-32, 8), new Vector2(4, -30), new Vector2(-6, 30) })
        {
            var m = MakeMonster(MonsterKind.Skeleton, _player.Pos + off, forceChampion: false, type: SkeletonType.Club);
            m.Hp = 500;
            m.ShowNow();
            _monsters.Add(m);
            ring.Add(m);
        }
        return ring;
    }

    IEnumerable<float> BotPower(Power p)
    {
        string name = Powers.Def(p).Name;
        var ring = Powers.Def(p).Outside ? new List<Monster>() : BotRing();
        if (ring.Count == 0) _monsters.Clear();
        yield return 0.05f;
        var hp = ring.Select(m => m.Hp).ToList();
        var stood = ring.Select(m => m.Pos).ToList();
        int Hurt() => ring.Where((m, i) => m.Hp < hp[i]).Count();
        float Gone() => ring.Select((m, i) => Vector2.Distance(m.Pos, stood[i])).Max();
        var from = _player.Pos;
        if (p == Power.Rain || p == Power.Wind)
        {
            // Nine beds, dry or ripe.
            _s.Clock.Minutes = 11 * 60;
            var w = _s.World;
            int n = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = _player.Tile.X + dx, y = _player.Tile.Y + dy;
                    if (n >= 9 || dx == 0 && dy == 0 || !w.InBounds(x, y) || !w.IsClear(x, y)) continue;
                    w.SetGround(x, y, Ground.Tilled);
                    w.Watered[w.Idx(x, y)] = false;
                    w.Crops[w.Idx(x, y)] = p == Power.Wind ? Crop.Ripe(CropDb.Get("radish")) : new Crop("radish");
                    n++;
                }
            int had = _s.Inventory.Count("radish");
            _botPower = p;
            yield return 0.7f;
            BotPicture(name);
            int wet = 0, ripe = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int x = _player.Tile.X + dx, y = _player.Tile.Y + dy;
                    if (w.CropAt(x, y) is { } c && c.IsMature) ripe++;
                    else if (w.CropAt(x, y) != null && w.Watered[w.Idx(x, y)]) wet++;
                }
            if (p == Power.Rain) BotCheck(n > 0 && wet >= n, $"{name}: watered {wet} of {n} beds");
            else BotCheck(n > 0 && ripe == 0 && _s.Inventory.Count("radish") >= had + n, $"{name}: picked all {n} radishes ({_s.Inventory.Count("radish") - had} in the bag)");
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -3; dx <= 3; dx++)
                    if (w.InBounds(_player.Tile.X + dx, _player.Tile.Y + dy)) w.Crops[w.Idx(_player.Tile.X + dx, _player.Tile.Y + dy)] = null;
            _s.Clock.Minutes = 22 * 60;
            yield return 0.4f;
            yield break;
        }
        if (p == Power.Dash) _botMove = new Vector2(1, 0);
        _botPower = p;
        yield return p == Power.Dash ? 0.1f : 0.35f;
        _botMove = null;
        BotPicture(name);
        yield return 0.25f;
        switch (p)
        {
            case Power.Frost:
                BotCheck(ring.All(m => m.Frozen > 2) && Gone() < 4 && Hurt() == 4 && _s.Health == _s.MaxHealth, $"{name}: all four stand frozen ({ring[0].Frozen:0.0} s left)");
                break;
            case Power.Bolt:
                BotCheck(Hurt() == 4, $"{name}: went through {Hurt()} of 4 (for {PowerDamage(p)})");
                break;
            case Power.Quake:
                BotCheck(Hurt() == 4 && ring.All(m => m.Dazed > 0) && Gone() > 12, $"{name}: threw them back {Gone():0} px and left them dazed ({ring[0].Dazed:0.0} s)");
                break;
            case Power.Dash:
                BotCheck(_player.Pos.X > from.X + 40 && Hurt() >= 1 && _dash == null, $"{name}: {_player.Pos.X - from.X:0} px on, right through {Hurt()} of them");
                break;
            case Power.Stone:
            {
                _player.HurtFlash = 0;
                HurtFrom(_player.Pos + new Vector2(5, 0), 10);
                BotCheck(_s.Health == _s.MaxHealth && _stoneT > 3, $"{name}: a blow did nothing ({_stoneT:0.0} s left)");
                _stoneT = 0.05f;
                yield return 0.2f;
                _player.HurtFlash = 0;
                HurtFrom(_player.Pos + new Vector2(5, 0), 2);
                BotCheck(_s.Health < _s.MaxHealth, "and it wears off");
                break;
            }
            case Power.Blades:
                yield return 1.2f;
                BotCheck(Hurt() >= 3, $"{name}: cut {Hurt()} of 4 (for {PowerDamage(p)} each time)");
                _shows.Clear();
                break;
            case Power.Stars:
                yield return 0.9f;
                BotCheck(Hurt() == 4, $"{name}: a star on {Hurt()} of 4 (for {PowerDamage(p)})");
                break;
            case Power.Hush:
                BotCheck(ring.All(m => m.Slowed > 4), $"{name}: all four go slowly ({ring[0].Slowed:0.0} s left)");
                break;
        }
        _monsters.Clear();
        yield return 0.5f;
    }
}
