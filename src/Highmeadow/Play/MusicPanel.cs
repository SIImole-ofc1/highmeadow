using Highmeadow.Audio.Music;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The song list: every song in the game, sorted by style on tabs. Pick one and it plays (down in
/// the ruins it waits until the farmer is out in the light again); pause it, go on to the next in the list, or put it on repeat.
/// When a picked song ends without repeat, the valley goes back to choosing music for the moment.
/// </summary>
public sealed class MusicPanel
{
    static readonly (string Name, Func<TrackSpec, bool> Has)[] Tabs =
    {
        ("All", _ => true),
        ("Calm", t => t.Style == Style.Calm),
        ("Dark", t => t.Style == Style.Dark && !t.Moods.HasFlag(Moods.Dungeon)),
        ("Orchestral", t => t.Style == Style.Orchestral && !t.Moods.HasFlag(Moods.Dungeon)),
        ("Acoustic", t => t.Style == Style.Acoustic && !t.Moods.HasFlag(Moods.Dungeon)),
        ("Lo-fi", t => t.Style == Style.Lofi && !t.Moods.HasFlag(Moods.Dungeon)),
        ("Chiptune", t => t.Style == Style.Chiptune && !t.Moods.HasFlag(Moods.Dungeon)),
        ("Ruins", t => t.Moods.HasFlag(Moods.Dungeon)),
    };

    static Rectangle Box => Ui.Center(448, 249);
    /// <summary>A tab, as wide as its name and an even share of the room left over.</summary>
    static Rectangle TabRect(int i)
    {
        const int Gap = 2;
        var f = Gfx.Font;
        int names = 0;
        foreach (var t in Tabs) names += f.Measure(t.Name) + 6;
        int extra = (Box.Width - 16 - names - Gap * (Tabs.Length - 1)) / Tabs.Length;
        int x = Box.X + 8;
        for (int k = 0; k < i; k++) x += f.Measure(Tabs[k].Name) + 6 + extra + Gap;
        return new(x, Box.Y + 22, f.Measure(Tabs[i].Name) + 6 + extra, 14);
    }
    const int RowH = 12, Visible = 13;
    static int ListTop => Box.Y + 40;
    static Rectangle RowRect(int slot) => new(Box.X + 8, ListTop + slot * RowH, Box.Width - 24, RowH - 1);
    static Rectangle ListArea => new(Box.X + 8, ListTop, Box.Width - 24, Visible * RowH);
    static Rectangle Track => new(Box.Right - 12, ListTop, 4, Visible * RowH - 1);
    static Rectangle Progress => new(Box.X + 40, Box.Y + 216, Box.Width - 80, 4);
    static Rectangle ButtonRect(int i) => new(Box.X + 12 + i * 68, Box.Y + 226, 64, 14);

    readonly HighmeadowGame _g;
    readonly Scroller _scroll = new();
    List<TrackSpec> _list = new();
    int _tab, _sel;
    float _openT;

    public static readonly PadPage Pad = new(RB: Keys.E, X: Keys.P, Y: Keys.N, Back: Keys.R);

    public bool IsOpen { get; private set; }

    public MusicPanel(HighmeadowGame g) => _g = g;

    /// <summary>Opens on All, with the song playing now picked.</summary>
    public void Open()
    {
        IsOpen = true;
        _openT = 0;
        SetTab(0);
        if (_g.Audio.NowPlaying is { } now)
        {
            _sel = Math.Max(0, _list.IndexOf(now));
            _scroll.First = _sel - Visible / 2;
            _scroll.Clamp(Visible, _list.Count);
            _scroll.Pos = _scroll.First;
        }
    }

    public void Close() => IsOpen = false;

    /// <summary>For the dev screenshots: shows the tab of that name.</summary>
    public void DevTab(string name)
    {
        int i = Array.FindIndex(Tabs, t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (i >= 0) SetTab(i);
    }

    void SetTab(int t)
    {
        _tab = ((t % Tabs.Length) + Tabs.Length) % Tabs.Length;
        _list = Library.Tracks.Where(Tabs[_tab].Has).ToList();
        _sel = 0;
        _scroll.Reset();
        if (_g.Audio.NowPlaying is { } now && _list.IndexOf(now) is >= 0 and var at)
        {
            _sel = at;
            _scroll.Show(at, Visible, _list.Count);
            _scroll.Pos = _scroll.First;
        }
    }

    void Sfx(string name, float v = 0.6f) => _g.Audio.Play(name, v);

    void Play(TrackSpec t)
    {
        var a = _g.Audio;
        if (a.NowPlaying == t && a.Wanted == null)
        {
            a.TogglePause();       // the song already playing: pick it again to pause or carry on
            return;
        }
        a.PlaySong(t);
        Sfx("select");
    }

    /// <summary>The next song in the list shown, after the one playing (or the one picked).</summary>
    void Next()
    {
        if (_list.Count == 0) return;
        var cur = _g.Audio.Wanted ?? _g.Audio.NowPlaying;
        int at = cur != null ? _list.IndexOf(cur) : -1;
        int next = at >= 0 ? (at + 1) % _list.Count : _sel;
        _sel = next;
        _scroll.Show(next, Visible, _list.Count);
        _g.Audio.PlaySong(_list[next]);
        Sfx("select");
    }

    void Pause()
    {
        if (_g.Audio.NowPlaying == null) return;
        _g.Audio.TogglePause();
        Sfx("select");
    }

    void ToggleRepeat()
    {
        _g.Settings.MusicRepeat = !_g.Settings.MusicRepeat;
        _g.Audio.Repeat = _g.Settings.MusicRepeat;
        _g.SaveSettings();
        Sfx("select");
    }

    (string Label, Action Do)[] Buttons() => new (string, Action)[]
    {
        (_g.Audio.Paused ? "Play" : "Pause", Pause),
        ("Next", Next),
        ("Repeat: " + (_g.Settings.MusicRepeat ? "On" : "Off"), ToggleRepeat),
    };

    /// <summary>Returns false once the window is closed.</summary>
    public bool Update(float dt)
    {
        if (!IsOpen) return false;
        var input = _g.Input;
        _openT = Math.Min(1, _openT + dt * 6);
        if (input.Cancel || input.RightPressed)
        {
            Sfx("menu");
            Close();
            return false;
        }
        if (input.MenuLeft || input.Pressed(Keys.Q) || input.Pressed(Keys.PageUp)) { SetTab(_tab - 1); Sfx("select", 0.5f); }
        if (input.MenuRight || input.Pressed(Keys.E) || input.Pressed(Keys.Tab) || input.Pressed(Keys.PageDown)) { SetTab(_tab + 1); Sfx("select", 0.5f); }
        for (int i = 0; i < Tabs.Length; i++)
            if (input.LeftPressed && input.MouseInView && TabRect(i).Contains(input.Mouse) && i != _tab) { SetTab(i); Sfx("select", 0.5f); }

        int n = _list.Count;
        if (n > 0)
        {
            if (input.MenuUp) { _sel = (_sel - 1 + n) % n; Sfx("select", 0.4f); _scroll.Show(_sel, Visible, n); }
            if (input.MenuDown) { _sel = (_sel + 1) % n; Sfx("select", 0.4f); _scroll.Show(_sel, Visible, n); }
            if (input.Pressed(Keys.Home)) { _sel = 0; _scroll.Show(_sel, Visible, n); }
            if (input.Pressed(Keys.End)) { _sel = n - 1; _scroll.Show(_sel, Visible, n); }
        }
        if (input.Wheel != 0 && input.MouseInView && ListArea.Contains(input.Mouse)) _scroll.First -= input.Wheel;
        _scroll.Update(dt, input, Track, Visible, n);

        if (!_scroll.Dragging && input.MouseInView)
            for (int i = 0; i < n; i++)
            {
                if (_scroll.Fade(i, Visible) < 0.6f) continue;
                var r = RowRect((int)MathF.Round(_scroll.Slot(i)));
                if (!r.Contains(input.Mouse)) continue;
                if (input.MouseIdle < 0.1f && _sel != i) _sel = i;
                if (input.LeftPressed) { _sel = i; Play(_list[i]); }
            }

        var buttons = Buttons();
        if (input.LeftPressed && input.MouseInView)
        {
            for (int i = 0; i < buttons.Length; i++)
                if (ButtonRect(i).Contains(input.Mouse)) buttons[i].Do();
            // Clicking along the bar is a no-op: songs are made whole, so they play from the start.
        }
        if (input.Pressed(Keys.Enter) && n > 0) Play(_list[_sel]);
        if (input.Pressed(Keys.Space) || input.Pressed(Keys.P)) Pause();
        if (input.Pressed(Keys.N)) Next();
        if (input.Pressed(Keys.R)) ToggleRepeat();
        return IsOpen;
    }

    static string Moodwords(Moods m)
    {
        if (m.HasFlag(Moods.Dungeon)) return "the ruins";
        var words = new List<string>();
        if (m.HasFlag(Moods.Morning)) words.Add("morning");
        if (m.HasFlag(Moods.Day)) words.Add("day");
        if (m.HasFlag(Moods.Evening)) words.Add("evening");
        if (m.HasFlag(Moods.Night)) words.Add("night");
        if (m.HasFlag(Moods.Rain)) words.Add("rain");
        if (m.HasFlag(Moods.Snow)) words.Add("snow");
        if (m.HasFlag(Moods.Spring)) words.Add("spring");
        if (m.HasFlag(Moods.Summer)) words.Add("summer");
        if (m.HasFlag(Moods.Fall)) words.Add("autumn");
        if (m.HasFlag(Moods.Winter)) words.Add("winter");
        if (m.HasFlag(Moods.Indoors)) words.Add("indoors");
        return words.Count == 0 ? "any time" : string.Join(", ", words.Take(3));
    }

    static string Clock(float s)
    {
        int t = (int)MathF.Max(0, s);
        return $"{t / 60}:{t % 60:00}";
    }

    /// <summary>Three little bars bouncing to the song playing (still when paused).</summary>
    static void Bars(SpriteBatch sb, int x, int y, float time, bool still, Color c)
    {
        for (int i = 0; i < 3; i++)
        {
            int h = still ? 2 : 2 + (int)MathF.Round(3.5f * (0.5f + 0.5f * MathF.Sin(time * (7 + i * 2.3f) + i * 1.7f)));
            sb.Fill(new Rectangle(x + i * 3, y + 8 - h, 2, h), c);
        }
    }

    static string Fit(string text, int width)
    {
        var f = Gfx.Font;
        if (f.Measure(text) <= width) return text;
        for (int cut = text.Length - 1; cut > 2; cut--)
            if (f.Measure(text[..cut] + "..") <= width) return text[..cut] + "..";
        return text;
    }

    readonly NoticeBoard _board = new("Songs");
    public static void GetReady() => NoticeBoard.GetReady("Songs", Box);

    /// <summary>Over: it comes over another page (the settings).</summary>
    public void Draw(SpriteBatch sb, float time, bool over = false)
    {
        if (IsOpen) _board.Hang(sb, Box, () => DrawPage(sb, time), over ? 0.4f : 0.55f, over);
    }

    void DrawPage(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var a = _g.Audio;
        var box = Box;

        // The tabs, each with how many songs it holds.
        for (int i = 0; i < Tabs.Length; i++)
        {
            var r = TabRect(i);
            bool on = i == _tab;
            bool hover = _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
            var face = on ? Hex(0xD9A441) : hover ? Ui.Highlight : Hex(0xD8C39A);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), face);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 1), face);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, 1), on ? Hex(0xF6D47A) : Hex(0xE8D8B4));
            sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), on ? Hex(0xA8723F) : Hex(0xB89C70));
            f.Draw(sb, Tabs[i].Name, new Vector2(r.Center.X - f.Measure(Tabs[i].Name) / 2, r.Y + 3), on ? Gfx.TextDark : Gfx.TextMid);
        }

        // The list, cut off cleanly at its top and bottom as it glides.
        var now = a.NowPlaying;
        var area = ListArea;
        Scroller.BeginClip(sb, new Rectangle(area.X, area.Y, area.Width, area.Height));
        for (int i = 0; i < _list.Count; i++)
        {
            float k = _scroll.Fade(i, Visible);
            if (k <= 0) continue;
            var t = _list[i];
            var r = RowRect(0);
            r.Y = area.Y + (int)MathF.Round(_scroll.Slot(i) * RowH);
            bool sel = i == _sel;
            bool playing = t == now;
            bool wanted = t == a.Wanted;
            if (i % 2 == 1) sb.Fill(r, Hex(0xE2CDA0) * 0.35f);
            if (playing) sb.Fill(r, Hex(0xF2D9A0));
            if (sel) sb.Fill(r, Ui.Highlight);
            if (sel) sb.Border(r, Hex(0xD9502F));
            var text = sel || playing ? Gfx.TextDark : Gfx.TextMid;
            if (playing) Bars(sb, r.X + 5, r.Y + 1, time, a.Paused, Hex(0xC0502A));
            else
            {
                string num = (i + 1).ToString();
                f.Draw(sb, num, new Vector2(r.X + 18 - f.Measure(num), r.Y + 2), Ui.Muted);
            }
            f.Draw(sb, Fit(t.Name, 168), new Vector2(r.X + 24, r.Y + 2), text);
            f.Draw(sb, t.StyleName, new Vector2(r.X + 198, r.Y + 2), t.Style == Style.Dark ? Hex(0x6A3A6E) : t.Style == Style.Calm ? Hex(0x2F5E7A) : Gfx.TextMid);
            bool waits = t == a.Waiting;
            string right = wanted ? "composing" + new string('.', (int)(time * 3) % 4) : waits ? "when you're out" : Moodwords(t.Moods);
            f.Draw(sb, Fit(right, r.Right - 4 - (r.X + 276)), new Vector2(r.X + 276, r.Y + 2), wanted || waits ? Hex(0x2E6B2A) : Ui.Muted);
        }
        Scroller.EndClip(sb);
        var track = Track;
        _scroll.DrawBar(sb, track, Visible, _list.Count);
        if (_list.Count == 0) f.DrawCentered(sb, "No songs here.", new Vector2(box.Center.X, area.Y + 30), Ui.Muted);

        // Now playing: its name, and how far into it.
        int y = box.Y + 199;
        Ui.Rule(sb, box.X + 8, y, box.Width - 16);
        string title = now != null ? "♪ " + now.Name + "  (" + now.StyleName + ")" : a.Wanted != null ? "♪ Composing " + a.Wanted.Name + "..." : "♪ Quiet for a moment";
        if (a.Paused) title += "  - paused";
        f.Draw(sb, Fit(title, box.Width - 30), new Vector2(box.X + 14, y + 4), Gfx.TextDark);
        var bar = Progress;
        float done = now != null && a.TrackLength > 0 ? Math.Clamp(a.TrackTime / a.TrackLength, 0, 1) : 0;
        sb.Fill(bar, Hex(0x8A6A48) * 0.35f);
        sb.Fill(new Rectangle(bar.X, bar.Y, (int)MathF.Round(bar.Width * done), bar.Height), Hex(0xC8903A));
        sb.Fill(new Rectangle(bar.X, bar.Y, (int)MathF.Round(bar.Width * done), 1), Hex(0xF0D08A));
        if (now != null)
        {
            var head = new Rectangle(bar.X + (int)MathF.Round(bar.Width * done) - 1, bar.Y - 1, 3, bar.Height + 2);
            sb.Fill(head, Hex(0x7A3A1A));
            f.Draw(sb, Clock(a.TrackTime), new Vector2(box.X + 14, bar.Y - 3), Gfx.TextMid);
            string len = Clock(a.TrackLength);
            f.Draw(sb, len, new Vector2(box.Right - 14 - f.Measure(len), bar.Y - 3), Gfx.TextMid);
        }

        var buttons = Buttons();
        for (int i = 0; i < buttons.Length; i++)
        {
            var r = ButtonRect(i);
            bool lit = (i == 2 && _g.Settings.MusicRepeat) || (i == 0 && a.Paused);
            bool hover = _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
            sb.Fill(r, hover ? Hex(0xFFE7A8) : lit ? Hex(0xE8C27A) : Gfx.ParchmentDark);
            sb.Border(r, hover || lit ? Hex(0xD9502F) : Hex(0x7A5636));
            f.DrawCentered(sb, buttons[i].Label, new Vector2(r.Center.X, r.Y + 3), Gfx.TextDark);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Enter", "play"), ("P", "pause"), ("N", "next"), ("R", "repeat"), ("Esc", "back"));
    }
}
