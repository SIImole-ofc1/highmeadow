using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The super swing (F, or pressing the right stick): the farmer whirls round in a cartoon cloud of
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
        Parts.Puff(_player.Pos - new Vector2(0, 4), 6, 8, Color.White, 30);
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
        // Dust kicked up off the ground as it whirls, and a burst of it all at the end.
        var mid = _player.Pos - new Vector2(0, 6);
        float a = SpinAngle(k);
        if (_rng.NextDouble() < 0.5) Parts.Puff(_player.Pos + SpinOffset(a, SpinReach(k)), 1, 2, new Color(230, 220, 200), 10);
        if (k >= 1) Parts.Puff(mid, 10, 16, Color.White, 40);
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

    /// <summary>
    /// The cartoon dust cloud: puffs of dust whirling round the farmer, billowing bigger and smaller,
    /// with the sword flashing out of it and stars flying off, until it bursts apart at the end.
    /// </summary>
    void DrawSpin(SpriteBatch sb, Vector2 cam, float time)
    {
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        float grow = Math.Min(1, k / 0.15f), burst = k > 0.8f ? (k - 0.8f) / 0.2f : 0;
        float alpha = 1 - burst * burst;
        var mid = _player.Pos - cam - new Vector2(0, 9);
        float ring = (17 + 10 * grow) * (1 + burst * 0.9f), swirl = _spinT * 14;
        // A dusty shadow on the ground under it.
        sb.Draw(Gfx.Glow, new Rectangle((int)(mid.X - ring - 10), (int)(mid.Y + 4), (int)(ring * 2 + 20), 12), Color.Black * (0.3f * alpha));

        void PuffAt(Vector2 at, float size)
        {
            int i = Math.Clamp((int)MathF.Round(size), 0, Sprites.Puffs.Length - 1);
            int n = Sprites.PuffSize(i);
            sb.Draw(Sprites.Puffs[i], new Vector2(MathF.Round(at.X - n / 2f), MathF.Round(at.Y - n / 2f)), Color.White * alpha);
        }

        const int Ring = 11;
        // The back of the whirl, then the heart of it (hiding the farmer), then the front.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < Ring; i++)
            {
                float a = i / (float)Ring * MathF.Tau + swirl;
                bool front = MathF.Sin(a) > 0;
                if (front != (pass == 1)) continue;
                float pulse = 0.5f + 0.5f * MathF.Sin(time * 22 + i * 2.3f);
                var at = mid + new Vector2(MathF.Cos(a) * ring, MathF.Sin(a) * ring * 0.55f - 2 * pulse);
                PuffAt(at, (1.5f + 2 * pulse) * grow * (1 - burst * 0.6f));
            }
            if (pass == 0 && burst < 0.6f)
            {
                float b = 0.5f + 0.5f * MathF.Sin(time * 18);
                PuffAt(mid + new Vector2(0, -6), (3.5f + b) * grow);
                PuffAt(mid + new Vector2(-8, 0), (3 + (1 - b)) * grow);
                PuffAt(mid + new Vector2(8, -1), (3 + b) * grow);
                PuffAt(mid + new Vector2(0, 4), 3.5f * grow);
            }
        }

        // Out of the cloud: the blade flashing out, and little stars.
        if (k is > 0.1f and < 0.85f)
        {
            int beat = (int)(time * 14);
            var rng = new Random(beat);
            for (int i = 0; i < 2; i++)
            {
                float a = (float)(rng.NextDouble() * MathF.Tau);
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f);
                var from = mid + dir * (ring * 0.7f);
                var to = mid + dir * (ring + 9);
                if (i == 0)
                {
                    // A sword blade: a bright line with a dark edge.
                    for (float u = 0; u <= 1; u += 0.08f)
                    {
                        var p = Vector2.Lerp(from, to, u);
                        sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 2, 1, Hex(0xF2F6FF) * alpha);
                        sb.Fill(MathF.Round(p.X), MathF.Round(p.Y + 1), 2, 1, Hex(0x6C7890) * alpha);
                    }
                }
                else
                {
                    // A star: a yellow cross with a white heart.
                    int x = (int)to.X, y = (int)to.Y;
                    sb.Fill(x - 2, y, 5, 1, Hex(0xFFD84A) * alpha);
                    sb.Fill(x, y - 2, 1, 5, Hex(0xFFD84A) * alpha);
                    sb.Fill(x, y, 1, 1, Color.White * alpha);
                }
            }
            // Speed lines whipping round the outside.
            for (int i = 0; i < 3; i++)
            {
                float a0 = swirl * 1.3f + i * MathF.Tau / 3;
                for (int j = 0; j < 6; j++)
                {
                    float a = a0 + j * 0.09f;
                    var p = mid + new Vector2(MathF.Cos(a) * (ring + 8), MathF.Sin(a) * (ring + 8) * 0.55f);
                    sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, Color.White * (alpha * (1 - j / 6f) * 0.8f));
                }
            }
        }
    }

    void AddSpinLights(Lights lights, Vector2 cam)
    {
        if (!Spinning) return;
        float k = Math.Min(1, _spinT / SpinTime);
        float fade = k < 0.75f ? 1 : 1 - (k - 0.75f) / 0.25f;
        lights.Add(_player.Pos - cam - new Vector2(0, 8), 50 * fade, new Color(255, 240, 210), 0.15f * fade);
    }
}
