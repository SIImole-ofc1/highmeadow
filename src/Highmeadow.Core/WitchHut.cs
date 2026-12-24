namespace Highmeadow.Core;

/// <summary>
/// Baba Yaga's hut: a little log house up on a pair of great chicken legs, out in the marsh, with a
/// cauldron bubbling beside it. The witch who lives there sells clothes stitched with spells, and
/// nobody else in the valley does.
/// </summary>
public static class WitchHut
{
    /// <summary>The footprint: the two feet under the hut, and the cauldron on the right.</summary>
    public const int W = 6, H = 2;

    public const string Name = "Baba Yaga's Hut", Witch = "Baba Yaga";

    /// <summary>Where the witch stands, in tiles: in front of her cauldron.</summary>
    public static (int X, int Y) Spot(Building b) => (b.X + 4, b.Y + H);

    static bool Forest(Biome b) => b is Biome.PineForest or Biome.OakWood or Biome.BirchGrove or Biome.MapleWood or Biome.Lakeland;

    /// <summary>How many magic clothes each witch has for sale from the second rank on, and at the first; her potions, tools and ornaments come on top.</summary>
    public const int StockSize = 7, SmallStock = 2;

    /// <summary>
    /// What this hut's witch sells: her own handful of magic things, picked for her hut, so each witch
    /// up the valley has something different. Cheapest first.
    /// </summary>
    /// <remarks>Two more of her clothes, a potion, an ornament and at last another tool come with every rank.</remarks>
    public static List<string> Stock(int seed, Building hut, int rank = 1)
    {
        var rng = new Random(Seeds.Mix(seed, hut.X, 909));
        var pool = ClothingDb.Witch.Select(c => c.Id).Where(ItemDb.Exists).OrderBy(_ => rng.Next()).ToList();
        return pool.Take(rank == 1 ? SmallStock : StockSize + 2 * (rank - 2)).Concat(Witchcraft.Wares(seed, hut.X, rank).Where(ItemDb.Exists))
            .OrderBy(id => ItemDb.Get(id).SellPrice).ToList();
    }

    /// <summary>
    /// Whether a stretch of marsh has a witch: a coin toss, the same every time for that stretch (keyed by
    /// where it really starts, even when only part of it is being made). The very first hut a valley gets
    /// is never left to chance, so every world has its witch somewhere.
    /// </summary>
    static bool CoinSaysYes(World w, int seed, int a, Func<Biome, bool> want)
    {
        int start = a;
        while (start > w.MinX && want(w.Layout.BiomeAt(start - 1))) start--;
        return (Seeds.Mix(seed, start, 808) & 1) == 0;
    }

    /// <summary>
    /// Puts a hut in some stretches of marsh between columns x0 and x1: half of them, by a coin toss, and
    /// never two within 160 columns. The first hut a world gets is always made. With
    /// <paramref name="anyWoods"/> and no marsh at all, the deep woods do instead, so a valley always has
    /// its witch. Returns how many went up.
    /// </summary>
    public static int Place(World w, int seed, int x0, int x1, bool intoOldWorld = false, bool anyWoods = false, int? keepClear = null)
    {
        var rng = new Random(Seeds.Mix(seed, x0, 707));
        int home = w.Layout.CabinDoorX, made = 0;
        int from = Math.Max(x0, w.MinX), to = Math.Min(x1, w.Width);
        Func<Biome, bool> marsh = b => b == Biome.Marsh;
        made += Try(Runs(w, from, to, marsh), stopAtOne: false, coin: true);
        // No marsh, or no dry spot in it: the deep woods will do, so the valley still has its witch.
        if (anyWoods && !w.Buildings.Any(b => b.Kind == BuildingKind.WitchHut))
            made += Try(Runs(w, from, to, Forest), stopAtOne: true, coin: false);
        return made;

        int Try(List<(int A, int B)> runs, bool stopAtOne, bool coin)
        {
            int n = 0;
            // Nearest home first, but never right on the farm's doorstep.
            foreach (var (a, b) in runs.OrderBy(r => Math.Abs((r.A + r.B) / 2 - home)))
            {
                int mid = (a + b) / 2;
                if (w.Buildings.Any(o => o.Kind == BuildingKind.WitchHut && Math.Abs(o.X - mid) < 160) || Dungeons.TooSoon(w, BuildingKind.WitchHut, mid, w.Layout.WitchesOften, 420, 900)) continue;
                bool first = !w.Buildings.Any(o => o.Kind == BuildingKind.WitchHut);
                if (coin && !first && !CoinSaysYes(w, seed, a, marsh)) continue;
                if (TryRun(w, rng, a, b, intoOldWorld, keepClear, home)) n++;
                if (stopAtOne && n > 0) break;
            }
            return n;
        }
    }

    static List<(int A, int B)> Runs(World w, int x0, int x1, Func<Biome, bool> want)
    {
        var list = new List<(int, int)>();
        for (int x = x0; x < x1;)
        {
            if (!want(w.Layout.BiomeAt(x))) { x++; continue; }
            int start = x;
            while (x < x1 && want(w.Layout.BiomeAt(x))) x++;
            if (x - start >= 14) list.Add((start, x));
        }
        return list;
    }

    /// <summary>Somewhere dry and open in the stretch, working out from its middle.</summary>
    static bool TryRun(World w, Random rng, int a, int b, bool old, int? keepClear, int home)
    {
        int mid = (a + b) / 2;
        for (int step = 0; step < b - a - 6; step++)
        {
            int cx = mid + (step % 2 == 0 ? step / 2 : -(step / 2 + 1));
            if (cx < a + 3 || cx > b - 3 || Math.Abs(cx - home) < 40) continue;
            if (keepClear is { } k && Math.Abs(cx - k) < 12) continue;
            if (w.Layout.Villages.Any(v => Math.Abs(v.X - cx) < 16)) continue;
            int hx = cx - W / 2, road = w.Layout.RoadAt(cx);
            for (int i = 0; i < 6; i++)
            {
                int hy = i % 2 == 0 ? road - H - 3 - rng.Next(2, 9) : road + 3 + rng.Next(1, 7);
                // Room round it, and ground in front for the witch and her visitors.
                if (!Dungeons.Site(w, hx - 1, hy - 1, W + 2, H + 3, old)) continue;
                Dungeons.Clear(w, hx - 1, hy - 1, W + 2, H + 3);
                var hut = new Building(BuildingKind.WitchHut, hx, hy, W, H);
                w.AddBuilding(hut);
                if (hy < road) Dungeons.PathTo(w, hut, road);
                Dress(w, rng, hut);
                return true;
            }
        }
        return false;
    }

    /// <summary>Toadstools and reeds round the hut, with a ring of white flowers.</summary>
    static void Dress(World w, Random rng, Building hut)
    {
        for (int y = hut.Y - 2; y <= hut.Y + H + 2; y++)
            for (int x = hut.X - 2; x <= hut.X + W + 1; x++)
            {
                if (!w.InBounds(x, y) || !w.IsClear(x, y) || w.BuildingAt(x, y) != null || w.Layout.Owns(x, y)) continue;
                if (x >= hut.X - 1 && x <= hut.X + W && y >= hut.Y - 1 && y <= hut.Y + H + 1) continue; // the yard stays open
                if (w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand)) continue;
                double r = rng.NextDouble();
                if (r < 0.16) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Mushroom, rng.Next(3));
                else if (r < 0.26) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Flower, 2);
            }
    }

    /// <summary>The nearest hut to a column, if the valley has one.</summary>
    public static Building? Nearest(World w, int x) =>
        w.Buildings.Where(b => b.Kind == BuildingKind.WitchHut).OrderBy(b => Math.Abs(b.X - x)).FirstOrDefault();
}
