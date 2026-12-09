using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>The farmer: walking, facing, and swinging tools.</summary>
public sealed class Player
{
    public const float Speed = 78f;
    public const float SwingDuration = 0.3f;

    public Vector2 Pos;
    public int Dir; // 0 down, 1 up, 2 left, 3 right
    public bool Moving { get; private set; }
    public float SwingTimer { get; private set; }
    string? _swingItem;
    ToolType _swingTool;
    float _anim;
    float _stepTimer;

    public bool Busy => SwingTimer > 0;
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
    }

    public void FaceTile(Point t)
    {
        var d = t - Tile;
        if (d == Point.Zero) return;
        if (Math.Abs(d.X) >= Math.Abs(d.Y)) Dir = d.X < 0 ? 2 : 3;
        else Dir = d.Y < 0 ? 1 : 0;
    }

    public void Update(float dt, Vector2 move, World w, Action<Ground> onStep)
    {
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

        var d = move * Speed * dt;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X, d.Y);
        Moving = true;
        _anim += dt;
        _stepTimer -= dt;
        if (_stepTimer <= 0)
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

    int Frame
    {
        get
        {
            if (!Moving) return 0;
            return ((int)(_anim * 7.5f) % 4) switch { 0 => 1, 2 => 2, _ => 0 };
        }
    }

    public Rectangle Bounds => new((int)Pos.X - 7, (int)Pos.Y - 22, 14, 24);

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var at = new Vector2(MathF.Round(Pos.X - 8 - cam.X), MathF.Round(Pos.Y - 21 - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X + 2, (int)at.Y + 19, 12, 6), Color.Black * 0.35f);

        bool swinging = SwingTimer > 0 && _swingItem != null;
        if (swinging && Dir == 1) DrawTool(sb, cam);
        var src = Sprites.FarmerFrame(Dir, Frame);
        var fx = Dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        sb.Draw(Sprites.Farmer, at, src, Color.White, 0, Vector2.Zero, 1, fx, 0);
        if (swinging && Dir != 1) DrawTool(sb, cam);
    }

    void DrawTool(SpriteBatch sb, Vector2 cam)
    {
        float p = 1 - SwingTimer / SwingDuration;
        float e = 1 - (1 - p) * (1 - p); // ease out
        float deg;
        Vector2 hand;
        var fx = SpriteEffects.None;
        bool can = _swingTool == ToolType.WateringCan;
        switch (Dir)
        {
            case 3:
                hand = new Vector2(5, -8);
                deg = can ? 20 + e * 25 : MathHelper.Lerp(-70, 70, e);
                break;
            case 2:
                hand = new Vector2(-5, -8);
                fx = SpriteEffects.FlipHorizontally;
                deg = can ? -20 - e * 25 : MathHelper.Lerp(70, -70, e);
                break;
            case 0:
                hand = new Vector2(4, -7);
                deg = can ? 60 + e * 20 : MathHelper.Lerp(-40, 135, e);
                break;
            default:
                hand = new Vector2(3, -13);
                deg = can ? -20 : MathHelper.Lerp(50, -60, e);
                break;
        }
        if (_swingTool == ToolType.Scythe) deg *= 1.2f;
        var origin = fx == SpriteEffects.None ? new Vector2(3, 13) : new Vector2(12, 13);
        var pos = Pos - cam + hand;
        sb.Draw(Sprites.Icon(_swingItem!), new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)), null, Color.White,
            MathHelper.ToRadians(deg), origin, 1, fx, 0);
    }
}

/// <summary>Pebble, a friendly mountain goat who wanders the meadow.</summary>
public sealed class Goat
{
    public Vector2 Pos;
    Vector2 _target;
    float _wait = 2;
    float _anim;
    bool _faceLeft;
    bool _moving;
    float _bleatCooldown;
    readonly Random _rng = new(17);
    public TileRect Area = new(3, 24, 60, 7);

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
            if (w.IsSolid(tx, ty)) continue;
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
