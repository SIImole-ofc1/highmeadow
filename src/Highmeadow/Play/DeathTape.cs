using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// The dying tape the last picture is on. The picture itself is kept (<see cref="Keep"/>), the colour drains out of it, and
/// what's drawn over it goes onto the same tape: its lines slip sideways, whole blocks of it hang behind, its colours
/// come apart, it stands still for a moment and catches up. On a machine without shaders the lines still slip.
/// </summary>
sealed class DeathTape : IDisposable
{
    RenderTarget2D? _still, _late;
    readonly Layer _stage = new();
    static Effect? _drain, _tape;
    static AlphaTestEffect? _sieve;
    static readonly BlendState OnlyColours = new() { ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.Zero, AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.Zero, ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue };
    static bool _tried;

    /// <summary>How the tape runs just now.</summary>
    public struct Run
    {
        /// <summary>How badly the lines slip, how many pixels the colours are apart (a half: only the red ones), and how many blocks hang behind (0 to 1).</summary>
        public float Slip, Split, Late;
        /// <summary>So many pixels the whole picture has rolled.</summary>
        public float Roll;
        /// <summary>Specks, dark lines, where the pale band is, and how white it all is.</summary>
        public float Specks, Lines, Band, White;
        /// <summary>Another number: other lines slip.</summary>
        public float Seed;
    }

    /// <summary>What has become of the picture under it all.</summary>
    public struct Fade
    {
        /// <summary>How far it has sunk into the dark, and how far the brambles have grown (0 to 1).</summary>
        public float Sunk, Grown;
        /// <summary>From here the colours run back, so far.</summary>
        public Vector2 From;
        public float Back;
    }

    const string DrainCode = @"
float Any(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void main() {
  vec2 uv = vTexCoord0.xy, px = floor(uv * Size.xy);
  vec3 c = texture2D(Texture, uv).rgb;
  float g = dot(c, vec3(0.30, 0.59, 0.11));
  float red = clamp((c.r - max(c.g, c.b)) * 2.6 - 0.12, 0.0, 1.0);
  // Cold ash, and only what's red keeps something of its colour.
  vec3 ash = mix(vec3(0.055, 0.030, 0.058), vec3(0.60, 0.50, 0.52), g);
  ash = mix(ash, vec3(c.r * 0.90 + 0.06, c.g * 0.28, c.b * 0.32), red * 0.85);
  vec2 e = abs(uv - 0.5) * 2.0;
  float grid = (mod(px.x, 2.0) * 2.0 + mod(px.y, 2.0) * 3.0) / 6.0 - 0.4;
  float dim = 1.0 - 0.62 * max(e.x * e.x * 0.9, e.y * e.y * 0.85);
  dim = floor((dim + grid * 0.10) * 9.0) / 9.0;
  vec3 dead = ash * 0.50 * dim;
  vec2 d = px - Back.xy;
  float far = length(d * vec2(1.0, 1.12)) + (Any(floor(px / 3.0)) - 0.5) * 11.0;
  float lit = step(far, Back.z);
  vec3 o = mix(c, dead, Look.x * (1.0 - lit));
  // The edge of the light, where the colours come back.
  float rim = lit * clamp(1.0 - (Back.z - far) / 16.0, 0.0, 1.0);
  o = mix(o, vec3(1.0, 0.86, 0.52), rim * 0.75);
  vec4 t = texture2D(Hedge, uv);
  if (t.a > 0.0 && 1.0 - t.a < Look.y) {
    float fresh = clamp(1.0 - (Look.y - (1.0 - t.a)) / 0.05, 0.0, 1.0) * (1.0 - lit);
    vec3 b = t.rgb * mix(vec3(0.86, 0.80, 0.86), vec3(1.10, 1.22, 0.86), lit);
    o = b + vec3(0.34, 0.07, 0.06) * fresh;
  }
  gl_FragColor = vec4(o, 1.0);
}";

    const string TapeCode = @"
float Any(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
vec2 In(float x, float y) { return (vec2(clamp(x, 0.0, Size.x - 1.0), y) + 0.5) / Size.xy; }
void main() {
  vec2 px = floor(vTexCoord0.xy * Size.xy);
  float y = mod(px.y + Tear.w, Size.y);
  // Strips of lines that slip sideways, some a little and a few a lot.
  float strip = floor(y / (3.0 + floor(Any(vec2(floor(y / 21.0), Size.w)) * 13.0)));
  float n = Any(vec2(strip, Size.w + 0.5));
  float off = 0.0;
  if (n < Tear.x * 0.42) off = floor((Any(vec2(strip + 7.0, Size.w)) - 0.5) * (n < Tear.x * 0.10 ? 120.0 : 26.0) * Tear.x);
  // In the pale band no line stands quite where it should.
  float in_band = step(Fx.z, y) * step(y, Fx.z + 12.0);
  off += in_band * floor((Any(vec2(y, floor(Size.z * 24.0))) - 0.5) * 5.0 * min(1.0, Fx.x));
  float x = px.x + off;
  float s = Tear.y + (off != 0.0 ? 1.0 : 0.0) * min(1.0, Tear.x * 2.0);
  // Blocks that hang behind show what was there a while ago.
  vec2 cell = floor(vec2(x / 24.0, y / 12.0));
  vec3 c;
  if (Any(cell + vec2(Size.w * 1.7, Size.w)) < Tear.z) {
    float back = floor((Any(cell + vec2(3.0, Size.w)) - 0.5) * 34.0);
    c = texture2D(Late, In(x + back, y)).rgb * vec3(1.06, 0.95, 0.98);
  } else {
    c = vec3(texture2D(Texture, In(x - ceil(s), y)).r, texture2D(Texture, In(x, y)).g, texture2D(Texture, In(x + floor(s), y)).b);
  }
  c *= 1.0 - Fx.y * mod(px.y + floor(Size.z * 14.0), 2.0);
  c += in_band * 0.045 * min(1.0, Fx.x);
  // Specks and scratches of a worn tape.
  float speck = Any(vec2(floor(px.x / 2.0) + floor(Size.z * 24.0) * 3.1, px.y * 1.7 + floor(Size.z * 24.0)));
  c += step(1.0 - (0.0013 + 0.012 * in_band) * Fx.x, speck) * vec3(0.42, 0.38, 0.40);
  if (off != 0.0 && Any(vec2(floor(x / 9.0), y + Size.w)) < 0.05 * Tear.x) c += 0.30;
  c = mix(c, vec3(1.0, 0.94, 0.90), Fx.w);
  gl_FragColor = vec4(c, 1.0);
}";

    static bool Works
    {
        get
        {
            if (Plain) return false;
            if (_tried) return _tape != null;
            _tried = true;
            if (!WorldShader.Available) return false;
            try
            {
                _drain = GlslEffect.Build(Gfx.Device, DrainCode, new[] { "Size", "Look", "Back" }, new[] { "Hedge" });
                _tape = GlslEffect.Build(Gfx.Device, TapeCode, new[] { "Size", "Tear", "Fx" }, new[] { "Late" });
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("The tape of the death screen doesn't run here: " + e.Message);
                _drain = _tape = null;
            }
            return _tape != null;
        }
    }

    /// <summary>For looks at it: as it is on a machine without shaders.</summary>
    public static bool Plain;

    /// <summary>Has its shaders ready before they're needed.</summary>
    public static void GetReady() => _ = Works;

    static RenderTarget2D Sheet(GraphicsDevice gd, RenderTarget2D? old)
    {
        if (old != null && old.Width == HighmeadowGame.ViewW && old.Height == HighmeadowGame.ViewH) return old;
        old?.Dispose();
        return new RenderTarget2D(gd, HighmeadowGame.ViewW, HighmeadowGame.ViewH, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    }

    static void Copy(SpriteBatch sb, Texture2D from, RenderTarget2D to)
    {
        var gd = sb.GraphicsDevice;
        gd.SetRenderTarget(to);
        sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
        sb.Draw(from, new Rectangle(0, 0, to.Width, to.Height), Color.White);
        sb.End();
    }

    /// <summary>Whether it has a picture that fits the view.</summary>
    public bool Has => _still != null && _still.Width == HighmeadowGame.ViewW && _still.Height == HighmeadowGame.ViewH;

    /// <summary>Keeps the picture as it is just now, from the view it's being drawn on (between Begin and End).</summary>
    public void Keep(SpriteBatch sb)
    {
        var gd = sb.GraphicsDevice;
        var picture = gd.GetRenderTargets();
        sb.End();
        if (picture.Length > 0 && picture[0].RenderTarget is Texture2D view)
        {
            _still = Sheet(gd, _still);
            gd.SetRenderTarget(_still);
            gd.Clear(Color.Black);
            // The lit world waits under the view, bigger than it; what has been drawn since is on the view itself.
            var all = new Rectangle(0, 0, _still.Width, _still.Height);
            WorldShader.DrawPending(sb, all, 1, Color.White, BlendState.Opaque);
            sb.Begin(samplerState: SamplerState.PointClamp);
            sb.Draw(view, all, Color.White);
            sb.End();
            _late = Sheet(gd, _late);
            Copy(sb, _still, _late);
            gd.SetRenderTargets(picture);
        }
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>What's on the tape now is what the blocks that hang behind will show.</summary>
    void Remember(SpriteBatch sb)
    {
        if (_stage.Tex is not { } now) return;
        var gd = sb.GraphicsDevice;
        var picture = gd.GetRenderTargets();
        sb.End();
        _late = Sheet(gd, _late);
        Copy(sb, now, _late);
        gd.SetRenderTargets(picture);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    static Matrix Whole => Matrix.Identity;

    /// <summary>The picture, sunk into the dark, with the brambles over it; and what's drawn over that.</summary>
    /// <param name="hedge">The brambles (see <see cref="Art.DeathArt.Hedge"/>), or null while they're being painted.</param>
    public void Paint(SpriteBatch sb, in Fade fade, Texture2D? hedge, float time, bool remember, Action over)
    {
        if (remember) Remember(sb);
        var f = fade;
        _stage.Paint(sb, () =>
        {
            var all = new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
            if (_still != null && Works)
            {
                sb.End();
                var fx = _drain!;
                fx.Parameters["Size"].SetValue(new Vector4(all.Width, all.Height, time, 0));
                fx.Parameters["Look"].SetValue(new Vector4(f.Sunk, hedge != null ? f.Grown : 0, 0, 0));
                fx.Parameters["Back"].SetValue(new Vector4(f.From, f.Back, 0));
                fx.Parameters["Hedge"].SetValue(hedge ?? (Texture2D)_still);
                sb.GraphicsDevice.SamplerStates[1] = SamplerState.PointClamp;
                sb.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, effect: fx, transformMatrix: Whole);
                sb.Draw(_still, all, Color.White);
                sb.End();
                sb.Begin(samplerState: SamplerState.PointClamp);
            }
            else
            {
                sb.Fill(all, Color.Black);
                if (_still != null) sb.Draw(_still, all, Color.Lerp(Color.White, new Color(74, 40, 46), f.Back > 0 ? Math.Max(0, 1 - f.Back / all.Width) : f.Sunk));
                if (hedge != null && f.Grown > 0)
                {
                    // Only the parts of the brambles that have grown by now.
                    sb.End();
                    _sieve ??= new AlphaTestEffect(sb.GraphicsDevice) { AlphaFunction = CompareFunction.Greater, VertexColorEnabled = true };
                    _sieve.Projection = Matrix.CreateOrthographicOffCenter(0, all.Width, all.Height, 0, 0, 1);
                    _sieve.ReferenceAlpha = Math.Clamp((int)(255 * (1 - f.Grown)), 0, 254);
                    sb.Begin(SpriteSortMode.Deferred, OnlyColours, SamplerState.PointClamp, effect: _sieve);
                    sb.Draw(hedge, all, new Color(214, 200, 214));
                    sb.End();
                    sb.Begin(samplerState: SamplerState.PointClamp);
                }
            }
            over();
        });
    }

    /// <summary>What was painted last, the way the tape shows it.</summary>
    public void Play(SpriteBatch sb, in Run run, float time)
    {
        if (_stage.Tex is not { } stage) return;
        var all = new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
        if (Works && _late != null)
        {
            sb.End();
            var fx = _tape!;
            fx.Parameters["Size"].SetValue(new Vector4(all.Width, all.Height, time % 100, run.Seed));
            fx.Parameters["Tear"].SetValue(new Vector4(run.Slip, run.Split, run.Late, MathF.Round(run.Roll)));
            fx.Parameters["Fx"].SetValue(new Vector4(run.Specks, run.Lines, MathF.Round(run.Band), run.White));
            fx.Parameters["Late"].SetValue(_late);
            sb.GraphicsDevice.SamplerStates[1] = SamplerState.PointClamp;
            sb.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, effect: fx, transformMatrix: Whole);
            sb.Draw(stage, all, Color.White);
            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp);
            return;
        }
        // Without shaders: strips laid down one after another, some of them out of line.
        sb.Fill(all, Color.Black);
        var rng = new Random((int)(run.Seed * 977));
        for (int y = 0; y < all.Height;)
        {
            int h = Math.Min(all.Height - y, 4 + rng.Next(18)), off = rng.NextDouble() < run.Slip * 0.4 ? (int)((rng.NextDouble() - 0.5) * 40 * run.Slip) : 0;
            sb.Draw(stage, new Rectangle(off, y, all.Width, h), new Rectangle(0, y, all.Width, h), Color.White);
            y += h;
        }
        for (int y = (int)(time * 14) % 2; y < all.Height; y += 2) sb.Fill(0, y, all.Width, 1, Color.Black * run.Lines);
        sb.Fill(0, run.Band, all.Width, 12, Color.White * (0.045f * Math.Min(1, run.Specks)));
        if (run.White > 0) sb.Fill(all, Color.White * run.White);
    }

    public void Dispose()
    {
        _still?.Dispose();
        _late?.Dispose();
        _stage.Dispose();
    }
}
