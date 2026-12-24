using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// What a monster can let fly: an arrow, a bomb, a bottle of fire, a boulder, a golem's quake, a bolt, a web;
/// and from the great bosses, an ice shard, a glob of venom, a lump of molten slag, or a drip of molten iron.
/// </summary>
public enum Missile { Arrow, Bomb, Molotov, Boulder, Quake, Bolt, Web, Frost, Venom, Slag, Drip, Sting }

/// <summary>Something a monster has let fly, from where (on the ground below it) and at where, and how much it hurts.</summary>
/// <summary>Something thrown, shot or lobbed. A tint colours a bolt or a stinger for the boss that looses it.</summary>
public readonly record struct Launch(Missile Kind, Vector2 From, Vector2 To, int Damage, Color Tint = default);

/// <summary>
/// Something that comes out after dark: it fades in, keeps away from lights, comes after the
/// farmer, staggers and flashes when hit, shows how hurt it is, and fades away at dawn or when
/// beaten. Each kind decides how it moves and how it attacks.
/// </summary>
public abstract partial class Monster : IActor
{
    public readonly MonsterKind Kind;
    public Vector2 Pos;
    public int Hp;
    public readonly int MaxHp;
    public bool Leaving;
    public bool Dead => Hp <= 0;

    /// <summary>Counts down after a hit: the red flicker and the stagger.</summary>
    public float HurtTimer;
    /// <summary>Its squash and stretch: breathing, steps, hops and hits.</summary>
    public readonly Bounce Bounce = new(Random.Shared.Next(100));
    float _lastLift;
    /// <summary>Counts down after a hit: the white flash.</summary>
    protected float Flash;
    /// <summary>How long the health bar stays up after a hit.</summary>
    float _bar, _barShow, _trail = -1, _trailHold;
    int _seenHp = int.MaxValue;
    /// <summary>0 to 1: fades in on arrival, out at dawn or when beaten.</summary>
    protected float Fade;
    protected Vector2 Shove;
    protected float Anim;
    protected bool FaceLeft;
    protected readonly Random Rng;

    /// <summary>A sound to play from where the monster stands, set for one update.</summary>
    public string? Say;

    /// <summary>Something it let fly this update (an arrow, a bomb, a fire bottle), for the scene to send on its way.</summary>
    public Launch? Throw;

    /// <summary>More it let fly this update all at once (a fan of webs, a rain of molten iron), for the scene to send.</summary>
    public readonly List<Launch> Volley = new();

    /// <summary>Monsters it called out of the dark this update (a boss's brood), for the scene to bring.</summary>
    public (MonsterKind Kind, int Count)? Call;

    /// <summary>How many of the brood it called are still about: the scene counts them.</summary>
    public int Minions;

    /// <summary>
    /// Which side of the farmer to come at them from, as a direction out from the farmer: mostly behind
    /// them, while another keeps them busy in front. Zero means straight at them. The scene hands these out.
    /// </summary>
    public Vector2 Flank;

    /// <summary>Seconds since the farmer last hit it.</summary>
    public float SinceHit = 99;

    /// <summary>Does it fight up close, and so take part in surrounding the farmer? Archers and brutes keep their distance.</summary>
    public virtual bool Melee => true;

    /// <summary>It has caught sight of the farmer (set by the scene, once, the first time they come near).</summary>
    public bool Noticed;

    /// <summary>Glowing red as a warning (a brute about to throw).</summary>
    protected bool Warn;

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

    /// <summary>Seconds left of a dance: the eleven bells have gone, and nobody can stand still. It neither comes nor bites meanwhile.</summary>
    public float Dancing;
    /// <summary>How far into the dance it is.</summary>
    float _danceT;

    /// <summary>The bells: off it goes, each on a foot of its own.</summary>
    public void Dance(float seconds)
    {
        if (Dead || Leaving) return;
        if (Dancing <= 0) _danceT = Seed % 7 * 0.05f;
        Dancing = Math.Max(Dancing, seconds);
        Shove = Vector2.Zero;
    }

    /// <summary>Seconds left in a block of ice, with its head spinning, and in the still hour.</summary>
    public float Frozen, Dazed, Slowed;
    /// <summary>It can neither come nor bite just now.</summary>
    public bool Helpless => Dancing > 0 || Frozen > 0 || Dazed > 0;

    public void Freeze(float seconds) { if (!Dead && !Leaving) { Frozen = Math.Max(Frozen, seconds); Shove = Vector2.Zero; } }
    public void Stun(float seconds) { if (!Dead && !Leaving) Dazed = Math.Max(Dazed, seconds); }
    public void Slow(float seconds) { if (!Dead && !Leaving) Slowed = Math.Max(Slowed, seconds); }

    /// <summary>The ice it's in, or the stars it sees.</summary>
    public void DrawSpell(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int h = (int)(Height * Size) + 5, w = (int)(Math.Max(Radius * 2, Height * 0.7f) * Size) + 6;
        int x = (int)MathF.Round(Pos.X - cam.X), y = (int)MathF.Round(Pos.Y - cam.Y) + 2;
        if (Frozen > 0)
        {
            float a = Math.Min(1, Frozen * 2.5f) * Fade;
            int shake = Frozen < 0.7f ? (int)MathF.Round(MathF.Sin(Frozen * 60)) : 0;
            for (int i = 0; i < h; i++)
            {
                // A rough block, narrower at the top, with a slanting shine in it.
                int half = w / 2 - Math.Max(0, 4 - i) - (i % 7 == 3 ? 1 : 0), row = y - h + i;
                sb.Fill(new Rectangle(x - half + shake, row, half * 2, 1), new Color(150, 210, 250) * (0.42f * a));
                sb.Fill(new Rectangle(x - half + shake, row, 1, 1), new Color(235, 250, 255) * (0.9f * a));
                sb.Fill(new Rectangle(x + half - 1 + shake, row, 1, 1), new Color(80, 140, 200) * (0.8f * a));
                int glint = x - half + 3 + (h - i) / 3;
                if (glint < x + half - 3) sb.Fill(new Rectangle(glint + shake, row, 2, 1), Color.White * (0.5f * a));
            }
            sb.Fill(new Rectangle(x - w / 2 + 4 + shake, y - h, w - 8, 1), Color.White * (0.9f * a));
            for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(x - w / 2 + i * w / 4 + shake, y - 3 - i % 2, 3, 4 + i % 2), new Color(215, 242, 255) * (0.85f * a));
        }
        if (Dazed > 0)
            for (int i = 0; i < 4; i++)
            {
                float a = Dazed * 6 + i * MathF.Tau / 4;
                int sx = x + (int)MathF.Round(MathF.Cos(a) * 9), sy = y - h - 3 + (int)MathF.Round(MathF.Sin(a) * 3);
                sb.Fill(new Rectangle(sx - 1, sy, 3, 1), new Color(255, 226, 110) * Fade);
                sb.Fill(new Rectangle(sx, sy - 1, 1, 3), new Color(255, 246, 200) * Fade);
            }
    }

    /// <summary>The notes that go up over a dancing one.</summary>
    public void DrawNotes(SpriteBatch sb, Vector2 cam)
    {
        if (Dancing <= 0 || Fade <= 0) return;
        Emotes.DrawOver(sb, Emote.Dance, _danceT, new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - Height * Size - 4 - cam.Y)), 0, Seed);
    }

    /// <summary>How big it's drawn and how wide it is to hit: champions are a third bigger.</summary>
    public virtual float Size => Champion ? 1.3f : 1;

    /// <summary>The number that makes its looks and moves; a friend's copy is made from the same.</summary>
    public int Seed { get; }

    /// <summary>Its number in a game with friends (0 when it's only in this game).</summary>
    public int NetId;

    /// <summary>Brought by the owner from the Admin tab: it stays out in daylight until it's beaten.</summary>
    public bool Summoned;
    /// <summary>It slept out in the valley until somebody went looking there for a quest (see <see cref="Quests"/>).</summary>
    public bool Lair;

    /// <summary>How many blows it has taken.</summary>
    public int Struck { get; private set; }

    /// <summary>Beaten, but held where it stands for a boss's last moment: it neither falls nor fades by itself.</summary>
    public bool Held;
    /// <summary>While it's held: how much it shakes (in pixels), and how brightly the light in it shows through (0 to 1).</summary>
    public float Tremble, Blaze;
    public Color BlazeColor = new(255, 236, 190);

    /// <summary>The picture it was last drawn with while held: which part of which sheet, where its feet are in it, which way round.</summary>
    public (Sprite Sheet, Rectangle Src, Vector2 Origin, bool Flip, Vector2 Feet)? Last { get; private set; }

    /// <summary>A little more of its falling, while it's held.</summary>
    public void FallOn(float dt)
    {
        Flash = Math.Max(0, Flash - dt);
        HurtTimer = Math.Max(0, HurtTimer - dt);
        Anim += dt;
        Dying(dt);
    }

    /// <summary>Gone from one moment to the next.</summary>
    public void Vanish()
    {
        Held = false;
        Fade = 0;
    }

    protected Monster(MonsterKind kind, Vector2 pos, int hp, int seed)
    {
        Seed = seed;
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
        Throw = null;
        Volley.Clear();
        Call = null;
        Beat = ShowBeat.None;
        SinceHit += dt;
        if (Held) return;
        Fade = Leaving || Dead ? Math.Max(0, Fade - dt * FadeOutRate) : Math.Min(1, Fade + dt * 1.5f);
        HurtTimer = Math.Max(0, HurtTimer - dt);
        Flash = Math.Max(0, Flash - dt);
        Chill = Math.Max(0, Chill - dt);
        _bar = Math.Max(0, _bar - dt);
        // The bar shows once it has seen the farmer or been hit, and fades in and out gently.
        _barShow = MathHelper.Clamp(_barShow + dt * ((Noticed || _bar > 0) && !Lurking && !Dead ? 4 : -3), 0, 1);
        // Damage taken lingers as a pale strip, then drains away to the new health.
        if (_trail < Hp) _trail = Hp;
        if (_seenHp > Hp)
        {
            _trailHold = 0.65f;
            _seenHp = Hp;
        }
        if (_trailHold > 0) _trailHold -= dt;
        else _trail = Math.Max(Hp, _trail - MaxHp * 0.55f * dt);
        if (Frozen <= 0) Anim += dt * (Slowed > 0 ? 0.35f : 1);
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
            Say = Kind switch { MonsterKind.IronGolem => "forgeroar", MonsterKind.Skeleton => "rattle", MonsterKind.Gnome => "gnome", MonsterKind.Golem => "golemwake", MonsterKind.King => "kingwake", MonsterKind.Bat => "bat", MonsterKind.Wolf => "growl", MonsterKind.Ghost => "ghost", MonsterKind.Mage => "magecast", MonsterKind.Spider or MonsterKind.Weaver => "spiderskitter", _ => "slime" };
        }

        if (Dancing > 0)
        {
            Dancing = Math.Max(0, Dancing - dt);
            _danceT += dt;
            return;
        }
        Slowed = Math.Max(0, Slowed - dt);
        if (Frozen > 0)
        {
            Frozen = Math.Max(0, Frozen - dt);
            return;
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
        if (Dazed > 0)
        {
            Dazed = Math.Max(0, Dazed - dt);
            return;
        }
        Think(dt * Pace * (Chill > 0 ? 0.5f : 1) * (Slowed > 0 ? Powers.HushPace : 1), w, farmer, avoid);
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

    /// <summary>
    /// A blow from the farmer: damage, a push away from them, and a flash. Returns false if it was
    /// caught on a shield instead (no damage, but the shield is gone).
    /// </summary>
    public bool Hit(int damage, Vector2 from, float strength)
    {
        var d = Pos - from;
        if (d.LengthSquared() > 0.01f) d.Normalize();
        SinceHit = 0;
        Flash = 0.12f;
        if (Block(from))
        {
            // Rocked back on its heels behind the shield.
            Shove = d * strength * 1.3f / (Weight * Size);
            HurtTimer = 0.2f;
            Bounce.Kick(-1.2f);
            return false;
        }
        EndShow();
        Hp = Math.Max(0, Hp - damage);
        Struck++;
        Shove = d * strength / (Weight * Size);
        HurtTimer = 0.35f;
        Bounce.Kick(-2.2f);
        _bar = 2.5f;
        Hurt(from);
        return true;
    }

    /// <summary>Takes the blow on something (a shield) instead of the body? Called once for each blow.</summary>
    protected virtual bool Block(Vector2 from) => false;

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

    /// <summary>
    /// Where to head for to reach <paramref name="spot"/> beside the farmer: straight there, or, when the
    /// farmer stands in the way, round them first at a safe distance, so it comes at their back from the side.
    /// </summary>
    protected Vector2 Approach(Vector2 farmer, Vector2 spot)
    {
        var a = Pos - farmer;
        var b = spot - farmer;
        if (a.LengthSquared() < 1 || b.LengthSquared() < 1) return spot;
        float from = MathF.Atan2(a.Y, a.X);
        float turn = MathHelper.WrapAngle(MathF.Atan2(b.Y, b.X) - from);
        if (MathF.Abs(turn) < 0.9f) return spot;
        float r = Math.Max(a.Length(), 30);
        float angle = from + MathF.Sign(turn) * 0.8f;
        return farmer + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * r;
    }

    public abstract void Draw(SpriteBatch sb, Vector2 cam);

    /// <summary>How solid it looks (a ghost is see-through; a mage fades as it blinks away).</summary>
    protected virtual float Opacity => 1;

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
        Sun.Smudge(sb, Pos - cam, width * 0.8f, width * 1.6f * Size, Fade);
    }

    /// <summary>Draws one frame of a sheet, standing on <see cref="Pos"/>, flipped when facing left, with the hit flash.</summary>
    protected void DrawFrame(SpriteBatch sb, Vector2 cam, Sprite sheet, int frame, int w, int h, int feetX, float lift = 0)
    {
        bool faced = FaceLeft;
        float sway = 0;
        if (Dancing > 0)
        {
            // Hop, hop, turn round.
            lift += MathF.Abs(MathF.Sin(_danceT * MathF.PI * 3)) * 6;
            sway = MathF.Round(MathF.Sin(_danceT * MathF.PI * 1.5f) * 2);
            FaceLeft = (int)(_danceT * 1.5f) % 2 == 0;
        }
        int fx = FaceLeft ? w - 1 - feetX : feetX;
        // Anchored at the feet, so a champion grows upwards and outwards from where it stands.
        var at = new Vector2(MathF.Round(Pos.X - cam.X) + sway, MathF.Round(Pos.Y - lift * Size - cam.Y));
        var origin = new Vector2(fx, h - 1);
        var src = new Rectangle(frame * w, 0, w, h);
        if (Held)
        {
            Last = (sheet, src, origin, FaceLeft, Pos - new Vector2(0, lift * Size));
            if (Tremble > 0) at += new Vector2(MathF.Round(MathF.Sin(Anim * 71) * Tremble), MathF.Round(MathF.Sin(Anim * 53) * Tremble * 0.4f));
        }
        // Squash and stretch: a stretch leaving the ground, a squash landing, breathing at rest.
        Bounce.Step(Pos);
        if (lift > 1.5f && _lastLift <= 1.5f) Bounce.Kick(1.6f);
        if (lift <= 1.5f && _lastLift > 1.5f) Bounce.Kick(-2.6f);
        _lastLift = lift;
        var scale = Bounce.Scale(w, h, Size);
        var effects = FaceLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        bool warnOn = Warn && (int)(Anim * 8) % 2 == 0;
        var tint = warnOn ? WarnTint
            : HurtTimer > 0 && (int)(HurtTimer * 20) % 2 == 0 ? new Color(255, 170, 170)
            : Chill > 0 || Frozen > 0 ? new Color(165, 215, 255)
            : Slowed > 0 ? new Color(180, 235, 220)
            : Champion ? new Color(255, 185, 170) : Color.White;
        sb.Draw(sheet, at, src, tint * (Fade * Opacity), 0, origin, scale, effects, 0);
        // Added on top with no alpha, the same picture brightens to white for a moment.
        if (Flash > 0) sb.Draw(sheet, at, src, new Color(255, 255, 255, 0) * (Flash / 0.12f * Fade * Opacity), 0, origin, scale, effects, 0);
        if (Held && Blaze > 0) sb.Draw(sheet, at, src, new Color(BlazeColor.R, BlazeColor.G, BlazeColor.B, (byte)0) * (Blaze * Fade), 0, origin, scale, effects, 0);
        // A brute's warning: it blazes red, on and off, before it throws.
        if (warnOn) sb.Draw(sheet, at, src, new Color(WarnGlow.R, WarnGlow.G, WarnGlow.B, (byte)0) * (WarnShine * Fade * Opacity), 0, origin, scale, effects, 0);
        FaceLeft = faced;
    }

    /// <summary>How it looks while it warns of something coming: tinted, then blazing on and off in a colour.</summary>
    protected virtual Color WarnTint => new(255, 120, 110);
    public virtual Color WarnGlow => new(255, 40, 20);
    protected virtual float WarnShine => 0.85f;

    int _pose = -1;

    /// <summary>Kicks the squash and stretch once when it changes pose: rearing up stretches, a blow squashes.</summary>
    protected void Pose(int pose, float kick)
    {
        if (pose == _pose) return;
        _pose = pose;
        if (kick != 0) Bounce.Kick(kick);
    }

    /// <summary>
    /// A health bar over its head in a forged iron frame with bronze end caps (gold for a champion): red health,
    /// and after each blow a pale strip of what was lost, which holds for a moment and then drains down to the new
    /// health. Bosses have their own great bar along the bottom of the screen instead.
    /// </summary>
    public void DrawBar(SpriteBatch sb, Vector2 cam)
    {
        if (_barShow <= 0 || Fade <= 0 || Monsters.IsBoss(Kind)) return;
        float a = _barShow * Fade;
        int w = Champion ? 30 : 22;
        int x = (int)MathF.Round(Pos.X - cam.X) - w / 2, y = (int)MathF.Round(Pos.Y - Height * Size - 9 - cam.Y);
        var iron = Champion ? new Color(150, 116, 40) : new Color(58, 54, 62);
        var ironHi = Champion ? new Color(232, 196, 96) : new Color(120, 116, 126);
        var cap = Champion ? new Color(246, 214, 110) : new Color(176, 120, 64);
        // The frame: a dark plate with a lighter top edge.
        sb.Fill(new Rectangle(x - 2, y - 2, w + 4, 7), Color.Black * (0.55f * a));
        sb.Fill(new Rectangle(x - 1, y - 1, w + 2, 5), iron * a);
        sb.Fill(new Rectangle(x - 1, y - 1, w + 2, 1), ironHi * a);
        sb.Fill(new Rectangle(x, y, w, 3), new Color(24, 10, 12) * a);
        // Lost health, pale and fading, then the red that's left: bright along the top, darker beneath.
        float hp = Math.Max(0, Hp) / (float)MaxHp, trail = Math.Clamp(_trail, 0, MaxHp) / MaxHp;
        int fill = Hp > 0 ? Math.Max(1, (int)MathF.Ceiling(w * hp)) : 0, lost = (int)MathF.Ceiling(w * trail);
        if (lost > fill) sb.Fill(new Rectangle(x + fill, y, lost - fill, 3), new Color(236, 196, 120) * a);
        if (fill > 0)
        {
            sb.Fill(new Rectangle(x, y, fill, 3), new Color(150, 22, 26) * a);
            sb.Fill(new Rectangle(x, y, fill, 1), new Color(222, 64, 52) * a);
            sb.Fill(new Rectangle(x, y + 2, fill, 1), new Color(98, 12, 18) * a);
        }
        // Rivets along the frame, and pointed end caps like a sword's crossguard.
        for (int rx = x + 5; rx < x + w - 3; rx += 6) sb.Fill(new Rectangle(rx, y - 1, 1, 1), ironHi * (0.8f * a));
        foreach (int ex in new[] { x - 3, x + w + 1 })
        {
            sb.Fill(new Rectangle(ex, y, 2, 3), cap * a);
            sb.Fill(new Rectangle(ex + (ex < x ? -1 : 2), y + 1, 1, 1), cap * a);
            sb.Fill(new Rectangle(ex, y, 2, 1), Color.White * (0.35f * a));
        }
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
            // Hops for the farmer's back when told to, round them rather than into their sword.
            var aim = Flank == Vector2.Zero ? farmer : Approach(farmer, farmer + Flank * 10);
            if (toFarmer.Length() < 130) _vel = Toward(Pos, aim) * 26;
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
                // Round the farmer at a wary distance, closing in as it goes, making for their back when
                // told to and only darting in once it's there (or tired of waiting).
                var away = Pos - farmer;
                float now = MathF.Atan2(away.Y, away.X);
                bool placed = true;
                if (Flank != Vector2.Zero)
                {
                    float turn = MathHelper.WrapAngle(MathF.Atan2(Flank.Y, Flank.X) - now);
                    _spin = turn > 0 ? 1 : -1;
                    placed = MathF.Abs(turn) < 0.6f || _timer < -2.5f;
                }
                float angle = now + 0.5f * _spin;
                var spot = farmer + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.7f) * 40;
                if (!Step(w, Toward(Pos, spot) * 52 * dt, avoid)) _spin = -_spin;
                FaceLeft = farmer.X < Pos.X;
                if (dist > 200) Go(State.Wander, 1);
                else if (_timer <= 0 && dist < 75 && placed)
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
        Pose((int)_state, _state switch { State.Windup => -1.2f, State.Dash => 1.8f, _ => 0 });
        DrawShadow(sb, cam, 11);
        DrawFrame(sb, cam, Sprites.Gnome, frame, Sprites.GnomeW, Sprites.GnomeH, Sprites.GnomeFeetX, shake);
    }
}

/// <summary>
/// A night skeleton: slow, sturdy and hard-hitting. It plods after the farmer, raises its weapon,
/// and brings it down; a hit while it's raised knocks it off balance. When beaten it falls apart
/// into a heap of bones (and it climbs out of one when it appears). There are five kinds:
/// <list type="bullet">
/// <item>the plain one with a bone club;</item>
/// <item>a quick cutthroat that darts in with a knife;</item>
/// <item>one behind a wooden shield, which takes the first blow and breaks;</item>
/// <item>an archer that keeps its distance and shoots;</item>
/// <item>a big brute that slams up close and, from further off, glows red for two seconds and then
/// throws a bomb or a fire bottle at the farmer's feet.</item>
/// </list>
/// </summary>
public sealed class Skeleton : Monster
{
    enum State { Rising, Wander, Chase, Windup, Swing, Recover, Warn }
    public readonly SkeletonType Type;
    State _state = State.Rising;
    float _timer = 0.9f, _steps, _chase, _reload;
    Vector2 _wander, _lunge;
    int _spin;
    bool _swung, _shield;

    /// <summary>How long a brute glows red before it throws.</summary>
    public const float WarnTime = 2f;

    public Skeleton(Vector2 pos, int hp, int seed, SkeletonType type = SkeletonType.Club) : base(MonsterKind.Skeleton, pos, hp, seed)
    {
        Type = type;
        _shield = type == SkeletonType.Shield;
        _spin = Rng.Next(2) == 0 ? -1 : 1;
        _reload = 1.5f + (float)Rng.NextDouble() * 2;
    }

    public override void ShowNow()
    {
        base.ShowNow();
        _state = State.Chase;
    }

    /// <summary>Still behind its shield: the next blow only breaks it.</summary>
    public bool Shielded => _shield;
    /// <summary>A brute glowing red, about to throw.</summary>
    public bool Warning => _state == State.Warn && !Dead;
    /// <summary>For a look at it: a brute caught part-way through its warning.</summary>
    public void StartWarning(float elapsed = 0)
    {
        Go(State.Warn, (WarnTime - elapsed) * Pace);
        Warn = true;
    }

    public override float Size => Type == SkeletonType.Brute ? (Champion ? 1.75f : 1.45f) : base.Size;
    public override bool Melee => Type is not (SkeletonType.Archer or SkeletonType.Brute);
    public override float Height => 22;
    public override float Radius => 7;
    protected override float Weight => Type switch { SkeletonType.Brute => 4, SkeletonType.Knife => 1.6f, _ => 2.4f };
    protected override float FadeOutRate => 0.8f; // stays a while as a heap of bones
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? 3 : -3, 22) * Size;
    public override Color EyeColor => Type == SkeletonType.Brute ? new(255, 120, 80) : new(138, 244, 230);

    float Speed => Type switch
    {
        SkeletonType.Knife => 44,
        SkeletonType.Shield => 24,
        SkeletonType.Archer => 30,
        SkeletonType.Brute => 20,
        _ => 27,
    };

    /// <summary>How far in front the weapon reaches, and so how far to one side of the farmer it lines up.</summary>
    float Reach => (Type == SkeletonType.Knife ? 11 : 12) * Size;

    /// <summary>Where the blow comes down: a little in front.</summary>
    Vector2 WeaponAt => Pos + new Vector2(FaceLeft ? -Reach : Reach, -2);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        _reload -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        Warn = _state == State.Warn;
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
                if (dist < (Type == SkeletonType.Archer ? 190 : 160)) Go(State.Chase, 0);
                break;

            case State.Chase:
                if (HurtTimer > 0.2f) break;
                _chase += dt;
                if (dist > 220)
                {
                    _state = State.Wander;
                    break;
                }
                if (Type == SkeletonType.Archer) Keep(dt, w, farmer, avoid);
                else if (Type == SkeletonType.Brute && _reload <= 0 && dist is > 40 and < 130 && Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: true))
                {
                    // Stops dead and blazes red: a bomb or a fire bottle is coming. Two seconds by the clock,
                    // however quick the world makes its monsters (its time runs at Pace).
                    Go(State.Warn, WarnTime * Pace);
                    Warn = true;
                    Say = "fuse";
                }
                else Close(dt, w, farmer, avoid);
                FaceLeft = farmer.X < Pos.X;
                break;

            case State.Windup:
                if (Type == SkeletonType.Archer) FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    _swung = false;
                    if (Type == SkeletonType.Archer)
                    {
                        // Loose: an arrow straight at where the farmer stands now (if it can still see them).
                        var bow = Pos + new Vector2(FaceLeft ? -7 : 7, 0);
                        if (!Physics.ClearShot(w, bow.X, bow.Y, farmer.X, farmer.Y))
                        {
                            Go(State.Chase, 0);
                            _reload = 0.6f;
                            break;
                        }
                        Throw = new Launch(Missile.Arrow, bow, farmer, Monsters.Damage(Type));
                        Say = "arrow";
                        Go(State.Swing, 0.2f);
                        _reload = 1.4f + (float)Rng.NextDouble() * 0.9f;
                        break;
                    }
                    Go(State.Swing, Type == SkeletonType.Knife ? 0.16f : 0.18f);
                    _lunge = Toward(Pos, farmer);
                    Say = Type == SkeletonType.Knife ? "swing" : "club";
                }
                break;

            case State.Swing:
                // A cutthroat throws itself forward with the jab.
                if (Type == SkeletonType.Knife) Step(w, _lunge * 120 * dt, avoid);
                if (_timer <= 0) Go(State.Recover, Type switch { SkeletonType.Knife => 0.45f, SkeletonType.Archer => 0.4f, SkeletonType.Brute => 1f, _ => 0.75f });
                break;

            case State.Recover:
                if (_timer <= 0) Go(State.Chase, 0);
                break;

            case State.Warn:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    // Over its head and away, to land at the farmer's feet. Not if they've slipped behind a wall.
                    if (!Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: true))
                    {
                        Warn = false;
                        Go(State.Recover, 0.5f);
                        _reload = 1.2f;
                        break;
                    }
                    var kind = Rng.Next(2) == 0 ? Missile.Bomb : Missile.Molotov;
                    Throw = new Launch(kind, Pos + new Vector2(FaceLeft ? 4 : -4, 0), farmer, Monsters.Damage(Type));
                    Say = "throw";
                    Warn = false;
                    Go(State.Recover, 0.7f);
                    _reload = 4.5f + (float)Rng.NextDouble() * 2;
                }
                break;
        }
    }

    /// <summary>
    /// Closing in to strike: to one side of the farmer (the weapon swings sideways), on whichever side
    /// it was told to take, going round them to get there. Raises its weapon once it's in place.
    /// </summary>
    void Close(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        var to = farmer - Pos;
        int side = MathF.Abs(Flank.X) > 0.2f ? MathF.Sign(Flank.X) : to.X > 0 ? -1 : 1;
        var spot = farmer + new Vector2(side * Reach, Flank.Y * 10);
        bool front = Flank == Vector2.Zero;
        var aim = front ? farmer + new Vector2(to.X > 0 ? -Reach : Reach, 0) : Approach(farmer, spot);
        Step(w, Toward(Pos, aim) * Speed * dt, avoid);
        bool linedUp = MathF.Abs(to.Y) < 10 && MathF.Abs(to.X) < Reach * 2;
        // Once it has been circling a while it takes whatever opening it gets.
        bool ready = front ? linedUp : Vector2.Distance(Pos, spot) < 6 || (linedUp && _chase > 3);
        if (!ready) return;
        _chase = 0;
        Go(State.Windup, Type switch { SkeletonType.Knife => 0.25f, SkeletonType.Brute => 0.8f, _ => 0.6f });
        Say = "rattle";
    }

    /// <summary>An archer keeps a bowshot away, backing off if the farmer comes close, and draws when it can.</summary>
    void Keep(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        var to = farmer - Pos;
        float dist = to.Length();
        var dir = Toward(Pos, farmer);
        var move = dist < 64 ? -dir : dist > 105 ? dir : new Vector2(-dir.Y, dir.X) * _spin * 0.5f;
        if (!Step(w, move * Speed * dt, avoid) && dist < 64) _spin = -_spin;
        if (Rng.NextDouble() < dt * 0.3) _spin = -_spin;
        if (_reload <= 0 && dist is > 28 and < 150 && Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y))
        {
            Go(State.Windup, 0.8f);
            Say = "rattle";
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

    public override int Strike(Vector2 farmer)
    {
        if (!Active || _state != State.Swing || _swung || Type == SkeletonType.Archer) return 0;
        float reach = Type == SkeletonType.Brute ? 14 * Size : Type == SkeletonType.Knife ? 12 : 14;
        return Vector2.Distance(WeaponAt, farmer) < reach ? Monsters.Damage(Type) : 0;
    }

    public override void Landed(Vector2 farmer) => _swung = true;

    /// <summary>A blow hard enough to split the shield and go on through (the Warrior path).</summary>
    public void SplitShield()
    {
        if (!_shield) return;
        _shield = false;
        Say = "shieldbreak";
    }

    protected override bool Block(Vector2 from)
    {
        if (!_shield) return false;
        // The shield takes it, and splits apart; the blow knocks it out of a wind-up too.
        _shield = false;
        Say = "shieldbreak";
        if (_state == State.Windup) Go(State.Recover, 0.5f);
        return true;
    }

    protected override void Hurt(Vector2 from)
    {
        // A hit while the weapon is up knocks it off balance (a brute is too big to care).
        if (_state == State.Windup && Type != SkeletonType.Brute) Go(State.Recover, 0.5f);
        Say = Dead ? "bones" : "rattle";
        if (Dead)
        {
            _timer = 0;
            Warn = false;
        }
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
            State.Warn => Sprites.SkeletonThrow,
            _ => (int)(_steps / 5) % 4,
        };
        float shake = (_state is State.Windup or State.Warn) && !Dead ? MathF.Sin(Anim * 50) * 0.5f : 0;
        int sheet = Type == SkeletonType.Shield && !_shield ? Sprites.SkeletonShieldless : (int)Type;
        Pose((int)_state, _state switch { State.Windup or State.Warn => 1.2f, State.Swing => -2f, _ => 0 });
        DrawShadow(sb, cam, 14);
        DrawFrame(sb, cam, Sprites.Skeletons[sheet], frame,
            Sprites.SkeletonW + 2 * Sprites.SideRoom, Sprites.SkeletonH + Sprites.HeadRoom, Sprites.SkeletonFeetX + Sprites.SideRoom, shake);
    }
}

/// <summary>
/// A stone golem: a great heap of mossy rock grown over with grass and flowers, asleep as a mound at the
/// heart of a castle or crypt. It rises when the farmer comes close and plods after them. Up close it
/// rears back and brings both fists down, sending a shockwave out along the floor (jump it or roll
/// through it); further off it tears a boulder out of the floor and throws it. Half beaten, it roars
/// and gets quicker. A sword hardly moves it and it never flinches, but it's slow to recover from a slam.
/// </summary>
public sealed partial class Golem : Monster, IBoss
{
    enum State { Asleep, Rising, Walk, Windup, Slam, Recover, Lift, Hurl, Roar, Fury, FurySlam }
    State _state = State.Asleep;
    float _timer, _steps, _slamCool = 0.5f, _throwCool = 2.5f, _drip = 1, _furyCool = 3;
    int _furySlams;
    bool _moving;

    /// <summary>Its name, shown over its health bar.</summary>
    public string Title { get; }
    public string Epithet => Monsters.Epithet(Kind);
    /// <summary>
    /// The iron golem: it moves like the stone one, but it hurls lumps of molten slag, drips burning iron as it
    /// walks, and once half beaten, every so often it stands blazing red-hot and then slams three times and
    /// brings down a rain of molten iron round the farmer.
    /// </summary>
    public bool Iron => Kind == MonsterKind.IronGolem;
    /// <summary>Standing still and blazing red-hot, about to unleash its forge fury.</summary>
    public bool Furious => _state == State.Fury && !Dead;
    /// <summary>Half beaten: quicker on its feet and with its fists.</summary>
    public bool Enraged { get; private set; }
    /// <summary>Up and about (not still a sleeping mound, or a heap of rubble).</summary>
    public bool Awake => _state != State.Asleep && !Dead;
    /// <summary>On its feet: risen, and not yet beaten.</summary>
    public bool Up => _state is not (State.Asleep or State.Rising) && !Dead;
    /// <summary>Just roared: the scene shakes the room.</summary>
    public bool Roared => _state == State.Roar && _timer > RoarTime - 0.05f;

    public const float ShockRadius = 58, RiseTime = 1.6f, RoarTime = 1.4f;

    public Golem(Vector2 pos, int hp, int seed, string title, bool iron = false) : base(iron ? MonsterKind.IronGolem : MonsterKind.Golem, pos, hp, seed) => Title = title;

    /// <summary>For a look at it (and the bot): an iron golem straight into its forge fury, glowing red-hot.</summary>
    public void FuryNow()
    {
        WakeNow();
        Enraged = true;
        Go(State.Fury, FuryTime);
        Warn = true;
    }

    public const float FuryTime = 1.4f;

    /// <summary>For a look at it: straight up and about.</summary>
    public void WakeNow()
    {
        WakeRange = 0;
        _state = State.Walk;
    }

    /// <summary>For a look at it: caught with both fists up.</summary>
    public void RearUp()
    {
        WakeNow();
        Go(State.Windup, 99);
    }

    public override float Height => 40;
    public override float Radius => 14;
    public override bool Melee => false;
    protected override float Weight => 14;
    protected override float FadeOutRate => 0.3f; // the rubble lies there a good while
    public override Vector2 Eyes => Pos + new Vector2(FaceLeft ? -11 : 11, -32);
    // The iron golem blazes the orange of its furnace, softly enough to still be seen.
    protected override Color WarnTint => Iron ? Color.White : base.WarnTint;
    public override Color WarnGlow => Iron ? new(255, 110, 30) : base.WarnGlow;
    protected override float WarnShine => Iron ? 0.5f : base.WarnShine;
    public override Color EyeColor => Iron ? (Enraged ? new(255, 150, 60) : new(255, 60, 40)) : Enraged ? new(255, 150, 70) : new(200, 255, 130);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        _slamCool -= dt;
        _throwCool -= dt;
        _furyCool -= dt;
        _drip -= dt;
        _moving = false;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Asleep:
                Go(State.Rising, RiseTime);
                Say = Iron ? "forgeroar" : "golemwake";
                break;

            case State.Fury:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    Warn = false;
                    _furySlams = 3;
                    Go(State.FurySlam, 0);
                }
                break;

            case State.FurySlam:
                if (_timer > 0) break;
                // Three slams, each its own ring, then molten iron comes raining down round the farmer.
                Throw = new Launch(Missile.Quake, Pos + new Vector2(FaceLeft ? -12 : 12, 0), Pos, Monsters.Damage(Kind));
                Say = "slam";
                if (--_furySlams > 0)
                {
                    Go(State.FurySlam, 0.5f);
                    break;
                }
                for (int i = 0; i < 7; i++)
                {
                    float a = i / 7f * MathHelper.TwoPi + (float)Rng.NextDouble();
                    var at = i == 0 ? farmer : farmer + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.7f) * (24 + Rng.Next(40));
                    Volley.Add(new Launch(Missile.Slag, Pos, at, Monsters.SlagDamage));
                }
                _furyCool = 10 + (float)Rng.NextDouble() * 3;
                Go(State.Recover, 1.3f);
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
                    Go(State.Roar, RoarTime);
                    Say = Iron ? "forgeroar" : "golemroar";
                    _furyCool = 3;
                    break;
                }
                if (Iron && Enraged && _furyCool <= 0 && dist < 200)
                {
                    Go(State.Fury, FuryTime);
                    Warn = true;
                    Say = "forgeroar";
                    break;
                }
                if (dist < 38 && _slamCool <= 0)
                {
                    Go(State.Windup, Enraged ? 0.65f : 0.9f);
                    Say = "rumble";
                    break;
                }
                if (dist is > 70 and < 190 && _throwCool <= 0 && Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: true))
                {
                    Go(State.Lift, Enraged ? 0.7f : 0.9f);
                    Say = "rockbreak";
                    break;
                }
                if (dist > 22)
                {
                    var step = Toward(Pos, farmer) * (Enraged ? 24 : 17) * dt;
                    _steps += step.Length();
                    Walk(w, step, avoid);
                    FaceLeft = farmer.X < Pos.X;
                    _moving = true;
                    if (Iron && _drip <= 0)
                    {
                        // Molten iron drips from its seams as it stomps along, and burns where it falls.
                        _drip = Enraged ? 0.9f : 1.6f;
                        var at = Pos + new Vector2(FaceLeft ? 8 : -8, 2);
                        Volley.Add(new Launch(Missile.Drip, at, at + new Vector2(FaceLeft ? 6 : -6, 3), Monsters.FireDamage));
                    }
                }
                break;

            case State.Windup:
                if (_timer <= 0)
                {
                    // Both fists come down; the floor heaves out in a ring from where they land.
                    Throw = new Launch(Missile.Quake, Pos + new Vector2(FaceLeft ? -12 : 12, 0), Pos, Monsters.Damage(Kind));
                    Say = "slam";
                    Go(State.Slam, 0.3f);
                    _slamCool = Enraged ? 1.4f : 2.2f;
                }
                break;

            case State.Slam:
                if (_timer <= 0) Go(State.Recover, Enraged ? 0.7f : 1.1f);
                break;

            case State.Lift:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    Throw = Iron
                        ? new Launch(Missile.Slag, Pos + new Vector2(FaceLeft ? -6 : 6, 0), farmer, Monsters.SlagDamage)
                        : new Launch(Missile.Boulder, Pos + new Vector2(FaceLeft ? -6 : 6, 0), farmer, Monsters.BoulderDamage);
                    Say = "throw";
                    Go(State.Hurl, 0.35f);
                    _throwCool = (Enraged ? 3 : 4.5f) + (float)Rng.NextDouble() * 1.5f;
                }
                break;

            case State.Hurl:
                if (_timer <= 0) Go(State.Recover, 0.5f);
                break;

            case State.Recover:
            case State.Roar:
                if (_timer <= 0) Go(State.Walk, 0);
                break;
        }
    }

    void Go(State s, float time)
    {
        _state = s;
        _timer = time;
    }

    /// <summary>It never lands a blow itself: its slams and boulders do the hurting.</summary>
    public override int Strike(Vector2 farmer) => 0;

    protected override void Hurt(Vector2 from)
    {
        Say = Dead ? "golemdie" : Iron ? "clang" : "stonehit";
        if (!Dead) return;
        _timer = 0;
        Warn = false;
    }

    protected override void Dying(float dt) => _timer += dt;

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame;
        if (Dead) frame = Sprites.GolemCrumble + Math.Min(2, (int)(_timer / 0.35f));
        else if (Showing && _state == State.Walk) frame = _fistUp ? Sprites.GolemWindup : Sprites.GolemSlam;
        else frame = _state switch
        {
            State.Asleep => Sprites.GolemSleep,
            State.Rising => _timer > RiseTime * 0.66f ? Sprites.GolemSleep : _timer > RiseTime * 0.33f ? Sprites.GolemRise : Sprites.GolemRise + 1,
            State.Windup or State.Roar or State.Fury => Sprites.GolemWindup,
            State.FurySlam => _timer > 0.25f ? Sprites.GolemSlam : Sprites.GolemWindup,
            State.Slam => Sprites.GolemSlam,
            State.Recover => _timer > 0.4f ? Sprites.GolemSlam : (int)(Anim * 4) % 4,
            State.Lift => Sprites.GolemLift,
            State.Hurl => Sprites.GolemHurl,
            _ => _moving ? Sprites.GolemWalk + (int)(_steps / 6) % 4 : (int)(Anim * 3) % 4,
        };
        float shake = !Dead && _state is State.Windup or State.Roar or State.Rising or State.Fury ? MathF.Sin(Anim * 55) * (_state == State.Fury ? 1.2f : 0.7f) : 0;
        if (!Showing || _state != State.Walk) Pose(_state == State.FurySlam ? (int)_state * 10 + _furySlams : (int)_state, _state switch { State.Windup or State.Roar or State.Lift or State.Rising or State.Fury => 1.4f, State.Slam or State.Hurl or State.FurySlam => -2.6f, _ => 0 });
        DrawShadow(sb, cam, 34);
        DrawFrame(sb, cam, Iron ? Sprites.IronGolem : Sprites.Golem, frame, Sprites.GolemW, Sprites.GolemH, Sprites.GolemFeetX, shake);
    }
}

/// <summary>A boss: a name and a long health bar across the top of the screen while it's up.</summary>
public interface IBoss
{
    string Title { get; }
    /// <summary>What it is, after its name on the bar: "the Stone Golem".</summary>
    string Epithet { get; }
    bool Awake { get; }
    bool Enraged { get; }
}

/// <summary>
/// The hollow king, slumped on the throne of an old castle until the farmer comes up the hall. A giant in
/// dark plate with a sword as long as a man: he walks the farmer down and swings it in great arcs, and
/// every so often he stands stock still, blazing red, gathering himself, then charges straight at them.
/// Half beaten, he roars and comes on quicker.
/// </summary>
public sealed partial class King : Monster, IBoss
{
    enum State { Throne, Rising, Walk, Windup, Swing, Recover, Brace, Dash, Stagger, Roar }
    State _state = State.Throne;
    float _timer, _steps, _swingCool = 1f, _charge = ChargeEvery;
    bool _moving, _landed;
    Vector2 _dashDir;

    public string Title { get; }
    public string Epithet => "the Hollow King";
    public bool Enraged { get; private set; }
    public bool Awake => _state != State.Throne && !Dead;
    /// <summary>Standing still and blazing red: about to charge.</summary>
    public bool Bracing => _state == State.Brace && !Dead;
    public bool Dashing => _state == State.Dash && !Dead;
    public bool Roared => _state == State.Roar && _timer > RoarTime - 0.05f;
    /// <summary>Ran into a wall mid-charge this update.</summary>
    public bool Crashed { get; private set; }
    public Vector2 DashDir => _dashDir;

    /// <summary>Every 20 seconds he braces for 3, then charges.</summary>
    public const float ChargeEvery = 20, BraceTime = 3, DashSpeed = 280, DashTime = 0.75f, RiseTime = 1.3f, RoarTime = 1.2f, Reach = 30;

    public King(Vector2 pos, int hp, int seed, string title) : base(MonsterKind.King, pos, hp, seed) => Title = title;

    /// <summary>For a look at him (and the bot): straight up and about.</summary>
    public void WakeNow()
    {
        WakeRange = 0;
        _state = State.Walk;
    }

    /// <summary>Straight into bracing for a charge.</summary>
    public void BraceNow()
    {
        WakeNow();
        Go(State.Brace, BraceTime);
        Warn = true;
    }

    /// <summary>For a look at him: caught with the sword raised.</summary>
    public void RaiseSword()
    {
        WakeNow();
        Go(State.Windup, 99);
    }

    public override float Height => 46;
    public override float Radius => 12;
    public override bool Melee => false;
    protected override float Weight => 10;
    protected override float FadeOutRate => 0.25f;
    public override Vector2 Eyes => Pos + new Vector2(FaceLeft ? -3 : 3, -40);
    public override Color EyeColor => Enraged ? new(255, 60, 40) : new(255, 110, 70);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        _swingCool -= dt;
        Crashed = false;
        _moving = false;
        if (_state is State.Walk or State.Windup or State.Swing or State.Recover) _charge -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Throne:
                Go(State.Rising, RiseTime);
                Say = "kingwake";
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
                    Go(State.Roar, RoarTime);
                    Say = "kingwake";
                    break;
                }
                if (_charge <= 0 && dist < 260 && Physics.ClearShot(w, Pos.X, Pos.Y, farmer.X, farmer.Y, lobbed: false))
                {
                    Go(State.Brace, BraceTime);
                    Warn = true;
                    Say = "kingbrace";
                    break;
                }
                if (dist < Reach + 4 && _swingCool <= 0)
                {
                    Go(State.Windup, Enraged ? 0.5f : 0.75f);
                    Say = "swordraise";
                    break;
                }
                if (dist > 20)
                {
                    var step = Toward(Pos, farmer) * (Enraged ? 30 : 22) * dt;
                    _steps += step.Length();
                    Walk(w, step, avoid);
                    FaceLeft = farmer.X < Pos.X;
                    _moving = true;
                }
                break;

            case State.Windup:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    Go(State.Swing, 0.28f);
                    _landed = false;
                    Say = "bigswing";
                    _swingCool = Enraged ? 1.2f : 1.8f;
                }
                break;

            case State.Swing:
                if (_timer <= 0) Go(State.Recover, Enraged ? 0.45f : 0.7f);
                break;

            case State.Brace:
                // Eyes on the farmer the whole time, so the charge comes wherever they've gone.
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    Warn = false;
                    _dashDir = Toward(Pos, farmer);
                    if (_dashDir == Vector2.Zero) _dashDir = new(FaceLeft ? -1 : 1, 0);
                    Go(State.Dash, DashTime);
                    _landed = false;
                    Say = "kingdash";
                }
                break;

            case State.Dash:
            {
                var step = _dashDir * DashSpeed * dt;
                var before = Pos;
                (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
                _steps += step.Length();
                FaceLeft = _dashDir.X < 0;
                if (Vector2.DistanceSquared(before, Pos) < step.LengthSquared() * 0.25f)
                {
                    // Into the wall: he staggers back, dazed, and that's the time to hit him.
                    Crashed = true;
                    Say = "kingcrash";
                    Go(State.Stagger, 2f);
                }
                else if (_timer <= 0) Go(State.Stagger, 1.1f);
                if (_state == State.Stagger) _charge = ChargeEvery;
                break;
            }

            case State.Stagger:
            case State.Recover:
            case State.Roar:
                if (_timer <= 0) Go(State.Walk, 0);
                break;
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
        if (_state == State.Dash) return Vector2.Distance(Pos, farmer) < 18 ? Monsters.DashDamage : 0;
        if (_state != State.Swing) return 0;
        var blade = Pos + new Vector2(FaceLeft ? -22 : 22, -4);
        return Vector2.Distance(blade, farmer) < 22 ? Monsters.Damage(Kind) : 0;
    }

    public override void Landed(Vector2 farmer) => _landed = true;

    protected override void Hurt(Vector2 from)
    {
        Say = Dead ? "kingdie" : "kinghit";
        if (!Dead) return;
        _timer = 0;
        Warn = false;
    }

    protected override void Dying(float dt) => _timer += dt;

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame;
        if (Dead) frame = Sprites.KingFall + (_timer < 0.45f ? 0 : _timer < 0.85f ? 1 : 2);
        else if (Showing && _state == State.Walk) frame = _showFrame;
        else frame = _state switch
        {
            State.Throne => Sprites.KingThrone,
            State.Rising => _timer > RiseTime * 0.5f ? Sprites.KingThrone : Sprites.KingStagger,
            State.Windup or State.Roar => Sprites.KingWindup,
            State.Swing => Sprites.KingSwing,
            State.Recover => _timer > 0.25f ? Sprites.KingSwing : 0,
            State.Brace or State.Dash => Sprites.KingCharge,
            State.Stagger => Sprites.KingStagger,
            _ => _moving ? Sprites.KingWalk + (int)(_steps / 7) % 4 : (int)(Anim * 2) % 2,
        };
        float shake = !Dead && _state is State.Brace or State.Roar or State.Rising ? MathF.Sin(Anim * 60) * 0.8f : 0;
        if (!Showing || _state != State.Walk) Pose((int)_state, _state switch { State.Windup or State.Roar or State.Brace => 1.4f, State.Swing or State.Dash => -2.2f, State.Stagger => -1.5f, _ => 0 });
        DrawShadow(sb, cam, 36);
        DrawFrame(sb, cam, Sprites.King, frame, Sprites.KingW, Sprites.KingH, Sprites.KingFeetX, shake);
        if (_gleam <= 0) return;
        // The light runs up the blade and stands on its point like a star.
        var tip = Pos - cam + new Vector2((FaceLeft ? -1 : 1) * (Sprites.KingBlade.X - Sprites.KingFeetX), Sprites.KingBlade.Y - Sprites.KingH);
        float run = Math.Clamp((ShowAt - 0.95f) / 0.3f, 0, 1);
        var star = tip + new Vector2(0, (1 - run) * 24);
        var light = new Color(255, 244, 210, 0) * _gleam;
        int arm = (int)MathF.Round(2 + 7 * _gleam * run);
        for (int d = -arm; d <= arm; d++)
        {
            float k = 1 - Math.Abs(d) / (arm + 1f);
            sb.Fill(new Rectangle((int)star.X + d, (int)star.Y, 1, 1), light * k);
            sb.Fill(new Rectangle((int)star.X, (int)star.Y + d, 1, 1), light * k);
        }
        sb.Fill(new Rectangle((int)star.X - 1, (int)star.Y - 1, 3, 3), light);
    }
}
