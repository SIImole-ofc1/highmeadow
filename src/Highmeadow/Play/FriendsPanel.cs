using Highmeadow.Engine;
using Highmeadow.Net;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The friends window: friends down the left (starred ones first, then whoever is online), and on the
/// right the one picked: where they are, a star, joining their world, and a private talk that reaches
/// them wherever they are. A second tab holds friend requests, both ways. Opened from the title screen,
/// the pause menu or the O key.
/// </summary>
public sealed class FriendsPanel
{
    enum Tab { Friends, Requests }

    readonly HighmeadowGame _g;
    readonly AccountPanel _account;
    Tab _tab;
    int _sel, _scroll;
    string? _picked;
    string _typed = "";
    bool _typing, _adding, _justOpened;
    float _caret, _openT;
    string? _note;
    bool _noteBad;
    Task<AccountAnswer>? _pending;
    Action<AccountAnswer>? _then;
    string? _historyFor;

    /// <summary>Joining a friend's world: the scene leaves its own and goes to the join screen with this code.</summary>
    public Action<string>? JoinWorld;

    public bool IsOpen { get; private set; }

    public FriendsPanel(HighmeadowGame g)
    {
        _g = g;
        _account = new AccountPanel(g);
    }

    FriendsService F => _g.Friends;

    public void Open(string? talkTo = null)
    {
        IsOpen = true;
        _openT = 0;
        _justOpened = true;
        _note = null;
        _typing = _adding = false;
        _typed = "";
        _tab = Tab.Friends;
        F.Watching = true;
        if (talkTo != null) Pick(talkTo);
    }

    public void Close()
    {
        IsOpen = false;
        F.Watching = false;
        _g.Typing = false;
    }

    // ───────────────────────── The lists ─────────────────────────

    /// <summary>Starred first, then online, then by name.</summary>
    List<FriendInfo> Sorted => F.Friends.OrderByDescending(f => f.Star).ThenByDescending(f => f.Online).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>The Requests tab's rows: those who asked (true) and those asked (false).</summary>
    List<(string Name, bool Incoming)> Requests =>
        F.Incoming.Select(n => (n, true)).Concat(F.Outgoing.Select(n => (n, false))).ToList();

    int RowCount => _tab == Tab.Friends ? F.Friends.Count : Requests.Count;

    void Pick(string name)
    {
        _picked = name;
        F.MarkRead(name);
        if (_historyFor != name)
        {
            _historyFor = name;
            _ = F.LoadHistory(name);
        }
    }

    // ───────────────────────── Layout ─────────────────────────

    const int RowH = 17, VisRows = 8;
    static Rectangle Box => Ui.Center(424, 238);
    static Rectangle TabRect(int i) => new(Box.X + 12 + i * 70, Box.Y + 26, 68, 14);
    static Rectangle Row(int slot) => new(Box.X + 12, Box.Y + 44 + slot * RowH, 140, RowH - 1);
    static Rectangle AddButton => new(Box.X + 12, Box.Bottom - 34, 140, 16);
    static Rectangle Right => new(Box.X + 162, Box.Y + 26, Box.Width - 174, Box.Height - 54);
    static Rectangle Button(int i) => new(Right.X + i * 82, Right.Y + 24, 78, 15);
    static Rectangle TalkBox => new(Right.X, Right.Y + 44, Right.Width, Right.Height - 62);
    static Rectangle WriteField => new(Right.X, Box.Bottom - 34, Right.Width, 16);
    static Rectangle SignInButton => new(Box.Center.X - 50, Box.Y + 116, 100, 16);

    // ───────────────────────── Every frame ─────────────────────────

    void Ask(Task<AccountAnswer> task, Action<AccountAnswer> then)
    {
        _pending = task;
        _then = then;
    }

    void Say(string text, bool bad = false)
    {
        _note = text;
        _noteBad = bad;
    }

    /// <summary>Returns false once closed.</summary>
    public bool Update(float dt)
    {
        if (!IsOpen) return false;
        var input = _g.Input;
        _openT = Math.Min(1, _openT + dt * 6);
        _caret += dt;
        if (_account.IsOpen)
        {
            _account.Update(dt);
            return true;
        }
        if (_pending is { IsCompleted: true } done)
        {
            var a = done.IsCompletedSuccessfully ? done.Result : new AccountAnswer(false, "Something went wrong.", new());
            _pending = null;
            _then?.Invoke(a);
            _then = null;
        }
        var typed = _justOpened ? Array.Empty<char>() : (IEnumerable<char>)input.Typed;
        _justOpened = false;
        _g.Typing = _typing || _adding;

        if (!_g.Settings.SignedIn)
        {
            if (input.Cancel || input.RightPressed) { _g.Audio.Play("menu"); Close(); return false; }
            if (input.Confirm || (input.LeftPressed && SignInButton.Contains(input.Mouse)))
            {
                _g.Audio.Play("menu");
                _account.Open("Sign in to have friends.");
            }
            return true;
        }

        if (_typing || _adding)
        {
            foreach (char c in typed)
            {
                _caret = 0;
                if (c == '\b') { if (_typed.Length > 0) _typed = _typed[..^1]; continue; }
                if (char.IsControl(c) || !Gfx.Font.Has(c) || _typed.Length >= (_adding ? 16 : 120)) continue;
                _typed += c;
            }
            if (input.Cancel)
            {
                _typing = _adding = false;
                _typed = "";
                _g.Audio.Play("menu", 0.6f);
                return true;
            }
            if (input.Pressed(Keys.Enter))
            {
                if (_adding) AddFriend();
                else SendMessage();
                return true;
            }
            if (input.LeftPressed && !WriteField.Contains(input.Mouse) && !AddButton.Contains(input.Mouse))
            {
                _typing = _adding = false;
                _typed = "";
            }
            else return true;
        }

        if (input.Cancel || (input.RightPressed && !Box.Contains(input.Mouse)))
        {
            _g.Audio.Play("menu");
            Close();
            return false;
        }
        if (input.Pressed(Keys.Tab) || input.Pressed(Keys.Q) || input.Pressed(Keys.R)) SetTab(_tab == Tab.Friends ? Tab.Requests : Tab.Friends);
        for (int i = 0; i < 2; i++)
            if (input.LeftPressed && TabRect(i).Contains(input.Mouse)) SetTab((Tab)i);

        int n = RowCount;
        if (n > 0)
        {
            if (input.Pressed(Keys.Up) || input.Pressed(Keys.W)) { _sel = (_sel + n - 1) % n; _g.Audio.Play("select", 0.4f); }
            // (Not S: that gives a star.)
            if (input.Pressed(Keys.Down)) { _sel = (_sel + 1) % n; _g.Audio.Play("select", 0.4f); }
            _sel = Math.Clamp(_sel, 0, n - 1);
            if (input.Wheel != 0 && Box.Contains(input.Mouse)) _scroll -= input.Wheel;
            if (_sel < _scroll) _scroll = _sel;
            if (_sel >= _scroll + VisRows) _scroll = _sel - VisRows + 1;
            _scroll = Math.Clamp(_scroll, 0, Math.Max(0, n - VisRows));
            for (int v = 0; v < VisRows && _scroll + v < n; v++)
                if (input.LeftPressed && Row(v).Contains(input.Mouse))
                {
                    _sel = _scroll + v;
                    _g.Audio.Play("select", 0.5f);
                }
        }
        if (_tab == Tab.Friends && n > 0)
        {
            var f = Sorted[_sel];
            if (_picked != f.Name) Pick(f.Name);
            else F.MarkRead(f.Name);
            if (input.LeftPressed && Button(0).Contains(input.Mouse)) Star(f);
            if (input.LeftPressed && Button(1).Contains(input.Mouse)) Join(f);
            if (input.LeftPressed && Button(2).Contains(input.Mouse)) Remove(f);
            if (input.LeftPressed && WriteField.Contains(input.Mouse) || input.Pressed(Keys.Enter))
            {
                _typing = true;
                _typed = "";
                _caret = 0;
            }
            if (input.Pressed(Keys.S)) Star(f);
            if (input.Pressed(Keys.J)) Join(f);
            if (input.Pressed(Keys.Delete)) Remove(f);
        }
        else if (_tab == Tab.Requests && n > 0)
        {
            var (name, incoming) = Requests[_sel];
            if (incoming && (input.Pressed(Keys.Enter) || (input.LeftPressed && Button(0).Contains(input.Mouse))))
                Ask(F.Accept(name), a =>
                {
                    if (!a.Ok) { Say(a.Error!, true); return; }
                    Say($"{name} is your friend now!");
                    _g.Audio.Play("coin", 0.6f);
                });
            if (input.LeftPressed && Button(incoming ? 1 : 0).Contains(input.Mouse) || input.Pressed(Keys.Delete))
                Ask(F.Decline(name), _ => Say(incoming ? $"Said no to {name}." : $"Took back the request to {name}."));
        }
        if (input.LeftPressed && AddButton.Contains(input.Mouse) || input.Pressed(Keys.A))
        {
            _adding = true;
            _typed = "";
            _caret = 0;
            _note = null;
            _g.Audio.Play("menu", 0.6f);
        }
        return true;
    }

    void SetTab(Tab t)
    {
        if (t == _tab) return;
        _tab = t;
        _sel = _scroll = 0;
        _g.Audio.Play("select", 0.5f);
    }

    void AddFriend()
    {
        var name = _typed.Trim();
        _adding = false;
        _typed = "";
        if (name.Length == 0) return;
        Ask(F.Add(name), a =>
        {
            if (!a.Ok) { Say(a.Error!, true); _g.Audio.Play("fail", 0.5f); return; }
            var who = a.Text("name") ?? name;
            Say(a.Flag("friends") ? $"{who} is your friend now!" : $"Asked {who}. They'll see it next time they look.");
            _g.Audio.Play("coin", 0.5f);
        });
    }

    void SendMessage()
    {
        var text = _typed.Trim();
        _typed = "";
        if (text.Length == 0 || _picked == null) { _typing = false; return; }
        var to = _picked;
        Ask(F.Send(to, text), a =>
        {
            if (!a.Ok) { Say(a.Error!, true); _g.Audio.Play("fail", 0.5f); }
            else _g.Audio.Play("select", 0.5f);
        });
    }

    void Star(FriendInfo f)
    {
        _ = F.Star(f.Name, !f.Star);
        _g.Audio.Play(f.Star ? "select" : "coin", 0.5f);
        Say(f.Star ? $"{f.Name} isn't starred any more." : $"{f.Name} is a star friend: always at the top.");
    }

    void Join(FriendInfo f)
    {
        if (!f.Online || f.Code.Length == 0)
        {
            Say(f.Online ? $"{f.Name}'s world isn't open to friends right now." : $"{f.Name} isn't playing right now.", true);
            _g.Audio.Play("fail", 0.5f);
            return;
        }
        if (JoinWorld == null) return;
        _g.Audio.Play("menu");
        Close();
        JoinWorld(f.Code);
    }

    static readonly PadPage ListPad = new(X: Keys.A, Y: Keys.S, RT: Keys.J, Back: Keys.Delete), WritePad = new() { OnlyTyping = true, BoardLift = 48 };
    public PadPage Pad => _account.IsOpen ? PadPage.Menu : _typing || _adding ? WritePad : ListPad;

    void Remove(FriendInfo f)
    {
        // Twice to be sure: the first press only asks.
        string sure = Pads.InUse ? $"Press {PadMap.Said(Pb.Back)} again to stop being friends with {f.Name}." : $"Click Remove again to stop being friends with {f.Name}.";
        if (_note != sure)
        {
            Say(sure, true);
            return;
        }
        Ask(F.Remove(f.Name), _ => Say($"You and {f.Name} aren't friends any more."));
        _sel = 0;
    }

    // ───────────────────────── Drawing ─────────────────────────

    readonly NoticeBoard _board = new("Friends");
    public static void GetReady() => NoticeBoard.GetReady("Friends", Box);

    public void Draw(SpriteBatch sb, float time)
    {
        if (!IsOpen) return;
        _board.Hang(sb, Box, () => DrawPage(sb, time));
        if (!_g.Settings.SignedIn) _account.Draw(sb, time);
    }

    void DrawPage(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var box = Box;

        if (!_g.Settings.SignedIn)
        {
            f.DrawCentered(sb, "Sign in to have friends: they see when you're playing,", new Vector2(box.Center.X, box.Y + 80), Gfx.TextMid);
            f.DrawCentered(sb, "write to you, and join your world.", new Vector2(box.Center.X, box.Y + 92), Gfx.TextMid);
            DrawButton(sb, SignInButton, "Sign in", true);
            Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Enter", "sign in"), ("Esc", "close"));
            return;
        }

        // The tabs.
        int asked = F.Incoming.Count;
        string[] tabs = { $"Friends ({F.Friends.Count})", asked > 0 ? $"Requests ({asked})" : "Requests" };
        for (int i = 0; i < 2; i++)
        {
            var r = TabRect(i);
            bool on = (int)_tab == i;
            sb.Fill(r, on ? Hex(0xD9A441) : Hex(0xD8C39A));
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, 1), on ? Hex(0xF6D47A) : Hex(0xE8D8B4));
            sb.Border(r, on ? Hex(0xA8723F) : Hex(0xB89C70));
            f.DrawCentered(sb, tabs[i], new Vector2(r.Center.X, r.Y + 3), on ? Gfx.TextDark : Gfx.TextMid);
            if (i == 1 && asked > 0) sb.Fill(new Rectangle(r.Right - 5, r.Y + 2, 3, 3), Hex(0xD9502F));
        }

        // The list.
        int n = RowCount;
        if (!F.Ready && n == 0) f.DrawCentered(sb, "Asking" + new string('.', (int)(time * 3) % 4), new Vector2(Row(0).Center.X, Row(1).Y), Ui.Muted);
        else if (n == 0)
        {
            string empty = _tab == Tab.Friends ? "No friends yet. Add one below!" : "No requests.";
            foreach (var (line, i) in f.Wrap(empty, 130).Select((l, i) => (l, i)))
                f.DrawCentered(sb, line, new Vector2(Row(0).Center.X, Row(1).Y + i * 10), Ui.Muted);
        }
        var sorted = Sorted;
        var requests = Requests;
        for (int v = 0; v < VisRows && _scroll + v < n; v++)
        {
            int i = _scroll + v;
            var r = Row(v);
            bool sel = i == _sel;
            if (sel) sb.Fill(r, Ui.Highlight);
            else if (v % 2 == 1) sb.Fill(r, Hex(0xE2CDA0) * 0.35f);
            if (_tab == Tab.Friends)
            {
                var fr = sorted[i];
                sb.Fill(new Rectangle(r.X + 4, r.Y + 6, 4, 4), fr.Online ? Hex(0x4FA33A) : Hex(0xB8A88C));
                int x = r.X + 12;
                if (fr.Star) { DrawStar(sb, x, r.Y + 3, Hex(0xE8B23A)); x += 10; }
                f.Draw(sb, fr.Name, new Vector2(x, r.Y + 4), fr.Online ? Gfx.TextDark : Gfx.TextMid);
                int unread = F.Unread(fr.Name);
                if (unread > 0)
                {
                    var dot = new Rectangle(r.Right - 16, r.Y + 3, 13, 10);
                    sb.Fill(dot, Hex(0xD9502F));
                    f.DrawCentered(sb, Math.Min(unread, 9).ToString(), new Vector2(dot.Center.X, dot.Y + 1), Color.White);
                }
            }
            else
            {
                var (name, incoming) = requests[i];
                f.Draw(sb, incoming ? "► " + name : name, new Vector2(r.X + 5, r.Y + 4), incoming ? Gfx.TextDark : Ui.Muted);
                if (!incoming) f.Draw(sb, "asked", new Vector2(r.Right - 30, r.Y + 4), Ui.Muted);
            }
        }
        // Add a friend: a button, or the name being typed.
        if (_adding)
        {
            DrawField(sb, AddButton, _typed, "Their account name");
        }
        else DrawButton(sb, AddButton, "+ Add a friend", false);

        // The right side.
        var right = Right;
        sb.Fill(new Rectangle(right.X - 6, right.Y, 1, box.Bottom - 18 - right.Y), Hex(0xC9AE7C));
        if (_tab == Tab.Friends && n > 0)
        {
            var fr = sorted[Math.Clamp(_sel, 0, n - 1)];
            int x = right.X;
            if (fr.Star) { DrawStar(sb, x, right.Y + 1, Hex(0xE8B23A)); x += 11; }
            f.Draw(sb, fr.Name, new Vector2(x, right.Y + 2), Gfx.TextDark);
            string where = !fr.Online ? "Not playing" : fr.World.Length == 0 ? "Online" : $"In {fr.World}";
            f.Draw(sb, where, new Vector2(right.X + 4 + f.Measure(fr.Name) + (fr.Star ? 11 : 0) + 6, right.Y + 2), fr.Online ? Hex(0x3F8236) : Ui.Muted);
            DrawButton(sb, Button(0), fr.Star ? "Unstar" : "Star", false);
            DrawButton(sb, Button(1), "Join world", false, fr.Online && fr.Code.Length > 0 && JoinWorld != null);
            DrawButton(sb, Button(2), "Remove", false);
            DrawTalk(sb, fr.Name);
            if (_typing) DrawField(sb, WriteField, _typed, "");
            else DrawField(sb, WriteField, "", $"Write to {fr.Name}... (Enter)");
        }
        else if (_tab == Tab.Requests && n > 0)
        {
            var (name, incoming) = requests[Math.Clamp(_sel, 0, n - 1)];
            f.Draw(sb, incoming ? $"{name} wants to be friends." : $"Waiting for {name} to answer.", new Vector2(right.X, right.Y + 2), Gfx.TextDark);
            if (incoming)
            {
                DrawButton(sb, Button(0), "Accept", true);
                DrawButton(sb, Button(1), "Say no", false);
            }
            else DrawButton(sb, Button(0), "Take back", false);
        }
        else
        {
            var tip = _tab == Tab.Friends
                ? "Friends see when you're playing and in which world, can write to you wherever you are, and can join your world when it's open."
                : "When someone asks to be your friend, it shows here.";
            int y = right.Y + 20;
            foreach (var line in f.Wrap(tip, right.Width - 10))
            {
                f.DrawCentered(sb, line, new Vector2(right.Center.X, y), Ui.Muted);
                y += 11;
            }
        }

        string? note = _pending != null ? "Asking the meadow post" + new string('.', (int)(time * 3) % 4) : _note ?? F.Problem;
        if (note != null)
        {
            var told = f.Wrap(note, box.Width - 30);
            for (int i = 0; i < told.Count; i++)
                f.DrawCentered(sb, told[i], new Vector2(box.Center.X, box.Bottom - 16 - (told.Count - 1 - i) * 10), _noteBad || (_note == null && F.Problem != null) ? Hex(0xB0402A) : Hex(0x2E6B2A));
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, _typing || _adding
            ? new[] { ("Enter", "send"), ("Esc", "stop") }
            : new[] { ("Q R", "requests"), ("A", "add"), ("S", "star"), ("J", "join"), ("Del", "remove"), ("Esc", "close") });
    }

    void DrawTalk(SpriteBatch sb, string with)
    {
        var f = Gfx.Font;
        var r = TalkBox;
        sb.Fill(r, Hex(0xFFF6DC) * 0.6f);
        sb.Border(r, Hex(0xC9AE7C));
        var me = _g.Settings.AccountName;
        var lines = new List<(string Text, bool Mine, bool First)>();
        foreach (var m in F.Talk(with))
        {
            bool mine = string.Equals(m.From, me, StringComparison.OrdinalIgnoreCase);
            var wrapped = f.Wrap($"{(mine ? "You" : m.From)}: {m.Text}", r.Width - 10);
            for (int i = 0; i < wrapped.Count; i++) lines.Add((wrapped[i], mine, i == 0));
        }
        int fit = (r.Height - 6) / 10;
        if (lines.Count == 0)
        {
            f.DrawCentered(sb, "No messages yet. Say hello!", new Vector2(r.Center.X, r.Center.Y - 4), Ui.Muted);
            return;
        }
        int y = r.Y + 4;
        foreach (var (text, mine, _) in lines.Skip(Math.Max(0, lines.Count - fit)))
        {
            f.Draw(sb, text, new Vector2(r.X + 5, y), mine ? Hex(0x2F5E8A) : Gfx.TextDark);
            y += 10;
        }
    }

    void DrawField(SpriteBatch sb, Rectangle r, string text, string hint)
    {
        var f = Gfx.Font;
        bool focused = (_typing && r == WriteField) || (_adding && r == AddButton);
        sb.Fill(r, focused ? Hex(0xFFF9EC) : Gfx.ParchmentDark);
        sb.Border(r, focused ? Hex(0xD9502F) : Hex(0x9C8466));
        if (text.Length == 0 && hint.Length > 0) f.Draw(sb, hint, new Vector2(r.X + 5, r.Y + 4), Ui.Muted);
        string shown = text;
        while (shown.Length > 0 && f.Measure(shown) > r.Width - 12) shown = shown[1..];
        f.Draw(sb, shown, new Vector2(r.X + 5, r.Y + 4), Gfx.TextDark);
        if (focused && _caret % 1f < 0.55f) sb.Fill(new Rectangle(r.X + 6 + f.Measure(shown), r.Y + 3, 1, 10), Gfx.TextDark);
    }

    void DrawButton(SpriteBatch sb, Rectangle r, string text, bool main, bool enabled = true)
    {
        bool hover = _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
        sb.Fill(r, !enabled ? Hex(0xE2D3B4) : hover || main ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
        sb.Border(r, !enabled ? Hex(0xC9AE7C) : hover ? Hex(0xD9502F) : Hex(0x7A5636));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 3), enabled ? Gfx.TextDark : Ui.Muted);
    }

    /// <summary>A little five-pointed star, 9 pixels across.</summary>
    static void DrawStar(SpriteBatch sb, int x, int y, Color c)
    {
        sb.Fill(new Rectangle(x + 4, y, 1, 2), c);
        sb.Fill(new Rectangle(x + 3, y + 2, 3, 1), c);
        sb.Fill(new Rectangle(x, y + 3, 9, 1), c);
        sb.Fill(new Rectangle(x + 1, y + 4, 7, 1), c);
        sb.Fill(new Rectangle(x + 2, y + 5, 5, 1), c);
        sb.Fill(new Rectangle(x + 2, y + 6, 2, 1), c);
        sb.Fill(new Rectangle(x + 5, y + 6, 2, 1), c);
        sb.Fill(new Rectangle(x + 1, y + 7, 2, 1), c);
        sb.Fill(new Rectangle(x + 6, y + 7, 2, 1), c);
    }
}
