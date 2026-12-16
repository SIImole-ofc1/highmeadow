using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Baba Yaga, out by her cauldron in front of the hut on chicken legs: silver hair under a starry
/// hat, a midnight robe and a shadow cloak. She stirs the brew, and turns to watch anyone who comes near.
/// </summary>
public sealed class WitchActor : IActor
{
    public static Appearance Look => new()
    {
        Skin = 1, HairStyle = 1, HairColor = 6, Eyes = 2,
        Hat = "star_hat", Top = "robe_night", Bottom = "moon_skirt", Shoes = "mire_boots", Cloak = "cloak_shadow",
    };

    readonly Appearance _look = Look;
    float _anim;
    int _dir = 1;
    bool _watching;

    public Building Hut { get; }
    public Vector2 Pos { get; }
    public float SortY => Pos.Y;

    public WitchActor(Building hut)
    {
        Hut = hut;
        var (x, y) = WitchHut.Spot(hut);
        Pos = new Vector2(x * World.Tile + 8, y * World.Tile + 7);
    }

    public bool InReach(Vector2 p) => Vector2.Distance(p, Pos) < 28;

    /// <summary>Stirs the cauldron behind her, or turns to whoever comes within a few steps.</summary>
    public void Update(float dt, Vector2 farmer)
    {
        _anim += dt;
        var d = farmer - Pos;
        _watching = d.LengthSquared() < 80 * 80;
        if (!_watching) _dir = 1;
        else if (MathF.Abs(d.X) > MathF.Abs(d.Y) * 1.2f) _dir = d.X < 0 ? 2 : 3;
        else _dir = d.Y < 0 ? 1 : 0;
    }

    public void Draw(SpriteBatch sb, Vector2 cam)
    {
        var feet = new Vector2(MathF.Round(Pos.X - cam.X), MathF.Round(Pos.Y - cam.Y));
        sb.Draw(Gfx.Glow, new Rectangle((int)feet.X - 6, (int)feet.Y - 2, 12, 5), Color.Black * 0.3f);
        Sun.Smudge(sb, feet, 10, 26);
        // Stirring: a slow sway from side to side. Watching: just breathing.
        float sway = _watching ? 0 : MathF.Round(MathF.Sin(_anim * 2.4f) * 1f);
        float bob = MathF.Round(MathF.Sin(_anim * 1.5f) * 0.5f);
        sb.Draw(Sprites.FarmerSheet(_look), new Vector2(feet.X - 8 + sway, feet.Y - 25 + bob), Sprites.FarmerFrame(_dir, 0), Color.White, 0, Vector2.Zero, 1,
            _dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
