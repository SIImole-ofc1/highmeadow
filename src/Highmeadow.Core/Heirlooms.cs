namespace Highmeadow.Core;

/// <summary>
/// The things there's only one of: what the valley's people give for the hardest of their quests (see
/// <see cref="Quests.Treasures"/>). Some work from the bag for as long as they're carried, some are used from the
/// hand, and some stand on the farm. They can be put in a chest, but never sold, given away, dropped or lost.
/// </summary>
public static class Heirlooms
{
    // Tobiah, Marigold and Bruno: for the fields.
    public const string Crate = "tobiahs_crate", Turnip = "golden_turnip_seeds", Gloves = "marigolds_gloves", Everbloom = "everbloom",
        Satchel = "seed_satchel", Bean = "last_bean";
    // Hanne, Dorran and Aldous: for the kitchen, the quarry and the road.
    public const string Oven = "little_oven", Loaf = "endless_loaf", Hammer = "masterhammer", Stone = "travelling_stone";
    // Brannock, Ysolde and Baba Yaga: for the woods and the night.
    public const string Bow = "grandfathers_bow", Whistle = "badger_whistle", Shield = "wyns_shield", Dawn = "dawnbreaker",
        Moon = "little_moon", Broom = "flying_broom";
    // Ilse and Vesna: for the dark, and for everybody who can't sit still.
    public const string Lighthouse = "small_lighthouse", Cloak = "night_cloak", Boots = "dancing_boots", Bells = "eleven_bells", Fiddle = "second_fiddle";

    /// <summary>What the golden turnip and the beanstalk give.</summary>
    public const string GoldenTurnip = "golden_turnip", GoldenBean = "golden_bean";

    /// <summary>Nights with water a golden turnip takes.</summary>
    public const int TurnipNights = 7;
    /// <summary>Nights until the beanstalk is past the roof, and then between one lot of beans and the next.</summary>
    public const int StalkNights = 3, BeanNights = 3;
    /// <summary>How far round the everbloom things grow in any season, in tiles.</summary>
    public const int BloomReach = 4;
    /// <summary>Seconds Wyn's shield wants to get its breath back after a blow.</summary>
    public const float ShieldSeconds = 12;
    /// <summary>What the badger digs up in a day at most.</summary>
    public const int DigsADay = 8;
    /// <summary>How far the small lighthouse keeps everything with teeth away, in pixels, and the seconds its light takes to go round.</summary>
    public const float LighthouseReach = 190, LighthouseTurn = 5.2f;
    /// <summary>At night and under the night cloak: how near a monster must be to see who's in it, in pixels.</summary>
    public const float CloakSight = 58;
    /// <summary>What a dance in the red boots gives back, and how often.</summary>
    public const int DanceEnergy = 6, DanceSeconds = 4;
    /// <summary>The eleven bells: how far off they're heard, how long everything dances (a boss can stop sooner), and how long until they'll do it again.</summary>
    public const float BellsReach = 130, BellsDance = 6, BellsBossDance = 2.5f, BellsRest = 45;

    /// <summary>One of the two that grow by themselves, a night at a time (counted in the thing's Variant).</summary>
    public static bool Grows(string? item) => item is Turnip or Bean;

    /// <summary>There's something on it to pick.</summary>
    public static bool Ripe(in WorldObject o) => o.Type == ObjType.Placed && o.Item switch
    {
        Turnip => o.Variant >= TurnipNights,
        Bean => o.Variant >= StalkNights + BeanNights,
        _ => false,
    };

    /// <summary>A night goes by for it. (The turnip only grows when it's had water.)</summary>
    public static void Night(ref WorldObject o, bool watered)
    {
        if (o.Type != ObjType.Placed || !Grows(o.Item) || Ripe(o)) return;
        if (o.Item == Turnip && !watered) return;
        o.Variant++;
    }

    /// <summary>What it looks like while there's nothing on it yet.</summary>
    public static string NotYet(in WorldObject o, bool watered)
    {
        static string Nights(int n) => n == 1 ? "tomorrow" : $"in {n} nights";
        if (o.Item == Turnip)
        {
            int left = TurnipNights - o.Variant;
            return watered ? $"It's humming to itself down there. A golden turnip {Nights(left)}." : $"It's thirsty. {left} more night{(left == 1 ? "" : "s")} with water, and there'll be a golden turnip.";
        }
        if (o.Variant < StalkNights) return $"It's leaning up at the sky. Past the roof {Nights(StalkNights - o.Variant)}.";
        return $"The pods are still green. Golden beans {Nights(StalkNights + BeanNights - o.Variant)}.";
    }

    /// <summary>Whose it was, for the line under its name.</summary>
    public static string GivenBy(string id) => Quests.From(id) switch
    {
        null => "One of a kind",
        "witch" => "One of a kind, from Baba Yaga",
        var folk => $"One of a kind, from {char.ToUpperInvariant(folk[0])}{folk[1..]}",
    };
}
