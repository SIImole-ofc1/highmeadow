namespace Highmeadow.Core;

/// <summary>How hard a world is.</summary>
public enum Difficulty { Relaxed, Normal, Hard }

/// <summary>How quickly watered crops come on.</summary>
public enum Growth { Slow, Normal, Fast }

/// <summary>How often it rains (or snows).</summary>
public enum Rainfall { Dry, Normal, Wet }

/// <summary>How often something turns up along the valley. Big is how it always was before there was a choice (1.1.40).</summary>
public enum Often { Big, Medium, Small }

/// <summary>How wide each kind of land is before the next one begins.</summary>
public enum BiomeSize { Small, Big, Giant, Titanic }

/// <summary>
/// The choices made when a world begins: the season it starts in, the gold in the farmer's pocket,
/// how hard it is, and whether the farmer keeps what they carry when they faint.
/// </summary>
public sealed class WorldRules
{
    /// <summary>
    /// Creative: everything is free and never runs out, the farmer can't be hurt, and a cheat window
    /// gives any item, any speed, flight, the time and the weather.
    /// </summary>
    public bool Creative { get; set; }

    public Season StartSeason { get; set; } = Season.Spring;
    public int StartGold { get; set; } = 500;
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>
    /// On: the farmer wakes at home with everything they carried. Off: it all stays behind in
    /// satchels where they fainted, to go back for.
    /// </summary>
    public bool KeepItems { get; set; } = true;

    /// <summary>The day the world began, counted as <see cref="GameClock.TotalDays"/> counts.</summary>
    public int StartDay { get; set; } = 1;

    public static readonly int[] GoldChoices = { 0, 100, 250, 500, 1000, 2500, 5000 };

    /// <summary>Real minutes from waking at 6 am to 2 am. The clock runs slower or faster to match.</summary>
    public int DayMinutes { get; set; } = 15;
    public static readonly int[] DayChoices = { 10, 15, 20, 30 };

    /// <summary>How quickly watered crops grow: on Slow they sometimes skip a night, on Fast they often grow two steps.</summary>
    public Growth CropGrowth { get; set; } = Growth.Normal;

    /// <summary>What the shipping bin pays, in percent of the usual price (before Hard's cut).</summary>
    public int PricePercent { get; set; } = 100;
    public static readonly int[] PriceChoices = { 50, 75, 100, 125, 150 };

    public Rainfall Rain { get; set; } = Rainfall.Normal;

    /// <summary>Begin with copper hoe and watering can, and some wood and stone to build with.</summary>
    public bool HandyStart { get; set; }

    /// <summary>Monsters grow tougher, harder-hitting and more numerous as the farmer levels up.</summary>
    public bool GrowingMonsters { get; set; } = true;

    /// <summary>
    /// The country the valley's houses are built in, home village and all (see <see cref="HouseStyles.Regions"/>),
    /// or -1 for every village its own.
    /// </summary>
    public int HouseRegion { get; set; } = -1;

    /// <summary>How far every wood, marsh and flower field goes on: twice as far as usual, four times, or eight.</summary>
    public BiomeSize Lands { get; set; }

    /// <summary>How often there's a village, a castle, a crypt and a witch's hut on the way along the valley.</summary>
    public Often Villages { get; set; }
    public Often Castles { get; set; }
    public Often Crypts { get; set; }
    public Often Witches { get; set; }

    /// <summary>How much slower the clock runs than usual: 2 for a 30-minute day.</summary>
    public double ClockPace => Math.Clamp(DayMinutes, 5, 60) / 15.0;

    /// <summary>How likely a rainy (or snowy) day is, next to usual.</summary>
    public double RainScale => Rain switch { Rainfall.Dry => 0.45, Rainfall.Wet => 1.7, _ => 1 };

    /// <summary>How much a monster's blow hurts, next to normal.</summary>
    public float MonsterDamage => Difficulty switch { Difficulty.Relaxed => 0.5f, Difficulty.Hard => 2f, _ => 1 };

    /// <summary>How many monsters come out at once, next to normal.</summary>
    public float MonsterNumbers => Difficulty switch { Difficulty.Relaxed => 0.6f, Difficulty.Hard => 2f, _ => 1 };

    /// <summary>How much health monsters have, next to normal.</summary>
    public float MonsterToughness => Difficulty switch { Difficulty.Relaxed => 0.8f, Difficulty.Hard => 1.6f, _ => 1 };

    /// <summary>How quick monsters are (on their feet and in their wind-ups), next to normal.</summary>
    public float MonsterPace => Difficulty switch { Difficulty.Relaxed => 0.9f, Difficulty.Hard => 1.25f, _ => 1 };

    /// <summary>The chance a monster is a champion: bigger, twice as tough, hitting half as hard again.</summary>
    public double ChampionChance => Difficulty switch { Difficulty.Relaxed => 0, Difficulty.Hard => 0.15, _ => 0.04 };

    /// <summary>When the night's monsters come out, in minutes after midnight: at nine, or as soon as night falls on Hard.</summary>
    public int MonsterHourIn(Season season) => Difficulty switch
    {
        Difficulty.Relaxed => 22 * 60,
        Difficulty.Hard => Math.Min(21 * 60, GameClock.NightStartIn(season)),
        _ => 21 * 60,
    };

    /// <summary>Hard monsters come from the first night, without the easy nights to get ready.</summary>
    public bool NoGraceNights => Difficulty == Difficulty.Hard;

    /// <summary>Does the torch in the farmer's hand scare slimes off? Not on Hard: only lamps and fires do.</summary>
    public bool TorchScares => Difficulty != Difficulty.Hard;

    /// <summary>How much of the farmer's health a night's sleep gives back: half on Hard, the rest needs food.</summary>
    public float SleepMends => Difficulty == Difficulty.Hard ? 0.5f : 1;

    /// <summary>What the shipping bin pays, next to normal.</summary>
    public float ShippingPays => (Difficulty == Difficulty.Hard ? 0.8f : 1) * Math.Clamp(PricePercent, 10, 500) / 100f;

    /// <summary>How much energy tools and work take, next to normal.</summary>
    public float Tiring => Difficulty switch { Difficulty.Relaxed => 0.75f, Difficulty.Hard => 1.25f, _ => 1 };

    /// <summary>The gold a neighbour takes for carrying a fainted (or passed out) farmer home.</summary>
    public int FaintFee(int gold) => Difficulty switch
    {
        Difficulty.Relaxed => 0,
        Difficulty.Hard => Math.Min(gold / 5, 1000),
        _ => Math.Min(gold / 10, 250),
    };

    public static string Describe(Difficulty d) => d switch
    {
        Difficulty.Relaxed => "Monsters hit softly and come out less, work tires you less, and fainting costs no gold.",
        Difficulty.Hard => "Monsters hit twice as hard, take more beating and come out in packs from dusk, unafraid of your torch. Champions roam. Sleep mends only half your hearts, shipping pays less, work tires you more, and fainting costs a fifth of your gold.",
        _ => "The valley as it's meant to be. Fainting costs a tenth of your gold (up to 250g).",
    };

    /// <summary>The seeds a farmer starts with: a crop that grows in the season they begin in.</summary>
    public static (string Seeds, int Count) StarterSeeds(Season s) => s switch
    {
        Season.Summer => ("sunflower_seeds", 10),
        Season.Fall => ("carrot_seeds", 15),
        Season.Winter => ("frost_kale_seeds", 8),
        _ => ("radish_seeds", 15),
    };

    public WorldRules Clone() => (WorldRules)MemberwiseClone();
}
