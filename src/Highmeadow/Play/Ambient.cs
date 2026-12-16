using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Life in the air: butterflies on sunny days, birds crossing the valley, fireflies on warm nights,
/// petals and autumn leaves drifting by, mist after dark, and rain or snow.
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
    readonly Drop[] _rain = new Drop[900];
    readonly Drop[] _snow = new Drop[520];
    readonly List<(Vector2 Pos, Vector2 Vel, float Height, float Phase)> _flock = new();
    float _flockTimer = 8, _fogDrift;
    readonly Drop[] _drift = new Drop[16]; // petals or leaves
    readonly List<(Vector2 Pos, float Life)> _splashes = new();
    float _butterflyAmount, _fireflyAmount, _rainAmount, _snowAmount, _driftAmount, _beamAmount;

    /// <summary>Today's sky, from <see cref="Core.Skies"/>: set before each update.</summary>
    public bool Stormy, Foggy, Windy;

    /// <summary>The wind across the valley in pixels a second (it blows to the left): a breath on a still day, a gale in a storm.</summary>
    public float WindX => -(6 + 46 * _windAmount + 24 * _stormAmount);

    /// <summary>How gusty it is, 0 to 1: gusts strong enough to shift fallen leaves come on windy days.</summary>
    public float Gustiness => Math.Clamp(0.2f + 0.8f * _windAmount + 0.3f * _stormAmount, 0, 1);
    float _stormAmount, _mistAmount, _windAmount;
    /// <summary>Lightning: time since the last strike, the bolt's jagged path in screen space, and when the next comes.</summary>
    float _boltAge = 99, _boltT = 4;
    readonly List<Vector2> _bolt = new();
    float? _strike;
    float _boltFar;
    /// <summary>Dev shots: strike this many seconds from now, storm or not.</summary>
    public float DevBoltIn = -2;
    /// <summary>A strike just now, and how far off it was (0 close, 1 far): for the thunder that follows. Reading it clears it.</summary>
    public float? TakeStrike()
    {
        var s = _strike;
        _strike = null;
        return s;
    }
    float _hour;
    int _season;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    static int ViewW => HighmeadowGame.ViewW;
    static int ViewH => HighmeadowGame.ViewH;

    /// <summary>How much of the rain and snow to show, so a bigger view isn't any less wet.</summary>
    static int Share(int total) => Math.Min(total, (int)(total * ViewW * ViewH / (1100f * 600f)) + 40);

    public Ambient()
    {
        for (int i = 0; i < _butterflies.Length; i++) _butterflies[i] = new Flyer { Color = i % 4, Phase = R(0, 10) };
        for (int i = 0; i < _fireflies.Length; i++) _fireflies[i] = new Flyer { Phase = R(0, 10) };
        for (int i = 0; i < _rain.Length; i++) _rain[i] = new Drop { Pos = new Vector2(R(0, 1400), R(0, 700)), Speed = R(260, 340) };
        for (int i = 0; i < _snow.Length; i++) _snow[i] = new Drop { Pos = new Vector2(R(0, 1400), R(0, 700)), Speed = R(14, 30), Phase = R(0, 6) };
        for (int i = 0; i < _drift.Length; i++) _drift[i] = new Drop { Pos = new Vector2(R(0, 500), R(0, 290)), Speed = R(10, 22), Phase = R(0, 6) };
    }

    public void Reset(Vector2 cam)
    {
        for (int i = 0; i < _butterflies.Length; i++)
        {
            _butterflies[i].Pos = cam + new Vector2(R(0, ViewW), R(40, ViewH));
            _butterflies[i].Target = _butterflies[i].Pos;
        }
        for (int i = 0; i < _fireflies.Length; i++)
        {
            _fireflies[i].Pos = cam + new Vector2(R(0, ViewW), R(30, ViewH));
            _fireflies[i].Target = _fireflies[i].Pos;
        }
    }

    /// <summary>Where the farmer is: in a blossom grove petals drift all year but winter, in a maple wood red leaves.</summary>
    public Core.Biome Land;

    public void Update(float dt, Vector2 cam, Season season, Weather weather, float hour, float horizonY)
    {
        _season = (int)season;
        bool day = hour is > 7 and < 18.5f;
        bool night = hour > 20.5f || hour < 5;
        float Approach(float cur, bool on) => MathHelper.Clamp(cur + (on ? dt : -dt) * 0.5f, 0, 1);
        _butterflyAmount = Approach(_butterflyAmount, day && weather == Weather.Sunny && season is Season.Spring or Season.Summer);
        _fireflyAmount = Approach(_fireflyAmount, night && weather == Weather.Sunny && season is Season.Summer or Season.Spring);
        _rainAmount = Approach(_rainAmount, weather == Weather.Rain);
        _stormAmount = Approach(_stormAmount, Stormy && weather == Weather.Rain);
        _windAmount = Approach(_windAmount, Windy || Stormy);
        float mist = Foggy && weather != Weather.Rain ? Core.Skies.MistAt(hour) : 0;
        _mistAmount += Math.Clamp(mist - _mistAmount, -dt * 0.3f, dt * 0.3f);
        // Lightning, every few seconds to half a minute while the storm is on.
        _boltAge += dt;
        if (DevBoltIn > 0 && (DevBoltIn -= dt) <= 0) _boltT = 0;
        if (_stormAmount > 0.6f && _rainAmount > 0.6f || _boltT <= 0 && DevBoltIn > -1)
        {
            _boltT -= dt;
            if (_boltT <= 0)
            {
                _boltT = R(5, 22);
                _boltAge = 0;
                float far = R(0, 1);
                _strike = far;
                _boltFar = far;
                _bolt.Clear();
                var p = new Vector2(R(30, ViewW - 30), -4);
                float end = R(ViewH * 0.2f, ViewH * (0.65f - far * 0.35f));
                while (p.Y < end)
                {
                    _bolt.Add(p);
                    p += new Vector2(R(-9, 9), R(5, 13));
                }
                _bolt.Add(p);
            }
        }
        _snowAmount = Approach(_snowAmount, weather == Weather.Snow);
        bool trees = Land is Core.Biome.BlossomGrove or Core.Biome.MapleWood && season != Season.Winter;
        _driftAmount = Approach(_driftAmount, weather != Weather.Rain && (trees || Windy || season is Season.Spring or Season.Fall) && hour is > 6 and < 20);
        // Shafts of sunlight on clear days: strongest in summer, golden in fall, none in winter.
        float beams = weather != Weather.Sunny || hour is < 7.2f or > 18.6f ? 0 : season switch
        {
            Season.Summer => 1f,
            Season.Fall => 0.7f,
            Season.Spring => 0.55f,
            _ => 0f,
        };
        _beamAmount += Math.Clamp(beams - _beamAmount, -dt * 0.4f, dt * 0.4f);
        _hour = hour;

        float minY = Math.Max(cam.Y + 20, horizonY + 8);
        for (int i = 0; i < _butterflies.Length; i++)
        {
            ref var b = ref _butterflies[i];
            b.Phase += dt;
            if (Vector2.Distance(b.Pos, b.Target) < 6 || !InView(b.Target, cam, 40))
                b.Target = cam + new Vector2(R(20, ViewW - 20), R(Math.Max(30, minY - cam.Y), ViewH - 20));
            var dir = b.Target - b.Pos;
            if (dir.LengthSquared() > 0.01f) dir.Normalize();
            b.Pos += (dir * 20 + new Vector2(MathF.Sin(b.Phase * 3) * 14, MathF.Sin(b.Phase * 7) * 16)) * dt;
            if (!InView(b.Pos, cam, 80)) b.Pos = cam + new Vector2(R(0, ViewW), R(Math.Max(30, minY - cam.Y), ViewH - 10));
        }

        for (int i = 0; i < _fireflies.Length; i++)
        {
            ref var f = ref _fireflies[i];
            f.Phase += dt;
            if (Vector2.Distance(f.Pos, f.Target) < 4 || !InView(f.Target, cam, 40))
                f.Target = f.Pos + new Vector2(R(-40, 40), R(-25, 25));
            if (!InView(f.Pos, cam, 60)) f.Pos = f.Target = cam + new Vector2(R(0, ViewW), R(Math.Max(30, minY - cam.Y), ViewH - 10));
            var dir = f.Target - f.Pos;
            if (dir.LengthSquared() > 0.01f) dir.Normalize();
            f.Pos += dir * 8 * dt;
        }

        for (int i = 0; i < _rain.Length; i++)
        {
            ref var d = ref _rain[i];
            d.Pos += new Vector2(-60 - 130 * _stormAmount - 70 * _windAmount, d.Speed * (1 + 0.35f * _stormAmount)) * dt;
            if (d.Pos.Y > ViewH + 10)
            {
                if (_rainAmount > 0.3f && i < Share(_rain.Length) && _rng.NextDouble() < 0.35) _splashes.Add((d.Pos - new Vector2(0, R(10, 40)), 0.25f));
                d.Pos = new Vector2(R(0, ViewW + 80), R(-30, -5));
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
            d.Pos += new Vector2(MathF.Sin(d.Phase) * 10 - 4 - 50 * _windAmount, d.Speed * (1 + 0.3f * _windAmount)) * dt;
            if (d.Pos.Y > ViewH + 5) d.Pos = new Vector2(R(0, ViewW + 20), R(-20, -2));
        }
        for (int i = 0; i < _drift.Length; i++)
        {
            ref var d = ref _drift[i];
            d.Phase += dt;
            float gust = 1 + 2.2f * _windAmount * (0.7f + 0.3f * MathF.Sin(_fogDrift * 0.7f));
            d.Pos += new Vector2(-d.Speed * gust + MathF.Sin(d.Phase * 2) * 8, d.Speed * 0.7f) * dt;
            if (d.Pos.Y > ViewH + 5 || d.Pos.X < -10) d.Pos = new Vector2(R(100, ViewW + 40), R(-20, 100));
        }

        // Flocks of birds crossing the valley, low over the meadow.
        _fogDrift += dt;
        _flockTimer -= dt;
        if (_flockTimer <= 0)
        {
            _flockTimer = R(18, 40);
            if (day && weather != Weather.Rain)
            {
                bool fromLeft = _rng.NextDouble() < 0.5;
                float y = cam.Y + R(Math.Max(30, minY - cam.Y), ViewH - 40);
                var vel = new Vector2(fromLeft ? R(40, 55) : -R(40, 55), R(-6, 6));
                int n = 3 + _rng.Next(4);
                for (int i = 0; i < n; i++)
                {
                    float x = fromLeft ? cam.X - 30 - i * 14 : cam.X + ViewW + 30 + i * 14;
                    _flock.Add((new Vector2(x, y + R(-14, 14)), vel, R(26, 44), R(0, 6)));
                }
            }
        }
        for (int i = _flock.Count - 1; i >= 0; i--)
        {
            var b = _flock[i];
            b.Pos += b.Vel * dt;
            b.Phase += dt;
            _flock[i] = b;
            if (b.Pos.X < cam.X - 200 || b.Pos.X > cam.X + ViewW + 200) _flock.RemoveAt(i);
        }
    }

    /// <summary>The night mist: soft bands drifting across the meadow. Lit up by lamps and fires.</summary>
    public void DrawFog(SpriteBatch sb, Vector2 cam, float night, Weather weather, float horizonY)
    {
        float amount = night * 0.62f + (weather == Weather.Rain ? 0.12f + 0.1f * _stormAmount : 0) + _mistAmount * 0.95f;
        if (amount < 0.02f) return;
        var tex = Sprites.Fog;
        // Morning mist is pale and milky; night haze is a cool blue.
        var col = Color.Lerp(new Color(196, 206, 228), new Color(226, 228, 232), Math.Min(1, _mistAmount * 1.5f));
        float top = Math.Max(0, horizonY - cam.Y - 30);
        // A thin haze over everything below the peaks, so the dark feels deep; lamps glow through it.
        // Kept light, so it never hides what's going on.
        sb.Draw(Gfx.FadeDown, new Rectangle(0, (int)top - 40, ViewW, 80), null, col * (amount * 0.07f), 0, Vector2.Zero,
            SpriteEffects.FlipVertically, 0);
        sb.Fill(new Rectangle(0, (int)top + 40, ViewW, ViewH), col * (amount * 0.07f));
        for (int band = 0; band < 3; band++)
        {
            float speed = 4 + band * 3;
            float parallax = 0.6f + band * 0.25f;
            float bandY = top + (ViewH - top) * (0.1f + band * 0.32f) - 20 + MathF.Sin(_fogDrift * 0.2f + band) * 6;
            float x0 = -((cam.X * parallax + _fogDrift * speed) % tex.Width);
            if (x0 > 0) x0 -= tex.Width;
            for (float x = x0; x < ViewW; x += tex.Width)
                sb.Draw(tex, new Rectangle((int)x, (int)bandY, tex.Width, tex.Height * 2), col * (amount * (0.22f + band * 0.06f)));
        }
    }

    static bool InView(Vector2 p, Vector2 cam, float margin) =>
        p.X > cam.X - margin && p.X < cam.X + ViewW + margin && p.Y > cam.Y - margin && p.Y < cam.Y + ViewH + margin;

    /// <summary>Things that live in the world (drawn under the night overlay).</summary>
    public void DrawWorld(SpriteBatch sb, Vector2 cam, float time)
    {
        foreach (var b in _flock)
        {
            var p = b.Pos - cam;
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 3, 1, Color.Black * 0.18f);
            int frame = (int)(b.Phase * 7) % 2;
            var fx = b.Vel.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            sb.Draw(Sprites.Bird, new Vector2(MathF.Round(p.X - 2), MathF.Round(p.Y - b.Height)), new Rectangle(frame * 5, 0, 5, 3),
                Color.White, 0, Vector2.Zero, 1, fx, 0);
        }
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
            sb.Fill(new Rectangle(0, 0, ViewW, ViewH), new Color(50, 66, 96) * ((0.16f + 0.14f * _stormAmount) * _rainAmount));
            var col = new Color(200, 222, 245) * (0.8f * _rainAmount);
            for (int i = 0; i < Share(_rain.Length); i++)
            {
                var p = _rain[i].Pos;
                float x = MathF.Round(p.X), y = MathF.Round(p.Y);
                // A slanted streak: the drops fall with a little wind.
                sb.Fill(x + 1, y, 1, 3, col * 0.55f);
                sb.Fill(x, y + 3, 1, 4, col);
                if (_stormAmount > 0.3f) sb.Fill(x + 2, y - 3, 1, 3, col * (0.35f * _stormAmount)); // blown slantwise in a storm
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
            for (int i = 0; i < Share(_snow.Length); i++)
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
            Color[] maple = { new(200, 70, 58), new(232, 120, 90), new(224, 122, 30) };
            Color[] green = { new(110, 160, 70), new(150, 190, 90), new(86, 130, 60) };
            var cols = Land == Core.Biome.BlossomGrove && _season != 2 ? spring : Land == Core.Biome.MapleWood && _season != 2 ? maple
                : _season == 0 ? spring : _season == 1 ? green : fall;
            for (int i = 0; i < _drift.Length; i++)
            {
                var p = _drift[i].Pos;
                var c = cols[i % 3] * _driftAmount;
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 2, 1, c);
                if (MathF.Sin(_drift[i].Phase * 4) > 0) sb.Fill(MathF.Round(p.X), MathF.Round(p.Y + 1), 1, 1, c);
            }
        }
    }

    /// <summary>Fireflies light up their own little patch of the dark.</summary>
    public void AddLights(Lights lights, Vector2 cam, float time, float night)
    {
        if (_fireflyAmount < 0.01f) return;
        foreach (var f in _fireflies)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 2.4f + f.Phase * 4);
            if (pulse < 0.15f) continue;
            float a = pulse * _fireflyAmount * night;
            lights.Add(f.Pos - cam, 9, new Color(200, 255, 120) * a, 0.6f * a);
        }
    }

    /// <summary>The bright dot of each firefly, drawn on top of the light.</summary>
    /// <summary>
    /// Soft shafts of sunlight slanting down over the valley. They sit between the farmer and the
    /// sky, so they slide past more slowly than the ground as you walk, and slowly breathe.
    /// </summary>
    public bool BeamsOn => _beamAmount > 0.01f;

    public void DrawSunBeams(SpriteBatch sb, Vector2 cam, float time, float night)
    {
        float amount = _beamAmount * (1 - night);
        if (amount < 0.01f) return;
        // Warm in the morning and evening, white at midday, golden in fall.
        float noon = 1 - Math.Clamp(Math.Abs(_hour - 13) / 6, 0, 1);
        var col = Color.Lerp(new Color(255, 200, 130), new Color(255, 246, 215), noon);
        if (_season == (int)Season.Fall) col = Color.Lerp(col, new Color(255, 196, 110), 0.5f);
        bool morning = _hour < 13; // the sun is in the east, so the light slants down to the right
        var fx = morning ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        const int Count = 6;
        float span = ViewW + 300;
        int h = (int)(ViewH * 1.05f);
        for (int i = 0; i < Count; i++)
        {
            float x = (i * 237 + 90 - cam.X * 0.62f) % span;
            if (x < 0) x += span;
            x -= 150;
            int w = (int)(84 + (i * 37 % 5) * 14);
            float breathe = 0.55f + 0.45f * MathF.Sin(time * 0.33f + i * 1.9f);
            // Drawn with Gfx.AddSoft: the colour is added as is, weighted by the beam's soft alpha.
            float k = amount * breathe * 0.19f;
            var tint = new Color((int)(col.R * k), (int)(col.G * k), (int)(col.B * k), 255);
            sb.Draw(Sprites.SunBeam, new Rectangle((int)x, -8, w, h), null, tint, 0, Vector2.Zero, fx, 0);
        }
    }

    public void DrawGlowing(SpriteBatch sb, Vector2 cam, float time, float night)
    {
        // Lightning: the jagged bolt for a blink, and the whole valley lit white, twice, as it flickers.
        if (_boltAge < 0.6f)
        {
            float t = _boltAge;
            float flash = t < 0.07f ? 1 : t < 0.13f ? 0.25f : t < 0.2f ? 0.8f : Math.Max(0, 1 - (t - 0.2f) * 2.5f) * 0.55f;
            float far = _boltFar;
            sb.Fill(new Rectangle(0, 0, ViewW, ViewH), new Color(200, 210, 255) * (flash * (0.22f + 0.4f * night) * (1 - far * 0.5f)));
            if (t < 0.24f && flash > 0.5f)
                for (int i = 0; i + 1 < _bolt.Count; i++)
                {
                    var a = _bolt[i];
                    var b = _bolt[i + 1];
                    int steps = (int)Vector2.Distance(a, b) + 1;
                    for (int k = 0; k < steps; k++)
                    {
                        var p = Vector2.Lerp(a, b, k / (float)steps);
                        sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, Color.White);
                        sb.Fill(MathF.Round(p.X) - 1, MathF.Round(p.Y), 3, 1, new Color(160, 180, 255) * 0.5f);
                    }
                }
        }
        if (_fireflyAmount < 0.01f) return;
        foreach (var f in _fireflies)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 2.4f + f.Phase * 4);
            if (pulse < 0.15f) continue;
            var p = f.Pos - cam;
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(240, 255, 170) * (pulse * _fireflyAmount * night));
        }
    }
}
