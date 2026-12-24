using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Everything needed to show the living meadow: sky and mountains, the ground, trees and
/// buildings, weather and mist, particles, and the light of the day and the lamps at night.
/// Also draws the inside of houses. Shared by the title screen and the farm.
/// </summary>
public sealed class MeadowView
{
    /// <summary>More things that shine by themselves, drawn in the additive glow pass after the lights (the scene's flames).</summary>
    public Action<SpriteBatch, Vector2>? ExtraGlow;

    public readonly Backdrop Backdrop = new();
    public readonly WorldRenderer Renderer = new();
    public readonly Ambient Ambient = new();
    public readonly Particles Fx = new();
    public readonly Ripples Ripples = new();
    public readonly Puddles Puddles = new();

    public MeadowView() => Renderer.Ripples = Ripples;
    readonly Lights _lights = new();
    RenderTarget2D? _lightMap;
    readonly WorldShader _shader = new();

    static readonly Color IndoorDay = new(0.97f, 0.93f, 0.87f), IndoorNight = new(0.30f, 0.26f, 0.33f);
    static readonly Color DungeonGloom = new(0.24f, 0.22f, 0.30f);

    public void Update(float dt, GameState s, Vector2 cam, Vector2 farmer)
    {
        float hour = s.Clock.SolarHour;
        Renderer.Update(dt, s.World, farmer);
        Fx.Update(dt, farmer);
        Ripples.Update(dt, s.World, new Rectangle((int)cam.X, (int)cam.Y, HighmeadowGame.ViewW, HighmeadowGame.ViewH),
            s.Weather == Weather.Rain, s.Clock.Season == Season.Winter);
        Puddles.Update(dt, s);
        Backdrop.Update(dt, hour >= 6 && hour < 19.5f && s.Weather == Weather.Sunny, hour, cam.X);
        if (!s.World.IsInterior)
        {
            Backdrop.Balloons.Update(dt, s.Weather == Weather.Sunny && !(Skies.Foggy(s) && Skies.MistAt(hour) > 0.25f), DayLight.At(hour, s.Weather).Night, s.World.Horizon * World.Tile > cam.Y + 24, cam);
            Ambient.Land = s.World.Layout.BiomeAt((int)(farmer.X / World.Tile));
            Ambient.Stormy = Skies.Stormy(s);
            Ambient.Foggy = Skies.Foggy(s);
            Ambient.Windy = Skies.Windy(s);
            Ambient.Update(dt, cam, s.Clock.Season, s.Weather, hour, s.World.Horizon * World.Tile);
        }
    }

    /// <summary>
    /// Draws the map seen from cam. <paramref name="overlay"/> runs in world space after particles
    /// (for the tile cursor and prompts) and before weather and light. <paramref name="extraLights"/>
    /// adds lights of the scene's own, such as the farmer's lantern glow, given how dark it is.
    /// <paramref name="onGround"/> draws on the ground, under everyone standing on it (burning patches).
    /// </summary>
    public void Draw(SpriteBatch sb, GameState s, Vector2 cam, float time, IReadOnlyList<IActor> actors, Player? player,
        bool brunoHere, Action<SpriteBatch>? overlay = null, Action<Lights, float>? extraLights = null, Action<SpriteBatch>? onGround = null)
    {
        var w = s.World;
        float hour = s.Clock.SolarHour;
        var light = DayLight.At(hour, s.Weather);
        Renderer.Look = SeasonLook.For(s.Clock);
        int season = (int)s.Clock.Season;
        bool inside = w.IsInterior;
        float horizonY = w.Horizon * World.Tile;
        // Castles and crypts are dark at any hour: only their wall torches and yours light the way.
        // Shops keep their lamps lit for their customers: on a dark winter's afternoon they only turn cosier.
        float indoorNight = w.IsSomebodys ? light.Night * 0.45f : light.Night;
        // (Under glass it's as light as it is outside, and never quite as dark.)
        var ambient = w.IsDungeon ? DungeonGloom : w.IsGreenhouse ? Color.Lerp(light.Ambient, IndoorDay, 0.3f) : inside ? Color.Lerp(IndoorDay, IndoorNight, indoorNight) : light.Ambient;
        float dark = w.IsDungeon ? 0.85f : w.IsGreenhouse ? light.Night * 0.8f : inside ? Math.Max(indoorNight, 0.25f) : light.Night;
        // Brighter nights and rooms, if asked in Settings.
        float lift = Settings.Current.NightLight switch { 1 => 0.22f, 2 => 0.42f, _ => 0f };
        if (lift > 0)
        {
            ambient = Color.Lerp(ambient, Color.White, lift);
            dark *= 1 - lift;
        }

        // Collect this frame's lights and paint the light map before the scene.
        bool useMap = ambient != Color.White;
        _lights.Clear();
        if (useMap)
        {
            WorldRenderer.AddLights(_lights, w, cam, light.Night, time);
            if (!inside)
            {
                Backdrop.AddLights(_lights, cam, horizonY, time);
                Ambient.AddLights(_lights, cam, time, light.Night);
            }
            extraLights?.Invoke(_lights, dark);
            PaintLightMap(sb, ambient, !inside && s.Clock.Season == Season.Winter ? dark : 0);
            Prof.Mark("lightmap");
        }
        Sun.Lamps.Clear();
        Sun.LampDark = useMap ? dark : 0;
        if (useMap)
            foreach (var l in _lights.Items)
                if (l.Halo > 0) Sun.Lamps.Add((l.Pos, l.Radius));

        // With shaders the scene goes to a target of its own, to be lit and graded on its way back.
        bool shade = WorldShader.On;
        if (shade) PaintFxMap(sb, s, w, cam);
        Renderer.Outside = (light, hour, s.Weather, s.Clock.Minutes);
        bool pools = Puddles.Ready(sb.GraphicsDevice, s, Renderer, cam);
        if (pools) Puddles.PaintMirror(sb, Renderer, s, cam, time, actors, brunoHere, _lights, light.Night);
        if (shade) _shader.BeginScene(sb.GraphicsDevice);
        Prof.Mark("fxmap");

        sb.Begin(samplerState: SamplerState.PointClamp);
        if (!inside) Backdrop.Draw(sb, cam, season, light, hour, s.Weather, horizonY, time);
        Renderer.DrawGround(sb, w, season, cam, time);
        if (pools) Puddles.Draw(sb, s, cam, light, shade);
        onGround?.Invoke(sb);
        Prof.Mark("ground");
        Sun.Set(hour, light.Night, s.Weather, inside || w.IsDungeon);
        Renderer.DrawStanding(sb, s, cam, time, actors, player, brunoHere);
        Prof.Mark("standing");
        if (!inside) Ambient.DrawWorld(sb, cam, time);
        Fx.Draw(sb, cam);
        overlay?.Invoke(sb);
        if (!inside)
        {
            Ambient.DrawFog(sb, cam, light.Night, s.Weather, horizonY);
            Ambient.DrawWeather(sb);
        }
        sb.End();

        Prof.Mark("flush");
        var grade = shade ? WorldShader.GradeFor(s.Clock.Season, s.Weather, hour, dark, inside) : default;
        if (shade) _shader.Light(sb, grade, useMap ? _lightMap : null, dark, _fxMap, cam, time);
        else if (useMap)
        {
            // Darken everything the lights don't reach...
            sb.Begin(blendState: Gfx.Multiply, samplerState: SamplerState.LinearClamp);
            sb.Draw(_lightMap!, new Rectangle(0, 0, _lightMap!.Width * 2, _lightMap.Height * 2), Color.White);
            sb.End();
        }
        Prof.Mark("shader");

        // ...then a soft glow around flames and lamps, the things that shine by themselves,
        // and sunbeams by day.
        // With shaders the lit picture is at full screen size, so the glows are scaled up to it.
        Matrix? glow = shade ? _shader.GlowMatrix : null;
        if (useMap || !inside)
        {
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: glow);
            if (useMap)
            {
                // Halos only show once it's getting dark: by day a lamp shouldn't white out what's around it.
                float haloK = Math.Clamp(dark * 1.3f, 0, 1) * 0.3f;
                if (haloK > 0.01f)
                    foreach (var l in _lights.Items)
                        if (l.Halo > 0) Lights.Glow(sb, l.Pos, l.Radius * 0.28f, l.Color * (l.Halo * haloK));
                WorldRenderer.DrawGlowing(sb, w, cam, light.Night, time);
                ExtraGlow?.Invoke(sb, cam);
            }
            if (!inside) Ambient.DrawGlowing(sb, cam, time, light.Night);
            sb.End();
        }

        if (!inside && Ambient.BeamsOn)
        {
            sb.Begin(blendState: Gfx.AddSoft, samplerState: SamplerState.LinearClamp, transformMatrix: glow);
            Ambient.DrawSunBeams(sb, cam, time, light.Night);
            sb.End();
        }

        if (shade) _shader.Finish(sb, grade);
    }

    RenderTarget2D? _fxMap;

    /// <summary>Heat for the shimmer, drawn in red in view pixels: the play scene adds the fire of the super swing.</summary>
    public Action<SpriteBatch, Vector2>? ExtraHeat;

    /// <summary>
    /// The effects map the shader reads, at half size like the light map: open water in green and
    /// the shallows in blue (not when it's frozen), and heat over flames in red.
    /// </summary>
    void PaintFxMap(SpriteBatch sb, GameState s, World w, Vector2 cam)
    {
        var gd = sb.GraphicsDevice;
        int lw = (HighmeadowGame.ViewW + 1) / 2, lh = (HighmeadowGame.ViewH + 1) / 2;
        if (_fxMap == null || _fxMap.Width != lw || _fxMap.Height != lh)
        {
            _fxMap?.Dispose();
            _fxMap = new RenderTarget2D(gd, lw, lh);
        }
        var previous = gd.GetRenderTargets();
        gd.SetRenderTarget(_fxMap);
        gd.Clear(Color.Transparent);
        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.CreateScale(0.5f));
        if (!w.IsInterior && s.Clock.Season != Season.Winter)
        {
            int x0 = (int)MathF.Floor(cam.X / 16) - 1, y0 = (int)MathF.Floor(cam.Y / 16) - 1;
            int x1 = x0 + HighmeadowGame.ViewW / 16 + 3, y1 = y0 + HighmeadowGame.ViewH / 16 + 3;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!w.InBounds(x, y) || w.GroundAt(x, y) != Ground.Water || w.HasBridge(x, y)) continue;
                    sb.Fill(new Rectangle(x * 16 - (int)cam.X, y * 16 - (int)cam.Y, 16, 16), w.IsShallow(x, y) ? new Color(0, 0, 255) : new Color(0, 255, 0));
                }
        }
        // Hot air above anything burning: torches, campfires, braziers.
        foreach (var l in _lights.Items)
            if (l.Halo > 0 && l.Color.R > l.Color.B + 60)
            {
                float r = Math.Clamp(l.Radius * 0.14f, 6, 18);
                Lights.Glow(sb, l.Pos - new Vector2(0, r * 0.6f), r, new Color(255, 0, 0));
            }
        ExtraHeat?.Invoke(sb, cam);
        sb.End();
        if (previous.Length > 0) gd.SetRenderTargets(previous);
        else gd.SetRenderTarget(null);
    }

    /// <param name="snow">Snow on the ground, and how dark it is: lamplight on it is warm and stops short of white.</param>
    void PaintLightMap(SpriteBatch sb, Color ambient, float snow)
    {
        // (What the lamps don't reach stays as it was: it's made lighter first by as much as the snow takes off after.)
        var under = Color.Lerp(Color.White, new Color(206, 176, 138), snow);
        ambient = new Color(Math.Min(1, ambient.R / (float)under.R), Math.Min(1, ambient.G / (float)under.G), Math.Min(1, ambient.B / (float)under.B));
        var gd = sb.GraphicsDevice;
        int lw = (HighmeadowGame.ViewW + 1) / 2, lh = (HighmeadowGame.ViewH + 1) / 2;
        if (_lightMap == null || _lightMap.Width != lw || _lightMap.Height != lh)
        {
            _lightMap?.Dispose();
            _lightMap = new RenderTarget2D(gd, lw, lh);
        }
        var previous = gd.GetRenderTargets();
        gd.SetRenderTarget(_lightMap);
        // Alpha starts at nothing and gathers how much lamp light falls on each spot, which the
        // shader uses to brighten and warm what the lamps touch.
        gd.Clear(new Color(ambient, 0));
        sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp, transformMatrix: Matrix.CreateScale(0.5f));
        foreach (var l in _lights.Items)
        {
            if (l.Shape is { } shape) sb.Draw(shape, l.Pos, l.Source, l.Color);
            else Lights.Glow(sb, l.Pos, l.Radius, l.Color * (0.9f - 0.15f * snow));
        }
        sb.End();
        if (snow > 0)
        {
            sb.Begin(blendState: Gfx.Multiply, samplerState: SamplerState.PointClamp);
            sb.Fill(new Rectangle(0, 0, lw, lh), under);
            sb.End();
        }
        if (previous.Length > 0) gd.SetRenderTargets(previous);
        else gd.SetRenderTarget(null);
    }
}
