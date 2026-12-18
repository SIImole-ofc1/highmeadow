using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// A mimic, woken: a treasure chest that hops after the farmer on its lid, thudding down with every hop.
/// Close enough, it gapes wide with its tongue out, then lunges in to bite, and after a bite (or a miss)
/// it sits panting with its tongue lolling: the moment to hit it. Tough and heavy; slow to knock back.
/// </summary>
public sealed class Mimic : Monster
{
    enum State { Wait, Hop, Gape, Lunge, Gasp }
    State _state;
    float _timer, _length;
    Vector2 _dir;

    public Mimic(Vector2 pos, int hp, int seed) : base(MonsterKind.Mimic, pos, hp, seed) => Go(State.Gasp, 0.5f);

    public override float Height => 16;
    public override float Radius => 9;
    protected override float Weight => 1.8f;
    public override Vector2 Eyes => Pos - new Vector2(FaceLeft ? -2 : 2, 13);
    public override Color EyeColor => new(255, 224, 74);

    /// <summary>Up off the ground: a hop's arc, or the low leap of the bite.</summary>
    float Lift => _state switch
    {
        State.Hop => MathF.Sin((1 - _timer / _length) * MathF.PI) * 7,
        State.Lunge => MathF.Sin((1 - _timer / _length) * MathF.PI) * 5,
        _ => 0,
    };

    protected override void Think(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _timer -= dt;
        float dist = Vector2.Distance(Pos, farmer);
        if (HurtTimer > 0.25f) return;
        switch (_state)
        {
            case State.Wait:
                FaceLeft = farmer.X < Pos.X;
                if (_timer > 0) break;
                if (dist < 36)
                {
                    Go(State.Gape, 0.5f);
                    Say = "mimicgrowl";
                }
                else
                {
                    _dir = Toward(Pos, Approach(farmer, farmer + Flank * 20));
                    Go(State.Hop, 0.34f);
                }
                break;
            case State.Hop:
                Walk(w, _dir * 80 * dt, avoid);
                if (_timer <= 0)
                {
                    Say = "mimichop";
                    Go(State.Wait, 0.12f + (float)Rng.NextDouble() * 0.18f);
                }
                break;
            case State.Gape:
                FaceLeft = farmer.X < Pos.X;
                if (_timer <= 0)
                {
                    _dir = Toward(Pos, farmer);
                    Go(State.Lunge, 0.3f);
                    Say = "mimiclunge";
                }
                break;
            case State.Lunge:
                if (!Walk(w, _dir * 190 * dt, avoid) || _timer <= 0)
                {
                    Say = "mimichop";
                    Go(State.Gasp, 0.85f);
                }
                break;
            case State.Gasp:
                if (_timer <= 0) Go(State.Wait, 0.1f);
                break;
        }
    }

    void Go(State s, float t)
    {
        _state = s;
        _timer = _length = t;
    }

    public override int Strike(Vector2 farmer) =>
        Active && _state == State.Lunge && Vector2.Distance(Pos, farmer) < 15 ? Monsters.Damage(Kind) : 0;

    public override void Landed(Vector2 farmer)
    {
        Say = "chomp";
        Go(State.Gasp, 1f);
    }

    protected override void Hurt(Vector2 from)
    {
        if (_state is State.Hop or State.Wait) Go(State.Wait, 0.35f);
        if (!Dead) Say = "mimichurt";
    }

    public override void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Fade <= 0) return;
        int frame = HurtTimer > 0.15f || Dead ? Sprites.MimicHurt
            : _state switch
            {
                State.Gape => Sprites.MimicGape,
                State.Lunge => _timer > _length * 0.5f ? Sprites.MimicGape : Sprites.MimicBite,
                State.Gasp => Sprites.MimicLoll,
                State.Hop => Sprites.MimicHop,
                _ => Sprites.MimicShut,
            };
        float shake = _state == State.Gape ? MathF.Sin(Anim * 60) * 0.6f : 0;
        Pose((int)_state, _state switch { State.Hop => 1.8f, State.Gape => -1.5f, State.Lunge => 2.2f, State.Gasp => -2.4f, _ => 0 });
        DrawShadow(sb, cam, 18);
        DrawFrame(sb, cam, Sprites.Mimic, frame, Sprites.MimicW, Sprites.MimicH, Sprites.MimicFeetX, Lift + shake);
    }
}
