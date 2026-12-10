using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>How the finished picture is coloured: see <see cref="WorldShader.GradeFor"/>.</summary>
public readonly record struct Grade(float Saturation, float Contrast, Vector3 Gain, Vector3 Lift, float Vignette, float Bloom, float Threshold);

/// <summary>
/// The shaders that light and colour the world. The scene is drawn into a target of its own, then
/// lit by the light map (lamps brighten what they touch and warm the air around them), then the
/// brightest parts are blurred into a soft glow, and last the picture is colour graded for the
/// season, the hour and the weather, with a gentle vignette. Without shader support the meadow
/// is drawn the plain way, with the light map multiplied on top.
/// </summary>
public sealed class WorldShader
{
    static Effect? _lightFx, _brightFx, _blurFx, _finalFx;

    /// <summary>True when the shaders compiled and passed their test on this computer.</summary>
    public static bool Available { get; private set; }

    /// <summary>The player's choice in the settings.</summary>
    public static bool Enabled { get; set; } = true;

    public static bool On => Available && Enabled;

    RenderTarget2D? _scene, _lit, _bloomA, _bloomB;
    RenderTargetBinding[] _outer = Array.Empty<RenderTargetBinding>();
    int _w, _h;

    // Interleaved gradient noise: a fine dither that hides banding in soft light.
    const string Noise = "fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))))";

    const string LightCode = $$"""
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec3 s = texture2D(Texture, uv).rgb;
            vec4 m = texture2D(LightMap, uv * MapScale.xy);
            float lamp = m.a;
            vec3 lit = s * m.rgb * (1.0 + lamp * Light.x) + m.rgb * (lamp * lamp * Light.y);
            float l = dot(lit, vec3(0.299, 0.587, 0.114));
            lit = mix(vec3(l), lit, 1.0 + lamp * Light.w);
            gl_FragColor = vec4(lit + ({{Noise}} - 0.5) * Light.z, 1.0);
        }
        """;

    const string BrightCode = """
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 t = Texel.xy;
            vec3 c = texture2D(Texture, uv + vec2(-t.x, -t.y)).rgb + texture2D(Texture, uv + vec2(t.x, -t.y)).rgb
                   + texture2D(Texture, uv + vec2(-t.x, t.y)).rgb + texture2D(Texture, uv + vec2(t.x, t.y)).rgb;
            c *= 0.25;
            float l = max(c.r, max(c.g, c.b));
            gl_FragColor = vec4(c * smoothstep(Bright.x, Bright.x + Bright.y, l), 1.0);
        }
        """;

    const string BlurCode = """
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 d = Dir.xy;
            vec3 c = texture2D(Texture, uv).rgb * 0.2270270270
                + (texture2D(Texture, uv + d * 1.3846153846).rgb + texture2D(Texture, uv - d * 1.3846153846).rgb) * 0.3162162162
                + (texture2D(Texture, uv + d * 3.2307692308).rgb + texture2D(Texture, uv - d * 3.2307692308).rgb) * 0.0702702703;
            gl_FragColor = vec4(c, 1.0);
        }
        """;

    const string FinalCode = $$"""
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec3 c = texture2D(Texture, uv).rgb + texture2D(Bloom, uv).rgb * Look.z;
            float l = dot(c, vec3(0.299, 0.587, 0.114));
            c = mix(vec3(l), c, Look.x);
            c = (c - 0.5) * Look.y + 0.5;
            c = c * Gain.rgb + Lift.rgb * (1.0 - clamp(l, 0.0, 1.0));
            vec2 d = (uv - 0.5) * vec2(Frame.x, 1.0);
            float r = dot(d, d);
            c *= 1.0 - Look.w * r * r;
            gl_FragColor = vec4(c + ({{Noise}} - 0.5) / 255.0, 1.0);
        }
        """;

    /// <summary>Builds the shaders and checks that they really draw what they should.</summary>
    public static void Init(GraphicsDevice gd)
    {
        try
        {
            _lightFx = GlslEffect.Build(gd, LightCode, new[] { "MapScale", "Light" }, new[] { "LightMap" });
            _brightFx = GlslEffect.Build(gd, BrightCode, new[] { "Texel", "Bright" }, Array.Empty<string>());
            _blurFx = GlslEffect.Build(gd, BlurCode, new[] { "Dir" }, Array.Empty<string>());
            _finalFx = GlslEffect.Build(gd, FinalCode, new[] { "Look", "Gain", "Lift", "Frame" }, new[] { "Bloom" });
            Available = SelfTest(gd);
            if (!Available) Console.WriteLine("Shaders drew the wrong colours here, so the world is drawn without them.");
        }
        catch (Exception e)
        {
            Available = false;
            Console.WriteLine("Shaders are off on this computer: " + e.Message);
        }
    }

    /// <summary>
    /// Lights a white square through a grey light map and grades it, on a tiny target, and reads
    /// the result back. A driver that compiles the shaders but draws nonsense fails here.
    /// </summary>
    static bool SelfTest(GraphicsDevice gd)
    {
        using var sb = new SpriteBatch(gd);
        using var map = new RenderTarget2D(gd, 2, 2);
        using var target = new RenderTarget2D(gd, 4, 4);
        var previous = gd.GetRenderTargets();
        try
        {
            gd.SetRenderTarget(map);
            gd.Clear(new Color(128, 128, 128, 0));

            gd.SetRenderTarget(target);
            gd.Clear(Color.Black);
            _lightFx!.Set("LightMap", map);
            _lightFx.Set("MapScale", new Vector4(1, 1, 0, 0));
            _lightFx.Set("Light", Vector4.Zero);
            gd.SamplerStates[1] = SamplerState.LinearClamp;
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _lightFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            var lit = new Color[16];
            target.GetData(lit);

            // The other passes only have to draw without failing; the last one must leave white white.
            gd.Clear(Color.Black);
            _brightFx!.Set("Texel", new Vector4(0.25f, 0.25f, 0, 0));
            _brightFx.Set("Bright", new Vector4(0.5f, 0.2f, 0, 0));
            sb.Begin(effect: _brightFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            _blurFx!.Set("Dir", new Vector4(0.25f, 0, 0, 0));
            sb.Begin(effect: _blurFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();

            gd.Clear(Color.Black);
            SetGrade(new Grade(1, 1, Vector3.One, Vector3.Zero, 0, 0, 1), map, 1);
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _finalFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            var graded = new Color[16];
            target.GetData(graded);

            return Near(lit[5].R, 128, 14) && Near(lit[5].G, 128, 14) && graded[5].R >= 245 && graded[5].B >= 245;
        }
        finally
        {
            gd.Textures[0] = null;
            gd.Textures[1] = null;
            if (previous.Length > 0) gd.SetRenderTargets(previous);
            else gd.SetRenderTarget(null);
        }
    }

    static bool Near(int v, int target, int within) => Math.Abs(v - target) <= within;

    static void Ensure(ref RenderTarget2D? rt, GraphicsDevice gd, int w, int h)
    {
        if (rt != null && rt.Width == w && rt.Height == h) return;
        rt?.Dispose();
        rt = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    }

    /// <summary>Sends the scene to a target of its own. Call before drawing the scene.</summary>
    public void BeginScene(GraphicsDevice gd)
    {
        _outer = gd.GetRenderTargets();
        if (_outer.Length > 0 && _outer[0].RenderTarget is RenderTarget2D rt) (_w, _h) = (rt.Width, rt.Height);
        else (_w, _h) = (gd.PresentationParameters.BackBufferWidth, gd.PresentationParameters.BackBufferHeight);
        Ensure(ref _scene, gd, _w, _h);
        Ensure(ref _lit, gd, _w, _h);
        Ensure(ref _bloomA, gd, Math.Max(1, _w / 4), Math.Max(1, _h / 4));
        Ensure(ref _bloomB, gd, _bloomA!.Width, _bloomA.Height);
        gd.SetRenderTarget(_scene);
        gd.Clear(Color.Black);
    }

    /// <summary>
    /// Lights the scene with the light map (or copies it as it is, when there's none) into the lit
    /// target, which stays in place for the glows drawn on top.
    /// </summary>
    /// <param name="dark">How dark it is, 0 to 1: lamps brighten and warm the air more at night.</param>
    public void Light(SpriteBatch sb, RenderTarget2D? map, float dark)
    {
        var gd = sb.GraphicsDevice;
        gd.SetRenderTarget(_lit);
        gd.Clear(Color.Black);
        if (map != null)
        {
            _lightFx!.Set("LightMap", map);
            _lightFx.Set("MapScale", new Vector4(_w / (map.Width * 2f), _h / (map.Height * 2f), 0, 0));
            _lightFx.Set("Light", new Vector4(0.12f * dark, 0.08f * dark, 1.5f / 255f, 0.35f * dark));
            gd.SamplerStates[1] = SamplerState.LinearClamp;
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _lightFx);
        }
        else sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
        sb.Draw(_scene!, Vector2.Zero, Color.White);
        sb.End();
        gd.Textures[1] = null;
    }

    /// <summary>Adds the glow and the colour grade and puts the picture back where it was going.</summary>
    public void Finish(SpriteBatch sb, in Grade g)
    {
        var gd = sb.GraphicsDevice;
        int bw = _bloomA!.Width, bh = _bloomA.Height;

        // The bright parts, a quarter the size...
        gd.SetRenderTarget(_bloomA);
        _brightFx!.Set("Texel", new Vector4(1f / _w, 1f / _h, 0, 0));
        _brightFx.Set("Bright", new Vector4(g.Threshold, 0.3f, 0, 0));
        sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp, effect: _brightFx);
        sb.Draw(_lit!, new Rectangle(0, 0, bw, bh), Color.White);
        sb.End();

        // ...blurred across and down, twice, for a wide soft glow...
        for (int i = 1; i <= 2; i++)
        {
            Blur(sb, _bloomA, _bloomB!, new Vector4(i / (float)bw, 0, 0, 0));
            Blur(sb, _bloomB!, _bloomA, new Vector4(0, i / (float)bh, 0, 0));
        }

        // ...and laid over the lit scene as it goes back to the view.
        if (_outer.Length > 0) gd.SetRenderTargets(_outer);
        else gd.SetRenderTarget(null);
        SetGrade(g, _bloomA, _w / (float)_h);
        sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _finalFx);
        sb.Draw(_lit!, Vector2.Zero, Color.White);
        sb.End();
        gd.Textures[0] = null;
        gd.Textures[1] = null;
    }

    static void Blur(SpriteBatch sb, RenderTarget2D from, RenderTarget2D to, Vector4 dir)
    {
        sb.GraphicsDevice.SetRenderTarget(to);
        _blurFx!.Set("Dir", dir);
        sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp, effect: _blurFx);
        sb.Draw(from, Vector2.Zero, Color.White);
        sb.End();
    }

    static void SetGrade(in Grade g, Texture2D bloom, float aspect)
    {
        var fx = _finalFx!;
        fx.Set("Bloom", bloom);
        fx.Set("Look", new Vector4(g.Saturation, g.Contrast, g.Bloom, g.Vignette));
        fx.Set("Gain", new Vector4(g.Gain, 0));
        fx.Set("Lift", new Vector4(g.Lift, 0));
        fx.Set("Frame", new Vector4(aspect, 0, 0, 0));
        fx.GraphicsDevice.SamplerStates[1] = SamplerState.LinearClamp;
    }

    /// <summary>
    /// The colour of the moment. Each season has its own palette: fresh green spring, warm and
    /// rich summer, golden autumn, cool and pale winter. Sunrise and sunset warm everything,
    /// nights are cooler with blue in the shadows, grey weather takes some colour away, and rooms
    /// glow warm like lamplight.
    /// </summary>
    public static Grade GradeFor(Season season, Weather weather, float hour, float night, bool inside)
    {
        float sat, con = 1.05f;
        Vector3 gain;
        switch (season)
        {
            case Season.Spring: sat = 1.06f; gain = new(0.99f, 1.02f, 1.00f); break;
            case Season.Summer: sat = 1.07f; gain = new(1.04f, 1.02f, 0.95f); break;
            case Season.Fall: sat = 1.07f; gain = new(1.06f, 0.99f, 0.90f); break;
            default: sat = 0.92f; gain = new(0.97f, 0.99f, 1.04f); break;
        }
        var lift = Vector3.Zero;
        float vignette, bloom, threshold;
        if (inside)
        {
            gain *= new Vector3(1.04f, 1.0f, 0.94f);
            lift = new Vector3(0.025f, 0.010f, 0f) * night;
            vignette = 0.42f;
            bloom = 0.5f;
            threshold = 0.9f;
        }
        else
        {
            float golden = Bell(hour, 6.6f, 0.9f) + Bell(hour, 18.6f, 1.1f);
            gain += new Vector3(0.07f, 0.01f, -0.07f) * golden;
            sat += 0.06f * golden - 0.12f * night;
            lift = new Vector3(0.004f, 0.014f, 0.04f) * night;
            if (weather != Weather.Sunny)
            {
                sat -= 0.10f;
                con -= 0.04f;
            }
            vignette = 0.20f + 0.25f * night;
            bloom = MathHelper.Lerp(0.30f, 0.55f, night);
            threshold = MathHelper.Lerp(0.88f, 0.93f, night);
        }
        return new Grade(sat, con, gain, lift, vignette, bloom, threshold);
    }

    static float Bell(float x, float centre, float width)
    {
        float d = (x - centre) / width;
        return MathF.Exp(-d * d);
    }
}
