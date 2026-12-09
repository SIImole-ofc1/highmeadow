using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Everything needed to show the living meadow: sky and mountains, the ground,
/// trees and buildings, weather, particles, and day/night light.
/// Shared by the title screen and the farm.
/// </summary>
public sealed class MeadowView
{
    public readonly Backdrop Backdrop = new();
    public readonly WorldRenderer Renderer = new();
    public readonly Ambient Ambient = new();
    public readonly Particles Fx = new();

    public void Update(float dt, GameState s, Vector2 cam, Vector2 farmer)
    {
        float hour = s.Clock.SmoothHour;
        Renderer.Update(dt);
        Fx.Update(dt, farmer);
        Backdrop.Update(dt, hour >= 6 && hour < 19.5f && s.Weather == Weather.Sunny);
        Ambient.Update(dt, cam, s.Clock.Season, s.Weather, hour, s.World.Horizon * World.Tile);
    }

    /// <summary>
    /// Draws the meadow seen from cam. <paramref name="overlay"/> runs in world space after particles
    /// (for the tile cursor and prompts) and before weather and light.
    /// </summary>
    public void Draw(SpriteBatch sb, GameState s, Vector2 cam, float time, Player? player, Goat? goat,
        bool brunoHere, Action<SpriteBatch>? overlay = null)
    {
        var w = s.World;
        float hour = s.Clock.SmoothHour;
        var light = DayLight.At(hour, s.Weather);
        int season = (int)s.Clock.Season;

        sb.Begin(samplerState: SamplerState.PointClamp);
        Backdrop.Draw(sb, cam, season, light, hour, s.Weather, w.Horizon * World.Tile, time);
        Renderer.DrawGround(sb, w, season, cam, time);
        Renderer.DrawStanding(sb, s, cam, time, player, goat, brunoHere);
        Ambient.DrawWorld(sb, cam, time);
        Fx.Draw(sb, cam);
        overlay?.Invoke(sb);
        Ambient.DrawWeather(sb);
        sb.End();

        // Light: tint everything by the time of day, then add lamps, windows and fireflies on top.
        if (light.Ambient != Color.White)
        {
            sb.Begin(blendState: Gfx.Multiply, samplerState: SamplerState.PointClamp);
            sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), light.Ambient);
            sb.End();
        }
        if (light.Night > 0.02f)
        {
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
            WorldRenderer.DrawLights(sb, w, cam, light.Night, time);
            Ambient.DrawLights(sb, cam, time, light.Night);
            sb.End();
        }
    }
}
