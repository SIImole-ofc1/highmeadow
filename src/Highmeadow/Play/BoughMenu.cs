using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The menu of the title: painted boards that hang from the bough of the old oak like a rope ladder. They're rolled up
/// under it at first; when the cord round them is undone they tumble down, every one caught by its ropes, and swing
/// until they hang still. The wind moves them, and so does the pointer. For a page of the menu they're rolled up again,
/// and pulled up into the crown of the tree if they'd be in its way.
/// (What moves them is in <see cref="Rigging"/>, how they're painted in <see cref="BoughBoards"/>.)
/// </summary>
sealed class BoughMenu
{
    /// <summary>One thing to choose; Note and Second are two lines of small writing on the big board, Count a number on a red button (0 for none).</summary>
    public readonly record struct Entry(string Name, string? Note = null, string? Second = null, int Count = 0);

    sealed class Plank
    {
        public Entry E;
        public bool Big;
        public Print Pic = null!;
        public Rigging.Piece Body = null!;
        public Vector2 Rest;
        public float Lit, Grow;
        /// <summary>Where it was when the rolling up began.</summary>
        public Vector2 From;
        public float FromTurn;
        public Rectangle Place => new((int)(Rest.X - Body.W / 2), (int)(Rest.Y - Body.H / 2), (int)Body.W, (int)Body.H);
    }

    /// <summary>How deep in the picture they hang: just in front of the bough.</summary>
    public const float Depth = 0.965f;
    /// <summary>How far each board of the roll stands out below the one before it.</summary>
    const float Peek = 4;

    readonly Rigging _rig = new();
    readonly Random _rng = new();
    Plank[] _planks = Array.Empty<Plank>();
    readonly List<(Rigging.Cord Left, Rigging.Cord Right)> _ropes = new();
    readonly List<(Vector2 At, Print Pic, Vector2 Origin)> _wound = new();
    BoughBoards.Sizes _z = BoughBoards.Sizes.For(400);
    int _season, _sel;
    Appearance _look = new();
    (int W, int H, Art.Scenery.Around On, int Season) _for;
    bool _down, _rolling, _away;
    float _roll, _front, _vFront, _t, _hoist, _vHoist;
    Vector2 _tiedLeft, _tiedRight;
    Rigging.Piece? _lamp;
    Vector2 _pointer;
    bool _hasPointer;

    public int Selected { get => _sel; set => _sel = Math.Clamp(value, 0, Math.Max(0, _planks.Length - 1)); }
    public int Count => _planks.Length;
    public Entry this[int i] => _planks[i].E;
    /// <summary>They hang (or are falling), and can be chosen from.</summary>
    public bool Down => _down;

    // ───────────────────────── Its pictures ─────────────────────────

    static readonly Dictionary<string, Print> Prints = new();

    static Print Of(string key, Func<Canvas> paint)
    {
        lock (Prints)
        {
            if (!Prints.TryGetValue(key, out var p)) Prints[key] = p = new Print(paint, ahead: true);
            return p;
        }
    }

    static Print Board(Entry e, bool big, int season, BoughBoards.Sizes z) => Of($"board{season}{z}{big}{e.Name}{e.Note != null}", () => BoughBoards.Board(e.Name, e.Note, big, big && e.Note != null, season, z));
    static Print Rope() => Of("rope3", () => BoughBoards.RopePiece(3));
    /// <summary>A thin cord, as the letters of the name hang on.</summary>
    public static Texture2D Thin() => Of("rope1", () => BoughBoards.RopePiece(1)).Now;
    public static Texture2D Cord() => Of("rope2", () => BoughBoards.RopePiece(2)).Now;
    static BustLook Bust(Appearance look) => new("farmer", look, BustScene.Adventurer);
    static Print Face(Appearance look, Mood mood) => Of($"face{look.Key}{mood}", () => Sprites.PaintBust(Bust(look), mood));
    static Print Behind() => Of("facescene", () => Sprites.PaintBustScene(BustScene.Adventurer));

    /// <summary>Has everything painted, on other threads, for a view as big as it is now.</summary>
    public static void GetReady(int season, Appearance look, params Entry[] entries)
    {
        var z = BoughBoards.Sizes.For(HighmeadowGame.ViewH);
        for (int i = 0; i < entries.Length; i++) Board(entries[i], i == 0, season, z);
        Rope();
        if (entries.Length == 0 || entries[0].Note == null) return;
        Behind();
        Face(look, Mood.Calm);
        Face(look, Mood.Happy);
    }

    // ───────────────────────── Tying them up ─────────────────────────

    /// <summary>
    /// What there is to choose. The boards stay as they are if it's still the same; what grows on them changes when they're
    /// tied up again for a picture of another season. New ones have no place yet until then, and can't be chosen.
    /// </summary>
    public void Set(int season, Appearance look, params Entry[] entries)
    {
        bool same = _planks.Length == entries.Length && _planks.Select(p => p.E.Name).SequenceEqual(entries.Select(e => e.Name));
        (_season, _look) = (season, look);
        if (same)
        {
            for (int i = 0; i < entries.Length; i++) _planks[i].E = entries[i];
            return;
        }
        _planks = entries.Select((e, i) => new Plank { E = e, Big = i == 0 }).ToArray();
        _for = default;
        _sel = Math.Clamp(_sel, 0, Math.Max(0, entries.Length - 1));
    }

    /// <summary>Hangs them up, rolled together, under the bough of this picture (again whenever its size has changed).</summary>
    void Tie(Art.Scenery.Overlook pic)
    {
        if (_for == (pic.ViewW, pic.ViewH, pic.What, _season) || _planks.Length == 0) return;
        _for = (pic.ViewW, pic.ViewH, pic.What, _season);
        var z = _z = BoughBoards.Sizes.For(pic.ViewH);
        _rig.Clear();
        _ropes.Clear();
        _wound.Clear();
        float cx = MathF.Max(z.BigW / 2f + 24 * pic.U, pic.ViewW * 0.218f), top = 0;
        const int upper = 4;
        for (int i = 0; i < _planks.Length; i++)
        {
            var p = _planks[i];
            float w = p.Big ? z.BigW : z.W, h = p.Big ? z.BigH : z.H, hole = w / 2 - z.Hole;
            p.Pic = Board(p.E, p.Big, _season, z);
            p.Body = _rig.Add(new Rigging.Piece(w, h, p.Big ? 2.4f : 1) { Sail = p.Big ? 0.6f : 1 });
            if (i == 0)
            {
                // From the bough: two ropes, each as long as it takes for the board to hang level.
                var ends = new[] { -hole, hole }.Select(x => (X: cx + x, Of: pic.BoughAt(cx + x))).ToArray();
                top = ends.Max(e => e.Of.At.Y + e.Of.Thick / 2) + z.First;
                p.Rest = new Vector2(cx, top + h / 2);
                var cords = ends.Select(e =>
                {
                    var from = new Vector2(e.X, e.Of.At.Y + e.Of.Thick * 0.36f);
                    var tie = new Vector2(e.X - cx, -h / 2 + upper);
                    int thick = (int)MathF.Round(e.Of.Thick);
                    _wound.Add((new Vector2(e.X, e.Of.At.Y - e.Of.Thick / 2), Of($"winding{thick}", () => BoughBoards.Winding(thick)), new Vector2(8, 2)));
                    return _rig.Tie(null, from, p.Body, tie, Vector2.Distance(from, p.Rest + tie));
                }).ToArray();
                _ropes.Add((cords[0], cords[1]));
                (_tiedLeft, _tiedRight) = (cords[0].A, cords[1].A);
            }
            else
            {
                var above = _planks[i - 1];
                float aw = above.Body.W / 2 - z.Hole, low = above.Body.H / 2 - BoughBoards.Sizes.Edge - 3;
                p.Rest = new Vector2(cx, top + h / 2);
                Rigging.Cord Hang(int side)
                {
                    Vector2 a = new(side * aw, low), b = new(side * hole, -h / 2 + upper);
                    return _rig.Tie(above.Body, a, p.Body, b, Vector2.Distance(above.Rest + a, p.Rest + b));
                }
                _ropes.Add((Hang(-1), Hang(1)));
            }
            top += h + z.Gap;
        }
        // (The ropes give under all that hangs on them: they're that much shorter, so that everything hangs where it should.)
        float load = 0;
        for (int i = _planks.Length - 1; i >= 0; i--)
        {
            load += _planks[i].Big ? 2.4f : 1;
            foreach (var c in new[] { _ropes[i].Left, _ropes[i].Right }) c.Length -= load * Rigging.Gravity / 2 * c.Give;
        }
        // A lantern beside them, on a rope of its own.
        float lx = MathF.Min(pic.ViewW * 0.392f, cx + z.BigW / 2f + 34 * pic.U);
        var (la, lt) = pic.BoughAt(lx);
        var hook = new Vector2(lx, la.Y + lt * 0.4f);
        _lamp = _rig.Add(new Rigging.Piece(16, 24, 0.5f) { Sail = 1.4f, Drag = 0.6f });
        _lamp.Put(hook + new Vector2(0, 26 * pic.U + 12));
        _rig.Tie(null, hook, _lamp, new Vector2(0, -12), 26 * pic.U);
        foreach (var p in _planks) p.Body.Put(p.Rest);
        if (_down && !_rolling) return;
        _rolling = false;
        _roll = 1;
        if (_hoist > 0) Hoist(_hoist, put: true);
        Glue();
    }

    /// <summary>Where a board of the roll is: behind the first one, a little lower than the one before it.</summary>
    Vector2 Rolled(int i) => _planks[0].Body.Spot(new Vector2(0, (_planks[i].Body.H - _planks[0].Body.H) / 2 + (i == 0 ? 0 : _planks[0].Body.H - _planks[i].Body.H + Peek * i)));

    void Glue()
    {
        for (int i = 1; i < _planks.Length; i++)
        {
            _planks[i].Body.Held = true;
            _planks[i].Body.Put(Rolled(i), _planks[0].Body.Turn);
            _ropes[i].Left.Off = _ropes[i].Right.Off = true;
        }
    }

    /// <summary>The cord is undone: down they come. at once: they hang there already.</summary>
    public void Open(bool atOnce = false)
    {
        if (_down) return;
        _down = true;
        _rolling = _away = false;
        _roll = 0;
        _t = 0;
        if (_for == default) return;
        if (_hoist > 0)
        {
            // From up in the crown they fall until the ropes catch them.
            Hoist(0);
            _ropes[0].Left.Off = _ropes[0].Right.Off = !atOnce;
            _planks[0].Body.Go = new Vector2(((float)_rng.NextDouble() - 0.5f) * 20, 120);
            if (atOnce) _planks[0].Body.Put(_planks[0].Rest);
        }
        for (int i = 1; i < _planks.Length; i++)
        {
            var b = _planks[i].Body;
            b.Held = false;
            b.Go = _planks[0].Body.Go + new Vector2(((float)_rng.NextDouble() - 0.5f) * 14, 20);
            b.Spin = ((float)_rng.NextDouble() - 0.5f) * 0.5f;
            if (!atOnce) continue;
            b.Put(_planks[i].Rest);
            _ropes[i].Left.Off = _ropes[i].Right.Off = false;
        }
    }

    /// <summary>Pulls the whole roll up with its ropes: 0 under the bough, 1 out of the picture.</summary>
    void Hoist(float up, bool put = false)
    {
        _hoist = up;
        if (_for == default || _ropes.Count == 0) return;
        var by = new Vector2(0, -up * (_planks[0].Rest.Y + _planks[0].Body.H / 2 + Peek * _planks.Length + 14));
        (_ropes[0].Left.A, _ropes[0].Right.A) = (_tiedLeft + by, _tiedRight + by);
        if (put) _planks[0].Body.Put(_planks[0].Rest + by);
    }

    /// <summary>They're rolled up; away: and pulled up out of the picture.</summary>
    public void Shut(bool atOnce = false, bool away = false)
    {
        if (away && !_away)
        {
            (_away, _vHoist) = (true, 0);
            if (atOnce) Hoist(1, put: true);
        }
        if (!_down) return;
        _down = false;
        _t = 0;
        if (_for == default) { _roll = 1; return; }
        if (atOnce) { _roll = 1; Glue(); return; }
        _rolling = true;
        _front = _planks.Max(p => p.Body.At.Y + p.Body.H / 2);
        _vFront = 0;
        for (int i = 1; i < _planks.Length; i++)
        {
            var p = _planks[i];
            (p.From, p.FromTurn, p.Body.Held) = (p.Body.At, p.Body.Turn, true);
            _ropes[i].Left.Off = _ropes[i].Right.Off = true;
        }
    }

    // ───────────────────────── What moves them ─────────────────────────

    public void Update(float dt, OverlookView view, Vector2? pointer, Action<string, float> sound)
    {
        if (view.Picture is not { } pic) return;
        Tie(pic);
        if (_planks.Length == 0) return;
        _t += dt;
        // (The wind that goes through the grass gets hold of them too.)
        _rig.Wind = at => (view.Gust(at.X) * 46 + 10 * MathF.Sin(view.Time * 1.7f + at.Y * 0.021f) + 7 * MathF.Sin(view.Time * 2.9f + at.X * 0.05f + at.Y * 0.04f)) * (pic.Rain ? 1.8f : 1);
        if (pointer is { } p)
        {
            var at = view.Under(p, Depth);
            var went = (at - _pointer) / MathF.Max(dt, 0.004f);
            if (_hasPointer && _down)
                foreach (var b in _planks)
                    if (MathF.Abs(b.Body.Into(at).X) < b.Body.W / 2 && MathF.Abs(b.Body.Into(at).Y) < b.Body.H / 2)
                        b.Body.Knock(at, new Vector2(Math.Clamp(went.X, -900, 900) * 0.030f, Math.Clamp(went.Y, -900, 900) * 0.012f) * (b.Big ? 1.6f : 1));
            if (_hasPointer && _lamp != null && Vector2.Distance(at, _lamp.At) < 15) _lamp.Knock(at, new Vector2(Math.Clamp(went.X, -900, 900) * 0.045f, 0));
            _pointer = at;
            _hasPointer = true;
        }
        else _hasPointer = false;
        if (_down)
            for (int i = 0; i < _planks.Length; i++)
                foreach (var c in new[] { _ropes[i].Left, _ropes[i].Right })
                    // A rope is only tied to what's below its upper end: the board has slipped out from behind the one before it.
                    if (c.Off && c.Lower.Y > c.Upper.Y + c.Length * 0.5f) c.Off = false;
        if (_away && _hoist < 1)
        {
            _vHoist += 9 * dt;
            Hoist(Math.Min(1, _hoist + _vHoist * dt));
        }
        _rig.Update(dt);
        if (_rolling)
        {
            // The roll goes up and takes one board after another with it.
            _vFront += 5200 * dt;
            _front -= _vFront * dt;
            bool all = true;
            for (int i = 1; i < _planks.Length; i++)
            {
                var b = _planks[i];
                var to = Rolled(i);
                float half = b.Body.H / 2, y = MathF.Max(to.Y, MathF.Min(b.From.Y, _front + Peek * i - half)), k = b.From.Y - to.Y < 1 ? 1 : Math.Clamp((b.From.Y - y) / (b.From.Y - to.Y), 0, 1);
                bool was = Math.Abs(b.Body.At.Y - to.Y) < 0.5f;
                b.Body.Put(new Vector2(MathHelper.Lerp(b.From.X, to.X, k), y), MathHelper.Lerp(b.FromTurn, _planks[0].Body.Turn, k));
                if (k < 1) all = false;
                else if (!was) { _planks[0].Body.Go += new Vector2(0, -22); sound("boardclack", 0.30f); }
            }
            if (all) { _rolling = false; _roll = 1; }
        }
        else if (!_down) Glue();
        foreach (var (l, r) in _ropes)
        {
            float hit = MathF.Max(l.Caught, r.Caught);
            if (hit > 70 && _down) sound("boardclack", Math.Clamp(hit / 700, 0.10f, 0.6f));
        }
        for (int i = 0; i < _planks.Length; i++)
        {
            float on = i == _sel && _down ? 1 : 0;
            _planks[i].Lit += (on - _planks[i].Lit) * Math.Min(1, dt * 16);
            _planks[i].Grow += (on - _planks[i].Grow) * Math.Min(1, dt * 12);
        }
    }

    // ───────────────────────── Choosing ─────────────────────────

    /// <summary>Returns the board that's chosen, or -1 while still choosing.</summary>
    public int Choose(Input input, OverlookView view, Action<string, float> sound)
    {
        int n = _planks.Length, was = _sel;
        if (n == 0 || !_down || _for == default) return -1;
        if (input.MenuUp) _sel = (_sel + n - 1) % n;
        if (input.MenuDown) _sel = (_sel + 1) % n;
        int picked = -1;
        if (input.MouseInView)
        {
            var at = view.Under(input.Mouse.ToVector2(), Depth);
            for (int i = 0; i < n; i++)
            {
                var r = _planks[i].Place;
                r.Inflate(0, _z.Gap / 2);
                if (!r.Contains(at)) continue;
                if (input.MouseIdle < 0.1f) _sel = i;
                if (input.LeftPressed) (_sel, picked) = (i, i);
                break;
            }
        }
        if (_sel != was)
        {
            sound("signturn", 0.42f);
            _planks[_sel].Body.Go += new Vector2(((float)_rng.NextDouble() - 0.5f) * 20, 46);
        }
        if (input.Confirm || input.InteractPressed) picked = _sel;
        if (picked >= 0)
        {
            sound("signpick", 0.6f);
            _planks[picked].Body.Knock(_planks[picked].Body.At + new Vector2(_planks[picked].Body.W * 0.2f, 0), new Vector2(0, 90));
        }
        return picked;
    }

    /// <summary>A push from the side: a gust, as when we set off.</summary>
    public void Blow(float x) { foreach (var p in _planks) p.Body?.Knock(p.Body.At, new Vector2(x * (0.7f + 0.6f * (float)_rng.NextDouble()), 0)); }

    // ───────────────────────── Drawing them ─────────────────────────

    /// <summary>Draws them on the window, inside the picture; light: how much of the picture is there (it comes up out of the dark).</summary>
    public void Draw(SpriteBatch sb, Rectangle view, OverlookView v, float light)
    {
        if (v.Picture is not { } pic || _planks.Length == 0 || _for == default) return;
        var to = v.To(Depth, view, out float fade);
        if (fade <= 0 || light <= 0) return;
        bool lamps = pic.Light != Art.Scenery.Daylight.Day || pic.Rain, night = pic.Light == Art.Scenery.Daylight.Night;
        // Near the lantern they have more light than the valley.
        var tint = night ? new Color(214, 206, 214) : v.Tint;
        tint = new Color((int)(tint.R * light), (int)(tint.G * light), (int)(tint.B * light)) * fade;
        tint.A = (byte)(255 * fade);
        var rope = Rope().Now;
        bool gone = _away && _hoist >= 1 && _planks[0].Body.At.Y < -_planks[0].Body.H;
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
        foreach (var (at, pic2, origin) in _wound) sb.Draw(pic2.Now, at, null, tint, 0, origin, 1, SpriteEffects.None, 0);
        // The lantern on its rope.
        if (_lamp != null)
        {
            var cord = _rig.Cords[^1];
            Line(sb, rope, cord.Upper, cord.Lower, cord.Length, tint);
            var lamp = Of("lamp", () => Rucksack.Lantern()).Now;
            sb.Draw(lamp, cord.Lower, null, lamps ? new Color(light, light, light) * fade : tint, _lamp.Turn, new Vector2(lamp.Width / 2f, 1), 1, SpriteEffects.None, 0);
        }
        sb.End();
        // From the last to the first: rolled up, the first is in front.
        for (int i = gone ? -1 : _planks.Length - 1; i >= 0; i--)
        {
            var p = _planks[i];
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
            foreach (var c in new[] { _ropes[i].Left, _ropes[i].Right }) if (!c.Off || _down) Line(sb, rope, c.Upper, c.Lower, c.Length, tint);
            sb.End();
            DrawPlank(sb, p, to, tint, light * fade, i == _sel);
        }
        if (!gone && !_down && !_rolling && _planks.Length > 1)
        {
            // Rolled up, it's tied round with the same rope.
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
            var first = _planks[0].Body;
            float foot = first.H / 2 + Peek * (_planks.Length - 1) + 1;
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (first.W / 2 - _z.Hole);
                Line(sb, rope, first.Spot(new Vector2(x, -first.H / 2 + 5)), first.Spot(new Vector2(x, foot)), foot + first.H / 2, tint);
            }
            sb.End();
        }
        if (_lamp == null || !lamps) return;
        // Its light, close about it.
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
        float flame = (0.86f + 0.07f * MathF.Sin(v.Time * 9.1f) + 0.05f * MathF.Sin(v.Time * 23.7f)) * light * fade;
        var fire = _lamp.Spot(new Vector2(0, 4));
        foreach (var (r, a) in new[] { ((int)(64 * pic.U), 0.16f), ((int)(26 * pic.U), 0.34f) })
        {
            var glow = SceneryView.Round(r, light: true);
            sb.Draw(glow, new Vector2(MathF.Round(fire.X) - r, MathF.Round(fire.Y) - r), new Color(1.0f * a * flame, 0.68f * a * flame, 0.30f * a * flame, 0));
        }
        sb.End();
    }

    /// <summary>A rope from one spot to another; if it's longer than that, it hangs in a bow.</summary>
    public static void Line(SpriteBatch sb, Texture2D rope, Vector2 a, Vector2 b, float length, Color tint)
    {
        float l = Vector2.Distance(a, b);
        if (l < 0.5f) return;
        float slack = length > l + 0.5f ? MathF.Min(26, MathF.Sqrt(length * length - l * l) * 0.5f) : 0;
        int parts = slack > 1.5f ? 5 : 1;
        var last = a;
        for (int i = 1; i <= parts; i++)
        {
            float t = i / (float)parts;
            var at = Vector2.Lerp(a, b, t) + new Vector2(0, 4 * t * (1 - t) * slack);
            var d = at - last;
            int len = Math.Max(1, (int)MathF.Ceiling(d.Length()));
            sb.Draw(rope, last, new Rectangle(0, 20 + i * 5, rope.Width, Math.Min(len, rope.Height - 60)), tint, MathF.Atan2(d.Y, d.X) - MathF.PI / 2, new Vector2(rope.Width / 2f, 0), 1, SpriteEffects.None, 0);
            last = at;
        }
    }

    /// <summary>A board of <see cref="BoughBoards"/> where its body is; the batch goes on with the board's own corner as its origin, until End.</summary>
    public static void BeginBoard(SpriteBatch sb, Texture2D tex, Rigging.Piece body, float lit, float grow, Matrix to, Color tint, float light, bool shadow = false)
    {
        int row = tex.Height / 2, w = tex.Width;
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(-w / 2f, -body.H / 2, 0) * Matrix.CreateScale(grow) * Matrix.CreateRotationZ(body.Turn) * Matrix.CreateTranslation(body.At.X, body.At.Y, 0) * to);
        var pos = new Vector2(0, -BoughBoards.Sizes.Cap);
        if (shadow) sb.Draw(tex, pos + new Vector2(1, 3), new Rectangle(0, 0, w, row), Color.Black * (0.30f * light));
        sb.Draw(tex, pos, new Rectangle(0, 0, w, row), tint);
        if (lit > 0.01f) sb.Draw(tex, pos, new Rectangle(0, row, w, row), new Color(light, light, light) * lit);
    }

    void DrawPlank(SpriteBatch sb, Plank p, Matrix to, Color tint, float light, bool sel)
    {
        var tex = p.Pic.Now;
        int w = tex.Width;
        // (Its shadow falls on what's behind it only if that's another board of the roll.)
        BeginBoard(sb, tex, p.Body, p.Lit, 1 + (p.Big ? 0.045f : 0.07f) * p.Grow, to, tint, light, !_down);
        if (p.Big && p.E.Note != null) DrawFace(sb, p, tint, light, sel);
        if (p.E.Count > 0) Badge(sb, w - 12, 5, p.E.Count, light);
        sb.End();
    }

    /// <summary>The farmer of the world played last, at the window of the big board, and what there's to say about it.</summary>
    void DrawFace(SpriteBatch sb, Plank p, Color tint, float light, bool sel)
    {
        int s = _z.Window, x = _z.Hole + 6, y = (int)(p.Body.H - BoughBoards.Sizes.Edge - s) / 2;
        var from = new Rectangle((Sprites.BustW - s) / 2, 5, s, s);
        var all = new Color(light, light, light);
        sb.Draw(Behind().Now, new Vector2(x, y), from, all);
        float b = _t % 4.6f;
        int frame = b is > 3.1f and < 3.24f ? Sprites.BustBlink : sel && b is > 1.2f and < 2.1f ? Sprites.BustGlance : Sprites.BustRest;
        var face = Face(_look, sel ? Mood.Happy : Mood.Calm);
        from.X += frame * Sprites.BustW;
        sb.Draw(face.Tex ?? Face(_look, Mood.Calm).Now, new Vector2(x, y), from, all);
        // The glass in front of them.
        sb.Fill(new Rectangle(x, y, s, 1), Color.Black * (0.35f * light));
        sb.Fill(new Rectangle(x, y, 1, s), Color.Black * (0.25f * light));
        var at = BoughBoards.NoteAt(_z);
        Color cream = Hex(0xFFF0C8).Mul(tint.R / 255f * 0.6f + 0.4f * light), dark = Hex(0x1C1008) * light;
        string Fit(string text) { while (Gfx.Font.Measure(text) > p.Body.W - at.X - 9 && text.Length > 4) text = text[..^3] + ".."; return text; }
        Gfx.Font.DrawOutlined(sb, Fit(p.E.Note!), new Vector2(at.X, at.Y), cream, dark);
        if (p.E.Second != null && BoughBoards.Two(_z)) Gfx.Font.DrawOutlined(sb, Fit(p.E.Second), new Vector2(at.X, at.Y + 10), Hex(0xD8E4A8).Mul(tint.R / 255f * 0.6f + 0.4f * light), dark);
    }

    /// <summary>A red enamel button with a number on it.</summary>
    static void Badge(SpriteBatch sb, int cx, int y, int count, float light)
    {
        string text = count > 99 ? "99" : count.ToString();
        int w = Math.Max(11, Gfx.Font.Measure(text) + 6), x = cx - w / 2;
        void F(int px, int py, int pw, int ph, uint c) => sb.Fill(new Rectangle(x + px, y + py, pw, ph), Hex(c).Mul(light));
        F(1, 0, w - 2, 12, 0x1E0C0A); F(0, 1, w, 10, 0x1E0C0A); F(1, 1, w - 2, 10, 0xB8342A); F(2, 1, w - 4, 1, 0xF08A72); F(1, 10, w - 2, 1, 0x7E1C18);
        Gfx.Font.Draw(sb, text, new Vector2(x + (w - Gfx.Font.Measure(text)) / 2f, y + 2), Hex(0xFFF6E2).Mul(light));
    }
}
