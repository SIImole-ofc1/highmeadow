using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The super swing (F, or pressing the right stick): the farmer whirls round once and a ring of
/// fire sweeps out around them, burning every monster it reaches. It can be used once every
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
        return Math.Max(6, best * 2) + (_s.Has("swordplay") ? 1 : 0) + (int)_s.Bonus(Boost.MeleeDamage);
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
        Parts.Burst(_player.Pos - new Vector2(0, 6), Hex(0xFFB040), 12, 70, 40, 2);
        return true;
    }

    /// <summary>The flames' leading edge, as an angle round the farmer, at a point through the spin.</summary>
    float SpinAngle(float k) => _spinFrom + (1 - (1 - k) * (1 - k)) * MathF.Tau * 1.25f;

    static Vector2 SpinOffset(float angle, float radius) => new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius * 0.6f);

    float SpinReach(float k) => SpinRadius * (0.55f + 0.45f * Math.Min(1, k * 2.2f));

    void UpdateSpin(float dt)
    {
        if (_spinWait > 0)
        {
            _spinWait = Math.Max(0, _spinWait - dt);
            if (_spinWait == 0) Sfx("spinready", 0.45f);
        }
        _hud.SpinCharge = 1 - _spinWait / SpinCooldown;
        if (!Spinning) return;
        _spinT += dt;
        float k = Math.Min(1, _spinT / SpinTime);
        _player.Dir = SpinFacing[(int)(k * 6) % 4];
        // Sparks thrown off the leading edge of the ring.
        var mid = _player.Pos - new Vector2(0, 6);
        float a = SpinAngle(k);
        for (int i = 0; i < 3; i++) Parts.Ember(mid + SpinOffset(a - i * 0.18f, SpinReach(k)));
        if (!_spinHit && k >= 0.3f)
        {
            _spinHit = true;
            int hits = HitMonsters(SpinDamage(), mid, SpinRadius, 280, sword: true);
            hits += HitCritters(SpinDamage(), mid, SpinRadius, mid);
            if (hits > 0)
            {
                _shake = Math.Max(_shake, 0.4f);
                _hitStop = Math.Max(_hitStop, 0.09f);
            }
        }
        if (k >= 1) _spinT = -1;
    }

    /// <summary>The ring of fire: a sweeping arc of flame with a fading tail, and a shock ring rolling outward.</summary>
    void DrawSpin(SpriteBatch sb, Vector2 cam, float time)
    {
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        float fade = k < 0.75f ? 1 : 1 - (k - 0.75f) / 0.25f;
        var mid = _player.Pos - cam - new Vector2(0, 6);
        float head = SpinAngle(k), reach = SpinReach(k);
        const int Segs = 40;
        for (int j = Segs - 1; j >= 0; j--)
        {
            float u = j / (float)Segs;                  // 0 at the leading edge, 1 at the end of the tail
            float a = head - u * MathF.PI * 1.6f;
            if (a < _spinFrom) continue;                // the tail only reaches back to where it began
            float flick = 1 + 0.25f * MathF.Sin(time * 40 + j * 1.7f);
            var p = mid + SpinOffset(a, reach * (1 - 0.1f * u));
            float alpha = (1 - u * 0.8f) * fade;
            var outer = Color.Lerp(Hex(0xFF9A2A), Hex(0xC0281A), u);
            // A soft glow behind, then a crisp tongue of flame: red outside, yellow in, white at the front.
            int glow = (int)(16 - 6 * u);
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - glow / 2, (int)p.Y - glow / 2 - 3, glow, glow), outer * (0.45f * alpha));
            int h = Math.Max(2, (int)((10 - 7 * u) * flick));
            int x = (int)MathF.Round(p.X), y = (int)MathF.Round(p.Y);
            sb.Fill(new Rectangle(x - 1, y - h, 3, h), outer * alpha);
            sb.Fill(new Rectangle(x - 2, y - h / 2, 5, h / 2), outer * (0.8f * alpha));
            if (u < 0.6f)
            {
                int ih = Math.Max(1, (int)(h * 0.65f));
                sb.Fill(new Rectangle(x, y - ih, 1, ih), Hex(0xFFE27A) * alpha);
                sb.Fill(new Rectangle(x - 1, y - ih / 2, 3, ih / 2), Hex(0xFFD04A) * alpha);
            }
            if (u < 0.12f) sb.Fill(new Rectangle(x, y - 2, 1, 2), Hex(0xFFFBEA) * alpha);
        }
        // The shock ring, once the flames have gone round far enough to bite.
        if (k > 0.3f)
        {
            float s = (k - 0.3f) / 0.7f;
            float r = SpinRadius * (0.9f + s * 0.7f);
            for (int i = 0; i < 40; i++)
            {
                if (i % 3 == 2) continue;
                var p = mid + SpinOffset(i / 40f * MathF.Tau, r);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 2, 1), Hex(0xFFD27A) * ((1 - s) * 0.8f));
            }
        }
    }

    void AddSpinLights(Lights lights, Vector2 cam)
    {
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        float fade = k < 0.75f ? 1 : 1 - (k - 0.75f) / 0.25f;
        lights.Add(_player.Pos - cam - new Vector2(0, 8), 80 * fade, new Color(255, 150, 60), 0.3f * fade);
    }
}
