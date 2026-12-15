using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

public enum PKind { Chunk, Smoke, Sparkle, Heart, ItemPop, Leaf, Splash, Ember, Puff }

public struct Particle
{
    public PKind Kind;
    public Vector2 Pos, Vel;
    public float Z, VZ;          // height above the ground, for things that hop
    public float Life, MaxLife;
    public Color Color;
    public float Size;
    public string? Item;
    public Vector2 Target;       // for items flying to the farmer
}

/// <summary>Short-lived effects in the world: dirt, chips, sparkles, hearts, smoke, popped items.</summary>
public sealed class Particles
{
    readonly List<Particle> _list = new();
    readonly Random _rng = new();

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    public void Burst(Vector2 at, Color color, int count, float speed = 40, float lift = 50, float size = 2)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            _list.Add(new Particle
            {
                Kind = PKind.Chunk, Pos = at + new Vector2(R(-4, 4), R(-3, 3)),
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * R(speed * 0.3f, speed),
                Z = R(0, 4), VZ = R(lift * 0.5f, lift), Life = R(0.4f, 0.7f), MaxLife = 0.7f,
                Color = Color.Lerp(color, Color.Black, R(0, 0.25f)), Size = size,
            });
        }
    }

    public void Splash(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            _list.Add(new Particle
            {
                Kind = PKind.Splash, Pos = at + new Vector2(R(-5, 5), R(-3, 3)), Vel = new Vector2(R(-15, 15), R(-6, 6)),
                Z = R(6, 14), VZ = R(-10, 30), Life = R(0.3f, 0.55f), MaxLife = 0.55f,
                Color = Color.Lerp(new Color(110, 175, 220), Color.White, R(0, 0.5f)), Size = 1,
            });
        }
    }

    /// <summary>A drop thrown from a sprinkler: it leaves the nozzle at a height and lands on a spot.</summary>
    public void Spray(Vector2 from, float height, Vector2 to, float flight, float size = 1)
    {
        float vz = (0.5f * 220 * flight * flight - height) / flight;
        _list.Add(new Particle
        {
            Kind = PKind.Splash, Pos = from, Vel = (to - from) / flight, Z = height, VZ = vz,
            Life = flight + 0.1f, MaxLife = flight + 0.1f,
            Color = Color.Lerp(new Color(130, 190, 235), Color.White, R(0.15f, 0.65f)), Size = size,
        });
    }

    /// <summary>A spark drifting up from a flame, cooling from yellow to red as it goes.</summary>
    public void Ember(Vector2 at)
    {
        _list.Add(new Particle
        {
            Kind = PKind.Ember, Pos = at + new Vector2(R(-1.5f, 1.5f), 0), Vel = new Vector2(R(-6, 6), R(-26, -14)),
            Life = R(0.5f, 0.9f), MaxLife = 0.9f, Color = new Color(255, 220, 120), Size = 1,
        });
    }

    public void Sparkle(Vector2 at, Color color, int count = 1)
    {
        for (int i = 0; i < count; i++)
            _list.Add(new Particle
            {
                Kind = PKind.Sparkle, Pos = at + new Vector2(R(-6, 6), R(-6, 2)), Vel = new Vector2(0, -6),
                Life = 0.6f, MaxLife = 0.6f, Color = color, Size = 1,
            });
    }

    /// <summary>A mote of light around a waystone traveller: rising as they go, settling as they arrive.</summary>
    public void Mote(Vector2 at, Color color, bool rising)
    {
        _list.Add(new Particle
        {
            Kind = PKind.Sparkle, Pos = at - new Vector2(0, rising ? R(0, 10) : R(30, 60)),
            Vel = new Vector2(R(-5, 5), rising ? R(-60, -30) : R(14, 30)),
            Life = R(0.5f, 0.9f), MaxLife = 0.9f, Color = Color.Lerp(color, Color.White, R(0, 0.5f)), Size = 1,
        });
    }

    public void Hearts(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
            _list.Add(new Particle
            {
                Kind = PKind.Heart, Pos = at + new Vector2(R(-6, 6), R(-2, 2)), Vel = new Vector2(R(-6, 6), R(-22, -14)),
                Life = R(0.9f, 1.3f), MaxLife = 1.3f, Color = Color.White,
            });
    }

    public void Smoke(Vector2 at, float strength)
    {
        _list.Add(new Particle
        {
            Kind = PKind.Smoke, Pos = at, Vel = new Vector2(R(2, 7), R(-12, -8)), Life = 3f, MaxLife = 3f,
            Color = new Color(220, 220, 228) * strength, Size = R(3, 4),
        });
    }

    /// <summary>
    /// Cartoon dust: round outlined puffs that pop out, swell and shrink away, tinted (white, earthy, grey).
    /// For landing a jump, a felled tree, a broken rock, the super swing.
    /// </summary>
    public void Puff(Vector2 at, int count, float spread, Color tint, float speed = 18)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f);
            _list.Add(new Particle
            {
                Kind = PKind.Puff, Pos = at + dir * R(0, spread), Vel = dir * R(speed * 0.5f, speed) + new Vector2(0, R(-6, -2)),
                Life = R(0.35f, 0.6f), MaxLife = 0.6f, Color = tint, Size = R(1, 3.5f),
            });
        }
    }

    /// <summary>A low puff kicked up by a wheel or hoof, drifting back the way it came.</summary>
    public void Dust(Vector2 at, Color color, float back)
    {
        _list.Add(new Particle
        {
            Kind = PKind.Smoke, Pos = at + new Vector2(R(-2, 2), R(-1, 1)), Vel = new Vector2(back * R(4, 10) + R(-2, 2), R(-7, -3)),
            Life = R(0.6f, 1f), MaxLife = 1f, Color = color * R(0.55f, 0.8f), Size = R(1.5f, 2.5f),
        });
    }

    public void Leaves(Vector2 at, Color color, int count)
    {
        for (int i = 0; i < count; i++)
            _list.Add(new Particle
            {
                Kind = PKind.Leaf, Pos = at + new Vector2(R(-12, 12), R(-30, -8)), Vel = new Vector2(R(-14, 14), R(4, 14)),
                Life = R(1.2f, 2.2f), MaxLife = 2.2f, Color = Color.Lerp(color, Color.White, R(0, 0.2f)), Size = 2,
            });
    }

    /// <summary>An item hops out of the ground and flies to the farmer.</summary>
    public void ItemPop(Vector2 from, string item)
    {
        _list.Add(new Particle
        {
            Kind = PKind.ItemPop, Pos = from, Vel = new Vector2(R(-10, 10), 0), Z = 4, VZ = 70,
            Life = 0.75f, MaxLife = 0.75f, Item = item, Color = Color.White,
        });
    }

    public void Update(float dt, Vector2 farmer)
    {
        for (int i = _list.Count - 1; i >= 0; i--)
        {
            var p = _list[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _list.RemoveAt(i);
                continue;
            }
            switch (p.Kind)
            {
                case PKind.Chunk:
                case PKind.Splash:
                    p.Pos += p.Vel * dt;
                    p.VZ -= 220 * dt;
                    p.Z = Math.Max(0, p.Z + p.VZ * dt);
                    if (p.Z == 0) p.Vel *= 0.8f;
                    break;
                case PKind.ItemPop:
                {
                    float age = p.MaxLife - p.Life;
                    if (age < 0.35f)
                    {
                        p.Pos += p.Vel * dt;
                        p.VZ -= 380 * dt;
                        p.Z = Math.Max(0, p.Z + p.VZ * dt);
                    }
                    else
                    {
                        var target = farmer + new Vector2(0, -12);
                        p.Pos = Vector2.Lerp(p.Pos, target, Math.Min(1, dt * 12));
                        p.Z *= 0.8f;
                    }
                    break;
                }
                case PKind.Leaf:
                    p.Pos += new Vector2(p.Vel.X + MathF.Sin(p.Life * 6) * 10, p.Vel.Y) * dt;
                    break;
                case PKind.Ember:
                    p.Pos += new Vector2(p.Vel.X + MathF.Sin(p.Life * 11) * 5, p.Vel.Y) * dt;
                    p.Color = Color.Lerp(new Color(230, 70, 40), new Color(255, 220, 120), p.Life / p.MaxLife);
                    break;
                case PKind.Smoke:
                    p.Pos += p.Vel * dt;
                    p.Size += dt * 2.2f;
                    break;
                case PKind.Puff:
                    p.Pos += p.Vel * dt;
                    p.Vel *= MathF.Pow(0.05f, dt);
                    break;
                default:
                    p.Pos += p.Vel * dt;
                    break;
            }
            _list[i] = p;
        }
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        foreach (var p in _list)
        {
            var at = p.Pos - cam - new Vector2(0, p.Z);
            float k = p.Life / p.MaxLife;
            switch (p.Kind)
            {
                case PKind.Chunk:
                case PKind.Splash:
                case PKind.Leaf:
                case PKind.Ember:
                    sb.Fill(MathF.Round(at.X), MathF.Round(at.Y), p.Size, p.Size, p.Color * Math.Min(1, k * 2.5f));
                    break;
                case PKind.Sparkle:
                {
                    var c = p.Color * Math.Min(1, k * 2);
                    int x = (int)at.X, y = (int)at.Y;
                    sb.Fill(x, y - 1, 1, 3, c);
                    sb.Fill(x - 1, y, 3, 1, c);
                    break;
                }
                case PKind.Heart:
                    sb.Draw(Sprites.Heart, new Vector2(MathF.Round(at.X - 3), MathF.Round(at.Y - 3)), Color.White * Math.Min(1, k * 2));
                    break;
                case PKind.Smoke:
                    sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - p.Size * 2), (int)(at.Y - p.Size * 2), (int)(p.Size * 4), (int)(p.Size * 4)),
                        p.Color * (k * 0.55f));
                    break;
                case PKind.Puff:
                {
                    // Pops out, swells a little, then shrinks to nothing.
                    float age = 1 - k, grow = age < 0.25f ? age / 0.25f : 1 - (age - 0.25f) / 0.75f * 0.85f;
                    int i = Math.Clamp((int)MathF.Round(p.Size * grow), 0, Sprites.Puffs.Length - 1);
                    if (grow <= 0.08f) break;
                    int n = Sprites.PuffSize(i);
                    sb.Draw(Sprites.Puffs[i], new Vector2(MathF.Round(at.X - n / 2f), MathF.Round(at.Y - n / 2f)), p.Color * Math.Min(1, k * 3));
                    break;
                }
                case PKind.ItemPop:
                    sb.Draw(Sprites.Icon(p.Item!), new Vector2(MathF.Round(at.X - 8), MathF.Round(at.Y - 12)), Color.White);
                    break;
            }
        }
    }
}
