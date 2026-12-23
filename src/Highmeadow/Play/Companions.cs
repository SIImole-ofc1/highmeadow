using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The little moon Baba Yaga gave away: it floats by its farmer's shoulder and trails a little behind when they
/// hurry. Put to bed, it sinks down into the bag.
/// </summary>
public sealed class LittleMoon : IActor
{
    Vector2 _at;
    float _ground, _t, _blink = 3;
    bool _placed;

    /// <summary>How far it has come out: 0 in its sling, 1 up and shining.</summary>
    public float Awake { get; private set; }

    /// <summary>How dark it is round about (the scene knows): its own light falls on it, so by night it's painted a bit deeper.</summary>
    public static float Night;

    /// <summary>Its middle, and the spot on the ground under it.</summary>
    public Vector2 Pos => _at;
    public Vector2 Under => new(_at.X, _ground);
    public float SortY => _ground + 0.6f;

    public void Update(float dt, Player p, bool shining)
    {
        _t += dt;
        _blink -= dt;
        if (_blink < -0.16f) _blink = 2.5f + _t * 5.3f % 4;
        Awake = Math.Clamp(Awake + (shining ? dt * 1.6f : -dt * 2.2f), 0, 1);
        float side = p.Dir == 2 ? 13 : -13;
        var bag = p.Pos + new Vector2(side * 0.4f, -9 - p.Z);
        var up = p.Pos + new Vector2(side + MathF.Sin(_t * 0.9f) * 2, -27 - p.Z + MathF.Sin(_t * 1.9f) * 2.2f);
        var want = Vector2.Lerp(bag, up, Awake * Awake * (3 - 2 * Awake));
        if (!_placed || Vector2.DistanceSquared(want, _at) > 160 * 160)
        {
            _at = want;
            _placed = true;
        }
        _at = Vector2.Lerp(_at, want, 1 - MathF.Exp(-dt * (Awake < 1 ? 11 : 5.5f)));
        _ground = p.Pos.Y;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        if (Awake <= 0.02f || Sprites.LittleMoon.Length < 3) return;
        var tex = Sprites.LittleMoon[_blink < 0 || Awake < 0.75f ? 1 : 0];
        var at = _at - cam;
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 14, (int)at.Y - 14, 28, 28), new Color(255, 240, 180, 0) * (0.3f * Awake * (1 - 0.6f * Night)));
        sb.Draw(tex, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), null, Color.Lerp(Color.White, new Color(178, 160, 128), Math.Clamp(Night, 0, 1)), MathF.Sin(_t * 1.3f) * 0.12f, new Vector2(tex.Width / 2f, tex.Height / 2f),
            0.45f + 0.55f * Awake, SpriteEffects.None, 0);
    }
}

/// <summary>
/// The young badger who comes when he's whistled for. He trots along behind his farmer, sits down when they stop, and
/// when he smells something good he runs to the place and digs. Where he can't get through, or when he's been left
/// behind, he goes under and comes up again close by: he's a badger.
/// </summary>
public sealed class Badger : IActor
{
    enum Doing { Follow, ToSpot, Sniff, Dig, Under, Home }

    readonly Bounce _bounce = new(77);
    readonly Random _rng = new(4711);
    Doing _doing = Doing.Follow;
    Physics.Footing _foot;
    Vector2 _spot;
    float _t, _anim, _still, _stuck, _nose = 14, _depth;
    bool _left, _moving, _homewards;

    public Vector2 Pos;
    public float SortY => Pos.Y;

    /// <summary>He's gone home, out of sight: the scene can forget about him.</summary>
    public bool Gone { get; private set; }

    /// <summary>The spot he has just finished digging at, for this one frame.</summary>
    public Point? Dug { get; private set; }

    /// <summary>Earth is flying: for the dust and the sound.</summary>
    public bool Digging => _doing == Doing.Dig;
    /// <summary>He went under or came up on this frame.</summary>
    public bool Burrowed { get; private set; }
    /// <summary>He has just caught the smell of something.</summary>
    public bool Sniffed { get; private set; }
    public bool FacesLeft => _left;
    public bool Hidden => _depth > 0.95f;

    static Point TileOf(Vector2 p) => new((int)MathF.Floor(p.X / World.Tile), (int)MathF.Floor(p.Y / World.Tile));

    /// <summary>He comes up out of the ground beside his farmer.</summary>
    public Badger(World w, Vector2 near)
    {
        Pos = Beside(w, near);
        _depth = 1;
        _doing = Doing.Under;
        _foot = Physics.Footing.At(w, Pos.X, Pos.Y);
    }

    /// <summary>He's needn't dig today any more (or nobody wants him to just now): the nose rests a while.</summary>
    public void Rest(float seconds) => _nose = Math.Max(_nose, seconds);

    /// <summary>For the dev views and the tests: he smells something right away.</summary>
    public void SmellNow() => _nose = 0;

    public void GoHome() => _homewards = true;

    static bool Open(World w, int x, int y) => w.InBounds(x, y) && !w.IsSolid(x, y) && w.GroundAt(x, y) is not (Ground.Water or Ground.Cliff or Ground.Backdrop) && w.BuildingAt(x, y) == null;

    static Vector2 Beside(World w, Vector2 near)
    {
        var t = TileOf(near);
        foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (-1, 1), (1, 1), (0, 1), (-2, 0), (2, 0), (0, -1), (0, 2) })
            if (Open(w, t.X + dx, t.Y + dy)) return new Vector2((t.X + dx) * World.Tile + 8, (t.Y + dy) * World.Tile + 11);
        return near;
    }

    /// <summary>Somewhere near the farmer where a badger might dig: bare grass or gravel, nothing growing on it.</summary>
    Vector2? PickSpot(World w, Vector2 farmer)
    {
        var t = TileOf(farmer);
        for (int i = 0; i < 24; i++)
        {
            int x = t.X + _rng.Next(-5, 6), y = t.Y + _rng.Next(-3, 4);
            if (Math.Abs(x - t.X) + Math.Abs(y - t.Y) < 2 || !Open(w, x, y)) continue;
            if (w.GroundAt(x, y) is Ground.Grass or Ground.Sand && w.ObjectAt(x, y).IsEmpty && w.CropAt(x, y) == null) return new Vector2(x * World.Tile + 8, y * World.Tile + 11);
        }
        return null;
    }

    void Go(World w, Vector2 to, float speed, float dt)
    {
        var d = to - Pos;
        if (d.LengthSquared() < 1) { _moving = false; return; }
        d.Normalize();
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X * speed * dt, d.Y * speed * dt, ref _foot);
        _moving = true;
        _anim += dt * speed / 48f;
        if (MathF.Abs(d.X) > 0.15f) _left = d.X < 0;
        _stuck = Vector2.Distance(before, Pos) < speed * dt * 0.3f ? _stuck + dt : Math.Max(0, _stuck - dt * 2);
    }

    public void Update(float dt, World w, Vector2 farmer, bool mayDig)
    {
        Dug = null;
        Burrowed = Sniffed = _moving = false;
        _t += dt;
        float away = Vector2.Distance(Pos, farmer);
        if (_homewards && _doing is not (Doing.Under or Doing.Home)) { _doing = Doing.Home; _t = 0; Burrowed = true; }
        // Left behind (a waystone, a broom, a river): down he goes, and up again beside the farmer.
        else if (_doing is not (Doing.Under or Doing.Home) && (away > 190 || _stuck > 0.9f)) { _doing = Doing.Under; _t = 0; _depth = 0; Burrowed = true; }

        switch (_doing)
        {
            case Doing.Home:
                _depth = Math.Min(1, _depth + dt * 3);
                if (_depth >= 1) Gone = true;
                return;
            case Doing.Under:
                if (_t < 0.5f) { _depth = Math.Min(1, _depth + dt * 4); return; }
                if (_t < 0.9f)
                {
                    // Up beside the farmer, wherever they've got to by now.
                    _depth = 1;
                    Pos = Beside(w, farmer);
                    _foot = Physics.Footing.At(w, Pos.X, Pos.Y);
                    _left = farmer.X < Pos.X;
                    _stuck = 0;
                    return;
                }
                if (_depth >= 1) { Burrowed = true; _bounce.Kick(2.5f); }
                _depth -= dt * 5;
                if (_depth <= 0) { _depth = 0; _doing = Doing.Follow; _t = 0; }
                return;
            case Doing.ToSpot:
                Go(w, _spot, 92, dt);
                if (Vector2.Distance(Pos, _spot) < 4) { _doing = Doing.Sniff; _t = 0; }
                else if (_t > 5) _doing = Doing.Follow;
                return;
            case Doing.Sniff:
                if (_t > 0.8f) { _doing = Doing.Dig; _t = 0; }
                return;
            case Doing.Dig:
                if (_t < 1.7f) return;
                Dug = TileOf(Pos);
                _bounce.Kick(2);
                _doing = Doing.Follow;
                _nose = 24 + (float)_rng.NextDouble() * 22;
                return;
        }

        if (mayDig) _nose -= dt;
        if (_nose <= 0)
        {
            _nose = 6;
            if (away < 90 && PickSpot(w, farmer) is { } spot)
            {
                _spot = spot;
                _doing = Doing.ToSpot;
                _t = 0;
                Sniffed = true;
                _bounce.Kick(1.6f);
                return;
            }
        }
        // Along behind: a trot when he has to catch up, a waddle otherwise, and sitting down when nothing's going on.
        if (away > (_still > 0.6f ? 34 : 21))
        {
            _still = 0;
            Go(w, farmer + new Vector2(farmer.X > Pos.X ? -14 : 14, 3), away > 70 ? 128 : away > 40 ? 88 : 56, dt);
        }
        else
        {
            _still += dt;
            _stuck = 0;
            if (_still is > 0.2f and < 0.3f) _left = farmer.X < Pos.X;
        }
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var frames = Sprites.Badger;
        if (frames.Length == 0 || Hidden) return;
        int f = _doing switch
        {
            Doing.Dig => 4 + (int)(_t * 11) % 2,
            Doing.Sniff => (int)(_t * 6) % 2 == 0 ? 6 : 0,
            _ => _moving ? 1 + (int)(_anim * 8) % 2 : _still > 1.4f ? 3 : 0,
        };
        var tex = frames[f];
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        if (_depth < 0.5f)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 9, (int)feet.Y - 3, 18, 6), Color.Black * 0.32f);
            Sun.Smudge(sb, feet, 14, 10, 1);
        }
        _bounce.Step(Pos);
        // Going under, he's cut off at the ground a row at a time.
        int cut = (int)(tex.Height * _depth);
        _bounce.Draw(sb, tex, feet + new Vector2(0, 1), new Rectangle(0, 0, tex.Width, Math.Max(1, tex.Height - cut)), new Vector2(tex.Width / 2f, tex.Height - cut),
            Color.White, _left ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        if (_depth > 0) sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 8, (int)feet.Y - 3, 16, 6), Hex(0x4E3220) * 0.8f);
    }
}
