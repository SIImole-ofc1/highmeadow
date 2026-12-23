namespace Highmeadow.Core;

/// <summary>
/// The looks of the villagers' cottages. The first four are the old mixed looks; after them come
/// regional styles from around Europe, two of each. Every village keeps to one region, so each
/// has its own character: half-timbered German houses, whitewashed Ukrainian cottages under
/// thatch, Polish highland log houses and so on.
/// </summary>
public static class HouseStyles
{
    /// <summary>How many of the old mixed looks come first.</summary>
    public const int Mixed = 4;
    /// <summary>Looks for each region: the same style in two colourings.</summary>
    public const int Variants = 2;

    public const int German = 0, Ukrainian = 1, Polish = 2, Dutch = 3, Nordic = 4, Alpine = 5, Mediterranean = 6;
    public static readonly string[] Regions = { "German", "Ukrainian", "Polish", "Dutch", "Nordic", "Alpine", "Mediterranean" };

    public static int Count => Mixed + Regions.Length * Variants;
    /// <summary>What villages are called there.</summary>
    public static IReadOnlyList<string> NamesOf(int region) => Names[region];
    public static int Of(int region, int variant) => Mixed + region * Variants + variant;
    public static int RegionOf(int style) => style < Mixed ? -1 : (style - Mixed) / Variants;
    public static int VariantOf(int style) => style < Mixed ? 0 : (style - Mixed) % Variants;

    /// <summary>"A German village", "A Nordic cottage", or null for a village from before there were regions.</summary>
    public static string? Describe(VillageSite v) =>
        v.Region < 0 || v.Region >= Regions.Length ? null : $"{(Regions[v.Region][0] is 'A' or 'E' or 'I' or 'O' or 'U' ? "An" : "A")} {Regions[v.Region]} {(v.Houses.Count > 1 ? "village" : "cottage")}";

    /// <summary>
    /// A region for a village at column x: picked by the place itself (so the same seed always
    /// gives the same), but not the same as either neighbour's if it can help it.
    /// </summary>
    public static int PickRegion(WorldLayout l, int x, int y)
    {
        // The country picked for the whole valley when it was made.
        if (l.HouseRegion >= 0 && l.HouseRegion < Regions.Length) return l.HouseRegion;
        var near = l.Villages.Where(v => v.Region >= 0 && v.X != x).OrderBy(v => Math.Abs(v.X - x)).Take(2).Select(v => v.Region).ToHashSet();
        int start = Seeds.Mix(x, y, 4040) % Regions.Length;
        for (int i = 0; i < Regions.Length; i++)
        {
            int r = (start + i) % Regions.Length;
            if (!near.Contains(r)) return r;
        }
        return start;
    }

    /// <summary>Gives every house in the village its region's style, the two colourings mixed along the row.</summary>
    public static void Apply(World w, VillageSite v)
    {
        if (v.Region < 0) return;
        foreach (int id in v.Houses)
            if (w.BuildingById(id) is { Kind: BuildingKind.VillagerHouse } b)
                b.Style = Of(v.Region, Seeds.Mix(b.X, b.Y, 55) % Variants);
    }

    /// <summary>
    /// Settles a new village into its region: the region, a name from there, and its houses' look.
    /// <paramref name="used"/> holds the names taken already, this village's old one included.
    /// </summary>
    public static void Settle(World w, VillageSite v, ISet<string> used)
    {
        v.Region = PickRegion(w.Layout, v.X, v.Y);
        var names = Names[v.Region];
        int start = Seeds.Mix(v.X, v.Y, 4141) % names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            string n = names[(start + i) % names.Length];
            if (used.Contains(n)) continue;
            used.Remove(v.Name);
            used.Add(n);
            v.Name = n;
            break;
        }
        Apply(w, v);
    }

    /// <summary>
    /// For a valley made before there were regions: each village gets one, so its cottages take on
    /// that look. Their names stay as they were. Returns how many villages changed.
    /// </summary>
    public static int Upgrade(World w)
    {
        int n = 0;
        foreach (var v in w.Layout.Villages.OrderBy(v => v.X))
        {
            if (v.Region >= 0) continue;
            v.Region = PickRegion(w.Layout, v.X, v.Y);
            Apply(w, v);
            n++;
        }
        return n;
    }

    // Made-up place names in the spirit of each region, in plain letters the game's font has.
    static readonly string[][] Names =
    {
        new[] { "Lindenbach", "Rosenfeld", "Eichenau", "Tannhof", "Birkenwald", "Muhlental", "Sonnenberg", "Hasenbrunn", "Kirschdorf", "Wiesental", "Falkenstein", "Ahornfeld" },
        new[] { "Sonyachne", "Vyshneve", "Kalynivka", "Verbivka", "Zelenyi Hai", "Yablunivka", "Lypova Dolyna", "Sosnivka", "Maky", "Berezivka", "Barvinok", "Chereshneve" },
        new[] { "Jodlowa", "Brzozowka", "Lipowo", "Sosnowa Gora", "Wierzbno", "Debina", "Malinowo", "Zielonka", "Kalinowo", "Grzybowo", "Jagodne", "Bukowina Mala" },
        new[] { "Molendam", "Tulpenhoek", "Waterveld", "Lindewijk", "Zonnedijk", "Kleibroek", "Appelhof", "Vlietwold", "Rietmeer", "Bloemendijk", "Eendvoort", "Gansoord" },
        new[] { "Fjellvik", "Granstad", "Bjorkdal", "Elvnes", "Lingby", "Tallmo", "Sjohamn", "Rimfrost", "Ulvsund", "Mossberg", "Ravnholt", "Solvik" },
        new[] { "Edelbach", "Bergli", "Gamsalp", "Sonnmatt", "Lerchwald", "Hochmatt", "Enzianboden", "Schneeberg", "Glockenalp", "Murmelstein", "Kuhweid", "Bachtal" },
        new[] { "Olivella", "Casalbianca", "Montesole", "Rosmarina", "Vignale", "Limonaia", "Fontebella", "Torremare", "Bellacosta", "Solcamino", "Ulivo Alto", "Porta Luce" },
    };
}
