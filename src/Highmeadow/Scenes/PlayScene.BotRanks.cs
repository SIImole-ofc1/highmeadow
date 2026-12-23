using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot helps a baker get on: a night's sleep, the paper in the morning, the board that comes down, and then into the
/// shop for something she never had before; to Tobiah with what the city wants; and a look at the fine things.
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
        BotCheck(ShopGrowth.Rank(hanne) == 1 && ShopGrowth.SignOf(hanne) == "Bakery", $"{hanne.Name} begins with a {ShopGrowth.SignOf(hanne)}");

        // Trade enough for the next rank, and sleep on it.
        ShopGrowth.Add(hanne, 130, _ev);
        ShopGrowth.Add(tobiah, 130, _ev);
        HandleEvents();
        BotCheck(ShopGrowth.Growing(hanne) && ShopGrowth.Rank(hanne) == 1, "she has earned the next rank, and it waits for the night");
        StartSleep(passedOut: false);
        foreach (var x in WaitForMode(Mode.Summary, 30)) yield return x;
        yield return 1.2f;
        BotPicture("ranks-morning");
        yield return 0.15f;
        BotCheck(ShopGrowth.Rank(hanne) == 2 && ShopGrowth.OpensAgain(hanne, _s.Clock.TotalDays), $"overnight it has become a {ShopGrowth.SignOf(hanne)}");
        StartMorning();
        foreach (var x in WaitForMode(Mode.Playing, 10)) yield return x;
        if (_s.World.IsInterior)
        {
            ExitBuilding();
            foreach (var x in WaitForMode(Mode.Playing, 10)) yield return x;
        }
        // The boards: hers and Tobiah's, one after the other.
        var told = new HashSet<string>();
        for (float t = 0; t < 25 && (_shopNews.Busy || t < 2); t += 0.1f)
        {
            if (_shopNews.Shown is { } name && told.Add(name))
            {
                yield return 0.8f;
                BotPicture("ranks-board" + told.Count);
            }
            yield return 0.1f;
        }
        BotCheck(told.Contains("Busy Bakery") && told.Count == 2 && !_shopNews.Busy, $"the boards came down and told it: {string.Join(", ", told)}");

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
        int gold = _s.Gold, points = hanne.Standing.Points;
        // (The newest is at the top.)
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        yield return 0.2f;
        int paid = gold - _s.Gold;
        BotCheck(_s.Inventory.Count("croissant") == 1 && paid > 0 && paid <= 216, $"bought one with a key, for {paid}g instead of 240");
        BotCheck(hanne.Standing.Points > points, "and that counts for her trade");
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

        // What the city wants: Tobiah pays more for it, and Marigold has none.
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
