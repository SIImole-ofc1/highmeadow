using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

static class Ui
{
    public static PixelFont Font => Gfx.Font;
    public static readonly Color Highlight = Hex(0xFFE7A8);
    public static readonly Color Muted = Hex(0x9C8466);

    public static void Dim(SpriteBatch sb, float a) =>
        sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), new Color(16, 12, 20) * a);

    public static void Rule(SpriteBatch sb, int x, int y, int w) =>
        sb.Fill(new Rectangle(x, y, w, 1), Gfx.ParchmentDark);

    /// <summary>A row of key caps and labels, right-aligned to x.</summary>
    public static void Hints(SpriteBatch sb, int right, int y, params (string Key, string Label)[] hints)
    {
        int w = 0;
        foreach (var (k, l) in hints) w += Gfx.KeyCapWidth(k) + 3 + Font.Measure(l) + 8;
        int x = right - w + 8;
        foreach (var (k, l) in hints)
        {
            sb.KeyCap(new Vector2(x, y), k);
            x += Gfx.KeyCapWidth(k) + 3;
            Font.Draw(sb, l, new Vector2(x, y + 2), Gfx.TextMid);
            x += Font.Measure(l) + 8;
        }
    }
}

/// <summary>Bruno's seed stall.</summary>
public sealed class ShopMenu
{
    static readonly Rectangle Box = new(66, 26, 300, 212);
    const int RowH = 19, RowTop = 100;

    int _sel;
    float _blink;
    string _greeting = "";

    public void Open(GameState s)
    {
        _sel = 0;
        _greeting = s.Weather switch
        {
            Weather.Rain => "Rain's good for the seeds and bad for my hat. What can I get you?",
            Weather.Snow => "Brr! Frost kale is the only thing brave enough for this cold. Have a look.",
            _ => s.Clock.Season switch
            {
                Season.Spring => "Fresh spring seeds, straight from the valley! Radishes are quick, edelweiss pays well.",
                Season.Summer => "Summer up here is short, so plant fast! Blueberries keep giving all season.",
                Season.Fall => "Pumpkins take their time, but folks pay a lot for them at the harvest fair.",
                _ => "Not much grows in winter. Frost kale doesn't mind the snow, though.",
            },
        };
    }

    static Rectangle RowRect(int i) => new(Box.X + 8, RowTop + i * RowH, Box.Width - 16, RowH - 1);

    /// <summary>Returns false when the shop closes.</summary>
    public bool Update(float dt, Input input, GameState s, List<GameEvent> ev, Action<string> sound)
    {
        _blink += dt;
        var stock = s.ShopStock();
        if (input.Cancel || input.RightPressed || input.InteractPressed && !input.Pressed(Microsoft.Xna.Framework.Input.Keys.Enter))
        {
            sound("menu");
            return false;
        }
        if (input.MenuUp) { _sel = (_sel + stock.Count - 1) % stock.Count; sound("select"); }
        if (input.MenuDown) { _sel = (_sel + 1) % stock.Count; sound("select"); }

        bool buy = input.Confirm;
        if (input.MouseIdle < 0.1f || input.LeftPressed)
        {
            for (int i = 0; i < stock.Count; i++)
            {
                if (!RowRect(i).Contains(input.Mouse)) continue;
                if (_sel != i && input.MouseIdle < 0.1f) { _sel = i; sound("select"); }
                if (input.LeftPressed) buy = true;
            }
            if (input.LeftPressed && !Box.Contains(input.Mouse))
            {
                sound("menu");
                return false;
            }
        }
        if (buy)
        {
            int qty = input.Shift ? 5 : 1;
            s.Buy(stock[_sel].Id, qty, ev);
        }
        return true;
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.45f);
        sb.Panel(Box);

        // Bruno's portrait in a little frame.
        var frame = new Rectangle(Box.X + 9, Box.Y + 9, 40, 54);
        sb.Fill(frame, Hex(0xBFD9E8));
        sb.Fill(new Rectangle(frame.X, frame.Bottom - 16, frame.Width, 16), Hex(0x8FBF6A));
        sb.Border(frame, Hex(0x5E3A20));
        int blink = (_blink % 4f) > 3.85f ? 1 : 0;
        sb.Draw(Sprites.Bruno, new Rectangle(frame.X + 4, frame.Y + 5, 32, 48), new Rectangle(blink * 16, 0, 16, 24), Color.White);

        f.Draw(sb, "Bruno's Seeds", new Vector2(Box.X + 58, Box.Y + 11), Gfx.TextDark);
        var lines = f.Wrap(_greeting, Box.Width - 72);
        for (int i = 0; i < lines.Count && i < 4; i++)
            f.Draw(sb, lines[i], new Vector2(Box.X + 58, Box.Y + 25 + i * 10), Gfx.TextMid);

        Ui.Rule(sb, Box.X + 8, RowTop - 5, Box.Width - 16);

        var stock = s.ShopStock();
        for (int i = 0; i < stock.Count; i++)
        {
            var def = stock[i];
            var r = RowRect(i);
            bool sel = i == _sel;
            bool afford = s.Gold >= def.BuyPrice;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
                float bob = MathF.Round(MathF.Sin(time * 8) * 1);
                f.Draw(sb, "►", new Vector2(r.X + 2 + bob, r.Y + 5), Hex(0xD9502F));
            }
            sb.Draw(Sprites.Icon(def.Id), new Vector2(r.X + 11, r.Y + 1), Color.White * (afford ? 1 : 0.5f));
            f.Draw(sb, def.Name, new Vector2(r.X + 31, r.Y + 5), afford ? Gfx.TextDark : Ui.Muted);
            string price = def.BuyPrice + "g";
            int pw = f.Measure(price);
            f.Draw(sb, price, new Vector2(r.Right - 6 - pw, r.Y + 5), afford ? Gfx.TextDark : Hex(0xB5452F));
            sb.Draw(Sprites.Coin, new Vector2(r.Right - 16 - pw, r.Y + 5), Color.White);
            int have = s.Inventory.Count(def.Id);
            if (have > 0)
            {
                string h = $"have {have}";
                f.Draw(sb, h, new Vector2(r.Right - 30 - pw - f.Measure(h), r.Y + 5), Ui.Muted);
            }
        }

        // Details of the selected item.
        int dy = RowTop + stock.Count * RowH + 4;
        Ui.Rule(sb, Box.X + 8, dy, Box.Width - 16);
        var cur = stock[Math.Clamp(_sel, 0, stock.Count - 1)];
        string info = cur.Description;
        if (cur.CropId != null)
        {
            var crop = CropDb.Get(cur.CropId);
            info = $"{crop.SeasonText}. Ready in {crop.DaysToMature} days" +
                   (crop.Regrows ? $", then every {crop.RegrowDays}." : ".") +
                   $" Sells for {crop.SellPrice}g" + (crop.Yield > 1 ? $" (x{crop.Yield})." : ".");
        }
        var il = f.Wrap(info, Box.Width - 24);
        for (int i = 0; i < il.Count && i < 2; i++)
            f.Draw(sb, il[i], new Vector2(Box.X + 12, dy + 5 + i * 10), Gfx.TextMid);

        // Footer.
        int fy = Box.Bottom - 20;
        sb.Draw(Sprites.Coin, new Vector2(Box.X + 12, fy + 2), Color.White);
        f.Draw(sb, $"{s.Gold}g", new Vector2(Box.X + 24, fy + 2), Gfx.TextDark);
        Ui.Hints(sb, Box.Right - 10, fy, ("Enter", "buy"), ("Shift", "x5"), ("Esc", "leave"));
    }
}

/// <summary>A list of choices in a small framed box.</summary>
public sealed class ChoiceBox
{
    string _title = "";
    string[] _options = Array.Empty<string>();
    int _sel;
    Rectangle _box;

    public string Title => _title;

    public void Open(string title, int selected, params string[] options)
    {
        _title = title;
        _options = options;
        _sel = selected;
        var f = Ui.Font;
        int w = Math.Max(f.Measure(title) + 24, options.Max(o => f.Measure(o)) + 40);
        int h = 26 + options.Length * 14 + 6;
        _box = new Rectangle(240 - w / 2, 135 - h / 2, w, h);
    }

    public void SetOption(int i, string text) => _options[i] = text;

    Rectangle Row(int i) => new(_box.X + 8, _box.Y + 24 + i * 14, _box.Width - 16, 13);

    /// <summary>Returns the chosen index, -2 for cancel, or -1 while still choosing.</summary>
    public int Update(Input input, Action<string> sound)
    {
        if (input.Cancel || input.RightPressed) { sound("menu"); return -2; }
        if (input.MenuUp) { _sel = (_sel + _options.Length - 1) % _options.Length; sound("select"); }
        if (input.MenuDown) { _sel = (_sel + 1) % _options.Length; sound("select"); }
        for (int i = 0; i < _options.Length; i++)
        {
            if (!Row(i).Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f && _sel != i) { _sel = i; sound("select"); }
            if (input.LeftPressed) { sound("menu"); return i; }
        }
        if (input.Confirm || input.InteractPressed) { sound("menu"); return _sel; }
        return -1;
    }

    public void Draw(SpriteBatch sb, float time, float dim = 0.4f)
    {
        var f = Ui.Font;
        if (dim > 0) Ui.Dim(sb, dim);
        sb.Panel(_box);
        f.DrawCentered(sb, _title, new Vector2(_box.Center.X, _box.Y + 9), Gfx.TextDark);
        Ui.Rule(sb, _box.X + 8, _box.Y + 20, _box.Width - 16);
        for (int i = 0; i < _options.Length; i++)
        {
            var r = Row(i);
            bool sel = i == _sel;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                float bob = MathF.Round(MathF.Sin(time * 8));
                f.Draw(sb, "►", new Vector2(r.X + 3 + bob, r.Y + 3), Hex(0xD9502F));
            }
            f.Draw(sb, _options[i], new Vector2(r.X + 14, r.Y + 3), sel ? Gfx.TextDark : Gfx.TextMid);
        }
    }
}

/// <summary>Text in a box at the bottom of the screen, typed out a letter at a time.</summary>
public sealed class DialogueBox
{
    static readonly Rectangle Box = new(50, 184, 380, 66);
    readonly Queue<string> _pages = new();
    string _speaker = "";
    string _text = "";
    float _shown;

    public bool Active => _text.Length > 0;

    public void Show(string speaker, params string[] pages)
    {
        _speaker = speaker;
        _pages.Clear();
        foreach (var p in pages) _pages.Enqueue(p);
        Next();
    }

    void Next()
    {
        _text = _pages.Count > 0 ? _pages.Dequeue() : "";
        _shown = 0;
    }

    /// <summary>Returns false when the last page is dismissed.</summary>
    public bool Update(float dt, Input input, Action<string> sound)
    {
        int before = (int)_shown;
        _shown = Math.Min(_text.Length, _shown + dt * 55);
        if ((int)_shown / 3 != before / 3 && (int)_shown < _text.Length && _text[(int)_shown] != ' ')
            sound("blip");
        if (input.Confirm || input.InteractPressed || input.LeftPressed || input.Cancel)
        {
            if (_shown < _text.Length) _shown = _text.Length;
            else
            {
                sound("menu");
                Next();
            }
        }
        return Active;
    }

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Ui.Font;
        sb.Panel(Box);
        var lines = f.Wrap(_text, Box.Width - 24);
        int left = (int)_shown;
        for (int i = 0; i < lines.Count && i < 4; i++)
        {
            string l = lines[i];
            string part = left >= l.Length ? l : l[..Math.Max(0, left)];
            left -= l.Length + 1;
            f.Draw(sb, part, new Vector2(Box.X + 12, Box.Y + 11 + i * 11), Gfx.TextDark);
            if (left < 0) break;
        }
        // Name tag.
        int nw = f.Measure(_speaker) + 14;
        var tag = new Rectangle(Box.X + 10, Box.Y - 9, nw, 14);
        sb.Fill(new Rectangle(tag.X + 1, tag.Y, tag.Width - 2, tag.Height), Hex(0x2A1E22));
        sb.Fill(new Rectangle(tag.X, tag.Y + 1, tag.Width, tag.Height - 2), Hex(0x2A1E22));
        sb.Fill(new Rectangle(tag.X + 1, tag.Y + 1, tag.Width - 2, tag.Height - 2), Hex(0x8A5A33));
        f.Draw(sb, _speaker, new Vector2(tag.X + 7, tag.Y + 3), Hex(0xFFF3D6));
        if (_shown >= _text.Length)
        {
            float bob = MathF.Round(MathF.Sin(time * 6) * 1.5f);
            string mark = _pages.Count > 0 ? "►" : "×";
            f.Draw(sb, mark, new Vector2(Box.Right - 16, Box.Bottom - 15 + bob), Hex(0xD9502F));
        }
    }
}

/// <summary>Every key, on one page.</summary>
public static class ControlsPanel
{
    static readonly (string Keys, string What)[] Rows =
    {
        ("WASD / Arrows", "Walk"),
        ("Space / Left click", "Use tool or item"),
        ("E / Right click", "Talk, harvest, open, ship"),
        ("1-0, -, =", "Choose a hotbar slot"),
        ("Q / Tab / Wheel", "Previous / next slot"),
        ("H", "Show or hide tips"),
        ("Esc", "Pause menu"),
        ("M", "Mute sound"),
        ("F11", "Fullscreen"),
    };

    public static void Draw(SpriteBatch sb)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.5f);
        var box = new Rectangle(110, 34, 260, 200);
        sb.Panel(box);
        f.DrawCentered(sb, "Controls", new Vector2(box.Center.X, box.Y + 10), Gfx.TextDark);
        Ui.Rule(sb, box.X + 8, box.Y + 22, box.Width - 16);
        for (int i = 0; i < Rows.Length; i++)
        {
            var (k, w) = Rows[i];
            int y = box.Y + 30 + i * 15;
            f.Draw(sb, k, new Vector2(box.X + 16, y), Hex(0xB5452F));
            f.Draw(sb, w, new Vector2(box.X + 124, y), Gfx.TextDark);
        }
        f.Draw(sb, "A gamepad works too.", new Vector2(box.X + 16, box.Bottom - 24), Ui.Muted);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 26, ("Esc", "back"));
    }
}

/// <summary>The end-of-day page: what sold, and what tomorrow brings.</summary>
public sealed class SummaryPanel
{
    DayReport? _r;
    string? _saveNote;
    float _t;

    public void Show(DayReport r, string? saveNote)
    {
        _r = r;
        _saveNote = saveNote;
        _t = 0;
    }

    public bool Update(float dt, Input input)
    {
        _t += dt;
        return !(_t > 0.6f && (input.Confirm || input.InteractPressed || input.LeftPressed));
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (_r == null) return;
        var f = Ui.Font;
        var r = _r;
        const int width = 240;
        string passedText = $"You fell asleep outside. A kind neighbour carried you home and took {r.GoldLost}g for the trouble.";
        var passedLines = r.PassedOut ? f.Wrap(passedText, width - 28) : new List<string>();
        int salesH = r.Sales.Count == 0 ? 14 : Math.Min(r.Sales.Count, 7) * 16 + (r.Sales.Count > 7 ? 14 : 0);
        int height = 40 + salesH + 6 + 16 + (r.PassedOut ? passedLines.Count * 10 + 4 : 0) + (r.NewSeason ? 20 : 0) + 12 + 12 + 22;
        var box = new Rectangle(240 - width / 2, 135 - height / 2, width, height);
        sb.Panel(box);
        int x = box.X + 14, right = box.Right - 14;
        f.DrawCentered(sb, $"End of {r.Season} {r.Day}", new Vector2(box.Center.X, box.Y + 10), Gfx.TextDark, 1);
        f.DrawCentered(sb, $"Year {r.Year}", new Vector2(box.Center.X, box.Y + 21), Ui.Muted);
        Ui.Rule(sb, box.X + 8, box.Y + 33, box.Width - 16);

        int y = box.Y + 40;
        if (r.Sales.Count == 0)
        {
            f.Draw(sb, "Nothing shipped today.", new Vector2(x, y + 2), Gfx.TextMid);
            y += 14;
        }
        int shown = 0;
        foreach (var line in r.Sales)
        {
            if (shown++ >= 7)
            {
                f.Draw(sb, $"...and {r.Sales.Count - 7} more", new Vector2(x, y + 2), Ui.Muted);
                y += 14;
                break;
            }
            sb.Draw(Sprites.Icon(line.ItemId), new Vector2(x, y - 2), Color.White);
            f.Draw(sb, $"{ItemDb.Get(line.ItemId).Name} × {line.Count}", new Vector2(x + 20, y + 2), Gfx.TextDark);
            string t = $"{line.Total}g";
            f.Draw(sb, t, new Vector2(right - f.Measure(t), y + 2), Gfx.TextDark);
            y += 16;
        }
        Ui.Rule(sb, x, y + 1, right - x);
        y += 6;
        f.Draw(sb, "Earned", new Vector2(x, y), Gfx.TextDark);
        string total = $"{r.Earned}g";
        sb.Draw(Sprites.Coin, new Vector2(right - f.Measure(total) - 10, y), Color.White);
        f.Draw(sb, total, new Vector2(right - f.Measure(total), y), r.Earned > 0 ? Hex(0x3F8236) : Gfx.TextDark);
        y += 16;

        if (r.PassedOut)
        {
            foreach (var l in passedLines)
            {
                f.Draw(sb, l, new Vector2(x, y), Hex(0xB5452F));
                y += 10;
            }
            y += 4;
        }

        var season = r.NewSeason ? r.Season.Next() : r.Season;
        if (r.NewSeason)
        {
            var banner = new Rectangle(x, y, right - x, 16);
            sb.Fill(banner, Ui.Highlight);
            sb.Draw(Sprites.SeasonIcon[(int)season], new Vector2(banner.X + 4, banner.Y + 3), Color.White);
            f.Draw(sb, $"{season} has come to Highmeadow!", new Vector2(banner.X + 18, banner.Y + 4), Gfx.TextDark);
            y += 20;
        }

        string weather = r.Tomorrow switch
        {
            Weather.Rain => "Rain tomorrow. No watering needed!",
            Weather.Snow => "Snow tomorrow. Bundle up.",
            _ => "Clear skies tomorrow.",
        };
        sb.Draw(Sprites.WeatherIcon[(int)r.Tomorrow], new Vector2(x, y - 1), Color.White);
        f.Draw(sb, weather, new Vector2(x + 16, y + 2), Gfx.TextMid);

        int fy = box.Bottom - 20;
        if (_saveNote != null) f.Draw(sb, _saveNote, new Vector2(x, fy + 2), Ui.Muted);
        if (_t > 0.6f)
            Ui.Hints(sb, right + 4, fy, ("Enter", "next day"));
    }
}
