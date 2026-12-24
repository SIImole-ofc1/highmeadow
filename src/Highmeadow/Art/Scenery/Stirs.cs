using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art.Scenery;

/// <summary>What the moving things in a picture are drawn with: small square dabs, soft light, and painted frames.</summary>
public interface IStroke
{
    /// <summary>A block of one colour, this see-through (1 is solid).</summary>
    void Dab(float x, float y, float w, float h, Color c, float a);
    /// <summary>Light added round a point.</summary>
    void Light(float x, float y, float r, Color c, float a);
    /// <summary>A soft puff of smoke or mist.</summary>
    void Puff(float x, float y, float r, Color c, float a);
    /// <summary>One of a stir's painted frames, its top left corner here.</summary>
    void Frame(Frames of, int which, float x, float y, float a);
}

/// <summary>Something that moves in a picture: rain, smoke, a mill's sails.</summary>
public abstract class Stir
{
    /// <summary>The sheet it's right in front of.</summary>
    public int After;
    /// <summary>It slides with the view as much as that sheet does.</summary>
    public float Depth;
    protected float T;

    public virtual void Update(float dt) => T += dt;
    public abstract void Draw(IStroke g);

    protected static float Wave(float t, int seed) => N.V(t, 0.5f, seed);
}

/// <summary>Rain blowing across, in streaks.</summary>
public sealed class Rain : Stir
{
    readonly (float X, float Y, float V, float L, float A)[] _d;
    readonly float _w, _h, _slant;
    readonly Color _c;

    public Rain(Easel e, int count, float slant, uint colour, float fast = 420, float length = 11, float alpha = 0.5f)
    {
        (_w, _h, _slant, _c) = (e.W, e.H, slant, Hex(colour));
        _d = new (float, float, float, float, float)[count];
        for (int i = 0; i < count; i++)
        {
            float near = (float)e.Rng.NextDouble();
            _d[i] = ((float)e.Rng.NextDouble() * (_w + _h), (float)e.Rng.NextDouble() * _h, fast * e.U * (0.7f + 0.6f * near), length * e.U * (0.5f + near), alpha * (0.35f + 0.65f * near));
        }
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _d.Length; i++)
        {
            ref var d = ref _d[i];
            d.Y += d.V * dt;
            d.X -= d.V * _slant * dt;
            if (d.Y - d.L > _h) { d.Y -= _h + d.L * 2; d.X += _h * _slant; }
            if (d.X < -20) d.X += _w + 40 + _h * _slant;
        }
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            if (d.X > _w + d.L) continue;
            // A slanting line, a few pixels straight down at a time.
            float step = Math.Max(2, 1 / Math.Max(0.12f, _slant));
            for (float k = 0; k < d.L; k += step) g.Dab(MathF.Round(d.X + k * _slant), MathF.Round(d.Y - k - step), 1, MathF.Ceiling(step), _c, d.A * (1 - k / d.L * 0.7f));
        }
    }
}

/// <summary>Drops bursting on wet ground: a crown of specks and a ring.</summary>
public sealed class Splash : Stir
{
    readonly (float X, float Y)[] _at;
    readonly (int I, float T)[] _on;
    readonly Random _rng;
    readonly Color _c;

    public Splash(Easel e, IEnumerable<(float X, float Y)> at, int atOnce, uint colour)
    {
        (_at, _rng, _c) = (at.ToArray(), new Random(e.Seed + 5), Hex(colour));
        _on = new (int, float)[_at.Length == 0 ? 0 : atOnce];
        for (int i = 0; i < _on.Length; i++) _on[i] = (_rng.Next(_at.Length), (float)_rng.NextDouble() * 0.4f);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _on.Length; i++)
            if ((_on[i].T += dt) > 0.42f) _on[i] = (_rng.Next(_at.Length), -(float)_rng.NextDouble() * 0.3f);
    }

    public override void Draw(IStroke g)
    {
        foreach (var (i, t) in _on)
        {
            if (t < 0) continue;
            var (x, y) = _at[i];
            float k = t / 0.42f, up = MathF.Sin(k * MathF.PI) * 3;
            g.Dab(x - 1 - k * 2, y - up, 1, 1, _c, 0.8f * (1 - k));
            g.Dab(x + 1 + k * 2, y - up, 1, 1, _c, 0.8f * (1 - k));
            g.Dab(x - k * 3 - 1, y, 2 + k * 6, 1, _c, 0.35f * (1 - k));
        }
    }
}

/// <summary>Snow, petals or leaves coming down, swaying as they go.</summary>
public sealed class Falling : Stir
{
    readonly (float X, float Y, float V, float S, float P, int C)[] _d;
    readonly float _w, _h, _wind;
    readonly Color[] _c;
    readonly float _sway;
    readonly bool _flat;

    public Falling(Easel e, int count, uint[] colours, float fall = 24, float wind = 8, float sway = 9, int most = 2, bool turning = false)
    {
        (_w, _h, _wind, _sway, _flat) = (e.W, e.H, wind * e.U, sway * e.U, turning);
        _c = colours.Select(Hex).ToArray();
        _d = new (float, float, float, float, float, int)[count];
        for (int i = 0; i < count; i++)
        {
            float near = (float)e.Rng.NextDouble();
            _d[i] = ((float)e.Rng.NextDouble() * _w, (float)e.Rng.NextDouble() * _h, fall * e.U * (0.5f + near), near < 0.55f ? 1 : most, (float)e.Rng.NextDouble() * 9, e.Rng.Next(_c.Length));
        }
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _d.Length; i++)
        {
            ref var d = ref _d[i];
            d.Y += d.V * dt;
            d.X += _wind * dt * (0.6f + 0.4f * MathF.Sin(T * 0.4f + d.P));
            if (d.Y > _h + 4) d.Y -= _h + 8;
            if (d.X > _w + 10) d.X -= _w + 20;
            else if (d.X < -10) d.X += _w + 20;
        }
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float x = MathF.Round(d.X + MathF.Sin(T * 1.1f + d.P) * _sway), y = MathF.Round(d.Y);
            // Petals turn over as they fall: broad, then on edge.
            float w = d.S, h = d.S;
            if (_flat) { float s = MathF.Sin(T * 3.4f + d.P * 3); (w, h) = MathF.Abs(s) < 0.4f ? (d.S + 1, 1) : (d.S, d.S); }
            g.Dab(x, y, w, h, _c[d.C], d.S > 1 ? 0.95f : 0.7f);
        }
    }
}

/// <summary>Fireflies: small lights that wander, glow up and go out.</summary>
public sealed class Fireflies : Stir
{
    readonly (float X, float Y, float P, float V)[] _d;
    readonly Color _c, _g;
    readonly float _u, _r;

    public Fireflies(Easel e, int count, float x0, float y0, float x1, float y1, uint colour = 0xFFE98A, uint glow = 0xFFB040, float reach = 7)
    {
        (_c, _g, _u, _r) = (Hex(colour), Hex(glow), e.U, reach * e.U);
        _d = Enumerable.Range(0, count).Select(_ => (x0 + (float)e.Rng.NextDouble() * (x1 - x0), y0 + (float)e.Rng.NextDouble() * (y1 - y0), (float)e.Rng.NextDouble() * 100, 0.5f + (float)e.Rng.NextDouble())).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float t = T * 0.22f * d.V;
            float x = d.X + (Wave(t, (int)(d.P * 77)) - 0.5f) * 70 * _u, y = d.Y + (Wave(t, (int)(d.P * 77) + 3) - 0.5f) * 40 * _u;
            float a = MathF.Pow(Math.Max(0, MathF.Sin(T * (0.7f + d.V * 0.5f) + d.P)), 1.6f);
            if (a < 0.05f) continue;
            g.Light(x, y, _r, _g, a * 0.55f);
            g.Dab(MathF.Round(x), MathF.Round(y), 1, 1, _c, a);
        }
    }
}

/// <summary>Dust in a beam of light, drifting and catching the sun.</summary>
public sealed class Motes : Stir
{
    readonly (float X, float Y, float P, float V)[] _d;
    readonly Func<float, float, float> _lit;
    readonly Color _c;
    readonly float _x0, _y0, _x1, _y1;

    public Motes(Easel e, int count, float x0, float y0, float x1, float y1, Func<float, float, float> lit, uint colour = 0xFFF0C0)
    {
        (_x0, _y0, _x1, _y1, _lit, _c) = (x0, y0, x1, y1, lit, Hex(colour));
        _d = Enumerable.Range(0, count).Select(_ => (x0 + (float)e.Rng.NextDouble() * (x1 - x0), y0 + (float)e.Rng.NextDouble() * (y1 - y0), (float)e.Rng.NextDouble() * 100, 0.5f + (float)e.Rng.NextDouble())).ToArray();
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _d.Length; i++)
        {
            ref var d = ref _d[i];
            d.X += (MathF.Sin(T * 0.3f + d.P) * 4 + 1.5f) * d.V * dt;
            d.Y += (MathF.Cos(T * 0.23f + d.P * 2) * 3 - 1.2f) * d.V * dt;
            if (d.X > _x1) d.X = _x0; else if (d.X < _x0) d.X = _x1;
            if (d.Y < _y0) d.Y = _y1; else if (d.Y > _y1) d.Y = _y0;
        }
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float a = _lit(d.X, d.Y);
            if (a <= 0.02f) continue;
            a *= 0.35f + 0.65f * MathF.Pow(MathF.Max(0, MathF.Sin(T * 1.3f * d.V + d.P)), 2);
            g.Dab(MathF.Round(d.X), MathF.Round(d.Y), 1, 1, _c, a);
        }
    }
}

/// <summary>Sparks going up from a fire (or flying off an anvil in bursts).</summary>
public sealed class Sparks : Stir
{
    struct Bit { public float X, Y, Vx, Vy, Life, All; }
    readonly Bit[] _b;
    readonly Random _rng;
    readonly float _x, _y, _wide, _u, _rate, _burst;
    readonly Color[] _c;
    float _next, _wait;

    /// <summary>burst 0 for a steady stream, or the seconds between two showers of sparks.</summary>
    public Sparks(Easel e, float x, float y, float wide, int most, float rate, float burst = 0, params uint[] colours)
    {
        (_x, _y, _wide, _u, _rate, _burst, _rng) = (x, y, wide, e.U, rate, burst, new Random(e.Seed + 11));
        _b = new Bit[most];
        _c = (colours.Length > 0 ? colours : new uint[] { 0xFFF2B0, 0xFFC04A, 0xFF7A2A, 0xB03A1E }).Select(Hex).ToArray();
        _wait = burst;
    }

    /// <summary>The time since the last shower, for whatever strikes them.</summary>
    public float Since => _burst <= 0 ? 0 : _burst - _wait;

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _b.Length; i++)
        {
            ref var b = ref _b[i];
            if (b.Life <= 0) continue;
            b.Life -= dt;
            b.X += (b.Vx + (_burst > 0 ? 0 : MathF.Sin(T * 3 + i) * 9 * _u)) * dt;
            b.Y += b.Vy * dt;
            if (_burst > 0) b.Vy += 240 * _u * dt; else b.Vy *= 1 - 0.4f * dt;
        }
        if (_burst > 0)
        {
            if ((_wait -= dt) > 0) return;
            _wait = _burst;
            for (int i = 0; i < _b.Length; i++)
            {
                float a = -MathF.PI * (0.08f + 0.84f * (float)_rng.NextDouble()), v = (50 + 120 * (float)_rng.NextDouble()) * _u, l = 0.3f + 0.6f * (float)_rng.NextDouble();
                _b[i] = new Bit { X = _x, Y = _y, Vx = MathF.Cos(a) * v, Vy = MathF.Sin(a) * v, Life = l, All = l };
            }
            return;
        }
        for (_next += dt * _rate; _next >= 1; _next--)
        {
            int i = Array.FindIndex(_b, b => b.Life <= 0);
            if (i < 0) break;
            float l = 0.9f + 1.8f * (float)_rng.NextDouble();
            _b[i] = new Bit { X = _x + ((float)_rng.NextDouble() - 0.5f) * _wide, Y = _y, Vx = ((float)_rng.NextDouble() - 0.4f) * 14 * _u, Vy = -(22 + 42 * (float)_rng.NextDouble()) * _u, Life = l, All = l };
        }
    }

    public override void Draw(IStroke g)
    {
        foreach (var b in _b)
        {
            if (b.Life <= 0) continue;
            float k = 1 - b.Life / b.All;
            var c = _c[Math.Min(_c.Length - 1, (int)(k * _c.Length))];
            g.Light(b.X, b.Y, 4 * _u, c, 0.25f * (1 - k));
            g.Dab(MathF.Round(b.X), MathF.Round(b.Y), 1, 1, c, Math.Min(1, (1 - k) * 2));
        }
    }
}

/// <summary>Smoke or steam rising from a point, spreading and thinning out.</summary>
public sealed class Smoke : Stir
{
    readonly float _x, _y, _up, _wind, _r0, _r1, _a;
    readonly Color _c;
    readonly int _n;

    public Smoke(Easel e, float x, float y, uint colour, float rise = 70, float wind = 26, float from = 2, float to = 11, float alpha = 0.3f, int puffs = 14)
        => (_x, _y, _up, _wind, _r0, _r1, _a, _c, _n) = (x, y, rise * e.U, wind * e.U, from * e.U, to * e.U, alpha, Hex(colour), puffs);

    public override void Draw(IStroke g)
    {
        for (int i = 0; i < _n; i++)
        {
            float k = (T * 0.11f + i / (float)_n) % 1;
            float x = _x + MathF.Pow(k, 1.4f) * _wind + MathF.Sin(k * 7 + i * 1.7f + T * 0.5f) * 3 * k * _r1 * 0.2f, y = _y - k * _up;
            g.Puff(x, y, _r0 + (_r1 - _r0) * k, _c, _a * MathF.Min(1, k * 8) * (1 - k));
        }
    }
}

/// <summary>Lamplight or firelight that's never quite still.</summary>
public sealed class Flicker : Stir
{
    readonly (float X, float Y, float R)[] _at;
    readonly Color _c;
    readonly float _a, _wild, _speed;

    public Flicker(IEnumerable<(float X, float Y, float R)> at, uint colour, float alpha = 0.3f, float wild = 0.35f, float speed = 6)
        => (_at, _c, _a, _wild, _speed) = (at.ToArray(), Hex(colour), alpha, wild, speed);

    public override void Draw(IStroke g)
    {
        for (int i = 0; i < _at.Length; i++)
        {
            var (x, y, r) = _at[i];
            float v = Wave(T * _speed, i * 31 + 7) * 0.6f + Wave(T * _speed * 2.7f, i * 31 + 9) * 0.4f;
            g.Light(x, y, r * (0.94f + 0.12f * v), _c, _a * (1 - _wild + _wild * 2 * v));
        }
    }
}

/// <summary>Points that sparkle now and then: stars, wet stones, sun on water (long ones for ripples).</summary>
public sealed class Glitter : Stir
{
    readonly (float X, float Y, float P, float V, float L)[] _d;
    readonly Color _c;
    readonly float _a, _sharp;

    public Glitter(Easel e, IEnumerable<(float X, float Y)> at, uint colour, float alpha = 0.9f, float speed = 1, float length = 1, float sharp = 6)
    {
        (_c, _a, _sharp) = (Hex(colour), alpha, sharp);
        _d = at.Select(p => (p.X, p.Y, (float)e.Rng.NextDouble() * 60, speed * (0.6f + 0.8f * (float)e.Rng.NextDouble()), MathF.Max(1, MathF.Round(length * (0.4f + (float)e.Rng.NextDouble()))))).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float a = MathF.Pow(MathF.Max(0, MathF.Sin(T * d.V * 2 + d.P)), _sharp) * _a;
            if (a > 0.04f) g.Dab(d.X, d.Y, d.L, 1, _c, a);
        }
    }
}

/// <summary>Birds circling or crossing far off, beating their wings now and then.</summary>
public sealed class Birds : Stir
{
    readonly (float X, float Y, float R, float P, float V)[] _d;
    readonly Color _c;
    readonly float _u;
    readonly bool _across;
    readonly float _w;

    public Birds(Easel e, int count, float x, float y, float spread, uint colour, bool across = false)
    {
        (_c, _u, _across, _w) = (Hex(colour), e.U, across, e.W);
        _d = Enumerable.Range(0, count).Select(i => (x + ((float)e.Rng.NextDouble() - 0.5f) * spread, y + ((float)e.Rng.NextDouble() - 0.5f) * spread * 0.4f, (8 + 26 * (float)e.Rng.NextDouble()) * e.U, (float)e.Rng.NextDouble() * 20, 0.7f + 0.6f * (float)e.Rng.NextDouble())).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float x, y;
            if (_across) { x = (d.X + T * 11 * _u * d.V) % (_w + 30) - 10; y = d.Y + MathF.Sin(T * 0.4f + d.P) * 5 * _u; }
            else { float a = T * 0.35f * d.V + d.P; x = d.X + MathF.Cos(a) * d.R * 2.2f; y = d.Y + MathF.Sin(a) * d.R * 0.6f; }
            // A few beats, then a glide.
            float beat = Wave(T * 0.6f, (int)(d.P * 9)) > 0.45f ? MathF.Sin(T * 11 * d.V + d.P) : 0.25f;
            int up = beat > 0.4f ? -1 : beat < -0.4f ? 1 : 0;
            x = MathF.Round(x); y = MathF.Round(y);
            g.Dab(x, y, 1, 1, _c, 1);
            g.Dab(x - 1, y + (up == 0 ? 0 : up), 1, 1, _c, 1); g.Dab(x + 1, y + (up == 0 ? 0 : up), 1, 1, _c, 1);
            g.Dab(x - 2, y + up * 2 - (up == 0 ? 1 : 0), 1, 1, _c, 0.9f); g.Dab(x + 2, y + up * 2 - (up == 0 ? 1 : 0), 1, 1, _c, 0.9f);
        }
    }
}

/// <summary>Distant lightning: now and then the clouds light up from inside, twice in a row.</summary>
public sealed class Lightning : Stir
{
    readonly float _x, _y, _r;
    readonly Color _c;
    readonly Random _rng;
    float _wait, _flash;
    float _ax, _ay;

    public Lightning(Easel e, float x, float y, float reach, uint colour, float first = 3)
    {
        (_x, _y, _r, _c, _rng, _wait) = (x, y, reach, Hex(colour), new Random(e.Seed + 3), first);
        (_ax, _ay) = (x, y);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        _flash = Math.Max(0, _flash - dt);
        if ((_wait -= dt) > 0) return;
        _wait = 4 + (float)_rng.NextDouble() * 7;
        _flash = 0.55f;
        (_ax, _ay) = (_x + ((float)_rng.NextDouble() - 0.5f) * _r * 1.6f, _y + ((float)_rng.NextDouble() - 0.5f) * _r * 0.3f);
    }

    public override void Draw(IStroke g)
    {
        if (_flash <= 0) return;
        float k = 1 - _flash / 0.55f;
        float a = k < 0.16f ? 1 : k < 0.3f ? 0.15f : k < 0.46f ? 0.8f : 0.8f * (1 - k) / 0.54f;
        g.Light(_ax, _ay, _r, _c, a * 0.75f);
        g.Light(_ax, _ay, _r * 0.45f, _c, a * 0.6f);
    }
}

/// <summary>Mist sliding by in long banks.</summary>
public sealed class MistBanks : Stir
{
    readonly (float X, float Y, float R, float V, float A)[] _d;
    readonly Color _c;
    readonly float _w;

    public MistBanks(Easel e, int count, float y0, float y1, uint colour, float alpha = 0.16f, float speed = 5, float size = 40)
    {
        (_c, _w) = (Hex(colour), e.W);
        _d = Enumerable.Range(0, count).Select(_ => ((float)e.Rng.NextDouble() * (e.W + 160), y0 + (float)e.Rng.NextDouble() * (y1 - y0), size * e.U * (0.6f + 0.8f * (float)e.Rng.NextDouble()), speed * e.U * (0.5f + (float)e.Rng.NextDouble()), alpha * (0.5f + 0.5f * (float)e.Rng.NextDouble()))).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float x = (d.X + T * d.V) % (_w + 160) - 80;
            for (int k = -1; k <= 1; k++) g.Puff(x + k * d.R * 0.9f, d.Y + MathF.Sin(T * 0.2f + d.X + k) * 2, d.R * (k == 0 ? 1 : 0.7f), _c, d.A);
        }
    }
}

/// <summary>A fire: tongues of flame that lick up, narrow and go out, in four flat colours.</summary>
public sealed class Flames : Stir
{
    readonly float _x, _y, _w, _h;
    readonly int _seed;
    readonly Color[] _c;

    public Flames(Easel e, float x, float y, float wide, float high, int seed, params uint[] colours)
        => (_x, _y, _w, _h, _seed, _c) = (x, y, wide, high, seed, (colours.Length > 0 ? colours : new uint[] { 0xC83A14, 0xFF7A1E, 0xFFBE3C, 0xFFF2A8 }).Select(Hex).ToArray());

    public override void Draw(IStroke g)
    {
        // Column by column: how high the fire stands there just now, each colour lower than the one outside it.
        for (int i = 0; i < _w; i++)
        {
            float u = i / _w * 2 - 1, body = MathF.Pow(Math.Max(0, 1 - u * u), 0.6f);
            float lick = N.F(i / 6.5f + MathF.Sin(T * 1.3f) * 0.4f, T * 2.6f, _seed, 3), tip = N.V(i / 2.6f, T * 5.2f, _seed + 3);
            float top = _h * body * (0.16f + 1.15f * MathF.Pow(lick, 1.7f) + 0.16f * tip);
            for (int c = 0; c < _c.Length; c++)
            {
                float h = MathF.Round(top * (1 - c * 0.24f) - c * 1.4f);
                if (h > 0) g.Dab(MathF.Round(_x - _w / 2 + i), MathF.Round(_y - h), 1, h, _c[c], c == 0 ? 0.8f : 0.94f);
            }
        }
    }
}

/// <summary>Painted frames shown one after another: sails, flags, a flame, a cat's tail.</summary>
public sealed class Frames : Stir
{
    public readonly int W, H;
    public readonly Color[][] Px;
    readonly float _x, _y, _fps;
    readonly int[]? _order;
    /// <summary>Which frame to show, if something else decides.</summary>
    public Func<float, int>? Which;
    /// <summary>What it is, for whoever shows the picture and wants to find it.</summary>
    public string Tag = "";
    /// <summary>Where it has got to by a time, if it doesn't stay in its place: a balloon, say.</summary>
    public Func<float, System.Numerics.Vector2>? Drift;

    public Frames(float x, float y, int w, int h, Color[][] px, float fps, int[]? order = null)
        => (_x, _y, W, H, Px, _fps, _order) = (MathF.Round(x), MathF.Round(y), w, h, px, fps, order);

    public override void Draw(IStroke g)
    {
        int n = _order?.Length ?? Px.Length, i = (int)(T * _fps) % n;
        var off = Drift?.Invoke(T) ?? default;
        g.Frame(this, Which?.Invoke(T) ?? (_order != null ? _order[i] : i), _x + MathF.Round(off.X), _y + MathF.Round(off.Y), 1);
    }
}

/// <summary>Northern lights: rays that brighten and fade along a curtain, so that it seems to wave.</summary>
public sealed class Veils : Stir
{
    readonly (float X, float Foot, float Tall)[] _at;
    readonly Color _c;
    readonly float _w;

    public Veils(Easel e, IEnumerable<(float X, float Foot, float Tall)> at, uint colour) => (_at, _c, _w) = (at.ToArray(), Hex(colour), Math.Max(3, (int)(4 * e.U)));

    public override void Draw(IStroke g)
    {
        foreach (var (x, foot, tall) in _at)
        {
            float a = Wave(T * 0.5f + x * 0.021f, 5) * Wave(T * 0.23f - x * 0.008f, 11);
            a = Math.Max(0, a - 0.24f) * 0.42f;
            if (a < 0.02f) continue;
            for (int i = 0; i < 4; i++) g.Dab(x, foot - tall * 0.7f * (i + 1) / 4, _w, tall * 0.7f / 4, _c, a * (1 - i * 0.24f));
        }
    }
}

/// <summary>The light of a lighthouse going round: one beam to either side, and a flash when it looks at us.</summary>
public sealed class Beacon : Stir
{
    readonly float _x, _y, _reach, _u;
    readonly Color _c;

    public Beacon(Easel e, float x, float y, float reach, uint colour) => (_x, _y, _reach, _u, _c) = (x, y, reach, e.U, Hex(colour));

    public override void Draw(IStroke g)
    {
        float turn = T * 0.55f, side = MathF.Cos(turn), to = MathF.Sin(turn);
        for (int s = -1; s <= 1; s += 2)
        {
            float far = _reach * MathF.Abs(side), way = MathF.Sign(side) * s, near = 1 + to * s * 0.6f;
            for (float d = 7 * _u; d < far; d += 5 * _u)
            {
                float t = d / _reach;
                g.Light(_x + way * d, _y + d * 0.035f * to * s, (4.5f + 30 * t * near) * _u, _c, 0.13f * (1 - t) * (0.7f + 0.3f * near));
            }
        }
        g.Light(_x, _y, 26 * _u, _c, 0.45f);
        g.Light(_x, _y, 90 * _u, _c, 0.5f * MathF.Pow(MathF.Abs(to), 14));
    }
}

/// <summary>Paper lanterns going up into the night, one after another, rocking as they rise.</summary>
public sealed class Lanterns : Stir
{
    readonly (float X, float P, float Size, float V)[] _d;
    readonly float _from, _to, _u;
    static readonly Color Paper = Hex(0xF08830), Heart = Hex(0xFFE498), Rim = Hex(0xA84018), Glow = Hex(0xFF9030);

    public Lanterns(Easel e, int count, float from, float to, float small, float big, float x0 = -0.02f, float x1 = 1.02f)
    {
        (_from, _to, _u) = (from, to, e.U);
        _d = Enumerable.Range(0, count).Select(i => (e.X(x0 + (x1 - x0) * (float)e.Rng.NextDouble()), (i + 0.7f * (float)e.Rng.NextDouble()) / count, (small + (big - small) * (float)e.Rng.NextDouble()) * e.U, 0.010f + 0.010f * (float)e.Rng.NextDouble())).OrderBy(d => d.Item3).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float k = (T * d.V + d.P) % 1, y = _from + (_to - _from) * k, x = d.X + MathF.Sin(T * 0.35f + d.P * 40) * 7 * _u + k * 26 * _u;
            float a = Math.Min(1, k * 9) * Math.Min(1, (1 - k) * 6), s = d.Size * (1 - 0.35f * k), burn = 0.85f + 0.3f * (Wave(T * 3, (int)(d.P * 999)) - 0.5f);
            if (a <= 0) continue;
            g.Light(x, y, s * 3.6f, Glow, 0.34f * a * burn);
            float w = MathF.Max(1, MathF.Round(s)), h = MathF.Max(2, MathF.Round(s * 1.35f)), l = MathF.Round(x - w / 2), t = MathF.Round(y - h / 2);
            g.Dab(l, t, w, h, Paper, a);
            if (w < 3) { g.Dab(l, t + h - 1, w, 1, Heart, a); continue; }
            g.Dab(l + 1, t + MathF.Round(h * 0.4f), w - 2, h - MathF.Round(h * 0.4f) - 1, Heart, a * burn);
            g.Dab(l + 1, t - 1, w - 2, 1, Paper, a);
            g.Dab(l, t + h - 1, w, 1, Rim, a);
        }
    }
}

/// <summary>Rings spreading on still water where a drop fell or a fish came up.</summary>
public sealed class Rings : Stir
{
    readonly (float X, float Y, float P, float R)[] _d;
    readonly Color _c;
    readonly float _every;

    public Rings(Easel e, IEnumerable<(float X, float Y, float R)> at, uint colour, float every = 4)
        => (_c, _every, _d) = (Hex(colour), every, at.Select(p => (p.X, p.Y, (float)e.Rng.NextDouble(), p.R)).ToArray());

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float k = (T / _every + d.P) % 1;
            if (k > 0.62f) continue;
            float r = d.R * k / 0.62f, a = (1 - k / 0.62f) * 0.8f;
            for (float w = 0; w < MathF.Tau; w += 1.1f / MathF.Max(1.5f, r))
                g.Dab(MathF.Round(d.X + MathF.Cos(w) * r), MathF.Round(d.Y + MathF.Sin(w) * r * 0.28f), 1, 1, _c, a * (MathF.Sin(w) > 0 ? 1 : 0.5f));
        }
    }
}

/// <summary>Water falling: bright streaks running down between two lines, and spray at the foot.</summary>
public sealed class Fall : Stir
{
    readonly (float U, float P, float V, float L)[] _d;
    readonly float _x, _w0, _w1, _y0, _y1, _u;
    readonly Color _c;

    public Fall(Easel e, float x, float y0, float y1, float wide0, float wide1, uint colour = 0xFFFFFF, int count = 0)
    {
        (_x, _y0, _y1, _w0, _w1, _u, _c) = (x, y0, y1, wide0, wide1, e.U, Hex(colour));
        int n = count > 0 ? count : (int)((wide0 + wide1) * 1.6f) + 6;
        _d = Enumerable.Range(0, n).Select(_ => ((float)e.Rng.NextDouble() * 2 - 1, (float)e.Rng.NextDouble(), 0.7f + 0.6f * (float)e.Rng.NextDouble(), (3 + 8 * (float)e.Rng.NextDouble()) * e.U)).ToArray();
    }

    public override void Draw(IStroke g)
    {
        float h = _y1 - _y0;
        foreach (var d in _d)
        {
            float k = (d.P + T * d.V * 95 * _u / h) % 1;
            float w = _w0 + (_w1 - _w0) * k;
            g.Dab(MathF.Round(_x + d.U * w / 2), MathF.Round(_y0 + k * h), 1, MathF.Min(d.L, _y1 - _y0 - k * h), _c, 0.6f * (1 - k * 0.4f));
        }
        for (int i = 0; i < 5; i++)
        {
            float k = (T * 0.5f + i / 5f) % 1;
            g.Puff(_x + (i - 2) * _w1 * 0.3f, _y1 - k * 9 * _u, (3 + k * 7) * _u, _c, 0.3f * (1 - k));
        }
    }
}

/// <summary>A shooting star, now and then.</summary>
public sealed class Shooting : Stir
{
    readonly float _w, _h, _u;
    readonly Color _c;
    readonly Random _rng;
    float _wait = 2.5f, _t = -1;
    float _x, _y, _dx, _dy;

    public Shooting(Easel e, float w, float h, uint colour, int which = 0) => (_w, _h, _u, _c, _rng) = (w, h, e.U, Hex(colour), new Random(e.Seed + 17 + which));

    public override void Update(float dt)
    {
        base.Update(dt);
        if (_t >= 0) { if ((_t += dt * 1.7f) > 1) (_t, _wait) = (-1, 5 + (float)_rng.NextDouble() * 8); return; }
        if ((_wait -= dt) > 0) return;
        float a = 0.3f + (float)_rng.NextDouble() * 0.5f, way = _rng.Next(2) == 0 ? 1 : -1;
        (_t, _x, _y, _dx, _dy) = (0, _w * (0.2f + 0.6f * (float)_rng.NextDouble()), _h * 0.7f * (float)_rng.NextDouble(), MathF.Cos(a) * way, MathF.Sin(a));
    }

    public override void Draw(IStroke g)
    {
        if (_t < 0) return;
        float far = _t * 170 * _u;
        for (int i = 0; i < 46 * _u; i++)
        {
            float k = i / (46 * _u), d = far - i;
            if (d < 0) break;
            g.Dab(MathF.Round(_x + _dx * d), MathF.Round(_y + _dy * d), 1, 1, _c, (1 - k) * MathF.Sin(_t * MathF.PI));
        }
    }
}

/// <summary>Little flags on a line between two poles, fluttering.</summary>
public sealed class Bunting : Stir
{
    readonly float _x0, _y0, _x1, _y1, _sag, _size;
    readonly int _n;
    readonly Color[] _c, _d;

    public Bunting(Easel e, float x0, float y0, float x1, float y1, float sag, int flags, float size, params uint[] colours)
        => (_x0, _y0, _x1, _y1, _sag, _n, _size, _c, _d) = (x0, y0, x1, y1, sag, flags, size, colours.Select(Hex).ToArray(), colours.Select(c => Hex(c).Mix(Hex(0x2A2A54), 0.34f)).ToArray());

    (float X, float Y) At(float t) => (_x0 + (_x1 - _x0) * t, _y0 + (_y1 - _y0) * t + _sag * 4 * t * (1 - t) * (1 + 0.1f * MathF.Sin(T * 1.7f + t * 2)));

    public override void Draw(IStroke g)
    {
        for (float t = 0; t < 1; t += 1 / MathF.Abs(_x1 - _x0)) { var (x, y) = At(t); g.Dab(MathF.Round(x), MathF.Round(y), 1, 1, Hex(0x3A3450), 1); }
        for (int i = 0; i < _n; i++)
        {
            var (x, y) = At((i + 0.7f) / _n);
            // A square of cloth hanging from the line, lifting in the wind.
            for (int q = 0; q < _size; q++)
            {
                float lift = q / _size, w = MathF.Sin(T * 6 + i * 1.3f - lift * 3) * lift;
                for (int a = 0; a < _size * 0.8f; a++) g.Dab(MathF.Round(x + a + lift * _size * 0.5f + w * 2), MathF.Round(y + 1 + q * (0.86f - 0.12f * w)), 1, 1, (w + MathF.Sin(a * 0.6f + T * 5) * 0.2f > 0.1f ? _c : _d)[i % _c.Length], 1);
            }
        }
    }
}

/// <summary>A fork of lightning far away: there for an instant, twice.</summary>
public sealed class Bolt : Stir
{
    readonly float _x, _y0, _y1, _u;
    readonly Color _c;
    readonly Random _rng;
    readonly List<(float X, float Y, float A)> _line = new();
    float _wait = 1.2f, _on;

    public Bolt(Easel e, float x, float y0, float y1, uint colour) => (_x, _y0, _y1, _u, _c, _rng) = (x, y0, y1, e.U, Hex(colour), new Random(e.Seed + 23));

    void Grow(float x, float y, float to, float a, int deep)
    {
        float lean = 0;
        while (y < to)
        {
            _line.Add((x, y, a));
            y++;
            if (_rng.NextDouble() < 0.16) lean = ((float)_rng.NextDouble() - 0.5f) * 3.4f;
            x += lean;
            if (deep < 2 && _rng.NextDouble() < 0.035) Grow(x, y, y + (to - y) * (0.2f + 0.4f * (float)_rng.NextDouble()), a * 0.55f, deep + 1);
        }
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        _on = Math.Max(0, _on - dt);
        if ((_wait -= dt) > 0) return;
        _wait = 5 + (float)_rng.NextDouble() * 6;
        _on = 0.42f;
        _line.Clear();
        Grow(_x + ((float)_rng.NextDouble() - 0.5f) * 90 * _u, _y0, _y1, 1, 0);
    }

    public override void Draw(IStroke g)
    {
        if (_on <= 0) return;
        float k = 1 - _on / 0.42f, a = k < 0.2f ? 1 : k < 0.36f ? 0.1f : k < 0.55f ? 0.9f : (1 - k) * 1.4f;
        foreach (var (x, y, b) in _line) g.Dab(MathF.Round(x), MathF.Round(y), b > 0.9f ? 2 : 1, 1, _c, Math.Min(1, a * b));
        if (_line.Count > 0) g.Light(_line[0].X, _line[0].Y, 70 * _u, _c, a * 0.5f);
    }
}

/// <summary>Raindrops on a window pane: they sit, grow, and run down in jerks, leaving a trail.</summary>
public sealed class Drops : Stir
{
    struct One { public float X, Y, V, Hold, Size; }
    readonly One[] _d;
    readonly float _x0, _y0, _x1, _y1;
    readonly Color _c;
    readonly Random _rng;
    readonly Func<float, float, bool> _pane;

    public Drops(Easel e, int count, float x0, float y0, float x1, float y1, uint colour, Func<float, float, bool> pane)
    {
        (_x0, _y0, _x1, _y1, _c, _rng, _pane) = (x0, y0, x1, y1, Hex(colour), new Random(e.Seed + 41), pane);
        _d = new One[count];
        for (int i = 0; i < count; i++) { _d[i] = Fresh(); _d[i].Y = y0 + (y1 - y0) * (float)_rng.NextDouble(); }
    }

    One Fresh() => new() { X = _x0 + (_x1 - _x0) * (float)_rng.NextDouble(), Y = _y0 + (_y1 - _y0) * 0.6f * (float)_rng.NextDouble(), Hold = (float)_rng.NextDouble() * 5, Size = _rng.NextDouble() < 0.3 ? 2 : 1 };

    public override void Update(float dt)
    {
        base.Update(dt);
        for (int i = 0; i < _d.Length; i++)
        {
            ref var d = ref _d[i];
            if (d.Hold > 0) { if ((d.Hold -= dt) <= 0) d.V = 10 + 40 * (float)_rng.NextDouble(); continue; }
            d.Y += d.V * dt;
            if (_rng.NextDouble() < dt * 2.4) d.Hold = 0.2f + (float)_rng.NextDouble() * 1.6f;
            if (_rng.NextDouble() < dt * 3) d.X += _rng.Next(3) - 1;
            if (d.Y > _y1) d = Fresh();
        }
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float x = MathF.Round(d.X), y = MathF.Round(d.Y);
            if (!_pane(x, y)) continue;
            g.Dab(x, y, d.Size, d.Size, _c, 0.75f);
            g.Dab(x, y + d.Size, d.Size, 1, Hex(0x2C4454), 0.35f);
            if (d.Hold <= 0) for (int q = 1; q < 9; q++) if (_pane(x, y - q)) g.Dab(x, y - q, 1, 1, _c, 0.3f * (1 - q / 9f));
        }
    }
}

/// <summary>Fireworks: one after another climbs, opens and rains down, and the water below has them too.</summary>
public sealed class Fireworks : Stir
{
    const float Life = 4.4f, Climb = 0.9f;
    readonly float _x0, _x1, _y0, _y1, _from, _size, _sea, _u;
    readonly int _n, _seed;
    readonly Color[] _c;

    /// <param name="sea">Where the water begins (they're mirrored below it); 0: there's none.</param>
    public Fireworks(Easel e, int atOnce, float x0, float x1, float y0, float y1, float from, float size, float sea, params uint[] colours)
        => (_n, _x0, _x1, _y0, _y1, _from, _size, _sea, _u, _seed, _c) = (atOnce, x0, x1, y0, y1, from, size, sea, e.U, e.Seed + 31, colours.Select(Hex).ToArray());

    public override void Draw(IStroke g)
    {
        float px = MathF.Max(1, MathF.Round(_u * 0.8f));
        for (int i = 0; i < _n; i++)
        {
            float at = T / Life + i / (float)_n;
            int turn = (int)at, id = turn * 31 + i, kind = (int)(N.H(id, 5, _seed) * 3);
            float t = (at - turn) * Life, x = _x0 + (_x1 - _x0) * N.H(id, 1, _seed), y = _y0 + (_y1 - _y0) * N.H(id, 2, _seed), r = _size * (0.62f + 0.6f * N.H(id, 3, _seed));
            Color c = _c[(int)(N.H(id, 4, _seed) * _c.Length) % _c.Length], tip = c.Mix(Color.White, 0.6f);
            if (t < Climb)
            {
                float up = 1 - (1 - t / Climb) * (1 - t / Climb), h = _from + (y - _from) * up;
                for (int k = 0; k < 12; k++) g.Dab(MathF.Round(x + MathF.Sin(k * 0.9f + t * 9) * 0.6f), MathF.Round(h + k * 2 * px), px, 2 * px, Hex(0xFFE0A0), (1 - k / 12f) * (1 - t / Climb * 0.5f));
                continue;
            }
            float s = (t - Climb) / (Life - Climb), open = 1 - MathF.Exp(-s * 7), fade = s < 0.4f ? 1 : MathF.Max(0, 1 - (s - 0.4f) / 0.6f);
            g.Light(x, y, r * (0.9f + open), c, 0.22f * fade + 0.6f * MathF.Max(0, 1 - s * 12));
            int rays = kind == 1 ? 40 : 84;
            for (int k = 0; k < rays; k++)
            {
                // A ball of sparks, a ring with a heart of another colour, or a willow that hangs down.
                float a = k * 2.39996f, reach = kind == 1 ? 1 : MathF.Sqrt((k + 0.5f) / rays), ca = MathF.Cos(a) * reach, sa = MathF.Sin(a) * reach;
                float drop = kind == 2 ? 0.95f : 0.34f;
                for (int j = 0; j < (kind == 2 ? 7 : 4); j++)
                {
                    float q = s - j * (kind == 2 ? 0.035f : 0.018f);
                    if (q <= 0) break;
                    float o = 1 - MathF.Exp(-q * 7), bx = x + ca * o * r, by = y + (sa * o + q * q * drop) * r, al = fade * (1 - j * (kind == 2 ? 0.13f : 0.24f)) * (s > 0.5f && N.H(id * 90 + k, (int)(T * 14), 4) < 0.45f ? 0.25f : 1);
                    g.Dab(MathF.Round(bx), MathF.Round(by), px, px, j == 0 ? tip : c, al);
                    if (_sea > 0 && j == 0 && k % 2 == 0)
                    {
                        float my = _sea + (_sea - by) * 0.62f;
                        if (my > _sea) g.Dab(MathF.Round(bx + 3 * _u * MathF.Sin(my * 0.6f / _u + T * 2)), MathF.Round(my), 4 * px, px, c, al * 0.42f);
                    }
                }
            }
        }
    }
}

/// <summary>A big wheel at a fair: it turns, its cabins hang straight, and lamps run round its rim.</summary>
public sealed class BigWheel : Stir
{
    readonly float _x, _y, _r, _u, _speed;
    readonly int _n;
    readonly Color[] _lamps, _cabins;

    public BigWheel(Easel e, float x, float y, float r, int cabins, float speed, uint[] lamps, uint[] colours)
        => (_x, _y, _r, _n, _speed, _u, _lamps, _cabins) = (x, y, r, cabins, speed, e.U, lamps.Select(Hex).ToArray(), colours.Select(Hex).ToArray());

    public override void Draw(IStroke g)
    {
        float px = MathF.Max(1, MathF.Round(_u)), turn = T * _speed;
        Color steel = Hex(0x54486C), pale = Hex(0x9C88A8);
        for (int i = 0; i < _n; i++)
        {
            float a = turn + i * MathF.Tau / _n, c = MathF.Cos(a), s = MathF.Sin(a);
            for (float d = 6 * _u; d < _r; d += px) g.Dab(MathF.Round(_x + c * d), MathF.Round(_y + s * d), px, px, steel, 1);
            // Lamps along every spoke, that go from the middle outwards.
            for (int k = 1; k < 7; k++) { float d = _r * k / 7, on = ((int)(T * 5) - k) % 6 == 0 ? 1 : 0.35f; g.Dab(MathF.Round(_x + c * d), MathF.Round(_y + s * d), px, px, _lamps[(i + k) % _lamps.Length], on); }
        }
        foreach (float r in new[] { _r, _r * 0.93f, _r * 0.50f })
            for (float a = 0; a < MathF.Tau; a += px / r) g.Dab(MathF.Round(_x + MathF.Cos(a) * r), MathF.Round(_y + MathF.Sin(a) * r), px, px, r == _r ? pale : steel, 1);
        int bulbs = _n * 5;
        for (int i = 0; i < bulbs; i++)
        {
            float a = turn + i * MathF.Tau / bulbs, bx = _x + MathF.Cos(a) * _r * 0.965f, by = _y + MathF.Sin(a) * _r * 0.965f;
            bool on = (i + (int)(T * 4)) % 3 != 0;
            var c = _lamps[i % _lamps.Length];
            g.Dab(MathF.Round(bx - px / 2), MathF.Round(by - px / 2), 2 * px, 2 * px, on ? c.Mix(Color.White, 0.4f) : c, on ? 1 : 0.5f);
            if (on && i % 2 == 0) g.Light(bx, by, 7 * _u, c, 0.35f);
        }
        for (int i = 0; i < _n; i++)
        {
            float a = turn + i * MathF.Tau / _n, cx = MathF.Round(_x + MathF.Cos(a) * _r + MathF.Sin(T * 1.6f + i) * 0.8f * _u), cy = MathF.Round(_y + MathF.Sin(a) * _r), w = MathF.Round(8 * _u), h = MathF.Round(6 * _u);
            var c = _cabins[i % _cabins.Length];
            g.Dab(cx, cy, px, 4 * _u, pale, 1);
            for (int k = 0; k < 4; k++) g.Dab(cx - MathF.Round((2 + k * 2) * _u), cy + MathF.Round((2 + k) * _u), MathF.Round((4 + k * 4) * _u), MathF.Ceiling(_u), k % 2 == 0 ? c.Mix(Color.White, 0.3f) : c, 1);
            g.Dab(cx - w + 2 * px, cy + 6 * _u, 2 * w - 4 * px, h * 0.8f, Hex(0xFFD88C), 1);
            foreach (int q in new[] { -1, 0, 1 }) g.Dab(cx + q * (w - 2 * px), cy + 6 * _u, px, h, c, 1);
            g.Dab(cx - w + px, cy + 6 * _u + h * 0.8f, 2 * w - 2 * px, 5 * _u, c, 1);
            g.Dab(cx - w + px, cy + 6 * _u + h * 0.8f + 4 * _u, 2 * w - 2 * px, px, c.Mix(Color.Black, 0.4f), 1);
            g.Light(cx, cy + 9 * _u, 13 * _u, Hex(0xFFC878), 0.22f);
        }
        for (float y = -6 * _u; y <= 6 * _u; y += px) { float half = MathF.Round(MathF.Sqrt(36 * _u * _u - y * y)); g.Dab(_x - half, MathF.Round(_y + y), 2 * half + px, px, y < 0 ? Hex(0xF0C060) : Hex(0xB07830), 1); }
    }
}
