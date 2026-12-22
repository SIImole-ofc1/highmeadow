using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The saved worlds: each is a photograph of its valley in its time of year, with its farmer in front, pegged on a
/// washing line under the open sky. The line is pulled along to look at the next one, and the photographs swing with it,
/// and in the wind. Below the middle one hang three boards: play it, delete it, or go back.
/// </summary>
sealed class WorldLine
{
    public enum Wish { None, Play, Delete, Back }

    sealed class Photo
    {
        public required WorldInfo Of;
        public Rigging.Piece Body = null!;
        public Rigging.Cord Left = null!, Right = null!;
        /// <summary>The paper with what's written on it, and the picture, which takes longer.</summary>
        public Print Paper = null!, Picture = null!;
        /// <summary>How far the picture has come out on the paper; it's there at once if nobody saw it without.</summary>
        public float Big, Out;
        public bool Blank;
    }

    sealed class Tag
    {
        public required Wish Does;
        public required Print Pic;
        public required Rigging.Piece Body;
        public Vector2 Rest;
        public float Lit;
    }

    readonly HighmeadowGame _g;
    readonly Rigging _rig = new();
    readonly Random _rng = new();
    readonly List<Photo> _photos = new();
    readonly List<Tag> _tags = new();
    readonly List<Rigging.Cord> _ropes = new();
    List<WorldInfo> _worlds = new();
    (int W, int H, int Count) _for;
    int _sel, _hot = -1;
    bool _open;
    float _at, _vAt, _shown, _t, _tagsWait;
    Vector2 _pointer;
    bool _hasPointer;

    public WorldLine(HighmeadowGame g) => _g = g;

    public int Selected => _sel;
    int Many => _worlds.Count;

    static int VW => HighmeadowGame.ViewW;
    static int VH => HighmeadowGame.ViewH;
    static float U => VH / 400f;

    // ───────────────────────── The photographs ─────────────────────────

    /// <summary>How big a photograph is, its picture, and the white under it to write on.</summary>
    static (int W, int H, int PicW, int PicH, int Rim) Size
    {
        get
        {
            float u = MathF.Max(0.72f, U);
            int pw = (int)(168 * u), ph = (int)(112 * u), rim = (int)MathF.Round(8 * u);
            return (pw + rim * 2, ph + rim + (int)(46 * u), pw, ph, rim);
        }
    }

    static readonly Dictionary<(int, int, Season), Task<Canvas>> Views = new();
    static readonly Dictionary<string, Print> Prints = new();

    /// <summary>The valley in one time of year: painted once for all the worlds that have it. (One after another, so that they don't get in anyone's way.)</summary>
    static Task<Canvas> View(Season s)
    {
        var (_, _, w, h, _) = Size;
        lock (Views)
        {
            if (Views.TryGetValue((w, h, s), out var v)) return v;
            var light = s switch { Season.Fall => Daylight.Evening, Season.Winter => Daylight.Dawn, _ => Daylight.Day };
            var before = Views.Values.LastOrDefault();
            return Views[(w, h, s)] = Task.Run(async () =>
            {
                if (before != null) await before;
                return Overlook.Photograph(w, h, s, light);
            });
        }
    }

    static Print Of(string key, Func<Canvas> paint)
    {
        if (!Prints.TryGetValue(key, out var p)) Prints[key] = p = new Print(paint, ahead: true);
        return p;
    }

    static (Print Paper, Print Picture) Card(WorldInfo w)
    {
        var z = Size;
        var look = w.Look.Clone();
        var (name, when) = (w.Name, $"{w.Season} {w.Day}, year {w.Year}");
        return (Of($"{z.W} {name} {when}", () => PaintPaper(z.W, z.H, z.PicW, z.PicH, z.Rim, name, when)), Of($"{z.W} {look.Key} {w.Season}", () =>
        {
            var view = View(w.Season);
            return PaintPicture(z.PicW, z.PicH, view.GetAwaiter().GetResult(), look);
        }));
    }

    /// <summary>The paper: white, with a dark place for the picture and the world's name under it.</summary>
    static Canvas PaintPaper(int w, int h, int pw, int ph, int rim, string name, string when)
    {
        var c = new Canvas(w, h);
        int seed = name.Sum(ch => ch * 7) % 997;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Thick white paper, a little yellow along its edges, its corners rounded by many hands.
                int ex = Math.Min(x, w - 1 - x), ey = Math.Min(y, h - 1 - y);
                if (ex + ey < 2) continue;
                float e = MathF.Min(ex, ey), t = N.F(x / 9f, y / 9f, seed, 3) - 0.5f;
                var paper = Hex(0xFBF4E2).Mix(Hex(0xE0CFA8), Math.Clamp(MathF.Exp(-e / 3.4f) * 0.8f + t * 0.35f, 0, 1));
                if (e == 0) paper = Hex(0xB9A27C);
                else if (y == h - 2) paper = paper.Mul(0.9f);
                c.Set(x, y, paper);
            }
        for (int y = -1; y <= ph; y++)
            for (int x = -1; x <= pw; x++)
            {
                if (x < 0 || y < 0 || x == pw || y == ph) { c.Set(rim + x, rim + y, Hex(0x6A5A44)); continue; }
                c.Set(rim + x, rim + y, Hex(0x4A3E32).Mix(Hex(0x5E5040), N.F(x / 30f, y / 18f, seed + 3, 3)));
            }
        // Its name, and how far it has come.
        int under = h - ph - rim, room = w - rim * 2, px = Lettering.Fit(name, room, Math.Max(12, (int)(under * 0.40f)), 10);
        var (letters, line) = Lettering.Paint(name, px, Lettering.Brown);
        c.Blit(letters, (w - Lettering.Measure(name, px)) / 2 - 4, rim + ph + (int)(under * 0.44f) - line);
        int small = Lettering.Fit(when, room, Math.Max(10, (int)(under * 0.27f)), 9);
        var (words, foot) = Lettering.Paint(when, small, Lettering.Brown);
        c.Blit(words, (w - Lettering.Measure(when, small)) / 2 - 4, rim + ph + (int)(under * 0.82f) - foot);
        return c;
    }

    /// <summary>The photograph itself: the valley in that time of year, and the world's farmer in front.</summary>
    static Canvas PaintPicture(int pw, int ph, Canvas view, Appearance look)
    {
        var c = new Canvas(pw, ph);
        for (int y = 0; y < ph; y++)
            for (int x = 0; x < pw; x++)
            {
                // Darker towards its corners, as old lenses had it.
                float dx = (x - pw / 2f) / (pw / 2f), dy = (y - ph / 2f) / (ph / 2f), d = dx * dx * 0.7f + dy * dy * 0.7f;
                c.Set(x, y, view.Get(x, y).Mul(1 - 0.34f * MathF.Max(0, d - 0.35f)));
            }
        var bust = Sprites.PaintBust(new BustLook("farmer", look, BustScene.Adventurer), Mood.Happy);
        int bw = Sprites.BustW, bh = bust.H, big = ph >= 150 ? 2 : 1, bx = (int)(pw * 0.23f) - bw * big / 2, by = ph - bh * big;
        for (int y = 0; y < bh * big; y++)
            for (int x = 0; x < bw * big; x++)
                if (bust.Has(Sprites.BustRest * bw + x / big, y / big)) c.Set(bx + x, by + y, bust.Get(Sprites.BustRest * bw + x / big, y / big));
        return c;
    }

    /// <summary>What's on the line, the one played last first.</summary>
    public void Set(List<WorldInfo> worlds)
    {
        _worlds = worlds;
        _sel = Math.Clamp(_sel, 0, Math.Max(0, Many - 1));
        _for = default;
    }

    /// <summary>Has them all printed while there's time.</summary>
    public void GetReady()
    {
        Lettering.Measure("a", 12);
        foreach (var w in _worlds.Take(6)) Card(w);
    }

    // ───────────────────────── The line ─────────────────────────

    float Step => Size.W * 1.13f;
    float Middle => VW * 0.5f;

    /// <summary>How high the line hangs at a place across the view.</summary>
    static float LineY(float x)
    {
        float t = (x / VW - 0.5f) * 2;
        return (30 - 19 * t * t) * MathF.Max(0.72f, U);
    }

    void Hang()
    {
        if (_for == (VW, VH, Many) || Many == 0) return;
        _for = (VW, VH, Many);
        _rig.Clear();
        _photos.Clear();
        _tags.Clear();
        _ropes.Clear();
        var z = Size;
        // The boards, on two long ropes behind the photographs.
        var s = BoughBoards.Sizes.For(VH) with { };
        var wide = s with { W = (int)(s.W * 0.86f) };
        var half = s with { W = (wide.W - 8) / 2, H = Math.Max(17, (int)(s.H * 0.84f)), Letter = Math.Max(10, s.Letter - 2), Hole = 7 };
        float top = LineY(Middle) + 12 * U + z.H + 15 * MathF.Max(0.72f, U);
        Tag Board(string name, Wish does, BoughBoards.Sizes size, float x, float y)
        {
            var body = _rig.Add(new Rigging.Piece(size.W, size.H, size.W / 120f) { Sail = 0.8f });
            var t = new Tag { Does = does, Body = body, Rest = new Vector2(x, y + size.H / 2f), Pic = Of($"{name} {size.W} {NoticeBoard.Season}", () => BoughBoards.Board(name, null, false, false, Math.Max(0, NoticeBoard.Season), size)) };
            _tags.Add(t);
            return t;
        }
        var play = Board("Play", Wish.Play, wide, Middle, top);
        float low = top + wide.H + 7 * U;
        var delete = Board("Delete", Wish.Delete, half, Middle - half.W / 2f - 4, low);
        var back = Board("Back", Wish.Back, half, Middle + half.W / 2f + 4, low);
        void Rope(Rigging.Piece? from, Vector2 a, Tag to, Vector2 b)
        {
            var start = from == null ? a : _tags.First(t => t.Body == from).Rest + a;
            _ropes.Add(_rig.Tie(from, a, to.Body, b, Vector2.Distance(start, to.Rest + b)));
        }
        float hole = wide.W / 2f - wide.Hole;
        foreach (int side in new[] { -1, 1 })
        {
            float x = Middle + side * hole;
            Rope(null, new Vector2(x, LineY(x)), play, new Vector2(side * hole, -wide.H / 2f + 4));
            foreach (var (t, mid) in new[] { (delete, -1), (back, 1) })
            {
                float at = mid * (half.W / 2f + 4) + side * (half.W / 2f - half.Hole);
                Rope(play.Body, new Vector2(at, wide.H / 2f - BoughBoards.Sizes.Edge - 3), t, new Vector2(side * (half.W / 2f - half.Hole), -half.H / 2f + 4));
            }
        }
        foreach (var w in _worlds)
        {
            var (paper, picture) = Card(w);
            var p = new Photo { Of = w, Paper = paper, Picture = picture };
            p.Body = _rig.Add(new Rigging.Piece(z.W, z.H, 1.1f) { Sail = 0.9f, Drag = 1.5f });
            _photos.Add(p);
            p.Left = _rig.Tie(null, default, p.Body, new Vector2(-z.W * 0.30f, -z.H / 2f + 2), 5 * U);
            p.Right = _rig.Tie(null, default, p.Body, new Vector2(z.W * 0.30f, -z.H / 2f + 2), 5 * U);
        }
        Pull();
        foreach (var p in _photos) p.Body.Put(new Vector2((p.Left.A.X + p.Right.A.X) / 2, (p.Left.A.Y + p.Right.A.Y) / 2 + 5 * U + z.H / 2f));
        foreach (var t in _tags) t.Body.Put(t.Rest);
        if (_shown <= 0 || !_open) Fold();
    }

    /// <summary>The boards wait above the picture until they're let down.</summary>
    void Fold()
    {
        foreach (var t in _tags)
        {
            t.Body.Put(t.Rest - new Vector2(0, VH));
            t.Body.Held = true;
        }
        foreach (var r in _ropes) r.Off = true;
    }

    /// <summary>The pegs go where the line has been pulled to.</summary>
    void Pull()
    {
        for (int i = 0; i < _photos.Count; i++)
        {
            float x = Middle + (i - _at) * Step + (1 - _shown) * (_open ? 1 : -1) * VW * 1.25f, d = Size.W * 0.30f;
            _photos[i].Left.A = new Vector2(x - d, LineY(x - d));
            _photos[i].Right.A = new Vector2(x + d, LineY(x + d));
        }
    }

    public void Go(int to) => _sel = Math.Clamp(to, 0, Math.Max(0, Many - 1));

    public void Open()
    {
        _open = true;
        _sel = 0;
        (_at, _vAt, _t, _tagsWait) = (0, 0, 0, 0.42f);
        _for = default;
        if (!_g.Dev.IsShot || _g.Dev.Menu == "toworlds") return;
        _shown = 1;
        _tagsWait = 0;
    }

    public void Shut() => _open = false;

    public void Update(float dt, bool active, Action<string, float> sound)
    {
        if (!_open && _shown <= 0) return;
        Hang();
        if (_photos.Count == 0) { _shown = 0; return; }
        _t += dt;
        // Pulled in from the right, and away to the left.
        _shown = _open ? Math.Min(1, _shown + dt * MathF.Max(0.12f, 5.2f * (1 - _shown))) : Math.Max(0, _shown - dt * 3.4f);
        if (_open && _shown > 0.9985f) _shown = 1;
        float to = Math.Clamp(_sel, 0, Many - 1);
        _vAt += ((to - _at) * 74 - _vAt * 15) * dt;
        _at += _vAt * dt;
        Pull();
        if (_open && _tags.Count > 0 && _tags[0].Body.Held && (_tagsWait -= dt) <= 0)
        {
            foreach (var t in _tags)
            {
                t.Body.Held = false;
                t.Body.Put(t.Rest - new Vector2(0, _g.Dev.IsShot ? 0 : 0.62f * VH));
                t.Body.Go = new Vector2(((float)_rng.NextDouble() - 0.5f) * 30, 260);
            }
            foreach (var r in _ropes) r.Off = false;
        }
        if (!_open && _tags.Count > 0) foreach (var t in _tags) { t.Body.Held = true; t.Body.At.Y -= dt * VH * 2.6f; }
        _rig.Wind = at => (22 * MathF.Sin(_t * 0.9f - at.X * 0.006f) + 12 * MathF.Sin(_t * 2.3f + at.X * 0.013f)) * (at.Y > VH * 0.5f ? 0.6f : 1.5f);
        if (_g.Input.MouseInView)
        {
            var p = _g.Input.Mouse.ToVector2();
            if (_hasPointer && active)
            {
                var went = (p - _pointer) / MathF.Max(dt, 0.004f);
                foreach (var b in _photos.Select(x => x.Body).Concat(_tags.Select(x => x.Body)))
                {
                    var s = b.Into(p);
                    if (!b.Held && MathF.Abs(s.X) < b.W / 2 && MathF.Abs(s.Y) < b.H / 2) b.Knock(p, new Vector2(Math.Clamp(went.X, -900, 900) * 0.022f, 0));
                }
            }
            (_pointer, _hasPointer) = (p, true);
        }
        _rig.Update(dt);
        foreach (var r in _ropes) if (r.Caught > 90) { sound("boardclack", Math.Clamp(r.Caught / 1100, 0.1f, 0.5f)); break; }
        for (int i = 0; i < _photos.Count; i++)
        {
            var p = _photos[i];
            p.Big += ((i == _sel ? 1 : 0) - p.Big) * Math.Min(1, dt * 9);
            if (p.Picture.Tex == null) p.Blank = true;
            else p.Out = p.Blank ? Math.Min(1, p.Out + dt / 1.3f) : 1;
        }
        foreach (var t in _tags) t.Lit += ((_hot >= 0 && _tags[_hot] == t ? 1 : 0) - t.Lit) * Math.Min(1, dt * 16);
    }

    public Wish Choose(Input input, Action<string, float> sound)
    {
        int was = _sel, hot = _hot;
        if (input.Cancel) { sound("menu", 0.7f); return Wish.Back; }
        if (input.MenuLeft || input.MenuUp) Go(_sel - 1);
        if (input.MenuRight || input.MenuDown) Go(_sel + 1);
        if (input.Wheel != 0) Go(_sel - Math.Sign(input.Wheel));
        var wish = Wish.None;
        if (input.MouseInView && (input.MouseIdle < 0.1f || input.LeftPressed))
        {
            _hot = -1;
            var at = input.Mouse.ToVector2();
            for (int i = 0; i < _tags.Count; i++)
            {
                var s = at - _tags[i].Rest;
                if (MathF.Abs(s.X) < _tags[i].Body.W / 2 + 1 && MathF.Abs(s.Y) < _tags[i].Body.H / 2 + 2) _hot = i;
            }
            if (_hot >= 0) { if (input.LeftPressed) wish = _tags[_hot].Does; }
            else if (input.LeftPressed)
                foreach (int i in Enumerable.Range(0, _photos.Count).OrderBy(i => Math.Abs(i - _sel)))
                {
                    var b = _photos[i].Body;
                    var s = b.Into(at) / (0.78f + 0.22f * _photos[i].Big);
                    if (MathF.Abs(s.X) > b.W / 2 || MathF.Abs(s.Y) > b.H / 2) continue;
                    if (i == _sel) wish = Wish.Play;
                    else Go(i);
                    break;
                }
        }
        if (_hot != hot && _hot >= 0) sound("signtick", 0.4f);
        if (_sel != was) sound("lineslip", 0.6f);
        if (input.Confirm || input.InteractPressed) wish = Wish.Play;
        if (input.Pressed(Keys.Delete) || input.Pressed(Keys.Back)) wish = Wish.Delete;
        if (wish != Wish.None)
        {
            sound("signpick", 0.6f);
            var t = _tags.FirstOrDefault(t => t.Does == wish);
            t?.Body.Knock(t.Body.At + new Vector2(t.Body.W * 0.2f, 0), new Vector2(0, 70));
        }
        return wish;
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, Rectangle view)
    {
        if (_shown <= 0 || _photos.Count == 0) return;
        float k = view.Width / (float)VW, a = Math.Min(1, _shown * 1.6f), u = MathF.Max(0.72f, U);
        var to = Matrix.CreateScale(k) * Matrix.CreateTranslation(view.X, view.Y, 0);
        // The valley steps back a little behind them.
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
        sb.Fill(new Rectangle(0, 0, VW + 1, VH + 1), Hex(0x0C1024) * (0.40f * a));
        var rope = BoughMenu.Cord();
        foreach (var r in _ropes) if (!r.Off) BoughMenu.Line(sb, rope, r.Upper, r.Lower, r.Length, Color.White);
        sb.End();
        for (int i = 0; i < _tags.Count; i++)
        {
            var t = _tags[i];
            if (t.Body.At.Y < -40) continue;
            BoughMenu.BeginBoard(sb, t.Pic.Now, t.Body, t.Lit, 1 + 0.05f * t.Lit, to, Color.White, 1);
            sb.End();
        }
        // The line itself, sagging across the picture, with small lamps on it.
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
        float up = (1 - Math.Min(1, _shown * 1.3f)) * -60 * u;
        var last = new Vector2(-8, LineY(-8) + up);
        for (int i = 1; i <= 24; i++)
        {
            float x = -8 + (VW + 16) * i / 24f;
            var at = new Vector2(x, LineY(x) + up);
            BoughMenu.Line(sb, rope, last, at, 0, Color.White);
            last = at;
        }
        float gap = 34 * u, slid = _at * Step % gap;
        for (float x = -slid; x < VW + gap; x += gap) Lamp(sb, new Vector2(x, LineY(x) + up + 3), x);
        sb.End();
        foreach (var p in _photos.OrderBy(p => p.Big)) DrawPhoto(sb, p, to);
    }

    /// <summary>A small round lamp on the line, and its light.</summary>
    void Lamp(SpriteBatch sb, Vector2 at, float x)
    {
        int px = (int)MathF.Round(at.X), py = (int)MathF.Round(at.Y);
        float burn = 0.80f + 0.12f * MathF.Sin(_t * 2.1f + x * 0.7f) + 0.06f * MathF.Sin(_t * 7.7f + x);
        sb.Fill(new Rectangle(px - 1, py - 1, 3, 2), Hex(0x2A1A10));
        sb.Fill(new Rectangle(px - 1, py + 1, 3, 4), Hex(0xFFC24A));
        sb.Fill(new Rectangle(px - 2, py + 2, 5, 2), Hex(0xFFD877));
        sb.Fill(new Rectangle(px, py + 2, 1, 2), Hex(0xFFFBE4));
        foreach (var (r, a) in new[] { (13, 0.30f), (30, 0.10f) })
            sb.Draw(SceneryView.Round(r, light: true), new Vector2(px - r, py + 3 - r), new Color(1.0f * a * burn, 0.66f * a * burn, 0.26f * a * burn, 0));
    }

    void DrawPhoto(SpriteBatch sb, Photo p, Matrix to)
    {
        var z = Size;
        float size = 0.78f + 0.22f * p.Big;
        // It hangs by its upper edge: that's where it grows from.
        var edge = p.Body.Spot(new Vector2(0, -z.H / 2f + 2));
        if (edge.X < -z.W || edge.X > VW + z.W) return;
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(-z.W / 2f, -2, 0) * Matrix.CreateScale(size) * Matrix.CreateRotationZ(p.Body.Turn) * Matrix.CreateTranslation(edge.X, edge.Y, 0) * to);
        var dim = Color.White.Mul(0.62f + 0.38f * p.Big);
        sb.Fill(new Rectangle(4, 5, z.W, z.H), Color.Black * 0.28f);
        sb.Draw(p.Paper.Now, Vector2.Zero, dim);
        // (A photograph that has only just been taken comes out slowly, brown at first.)
        if (p.Out > 0) sb.Draw(p.Picture.Now, new Vector2(z.Rim, z.Rim), dim.Mix(Hex(0xC09468).Mul(0.62f + 0.38f * p.Big), 1 - p.Out) * (p.Out * p.Out * (3 - 2 * p.Out)));
        if (p.Big > 0.3f)
        {
            // The chosen one has a rim of light.
            var c = Hex(0xFFD86A) * ((p.Big - 0.3f) / 0.7f * (0.62f + 0.20f * MathF.Sin(_t * 3.4f)));
            sb.Fill(new Rectangle(1, 0, z.W - 2, 1), c);
            sb.Fill(new Rectangle(1, z.H - 1, z.W - 2, 1), c);
            sb.Fill(new Rectangle(0, 1, 1, z.H - 2), c);
            sb.Fill(new Rectangle(z.W - 1, 1, 1, z.H - 2), c);
        }
        // The two pegs that hold it.
        foreach (int side in new[] { -1, 1 })
        {
            int x = (int)(z.W / 2f + side * z.W * 0.30f) - 2;
            void F(int dx, int dy, int w, int h, uint col) => sb.Fill(new Rectangle(x + dx, -7 + dy, w, h), Hex(col).Mul(0.70f + 0.30f * p.Big));
            F(-1, 0, 7, 16, 0x2A170B);
            F(0, 1, 2, 14, 0xE2B878);
            F(3, 1, 2, 14, 0xC08E4E);
            F(2, 4, 1, 11, 0x5A3618);
            F(0, 6, 5, 2, 0x8A8A92);
        }
        sb.End();
    }

    /// <summary>What's written over the picture: when it was played last, and the keys.</summary>
    public void DrawWords(SpriteBatch sb)
    {
        if (Many == 0 || _shown < 0.6f) return;
        var f = Gfx.Font;
        float a = Math.Clamp((_shown - 0.6f) * 2.5f, 0, 1);
        var w = _worlds[_sel];
        string text = $"{(Many > 1 ? $"{_sel + 1} of {Many}   ·   " : "")}{w.Gold:N0}g   ·   played {Ago(w.LastPlayed)}";
        f.DrawOutlined(sb, text, new Vector2((int)(Middle - f.Measure(text) / 2f), VH - 30), Hex(0xFFF3D6) * a, Hex(0x1C1218) * a);
        Ui.Hints(sb, (int)Middle + 118, VH - 15, ("◄►", "Look"), ("Enter", "Play"), ("Del", "Delete"), ("Esc", "Back"));
    }

    static string Ago(DateTime when)
    {
        var d = DateTime.Now - when;
        if (d.TotalMinutes < 2) return "just now";
        if (d.TotalHours < 1) return $"{(int)d.TotalMinutes} min ago";
        if (d.TotalDays < 1) return $"{(int)d.TotalHours} h ago";
        if (d.TotalDays < 2) return "yesterday";
        return $"{(int)d.TotalDays} days ago";
    }
}
