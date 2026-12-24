namespace Highmeadow.Core;

/// <summary>
/// The endless valley: when the farmer walks near either end of the map, another stretch grows
/// there, carrying on from what is already there. The road keeps its line, the land keeps its kind
/// for a while and then turns to new kinds; terraces, lakes, highlands, quarries, villages and
/// lone cottages turn up as they do in the first valley. It stays 50 tiles from top to bottom.
/// The same seed grows the same stretch, whichever way the farmer explores first.
/// </summary>
public static partial class WorldGen
{
    /// <summary>How many columns grow at a time.</summary>
    public const int Stretch = 160;

    /// <summary>How close to an end of the map the farmer gets before the next stretch grows there.</summary>
    public const int GrowWithin = 72;

    /// <summary>
    /// Adds a stretch of valley to the east or west end of the map. Returns the villages and cottages
    /// it made, which need villagers.
    /// </summary>
    public static List<VillageSite> Extend(World w, int seed, bool east)
    {
        const int n = Stretch;
        int x0 = east ? w.Width : w.MinX - n, x1 = x0 + n;
        int edge = east ? x0 - 1 : x1;  // the column already there, beside the new stretch
        int dir = east ? 1 : -1;        // the way the valley grows
        var rng = new Random(Seeds.Mix(seed, edge, east ? 101 : 202));
        var l = w.Layout;

        // What the end of the valley looks like now: the kind of land, how long it has run, the road.
        var edgeBiome = l.BiomeAt(edge);
        int sofar = 0;
        int times = Times(l.Lands);
        for (int x = edge; sofar < 120 * times && w.InBounds(x, Horizon) && l.BiomeAt(x) == edgeBiome; x -= dir) sofar++;
        int edgeRoad = l.RoadAt(edge);
        bool firstEnd = !l.Grown.Contains(east ? 1 : -1);

        // Column k out from the edge sits at index Col(k) of the stretch's arrays (which run west to east).
        int Col(int k) => east ? k : n - 1 - k;

        // The land carries on as it was until its stretch is done, then new kinds follow.
        var b = new Biome[n];
        var kind = edgeBiome;
        int left = Math.Max(0, RunLength(rng, kind) * times - sofar);
        for (int k = 0; k < n; k++)
        {
            if (left <= 0)
            {
                kind = Pick(rng, kind);
                left = RunLength(rng, kind) * times;
            }
            b[Col(k)] = kind;
            left--;
        }

        // Terraces, as in the first valley.
        var t1 = new int[n];
        var t2 = new int[n];
        for (int k = 0; k < n;)
        {
            var (run, target, high) = TerraceRun(rng, b[Col(k)], false);
            for (int j = 0; j < run && k < n; j++, k++)
            {
                t1[Col(k)] = target;
                t2[Col(k)] = high;
            }
        }
        var d1 = Ramp(t1);
        var d2 = Ramp(t2);
        for (int i = 0; i < n; i++)
        {
            d2[i] = Math.Min(d2[i], d1[i] - 4);
            if (d2[i] < 3) d2[i] = 0;
        }

        // The road carries on from where it was, winding the same way the whole valley long.
        var phase = new Random(Seeds.Mix(seed, 5, 505));
        double p1 = phase.NextDouble() * 10, p2 = phase.NextDouble() * 10;
        var road = new byte[n];
        int cur = edgeRoad, since = 0;
        for (int k = 0; k < n; k++)
        {
            int i = Col(k), x = x0 + i;
            double wave = 31 + 3.4 * Math.Sin(x * 0.012 + p1) + 1.9 * Math.Sin(x * 0.037 + p2);
            int lowest = Horizon + d1[i] + 6;
            int t = Math.Clamp((int)Math.Round(wave), lowest, Height - 10);
            since++;
            if (t != cur && since >= 4)
            {
                cur += Math.Sign(t - cur);
                since = 0;
            }
            cur = Math.Max(cur, lowest);
            road[i] = (byte)cur;
        }

        // Make room, and note the new stretch in the layout.
        int oldMin = w.MinX, oldMax = w.Width;
        var roadAll = new byte[oldMax - oldMin + n];
        var biomesAll = new byte[roadAll.Length];
        int start = Math.Min(oldMin, x0);
        for (int x = start; x < start + roadAll.Length; x++)
        {
            bool fresh = x >= x0 && x < x1;
            roadAll[x - start] = fresh ? road[x - x0] : (byte)l.RoadAt(x);
            biomesAll[x - start] = fresh ? (byte)b[x - x0] : (byte)l.BiomeAt(x);
        }
        w.Grow(Math.Min(oldMin, x0), Math.Max(oldMax, x1));
        l.Start = start;
        l.Road = roadAll;
        l.Biomes = biomesAll;
        l.Grown.Add(east ? 1 : -1);

        for (int x = x0; x < x1; x++)
            for (int y = 0; y < Height; y++)
                w.SetGround(x, y, y < Horizon ? Ground.Backdrop : Ground.Grass);

        // The first time, thin out the wall of forest that closed off this end of the first valley.
        if (firstEnd) OpenEnd(w, rng, edge, dir);

        var stairs = Terraces(w, rng, d1, d2, x0, x1);
        CarveRoad(w, x0, x1, dir);
        foreach (var (sx, sy) in stairs) PathDown(w, sx, sy + 1);
        Gravel(w, rng, x0, x1);
        Lakes(w, rng, b, d1, l.CabinDoorX, x0, x1, x0 + 2, x1 - 2);
        River(w, seed, x0, x1, l.CabinDoorX, StretchRiverChance);
        var villages = PlaceVillages(w, rng, b, l.CabinDoorX, x0, x1);
        PlaceLanterns(w, x0, x1);
        PlaceHorizonEdge(w, rng, x0, x1);
        PlaceBorderForest(w, rng, x0, x1, sides: false);
        // The last columns of the old end were left bare for this stretch to fill.
        PlaceWaterPlants(w, rng, east ? x0 - 1 : x0, east ? x1 : x1 + 1);
        ScatterWilds(w, rng, east ? x0 - 2 : x0, east ? x1 : x1 + 2);
        if (l.Ruins) Dungeons.PlaceRuins(w, seed, x0, x1);
        if (l.Witch) WitchHut.Place(w, seed, x0, x1, anyWoods: times > 1);
        if (l.Stables) Stables.Place(w, x0, x1);
        return villages;
    }

    static int RunLength(Random rng, Biome kind) => kind == Biome.Quarry ? rng.Next(32, 46) : rng.Next(42, 82);

    /// <summary>Opens a way through the thick forest that edged the first valley, so the road runs on into the next stretch.</summary>
    static void OpenEnd(World w, Random rng, int edge, int dir)
    {
        for (int c = 0; c < 4; c++)
        {
            int x = edge - dir * c;
            for (int y = Horizon + 1; y < Height - 3; y++)
                if (w.ObjectAt(x, y).Type is ObjType.Pine or ObjType.Birch or ObjType.Oak && rng.NextDouble() < (c < 2 ? 0.8 : 0.45))
                    w.ObjectAt(x, y) = default;
        }
    }
}
