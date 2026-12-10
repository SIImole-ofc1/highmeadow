using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>A chicken, sheep or cow pottering around outside its coop or barn during the day.</summary>
public sealed class FarmAnimal : IActor
{
    public readonly Animal Data;
    public Vector2 Pos;
    Vector2 _target;
    float _wait;
    float _anim;
    bool _faceLeft, _moving;
    readonly Random _rng;

    public FarmAnimal(Animal data, Vector2 pos)
    {
        Data = data;
        Pos = _target = pos;
        _rng = new Random(data.Id * 31 + 7);
        _wait = (float)_rng.NextDouble() * 3;
    }

    public float SortY => Pos.Y;
    public bool Moving => _moving && _wait <= 0;
    Point Size => Sprites.AnimalSize[(int)Data.Kind][Data.Grown ? 0 : 1];

    public bool Near(Vector2 p, float reach) => Vector2.Distance(Pos - new Vector2(0, Size.Y / 3f), p) < reach;

    public void Update(float dt, World w, Building home)
    {
        if (_wait > 0)
        {
            _wait -= dt;
            _moving = false;
            if (_wait <= 0) PickTarget(w, home);
            return;
        }
        var d = _target - Pos;
        if (d.Length() < 2)
        {
            _wait = 1.5f + (float)_rng.NextDouble() * 5;
            return;
        }
        d.Normalize();
        float speed = Data.Kind == AnimalKind.Chicken ? 22 : 14;
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X * speed * dt, d.Y * speed * dt);
        if (Vector2.Distance(before, Pos) < 0.01f) _wait = 0.6f;
        _faceLeft = d.X < 0;
        _moving = true;
        _anim += dt;
    }

    void PickTarget(World w, Building home)
    {
        var door = home.DoorFront;
        for (int i = 0; i < 16; i++)
        {
            int tx = door.X + _rng.Next(-5, 6), ty = door.Y + _rng.Next(0, 5);
            if (!w.CanStand(tx, ty, w.LevelAt(door.X, door.Y)) || w.GroundAt(tx, ty) is Ground.Tilled or Ground.Stairs) continue;
            _target = new Vector2(tx * 16 + 8, ty * 16 + 10);
            return;
        }
        _wait = 1;
    }

    public void Stop() => _wait = Math.Max(_wait, 2f);

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var size = Size;
        int frame = _moving ? (int)(_anim * 6) % 2 : 0;
        var at = new Vector2(MathF.Round(Pos.X - size.X / 2f - cam.X), MathF.Round(Pos.Y - size.Y + 2 - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X + 2, (int)at.Y + size.Y - 5, size.X - 4, 6), Color.Black * 0.3f);
        var tex = Sprites.Animal[(int)Data.Kind][Data.Grown ? 0 : 1];
        sb.Draw(tex, at, new Rectangle(frame * size.X, 0, size.X, size.Y), Color.White, 0, Vector2.Zero, 1,
            _faceLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}

/// <summary>A night slime: hops towards the farmer after dark and stays away from light.</summary>
public sealed class Slime : IActor
{
    public Vector2 Pos;
    public int Hp;
    public float HurtTimer;
    public bool Dead => Hp <= 0;
    Vector2 _vel;
    float _hop, _think;
    float _fade; // fades in when it appears, out at dawn
    public bool Leaving;
    readonly Random _rng;

    public Slime(Vector2 pos, int hp, int seed)
    {
        Pos = pos;
        Hp = hp;
        _rng = new Random(seed);
        _hop = (float)_rng.NextDouble();
    }

    public float SortY => Pos.Y;
    public bool Gone => (Leaving || Dead) && _fade <= 0;
    public Rectangle Box => new((int)Pos.X - 6, (int)Pos.Y - 10, 12, 11);

    /// <param name="avoid">True for spots near a light, which slimes won't hop into.</param>
    public void Update(float dt, World w, Vector2 farmer, Func<Vector2, bool> avoid)
    {
        _fade = Leaving || Dead ? Math.Max(0, _fade - dt * (Dead ? 3 : 1)) : Math.Min(1, _fade + dt);
        HurtTimer = Math.Max(0, HurtTimer - dt);
        if (Dead || Leaving) return;

        _hop += dt;
        _think -= dt;
        if (_think <= 0)
        {
            _think = 0.5f + (float)_rng.NextDouble() * 0.6f;
            var toFarmer = farmer - Pos;
            if (toFarmer.Length() < 130)
            {
                toFarmer.Normalize();
                _vel = toFarmer * 26;
            }
            else
            {
                float a = (float)_rng.NextDouble() * MathHelper.TwoPi;
                _vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 12;
            }
        }
        // Slimes only move while in the air, in little hops.
        bool airborne = (_hop % 0.7f) < 0.35f;
        if (HurtTimer > 0.15f) airborne = true;
        if (!airborne) return;
        var step = _vel * dt;
        var next = Pos + step;
        if (avoid(next))
        {
            _vel = -_vel;
            return;
        }
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
    }

    public void Knock(Vector2 from, float strength)
    {
        var d = Pos - from;
        if (d.LengthSquared() > 0.01f) d.Normalize();
        _vel = d * strength;
        HurtTimer = 0.35f;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (_fade <= 0) return;
        float t = _hop % 0.7f;
        int frame = t < 0.1f ? 1 : t < 0.35f ? 2 : 0;
        float lift = t < 0.35f ? MathF.Sin(t / 0.35f * MathF.PI) * 5 : 0;
        var at = new Vector2(MathF.Round(Pos.X - 8 - cam.X), MathF.Round(Pos.Y - Sprites.SlimeH + 1 - lift - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)(Pos.X - cam.X) - 6, (int)(Pos.Y - cam.Y) - 3, 12, 5), Color.Black * (0.35f * _fade));
        var tint = HurtTimer > 0 && (int)(HurtTimer * 20) % 2 == 0 ? new Color(255, 160, 160) : Color.White;
        sb.Draw(Sprites.Slime, at, new Rectangle(frame * Sprites.SlimeW, 0, Sprites.SlimeW, Sprites.SlimeH), tint * _fade);
    }
}

/// <summary>
/// The travelling merchant: drives in along the valley road on the seat of a painted wagon, hops
/// down to keep shop beside it, and climbs back up to drive on at dusk. Where the wagon is comes
/// from the smooth time of day, so it rolls rather than jumps with each tick of the clock; the
/// wheels, the horse's hooves and the merchant's steps all follow the distance actually covered.
/// </summary>
public sealed class MerchantActor : IActor
{
    readonly MerchantVisit _visit;
    readonly WorldLayout _layout;
    readonly Appearance _look;
    float _anim, _roll, _stride, _steps, _swing, _swingVel, _idle, _lastX;
    bool _placed;
    int _lastBeat;
    public Vector2 WagonPos { get; private set; }
    public Vector2 KeeperPos { get; private set; }
    public bool Parked { get; private set; }
    public bool Visible { get; private set; }
    /// <summary>How fast the wagon is going, in pixels a second.</summary>
    public float Speed { get; private set; }
    /// <summary>Set for the one update in which a hoof comes down.</summary>
    public bool HoofFell { get; private set; }
    /// <summary>The keeper is up on the driver's seat (rather than standing by the wagon).</summary>
    public bool Driving { get; private set; }

    // How the stop goes, in game minutes after arriving (and before leaving): hop down, then walk to the stall.
    const float HopDown = 1.2f, WalkOver = 4.5f;
    const float RoadTiles = 70, CruiseShare = 0.72f; // the last stretch is spent slowing to a halt

    public MerchantActor(MerchantVisit visit, WorldLayout layout)
    {
        _visit = visit;
        _layout = layout;
        _look = Appearance.Random(new Random(visit.LookSeed));
    }

    public string Name => _visit.Name;
    public float SortY => WagonPos.Y;

    /// <summary>The wagon's left edge, from the point it stands on.</summary>
    static float Left(Vector2 wagon) => wagon.X - 30;
    Vector2 Stop => new(_layout.MerchantStopX * 16 + 8, (_layout.MerchantStopY + 1) * 16 + 4);
    Vector2 StallSpot => Stop + new Vector2(-40, -6);
    Vector2 SeatSpot => new(Left(WagonPos) + Sprites.WagonSeat.X, WagonPos.Y);
    Vector2 FootOfSeat => Stop + new Vector2(Sprites.WagonSeat.X - 30 + 2, 4);

    /// <summary>
    /// How far along the road the wagon is (0 far behind, 1 at the stop) a fraction u of the way
    /// through the hour it drives: a steady walk, then easing to a halt over the last stretch.
    /// </summary>
    static float Arriving(float u)
    {
        u = Math.Clamp(u, 0, 1);
        float v = 1 / (CruiseShare + (1 - CruiseShare) / 2);
        if (u <= CruiseShare) return v * u;
        float k = u - CruiseShare;
        return v * CruiseShare + v * k - v * k * k / (2 * (1 - CruiseShare));
    }

    /// <summary>Works out where the wagon and the merchant are from the time of day, in smooth minutes.</summary>
    public void Update(float dt, float minutes)
    {
        _anim += dt;
        HoofFell = false;
        var stop = Stop;
        float arriveStart = MerchantVisit.Arrives - 60, leaveEnd = MerchantVisit.Leaves + 60;
        Visible = minutes >= arriveStart && minutes < leaveEnd;
        Parked = minutes >= MerchantVisit.Arrives && minutes < MerchantVisit.Leaves;
        float road = RoadTiles * 16;
        float x;
        if (minutes < MerchantVisit.Arrives) x = stop.X - road * (1 - Arriving((minutes - arriveStart) / 60f));
        else if (minutes >= MerchantVisit.Leaves) x = stop.X + road * (1 - Arriving(1 - (minutes - MerchantVisit.Leaves) / 60f));
        else x = stop.X;
        WagonPos = new Vector2(x, Parked ? stop.Y : RoadY(x));

        // Speed and the distance rolled: a big jump (loading a game, sleeping) is a move, not a drive.
        float moved = _placed ? x - _lastX : 0;
        if (MathF.Abs(moved) > 48) moved = 0;
        _placed = true;
        _lastX = x;
        float speedNow = dt > 0 ? MathF.Abs(moved) / dt : 0;
        Speed = MathHelper.Lerp(Speed, speedNow, Math.Min(1, dt * 8));
        _roll += moved;
        _stride += moved;
        int beat = (int)MathF.Floor(_stride / HorseStride * 4);
        if (beat != _lastBeat && Speed > 2) HoofFell = true;
        _lastBeat = beat;
        _idle = Speed > 2 ? 0 : _idle + dt;

        // The lantern swings when the wagon starts, stops and bumps along.
        float accel = Speed > 0.5f ? -(speedNow - Speed) * 0.4f : 0;
        float bump = Speed > 2 && (int)(_roll / 9) % 3 == 0 ? MathF.Sin(_anim * 9) * 0.6f : 0;
        _swingVel += (-_swing * 30 - _swingVel * 2.2f + accel + bump) * dt;
        _swing = Math.Clamp(_swing + _swingVel * dt, -1.6f, 1.6f);

        // The merchant: on the seat, hopping down, walking over to the stall, and the same back again.
        float since = minutes - MerchantVisit.Arrives, until = MerchantVisit.Leaves - minutes;
        float onFoot = Parked ? Math.Min(since, until) : -1;
        var seat = SeatSpot;
        var prevKeeper = KeeperPos;
        Driving = onFoot < HopDown;
        if (Driving)
        {
            KeeperPos = seat;
            _hop = onFoot >= 0 ? onFoot / HopDown : 0;
        }
        else if (onFoot < HopDown + WalkOver)
        {
            float t = MathHelper.SmoothStep(0, 1, (onFoot - HopDown) / WalkOver);
            KeeperPos = Vector2.Lerp(FootOfSeat, StallSpot, t);
            _hop = 1;
        }
        else
        {
            KeeperPos = StallSpot;
            _hop = 1;
        }
        float walked = Vector2.Distance(prevKeeper, KeeperPos);
        _walking = !Driving && walked > 0.01f && walked < 8;
        _keeperLeft = _walking ? KeeperPos.X < prevKeeper.X : _keeperLeft;
        if (_walking) _steps += walked;
    }

    float _hop;
    bool _walking, _keeperLeft;
    const float HorseStride = 22; // pixels of road per full walk cycle

    /// <summary>Where the wheels run at this x: in the middle of the road, which winds up and down.</summary>
    float RoadY(float x)
    {
        float col = x / 16 - 0.5f;
        int c = (int)MathF.Floor(col);
        float f = col - c;
        float a = (_layout.RoadAt(c) + 1) * 16 + 4, b = (_layout.RoadAt(c + 1) + 1) * 16 + 4;
        return MathHelper.Lerp(a, b, MathHelper.SmoothStep(0, 1, f));
    }

    /// <summary>True when the farmer is close enough to talk to the merchant.</summary>
    public bool InReach(Vector2 p) => Parked && (Vector2.Distance(p, KeeperPos) < 26 || Vector2.Distance(p, WagonPos - new Vector2(0, 10)) < 30);

    /// <summary>The top of the wagon's chimney, for smoke while it is parked.</summary>
    public Vector2 ChimneyTop => new(Left(WagonPos) + Sprites.WagonPipe.X, WagonPos.Y - Sprites.WagonH + Sprites.WagonPipe.Y);

    /// <summary>The bottoms of the two wheels, for dust.</summary>
    public IEnumerable<Vector2> WheelFeet()
    {
        foreach (var w in Sprites.WagonWheels) yield return new Vector2(Left(WagonPos) + w.X, WagonPos.Y);
    }

    int HorseFrame()
    {
        if (Speed > 2 || (!Parked && Visible))
        {
            float cycle = _stride / HorseStride;
            int f = (int)MathF.Floor((cycle - MathF.Floor(cycle)) * Sprites.HorseWalkFrames);
            return Math.Clamp(f, 0, Sprites.HorseWalkFrames - 1);
        }
        // Standing: mostly still, now and then grazing a while, swishing at flies or tossing its head.
        float t = _idle;
        float loop = t % 26f;
        if (t > 3 && loop > 9 && loop < 17) return (int)(loop * 1.6f) % 2 == 0 ? Sprites.HorseGrazeA : Sprites.HorseGrazeB;
        if (loop > 4 && loop < 4.5f) return Sprites.HorseSwish;
        if (loop > 21 && loop < 21.4f) return Sprites.HorseToss;
        if (loop > 23.5f && loop < 24f) return Sprites.HorseSwish;
        return Sprites.HorseStand;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (!Visible) return;
        bool rolling = Speed > 2;
        float left = MathF.Round(Left(WagonPos) - cam.X), ground = MathF.Round(WagonPos.Y - cam.Y);
        int bob = rolling && (int)(_roll / 8) % 2 == 1 ? 1 : 0; // the body jolts a pixel on the springs
        var body = new Vector2(left, ground - Sprites.WagonH - bob);

        // Shadow under the wagon and horse.
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 2, (int)ground - 6, Sprites.WagonW + Sprites.HorseW + 6, 9), Color.Black * 0.3f);

        // The keeper behind the wagon is drawn by the stall below; the wagon, then its wheels.
        sb.Draw(Sprites.Wagon, body, Color.White);
        float spin = _roll / Sprites.WheelR / (MathF.PI / 16);
        int wheel = (((int)MathF.Floor(spin)) % 4 + 4) % 4;
        foreach (var w in Sprites.WagonWheels)
            sb.Draw(Sprites.WagonWheel, new Vector2(left + w.X - Sprites.WheelSize / 2, ground - Sprites.WagonH + w.Y - Sprites.WheelSize / 2),
                new Rectangle(wheel * Sprites.WheelSize, 0, Sprites.WheelSize, Sprites.WheelSize), Color.White);

        // The lantern swinging on its hook.
        var hook = body + new Vector2(Sprites.WagonHook.X, Sprites.WagonHook.Y);
        int sway = (int)MathF.Round(_swing);
        sb.Draw(Sprites.WagonLantern, new Vector2(hook.X - 2 + sway, hook.Y), Color.White);

        // The merchant on the seat, holding the reins out to the horse.
        var sheet = Sprites.FarmerSheet(_look);
        if (Driving)
        {
            var seat = new Vector2(left + Sprites.WagonSeat.X, ground - Sprites.WagonH + Sprites.WagonSeat.Y - bob);
            const float SitStill = 0.35f;
            if (_hop > SitStill)
            {
                // Up off the seat and down to the road in a little arc (or the same backwards, climbing up).
                float k = (_hop - SitStill) / (1 - SitStill);
                var foot = new Vector2(MathF.Round(FootOfSeat.X - cam.X), MathF.Round(FootOfSeat.Y - cam.Y));
                var at = Vector2.Lerp(seat + new Vector2(0, 1), foot, k);
                at.Y -= MathF.Sin(k * MathF.PI) * 7;
                int pose = k > 0.85f ? Sprites.PoseCrouch : k < 0.12f ? 0 : 1;
                sb.Draw(sheet, new Vector2(MathF.Round(at.X - 8), MathF.Round(at.Y - 25)), Sprites.FarmerFrame(3, pose), Color.White);
            }
            else
            {
                sb.Draw(sheet, new Vector2(MathF.Round(seat.X - 8), MathF.Round(seat.Y - 23)), Sprites.FarmerFrame(3, Sprites.PoseSit), Color.White);
                // Reins from the hands to the horse's collar, sagging a little.
                var hands = new Vector2(seat.X + 4, seat.Y - 6);
                var collar = new Vector2(left + Sprites.WagonW - 4 + 23, ground - Sprites.HorseH + 11);
                Reins(sb, hands, collar);
            }
        }

        // The horse in front, its hooves on the road.
        var horseAt = new Vector2(left + Sprites.WagonW - 4, ground - Sprites.HorseH);
        int hf = HorseFrame();
        sb.Draw(Sprites.Horse, horseAt, new Rectangle(hf * Sprites.HorseW, 0, Sprites.HorseW, Sprites.HorseH), Color.White);

        if (!Driving)
        {
            // The merchant on foot: walking between the seat and the stall, or keeping shop.
            var feet = new Vector2(MathF.Round(KeeperPos.X - cam.X), MathF.Round(KeeperPos.Y - cam.Y));
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 5), Color.Black * 0.3f);
            if (_walking)
            {
                int step = ((int)(_steps / 5)) % 4;
                int frame = step switch { 1 => 1, 3 => 2, _ => 0 };
                sb.Draw(sheet, new Vector2(feet.X - 8, feet.Y - 25), Sprites.FarmerFrame(_keeperLeft ? 2 : 3, frame), Color.White, 0, Vector2.Zero, 1,
                    _keeperLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }
            else
            {
                float idleBob = MathF.Round(MathF.Sin(_anim * 1.5f) * 0.5f);
                sb.Draw(sheet, new Vector2(feet.X - 8, feet.Y - 25 + idleBob), Sprites.FarmerFrame(0, 0), Color.White);
            }
        }
    }

    /// <summary>A sagging rein between two points, a pixel at a time.</summary>
    static void Reins(SpriteBatch sb, Vector2 a, Vector2 b)
    {
        int n = (int)Math.Max(2, Vector2.Distance(a, b));
        var col = new Color(58, 36, 24);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            var p = Vector2.Lerp(a, b, t);
            p.Y += MathF.Sin(t * MathF.PI) * 2.5f;
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 1, col);
        }
    }

    public void AddLights(Lights lights, Vector2 cam, float night)
    {
        if (!Visible || night < 0.05f) return;
        var lantern = new Vector2(Left(WagonPos) + Sprites.WagonHook.X + MathF.Round(_swing), WagonPos.Y - Sprites.WagonH + Sprites.WagonHook.Y + 4);
        lights.Add(lantern - cam, 64, new Color(255, 200, 120) * night, 0.6f * night);
    }
}
