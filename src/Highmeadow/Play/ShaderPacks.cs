using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// The shader packs to choose from in Settings, each a whole look for the world:
/// <list type="bullet">
/// <item>TOPAZ: bright, clean and warm. Golden sunlight, cool blue shadows, a soft glow round the lamps, a breath of morning mist.</item>
/// <item>TOPAZ 2: bolder. Richer colour, long light shafts and pink-gold sunsets, violet nights, lamps that glow hotter.</item>
/// <item>LoTUS: dreamy and soft. Thick fog drifting over the land at dawn, dusk and night, shafts of sun through it, lanterns glowing in the mist.</item>
/// <item>LEVAxSHADERS: cinematic. Deep golden light against teal shadows, strong contrast, warm haze and long sunbeams, cool teal moonlight.</item>
/// </list>
/// Pack 0 is Simple: no shaders at all.
/// </summary>
public static class ShaderPacks
{
    public const int Topaz = 1, Topaz2 = 2, Lotus = 3, Leva = 4, Count = 4;

    public static readonly string[] Names = { "Simple", "TOPAZ", "TOPAZ 2", "LoTUS", "LEVAxSHADERS" };

    sealed class Style
    {
        // The colour grade, on top of the season's own palette.
        public float Sat = 1, Con = 1, Vibrance, Curve, Bloom = 1, Vignette, Exposure = 1;
        public Vector3 Shadows, Highs = Vector3.One, Gain = Vector3.One, Lift, NightLift, NightHighs = Vector3.One;
        // The light: sky light by day, at sunrise and sunset and by night, and how hot lamps burn.
        public Vector3 SkyDay = Vector3.One, SkyGold = Vector3.One, SkyNight = Vector3.One;
        public float LampHeat = 1;
        // The air: fog by time of day, haze toward the far (top) side, how clear it stays round the farmer, lamps lighting it.
        public float FogDay, FogDawn, FogDusk, FogNight, FogRain, FogInside, Aerial, Clearing = 0.7f, FogGlow, FogScale = 1 / 90f;
        public Vector3 FogTint = Vector3.One, RayTint = Vector3.One;
        public float RaysDay, RaysGold, Clouds;
    }

    static readonly Style[] Styles =
    {
        new(),
        // TOPAZ
        new()
        {
            Sat = 1.07f, Con = 1.03f, Vibrance = 0.08f, Curve = 0.12f, Bloom = 1.25f, Vignette = 0.02f, Exposure = 1.02f,
            Shadows = new(-0.004f, 0.003f, 0.014f), Highs = new(1.03f, 1.0f, 0.96f), Gain = new(1.01f, 1.0f, 0.99f),
            NightLift = new(0, 0.004f, 0.012f), NightHighs = new(0.97f, 1.0f, 1.04f),
            SkyDay = new(1.03f, 1.01f, 0.96f), SkyGold = new(1.08f, 0.96f, 0.86f), SkyNight = new(0.90f, 0.96f, 1.08f), LampHeat = 1.0f,
            FogDay = 0.02f, FogDawn = 0.12f, FogDusk = 0.06f, FogNight = 0.05f, FogRain = 0.14f, Aerial = 0.03f, FogGlow = 0.5f,
            FogTint = new(1, 1, 1.02f), RaysDay = 0.04f, RaysGold = 0.20f, Clouds = 0.10f,
        },
        // TOPAZ 2
        new()
        {
            Sat = 1.15f, Con = 1.06f, Vibrance = 0.16f, Curve = 0.2f, Bloom = 1.6f, Vignette = 0.06f, Exposure = 1.03f,
            Shadows = new(0.003f, -0.002f, 0.026f), Highs = new(1.05f, 1.0f, 0.93f), Gain = new(1.02f, 1.0f, 0.99f),
            NightLift = new(0.014f, 0.004f, 0.04f), NightHighs = new(1.02f, 0.96f, 1.10f),
            SkyDay = new(1.04f, 1.0f, 0.97f), SkyGold = new(1.10f, 0.95f, 0.84f), SkyNight = new(0.96f, 0.90f, 1.12f), LampHeat = 1.1f,
            FogDay = 0.03f, FogDawn = 0.16f, FogDusk = 0.12f, FogNight = 0.08f, FogRain = 0.18f, Aerial = 0.05f, FogGlow = 0.8f,
            FogTint = new(1.0f, 0.96f, 1.04f), RayTint = new(1.0f, 0.9f, 0.86f), RaysDay = 0.08f, RaysGold = 0.34f, Clouds = 0.14f,
        },
        // LoTUS
        new()
        {
            Sat = 0.96f, Con = 0.98f, Vibrance = 0.10f, Bloom = 1.8f, Vignette = 0.04f,
            Shadows = new(0.002f, 0.006f, 0.026f), Highs = new(1.02f, 1.0f, 0.98f), Lift = new(0.010f, 0.012f, 0.020f),
            NightLift = new(0.004f, 0.008f, 0.03f), NightHighs = new(0.96f, 1.0f, 1.06f),
            SkyDay = new(0.99f, 1.0f, 1.02f), SkyGold = new(1.07f, 0.95f, 0.90f), SkyNight = new(0.90f, 0.95f, 1.10f), LampHeat = 1.0f,
            FogDay = 0.10f, FogDawn = 0.42f, FogDusk = 0.32f, FogNight = 0.34f, FogRain = 0.48f, FogInside = 0.04f, Aerial = 0.12f,
            Clearing = 0.75f, FogGlow = 0.8f, FogTint = new(0.97f, 0.99f, 1.04f), RayTint = new(1.0f, 0.97f, 0.94f),
            RaysDay = 0.16f, RaysGold = 0.42f, Clouds = 0.05f,
        },
        // LEVAxSHADERS
        new()
        {
            Sat = 1.06f, Con = 1.04f, Vibrance = 0.08f, Curve = 0.32f, Bloom = 1.5f, Vignette = 0.10f, Exposure = 0.98f,
            Shadows = new(-0.014f, 0.010f, 0.024f), Highs = new(1.05f, 1.0f, 0.90f), Gain = new(1.02f, 0.99f, 0.95f),
            NightLift = new(0, 0.008f, 0.02f), NightHighs = new(0.92f, 1.02f, 1.10f),
            SkyDay = new(1.04f, 1.0f, 0.93f), SkyGold = new(1.12f, 0.95f, 0.80f), SkyNight = new(0.88f, 1.0f, 1.06f), LampHeat = 1.15f,
            FogDay = 0.04f, FogDawn = 0.20f, FogDusk = 0.18f, FogNight = 0.10f, FogRain = 0.20f, FogInside = 0.02f, Aerial = 0.08f,
            FogGlow = 1.0f, FogTint = new(1.04f, 0.98f, 0.92f), RayTint = new(1.0f, 0.88f, 0.72f), RaysDay = 0.12f, RaysGold = 0.40f, Clouds = 0.18f,
        },
    };

    /// <summary>
    /// The look of the moment in a pack. Each season keeps its own palette: fresh green spring, warm
    /// and rich summer, golden autumn, cool and pale winter. Sunrise and sunset warm everything, nights
    /// are cooler with blue in the shadows, grey weather takes some colour away, rooms glow warm like
    /// lamplight. The pack adds its own grade, sky light, fog, light shafts and cloud shadows on top.
    /// </summary>
    public static Grade For(int pack, Season season, Weather weather, float hour, float night, bool inside)
    {
        var st = Styles[Math.Clamp(pack, 1, Count)];
        float sat, con = 1.06f;
        Vector3 gain, shadows, highs;
        switch (season)
        {
            case Season.Spring: sat = 1.07f; gain = new(0.99f, 1.02f, 1.00f); shadows = new(-0.004f, 0.004f, 0.012f); highs = new(1.02f, 1.02f, 0.98f); break;
            case Season.Summer: sat = 1.08f; gain = new(1.04f, 1.02f, 0.95f); shadows = new(-0.006f, 0.002f, 0.016f); highs = new(1.04f, 1.01f, 0.95f); break;
            case Season.Fall: sat = 1.08f; gain = new(1.06f, 0.99f, 0.90f); shadows = new(0.004f, -0.002f, 0.010f); highs = new(1.05f, 1.00f, 0.92f); break;
            default: sat = 0.94f; gain = new(0.97f, 0.99f, 1.04f); shadows = new(-0.004f, 0.002f, 0.020f); highs = new(1.00f, 1.01f, 1.03f); break;
        }
        bool wet = weather != Weather.Sunny;
        float golden = inside ? 0 : Math.Min(1, Bell(hour, 6.6f, 0.9f) + Bell(hour, 18.6f, 1.1f));
        float dawn = Bell(hour, 6.4f, 1.2f), dusk = Bell(hour, 19.0f, 1.2f);
        var lift = Vector3.Zero;
        float vignette, bloom, threshold, vibrance = 0.10f;
        if (inside)
        {
            gain *= new Vector3(1.04f, 1.0f, 0.94f);
            lift = new Vector3(0.025f, 0.010f, 0f) * night;
            shadows = new Vector3(0.010f, 0.002f, -0.004f);
            highs = new Vector3(1.05f, 1.0f, 0.92f);
            vignette = 0.30f;
            bloom = 0.16f;
            threshold = 0.97f;
        }
        else
        {
            gain += new Vector3(0.07f, 0.01f, -0.07f) * golden;
            highs += new Vector3(0.05f, 0.01f, -0.06f) * golden;
            shadows += new Vector3(-0.004f, 0.006f, 0.030f) * night + new Vector3(0.004f, -0.004f, 0.012f) * golden;
            sat += 0.06f * golden - 0.12f * night;
            lift = new Vector3(0.004f, 0.014f, 0.04f) * night;
            if (wet)
            {
                sat -= 0.10f;
                con -= 0.04f;
                vibrance = 0.04f;
            }
            vignette = 0.16f + 0.18f * night;
            // Only real lights glow, mostly after dark: snow and bright sand stay below the threshold.
            bloom = MathHelper.Lerp(0.04f, 0.22f, night);
            threshold = MathHelper.Lerp(1.0f, 0.96f, night);
        }

        // The air.
        Vector3 fogCol = wet ? new(0.62f, 0.66f, 0.72f) : new(0.80f, 0.86f, 0.93f);
        if (season == Season.Winter) fogCol = Vector3.Lerp(fogCol, new(0.90f, 0.93f, 0.98f), 0.5f);
        fogCol = Vector3.Lerp(fogCol, new(0.96f, 0.78f, 0.68f), dawn * (wet ? 0.3f : 1));
        fogCol = Vector3.Lerp(fogCol, new(0.98f, 0.68f, 0.56f), dusk * (wet ? 0.3f : 1));
        fogCol = Vector3.Lerp(fogCol, new(0.10f, 0.13f, 0.24f), night) * st.FogTint;
        float fog = st.FogDay + (st.FogDawn - st.FogDay) * dawn + (st.FogDusk - st.FogDay) * dusk;
        fog = MathHelper.Lerp(fog, st.FogNight, night);
        if (wet) fog = Math.Max(fog, st.FogRain);
        if (season == Season.Winter) fog *= 1.15f;
        float rays = (st.RaysDay + (st.RaysGold - st.RaysDay) * golden) * (1 - night) * (wet ? 0.3f : 1);
        var rayCol = Vector3.Lerp(new(1.0f, 0.96f, 0.88f), new(1.0f, 0.74f, 0.46f), golden) * st.RayTint;
        // Morning sun from the east (right), evening sun from the west, always from the sky beyond the top.
        float sunX = Math.Clamp(-(hour - 12.5f) / 6.5f, -1.2f, 1.2f);
        var sky = Vector3.Lerp(Vector3.Lerp(st.SkyDay, st.SkyGold, golden), st.SkyNight, night);
        if (inside)
        {
            fog = st.FogInside;
            fogCol = Vector3.Lerp(new(0.95f, 0.82f, 0.64f), new(0.22f, 0.17f, 0.14f), night);
            rays = 0;
            sky = new(1.02f, 1.0f, 0.97f);
        }

        return new Grade(sat * st.Sat, con * st.Con, gain * st.Gain, lift + st.Lift + st.NightLift * night,
            vignette + st.Vignette, Math.Min(bloom * st.Bloom, 0.26f), threshold)
        {
            Shadows = shadows + st.Shadows,
            Highlights = highs * st.Highs * Vector3.Lerp(Vector3.One, st.NightHighs, night),
            Grain = 0.006f,
            Vibrance = vibrance + st.Vibrance,
            Fringe = 0.001f,
            Exposure = st.Exposure,
            Curve = st.Curve,
            Fog = fog,
            FogColor = fogCol,
            FogScale = st.FogScale,
            FogGlow = st.FogGlow,
            Aerial = inside ? 0 : st.Aerial * (0.5f + 0.5f * (1 - night)),
            Clearing = st.Clearing,
            Rays = rays,
            RayColor = rayCol,
            Sun = new Vector3(0.5f + sunX * 0.8f, -0.5f, 0.28f + 0.22f * golden),
            Clouds = inside ? 0 : st.Clouds * (1 - night) * (wet ? 0.6f : 1) * (season == Season.Winter ? 0.7f : 1),
            SkyTint = sky,
            LampHeat = st.LampHeat,
        };
    }

    static float Bell(float x, float centre, float width)
    {
        float d = (x - centre) / width;
        return MathF.Exp(-d * d);
    }
}
