using Highmeadow.Engine;
using Highmeadow.Net;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The account window: sign in, make an account, change the password, sign out. The owner also enters
/// their owner code here once, and can give anyone a new password. An account is only needed to play
/// together: it keeps each farmer's name their own on the meadow post (the relay).
/// </summary>
public sealed class AccountPanel
{
    enum Page { SignIn, Create, Account, Password, Claim, Reset }

    sealed class Field
    {
        public string Label = "";
        public string Text = "";
        public bool Secret;
        public int Max = 32;
    }

    readonly HighmeadowGame _g;
    Page _page;
    readonly List<Field> _fields = new();
    readonly List<(string Label, Action Do)> _buttons = new();
    int _focus;
    float _caret, _openT;
    string? _note;
    bool _noteBad;
    Task<AccountAnswer>? _pending;
    Action<AccountAnswer>? _then;
    bool _justOpened;

    /// <summary>Called once signed in, when the window was opened to sign in for something (joining, hosting).</summary>
    public Action? SignedIn;

    public bool IsOpen { get; private set; }

    public AccountPanel(HighmeadowGame g) => _g = g;

    Settings S => _g.Settings;

    /// <summary>Opens on the sign-in page, or on the account page when already signed in.</summary>
    public void Open(string? why = null, Action? signedIn = null)
    {
        IsOpen = true;
        SignedIn = signedIn;
        _openT = 0;
        _justOpened = true;
        Show(S.SignedIn ? Page.Account : Page.SignIn);
        if (why != null) Say(why, false);
    }

    public void Close()
    {
        IsOpen = false;
        _g.Typing = false;
    }

    void Say(string text, bool bad)
    {
        _note = text;
        _noteBad = bad;
    }

    void Show(Page p)
    {
        _page = p;
        _fields.Clear();
        _buttons.Clear();
        _note = null;
        _focus = 0;
        switch (p)
        {
            case Page.SignIn:
                Add("Account name", max: 16, text: S.AccountName);
                Add("Password", secret: true);
                _buttons.Add(("Back", Close));
                _buttons.Add(("New account", () => Show(Page.Create)));
                _buttons.Add(("Sign in ►", SignIn));
                if (S.AccountName.Length > 0) _focus = 1;
                break;
            case Page.Create:
                Add("Account name (3 to 16 letters)", max: 16);
                Add("Password (at least 6)", secret: true);
                Add("Password again", secret: true);
                Add("Owner code (leave empty)", secret: true, max: 64);
                _buttons.Add(("Back", () => Show(Page.SignIn)));
                _buttons.Add(("Make it ►", Create));
                break;
            case Page.Account:
                _buttons.Add(("Change password", () => Show(Page.Password)));
                if (S.AccountOwner) _buttons.Add(("Reset a password", () => Show(Page.Reset)));
                else _buttons.Add(("Owner code", () => Show(Page.Claim)));
                _buttons.Add(("Sign out", SignOut));
                _buttons.Add(("Done", Close));
                _focus = _buttons.Count - 1;
                break;
            case Page.Password:
                Add("Old password", secret: true);
                Add("New password", secret: true);
                Add("New password again", secret: true);
                _buttons.Add(("Back", () => Show(Page.Account)));
                _buttons.Add(("Change ►", ChangePassword));
                break;
            case Page.Claim:
                Add("Owner code", secret: true, max: 64);
                _buttons.Add(("Back", () => Show(Page.Account)));
                _buttons.Add(("I'm the owner ►", Claim));
                break;
            case Page.Reset:
                Add("Their account name", max: 16);
                Add("Their new password", secret: true);
                _buttons.Add(("Back", () => Show(Page.Account)));
                _buttons.Add(("Set it ►", Reset));
                break;
        }
        _caret = 0;
    }

    void Add(string label, bool secret = false, int max = 32, string text = "") =>
        _fields.Add(new Field { Label = label, Secret = secret, Max = max, Text = text });

    string F(int i) => _fields[i].Text;

    // ───────────────────────── Asking the server ─────────────────────────

    void Ask(Task<AccountAnswer> task, Action<AccountAnswer> then)
    {
        _pending = task;
        _then = then;
        _note = null;
        _g.Audio.Play("menu", 0.6f);
    }

    void Fail(string why)
    {
        Say(why, true);
        _g.Audio.Play("fail", 0.5f);
    }

    void SignedInAs(AccountAnswer a)
    {
        S.AccountName = a.Text("name") ?? F(0).Trim();
        S.AccountToken = a.Text("token") ?? "";
        S.AccountOwner = a.Flag("owner");
        S.PlayerName = S.AccountName;
        S.Save();
        _g.Audio.Play("coin", 0.6f);
        if (SignedIn is { } next)
        {
            SignedIn = null;
            Close();
            next();
            return;
        }
        Show(Page.Account);
        Say(S.AccountOwner ? $"Welcome, {S.AccountName}. You're the owner." : $"Signed in as {S.AccountName}.", false);
    }

    void SignIn()
    {
        if (F(0).Trim().Length == 0 || F(1).Length == 0) { Fail("Type your account name and password."); return; }
        Ask(AccountClient.Login(F(0).Trim(), F(1)), a => { if (a.Ok) SignedInAs(a); else Fail(a.Error!); });
    }

    void Create()
    {
        if (F(1) != F(2)) { Fail("The two passwords aren't the same."); _focus = 2; return; }
        Ask(AccountClient.Create(F(0).Trim(), F(1), F(3).Trim()), a => { if (a.Ok) SignedInAs(a); else Fail(a.Error!); });
    }

    void ChangePassword()
    {
        if (F(1) != F(2)) { Fail("The two new passwords aren't the same."); _focus = 2; return; }
        Ask(AccountClient.ChangePassword(S.AccountToken, F(0), F(1)), a =>
        {
            if (!a.Ok) { Fail(a.Error!); return; }
            S.AccountToken = a.Text("token") ?? S.AccountToken;
            S.Save();
            Show(Page.Account);
            Say("Your password is changed. Other computers are signed out.", false);
            _g.Audio.Play("coin", 0.6f);
        });
    }

    void Claim() => Ask(AccountClient.Claim(S.AccountToken, F(0)), a =>
    {
        if (!a.Ok) { Fail(a.Error!); return; }
        S.AccountOwner = true;
        S.Save();
        Show(Page.Account);
        Say("You're the owner now. Press / in any world for the cheat window.", false);
        _g.Audio.Play("levelup", 0.6f);
    });

    void Reset() => Ask(AccountClient.Reset(S.AccountToken, F(0).Trim(), F(1)), a =>
    {
        if (!a.Ok) { Fail(a.Error!); return; }
        var who = F(0).Trim();
        Show(Page.Account);
        Say($"{who} has a new password. Tell them, and they can change it.", false);
        _g.Audio.Play("coin", 0.6f);
    });

    void SignOut()
    {
        var token = S.AccountToken;
        if (token.Length > 0) _ = AccountClient.Logout(token);
        S.SignOut();
        S.Save();
        Show(Page.SignIn);
        Say("Signed out.", false);
    }

    // ───────────────────────── Every frame ─────────────────────────

    int Count => _fields.Count + _buttons.Count;

    static Rectangle Box(int fields) => Ui.Center(300, Math.Max(150, 98 + fields * 28));

    Rectangle FieldRect(int i)
    {
        var b = Box(_fields.Count);
        return new Rectangle(b.X + 30, b.Y + 44 + i * 28, b.Width - 60, 15);
    }

    Rectangle ButtonRect(int i)
    {
        var b = Box(_fields.Count);
        if (_page == Page.Account)
            return new Rectangle(b.Center.X - 70, b.Y + 68 + i * 19, 140, 16);
        int n = _buttons.Count, w = n > 2 ? 82 : 100, gap = 8;
        int total = n * w + (n - 1) * gap;
        return new Rectangle(b.Center.X - total / 2 + i * (w + gap), b.Bottom - 30, w, 16);
    }

    /// <summary>Returns false once the window is closed.</summary>
    public bool Update(float dt)
    {
        if (!IsOpen) return false;
        var input = _g.Input;
        _openT = Math.Min(1, _openT + dt * 6);
        _caret += dt;
        if (_pending != null)
        {
            if (!_pending.IsCompleted) return true;
            var a = _pending.IsCompletedSuccessfully ? _pending.Result : new AccountAnswer(false, "Something went wrong. Try again.", new());
            _pending = null;
            _then?.Invoke(a);
            _then = null;
            return IsOpen;
        }
        bool typing = _focus < _fields.Count;
        _g.Typing = typing;
        var typed = _justOpened ? Array.Empty<char>() : (IEnumerable<char>)input.Typed;
        _justOpened = false;
        if (input.Cancel)
        {
            _g.Audio.Play("menu");
            if (_page is Page.Create) Show(Page.SignIn);
            else if (_page is Page.Password or Page.Claim or Page.Reset) Show(Page.Account);
            else Close();
            return IsOpen;
        }
        if (input.Pressed(Keys.Up) || (input.Pressed(Keys.Tab) && input.Shift)) Move(-1);
        else if (input.Pressed(Keys.Down) || input.Pressed(Keys.Tab)) Move(1);
        else if (!typing && (input.MenuLeft || input.MenuRight)) Move(input.MenuLeft ? -1 : 1);

        if (typing)
        {
            var fld = _fields[_focus];
            foreach (char c in typed)
            {
                _caret = 0;
                if (c == '\b')
                {
                    if (fld.Text.Length > 0) fld.Text = fld.Text[..^1];
                    continue;
                }
                if (char.IsControl(c) || !Gfx.Font.Has(c) || fld.Text.Length >= fld.Max) continue;
                fld.Text += c;
            }
        }

        if (input.LeftPressed)
        {
            for (int i = 0; i < _fields.Count; i++)
                if (FieldRect(i).Contains(input.Mouse)) { _focus = i; _caret = 0; }
            for (int i = 0; i < _buttons.Count; i++)
                if (ButtonRect(i).Contains(input.Mouse))
                {
                    _focus = _fields.Count + i;
                    _buttons[i].Do();
                    return IsOpen;
                }
        }
        if (input.Pressed(Keys.Enter) || (!typing && input.Pressed(Keys.Space)))
        {
            if (typing && _focus < _fields.Count - 1) Move(1);
            else if (typing) _buttons[^1].Do();        // the last field: the main button
            else _buttons[_focus - _fields.Count].Do();
        }
        return IsOpen;
    }

    void Move(int d)
    {
        _focus = (_focus + d + Count) % Count;
        _caret = 0;
        _g.Audio.Play("select", 0.5f);
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, float time)
    {
        if (!IsOpen) return;
        var f = Gfx.Font;
        var box = Box(_fields.Count);
        int lift = (int)MathF.Round((1 - _openT) * (1 - _openT) * 12);
        box.Y += lift;
        Ui.Dim(sb, 0.55f * _openT);
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y + 6, _page switch
        {
            Page.Create => "New account",
            Page.Password => "New password",
            Page.Claim => "Owner",
            Page.Reset => "Reset a password",
            Page.Account => "Account",
            _ => "Sign in",
        });

        if (_page == Page.Account)
        {
            string who = S.AccountName;
            int w = f.Measure(who) + (S.AccountOwner ? 12 : 0);
            int x = box.Center.X - w / 2;
            if (S.AccountOwner) Crown(sb, x, box.Y + 33, time);
            f.Draw(sb, who, new Vector2(x + (S.AccountOwner ? 12 : 0), box.Y + 34), Gfx.TextDark);
            f.DrawCentered(sb, S.AccountOwner ? "The owner of Highmeadow" : "Your name when you play together", new Vector2(box.Center.X, box.Y + 48), S.AccountOwner ? Hex(0xA8723F) : Ui.Muted);
        }
        else
        {
            for (int i = 0; i < _fields.Count; i++)
            {
                var r = FieldRect(i);
                r.Y += lift;
                var fld = _fields[i];
                f.Draw(sb, fld.Label, new Vector2(r.X, r.Y - 11), Gfx.TextMid);
                bool on = i == _focus && _pending == null;
                sb.Fill(r, on ? Hex(0xFFF9EC) : Gfx.ParchmentDark);
                sb.Border(r, on ? Hex(0xD9502F) : Hex(0x9C8466));
                string shown = fld.Secret ? new string('*', fld.Text.Length) : fld.Text;
                f.Draw(sb, shown, new Vector2(r.X + 5, r.Y + 3 + (fld.Secret ? 1 : 0)), Gfx.TextDark);
                if (on && _caret % 1f < 0.55f) sb.Fill(new Rectangle(r.X + 6 + f.Measure(shown), r.Y + 3, 1, 10), Gfx.TextDark);
            }
        }

        for (int i = 0; i < _buttons.Count; i++)
        {
            var r = ButtonRect(i);
            r.Y += lift;
            bool on = _fields.Count + i == _focus || (_g.Input.MouseInView && r.Contains(_g.Input.Mouse));
            sb.Fill(r, on ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
            sb.Border(r, on ? Hex(0xD9502F) : Hex(0x7A5636));
            f.DrawCentered(sb, _buttons[i].Label, new Vector2(r.Center.X, r.Y + 4), Gfx.TextDark);
        }

        // The line under the fields: what's happening, what went wrong, or what an account is for.
        string? note = _pending != null ? "Asking the meadow post" + new string('.', (int)(time * 3) % 4) : _note;
        if (note == null && _page == Page.SignIn) note = "An account keeps your name yours when you play together. Playing alone needs none.";
        if (note == null && _page == Page.Create) note = "Remember your password: the owner can set a new one if you forget.";
        if (note != null)
        {
            int y = _page == Page.Account ? ButtonRect(_buttons.Count - 1).Bottom + lift + 6 : FieldRect(_fields.Count - 1).Bottom + lift + 6;
            var col = _pending != null ? Gfx.TextMid : _note == null ? Ui.Muted : _noteBad ? Hex(0xB0402A) : Hex(0x2E6B2A);
            foreach (var line in f.Wrap(note, box.Width - 40).Take(2))
            {
                f.DrawCentered(sb, line, new Vector2(box.Center.X, y), col);
                y += 10;
            }
        }
        Ui.Hints(sb, box.Right - 12, box.Bottom + 4, ("Tab", "next"), ("Enter", "go"), ("Esc", "back"));
    }

    /// <summary>The owner's little gold crown, glinting now and then.</summary>
    public static void Crown(SpriteBatch sb, int x, int y, float time)
    {
        var gold = Hex(0xF2C14E);
        var dark = Hex(0xA8723F);
        sb.Fill(new Rectangle(x, y + 3, 9, 4), gold);
        sb.Fill(new Rectangle(x, y, 1, 3), gold);
        sb.Fill(new Rectangle(x + 4, y - 1, 1, 4), gold);
        sb.Fill(new Rectangle(x + 8, y, 1, 3), gold);
        sb.Fill(new Rectangle(x + 2, y + 2, 1, 1), gold);
        sb.Fill(new Rectangle(x + 6, y + 2, 1, 1), gold);
        sb.Fill(new Rectangle(x, y + 7, 9, 1), dark);
        sb.Fill(new Rectangle(x + 4, y + 4, 1, 1), Hex(0xD9502F));
        if ((time * 0.7f) % 3f < 0.25f) sb.Fill(new Rectangle(x + 4, y - 2, 1, 1), Color.White);
    }
}
