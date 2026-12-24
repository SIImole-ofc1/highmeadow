using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Things lying on the ground. A dropped stack is tossed out in an arc, bounces off the ground and
/// off walls, slides to a stop and then bobs gently; when the farmer comes near (and a moment has
/// passed, so what was just dropped isn't snatched straight back) it is drawn in and picked up.
/// What the farmer put down themself, and what bounced back to their feet off a wall, stays put
/// until they've stepped away from it.
/// The stacks themselves live in <see cref="World.Drops"/>, so they stay put between visits and
/// saves; only how they move is kept here.
/// </summary>
public sealed class GroundItems
{
    sealed class Body
    {
        public Vector2 V;
        public float Z, VZ, Wait, Pull, Phase, Glint;
        public bool Flying;
        /// <summary>Put down by the farmer, who hasn't stepped away from it yet.</summary>
        public bool Mine;
        /// <summary>The harvest wind has called it: it comes from wherever it lies.</summary>
        public bool Called;
    }

    /// <summary>The harvest wind: everything lying so near comes by itself. Returns how much there was.</summary>
    public int Call(World w, Vector2 to, float range)
    {
        int n = 0;
        foreach (var d in w.Drops)
        {
            if (Vector2.Distance(new Vector2(d.X, d.Y), to) > range) continue;
            var b = BodyOf(d);
            (b.Called, b.Mine, b.Wait) = (true, false, 0);
            n++;
        }
        return n;
    }

    const float Gravity = 330f, PullRange = 22f, TakeRange = 5f;
    readonly Dictionary<GroundDrop, Body> _bodies = new(ReferenceEqualityComparer.Instance);
    readonly Random _rng = new();
    float _time;

    /// <summary>Things that landed this frame (for a little puff of dust), and things picked up.</summary>
    public readonly List<Vector2> Landed = new();

    /// <summary>Sends a fresh drop flying: out along vel (pixels a second), up with a hop.</summary>
    public void Toss(GroundDrop d, Vector2 vel, float wait = 1.1f, bool mine = false)
    {
        _bodies[d] = new Body { V = vel, VZ = 95 + (float)_rng.NextDouble() * 25, Z = 10, Wait = wait, Phase = (float)_rng.NextDouble() * 6, Flying = true, Mine = mine };
    }

    Body BodyOf(GroundDrop d)
    {
        if (!_bodies.TryGetValue(d, out var b))
        {
            b = new Body { Phase = (d.X * 0.37f + d.Y * 0.11f) % 6.28f };
            _bodies[d] = b;
        }
        return b;
    }

    /// <summary>
    /// Moves everything on the ground. Returns the drop picked up this frame and how many were
    /// taken (zero when the bag was full), if any.
    /// </summary>
    public (GroundDrop Drop, int Took, Vector2 At)? Update(float dt, GameState s, Vector2 farmer, bool canPick)
    {
        _time += dt;
        Landed.Clear();
        var w = s.World;
        (GroundDrop, int, Vector2)? got = null;
        for (int i = w.Drops.Count - 1; i >= 0; i--)
        {
            var d = w.Drops[i];
            var b = BodyOf(d);
            b.Wait -= dt;
            b.Glint = Math.Max(0, b.Glint - dt);
            if (b.Glint <= 0 && _rng.NextDouble() < dt * 0.25) b.Glint = 0.5f;

            if (b.Flying)
            {
                b.VZ -= Gravity * dt;
                b.Z += b.VZ * dt;
                // Walls and fences turn it back.
                float nx = d.X + b.V.X * dt, ny = d.Y + b.V.Y * dt;
                if (Solid(w, nx, d.Y)) b.V.X *= -0.45f; else d.X = nx;
                if (Solid(w, d.X, ny)) b.V.Y *= -0.45f; else d.Y = ny;
                if (b.Z <= 0)
                {
                    b.Z = 0;
                    if (b.VZ < -45)
                    {
                        // A bounce, lower each time, and the ground slows it.
                        b.VZ = -b.VZ * 0.4f;
                        b.V *= 0.55f;
                        Landed.Add(new Vector2(d.X, d.Y));
                    }
                    else
                    {
                        b.VZ = 0;
                        b.Flying = false;
                    }
                }
            }
            else if (b.V.LengthSquared() > 1)
            {
                // Sliding to a stop.
                float nx = d.X + b.V.X * dt, ny = d.Y + b.V.Y * dt;
                if (!Solid(w, nx, d.Y)) d.X = nx;
                if (!Solid(w, d.X, ny)) d.Y = ny;
                b.V *= MathF.Max(0, 1 - dt * 7);
            }

            // Drawn in toward the farmer once they're near.
            var at = new Vector2(d.X, d.Y);
            var to = farmer - at;
            float dist = to.Length();
            if (dist >= PullRange && !b.Flying) b.Mine = false;
            if (canPick && !b.Mine && b.Wait <= 0 && (dist < PullRange || b.Called))
            {
                b.Pull = Math.Min(1, b.Pull + dt * 2.5f);
                float step = (50 + 190 * b.Pull) * dt;
                if (dist > 0.01f)
                {
                    var move = to / dist * Math.Min(step, dist);
                    d.X += move.X;
                    d.Y += move.Y;
                }
                b.Flying = false;
                b.Z = Math.Max(0, b.Z - dt * 40);
                if (dist - step < TakeRange && got == null)
                {
                    int took = s.PickUp(d);
                    got = (d, took, at);
                    if (d.Count > 0)
                    {
                        // The bag is full: it hops away and waits a while before trying again.
                        b.Wait = 3f;
                        b.Pull = 0;
                        b.V = dist > 0.01f ? -to / dist * 70 : new Vector2(0, 70);
                        b.VZ = 70;
                        b.Flying = true;
                    }
                    else _bodies.Remove(d);
                }
            }
            else b.Pull = 0;
        }
        if (_bodies.Count > w.Drops.Count + 64) Forget(w);
        return got;
    }

    void Forget(World w)
    {
        var keep = new HashSet<GroundDrop>(w.Drops, ReferenceEqualityComparer.Instance);
        foreach (var d in _bodies.Keys.ToList())
            if (!keep.Contains(d)) _bodies.Remove(d);
    }

    static bool Solid(World w, float x, float y)
    {
        int tx = (int)MathF.Floor(x / World.Tile), ty = (int)MathF.Floor(y / World.Tile);
        return w.IsSolid(tx, ty);
    }

    /// <summary>Everything at rest on the ground: under whatever stands about.</summary>
    public void DrawGround(SpriteBatch sb, World w, Vector2 cam)
    {
        foreach (var d in w.Drops)
            if (BodyOf(d) is { Flying: false, Z: < 1 } b) DrawOne(sb, d, b, cam);
    }

    /// <summary>Everything in the air: over the world.</summary>
    public void DrawAir(SpriteBatch sb, World w, Vector2 cam)
    {
        foreach (var d in w.Drops)
            if (BodyOf(d) is var b && (b.Flying || b.Z >= 1)) DrawOne(sb, d, b, cam);
    }

    void DrawOne(SpriteBatch sb, GroundDrop d, Body b, Vector2 cam)
    {
        float x = d.X - cam.X, y = d.Y - cam.Y;
        if (x < -24 || y < -24 || x > HighmeadowGame.ViewW + 24 || y > HighmeadowGame.ViewH + 24) return;
        // Resting things bob a little, as if catching the light.
        float bob = b.Flying ? 0 : MathF.Round(MathF.Sin(_time * 2.4f + b.Phase) * 1.2f + 1.2f);
        float lift = b.Z + bob;
        // Shadow: smaller and fainter the higher it is.
        float sh = Math.Clamp(1 - lift / 40f, 0.4f, 1);
        int sw = (int)MathF.Round(12 * sh);
        sb.Draw(Gfx.Glow, new Rectangle((int)MathF.Round(x) - sw / 2, (int)MathF.Round(y) - 2, sw, 5), Color.Black * (0.35f * sh));
        var icon = Sprites.Icon(d.Id);
        var at = new Vector2(MathF.Round(x - 8), MathF.Round(y - 14 - lift));
        // More than one: a second one peeking out behind.
        if (d.Count > 1) sb.Draw(icon, at + new Vector2(2, -2), Color.Gray);
        sb.Draw(icon, at, Color.White);
        if (b.Glint > 0)
        {
            float g = MathF.Sin(b.Glint / 0.5f * MathF.PI);
            sb.Fill((int)at.X + 11, (int)at.Y + 2, 1, 3, Color.White * g);
            sb.Fill((int)at.X + 10, (int)at.Y + 3, 3, 1, Color.White * g);
        }
    }
}
