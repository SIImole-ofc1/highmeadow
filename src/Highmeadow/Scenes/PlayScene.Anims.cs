using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Little animations around the farmer's work: a felled tree tipping over and crashing down in a cloud of
/// dust, food raised to the mouth and bitten away with crumbs flying, and puffs of dust for jumps, landings,
/// picked crops and broken rocks.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A tree on its way down: which picture, where its foot is, which way it falls, how far.</summary>
    sealed class FallingTree
    {
        public required Sprite Tex;
        public required Vector2 Foot, Origin;
        public float Dir, T;
        public bool Landed, Split;
        public ObjType Kind;
        public int Variant;
    }

    readonly List<FallingTree> _fallingTrees = new();
    const float TreeShudder = 0.22f, TreeFallTime = 0.8f, TreeBounce = 0.3f, TreeLieTime = 0.9f;

    /// <summary>A piece of a broken rock (or stump): part of its picture, flying off, tumbling, bouncing and fading.</summary>
    sealed class Shard
    {
        public required Sprite Tex;
        public Rectangle Src;
        public Vector2 Pos, Vel;
        public float Z, VZ, Angle, Spin, T, Life;
    }

    readonly List<Shard> _shards = new();

    /// <summary>
    /// Breaks a picture standing on a tile into cols x rows pieces that burst outward from the middle, spinning,
    /// arc up and fall back, bounce once and fade: a rock cracking apart rather than vanishing.
    /// </summary>
    void BreakApart(Sprite tex, int tx, int ty, int cols, int rows, float force)
    {
        if (_shards.Count > 120) return;
        int pw = tex.Width / cols, ph = tex.Height / rows;
        var foot = new Vector2(tx * World.Tile + 8, (ty + 1) * World.Tile - 2);
        var topLeft = foot - new Vector2(tex.Width / 2f, tex.Height);
        var mid = topLeft + new Vector2(tex.Width / 2f, tex.Height / 2f);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var src = new Rectangle(c * pw, r * ph, pw, ph);
                var centre = topLeft + new Vector2(src.Center.X, src.Center.Y);
                var away = centre - mid;
                if (away.LengthSquared() < 0.5f) away = new Vector2(_rng.Next(2) * 2 - 1, -1);
                away.Normalize();
                // Pieces sit at their height in the picture: Z lifts them off their own spot on the ground.
                float z = foot.Y - centre.Y;
                _shards.Add(new Shard
                {
                    Tex = tex, Src = src, Pos = new Vector2(centre.X, foot.Y - 1 + r), Z = z,
                    Vel = new Vector2(away.X * force * (0.5f + (float)_rng.NextDouble() * 0.5f), away.Y * force * 0.2f + (float)(_rng.NextDouble() - 0.5) * 20),
                    VZ = force * (0.5f + (float)_rng.NextDouble() * 0.6f), Spin = (float)(_rng.NextDouble() - 0.5) * 14,
                    Life = 0.85f + (float)_rng.NextDouble() * 0.3f,
                });
            }
    }

    string? _eating;
    float _eatT = -1;
    const float EatTime = 0.8f;

    void StartTreeFall(GameEvent e)
    {
        var kind = (ObjType)(e.Amount & 0xFF);
        int v = e.Amount >> 8, season = (int)_s.Clock.Season;
        var look = _view.Renderer.Look;
        Sprite tex;
        Vector2 origin;
        if (kind == ObjType.Oak)
        {
            tex = v >= WorldGen.WillowVariant ? Sprites.Willow[season][v % 3] : v >= WorldGen.MapleVariant ? Sprites.Maple[season][v % 3] : Sprites.Oak[season][v % 3];
            origin = new Vector2(20, 51);
        }
        else
        {
            tex = kind == ObjType.Pine ? Sprites.Pine[look.PineSnow ? 3 : season][v % 3]
                : v >= WorldGen.CherryVariant ? Sprites.Cherry[season][v % 3] : Sprites.Birch[season][v % 3];
            origin = new Vector2(16, 47);
        }
        var foot = new Vector2(e.X * World.Tile + 8, (e.Y + 1) * World.Tile - 1);
        float dir = foot.X >= _player.Pos.X ? 1 : -1;   // away from the farmer
        // T starts below zero: first the tree shudders where it stands, then over it goes.
        _fallingTrees.Add(new FallingTree { Tex = tex, Foot = foot, Origin = origin, Dir = dir, T = -TreeShudder, Kind = kind, Variant = v });
    }

    void StartEating(string item)
    {
        _eating = item;
        _eatT = 0;
        if (!_player.Sitting) _player.Dir = 0;   // turned to face us, to eat
    }

    void UpdateAnims(float dt)
    {
        for (int i = _fallingTrees.Count - 1; i >= 0; i--)
        {
            var f = _fallingTrees[i];
            f.T += dt;
            if (!f.Landed && f.T >= TreeFallTime)
            {
                // Down it comes: a thump, a shake, dust all along the trunk, and the crown's leaves flying.
                f.Landed = true;
                _shake = Math.Max(_shake, 0.3f);
                SfxAt("land", f.Foot, 0.9f);
                for (int k = 1; k <= 4; k++)
                    Parts.Puff(f.Foot + new Vector2(f.Dir * k * 9, -2), 2, 4, new Color(235, 225, 205), 14);
                var crown = f.Foot + new Vector2(f.Dir * 30, 0);
                var colors = LeavesOf(f.Kind, f.Variant);
                if (_s.Clock.Season != Season.Winter || f.Kind == ObjType.Pine)
                    _leaves.Shower(crown, 14, f.Kind == ObjType.Pine ? 10 : 26, () => colors[_rng.Next(colors.Length)]);
            }
            if (!f.Split && f.T >= TreeFallTime + TreeBounce + TreeLieTime * 0.55f)
            {
                // It breaks up into logs and chips where it lies.
                f.Split = true;
                SfxAt("chop", f.Foot, 0.6f);
                for (int k = 0; k <= 3; k++)
                    Parts.Splinters(f.Foot + new Vector2(f.Dir * (6 + k * 10), -3), Sprites.WoodHi, Sprites.WoodDark, 4, 40, 50);
            }
            if (f.T >= TreeFallTime + TreeBounce + TreeLieTime) _fallingTrees.RemoveAt(i);
        }

        for (int i = _shards.Count - 1; i >= 0; i--)
        {
            var p = _shards[i];
            p.T += dt;
            if (p.T >= p.Life)
            {
                _shards.RemoveAt(i);
                continue;
            }
            p.Pos += p.Vel * dt;
            p.VZ -= 320 * dt;
            p.Z += p.VZ * dt;
            p.Angle += p.Spin * dt;
            if (p.Z <= 0)
            {
                // A bounce, then it skids to a stop.
                p.Z = 0;
                p.VZ = p.VZ < -50 ? -p.VZ * 0.3f : 0;
                p.Vel *= 0.55f;
                p.Spin *= 0.5f;
            }
        }

        if (_eatT >= 0)
        {
            float before = _eatT;
            _eatT += dt;
            // A bite every quarter second, and crumbs.
            if ((int)(before / 0.25f) != (int)(_eatT / 0.25f) && _eatT < EatTime)
                Parts.Burst(_player.Pos - new Vector2(0, 14), Hex(0xE8C890), 4, 25, 30, 1);
            if (_eatT >= EatTime) _eatT = -1;
        }
    }

    void DrawAnims(SpriteBatch sb, Vector2 cam)
    {
        foreach (var p in _shards)
        {
            float fade = Math.Min(1, (p.Life - p.T) / 0.3f);
            var at = p.Pos - new Vector2(0, p.Z) - cam;
            sb.Draw(Gfx.Glow, new Rectangle((int)(p.Pos.X - cam.X) - 3, (int)(p.Pos.Y - cam.Y) - 1, 6, 3), Color.Black * (0.25f * fade));
            sb.Draw(p.Tex, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), p.Src, Color.White * fade, p.Angle,
                new Vector2(p.Src.Width / 2f, p.Src.Height / 2f), 1, SpriteEffects.None, 0);
        }

        foreach (var f in _fallingTrees)
        {
            // It shudders first; then slow to start and faster and faster, like a real tree going over;
            // it bounces once off the ground, lies there a moment, and breaks up and fades.
            float full = MathHelper.PiOver2 * 0.96f, angle, jitter = 0;
            if (f.T < 0)
            {
                angle = f.Dir * 0.02f * MathF.Sin(f.T * 70);
                jitter = MathF.Round(MathF.Sin(f.T * 90));
            }
            else if (f.T < TreeFallTime)
            {
                float k = f.T / TreeFallTime;
                angle = f.Dir * k * k * full;
            }
            else
            {
                float b = Math.Min(1, (f.T - TreeFallTime) / TreeBounce);
                angle = f.Dir * (full - 0.12f * MathF.Sin(b * MathF.PI) * (1 - b * 0.3f));
            }
            float lie = f.T - TreeFallTime - TreeBounce;
            float fade = lie < TreeLieTime * 0.5f ? 1 : Math.Max(0, 1 - (lie - TreeLieTime * 0.5f) / (TreeLieTime * 0.5f));
            sb.Draw(f.Tex, new Vector2(MathF.Round(f.Foot.X - cam.X + jitter), MathF.Round(f.Foot.Y - cam.Y)), null, Color.White * fade, angle, f.Origin, 1, SpriteEffects.None, 0);
        }

        if (_eatT >= 0 && _eating != null && _player.Dir != 1)
        {
            // The food held up to the mouth, small, a bite gone from it each time (behind the head when facing away).
            int bites = Math.Min(3, (int)(_eatT / 0.25f));
            float bob = MathF.Abs(MathF.Sin(_eatT * 25)) * 1.5f;
            float side = _player.Dir switch { 2 => -4, 3 => 4, _ => 0 };
            var at = _player.Pos - cam + new Vector2(side - 5, -17 + bob - _player.Z + _player.FaceDrop);
            int w = 16 - bites * 4;
            if (w > 0)
                sb.Draw(Sprites.Icon(_eating), new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), new Rectangle(0, 0, w, 16), Color.White, 0, Vector2.Zero, 0.625f, SpriteEffects.None, 0);
        }
    }
}
