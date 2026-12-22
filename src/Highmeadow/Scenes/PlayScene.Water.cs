using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The farmer and the water: wading into the shallows with a splash, rings spreading round the
/// legs, a big splash landing a jump in the water, and rings behind paddling ducks and anything
/// else wading through. A farmer left standing in deep water (a bridge taken up underfoot) is
/// helped back to the bank.
/// </summary>
public partial class PlayScene
{
    Ripples Ripples => _view.Ripples;
    Puddles _puddles => _view.Puddles;
    readonly Footprints _prints = new();
    float _puddleStep;
    bool _wasWading, _wasSwimming;
    float _paddle, _swimTime;
    int _stroke = 1;
    float _wadeRing, _wakeT;
    readonly Dictionary<object, Vector2> _wakeFrom = new();

    /// <summary>Splashes and rings made by the water this frame (for the bot to see).</summary>
    int _splashes;

    void UpdateWater(float dt)
    {
        var w = _s.World;
        bool frozen = _s.Clock.Season == Season.Winter;
        _player.WaterFrozen = frozen;
        _prints.Update(dt);
        PuddleSteps(dt);
        // Through a puddle: a splash at each step.
        _puddleStep -= dt;
        if (_player.Moving && !_player.InAir && !_player.Wading && !_player.Swimming && _puddleStep <= 0 && _puddles.In(w, _player.Pos))
        {
            _puddleStep = 0.24f;
            Parts.Splash(_player.Pos, 4);
            _puddles.Step(_player.Pos);
            Sfx("splash", 0.06f, 0.3f);
        }
        if (w.IsInterior)
        {
            _wasWading = false;
            return;
        }

        var feet = _player.Pos;
        if (_player.Swimming)
        {
            if (!_wasSwimming)
            {
                // Out of one's depth: the water closes round the shoulders.
                Ripples.Splash(feet, 14);
                Sfx("splash", 0.25f, 0.12f);
                _s.Bump("swims");
            }
            _wadeRing -= dt;
            _paddle -= dt;
            if (_wadeRing <= 0)
            {
                Ripples.Add(feet + new Vector2(0, -2), _player.Moving ? 14 : 10, _player.Moving ? 1.0f : 1.6f, _player.Moving ? 0.95f : 0.5f);
                _wadeRing = _player.Moving ? 0.3f : 1.2f;
            }
            if (_player.Moving && _paddle <= 0)
            {
                // Each stroke throws up a little spray and leaves a ring behind.
                _paddle = 0.31f;
                _stroke = -_stroke;
                var hand = feet + new Vector2(_stroke * 8, -4);
                Parts.Splash(hand, 3);
                Ripples.Add(hand, 6, 0.7f, 0.6f);
                if (_stroke > 0) Sfx("splash", 0.07f, 0.25f);
            }
            _swimTime += dt;
            if (_swimTime >= 10)
            {
                _swimTime -= 10;
                _s.Bump("swim_seconds", 10);
            }
        }
        _wasSwimming = _player.Swimming;
        if (_player.Wading)
        {
            if (!_wasWading)
            {
                // In with a splash.
                Parts.Splash(feet, 9);
                Ripples.Splash(feet, 12);
                Sfx("splash", 0.22f, 0.12f);
                _splashes++;
            }
            _wadeRing -= dt;
            if (_wadeRing <= 0)
            {
                Ripples.Add(feet + new Vector2(0, 1), _player.Moving ? 11 : 8, _player.Moving ? 0.9f : 1.4f, _player.Moving ? 0.9f : 0.55f);
                _wadeRing = _player.Moving ? 0.28f : 1.1f;
            }
        }
        else if (_wasWading && !_player.InAir && !_player.Hopping)
        {
            // Out onto the bank, dripping.
            Parts.Splash(feet, 3);
        }
        _wasWading = _player.Wading;
        if (_player.OnWater)
        {
            // The Mire-Walker Boots: rings spread from each footstep on the water, with a glint of the spell.
            _wadeRing -= dt;
            if (_wadeRing <= 0)
            {
                Ripples.Add(feet + new Vector2(0, 1), _player.Moving ? 10 : 7, _player.Moving ? 0.8f : 1.6f, _player.Moving ? 0.8f : 0.45f);
                _wadeRing = _player.Moving ? 0.22f : 0.9f;
                if (_player.Moving) Parts.Sparkle(feet + new Vector2(Random.Shared.Next(-4, 5), -1), new Color(127, 224, 192));
            }
        }

        RescueFromDeepWater();
        if (frozen) return;

        // Wakes behind ducks and anything else in the water.
        _wakeT -= dt;
        if (_wakeT > 0) return;
        _wakeT = 0.4f;
        var seen = new Dictionary<object, Vector2>();
        foreach (var c in _wild.All)
            if (c.Kind == CritterKind.Duck && !c.Dead) Wake(c, c.Pos, 7);
        foreach (var m in _monsters) Wake(m, m.Pos, 9);
        _wakeFrom.Clear();
        foreach (var (k, v) in seen) _wakeFrom[k] = v;

        void Wake(object who, Vector2 at, float size)
        {
            int tx = (int)MathF.Floor(at.X / World.Tile), ty = (int)MathF.Floor(at.Y / World.Tile);
            if (w.GroundAt(tx, ty) != Ground.Water || w.HasBridge(tx, ty)) return;
            seen[who] = at;
            bool moved = _wakeFrom.TryGetValue(who, out var was) && Vector2.DistanceSquared(was, at) > 4;
            if (moved) Ripples.Add(at, size, 1.0f, 0.75f);
            else if (Random.Shared.NextDouble() < 0.2) Ripples.Add(at, size * 0.7f, 1.4f, 0.45f);
        }
    }

    float _pattering;

    /// <summary>Rings in the puddles under everybody else who walks through them: neighbours, friends, animals, monsters.</summary>
    void PuddleSteps(float dt)
    {
        _pattering -= dt;
        if (_pattering > 0 || _s.World.IsInterior || _puddles.Wetness < 0.2f) return;
        _pattering = 0.26f;
        foreach (var a in _actors)
        {
            if (a == _player || WorldRenderer.FeetOf(a) is not { } p) continue;
            bool moved = _treadFrom.TryGetValue(a, out var was) && Vector2.DistanceSquared(was, p) is > 3 and < 900;
            _treadFrom[a] = p;
            if (!moved || !_puddles.In(_s.World, p)) continue;
            _puddles.Step(p, 0.8f);
            Parts.Splash(p, 2);
        }
        if (_treadFrom.Count > 200) _treadFrom.Clear();
    }

    readonly Dictionary<IActor, Vector2> _treadFrom = new();

    /// <summary>A jump that comes down in the shallows lands with a splash instead of a thump.</summary>
    bool SplashLanding()
    {
        var t = _player.Tile;
        var w = _s.World;
        if (w.IsInterior || _player.WaterFrozen || w.GroundAt(t.X, t.Y) != Ground.Water || w.HasBridge(t.X, t.Y))
        {
            // Both feet into a puddle!
            if (_puddles.In(w, _player.Pos))
            {
                Parts.Splash(_player.Pos, _player.HighLanding ? 20 : 12);
                _puddles.Step(_player.Pos, 1.6f);
                Sfx("splash", 0.2f, 0.25f);
            }
            return false;
        }
        if (_player.WaterWalk)
        {
            // Down onto the water as onto a floor: one wide ring and a glimmer.
            Ripples.Add(_player.Pos, 18, 1.3f, 0.85f);
            Parts.Sparkle(_player.Pos, new Color(127, 224, 192), 4);
            Sfx("splash", 0.15f, 0.2f);
            return true;
        }
        bool deep = w.IsDeep(t.X, t.Y);
        bool big = _player.HighLanding || deep;
        // Into deep water from a jump: a proper splash, a column of spray and rings spreading wide.
        Parts.Splash(_player.Pos, _player.HighLanding && deep ? 34 : big ? 24 : 12);
        Ripples.Splash(_player.Pos, big ? 22 : 14);
        if (deep)
        {
            Ripples.Add(_player.Pos, 30, 1.6f, 0.8f);
            Parts.Spray(_player.Pos, _player.HighLanding ? 40 : 26, _player.HighLanding ? 1.3f : 1);
            _s.Bump("dives");
        }
        Sfx("splash", deep ? 0.7f : big ? 0.5f : 0.35f, 0.1f);
        _splashes++;
        _wasWading = true;
        return true;
    }

    /// <summary>Standing in water too deep to wade (a bridge was taken up underfoot): back to the nearest ground.</summary>
    void RescueFromDeepWater()
    {
        var w = _s.World;
        var t = _player.Tile;
        if (_player.InAir || _player.Hopping || _player.Sitting || !_player.WaterFrozen) return;
        if (w.GroundAt(t.X, t.Y) != Ground.Water || w.Walkable(t.X, t.Y)) return;
        for (int r = 1; r <= 6; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = t.X + dx, y = t.Y + dy;
                    if (!w.CanStand(x, y, w.LevelAt(x, y)) || !w.IsClear(x, y) && w.ObjectAt(x, y).Type != ObjType.Placed) continue;
                    Parts.Splash(_player.Pos, 14);
                    Ripples.Splash(_player.Pos, 16);
                    Sfx("splash", 0.4f, 0.1f);
                    _player.PlaceAt(x, y, _player.Dir);
                    return;
                }
    }
}
