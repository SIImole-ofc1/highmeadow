using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot gets levels to see the show and what it does to the ground: a plain one, two right after each other, one that
/// makes way for a page and one that waits for a boss; and goes over the tree with the keys.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotGrowth()
    {
        _monsters.Clear();
        ClearHostile();
        _s.Clock.Minutes = 10 * 60;
        StandAtFightSpot();
        _levelUp.Cut();
        _s.ShopLevel = _s.ShopGoal = 1000;   // (the shops that grow with it have a part of their own: "ranks")
        yield return 0.2f;
        void Grow()
        {
            var t = TileAt(_player.Pos);
            _s.GainXp(Skills.XpToNext(_s.Level) - _s.Xp, t.X, t.Y, _ev);
        }

        // Up to a level like any other.
        while (_s.Level % 5 != 1) Grow();
        yield return 0.1f;
        _levelUp.Cut();
        _rings.Clear();
        int level = _s.Level, points = _s.SkillPoints;
        Grow();
        for (float t = 0; !_levelUp.Shown && t < 5; t += 0.05f) yield return 0.05f;
        BotCheck(_levelUp.Shown && _levelUp.Level == level + 1, $"the slice of wood came down with a {_levelUp.Level} on it");
        BotCheck(_s.SkillPoints == points + 1, "a point to spend came with it");
        BotCheck(_rings.Count == 1 && _rings[0].Plants.Length > 8, $"{(_rings.Count > 0 ? _rings[0].Plants.Length : 0)} plants sprang up round the farmer");
        yield return 1.6f;
        BotPicture("levelup");
        yield return 0.15f;

        // They come along when the farmer walks on.
        var from = _player.Pos;
        _botMove = new Vector2(1, 0);
        yield return 0.9f;
        BotPicture("levelup-walking");
        yield return 0.15f;
        _botMove = null;
        float walked = Vector2.Distance(from, _player.Pos);
        Vector2 Middle(FlowerRing r) => r.Now.Aggregate(Vector2.Zero, (sum, n) => sum + n.Foot) / r.Now.Length;
        BotCheck(_rings.Count == 1 && walked > 40 && Vector2.Distance(Middle(_rings[0]), _player.Pos) < 24, $"walked {walked:0} px, and the flowers came along ({(_rings.Count > 0 ? Vector2.Distance(Middle(_rings[0]), _player.Pos) : -1):0} px behind, {(_rings.Count > 0 ? _rings[0].Trail.Count : 0)} small ones on the way)");
        yield return 0.8f;
        BotCheck(_rings.Count == 1 && Vector2.Distance(Middle(_rings[0]), _player.Pos) < 4, "and they stand round the farmer again");
        BotPicture("levelup-there");
        yield return 0.15f;

        // Another one, while it still hangs there: it takes another spin.
        Grow();
        float waited = 0;
        for (; _levelUp.Level != level + 2 && waited < 5; waited += 0.05f) yield return 0.05f;
        yield return 1.2f;
        BotCheck(_levelUp.Shown && _levelUp.Level == level + 2, "a second level right after it: the slice spun again, and showed that one");
        BotPicture("levelup-again");

        // K, as its tag says: the show makes way for the tree.
        foreach (var x in BotPress(Keys.K)) yield return x;
        yield return 0.9f;
        BotCheck(_mode == Mode.Skills && !_levelUp.Shown, "K opened the tree, and the show made way for it");

        // About on the tree: up is up.
        _tree.Show(0, 0, 0);
        foreach (var x in BotPress(Keys.Up)) yield return x;
        BotCheck(_tree.Chosen == (0, 0, 1), $"up the bough to its second step ({_tree.Chosen})");
        foreach (var k in new[] { Keys.Down, Keys.Down }) foreach (var x in BotPress(k)) yield return x;
        BotCheck(_tree.Chosen == (0, 0, 0), "down again, and no further than its first");
        foreach (var x in BotPress(Keys.Left)) yield return x;
        BotCheck(_tree.Chosen == (Skills.Branches.Length - 1, Skills.Paths - 1, 0), "off the left side to the last branch");
        for (int i = 0; i <= Skills.Paths; i++) foreach (var x in BotPress(Keys.Right)) yield return x;
        BotCheck(_tree.Chosen == (1, 0, 0) || _tree.Chosen == (0, Skills.Paths, 0), $"and to the right, over all of the first one, to the second ({_tree.Chosen})");

        // Learning: only what's ready, and only for a point.
        if (Skills.All.FirstOrDefault(_s.CanLearn) is { } perk)
        {
            _tree.Show(perk.Branch, perk.Path, perk.Tier);
            points = _s.SkillPoints;
            foreach (var x in BotPress(Keys.E)) yield return x;
            BotCheck(_s.Has(perk.Id) && _s.SkillPoints == points - 1, $"E learned {perk.Name}, for one point");
            yield return 0.5f;
            BotPicture("learned");
            foreach (var x in BotPress(Keys.E)) yield return x;
            BotCheck(_s.SkillPoints == points - 1, "and it isn't paid for twice");
            if (Skills.All.FirstOrDefault(p => p.Tier > 1 && !_s.Has(p.Id) && !_s.Has(Skills.Before(p)!.Id)) is { } far)
            {
                _tree.Show(far.Branch, far.Path, far.Tier);
                foreach (var x in BotPress(Keys.E)) yield return x;
                BotCheck(!_s.Has(far.Id) && _s.SkillPoints == points - 1, $"{far.Name} has to wait for the steps below it");
            }
        }
        else BotCheck(false, "something to learn on the tree");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.3f;
        BotCheck(_mode == Mode.Playing, "Esc left the tree");
        _g.Input.Script = null;

        // With a boss about, it waits.
        DevKing("king");
        yield return 0.4f;
        _levelUp.Cut();
        level = _s.Level;
        Grow();
        for (float t = 0; t < 1.6f; t += 0.1f) { _s.Health = _s.MaxHealth; yield return 0.1f; }
        BotCheck(AwakeBoss() != null && _levelUp.Busy && !_levelUp.Shown, "a level while a boss is up waits for its moment");
        _monsters.Clear();
        ClearHostile();
        for (float t = 0; !_levelUp.Shown && t < 4; t += 0.05f) yield return 0.05f;
        BotCheck(_levelUp.Shown && _levelUp.Level == level + 1, "and comes once there's peace");
        _levelUp.Cut();
        _s.GoOutside();
        MonstersFollowWorld();
        yield return 0.3f;
    }
}
