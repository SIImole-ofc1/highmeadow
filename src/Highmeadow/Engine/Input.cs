using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Engine;

/// <summary>
/// Keyboard, mouse and controller, with "pressed this frame" helpers. A controller's buttons press keys: which ones says
/// <see cref="PadMap"/>, one way out in the valley and another on each page, so everything a key does a button can do.
/// Its right stick aims in the valley and moves the pointer on a page (then A and X are the mouse's buttons).
/// </summary>
public sealed class Input
{
    KeyboardState _k, _pk;
    MouseState _m, _pm;

    /// <summary>Mouse position in game pixels.</summary>
    public Point Mouse { get; private set; }
    public bool MouseInView { get; private set; }
    public float MouseIdle { get; private set; } = 99f;
    public int Wheel { get; private set; }

    public bool AnyKeyPressed { get; private set; }

    /// <summary>Seconds since the last key, click, mouse move or gamepad touch: how long the player has been away.</summary>
    public float Idle { get; private set; }

    readonly List<char> _typing = new(), _typed = new();

    /// <summary>Characters typed since the last frame, for name fields. Backspace comes through as '\b'.</summary>
    public IReadOnlyList<char> Typed => _typed;

    /// <summary>Called from the window's text event.</summary>
    public void AddChar(char c)
    {
        lock (_typing) _typing.Add(c);
    }

    /// <summary>For screenshots: put the mouse at a spot in the view, as if it had just moved there.</summary>
    public void FakeMouse(Point at)
    {
        Mouse = at;
        MouseInView = true;
        MouseIdle = 0;
    }

    /// <summary>For a test run that plays by itself: the keys held down this frame, instead of the real ones.</summary>
    public Keys[]? Script;

    /// <summary>The same with a controller: what it's doing this frame, instead of the real one.</summary>
    public PadState? PadScript;

    public void Update(float dt, Func<Point, (Point Pos, bool Inside)> toVirtual, bool active)
    {
        _pk = _k;
        _pm = _m;
        _k = Script != null ? new KeyboardState(Script) : active ? Keyboard.GetState() : default;
        _m = active ? Microsoft.Xna.Framework.Input.Mouse.GetState() : _pm;

        var (pos, inside) = toVirtual(_m.Position);
        MouseIdle = _m.Position != _pm.Position ? 0 : MouseIdle + dt;
        Mouse = pos;
        MouseInView = inside;
        Wheel = Math.Sign(_m.ScrollWheelValue - _pm.ScrollWheelValue);
        AnyKeyPressed = _k.GetPressedKeyCount() > 0 && _pk.GetPressedKeyCount() == 0;
        bool touched = _k.GetPressedKeyCount() > 0 || _m.Position != _pm.Position || _m.LeftButton == ButtonState.Pressed
            || _m.RightButton == ButtonState.Pressed || Wheel != 0;
        // Alt by itself, down and up again: not on its way to another window, or to fullscreen.
        bool alt = _k.IsKeyDown(Keys.LeftAlt) || _k.IsKeyDown(Keys.RightAlt), other = _k.IsKeyDown(Keys.Tab) || _k.IsKeyDown(Keys.Enter) || _k.IsKeyDown(Keys.F4) || _k.IsKeyDown(Keys.Escape);
        WhistlePressed = !alt && _alt is >= 0 and < 0.5f && (active || Script != null);
        _alt = !alt ? -1 : other ? 9 : _alt < 0 ? 0 : _alt + dt;
        _typed.Clear();   // (first: the board of letters types into it, too)
        Pads.Shake(dt);
        UpdatePad(dt, PadScript ?? (active ? Pads.Read(dt) : default), touched);
        touched |= _pad.Touched;
        Idle = touched ? 0 : Idle + dt;
        lock (_typing)
        {
            if (active || Script != null) _typed.AddRange(_typing);
            _typing.Clear();
        }
    }

    public bool Down(Keys k) => _k.IsKeyDown(k) || _keys.Contains(k);
    public bool Pressed(Keys k) => _k.IsKeyDown(k) && !_pk.IsKeyDown(k) || _keys.Contains(k) && !_keysWere.Contains(k);

    public bool LeftPressed => _m.LeftButton == ButtonState.Pressed && _pm.LeftButton == ButtonState.Released || _padLeft && !_padLeftWas;
    public bool LeftDown => _m.LeftButton == ButtonState.Pressed || _padLeft;
    public bool RightPressed => _m.RightButton == ButtonState.Pressed && _pm.RightButton == ButtonState.Released || _padRight && !_padRightWas;
    public bool RightDown => _m.RightButton == ButtonState.Pressed || _padRight;

    // ───────────────────────── The controller ─────────────────────────

    PadState _pad, _padWas;
    HashSet<Keys> _keys = new(), _keysWere = new();
    // The key each button (and each way of the left stick) has pressed since it went down: a page that opens meanwhile doesn't change it.
    const int StickWays = 16, All = 20;
    readonly Keys[] _held = new Keys[All];
    readonly float[] _again = new float[All];
    bool _padLeft, _padLeftWas, _padRight, _padRightWas, _runOn, _pointing;
    float _stillT, _wheelT, _pointT = 99;
    Vector2 _pointer;

    /// <summary>The board of letters, for typing with a controller.</summary>
    public PadBoard Board { get; } = new();

    /// <summary>There's a field for text here, so A brings up the letters. Said by the game before every frame.</summary>
    public bool Typing { get; set; }

    /// <summary>Where the farmer stands on the view, and how far round them the right stick can aim.</summary>
    public Vector2 AimFrom { get; set; }
    public float AimReach { get; set; } = 64;

    /// <summary>How fast the pointer goes with the stick, 0 to 1.</summary>
    public static float PointerSpeed { get; set; } = 0.5f;
    /// <summary>B says yes and A says no on pages.</summary>
    public static bool SwapYes { get; set; }

    /// <summary>The controller moves a pointer over the page (its place is <see cref="Mouse"/>).</summary>
    public bool Pointing => _pointing;

    /// <summary>The sticks as they are, for what turns with them (the action wheel).</summary>
    public Vector2 LeftStick => _pad.Left;
    public Vector2 RightStick => _pad.Right;
    public bool PadHeld(Pb b) => _pad.Has(b);
    public bool PadPressed(Pb b) => _pad.Has(b) && !_padWas.Has(b);

    void UpdatePad(float dt, PadState now, bool keysOrMouse)
    {
        (_padWas, _pad) = (_pad, now);
        (_keysWere, _keys) = (_keys, _keysWere);
        _keys.Clear();
        (_padLeftWas, _padRightWas) = (_padLeft, _padRight);
        Board.Tick(dt);
        var moved = (_m.Position - _pm.Position).ToVector2();
        if (now.Touched || PadScript != null) Pads.InUse = true;
        else if (keysOrMouse && (moved.LengthSquared() > 9 || _m.LeftButton == ButtonState.Pressed || _m.RightButton == ButtonState.Pressed || Wheel != 0 || _k.GetPressedKeyCount() > 0)) Pads.InUse = false;
        if (!Pads.InUse)
        {
            Pads.Pointing = _pointing = _padLeft = _padRight = _runOn = false;
            Array.Clear(_held);
            Board.Hide();
            return;
        }

        var page = PadMap.Page;
        if (!Typing) Board.Hide();
        AnyKeyPressed |= _padWas.Held == 0 && now.Held != 0;

        // ── The pointer: on a page it goes with the right stick, and out in the valley it shows where the farmer aims ──
        float push = now.Right.Length();
        if (page == null)
        {
            _pointing = false;
            _pointT = 99;   // (the next page starts with it in the middle)
            MouseInView = push > 0.05f;
            if (MouseInView)
            {
                Mouse = (AimFrom + now.Right * AimReach).ToPoint();
                MouseIdle = 0;
            }
            else MouseIdle = 99;
        }
        else
        {
            if (page.NoPointer) _pointing = false;
            else if (push > 0.05f && !Board.Open)
            {
                if (!_pointing && _pointT > 4) _pointer = new Vector2(HighmeadowGame.ViewW, HighmeadowGame.ViewH) / 2;
                _pointing = true;
                _pointer += now.Right * push * dt * HighmeadowGame.ViewH * (0.45f + 1.5f * PointerSpeed);
                _pointer = Vector2.Clamp(_pointer, Vector2.Zero, new Vector2(HighmeadowGame.ViewW - 1, HighmeadowGame.ViewH - 1));
                _pointT = 0;
            }
            else _pointT += dt;
            Mouse = _pointing ? _pointer.ToPoint() : new Point(-9999, -9999);
            MouseInView = _pointing;
            MouseIdle = _pointing ? _pointT : 99;
        }

        // ── The buttons, each as the key it stands for since it went down ──
        _padLeft = _padRight = false;
        for (int i = 0; i < All; i++)
        {
            bool down = Way(now, i), was = Way(_padWas, i);
            if (_held[i] == PowerHold)
            {
                // The superpowers: which one it is, is only settled when the stick is let go.
                if (down)
                {
                    if (now.Right.Length() > 0.5f) PowerTilt = MathF.Abs(now.Right.X) > MathF.Abs(now.Right.Y) ? now.Right.X > 0 ? 1 : 3 : now.Right.Y > 0 ? 2 : 0;
                    continue;
                }
                if (page == null) _keys.Add(PowerKeys[Math.Max(0, PowerTilt)]);
                PowerTilt = -2;
            }
            if (!down) { _held[i] = Keys.None; continue; }
            if (!was)
            {
                _held[i] = PressedNow(i, page);
                if (page == null && !Board.Open && _held[i] == Keys.F)
                {
                    _held[i] = PowerHold;
                    PowerTilt = -1;
                    continue;
                }
                _again[i] = 0.36f;
            }
            else if (i >= (int)Pb.Up && (page != null || Board.Open) && (_again[i] -= dt) <= 0)
            {
                // Held, it goes on to the next and the next: the key comes up for a moment.
                _again[i] = 0.085f;
                if (page?.Own != null) { }
                else if (Board.Open) Board.Press(Cross(i), AddTyped);
                else if (_held[i] is Keys.Up or Keys.Down or Keys.Left or Keys.Right) continue;
            }
            switch (_held[i])
            {
                case Keys.None: break;
                case LeftButton: _padLeft = true; break;
                case RightButton: _padRight = true; break;
                case PadMap.RunKey: if (!was) _runOn = !_runOn; break;
                default: _keys.Add(_held[i]); break;
            }
        }
        Pads.Pointing = _pointing;
        if (page is { Own: null }) _runOn = false;
        else if (now.Left.LengthSquared() < 0.02f && !(PadMap.Walks && (now.Held >> (int)Pb.Up) != 0)) { if ((_stillT += dt) > 0.4f) _runOn = false; }
        else _stillT = 0;

        // With the pointer over a list the triggers turn the wheel, where they have nothing else to do.
        if (_pointing && page is { LT: Keys.None, RT: Keys.None } && (now.Has(Pb.LT) || now.Has(Pb.RT)))
        {
            if ((_wheelT -= dt) <= 0) { _wheelT = 0.07f; Wheel = now.Has(Pb.LT) ? 1 : -1; }
        }
        else _wheelT = 0;
    }

    // Two keys nothing else uses stand for the mouse's buttons.
    const Keys LeftButton = Keys.F23, RightButton = Keys.F24, PowerHold = Keys.F22;

    void AddTyped(char c) => _typed.Add(c);

    /// <summary>Whether a button is down, or the left stick pushed this way (from 16 on: up, down, left, right).</summary>
    static bool Way(in PadState s, int i) => i < StickWays ? s.Has((Pb)i) : i switch
    {
        16 => s.Left.Y < -0.5f && -s.Left.Y >= MathF.Abs(s.Left.X),
        17 => s.Left.Y > 0.5f && s.Left.Y >= MathF.Abs(s.Left.X),
        18 => s.Left.X < -0.5f && -s.Left.X > MathF.Abs(s.Left.Y),
        _ => s.Left.X > 0.5f && s.Left.X > MathF.Abs(s.Left.Y),
    };

    static Pb Cross(int i) => i < StickWays ? (Pb)i : Pb.Up + (i - StickWays);

    Keys PressedNow(int i, PadPage? page)
    {
        var b = Cross(i);
        if (page?.Own != null && !Board.Open) return i >= StickWays ? Keys.None : page.Own[i];
        if (Board.Open || page != null) b = PadMap.Swapped(b);
        if (Board.Open)
        {
            switch (Board.Press(b, AddTyped))
            {
                case PadBoard.Does.Enter: return Keys.Enter;
                case PadBoard.Does.Close when page is { OnlyTyping: true }: return Keys.Escape;
            }
            return Keys.None;
        }
        if (page == null)
        {
            if (i >= StickWays || PadMap.Walks && b >= Pb.Up) return Keys.None;   // (that's walking)
            return PadMap.Key(PadMap.World[i]);
        }
        if (Typing && b == (page.BoardOn ?? Pb.A)) { Board.Show(); return Keys.None; }
        if (Typing && b == Pb.Start && page.BoardOn == null) return Keys.Enter;
        if (b >= Pb.Up) _pointing = false;
        if (_pointing && b == Pb.A) return LeftButton;
        if (_pointing && b == Pb.X && page.X == Keys.None) return RightButton;
        return page.Key(b);
    }

    /// <summary>A page that's only for typing: the letters are there at once.</summary>
    public void BringBoard() { if (Pads.InUse && PadMap.Page is { OnlyTyping: true }) Board.Show(); }

    public bool Shift => Down(Keys.LeftShift) || Down(Keys.RightShift);

    /// <summary>For performance runs: walk this way instead of reading the keys.</summary>
    public Vector2? ForcedMove { get; set; }

    public Vector2 Move
    {
        get
        {
            if (ForcedMove is { } forced) return forced;
            var v = Vector2.Zero;
            if (Down(Keys.A) || Down(Keys.Left)) v.X -= 1;
            if (Down(Keys.D) || Down(Keys.Right)) v.X += 1;
            if (Down(Keys.W) || Down(Keys.Up)) v.Y -= 1;
            if (Down(Keys.S) || Down(Keys.Down)) v.Y += 1;
            v += _pad.Left;
            if (PadMap.Walks)
            {
                if (_pad.Has(Pb.Left)) v.X -= 1;
                if (_pad.Has(Pb.Right)) v.X += 1;
                if (_pad.Has(Pb.Up)) v.Y -= 1;
                if (_pad.Has(Pb.Down)) v.Y += 1;
            }
            if (v.LengthSquared() > 1) v.Normalize();
            return v;
        }
    }

    // Menu navigation
    public bool MenuUp => Pressed(Keys.W) || Pressed(Keys.Up);
    public bool MenuDown => Pressed(Keys.S) || Pressed(Keys.Down);
    public bool MenuLeft => Pressed(Keys.A) || Pressed(Keys.Left);
    public bool MenuRight => Pressed(Keys.D) || Pressed(Keys.Right);
    public bool Confirm => Pressed(Keys.Enter) || Pressed(Keys.Space);
    public bool ConfirmHeld => Down(Keys.Enter) || Down(Keys.Space);
    public bool Cancel => Pressed(Keys.Escape);

    // In-game actions
    /// <summary>Two fingers to the mouth: a tap on Alt (or Option).</summary>
    public bool WhistlePressed { get; private set; }
    float _alt = -1;
    public bool UseHeld => Down(Keys.C);
    public bool UsePressed => Pressed(Keys.C);
    public bool JumpPressed => Pressed(Keys.Space);
    public bool JumpHeld => Down(Keys.Space);
    /// <summary>The dodge roll: Ctrl, or Command on a Mac.</summary>
    public bool RollPressed => Pressed(Keys.LeftControl) || Pressed(Keys.RightControl) || Pressed(Keys.LeftWindows)
        || Pressed(Keys.RightWindows);
    /// <summary>The keys of the four superpowers, and what's written on them.</summary>
    static readonly Keys[] PowerKeys = { Keys.F, Keys.R, Keys.B, Keys.Y };
    public static readonly string[] PowerNames = { "F", "R", "B", "Y" };
    public bool PowerPressed(int slot) => Pressed(PowerKeys[slot]);
    /// <summary>With a controller the stick is pressed in, and tilted for another than the first: -2 it isn't pressed, -1 it's upright, or else which (up, right, down, left).</summary>
    public int PowerTilt { get; private set; } = -2;
    /// <summary>Run unless Shift is held (from Settings).</summary>
    public static bool AlwaysRun { get; set; }
    public bool RunHeld => (Shift || _runOn) != AlwaysRun;
    // The right mouse button isn't here: held, it opens the action wheel instead.
    public bool InteractHeld => Down(Keys.E) || Down(Keys.X);
    public bool InteractPressed => Pressed(Keys.E) || Pressed(Keys.X) || Pressed(Keys.Enter);
    public bool PausePressed => Pressed(Keys.Escape);
    public bool BackpackPressed => Pressed(Keys.Tab) || Pressed(Keys.I);
    public bool NextSlot => Pressed(PadMap.NextKey);
    public bool PrevSlot => Pressed(Keys.Q);

    static readonly Keys[] SlotKeys =
    {
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0, Keys.OemMinus, Keys.OemPlus,
    };

    /// <summary>Hotbar slot chosen with the number row this frame, or -1.</summary>
    public int SlotKey()
    {
        for (int i = 0; i < SlotKeys.Length; i++)
            if (Pressed(SlotKeys[i])) return i;
        return -1;
    }
}
