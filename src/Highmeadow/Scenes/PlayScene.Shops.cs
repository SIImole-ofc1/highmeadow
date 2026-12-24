using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The village shops from the inside: open from eight till five, with the keeper behind the counter,
/// customers coming and going, chairs to sit on and a cat to pet.
/// </summary>
public sealed partial class PlayScene
{
    float _shutNoticeT;   // till it can be said again that a shop is shut

    /// <summary>Whether a door lets the farmer in just now: a shop's is locked outside its hours, and says so.</summary>
    bool DoorOpens(Building b)
    {
        if (HomeBehind(b) is { } her) return LetIn(her);
        if (_s.ShopKeeperOf(b) is not { } keeper || VillagerDb.ShopOpen(_s.Clock.Minutes)) return true;
        if (_shutNoticeT <= 0)
        {
            _shutNoticeT = 4;
            _hud.Notice($"The {ShopSign(keeper)} is closed. It opens at 8 am.", 3);
            Sfx("gate", 0.35f);
        }
        return false;
    }

    // ───────────────────────── Inside ─────────────────────────

    readonly ShopFolk _shopFolk = new();
    bool _shopClosing;

    /// <summary>Keeps the people of the shop the farmer is in going about their business, however the farmer got in or out.</summary>
    void UpdateShop(float dt)
    {
        _shutNoticeT -= dt;
        var w = _s.World;
        if (!w.IsShop || _s.Inside is not { } shop || _s.ShopKeeperOf(shop) is not { } keeper)
        {
            if (_shopFolk.Room != null) _shopFolk.Close();
            return;
        }
        _shopFolk.LeaveRoomFor(_farmers.Values.Where(f => f.Ready && Here(f)).Select(f => new Vector2(f.State.X, f.State.Y)).Append(_player.Pos));
        if (_shopFolk.Room != w)
        {
            SyncVillagers();
            _shopFolk.Open(w, shop, keeper, _villagerActors, _s.Clock.Minutes, _s.Clock.TotalDays, _s.Weather);
            _shopClosing = false;
            _view.Renderer.CatPetted = 99;
            Sfx("shopbell", 0.4f);
            _s.Bump(Achievements.ShopVisit + keeper.Role);
        }
        _shopFolk.Update(dt, _player.Pos, _player.Sitting, _s.Clock.Minutes, _s.Weather);
        foreach (var (sound, at, volume, who) in _shopFolk.Heard)
        {
            if (sound == "voice") { if (who != null) Voice(who.Data, volume, at); }
            else SfxAt(sound, at, volume, sound is "anvil" or "cleaver" ? 0.05f : 0.03f);
            if (sound == "anvil") Parts.Burst(at, new Color(255, 200, 110), 6, 34, 40, 1);
        }
        _shopFolk.Heard.Clear();

        _view.Renderer.CleaverOut = _shopFolk.Keeper is { Wields: true };

        // The cat.
        _view.Renderer.CatPetted += dt;
        _view.Renderer.CatWatched = CatTile(w) is { } cat && Vector2.Distance(TileCenter(cat), _player.Pos) < 34;

        // Five o'clock: the keeper sees the farmer to the door.
        if (!VillagerDb.ShopOpen(_s.Clock.Minutes) && !_shopClosing && _mode == Mode.Playing)
        {
            _shopClosing = true;
            if (_player.Sitting) _player.StandUp();
            _hud.Notice($"The {keeper.ShopName.ToLowerInvariant()} is closing for the day. {keeper.Name} sees you to the door.", 4);
            ExitBuilding();
        }
    }

    /// <summary>What a villager says when spoken to: in a shop, a customer may well have something to say about it.</summary>
    string SaysTo(VillagerActor a)
    {
        int before = _ev.Count;
        string line = _s.TalkTo(a.Data, _ev);
        bool gift = _ev.Skip(before).Any(e => e.Kind == Fx.Pickup);
        return _s.World.IsShop && a is ShopPerson { Keeper: false } && !gift && _rng.NextDouble() < 0.6
            ? ShopRooms.CustomerLine(_s.World.ShopRole, _rng)
            : line;
    }

    /// <summary>Sits down on a chair at one of the shop's tables.</summary>
    void SitInShop(Point t)
    {
        _player.SitOn(TileCenter(t), SeatFront(t), _s.World.ObjectAt(t.X, t.Y).Item == ShopRooms.ChairRight ? 3 : 2);
        Sfx("place", 0.3f, 0.1f);
        _s.Bump(Achievements.Sat);
        if (_s.World.IsShop) _shopFolk.FarmerSat(_player.Pos);
    }

    static Point? CatTile(World room)
    {
        for (int y = ShopRooms.FloorTop; y < room.Height; y++)
            for (int x = 0; x < room.Width; x++)
                if (room.ObjectAt(x, y).Item == ShopRooms.Cat) return new Point(x, y);
        return null;
    }

    static readonly string[] CatNames =
        { "Biscuit", "Soot", "Button", "Pudding", "Clover", "Marmalade", "Pepper", "Nutmeg", "Crumpet", "Duchess", "Pickle", "Tuppence" };

    /// <summary>The shop cat gets a stroke.</summary>
    void PetShopCat(Point t)
    {
        string name = CatNames[(_s.World.BuildingId & 0xFFFF) % CatNames.Length];
        _player.FaceTile(t);
        _player.Crouch(0.7f);
        _view.Renderer.CatPetted = 0;
        Parts.Hearts(TileCenter(t) - new Vector2(0, 8), 3);
        Sfx(_rng.NextDouble() < 0.35 ? "meow" : "purr", 0.45f, 0.06f);
        string[] says = { $"{name} purrs.", $"{name} rolls over in the basket.", $"{name} pushes against your hand.", $"{name} yawns, and lets you carry on.", $"{name} says hello." };
        _hud.Notice(says[_rng.Next(says.Length)], 2.2f);
        _s.Bump(Achievements.CatsPetted);
    }

    // ───────────────────────── Signs and paint ─────────────────────────

    /// <summary>What it says over a shop's door: its village and its trade.</summary>
    static string ShopSign(Villager keeper) => ShopGrowth.Rank(keeper) == 1 ? $"{keeper.Village} {keeper.ShopName}" : $"{keeper.Village}'s {ShopGrowth.SignOf(keeper)}";

    /// <summary>The shops whose doors are close have their rooms painted ahead of time.</summary>
    void PrepaintShops()
    {
        if (_s.World.IsInterior) return;
        foreach (var a in _villagerActors)
            if (a.Data.KeepsShop && Vector2.Distance(TileCenter(new Point(a.Home.DoorFront.X, a.Home.DoorFront.Y)), _player.Pos) < 200)
                Art.Prepaint.ShopRoom(a.Data.Role, ShopRooms.Mirrored(a.Home.Id), WorldRenderer.ShopLook(a.Home.Id), ShopGrowth.Rank(a.Data));
        // (And a home, when she'd let the farmer in.)
        foreach (var a in _villagerActors)
            if (HomeRooms.Has(a.Data) && Courting.Receives(_s, a.Data) && Vector2.Distance(TileCenter(new Point(a.Home.DoorFront.X, a.Home.DoorFront.Y)), _player.Pos) < 200)
                Art.Prepaint.HomeRoom(HomeRooms.Index(a.Data.Folk));
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>
    /// "shopin:baker" puts the farmer inside the nearest shop of that kind at its door ("shopin:baker2" the
    /// next nearest, and so on), in the middle of the day unless an hour was asked for. One more word puts
    /// them somewhere in it: "shopin:baker:counter", "behind" (the counter), "talk", "meet" (for the first
    /// time), "buy", "sell", "sit" or "cat"; "work" has the keeper at their job.
    /// </summary>
    void DevShop(string menu, bool setHour)
    {
        var words = menu.Split(':');
        string which = words[1];
        int nth = which.Length > 0 && char.IsDigit(which[^1]) ? which[^1] - '1' : 0;
        which = which.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9');
        if (setHour) _s.Clock.Minutes = 11 * 60;
        if (!Enum.TryParse<VillagerRole>(which, true, out var role)) return;
        var shops = _s.Villagers.Where(v => v.Role == role && v.KeepsShop).Select(v => _s.Outdoors.BuildingById(v.HomeId))
            .OfType<Building>().OrderBy(b => Math.Abs(b.X * 16 - _player.Pos.X)).ToList();
        if (shops.Count == 0) return;
        var b = shops[Math.Clamp(nth, 0, shops.Count - 1)];
        _s.Enter(b);
        var e = WorldGen.RoomEntry(_s.World);
        _player.PlaceAt(e.X, e.Y, 1);
        UpdateShop(0);
        if (words.Length > 2 && _shopFolk.Keeper is { } keeper) DevInShop(words[2], keeper);
        SnapCamera();
    }

    void DevInShop(string what, ShopPerson keeper)
    {
        var w = _s.World;
        switch (what)
        {
            case "counter" or "talk" or "meet" or "buy" or "sell":
                _player.PlaceAt(ShopRooms.CounterX + ShopRooms.CounterW / 2, ShopRooms.CounterRow + 1, 1);
                _target = new Point(_player.Tile.X, ShopRooms.CounterRow);
                if (what is "counter") break;
                if (what != "meet") _s.Bump("met:v" + keeper.Data.Id);
                TalkTo(keeper);
                if (what is "buy" or "sell") _with?.Shop?.Invoke(what == "sell");
                break;
            case "behind":
                _player.PlaceAt(ShopRooms.CounterX + 1, ShopRooms.KeeperRow, 3);
                break;
            case "work":
                _shopFolk.DevWork();
                break;
            case "sit":
                foreach (var s in ShopRooms.PlanFor(w).Spots.Where(s => s.Kind == ShopSpotKind.Sit && !_shopFolk.SeatTaken(new Point(s.X, s.Y)))
                             .OrderByDescending(s => _shopFolk.SeatTaken(new Point(s.X + (s.Dir == 3 ? 2 : -2), s.Y))).Take(1))
                {
                    _player.PlaceAt(s.X, s.Y, s.Dir);
                    SitInShop(new Point(s.X, s.Y));
                }
                break;
            case "cat" when CatTile(w) is { } cat:
                foreach (var d in new[] { new Point(-1, 0), new Point(1, 0), new Point(0, -1) })
                {
                    if (!w.CanStand(cat.X + d.X, cat.Y + d.Y, 0)) continue;
                    _player.PlaceAt(cat.X + d.X, cat.Y + d.Y, 3);
                    PetShopCat(cat);
                    break;
                }
                break;
        }
    }
}
