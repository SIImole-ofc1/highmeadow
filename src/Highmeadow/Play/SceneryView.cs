using System.IO.Compression;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>How much of the view, at its left and its bottom, something else covers: a picture is painted to fit beside and above it.</summary>
public readonly record struct Inset(int Left, int Bottom);

/// <summary>
/// One of the big pictures, filling the screen and alive: its sheets slide past each other as the view drifts slowly
/// from side to side and leans a little after the pointer, and between them the rain falls, smoke rises, birds circle
/// and lamps flicker. Its pixels are the game's own pixels, but it slides in steps of the screen's, so it moves
/// smoothly. It's painted on another thread; <see cref="GetReady"/> has the next one painted before it's wanted.
/// </summary>
public sealed class SceneryView : IStroke
{
    /// <summary>What's to be painted: which picture, how big, with what farmer in it, and who's with them ("" for nobody).</summary>
    sealed record Order(int Which, int W, int H, string Look, string With = "");

    /// <summary>The picture painted ahead for whoever shows one next.</summary>
    static (Order Of, Task<Picture> Job)? _ahead;

    Order? _of;
    Appearance _look = new();
    Appearance? _friend;
    Task<Picture>? _job;
    Picture? _pic;
    readonly List<Texture2D> _sheets = new();
    readonly Dictionary<Frames, Texture2D> _frames = new();
    float _t, _in, _lean;
    /// <summary>The picture as it was kept in a file, shown until the living one takes over.</summary>
    Texture2D? _still;

    public bool Ready => _pic != null;
    /// <summary>There's something to see, if only the still picture from the file.</summary>
    public bool Up => _pic != null || _still != null;
    public string Name => _of == null ? "" : Scenery.Every[_of.Which].Name;
    /// <summary>What it's a picture of, or -1 before it was started.</summary>
    public int Which => _of?.Which ?? -1;
    /// <summary>How far it has come up out of the dark: 0 to 1.</summary>
    public float Shown => _in;
    /// <summary>The light in the picture, for what stands in front of it.</summary>
    public Color Light => _of == null ? Color.White : ColorX.Hex(Scenery.Every[_of.Which].Light);

    Inset _cover;

    static Order OrderFor(int which, Appearance look, Inset cover, Appearance? friend = null) =>
        new(which, HighmeadowGame.ViewW - cover.Left, HighmeadowGame.ViewH - cover.Bottom, look.Key, friend?.Key ?? "");
    static bool Fits(Order o, Inset cover) => o.W == HighmeadowGame.ViewW - cover.Left && o.H == HighmeadowGame.ViewH - cover.Bottom;

    static Task<Picture> Paint(Order o, Appearance look, bool now, Appearance? friend = null)
    {
        Appearance copy = look.Clone(), other = friend?.Clone()!;
        if (now) return Task.FromResult(Scenery.Paint(o.Which, o.W, o.H, copy, friend: other));
        return Task.Run(() => Scenery.Paint(o.Which, o.W, o.H, copy, friend: other));
    }

    /// <summary>
    /// Has the next picture painted while there's time (on the title screen, say). Asking again changes nothing unless
    /// the window's size or the farmer changed since, or it's another time of year.
    /// </summary>
    public static void GetReady(Appearance look, Season? season = null, Weather? weather = null, Inset cover = default)
    {
        if (_ahead is { } a && Fits(a.Of, cover) && a.Of.Look == look.Key && Suits(a.Of.Which, season, weather)) return;
        var of = OrderFor(_ahead is { } b && Suits(b.Of.Which, season, weather) ? b.Of.Which : Choose(season, weather), look, cover);
        _ahead = (of, Paint(of, look, false));
    }

    /// <summary>Whether a picture could be of this season and weather (null: anything).</summary>
    public static bool Suits(int which, Season? season, Weather? weather)
    {
        var s = Scenery.Every[which];
        return (season == null || s.Seasons.Contains(season.Value)) && (weather == null || s.Of == null || s.Of == weather);
    }

    /// <summary>The picture that suits the season and the weather best and hasn't been seen for longest.</summary>
    public static int Choose(Season? season, Weather? weather) =>
        Scenery.Choose(season, weather, Settings.Current.PicturesSeen, Random.Shared);

    /// <summary>
    /// Starts a picture: the given one, or the one painted ahead, or one that suits the time. From then on it comes up
    /// by itself as soon as it's painted. now paints it here and at once (for test pictures); friend is somebody who
    /// stands in it beside the farmer.
    /// </summary>
    public void Start(Appearance look, int? which = null, Season? season = null, Weather? weather = null, bool now = false, Inset cover = default, Appearance? friend = null)
    {
        Drop();
        (_look, _cover, _friend, _turned) = (look, cover, friend, false);
        (_t, _in, _lean) = (0, 0, 0);
        if (friend != null)
        {
            // One of a friendship's chapters: painted to order, and it doesn't count among the pictures seen while loading.
            _of = OrderFor(which ?? Choose(season, weather), look, cover, friend);
            _job = Paint(_of, look, now, friend);
            return;
        }
        if (_ahead is { } a && (which == null ? Suits(a.Of.Which, season, weather) : which == a.Of.Which) && a.Of.Look == look.Key && Fits(a.Of, cover) && !(a.Job.IsCompleted && !a.Job.IsCompletedSuccessfully))
        {
            (_of, _job) = (a.Of, a.Job);
            _ahead = null;
        }
        else
        {
            _of = OrderFor(which is { } w ? (w % Scenery.Every.Count + Scenery.Every.Count) % Scenery.Every.Count : Choose(season, weather), look, cover);
            _job = Paint(_of, look, now);
        }
        Settings.Current.SawPicture(_of.Which);
    }

    // ───────────────────────── Behind the title ─────────────────────────

    /// <summary>The last few pictures painted to stand behind the title, so that going back to one is quick.</summary>
    static readonly List<(Order Of, Task<Picture> Job)> _behind = new();

    static Task<Picture> Behind(int which, Appearance look)
    {
        var of = OrderFor(which, look, default);
        int at = _behind.FindIndex(b => b.Of == of && !b.Job.IsFaulted);
        var one = at >= 0 ? _behind[at] : (of, Paint(of, look, false));
        if (at >= 0) _behind.RemoveAt(at);
        _behind.Add(one);
        if (_behind.Count > 3) _behind.RemoveAt(0);
        return one.Item2;
    }

    /// <summary>Has a picture painted to stand behind the title; what's returned is done when it is.</summary>
    public static Task GetBehind(int which, Appearance look) => Behind(which, look);

    /// <summary>Puts one of them up behind the title. It doesn't count among the pictures seen while loading. now waits for it.</summary>
    public void StartBehind(int which, Appearance look, bool now = false)
    {
        Drop();
        (_look, _cover, _friend) = (look, default, null);
        (_t, _in, _lean, Near) = (0, 0, 0, 0);
        _turned = Scenery.Every[which].Turned;
        _of = OrderFor(which, look, default);
        _job = Behind(which, look);
        if (!now) return;
        Hang(_job.GetAwaiter().GetResult());
        (_job, _in) = (null, 1);
    }

    /// <summary>It's put up the other way round, as in a mirror (see <see cref="Scene.Turned"/>).</summary>
    bool _turned;

    /// <summary>How far we've gone into it: 0 at rest, 1 twice as near.</summary>
    public float Near { get; set; }

    // ───────────────────────── The start of the game ─────────────────────────

    static string StartFile => Path.Combine(SaveSystem.AppDir, "cache", "start.pic");
    static bool _kept;

    /// <summary>
    /// Paints the picture for the next start of the game and keeps it in a file, on another thread, once each time the
    /// game runs: so the first thing there is to see is a picture, not the dark while one is painted.
    /// </summary>
    public static void KeepForNextStart(Appearance look, Season? season, Inset cover)
    {
        if (_kept) return;
        _kept = true;
        var copy = look.Clone();
        var of = OrderFor(Choose(season, null), look, cover);
        Task.Run(() =>
        {
            try
            {
                var pic = Scenery.Paint(of.Which, of.W, of.H, copy);
                var px = pic.Flat();
                Directory.CreateDirectory(Path.GetDirectoryName(StartFile)!);
                var tmp = StartFile + ".tmp";
                using (var file = File.Create(tmp))
                {
                    using var head = new BinaryWriter(file, System.Text.Encoding.UTF8, leaveOpen: true);
                    head.Write("HMPIC1");
                    head.Write(of.Which);
                    head.Write(of.W);
                    head.Write(of.H);
                    head.Flush();
                    using var z = new DeflateStream(file, CompressionLevel.Fastest, leaveOpen: true);
                    var row = new byte[of.W * 3];
                    for (int y = 0; y < of.H; y++)
                    {
                        for (int x = 0; x < of.W; x++) { var c = px[y * pic.W + x + Easel.Margin]; (row[x * 3], row[x * 3 + 1], row[x * 3 + 2]) = (c.R, c.G, c.B); }
                        z.Write(row);
                    }
                }
                File.Move(tmp, StartFile, overwrite: true);
            }
            catch (Exception e)
            {
                // No file, no picture straight away: the next start paints one first.
                Console.WriteLine("Couldn't keep a picture for the next start: " + e.Message);
            }
        });
    }

    /// <summary>
    /// The start of the game: puts up the picture kept last time, if there is one, and has the living one painted.
    /// </summary>
    public void StartFromFile(Appearance look, Season? season, Inset cover)
    {
        int? which = null;
        Texture2D? still = null;
        try
        {
            if (File.Exists(StartFile))
            {
                using var file = File.OpenRead(StartFile);
                using var head = new BinaryReader(file, System.Text.Encoding.UTF8, leaveOpen: true);
                if (head.ReadString() == "HMPIC1")
                {
                    int n = head.ReadInt32(), w = head.ReadInt32(), h = head.ReadInt32();
                    if (n >= 0 && n < Scenery.All.Count && w is > 100 and < 4096 && h is > 100 and < 4096)
                    {
                        using var z = new DeflateStream(file, CompressionMode.Decompress);
                        var raw = new byte[w * h * 3];
                        z.ReadExactly(raw);
                        var px = new Color[w * h];
                        for (int i = 0; i < px.Length; i++) px[i] = new Color(raw[i * 3], raw[i * 3 + 1], raw[i * 3 + 2]);
                        still = new Texture2D(Gfx.Device, w, h);
                        GlUpload.Set(still, null, px);
                        which = n;
                    }
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or EndOfStreamException)
        {
            // A broken file: a fresh picture instead.
        }
        Start(look, which, season, cover: cover);
        _still = still;
    }

    public void Update(float dt, Point? pointer = null)
    {
        _t += dt;
        if (_job is { IsCompleted: true } done)
        {
            _job = null;
            if (done.IsCompletedSuccessfully) Hang(done.Result);
            else Console.WriteLine("Couldn't paint a picture: " + done.Exception?.GetBaseException());
        }
        // The window changed its size: the same picture again to fit it, while the old one stays up stretched.
        if (_job == null && _of != null && _pic != null && !Fits(_of, _cover))
        {
            _of = OrderFor(_of.Which, _look, _cover, _friend);
            _job = Paint(_of, _look, false, _friend);
        }
        if (_pic == null) return;
        _in = Math.Min(1, _in + dt * 1.5f);
        if (_in >= 1 && _still != null) { _still.Dispose(); _still = null; }
        foreach (var s in _pic.Life) s.Update(Math.Min(dt, 0.05f));
        float to = pointer is { } p ? Math.Clamp(p.X / (float)HighmeadowGame.ViewW * 2 - 1, -1, 1) : 0;
        _lean += (to - _lean) * Math.Min(1, dt * 1.4f);
    }

    void Hang(Picture p)
    {
        TakeDown();
        if (_still != null) _t = 0;
        _pic = p;
        foreach (var s in p.Sheets)
        {
            var t = new Texture2D(Gfx.Device, p.W, p.H);
            GlUpload.Set(t, null, s.Px!);
            _sheets.Add(t);
        }
        foreach (var f in p.Life.OfType<Frames>())
        {
            // All its frames side by side.
            int n = f.Px.Length;
            var px = new Color[f.W * n * f.H];
            for (int i = 0; i < n; i++)
                for (int y = 0; y < f.H; y++) Array.Copy(f.Px[i], y * f.W, px, y * f.W * n + i * f.W, f.W);
            var t = new Texture2D(Gfx.Device, f.W * n, f.H);
            GlUpload.Set(t, null, px);
            _frames[f] = t;
        }
    }

    /// <summary>Lets go of the picture's textures.</summary>
    public void Drop()
    {
        TakeDown();
        _still?.Dispose();
        _still = null;
    }

    void TakeDown()
    {
        foreach (var t in _sheets) t.Dispose();
        foreach (var t in _frames.Values) t.Dispose();
        _sheets.Clear();
        _frames.Clear();
        _pic = null;
    }

    // ───────────────────────── Drawing ─────────────────────────

    SpriteBatch _sb = null!;
    float _a, _dx, _lit = 1;

    /// <summary>
    /// Draws the picture on the screen, a (0 to 1) clear of the dark; view is where the game's view lies on it. It
    /// begins and ends the batch itself, in the picture's own pixels.
    /// </summary>
    public void Draw(SpriteBatch sb, Rectangle view, float a)
    {
        int left = view.Width * _cover.Left / HighmeadowGame.ViewW;
        var dest = new Rectangle(view.X + left, view.Y, view.Width - left, view.Height * (HighmeadowGame.ViewH - _cover.Bottom) / HighmeadowGame.ViewH);
        if (_still != null && a > 0)
        {
            sb.Begin(samplerState: SamplerState.PointClamp);
            float fit = Math.Max(dest.Width / (float)_still.Width, dest.Height / (float)_still.Height);
            sb.Draw(_still, new Vector2(dest.X + (dest.Width - _still.Width * fit) / 2, dest.Y + (dest.Height - _still.Height * fit) / 2), null, Color.White * a, 0, Vector2.Zero, fit, SpriteEffects.None, 0);
            sb.End();
        }
        float there = _in * _in * (3 - 2 * _in);
        if (_pic == null || a * there <= 0) return;
        // Out of the dark the sheets grow lighter, all of them solid, so that nothing far shines through what's near;
        // only over the picture's own still do they fade in.
        (_lit, _a) = _still != null ? (a, there) : (a * there, 1);
        float k = Math.Max(dest.Width / (float)(_pic.W - 2 * Easel.Margin), dest.Height / (float)_pic.H) * (1 + Near);
        // It sways once a minute or so; what's near sways most, the sky hardly at all.
        float sway = MathF.Sin(_t * 0.13f) * (Easel.Margin * 0.58f) - (_turned ? -_lean : _lean) * (Easel.Margin * 0.38f);
        float Slide(float depth) => MathF.Round((sway * (0.08f + 0.92f * depth) - Easel.Margin) * k) / k;
        _sb = sb;
        var to = Matrix.CreateScale(k) * Matrix.CreateTranslation(dest.X + (dest.Width - (_pic.W - 2 * Easel.Margin) * k) / 2, dest.Y + (dest.Height - _pic.H * k) / 2, 0);
        if (_turned) to *= Matrix.CreateScale(-1, 1, 1) * Matrix.CreateTranslation(dest.X * 2 + dest.Width, 0, 0);
        sb.Begin(samplerState: SamplerState.PointClamp, rasterizerState: _turned ? RasterizerState.CullNone : null, transformMatrix: to);
        for (int i = 0; i < _sheets.Count; i++)
        {
            _dx = Slide(_pic.Sheets[i].Depth);
            sb.Draw(_sheets[i], new Vector2(_dx, 0), Lit(Color.White * _a));
            foreach (var s in _pic.Life)
                if (s.After == i) { _dx = Slide(s.Depth); s.Draw(this); }
        }
        sb.End();
    }

    /// <summary>A colour as far out of the dark as the picture is.</summary>
    Color Lit(Color c) => new((int)(c.R * _lit), (int)(c.G * _lit), (int)(c.B * _lit), c.A);

    void IStroke.Dab(float x, float y, float w, float h, Color c, float a)
    {
        if (a <= 0) return;
        _sb.Draw(Gfx.Pixel, new Vector2(x + _dx, y), null, Lit(c * (Math.Min(1, a) * _a)), 0, Vector2.Zero, new Vector2(MathF.Max(1, MathF.Round(w)), MathF.Max(1, MathF.Round(h))), SpriteEffects.None, 0);
    }

    void IStroke.Light(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1) return;
        int n = (int)MathF.Round(r);
        var add = Lit(c * (Math.Min(1, a) * _a));
        add.A = 0;
        _sb.Draw(Round(n, light: true), new Vector2(MathF.Round(x) - n + _dx, MathF.Round(y) - n), add);
    }

    void IStroke.Puff(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1) return;
        int n = (int)MathF.Round(r);
        _sb.Draw(Round(n, light: false), new Vector2(MathF.Round(x) - n + _dx, MathF.Round(y) - n), Lit(c * (Math.Min(1, a) * _a)));
    }

    void IStroke.Frame(Frames of, int which, float x, float y, float a)
    {
        if (!_frames.TryGetValue(of, out var t)) return;
        which = (which % of.Px.Length + of.Px.Length) % of.Px.Length;
        _sb.Draw(t, new Vector2(x + _dx, y), new Rectangle(which * of.W, 0, of.W, of.H), Lit(Color.White * (a * _a)));
    }

    // Round patches of light and smoke, one of each size, in steps with a dither between them like everything else
    // in the pictures (a smooth glow would look pasted on).
    static readonly Dictionary<int, Texture2D> Rounds = new();
    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    internal static Texture2D Round(int r, bool light)
    {
        // Big ones only in every fourth size.
        if (r > 48) r = (r + 2) / 4 * 4;
        int key = r * 2 + (light ? 1 : 0);
        if (Rounds.TryGetValue(key, out var have)) return have;
        int n = r * 2 + 1, steps = light ? Math.Clamp(r / 3, 5, 26) : Math.Clamp(r / 3, 3, 9);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = 1 - MathF.Sqrt((x - r) * (x - r) + (y - r) * (y - r)) / (r + 0.3f);
                if (d <= 0) continue;
                float v = light ? d * d : Math.Min(1, d * 1.8f), dot = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
                v = Math.Min(1, MathF.Floor(v * steps + dot) / steps);
                px[y * n + x] = new Color(v, v, v, v);
            }
        var t = new Texture2D(Gfx.Device, n, n);
        GlUpload.Set(t, null, px);
        return Rounds[key] = t;
    }
}
