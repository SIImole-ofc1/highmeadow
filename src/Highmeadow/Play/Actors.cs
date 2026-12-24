using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>The farmer: walking, running, jumping, climbing stairs, and swinging tools.</summary>
public sealed partial class Player : IActor
{
    public const float Speed = 80f;
    public const float RunSpeed = 124f;
    public const float SwingDuration = 0.3f;
    const float JumpSpeed = 132f, Gravity = 560f;

    /// <summary>A second jump in the air: a magic push upward, high enough to sail over trees and big rocks.</summary>
    const float DoubleJumpSpeed = 205f;
    bool _doubleUsed;

    /// <summary>Up high from a double jump, until the feet are down: hops clear tall things.</summary>
    public bool Soaring { get; private set; }

    /// <summary>True for the frame a jump was the double one.</summary>
    public bool DoubleJumped { get; private set; }
    /// <summary>They've learned to jump once more off nothing (from the level-up tree).</summary>
    public bool CanDouble;

    /// <summary>The last landing came down from a double jump (for a bigger thump).</summary>
    public bool HighLanding { get; private set; }

    public Vector2 Pos;
    public int Dir; // 0 down, 1 up, 2 left, 3 right
    public bool Moving { get; private set; }
    public float SwingTimer { get; private set; }

    /// <summary>Height above the ground while jumping, in pixels.</summary>
    public float Z { get; private set; }
    /// <summary>Squash and stretch: breathing, steps, jumps, landings and hits.</summary>
    public readonly Bounce Bounce = new(3);
    float _vz;

    /// <summary>The height level the farmer stands on, and the stairs they are on.</summary>
    public Physics.Footing Foot;
    bool _footStale = true;

    string? _swingItem;
    ToolType _swingTool;

    /// <summary>What's being swung now, and as what (for other players to see).</summary>
    public string? SwingItem => SwingTimer > 0 ? _swingItem : null;
    public ToolType SwingTool => _swingTool;
    float _anim;
    float _stepTimer;

    /// <summary>A pose the farmer holds until they walk off: sitting, waving, or crouching to pick something up.</summary>
    public enum Pose { None, Sit, SitGround, Wave, Crouch, Reach, Cook, Lie, Emote }

    /// <summary>The emote being acted out (with <see cref="Pose.Emote"/>), and seconds since it began.</summary>
    public Play.Emote Emoting { get; private set; }
    public float EmoteT { get; private set; }

    /// <summary>Counts up each time an emote starts, so other players see a new one even if it's the same.</summary>
    public byte EmoteCount { get; private set; }

    /// <summary>Seconds left of the cigarette between the lips (0 for none), and how long since a drag.</summary>
    public float Smoking;
    public float SinceDrag = 99;

    /// <summary>Seconds of tipsiness left after a beer or two: a gentle sway.</summary>
    public float Tipsy;

    /// <summary>The raw meat on the roasting stick (null for none) and how done it is: 1 cooked, past <see cref="Burnt"/> charred.</summary>
    public string? Skewer;
    public float Roast;
    public const float Burnt = 1.75f;

    /// <summary>How far the fishing rod is bent toward the water, in degrees, while a fish pulls (the scene sets it).</summary>
    public float RodBend;

    /// <summary>Something held up high in both hands to show it off (a fish just landed), and for how long more.</summary>
    public string? Trophy { get; private set; }
    float _trophyT;

    /// <summary>Holds a catch up over the head for a moment, turned to face the screen. Walking off ends it.</summary>
    public void HoldUp(string item, float seconds = 1.4f)
    {
        Trophy = item;
        _trophyT = seconds;
        Dir = 0;
        IdleTime = 0;
        Bounce.Kick(1.8f);
    }

    /// <summary>
    /// The instrument in their hands while it's being played, or null; how long already, and how long since the last
    /// note. It's no pose either: they walk, run, jump or sit on meanwhile.
    /// </summary>
    public string? Plays { get; private set; }
    public float PlayT { get; private set; }
    public float NoteT { get; private set; }

    public void TakeUp(string instrument)
    {
        if (Posing is Pose.Emote or Pose.Wave) Posing = Pose.None;
        Mouth = Play.Emote.None;
        Plays = instrument;
        PlayT = 0;
        NoteT = 99;
        EmoteCount++;
        IdleTime = 0;
        Bounce.Kick(-0.8f);
    }

    public void PutDown() => Plays = null;

    /// <summary>A note: the whole farmer goes along with it a little.</summary>
    public void Strike()
    {
        NoteT = 0;
        IdleTime = 0;
        Bounce.Kick(-0.45f);
    }

    /// <summary>
    /// What's at the mouth: a bite to eat, a drink or a drag on a cigarette (else None), the seconds since it
    /// began, and what's eaten or drunk. It's no pose: the farmer walks, runs, jumps or sits on meanwhile.
    /// </summary>
    public Play.Emote Mouth { get; private set; }
    public float MouthT { get; private set; }
    public string? Treat { get; private set; }

    /// <summary>Whether the mouth is full, so there's no starting on the next thing yet.</summary>
    public bool Chewing => Mouth is Play.Emote.Eat or Play.Emote.Drink && MouthT < 0.8f;

    /// <summary>Whether a hand can go to the mouth: not on a seat, with a rod out, or (for a drag) with a tool in it. Then it's done without.</summary>
    bool HandFree => Posing == Pose.None && Plays == null && Holding == null && Trophy == null && SwingTimer <= 0 && !Riding && (Mouth != Play.Emote.Puff || Carrying == null);

    /// <summary>Puts something to the mouth: a bite, a drink or a drag. The feet go on.</summary>
    public void ToMouth(Play.Emote what, string? treat = null, float at = 0)
    {
        if (Posing is Pose.Emote or Pose.Wave) Posing = Pose.None;
        Plays = null;
        Mouth = what;
        MouthT = at;
        Treat = treat;
        EmoteCount++;
        IdleTime = 0;
        Bounce.Kick(-0.6f);
    }

    /// <summary>Acts out an emote. Walking off ends it.</summary>
    public void DoEmote(Play.Emote e)
    {
        if (Play.Emotes.AtMouth(e))
        {
            ToMouth(e);
            return;
        }
        if (e != Play.Emote.None) { Mouth = Play.Emote.None; Plays = null; }
        if (Sitting) StandUp();
        if (e == Play.Emote.None)
        {
            if (Posing == Pose.Emote) Posing = Pose.None;
            return;
        }
        Posing = Pose.Emote;
        Emoting = e;
        EmoteT = 0;
        EmoteCount++;
        IdleTime = 0;
        Bounce.Kick(-1f);
    }
    public Pose Posing { get; private set; }
    float _poseT;          // seconds left of a wave or a crouch
    float _blink = 3;      // counts down to the next blink; below zero the eyes are shut
    Vector2 _sitFrom;      // where the farmer stood before sitting on a bench or chair
    float _seatSort;       // sits in front of the seat they're on
    float _clock;

    /// <summary>Seconds spent standing still with nothing to do.</summary>
    public float IdleTime { get; private set; }
    public bool Sitting => Posing is Pose.Sit or Pose.SitGround;

    /// <summary>Where the farmer's feet are on open ground: on a bench, the spot they'll stand up to.</summary>
    public Vector2 StandPos => Posing == Pose.Sit ? _sitFrom : Pos;

    public bool Busy => SwingTimer > 0;

    /// <summary>Swinging the sword: unlike a tool, the farmer can keep walking (slower) and even jump.</summary>
    public bool Slashing => SwingTimer > 0 && _swingTool is ToolType.Sword or ToolType.Staff;
    public const float CastDuration = 0.3f;
    public const float SlashDuration = 0.24f;
    bool _slashFlip; // each slash comes back the other way
    public bool InAir => Z > 0 || _vz > 0 || _hopping;

    // A dodge roll (Ctrl or Command): a quick tumble two tiles forward, from the tile the farmer stands on.
    // Blows pass over a rolling farmer.
    public const float RollTime = 0.36f, RollDistance = 2 * World.Tile, RollRest = 0.45f;
    float _roll = -1;      // seconds into the roll; below zero when not rolling
    float _rollRest;       // a short breather before the next roll
    Vector2 _rollDir;
    public bool Rolling => _roll >= 0;
    /// <summary>How far through the roll, 0 to 1.</summary>
    public float RollProgress => Rolling ? Math.Min(1, _roll / RollTime) : 0;
    static float RollEase(float k) => 1 - (1 - k) * (1 - k);

    // A hop: once a jump meets something it can clear (a bush, a rock, a fence, a stream, a ledge),
    // the farmer is carried over it in an arc to the first spot past it.
    bool _hopping;
    Vector2 _hopFrom, _hopTo;
    float _hopT, _hopDur, _hopZ0, _hopPeak;
    Physics.Footing _hopFoot;

    /// <summary>Set for the frame a hop over something starts.</summary>
    public bool HopStarted { get; private set; }

    /// <summary>True while being carried over something by a jump.</summary>
    public bool Hopping => _hopping;

    /// <summary>Knee-deep at the edge of a lake or a river: slower, and splashing.</summary>
    public bool Wading { get; private set; }

    /// <summary>Set by the scene in winter, when the water is ice to walk on rather than wade through.</summary>
    public bool WaterFrozen;

    /// <summary>The Mire-Walker Boots: water holds the farmer up like a floor.</summary>
    public bool WaterWalk { get; set; }

    /// <summary>Creative flying: nothing stops the farmer, and water, cliffs and walls are passed over.</summary>
    public bool Ghost { get; set; }
    /// <summary>Standing or walking on top of open water, in the Mire-Walker Boots.</summary>
    public bool OnWater { get; private set; }

    /// <summary>The Feather Mantle: hold jump while falling to drift down slowly.</summary>
    public bool Glide { get; set; }
    /// <summary>Drifting down on the Feather Mantle right now.</summary>
    public bool Gliding { get; private set; }

    public const float WadeSpeed = 0.58f;

    /// <summary>Out past the shallows, head and shoulders above the water: slower still, no tools, no jumping.</summary>
    public bool Swimming { get; private set; }

    /// <summary>How fast the farmer swims, against walking (the Strong Swimmer perk raises it).</summary>
    public float SwimSpeed { get; set; } = 0.62f;
    /// <summary>How much higher than plain the farmer jumps (the Leaping perks).</summary>
    public float JumpBoost { get; set; } = 1;

    /// <summary>How much of the farmer shows above the water while swimming, in pixels from the top of the head.</summary>
    const int SwimShow = 18;

    /// <summary>How far the legs sink below the water while wading.</summary>
    public const int WadeCut = 8;

    public Point Tile => new((int)MathF.Floor(Pos.X / World.Tile), (int)MathF.Floor(Pos.Y / World.Tile));
    public Point Facing => Tile + DirOffset(Dir);

    public static Point DirOffset(int d) => d switch
    {
        0 => new Point(0, 1),
        1 => new Point(0, -1),
        2 => new Point(-1, 0),
        _ => new Point(1, 0),
    };

    public void PlaceAt(int tx, int ty, int dir = 0)
    {
        Posing = Pose.None;
        Pos = new Vector2(tx * World.Tile + 8, ty * World.Tile + 10);
        Dir = dir;
        SwingTimer = 0;
        Moving = false;
        Z = _vz = 0;
        _vel = Vector2.Zero;
        _hopping = false;
        _doubleUsed = Soaring = false;
        _roll = -1;
        Riding = false;
        _footStale = true;
    }

    /// <summary>Puts the farmer at an exact spot, such as where a save left them.</summary>
    public void PlaceAtPixel(Vector2 p, int dir = 0)
    {
        Posing = Pose.None;
        Pos = p;
        Dir = dir;
        SwingTimer = 0;
        Moving = false;
        Z = _vz = 0;
        _vel = Vector2.Zero;
        _hopping = false;
        _doubleUsed = Soaring = false;
        _roll = -1;
        Riding = false;
        _footStale = true;
    }

    float _wadeT;

    /// <summary>The ring of water round the farmer's middle: a bright lip that wobbles, and the darker water in front.</summary>
    void DrawWaterline(SpriteBatch sb, Vector2 line)
    {
        _wadeT += 1 / 60f;
        float wob = MathF.Sin(_wadeT * (Moving ? 11 : 4));
        int half = 6 + (int)MathF.Round(wob);
        sb.Fill(line.X - half, line.Y - 1, half * 2, 1, new Color(214, 238, 252) * 0.9f);
        sb.Fill(line.X - half - 1, line.Y, half * 2 + 2, 1, new Color(120, 180, 222) * 0.85f);
        sb.Fill(line.X - half + 1, line.Y + 1, half * 2 - 2, 1, new Color(70, 130, 180) * 0.55f);
        if (Moving)
        {
            // A little bow wave pushed ahead of the legs.
            int side = Dir == 2 ? -half - 2 : Dir == 3 ? half : (int)(wob * 3);
            sb.Fill(line.X + side, line.Y - 1, 2, 1, Color.White * 0.85f);
        }
    }

    /// <summary>
    /// Swimming: only the head and shoulders show, bobbing; darker water round the body, the
    /// waterline lapping, and the hands paddling out to either side in turn with little splashes.
    /// </summary>
    void DrawSwimming(SpriteBatch sb, Vector2 feet, Appearance look)
    {
        float bob = MathF.Round(MathF.Sin(_clock * (Moving ? 5.5f : 2.6f)) * 1.1f);
        var src = Sprites.FarmerFrame(Dir, Moving ? Frame : 0);
        src.Height = SwimShow;
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = HurtFlash > 0 && (int)(HurtFlash * 16) % 2 == 0 ? new Color(255, 150, 150) : Color.White;
        float line = feet.Y - 3 + bob;
        // The body under the water, dim and wavering.
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 10, (int)line - 3, 20, 9), new Color(16, 44, 84) * 0.45f);
        var under = Sprites.FarmerFrame(Dir, Moving ? Frame : 0);
        under.Y += SwimShow;
        under.Height = Math.Min(6, under.Height - SwimShow);
        float sway = MathF.Round(MathF.Sin(_clock * 4) * 0.8f);
        sb.Draw(Sprites.FarmerSheet(look), new Vector2(feet.X - 8 + sway, line), under, new Color(70, 110, 150) * 0.35f, 0, Vector2.Zero, 1, fx, 0);
        sb.Draw(Sprites.FarmerSheet(look), new Vector2(feet.X - 8, line - SwimShow), src, tint, 0, Vector2.Zero, 1, fx, 0);
        if (Moving)
        {
            // A stroke each side in turn: a hand breaks the surface and throws up a little spray.
            int side = (int)(_clock * 3.2f) % 2 == 0 ? -1 : 1;
            float k = _clock * 3.2f % 1;
            int reach = (int)MathF.Round(6 + 3 * MathF.Sin(k * MathF.PI));
            var hand = new Vector2(feet.X + side * reach, line - 1 - MathF.Round(MathF.Sin(k * MathF.PI) * 2));
            sb.Fill(hand.X, hand.Y, 2, 2, Sprites.SkinTones[Math.Clamp(look.Skin, 0, Sprites.SkinTones.Length - 1)]);
            if (k > 0.5f)
            {
                sb.Fill(hand.X - side, hand.Y - 2, 1, 1, Color.White * 0.9f);
                sb.Fill(hand.X + side * 2, hand.Y - 3, 1, 1, Color.White * 0.7f);
            }
        }
        DrawWaterline(sb, new Vector2(feet.X, line));
    }

    /// <summary>Moves the farmer by a push (a slime's bump), respecting walls and ledges.</summary>
    public void Push(World w, Vector2 d)
    {
        if (_hopping) return;
        if (_footStale)
        {
            Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
            _footStale = false;
        }
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X, d.Y, ref Foot);
    }

    /// <summary>Turns to the way the keys point.</summary>
    public void FaceMove(Vector2 move)
    {
        if (Math.Abs(move.X) > Math.Abs(move.Y) + 0.01f) Dir = move.X < 0 ? 2 : 3;
        else if (Math.Abs(move.Y) > 0.01f) Dir = move.Y < 0 ? 1 : 0;
    }

    /// <summary>Turns toward a spot in the world.</summary>
    public void FaceToward(Vector2 p)
    {
        var d = p - (Pos - new Vector2(0, 4));
        if (d.LengthSquared() < 1) return;
        if (Math.Abs(d.X) >= Math.Abs(d.Y)) Dir = d.X < 0 ? 2 : 3;
        else Dir = d.Y < 0 ? 1 : 0;
    }

    public void FaceTile(Point t)
    {
        var d = t - Tile;
        if (d == Point.Zero) return;
        if (Math.Abs(d.X) >= Math.Abs(d.Y)) Dir = d.X < 0 ? 2 : 3;
        else Dir = d.Y < 0 ? 1 : 0;
    }

    /// <summary>Sits down on a bench or chair: the seat's middle, and the y of its front edge for drawing order.</summary>
    public void SitOn(Vector2 seat, float front, int dir = 0)
    {
        if (!Sitting) _sitFrom = Pos;
        Pos = seat;
        _seatSort = front;
        Dir = _seatDir = dir;
        Posing = Pose.Sit;
        Moving = false;
        IdleTime = 0;
    }

    /// <summary>Sits down on the grass right where they are.</summary>
    public void SitDown()
    {
        if (InAir || Busy) return;
        Posing = Pose.SitGround;
        if (Dir == 1) Dir = 0; // sitting with your back to the view looks lonely
        _seatDir = 0;
        Moving = false;
    }

    int _seatDir;

    /// <summary>Turns to somebody without getting up; with nobody there any more, back the way the seat faces. (A chair at a table only faces one way.)</summary>
    public void TurnInSeat(Vector2? to)
    {
        if (!Sitting || _seatDir != 0) return;
        float dx = to is { } p ? p.X - Pos.X : 0;
        Dir = Math.Abs(dx) < 6 ? 0 : dx < 0 ? 2 : 3;
    }

    public void StandUp()
    {
        if (Posing == Pose.Sit) Pos = _sitFrom;
        Posing = Pose.None;
        IdleTime = 0;
    }

    public void Wave()
    {
        if (Sitting) StandUp();
        Posing = Pose.Wave;
        _poseT = 1.5f;
        IdleTime = 0;
    }

    /// <summary>Up on tiptoe with an arm up, reaching for something high (honey from a hive).</summary>
    public void Reach(float seconds = 0.6f)
    {
        if (InAir || Sitting) return;
        Posing = Pose.Reach;
        _poseT = seconds;
        IdleTime = 0;
        Bounce.Kick(2.4f);
    }

    /// <summary>Crouched by the fire holding a skewer over it, turning it now and then.</summary>
    public void Cook(float seconds = 1.6f)
    {
        if (InAir) return;
        if (Sitting) StandUp();
        Posing = Pose.Cook;
        _poseT = seconds;
        IdleTime = 0;
        Bounce.Kick(-1.2f);
    }

    /// <summary>Climbs into the bed on tile (tx, ty): head on the pillow, the quilt pulled up.</summary>
    public void LieDown(int tx, int ty, string? bed = null)
    {
        _bedKind = Beds.Is(bed) ? bed! : Beds.Plain;
        Posing = Pose.Lie;
        _bed = new Point(tx, ty);
        Pos = new Vector2(tx * World.Tile + 8, ty * World.Tile + 15);
        Moving = false;
        IdleTime = 0;
        Bounce.Kick(-1.6f);
    }

    Point _bed;
    string _bedKind = Beds.Plain;
    /// <summary>Taking an item out of the bag: counts down while it rises from the hip to the hand.</summary>
    float _drawT;
    string? _lastCarried;
    const float DrawTime = 0.28f;

    /// <summary>Crouches for a moment, to pick something up or scoop water.</summary>
    public void Crouch(float seconds = 0.32f)
    {
        if (InAir || Sitting) return;
        Posing = Pose.Crouch;
        _poseT = seconds;
        IdleTime = 0;
    }

    /// <summary>
    /// Starts a dodge roll the way the keys point (or the way the farmer faces). Returns false if
    /// they can't roll just now: in the air, sitting, mid-swing of a tool, or just out of a roll.
    /// </summary>
    public bool Roll(Vector2 dir)
    {
        if (Rolling || _rollRest > 0 || InAir || Swimming || (Busy && !Slashing)) return false;
        if (Sitting) StandUp();
        Posing = Pose.None;
        if (dir.LengthSquared() < 0.01f) dir = DirOffset(Dir).ToVector2();
        else FaceMove(dir);
        _rollDir = Vector2.Normalize(dir);
        _roll = 0;
        SwingTimer = 0;
        IdleTime = 0;
        return true;
    }

    /// <summary>Starts a jump. Returns false if the farmer is already in the air or busy.</summary>
    public bool Jump()
    {
        if (Sitting) StandUp();
        if (Busy && !Slashing) return false;
        if (Swimming) return false; // nothing to push off from
        if (InAir)
        {
            // Once in the air, a second press: a magic jump off nothing, high enough to clear the trees.
            if (!CanDouble || _doubleUsed || _hopping || Rolling) return false;
            _doubleUsed = true;
            Soaring = true;
            DoubleJumped = true;
            _vz = DoubleJumpSpeed;
            return true;
        }
        _vz = JumpSpeed * JumpBoost;
        return true;
    }

    void Landed(Action? onLand)
    {
        _vel *= 0.6f; // the feet bite as they land
        HighLanding = Soaring;
        _doubleUsed = Soaring = false;
        onLand?.Invoke();
    }

    public void Update(float dt, Vector2 move, bool run, World w, Action<Ground> onStep, Action? onLand = null)
    {
        if (_footStale)
        {
            Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
            _footStale = false;
        }
        // Open water is no wall to a swimmer, only to a frozen lake.
        Foot.Swim = !WaterFrozen;
        var feet = Tile;
        bool water = w.GroundAt(feet.X, feet.Y) == Ground.Water && !w.HasBridge(feet.X, feet.Y);
        OnWater = WaterWalk && !WaterFrozen && water && Z <= 0.5f && !Sitting;
        Wading = !WaterFrozen && !WaterWalk && !Ghost && !Riding && !_hopping && Z <= 0.5f && !Sitting && water;
        Swimming = Wading && w.IsDeep(feet.X, feet.Y);
        if (Swimming) Wading = false;
        _clock += dt;
        HopStarted = false;
        DoubleJumped = false;

        // Blinking now and then.
        _blink -= dt;
        if (_blink < -0.13f) _blink = 2.2f + (_clock * 7.31f % 1) * 3.5f;

        // Walking off ends a pose; a wave or crouch also ends by itself.
        bool walking = move.LengthSquared() >= 0.01f;
        if (Posing != Pose.None && walking)
        {
            if (Sitting) StandUp();
            Posing = Pose.None;
        }
        // A new item in hand comes up out of the bag.
        if (Carrying != _lastCarried)
        {
            _lastCarried = Carrying;
            if (Carrying != null) { _drawT = DrawTime; Bounce.Kick(-0.7f); }
        }
        _drawT = Math.Max(0, _drawT - dt);
        if (Posing == Pose.Emote)
        {
            EmoteT += dt;
            var def = Play.Emotes.Get(Emoting);
            if (!def.Loops && EmoteT >= def.Length) Posing = Pose.None;
        }
        if (Plays != null)
        {
            PlayT += dt;
            NoteT += dt;
        }
        if (Mouth != Play.Emote.None)
        {
            float before = MouthT;
            MouthT += dt;
            // The smoke of a drag comes out again a second later.
            if (Mouth == Play.Emote.Puff && before < 1 && MouthT >= 1) SinceDrag = 0;
            if (MouthT >= (Mouth == Play.Emote.Blow && Treat != null ? Audio.HornCalls.SecondsOf(Treat) : Play.Emotes.Get(Mouth).Length)) Mouth = Play.Emote.None;
        }
        if (Trophy != null)
        {
            _trophyT -= dt;
            if (_trophyT <= 0 || Moving || Posing != Pose.None) Trophy = null;
        }
        if (Smoking > 0) { Smoking = Math.Max(0, Smoking - dt); SinceDrag += dt; }
        if (Tipsy > 0) Tipsy = Math.Max(0, Tipsy - dt);
        if (_shieldT > 0) _shieldT = Math.Max(0, _shieldT - dt);
        if (Posing is Pose.Wave or Pose.Crouch or Pose.Reach or Pose.Cook)
        {
            _poseT -= dt;
            if (_poseT <= 0) Posing = Pose.None;
        }
        if (Sitting)
        {
            Moving = false;
            _vel = Vector2.Zero;
            return;
        }
        IdleTime = walking || SwingTimer > 0 || InAir || Posing != Pose.None ? 0 : IdleTime + dt;

        if (Riding)
        {
            Fly(dt, move, run, walking, w);
            return;
        }
        if (_hopping)
        {
            // Carried along the arc; the keys steer again once the feet are down.
            _vel = (_hopTo - _hopFrom) / Math.Max(0.05f, _hopDur);
            _hopT += dt / _hopDur;
            float t = Math.Min(1, _hopT);
            Pos = Vector2.Lerp(_hopFrom, _hopTo, t);
            Z = MathF.Max(0, _hopZ0 * (1 - t) + _hopPeak * 4 * t * (1 - t));
            Moving = true;
            _anim += dt;
            if (t >= 1)
            {
                _hopping = false;
                LandSpeed = 4 * _hopPeak / Math.Max(0.05f, _hopDur);
                Z = _vz = 0;
                Foot = _hopFoot;
                Landed(onLand);
            }
            return;
        }

        _rollRest = Math.Max(0, _rollRest - dt);
        if (Rolling)
        {
            float before = RollEase(RollProgress);
            _roll += dt;
            float k = RollProgress;
            var step = _rollDir * (RollEase(k) - before) * RollDistance;
            (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y, ref Foot);
            Moving = true;
            _anim += dt;
            if (k >= 1)
            {
                _roll = -1;
                _rollRest = RollRest * RollRestScale;
                _vel = Vector2.Zero; // the roll covers its distance exactly; walking picks up from here
                onStep(w.GroundAt(Tile.X, Tile.Y));
            }
            return;
        }

        if (InAir)
        {
            // Let go of jump on the way up and the jump is cut short; the way down is a little quicker than the way up.
            float g = Gravity;
            Gliding = Glide && JumpHeld && _vz < 0 && !_hopping;
            if (_vz > 0 && !JumpHeld && !Soaring) g *= 2.6f;
            else if (Gliding) g *= 0.12f;   // the mantle catches the air
            else if (_vz < 0) g *= 1.12f;
            _vz -= g * dt;
            if (Gliding) _vz = Math.Max(_vz, -26);
            Z += _vz * dt;
            if (Z <= 0)
            {
                Z = 0;
                LandSpeed = -_vz;
                _vz = 0;
                Gliding = false;
                Landed(onLand);
            }
        }

        bool slashing = false;
        if (SwingTimer > 0)
        {
            SwingTimer = Math.Max(0, SwingTimer - dt);
            if (_swingTool is not (ToolType.Sword or ToolType.Staff))
            {
                Moving = false;
                _vel = Vector2.Zero;
                return;
            }
            slashing = true;
        }

        // The feet have momentum: speed builds up and runs down rather than switching on and off.
        float speed = (run ? RunSpeed * (OnHorse ? Core.Steeds.Gallops : 1) : Speed * (OnHorse ? Core.Steeds.Walks : 1)) * (slashing ? 0.6f : 1) * (Wading ? WadeSpeed : 1) * (Swimming ? SwimSpeed : 1) * SpeedBoost;
        var want = walking ? move * speed : Vector2.Zero;
        bool ice = WaterFrozen && !InAir && w.GroundAt(feet.X, feet.Y) == Ground.Water;
        OnIce = ice;
        // How quickly the feet catch up: grippy on grass, slow on ice, sluggish in deep water, loose in the air.
        float grip = ice ? 2.2f : Swimming ? 4f : OnHorse && !InAir ? 7f : InAir ? 8f : Wading ? 10f : walking ? 20f : 28f;
        // Turning hard at a run: the heels dig in, with a skid of dust.
        Skidded = false;
        _skidRest = Math.Max(0, _skidRest - dt);
        if (walking && !InAir && !Swimming && _skidRest <= 0 && _vel.LengthSquared() > Speed * Speed * 1.1f
            && Vector2.Dot(Vector2.Normalize(_vel), Vector2.Normalize(move)) < -0.2f)
        {
            Skidded = true;
            _skidRest = 0.35f;
            Bounce.Kick(-1.1f);
        }
        _vel = Vector2.Lerp(_vel, want, 1 - MathF.Exp(-grip * dt));
        if (!walking && _vel.LengthSquared() < 9f) _vel = Vector2.Zero;
        Running = walking && run && !Swimming;
        if (_vel == Vector2.Zero)
        {
            Moving = false;
            _anim = 0;
            _stepTimer = 0.1f;
            return;
        }
        // Mid-slash the farmer keeps facing the blow while their feet carry on.
        if (walking && !slashing) FaceMove(move);

        var d = _vel * dt;
        var was = Pos;
        if (Ghost)
        {
            // Flying: straight there, kept inside the map, standing on whatever level is below.
            Pos.X = Math.Clamp(Pos.X + d.X, w.MinX * World.Tile + 4, w.Width * World.Tile - 4);
            Pos.Y = Math.Clamp(Pos.Y + d.Y, 4, w.Height * World.Tile - 4);
            Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
            Moving = true;
            _anim += dt * 1.2f;
            return;
        }
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X, d.Y, ref Foot);
        var moved = Pos - was;
        // In the air and stopped by something: if it's low enough (or a ledge), go over it.
        if (InAir && moved.LengthSquared() < d.LengthSquared() * 0.25f && TryHop(w, walking ? move : Vector2.Normalize(_vel)))
        {
            Moving = true;
            return;
        }
        // Run into something and the speed that way is gone.
        if (MathF.Abs(moved.X) < MathF.Abs(d.X) * 0.5f) _vel.X = 0;
        if (MathF.Abs(moved.Y) < MathF.Abs(d.Y) * 0.5f) _vel.Y = 0;
        Moving = walking;
        if (!walking) return; // sliding to a stop, on ice or after letting go
        // The legs keep pace with the ground actually covered.
        float pace = Math.Clamp(moved.Length() / Math.Max(1e-4f, dt) / Speed, 0.35f, 1.8f);
        _anim += dt * pace;
        _stepTimer -= dt * pace;
        if (_stepTimer <= 0 && !InAir)
        {
            _stepTimer = 0.3f;
            onStep(w.GroundAt(Tile.X, Tile.Y));
        }
    }

    /// <summary>Starts a hop over whatever is in the way in the direction of travel, if a jump can clear it.</summary>
    bool TryHop(World w, Vector2 move)
    {
        if (Physics.HopTarget(w, Pos.X, Pos.Y, move.X, move.Y, Foot, high: Soaring) is not { } hop) return false;
        _hopFrom = Pos;
        _hopTo = new Vector2(hop.X, hop.Y);
        _hopFoot = hop.Foot;
        float dist = Vector2.Distance(_hopFrom, _hopTo);
        _hopDur = 0.2f + dist / 170f;
        _hopT = 0;
        _hopZ0 = Z;
        _hopPeak = hop.Foot.Level > Foot.Level ? 18 : hop.Foot.Level < Foot.Level ? 7 : 12;
        if (Soaring) _hopPeak = Math.Max(_hopPeak, 34);   // up and over the treetops
        _vz = 0;
        _hopping = true;
        HopStarted = true;
        return true;
    }

    /// <summary>Starts a tool swing; speed above 1 makes it quicker.</summary>
    public void StartSwing(string itemId, ToolType tool, float speed = 1)
    {
        Swallow();
        _swingItem = itemId;
        _swingTool = tool;
        _swingTotal = SwingDuration / Math.Max(0.1f, speed);
        SwingTimer = _swingTotal;
    }

    /// <summary>The hand's wanted for something else: down goes the last bite.</summary>
    void Swallow()
    {
        if (Mouth is Play.Emote.Eat or Play.Emote.Drink) Mouth = Play.Emote.None;
    }

    float _swingTotal = SwingDuration;

    Vector2 _vel;
    float _skidRest;

    /// <summary>How fast the farmer's feet are carrying them, in pixels a second.</summary>
    public Vector2 Velocity => _vel;

    /// <summary>True on the frame the farmer dug their heels in turning hard at a run.</summary>
    public bool Skidded { get; private set; }

    /// <summary>Running (not just walking) this frame.</summary>
    public bool Running { get; private set; }

    /// <summary>Standing on a frozen lake: slippery.</summary>
    public bool OnIce { get; private set; }

    /// <summary>How fast the farmer came down at the last landing, in pixels a second.</summary>
    public float LandSpeed { get; private set; }

    /// <summary>Whether jump is still held: let go on the way up for a little hop.</summary>
    public bool JumpHeld { get; set; } = true;

    /// <summary>On the way down from a jump or a hop.</summary>
    bool Falling => _hopping ? _hopT > 0.55f : _vz < -25f && Z > 3;

    /// <summary>How much faster than usual the farmer walks and runs: the Fleet Foot perk.</summary>
    public float SpeedBoost { get; set; } = 1;

    /// <summary>How long the breather between rolls is, against the usual (the Rolling path shortens it).</summary>
    public float RollRestScale { get; set; } = 1;

    /// <summary>Starts a sword swing: the same arc as a tool, quicker, and back the other way each time.</summary>
    public void StartSlash(string itemId, float slow = 1)
    {
        Swallow();
        if (Sitting) StandUp();
        _swingItem = itemId;
        _swingTool = ToolType.Sword;
        _slashFlip = !_slashFlip;
        _swingTotal = SlashDuration * slow;
        SwingTimer = _swingTotal;
    }

    /// <summary>Raises the wand or staff and points it: a spell going off. The farmer can walk meanwhile.</summary>
    public void StartCast(string itemId, float seconds = CastDuration)
    {
        Swallow();
        if (Sitting) StandUp();
        _swingItem = itemId;
        _swingTool = ToolType.Staff;
        _swingTotal = seconds;
        SwingTimer = seconds;
    }

    // ───────────────────────── The bow, the shield and the broom ─────────────────────────

    /// <summary>Which way the bow points, in radians; and how long a shot takes, with the moment the string is let go.</summary>
    public float AimAngle;
    public const float ShotDuration = 0.4f, ShotLoose = 0.22f;

    void DrawBow(SpriteBatch sb, Vector2 cam)
    {
        if (Sprites.BowDraw.Length < 3) return;
        float t = _swingTotal - SwingTimer;
        var tex = Sprites.BowDraw[SwingTimer <= 0 || t > ShotLoose ? 0 : t < ShotLoose * 0.4f ? 1 : 2];
        var dir = new Vector2(MathF.Cos(AimAngle), MathF.Sin(AimAngle));
        var hand = Pos - cam + dir * 6 + new Vector2(0, -10 - Z);
        // Pointing left it's turned over, so the string side stays in the right light.
        bool over = dir.X < -0.01f;
        sb.Draw(tex, new Vector2(MathF.Round(hand.X), MathF.Round(hand.Y)), null, Color.White, AimAngle, new Vector2(9, 8), 1, over ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
    }

    float _shieldT;
    Vector2 _shieldDir;

    /// <summary>Wyn's shield jumps in front of the farmer, on the side the blow comes from.</summary>
    public void TakeOnShield(Vector2 from)
    {
        _shieldT = 0.6f;
        _shieldDir = from;
        Bounce.Kick(-1.8f);
    }

    void DrawShield(SpriteBatch sb, Vector2 feet)
    {
        // It's there at once, gives with the blow, and is gone again.
        float k = _shieldT / 0.6f, give = MathF.Max(0, (k - 0.75f) * 4) * 3;
        var at = feet + _shieldDir * (10 - give) + new Vector2(0, -10 - Z + MathF.Max(0, _shieldDir.Y) * 3);
        var tex = Sprites.Icon(Heirlooms.Shield);
        float fade = MathF.Min(1, k * 3);
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 14, (int)at.Y - 14, 28, 28), new Color(150, 196, 255, 0) * (0.7f * k));
        sb.Draw(tex, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), null, Color.White * fade, 0, new Vector2(8, 8), 1 + 0.25f * MathF.Max(0, (k - 0.8f) * 5), SpriteEffects.None, 0);
    }

    /// <summary>On the witch's broom: quick and quiet, over water and fences and bushes. Trees and houses are in the way.</summary>
    public bool Riding { get; private set; }

    public const float RideSpeed = 196f;
    const float RideHeight = 13;

    public void GetOnBroom()
    {
        if (Sitting) StandUp();
        Posing = Pose.None;
        SwingTimer = 0;
        _roll = -1;
        _vz = 0;
        Riding = true;
        Bounce.Kick(2.2f);
    }

    /// <summary>Off the broom, wherever they are: down on the feet from where it hovered.</summary>
    public void GetOffBroom()
    {
        if (!Riding) return;
        Riding = false;
        _vz = 0;
        _doubleUsed = true;
        _footStale = true;
        _vel *= 0.3f;
        if (Z <= 0) Z = 0.01f;
    }

    /// <summary>For other farmers: on it or off it, as their game says.</summary>
    public void RideAs(bool riding)
    {
        if (riding && !Riding) GetOnBroom();
        else if (!riding && Riding) GetOffBroom();
    }

    /// <summary>The bristles, in world pixels: where the sparks come off.</summary>
    public Vector2 BroomTail => Pos + Dir switch { 2 => new Vector2(15, -5), 3 => new Vector2(-15, -5), 1 => new Vector2(0, 1), _ => new Vector2(0, -12) } - new Vector2(0, Z);

    void Fly(float dt, Vector2 move, bool run, bool steering, World w)
    {
        SwingTimer = 0;
        Skidded = Running = OnIce = Gliding = false;
        float hover = RideHeight + MathF.Sin(_clock * 2.6f) * 1.6f;
        Z += (hover - Z) * (1 - MathF.Exp(-6 * dt));
        // It gathers speed and leans into its turns; let go of the keys and it drifts to a stop.
        var want = steering ? move * RideSpeed * (run ? 1.25f : 1) : Vector2.Zero;
        _vel = Vector2.Lerp(_vel, want, 1 - MathF.Exp(-(steering ? 4.2f : 2.8f) * dt));
        if (!steering && _vel.LengthSquared() < 25) _vel = Vector2.Zero;
        if (steering) FaceMove(move);
        Moving = _vel != Vector2.Zero;
        var d = _vel * dt;
        // Each way by itself, so it slides along the edge of a wood instead of sticking to it.
        if (FlightClear(w, Pos.X + d.X, Pos.Y) || !FlightClear(w, Pos.X, Pos.Y)) Pos.X += d.X;
        else _vel.X *= -0.2f;
        if (FlightClear(w, Pos.X, Pos.Y + d.Y) || !FlightClear(w, Pos.X, Pos.Y)) Pos.Y += d.Y;
        else _vel.Y *= -0.2f;
        Pos.X = Math.Clamp(Pos.X, w.MinX * World.Tile + 6, w.Width * World.Tile - 6);
        Pos.Y = Math.Clamp(Pos.Y, (w.Horizon + 1) * World.Tile + 4, w.Height * World.Tile - 6);
        Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
        _footStale = false;
    }

    static bool FlightClear(World w, float x, float y)
    {
        int ty = (int)MathF.Floor((y - 2) / World.Tile);
        return !Physics.StopsFlight(w, (int)MathF.Floor((x - 5) / World.Tile), ty) && !Physics.StopsFlight(w, (int)MathF.Floor((x + 5) / World.Tile), ty);
    }

    void DrawRiding(SpriteBatch sb, Vector2 feet, Appearance look)
    {
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = HurtFlash > 0 && (int)(HurtFlash * 16) % 2 == 0 ? _shieldT > 0 ? new Color(205, 224, 255) : new Color(255, 150, 150) : Color.White;
        var seat = new Vector2(feet.X, feet.Y - MathF.Round(Z) - 4);
        var src = Sprites.FarmerFrame(Dir, Sprites.PoseSit);
        // The nose of the broom goes up when it climbs the screen and down when it comes back; sideways it banks.
        float tilt = Dir >= 2 ? Math.Clamp(_vel.Y / RideSpeed, -1, 1) * (Dir == 3 ? 0.2f : -0.2f) : Math.Clamp(_vel.X / RideSpeed, -1, 1) * 0.16f;
        void Farmer() => sb.Draw(Sprites.FarmerSheet(look), seat + new Vector2(0, 5), src, tint, tilt * 0.6f, new Vector2(8, 25), 1, fx, 0);
        switch (Dir)
        {
            case 2 or 3:
                sb.Draw(Sprites.BroomSide, seat, null, tint, tilt, new Vector2(Dir == 2 ? Sprites.BroomSide.Width - 17 : 17, 6), 1, fx, 0);
                Farmer();
                break;
            case 0:
                sb.Draw(Sprites.BroomFar, seat + new Vector2(0, -3), null, tint, tilt, new Vector2(Sprites.BroomFar.Width / 2f, 6), 1, fx, 0);
                Farmer();
                sb.Draw(Sprites.BroomNose, seat + new Vector2(0, 1), null, tint, -tilt * 2, new Vector2(Sprites.BroomNose.Width / 2f, 1), 1, fx, 0);
                break;
            default:
                Farmer();
                sb.Draw(Sprites.BroomTail, seat + new Vector2(0, 1), null, tint, -tilt * 2, new Vector2(Sprites.BroomTail.Width / 2f, 1), 1, fx, 0);
                break;
        }
        if (_shieldT > 0) DrawShield(sb, feet);
        if (Smoking > 0) {
            var lips = new Vector2(feet.X, seat.Y + 5 - 25 + 4 + Sprites.HeadSink(Sprites.PoseSit));
            Play.Emotes.DrawCigarette(sb, lips, Dir, _clock, false, _smokeSeed, _vel * -0.12f);
            if (SinceDrag < 1.7f) Play.Emotes.DrawExhale(sb, lips + new Vector2(Dir == 2 ? -3 : Dir == 3 ? 3 : 0, 10), Dir, SinceDrag, _vel * -0.12f);
        }
    }

    int Frame
    {
        get
        {
            if (Trophy != null && Posing == Pose.None) return Sprites.PoseCheerA;
            switch (Posing)
            {
                case Pose.Sit:
                case Pose.SitGround: return Sprites.PoseSit;
                case Pose.Wave: return (int)(_poseT * 6) % 2 == 0 ? Sprites.PoseWaveA : Sprites.PoseWaveB;
                case Pose.Crouch:
                case Pose.Cook: return Sprites.PoseCrouch;
                case Pose.Reach: return Sprites.PoseWaveA;
                case Pose.Lie: return Sprites.PoseBlink;
                case Pose.Emote: return Play.Emotes.FrameOf(Emoting, EmoteT);
            }
            int f = InAir ? (Falling ? Sprites.PoseAir : 1)
                : !Moving ? (_blink < 0 && SwingTimer <= 0 ? Sprites.PoseBlink : 0)
                : ((int)(_anim * 7.5f) % 4) switch { 0 => 1, 2 => 2, _ => 0 };
            // Something to play, held in front or at the lips.
            if (Plays != null)
                return Core.Minstrel.Of(Plays) is { Blown: true }
                    ? f switch { 1 => Sprites.PoseMouthA, 2 => Sprites.PoseMouthB, Sprites.PoseAir => Sprites.PoseMouthAir, _ => Sprites.PoseMouth }
                    : f switch { 1 => Sprites.PoseHoldA, 2 => Sprites.PoseHoldB, Sprites.PoseAir => Sprites.PoseHoldAir, _ => Sprites.PoseHold };
            // A hand at the mouth, whatever the feet are doing.
            if (Mouth != Play.Emote.None && HandFree && Play.Emotes.FrameOf(Mouth, MouthT) != 0)
                return f switch { 1 => Sprites.PoseMouthA, 2 => Sprites.PoseMouthB, Sprites.PoseAir => Sprites.PoseMouthAir, _ => Sprites.PoseMouth };
            // From the side, a torch is held out in front.
            if (TorchShown && Dir >= 2 && f != Sprites.PoseAir) f = Sprites.PoseTorch + (f == Sprites.PoseBlink ? 0 : f);
            return f;
        }
    }

    /// <summary>How far the body has dipped in this step: 1 in the walking frames with a foot forward.</summary>
    int BodyBob => Frame is 1 or 2 || Frame == Sprites.PoseTorch + 1 || Frame == Sprites.PoseTorch + 2 ? 1 : 0;

    public Rectangle Bounds => new((int)Pos.X - 7, (int)(Pos.Y - Z) - 24, 14, 26);

    /// <summary>How the farmer looks: set from the save.</summary>
    public Appearance Look = new();

    public float SortY => Doorway is { WallFoot: { } foot } ? foot + 0.5f
        : Posing == Pose.Lie ? _bed.Y * World.Tile + 17 : Posing == Pose.Sit ? _seatSort : Pos.Y + (_hopping || Soaring ? 14 : 0); // over the bush (or the treetop), not behind it

    /// <summary>
    /// Set while the scene walks the farmer through a doorway: the plain walking figure in this frame,
    /// darkening and fading into the doorway the deeper in they are (0 outside, 1 gone). At a building
    /// outdoors they're drawn just in front of it (WallFoot), so the dark of the doorway shows round them.
    /// </summary>
    public DoorStep? Doorway;

    public readonly record struct DoorStep(int Frame, float Depth, float? WallFoot);

    public void Draw(SpriteBatch sb, Vector2 cam) => Draw(sb, cam, Look);

    /// <summary>
    /// 0 normally; rising toward 1 the farmer thins into a column of light (travelling by
    /// waystone), and at 1 is gone.
    /// </summary>
    public float Vanish;

    public void Draw(SpriteBatch sb, Vector2 cam, Appearance look)
    {
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        if (Vanish > 0)
        {
            DrawVanishing(sb, feet, look);
            return;
        }
        if (Doorway is { } step)
        {
            DrawDoorStep(sb, cam, feet, look, step);
            return;
        }
        // The shadow stays on the ground and shrinks while jumping. On a seat, the seat has its own.
        float shrink = Math.Clamp(Z / 40f, 0, 0.45f);
        int sw = (int)(12 * (1 - shrink)), sh = Math.Max(3, (int)(6 * (1 - shrink)));
        bool wade = Wading && !Rolling && Vanish <= 0;
        if (Posing is not (Pose.Sit or Pose.Lie) && !wade && !Swimming)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - sw / 2, (int)feet.Y - 2, sw, sh), Color.Black * (0.35f - shrink * 0.3f));
            Sun.Smudge(sb, feet, 10 * (1 - shrink), 26, 1 - shrink);
        }

        if (Posing == Pose.Lie)
        {
            DrawInBed(sb, cam, look);
            return;
        }
        if (Rolling)
        {
            // Tucked into a ball and turning over once: forwards to the right, backwards to the left.
            float k = RollProgress;
            float turn = (_rollDir.X < -0.1f || (MathF.Abs(_rollDir.X) <= 0.1f && Dir == 2) ? -1 : 1) * k * MathHelper.TwoPi;
            var rsrc = Sprites.FarmerFrame(Dir, 1);
            var rfx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float squash = 0.82f + 0.1f * MathF.Abs(MathF.Cos(k * MathHelper.TwoPi));
            sb.Draw(Sprites.FarmerSheet(look), feet - new Vector2(0, 9), rsrc, Color.White, turn, new Vector2(8, 16), new Vector2(0.95f, squash), rfx, 0);
            return;
        }

        if (Swimming)
        {
            DrawSwimming(sb, feet, look);
            return;
        }
        if (Riding)
        {
            DrawRiding(sb, feet, look);
            return;
        }
        if (OnHorse)
        {
            DrawOnHorse(sb, feet, look);
            return;
        }

        // Sitting on the grass, the seat of the pose is the ground itself.
        float lower = Posing == Pose.SitGround ? 3 : 0;
        // Running, both feet leave the ground between strides.
        float lift = Running && Moving && !InAir && Frame is 0 or Sprites.PoseTorch or Sprites.PoseMouth or Sprites.PoseHold ? 1 : 0;
        var at = new Vector2(feet.X - 8, feet.Y - 25 - MathF.Round(Z) + lower - lift);
        bool emoting = Posing == Pose.Emote;
        if (emoting) at += Play.Emotes.Offset(Emoting, EmoteT);
        if (Tipsy > 0) at.X += MathF.Round(MathF.Sin(_clock * 2.2f) * MathF.Min(1.5f, Tipsy / 20f));
        bool swinging = SwingTimer > 0 && _swingItem != null;
        string? tool = swinging ? _swingItem : Holding;
        var kind = swinging ? _swingTool : ToolType.FishingRod;
        float e = swinging ? SwingProgress : 1;
        if (Sitting || Posing is Pose.Wave or Pose.Emote || Trophy != null || Plays != null) tool = null; // hands are busy
        // Between swings the chosen tool is carried small at the side.
        string? carried = tool == null && !Sitting && Trophy == null && Posing is not (Pose.Wave or Pose.Crouch or Pose.Emote)
            && Mouth is not (Play.Emote.Eat or Play.Emote.Drink or Play.Emote.Blow) && Plays == null ? Carrying : null;
        // The roasting stick is held out in front instead, with whatever is on it.
        bool stick = carried == "roasting_stick" && !swinging;
        if (stick) carried = null;
        if (carried != null && CarryHand.Behind) DrawCarried(sb, cam, carried);
        if (tool != null && Dir == 1) DrawTool(sb, cam, tool, kind, e);
        if (TorchShown && TorchHand.Behind) DrawHandTorch(sb, cam);
        var src = Sprites.FarmerFrame(Dir, Frame);
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = HurtFlash > 0 && (int)(HurtFlash * 16) % 2 == 0 ? _shieldT > 0 ? new Color(205, 224, 255) : new Color(255, 150, 150) : Color.White;
        if (_shieldT > 0 && _shieldDir.Y < -0.4f) DrawShield(sb, feet);
        if (wade)
        {
            // Legs under the water: the body sinks a little and ends at the waterline, which laps round it.
            src.Height -= WadeCut;
            sb.Draw(Sprites.FarmerSheet(look), at + new Vector2(0, 2), src, tint, 0, Vector2.Zero, 1, fx, 0);
            DrawWaterline(sb, new Vector2(feet.X, at.Y + 2 + src.Height));
        }
        else
        {
            // Anchored at the feet, so a squash flattens toward the ground and a stretch reaches up.
            Bounce.Step(Pos);
            Bounce.Draw(sb, Sprites.FarmerSheet(look), at + new Vector2(8, 25), src, new Vector2(8, 25), tint, fx);
        }
        if (carried != null && !CarryHand.Behind) DrawCarried(sb, cam, carried);
        if (tool != null && Dir != 1) DrawTool(sb, cam, tool, kind, e);
        if (TorchShown && !TorchHand.Behind) DrawHandTorch(sb, cam);
        if (swinging && _swingTool == ToolType.WateringCan) DrawPour(sb, cam, e);
        if (Trophy != null)
        {
            // Held high in both hands, wriggling, with a glint or two.
            float wob = MathF.Round(MathF.Sin(_clock * 14));
            var held = new Vector2(MathF.Round(feet.X) - 8 + wob * 0.5f, at.Y - 11);
            sb.Draw(Sprites.Icon(Trophy), held, Color.White);
            if ((int)(_clock * 5) % 3 == 0) sb.Fill(held.X + 3 + (int)(_clock * 5) % 9, held.Y + 2, 1, 1, Color.White);
        }
        if (Posing == Pose.Cook) DrawSkewer(sb, cam);
        if (_shieldT > 0 && _shieldDir.Y >= -0.4f) DrawShield(sb, feet);
        // Sitting or crouching, the head is lower down in the frame: whatever is at the mouth goes with it.
        var head = new Vector2(feet.X, at.Y + 4 + Sprites.HeadSink(Frame));
        if (stick) DrawRoastStick(sb, head);
        if (emoting)
        {
            if (Emoting == Play.Emote.Guitar) Play.Emotes.DrawGuitar(sb, head, Dir, EmoteT);
            if (Emoting == Play.Emote.Fiddle) Play.Emotes.DrawFiddle(sb, new Vector2(feet.X, at.Y + Sprites.FarmerH), Dir, EmoteT);
            Play.Emotes.DrawOver(sb, Emoting, EmoteT, head, Dir, EmoteCount);
        }
        if (Plays != null) HeldMusic.Draw(sb, Plays, head, Dir, PlayT, NoteT);
        if (Mouth == Play.Emote.Blow && Treat != null) HeldMusic.DrawHorn(sb, Treat, head, Dir, MouthT);
        if (Mouth == Play.Emote.Drink && Treat is null or "beer")
        {
            Play.Emotes.DrawMug(sb, head, Dir, MouthT, Play.Emotes.FrameOf(Mouth, MouthT) != 0);
            Play.Emotes.DrawOver(sb, Mouth, MouthT, head, Dir, EmoteCount);
        }
        else if (Mouth is Play.Emote.Eat or Play.Emote.Drink && Treat != null) Play.Emotes.DrawTreat(sb, head, Dir, MouthT, Treat, Mouth == Play.Emote.Drink);
        // On the run the smoke trails behind.
        var wind = _vel * -0.16f;
        if (Smoking > 0)
        {
            bool inHand = Mouth == Play.Emote.Puff && HandFree && !Moving && MouthT is >= 1.0f and < 1.2f;
            Play.Emotes.DrawCigarette(sb, head, Dir, _clock, inHand, _smokeSeed, wind);
        }
        if (SinceDrag < 1.7f) Play.Emotes.DrawExhale(sb, head + new Vector2(Dir == 2 ? -3 : Dir == 3 ? 3 : 0, 10), Dir, SinceDrag, wind);
    }

    /// <summary>Keeps two smokers' curls of smoke from moving alike, and one smoker's in one piece while they walk.</summary>
    readonly int _smokeSeed = Random.Shared.Next(100);

    /// <summary>The roasting stick held out in front, the meat on its tip browning as it cooks.</summary>
    void DrawRoastStick(SpriteBatch sb, Vector2 head)
    {
        float side = Dir == 2 ? -1 : 1;
        var hand = Dir switch { 0 => head + new Vector2(5, 17), 1 => head + new Vector2(-6, 16), _ => head + new Vector2(side * 4, 15) };
        float angle = Dir switch { 0 => 1.15f, 1 => -1.9f, _ => 0.02f };
        if (Dir == 2) angle = MathF.PI - angle;
        var tipDir = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        sb.Draw(Sprites.RoastStick, new Vector2(MathF.Round(hand.X), MathF.Round(hand.Y)), null, Color.White, angle, new Vector2(0, 2f), 1, SpriteEffects.None, 0);
        if (Skewer == null) return;
        var tip = hand + tipDir * 15;
        Color raw = Hex(0xC8505A), done = Hex(0xB0682E), burnt = Hex(0x2E2018);
        var col = Roast < 1 ? Color.Lerp(raw, done, Roast) : Color.Lerp(done, burnt, Math.Clamp((Roast - 1) / (Burnt - 1), 0, 1));
        var light = Color.Lerp(col, Color.White, 0.25f);
        int mx = (int)MathF.Round(tip.X), my = (int)MathF.Round(tip.Y);
        sb.Fill(new Rectangle(mx - 3, my - 2, 7, 5), Hex(0x2B1D14));
        sb.Fill(new Rectangle(mx - 2, my - 3, 5, 7), Hex(0x2B1D14));
        sb.Fill(new Rectangle(mx - 2, my - 2, 5, 5), col);
        sb.Fill(new Rectangle(mx - 1, my - 2, 2, 1), light);
        sb.Fill(new Rectangle(mx - 2, my - 1, 1, 1), light);
        sb.Fill(new Rectangle(mx + 1, my + 1, 2, 1), Color.Lerp(col, Color.Black, 0.3f));
    }

    /// <summary>Where the meat on the roasting stick is, in world pixels (for the fire to cook it).</summary>
    public Vector2 StickTip
    {
        get
        {
            float side = Dir == 2 ? -1 : 1;
            var head = Pos - new Vector2(0, 25 + Z - 4);
            var hand = Dir switch { 0 => head + new Vector2(5, 17), 1 => head + new Vector2(-6, 16), _ => head + new Vector2(side * 4, 15) };
            float angle = Dir switch { 0 => 1.15f, 1 => -1.9f, _ => 0.02f };
            if (Dir == 2) angle = MathF.PI - angle;
            return hand + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 15;
        }
    }

    /// <summary>In bed, seen from above: the face on the pillow, eyes shut, and the quilt over the rest, rising as they breathe.</summary>
    void DrawInBed(SpriteBatch sb, Vector2 cam, Appearance look)
    {
        var bed = Sprites.Placed[_bedKind][0];
        float top = _bed.Y * World.Tile + World.Tile - 28 - cam.Y, left = _bed.X * World.Tile - cam.X;
        var at = new Vector2(MathF.Round(left), MathF.Round(top));
        sb.Draw(Sprites.FarmerSheet(look), at + new Vector2(0, -2), Sprites.FarmerFrame(0, Sprites.PoseBlink), Color.White);
        int breathe = MathF.Sin(_clock * 1.7f) > 0.3f ? 1 : 0;
        // (Every bed's quilt begins at the same height over its foot, however tall its headboard is.)
        int from = bed.Height - Sprites.BedQuilt;
        sb.Draw(bed, at + new Vector2(8 - bed.Width / 2, 13 - breathe), new Rectangle(0, from, bed.Width, 13 + breathe), Color.White);
    }

    /// <summary>The skewer held over the fire while cooking, the meat browning, turned now and then.</summary>
    void DrawSkewer(SpriteBatch sb, Vector2 cam)
    {
        var d = DirOffset(Dir).ToVector2();
        var hand = Pos - cam + new Vector2(d.X * 4, -7 + d.Y * 2);
        var tip = hand + new Vector2(d.X * 11, d.Y * 7 - 2 + (Dir == 0 ? 2 : 0));
        int n = (int)Vector2.Distance(hand, tip);
        for (int i = 0; i <= n; i++)
        {
            var p = Vector2.Lerp(hand, tip, i / (float)Math.Max(1, n));
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(120, 84, 50));
        }
        float done = 1 - Math.Clamp(_poseT / 1.6f, 0, 1);
        var meat = Color.Lerp(new Color(200, 90, 80), new Color(120, 60, 30), done);
        int turn = (int)(_clock * 3) % 2;
        sb.Fill(MathF.Round(tip.X - 2), MathF.Round(tip.Y - 2 + turn), 4, 3, meat);
        sb.Fill(MathF.Round(tip.X - 1), MathF.Round(tip.Y - 2 + turn), 2, 1, Color.Lerp(meat, Color.White, 0.3f));
    }

    void DrawDoorStep(SpriteBatch sb, Vector2 cam, Vector2 feet, Appearance look, DoorStep step)
    {
        float d = Math.Clamp(step.Depth, 0, 1);
        if (d >= 1) return;
        if (d < 0.4f)
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 6), Color.Black * (0.35f * (1 - d / 0.4f)));
        float fade = 1 - MathF.Max(0, (d - 0.5f) / 0.5f);
        var tint = Color.Lerp(Color.White, new Color(20, 14, 12), d * 0.85f) * (fade * fade * (3 - 2 * fade));
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        // The torch and the carried tool go through the door with them, in the same dark.
        bool torch = TorchShown;
        string? carried = Carrying is { } c && c != "roasting_stick" ? c : null;
        int f = torch && Dir >= 2 ? Sprites.PoseTorch + step.Frame : step.Frame;
        if (carried != null && CarryHand.Behind) DrawCarried(sb, cam, carried, tint);
        if (torch && TorchHand.Behind) DrawHandTorch(sb, cam, tint);
        sb.Draw(Sprites.FarmerSheet(look), new Vector2(feet.X - 8, feet.Y - 25), Sprites.FarmerFrame(Dir, f), tint, 0, Vector2.Zero, 1, fx, 0);
        if (carried != null && !CarryHand.Behind) DrawCarried(sb, cam, carried, tint);
        if (torch && !TorchHand.Behind) DrawHandTorch(sb, cam, tint);
    }

    /// <summary>Thinner, taller, paler and fainter as <see cref="Vanish"/> rises.</summary>
    void DrawVanishing(SpriteBatch sb, Vector2 feet, Appearance look)
    {
        float v = Math.Clamp(Vanish, 0, 1);
        if (v >= 1) return;
        float k = 1 - v;
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 6), Color.Black * (0.35f * k));
        var src = Sprites.FarmerFrame(Dir, Frame);
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = Color.Lerp(Color.White, new Color(170, 255, 245), Math.Min(1, v * 2.5f)) * Math.Min(1, k * 1.6f);
        var scale = new Vector2(1 - v * 0.75f, 1 + v * 0.45f);
        sb.Draw(Sprites.FarmerSheet(look), feet - new Vector2(0, MathF.Round(Z) + v * 6), src, tint, 0, new Vector2(8, 25), scale, fx, 0);
    }

    /// <summary>A stream of drops arcing from the can's spout to the soil in front.</summary>
    void DrawPour(SpriteBatch sb, Vector2 cam, float e)
    {
        if (e < 0.2f) return;
        float flow = Math.Clamp((e - 0.2f) / 0.25f, 0, 1);
        var (hand, deg, fx) = ToolPose(ToolType.WateringCan, e);
        var spoutLocal = fx == SpriteEffects.None ? new Vector2(11, -6) : new Vector2(-11, -6);
        float r = MathHelper.ToRadians(deg);
        var spout = Pos + hand + new Vector2(spoutLocal.X * MathF.Cos(r) - spoutLocal.Y * MathF.Sin(r),
            spoutLocal.X * MathF.Sin(r) + spoutLocal.Y * MathF.Cos(r));
        var ground = Pos + DirOffset(Dir).ToVector2() * World.Tile + new Vector2(0, -2);
        for (int i = 0; i < 7; i++)
        {
            float k = (_clock * 3.2f + i / 7f) % 1;
            if (k > flow) continue;
            var p = Vector2.Lerp(spout, ground, k) + new Vector2(0, -MathF.Sin(k * MathF.PI) * 3 + k * k * 4);
            var c = i % 3 == 0 ? new Color(220, 240, 255) : new Color(120, 180, 230);
            sb.Fill(MathF.Round(p.X - cam.X), MathF.Round(p.Y - cam.Y), 1, i % 2 == 0 ? 2 : 1, c * 0.9f);
        }
    }

    /// <summary>The rod held out while waiting for a bite, or null.</summary>
    public string? Holding;

    /// <summary>A lit torch in the other hand: set by the scene when it's dark and the torch slot has one.</summary>
    public bool TorchLit;

    /// <summary>Whether the torch can be seen: not while waving or crouching, when that hand is busy.</summary>
    public bool TorchShown => TorchLit && Plays == null && Posing is not (Pose.Wave or Pose.Crouch);

    /// <summary>
    /// How the torch is held: the hand, from the feet; whether the torch is behind the body; and how
    /// far it leans, in degrees. Facing us or away it's in the hand at one side. From the side the
    /// arm is held out in front (see <see cref="Sprites.PoseTorch"/>) and the torch leans forward, so
    /// the flame goes ahead of the face; it's drawn behind so the hand closes over the stick.
    /// </summary>
    (Vector2 Hand, bool Behind, float Lean) TorchHand => (Dir, Sitting) switch
    {
        (0, _) => (new Vector2(-6, -5 + TorchBob), false, 0),
        (1, _) => (new Vector2(5, -5 + TorchBob), true, 0),
        (_, true) => (new Vector2(Dir == 2 ? -1 : 1, -6), false, 0),
        (2, _) => (new Vector2(-6, -5 + BodyBob), true, -40),
        _ => (new Vector2(5, -5 + BodyBob), true, 40),
    };

    /// <summary>The point of the torch sprite the hand holds: the stick, just under its sleeve.</summary>
    static readonly Vector2 TorchGrip = new(4, 11);

    /// <summary>The selected tool, carried small in the other hand between swings; set by the scene.</summary>
    public string? Carrying;

    /// <summary>
    /// Where the carried tool hangs, from the feet; whether it's behind the body; and how far it
    /// leans. From the side it points forward, below the face; with a torch held out in front, the
    /// tool is in the far hand, behind.
    /// </summary>
    (Vector2 Hand, bool Behind, float Lean) CarryHand => Dir switch
    {
        0 => (new Vector2(5, -4), false, 0),
        1 => (new Vector2(-6, -4), true, 0),
        2 => (new Vector2(0, -4 + BodyBob), TorchShown, -35),
        _ => (new Vector2(-1, -4 + BodyBob), TorchShown, 35),
    };

    /// <summary>How big a carried tool is drawn, next to its size in a swing.</summary>
    const float CarryScale = 0.6f;

    void DrawCarried(SpriteBatch sb, Vector2 cam, string item, Color? tint = null)
    {
        // (A bow is held by its middle, with nothing on the string.)
        bool bow = item == Heirlooms.Bow && Sprites.BowDraw.Length > 0;
        var icon = bow ? Sprites.BowDraw[0] : Sprites.Icon(item);
        // Tool icons lie corner to corner, the handle's end at the bottom left: hold it there.
        bool flip = Dir == 2 || Dir == 1;
        var origin = bow ? new Vector2(flip ? 6 : 10, 8) : flip ? new Vector2(12, 13) : new Vector2(3, 13);
        var (hand, _, lean) = CarryHand;
        float bob = Dir < 2 && Moving && Posing == Pose.None ? (int)(_anim * 7.5f + 1) % 2 : 0;
        var grip = Pos - cam + hand + new Vector2(0, -MathF.Round(Z) + HandDrop + bob);
        // Just taken out of the bag: it comes up from the hip, small and tilted, into the hand.
        float k = _drawT / DrawTime;
        k = k * k * (3 - 2 * k);
        grip += new Vector2((flip ? 2 : -2) * k, 8 * k);
        float scale = CarryScale * (1 - 0.45f * k);
        sb.Draw(icon, new Vector2(MathF.Round(grip.X), MathF.Round(grip.Y)), null, tint ?? Color.White, MathHelper.ToRadians(lean) + k * (flip ? -1.4f : 1.4f), origin,
            scale, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>How far the hands drop in the sitting poses.</summary>
    float HandDrop => Posing switch { Pose.SitGround => 7, Pose.Sit => 4, _ => 0 };

    float TorchBob => Moving && Posing == Pose.None ? (int)(_anim * 7.5f) % 2 : 0;

    /// <summary>The middle of the carried torch's flame, in world pixels: where its light comes from.</summary>
    public Vector2 TorchFlame
    {
        get
        {
            var (hand, _, lean) = TorchHand;
            var flame = new Vector2(Dir == 2 ? -1 : 1, -5.5f); // from the grip, upright
            float r = MathHelper.ToRadians(lean);
            var turned = new Vector2(flame.X * MathF.Cos(r) - flame.Y * MathF.Sin(r), flame.X * MathF.Sin(r) + flame.Y * MathF.Cos(r));
            return Pos + hand + turned + new Vector2(0, -MathF.Round(Z) + HandDrop);
        }
    }

    void DrawHandTorch(SpriteBatch sb, Vector2 cam, Color? tint = null)
    {
        var frames = Sprites.HandTorch;
        if (frames.Length == 0) return;
        var tex = frames[(int)(_clock * 8) % frames.Length];
        var (hand, _, lean) = TorchHand;
        var grip = Pos - cam + hand + new Vector2(0, -MathF.Round(Z) + HandDrop);
        sb.Draw(tex, new Vector2(MathF.Round(grip.X), MathF.Round(grip.Y)), null, tint ?? Color.White, MathHelper.ToRadians(lean),
            TorchGrip, 1, Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>Time left of the red flash after a night monster's blow: no more harm comes until it's over.</summary>
    public float HurtFlash;

    float SwingProgress
    {
        get
        {
            float p = 1 - SwingTimer / _swingTotal;
            return 1 - (1 - p) * (1 - p); // ease out
        }
    }

    /// <summary>Where the tool is held and how it is turned, for a swing that is e (0..1) of the way through.</summary>
    (Vector2 Hand, float Deg, SpriteEffects Fx) ToolPose(ToolType tool, float e)
    {
        bool can = tool == ToolType.WateringCan;
        bool rod = tool == ToolType.FishingRod;
        Vector2 hand;
        float deg;
        var fx = SpriteEffects.None;
        switch (Dir)
        {
            case 3:
                hand = new Vector2(5, -10);
                deg = can ? 20 + e * 25 : rod ? MathHelper.Lerp(-80, 30, e) : MathHelper.Lerp(-70, 70, e);
                break;
            case 2:
                hand = new Vector2(-5, -10);
                fx = SpriteEffects.FlipHorizontally;
                deg = can ? -20 - e * 25 : rod ? MathHelper.Lerp(80, -30, e) : MathHelper.Lerp(70, -70, e);
                break;
            case 0:
                hand = new Vector2(4, -9);
                deg = can ? 60 + e * 20 : rod ? MathHelper.Lerp(-60, 150, e) : MathHelper.Lerp(-40, 135, e);
                break;
            default:
                hand = new Vector2(3, -15);
                deg = can ? -20 : rod ? MathHelper.Lerp(60, -20, e) : MathHelper.Lerp(50, -60, e);
                break;
        }
        if (tool is ToolType.Scythe or ToolType.Sword) deg *= 1.2f;
        // A fish on the line bows the rod down toward the water.
        if (rod && SwingTimer <= 0 && RodBend != 0) deg += Dir is 2 or 1 ? -RodBend : RodBend;
        if (tool == ToolType.Staff)
        {
            // Lifted back over the shoulder, then pointed out the way the spell goes.
            float k = e < 0.35f ? -e / 0.35f : -1 + (e - 0.35f) / 0.65f * 1.6f;
            deg = Dir switch { 3 => 18 + k * 45, 2 => -18 - k * 45, 0 => 105 + k * 50, _ => -69 + k * 40 };
        }
        return (hand, deg, fx);
    }

    /// <summary>The sword's arc, which runs the other way on every other slash.</summary>
    (Vector2 Hand, float Deg, SpriteEffects Fx) SwordPose(float e) => ToolPose(ToolType.Sword, _slashFlip ? e : 1 - e);

    /// <summary>The tip of the fishing rod held out, in world pixels: where the line starts.</summary>
    public Vector2 RodTip
    {
        get
        {
            var (hand, deg, fx) = ToolPose(ToolType.FishingRod, 1);
            var tip = fx == SpriteEffects.None ? new Vector2(11, -12) : new Vector2(-11, -12);
            float r = MathHelper.ToRadians(deg);
            var turned = new Vector2(tip.X * MathF.Cos(r) - tip.Y * MathF.Sin(r), tip.X * MathF.Sin(r) + tip.Y * MathF.Cos(r));
            return Pos + hand + turned - new Vector2(0, Z);
        }
    }

    void DrawTool(SpriteBatch sb, Vector2 cam, string item, ToolType tool, float e)
    {
        if (item == Heirlooms.Bow)
        {
            DrawBow(sb, cam);
            return;
        }
        bool sword = tool == ToolType.Sword && SwingTimer > 0;
        var icon = Sprites.Icon(item);
        if (sword && e > 0.05f && e < 0.95f)
        {
            // A pale streak trailing the blade through its arc.
            for (int i = 3; i >= 1; i--)
            {
                float back = Math.Max(0, e - i * 0.09f);
                var (gh, gd, gfx) = SwordPose(back);
                var go = gfx == SpriteEffects.None ? new Vector2(3, 13) : new Vector2(12, 13);
                var gp = Pos - cam + gh - new Vector2(0, Z);
                sb.Draw(icon, new Vector2(MathF.Round(gp.X), MathF.Round(gp.Y)), null, new Color(210, 235, 255, 0) * (0.28f / i),
                    MathHelper.ToRadians(gd), go, 1, gfx, 0);
            }
        }
        var (hand, deg, fx) = sword ? SwordPose(e) : ToolPose(tool, e);
        var origin = fx == SpriteEffects.None ? new Vector2(3, 13) : new Vector2(12, 13);
        var pos = Pos - cam + hand - new Vector2(0, Z) + new Vector2(0, Posing == Pose.Crouch ? 3 : 0);
        sb.Draw(icon, new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)), null, Color.White,
            MathHelper.ToRadians(deg), origin, 1, fx, 0);
    }
}

/// <summary>Pebble, a friendly mountain goat who wanders the meadow.</summary>
public sealed class Goat : IActor
{
    /// <summary>Squash and stretch: breathing, steps, hops and hits.</summary>
    readonly Bounce _bounce = new(Random.Shared.Next(100));
    public float SortY => Pos.Y;

    public Vector2 Pos;
    Vector2 _target;
    float _wait = 2;
    float _anim;
    bool _faceLeft;
    bool _moving;
    float _bleatCooldown;
    readonly Random _rng = new(17);
    public TileRect Area = new(74, 8, 12, 8);

    public void PlaceAt(int tx, int ty)
    {
        Pos = new Vector2(tx * 16 + 8, ty * 16 + 10);
        _target = Pos;
        _wait = 1;
    }

    public bool Near(Point tile) => Vector2.Distance(Pos, new Vector2(tile.X * 16 + 8, tile.Y * 16 + 8)) < 15;

    public void Update(float dt, World w, Action? bleat)
    {
        _bleatCooldown -= dt;
        if (_wait > 0)
        {
            _wait -= dt;
            _moving = false;
            if (_wait <= 0) PickTarget(w);
            return;
        }
        var d = _target - Pos;
        if (d.Length() < 2)
        {
            _wait = 2 + (float)_rng.NextDouble() * 5;
            if (_rng.NextDouble() < 0.12 && _bleatCooldown <= 0)
            {
                bleat?.Invoke();
                _bleatCooldown = 20;
            }
            return;
        }
        d.Normalize();
        var step = d * 16 * dt;
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
        if (Vector2.Distance(before, Pos) < 0.01f) _wait = 0.5f;
        _faceLeft = d.X < 0;
        _moving = true;
        _anim += dt;
    }

    void PickTarget(World w)
    {
        for (int i = 0; i < 20; i++)
        {
            int tx = Area.X + _rng.Next(Area.W), ty = Area.Y + _rng.Next(Area.H);
            if (!w.CanStand(tx, ty, 0) || w.GroundAt(tx, ty) is Ground.Tilled or Ground.Stairs) continue;
            var t = new Vector2(tx * 16 + 8, ty * 16 + 10);
            if (Vector2.Distance(t, Pos) > 90) continue;
            _target = t;
            return;
        }
        _wait = 1;
    }

    public void Stop() => _wait = Math.Max(_wait, 2.5f);

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        int frame = _moving ? (int)(_anim * 6) % 2 : 0;
        var at = new Vector2(MathF.Round(Pos.X - 10 - cam.X), MathF.Round(Pos.Y - 14 - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X + 3, (int)at.Y + 11, 15, 6), Color.Black * 0.3f);
        Sun.Smudge(sb, new Vector2(at.X + 10, at.Y + 14), 14, 16);
        _bounce.Step(Pos);
        _bounce.Draw(sb, Sprites.Goat, at + new Vector2(10, 16), new Rectangle(frame * 20, 0, 20, 17), new Vector2(10, 17), Color.White,
            _faceLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }
}
