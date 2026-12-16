using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The super swing (F, or pressing the right stick): the farmer whirls round in a vortex of fire,
/// dust, the sword flashing out of it, and every monster it reaches takes a heavy blow. It can be used once every
/// thirty seconds; the button beside the hotbar fills back up meanwhile.
/// </summary>
public sealed partial class PlayScene
{
    public const float SpinCooldown = 30, SpinTime = 0.55f, SpinRadius = 46;
    static readonly int[] SpinFacing = { 0, 3, 1, 2 };   // down, right, up, left: once round

    float _spinWait;        // seconds until it can be used again
    float _spinT = -1;      // seconds into a spin; below zero when there isn't one
    float _spinFrom;        // the angle the flames start from
    bool _spinHit;
    bool _botSpin;

    bool Spinning => _spinT >= 0;

    /// <summary>How hard the flames hit: twice the best sword carried (at least 6), with the sword perks on top.</summary>
    int SpinDamage()
    {
        int best = _s.Inventory.Slots.Where(st => st?.Def.Tool == ToolType.Sword).Select(st => st!.Def.Damage).DefaultIfEmpty(0).Max();
        int dmg = Math.Max(6, best * 2) + (_s.Has("swordplay") ? 1 : 0) + (int)_s.Bonus(Boost.MeleeDamage);
        return (int)MathF.Round(dmg * (1 + _s.Gear(Boost.SpinPower)));   // the Ember Robe
    }

    /// <summary>Starts the spin if it's ready. Returns false (with a little shake of the button) if not.</summary>
    bool TrySpin()
    {
        if (Spinning || _player.Rolling || _fishing.Active) return false;
        if (_spinWait > 0)
        {
            _hud.SpinFlash = 0.5f;
            Sfx("fail", 0.25f);
            return false;
        }
        if (_player.Sitting) _player.StandUp();
        _spinT = 0;
        _spinHit = false;
        _spinWait = SpinCooldown;
        _spinFrom = _player.Dir switch { 0 => MathF.PI / 2, 1 => -MathF.PI / 2, 2 => MathF.PI, _ => 0 };
        _slash = -1;
        _cast = -1;
        Sfx("superswing", 0.95f, 0.04f);
        _shake = Math.Max(_shake, 0.25f);
        _fire.Blast(_player.Pos - new Vector2(0, 4), 160); // a burst of flame as it starts
        return true;
    }

    /// <summary>The flames' leading edge, as an angle round the farmer, at a point through the spin.</summary>
    float SpinAngle(float k) => _spinFrom + (1 - (1 - k) * (1 - k)) * MathF.Tau * 1.25f;

    static Vector2 SpinOffset(float angle, float radius) => new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius * 0.6f);

    float SpinReach(float k) => SpinRadius * (1 + 0.25f * _s.Gear(Boost.SpinPower)) * (0.55f + 0.45f * Math.Min(1, k * 2.2f));

    void UpdateSpin(float dt)
    {
        if (_spinWait > 0)
        {
            _spinWait = Math.Max(0, _spinWait - dt * (1 + _s.Gear(Boost.SpinRecharge)));
            if (_spinWait == 0) Sfx("spinready", 0.45f);
        }
        _hud.SpinCharge = 1 - _spinWait / SpinCooldown;
        _fire.Update(dt);
        if (!Spinning) return;
        _spinT += dt;
        float k = Math.Min(1, _spinT / SpinTime);
        _player.Dir = SpinFacing[(int)(k * 6) % 4];
        // Fire streaming off the blade as it whirls, a pillar of it round the farmer, and a blast at the end.
        var mid = _player.Pos - new Vector2(0, 6);
        float a = SpinAngle(k);
        _fire.Whirl(_player.Pos, a, SpinReach(k), dt);
        _fire.Core(_player.Pos, dt);
        if (k >= 1)
        {
            _fire.Blast(_player.Pos, 700);
            _shake = Math.Max(_shake, 0.22f);
        }
        if (!_spinHit && k >= 0.3f)
        {
            _spinHit = true;
            int hits = HitMonsters(SpinDamage(), mid, SpinReach(1), 280, sword: true);
            hits += HitCritters(SpinDamage(), mid, SpinReach(1), mid);
            if (hits > 0)
            {
                _shake = Math.Max(_shake, 0.4f);
                _hitStop = Math.Max(_hitStop, 0.09f);
            }
        }
        if (k >= 1) _spinT = -1;
    }

    readonly FireVortex _fire = new();

    /// <summary>The fire behind the farmer (drawn before them, with the ground).</summary>
    void DrawSpinBack(SpriteBatch sb, Vector2 cam)
    {
        if (_fire.Count > 0) _fire.Draw(sb, cam, _player.Pos.Y, back: true);
    }

    /// <summary>
    /// The fire in front of the farmer, and while the swing lasts the blade flashing round through it
    /// with a scorched ring on the ground underneath.
    /// </summary>
    void DrawSpin(SpriteBatch sb, Vector2 cam, float time)
    {
        if (_fire.Count > 0) _fire.Draw(sb, cam, _player.Pos.Y, back: false);
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        var mid = _player.Pos - cam - new Vector2(0, 9);
        float a = SpinAngle(k), reach = SpinReach(k);
        // The blade's arc: a bright streak sweeping round, hot at the leading edge.
        for (int j = 0; j < 10; j++)
        {
            float aa = a - j * 0.11f;
            var p = mid + SpinOffset(aa, reach * 0.9f);
            var c = Color.Lerp(new Color(255, 250, 220), new Color(255, 120, 30), j / 10f) * (1 - j / 10f);
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 2, 2, c);
        }
    }

    void AddSpinLights(Lights lights, Vector2 cam)
    {
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        float fade = k < 0.75f ? 1 : 1 - (k - 0.75f) / 0.25f;
        lights.Add(_player.Pos - cam - new Vector2(0, 8), 84 * fade, new Color(255, 150, 70), 0.5f * fade);
    }
}
