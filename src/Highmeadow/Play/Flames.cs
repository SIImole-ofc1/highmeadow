using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Living fire and smoke. Torches, campfires, braziers and sconces send up tongues of flame that burn white,
/// yellow, orange and red as they rise and shrink, with a spark now and then and a thread of smoke above;
/// chimneys breathe out puffs that start dark and small, swell and pale as they climb, curl as they go and
/// lean with the wind, so on a gusty day they stream away sideways.
/// </summary>
public sealed class Flames
{
    enum Kind : byte { Flame, Smoke, Spark }

    struct Bit
    {
        public Kind Kind;
        public Vector2 Pos, Vel;
        public float Age, Life, Size, Seed;
    }

    readonly List<Bit> _bits = new();
    readonly Random _rng = new();
    const int MaxBits = 1400;

    /// <summary>Sideways wind in pixels a second (negative blows to the left).</summary>
    public float Wind;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    /// <summary>Whole bits for this frame at a rate a second, carrying the fraction by chance.</summary>
    int Count(float rate, float dt)
    {
        float n = rate * dt;
        int whole = (int)n;
        return whole + (_rng.NextDouble() < n - whole ? 1 : 0);
    }

    void Add(Bit b)
    {
        if (_bits.Count >= MaxBits) return;
        if (Settings.Current.Particles == 0 && b.Kind != Kind.Flame && _rng.Next(2) == 0) return;
        _bits.Add(b);
    }

    /// <summary>A fire burning at a point (the base of its flames), <paramref name="size"/> 1 for a campfire.</summary>
    public void Fire(Vector2 at, float size, float dt)
    {
        for (int i = Count(26 * size, dt); i > 0; i--)
            Add(new Bit
            {
                Kind = Kind.Flame, Pos = at + new Vector2(R(-2.2f, 2.2f) * size, R(-1, 1)),
                Vel = new Vector2(R(-3, 3), -R(12, 22) * MathF.Sqrt(size)),
                Life = R(0.28f, 0.5f) * (0.7f + 0.3f * size), Size = R(2.2f, 3.4f) * MathF.Sqrt(size), Seed = R(0, 100),
            });
        for (int i = Count(1.6f * size, dt); i > 0; i--)
            Add(new Bit
            {
                Kind = Kind.Spark, Pos = at + new Vector2(R(-2, 2) * size, -3 * size),
                Vel = new Vector2(R(-8, 8), -R(25, 45)), Life = R(0.5f, 1.1f), Size = 1, Seed = R(0, 100),
            });
        for (int i = Count(2.4f * size, dt); i > 0; i--)
            Add(new Bit
            {
                Kind = Kind.Smoke, Pos = at + new Vector2(R(-1, 1), -8 * MathF.Sqrt(size)),
                Vel = new Vector2(R(-2, 2), -R(10, 15)), Life = R(1.4f, 2.4f), Size = R(1, 1.6f) * size, Seed = R(0, 100),
            });
    }

    /// <summary>A chimney breathing smoke; <paramref name="strength"/> 1 on a cold evening.</summary>
    public void Chimney(Vector2 top, float strength, float dt)
    {
        for (int i = Count(3.2f * strength, dt); i > 0; i--)
            Add(new Bit
            {
                Kind = Kind.Smoke, Pos = top + new Vector2(R(-1.5f, 1.5f), 0),
                Vel = new Vector2(R(-2, 2), -R(11, 16)), Life = R(3.2f, 4.6f), Size = R(1.6f, 2.4f), Seed = R(0, 100),
            });
    }

    public void Clear() => _bits.Clear();

    public void Update(float dt)
    {
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i];
            b.Age += dt;
            if (b.Age >= b.Life)
            {
                _bits.RemoveAt(i);
                continue;
            }
            float k = b.Age / b.Life;
            switch (b.Kind)
            {
                case Kind.Flame:
                    // Hot air speeds it upward; the wind bends it, and it licks from side to side.
                    b.Vel.Y -= 30 * dt;
                    b.Vel.X += (Wind * 0.55f - b.Vel.X) * Math.Min(1, dt * 4);
                    b.Pos += b.Vel * dt + new Vector2(MathF.Sin(b.Age * 22 + b.Seed) * 9 * dt, 0);
                    break;
                case Kind.Spark:
                    b.Vel.X += (Wind * 0.8f - b.Vel.X) * Math.Min(1, dt * 2);
                    b.Vel.Y += 18 * dt;
                    b.Pos += b.Vel * dt + new Vector2(MathF.Sin(b.Age * 12 + b.Seed) * 10 * dt, 0);
                    break;
                default:
                    // Smoke slows as it cools, swells, drifts off with the wind and curls as it goes.
                    b.Vel.Y *= 1 - 0.25f * dt;
                    b.Vel.X += (Wind * (0.4f + 0.7f * k) - b.Vel.X) * Math.Min(1, dt * 1.2f);
                    b.Pos += b.Vel * dt + new Vector2(MathF.Sin(b.Age * 1.7f + b.Seed) * 5 * dt, 0);
                    b.Size += dt * (1.6f + 0.6f * MathF.Abs(Wind) / 30f);
                    break;
            }
            _bits[i] = b;
        }
    }

    static readonly Color White = new(255, 250, 215), Yellow = new(255, 214, 90), Orange = new(245, 138, 40), Red = new(190, 52, 28);

    static Color FlameColor(float k) =>
        k < 0.18f ? Color.Lerp(White, Yellow, k / 0.18f)
        : k < 0.45f ? Color.Lerp(Yellow, Orange, (k - 0.18f) / 0.27f)
        : Color.Lerp(Orange, Red, Math.Min(1, (k - 0.45f) / 0.4f));

    /// <summary>Smoke first (behind), then the flames over it, then the sparks.</summary>
    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        foreach (var b in _bits)
        {
            if (b.Kind != Kind.Smoke) continue;
            float k = b.Age / b.Life;
            float a = (1 - k) * Math.Min(1, k * 5) * 0.75f;
            var col = Color.Lerp(new Color(84, 80, 80), new Color(196, 196, 204), Math.Min(1, k * 1.4f)) * a;
            int r = Math.Max(1, (int)MathF.Round(b.Size));
            int x = (int)MathF.Round(b.Pos.X - cam.X), y = (int)MathF.Round(b.Pos.Y - cam.Y);
            sb.Draw(Gfx.Glow, new Rectangle(x - r * 2, y - r * 2, r * 4, r * 4), col * 0.45f);
            sb.Fill(x - r + 1, y - r, r * 2 - 2, r * 2, col);
            sb.Fill(x - r, y - r + 1, r * 2, r * 2 - 2, col);
        }
        foreach (var b in _bits)
        {
            if (b.Kind != Kind.Flame) continue;
            float k = b.Age / b.Life;
            var col = FlameColor(k) * Math.Min(1, (1 - k) * 3);
            float s = b.Size * (1 - k * 0.75f);
            int n = Math.Max(1, (int)MathF.Round(s));
            int x = (int)MathF.Round(b.Pos.X - cam.X - n / 2f), y = (int)MathF.Round(b.Pos.Y - cam.Y - n / 2f);
            if (n >= 3)
            {
                sb.Fill(x + 1, y, n - 2, n, col);
                sb.Fill(x, y + 1, n, n - 2, col);
            }
            else sb.Fill(x, y, n, n, col);
        }
        foreach (var b in _bits)
        {
            if (b.Kind != Kind.Spark) continue;
            float k = b.Age / b.Life;
            float tw = 0.6f + 0.4f * MathF.Sin(b.Age * 30 + b.Seed);
            sb.Fill(MathF.Round(b.Pos.X - cam.X), MathF.Round(b.Pos.Y - cam.Y), 1, 1, new Color(255, 214, 130) * ((1 - k) * tw));
        }
    }

    /// <summary>A soft glow over the young flames, for the additive pass after lighting.</summary>
    public void DrawGlow(SpriteBatch sb, Vector2 cam)
    {
        foreach (var b in _bits)
        {
            if (b.Kind != Kind.Flame || b.Age > b.Life * 0.5f) continue;
            float s = b.Size * 2.4f;
            var c = new Color(255, 150, 60) * (0.10f * (1 - b.Age / b.Life));
            sb.Draw(Gfx.Glow, new Rectangle((int)(b.Pos.X - cam.X - s), (int)(b.Pos.Y - cam.Y - s), (int)(s * 2), (int)(s * 2)), c);
        }
    }
}
