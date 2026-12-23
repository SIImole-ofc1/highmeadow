using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>The moves the great bosses of the ruins are made of; each boss has its own handful.</summary>
public enum TitanMove
{
    /// <summary>A bite or a swing up close.</summary>
    Bite,
    /// <summary>Gathers itself (glowing red), then smashes the floor: a ring of heaving stone runs out (jump it).</summary>
    Slam,
    /// <summary>Crouches (glowing red), then springs onto where the farmer stood; the floor heaves where it lands.</summary>
    Pounce,
    /// <summary>Braces (glowing red), then charges in a straight line; into a wall, it's dazed.</summary>
    Charge,
    /// <summary>Rears up and looses a fan of shots: webs, ice shards or violet bolts.</summary>
    Volley,
    /// <summary>Lobs things that come down on red rings: venom, skulls, or (in a rage) a rain of fire.</summary>
    Lob,
    /// <summary>Calls its brood out of the dark: spiderlings, slimes, skeletons, ghosts, wolves or bats.</summary>
    Summon,
    /// <summary>Fades away and comes back somewhere else, close behind the farmer or well away from them.</summary>
    Blink,
}

/// <summary>
/// One of the great bosses asleep before the great chest of a ruin (all but the golems): a giant spider (the
/// brood queen, frost widow or venom mother), the bone colossus, the slime sovereign, the wraith lord, the dire
/// alpha or the archmage. Each is the same brain with its own moves, numbers and looks: it wakes when the farmer
/// comes near, walks them down, and between moves picks whichever of its moves suits how far away they are.
/// Every big move is given away first, by a crouch, a red glow or a rearing up, so it can be dodged.
/// Half beaten, it roars and rages: quicker, with bigger versions of its moves.
/// </summary>
public sealed partial class Titan : Monster, IBoss
{
    /// <summary>What makes one boss different from another.</summary>
    sealed record Spec(float Height, float Radius, float Weight, float Speed, int Shadow, TitanMove[] Moves,
        string Wake, string Roar, string HurtSound, string Die, string Cast, Color Eye, Vector2 EyeAt)
    {
        public MonsterKind Brood { get; init; } = MonsterKind.Slime;
        public int BroodCount { get; init; } = 2;
        public int Cap { get; init; } = 4;
        public Missile Shot { get; init; } = Missile.Bolt;
        public int Shots { get; init; } = 3;
        public float Spread { get; init; } = 0.5f;
        public Missile Lobbed { get; init; } = Missile.Boulder;
        public int Lobs { get; init; } = 1;
        public float Hover { get; init; }
        public float Alpha { get; init; } = 1;
        /// <summary>How close it likes to be: right up for the biters, well back for the archmage.</summary>
        public float Keep { get; init; } = 22;
        public float LeapHeight { get; init; } = 32;
        /// <summary>The colour of its bolts or stingers (none: their own colour).</summary>
        public Color Tint { get; init; }
        /// <summary>The colour it blazes when it warns of a big move.</summary>
        public Color? WarnColor { get; init; }
        /// <summary>Blinks well away from the farmer (rather than close behind them).</summary>
        public bool BlinkFar { get; init; }
        /// <summary>More bursts after the first in a volley (and one more in a rage).</summary>
        public int Bursts { get; init; }
        /// <summary>How many more things it lobs in a rage, and how widely they scatter.</summary>
        public int RageLobs { get; init; } = 1;
        public float LobSpread { get; init; } = 38;
        public string? BiteWarn { get; init; }
        public string? BiteHit { get; init; }
        public string? PounceWarn { get; init; }
        public string? SpringSound { get; init; }
        public string? LandSound { get; init; }
        public string? ChargeWarn { get; init; }
        public string? ChargeGo { get; init; }
        public string? ShotSound { get; init; }
        public string? BlinkSound { get; init; }
    }

    static Spec For(MonsterKind kind) => Summons.IsSummoned(kind) ? Called(kind) : kind switch
    {
        MonsterKind.BroodQueen => new(26, 18, 8, 30, 50, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Volley, TitanMove.Summon },
            "screech", "screech", "spiderhurt", "spiderdie", "spiderhiss", new(255, 60, 60), new(14, -16))
            { Brood = MonsterKind.Spider, BroodCount = 3, Cap = 6, Shot = Missile.Web, Shots = 3, Spread = 0.55f },
        MonsterKind.FrostWidow => new(26, 18, 8, 32, 50, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Volley },
            "screech", "screech", "spiderhurt", "spiderdie", "icecrack", new(120, 236, 255), new(14, -16))
            { Shot = Missile.Frost, Shots = 5, Spread = 0.8f },
        MonsterKind.VenomMother => new(26, 18, 8, 30, 50, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Lob, TitanMove.Summon },
            "screech", "screech", "spiderhurt", "spiderdie", "spiderhiss", new(240, 255, 92), new(14, -16))
            { Brood = MonsterKind.Spider, BroodCount = 2, Cap = 4, Lobbed = Missile.Venom, Lobs = 3 },
        MonsterKind.BoneColossus => new(52, 14, 14, 18, 36, new[] { TitanMove.Slam, TitanMove.Charge, TitanMove.Lob, TitanMove.Summon },
            "bonescream", "titanroar", "bonk", "bones", "rattle", new(122, 240, 255), new(10, -48))
            { Brood = MonsterKind.Skeleton, BroodCount = 2, Cap = 4, Lobbed = Missile.Boulder, Lobs = 1 },
        MonsterKind.SlimeSovereign => new(36, 20, 10, 22, 48, new[] { TitanMove.Pounce, TitanMove.Summon, TitanMove.Bite },
            "boing", "slimeshriek", "slime", "slimedie", "slime", new(255, 255, 255), new(8, -24))
            { Brood = MonsterKind.Slime, BroodCount = 3, Cap = 6, LeapHeight = 52, Keep = 20 },
        MonsterKind.WraithLord => new(50, 11, 6, 28, 30, new[] { TitanMove.Bite, TitanMove.Blink, TitanMove.Volley, TitanMove.Summon },
            "wail", "wail", "ghosthurt", "ghostdie", "ghost", new(180, 240, 255), new(4, -46))
            { Brood = MonsterKind.Ghost, BroodCount = 2, Cap = 3, Shot = Missile.Bolt, Shots = 5, Spread = 0.9f, Hover = 6, Alpha = 0.9f },
        MonsterKind.DireAlpha => new(30, 18, 9, 42, 50, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Charge, TitanMove.Summon },
            "howl", "howl", "wolfhurt", "wolfdie", "howl", new(255, 208, 64), new(22, -26))
            { Brood = MonsterKind.Wolf, BroodCount = 2, Cap = 3 },
        _ => new(48, 9, 5, 20, 26, new[] { TitanMove.Volley, TitanMove.Blink, TitanMove.Summon, TitanMove.Lob },   // the archmage
            "magelaugh", "magelaugh", "magehurt", "magedie", "magecast", new(154, 232, 255), new(3, -39))
            { Brood = MonsterKind.Bat, BroodCount = 3, Cap = 5, Shot = Missile.Bolt, Shots = 3, Spread = 0.35f, Lobbed = Missile.Molotov, Lobs = 1, Keep = 110,
              BlinkFar = true, Bursts = 1, RageLobs = 4, LobSpread = 70 },
    };

    enum State { Asleep, Rising, Walk, Windup, Act, Recover, Leap, Dash, Stagger, FadeOut, FadeIn, Roar }
    State _state = State.Asleep;
    TitanMove _move;
    readonly Spec _spec;
    readonly Dictionary<TitanMove, float> _cool = new();
    float _timer, _steps, _breather = 1, _blink = 1, _echo = -1;
    int _bursts, _hops;
    bool _moving, _landed, _shed, _struck;
    Vector2 _leapFrom, _leapTo, _dashDir;

    public string Title { get; }
    public string Epithet => Monsters.Epithet(Kind);
    public bool Enraged { get; private set; }
    public bool Awake => _state != State.Asleep && !Dead;
    /// <summary>Just roared, half beaten: the scene shakes the room.</summary>
    public bool Roared => _state == State.Roar && _timer > RoarTime - 0.05f;
    /// <summary>Ran into a wall mid-charge this update.</summary>
    public bool Crashed { get; private set; }
    public bool Dashing => _state == State.Dash && !Dead;
    /// <summary>In the air on a pounce.</summary>
    public bool Leaping => _state == State.Leap && !Dead;
    /// <summary>Striking out at the farmer up close.</summary>
    public bool Biting => _state == State.Act && _move == TitanMove.Bite && !Dead;
    /// <summary>Glowing red, gathering itself for something big: the scene lights it up.</summary>
    public bool Glowing => Warn && !Dead;
    /// <summary>Rearing up to cast or call: the scene sparkles round it.</summary>
    public bool Casting => _state == State.Windup && _move is TitanMove.Volley or TitanMove.Summon or TitanMove.Lob && !Dead;
    public Vector2 DashDir => _dashDir;
    public Color Glow => _spec.Eye;
    /// <summary>The roar the VS card ends on.</summary>
    public string RoarSound => _spec.Roar;
    /// <summary>What it calls out of the dark.</summary>
    public MonsterKind BroodKind => _spec.Brood;
    /// <summary>The most of its brood it will have about at once.</summary>
    public int BroodCap => _spec.Cap + (Enraged ? 1 : 0);

    public const float RiseTime = 1.4f, RoarTime = 1.3f;

    public Titan(MonsterKind kind, Vector2 pos, int hp, int seed, string title) : base(kind, pos, hp, seed)
    {
        _spec = For(kind);
        Title = title;
        foreach (var mv in _spec.Moves) _cool[mv] = mv switch { TitanMove.Summon => 5, TitanMove.Charge => 4, TitanMove.Blink => 3, _ => 1 + (float)Rng.NextDouble() };
    }

    public override float Height => _spec.Height;
    public override float Radius => _spec.Radius;
    public override bool Melee => false;
    protected override float Weight => _spec.Weight;
    protected override float FadeOutRate => 0.3f;
    protected override float Opacity => _spec.Alpha * _blink;
    public override Vector2 Eyes => Pos + new Vector2(FaceLeft ? -_spec.EyeAt.X : _spec.EyeAt.X, _spec.EyeAt.Y - Lift);
    // Each warns in its own colour, keeping its look: the frost widow blinks ice-blue, the venom mother acid-green.
    protected override Color WarnTint => Color.White;
    public override Color WarnGlow => _spec.WarnColor ?? Kind switch
    {
        MonsterKind.BroodQueen => new(255, 50, 40),
        MonsterKind.FrostWidow => new(80, 200, 255),
        MonsterKind.VenomMother => new(160, 255, 50),
        MonsterKind.BoneColossus => new(90, 220, 255),
        MonsterKind.SlimeSovereign => new(150, 255, 110),
        MonsterKind.WraithLord => new(150, 190, 255),
        MonsterKind.DireAlpha => new(255, 180, 40),
        _ => new(255, 80, 230),
    };
    protected override float WarnShine => 0.5f;
    public override Color EyeColor => Enraged ? Color.Lerp(_spec.Eye, new Color(255, 80, 50), 0.5f) : _spec.Eye;

    /// <summary>How far off the floor it's drawn: a wraith hovers; a pounce arcs high.</summary>
    float Lift
    {
        get
        {
            float hover = _spec.Hover > 0 ? _spec.Hover + MathF.Sin(Anim * 2.2f) * 2 : 0;
            if (Showing && _state == State.Walk) return hover + _showLift;
            if (_state != State.Leap) return hover;
            float k = 1 - Math.Clamp(_timer / LeapTime, 0, 1);
            return hover + _spec.LeapHeight * 4 * k * (1 - k);
        }
    }

    const float LeapTime = 0.6f, DashSpeed = 250, DashTime = 0.8f;

    /// <summary>For a look at it (and the bot): straight up and about.</summary>
    public void WakeNow()
    {
        WakeRange = 0;
        _state = State.Walk;
    }

    /// <summary>Called up out in the valley: it climbs up out of the ground (or comes down out of the sky) and rages.</summary>
    public void Emerge()
    {
        WakeRange = 0;
        Go(State.Rising, RiseTime);
        Say = _spec.Wake;
    }

    /// <summary>For a look at it: caught in the middle of one of its moves, gathering itself.</summary>
    public void DevMove(TitanMove move, float into = 0.5f)
    {
        WakeNow();
        Begin(move);
        _timer = 99;
    }

    /// <summary>Straight into one of its moves (for the bot).</summary>
    public void Force(TitanMove move)
    {
        WakeNow();
        Begin(move);
    }

    public bool Has(TitanMove move) => _cool.ContainsKey(move);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        float rage = Enraged ? 1.3f : 1;
        _timer -= dt * (_state is State.Windup or State.Recover ? rage : 1);
        foreach (var mv in _spec.Moves) _cool[mv] -= dt * rage;
        _breather -= dt * rage;
        Crashed = false;
        _moving = false;
        float dist = Vector2.Distance(Pos, farmer);
        if (_echo >= 0)
        {
            // An enraged slam comes down twice.
            _echo -= dt;
            if (_echo < 0)
            {
                Throw = new Launch(Missile.Quake, Front(14), Pos, Monsters.Damage(Kind));
                Say = "slam";
            }
        }
        if (_shed && Minions < BroodCap && _state != State.Asleep)
        {
            // A great blow knocks a little slime off it.
            Call = (_spec.Brood, 1);
        }
        _shed = false;

        switch (_state)
        {
            case State.Asleep:
                Go(State.Rising, RiseTime);
                Say = _spec.Wake;
                break;

            case State.Rising:
                if (_timer <= 0) Go(State.Walk, 0);
                break;

            case State.Walk:
                if (OnShow(dt, farmer)) break;
                FaceLeft = farmer.X < Pos.X;
                if (!Enraged && Hp * 2 <= MaxHp)
                {
                    Enraged = true;
                    Warn = false;
                    Go(State.Roar, RoarTime);
                    Say = _spec.Roar;
                    break;
                }
                if (_breather <= 0 && Pick(w, farmer, dist) is { } next)
                {
                    Begin(next);
                    break;
                }
                // Walk them down, or keep its distance.
                float keep = _spec.Keep;
                if (dist > keep + 6 || dist < keep * 0.6f && keep > 40)
                {
                    var dir = Toward(Pos, farmer) * (dist < keep * 0.6f ? -0.8f : 1);
                    var step = dir * _spec.Speed * rage * dt;
                    _steps += step.Length();
                    Walk(w, step, avoid);
                    FaceLeft = farmer.X < Pos.X;
                    _moving = true;
                }
                break;

            case State.Windup:
                if (_move != TitanMove.Charge) FaceLeft = farmer.X < Pos.X;
                if (_move == TitanMove.Blink) _blink = Math.Max(0, _timer / 0.35f);
                if (_timer <= 0) Act(w, farmer, avoid);
                break;

            case State.Act:
                if (_bursts > 0 && _timer <= 0)
                {
                    // Another burst of bolts.
                    _bursts--;
                    Fire(farmer);
                    _timer = 0.3f;
                    break;
                }
                if (_timer <= 0) Go(State.Recover, _move == TitanMove.Bite ? 0.55f : 0.65f);
                break;

            case State.Leap:
            {
                var target = Vector2.Lerp(_leapFrom, _leapTo, 1 - Math.Clamp(_timer / LeapTime, 0, 1));
                var step = target - Pos;
                (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
                if (_timer <= 0)
                {
                    // Down it comes: the floor heaves.
                    Throw = new Launch(Missile.Quake, Pos, Pos, Monsters.Damage(Kind));
                    Say = _spec.LandSound ?? (Kind == MonsterKind.SlimeSovereign ? "boing" : "slam");
                    if (_hops > 0)
                    {
                        // In a rage, the slime sovereign bounces again and again.
                        _hops--;
                        Go(State.Windup, 0.3f);
                        Warn = true;
                        _move = TitanMove.Pounce;
                    }
                    else Go(State.Recover, 0.8f);
                }
                break;
            }

            case State.Dash:
            {
                var step = _dashDir * DashSpeed * dt;
                var before = Pos;
                (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
                _steps += step.Length();
                FaceLeft = _dashDir.X < 0;
                if (Vector2.DistanceSquared(before, Pos) < step.LengthSquared() * 0.25f)
                {
                    Crashed = true;
                    Say = "kingcrash";
                    Go(State.Stagger, 1.8f);
                }
                else if (_timer <= 0) Go(State.Recover, 0.7f);
                break;
            }

            case State.FadeOut:
                _blink = Math.Max(0, _timer / 0.35f);
                if (_timer <= 0)
                {
                    BlinkAway(w, farmer, avoid);
                    Go(State.FadeIn, 0.35f);
                    Say = _spec.BlinkSound ?? "blink";
                }
                break;

            case State.FadeIn:
                _blink = 1 - Math.Max(0, _timer / 0.35f);
                if (_timer <= 0)
                {
                    _blink = 1;
                    FaceLeft = farmer.X < Pos.X;
                    // Straight into an attack: a swing from behind, or a volley from afar.
                    if (Has(TitanMove.Bite) && Vector2.Distance(Pos, farmer) < 60) Begin(TitanMove.Bite);
                    else if (Has(TitanMove.Volley)) Begin(TitanMove.Volley);
                    else Go(State.Walk, 0);
                }
                break;

            case State.Recover:
            case State.Stagger:
            case State.Roar:
                if (_timer <= 0)
                {
                    Go(State.Walk, 0);
                    _breather = 0.5f + (float)Rng.NextDouble() * 0.6f;
                }
                break;
        }
    }

    /// <summary>A point in front of it, at its feet.</summary>
    Vector2 Front(float by) => Pos + new Vector2(FaceLeft ? -by : by, 0);

    /// <summary>Which move suits the moment, if any is ready: up close it bites or slams, further off it springs, charges or shoots.</summary>
    TitanMove? Pick(World w, Vector2 farmer, float dist)
    {
        var ready = new List<(TitanMove Move, float Weight)>();
        bool clear = Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: false);
        bool lobClear = Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: true);
        foreach (var mv in _spec.Moves)
        {
            if (_cool[mv] > 0) continue;
            float weight = mv switch
            {
                TitanMove.Bite => dist < Radius + 22 ? 4 : 0,
                TitanMove.Slam => dist < 46 ? 3 : 0,
                TitanMove.Pounce => dist is > 55 and < 190 && lobClear ? 2 : 0,
                TitanMove.Charge => dist is > 70 and < 240 && clear ? 1.5f : 0,
                TitanMove.Volley => dist is > 40 and < 240 && clear ? 2 : 0,
                TitanMove.Lob => dist is > 50 and < 210 && lobClear ? 1.5f : 0,
                TitanMove.Summon => Minions < BroodCap ? 1.2f : 0,
                TitanMove.Blink => _spec.BlinkFar ? (dist < 70 ? 4 : 0.6f) : dist > 70 ? 1.5f : 0,
                _ => 0,
            };
            if (weight > 0) ready.Add((mv, weight));
        }
        if (ready.Count == 0) return null;
        float roll = (float)Rng.NextDouble() * ready.Sum(r => r.Weight);
        foreach (var (mv, weight) in ready)
            if ((roll -= weight) < 0) return mv;
        return ready[^1].Move;
    }

    /// <summary>Starts a move: the wind-up that gives it away.</summary>
    void Begin(TitanMove mv)
    {
        _move = mv;
        _landed = false;
        _struck = false;
        switch (mv)
        {
            case TitanMove.Bite:
                Go(State.Windup, 0.45f);
                Say = _spec.BiteWarn ?? (_spec.Cast == "magecast" ? "swing" : Kind is MonsterKind.DireAlpha ? "growl" : Kind == MonsterKind.WraithLord ? "swing" : "spiderhiss");
                break;
            case TitanMove.Slam:
                Go(State.Windup, 0.85f);
                Warn = true;
                Say = "rumble";
                break;
            case TitanMove.Pounce:
                Go(State.Windup, 0.6f);
                Warn = true;
                Say = _spec.PounceWarn ?? (Kind == MonsterKind.DireAlpha ? "growl" : Kind == MonsterKind.SlimeSovereign ? "slime" : "spiderhiss");
                break;
            case TitanMove.Charge:
                Go(State.Windup, 1.1f);
                Warn = true;
                Say = _spec.ChargeWarn ?? (Kind == MonsterKind.DireAlpha ? "growl" : "kingbrace");
                break;
            case TitanMove.Volley:
            case TitanMove.Lob:
                Go(State.Windup, 0.7f);
                Warn = true;
                Say = _spec.Cast;
                break;
            case TitanMove.Summon:
                Go(State.Windup, 1f);
                Say = _spec.Cast;
                break;
            case TitanMove.Blink:
                Go(State.FadeOut, 0.35f);
                Say = _spec.BlinkSound ?? "blink";
                break;
        }
        if (_cool.ContainsKey(mv))
            _cool[mv] = mv switch
            {
                TitanMove.Bite => 1.1f, TitanMove.Slam => 2.4f, TitanMove.Pounce => 3.5f, TitanMove.Charge => 6,
                TitanMove.Volley => 3.2f, TitanMove.Lob => 4, TitanMove.Summon => 9, _ => 5,
            } + (float)Rng.NextDouble();
    }

    /// <summary>The moment the move goes off.</summary>
    void Act(World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        Warn = false;
        switch (_move)
        {
            case TitanMove.Bite:
                Go(State.Act, 0.25f);
                Say = _spec.BiteHit ?? (Kind is MonsterKind.DireAlpha or MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother ? "spiderbite" : "bigswing");
                break;
            case TitanMove.Slam:
                Throw = new Launch(Missile.Quake, Front(14), Pos, Monsters.Damage(Kind));
                Say = "slam";
                if (Enraged) _echo = 0.4f;
                Go(State.Act, 0.3f);
                break;
            case TitanMove.Pounce:
                _leapFrom = Pos;
                // It springs at where the farmer is now; moving the moment it crouches is the way to dodge.
                var to = farmer - Pos;
                if (to.Length() > 170) to = Vector2.Normalize(to) * 170;
                _leapTo = Pos + to;
                Go(State.Leap, LeapTime);
                Say = _spec.SpringSound ?? (Kind == MonsterKind.SlimeSovereign ? "jump" : "swing");
                if (Kind == MonsterKind.SlimeSovereign && Enraged && _hops == 0 && !_struck)
                {
                    _hops = 2;
                    _struck = true;
                }
                break;
            case TitanMove.Charge:
                _dashDir = Toward(Pos, farmer);
                if (_dashDir == Vector2.Zero) _dashDir = new(FaceLeft ? -1 : 1, 0);
                Go(State.Dash, DashTime);
                Say = _spec.ChargeGo ?? (Kind == MonsterKind.DireAlpha ? "growl" : "kingdash");
                break;
            case TitanMove.Volley:
                Fire(farmer);
                // The archmage looses three bursts in a rage, two otherwise.
                _bursts = _spec.Bursts > 0 ? _spec.Bursts + (Enraged ? 1 : 0) : 0;
                Go(State.Act, 0.3f);
                break;
            case TitanMove.Lob:
            {
                int n = _spec.Lobs + (Enraged ? _spec.RageLobs : 0);
                var lobbed = _spec.Lobbed;
                int damage = lobbed switch { Missile.Venom => Monsters.VenomDamage, Missile.Boulder => Monsters.BoulderDamage, Missile.Slag => Monsters.SlagDamage, _ => Monsters.FireDamage * 2 };
                for (int i = 0; i < n; i++)
                {
                    var off = i == 0 ? Vector2.Zero : new Vector2((float)Rng.NextDouble() * 2 - 1, (float)Rng.NextDouble() * 2 - 1) * _spec.LobSpread;
                    Volley.Add(new Launch(lobbed, Pos + new Vector2(FaceLeft ? -8 : 8, 0), farmer + off, damage));
                }
                Say = lobbed == Missile.Boulder ? "throw" : "throw";
                Go(State.Act, 0.35f);
                break;
            }
            case TitanMove.Summon:
                Call = (_spec.Brood, _spec.BroodCount + (Enraged ? 1 : 0));
                Say = _spec.Roar;
                Go(State.Act, 0.5f);
                break;
        }
    }

    /// <summary>A fan of shots at the farmer: webs, ice shards or bolts.</summary>
    void Fire(Vector2 farmer)
    {
        var dir = Toward(Pos, farmer);
        if (dir == Vector2.Zero) dir = new(FaceLeft ? -1 : 1, 0);
        int n = _spec.Shots + (Enraged ? 2 : 0);
        float spread = _spec.Spread * (Enraged ? 1.25f : 1);
        int damage = _spec.Shot switch { Missile.Web => Monsters.WebDamage, Missile.Frost => Monsters.FrostDamage, Missile.Sting => Monsters.StingDamage, _ => Monsters.BoltDamage };
        var from = Pos + new Vector2(FaceLeft ? -10 : 10, 0);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0 : -spread / 2 + spread * i / (n - 1);
            float c = MathF.Cos(a), s = MathF.Sin(a);
            var d = new Vector2(dir.X * c - dir.Y * s, dir.X * s + dir.Y * c);
            Volley.Add(new Launch(_spec.Shot, from, from + d * 100, damage, _spec.Tint));
        }
        Say = _spec.ShotSound ?? _spec.Shot switch { Missile.Web => "webspit", Missile.Frost => "icecrack", _ => "magecast" };
    }

    /// <summary>Somewhere else: close behind the farmer for a wraith, well away from them for the archmage.</summary>
    void BlinkAway(World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        bool far = _spec.BlinkFar;
        // In a tight chamber its own ring can be all wall: then nearer in, rather than back where it stood.
        for (int i = 0; i < 40; i++)
        {
            float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
            float reach = i < 20 ? (far ? 100 + Rng.Next(50) : 34 + Rng.Next(16)) : (far ? 56 + Rng.Next(44) : 26 + Rng.Next(40));
            var p = farmer + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.7f) * reach;
            if (Vector2.DistanceSquared(p, Pos) < 28 * 28) continue;
            int tx = (int)MathF.Floor(p.X / 16), ty = (int)MathF.Floor(p.Y / 16);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff || avoid(p)) continue;
            if (!Physics.ClearShot(w, p.X, p.Y, farmer.X, farmer.Y, lobbed: true)) continue;
            Pos = p;
            return;
        }
    }

    void Go(State s, float time)
    {
        _state = s;
        _timer = time;
    }

    public override int Strike(Vector2 farmer)
    {
        if (!Active || _landed) return 0;
        if (_state == State.Dash) return Vector2.Distance(Pos, farmer) < Radius + 8 ? Monsters.Damage(Kind) * 3 / 2 : 0;
        if (_state != State.Act || _move != TitanMove.Bite) return 0;
        var at = Front(Radius * 0.8f + 8) - new Vector2(0, 4);
        return Vector2.Distance(at, farmer) < 20 ? Monsters.Damage(Kind) : 0;
    }

    public override void Landed(Vector2 farmer) => _landed = true;

    protected override void Hurt(Vector2 from)
    {
        Say = Dead ? _spec.Die : _spec.HurtSound;
        if (Dead)
        {
            _timer = 0;
            Warn = false;
            _blink = 1;
            return;
        }
        if (Kind == MonsterKind.SlimeSovereign && Rng.NextDouble() < 0.3) _shed = true;
    }

    protected override void Dying(float dt) => _timer += dt;

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        var look = Sprites.Titan(Kind);
        bool casty = _move is TitanMove.Volley or TitanMove.Lob or TitanMove.Summon;
        int frame;
        if (Dead) frame = Sprites.TitanDie + Math.Min(2, (int)(_timer / 0.35f));
        else if (Showing && _state == State.Walk) frame = _showFrame;
        else frame = _state switch
        {
            State.Asleep => Sprites.TitanSleep,
            State.Rising => _timer > RiseTime * 0.6f ? Sprites.TitanSleep : _timer > RiseTime * 0.25f ? Sprites.TitanRise : 0,
            State.Windup => casty ? Sprites.TitanCast : Sprites.TitanWindup,
            State.Act => casty ? Sprites.TitanCast : Sprites.TitanStrike,
            State.Recover => _timer > 0.35f ? (casty ? Sprites.TitanCast : Sprites.TitanStrike) : (int)(Anim * 2) % 2,
            State.Leap => Sprites.TitanStrike,
            State.Dash => Sprites.TitanWalk + (int)(_steps / 5) % 4,
            State.Stagger => Sprites.TitanRise,
            State.Roar => Sprites.TitanCast,
            _ => _moving ? Sprites.TitanWalk + (int)(_steps / 7) % 4 : (int)(Anim * 2) % 2,
        };
        float shake = !Dead && (_state is State.Roar or State.Rising || _state == State.Windup && Warn) ? MathF.Sin(Anim * 55) * 0.7f : 0;
        if (!Showing || _state != State.Walk) Pose((int)_state * 10 + (int)_move, _state switch
        {
            State.Windup => _move is TitanMove.Pounce or TitanMove.Slam ? -1.4f : 1.4f,
            State.Act or State.Dash => -2.2f,
            State.Leap => 1.8f,
            State.Roar or State.Rising => 1.4f,
            State.Stagger => -1.5f,
            _ => 0,
        });
        // The shadow stays on the floor as it leaps or hovers, smaller the higher it goes.
        float lift = Dead ? 0 : Lift;
        cam -= ShowOff;
        DrawShadow(sb, cam, (int)(_spec.Shadow * Math.Clamp(1 - lift / 90, 0.5f, 1)));
        DrawFrame(sb, cam, look.Sheet, frame, look.W, look.H, look.FeetX, lift + shake);
    }
}
