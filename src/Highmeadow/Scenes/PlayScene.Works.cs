using System.Text.Json;
using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>What the farmer's gold does for the village (see <see cref="VillageWorks"/>): Aldous's list, the day one of them is there, and the fireworks.</summary>
public sealed partial class PlayScene
{
    readonly WorksMenu _worksMenu = new();
    readonly Fireworks _fireworks = new();
    /// <summary>For pictures and the bot: let them off whatever the day.</summary>
    bool _fireworksNow;

    void OpenWorks()
    {
        _worksMenu.Open(_s);
        _mode = Mode.Works;
        Sfx("open", 0.5f);
    }

    void UpdateWorks(float dt)
    {
        Idle(dt);
        var r = _worksMenu.Update(dt, In, (n, v) => Sfx(n, v));
        if (r == WorksMenu.Result.Open) return;
        if (r == WorksMenu.Result.Close)
        {
            _useLocked = _interactUsed = true;
            _mode = Mode.Playing;
            return;
        }
        var work = _worksMenu.Chosen;
        if (VillageWorks.Closed(_s, work.Id))
        {
            Sfx("fail", 0.4f);
            return;
        }
        // Gold (no item), or whatever is in the backpack that it needs.
        var gave = new List<(string? Item, int Count)>();
        if (_worksMenu.Gold > 0)
        {
            if (VillageWorks.Missing(_s, work.Id) == 0)
            {
                Sfx("fail", 0.4f);
                _hud.Notice("There's gold enough. It's things that are missing.", 2.5f);
                return;
            }
            if (VillageWorks.Give(_s, work.Id, _worksMenu.Gold) is var gold and > 0) gave.Add((null, gold));
        }
        else foreach (var (item, count) in VillageWorks.Bring(_s, work.Id)) gave.Add((item, count));
        if (gave.Count == 0)
        {
            Sfx("fail", 0.5f);
            _hud.Notice(_worksMenu.Gold > 0 ? "Your purse is empty." : "There's nothing in your backpack that's still needed.", 2.5f);
            return;
        }
        Sfx(gave[0].Item == null ? "coin" : "plop", 0.7f, 0.05f);
        if (IsGuest)
        {
            // The host keeps the count; its word on it comes straight back.
            string look = JsonSerializer.Serialize(_s.Look, SaveSystem.Options);
            foreach (var (item, count) in gave)
                _net!.Send(Wire.Message(Op.Works, w =>
                {
                    w.Write(work.Id);
                    w.Write(item ?? "");
                    w.Write(count);
                    w.Write(MyName);
                    w.Write(look);
                }));
            // (It's told, and put up, when the host says so.)
            VillageWorks.HoldBack(_s, work.Id);
        }
        else Given(work, _s.Look, MyName);
        _worksMenu.Gave();
    }

    /// <summary>Gold or things have come in, here or from a friend: the last of it puts the work up.</summary>
    void Given(VillageWork work, Appearance look, string name)
    {
        string say = "";
        if (VillageWorks.Ready(_s, work.Id) && !(work.Id == VillageWorks.Houses && HouseGrowth.AtWork(_s) != null))
        {
            say = VillageWorks.Finish(_s, work.Id, look, name);
            Celebrate(work, say);
        }
        if (!IsHosting) return;
        string json = VillageWorks.Tell(_s, work.Id == VillageWorks.Houses ? say : null);
        _net!.Broadcast(Wire.Message(Op.Works, w => w.Write(json)));
    }

    /// <summary>A friend's gold, or what they've brought.</summary>
    void HostWorks(BinaryReader r)
    {
        string id = r.ReadString(), item = r.ReadString();
        int count = r.ReadInt32();
        string name = r.ReadString(), look = r.ReadString();
        if (VillageWorks.All.FirstOrDefault(w => w.Id == id) is not { } work || count <= 0 || VillageWorks.Closed(_s, id)) return;
        VillageWorks.Credit(_s, id, item == "" ? null : item, count);
        Given(work, JsonSerializer.Deserialize<Appearance>(look, SaveSystem.Options) ?? new Appearance(), name);
    }

    void GuestWorks(BinaryReader r)
    {
        string json = r.ReadString();
        foreach (var work in VillageWorks.Take(_s, json))
            if (work.Id != VillageWorks.Houses) Celebrate(work, work.Thanks);
        if (VillageWorks.Said(json) is { } say) Celebrate(VillageWorks.Get(VillageWorks.Houses), say);
    }

    /// <summary>It's there: everybody who's about cheers.</summary>
    void Celebrate(VillageWork work, string say)
    {
        if (_mode == Mode.Works) _mode = Mode.Playing;
        _useLocked = _interactUsed = true;
        if (say != "") _hud.Notice(say, 5);
        Sfx("levelup", 0.6f);
        Sfx("cheer", 0.5f);
        if (_s.World != _s.Outdoors || VillageWorks.Square(_s.Outdoors) is not { } q) return;
        var mid = new Vector2((q.X + q.W / 2f) * 16, (q.Y + q.H / 2f) * 16);
        for (int i = 0; i < 5; i++) Parts.Burst(mid + new Vector2(_rng.Next(-60, 61), _rng.Next(-30, 31)), i % 2 == 0 ? Hex(0xFFD66A) : Hex(0xFF9AB0), 12, 70, 90, 2);
        foreach (var a in _villagerActors)
            if (Vector2.DistanceSquared(a.Pos, _player.Pos) < 260 * 260) a.Act(Emote.Cheer, mid, (float)_rng.NextDouble() * 0.6f);
        if (work.Id == VillageWorks.Fireworks) _salute = 6;
    }

    /// <summary>Seconds left of the few that go up as soon as they're paid for.</summary>
    float _salute;

    /// <summary>How big the houses of the home village were when last looked at: one that has grown is told of in the morning.</summary>
    readonly Dictionary<int, int> _houseSizes = new();
    World? _housesOf;

    void WatchHouses()
    {
        // (Mornings there's a lot to tell: it waits its turn.)
        if (_mode != Mode.Playing || _hud.Noticing && _housesOf == _s.Outdoors || _s.Outdoors.Layout.Villages.FirstOrDefault(v => v.Home) is not { } site) return;
        bool first = _housesOf != _s.Outdoors;
        _housesOf = _s.Outdoors;
        foreach (int id in site.Houses)
        {
            if (_s.Outdoors.BuildingById(id) is not { } b) continue;
            if (!first && _houseSizes.TryGetValue(id, out int was) && b.Grown > was)
            {
                string whose = HouseGrowth.Whose(_s, b);
                _hud.Notice($"The builders are done: {whose} has {(b.Grown == 1 ? "a second floor" : "a balcony, a porch and roses")} now!", 6);
                Sfx("cheer", 0.35f);
                if (_s.World == _s.Outdoors) Parts.Burst(new Vector2((b.X + 2) * 16, b.Y * 16), Hex(0xFFD66A), 16, 70, 90, 2);
            }
            _houseSizes[id] = b.Grown;
        }
    }

    void WorksTick(float dt)
    {
        _view.Renderer.Paving = VillageWorks.Paving(_s);
        WatchHouses();
        _view.Renderer.Statue = _s.StatueOf is { } look && VillageWorks.Done(_s, VillageWorks.Statue) ? look : null;
        _salute = Math.Max(0, _salute - dt);
        bool outside = _s.World == _s.Outdoors;
        int now = _s.Clock.Minutes;
        bool on = outside && (_salute > 0 || _fireworksNow || now >= VillageWorks.FeteFrom && now < VillageWorks.FeteTo && VillageWorks.FeteToday(_s));
        if (!on && !_fireworks.Busy) return;
        if (VillageWorks.Square(_s.Outdoors) is not { } q) return;
        var ground = new Vector2((q.X + q.W / 2f) * 16, (q.Y + 1) * 16);
        // Nobody sees them from the far end of the valley.
        on &= Math.Abs(_player.Pos.X - ground.X) < 60 * 16;
        _fireworks.Update(dt, on, ground, BaseCam.Y, (n, at, v) => SfxAt(n, at, v, 0.15f));
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>
    /// --menu works[:N] is Aldous's list with row N chosen; works:all has all of them done, with the farmer on the square; works:sky lets the
    /// fireworks off, too. works:stone[:SIZE] has only the roads laid and the houses that big, works:builders has them at the first house, and works:styles[:SIZE] is a sheet of every style (SIZE 0-2, 4-6 by night).
    /// </summary>
    void DevWorks(string menu)
    {
        string what = menu.Contains(':') ? menu[(menu.IndexOf(':') + 1)..] : "0";
        var q = VillageWorks.Square(_s.Outdoors);
        if (q is { } sq) _player.PlaceAt(sq.X + 3, sq.Y + sq.H + 1, 1);
        if (what.StartsWith("styles"))
        {
            OpenWorks();
            _worksMenu.DevSheet = (what.Contains(':') ? int.Parse(what[(what.IndexOf(':') + 1)..]) : 1, (int)_s.Clock.Season);
            return;
        }
        if (what.StartsWith("stone") || what == "builders")
        {
            int size = what.Contains(':') && int.TryParse(what[(what.IndexOf(':') + 1)..], out int n) ? n : 1;
            foreach (var b in HouseGrowth.Ours(_s)) b.Grown = what == "builders" ? 0 : Math.Clamp(size, 0, HouseGrowth.Most);
            if (what == "builders") HouseGrowth.Begin(_s);
            else foreach (var id in new[] { VillageWorks.Road, VillageWorks.Paths }) VillageWorks.Fill(_s, id);
            if (HouseGrowth.Ours(_s).FirstOrDefault() is { } first) _player.PlaceAt(first.DoorFront.X, first.DoorFront.Y + 2, 0);
            return;
        }
        if (what is "all" or "sky")
        {
            foreach (var b in HouseGrowth.Ours(_s)) b.Grown = HouseGrowth.Most;
            foreach (var w in VillageWorks.All)
            {
                VillageWorks.Fill(_s, w.Id);
                VillageWorks.PutUp(_s, w.Id);
            }
            (_s.StatueOf, _s.StatueName) = (_s.Look.Clone(), MyName);
            _fireworksNow = what == "sky";
            return;
        }
        _s.Gold = 23_450;
        (_s.Works[VillageWorks.Lamps], _s.Works[VillageWorks.Garden], _s.Works[VillageWorks.Road]) = (6_000, 9_300, 1_500);
        _s.Inventory.Add("wood", 40);
        _s.Inventory.Add("stone", 70);
        VillageWorks.Bring(_s, VillageWorks.Houses);
        _s.Inventory.Add("stone", 30);
        OpenWorks();
        _worksMenu.Pin(int.TryParse(what, out int row) ? row : 0, gold: false);
    }
}
