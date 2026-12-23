using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

public enum PKind { Chunk, Smoke, Sparkle, Heart, ItemPop, Leaf, Splash, Ember, Puff, Pebble, Splinter, Note, Gob, Splat, Drift, Clover }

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

    /// <summary>Adds one, unless Settings asks for fewer (picked-up items and hearts always show).</summary>
    void Add(Particle p)
    {
        if (Settings.Current.Particles == 0 && p.Kind is not (PKind.ItemPop or PKind.Heart or PKind.Clover) && _rng.Next(2) == 0) return;
        _list.Add(p);
    }

    public void Burst(Vector2 at, Color color, int count, float speed = 40, float lift = 50, float size = 2)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            Add(new Particle
            {
                Kind = PKind.Chunk, Pos = at + new Vector2(R(-4, 4), R(-3, 3)),
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * R(speed * 0.3f, speed),
                Z = R(0, 4), VZ = R(lift * 0.5f, lift), Life = R(0.4f, 0.7f), MaxLife = 0.7f,
                Color = Color.Lerp(color, Color.Black, R(0, 0.25f)), Size = size,
            });
        }
    }

    /// <summary>A tall column of spray thrown up by something landing in deep water, falling back in drops.</summary>
    public void Spray(Vector2 at, int count, float power = 1)
    {
        for (int i = 0; i < count; i++)
        {
            float up = R(50, 150) * power;
            Add(new Particle
            {
                Kind = PKind.Splash, Pos = at + new Vector2(R(-4, 4), R(-2, 2)), Vel = new Vector2(R(-28, 28) * power, R(-10, 10)),
                Z = R(2, 8), VZ = up, Life = R(0.6f, 1.0f), MaxLife = 1.0f,
                Color = Color.Lerp(new Color(130, 190, 230), Color.White, R(0.2f, 0.8f)), Size = R(0, 1) < 0.35f ? 2 : 1,
            });
        }
    }

    public void Splash(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Add(new Particle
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
        Add(new Particle
        {
            Kind = PKind.Splash, Pos = from, Vel = (to - from) / flight, Z = height, VZ = vz,
            Life = flight + 0.1f, MaxLife = flight + 0.1f,
            Color = Color.Lerp(new Color(130, 190, 235), Color.White, R(0.15f, 0.65f)), Size = size,
        });
    }

    /// <summary>A spark drifting up from a flame, cooling from yellow to red as it goes.</summary>
    public void Ember(Vector2 at)
    {
        Add(new Particle
        {
            Kind = PKind.Ember, Pos = at + new Vector2(R(-1.5f, 1.5f), 0), Vel = new Vector2(R(-6, 6), R(-26, -14)),
            Life = R(0.5f, 0.9f), MaxLife = 0.9f, Color = new Color(255, 220, 120), Size = 1,
        });
    }

    public void Sparkle(Vector2 at, Color color, int count = 1)
    {
        for (int i = 0; i < count; i++)
            Add(new Particle
            {
                Kind = PKind.Sparkle, Pos = at + new Vector2(R(-6, 6), R(-6, 2)), Vel = new Vector2(0, -6),
                Life = 0.6f, MaxLife = 0.6f, Color = color, Size = 1,
            });
    }

    /// <summary>A mote of light around a waystone traveller: rising as they go, settling as they arrive.</summary>
    public void Mote(Vector2 at, Color color, bool rising)
    {
        Add(new Particle
        {
            Kind = PKind.Sparkle, Pos = at - new Vector2(0, rising ? R(0, 10) : R(30, 60)),
            Vel = new Vector2(R(-5, 5), rising ? R(-60, -30) : R(14, 30)),
            Life = R(0.5f, 0.9f), MaxLife = 0.9f, Color = Color.Lerp(color, Color.White, R(0, 0.5f)), Size = 1,
        });
    }

    public void Hearts(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
            Add(new Particle
            {
                Kind = PKind.Heart, Pos = at + new Vector2(R(-6, 6), R(-2, 2)), Vel = new Vector2(R(-6, 6), R(-22, -14)),
                Life = R(0.9f, 1.3f), MaxLife = 1.3f, Color = Color.White,
            });
    }

    /// <summary>What goes up from somebody who's pleased with the farmer: hearts, or clover leaves from those who are friends and nothing else.</summary>
    public void Fondness(Vector2 at, int count, bool love)
    {
        if (love) Hearts(at, count);
        else for (int i = 0; i < count; i++)
            Add(new Particle
            {
                Kind = PKind.Clover, Pos = at + new Vector2(R(-7, 7), R(-2, 2)), Vel = new Vector2(R(-7, 7), R(-22, -14)),
                Life = R(0.9f, 1.3f), MaxLife = 1.3f, Color = Color.White,
            });
    }

    /// <summary>A note of music that floats up, swaying.</summary>
    public void Note(Vector2 at, Color color) => Add(new Particle
    {
        Kind = PKind.Note, Pos = at + new Vector2(R(-5, 5), 0), Vel = new Vector2(R(-3, 3), R(-16, -11)),
        Life = 1.9f, MaxLife = 1.9f, Color = color, Size = _rng.Next(2),
    });

    public void Smoke(Vector2 at, float strength, Color? tint = null)
    {
        Add(new Particle
        {
            Kind = PKind.Smoke, Pos = at, Vel = new Vector2(R(2, 7), R(-12, -8)), Life = 3f, MaxLife = 3f,
            Color = (tint ?? new Color(220, 220, 228)) * strength, Size = R(3, 4),
        });
    }

    /// <summary>
    /// Cartoon dust: round outlined puffs that pop out, swell and shrink away, tinted (white, earthy, grey).
    /// For landing a jump, a felled tree, a broken rock, the super swing.
    /// </summary>
    public void Puff(Vector2 at, int count, float spread, Color tint, float speed = 18, bool vary = false)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f);
            // Varied dust (from the feet): some puffs darker, some lighter, mostly small.
            var c = !vary ? tint : _rng.Next(3) switch
            {
                0 => Color.Lerp(tint, new Color(120, 100, 80), R(0.25f, 0.5f)),
                1 => Color.Lerp(tint, Color.White, R(0.2f, 0.5f)),
                _ => tint,
            };
            Add(new Particle
            {
                // Dust from the feet sits on the ground at the heels and stays small, so it never hides the legs.
                Kind = PKind.Puff, Pos = at + (vary ? new Vector2(0, 2) : Vector2.Zero) + dir * R(vary ? spread * 0.4f : 0, spread),
                Vel = dir * R(speed * 0.5f, speed) + new Vector2(0, vary ? R(-3, -1) : R(-6, -2)),
                Life = R(0.35f, 0.6f), MaxLife = 0.6f, Color = vary ? c * 0.85f : c, Size = vary ? R(0.4f, 1) * R(0.6f, 2.1f) : R(1, 3.5f),
            });
        }
    }

    /// <summary>Rock chips: little two-tone stones of the rock's colour that fly out, bounce and settle.</summary>
    public void Pebbles(Vector2 at, Color stone, int count, float speed = 55, float lift = 70)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            Add(new Particle
            {
                Kind = PKind.Pebble, Pos = at + new Vector2(R(-4, 4), R(-2, 2)),
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * R(speed * 0.3f, speed),
                Z = R(2, 8), VZ = R(lift * 0.5f, lift), Life = R(0.7f, 1.1f), MaxLife = 1.1f,
                Color = Color.Lerp(stone, _rng.Next(2) == 0 ? Color.Black : Color.White, R(0, 0.3f)), Size = _rng.Next(5) switch { 0 => 3, 1 or 2 => 2, _ => 1 },
            });
        }
    }

    /// <summary>Wood chips (or cut blades of grass): thin slivers that tumble out, bounce and lie.</summary>
    public void Splinters(Vector2 at, Color light, Color dark, int count, float speed = 45, float lift = 60)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            Add(new Particle
            {
                Kind = PKind.Splinter, Pos = at + new Vector2(R(-4, 4), R(-3, 3)),
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * R(speed * 0.3f, speed),
                Z = R(2, 10), VZ = R(lift * 0.5f, lift), Life = R(0.7f, 1.2f), MaxLife = 1.2f,
                Color = Color.Lerp(light, dark, R(0, 1)), Size = _rng.Next(2) + 2,
                Target = new Vector2(R(0, 4), R(-14, 14)), // angle (in eighths of a turn) and how fast it tumbles
            });
        }
    }

    /// <summary>Gobs of something wet flung out all round: they fly in high arcs, go splat where they land, and lie there drying up. They start this high over the spot.</summary>
    public void Gobs(Vector2 at, Color color, int count, float speed = 80, float lift = 110, float lie = 4, float high = 0)
    {
        for (int i = 0; i < count; i++)
        {
            float a = R(0, MathF.Tau);
            Add(new Particle
            {
                Kind = PKind.Gob, Pos = at + new Vector2(R(-8, 8), R(-3, 3)),
                Vel = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f) * R(speed * 0.35f, speed),
                Z = high + R(4, 14), VZ = R(lift * 0.5f, lift), Life = 9, MaxLife = 9,
                Color = Color.Lerp(color, _rng.Next(2) == 0 ? Color.Black : Color.White, R(0, 0.16f)), Size = _rng.Next(4) == 0 ? 3 : 2,
                Target = new Vector2(R(lie * 0.6f, lie), 0), // how long it lies there
            });
        }
    }

    /// <summary>A ring of dust running outwards along the ground.</summary>
    public void Ring(Vector2 at, Color tint, int count, float speed)
    {
        for (int i = 0; i < count * 3; i++)
        {
            float a = R(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f);
            float far = R(0.55f, 1.15f);
            Add(new Particle
            {
                Kind = PKind.Drift, Pos = at + dir * R(8, 16), Vel = dir * speed * 1.7f * far, VZ = R(2, 9),
                Life = R(0.4f, 0.8f), MaxLife = 0.8f, Color = Color.Lerp(tint, Color.White, R(0, 0.25f)), Size = _rng.Next(1, 4),
            });
        }
    }

    /// <summary>Crumbs of soil: tiny dark bits that hop out of the ground.</summary>
    public void Crumbs(Vector2 at, Color soil, int count) => Pebbles(at, soil, count, 30, 45);

    /// <summary>A low puff kicked up by a wheel or hoof, drifting back the way it came.</summary>
    public void Dust(Vector2 at, Color color, float back)
    {
        Add(new Particle
        {
            Kind = PKind.Smoke, Pos = at + new Vector2(R(-2, 2), R(-1, 1)), Vel = new Vector2(back * R(4, 10) + R(-2, 2), R(-7, -3)),
            Life = R(0.6f, 1f), MaxLife = 1f, Color = color * R(0.55f, 0.8f), Size = R(1.5f, 2.5f),
        });
    }

    public void Leaves(Vector2 at, Color color, int count)
    {
        for (int i = 0; i < count; i++)
            Add(new Particle
            {
                Kind = PKind.Leaf, Pos = at + new Vector2(R(-12, 12), R(-30, -8)), Vel = new Vector2(R(-14, 14), R(4, 14)),
                Life = R(1.2f, 2.2f), MaxLife = 2.2f, Color = Color.Lerp(color, Color.White, R(0, 0.2f)), Size = 2,
            });
    }

    /// <summary>An item hops out of the ground and flies to the farmer.</summary>
    public void ItemPop(Vector2 from, string item)
    {
        Add(new Particle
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
                case PKind.Pebble:
                case PKind.Splinter:
                    p.Pos += p.Vel * dt;
                    p.VZ -= 260 * dt;
                    p.Z += p.VZ * dt;
                    if (p.Kind == PKind.Splinter && p.Z > 0) p.Target.X += p.Target.Y * dt;
                    if (p.Z <= 0)
                    {
                        p.Z = 0;
                        // A bounce or two, then it lies where it fell.
                        if (p.VZ < -40) { p.VZ = -p.VZ * 0.35f; p.Vel *= 0.6f; }
                        else { p.VZ = 0; p.Vel *= 0.7f; }
                    }
                    break;
                case PKind.Gob:
                    p.Pos += p.Vel * dt;
                    p.VZ -= 260 * dt;
                    p.Z += p.VZ * dt;
                    if (p.Z > 0) break;
                    p.Z = 0;
                    p.Kind = PKind.Splat;
                    p.Life = p.MaxLife = p.Target.X;
                    break;
                case PKind.Splat:
                    break;
                case PKind.Drift:
                    // Fast at first, then it hangs and settles.
                    p.Pos += p.Vel * dt;
                    p.Vel *= MathF.Pow(0.04f, dt);
                    p.Z += p.VZ * dt;
                    break;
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
                case PKind.Note:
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
                case PKind.Pebble:
                {
                    var c = p.Color * Math.Min(1, k * 3);
                    int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y), n = (int)p.Size;
                    sb.Fill(x, y, n, n, c);
                    if (n >= 2) sb.Fill(x, y, n - 1, 1, Color.Lerp(p.Color, Color.White, 0.35f) * Math.Min(1, k * 3));
                    if (n == 3) sb.Fill(x + 2, y + 1, 1, 2, Color.Lerp(p.Color, Color.Black, 0.3f) * Math.Min(1, k * 3));
                    break;
                }
                case PKind.Gob:
                {
                    int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y), n = (int)p.Size;
                    sb.Fill(x, y, n, n + (p.VZ < -30 ? 1 : 0), p.Color);
                    sb.Fill(x, y, 1, 1, Color.Lerp(p.Color, Color.White, 0.6f));
                    break;
                }
                case PKind.Drift:
                {
                    // A wisp of dust low over the ground: soft, flat, no edge to it.
                    int n = (int)p.Size, x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
                    float a = Math.Min(1, k * 1.6f) * 0.55f;
                    sb.Fill(x - n, y, n * 2 + 1, 1, p.Color * a);
                    if (n > 1) sb.Fill(x - n + 1, y - 1, n * 2 - 1, 1, p.Color * (a * 0.7f));
                    if (n > 2) sb.Fill(x - 1, y - 2, 3, 1, p.Color * (a * 0.45f));
                    break;
                }
                case PKind.Splat:
                {
                    // Flat on the ground, with a shine on it; it shrinks from the edges as it dries.
                    float a = Math.Min(1, k * 2.5f);
                    int n = (int)p.Size + (k > 0.35f ? 1 : 0), x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
                    sb.Fill(x - n + 1, y, n * 2 - 1, 1, Color.Lerp(p.Color, Color.Black, 0.3f) * a);
                    sb.Fill(x - n, y - 1, n * 2 + 1, 1, p.Color * a);
                    if (n > 2) sb.Fill(x - n + 1, y - 2, n * 2 - 1, 1, p.Color * a);
                    sb.Fill(x - 1, y - (n > 2 ? 2 : 1), 1, 1, Color.Lerp(p.Color, Color.White, 0.6f) * a);
                    break;
                }
                case PKind.Splinter:
                {
                    var c = p.Color * Math.Min(1, k * 3);
                    int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y), n = (int)p.Size;
                    int step = ((int)MathF.Floor(p.Target.X) % 4 + 4) % 4;
                    var (dx, dy) = step switch { 0 => (1, 0), 1 => (1, 1), 2 => (0, 1), _ => (1, -1) };
                    for (int d = 0; d < n; d++) sb.Fill(x + dx * d, y + dy * d, 1, 1, d == 0 ? Color.Lerp(p.Color, Color.White, 0.25f) * Math.Min(1, k * 3) : c);
                    break;
                }
                case PKind.Sparkle:
                {
                    var c = p.Color * Math.Min(1, k * 2);
                    int x = (int)at.X, y = (int)at.Y;
                    sb.Fill(x, y - 1, 1, 3, c);
                    sb.Fill(x - 1, y, 3, 1, c);
                    break;
                }
                case PKind.Note:
                {
                    // One with a flag, or two under a beam, dark round the edge so they show on anything.
                    int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
                    float a = Math.Min(1, k * 2.5f);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        var c = pass == 0 ? new Color(52, 32, 40) * (a * 0.8f) : p.Color * a;
                        int g = pass == 0 ? 1 : 0;
                        void Bit(int bx, int by, int bw, int bh) => sb.Fill(x + bx - g, y + by - g, bw + g * 2, bh + g * 2, c);
                        Bit(-1, 2, 2, 2);
                        Bit(1, -3, 1, 6);
                        if (p.Size > 0)
                        {
                            Bit(1, -3, 5, 1);
                            Bit(5, -3, 1, 6);
                            Bit(3, 2, 2, 2);
                        }
                        else Bit(2, -2, 1, 2);
                    }
                    break;
                }
                case PKind.Heart:
                    sb.Draw(Sprites.Heart, new Vector2(MathF.Round(at.X - 3), MathF.Round(at.Y - 3)), Color.White * Math.Min(1, k * 2));
                    break;
                case PKind.Clover:
                    sb.Draw(Sprites.Clover, new Vector2(MathF.Round(at.X - 3), MathF.Round(at.Y - 4)), Color.White * Math.Min(1, k * 2));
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
