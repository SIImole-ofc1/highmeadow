using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

public readonly record struct Lighting(Color SkyTop, Color SkyHorizon, Color Ambient, float Night);

/// <summary>Colours of the sky and the light on the meadow through the day.</summary>
public static class DayLight
{
    static readonly (float Hour, Color Top, Color Horizon, Color Ambient)[] Keys =
    {
        (4.0f, Hex(0x0E1430), Hex(0x1E2A50), new Color(0.36f, 0.40f, 0.66f)),
        (5.5f, Hex(0x232E5C), Hex(0x5A5080), new Color(0.48f, 0.48f, 0.72f)),
        (6.3f, Hex(0x4A68A8), Hex(0xF2A27A), new Color(0.86f, 0.76f, 0.80f)),
        (7.5f, Hex(0x5FA8E8), Hex(0xCFEAF7), new Color(1f, 1f, 1f)),
        (16.5f, Hex(0x5FA8E8), Hex(0xCFEAF7), new Color(1f, 1f, 1f)),
        (18.0f, Hex(0x5A84CC), Hex(0xF7C38A), new Color(1f, 0.92f, 0.82f)),
        (19.0f, Hex(0x4A4F9A), Hex(0xF08A5D), new Color(0.88f, 0.70f, 0.72f)),
        (20.0f, Hex(0x252A5A), Hex(0x6A4A7A), new Color(0.52f, 0.50f, 0.74f)),
        (21.0f, Hex(0x0E1430), Hex(0x1E2A50), new Color(0.36f, 0.40f, 0.66f)),
        (28.0f, Hex(0x0E1430), Hex(0x1E2A50), new Color(0.36f, 0.40f, 0.66f)),
    };

    public static Lighting At(float hour, Weather weather)
    {
        if (hour < Keys[0].Hour) hour += 24;
        int i = 0;
        while (i < Keys.Length - 2 && hour > Keys[i + 1].Hour) i++;
        var a = Keys[i];
        var b = Keys[i + 1];
        float t = MathHelper.Clamp((hour - a.Hour) / (b.Hour - a.Hour), 0, 1);
        var top = Color.Lerp(a.Top, b.Top, t);
        var hor = Color.Lerp(a.Horizon, b.Horizon, t);
        var amb = Color.Lerp(a.Ambient, b.Ambient, t);

        float lum = (amb.R * 0.3f + amb.G * 0.59f + amb.B * 0.11f) / 255f;
        float night = MathHelper.Clamp((1 - lum) / 0.55f, 0, 1);

        if (weather == Weather.Rain)
        {
            top = Color.Lerp(top, Hex(0x6E7B8C).Mul(1 - night * 0.6f), 0.75f);
            hor = Color.Lerp(hor, Hex(0xA9B4BF).Mul(1 - night * 0.6f), 0.75f);
            amb = amb.Multiply(new Color(0.80f, 0.83f, 0.90f));
        }
        else if (weather == Weather.Snow)
        {
            top = Color.Lerp(top, Hex(0x9AA6BA).Mul(1 - night * 0.6f), 0.6f);
            hor = Color.Lerp(hor, Hex(0xDDE3EB).Mul(1 - night * 0.6f), 0.6f);
            amb = amb.Multiply(new Color(0.92f, 0.94f, 1f));
        }
        return new Lighting(top, hor, amb, night);
    }
}

/// <summary>
/// The sky behind the meadow: gradient, stars, sun and moon, drifting clouds, birds,
/// and four layers of mountains that slide past at different speeds.
/// </summary>
public sealed class Backdrop
{
    static readonly int[] LayerOverlap = { 6, 8, 8, 10 };
    static readonly float[] LayerHaze = { 0.38f, 0.24f, 0.12f, 0.04f };

    readonly (Vector2 Pos, float Bright, float Phase)[] _stars;
    readonly (float X, float Y, int Kind, float Speed)[] _clouds;
    readonly List<(Vector2 Pos, float Speed, float Phase)> _birds = new();
    readonly Random _rng = new(5);
    float _cloudDrift;
    float _birdTimer = 6;

    public Backdrop()
    {
        var r = new Random(3);
        _stars = Enumerable.Range(0, 90)
            .Select(_ => (new Vector2((float)r.NextDouble() * 560, (float)r.NextDouble() * 150), 0.4f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 6))
            .ToArray();
        _clouds = Enumerable.Range(0, 7)
            .Select(i => (i * 120f + (float)r.NextDouble() * 60, 8 + (float)r.NextDouble() * 50, r.Next(3), 0.6f + (float)r.NextDouble() * 0.8f))
            .ToArray();
    }

    public void Update(float dt, bool daytime)
    {
        _cloudDrift += dt * 3f;
        _birdTimer -= dt;
        if (_birdTimer <= 0 && daytime)
        {
            _birdTimer = 18 + (float)_rng.NextDouble() * 25;
            float y = 20 + (float)_rng.NextDouble() * 50;
            int n = 3 + _rng.Next(3);
            for (int i = 0; i < n; i++)
                _birds.Add((new Vector2(-20 - i * 9, y + Math.Abs(i - n / 2) * 4), 22 + (float)_rng.NextDouble() * 3, (float)_rng.NextDouble()));
        }
        for (int i = _birds.Count - 1; i >= 0; i--)
        {
            var b = _birds[i];
            b.Pos.X += b.Speed * dt;
            b.Pos.Y += MathF.Sin(b.Pos.X * 0.05f + b.Phase * 6) * dt * 3;
            _birds[i] = b;
            if (b.Pos.X > 520) _birds.RemoveAt(i);
        }
    }

    /// <summary>Draws everything behind the meadow. horizonY is the world y of the meadow's far edge.</summary>
    public void Draw(SpriteBatch sb, Vector2 cam, int season, Lighting light, float hour, Weather weather, float horizonY, float time)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        float horizonScreen = horizonY - cam.Y;
        if (horizonScreen <= -10) return; // the sky is out of view

        // Sky gradient
        sb.Fill(new Rectangle(0, 0, w, h), light.SkyHorizon);
        int gradH = (int)Math.Max(40, horizonScreen + 10);
        sb.Draw(Gfx.FadeDown, new Rectangle(0, 0, w, gradH), light.SkyTop);

        // Stars
        if (light.Night > 0.25f && weather == Weather.Sunny)
        {
            float a = (light.Night - 0.25f) / 0.75f;
            foreach (var (pos, bright, phase) in _stars)
            {
                float x = (pos.X - cam.X * 0.03f) % 560 - 40;
                if (x < 0) x += 560;
                float y = pos.Y + (horizonScreen - 144) * 0.3f;
                float tw = 0.6f + 0.4f * MathF.Sin(time * 2 + phase * 3);
                sb.Fill(x, y, 1, 1, Color.White * (a * bright * tw));
            }
        }

        // Sun and moon
        if (weather == Weather.Sunny || weather == Weather.Snow)
        {
            float alpha = weather == Weather.Snow ? 0.4f : 1f;
            if (hour > 5.5f && hour < 20.5f)
            {
                float t = (hour - 5.5f) / 15f;
                var p = new Vector2(30 + t * 420 - cam.X * 0.03f, horizonScreen - 6 - MathF.Sin(t * MathF.PI) * 118);
                var glowCol = Color.Lerp(new Color(255, 240, 200), light.SkyHorizon, 0.4f);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 30, (int)p.Y - 30, 60, 60), glowCol * (0.45f * alpha));
                sb.Draw(Sprites.Sun, new Vector2(MathF.Round(p.X - 8), MathF.Round(p.Y - 8)), Color.White * alpha);
            }
            if (hour > 19 || hour < 6)
            {
                float hh = hour < 12 ? hour + 24 : hour;
                float t = (hh - 19) / 11f;
                var p = new Vector2(40 + t * 400 - cam.X * 0.03f, horizonScreen - 10 - MathF.Sin(t * MathF.PI) * 110);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 18, (int)p.Y - 18, 36, 36), new Color(200, 210, 255) * (0.25f * alpha));
                sb.Draw(Sprites.Moon, new Vector2(MathF.Round(p.X - 6), MathF.Round(p.Y - 6)), Color.White * alpha);
            }
        }

        // Clouds
        int cloudCount = weather == Weather.Sunny ? 4 : 7;
        var cloudTint = Color.Lerp(Color.White, light.SkyHorizon, 0.35f);
        if (weather != Weather.Sunny) cloudTint = cloudTint.Multiply(new Color(0.78f, 0.8f, 0.86f));
        for (int i = 0; i < cloudCount; i++)
        {
            var (cx, cy, kind, speed) = _clouds[i];
            var tex = Sprites.Clouds[kind];
            float span = w + 200;
            float x = (cx + _cloudDrift * speed - cam.X * 0.08f) % span;
            if (x < 0) x += span;
            x -= 100;
            float y = cy + (horizonScreen - 144) * 0.2f;
            sb.Draw(tex, new Vector2(MathF.Round(x), MathF.Round(y)), cloudTint * 0.95f);
        }

        // Birds
        foreach (var b in _birds)
        {
            int frame = (int)((time + b.Phase) * 6) % 2;
            float y = b.Pos.Y + (horizonScreen - 144) * 0.3f;
            sb.Draw(Sprites.Bird, new Vector2(MathF.Round(b.Pos.X), MathF.Round(y)), new Rectangle(frame * 5, 0, 5, 3), Color.White * 0.8f);
        }

        // Mountains, far to near
        for (int layer = 0; layer < 4; layer++)
        {
            var tex = Sprites.Mountains[season][layer];
            float f = Sprites.LayerParallax[layer];
            float x = -cam.X * f;
            float y = horizonY + LayerOverlap[layer] - cam.Y * f - tex.Height;
            var tint = Color.Lerp(Color.White, light.SkyHorizon, LayerHaze[layer]);
            if (weather == Weather.Rain) tint = tint.Multiply(new Color(0.85f, 0.87f, 0.9f));
            sb.Draw(tex, new Vector2(MathF.Round(x), MathF.Round(y)), tint);
        }
    }
}
