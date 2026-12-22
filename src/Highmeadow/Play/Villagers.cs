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
    }

    public void Update(float dt, World w, int minutes, Weather weather)
    {
        Tick(dt);
        bool rainyDay = weather != Weather.Sunny && Data.Id % 3 != 0; // only the hardy go out in the rain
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
            if (_rng.NextDouble() < 0.25) Emote(_rng.Next(4) switch { 0 => "♪", 1 => "...", 2 => "♥", _ => "!" });
            return;
        }
        d.Normalize();
        float speed = _goingHome ? 30 : 22;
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
        Emote(_rng.Next(3) switch { 0 => "♥", 1 => "♪", _ => "!" });
    }

    /// <summary>Says a word or two in a bubble over their head.</summary>
    public void Say(string words, float seconds = 2.2f) => Emote(words, seconds);

    /// <summary>Whatever they were saying to themselves, they stop.</summary>
    public void Hush() => _emoteT = Math.Min(_emoteT, 0.1f);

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

    /// <summary>Them in a frame of their sheet, lift pixels up off their feet (0: on the ground, with a shadow), and whatever they're saying.</summary>
    protected void DrawFigure(SpriteBatch sb, Vector2 cam, int frame, int lift, float alpha)
    {
        if (Acting != Play.Emote.None && !_moving) frame = Emotes.FrameOf(_act, _actT) is int ef and > 0 ? ef : frame;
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
        if (Acting != Play.Emote.None) Emotes.DrawOver(sb, _act, _actT, new Vector2(feet.X + hop.X, feet.Y + hop.Y + 1 - Sprites.FarmerH + 4), _dir, Data.Id);
        if (_emote != null)
        {
            float rise = MathF.Min(1, (_emoteLen - _emoteT) * 4) * MathF.Min(1, _emoteT * 3);
            var at = new Vector2(feet.X, feet.Y - Sprites.FarmerH - 6 - rise * 3);
            int w = Gfx.Font.Measure(_emote) + 6;
            var r = new Rectangle((int)at.X - w / 2, (int)at.Y - 10, w, 11);
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0xFFF3D6) * rise);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0xFFF3D6) * rise);
            Gfx.Font.Draw(sb, _emote, new Vector2(r.X + 3, r.Y + 2), (_emote == "♥" ? Hex(0xD9502F) : Hex(0x3A2A22)) * rise);
        }
    }
}

/// <summary>
/// Talking to a villager: their portrait and words, typed out with a little voice, and what you
/// can do together: chat, buy, sell, or (with an elder) buy land.
/// </summary>
public sealed class VillagerPanel
{
    public enum Choice { None, Close, Buy, Sell, Land }

    Villager _v = null!;
    Appearance _look = null!;
    BustLook? _bust;
    string _text = "";
    float _shown, _blink;
    int _sel;
    readonly List<(string Label, Choice Pick)> _options = new();

    static Rectangle Box => new(HighmeadowGame.ViewW / 2 - 160, HighmeadowGame.ViewH - 112, 320, 92);

    public Villager Villager => _v;

    public void Open(Villager v, Appearance look, string text, Season season)
    {
        _v = v;
        _look = look;
        _bust = Portraits.Of(v, look);
        Say(text);
        _sel = 0;
        _options.Clear();
        _options.Add(("Chat", Choice.None));
        if (VillagerDb.Stock(v, season).Count > 0) _options.Add(("Buy", Choice.Buy));
        if (v.Buys) _options.Add(("Sell", Choice.Sell));
        if (v.Role == VillagerRole.Elder) _options.Add(("Buy land", Choice.Land));
        _options.Add(("Bye", Choice.Close));
    }

    public void Say(string text)
    {
        _text = text;
        _shown = 0;
    }

    /// <summary>Runs the conversation. voice(pitch) plays one babble syllable.</summary>
    public Choice Update(float dt, Input input, Action<string> sound, Action<float> voice, Func<string> chat)
    {
        _blink += dt;
        int before = (int)_shown;
        _shown = Math.Min(_text.Length, _shown + dt * 48);
        if ((int)_shown / 2 != before / 2 && (int)_shown < _text.Length && char.IsLetter(_text[(int)_shown]))
            voice(_v.Voice + ((int)_shown * 7 % 5 - 2) * 0.04f);

        if (input.Cancel) { sound("menu"); return Choice.Close; }
        bool typing = _shown < _text.Length;
        if (typing && (input.Confirm || input.InteractPressed || input.LeftPressed))
        {
            _shown = _text.Length;
            return Choice.None;
        }
        if (input.MenuLeft) { _sel = (_sel + _options.Count - 1) % _options.Count; sound("select"); }
        if (input.MenuRight) { _sel = (_sel + 1) % _options.Count; sound("select"); }
        bool pick = input.Confirm || input.InteractPressed;
        for (int i = 0; i < _options.Count; i++)
            if (OptionRect(i).Contains(input.Mouse))
            {
                if (_sel != i && input.MouseIdle < 0.1f) { _sel = i; sound("select"); }
                if (input.LeftPressed) { _sel = i; pick = true; }
            }
        if (!pick) return Choice.None;
        sound("menu");
        var choice = _options[_sel].Pick;
        if (choice == Choice.None) Say(chat());
        return choice;
    }

    Rectangle OptionRect(int i)
    {
        var box = Box;
        int x = box.X + 58;
        for (int k = 0; k < i; k++) x += Gfx.Font.Measure(_options[k].Label) + 16;
        return new Rectangle(x - 4, box.Bottom - 19, Gfx.Font.Measure(_options[i].Label) + 10, 13);
    }

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var box = Box;
        sb.Panel(box);
        var frame = new Rectangle(box.X + 8, box.Y + 8, 42, 56);
        if (_bust != null)
        {
            // Someone with a trade: their portrait, talking while their words come out.
            Portraits.Draw(sb, frame, _bust, time, _shown < _text.Length);
            sb.Border(frame, Hex(0x5E3A20));
        }
        else
        {
            sb.Fill(frame, Hex(0xBFD9E8));
            sb.Fill(new Rectangle(frame.X, frame.Bottom - 16, frame.Width, 16), Hex(0x8FBF6A));
            sb.Border(frame, Hex(0x5E3A20));
            sb.Draw(Sprites.FarmerSheet(_look), new Rectangle(frame.X + 5, frame.Y - 2, Sprites.FarmerW * 2, Sprites.FarmerH * 2), Sprites.FarmerFrame(0, 0), Color.White);
        }
        // Hearts under the portrait.
        for (int i = 0; i < 5; i++)
        {
            bool full = _v.Hearts >= (i + 1) * 2, half = !full && _v.Hearts >= i * 2 + 1;
            f.Draw(sb, "♥", new Vector2(frame.X + 1 + i * 8, frame.Bottom + 3), full ? Hex(0xD9502F) : half ? Hex(0xE89A80) : Hex(0xC9B79A));
        }

        // Name tag.
        string tag = $"{_v.Name} · {_v.Title} {(_v.Passing ? "from" : "of")} {_v.Village}";
        f.Draw(sb, tag, new Vector2(box.X + 58, box.Y + 8), Gfx.TextDark);
        Ui.Rule(sb, box.X + 58, box.Y + 19, box.Width - 66);
        var lines = f.Wrap(_text[..(int)_shown], box.Width - 70);
        for (int i = 0; i < lines.Count && i < 4; i++)
            f.Draw(sb, lines[i], new Vector2(box.X + 58, box.Y + 24 + i * 10), Gfx.TextMid);

        if (_shown >= _text.Length)
            for (int i = 0; i < _options.Count; i++)
            {
                var r = OptionRect(i);
                if (i == _sel)
                {
                    sb.Fill(r, Ui.Highlight);
                    sb.Border(r, Hex(0xD9A441));
                }
                f.Draw(sb, _options[i].Label, new Vector2(r.X + 5, r.Y + 3), i == _sel ? Gfx.TextDark : Gfx.TextMid);
            }
    }
}
