using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A villager out and about: leaves home in the morning, potters around the village, stops to
/// chat, pops into the shops, and goes back indoors in the evening. Rainy days keep most people in,
/// and shopkeepers are in their shops while those are open (see <see cref="ShopFolk"/>).
/// </summary>
public class VillagerActor : IActor
{
    /// <summary>Squash and stretch: breathing, steps, hops and hits.</summary>
    readonly Bounce _bounce = new(Random.Shared.Next(100));
    public readonly Villager Data;
    public readonly Building Home;
    public readonly Appearance Look;
    public Vector2 Pos;
    public bool Indoors { get; protected set; } = true;
    /// <summary>Set when they hum or say something to themselves; the scene plays a word of their voice.</summary>
    public bool JustEmoted;

    Vector2 _target;
    protected float _wait, _anim, _talk;
    float _emoteT, _emoteLen = 2.2f, _callT;
    protected int _dir;
    protected bool _moving;
    bool _goingHome;
    string? _emote;
    protected readonly Random _rng;
    readonly int _outAt, _inAt;

    /// <summary>The market stand, for Tobiah, who sits on the stool beside it all day.</summary>
    public readonly Building? Stand;

    /// <summary>Where the farmer is, set by the scene each frame: Tobiah calls out when they come by.</summary>
    public Vector2? Farmer;

    // Shopping: the shop they're on their way to, the one they're in and for how long, and (for someone
    // from another village) walking home along the road afterwards.
    Building? _trip, _in;
    float _tripT, _inFor;
    bool _roadHome, _viaDoor;

    // Whose door they're walking about near just now (their own, or the last shop they were in), and how
    // many more turns they take there before they go home.
    Building _around;
    int _strolls;

    /// <summary>The shops of their village, where they pop in now and then (set by the scene).</summary>
    public IReadOnlyList<Building> Shops = Array.Empty<Building>();

    /// <summary>The door they've just gone in or come out of, for the scene to swing; the scene clears it.</summary>
    public Building? UsedDoor;

    /// <summary>The shop they're in just now, if any.</summary>
    public Building? InShop => _in;

    public VillagerActor(Villager data, Building home, Building? stand = null)
    {
        Data = data;
        Home = home;
        Stand = data.KeepsStand ? stand : null;
        Look = VillagerDb.LookOf(data);
        _rng = new Random(data.Id * 97 + 13);
        _outAt = 7 * 60 + 30 + _rng.Next(0, 90);
        _inAt = 18 * 60 + _rng.Next(0, 120);
        if (data.KeepsStand) (_outAt, _inAt) = (VillagerDb.StandOpens - 20, VillagerDb.StandCloses);
        // (Somebody passing through goes in at one of the shops for the last time before it shuts.)
        if (data.Passing) (_outAt, _inAt) = (VillagerDb.ShopOpens + 10 + _rng.Next(0, 90), VillagerDb.ShopCloses - 80 + _rng.Next(0, 60));
        // (Those who can be courted keep the hours at which they're at home to visitors.)
        switch (data.Folk)
        {
            case "marigold": _inAt = 18 * 60; break;
            case "hanne": _inAt = 17 * 60 + 25; break;
            case "ilse": (_outAt, _inAt) = (18 * 60, 23 * 60 + 30); break;
            case "vesna": (_outAt, _inAt) = (10 * 60, 18 * 60 + 55); break;
        }
        _around = home;
        var door = home.DoorFront;
        Pos = _target = new Vector2(door.X * 16 + 8, door.Y * 16 + 10);
    }

    public virtual float SortY => Pos.Y;
    public bool Visible => !Indoors;
    public bool Moving => _moving;

    /// <summary>At the market stand, open for business.</summary>
    public bool AtCounter { get; private set; }

    /// <summary>Sitting on the stool by the market stand (or, in a shop, on a chair).</summary>
    public virtual bool Sitting => AtCounter && Stand != null;

    /// <summary>Where Tobiah sits: the stool beside the market stand.</summary>
    public Vector2 CounterPos => Stand is { } st ? new Vector2(st.X * 16 + Sprites.StandSeat.X, (st.Y + st.H) * 16 + 1) : FrontOf(Home);

    /// <summary>Just outside a building's door.</summary>
    static Vector2 FrontOf(Building b) => new(b.DoorFront.X * 16 + 8, b.DoorFront.Y * 16 + 10);

    static readonly string[] Calls =
    {
        "Anything to sell?", "Fresh from the farm?", "Fair coin here!", "Got crops for me?", "Eggs? Milk? Turnips?", "Morning, neighbour!",
    };

    /// <summary>Close enough to talk to.</summary>
    public virtual bool Near(Vector2 p, float reach) => !Indoors && Vector2.Distance(Pos - new Vector2(0, 8), p) < reach;

    /// <summary>Into a shop, out of sight, for so many seconds (or until told to come out).</summary>
    public void GoShopping(Building shop, float seconds = float.MaxValue)
    {
        (_in, _inFor, _trip, _roadHome) = (shop, seconds, null, false);
        Indoors = true;
    }

    /// <summary>Done in the shop: out of its door in a moment.</summary>
    public void DoneShopping(float delay)
    {
        if (_in != null) _inFor = Math.Min(_inFor, delay);
    }

    /// <summary>Straight inside, at home (a shopkeeper whose shop somebody has just walked into).</summary>
    public void GoInside()
    {
        (_in, _trip, _roadHome, _goingHome) = (null, null, false, false);
        _around = Home;
        Indoors = true;
        Pos = _target = FrontOf(Home);
    }

    /// <summary>Steps out of the door right away (for test runs).</summary>
    public void ComeOut()
    {
        Indoors = false;
        _wait = 1;
    }

    /// <summary>For test runs: straight to work if it's working hours (a shopkeeper into the shop, Tobiah onto his stool), or else out of the door.</summary>
    public void SnapToWork(int minutes)
    {
        bool working = VillagerDb.AtWork(Data, minutes);
        if (working && Data.KeepsShop)
        {
            GoInside();
            return;
        }
        ComeOut();
        if (!working || Stand == null) return;
        Pos = _target = CounterPos;
        AtCounter = true;
        _dir = 0;
    }

    /// <summary>Turns to look at a spot.</summary>
    protected virtual void Face(Vector2 at)
    {
        var d = at - Pos;
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
    }

    /// <summary>Turns to face the farmer and stays put for a while.</summary>
    public void Chat(Vector2 farmer)
    {
        _talk = 4f;
        Face(farmer);
        _moving = false;
    }

    Play.Emote _act;
    float _actT = -1;

    /// <summary>The emote they're acting out (a high five, or joining in with the farmer's), or None; and seconds into it.</summary>
    public Play.Emote Acting => _actT >= 0 ? _act : Play.Emote.None;
    public float ActT => _actT;

    /// <summary>Turns to <paramref name="toward"/> and acts out an emote, standing still meanwhile.</summary>
    public void Act(Play.Emote e, Vector2 toward, float delay = 0)
    {
        if (Indoors || Sitting) return;
        Face(toward);
        _moving = false;
        _act = e;
        _actT = delay > 0 ? -1 : 0;
        _actDelay = delay;
        _wait = Math.Max(_wait, delay + Math.Min(Emotes.Get(e).Length, 4f) + 0.4f);
    }

    float _actDelay;

    // ───────────────────────── Led by the scene ─────────────────────────

    /// <summary>On a walk with the farmer, or in a race: where they go is up to that, and not to them.</summary>
    public bool Led { get; private set; }

    /// <summary>They've turned to the farmer to talk.</summary>
    public bool Chatting => _talk > 0;

    /// <summary>A place they've something to do at just now, which way they stand there, and whether they've got there.</summary>
    public Vector2? Post;
    public int PostDir;
    public bool AtPost { get; private set; }

    /// <summary>Playing the fiddle.</summary>
    public bool Fiddling;

    public void Lead()
    {
        Led = true;
        Indoors = AtCounter = AtPost = Fiddling = false;
        (_in, _trip, _roadHome, _goingHome, _viaDoor, _talk) = (null, null, false, false, false, 0);
        Post = null;
    }

    /// <summary>A step to a spot. (<paramref name="legs"/>: how fast their feet go.)</summary>
    public void LedTo(Vector2 at, float dt, float legs = 1)
    {
        var d = at - Pos;
        _moving = d.LengthSquared() > 0.0004f;
        if (_moving) _dir = Math.Abs(d.X) >= Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _anim += dt * (Math.Max(legs, d.Length() / Math.Max(dt, 0.001f) / 60) - 1);
        Pos = at;
    }

    /// <summary>Standing, and looking at something if there's anything to look at.</summary>
    public void LedStand(Vector2? at)
    {
        _moving = false;
        if (at is { } a && Acting == Play.Emote.None) Face(a);
    }

    /// <summary>They go their own way again; from far off that's down the road, and home once out of sight.</summary>
    public void LetGo()
    {
        if (!Led) return;
        Led = false;
        _moving = false;
        _target = Pos;
        _around = Home;
        _wait = 3.5f;
        _strolls = 1;
        _roadHome = Math.Abs(Home.DoorFront.X * 16 + 8 - Pos.X) > 26 * 16;
    }

    // What they're saying in whole sentences, and for how much longer.
    List<string>? _tell;
    int _tellLen;
    float _tellT, _tellFor;

    public bool Telling => _tell != null;

    /// <summary>Says a sentence or two in a bubble big enough for it (see <see cref="DrawWords"/>).</summary>
    public void Tell(string words)
    {
        _tell = Gfx.Font.Wrap(words, 150);
        _tellLen = words.Length;
        (_tellT, _tellFor) = (0, 2.4f + words.Length * 0.055f);
        _emote = null;
    }

    public void DrawWords(SpriteBatch sb, Vector2 cam)
    {
        if (_tell is not { } rows || Indoors) return;
        var f = Gfx.Font;
        float a = Math.Clamp(Math.Min(_tellT * 6, (_tellFor - _tellT) * 3), 0, 1);
        int w = rows.Max(r => f.Measure(r)) + 14, h = rows.Count * 10 + 9;
        int x = Math.Clamp((int)MathF.Round(Pos.X - cam.X) - w / 2, 3, Math.Max(3, HighmeadowGame.ViewW - w - 3)), feet = (int)MathF.Round(Pos.X - cam.X);
        int y = Math.Max(3, (int)MathF.Round(Pos.Y - cam.Y) - Sprites.FarmerH - 11 - h);
        Color ink = Hex(0x4A2E1A) * a, paper = Hex(0xFFF6DE) * a;
        sb.Fill(new Rectangle(x + 1, y + 2, w, h), Color.Black * (0.2f * a));
        sb.Fill(new Rectangle(x + 1, y, w - 2, h), ink);
        sb.Fill(new Rectangle(x, y + 1, w, h - 2), ink);
        sb.Fill(new Rectangle(x + 1, y + 1, w - 2, h - 2), paper);
        int tail = Math.Clamp(feet, x + 6, x + w - 7);
        sb.Fill(new Rectangle(tail - 2, y + h - 1, 5, 2), ink);
        sb.Fill(new Rectangle(tail - 1, y + h - 2, 3, 3), paper);
        sb.Fill(new Rectangle(tail - 1, y + h + 1, 3, 1), ink);
        sb.Fill(new Rectangle(tail, y + h + 2, 1, 1), ink);
        int left = (int)(_tellT * 48);
        for (int i = 0; i < rows.Count && left > 0; i++)
        {
            f.Draw(sb, left >= rows[i].Length ? rows[i] : rows[i][..left], new Vector2(x + 7, y + 5 + i * 10), Gfx.TextDark * a);
            left -= rows[i].Length + 1;
        }
    }

    /// <summary>The passing of time for what they act out and say.</summary>
    protected void Tick(float dt)
    {
        _anim += dt;
        if (_act != Play.Emote.None)
        {
            if (_actDelay > 0) { _actDelay -= dt; if (_actDelay <= 0) _actT = 0; }
            else if (_actT >= 0)
            {
                _actT += dt;
                if (_actT > Math.Min(Emotes.Get(_act).Length, 4f)) { _actT = -1; _act = Play.Emote.None; }
            }
        }
        _emoteT -= dt;
        _callT -= dt;
        if (_emoteT <= 0) _emote = null;
        if (_tell != null && (_tellT += dt) > _tellFor) _tell = null;
    }

    public void Update(float dt, World w, int minutes, Weather weather)
    {
        Tick(dt);
        if (Led)
        {
            _talk = Math.Max(0, _talk - dt);
            return;
        }
        bool rainyDay = weather != Weather.Sunny && Data.Id % 3 != 0 && !Courting.IsOne(Data); // only the hardy go out in the rain
        int outAt = rainyDay ? 10 * 60 + Data.Id % 3 * 40 : _outAt;
        int inAt = rainyDay ? 15 * 60 : _inAt;
        // A shopkeeper is in the shop from opening to closing time; Tobiah keeps the stand's longer hours, rain or shine.
        bool standHours = Stand != null && VillagerDb.AtWork(Data, minutes);
        bool outTime = (minutes >= outAt && minutes < inAt || standHours) && !(Data.KeepsShop && VillagerDb.ShopOpen(minutes));
        var doorPos = FrontOf(Home);
        if (!standHours) AtCounter = false;

        if (_in is { } shop)
        {
            _inFor -= dt;
            if (_inFor > 0) return;
            // Out of the shop again, and a few steps into the street.
            _in = null;
            if (!outTime)
            {
                Pos = doorPos;
                return;
            }
            Indoors = false;
            _goingHome = false;
            UsedDoor = shop;
            Pos = FrontOf(shop);
            _target = Pos + new Vector2(_rng.Next(-30, 31), 14 + _rng.Next(12));
            _dir = 0;
            _wait = 0;
            _around = shop;
            _strolls = 1 + _rng.Next(2);
            _roadHome = !Data.Passing && Math.Abs(Home.X - shop.X) > 40;
            return;
        }

        if (Indoors)
        {
            if (!outTime) return;
            Indoors = false;
            _goingHome = false;
            UsedDoor = Home;
            Pos = doorPos;
            _dir = 0;
            _wait = 0.8f;
            return;
        }
        if (_talk > 0)
        {
            _talk -= dt;
            _moving = false;
            return;
        }
        if (_roadHome)
        {
            // A visitor from another village sets off down the road, and is home once out of sight.
            if (Farmer is not { } near || Math.Abs(near.X - Pos.X) > 330 || Math.Abs(Home.X * 16 - Pos.X) < 30)
            {
                GoInside();
                return;
            }
            if (Vector2.Distance(_target, Pos) < 2) _target = Leg(doorPos, w) is var leg && Math.Abs(leg.X - Pos.X) > 60 ? Pos + new Vector2(Math.Sign(leg.X - Pos.X) * 60, leg.Y - Pos.Y) : leg;
        }
        else if (!outTime && !_goingHome)
        {
            _goingHome = true;
            _trip = null;
            _target = doorPos;
            _wait = 0;
        }
        if (_trip != null)
        {
            _tripT += dt;
            if (_tripT > 60 || _trip != Home && !VillagerDb.ShopOpen(minutes)) _trip = null;
            else _target = _viaDoor ? FrontOf(_around) : Leg(FrontOf(_trip), w);
        }
        if (standHours)
        {
            _goingHome = false;
            var spot = CounterPos;
            if (Vector2.Distance(Pos, spot) < 2)
            {
                // On the stool, facing the street, now and then humming.
                AtCounter = true;
                _moving = false;
                _dir = 0;
                Pos = spot;
                // Tobiah calls out to the farmer coming by.
                if (Farmer is { } f && _callT <= 0 && Vector2.Distance(f, Pos) < 72)
                {
                    _callT = 22 + (float)_rng.NextDouble() * 12;
                    Emote(Calls[_rng.Next(Calls.Length)], 3.4f);
                    _wait = Math.Max(_wait, 5);
                }
                _wait -= dt;
                if (_wait <= 0)
                {
                    _wait = 6 + (float)_rng.NextDouble() * 10;
                    if (_rng.NextDouble() < 0.35) Emote(_rng.Next(3) switch { 0 => "♪", 1 => "...", _ => "!" });
                }
                return;
            }
            _target = Leg(spot, w);
            _wait = 0;
        }
        else if (_goingHome && ByRoad) _target = Leg(doorPos, w);
        else if (Post is { } post && !_goingHome && !_roadHome)
        {
            AtPost = Vector2.Distance(Pos, post) < 2;
            _trip = null;
            _wait = 0;
            if (AtPost)
            {
                Pos = post;
                _moving = false;
                if (Acting == Play.Emote.None) _dir = PostDir;
                return;
            }
            _target = Leg(post, w);
        }
        if (Post == null) AtPost = false;
        if (_wait > 0)
        {
            _wait -= dt;
            _moving = false;
            if (_wait <= 0 && !_goingHome && !_roadHome) PickTarget(w, minutes);
            return;
        }

        var d = _target - Pos;
        if (d.Length() < 2)
        {
            if (_goingHome)
            {
                // (A walk home by the road is in stretches: only the last one ends at their door.)
                if (!ByRoad || Vector2.Distance(Pos, doorPos) < 3)
                {
                    Indoors = true;
                    UsedDoor = Home;
                }
                return;
            }
            if (_roadHome) return;
            if (_trip is { } there)
            {
                // At the shop's door (or at the end of one stretch of the way to it).
                if (_viaDoor) { _viaDoor = false; return; }
                if (Vector2.Distance(Pos, FrontOf(there)) > 3) return;
                if (there == Home && !Data.Passing)
                {
                    // Back among the neighbours.
                    (_around, _trip) = (Home, null);
                    _wait = 1 + (float)_rng.NextDouble() * 4;
                    return;
                }
                UsedDoor = there;
                GoShopping(there, 25 + (float)_rng.NextDouble() * 60);
                return;
            }
            _wait = 2 + (float)_rng.NextDouble() * 6;
            if (_rng.NextDouble() < 0.25) Emote(_rng.Next(4) switch { 0 => "♪", 1 => "...", 2 => "♣", _ => "!" });
            return;
        }
        d.Normalize();
        float speed = _goingHome ? 30 : Post != null ? 36 : 22;
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X * speed * dt, d.Y * speed * dt);
        if (Vector2.Distance(before, Pos) < 0.01f)
        {
            // Stuck on something: home is always reachable by just appearing at the door.
            if (_goingHome) Indoors = true;
            else if (_roadHome) GoInside();
            else _wait = 0.5f;
            _trip = null;
        }
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _moving = true;
    }

    /// <summary>
    /// The next stretch of a walk between two doors (or Tobiah's, from his home behind the shops to the
    /// stand): down to the road, along it, then up to the goal, so nobody walks into a shop's back wall.
    /// </summary>
    Vector2 Leg(Vector2 goal, World w)
    {
        int road = w.Layout.RoadAt((int)(Pos.X / 16));
        float roadY = road * 16 + 8;
        bool lined = Math.Abs(Pos.X - goal.X) < 4;
        if (lined) return goal;
        if (Pos.Y < roadY - 4) return new Vector2(Pos.X, roadY);
        return new Vector2(goal.X, roadY);
    }

    /// <summary>Stops to wave back at the farmer.</summary>
    public void Greet(Vector2 farmer)
    {
        Face(farmer);
        _moving = false;
        _wait = Math.Max(_wait, 1.8f);
        Emote(_rng.Next(3) switch { 0 => Bonds.CanLove(Data) ? "♥" : "♣", 1 => "♪", _ => "!" });
    }

    /// <summary>Says a word or two in a bubble over their head.</summary>
    public void Say(string words, float seconds = 2.2f) => Emote(words, seconds);

    /// <summary>Whatever they were saying, to themselves or over their head to the farmer, they stop.</summary>
    public void Hush()
    {
        _emoteT = Math.Min(_emoteT, 0.1f);
        _tellFor = Math.Min(_tellFor, _tellT + 0.2f);
    }

    /// <summary>Whether there's a bubble over their head just now.</summary>
    public bool Saying => _emote != null;

    void Emote(string e, float seconds = 2.2f)
    {
        _emote = e;
        _emoteT = _emoteLen = seconds;
        JustEmoted = true;
    }

    void PickTarget(World w, int minutes)
    {
        // Now and then they've something to buy. (Somebody passing through has come for nothing else.)
        if (!Data.KeepsShop && Stand == null && minutes < VillagerDb.ShopCloses - 40 && VillagerDb.ShopOpen(minutes) && _rng.NextDouble() < (Data.Passing ? 0.5 : 0.22)
            && Shops.Where(s => s != _around).ToList() is { Count: > 0 } others)
        {
            SetOff(others[_rng.Next(others.Count)]);
            return;
        }
        if (_around != Home && !Data.Passing && _strolls-- <= 0)
        {
            SetOff(Home);
            return;
        }
        var door = _around.DoorFront;
        for (int i = 0; i < 20; i++)
        {
            int tx = door.X + _rng.Next(-9, 10), ty = door.Y + _rng.Next(-1, 6);
            if (!w.CanStand(tx, ty, 0) || w.LevelAt(tx, ty) != 0 || w.GroundAt(tx, ty) is Ground.Tilled or Ground.Stairs or Ground.Water) continue;
            _target = new Vector2(tx * 16 + 8, ty * 16 + 10);
            return;
        }
        _wait = 1;
    }

    /// <summary>Off to a shop or back home, by way of the door they're near, where the path down to the road starts.</summary>
    void SetOff(Building to)
    {
        (_trip, _tripT, _viaDoor) = (to, 0, true);
    }

    /// <summary>Whether the way home is along the road (Tobiah from his stand, or anyone from a shop) rather than just a few steps.</summary>
    bool ByRoad => Stand != null || _around != Home;

    /// <summary>The frame of their walk, or standing still.</summary>
    protected int WalkFrame => _moving ? 1 + (int)(_anim * 7) % 2 : 0;

    public virtual void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Indoors) return;
        // (Tobiah is up on the stool, whose own shadow is drawn with the stand.)
        DrawFigure(sb, cam, Sitting ? Sprites.PoseSit : WalkFrame, Sitting ? 4 : 0, 1);
    }

    /// <summary>The fiddle under her chin and the bow going back and forth over it, and what comes out of it.</summary>
    void DrawFiddle(SpriteBatch sb, Vector2 feet, float alpha)
    {
        Emotes.DrawFiddle(sb, feet, 0, _anim, alpha);
        Emotes.DrawOver(sb, Play.Emote.Guitar, _anim % 60, new Vector2(feet.X, feet.Y + 1 - Sprites.FarmerH + 4), _dir, Data.Id);
    }

    /// <summary>Them in a frame of their sheet, lift pixels up off their feet (0: on the ground, with a shadow), and whatever they're saying.</summary>
    protected void DrawFigure(SpriteBatch sb, Vector2 cam, int frame, int lift, float alpha)
    {
        if (Acting != Play.Emote.None && !_moving) frame = Emotes.FrameOf(_act, _actT) is int ef and > 0 ? ef : frame;
        else if (Fiddling) frame = Sprites.PoseHold;
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        if (lift == 0)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 5), Color.Black * (0.3f * alpha));
            Sun.Smudge(sb, feet, 10, 26, alpha);
        }
        else feet.Y -= lift;
        var fx = _dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        _bounce.Step(Pos);
        var hop = Acting != Play.Emote.None ? Emotes.Offset(_act, _actT) : Vector2.Zero;
        _bounce.Draw(sb, Sprites.FarmerSheet(Look), new Vector2(MathF.Round(feet.X + hop.X), MathF.Round(feet.Y + hop.Y) + 1), Sprites.FarmerFrame(_dir, frame),
            new Vector2(Sprites.FarmerW / 2f, Sprites.FarmerH), Color.White * alpha, fx);
        if (Fiddling && Acting == Play.Emote.None) DrawFiddle(sb, feet, alpha);
        if (Acting != Play.Emote.None) Emotes.DrawOver(sb, _act, _actT, new Vector2(feet.X + hop.X, feet.Y + hop.Y + 1 - Sprites.FarmerH + 4), _dir, Data.Id);
        if (_emote != null && !WorldRenderer.Mirroring)
        {
            float rise = MathF.Min(1, (_emoteLen - _emoteT) * 4) * MathF.Min(1, _emoteT * 3);
            var at = new Vector2(feet.X, feet.Y - Sprites.FarmerH - 6 - rise * 3);
            int w = Gfx.Font.Measure(_emote) + 6;
            var r = new Rectangle((int)at.X - w / 2, (int)at.Y - 10, w, 11);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0xFFF3D6) * rise);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0xFFF3D6) * rise);
            Gfx.Font.Draw(sb, _emote, new Vector2(r.X + 3, r.Y + 2), (_emote == "♥" ? Hex(0xD9502F) : _emote == "♣" ? Hex(0x3F8F2E) : Hex(0x3A2A22)) * rise);
        }
    }
}
