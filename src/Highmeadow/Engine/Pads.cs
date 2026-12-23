using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Engine;

/// <summary>The buttons of a controller, by where they sit on an Xbox one.</summary>
public enum Pb { A, B, X, Y, LB, RB, LT, RT, Back, Start, LS, RS, Up, Down, Left, Right }

/// <summary>Whose names and signs the buttons go by.</summary>
public enum PadKind { Xbox, PlayStation, Nintendo, Other }

/// <summary>What a controller's buttons and sticks are doing. Down is positive on the sticks, as on the screen.</summary>
public struct PadState
{
    public uint Held;
    public Vector2 Left, Right;

    public readonly bool Has(Pb b) => (Held & (1u << (int)b)) != 0;
    public void Set(Pb b, bool on) { if (on) Held |= 1u << (int)b; }
    /// <summary>Somebody is doing something with it.</summary>
    public readonly bool Touched => Held != 0 || Left.LengthSquared() > 0.25f || Right.LengthSquared() > 0.25f;
}

/// <summary>
/// Every controller that's plugged in or paired: Xbox, PlayStation and Switch ones and the few hundred others the system
/// knows the buttons of, and any other joystick or old pad with a sensible guess at which button is which. Whichever was
/// touched last is the one that plays. Shakes it, too.
/// </summary>
public static class Pads
{
    /// <summary>Which pictures to show: 0 to go by the controller, or one more than the <see cref="PadKind"/>.</summary>
    public static int Pictures;
    /// <summary>How strongly it shakes, 0 to 1, and how far a stick may rest from its middle.</summary>
    public static float Strength = 0.7f, DeadZone = 0.18f;

    static PadKind _kind;
    /// <summary>Whose signs to show on the buttons.</summary>
    public static PadKind Kind => Pictures > 0 ? (PadKind)Math.Min(Pictures - 1, 3) : _kind;

    /// <summary>What the controller calls itself, or empty while there's none.</summary>
    public static string Name { get; private set; } = "";
    public static bool Connected => _active >= 0 || _pretend;

    /// <summary>The controller was the last thing touched, rather than the keys or the mouse: the game shows its buttons.</summary>
    public static bool InUse { get; set; }

    /// <summary>Its right stick has a pointer out over the page.</summary>
    public static bool Pointing { get; set; }

    /// <summary>One was plugged in, or the one that was playing is gone, since this was last asked.</summary>
    static bool _came, _lost;
    public static bool Came() { bool c = _came; _came = false; return c; }
    public static bool Lost() { bool l = _lost; _lost = false; return l; }

    /// <summary>It has no sticks: the cross walks.</summary>
    public static bool Stickless { get; private set; }

    const int Joys = 100;   // what isn't known as a gamepad is numbered from here
    static int _active = -1;
    static bool _pretend;
    static float _lookT;
    static readonly bool[] Here = new bool[16], JoyHere = new bool[16];
    static readonly Dictionary<int, bool[]> AtRest = new();

    /// <summary>For looks at the game: as if this controller were the one that's used.</summary>
    public static void Pretend(PadKind kind)
    {
        (_pretend, _kind, InUse) = (true, kind, true);
        Name = kind switch { PadKind.Xbox => "Xbox Wireless Controller", PadKind.PlayStation => "DualSense Wireless Controller", PadKind.Nintendo => "Nintendo Switch Pro Controller", _ => "Gamepad" };
    }

    /// <summary>For the self-play: as if it had been pulled out.</summary>
    public static void DropOut() => (_lost, _pretend) = (true, false);

    public static PadKind KindOf(string name, string id)
    {
        string n = name.ToLowerInvariant(), hex = id.Replace("-", "").ToLowerInvariant();
        bool Any(params string[] w) => w.Any(x => n.Contains(x));
        if (Any("xbox", "x-box", "xinput", "x360", "microsoft")) return PadKind.Xbox;
        if (Any("playstation", "dualshock", "dualsense", "sony", "ps1", "ps2", "ps3", "ps4", "ps5", "psx") || n == "wireless controller") return PadKind.PlayStation;
        if (Any("nintendo", "switch", "joy-con", "joycon", "joy con", "pro controller", "snes", "wii", "gamecube")) return PadKind.Nintendo;
        // Whose it is stands in the number of the maker, either way round.
        string maker = hex.Length >= 12 ? hex.Substring(8, 4) : "";
        return maker switch
        {
            "054c" or "4c05" => PadKind.PlayStation,
            "057e" or "7e05" => PadKind.Nintendo,
            "045e" or "5e04" => PadKind.Xbox,
            _ when Any("logitech", "steam", "8bitdo", "razer", "f310", "f510", "f710", "controller") => PadKind.Xbox,
            _ => PadKind.Other,
        };
    }

    // ───────────────────────── Reading them ─────────────────────────

    /// <summary>What the one that's used is doing now.</summary>
    public static PadState Read(float dt)
    {
        if (_pretend) return default;
        // What's there is only looked at now and then: it means asking the system.
        bool look = (_lookT -= dt) <= 0;
        if (look) _lookT = 0.7f;
        PadState now = default, best = default;
        int touched = -1;
        for (int i = 0; i < Math.Min(Here.Length, GamePad.MaximumGamePadCount); i++)
        {
            if (!look && !Here[i]) continue;
            var g = GamePad.GetState(i, GamePadDeadZone.None);
            if (g.IsConnected != Here[i])
            {
                Here[i] = g.IsConnected;
                if (Here[i]) { _came = true; if (_active < 0) Take(i); }
                else if (_active == i) Gone();
            }
            if (!g.IsConnected) continue;
            var s = From(g);
            if (i == _active) now = s;
            else if (s.Touched) (touched, best) = (i, s);
        }
        int joys = Joystick.IsSupported ? Math.Min(JoyHere.Length - 1, Joystick.LastConnectedIndex) : -1;
        for (int i = 0; i < JoyHere.Length; i++)
        {
            if (look)
            {
                bool here = i <= joys && Joystick.GetCapabilities(i) is { IsConnected: true, IsGamepad: false } caps && caps.ButtonCount >= 2;
                if (here != JoyHere[i])
                {
                    JoyHere[i] = here;
                    if (here) { _came = true; AtRest.Remove(i); if (_active < 0) Take(Joys + i); }
                    else if (_active == Joys + i) Gone();
                }
            }
            if (!JoyHere[i]) continue;
            var s = From(i, Joystick.GetState(i));
            if (_active == Joys + i) now = s;
            else if (s.Touched) (touched, best) = (Joys + i, s);
        }
        if (touched >= 0 && !now.Touched) { Take(touched); now = best; }
        return now;
    }

    static void Take(int which)
    {
        if (_active >= 0 && _active < Joys) Buzz(_active, 0, 0);
        _active = which;
        string id;
        if (which < Joys)
        {
            var c = GamePad.GetCapabilities(which);
            (Name, id) = (c.DisplayName ?? "", c.Identifier ?? "");
            Stickless = !c.HasLeftXThumbStick;
        }
        else
        {
            var c = Joystick.GetCapabilities(which - Joys);
            (Name, id) = (c.DisplayName ?? "", c.Identifier ?? "");
            Stickless = c.AxisCount < 2;
        }
        _kind = KindOf(Name, id);
        if (Name.Length == 0) Name = "Controller";
    }

    static void Gone()
    {
        (_active, _lost, Name) = (-1, InUse, "");
        InUse = false;
        for (int i = 0; i < Here.Length; i++) if (Here[i]) { Take(i); return; }
        for (int i = 0; i < JoyHere.Length; i++) if (JoyHere[i]) { Take(Joys + i); return; }
    }

    static PadState From(GamePadState g)
    {
        var s = new PadState { Left = Round(g.ThumbSticks.Left.X, -g.ThumbSticks.Left.Y), Right = Round(g.ThumbSticks.Right.X, -g.ThumbSticks.Right.Y) };
        s.Set(Pb.A, g.Buttons.A == ButtonState.Pressed);
        s.Set(Pb.B, g.Buttons.B == ButtonState.Pressed);
        s.Set(Pb.X, g.Buttons.X == ButtonState.Pressed);
        s.Set(Pb.Y, g.Buttons.Y == ButtonState.Pressed);
        s.Set(Pb.LB, g.Buttons.LeftShoulder == ButtonState.Pressed);
        s.Set(Pb.RB, g.Buttons.RightShoulder == ButtonState.Pressed);
        s.Set(Pb.LT, g.Triggers.Left > 0.35f);
        s.Set(Pb.RT, g.Triggers.Right > 0.35f);
        s.Set(Pb.Back, g.Buttons.Back == ButtonState.Pressed);
        s.Set(Pb.Start, g.Buttons.Start == ButtonState.Pressed);
        s.Set(Pb.LS, g.Buttons.LeftStick == ButtonState.Pressed);
        s.Set(Pb.RS, g.Buttons.RightStick == ButtonState.Pressed);
        s.Set(Pb.Up, g.DPad.Up == ButtonState.Pressed);
        s.Set(Pb.Down, g.DPad.Down == ButtonState.Pressed);
        s.Set(Pb.Left, g.DPad.Left == ButtonState.Pressed);
        s.Set(Pb.Right, g.DPad.Right == ButtonState.Pressed);
        return s;
    }

    // The order most pads the system doesn't know have their buttons in.
    static readonly Pb[] Usual = { Pb.X, Pb.A, Pb.B, Pb.Y, Pb.LB, Pb.RB, Pb.LT, Pb.RT, Pb.Back, Pb.Start, Pb.LS, Pb.RS };

    static PadState From(int which, JoystickState j)
    {
        var s = new PadState();
        if (!j.IsConnected) return s;
        for (int i = 0; i < j.Buttons.Length && i < Usual.Length; i++) s.Set(Usual[i], j.Buttons[i] == ButtonState.Pressed);
        foreach (var h in j.Hats)
        {
            s.Set(Pb.Up, h.Up == ButtonState.Pressed);
            s.Set(Pb.Down, h.Down == ButtonState.Pressed);
            s.Set(Pb.Left, h.Left == ButtonState.Pressed);
            s.Set(Pb.Right, h.Right == ButtonState.Pressed);
        }
        // An axis that lies at one end while nobody touches it is a trigger, not half a stick.
        if (!AtRest.TryGetValue(which, out var trigger) || trigger.Length != j.Axes.Length)
            AtRest[which] = trigger = j.Axes.Select(a => Math.Abs(a) > 29000).ToArray();
        float Axis(int i) => i < j.Axes.Length && !trigger[i] ? j.Axes[i] / 32768f : 0;
        s.Left = Round(Axis(0), Axis(1));
        s.Right = j.Axes.Length >= 6 ? Round(Axis(2), Axis(5)) : j.Axes.Length >= 4 ? Round(Axis(2), Axis(3)) : Vector2.Zero;
        return s;
    }

    /// <summary>Nothing while the stick rests near its middle, and from there evenly up to 1.</summary>
    static Vector2 Round(float x, float y)
    {
        var v = new Vector2(x, y);
        float len = v.Length();
        if (len <= DeadZone) return Vector2.Zero;
        return v / len * Math.Min(1, (len - DeadZone) / Math.Max(0.1f, 0.96f - DeadZone));
    }

    // ───────────────────────── Shaking ─────────────────────────

    static float _low, _high, _time, _all, _sentLow, _sentHigh;

    /// <summary>Shakes the controller: the heavy side and the light one (0 to 1), dying away over this many seconds.</summary>
    public static void Rumble(float low, float high, float seconds)
    {
        if (!InUse || Strength <= 0) return;
        float k = _all > 0 ? Math.Max(0, _time / _all) : 0;
        if (low < _low * k && high <= _high * k) return;   // something stronger is still going on
        (_low, _high, _time, _all) = (Math.Max(low, _low * k), Math.Max(high, _high * k), seconds, seconds);
    }

    /// <summary>What it was last told to do (for the self-play).</summary>
    public static float Shaking => _time > 0 ? Math.Max(_low, _high) : 0;

    /// <summary>Every frame: what it was told dies away.</summary>
    public static void Shake(float dt)
    {
        _time = Math.Max(0, _time - dt);
        float k = _all > 0 ? _time / _all * Strength : 0, low = MathF.Round(Math.Min(1, _low * k), 2), high = MathF.Round(Math.Min(1, _high * k), 2);
        if (!InUse) low = high = 0;
        if (low == _sentLow && high == _sentHigh || _active < 0 || _active >= Joys) return;
        (_sentLow, _sentHigh) = (low, high);
        Buzz(_active, low, high);
    }

    static void Buzz(int which, float low, float high)
    {
        try { GamePad.SetVibration(which, low, high); }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or NotImplementedException) { Strength = 0; }
    }

    /// <summary>Lets go of it: when the game closes, or another window is in front.</summary>
    public static void Still()
    {
        _time = 0;
        if (_active >= 0 && _active < Joys && (_sentLow > 0 || _sentHigh > 0)) Buzz(_active, 0, 0);
        _sentLow = _sentHigh = 0;
    }
}
