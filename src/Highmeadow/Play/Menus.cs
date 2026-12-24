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

    static float _shade;
    /// <summary>A new picture begins: nothing is dimmed yet.</summary>
    public static void NewFrame() => _shade = 0;

    /// <summary>Dims everything so far to this much, all in all: two things that share a dark background don't add up.</summary>
    public static void Shade(SpriteBatch sb, float a)
    {
        if (a <= _shade) return;
        Dim(sb, 1 - (1 - a) / (1 - _shade));
        _shade = a;
    }

    /// <summary>A box of this size in the middle of the screen.</summary>
    public static Rectangle Center(int w, int h) =>
        new(HighmeadowGame.ViewW / 2 - w / 2, HighmeadowGame.ViewH / 2 - h / 2, w, h);

    /// <summary>How wide a ribbon with this title is, between its ends.</summary>
    public static int BannerW(string text) => Lettering.Knows(text) ? Frames.RibbonW(text) : Gfx.Font.Measure(text) + 24;

    /// <summary>A red ribbon with folded, notched ends, with a title on it, centred on cx.</summary>
    public static void Banner(SpriteBatch sb, int cx, int y, string text)
    {
        if (Frames.DrawRibbon(sb, cx, y - 2, text)) return;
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

    /// <summary>A strip of dark wood with a lit upper edge, a little grain and a nail at each end.</summary>
    public static void Plank(SpriteBatch sb, Rectangle r, float a = 1)
    {
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x170C08) * a);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x170C08) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0x432817) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Hex(0x7A5030) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), Hex(0x2A170D) * a);
        for (int i = 0; i < r.Width / 16; i++)
        {
            int gx = r.X + 4 + i * 16 + (i * 7) % 9, gy = r.Y + 3 + (i * 5) % (r.Height - 6);
            sb.Fill(new Rectangle(gx, gy, Math.Min(5 + (i * 3) % 7, r.Right - 4 - gx), 1), Hex(0x321C10) * a);
        }
        foreach (int nx in new[] { r.X + 2, r.Right - 4 })
        {
            sb.Fill(new Rectangle(nx, r.Y + r.Height / 2 - 1, 2, 2), Hex(0x170C08) * a);
            sb.Fill(new Rectangle(nx, r.Y + r.Height / 2 - 1, 1, 1), Hex(0xC8A878) * a);
        }
    }

    /// <summary>A row of key caps and labels, right-aligned to x.</summary>
    public static void Hints(SpriteBatch sb, int right, int y, params (string Key, string Label)[] hints)
    {
        // A field to write in, with a controller: first of all, how to get at the letters.
        if (Pads.InUse && PadMap.Typing && PadMap.Page is { OnlyTyping: false, BoardOn: null }) hints = hints.Prepend(("Type", "write")).ToArray();
        y = Math.Min(y, HighmeadowGame.ViewH - 14);
        int w = 0;
        foreach (var (k, l) in hints) w += Gfx.KeyCapWidth(k) + 3 + Font.Measure(l) + 8;
        int x = right - w + 8;
        // A strip of dark wood behind the hints, so they read over grass, snow or sky alike.
        Plank(sb, new Rectangle(x - 6, y - 2, w + 4, 15));   // 6 px either side of the keys and words
        foreach (var (k, l) in hints)
        {
            sb.KeyCap(new Vector2(x, y), k);
            x += Gfx.KeyCapWidth(k) + 3;
            Font.Draw(sb, l, new Vector2(x, y + 2), Hex(0xFFF3D6));
            x += Font.Measure(l) + 8;
        }
    }
}

/// <summary>
/// Somebody's goods: Bruno's seeds, a merchant's wagon, the witch's wares, a village shop. The keeper looks on from
/// a frame beside the list, says a word about it, and has feelings about what you buy.
/// </summary>
public sealed class ShopMenu
{
    const int BoxW = 306, BoxH = 246, FrameW = Sprites.BustW * 2 + 2 * Sprites.FrameEdge, FrameH = Sprites.BustH * 2 + 2 * Sprites.FrameEdge;
    /// <summary>The frame hangs on the panel's left edge, over it by this much.</summary>
    const int Overlap = 5, TryOnW = 54;

    /// <summary>
    /// The list and the portrait beside it stand over to the right, so that the keeper themselves can be seen on the
    /// left; on a small screen they're in the middle.
    /// </summary>
    static Rectangle Box
    {
        get
        {
            int vw = HighmeadowGame.ViewW, whole = FrameW - Overlap + BoxW + TryOnW;
            int left = Math.Max((vw - whole) / 2, Math.Min(vw - whole - 24, vw / 2 - 130));
            return new Rectangle(Math.Max(4, left) + FrameW - Overlap, HighmeadowGame.ViewH / 2 - BoxH / 2, BoxW, BoxH);
        }
    }

    static Rectangle Frame => new(Box.X + Overlap - FrameW, Box.Y - 2, FrameW, FrameH);
    /// <summary>Where the shop begins on the screen: whoever keeps it stands to the left of that.</summary>
    public static int LeftEdge => Frame.X;

    const int RowH = 19, Rows = 6;
    static int RowTop => Box.Y + 74;

    int _sel, _scroll;
    float _scrollF, _typed, _wait;
    Speech _says = new("");
    MerchantActor? _merchant;
    LiveFace _face = new(Portraits.Bruno);
    float _voice;
    readonly Random _rng = new();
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
            return VillagerDb.WouldBuy(_villager, s.Inventory);
        }
        return _merchant != null ? s.MerchantStock() : s.ShopStock();
    }

    /// <summary>Whose shop it is, to know how far they've come (a travelling merchant hasn't one).</summary>
    Villager? Owner(GameState s) => _villager ?? (_merchant != null ? null : s.Somebody(_witch ? "witch" : "bruno"));

    /// <summary>The keeper says something, written out beside their portrait.</summary>
    void Say(string words)
    {
        _says = new Speech(words);
        _typed = _wait = 0;
        _face.GetReady(_says);
        _face.Feel(_says.MoodAt(0));
    }

    /// <summary>What's being said just now, as far as it's been said (for the test bot).</summary>
    public string Said => _says.Text[..(int)_typed];

    void Start(LiveFace face, float voice)
    {
        _sel = 0;
        _scroll = 0;
        _scrollF = 0;
        _merchant = null;
        _witch = false;
        _villager = null;
        _selling = false;
        _face = face;
        _voice = voice;
    }

    /// <summary>Opens a villager's shop: their goods, or (selling) what they'll buy from you.</summary>
    public void OpenVillager(GameState s, Villager v, LiveFace face, bool selling)
    {
        Start(face, v.Voice);
        _villager = v;
        _selling = selling;
        if (Courting.AtTheTill(v, selling) is { } cross)
        {
            Say(cross);
            return;
        }
        if (selling && ShopGrowth.Wanted(v, s.Clock.Season, s.Clock.TotalDays) is { Count: > 0 } wanted)
        {
            string what = string.Join(" and ", wanted.Select(id => ItemDb.Get(id).Name.ToLowerInvariant()));
            Say($"The city's crying out for {what} today! {{happy}}I'll give you {ShopGrowth.WantedPays(v) * 100:0}% more for {(wanted.Count == 1 ? "it" : "those")}. {{calm}}Anything else? The usual fair coin.");
            return;
        }
        if (!selling && ShopGrowth.OpensAgain(v, s.Clock.TotalDays))
        {
            var pride = ShopGrowth.Now(v).Where(o => o.Rank == ShopGrowth.Rank(v)).OrderByDescending(o => o.Price).FirstOrDefault();
            Say($"{{happy}}We've opened again, bigger than before, and everything's a tenth cheaper today!{(pride != null ? $" {{wink}}And have you seen this? {ItemDb.Get(pride.Id).Name}. There's none better in the valley." : "")}");
            return;
        }
        Say(selling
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
                VillagerRole.Seeds => "All of it picked this morning! {thinking}The potatoes and the pumpkins at the end are from my cellar, they keep for months. {happy}When it's gone, there's more tomorrow.",
                VillagerRole.Butcher => "Cuts for the pot, jerky for the road, salami for the soul.",
                _ => $"Welcome to the {v.Village} {v.ShopName.ToLowerInvariant()}! {v.Village} has the best prices this side of the pass.",
            });
    }

    /// <summary>Opens Baba Yaga's shop of magic things, by her cauldron: each hut's witch has her own wares.</summary>
    public void OpenWitch(GameState s, Building hut, LiveFace face)
    {
        Start(face, Keepers.WitchVoice);
        _witch = true;
        _witchStock = WitchHut.Stock(s.Seed, hut, s.Somebody("witch") is { } yaga ? ShopGrowth.Rank(yaga) : 1);
        Say(s.OwnedClothes.Any(id => ClothingDb.Get(id) is { Magic: true })
            ? "{happy}A spell-stitched coat? A brew? {wink}A tool that works by itself?"
            : "{happy}Don't be shy, I only eat the rude ones. {calm}Spell-sewn clothes, potions, enchanted tools. Each does something. {wink}Try and see.");
    }

    /// <summary>Opens Bruno's seed stall, or a travelling merchant's wagon.</summary>
    public void Open(GameState s, LiveFace face, MerchantActor? merchant = null)
    {
        Start(face, merchant != null && s.Merchant is { } visit ? Keepers.MerchantVoice(visit) : Keepers.BrunoVoice);
        _merchant = merchant;
        if (merchant != null)
        {
            Say("{happy}Wares from over the passes! Fine clothes, curios and seeds for the coming season. Have a look.");
            return;
        }
        if (s.Somebody("bruno") is { } b && ShopGrowth.Rank(b) == 1)
        {
            Say("There's not much on the shelf yet, I know. {happy}But every packet's from my own shed. Get on with that farm of yours, and I'll get on with my stand!");
            return;
        }
        Say(s.Clock.Season switch
        {
            Season.Spring => "Radishes are quick, edelweiss pays well. {happy}Every packet's from my own shed.",
            Season.Summer => "Blueberries keep giving all season. {thinking}Water them well, mind, in this heat.",
            Season.Fall => "Pumpkins take their time. {happy}So does everything worth having.",
            _ => "Frost kale, and not much else. {happy}But what a kale it is!",
        });
    }

    static Rectangle RowRect(int i) => new(Box.X + 8, RowTop + i * RowH, Box.Width - 16, RowH - 1);

    int Price(GameState s, ItemDef def) => _villager != null
        ? (_selling ? s.OfferFor(_villager, def) : s.Cost(VillagerDb.PriceAt(_villager, def), _villager))
        : _merchant != null ? s.Cost(GameState.PriceOf(def, true))
        : s.Cost(GameState.PriceOf(def, false), s.Somebody(_witch ? "witch" : "bruno")!); // (these two have friends as well)

    /// <summary>How many there are left today, where that's limited; otherwise nothing.</summary>
    int? Left(GameState s, ItemDef def) => _villager != null && !_selling && s.LeftAt(_villager, def) is var n && n != int.MaxValue ? n : null;
    bool SoldOut(GameState s, ItemDef def) => Left(s, def) == 0;

    void KeepInView()
    {
        if (_sel < _scroll) _scroll = _sel;
        if (_sel >= _scroll + Rows) _scroll = _sel - Rows + 1;
    }

    /// <summary>Returns false when the shop closes.</summary>
    public bool Update(float dt, Input input, GameState s, List<GameEvent> ev, Action<string> sound, Action<float> babble)
    {
        Talk(dt, babble);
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
            int gold = s.Gold;
            bool hungry = _villager != null && _selling && s.MarketRate(_villager, def) >= 1;
            if (_villager != null && _selling) s.SellTo(_villager, def.Id, qty, ev);
            else if (_villager != null) s.BuyFrom(_villager, def.Id, qty, ev);
            else s.Buy(def.Id, qty, ev, merchant: _merchant != null, unitPrice: Price(s, def));
            if (hungry && s.MarketRate(_villager!, def) < 1)
            {
                _face.React(Mood.Thinking);
                Say(Keepers.HadEnough(_rng, def));
            }
            else Mind(def, s, gold);
        }
        return true;
    }

    /// <summary>What the keeper makes of that: pleased with a sale, sorry when the purse is too light.</summary>
    void Mind(ItemDef def, GameState s, int before)
    {
        // (Somebody who's cross takes the money, and that's all.)
        if (_villager is { } sour && Courting.IsHurt(sour)) _face.React(s.Gold != before ? Mood.Cross : Mood.Sad);
        else if (s.Gold > before) React(Mood.Happy, Keepers.Bought);
        else if (s.Gold < before) React(before - s.Gold >= 500 ? Mood.Laugh : Mood.Happy, Keepers.Sold);
        else if (def.Kind == ItemKind.Clothing && s.OwnedClothes.Contains(def.Id)) _face.React(Mood.Thinking);
        else if (SoldOut(s, def)) React(Mood.Sad, _ => _villager is { Role: VillagerRole.Seeds }
            ? s.GoneToTheCity(_villager, def) ? "Oh, Tobiah was here first! {happy}The city wants every last one of those today, and he pays well."
                : "{sad}That was the last of those. {happy}But I'll be out picking again in the morning!"
            : "{sad}That was the last one for today. {happy}Something like that takes its time. Come by tomorrow!");
        else if (!_selling && s.Gold < Price(s, def) && !s.IsCreative) React(Mood.Sad, Keepers.TooDear);
        else if (!_selling && !s.IsCreative) React(Mood.Surprised, Keepers.NoRoom);

        void React(Mood mood, Func<Random, string> words)
        {
            _face.React(mood);
            // (A word every time would soon be too many.)
            if (Said.Length == _says.Text.Length && _rng.NextDouble() < 0.6 || mood is Mood.Sad or Mood.Surprised) Say(words(_rng));
        }
    }

    /// <summary>The words coming out, and the mouth and the voice with them.</summary>
    void Talk(float dt, Action<float> babble)
    {
        string text = _says.Text;
        bool talking = _typed < text.Length;
        if (talking)
        {
            _wait -= dt;
            int before = (int)_typed;
            if (_wait <= 0) _typed = Math.Min(text.Length, _typed + dt * TalkBox.TypeSpeed);
            int now = (int)_typed;
            if (now != before)
            {
                if (Speech.PauseAfter(text, now - 1) is > 0 and var rest) _wait = rest / TalkBox.TypeSpeed;
                if (now < text.Length) _face.Feel(_says.MoodAt(now));
                if (now / 2 != before / 2 && now < text.Length && char.IsLetter(text[now])) babble(_voice + (now * 7 % 5 - 2) * 0.04f);
            }
            _face.Say(_wait > 0 || now >= text.Length ? Lips.Rest : Speech.LipsFor(text, now));
        }
        _face.Update(dt, talking && _wait <= 0);
    }

    void KeepInViewUnlessScrolled(Input input)
    {
        if (input.Wheel == 0 && (input.MenuUp || input.MenuDown)) KeepInView();
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.3f);
        sb.Panel(Box);

        string title = _villager != null ? (_selling ? $"Selling to {_villager.Name}" : _villager.Folk != null && ShopGrowth.Rank(_villager) == ShopGrowth.MaxRank ? $"{_villager.Name}, {_villager.Title}" : $"{_villager.Name} the {_villager.Title}")
            : _witch ? WitchHut.Name : _merchant != null ? _merchant.Name + "'s Wagon" : "Bruno's Seeds";
        Ui.Banner(sb, Box.X + 24 + Ui.BannerW(title) / 2, Box.Y - 3, title);
        // (The rows keep their places: the words are broken into lines as a whole, and then come out.)
        int left = (int)_typed;
        var lines = f.Wrap(_says.Text, Box.Width - 36);
        for (int i = 0; i < lines.Count && i < 4 && left > 0; i++)
        {
            f.Draw(sb, left >= lines[i].Length ? lines[i] : lines[i][..left], new Vector2(Box.X + 20, Box.Y + 28 + i * 10), Gfx.TextMid);
            left -= lines[i].Length + 1;
        }

        Ui.Rule(sb, Box.X + 8, RowTop - 5, Box.Width - 16);
        bool cross = _villager != null && Courting.IsHurt(_villager);
        if (cross)
        {
            // She's cross, and it's in the prices: a red slip pinned to the corner says by how much.
            string how = _selling ? $"{_villager!.Name} is cross: -{Courting.PaysLess(_villager) * 100:0}%" : $"{_villager!.Name} is cross: +{Courting.Dearer(_villager) * 100:0}%";
            int hw = f.Measure(how) + 22;
            var slip = new Rectangle(Box.Right - hw - 9, Box.Y + 11, hw, 14);
            sb.Fill(new Rectangle(slip.X + 1, slip.Y + 2, slip.Width, slip.Height), Color.Black * 0.22f);
            sb.Fill(slip, Hex(0x8E2A20));
            sb.Fill(new Rectangle(slip.X + 1, slip.Y + 1, slip.Width - 2, slip.Height - 2), Hex(0xB23A2C));
            sb.Fill(new Rectangle(slip.X + 1, slip.Y + 1, slip.Width - 2, 1), Hex(0xD0604C));
            HeartToast.DrawHalf(sb, slip.X + 8.5f - 1, slip.Y + 7, true);
            HeartToast.DrawHalf(sb, slip.X + 8.5f + 1, slip.Y + 8, false);
            f.Draw(sb, how, new Vector2(slip.X + 17, slip.Y + 4), Hex(0xFFE9D2));
        }

        var stock = Stock(s);
        if (stock.Count == 0) return;
        var owner = Owner(s);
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
            int? there = Left(s, def);
            bool afford = (_selling || s.Gold >= priceValue || s.IsCreative) && !owned && there != 0;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
                float bob = MathF.Round(MathF.Sin(time * 8) * 1);
                f.Draw(sb, "►", new Vector2(r.X + 2 + bob, r.Y + 5), Hex(0xD9502F));
            }
            sb.Draw(Sprites.Icon(def.Id), new Vector2(r.X + 11, r.Y + 1), Color.White * (afford ? 1 : 0.5f));
            // How rare it is: a small cut stone before the name, and the name in its colour.
            var rare = ShopGrowth.RarityOf(def);
            int nx = r.X + 31;
            if (rare > Rarity.Common)
            {
                Rare.Gem(sb, nx, r.Y + 6, rare, afford ? 1 : 0.5f, time + i);
                nx += 10;
            }
            f.Draw(sb, def.Name, new Vector2(nx, r.Y + 5), afford ? Rare.Ink(rare) : Ui.Muted);
            nx += f.Measure(def.Name) + 6;
            if (there > 0)
            {
                f.Draw(sb, $"×{there}", new Vector2(nx, r.Y + 5), Hex(0x6E8A3C));
                nx += f.Measure($"×{there}") + 6;
            }
            if (owner != null && (_selling ? s.IsWanted(owner, def) : ShopGrowth.IsNew(owner, def.Id, s.Clock.TotalDays))) Rare.Tag(sb, nx, r.Y + 3, _selling ? "wanted" : "new", _selling ? Hex(0x3E7A3A) : Hex(0xB5342A));
            string price = owned ? "owned" : there == 0 ? "sold out" : _selling ? "+" + priceValue + "g" : priceValue + "g";
            int pw = f.Measure(price);
            // They've had a good many of those today: a small arrow down, and the price in brown.
            bool full = _selling && _villager != null && s.MarketRate(_villager, def) < 0.995f;
            if (full)
                for (int k = 0; k < 4; k++) sb.Fill(new Rectangle(r.Right - 25 - pw + k, r.Y + 8 + k, 7 - 2 * k, 1), Hex(0xB5652F));
            f.Draw(sb, price, new Vector2(r.Right - 6 - pw, r.Y + 5), cross && !owned && there != 0 ? Hex(0xC02A1C) : full ? Hex(0xA8562A) : afford ? Gfx.TextDark : there == 0 ? Ui.Muted : Hex(0xB5452F));
            if (there != 0) sb.Draw(Sprites.Coin, new Vector2(r.Right - 16 - pw, r.Y + 5), Color.White);
            int have = def.Kind == ItemKind.Animal ? 0 : s.Inventory.Count(def.Id);
            if (_selling) have = s.Inventory.Count(def.Id);
            // What it used to cost, struck out.
            if (cross && !_selling && !owned && there != 0 && s.Cost(VillagerDb.PriceAt(_villager!, def), _villager!, cross: false) is var usual && usual != priceValue)
            {
                string old = usual.ToString();
                int ow = f.Measure(old), ox = r.Right - 21 - pw - ow;
                f.Draw(sb, old, new Vector2(ox, r.Y + 5), Ui.Muted);
                sb.Fill(new Rectangle(ox - 2, r.Y + 8, ow + 3, 1), Hex(0xC02A1C));
                pw += ow + 6;
            }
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
        if (cur.Kind == ItemKind.Clothing) DrawTryOn(sb, s, cur);
        string info = TellOf(cur);
        if (_selling && _villager != null && s.MarketRate(_villager, cur) is < 0.995f and var rate)
            info = $"That's a good many for one day: {rate * 100:0}% of the usual price now. In the morning it's back to {s.FullOfferFor(_villager, cur)}g.";
        // (Two lines, or three a little closer together.)
        var il = f.Wrap(PadMap.Words(info), Box.Width - 24);
        for (int i = 0; i < il.Count && i < 3; i++)
            f.Draw(sb, il[i], new Vector2(Box.X + 12, dy + (il.Count > 2 ? 4 + i * 9 : 5 + i * 10)), Gfx.TextMid);

        // Footer.
        int fy = Box.Bottom - 20;
        sb.Draw(Sprites.Coin, new Vector2(Box.X + 12, fy + 2), Color.White);
        f.Draw(sb, s.IsCreative ? "Endless gold" : $"{s.Gold}g", new Vector2(Box.X + 24, fy + 2), Gfx.TextDark);
        Ui.Hints(sb, Box.Right - 10, fy, ("Enter", _selling ? "sell" : "buy"), ("Shift", "x5"), ("Esc", "leave"));

        // The keeper, in a carved frame hung on the edge of it all.
        var frame = Frame;
        sb.Draw(Gfx.Glow, new Rectangle(frame.X - 10, frame.Y - 4, frame.Width + 20, frame.Height + 16), Color.Black * 0.4f);
        _face.Draw(sb, frame.X + Sprites.FrameEdge, frame.Y + Sprites.FrameEdge, 2);
        sb.Draw(Sprites.PortraitFrame(2), new Vector2(frame.X, frame.Y), Color.White);
        if (owner != null && ShopGrowth.Has(owner)) RankPlaque.Hang(sb, owner, s, new Rectangle(frame.X + 2, frame.Bottom - 1, frame.Width - 8, Box.Bottom - frame.Bottom - 4), time);
    }

    /// <summary>What a shop tells about a thing, in the two or three lines under its list.</summary>
    static string TellOf(ItemDef cur)
    {
        // (What a fine dish does for you comes first.)
        if (ShopGrowth.Treat(cur.Id) is { } treat) return $"{treat.Effect} Restores {cur.Energy} energy and {ItemDef.HeartsFor(cur.Energy)} hearts.";
        if (cur.Kind != ItemKind.Crop && cur.CropId != null)
        {
            var crop = CropDb.Get(cur.CropId);
            return $"{crop.SeasonText}. Ready in {crop.DaysToMature} days" +
                   (crop.Regrows ? $", then every {crop.RegrowDays}." : ".") +
                   $" Sells for {crop.SellPrice}g" + (crop.Yield > 1 ? $" (x{crop.Yield})." : ".");
        }
        string info = ClothingDb.Get(cur.Id) is { Magic: true } magic ? "Magic: " + magic.Gift : cur.Description;
        if (cur.Kind == ItemKind.Crop)
        {
            var dishes = RecipeDb.All.Where(r => r.Needs.Any(n => n.Matches(cur))).Select(r => r.Def.Name.ToLowerInvariant()).Distinct().Take(3).ToList();
            if (dishes.Count > 0) info += $" Good for {string.Join(", ", dishes)}.";
        }
        return info;
    }

    /// <summary>Whatever has more to tell than a shop has room for.</summary>
    internal static IEnumerable<string> TooLong() =>
        ItemDb.All.Where(d => !d.Bound && Ui.Font.Wrap(TellOf(d), BoxW - 24).Count > 3).Select(d => $"shop, {d.Id}: {TellOf(d)}");

    /// <summary>Shows the farmer wearing the selected piece of clothing, next to the shop.</summary>
    static void DrawTryOn(SpriteBatch sb, GameState s, ItemDef cur)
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

/// <summary>A question in a small framed box: what it is on a ribbon, a picture if it has one, and the answers.</summary>
public sealed class ChoiceBox
{
    string _title = "";
    string[] _options = Array.Empty<string>();
    int _sel;
    Rectangle _box;
    string? _note;
    Point _art;
    Action<SpriteBatch, Rectangle, int, float>? _paint;

    public string Title => _title;

    public void Open(string title, int selected, params string[] options)
    {
        (_title, _options, _sel) = (title, options, selected);
        (_note, _art, _paint) = (null, Point.Zero, null);
        Fit();
    }

    /// <summary>Puts a picture over the answers, and a line under it that says more. (The painter gets what's chosen, and the time.)</summary>
    public void Show(Point size, Action<SpriteBatch, Rectangle, int, float> paint, string? note = null)
    {
        (_art, _paint, _note) = (size, paint, note);
        Fit();
    }

    /// <summary>Where the answers begin, below everything else.</summary>
    int Top => 20 + (_paint != null ? _art.Y + 6 : 0) + (_note != null ? 14 : 0);

    void Fit()
    {
        var f = Ui.Font;
        int w = Math.Max(Ui.BannerW(_title) + 8, _options.Max(o => f.Measure(o)) + 40);
        if (_note != null) w = Math.Max(w, f.Measure(_note) + 24);
        w = Math.Max(w, _art.X + 20);
        _box = Ui.Center(w, Top + _options.Length * 15 + 8);
    }

    Rectangle Row(int i) => new(_box.X + 9, _box.Y + Top + i * 15, _box.Width - 18, 14);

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
        Ui.Banner(sb, _box.Center.X, _box.Y - 2, _title);
        if (_paint != null) _paint(sb, new Rectangle(_box.Center.X - _art.X / 2, _box.Y + 18, _art.X, _art.Y), _sel, time);
        if (_note != null) f.DrawCentered(sb, _note, new Vector2(_box.Center.X, _box.Y + Top - 12), Gfx.TextMid);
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
    const int Rows = 4;
    static Rectangle Box => new(HighmeadowGame.ViewW / 2 - 190, HighmeadowGame.ViewH - 110, 380, 70);
    readonly Queue<string> _pages = new();
    string _speaker = "";
    string _text = "";
    float _shown;

    public bool Active => _text.Length > 0;

    public void Show(string speaker, params string[] pages)
    {
        _speaker = speaker;
        _pages.Clear();
        // (A page with more to say than the box holds goes on on the next.)
        foreach (var p in pages)
        {
            var rows = Ui.Font.Wrap(PadMap.Words(p), Box.Width - 24);
            for (int i = 0; i < rows.Count; i += Rows) _pages.Enqueue(string.Join(" ", rows.Skip(i).Take(Rows)));
        }
        Next();
    }

    void Next()
    {
        _text = _pages.Count > 0 ? PadMap.Words(_pages.Dequeue()) : "";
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
        for (int i = 0; i < lines.Count && i < Rows; i++)
        {
            string l = lines[i];
            string part = left >= l.Length ? l : l[..Math.Max(0, left)];
            left -= l.Length + 1;
            f.Draw(sb, part, new Vector2(Box.X + 12, Box.Y + 15 + i * 11), Gfx.TextDark);
            if (left < 0) break;
        }
        // Name tag.
        Ui.Banner(sb, Box.X + 24 + Ui.BannerW(_speaker) / 2, Box.Y - 9, _speaker);
        if (_shown >= _text.Length)
        {
            float bob = MathF.Round(MathF.Sin(time * 6) * 1.5f);
            string mark = _pages.Count > 0 ? "►" : "×";
            f.Draw(sb, mark, new Vector2(Box.Right - 16, Box.Bottom - 15 + bob), Hex(0xD9502F));
        }
        if (_pages.Count > 0) f.Draw(sb, PadMap.Words("Esc  skip"), new Vector2(Box.Right - 22 - f.Measure(PadMap.Words("Esc  skip")), Box.Bottom - 15), Ui.Muted);
    }
}

/// <summary>Every key, on one page.</summary>
public static class ControlsPanel
{
    static readonly (string Keys, string What)[] Rows =
    {
        ("WASD / Arrows", "Walk (Shift: run)"),
        ("Space", "Jump"),
        ("Ctrl / Cmd", "Dodge roll"),
        ("Mouse", "Aim, up to 4 tiles away"),
        ("C / Left click", "Use tool or item"),
        ("E / Right click", "Talk, harvest, open, ship"),
        ("Hold C or E", "Water each dry patch"),
        ("Hold right click", "Action wheel: sit, wave"),
        ("F, R, B, Y / P", "Superpowers / their page"),
        ("T / G", "Torch up or down / set one"),
        ("Z", "Drop one (Shift: the stack)"),
        ("K", "Level-up tree and perks"),
        ("L", "Your quests"),
        ("U", "The guide: how to play"),
        ("X", "The calendar"),
        ("Alt", "Whistle for your horse, on, off"),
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

    public static Rectangle Box => Ui.Center(466, 50 + (Rows.Length + 1) / 2 * 13);
    static readonly NoticeBoard Board = new("Controls");
    public static void GetReady() => NoticeBoard.GetReady("Controls", Box);

    public static void Draw(SpriteBatch sb) => Board.Hang(sb, Box, () => { if (Pads.InUse) DrawPad(sb); else DrawPage(sb); });

    // What stands on each side of the controller's picture, in rows that belong together: buttons by their sign.
    static int[][] LeftRows => Pads.Kind is PadKind.Xbox or PadKind.Nintendo
        ? new[] { new[] { (int)Pb.LT }, new[] { (int)Pb.LB }, new[] { (int)Pb.Back }, new[] { PadMap.LeftStick, (int)Pb.LS }, new[] { (int)Pb.Up, (int)Pb.Left, (int)Pb.Right, (int)Pb.Down } }
        : new[] { new[] { (int)Pb.LT }, new[] { (int)Pb.LB }, new[] { (int)Pb.Back }, new[] { (int)Pb.Up, (int)Pb.Left, (int)Pb.Right, (int)Pb.Down }, new[] { PadMap.LeftStick, (int)Pb.LS } };
    static readonly int[][] RightRows = { new[] { (int)Pb.RT }, new[] { (int)Pb.RB }, new[] { (int)Pb.Start }, new[] { (int)Pb.Y, (int)Pb.X, (int)Pb.B, (int)Pb.A }, new[] { PadMap.RightStick, (int)Pb.RS } };

    /// <summary>The controller itself, with a line from every button to what it does.</summary>
    static void DrawPad(SpriteBatch sb)
    {
        var f = Ui.Font;
        var box = Box;
        var kind = Pads.Kind;
        var at = new Vector2(box.Center.X - PadArt.W / 2, box.Y + 32);
        var line = Hex(0xB08A50);

        void Side(int[][] groups, bool left)
        {
            int y = box.Y + 29, edge = left ? box.X + 133 : box.Right - 133;
            foreach (var group in groups)
            {
                int top = y;
                foreach (int sign in group)
                {
                    string what = sign switch
                    {
                        PadMap.LeftStick => "Walk",
                        PadMap.RightStick => "Aim, pointer",
                        >= (int)Pb.Up and <= (int)Pb.Right when PadMap.Walks => "Walk",
                        _ => PadMap.Name(PadMap.World[sign]),
                    };
                    int w = PadSigns.Width(sign);
                    PadSigns.Draw(sb, new Vector2(left ? edge - 6 - w : edge + 6, y), sign);
                    int tx = left ? edge - 10 - w - f.Measure(what) : edge + 10 + w;
                    f.Draw(sb, what, new Vector2(tx, y + 2), what == "Nothing" ? Ui.Muted : Gfx.TextDark);
                    y += 14;
                }
                // A bracket round what belongs together, and a line over to it.
                int bottom = y - 4, mid = (top + bottom) / 2, bx = edge + (left ? -2 : 1);
                sb.Fill(new Rectangle(bx, top + 1, 1, bottom - top - 1), line);
                var spot = at + PadArt.Spot(kind, group[0] is (int)Pb.Up ? PadMap.Cross : group[0]);
                if (group.Length == 4 && !left) spot = at + (PadArt.Spot(kind, (int)Pb.Y) + PadArt.Spot(kind, (int)Pb.A) + PadArt.Spot(kind, (int)Pb.X) + PadArt.Spot(kind, (int)Pb.B)) / 4;
                if (group[0] is (int)Pb.Back or (int)Pb.Start)
                {
                    // Over the round buttons, along the controller's upper edge.
                    var over = new Vector2(spot.X + (left ? -1 : 1) * (spot.Y - at.Y - 24), at.Y + 24);
                    Thread(sb, new Vector2(bx, mid), over, dot: false);
                    Thread(sb, over, spot, dot: true);
                }
                else Thread(sb, new Vector2(bx, mid), spot, dot: true);
                y += 1;
            }
        }
        sb.Draw(PadArt.Get(sb.GraphicsDevice, kind), at, Color.White);
        Side(LeftRows, true);
        Side(RightRows, false);
        string name = Pads.Name.Length is > 0 and < 40 ? Pads.Name : "Your controller";
        f.DrawCentered(sb, name, new Vector2(box.Center.X, at.Y + PadArt.H + 4), Hex(0xB5452F));
        f.DrawCentered(sb, "Change it all in the settings, under Controller.", new Vector2(box.Center.X, box.Bottom - 26), Ui.Muted);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Esc", "back"));
    }

    /// <summary>Straight out from the words, and then down or up to the button: a thin line with a dot at its end.</summary>
    static void Thread(SpriteBatch sb, Vector2 from, Vector2 to, bool dot)
    {
        int n = (int)Math.Max(MathF.Abs(to.X - from.X), MathF.Abs(to.Y - from.Y));
        float turn = Math.Max(0, 1 - MathF.Abs(to.Y - from.Y) / Math.Max(1, MathF.Abs(to.X - from.X)));   // level first, then at 45 degrees
        for (int i = 0; i <= n; i++)
        {
            float k = i / (float)n;
            float y = turn >= 1 ? from.Y : MathHelper.Lerp(from.Y, to.Y, Math.Max(0, (k - turn) / Math.Max(0.001f, 1 - turn)));
            var p = new Vector2(MathF.Round(MathHelper.Lerp(from.X, to.X, k)), MathF.Round(y));
            sb.Fill(new Rectangle((int)p.X, (int)p.Y + 1, 1, 1), Color.Black * 0.25f);
            sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Hex(0xF2C14E));
        }
        if (!dot) return;
        sb.Fill(new Rectangle((int)to.X - 1, (int)to.Y - 1, 3, 3), Hex(0x17121C));
        sb.Fill(new Rectangle((int)to.X, (int)to.Y, 1, 1), Hex(0xFFF0B0));
    }

    static void DrawPage(SpriteBatch sb)
    {
        var f = Ui.Font;
        int half = (Rows.Length + 1) / 2;
        var box = Box;
        // Two columns, with a rule between.
        sb.Fill(new Rectangle(box.X + 238, box.Y + 28, 1, half * 13), Hex(0xC9AE7C));
        for (int i = 0; i < Rows.Length; i++)
        {
            var (k, w) = Rows[i];
            int col = i / half, x = box.X + 12 + col * 234;
            int y = box.Y + 29 + (i % half) * 13;
            f.Draw(sb, k, new Vector2(x, y), Hex(0xB5452F));
            f.Draw(sb, w, new Vector2(x + (col == 0 ? 86 : 56), y), Gfx.TextDark);
        }
        f.DrawCentered(sb, "Or play with a controller, any there is: plug it in, touch it, and its buttons stand here.", new Vector2(box.Center.X, box.Bottom - 17), Ui.Muted);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Esc", "back"));
    }
}
