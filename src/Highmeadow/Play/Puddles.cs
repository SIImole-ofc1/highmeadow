using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Rain puddles. The ground has a lie of its own, low here and high there, and as it gets wet the
/// water stands in its dips: small pools first, that spread and run into one another the longer it
/// rains, long ones in the ruts of the roads and few in the grass. When the rain stops they shrink back
/// into the deepest dips again, always in the same places. They are real water: the sky of the hour with
/// its clouds is in them, and whoever and whatever stands behind them, upside down from its own feet;
/// raindrops and footsteps ring them and break the picture; after dark the lamps and windows shine in
/// them. The marsh has some in any weather, and so have the first days of spring, when the last of the
/// winter's snow lies about in patches and melts away: that's drawn here too.
/// </summary>
/// <remarks>
/// The lie of the land is three layers of noise read from one little table of dice, the same on the
/// graphics card (which finds the water for every pixel) as here (which finds it for a foot).
/// </remarks>
public sealed class Puddles
{
    // ───────────────────────── The lie of the land ─────────────────────────

    static readonly byte[] Dice = Roll();

    static byte[] Roll()
    {
        var d = new byte[256 * 256];
        new Random(90210).NextBytes(d);
        return d;
    }

    static float Cell(int x, int y) => Dice[((y & 255) << 8) | (x & 255)] / 255f;

    static float Value(float x, float y)
    {
        float ix = MathF.Floor(x), iy = MathF.Floor(y), fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int cx = (int)ix, cy = (int)iy;
        return MathHelper.Lerp(MathHelper.Lerp(Cell(cx, cy), Cell(cx + 1, cy), fx), MathHelper.Lerp(Cell(cx, cy + 1), Cell(cx + 1, cy + 1), fx), fy);
    }

    /// <summary>How low the ground lies at a world pixel, 0 to 1; on a road the dips run along it.</summary>
    static float Lie(float x, float y, float road)
    {
        float fine = Value(x / 6 + 90, y / 4 + 90);
        float g = road >= 1 ? 0 : Value(x / 48, y / 24) * 0.64f + Value(x / 16 + 40, y / 8 + 40) * 0.32f + fine * 0.04f;
        float r = road <= 0 ? 0 : Value(x / 48 + 130, y / 12 + 130) * 0.64f + Value(x / 24 + 170, y / 8 + 170) * 0.32f + fine * 0.04f;
        return MathHelper.Lerp(g, r, road);
    }

    /// <summary>How low a spot must lie to hold water when it's this wet.</summary>
    static float Need(float wet) => MathHelper.Lerp(0.93f, 0.636f, wet);

    /// <summary>What a tile without room for water takes off the lie of the land (one with a full weight takes nothing).</summary>
    const float Hard = 0.5f;

    // ───────────────────────── Rain and sun ─────────────────────────

    float _wet, _time;

    /// <summary>How wet the ground is, 0 (dry) to 1 (puddles at their widest).</summary>
    public float Wetness => _wet;

    /// <summary>For screenshots, and the morning after a rainy night: the ground soaked at once.</summary>
    public void Soak(float to = 1) => _wet = Math.Max(_wet, to);

    /// <summary>A new day: what the night left of yesterday's rain.</summary>
    public void Morning() => _wet *= 0.7f;

    struct Ring
    {
        public Vector2 At;
        public float Age, Life, Strength;
    }

    const int MaxRings = 6;
    readonly List<Ring> _rings = new();

    /// <summary>Something stepped or fell into a puddle: a ring spreads from there.</summary>
    public void Step(Vector2 at, float strength = 1)
    {
        if (_rings.Count >= MaxRings) _rings.RemoveAt(0);
        _rings.Add(new Ring { At = at, Life = 0.7f + 0.3f * strength, Strength = strength });
    }

    public void Update(float dt, GameState s)
    {
        _time += dt;
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.Age += dt;
            if (r.Age >= r.Life) _rings.RemoveAt(i);
            else _rings[i] = r;
        }
        if (s.World.IsInterior) return; // (it goes on raining outside, but nobody sees)
        // Three quarters of a minute of rain to fill them, four minutes of dry weather to empty them.
        bool rain = s.Weather == Weather.Rain && s.Clock.Season != Season.Winter;
        float thaw = s.Clock.Season == Season.Spring ? SeasonLook.For(s.Clock).SnowCover * 0.62f : 0;
        if (rain) _wet = Math.Min(1, _wet + dt / 45f);
        else _wet = _wet > thaw ? Math.Max(thaw, _wet - dt / 240f) : Math.Min(thaw, _wet + dt / 4f);
        if (s.Clock.Season == Season.Winter) _wet = 0;
    }

    // ───────────────────────── The map of what's in view ─────────────────────────

    const int T = World.Tile;
    World? _world;
    int _x0, _y0, _tw, _th;          // the tiles on the map: its first one, and how many
    Vector3[] _tiles = Array.Empty<Vector3>(); // each one's room for water, whether it's a road, and how wet it stays in dry weather
    bool[] _pools = Array.Empty<bool>();       // whether there's water on it now
    readonly Dictionary<long, (float Grass, float Road)> _deepest = new(); // the lowest spot of every tile seen so far
    float _mapped = -1, _mappedWet = -1, _snow;
    bool _any;
    Texture2D? _map;
    Color[] _px = Array.Empty<Color>();

    /// <summary>Looks over the land in view. Returns whether there's any water on it to draw.</summary>
    public bool Ready(GraphicsDevice gd, GameState s, WorldRenderer r, Vector2 cam)
    {
        var w = s.World;
        if (w.IsInterior || s.Clock.Season == Season.Winter || !Available) return false;
        _snow = r.Look.SnowCover;
        int x0 = (int)MathF.Floor(cam.X / T) - 2, y0 = (int)MathF.Floor(cam.Y / T) - 2;
        int tw = HighmeadowGame.ViewW / T + 6, th = HighmeadowGame.ViewH / T + 6;
        if (_world == w && x0 == _x0 && y0 == _y0 && tw == _tw && th == _th && _time - _mapped < 0.5f && _time >= _mapped && MathF.Abs(_wet - _mappedWet) < 0.04f) return _any;
        if (_world != w) _deepest.Clear();
        (_world, _x0, _y0, _mapped, _mappedWet) = (w, x0, y0, _time, _wet);
        if (tw != _tw || th != _th || _map == null)
        {
            (_tw, _th) = (tw, th);
            _tiles = new Vector3[tw * th];
            _pools = new bool[tw * th];
            _px = new Color[tw * th];
            _map?.Dispose();
            _map = new Texture2D(gd, tw, th);
        }
        if (_deepest.Count > 30000) _deepest.Clear();
        _any = false;
        for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                int n = j * tw + i;
                var t = _tiles[n] = r.RoomForWater(w, x0 + i, y0 + j);
                _px[n] = new Color(t.X, t.Y, t.Z, _snow > 0 ? r.RoomForSnow(w, x0 + i, y0 + j) : 0);
                float wet = Math.Max(_wet, t.Z);
                bool pool = false;
                if (t.X > 0 && wet > 0.02f)
                {
                    var (grass, road) = Deepest(x0 + i, y0 + j);
                    pool = (t.Y > 0.5f ? road : grass) - (1 - t.X) * Hard > Need(wet) - 0.01f;
                }
                _pools[n] = pool;
                _any |= pool;
            }
        _any |= _snow > 0;
        GlUpload.Set(_map, null, _px);
        return _any;
    }

    /// <summary>The lowest spot of a tile, as grass and as a road: looked for once.</summary>
    (float Grass, float Road) Deepest(int tx, int ty)
    {
        long key = ((long)tx << 32) | (uint)ty;
        if (_deepest.TryGetValue(key, out var d)) return d;
        for (int y = 0; y < T; y += 3)
            for (int x = 0; x < T; x += 4)
            {
                d.Grass = Math.Max(d.Grass, Lie(tx * T + x, ty * T + y, 0));
                d.Road = Math.Max(d.Road, Lie(tx * T + x, ty * T + y, 1));
            }
        return _deepest[key] = d;
    }

    /// <summary>Whether there's any water in a stretch of the world (in pixels) that's in view.</summary>
    public bool Near(float left, float right, float top, float bottom)
    {
        int i0 = Math.Max(0, (int)MathF.Floor(left / T) - _x0), i1 = Math.Min(_tw - 1, (int)MathF.Floor(right / T) - _x0);
        int j0 = Math.Max(0, (int)MathF.Floor(top / T) - _y0), j1 = Math.Min(_th - 1, (int)MathF.Floor(bottom / T) - _y0);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
                if (_pools[j * _tw + i]) return true;
        return false;
    }

    /// <summary>How deep the water is at a world pixel in view: above 0 there's a puddle.</summary>
    float Depth(Vector2 p)
    {
        // The tiles' values blend from middle to middle, as the graphics card reads them.
        float u = p.X / T - _x0 - 0.5f, v = p.Y / T - _y0 - 0.5f;
        int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v);
        if (i < 0 || j < 0 || i >= _tw - 1 || j >= _th - 1) return -1;
        float fu = u - i, fv = v - j;
        var t = Vector3.Lerp(Vector3.Lerp(_tiles[j * _tw + i], _tiles[j * _tw + i + 1], fu), Vector3.Lerp(_tiles[(j + 1) * _tw + i], _tiles[(j + 1) * _tw + i + 1], fu), fv);
        return Lie(MathF.Floor(p.X), MathF.Floor(p.Y), t.Y) - (1 - t.X) * Hard - Need(Math.Max(_wet, t.Z));
    }

    /// <summary>True when (x, y), in world pixels, is in a puddle just now.</summary>
    public bool In(World w, Vector2 p) => _any && _world == w && !w.IsInterior && Near(p.X, p.X, p.Y, p.Y) && Depth(p) > 0.004f;

    // ───────────────────────── Drawing ─────────────────────────

    static Effect? _fx;
    static Texture2D? _dice;
    public static bool Available => _fx != null;

    /// <summary>Builds the water. Where it can't be built there are no puddles.</summary>
    public static void Init(GraphicsDevice gd)
    {
        try
        {
            _dice = new Texture2D(gd, 256, 256);
            _dice.SetData(Dice.Select(b => new Color(b, b, b, (byte)255)).ToArray());
            _fx = GlslEffect.Build(gd, Code, new[] { "Map", "View", "Rain", "SkyA", "SkyB", "Mode", "Step0", "Step1", "Step2", "Step3", "Step4", "Step5" }, new[] { "Mirror", "Glows", "Dice" });
        }
        catch (Exception e)
        {
            _fx = null;
            Console.WriteLine("No puddles on this computer: " + e.Message);
        }
    }

    static readonly string[] Steps = { "Step0", "Step1", "Step2", "Step3", "Step4", "Step5" };

    // Map: the map's size in pixels, and where it lies in the world (wrapped, where the dice come round again).
    // View: one over the view's size, and from a pixel of the map to one of the view.
    // Rain: how wet, how hard it rains, the time, the season. SkyA: the sky's colour, and how cloudy. SkyB: the clouds' colour, and how the sun glitters (below 0: stars).
    // Mode: 1 to draw how much shines by itself instead, how bright the rims are, how far the camera has gone (for the clouds), how much old snow there is.
    const string Code = """
        float cell(vec2 i) { return texture2D(Dice, (mod(i, 256.0) + 0.5) / 256.0).r; }
        float value(vec2 p)
        {
            vec2 i = floor(p), f = p - i;
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(cell(i), cell(i + vec2(1.0, 0.0)), f.x), mix(cell(i + vec2(0.0, 1.0)), cell(i + vec2(1.0, 1.0)), f.x), f.y);
        }
        float b2(vec2 a) { a = floor(a); return fract(a.x / 2.0 + a.y * a.y * 0.75); }
        float bayer(vec2 a) { return b2(a * 0.5) * 0.25 + b2(a); }

        float depth(vec2 p)
        {
            vec4 t = texture2D(Texture, (p + 0.5) / Map.xy);
            if (t.r < 0.2) return -1.0;
            vec2 w = p + Map.zw;
            float fine = value(w / vec2(6.0, 4.0) + 90.0);
            float g = t.g >= 1.0 ? 0.0 : value(w / vec2(48.0, 24.0)) * 0.64 + value(w / vec2(16.0, 8.0) + 40.0) * 0.32 + fine * 0.04;
            float r = t.g <= 0.0 ? 0.0 : value(w / vec2(48.0, 12.0) + 130.0) * 0.64 + value(w / vec2(24.0, 8.0) + 170.0) * 0.32 + fine * 0.04;
            return mix(g, r, t.g) - (1.0 - t.r) * 0.5 - mix(0.93, 0.636, max(Rain.x, t.b));
        }

        // How thick the last of the winter's snow lies.
        float snow(vec2 p)
        {
            float room = texture2D(Texture, (p + 0.5) / Map.xy).a;
            if (room < 0.1) return -1.0;
            vec2 w = p + Map.zw;
            return value(w / vec2(48.0, 24.0) + 210.0) * 0.5 + value(w / vec2(24.0, 12.0) + 230.0) * 0.27 + value(w / vec2(8.0, 6.0) + 30.0) * 0.15 + value(w / vec2(3.0, 3.0) + 70.0) * 0.08
                - (1.0 - room) * 0.4 - mix(0.80, 0.37, Mode.w);
        }

        // A ring spreading from a spot, a pixel wide: it pushes the picture aside, bright on its crest and dark in the hollow behind it.
        void ring(vec2 p, vec2 c, float age, float size, float power, inout vec2 n, inout float l)
        {
            vec2 q = (p - c) * vec2(1.0, 1.9);
            float r = length(q) + 0.001, w = r - (0.6 + age * size);
            float s = (1.0 - age * age) * power;
            if (abs(w) < 0.75) l += s;
            else if (w < 0.0 && w > -2.0) l -= s * 0.45;
            n += q / r * exp(-w * w * 0.35) * s * 2.2;
        }

        void footfall(vec2 p, vec4 s, inout vec2 n, inout float l)
        {
            if (s.w > 0.0) { ring(p, s.xy, s.z, 15.0, s.w, n, l); ring(p, s.xy, s.z * 0.55, 15.0, s.w * 0.7, n, l); }
        }

        void main()
        {
            vec2 p = floor(vTexCoord0.xy * Map.xy);
            float d = depth(p);
            vec4 t = texture2D(Texture, (p + 0.5) / Map.xy);
            float dither = bayer(p);
            if (Mode.w > 0.0)
            {
                float h = snow(p);
                if (h > 0.0)
                {
                    if (Mode.x > 0.5) discard;
                    // It lies in soft humps, lit from the upper left, with a blue shade on the side towards us.
                    float slope = clamp((h - snow(p + vec2(3.0, 3.0))) * 9.0, -1.0, 1.0);
                    float tone = floor((slope * 0.5 + 0.5) * 3.0 + dither * 0.9) / 3.0;
                    vec3 c = mix(vec3(0.86, 0.90, 0.97), vec3(0.76, 0.83, 0.94), 1.0 - tone);
                    if (snow(p - vec2(1.0, 1.0)) <= 0.0) c = vec3(0.93, 0.96, 1.0);
                    if (snow(p + vec2(0.0, 1.0)) <= 0.0) c = vec3(0.54, 0.64, 0.84);
                    else if (snow(p + vec2(0.0, 2.0)) <= 0.0) c = vec3(0.68, 0.77, 0.92);
                    if (cell(p + floor(Rain.z * 1.5) * 3.0) > 0.9965) c = vec3(1.0);
                    gl_FragColor = vec4(c, 1.0);
                    return;
                }
                // Its shade on the ground below it, and the grass wet all round.
                if (Mode.x < 0.5 && d <= 0.0 && h > -0.05)
                {
                    float k = snow(p - vec2(0.0, 1.0)) > 0.0 ? 0.42 : h > -0.022 ? 0.2 : 0.1;
                    gl_FragColor = vec4(vec3(0.03, 0.05, 0.08) * k, k);
                    return;
                }
            }
            if (d <= 0.0)
            {
                // Round the water the earth is soaked and dark, the road further out than the grass.
                float reach = mix(0.035, 0.085, t.g);
                if (Mode.x > 0.5 || d < -reach || Rain.x + t.b < 0.02) discard;
                float k = floor((1.0 + d / reach) * 3.0 + dither * 0.9) / 3.0;
                gl_FragColor = vec4(vec3(0.05, 0.035, 0.03) * k * 0.4, k * 0.4);
                return;
            }

            vec2 w = p + Map.zw;
            float time = Rain.z;
            vec2 n = (vec2(value(w / vec2(8.0, 4.0) + time * 0.6), value(w / vec2(6.0, 4.0) + vec2(50.0, 20.0 - time * 0.5))) - 0.5) * 1.5;
            float l = 0.0, crown = 0.0;
            if (Rain.y > 0.0)
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        vec2 id = floor(w / vec2(12.0, 8.0)) + vec2(float(i), float(j));
                        float tt = time * 1.15 + cell(id + 19.0) * 13.0, k = floor(tt);
                        if (cell(id + vec2(k * 13.0, 50.0)) > Rain.y) continue;
                        vec2 c = (id + vec2(cell(id + vec2(k * 7.0, k * 3.0)), cell(id + vec2(k * 5.0 + 90.0, k * 11.0)))) * vec2(12.0, 8.0);
                        float age = fract(tt);
                        ring(w + 0.5, c, age, 7.0, 0.75, n, l);
                        // The drop itself, for a moment.
                        vec2 q = floor(w - c + vec2(0.5, 0.5));
                        if (age < 0.1 && q.x == 0.0 && q.y <= 0.0 && q.y >= -1.0) crown = 1.0;
                    }
            footfall(p, Step0, n, l); footfall(p, Step1, n, l); footfall(p, Step2, n, l); footfall(p, Step3, n, l); footfall(p, Step4, n, l); footfall(p, Step5, n, l);

            vec2 at = p + View.zw;                      // on the screen
            vec2 uv = (floor(at + n + 0.5) + 0.5) * View.xy;
            vec3 glow = texture2D(Glows, uv).rgb;
            if (Mode.x > 0.5)
            {
                gl_FragColor = vec4(0.0, 0.0, 0.0, 1.0 - clamp(max(glow.r, max(glow.g, glow.b)) * 1.25, 0.0, 1.0));
                return;
            }

            float up1 = depth(p - vec2(0.0, 1.0)), up2 = depth(p - vec2(0.0, 2.0)), down = depth(p + vec2(0.0, 1.0));

            // The sky: its own colour and drifting clouds, painted in a few flat tones.
            vec2 q = at + n * 2.0 + vec2(time * 2.2 + Mode.z * 0.2, 0.0);
            float c = value(q / vec2(44.0, 20.0) + 7.0) * 0.62 + value(q / vec2(15.0, 7.0) + 3.0) * 0.38;
            c = clamp((c - 0.62 + SkyA.w * 0.4) * 4.0, 0.0, 1.0);
            c = floor(c * 3.0 + dither * 0.6 + 0.2) / 3.0;
            vec3 sky = mix(SkyA.rgb, SkyB.rgb, clamp(c, 0.0, 1.0));

            // On a clear night the stars.
            if (SkyB.w < 0.0)
            {
                vec2 star = floor(at + n * 0.5 + vec2(Mode.z * 0.2, 0.0));
                float s = cell(star + 23.0);
                if (s > 0.985) sky = mix(sky, vec3(1.0), 0.45 + 0.4 * sin(time * 1.7 + s * 900.0));
            }

            // What stands behind it, over the sky, and the lamps.
            vec4 m = texture2D(Mirror, uv);
            // (a little of the sky lies on everything in it, and that's what makes it water)
            vec3 col = m.rgb * vec3(0.78, 0.83, 0.9) + sky * (1.0 - m.a * 0.84);
            col = min(col + glow, 1.0);

            // Towards the edge the ground shows through; roads make it brown.
            float deep = clamp(d * 9.0, 0.0, 1.0);
            deep = floor(deep * 5.0 + dither * 0.9) / 5.0;
            vec3 mud = mix(vec3(0.07, 0.15, 0.12), vec3(0.22, 0.17, 0.13), t.g);
            col = mix(col, mud, mix(0.55, 0.06, deep));
            float a = mix(0.56, 0.95, deep);

            // Rings, light on one side and dark on the other.
            l = clamp(l, -0.6, 1.0);
            col = l > 0.0 ? mix(col, vec3(0.9, 0.96, 1.0), l * 0.6) : col * (1.0 + l * 0.6);

            // The bank on its far side stands a little above the water and throws a shade on it; the near rim catches the light.
            if (up1 <= 0.0) { col = mix(vec3(0.12, 0.10, 0.07), vec3(0.17, 0.115, 0.075), t.g); a = 0.88; }
            else if (up2 <= 0.0) col *= 0.7;
            else if (down <= 0.0) { col = mix(col, vec3(1.0), 0.42 * Mode.y); a = 0.9; }

            // Sunlight twinkling on the ripples.
            if (SkyB.w > 0.0 && up2 > 0.0)
            {
                float s = value(w / vec2(4.0, 2.0) + vec2(time * 1.1, 60.0)) * value(w / vec2(3.0, 2.0) + vec2(20.0 - time * 0.8, time * 0.5));
                if (s > 0.74) col = mix(col, vec3(1.0, 0.99, 0.92), SkyB.w);
            }

            // Petals in spring and leaves in autumn, afloat and turning slowly.
            if (Rain.w != 1.0)
            {
                vec2 id = floor(w / vec2(24.0, 16.0));
                float h = cell(id + 61.0);
                if (h < 0.5)
                {
                    vec2 c2 = (id + 0.25 + 0.5 * vec2(cell(id + 5.0), cell(id + 9.0))) * vec2(24.0, 16.0) + vec2(sin(time * 0.31 + h * 90.0) * 2.5, cos(time * 0.23 + h * 70.0) * 1.5);
                    vec2 f = floor(w - c2);
                    float flip = h < 0.25 ? 1.0 : -1.0;
                    f.x *= flip;
                    bool leaf = f.y == 0.0 && f.x >= -1.0 && f.x <= 1.0 || f.y == -1.0 && f.x >= 0.0 && f.x <= 1.0;
                    bool under = f.y == 1.0 && f.x >= -1.0 && f.x <= 1.0;
                    if ((leaf || under) && depth(p + vec2(0.0, 2.0)) > 0.0 && up2 > 0.0)
                    {
                        vec3 hue = Rain.w < 0.5 ? mix(vec3(1.0, 0.72, 0.82), vec3(1.0, 0.93, 0.95), step(0.2, h)) : h < 0.17 ? vec3(0.88, 0.36, 0.14) : h < 0.34 ? vec3(0.95, 0.66, 0.2) : vec3(0.72, 0.24, 0.14);
                        if (leaf) { col = f.y < 0.0 ? hue : hue * 0.86; a = 1.0; }
                        else col *= 0.62;
                    }
                }
            }
            if (crown > 0.5) { col = vec3(0.93, 0.97, 1.0); a = 0.95; }
            gl_FragColor = vec4(clamp(col, 0.0, 1.0) * a, a);
        }
        """;

    static readonly BlendState AlphaOnly = new()
    {
        ColorWriteChannels = ColorWriteChannels.Alpha,
        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.Zero,
        AlphaSourceBlend = Blend.One, AlphaDestinationBlend = Blend.Zero,
    };

    RenderTarget2D? _mirror, _glows;

    /// <summary>
    /// Paints what the water will show: everything standing by it, upside down, and in a second picture
    /// the lamps and lit windows. To be called before the scene is begun.
    /// </summary>
    public void PaintMirror(SpriteBatch sb, WorldRenderer r, GameState s, Vector2 cam, float time, IReadOnlyList<IActor> actors, bool brunoHere, Lights lights, float dark)
    {
        var gd = sb.GraphicsDevice;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        if (_mirror == null || _mirror.Width != vw || _mirror.Height != vh)
        {
            _mirror?.Dispose();
            _glows?.Dispose();
            _mirror = new RenderTarget2D(gd, vw, vh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            _glows = new RenderTarget2D(gd, vw, vh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        var previous = gd.GetRenderTargets();
        gd.SetRenderTarget(_mirror);
        gd.Clear(Color.Transparent);
        r.DrawMirrored(sb, s, cam, time, actors, brunoHere, Near);
        gd.SetRenderTarget(_glows);
        gd.Clear(Color.Transparent);
        if (dark > 0.05f)
        {
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
            foreach (var l in lights.Items)
            {
                if (l.Rise <= 0) continue;
                // As far below its foot as the lamp is above it, drawn out long as lights are on wet ground.
                var at = l.Pos + new Vector2(0, l.Rise * 2);
                float rx = Math.Clamp(l.Radius * 0.15f, 4, 11), ry = rx * 2.1f;
                var c = l.Color * 0.75f;
                sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - rx), (int)(at.Y - ry * 0.8f), (int)(rx * 2), (int)(ry * 2)), c);
                sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - 3), (int)(at.Y - 5), 6, 12), c);
            }
            r.DrawMirroredWindows(sb, s.World, cam, dark, time);
            sb.End();
        }
        if (previous.Length > 0) gd.SetRenderTargets(previous);
        else gd.SetRenderTarget(null);
    }

    /// <summary>The puddles in view, laid on the ground. The batch is ended for it and begun again after.</summary>
    /// <param name="shines">Whether the lights in the water can shine by themselves (the shader that lights the world leaves them be).</param>
    public void Draw(SpriteBatch sb, GameState s, Vector2 cam, in Lighting light, bool shines)
    {
        if (!_any || _fx == null || _map == null || _mirror == null) return;
        var gd = sb.GraphicsDevice;
        sb.End();
        int mw = _tw * T, mh = _th * T;
        var from = new Vector2(_x0 * T - MathF.Round(cam.X), _y0 * T - MathF.Round(cam.Y));
        bool rain = s.Weather == Weather.Rain;
        _fx.Set("Map", new Vector4(mw, mh, Wrap(_x0 * T), Wrap(_y0 * T)));
        _fx.Set("View", new Vector4(1f / _mirror.Width, 1f / _mirror.Height, from.X, from.Y));
        _fx.Set("Rain", new Vector4(_wet, rain ? 0.9f : 0, _time % 512f, (int)s.Clock.Season));
        // The scene is darkened by the hour's light afterwards: the sky in the water keeps some of its own.
        var amb = light.Ambient.ToVector3();
        Vector3 Own(Color c) => Vector3.Min(c.ToVector3() / Vector3.Lerp(Vector3.One, amb, 0.7f), Vector3.One);
        // (Under a grey sky it's dark, so that the raindrops' rings stand out on it.)
        var top = Own(rain ? Color.Lerp(light.SkyTop, new Color(38, 52, 74), 0.42f) : Color.Lerp(light.SkyTop, light.SkyHorizon, 0.12f));
        var cloud = Own(rain ? Color.Lerp(Color.Lerp(light.SkyTop, light.SkyHorizon, 0.4f), new Color(74, 116, 150), 0.5f) : Color.Lerp(light.SkyHorizon, Color.White, 0.5f * (1 - light.Night)));
        if (!rain) cloud *= Vector3.Lerp(new Vector3(0.82f, 0.92f, 1f), Vector3.One, light.Night);   // (seen in water they're a shade cooler)
        if (light.Night > 0)
        {
            // Even a dark sky is brighter than the ground under it.
            top = Vector3.Lerp(top, new Vector3(0.25f, 0.33f, 0.55f), light.Night * 0.8f);
            cloud = Vector3.Lerp(cloud, new Vector3(0.44f, 0.53f, 0.74f), light.Night * 0.8f);
        }
        _fx.Set("SkyA", new Vector4(top, rain ? 0.5f : 0.45f));
        _fx.Set("SkyB", new Vector4(cloud, rain ? 0 : light.Night > 0.6f ? -light.Night : 0.85f * Math.Max(0, 1 - light.Night * 2)));
        _fx.Set("Mode", new Vector4(0, 1 - light.Night * 0.7f, MathF.Round(cam.X), _snow));
        for (int i = 0; i < MaxRings; i++)
        {
            var at = i < _rings.Count ? _rings[i] : default;
            _fx.Set(Steps[i], at.Strength <= 0 ? Vector4.Zero : new Vector4(at.At.X - _x0 * T, at.At.Y - _y0 * T, at.Age / at.Life, at.Strength));
        }
        _fx.Set("Mirror", _mirror);
        _fx.Set("Glows", _glows!);
        _fx.Set("Dice", _dice!);
        gd.SamplerStates[1] = SamplerState.PointClamp;
        gd.SamplerStates[2] = SamplerState.PointClamp;
        gd.SamplerStates[3] = SamplerState.PointWrap;
        var all = new Rectangle((int)from.X, (int)from.Y, mw, mh);
        sb.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.LinearClamp, effect: _fx);
        sb.Draw(_map, all, Color.White);
        sb.End();
        if (shines && light.Night > 0.05f)
        {
            _fx.Set("Mode", new Vector4(1, 1, 0, _snow));
            sb.Begin(blendState: AlphaOnly, samplerState: SamplerState.LinearClamp, effect: _fx);
            sb.Draw(_map, all, Color.White);
            sb.End();
        }
        gd.Textures[1] = null;
        gd.Textures[2] = null;
        gd.Textures[3] = null;
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>World pixels, where every layer of the dice comes round again (so the numbers stay small far out in the valley).</summary>
    static float Wrap(int v) => ((v % 12288) + 12288) % 12288;
}
