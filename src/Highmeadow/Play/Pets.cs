using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// A cat or dog out and about. At its farmer's heels it trots along, sits down when they stop, and lies down when they stay;
/// at home it potters about the door. One that's been left behind has always just come round the corner.
/// </summary>
public sealed class PetActor : IActor
{
    readonly Random _rng;
    readonly Bounce _bounce;
    int _place;
    Physics.Footing _foot;
    Vector2 _goal;
    float _t, _anim, _still, _stuck, _wait, _fade = 1, _wag, _nap;
    bool _left, _moving, _run, _fresh = true;

    public readonly string Breed;
    /// <summary>Whose it is, if it's this farmer's own.</summary>
    public readonly Pet? Data;
    public Vector2 Pos;
    public float SortY => Pos.Y;
    public bool Cat => Pets.Of(Breed).Kind == PetKind.Cat;
    /// <summary>It has just barked or miaowed.</summary>
    public bool Spoke { get; private set; }

    public PetActor(string breed, World w, Vector2 near, int place, Pet? data = null)
    {
        (Breed, Data, _place) = (breed, data, place);
        _rng = new Random(breed.Length * 977 + place * 131 + (data?.Id ?? 0));
        _bounce = new Bounce(breed.Length * 7 + place);
        Put(w, near);
        _nap = 9 + (float)_rng.NextDouble() * 9;
    }

    static bool Open(World w, int x, int y) => w.InBounds(x, y) && !w.IsSolid(x, y) && w.GroundAt(x, y) is not (Ground.Water or Ground.Cliff or Ground.Backdrop) && w.BuildingAt(x, y) == null;

    void Put(World w, Vector2 near)
    {
        int tx = (int)MathF.Floor(near.X / World.Tile), ty = (int)MathF.Floor(near.Y / World.Tile);
        Pos = near;
        var spots = new[] { (-1, 0), (1, 0), (0, 1), (-1, 1), (1, 1), (-2, 0), (2, 0), (0, -1), (0, 2) };
        for (int i = 0; i < spots.Length; i++)
        {
            var (dx, dy) = spots[(i + _place) % spots.Length];
            if (!Open(w, tx + dx, ty + dy)) continue;
            Pos = new Vector2((tx + dx) * World.Tile + 8, (ty + dy) * World.Tile + 11);
            break;
        }
        _foot = Physics.Footing.At(w, Pos.X, Pos.Y);
        _goal = Pos;
        _fade = 0;
        _stuck = 0;
    }

    public bool Near(Vector2 at, float reach) => Vector2.Distance(at, Pos - new Vector2(0, 4)) < reach;

    /// <summary>A hand on its head.</summary>
    public void Stroked(Vector2 by)
    {
        _bounce.Kick(2.4f);
        _wag = 2.5f;
        _still = Math.Max(_still, 1.5f);
        _wait = 3;
        _left = by.X < Pos.X;
    }

    void Go(World w, Vector2 to, float speed, float dt)
    {
        var d = to - Pos;
        if (d.LengthSquared() < 2) return;
        d.Normalize();
        var before = Pos;
        (Pos.X, Pos.Y) = Physics.Move(w, Pos.X, Pos.Y, d.X * speed * dt, d.Y * speed * dt, ref _foot);
        _moving = true;
        _run = speed > 90;
        _anim += dt * speed / 30f;
        if (MathF.Abs(d.X) > 0.15f) _left = d.X < 0;
        _stuck = Vector2.Distance(before, Pos) < speed * dt * 0.3f ? _stuck + dt : Math.Max(0, _stuck - dt * 2);
    }

    /// <summary>One frame at somebody's heels, as the first, second or third of them.</summary>
    public void Follow(float dt, World w, Vector2 farmer, float pace, int place)
    {
        Tick(dt);
        _place = place;
        float away = Vector2.Distance(Pos, farmer);
        if (_fresh || away > 230 || _stuck > 1.2f && away > 40)
        {
            _fresh = false;
            Put(w, farmer);
            return;
        }
        // Each has a place of its own behind the farmer, so three of them don't walk in one another.
        float side = farmer.X > Pos.X ? -1 : 1;
        var heel = farmer + new Vector2(side * (15 + _place * 9), 2 + (_place % 2 == 0 ? _place * 3 : -5));
        if (away > (_still > 0.6f ? 38 : 24) + _place * 9)
        {
            _still = 0;
            Go(w, heel, Math.Max(away > 80 ? 150 : away > 44 ? 100 : 62, Math.Min(pace * 1.05f, 250)), dt);
        }
        else Rest(dt, farmer);
    }

    /// <summary>One frame at home, about the door.</summary>
    public void Potter(float dt, World w, Vector2 home, bool night)
    {
        Tick(dt);
        _fresh = false;
        if (Vector2.Distance(Pos, _goal) > 5 && _stuck < 0.5f)
        {
            _still = 0;
            Go(w, _goal, 34, dt);
            return;
        }
        _stuck = 0;
        Rest(dt, null);
        _wait -= dt;
        if (_wait > 0 || night) return;
        _wait = 4 + (float)_rng.NextDouble() * 16;
        for (int i = 0; i < 12; i++)
        {
            int x = (int)MathF.Floor(home.X / World.Tile) + _rng.Next(-5, 6), y = (int)MathF.Floor(home.Y / World.Tile) + _rng.Next(0, 4);
            if (!Open(w, x, y) || w.CropAt(x, y) != null) continue;
            _goal = new Vector2(x * World.Tile + 8, y * World.Tile + 10);
            break;
        }
    }

    void Tick(float dt)
    {
        _t += dt;
        _moving = Spoke = false;
        _fade = Math.Min(1, _fade + dt * 4);
        _wag = Math.Max(0, _wag - dt);
    }

    void Rest(float dt, Vector2? farmer)
    {
        float was = _still;
        _still += dt;
        _stuck = 0;
        if (farmer is { } f && _still is > 0.2f and < 0.3f) _left = f.X < Pos.X;
        // Something to say, now and then, while there's nothing going on.
        if (was < 2.6f && _still >= 2.6f && _rng.Next(4) == 0) Spoke = true;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var sheet = Sprites.PetSheet(Breed);
        bool over = (int)(_t * (_wag > 0 ? 9 : Cat ? 1.1f : 4)) % 2 == 1;
        int f = _moving ? Sprites.PetWalk + (int)(_anim * (_run ? 1.6f : 2.2f)) % 4
            : _still > _nap && _wag <= 0 ? Sprites.PetSleep + (int)(_t * 0.8f) % 2
            : _still > 1.3f ? Sprites.PetSit + (over ? 1 : 0)
            : over ? 1 : 0;
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        int wide = Sprites.PetLength(Breed);
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - wide / 2 - 1, (int)feet.Y - 3, wide + 2, 6), Color.Black * (0.32f * _fade));
        Sun.Smudge(sb, feet, wide - 3, 11, _fade);
        float hop = _moving && _run ? MathF.Abs(MathF.Sin(_anim * 2.5f)) * 1.6f : 0;
        _bounce.Step(Pos);
        _bounce.Draw(sb, sheet, feet + new Vector2(0, 2 - MathF.Round(hop)), Sprites.PetFrame(f), new Vector2(_left ? Sprites.PetW - 15 : 15, Sprites.PetGround + 1), Color.White * _fade, _left ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }
}

/// <summary>
/// A horse without anybody on it: it stands where it was left and eats, and when it's whistled for it comes at a gallop from
/// out of sight and stops beside its farmer.
/// </summary>
public sealed class HorseActor : IActor
{
    Vector2 _to;
    float _t, _hoof, _fade = 1;
    bool _left, _coming;
    readonly float _mood;

    public string Coat;
    public string? Barding;
    public Vector2 Pos;
    public float SortY => Pos.Y;
    public bool Coming => _coming;
    public bool FacesLeft => _left;
    /// <summary>Where it's on its way to, or where it stands.</summary>
    public Vector2 Goal => _coming ? _to : Pos;
    /// <summary>A hoof came down on this frame.</summary>
    public bool Hoofbeat { get; private set; }

    public HorseActor(string coat, string? barding, Vector2 at, bool left)
    {
        (Coat, Barding, Pos, _left) = (coat, barding, at, left);
        _mood = at.X * 0.37f % 5;
    }

    /// <summary>It's been whistled for: from somewhere out of sight, on the side there's more room.</summary>
    public void Come(Vector2 farmer, float from)
    {
        if (MathF.Abs(Pos.X - farmer.X) > from || MathF.Abs(Pos.Y - farmer.Y) > 200) (Pos, _fade) = (farmer + new Vector2(Pos.X < farmer.X ? -from : from, 2), 0);
        _to = farmer + new Vector2(Pos.X < farmer.X ? -24 : 24, 2);
        _coming = true;
    }

    /// <summary>For the horse of another farmer: it's said to be there, so there it goes.</summary>
    public void GoTo(Vector2 at)
    {
        if (Vector2.Distance(at, Goal) < 3) return;
        if (Vector2.Distance(at, Pos) > 500) (Pos, _fade) = (at + new Vector2(Pos.X < at.X ? -260 : 260, 0), 0);
        (_to, _coming) = (at, true);
    }

    public bool Near(Vector2 at, float reach) => MathF.Abs(at.X - Pos.X) < reach + 8 && MathF.Abs(at.Y - Pos.Y + 6) < reach;

    public void Update(float dt)
    {
        _t += dt;
        Hoofbeat = false;
        _fade = Math.Min(1, _fade + dt * 5);
        if (!_coming) return;
        var d = _to - Pos;
        float far = d.Length(), speed = Math.Clamp(far * 3.2f, 60, 270), step = Math.Min(far, speed * dt);
        if (far < 1.5f) { _coming = false; _t = 0; return; }
        d /= far;
        Pos += d * step;
        if (MathF.Abs(d.X) > 0.1f) _left = d.X < 0;
        int beat = (int)(_hoof * 3);
        _hoof += step / 62;
        Hoofbeat = (int)(_hoof * 3) != beat;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var sheet = Sprites.SteedSheet(Coat, Barding);
        float loop = (_t + _mood) % 15;
        int f = _coming ? Sprites.SteedRun + (int)((_hoof - MathF.Floor(_hoof)) * Sprites.SteedRuns)
            : loop is > 5 and < 11.5f ? Sprites.SteedGraze + (int)(loop * 1.7f) % 2
            : loop is > 2 and < 2.4f or > 13 and < 13.4f ? Sprites.SteedSwish : 0;
        DrawAt(sb, sheet, f, new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y)), _left, _fade);
    }

    public static void DrawAt(SpriteBatch sb, Sprite sheet, int frame, Vector2 feet, bool left, float alpha = 1, float scale = 1, bool shadow = true)
    {
        if (shadow)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)(feet.X - 19 * scale), (int)(feet.Y - 4 * scale), (int)(38 * scale), (int)(8 * scale)), Color.Black * (0.34f * alpha));
            if (scale == 1) Sun.Smudge(sb, feet, 32, 34, alpha);
        }
        sb.Draw(sheet, feet + new Vector2(0, scale), Sprites.SteedFrame(Sprites.SteedSide, frame), Color.White * alpha, 0, new Vector2(left ? Sprites.SteedW - Sprites.SteedMid : Sprites.SteedMid, Sprites.SteedGround), scale, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
