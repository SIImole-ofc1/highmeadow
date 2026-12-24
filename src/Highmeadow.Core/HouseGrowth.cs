namespace Highmeadow.Core;

/// <summary>
/// The villagers' own houses, the ones without a shop in them, grow: first by a second floor, then by a balcony, a roof
/// over the door and roses up the corner. In the farmer's own village it's the farmer who makes it possible, one house
/// after another (see <see cref="VillageWorks.Houses"/>), and the builders are at it for a couple of days. Out along the
/// road the villages see to it themselves: some houses have their second floor when the farmer first comes by, and the
/// others get it over the years, each in its own time.
/// </summary>
public static class HouseGrowth
{
    /// <summary>0: one floor. 1: two. 2: two, with a balcony, a porch and roses.</summary>
    public const int Most = 2;
    /// <summary>How long the builders are at a house in the home village.</summary>
    public const int BuildDays = 2;

    /// <summary>What a house costs to bring from one size to the next: gold, and what the builders need for it.</summary>
    public static readonly (int Gold, (string Item, int Count)[] Needs)[] Costs =
    {
        (2_500, new[] { ("wood", 80), ("stone", 40) }),
        (4_000, new[] { ("wood", 60), ("stone", 30), ("iron_bar", 4) }),
    };

    /// <summary>A house somebody just lives in.</summary>
    public static bool Ordinary(GameState s, Building b) =>
        b.Kind == BuildingKind.VillagerHouse && !s.Villagers.Any(v => v.HomeId == b.Id && v.KeepsShop);

    static VillageSite? Home(GameState s) => s.Outdoors.Layout.Villages.FirstOrDefault(v => v.Home);

    /// <summary>The ordinary houses of the home village, those by the square first.</summary>
    public static List<Building> Ours(GameState s)
    {
        if (Home(s) is not { } site || VillageWorks.Square(s.Outdoors) is not { } q) return new();
        return site.Houses.Select(s.Outdoors.BuildingById).OfType<Building>().Where(b => Ordinary(s, b))
            .OrderBy(b => Math.Abs(b.X + b.W / 2 - q.X - q.W / 2)).ThenBy(b => b.Id).ToList();
    }

    /// <summary>Whose turn it is: every house gets its second floor before the first gets a balcony. Null when there's nothing left to build.</summary>
    public static Building? Next(GameState s) => Ours(s).Where(b => b.Grown < Most && b.ReadyOn == 0).OrderBy(b => b.Grown).FirstOrDefault();

    /// <summary>Where the builders are.</summary>
    public static Building? AtWork(GameState s) => Ours(s).FirstOrDefault(b => b.ReadyOn > 0);

    /// <summary>"Ysolde's house", or "the empty house".</summary>
    public static string Whose(GameState s, Building b) => s.Villagers.FirstOrDefault(v => v.HomeId == b.Id)?.Name is { } n ? $"{n}'s house" : "the empty house";

    /// <summary>"tomorrow", "in two days".</summary>
    public static string When(GameState s, Building b) => b.ReadyOn - s.Clock.TotalDays <= 1 ? "tomorrow" : "in two days";

    /// <summary>What the next step is for a house: "a second floor".</summary>
    public static string What(Building b) => b.Grown == 0 ? "a second floor" : "a balcony, a porch and roses";

    /// <summary>Everything is there for the next house: the builders put up their scaffolding.</summary>
    public static Building? Begin(GameState s)
    {
        if (AtWork(s) != null || Next(s) is not { } b) return null;
        b.ReadyOn = s.Clock.TotalDays + BuildDays;
        return b;
    }

    /// <summary>Early in the morning, once the day has changed: the builders are done, and out along the road somebody else is.</summary>
    public static void Night(GameState s)
    {
        foreach (var b in Ours(s))
        {
            if (b.ReadyOn == 0 || s.Clock.TotalDays < b.ReadyOn) continue;
            b.ReadyOn = 0;
            b.Grown = Math.Min(Most, b.Grown + 1);
            foreach (var v in s.Villagers.Where(v => v.HomeId == b.Id)) s.Befriend(v, 10);
        }
        Settle(s);
    }

    /// <summary>How big a house out along the road is on a day. It follows from where it stands, and never gets smaller again.</summary>
    public static int SizeOn(int x, int y, int day)
    {
        int second = Seeds.Mix(x, y, 7301) % 260 - 90;              // (a third of them have it from the first day)
        int balcony = second + 40 + Seeds.Mix(x, y, 7302) % 120;
        return day >= balcony ? 2 : day >= second ? 1 : 0;
    }

    /// <summary>Gives the houses of all the other villages the size they have today. (When a world is made, opened, or has grown, and every night.)</summary>
    public static void Settle(GameState s)
    {
        var w = s.Outdoors;
        if (w.Layout.Villages.Count == 0) return;
        var shops = s.Villagers.Where(v => v.KeepsShop).Select(v => v.HomeId).ToHashSet();
        foreach (var v in w.Layout.Villages)
        {
            if (v.Home) continue;
            foreach (int id in v.Houses)
                if (w.BuildingById(id) is { Kind: BuildingKind.VillagerHouse } b) b.Grown = shops.Contains(id) ? 0 : SizeOn(b.X, b.Y, s.Clock.TotalDays);
        }
    }
}
