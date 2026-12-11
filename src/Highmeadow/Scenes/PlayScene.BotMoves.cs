using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>The bot's checks of the farmer's magic moves (double jump, super swing) and of monsters shrieking.</summary>
public sealed partial class PlayScene
{
    /// <summary>A tree near the cabin with open ground either side of it, east to west.</summary>
    Point? TreeToJump()
    {
        var w = _s.Outdoors;
        var home = w.Layout.CabinDoorFront;
        bool open(int x, int y, int level) => w.InBounds(x, y) && w.IsClear(x, y) && !w.IsSolid(x, y) && w.LevelAt(x, y) == level
            && w.GroundAt(x, y) is Ground.Grass or Ground.Path;
        for (int r = 2; r < 90; r++)
            for (int dy = -r; dy <= r; dy++)
                foreach (int dx in new[] { -r, r })
                {
                    int x = home.X + dx, y = home.Y + dy;
                    if (!w.InBounds(x, y) || w.ObjectAt(x, y).Type is not (ObjType.Pine or ObjType.Birch or ObjType.Oak)) continue;
                    int level = w.LevelAt(x, y);
                    if (open(x - 1, y, level) && open(x - 2, y, level) && open(x + 1, y, level) && open(x + 2, y, level)
                        && !w.IsSolid(x - 1, y - 1) && !w.IsSolid(x + 1, y - 1)) return new Point(x, y);
                }
        return null;
    }

    IEnumerable<float> BotMoves()
    {
        _monsters.Clear();
        ClearHostile();
        var w = _s.Outdoors;

        // A tree stops a plain jump, but a double jump sails over it.
        var tree = TreeToJump();
        BotCheck(tree != null, "found a tree to jump over");
        if (tree is { } t)
        {
            _player.PlaceAt(t.X - 1, t.Y, 3);
            SnapCamera();
            yield return 0.2f;
            foreach (var x in BotJump(new Vector2(1, 0), 0.6f)) yield return x;
            BotCheck(_player.Tile.X < t.X, $"a single jump didn't clear the {w.ObjectAt(t.X, t.Y).Type.ToString().ToLower()}");
            _player.PlaceAt(t.X - 1, t.Y, 3);
            yield return 0.2f;
            _botMove = new Vector2(1, 0);
            _botJump = true;
            yield return 0.12f;
            _botJump = true;           // the second press, in the air
            float top = 0;
            for (float s = 0; s < 1.5f && (s < 0.2f || _player.InAir); s += 0.03f)
            {
                top = MathF.Max(top, _player.Z);
                yield return 0.03f;
            }
            _botMove = null;
            BotCheck(_player.Tile.X > t.X && !_player.InAir, $"a double jump cleared the tree (rose {top:0} px, landed at {_player.Tile.X - t.X} tiles past it)");
        }

        // The super swing: a ring of fire round the farmer hits everything near, then rests for thirty seconds.
        _s.Clock.Minutes = 22 * 60;
        StandAtFightSpot();
        SnapCamera();
        _s.Health = _s.MaxHealth;
        yield return 0.2f;
        var ring = new List<Monster>();
        foreach (var off in new[] { new Vector2(30, 0), new Vector2(-26, 10), new Vector2(4, -26) })
        {
            var m = MakeMonster(MonsterKind.Slime, _player.Pos + off, forceChampion: false);
            m.ShowNow();
            _monsters.Add(m);
            ring.Add(m);
        }
        var hp = ring.Select(m => m.Hp).ToList();
        _spinWait = 0;
        _botSpin = true;
        yield return 0.05f;
        BotCheck(Spinning, "F started the super swing");
        for (float s = 0; s < 1 && Spinning; s += 0.05f) yield return 0.05f;
        int burnt = ring.Where((m, i) => m.Hp < hp[i]).Count();
        BotCheck(burnt == ring.Count, $"the ring of fire hit {burnt} of {ring.Count} slimes round the farmer (for {SpinDamage()})");
        BotCheck(_spinWait > SpinCooldown - 2 && _hud.SpinCharge < 0.1f, $"then it rests ({_spinWait:0} s to go)");
        _botSpin = true;
        yield return 0.05f;
        BotCheck(!Spinning, "and can't be used again straight away");
        _spinWait = 0;
        _monsters.Clear();
        yield return 0.3f;

        // A monster coming into sight sometimes shrieks (made certain here).
        _screamChance = 1;
        _screamWait = 0;
        int screams = _screams;
        var bones = (Skeleton)MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(90, 0), forceChampion: false, type: SkeletonType.Club);
        bones.ShowNow();
        _monsters.Add(bones);
        for (float s = 0; s < 1 && _screams == screams; s += 0.05f) yield return 0.05f;
        BotCheck(_screams == screams + 1 && bones.Noticed, "a skeleton shrieked when it caught sight of the farmer");
        _screamChance = 0.4f;
        _monsters.Clear();
        _s.Health = _s.MaxHealth;
        yield return 0.2f;
    }
}
