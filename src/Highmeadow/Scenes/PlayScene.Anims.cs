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
        public bool Landed;
    }

    readonly List<FallingTree> _fallingTrees = new();
    const float TreeFallTime = 0.75f, TreeLieTime = 0.35f;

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
        _fallingTrees.Add(new FallingTree { Tex = tex, Foot = foot, Origin = origin, Dir = dir });
    }

    void StartEating(string item)
    {
        _eating = item;
        _eatT = 0;
        _player.Dir = 0;   // turned to face us, to eat
    }

    void UpdateAnims(float dt)
    {
        for (int i = _fallingTrees.Count - 1; i >= 0; i--)
        {
            var f = _fallingTrees[i];
            f.T += dt;
            if (!f.Landed && f.T >= TreeFallTime)
            {
                // Down it comes: a thump, a shake, and dust all along the trunk.
                f.Landed = true;
                _shake = Math.Max(_shake, 0.25f);
                SfxAt("land", f.Foot, 0.9f);
                for (int k = 1; k <= 4; k++)
                    Parts.Puff(f.Foot + new Vector2(f.Dir * k * 9, -2), 2, 4, new Color(235, 225, 205), 14);
            }
            if (f.T >= TreeFallTime + TreeLieTime) _fallingTrees.RemoveAt(i);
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
        foreach (var f in _fallingTrees)
        {
            // Slow to start, then faster and faster, like a real tree going over; then it lies there and fades.
            float k = Math.Min(1, f.T / TreeFallTime);
            float angle = f.Dir * k * k * MathHelper.PiOver2 * 0.96f;
            float fade = f.T < TreeFallTime ? 1 : 1 - (f.T - TreeFallTime) / TreeLieTime;
            sb.Draw(f.Tex, new Vector2(MathF.Round(f.Foot.X - cam.X), MathF.Round(f.Foot.Y - cam.Y)), null, Color.White * fade, angle, f.Origin, 1, SpriteEffects.None, 0);
        }

        if (_eatT >= 0 && _eating != null && _player.Dir != 1)
        {
            // The food held up to the mouth, small, a bite gone from it each time (behind the head when facing away).
            int bites = Math.Min(3, (int)(_eatT / 0.25f));
            float bob = MathF.Abs(MathF.Sin(_eatT * 25)) * 1.5f;
            float side = _player.Dir switch { 2 => -4, 3 => 4, _ => 0 };
            var at = _player.Pos - cam + new Vector2(side - 5, -17 + bob - _player.Z);
            int w = 16 - bites * 4;
            if (w > 0)
                sb.Draw(Sprites.Icon(_eating), new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), new Rectangle(0, 0, w, 16), Color.White, 0, Vector2.Zero, 0.625f, SpriteEffects.None, 0);
        }
    }
}
