namespace Highmeadow.Core;

/// <summary>The superpowers. Nobody is born with one: each is learned, for a spark.</summary>
public enum Power : byte { Fire, Frost, Bolt, Quake, Dash, Stone, Heal, Blades, Stars, Hush, Rain, Wind }

/// <param name="Id">Its name in saves and dev menus.</param>
/// <param name="Colour">The light it gives off.</param>
/// <param name="Shade">The dark of its gem.</param>
/// <param name="Outside">It wants the open sky over it.</param>
public sealed record PowerDef(Power Kind, string Id, string Name, uint Colour, uint Shade, bool Outside = false);

/// <summary>
/// Twelve superpowers, of which a farmer carries four at most, each on a key of its own. They're learned and bettered with sparks:
/// every level brings one (from the second on), and so does the first boss of every kind that's beaten. A power
/// begins with a minute's rest between one use and the next, and can be made to come back quicker, four times, and to
/// work harder, twice.
/// </summary>
public static class Powers
{
    /// <summary>How many of them fit on the keys.</summary>
    public const int Slots = 4;

    public static readonly PowerDef[] All =
    {
        new(Power.Fire, "fire", "Fire Whirl", 0xFF8A3A, 0x8E2414),
        new(Power.Frost, "frost", "Winter's Breath", 0x9ADCFF, 0x2A5A9A),
        new(Power.Bolt, "bolt", "Chain Lightning", 0xFFF08A, 0x6A4AA8),
        new(Power.Quake, "quake", "Earthshaker", 0xE0A860, 0x5A3A20),
        new(Power.Dash, "dash", "Shadow Step", 0xB48AF0, 0x2E1E52),
        new(Power.Stone, "stone", "Stone Skin", 0xC8CCD0, 0x4A5058),
        new(Power.Heal, "heal", "Healing Light", 0xFFC0D0, 0xA83A5A),
        new(Power.Blades, "blades", "Blade Dance", 0xD8E8FF, 0x34588A),
        new(Power.Stars, "stars", "Starfall", 0xFFE27A, 0x28306E),
        new(Power.Hush, "hush", "The Still Hour", 0xA8F0DC, 0x1E5A5A),
        new(Power.Rain, "rain", "Rain Song", 0x7AB8FF, 0x20508A, Outside: true),
        new(Power.Wind, "wind", "Harvest Wind", 0xC8E87A, 0x3E6A24, Outside: true),
    };

    public static PowerDef Def(Power p) => All[(int)p];
    public static PowerDef? Get(string? id) => Array.Find(All, d => d.Id == id);

    /// <summary>The seconds it rests between one use and the next, by how often that has been bettered.</summary>
    public static readonly int[] Rests = { 60, 50, 40, 30, 20 };
    static readonly int[] QuickPrice = { 1, 1, 2, 2 }, StrongPrice = { 2, 3 };
    public const int LearnPrice = 1;
    public static int MostQuick => QuickPrice.Length;
    public static int MostStrong => StrongPrice.Length;

    /// <summary>What the next step costs, or 0 when there's none.</summary>
    public static int QuickCost(int quick) => quick < QuickPrice.Length ? QuickPrice[quick] : 0;
    public static int StrongCost(int strong) => strong < StrongPrice.Length ? StrongPrice[strong] : 0;

    /// <summary>All the sparks that have gone into a power so far.</summary>
    public static int Spent(int quick, int strong) => LearnPrice + QuickPrice.Take(quick).Sum() + StrongPrice.Take(strong).Sum();

    // ───────────────────────── What they do, by how strong they are (0 to 2) ─────────────────────────

    /// <summary>What a blow of it does, next to the fire whirl's first.</summary>
    public static float Might(Power p, int strong) => p switch
    {
        Power.Fire => At(strong, 1f, 1.35f, 1.7f), Power.Frost => At(strong, 0.4f, 0.55f, 0.7f), Power.Bolt => At(strong, 0.9f, 1.1f, 1.3f),
        Power.Quake => At(strong, 0.8f, 1f, 1.25f), Power.Dash => At(strong, 1f, 1.3f, 1.6f), Power.Blades => At(strong, 0.25f, 0.28f, 0.32f),
        Power.Stars => At(strong, 0.6f, 0.7f, 0.8f), _ => 0,
    };

    /// <summary>How far it reaches, in pixels; for the two that work the land, in tiles.</summary>
    public static float Reach(Power p, int strong) => p switch
    {
        Power.Fire => At(strong, 46, 52, 58), Power.Frost => At(strong, 84, 98, 112), Power.Bolt => At(strong, 130, 145, 160), Power.Quake => At(strong, 70, 84, 98),
        Power.Dash => At(strong, 90, 115, 140), Power.Heal => 96, Power.Blades => 30, Power.Stars => At(strong, 130, 145, 160), Power.Hush => At(strong, 190, 210, 230),
        Power.Rain => At(strong, 7, 10, 13), Power.Wind => At(strong, 5, 7, 9), _ => 0,
    };

    /// <summary>For how many seconds it works.</summary>
    public static float Lasts(Power p, int strong) => p switch
    {
        Power.Frost => At(strong, 4, 5, 6), Power.Quake => At(strong, 1.5f, 2, 2.5f), Power.Stone => At(strong, 5, 7, 9), Power.Blades => 8,
        Power.Hush => At(strong, 6, 8, 10), _ => 0,
    };

    /// <summary>How many: monsters the lightning goes through, blades, or falling stars.</summary>
    public static int Many(Power p, int strong) => p switch
    {
        Power.Bolt => 4 + 2 * strong, Power.Blades => 3 + strong, Power.Stars => 6 + 3 * strong, _ => 0,
    };

    /// <summary>How much of their health the light gives back.</summary>
    public static float Mends(int strong) => At(strong, 0.4f, 0.6f, 0.8f);

    /// <summary>A boss shakes off frost, a daze and the still hour much sooner.</summary>
    public const float ForBosses = 0.4f;
    /// <summary>How slowly things go in the still hour.</summary>
    public const float HushPace = 0.25f;

    static float At(int strong, float a, float b, float c) => strong switch { <= 0 => a, 1 => b, _ => c };

    /// <summary>What it does, in the words of its page.</summary>
    public static string Says(Power p, int strong)
    {
        int n = Many(p, strong);
        float t = Lasts(p, strong);
        return p switch
        {
            Power.Fire => "You whirl round in a storm of flames, and it burns everything close by.",
            Power.Frost => $"Ice goes out over the ground all round you, and monsters stand frozen for {t:0} seconds.",
            Power.Bolt => $"Lightning strikes the nearest monster and jumps on, through {n} of them.",
            Power.Quake => $"Both fists on the ground! It throws them back, breaks their shields and leaves them dazed for {t:0.#} seconds.",
            Power.Dash => "You're a shadow, and then you're somewhere else, right through whatever was in the way, sword first.",
            Power.Stone => $"Your skin turns to stone. For {t:0} seconds nothing can hurt you.",
            Power.Heal => $"A warm light gives you back {Mends(strong) * 100:0}% of your hearts, and friends beside you as well.",
            Power.Blades => $"{(n == 3 ? "Three" : n == 4 ? "Four" : "Five")} bright swords fly round you for {t:0} seconds and cut what comes near.",
            Power.Stars => $"{(n == 6 ? "Six" : n == 9 ? "Nine" : "Twelve")} stars fall out of the sky, each on a monster.",
            Power.Hush => $"Time holds its breath. For {t:0} seconds every monster is four times as slow, and you aren't.",
            Power.Rain => $"A cloud comes when you call and waters every bed {Reach(p, strong):0} tiles round you.",
            _ => $"A warm wind picks every ripe crop {Reach(p, strong):0} tiles round you and brings what lies about.",
        };
    }

    /// <summary>What it's like once it's stronger, in a few words.</summary>
    public static string Stronger(Power p, int strong) => p switch
    {
        Power.Fire or Power.Dash => $"{(Might(p, strong + 1) / Might(p, strong) - 1) * 100:0}% harder",
        Power.Frost or Power.Hush or Power.Stone => $"for {Lasts(p, strong + 1):0} seconds",
        Power.Quake => "harder and longer",
        Power.Bolt => $"{Many(p, strong + 1)} monsters, harder",
        Power.Heal => $"{Mends(strong + 1) * 100:0}% of your hearts",
        Power.Blades => $"{Many(p, strong + 1)} swords, sharper",
        Power.Stars => $"{Many(p, strong + 1)} stars, heavier",
        _ => $"{Reach(p, strong + 1):0} tiles round",
    };
}
