using Highmeadow.Art;
using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>A moment in a boss's show for the scene to make something of: a step in it, or the big one (a landing, a blow on the floor, a roar).</summary>
public enum ShowBeat { None, Small, Big }

/// <summary>
/// What a boss does between getting up and its first fight: it shows what it is. The slime sovereign hops on the
/// spot and flings jelly about, golems pound the floor, the king pulls his sword out of the stones, the alpha
/// howls. It never attacks while it's at it, and nothing it does then can hurt anybody; a blow from the farmer ends it.
/// </summary>
public abstract partial class Monster
{
    /// <summary>How long a show takes, when nothing cuts it short.</summary>
    public const float ShowTime = 2.8f;

    float _showLeft;

    /// <summary>How far into its show it is, in seconds (0 until it's on its feet).</summary>
    public float ShowAt { get; private set; }

    /// <summary>It still has its show to do, or is in the middle of it.</summary>
    public bool Showing => _showLeft > 0 && !Dead;

    /// <summary>Something for the scene to make a noise and a mess of, set for one update.</summary>
    public ShowBeat Beat;
    /// <summary>How many beats there have been.</summary>
    public int Beats { get; private set; }

    /// <summary>Where it's drawn next to where it stands, for those that circle in the air while they show off.</summary>
    public Vector2 ShowOff { get; protected set; }

    /// <summary>Has it do its show as soon as it's on its feet, for so long.</summary>
    public void StartShow(float seconds = ShowTime)
    {
        _showLeft = seconds;
        ShowAt = 0;
        Beats = 0;
    }

    /// <summary>That's enough: from here on it fights, after drawing one breath.</summary>
    public void EndShow()
    {
        if (_showLeft <= 0) return;
        _showLeft = 0;
        ShowOff = Vector2.Zero;
        if (ShowAt > 0) AfterShow();   // (struck while it was still getting up: there's no show then, that's all)
    }

    /// <summary>Called by a boss on its feet: does the next bit of its show. False when there's none to do (any more).</summary>
    protected bool OnShow(float dt, Vector2 farmer)
    {
        if (_showLeft <= 0) return false;
        float before = ShowAt;
        ShowAt += dt;
        FaceLeft = farmer.X < Pos.X;
        Perform(before, ShowAt);
        _showLeft -= dt;
        if (_showLeft <= 0)
        {
            _showLeft = 0.001f;
            EndShow();
        }
        return true;
    }

    protected virtual void Perform(float before, float now) { }
    protected virtual void AfterShow() { }

    protected void Beating(ShowBeat beat, string? say = null)
    {
        Beat = beat;
        Beats++;
        if (say != null) Say = say;
    }

    /// <summary>Did the show pass this moment just now?</summary>
    protected static bool Passed(float before, float now, float at) => before < at && now >= at;
}

/// <summary>How the great ones show off.</summary>
enum ShowMove
{
    /// <summary>Hops on the spot.</summary>
    Hop,
    /// <summary>Rears up and brings everything down on the floor.</summary>
    Pound,
    /// <summary>Rears up, holds it with its legs drumming, and stamps.</summary>
    Rear,
    /// <summary>Throws its head back and roars, then paws the ground.</summary>
    Call,
    /// <summary>Rises, thins away to nothing and is there again.</summary>
    Swirl,
    /// <summary>Flies a loop.</summary>
    Circle,
    /// <summary>Beats its wings, higher and higher.</summary>
    Flap,
    /// <summary>Twirls what it holds over its head.</summary>
    Flourish,
    /// <summary>Throws up earth with both paws.</summary>
    Dig,
    /// <summary>Draws its sword.</summary>
    Draw,
}

public sealed partial class Titan
{
    /// <summary>One turn of a show: what, how often it comes round, how high, and the sounds of going up and coming down.</summary>
    readonly record struct Turn(ShowMove How, float Every, string? Up = null, string? Down = null, float Rise = 0);

    static Turn TurnOf(MonsterKind kind) => kind switch
    {
        MonsterKind.SlimeSovereign => new(ShowMove.Hop, 0.62f, "jump", "boing", 26),
        MonsterKind.PumpkinKing => new(ShowMove.Hop, 0.7f, "gnomecackle", "bigland", 18),
        MonsterKind.BogMonarch => new(ShowMove.Hop, 0.92f, "frog", "bigland", 34),
        MonsterKind.BoneColossus => new(ShowMove.Pound, 0.86f, "rattle", "slam"),
        MonsterKind.Yeti => new(ShowMove.Pound, 0.56f, "boargrunt", "slam"),
        MonsterKind.ElderTreant => new(ShowMove.Pound, 0.98f, "creak", "slam"),
        MonsterKind.MushroomMatriarch => new(ShowMove.Pound, 0.8f, "plop", "bloom"),
        MonsterKind.BroodQueen or MonsterKind.VenomMother => new(ShowMove.Rear, 1.3f, "spiderhiss", "spiderskitter"),
        MonsterKind.FrostWidow => new(ShowMove.Rear, 1.3f, "spiderhiss", "icecrack"),
        MonsterKind.AmberScorpion => new(ShowMove.Rear, 1.1f, "spiderhiss", "spiderskitter"),
        MonsterKind.DireAlpha => new(ShowMove.Call, 2.8f, "howl", "growl"),
        MonsterKind.ShadowStag => new(ShowMove.Call, 2.4f, "bellow", "hoof"),
        MonsterKind.CrystalBasilisk => new(ShowMove.Call, 2.2f, "chime", "glass"),
        MonsterKind.MagmaSalamander => new(ShowMove.Call, 2.2f, "flames", "sizzle"),
        MonsterKind.WraithLord => new(ShowMove.Swirl, 1.7f, "wail", "ghost", 12),
        MonsterKind.ScarecrowBaron => new(ShowMove.Swirl, 1.6f, "crow", "flutter", 4),
        MonsterKind.HiveEmpress => new(ShowMove.Circle, 1.1f, "buzz", null, 26),
        MonsterKind.MoonMoth => new(ShowMove.Circle, 1.7f, "flutter", "chime", 22),
        MonsterKind.StormRoc => new(ShowMove.Flap, 1.4f, "flutter", "thunderclap", 14),
        MonsterKind.MoleTyrant => new(ShowMove.Dig, 0.3f, "dig"),
        MonsterKind.ClockworkKnight => new(ShowMove.Draw, 3.4f, "tick", "swordraise"),
        _ => new(ShowMove.Flourish, 1.5f, "magecast", "magelaugh", 3),   // the archmage
    };

    int _showFrame;
    float _showLift;

    protected override void Perform(float before, float now)
    {
        var turn = TurnOf(Kind);
        float p = now % turn.Every / turn.Every, was = before % turn.Every / turn.Every;
        bool first = before <= 0 || p < was;
        if (first) was = -1;
        bool At(float k) => was < k && p >= k;
        int n = (int)(now / turn.Every);
        _blink = 1;
        _showLift = 0;
        ShowOff = Vector2.Zero;
        switch (turn.How)
        {
            case ShowMove.Hop:
                // Down on its haunches, up, and down with all its weight.
                _showFrame = p is < 0.24f or >= 0.84f ? Sprites.TitanWindup : Sprites.TitanStrike;
                if (p is >= 0.24f and < 0.84f)
                {
                    float k = (p - 0.24f) / 0.6f;
                    _showLift = turn.Rise * 4 * k * (1 - k);
                }
                if (At(0.24f)) Beating(ShowBeat.Small, turn.Up);
                if (At(0.84f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Pound:
                _showFrame = p < 0.58f ? Sprites.TitanWindup : Sprites.TitanStrike;
                if (n % 2 == 1) FaceLeft = !FaceLeft;
                if (first) Beating(ShowBeat.Small, turn.Up);
                if (At(0.58f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Rear:
                _showFrame = p < 0.7f ? ((int)(now * 14) % 2 == 0 ? Sprites.TitanCast : Sprites.TitanWindup) : Sprites.TitanStrike;
                if (first) Beating(ShowBeat.Small, turn.Up);
                foreach (float k in new[] { 0.2f, 0.38f, 0.56f }) if (At(k)) Beating(ShowBeat.Small, k > 0.5f ? null : "spiderskitter");
                if (At(0.7f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Call:
                _showFrame = p < 0.62f ? Sprites.TitanCast : (int)(p * 22) % 2 == 0 ? Sprites.TitanWindup : 0;
                if (first) Beating(ShowBeat.Big, turn.Up);
                if (At(0.66f)) Beating(ShowBeat.Small, turn.Down);
                if (At(0.82f)) Beating(ShowBeat.Small, turn.Down);
                break;

            case ShowMove.Swirl:
                _showFrame = Sprites.TitanCast;
                _showLift = turn.Rise * MathF.Sin(p * MathF.PI);
                _blink = p < 0.35f ? 1 : p < 0.5f ? 1 - (p - 0.35f) / 0.15f : p < 0.62f ? 0 : Math.Min(1, (p - 0.62f) / 0.15f);
                if (p >= 0.56f && n % 2 == 0 || p < 0.56f && n % 2 == 1) FaceLeft = !FaceLeft;
                if (first) Beating(ShowBeat.Small, turn.Up);
                if (At(0.62f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Circle:
            {
                float a = p * MathHelper.TwoPi;
                ShowOff = new Vector2(MathF.Sin(a) * turn.Rise, (MathF.Cos(a) - 1) * turn.Rise * 0.4f);
                _showFrame = Sprites.TitanWalk + (int)(now * 14) % 4;
                FaceLeft = MathF.Cos(a) < 0;
                if (first) Beating(ShowBeat.Big, turn.Up);
                foreach (float k in new[] { 0.25f, 0.5f, 0.75f }) if (At(k)) Beating(ShowBeat.Small, k == 0.5f ? turn.Down : null);
                break;
            }

            case ShowMove.Flap:
                _showFrame = p < 0.6f ? Sprites.TitanWalk + (int)(now * 16) % 4 : Sprites.TitanCast;
                _showLift = turn.Rise * (p < 0.6f ? p / 0.6f : 1 - (p - 0.6f) / 0.4f);
                if (first) Beating(ShowBeat.Small, turn.Up);
                if (At(0.3f)) Beating(ShowBeat.Small);
                if (At(0.6f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Flourish:
                _showFrame = p < 0.7f ? Sprites.TitanCast : Sprites.TitanWindup;
                _showLift = turn.Rise * MathF.Sin(p * MathF.PI);
                if (first) Beating(ShowBeat.Small, turn.Up);
                if (At(0.7f)) Beating(ShowBeat.Big, turn.Down);
                break;

            case ShowMove.Dig:
                _showFrame = p < 0.5f ? Sprites.TitanWindup : Sprites.TitanStrike;
                if (n % 6 >= 3) FaceLeft = !FaceLeft;
                if (first) Beating(ShowBeat.Small, n % 2 == 0 ? turn.Up : null);
                if (At(0.5f)) Beating(n % 3 == 2 ? ShowBeat.Big : ShowBeat.Small);
                break;

            case ShowMove.Draw:
                // Its hand goes to its hip, wheels turning; then out comes the blade, straight up, and two cuts through the air.
                _showFrame = p < 0.36f ? Sprites.KnightDraw : p < 0.62f ? Sprites.KnightSalute
                    : p < 0.70f ? Sprites.TitanWindup : p < 0.78f ? Sprites.TitanStrike : p < 0.86f ? Sprites.TitanWindup : p < 0.95f ? Sprites.TitanStrike : 0;
                if (first || At(0.09f) || At(0.18f)) Beating(ShowBeat.Small, turn.Up);
                if (At(0.36f)) Beating(ShowBeat.Big, turn.Down);
                if (At(0.70f) || At(0.86f)) Beating(ShowBeat.Small, "bigswing");
                break;
        }
        Pose(1000 + _showFrame, _showFrame == Sprites.TitanWindup ? 1.2f : _showFrame == Sprites.TitanStrike ? -1.8f : 0.6f);
    }

    protected override void AfterShow()
    {
        _blink = 1;
        _showLift = 0;
        Warn = false;
        Go(State.Walk, 0);
        // One breath before the first move.
        _breather = 1.1f;
        foreach (var mv in _spec.Moves) _cool[mv] = Math.Max(_cool[mv], 0.8f);
    }
}

public sealed partial class Golem
{
    const float Blow = 0.72f;
    bool _fistUp;

    protected override void Perform(float before, float now)
    {
        // Fist after fist, left and right, and the third time both together, harder.
        float p = now % Blow / Blow, was = before <= 0 || before % Blow > now % Blow ? -1 : before % Blow / Blow;
        int n = (int)(now / Blow);
        if (n % 2 == 1) FaceLeft = !FaceLeft;
        _fistUp = p < 0.56f;
        if (was < 0) Beating(ShowBeat.Small, n % 3 == 0 ? Iron ? "forgeroar" : "rumble" : null);
        if (was < 0.56f && p >= 0.56f) Beating(ShowBeat.Big, "slam");
        Pose(1000 + (_fistUp ? 1 : 0), _fistUp ? 1.4f : -2.6f);
    }

    protected override void AfterShow()
    {
        Go(State.Walk, 0);
        _slamCool = 1.2f;
        _throwCool = Math.Max(_throwCool, 2.2f);
    }
}

public sealed partial class King
{
    int _showFrame = Sprites.KingStagger;

    /// <summary>0 to 1: how brightly the light runs up the blade he holds straight up.</summary>
    float _gleam;

    protected override void Perform(float before, float now)
    {
        // His sword stands in the stones before the throne: he takes hold of it, pulls, and holds it up to the light. Then two cuts through the air.
        _showFrame = now < 0.5f ? Sprites.KingStagger : now < 0.95f ? Sprites.KingDraw : now < 1.75f ? Sprites.KingSalute
            : now < 1.95f ? Sprites.KingWindup : now < 2.15f ? Sprites.KingSwing : now < 2.35f ? Sprites.KingWindup : now < 2.6f ? Sprites.KingSwing : 0;
        _gleam = now is > 0.95f and < 1.75f ? MathF.Sin((now - 0.95f) / 0.8f * MathF.PI) : 0;
        if (Passed(before, now, 0.12f)) Beating(ShowBeat.Small, "rumble");
        if (Passed(before, now, 0.5f)) Beating(ShowBeat.Small, "clang");
        if (Passed(before, now, 0.95f)) Beating(ShowBeat.Big, "swordraise");
        if (Passed(before, now, 1.95f) || Passed(before, now, 2.35f)) Beating(ShowBeat.Small, "bigswing");
        Pose(1000 + _showFrame, _showFrame == Sprites.KingSalute ? 2f : _showFrame == Sprites.KingSwing ? -2f : 1f);
    }

    protected override void AfterShow()
    {
        _gleam = 0;
        Go(State.Walk, 0);
        _swingCool = 1.3f;
    }
}
