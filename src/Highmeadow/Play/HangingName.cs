using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// The game's name over the title: ten wooden letters (see <see cref="WoodLetters"/>), each on two cords of its own from
/// somewhere above. They come down one after another, are caught, bounce and swing, and each has its own note, like the
/// bars of a xylophone: it sounds when it's caught, and whenever the pointer touches it. Under them hangs a small board
/// with what the game is.
/// </summary>
sealed class HangingName
{
    /// <summary>How deep in the picture they hang: a little nearer than the boards.</summary>
    public const float Depth = 1.03f;
    const string Under = "a cozy farm in the mountains";

    sealed class Set
    {
        public required Task<WoodLetters.Letter[]> Job;
        public Print[]? Prints;
    }

    static readonly Dictionary<(int Scale, int Season), Set> Sets = new();
    static readonly Dictionary<string, Print> Boards = new();

    /// <summary>How big a letter's measure is in pixels: as big as there's room for it to the right of the bough.</summary>
    static float ScaleFor(int w, int h) => MathF.Round(MathF.Min(0.37f * h / 400f, (w * 0.535f - 9 * Gap(h)) / WoodLetters.Measure(1, 0)), 3);
    static float Gap(int h) => MathF.Max(1, 2 * h / 400f);

    static Set Letters(int w, int h, int season)
    {
        float scale = ScaleFor(w, h);
        var key = ((int)MathF.Round(scale * 1000), season);
        if (!Sets.TryGetValue(key, out var s)) Sets[key] = s = new Set { Job = Task.Run(() => WoodLetters.Paint(scale, season)) };
        return s;
    }

    static Print Board(int h, int season)
    {
        string key = $"{h} {season}";
        if (!Boards.TryGetValue(key, out var p)) Boards[key] = p = new Print(() => BoughBoards.Strip(Under, season, h / 400f), ahead: true);
        return p;
    }

    /// <summary>Has it carved on other threads, for a view as big as it is now.</summary>
    public static void GetReady(int season)
    {
        Letters(HighmeadowGame.ViewW, HighmeadowGame.ViewH, season);
        Board(HighmeadowGame.ViewH, season);
    }

    // ───────────────────────── Hung up ─────────────────────────

    sealed class Hung
    {
        public Rigging.Piece Body = null!;
        public Vector2 Rest;
        public Rigging.Cord Left = null!, Right = null!;
        /// <summary>How long until it's let go, or pulled up; and where it hung when that began.</summary>
        public float Wait, From;
        /// <summary>It hasn't come down yet: its note is still to come.</summary>
        public bool Falling;
        public float Rang, Lit;
        public bool Under;
    }

    readonly Rigging _rig = new();
    readonly Random _rng = new();
    readonly Hung[] _all = new Hung[WoodLetters.Text.Length + 1];
    WoodLetters.Letter[]? _art;
    Print[]? _prints;
    Print? _board;
    (int W, int H, int Season) _for;
    int _season;
    bool _down, _atOnce;
    float _t, _u = 1;
    Vector2 _pointer;
    bool _hasPointer;

    int Board1 => _all.Length - 1;
    float Far => 124 * _u;

    /// <summary>Ties them up for this picture (again whenever its size has changed). False while they're still being carved.</summary>
    bool Tie(Overlook pic)
    {
        var want = (pic.ViewW, pic.ViewH, _season);
        if (_for == want) return true;
        var set = Letters(pic.ViewW, pic.ViewH, _season);
        if (!set.Job.IsCompleted) return false;
        // (They're painted already: this only makes textures of them, one a frame unless they're wanted sooner.)
        set.Prints ??= set.Job.Result.Select(l => new Print(() => l.Pic, now: true, ahead: true)).ToArray();
        _for = want;
        (_art, _prints, _board, _u) = (set.Job.Result, set.Prints, Board(pic.ViewH, _season), pic.U);
        float scale = ScaleFor(pic.ViewW, pic.ViewH), gap = Gap(pic.ViewH), all = WoodLetters.Measure(scale, gap);
        float x0 = pic.ViewW * 0.972f - all, foot = 17 * _u + 100 * scale;
        _rig.Clear();
        float x = x0;
        for (int i = 0; i < _art.Length; i++)
        {
            var l = _art[i];
            float across = (x + l.Wide / 2 - x0) / all * 2 - 1;
            // They hang in a gentle bow, highest in the middle.
            var rest = new Vector2(x + l.Wide / 2, foot + 7 * _u * across * across - l.High / 2);
            var h = _all[i] = new Hung { Rest = rest, Falling = true };
            h.Body = _rig.Add(new Rigging.Piece(l.Wide, l.High, 0.55f + 0.45f * l.Wide / (90 * scale)) { Sail = 0.55f, Drag = 1.05f });
            var mid = new Vector2(l.Foot.X, l.Foot.Y - l.High / 2);
            Vector2 a = new Vector2(l.Left.X, l.Left.Y) - mid, b = new Vector2(l.Right.X, l.Right.Y) - mid;
            // The cords lean towards each other, so that a letter turns a little as it swings.
            Rigging.Cord Cord(Vector2 tie)
            {
                var from = new Vector2(rest.X + tie.X * 0.62f, -70 * _u);
                var c = _rig.Tie(null, from, h.Body, tie, Vector2.Distance(from, rest + tie));
                c.Length -= Rigging.Gravity / 2 * c.Give;
                return c;
            }
            (h.Left, h.Right) = (Cord(a), Cord(b));
            x += l.Wide + gap;
        }
        // The board under them hangs from the h on one side and from the d on the other.
        var tex = _board.Now;
        var (ha, d) = (_all[3], _all[7]);
        Vector2 ta = new((24 - 49) * scale, ha.Body.H / 2 + 5 * _u), tb = new((36 - 45) * scale, d.Body.H / 2 + 5 * _u);
        float cx = (ha.Rest.X + ta.X + d.Rest.X + tb.X) / 2, high = tex.Height - BoughBoards.Sizes.Cap, half = MathF.Min(tex.Width / 2f - 7 * _u, (d.Rest.X + tb.X - ha.Rest.X - ta.X) / 2);
        var u = _all[Board1] = new Hung { Rest = new Vector2(cx, MathF.Max(ha.Rest.Y + ta.Y, d.Rest.Y + tb.Y) + 11 * _u + high / 2), Falling = true, Under = true };
        u.Body = _rig.Add(new Rigging.Piece(tex.Width, high, 0.8f));
        Rigging.Cord Low(Hung of, Vector2 tie, float to)
        {
            Vector2 b = new(to, -high / 2 + 3);
            return _rig.Tie(of.Body, tie, u.Body, b, Vector2.Distance(of.Rest + tie, u.Rest + b));
        }
        (u.Left, u.Right) = (Low(ha, ta, -half), Low(d, tb, half));
        foreach (var h in _all)
        {
            if (_down) { h.Body.Put(h.Rest); h.Falling = false; }
            else Lift(h);
        }
        // (Asked for before there was anything to let down: it comes down now.)
        if (_down && _t == 0 && !_atOnce) { _down = false; Down(); }
        return true;
    }

    void Lift(Hung h)
    {
        h.Body.Put(h.Rest - new Vector2(0, Far));
        h.Body.Held = h.Falling = true;
        if (h.Under) h.Left.Off = h.Right.Off = true;
    }

    /// <summary>What grows on them.</summary>
    public int Season { set => _season = value; }

    /// <summary>Lets them down, one after the other. atOnce: they hang there already.</summary>
    public void Down(bool atOnce = false)
    {
        if (_down) return;
        _down = true;
        _atOnce = atOnce;
        _t = 0;
        if (_for == default) return;
        for (int i = 0; i < _all.Length; i++)
        {
            var h = _all[i];
            // (The board comes down with the d.)
            h.Wait = 0.02f + 0.075f * (h.Under ? 7 : i) + 0.02f * (float)_rng.NextDouble();
            h.Falling = true;
            if (atOnce)
            {
                h.Body.Held = h.Falling = h.Left.Off = h.Right.Off = false;
                h.Body.Put(h.Rest);
                h.Wait = 0;
            }
            else if (!h.Body.Held) Lift(h);
        }
    }

    /// <summary>Pulls them up out of the picture.</summary>
    public void Up(bool atOnce = false)
    {
        if (!_down) return;
        _down = false;
        _t = 0;
        if (_for == default) return;
        for (int i = 0; i < _all.Length; i++)
        {
            var h = _all[i];
            (h.Wait, h.From) = (0.018f * (h.Under ? 0 : 1 + (i * 7 + 3) % 5), h.Body.At.Y);
            if (atOnce) Lift(h);
        }
    }

    /// <summary>All of it has come down.</summary>
    public bool Settled => _down && _for != default && _all.All(h => !h.Falling);

    public void Update(float dt, OverlookView view, Vector2? pointer, Action<string, float> sound)
    {
        if (view.Picture is not { } pic) return;
        if (!Tie(pic)) return;
        _t += dt;
        _rig.Wind = at => (view.Gust(at.X) * 40 + 9 * MathF.Sin(view.Time * 1.9f + at.X * 0.011f)) * (pic.Rain ? 1.8f : 1);
        for (int i = 0; i < _all.Length; i++)
        {
            var h = _all[i];
            h.Rang = Math.Max(0, h.Rang - dt);
            h.Lit = Math.Max(0, h.Lit - dt * 2.6f);
            if (_down)
            {
                if (!h.Body.Held || (h.Wait -= dt) > 0) continue;
                h.Body.Held = false;
                h.Body.Go = new Vector2(((float)_rng.NextDouble() - 0.5f) * 60, 40);
                h.Body.Spin = ((float)_rng.NextDouble() - 0.5f) * 3.4f;
                if (!h.Under) h.Left.Off = h.Right.Off = false;
            }
            else if ((h.Wait -= dt) <= 0 && h.Body.At.Y > h.Rest.Y - Far)
            {
                // Pulled up, faster and faster.
                h.Body.Held = true;
                if (h.Under) h.Left.Off = h.Right.Off = true;
                h.Body.At.Y = MathF.Max(h.Rest.Y - Far, h.From - 0.5f * 2900 * _u * h.Wait * h.Wait);
                h.Body.Turn *= 1 - Math.Min(1, dt * 8);
                h.Falling = true;
            }
        }
        var b = _all[Board1];
        if (_down && !b.Body.Held)
            foreach (var c in new[] { b.Left, b.Right })
                if (c.Off && c.Lower.Y > c.Upper.Y + c.Length * 0.4f) c.Off = false;
        Touch(view, pointer, dt, sound);
        _rig.Update(dt);
        if (_down) Bump(sound);
        for (int i = 0; i < _all.Length; i++)
        {
            var h = _all[i];
            float hit = MathF.Max(h.Left.Caught, h.Right.Caught);
            if (hit < 90 || !_down) continue;
            if (h.Under) { if (h.Falling) sound("boardclack", 0.22f); h.Falling = false; }
            else if (h.Falling) { h.Falling = false; Ring(i, 0.62f, sound); }
        }
    }

    /// <summary>They don't swing through one another: neighbours knock together, and push each other on.</summary>
    void Bump(Action<string, float> sound)
    {
        for (int i = 0; i + 1 < Board1; i++)
        {
            Rigging.Piece a = _all[i].Body, b = _all[i + 1].Body;
            if (a.Held || b.Held) continue;
            // (One that's still high up is above its neighbour, not beside it.)
            if (MathF.Abs(a.At.Y - b.At.Y - _all[i].Rest.Y + _all[i + 1].Rest.Y) > MathF.Min(a.H, b.H) * 0.7f) continue;
            float room = (_all[i + 1].Rest.X - _all[i].Rest.X) * 0.93f, close = room - (b.At.X - a.At.X);
            if (close <= 0) continue;
            float all = a.Im + b.Im, meet = a.Go.X - b.Go.X;
            a.At.X -= close * 0.5f * a.Im / all * 2;
            b.At.X += close * 0.5f * b.Im / all * 2;
            if (meet <= 0) continue;
            float push = 1.25f * meet / all;
            a.Go.X -= push * a.Im;
            b.Go.X += push * b.Im;
            if (meet > 45) sound("boardclack", Math.Clamp(meet / 900, 0.04f, 0.22f));
        }
    }

    void Ring(int i, float loud, Action<string, float> sound)
    {
        var h = _all[i];
        if (h.Rang > 0) return;
        h.Rang = 0.16f;
        h.Lit = 1;
        sound($"chime{i}", loud);
    }

    /// <summary>The pointer brushes them aside, and plays them as it goes.</summary>
    void Touch(OverlookView view, Vector2? pointer, float dt, Action<string, float> sound)
    {
        if (pointer is not { } p || !_down) { _hasPointer = false; return; }
        var at = view.Under(p, Depth);
        if (_hasPointer)
        {
            var went = at - _pointer;
            var speed = went / MathF.Max(dt, 0.004f);
            int steps = Math.Clamp((int)(went.Length() / 6), 1, 24);
            foreach (int i in Enumerable.Range(0, _all.Length))
            {
                var h = _all[i];
                if (h.Falling) continue;
                bool In(Vector2 q) { var s = h.Body.Into(q); return MathF.Abs(s.X) < h.Body.W / 2 && MathF.Abs(s.Y) < h.Body.H / 2; }
                bool was = In(_pointer), now = false;
                // (A quick pointer jumps: every letter it went across is touched.)
                for (int k = 1; k <= steps && !now; k++) now = In(_pointer + went * k / steps);
                if (!now) continue;
                h.Body.Knock(h.Body.At + new Vector2(0, h.Body.H * 0.32f), new Vector2(Math.Clamp(speed.X, -1100, 1100) * 0.030f, Math.Clamp(speed.Y, -1100, 1100) * 0.012f));
                if (!was && !h.Under) Ring(i, Math.Clamp(0.20f + went.Length() * 0.02f, 0.2f, 0.55f), sound);
            }
        }
        (_pointer, _hasPointer) = (at, true);
    }

    /// <summary>A click on one of them: it jumps, and sounds louder. False if there's none there.</summary>
    public bool Strike(OverlookView view, Vector2 pointer, Action<string, float> sound)
    {
        if (!_down || _for == default) return false;
        var at = view.Under(pointer, Depth);
        for (int i = 0; i < Board1; i++)
        {
            var h = _all[i];
            var s = h.Body.Into(at);
            if (h.Falling || MathF.Abs(s.X) > h.Body.W / 2 || MathF.Abs(s.Y) > h.Body.H / 2) continue;
            h.Rang = 0;
            Ring(i, 0.8f, sound);
            h.Body.Knock(at, new Vector2(-s.X * 1.4f, -210));
            return true;
        }
        return false;
    }

    /// <summary>A gust from the side, as when we set off.</summary>
    public void Blow(float x) { if (_for != default) foreach (var h in _all) if (!h.Body.Held) h.Body.Knock(h.Body.At + new Vector2(0, h.Body.H * 0.3f), new Vector2(x * (0.6f + 0.6f * (float)_rng.NextDouble()), 0)); }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, Rectangle view, OverlookView v, float light)
    {
        if (v.Picture is not { } pic || _for == default || _art == null || _prints == null) return;
        if (!_down && _all.All(h => h.Body.At.Y <= h.Rest.Y - Far + 0.5f)) return;
        var to = v.To(Depth, view, out float fade);
        if (fade <= 0 || light <= 0) return;
        var tint = pic.Light == Daylight.Night ? new Color(226, 216, 226) : v.Tint;
        tint = new Color((int)(tint.R * light), (int)(tint.G * light), (int)(tint.B * light)) * fade;
        tint.A = (byte)(255 * fade);
        var cord = BoughMenu.Thin();
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: to);
        foreach (var h in _all) foreach (var c in new[] { h.Left, h.Right }) if (!c.Off) BoughMenu.Line(sb, cord, c.Upper, c.Lower, c.Length, tint);
        sb.End();
        for (int i = 0; i < _all.Length; i++)
        {
            var h = _all[i];
            var tex = h.Under ? _board!.Now : _prints[i].Now;
            var mid = h.Under ? new Vector2(tex.Width / 2f, BoughBoards.Sizes.Cap + h.Body.H / 2) : new Vector2(_art[i].Foot.X, _art[i].Foot.Y - h.Body.H / 2);
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(-mid.X, -mid.Y, 0) * Matrix.CreateRotationZ(h.Body.Turn) * Matrix.CreateTranslation(h.Body.At.X, h.Body.At.Y, 0) * to);
            sb.Draw(tex, Vector2.Zero, tint);
            if (h.Lit > 0)
            {
                // It shines for a moment while it sounds.
                var glow = new Color((int)(120 * h.Lit * light), (int)(92 * h.Lit * light), (int)(44 * h.Lit * light), 0) * fade;
                sb.Draw(tex, Vector2.Zero, glow);
            }
            sb.End();
        }
    }
}
