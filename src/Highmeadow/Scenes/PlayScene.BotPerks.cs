using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>The bot's checks of the big level-up tree's fighting perks, out in the field.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotPerks()
    {
        _monsters.Clear();
        ClearHostile();
        _s.Clock.Minutes = 22 * 60;
        StandAtFightSpot();
        _s.Health = _s.MaxHealth;
        var had = _s.Perks.ToList();
        void Give(params string[] ids)
        {
            foreach (var id in ids) _s.Perks.Add(id);
        }
        void Restore()
        {
            _s.Perks.Clear();
            foreach (var id in had) _s.Perks.Add(id);
        }
        yield return 0.2f;

        // The Slayer path: a brute takes three quarters more from the sword.
        Give("giant_slayer", "hunter", "brute_bane", "golem_bane", "titan_slayer");
        var brute = (Skeleton)MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(40, 0), forceChampion: false, type: SkeletonType.Brute);
        brute.ShowNow();
        _monsters.Add(brute);
        int hp = brute.Hp;
        HitMonsters(4, brute.Center, 4, 0, sword: true);
        BotCheck(hp - brute.Hp == 7, $"Titan Slayer: a 4 sword blow took {hp - brute.Hp} from a brute");
        _monsters.Clear();
        Restore();

        // The Warrior path: shields sometimes split and let the same blow through.
        Give("shield_splitter", "second_breath", "shield_breaker", "battle_spirit", "unstoppable");
        int through = 0;
        for (int i = 0; i < 12; i++)
        {
            var sh = (Skeleton)MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(40, 0), forceChampion: false, type: SkeletonType.Shield);
            sh.ShowNow();
            _monsters.Add(sh);
            int before = sh.Hp;
            HitMonsters(2, sh.Center, 4, 0, sword: true);
            if (sh.Hp < before) through++;
            _monsters.Clear();
        }
        BotCheck(through > 0 && through < 12, $"Unstoppable: {through} of 12 shields split and let the blow through");

        // ...and beating a monster puts a little health back.
        _s.Health = _s.MaxHealth - 20;
        var slime = MakeMonster(MonsterKind.Slime, _player.Pos + new Vector2(30, 0), forceChampion: false);
        Defeated(slime);
        BotCheck(_s.Health == _s.MaxHealth - 15, $"Battle Spirit: a win healed {_s.Health - (_s.MaxHealth - 20)} health");
        Restore();
        yield return 0.3f;

        // The Evasion path: some blows miss altogether.
        Give("nimble", "quick_feet", "sidestep", "slippery", "shadow_step");
        int dodged = 0;
        for (int i = 0; i < 40; i++)
        {
            _s.Health = _s.MaxHealth;
            HurtFrom(_player.Pos + new Vector2(10, 0), 1, knock: 0, shake: 0);
            if (_s.Health == _s.MaxHealth) dodged++;
        }
        BotCheck(dodged > 0 && dodged < 40, $"Shadow Step: dodged {dodged} of 40 blows");
        Restore();
        _s.Health = _s.MaxHealth;
        yield return 0.6f;

        // The Wards path: flames burn less.
        HurtFrom(_player.Pos + new Vector2(10, 0), 20, knock: 0, shake: 0, burnt: true, ward: Boost.FireWard);
        int bare = _s.MaxHealth - _s.Health;
        _s.Health = _s.MaxHealth;
        Give("fireproof", "arrow_ward", "ember_skin");
        HurtFrom(_player.Pos + new Vector2(10, 0), 20, knock: 0, shake: 0, burnt: true, ward: Boost.FireWard);
        int warded = _s.MaxHealth - _s.Health;
        BotCheck(warded < bare, $"Ember Skin: fire took {warded} instead of {bare}");
        Restore();
        _s.Health = _s.MaxHealth;
        yield return 0.6f;

        // The Speed and Rolling paths take hold at once.
        Give("fleet_foot", "light_step", "long_stride", "tumbler", "acrobat");
        yield return 0.1f;
        float speed = 1.15f * 1.05f;
        BotCheck(MathF.Abs(_player.SpeedBoost - speed) < 0.01f && MathF.Abs(_player.RollRestScale - 0.8f) < 0.01f,
            $"Long Stride and Acrobat: speed x{_player.SpeedBoost:0.00}, roll rest x{_player.RollRestScale:0.00}");
        Restore();
        yield return 0.1f;

        // The tree itself: every branch's page opens, and a perk on a far branch can be learned.
        OpenTree(fromPause: false);
        yield return 0.2f;
        int points = _s.SkillPoints;
        _s.SkillPoints = points + 1;
        var far = Skills.At(Array.IndexOf(Skills.Branches, "Explorer"), 1, 0)!;
        BotCheck(_s.Learn(far.Id) && _s.Bonus(Boost.NightSight) > 0, $"learned {far.Name} on the {Skills.Branches[far.Branch]} branch");
        _s.Perks.Remove(far.Id);
        _s.SkillPoints = points;
        _mode = Mode.Playing;
        _s.Health = _s.MaxHealth;
        yield return 0.2f;
    }
}
