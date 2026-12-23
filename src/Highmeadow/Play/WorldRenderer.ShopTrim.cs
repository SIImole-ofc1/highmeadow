using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>What a shop, Bruno's stand and the market stand have put up outside, by how far they've come (see <see cref="ShopGrowth"/>).</summary>
public sealed partial class WorldRenderer
{
    Villager? _bruno;
    int _today;

    /// <summary>Where the market's flags hang (see <see cref="VillageWorks"/>).</summary>
    ((int X, int Y) From, (int X, int Y) To)? _flags;

    /// <summary>Whose statue stands on the square.</summary>
    public Appearance? Statue
    {
        set
        {
            string? key = value?.Key;
            if (key == _statueKey) return;
            _statueKey = key;
            _statue?.Dispose();
            _statue = value?.Clone() is { } look ? new Print(() => Sprites.MakeStatue(look)) : null;
        }
    }
    string? _statueKey;
    Print? _statue;

    void DrawStatue(SpriteBatch sb, float bx, float by)
    {
        sb.Draw(Gfx.Glow, new Rectangle((int)bx - 4, (int)by - 6, 24, 9), Color.Black * 0.35f);
        var at = new Vector2(bx + 8 - Sprites.StatueW / 2, by - Sprites.StatueH + 1);
        // (Until it's painted: a farmer like any other.)
        if (_statue?.Tex is { } tex) sb.Draw(tex, at, Color.White);
        else sb.Draw(Sprites.Placed[VillageWorks.StatueItem][0], at, Color.White);
    }

    /// <summary>The music box that's playing: its dancer turns. The others stand still.</summary>
    public Point? BoxDancing;

    /// <summary>The shops that have a lantern by the door, as they were last drawn.</summary>
    static readonly HashSet<Building> Lanterns = new();
    static bool LanternAt(Building b) => Lanterns.Contains(b);

    /// <summary>Under the door and before the doorstep: a mat, or the red carpet.</summary>
    static void DrawDoorstep(SpriteBatch sb, float door, float bottom, int rank)
    {
        if (rank >= 5) sb.Draw(Sprites.TrimCarpet, new Vector2(door - 7, bottom - 1), Color.White);
        else if (rank >= 2) sb.Draw(Sprites.TrimMat, new Vector2(door - 6.5f, bottom), Color.White);
    }

    /// <summary>A pot (or, from the fourth rank, a clipped tree) standing at x on the ground, with its shadow.</summary>
    static void DrawPot(SpriteBatch sb, float x, float bottom, int rank, int season)
    {
        var pot = rank < 4 ? Sprites.TrimPot[season] : season == 3 ? Sprites.TrimTopiarySnow : Sprites.TrimTopiary;
        sb.Draw(Gfx.Glow, new Rectangle((int)x - 7, (int)bottom - 2, 14, 5), Color.Black * 0.3f);
        sb.Draw(pot, new Vector2(MathF.Round(x - pot.Width / 2f), bottom - pot.Height + 2), Color.White);
    }

    /// <summary>A cottage that's a shop: door at 37 pixels in, the shop window right of it.</summary>
    void TrimShop(SpriteBatch sb, Building b, Villager keeper, float left, float bottom, float height, int season, float time)
    {
        int rank = ShopGrowth.Rank(keeper), k = ShopIndex(keeper.Role);
        if (rank >= 3) Lanterns.Add(b);
        else Lanterns.Remove(b);
        if (rank < 2) return;
        DrawDoorstep(sb, left + 37, bottom, rank);
        sb.Draw(Sprites.TrimGarland[season], new Vector2(left + 28, bottom - 29), Color.White);
        if (rank >= 3)
        {
            sb.Draw(Sprites.TrimBunting[k], new Vector2(left + 1, bottom - 38), Color.White);
            sb.Draw(Sprites.TrimLantern, new Vector2(left + 22, bottom - 25), Color.White);
        }
        if (rank >= 4)
        {
            var stars = Sprites.TrimStars[rank - 4];
            sb.Draw(stars, new Vector2(MathF.Round(left + 32 - stars.Width / 2f), bottom - 39 - stars.Height), Color.White);
        }
        if (rank >= 5) sb.Draw(Sprites.TrimFlag[(int)(time * 6 + b.Id) % Sprites.FlagFrames], new Vector2(left + 50, bottom - height - 15), Color.White);
        DrawPot(sb, left + 26.5f, bottom, rank, season);
        DrawPot(sb, left + 47.5f, bottom, rank, season);
        if (ShopGrowth.OpensAgain(keeper, _today)) DrawBalloons(sb, left + 60, bottom - 8, time, b.Id);
    }

    static void DrawBalloons(SpriteBatch sb, float x, float foot, float time, int seed) =>
        sb.Draw(Sprites.TrimBalloons, new Vector2(MathF.Round(x), MathF.Round(foot)), null, Color.White, 0.06f * MathF.Sin(time * 1.7f + seed), new Vector2(8, 25), 1, SpriteEffects.None, 0);

    /// <summary>A stand of posts and canvas: how wide it is, and how high its canvas hangs over the ground.</summary>
    void TrimStand(SpriteBatch sb, Villager? keeper, int k, float left, float bottom, float width, float eaves, float top, int season, float time, float rightPot = 5)
    {
        if (keeper == null || ShopGrowth.Rank(keeper) is not (>= 2 and var rank)) return;
        float mid = left + width / 2;
        if (rank >= 5) sb.Draw(Sprites.TrimCarpet, new Vector2(MathF.Round(mid - 7), bottom - 1), Color.White);
        if (rank >= 3) sb.Draw(Sprites.TrimBunting[k], new Rectangle((int)(mid - Sprites.BuntingW / 2f), (int)(bottom - eaves), Sprites.BuntingW, 13), Color.White);
        if (rank >= 4)
        {
            var stars = Sprites.TrimStars[rank - 4];
            sb.Draw(stars, new Vector2(MathF.Round(mid - stars.Width / 2f), bottom - top - stars.Height + 1), Color.White);
        }
        if (rank >= 5) sb.Draw(Sprites.TrimFlag[(int)(time * 6 + k) % Sprites.FlagFrames], new Vector2(left + width - 7, bottom - top - 15), Color.White);
        DrawPot(sb, left - 4, bottom, rank, season);
        DrawPot(sb, left + width + rightPot, bottom, rank, season);
        if (ShopGrowth.OpensAgain(keeper, _today)) DrawBalloons(sb, left - 2, bottom - 14, time, k);
    }
}
