using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// What opens at a waystone: a painted map of the whole valley with every stone standing on it, and
/// under it the list of them, starred ones first. Choose one, on the map or in the list, to travel
/// there, rename it (R), star it (F) or take it back into the backpack (Delete).
/// </summary>
public sealed class WaystoneMenu
{
    public enum Result { Open, Close, Travel }

    const int W = 376, H = 252, RowH = 17, Rows = 6, ListTop = 118;
    const float OpenTime = 0.18f;

    GameState _s = null!;
    Waystone? _here;
    List<Waystone> _list = new();
    int _sel, _scroll;
    /// <summary>Where the list is drawn, gliding after _scroll.</summary>
    float _scrollF;
    bool _renaming, _confirm, _justOpened;
    string _text = "";
    float _t, _caret;

    ValleyMap? _map;
    Print? _sheet;
    /// <summary>How far along the sheet the frame is, in pixels, and where it's gliding to.</summary>
    float _pan, _panTo;
    /// <summary>The farmer's looking about for themselves: the map stays where they've pushed it until another stone is chosen.</summary>
    bool _loose, _dragging;
    int _dragX;
    Vector2? _farmer;
    Waystone? _under;

    /// <summary>The stone to travel to, once <see cref="Result.Travel"/> comes back.</summary>
    public Waystone? Chosen { get; private set; }

    /// <summary>For screenshots: open with this row chosen and, if asked, its name being typed.</summary>
    public void Pin(int row, string? typing = null)
    {
        _sel = Math.Clamp(row, 0, Math.Max(0, _list.Count - 1));
        if (typing != null)
        {
            _renaming = true;
            _text = typing;
        }
        _t = OpenTime;
    }

    Rectangle Box
    {
        get
        {
            var b = Ui.Center(W, H);
            float e = Ease(_t / OpenTime);
            b.Y += (int)MathF.Round((1 - e) * 14);
            return b;
        }
    }

    static float Ease(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return 1 - (1 - x) * (1 - x) * (1 - x);
    }

    Rectangle RowRect(int i) => new(Box.X + 8, Box.Y + ListTop + (int)MathF.Round((i - _scrollF) * RowH), Box.Width - 16, RowH - 1);
    Rectangle MapRect => new(Box.X + 14, Box.Y + 32, Box.Width - 28, ValleyMap.High);

    Rectangle StarCell(int i)
    {
        var r = RowRect(i);
        return new Rectangle(r.X + 2, r.Y, 14, r.Height);
    }

    /// <param name="farmer">Where the farmer is, in tiles, if that isn't at a stone.</param>
    public void Open(GameState s, Waystone? here, Point? farmer = null)
    {
        _s = s;
        _here = here;
        _farmer = here != null ? new Vector2(here.X, here.Y) : farmer?.ToVector2();
        // Painted anew every time: the valley grows, and people build.
        _map = new ValleyMap(s.Outdoors, s.Clock.Season);
        _sheet?.Dispose();
        _sheet = new Print(_map.Paint);
        Refresh();
        // Start on the first stone that isn't this one.
        _sel = Math.Max(0, _list.FindIndex(w => w != here));
        _scroll = 0;
        _scrollF = 0;
        Scroll();
        _renaming = _confirm = false;
        _t = 0;
        Chosen = null;
        _loose = _dragging = false;
        // It opens where the farmer is, and slides over to the stone that's chosen.
        _panTo = PanFor(_sel < _list.Count ? _list[_sel].X : s.Outdoors.Layout.CabinDoorX);
        _pan = _farmer is { } at ? PanFor(at.X) : _panTo;
    }

    float PanFor(float tx) => ClampPan((_map?.At(tx, 0).X ?? 0) - MapRect.Width / 2f);
    float ClampPan(float x) => Math.Clamp(x, 0, Math.Max(0, (_map?.Wide ?? 0) - MapRect.Width));

    /// <summary>Where a tile of the valley is on the screen just now.</summary>
    Vector2 OnMap(float tx, float ty)
    {
        var r = MapRect;
        var at = _map!.At(tx, ty);
        return new Vector2(r.X + MathF.Round(at.X - _pan), r.Y + at.Y);
    }

    /// <summary>The stone on the map under the mouse.</summary>
    Waystone? StoneAt(Point m)
    {
        if (_map == null || !MapRect.Contains(m)) return null;
        return _list.Select(w => (Stone: w, Far: Vector2.Distance(OnMap(w.X, w.Y) - new Vector2(0, 4), m.ToVector2())))
            .Where(x => x.Far < 9).OrderBy(x => x.Far).Select(x => x.Stone).FirstOrDefault();
    }

    void Refresh()
    {
        var keep = _list.Count > 0 && _sel < _list.Count ? _list[_sel] : null;
        _list = Waystones.Ordered(_s);
        if (keep != null && _list.IndexOf(keep) is >= 0 and var at) _sel = at;
        _sel = Math.Clamp(_sel, 0, Math.Max(0, _list.Count - 1));
        Scroll();
    }

    void Scroll()
    {
        if (_sel < _scroll) _scroll = _sel;
        if (_sel >= _scroll + Rows) _scroll = _sel - Rows + 1;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, _list.Count - Rows));
    }

    /// <param name="remove">Takes a stone back into the backpack; false if it couldn't.</param>
    /// <param name="say">A short note for the farmer, such as "You're already here."</param>
    public Result Update(float dt, Input input, Action<string, float> sound, Func<Waystone, bool> remove, Action<string> say)
    {
        _t = Math.Min(OpenTime, _t + dt);
        _caret += dt;
        Pointer = input.Mouse.ToVector2();
        if (_list.Count == 0) return input.Cancel || input.RightPressed || input.InteractPressed ? Result.Close : Result.Open;
        var cur = _list[_sel];

        if (_renaming)
        {
            // The R that opened the field may still arrive as typed text: skip that first frame.
            var typed = _justOpened ? Array.Empty<char>() : (IEnumerable<char>)input.Typed;
            _justOpened = false;
            foreach (char c in typed)
            {
                if (c == '\b')
                {
                    if (_text.Length > 0) _text = _text[..^1];
                }
                else if (c is '\r' or '\n') { }
                else if (_text.Length < Waystones.MaxName && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or '.' or '!' or '&'))
                    _text += c;
                _caret = 0;
            }
            if (input.Pressed(Keys.Enter))
            {
                cur.Name = Waystones.CleanName(_s, cur, _text);
                _renaming = false;
                sound("place", 0.6f);
                Refresh();
            }
            else if (input.Cancel)
            {
                _renaming = false;
                sound("menu", 0.5f);
            }
            return Result.Open;
        }

        if (_confirm)
        {
            if (input.Pressed(Keys.Enter) || input.Pressed(Keys.Y) || (input.LeftPressed && RowRect(_sel).Contains(input.Mouse)))
            {
                _confirm = false;
                bool here = cur == _here;
                if (remove(cur))
                {
                    sound("remove", 0.8f);
                    if (here) return Result.Close;
                    Refresh();
                    if (_list.Count == 0) return Result.Close;
                }
                else sound("fail", 0.5f);
            }
            else if (input.Cancel || input.Pressed(Keys.N) || input.RightPressed)
            {
                _confirm = false;
                sound("menu", 0.5f);
            }
            return Result.Open;
        }

        if (input.Cancel || input.RightPressed)
        {
            sound("menu", 0.5f);
            return Result.Close;
        }

        int before = _sel;
        if (input.MenuUp) _sel = (_sel + _list.Count - 1) % _list.Count;
        if (input.MenuDown) _sel = (_sel + 1) % _list.Count;
        // Left and right go from stone to stone along the valley.
        int step = (input.MenuRight ? 1 : 0) - (input.MenuLeft ? 1 : 0);
        if (step != 0)
        {
            var along = _list.OrderBy(w => w.X).ToList();
            int at = along.IndexOf(cur) + step;
            if (at >= 0 && at < along.Count) _sel = _list.IndexOf(along[at]);
        }
        var map = MapRect;
        bool onMap = map.Contains(input.Mouse);
        _under = onMap ? StoneAt(input.Mouse) : null;
        if (input.Wheel != 0 && onMap)
        {
            _loose = true;
            _panTo = ClampPan(_panTo - input.Wheel * 48);
        }
        else if (input.Wheel != 0)
        {
            _scroll = Math.Clamp(_scroll - input.Wheel, 0, Math.Max(0, _list.Count - Rows));
            _sel = Math.Clamp(_sel, _scroll, Math.Min(_list.Count - 1, _scroll + Rows - 1));
        }

        Scroller.Ease(ref _scrollF, _scroll, dt);
        bool travel = input.InteractPressed || input.Pressed(Keys.Space);
        for (int i = _scroll; i < Math.Min(_list.Count, _scroll + Rows); i++)
        {
            if (!RowRect(i).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _sel = i;
            if (input.LeftPressed)
            {
                if (StarCell(i).Contains(input.Mouse))
                {
                    _sel = i;
                    ToggleStar(sound);
                    return Result.Open;
                }
                if (_sel == i && before == i) travel = true;
                _sel = i;
            }
        }
        if (input.LeftPressed && onMap)
        {
            if (_under != null)
            {
                int i = _list.IndexOf(_under);
                if (i == before) travel = true;
                _sel = i;
            }
            else (_dragging, _dragX) = (true, input.Mouse.X);
        }
        if (!input.LeftDown) _dragging = false;
        if (_dragging && input.Mouse.X != _dragX)
        {
            // Pushed along by hand.
            _loose = true;
            _pan = _panTo = ClampPan(_pan - (input.Mouse.X - _dragX));
            _dragX = input.Mouse.X;
        }
        if (_sel != before)
        {
            _loose = false;
            Scroll();
            sound("select", 0.5f);
        }
        cur = _list[_sel];
        if (!_loose) _panTo = PanFor(cur.X);
        _pan += (_panTo - _pan) * Math.Min(1, dt * 7);

        if (input.Pressed(Keys.F)) ToggleStar(sound);
        else if (input.Pressed(Keys.R))
        {
            _renaming = true;
            _justOpened = true;
            _text = cur.Name;
            _caret = 0;
            sound("select", 0.6f);
        }
        else if (input.Pressed(Keys.Delete) || input.Pressed(Keys.Back))
        {
            _confirm = true;
            sound("select", 0.6f);
        }
        else if (travel)
        {
            if (cur == _here)
            {
                sound("fail", 0.5f);
                say("You're standing at this one.");
                return Result.Open;
            }
            Chosen = cur;
            return Result.Travel;
        }
        return Result.Open;
    }

    static readonly PadPage ListPad = new(LB: Keys.None, RB: Keys.None, X: Keys.R, Y: Keys.F, Back: Keys.Delete), NamePad = new() { OnlyTyping = true };
    public PadPage Pad => _renaming ? NamePad : ListPad;
    public bool Renaming => _renaming;

    void ToggleStar(Action<string, float> sound)
    {
        var w = _list[_sel];
        w.Starred = !w.Starred;
        sound(w.Starred ? "pickup" : "select", 0.6f);
        Refresh();
    }

    string Where(Waystone w)
    {
        if (w == _here) return "you're here";
        if (_here == null) return "";
        int d = w.X - _here.X;
        if (Math.Abs(d) < 3) return "close by";
        return $"{Math.Abs(d)} tiles {(d > 0 ? "east" : "west")}";
    }

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        float e = Ease(_t / OpenTime);
        Ui.Dim(sb, 0.45f * e);
        var box = Box;
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 3, "Waystones");
        string sub = _here != null ? $"The {_here.Name} stone hums under your hand." : "Where to?";
        f.DrawCentered(sb, sub, new Vector2(box.Center.X, box.Y + 19), Ui.Muted);
        DrawMap(sb, time, e);

        if (_list.Count == 0)
            f.DrawCentered(sb, "There are no waystones yet.", new Vector2(box.Center.X, box.Y + ListTop + 20), Gfx.TextMid);

        // The rows glide as the list scrolls, cut off cleanly at its edges.
        Scroller.BeginClip(sb, new Rectangle(box.X, box.Y + ListTop, box.Width, Rows * RowH));
        int from = Math.Max(0, (int)MathF.Floor(_scrollF));
        for (int i = from; i < Math.Min(_list.Count, from + Rows + 1); i++)
        {
            var w = _list[i];
            var r = RowRect(i);
            bool sel = i == _sel;
            if (sel) sb.Fill(r, _confirm ? Hex(0xF4C6A8) : Ui.Highlight);
            var text = sel ? Gfx.TextDark : Gfx.TextMid;

            // The star, and a small rune mark for the stone you're at.
            var star = new Vector2(r.X + 4, r.Y + 4);
            if (w.Starred) f.DrawOutlined(sb, "★", star, Hex(0xF5C842), Hex(0x2B1D14));
            else f.Draw(sb, "★", star, Ui.Muted * (sel ? 0.55f : 0.3f));

            var name = new Vector2(r.X + 18, r.Y + 4);
            if (sel && _renaming)
            {
                var field = new Rectangle(r.X + 15, r.Y + 1, 150, r.Height - 2);
                sb.Fill(field, Hex(0xFFF8E6));
                sb.Border(field, Gfx.ParchmentDark);
                f.Draw(sb, _text, name, Gfx.TextDark);
                if (_caret % 1f < 0.55f) sb.Fill(name.X + f.Measure(_text) + 1, name.Y - 1, 1, 9, Gfx.TextDark);
            }
            else if (sel && _confirm)
            {
                f.Draw(sb, $"Take the {w.Name} stone back?", name, Hex(0x7A2A22));
            }
            else f.Draw(sb, w.Name, name, text);

            if (!(sel && (_renaming || _confirm)))
            {
                string where = Where(w);
                var col = w == _here ? Hex(0x2F7F86) : Ui.Muted;
                f.Draw(sb, where, new Vector2(r.Right - 4 - f.Measure(where), r.Y + 4), col);
            }
            else if (_confirm)
                f.Draw(sb, "Enter: yes", new Vector2(r.Right - 4 - f.Measure("Enter: yes"), r.Y + 4), Hex(0x7A2A22));
        }

        Scroller.EndClip(sb);
        // A scroll bar when there are more stones than rows.
        Scroller.Bar(sb, new Rectangle(box.Right - 7, box.Y + ListTop, 3, Rows * RowH - 1), _scrollF, Rows, _list.Count);

        int hy = box.Bottom - 17;
        if (_renaming) Ui.Hints(sb, box.Right - 14, hy, ("Enter", "save"), ("Esc", "cancel"));
        else if (_confirm) Ui.Hints(sb, box.Right - 14, hy, ("Enter", "take it"), ("Esc", "keep it"));
        else Ui.Hints(sb, box.Right - 14, hy, ("◄►", "next stone"), ("E", "travel"), ("R", "rename"), ("F", "star"), ("Del", "remove"), ("Esc", "close"));
    }

    // ───────────────────────── The map ─────────────────────────

    static readonly Color MapInk = Hex(0x3A2418), MapPaper = Hex(0xF4E4BC);

    void DrawMap(SpriteBatch sb, float time, float open)
    {
        var f = Gfx.Font;
        var r = MapRect;
        // A frame of dark wood with a gold line in it.
        sb.Fill(new Rectangle(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8), Hex(0x2B1810));
        sb.Fill(new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), Hex(0x6E4526));
        sb.Fill(new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, 1), Hex(0xA06C3C));
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xD9A441));
        sb.Fill(r, Hex(0xEBD5A4));
        if (_map == null) return;
        Scroller.BeginClip(sb, r);
        if (_sheet?.Tex is { } sheet) sb.Draw(sheet, new Vector2(r.X - MathF.Round(_pan), r.Y), Color.White);
        else f.DrawCentered(sb, "Unrolling the map...", new Vector2(r.Center.X, r.Center.Y - 4), Ui.Muted);

        var sel = _sel < _list.Count ? _list[_sel] : null;
        // What's written on it: the villages, and whatever else the mouse is over.
        var taken = new List<Rectangle>();
        void Label(string text, Vector2 at, Color ink, Color edge, bool must)
        {
            int w = f.Measure(text);
            var box = new Rectangle((int)Math.Clamp(at.X - w / 2f, r.X + 3, Math.Max(r.X + 3, r.Right - 3 - w)), (int)Math.Max(r.Y + 2, at.Y), w, 9);
            if (!must && taken.Any(t => t.Intersects(box))) return;
            taken.Add(new Rectangle(box.X - 2, box.Y, box.Width + 4, box.Height));
            f.DrawOutlined(sb, text, new Vector2(box.X, box.Y), ink, edge);
        }
        if (sel != null && OnMap(sel.X, sel.Y) is var chosen)
        {
            // The leap from here to there: a string of lights over the hills.
            if (_farmer is { } from && sel != _here)
            {
                Vector2 a = OnMap(from.X, from.Y) - new Vector2(0, 8), b = chosen - new Vector2(0, 8);
                float far = Vector2.Distance(a, b);
                var mid = (a + b) / 2 - new Vector2(0, Math.Min(40, 14 + far * 0.16f));
                int n = Math.Clamp((int)(far / 5), 4, 120);
                for (int i = 0; i < n; i++)
                {
                    float k = (i + time * 1.6f % 1) / n;
                    var p = Vector2.Lerp(Vector2.Lerp(a, mid, k), Vector2.Lerp(mid, b, k), k);
                    p.Y = Math.Max(p.Y, r.Y + 3);
                    float near = 1 - Math.Abs((time * 0.5f % 1) - k) * 6;
                    sb.Fill(new Rectangle((int)p.X - 1, (int)p.Y - 1, 3, 3), MapInk * 0.7f);
                    sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Color.Lerp(Sprites.RuneMid, Sprites.RuneCore, Math.Clamp(near, 0, 1)));
                }
            }
            Label(sel.Name, chosen - new Vector2(0, 22), Hex(0xFFF6DC), Hex(0x1E4A50), must: true);
        }
        if (_under is { } over && over != sel) Label(over.Name, OnMap(over.X, over.Y) - new Vector2(0, 20), Hex(0xFFF6DC), MapInk, must: true);
        foreach (var spot in _map.Spots)
        {
            var p = OnMap(spot.X, spot.Y);
            if (p.X < r.X - 60 || p.X > r.Right + 60) continue;
            bool village = spot.Kind == BuildingKind.VillagerHouse;
            if (village && spot.Name == sel?.Name && Math.Abs(spot.X - sel.X) < 40) continue; // (the stone says it already)
            if (!village && Vector2.Distance(p + new Vector2(0, 3), Pointer) > 13) continue;
            Label(spot.Name, new Vector2(p.X, village ? p.Y + 9 : p.Y - 18), village ? MapInk : Hex(0x8A1E1E), MapPaper, must: !village);
        }
        foreach (var w in _list.OrderBy(w => w.Y).ThenBy(w => w == sel)) DrawStone(sb, OnMap(w.X, w.Y), w, w == sel, w == _under, time);
        if (_farmer is { } me)
        {
            // Here you are: a red pin.
            var p = OnMap(me.X, me.Y) + new Vector2(_here != null ? 6 : 0, -MathF.Abs(MathF.Sin(time * 3)) * 2);
            int x = (int)p.X, y = (int)p.Y;
            sb.Fill(new Rectangle(x - 2, y - 9, 5, 5), MapInk);
            sb.Fill(new Rectangle(x, y - 5, 1, 5), MapInk);
            sb.Fill(new Rectangle(x - 1, y - 8, 3, 3), Hex(0xE0402E));
            sb.Fill(new Rectangle(x - 1, y - 8, 1, 1), Hex(0xFFB09A));
        }
        // The sheet darkens a little to the edges of the frame, and shows where there's more of it.
        for (int i = 0; i < 5; i++)
        {
            var dim = Hex(0x5A3A1E) * (0.16f - i * 0.03f);
            sb.Fill(new Rectangle(r.X + i, r.Y, 1, r.Height), dim);
            sb.Fill(new Rectangle(r.Right - 1 - i, r.Y, 1, r.Height), dim);
        }
        int nudge = (int)(time * 2) % 2;
        if (_pan > 1) Arrow(sb, r.X + 4 - nudge, r.Center.Y, -1);
        if (_pan < _map.Wide - r.Width - 1) Arrow(sb, r.Right - 5 + nudge, r.Center.Y, 1);
        Scroller.EndClip(sb);
        _ = open;
    }

    static void Arrow(SpriteBatch sb, int x, int y, int way)
    {
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(x - way * i, y - i, 1, i * 2 + 1), i == 4 ? MapInk : Hex(0xD9502F));
    }

    /// <summary>A stone on the map, with its rune breathing; the chosen one stands in a light and has an arrow over it.</summary>
    static void DrawStone(SpriteBatch sb, Vector2 at, Waystone w, bool chosen, bool over, float time)
    {
        int x = (int)at.X, y = (int)at.Y;
        float glow = 0.5f + 0.5f * MathF.Sin(time * 2.4f + w.X);
        int big = chosen || over ? 1 : 0;
        sb.Draw(Gfx.Glow, new Rectangle(x - 10 - big * 4, y - 14 - big * 4, 21 + big * 8, 21 + big * 8), Sprites.RuneBright * (chosen ? 0.75f : 0.25f + 0.2f * glow));
        sb.Fill(new Rectangle(x - 2 - big, y - 8 - big * 2, 5 + big * 2, 9 + big * 2), Hex(0x241A20));
        sb.Fill(new Rectangle(x - 1 - big, y - 9 - big * 2, 3 + big * 2, 1), Hex(0x241A20));
        sb.Fill(new Rectangle(x - 1 - big, y - 8 - big * 2, 3 + big * 2, 8 + big * 2), Hex(0x7E8894));
        sb.Fill(new Rectangle(x - 1 - big, y - 8 - big * 2, 1, 8 + big * 2), Hex(0xB8C2CA));
        sb.Fill(new Rectangle(x + 1 + big, y - 7 - big * 2, 1, 7 + big * 2), Hex(0x545E6A));
        sb.Fill(new Rectangle(x, y - 6 - big, 1, 4 + big), Color.Lerp(Sprites.RuneMid, Sprites.RuneCore, chosen ? 1 : glow));
        if (big > 0) sb.Fill(new Rectangle(x - 1, y - 5, 3, 1), Sprites.RuneBright);
        if (w.Starred)
        {
            sb.Fill(new Rectangle(x + 2 + big, y - 11 - big, 3, 3), Hex(0x6A4A10));
            sb.Fill(new Rectangle(x + 3 + big, y - 12 - big, 1, 5), Hex(0x6A4A10));
            sb.Fill(new Rectangle(x + 1 + big, y - 10 - big, 5, 1), Hex(0x6A4A10));
            sb.Fill(new Rectangle(x + 3 + big, y - 11 - big, 1, 3), Hex(0xFFE070));
            sb.Fill(new Rectangle(x + 2 + big, y - 10 - big, 3, 1), Hex(0xFFE070));
        }
    }

    /// <summary>Where the mouse was last.</summary>
    Vector2 Pointer;
}
