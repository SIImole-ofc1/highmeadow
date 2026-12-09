using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Life in the air: butterflies on sunny days, fireflies on summer nights, petals and
/// autumn leaves drifting by, and rain or snow.
/// </summary>
public sealed class Ambient
{
    struct Flyer
    {
        public Vector2 Pos, Target;
        public int Color;
        public float Phase, Alpha;
    }

    struct Drop
    {
        public Vector2 Pos;
        public float Speed, Phase;
    }

    readonly Random _rng = new(9);
    readonly Flyer[] _butterflies = new Flyer[7];
    readonly Flyer[] _fireflies = new Flyer[22];
    readonly Drop[] _rain = new Drop[220];
    readonly Drop[] _snow = new Drop[130];
    readonly Drop[] _drift = new Drop[16]; // petals or leaves
    readonly List<(Vector2 Pos, float Life)> _splashes = new();
    float _butterflyAmount, _fireflyAmount, _rainAmount, _snowAmount, _driftAmount;
    int _season;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    public Ambient()
    {
        for (int i = 0; i < _butterflies.Length; i++) _butterflies[i] = new Flyer { Color = i % 4, Phase = R(0, 10) };
        for (int i = 0; i < _fireflies.Length; i++) _fireflies[i] = new Flyer { Phase = R(0, 10) };
        for (int i = 0; i < _rain.Length; i++) _rain[i] = new Drop { Pos = new Vector2(R(0, 520), R(0, 290)), Speed = R(260, 340) };
        for (int i = 0; i < _snow.Length; i++) _snow[i] = new Drop { Pos = new Vector2(R(0, 500), R(0, 290)), Speed = R(14, 30), Phase = R(0, 6) };
        for (int i = 0; i < _drift.Length; i++) _drift[i] = new Drop { Pos = new Vector2(R(0, 500), R(0, 290)), Speed = R(10, 22), Phase = R(0, 6) };
    }

    public void Reset(Vector2 cam)
    {
        for (int i = 0; i < _butterflies.Length; i++)
        {
            _butterflies[i].Pos = cam + new Vector2(R(0, 480), R(40, 270));
            _butterflies[i].Target = _butterflies[i].Pos;
        }
        for (int i = 0; i < _fireflies.Length; i++)
        {
            _fireflies[i].Pos = cam + new Vector2(R(0, 480), R(30, 270));
            _fireflies[i].Target = _fireflies[i].Pos;
        }
    }

    public void Update(float dt, Vector2 cam, Season season, Weather weather, float hour, float horizonY)
    {
        _season = (int)season;
        bool day = hour is > 7 and < 18.5f;
        bool night = hour > 20.5f || hour < 5;
        float Approach(float cur, bool on) => MathHelper.Clamp(cur + (on ? dt : -dt) * 0.5f, 0, 1);
        _butterflyAmount = Approach(_butterflyAmount, day && weather == Weather.Sunny && season is Season.Spring or Season.Summer);
        _fireflyAmount = Approach(_fireflyAmount, night && weather == Weather.Sunny && season == Season.Summer);
        _rainAmount = Approach(_rainAmount, weather == Weather.Rain);
        _snowAmount = Approach(_snowAmount, weather == Weather.Snow);
        _driftAmount = Approach(_driftAmount, weather != Weather.Rain && season is Season.Spring or Season.Fall && hour is > 6 and < 20);

        float minY = Math.Max(cam.Y + 20, horizonY + 8);
        for (int i = 0; i < _butterflies.Length; i++)
        {
            ref var b = ref _butterflies[i];
            b.Phase += dt;
            if (Vector2.Distance(b.Pos, b.Target) < 6 || !InView(b.Target, cam, 40))
                b.Target = cam + new Vector2(R(20, 460), R(Math.Max(30, minY - cam.Y), 250));
            var dir = b.Target - b.Pos;
            if (dir.LengthSquared() > 0.01f) dir.Normalize();
            b.Pos += (dir * 20 + new Vector2(MathF.Sin(b.Phase * 3) * 14, MathF.Sin(b.Phase * 7) * 16)) * dt;
            if (!InView(b.Pos, cam, 80)) b.Pos = cam + new Vector2(R(0, 480), R(Math.Max(30, minY - cam.Y), 260));
        }

        for (int i = 0; i < _fireflies.Length; i++)
        {
            ref var f = ref _fireflies[i];
            f.Phase += dt;
            if (Vector2.Distance(f.Pos, f.Target) < 4 || !InView(f.Target, cam, 40))
                f.Target = f.Pos + new Vector2(R(-40, 40), R(-25, 25));
            if (!InView(f.Pos, cam, 60)) f.Pos = f.Target = cam + new Vector2(R(0, 480), R(Math.Max(30, minY - cam.Y), 260));
            var dir = f.Target - f.Pos;
            if (dir.LengthSquared() > 0.01f) dir.Normalize();
            f.Pos += dir * 8 * dt;
        }

        for (int i = 0; i < _rain.Length; i++)
        {
            ref var d = ref _rain[i];
            d.Pos += new Vector2(-60, d.Speed) * dt;
            if (d.Pos.Y > 280)
            {
                if (_rainAmount > 0.3f && _rng.NextDouble() < 0.35) _splashes.Add((d.Pos - new Vector2(0, R(10, 40)), 0.25f));
                d.Pos = new Vector2(R(0, 560), R(-30, -5));
            }
        }
        for (int i = _splashes.Count - 1; i >= 0; i--)
        {
            var s = _splashes[i];
            s.Life -= dt;
            if (s.Life <= 0) _splashes.RemoveAt(i);
            else _splashes[i] = s;
        }
        for (int i = 0; i < _snow.Length; i++)
        {
            ref var d = ref _snow[i];
            d.Phase += dt;
            d.Pos += new Vector2(MathF.Sin(d.Phase) * 10 - 4, d.Speed) * dt;
            if (d.Pos.Y > 275) d.Pos = new Vector2(R(0, 500), R(-20, -2));
        }
        for (int i = 0; i < _drift.Length; i++)
        {
            ref var d = ref _drift[i];
            d.Phase += dt;
            d.Pos += new Vector2(-d.Speed + MathF.Sin(d.Phase * 2) * 8, d.Speed * 0.7f) * dt;
            if (d.Pos.Y > 275 || d.Pos.X < -10) d.Pos = new Vector2(R(100, 520), R(-20, 100));
        }
    }

    static bool InView(Vector2 p, Vector2 cam, float margin) =>
        p.X > cam.X - margin && p.X < cam.X + 480 + margin && p.Y > cam.Y - margin && p.Y < cam.Y + 270 + margin;

    /// <summary>Things that live in the world (drawn under the night overlay).</summary>
    public void DrawWorld(SpriteBatch sb, Vector2 cam, float time)
    {
        if (_butterflyAmount > 0.01f)
        {
            foreach (var b in _butterflies)
            {
                var p = b.Pos - cam;
                int frame = (int)((time + b.Phase) * 9) % 2;
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y + 10), 2, 1, Color.Black * (0.15f * _butterflyAmount));
                sb.Draw(Sprites.Butterflies, new Vector2(MathF.Round(p.X - 2), MathF.Round(p.Y - 2)),
                    new Rectangle(frame * 5, b.Color * 4, 5, 4), Color.White * _butterflyAmount);
            }
        }
    }

    /// <summary>Weather and drifting petals, in screen space.</summary>
    public void DrawWeather(SpriteBatch sb)
    {
        if (_rainAmount > 0.01f)
        {
            sb.Fill(new Rectangle(0, 0, 480, 270), new Color(60, 80, 110) * (0.16f * _rainAmount));
            var col = new Color(200, 222, 245) * (0.8f * _rainAmount);
            for (int i = 0; i < _rain.Length; i++)
            {
                var p = _rain[i].Pos;
                float x = MathF.Round(p.X), y = MathF.Round(p.Y);
                // A slanted streak: the drops fall with a little wind.
                sb.Fill(x + 1, y, 1, 3, col * 0.55f);
                sb.Fill(x, y + 3, 1, 4, col);
            }
            foreach (var (pos, life) in _splashes)
            {
                float k = life / 0.25f;
                var c = new Color(200, 225, 245) * (0.6f * k * _rainAmount);
                int r = (int)((1 - k) * 4) + 1;
                sb.Fill(pos.X - r, pos.Y, 1, 1, c);
                sb.Fill(pos.X + r, pos.Y, 1, 1, c);
                sb.Fill(pos.X, pos.Y - 1, 1, 1, c);
            }
        }
        if (_snowAmount > 0.01f)
        {
            for (int i = 0; i < _snow.Length; i++)
            {
                var p = _snow[i].Pos;
                int size = i % 5 == 0 ? 2 : 1;
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), size, size, Color.White * (0.9f * _snowAmount));
            }
        }
        if (_driftAmount > 0.01f)
        {
            Color[] spring = { new(248, 200, 220), new(255, 240, 245), new(240, 170, 200) };
            Color[] fall = { new(217, 130, 46), new(240, 176, 74), new(176, 88, 42) };
            var cols = _season == 0 ? spring : fall;
            for (int i = 0; i < _drift.Length; i++)
            {
                var p = _drift[i].Pos;
                var c = cols[i % 3] * _driftAmount;
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 2, 1, c);
                if (MathF.Sin(_drift[i].Phase * 4) > 0) sb.Fill(MathF.Round(p.X), MathF.Round(p.Y + 1), 1, 1, c);
            }
        }
    }

    /// <summary>Glowing things, drawn additively after the night overlay.</summary>
    public void DrawLights(SpriteBatch sb, Vector2 cam, float time, float night)
    {
        if (_fireflyAmount < 0.01f) return;
        foreach (var f in _fireflies)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 2.4f + f.Phase * 4);
            if (pulse < 0.15f) continue;
            var p = f.Pos - cam;
            float a = pulse * _fireflyAmount * night;
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 7, (int)p.Y - 7, 14, 14), new Color(200, 255, 120) * (0.5f * a));
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(240, 255, 170) * a);
        }
    }
}
