using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot beats bosses to see how they fall: the king, as the greatest fight there is, with the whole show and the
/// storybook's last page; a crypt's boss as no more than a good fight, over the running game; a great one that's
/// skipped through; one of two, while the other fights on; one left lying in the middle of it; and one with the
/// shows switched off.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotVictories()
    {
        _noFalls = false;
        bool was = Settings.Current.BossVictories;
        Settings.Current.BossVictories = true;
        static string Beast(MonsterKind kind) => "beast:" + kind.ToString().ToLowerInvariant();
        void Away()
        {
            _s.GoOutside();
            MonstersFollowWorld();   // (so that the ruin is filled anew the next time)
        }
        void LastBlow(Monster m)
        {
            _s.Health = _s.MaxHealth;
            m.Hp = 1;
            HitMonsters(5, m.Center, 4, 0);
        }

        // The king, for the first time: nothing's left out.
        DevKing("king");
        yield return 0.4f;
        if (_monsters.OfType<King>().FirstOrDefault() is not { } king) { BotCheck(false, "found a king to beat"); yield break; }
        int minutes = _s.Clock.Minutes, gold = _s.Gold;
        LastBlow(king);
        var f = _fall;
        BotCheck(f != null && _mode == Mode.BossFall && king.Held && f.Show.Of is { Size: Victories.Legend, Holds: true, Speaks: true },
            $"{king.Title}'s last blow: the world stood still for a fight for the songs, and he has something left to say");
        if (f == null) yield break;
        BotCheck(f.Loot.Count > 0 && _s.Gold > gold, $"what he left is the farmer's already, but it's kept for the end ({f.Loot.Count} things to tell)");
        int health = _s.Health;
        float ink = 0, near = 1, t = 0;
        for (; !f.Gone && t < 8; t += 0.05f)
        {
            HurtFrom(king.Pos, 9);
            (ink, near) = (Math.Max(ink, WorldShader.Ink.Amount), Math.Max(near, f.Show.Zoom));
            if (t is > 2 and < 2.05f) BotPicture("fall-cracks");
            yield return 0.05f;
        }
        float took = f.Show.T;
        BotCheck(ink > 0.9f && near > 1.5f, $"the world was drawn in ink, and the camera went close ({near:0.0} times)");
        BotCheck(f.Gone && king.Gone && _shreds.Count > 15 && took is > 3.3f and < 3.8f, $"the light broke out of him, and after {took:0.0} seconds he burst into {_shreds.Count} pieces");
        BotCheck(_s.Health == health, "nothing could hurt the farmer meanwhile");
        yield return 1.9f;
        BotPicture("fall-victory");
        for (t = 0; _fall == f && f.PageT < 0 && t < 10; t += 0.05f) yield return 0.05f;
        BotCheck(_fall == f && f.PageT >= 0 && f.Leaving >= 1, $"VICTORY made way for the storybook ({f.Show.T - f.Show.BurstAt:0.0} seconds after the burst)");
        yield return VsCard.Crowned + 0.4f;
        BotPicture("fall-book");
        BotCheck(f.Loot.Count > 0, "and still what he left is kept back");
        for (t = 0; _fall != null && t < 10; t += 0.05f) yield return 0.05f;
        BotCheck(_fall == null && _mode == Mode.Playing && WorldShader.Ink.Amount == 0 && f.Loot.Count == 0, "the book shut, the game goes on, and what he left was told");
        BotCheck(_s.Clock.Minutes == minutes, "the day had waited for it");

        // A boss of the crypts that isn't the hardest, and not the first of its kind: over the running game.
        var good = Monsters.VaultBosses.First(k => Victories.Rank(k) == Victories.Good);
        _s.Counters[Beast(good)] = 3;
        Away();
        DevBoss("boss:" + good);
        yield return 0.4f;
        var boss = _monsters.First(m => m.Kind == good);
        LastBlow(boss);
        f = _fall;
        BotCheck(f != null && _mode == Mode.Playing && f.Show.Of is { Size: Victories.Good, Holds: false }, $"{((IBoss)boss).Title}, the fourth of its kind, fell without holding up the game");
        if (f == null) yield break;
        for (t = 0; !f.Gone && t < 4; t += 0.05f) yield return 0.05f;
        BotCheck(f.Gone && boss.Gone && f.Show.T < 1.3f && f.Loot.All(e => e.Kind == Fx.LevelUp), $"it burst after {f.Show.T:0.0} seconds, and its hoard was handed over at once");
        var at = _player.Pos;
        _botMove = new Vector2(0, 1);
        for (t = 0; _fall != null && t < 9; t += 0.05f)
        {
            if (t >= 1f) _botMove = null;
            if (t is > 2 and < 2.05f) BotPicture("fall-ribbon");
            yield return 0.05f;
        }
        _botMove = null;
        BotCheck(Vector2.Distance(at, _player.Pos) > 8, $"the farmer walked on under the ribbon ({Vector2.Distance(at, _player.Pos):0} px)");
        BotCheck(_fall == null && WorldShader.Ink.Amount == 0 && f.Show.T < 7, $"the ribbon went up again, {f.Show.T:0.0} seconds after the last blow");

        // A great one, for somebody in a hurry.
        var great = Monsters.VaultBosses.First(k => Victories.Rank(k) == Victories.Great);
        _s.Counters.Remove(Beast(great));
        Away();
        DevBoss("boss:" + great);
        yield return 0.4f;
        LastBlow(_monsters.First(m => m.Kind == great));
        f = _fall;
        BotCheck(f != null && _mode == Mode.BossFall && f.Show.Of is { Size: Victories.Great, Holds: true, Speaks: false }, $"{f?.Show.Of.Title}, the first of its kind: the game stood still");
        for (t = 0; _fall is { } on && t < 20; t += 0.05f)
        {
            SkipOn(on);
            yield return 0.05f;
        }
        BotCheck(_fall == null && _mode == Mode.Playing && f!.Gone && f.Loot.Count == 0 && t < 6, $"a key goes on from one moment to the next: over in about {t:0.0} seconds instead of 11, and nothing it left was lost");

        // One of two: the other one doesn't wait.
        Away();
        DevKing("twobosses");
        yield return 0.4f;
        king = _monsters.OfType<King>().First();
        var golem = _monsters.OfType<Golem>().First(g => g.Awake);
        king.Hp = 1;
        king.Hit(5, _player.Pos, 60);
        Defeated(king);
        f = _fall;
        BotCheck(f != null && _mode == Mode.Playing && !f.Show.Of.Holds, "with a second boss awake, the first one's fall held nothing up");
        for (t = 0; f is { Gone: false } && t < 4; t += 0.05f) yield return 0.05f;
        yield return 0.6f;
        BotCheck(!golem.Dead && golem.Awake && AwakeBoss() == golem && _bossBar > 0.3f, $"{golem.Title} was still up, and so was its name");
        for (t = 0; _fall != null && t < 9; t += 0.05f)
        {
            _s.Health = _s.MaxHealth;
            yield return 0.05f;
        }
        _spared = 0;
        _s.Health = _s.MaxHealth;
        _player.HurtFlash = 0;
        for (t = 0; _s.Health == _s.MaxHealth && t < 2; t += 0.05f)
        {
            HurtFrom(golem.Pos, 9);
            yield return 0.05f;
        }
        BotCheck(_s.Health < _s.MaxHealth, "and could hurt the farmer again");

        // Gone out in the middle of it: that ends it, and nothing's lost.
        gold = _s.Gold;
        LastBlow(golem);
        f = _fall;
        yield return 0.3f;
        bool early = f is { Gone: false };
        Away();
        SnapCamera();
        yield return 0.2f;
        BotCheck(early && f!.Gone && _fall == null && f.Loot.Count == 0 && _mode == Mode.Playing && WorldShader.Ink.Amount == 0, $"left in the middle of {golem.Title}'s fall: it was over, and what it left came along");

        // Switched off, a boss just falls, as it used to.
        Settings.Current.BossVictories = false;
        var crypt = FindDungeon(BuildingKind.Crypt)!;
        DevBoss("boss:" + good);
        yield return 0.4f;
        boss = _monsters.First(m => m.Kind == good);
        LastBlow(boss);
        BotCheck(boss.Dead && _fall == null && _mode == Mode.Playing, "with the shows switched off, it just fell");
        yield return 0.5f;

        Settings.Current.BossVictories = was;
        _noFalls = true;
        _devVaultBoss = null;
        ClearHostile();
        Away();
        _player.PlaceAt(crypt.DoorFront.X, crypt.DoorFront.Y + 1, 0);
        SnapCamera();
        _s.Health = _s.MaxHealth;
        yield return 0.3f;
    }
}
