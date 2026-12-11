using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Something that comes out after dark: it fades in, keeps away from lights, comes after the
/// farmer, staggers and flashes when hit, shows how hurt it is, and fades away at dawn or when
/// beaten. Each kind decides how it moves and how it attacks.
/// </summary>
public abstract class Monster : IActor
{
    public readonly MonsterKind Kind;
    public Vector2 Pos;
    public int Hp;
    public readonly int MaxHp;
    public bool Leaving;
    public bool Dead => Hp <= 0;

    /// <summary>Counts down after a hit: the red flicker and the stagger.</summary>
    public float HurtTimer;
    /// <summary>Counts down after a hit: the white flash.</summary>
    protected float Flash;
    /// <summary>How long the health bar stays up after a hit.</summary>
    float _bar;
    /// <summary>0 to 1: fades in on arrival, out at dawn or when beaten.</summary>
    protected float Fade;
    protected Vector2 Shove;
    protected float Anim;
    protected bool FaceLeft;
    protected readonly Random Rng;

    /// <summary>A sound to play from where the monster stands, set for one update.</summary>
    public string? Say;

    /// <summary>
    /// Lying in wait (down in a castle or crypt): it doesn't stir until the farmer comes this close
    /// or lands a blow. Zero means it's up and about from the start.
    /// </summary>
    public float WakeRange;
    public bool Lurking => WakeRange > 0;

    /// <summary>How quick it is, on its feet and in its wind-ups, next to normal: harder worlds have quicker monsters.</summary>
    public float Pace = 1;

    /// <summary>A champion: bigger, twice as tough, hits half as hard again, glows red, and leaves twice the loot.</summary>
    public bool Champion;

    /// <summary>Seconds left of a frost shard's chill: it moves at half speed while it lasts.</summary>
    public float Chill;

    /// <summary>How big it's drawn and how wide it is to hit: champions are a third bigger.</summary>
    public float Size => Champion ? 1.3f : 1;

    protected Monster(MonsterKind kind, Vector2 pos, int hp, int seed)
    {
        Kind = kind;
        Pos = pos;
        Hp = MaxHp = hp;
        Rng = new Random(seed);
        Anim = (float)Rng.NextDouble();
    }

    public float SortY => Pos.Y;
    public bool Gone => (Leaving || Dead) && Fade <= 0;
    /// <summary>Can it be hit, and can it hurt? Not while arriving, leaving or beaten.</summary>
    public bool Active => !Dead && !Leaving && Fade > 0.6f;

    /// <summary>How tall it stands, for where the middle of its body and its health bar are.</summary>
    public abstract float Height { get; }
    /// <summary>How wide its body is, from the middle, for sword hits.</summary>
    public virtual float Radius => 7;
    /// <summary>How far a blow pushes it back: skeletons are heavy.</summary>
    protected virtual float Weight => 1;
    protected virtual float FadeOutRate => 3;

    public Vector2 Center => Pos - new Vector2(0, Height * Size / 2);

    /// <summary>How much of it can be seen: 0 not yet arrived or gone, 1 fully there.</summary>
    public float Shown => Fade;

    /// <summary>Puts it straight into the world, without fading in (for a look at it).</summary>
    public virtual void ShowNow() => Fade = 1;

    /// <summary>Where its eyes are, in world pixels, for a faint glow in the dark.</summary>
    public abstract Vector2 Eyes { get; }
    public abstract Color EyeColor { get; }

    public void Update(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        Say = null;
        Fade = Leaving || Dead ? Math.Max(0, Fade - dt * FadeOutRate) : Math.Min(1, Fade + dt * 1.5f);
        HurtTimer = Math.Max(0, HurtTimer - dt);
        Flash = Math.Max(0, Flash - dt);
        Chill = Math.Max(0, Chill - dt);
        _bar = Math.Max(0, _bar - dt);
        Anim += dt;
        if (Dead)
        {
            Dying(dt);
            return;
        }
        if (Leaving) return;
        if (Lurking)
        {
            if (HurtTimer <= 0 && Vector2.DistanceSquared(Pos, farmer) > WakeRange * WakeRange) return;
            WakeRange = 0;
            Say = Kind switch { MonsterKind.Skeleton => "rattle", MonsterKind.Gnome => "gnome", _ => "slime" };
        }

        // Caught in the light (a lamp just put down, or a torch come close): back out of it.
        if (avoid(Pos))
        {
            ShyAway(dt, w, avoid);
            return;
        }

        // Pushed back by a blow, sliding to a stop.
        if (Shove.LengthSquared() > 4)
        {
            var step = Shove * dt;
            if (!avoid(Pos + step)) (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
            Shove *= MathF.Pow(0.002f, dt);
        }
        Think(dt * Pace * (Chill > 0 ? 0.5f : 1), w, farmer, avoid);
    }

    /// <summary>Hurries off in whichever direction gets out of the light soonest.</summary>
    void ShyAway(float dt, World w, Func<Vector2, bool> avoid)
    {
        for (int r = 16; r <= 64; r += 16)
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathHelper.PiOver4 + Anim;
                var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                if (avoid(Pos + dir * r)) continue;
                var step = dir * 45 * dt;
                (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
                if (MathF.Abs(step.X) > 0.01f) FaceLeft = step.X < 0;
                return;
            }
    }

    /// <summary>Moving and deciding, for a monster that is up and about.</summary>
    protected abstract void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid);

    protected virtual void Dying(float dt) { }

    /// <summary>
    /// How much health it takes from a farmer standing at <paramref name="farmer"/> this moment, or 0.
    /// The scene asks only when the farmer can be hurt, and tells it with <see cref="Landed"/> when it was.
    /// </summary>
    public abstract int Strike(Vector2 farmer);

    /// <summary>Its blow landed.</summary>
    public virtual void Landed(Vector2 farmer) { }

    /// <summary>A blow from the farmer: damage, a push away from them, and a flash.</summary>
    public void Hit(int damage, Vector2 from, float strength)
    {
        Hp = Math.Max(0, Hp - damage);
        var d = Pos - from;
        if (d.LengthSquared() > 0.01f) d.Normalize();
        Shove = d * strength / (Weight * Size);
        HurtTimer = 0.35f;
        Flash = 0.12f;
        _bar = 2.5f;
        Hurt(from);
    }

    /// <summary>Bumped into something (the farmer): a push without damage.</summary>
    public void Knock(Vector2 from, float strength)
    {
        var d = Pos - from;
        if (d.LengthSquared() > 0.01f) d.Normalize();
        Shove = d * strength / Weight;
    }

    protected virtual void Hurt(Vector2 from) { }

    /// <summary>Walks by a step, unless that would take it into the light. Returns false if it couldn't.</summary>
    protected bool Walk(World w, Vector2 step, Func<Vector2, bool> avoid)
    {
        if (avoid(Pos + step * 4)) return false;
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
        if (MathF.Abs(step.X) > 0.01f) FaceLeft = step.X < 0;
        return Vector2.DistanceSquared(before, Pos) > step.LengthSquared() * 0.2f;
    }

    protected static Vector2 Toward(Vector2 from, Vector2 to)
    {
        var d = to - from;
        return d.LengthSquared() < 0.01f ? Vector2.Zero : Vector2.Normalize(d);
    }

    public abstract void Draw(SpriteBatch sb, Vector2 cam);

    protected void DrawShadow(SpriteBatch sb, Vector2 cam, int width)
    {
        width = (int)(width * Size);
        if (Champion)
        {
            // A dull red glow around a champion's feet, pulsing slowly.
            float pulse = 0.5f + 0.5f * MathF.Sin(Anim * 3);
            int gw = width + 14;
            sb.Draw(Gfx.Glow, new Rectangle((int)(Pos.X - cam.X) - gw / 2, (int)(Pos.Y - cam.Y) - 7, gw, 12), new Color(220, 40, 30, 0) * ((0.35f + 0.2f * pulse) * Fade));
        }
        sb.Draw(Gfx.Glow, new Rectangle((int)(Pos.X - cam.X) - width / 2, (int)(Pos.Y - cam.Y) - 3, width, 5), Color.Black * (0.35f * Fade));
    }

    /// <summary>Draws one frame of a sheet, standing on <see cref="Pos"/>, flipped when facing left, with the hit flash.</summary>
    protected void DrawFrame(SpriteBatch sb, Vector2 cam, Sprite sheet, int frame, int w, int h, int feetX, float lift = 0)
    {
        int fx = FaceLeft ? w - 1 - feetX : feetX;
        // Anchored at the feet, so a champion grows upwards and outwards from where it stands.
        var at = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - lift * Size - cam.Y));
        var origin = new Vector2(fx, h - 1);
        var src = new Rectangle(frame * w, 0, w, h);
        var effects = FaceLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = HurtTimer > 0 && (int)(HurtTimer * 20) % 2 == 0 ? new Color(255, 170, 170)
            : Chill > 0 ? new Color(165, 215, 255)
            : Champion ? new Color(255, 185, 170) : Color.White;
        sb.Draw(sheet, at, src, tint * Fade, 0, origin, Size, effects, 0);
        // Added on top with no alpha, the same picture brightens to white for a moment.
        if (Flash > 0) sb.Draw(sheet, at, src, new Color(255, 255, 255, 0) * (Flash / 0.12f * Fade), 0, origin, Size, effects, 0);
    }

    /// <summary>A little health bar over its head for a while after each hit.</summary>
    public void DrawBar(SpriteBatch sb, Vector2 cam)
    {
        if (_bar <= 0 || Dead || Fade <= 0) return;
        float a = Math.Min(1, _bar * 3) * Fade;
        int w = Champion ? 20 : 14, x = (int)MathF.Round(Pos.X - cam.X) - w / 2, y = (int)MathF.Round(Pos.Y - Height * Size - 6 - cam.Y);
        sb.Fill(new Rectangle(x - 1, y - 1, w + 2, 4), new Color(18, 10, 28) * a);
        int fill = (int)MathF.Ceiling(w * Hp / (float)MaxHp);
        var col = Hp * 3 <= MaxHp ? new Color(230, 90, 70) : new Color(240, 200, 80);
        sb.Fill(new Rectangle(x, y, fill, 2), col * a);
    }
}

/// <summary>A night slime: hops towards the farmer after dark and bumps into them.</summary>
public sealed class Slime : Monster
{
    Vector2 _vel;
    float _think;

    public Slime(Vector2 pos, int hp, int seed) : base(MonsterKind.Slime, pos, hp, seed) { }

    public override float Height => 10;
    public override Vector2 Eyes => Pos - new Vector2(0, 7 + Lift);
    public override Color EyeColor => new(255, 224, 112);

    float Hop => Anim % 0.7f;
    float Lift => Hop < 0.35f ? MathF.Sin(Hop / 0.35f * MathF.PI) * 5 : 0;

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _think -= dt;
        if (_think <= 0)
        {
            _think = 0.5f + (float)Rng.NextDouble() * 0.6f;
            var toFarmer = farmer - Pos;
            if (toFarmer.Length() < 130) _vel = Vector2.Normalize(toFarmer) * 26;
            else
            {
                float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
                _vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 12;
            }
        }
        // Slimes only move while in the air, in little hops.
        if (Hop >= 0.35f || HurtTimer > 0) return;
        if (!Walk(w, _vel * dt, avoid) && avoid(Pos + _vel * dt * 4)) _vel = -_vel;
    }

    public override int Strike(Vector2 farmer) => Active && Vector2.Distance(Pos, farmer) < 11 ? Monsters.Damage(Kind) : 0;

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        float t = Hop;
        int frame = t < 0.1f ? 1 : t < 0.35f ? 2 : 0;
        DrawShadow(sb, cam, 12);
        DrawFrame(sb, cam, Sprites.Slime, frame, Sprites.SlimeW, Sprites.SlimeH, 8, Lift);
    }
}

/// <summary>
/// A night gnome: quick and cheeky. It circles the farmer at a distance, crouches, then darts in
/// with its thorn and scampers off again. A good hit sends it running early.
/// </summary>
public sealed class Gnome : Monster
{
    enum State { Wander, Circle, Windup, Dash, Retreat }
    State _state;
    float _timer, _steps;
    int _spin;
    Vector2 _dir, _wander;

    public Gnome(Vector2 pos, int hp, int seed) : base(MonsterKind.Gnome, pos, hp, seed)
    {
        _spin = Rng.Next(2) == 0 ? -1 : 1;
        _timer = 1;
    }

    public override float Height => 15;
    public override float Radius => 6;
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? 2 : -2, 9);
    public override Color EyeColor => new(255, 228, 106);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        if (HurtTimer > 0.2f) return; // knocked off its feet for a moment
        switch (_state)
        {
            case State.Wander:
                if (_timer <= 0)
                {
                    _timer = 1 + (float)Rng.NextDouble() * 2;
                    float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
                    _wander = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (Rng.Next(3) == 0 ? 0 : 24);
                }
                Step(w, _wander * dt, avoid);
                if (dist < 150) Go(State.Circle, 1.4f + (float)Rng.NextDouble() * 1.4f);
                break;

            case State.Circle:
            {
                // Round the farmer at a wary distance, closing in as it goes.
                var away = Pos - farmer;
                float angle = MathF.Atan2(away.Y, away.X) + 0.5f * _spin;
                var spot = farmer + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.7f) * 40;
                if (!Step(w, Toward(Pos, spot) * 52 * dt, avoid)) _spin = -_spin;
                FaceLeft = farmer.X < Pos.X;
                if (dist > 200) Go(State.Wander, 1);
                else if (_timer <= 0 && dist < 75)
                {
                    Go(State.Windup, 0.4f);
                    Say = "gnome";
                }
                break;
            }

            case State.Windup:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Dash, 0.4f);
                }
                break;

            case State.Dash:
                if (!Step(w, _dir * 165 * dt, avoid) || _timer <= 0) Go(State.Retreat, 0.8f);
                break;

            case State.Retreat:
                if (!Step(w, Toward(farmer, Pos) * 62 * dt, avoid)) _spin = -_spin;
                if (_timer <= 0) Go(State.Circle, 1.2f + (float)Rng.NextDouble() * 1.6f);
                break;
        }
    }

    void Go(State s, float time)
    {
        _state = s;
        _timer = time;
    }

    bool Step(World w, Vector2 step, Func<Vector2, bool> avoid)
    {
        _steps += step.Length();
        return Walk(w, step, avoid);
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Dash && Vector2.Distance(Pos, farmer) < 12 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Retreat, 0.9f);

    protected override void Hurt(Vector2 from)
    {
        Go(State.Retreat, 0.7f);
        if (!Dead) Say = "gnomehurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.GnomeHurt
            : _state == State.Windup ? Sprites.GnomeWindup
            : _state == State.Dash ? Sprites.GnomeDash
            : (int)(_steps / 4) % 4;
        // A shiver in the wind-up gives the dash away.
        float shake = _state == State.Windup ? MathF.Sin(Anim * 60) * 0.6f : 0;
        DrawShadow(sb, cam, 11);
        DrawFrame(sb, cam, Sprites.Gnome, frame, Sprites.GnomeW, Sprites.GnomeH, Sprites.GnomeFeetX, shake);
    }
}

/// <summary>
/// A night skeleton: slow, sturdy and hard-hitting. It plods after the farmer, raises its bone
/// club, and brings it down; a hit while the club is up knocks it off balance. When beaten it
/// falls apart into a heap of bones. It climbs out of one when it appears, too.
/// </summary>
public sealed class Skeleton : Monster
{
    enum State { Rising, Wander, Chase, Windup, Swing, Recover }
    State _state = State.Rising;
    float _timer = 0.9f, _steps;
    Vector2 _wander;
    bool _swung;

    public Skeleton(Vector2 pos, int hp, int seed) : base(MonsterKind.Skeleton, pos, hp, seed) { }

    public override void ShowNow()
    {
        base.ShowNow();
        _state = State.Chase;
    }

    public override float Height => 22;
    public override float Radius => 7;
    protected override float Weight => 2.4f;
    protected override float FadeOutRate => 0.8f; // stays a while as a heap of bones
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? 3 : -3, 22);
    public override Color EyeColor => new(138, 244, 230);

    /// <summary>Where the club comes down: a little in front.</summary>
    Vector2 ClubAt => Pos + new Vector2(FaceLeft ? -12 : 12, -2);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Rising:
                if (_timer <= 0) _state = State.Wander;
                break;

            case State.Wander:
                if (_timer <= 0)
                {
                    _timer = 1.5f + (float)Rng.NextDouble() * 2;
                    float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
                    _wander = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (Rng.Next(3) == 0 ? 0 : 12);
                }
                Step(w, _wander * dt, avoid);
                if (dist < 160) _state = State.Chase;
                break;

            case State.Chase:
                if (HurtTimer > 0.2f) break;
                var to = farmer - Pos;
                // Lines up beside the farmer, so the club comes down sideways.
                var aim = farmer + new Vector2(to.X > 0 ? -12 : 12, 0);
                Step(w, Toward(Pos, aim) * 27 * dt, avoid);
                FaceLeft = to.X < 0;
                if (dist > 220) _state = State.Wander;
                else if (MathF.Abs(to.Y) < 10 && MathF.Abs(to.X) < 24)
                {
                    Go(State.Windup, 0.6f);
                    Say = "rattle";
                }
                break;

            case State.Windup:
                if (_timer <= 0)
                {
                    Go(State.Swing, 0.18f);
                    _swung = false;
                    Say = "club";
                }
                break;

            case State.Swing:
                if (_timer <= 0) Go(State.Recover, 0.75f);
                break;

            case State.Recover:
                if (_timer <= 0) _state = State.Chase;
                break;
        }
    }

    void Go(State s, float time)
    {
        _state = s;
        _timer = time;
    }

    void Step(World w, Vector2 step, Func<Vector2, bool> avoid)
    {
        _steps += step.Length();
        Walk(w, step, avoid);
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Swing && !_swung && Vector2.Distance(ClubAt, farmer) < 14 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => _swung = true;

    protected override void Hurt(Vector2 from)
    {
        // A hit while the club is up knocks it off balance.
        if (_state == State.Windup) Go(State.Recover, 0.5f);
        Say = Dead ? "bones" : "rattle";
        if (Dead) _timer = 0;
    }

    protected override void Dying(float dt) => _timer += dt;

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame;
        if (Dead) frame = Sprites.SkeletonFall + Math.Min(2, (int)(_timer / 0.12f));
        else if (_state == State.Rising) frame = Sprites.SkeletonFall + Math.Clamp((int)(_timer / 0.3f), 0, 2);
        else frame = _state switch
        {
            State.Windup => Sprites.SkeletonWindup,
            State.Swing => Sprites.SkeletonSwing,
            State.Recover => Sprites.SkeletonRecover,
            _ => (int)(_steps / 5) % 4,
        };
        float shake = _state == State.Windup && !Dead ? MathF.Sin(Anim * 50) * 0.5f : 0;
        DrawShadow(sb, cam, 14);
        DrawFrame(sb, cam, Sprites.Skeleton, frame, Sprites.SkeletonW, Sprites.SkeletonH, Sprites.SkeletonFeetX, shake);
    }
}
