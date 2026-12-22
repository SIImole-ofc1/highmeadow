using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// "Join a friend": signed in to an account (its name is the one others see), type your friend's code
/// and walk into their world. The first time, you make a new farmer for it; after that your farmer is
/// waiting there.
/// </summary>
public sealed class JoinScene : IScene, IPictureScene
{
    enum Step { Form, Connecting, Waiting, Creating, Loading, Failed }

    readonly HighmeadowGame _g;
    readonly TitleStage _bg;
    readonly NoticeBoard _board = new("Join a friend");
    Step _step = Step.Form;
    string _code;
    int _focus;          // 0 account, 1 code, 2 join, 3 back
    readonly AccountPanel _account;
    float _caret, _t;
    string? _error;
    NetSession? _net;
    readonly BlobAssembler _blobs = new();
    string _worldName = "", _hostName = "";
    SaveData? _farmer;
    Appearance? _look;

    public JoinScene(HighmeadowGame g, TitleStage bg, string? code = null, string? error = null)
    {
        _g = g;
        _bg = bg;
        _bg.Clear();
        _account = new AccountPanel(g);
        _code = code ?? g.Settings.LastCode;
        _focus = g.Settings.SignedIn ? 1 : 0;
        if (error != null)
        {
            _error = error;
            _step = Step.Failed;
        }
        else if (code != null && g.Settings.SignedIn) Join();
    }

    /// <summary>The name others see: the account's.</summary>
    string MyName => _g.Settings.AccountName;

    /// <summary>Test runs use their name as the id and never touch the real settings.</summary>
    string ClientId => _g.IsDevRun || _g.Dev.JoinCode != null ? "dev-" + MyName.Trim() : _g.Settings.EnsureClientId();

    static Rectangle Box => Ui.Center(300, 196);
    static Rectangle NameField => new(Box.X + 30, Box.Y + 52, Box.Width - 60, 16);
    static Rectangle AccountButton => new(NameField.Right - 64, NameField.Y + 1, 62, 14);
    static Rectangle CodeField => new(Box.X + 30, Box.Y + 96, Box.Width - 60, 16);
    static Rectangle JoinButton => new(Box.Right - 100, Box.Bottom - 30, 76, 16);
    static Rectangle BackButton => new(Box.X + 24, Box.Bottom - 30, 76, 16);

    public void Update(float dt)
    {
        _bg.Update(dt, 1);
        _caret += dt;
        _t += dt;
        if (_account.IsOpen)
        {
            _account.Update(dt);
            return;
        }
        Poll();
        var input = _g.Input;
        switch (_step)
        {
            case Step.Form:
                UpdateForm(input);
                break;
            case Step.Failed:
                if (input.Cancel || input.Confirm || input.LeftPressed || input.Pressed(Keys.Enter))
                {
                    _g.Audio.Play("menu");
                    _step = Step.Form;
                }
                break;
            case Step.Connecting or Step.Waiting or Step.Loading:
                if (input.Cancel)
                {
                    Stop(null);
                    _g.Audio.Play("menu");
                }
                break;
        }
    }

    void UpdateForm(Input input)
    {
        _g.Typing = _focus == 1;
        if (input.Cancel)
        {
            Back();
            return;
        }
        if (input.Pressed(Keys.Up) || (input.Pressed(Keys.Tab) && input.Shift)) Move(-1);
        else if (input.Pressed(Keys.Down) || input.Pressed(Keys.Tab)) Move(1);
        else if (_focus > 1 && (input.MenuLeft || input.MenuRight)) Move(input.MenuLeft ? -1 : 1);

        if (_focus == 1)
            foreach (char c in input.Typed)
            {
                _caret = 0;
                if (c == '\b')
                {
                    if (_code.Length > 0) _code = _code[..^1];
                    continue;
                }
                if (char.IsControl(c) || !Gfx.Font.Has(c)) continue;
                if (_code.Length < 8 && (char.IsLetterOrDigit(c) || c == '-')) _code += char.ToUpperInvariant(c);
            }

        if (input.LeftPressed)
        {
            if (NameField.Contains(input.Mouse)) OpenAccount();
            else if (CodeField.Contains(input.Mouse)) Focus(1);
            else if (JoinButton.Contains(input.Mouse)) Join();
            else if (BackButton.Contains(input.Mouse)) Back();
        }
        if (input.Pressed(Keys.Enter) || (_focus > 1 && (input.Pressed(Keys.Space) || input.InteractPressed)))
        {
            if (_focus == 0) OpenAccount();
            else if (_focus == 3) Back();
            else Join();
        }
    }

    void OpenAccount()
    {
        _g.Audio.Play("menu");
        _account.Open();
    }

    void Focus(int f)
    {
        _focus = f;
        _caret = 0;
        _g.Audio.Play("select", 0.5f);
    }

    void Move(int d)
    {
        _focus = (_focus + d + 4) % 4;
        _caret = 0;
        _g.Audio.Play("select", 0.5f);
    }

    void Back()
    {
        _g.Typing = false;
        _g.Audio.Play("menu");
        _g.SwitchTo(new TitleScene(_g, _bg));
    }

    // ───────────────────────── Joining ─────────────────────────

    void Join()
    {
        if (!_g.Settings.SignedIn)
        {
            _g.Typing = false;
            _account.Open("Sign in to join a friend: your account name is the one they'll see.", Join);
            return;
        }
        var name = MyName;
        var code = JoinCode.Clean(_code);
        if (code == null)
        {
            _g.Audio.Play("fail");
            _error = $"A code is {JoinCode.Length} letters and numbers, like {JoinCode.Pretty("K7MQX2")}.";
            Focus(1);
            return;
        }
        _g.Typing = false;
        _g.Settings.PlayerName = name;
        _g.Settings.LastCode = code;
        if (_g.Dev.JoinCode == null) _g.Settings.Save();
        _error = null;
        _net = NetSession.Join(code, _g.Settings.AccountToken);
        _step = Step.Connecting;
        _g.Audio.Play("menu");
    }

    void Stop(string? why)
    {
        _net?.Dispose();
        _net = null;
        _error = why;
        _step = why == null ? Step.Form : Step.Failed;
        if (why != null) _g.Audio.Play("fail");
    }

    void Poll()
    {
        // While the farmer is being made, the world isn't wanted yet: anything sent meanwhile is old news.
        while (_net != null && _net.TryNext(out var e))
        {
            switch (e.Kind)
            {
                case NetEvent.Kinds.Joined:
                    _step = Step.Waiting;
                    _net.Send(Wire.Message(Op.Hello, w =>
                    {
                        w.Write(Wire.Protocol);
                        w.Write(Updater.VersionText(Updater.CurrentVersion));
                        w.Write(MyName.Trim());
                        w.Write(ClientId);
                    }));
                    break;
                case NetEvent.Kinds.Closed:
                    if (_net.SignInRefused)
                    {
                        _g.Settings.SignOut();
                        _g.Settings.Save();
                    }
                    Stop(e.Text ?? "The connection closed.");
                    return;
                case NetEvent.Kinds.Message when e.Data is { Length: > 0 } data:
                    if (Handle(data)) return;
                    break;
            }
        }
    }

    /// <summary>A message from the host. Returns true once the world is in and the game has started.</summary>
    bool Handle(byte[] data)
    {
        using var r = new BinaryReader(new MemoryStream(data));
        var op = (Op)r.ReadByte();
        switch (op)
        {
            case Op.Reject:
                Stop(r.ReadString());
                return true;
            case Op.Accept when _step == Step.Waiting:
                _worldName = r.ReadString();
                _hostName = r.ReadString();
                var profile = r.ReadStr();
                _farmer = profile == null ? null : JsonSerializer.Deserialize<SaveData>(profile, SaveSystem.Options);
                if (_farmer != null)
                {
                    _look = _farmer.Look;
                    SendReady();
                }
                else if (_g.Dev.JoinCode != null)
                {
                    // A test run skips the creator.
                    _look = Appearance.Random(new Random(MyName.GetHashCode()));
                    SendReady();
                }
                else
                {
                    // A new farmer for this world: the creator, then back here to load the world.
                    _step = Step.Creating;
                    _g.SwitchTo(new NewWorldScene(_g, _bg, _worldName, look =>
                    {
                        _look = look;
                        SendReady();
                        _g.SwitchTo(this);
                    }, () =>
                    {
                        Stop(null);
                        _g.SwitchTo(this);
                    }));
                }
                return false;
            case Op.Blob when _step == Step.Loading:
                if (_blobs.Add(r) is { Kind: BlobKind.World } world)
                {
                    StartPlaying(world.Text);
                    return true;
                }
                return false;
        }
        return false;
    }

    void SendReady()
    {
        _step = Step.Loading;
        if (_g.Dev.Menu == "chatnet") (_g.Settings.NameColor, _g.Settings.ChatStay) = (10, Settings.ChatStays.Length - 1); // a test friend in pink, messages kept
        _net?.Send(Wire.Message(Op.Ready, w =>
        {
            w.Write(MyName.Trim());
            w.Write(JsonSerializer.Serialize(_look ?? new Appearance(), SaveSystem.Options));
            w.Write((byte)Play.NameColors.Clamp(_g.Settings.NameColor));
        }));
    }

    void StartPlaying(string worldJson)
    {
        try
        {
            var rules = JsonSerializer.Deserialize<SaveData>(worldJson, SaveSystem.Options)?.Rules ?? new WorldRules();
            var farmer = _farmer ?? Farmhands.NewFarmer(rules, _look ?? new Appearance());
            var state = Farmhands.GuestGame(worldJson, farmer, out var spot);
            var scene = PlayScene.ForGuest(_g, state, _net!, spot, _worldName, _hostName, _farmer == null);
            _net = null;   // the game has it now
            // A test run goes straight in; a real one shows the loading screen while the world settles.
            _g.SwitchTo(_g.Dev.JoinCode != null ? scene : LoadingScene.Showing(_g, scene));
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or NotSupportedException)
        {
            Stop("The world didn't arrive whole. Try joining again.");
        }
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void DrawUnder(SpriteBatch sb, Rectangle view) => _bg.Draw(sb, view);

    public void Draw(SpriteBatch sb)
    {
        sb.Begin(samplerState: SamplerState.PointClamp);
        _board.Hang(sb, Box, () => DrawPage(sb));
        NoticeBoard.Finish(sb);
        _account.Draw(sb, _t);
        sb.End();
    }

    void DrawPage(SpriteBatch sb)
    {
        var f = Gfx.Font;
        var box = Box;
        if (_step is Step.Form or Step.Failed)
        {
            f.Draw(sb, "Your account", new Vector2(NameField.X, NameField.Y - 12), Gfx.TextMid);
            bool acc = _focus == 0 && _step == Step.Form;
            sb.Fill(NameField, acc ? ColorX.Hex(0xFFF9EC) : Gfx.ParchmentDark);
            sb.Border(NameField, acc ? ColorX.Hex(0xD9502F) : ColorX.Hex(0x9C8466));
            int nx = NameField.X + 5;
            if (_g.Settings.SignedIn && _g.Settings.AccountOwner)
            {
                AccountPanel.Crown(sb, nx, NameField.Y + 4, _t);
                nx += 12;
            }
            f.Draw(sb, _g.Settings.SignedIn ? MyName : "Not signed in", new Vector2(nx, NameField.Y + 4), _g.Settings.SignedIn ? Gfx.TextDark : Ui.Muted);
            DrawButton(sb, AccountButton, _g.Settings.SignedIn ? "Change" : "Sign in", acc);
            f.Draw(sb, "Your friend's code", new Vector2(CodeField.X, CodeField.Y - 12), Gfx.TextMid);
            DrawField(sb, CodeField, _code, _focus == 1 && _step == Step.Form);
            var note = _error ?? "Your friend opens their world from its pause menu (Invite friends) and tells you the code. Up to 8 farmers, on Mac or Windows.";
            int y = box.Y + 120;
            foreach (var line in f.Wrap(note, box.Width - 40))
            {
                f.DrawCentered(sb, line, new Vector2(box.Center.X, y), _error != null ? ColorX.Hex(0xB0402A) : Ui.Muted);
                y += 11;
            }
            DrawButton(sb, BackButton, "Back", _focus == 3);
            DrawButton(sb, JoinButton, "Join ►", _focus == 2);
            Ui.Hints(sb, box.Right - 12, box.Bottom + 6, ("Tab", "Next field"), ("Enter", "Join"), ("Esc", "Back"));
        }
        else
        {
            string what = _step switch
            {
                Step.Connecting => "Knocking at the gate...",
                Step.Waiting => "Waiting for the host to let you in...",
                Step.Creating => "Making your farmer...",
                _ => $"Walking over to {(_worldName.Length > 0 ? _worldName : "the valley")}...",
            };
            f.DrawCentered(sb, what, new Vector2(box.Center.X, box.Y + 70), Gfx.TextDark);
            if (_hostName.Length > 0)
                f.DrawCentered(sb, $"{_hostName} is the host.", new Vector2(box.Center.X, box.Y + 86), Ui.Muted);
            // A little farmer walking on the spot.
            int dots = (int)(_t * 3) % 4;
            f.DrawCentered(sb, new string('.', dots).PadRight(3), new Vector2(box.Center.X, box.Y + 104), Gfx.TextMid);
            Ui.Hints(sb, box.Right - 12, box.Bottom + 6, ("Esc", "Stop"));
        }
    }

    void DrawField(SpriteBatch sb, Rectangle r, string text, bool focused)
    {
        sb.Fill(r, focused ? ColorX.Hex(0xFFF9EC) : Gfx.ParchmentDark);
        sb.Border(r, focused ? ColorX.Hex(0xD9502F) : ColorX.Hex(0x9C8466));
        var f = Gfx.Font;
        f.Draw(sb, text, new Vector2(r.X + 5, r.Y + 4), Gfx.TextDark);
        if (focused && (_caret % 1f) < 0.55f)
            sb.Fill(new Rectangle(r.X + 6 + f.Measure(text), r.Y + 3, 1, 10), Gfx.TextDark);
    }

    static void DrawButton(SpriteBatch sb, Rectangle r, string text, bool focused)
    {
        sb.Fill(r, focused ? ColorX.Hex(0xFFE7A8) : Gfx.ParchmentDark);
        sb.Border(r, focused ? ColorX.Hex(0xD9502F) : ColorX.Hex(0x7A5636));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 4), Gfx.TextDark);
    }
}
