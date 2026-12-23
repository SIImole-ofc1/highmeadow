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
        if (VillageWorks.Done(_s, work.Id))
        {
            Sfx("fail", 0.4f);
            return;
        }
        int gave = VillageWorks.Give(_s, work.Id, _worksMenu.Gold);
        if (gave == 0)
        {
            Sfx("fail", 0.5f);
            _hud.Notice("Your purse is empty.", 2);
            return;
        }
        Sfx("coin", 0.7f, 0.05f);
        if (IsGuest)
        {
            // The host keeps the count; its word on it comes straight back.
            string look = JsonSerializer.Serialize(_s.Look, SaveSystem.Options);
            _net!.Send(Wire.Message(Op.Works, w =>
            {
                w.Write(work.Id);
                w.Write(gave);
                w.Write(MyName);
                w.Write(look);
            }));
            // (It's told, and put up, when the host says so.)
            if (VillageWorks.Done(_s, work.Id)) _s.Works[work.Id] = work.Cost - 1;
        }
        else Given(work, _s.Look, MyName);
    }

    /// <summary>Gold has come in, here or from a friend: the last of it puts the work up.</summary>
    void Given(VillageWork work, Appearance look, string name)
    {
        if (VillageWorks.Done(_s, work.Id))
        {
            VillageWorks.Finish(_s, work.Id, look, name);
            Celebrate(work);
        }
        if (!IsHosting) return;
        string json = VillageWorks.Tell(_s);
        _net!.Broadcast(Wire.Message(Op.Works, w => w.Write(json)));
    }

    /// <summary>A friend's gold.</summary>
    void HostWorks(BinaryReader r)
    {
        string id = r.ReadString();
        int gold = r.ReadInt32();
        string name = r.ReadString(), look = r.ReadString();
        if (VillageWorks.All.FirstOrDefault(w => w.Id == id) is not { } work || gold <= 0 || VillageWorks.Done(_s, id)) return;
        _s.Works[id] = VillageWorks.Given(_s, id) + Math.Min(gold, VillageWorks.Missing(_s, id));
        Given(work, JsonSerializer.Deserialize<Appearance>(look, SaveSystem.Options) ?? new Appearance(), name);
    }

    void GuestWorks(BinaryReader r)
    {
        foreach (var work in VillageWorks.Take(_s, r.ReadString())) Celebrate(work);
    }

    /// <summary>It's there: everybody who's about cheers.</summary>
    void Celebrate(VillageWork work)
    {
        if (_mode == Mode.Works) _mode = Mode.Playing;
        _useLocked = _interactUsed = true;
        _hud.Notice(work.Thanks, 5);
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

    void WorksTick(float dt)
    {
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

    /// <summary>--menu works[:N] is Aldous's list with row N chosen; works:all has all five done, with the farmer on the square; works:sky lets the fireworks off, too.</summary>
    void DevWorks(string menu)
    {
        string what = menu.Contains(':') ? menu[(menu.IndexOf(':') + 1)..] : "0";
        var q = VillageWorks.Square(_s.Outdoors);
        if (q is { } sq) _player.PlaceAt(sq.X + 3, sq.Y + sq.H + 1, 1);
        if (what is "all" or "sky")
        {
            foreach (var w in VillageWorks.All)
            {
                _s.Works[w.Id] = w.Cost;
                VillageWorks.PutUp(_s, w.Id);
            }
            (_s.StatueOf, _s.StatueName) = (_s.Look.Clone(), MyName);
            _fireworksNow = what == "sky";
            return;
        }
        _s.Gold = 23_450;
        (_s.Works[VillageWorks.Lamps], _s.Works[VillageWorks.Garden]) = (6_000, 9_300);
        OpenWorks();
        _worksMenu.Pin(int.TryParse(what, out int row) ? row : 0);
    }
}
