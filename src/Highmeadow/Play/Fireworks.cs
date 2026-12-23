using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Fireworks over the village square. A rocket climbs with a tail of sparks and bursts: into a ball, a ring, a willow that
/// hangs and trickles down, or two colours one inside the other. They shine by themselves, over the night, and light up
/// the ground under them for a moment.
/// </summary>
public sealed class Fireworks
{
    enum Sort { Ball, Ring, Willow, Double }
    struct Rocket { public Vector2 P, V; public float Fuse; public Sort Kind; public Color A, B; public float Size; }
    struct Spark { public Vector2 P, V; public float Life, Max, Drag, Fall; public Color C; public bool Trails; }
    struct Flash { public Vector2 P; public float T; public Color C; }

    static readonly Color[] Colours = { Hex(0xFF6A5A), Hex(0xFFC44A), Hex(0x7CE07A), Hex(0x6AB8FF), Hex(0xE08CFF), Hex(0xFFF0C0), Hex(0xFF8AC0) };

    readonly List<Rocket> _rockets = new();
    readonly List<Spark> _sparks = new();
    readonly List<Flash> _flashes = new();
    readonly Random _rng = new();
    float _wait;

    public bool Busy => _rockets.Count > 0 || _sparks.Count > 0;
    /// <summary>How many have burst so far.</summary>
    public int Bursts { get; private set; }

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    /// <param name="on">More of them go up (otherwise only what's in the air finishes).</param>
    /// <param name="ground">Where they're let off, in the world.</param>
    /// <param name="top">The upper edge of the picture, in the world: they burst below it, where they can be seen.</param>
    public void Update(float dt, bool on, Vector2 ground, float top, Action<string, Vector2, float> sound)
    {
        _wait -= dt;
        if (on && _wait <= 0)
        {
            // Now one by itself, now three at once.
            int n = _rng.Next(4) == 0 ? 3 : 1;
            for (int i = 0; i < n; i++) Send(ground + new Vector2(R(-70, 70), R(-4, 4)), Math.Min(ground.Y - 36, Math.Max(ground.Y - 130, top + R(34, 92))));
            _wait = R(0.5f, 1.5f);
            sound("rocket", ground, 0.4f);
        }
        for (int i = _rockets.Count - 1; i >= 0; i--)
        {
            var r = _rockets[i];
            r.Fuse -= dt;
            r.P += r.V * dt;
            r.V.Y += 60 * dt;
            _sparks.Add(new Spark { P = r.P, V = new Vector2(R(-6, 6), R(4, 16)), Life = 0.35f, Max = 0.35f, C = Hex(0xFFC878), Fall = 20 });
            if (r.Fuse > 0) { _rockets[i] = r; continue; }
            _rockets.RemoveAt(i);
            Burst(r);
            sound("firework", r.P, 0.55f);
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Life -= dt;
            if (s.Life <= 0)
            {
                _sparks[i] = _sparks[^1];
                _sparks.RemoveAt(_sparks.Count - 1);
                continue;
            }
            s.V *= MathF.Exp(-s.Drag * dt);
            s.V.Y += s.Fall * dt;
            s.P += s.V * dt;
            _sparks[i] = s;
        }
        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var f = _flashes[i];
            f.T -= dt * 1.8f;
            if (f.T <= 0) _flashes.RemoveAt(i);
            else _flashes[i] = f;
        }
    }

    void Send(Vector2 from, float to)
    {
        float fuse = R(0.85f, 1.1f);
        int a = _rng.Next(Colours.Length);
        _rockets.Add(new Rocket
        {
            P = from, V = new Vector2(R(-14, 14), -(from.Y - to) / fuse - 30 * fuse), Fuse = fuse, Kind = (Sort)_rng.Next(4),
            A = Colours[a], B = Colours[(a + 1 + _rng.Next(Colours.Length - 1)) % Colours.Length], Size = R(0.8f, 1.2f),
        });
    }

    void Burst(Rocket r)
    {
        Bursts++;
        _flashes.Add(new Flash { P = r.P, T = 1, C = r.A });
        void Shell(int n, float speed, Color c, bool even, float life, float fall, bool trails)
        {
            float turn = R(0, 6);
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * MathF.Tau / n, v = speed * r.Size * (even ? 1 : 0.45f + 0.6f * MathF.Sqrt((float)_rng.NextDouble()));
                float l = life * R(0.75f, 1.1f);
                _sparks.Add(new Spark { P = r.P, V = new Vector2(MathF.Cos(a), MathF.Sin(a)) * v, Life = l, Max = l, C = c, Drag = 2.1f, Fall = fall, Trails = trails });
            }
        }
        switch (r.Kind)
        {
            case Sort.Ball: Shell(70, 128, r.A, false, 1.5f, 24, false); break;
            case Sort.Ring: Shell(38, 130, r.A, true, 1.5f, 20, false); Shell(16, 44, r.B, true, 1.2f, 18, false); break;
            case Sort.Willow: Shell(44, 112, Hex(0xFFC050), false, 2.3f, 32, true); break;
            default: Shell(40, 138, r.A, true, 1.5f, 22, false); Shell(34, 78, r.B, false, 1.4f, 20, false); break;
        }
    }

    /// <summary>Drawn over the finished picture, so that neither the night nor the lamps take away their colours.</summary>
    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        // (A colour without its alpha only adds light.)
        static Color Shine(Color c, float a) => new Color(c.R, c.G, c.B, (byte)0) * a;
        foreach (var f in _flashes) Lights.Glow(sb, f.P - cam, 40 + 30 * (1 - f.T), Shine(f.C, 0.4f * f.T));
        foreach (var s in _sparks)
        {
            float k = s.Life / s.Max;
            var at = s.P - cam;
            // White hot at first, then its own colour, and at the end it flickers out.
            var c = Color.Lerp(s.C, Color.White, Math.Clamp((k - 0.86f) * 5, 0, 0.7f)) * Math.Min(1, k * 2.2f);
            if (k < 0.3f && ((int)(s.Life * 40) & 1) == 0) c *= 0.4f;
            int size = k > 0.35f ? 2 : 1;
            if (size == 2) Lights.Glow(sb, at + Vector2.One, 5, Shine(s.C, 0.45f * k));
            sb.Fill(new Rectangle((int)at.X, (int)at.Y, size, size), c);
            var back = at - s.V * (s.Trails ? 0.09f : 0.035f);
            sb.Fill(new Rectangle((int)back.X, (int)back.Y, 1, 1), c * 0.5f);
            if (s.Trails) sb.Fill(new Rectangle((int)((at.X + back.X) / 2), (int)((at.Y + back.Y) / 2), 1, 1), c * 0.7f);
        }
    }

    /// <summary>What they light up below them.</summary>
    public void AddLights(Lights lights, Vector2 cam)
    {
        foreach (var f in _flashes) lights.Add(f.P - cam + new Vector2(0, 40), 130, f.C * (0.55f * f.T));
    }
}
