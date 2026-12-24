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

/// <summary>The Environment settings the sky is drawn with: how much of the mountains, how big and far, and the sun and moon.</summary>
public struct SkyLook
{
    /// <summary>0 no mountains, 1 all four ranges.</summary>
    public float Mountains = 1;
    public float MountainScale = 1;
    /// <summary>-1 very near, 0 as painted, 1 very far.</summary>
    public float MountainFar = 0;
    /// <summary>Indexes into Sprites.SunSizes and MoonSizes (0 hidden).</summary>
    public int SunSize = 3, MoonSize = 4;
    /// <summary>How high the sun and moon climb: 0 low, 1 middle, 2 high.</summary>
    public int Path = 1;
    /// <summary>-1 very near, 1 very far.</summary>
    public float SkyFar = 0;
    /// <summary>How much they light the sky round them, 0 to 1.</summary>
    public float Glow = 0.6f;

    public SkyLook() { }

    public static SkyLook From(Settings s) => new()
    {
        Mountains = s.Mountains / (float)Settings.MaxLevel,
        MountainScale = Settings.MountainSizes[Math.Clamp(s.MountainSize, 0, Settings.MountainSizes.Length - 1)],
        MountainFar = (s.MountainDistance - 2) / 2f,
        SunSize = Math.Clamp(s.SunSize, 0, Sprites.SunSizes.Length - 1),
        MoonSize = Math.Clamp(s.MoonSize, 0, Sprites.MoonSizes.Length - 1),
        Path = Math.Clamp(s.SkyPath, 0, 2),
        SkyFar = (s.SkyDistance - 2) / 2f,
        Glow = s.SkyGlow / (float)Settings.MaxLevel,
    };
}

/// <summary>
/// The sky behind the meadow: gradient, stars, a big sun by day and a giant moon by night rising from
/// behind the peaks and crossing the sky, drifting clouds, birds, a dragon now and then, and four
/// layers of mountains standing on the horizon. At night, fires burn on the hills with smoke rising
/// from them. How it all looks follows <see cref="Look"/> (Settings, Environment).
/// </summary>
public sealed class Backdrop
{
    /// <summary>The Environment settings, set by the scene every frame.</summary>
    public SkyLook Look = new();
    // The sun and moon slide a little as the camera moves, then drift back to their place in the sky.
    float _skyDrift, _lastCamX = float.NaN;
    // Where the moon was drawn, so the night's darkness can be lifted off it: centre, size, how much it shows.
    Vector2 _moonAt;
    float _moonShown;
    Sprite? _moonTex;
    // For each column of the moon, how many rows from its top show above the mountains and meadow.
    int[] _moonRows = Array.Empty<int>();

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

    /// <summary>Balloons that go by between the mountains now and then.</summary>
    public readonly AirBalloons Balloons = new();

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
        float moved = float.IsNaN(_lastCamX) ? 0 : camX - _lastCamX;
        _lastCamX = camX;
        if (MathF.Abs(moved) > 200) moved = 0; // a door or a teleport, not a walk
        _skyDrift = Math.Clamp((_skyDrift - moved * SkyParallax) * MathF.Exp(-dt * 0.12f), -70, 70);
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
    int _season;
    Vector2 _cam;

    public void Draw(SpriteBatch sb, Vector2 cam, int season, Lighting light, float hour, Weather weather, float horizonY, float time)
    {
        (_season, _cam) = (season, cam);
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

        DrawSunAndMoon(sb, light, hour, weather, horizonScreen, time);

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
            float vis = LayerShown(layer);
            if (vis <= 0)
            {
                if (layer < 3) Balloons.Draw(sb, cam, 2 - layer, light, horizonScreen, Squash(horizonScreen));
                if (layer == 1 && _dragon) DrawDragon(sb, cam, light, horizonScreen, time);
                continue;
            }
            var tex = Sprites.Mountain(season, layer);
            var (y, scale, f) = Place(layer, horizonScreen);
            var tint = Color.Lerp(Color.White, light.SkyHorizon, Math.Clamp(LayerHaze[layer] + light.Night * 0.12f + Look.MountainFar * 0.14f, 0, 0.85f));
            if (weather == Weather.Rain) tint = tint.Multiply(new Color(0.85f, 0.87f, 0.9f));
            // The valley never ends, so neither do the mountains: the range repeats, every other copy
            // mirrored so that each join meets itself. The first valley sees only the first copy.
            float u = cam.X * f;
            float period = tex.Width * scale;
            int k = (int)MathF.Floor(u / period);
            float local = u - k * period;
            for (int j = 0; j < 4; j++)
            {
                float x = MathF.Round(-local + j * period);
                if (x >= HighmeadowGame.ViewW) break;
                var fx = ((k + j) & 1) != 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                sb.Draw(tex, new Vector2(x, MathF.Round(y)), null, tint * vis, 0, Vector2.Zero, scale, fx, 0);
            }

            if (layer < 3) Balloons.Draw(sb, cam, 2 - layer, light, horizonScreen, Squash(horizonScreen));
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

    /// <summary>How much of a range shows (0 to 1): as the Mountains setting goes down the far ranges fade first.</summary>
    float LayerShown(int layer) => Math.Clamp((Look.Mountains - (3 - layer) / 4f) * 4, 0, 1);

    /// <summary>
    /// Where a range stands on screen: its top, how much it is scaled and how fast it slides with the
    /// camera. Bigger ranges grow up from where their feet were; far ones sink lower, shrink a little
    /// and slide slower; near ones loom and slide faster.
    /// </summary>
    (float Top, float Scale, float Parallax) Place(int layer, float horizonScreen)
    {
        float far = Look.MountainFar;
        float scale = Look.MountainScale * (1 - far * 0.15f);
        float feet = LayerTop(layer, horizonScreen) + Sprites.LayerHeight[layer];
        float top = feet - Sprites.LayerHeight[layer] * scale + Math.Max(0, far) * 12;
        return (top, scale, Sprites.LayerParallax[layer] * (1 - far * 0.3f));
    }

    /// <summary>How fast the sun and moon slide as the camera moves: hardly at all when they're far.</summary>
    float SkyParallax => 0.03f * (1 - Look.SkyFar * 0.9f);

    /// <summary>
    /// The sun crosses by day and the moon by night, each rising from behind the peaks on the left and
    /// setting behind them on the right, reddened low over the hills. Hidden by cloud and rain.
    /// </summary>
    void DrawSunAndMoon(SpriteBatch sb, Lighting light, float hour, Weather weather, float horizonScreen, float time)
    {
        _moonShown = 0;
        if (weather is not (Weather.Sunny or Weather.Snow)) return;
        int w = HighmeadowGame.ViewW;
        float alpha = weather == Weather.Snow ? 0.4f : 1f;
        float climb = Look.Path switch { 0 => 0.45f, 2 => 1f, _ => 0.72f };
        float haze = Math.Clamp(0.06f + Look.SkyFar * 0.22f, 0, 0.5f);
        float glow = Look.Glow;

        if (Look.SunSize > 0 && hour > 5.5f && hour < 20.5f)
        {
            var tex = Sprites.BigSun[Look.SunSize];
            float t = (hour - 5.5f) / 15f, low = Math.Clamp(1 - MathF.Min(t, 1 - t) / 0.16f, 0, 1);
            var p = Spot(t, w, horizonScreen, tex.Width, climb, 0.08f, 0.84f, 4);
            var warm = Color.Lerp(new Color(255, 240, 200), new Color(255, 150, 80), low);
            var outer = Color.Lerp(warm, light.SkyHorizon, 0.4f);
            float d = tex.Width, pulse = 1 + 0.04f * MathF.Sin(time * 1.3f);
            if (glow > 0)
            {
                Halo(sb, p, d * (5.5f + glow * 3) * pulse, outer * (0.22f * glow * alpha));
                Halo(sb, p, d * 2.6f * pulse, warm * (0.5f * glow * alpha));
            }
            var tint = Color.Lerp(Color.White, new Color(255, 170, 110), low * 0.55f);
            tint = Color.Lerp(tint, light.SkyHorizon, haze);
            sb.Draw(tex, new Vector2(MathF.Round(p.X - d / 2), MathF.Round(p.Y - d / 2)), tint * alpha);
        }
        if (Look.MoonSize > 0 && (hour > 19 || hour < 6))
        {
            var tex = Sprites.BigMoon[Look.MoonSize];
            float hh = hour < 12 ? hour + 24 : hour;
            float t = (hh - 19) / 11f, low = Math.Clamp(1 - MathF.Min(t, 1 - t) / 0.16f, 0, 1);
            var p = Spot(t, w, horizonScreen, tex.Width, climb * 0.92f, 0.1f, 0.8f, 2);
            float d = tex.Width;
            // Rising out of the dark it fades in, so it never pops up all at once.
            float rise = Math.Clamp(Math.Min(hh - 19, 30 - hh) / 0.5f, 0, 1);
            var cool = Color.Lerp(new Color(200, 210, 255), new Color(255, 220, 170), low * 0.6f);
            if (glow > 0)
            {
                Halo(sb, p, d * (3.6f + glow * 2.5f), cool * (0.16f * glow * alpha * rise));
                Halo(sb, p, d * 1.7f, cool * (0.32f * glow * alpha * rise));
            }
            var tint = Color.Lerp(Color.White, new Color(255, 214, 160), low * 0.45f);
            tint = Color.Lerp(tint, light.SkyHorizon, haze);
            sb.Draw(tex, new Vector2(MathF.Round(p.X - d / 2), MathF.Round(p.Y - d / 2)), tint * (alpha * rise));
            // It shines on through the dark of the night (a little dimmer low over the hills), wherever
            // the mountains in front don't hide it.
            (_moonAt, _moonTex, _moonShown) = (new Vector2(MathF.Round(p.X - d / 2), MathF.Round(p.Y - d / 2)), tex, alpha * rise * (1 - low * 0.45f));
            MeasureMoon(_season, _cam, horizonScreen);
        }
    }

    /// <summary>Where the sun or moon is at t (0 rising, 1 setting): along an arch, kept wholly inside the top of the view.</summary>
    Vector2 Spot(float t, int w, float horizonScreen, int size, float climb, float from, float across, float sink)
    {
        float r = size / 2f;
        float arc = Math.Max(0, (horizonScreen - sink - (r + 4)) * climb);
        arc = Math.Min(arc, 260 * climb);
        return new Vector2(w * from + t * w * across + _skyDrift, horizonScreen - sink - MathF.Sin(t * MathF.PI) * arc);
    }

    /// <summary>
    /// How much of each column of the moon shows: down to the highest of the mountain skylines in
    /// front of it, the near meadow's ridge, and the horizon.
    /// </summary>
    void MeasureMoon(int season, Vector2 cam, float horizonScreen)
    {
        var tex = _moonTex!;
        int d = tex.Width;
        if (_moonRows.Length != d) _moonRows = new int[d];
        int top = (int)_moonAt.Y;
        float meadowOff = (cam.X * 0.78f) % Sprites.MeadowW;
        if (meadowOff < 0) meadowOff += Sprites.MeadowW;
        for (int i = 0; i < d; i++)
        {
            int sx = (int)_moonAt.X + i;
            float hide = horizonScreen + 4 - Sprites.MeadowRidge((sx + meadowOff) % Sprites.MeadowW);
            for (int layer = 0; layer < 4; layer++)
            {
                if (LayerShown(layer) < 0.5f) continue;
                var line = Sprites.Skyline(season, layer);
                var (ly, scale, par) = Place(layer, horizonScreen);
                float period = line.Length * scale, u = cam.X * par;
                int k = (int)MathF.Floor(u / period);
                float local = u - k * period;
                float into = sx + local;                 // from the start of copy k
                int j = (int)MathF.Floor(into / period);
                int tx = Math.Clamp((int)((into - j * period) / scale), 0, line.Length - 1);
                if (((k + j) & 1) != 0) tx = line.Length - 1 - tx;
                hide = Math.Min(hide, ly + line[tx] * scale);
            }
            _moonRows[i] = Math.Clamp((int)MathF.Floor(hide) - top, 0, d);
        }
    }

    static void Halo(SpriteBatch sb, Vector2 at, float size, Color c) =>
        sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - size / 2), (int)(at.Y - size / 2), (int)size, (int)size), c);

    Vector2 FireScreen(int i, Vector2 cam, float horizonScreen)
    {
        var f = Sprites.HillFires[i];
        var (top, scale, par) = Place(2, horizonScreen);
        return new Vector2(f.X * scale - cam.X * par, top + f.Y * scale);
    }

    void DrawFiresAndSmoke(SpriteBatch sb, Vector2 cam, Lighting light, float horizonScreen, float time)
    {
        if (_fires <= 0.01f || LayerShown(2) < 0.5f) return;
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
        Balloons.AddLights(lights, cam, horizonScreen, Squash(horizonScreen));
        if (horizonScreen <= -10) return;
        if (_fires > 0.01f && LayerShown(2) >= 0.5f)
        {
            for (int i = 0; i < Sprites.HillFires.Length; i++)
            {
                var at = FireScreen(i, cam, horizonScreen);
                float flicker = 0.85f + 0.15f * MathF.Sin(time * 7 + i * 1.7f);
                lights.Add(at - new Vector2(0, 2), 34 * flicker, new Color(255, 165, 85) * _fires, 0.8f * _fires);
            }
        }
        // The moon shines through the dark of the night instead of being dimmed by it.
        if (_moonShown > 0.01f && _moonTex != null)
        {
            var col = new Color(150, 148, 150) * _moonShown;
            // (A balloon in front of it stays as dark as it is.)
            int top = (int)_moonAt.Y;
            float squash = Squash(horizonScreen);
            for (int x = 0; x < _moonRows.Length; x++)
                for (int y = top, end = top + _moonRows[x]; Balloons.Clear((int)_moonAt.X + x, y, end, cam, horizonScreen, squash) is { } open; y = open.To)
                    lights.AddShape(new Vector2(_moonAt.X + x, open.From), _moonTex, new Rectangle(x, open.From - top, 1, open.To - open.From), col);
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
