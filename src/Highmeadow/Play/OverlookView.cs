using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using V2 = System.Numerics.Vector2;

namespace Highmeadow.Play;

/// <summary>
/// The valley behind the title (see <see cref="Overlook"/>), alive. Its layers slide past each other as the view leans
/// after the pointer; the wind goes through grass, flowers and leaves in gusts, and the pointer parts them; the clouds
/// drift. It can start high up in the sky and sink down to the hill, and it can fly out over the valley. It's painted
/// on other threads, ahead of time if it's asked for, and the painting is kept for the next time it's shown.
/// </summary>
public sealed class OverlookView : IStroke
{
    /// <summary>
    /// What there is to see: whose farmer sits on the hill, the time of year and of day, and the weather; or only the bough
    /// or the beam the menu hangs from (What), in the light of the picture behind it (Tint).
    /// </summary>
    public sealed record Sight(Appearance Farmer, Season Season, Daylight Light, bool Rain, Around What = Around.Valley, uint Tint = 0xFFFFFF);

    sealed record Order(int W, int H, Season Season, Daylight Light, bool Rain, string Look, Around What);

    /// <summary>The last valley painted, and the last few boughs and beams (they're small, and many pictures share one).</summary>
    static readonly List<(Order Of, Task<Overlook> Job)> _kept = new();

    static Order For(Sight s) => new(HighmeadowGame.ViewW, HighmeadowGame.ViewH, s.Season, s.Light, s.Rain, s.What == Around.Valley ? s.Farmer.Key : "", s.What);

    static Task<Overlook> Paint(Order o, Appearance look)
    {
        int at = _kept.FindIndex(k => k.Of == o && !k.Job.IsFaulted);
        if (at >= 0) return _kept[at].Job;
        var copy = look.Clone();
        var job = Task.Run(() => o.What == Around.Valley ? Overlook.Paint(o.W, o.H, o.Season, o.Light, o.Rain, copy) : Overlook.Alone(o.W, o.H, o.What, o.Season, o.Light, o.Rain, Color.White));
        if (o.What == Around.Valley) _kept.RemoveAll(k => k.Of.What == Around.Valley);
        else if (_kept.Count > 8) _kept.RemoveAt(_kept.FindIndex(k => k.Of.What != Around.Valley));
        _kept.Add((o, job));
        return job;
    }

    /// <summary>Has it painted while there's time; what's returned is done when it is. Asking again changes nothing unless something about it has.</summary>
    public static Task GetReady(Sight of) => Paint(For(of), of.Farmer);

    Order? _of;
    Appearance _look = new();
    Task<Overlook>? _job;
    Overlook? _pic, _next;
    readonly List<Texture2D> _tex = new(), _maps = new();
    readonly Dictionary<Frames, Texture2D> _frames = new();
    static Effect? _wind;
    Frames? _cat;

    float _t, _in;
    Vector2 _lean, _vLean;
    float _pan, _panT = -1, _fly;
    Vector2 _pointer, _poke;
    float _force;
    int _head = 1, _tail;
    float _headT, _tailT;

    public bool Ready => _pic != null;
    public Overlook? Picture => _pic;
    /// <summary>How far it has come up out of the dark: 0 to 1.</summary>
    public float Shown => _in;
    public float Time => _t;
    /// <summary>How far above the hill the view still is: 1 up in the sky, 0 at rest.</summary>
    public float Height => _pan;
    /// <summary>How far it has flown out: 0 at rest.</summary>
    public float Flown => _fly;
    /// <summary>The light that falls on things hung up in it.</summary>
    public Color Tint => _tint ?? _pic?.Tint ?? Color.White;
    Color? _tint;
    /// <summary>How hard the wind blows at a spot across the view just now: 0 to 1, the same gusts that go through the grass.</summary>
    public float Gust(float x)
    {
        float g = MathF.Sin(x * 0.0085f - _t * 0.62f) + 0.5f * MathF.Sin(x * 0.0041f - _t * 0.27f + 1.7f), k = Math.Clamp((g + 0.3f) / 1.4f, 0, 1);
        return k * k * (3 - 2 * k);
    }

    const float PanTime = 3.7f;

    /// <summary>Starts showing it. now paints it here and at once (for test pictures); high starts up in the sky.</summary>
    public void Start(Sight of, bool now = false, bool high = false)
    {
        Drop();
        _look = of.Farmer;
        _of = For(of);
        _tint = of.What == Around.Valley ? null : ColorX.Hex(of.Tint);
        _job = Paint(_of, _look);
        (_t, _in, _fly, _hurry) = (0, 0, 0, false);
        (_pan, _panT) = high ? (1, 0) : (0, -1);
        if (now) { _job.Wait(); Take(); while (_next != null) UploadSome(99); _in = 1; }
    }

    /// <summary>No more looking about in the sky: down to the hill as fast as it goes.</summary>
    public void Hurry() => _hurry = true;
    bool _hurry;

    /// <summary>How far the bough (without a valley) has drawn aside, for a look at what's behind it: 0 to 1.</summary>
    public float Aside { get; set; }

    /// <summary>Out over the valley.</summary>
    public void SetFlight(float f) => _fly = f;

    public void Update(float dt, Point? pointer = null)
    {
        _t += dt;
        Take();
        UploadSome(3);
        // The window changed its size: painted again to fit, while the old one stays up stretched.
        if (_job == null && _next == null && _of != null && _pic != null && (_of.W != HighmeadowGame.ViewW || _of.H != HighmeadowGame.ViewH))
        {
            _of = _of with { W = HighmeadowGame.ViewW, H = HighmeadowGame.ViewH };
            _job = Paint(_of, _look);
        }
        if (_pic == null) return;
        _in = Math.Min(1, _in + dt * 1.6f);
        float step = Math.Min(dt, 0.05f);
        foreach (var l in _pic.Layers) foreach (var s in l.Life) s.Update(step);
        if (_panT >= 0)
        {
            _panT += step * (_hurry ? 5 : 1);
            float k = Math.Clamp((_panT - 0.35f) / (PanTime - 0.35f), 0, 1);
            // Slowly off, quick in the middle, and a long soft end.
            k = k < 0.4f ? 2.0f * k * k * 1.25f : 1 - MathF.Pow(1 - (k - 0.4f) / 0.6f, 2.2f) * 0.6f;
            _pan = 1 - k;
            if (_panT >= PanTime) (_pan, _panT) = (0, -1);
        }
        var to = Vector2.Zero;
        if (pointer is { } p)
        {
            var at = p.ToVector2();
            to = new Vector2(Math.Clamp(at.X / HighmeadowGame.ViewW * 2 - 1, -1, 1), Math.Clamp(at.Y / HighmeadowGame.ViewH * 2 - 1, -1, 1));
            // The pointer going through the grass bends it the way it goes, harder the faster it is.
            var went = at - _pointer;
            _pointer = at;
            _force += (Math.Clamp(went.X / MathF.Max(step, 0.004f) * 0.012f, -7, 7) - _force) * Math.Min(1, step * (MathF.Abs(went.X) > 0.4f ? 16 : 2.4f));
            _poke = at;
        }
        else _force *= 1 - Math.Min(1, step * 3);
        // It leans like something with weight: a little late, and softly.
        var pull = (to - _lean) * 9 - _vLean * 5.6f;
        _vLean += pull * step;
        _lean += _vLean * step;
        MoveCat(step);
    }

    void MoveCat(float dt)
    {
        if (_cat == null || _pic == null) return;
        // It looks after the pointer, when it feels like it.
        if ((_headT -= dt) <= 0)
        {
            var at = Place(_pic.Cat.X, _pic.Cat.Y, 0.885f);
            float dx = _pointer.X - at.X;
            int want = dx < -26 * _pic.U ? 0 : dx > 26 * _pic.U ? 2 : 1;
            _headT = want == _head ? 0.15f : 0.25f + 0.5f * Random.Shared.NextSingle();
            _head = want;
        }
        // And its tail goes to and fro for a while, and lies still for a while.
        if ((_tailT += dt) > 0.11f)
        {
            _tailT = _tail == 0 && Random.Shared.NextSingle() < 0.94f ? 0.02f : 0;
            if (_tailT == 0) _tail = (_tail + 1) % Overlook.CatTails;
        }
    }

    // ───────────────────────── Painted, and uploaded ─────────────────────────

    void Take()
    {
        if (_job is not { IsCompleted: true } done) return;
        _job = null;
        if (done.IsCompletedSuccessfully) (_next, _at) = (done.Result, 0);
        else Console.WriteLine("Couldn't paint the valley: " + done.Exception?.GetBaseException());
    }

    int _at;
    readonly List<Texture2D> _newTex = new(), _newMaps = new();

    /// <summary>A few layers a frame, so that nothing stops for them.</summary>
    void UploadSome(int most)
    {
        if (_next == null) return;
        for (; most > 0 && _at < _next.Layers.Count; most--, _at++)
        {
            var l = _next.Layers[_at];
            var t = new Texture2D(Gfx.Device, l.W, l.H);
            GlUpload.Set(t, null, l.Px);
            _newTex.Add(t);
            Texture2D? map = null;
            if (l.Sway != null)
            {
                map = new Texture2D(Gfx.Device, l.SwayW, l.SwayH);
                GlUpload.Set(map, null, l.Sway.Select(b => new Color(b, b, b, (byte)255)).ToArray());
            }
            _newMaps.Add(map!);
        }
        if (_at < _next.Layers.Count) return;
        TakeDown();
        (_pic, _next) = (_next, null);
        _tex.AddRange(_newTex);
        _maps.AddRange(_newMaps);
        _newTex.Clear();
        _newMaps.Clear();
        foreach (var f in _pic!.Layers.SelectMany(l => l.Life).OfType<Frames>())
        {
            // All its frames in rows of twelve.
            const int cols = 12;
            int n = f.Px.Length, rows = (n + cols - 1) / cols, w = f.W * Math.Min(n, cols);
            var px = new Color[w * f.H * rows];
            for (int i = 0; i < n; i++)
                for (int y = 0; y < f.H; y++) Array.Copy(f.Px[i], y * f.W, px, (i / cols * f.H + y) * w + i % cols * f.W, f.W);
            var t = new Texture2D(Gfx.Device, w, f.H * rows);
            GlUpload.Set(t, null, px);
            _frames[f] = t;
            if (f.Tag == "cat") { _cat = f; f.Which = _ => _head * Overlook.CatTails + _tail; }
        }
        // (Every picture's moving things start from the beginning, so they're given a moment to be on their way.)
        foreach (var l in _pic.Layers) foreach (var s in l.Life) for (int i = 0; i < 40; i++) s.Update(0.1f);
    }

    /// <summary>Lets go of its textures; the painting itself is kept.</summary>
    public void Drop()
    {
        TakeDown();
        foreach (var t in _newTex) t.Dispose();
        foreach (var t in _newMaps) t?.Dispose();
        _newTex.Clear();
        _newMaps.Clear();
        (_next, _job) = (null, null);
    }

    void TakeDown()
    {
        foreach (var t in _tex) t.Dispose();
        foreach (var t in _maps) t?.Dispose();
        foreach (var t in _frames.Values) t.Dispose();
        _tex.Clear();
        _maps.Clear();
        _frames.Clear();
        (_pic, _cat) = (null, null);
    }

    // ───────────────────────── Where things are ─────────────────────────

    float Grown(float depth) => 1 / MathF.Max(0.02f, 1 - _fly * depth);

    /// <summary>How far a layer has moved from where it was painted, in the view's pixels.</summary>
    Vector2 Moved(float depth)
    {
        float u = _pic!.U;
        // A slow sway of its own, so that it's never quite still, and the lean after the pointer.
        float x = -(_lean.X * 27 + MathF.Sin(_t * 0.17f) * 7) * u, y = -(_lean.Y * 9 + MathF.Sin(_t * 0.23f + 1) * 2) * u;
        var at = new Vector2(Math.Clamp(x * depth, -Overlook.Side + 1, Overlook.Side - 1), MathF.Max(y * depth, -Overlook.Below + 1));
        if (_pic.What != Around.Valley) at.X -= _pic.ViewW * 0.72f * MathHelper.SmoothStep(0, 1, Aside);
        if (_pan <= 0) return at;
        // On the way down everything rises, the nearer the faster; only the old tree reaches in from the side at the end
        // (its crown goes on above the picture, and nobody has painted that).
        if (depth is > 0.92f and < 1.1f) at.X -= _pic.ViewW * 0.66f * MathHelper.SmoothStep(0, 1, Math.Clamp(_pan / 0.42f, 0, 1));
        else at.Y += _pan * (_pic.Above * 0.94f + 470 * u * depth);
        return at;
    }

    /// <summary>What the view flies towards.</summary>
    Vector2 Ahead => new(_pic!.Village.X, _pic.Village.Y - 6 * _pic.U);

    /// <summary>Where a spot of the picture, so deep in it, is in the view just now.</summary>
    public Vector2 Place(float x, float y, float depth)
    {
        if (_pic == null) return new Vector2(x, y);
        var c = Ahead;
        return (new Vector2(x, y) - c) * Grown(depth) + c + Moved(depth);
    }

    /// <summary>The other way round: what's under a spot of the view, so deep in it, in the picture's own measure.</summary>
    public Vector2 Under(Vector2 p, float depth)
    {
        if (_pic == null) return p;
        var c = Ahead;
        return (p - c - Moved(depth)) / Grown(depth) + c;
    }

    /// <summary>
    /// For drawing something that hangs in the picture, so deep in it, on the window: from the picture's measure to the
    /// window's. fade is how much of it is left as we fly past it, and 0 once it's behind us.
    /// </summary>
    public Matrix To(float depth, Rectangle view, out float fade)
    {
        float k = view.Width / (float)HighmeadowGame.ViewW, s = Grown(depth);
        fade = _pic == null || 1 - _fly * depth <= 0.05f ? 0 : 1 - Math.Clamp((s - 3) / 7, 0, 1);
        if (_pic == null) return Matrix.CreateScale(k) * Matrix.CreateTranslation(view.X, view.Y, 0);
        Vector2 c = Ahead, move = Moved(depth);
        return Matrix.CreateScale(s * k) * Matrix.CreateTranslation(view.X + (c.X - c.X * s + move.X) * k, view.Y + (c.Y - c.Y * s + move.Y) * k, 0);
    }

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>
    /// The wind: whatever grows is bent sideways by whole pixels, more the higher up it is on its stalk (that's what the
    /// little map says), in gusts that run across the hill; where one goes over it the grass shines a little. The
    /// pointer bends it too.
    /// </summary>
    const string Wind = """
        void main()
        {
            vec2 p = floor(vTexCoord0.xy * Size.xy);
            vec2 at = p + Origin.xy;
            float w = texture2D(Map, (p + 0.5) * Size.zw).r;
            float t = Blow.x;
            float g = sin(at.x * 0.021 + at.y * 0.008 - t * 1.9) * 0.5 + sin(at.x * 0.047 + at.y * 0.030 - t * 2.7) * 0.28 + sin(at.x * 0.13 + at.y * 0.09 - t * 4.3) * 0.22;
            float gust = sin(at.x * 0.0085 - t * 0.62 + at.y * 0.004) + 0.5 * sin(at.x * 0.0041 - t * 0.27 + 1.7);
            gust = 0.30 + 0.70 * smoothstep(-0.3, 1.1, gust);
            float off = (g * 0.75 + 0.45) * gust * Blow.y;
            vec2 d = at - Poke.xy;
            off += Poke.z * exp(-dot(d, d) / (Poke.w * Poke.w));
            off *= w;
            vec2 from = p - vec2(floor(off + 0.5), -floor(abs(off) * 0.16 + 0.3));
            vec4 c = texture2D(Texture, (from + 0.5) / Size.xy);
            c *= step(0.0, from.x) * step(0.0, from.y) * step(from.x, Size.x - 1.0) * step(from.y, Size.y - 1.0);
            float dots = mod(p.x + mod(p.y, 2.0) * 1.0, 2.0) * 0.5 + 0.25;
            float shine = smoothstep(0.72, 1.0, gust) * w * Blow.z;
            c.rgb *= 1.0 + 0.15 * floor(shine * 2.0 + dots);
            gl_FragColor = vec4(min(c.rgb, vec3(c.a)), c.a) * vFrontColor;
        }
        """;

    SpriteBatch _sb = null!;
    float _lit = 1, _fade = 1;
    float _dx;

    /// <summary>
    /// Has its wind ready before the first picture is drawn.
    /// </summary>
    public static void GetReady() => _wind ??= GlslEffect.Build(Gfx.Device, Wind, new[] { "Size", "Origin", "Blow", "Poke" }, new[] { "Map" });

    /// <summary>
    /// Draws it on the window, a (0 to 1) out of the dark; view is where the game's view lies on it. It begins and ends
    /// the batch itself. After each layer with a name, after is told, so that other things can be drawn between them.
    /// upTo leaves out what's nearer than that.
    /// </summary>
    public void Draw(SpriteBatch sb, Rectangle view, float a, Action<string>? after = null, float upTo = 9)
    {
        if (_pic == null) return;
        _lit = a * _in * _in * (3 - 2 * _in);
        if (_lit <= 0) return;
        _sb = sb;
        // (While the window's size has just changed, the old painting fills it as well as it can.)
        float k = view.Width / (float)HighmeadowGame.ViewW, fit = Math.Max(HighmeadowGame.ViewW / (float)_pic.ViewW, HighmeadowGame.ViewH / (float)_pic.ViewH);
        GetReady();
        for (int i = 0; i < _pic.Layers.Count; i++)
        {
            var l = _pic.Layers[i];
            if (l.Depth > upTo) break;
            float s = Grown(l.Depth);
            // What we've flown past is behind us; what's about to go by grows thin first.
            if (1 - _fly * l.Depth <= 0.05f) { if (l.Name != "") after?.Invoke(l.Name); continue; }
            _fade = 1 - Math.Clamp((s - 3) / 7, 0, 1);
            var c = Ahead;
            var move = Moved(l.Depth);
            float drift = 0;
            if (l.Drift != 0)
            {
                float all = _pic.ViewW + Overlook.Side * 2 + l.W, x = l.X + l.W + Overlook.Side + l.Drift * _t;
                drift = x - MathF.Floor(x / all) * all - l.W - Overlook.Side - l.X;
            }
            float tx = view.X + MathF.Round((c.X - c.X * s + move.X + drift * s) * fit * k), ty = view.Y + MathF.Round((c.Y - c.Y * s + move.Y) * fit * k);
            var to = Matrix.CreateScale(s * fit * k) * Matrix.CreateTranslation(tx, ty, 0);
            var tint = Lit(Color.White) * _fade;
            if (_maps[i] is { } map)
            {
                float u = _pic.U;
                _wind.Set("Size", new Vector4(l.W, l.H, 1f / (l.SwayW * 4), 1f / (l.SwayH * 4)));
                _wind.Set("Origin", new Vector4(l.X, l.Y, 0, 0));
                _wind.Set("Blow", new Vector4(_t + l.Depth * 1.3f, (1.6f + 3.4f * l.Depth) * u * (_pic.Rain ? 1.35f : 1), l.Name.StartsWith("leaves") ? 0.35f : 1, 0));
                // The pointer, in the layer's own pixels.
                var poke = (_poke / fit - move - c) / s + c;
                _wind.Set("Poke", new Vector4(poke.X, poke.Y, _force * u, 26 * u));
                _wind.Set("Map", map);
                sb.Begin(samplerState: SamplerState.PointClamp, effect: _wind, transformMatrix: to);
                Gfx.Device.SamplerStates[1] = SamplerState.LinearClamp;
                sb.Draw(_tex[i], new Vector2(l.X, l.Y), tint);
                sb.End();
                Gfx.Device.Textures[1] = null;
            }
            else
            {
                sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
                sb.Draw(_tex[i], new Vector2(l.X, l.Y), tint);
                sb.End();
            }
            if (l.Life.Count > 0)
            {
                _dx = -Overlook.Side;
                sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
                foreach (var life in l.Life) life.Draw(this);
                sb.End();
            }
            if (l.Name != "") after?.Invoke(l.Name);
        }
    }

    Color Lit(Color c) => new((int)(c.R * _lit), (int)(c.G * _lit), (int)(c.B * _lit), c.A);

    void IStroke.Dab(float x, float y, float w, float h, Color c, float a)
    {
        if (a <= 0) return;
        _sb.Draw(Gfx.Pixel, new Vector2(x + _dx, y), null, Lit(c) * (Math.Min(1, a) * _fade), 0, Vector2.Zero, new Vector2(MathF.Max(1, MathF.Round(w)), MathF.Max(1, MathF.Round(h))), SpriteEffects.None, 0);
    }

    void IStroke.Light(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1) return;
        int n = (int)MathF.Round(r);
        var add = Lit(c) * (Math.Min(1, a) * _fade);
        add.A = 0;
        _sb.Draw(SceneryView.Round(n, light: true), new Vector2(MathF.Round(x) - n + _dx, MathF.Round(y) - n), add);
    }

    void IStroke.Puff(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1) return;
        int n = (int)MathF.Round(r);
        _sb.Draw(SceneryView.Round(n, light: false), new Vector2(MathF.Round(x) - n + _dx, MathF.Round(y) - n), Lit(c) * (Math.Min(1, a) * _fade));
    }

    void IStroke.Frame(Frames of, int which, float x, float y, float a)
    {
        if (!_frames.TryGetValue(of, out var t)) return;
        which = (which % of.Px.Length + of.Px.Length) % of.Px.Length;
        _sb.Draw(t, new Vector2(x + _dx, y), new Rectangle(which % 12 * of.W, which / 12 * of.H, of.W, of.H), Lit(Color.White) * (a * _fade));
    }
}
