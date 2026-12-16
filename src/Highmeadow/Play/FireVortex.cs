using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// The super swing's fire: a whirlwind of flame round the farmer, thousands of particles strong.
/// Flames stream off the blade's leading edge and rise as they burn from white through yellow and
/// orange to a dark red; sparks streak away, embers float up and drift down to glow on the ground,
/// and smoke curls off the top. At the end it all blows outward in a ring of fire.
/// Positions are in world pixels; Z is height above the ground.
/// </summary>
public sealed class FireVortex
{
    enum Kind : byte { Flame, Spark, Ember, Smoke }

    struct Bit
    {
        public Vector2 P, V;
        public float Z, VZ, Age, Life, Size;
        public Kind Kind;
    }

    const int Max = 4000;
    readonly List<Bit> _bits = new();
    readonly Random _rng = new();

    public int Count => _bits.Count;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    void Add(in Bit b)
    {
        if (_bits.Count < Max) _bits.Add(b);
    }

    /// <summary>Fire streaming off the leading edge of the whirl, at this angle round the centre.</summary>
    public void Whirl(Vector2 center, float angle, float radius, float dt)
    {
        int n = (int)(1100 * dt) + 2;
        for (int i = 0; i < n; i++)
        {
            float a = angle - R(0, 1.6f);                     // a trail behind the blade
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f);
            var tangent = new Vector2(-MathF.Sin(a), MathF.Cos(a) * 0.6f);
            var p = center + dir * radius * R(0.7f, 1.12f);
            float roll = R(0, 1);
            var kind = roll < 0.68f ? Kind.Flame : roll < 0.84f ? Kind.Spark : roll < 0.95f ? Kind.Ember : Kind.Smoke;
            Add(new Bit
            {
                P = p, Kind = kind, Z = R(0, 8),
                V = tangent * R(50, 120) * (kind == Kind.Spark ? 1.8f : 1) + dir * R(4, 30),
                VZ = kind == Kind.Smoke ? R(10, 22) : R(18, 70),
                Life = kind switch { Kind.Flame => R(0.22f, 0.5f), Kind.Spark => R(0.18f, 0.38f), Kind.Ember => R(0.5f, 1.0f), _ => R(0.6f, 1.0f) },
                Size = kind switch { Kind.Flame => R(2f, 4f), Kind.Smoke => R(2.5f, 4.5f), _ => 1 },
            });
        }
    }

    /// <summary>A pillar of fire rising round the farmer while the whirl lasts.</summary>
    public void Core(Vector2 center, float dt)
    {
        int n = (int)(260 * dt) + 1;
        for (int i = 0; i < n; i++)
        {
            float a = R(0, MathF.Tau), r = R(3, 13);
            Add(new Bit
            {
                P = center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f), Kind = Kind.Flame,
                V = new Vector2(R(-10, 10), R(-4, 4)), Z = R(0, 4), VZ = R(40, 95), Life = R(0.2f, 0.45f), Size = R(1.5f, 3),
            });
        }
    }

    /// <summary>The end of the swing: everything blows outward in a ring of fire.</summary>
    public void Blast(Vector2 center, int n = 700)
    {
        for (int i = 0; i < n; i++)
        {
            float a = R(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f);
            float roll = R(0, 1);
            var kind = roll < 0.62f ? Kind.Flame : roll < 0.82f ? Kind.Spark : roll < 0.94f ? Kind.Ember : Kind.Smoke;
            float speed = kind == Kind.Spark ? R(140, 320) : kind == Kind.Smoke ? R(20, 60) : R(50, 210);
            Add(new Bit
            {
                P = center + dir * R(0, 10), Kind = kind, V = dir * speed, Z = R(0, 10),
                VZ = kind == Kind.Ember ? R(40, 110) : R(5, 60),
                Life = kind switch { Kind.Flame => R(0.25f, 0.6f), Kind.Spark => R(0.2f, 0.45f), Kind.Ember => R(0.6f, 1.2f), _ => R(0.7f, 1.3f) },
                Size = kind switch { Kind.Flame => R(2, 4.2f), Kind.Smoke => R(3, 5.5f), _ => 1 },
            });
        }
    }

    public void Update(float dt)
    {
        float flameDrag = MathF.Pow(0.12f, dt), sparkDrag = MathF.Pow(0.35f, dt), slowDrag = MathF.Pow(0.4f, dt);
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i];
            b.Age += dt;
            if (b.Age >= b.Life) { _bits[i] = _bits[^1]; _bits.RemoveAt(_bits.Count - 1); continue; }
            b.P += b.V * dt;
            b.Z += b.VZ * dt;
            switch (b.Kind)
            {
                case Kind.Flame:
                    b.V *= flameDrag;
                    b.VZ += 45 * dt;            // hot air lifts it
                    break;
                case Kind.Spark:
                    b.V *= sparkDrag;
                    b.VZ -= 60 * dt;
                    break;
                case Kind.Ember:
                    b.V *= slowDrag;
                    b.VZ -= 70 * dt;            // up, then drifting down to glow on the ground
                    b.V.X += MathF.Sin(b.Age * 6 + b.Life * 9) * 20 * dt;
                    if (b.Z < 0) { b.Z = 0; b.VZ = 0; b.V *= 0.5f; }
                    break;
                default:
                    b.V *= slowDrag;
                    b.VZ += 6 * dt;
                    b.Size += dt * 3.5f;
                    break;
            }
            if (b.Z < 0) b.Z = 0;
            _bits[i] = b;
        }
    }

    static readonly Color White = new(255, 252, 225), Yellow = new(255, 214, 90), Orange = new(255, 138, 40), Red = new(226, 70, 30), SmokeCol = new(58, 46, 46), SparkCol = new(255, 236, 170), EmberCol = new(255, 196, 90);

    // White-hot, then yellow and orange; it fades out while still a warm red, so nothing is left lying about.
    static Color FlameColor(float t) =>
        t < 0.12f ? Color.Lerp(White, Yellow, t / 0.12f)
        : t < 0.4f ? Color.Lerp(Yellow, Orange, (t - 0.12f) / 0.28f)
        : Color.Lerp(Orange, Red, Math.Min(1, (t - 0.4f) / 0.4f));

    /// <summary>
    /// Draws the bits behind the line (back true: those further up the screen than it) or in front of it,
    /// so the farmer stands inside the fire rather than under it.
    /// </summary>
    public void Draw(SpriteBatch sb, Vector2 cam, float splitY, bool back)
    {
        // Smoke underneath, then the fire.
        for (int pass = 0; pass < 2; pass++)
            foreach (var b in _bits)
            {
                if ((b.P.Y < splitY) != back) continue;
                if ((b.Kind == Kind.Smoke) != (pass == 0)) continue;
                float t = b.Age / b.Life;
                float x = b.P.X - cam.X, y = b.P.Y - cam.Y - b.Z;
                switch (b.Kind)
                {
                    case Kind.Flame:
                    {
                        float s = MathF.Max(1, MathF.Round(b.Size * (1 - t * 0.55f)));
                        var c = FlameColor(t) * (t < 0.5f ? 1 : (1 - t) / 0.5f);
                        sb.Fill(MathF.Round(x - s / 2), MathF.Round(y - s / 2), s, s, c);
                        break;
                    }
                    case Kind.Spark:
                    {
                        // A short streak along its path.
                        var d = b.V * 0.012f;
                        var c = SparkCol * (1 - t);
                        sb.Fill(MathF.Round(x), MathF.Round(y), 1, 1, c);
                        sb.Fill(MathF.Round(x - d.X), MathF.Round(y - d.Y), 1, 1, c * 0.6f);
                        break;
                    }
                    case Kind.Ember:
                    {
                        bool on = MathF.Sin(b.Age * 22 + b.Life * 13) > -0.4f;
                        var c = EmberCol * ((on ? 1 : 0.45f) * MathF.Min(1, (1 - t) * 3));
                        sb.Fill(MathF.Round(x), MathF.Round(y), 1, 1, c);
                        break;
                    }
                    default:
                    {
                        float s = MathF.Round(b.Size);
                        sb.Fill(MathF.Round(x - s / 2), MathF.Round(y - s / 2), s, s, SmokeCol * (0.32f * (1 - t)));
                        break;
                    }
                }
            }
    }

    /// <summary>The glow round the young flames, for the additive pass.</summary>
    public void DrawGlow(SpriteBatch sb, Vector2 cam)
    {
        int i = 0;
        foreach (var b in _bits)
        {
            if (b.Kind != Kind.Flame || (i++ & 1) == 1) continue;
            float t = b.Age / b.Life;
            if (t > 0.5f) continue;
            float s = b.Size * 3.2f;
            float x = b.P.X - cam.X, y = b.P.Y - cam.Y - b.Z;
            sb.Draw(Gfx.Glow, new Rectangle((int)(x - s), (int)(y - s), (int)(s * 2), (int)(s * 2)), new Color(255, 120, 40) * (0.07f * (1 - t * 2)));
        }
    }
}
