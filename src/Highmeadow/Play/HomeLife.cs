using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// Somebody at home while the farmer is visiting (see <see cref="HomeRooms"/>): she says hello, potters about between
/// the stove, the shelves and what she lives for, comes and sits down when the farmer does, and says so when it's
/// getting late. All of it is only acted out while the farmer is there to see it.
/// </summary>
public sealed class HomeLife
{
    readonly Random _rng = new();
    readonly List<ShopPerson> _all = new();
    ShopPlan _plan = null!;
    ShopSpot? _at;
    float _stay, _greetT, _mumbleT, _lookT;

    public World? Room { get; private set; }
    public ShopPerson? Her { get; private set; }
    public IReadOnlyList<ShopPerson> All => _all;

    /// <summary>Things to be heard since the scene last looked: "voice" is a word of hers.</summary>
    public readonly List<(string Sound, Vector2 At, float Volume)> Heard = new();

    public void Open(World room, Building home, Villager who, VillagerActor? twin)
    {
        Close();
        Room = room;
        _plan = HomeRooms.PlanFor(room);
        Her = new ShopPerson(who, home, false, default) { Speed = 34 };
        _all.Add(Her);
        twin?.GoInside();
        var first = _plan.Spots.First(s => s.Kind == ShopSpotKind.Browse);
        _at = first;
        Her.Pos = Stand(first);
        Her.Turn(first.Dir);
        (_greetT, _stay, _mumbleT) = (0.9f, 4, 12);
    }

    public void Close()
    {
        _all.Clear();
        Heard.Clear();
        Her = null;
        Room = null;
        _at = null;
    }

    static Vector2 Stand(ShopSpot s) => new(s.X * 16 + 8, s.Y * 16 + (s.Kind == ShopSpotKind.Sit ? 11 : s.Dir == 1 ? 6 : 10));

    float Rand(float upTo) => (float)_rng.NextDouble() * upTo;
    string Pick(string[] of) => of[_rng.Next(of.Length)];

    /// <summary>Whether she sits (or is about to sit) on the chair at a tile.</summary>
    public bool SeatTaken(Point t) => _at is { Kind: ShopSpotKind.Sit } s && s.X == t.X && s.Y == t.Y;

    /// <summary>The two chairs at her table: the farmer's (nearer to them), and hers.</summary>
    public (ShopSpot Mine, ShopSpot Hers) Chairs(Vector2 farmer)
    {
        var two = _plan.Spots.Where(s => s.Kind == ShopSpotKind.Sit).OrderBy(s => Vector2.Distance(Stand(s), farmer)).ToList();
        return (two[0], two[1]);
    }

    /// <summary>Onto her chair at once (it has been dark for a moment).</summary>
    public void SitDown(ShopSpot chair)
    {
        if (Her is not { } h) return;
        h.Way.Clear();
        h.Job = ShopJob.None;
        h.GetUp();
        _at = chair;
        h.Sit(chair);
        _stay = 20;
    }

    public void Update(float dt, Vector2 farmer, bool farmerSits, int minutes)
    {
        if (Room == null || Her is not { } h) return;
        h.Pass(dt);
        if (h.Talking) _greetT = 0;
        if (_greetT > 0)
        {
            _greetT -= dt;
            if (_greetT <= 0)
            {
                h.LookAt(farmer);
                h.Say(Pick(HomeRooms.Welcome(h.Data.Folk!)), 2.8f);
                if (h.Acting == Emote.None) h.Act(Emote.Wave, farmer);
            }
        }
        if (h.Talking || h.Acting != Emote.None) h.Job = ShopJob.None;
        else Potter(h, dt, farmer, farmerSits);
        if (h.JustEmoted) Heard.Add(("voice", h.Pos, 0.22f));
        h.JustEmoted = false;
    }

    void Potter(ShopPerson h, float dt, Vector2 farmer, bool farmerSits)
    {
        // The farmer has sat down at the table: she comes and sits opposite.
        var chairs = Chairs(farmer);
        bool atTable = farmerSits && Vector2.Distance(Stand(chairs.Mine), farmer) < 18;
        if (atTable && !(_at is { } now && now == chairs.Hers))
        {
            if (h.Way.Count == 0 || _at?.Kind != ShopSpotKind.Sit) Go(h, chairs.Hers);
        }
        if (!h.Walk(dt)) { h.Job = ShopJob.None; return; }
        if (_at is not { } at) { Next(h); return; }
        if (at.Kind == ShopSpotKind.Sit)
        {
            if (!h.Seated) { h.Sit(at); Heard.Add(("place", h.Pos, 0.15f)); }
            if (atTable) { _stay = 6; Mumble(h, dt, 13); return; }
        }
        else
        {
            // Whoever stands close by is worth looking up for.
            _lookT -= dt;
            if (Vector2.Distance(farmer, h.Pos) < 30 && _lookT < 0) { h.Job = ShopJob.None; h.LookAt(farmer); if (_lookT < -3) _lookT = 4 + Rand(4); }
            else
            {
                h.Turn(at.Dir);
                h.Job = at.Kind != ShopSpotKind.Work ? ShopJob.None : (_stay % 4.6f) switch { > 3.2f => ShopJob.Reach, > 2.4f => ShopJob.None, > 1.3f => ShopJob.Crouch, _ => ShopJob.None };
            }
        }
        Mumble(h, dt, 16);
        _stay -= dt;
        if (_stay <= 0) Next(h);
    }

    void Mumble(ShopPerson h, float dt, float every)
    {
        _mumbleT -= dt;
        if (_mumbleT > 0 || h.Saying) return;
        _mumbleT = every + Rand(every);
        h.Say(Pick(HomeRooms.Murmurs(h.Data.Folk!)), 2.8f);
    }

    void Next(ShopPerson h)
    {
        var free = _plan.Spots.Where(s => s.Kind != ShopSpotKind.Sit && !(_at is { } now && now == s)).ToList();
        for (int i = 0; i < 5 && free.Count > 0; i++) if (Go(h, free[_rng.Next(free.Count)])) return;
        _stay = 3;
    }

    bool Go(ShopPerson h, ShopSpot to)
    {
        h.GetUp();
        h.Job = ShopJob.None;
        if (!RoomPaths.Send(h, Room!, ShopRooms.FloorTop, new Point(to.X, to.Y), Stand(to))) return false;
        _at = to;
        _stay = 6 + Rand(9);
        return true;
    }
}

/// <summary>Ways round the furniture of a room.</summary>
public static class RoomPaths
{
    static readonly Point[] Steps = { new(0, 1), new(1, 0), new(-1, 0), new(0, -1) };

    static bool Walkable(World room, int top, int x, int y) => room.InBounds(x, y) && y >= top && room.CanStand(x, y, 0)
        && room.ObjectAt(x, y).Item is not (ShopRooms.ChairRight or ShopRooms.ChairLeft);

    /// <summary>Sends somebody round the furniture to a tile (none above row <paramref name="top"/>), and then to the very spot. False if there's no way.</summary>
    public static bool Send(ShopPerson c, World room, int top, Point goal, Vector2 last)
    {
        c.GetUp();
        c.Way.Clear();
        var from = new Point((int)(c.Pos.X / 16), Math.Clamp((int)(c.Pos.Y / 16), top, ShopRooms.Height - 1));
        var came = new Dictionary<Point, Point> { [goal] = goal };
        var next = new Queue<Point>();
        next.Enqueue(goal);
        // From the goal outward, so each tile knows the way on.
        while (next.Count > 0 && !came.ContainsKey(from))
        {
            var p = next.Dequeue();
            foreach (var d in Steps)
            {
                var q = p + d;
                if (came.ContainsKey(q) || q != from && !Walkable(room, top, q.X, q.Y)) continue;
                came[q] = p;
                next.Enqueue(q);
            }
        }
        if (!came.ContainsKey(from)) return false;
        for (var p = from; p != goal; p = came[p])
            if (p != from) c.Way.Enqueue(new Vector2(p.X * 16 + 8, p.Y * 16 + 11));
        c.Way.Enqueue(last);
        return true;
    }
}
