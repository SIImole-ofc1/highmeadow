using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The cheat window of a creative world, opened with /. Items: every item there is, with a search box
/// (click for a full stack, right-click or Shift for one). Player: speed, flying, being unhurt, levels,
/// every piece of clothing. World: the hour, the clock, the weather, night monsters, crops and quick
/// trips to places.
/// </summary>
public sealed class CheatWindow
{
    public enum Tab { Items, Player, World }
    static readonly string[] TabNames = { "Items", "Player", "World" };
    static readonly string[] GroupLabels = { "All", "Tools", "Seeds", "Food", "Mats", "Place", "Wear" };

    /// <summary>What the scene should do after an update.</summary>
    public enum Ask { None, Close, GrowCrops, Travel, LevelUp }

    public static readonly string[] Places = { "Home", "Village", "Baba Yaga", "Castle", "Crypt" };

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
    static Rectangle SearchBox => new(Box.X + 14, Box.Y + 44, 150, 14);
    static Rectangle GroupRect(int g) => new(Box.X + 170 + g * 34, Box.Y + 44, 32, 14);
    static Rectangle Cell(int i) => new(Box.X + 22 + i % Cols * Pitch, Box.Y + 66 + i / Cols * Pitch, 18, 18);
    static Rectangle RowRect(int i) => new(Box.X + 24, Box.Y + 50 + i * 19, W - 48, 17);

    public void Open()
    {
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
        if (input.Pressed(Keys.Tab) || input.Pressed(Keys.PageDown)) SetTab((Tab)(((int)_tab + 1) % 3), sound);
        if (input.Pressed(Keys.PageUp)) SetTab((Tab)(((int)_tab + 2) % 3), sound);
        for (int t = 0; t < 3; t++)
            if (input.LeftPressed && TabRect(t).Contains(input.Mouse)) SetTab((Tab)t, sound);

        return _tab switch
        {
            Tab.Items => UpdateItems(dt, input, s, sound, typed),
            Tab.Player => UpdatePlayer(input, s, sound),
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

    Ask UpdateWorld(Input input, GameState s, Action<string, float> sound)
    {
        int ch = MoveRows(input, WorldRows, sound);
        if (ch == 0) return Ask.None;
        var c = s.Cheats;
        sound("select", 0.6f);
        switch (_row)
        {
            case 0:
            {
                // An hour at a time, round the clock from 6 am to 5 am.
                int step = ch == 2 ? 1 : ch;
                int hour = (s.Clock.Minutes / 60 + step - 6 + 24) % 24 + 6;
                s.Clock.Minutes = Math.Clamp(hour * 60, GameClock.DayStart, GameClock.NightEnd - GameClock.MinutesPerTick);
                break;
            }
            case 1: c.StopClock = !c.StopClock; break;
            case 2: s.Weather = (Weather)(((int)s.Weather + (ch == -1 ? 2 : 1)) % 3); break;
            case 3: c.NoMonsters = !c.NoMonsters; break;
            case 4: return Ask.GrowCrops;
            case 5:
                if (ch == 2) return Ask.Travel;
                _place = (_place + ch + Places.Length) % Places.Length;
                break;
        }
        return Ask.None;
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
        f.Draw(sb, "Creative", new Vector2(box.X + 14, box.Y + 8), Gfx.TextDark);
        f.Draw(sb, "everything is free", new Vector2(box.X + 64, box.Y + 8), Ui.Muted);
        for (int t = 0; t < 3; t++)
        {
            var r = TabRect(t);
            r.Y = box.Y + 22;
            bool on = (int)_tab == t;
            sb.Fill(r, on ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
            sb.Border(r, on ? Hex(0xD9502F) : Hex(0x7A5636));
            f.DrawCentered(sb, TabNames[t], new Vector2(r.Center.X, r.Y + 3), Gfx.TextDark);
        }
        Ui.Rule(sb, box.X + 14, box.Y + 39, box.Width - 28);
        int dy = box.Y - Box.Y;
        switch (_tab)
        {
            case Tab.Items: DrawItems(sb, s, input, time, dy); break;
            case Tab.Player: DrawPlayer(sb, s, dy); break;
            default: DrawWorld(sb, s, dy); break;
        }
        if (_flash != null && _flashT > 0)
            f.DrawCentered(sb, _flash, new Vector2(box.Center.X, box.Bottom - 15), Hex(0x2E6B2A) * Math.Min(1, _flashT * 2));
        var hints = _tab == Tab.Items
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
