using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot comes up level by level in a new world, where the shops have next to nothing: on every second level one of them
/// grows, and its board comes down. Then into the bakery for something that wasn't there before; to Tobiah with what the
/// city wants; and a look at the fine things.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotRanks()
    {
        SyncVillagers();
        _monsters.Clear();
        ClearHostile();
        var w = _s.Outdoors;
        var hanne = _s.Somebody("hanne")!;
        var tobiah = _s.Somebody("tobiah")!;
        var shop = w.BuildingById(hanne.HomeId)!;
        _s.Bump("met:v" + hanne.Id);   // (they know each other)
        var turns = ShopGrowth.Turns.Select(k => _s.Somebody(k)!).ToList();
        int Has(Villager v) => v.Folk == "bruno" ? _s.ShopStock().Count : VillagerDb.Stock(v, _s.Clock.Season, _s.Clock.TotalDays).Count;
        BotCheck(_s.ShopLevel == _s.Level && turns.All(v => ShopGrowth.Rank(v) == 1), $"at level {_s.Level} all {turns.Count} shops are at the first rank");
        BotCheck(turns.All(v => Has(v) <= 5), $"and there's little in them: {string.Join(", ", turns.Where(v => Has(v) > 0).Select(v => $"{v.Name} {Has(v)}"))}");
        BotCheck(ShopGrowth.SignOf(hanne) == "Bakery" && ShopGrowth.LevelFor(_s, hanne) > 2, $"{hanne.Name} begins with a {ShopGrowth.SignOf(hanne)}, and it grows at level {ShopGrowth.LevelFor(_s, hanne)}");

        // Up level by level: now and again a shop grows, never two at once, and on some levels none.
        int hers = ShopGrowth.LevelFor(_s, hanne) ?? 8;
        _s.Clock.Minutes = 10 * 60;
        StandAtFightSpot();
        _levelUp.Cut();
        _shopNews.Cut();
        int little = Has(hanne);
        var order = new List<string>();
        while (_s.Level < hers)
        {
            var before = turns.Select(ShopGrowth.Rank).ToList();
            var foot = TileAt(_player.Pos);
            _s.GainXp(Skills.XpToNext(_s.Level) - _s.Xp, foot.X, foot.Y, _ev);
            yield return 0.15f;
            var up = turns.Where((v, i) => ShopGrowth.Rank(v) != before[i]).ToList();
            if (up.Count != (ShopGrowth.GrowsAt(_s.Seed, _s.Level) ? 1 : 0)) BotCheck(false, $"at level {_s.Level} {up.Count} shops grew: {string.Join(", ", up.Select(v => v.Name))}");
            order.AddRange(up.Select(v => $"{v.Name} at {_s.Level}"));
            if (_s.Level == hers) break;
            // (As if the days had gone by: there are always a few from one to the next.)
            foreach (var v in _s.Everybody) v.Standing.GrewOn = Math.Min(v.Standing.GrewOn, _s.Clock.TotalDays - ShopGrowth.RestDays);
            if (_s.Level == 2)
            {
                // The first one is watched to the end: the slice of wood, and then the board.
                bool both = false, slice = false;
                string? first = null;
                for (float t = 0; t < 30 && (_shopNews.Busy || _levelUp.Busy); t += 0.1f)
                {
                    slice |= _levelUp.Shown;
                    both |= _levelUp.Shown && _shopNews.Shown != null;
                    if (first == null && _shopNews.Shown is { } n)
                    {
                        first = n;
                        yield return 0.9f;
                        BotPicture("ranks-first");
                    }
                    yield return 0.1f;
                }
                BotCheck(slice && !both && first == "Busy Seed Stand", $"the slice of wood for level 2, and after it a board: {first}");
            }
            _levelUp.Cut();
            _shopNews.Cut();
        }
        BotCheck(order.Count >= 2 && order.Count < hers, $"on {order.Count} of {hers} levels a shop grew: {string.Join(", ", order)}");
        BotCheck(ShopGrowth.LevelUp(_s, _s.Level + 12, out _).Count(ShopGrowth.TakesTurns) == 0 && _s.ShopLevel < _s.Level + 12, "and with a lot more levels on the same day nobody else grows: they wait for their day");
        _s.ShopLevel = _s.ShopGoal = _s.Level;
        BotCheck(ShopGrowth.Rank(hanne) == 2 && ShopGrowth.OpensAgain(hanne, _s.Clock.TotalDays) && Has(hanne) > little + 4, $"it has become a {ShopGrowth.SignOf(hanne)}, with {Has(hanne)} things instead of {little}");
        var told = new HashSet<string>();
        for (float t = 0; t < 30 && (_shopNews.Busy || t < 2); t += 0.1f)
        {
            if (_shopNews.Shown is { } name && told.Add(name))
            {
                yield return 0.8f;
                BotPicture("ranks-board" + told.Count);
            }
            yield return 0.1f;
        }
        BotCheck(told.Contains("Busy Bakery") && told.Count == 1 && !_shopNews.Busy, $"the board came down and told it: {string.Join(", ", told)}");

        // In at the bakery, on the day it opens again: something new, a tenth cheaper.
        _s.Clock.Minutes = 10 * 60;
        foreach (var a in _villagerActors.Where(a => a.Data.Village == hanne.Village && a.Stand == null)) a.GoInside();
        _player.PlaceAt(shop.DoorFront.X, shop.DoorFront.Y, 1);
        SnapCamera();
        _botMove = new Vector2(0, -1);
        for (float t = 0; t < 1 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing, 6)) yield return x;
        BotCheck(_s.World.IsShop && _s.World.ShopRank == 2, $"the shop is furnished for its rank ({_s.World.ShopRank})");
        if (_shopFolk.Keeper is { } keeper)
        {
            foreach (var x in BotAtCounter(keeper)) yield return x;
            yield return 1.2f;
            BotCheck(_box.Shown.Length > 0 && _proud.Count > 0, $"and she can talk of nothing else: \"{_box.Shown}\"");
        }
        var croissant = ItemDb.Get("croissant");
        BotCheck(VillagerDb.Stock(hanne, _s.Clock.Season, _s.Clock.TotalDays).Contains(croissant) && ShopGrowth.IsNew(hanne, "croissant", _s.Clock.TotalDays), "there are croissants, and they're new");
        _s.Gold += 2000;
        _shop.OpenVillager(_s, hanne, FaceOf(Portraits.Of(hanne, VillagerDb.LookOf(hanne))), selling: false);
        _mode = Mode.Shop;
        yield return 0.6f;
        BotPicture("ranks-shop");
        yield return 0.15f;
        int gold = _s.Gold;
        // (The newest is at the top.)
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        yield return 0.2f;
        int paid = gold - _s.Gold;
        BotCheck(_s.Inventory.Count("croissant") == 1 && paid > 0 && paid <= 216, $"bought one with a key, for {paid}g instead of 240");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.2f;
        if (_mode == Mode.Villager) EndTalk();
        yield return 0.2f;

        // A rank further: glass cases stand in it. (Nobody's inside while it's done.)
        ExitBuilding();
        foreach (var x in WaitForMode(Mode.Playing, 6)) yield return x;
        hanne.Standing.Rank = 4;
        _s.Enter(shop);
        var entry = WorldGen.RoomEntry(_s.World);
        _player.PlaceAt(entry.X, entry.Y, 1);
        SnapCamera();
        yield return 0.5f;
        var glass = FindPlaced(_s.World, ShopRooms.Showcase);
        BotCheck(_s.World.ShopRank == 4 && glass != null, "two ranks later there are glass cases in it");
        BotPicture("ranks-inside");
        yield return 0.15f;
        if (glass is { } gc)
        {
            _ev.Clear();
            BotCheck(_s.Interact(gc.X, gc.Y, _ev) == InteractResult.Handled && _ev.Any(e => e.Text?.Length > 0), $"the glass case: \"{_ev.LastOrDefault().Text}\"");
            _ev.Clear();
        }
        _s.GoOutside();
        _player.PlaceAt(shop.DoorFront.X, shop.DoorFront.Y, 0);
        SnapCamera();
        yield return 0.4f;
        BotPicture("ranks-front");
        yield return 0.15f;

        // What the city wants, once Tobiah has had his turn: he pays more for it, and Marigold has none.
        tobiah.Standing.Rank = 2;
        var wanted = ShopGrowth.Wanted(tobiah, _s.Clock.Season, _s.Clock.TotalDays);
        BotCheck(wanted.Count == 1, $"the city wants {string.Join(", ", wanted)}");
        if (wanted.Count > 0)
        {
            var def = ItemDb.Get(wanted[0]);
            int more = _s.OfferFor(tobiah, def);
            _s.Inventory.Add(def.Id, 2);
            gold = _s.Gold;
            _s.SellTo(tobiah, def.Id, 2, _ev);
            int got = _s.Gold - gold;
            HandleEvents();
            BotCheck(got == more * 2 && more > def.SellPrice * 1.2f, $"and Tobiah pays {more}g for what's usually {def.SellPrice}g");
        }

        // The music box and the telescope.
        StandAtFightSpot();
        yield return 0.2f;
        var at = _player.Tile;
        w.ObjectAt(at.X + 1, at.Y) = WorldObject.Placed(ShopGrowth.MusicBox);
        BotInteract(new Point(at.X + 1, at.Y));
        yield return 1.5f;
        BotCheck(_boxLeft > 0 && _view.Renderer.BoxDancing == new Point(at.X + 1, at.Y), "wound the music box, and the dancer turns");
        BotPicture("ranks-musicbox");
        yield return 0.15f;
        BotInteract(new Point(at.X + 1, at.Y));
        for (float t = 0; t < 11 && _boxLeft > 0; t += 0.1f) yield return 0.1f;
        BotCheck(_boxLeft <= 0 && _view.Renderer.BoxDancing == null, "it ran down, and she stands still");
        w.ObjectAt(at.X + 1, at.Y) = WorldObject.Placed(ShopGrowth.Telescope);
        _ev.Clear();
        _s.Interact(at.X + 1, at.Y, _ev);
        BotCheck(_ev.Any(e => e.Text?.Contains("tomorrow", StringComparison.OrdinalIgnoreCase) == true), $"the telescope: \"{_ev.LastOrDefault(e => e.Text != null).Text}\"");
        HandleEvents();
        yield return 0.5f;
        w.ObjectAt(at.X + 1, at.Y) = default;

        // The silver rod casts like any other, and better.
        if (NearestGround(Ground.Water, _player.Tile) is { } wt)
        {
            _s.Inventory.Add(ShopGrowth.SilverRod, 1);
            _s.Inventory.Add("bread", 1);
            BotSelect(ShopGrowth.SilverRod);
            _player.PlaceAt(wt.X, wt.Y - 1, 0);
            _target = wt;
            _useCooldown = 0;
            StartFishing(_s.SelectedItem!);
            HandleEvents();
            yield return 0.5f;
            BotCheck(_fishing.Active && _fishing.Fine, "cast with the silver rod");
            StopFishing();
        }

        // Her page tells how far she has come.
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        if (_mode == Mode.Pause) foreach (var x in BotPress(Keys.Escape)) yield return x;
        OpenBackpack(Backpack.Tab.People, new HashSet<Station>());
        _backpack.DevPerson(_s, "hanne");
        yield return 1.2f;
        BotPicture("ranks-page");
        yield return 0.15f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.3f;
        _g.Input.Script = null;
    }
}
