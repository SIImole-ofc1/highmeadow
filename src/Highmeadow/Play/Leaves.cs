using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Leaves that come off the trees and settle on the ground. They see-saw down in the season's colours
/// (gold, orange, red and brown in fall, a few green ones in a summer wind, cherry petals in spring), land and
/// lie where they fell, and the wind keeps moving them: in a gust they skitter along the grass and tumble into
/// the air, and the farmer's feet kick them up when walking through. Old ones fade away after a while.
/// </summary>
public sealed class Leaves
{
    struct Leaf
    {
        public Vector2 Pos, Vel;   // on the ground plane
        public float Z, VZ;        // height above the ground
        public float Age, Life, Phase, Grip;
        public Color Color;
        public bool Down;          // lying on the ground
    }

    readonly List<Leaf> _leaves = new();
    readonly Random _rng = new();
    const int MaxLeaves = 420;
    float _time;

    /// <summary>Sideways wind in pixels a second (negative blows to the left), and how gusty it is (0 calm to 1 a gale).</summary>
    public float Wind, Gustiness;

    public int Count => _leaves.Count;
    public int Lying => _leaves.Count(l => l.Down);

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    public void Clear() => _leaves.Clear();

    /// <summary>A leaf lets go of a tree's crown at <paramref name="crown"/>, high above <paramref name="ground"/>.</summary>
    public void Drop(Vector2 ground, float height, Color color)
    {
        if (_leaves.Count >= MaxLeaves) RemoveOldestLying();
        if (_leaves.Count >= MaxLeaves) return;
        _leaves.Add(new Leaf
        {
            Pos = ground + new Vector2(R(-10, 10), R(-3, 6)), Z = height, VZ = -R(9, 15),
            Vel = new Vector2(R(-4, 4), 0), Life = R(50, 110), Phase = R(0, MathF.Tau), Grip = R(0.25f, 1f), Color = color,
        });
    }

    /// <summary>A burst of leaves from a tree that has just come down.</summary>
    public void Shower(Vector2 at, float spread, int count, Func<Color> color)
    {
        for (int i = 0; i < count; i++)
        {
            if (_leaves.Count >= MaxLeaves) RemoveOldestLying();
            _leaves.Add(new Leaf
            {
                Pos = at + new Vector2(R(-spread, spread), R(-4, 6)), Z = R(4, 22), VZ = R(10, 40),
                Vel = new Vector2(R(-30, 30), R(-6, 6)), Life = R(40, 90), Phase = R(0, MathF.Tau), Grip = R(0.25f, 1f), Color = color(),
            });
        }
    }

    /// <summary>Leaves already lying about a spot, as if they fell over the last few days.</summary>
    public void Scatter(Vector2 at, float spread, int count, Color[] colors)
    {
        for (int i = 0; i < count && _leaves.Count < MaxLeaves; i++)
            _leaves.Add(new Leaf
            {
                Pos = at + new Vector2(R(-spread, spread), R(-spread * 0.4f, spread * 0.5f)), Down = true,
                Life = R(60, 140), Age = R(1, 20), Phase = R(0, MathF.Tau), Grip = R(0.25f, 1f), Color = colors[_rng.Next(colors.Length)],
            });
    }

    void RemoveOldestLying()
    {
        int oldest = -1;
        float most = -1;
        for (int i = 0; i < _leaves.Count; i++)
            if (_leaves[i].Down && _leaves[i].Age > most) { most = _leaves[i].Age; oldest = i; }
        if (oldest >= 0) _leaves.RemoveAt(oldest);
    }

    /// <summary>How hard the wind is blowing at a spot right now: gusts roll across the valley in waves.</summary>
    float GustAt(float x)
    {
        float wave = MathF.Sin(_time * 0.9f - x * 0.012f) * 0.6f + MathF.Sin(_time * 2.3f - x * 0.031f + 1.3f) * 0.4f;
        return Math.Max(0, wave) * (0.25f + 0.75f * Gustiness);
    }

    /// <summary>
    /// Moves every leaf: falling ones see-saw down, lying ones wait for a gust strong enough to shift them,
    /// and anything near the farmer's moving feet gets kicked aside. <paramref name="keep"/> says how far from
    /// the farmer leaves are worth keeping.
    /// </summary>
    public void Update(float dt, Vector2 farmer, Vector2 farmerVel, float keep)
    {
        _time += dt;
        bool walking = farmerVel.LengthSquared() > 100;
        for (int i = _leaves.Count - 1; i >= 0; i--)
        {
            var l = _leaves[i];
            l.Age += dt;
            if (l.Age >= l.Life || MathF.Abs(l.Pos.X - farmer.X) > keep)
            {
                _leaves.RemoveAt(i);
                continue;
            }
            float gust = GustAt(l.Pos.X);
            if (!l.Down)
            {
                // Falling: a see-saw glide, slowed by the air, pushed along by the wind.
                l.VZ = Math.Max(l.VZ - 40 * dt, -14 - 4 * MathF.Sin(l.Phase));
                l.Z += l.VZ * dt;
                float drift = Wind * (0.6f + gust) + MathF.Sin(_time * 3 + l.Phase) * 12;
                l.Vel.X += (drift - l.Vel.X) * Math.Min(1, dt * 2.5f);
                l.Vel.Y *= 1 - Math.Min(1, dt * 2);
                l.Pos += l.Vel * dt;
                if (l.Z <= 0)
                {
                    l.Z = 0;
                    l.VZ = 0;
                    l.Down = true;
                    l.Vel *= 0.3f;
                }
            }
            else
            {
                // On the ground: a gust strong enough for this leaf sends it skittering, and sometimes lifts it.
                float push = MathF.Abs(Wind) / 40f * gust;
                if (push > l.Grip * 0.55f)
                {
                    l.Vel.X += (Wind * (0.8f + gust) - l.Vel.X) * Math.Min(1, dt * 3);
                    l.Vel.Y += MathF.Sin(_time * 5 + l.Phase) * 8 * dt;
                    if (push > l.Grip && _rng.NextDouble() < dt * 1.5f) l.VZ = R(14, 30);
                }
                l.VZ -= 90 * dt;
                l.Z = Math.Max(0, l.Z + l.VZ * dt);
                if (l.Z == 0)
                {
                    l.VZ = Math.Max(0, l.VZ);
                    l.Vel *= 1 - Math.Min(1, dt * 3.5f);
                }
                l.Pos += l.Vel * dt;
            }
            // Kicked up by the farmer's feet.
            if (walking && l.Z < 6 && Vector2.DistanceSquared(l.Pos, farmer) < 64)
            {
                var away = l.Pos - farmer;
                if (away.LengthSquared() < 0.01f) away = new Vector2(R(-1, 1), R(-1, 1));
                away.Normalize();
                l.Vel = away * R(25, 45) + farmerVel * 0.4f;
                l.VZ = R(16, 34);
                l.Down = true;
            }
            _leaves[i] = l;
        }
    }

    /// <summary>The leaves lying on the grass, drawn under everything that stands.</summary>
    public void DrawGround(SpriteBatch sb, Vector2 cam)
    {
        foreach (var l in _leaves)
            if (l.Down && l.Z < 1) DrawLeaf(sb, l, cam);
    }

    /// <summary>Leaves in the air, drawn over the world.</summary>
    public void DrawAir(SpriteBatch sb, Vector2 cam)
    {
        foreach (var l in _leaves)
            if (!l.Down || l.Z >= 1) DrawLeaf(sb, l, cam);
    }

    void DrawLeaf(SpriteBatch sb, Leaf l, Vector2 cam)
    {
        float fade = Math.Min(1, (l.Life - l.Age) / 3f) * Math.Min(1, l.Age * 4);
        int x = (int)MathF.Round(l.Pos.X - cam.X), y = (int)MathF.Round(l.Pos.Y - l.Z - cam.Y);
        if (l.Z >= 1)
        {
            // A shadow below a leaf in the air, and the leaf turning over as it tumbles.
            sb.Fill(x, (int)MathF.Round(l.Pos.Y - cam.Y), 2, 1, Color.Black * (0.18f * fade));
            int turn = (int)((_time * 6 + l.Phase) % 3);
            var c = turn == 1 ? Color.Lerp(l.Color, Color.Black, 0.25f) : l.Color;
            if (turn == 2) sb.Fill(x, y, 1, 2, c * fade);
            else if (turn == 1) sb.Fill(x, y, 2, 1, c * fade);
            else
            {
                sb.Fill(x, y, 2, 1, c * fade);
                sb.Fill(x + 1, y + 1, 2, 1, c * fade);
            }
            return;
        }
        // Lying flat: a little three-pixel leaf, one way or the other, with a darker vein.
        bool flip = l.Phase > MathF.PI;
        sb.Fill(x, y, 2, 1, l.Color * fade);
        sb.Fill(flip ? x - 1 : x + 1, y + 1, 2, 1, l.Color * fade);
        sb.Fill(flip ? x - 1 : x + 2, y + 1, 1, 1, Color.Lerp(l.Color, Color.Black, 0.3f) * fade);
    }
}
