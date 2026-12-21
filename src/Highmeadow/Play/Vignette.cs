using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// The player's vignette round the edges of the picture: its shade, how far in it reaches, the
/// blur and fog toward the edges, and its colour. With shaders it is part of the final grade; without
/// them a soft shaded frame with drifting fog is laid over the world instead (no blur).
/// </summary>
public static class Vignette
{
    public static readonly (string Name, Color Color)[] Colors =
    {
        ("Black", new Color(0, 0, 0)),
        ("Midnight", new Color(10, 16, 44)),
        ("Ember", new Color(92, 26, 8)),
        ("Blood", new Color(96, 0, 10)),
        ("Forest", new Color(10, 40, 18)),
        ("Violet", new Color(40, 12, 62)),
        ("Sepia", new Color(84, 56, 30)),
        ("Gold", new Color(178, 128, 40)),
        ("Frost", new Color(206, 226, 240)),
        ("Ash", new Color(96, 96, 104)),
        ("Rose", new Color(170, 70, 104)),
        ("Sea", new Color(10, 66, 80)),
    };

    public static readonly string[] Names = Colors.Select(c => c.Name).ToArray();

    static float Lv(int v) => Math.Clamp(v, 0, Settings.MaxLevel) / (float)Settings.MaxLevel;

    /// <summary>Hands this frame's vignette to the shaders.</summary>
    public static void Apply(Settings s)
    {
        var c = Colors[Math.Clamp(s.VignetteColor, 0, Colors.Length - 1)].Color.ToVector3();
        WorldShader.VigP = new Vector4(Lv(s.Vignette) * 0.92f, Lv(s.VignetteBlur), Lv(s.VignetteFog) * 0.9f, 0);
        WorldShader.VigC = new Vector4(c, Lv(s.VignetteReach));
    }

    static Texture2D? _tex;
    static Color[] _px = Array.Empty<Color>();
    static float _made = -1;
    static (int, int, int, int, int) _key;
    const int W = 96, H = 54;

    /// <summary>Without shaders: the vignette and its fog as a soft see-through frame over the world.</summary>
    public static void DrawPlain(SpriteBatch sb, int vw, int vh, float time, Settings s)
    {
        if (s.Vignette <= 0 && s.VignetteFog <= 0) return;
        var key = (s.Vignette, s.VignetteReach, s.VignetteFog, s.VignetteColor, 0);
        bool fog = s.VignetteFog > 0;
        if (_tex == null || key != _key || (fog && time - _made > 0.1f) || time < _made)
        {
            _key = key;
            _made = time;
            if (_tex == null) { _tex = new Texture2D(sb.GraphicsDevice, W, H); _px = new Color[W * H]; }
            var col = Colors[Math.Clamp(s.VignetteColor, 0, Colors.Length - 1)].Color.ToVector3();
            var fogCol = col * 0.85f + new Vector3(0.13f);
            float shade = Lv(s.Vignette) * 0.92f, reach = Lv(s.VignetteReach), fogLv = Lv(s.VignetteFog) * 0.9f;
            float vin = 1.2f + (0.12f - 1.2f) * reach;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f) / W - 0.5f, dy = (y + 0.5f) / H - 0.5f;
                    float vr = MathF.Sqrt(dx * dx * 4f + dy * dy * 3.39f);
                    float ve = Smooth(vin, vin + 0.8f, vr);
                    // Layered: fog first, the shade over it, as the shader does.
                    var rgb = Vector3.Zero;
                    float a = 0;
                    if (fog)
                    {
                        float qx = (x + 0.5f) / W * 1.78f * 3, qy = (y + 0.5f) / H * 3;
                        float n = Fbm(qx + time * 0.05f, qy + time * 0.021f) * 0.6f + Fbm(qx * 2.1f - time * 0.08f + 5.1f, qy * 2.1f + time * 0.035f + 5.1f) * 0.4f;
                        float vf = Math.Clamp(fogLv * Smooth(vin - 0.3f, vin + 1f, vr) * (0.3f + 0.95f * Smooth(0.3f, 0.76f, n)), 0, 0.93f);
                        rgb = fogCol * vf;
                        a = vf;
                    }
                    float sa = Math.Clamp(shade * ve, 0, 0.97f);
                    rgb = rgb * (1 - sa) + col * sa;
                    a = a + sa - a * sa;
                    _px[y * W + x] = new Color(rgb.X, rgb.Y, rgb.Z, a);
                }
            GlUpload.Set(_tex, null, _px);
        }
        sb.Draw(_tex, new Rectangle(0, 0, vw, vh), null, Color.White);
    }

    static float Smooth(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    static float Hash(float x, float y) { float h = MathF.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - MathF.Floor(h); }

    static float Noise(float x, float y)
    {
        float ix = MathF.Floor(x), iy = MathF.Floor(y), fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    static float Fbm(float x, float y)
    {
        float s = 0, amp = 0.5f;
        for (int i = 0; i < 4; i++) { s += amp * Noise(x, y); x = x * 2.03f + 17.1f; y = y * 2.03f + 9.2f; amp *= 0.5f; }
        return s / 0.9375f;
    }
}
