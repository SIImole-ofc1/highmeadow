using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace Highmeadow.Play;

/// <summary>How the finished picture is coloured: see <see cref="WorldShader.GradeFor"/>.</summary>
public readonly record struct Grade(float Saturation, float Contrast, Vector3 Gain, Vector3 Lift, float Vignette, float Bloom, float Threshold)
{
    /// <summary>How bright the whole picture is before the highlights roll off.</summary>
    public float Exposure { get; init; } = 1f;
    /// <summary>A colour added to the shadows (split toning).</summary>
    public Vector3 Shadows { get; init; } = Vector3.Zero;
    /// <summary>A colour the highlights are multiplied by.</summary>
    public Vector3 Highlights { get; init; } = Vector3.One;
    /// <summary>Local contrast: shapes stand out from their surroundings.</summary>
    public float Clarity { get; init; } = 0f;
    /// <summary>A soft diffusion of the light parts, like a mist filter on a lens.</summary>
    public float Mist { get; init; } = 0f;
    /// <summary>Fine moving film grain.</summary>
    public float Grain { get; init; } = 0f;
    /// <summary>Extra saturation for the dull colours only.</summary>
    public float Vibrance { get; init; } = 0f;
    /// <summary>A whisper of colour fringing toward the corners of the picture.</summary>
    public float Fringe { get; init; } = 0f;
    /// <summary>An S-shaped tone curve: deeper shadows and brighter lights without clipping.</summary>
    public float Curve { get; init; } = 0f;
    /// <summary>How thick the drifting fog is, 0 to 1, and its colour.</summary>
    public float Fog { get; init; } = 0f;
    public Vector3 FogColor { get; init; } = Vector3.One;
    /// <summary>The size of the fog's drifts: one over their width in world pixels.</summary>
    public float FogScale { get; init; } = 1 / 90f;
    /// <summary>How much lamps light up the fog around them.</summary>
    public float FogGlow { get; init; } = 0f;
    /// <summary>Haze toward the far (top) side of the picture.</summary>
    public float Aerial { get; init; } = 0f;
    /// <summary>How much clearer the air stays round the farmer, in the middle, 0 to 1.</summary>
    public float Clearing { get; init; } = 0f;
    /// <summary>Shafts of sunlight through the air, and their colour.</summary>
    public float Rays { get; init; } = 0f;
    public Vector3 RayColor { get; init; } = Vector3.One;
    /// <summary>Where the sun stands, in the picture's coordinates (beyond the top), and how long its shafts are.</summary>
    public Vector3 Sun { get; init; } = new(0.5f, -0.5f, 0.3f);
    /// <summary>Shadows of clouds drifting over the land.</summary>
    public float Clouds { get; init; } = 0f;
    /// <summary>The colour of the sky's light on the land; lamps keep their own.</summary>
    public Vector3 SkyTint { get; init; } = Vector3.One;
    /// <summary>How hot lamps burn.</summary>
    public float LampHeat { get; init; } = 1f;
    /// <summary>Sunbeams: how bright the shafts falling through the air are, 0 for none.</summary>
    public float Beams { get; init; } = 0f;
    /// <summary>Where the beams fan out from, in the picture's coordinates (beyond the top).</summary>
    public Vector2 BeamFrom { get; init; } = new(0.9f, -0.45f);
    /// <summary>How much dust glitters in the beams, 0 to 1.</summary>
    public float Motes { get; init; } = 0f;
}

/// <summary>
/// The shaders that light and colour the world. The pixel art is drawn at its own small size,
/// then lit at the full resolution of the screen: each game pixel stays crisp while the light
/// falling across it is smooth. Lamps can shine brighter than white (when the computer can keep
/// such colours), a wide glow spreads from everything bright, built from a chain of ever smaller
/// pictures, and last the picture is colour graded for the season, the hour and the weather:
/// highlights roll off softly, shadows and highlights get their own tints, shapes get a touch of
/// local contrast, light parts a soft mist, and the corners a gentle vignette and the finest grain.
/// The result waits at full resolution until the frame is shown, with the view's own picture (the
/// HUD and menus) laid over it. Without shader support the meadow is drawn the plain way.
/// </summary>
public sealed class WorldShader
{
    static Effect? _lightFx, _brightFx, _downFx, _upFx, _finalFx, _raysFx;
    static SurfaceFormat _hdr = SurfaceFormat.Color;

    const int MaxW = 3840, MaxH = 2160, BloomLevels = 6, AvgLevels = 4;
    const float BloomWeight = 0.6f;

    /// <summary>True when the shaders compiled and passed their test on this computer.</summary>
    public static bool Available { get; private set; }

    /// <summary>True when the lit picture keeps colours brighter than white.</summary>
    public static bool Hdr => _hdr != SurfaceFormat.Color;

    /// <summary>The player's choice in the settings.</summary>
    public static bool Enabled { get; set; } = true;

    /// <summary>The shader pack in use: see <see cref="ShaderPacks"/>.</summary>
    public static int Pack { get; set; } = ShaderPacks.Topaz;

    /// <summary>How strong the pack's look is: 1 as designed, up to 2.</summary>
    public static float Strength { get; set; } = 1.6f;

    /// <summary>Whether sunbeams fall through the air.</summary>
    public static bool Sunbeams { get; set; } = true;

    public static bool On => Available && Enabled;

    /// <summary>The player's vignette: its shade, the blur and the fog toward the edges (0 to 1 each), and its colour with how far in it reaches.</summary>
    public static Vector4 VigP { get; set; }
    public static Vector4 VigC { get; set; }

    /// <summary>
    /// The world as an ink drawing on old paper, but for a round of colour that spreads from one spot: what a boss's
    /// last moment looks like. Amount 0 is the world as it is.
    /// </summary>
    /// <param name="Center">The spot, as a part of the picture (0 to 1 each way).</param>
    /// <param name="Radius">How far the colour has run, in heights of the picture.</param>
    /// <param name="Wave">How strongly its edge glows and bends the picture.</param>
    /// <param name="Dark">What counts as black and as white in its light there: a ruin's all shadow.</param>
    public readonly record struct InkLook(float Amount, Vector2 Center, float Radius, float Wave, Color Glow, float Dark, float Light);

    public static InkLook Ink { get; set; }

    /// <summary>
    /// How many times the world's target is scaled up on its way into the view: rooms are drawn
    /// small and then enlarged. Set it around drawing a room.
    /// </summary>
    public static int Zoom { get; set; } = 1;

    /// <summary>The world finished this frame, waiting at full resolution to be shown.</summary>
    public static WorldShader? Pending { get; private set; }

    /// <summary>
    /// The close-up: how much bigger the finished world is shown (1 for none), which point of the view it's about, and
    /// where in the view that point ends up.
    /// </summary>
    public static float CutZoom { get; private set; } = 1;
    static Vector2 _cutFocus, _cutTo;

    public static void NoCloseUp() => CutZoom = 1;

    public static void CloseUp(float zoom, Vector2 focus, Vector2 to) => (CutZoom, _cutFocus, _cutTo) = (zoom, focus, to);

    /// <summary>Where a spot of the view (in view pixels) is shown in the close-up.</summary>
    public static Vector2 Closer(Vector2 at) => CutZoom <= 1.001f ? at : _cutTo + (at - _cutFocus) * CutZoom;

    /// <summary>The same for a whole rectangle, measured from <paramref name="origin"/> in pixels <paramref name="scale"/> times as fine.</summary>
    public static Rectangle Closer(Rectangle r, Vector2 origin, float scale)
    {
        if (CutZoom <= 1.001f) return r;
        float x = origin.X + _cutTo.X * scale + (r.X - origin.X - _cutFocus.X * scale) * CutZoom;
        float y = origin.Y + _cutTo.Y * scale + (r.Y - origin.Y - _cutFocus.Y * scale) * CutZoom;
        return new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(r.Width * CutZoom), (int)MathF.Round(r.Height * CutZoom));
    }

    RenderTarget2D? _scene, _lit, _out, _rays;
    Texture2D? _map;
    Vector4 _mapScale;
    Vector2 _cam;
    float _time;
    readonly RenderTarget2D?[] _bloom = new RenderTarget2D?[BloomLevels];
    readonly RenderTarget2D?[] _avg = new RenderTarget2D?[AvgLevels];
    RenderTargetBinding[] _outer = Array.Empty<RenderTargetBinding>();
    int _w, _h, _k = 1, _levels;
    Rectangle _area;

    /// <summary>The transform for glows drawn on the lit picture between <see cref="Light"/> and <see cref="Finish"/>.</summary>
    public Matrix GlowMatrix => Matrix.CreateScale(_k);

    // Interleaved gradient noise: a fine dither that hides banding in soft light.
    const string Noise = "fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))))";
    const string Luma = "vec3(0.299, 0.587, 0.114)";

    // Before the light: the effects map (red: heat, green: open water, blue: shallows) moves and
    // lights the picture a little. Heat shimmers above flames; water sways gently, with light
    // rippling over the shallows and glints twinkling on open water by day. Nothing gets brighter
    // than a touch, so the picture stays easy to read.
    const string LightCode = $$"""
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec4 fx = texture2D(FxMap, uv * MapScale.xy);
            vec2 wp = World.xy + uv * World.zw;
            float t = Fx.x;
            float water = fx.g + fx.b;
            vec2 off = vec2(0.0);
            off.x += fx.r * sin(wp.y * 0.55 + t * 9.0) * Fx.y;
            off.y += fx.r * (sin(wp.x * 0.45 + t * 7.0) * 0.6 - 0.4) * Fx.y;
            off.x += water * sin(wp.y * 0.6 + wp.x * 0.07 + t * 2.1) * Fx.z;
            vec4 drawn = texture2D(Texture, uv + off);
            vec3 s = drawn.rgb;
            // Reflections: up from each spot of water to the bank above it, and what stands on the bank
            // mirrored back down into the water, rippling, fading out over two tiles.
            if (water > 0.5 && Refl.z > 0.0)
            {
                float y0 = -1.0;
                for (int i = 1; i <= 16; i++)
                {
                    vec2 u2 = uv - vec2(0.0, float(i) * Refl.y);
                    vec4 f2 = texture2D(FxMap, u2 * MapScale.xy);
                    if (f2.g + f2.b < 0.5) { y0 = u2.y + Refl.y * 0.5; break; }
                }
                if (y0 > 0.0)
                {
                    float d = uv.y - y0;
                    vec2 ru = vec2(uv.x + off.x * 3.0 + sin(wp.y * 0.9 + t * 3.0) * Fx.z, y0 - d);
                    vec3 r = texture2D(Texture, ru).rgb;
                    float k = clamp(1.0 - d / (16.0 * Refl.y), 0.0, 1.0) * Refl.z;
                    s = mix(s, r * vec3(0.72, 0.86, 1.0), k);
                }
            }
            if (water > 0.01)
            {
                vec2 q = wp * 0.11;
                float c = sin(q.x * 1.7 + t * 1.3 + sin(q.y * 1.2 + t * 0.8) * 1.6) + sin(q.y * 1.9 - t * 1.0 + sin(q.x * 1.3 - t * 0.7) * 1.6);
                c = pow(max(0.0, c * 0.5), 4.0);
                s += c * fx.b * 0.15 * Fx.w * vec3(0.85, 1.0, 1.0);
                float g = hash(floor(wp * 0.5) + floor(t * 2.5) * 7.0);
                s += step(0.993, g) * fx.g * 0.3 * Fx.w;
            }
            vec4 m = texture2D(LightMap, uv * MapScale.xy);
            float lamp = m.a;
            // The sky's light takes the pack's tint; where lamps shine they keep their own colour.
            vec3 sky = mix(m.rgb * Tint.rgb, m.rgb, clamp(lamp * 1.5, 0.0, 1.0));
            vec3 lit = s * sky * (1.0 + lamp * Light.x * Tint.w) + m.rgb * (lamp * lamp * Light.y * Tint.w);
            float l = dot(lit, {{Luma}});
            lit = mix(vec3(l), lit, 1.0 + lamp * Light.w);
            // What's drawn see-through shines by itself, whatever the hour: lamps in the puddles.
            lit = mix(s, lit, drawn.a);
            gl_FragColor = vec4(lit + ({{Noise}} - 0.5) * Light.z, 1.0);
        }
        """;

    // The first step down: four soft taps, the brightest parts only (with a soft knee), and a
    // weight that keeps single hot pixels from flickering.
    const string BrightCode = $$"""
        vec3 tap(vec2 uv)
        {
            vec3 c = texture2D(Texture, uv).rgb;
            return c / (1.0 + dot(c, {{Luma}}) * Bright.w);
        }
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 t = Texel.xy;
            vec3 c = (tap(uv + vec2(-t.x, -t.y)) + tap(uv + vec2(t.x, -t.y)) + tap(uv + vec2(-t.x, t.y)) + tap(uv + vec2(t.x, t.y))) * 0.25;
            c /= max(1.0 - dot(c, {{Luma}}) * Bright.w, 0.05);
            float br = max(c.r, max(c.g, c.b));
            float k = clamp(br - Bright.x + Bright.y, 0.0, 2.0 * Bright.y);
            k = k * k / (4.0 * Bright.y + 0.0001);
            gl_FragColor = vec4(c * (max(k, br - Bright.x) / max(br, 0.0001)) * Bright.z, 1.0);
        }
        """;

    const string DownCode = """
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 h = Texel.xy;
            vec3 c = texture2D(Texture, uv).rgb * 4.0
                + texture2D(Texture, uv - h).rgb + texture2D(Texture, uv + h).rgb
                + texture2D(Texture, uv + vec2(h.x, -h.y)).rgb + texture2D(Texture, uv - vec2(h.x, -h.y)).rgb;
            gl_FragColor = vec4(c * 0.125, 1.0);
        }
        """;

    const string UpCode = """
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 h = Texel.xy;
            vec3 c = texture2D(Texture, uv + vec2(-h.x * 2.0, 0.0)).rgb + texture2D(Texture, uv + vec2(h.x * 2.0, 0.0)).rgb
                + texture2D(Texture, uv + vec2(0.0, -h.y * 2.0)).rgb + texture2D(Texture, uv + vec2(0.0, h.y * 2.0)).rgb
                + (texture2D(Texture, uv + vec2(-h.x, h.y)).rgb + texture2D(Texture, uv + vec2(h.x, h.y)).rgb
                 + texture2D(Texture, uv + vec2(h.x, -h.y)).rgb + texture2D(Texture, uv + vec2(-h.x, -h.y)).rgb) * 2.0;
            gl_FragColor = vec4(c / 12.0 * vFrontColor.rgb, 1.0);
        }
        """;

    // Shafts of sunlight: from each spot, a walk toward the sun beyond the top of the picture,
    // gathering how open and bright the way is. Trees and roofs in the way leave darker streaks,
    // open ground and sky lighter ones, so the light falls through the air in long shafts.
    const string RaysCode = $$"""
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            vec2 dir = Sun.xy - uv;
            dir = dir / max(length(dir), 0.0001) * (Sun.z / 24.0);
            vec2 p = uv + dir * {{Noise}};
            float acc = 0.0, w = 1.0, sum = 0.0;
            for (int i = 0; i < 24; i++)
            {
                p += dir;
                float m = (p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) ? Mask.z
                    : smoothstep(Mask.x, Mask.y, dot(texture2D(Texture, p).rgb, {{Luma}}));
                acc += m * w;
                sum += w;
                w *= Sun.w;
            }
            gl_FragColor = vec4(vec3(acc / sum), 1.0);
        }
        """;

    const string FinalCode = $$"""
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float vnoise(vec2 p)
        {
            vec2 i = floor(p), f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        float fbm(vec2 p)
        {
            float s = 0.0, a = 0.5;
            for (int i = 0; i < 4; i++) { s += a * vnoise(p); p = p * 2.03 + vec2(17.1, 9.2); a *= 0.5; }
            return s / 0.9375;
        }
        void main()
        {
            vec2 uv = vTexCoord0.xy;
            // A blow so hard that the picture bends where it passes.
            if (InkP.z > 0.0)
            {
                vec2 away = (uv - InkC.xy) * vec2(Frame.x, 1.0);
                float far = length(away), wd = (far - InkP.y) * 13.0;
                uv -= away / max(far, 0.001) * vec2(1.0 / Frame.x, 1.0) * (InkP.z * 0.026 * exp(-wd * wd));
            }
            vec2 d = uv - 0.5;
            vec2 da = d * vec2(Frame.x, 1.0);
            float r2 = dot(da, da);

            // A whisper of colour fringing toward the corners.
            vec2 f = d * Frame.z * r2;
            vec3 c = vec3(texture2D(Texture, uv - f).r, texture2D(Texture, uv).g, texture2D(Texture, uv + f).b);
            vec3 avg = texture2D(Avg, uv).rgb;
            vec3 bloom = texture2D(Bloom, uv).rgb;

            // The player's vignette: how far in it reaches, and the picture going soft toward the edges.
            float vr = length(d * vec2(2.0, 1.84));
            float vin = mix(1.2, 0.12, VigC.w);
            float ve = smoothstep(vin, vin + 0.8, vr);
            if (VigP.y > 0.0)
            {
                float vb = clamp(VigP.y * ve * 1.5, 0.0, 1.0);
                vec3 soft = mix(texture2D(Soft, uv).rgb, avg, smoothstep(0.45, 1.0, vb));
                c = mix(c, soft, vb);
            }

            // Local contrast: each spot measured against its surroundings.
            float l = dot(c, {{Luma}});
            float la = dot(avg, {{Luma}});
            c *= clamp(1.0 + Lift.w * (l - la) / (la + 0.15), 0.7, 1.4);

            // The glow, then a soft mist over the light parts.
            c += bloom * Look.z;
            c = mix(c, max(c, avg * 1.05), Shade.w);

            // The air, pinned to the ground: cloud shadows drifting over the land, fog in two layers
            // drifting at their own speeds (thicker toward the far side, thinner round the farmer,
            // lit by the lamps inside it), and the sun's shafts, brightest where the fog is.
            vec2 wp = World.xy + uv * World.zw;
            float t = Extra.z;
            if (Extra.w > 0.0)
            {
                float cl = fbm(wp * 0.004 + vec2(t * 0.02, t * 0.008));
                c *= 1.0 - Extra.w * smoothstep(0.52, 0.78, cl);
            }
            float fog = 0.0;
            if (FogC.a > 0.0 || FogP.z > 0.0)
            {
                vec2 q = wp * FogP.x;
                float n = fbm(q + vec2(t * 0.05, t * 0.012)) * 0.65 + fbm(q * 2.3 - vec2(t * 0.07, -t * 0.03) + 7.3) * 0.35;
                fog = FogC.a * (0.3 + 0.95 * smoothstep(0.32, 0.72, n)) + FogP.z * (1.0 - uv.y) * (1.0 - uv.y);
                fog *= mix(1.0, smoothstep(0.06, 0.55, sqrt(r2)), FogP.w);
                fog = clamp(fog, 0.0, 0.8);
                vec4 lm = texture2D(LightMap, uv * Misc.zw);
                c = mix(c, FogC.rgb + min(lm.rgb * (lm.a * lm.a * FogP.y), vec3(0.3)), fog);
            }
            if (RayP.w > 0.0)
            {
                float ray = texture2D(Rays, uv).r;
                // Open ways to the sun a little brighter, ways through trees and roofs a little darker,
                // and the light scattered in the fog itself.
                c *= 1.0 + RayP.rgb * (RayP.w * (ray - 0.7) * 1.2);
                c += RayP.rgb * (RayP.w * ray * ray * fog * 2.5);
            }
            // Sunbeams: soft shafts fanning out from the sun beyond the top of the picture, swaying
            // slowly, strongest near the top and fading as they fall. Trees and roofs in the way
            // break them up; dust glitters where they shine. They lighten like light through a
            // window (a screen blend), so bright ground never burns out to white.
            if (BeamP.x > 0.0)
            {
                vec2 v = (uv - BeamP.yz) * vec2(Frame.x, 1.0);
                float dist = length(v);
                float a = atan(v.x, v.y);
                float n1 = vnoise(vec2(a * 16.0 + t * 0.025, t * 0.045));
                float n2 = vnoise(vec2(a * 38.0 - t * 0.04, 4.7 + t * 0.06));
                float n3 = vnoise(vec2(a * 7.0, 9.1 + t * 0.02));
                float pat = smoothstep(0.48, 0.78, n1 * 0.6 + n2 * 0.4) * (0.6 + 0.4 * n3);
                float fall = smoothstep(2.2, 0.3, dist);
                float occ = mix(0.35, 1.0, smoothstep(0.35, 0.8, texture2D(Rays, uv).r));
                float beam = BeamP.x * pat * fall * occ * 1.5;
                vec3 light = RayP.rgb * beam;
                // A breath of shade between the shafts, so they read as shafts.
                c *= 1.0 - BeamP.x * 0.22 * (1.0 - pat) * fall;
                // The air glows faintly on the sun's side.
                light += RayP.rgb * BeamP.x * 0.14 * smoothstep(1.1, 0.15, dist);
                // Dust: single game pixels drifting with the breeze, twinkling, only inside the beams.
                if (BeamP.w > 0.0)
                {
                    vec2 drift = vec2(t * 2.4 + sin(t * 0.37) * 4.0, -t * 1.1);
                    vec2 gp = floor(wp + drift);
                    vec2 cell = floor(gp / 15.0);
                    float h = hash(cell);
                    vec2 at = floor(vec2(hash(cell + 3.1), hash(cell + 7.9)) * 15.0);
                    if (h > 0.72 && abs(gp.x - cell.x * 15.0 - at.x) < 0.5 && abs(gp.y - cell.y * 15.0 - at.y) < 0.5)
                    {
                        float tw = 0.5 + 0.5 * sin(t * (1.5 + h * 2.0) + h * 40.0);
                        light += RayP.rgb * (smoothstep(0.15, 0.6, pat) * fall * occ * BeamP.w * tw * 1.2);
                    }
                }
                c = c + light * (1.0 - clamp(c, 0.0, 1.0) * 0.6);
            }
            c *= Gain.w;

            // Highlights roll off gently instead of clipping.
            float knee = Extra.y;
            vec3 over = max(c - knee, 0.0);
            vec3 soft = min(c, vec3(knee)) + (1.0 - knee) * (1.0 - exp(-over / (1.0 - knee)));
            c = mix(c, soft, Frame.w);

            // Colour: saturation, more for the dull colours, then contrast.
            l = dot(c, {{Luma}});
            float chroma = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
            c = mix(vec3(l), c, Look.x + Extra.x * (1.0 - clamp(chroma * 2.0, 0.0, 1.0)));
            c = (c - 0.5) * Look.y + 0.5;
            vec3 cc = clamp(c, 0.0, 1.0);
            c = mix(c, cc * cc * (3.0 - 2.0 * cc), Misc.x);

            // Split toning: tinted shadows, tinted highlights.
            float lc = clamp(l, 0.0, 1.0);
            float sh = 1.0 - smoothstep(0.0, 0.5, lc);
            float hi = smoothstep(0.5, 1.0, lc);
            c += Shade.rgb * sh;
            c *= mix(vec3(1.0), High.rgb, hi);
            c = c * Gain.rgb + Lift.rgb * (1.0 - lc);

            // Vignette and grain.
            c *= 1.0 - Look.w * r2 * r2;
            float n = fract(sin(dot(floor(gl_FragCoord.xy) + Frame.y * vec2(61.0, 37.0), vec2(12.9898, 78.233))) * 43758.5453);
            c += (n - 0.5) * High.w * (1.0 - lc * 0.6);

            // The vignette's fog: slow drifts of its colour rolling in from the edges, then its shade.
            if (VigP.z > 0.0)
            {
                vec2 q = uv * vec2(Frame.x, 1.0) * 3.0;
                float fn = fbm(q + vec2(t * 0.05, t * 0.021)) * 0.6 + fbm(q * 2.1 - vec2(t * 0.08, -t * 0.035) + 5.1) * 0.4;
                float vf = VigP.z * smoothstep(vin - 0.3, vin + 1.0, vr) * (0.3 + 0.95 * smoothstep(0.3, 0.76, fn));
                c = mix(c, VigC.rgb * 0.85 + 0.13, clamp(vf, 0.0, 0.93));
            }
            c = mix(c, VigC.rgb, clamp(VigP.x * ve, 0.0, 0.97));

            // The world in ink: lines round everything, strokes that follow its light and shade, a pixel of the game wide,
            // on old paper; and the round where its colours have come back, creeping out unevenly, wet and bright at the edge.
            if (InkP.x > 0.0)
            {
                vec2 size = vec2(InkP.w, floor(InkP.w / Frame.x + 0.5));
                vec2 px = floor(uv * size);
                vec2 at = (px + 0.5) / size, sx = vec2(1.0 / size.x, 0.0), sy = vec2(0.0, 1.0 / size.y);
                vec2 q = (at - InkC.xy) * vec2(Frame.x, 1.0);
                float dist = length(q);
                float lone = fbm(q * 9.0 + 3.7);
                float reach = InkP.y * (0.86 + 0.28 * lone);
                // Drawn after the picture as it was before the light fell on it, so the darkest hall is a drawing too.
                float own = dot(texture2D(Flat, at).rgb, {{Luma}});
                float by = max(max(dot(texture2D(Flat, at + sx).rgb, {{Luma}}), dot(texture2D(Flat, at - sx).rgb, {{Luma}})),
                    max(dot(texture2D(Flat, at + sy).rgb, {{Luma}}), dot(texture2D(Flat, at - sy).rgb, {{Luma}})));
                float line = smoothstep(0.08, 0.19, by - own);
                float tone = smoothstep(0.02, 0.46, own) * 0.66 + smoothstep(InkC.z, InkC.w, dot(c, {{Luma}})) * 0.46;
                tone = clamp(tone + (fbm(px * 0.045) - 0.5) * 0.22 - 0.36 * smoothstep(0.28, 1.0, dist), 0.0, 1.0);
                float a = mod(px.x + px.y, 4.0), b = mod(px.x - px.y + 400.0, 4.0), e = mod(px.x + px.y, 2.0);
                float stroke = 0.0;
                if (tone < 0.08) stroke = 1.0;
                else if (tone < 0.20) stroke = (e < 0.5 || b < 0.5) ? 1.0 : 0.25;
                else if (tone < 0.38) stroke = a < 1.5 ? 0.86 : 0.08;
                else if (tone < 0.58) stroke = a < 0.5 ? 0.62 : 0.0;
                stroke = max(stroke, line);
                vec3 paper = mix(vec3(0.80, 0.66, 0.45), vec3(0.95, 0.87, 0.69), smoothstep(0.25, 0.90, tone)) * (0.96 + 0.08 * hash(floor(px * 0.5)));
                vec3 drawn = mix(paper, vec3(0.12, 0.06, 0.045), stroke);
                float wet = step(dist, reach);
                float rim = smoothstep(0.035, 0.0, abs(dist - reach));
                vec3 lit = c + InkG.rgb * (rim * InkG.a);
                drawn = mix(drawn, vec3(0.10, 0.04, 0.03), rim * 0.85);
                c = mix(c, mix(drawn, lit, wet), InkP.x);
            }
            gl_FragColor = vec4(c + ({{Noise}} - 0.5) / 255.0, 1.0);
        }
        """;

    /// <summary>Builds the shaders and checks that they really draw what they should.</summary>
    public static void Init(GraphicsDevice gd)
    {
        try
        {
            _lightFx = GlslEffect.Build(gd, LightCode, new[] { "MapScale", "Light", "Fx", "World", "Refl", "Tint" }, new[] { "LightMap", "FxMap" });
            _raysFx = GlslEffect.Build(gd, RaysCode, new[] { "Sun", "Mask" }, Array.Empty<string>());
            _brightFx = GlslEffect.Build(gd, BrightCode, new[] { "Texel", "Bright" }, Array.Empty<string>());
            _downFx = GlslEffect.Build(gd, DownCode, new[] { "Texel" }, Array.Empty<string>());
            _upFx = GlslEffect.Build(gd, UpCode, new[] { "Texel" }, Array.Empty<string>());
            _finalFx = GlslEffect.Build(gd, FinalCode, new[] { "Look", "Gain", "Lift", "Shade", "High", "Frame", "Extra", "FogC", "FogP", "RayP", "World", "Misc", "BeamP", "VigP", "VigC", "InkP", "InkC", "InkG" },
                new[] { "Bloom", "Avg", "LightMap", "Rays", "Soft", "Flat" });
            Available = SelfTest(gd);
            if (!Available) Console.WriteLine("Shaders drew the wrong colours here, so the world is drawn without them.");
            else
            {
                _hdr = TryHdr(gd) ? SurfaceFormat.HalfVector4 : SurfaceFormat.Color;
                Console.WriteLine(Hdr ? "Shaders on, with light brighter than white." : "Shaders on.");
            }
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
            _lightFx.Set("FxMap", map);
            _lightFx.Set("Fx", Vector4.Zero);
            _lightFx.Set("World", Vector4.Zero);
            _lightFx.Set("Refl", Vector4.Zero);
            _lightFx.Set("Tint", Vector4.One);
            gd.SamplerStates[1] = SamplerState.LinearClamp;
            gd.SamplerStates[2] = SamplerState.LinearClamp;
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _lightFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            var lit = new Color[16];
            target.GetData(lit);

            // The other passes only have to draw without failing; the last one must leave white white.
            gd.Clear(Color.Black);
            _brightFx!.Set("Texel", new Vector4(0.25f, 0.25f, 0, 0));
            _brightFx.Set("Bright", new Vector4(0.5f, 0.2f, 1, 0));
            sb.Begin(effect: _brightFx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            _raysFx!.Set("Sun", new Vector4(0.5f, -0.5f, 0.3f, 0.97f));
            _raysFx.Set("Mask", new Vector4(0.3f, 0.85f, 0.7f, 0));
            foreach (var fx in new[] { _downFx!, _upFx!, _raysFx })
            {
                if (fx != _raysFx) fx.Set("Texel", new Vector4(0.25f, 0.25f, 0, 0));
                sb.Begin(effect: fx);
                sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
                sb.End();
            }

            gd.Clear(Color.Black);
            SetFinal(new Grade(1, 1, Vector3.One, Vector3.Zero, 0, 0, 1), map, map, map, map, map, Vector4.One, Vector2.Zero, 0, 1, 0, 0, test: true);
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
            gd.Textures[2] = null;
            gd.Textures[3] = null;
            gd.Textures[4] = null;
            gd.Textures[5] = null;
            if (previous.Length > 0) gd.SetRenderTargets(previous);
            else gd.SetRenderTarget(null);
        }
    }

    /// <summary>
    /// Whether a target can keep colours brighter than white and add them up: two draws of a
    /// colour twice as bright as white must read back four times as bright.
    /// </summary>
    static bool TryHdr(GraphicsDevice gd)
    {
        var previous = gd.GetRenderTargets();
        try
        {
            using var sb = new SpriteBatch(gd);
            using var rt = new RenderTarget2D(gd, 4, 4, false, SurfaceFormat.HalfVector4, DepthFormat.None);
            using var fx = GlslEffect.Build(gd, "void main() { gl_FragColor = vec4(2.0, 0.5, 0.25, 1.0); }", Array.Empty<string>(), Array.Empty<string>());
            gd.SetRenderTarget(rt);
            gd.Clear(Color.Black);
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.PointClamp, effect: fx);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            sb.End();
            gd.SetRenderTarget(null);
            var px = new HalfVector4[16];
            rt.GetData(px);
            var v = px[5].ToVector4();
            return MathF.Abs(v.X - 4) < 0.1f && MathF.Abs(v.Y - 1) < 0.05f;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            if (previous.Length > 0) gd.SetRenderTargets(previous);
            else gd.SetRenderTarget(null);
        }
    }

    static bool Near(int v, int target, int within) => Math.Abs(v - target) <= within;

    static void Ensure(ref RenderTarget2D? rt, GraphicsDevice gd, int w, int h, SurfaceFormat format)
    {
        w = Math.Max(1, w);
        h = Math.Max(1, h);
        if (rt != null && rt.Width == w && rt.Height == h && rt.Format == format) return;
        rt?.Dispose();
        rt = new RenderTarget2D(gd, w, h, false, format, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    }

    /// <summary>Forgets last frame's world. Call as each frame begins.</summary>
    public static void NewFrame()
    {
        Pending = null;
        _frame++;
    }

    static int _frame;

    /// <summary>Sends the scene to a target of its own. Call before drawing the scene.</summary>
    public void BeginScene(GraphicsDevice gd)
    {
        _outer = gd.GetRenderTargets();
        if (_outer.Length > 0 && _outer[0].RenderTarget is RenderTarget2D rt) (_w, _h) = (rt.Width, rt.Height);
        else (_w, _h) = (gd.PresentationParameters.BackBufferWidth, gd.PresentationParameters.BackBufferHeight);

        // Lit at the size it will have on the screen, as far as that stays reasonable.
        int zoom = Math.Max(1, Zoom);
        _k = Math.Max(1, Math.Min(HighmeadowGame.Scale * zoom, Math.Min(MaxW / Math.Max(1, _w), MaxH / Math.Max(1, _h))));
        _area = new Rectangle(0, 0, _w * zoom, _h * zoom);
        int W = _w * _k, H = _h * _k;

        Ensure(ref _scene, gd, _w, _h, SurfaceFormat.Color);
        Ensure(ref _lit, gd, W, H, _hdr);
        Ensure(ref _out, gd, W, H, SurfaceFormat.Color);
        _levels = 0;
        for (int i = 0, bw = W / 2, bh = H / 2; i < BloomLevels && bw >= 8 && bh >= 8; i++, bw /= 2, bh /= 2)
        {
            Ensure(ref _bloom[i], gd, bw, bh, _hdr);
            _levels++;
        }
        for (int i = 0, bw = W / 2, bh = H / 2; i < AvgLevels; i++, bw /= 2, bh /= 2)
            Ensure(ref _avg[i], gd, bw, bh, _hdr);
        Ensure(ref _rays, gd, W / 4, H / 4, SurfaceFormat.Color);

        gd.SetRenderTarget(_scene);
        gd.Clear(Color.Black);
    }

    /// <summary>
    /// Lights the scene with the light map (or copies it as it is, when there's none) into the lit
    /// target, at full size, which stays in place for the glows drawn on top.
    /// </summary>
    /// <param name="dark">How dark it is, 0 to 1: lamps brighten and warm the air more at night.</param>
    static Texture2D? _white, _none, _black, _noLamps;

    static Texture2D OneTexel(GraphicsDevice gd, ref Texture2D? t, Color c)
    {
        if (t == null)
        {
            t = new Texture2D(gd, 1, 1);
            t.SetData(new[] { c });
        }
        return t;
    }

    /// <param name="fx">The effects map (heat, water), the same size as the light map, or null for none.</param>
    /// <param name="cam">The camera, in world pixels, to pin the water's patterns to the ground.</param>
    /// <param name="g">The look of the moment, for the colour of the sky's light and the heat of lamps.</param>
    public void Light(SpriteBatch sb, in Grade g, RenderTarget2D? map, float dark, RenderTarget2D? fx = null, Vector2 cam = default, float time = 0)
    {
        var gd = sb.GraphicsDevice;
        _map = map;
        _cam = cam;
        _time = time;
        _mapScale = map == null ? Vector4.One : new Vector4(1, 1, _w / (map.Width * 2f), _h / (map.Height * 2f));
        gd.SetRenderTarget(_lit);
        gd.Clear(Color.Black);
        if (map != null || fx != null)
        {
            // With room above white, lamps may burn hotter, and the glow and the roll-off take it from there.
            float hot = Hdr ? 1.2f : 1f;
            var sizeOf = (Texture2D?)map ?? fx!;
            _lightFx!.Set("LightMap", map ?? OneTexel(gd, ref _white, Color.White));
            _lightFx.Set("MapScale", new Vector4(_w / (sizeOf.Width * 2f), _h / (sizeOf.Height * 2f), 0, 0));
            _lightFx.Set("Light", map == null ? Vector4.Zero : new Vector4(0.12f * dark * hot, 0.08f * dark * hot, Hdr ? 0 : 1.5f / 255f, 0.35f * dark));
            _lightFx.Set("FxMap", fx ?? OneTexel(gd, ref _none, Color.Transparent));
            int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
            _lightFx.Set("Fx", fx == null ? Vector4.Zero : new Vector4(time % 600f, 1.0f / vw, 0.35f / vw, 1 - dark));
            _lightFx.Set("World", new Vector4(cam.X, cam.Y, vw, vh));
            _lightFx.Set("Refl", fx == null ? Vector4.Zero : new Vector4(0, 2f / vh, 0.34f, 0));
            _lightFx.Set("Tint", new Vector4(g.SkyTint, g.LampHeat));
            gd.SamplerStates[1] = SamplerState.LinearClamp;
            gd.SamplerStates[2] = SamplerState.LinearClamp;
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _lightFx);
        }
        else sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp);
        sb.Draw(_scene!, new Rectangle(0, 0, _lit!.Width, _lit.Height), Color.White);
        sb.End();
        gd.Textures[1] = null;
        gd.Textures[2] = null;
    }

    /// <summary>
    /// Adds the glow and the colour grade into the finished picture, which waits for the frame to
    /// be shown; the target the scene was going to is left clear for whatever is drawn over it.
    /// </summary>
    public void Finish(SpriteBatch sb, in Grade g)
    {
        var gd = sb.GraphicsDevice;
        int W = _lit!.Width, H = _lit.Height;

        // The glow: the bright parts at half size, stepped down to a tiny picture and back up
        // again, each step adding its own wider, softer layer.
        float norm = 0, wsum = 1;
        for (int i = 0; i < _levels; i++) { norm += wsum; wsum *= BloomWeight; }
        gd.SetRenderTarget(_bloom[0]);
        _brightFx!.Set("Texel", new Vector4(1f / W, 1f / H, 0, 0));
        _brightFx.Set("Bright", new Vector4(g.Threshold + (Hdr ? 0.12f : 0), 0.25f, 1f / norm, 1f));
        sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp, effect: _brightFx);
        sb.Draw(_lit, new Rectangle(0, 0, _bloom[0]!.Width, _bloom[0]!.Height), Color.White);
        sb.End();
        for (int i = 1; i < _levels; i++) Step(sb, _downFx!, _bloom[i - 1]!, _bloom[i]!, BlendState.Opaque, Color.White);
        for (int i = _levels - 2; i >= 0; i--) Step(sb, _upFx!, _bloom[i + 1]!, _bloom[i]!, BlendState.Additive, Color.White * BloomWeight);

        // The surroundings of each spot: the whole picture, stepped down and left soft.
        Step(sb, _downFx!, _lit, _avg[0]!, BlendState.Opaque, Color.White);
        for (int i = 1; i < AvgLevels; i++) Step(sb, _downFx!, _avg[i - 1]!, _avg[i]!, BlendState.Opaque, Color.White);

        // The sun's shafts, at a quarter of the size, from the soft half-size picture.
        bool rays = g.Rays > 0.002f || g.Beams > 0.002f;
        if (rays)
        {
            gd.SetRenderTarget(_rays);
            _raysFx!.Set("Sun", new Vector4(g.Sun.X, g.Sun.Y, g.Sun.Z, 0.97f));
            _raysFx.Set("Mask", new Vector4(0.3f, 0.85f, 0.7f, 0));
            sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp, effect: _raysFx);
            sb.Draw(_avg[0]!, new Rectangle(0, 0, _rays!.Width, _rays.Height), Color.White);
            sb.End();
        }

        // The grade, into the finished picture.
        gd.SetRenderTarget(_out);
        var gdv = gd;
        SetFinal(g, _bloom[0]!, _avg[AvgLevels - 1]!, _avg[2]!, _map ?? OneTexel(gdv, ref _noLamps, new Color(255, 255, 255, 0)),
            rays ? _rays! : OneTexel(gdv, ref _black, Color.Black), _mapScale, _cam, _time,
            _w / (float)_h, (_frame % 997) * 0.37f, Hdr ? 1 : 0, flat: _scene);
        sb.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.PointClamp, effect: _finalFx);
        sb.Draw(_lit, Vector2.Zero, Color.White);
        sb.End();
        gd.Textures[0] = null;
        gd.Textures[1] = null;
        gd.Textures[2] = null;
        gd.Textures[3] = null;
        gd.Textures[4] = null;
        gd.Textures[5] = null;
        gd.Textures[6] = null;

        if (_outer.Length > 0) gd.SetRenderTargets(_outer);
        else gd.SetRenderTarget(null);
        gd.Clear(Color.Transparent);
        Pending = this;
    }

    static void Step(SpriteBatch sb, Effect fx, RenderTarget2D from, RenderTarget2D to, BlendState blend, Color tint)
    {
        sb.GraphicsDevice.SetRenderTarget(to);
        fx.Set("Texel", new Vector4(0.5f / from.Width + 0.5f / to.Width, 0.5f / from.Height + 0.5f / to.Height, 0, 0));
        sb.Begin(blendState: blend, samplerState: SamplerState.LinearClamp, effect: fx);
        sb.Draw(from, new Rectangle(0, 0, to.Width, to.Height), tint);
        sb.End();
    }

    static void SetFinal(in Grade g, Texture2D bloom, Texture2D avg, Texture2D soft, Texture2D lamps, Texture2D rays, Vector4 mapScale, Vector2 cam, float time,
        float aspect, float noise, float hdr, bool test = false, Texture2D? flat = null)
    {
        var fx = _finalFx!;
        fx.Set("Soft", soft);
        fx.Set("VigP", test ? Vector4.Zero : VigP);
        fx.Set("VigC", test ? Vector4.Zero : VigC);
        var ink = test ? default : Ink;
        fx.Set("InkP", new Vector4(ink.Amount, ink.Radius, ink.Wave, flat?.Width ?? HighmeadowGame.ViewW));
        fx.Set("Flat", flat ?? soft);
        fx.Set("InkC", new Vector4(ink.Center, ink.Dark, Math.Max(ink.Dark + 0.01f, ink.Light)));
        fx.Set("InkG", new Vector4(ink.Glow.ToVector3(), Math.Min(1, ink.Wave)));
        fx.Set("Bloom", bloom);
        fx.Set("Avg", avg);
        fx.Set("LightMap", lamps);
        fx.Set("Rays", rays);
        fx.Set("FogC", new Vector4(g.FogColor, g.Fog));
        fx.Set("FogP", new Vector4(g.FogScale, g.FogGlow, g.Aerial, g.Clearing));
        fx.Set("RayP", new Vector4(g.RayColor, g.Rays));
        fx.Set("BeamP", new Vector4(g.Beams, g.BeamFrom.X, g.BeamFrom.Y, g.Motes));
        fx.Set("World", new Vector4(cam.X, cam.Y, HighmeadowGame.ViewW, HighmeadowGame.ViewH));
        fx.Set("Misc", new Vector4(g.Curve, 0, mapScale.Z, mapScale.W));
        fx.Set("Look", new Vector4(g.Saturation, g.Contrast, g.Bloom, g.Vignette));
        fx.Set("Gain", new Vector4(g.Gain, g.Exposure));
        fx.Set("Lift", new Vector4(g.Lift, g.Clarity));
        fx.Set("Shade", new Vector4(g.Shadows, g.Mist));
        fx.Set("High", new Vector4(g.Highlights, g.Grain));
        fx.Set("Frame", new Vector4(aspect, noise, g.Fringe, hdr));
        fx.Set("Extra", new Vector4(g.Vibrance, 0.78f, time % 3600f, g.Clouds));
        for (int i = 1; i <= 5; i++) fx.GraphicsDevice.SamplerStates[i] = SamplerState.LinearClamp;
        fx.GraphicsDevice.SamplerStates[6] = SamplerState.PointClamp;
    }

    /// <summary>
    /// Shows the world finished this frame, if there is one, where the view lands on the screen.
    /// </summary>
    /// <param name="view">Where the whole view goes, in screen pixels.</param>
    /// <param name="scale">Screen pixels to a view pixel.</param>
    public static void DrawPending(SpriteBatch sb, Rectangle view, float scale, Color tint, BlendState blend)
    {
        if (Pending is not { _out: { } pic } p) return;
        var r = new Rectangle(view.X + (int)(p._area.X * scale), view.Y + (int)(p._area.Y * scale),
            (int)MathF.Round(p._area.Width * scale), (int)MathF.Round(p._area.Height * scale));
        bool close = CutZoom > 1.001f;
        // A close-up: the finished world, bigger, about the speaker's face.
        if (close) r = Closer(r, new Vector2(view.X, view.Y), scale);
        sb.Begin(blendState: blend, samplerState: close ? SamplerState.PointClamp : SamplerState.LinearClamp);
        sb.Draw(pic, r, tint);
        sb.End();
    }

    /// <summary>The look of the moment in the chosen shader pack.</summary>
    public static Grade GradeFor(Season season, Weather weather, float hour, float night, bool inside)
        => ShaderPacks.For(Pack, season, weather, hour, night, inside, Strength, Sunbeams);
}
