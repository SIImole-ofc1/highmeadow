using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

public enum CritterKind { Rabbit, Squirrel, Sparrow, Duck, Deer, Boar }

/// <summary>Plays a sound from somewhere in the world: name, where, how loud close up.</summary>
public delegate void SoundAt(string name, Vector2 at, float volume);

/// <summary>
/// A wild animal going about its day: rabbits nibble and hop, squirrels dash between the trees,
/// songbirds peck along the paths, ducks paddle on the lakes and deer graze at the edge of the woods.
/// Each one runs (or flies, or climbs) away when the farmer comes too close; walking softly gets closer
/// than running. They can be hunted: every blow stuns them for a moment, then they bolt. A wild boar
/// stands its ground instead, and charges.
/// </summary>
public sealed class Critter : IActor
{
    /// <summary>Squash and stretch: breathing, steps, hops and hits.</summary>
    readonly Bounce _bounce = new(Random.Shared.Next(100));
    public readonly CritterKind Kind;
    public Vector2 Pos;
    public float SortY => Pos.Y;
    public bool Gone { get; private set; }
    public bool Fleeing { get; private set; }
    public bool Dead { get; private set; }
    public int Hp;

    /// <summary>A boar that has been hit: it paws the ground, then charges, again and again.</summary>
    public bool Angry { get; private set; }
    /// <summary>How long it has been here, in seconds.</summary>
    public float Age { get; private set; }
    public bool Pawing => Angry && _paw > 0;
    public bool Charging => Angry && _charge > 0;
    /// <summary>Set for one update when a boar loses its temper.</summary>
    public bool JustAngered;

    /// <summary>The name used for its hunting rewards: rabbit, squirrel, sparrow, duck, deer or boar.</summary>
    public string Name => Kind.ToString().ToLowerInvariant();

    /// <summary>How far from its middle a blow still lands.</summary>
    public float BodyRadius => Kind switch
    {
        CritterKind.Deer or CritterKind.Boar => 9, CritterKind.Rabbit or CritterKind.Duck => 5, CritterKind.Squirrel => 4, _ => 3,
    };

    /// <summary>The middle of its body, in the air.</summary>
    public Vector2 Body => Pos - new Vector2(0, Height / 2f + _height);

    public bool Dazed => _daze > 0;

    public bool Hittable => !Gone && !Dead && _fade > 0.6f && !_climbing && _height < 14;

    /// <summary>Fur, feathers or hide: the colour of the tufts that fly when it is hit.</summary>
    public Color Fur => Kind switch
    {
        CritterKind.Rabbit => _alt ? new Color(240, 244, 250) : new Color(160, 120, 84),
        CritterKind.Squirrel => new Color(196, 102, 50),
        CritterKind.Sparrow => new Color(150, 110, 80),
        CritterKind.Duck => new Color(110, 150, 90),
        CritterKind.Boar => new Color(96, 70, 54),
        _ => new Color(176, 128, 82),
    };

    int Height => Kind switch
    {
        CritterKind.Rabbit => Sprites.RabbitH, CritterKind.Squirrel => Sprites.SquirrelH, CritterKind.Sparrow => Sprites.SparrowH,
        CritterKind.Duck => Sprites.DuckH, CritterKind.Boar => Sprites.BoarH, _ => Sprites.DeerH,
    };

    /// <summary>How much closer than its usual alarm distance a walking farmer can creep.</summary>
    public const float Sneak = 0.45f;

    /// <summary>How well they hear the farmer: 1 as usual, less in soft boots.</summary>
    public static float Hush = 1;

    readonly Random _rng;
    readonly bool _alt; // the rabbit's white winter coat, or a duck hen
    readonly int _breed; // which little bird: a sparrow, a robin or a blue tit
    Physics.Footing _foot;
    Vector2 _dir, _climbTo;
    float _timer, _anim, _fade, _height, _call, _step, _phase;
    float _alarm;    // a deer freezing for a moment before it bolts
    int _hops;       // hops left in a rabbit's or sparrow's little run
    int _frame;
    bool _left, _moving, _flying, _leaving, _climbing;
    float _daze, _flash;  // stunned by a blow; the red flash of it
    Vector2 _knock;
    float _rage, _paw, _charge, _rest; // a boar's temper, its pawing, its charge and the breather after
    Vector2 _chargeDir, _farmer;

    public Critter(CritterKind kind, World w, Vector2 pos, int seed, bool alt, bool visible)
    {
        Kind = kind;
        Pos = pos;
        _rng = new Random(seed);
        _alt = alt;
        _left = _rng.Next(2) == 0;
        _breed = kind == CritterKind.Sparrow ? (int)((uint)seed % Sprites.SparrowKinds) : 0;
        _timer = R(0.4f, 3);
        _call = R(2, 10);
        _phase = R(0, 3);
        _fade = visible ? 1 : 0;
        _foot = Physics.Footing.At(w, pos.X, pos.Y);
        _frame = Kind is CritterKind.Deer or CritterKind.Boar ? 1 : 0;
        Hp = GameState.GameHealth(Kind.ToString().ToLowerInvariant());
    }

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    float Shy => Kind switch
    {
        CritterKind.Deer => 88,
        CritterKind.Rabbit => 44,
        CritterKind.Squirrel => 40,
        CritterKind.Sparrow => 34,
        CritterKind.Boar => 0,
        _ => 28,
    };

    /// <summary>Busy with its food (nibbling, grazing, pecking), it notices less.</summary>
    bool Busy => Kind switch
    {
        CritterKind.Rabbit => _hops == 0 && _frame == 1,
        CritterKind.Deer => !_moving && _frame == 1,
        CritterKind.Sparrow => _frame == 1,
        CritterKind.Squirrel => !_moving,
        _ => false,
    };

    /// <summary>
    /// A blow from the farmer (or a spell): it flinches back, flashes and is stunned for a moment, then
    /// runs, or a boar turns on them. Returns true if that brought it down.
    /// </summary>
    public bool Hit(int damage, Vector2 from, SoundAt sound)
    {
        if (!Hittable) return false;
        Hp -= damage;
        _flash = 0.22f;
        _bounce.Kick(-2.2f);
        var away = Pos - from;
        away = away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : new Vector2(_left ? 1 : -1, 0);
        _knock = away * (Kind is CritterKind.Deer or CritterKind.Boar ? 70 : 120);
        if (Hp <= 0)
        {
            Dead = true;
            return true;
        }
        _daze = Kind == CritterKind.Boar ? 0.3f : 0.6f;
        _flying = false;
        _height = 0;
        _hops = 0;
        _charge = _paw = 0;
        if (Kind == CritterKind.Boar)
        {
            if (!Angry) JustAngered = true;
            Angry = true;
            _rage = 14;
            _rest = 0;
            sound("boarhurt", Pos, 0.6f);
        }
        else sound(Kind switch { CritterKind.Deer => "snort", CritterKind.Duck => "duck", CritterKind.Squirrel => "squirrel", _ => "squeak" }, Pos, 0.45f);
        return false;
    }

    public void Update(float dt, World w, Vector2 farmer, bool farmerRunning, SoundAt sound)
    {
        _fade = _leaving ? _fade - dt * 1.6f : Math.Min(1, _fade + dt * 1.5f);
        if (_leaving && _fade <= 0) Gone = true;
        _anim += dt;
        Age += dt;
        _farmer = farmer;
        if (Dead) return;
        _flash = Math.Max(0, _flash - dt);
        if (_knock.LengthSquared() > 1)
        {
            Move(w, _knock * dt);
            _knock *= MathF.Exp(-9 * dt);
        }

        var away = Pos - farmer;
        float dist = away.Length();
        if (_daze > 0)
        {
            // Stunned: it sways where it stands, then comes to its senses.
            _daze -= dt;
            if (_daze <= 0 && Kind != CritterKind.Boar)
            {
                Fleeing = false;
                Startle(w, away, sound, hurt: true);
            }
            return;
        }
        float shy = Shy * (farmerRunning ? 1.5f : Sneak) * (Busy && !farmerRunning ? 0.7f : 1) * Hush;
        if (!Fleeing && dist < shy)
            Startle(w, away, sound);

        switch (Kind)
        {
            case CritterKind.Rabbit: UpdateRabbit(dt, w, sound); break;
            case CritterKind.Squirrel: UpdateSquirrel(dt, w, sound); break;
            case CritterKind.Sparrow: UpdateSparrow(dt, w, sound); break;
            case CritterKind.Duck: UpdateDuck(dt, w, sound); break;
            case CritterKind.Boar: UpdateBoar(dt, w, sound); break;
            default: UpdateDeer(dt, w, sound); break;
        }
    }

    /// <summary>A horn went off: away from there.</summary>
    public void Hear(World w, Vector2 from, SoundAt sound) { if (_daze <= 0 && !Fleeing) Startle(w, Pos - from, sound); }

    void Startle(World w, Vector2 away, SoundAt sound, bool hurt = false)
    {
        Fleeing = true;
        _timer = 0;
        _dir = away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : new Vector2(_left ? 1 : -1, 0);
        _left = _dir.X < 0;
        switch (Kind)
        {
            case CritterKind.Sparrow:
                _flying = true;
                _dir = Vector2.Normalize(_dir + new Vector2(0, -0.6f));
                sound("flutter", Pos, 0.4f);
                break;
            case CritterKind.Rabbit:
                _hops = 9;
                break;
            case CritterKind.Squirrel:
                if (NearestTree(w) is { } tree)
                {
                    _climbTo = tree;
                    var to = tree - Pos;
                    if (to.LengthSquared() > 0.01f) _dir = Vector2.Normalize(to);
                    _left = _dir.X < 0;
                }
                sound("squirrel", Pos, 0.35f);
                break;
            case CritterKind.Deer:
                _alarm = hurt ? 0 : 0.45f;
                _frame = 0;
                sound("snort", Pos, 0.35f);
                break;
            case CritterKind.Duck:
                sound("duck", Pos, 0.4f);
                sound("splash", Pos, 0.2f);
                break;
        }
    }

    /// <summary>Takes a step if the ground there is fine for this animal. Returns false if it's blocked.</summary>
    bool Step(World w, Vector2 delta)
    {
        var next = Pos + delta;
        int tx = (int)MathF.Floor(next.X / World.Tile), ty = (int)MathF.Floor(next.Y / World.Tile);
        if (!w.InBounds(tx, ty)) return false;
        var g = w.GroundAt(tx, ty);
        if (Kind == CritterKind.Duck)
        {
            if (g != Ground.Water) return false;
        }
        else
        {
            if (g is Ground.Water or Ground.Cliff or Ground.Wall or Ground.Backdrop) return false;
            if (!w.CanStand(tx, ty, _foot.Level, _foot.Stairs)) return false;
        }
        Pos = next;
        _foot.Step(w, Pos.X, Pos.Y);
        return true;
    }

    /// <summary>Moves, and if the way is blocked tries going round, then turns.</summary>
    bool Move(World w, Vector2 delta)
    {
        if (Step(w, delta)) return true;
        if (Step(w, new Vector2(delta.X, 0)) || Step(w, new Vector2(0, delta.Y))) return true;
        _dir = new Vector2(-_dir.X, _dir.Y + R(-0.5f, 0.5f));
        if (_dir.LengthSquared() > 0.01f) _dir.Normalize();
        _left = _dir.X < 0;
        return false;
    }

    Vector2 Wander()
    {
        float a = R(0, MathHelper.TwoPi);
        var d = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.6f);
        d.Normalize();
        _left = d.X < 0;
        return d;
    }

    void UpdateRabbit(float dt, World w, SoundAt sound)
    {
        _timer -= dt;
        if (_hops > 0)
        {
            // Each hop takes a third of a second: crouch, spring, land.
            float hopTime = Fleeing ? 0.26f : 0.34f;
            if (_timer <= 0)
            {
                _timer = hopTime;
                _hops--;
                if (!Fleeing && _hops == 0)
                {
                    _timer = R(1.5f, 5);
                    _height = 0;
                    _frame = _rng.Next(2);
                    return;
                }
                sound("hop", Pos, Fleeing ? 0.22f : 0.12f);
                if (Fleeing && _hops == 0) _leaving = true;
            }
            float k = 1 - _timer / hopTime;
            _height = MathF.Sin(k * MathF.PI) * (Fleeing ? 5 : 3);
            _frame = k < 0.2f || k > 0.85f ? 2 : 3;
            Move(w, _dir * (Fleeing ? 78 : 40) * dt);
            return;
        }
        _height = 0;
        if (_timer > 0)
        {
            // Sitting: now and then it twitches between nibbling and looking about.
            if (_rng.NextDouble() < dt * 0.6) _frame = 1 - Math.Min(_frame, 1);
            return;
        }
        _dir = Wander();
        _hops = 1 + _rng.Next(4);
    }

    void UpdateSquirrel(float dt, World w, SoundAt sound)
    {
        _timer -= dt;
        if (Fleeing)
        {
            _frame = 1 + (int)(_anim * 10) % 2;
            if (_climbing || (_climbTo != Vector2.Zero && Vector2.Distance(Pos, _climbTo) < 6))
            {
                // Up the trunk and out of sight.
                _climbing = true;
                _height += dt * 40;
                _leaving = true;
                return;
            }
            if (!Move(w, _dir * 85 * dt) && _climbTo == Vector2.Zero) _leaving = true;
            if (_climbTo == Vector2.Zero && _timer < -1.2f) _leaving = true;
            return;
        }
        if (_moving)
        {
            _frame = 1 + (int)(_anim * 10) % 2;
            Move(w, _dir * 58 * dt);
            if (_timer <= 0)
            {
                _moving = false;
                _timer = R(1.2f, 4);
                _frame = _rng.Next(2) == 0 ? 0 : 3;
            }
            return;
        }
        _call -= dt;
        if (_call <= 0)
        {
            _call = R(6, 16);
            sound("squirrel", Pos, 0.2f);
        }
        if (_timer <= 0)
        {
            _dir = Wander();
            _moving = true;
            _timer = R(0.3f, 0.9f);
        }
    }

    void UpdateSparrow(float dt, World w, SoundAt sound)
    {
        if (_flying)
        {
            _frame = 2 + (int)(_anim * 14) % 2;
            _height += dt * 34;
            Pos += new Vector2(_dir.X, Math.Min(_dir.Y, 0) * 0.3f) * 80 * dt;
            if (_height > 70) _leaving = true;
            return;
        }
        _timer -= dt;
        _call -= dt;
        if (_call <= 0)
        {
            _call = R(3, 9);
            sound("chirp", Pos, 0.14f);
        }
        if (_hops > 0)
        {
            if (_timer <= 0)
            {
                _timer = 0.16f;
                _hops--;
            }
            float k = 1 - _timer / 0.16f;
            _height = MathF.Sin(k * MathF.PI) * 1.5f;
            _frame = 0;
            Move(w, _dir * 36 * dt);
            if (_hops == 0) _timer = R(0.4f, 1.6f);
            return;
        }
        _height = 0;
        // Pecking at the ground between hops.
        bool peck = (int)(_anim * 3 + _phase) % 3 == 0;
        if (peck && _frame != 1) sound("peck", Pos, 0.06f);
        _frame = peck ? 1 : 0;
        if (_timer <= 0)
        {
            _dir = Wander();
            _hops = 1 + _rng.Next(3);
        }
    }

    void UpdateDuck(float dt, World w, SoundAt sound)
    {
        _timer -= dt;
        _call -= dt;
        if (_call <= 0)
        {
            _call = R(6, 16);
            sound("duck", Pos, 0.26f);
        }
        if (Fleeing)
        {
            _frame = 0;
            if (!Move(w, _dir * 30 * dt)) _leaving = true;
            if (_timer < -4) _leaving = true;
            return;
        }
        if (_timer <= 0)
        {
            _timer = R(2, 6);
            _dir = Wander() * R(0, 1);
            _frame = _rng.Next(5) switch { 0 => 2, 1 => 1, _ => 0 };
        }
        if (_frame != 2) Move(w, _dir * 7 * dt);
    }

    void UpdateDeer(float dt, World w, SoundAt sound)
    {
        _timer -= dt;
        if (Fleeing)
        {
            if (_alarm > 0)
            {
                _alarm -= dt;
                _frame = 0;
                return;
            }
            // Bounding away, white tail up.
            _frame = (int)(_anim * 5) % 2 == 0 ? 3 : 2;
            _height = MathF.Abs(MathF.Sin(_anim * 5 * MathF.PI)) * 4;
            _step -= dt;
            if (_step <= 0)
            {
                _step = 0.2f;
                sound("hoof", Pos, 0.25f);
            }
            if (!Move(w, _dir * 100 * dt)) _timer = Math.Min(_timer, -2.5f);
            if (_timer < -3) _leaving = true;
            return;
        }
        if (_moving)
        {
            _frame = (int)(_anim * 3) % 2 == 0 ? 2 : 0;
            Move(w, _dir * 13 * dt);
            _step -= dt;
            if (_step <= 0)
            {
                _step = 0.45f;
                sound("hoof", Pos, 0.1f);
            }
            if (_timer <= 0)
            {
                _moving = false;
                _timer = R(2, 6);
                _frame = 1;
            }
            return;
        }
        if (_timer <= 0)
        {
            if (_frame == 1 && _rng.Next(2) == 0)
            {
                _frame = 0; // looks up for a moment
                _timer = R(1, 3);
            }
            else
            {
                _dir = Wander();
                _moving = true;
                _timer = R(1, 3);
            }
        }
    }

    void UpdateBoar(float dt, World w, SoundAt sound)
    {
        _timer -= dt;
        _step -= dt;
        if (Angry)
        {
            _rage -= dt;
            var to = _farmer - Pos;
            if (_rage <= 0 || to.Length() > 230)
            {
                // It has made its point.
                Angry = false;
                _charge = _paw = 0;
                _timer = R(1, 3);
                return;
            }
            if (_charge > 0)
            {
                _charge -= dt;
                _frame = (int)(_anim * 9) % 2 == 0 ? 2 : 3;
                if (_step <= 0)
                {
                    _step = 0.13f;
                    sound("hoof", Pos, 0.35f);
                }
                if (!Move(w, _chargeDir * 165 * dt)) _charge = 0;
                _left = _chargeDir.X < 0;
                if (_charge <= 0) _rest = R(0.8f, 1.3f);
                return;
            }
            if (_paw > 0)
            {
                // Head down, scraping the ground: the warning before it comes.
                _paw -= dt;
                _left = to.X < 0;
                _frame = (int)(_anim * 6) % 2 == 0 ? 1 : 0;
                if (_paw <= 0)
                {
                    _charge = 0.8f;
                    _chargeDir = to.LengthSquared() > 0.01f ? Vector2.Normalize(to) : new Vector2(_left ? -1 : 1, 0);
                    sound("boarcharge", Pos, 0.7f);
                }
                return;
            }
            _frame = 0;
            _rest -= dt;
            if (_rest <= 0)
            {
                _paw = 0.75f;
                sound("boargrunt", Pos, 0.6f);
            }
            return;
        }
        _call -= dt;
        if (_call <= 0)
        {
            _call = R(5, 12);
            sound("boargrunt", Pos, 0.25f);
        }
        if (_moving)
        {
            _frame = (int)(_anim * 4) % 2 == 0 ? 2 : 0;
            Move(w, _dir * 16 * dt);
            if (_timer <= 0)
            {
                _moving = false;
                _timer = R(2, 5);
                _frame = 1;
            }
            return;
        }
        if (_timer <= 0)
        {
            if (_frame == 1 && _rng.Next(3) == 0)
            {
                _frame = 0;
                _timer = R(1, 2);
            }
            else
            {
                _dir = Wander();
                _moving = true;
                _timer = R(1, 3);
            }
        }
    }

    /// <summary>Knocked back after goring the farmer, and a breather before the next charge.</summary>
    public void Recoil(Vector2 from)
    {
        _charge = 0;
        _rest = 1.4f;
        var away = Pos - from;
        _knock = (away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitX) * 90;
    }

    /// <summary>The middle of the foot of the closest tree, for a squirrel to run up.</summary>
    Vector2? NearestTree(World w)
    {
        int cx = (int)MathF.Floor(Pos.X / World.Tile), cy = (int)MathF.Floor(Pos.Y / World.Tile);
        Vector2? best = null;
        float bestD = float.MaxValue;
        for (int y = cy - 6; y <= cy + 6; y++)
            for (int x = cx - 6; x <= cx + 6; x++)
            {
                if (!IsTree(w, x, y)) continue;
                var p = new Vector2(x * World.Tile + 8, y * World.Tile + 14);
                float d = Vector2.DistanceSquared(p, Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = p;
                }
            }
        return best;
    }

    public static bool IsTree(World w, int x, int y) =>
        w.InBounds(x, y) && w.ObjectAt(x, y).Type is ObjType.Pine or ObjType.Birch or ObjType.Oak;

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (_fade <= 0) return;
        var (tex, fw, fh) = Kind switch
        {
            CritterKind.Rabbit => (Sprites.Rabbit, Sprites.RabbitW, Sprites.RabbitH),
            CritterKind.Squirrel => (Sprites.Squirrel, Sprites.SquirrelW, Sprites.SquirrelH),
            CritterKind.Sparrow => (Sprites.Sparrow, Sprites.SparrowW, Sprites.SparrowH),
            CritterKind.Duck => (Sprites.Duck, Sprites.DuckW, Sprites.DuckH),
            CritterKind.Boar => (Sprites.Boar, Sprites.BoarW, Sprites.BoarH),
            _ => (Sprites.Deer, Sprites.DeerW, Sprites.DeerH),
        };
        float a = Math.Clamp(_fade, 0, 1);
        var feet = Pos - cam;
        if (_daze > 0) feet.X += MathF.Sin(_anim * 30) * 1.2f;
        if (Kind == CritterKind.Duck)
        {
            // Floating: a gentle bob and a ring of ripples.
            float bob = MathF.Sin(_anim * 2.2f) > 0.3f ? 1 : 0;
            int rw = fw - 2 + (int)(MathF.Sin(_anim * 1.7f) * 2);
            sb.Fill(MathF.Round(feet.X - rw / 2f), MathF.Round(feet.Y), rw, 1, Color.White * (0.35f * a));
            feet.Y += bob;
        }
        else
        {
            int sw = Math.Max(4, fw - 4);
            float shade = _flying ? Math.Max(0, 0.25f - _height / 200) : 0.3f;
            sb.Draw(Gfx.Glow, new Rectangle((int)MathF.Round(feet.X - sw / 2f), (int)MathF.Round(feet.Y - 2), sw, 4), Color.Black * (shade * a));
            if (!_flying) Sun.Smudge(sb, feet, sw, fh, a);
        }
        if (_climbing) a *= Math.Clamp(1 - _height / 24, 0, 1);
        int row = _alt && Kind is CritterKind.Rabbit or CritterKind.Duck ? 1 : Kind == CritterKind.Sparrow ? _breed : 0;
        var at = new Vector2(MathF.Round(feet.X - fw / 2f), MathF.Round(feet.Y - fh + 1 - _height));
        // Hit: a red flash. An angry boar pawing the ground glows red too, as a warning.
        var tint = _flash > 0 ? new Color(255, 120, 110)
            : Pawing && (int)(_anim * 10) % 2 == 0 ? new Color(255, 150, 140) : Color.White;
        _bounce.Step(Pos);
        _bounce.Draw(sb, tex, at + new Vector2(fw / 2, fh - 1), new Rectangle(_frame * fw, row * fh, fw, fh), new Vector2(fw / 2, fh - 1), tint * a,
            _left ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        if (_daze > 0)
        {
            // Little stars going round its head.
            for (int i = 0; i < 3; i++)
            {
                float ang = _anim * 7 + i * MathHelper.TwoPi / 3;
                var star = new Vector2(at.X + fw / 2f + MathF.Cos(ang) * 5, at.Y - 2 + MathF.Sin(ang) * 1.6f);
                sb.Fill(MathF.Round(star.X), MathF.Round(star.Y), 1, 1, new Color(255, 230, 110) * a);
            }
        }
    }
}

/// <summary>
/// Keeps a few wild animals around the farmer, chosen by the land, the season, the weather and the hour.
/// New ones wander in from just outside the view; ones left far behind are forgotten.
/// </summary>
public sealed class Wildlife
{
    public readonly List<Critter> All = new();
    /// <summary>Somebody has asked the farmer to hunt boar: there are more of them about then.</summary>
    public Func<bool>? BoarWanted { get; set; }
    readonly Random _rng = new();
    float _spawnT, _boarT;
    int _seed = 1;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    static int Cap(Rectangle view) => Math.Clamp(view.Width * view.Height / 20000, 4, 14);

    public void Clear() => All.Clear();

    /// <summary>Puts animals in view straight away, as if they had been there all along.</summary>
    public void Populate(World w, Rectangle view, Vector2 farmer, GameClock clock, Weather weather, float hour)
    {
        All.Clear();
        for (int i = 0; i < 60 && All.Count < Cap(view) * 2 / 3; i++) TrySpawn(w, view, farmer, clock, weather, hour, inView: true);
        TryBoar(w, view, farmer, clock.Season, hour, inView: true);
        _boarT = R(4, 12);
    }

    public void Update(float dt, World w, Rectangle view, Vector2 farmer, bool running, GameClock clock, Weather weather, float hour, SoundAt sound)
    {
        var keep = view;
        keep.Inflate(300, 220);
        for (int i = All.Count - 1; i >= 0; i--)
        {
            var c = All[i];
            c.Update(dt, w, farmer, running, sound);
            // (A boar out in the open goes its way after a while, when nobody's looking; in the woods they stay.)
            bool on = c.Kind == CritterKind.Boar && c.Age > 60 && !c.Angry && !view.Contains((int)c.Pos.X, (int)c.Pos.Y) && !Woods(w.Layout.BiomeAt((int)MathF.Floor(c.Pos.X / World.Tile)));
            if (c.Gone || c.Dead || on || !keep.Contains((int)c.Pos.X, (int)c.Pos.Y)) All.RemoveAt(i);
        }
        _boarT -= dt;
        if (_boarT <= 0)
        {
            _boarT = R(8, 20);
            TryBoar(w, view, farmer, clock.Season, hour, inView: false);
        }
        _spawnT -= dt;
        if (_spawnT > 0) return;
        _spawnT = 0.8f;
        if (All.Count < Cap(view)) TrySpawn(w, view, farmer, clock, weather, hour, inView: false);
    }

    /// <summary>Puts one animal down at a spot (for the dev views and the bot).</summary>
    public Critter Spawn(CritterKind kind, World w, Vector2 at)
    {
        var c = new Critter(kind, w, at, _seed++, false, true);
        All.Add(c);
        return c;
    }

    /// <summary>One of each, around a spot: for screenshots.</summary>
    public void Showcase(World w, Vector2 at, Season season)
    {
        All.Clear();
        var spots = new (CritterKind K, Vector2 Off)[]
        {
            (CritterKind.Rabbit, new(-120, -30)), (CritterKind.Squirrel, new(-90, 40)), (CritterKind.Sparrow, new(110, -40)),
            (CritterKind.Sparrow, new(122, -34)), (CritterKind.Deer, new(150, 40)), (CritterKind.Rabbit, new(-150, 10)),
            (CritterKind.Boar, new(60, 60)),
        };
        foreach (var (k, off) in spots)
            All.Add(new Critter(k, w, at + off, _seed++, k == CritterKind.Rabbit && season == Season.Winter, true));
        // A pair of ducks on the nearest bit of water.
        int cx = (int)MathF.Floor(at.X / World.Tile), cy = (int)MathF.Floor(at.Y / World.Tile);
        for (int r = 1; r < 30; r++)
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (OpenWater(w, x, y))
                    {
                        var p = new Vector2(x * World.Tile + 8, y * World.Tile + 10);
                        All.Add(new Critter(CritterKind.Duck, w, p, _seed++, false, true));
                        All.Add(new Critter(CritterKind.Duck, w, p + new Vector2(14, 4), _seed++, true, true));
                        return;
                    }
    }

    static bool OpenWater(World w, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (w.GroundAt(x + dx, y + dy) != Ground.Water) return false;
        return true;
    }

    /// <summary>Somewhere in the view, or just outside an edge of it, so that they walk into sight rather than pop up.</summary>
    Vector2 Somewhere(Rectangle view, bool inView)
    {
        if (inView) return new Vector2(R(view.Left, view.Right), R(view.Top, view.Bottom));
        const float m = 110;
        return _rng.Next(3) switch
        {
            0 => new Vector2(view.Left - R(16, m), R(view.Top, view.Bottom)),
            1 => new Vector2(view.Right + R(16, m), R(view.Top, view.Bottom)),
            _ => new Vector2(R(view.Left, view.Right), _rng.Next(2) == 0 ? view.Top - R(16, m) : view.Bottom + R(16, m)),
        };
    }

    /// <summary>
    /// Wild boar have a turn of their own, however many birds and squirrels there are. In the woods there's nearly always
    /// one rooting about, or a pair of them; out in the open they turn up now and then.
    /// </summary>
    void TryBoar(World w, Rectangle view, Vector2 farmer, Season season, float hour, bool inView)
    {
        bool hunt = BoarWanted?.Invoke() ?? false;
        for (int i = 0; i < 12; i++)
        {
            var p = Somewhere(view, inView);
            int tx = (int)MathF.Floor(p.X / World.Tile), ty = (int)MathF.Floor(p.Y / World.Tile);
            if (Vector2.Distance(p, farmer) < 100 || !w.InBounds(tx, ty) || w.GroundAt(tx, ty) != Ground.Grass || !w.CanStand(tx, ty, w.LevelAt(tx, ty))
                || w.BuildingAt(tx, ty) != null || w.ObjectAt(tx, ty).Type != ObjType.None || w.IsNearBuildingOrPath(tx, ty, 3)) continue;
            var biome = w.Layout.BiomeAt(tx);
            bool woods = Woods(biome);
            if (All.Count(c => c.Kind == CritterKind.Boar) >= (woods || hunt ? 3 : 2)) return;
            float chance = woods ? 0.9f : biome switch { Biome.Quarry => 0.08f, Biome.Marsh => 0.35f, _ => 0.2f };
            if (hunt) chance *= 2.2f;
            if (season == Season.Winter) chance *= 0.8f;
            if (hour >= 20.5f || hour < 5.2f) chance *= 0.5f;
            if (_rng.NextDouble() > chance) return;
            var feet = new Vector2(tx * World.Tile + 8, ty * World.Tile + 11);
            All.Add(new Critter(CritterKind.Boar, w, feet, _seed++, false, inView));
            if (woods && _rng.Next(3) == 0 && w.CanStand(tx + 1, ty, w.LevelAt(tx, ty))) All.Add(new Critter(CritterKind.Boar, w, feet + new Vector2(17, 4), _seed++, false, inView));
            return;
        }
    }

    public static bool Woods(Biome b) => b is Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood;

    void TrySpawn(World w, Rectangle view, Vector2 farmer, GameClock clock, Weather weather, float hour, bool inView)
    {
        var p = Somewhere(view, inView);
        if (Vector2.Distance(p, farmer) < 100) return;
        int tx = (int)MathF.Floor(p.X / World.Tile), ty = (int)MathF.Floor(p.Y / World.Tile);
        if (!w.InBounds(tx, ty)) return;
        var feet = new Vector2(tx * World.Tile + 8, ty * World.Tile + 11);

        var season = clock.Season;
        bool night = hour >= 20.5f || hour < 5.2f, dawnDusk = hour < 8.5f || hour > 17.5f;
        bool wet = weather == Weather.Rain;
        var g = w.GroundAt(tx, ty);

        if (g == Ground.Water)
        {
            if (night || wet || season == Season.Winter || !OpenWater(w, tx, ty)) return;
            if (All.Count(c => c.Kind == CritterKind.Duck) >= 4 || _rng.NextDouble() > 0.5) return;
            All.Add(new Critter(CritterKind.Duck, w, feet, _seed++, _rng.Next(2) == 0, inView));
            if (OpenWater(w, tx + 1, ty)) All.Add(new Critter(CritterKind.Duck, w, feet + new Vector2(13, 3), _seed++, _rng.Next(2) == 0, inView));
            return;
        }
        if (g is not (Ground.Grass or Ground.Path) || !w.CanStand(tx, ty, w.LevelAt(tx, ty)) || w.BuildingAt(tx, ty) != null) return;
        if (w.ObjectAt(tx, ty).Type != ObjType.None) return;

        var biome = w.Layout.BiomeAt(tx);
        bool forest = Woods(biome);
        bool trees = false;
        for (int y = ty - 3; y <= ty + 3 && !trees; y++)
            for (int x = tx - 3; x <= tx + 3 && !trees; x++)
                trees = Critter.IsTree(w, x, y);
        bool busy = w.IsNearBuildingOrPath(tx, ty, 3); // near houses and roads

        float rabbit = biome switch
        {
            Biome.Meadow or Biome.Flowerfield or Biome.BlossomGrove => 4, Biome.Marsh => 1, Biome.Highlands => 2.5f, Biome.Quarry => 0.6f, _ => 2,
        };
        float sparrow = biome switch { Biome.Quarry => 0.4f, Biome.Highlands => 1, _ => 2.5f } * (g == Ground.Path || busy ? 2 : 1);
        float squirrel = trees ? (forest ? 4 : 1.5f) : 0;
        float deer = busy ? 0 : (forest ? 2 : biome is Biome.Meadow or Biome.Highlands ? 0.8f : 0.2f) * (dawnDusk ? 2.2f : 0.5f);
        if (All.Count(c => c.Kind == CritterKind.Deer) >= 2) deer = 0;

        if (season == Season.Winter)
        {
            sparrow *= 0.6f;
            squirrel *= 0.4f;
            rabbit *= 0.7f;
        }
        if (night)
        {
            sparrow = squirrel = 0;
            rabbit *= 0.35f;
            deer *= 0.4f;
        }
        if (wet)
        {
            sparrow *= 0.2f;
            squirrel *= 0.3f;
            rabbit *= 0.5f;
        }
        if (weather == Weather.Snow) sparrow *= 0.5f;

        float total = rabbit + sparrow + squirrel + deer;
        if (total <= 0.05f || _rng.NextDouble() > Math.Min(1, total / 4)) return;
        float pick = R(0, total);
        CritterKind kind = (pick -= rabbit) < 0 ? CritterKind.Rabbit
            : (pick -= sparrow) < 0 ? CritterKind.Sparrow
            : (pick -= squirrel) < 0 ? CritterKind.Squirrel
            : CritterKind.Deer;

        bool white = kind == CritterKind.Rabbit && season == Season.Winter;
        All.Add(new Critter(kind, w, feet, _seed++, white, inView));
        if (kind == CritterKind.Sparrow)
        {
            // Songbirds come in little groups.
            int more = 1 + _rng.Next(3);
            for (int i = 0; i < more; i++)
            {
                var q = feet + new Vector2(R(-16, 16), R(-8, 8));
                int qx = (int)MathF.Floor(q.X / World.Tile), qy = (int)MathF.Floor(q.Y / World.Tile);
                if (w.GroundAt(qx, qy) is Ground.Grass or Ground.Path && w.CanStand(qx, qy, w.LevelAt(tx, ty)))
                    All.Add(new Critter(kind, w, q, _seed++, i % 2 == 0, inView));
            }
        }
        else if (kind == CritterKind.Deer && _rng.Next(3) == 0 && w.CanStand(tx + 1, ty, w.LevelAt(tx, ty)))
            All.Add(new Critter(kind, w, feet + new Vector2(18, 4), _seed++, false, inView));
    }
}
