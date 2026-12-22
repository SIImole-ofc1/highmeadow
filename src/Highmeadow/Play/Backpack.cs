using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The backpack (Tab): every slot, crafting, building, clothes and the journey book, drawn as a leather pack with a
/// flap, buckles and side pockets. Also shows a chest's contents above the bag when one is opened.
/// </summary>
public sealed partial class Backpack
{
    public enum Tab { Bag, Craft, Decor, Build, Clothes, Journey, People }

    const int Pitch = 20, SlotSize = 18, Cols = Inventory.HotbarSize;
    const int W = Cols * Pitch + 40, H = 262;
    const int ListRows = 8;

    static readonly string[] TabNames = { "Bag", "Craft", "Decor", "Build", "Clothes", "Journey", "People" };
    const int TabCount = 7;
    static readonly string[] TabIcons = { "chest", "workbench", "planter", "fence", "tunic_green", "journey_book", "" };
    static readonly Color Leather = Hex(0x7A4A2A), LeatherDark = Hex(0x5A341C), LeatherLight = Hex(0x9A6238), LeatherDeep = Hex(0x3E2414);
    static readonly Color Stitch = Hex(0xD9B47A), Lining = Hex(0xE8D6B0), LiningDark = Hex(0xCDB68A), Buckle = Hex(0xD9B04E);

    readonly HighmeadowGame _g;
    Tab _tab;
    ItemStack?[]? _chest;
    ItemStack? _held;
    int _cursor;        // keyboard slot cursor: chest slots first, then the bag
    int _listSel, _listScroll;
    /// <summary>Where the crafting list is drawn, gliding after _listScroll.</summary>
    float _listScrollF;

    /// <summary>The Craft tab's filter: all recipes, or only food, tools, magic, home things or materials.</summary>
    CraftCat _cat = CraftCat.All;
    static readonly string[] CatIcons = { "workbench", "bread", "iron_pickaxe", "spark_wand", "chair", "iron_bar", "wool" };
    static readonly string[] CatNames = { "All recipes", "Food", "Tools", "Magic", "Home", "Materials", "Clothes (at a loom)" };
    const int CatCount = 7;
    ISet<Station> _near = new HashSet<Station> { Station.Hand };
    bool _canBuild;
    float _time;
    string? _hoverText;
    /// <summary>Why the last move was refused (a summoning item kept out of a chest or the trash), shown a moment at the bottom.</summary>
    string? _refused;
    float _refusedT;

    /// <summary>A summoning item stays in the bag: it can't go in a chest, in the trash or on the ground. True if it was refused.</summary>
    bool KeptInBag(ItemStack? st, string where)
    {
        if (st == null || !st.Def.Bound) return false;
        _refused = $"The {st.Def.Name} stays in your bag: it can't go {where}. Lift it up out in the valley to call its boss.";
        _refusedT = 3.5f;
        Sfx("fail", 0.5f);
        return true;
    }
    ItemDef? _tipDef; // the item the mouse rests on, for the tooltip card
    int _tipSlot = -1;
    float _tipT;

    // ───────────────────────── Motion ─────────────────────────
    // The pack springs up when it opens and drops away when it closes; tabs slide; the slots swell
    // under the mouse like a dock; and a stack that's moved glides from where it was to where it went,
    // landing with a little bounce. The stack on the mouse follows it smoothly.
    // Closing: first what's inside fades away in sparkles (FadeOutTime), then the empty pack drops out of sight.
    const float FadeOutTime = 0.13f;
    const float OpenTime = 0.34f, CloseTime = 0.36f, FlightTime = 0.17f, PopTime = 0.2f, TabTime = 0.16f;
    const float MagPeak = 1.6f, MagSpread = 14f;
    const int Hand = -1;
    float _openT = 1, _closeT, _tabT = 1, _keyNav = 99, _sinceOpen = 99;
    int _tabDir;
    Vector2 _heldPos;
    readonly float[] _mag = Enumerable.Repeat(1f, TrashIndex + 1).ToArray();
    readonly float[] _pop = new float[TrashIndex + 1];
    readonly float[] _fresh = new float[TrashIndex + 1]; // newly picked-up things twinkle for a moment when the bag opens
    readonly bool[] _shown = new bool[TrashIndex + 1];   // slots whose picture has faded in since opening (each gets a burst of sparkles)
    readonly ItemStack?[] _trash = new ItemStack?[1];    // the last thing thrown away, until something else is
    readonly List<Sparkle> _sparkles = new();
    readonly Random _rng = new();
    bool _revealed;

    struct Sparkle
    {
        public Vector2 P, V;
        public float Age, Life;
        public Color C;
    }

    /// <summary>Stacks dropped out of the pack (clicked outside it while held): the scene puts them on the ground.</summary>
    public List<ItemStack> Dropped { get; } = new();
    bool _freshArm;
    readonly List<Flight> _flights = new();
    readonly List<int> _drawOrder = new();
    static readonly RasterizerState Clip = new() { ScissorTestEnable = true, CullMode = CullMode.None };
    /// <summary>
    /// How the pack is being drawn just now: moved by its slide up or down (or a tab's slide sideways), and cut
    /// to the lining while a tab slides in. The lists that clip themselves keep to it, so they move with the pack.
    /// </summary>
    Matrix _xf = Matrix.Identity;
    Rectangle? _within;

    sealed class Flight
    {
        public string Id = "";
        public Vector2 From;
        public int To;       // the slot it lands in
        public bool Hide;    // the slot was empty (or held something else), so it shows nothing until this lands
        public float T;
    }

    // For screenshots: a click on a slot, or closing, a moment after opening.
    (float At, int Slot, bool Shift)? _devMove;
    float _devCloseAt = -1;

    /// <summary>For screenshots: after a moment, click a bag slot (index into the bag), shift-clicking if asked.</summary>
    public void DevMove(float at, int bagSlot, bool shift) => _devMove = (at, Inventory.ChestSize + bagSlot, shift);

    /// <summary>For screenshots: close the pack after a moment.</summary>
    public void DevClose(float at) => _devCloseAt = at;

    /// <summary>True while the pack is still dropping out of sight after closing.</summary>
    public bool Closing => _closeT > 0;

    /// <summary>Runs the closing drop on while the scene has moved on.</summary>
    public void Settle(float dt)
    {
        _closeT = Math.Max(0, _closeT - dt);
        UpdateSparkles(dt);
    }

    /// <summary>Seconds since closing began.</summary>
    float ClosedFor => CloseTime - _closeT;

    /// <summary>Starts the close: the contents go out in a puff of sparkles, then the pack drops.</summary>
    void BeginClose()
    {
        _closeT = CloseTime;
        foreach (int i in AllSlots())
        {
            if (!Shown(i)) continue;
            var r = SlotRect(i);
            Burst(new Vector2(r.Center.X, r.Center.Y), 2, Hex(0xFFF1B8));
        }
        if (_tab != Tab.Bag)
        {
            var r = Inside;
            for (int i = 0; i < 22; i++)
                Burst(new Vector2(r.X + 8 + (float)_rng.NextDouble() * (r.Width - 16), r.Y + 8 + (float)_rng.NextDouble() * (r.Height - 40)), 1, Hex(0xFFF1B8));
        }
    }

    /// <summary>Set when the farmer picked a building to place; the scene takes it from here.</summary>
    public Blueprint? ChosenBlueprint { get; private set; }

    public Backpack(HighmeadowGame g) => _g = g;

    public bool ChestOpen => _chest != null;

    Input In => _g.Input;
    void Sfx(string n, float v = 1) => _g.Audio.Play(n, v);

    static Rectangle Box => Ui.Center(W, H);
    static Rectangle Inside => new(Box.X + 14, Box.Y + 50, W - 28, H - 62);

    public void Open(Tab tab, ISet<Station> near, bool canBuild, ItemStack?[]? chest = null)
    {
        _tab = chest != null ? Tab.Bag : tab;
        _chest = chest;
        _freshArm = true;
        _near = near;
        _canBuild = canBuild;
        _held = null;
        _cursor = chest != null ? 0 : Inventory.ChestSize;
        _page = 0;
        _listSel = _listScroll = 0; _listScrollF = 0;
        ChosenBlueprint = null;
        _openT = 0;
        _sinceOpen = 0;
        _closeT = 0;
        _tabT = 1;
        _flights.Clear();
        Array.Fill(_mag, 1f);
        Array.Clear(_pop);
        Array.Clear(_shown);
        _sparkles.Clear();
        _revealed = false;
        Sfx("open", 0.7f);
    }

    // ───────────────────────── Slot layout ─────────────────────────

    int ChestCount => _chest?.Length ?? 0;

    /// <summary>The torch slot's index, after the bag. It shows in the farmer card, so not with a chest open.</summary>
    const int TorchIndex = Inventory.ChestSize + Inventory.MaxSize;

    /// <summary>How many slots the bag has now (it grows with the Deep Pockets perks), and which page of it is showing.</summary>
    int _bagLen = Inventory.Size, _page;

    /// <summary>Two rows of the bag to a page, under the hotbar.</summary>
    const int PageSlots = 2 * Inventory.HotbarSize;

    int Pages => Math.Max(1, (_bagLen - Inventory.HotbarSize + PageSlots - 1) / PageSlots);

    /// <summary>The bag slot (index into the bag) that page p starts at.</summary>
    static int PageStart(int p) => Inventory.HotbarSize + p * PageSlots;

    /// <summary>The trash slot, beside the torch hand.</summary>
    const int TrashIndex = TorchIndex + 1;

    /// <summary>Slot index i: 0..ChestSize-1 are chest slots (when a chest is open), then the bag, then the torch slot.</summary>
    Rectangle SlotRect(int i)
    {
        var inside = Inside;
        if (i == TorchIndex || i == TrashIndex)
        {
            int cardY = SlotRect(Inventory.ChestSize + Inventory.Size - 1).Bottom + 6;
            return new Rectangle(i == TrashIndex ? inside.Right - 12 - SlotSize : inside.X + 60, cardY + 52, SlotSize, SlotSize);
        }
        int x0 = inside.X + (inside.Width - Cols * Pitch) / 2 + 1;
        if (i < Inventory.ChestSize)
        {
            int r = i / Cols, c = i % Cols;
            return new Rectangle(x0 + c * Pitch, inside.Y + 14 + r * Pitch, SlotSize, SlotSize);
        }
        int b = i - Inventory.ChestSize;
        int row = b < Inventory.HotbarSize ? 0 : (b - Inventory.HotbarSize) % PageSlots / Cols + 1, col = b % Cols;
        int top = _chest != null ? inside.Y + 76 : inside.Y + 16;
        // The hotbar row sits a little apart from the rest of the bag.
        int y = top + (row == 0 ? 0 : 11) + row * Pitch;
        return new Rectangle(x0 + col * Pitch, y, SlotSize, SlotSize);
    }

    (ItemStack?[] Slots, int Index) SlotRef(int i, GameState s) =>
        i == TorchIndex ? (s.Inventory.TorchSlot, 0) : i == TrashIndex ? (_trash, 0) : i < Inventory.ChestSize ? (_chest!, i) : (s.Inventory.Slots, i - Inventory.ChestSize);

    IEnumerable<int> AllSlots()
    {
        if (_chest != null)
            for (int i = 0; i < _chest.Length; i++) yield return i;
        for (int i = 0; i < Inventory.HotbarSize; i++) yield return Inventory.ChestSize + i;
        for (int i = PageStart(_page); i < Math.Min(_bagLen, PageStart(_page) + PageSlots); i++) yield return Inventory.ChestSize + i;
        if (_chest == null)
        {
            yield return TorchIndex;
            yield return TrashIndex;
        }
    }

    int SlotUnderMouse()
    {
        foreach (int i in AllSlots())
            if (SlotRect(i).Contains(In.Mouse)) return i;
        return -1;
    }

    /// <summary>The open tab shows its name; the others just their pictures, so they all fit across the top.</summary>
    Rectangle TabRect(int t)
    {
        int x = Box.X + 20;
        for (int i = 0; i < t; i++) x += TabWidth(i) + 4;
        return new(x, Box.Y + 32, TabWidth(t), 15);
    }

    int TabWidth(int t) => (int)_tab == t ? 22 + Ui.Font.Measure(TabNames[t]) : 18;

    // ───────────────────────── Update ─────────────────────────

    /// <summary>Returns false when the backpack closes.</summary>
    public bool Update(float dt, GameState s, List<GameEvent> ev)
    {
        _time += dt;
        _tipT = _tipDef != null ? _tipT + dt : 0;
        Scroller.Ease(ref _listScrollF, _listScroll, dt);
        _openT = Math.Min(1, _openT + dt / OpenTime);
        _sinceOpen += dt;
        _bagLen = s.Inventory.Slots.Length;
        _page = Math.Clamp(_page, 0, Pages - 1);
        _tabT = Math.Min(1, _tabT + dt / TabTime);
        UpdateReveal(dt, s);
        _keyNav += dt;
        for (int i = 0; i < _pop.Length; i++) _pop[i] = Math.Max(0, _pop[i] - dt);
        for (int i = 0; i < _fresh.Length; i++) _fresh[i] = Math.Max(0, _fresh[i] - dt);
        if (_freshArm)
        {
            _freshArm = false;
            Array.Clear(_fresh);
            foreach (int i in AllSlots())
            {
                var (arr, idx) = SlotRef(i, s);
                if (arr[idx] is { } got && Hud.Fresh.Contains(got.Id)) _fresh[i] = Hud.FreshTime;
            }
        }
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            var fl = _flights[i];
            fl.T += dt / FlightTime;
            if (fl.T < 1) continue;
            _pop[fl.To] = PopTime;
            _flights.RemoveAt(i);
        }
        if (_held != null) _heldPos = Vector2.Lerp(_heldPos, HandPos, Math.Min(1, dt * 30));
        Magnify(dt);
        if (_devMove is { } dm && _sinceOpen >= dm.At)
        {
            _devMove = null;
            Move(s, dm.Slot, dm.Shift, half: false);
        }
        if (_devCloseAt >= 0 && _sinceOpen >= _devCloseAt)
        {
            _devCloseAt = -1;
            Close(s);
            return false;
        }
        // A held stack clicked down outside the pack is dropped on the ground.
        if (_held != null && In.LeftPressed && In.MouseInView && !Box.Contains(In.Mouse) && _openT >= 1)
        {
            if (KeptInBag(_held, "on the ground")) return true;
            Dropped.Add(_held);
            Burst(_heldPos, 6, Hex(0xE9D3A6));
            _held = null;
            Sfx("swing", 0.45f);
            return true;
        }
        if (In.Cancel || In.BackpackPressed || (In.RightPressed && !Box.Contains(In.Mouse)))
        {
            Close(s);
            return false;
        }
        if (_chest == null)
        {
            if (In.Pressed(Keys.D1) || In.Pressed(Keys.F1)) SwitchTab(Tab.Bag);
            if (In.Pressed(Keys.D2) || In.Pressed(Keys.F2)) SwitchTab(Tab.Craft);
            if (In.Pressed(Keys.D3) || In.Pressed(Keys.F3)) SwitchTab(Tab.Decor);
            if (In.Pressed(Keys.D4) || In.Pressed(Keys.F4)) SwitchTab(Tab.Build);
            if (In.Pressed(Keys.D5) || In.Pressed(Keys.F5)) SwitchTab(Tab.Clothes);
            if (In.Pressed(Keys.D6) || In.Pressed(Keys.F6)) SwitchTab(Tab.Journey);
            if (In.Pressed(Keys.D7) || In.Pressed(Keys.F7)) SwitchTab(Tab.People);
            if (In.Pressed(Keys.Q) || In.PadPressed(Buttons.LeftShoulder)) SwitchTab((Tab)(((int)_tab + TabCount - 1) % TabCount));
            if (In.Pressed(Keys.E) || In.PadPressed(Buttons.RightShoulder)) SwitchTab((Tab)(((int)_tab + 1) % TabCount));
            for (int t = 0; t < TabCount; t++)
                if (In.LeftPressed && TabRect(t).Contains(In.Mouse)) SwitchTab((Tab)t);
        }

        _hoverText = null;
        _tipDef = null;
        _refusedT = Math.Max(0, _refusedT - dt);
        switch (_tab)
        {
            case Tab.Bag: UpdateBag(s); break;
            case Tab.Craft:
                UpdateCats();
                UpdateCraft(s, ev, CraftList(s));
                break;
            case Tab.Decor: UpdateCraft(s, ev, RecipeDb.Decor); break;
            case Tab.Build: if (UpdateBuild(s)) return false; break;
            case Tab.Clothes: UpdateClothes(s, ev); break;
            case Tab.Journey: UpdateJourney(s, dt); break;
            case Tab.People: UpdatePeople(s, dt); break;
        }
        return true;
    }

    void SwitchTab(Tab t)
    {
        if (_tab == t) return;
        _tabDir = t > _tab ? 1 : -1;
        _tabT = 0;
        _tab = t;
        _listSel = _listScroll = 0; _listScrollF = 0;
        _pageScroll = 0; _pageScrollF = 0;
        Sfx("select", 0.6f);
    }

    public void Close(GameState s)
    {
        ReturnHeld(s);
        Sfx("open", 0.5f);
        BeginClose();
        _flights.Clear();
        Hud.Fresh.Clear();
    }

    void ReturnHeld(GameState s)
    {
        if (_held == null) return;
        int left = Inventory.AddTo(s.Inventory.Slots, _held.Id, _held.Count);
        if (left > 0 && _chest != null && !_held.Def.Bound) left = Inventory.AddTo(_chest, _held.Id, left);
        if (left > 0) s.Shipped.Add(new ItemStack(_held.Id, left)); // nowhere to go: it goes to the bin, not the void
        _held = null;
    }

    /// <summary>The arrows that turn the bag's pages, beside the hotbar's label.</summary>
    Rectangle PageArrow(int dir)
    {
        var inside = Inside;
        int y = SlotRect(Inventory.ChestSize).Y - 11;
        return dir < 0 ? new Rectangle(inside.Right - 66, y, 10, 10) : new Rectangle(inside.Right - 16, y, 10, 10);
    }

    void TurnPage(int dir)
    {
        int to = Math.Clamp(_page + dir, 0, Pages - 1);
        if (to == _page) return;
        _page = to;
        Sfx("page", 0.6f);
        for (int i = PageStart(_page); i < Math.Min(_bagLen, PageStart(_page) + PageSlots); i++) _pop[Inventory.ChestSize + i] = PopTime * 0.6f;
        if (_cursor - Inventory.ChestSize >= Inventory.HotbarSize && _cursor < TorchIndex) _cursor = Inventory.ChestSize + PageStart(_page);
    }

    void UpdateBag(GameState s)
    {
        if (Pages > 1)
        {
            if (In.Pressed(Keys.PageUp) || In.Pressed(Keys.OemOpenBrackets) || In.LeftPressed && PageArrow(-1).Contains(In.Mouse)) TurnPage(-1);
            if (In.Pressed(Keys.PageDown) || In.Pressed(Keys.OemCloseBrackets) || In.LeftPressed && PageArrow(1).Contains(In.Mouse)) TurnPage(1);
        }
        // Keyboard and gamepad move a cursor over the slots.
        var slots = AllSlots().ToList();
        int at = Math.Max(0, slots.IndexOf(_cursor));
        if (In.MenuLeft) at = Math.Max(0, at - 1);
        if (In.MenuRight) at = Math.Min(slots.Count - 1, at + 1);
        if (In.MenuUp) at = Math.Max(0, at - Cols);
        if (In.MenuDown) at = Math.Min(slots.Count - 1, at + Cols);
        if (In.MenuLeft || In.MenuRight || In.MenuUp || In.MenuDown)
        {
            Sfx("select", 0.3f);
            _keyNav = 0;
        }
        _cursor = slots[at];

        int hover = SlotUnderMouse();
        if (hover >= 0 && In.MouseIdle < 0.1f) _cursor = hover;

        bool shift = In.Shift;
        if (In.LeftPressed && hover >= 0) Move(s, hover, shift, half: false);
        else if (In.RightPressed && hover >= 0) Move(s, hover, false, half: true);
        else if (In.Confirm) Move(s, _cursor, shift, half: false);

        var (arr, idx) = SlotRef(_cursor, s);
        if (hover >= 0 && SlotRef(hover, s) is var (harr, hidx) && harr[hidx] is { } under && _held == null)
        {
            _tipDef = under.Def;
            _tipSlot = hover;
        }
        if (_cursor == TrashIndex)
            _hoverText = _trash[0] is { } gone
                ? $"Trash: {gone.Def.Name}" + (gone.Count > 1 ? $" x{gone.Count}" : "") + ". Click to take it back out; anything else put in throws it away for good."
                : "Trash: put something here to throw it away. Until something else goes in, a click takes it back.";
        else if (arr[idx] is { } st)
        {
            _hoverText = Describe(st.Def);
            // Delete throws the stack under the cursor away (into the trash slot, where it can still be fished out).
            if (_chest == null && _cursor != TorchIndex && (In.Pressed(Keys.Delete) || In.Pressed(Keys.Back)))
            {
                if (KeptInBag(st, "in the trash")) return;
                _trash[0] = st;
                arr[idx] = null;
                Sfx("remove", 0.6f);
                Burst(SlotRect(TrashIndex).Center.ToVector2(), 7, Hex(0xB8A07A));
                return;
            }
            // F stars the item for the outer ring of the action wheel.
            if (In.Pressed(Microsoft.Xna.Framework.Input.Keys.F))
                Sfx(s.ToggleFavourite(st.Id) ? (s.Favourites.Contains(st.Id) ? "pet" : "menu") : "fail", 0.5f);
        }
    }

    /// <summary>A click on a slot, with the stacks that moved gliding to where they went.</summary>
    void Move(GameState s, int slot, bool shift, bool half)
    {
        var before = Snapshot(s);
        Click(s, slot, shift, half);
        Animate(before, s);
    }

    Vector2 HandPos => new(In.Mouse.X, In.Mouse.Y);
    Vector2 PlaceOf(int key) => key == Hand ? _heldPos : SlotRect(key).Center.ToVector2();

    /// <summary>What's in every slot (by index) and, last, in the hand.</summary>
    (string? Id, int Count)[] Snapshot(GameState s)
    {
        var snap = new (string? Id, int Count)[TrashIndex + 2];
        foreach (int i in AllSlots())
        {
            var (a, j) = SlotRef(i, s);
            snap[i] = (a[j]?.Id, a[j]?.Count ?? 0);
        }
        snap[^1] = (_held?.Id, _held?.Count ?? 0);
        return snap;
    }

    /// <summary>Works out what went where in a click and sends each moved stack on its way.</summary>
    void Animate((string? Id, int Count)[] before, GameState s)
    {
        var after = Snapshot(s);
        int handKey = after.Length - 1;
        var from = new List<(int Key, string Id)>();
        var to = new List<(int Key, string Id, bool Merge)>();
        for (int k = 0; k < after.Length; k++)
        {
            var (bi, bc) = before[k];
            var (ai, ac) = after[k];
            if (bi == ai)
            {
                if (ai == null) continue;
                if (ac > bc) to.Add((k, ai, true));
                else if (ac < bc) from.Add((k, ai));
            }
            else
            {
                if (bi != null) from.Add((k, bi));
                if (ai != null) to.Add((k, ai, false));
            }
        }
        Vector2? handFrom = null;
        foreach (var d in to)
        {
            int src = -1;
            foreach (var f in from)
                if (f.Id == d.Id && f.Key != d.Key) { src = f.Key; break; }
            if (src < 0) continue;
            var start = PlaceOf(src == handKey ? Hand : src);
            if (d.Key == handKey)
            {
                handFrom = start;
                continue;
            }
            _flights.RemoveAll(f => f.To == d.Key);
            _flights.Add(new Flight { Id = d.Id, From = start, To = d.Key, Hide = !d.Merge });
        }
        // Something new in the hand starts where it was picked up and catches up with the mouse.
        if (handFrom is { } hf && before[handKey].Id != after[handKey].Id) _heldPos = hf;
        else if (_held != null && before[handKey].Id == null) _heldPos = HandPos;
    }

    bool Landing(int slot)
    {
        foreach (var f in _flights)
            if (f.To == slot && f.Hide) return true;
        return false;
    }

    /// <summary>Each slot grows toward its size for this frame: big under the mouse, falling away around it.</summary>
    void Magnify(float dt)
    {
        bool bag = _tab == Tab.Bag && _closeT <= 0;
        bool mouse = bag && In.MouseInView && Inside.Contains(In.Mouse) && In.MouseIdle <= _keyNav;
        float k = Math.Min(1, dt * 18);
        for (int i = 0; i < _mag.Length; i++)
        {
            float target = 1;
            if (bag && Shown(i))
            {
                if (mouse)
                {
                    var c = SlotRect(i).Center;
                    float dx = In.Mouse.X - c.X, dy = In.Mouse.Y - c.Y;
                    target = 1 + (MagPeak - 1) * MathF.Exp(-(dx * dx + dy * dy) / (2 * MagSpread * MagSpread));
                }
                else if (i == _cursor) target = 1.22f;
            }
            _mag[i] += (target - _mag[i]) * k;
            if (MathF.Abs(_mag[i] - target) < 0.002f) _mag[i] = target;
        }
    }

    bool Shown(int i) => i is TorchIndex or TrashIndex ? _chest == null : i < Inventory.ChestSize ? i < ChestCount : true;

    /// <summary>How far a slot's picture has popped in since the pack opened: a ripple from the top left.</summary>
    float Appear(int i)
    {
        var r = SlotRect(i);
        float delay = Arrive + 0.018f * ((r.Y - Inside.Y) / (float)Pitch) + 0.008f * ((r.X - Inside.X) / (float)Pitch);
        float k = Math.Clamp((_sinceOpen - delay) / 0.2f, 0, 1);
        return k >= 1 ? 1 : EaseOutBack(k);
    }

    /// <summary>When the pack has arrived and what's in it starts to show, in seconds after opening.</summary>
    const float Arrive = OpenTime * 0.9f;

    /// <summary>How far the contents have faded in, 0 to 1: nothing shows until the pack is in place.</summary>
    float Reveal => _closeT > 0 ? 1 - Math.Clamp(ClosedFor / FadeOutTime, 0, 1) : Math.Clamp((_sinceOpen - Arrive) / 0.24f, 0, 1);

    /// <summary>Sparkles burst from each slot as its picture fades in, and across the page on the other tabs.</summary>
    void UpdateReveal(float dt, GameState s)
    {
        UpdateSparkles(dt);
        if (_closeT > 0 || _sinceOpen < Arrive) return;
        RevealStep(s);
    }

    void UpdateSparkles(float dt)
    {
        for (int i = _sparkles.Count - 1; i >= 0; i--)
        {
            var p = _sparkles[i];
            p.Age += dt;
            if (p.Age >= p.Life) { _sparkles.RemoveAt(i); continue; }
            p.P += p.V * dt;
            p.V *= MathF.Max(0, 1 - dt * 4);
            p.V.Y -= 14 * dt;
            _sparkles[i] = p;
        }
    }

    void RevealStep(GameState s)
    {
        if (!_revealed)
        {
            _revealed = true;
            if (_tab != Tab.Bag)
            {
                var r = Inside;
                for (int i = 0; i < 26; i++)
                    Burst(new Vector2(r.X + 8 + (float)_rng.NextDouble() * (r.Width - 16), r.Y + 8 + (float)_rng.NextDouble() * (r.Height - 40)), 1, Hex(0xFFF1B8));
            }
        }
        if (_tab != Tab.Bag) return;
        foreach (int i in AllSlots())
        {
            if (_shown[i] || Appear(i) <= 0.05f) continue;
            _shown[i] = true;
            var (arr, idx) = SlotRef(i, s);
            if (arr[idx] != null) Burst(SlotRect(i).Center.ToVector2(), 3, Hex(0xFFF1B8));
        }
    }

    void Burst(Vector2 at, int n, Color c)
    {
        if (_sparkles.Count > 400) return;
        for (int i = 0; i < n; i++)
        {
            float a = (float)(_rng.NextDouble() * Math.PI * 2), sp = 18 + (float)_rng.NextDouble() * 30;
            _sparkles.Add(new Sparkle
            {
                P = at + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 3,
                V = new Vector2(MathF.Cos(a), MathF.Sin(a)) * sp,
                Life = 0.35f + (float)_rng.NextDouble() * 0.3f,
                C = Color.Lerp(c, Color.White, (float)_rng.NextDouble() * 0.6f),
            });
        }
    }

    void DrawSparkles(SpriteBatch sb)
    {
        foreach (var p in _sparkles)
        {
            float k = 1 - p.Age / p.Life;
            int x = (int)MathF.Round(p.P.X), y = (int)MathF.Round(p.P.Y);
            sb.Draw(Gfx.Glow, new Rectangle(x - 3, y - 3, 7, 7), p.C * (0.35f * k));
            if (k > 0.5f)
            {
                sb.Fill(new Rectangle(x - 1, y, 3, 1), p.C * k);
                sb.Fill(new Rectangle(x, y - 1, 1, 3), p.C * k);
            }
            else sb.Fill(new Rectangle(x, y, 1, 1), p.C * (k * 2));
        }
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        float t = k - 1;
        return 1 + c3 * t * t * t + c1 * t * t;
    }

    /// <summary>The pack's spring up on opening and drop on closing, as a transform, and how dark the world behind is.</summary>
    (float Dim, Matrix M) Motion()
    {
        if (_openT >= 1 && _closeT <= 0) return (1, Matrix.Identity);
        var b = Box;
        // Slid only, never scaled: a scaled pixel font breaks up into garbled letters on the way.
        float off, dim;
        if (_closeT > 0)
        {
            // Held still while the contents fade, then dropping away faster and faster.
            float k = Math.Clamp((ClosedFor - FadeOutTime) / (CloseTime - FadeOutTime), 0, 1);
            float e = k * k;
            off = e * (HighmeadowGame.ViewH - b.Y + 16);
            dim = 1 - k;
        }
        else
        {
            // Up from below the bottom of the screen, slowing smoothly into place: never past it,
            // so the top of the pack doesn't leave the screen.
            float t = 1 - _openT;
            float e = 1 - t * t * t * t;
            off = (1 - e) * (HighmeadowGame.ViewH - b.Y + 12);
            dim = Math.Min(1, _openT * 1.6f);
        }
        var m = Matrix.CreateTranslation(0, MathF.Round(off), 0);
        return (dim, m);
    }

    void Click(GameState s, int slot, bool shift, bool half)
    {
        var (arr, idx) = SlotRef(slot, s);
        // The trash: what's held goes in (and whatever was there before is gone for good); with
        // nothing held, the last thing thrown away comes back out.
        if (slot == TrashIndex)
        {
            if (_held != null)
            {
                if (KeptInBag(_held, "in the trash")) return;
                _trash[0] = _held;
                _held = null;
                Sfx("remove", 0.6f);
                Burst(SlotRect(TrashIndex).Center.ToVector2(), 7, Hex(0xB8A07A));
            }
            else if (_trash[0] != null)
            {
                _held = _trash[0];
                _trash[0] = null;
                Sfx("pickup", 0.5f);
            }
            return;
        }
        // Only torches go in the torch slot.
        if (slot == TorchIndex && _held != null && _held.Id != Inventory.TorchId)
        {
            Sfx("fail", 0.5f);
            return;
        }
        if (shift && _held == null && slot == TorchIndex)
        {
            if (Inventory.Transfer(arr, idx, s.Inventory.Slots)) Sfx("pickup", 0.5f);
            return;
        }
        if (shift && _held == null && _chest == null && arr[idx]?.Id == Inventory.TorchId)
        {
            if (s.Inventory.StowTorches(idx) > 0) Sfx("pickup", 0.5f);
            return;
        }
        if (shift && _held == null)
        {
            // Send the stack across: chest <-> bag, or hotbar <-> the rest of the bag.
            bool moved;
            if (_chest != null && slot >= Inventory.ChestSize && KeptInBag(arr[idx], "in a chest")) return;
            if (_chest != null) moved = slot < Inventory.ChestSize ? Inventory.Transfer(arr, idx, s.Inventory.Slots) : Inventory.Transfer(arr, idx, _chest);
            else
            {
                var target = new ItemStack?[idx < Inventory.HotbarSize ? s.Inventory.Slots.Length - Inventory.HotbarSize : Inventory.HotbarSize];
                int offset = idx < Inventory.HotbarSize ? Inventory.HotbarSize : 0;
                Array.Copy(s.Inventory.Slots, offset, target, 0, target.Length);
                moved = Inventory.Transfer(arr, idx, target);
                Array.Copy(target, 0, s.Inventory.Slots, offset, target.Length);
            }
            if (moved) Sfx("pickup", 0.5f);
            return;
        }

        if (_held != null && _chest != null && slot < Inventory.ChestSize && KeptInBag(_held, "in a chest")) return;
        var here = arr[idx];
        if (_held == null)
        {
            if (here == null) return;
            if (half && here.Count > 1)
            {
                // Half a stack needs a free slot to land in later, or it would have nowhere to go.
                if (!AllSlots().Any(i => { var (a, j) = SlotRef(i, s); return a[j] == null; }))
                {
                    Sfx("fail", 0.5f);
                    return;
                }
                int take = (here.Count + 1) / 2;
                _held = new ItemStack(here.Id, take);
                here.Count -= take;
            }
            else
            {
                _held = here;
                arr[idx] = null;
            }
            Sfx("select", 0.6f);
            return;
        }

        if (half)
        {
            // Drop one at a time.
            if (here == null) arr[idx] = new ItemStack(_held.Id, 1);
            else if (here.Id == _held.Id && here.Count < here.Def.MaxStack) here.Count++;
            else return;
            if (--_held.Count <= 0) _held = null;
            Sfx("select", 0.4f);
            return;
        }

        if (here == null)
        {
            arr[idx] = _held;
            _held = null;
        }
        else if (here.Id == _held.Id && here.Count < here.Def.MaxStack)
        {
            int take = Math.Min(_held.Count, here.Def.MaxStack - here.Count);
            here.Count += take;
            _held.Count -= take;
            if (_held.Count <= 0) _held = null;
        }
        else
        {
            arr[idx] = _held;
            _held = here;
        }
        Sfx("select", 0.6f);
    }

    /// <summary>
    /// The tooltip card beside a slot: name, what kind of thing it is, its description, then its numbers
    /// (damage with level-ups, mining power, what it's used for...) and what it sells for.
    /// </summary>
    static void DrawTip(SpriteBatch sb, GameState s, ItemDef d, Rectangle slot, float a)
    {
        var f = Ui.Font;
        const int w = 176;
        var body = f.Wrap(d.Description, w - 12);
        var stats = new List<(string Text, bool First)>();
        foreach (var line in ItemInfo.Stats(d, s)) stats.AddRange(f.Wrap(line, w - 18).Select((t, i) => (t, i == 0)));
        string? price = d.Sellable ? $"Sells for {d.SellPrice}g" : null;
        int h = 6 + 12 + 10 + body.Count * 10 + (stats.Count > 0 ? 4 + stats.Count * 10 : 0) + (price != null ? 12 : 0) + 4;
        int x = slot.Right + 6, y = slot.Y - 4;
        if (x + w > HighmeadowGame.ViewW - 4) x = slot.X - 6 - w;
        y = Math.Clamp(y, 4, HighmeadowGame.ViewH - h - 4);
        var r = new Rectangle(x, y, w, h);
        sb.Fill(new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), Color.Black * (0.3f * a));
        sb.Fill(r, Hex(0x2A1E22) * (0.96f * a));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xF4E4C1) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Color.White * (0.5f * a));
        int ty = r.Y + 5;
        f.Draw(sb, d.Name, new Vector2(r.X + 6, ty), Gfx.TextDark * a);
        ty += 12;
        f.Draw(sb, ItemInfo.Kind(d), new Vector2(r.X + 6, ty), Hex(0x8A6A3A) * a);
        ty += 10;
        foreach (var line in body)
        {
            f.Draw(sb, line, new Vector2(r.X + 6, ty), Gfx.TextMid * a);
            ty += 10;
        }
        if (stats.Count > 0)
        {
            sb.Fill(new Rectangle(r.X + 6, ty + 1, r.Width - 12, 1), Hex(0xC9AE7C) * a);
            ty += 4;
            foreach (var (line, first) in stats)
            {
                if (first) sb.Fill(new Rectangle(r.X + 7, ty + 3, 2, 2), Hex(0xB5452F) * a);
                f.Draw(sb, line, new Vector2(r.X + 12, ty), Hex(0x4A3428) * a);
                ty += 10;
            }
        }
        if (price != null)
        {
            sb.Draw(Sprites.Coin, new Vector2(r.X + 6, ty + 2), Color.White * a);
            f.Draw(sb, price, new Vector2(r.X + 17, ty + 3), Hex(0x8A6A1E) * a);
        }
    }

    static string Describe(ItemDef d)
    {
        string text = $"{d.Name}: {d.Description}";
        if (d.Sellable) text += $" Sells for {d.SellPrice}g.";
        return text;
    }

    // ───────────────────────── Lists (crafting, building) ─────────────────────────

    Rectangle ListRow(int row)
    {
        var inside = Inside;
        return new Rectangle(inside.X + 4, inside.Y + 16 + row * 18, 118, 17);
    }

    int UpdateList(int count)
    {
        if (count == 0) return -1;
        if (In.MenuUp) { _listSel = (_listSel + count - 1) % count; Sfx("select", 0.4f); }
        if (In.MenuDown) { _listSel = (_listSel + 1) % count; Sfx("select", 0.4f); }
        if (In.Wheel != 0) _listScroll = Math.Clamp(_listScroll - In.Wheel, 0, Math.Max(0, count - ListRows));
        else if (In.MenuUp || In.MenuDown)
        {
            if (_listSel < _listScroll) _listScroll = _listSel;
            if (_listSel >= _listScroll + ListRows) _listScroll = _listSel - ListRows + 1;
        }
        for (int row = 0; row < ListRows && _listScroll + row < count; row++)
        {
            if (!ListRow(row).Contains(In.Mouse)) continue;
            if (In.MouseIdle < 0.1f && _listSel != _listScroll + row) { _listSel = _listScroll + row; Sfx("select", 0.4f); }
            if (In.LeftPressed) _listSel = _listScroll + row;
        }
        _listSel = Math.Clamp(_listSel, 0, count - 1);
        return _listSel;
    }

    Rectangle ActionButton => new(Inside.Right - 70, Inside.Bottom - 22, 62, 16);

    bool ActionPressed => In.Confirm || (In.LeftPressed && ActionButton.Contains(In.Mouse)) || In.PadPressed(Buttons.A);

    /// <summary>The Craft tab's filter (the dev views set it).</summary>
    public CraftCat Category { get => _cat; set => _cat = value; }

    IReadOnlyList<Recipe> CraftList(GameState s) => RecipeDb.Of(Known(s, RecipeDb.Crafting), _cat);

    /// <summary>The category chips under the Craft tab's list.</summary>
    static Rectangle CatRect(int i) => new(Inside.X + 4 + i * 18, Inside.Bottom - 22, 17, 18);

    void UpdateCats()
    {
        int was = (int)_cat, now = was;
        if (In.MenuLeft) now = (was + CatCount - 1) % CatCount;
        if (In.MenuRight) now = (was + 1) % CatCount;
        for (int i = 0; i < CatCount; i++)
        {
            if (!CatRect(i).Contains(In.Mouse)) continue;
            _hoverText = CatNames[i];
            if (In.LeftPressed) now = i;
        }
        if (now == was) return;
        _cat = (CraftCat)now;
        _listSel = _listScroll = 0; _listScrollF = 0;
        Sfx("page", 0.5f);
    }

    void DrawCats(SpriteBatch sb)
    {
        for (int i = 0; i < CatCount; i++)
        {
            var r = CatRect(i);
            bool on = i == (int)_cat;
            sb.Fill(r, on ? Ui.Highlight : LiningDark * 0.35f);
            sb.Border(r, on ? Hex(0xD9A441) : LiningDark);
            sb.Draw(Sprites.Icon(CatIcons[i]), new Vector2(r.X + 1, r.Y + 1), Color.White * (on ? 1 : 0.7f));
        }
    }

    /// <summary>The recipes the farmer knows: some need plans from the level-up tree first.</summary>
    static IReadOnlyList<Recipe> Known(GameState s, IReadOnlyList<Recipe> list) =>
        list.All(s.Knows) ? list : list.Where(s.Knows).ToList();

    void UpdateCraft(GameState s, List<GameEvent> ev, IReadOnlyList<Recipe> list)
    {
        int sel = UpdateList(list.Count);
        if (sel < 0) return;
        var r = list[sel];
        if (ActionPressed)
        {
            int times = In.Shift ? 5 : 1;
            for (int i = 0; i < times; i++)
                if (!s.Craft(r, _near, ev)) break;
        }
    }

    bool UpdateBuild(GameState s)
    {
        var list = BlueprintDb.All;
        int sel = UpdateList(list.Count);
        if (sel < 0 || !ActionPressed) return false;
        var bp = list[sel];
        if (!_canBuild)
        {
            Sfx("fail", 0.6f);
            return false;
        }
        if (!s.CanAfford(bp))
        {
            Sfx("fail", 0.6f);
            return false;
        }
        ChosenBlueprint = bp;
        ReturnHeld(s);
        BeginClose();
        Hud.Fresh.Clear();
        Sfx("menu");
        return true;
    }

    // ───────────────────────── Clothes ─────────────────────────


    List<ClothingDef> Owned(GameState s) =>
        ClothingDb.All.Where(c => s.OwnedClothes.Contains(c.Id)).OrderBy(c => c.Slot).ThenBy(c => c.Name).ToList();

    const int ClothCols = 8, ClothRows = 6;

    /// <summary>Where owned piece i sits in the wardrobe grid, which scrolls a row at a time.</summary>
    Rectangle ClothSlot(int i)
    {
        var inside = Inside;
        return new Rectangle(inside.X + 78 + (i % ClothCols) * Pitch, inside.Y + 18 + (i / ClothCols - _listScroll) * Pitch, SlotSize, SlotSize);
    }

    bool ClothShown(int i) => i / ClothCols >= _listScroll && i / ClothCols < _listScroll + ClothRows;

    void UpdateClothes(GameState s, List<GameEvent> ev)
    {
        var owned = Owned(s);
        if (owned.Count == 0) return;
        if (In.MenuLeft) _listSel = Math.Max(0, _listSel - 1);
        if (In.MenuRight) _listSel = Math.Min(owned.Count - 1, _listSel + 1);
        if (In.MenuUp) _listSel = Math.Max(0, _listSel - ClothCols);
        if (In.MenuDown) _listSel = Math.Min(owned.Count - 1, _listSel + ClothCols);
        int rows = (owned.Count + ClothCols - 1) / ClothCols;
        if (In.Wheel != 0) _listScroll = Math.Clamp(_listScroll - In.Wheel, 0, Math.Max(0, rows - ClothRows));
        else if (In.MenuUp || In.MenuDown || In.MenuLeft || In.MenuRight)
        {
            int row = _listSel / ClothCols;
            if (row < _listScroll) _listScroll = row;
            if (row >= _listScroll + ClothRows) _listScroll = row - ClothRows + 1;
        }
        bool wear = In.Confirm;
        for (int i = 0; i < owned.Count; i++)
        {
            if (!ClothShown(i) || !ClothSlot(i).Contains(In.Mouse)) continue;
            if (In.MouseIdle < 0.1f) _listSel = i;
            if (In.LeftPressed) { _listSel = i; wear = true; }
        }
        _listSel = Math.Clamp(_listSel, 0, owned.Count - 1);
        var c = owned[_listSel];
        _hoverText = $"{c.Name}: {c.Description}";
        if (wear) s.Wear(c.Id, ev);
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        var (dim, motion) = Motion();
        Ui.Dim(sb, 0.45f * dim);
        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: motion);
        (_xf, _within) = (motion, null);
        DrawPack(sb, time);
        var f = Ui.Font;

        if (_chest == null)
        {
            for (int t = 0; t < TabCount; t++)
            {
                var r = TabRect(t);
                bool on = (int)_tab == t;
                sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), on ? Lining : LeatherDark);
                sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 1), on ? Lining : LeatherDark);
                if (TabIcons[t] != "") sb.Draw(Sprites.Icon(TabIcons[t]), new Rectangle(r.X + 2, r.Y, 14, 14), Color.White * (on ? 1 : 0.7f));
                else HeartToast.DrawHeart(sb, r.X + 9.5f, r.Y + 8, 2, 1, on ? 1 : 0.7f);
                if (on) f.Draw(sb, TabNames[t], new Vector2(r.X + 18, r.Y + 4), Gfx.TextDark);
                else if (r.Contains(In.Mouse))
                {
                    // Its name on a little tag above it.
                    sb.Border(r, Stitch);
                    int tw = f.Measure(TabNames[t]) + 6;
                    var tag = new Rectangle(r.X + r.Width / 2 - tw / 2, r.Y - 12, tw, 11);
                    sb.Fill(tag, LeatherDeep);
                    f.Draw(sb, TabNames[t], new Vector2(tag.X + 3, tag.Y + 2), Lining);
                }
            }
        }

        // A new tab slides in from the side it's on, clipped to the lining.
        bool slide = _tabT < 1 && _openT >= 1 && _closeT <= 0;
        var inside = Inside;
        if (slide)
        {
            sb.End();
            float e = 1 - MathF.Pow(1 - _tabT, 3);
            var lining = new Rectangle(inside.X - 2, inside.Y - 2, inside.Width + 4, inside.Height + 4);
            var shift = Matrix.CreateTranslation(MathF.Round(_tabDir * (1 - e) * 30), 0, 0);
            sb.GraphicsDevice.ScissorRectangle = lining;
            sb.Begin(samplerState: SamplerState.PointClamp, rasterizerState: Clip, transformMatrix: shift);
            (_xf, _within) = (shift, lining);
        }
        switch (_tab)
        {
            case Tab.Bag: DrawBag(sb, s, time); break;
            case Tab.Craft:
                DrawCraft(sb, s, time, CraftList(s), CatNames[(int)_cat]);
                DrawCats(sb);
                break;
            case Tab.Decor: DrawCraft(sb, s, time, RecipeDb.Decor, "Decorations"); break;
            case Tab.Build: DrawBuild(sb, s, time); break;
            case Tab.Clothes: DrawClothes(sb, s, time); break;
            case Tab.Journey: DrawJourney(sb, s, time); break;
            case Tab.People: DrawPeople(sb, s, time); break;
        }

        // Info line at the bottom of the lining (the tooltip card tells more about the item under the mouse).
        if (_refusedT > 0 && _refused != null && _tab == Tab.Bag)
        {
            var lines = f.Wrap(_refused, inside.Width - 12);
            float fade = Math.Min(1, _refusedT / 0.4f);
            for (int i = 0; i < lines.Count && i < 3; i++)
                f.Draw(sb, lines[i], new Vector2(inside.X + 6, inside.Bottom - 32 + i * 10), Hex(0xC0402E) * fade);
        }
        else if (_hoverText != null && (_tab == Tab.Clothes || _tab == Tab.Bag && _tipDef == null))
        {
            var lines = f.Wrap(_hoverText, inside.Width - 12);
            for (int i = 0; i < lines.Count && i < 3; i++)
                f.Draw(sb, lines[i], new Vector2(inside.X + 6, inside.Bottom - 32 + i * 10), Gfx.TextMid);
        }
        if (slide)
        {
            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: motion);
            (_xf, _within) = (motion, null);
        }

        // Until the pack is in place what's inside stays hidden, then fades in from the lining.
        float reveal = Reveal;
        if (reveal < 1)
        {
            sb.Fill(new Rectangle(inside.X, inside.Y, inside.Width, inside.Height), Lining * (1 - reveal));
            for (int y = inside.Y + 3; y < inside.Bottom; y += 6) sb.Fill(new Rectangle(inside.X, y, inside.Width, 1), LiningDark * (0.35f * (1 - reveal)));
        }
        DrawSparkles(sb);

        // Gold and key hints under the pack.
        var box = Box;
        sb.Draw(Sprites.Coin, new Vector2(box.X + 18, box.Bottom + 4), Color.White);
        Font(sb, s.IsCreative ? "Endless gold" : $"{s.Gold}g", box.X + 30, box.Bottom + 4);
        var hints = _tab switch
        {
            Tab.Bag when Pages > 1 && _chest == null => new[] { ("Click", "move"), ("Shift", "send"), ("Del", "trash"), ("PgUp PgDn", "pages"), ("Tab", "close") },
            Tab.Bag => _chest != null ? new[] { ("Click", "move"), ("Shift", "send across"), ("F", "star"), ("Tab", "close") } : new[] { ("Click", "move"), ("Shift", "send"), ("F", "star"), ("Del", "trash"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Craft => new[] { ("Enter", "craft"), ("Shift", "x5"), ("Left Right", "sort"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Decor => new[] { ("Enter", "craft"), ("Shift", "x5"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Build => new[] { ("Enter", "choose spot"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Journey or Tab.People => new[] { ("Up Down", "turn pages"), ("PgUp PgDn", "read on"), ("Q E", "tabs"), ("Tab", "close") },
            _ => new[] { ("Click", "wear"), ("Q E", "tabs"), ("Tab", "close") },
        };
        Ui.Hints(sb, box.Right - 10, box.Bottom + 3, hints);

        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp);
        (_xf, _within) = (Matrix.Identity, null);

        if (_tipDef != null && _tab == Tab.Bag && _closeT <= 0 && _tipT > 0.25f) DrawTip(sb, s, _tipDef, SlotRect(_tipSlot), Math.Min(1, (_tipT - 0.25f) * 8));

        // The stack on the mouse, lifted off the page with a shadow under it.
        if (_held != null && _closeT <= 0)
        {
            var at = new Vector2(MathF.Round(_heldPos.X - 6), MathF.Round(_heldPos.Y - 6));
            sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 1, (int)at.Y + 12, 18, 7), Color.Black * 0.3f);
            sb.Draw(Sprites.Icon(_held.Id), at, Color.White);
            if (_held.Count > 1) f.DrawOutlined(sb, _held.Count.ToString(), at + new Vector2(10, 9), Color.White, Hex(0x2B1D14));
        }
    }

    static void Font(SpriteBatch sb, string text, int x, int y) =>
        Ui.Font.DrawOutlined(sb, text, new Vector2(x, y), Hex(0xFFF3D6), Hex(0x2A1E22));

    /// <summary>The leather pack itself: shoulder straps, body, side pockets, lining, flap and buckles.</summary>
    void DrawPack(SpriteBatch sb, float time)
    {
        var b = Box;
        // Carry handle and shoulder straps poking out at the top.
        sb.Fill(new Rectangle(b.Center.X - 18, b.Y - 10, 36, 4), LeatherDeep);
        sb.Fill(new Rectangle(b.Center.X - 18, b.Y - 10, 4, 14), LeatherDeep);
        sb.Fill(new Rectangle(b.Center.X + 14, b.Y - 10, 4, 14), LeatherDeep);
        sb.Fill(new Rectangle(b.Center.X - 17, b.Y - 9, 34, 1), LeatherLight);
        // Side pockets.
        foreach (int side in new[] { -1, 1 })
        {
            var p = new Rectangle(side < 0 ? b.X - 12 : b.Right - 4, b.Y + 92, 16, 110);
            RoundRect(sb, p, LeatherDark);
            sb.Fill(new Rectangle(p.X + 2, p.Y + 2, p.Width - 4, 20), Leather);
            Stitches(sb, new Rectangle(p.X + 2, p.Y + 24, p.Width - 4, p.Height - 28));
            sb.Fill(new Rectangle(p.X + 5, p.Y + 14, 6, 5), Buckle);
        }
        // Body.
        RoundRect(sb, new Rectangle(b.X - 1, b.Y - 1, b.Width + 2, b.Height + 2), LeatherDeep, 6);
        RoundRect(sb, b, Leather, 6);
        sb.Fill(new Rectangle(b.X + 3, b.Y + 30, 2, b.Height - 40), LeatherLight);
        Stitches(sb, new Rectangle(b.X + 5, b.Y + 30, b.Width - 10, b.Height - 36));
        // Canvas lining where things are kept.
        var inside = Inside;
        sb.Fill(new Rectangle(inside.X - 2, inside.Y - 2, inside.Width + 4, inside.Height + 4), LeatherDeep);
        sb.Fill(inside, Lining);
        for (int y = inside.Y + 3; y < inside.Bottom; y += 6) sb.Fill(new Rectangle(inside.X, y, inside.Width, 1), LiningDark * 0.35f);
        // Flap over the top with two buckled straps.
        var flap = new Rectangle(b.X + 6, b.Y - 2, b.Width - 12, 34);
        RoundRect(sb, new Rectangle(flap.X - 1, flap.Y - 1, flap.Width + 2, flap.Height + 2), LeatherDeep, 8);
        RoundRect(sb, flap, LeatherDark, 8);
        sb.Fill(new Rectangle(flap.X + 6, flap.Y + 2, flap.Width - 12, 1), LeatherLight);
        Stitches(sb, new Rectangle(flap.X + 4, flap.Y + 4, flap.Width - 8, flap.Height - 8));
        foreach (int sx in new[] { flap.X + 40, flap.Right - 48 })
        {
            sb.Fill(new Rectangle(sx, flap.Y + 8, 8, flap.Height + 8), LeatherDeep);
            sb.Fill(new Rectangle(sx + 1, flap.Y + 8, 6, flap.Height + 7), Leather);
            var buckle = new Rectangle(sx - 2, flap.Bottom - 4, 12, 9);
            sb.Border(buckle, Buckle, 2);
            sb.Fill(new Rectangle(sx + 3, buckle.Y + 2, 2, 5), Hex(0x8A6A2E));
        }
        // A little name tag on the flap.
        var tag = new Rectangle(b.Center.X - 26, flap.Y + 9, 52, 13);
        sb.Fill(tag, Lining);
        sb.Border(tag, LeatherDeep);
        Ui.Font.DrawCentered(sb, _chest != null ? "Chest" : "Backpack", new Vector2(tag.Center.X, tag.Y + 3), Gfx.TextDark);
    }

    static void RoundRect(SpriteBatch sb, Rectangle r, Color c, int round = 3)
    {
        for (int i = 0; i < round; i++)
        {
            int inset = round - (int)MathF.Round(MathF.Sqrt(round * round - (round - i - 0.5f) * (round - i - 0.5f)));
            sb.Fill(new Rectangle(r.X + inset, r.Y + i, r.Width - inset * 2, 1), c);
            sb.Fill(new Rectangle(r.X + inset, r.Bottom - 1 - i, r.Width - inset * 2, 1), c);
        }
        sb.Fill(new Rectangle(r.X, r.Y + round, r.Width, r.Height - round * 2), c);
    }

    static void Stitches(SpriteBatch sb, Rectangle r)
    {
        for (int x = r.X; x < r.Right; x += 4)
        {
            sb.Fill(new Rectangle(x, r.Y, 2, 1), Stitch * 0.8f);
            sb.Fill(new Rectangle(x, r.Bottom - 1, 2, 1), Stitch * 0.8f);
        }
        for (int y = r.Y; y < r.Bottom; y += 4)
        {
            sb.Fill(new Rectangle(r.X, y, 1, 2), Stitch * 0.8f);
            sb.Fill(new Rectangle(r.Right - 1, y, 1, 2), Stitch * 0.8f);
        }
    }

    IReadOnlyList<string> _favs = Array.Empty<string>();

    /// <summary>A slot's frame: the grid itself stays put while the pictures in it swell.</summary>
    void DrawFrame(SpriteBatch sb, GameState s, int i)
    {
        var r = SlotRect(i);
        bool selected = _cursor == i;
        sb.Slot(r, selected);
        bool hotbarSelected = i >= Inventory.ChestSize && i < TorchIndex && i - Inventory.ChestSize == s.Inventory.Selected;
        if (hotbarSelected && !selected) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xD9A441));
        var (arr, idx) = SlotRef(i, s);
        if (i == TorchIndex && arr[idx] == null) sb.Draw(Sprites.Icon(Inventory.TorchId), new Vector2(r.X + 1, r.Y + 1), Color.White * 0.25f);
        if (i == TrashIndex) DrawBin(sb, r, arr[idx] == null ? 0.45f : 0.2f);
    }

    /// <summary>A little dustbin drawn in the trash slot, faint under whatever was last thrown away.</summary>
    static void DrawBin(SpriteBatch sb, Rectangle r, float a)
    {
        var c = Hex(0x6A5A44) * a;
        int x = r.X + 5, y = r.Y + 4;
        sb.Fill(new Rectangle(x + 2, y, 4, 1), c);            // handle
        sb.Fill(new Rectangle(x - 1, y + 1, 10, 2), c);       // lid
        sb.Fill(new Rectangle(x, y + 3, 8, 8), c);            // body
        for (int k = 0; k < 3; k++) sb.Fill(new Rectangle(x + 1 + k * 3, y + 4, 1, 6), Hex(0xE9D3A6) * a);
    }

    /// <summary>What's in a slot, swollen by the mouse like a dock, and bouncing when something lands in it.</summary>
    void DrawContents(SpriteBatch sb, GameState s, int i)
    {
        var (arr, idx) = SlotRef(i, s);
        var st = arr[idx];
        if (st == null || Landing(i)) return;
        var r = SlotRect(i);
        float m = _mag[i];
        float pop = _pop[i] > 0 ? 1 + 0.25f * MathF.Sin(_pop[i] / PopTime * MathF.PI) : 1;
        float appear = Appear(i);
        int isz = (int)MathF.Round(16 * m * pop * appear);
        int lift = (int)MathF.Round((m - 1) * 7);
        if (m > 1.05f) sb.Draw(Gfx.Glow, new Rectangle(r.X - 2, r.Bottom - 6, r.Width + 4, 6), Color.Black * Math.Min(0.3f, 0.5f * (m - 1)));
        if (Hud.Fresh.Contains(st.Id) && appear >= 0.7f) Hud.DrawFresh(sb, r, _fresh[i], _time, i);
        if (isz > 0) sb.Draw(Sprites.Icon(st.Id), new Rectangle(r.Center.X - isz / 2, r.Center.Y - isz / 2 - lift, isz, isz), Color.White);
        if (appear < 0.7f) return;
        if (_favs.Contains(st.Id)) Ui.Font.DrawOutlined(sb, "★", new Vector2(r.X + 1, r.Y - lift), Hex(0xF5C842), Hex(0x2B1D14));
        if (st.Count > 1)
        {
            string n = st.Count.ToString();
            Ui.Font.DrawOutlined(sb, n, new Vector2(r.Right - Ui.Font.Measure(n) - 1 + lift / 2, r.Bottom - 8), Color.White, Hex(0x2B1D14));
        }
    }

    /// <summary>Every slot on show, smallest first so the swollen ones sit on top, then the stacks in flight.</summary>
    void DrawSlots(SpriteBatch sb, GameState s)
    {
        _drawOrder.Clear();
        _drawOrder.AddRange(AllSlots());
        _drawOrder.Sort((a, b) => _mag[a] != _mag[b] ? _mag[a].CompareTo(_mag[b]) : a.CompareTo(b));
        foreach (int i in _drawOrder) DrawFrame(sb, s, i);
        foreach (int i in _drawOrder) DrawContents(sb, s, i);
        foreach (var fl in _flights)
        {
            float t = Math.Clamp(fl.T, 0, 1), e = 1 - (1 - t) * (1 - t) * (1 - t);
            var p = Vector2.Lerp(fl.From, SlotRect(fl.To).Center.ToVector2(), e);
            p.Y -= MathF.Sin(t * MathF.PI) * 5;
            int isz = (int)MathF.Round(16 * (1 + 0.18f * MathF.Sin(t * MathF.PI)));
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 8, (int)p.Y + 6, 16, 6), Color.Black * 0.25f);
            sb.Draw(Sprites.Icon(fl.Id), new Rectangle((int)MathF.Round(p.X) - isz / 2, (int)MathF.Round(p.Y) - isz / 2, isz, isz), Color.White);
        }
    }

    void DrawBag(SpriteBatch sb, GameState s, float time)
    {
        _favs = s.Favourites;
        var f = Ui.Font;
        var inside = Inside;
        if (_chest != null)
        {
            f.Draw(sb, "Chest", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextDark);
            Ui.Rule(sb, inside.X + 6, SlotRect(Inventory.ChestSize).Y - 14, inside.Width - 12);
        }
        int bagTop = SlotRect(Inventory.ChestSize).Y;
        f.Draw(sb, "Hotbar", new Vector2(inside.X + 6, bagTop - 10), Gfx.TextMid);
        if (Pages > 1)
        {
            // The bag's pages: arrows either side of which one is showing.
            var prev = PageArrow(-1);
            var next = PageArrow(1);
            string label = $"Bag {_page + 1}/{Pages}";
            f.Draw(sb, label, new Vector2((prev.Right + next.X) / 2 - f.Measure(label) / 2, prev.Y + 1), Gfx.TextDark);
            bool hp = prev.Contains(In.Mouse), hn = next.Contains(In.Mouse);
            f.Draw(sb, "◄", new Vector2(prev.X + 1, prev.Y + 1), _page > 0 ? (hp ? Hex(0xB5822A) : Gfx.TextDark) : Ui.Muted * 0.5f);
            f.Draw(sb, "►", new Vector2(next.X + 1, next.Y + 1), _page < Pages - 1 ? (hn ? Hex(0xB5822A) : Gfx.TextDark) : Ui.Muted * 0.5f);
            // Slots on this page not yet unlocked.
            for (int b = Math.Max(_bagLen, PageStart(_page)); b < PageStart(_page) + PageSlots; b++)
            {
                var r = SlotRect(Inventory.ChestSize + b);
                sb.Fill(r, LiningDark * 0.35f);
                sb.Border(r, LiningDark * 0.5f);
            }
        }
        if (_chest == null)
        {
            f.Draw(sb, "Bag", new Vector2(inside.X + 6, SlotRect(Inventory.ChestSize + Cols).Y - 10), Gfx.TextMid);
            DrawFarmerCard(sb, s, time, SlotRect(Inventory.ChestSize + Inventory.Size - 1).Bottom + 6);
            var bin = SlotRect(TrashIndex);
            f.Draw(sb, "Trash", new Vector2(bin.X - f.Measure("Trash") - 4, bin.Y + 5), Gfx.TextMid);
            var tr = SlotRect(TorchIndex);
            f.Draw(sb, "Torch box", new Vector2(tr.Right + 5, tr.Y + 1), Gfx.TextMid);
            f.Draw(sb, "lit in the dark (T)", new Vector2(tr.Right + 5, tr.Y + 10), Ui.Muted);
        }
        DrawSlots(sb, s);
    }

    /// <summary>The farmer, and how the year is going: under the bag when no chest is open.</summary>
    void DrawFarmerCard(SpriteBatch sb, GameState s, float time, int y)
    {
        var f = Ui.Font;
        var inside = Inside;
        Ui.Rule(sb, inside.X + 6, y, inside.Width - 12);
        var stage = new Rectangle(inside.X + 10, y + 6, 40, 56);
        sb.Fill(stage, LiningDark);
        sb.Fill(new Rectangle(stage.X, stage.Bottom - 10, stage.Width, 10), Hex(0xB9A274));
        int frame = ((int)(time * 4) % 4) switch { 0 => 1, 2 => 2, _ => 0 };
        sb.Draw(Sprites.FarmerSheet(s.Look), new Vector2(stage.X + 4, stage.Bottom - 54), Sprites.FarmerFrame(0, frame),
            Color.White, 0, Vector2.Zero, 2, SpriteEffects.None, 0);

        int x = stage.Right + 10, col2 = x + (inside.Right - 10 - x) / 2 + 6;
        f.Draw(sb, s.Name, new Vector2(x, y + 6), Gfx.TextDark);
        f.Draw(sb, $"Year {s.Clock.Year}, {s.Clock.Season} {s.Clock.Day}", new Vector2(col2, y + 6), Gfx.TextMid);
        (string Label, string Value)[] rows =
        {
            ("Energy", $"{(int)s.Energy}/{s.MaxEnergy}"),
            ("Hearts", $"{(s.Health / (float)GameState.HeartHp).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}/{s.MaxHealth / GameState.HeartHp}"),
            ("Water", $"{s.Water}/{s.CanCapacity}"),
            ("Monsters", s.Counter(Achievements.Monsters).ToString()),
            ("Fish caught", s.FishCaught.ToString()),
            ("Animals", s.Animals.Count.ToString()),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            int cx = i % 2 == 0 ? x : col2, cy = y + 20 + (i / 2) * 11;
            int right = i % 2 == 0 ? col2 - 10 : inside.Right - 10;
            f.Draw(sb, rows[i].Label, new Vector2(cx, cy), Gfx.TextMid);
            f.Draw(sb, rows[i].Value, new Vector2(right - f.Measure(rows[i].Value), cy), Gfx.TextDark);
        }
    }

    void DrawListRow(SpriteBatch sb, int row, string icon, string name, bool ok, bool selected, float time, int shift = 0)
    {
        var r = ListRow(row);
        r.Y += shift;
        if (selected)
        {
            sb.Fill(r, Ui.Highlight);
            sb.Border(r, Hex(0xD9A441));
        }
        sb.Draw(Sprites.Icon(icon), new Vector2(r.X + 1, r.Y), Color.White * (ok ? 1 : 0.45f));
        Ui.Font.Draw(sb, name, new Vector2(r.X + 19, r.Y + 5), ok ? Gfx.TextDark : Ui.Muted);
    }

    /// <summary>A small triangle (the font has no arrows).</summary>
    static void Arrow(SpriteBatch sb, int cx, int y, bool up)
    {
        for (int i = 0; i < 3; i++)
        {
            int half = up ? i : 2 - i;
            sb.Fill(new Rectangle(cx - half, y + i, half * 2 + 1, 1), Ui.Muted);
        }
    }

    void DrawNeeds(SpriteBatch sb, GameState s, IEnumerable<Need> needs, int x, int y)
    {
        var f = Ui.Font;
        foreach (var n in needs)
        {
            int have = s.Inventory.Count(n);
            bool ok = have >= n.Count;
            string icon = n.Item switch { "#fish" => "perch", "#milk" => "milk", "#meat" => "venison", _ => n.Item };
            sb.Draw(Sprites.Icon(icon), new Vector2(x, y - 4), Color.White);
            f.Draw(sb, n.Name, new Vector2(x + 18, y), Gfx.TextDark);
            string c = $"{Math.Min(have, 999)}/{n.Count}";
            f.Draw(sb, c, new Vector2(Inside.Right - 10 - f.Measure(c), y), ok ? Hex(0x3F8236) : Hex(0xB5452F));
            y += 16;
        }
    }

    void DrawButton(SpriteBatch sb, string text, bool enabled, float time)
    {
        var r = ActionButton;
        bool hover = r.Contains(In.Mouse);
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x2B1D14));
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x2B1D14));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), enabled ? (hover ? Hex(0x7AC85A) : Hex(0x5AAE4A)) : Hex(0xA89878));
        Ui.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 4), enabled ? Color.White : Hex(0xE8DCC4));
    }

    void DrawCraft(SpriteBatch sb, GameState s, float time, IReadOnlyList<Recipe> list, string title)
    {
        var f = Ui.Font;
        var inside = Inside;
        f.Draw(sb, title, new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);
        if (list.Count == 0)
        {
            f.Draw(sb, "Nothing here yet.", new Vector2(inside.X + 6, inside.Y + 22), Ui.Muted);
            return;
        }
        // The rows glide as the list scrolls, cut off cleanly at its edges.
        var top = ListRow(0);
        Scroller.BeginClip(sb, new Rectangle(top.X - 1, top.Y - 1, top.Width + 2, ListRows * 18 + 1), _xf, _within);
        int from = Math.Max(0, (int)MathF.Floor(_listScrollF));
        for (int i = from; i < Math.Min(list.Count, from + ListRows + 1); i++)
        {
            var r = list[i];
            bool ok = s.HasIngredients(r) && _near.Contains(r.Station);
            DrawListRow(sb, 0, r.Output, r.Def.Name + (r.Count > 1 ? $" x{r.Count}" : ""), ok, i == _listSel, time,
                (int)MathF.Round((i - _listScrollF) * 18));
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(top.Right + 1, top.Y, 3, ListRows * 18 - 1), _listScrollF, ListRows, list.Count);

        var cur = list[Math.Clamp(_listSel, 0, list.Count - 1)];
        int x = inside.X + 132, y = inside.Y + 6;
        sb.Fill(new Rectangle(x - 6, inside.Y + 4, 1, inside.Height - 8), LiningDark);
        sb.Draw(Sprites.Icon(cur.Output), new Rectangle(x, y, 32, 32), Color.White);
        f.Draw(sb, cur.Def.Name, new Vector2(x + 38, y + 4), Gfx.TextDark);
        string where = cur.Station switch
        {
            Station.Hand => "Made by hand",
            Station.Workbench => "At a workbench",
            Station.Furnace => "In a furnace",
            Station.Loom => "At a tailor's loom",
            Station.Cauldron => "In a witch's cauldron",
            Station.Keg => "In a brewing keg",
            _ => "Over a campfire",
        };
        bool near = _near.Contains(cur.Station);
        f.Draw(sb, where, new Vector2(x + 38, y + 16), near ? Gfx.TextMid : Hex(0xB5452F));
        var lines = f.Wrap(cur.Def.Description, inside.Right - x - 8);
        for (int i = 0; i < lines.Count && i < 3; i++) f.Draw(sb, lines[i], new Vector2(x, y + 40 + i * 10), Gfx.TextMid);
        DrawNeeds(sb, s, cur.Needs, x, y + 80);
        DrawButton(sb, "Craft", near && s.HasIngredients(cur), time);
    }

    void DrawBuild(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var list = BlueprintDb.All;
        var inside = Inside;
        f.Draw(sb, "Buildings", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);
        string[] icons = { "bed", "egg", "milk" };
        for (int i = 0; i < list.Count; i++)
            DrawListRow(sb, i, icons[Math.Min(i, icons.Length - 1)], list[i].Name, s.CanAfford(list[i]), i == _listSel, time);

        var bp = list[Math.Clamp(_listSel, 0, list.Count - 1)];
        int x = inside.X + 132, y = inside.Y + 6;
        sb.Fill(new Rectangle(x - 6, inside.Y + 4, 1, inside.Height - 8), LiningDark);
        var (tex, height) = Sprites.BuildingSprite(bp.Kind, (int)s.Clock.Season);
        float scale = Math.Min(1f, 64f / Math.Max(tex.Width, height));
        int pw = (int)(tex.Width * scale), ph = (int)(tex.Height * scale);
        sb.Draw(tex, new Rectangle(x, y, pw, ph), Color.White);
        int tx = x + pw + 8;
        f.Draw(sb, bp.Name, new Vector2(tx, y + 2), Gfx.TextDark);
        string size = $"{bp.W} x {bp.H} tiles";
        f.Draw(sb, size, new Vector2(tx, y + 14), Ui.Muted);
        // The description gets the whole width of the pane, under the picture.
        int dy = y + Math.Max(ph, 26) + 4;
        var lines = f.Wrap(bp.Description, inside.Right - x - 8);
        for (int i = 0; i < lines.Count && i < 3; i++) f.Draw(sb, lines[i], new Vector2(x, dy + i * 10), Gfx.TextMid);
        int ny = dy + Math.Min(lines.Count, 3) * 10 + 8;
        sb.Draw(Sprites.Coin, new Vector2(x + 3, ny), Color.White);
        f.Draw(sb, "Gold", new Vector2(x + 18, ny), Gfx.TextDark);
        string g = $"{s.Gold}/{bp.Gold}";
        f.Draw(sb, g, new Vector2(inside.Right - 10 - f.Measure(g), ny), s.Gold >= bp.Gold ? Hex(0x3F8236) : Hex(0xB5452F));
        DrawNeeds(sb, s, bp.Needs, x, ny + 16);
        if (!_canBuild) f.Draw(sb, "Build outside, on the farm.", new Vector2(x, inside.Bottom - 34), Hex(0xB5452F));
        DrawButton(sb, "Place", _canBuild && s.CanAfford(bp), time);
    }

    void DrawClothes(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var inside = Inside;
        // The farmer, turning slowly, at double size.
        var frame = new Rectangle(inside.X + 6, inside.Y + 8, 64, 92);
        sb.Fill(frame, Hex(0xBFD9E8));
        sb.Fill(new Rectangle(frame.X, frame.Bottom - 20, frame.Width, 20), Hex(0x8FBF6A));
        sb.Border(frame, LeatherDeep);
        int dir = (int)(time * 0.8f) % 4;
        var fx = dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        sb.Draw(Sprites.FarmerSheet(s.Look), new Rectangle(frame.X + 16, frame.Y + 30, 32, 56), Sprites.FarmerFrame(dir, 0), Color.White, 0, Vector2.Zero, fx, 0);

        var owned = Owned(s);
        f.Draw(sb, "Your clothes", new Vector2(inside.X + 78, inside.Y + 6), Gfx.TextMid);
        int rows = (owned.Count + ClothCols - 1) / ClothCols;
        // The grid glides a row at a time, cut off cleanly at its edges.
        var grid = new Rectangle(inside.X + 77, inside.Y + 17, ClothCols * Pitch + 1, ClothRows * Pitch + 1);
        Scroller.BeginClip(sb, grid, _xf, _within);
        int firstRow = Math.Max(0, (int)MathF.Floor(_listScrollF));
        for (int i = firstRow * ClothCols; i < Math.Min(owned.Count, (firstRow + ClothRows + 1) * ClothCols); i++)
        {
            var c = owned[i];
            bool worn = s.Look.Worn(c.Slot) == c.Id;
            var r = ClothSlot(i);
            r.Y += (int)MathF.Round((_listScroll - _listScrollF) * Pitch);
            sb.Slot(r, i == _listSel);
            if (worn) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x5AAE4A));
            sb.Draw(Sprites.Icon(c.Id), new Vector2(r.X + 1, r.Y + 1), Color.White);
        }
        if (owned.Count == 0) f.Draw(sb, "Nothing yet.", new Vector2(inside.X + 78, inside.Y + 20), Ui.Muted);
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(grid.Right + 2, grid.Y + 1, 3, ClothRows * Pitch - 2), _listScrollF, ClothRows, rows);
        // A hint about where more come from, while the wardrobe is still small enough to leave room for it.
        if (rows <= 4)
        {
            var more = f.Wrap("Merchants on the road sell more clothes and trinkets, the loom sews some, and old chests in castles and crypts hide the rest.", inside.Right - (inside.X + 78) - 8);
            for (int i = 0; i < more.Count && i < 3; i++)
                f.Draw(sb, more[i], new Vector2(inside.X + 78, inside.Y + 104 + i * 10), Ui.Muted);
        }
    }
}
