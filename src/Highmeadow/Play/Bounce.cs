using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Squash and stretch for anything alive: a little spring the game kicks on take-offs (stretch), landings
/// and hits (squash), plus slow breathing while it stands still and a dip with every step while it walks.
/// It keeps its own time from <see cref="Clock"/>, so it can be stepped from a Draw. Scale is (wide, tall),
/// for drawing anchored at the feet, rounded to whole pixels so sprites stay crisp.
/// </summary>
public sealed class Bounce
{
    /// <summary>The game's running time, advanced once a frame by the play scene; stops while paused.</summary>
    public static float Clock;

    float _x, _v, _last = -1, _travel, _moving;
    Vector2 _lastPos;
    readonly float _phase;
    /// <summary>How deeply it breathes (0 for things that don't, like slimes, which wobble instead).</summary>
    public float Breath = 1;

    public Bounce(int seed = 0) => _phase = seed * 2.39996f;

    /// <summary>Kicks the spring: positive stretches it tall, negative squashes it flat.</summary>
    public void Kick(float amount) => _v += amount;

    /// <summary>How tall it is beyond its rest height (0 at rest; 0.1 is a tenth taller).</summary>
    public float Tall { get; private set; }

    /// <summary>Catches up to the clock, noticing how far it has moved since last time.</summary>
    public void Step(Vector2 pos)
    {
        float dt = _last < 0 ? 0 : Math.Clamp(Clock - _last, 0, 0.1f);
        _last = Clock;
        if (dt > 0)
        {
            float moved = Vector2.Distance(pos, _lastPos);
            if (moved > 20) moved = 0; // teleported, not walked
            _travel += moved;
            _moving += ((moved / dt > 6 ? 1 : 0) - _moving) * Math.Min(1, dt * 10);
            // An underdamped spring: it overshoots once and settles.
            for (float left = dt; left > 0; left -= 1 / 120f)
            {
                float h = Math.Min(left, 1 / 120f);
                _v += (-280 * _x - 15 * _v) * h;
                _x = Math.Clamp(_x + _v * h, -0.32f, 0.32f);
            }
        }
        _lastPos = pos;
        float breathe = 0.045f * Breath * MathF.Sin(Clock * 2.3f + _phase) * (1 - _moving);
        float step = _moving * 0.07f * (MathF.Abs(MathF.Sin(_travel * 0.4f + _phase)) - 0.5f);
        Tall = _x + breathe + step;
    }

    /// <summary>The scale for a sprite w by h, rounded so it grows and shrinks by whole pixels.</summary>
    public Vector2 Scale(int w, int h, float size = 1)
    {
        float tw = MathF.Round(w * size * (1 - Tall * 0.6f)), th = MathF.Round(h * size * (1 + Tall));
        return new Vector2(Math.Max(1, tw) / w, Math.Max(1, th) / h);
    }

    /// <summary>Draws src standing at feet (origin: the feet in the frame), squashed or stretched.</summary>
    public void Draw(SpriteBatch sb, Texture2D tex, Vector2 feet, Rectangle src, Vector2 origin, Color tint, SpriteEffects fx, float size = 1) =>
        sb.Draw(tex, feet, src, tint, 0, origin, Scale(src.Width, src.Height, size), fx, 0);

    /// <summary>The same for a sprite from the atlas.</summary>
    public void Draw(SpriteBatch sb, Sprite tex, Vector2 feet, Rectangle src, Vector2 origin, Color tint, SpriteEffects fx, float size = 1) =>
        sb.Draw(tex, feet, src, tint, 0, origin, Scale(src.Width, src.Height, size), fx, 0);
}
