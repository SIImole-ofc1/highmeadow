using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>What somebody in a shop is doing with their hands.</summary>
public enum ShopJob { None, Reach, Crouch, Hammer, Chop }

/// <summary>
/// Somebody inside a shop: its keeper behind the counter, or a customer looking round, being served or
/// sitting at a table. <see cref="ShopFolk"/> tells them where to go and what to do there.
/// </summary>
public sealed class ShopPerson : VillagerActor
{
    public readonly bool Keeper;

    /// <summary>The places they walk through, one after the other, to get where they're going.</summary>
    public readonly Queue<Vector2> Way = new();

    public float Speed = 26;

    /// <summary>Where they are, or are on their way to.</summary>
    public ShopSpot? Spot;

    public ShopJob Job;
    float _jobT, _seat;

    /// <summary>Set the moment a hammer or a cleaver comes down.</summary>
    public bool Struck;

    // A customer's errand: how long they stay at a spot, how many more things they want to look at,
    // and how far they've got with buying something.
    public float Stay, OrderT, MumbleT;
    public int Errands, Order;
    public bool Served, Leaving;

    public ShopPerson(Villager data, Building home, bool keeper, Vector2 at) : base(data, home)
    {
        Keeper = keeper;
        Indoors = false;
        Pos = at;
        MumbleT = 3 + (float)_rng.NextDouble() * 8;
        Prepaint.Farmer(Look);
    }

    // How long somebody still being painted (on another core) is waited for before they're painted on the
    // spot. They come in out of the light of the doorway, or while the farmer's own way in is still dark.
    float _paintT = 0.6f;

    public bool Seated { get; private set; }
    public override bool Sitting => Seated;

    // (Between the chair and the table, so that the table's edge covers their knees.)
    public override float SortY => Seated ? _seat + 0.25f : Pos.Y;

    /// <summary>Talking with the farmer just now.</summary>
    public bool Talking => _talk > 0;

    /// <summary>A keeper can be spoken to across the counter.</summary>
    public override bool Near(Vector2 p, float reach) =>
        base.Near(p, reach) || Keeper && Vector2.Distance(Pos + new Vector2(0, 22), p) < reach + 3;

    /// <summary>On a chair you talk over your shoulder.</summary>
    protected override void Face(Vector2 at)
    {
        if (!Seated) base.Face(at);
    }

    public void Turn(int dir) { if (!Seated) _dir = dir; }
    public void LookAt(Vector2 at) => Face(at);

    public void Sit(ShopSpot chair)
    {
        Seated = true;
        _seat = (chair.Y + 1) * World.Tile;
        Pos = new Vector2(chair.X * World.Tile + 8, _seat - 5);
        _dir = chair.Dir;
        _moving = false;
    }

    public void GetUp()
    {
        if (!Seated) return;
        Seated = false;
        Pos.Y = _seat - 5;
    }

    /// <summary>The passing of time: what they act out, say and do with their hands.</summary>
    public void Pass(float dt)
    {
        Tick(dt);
        _paintT -= dt;
        if (_talk > 0)
        {
            _talk -= dt;
            _moving = false;
        }
        float before = _jobT;
        _jobT = Job == ShopJob.None ? 0 : _jobT + dt;
        if (Job is ShopJob.Hammer or ShopJob.Chop && Blow(before) != Blow(_jobT)) Struck = true;
    }

    const float Swing = 0.8f, Down = 0.55f;   // seconds for each blow, and how far into it the tool comes down
    static int Blow(float t) => (int)MathF.Floor(t / Swing + 1 - Down);
    bool Raised => _jobT / Swing % 1 < Down;

    /// <summary>A step along the way; true once they're there.</summary>
    public bool Walk(float dt)
    {
        _moving = false;
        float left = Speed * dt;
        while (Way.Count > 0 && left > 0)
        {
            var d = Way.Peek() - Pos;
            float far = d.Length();
            if (far > 0.5f)
            {
                _dir = Math.Abs(d.X) >= Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
                _moving = true;
            }
            if (far <= left)
            {
                Pos = Way.Dequeue();
                left -= far;
            }
            else
            {
                Pos += d / far * left;
                left = 0;
            }
        }
        return Way.Count == 0;
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        // Coming in and going out, they fade into the light of the doorway.
        float alpha = Math.Clamp((ShopFolk.DoorEdge - Pos.Y) / 12f, 0, 1);
        if (alpha <= 0 || _paintT > 0 && !Sprites.HasFarmerSheet(Look.Key)) return;
        if (Seated)
        {
            DrawFigure(sb, cam, Sprites.PoseSit, 1, alpha);
            return;
        }
        int frame = _moving ? WalkFrame : Job switch
        {
            ShopJob.Reach => Sprites.PoseWaveA,
            ShopJob.Crouch => Sprites.PoseCrouch,
            ShopJob.Hammer or ShopJob.Chop => Raised ? Sprites.PoseWaveA : Sprites.PoseClap,
            _ => _anim % 4.3f < 0.13f ? Sprites.PoseBlink : 0,
        };
        DrawFigure(sb, cam, frame, 0, alpha);
    }

    static readonly Color Haft = Hex(0x8A5A34), HaftLight = Hex(0xB07A48), Steel = Hex(0x9AA2AE), SteelLight = Hex(0xDDE4EC), SteelDark = Hex(0x4A5260);

    /// <summary>Hammering or chopping, with the tool for it in their hand.</summary>
    public bool Wields => !_moving && !Seated && Job is ShopJob.Hammer or ShopJob.Chop;

    /// <summary>The hammer or the cleaver: up in the raised hand, or down on what's lying on the anvil or the block.</summary>
    internal void DrawTool(SpriteBatch sb, Vector2 cam)
    {
        if (!Wields) return;
        float x = MathF.Round(Pos.X - cam.X), y = MathF.Round(Pos.Y - cam.Y);
        void Box(float dx, float dy, int w, int h, Color c) => sb.Fill(x + dx, y + dy, w, h, c);
        if (Raised)
        {
            // (The hand is at the right of the picture, beside the head.)
            if (Job == ShopJob.Hammer)
            {
                Box(6, -23, 1, 9, Haft);
                Box(7, -23, 1, 9, HaftLight);
                Box(2, -28, 10, 6, SteelDark);
                Box(3, -27, 8, 4, Steel);
                Box(3, -27, 8, 1, SteelLight);
            }
            else
            {
                Box(6, -18, 2, 4, Haft);
                Box(1, -26, 9, 8, SteelDark);
                Box(2, -25, 7, 6, Steel);
                Box(2, -25, 1, 6, SteelLight);
            }
        }
        else if (Job == ShopJob.Hammer)
        {
            Box(-1, -7, 1, 7, Haft);
            Box(0, -7, 1, 7, HaftLight);
            Box(-5, -1, 10, 6, SteelDark);
            Box(-4, 0, 8, 4, Steel);
            Box(-4, 0, 8, 1, SteelLight);
        }
        else
        {
            Box(-1, -7, 2, 6, Haft);
            Box(-4, -1, 9, 8, SteelDark);
            Box(-3, 0, 7, 6, Steel);
            Box(-3, 5, 7, 1, SteelLight);
        }
    }
}

/// <summary>What a keeper swings, drawn after the anvil or the block it comes down on.</summary>
public sealed class ShopTool(ShopPerson who) : IActor
{
    public float SortY => (ShopRooms.CounterRow + 1) * World.Tile + 1;
    public void Draw(SpriteBatch sb, Vector2 cam) => who.DrawTool(sb, cam);
}

/// <summary>
/// The people in the shop the farmer is in. The keeper goes about their work behind the counter, and
/// comes over when the farmer or a customer stands at it. Customers come in at the door, look at the
/// goods, sit down for a while and chat, buy something and leave again. All of it is only acted out
/// while the farmer is there to see it.
/// </summary>
public sealed class ShopFolk
{
    /// <summary>Where the light of the doorway swallows people going out, in room pixels.</summary>
    public const float DoorEdge = ShopRooms.Height * World.Tile - 3;

    // Close to the shelves, so that all of a keeper's head and shoulders shows over the counter.
    const float ServeY = 71, ReachY = 68;
    const int LastCall = VillagerDb.ShopCloses - 15;
    static float CounterLeft => ShopRooms.CounterX * 16 + 12;
    static float CounterRight => (ShopRooms.CounterX + ShopRooms.CounterW) * 16 - 12;

    readonly Random _rng = new();
    readonly List<ShopPerson> _customers = new();
    readonly List<ShopPerson> _all = new();
    readonly Dictionary<ShopPerson, VillagerActor> _twins = new();   // the same people out in the village
    IReadOnlyList<VillagerActor> _village = Array.Empty<VillagerActor>();
    ShopPlan _plan = null!;
    int _day;

    public World? Room { get; private set; }
    public Building? Shop { get; private set; }
    public ShopPerson? Keeper { get; private set; }

    /// <summary>What the keeper is swinging, if they are.</summary>
    public ShopTool? Tool { get; private set; }

    public IReadOnlyList<ShopPerson> Customers => _customers;
    public IReadOnlyList<ShopPerson> All => _all;
    VillagerRole Role => _plan.Role;

    /// <summary>Things to be heard since the scene last looked: "voice" is a word of whoever stands there.</summary>
    public readonly List<(string Sound, Vector2 At, float Volume, ShopPerson? Who)> Heard = new();

    // The keeper's day: what they're doing, and how long for.
    float _greetT, _workT, _behindT, _hawkT;
    ShopSpot? _job;

    // Customers coming, and people chatting at the tables.
    float _nextT, _chatT;
    (ShopPerson Who, string Words, float In)? _reply;
    bool _lastCall;

    // ───────────────────────── Opening up ─────────────────────────

    /// <summary>
    /// The farmer has come in: puts the keeper to work, and has whoever was seen going in, and a few
    /// more, somewhere about the shop.
    /// </summary>
    public void Open(World room, Building shop, Villager keeper, IReadOnlyList<VillagerActor> village, int minutes, int day, Weather weather)
    {
        Close();
        Room = room;
        Shop = shop;
        _plan = ShopRooms.PlanFor(room);
        _village = village;
        _day = day;
        _lastCall = minutes >= LastCall;
        _reply = null;
        _greetT = 1.1f;
        _workT = _behindT = 0;
        _hawkT = 9;
        _chatT = 4;
        _nextT = 14 + Rand(20);

        Keeper = new ShopPerson(keeper, shop, true, new Vector2((CounterLeft + CounterRight) / 2, ServeY)) { Speed = 38 };
        Keeper.Turn(0);
        Tool = new ShopTool(Keeper);
        _all.Add(Keeper);
        village.FirstOrDefault(a => a.Data.Id == keeper.Id)?.GoInside();

        foreach (var a in village.Where(a => a.InShop?.Id == shop.Id).Take(4).ToList()) Settle(Bring(a));
        int want = Wanted(minutes, weather);
        while (_customers.Count < want && Pick(justNow: true) is { } someone) Settle(someone);
    }

    /// <summary>The farmer has gone: everyone who was in here comes out into the village in their own time.</summary>
    public void Close()
    {
        foreach (var c in _customers) SendOut(c, 6 + Rand(40));
        _customers.Clear();
        _all.Clear();
        _twins.Clear();
        Heard.Clear();
        Keeper = null;
        Tool = null;
        Room = null;
        Shop = null;
    }

    float Rand(float upTo) => (float)_rng.NextDouble() * upTo;
    T Any<T>(IReadOnlyList<T> of) => of[_rng.Next(of.Count)];

    /// <summary>How many customers a shop has about it at this time of day: one to three, a bakery more in the morning.</summary>
    int Wanted(int minutes, Weather weather)
    {
        if (minutes >= VillagerDb.ShopCloses - 25) return 0;
        int n = 1 + (int)(Noise.Hash(Shop!.Id, _day * 24 + minutes / 60, 991) * 3);
        if (Role == VillagerRole.Baker && minutes < 11 * 60) n++;
        if (weather != Weather.Sunny && n > 2) n--;
        // The better known a shop, the fuller it is.
        int rank = Keeper == null ? 1 : ShopGrowth.Rank(Keeper.Data);
        return Math.Min(n + rank / 2, rank >= 4 ? 5 : 4);
    }

    /// <summary>
    /// Somebody to come shopping: a neighbour from this village or the next, or now and then a traveller. Just as
    /// the farmer comes in it can't be anybody they've only now seen out in the street.
    /// </summary>
    ShopPerson? Pick(bool justNow = false)
    {
        var front = new Vector2(Shop!.DoorFront.X * 16 + 8, Shop.DoorFront.Y * 16 + 10);
        var free = _village.Where(a => !a.Data.KeepsShop && a.Stand == null && a.Data.Role != VillagerRole.Elder && a.InShop == null
                && _customers.All(c => c.Data.Id != a.Data.Id)
                && (a.Indoors || !justNow || Vector2.Distance(a.Pos, front) > 300))
            .OrderBy(a => Math.Abs(a.Home.X - Shop.X) * (0.5f + Rand(1))).ToList();
        if (free.Count > 0 && _rng.NextDouble() < 0.72) return Bring(free[0]);
        var names = _village.Select(a => a.Data.Name).Concat(_customers.Select(c => c.Data.Name)).ToHashSet();
        var traveller = VillagerDb.Traveller(_rng, _village.Select(a => a.Data.Village).Distinct().Where(v => v != Keeper!.Data.Village).ToList(), names);
        return new ShopPerson(traveller, Shop, false, Doorway);
    }

    ShopPerson Bring(VillagerActor a)
    {
        var p = new ShopPerson(a.Data, a.Home, false, Doorway);
        _twins[p] = a;
        a.GoShopping(Shop!);
        return p;
    }

    void SendOut(ShopPerson c, float delay)
    {
        if (_twins.Remove(c, out var a)) a.DoneShopping(delay);
    }

    /// <summary>Puts somebody who was here already straight at a spot, part of the way through their visit.</summary>
    void Settle(ShopPerson c)
    {
        _customers.Add(c);
        _all.Add(c);
        c.Errands = _rng.Next(2);
        if (FreeSpot(c, 0.55f) is not { } spot) return;
        c.Spot = spot;
        c.Pos = At(spot);
        c.Stay = Lasting(spot) * (0.3f + Rand(0.7f));
        if (spot.Kind == ShopSpotKind.Sit) c.Sit(spot);
        else c.Turn(spot.Dir);
    }

    // ───────────────────────── Getting about ─────────────────────────

    static Vector2 Doorway => new(ShopRooms.Width * 8, DoorEdge);

    /// <summary>Where somebody's feet are at a spot: right up to what they're looking at.</summary>
    static Vector2 At(ShopSpot s) => new(s.X * 16 + 8, s.Y * 16 + (s.Kind == ShopSpotKind.Sit ? 11 : 8));

    static bool AtCounter(ShopSpot s) =>
        s.Kind == ShopSpotKind.Browse && s.Y == ShopRooms.CounterRow + 1 && s.X >= ShopRooms.CounterX && s.X < ShopRooms.CounterX + ShopRooms.CounterW;

    float Lasting(ShopSpot s) => s.Kind == ShopSpotKind.Sit ? 26 + Rand(36) : 7 + Rand(9);

    /// <summary>The tiles the farmer and any friends in here are on.</summary>
    readonly HashSet<Point> _farmersAt = new();

    /// <summary>Where the farmer and any friends in here are, set each frame, so nobody walks up to stand or sit in the same spot.</summary>
    public void LeaveRoomFor(IEnumerable<Vector2> farmers)
    {
        _farmersAt.Clear();
        foreach (var f in farmers) _farmersAt.Add(new Point((int)MathF.Floor(f.X / 16), (int)MathF.Floor(f.Y / 16)));
    }

    bool Free(ShopSpot s, ShopPerson? but = null) =>
        _customers.All(c => c == but || c.Spot is not { } o || o.X != s.X || o.Y != s.Y) && !_farmersAt.Contains(new Point(s.X, s.Y));

    /// <summary>Whether somebody sits (or is about to sit) on the chair at a tile.</summary>
    public bool SeatTaken(Point t) => _customers.Any(c => c.Spot is { Kind: ShopSpotKind.Sit } s && s.X == t.X && s.Y == t.Y);

    /// <summary>A spot nobody has: a chair with the given chance (rather one opposite somebody), or else something to look at.</summary>
    ShopSpot? FreeSpot(ShopPerson c, float sitting)
    {
        var free = _plan.Spots.Where(s => s.Kind != ShopSpotKind.Work && Free(s, c) && !AtCounter(s) && !(c.Spot is { } now && now == s)).ToList();
        var chairs = free.Where(s => s.Kind == ShopSpotKind.Sit).ToList();
        if (chairs.Count > 0 && _rng.NextDouble() < sitting)
        {
            var opposite = chairs.Where(s => SeatTaken(new Point(s.X + (s.Dir == 3 ? 2 : -2), s.Y))).ToList();
            return Any(opposite.Count > 0 && _rng.NextDouble() < 0.7 ? opposite : chairs);
        }
        var look = free.Where(s => s.Kind == ShopSpotKind.Browse).ToList();
        return look.Count > 0 ? Any(look) : chairs.Count > 0 ? Any(chairs) : null;
    }

    bool Walkable(int x, int y) => Room!.InBounds(x, y) && y > ShopRooms.CounterRow && Room.CanStand(x, y, 0)
        && Room.ObjectAt(x, y).Item is not (ShopRooms.ChairRight or ShopRooms.ChairLeft);

    /// <summary>Sends somebody round the furniture to a tile, and then to the very spot. False if there's no way.</summary>
    bool Send(ShopPerson c, Point goal, Vector2 last)
    {
        c.GetUp();
        c.Way.Clear();
        var from = new Point((int)(c.Pos.X / 16), Math.Clamp((int)(c.Pos.Y / 16), ShopRooms.CounterRow + 1, ShopRooms.Height - 1));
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
                if (came.ContainsKey(q) || q != from && !Walkable(q.X, q.Y)) continue;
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

    static readonly Point[] Steps = { new(0, 1), new(1, 0), new(-1, 0), new(0, -1) };

    // ───────────────────────── Each frame ─────────────────────────

    public void Update(float dt, Vector2 farmer, bool farmerSits, int minutes, Weather weather)
    {
        if (Room == null || Keeper == null) return;
        foreach (var p in _all) p.Pass(dt);
        UpdateKeeper(dt, farmer, minutes);
        for (int i = _customers.Count - 1; i >= 0; i--) UpdateCustomer(_customers[i], dt, minutes);
        UpdateChat(dt, farmer, farmerSits);

        // Somebody new comes in when there's room for them.
        _nextT -= dt;
        if (_nextT <= 0)
        {
            _nextT = 10 + Rand(22);
            if (_customers.Count(c => !c.Leaving) < Wanted(minutes, weather) && Pick() is { } someone) ComeIn(someone);
        }
        foreach (var p in _all)
        {
            if (p.JustEmoted) Heard.Add(("voice", p.Pos, 0.2f, p));
            p.JustEmoted = false;
            if (p.Struck) Heard.Add((p.Job == ShopJob.Hammer ? "anvil" : "cleaver", p.Pos + new Vector2(0, 4), p.Job == ShopJob.Hammer ? 0.3f : 0.26f, p));
            p.Struck = false;
        }
    }

    // ───────────────────────── The keeper ─────────────────────────

    void UpdateKeeper(float dt, Vector2 farmer, int minutes)
    {
        var k = Keeper!;
        _behindT -= dt;
        if (k.Talking) _greetT = 0;
        if (_greetT > 0)
        {
            _greetT -= dt;
            if (_greetT <= 0)
            {
                k.LookAt(farmer);
                k.Say(minutes >= LastCall ? "Quick, we close at five!"
                    : k.Data.Hearts >= 3 && _rng.Next(2) == 0 ? "There you are, my friend!"
                    : Any(ShopRooms.Welcome), 2.6f);
                _workT = 3;
            }
        }
        if (k.Talking || k.Acting != Emote.None)
        {
            k.Job = ShopJob.None;
            return;
        }
        if (minutes >= LastCall && !_lastCall)
        {
            _lastCall = true;
            k.Say("We close at five!", 3);
        }

        // The farmer has come round to their side.
        if (farmer.Y < ShopRooms.CounterRow * 16 + 6)
        {
            k.Job = ShopJob.None;
            k.Walk(0);
            k.LookAt(farmer);
            _workT = 1.5f;
            _job = null;
            if (_behindT <= 0)
            {
                _behindT = 13 + Rand(6);
                k.Say(Any(ShopRooms.BehindCounter), 2.8f);
            }
            return;
        }

        // The farmer at the counter comes first, then whoever is waiting there, then work.
        bool farmerWaits = farmer.Y < ShopRooms.CounterRow * 16 + 44 && farmer.X > CounterLeft - 20 && farmer.X < CounterRight + 20;
        float? to = farmerWaits ? farmer.X : _customers.FirstOrDefault(c => c.Order is > 0 and < 4)?.Pos.X;
        if (to is { } x)
        {
            _job = null;
            _workT = 2;
            k.Job = ShopJob.None;
            x = Math.Clamp(x, CounterLeft, CounterRight);
            if (Math.Abs(k.Pos.X - x) > (k.Moving ? 1 : 7) || k.Pos.Y < ServeY - 0.5f)
            {
                k.Way.Clear();
                k.Way.Enqueue(new Vector2(x, ServeY));
            }
            if (k.Walk(dt)) k.Turn(0);
            return;
        }
        Work(k, dt);
    }

    /// <summary>From job to job behind the counter: something on a shelf, something in the oven, a blade on the anvil.</summary>
    void Work(ShopPerson k, float dt)
    {
        if (!k.Walk(dt)) return;
        _workT -= dt;
        if (_job is { } j)
        {
            k.Turn(j.Dir);
            bool strikes = j.Dir == 0 && Role is VillagerRole.Smith or VillagerRole.Butcher;
            if (strikes)
            {
                // Four or five blows, then a look at how it's coming along.
                k.Job = _workT % 5.5f > 1.6f ? Role == VillagerRole.Smith ? ShopJob.Hammer : ShopJob.Chop : ShopJob.None;
            }
            else k.Job = (_workT % 4.4f) switch { > 3.1f => ShopJob.Reach, > 2.3f => ShopJob.None, > 1.2f => ShopJob.Crouch, _ => ShopJob.None };
        }
        else
        {
            k.Job = ShopJob.None;
            k.Turn(0);
            _hawkT -= dt;
            if (_hawkT <= 0 && !k.Saying)
            {
                _hawkT = 14 + Rand(16);
                k.Say(Any(KeeperTalk(Role)), 2.6f);
            }
        }
        if (_workT > 0) return;

        // Next: back to the counter now and then, or on to another job.
        k.Job = ShopJob.None;
        var jobs = _plan.Spots.Where(s => s.Kind == ShopSpotKind.Work && !(_job is { } now && now == s)).ToList();
        if (jobs.Count == 0 || _job != null && _rng.NextDouble() < 0.45)
        {
            _job = null;
            _workT = 5 + Rand(6);
            k.Way.Enqueue(new Vector2(CounterLeft + 16 + Rand(CounterRight - CounterLeft - 32), ServeY));
            return;
        }
        var job = Any(jobs);
        _job = job;
        _workT = 7 + Rand(8);
        k.Way.Enqueue(new Vector2(job.X * 16 + 8, job.Dir == 1 ? ReachY : ServeY));
    }

    /// <summary>For screenshots: straight to the job there's most to see of (the anvil, the chopping block, the oven).</summary>
    public void DevWork()
    {
        var jobs = _plan.Spots.Where(s => s.Kind == ShopSpotKind.Work).OrderBy(s => s.Dir).ToList();
        if (Keeper == null || jobs.Count == 0) return;
        _job = jobs[0];
        Keeper.Way.Clear();
        Keeper.Pos = new Vector2(jobs[0].X * 16 + 8, jobs[0].Dir == 1 ? ReachY : ServeY);
        _workT = 60;
    }

    // ───────────────────────── Customers ─────────────────────────

    /// <summary>In at the door, with the bell over it ringing.</summary>
    void ComeIn(ShopPerson c)
    {
        if (FreeSpot(c, 0.3f) is not { } spot || !Go(c, spot)) return;
        _customers.Add(c);
        _all.Add(c);
        c.Errands = 1 + _rng.Next(2);
        Heard.Add(("shopbell", Doorway, 0.3f, null));
    }

    bool Go(ShopPerson c, ShopSpot spot)
    {
        if (!Send(c, new Point(spot.X, spot.Y), At(spot))) return false;
        c.Spot = spot;
        c.Stay = Lasting(spot);
        return true;
    }

    void Leave(ShopPerson c)
    {
        c.Leaving = true;
        c.Spot = null;
        Send(c, new Point(ShopRooms.Width / 2, ShopRooms.Height - 1), Doorway + new Vector2(0, 1));
    }

    void UpdateCustomer(ShopPerson c, float dt, int minutes)
    {
        if (c.Talking || c.Acting != Emote.None) return;
        if (!c.Walk(dt)) return;
        if (c.Leaving)
        {
            _customers.Remove(c);
            _all.Remove(c);
            Heard.Add(("shopbell", Doorway, 0.22f, null));
            SendOut(c, 0.5f);
            return;
        }
        if (minutes >= VillagerDb.ShopCloses - 8)
        {
            Leave(c);
            return;
        }
        if (c.Spot is { } spot)
        {
            if (spot.Kind == ShopSpotKind.Sit)
            {
                // The farmer may have been quicker, or a friend (who has other customers in their own game) sits down just here.
                if (_farmersAt.Contains(new Point(spot.X, spot.Y)))
                {
                    if (c.Seated) c.Say("Here, have my chair!", 2.2f);
                    Next(c);
                    return;
                }
                if (!c.Seated) c.Sit(spot);
            }
            c.Turn(spot.Dir);
            if (AtCounter(spot) && c.Order > 0)
            {
                Serve(c, dt);
                return;
            }
        }
        c.MumbleT -= dt;
        if (c.MumbleT <= 0)
        {
            c.MumbleT = 7 + Rand(10);
            if (!c.Saying && !c.Seated && _rng.NextDouble() < 0.5) c.Say(Any(Mumbles(Role)), 2.2f);
        }
        c.Stay -= dt;
        if (c.Stay <= 0) Next(c);
    }

    /// <summary>What a customer does next: something else to look at, then the counter, then out (or, with what they bought, to a table).</summary>
    void Next(ShopPerson c)
    {
        if (c.Errands-- > 0 && FreeSpot(c, c.Served ? 1 : 0.35f) is { } spot && Go(c, spot)) return;
        if (!c.Served)
        {
            var counter = _plan.Spots.Where(s => AtCounter(s) && Free(s, c)).ToList();
            if (counter.Count > 0 && Go(c, Any(counter)))
            {
                c.Order = 1;
                c.OrderT = 0;
                return;
            }
        }
        Leave(c);
    }

    /// <summary>Buying something: they wait for the keeper, ask, are handed it, pay and say thank you.</summary>
    void Serve(ShopPerson c, float dt)
    {
        var k = Keeper!;
        bool here = Math.Abs(k.Pos.X - Math.Clamp(c.Pos.X, CounterLeft, CounterRight)) < 8 && k.Pos.Y > ServeY - 2 && !k.Moving && !k.Talking;
        c.OrderT += dt;
        switch (c.Order)
        {
            case 1 when here && c.OrderT > 0.4f:
                c.Say(Any(Orders(Role)), 2.2f);
                (c.Order, c.OrderT) = (2, 0);
                break;
            case 1 when c.OrderT > 18:
                // (The farmer has the keeper to themselves.)
                c.Say("I'll come back later.", 2.2f);
                (c.Order, c.Served, c.Stay) = (0, true, 2.2f);
                break;
            case 2 when c.OrderT > 2.1f:
                if (here)
                {
                    k.Say(Any(Replies), 2);
                    k.Job = ShopJob.Reach;
                }
                (c.Order, c.OrderT) = (3, 0);
                break;
            case 3 when c.OrderT > 1.9f:
                Heard.Add(("coin", c.Pos, 0.25f, null));
                c.Say(Any(Thanks), 1.8f);
                (c.Order, c.OrderT) = (4, 0);
                break;
            case 4 when c.OrderT > 1.7f:
                (c.Order, c.Served, c.Stay) = (0, true, 0);
                if (_rng.NextDouble() < 0.4) c.Errands = 1; // time for a sit down
                break;
        }
    }

    // ───────────────────────── Table talk ─────────────────────────

    /// <summary>Two people at a table have things to say to each other, and to the farmer sitting down with them.</summary>
    void UpdateChat(float dt, Vector2 farmer, bool farmerSits)
    {
        if (_reply is { } r)
        {
            _reply = r with { In = r.In - dt };
            if (r.In - dt <= 0)
            {
                if (_customers.Contains(r.Who) && r.Who.Seated && !r.Who.Talking) r.Who.Say(r.Words, 2.4f);
                _reply = null;
            }
        }
        _chatT -= dt;
        if (_chatT > 0) return;
        _chatT = 5 + Rand(6);
        var seated = _customers.Where(c => c.Seated && !c.Talking && !c.Saying).ToList();
        if (seated.Count == 0) return;
        var a = Any(seated);
        var across = a.Pos + new Vector2(a.Spot is { Dir: 3 } ? 32 : -32, 0);
        if (seated.FirstOrDefault(b => b != a && Vector2.Distance(b.Pos, across) < 6) is { } other)
        {
            var (say, answer) = Any(TableTalk);
            a.Say(say, 2.4f);
            _reply = (other, answer, 2.1f);
        }
        else if (farmerSits && Vector2.Distance(farmer, across) < 10) a.Say(Any(ToFarmer), 2.8f);
        else if (_rng.NextDouble() < 0.4) a.Say(Any(Alone), 2);
    }

    /// <summary>The farmer has sat down at somebody's table.</summary>
    public void FarmerSat(Vector2 at)
    {
        if (_customers.FirstOrDefault(c => c.Seated && Math.Abs(c.Pos.Y - at.Y) < 8 && Math.Abs(c.Pos.X - at.X) is > 20 and < 40) is not { } mate) return;
        mate.Say(Any(Company), 2.6f);
        _chatT = 6;
    }

    // ───────────────────────── Words ─────────────────────────

    static readonly string[] Replies = { "Coming right up!", "Here you are.", "Good choice!", "There you go!", "One moment.", "The last one!" };
    static readonly string[] Thanks = { "Thank you!", "Perfect!", "Lovely.", "Just right!", "See you tomorrow!" };
    static readonly string[] Company = { "Sit down, sit down!", "This seat's free.", "Oh, company!", "Pull up a chair!" };
    static readonly string[] ToFarmer = { "How are the crops?", "You've earned a rest.", "Nice in here, isn't it?", "What did you buy?", "Lovely day out there." };
    static readonly string[] Alone = { "♪", "...", "Ahh.", "Five more minutes." };

    static readonly (string, string)[] TableTalk =
    {
        ("And then it rained!", "No!"), ("Try a bit of mine.", "Ooh, don't mind if I do."), ("Did you hear about the goat?", "Which goat?"),
        ("Nice and warm in here.", "Isn't it?"), ("Same time tomorrow?", "Of course."), ("Who's minding your house?", "The cat."),
        ("My knee says rain.", "Your knee always does."), ("Is that a new hat?", "You noticed!"), ("I saw a fox last night.", "Was it wearing socks?"),
        ("Guess how old I am.", "I'd rather not."), ("The bridge creaks.", "It has always creaked."), ("Another cup?", "Go on, then."),
    };

    static string[] Mumbles(VillagerRole r) => r switch
    {
        VillagerRole.Baker => new[] { "Mmm...", "Smell that!", "One of each?", "Is that cinnamon?" },
        VillagerRole.Smith => new[] { "Sharp!", "Heavy...", "Hmm.", "Now that's a sword." },
        VillagerRole.Florist => new[] { "So pretty!", "Ah-choo!", "Which one...", "♥" },
        VillagerRole.Fisher => new[] { "Hmm.", "That's a big one.", "Is it looking at me?", "Smells of the lake." },
        VillagerRole.Butcher => new[] { "Hmm...", "Stew tonight.", "That one. No, that one.", "Yum." },
        VillagerRole.Seeds => new[] { "Carrots or beets?", "Hmm...", "So red!", "Smells of earth." },
        _ => new[] { "I need one of these.", "What does this do?", "Hmm...", "♪" },
    };

    static string[] Orders(VillagerRole r) => r switch
    {
        VillagerRole.Baker => new[] { "Two buns, please!", "A loaf, please.", "What's still warm?", "That big one!" },
        VillagerRole.Smith => new[] { "Is my hinge done?", "Ten nails, please.", "Can you sharpen this?" },
        VillagerRole.Florist => new[] { "The yellow ones!", "A small bunch, please.", "It's for my sister." },
        VillagerRole.Fisher => new[] { "A box of hooks, please.", "What's biting?", "Two trout, please." },
        VillagerRole.Butcher => new[] { "Six sausages, please!", "A bone for the dog?", "Something for a stew." },
        VillagerRole.Seeds => new[] { "Ten potatoes, please!", "Which one is the sweetest?", "Sunflowers, please." },
        _ => new[] { "Some string, please.", "Have you got soap?", "A candle, please." },
    };

    static string[] KeeperTalk(VillagerRole r) => r switch
    {
        VillagerRole.Baker => new[] { "Fresh out of the oven!", "Careful, it's hot!", "Buns! Warm buns!", "♪" },
        VillagerRole.Smith => new[] { "Stand clear!", "It's all in the wrist.", "Nearly there...", "Hot work, this." },
        VillagerRole.Florist => new[] { "Drink up, my dears.", "Smell this one!", "♪", "Mind the thorns." },
        VillagerRole.Fisher => new[] { "Caught this morning!", "They're biting today.", "New hooks in!", "Quiet by the lake." },
        VillagerRole.Butcher => new[] { "Sausages! Fresh sausages!", "Nice cut, this.", "Who's next?", "♪" },
        VillagerRole.Seeds => new[] { "Grow, little ones.", "Picked this morning!", "Free earth on every potato!", "♪" },
        _ => new[] { "It's here somewhere...", "Everything has a price!", "Now where did I put it?", "♪" },
    };
}
