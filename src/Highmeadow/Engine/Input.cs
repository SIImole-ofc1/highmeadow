using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Engine;

/// <summary>Keyboard, mouse and gamepad, with "pressed this frame" helpers.</summary>
public sealed class Input
{
    KeyboardState _k, _pk;
    MouseState _m, _pm;
    GamePadState _g, _pg;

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

    public void Update(float dt, Func<Point, (Point Pos, bool Inside)> toVirtual, bool active)
    {
        _pk = _k;
        _pm = _m;
        _pg = _g;
        _k = Script != null ? new KeyboardState(Script) : active ? Keyboard.GetState() : default;
        _m = active ? Microsoft.Xna.Framework.Input.Mouse.GetState() : _pm;
        _g = active ? GamePad.GetState(PlayerIndex.One) : default;

        var (pos, inside) = toVirtual(_m.Position);
        MouseIdle = _m.Position != _pm.Position ? 0 : MouseIdle + dt;
        Mouse = pos;
        MouseInView = inside;
        Wheel = Math.Sign(_m.ScrollWheelValue - _pm.ScrollWheelValue);
        AnyKeyPressed = _k.GetPressedKeyCount() > 0 && _pk.GetPressedKeyCount() == 0;
        bool touched = _k.GetPressedKeyCount() > 0 || _m.Position != _pm.Position || _m.LeftButton == ButtonState.Pressed
            || _m.RightButton == ButtonState.Pressed || Wheel != 0 || (_g.IsConnected && _g != _pg);
        Idle = touched ? 0 : Idle + dt;
        _typed.Clear();
        lock (_typing)
        {
            if (active) _typed.AddRange(_typing);
            _typing.Clear();
        }
    }

    public bool Down(Keys k) => _k.IsKeyDown(k);
    public bool Pressed(Keys k) => _k.IsKeyDown(k) && !_pk.IsKeyDown(k);
    public bool PadDown(Buttons b) => _g.IsConnected && _g.IsButtonDown(b);
    public bool PadPressed(Buttons b) => _g.IsConnected && _g.IsButtonDown(b) && !_pg.IsButtonDown(b);

    public bool LeftPressed => _m.LeftButton == ButtonState.Pressed && _pm.LeftButton == ButtonState.Released;
    public bool LeftDown => _m.LeftButton == ButtonState.Pressed;
    public bool RightPressed => _m.RightButton == ButtonState.Pressed && _pm.RightButton == ButtonState.Released;
    public bool RightDown => _m.RightButton == ButtonState.Pressed;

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
            if (_g.IsConnected)
            {
                var stick = _g.ThumbSticks.Left;
                if (stick.LengthSquared() > 0.09f) v += new Vector2(stick.X, -stick.Y);
                if (_g.DPad.Left == ButtonState.Pressed) v.X -= 1;
                if (_g.DPad.Right == ButtonState.Pressed) v.X += 1;
                if (_g.DPad.Up == ButtonState.Pressed) v.Y -= 1;
                if (_g.DPad.Down == ButtonState.Pressed) v.Y += 1;
            }
            if (v.LengthSquared() > 1) v.Normalize();
            return v;
        }
    }

    // Menu navigation
    public bool MenuUp => Pressed(Keys.W) || Pressed(Keys.Up) || PadPressed(Buttons.DPadUp) || PadPressed(Buttons.LeftThumbstickUp);
    public bool MenuDown => Pressed(Keys.S) || Pressed(Keys.Down) || PadPressed(Buttons.DPadDown) || PadPressed(Buttons.LeftThumbstickDown);
    public bool MenuLeft => Pressed(Keys.A) || Pressed(Keys.Left) || PadPressed(Buttons.DPadLeft);
    public bool MenuRight => Pressed(Keys.D) || Pressed(Keys.Right) || PadPressed(Buttons.DPadRight);
    public bool Confirm => Pressed(Keys.Enter) || Pressed(Keys.Space) || PadPressed(Buttons.A);
    public bool Cancel => Pressed(Keys.Escape) || PadPressed(Buttons.B) || PadPressed(Buttons.Start);

    // In-game actions
    public bool UseHeld => Down(Keys.C) || PadDown(Buttons.X);
    public bool UsePressed => Pressed(Keys.C) || PadPressed(Buttons.X);
    public bool JumpPressed => Pressed(Keys.Space) || PadPressed(Buttons.Y);
    public bool JumpHeld => Down(Keys.Space) || PadDown(Buttons.Y);
    /// <summary>The dodge roll: Ctrl, or Command on a Mac (the right trigger on a gamepad).</summary>
    public bool RollPressed => Pressed(Keys.LeftControl) || Pressed(Keys.RightControl) || Pressed(Keys.LeftWindows)
        || Pressed(Keys.RightWindows) || PadPressed(Buttons.RightTrigger);
    /// <summary>The super swing: F (pressing the right stick on a gamepad).</summary>
    public bool SpinPressed => Pressed(Keys.F) || PadPressed(Buttons.RightStick);
    /// <summary>Run unless Shift is held (from Settings).</summary>
    public static bool AlwaysRun { get; set; }
    public bool RunHeld => (Shift || PadDown(Buttons.LeftTrigger) || PadDown(Buttons.LeftStick)) != AlwaysRun;
    // The right mouse button isn't here: held, it opens the action wheel instead.
    public bool InteractHeld => Down(Keys.E) || Down(Keys.X) || PadDown(Buttons.A);
    public bool InteractPressed => Pressed(Keys.E) || Pressed(Keys.X) || Pressed(Keys.Enter) || PadPressed(Buttons.A);
    public bool PausePressed => Pressed(Keys.Escape) || PadPressed(Buttons.Start);
    public bool BackpackPressed => Pressed(Keys.Tab) || Pressed(Keys.I) || PadPressed(Buttons.Back);
    public bool NextSlot => PadPressed(Buttons.RightShoulder);
    public bool PrevSlot => Pressed(Keys.Q) || PadPressed(Buttons.LeftShoulder);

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
