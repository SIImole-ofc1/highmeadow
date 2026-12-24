using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The backpack (Tab): every slot, crafting, building, clothes, the journey book and the people you know, in a
/// traveller's rucksack that opens as you take it off your back (Backpack.Pack.cs). Also shows a chest's contents above
/// the bag when one is opened.
/// </summary>
public sealed partial class Backpack
{
    public enum Tab { Bag, Craft, Decor, Build, Clothes, Journey, People, Quests, Album, Guide }

    const int Pitch = 20, SlotSize = 18, Cols = Inventory.HotbarSize;
    const int W = Cols * Pitch + 40, H = 262;
    const int ListRows = 8;

    static readonly string[] TabNames = { "Bag", "Craft", "Decor", "Build", "Clothes", "Journey", "People", "Quests", "Album", "Guide" };
    const int TabCount = 10;
    static readonly string[] TabIcons = { "chest", "workbench", "planter", "fence", "tunic_green", "journey_book", "", "quest_letter", "painting", "guide_book" };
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

    /// <summary>The Build page was left to do up the house the farmer's in.</summary>
    public bool WantsFitting { get; private set; }
    static bool InOwnHouse(GameState s) => s.World.IsOwnHouse && s.Inside is { } b && HomePlans.Has(b.Kind);
    float _time;
    string? _hoverText;
    /// <summary>Why the last move was refused (a summoning item kept out of a chest or the trash), shown a moment at the bottom.</summary>
    string? _refused;
    float _refusedT;

    /// <summary>
    /// A summoning item stays in the bag: it can't go in a chest, in the trash or on the ground. Something there's only
    /// one of may go in a chest, but nowhere else. True if it was refused.
    /// </summary>
    bool KeptInBag(ItemStack? st, string where)
    {
        if (st != null && ItemDb.IsUnique(st.Id) && where != "in a chest")
        {
            _refused = $"There's only one of those: {st.Def.Name} can't go {where}. A chest is all right.";
            _refusedT = 3.5f;
            Sfx("fail", 0.5f);
            return true;
        }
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
    // The pack comes up and opens, and shuts and drops away (Backpack.Pack.cs); tabs slide; the slots swell
    // under the mouse like a dock; and a stack that's moved glides from where it was to where it went,
    // landing with a little bounce. The stack on the mouse follows it smoothly.
    const float OpenTime = 0.5f, FlightTime = 0.17f, PopTime = 0.2f, TabTime = 0.16f;
    const float MagPeak = 1.6f, MagSpread = 14f;
    const int Hand = -1;
    float _openT = 1, _closeT, _tabT = 1, _keyNav = 99, _sinceOpen = 99;
    int _tabDir;
    Vector2 _heldPos;
    readonly PackPhysics.Bob _dangle = new(Vector2.Zero, 13);
    readonly float[] _mag = Enumerable.Repeat(1f, TrashIndex + 1).ToArray();
    readonly float[] _pop = new float[TrashIndex + 1];
    readonly float[] _fresh = new float[TrashIndex + 1]; // newly picked-up things twinkle for a moment when the bag opens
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

    /// <summary>For screenshots: the pointer goes to and fro over the pack by itself, with whatever is in the hand.</summary>
    public bool DevSwing;

    /// <summary>True while the pack is still dropping out of sight after closing.</summary>
    public bool Closing => _closeT > 0;

    /// <summary>Runs the closing drop on while the scene has moved on.</summary>
    public void Settle(float dt)
    {
        _closeT = Math.Max(0, _closeT - dt);
        _pack.Update(dt);
        _journal.Settle(dt);
        _album.Settle(dt);
        UpdateSparkles(dt);
    }

    /// <summary>Starts the close: a puff of sparkles from what's inside, the pack shuts over it and drops.</summary>
    void BeginClose()
    {
        _pack.Leave(OutOfSight);
        _journal.TakeAway();
        _album.TakeAway();
        _closeT = PackPhysics.Gone - _pack.T;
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

    public Backpack(HighmeadowGame g)
    {
        _g = g;
        GetReady();
        _journal = new Journal(g);
        Journal.GetReady(JournalTop);
        _album = new Album(g);
        Album.GetReady(JournalTop);
    }

    public bool ChestOpen => _chest != null;

    Input In => _g.Input;
    void Sfx(string n, float v = 1) => _g.Audio.Play(n, v);

    static Rectangle Inside => new(Box.X + 14, Box.Y + Rucksack.Cloth, W - 28, H - Rucksack.Cloth - 12);

    public void Open(Tab tab, ISet<Station> near, bool canBuild, ItemStack?[]? chest = null)
    {
        _tab = chest != null ? Tab.Bag : tab;
        StopMaking();
        _chest = chest;
        _freshArm = true;
        _near = near;
        _canBuild = canBuild;
        WantsFitting = false;
        _held = null;
        _cursor = chest != null ? 0 : Inventory.ChestSize;
        _page = 0;
        _listSel = _listScroll = 0; _listScrollF = 0;
        StopFinding(clear: true);
        _pickGiver = true;
        (_letterT, _letterOf) = (0, -1);
        (_guideT, _guideShow) = (0, true);
        ChosenBlueprint = null;
        _openT = 0;
        _sinceOpen = 0;
        _closeT = 0;
        _tabT = 1;
        _flights.Clear();
        Array.Fill(_mag, 1f);
        Array.Clear(_pop);
        Array.Fill(_bared, -1);
        _pack = new PackPhysics(chest != null, OutOfSight);
        _sparkles.Clear();
        _revealed = false;
        Sfx(chest != null ? "chestopen" : "packopen", 0.75f);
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
            return new Rectangle(x0 + c * Pitch, Box.Y + 50 + r * Pitch, SlotSize, SlotSize);
        }
        int b = i - Inventory.ChestSize;
        int row = b < Inventory.HotbarSize ? 0 : (b - Inventory.HotbarSize) % PageSlots / Cols + 1, col = b % Cols;
        int top = _chest != null ? Box.Y + Rucksack.ChestCloth + 13 : inside.Y + 16;
        // The hotbar row sits a little apart from the rest of the bag.
        int y = top + (row == 0 ? 0 : 12) + row * Pitch;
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

    /// <summary>For the self-play: the page that's open, and what's in the slot the cursor is on.</summary>
    public Tab OpenTab => _tab;
    public ItemStack? Chosen(GameState s) => SlotRef(_cursor, s) is var (slots, i) ? slots[i] : null;

    static readonly PadPage BagPad = new(RB: Keys.E, LT: Keys.LeftShift, RT: Keys.Delete, X: PadMap.HalfKey, Y: Keys.F, Back: Keys.Tab),
        CraftPad = new(RB: Keys.E, LT: Keys.LeftShift, Y: Keys.F, Back: Keys.Tab), FindPad = new() { OnlyTyping = true, BoardLift = 6 }, BookPad = new(RB: Keys.E, LT: Keys.PageUp, RT: Keys.PageDown, Y: Keys.Home, Back: Keys.Tab), QuestPad = new(RB: Keys.E, LT: Keys.PageUp, RT: Keys.PageDown, Y: Keys.F, Back: Keys.Tab);

    /// <summary>What a controller's buttons do on the open page.</summary>
    public PadPage Pad => _tab switch { Tab.Bag => BagPad, Tab.Quests => QuestPad, Tab.Journey or Tab.People or Tab.Album or Tab.Guide => BookPad, Tab.Craft or Tab.Decor when _find.Typing => FindPad, _ => CraftPad };

    /// <summary>A controller goes from slot to slot, and what's lifted goes with it.</summary>
    static bool ByPad => Pads.InUse && !Pads.Pointing;

    int SlotUnderMouse()
    {
        foreach (int i in AllSlots())
            if (SlotRect(i).Contains(In.Mouse)) return i;
        return -1;
    }

    /// <summary>The open tab shows its name; the others just their pictures, so they all fit across the top.</summary>
    Rectangle TabRect(int t)
    {
        int x = Box.X + 17;
        for (int i = 0; i < t; i++) x += TabWidth(i) + 1;
        return new(x, Box.Y + Rucksack.Band + 1, TabWidth(t), Rucksack.Cloth - Rucksack.Band - 1);
    }

    int TabWidth(int t) => (int)_tab == t ? 26 + Ui.Font.Measure(TabNames[t]) : 19;

    // ───────────────────────── Update ─────────────────────────

    /// <summary>Returns false when the backpack closes.</summary>
    public bool Update(float dt, GameState s, List<GameEvent> ev)
    {
        _time += dt;
        _dt = dt;
        if (_tab is not (Tab.Craft or Tab.Decor)) StopMaking();
        _tipT = _tipDef != null ? _tipT + dt : 0;
        Scroller.Ease(ref _listScrollF, _listScroll, dt);
        _openT = Math.Min(1, _openT + dt / OpenTime);
        _sinceOpen += dt;
        _bagLen = s.Inventory.Slots.Length;
        _page = Math.Clamp(_page, 0, Pages - 1);
        _tabT = Math.Min(1, _tabT + dt / TabTime);
        _pack.Update(dt);
        if (_pack.Landed)
        {
            _pack.Landed = false;
            _pack.PuffUp();
        }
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
        if (_held != null)
        {
            // It dangles from the pointer by its upper edge.
            var from = _heldPos;
            _heldPos = Vector2.Lerp(_heldPos, HandPos, Math.Min(1, dt * 30));
            int steps = Math.Clamp((int)(dt * 240), 1, 12);
            for (int i = 1; i <= steps; i++) _dangle.Move(Vector2.Lerp(from, _heldPos, i / (float)steps), dt / steps);
        }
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
        if (StepBack()) return true;
        if (_tab is Tab.Craft or Tab.Decor && Find(s, ev, dt)) return true;
        if (In.Cancel || In.BackpackPressed || _sinceOpen > 0.1f && (_tab == Tab.Quests && In.Pressed(Keys.L) || _tab == Tab.Guide && In.Pressed(Keys.U)) || (In.RightPressed && !OnPack(In.Mouse)))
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
            if (In.Pressed(Keys.D8) || In.Pressed(Keys.F8)) SwitchTab(Tab.Quests);
            if (In.Pressed(Keys.D9) || In.Pressed(Keys.F9)) SwitchTab(Tab.Album);
            if (In.Pressed(Keys.D0) || In.Pressed(Keys.F10)) SwitchTab(Tab.Guide);
            if (In.Pressed(Keys.Q)) SwitchTab((Tab)(((int)_tab + TabCount - 1) % TabCount));
            if (In.Pressed(Keys.E)) SwitchTab((Tab)(((int)_tab + 1) % TabCount));
            for (int t = 0; t < TabCount; t++)
                if (In.LeftPressed && TabRect(t).Contains(In.Mouse)) SwitchTab((Tab)t);
        }

        _hoverText = null;
        _tipDef = null;
        _refusedT = Math.Max(0, _refusedT - dt);
        UpdateJournal(s, dt);
        switch (_tab)
        {
            case Tab.Bag: UpdateBag(s); break;
            case Tab.Craft:
                UpdateCats();
                UpdateCraft(s, ev, CraftList(s));
                break;
            case Tab.Decor: UpdateCraft(s, ev, DecorList); break;
            case Tab.Build: if (UpdateBuild(s)) return false; break;
            case Tab.Clothes: UpdateClothes(s, ev); break;
            case Tab.People: UpdatePeople(s, dt); break;
            case Tab.Quests: UpdateQuests(s, dt); break;
            case Tab.Guide: UpdateGuide(s, dt); break;
        }
        return true;
    }

    void SwitchTab(Tab t)
    {
        if (_tab == t) return;
        _tabDir = t > _tab ? 1 : -1;
        _tabT = 0;
        // (What's looked for goes along between crafting and decorations.)
        StopFinding(clear: !(_tab is Tab.Craft or Tab.Decor && t is Tab.Craft or Tab.Decor));
        _tab = t;
        _listSel = _listScroll = 0; _listScrollF = 0;
        _pageScroll = 0; _pageScrollF = 0;
        _pickGiver = true;
        (_letterT, _letterOf) = (0, -1);
        (_guideT, _guideShow) = (0, true);
        _pack.Nudge(-_tabDir * 150);
        Sfx("select", 0.6f);
    }

    public void Close(GameState s)
    {
        ReturnHeld(s);
        Sfx(_chest != null ? "chestshut" : "packshut", 0.65f);
        BeginClose();
        _flights.Clear();
        StopFinding(clear: false);
        Hud.Fresh.Clear();
    }

    void ReturnHeld(GameState s)
    {
        if (_held == null) return;
        int left = Inventory.AddTo(s.Inventory.Slots, _held.Id, _held.Count);
        if (left > 0 && _chest != null && !_held.Def.Bound) left = Inventory.AddTo(_chest, _held.Id, left);
        if (left > 0 && ItemDb.IsUnique(_held.Id)) Dropped.Add(new ItemStack(_held.Id, left)); // at the farmer's feet
        else if (left > 0) s.Shipped.Add(new ItemStack(_held.Id, left)); // nowhere to go: it goes to the bin, not the void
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
        else if (In.Pressed(PadMap.HalfKey)) Move(s, _cursor, false, half: true);

        var (arr, idx) = SlotRef(_cursor, s);
        if (hover >= 0 && SlotRef(hover, s) is var (harr, hidx) && harr[hidx] is { } under && _held == null)
        {
            _tipDef = under.Def;
            _tipSlot = hover;
        }
        else if (ByPad && _held == null && arr[idx] is { } chosen && _cursor != TrashIndex) (_tipDef, _tipSlot) = (chosen.Def, _cursor);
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

    Vector2 HandPos => DevSwing
        ? new Vector2(Box.Center.X + MathF.Sin(_sinceOpen * 9) * 80, Box.Y + 110)
        : ByPad ? SlotRect(_cursor).Center.ToVector2() + new Vector2(5, -7)
        : new(In.Mouse.X, In.Mouse.Y);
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
        if (_held != null && before[handKey].Id == null) _dangle.Hang(_heldPos);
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

    /// <summary>Sparkles burst from each slot as its picture fades in, and across the page on the other tabs.</summary>
    void UpdateReveal(float dt, GameState s)
    {
        UpdateSparkles(dt);
        if (_closeT > 0 || !_pack.Showing) return;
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
            if (_bared[i] >= 0 || !Bared(SlotRect(i))) continue;
            _bared[i] = _sinceOpen;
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
    /// <param name="within">Going from slot to slot, the card lies under them all instead of over the next one.</param>
    void DrawTip(SpriteBatch sb, GameState s, ItemDef d, Rectangle slot, float a, Rectangle? within = null)
    {
        var f = Ui.Font;
        const int w = 176;
        var body = f.Wrap(PadMap.Words(d.Description), w - 12);
        var stats = new List<(string Text, bool First)>();
        foreach (var line in ItemInfo.Stats(d, s)) stats.AddRange(f.Wrap(line, w - 18).Select((t, i) => (t, i == 0)));
        string? price = d.Sellable ? $"Sells for {d.SellPrice}g" : null;
        int h = 6 + 12 + 10 + body.Count * 10 + (stats.Count > 0 ? 4 + stats.Count * 10 : 0) + (price != null ? 12 : 0) + 4;
        int x = slot.Right + 6, y = slot.Y - 4;
        if (within is { } page) (x, y) = (page.Center.X - w / 2, SlotRect(Inventory.ChestSize + Inventory.Size - 1).Bottom + 5);
        else if (x + w > HighmeadowGame.ViewW - 4) x = slot.X - 6 - w;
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
        if (ShopGrowth.RarityOf(d) is > Rarity.Common and var rare)
        {
            string how = rare.ToString();
            int hx = r.Right - 6 - f.Measure(how);
            f.Draw(sb, how, new Vector2(hx, ty), Rare.Ink(rare) * a);
            Rare.Gem(sb, hx - 10, ty + 1, rare, a, 0.5f);
        }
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
        string text = $"{d.Name}: {PadMap.Words(d.Description)}";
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

    bool ActionPressed => In.Confirm || (In.LeftPressed && ActionButton.Contains(In.Mouse));

    /// <summary>The Craft tab's filter (the dev views set it).</summary>
    public CraftCat Category { get => _cat; set => _cat = value; }

    IReadOnlyList<Recipe> CraftList(GameState s) => RecipeDb.Search(RecipeDb.Of(Known(s, RecipeDb.Crafting), _cat), _find.Text);
    IReadOnlyList<Recipe> DecorList => RecipeDb.Search(RecipeDb.Decor, _find.Text);

    // ───────────────────────── Looking for something ─────────────────────────

    readonly SearchBox _find = new();
    static Rectangle FindBox => new(Inside.X + 4, Inside.Y + 1, 118, 13);

    /// <summary>What's written in the search box, for the bot; and written into it, for a screenshot.</summary>
    public string Finding => _find.Text;
    public void DevFind(string text) => _find.Write(text);

    void StopFinding(bool clear)
    {
        if (_find.Typing) _g.Typing = false;
        if (clear) _find.Clear();
        else _find.Stop();
    }

    /// <summary>
    /// The search box over the list. While something's being written there the letters go in it and turn no pages, and only
    /// the arrows, the wheel and the mouse still work the list. True as long as that has the say.
    /// </summary>
    bool Find(GameState s, List<GameEvent> ev, float dt)
    {
        bool was = _find.Typing;
        if (_find.Update(In, FindBox, dt, (n, v) => Sfx(n, v)))
        {
            // The whole book is looked through, not just the page of it that lies open.
            if (_find.Text.Length == 1) _cat = CraftCat.All;
            _listSel = _listScroll = 0; _listScrollF = 0;
        }
        _g.Typing = _find.Typing;
        if (!was && !_find.Typing) return false;
        var list = _tab == Tab.Craft ? CraftList(s) : DecorList;
        if (was && _find.Typing && list.Count > 0)
        {
            int step = (In.Pressed(Keys.Down) ? 1 : 0) - (In.Pressed(Keys.Up) ? 1 : 0);
            if (step != 0)
            {
                _listSel = (_listSel + step + list.Count) % list.Count;
                if (_listSel < _listScroll) _listScroll = _listSel;
                if (_listSel >= _listScroll + ListRows) _listScroll = _listSel - ListRows + 1;
                Sfx("select", 0.4f);
            }
            if (In.Wheel != 0) _listScroll = Math.Clamp(_listScroll - In.Wheel, 0, Math.Max(0, list.Count - ListRows));
        }
        // (A click beside it is meant for what's there.)
        return !(In.LeftPressed && !_find.Typing);
    }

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
        if (_making != null && _making != r) StopMaking(); // (something else was picked)
        bool atOnce = s.IsCreative || r.Station == Station.Furnace || !s.HasIngredients(r) || !_near.Contains(r.Station);
        if (ActionPressed && _making == null)
        {
            int times = In.Shift ? 5 : 1;
            if (atOnce)
            {
                for (int i = 0; i < times; i++)
                    if (!s.Craft(r, _near, ev)) break;
            }
            else (_making, _makingLeft, _makingT, _makingFast) = (r, times, 0, false);
        }
        else if (ActionPressed) _makingLeft = Math.Min(_makingLeft + (In.Shift ? 5 : 1), 20); // another one while the first is still being made
        if (_making == null) return;
        _makingT += _dt / (MakeSeconds(r) * (_makingFast ? 0.55f : 1));
        if (_makingT < 1) return;
        _makingT = 0;
        bool made = s.Craft(r, _near, ev);
        // One after the other, for as long as the button's held down.
        bool held = In.ConfirmHeld || In.LeftDown && ActionButton.Contains(In.Mouse);
        _makingFast = true;
        if (--_makingLeft <= 0 && held) _makingLeft = 1;
        if (!made || _makingLeft <= 0 || !s.HasIngredients(r)) StopMaking();
    }

    /// <summary>What's being made just now, how many more after it, and how far on it is.</summary>
    Recipe? _making;
    int _makingLeft;
    float _makingT, _dt;
    bool _makingFast;
    public bool Making => _making != null;

    void StopMaking() => (_making, _makingLeft, _makingT) = (null, 0, 0);

    /// <summary>How long the hands are busy with it. (A furnace does its work by itself, and takes its own time.)</summary>
    static float MakeSeconds(Recipe r) => r.Station switch
    {
        Station.Hand => 0.35f,
        Station.Workbench => 0.5f,
        Station.Campfire or Station.Cauldron or Station.Keg => 0.8f,
        _ => 0.65f,
    };

    /// <summary>For screenshots: the Nth in the list, with the list scrolled to it.</summary>
    public void DevChoose(int n)
    {
        _listSel = n;
        _listScroll = Math.Max(0, n - ListRows + 1);
        _listScrollF = _listScroll;
    }

    bool UpdateBuild(GameState s)
    {
        var list = BlueprintDb.All;
        int sel = UpdateList(list.Count);
        if (sel < 0 || !ActionPressed) return false;
        var bp = list[sel];
        if (InOwnHouse(s))
        {
            // Indoors it's the house itself that's built on.
            WantsFitting = true;
            ReturnHeld(s);
            BeginClose();
            Hud.Fresh.Clear();
            Sfx("menu");
            return true;
        }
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
        Ui.Dim(sb, 0.45f * Dimmed);
        DrawPack(sb);
        // The pages are there from when the flap begins to lift until it's down over them again.
        if (_pack.Showing && !_pack.Shut) DrawPages(sb, s, time);
        DrawShut(sb);
        DrawDust(sb);
        _journal.Draw(sb, s);
        _album.Draw(sb, s);
        if (!_pack.Showing || _pack.Leaving) return;
        DrawLetter(sb, s, time);
        if (_tab == Tab.Guide) _prizeTip = null;
        DrawGuideSheet(sb, s, time);
        if (_tab == Tab.Guide && _prizeTip is { } tip) DrawPrizeTip(sb, tip.Name, tip.Text, tip.X, tip.Y);
        DrawOver(sb, s);
    }

    /// <summary>The open page, its tabs and the band over them.</summary>
    void DrawPages(SpriteBatch sb, GameState s, float time)
    {
        var motion = Matrix.CreateTranslation(0, MathF.Round(_pack.Below), 0);
        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: motion);
        (_xf, _within) = (motion, null);
        DrawBand(sb, s);
        if (_chest == null) DrawTabs(sb);
        var f = Ui.Font;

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
            case Tab.Decor: DrawCraft(sb, s, time, DecorList, "Decorations"); break;
            case Tab.Build: DrawBuild(sb, s, time); break;
            case Tab.Clothes: DrawClothes(sb, s, time); break;
            case Tab.People: DrawPeople(sb, s, time); break;
            case Tab.Quests: DrawQuests(sb, s, time); break;
            case Tab.Guide: DrawGuide(sb); break;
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

        DrawSparkles(sb);
        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp);
        (_xf, _within) = (Matrix.Identity, null);
    }

    /// <summary>What lies over it all: the key hints under the pack, the card about what's under the mouse, and the stack in the hand.</summary>
    void DrawOver(SpriteBatch sb, GameState s)
    {
        var f = Ui.Font;
        var box = Box;
        var hints = _tab switch
        {
            Tab.Bag when Pads.InUse => new[] { ("Click", _held != null ? "put" : "lift"), ("Half", _held != null ? "put one" : "half"), ("Shift", "hold: send"), ("F", "star"), ("Del", "trash"), _chest == null ? ("Q E", "tabs") : ("Esc", "close") },
            Tab.Bag when Pages > 1 && _chest == null => new[] { ("Click", "move"), ("Shift", "send"), ("Del", "trash"), ("PgUp PgDn", "pages"), ("Tab", "close") },
            Tab.Bag => _chest != null ? new[] { ("Click", "move"), ("Shift", "send across"), ("F", "star"), ("Tab", "close") } : new[] { ("Click", "move"), ("Shift", "send"), ("F", "star"), ("Del", "trash"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Craft or Tab.Decor when _find.Typing => new[] { ("Type", "what you're looking for"), ("Enter", "done"), ("Esc", "clear") },
            Tab.Craft => new[] { ("Enter", "craft"), ("Shift", "x5"), ("F", "find"), ("Left Right", "sort"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Decor => new[] { ("Enter", "craft"), ("Shift", "x5"), ("F", "find"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Build => new[] { ("Enter", "choose spot"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Journey => new[] { ("Arrows", "turn pages"), ("Enter", "open"), ("Home", "what's in it"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Album => new[] { ("Arrows", "look"), ("Enter", "open"), ("PgUp PgDn", "turn pages"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.People => new[] { ("Up Down", "turn pages"), ("PgUp PgDn", "read on"), ("Q E", "tabs"), ("Tab", "close") },
            Tab.Guide => new[] { ("Up Down", "chapters"), ("Left Right", "read on"), ("Q E", "tabs"), ("U", "close") },
            Tab.Quests when _reading != null => new[] { ("Up Down", "read on"), ("F", "follow"), ("Left", "back"), ("Q E", "tabs"), ("L", "close") },
            Tab.Quests when _questRow >= 0 => new[] { ("Up Down", "which"), ("Enter", "read it"), ("F", "follow"), ("Left", "back"), ("Q E", "tabs"), ("L", "close") },
            Tab.Quests => new[] { ("Up Down", "whose"), ("Right", "their quests"), ("F", "follow"), ("Q E", "tabs"), ("L", "close") },
            _ => new[] { ("Click", "wear"), ("Q E", "tabs"), ("Tab", "close") },
        };
        if (_openT >= 1 && _journal.Lying) Ui.Hints(sb, _journal.HintsAt.X, _journal.HintsAt.Y, hints);
        else if (_openT >= 1 && _album.Lying) Ui.Hints(sb, _album.HintsAt.X, _album.HintsAt.Y, hints);
        else if (_openT >= 1) Ui.Hints(sb, box.Right - 2, Math.Min(box.Bottom + 13, HighmeadowGame.ViewH - 13), hints);

        if (_tipDef != null && _tab == Tab.Bag && _closeT <= 0 && _tipT > 0.25f) DrawTip(sb, s, _tipDef, SlotRect(_tipSlot), Math.Min(1, (_tipT - 0.25f) * 8), ByPad && _tipSlot < TorchIndex ? Inside : null);

        // The stack on the mouse, lifted off the page with a shadow under it.
        if (_held != null && _closeT <= 0)
        {
            var at = new Vector2(MathF.Round(_heldPos.X - 6), MathF.Round(_heldPos.Y - 6));
            float turn = MathF.Abs(_dangle.Angle) < 0.05f ? 0 : _dangle.Angle;
            sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 1 - (int)(turn * 14), (int)at.Y + 12, 18, 7), Color.Black * 0.3f);
            sb.Draw(Sprites.Icon(_held.Id), at + new Vector2(8, 2), null, Color.White, turn, new Vector2(8, 2), 1, SpriteEffects.None, 0);
            if (_held.Count > 1) f.DrawOutlined(sb, _held.Count.ToString(), at + new Vector2(10, 9), Color.White, Hex(0x2B1D14));
        }
    }

    IReadOnlyList<string> _favs = Array.Empty<string>();

    /// <summary>A slot's frame: the grid itself stays put while the pictures in it swell.</summary>
    void DrawFrame(SpriteBatch sb, GameState s, int i)
    {
        var r = SlotRect(i);
        bool selected = _cursor == i;
        sb.Draw((i < Inventory.ChestSize ? Art.Hole : Art.Pocket).Now, new Vector2(r.X, r.Y), Color.White);
        bool hotbarSelected = i >= Inventory.ChestSize && i < TorchIndex && i - Inventory.ChestSize == s.Inventory.Selected;
        if (selected)
        {
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xFFE9A8) * (i < Inventory.ChestSize ? 0.35f : 0.6f));
            sb.Draw(Art.Chosen.Now, new Vector2(r.X - 2, r.Y - 2), Color.White);
        }
        else if (hotbarSelected) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xC08C2A));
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
        var (up, appear) = Fall(i);
        if (appear <= 0) return;
        int isz = (int)MathF.Round(16 * m * pop);
        int lift = (int)MathF.Round((m - 1) * 7 + up);
        if (m > 1.05f) sb.Draw(Gfx.Glow, new Rectangle(r.X - 2, r.Bottom - 6, r.Width + 4, 6), Color.Black * Math.Min(0.3f, 0.5f * (m - 1)));
        if (Hud.Fresh.Contains(st.Id) && appear >= 0.7f) Hud.DrawFresh(sb, r, _fresh[i], _time, i);
        if (isz > 0) sb.Draw(Sprites.Icon(st.Id), new Rectangle(r.Center.X - isz / 2, r.Center.Y - isz / 2 - lift, isz, isz), Color.White * appear);
        if (appear < 0.7f || up > 3) return;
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
        }
        int bagTop = SlotRect(Inventory.ChestSize).Y;
        f.Draw(sb, "Hotbar", new Vector2(inside.X + 6, bagTop - 11), Gfx.TextMid);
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
            f.Draw(sb, "Bag", new Vector2(inside.X + 6, SlotRect(Inventory.ChestSize + Cols).Y - 11), Gfx.TextMid);
            DrawFarmerCard(sb, s, time, SlotRect(Inventory.ChestSize + Inventory.Size - 1).Bottom + 6);
            var bin = SlotRect(TrashIndex);
            f.Draw(sb, "Trash", new Vector2(bin.X - f.Measure("Trash") - 4, bin.Y + 5), Gfx.TextMid);
            var tr = SlotRect(TorchIndex);
            f.Draw(sb, "Torch box", new Vector2(tr.Right + 5, tr.Y + 1), Gfx.TextMid);
            f.Draw(sb, Pads.InUse ? "lit in the dark" : "lit in the dark (T)", new Vector2(tr.Right + 5, tr.Y + 10), Ui.Muted);
        }
        DrawSlots(sb, s);
    }

    /// <summary>The farmer, and how the year is going: under the bag when no chest is open.</summary>
    void DrawFarmerCard(SpriteBatch sb, GameState s, float time, int y)
    {
        var f = Ui.Font;
        var inside = Inside;
        Ui.Rule(sb, inside.X + 6, y, inside.Width - 12);
        // The farmer in a photograph of the farm as it looks now, stuck into the pack.
        var stage = new Rectangle(inside.X + 8, y + 5, 44, 58);
        sb.Fill(new Rectangle(stage.X - 1, stage.Y + 3, 48, 60), Color.Black * 0.16f);
        sb.Draw(Art.Photo[(int)s.Clock.Season].Now, new Vector2(stage.X - 2, stage.Y - 1), Color.White);
        int frame = ((int)(time * 4) % 4) switch { 0 => 1, 2 => 2, _ => 0 };
        sb.Draw(Gfx.Glow, new Rectangle(stage.X + 8, stage.Bottom - 11, 28, 8), Color.Black * 0.35f);
        sb.Draw(Sprites.FarmerSheet(s.Look), new Vector2(stage.X + 6, stage.Bottom - 54), Sprites.FarmerFrame(0, frame),
            Color.White, 0, Vector2.Zero, 2, SpriteEffects.None, 0);

        int x = stage.Right + 8, col2 = x + (inside.Right - 10 - x) / 2 + 6;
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

    /// <summary>
    /// How the words about a thing and the list of what it takes share the room under its picture: how high a line of writing is,
    /// where the list begins and how far apart its rows are. With little to say it's airy, with much it moves together, so
    /// that nothing is ever cut off. (Fits: whether it all has room, which the self-play checks for everything there is.)
    /// </summary>
    static (int Line, int NeedsAt, int Pitch, bool Fits) SharePane(int lines, int needs, int from, int to, int airy = 0)
    {
        if (airy > 0 && from + lines * 10 <= airy - 8 && airy + needs * 16 - 6 <= to) return (10, airy, 16, true);
        foreach (var (line, gap, pitch) in new[] { (10, 9, 16), (10, 7, 15), (9, 6, 14), (9, 5, 13), (9, 4, 12) })
            if (from + lines * line + gap + needs * pitch - 5 <= to) return (line, from + lines * line + gap, pitch, true);
        return (9, from + lines * 9 + 4, 12, false);
    }

    /// <summary>How wide the pane beside a list is, for writing.</summary>
    const int PaneW = W - 28 - 132 - 8;
    static int PaneFoot => Inside.Bottom - 24;

    /// <summary>Whatever has more to say on the crafting and building pages than there's room for.</summary>
    internal static IEnumerable<string> TooLong()
    {
        var f = Ui.Font;
        foreach (var r in RecipeDb.All)
            if (!SharePane(f.Wrap(r.Def.Description, PaneW).Count, r.Needs.Count(), Inside.Y + 46, PaneFoot).Fits) yield return $"craft page, {r.Output}: {r.Def.Description}";
        foreach (var bp in BlueprintDb.All)
            if (!SharePane(f.Wrap(bp.Description, PaneW).Count, bp.Needs.Length, Inside.Y + 6 + BuildPicture + 5, PaneFoot).Fits) yield return $"build page, {bp.Name}: {bp.Description}";
        foreach (var c in ClothingDb.All)
            if (f.Wrap($"{c.Name}: {c.Description}", Inside.Width - 12).Count > 3) yield return $"clothes, {c.Id}: {c.Description}";
        foreach (var p in Guide.All)
        {
            if (f.Measure(p.Name) > GuideListW - 6 - 21) yield return $"guide, the list: {p.Name}";
            if (f.Measure(p.About) > GuideW - 45) yield return $"guide, {p.Id}: {p.About}";
        }
    }

    /// <summary>How high a building's picture may be on its page.</summary>
    const int BuildPicture = 54;

    void DrawNeeds(SpriteBatch sb, GameState s, IEnumerable<Need> needs, int x, int y, int pitch = 16)
    {
        var f = Ui.Font;
        foreach (var n in needs)
        {
            int have = s.Inventory.Count(n);
            bool ok = have >= n.Count;
            string icon = n.Item switch { "#fish" => "perch", "#milk" => "milk", "#meat" => "venison", Berries.Any => "raspberry", _ => n.Item };
            sb.Draw(Sprites.Icon(icon), new Vector2(x, y - 4), Color.White);
            string c = $"{Math.Min(have, 999)}/{n.Count}";
            f.Draw(sb, Short(n.Name, Inside.Right - 13 - f.Measure(c) - (x + 18)), new Vector2(x + 18, y), Gfx.TextDark);
            f.Draw(sb, c, new Vector2(Inside.Right - 10 - f.Measure(c), y), ok ? Hex(0x3F8236) : Hex(0xB5452F));
            y += pitch;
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
        int paren = title.IndexOf(" (", StringComparison.Ordinal);
        _find.Draw(sb, FindBox, "Find " + (_cat == CraftCat.All || _tab == Tab.Decor ? _tab == Tab.Decor ? "decorations" : "a recipe" : (paren < 0 ? title : title[..paren]).ToLowerInvariant()), In.Mouse);
        if (list.Count == 0)
        {
            sb.Fill(new Rectangle(inside.X + 126, inside.Y + 4, 1, inside.Height - 8), LiningDark);
            string tell = _find.Text.Length == 0 ? "Nothing here yet." : $"There's nothing called \"{_find.Text}\" here.";
            // It may be on one of the other pages.
            if (_find.Text.Length > 0)
            {
                int beside = _tab == Tab.Craft ? DecorList.Count : RecipeDb.Search(Known(s, RecipeDb.Crafting), _find.Text).Count;
                int sorted = _tab == Tab.Craft && _cat != CraftCat.All ? RecipeDb.Search(Known(s, RecipeDb.Crafting), _find.Text).Count : 0;
                if (sorted > 0) tell += $" But there {(sorted == 1 ? "is one" : $"are {sorted}")} among all the recipes.";
                else if (beside > 0) tell += $" But there {(beside == 1 ? "is one" : $"are {beside}")} {(_tab == Tab.Craft ? "with the decorations, one page on" : "under crafting, one page back")}.";
            }
            var told = f.Wrap(tell, 112);
            for (int i = 0; i < told.Count; i++) f.Draw(sb, told[i], new Vector2(inside.X + 7, inside.Y + 22 + i * 10), Ui.Muted);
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
        // Its name and where it's made, beside its picture, on as many lines as they need.
        int room = inside.Right - x - 38 - 4;
        var name = f.Wrap(cur.Def.Name, room);
        var made = f.Wrap(where, room);
        int ty = y + Math.Max(-2, (34 - (name.Count + made.Count) * 10) / 2);
        foreach (string line in name) { f.Draw(sb, line, new Vector2(x + 38, ty), Gfx.TextDark); ty += 10; }
        foreach (string line in made) { f.Draw(sb, line, new Vector2(x + 38, ty), near ? Gfx.TextMid : Hex(0xB5452F)); ty += 10; }
        var lines = f.Wrap(PadMap.Words(cur.Def.Description), PaneW);
        var share = SharePane(lines.Count, cur.Needs.Count(), y + 40, PaneFoot, airy: y + 80);
        for (int i = 0; i < lines.Count; i++) f.Draw(sb, lines[i], new Vector2(x, y + 40 + i * share.Line), Gfx.TextMid);
        DrawNeeds(sb, s, cur.Needs, x, share.NeedsAt, share.Pitch);
        bool ready = near && s.HasIngredients(cur);
        if (cur.Station == Station.Furnace)
        {
            f.Draw(sb, near ? $"{FurnaceMenu.Span(Smelting.RealSeconds(cur))} in the fire" : "", new Vector2(x, ActionButton.Y + 4), Ui.Muted);
            DrawButton(sb, "Smelt", ready, time);
            return;
        }
        if (_making == cur)
        {
            // The button fills up while it's being made.
            var b = ActionButton;
            DrawButton(sb, "", false, time);
            int w = (int)((b.Width - 2) * Math.Clamp(_makingT, 0, 1));
            sb.Fill(new Rectangle(b.X + 1, b.Y + 1, w, b.Height - 2), Hex(0xE8902E));
            sb.Fill(new Rectangle(b.X + 1, b.Y + 1, w, 2), Hex(0xFFD27A));
            if (w > 1) sb.Fill(new Rectangle(b.X + w, b.Y + 1, 1, b.Height - 2), Hex(0xFFF3C8));
            f.DrawCentered(sb, _makingLeft > 1 ? $"{_makingLeft} to go" : "Making...", new Vector2(b.Center.X, b.Y + 4), Color.White);
            return;
        }
        DrawButton(sb, "Craft", ready, time);
    }

    void DrawBuild(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var list = BlueprintDb.All;
        var inside = Inside;
        f.Draw(sb, "Buildings", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);
        var top = ListRow(0);
        Scroller.BeginClip(sb, new Rectangle(top.X - 1, top.Y - 1, top.Width + 2, ListRows * 18 + 1), _xf, _within);
        int from = Math.Max(0, (int)MathF.Floor(_listScrollF));
        for (int i = from; i < Math.Min(list.Count, from + ListRows + 1); i++)
            DrawListRow(sb, 0, list[i].Kind switch
            {
                BuildingKind.Coop => "egg", BuildingKind.Barn => "milk", BuildingKind.Greenhouse => "tomato", BuildingKind.Workshop => "sledgehammer", BuildingKind.Treehouse => "pine_cone",
                BuildingKind.Windmill => "flour", BuildingKind.FishPond => "fishing_rod", BuildingKind.HotSpring => "moon_jar", BuildingKind.Watchtower => Heirlooms.Bow, _ => "bed",
            }, list[i].Name, s.CanAfford(list[i]), i == _listSel, time, (int)MathF.Round((i - _listScrollF) * 18));
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(top.Right + 1, top.Y, 3, ListRows * 18 - 1), _listScrollF, ListRows, list.Count);

        var bp = list[Math.Clamp(_listSel, 0, list.Count - 1)];
        int x = inside.X + 132, y = inside.Y + 6;
        sb.Fill(new Rectangle(x - 6, inside.Y + 4, 1, inside.Height - 8), LiningDark);
        var (tex, height) = Sprites.BuildingSprite(bp.Kind, (int)s.Clock.Season);
        float scale = Math.Min(1f, Math.Min(54f / tex.Width, (float)BuildPicture / height));
        int pw = (int)(tex.Width * scale), ph = (int)(tex.Height * scale);
        sb.Draw(tex, new Rectangle(x, y, pw, ph), Color.White);
        if (bp.Kind == BuildingKind.Windmill)
        {
            int sail = (int)(Sprites.SailSize * scale);
            sb.Draw(Sprites.MillSails[(int)(time * 5) % Sprites.SailFrames], new Rectangle(x + (int)(Sprites.MillHub.X * scale) - sail / 2, y + (int)(Sprites.MillHub.Y * scale) - sail / 2, sail, sail), Color.White);
        }
        int tx = x + pw + 8;
        f.Draw(sb, bp.Name, new Vector2(tx, y + 2), Gfx.TextDark);
        string size = $"{bp.W} x {bp.H} tiles";
        f.Draw(sb, size, new Vector2(tx, y + 14), Ui.Muted);
        // The description gets the whole width of the pane, under the picture.
        int dy = y + Math.Max(ph, 42) + 5;
        var lines = f.Wrap(PadMap.Words(bp.Description), PaneW);
        var share = SharePane(lines.Count, bp.Needs.Length, dy, PaneFoot);
        for (int i = 0; i < lines.Count; i++) f.Draw(sb, lines[i], new Vector2(x, dy + i * share.Line), Gfx.TextMid);
        // The price beside the picture; what else it takes, under the words.
        sb.Draw(Sprites.Coin, new Vector2(tx, y + 32), Color.White);
        f.Draw(sb, $"{bp.Gold}g", new Vector2(tx + 14, y + 32), s.Gold >= bp.Gold ? Hex(0x3F8236) : Hex(0xB5452F));
        DrawNeeds(sb, s, bp.Needs, x, share.NeedsAt, share.Pitch);
        bool indoors = InOwnHouse(s);
        if (!_canBuild)
        {
            var why = f.Wrap(indoors ? "In here: rooms, wallpaper..." : "Build outside, on the farm.", 114);
            for (int i = 0; i < why.Count; i++) f.Draw(sb, why[i], new Vector2(inside.X + 6, inside.Bottom - 5 - (why.Count - i) * 10), indoors ? Hex(0x3F8236) : Hex(0xB5452F));
        }
        DrawButton(sb, indoors ? "Do up" : "Place", indoors || _canBuild && s.CanAfford(bp), time);
    }

    void DrawClothes(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var inside = Inside;
        // The farmer, turning slowly, at double size.
        var frame = new Rectangle(inside.X + 6, inside.Y + 8, 64, 92);
        sb.Fill(new Rectangle(frame.X - 1, frame.Y + 1, 68, 96), Color.Black * 0.16f);
        sb.Draw(Art.BigPhoto[(int)s.Clock.Season].Now, new Vector2(frame.X - 2, frame.Y - 2), Color.White);
        sb.Draw(Gfx.Glow, new Rectangle(frame.X + 16, frame.Y + 80, 32, 9), Color.Black * 0.35f);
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
            for (int i = 0; i < more.Count; i++)
                f.Draw(sb, more[i], new Vector2(inside.X + 78, inside.Y + 104 + i * 9), Ui.Muted);
        }
    }
}
