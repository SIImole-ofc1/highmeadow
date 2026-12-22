using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The pause menu: a signpost that's driven into a little hill in front of us. The blow sets everything on it going: its
/// arrow boards whirl round the post and nod on their nails until they've come to rest, the lantern and what hangs beside
/// it swing, earth and grass fly. A small bird comes and sits on whatever is chosen, and the board dips under it. Going
/// back to the farm, the post is pulled out again and away. When one of its pages is opened we look up to where that
/// hangs (see <see cref="NoticeBoard"/>), and the sign sinks out of sight; coming back, we look down again.
/// </summary>
sealed class SignMenu
{
    /// <summary>One thing to choose: its name, what it does, its picture and paint, and a number to show on it (0 for none).</summary>
    public readonly record struct Entry(string Name, string Help, int What, int Count = 0);

    sealed class Arm
    {
        public Entry E;
        public bool Left;
        public int W;
        public Print Pic = null!;
        public float Y;                              // from the top of the sign
        public float Yaw, VYaw, Roll, VRoll, Out, VOut;
        public bool Still => Yaw == 0 && Roll == 0;
    }

    const float G = PackPhysics.G, Step = 1 / 240f, Down = 0.17f, Gone = 0.26f;
    /// <summary>How far the front of a board is before the middle of the post, how thick it is, and the height of its nails.</summary>
    const float Before = 12, Thick = 5, Nail = Signpost.Cap + 11;

    Arm[] _arms = Array.Empty<Arm>();
    string _title = "";
    int _sel, _season;
    bool _open, _leaving, _down, _sinking;
    float _low, _vLow;                       // how far below its place we see it, looking up or down
    readonly Layer _layer = new();
    float _t, _left, _y, _v, _tilt, _vTilt, _hill, _idle;
    readonly Random _rng = new();
    readonly Solid _solid = new();
    PackPhysics.Bob _lamp = new(new Vector2(92, 26), 17), _bunch = new(new Vector2(-92, 26), 21);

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

    static Print Post(int season) => Of("post" + season, () => Signpost.Post(season));
    static Print Hill(int season) => Of("hill" + season, () => Signpost.Hill(season));
    static Print Bunch(int season) => Of("bunch" + season, () => Signpost.Bunch(season));
    static Print Bird(int season) => Of("bird" + Math.Min(season, 2), () => Signpost.Bird(season));
    static Print Lamp() => Of("lamp", () => Rucksack.Lantern());
    static Print Head(string title, int season) => Of($"head{season}{title}", () => Signpost.Head(title, season));
    static Print Board(string name, int what, bool left, int season) => Of($"board{season}{(left ? 'l' : 'r')}{what}{name}", () => Signpost.Board(name, what, left, season));

    /// <summary>Has everything painted that will be wanted in this season, on other threads.</summary>
    public static void GetReady(int season, string title, params string[] names)
    {
        Post(season);
        Hill(season);
        Bunch(season);
        Bird(season);
        Lamp();
        Head(title, season);
        for (int i = 0; i < names.Length; i++) Board(names[i], i, i % 2 == 1, season);
    }

    // ───────────────────────── Coming and going ─────────────────────────

    /// <summary>Whether it's still on its way out, after it has been left.</summary>
    public bool Closing => _open && _leaving;
    /// <summary>Whether it's still sinking out of sight, under a page that has come.</summary>
    public bool Sinking => _open && _sinking;
    public int Selected => _sel;

    static float Under => HighmeadowGame.ViewH + 30;

    /// <summary>There: it's standing already, and we look down to it, as when one comes back from one of its pages.</summary>
    public void Open(string title, int selected, bool there, int season, params Entry[] entries)
    {
        bool same = _open && !_leaving && _arms.Length == entries.Length;
        _title = title;
        _season = season;
        _sel = selected;
        var old = _arms;
        _arms = new Arm[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            bool left = i % 2 == 1;
            _arms[i] = new Arm { E = entries[i], Left = left, W = Signpost.BoardW(entries[i].Name), Pic = Board(entries[i].Name, entries[i].What, left, season) };
            if (same) (_arms[i].Yaw, _arms[i].VYaw, _arms[i].Roll, _arms[i].VRoll, _arms[i].Out) = (old[i].Yaw, old[i].VYaw, old[i].Roll, old[i].VRoll, old[i].Out);
        }
        Lay();
        _sinking = false;
        if (same) return;
        _open = true;
        (_low, _vLow) = (there ? Under : 0, 0);
        _leaving = false;
        _t = _left = _tilt = _vTilt = 0;
        Dust.Clear();
        if (there)
        {
            // It has been standing there all the while; only the board one comes back from still nods.
            (_y, _v, _down, _hill) = (0, 0, true, 1);
            _t = 1;
            _arms[_sel].VRoll = (_arms[_sel].Left ? -1 : 1) * 2.4f;
            _arms[_sel].Out = 4;
            _bird = Perch(_arms[_sel]);
            _fly = 1;
            _here = true;
        }
        else
        {
            _down = _here = false;
            _hill = 0;
            float far = HighmeadowGame.ViewH + 16;
            _y = -far;
            _v = (far - 0.5f * G * Down * Down) / Down;
            foreach (var a in _arms)
            {
                a.Yaw = (_rng.Next(2) == 0 ? 1 : -1) * (1.5f + 2.2f * (float)_rng.NextDouble());
                a.VYaw = -a.Yaw * 3;
            }
        }
        foreach (var b in new[] { _lamp, _bunch }) b.Hang(Spot(b.Hook + new Vector2(0, _top)));
        _facing = _arms[_sel].Left;
    }

    /// <summary>Back to the farm: it's pulled out and up, and the bird is off.</summary>
    public void Leave()
    {
        if (!_open || _leaving) return;
        _leaving = true;
        _t = 0;
        _v = 0;
        foreach (var a in _arms) a.VYaw += ((float)_rng.NextDouble() - 0.5f) * 22;
        _from = _bird;
        _fly = 0;
    }

    /// <summary>It's gone at once.</summary>
    public void Shut() => _open = _leaving = _sinking = false;

    /// <summary>We look up, to a page: it sinks out of the picture.</summary>
    public void Sink()
    {
        if (!_open || _leaving) return;
        _sinking = true;
        _vLow = 240;
    }

    /// <summary>Goes on moving while it's on its way out.</summary>
    public void Settle(float dt)
    {
        if (!_leaving && !_sinking) _open = false;   // something else has taken its place
        if (!_open) return;
        Run(dt);
        if (_leaving ? _t >= Gone : _low >= Under) Shut();
    }

    // ───────────────────────── Where everything is ─────────────────────────

    int _cx, _top, _foot;

    /// <summary>The boards nearer together or further apart, as there's room for them.</summary>
    void Lay()
    {
        int vh = HighmeadowGame.ViewH, n = Math.Max(1, _arms.Length);
        _cx = HighmeadowGame.ViewW / 2;
        _foot = vh - Signpost.HillH + 14 + Signpost.HillTop + 12;
        int room = vh - 2 - Signpost.HeadH - 2 - Signpost.BoardH - 48;
        int step = Math.Clamp(room / Math.Max(1, n - 1), 14, 19), tall = Signpost.HeadH + 2 + (n - 1) * step + Signpost.BoardH;
        _top = Math.Clamp((vh - tall - 74) / 2, -2, 110);
        for (int i = 0; i < n && i < _arms.Length; i++) _arms[i].Y = Signpost.HeadH + 2 + i * step;
    }

    Rectangle Place(Arm a) => new(a.Left ? _cx + Signpost.Stub - a.W : _cx - Signpost.Stub, _top + (int)a.Y, a.W, Signpost.BoardH);

    /// <summary>Where a spot of the post (x from its middle, y in the view) is just now.</summary>
    Vector2 Spot(Vector2 p)
    {
        if (_tilt != 0)
        {
            float up = _foot - p.Y;
            p = new Vector2(p.X * MathF.Cos(_tilt) + up * MathF.Sin(_tilt), _foot - up * MathF.Cos(_tilt) + p.X * MathF.Sin(_tilt));
        }
        return new Vector2(_cx + p.X, p.Y + _y);
    }

    /// <summary>Where a spot of a board's picture is in space, as it's turned just now.</summary>
    Vector3 Spot(Arm a, float lx, float ly, float z = 0)
    {
        float u = (a.Left ? lx - (a.W - Signpost.Stub) : lx - Signpost.Stub) + (a.Left ? -a.Out : a.Out), v = ly - Nail;
        (u, v) = (u * MathF.Cos(a.Roll) - v * MathF.Sin(a.Roll), u * MathF.Sin(a.Roll) + v * MathF.Cos(a.Roll));
        float zz = z + Before;
        (u, zz) = (u * MathF.Cos(a.Yaw) + zz * MathF.Sin(a.Yaw), -u * MathF.Sin(a.Yaw) + zz * MathF.Cos(a.Yaw));
        var p = Spot(new Vector2(u, _top + a.Y - Signpost.Cap + Nail + v));
        return new Vector3(p, zz - Before);
    }

    // ───────────────────────── Choosing ─────────────────────────

    /// <summary>Returns the chosen entry, -2 for going back, or -1 while still choosing.</summary>
    public int Update(float dt, Input input, Action<string, float> sound)
    {
        Lay();
        Run(dt);
        if (_sang) { _sang = false; sound(_rng.Next(2) == 0 ? "bird_trill" : "bird_song", 0.14f); }
        if (_sat) { _sat = false; sound("signtick", 0.35f); }
        if (input.Cancel || input.RightPressed) return -2;
        int n = _arms.Length, was = _sel;
        if (input.MenuUp) _sel = (_sel + n - 1) % n;
        if (input.MenuDown) _sel = (_sel + 1) % n;
        // Across the post to the nearest board on the other side.
        if (input.MenuLeft && !_arms[_sel].Left) _sel = _sel + 1 < n ? _sel + 1 : _sel - 1;
        else if (input.MenuRight && _arms[_sel].Left) _sel = Math.Max(0, _sel - 1);
        for (int i = 0; i < n; i++)
        {
            if (!input.MouseInView || !Place(_arms[i]).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _sel = i;
            if (input.LeftPressed) { _sel = i; Chosen(sound); return i; }
            break;
        }
        if (_sel != was) { sound("signturn", 0.5f); Fly(); }
        if (input.Confirm || input.InteractPressed) { Chosen(sound); return _sel; }
        return -1;
    }

    void Chosen(Action<string, float> sound)
    {
        var a = _arms[_sel];
        a.VRoll += (a.Left ? -1 : 1) * 4;
        a.VOut += 60;
        sound("signpick", 0.6f);
    }

    // ───────────────────────── What moves it ─────────────────────────

    void Run(float dt)
    {
        _left = Math.Min(_left + dt, 12 * Step);
        while (_left >= Step)
        {
            _left -= Step;
            Move(Step);
        }
    }

    void Move(float h)
    {
        _t += h;
        if (_sinking) _low += (_vLow += 9000 * h) * h;
        else if (_low != 0 || _vLow != 0) PackPhysics.Spring(ref _low, ref _vLow, 0, 520, 45, 0.5f, h);
        _hill = _leaving ? Math.Max(0, _hill - h / 0.2f) : Math.Min(1, _hill + h / 0.12f);
        if (_leaving)
        {
            float k = Math.Clamp(_t / (Gone * 0.92f), 0, 1);
            _y = -(HighmeadowGame.ViewH + 20) * k * k;
        }
        else if (!_down)
        {
            _v += G * h;
            _y += _v * h;
            if (_y >= 0) Land();
        }
        else PackPhysics.Spring(ref _y, ref _v, 0, 2600, 52, 0.3f, h);
        PackPhysics.Spring(ref _tilt, ref _vTilt, 0, 900, 15, 0.0007f, h);
        for (int i = 0; i < _arms.Length; i++)
        {
            var a = _arms[i];
            if (_leaving) a.Yaw += a.VYaw * h;
            else
            {
                PackPhysics.Spring(ref a.Yaw, ref a.VYaw, 0, 175, 17, 0.012f, h);
                PackPhysics.Spring(ref a.Roll, ref a.VRoll, 0, 1000, 13, 0.0035f, h);
            }
            PackPhysics.Spring(ref a.Out, ref a.VOut, i == _sel && !_leaving && _down ? 5 : 0, 900, 38, 0.05f, h);
        }
        _lamp.Move(Spot(_lamp.Hook + new Vector2(0, _top)), h);
        _bunch.Move(Spot(_bunch.Hook + new Vector2(0, _top)), h);
        MoveBird(h);
        for (int i = Dust.Count - 1; i >= 0; i--)
        {
            var p = Dust[i];
            p.Age += h;
            if (p.Age >= p.Life) { Dust.RemoveAt(i); continue; }
            if (p.Soft) { p.Go *= 1 - 5 * h; p.Go.Y -= 24 * h; p.Size += 18 * h; }
            else p.Go.Y += 520 * h;
            p.At += p.Go * h;
            Dust[i] = p;
        }
    }

    /// <summary>The point goes into the earth, and everything on the post feels it.</summary>
    void Land()
    {
        _down = true;
        float hit = _v;
        _y = 0;
        _v = 330;
        _vTilt = (_rng.Next(2) == 0 ? 1 : -1) * 0.34f;
        foreach (var a in _arms)
        {
            a.VRoll += (a.Left ? -1 : 1) * hit * 0.0021f * (0.7f + 0.6f * (float)_rng.NextDouble());
            // And round it goes, to one side or the other.
            a.VYaw += (_rng.Next(2) == 0 ? 1 : -1) * (7 + 9 * (float)_rng.NextDouble());
        }
        for (int i = 0; i < 16; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, r = (float)_rng.NextDouble();
            Dust.Add(new Puff { At = new Vector2(_cx + side * (6 + 20 * r), _foot - 4), Go = new Vector2(side * (40 + 150 * r), -25 - 60 * (1 - r)), Life = 0.4f + 0.4f * r, Size = 7 + 9 * r, Soft = true, Tint = _season == 3 ? Hex(0xF2F6FF) : Hex(0xDCC49A) });
        }
        for (int i = 0; i < 34; i++)
        {
            float side = (float)_rng.NextDouble() * 2 - 1;
            uint tint = _season switch { 3 => _rng.Next(2) == 0 ? 0xFFFFFFu : 0xD2E0F4u, 2 => _rng.Next(2) == 0 ? 0xC8762Au : 0x6A4424u, _ => _rng.Next(3) switch { 0 => 0x6A4424u, 1 => 0x6EA03Au, _ => 0x3E6A24u } };
            Dust.Add(new Puff { At = new Vector2(_cx + side * 14, _foot - 6), Go = new Vector2(side * 170, -110 - 150 * (float)_rng.NextDouble()), Life = 0.5f + 0.4f * (float)_rng.NextDouble(), Size = 1 + _rng.Next(2), Tint = Hex(tint) });
        }
    }

    struct Puff
    {
        public Vector2 At, Go;
        public float Age, Life, Size;
        public bool Soft;
        public Color Tint;
    }

    readonly List<Puff> Dust = new();

    // ───────────────────────── The bird ─────────────────────────

    Vector2 _bird, _from;
    float _fly = 1, _flight = 0.2f, _hop, _vHop, _singing;
    bool _here, _facing, _sat, _sang;

    /// <summary>The place at the end of a board where it sits: between its feet.</summary>
    Vector2 Perch(Arm a)
    {
        var p = _solid.See(Spot(a, a.Left ? Signpost.Tip + 5 : a.W - Signpost.Tip - 5, Signpost.Cap + 1));
        return new Vector2(p.X, p.Y);
    }

    void Fly()
    {
        if (!_here) return;
        _from = _bird;
        _fly = 0;
        var to = Perch(_arms[_sel]);
        _flight = 0.12f + Vector2.Distance(_from, to) / 1500;
        _facing = MathF.Abs(to.X - _from.X) > 4 ? to.X < _from.X : _facing;
        _singing = 0;
    }

    void MoveBird(float h)
    {
        if (_leaving)
        {
            // Off, up and away to one side.
            _fly += h;
            _facing = _from.X < _cx;
            _bird = _from + new Vector2((_facing ? -1 : 1) * 900 * _fly, -500 * _fly - 900 * _fly * _fly);
            return;
        }
        if (!_here)
        {
            // It has watched from somewhere near, and comes when the shaking is over.
            if (_t < 0.36f) return;
            _here = true;
            _facing = !_arms[_sel].Left;
            _bird = _from = new Vector2(_cx + (_facing ? 1 : -1) * (HighmeadowGame.ViewW / 2 + 20), _top + 10);
            _fly = 0;
            _flight = 0.42f;
        }
        var perch = Perch(_arms[_sel]);
        if (_fly < 1)
        {
            _fly = Math.Min(1, _fly + h / _flight);
            float k = _fly * _fly * (3 - 2 * _fly);
            _bird = Vector2.Lerp(_from, perch, k) - new Vector2(0, 4 * k * (1 - k) * (8 + 0.07f * Vector2.Distance(_from, perch)));
            if (_fly < 1) return;
            // The board gives under it.
            var a = _arms[_sel];
            a.VRoll += (a.Left ? -1 : 1) * 1.5f;
            _facing = _arms[_sel].Left;
            _idle = 1.2f + 2 * (float)_rng.NextDouble();
            _sat = true;
            (_hop, _vHop) = (0, 0);
        }
        _bird = perch - new Vector2(0, _hop);
        if (_hop > 0 || _vHop > 0)
        {
            _vHop -= 700 * h;
            _hop = Math.Max(0, _hop + _vHop * h);
            if (_hop == 0) _vHop = 0;
        }
        _singing = Math.Max(0, _singing - h);
        if ((_idle -= h) > 0) return;
        _idle = 0.7f + 3 * (float)_rng.NextDouble();
        switch (_rng.Next(6))
        {
            case 0 or 1: _facing = !_facing; break;
            case 2 or 3: _vHop = 74; break;
            case 4: _vHop = 74; _facing = !_facing; break;
            default: _singing = 0.75f; _sang = true; break;
        }
    }

    // ───────────────────────── Drawing it ─────────────────────────

    public void Draw(SpriteBatch sb, float t, string? note = null)
    {
        if (!_open) return;
        float shown = _leaving ? _hill : Math.Min(1, _t / 0.12f);
        Ui.Shade(sb, 0.55f * shown);
        if (_low == 0) DrawAll(sb, t, note);
        else sb.Draw(_layer.Paint(sb, () => DrawAll(sb, t, note)), new Vector2(0, MathF.Floor(_low + 0.5f)), Color.White);
    }

    void DrawAll(SpriteBatch sb, float t, string? note)
    {
        Lay();
        _solid.Middle = new Vector2(_cx, HighmeadowGame.ViewH / 2f);
        // The boards that are behind the post just now.
        for (int i = _arms.Length - 1; i >= 0; i--) if (MathF.Cos(_arms[i].Yaw) < 0) DrawArm(sb, _arms[i], i == _sel);
        bool leans = _tilt != 0;
        int y = (int)MathF.Round(_y), rise = (int)MathF.Round((1 - _hill) * (1 - _hill) * (Signpost.HillH + 10));
        void Lean(bool on)
        {
            sb.End();
            if (on && leans) sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(-_cx, -_foot - y, 0) * Matrix.CreateRotationZ(_tilt) * Matrix.CreateTranslation(_cx, _foot + y, 0));
            else sb.Begin(samplerState: SamplerState.PointClamp);
        }
        if (leans) Lean(true);
        var post = Post(_season).Now;
        int from = _top + 40, tall = Math.Min(post.Height, _foot - from);
        sb.Draw(post, new Vector2(_cx - post.Width / 2, from + y), new Rectangle(0, 0, post.Width, tall), Color.White);
        if (leans) Lean(false);
        var hill = Hill(_season).Now;
        sb.Draw(hill, new Vector2(_cx - hill.Width / 2, HighmeadowGame.ViewH - Signpost.HillH + 14 + rise), Color.White);
        for (int i = _arms.Length - 1; i >= 0; i--) if (MathF.Cos(_arms[i].Yaw) >= 0) DrawArm(sb, _arms[i], i == _sel);
        if (leans) Lean(true);
        var head = Head(_title, _season).Now;
        sb.Draw(head, new Vector2(_cx - head.Width / 2 + 1, _top + y + 3), Color.Black * 0.28f);
        sb.Draw(head, new Vector2(_cx - head.Width / 2, _top + y), Color.White);
        if (leans) Lean(false);
        Swing(sb, _bunch, Bunch(_season).Now, new Vector2(13, 1));
        Swing(sb, _lamp, Lamp().Now, new Vector2(8, 1));
        // Its light, close about it.
        float flame = 0.86f + 0.07f * MathF.Sin(t * 9.1f) + 0.05f * MathF.Sin(t * 23.7f);
        var at = Spot(_lamp.Hook + new Vector2(0, _top)) + new Vector2(-MathF.Sin(_lamp.Angle), MathF.Cos(_lamp.Angle)) * 18;
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 17, (int)at.Y - 17, 34, 34), new Color(0.40f * flame, 0.27f * flame, 0.10f * flame, 0));
        foreach (var p in Dust)
        {
            float k = p.Age / p.Life, a = Math.Min(1, k * 8) * (1 - k) * (1 - k);
            if (p.Soft) sb.Draw(Gfx.Glow, new Rectangle((int)(p.At.X - p.Size), (int)(p.At.Y - p.Size / 2), (int)(p.Size * 2), (int)p.Size), p.Tint * (0.45f * a));
            else sb.Fill(new Rectangle((int)p.At.X, (int)p.At.Y, (int)p.Size, (int)p.Size), p.Tint * Math.Min(1, (1 - k) * 3));
        }
        DrawBird(sb, t);
        if (!_leaving) DrawNote(sb, note ?? _arms[_sel].E.Help, note != null, rise);
    }

    static void Swing(SpriteBatch sb, PackPhysics.Bob b, Texture2D tex, Vector2 hook, Vector2 at) =>
        sb.Draw(tex, at, null, Color.White, MathF.Abs(b.Angle) < 0.03f ? 0 : b.Angle, hook, 1, SpriteEffects.None, 0);

    void Swing(SpriteBatch sb, PackPhysics.Bob b, Texture2D tex, Vector2 hook)
    {
        var at = Spot(b.Hook + new Vector2(0, _top));
        Swing(sb, b, tex, hook, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)));
    }

    void DrawArm(SpriteBatch sb, Arm a, bool lit)
    {
        var tex = a.Pic.Now;
        if (a.Still && _tilt == 0)
        {
            int push = (int)MathF.Round(a.Out);
            var r = Place(a);
            var pos = new Vector2(r.X + (a.Left ? -push : push), r.Y - Signpost.Cap + MathF.Round(_y));
            var src = new Rectangle(0, lit ? Signpost.Row : 0, a.W, Signpost.Row);
            sb.Draw(tex, pos + new Vector2(lit ? 2 : 1, lit ? 4 : 3), src, Color.Black * 0.34f);
            sb.Draw(tex, pos, src, Color.White);
            if (a.E.Count > 0) DrawCount(sb, a, pos);
            return;
        }
        sb.End();
        const float third = 1 / 3f;
        float cos = MathF.Cos(a.Yaw), sin = MathF.Sin(a.Yaw);
        int row = lit ? 1 : 0, top = Signpost.Cap, foot = Signpost.Cap + Signpost.BoardH - 3, straight = a.W - Signpost.Tip;
        // Boards turned away from the lantern's side are darker.
        float light = 0.74f + 0.26f * MathF.Abs(cos) + 0.10f * sin * MathF.Sign(cos);
        Vector3 P(float x, float y, float z) => Spot(a, a.Left ? a.W - x : x, y, z);
        float U(float x) => (a.Left ? a.W - x : x) / a.W;
        // Its front or its back (0.2 px less, so a neighbouring picture never shows at the edge).
        float v0 = ((cos >= 0 ? row : 2) + 0.2f / Signpost.Row) * third, v1 = ((cos >= 0 ? row : 2) + 1 - 0.2f / Signpost.Row) * third, z = cos >= 0 ? 0 : -Thick;
        _solid.Face(P(0, 0, z), P(a.W, 0, z), P(a.W, Signpost.Row, z), P(0, Signpost.Row, z), light, 7, 1, U(0), v0, U(a.W), v1);
        // Its edges, cut from the wood of its back.
        float w0 = (2 + (Signpost.Cap + 6f) / Signpost.Row) * third, w1 = (2 + (Signpost.Cap + 9f) / Signpost.Row) * third;
        void Edge(float x0, float y0, float x1, float y1, float shade) =>
            _solid.Face(P(x0, y0, 0), P(x1, y1, 0), P(x1, y1, -Thick), P(x0, y0, -Thick), shade, 3, 1, U(Math.Max(20, x0)), w0, U(Math.Min(straight, Math.Max(24, x1))), w1);
        float mid = (top + foot) / 2f;
        Edge(2, top + 1, straight, top + 1, 1.05f);
        Edge(2, foot, straight, foot, 0.42f);
        Edge(straight, top + 1, a.W - 2, mid, 0.85f);
        Edge(straight, foot, a.W - 2, mid, 0.45f);
        Edge(2, top + 1, 2, foot, 0.6f);
        _solid.Draw(sb.GraphicsDevice, tex);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    /// <summary>A red enamel button with a number on it, at the board's point.</summary>
    static void DrawCount(SpriteBatch sb, Arm a, Vector2 at)
    {
        string text = a.E.Count > 99 ? "99" : a.E.Count.ToString();
        int w = Math.Max(11, Gfx.Font.Measure(text) + 6), x = (int)at.X + (a.Left ? 4 : a.W - 5) - w / 2, y = (int)at.Y + Signpost.Cap + 5;
        sb.Fill(new Rectangle(x + 1, y, w - 2, 12), Hex(0x1E0C0A));
        sb.Fill(new Rectangle(x, y + 1, w, 10), Hex(0x1E0C0A));
        sb.Fill(new Rectangle(x + 1, y + 1, w - 2, 10), Hex(0xB8342A));
        sb.Fill(new Rectangle(x + 2, y + 1, w - 4, 1), Hex(0xF08A72));
        sb.Fill(new Rectangle(x + 1, y + 10, w - 2, 1), Hex(0x7E1C18));
        Gfx.Font.Draw(sb, text, new Vector2(x + (w - Gfx.Font.Measure(text)) / 2f, y + 2), Hex(0xFFF6E2));
    }

    void DrawBird(SpriteBatch sb, float t)
    {
        if (!_here) return;
        bool flying = _fly < 1 || _leaving;
        int pose = flying ? (int)(t * 22) % 2 + 2 : _singing > 0 && (int)(t * 12) % 3 > 0 ? 1 : 0;
        var tex = Bird(_season).Now;
        var at = new Vector2(MathF.Round(_bird.X - Signpost.BirdW / 2f), MathF.Round(_bird.Y - (flying ? 10 : Signpost.BirdH - 1)));
        sb.Draw(tex, at, new Rectangle(pose * Signpost.BirdW, 0, Signpost.BirdW, Signpost.BirdH), Color.White, 0, Vector2.Zero, 1, _facing ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>What the chosen board leads to, on a strip of wood lying in the grass.</summary>
    static void DrawNote(SpriteBatch sb, string text, bool news, int down)
    {
        int w = Gfx.Font.Measure(text) + 22, x = (HighmeadowGame.ViewW - w) / 2, y = HighmeadowGame.ViewH - 20 + down;
        Ui.Plank(sb, new Rectangle(x, y, w, 15));
        Gfx.Font.Draw(sb, text, new Vector2(x + 11, y + 4), news ? Hex(0xFFDC7E) : Hex(0xFFF3D6));
    }
}
