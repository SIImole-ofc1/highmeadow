using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A villager out and about: leaves home in the morning, potters around the village, stops to
/// chat, and goes back indoors in the evening. Rainy days keep most people in.
/// </summary>
public sealed class VillagerActor : IActor
{
    /// <summary>Squash and stretch: breathing, steps, hops and hits.</summary>
    readonly Bounce _bounce = new(Random.Shared.Next(100));
    public readonly Villager Data;
    public readonly Building Home;
    public readonly Appearance Look;
    public Vector2 Pos;
    public bool Indoors { get; private set; } = true;
    /// <summary>Set when they hum or say something to themselves; the scene plays a word of their voice.</summary>
    public bool JustEmoted;

    Vector2 _target;
    float _wait, _anim, _talk, _emoteT, _emoteLen = 2.2f, _callT;
    int _dir;
    bool _moving, _goingHome;
    string? _emote;
    readonly Random _rng;
    readonly int _outAt, _inAt;

    /// <summary>The market stand, for Tobiah, who sits on the stool beside it all day.</summary>
    public readonly Building? Stand;

    /// <summary>Where the farmer is, set by the scene each frame: Tobiah calls out when they come by.</summary>
    public Vector2? Farmer;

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
        var door = home.DoorFront;
        Pos = _target = new Vector2(door.X * 16 + 8, door.Y * 16 + 10);
    }

    public float SortY => Pos.Y;
    public bool Visible => !Indoors;
    public bool Moving => _moving;

    /// <summary>Standing behind their counter, minding the shop.</summary>
    public bool AtCounter { get; private set; }

    /// <summary>Sitting on the stool by the market stand.</summary>
    public bool Sitting => AtCounter && Stand != null;

    /// <summary>
    /// Where a shopkeeper stands to serve: in front of the shop window, just right of the door. For Tobiah,
    /// the stool beside the market stand.
    /// </summary>
    public Vector2 CounterPos
    {
        get
        {
            if (Stand is { } st) return new Vector2(st.X * 16 + Sprites.StandSeat.X, (st.Y + st.H) * 16 + 1);
            var door = Home.DoorFront;
            return new Vector2((door.X + 1) * 16 + 4, door.Y * 16 + 6);
        }
    }

    static readonly string[] Calls =
    {
        "Anything to sell?", "Fresh from the farm?", "Fair coin here!", "Got crops for me?", "Eggs? Milk? Turnips?", "Morning, neighbour!",
    };

    /// <summary>Close enough to talk to.</summary>
    public bool Near(Vector2 p, float reach) => !Indoors && Vector2.Distance(Pos - new Vector2(0, 8), p) < reach;

    /// <summary>Steps out of the door right away (for test runs).</summary>
    public void ComeOut()
    {
        Indoors = false;
        _wait = 1;
    }

    /// <summary>For test runs: out of the door and straight to their counter or stool if it's working hours.</summary>
    public void SnapToWork(int minutes)
    {
        ComeOut();
        if (!VillagerDb.AtWork(Data, minutes) || !(Data.KeepsShop || Stand != null)) return;
        Pos = _target = CounterPos;
        AtCounter = true;
        _dir = 0;
    }

    /// <summary>Turns to face the farmer and stays put for a while.</summary>
    public void Chat(Vector2 farmer)
    {
        _talk = 4f;
        var d = farmer - Pos;
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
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
        var d = toward - Pos;
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _moving = false;
        _act = e;
        _actT = delay > 0 ? -1 : 0;
        _actDelay = delay;
        _wait = Math.Max(_wait, delay + Math.Min(Emotes.Get(e).Length, 4f) + 0.4f);
    }

    float _actDelay;

    public void Update(float dt, World w, int minutes, Weather weather)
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
        bool rainyDay = weather != Weather.Sunny && Data.Id % 3 != 0; // only the hardy go out in the rain
        int outAt = rainyDay ? 10 * 60 + Data.Id % 3 * 40 : _outAt;
        int inAt = rainyDay ? 15 * 60 : _inAt;
        // A shopkeeper keeps shop from opening to closing time, rain or shine (Tobiah keeps the stand's longer hours).
        bool shopHours = VillagerDb.AtWork(Data, minutes) && (Data.KeepsShop || Stand != null);
        bool outTime = minutes >= outAt && minutes < inAt || shopHours;
        var door = Home.DoorFront;
        var doorPos = new Vector2(door.X * 16 + 8, door.Y * 16 + 10);
        if (!shopHours) AtCounter = false;

        if (Indoors)
        {
            if (!outTime) return;
            Indoors = false;
            _goingHome = false;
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
        if (!outTime && !_goingHome)
        {
            _goingHome = true;
            _target = doorPos;
            _wait = 0;
        }
        if (shopHours)
        {
            _goingHome = false;
            var spot = CounterPos;
            if (Vector2.Distance(Pos, spot) < 2)
            {
                // Behind the counter: facing the street, now and then humming or wiping down the board.
                AtCounter = true;
                _moving = false;
                _dir = 0;
                Pos = spot;
                // Tobiah calls out to the farmer coming by.
                if (Stand != null && Farmer is { } f && _callT <= 0 && Vector2.Distance(f, Pos) < 72)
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
            _target = Stand != null ? Leg(spot, w) : spot;
            _wait = 0;
        }
        else if (_goingHome && Stand != null) _target = Leg(doorPos, w);
        if (_wait > 0)
        {
            _wait -= dt;
            _moving = false;
            if (_wait <= 0 && !_goingHome) PickTarget(w);
            return;
        }

        var d = _target - Pos;
        if (d.Length() < 2)
        {
            if (_goingHome)
            {
                // (Tobiah walks home in stretches: only the last one ends at his door.)
                if (Stand == null || Vector2.Distance(Pos, doorPos) < 3) Indoors = true;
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
            else _wait = 0.5f;
        }
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _moving = true;
    }

    /// <summary>
    /// The next stretch of Tobiah's walk between his home behind the shops and the stand: down his lane to
    /// the road, along it, then up to the goal, so he never walks into a shop's back wall.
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
        var d = farmer - Pos;
        _dir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _moving = false;
        _wait = Math.Max(_wait, 1.8f);
        Emote(_rng.Next(3) switch { 0 => "♥", 1 => "♪", _ => "!" });
    }

    void Emote(string e, float seconds = 2.2f)
    {
        _emote = e;
        _emoteT = _emoteLen = seconds;
        JustEmoted = true;
    }

    void PickTarget(World w)
    {
        var door = Home.DoorFront;
        for (int i = 0; i < 20; i++)
        {
            int tx = door.X + _rng.Next(-9, 10), ty = door.Y + _rng.Next(-1, 6);
            if (!w.CanStand(tx, ty, 0) || w.LevelAt(tx, ty) != 0 || w.GroundAt(tx, ty) is Ground.Tilled or Ground.Stairs or Ground.Water) continue;
            _target = new Vector2(tx * 16 + 8, ty * 16 + 10);
            return;
        }
        _wait = 1;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Indoors) return;
        int frame = Sitting ? Sprites.PoseSit : _moving ? 1 + (int)(_anim * 7) % 2 : 0;
        if (Acting != Play.Emote.None && !_moving) frame = Emotes.FrameOf(_act, _actT) is int ef and > 0 ? ef : frame;
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        if (!Sitting)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 5), Color.Black * 0.3f);
            Sun.Smudge(sb, feet, 10, 26);
        }
        else feet.Y -= 4; // up on the stool, whose own shadow is drawn with the stand
        var fx = _dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        _bounce.Step(Pos);
        var hop = Acting != Play.Emote.None ? Emotes.Offset(_act, _actT) : Vector2.Zero;
        _bounce.Draw(sb, Sprites.FarmerSheet(Look), new Vector2(MathF.Round(feet.X + hop.X), MathF.Round(feet.Y + hop.Y) + 1), Sprites.FarmerFrame(_dir, frame),
            new Vector2(Sprites.FarmerW / 2f, Sprites.FarmerH), Color.White, fx);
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
        string tag = $"{_v.Name} · {_v.Title} of {_v.Village}";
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
