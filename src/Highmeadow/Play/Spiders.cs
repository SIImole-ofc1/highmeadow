using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// A small spider, one of six colours: quicker than anything else down in the ruins. It skitters at the
/// farmer in zigzags with little stops, darts in to bite, then scuttles back and comes again. Frail.
/// </summary>
public sealed class Spider : Monster
{
    enum State { Skitter, Pause, Bite, Back }
    State _state;
    float _timer, _zigT, _steps;
    int _zig = 1;
    Vector2 _dir;

    public Spider(Vector2 pos, int hp, int seed) : base(MonsterKind.Spider, pos, hp, seed) => Go(State.Pause, 0.3f);

    /// <summary>Which of the six colours: from its seed, so a friend's copy looks the same.</summary>
    public int Colour => (int)((uint)Seed % Monsters.SpiderColours);

    public override float Height => 10;
    public override float Radius => 6;
    protected override float Weight => 0.7f;
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? -4 : 4, 6);
    public override Color EyeColor => Colour switch { 3 => new(90, 200, 255), 5 => new(122, 255, 154), 1 or 4 => new(255, 208, 64), _ => new(255, 74, 74) };

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        if (HurtTimer > 0.2f) return;
        switch (_state)
        {
            case State.Skitter:
            {
                _zigT -= dt;
                if (_zigT <= 0) { _zig = -_zig; _zigT = 0.18f + (float)Rng.NextDouble() * 0.2f; }
                var to = Toward(Pos, Approach(farmer, farmer + Flank * 18));
                var side = new Vector2(-to.Y, to.X) * _zig * 0.75f;
                Step(w, Vector2.Normalize(to + side) * 92 * dt, avoid);
                if (dist < 20)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Bite, 0.22f);
                    Say = "spiderhiss";
                }
                else if (_timer <= 0) Go(State.Pause, 0.08f + (float)Rng.NextDouble() * 0.2f);
                break;
            }
            case State.Pause:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0) Go(State.Skitter, 0.3f + (float)Rng.NextDouble() * 0.4f);
                break;
            case State.Bite:
                if (!Step(w, _dir * 170 * dt, avoid) || _timer <= 0) Go(State.Back, 0.4f);
                break;
            case State.Back:
                Step(w, (-_dir + new Vector2(-_dir.Y, _dir.X) * _zig) * 80 * dt, avoid);
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0) Go(State.Skitter, 0.4f);
                break;
        }
    }

    void Go(State s, float t) { _state = s; _timer = t; }

    bool Step(World w, Vector2 step, Func<Vector2, bool> avoid)
    {
        _steps += step.Length();
        return Walk(w, step, avoid);
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Bite && Vector2.Distance(Pos, farmer) < 11 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Back, 0.5f);

    protected override void Hurt(Vector2 from)
    {
        _dir = Toward(Pos, from);
        Go(State.Back, 0.35f);
        if (!Dead) Say = "spiderhurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.SpiderHurt
            : _state == State.Bite ? Sprites.SpiderBite
            : _state == State.Pause ? 0
            : (int)(_steps / 3) % 4;
        Pose((int)_state, _state == State.Bite ? 1.4f : 0);
        DrawShadow(sb, cam, 14);
        DrawFrame(sb, cam, Sprites.Spiders[Colour], frame, Sprites.SpiderW, Sprites.SpiderH, Sprites.SpiderFeetX);
    }
}

/// <summary>
/// A weaver: a big hairy spider that keeps its distance, edging round the farmer. Every few seconds it
/// rears up and glows red for a second and a half, then spits a web straight at where the farmer stands.
/// A web holds them fast for two seconds. Come too close and it bites, hard.
/// </summary>
public sealed class Weaver : Monster
{
    enum State { Stalk, Charge, Spit, Bite, Recover }
    State _state;
    float _timer, _steps;
    int _spin = 1;
    Vector2 _dir;

    public Weaver(Vector2 pos, int hp, int seed) : base(MonsterKind.Weaver, pos, hp, seed)
    {
        _spin = Rng.Next(2) == 0 ? -1 : 1;
        Go(State.Stalk, 1.5f + (float)Rng.NextDouble() * 1.5f);
    }

    public override float Height => 18;
    public override float Radius => 11;
    protected override float Weight => 1.6f;
    public override bool Melee => false;
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? -8 : 8, 11);
    public override Color EyeColor => new(255, 58, 58);

    /// <summary>Glowing red, about to spit.</summary>
    public bool Charging => _state == State.Charge;

    /// <summary>For a screenshot: rearing up and glowing, this far into it (0 to 1).</summary>
    public void DevCharge(float k)
    {
        Go(State.Charge, Monsters.WebWarn * (1 - k));
        Warn = true;
    }

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        switch (_state)
        {
            case State.Stalk:
            {
                FaceLeft = farmer.X < Pos.X;
                // Keeps to a spitting distance, edging round the farmer.
                var away = Toward(farmer, Pos);
                var round = new Vector2(-away.Y, away.X) * _spin;
                var want = dist > 105 ? -away : dist < 65 ? away * 0.8f + round * 0.4f : round * 0.6f;
                if (!Walk(w, want * 42 * dt, avoid)) _spin = -_spin;
                _steps += 42 * dt;
                FaceLeft = farmer.X < Pos.X;
                if (dist < 22 && HurtTimer <= 0)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Bite, 0.3f);
                    Say = "spiderhiss";
                }
                else if (_timer <= 0 && dist < 175)
                {
                    Go(State.Charge, Monsters.WebWarn);
                    Say = "webcharge";
                }
                break;
            }
            case State.Charge:
                FaceLeft = farmer.X < Pos.X;
                Warn = true;
                if (_timer <= 0)
                {
                    Warn = false;
                    Throw = new Launch(Missile.Web, Pos + new Vector2(FaceLeft ? -12 : 12, 0), farmer, Monsters.WebDamage);
                    Say = "webspit";
                    Go(State.Spit, 0.4f);
                }
                break;
            case State.Spit:
                if (_timer <= 0) Go(State.Stalk, 2.4f + (float)Rng.NextDouble() * 1.8f);
                break;
            case State.Bite:
                if (!Walk(w, _dir * 130 * dt, avoid) || _timer <= 0) Go(State.Recover, 0.6f);
                break;
            case State.Recover:
                Walk(w, -_dir * 40 * dt, avoid);
                if (_timer <= 0) Go(State.Stalk, 1.2f);
                break;
        }
    }

    void Go(State s, float t)
    {
        _state = s;
        _timer = t;
        if (s != State.Charge) Warn = false;
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Bite && Vector2.Distance(Pos, farmer) < 15 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer) => Go(State.Recover, 0.7f);

    protected override void Hurt(Vector2 from)
    {
        // A blow doesn't stop it spitting once it has begun to glow.
        if (!Dead) Say = "spiderhurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.WeaverHurt
            : _state == State.Charge ? Sprites.WeaverRear
            : _state is State.Spit or State.Bite ? Sprites.WeaverSpit
            : (int)(_steps / 4) % 4;
        if (_state == State.Charge && !Dead)
        {
            // Lit up red from within, brighter as the web comes.
            float k = 1 - _timer / Monsters.WebWarn;
            float pulse = 0.55f + 0.45f * MathF.Sin(Anim * (10 + k * 20));
            var mid = Pos - cam - new Vector2(0, 10 * Size);
            int r = (int)((22 + k * 10) * Size);
            sb.Draw(Gfx.Glow, new Rectangle((int)mid.X - r, (int)mid.Y - r, r * 2, r * 2), new Color(255, 40, 30, 0) * ((0.35f + 0.4f * k) * pulse * Fade));
        }
        Pose((int)_state, _state switch { State.Charge => 1.5f, State.Spit => -2f, State.Bite => 2f, _ => 0 });
        DrawShadow(sb, cam, 26);
        DrawFrame(sb, cam, Sprites.Weaver, frame, Sprites.WeaverW, Sprites.WeaverH, Sprites.WeaverFeetX);
    }
}
