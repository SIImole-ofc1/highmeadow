using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot goes to the shops: in at the bakery's own door, to the counter, to a table, to the cat and
/// out again at closing time; then a look at a few minutes in every kind of shop, with people coming and going.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotShops()
    {
        SyncVillagers();
        var w = _s.Outdoors;
        int clock = _s.Clock.Minutes;
        var cabin = w.Layout.CabinDoorFront;
        var bakery = w.Buildings.Where(b => _s.ShopKeeperOf(b)?.Role == VillagerRole.Baker).MinBy(b => Math.Abs(b.X - cabin.X));
        BotCheck(bakery != null, "there's a bakery in the home village");
        if (bakery == null) yield break;
        var baker = _s.ShopKeeperOf(bakery)!;

        // Too early: the door stays shut. (Everyone else is kept off the doorstep.)
        void StandAtDoor()
        {
            foreach (var a in _villagerActors.Where(a => a.Data.Village == baker.Village && a.Stand == null)) a.GoInside();
            _player.PlaceAt(bakery.DoorFront.X, bakery.DoorFront.Y, 1);
            SnapCamera();
        }
        _s.Clock.Minutes = 6 * 60 + 30;
        StandAtDoor();
        _botMove = new Vector2(0, -1);
        yield return 0.6f;
        _botMove = null;
        BotCheck(!_s.World.IsInterior && _mode == Mode.Playing && _shutNoticeT > 0, $"the {baker.Village} bakery is shut at half past six, and says so");

        // Open: walking into the door goes in, and the keeper has something to say.
        _s.Clock.Minutes = 10 * 60;
        StandAtDoor();
        _botMove = new Vector2(0, -1);
        for (float t = 0; t < 1 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
        _botMove = null;
        foreach (var x in WaitForMode(Mode.Playing, 6)) yield return x;
        BotCheck(_s.World.IsShop && _s.Inside == bakery, $"walked in at the bakery's door ({_mode})");
        if (!_s.World.IsShop) yield break;
        var keeper = _shopFolk.Keeper;
        BotCheck(keeper?.Data == baker, $"{baker.Name} is behind the counter");
        for (float t = 0; t < 2 && keeper is { Saying: false }; t += 0.1f) yield return 0.1f;
        BotCheck(keeper is { Saying: true }, "and calls out as the farmer comes in");
        BotCheck(!_villagerActors.Any(a => a.Data == baker && a.Visible), "and isn't out in the street as well");

        // Across the counter: who they are, the first time, then a chat and a loaf.
        foreach (var x in BotAtCounter(keeper!)) yield return x;
        BotCheck(_mode == Mode.Villager && _talking == keeper, $"talking with {baker.Name} over the counter ({_mode})");
        int gold = _s.Gold, had = _s.Inventory.Count("bread");
        _s.Gold += 500;
        _s.Buy("bread", 1, _ev, unitPrice: 30);
        HandleEvents();
        BotCheck(_s.Inventory.Count("bread") == had + 1, "bought a loaf");
        _s.Gold = gold;
        EndTalk();
        yield return 0.2f;

        // A chair at a table.
        var seat = ShopRooms.PlanFor(_s.World).Spots.Where(s => s.Kind == ShopSpotKind.Sit && !_shopFolk.SeatTaken(new Point(s.X, s.Y))).Select(s => (ShopSpot?)s).FirstOrDefault();
        if (seat is { } st)
        {
            _player.PlaceAt(st.X, st.Y - 1, 0);
            SitOn(new Point(st.X, st.Y));
            yield return 0.5f;
            BotCheck(_player.Sitting && _player.Dir == st.Dir, "sat down at a table");
            BotCheck(_shopFolk.Customers.All(c => c.Spot is not { Kind: ShopSpotKind.Sit } o || o.X != st.X || o.Y != st.Y), "with nobody on the same chair");
            _botMove = new Vector2(0, -1);
            yield return 0.3f;
            _botMove = null;
            BotCheck(!_player.Sitting, "got up again");
        }
        else BotCheck(false, "found a free chair");

        // The cat.
        if (CatTile(_s.World) is { } cat)
        {
            int petted = _s.Counter(Achievements.CatsPetted);
            var side = new[] { new Point(-1, 0), new Point(1, 0), new Point(0, -1) }.First(d => _s.World.CanStand(cat.X + d.X, cat.Y + d.Y, 0));
            _player.PlaceAt(cat.X + side.X, cat.Y + side.Y, side.X < 0 ? 3 : side.X > 0 ? 2 : 0);
            // (Whoever is standing right there is spoken to first.)
            foreach (var c in _shopFolk.Customers.Where(c => Vector2.Distance(c.Pos, _player.Pos) < 40).ToList()) c.Pos = new Vector2(60, 120);
            BotInteract(cat);
            yield return 0.3f;
            BotCheck(_s.Counter(Achievements.CatsPetted) == petted + 1 && _view.Renderer.CatPetted < 1, "petted the bakery's cat");
        }

        // Nothing goes on the floor: it waits outside.
        DropStack("wood", 2);
        BotCheck(_s.World.Drops.Count == 0 && w.Drops.Any(d => d.Id == "wood" && (int)(d.X / 16) == bakery.DoorFront.X), "what's dropped in a shop waits outside its door");
        w.Drops.RemoveAll(d => d.Id == "wood" && (int)(d.X / 16) == bakery.DoorFront.X);

        // Five o'clock.
        _s.Clock.Minutes = VillagerDb.ShopCloses;
        for (float t = 0; t < 4 && _s.World.IsShop; t += 0.1f) yield return 0.1f;
        foreach (var x in WaitForMode(Mode.Playing, 4)) yield return x;
        BotCheck(!_s.World.IsInterior && Vector2.Distance(_player.Pos, TileCenter(new Point(bakery.DoorFront.X, bakery.DoorFront.Y))) < 24,
            "at five the baker saw the farmer to the door");

        // A few minutes in one of each kind of shop, all at once: people come in, look round, buy, sit and leave.
        _s.Clock.Minutes = 11 * 60;
        foreach (var role in ShopRooms.Roles)
        {
            var shop = w.Buildings.Where(b => _s.ShopKeeperOf(b)?.Role == role).MinBy(b => Math.Abs(b.X - cabin.X));
            if (shop == null) continue;
            _s.Enter(shop);
            var e = WorldGen.RoomEntry(_s.World);
            _player.PlaceAt(e.X + 1, e.Y, 1);
            SnapCamera();
            yield return 0.15f;
            string name = _s.ShopKeeperOf(shop)!.ShopName.ToLowerInvariant();
            BotFewMinutes(name);
            yield return 0.1f;
            _s.GoOutside();
            _player.PlaceAt(shop.DoorFront.X, shop.DoorFront.Y, 0);
            SnapCamera();
            yield return 0.1f;
            BotCheck(_shopFolk.Room == null && _shopFolk.All.Count == 0, $"the {name} is left to itself");
        }
        BotCheck(ShopRooms.Roles.All(r => _s.Counter(Achievements.ShopVisit + r) > 0 || !_s.Villagers.Any(v => v.Role == r)), "every kind of shop gone into is counted");
        BotFewMinutesOutside(baker.Village);
        _s.Clock.Minutes = clock;
        _player.PlaceAt(cabin.X, cabin.Y, 0);
        SnapCamera();
        yield return 0.3f;
    }

    /// <summary>Five minutes in the village street, without waiting for them: neighbours and people passing through go in and out of the shops.</summary>
    void BotFewMinutesOutside(string village)
    {
        SyncPassing();
        var shops = _villagerActors.Where(a => a.Data.Village == village && a.Data.KeepsShop).Select(a => a.Home.Id).ToHashSet();
        var here = _villagerActors.Where(a => a.Shops.Any(s => shops.Contains(s.Id)) && !a.Data.KeepsShop && a.Stand == null).ToList();
        int doors = 0, longest = 0;
        var still = new Dictionary<VillagerActor, int>();
        for (int i = 0; i < 300 * 30; i++)
            foreach (var a in here)
            {
                var at = a.Pos;
                a.Farmer = null;
                a.Update(1 / 30f, _s.Outdoors, 11 * 60, Weather.Sunny);
                if (a.UsedDoor is { } d && shops.Contains(d.Id)) doors++;
                a.UsedDoor = null;
                still[a] = a.Visible && a.Moving && Vector2.Distance(at, a.Pos) < 0.01f ? still.GetValueOrDefault(a) + 1 : 0;
                longest = Math.Max(longest, still[a]);
            }
        BotCheck(here.Any(a => a.Data.Passing) && doors >= 6, $"five minutes in the street of {village}: {here.Count(a => a.Data.Passing)} passing through, {here.Count(a => !a.Data.Passing)} neighbours, shop doors used {doors} times");
        BotCheck(longest < 60, $"nobody walks against a wall for long ({longest / 30f:0.0} s at most)");
    }

    /// <summary>Hears out whoever is talking, to the point where there are things to choose from.</summary>
    IEnumerable<float> BotHearOut()
    {
        for (int i = 0; i < 60 && Conversing && (!_box.Finished || _mode == Mode.Cutscene); i++)
        {
            _box.Next();
            yield return 0.05f;
        }
    }

    /// <summary>Up to the counter and a word with the keeper, past their introduction the first time.</summary>
    IEnumerable<float> BotAtCounter(ShopPerson keeper)
    {
        bool met = false;
        for (int i = 0; i < 20 && _mode != Mode.Villager; i++)
        {
            if (_mode == Mode.Cutscene)
            {
                if (!met) BotCheck(_with?.Who.Name == keeper.Data.Name, $"{keeper.Data.Name} said who they are ({_with?.Who.Name})");
                met = true;
                foreach (var x in BotHearOut()) yield return x;
                continue;
            }
            // Wherever along the counter the keeper is, and wait for them to turn up there.
            if (_player.Pos.Y > (ShopRooms.CounterRow + 2) * World.Tile || i % 5 == 0)
                _player.PlaceAt(Math.Clamp((int)(keeper.Pos.X / World.Tile), ShopRooms.CounterX, ShopRooms.CounterX + ShopRooms.CounterW - 1), ShopRooms.CounterRow + 1, 1);
            yield return 0.6f;
            _target = new Point(_player.Tile.X, ShopRooms.CounterRow);
            if (VillagerInReach() == keeper) Interact();
            yield return 0.2f;
        }
    }

    /// <summary>Four minutes in the shop the farmer is in, without waiting for them: nobody may get stuck, walk through anything or share a chair.</summary>
    void BotFewMinutes(string name)
    {
        var room = _s.World;
        var bell = 0;
        int paid = 0, sat = 0, most = 0;
        string? wrong = null;
        var been = new Dictionary<ShopPerson, (Vector2 At, float Still)>();
        const float Step = 1 / 30f;
        for (float t = 0; t < 240; t += Step)
        {
            _shopFolk.Update(Step, _player.Pos, false, _s.Clock.Minutes, Weather.Sunny);
            foreach (var (sound, _, _, _) in _shopFolk.Heard)
            {
                if (sound == "shopbell") bell++;
                if (sound == "coin") paid++;
            }
            _shopFolk.Heard.Clear();
            most = Math.Max(most, _shopFolk.Customers.Count);
            sat = Math.Max(sat, _shopFolk.Customers.Count(c => c.Seated));
            foreach (var p in _shopFolk.All)
            {
                var at = p.Pos;
                int tx = (int)(at.X / 16), ty = Math.Min((int)(at.Y / 16), room.Height - 1);
                if (!p.Seated && !room.CanStand(tx, ty, 0) && !(p.Way.Count > 0)) wrong ??= $"{p.Data.Name} stands in the furniture at {tx},{ty}";
                if (p.Keeper != ty < ShopRooms.CounterRow) wrong ??= $"{p.Data.Name} is on the wrong side of the counter";
                var last = been.GetValueOrDefault(p, (at, 0));
                float still = p.Moving && Vector2.Distance(last.At, at) < 0.01f ? last.Still + Step : 0;
                if (still > 1) wrong ??= $"{p.Data.Name} walks on the spot at {tx},{ty}";
                been[p] = (at, still);
            }
            var chairs = _shopFolk.Customers.Where(c => c.Seated).Select(c => c.Spot).ToList();
            if (chairs.Distinct().Count() != chairs.Count) wrong ??= "two people share a chair";
        }
        BotCheck(wrong == null, $"four minutes in the {name}: {(wrong ?? $"the bell rang {bell} times, {paid} bought something, up to {most} customers, {sat} sitting")}");
        BotCheck(bell > 0 && paid > 0, "people came and went and bought things");
    }
}
