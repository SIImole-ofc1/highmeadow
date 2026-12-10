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

/// <summary>The travelling merchant: drives in along the road, parks by the meadow, and leaves at dusk.</summary>
public sealed class MerchantActor : IActor
{
    readonly MerchantVisit _visit;
    readonly WorldLayout _layout;
    readonly Appearance _look;
    float _anim;
    public Vector2 WagonPos { get; private set; }
    public Vector2 KeeperPos { get; private set; }
    public bool Parked { get; private set; }
    public bool Visible { get; private set; }
    bool _facingLeft;

    public MerchantActor(MerchantVisit visit, WorldLayout layout)
    {
        _visit = visit;
        _layout = layout;
        _look = Appearance.Random(new Random(visit.LookSeed));
    }

    public string Name => _visit.Name;
    public float SortY => WagonPos.Y;

    /// <summary>Works out where the wagon is from the time of day.</summary>
    public void Update(float dt, int minutes)
    {
        _anim += dt;
        var stop = new Vector2(_layout.MerchantStopX * 16 + 8, (_layout.MerchantStopY + 1) * 16 + 4);
        float arriveStart = MerchantVisit.Arrives - 60, leaveEnd = MerchantVisit.Leaves + 60;
        Visible = minutes >= arriveStart && minutes < leaveEnd;
        Parked = minutes >= MerchantVisit.Arrives && minutes < MerchantVisit.Leaves;
        // The wagon comes along the road from far to the west and goes on to the east.
        float startX = stop.X - 70 * 16, endX = stop.X + 70 * 16;
        if (minutes < MerchantVisit.Arrives)
        {
            float t = (minutes - arriveStart) / 60f;
            WagonPos = new Vector2(MathHelper.Lerp(startX, stop.X, MathHelper.SmoothStep(0, 1, t)), stop.Y);
            _facingLeft = false;
        }
        else if (minutes >= MerchantVisit.Leaves)
        {
            float t = (minutes - MerchantVisit.Leaves) / 60f;
            WagonPos = new Vector2(MathHelper.Lerp(stop.X, endX, MathHelper.SmoothStep(0, 1, t)), stop.Y);
            _facingLeft = false;
        }
        else WagonPos = stop;
        if (!Parked) WagonPos = new Vector2(WagonPos.X, RoadY(WagonPos.X));
        KeeperPos = WagonPos + new Vector2(-34, -6);
    }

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

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (!Visible) return;
        bool moving = !Parked;
        int frame = moving ? (int)(_anim * 6) % 2 : 0;
        var fx = _facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        // The wagon, with the horse in front of it.
        var wagonAt = new Vector2(MathF.Round(WagonPos.X - Sprites.WagonW / 2f - cam.X), MathF.Round(WagonPos.Y - Sprites.WagonH - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)wagonAt.X - 2, (int)(WagonPos.Y - cam.Y) - 6, Sprites.WagonW + 40, 9), Color.Black * 0.3f);
        sb.Draw(Sprites.Wagon, wagonAt, new Rectangle(frame * Sprites.WagonW, 0, Sprites.WagonW, Sprites.WagonH), Color.White, 0, Vector2.Zero, 1, fx, 0);
        var horseAt = new Vector2(wagonAt.X + Sprites.WagonW - 4, MathF.Round(WagonPos.Y - Sprites.HorseH - cam.Y));
        int horseFrame = moving ? frame : ((int)(_anim * 0.7f) % 5 == 0 ? 1 : 0);
        sb.Draw(Sprites.Horse, horseAt, new Rectangle(horseFrame * Sprites.HorseW, 0, Sprites.HorseW, Sprites.HorseH), Color.White, 0, Vector2.Zero, 1, fx, 0);

        if (Parked)
        {
            // The merchant stands beside the wagon.
            var feet = new Vector2(MathF.Round(KeeperPos.X - cam.X), MathF.Round(KeeperPos.Y - cam.Y));
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 5), Color.Black * 0.3f);
            float bob = MathF.Round(MathF.Sin(_anim * 1.5f) * 0.5f);
            sb.Draw(Sprites.FarmerSheet(_look), new Vector2(feet.X - 8, feet.Y - 25 + bob), Sprites.FarmerFrame(0, 0), Color.White);
        }
    }

    public void AddLights(Lights lights, Vector2 cam, float night)
    {
        if (!Visible || night < 0.05f) return;
        var lantern = WagonPos + new Vector2(Sprites.WagonW / 2f - 4, -Sprites.WagonH + 17);
        lights.Add(lantern - cam, 64, new Color(255, 200, 120) * night, 0.6f * night);
    }
}
