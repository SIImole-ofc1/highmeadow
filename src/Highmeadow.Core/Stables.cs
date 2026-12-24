namespace Highmeadow.Core;

/// <summary>
/// The horse stand: one in every village along the road, with horses tied up at the rail, armour on pegs, and a basket of
/// puppies and kittens in the straw. Nobody stands behind it. The dealer is out with the herd, and there's a tin for the gold.
/// </summary>
public static class Stables
{
    public const int W = 6, H = 2;
    public const string Name = "Horse Stand";

    /// <summary>What's chalked on the board, another line every day.</summary>
    static readonly string[] Boards =
    {
        "Out with the herd. Gold in the tin, please.", "Take the horse you like. The horse decides if it's mutual.", "Back at some point.",
        "All horses fed. Whatever they say.", "Please don't pay in apples. They do the accounts.", "Kittens and puppies: ask them nicely.",
        "The grey one bites hats.", "Honest prices. Honest tin.",
    };
    public static string Board(int day) => Boards[day % Boards.Length];

    /// <summary>Which of the horses' colours are tied up at a stand on a day: two of them, just to look at.</summary>
    public static (Coat Left, Coat Right) Tied(Building b, int day)
    {
        var rng = new Random(Seeds.Mix(b.Id, day / 3, 9011));
        int a = rng.Next(Steeds.Coats.Count), c = (a + 1 + rng.Next(Steeds.Coats.Count - 1)) % Steeds.Coats.Count;
        return (Steeds.Coats[a], Steeds.Coats[c]);
    }

    /// <summary>
    /// Puts a stand in every village between two columns that has none yet, along the road, as near to its houses as there's
    /// room. Nothing of the farmer's is touched. Lone cottages do without. Returns how many went up.
    /// </summary>
    public static int Place(World w, int x0 = int.MinValue, int x1 = int.MaxValue, int? keepClear = null)
    {
        int put = 0;
        foreach (var v in w.Layout.Villages)
        {
            var houses = v.Houses.Select(w.BuildingById).OfType<Building>().ToList();
            if (houses.Count < 3 && !v.Home || houses.Count == 0) continue;
            int left = houses.Min(b => b.X), right = houses.Max(b => b.X + b.W);
            if (right < x0 || left > x1 || w.Buildings.Any(b => b.Kind == BuildingKind.HorseStand && b.X > left - 60 && b.X < right + 60)) continue;
            if (Spot(w, left, right, keepClear) is not { } at) continue;
            WorldGen.ClearFor(w, new TileRect(at.X - 1, at.Y - 1, W + 2, H + 3));
            w.AddBuilding(new Building(BuildingKind.HorseStand, at.X, at.Y, W, H));
            for (int x = at.X; x < at.X + W; x++)
                for (int y = at.Y + H; y < w.Layout.RoadAt(x); y++)
                    if (w.GroundAt(x, y) == Ground.Grass) w.SetGround(x, y, Ground.Path);
            put++;
        }
        return put;
    }

    static (int X, int Y)? Spot(World w, int left, int right, int? keepClear)
    {
        for (int d = 0; d < 46; d++)
            foreach (int x in new[] { right + 1 + d, left - W - 1 - d })
            {
                if (x < w.MinX + 4 || x + W + 4 > w.Width || keepClear is { } k && k > x - 4 && k < x + W + 4) continue;
                int road = w.Layout.RoadAt(x + W / 2);
                if (Math.Abs(w.Layout.RoadAt(x) - road) > 1 || Math.Abs(w.Layout.RoadAt(x + W - 1) - road) > 1) continue;
                // Above the road by choice, facing it; or else below, with its back to nobody.
                foreach (int y in new[] { road - H - 1, road + 4 })
                    if (WorldGen.IsFree(w, new TileRect(x - 1, y - 1, W + 2, H + 2))) return (x, y);
            }
        return null;
    }
}
