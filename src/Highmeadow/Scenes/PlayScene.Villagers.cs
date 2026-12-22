using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>The people of the valley: walking about, talking, trading, and selling land.</summary>
public sealed partial class PlayScene
{
    readonly List<VillagerActor> _villagerActors = new();
    readonly VillagerPanel _villagerPanel = new();
    VillagerActor? _talking;
    bool _shopFromVillager, _shopTraded;

    // Choosing a plot of land to buy.
    Point _landAt;            // top-left tile of the plot
    Point _landSize = new(6, 5);
    Point? _landDrag;         // where a mouse drag started
    float _landHold;          // how long an arrow key has been held, for repeating
    const int LandMax = 32;

    // ───────────────────────── Walking about ─────────────────────────

    int _villagersSynced = -1;

    /// <summary>
    /// Keeps one walking person for each villager whose house still stands. New villages grow with
    /// the valley: their people join those already about.
    /// </summary>
    void SyncVillagers()
    {
        if (_villagersSynced == _s.Villagers.Count) return;
        var have = _villagerActors.Select(a => a.Data.Id).ToHashSet();
        var stand = _s.Outdoors.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.ShippingBin && b.W >= 3);
        foreach (var v in _s.Villagers)
            if (!have.Contains(v.Id) && _s.Outdoors.BuildingById(v.HomeId) is { } home)
                _villagerActors.Add(new VillagerActor(v, home, stand));
        _villagersSynced = _s.Villagers.Count;
        // The shops of each village, for its people to pop into.
        foreach (var village in _villagerActors.Where(a => !a.Data.Passing).GroupBy(a => a.Data.Village))
        {
            var shops = village.Where(a => a.Data.KeepsShop).Select(a => a.Home).ToList();
            foreach (var a in village) a.Shops = shops;
        }
    }

    int _passingDay = -1, _passingFor;
    readonly HashSet<string> _passingIn = new();   // the villages that have theirs today

    /// <summary>
    /// People passing through: each village with shops has a few travellers about for the day, going from one
    /// shop to the next. There are new ones every morning (the same ones for everybody playing together).
    /// </summary>
    void SyncPassing()
    {
        int day = _s.Clock.TotalDays;
        if (_passingDay == day && _passingFor == _villagersSynced) return;
        if (_passingDay != day)
        {
            _villagerActors.RemoveAll(a => a.Data.Passing);
            _passingIn.Clear();
        }
        (_passingDay, _passingFor) = (day, _villagersSynced);
        var names = _villagerActors.Select(a => a.Data.Name).ToHashSet();
        var villages = _villagerActors.Where(a => !a.Data.Passing).GroupBy(a => a.Data.Village).ToList();
        foreach (var village in villages)
        {
            var shops = village.Where(a => a.Data.KeepsShop).Select(a => a.Home).ToList();
            if (shops.Count == 0 || !_passingIn.Add(village.Key)) continue;
            var rng = new Random(village.Key.Aggregate(day * 7919 + 17, (h, c) => unchecked(h * 31 + c)));
            var elsewhere = villages.Select(v => v.Key).Where(v => v != village.Key).ToList();
            for (int n = Math.Min(shops.Count, 1 + rng.Next(3)); n > 0; n--)
            {
                var data = VillagerDb.Traveller(rng, elsewhere, names);
                names.Add(data.Name);
                var a = new VillagerActor(data, shops[rng.Next(shops.Count)]) { Shops = shops };
                a.GoShopping(a.Home, 2 + rng.Next(50));
                _villagerActors.Add(a);
            }
        }
    }

    void UpdateVillagers(float dt, int minutes, bool inside)
    {
        SyncVillagers();
        SyncPassing();
        ShutDoorsAjar(dt);
        var w = _s.Outdoors;
        foreach (var a in _villagerActors)
        {
            a.Farmer = inside ? null : _player.Pos;
            a.Update(dt, w, minutes, _s.Weather);
            // A little hum or a word now and then, when they're close enough to hear.
            if (a.JustEmoted && !inside)
            {
                float vol = NearPlayer(a.Pos, 0.22f);
                if (vol > 0.01f) Voice(a.Data, vol, a.Pos);
            }
            a.JustEmoted = false;
            if (a.UsedDoor is { } door)
            {
                a.UsedDoor = null;
                if (!inside) SwingFor(door);
            }
        }
    }

    // House doors people have gone through, still to swing shut: building id and seconds left.
    readonly Dictionary<int, float> _doorsAjar = new();

    /// <summary>Somebody goes in or out of a house nearby: its door opens, and shuts again behind them.</summary>
    void SwingFor(Building b)
    {
        float vol = NearPlayer(TileCenter(new Point(b.DoorFront.X, b.DoorFront.Y)), 0.2f);
        if (vol < 0.02f || !Doorways.Swings(b) || _mode == Mode.Door) return;
        _view.Renderer.SwingDoor(b.Id, true, time: 0.2f);
        _doorsAjar[b.Id] = 0.7f;
        Sfx("door", vol, 0.1f);
    }

    void ShutDoorsAjar(float dt)
    {
        foreach (var id in _doorsAjar.Keys.ToList())
        {
            _doorsAjar[id] -= dt;
            if (_doorsAjar[id] > 0) continue;
            _doorsAjar.Remove(id);
            _view.Renderer.SwingDoor(id, false, time: 0.25f);
        }
    }

    /// <summary>Everyone there is to talk to where the farmer is: out in the valley, or in the shop they're in.</summary>
    IReadOnlyList<VillagerActor> PeopleHere =>
        _s.World.IsShop ? _shopFolk.All : _s.World.IsInterior ? Array.Empty<VillagerActor>() : _villagerActors;

    /// <summary>One syllable of a villager's voice, panned towards where they stand.</summary>
    void Voice(Villager v, float volume, Vector2? at = null)
    {
        float pan = at is { } p ? Math.Clamp((p.X - _player.Pos.X) / 160f, -0.8f, 0.8f) : 0;
        float pitch = v.Voice + ((float)_rng.NextDouble() - 0.5f) * 0.12f;
        _g.Audio.PlayAt($"babble{_rng.Next(5)}", volume, pitch, pan);
    }

    float _prepaintT;

    /// <summary>
    /// Four times a second: has the sheets of the people within a couple of screens, and the
    /// portraits of those near enough to talk to, painted ahead on worker threads (see Art.Prepaint),
    /// so walking into a village or up to a merchant doesn't stop the game while they're painted.
    /// </summary>
    void PrepaintNear(float dt)
    {
        _prepaintT -= dt;
        if (_prepaintT > 0) return;
        _prepaintT = 0.25f;
        if (!_backdropsAsked)
        {
            _backdropsAsked = true;
            Art.Prepaint.Backdrops();
        }
        var (vw, vh) = WorldView;
        float cx = _cam.X + vw / 2f, cy = _cam.Y + vh / 2f;
        foreach (var a in _villagerActors)
        {
            float dx = Math.Abs(a.Pos.X - cx), dy = Math.Abs(a.Pos.Y - cy);
            if (dx < vw * 2 && dy < vh * 2) Art.Prepaint.Farmer(a.Look);
            if (dx < vw && dy < vh) Art.Prepaint.Bust(Portraits.Of(a.Data, a.Look));
        }
        foreach (var f in _farmers.Values) Art.Prepaint.Farmer(f.Look);
        if (_s.Merchant is { } visit)
        {
            var look = Appearance.Random(new Random(visit.LookSeed));
            Art.Prepaint.Farmer(look);
            Art.Prepaint.Bust(Portraits.Merchant(look, visit.LookSeed));
        }
        Art.Prepaint.Bust(Portraits.Bruno);
        Art.Prepaint.Bust(Portraits.Witch);
        PrepaintShops();
    }

    bool _backdropsAsked;

    void AddVillagerActors()
    {
        var (vw, _) = WorldView;
        float left = _cam.X - 40, right = _cam.X + vw + 40;
        foreach (var a in _villagerActors)
            if (a.Visible && a.Pos.X > left && a.Pos.X < right) _actors.Add(a);
    }

    VillagerActor? VillagerInReach()
    {
        var aim = TileCenter(_target);
        VillagerActor? best = null;
        float bestD = float.MaxValue;
        foreach (var a in PeopleHere)
        {
            if (!(a.Near(aim, 14) || a.Near(_player.Pos, 22))) continue;
            float d = Vector2.Distance(a.Pos, _player.Pos);
            // In a shop, whoever the farmer is facing: the keeper over the counter before the customer next to them.
            if (_s.World.IsShop) d = Vector2.Distance(a.Pos + new Vector2(0, a is ShopPerson { Keeper: true } ? 14 : -4), aim);
            if (d < bestD) { bestD = d; best = a; }
        }
        return best;
    }

    // ───────────────────────── Talking ─────────────────────────

    void TalkTo(VillagerActor a)
    {
        _talking = a;
        a.Hush();
        a.Chat(_player.Pos);
        _player.FaceTile(new Point((int)MathF.Floor(a.Pos.X / 16), (int)MathF.Floor(a.Pos.Y / 16)));
        _eventOrigin = a.Pos - new Vector2(0, 26);
        string line = SaysTo(a);
        _villagerPanel.Open(a.Data, a.Look, line, _s.Clock.Season);
        _mode = Mode.Villager;
        HandleEvents();
    }

    void UpdateVillagerTalk(float dt)
    {
        if (_talking is not { } a)
        {
            _mode = Mode.Playing;
            return;
        }
        a.Chat(_player.Pos); // they keep facing you while you talk
        var v = a.Data;
        var pick = _villagerPanel.Update(dt, In, n => Sfx(n), pitch => _g.Audio.PlayAt($"babble{_rng.Next(5)}", 0.3f, pitch),
            () => { var line = SaysTo(a); HandleEvents(); return line; });
        switch (pick)
        {
            case VillagerPanel.Choice.Close:
                _mode = Mode.Playing;
                _talking = null;
                break;
            case VillagerPanel.Choice.Buy:
            case VillagerPanel.Choice.Sell:
                _shop.OpenVillager(_s, v, a.Look, selling: pick == VillagerPanel.Choice.Sell);
                _shopFromVillager = true;
                _mode = Mode.Shop;
                break;
            case VillagerPanel.Choice.Land:
                StartLand();
                break;
        }
        HandleEvents();
    }

    /// <summary>Back from the shop to the villager, who has something to say about it.</summary>
    void ReturnToVillager(bool traded)
    {
        _shopFromVillager = false;
        if (_talking is not { } a)
        {
            _mode = Mode.Playing;
            return;
        }
        string[] thanks = traded
            ? new[] { "Pleasure doing business!", "Thank you kindly. Come again!", "Good trade. Mind how you go!" }
            : new[] { "Nothing caught your eye? Maybe next time.", "No worries, I'm here most days.", "Come back whenever you like." };
        _villagerPanel.Say(thanks[_rng.Next(thanks.Length)]);
        _mode = Mode.Villager;
    }

    /// <summary>
    /// For screenshots: the farmer in the home village with everyone at work. "home" stands on the road by the
    /// stand and the square, "homeback" up among the homes behind the shops, "homenight" after dark; "tobiah"
    /// talks to him, "cuttobiah" meets him, and "butcher" and "seedshop" trade in those shops.
    /// </summary>
    void DevHome(string menu, bool setHour)
    {
        var w = _s.Outdoors;
        if (setHour) _s.Clock.Minutes = menu == "homenight" ? 21 * 60 + 30 : 10 * 60;
        if (w.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.ShippingBin && b.W >= 3) is not { } stand) return;
        SyncVillagers();
        foreach (var a in _villagerActors.Where(a => a.Data.Folk != null)) a.SnapToWork(_s.Clock.Minutes);
        int road = w.Layout.RoadAt(stand.X - 10);
        switch (menu)
        {
            case "homeback": _player.PlaceAt(stand.X - 13, road - 6, 0); break;
            case "tobiah" or "cuttobiah": _player.PlaceAt(stand.X + 3, road, 1); break;
            default: _player.PlaceAt(stand.X - 2, road + 1, 0); break;
        }
        SnapCamera();
        VillagerActor? Who(string key) => _villagerActors.FirstOrDefault(a => a.Data.Folk == key);
        switch (menu)
        {
            case "tobiah" when Who("tobiah") is { } t:
                TalkTo(t);
                break;
            case "cuttobiah" when Who("tobiah") is { } t:
                Meet("v" + t.Data.Id, () => ShopkeeperScene(t), () => TalkTo(t));
                break;
            case "butcher":
                _s.Inventory.Add("venison", 3);
                _s.Inventory.Add("boar_meat", 2);
                DevShop("shopin:butcher:sell", false);
                break;
            case "seedshop":
                DevShop("shopin:seeds:buy", false);
                break;
        }
    }

    // ───────────────────────── Buying land ─────────────────────────

    void StartLand()
    {
        var pt = _player.Tile;
        _landSize = new Point(6, 5);
        _landAt = new Point(pt.X - _landSize.X / 2, pt.Y + 2);
        _landDrag = null;
        ClampLand();
        _mode = Mode.Land;
        Sfx("open", 0.5f);
        _hud.Notice("Arrows move the plot, Shift + arrows resize it, or drag with the mouse.", 4);
    }

    TileRect LandRect => new(_landAt.X, _landAt.Y, _landSize.X, _landSize.Y);

    Vector2 LandCenter => new((_landAt.X + _landSize.X / 2f) * 16, (_landAt.Y + _landSize.Y) * 16);

    void ClampLand()
    {
        var w = _s.Outdoors;
        _landSize.X = Math.Clamp(_landSize.X, 2, LandMax);
        _landSize.Y = Math.Clamp(_landSize.Y, 2, LandMax);
        _landAt.X = Math.Clamp(_landAt.X, w.MinX, w.Width - _landSize.X);
        _landAt.Y = Math.Clamp(_landAt.Y, w.Horizon + 1, w.Height - _landSize.Y);
    }

    /// <summary>A step from the arrow keys: once on press, then repeating faster the longer it's held.</summary>
    Point LandStep(float dt)
    {
        var p = Point.Zero;
        if (In.MenuLeft) p.X--;
        if (In.MenuRight) p.X++;
        if (In.MenuUp) p.Y--;
        if (In.MenuDown) p.Y++;
        bool l = In.Down(Keys.Left) || In.Down(Keys.A), r = In.Down(Keys.Right) || In.Down(Keys.D);
        bool u = In.Down(Keys.Up) || In.Down(Keys.W), d = In.Down(Keys.Down) || In.Down(Keys.S);
        if (l || r || u || d)
        {
            float before = _landHold;
            _landHold += dt;
            float rate = _landHold > 1.2f ? 30 : 12;
            if (_landHold > 0.3f && (int)(before * rate) != (int)(_landHold * rate) && p == Point.Zero)
                p = new Point((r ? 1 : 0) - (l ? 1 : 0), (d ? 1 : 0) - (u ? 1 : 0));
        }
        else _landHold = 0;
        return p;
    }

    void UpdateLand(float dt)
    {
        if (In.Cancel || In.RightPressed || In.BackpackPressed)
        {
            Sfx("menu");
            BackFromLand(null);
            return;
        }
        var step = LandStep(dt);
        if (step != Point.Zero)
        {
            if (In.Shift) _landSize += step;
            else _landAt += step;
            _landDrag = null;
        }
        // Drag a rectangle with the mouse.
        if (In.MouseInView)
        {
            var mt = MouseTile();
            if (In.LeftPressed) _landDrag = mt;
            if (_landDrag is { } a && In.LeftDown)
            {
                int x0 = Math.Min(a.X, mt.X), y0 = Math.Min(a.Y, mt.Y);
                _landAt = new Point(x0, y0);
                _landSize = new Point(Math.Min(LandMax, Math.Abs(mt.X - a.X) + 1), Math.Min(LandMax, Math.Abs(mt.Y - a.Y) + 1));
            }
        }
        // Home jumps next to the land you already own.
        if (In.Pressed(Keys.H) || In.Pressed(Keys.Home)) JumpLandHome();
        ClampLand();

        bool dragEnded = _landDrag != null && !In.LeftDown;
        if (dragEnded) _landDrag = null;
        if (In.UsePressed || In.Confirm || In.InteractPressed)
        {
            var r = LandRect;
            if (_s.BuyLand(r, _ev))
            {
                _shake = 0.15f;
                HandleEvents();
                BackFromLand($"Wonderful! I've written it in the records: {r.W} by {r.H} tiles, all yours. Don't forget to fence it in!");
                return;
            }
        }
        HandleEvents();
    }

    void JumpLandHome()
    {
        var owned = _s.Outdoors.Layout.Owned;
        if (owned.Count == 0) return;
        var near = owned.OrderBy(o => Math.Abs(o.X + o.W / 2 - _landAt.X)).First();
        // Try the east side first, then the west.
        var east = new TileRect(near.X + near.W, near.Y, _landSize.X, _landSize.Y);
        var west = new TileRect(near.X - _landSize.X, near.Y, _landSize.X, _landSize.Y);
        var pick = VillagerDb.LandProblem(_s.Outdoors, east) == null || VillagerDb.LandProblem(_s.Outdoors, west) != null ? east : west;
        _landAt = new Point(pick.X, pick.Y);
        Sfx("select");
    }

    void BackFromLand(string? said)
    {
        if (_talking == null)
        {
            _mode = Mode.Playing;
            return;
        }
        _villagerPanel.Say(said ?? "Changed your mind? The land isn't going anywhere.");
        _mode = Mode.Villager;
    }

    /// <summary>Outlines the land you own, so you can see where you may farm and build.</summary>
    void DrawOwnedLand(SpriteBatch sb, Vector2 cam, float t)
    {
        var w = _s.Outdoors;
        var layout = w.Layout;
        var (vw, vh) = WorldView;
        int x0 = Math.Max(w.MinX, (int)MathF.Floor(cam.X / 16) - 1), x1 = Math.Min(w.Width - 1, (int)MathF.Floor((cam.X + vw) / 16) + 1);
        int y0 = Math.Max(0, (int)(cam.Y / 16) - 1), y1 = Math.Min(w.Height - 1, (int)((cam.Y + vh) / 16) + 1);
        var c = Gfx.Gold * (0.55f + 0.15f * MathF.Sin(t * 3));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (!layout.Owns(x, y)) continue;
                int sx = x * 16 - (int)cam.X, sy = y * 16 - (int)cam.Y;
                // Dashed edges where the owned land ends.
                if (!layout.Owns(x, y - 1)) Dash(sb, sx, sy, true, c);
                if (!layout.Owns(x, y + 1)) Dash(sb, sx, sy + 15, true, c);
                if (!layout.Owns(x - 1, y)) Dash(sb, sx, sy, false, c);
                if (!layout.Owns(x + 1, y)) Dash(sb, sx + 15, sy, false, c);
            }
    }

    static void Dash(SpriteBatch sb, int x, int y, bool across, Color c)
    {
        for (int i = 0; i < 16; i += 4)
            sb.Fill(across ? new Rectangle(x + i, y, 2, 1) : new Rectangle(x, y + i, 1, 2), c);
    }

    void DrawLandPlot(SpriteBatch sb, Vector2 cam, float t)
    {
        DrawOwnedLand(sb, cam, t);
        var r = LandRect;
        bool ok = VillagerDb.LandProblem(_s.Outdoors, r) == null && _s.Gold >= _s.LandPrice(r);
        var tint = ok ? new Color(150, 255, 160) : new Color(255, 140, 120);
        var rect = new Rectangle(r.X * 16 - (int)cam.X, r.Y * 16 - (int)cam.Y, r.W * 16, r.H * 16);
        float pulse = 0.18f + 0.06f * MathF.Sin(t * 4);
        sb.Fill(rect, tint * pulse);
        // Grid lines, faint, and a bright border with corner posts.
        for (int x = 1; x < r.W; x++) sb.Fill(new Rectangle(rect.X + x * 16, rect.Y, 1, rect.Height), tint * 0.15f);
        for (int y = 1; y < r.H; y++) sb.Fill(new Rectangle(rect.X, rect.Y + y * 16, rect.Width, 1), tint * 0.15f);
        sb.Border(rect, tint * 0.9f);
        foreach (var (px, py) in new[] { (rect.X, rect.Y), (rect.Right - 3, rect.Y), (rect.X, rect.Bottom - 3), (rect.Right - 3, rect.Bottom - 3) })
            sb.Fill(new Rectangle(px, py, 3, 3), Hex(0x6B4A2E));
    }

    void DrawLandBanner(SpriteBatch sb)
    {
        var f = Gfx.Font;
        var r = LandRect;
        int per = VillagerDb.LandPricePerTile(_s.Outdoors, r), price = _s.LandPrice(r);
        string? why = VillagerDb.LandProblem(_s.Outdoors, r) ?? (_s.Gold < price ? $"You have {_s.Gold}g." : null);
        string title = "Choose a plot to buy";
        string size = $"{r.W} x {r.H} = {r.W * r.H} tiles  ·  {per}g a tile  ·  {price}g";
        string hint1 = "Arrows move  ·  Shift + arrows resize  ·  or drag";
        string hint2 = "H: next to your land  ·  C buys  ·  Esc goes back";
        int w = new[] { title, size, hint1, hint2 }.Max(f.Measure) + 20;
        var box = new Rectangle(HighmeadowGame.ViewW / 2 - w / 2, 6, w, why != null ? 60 : 50);
        sb.Panel(box);
        f.DrawCentered(sb, title, new Vector2(box.Center.X, box.Y + 6), Gfx.TextDark);
        f.DrawCentered(sb, size, new Vector2(box.Center.X, box.Y + 16), _s.Gold >= price ? Gfx.TextMid : Hex(0xC0392B));
        f.DrawCentered(sb, hint1, new Vector2(box.Center.X, box.Y + 26), Gfx.TextMid);
        f.DrawCentered(sb, hint2, new Vector2(box.Center.X, box.Y + 36), Gfx.TextMid);
        if (why != null) f.DrawCentered(sb, why, new Vector2(box.Center.X, box.Y + 47), Hex(0xC0392B));
    }
}
