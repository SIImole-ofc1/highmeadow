using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// A night bat: it flutters round the farmer's head in a wobbling loop, then folds its wings and swoops
/// straight in, and flaps off again. Small and frail, but quick and hard to pin down.
/// </summary>
public sealed class Bat : Monster
{
    enum State { Flutter, Swoop, Away }
    State _state;
    float _timer, _orbit;
    Vector2 _dir;

    public Bat(Vector2 pos, int hp, int seed) : base(MonsterKind.Bat, pos, hp, seed)
    {
        _orbit = (float)Rng.NextDouble() * MathHelper.TwoPi;
        _timer = 1.5f + (float)Rng.NextDouble() * 1.5f;
    }

    public override float Height => 26;
    public override float Radius => 5;
    public override Vector2 Eyes => Pos - new Vector2(0, 17);
    public override Color EyeColor => new(255, 80, 64);
    float Lift => 12 + MathF.Sin(Anim * 5) * 2;

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Flutter:
            {
                // A wobbling loop round the farmer, never quite still.
                _orbit += dt * 1.6f;
                float r = dist > 160 ? 30 : 46 + MathF.Sin(Anim * 2.3f) * 12;
                var spot = farmer + new Vector2(MathF.Cos(_orbit), MathF.Sin(_orbit) * 0.6f) * r;
                var step = Toward(Pos, spot) * (dist > 160 ? 70 : 85) * dt + new Vector2(0, MathF.Sin(Anim * 9) * 20 * dt);
                Walk(w, step, avoid);
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0 && dist < 90)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Swoop, 0.45f);
                    Say = "bat";
                }
                break;
            }
            case State.Swoop:
                if (!Walk(w, _dir * 160 * dt, avoid) || _timer <= 0) Go(State.Away, 0.6f);
                break;
            case State.Away:
                Walk(w, (_dir + new Vector2(0, -0.4f)) * 90 * dt, avoid);
                if (_timer <= 0) Go(State.Flutter, 1.4f + (float)Rng.NextDouble() * 1.8f);
                break;
        }
    }

    void Go(State s, float t) { _state = s; _timer = t; }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Swoop && Vector2.Distance(Pos, farmer) < 11 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Away, 0.7f);

    protected override void Hurt(Vector2 from)
    {
        _dir = Toward(from, Pos);
        Go(State.Away, 0.5f);
        if (!Dead) Say = "bathurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.BatHurt : _state == State.Swoop ? Sprites.BatSwoop : (int)(Anim * 12) % 3;
        Pose((int)_state, _state == State.Swoop ? 1.6f : 0);
        DrawShadow(sb, cam, 8);
        DrawFrame(sb, cam, Sprites.Bat, frame, Sprites.BatW, Sprites.BatH, Sprites.BatFeetX, Lift);
    }
}

/// <summary>
/// A grey wolf, running in a pack of two or three: they lope round the farmer at a distance, one drops
/// into a crouch with a growl, then springs in with a bite and wheels away. A hard hit sends it off.
/// </summary>
public sealed class Wolf : Monster
{
    enum State { Prowl, Circle, Crouch, Lunge, Wheel }
    State _state;
    float _timer, _steps;
    int _spin;
    Vector2 _dir, _wander;

    public Wolf(Vector2 pos, int hp, int seed) : base(MonsterKind.Wolf, pos, hp, seed)
    {
        _spin = Rng.Next(2) == 0 ? -1 : 1;
        _timer = 1;
    }

    public override float Height => 13;
    public override float Radius => 8;
    protected override float Weight => 1.3f;
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? 8 : -8, 10);
    public override Color EyeColor => new(255, 210, 58);

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        if (HurtTimer > 0.2f) return;
        switch (_state)
        {
            case State.Prowl:
                if (_timer <= 0)
                {
                    _timer = 0.8f + (float)Rng.NextDouble() * 1.5f;
                    float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
                    _wander = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 40;
                }
                Step(w, _wander * dt, avoid);
                if (dist < 180) Go(State.Circle, 1.6f + (float)Rng.NextDouble() * 1.6f);
                break;
            case State.Circle:
            {
                var away = Pos - farmer;
                float angle = MathF.Atan2(away.Y, away.X) + 0.45f * _spin;
                if (Flank != Vector2.Zero) angle = MathF.Atan2(Flank.Y, Flank.X);
                var spot = farmer + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.7f) * 58;
                if (!Step(w, Toward(Pos, spot) * 78 * dt, avoid)) _spin = -_spin;
                FaceLeft = farmer.X < Pos.X;
                if (dist > 240) Go(State.Prowl, 1);
                else if (_timer <= 0 && dist < 90)
                {
                    Go(State.Crouch, 0.45f);
                    Say = "growl";
                }
                break;
            }
            case State.Crouch:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Lunge, 0.32f);
                }
                break;
            case State.Lunge:
                if (!Step(w, _dir * 210 * dt, avoid) || _timer <= 0) Go(State.Wheel, 0.7f);
                break;
            case State.Wheel:
                if (!Step(w, (Toward(farmer, Pos) + new Vector2(-_dir.Y, _dir.X) * _spin) * 80 * dt, avoid)) _spin = -_spin;
                FaceLeft = Pos.X > farmer.X ? false : true;
                if (_timer <= 0) Go(State.Circle, 1.4f + (float)Rng.NextDouble() * 1.6f);
                break;
        }
    }

    void Go(State s, float t) { _state = s; _timer = t; }

    bool Step(World w, Vector2 step, Func<Vector2, bool> avoid)
    {
        _steps += step.Length();
        if (MathF.Abs(step.X) > 0.01f && _state != State.Wheel) FaceLeft = step.X < 0;
        return Walk(w, step, avoid);
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Lunge && Vector2.Distance(Pos, farmer) < 13 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Wheel, 0.8f);

    protected override void Hurt(Vector2 from)
    {
        Go(State.Wheel, 0.6f);
        if (!Dead) Say = "wolfhurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.WolfHurt
            : _state == State.Crouch ? Sprites.WolfCrouch
            : _state == State.Lunge ? Sprites.WolfLunge
            : _state == State.Prowl && _wander == Vector2.Zero ? 0
            : (int)(_steps / 5) % 4;
        float shake = _state == State.Crouch ? MathF.Sin(Anim * 50) * 0.5f : 0;
        Pose((int)_state, _state switch { State.Crouch => -1.6f, State.Lunge => 2f, _ => 0 });
        DrawShadow(sb, cam, 18);
        DrawFrame(sb, cam, Sprites.Wolf, frame, Sprites.WolfW, Sprites.WolfH, Sprites.WolfFeetX, shake);
    }
}

/// <summary>
/// A crypt ghost: see-through, drifting slowly toward the farmer through walls and all, bobbing as it
/// floats. Close by, it opens its mouth in a wail and rushes. Now and then it thins almost to nothing.
/// </summary>
public sealed class Ghost : Monster
{
    enum State { Drift, Wail, Rush, Back }
    State _state;
    float _timer;
    Vector2 _dir;

    public Ghost(Vector2 pos, int hp, int seed) : base(MonsterKind.Ghost, pos, hp, seed) => _timer = 1;

    public override float Height => 18;
    public override float Radius => 6;
    public override Vector2 Eyes => Pos - new Vector2(0, 17);
    public override Color EyeColor => new(160, 200, 255);
    protected override float Opacity => 0.88f * (0.65f + 0.35f * (0.5f + 0.5f * MathF.Sin(Anim * 0.9f)));
    float Lift => 5 + MathF.Sin(Anim * 2.2f) * 2.5f;

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        // A ghost passes through walls: it just floats where it means to go.
        void Float(Vector2 step)
        {
            if (avoid(Pos + step)) return;
            var next = Pos + step;
            if (w.InBounds((int)MathF.Floor(next.X / 16), (int)MathF.Floor(next.Y / 16))) Pos = next;
            if (MathF.Abs(step.X) > 0.01f) FaceLeft = step.X < 0;
        }
        switch (_state)
        {
            case State.Drift:
                Float((Toward(Pos, farmer) * 30 + new Vector2(MathF.Sin(Anim * 1.3f) * 18, 0)) * dt);
                if (_timer <= 0 && dist < 55)
                {
                    Go(State.Wail, 0.6f);
                    Say = "ghost";
                }
                break;
            case State.Wail:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Rush, 0.45f);
                }
                break;
            case State.Rush:
                Float(_dir * 125 * dt);
                if (_timer <= 0) Go(State.Back, 0.9f);
                break;
            case State.Back:
                Float(Toward(farmer, Pos) * 40 * dt);
                if (_timer <= 0) Go(State.Drift, 1.2f + (float)Rng.NextDouble() * 1.5f);
                break;
        }
    }

    void Go(State s, float t) { _state = s; _timer = t; }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Rush && Vector2.Distance(Pos, farmer) < 11 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Back, 1f);

    protected override void Hurt(Vector2 from)
    {
        Go(State.Back, 0.7f);
        if (!Dead) Say = "ghosthurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.GhostHurt
            : _state == State.Wail ? Sprites.GhostWail
            : _state == State.Rush ? Sprites.GhostRush
            : (int)(Anim * 3) % 2;
        Pose((int)_state, _state switch { State.Wail => 1.5f, State.Rush => -1.5f, _ => 0 });
        // A cold pale glow round it, and a faint shadow far below.
        var at = Pos - cam - new Vector2(0, 10 + Lift);
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 14, (int)at.Y - 14, 28, 28), new Color(150, 190, 255, 0) * (0.25f * Fade));
        DrawShadow(sb, cam, 9);
        DrawFrame(sb, cam, Sprites.Ghost, frame, Sprites.GhostW, Sprites.GhostH, Sprites.GhostFeetX, Lift);
    }
}

/// <summary>
/// A dark mage: keeps its distance, raises its staff and looses bolts of violet fire, and when the
/// farmer gets close it blinks away in a swirl of sparks and reappears somewhere else.
/// </summary>
public sealed class Mage : Monster
{
    enum State { Walk, Cast, BlinkOut, BlinkIn }
    State _state;
    float _timer, _steps, _cool, _blink = 1;
    int _spin;

    public Mage(Vector2 pos, int hp, int seed) : base(MonsterKind.Mage, pos, hp, seed)
    {
        _spin = Rng.Next(2) == 0 ? -1 : 1;
        _cool = 1.5f + (float)Rng.NextDouble();
    }

    public override float Height => 26;
    public override float Radius => 6;
    public override bool Melee => false;
    public override Vector2 Eyes => Pos - new Vector2(0, 18);
    public override Color EyeColor => new(200, 240, 255);
    protected override float Opacity => _blink;

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        _cool -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Walk:
            {
                _blink = Math.Min(1, _blink + dt * 4);
                // Hold a distance: back off if the farmer comes in, close in if they're far, sidle round.
                var away = Toward(farmer, Pos);
                var side = new Vector2(-away.Y, away.X) * _spin;
                var want = dist < 90 ? away : dist > 140 ? -away : Vector2.Zero;
                var step = (want * 0.8f + side * 0.5f) * 38 * dt;
                _steps += step.Length();
                if (!Walk(w, step, avoid)) _spin = -_spin;
                FaceLeft = farmer.X < Pos.X;
                if (dist < 45) { Go(State.BlinkOut, 0.3f); Say = "blink"; }
                else if (_cool <= 0 && dist < 210) { Go(State.Cast, 0.75f); Say = "magecast"; }
                break;
            }
            case State.Cast:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    Throw = new Launch(Missile.Bolt, Pos, farmer, Monsters.BoltDamage);
                    _cool = 2 + (float)Rng.NextDouble() * 1.5f;
                    Go(State.Walk, 0);
                }
                break;
            case State.BlinkOut:
                _blink = Math.Max(0, _timer / 0.3f);
                if (_timer <= 0)
                {
                    // Somewhere else, a good way off, clear of walls, water and light.
                    for (int i = 0; i < 16; i++)
                    {
                        float a = (float)Rng.NextDouble() * MathHelper.TwoPi;
                        var p = farmer + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.7f) * (100 + Rng.Next(40));
                        int tx = (int)MathF.Floor(p.X / 16), ty = (int)MathF.Floor(p.Y / 16);
                        if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff || avoid(p)) continue;
                        Pos = p;
                        break;
                    }
                    Go(State.BlinkIn, 0.3f);
                    Say = "blink";
                }
                break;
            case State.BlinkIn:
                _blink = 1 - Math.Max(0, _timer / 0.3f);
                if (_timer <= 0) { _cool = Math.Min(_cool, 0.6f); Go(State.Walk, 0); }
                break;
        }
    }

    void Go(State s, float t) { _state = s; _timer = t; }

    public override int Strike(Vector2 farmer) => 0;

    protected override void Hurt(Vector2 from)
    {
        // Struck, it slips away rather than stand and trade blows.
        if (!Dead && _state is State.Walk or State.Cast && Rng.NextDouble() < 0.5) { Go(State.BlinkOut, 0.3f); Say = "blink"; }
        else if (!Dead) Say = "magehurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        bool cast = _state == State.Cast;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.MageHurt : cast ? Sprites.MageCast : (int)(_steps / 6) % 3;
        Pose((int)_state, cast ? 1.3f : 0);
        DrawShadow(sb, cam, 12);
        DrawFrame(sb, cam, Sprites.Mage, frame, Sprites.MageW, Sprites.MageH, Sprites.MageFeetX);
        var feet = Pos - cam;
        if (cast)
        {
            // The orb swells with violet light as the spell gathers.
            float k = 1 - Math.Max(0, _timer / 0.75f);
            var orb = feet + new Vector2(FaceLeft ? -7 : 7, -(Sprites.MageH - 5));
            int r = (int)(5 + 9 * k);
            sb.Draw(Gfx.Glow, new Rectangle((int)orb.X - r, (int)orb.Y - r, r * 2, r * 2), new Color(200, 140, 255, 0) * (0.5f + 0.5f * k));
        }
        if (_state is State.BlinkOut or State.BlinkIn)
        {
            // A swirl of sparks where it vanishes or appears.
            float k = 1 - _blink;
            for (int i = 0; i < 8; i++)
            {
                float a = Anim * 9 + i * MathHelper.TwoPi / 8;
                var p = feet + new Vector2(MathF.Cos(a) * (6 + 6 * k), -12 + MathF.Sin(a) * (10 + 4 * k));
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, new Color(220, 170, 255) * (0.4f + 0.6f * k));
            }
        }
    }
}
