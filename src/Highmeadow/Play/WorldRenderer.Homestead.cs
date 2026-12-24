using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>The bigger things a farmer builds (see <see cref="Homestead"/>): how they stand in the valley, and what moves about them.</summary>
public sealed partial class WorldRenderer
{
    /// <summary>What the wooden archers are up to: which way each looks, and for how much longer its bow is drawn. By building.</summary>
    public readonly Dictionary<int, (bool Left, float Drawn)> Archers = new();

    /// <summary>Where a line is out in a pond just now (in pixels of the world), so that the fish come and look at it.</summary>
    public Vector2? PondFloat;

    float _sails;

    /// <summary>The mill's sails go round with the wind, and never quite stop.</summary>
    void TurnSails(float dt) => _sails = (_sails + dt * (0.22f + Math.Min(1, MathF.Abs(Breeze) / 40f) * 0.75f)) % 1;

    void DrawHomestead(SpriteBatch sb, Building b, float left, float bottom, int season, Vector2 cam, float time)
    {
        if (b.Kind is BuildingKind.FishPond or BuildingKind.HotSpring)
        {
            DrawPool(sb, b, left, bottom, season, time);
            return;
        }
        var (tex, height) = Sprites.BuildingSprite(b.Kind, season);
        var at = new Vector2(left - Sprites.BuildingLeft(b.Kind), bottom - height);
        int wide = b.W * World.Tile;
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, wide + 12, 16), Color.Black * 0.3f);
        Stand(sb, tex, at, b.Kind is BuildingKind.Greenhouse or BuildingKind.Workshop ? 9 : 0, Color.White, bottom - 2);
        if (Doorways.Swings(b)) DrawOpenDoor(sb, b, cam, tex);
        switch (b.Kind)
        {
            case BuildingKind.Workshop:
                if (_smoky && Sprites.WorkshopChimney.X >= 0) DrawSmoke(sb, at + Sprites.WorkshopChimney.ToVector2(), b.Id, time);
                break;
            case BuildingKind.Windmill:
            {
                var sails = Sprites.MillSails[(int)(_sails * Sprites.SailFrames) % Sprites.SailFrames];
                sb.Draw(sails, at + Sprites.MillHub.ToVector2() - new Vector2(Sprites.SailSize / 2), Color.White);
                break;
            }
            case BuildingKind.Watchtower:
            {
                var (looksLeft, drawn) = Archers.TryGetValue(b.Id, out var a) ? a : ((int)(time / 6 + b.Id) % 2 == 0, 0f);
                var man = Sprites.WoodenArcher[(looksLeft ? 1 : 0) + (drawn > 0 ? 2 : 0)];
                sb.Draw(man, at + Sprites.ArcherAt.ToVector2() - new Vector2(man.Width / 2, man.Height), Color.White);
                // The rail and the roof post stand in front of him.
                sb.Draw(tex, at + new Vector2(0, 28), new Rectangle(0, 28, tex.Width, 7), Color.White);
                break;
            }
        }
    }

    /// <summary>A pond with whoever lives in it going round, or the spring with steam over it.</summary>
    void DrawPool(SpriteBatch sb, Building b, float left, float bottom, int season, float time)
    {
        bool hot = b.Kind == BuildingKind.HotSpring;
        bool small = b.W < 6;
        var frames = (hot ? Sprites.HotSpring : small ? Sprites.SmallPond : Sprites.FishPond)[season];
        var tex = frames[(int)(time * (hot ? 3.2f : 2.2f)) % frames.Length];
        var at = new Vector2(left, bottom - tex.Height + 1);
        sb.Draw(tex, at, Color.White);
        if (Mirroring) return;
        var mid = at + new Vector2(32, 24);
        if (hot)
        {
            // Bubbles, and thin wisps of steam that wander off.
            for (int i = 0; i < 4; i++)
            {
                float t = (time * 0.7f + i * 0.27f) % 1;
                int k = (int)(time * 0.7f + i * 0.27f) + i * 31;
                var p = mid + new Vector2((Noise.Hash(k, i, 811) - 0.5f) * 34, (Noise.Hash(k, i, 812) - 0.5f) * 18);
                if (t < 0.5f) sb.Fill((int)p.X, (int)p.Y, t < 0.3f ? 1 : 2, 1, new Color(232, 255, 250));
            }
            for (int i = 0; i < 7; i++)
            {
                float t = (time * 0.16f + i / 7f) % 1;
                int k = (int)(time * 0.16f + i / 7f) + i * 17;
                var p = mid + new Vector2((Noise.Hash(k, i, 813) - 0.5f) * 38 + MathF.Sin(time * 0.9f + i * 2) * 3 + Breeze * 0.25f * t, (Noise.Hash(k, i, 814) - 0.5f) * 12 - t * 26);
                float a = MathF.Sin(t * MathF.PI) * 0.34f;
                int r = 2 + (int)(t * 3);
                sb.Fill((int)p.X - r, (int)p.Y - r / 2, r * 2, r, Color.White * a);
                sb.Fill((int)p.X - r / 2, (int)p.Y - r, r, r * 2, Color.White * (a * 0.7f));
            }
            return;
        }
        // (Under the ice there's nobody to be seen.)
        if (Homestead.Fish(b) is not { } fish || season == 3) return;
        mid = at + new Vector2(tex.Width / 2, tex.Height / 2);
        float wide = tex.Width / 2 - 13, deep = tex.Height / 2 - 13;
        // Somebody's fishing here: two of them can't leave the bait alone.
        Vector2? float_ = PondFloat is { } f && new Rectangle(b.X * 16, b.Y * 16, b.W * 16, b.H * 16).Contains(f) ? f - new Vector2(b.X * 16 - left, (b.Y + b.H) * 16 - bottom) : null;
        for (int i = 0; i < Math.Min(fish.Count, Homestead.PondHolds); i++)
        {
            float speed = 0.35f + Noise.Hash(i, b.Id, 815) * 0.3f, way = i % 3 == 0 ? -1 : 1, far = 0.3f + 0.6f * Noise.Hash(i, b.Id, 816);
            float a = way * time * speed + i * 2.4f + MathF.Sin(time * 0.5f + i) * 0.5f;
            var p = mid + new Vector2(MathF.Cos(a) * wide * far, MathF.Sin(a) * deep * far);
            if (i < 2 && float_ is { } bait) p = bait + new Vector2(MathF.Cos(a * 2.2f) * (9 + i * 4), MathF.Sin(a * 2.2f) * (5 + i * 2) + 2);
            var to = new Vector2(-MathF.Sin(a) * way, MathF.Cos(a) * way * 0.6f);
            float wag = MathF.Sin(time * 9 + i * 2);
            for (int k = -4; k <= 3; k++)
            {
                var q = p + to * k + (k < -1 ? new Vector2(-to.Y, to.X) * wag * (-1 - k) * 0.4f : Vector2.Zero);
                int size = k is >= -1 and <= 1 ? 2 : 1;
                sb.Fill((int)q.X, (int)q.Y, size, size, new Color(20, 40, 70) * 0.62f);
                if (k == 0) sb.Fill((int)q.X, (int)q.Y, 1, 1, new Color(240, 170, 90) * 0.75f);
            }
        }
        // The planks, the lily pads and the reeds are above them.
        sb.Draw((small ? Sprites.SmallPondOver : Sprites.PondOver)[season], at, Color.White);
    }

    /// <summary>The lit windows of a building of the farmer's own, or null if it has none.</summary>
    static Sprite? HomesteadGlow(BuildingKind kind) => kind switch
    {
        BuildingKind.Greenhouse => Sprites.GreenhouseGlow,
        BuildingKind.Workshop => Sprites.WorkshopGlow,
        BuildingKind.Treehouse => Sprites.TreehouseGlow,
        BuildingKind.Windmill => Sprites.WindmillGlow,
        BuildingKind.Watchtower => Sprites.WatchtowerGlow,
        _ => null,
    };

    /// <summary>Where the light of each falls: relative to the bottom left corner of its footprint, with its reach.</summary>
    static readonly Dictionary<BuildingKind, (int X, int Y, int Reach, float Strength)[]> HomesteadLamps = new()
    {
        [BuildingKind.Greenhouse] = new[] { (16, -26, 50, 0.7f), (64, -26, 50, 0.7f), (40, -40, 60, 0.6f) },
        [BuildingKind.Workshop] = new[] { (16, -24, 46, 0.85f), (64, -24, 46, 0.85f) },
        [BuildingKind.Treehouse] = new[] { (18, -58, 48, 0.85f), (40, -50, 40, 0.7f) },
        [BuildingKind.Windmill] = new[] { (24, -30, 42, 0.8f) },
        [BuildingKind.Watchtower] = new[] { (30, -58, 84, 0.95f), (16, -4, 60, 0.6f) },
        [BuildingKind.HotSpring] = new[] { (50, -8, 54, 0.9f) },
    };

    static bool HomesteadLights(Lights lights, Building b, Vector2 cam, float night, float time)
    {
        if (!HomesteadLamps.TryGetValue(b.Kind, out var lamps)) return false;
        float left = b.X * 16 - cam.X, bottom = (b.Y + b.H) * 16 - cam.Y;
        if (left < -140 || left > HighmeadowGame.ViewW + 60 || bottom < -40 || bottom > HighmeadowGame.ViewH + 120) return true;
        float lit = night * Flicker(time, b.Id * 13 + 5, b.Kind is BuildingKind.HotSpring or BuildingKind.Watchtower);
        foreach (var (x, y, reach, strength) in lamps) lights.Add(new Vector2(left + x, bottom + y), reach, Warm * (strength * lit), 0.3f * lit);
        return true;
    }

    /// <summary>Inside a greenhouse the walls are panes in white frames, with the season's meadow behind them.</summary>
    static void DrawGlassWall(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        var tex = tx == w.MinX || tx == w.Width - 1 ? Sprites.GlassSide[season] : ty == 0 ? Sprites.GlassTop[season] : ty == w.Height - 1 ? Sprites.GlassFoot : Sprites.GlassFace[season][Mod(tx, 2)];
        sb.Draw(tex, pos, Color.White);
    }
}
