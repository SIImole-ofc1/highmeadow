namespace Highmeadow.Core;

public enum ClothingSlot { Hat, Top, Bottom, Shoes, Cloak }

/// <summary>
/// A piece of clothing. Style picks the shape (a cap or a straw hat, a tunic or a robe);
/// the two colours are 0xRRGGBB. Starter clothes can be picked when a new world is made;
/// the rest are sold by the travelling merchants.
/// </summary>
public sealed record ClothingDef(
    string Id,
    string Name,
    ClothingSlot Slot,
    int Style,
    uint Main,
    uint Trim,
    int Price,
    bool Starter,
    string Description)
{
    /// <summary>Only sewn at the tailor's loom, from your own sheep's wool: the travelling merchants never carry it.</summary>
    public bool Sewn { get; init; }
    /// <summary>What wearing it does, for the witch's magic clothes: each boost and how much.</summary>
    public (Boost Boost, float Amount)[] Powers { get; init; } = Array.Empty<(Boost, float)>();
    /// <summary>The power in plain words, for the shop and the backpack.</summary>
    public string Gift { get; init; } = "";
    /// <summary>Stitched with spells: sold only at the witch's hut in the marsh.</summary>
    public bool Magic => Powers.Length > 0;
}

public static class ClothingDb
{
    // Hat styles
    public const int Cap = 0, Beanie = 1, StrawHat = 2, WizardHat = 3, FeatherCap = 4, HornedHelm = 5, Circlet = 6, Hood = 7,
        Wreath = 8, Headscarf = 9, AlpineHat = 10, Beret = 11;
    // Top styles
    public const int Tunic = 0, Sweater = 1, Vest = 2, Robe = 3, Dress = 4, Jerkin = 5, Embroidered = 6, Overalls = 7, Bodice = 8;
    // Bottom styles
    public const int Trousers = 0, Shorts = 1, Skirt = 2, LongSkirt = 3;
    // Shoe styles
    public const int Boots = 0, FurBoots = 1, Clogs = 2;

    public static readonly IReadOnlyList<ClothingDef> All = new ClothingDef[]
    {
        new("cap_red", "Red Cap", ClothingSlot.Hat, Cap, 0xD9502F, 0x9E3322, 0, true, "A farmer's favourite."),
        new("beanie_blue", "Blue Beanie", ClothingSlot.Hat, Beanie, 0x4E7FC4, 0xE8EEF7, 0, true, "Warm ears all winter."),
        new("beanie_moss", "Moss Beanie", ClothingSlot.Hat, Beanie, 0x6B8A3A, 0xE3D9B0, 0, true, "Knitted by someone's gran."),
        new("straw_hat", "Straw Hat", ClothingSlot.Hat, StrawHat, 0xE8C46A, 0xB4462E, 220, false, "Shade for long summer days."),
        new("wizard_hat", "Starry Hat", ClothingSlot.Hat, WizardHat, 0x3B2F6B, 0xF2C14E, 650, false, "Pointy. Slightly magical. Probably."),
        new("feather_cap", "Feathered Cap", ClothingSlot.Hat, FeatherCap, 0x2F6B4A, 0xE7E2D2, 380, false, "For bold mountain rangers."),
        new("horned_helm", "Horned Helm", ClothingSlot.Hat, HornedHelm, 0x8E959C, 0xEDE3C8, 900, false, "Found in an old barrow. Smells like it."),
        new("silver_circlet", "Silver Circlet", ClothingSlot.Hat, Circlet, 0xC9D3DD, 0x7FD1F2, 1200, false, "A crystal set in old silver."),
        new("hood_shadow", "Shadow Hood", ClothingSlot.Hat, Hood, 0x2B2433, 0x4A3D57, 520, false, "Nobody sees you coming."),
        new("cap_blue", "Blue Cap", ClothingSlot.Hat, Cap, 0x3F6FB0, 0xE8EEF7, 0, true, "Keeps the sun out of your eyes."),
        new("headscarf_red", "Red Headscarf", ClothingSlot.Hat, Headscarf, 0xC0392B, 0xF2D04E, 0, true, "Tied at the back, the way grandmother did it."),
        new("beanie_red", "Striped Beanie", ClothingSlot.Hat, Beanie, 0xB23A32, 0xF0E6D2, 150, false, "Red and white, like a winter candy."),
        new("straw_hat_blue", "Ribboned Straw Hat", ClothingSlot.Hat, StrawHat, 0xE8C46A, 0x3F6FB0, 240, false, "With a blue ribbon for market day."),
        new("flower_wreath", "Flower Wreath", ClothingSlot.Hat, Wreath, 0x4E9A3C, 0x2F6A2C, 260, false, "Woven from meadow flowers on a summer evening."),
        new("headscarf_blue", "Blue Headscarf", ClothingSlot.Hat, Headscarf, 0x3E5A9A, 0xF2ECE2, 200, false, "Deep blue with a white border."),
        new("alpine_hat", "Alpine Felt Hat", ClothingSlot.Hat, AlpineHat, 0x4A5A3A, 0xF2ECE2, 420, false, "Green felt with a proud white feather."),
        new("alpine_hat_grey", "Grey Felt Hat", ClothingSlot.Hat, AlpineHat, 0x6E6A66, 0x3E6A2A, 380, false, "A hunter's hat with a sprig of pine."),
        new("beret_red", "Red Beret", ClothingSlot.Hat, Beret, 0xA8322A, 0x6E1E1A, 280, false, "Tilted just so."),
        new("beret_navy", "Navy Beret", ClothingSlot.Hat, Beret, 0x2C3566, 0x1C2244, 280, false, "For painting the mountains."),

        new("tunic_green", "Green Tunic", ClothingSlot.Top, Tunic, 0x5C8F3E, 0x3E6A2A, 0, true, "Plain and practical."),
        new("tunic_blue", "Blue Tunic", ClothingSlot.Top, Tunic, 0x3F6FB0, 0x2B4E82, 0, true, "The colour of the lake."),
        new("sweater_cream", "Cream Sweater", ClothingSlot.Top, Sweater, 0xE9DFC8, 0xB9A98A, 0, true, "Thick wool, a little itchy."),
        new("vest_brown", "Leather Vest", ClothingSlot.Top, Vest, 0x7A4A2A, 0xE8E0CF, 0, true, "Over a clean linen shirt."),
        new("sweater_red", "Holly Sweater", ClothingSlot.Top, Sweater, 0xB23A32, 0xF0E6D2, 320, false, "Stripes for the long nights."),
        new("tunic_black", "Raven Tunic", ClothingSlot.Top, Tunic, 0x2A2730, 0x6E5A8A, 360, false, "Dark as the pass at midnight."),
        new("robe_night", "Night Robe", ClothingSlot.Top, Robe, 0x2C3566, 0xF2C14E, 700, false, "Embroidered with tiny stars."),
        new("dress_rose", "Rose Dress", ClothingSlot.Top, Dress, 0xC85A7A, 0xF4D7DF, 480, false, "Twirls nicely."),
        new("jerkin", "Ranger Jerkin", ClothingSlot.Top, Jerkin, 0x5A4630, 0x9C7A4A, 560, false, "Studded leather for the wild roads."),
        new("tunic_ochre", "Ochre Tunic", ClothingSlot.Top, Tunic, 0xC9922E, 0x8A5A22, 0, true, "The colour of fields in late summer."),
        new("embroidered_shirt", "Embroidered Shirt", ClothingSlot.Top, Embroidered, 0xF4F0E6, 0xC0392B, 520, false, "White linen stitched with red patterns by hand."),
        new("embroidered_blue", "Blue-Stitched Shirt", ClothingSlot.Top, Embroidered, 0xF4F0E6, 0x2B4E82, 520, false, "White linen with blue and black stitching."),
        new("sweater_nordic", "Snowflake Sweater", ClothingSlot.Top, Sweater, 0x2B4E82, 0xF2ECE2, 380, false, "Knitted with snowflakes for the long fjord winters."),
        new("sweater_moss", "Moss Sweater", ClothingSlot.Top, Sweater, 0x5E7A3A, 0xD9C99A, 300, false, "Soft, green and warm as a forest floor."),
        new("overalls_denim", "Denim Overalls", ClothingSlot.Top, Overalls, 0x3E5A8A, 0xD9C9A6, 340, false, "Bib and braces over a work shirt."),
        new("overalls_brown", "Canvas Overalls", ClothingSlot.Top, Overalls, 0x8A6A44, 0xC0392B, 340, false, "Brown canvas over a red checked shirt."),
        new("bodice_green", "Laced Bodice", ClothingSlot.Top, Bodice, 0x2F6B4A, 0xF4F0E6, 560, false, "A green bodice over a puffed white blouse."),
        new("bodice_red", "Red Laced Bodice", ClothingSlot.Top, Bodice, 0xA8322A, 0xF4F0E6, 560, false, "Bright red, for dancing at the harvest fair."),
        new("dress_blue", "Cornflower Dress", ClothingSlot.Top, Dress, 0x5A7FC8, 0xE8EEF7, 480, false, "The blue of a summer field's edge."),
        new("dress_sun", "Sunflower Dress", ClothingSlot.Top, Dress, 0xE8B83A, 0xF4EAD0, 480, false, "Bright as a July morning."),
        new("vest_black", "Black Vest", ClothingSlot.Top, Vest, 0x2A2730, 0xE8E0CF, 300, false, "Sharp enough for a village wedding."),

        new("trousers_brown", "Brown Trousers", ClothingSlot.Bottom, Trousers, 0x6A4A32, 0x4E3423, 0, true, "Patched at the knees."),
        new("trousers_blue", "Blue Trousers", ClothingSlot.Bottom, Trousers, 0x3E5A8A, 0x2C4166, 0, true, "Sturdy work trousers."),
        new("skirt_green", "Green Skirt", ClothingSlot.Bottom, Skirt, 0x4E7A3A, 0x36582A, 0, true, "Good for walking the meadow."),
        new("shorts_tan", "Tan Shorts", ClothingSlot.Bottom, Shorts, 0xC4A36E, 0x9A7C4E, 180, false, "For the three hot days of summer."),
        new("trousers_black", "Black Trousers", ClothingSlot.Bottom, Trousers, 0x2A2730, 0x1C1A20, 260, false, "Smart enough for the city."),
        new("skirt_plum", "Plum Skirt", ClothingSlot.Bottom, Skirt, 0x6B3A6E, 0x4A2850, 300, false, "Deep purple wool."),
        new("long_skirt_blue", "Long Blue Skirt", ClothingSlot.Bottom, LongSkirt, 0x2B4E82, 0xF2ECE2, 0, true, "Down to the ankles, with a white hem."),
        new("trousers_green", "Green Trousers", ClothingSlot.Bottom, Trousers, 0x4E6A3A, 0x36502A, 220, false, "Hard-wearing and the colour of moss."),
        new("shorts_navy", "Navy Shorts", ClothingSlot.Bottom, Shorts, 0x2C3566, 0x1C2244, 180, false, "For hiking up to the lakes."),
        new("skirt_red", "Red Skirt", ClothingSlot.Bottom, Skirt, 0xA8322A, 0x6E1E1A, 260, false, "Swishes when you walk."),
        new("long_skirt_red", "Long Red Skirt", ClothingSlot.Bottom, LongSkirt, 0xA8322A, 0xF2C14E, 360, false, "With a golden band at the hem."),
        new("long_skirt_black", "Long Black Skirt", ClothingSlot.Bottom, LongSkirt, 0x2A2730, 0xD9435E, 400, false, "Embroidered roses round the hem."),

        new("boots_brown", "Brown Boots", ClothingSlot.Shoes, 0, 0x5A3A22, 0x3A2416, 0, true, "Broken in already."),
        new("boots_black", "Black Boots", ClothingSlot.Shoes, 0, 0x2E2A30, 0x1A181C, 0, true, "Polished, mostly."),
        new("boots_red", "Red Boots", ClothingSlot.Shoes, 0, 0xA8322A, 0x6E1E1A, 240, false, "You'll be seen from the peaks."),
        new("boots_fur", "Fur Boots", ClothingSlot.Shoes, 1, 0xD8CBB0, 0x8A6A4A, 340, false, "Toasty in the deepest snow."),
        new("boots_tan", "Tan Boots", ClothingSlot.Shoes, Boots, 0xA8794A, 0x7A5432, 0, true, "Soft leather, laced to the ankle."),
        new("clogs", "Wooden Clogs", ClothingSlot.Shoes, Clogs, 0xE0B880, 0xA87A48, 200, false, "Clack, clack, clack along the canal."),
        new("boots_green", "Green Boots", ClothingSlot.Shoes, Boots, 0x3E6A3A, 0x2A4A28, 240, false, "Made for wet spring meadows."),

        new("cloak_red", "Red Cloak", ClothingSlot.Cloak, 0, 0xA8322A, 0x6E1E1A, 600, false, "Flaps dramatically in the wind."),
        new("cloak_forest", "Forest Cloak", ClothingSlot.Cloak, 0, 0x3E5E34, 0x2A4224, 520, false, "Smells of pine needles."),
        new("cloak_shadow", "Shadow Cloak", ClothingSlot.Cloak, 0, 0x2B2433, 0x17131C, 800, false, "Woven from a moonless night."),

        // Sewn at the loom from wool.
        new("wool_beanie", "Wool Beanie", ClothingSlot.Hat, Beanie, 0xEDE4D0, 0xB9A98A, 260, false, "Undyed wool from your own flock.") { Sewn = true },
        new("wool_hood", "Shepherd's Hood", ClothingSlot.Hat, Hood, 0x8A847A, 0x5E5A52, 340, false, "Grey wool, pulled up against the wind on the high pasture.") { Sewn = true },
        new("felt_hat", "Felted Hat", ClothingSlot.Hat, AlpineHat, 0x6A4A32, 0xE8C46A, 380, false, "Wool pressed into felt, with a golden band.") { Sewn = true },
        new("berry_beret", "Berry Beret", ClothingSlot.Hat, Beret, 0x4A3A8A, 0x2E245A, 320, false, "Dyed with blueberries, a deep purple-blue.") { Sewn = true },
        new("knit_sweater", "Hand-Knit Sweater", ClothingSlot.Top, Sweater, 0xD9CBB0, 0x8A6A4A, 420, false, "Cable stitches all down the front. Took all winter.") { Sewn = true },
        new("beet_sweater", "Beet-Red Sweater", ClothingSlot.Top, Sweater, 0x8A2440, 0xF0E0D0, 440, false, "Dyed in a pot of beets. Warm as a hearth.") { Sewn = true },
        new("sunny_sweater", "Sunflower Sweater", ClothingSlot.Top, Sweater, 0xE8B83A, 0x8A5A22, 440, false, "Dyed with sunflower petals, bright as noon.") { Sewn = true },
        new("shepherd_vest", "Shepherd's Vest", ClothingSlot.Top, Vest, 0xEDE4D0, 0x6A4A32, 360, false, "A fleece vest with the wool turned in.") { Sewn = true },
        new("wool_robe", "Woollen Robe", ClothingSlot.Top, Robe, 0x5A6A8A, 0xD9C99A, 520, false, "Long, soft and blue-grey, for quiet evenings.") { Sewn = true },
        new("wool_trousers", "Wool Trousers", ClothingSlot.Bottom, Trousers, 0x7A7268, 0x5A5450, 300, false, "Thick grey wool. The snow can't touch you.") { Sewn = true },
        new("wool_skirt", "Wool Skirt", ClothingSlot.Bottom, LongSkirt, 0x5A6A3A, 0xE8C46A, 340, false, "Long and moss green, with a yellow band.") { Sewn = true },
        new("felt_boots", "Felt Boots", ClothingSlot.Shoes, FurBoots, 0xC9BCA4, 0x6A5A48, 320, false, "Felted wool boots, silent on a wooden floor.") { Sewn = true },
        new("wool_cloak", "Shepherd's Cloak", ClothingSlot.Cloak, 0, 0x6E6A60, 0x4A4640, 560, false, "Heavy grey wool that sheds the rain.") { Sewn = true },
        new("berry_cloak", "Twilight Cloak", ClothingSlot.Cloak, 0, 0x3A3470, 0x241F4A, 620, false, "Dyed with blueberries to the colour of dusk.") { Sewn = true },
        new("cloak_royal", "Royal Cloak", ClothingSlot.Cloak, 0, 0x3B4FA8, 0xF2C14E, 1500, false, "Fit for a mountain queen or king."),
        new("cloak_plum", "Plum Cloak", ClothingSlot.Cloak, 0, 0x6B3A6E, 0x4A2850, 560, false, "Deep purple wool, lined with grey."),
        new("cloak_snow", "Snow Cloak", ClothingSlot.Cloak, 0, 0xE8EEF4, 0xA8B8CC, 900, false, "White as the high passes in January."),
        new("cloak_ochre", "Ochre Cloak", ClothingSlot.Cloak, 0, 0xC9922E, 0x8A5A22, 520, false, "Warm as a harvest evening."),

        // Magic, stitched by the witch in the marsh and sold nowhere else.
        new("star_hat", "Hat of a Thousand Stars", ClothingSlot.Hat, WizardHat, 0x2A2148, 0x8FF0C8, 2400, false, "Spun from a winter night. The stars on it move.")
            { Powers = new[] { (Boost.ManaRegen, 1f), (Boost.ManaSaver, 0.3f), (Boost.SpellPower, 2f) }, Gift = "Mana flows back twice as fast, spells cost a third less and hit harder." },
        new("owl_hood", "Owl-Eye Hood", ClothingSlot.Hat, Hood, 0x5A4632, 0xF2C14E, 1800, false, "Owl feathers round a pair of golden eyes.")
            { Powers = new[] { (Boost.NightSight, 1.5f), (Boost.Dodge, 0.15f) }, Gift = "See in the dark: a soft light goes with you at night. Dodge more blows." },
        new("ember_robe", "Ember Robe", ClothingSlot.Top, Robe, 0x6A1E22, 0xF2A23A, 3200, false, "Warm to the touch. Sparks fall from the hem.")
            { Powers = new[] { (Boost.FireWard, 1f), (Boost.SpinPower, 1f), (Boost.SpinRecharge, 1f) }, Gift = "Fire can't burn you. The fire whirl (F) burns twice as hot and comes back twice as fast." },
        new("hen_vest", "Golden Hen Vest", ClothingSlot.Top, Vest, 0xE8B83A, 0x8A3A22, 2600, false, "Stitched from the feathers of the hut's own hen.")
            { Powers = new[] { (Boost.GoldFind, 0.5f), (Boost.LootLuck, 0.3f), (Boost.SellPrice, 0.15f) }, Gift = "Gold finds you: richer purses, luckier loot and better prices." },
        new("frog_breeches", "Frogskin Breeches", ClothingSlot.Bottom, Trousers, 0x4A7A3A, 0xC9E07A, 2000, false, "Slippery, green and faintly croaking.")
            { Powers = new[] { (Boost.SwimSpeed, 0.6f), (Boost.EnergySaver, 0.25f) }, Gift = "Swim as fast as you walk. Work tires you a quarter less." },
        new("moon_skirt", "Moonthread Skirt", ClothingSlot.Bottom, LongSkirt, 0x2A3A6A, 0xC9D3F0, 2200, false, "Woven on a full moon. It shimmers when you walk.")
            { Powers = new[] { (Boost.HealthRegen, 6f), (Boost.Armor, 0.15f) }, Gift = "Wounds close by themselves, and blows land softer." },
        new("league_boots", "Seven-League Boots", ClothingSlot.Shoes, Boots, 0x6A3A2A, 0xF2C14E, 3000, false, "Each step goes a little further than it should.")
            { Powers = new[] { (Boost.MoveSpeed, 0.45f), (Boost.RollRest, 0.5f) }, Gift = "Run like the wind, and roll again sooner." },
        new("mire_boots", "Mire-Walker Boots", ClothingSlot.Shoes, Boots, 0x2E4A44, 0x7FE0C0, 3600, false, "The marsh water holds you up, as if it owed the boots a favour.")
            { Powers = new[] { (Boost.WaterWalk, 1f) }, Gift = "Walk on water: lakes, rivers and the deep marsh hold you up." },
        new("feather_mantle", "Feather Mantle", ClothingSlot.Cloak, 0, 0xE8E0D0, 0x7A7A9A, 3400, false, "Grey goose and white swan, sewn by moonlight.")
            { Powers = new[] { (Boost.JumpPower, 0.6f), (Boost.Glide, 1f) }, Gift = "Jump far higher, and hold Space while falling to glide down slowly." },
    };

    /// <summary>What the witch sells: the magic clothes.</summary>
    public static IEnumerable<ClothingDef> Witch => All.Where(c => c.Magic);

    public static ClothingDef? Get(string? id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(c => c.Id == id);

    public static IEnumerable<ClothingDef> Starters(ClothingSlot slot) => All.Where(c => c.Slot == slot && c.Starter);
}

/// <summary>How the farmer looks: body, hair and the clothes they wear.</summary>
public sealed class Appearance
{
    public const int SkinCount = 6, HairStyleCount = 20, HairColorCount = 20, EyeCount = 5;

    /// <summary>Make-up and marks. The first choice of each is "none".</summary>
    public const int LipCount = 8, ShadowCount = 8, BlushCount = 5, MarkCount = 4;

    /// <summary>0 male, 1 female. A female farmer has lashes and a waist, and may wear make-up.</summary>
    public int Body { get; set; }
    public bool Female => Body == 1;
    public int Lips { get; set; }
    public int Shadow { get; set; }
    public int Blush { get; set; }
    /// <summary>0 none, 1 freckles, 2 a beauty mark, 3 both.</summary>
    public int Marks { get; set; }

    public int Skin { get; set; } = 1;
    public int HairStyle { get; set; }
    public int HairColor { get; set; } = 1;
    public int Eyes { get; set; }
    public string Hat { get; set; } = "cap_red";
    public string Top { get; set; } = "tunic_green";
    public string Bottom { get; set; } = "trousers_brown";
    public string Shoes { get; set; } = "boots_brown";
    public string Cloak { get; set; } = "";

    public Appearance Clone() => (Appearance)MemberwiseClone();

    public string Worn(ClothingSlot slot) => slot switch
    {
        ClothingSlot.Hat => Hat,
        ClothingSlot.Top => Top,
        ClothingSlot.Bottom => Bottom,
        ClothingSlot.Shoes => Shoes,
        _ => Cloak,
    };

    public void Wear(ClothingSlot slot, string id)
    {
        switch (slot)
        {
            case ClothingSlot.Hat: Hat = id; break;
            case ClothingSlot.Top: Top = id; break;
            case ClothingSlot.Bottom: Bottom = id; break;
            case ClothingSlot.Shoes: Shoes = id; break;
            default: Cloak = id; break;
        }
    }

    /// <summary>A short code that changes whenever the look changes, so pictures can be cached.</summary>
    public string Key => $"{Body}.{Skin}.{HairStyle}.{HairColor}.{Eyes}.{Lips}.{Shadow}.{Blush}.{Marks}.{Hat}.{Top}.{Bottom}.{Shoes}.{Cloak}";

    /// <summary>Make-up shows only on a female farmer; freckles and a beauty mark on anyone.</summary>
    public int LipsShown => Female ? Lips : 0;
    public int ShadowShown => Female ? Shadow : 0;
    public int BlushShown => Female ? Blush : 0;

    /// <summary>
    /// Makes a random look, for the merchants on the road and the villagers. Every draw stays as it
    /// was before the newer hair and faces came, so the people already in a valley keep their looks.
    /// </summary>
    public static Appearance Random(Random rng)
    {
        var a = new Appearance
        {
            Skin = rng.Next(SkinCount),
            HairStyle = rng.Next(6),
            HairColor = rng.Next(8),
            Eyes = rng.Next(EyeCount),
        };
        string Pick(ClothingSlot slot)
        {
            var list = ClothingDb.All.Where(c => c.Slot == slot && !c.Magic).ToList();
            return list[rng.Next(list.Count)].Id;
        }
        a.Hat = rng.NextDouble() < 0.75 ? Pick(ClothingSlot.Hat) : "";
        a.Top = Pick(ClothingSlot.Top);
        a.Bottom = Pick(ClothingSlot.Bottom);
        a.Shoes = Pick(ClothingSlot.Shoes);
        a.Cloak = rng.NextDouble() < 0.5 ? Pick(ClothingSlot.Cloak) : "";
        // The newer hair (curls, a bob, a mohawk) and dyed colours, drawn last so older looks keep their clothes.
        if (rng.NextDouble() < 0.35) a.HairStyle = 6 + rng.Next(3);
        if (rng.NextDouble() < 0.12) a.HairColor = 8 + rng.Next(3);
        return a;
    }
}
