using System.Text.RegularExpressions;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Engine;

/// <summary>What a button of the controller does out in the valley.</summary>
public enum PadAct
{
    None, Interact, Use, Jump, Roll, Spin, Run, RunOn, PrevItem, NextItem, Backpack, Pause, Actions, Pages,
    Torch, SetTorch, Drop, Quests, LevelUps, Songs, Friends, Chat, Voice, Mute, Tips,
}

/// <summary>
/// What the buttons do on a page: each stands for the key that does it there. A is always Enter and B Esc; the cross and
/// the left stick go from one thing to the next, and the right stick moves the pointer.
/// </summary>
public sealed record PadPage(Keys LB = Keys.Q, Keys RB = Keys.R, Keys LT = Keys.None, Keys RT = Keys.None, Keys X = Keys.None, Keys Y = Keys.None,
    Keys Back = Keys.None, Keys LS = Keys.PageUp, Keys RS = Keys.PageDown)
{
    public static readonly PadPage Menu = new();

    /// <summary>What's typed here: the board of letters comes up by itself, or only for this button.</summary>
    public Pb? BoardOn { get; init; }
    /// <summary>There's nothing here but the typing: closing the board leaves the page too.</summary>
    public bool OnlyTyping { get; init; }
    /// <summary>The right stick does something of its own here, instead of moving the pointer.</summary>
    public bool NoPointer { get; init; }
    /// <summary>So many pixels from the bottom of the view are kept clear of the board.</summary>
    public int BoardLift { get; init; }
    /// <summary>What every button stands for here, in the order of <see cref="Pb"/>, instead of all that: an instrument. The left stick still walks.</summary>
    public Keys[]? Own { get; init; }

    public Keys Key(Pb b) => Own != null ? Own[(int)b] : b switch
    {
        Pb.A => Keys.Enter, Pb.B or Pb.Start => Keys.Escape, Pb.X => X, Pb.Y => Y, Pb.LB => LB, Pb.RB => RB, Pb.LT => LT, Pb.RT => RT,
        Pb.Back => Back, Pb.LS => LS, Pb.RS => RS, Pb.Up => Keys.Up, Pb.Down => Keys.Down, Pb.Left => Keys.Left, _ => Keys.Right,
    };
}

/// <summary>
/// Which button does what, and which button to show where the game names a key: every key cap that's drawn and every line
/// that says "press E" asks here while a controller is used.
/// </summary>
public static class PadMap
{
    /// <summary>Keys no keyboard has any more: they stand for what only a controller has a button for.</summary>
    public const Keys NextKey = Keys.F13, ActionsKey = Keys.F14, PagesKey = Keys.F15, TorchKey = Keys.F16, ChatKey = Keys.F17, RunKey = Keys.F18, HalfKey = Keys.F19;

    public static readonly (PadAct Act, string Name, Keys Key)[] Acts =
    {
        (PadAct.None, "Nothing", Keys.None),
        (PadAct.Interact, "Talk, open, harvest", Keys.E),
        (PadAct.Use, "Use tool or item", Keys.C),
        (PadAct.Jump, "Jump", Keys.Space),
        (PadAct.Roll, "Dodge roll", Keys.LeftControl),
        (PadAct.Spin, "Superpower (tilt: which)", Keys.F),
        (PadAct.Run, "Run (hold)", Keys.LeftShift),
        (PadAct.RunOn, "Run on and off", RunKey),
        (PadAct.PrevItem, "Item to the left", Keys.Q),
        (PadAct.NextItem, "Item to the right", NextKey),
        (PadAct.Backpack, "Backpack", Keys.Tab),
        (PadAct.Pause, "Pause menu", Keys.Escape),
        (PadAct.Actions, "Action wheel", ActionsKey),
        (PadAct.Pages, "Wheel of pages", PagesKey),
        (PadAct.Torch, "Torch up or down", TorchKey),
        (PadAct.SetTorch, "Set a torch", Keys.G),
        (PadAct.Drop, "Drop an item", Keys.Z),
        (PadAct.Quests, "Quests", Keys.L),
        (PadAct.LevelUps, "Level-up tree", Keys.K),
        (PadAct.Songs, "Songs", Keys.J),
        (PadAct.Friends, "Friends", Keys.O),
        (PadAct.Chat, "Chat", ChatKey),
        (PadAct.Voice, "Speak (hold)", Keys.V),
        (PadAct.Mute, "Microphone on, off", Keys.N),
        (PadAct.Tips, "Show the tips", Keys.H),
    };

    public static readonly PadAct[] Usual =
    {
        PadAct.Interact, PadAct.Roll, PadAct.Use, PadAct.Jump, PadAct.PrevItem, PadAct.NextItem, PadAct.Run, PadAct.Use,
        PadAct.Backpack, PadAct.Pause, PadAct.RunOn, PadAct.Spin, PadAct.Actions, PadAct.Pages, PadAct.Torch, PadAct.Quests,
    };

    /// <summary>What each button does now, in the order of <see cref="Pb"/>.</summary>
    public static readonly PadAct[] World = Usual.ToArray();

    /// <summary>The cross walks, like the left stick (and does nothing else).</summary>
    public static bool CrossWalks;
    public static bool Walks => CrossWalks || Pads.Stickless;

    /// <summary>Takes the player's own layout, as it's kept in the settings; what's missing stays as usual.</summary>
    public static void Take(IReadOnlyList<int> kept)
    {
        for (int i = 0; i < World.Length; i++)
            World[i] = i < kept.Count && Enum.IsDefined((PadAct)kept[i]) ? (PadAct)kept[i] : Usual[i];
    }

    public static Keys Key(PadAct act) => Acts[(int)act].Key;
    public static string Name(PadAct act) => Acts[(int)act].Name;

    /// <summary>What the page that's open now makes of the buttons; null out in the valley.</summary>
    public static PadPage? Page { get; set; }

    /// <summary>While something that belongs to the valley is drawn under an open page.</summary>
    public static bool InValley { get; set; }

    /// <summary>There's a field for text on the page: A brings up the letters for it, and Start is done with it.</summary>
    public static bool Typing { get; set; }

    /// <summary>What has no button of its own is on the wheel of pages.</summary>
    static readonly Keys[] OnTheWheel = { Keys.L, Keys.K, Keys.P, Keys.J, Keys.O, Keys.G, Keys.Z, Keys.H, Keys.N };

    // ───────────────────────── From a key to its button ─────────────────────────

    /// <summary>More than one button's sign: the sticks and the whole cross.</summary>
    public const int LeftStick = 16, RightStick = 17, Cross = 18, CrossSide = 19, CrossUp = 20, Signs = 21;

    static int OnPage(PadPage p, Keys k)
    {
        if (k == Keys.None) return -1;
        // The face buttons first: those are nearest to the thumb.
        foreach (var b in new[] { Pb.A, Pb.B, Pb.X, Pb.Y, Pb.LB, Pb.RB, Pb.LT, Pb.RT, Pb.Back, Pb.LS, Pb.RS })
            if (p.Key(b) == k) return (int)b;
        return -1;
    }

    static int InWorld(Keys k)
    {
        for (int i = 0; i < World.Length; i++) if (k != Keys.None && Key(World[i]) == k && !(Walks && i >= (int)Pb.Up)) return i;
        return Array.IndexOf(OnTheWheel, k) >= 0 ? InWorld(PagesKey) : -1;
    }

    static Keys KeyNamed(string name) => name switch
    {
        "Esc" => Keys.Escape, "Del" => Keys.Delete, "PgUp" => Keys.PageUp, "PgDn" => Keys.PageDown, "Shift" => Keys.LeftShift,
        "RMB" => ActionsKey, "/" => Keys.OemQuestion, "T" => TorchKey, "Ctrl" => Keys.LeftControl, "Pages" => PagesKey, "Half" => HalfKey,
        _ => Enum.TryParse<Keys>(name, out var k) ? k : Keys.None,
    };

    static readonly Dictionary<(string, PadPage?), int[]?> Found = new();
    static int _foundFor = -1;

    /// <summary>The signs of the buttons that do what this key (or these) does now, or null if none does.</summary>
    public static int[]? SignsOf(string key)
    {
        int now = HashCode.Combine(Walks, Pads.Kind, Typing, Input.SwapYes);
        foreach (var a in World) now = HashCode.Combine(now, a);
        if (now != _foundFor) { Found.Clear(); _foundFor = now; }
        var page = InValley ? null : Page;
        if (Found.TryGetValue((key, page), out var known)) return known;
        var signs = Look(key, page);
        if (page != null && Input.SwapYes && signs != null)
            for (int i = 0; i < signs.Length; i++) signs[i] = signs[i] is (int)Pb.A or (int)Pb.B ? (int)Swapped((Pb)signs[i]) : signs[i];
        return Found[(key, page)] = signs;
    }

    /// <summary>The button that says yes on pages, and the one that goes back: some like them the other way round.</summary>
    public static Pb Yes => Swapped(Pb.A);
    public static Pb Back => Swapped(Pb.B);
    public static Pb Swapped(Pb b) => !Input.SwapYes ? b : b == Pb.A ? Pb.B : b == Pb.B ? Pb.A : b;

    static int[]? Look(string key, PadPage? page)
    {
        switch (key)
        {
            case "WASD": return new[] { LeftStick };
            case "Aim": return new[] { RightStick };
            case "Enter" when Typing && page is { BoardOn: null }: return new[] { (int)Pb.Start };
            case "1-0": return Both(InWorld(Keys.Q), InWorld(NextKey));
            case "◄►" or "Left Right": return new[] { CrossSide };
            case "Up Down": return new[] { CrossUp };
            case "Arrows": return new[] { Cross };
            case "A/D" when page != null: return new[] { CrossSide };
            case "Right / Shift": return page != null ? One(OnPage(page, Keys.LeftShift)) : null;
            case "/ Esc": return new[] { (int)Pb.B };
            case "Type": return page?.BoardOn is { } t ? new[] { (int)t } : new[] { (int)Pb.A };
            case "Tab" when page != null && OnPage(page, Keys.Tab) < 0: return new[] { CrossUp };
        }
        var parts = key.Split(' ', '/').Where(p => p.Length > 0).ToArray();
        if (parts.Length == 0) return null;
        var all = new List<int>();
        foreach (var part in parts)
        {
            int at = -1;
            if (page != null)
            {
                // By itself E is the button that says yes; beside Q it turns the pages.
                if (part is "Click" or "Enter" || part is "E" or "Space" && parts.Length == 1) at = (int)Pb.A;
                else at = OnPage(page, KeyNamed(part));
                if (at < 0 && part is "L" or "K") at = (int)Pb.B;   // (the key that opened the page closes it, too)
            }
            if (at < 0) at = InWorld(part == "T" && page != null ? Keys.None : KeyNamed(part));
            if (at < 0) return null;
            all.Add(at);
        }
        return all.ToArray();
    }

    static int[]? One(int a) => a < 0 ? null : new[] { a };
    static int[]? Both(int a, int b) => a < 0 ? One(b) : b < 0 ? One(a) : new[] { a, b };

    // ───────────────────────── In words ─────────────────────────

    static readonly string[][] Names =
    {
        new[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "View", "Menu", "the left stick", "the right stick", "up", "down", "left", "right" },
        new[] { "Cross", "Circle", "Square", "Triangle", "L1", "R1", "L2", "R2", "Create", "Options", "L3", "R3", "up", "down", "left", "right" },
        new[] { "A", "B", "X", "Y", "L", "R", "ZL", "ZR", "Minus", "Plus", "the left stick", "the right stick", "up", "down", "left", "right" },
        new[] { "A", "B", "X", "Y", "L1", "R1", "L2", "R2", "Select", "Start", "the left stick", "the right stick", "up", "down", "left", "right" },
    };

    public static string Said(Pb b) => Names[(int)Pads.Kind][(int)b] is var n && b >= Pb.Up ? n + " on the cross" : n;

    /// <summary>This key by name, or the button that does the same out in the valley while a controller is used.</summary>
    public static string KeyOr(string key) => Pads.InUse && SaidFor(key) is { } b ? b : key;

    /// <summary>What the button for this key out in the valley is called, or null.</summary>
    static string? SaidFor(string key) => InWorld(KeyNamed(key)) is >= 0 and var b ? Said((Pb)b) : null;

    static readonly Regex Asked = new(@"\b([Pp]ress|[Hh]old|[Pp]ressing|[Hh]olding) (E or C|C or E|E|C|F|K|L|H|T|J|O|N|V|G|Z|Q|Space|Shift|Tab|Esc|Enter)\b(?!')", RegexOptions.Compiled);
    static readonly Regex HoldRight = new(@"\b([Hh]old) (right click|the right mouse button)\b", RegexOptions.Compiled);

    /// <summary>A line that names keys, with the names of the buttons in their place while a controller is used.</summary>
    public static string Words(string text)
    {
        if (!Pads.InUse || text.Length < 5) return text;
        text = Asked.Replace(text, m =>
        {
            string k = m.Groups[2].Value;
            string? to = k is "E or C" or "C or E" ? SaidFor("C") : k == "Enter" ? Said(Yes) : SaidFor(k);
            return to == null ? m.Value : $"{m.Groups[1].Value} {to}";
        });
        text = HoldRight.Replace(text, m => SaidFor("RMB") is { } a ? $"{(m.Groups[1].Value[0] == 'H' ? "Press" : "press")} {a}" : m.Value);
        text = text.Replace("; G sets one down", "; the wheel of pages sets one down").Replace("Press F in the backpack", $"Press {Said(Pb.Y)} in the backpack")
            .Replace("(hold Space falling)", $"(hold {SaidFor("Space") ?? "Space"} falling)");
        if (text.Contains("Ctrl or Command") && SaidFor("Ctrl") is { } roll) text = text.Replace("Ctrl or Command", roll);
        if (text.Contains("Esc ")) text = text.Replace("Esc ", Said(Back) + " ");
        return text;
    }
}
