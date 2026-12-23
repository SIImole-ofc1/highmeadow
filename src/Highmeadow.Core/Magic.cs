namespace Highmeadow.Core;

/// <summary>
/// A spell a staff casts. Bolts fly (Speed pixels a second, for Range pixels) and hit the first
/// monster in their way; a fireball bursts over Blast pixels; mending and blooming work on the spot.
/// </summary>
public sealed record SpellDef(string Id, string Name, int Cost, int Damage, float Speed, float Range, float Blast, string Description)
{
    /// <summary>Flies across the ground, as opposed to working where the farmer stands or aims.</summary>
    public bool Flies => Speed > 0;

    /// <summary>Real magic, paid for with mana. An arrow isn't, and nor is the light that comes off Dawnbreaker.</summary>
    public bool Magic => Cost > 0;

    /// <summary>Goes on through what it hits, along the whole of its way.</summary>
    public bool Pierces { get; init; }
}

/// <summary>The spells, and the magic numbers: how much mana there is and how fast it comes back.</summary>
public static class Spells
{
    public static readonly SpellDef Spark = new("spark", "Spark", 4, 3, 260, 170, 0, "A quick crackling bolt.");
    public static readonly SpellDef Fireball = new("fireball", "Fireball", 10, 5, 170, 150, 26, "A ball of fire that bursts on everything nearby.");
    public static readonly SpellDef Frost = new("frost", "Frost Shard", 7, 3, 220, 160, 0, "An icy shard. Whatever it hits slows to half speed for a while.");
    public static readonly SpellDef Mend = new("mend", "Mending", 18, 0, 0, 0, 0, "Mends two hearts.");
    public static readonly SpellDef Bloom = new("bloom", "Bloom", 20, 0, 0, 0, 0, "The crops on and around the patch you aim at grow a step. Each crop only once a day.");

    public static readonly IReadOnlyList<SpellDef> All = new[] { Spark, Fireball, Frost, Mend, Bloom };

    /// <summary>What Brannock's grandfather's bow shoots: no mana, no shouting.</summary>
    public static readonly SpellDef Arrow = new("arrow", "Arrow", 0, 9, 360, 240, 0, "A straight, quiet arrow.");

    /// <summary>What goes with every swing of Dawnbreaker: a wave of morning light, through a whole row of them.</summary>
    public static readonly SpellDef Dawn = new("dawn", "First Light", 0, 9, 230, 132, 0, "A wave of morning light that goes on through whatever it hits.") { Pierces = true };

    public static SpellDef? Get(string? id) => id == Arrow.Id ? Arrow : id == Dawn.Id ? Dawn : All.FirstOrDefault(s => s.Id == id);

    /// <summary>Mana to begin with; the Deep Well perk adds more.</summary>
    public const int BaseMana = 60;

    /// <summary>Seconds for an empty well of mana to fill up again by itself (half that with Quick Mind).</summary>
    public const float RefillSeconds = 40;

    /// <summary>Health a mending spell gives back: two hearts, three with Spellcraft.</summary>
    public const int MendHp = 20;

    /// <summary>How long a frost shard slows what it hits, in seconds.</summary>
    public const float ChillSeconds = 3.5f;
}
