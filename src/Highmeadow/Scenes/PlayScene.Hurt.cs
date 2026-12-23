using Highmeadow.Play;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>Badly hurt: blood closes in from the screen's edges and the heartbeat is loud, faster the worse it gets.</summary>
public partial class PlayScene
{
    /// <summary>Below this share of the hearts, the blood shows.</summary>
    public const float LowHealth = 0.3f;

    readonly BloodEdge _hurtEdge = new();
    float _hurtShown, _beatT;

    /// <summary>How badly hurt, 0 (fine) to 1 (the last scrap of a heart).</summary>
    float HurtTarget()
    {
        if (_s.MaxHealth <= 0 || _s.Health <= 0) return 0;
        float f = _s.Health / (float)_s.MaxHealth;
        return f > LowHealth ? 0 : 0.35f + 0.65f * (LowHealth - f) / LowHealth;
    }

    float HeartRate => 70 + 60 * _hurtShown;

    void UpdateHurt(float dt)
    {
        float target = HurtTarget();
        _hurtShown += (target - _hurtShown) * Math.Min(1, dt * 2.5f);
        if (_hurtShown < 0.15f) return;
        _beatT -= dt;
        if (_beatT > 0) return;
        _beatT = 60f / HeartRate;
        Sfx("heartbeat", 0.12f + 0.3f * _hurtShown);
        Engine.Pads.Rumble(0.1f + 0.3f * _hurtShown, 0, 0.16f);
    }

    void DrawHurt(SpriteBatch sb, int vw, int vh, float t)
    {
        if (_hurtShown < 0.02f || _mode is Mode.Summary or Mode.Dead or Mode.FadeOut) return;
        _hurtEdge.Draw(sb, vw, vh, _hurtShown, t, BloodEdge.Beat(t, HeartRate));
    }
}
