using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>The farmer: walking, running, jumping, climbing stairs, and swinging tools.</summary>
public sealed class Player : IActor
{
    public const float Speed = 80f;
    public const float RunSpeed = 124f;
    public const float SwingDuration = 0.3f;
    const float JumpSpeed = 132f, Gravity = 560f;

    public Vector2 Pos;
    public int Dir; // 0 down, 1 up, 2 left, 3 right
    public bool Moving { get; private set; }
    public float SwingTimer { get; private set; }

    /// <summary>Height above the ground while jumping, in pixels.</summary>
    public float Z { get; private set; }
    float _vz;

    /// <summary>The height level the farmer stands on, and the stairs they are on.</summary>
    public Physics.Footing Foot;
    bool _footStale = true;

    string? _swingItem;
    ToolType _swingTool;
    float _anim;
    float _stepTimer;

    public bool Busy => SwingTimer > 0;
    public bool InAir => Z > 0 || _vz > 0;
    public Point Tile => new((int)MathF.Floor(Pos.X / World.Tile), (int)MathF.Floor(Pos.Y / World.Tile));
    public Point Facing => Tile + DirOffset(Dir);

    public static Point DirOffset(int d) => d switch
    {
        0 => new Point(0, 1),
        1 => new Point(0, -1),
        2 => new Point(-1, 0),
        _ => new Point(1, 0),
    };

    public void PlaceAt(int tx, int ty, int dir = 0)
    {
        Pos = new Vector2(tx * World.Tile + 8, ty * World.Tile + 10);
        Dir = dir;
        SwingTimer = 0;
        Moving = false;
        Z = _vz = 0;
        _footStale = true;
    }

    /// <summary>Puts the farmer at an exact spot, such as where a save left them.</summary>
    public void PlaceAtPixel(Vector2 p, int dir = 0)
    {
        Pos = p;
        Dir = dir;
        SwingTimer = 0;
        Moving = false;
        Z = _vz = 0;
        _footStale = true;
    }

    /// <summary>Moves the farmer by a push (a slime's bump), respecting walls and ledges.</summary>
    public void Push(World w, Vector2 d)
    {
        if (_footStale)
        {
            Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
            _footStale = false;
        }
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X, d.Y, ref Foot);
    }

    public void FaceTile(Point t)
    {
        var d = t - Tile;
        if (d == Point.Zero) return;
        if (Math.Abs(d.X) >= Math.Abs(d.Y)) Dir = d.X < 0 ? 2 : 3;
        else Dir = d.Y < 0 ? 1 : 0;
    }

    /// <summary>Starts a jump. Returns false if the farmer is already in the air or busy.</summary>
    public bool Jump()
    {
        if (InAir || Busy) return false;
        _vz = JumpSpeed;
        return true;
    }

    public void Update(float dt, Vector2 move, bool run, World w, Action<Ground> onStep, Action? onLand = null)
    {
        if (_footStale)
        {
            Foot = Physics.Footing.At(w, Pos.X, Pos.Y);
            _footStale = false;
        }

        if (InAir)
        {
            _vz -= Gravity * dt;
            Z += _vz * dt;
            if (Z <= 0)
            {
                Z = 0;
                _vz = 0;
                onLand?.Invoke();
            }
        }

        if (SwingTimer > 0)
        {
            SwingTimer = Math.Max(0, SwingTimer - dt);
            Moving = false;
            return;
        }
        if (move.LengthSquared() < 0.01f)
        {
            Moving = false;
            _anim = 0;
            _stepTimer = 0.1f;
            return;
        }
        if (Math.Abs(move.X) > Math.Abs(move.Y) + 0.01f) Dir = move.X < 0 ? 2 : 3;
        else if (Math.Abs(move.Y) > 0.01f) Dir = move.Y < 0 ? 1 : 0;

        float speed = run ? RunSpeed : Speed;
        var d = move * speed * dt;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X, d.Y, ref Foot);
        Moving = true;
        _anim += dt * (run ? 1.45f : 1f);
        _stepTimer -= dt * (run ? 1.45f : 1f);
        if (_stepTimer <= 0 && !InAir)
        {
            _stepTimer = 0.3f;
            onStep(w.GroundAt(Tile.X, Tile.Y));
        }
    }

    public void StartSwing(string itemId, ToolType tool)
    {
        _swingItem = itemId;
        _swingTool = tool;
        SwingTimer = SwingDuration;
    }

    /// <summary>Starts a sword swing: the same arc as a tool, a little quicker.</summary>
    public void StartSlash(string itemId)
    {
        _swingItem = itemId;
        _swingTool = ToolType.Sword;
        SwingTimer = SwingDuration * 0.8f;
    }

    int Frame
    {
        get
        {
            if (InAir) return 1;
            if (!Moving) return 0;
            return ((int)(_anim * 7.5f) % 4) switch { 0 => 1, 2 => 2, _ => 0 };
        }
    }

    public Rectangle Bounds => new((int)Pos.X - 7, (int)(Pos.Y - Z) - 24, 14, 26);

    /// <summary>How the farmer looks: set from the save.</summary>
    public Appearance Look = new();

    public float SortY => Pos.Y;

    public void Draw(SpriteBatch sb, Vector2 cam) => Draw(sb, cam, Look);

    public void Draw(SpriteBatch sb, Vector2 cam, Appearance look)
    {
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        // The shadow stays on the ground and shrinks while jumping.
        float shrink = Math.Clamp(Z / 40f, 0, 0.45f);
        int sw = (int)(12 * (1 - shrink)), sh = Math.Max(3, (int)(6 * (1 - shrink)));
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - sw / 2, (int)feet.Y - 2, sw, sh), Color.Black * (0.35f - shrink * 0.3f));

        var at = new Vector2(feet.X - 8, feet.Y - 25 - MathF.Round(Z));
        bool swinging = SwingTimer > 0 && _swingItem != null;
        string? tool = swinging ? _swingItem : Holding;
        var kind = swinging ? _swingTool : ToolType.FishingRod;
        float e = swinging ? SwingProgress : 1;
        if (tool != null && Dir == 1) DrawTool(sb, cam, tool, kind, e);
        var src = Sprites.FarmerFrame(Dir, Frame);
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var tint = HurtFlash > 0 && (int)(HurtFlash * 16) % 2 == 0 ? new Color(255, 150, 150) : Color.White;
        sb.Draw(Sprites.FarmerSheet(look), at, src, tint, 0, Vector2.Zero, 1, fx, 0);
        if (tool != null && Dir != 1) DrawTool(sb, cam, tool, kind, e);
    }

    /// <summary>The rod held out while waiting for a bite, or null.</summary>
    public string? Holding;

    /// <summary>Time left of the red flash after being bumped by a slime.</summary>
    public float HurtFlash;

    float SwingProgress
    {
        get
        {
            float total = _swingTool == ToolType.Sword ? SwingDuration * 0.8f : SwingDuration;
            float p = 1 - SwingTimer / total;
            return 1 - (1 - p) * (1 - p); // ease out
        }
    }

    /// <summary>Where the tool is held and how it is turned, for a swing that is e (0..1) of the way through.</summary>
    (Vector2 Hand, float Deg, SpriteEffects Fx) ToolPose(ToolType tool, float e)
    {
        bool can = tool == ToolType.WateringCan;
        bool rod = tool == ToolType.FishingRod;
        Vector2 hand;
        float deg;
        var fx = SpriteEffects.None;
        switch (Dir)
        {
            case 3:
                hand = new Vector2(5, -10);
                deg = can ? 20 + e * 25 : rod ? MathHelper.Lerp(-80, 30, e) : MathHelper.Lerp(-70, 70, e);
                break;
            case 2:
                hand = new Vector2(-5, -10);
                fx = SpriteEffects.FlipHorizontally;
                deg = can ? -20 - e * 25 : rod ? MathHelper.Lerp(80, -30, e) : MathHelper.Lerp(70, -70, e);
                break;
            case 0:
                hand = new Vector2(4, -9);
                deg = can ? 60 + e * 20 : rod ? MathHelper.Lerp(-60, 150, e) : MathHelper.Lerp(-40, 135, e);
                break;
            default:
                hand = new Vector2(3, -15);
                deg = can ? -20 : rod ? MathHelper.Lerp(60, -20, e) : MathHelper.Lerp(50, -60, e);
                break;
        }
        if (tool is ToolType.Scythe or ToolType.Sword) deg *= 1.2f;
        return (hand, deg, fx);
    }

    /// <summary>The tip of the fishing rod held out, in world pixels: where the line starts.</summary>
    public Vector2 RodTip
    {
        get
        {
            var (hand, deg, fx) = ToolPose(ToolType.FishingRod, 1);
            var tip = fx == SpriteEffects.None ? new Vector2(11, -12) : new Vector2(-11, -12);
            float r = MathHelper.ToRadians(deg);
            var turned = new Vector2(tip.X * MathF.Cos(r) - tip.Y * MathF.Sin(r), tip.X * MathF.Sin(r) + tip.Y * MathF.Cos(r));
            return Pos + hand + turned - new Vector2(0, Z);
        }
    }

    void DrawTool(SpriteBatch sb, Vector2 cam, string item, ToolType tool, float e)
    {
        var (hand, deg, fx) = ToolPose(tool, e);
        var origin = fx == SpriteEffects.None ? new Vector2(3, 13) : new Vector2(12, 13);
        var pos = Pos - cam + hand - new Vector2(0, Z);
        sb.Draw(Sprites.Icon(item), new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)), null, Color.White,
            MathHelper.ToRadians(deg), origin, 1, fx, 0);
    }
}

/// <summary>Pebble, a friendly mountain goat who wanders the meadow.</summary>
public sealed class Goat : IActor
{
    public float SortY => Pos.Y;

    public Vector2 Pos;
    Vector2 _target;
    float _wait = 2;
    float _anim;
    bool _faceLeft;
    bool _moving;
    float _bleatCooldown;
    readonly Random _rng = new(17);
    public TileRect Area = new(74, 8, 12, 8);

    public void PlaceAt(int tx, int ty)
    {
        Pos = new Vector2(tx * 16 + 8, ty * 16 + 10);
        _target = Pos;
        _wait = 1;
    }

    public bool Near(Point tile) => Vector2.Distance(Pos, new Vector2(tile.X * 16 + 8, tile.Y * 16 + 8)) < 15;

    public void Update(float dt, World w, Action? bleat)
    {
        _bleatCooldown -= dt;
        if (_wait > 0)
        {
            _wait -= dt;
            _moving = false;
            if (_wait <= 0) PickTarget(w);
            return;
        }
        var d = _target - Pos;
        if (d.Length() < 2)
        {
            _wait = 2 + (float)_rng.NextDouble() * 5;
            if (_rng.NextDouble() < 0.12 && _bleatCooldown <= 0)
            {
                bleat?.Invoke();
                _bleatCooldown = 20;
            }
            return;
        }
        d.Normalize();
        var step = d * 16 * dt;
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, step.X, step.Y);
        if (Vector2.Distance(before, Pos) < 0.01f) _wait = 0.5f;
        _faceLeft = d.X < 0;
        _moving = true;
        _anim += dt;
    }

    void PickTarget(World w)
    {
        for (int i = 0; i < 20; i++)
        {
            int tx = Area.X + _rng.Next(Area.W), ty = Area.Y + _rng.Next(Area.H);
            if (!w.CanStand(tx, ty, 0) || w.GroundAt(tx, ty) is Ground.Tilled or Ground.Stairs) continue;
            var t = new Vector2(tx * 16 + 8, ty * 16 + 10);
            if (Vector2.Distance(t, Pos) > 90) continue;
            _target = t;
            return;
        }
        _wait = 1;
    }

    public void Stop() => _wait = Math.Max(_wait, 2.5f);

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        int frame = _moving ? (int)(_anim * 6) % 2 : 0;
        var at = new Vector2(MathF.Round(Pos.X - 10 - cam.X), MathF.Round(Pos.Y - 14 - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X + 3, (int)at.Y + 11, 15, 6), Color.Black * 0.3f);
        sb.Draw(Sprites.Goat, at, new Rectangle(frame * 20, 0, 20, 16), Color.White, 0, Vector2.Zero, 1,
            _faceLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
