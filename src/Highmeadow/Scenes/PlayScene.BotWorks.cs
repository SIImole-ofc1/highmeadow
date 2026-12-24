using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot sells more of one thing than anybody can use in a day; pays for the village's works with the keys, page and
/// all, and has a look at what stands there; watches the fireworks; and reads the names of a castle and a crypt, before the door and behind it.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotWorks()
    {
        SyncVillagers();
        _monsters.Clear();
        ClearHostile();
        foreach (var x in WaitForMode(Mode.Playing)) yield return x;

        // Balloons in the background: they're there by day, shine by night, and go when it rains.
        var air = _view.Backdrop.Balloons;
        var sky = _s.Weather;
        _s.Weather = Weather.Sunny;
        _s.Clock.Minutes = 13 * 60;
        air.Show(BaseCam);
        yield return 0.3f;
        int flying = air.Count;
        _s.Clock.Minutes = 21 * 60;
        yield return 2.5f;
        BotCheck(flying >= 5 && air.Count >= 5 && air.Brightest > 0.55f, $"balloons go by in the background, and shine by night ({flying}, {air.Brightest:0.00})");
        _s.Weather = Weather.Rain;
        yield return 3.5f;
        BotCheck(air.Count == 0, $"they don't fly in the rain ({air.Count})");
        _s.Weather = sky;
        ClearHostile();
        var w = _s.Outdoors;
        _s.Clock.Minutes = 11 * 60;
        var tobiah = _s.Somebody("tobiah")!;

        // A hundred and twenty of something nobody asked for.
        var def = CropDb.All.Select(c => ItemDb.Get(c.Id)).First(d => d.SellPrice is > 25 and < 60 && !_s.IsWanted(tobiah, d) && _s.OfferFor(tobiah, d) > 0);
        _s.Inventory.Add(def.Id, 120);
        int full = _s.OfferFor(tobiah, def);
        for (int i = 0; i < 12; i++) _s.SellTo(tobiah, def.Id, 5, _ev);
        HandleEvents();
        int now = _s.OfferFor(tobiah, def);
        BotCheck(now < full && now >= (int)(full * GameState.PaysAtLeast), $"after sixty {def.Name.ToLowerInvariant()} Tobiah pays {now}g instead of {full}g");
        _shop.OpenVillager(_s, tobiah, FaceOf(Portraits.Of(tobiah, VillagerDb.LookOf(tobiah))), selling: true);
        _mode = Mode.Shop;
        yield return 0.6f;
        BotPicture("works-sell");
        yield return 0.15f;
        int gold = _s.Gold, had = _s.Inventory.Count(def.Id);
        for (int i = 0; i < 12 && _s.Inventory.Count(def.Id) == had; i++)
        {
            foreach (var x in BotPress(Keys.Enter)) yield return x;
            yield return 0.1f;
            if (_s.Inventory.Count(def.Id) == had) { foreach (var x in BotPress(Keys.S)) yield return x; gold = _s.Gold; }
        }
        BotCheck(_s.Inventory.Count(def.Id) == had - 1 && _s.Gold - gold == now, $"and one more with a key brings {_s.Gold - gold}g");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.2f;
        if (_mode == Mode.Villager) EndTalk();
        yield return 0.2f;

        // Aldous's list.
        BotCheck(VillageWorks.Open(_s), "there's a square to do something for");
        var q = VillageWorks.Square(w)!.Value;
        _player.PlaceAt(q.X + 3, q.Y + q.H + 1, 1);
        SnapCamera();
        int lamps = w.Objects.Count(o => o.Type == ObjType.Lantern);
        _s.Gold = 7_500;
        if (_villagerActors.FirstOrDefault(a => a.Data.Folk == "aldous") is { } aldous)
        {
            TalkTo(aldous);
            foreach (var x in BotHearOut()) yield return x;
            bool asked = false;
            foreach (var x in BotSay(TalkChoice.Works)) { asked = true; yield return x; }
            yield return 0.2f;
            BotCheck(_mode == Mode.Works, $"Aldous was asked what the village needs ({(asked ? "" : "no such answer, ")}{_mode})");
        }
        if (_mode != Mode.Works) OpenWorks();
        int Place(string id) => VillageWorks.All.ToList().FindIndex(x => x.Id == id);
        _worksMenu.Pin(Place(VillageWorks.Lamps));
        yield return 0.4f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.2f;
        BotCheck(_s.Gold == 6_500 && VillageWorks.Given(_s, VillageWorks.Lamps) == 1_000, $"a thousand for the lamps ({VillageWorks.Given(_s, VillageWorks.Lamps)}g given, {_s.Gold}g left)");
        yield return 1f;
        BotPicture("works-page");
        yield return 0.15f;
        for (int i = 0; i < 2; i++) foreach (var x in BotPress(Keys.D)) yield return x;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.3f;
        int more = w.Objects.Count(o => o.Type == ObjType.Lantern) - lamps;
        BotCheck(_s.Gold is >= 1_500 and < 6_500 && VillageWorks.Done(_s, VillageWorks.Lamps) && more >= 3 && _mode == Mode.Playing, $"and the rest of it: {more} new lamps down the road");
        // The others, one after another: what they need out of the backpack, then the gold.
        foreach (var work in VillageWorks.All)
        {
            if (work.Id == VillageWorks.Lamps) continue;
            bool houses = work.Id == VillageWorks.Houses;
            var needs = VillageWorks.NeedsOf(_s, work.Id);
            _s.Gold = Math.Max(_s.Gold, VillageWorks.CostOf(_s, work.Id));
            foreach (var (item, count) in needs) _s.Inventory.Add(item, count - _s.Inventory.Count(item) + 3);
            OpenWorks();
            _worksMenu.Pin(Place(work.Id), gold: false);
            yield return 0.1f;
            if (needs.Length > 0)
            {
                foreach (var x in BotPress(Keys.E)) yield return x;
                yield return 0.2f;
                BotCheck(needs.All(n => VillageWorks.Lacks(_s, work.Id, n.Item) == 0 && _s.Inventory.Count(n.Item) == 3), $"{work.Name}: {string.Join(" and ", needs.Select(n => $"{n.Count} {n.Item}"))} handed over");
                if (houses) { yield return 0.6f; BotPicture("works-houses"); yield return 0.1f; }
            }
            for (int i = 0; i < 2; i++) foreach (var x in BotPress(Keys.D)) yield return x;
            foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.2f;
            BotCheck(houses ? HouseGrowth.AtWork(_s) != null : VillageWorks.Done(_s, work.Id), $"{work.Name} paid for");
            if (_mode == Mode.Works) _mode = Mode.Playing;
        }
        // The builders: scaffolding for two days, then a second floor.
        if (HouseGrowth.AtWork(_s) is { } site)
        {
            var was = (_player.Tile.X, _player.Tile.Y);
            _player.PlaceAt(site.DoorFront.X, site.DoorFront.Y + 2, 1);
            SnapCamera();
            yield return 0.6f;
            BotPicture("works-builders");
            yield return 0.1f;
            _ev.Clear();
            _s.Interact(site.Door.X, site.Door.Y, _ev);
            BotCheck(_ev.Any(e => e.Text?.Contains("Mind the ladder") == true), "at the door they say how long it takes");
            _ev.Clear();
            var c = _s.Clock;
            c.SetTo(c.Year, c.Season, c.Day + HouseGrowth.BuildDays, c.Minutes, 0);
            HouseGrowth.Night(_s);
            BotCheck(site.Grown == 1 && site.ReadyOn == 0, $"two days later {HouseGrowth.Whose(_s, site)} has a second floor");
            yield return 0.8f;
            BotPicture("works-second-floor");
            yield return 0.1f;
            int road = w.Layout.RoadAt(was.X);
            BotCheck(VillageWorks.OnStone(_s, was.X, road) && w.GroundAt(site.DoorFront.X, site.DoorFront.Y + 1) == Ground.Path && VillageWorks.OnStone(_s, site.DoorFront.X, site.DoorFront.Y + 1), "there's stone on the road and up to the door");
            _player.PlaceAt(was.X, was.Y, 1);
            SnapCamera();
        }
        BotCheck(VillageWorks.StatueAt(w) != null && VillageWorks.Line(_s) != null, "the statue stands, and the flags hang");
        _s.NewHearts.Clear();
        for (float t = 0; t < 25 && (_levelUp.Busy || _shopNews.Busy || _heartToast.Busy); t += 0.1f) yield return 0.1f;
        yield return 1.5f;
        BotPicture("works-square");
        yield return 0.15f;
        if (VillageWorks.StatueAt(w) is { } st)
        {
            // Nobody walks off with it.
            _ev.Clear();
            _s.Inventory.Selected = Enumerable.Range(0, Inventory.HotbarSize).FirstOrDefault(i => _s.Inventory.Slots[i]?.Id == "pickaxe");
            _s.UseSelected(st.X, st.Y, _ev);
            BotCheck(VillageWorks.StatueAt(w) == st, $"a pickaxe doesn't shift it: \"{_ev.LastOrDefault(e => e.Kind == Fx.Fail).Text}\"");
            _ev.Clear();
        }

        // Saturday evening... or whichever day it is that a week is over.
        _s.Clock.SetTo(_s.Clock.Year, _s.Clock.Season, 7, 21 * 60 + 2, 0);
        int bursts = _fireworks.Bursts;
        for (float t = 0; t < 7; t += 0.1f)
        {
            _monsters.Clear();
            yield return 0.1f;
        }
        BotPicture("works-fireworks");
        yield return 0.15f;
        BotCheck(_fireworks.Bursts > bursts + 2, $"at nine on the seventh day {_fireworks.Bursts - bursts} fireworks went up");
        _s.Clock.Minutes = 22 * 60 + 5;
        for (float t = 0; t < 6 && _fireworks.Busy; t += 0.1f) yield return 0.1f;
        BotCheck(!_fireworks.Busy, "and at ten it's quiet again");

        // The names of the old places.
        _s.Clock.Minutes = 12 * 60;
        foreach (var kind in new[] { BuildingKind.Castle, BuildingKind.Crypt })
        {
            if (w.Buildings.FirstOrDefault(b => b.Kind == kind) is not { } ruin) continue;
            string name = Dungeons.Name(ruin);
            _s.NewHearts.Clear();
            for (float t = 0; t < 30 && (_levelUp.Busy || _shopNews.Busy || _heartToast.Busy || _placeTitle.Busy); t += 0.1f) yield return 0.1f;
            yield return 6f;
            _monsters.Clear();
            _player.PlaceAt(ruin.DoorFront.X, ruin.DoorFront.Y + 2, 1);
            SnapCamera();
            for (float t = 0; t < 12 && !(_placeTitle.Busy && _placeTitle.Shown == name); t += 0.05f) yield return 0.05f;
            BotCheck(_placeTitle.Shown == name, $"before the door: {name}, {RuinWords(ruin, false)}");
            yield return 2f;
            BotPicture("works-before-" + kind.ToString().ToLowerInvariant());
            yield return 0.15f;
            for (float t = 0; t < 8 && _placeTitle.Busy; t += 0.1f) yield return 0.1f;
            BotCheck(!_placeTitle.Busy, "and the wind took it away");
            _player.PlaceAt(ruin.DoorFront.X, ruin.DoorFront.Y, 1);
            _botMove = new Vector2(0, -1);
            for (float t = 0; t < 2 && _mode != Mode.Door; t += 0.05f) yield return 0.05f;
            _botMove = null;
            foreach (var x in WaitForMode(Mode.Playing, 8)) yield return x;
            BotCheck(_s.World.IsDungeon, $"inside it ({_mode})");
            for (float t = 0; t < 8 && !(_placeTitle.Whole && _placeTitle.Shown == name); t += 0.05f) yield return 0.05f;
            BotCheck(_placeTitle.Whole && _placeTitle.Shown == name && _placeTitle.Words == RuinWords(ruin, true), $"and behind it: {name}, {RuinWords(ruin, true)}");
            yield return 0.8f;
            BotPicture("works-in-" + kind.ToString().ToLowerInvariant());
            yield return 0.15f;
            ExitBuilding();
            foreach (var x in WaitForMode(Mode.Playing, 8)) yield return x;
        }
    }
}
