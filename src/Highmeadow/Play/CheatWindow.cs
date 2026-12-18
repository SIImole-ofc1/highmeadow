using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The cheat window, opened with /: in a creative world for everyone, and in any world for the game's
/// owner (and for whoever the owner hands it to). Items: every item there is, with a search box (click
/// for a full stack, right-click or Shift for one). Player: speed, flying, being unhurt, levels, every
/// piece of clothing. World: the hour, the clock, the weather, night monsters, crops and quick trips.
/// Admin, for the owner: gold, items, powers, healing, monsters, trips and sending home, for any farmer.
/// </summary>
public sealed class CheatWindow
{
    public enum Tab { Items, Player, World, Admin }
    static readonly string[] TabNames = { "Items", "Player", "World", "Admin" };
    static readonly string[] GroupLabels = { "All", "Tools", "Seeds", "Food", "Mats", "Place", "Wear" };

    /// <summary>What the scene should do after an update.</summary>
    public enum Ask { None, Close, Travel, LevelUp, Admin, Announce }

    /// <summary>Who's in the world, for the Admin tab: id, name, whether it's the owner, whether it's this farmer.</summary>
    public readonly record struct Farmer(byte Id, string Name, bool Owner, bool Me, bool Host);

    public static readonly string[] Places = { "Home", "Village", "Baba Yaga", "Castle", "Crypt" };
    public static readonly int[] GoldChoices = { 100, 1_000, 10_000, 100_000 };
    public static readonly MonsterKind[] SummonKinds =
        { MonsterKind.Slime, MonsterKind.Gnome, MonsterKind.Skeleton, MonsterKind.Bat, MonsterKind.Wolf, MonsterKind.Ghost, MonsterKind.Mage, MonsterKind.Mimic, MonsterKind.Spider, MonsterKind.Weaver };
    static readonly string[] PowerNames = { "Flying", "Speed x2", "Can't be hurt", "Cheat window" };

    /// <summary>The Admin tab's (or World tab's) request, when <see cref="Update"/> says <see cref="Ask.Admin"/>.</summary>
    public AdminAction Action { get; private set; }
    public byte Target { get; private set; }
    public int Arg { get; private set; }

    /// <summary>Whose window this is: the owner sees the Admin tab; a creative world says so; a gift from the owner hides World.</summary>
    bool _owner, _creative;
    Func<IReadOnlyList<Farmer>> _farmers = () => Array.Empty<Farmer>();
    Func<byte, AdminPower, bool> _hasPower = (_, _) => false;
    int _who, _gold = 1, _power, _help, _summon, _trip;
    readonly List<Tab> _tabs = new() { Tab.Items, Tab.Player, Tab.World };

    Tab _tab;
    int _group, _scroll, _cursor, _row, _place;
    float _scrollF, _caret, _openT;
    string _search = "";
    bool _justOpened;
    List<ItemDef> _items = new();
    string? _flash;
    float _flashT;

    /// <summary>Where the farmer asked to go, from <see cref="Places"/>.</summary>
    public string Destination => Places[_place];

    const int W = 420, H = 244, Cols = 18, Pitch = 21, VisRows = 7;
    static Rectangle Box => Ui.Center(W, H);
    static Rectangle TabRect(int t) => new(Box.X + 14 + t * 64, Box.Y + 22, 60, 14);
    static Rectangle AdminRow(int i) => new(Box.X + 24, Box.Y + 46 + i * 17, W - 48, 16);
    static Rectangle SearchBox => new(Box.X + 14, Box.Y + 44, 150, 14);
    static Rectangle GroupRect(int g) => new(Box.X + 170 + g * 34, Box.Y + 44, 32, 14);
    static Rectangle Cell(int i) => new(Box.X + 22 + i % Cols * Pitch, Box.Y + 66 + i / Cols * Pitch, 18, 18);
    static Rectangle RowRect(int i) => new(Box.X + 24, Box.Y + 50 + i * 19, W - 48, 17);

    /// <summary>Opens the window. The owner gets the Admin tab, with the farmers here and the powers already given.</summary>
    public void Open(bool creative = true, bool owner = false, Func<IReadOnlyList<Farmer>>? farmers = null, Func<byte, AdminPower, bool>? hasPower = null)
    {
        _creative = creative;
        _owner = owner;
        _farmers = farmers ?? (() => Array.Empty<Farmer>());
        _hasPower = hasPower ?? ((_, _) => false);
        _tabs.Clear();
        _tabs.AddRange(new[] { Tab.Items, Tab.Player });
        if (creative || owner) _tabs.Add(Tab.World);
        if (owner) _tabs.Add(Tab.Admin);
        if (!_tabs.Contains(_tab)) _tab = Tab.Items;
        _justOpened = true;
        _openT = 0;
        _flash = null;
        Refresh();
    }

    /// <summary>For screenshots: a tab, and something typed in the search box.</summary>
    public void DevShow(Tab tab, string search)
    {
        _tab = tab;
        _search = search;
        _row = tab == Tab.Player ? 1 : 0;
        Refresh();
    }

    void Refresh()
    {
        _items = Creative.Items(_group, _search);
        _cursor = Math.Clamp(_cursor, 0, Math.Max(0, _items.Count - 1));
        _scroll = Math.Clamp(_scroll, 0, MaxScroll);
    }

    int MaxScroll => Math.Max(0, (_items.Count + Cols - 1) / Cols - VisRows);

    void Say(string text)
    {
        _flash = text;
        _flashT = 2.2f;
    }

    public Ask Update(float dt, Input input, GameState s, Action<string, float> sound)
    {
        _openT = Math.Min(1, _openT + dt * 6);
        _caret += dt;
        _flashT = Math.Max(0, _flashT - dt);
        var typed = _justOpened ? Array.Empty<char>() : (IEnumerable<char>)input.Typed;
        _justOpened = false;

        if (input.Cancel || typed.Contains('/') || input.RightPressed && !Box.Contains(input.Mouse))
        {
            sound("menu", 0.6f);
            return Ask.Close;
        }
        int at = Math.Max(0, _tabs.IndexOf(_tab)), n = _tabs.Count;
        if (input.Pressed(Keys.Tab) || input.Pressed(Keys.PageDown)) SetTab(_tabs[(at + 1) % n], sound);
        if (input.Pressed(Keys.PageUp)) SetTab(_tabs[(at + n - 1) % n], sound);
        for (int t = 0; t < n; t++)
            if (input.LeftPressed && TabRect(t).Contains(input.Mouse)) SetTab(_tabs[t], sound);

        return _tab switch
        {
            Tab.Items => UpdateItems(dt, input, s, sound, typed),
            Tab.Player => UpdatePlayer(input, s, sound),
            Tab.Admin => UpdateAdmin(input, s, sound),
            _ => UpdateWorld(input, s, sound),
        };
    }

    void SetTab(Tab t, Action<string, float> sound)
    {
        if (t == _tab) return;
        _tab = t;
        _row = 0;
        sound("select", 0.5f);
    }

    Ask UpdateItems(float dt, Input input, GameState s, Action<string, float> sound, IEnumerable<char> typed)
    {
        // Letters go into the search box: the item list narrows as you type.
        bool changed = false;
        foreach (char c in typed)
        {
            if (c == '\b') { if (_search.Length > 0) { _search = _search[..^1]; changed = true; } }
            else if (_search.Length < 20 && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\''))
            {
                _search += c;
                changed = true;
            }
            _caret = 0;
        }
        for (int g = 0; g < Creative.Groups.Length; g++)
            if (input.LeftPressed && GroupRect(g).Contains(input.Mouse) && _group != g)
            {
                _group = g;
                changed = true;
                sound("select", 0.5f);
            }
        if (changed)
        {
            _scroll = 0;
            _cursor = 0;
            Refresh();
        }

        // Arrow keys walk the grid (the letters are for searching).
        int n = _items.Count;
        if (n > 0)
        {
            if (input.Pressed(Keys.Left)) _cursor = Math.Max(0, _cursor - 1);
            if (input.Pressed(Keys.Right)) _cursor = Math.Min(n - 1, _cursor + 1);
            if (input.Pressed(Keys.Up)) _cursor = Math.Max(0, _cursor - Cols);
            if (input.Pressed(Keys.Down)) _cursor = Math.Min(n - 1, _cursor + Cols);
            int row = _cursor / Cols;
            if (input.Pressed(Keys.Up) || input.Pressed(Keys.Down) || input.Pressed(Keys.Left) || input.Pressed(Keys.Right))
            {
                if (row < _scroll) _scroll = row;
                if (row >= _scroll + VisRows) _scroll = row - VisRows + 1;
            }
        }
        if (input.Wheel != 0) _scroll = Math.Clamp(_scroll - input.Wheel, 0, MaxScroll);
        Scroller.Ease(ref _scrollF, _scroll, dt);

        int? give = null;
        bool one = input.Shift;
        for (int v = 0; v < VisRows * Cols; v++)
        {
            int i = _scroll * Cols + v;
            if (i >= n) break;
            if (!Cell(v).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _cursor = i;
            if (input.LeftPressed) give = i;
            if (input.RightPressed) { give = i; one = true; }
        }
        if (input.Pressed(Keys.Enter) && n > 0) give = _cursor;
        if (give is { } gi && gi < n)
        {
            var d = _items[gi];
            int got = Creative.Give(s, d, one);
            if (got > 0)
            {
                sound("pickup", 0.6f);
                Say(d.Kind == ItemKind.Clothing ? $"{d.Name}: in your wardrobe (backpack, Clothes)" : $"+{got} {d.Name}");
            }
            else
            {
                sound("fail", 0.5f);
                Say(d.Kind == ItemKind.Clothing ? $"You already have the {d.Name}." : "Your backpack is full. Empty it on the Player tab.");
            }
        }
        return Ask.None;
    }

    // ───────────────────────── Player and World: rows of switches ─────────────────────────

    const int PlayerRows = 6, WorldRows = 6;

    int MoveRows(Input input, int count, Action<string, float> sound)
    {
        if (input.MenuUp) { _row = (_row + count - 1) % count; sound("select", 0.4f); }
        if (input.MenuDown) { _row = (_row + 1) % count; sound("select", 0.4f); }
        int change = (input.MenuLeft ? -1 : 0) + (input.MenuRight ? 1 : 0);
        for (int i = 0; i < count; i++)
        {
            var r = RowRect(i);
            if (!r.Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _row = i;
            if (input.LeftPressed) change = input.Mouse.X < r.X + 250 ? -1 : 1;
        }
        if (input.Confirm || input.Pressed(Keys.E)) change = 2; // a press: buttons go, switches flip
        return change;
    }

    Ask UpdatePlayer(Input input, GameState s, Action<string, float> sound)
    {
        int ch = MoveRows(input, PlayerRows, sound);
        if (ch == 0) return Ask.None;
        var c = s.Cheats;
        sound("select", 0.6f);
        switch (_row)
        {
            case 0:
            {
                var sp = Cheats.SpeedChoices;
                int at = Math.Max(0, Array.IndexOf(sp, c.Speed));
                c.Speed = sp[Math.Clamp(at + (ch == 2 ? 1 : ch), 0, sp.Length - 1)];
                break;
            }
            case 1: c.Fly = !c.Fly; break;
            case 2: c.Unhurt = !c.Unhurt; break;
            case 3: return Ask.LevelUp;
            case 4:
                int got = Creative.AllClothes(s);
                Say(got > 0 ? $"{got} new clothes in your wardrobe." : "You have every piece of clothing already.");
                break;
            case 5:
                for (int i = Inventory.HotbarSize; i < s.Inventory.Slots.Length; i++) s.Inventory.Slots[i] = null;
                Say("Emptied the bag. The hotbar is as it was.");
                break;
        }
        return Ask.None;
    }

    /// <summary>
    /// The world's switches go to the scene to do: with friends here they're the host's to change, and the
    /// owner's command travels there.
    /// </summary>
    Ask UpdateWorld(Input input, GameState s, Action<string, float> sound)
    {
        int ch = MoveRows(input, WorldRows, sound);
        if (ch == 0) return Ask.None;
        var c = s.Cheats;
        sound("select", 0.6f);
        switch (_row)
        {
            case 0: return World(AdminAction.Hour, ch == 2 ? 1 : ch);
            case 1: return World(AdminAction.StopClock, c.StopClock ? 0 : 1);
            case 2: return World(AdminAction.Weather, ch == -1 ? -1 : 1);
            case 3: return World(AdminAction.NoMonsters, c.NoMonsters ? 0 : 1);
            case 4: return World(AdminAction.GrowCrops, 0);
            case 5:
                if (ch == 2) return Ask.Travel;
                _place = (_place + ch + Places.Length) % Places.Length;
                break;
        }
        return Ask.None;
    }

    Ask World(AdminAction a, int arg)
    {
        Action = a;
        Target = 255;
        Arg = arg;
        return Ask.Admin;
    }

    // ───────────────────────── Admin: the owner's tab ─────────────────────────

    const int AdminRows = 9;

    Farmer? Picked
    {
        get
        {
            var list = _farmers();
            if (list.Count == 0) return null;
            _who = Math.Clamp(_who, 0, list.Count - 1);
            return list[_who];
        }
    }

    Ask UpdateAdmin(Input input, GameState s, Action<string, float> sound)
    {
        int count = AdminRows;
        if (input.MenuUp) { _row = (_row + count - 1) % count; sound("select", 0.4f); }
        if (input.MenuDown) { _row = (_row + 1) % count; sound("select", 0.4f); }
        int ch = (input.MenuLeft ? -1 : 0) + (input.MenuRight ? 1 : 0);
        for (int i = 0; i < count; i++)
        {
            var r = AdminRow(i);
            if (!r.Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f) _row = i;
            if (!input.LeftPressed) continue;
            // The arrows change the choice; the button at the end does it.
            ch = input.Mouse.X >= r.Right - 70 ? 2 : input.Mouse.X < r.X + 200 ? -1 : 1;
        }
        if (input.Confirm || input.Pressed(Keys.E)) ch = 2;
        if (ch == 0) return Ask.None;
        var list = _farmers();
        if (list.Count == 0) return Ask.None;
        var who = Picked!.Value;
        static int Step(int at, int d, int n) => ((at + d) % n + n) % n;
        sound("select", 0.6f);
        if (ch != 2)
        {
            switch (_row)
            {
                case 0: _who = Step(_who, ch, list.Count); break;
                case 1: _gold = Step(_gold, ch, GoldChoices.Length); break;
                case 3: _power = Step(_power, ch, PowerNames.Length); break;
                case 4: _help = Step(_help, ch, 2); break;
                case 5: _summon = Step(_summon, ch, SummonKinds.Length); break;
                case 6: _trip = Step(_trip, ch, 2); break;
            }
            return Ask.None;
        }
        Target = who.Id;
        switch (_row)
        {
            case 0: _who = Step(_who, 1, list.Count); return Ask.None;
            case 1: Action = AdminAction.Gold; Arg = GoldChoices[_gold]; break;
            case 2:
                if (s.SelectedItem is null) { Say("Hold something first: they get a stack of it."); return Ask.None; }
                Action = AdminAction.Give;
                Arg = 0;
                break;
            case 3: Action = AdminAction.Power; Arg = _power; break;
            case 4: Action = _help == 0 ? AdminAction.Heal : AdminAction.LevelUp; Arg = 0; break;
            case 5: Action = AdminAction.Spawn; Arg = (int)SummonKinds[_summon]; break;
            case 6:
                if (who.Me) { Say("That's you."); return Ask.None; }
                Action = AdminAction.Bring;
                Arg = _trip;
                break;
            case 7:
                if (who.Me || who.Host) { Say(who.Me ? "That's you." : "The host can't be sent home from their own world."); return Ask.None; }
                Action = AdminAction.Kick;
                Arg = 0;
                break;
            default: return Ask.Announce;
        }
        return Ask.Admin;
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, GameState s, Input input, float time)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.4f * _openT);
        var box = Box;
        box.Y += (int)MathF.Round((1 - EaseOut(_openT)) * 14);
        var a = _openT;
        sb.Panel(box);
        string title = _creative ? "Creative" : _owner ? "Owner" : "Cheats";
        int tx = box.X + 14;
        if (_owner && !_creative)
        {
            AccountPanel.Crown(sb, tx, box.Y + 7, time);
            tx += 12;
        }
        f.Draw(sb, title, new Vector2(tx, box.Y + 8), _owner && !_creative ? Hex(0xA8723F) : Gfx.TextDark);
        f.Draw(sb, _creative ? "everything is free" : _owner ? "yours in every world" : "a gift from the owner",
            new Vector2(tx + f.Measure(title) + 8, box.Y + 8), Ui.Muted);
        for (int t = 0; t < _tabs.Count; t++)
        {
            var r = TabRect(t);
            r.Y = box.Y + 22;
            bool on = _tab == _tabs[t];
            bool admin = _tabs[t] == Tab.Admin;
            sb.Fill(r, on ? (admin ? Hex(0xF6D47A) : Hex(0xFFE7A8)) : Gfx.ParchmentDark);
            sb.Border(r, on ? Hex(0xD9502F) : admin ? Hex(0xA8723F) : Hex(0x7A5636));
            f.DrawCentered(sb, TabNames[(int)_tabs[t]], new Vector2(r.Center.X, r.Y + 3), Gfx.TextDark);
        }
        Ui.Rule(sb, box.X + 14, box.Y + 39, box.Width - 28);
        int dy = box.Y - Box.Y;
        switch (_tab)
        {
            case Tab.Items: DrawItems(sb, s, input, time, dy); break;
            case Tab.Player: DrawPlayer(sb, s, dy); break;
            case Tab.Admin: DrawAdmin(sb, s, dy, time); break;
            default: DrawWorld(sb, s, dy); break;
        }
        if (_flash != null && _flashT > 0)
            f.DrawCentered(sb, _flash, new Vector2(box.Center.X, box.Bottom - 15), Hex(0x2E6B2A) * Math.Min(1, _flashT * 2));
        var hints = _tab == Tab.Admin
            ? new[] { ("◄►", "choose"), ("Enter", "do"), ("Tab", "next tab"), ("/ Esc", "close") }
            : _tab == Tab.Items
            ? new[] { ("Type", "search"), ("Click", "stack"), ("Right / Shift", "one"), ("Tab", "next tab"), ("/ Esc", "close") }
            : new[] { ("◄►", "change"), ("Enter", "do"), ("Tab", "next tab"), ("/ Esc", "close") };
        Ui.Hints(sb, box.Right - 12, box.Bottom + 4, hints);
    }

    static float EaseOut(float k) => 1 - (1 - k) * (1 - k) * (1 - k);

    void DrawItems(SpriteBatch sb, GameState s, Input input, float time, int dy)
    {
        var f = Ui.Font;
        var sbox = SearchBox;
        sbox.Y += dy;
        sb.Fill(sbox, Hex(0xFFF6DC));
        sb.Border(sbox, Hex(0x7A5636));
        string shown = _search.Length == 0 ? "Search..." : _search;
        f.Draw(sb, shown, new Vector2(sbox.X + 4, sbox.Y + 3), _search.Length == 0 ? Ui.Muted : Gfx.TextDark);
        if (_caret % 1 < 0.55f)
            sb.Fill(new Rectangle(sbox.X + 5 + (_search.Length == 0 ? 0 : f.Measure(_search)), sbox.Y + 3, 1, 9), Gfx.TextDark);
        for (int g = 0; g < Creative.Groups.Length; g++)
        {
            var r = GroupRect(g);
            r.Y += dy;
            bool on = g == _group;
            sb.Fill(r, on ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
            sb.Border(r, on ? Hex(0xD9502F) : Hex(0x7A5636));
            string label = GroupLabels[Math.Min(g, GroupLabels.Length - 1)];
            f.DrawCentered(sb, label, new Vector2(r.Center.X, r.Y + 3), Gfx.TextDark);
        }

        // The grid, scrolled smoothly, clipped to its window.
        var grid = new Rectangle(Cell(0).X - 2, Cell(0).Y - 2 + dy, Cols * Pitch + 2, VisRows * Pitch + 1);
        Scroller.BeginClip(sb, grid);
        int first = Math.Max(0, (int)MathF.Floor(_scrollF)) * Cols;
        float off = (_scrollF - MathF.Floor(_scrollF)) * Pitch;
        for (int i = first; i < Math.Min(_items.Count, first + (VisRows + 1) * Cols); i++)
        {
            int v = i - first;
            var r = Cell(v);
            r.Y += dy - (int)MathF.Round(off);
            bool sel = i == _cursor;
            sb.Slot(r, sel);
            sb.Draw(Sprites.Icon(_items[i].Id), new Vector2(r.X + 1, r.Y + 1), Color.White);
            if (_items[i].Kind == ItemKind.Clothing && s.OwnedClothes.Contains(_items[i].Id))
                sb.Fill(new Rectangle(r.Right - 4, r.Y + 1, 3, 3), Hex(0x2E6B2A));
        }
        Scroller.EndClip(sb);
        Scroller.Bar(sb, new Rectangle(grid.Right + 2, grid.Y, 3, grid.Height), _scrollF, VisRows, (_items.Count + Cols - 1) / Cols);

        // The item under the cursor.
        int under = Math.Clamp(_cursor, 0, Math.Max(0, _items.Count - 1));
        if (_items.Count == 0) f.DrawCentered(sb, "Nothing by that name.", new Vector2(Box.Center.X, grid.Y + 50), Ui.Muted);
        else if (_flash == null || _flashT <= 0)
        {
            var d = _items[under];
            string line = $"{d.Name}  ({_items.Count} things here)";
            f.DrawCentered(sb, line, new Vector2(Box.Center.X, Box.Bottom - 15 + dy), Gfx.TextMid);
        }
    }

    void DrawRows(SpriteBatch sb, int dy, (string Label, string Value, bool Button)[] rows, string note)
    {
        var f = Ui.Font;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = RowRect(i);
            r.Y += dy;
            bool sel = i == _row;
            if (sel) sb.Fill(r, Hex(0xFFE7A8));
            f.Draw(sb, rows[i].Label, new Vector2(r.X + 6, r.Y + 4), Gfx.TextMid);
            int vx = r.X + 250;
            if (rows[i].Button)
            {
                var b = new Rectangle(vx - 14, r.Y + 1, 120, 15);
                sb.Fill(b, sel ? Hex(0xFFD98A) : Gfx.ParchmentDark);
                sb.Border(b, sel ? Hex(0xD9502F) : Hex(0x7A5636));
                f.DrawCentered(sb, rows[i].Value, new Vector2(b.Center.X, b.Y + 3), Gfx.TextDark);
            }
            else
            {
                f.Draw(sb, "◄", new Vector2(vx - 14, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
                f.DrawCentered(sb, rows[i].Value, new Vector2(vx + 46, r.Y + 4), Gfx.TextDark);
                f.Draw(sb, "►", new Vector2(vx + 100, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
            }
        }
        var lines = f.Wrap(note, W - 48);
        int y = RowRect(rows.Length - 1).Bottom + 10 + dy;
        for (int i = 0; i < lines.Count && i < 3; i++) f.DrawCentered(sb, lines[i], new Vector2(Box.Center.X, y + i * 11), Ui.Muted);
    }

    static string OnOff(bool b) => b ? "On" : "Off";

    void DrawPlayer(SpriteBatch sb, GameState s, int dy)
    {
        var c = s.Cheats;
        string speed = c.Speed == 1 ? "Usual" : $"x{c.Speed:0.#}";
        DrawRows(sb, dy, new[]
        {
            ("Speed", speed, false),
            ("Fly over anything", OnOff(c.Fly), false),
            ("Can't be hurt", OnOff(c.Unhurt), false),
            ($"Level {s.Level}", "Level up", true),
            ("Clothes", "Every piece", true),
            ("Bag", "Empty it", true),
        }, _row switch
        {
            0 => "How fast you walk and run.",
            1 => "Float over water, cliffs, walls, houses and trees: nothing stops you.",
            2 => "Monsters, their arrows and spells, and fire can't hurt you.",
            3 => "Gain a level, with its points for the level-up tree (K).",
            4 => "Every hat, top, skirt, pair of boots and cloak, magic ones included, into your wardrobe.",
            _ => "Throws away everything in the bag except the hotbar.",
        });
    }

    void DrawAdmin(SpriteBatch sb, GameState s, int dy, float time)
    {
        var f = Ui.Font;
        var list = _farmers();
        var who = Picked;
        string name = who is { } w ? (w.Me ? w.Name + " (you)" : w.Name) : "Nobody";
        string held = s.SelectedItem is { } item ? "A stack of " + item.Name : "Hold something";
        bool has = who is { } p && _hasPower(p.Id, (AdminPower)_power);
        var rows = new (string Label, string Choice, string Button)[]
        {
            ("Farmer", name, list.Count > 1 ? $"{_who + 1} of {list.Count}" : "alone"),
            ("Gold", $"{GoldChoices[_gold]:N0}", "Give"),
            ("Item", held, "Give"),
            ("Power", PowerNames[_power], has ? "Take back" : "Give"),
            ("Help", _help == 0 ? "Heal them fully" : "A level up", "Do it"),
            ("Monster", SummonKinds[_summon].ToString(), "Summon"),
            ("Trip", _trip == 0 ? "Go to them" : "Bring them here", "Go"),
            ("Send home", who is { Me: false, Host: false } ? "Out of this world" : "-", "Kick"),
            ("Announce", "A line for everyone", "Write"),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            var r = AdminRow(i);
            r.Y += dy;
            bool sel = i == _row;
            if (sel) sb.Fill(r, Hex(0xFFE7A8));
            else if (i % 2 == 1) sb.Fill(r, Hex(0xE2CDA0) * 0.35f);
            f.Draw(sb, rows[i].Label, new Vector2(r.X + 6, r.Y + 4), Gfx.TextMid);
            int cx = r.X + 140;
            bool arrows = i is 0 or 1 or 3 or 4 or 5 or 6;
            if (arrows) f.Draw(sb, "◄", new Vector2(r.X + 70, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
            if (i == 0 && who is { Owner: true }) AccountPanel.Crown(sb, cx - f.Measure(rows[i].Choice) / 2 - 12, r.Y + 3, time);
            f.DrawCentered(sb, rows[i].Choice, new Vector2(cx, r.Y + 4), Gfx.TextDark);
            if (arrows) f.Draw(sb, "►", new Vector2(r.X + 204, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
            var b = new Rectangle(r.Right - 66, r.Y + 1, 64, 14);
            if (i == 0)
                f.DrawCentered(sb, rows[i].Button, new Vector2(b.Center.X, b.Y + 3), Ui.Muted);
            else
            {
                sb.Fill(b, sel ? Hex(0xFFD98A) : Gfx.ParchmentDark);
                sb.Border(b, sel ? Hex(0xD9502F) : i == 7 ? Hex(0xB0402A) : Hex(0x7A5636));
                f.DrawCentered(sb, rows[i].Button, new Vector2(b.Center.X, b.Y + 3), i == 7 ? Hex(0xB0402A) : Gfx.TextDark);
            }
        }
        if (_flash == null || _flashT <= 0)
        {
            string note = list.Count <= 1
                ? "Nobody else is here yet: open your world to friends, or join theirs. With friends, everything you do here is told to all."
                : "Everything you do here is told to everyone in the chat.";
            var lines = f.Wrap(note, W - 40);
            for (int i = 0; i < lines.Count && i < 2; i++)
                f.DrawCentered(sb, lines[i], new Vector2(Box.Center.X, Box.Y + 218 + i * 10 + dy), Ui.Muted);
        }
    }

    void DrawWorld(SpriteBatch sb, GameState s, int dy)
    {
        var c = s.Cheats;
        int h = s.Clock.Minutes / 60 % 24;
        string hour = $"{(h % 12 == 0 ? 12 : h % 12)} {(h < 12 ? "am" : "pm")}";
        DrawRows(sb, dy, new[]
        {
            ("Time", hour, false),
            ("Stop the clock", OnOff(c.StopClock), false),
            ("Weather", s.Weather switch { Weather.Rain => "Rain", Weather.Snow => "Snow", _ => "Clear" }, false),
            ("Night monsters", c.NoMonsters ? "None" : "As usual", false),
            ("Crops", "Grow them all", true),
            ("Go to", Places[_place], false),
        }, _row switch
        {
            0 => "Turn the clock an hour at a time.",
            1 => "The sun stays where it is until you start the clock again.",
            2 => "Rain waters the crops; snow comes and goes with it.",
            3 => "No monsters come out at night (ruins keep theirs).",
            4 => "Every crop in the ground is ready to harvest at once.",
            _ => "◄ ► pick a place, Enter to go there at once (from outdoors).",
        });
    }
}
