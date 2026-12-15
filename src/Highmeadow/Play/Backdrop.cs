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
        (4.0f, Hex(0x0B1028), Hex(0x1A2446), new Color(0.25f, 0.28f, 0.48f)),
        (5.5f, Hex(0x232E5C), Hex(0x5A5080), new Color(0.48f, 0.48f, 0.72f)),
        (6.3f, Hex(0x4A68A8), Hex(0xF2A27A), new Color(0.86f, 0.76f, 0.80f)),
        (7.5f, Hex(0x5FA8E8), Hex(0xCFEAF7), new Color(1f, 1f, 1f)),
        (16.5f, Hex(0x5FA8E8), Hex(0xCFEAF7), new Color(1f, 1f, 1f)),
        (18.0f, Hex(0x5A84CC), Hex(0xF7C38A), new Color(1f, 0.92f, 0.82f)),
        (19.0f, Hex(0x4A4F9A), Hex(0xF08A5D), new Color(0.88f, 0.70f, 0.72f)),
        (20.0f, Hex(0x252A5A), Hex(0x6A4A7A), new Color(0.48f, 0.46f, 0.70f)),
        (21.0f, Hex(0x0B1028), Hex(0x1A2446), new Color(0.25f, 0.28f, 0.48f)),
        (28.0f, Hex(0x0B1028), Hex(0x1A2446), new Color(0.25f, 0.28f, 0.48f)),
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
/// The sky behind the meadow: gradient, stars, sun and moon, drifting clouds, birds, a dragon now
/// and then, and four layers of mountains standing on the horizon. At night, fires burn on the
/// hills with smoke rising from them.
/// </summary>
public sealed class Backdrop
{
    static readonly int[] LayerOverlap = { 8, 10, 10, 12 };
    static readonly float[] LayerHaze = { 0.38f, 0.24f, 0.12f, 0.04f };
    const float StarSpan = 1600, DragonParallax = 0.26f;

    readonly (Vector2 Pos, float Bright, float Phase)[] _stars;
    readonly (float X, float Y, int Kind, float Speed)[] _clouds;
    readonly List<(Vector2 Pos, float Speed, float Phase)> _birds = new();
    readonly List<(int Fire, Vector2 Off, float Age, float Life, float Size)> _smoke = new();
    readonly Random _rng = new(5);
    float _cloudDrift;
    float _birdTimer = 6;
    float _smokeTimer;
    float _fires; // 0 by day, 1 when the hill fires are burning

    // The dragon flies along the mountains in "layer space": its x moves with the far mountains.
    bool _dragon;
    Vector2 _dragonPos;
    float _dragonDir, _dragonTimer = 45, _dragonFlap, _breath;

    /// <summary>True on the frame a dragon appears, so the game can play its distant call.</summary>
    public bool DragonArrived { get; private set; }

    public Backdrop()
    {
        var r = new Random(3);
        _stars = Enumerable.Range(0, 260)
            .Select(_ => (new Vector2((float)r.NextDouble() * StarSpan, (float)r.NextDouble() * 320), 0.4f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 6))
            .ToArray();
        _clouds = Enumerable.Range(0, 12)
            .Select(i => (i * 150f + (float)r.NextDouble() * 80, 8 + (float)r.NextDouble() * 90, r.Next(3), 0.6f + (float)r.NextDouble() * 0.8f))
            .ToArray();
    }

    /// <summary>Starts a dragon flight straight away (for screenshots).</summary>
    public void SummonDragon(float camX, float viewW, float startT = 0.3f)
    {
        _dragonDir = 1;
        _dragonPos = new Vector2(camX * DragonParallax - 80 + (viewW + 160) * startT, 0);
        _dragonPos.Y = 0.55f;
        _dragon = true;
    }

    public void Update(float dt, bool daytime, float hour, float camX)
    {
        DragonArrived = false;
        _cloudDrift += dt * 3f;
        int viewW = HighmeadowGame.ViewW;

        _birdTimer -= dt;
        if (_birdTimer <= 0 && daytime)
        {
            _birdTimer = 14 + (float)_rng.NextDouble() * 20;
            float y = 20 + (float)_rng.NextDouble() * 70;
            int n = 3 + _rng.Next(4);
            bool left = _rng.NextDouble() < 0.5;
            float speed = (20 + (float)_rng.NextDouble() * 6) * (left ? 1 : -1);
            for (int i = 0; i < n; i++)
            {
                float x = left ? -20 - i * 9 : viewW + 20 + i * 9;
                _birds.Add((new Vector2(x, y + Math.Abs(i - n / 2) * 4), speed, (float)_rng.NextDouble()));
            }
        }
        for (int i = _birds.Count - 1; i >= 0; i--)
        {
            var b = _birds[i];
            b.Pos.X += b.Speed * dt;
            b.Pos.Y += MathF.Sin(b.Pos.X * 0.05f + b.Phase * 6) * dt * 3;
            _birds[i] = b;
            if (b.Pos.X > viewW + 60 || b.Pos.X < -80) _birds.RemoveAt(i);
        }

        // Fires are lit at dusk and burn out at dawn.
        float h = hour % 24;
        float target = h >= 18.5f || h < 5.5f ? 1 : 0;
        _fires = MathHelper.Clamp(_fires + Math.Sign(target - _fires) * dt * 0.25f, 0, 1);
        _smokeTimer -= dt;
        if (_fires > 0.05f && _smokeTimer <= 0)
        {
            _smokeTimer = 0.35f;
            int fire = _rng.Next(Sprites.HillFires.Length);
            _smoke.Add((fire, new Vector2(((float)_rng.NextDouble() - 0.5f) * 2, -2), 0, 6 + (float)_rng.NextDouble() * 4, 2 + (float)_rng.NextDouble() * 1.5f));
        }
        for (int i = _smoke.Count - 1; i >= 0; i--)
        {
            var p = _smoke[i];
            p.Age += dt;
            p.Off += new Vector2(2.2f + MathF.Sin(p.Age * 0.8f + p.Fire) * 0.8f, -5.5f) * dt;
            _smoke[i] = p;
            if (p.Age > p.Life) _smoke.RemoveAt(i);
        }

        // Now and then a dragon glides along the mountains.
        if (!_dragon)
        {
            _dragonTimer -= dt;
            if (_dragonTimer <= 0)
            {
                _dragonTimer = 80 + (float)_rng.NextDouble() * 110;
                _dragonDir = _rng.NextDouble() < 0.5 ? 1 : -1;
                float startX = camX * DragonParallax + (_dragonDir > 0 ? -90 : viewW + 90);
                _dragonPos = new Vector2(startX, 0.35f + (float)_rng.NextDouble() * 0.45f);
                _dragon = true;
                DragonArrived = true;
            }
        }
        else
        {
            _dragonPos.X += _dragonDir * 34 * dt;
            _dragonFlap += dt;
            _breath = Math.Max(0, _breath - dt);
            if (_breath <= 0 && _rng.NextDouble() < dt * 0.08) _breath = 1.2f;
            float sx = _dragonPos.X - camX * DragonParallax;
            if (sx < -160 || sx > viewW + 160) _dragon = false;
        }
    }

    static float LayerTop(int layer, float horizonScreen) =>
        horizonScreen - (Sprites.LayerHeight[layer] - LayerOverlap[layer]) * Squash(horizonScreen);

    /// <summary>
    /// How tall the mountain range stands, from 1 (full height) down. When there is less sky on
    /// screen than the far peaks need (zoomed in, or a short window), every layer slides down in
    /// proportion to its height: the far peaks stay just inside the top of the screen, the
    /// near hills still hide their feet, and the ranges gain a little vertical parallax.
    /// </summary>
    static float Squash(float horizonScreen)
    {
        const float TopMargin = 3;
        float span = Sprites.LayerHeight[0] - LayerOverlap[0];
        return Math.Clamp((horizonScreen - TopMargin) / span, 0.3f, 1f);
    }

    /// <summary>Draws everything behind the meadow. horizonY is the world y of the meadow's far edge.</summary>
    public void Draw(SpriteBatch sb, Vector2 cam, int season, Lighting light, float hour, Weather weather, float horizonY, float time)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        float horizonScreen = horizonY - cam.Y;
        if (horizonScreen <= -10) return; // the sky is out of view
        float skyH = horizonScreen + 12;

        // Sky gradient
        sb.Fill(new Rectangle(0, 0, w, (int)MathF.Ceiling(skyH)), light.SkyHorizon);
        int gradH = (int)Math.Max(60, skyH * 0.9f);
        sb.Draw(Gfx.FadeDown, new Rectangle(0, 0, w, gradH), light.SkyTop);

        // Stars
        if (light.Night > 0.25f && weather == Weather.Sunny)
        {
            float a = (light.Night - 0.25f) / 0.75f;
            foreach (var (pos, bright, phase) in _stars)
            {
                float x = (pos.X - cam.X * 0.03f) % StarSpan;
                if (x < 0) x += StarSpan;
                if (x > w) continue;
                float y = pos.Y + (horizonScreen - 320);
                if (y < 0 || y > horizonScreen - 20) continue;
                float tw = 0.6f + 0.4f * MathF.Sin(time * 2 + phase * 3);
                sb.Fill(x, y, 1, 1, Color.White * (a * bright * tw));
            }
        }

        // Sun and moon arc over the valley.
        float arc = Math.Min(260, horizonScreen - 30);
        if (weather == Weather.Sunny || weather == Weather.Snow)
        {
            float alpha = weather == Weather.Snow ? 0.4f : 1f;
            if (hour > 5.5f && hour < 20.5f)
            {
                float t = (hour - 5.5f) / 15f;
                var p = new Vector2(w * 0.08f + t * w * 0.84f - cam.X * 0.03f, horizonScreen - 6 - MathF.Sin(t * MathF.PI) * arc);
                var glowCol = Color.Lerp(new Color(255, 240, 200), light.SkyHorizon, 0.4f);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 34, (int)p.Y - 34, 68, 68), glowCol * (0.45f * alpha));
                sb.Draw(Sprites.Sun, new Vector2(MathF.Round(p.X - 8), MathF.Round(p.Y - 8)), Color.White * alpha);
            }
            if (hour > 19 || hour < 6)
            {
                float hh = hour < 12 ? hour + 24 : hour;
                float t = (hh - 19) / 11f;
                var p = new Vector2(w * 0.1f + t * w * 0.8f - cam.X * 0.03f, horizonScreen - 10 - MathF.Sin(t * MathF.PI) * arc * 0.9f);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 22, (int)p.Y - 22, 44, 44), new Color(200, 210, 255) * (0.3f * alpha));
                sb.Draw(Sprites.Moon, new Vector2(MathF.Round(p.X - 6), MathF.Round(p.Y - 6)), Color.White * alpha);
            }
        }

        // Clouds
        int cloudCount = weather == Weather.Sunny ? Math.Max(4, w / 130) : _clouds.Length;
        var cloudTint = Color.Lerp(Color.White, light.SkyHorizon, 0.35f);
        if (weather != Weather.Sunny) cloudTint = cloudTint.Multiply(new Color(0.78f, 0.8f, 0.86f));
        float span = Math.Max(w + 200, _clouds.Length * 150);
        for (int i = 0; i < Math.Min(cloudCount, _clouds.Length); i++)
        {
            var (cx, cy, kind, speed) = _clouds[i];
            var tex = Sprites.Clouds[kind];
            float x = (cx + _cloudDrift * speed - cam.X * 0.08f) % span;
            if (x < 0) x += span;
            x -= 100;
            float y = cy + (horizonScreen - 290) * 0.85f;
            if (y + tex.Height > horizonScreen) continue;
            sb.Draw(tex, new Vector2(MathF.Round(x), MathF.Round(y)), cloudTint * 0.95f);
        }

        // Birds
        foreach (var b in _birds)
        {
            int frame = (int)((time + b.Phase) * 6) % 2;
            float y = b.Pos.Y + (horizonScreen - 200) * 0.6f;
            var fx = b.Speed < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            sb.Draw(Sprites.Bird, new Vector2(MathF.Round(b.Pos.X), MathF.Round(y)), new Rectangle(frame * 5, 0, 5, 3), Color.White * 0.8f, 0, Vector2.Zero, 1, fx, 0);
        }

        // Mountains, far to near. The dragon flies between the far peaks and the near ones.
        for (int layer = 0; layer < 4; layer++)
        {
            var tex = Sprites.Mountain(season, layer);
            float f = Sprites.LayerParallax[layer];
            float y = LayerTop(layer, horizonScreen);
            var tint = Color.Lerp(Color.White, light.SkyHorizon, LayerHaze[layer] + light.Night * 0.12f);
            if (weather == Weather.Rain) tint = tint.Multiply(new Color(0.85f, 0.87f, 0.9f));
            // The valley never ends, so neither do the mountains: the range repeats, every other copy
            // mirrored so that each join meets itself. The first valley sees only the first copy.
            float u = cam.X * f;
            int period = tex.Width, k = (int)MathF.Floor(u / period);
            float local = u - k * (float)period;
            for (int j = 0; j < 2; j++)
            {
                float x = MathF.Round(-local + j * period);
                if (x >= HighmeadowGame.ViewW) break;
                var fx = ((k + j) & 1) != 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                sb.Draw(tex, new Vector2(x, MathF.Round(y)), null, tint, 0, Vector2.Zero, 1f, fx, 0);
            }

            if (layer == 1 && _dragon) DrawDragon(sb, cam, light, horizonScreen, time);
            if (layer == 2) DrawFiresAndSmoke(sb, cam, light, horizonScreen, time);
        }
        DrawNearMeadow(sb, cam, season, light, weather, horizonScreen);
    }

    /// <summary>
    /// Softens the edge between the farm and the mountains: mist at the foot of the forest, then
    /// low rolling meadow with round trees, hazy at the top and turning into the farm's own grass
    /// right where the farm begins.
    /// </summary>
    void DrawNearMeadow(SpriteBatch sb, Vector2 cam, int season, Lighting light, Weather weather, float horizonScreen)
    {
        int w = HighmeadowGame.ViewW;
        var haze = Color.Lerp(light.SkyHorizon, Color.White, 0.15f);
        if (weather != Weather.Sunny) haze = Color.Lerp(haze, Hex(0xC9D0D8), 0.4f);

        // Mist rising from the forest floor.
        const int MistH = 52;
        sb.Draw(Gfx.FadeDown, new Rectangle(0, (int)horizonScreen - MistH - 6, w, MistH), null, haze * 0.42f, 0, Vector2.Zero,
            SpriteEffects.FlipVertically, 0);

        // The meadow itself, sliding a little slower than the farm.
        var tex = Sprites.Meadow(season);
        const float Parallax = 0.78f;
        float bottom = MathF.Round(horizonScreen + 4);
        float off = (cam.X * Parallax) % Sprites.MeadowW;
        if (off < 0) off += Sprites.MeadowW;
        float x = -off;
        for (float px = x; px < w; px += Sprites.MeadowW)
            sb.Draw(tex, new Vector2(MathF.Round(px), bottom - Sprites.MeadowH), Color.White);

        // Haze on the far slopes, gone by the farm's edge.
        float crest = bottom - 26;
        sb.Draw(Gfx.FadeDown, new Rectangle(0, (int)crest, w, (int)(bottom - 4 - crest)), haze * 0.3f);
    }

    void DrawDragon(SpriteBatch sb, Vector2 cam, Lighting light, float horizonScreen, float time)
    {
        var p = DragonScreen(cam, horizonScreen);
        int frame = (int)(_dragonFlap * 5) % 4;
        var fx = _dragonDir < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = Color.Lerp(Color.White, light.SkyHorizon, 0.3f);
        // Squash and stretch with the wingbeat: it rises and stretches on the downstroke, bunches up on the
        // upstroke, and lunges long when it breathes fire.
        float beat = _dragonFlap * 5 / 4 * MathHelper.TwoPi;
        float lunge = _breath > 0 ? MathF.Sin(_breath / 1.2f * MathF.PI) : 0;
        var scale = new Vector2(1 + 0.05f * MathF.Cos(beat) + 0.1f * lunge, 1 - 0.06f * MathF.Cos(beat) - 0.05f * lunge);
        var mid = new Vector2(Sprites.DragonW / 2f, Sprites.DragonH / 2f);
        sb.Draw(Sprites.Dragon, new Vector2(MathF.Round(p.X), MathF.Round(p.Y - 1.5f * MathF.Sin(beat))) + mid,
            new Rectangle(frame * Sprites.DragonW, 0, Sprites.DragonW, Sprites.DragonH), tint, 0, mid, scale, fx, 0);
        if (_breath > 0)
        {
            // A plume of fire from the jaws.
            var mouth = DragonMouth(cam, horizonScreen);
            float k = MathF.Sin(_breath / 1.2f * MathF.PI);
            for (int i = 0; i < 6; i++)
            {
                float d = i * 3.2f * k;
                float r = 1.5f + i * 0.8f * k;
                var at = mouth + new Vector2(_dragonDir * d, i * 0.4f + MathF.Sin(time * 30 + i) * 0.6f);
                var col = Color.Lerp(new Color(255, 240, 170), new Color(230, 90, 40), i / 5f);
                sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - r), (int)(at.Y - r), (int)(r * 2), (int)(r * 2)), col * (0.9f * k));
            }
        }
    }

    Vector2 FireScreen(int i, Vector2 cam, float horizonScreen)
    {
        var f = Sprites.HillFires[i];
        return new Vector2(f.X - cam.X * Sprites.LayerParallax[2], LayerTop(2, horizonScreen) + f.Y);
    }

    void DrawFiresAndSmoke(SpriteBatch sb, Vector2 cam, Lighting light, float horizonScreen, float time)
    {
        if (_fires <= 0.01f) return;
        int w = HighmeadowGame.ViewW;
        var smokeCol = Color.Lerp(new Color(150, 150, 160), light.SkyHorizon, 0.4f);
        foreach (var p in _smoke)
        {
            var at = FireScreen(p.Fire, cam, horizonScreen) + p.Off;
            if (at.X < -20 || at.X > w + 20) continue;
            float k = p.Age / p.Life;
            float a = (k < 0.15f ? k / 0.15f : 1 - (k - 0.15f) / 0.85f) * 0.32f * _fires;
            float r = p.Size + k * 5;
            sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - r), (int)(at.Y - r), (int)(r * 2), (int)(r * 2)), smokeCol * a);
        }
        for (int i = 0; i < Sprites.HillFires.Length; i++)
        {
            var at = FireScreen(i, cam, horizonScreen);
            if (at.X < -10 || at.X > w + 10) continue;
            // A small bonfire: glowing embers and a flickering flame.
            int h = 3 + (int)((MathF.Sin(time * 9 + i * 2.3f) + 1) * 1.5f);
            bool lean = MathF.Sin(time * 5 + i) > 0;
            sb.Fill(at.X - 3, at.Y, 7, 1, new Color(150, 60, 30) * _fires);
            sb.Fill(at.X - 2, at.Y - 1, 5, 1, new Color(230, 110, 40) * _fires);
            sb.Fill(at.X - 1, at.Y - h, 3, h, new Color(255, 150, 60) * _fires);
            sb.Fill(at.X + (lean ? 0 : -1), at.Y - h - 1, 1, h, new Color(255, 225, 140) * _fires);
            sb.Fill(at.X, at.Y - h - 2, 1, 1, new Color(255, 245, 200) * (_fires * 0.8f));
        }
    }

    /// <summary>Adds the hill fires and the dragon's breath to the frame's lights.</summary>
    public void AddLights(Lights lights, Vector2 cam, float horizonY, float time)
    {
        float horizonScreen = horizonY - cam.Y;
        if (horizonScreen <= -10) return;
        if (_fires > 0.01f)
        {
            for (int i = 0; i < Sprites.HillFires.Length; i++)
            {
                var at = FireScreen(i, cam, horizonScreen);
                float flicker = 0.85f + 0.15f * MathF.Sin(time * 7 + i * 1.7f);
                lights.Add(at - new Vector2(0, 2), 34 * flicker, new Color(255, 165, 85) * _fires, 0.8f * _fires);
            }
        }
        if (_dragon && _breath > 0)
        {
            var mouth = DragonMouth(cam, horizonScreen);
            float k = MathF.Sin(_breath / 1.2f * MathF.PI);
            lights.Add(mouth + new Vector2(_dragonDir * 10, 1), 22 * k, new Color(255, 150, 60) * k, 0.7f * k);
        }
    }

    Vector2 DragonScreen(Vector2 cam, float horizonScreen)
    {
        float sx = _dragonPos.X - cam.X * DragonParallax;
        // It glides in front of the far ranges, above the forested hills, where it can be seen.
        float sy = horizonScreen - (108 + _dragonPos.Y * 46) * Squash(horizonScreen) + MathF.Sin(_dragonFlap * 0.9f) * 6;
        return new Vector2(sx, Math.Max(4, sy));
    }

    Vector2 DragonMouth(Vector2 cam, float horizonScreen)
    {
        var p = DragonScreen(cam, horizonScreen);
        return new Vector2(_dragonDir > 0 ? p.X + 58 : p.X + 6, p.Y + 11);
    }
}
