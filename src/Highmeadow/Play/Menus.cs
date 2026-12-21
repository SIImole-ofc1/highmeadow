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

    /// <summary>A box of this size in the middle of the screen.</summary>
    public static Rectangle Center(int w, int h) =>
        new(HighmeadowGame.ViewW / 2 - w / 2, HighmeadowGame.ViewH / 2 - h / 2, w, h);

    /// <summary>A red ribbon with folded, notched tails, with a title on it, centred on cx.</summary>
    public static void Banner(SpriteBatch sb, int cx, int y, string text)
    {
        var f = Gfx.Font;
        int w = f.Measure(text) + 24, x = cx - w / 2;
        // The tails, tucked behind and notched.
        foreach (int side in new[] { -1, 1 })
        {
            int tx = side < 0 ? x - 10 : x + w - 2;
            sb.Fill(new Rectangle(tx, y + 3, 12, 11), Hex(0x7E2420));
            sb.Fill(new Rectangle(side < 0 ? tx + 9 : tx, y + 12, 3, 2), Hex(0x4E1412));
        }
        sb.Fill(new Rectangle(x, y, w, 13), Hex(0xA8322A));
        sb.Fill(new Rectangle(x, y, w, 1), Hex(0xD0584A));
        sb.Fill(new Rectangle(x, y + 12, w, 1), Hex(0x6E1E1A));
        sb.Fill(new Rectangle(x + 3, y + 2, w - 6, 1), Hex(0xE8A040) * 0.6f);
        sb.Fill(new Rectangle(x + 3, y + 10, w - 6, 1), Hex(0xE8A040) * 0.6f);
        f.DrawOutlined(sb, text, new Vector2(cx - f.Measure(text) / 2, y + 3), Hex(0xFFF3D6), Hex(0x5A1A16));
    }

    public static void Rule(SpriteBatch sb, int x, int y, int w) =>
        sb.Fill(new Rectangle(x, y, w, 1), Gfx.ParchmentDark);

    /// <summary>A row of key caps and labels, right-aligned to x.</summary>
    public static void Hints(SpriteBatch sb, int right, int y, params (string Key, string Label)[] hints)
    {
        int w = 0;
        foreach (var (k, l) in hints) w += Gfx.KeyCapWidth(k) + 3 + Font.Measure(l) + 8;
        int x = right - w + 8;
        // A dark plate behind the hints, so they read over grass, snow or sky alike.
        var plate = new Rectangle(x - 4, y - 2, w, 14);   // 4 px either side of the keys and words
        sb.Fill(new Rectangle(plate.X + 1, plate.Y, plate.Width - 2, plate.Height), Hex(0x2A1E22) * 0.78f);
        sb.Fill(new Rectangle(plate.X, plate.Y + 1, plate.Width, plate.Height - 2), Hex(0x2A1E22) * 0.78f);
        foreach (var (k, l) in hints)
        {
            sb.KeyCap(new Vector2(x, y), k);
            x += Gfx.KeyCapWidth(k) + 3;
            Font.Draw(sb, l, new Vector2(x, y + 2), Hex(0xFFF3D6));
            x += Font.Measure(l) + 8;
        }
    }
}

/// <summary>Bruno's seed stall, or a travelling merchant's wagon.</summary>
public sealed class ShopMenu
{
    static Rectangle Box => Ui.Center(300, 246);
    const int RowH = 19, Rows = 6;
    static int RowTop => Box.Y + 74;

    int _sel, _scroll;
    float _scrollF;
    float _blink;
    string _greeting = "";
    MerchantActor? _merchant;
    Appearance? _merchantLook;
    /// <summary>The shopkeeper's portrait, head and shoulders (none: their little figure).</summary>
    BustLook? _bust;
    Villager? _villager;
    bool _selling;
    bool _witch;
    List<string> _witchStock = new();

    IReadOnlyList<ItemDef> Stock(GameState s)
    {
        if (_witch) return _witchStock.Where(ItemDb.Exists).Select(ItemDb.Get).ToList();
        if (_villager != null)
        {
            if (!_selling) return VillagerDb.Stock(_villager, s.Clock.Season, s.Clock.TotalDays);
            // What they'd take off your hands, from your hotbar and bag.
            var v = _villager;
            return s.Inventory.Slots.Where(st => st != null).Select(st => st!.Def).DistinctBy(d => d.Id)
                .Where(d => VillagerDb.OfferFor(v, d) > 0).ToList();
        }
        return _merchant != null ? s.MerchantStock() : s.ShopStock();
    }

    /// <summary>Opens a villager's shop: their goods, or (selling) what they'll buy from you.</summary>
    public void OpenVillager(GameState s, Villager v, Appearance look, bool selling)
    {
        _sel = 0;
        _scroll = 0;
        _scrollF = 0;
        _merchant = null;
        _witch = false;
        _villager = v;
        _selling = selling;
        _merchantLook = look;
        _bust = Portraits.Of(v, look);
        _greeting = selling
            ? v.Role switch
            {
                VillagerRole.Baker => "Fresh vegetables, eggs and milk, I'll pay well for those.",
                VillagerRole.Smith => "Ore, bars, coal or stone. Let's see what you've dug up.",
                VillagerRole.Florist => "Flowers and forage, the prettier the better!",
                VillagerRole.Fisher => "Ooh, let me see your catch.",
                VillagerRole.Butcher => "Venison, boar, rabbit, duck. Fresh cuts fetch half again what the stand pays.",
                VillagerRole.Buyer => "Let's have a look. Fair coin, paid right now, no waiting for the cart.",
                _ => "I'll take most things. Not for much, mind!",
            }
            : v.Role switch
            {
                VillagerRole.Baker => $"Out of the oven this morning: {string.Join(", ", VillagerDb.TodaysBakes(v, s.Clock.Season, s.Clock.TotalDays).Where(ItemDb.Exists).Select(id => ItemDb.Get(id).Name.ToLowerInvariant()))}. And bread, of course!",
                VillagerRole.Seeds => "This season's seeds up top, next season's below, so you can plan ahead. Happy sowing!",
                VillagerRole.Butcher => "Cuts for the pot, jerky for the road, salami for the soul.",
                _ => $"Welcome to the {v.Village} {v.ShopName.ToLowerInvariant()}! {v.Village} has the best prices this side of the pass.",
            };
    }

    /// <summary>Opens Baba Yaga's shop of magic things, by her cauldron: each hut's witch has her own wares.</summary>
    public void OpenWitch(GameState s, Building hut)
    {
        Open(s);
        _witch = true;
        _witchStock = WitchHut.Stock(s.Seed, hut);
        _merchantLook = WitchActor.Look;
        _bust = Portraits.Witch;
        bool night = s.Clock.Minutes >= 20 * 60 || s.Clock.Minutes < 5 * 60;
        _greeting = s.OwnedClothes.Any(id => ClothingDb.Get(id) is { Magic: true })
            ? "Back again, little dove? The marsh told me you were coming. A spell-stitched coat? A brew? A tool that works by itself?"
            : night
                ? "Fu-fu! I smell a farmer at my door at this hour. Brave! Clothes sewn with moonlight, brews, a cauldron of your own. Look, but touch with coin."
                : "Fu-fu! I smell a farmer. Don't be shy, I only eat the rude ones. Spell-sewn clothes, potions, enchanted tools. Each does something. Try and see.";
    }

    public void Open(GameState s, MerchantActor? merchant = null)
    {
        _sel = 0;
        _scroll = 0;
        _scrollF = 0;
        _witch = false;
        _villager = null;
        _selling = false;
        _merchant = merchant;
        _merchantLook = merchant != null && s.Merchant != null ? Appearance.Random(new Random(s.Merchant.LookSeed)) : null;
        _bust = _merchantLook != null ? Portraits.Merchant(_merchantLook, s.Merchant!.LookSeed) : merchant == null ? Portraits.Bruno : null;
        if (merchant != null)
        {
            _greeting = "Wares from over the passes! Fine clothes, curios and seeds for the coming season. Have a look.";
            return;
        }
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

    int Price(GameState s, ItemDef def) => _villager != null
        ? (_selling ? s.OfferFor(_villager, def) : s.Cost(VillagerDb.PriceOf(def)))
        : s.Cost(GameState.PriceOf(def, _merchant != null));

    void KeepInView()
    {
        if (_sel < _scroll) _scroll = _sel;
        if (_sel >= _scroll + Rows) _scroll = _sel - Rows + 1;
    }

    /// <summary>Returns false when the shop closes.</summary>
    public bool Update(float dt, Input input, GameState s, List<GameEvent> ev, Action<string> sound)
    {
        _blink += dt;
        var stock = Stock(s);
        if (stock.Count == 0) return false;
        _sel = Math.Clamp(_sel, 0, stock.Count - 1);
        if (input.Cancel || input.RightPressed || input.InteractPressed && !input.Pressed(Microsoft.Xna.Framework.Input.Keys.Enter))
        {
            sound("menu");
            return false;
        }
        if (input.MenuUp) { _sel = (_sel + stock.Count - 1) % stock.Count; sound("select"); }
        if (input.MenuDown) { _sel = (_sel + 1) % stock.Count; sound("select"); }
        if (input.Wheel != 0) _scroll = Math.Clamp(_scroll - input.Wheel, 0, Math.Max(0, stock.Count - Rows));
        KeepInViewUnlessScrolled(input);
        Scroller.Ease(ref _scrollF, _scroll, dt);

        bool buy = input.Confirm;
        if (input.MouseIdle < 0.1f || input.LeftPressed)
        {
            for (int row = 0; row < Rows && _scroll + row < stock.Count; row++)
            {
                int i = _scroll + row;
                if (!RowRect(row).Contains(input.Mouse)) continue;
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
            var def = stock[_sel];
            int qty = input.Shift && def.Kind is not (ItemKind.Clothing or ItemKind.Animal) ? 5 : 1;
            if (_villager != null && _selling) s.SellTo(_villager, def.Id, qty, ev);
            else if (_villager != null) s.Buy(def.Id, qty, ev, unitPrice: Price(s, def));
            else s.Buy(def.Id, qty, ev, merchant: _merchant != null);
        }
        return true;
    }

    void KeepInViewUnlessScrolled(Input input)
    {
        if (input.Wheel == 0 && (input.MenuUp || input.MenuDown)) KeepInView();
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.45f);
        sb.Panel(Box);

        // The shopkeeper's portrait in a little frame.
        var frame = new Rectangle(Box.X + 9, Box.Y + 9, 40, 54);
        sb.Fill(frame, Hex(0xBFD9E8));
        sb.Fill(new Rectangle(frame.X, frame.Bottom - 16, frame.Width, 16), Hex(0x8FBF6A));
        sb.Border(frame, Hex(0x5E3A20));
        int blink = (_blink % 4f) > 3.85f ? 1 : 0;
        if (_bust != null)
        {
            Portraits.Draw(sb, frame, _bust, time, talking: false);
            sb.Border(frame, Hex(0x5E3A20));
        }
        else if (_merchantLook != null)
            sb.Draw(Sprites.FarmerSheet(_merchantLook), new Rectangle(frame.X + 4, frame.Y - 2, 32, 56), Sprites.FarmerFrame(0, 0), Color.White);
        else
            sb.Draw(Sprites.Bruno, new Rectangle(frame.X + 4, frame.Y + 5, 32, 48), new Rectangle(blink * 16, 0, 16, 24), Color.White);

        string title = _villager != null ? (_selling ? $"Selling to {_villager.Name}" : $"{_villager.Name} the {_villager.Title}")
            : _witch ? WitchHut.Name : _merchant != null ? _merchant.Name + "'s Wagon" : "Bruno's Seeds";
        f.Draw(sb, title, new Vector2(Box.X + 58, Box.Y + 11), Gfx.TextDark);
        var lines = f.Wrap(_greeting, Box.Width - 72);
        for (int i = 0; i < lines.Count && i < 4; i++)
            f.Draw(sb, lines[i], new Vector2(Box.X + 58, Box.Y + 25 + i * 10), Gfx.TextMid);

        Ui.Rule(sb, Box.X + 8, RowTop - 5, Box.Width - 16);

        var stock = Stock(s);
        if (stock.Count == 0) return;
        // The rows glide as the list scrolls, cut off cleanly at its edges.
        Scroller.BeginClip(sb, new Rectangle(Box.X, RowTop - 1, Box.Width, Rows * RowH + 1));
        int from = Math.Max(0, (int)MathF.Floor(_scrollF));
        for (int i = from; i < Math.Min(stock.Count, from + Rows + 1); i++)
        {
            var def = stock[i];
            var r = RowRect(0);
            r.Y = RowTop + (int)MathF.Round((i - _scrollF) * RowH);
            bool sel = i == _sel;
            int priceValue = Price(s, def);
            bool owned = def.Kind == ItemKind.Clothing && s.OwnedClothes.Contains(def.Id);
            bool afford = (_selling || s.Gold >= priceValue) && !owned;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
                float bob = MathF.Round(MathF.Sin(time * 8) * 1);
                f.Draw(sb, "►", new Vector2(r.X + 2 + bob, r.Y + 5), Hex(0xD9502F));
            }
            sb.Draw(Sprites.Icon(def.Id), new Vector2(r.X + 11, r.Y + 1), Color.White * (afford ? 1 : 0.5f));
            f.Draw(sb, def.Name, new Vector2(r.X + 31, r.Y + 5), afford ? Gfx.TextDark : Ui.Muted);
            string price = owned ? "owned" : _selling ? "+" + priceValue + "g" : priceValue + "g";
            int pw = f.Measure(price);
            f.Draw(sb, price, new Vector2(r.Right - 6 - pw, r.Y + 5), afford ? Gfx.TextDark : Hex(0xB5452F));
            sb.Draw(Sprites.Coin, new Vector2(r.Right - 16 - pw, r.Y + 5), Color.White);
            int have = def.Kind == ItemKind.Animal ? 0 : s.Inventory.Count(def.Id);
            if (_selling) have = s.Inventory.Count(def.Id);
            if (have > 0)
            {
                string h = $"have {have}";
                f.Draw(sb, h, new Vector2(r.Right - 30 - pw - f.Measure(h), r.Y + 5), Ui.Muted);
            }
        }

        Scroller.EndClip(sb);
        // The scroll bar down the side.
        Scroller.Bar(sb, new Rectangle(Box.Right - 11, RowTop, 3, Rows * RowH - 1), _scrollF, Rows, stock.Count);

        // Details of the selected item.
        int dy = RowTop + Rows * RowH + 4;
        Ui.Rule(sb, Box.X + 8, dy, Box.Width - 16);
        var cur = stock[Math.Clamp(_sel, 0, stock.Count - 1)];
        if (cur.Kind == ItemKind.Clothing && _merchantLook != null && _villager == null) DrawTryOn(sb, s, cur, frame);
        string info = ClothingDb.Get(cur.Id) is { Magic: true } magic ? "Magic: " + magic.Gift : cur.Description;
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
        f.Draw(sb, s.IsCreative ? "Endless gold" : $"{s.Gold}g", new Vector2(Box.X + 24, fy + 2), Gfx.TextDark);
        Ui.Hints(sb, Box.Right - 10, fy, ("Enter", _selling ? "sell" : "buy"), ("Shift", "x5"), ("Esc", "leave"));
    }

    /// <summary>Shows the farmer wearing the selected piece of clothing, next to the shop.</summary>
    static void DrawTryOn(SpriteBatch sb, GameState s, ItemDef cur, Rectangle portrait)
    {
        var c = ClothingDb.Get(cur.Id);
        if (c == null) return;
        var look = s.Look.Clone();
        look.Wear(c.Slot, c.Id);
        var box = new Rectangle(Box.Right + 6, Box.Y + 20, 48, 76);
        sb.Panel(box);
        sb.Draw(Sprites.FarmerSheet(look), new Rectangle(box.X + 8, box.Y + 8, 32, 56), Sprites.FarmerFrame(0, 0), Color.White);
        Ui.Font.DrawCentered(sb, "try on", new Vector2(box.Center.X, box.Bottom - 12), Gfx.TextMid);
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
        _box = Ui.Center(w, h);
    }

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
    static Rectangle Box => new(HighmeadowGame.ViewW / 2 - 190, HighmeadowGame.ViewH - 106, 380, 66);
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
        if (input.Cancel && _pages.Count > 0)
        {
            // Esc skips the rest of a long letter or talk in one go.
            sound("menu");
            _pages.Clear();
            Next();
            return Active;
        }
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
        if (_pages.Count > 0) f.Draw(sb, "Esc  skip", new Vector2(Box.Right - 22 - f.Measure("Esc  skip"), Box.Bottom - 15), Ui.Muted);
    }
}

/// <summary>Every key, on one page.</summary>
public static class ControlsPanel
{
    static readonly (string Keys, string What)[] Rows =
    {
        ("WASD / Arrows", "Walk (Shift: run)"),
        ("Space", "Jump (again: higher)"),
        ("Ctrl / Cmd", "Dodge roll"),
        ("Mouse", "Aim, up to 4 tiles away"),
        ("C / Left click", "Use tool or item"),
        ("E / Right click", "Talk, harvest, open, ship"),
        ("Hold C or E", "Water each dry patch"),
        ("Hold right click", "Action wheel: sit, wave"),
        ("F", "Super swing"),
        ("T / G", "Torch up or down / set one"),
        ("Z", "Drop one (Shift: the stack)"),
        ("K", "Level-up tree and perks"),
        ("Tab / I", "Backpack, crafting, building"),
        ("1-0, -, =", "Choose a hotbar slot"),
        ("Q / Wheel", "Previous / next slot"),
        ("O", "Friends and messages"),
        ("Enter", "Chat (@Name: to a friend)"),
        ("N / V", "Mute mic / hold to talk"),
        ("/", "Cheat window (creative, owner)"),
        ("H", "Show or hide tips"),
        ("Esc", "Pause menu"),
        ("J", "Song list: pick, pause, repeat"),
        ("M / F11", "Mute / fullscreen"),
    };

    public static void Draw(SpriteBatch sb)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.5f);
        int half = (Rows.Length + 1) / 2;
        var box = Ui.Center(466, 52 + half * 13);
        sb.Panel(box);
        f.DrawCentered(sb, "Controls", new Vector2(box.Center.X, box.Y + 10), Gfx.TextDark);
        Ui.Rule(sb, box.X + 8, box.Y + 22, box.Width - 16);
        // Two columns, with a rule between.
        sb.Fill(new Rectangle(box.Center.X - 1, box.Y + 28, 1, half * 13), Hex(0xC9AE7C));
        for (int i = 0; i < Rows.Length; i++)
        {
            var (k, w) = Rows[i];
            int col = i / half, x = box.X + 12 + col * 230;
            int y = box.Y + 29 + (i % half) * 13;
            f.Draw(sb, k, new Vector2(x, y), Hex(0xB5452F));
            f.Draw(sb, w, new Vector2(x + (col == 0 ? 86 : 56), y), Gfx.TextDark);
        }
        f.Draw(sb, "A gamepad works too.", new Vector2(box.X + 16, box.Bottom - 18), Ui.Muted);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 20, ("Esc", "back"));
    }
}

/// <summary>
/// The morning page: one of the valley's paintings on the right, and on the left the day that ended, what
/// sold (the gold counting up), any news (a faint, a new season, the merchant on the road), tomorrow's
/// weather, and a Next day button (Enter, E, Space, or a click on it).
/// </summary>
public sealed class SummaryPanel
{
    DayReport? _r;
    string? _saveNote;
    float _t;
    readonly PaintingFrame _art = new();
    bool _hover;

    /// <summary>Starts the painting as the farmer drifts off, so it's ready by morning.</summary>
    public void Prepare(bool now = false)
    {
        if (_art.Art < 0 || _r != null) _art.Start(now: now);
        _r = null;
    }

    public void Show(DayReport r, string? saveNote)
    {
        if (_art.Art < 0) _art.Start();
        _r = r;
        _saveNote = saveNote;
        _t = 0;
    }

    Rectangle Button => new(16, HighmeadowGame.ViewH - 30, 96, 18);

    public bool Update(float dt, Input input)
    {
        _t += dt;
        _art.Update(dt, Gfx.Device);
        _hover = input.MouseInView && Button.Contains(input.Mouse);
        if (_t < 0.6f) return true;
        bool go = input.Confirm || input.InteractPressed || input.LeftPressed && _hover;
        return !go;
    }

    float Alpha => Math.Min(1, _t * 3);

    public void Draw(SpriteBatch sb, float time)
    {
        if (_r == null) return;
        var f = Ui.Font;
        var r = _r;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        float a = Alpha;
        var light = Hex(0xE8DCC0) * a; var muted = Hex(0x8A7A66) * a; var gold = Hex(0xE8B83E) * a;
        sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * a);
        var fr = PaintingFrame.Region;
        _art.DrawBack(sb, a);

        // The day that ended, sliding in from the left.
        float slide = (1 - Math.Min(1, _t * 2.5f)) * -20;
        int x = 16 + (int)slide, right = fr.X - 22;
        f.Draw(sb, $"End of {r.Season} {r.Day}", new Vector2(x + 1, 21), Hex(0x0A0806) * (0.6f * a), 2);
        f.Draw(sb, $"End of {r.Season} {r.Day}", new Vector2(x, 20), Hex(0xFFF3D6) * a, 2);
        f.Draw(sb, $"Year {r.Year}", new Vector2(x, 40), muted);
        sb.Fill(new Rectangle(x, 52, right - x, 1), Hex(0xC89A40) * (0.7f * a));

        int y = 58;
        if (r.Sales.Count == 0)
        {
            f.Draw(sb, "Nothing shipped today.", new Vector2(x, y + 2), light);
            y += 14;
        }
        int room = Math.Max(2, (vh - 150) / 16), shown = 0;
        foreach (var line in r.Sales)
        {
            if (shown >= room)
            {
                f.Draw(sb, $"...and {r.Sales.Count - room} more", new Vector2(x, y + 2), muted);
                y += 13;
                break;
            }
            // Each line pops in after the one before.
            float la = Math.Clamp((_t - 0.25f - shown * 0.08f) * 5, 0, 1) * a;
            shown++;
            sb.Draw(Sprites.Icon(line.ItemId), new Vector2(x - (1 - la) * 6, y - 2), Color.White * la);
            f.Draw(sb, $"{ItemDb.Get(line.ItemId).Name} × {line.Count}", new Vector2(x + 20, y + 2), Hex(0xE8DCC0) * la);
            string tt = $"{line.Total}g";
            f.Draw(sb, tt, new Vector2(right - f.Measure(tt), y + 2), Hex(0xE8DCC0) * la);
            y += 16;
        }
        sb.Fill(new Rectangle(x, y + 1, right - x, 1), Hex(0x5A4A3A) * a);
        y += 6;
        f.Draw(sb, "Earned", new Vector2(x, y), light);
        // The gold counts up.
        int count = (int)MathF.Round(r.Earned * Math.Clamp((_t - 0.4f) / 1.1f, 0, 1));
        string total = $"{count}g";
        sb.Draw(Sprites.Coin, new Vector2(right - f.Measure(total) - 10, y), Color.White * a);
        f.Draw(sb, total, new Vector2(right - f.Measure(total), y), r.Earned > 0 ? Hex(0x9AD86A) * a : light);
        y += 15;
        if (r.Produce > 0)
        {
            f.Draw(sb, $"{r.Produce} eggs, wool and milk waiting in the barns.", new Vector2(x, y), muted);
            y += 11;
        }

        if (r.PassedOut || r.StayedUp)
        {
            string passed = r.StayedUp
                ? "You stayed up all night. Your hearts haven't mended, and you're running on what energy is left (at least half)."
                : r.Fainted
                    ? $"The night monsters wore you out and you fainted. A kind neighbour carried you home and took {r.GoldLost}g for the trouble."
                    : $"You fell asleep outside. A kind neighbour carried you home and took {r.GoldLost}g for the trouble.";
            foreach (var l in f.Wrap(passed, right - x))
            {
                f.Draw(sb, l, new Vector2(x, y), Hex(0xF08A6A) * a);
                y += 10;
            }
            y += 3;
        }

        var season = r.NewSeason ? r.Season.Next() : r.Season;
        if (r.NewSeason)
        {
            var banner = new Rectangle(x, y, right - x, 16);
            float pulse = 0.85f + 0.15f * MathF.Sin(_t * 4);
            sb.Fill(banner, Hex(0xC89A40) * (0.35f * a * pulse));
            sb.Draw(Sprites.SeasonIcon[(int)season], new Vector2(banner.X + 4, banner.Y + 3), Color.White * a);
            f.Draw(sb, $"{season} has come to Highmeadow!", new Vector2(banner.X + 18, banner.Y + 4), Hex(0xFFF3D6) * a);
            y += 20;
        }
        if (r.Merchant != null)
        {
            foreach (var l in f.Wrap($"{r.Merchant} is on the road today.", right - x))
            {
                f.Draw(sb, l, new Vector2(x, y), gold);
                y += 10;
            }
            y += 2;
        }

        string weather = r.Tomorrow switch
        {
            Weather.Rain => "Rain today. No watering needed!",
            Weather.Snow => "Snow today. Bundle up.",
            _ => "Clear skies today.",
        };
        sb.Draw(Sprites.WeatherIcon[(int)r.Tomorrow], new Vector2(x, y - 1), Color.White * a);
        f.Draw(sb, weather, new Vector2(x + 16, y + 2), light);

        // The button on, and the save note beside it.
        if (_t > 0.6f)
        {
            float ba = Math.Min(1, (_t - 0.6f) * 4) * a;
            var b = Button;
            sb.Fill(new Rectangle(b.X, b.Y + 2, b.Width, b.Height), Color.Black * (0.4f * ba));
            sb.Fill(b, (_hover ? Hex(0xF0C860) : Hex(0xC89A40)) * ba);
            sb.Fill(new Rectangle(b.X + 1, b.Y + 1, b.Width - 2, 1), Hex(0xFFE8A0) * ba);
            string label = "Next day  >";
            f.Draw(sb, label, new Vector2(b.Center.X - f.Measure(label) / 2, b.Y + 5 + (_hover ? -1 : 0)), Hex(0x3A2410) * ba);
            f.Draw(sb, "Enter", new Vector2(b.Right + 8, b.Y + 5), muted * ba);
        }
        if (_saveNote != null) f.Draw(sb, _saveNote, new Vector2(16, HighmeadowGame.ViewH - 9), muted * 0.8f);
    }

    public void DrawHiRes(SpriteBatch sb, Rectangle view)
    {
        if (_r == null) return;
        _art.DrawHiRes(sb, view, Alpha, Color.Black);
    }
}
