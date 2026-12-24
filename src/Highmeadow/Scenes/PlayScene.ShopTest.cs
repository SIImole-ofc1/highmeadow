using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// A test run between two games (--shoptest FOLDER on both): the host goes into the bakery and the friend after
/// them, by the marker over its door. The friend sits down on a chair and waves, and at five the bakers see them
/// both out. Then the friend sits on a bench and on the grass, and goes to bed in the cabin. Each game prints what
/// it saw and leaves a few pictures in the folder.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerator<float>? _shopTest;
    float _shopTestWait;
    int _shopTestFails;

    string ShopTestSide => IsHosting ? "host " : "guest";

    void ShopTestCheck(bool ok, string what)
    {
        Console.WriteLine($"shoptest: {ShopTestSide} {(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) _shopTestFails++;
    }

    void ShopTestPicture(string name) =>
        _g.SaveNext = Path.Combine(_g.Dev.ShopTest!, $"{ShopTestSide.Trim()}_{name}.png");

    void DevShopTest(float dt)
    {
        if (_g.Dev.ShopTest == null || _net == null || (_shopTestWait -= dt) > 0) return;
        _shopTest ??= (IsHosting ? HostShopTest() : GuestShopTest()).GetEnumerator();
        if (_shopTest.MoveNext())
        {
            _shopTestWait = _shopTest.Current;
            return;
        }
        Console.WriteLine($"shoptest: {ShopTestSide} done, problems {_shopTestFails}");
        _g.Exit();
    }

    static IEnumerable<float> Until(Func<bool> so, float atMost)
    {
        for (float t = 0; t < atMost && !so(); t += 0.05f) yield return 0.05f;
    }

    IEnumerable<float> ShopTestWalkIn(Building b)
    {
        _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y, 1);
        SnapCamera();
        yield return 0.4f;
        EnterBuilding(b);
        foreach (var x in Until(() => _mode == Mode.Playing && _s.World.IsInterior, 12)) yield return x;
        ShopTestCheck(_s.Inside == b, $"walked into the {(_s.ShopKeeperOf(b) is { } k ? ShopSign(k) : "cabin")}");
        // (The same number from both games: the room is the same one.)
        if (_s.World.IsInterior) Console.WriteLine($"shoptest: {ShopTestSide}      the room is {RoomNumber(_s.World):X8}, building {_s.World.BuildingId}");
    }

    /// <summary>The farmer comes up to this level.</summary>
    void ShopTestLevels(int level)
    {
        while (_s.Level < level) _s.GainXp(Skills.XpToNext(_s.Level) - _s.Xp, 0, 0, _ev);
    }

    /// <summary>A number that's the same for two rooms with the same things in the same places.</summary>
    static uint RoomNumber(World room)
    {
        uint n = 2166136261;
        for (int y = 0; y < room.Height; y++)
            for (int x = 0; x < room.Width; x++)
                foreach (char c in $"{room.ObjectAt(x, y).Item}{room.ObjectAt(x, y).Variant};")
                    n = (n ^ c) * 16777619;
        return n;
    }

    /// <summary>How many times the shops here have grown, all together.</summary>
    int ShopRanks() => ShopGrowth.Turns.Sum(k => ShopGrowth.Rank(_s.Somebody(k)!) - 1);

    IEnumerable<float> HostShopTest()
    {
        Farmhand? friend = null;
        foreach (var x in Until(() => (friend = ReadyFarmers.FirstOrDefault(o => o.State.X > -9000)) != null, 60)) yield return x;
        ShopTestCheck(friend != null, "a friend came");
        if (friend is not { } f) yield break;
        _s.Clock.Minutes = 10 * 60;
        yield return 2;

        // The shops are the same for both, and grow with whoever has come further.
        ShopTestLevels(2);
        yield return 0.3f;
        ShopTestCheck(_s.ShopLevel == 2 && ShopGrowth.Rank(_s.Somebody("bruno")!) == 2, "at level 2 Bruno's stand has grown");
        foreach (var x in Until(() => _s.ShopGoal >= 6, 25)) yield return x;
        yield return 0.5f;
        ShopTestCheck(_s is { ShopLevel: < 6, Level: 2 } && ShopRanks() == 1, $"{f.Name} came up to level 6; the next shop waits, for there are always days between two");
        // (As if the days had gone by.)
        foreach (var v in _s.Everybody) v.Standing.GrewOn = Math.Min(v.Standing.GrewOn, _s.Clock.TotalDays - ShopGrowth.RestDays);
        _shopsSeenTo = (-1, -1);
        foreach (var x in Until(() => _s.ShopLevel >= 6, 5)) yield return x;
        ShopTestCheck(_s.ShopLevel == 6 && ShopRanks() == 2, "then one more has grown, for both");

        var cabin = _s.Outdoors.Layout.CabinDoorFront;
        var bakery = _s.Outdoors.Buildings.Where(b => _s.ShopKeeperOf(b)?.Role == VillagerRole.Baker).MinBy(b => Math.Abs(b.X - cabin.X))!;
        foreach (var x in ShopTestWalkIn(bakery)) yield return x;
        yield return 0.5f;
        ShopTestCheck(MarkTarget(f) is { Door: true }, $"{f.Name} is still out: the marker shows the way out");

        foreach (var x in Until(() => Here(f) && f.Placed, 40)) yield return x;
        yield return 0.5f;
        ShopTestCheck(Here(f) && _actors.Contains(f.Actor), $"{f.Name} came in here too");

        // They sit down.
        foreach (var x in Until(() => (f.State.Flags & PlayerState.Bits.Sitting) != 0, 30)) yield return x;
        yield return 0.8f;
        var seat = TileAt(f.Actor.Pos);
        ShopTestCheck(f.Actor.Posing == Player.Pose.Sit && GameState.IsSeat(_s.World, seat.X, seat.Y) && f.Actor.SortY > (seat.Y + 1) * World.Tile,
            $"{f.Name} sits on the chair at {seat.X},{seat.Y}, in front of its back");
        SitOn(seat);
        ShopTestCheck(!_player.Sitting, "nobody else can have it");
        bool shared = false;
        for (int i = 0; i < 180 * 30; i++)
        {
            _shopFolk.Update(1 / 30f, _player.Pos, false, _s.Clock.Minutes, _s.Weather);
            shared |= _shopFolk.SeatTaken(seat);
        }
        _shopFolk.Heard.Clear();
        ShopTestCheck(!shared, "and in three minutes no customer wants it either");
        ShopTestPicture("1_friend_sits");

        // They get up and wave.
        foreach (var x in Until(() => f.Actor.Posing == Player.Pose.Emote, 30)) yield return x;
        ShopTestCheck(f.Actor.Posing == Player.Pose.Emote && f.Actor.Emoting == Emote.Wave, $"{f.Name} got up and waved");
        yield return 0.4f;
        ShopTestPicture("2_friend_waves");
        foreach (var x in Until(() => f.Actor.Mouth == Emote.Eat, 8)) yield return x;
        ShopTestCheck(f.Actor is { Mouth: Emote.Eat, Treat: "bread" }, $"{f.Name} is eating a loaf of bread ({f.Actor.Mouth}, {f.Actor.Treat})");
        yield return 0.2f;
        ShopTestPicture("2b_friend_eats");
        // They play something, on foot.
        foreach (var x in Until(() => f.Actor.Plays != null && f.Actor.NoteT < 1, 12)) yield return x;
        ShopTestCheck(f.Actor.Plays == "ocarina" && f.Actor.NoteT < 1 && f.Actor.Posing == Player.Pose.None, $"{f.Name} plays the {f.Actor.Plays}, and the notes are heard here");
        yield return 0.1f;
        ShopTestPicture("2c_friend_plays");
        foreach (var x in Until(() => f.Actor.Mouth == Emote.Blow, 12)) yield return x;
        ShopTestCheck(f.Actor is { Mouth: Emote.Blow, Treat: "horn_ferry", Plays: null } && _hornRings.Count > 0, $"{f.Name} blows a horn, and it goes over the land here, too");
        yield return 0.3f;

        // Five o'clock.
        _s.Clock.Minutes = VillagerDb.ShopCloses;
        foreach (var x in Until(() => _mode == Mode.Playing && !_s.World.IsInterior, 10)) yield return x;
        ShopTestCheck(!_s.World.IsInterior, "at five the baker saw us out");
        foreach (var x in Until(() => Here(f) && f.Placed, 10)) yield return x;
        yield return 1;
        ShopTestCheck(Here(f) && Vector2.Distance(f.Actor.Pos, _player.Pos) < 40, $"{f.Name} is outside the door as well");
        ShopTestPicture("3_outside");

        // A bench, and then the grass.
        bool Down() => (f.State.Flags & PlayerState.Bits.Sitting) != 0;
        foreach (var x in Until(Down, 20)) yield return x;
        var at = TileAt(new Vector2(f.State.X, f.State.Y));
        _player.PlaceAt(at.X + 2, at.Y + 1, 2);
        SnapCamera();
        yield return 0.8f;
        ShopTestCheck(f.Actor.Posing == Player.Pose.Sit && f.Actor.SortY > (at.Y + 1) * World.Tile, $"{f.Name} sits on the bench");
        ShopTestPicture("4_bench");
        foreach (var x in Until(() => !Down(), 10)) yield return x;
        yield return 0.4f;
        ShopTestCheck(!f.Actor.Sitting, "and got up again");
        foreach (var x in Until(Down, 10)) yield return x;
        yield return 0.6f;
        ShopTestCheck(f.Actor.Posing == Player.Pose.SitGround, "and sat down on the grass");
        ShopTestPicture("5_grass");

        // The cabin's bed.
        var home = _s.Outdoors.FindBuilding(BuildingKind.Cabin)!;
        foreach (var x in Until(() => f.State.Location == home.Id, 20)) yield return x;
        foreach (var x in ShopTestWalkIn(home)) yield return x;
        foreach (var x in Until(() => (f.State.Flags & PlayerState.Bits.Lying) != 0, 15)) yield return x;
        yield return 0.8f;
        ShopTestCheck(Here(f) && f.Actor.Posing == Player.Pose.Lie, $"{f.Name} lies in bed");
        ShopTestPicture("6_bed");
        // (The friend's game ends first: without the host there'd be nobody to end it.)
        foreach (var x in Until(() => !_farmers.ContainsKey(f.Id), 15)) yield return x;
        ShopTestCheck(!_farmers.ContainsKey(f.Id), $"{f.Name} went home");
    }

    IEnumerable<float> GuestShopTest()
    {
        foreach (var x in Until(() => _s.ShopLevel >= 2, 60)) yield return x;
        yield return 0.5f;
        ShopTestCheck(_s is { ShopLevel: 2, Level: 0 } && ShopGrowth.Rank(_s.Somebody("bruno")!) == 2 && _shopNews.Busy, "the host came up to level 2: Bruno's stand has grown here, and its board comes down");
        ShopTestLevels(6);
        foreach (var x in Until(() => _s.ShopLevel >= 6, 15)) yield return x;
        ShopTestCheck(_s.ShopLevel == 6 && ShopRanks() == 2, "came up to level 6: one more shop has grown, and only one");
        foreach (var x in Until(() => _farmers.Values.Any(o => o.State.Location != 0), 60)) yield return x;
        var h = _farmers.Values.FirstOrDefault(o => o.State.Location != 0);
        var shop = h == null ? null : _s.Outdoors.BuildingById(h.State.Location);
        ShopTestCheck(shop != null && _s.ShopKeeperOf(shop)?.Role == VillagerRole.Baker, $"{h?.Name} went into the {(shop == null ? "?" : _s.ShopKeeperOf(shop)?.ShopName)}");
        if (h == null || shop == null) yield break;
        _player.PlaceAt(shop.DoorFront.X - 2, shop.DoorFront.Y + 1, 1);
        SnapCamera();
        yield return 1.5f;
        ShopTestCheck(MarkTarget(h) is { Door: true } m && Vector2.Distance(m.At, TileCenter(new Point(shop.DoorFront.X, shop.DoorFront.Y))) < 40, "the marker points to its door");
        ShopTestPicture("0_at_the_door");
        yield return 0.5f;

        foreach (var x in ShopTestWalkIn(shop)) yield return x;
        yield return 0.8f;
        ShopTestCheck(Here(h) && h.Placed && _actors.Contains(h.Actor), $"{h.Name} is in here");
        ShopTestCheck(_shopFolk.Keeper?.Data == _s.ShopKeeperOf(shop), $"and so is {_shopFolk.Keeper?.Data.Name}, behind the counter");

        var chair = ShopRooms.PlanFor(_s.World).Spots.First(s => s.Kind == ShopSpotKind.Sit && !_shopFolk.SeatTaken(new Point(s.X, s.Y)));
        _player.PlaceAt(chair.X, chair.Y - 1, 0);
        yield return 0.5f;
        SitOn(new Point(chair.X, chair.Y));
        ShopTestCheck(_player.Sitting, "sat down on a chair");
        yield return 1;
        ShopTestPicture("1_sitting");
        yield return 4;

        _player.StandUp();
        yield return 0.5f;
        WaveHello();
        yield return 1.8f;
        StartEating("bread");
        yield return 1.4f;
        TakeUp(Minstrel.Of("ocarina")!);
        yield return 0.5f;
        for (int i = 0; i < 8; i++)
        {
            PressKey(1 + i);
            yield return 0.25f;
            Release(1 + i);
        }
        PutAway();
        BlowHorn(Minstrel.HornOf("horn_ferry")!);
        ShopTestCheck(_player.Mouth == Emote.Blow && !MakingMusic, "played eight notes and blew a horn");
        yield return 1;

        // The host's clock says five.
        foreach (var x in Until(() => _mode == Mode.Playing && !_s.World.IsInterior, 30)) yield return x;
        ShopTestCheck(!_s.World.IsInterior && !VillagerDb.ShopOpen(_s.Clock.Minutes), "at five the baker saw us out");
        foreach (var x in Until(() => Here(h) && h.Placed, 10)) yield return x;
        ShopTestCheck(Here(h) && h.Placed, $"{h.Name} is outside too");
        yield return 1;

        // A bench, and then the grass.
        if (Nearest(ObjType.Bench, _player.Tile) is { } bench)
        {
            _player.PlaceAt(bench.X, bench.Y + 1, 0);
            SnapCamera();
            yield return 0.5f;
            SitOn(bench);
            ShopTestCheck(_player.Sitting, "sat down on a bench");
            yield return 3;
            _player.StandUp();
            yield return 1.5f;
            _player.SitDown();
            yield return 2.5f;
            _player.StandUp();
        }
        else ShopTestCheck(false, "found a bench");

        // Home, and to bed.
        foreach (var x in ShopTestWalkIn(_s.Outdoors.FindBuilding(BuildingKind.Cabin)!)) yield return x;
        var room = _s.World;
        var beds = Enumerable.Range(0, room.Width * room.Height).Where(i => Beds.Is(room.Objects[i].Item)).ToList();
        ShopTestCheck(beds.Count > 0, "there's a bed");
        if (beds.Count == 0) yield break;
        _player.LieDown(room.XOf(beds[0]), room.YOf(beds[0]));
        foreach (var x in Until(() => Here(h) && h.Placed, 10)) yield return x;
        ShopTestCheck(Here(h) && h.Placed, $"{h.Name} came home too");
        yield return 2;
    }
}
