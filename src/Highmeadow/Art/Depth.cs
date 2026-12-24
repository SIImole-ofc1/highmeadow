using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Art;

/// <summary>
/// Side faces for houses, castles and crypts, so they read as solid. For a picture, the left face copy has
/// every pixel of each row painted the colour of that row's leftmost edge (roof tiles where the row
/// crosses the roof, wall boards lower down), and the right face likewise. Drawn a
/// few times side by side behind the picture, darkening as they go back, the copies make a wall
/// running back from the edge: the side of the house you see from where you stand.
/// </summary>
public static partial class Sprites
{
    static readonly Dictionary<Sprite, (Sprite Left, Sprite Right)> FaceCache = new();

    /// <summary>Atlas pages read back once while the faces are being made (reading a small piece at a time stalls).</summary>
    static readonly Dictionary<Texture2D, Color[]> PageCopy = new();

    /// <summary>The left and right side-face pictures for <paramref name="s"/>, made the first time they're asked for.</summary>
    public static (Sprite Left, Sprite Right) Faces(Sprite s)
    {
        if (FaceCache.TryGetValue(s, out var f)) return f;
        int w = s.Width, h = s.Height;
        var px = new Color[w * h];
        if (_preparing)
        {
            if (!PageCopy.TryGetValue(s.Texture, out var page))
            {
                page = new Color[s.Texture.Width * s.Texture.Height];
                s.Texture.GetData(page);
                PageCopy[s.Texture] = page;
            }
            for (int y = 0; y < h; y++)
                Array.Copy(page, (s.Src.Y + y) * s.Texture.Width + s.Src.X, px, y * w, w);
        }
        else s.Texture.GetData(0, s.Src, px, 0, px.Length); // something rare, met mid-game
        var left = new Color[w * h];
        var right = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y * w, x0 = -1, x1 = -1;
            for (int x = 0; x < w; x++)
                if (px[row + x].A >= 128) { x0 = x; break; }
            if (x0 < 0) continue;
            for (int x = w - 1; x >= 0; x--)
                if (px[row + x].A >= 128) { x1 = x; break; }
            // One pixel in from the outline, where the real colour of the wall or roof shows.
            var cl = Solid(px[row + Math.Min(x0 + 1, x1)], px[row + x0]);
            var cr = Solid(px[row + Math.Max(x1 - 1, x0)], px[row + x1]);
            for (int x = 0; x < w; x++)
            {
                var a = px[row + x].A;
                if (a < 128) continue;
                left[row + x] = cl;
                right[row + x] = cr;
            }
        }
        f = (Atlas.Add(_gd, left, w, h), Atlas.Add(_gd, right, w, h));
        FaceCache[s] = f;
        return f;
    }

    static Color Solid(Color c, Color fallback) => c.A >= 128 ? new Color(c.R, c.G, c.B, (byte)255) : new Color(fallback.R, fallback.G, fallback.B, (byte)255);

    /// <summary>Makes the side faces of the houses, castles and crypts now, rather than mid-game.</summary>
    static bool _preparing;

    static void PrepareFaces()
    {
        if (!Play.WorldRenderer.SideFaces) return;
        _preparing = true;
        void All(IEnumerable<Sprite> list)
        {
            foreach (var s in list) Faces(s);
        }
        All(Cabin);
        All(Cottage.SelectMany(x => x));
        All(Castle.SelectMany(x => x));
        All(Crypt.SelectMany(x => x));
        foreach (var k in new[] { Core.BuildingKind.House, Core.BuildingKind.Coop, Core.BuildingKind.Barn, Core.BuildingKind.Greenhouse, Core.BuildingKind.Workshop })
            for (int season = 0; season < 4; season++)
                for (int g = 0; g <= MostGrown; g++) Faces(BuildingSprite(k, season, g).Tex);
        // The copies of the pages are big: let them go.
        PageCopy.Clear();
        _preparing = false;
    }
}
