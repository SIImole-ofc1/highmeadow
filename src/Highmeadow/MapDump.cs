using Highmeadow.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow;

/// <summary>
/// Writes a picture of a whole generated valley, three pixels per tile (--map out.png --seed N).
/// --lands big|giant|titanic makes its lands that wide.
/// --grow N grows it N stretches at each end first, as walking there would.
/// </summary>
public static class MapDump
{
    public static void Write(GraphicsDevice gd, string path, int seed, int grow = 0, BiomeSize lands = BiomeSize.Small)
    {
        var s = GameState.NewGame(seed, rules: new WorldRules { Lands = lands });
        for (int i = 0; i < grow; i++)
        {
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
        }
        var w = s.Outdoors;
        const int k = 3;
        int stride = w.Span * k;
        var px = new Color[stride * w.Height * k];
        for (int y = 0; y < w.Height; y++)
            for (int x = w.MinX; x < w.Width; x++)
            {
                var c = TileColor(w, x, y);
                for (int dy = 0; dy < k; dy++)
                    for (int dx = 0; dx < k; dx++)
                        px[(y * k + dy) * stride + (x - w.MinX) * k + dx] = c;
            }
        // Villages and the farm get a marker; the joins between stretches a tick along the top.
        foreach (var v in w.Layout.Villages)
            Mark(px, stride, (v.X - w.MinX) * k, (v.Y - 1) * k, Color.Magenta);
        Mark(px, stride, (w.Layout.CabinDoorX - w.MinX) * k, w.Layout.CabinDoorY * k, Color.Red);
        for (int x = w.MinX; x < w.Width; x++)
            if (x >= WorldGen.Width && (x - WorldGen.Width) % WorldGen.Stretch == 0 || x <= 0 && x % WorldGen.Stretch == 0)
                for (int y = 0; y < 2 * k; y++) px[y * stride + (x - w.MinX) * k] = Color.Black;
        using var tex = new Texture2D(gd, stride, w.Height * k);
        tex.SetData(px);
        using var fs = File.Create(path);
        tex.SaveAsPng(fs, tex.Width, tex.Height);
        Console.WriteLine($"map: {path} ({w.Layout.Villages.Count} villages, {w.Buildings.Count(b => b.Kind == BuildingKind.VillagerHouse)} houses)");
        foreach (var v in w.Layout.Villages) Console.WriteLine($"  {v.Name} at {v.X},{v.Y}: {v.Houses.Count} houses");
        Console.WriteLine($"  farm door at {w.Layout.CabinDoorX},{w.Layout.CabinDoorY}");
    }

    static void Mark(Color[] px, int stride, int cx, int cy, Color c)
    {
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int i = (cy + dy) * stride + cx + dx;
                if (i >= 0 && i < px.Length && (Math.Abs(dx) == 2 || Math.Abs(dy) == 2)) px[i] = c;
            }
    }

    static Color TileColor(World w, int x, int y)
    {
        if (w.BuildingAt(x, y) is { } b)
            return b.Kind == BuildingKind.VillagerHouse ? new Color(200, 90, 60) : new Color(150, 80, 40);
        var o = w.Objects[w.Idx(x, y)];
        var g = w.GroundAt(x, y);
        Color c = g switch
        {
            Ground.Backdrop => new Color(150, 190, 230),
            Ground.Water => new Color(60, 120, 200),
            Ground.Path => new Color(190, 160, 110),
            Ground.Cliff => new Color(110, 100, 95),
            Ground.Stairs => new Color(220, 210, 190),
            Ground.Sand => new Color(170, 165, 150),
            Ground.Tilled => new Color(120, 80, 50),
            _ => (w.Layout.BiomeAt(x)) switch
            {
                Biome.PineForest => new Color(90, 150, 80),
                Biome.OakWood => new Color(110, 160, 70),
                Biome.BirchGrove => new Color(140, 190, 90),
                Biome.Lakeland => new Color(110, 180, 110),
                Biome.Flowerfield => new Color(160, 200, 100),
                Biome.Highlands => new Color(130, 160, 100),
                Biome.Quarry => new Color(140, 150, 110),
                Biome.Marsh => new Color(90, 140, 100),
                Biome.MapleWood => new Color(170, 90, 60),
                Biome.BlossomGrove => new Color(220, 160, 190),
                _ => new Color(125, 185, 85),
            },
        };
        int level = w.LevelAt(x, y);
        if (level > 0 && g != Ground.Cliff) c = Color.Lerp(c, Color.White, level * 0.12f);
        if (o.Type is ObjType.Pine) c = new Color(30, 80, 50);
        else if (o.Type is ObjType.Birch or ObjType.Oak) c = new Color(50, 110, 40);
        else if (o.Type is ObjType.Ore) c = new Color(230, 140, 60);
        else if (o.Type is ObjType.Rock or ObjType.Boulder) c = new Color(120, 120, 130);
        else if (o.Type is ObjType.Flower or ObjType.TallFlower) c = Color.Lerp(c, new Color(240, 180, 200), 0.5f);
        else if (o.Type is ObjType.Lantern) c = Color.Yellow;
        else if (o.Type is ObjType.Fence) c = new Color(130, 90, 50);
        return c;
    }
}
