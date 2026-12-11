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
    bool _wasWading;
    float _wadeRing, _wakeT;
    readonly Dictionary<object, Vector2> _wakeFrom = new();

    /// <summary>Splashes and rings made by the water this frame (for the bot to see).</summary>
    int _splashes;

    void UpdateWater(float dt)
    {
        var w = _s.World;
        bool frozen = _s.Clock.Season == Season.Winter;
        _player.WaterFrozen = frozen;
        if (w.IsInterior)
        {
            _wasWading = false;
            return;
        }

        var feet = _player.Pos;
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

    /// <summary>A jump that comes down in the shallows lands with a splash instead of a thump.</summary>
    bool SplashLanding()
    {
        var t = _player.Tile;
        var w = _s.World;
        if (w.IsInterior || _player.WaterFrozen || w.GroundAt(t.X, t.Y) != Ground.Water || w.HasBridge(t.X, t.Y)) return false;
        bool big = _player.HighLanding;
        Parts.Splash(_player.Pos, big ? 22 : 12);
        Ripples.Splash(_player.Pos, big ? 20 : 14);
        Sfx("splash", big ? 0.5f : 0.35f, 0.1f);
        _splashes++;
        _wasWading = true;
        return true;
    }

    /// <summary>Standing in water too deep to wade (a bridge was taken up underfoot): back to the nearest ground.</summary>
    void RescueFromDeepWater()
    {
        var w = _s.World;
        var t = _player.Tile;
        if (_player.InAir || _player.Hopping || _player.Sitting) return;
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
