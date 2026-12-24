namespace Highmeadow.Core;

public enum ClothingSlot { Hat, Top, Bottom, Shoes, Cloak, Glasses, Neck, Wrist, Back }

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
    /// <summary>Only found in the chests of castles and crypts: no merchant carries it.</summary>
    public bool Found { get; init; }
    /// <summary>There's only one, and it's given for a quest (see <see cref="Quests.Treasures"/>): nobody sells it.</summary>
    public bool Earned { get; init; }
    /// <summary>One of the accessories (glasses, jewellery, watches, packs and the newer capes).</summary>
    public bool Accessory => Slot >= ClothingSlot.Glasses || (Slot == ClothingSlot.Cloak && Style > 0);
    /// <summary>It does something for whoever wears it: stitched with spells and sold at the witch's hut in the marsh, or given for a quest.</summary>
    public bool Magic => Powers.Length > 0;
}

public static class ClothingDb
{
    // Hat styles
    public const int Cap = 0, Beanie = 1, StrawHat = 2, WizardHat = 3, FeatherCap = 4, HornedHelm = 5, Circlet = 6, Hood = 7,
        Wreath = 8, Headscarf = 9, AlpineHat = 10, Beret = 11, Crown = 12, NightCap = 13;
    // Top styles
    public const int Tunic = 0, Sweater = 1, Vest = 2, Robe = 3, Dress = 4, Jerkin = 5, Embroidered = 6, Overalls = 7, Bodice = 8,
        Apron = 9, StarMail = 10;
    // Bottom styles
    public const int Trousers = 0, Shorts = 1, Skirt = 2, LongSkirt = 3;
    // Shoe styles
    public const int Boots = 0, FurBoots = 1, Clogs = 2, DanceBoots = 3;
    // Cloak styles: the plain cloak, then the capes
    public const int Cloak = 0, ShortCape = 1, LongCape = 2, HoodedCape = 3, FurMantle = 4, Tattered = 5, NightCape = 6;
    // Glasses
    public const int RoundGlasses = 0, SquareGlasses = 1, Shades = 2, Monocle = 3, Goggles = 4, HalfMoon = 5, StarGlasses = 6;
    // At the neck
    public const int Chain = 0, Pendant = 1, Pearls = 2, Amulet = 3, Torc = 4, Scarf = 5, Beads = 6, Locket = 7;
    // On the wrist
    public const int Watch = 0, Bracelet = 1, Bangles = 2, Charm = 3, Cuff = 4, Gauntlets = 5;
    // On the back
    public const int Rucksack = 0, Satchel = 1, Basket = 2, Bedroll = 3, Quiver = 4, Wings = 5, Lute = 6;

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
            { Powers = new[] { (Boost.FireWard, 1f), (Boost.SpinPower, 1f), (Boost.SpinRecharge, 1f) }, Gift = "Fire can't burn you. The Fire Whirl, if you know it, burns twice as hot and comes back twice as fast." },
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
        // Accessories: glasses, jewellery and scarves, watches and bracelets, packs, and capes that swing.
        new("glasses_round", "Round Spectacles", ClothingSlot.Glasses, RoundGlasses, 0xB08A3A, 0xCFE6F2, 0, true, "Brass rims, for reading the almanac."),
        new("glasses_square", "Square Glasses", ClothingSlot.Glasses, SquareGlasses, 0x2B2329, 0xCFE6F2, 0, true, "Thick black frames. Very serious."),
        new("glasses_tortoise", "Tortoiseshell Glasses", ClothingSlot.Glasses, RoundGlasses, 0x8A5A2A, 0xD8ECF4, 180, false, "Mottled brown, like a forest floor."),
        new("glasses_shades", "Dark Shades", ClothingSlot.Glasses, Shades, 0x1E1A22, 0x2E2A3A, 240, false, "For noon in high summer, or looking mysterious."),
        new("glasses_rose", "Rose-tinted Glasses", ClothingSlot.Glasses, RoundGlasses, 0xC9A0A8, 0xF2B8C8, 260, false, "Everything looks a little nicer."),
        new("glasses_green", "Green Shades", ClothingSlot.Glasses, Shades, 0x2E5A3A, 0x3A6A4A, 260, false, "Bottle-green lenses that make the meadow glow."),
        new("glasses_halfmoon", "Half-moon Readers", ClothingSlot.Glasses, HalfMoon, 0x6E7A86, 0xD8ECF4, 160, false, "Perched low, for peering over at people."),
        new("glasses_star", "Star Glasses", ClothingSlot.Glasses, StarGlasses, 0xE07A9A, 0xF2E06E, 200, false, "For harvest festivals. And Tuesdays."),
        new("goggles_brass", "Brass Goggles", ClothingSlot.Glasses, Goggles, 0xB08A3A, 0x7FB8C8, 420, false, "Keeps the sawdust and the sparks out."),
        new("goggles_snow", "Snow Goggles", ClothingSlot.Glasses, Goggles, 0x6E5A44, 0x2B2329, 300, false, "Wool and fiber round slits of dark glass, for the bright winter snow.") { Sewn = true },
        new("glasses_gold", "Gold-rimmed Glasses", ClothingSlot.Glasses, SquareGlasses, 0xF2C14E, 0xD8ECF4, 600, false, "Found in a castle library, folded on an open book.") { Found = true },
        new("monocle", "Monocle", ClothingSlot.Glasses, Monocle, 0xF2C14E, 0xD8ECF4, 700, false, "A gold monocle on a fine chain. Quite distinguished.") { Found = true },
        new("owl_specs", "Owl-eye Spectacles", ClothingSlot.Glasses, RoundGlasses, 0x8A6A3A, 0xF2C14E, 1600, false, "Round as an owl's eyes, and they see as far in the dark.") { Powers = new[] { (Boost.NightSight, 1f), (Boost.ForageYield, 0.2f) }, Gift = "See in the dark, and spot more to forage." },
        new("seer_monocle", "Seer's Monocle", ClothingSlot.Glasses, Monocle, 0x9E7AC8, 0xB39AE0, 2200, false, "A violet lens that shows what's hidden.") { Powers = new[] { (Boost.TreasureGold, 0.5f), (Boost.LootLuck, 0.25f) }, Gift = "Treasure shows itself: more gold in old chests, luckier loot." },
        new("chain_silver", "Silver Chain", ClothingSlot.Neck, Chain, 0xC9D3DD, 0x8E959C, 0, true, "A thin silver chain."),
        new("beads_wood", "Wooden Beads", ClothingSlot.Neck, Beads, 0x8A5A2A, 0xC9922E, 0, true, "Carved beads on a leather cord."),
        new("pendant_heart", "Heart Pendant", ClothingSlot.Neck, Pendant, 0xC9D3DD, 0xD9435E, 240, false, "A little red heart on a silver chain."),
        new("locket", "Silver Locket", ClothingSlot.Neck, Locket, 0xC9D3DD, 0x8E959C, 380, false, "It opens. What's inside is your business."),
        new("beads_glass", "Glass Beads", ClothingSlot.Neck, Beads, 0x3F8F8F, 0x7FD1F2, 220, false, "Blue-green glass, like a mountain lake."),
        new("pendant_amber", "Amber Pendant", ClothingSlot.Neck, Pendant, 0xB07A3A, 0xF2A03A, 420, false, "A drop of old sunlight, set in bronze."),
        new("scarf_red", "Red Neckerchief", ClothingSlot.Neck, Scarf, 0xC0392B, 0xF2D04E, 120, false, "Knotted at the throat, the way drovers wear them."),
        new("scarf_blue", "Blue Neckerchief", ClothingSlot.Neck, Scarf, 0x3E5A9A, 0xF2ECE2, 120, false, "Washed soft by a hundred rivers."),
        new("scarf_wool", "Knitted Scarf", ClothingSlot.Neck, Scarf, 0x6E8AB8, 0xF2ECE2, 200, false, "Long, soft and slightly lopsided.") { Sewn = true },
        new("scarf_striped", "Striped Scarf", ClothingSlot.Neck, Scarf, 0xB23A32, 0xF0E6D2, 220, false, "Red and cream stripes, dyed with beetroot.") { Sewn = true },
        new("daisy_chain", "Daisy Chain", ClothingSlot.Neck, Beads, 0xF4F0E6, 0xF2C14E, 150, false, "Woven from meadow daisies. It never wilts, somehow.") { Sewn = true },
        new("pearls", "Pearl Necklace", ClothingSlot.Neck, Pearls, 0xF4F0E6, 0xD8D0C0, 900, false, "Found in a castle chest, still gleaming.") { Found = true },
        new("chain_gold", "Gold Chain", ClothingSlot.Neck, Chain, 0xF2C14E, 0xB08A3A, 800, false, "Heavy gold links from some old lord's hoard.") { Found = true },
        new("torc_bronze", "Bronze Torc", ClothingSlot.Neck, Torc, 0xB07A3A, 0x8A5A22, 600, false, "A twisted bronze neck-ring from a barrow.") { Found = true },
        new("moon_amulet", "Moon Amulet", ClothingSlot.Neck, Amulet, 0xC9D3DD, 0xB39AE0, 2000, false, "A pale moonstone that glows a little at night.") { Powers = new[] { (Boost.ManaRegen, 0.8f), (Boost.MaxMana, 20f) }, Gift = "More mana, and it flows back quicker." },
        new("witch_amber", "Witch's Amber", ClothingSlot.Neck, Amulet, 0x8A5A22, 0xF2A03A, 2400, false, "A fly sealed in amber. It hums when you're hurt.") { Powers = new[] { (Boost.HealthRegen, 5f), (Boost.Lifesteal, 1f) }, Gift = "Wounds mend by themselves, and your blows heal you a little." },
        new("watch_leather", "Leather Watch", ClothingSlot.Wrist, Watch, 0x8A5A2A, 0xF4F0E6, 0, true, "Ticks quietly. Always five minutes slow."),
        new("bracelet_copper", "Copper Bracelet", ClothingSlot.Wrist, Bracelet, 0xC07A4A, 0x8A5A22, 0, true, "Said to help with stiff joints after harvest."),
        new("watch_silver", "Silver Watch", ClothingSlot.Wrist, Watch, 0xC9D3DD, 0xF4F0E6, 520, false, "A fine silver watch with a white face."),
        new("watch_blue", "Blue-strap Watch", ClothingSlot.Wrist, Watch, 0x3E5A9A, 0xF4F0E6, 380, false, "A cheerful blue strap."),
        new("bangles", "Clinking Bangles", ClothingSlot.Wrist, Bangles, 0xF2C14E, 0xC9D3DD, 300, false, "Gold and silver rings that clink as you work."),
        new("charm_bracelet", "Charm Bracelet", ClothingSlot.Wrist, Charm, 0xC9D3DD, 0xD9435E, 340, false, "Tiny charms: a hen, a boot, a heart."),
        new("cuff_leather", "Leather Cuff", ClothingSlot.Wrist, Cuff, 0x6E4A2A, 0xB07A3A, 180, false, "A wide cuff that saves your wrist from the hoe."),
        new("friendship_band", "Friendship Band", ClothingSlot.Wrist, Bracelet, 0xD9435E, 0x6A8FE0, 120, false, "Braided from fiber dyed with blueberries.") { Sewn = true },
        new("watch_gold", "Gold Watch", ClothingSlot.Wrist, Watch, 0xF2C14E, 0xF4F0E6, 1100, false, "Engraved on the back with a name nobody remembers.") { Found = true },
        new("cuff_silver", "Silver Cuff", ClothingSlot.Wrist, Cuff, 0xC9D3DD, 0x7FD1F2, 700, false, "Old silver set with a sky-blue stone.") { Found = true },
        new("hourglass_watch", "Hourglass Watch", ClothingSlot.Wrist, Watch, 0x6A3F7A, 0xF2C14E, 2200, false, "Sand runs through it, upwards.") { Powers = new[] { (Boost.EnergySaver, 0.3f), (Boost.RollRest, 0.3f) }, Gift = "Time stretches: work tires you less, and you roll again sooner." },
        new("rune_bracelet", "Rune Bracelet", ClothingSlot.Wrist, Bracelet, 0x3F8F8F, 0x7FD1F2, 2000, false, "Carved runes that warm when you cast.") { Powers = new[] { (Boost.SpellPower, 2f), (Boost.ManaSaver, 0.2f) }, Gift = "Spells hit harder and cost less mana." },
        new("pack_canvas", "Canvas Rucksack", ClothingSlot.Back, Rucksack, 0x9A8A60, 0x6E5A44, 0, true, "Patched, faded and always half full of seeds."),
        new("satchel_brown", "Leather Satchel", ClothingSlot.Back, Satchel, 0x8A5A2A, 0xC9922E, 0, true, "Worn across the body, for letters and lunch."),
        new("pack_green", "Ranger's Pack", ClothingSlot.Back, Rucksack, 0x4A6A3A, 0x8A5A2A, 420, false, "Green as the pine woods, with a dozen pockets."),
        new("pack_red", "Red Rucksack", ClothingSlot.Back, Rucksack, 0xB23A32, 0xF0E6D2, 360, false, "Easy to spot from the far side of the valley."),
        new("pack_plum", "Plum Rucksack", ClothingSlot.Back, Rucksack, 0x6B3A6E, 0xF2C14E, 380, false, "Deep purple, with brass buckles."),
        new("satchel_blue", "Postman's Satchel", ClothingSlot.Back, Satchel, 0x3E5A9A, 0xF2C14E, 300, false, "A blue satchel with a gold horn on the flap."),
        new("bedroll_pack", "Bedroll Pack", ClothingSlot.Back, Bedroll, 0x6E5A44, 0x3E5E34, 480, false, "A pack with a blanket rolled on top, for nights under the stars."),
        new("quiver", "Hunter's Quiver", ClothingSlot.Back, Quiver, 0x8A5A2A, 0xE8E0CF, 520, false, "Arrows with goose-feather flights. No bow, but it looks the part."),
        new("basket_pack", "Wicker Basket", ClothingSlot.Back, Basket, 0xC9922E, 0x8A5A22, 260, false, "Woven from fiber, for carrying the harvest home.") { Sewn = true },
        new("wool_pack", "Woolly Pack", ClothingSlot.Back, Rucksack, 0xE8E4DA, 0x6E6A60, 380, false, "Soft as a sheep and twice as warm.") { Sewn = true },
        new("lute", "Travelling Lute", ClothingSlot.Back, Lute, 0xC9922E, 0x6E4A2A, 900, false, "Found in a castle's music room, still in tune.") { Found = true },
        new("explorer_pack", "Explorer's Pack", ClothingSlot.Back, Bedroll, 0x8A6A3A, 0xB23A32, 800, false, "Left in a crypt by someone who went deeper.") { Found = true },
        new("dragonfly_wings", "Dragonfly Wings", ClothingSlot.Back, Wings, 0x8ED4B4, 0xB39AE0, 3000, false, "Thin as soap bubbles. They hum when you jump.") { Powers = new[] { (Boost.Glide, 1f), (Boost.JumpPower, 0.4f) }, Gift = "Jump higher, and hold Space while falling to glide." },
        new("frog_satchel", "Frog-skin Satchel", ClothingSlot.Back, Satchel, 0x4A7A4A, 0xF2C14E, 2600, false, "Bigger on the inside. It croaks when full.") { Powers = new[] { (Boost.BagRows, 1f) }, Gift = "Your bag grows a row, and keeps it." },
        new("cape_short_brown", "Short Brown Cape", ClothingSlot.Cloak, ShortCape, 0x8A5A2A, 0xC9922E, 0, true, "Keeps the drizzle off your shoulders."),
        new("cape_short_green", "Short Green Cape", ClothingSlot.Cloak, ShortCape, 0x3E5E34, 0xE8E0CF, 0, true, "A ranger's cape, light enough to run in."),
        new("cape_sky", "Sky-blue Cape", ClothingSlot.Cloak, ShortCape, 0x7FB8E8, 0xF4F0E6, 420, false, "Light as a spring morning."),
        new("cape_long_red", "Long Red Cape", ClothingSlot.Cloak, LongCape, 0xA8322A, 0xF2C14E, 700, false, "Sweeps the ground and swirls when you turn."),
        new("cape_long_black", "Long Black Cape", ClothingSlot.Cloak, LongCape, 0x1E1A22, 0xA8322A, 760, false, "Black outside, red-lined within."),
        new("cape_long_violet", "Violet Long Cape", ClothingSlot.Cloak, LongCape, 0x6A3F7A, 0xC9D3DD, 760, false, "Violet wool trimmed with silver thread."),
        new("cape_hooded_green", "Woodland Hooded Cape", ClothingSlot.Cloak, HoodedCape, 0x4A6A3A, 0x2A4224, 640, false, "Hood down for sunshine, up for rain."),
        new("cape_hooded_grey", "Grey Hooded Cape", ClothingSlot.Cloak, HoodedCape, 0x6E6A60, 0x4A4640, 600, false, "Your own sheep's wool, felted thick.") { Sewn = true },
        new("cape_sun", "Sunrise Cape", ClothingSlot.Cloak, LongCape, 0xE8913A, 0xF2C14E, 640, false, "Dyed with sunflowers, the colour of morning.") { Sewn = true },
        new("mantle_fur", "Fur Mantle", ClothingSlot.Cloak, FurMantle, 0x6E4A2A, 0xE8E0D0, 980, false, "A short brown mantle with a thick fur collar."),
        new("mantle_ermine", "Ermine Mantle", ClothingSlot.Cloak, FurMantle, 0xB23A32, 0xF4F0E6, 1600, false, "A king's red mantle, found folded in a castle chest.") { Found = true },
        new("cape_tattered", "Tattered Cape", ClothingSlot.Cloak, Tattered, 0x4A4640, 0x2B2329, 300, false, "Ragged and torn, from a crypt. It's seen things.") { Found = true },
        new("raven_cape", "Raven Cape", ClothingSlot.Cloak, Tattered, 0x2B2433, 0x4A3D57, 2800, false, "Black feathers that rustle without wind.") { Powers = new[] { (Boost.MoveSpeed, 0.3f), (Boost.Dodge, 0.15f) }, Gift = "Swift as a raven: run faster and dodge more blows." },
        new("ember_cape", "Ember Cape", ClothingSlot.Cloak, LongCape, 0xC0392B, 0xF2A03A, 2800, false, "The hem smoulders but never burns.") { Powers = new[] { (Boost.FireWard, 1f), (Boost.MeleeDamage, 1f) }, Gift = "Fire can't burn you, and your blows hit harder." },

        // What the valley's people give for their quests. There's one of each, and nobody sells them.
        new("lucky_hat", "Tobiah's Lucky Hat", ClothingSlot.Hat, StrawHat, 0xDDB45A, 0x9A2F2A, 0, false, "He sold his best marrow in it. There's half a biscuit in the band.")
            { Earned = true, Powers = new[] { (Boost.SellPrice, 0.12f), (Boost.GoldFind, 0.3f), (Boost.LootLuck, 0.15f) }, Gift = "It's never let anybody down: better prices, richer purses and luckier loot." },
        new("flower_crown", "Marigold's Flower Crown", ClothingSlot.Hat, Wreath, 0x5FA84A, 0xE8789A, 0, false, "Don't let it dry out. Talk to it.")
            { Earned = true, Powers = new[] { (Boost.CropYield, 0.15f), (Boost.CropGrowth, 0.12f) }, Gift = "Crops like to see who they're growing for: some give one more, and some grow twice in a night." },
        new("bakers_apron", "Hanne's Apron", ClothingSlot.Top, Apron, 0xF4EFE4, 0x9A4A3A, 0, false, "The bigger pocket's on the left, because you spill to the left.")
            { Earned = true, Powers = new[] { (Boost.FoodBoost, 0.5f), (Boost.EnergySaver, 0.1f) }, Gift = "Whatever you eat does you half as much good again, and work tires you a little less." },
        new("badger_boots", "Badger Boots", ClothingSlot.Shoes, FurBoots, 0x3E3A3E, 0xF2ECE2, 0, false, "Striped. There's a button inside the left one, for luck.")
            { Earned = true, Powers = new[] { (Boost.MoveSpeed, 0.2f), (Boost.EnergySaver, 0.15f), (Boost.SoftStep, 0.6f) }, Gift = "Wild animals don't hear you coming, you walk faster, and you can go all day." },
        new("smiths_gloves", "Dorran's Gloves", ClothingSlot.Wrist, Gauntlets, 0x8A8F9A, 0xB07A3A, 0, false, "Plated, and they click. His father's thumb is in the left one.")
            { Earned = true, Powers = new[] { (Boost.MeleeDamage, 2f), (Boost.StoneYield, 0.3f), (Boost.OreYield, 0.3f) }, Gift = "Your blows hit harder, and rocks and ore give you more." },
        new("star_armour", "Star Armour", ClothingSlot.Top, StarMail, 0x9FB4DC, 0xF2DE8A, 0, false, "Light as a shirt. It's been through the sky.")
            { Earned = true, Powers = new[] { (Boost.Armor, 0.35f), (Boost.ArrowWard, 0.3f), (Boost.FireWard, 1f) }, Gift = "Hardly anything gets through it, arrows least of all, and fire can't burn you." },
        new("reading_glasses", "The Second Pair", ClothingSlot.Glasses, HalfMoon, 0xC9A24A, 0xE4F2F8, 0, false, "They don't make things larger. They make them more interesting.")
            { Earned = true, Powers = new[] { (Boost.XpGain, 0.2f), (Boost.NightSight, 1f) }, Gift = "You learn faster: a fifth more XP from everything. And you see in the dark." },
        new("highmeadow_crown", "The Crown of Highmeadow", ClothingSlot.Hat, Crown, 0xF2C14E, 0xB07A1E, 0, false, "Nobody asked for it. That's what it's for.")
            { Earned = true, Powers = new[] { (Boost.XpGain, 0.1f), (Boost.SellPrice, 0.08f), (Boost.Discount, 0.08f), (Boost.Friendship, 2f), (Boost.HealthRegen, 4f), (Boost.ManaRegen, 0.3f) },
              Gift = "The valley looks after its keeper: better prices, more XP, quicker friends, and hearts and mana that mend by themselves." },
        new("captains_cape", "The Captain's Cape", ClothingSlot.Cloak, LongCape, 0x8A2A32, 0xD9C99A, 0, false, "It had two holes in it. Ysolde has mended the one. You'll see which.")
            { Earned = true, Powers = new[] { (Boost.Dodge, 0.25f), (Boost.RollRest, 0.25f) }, Gift = "They aim at the cape: one blow in four misses you, and you roll again sooner." },
        new("finch_hat", "Mrs. Finch's Old Feathers", ClothingSlot.Hat, FeatherCap, 0x7A8A4A, 0xE8A04A, 0, false, "She's sat on it. That's a compliment.")
            { Earned = true, Powers = new[] { (Boost.SeedSaver, 0.35f), (Boost.LootLuck, 0.1f) }, Gift = "She gives your seeds back: one sowing in three costs none. And that's luck, that is." },
        new("moth_shawl", "The Moth Shawl", ClothingSlot.Cloak, ShortCape, 0xB8A8C8, 0xF2E6D0, 0, false, "It breathes. If it flutters, somebody's thinking of you.")
            { Earned = true, Powers = new[] { (Boost.MaxMana, 30f), (Boost.ManaRegen, 0.6f) }, Gift = "There's more room in you for mana, and it fills up quicker." },
        new("stargazer_hat", "The Stargazer's Hat", ClothingSlot.Hat, NightCap, 0x2A3566, 0xE4ECFA, 0, false, "Ilse's work. The Plough's on it in silver, and on the inside as well.")
            { Earned = true, Powers = new[] { (Boost.NightSight, 1f), (Boost.CritChance, 0.08f), (Boost.ManaRegen, 0.3f) }, Gift = "It stays on when you look up. You see in the dark, you see where to hit, and mana comes back quicker." },
        new(Heirlooms.Cloak, "The Night Cloak", ClothingSlot.Cloak, NightCape, 0x1E2650, 0xE4ECFA, 0, false, "The whole of it: the night itself. She put a star in every evening.")
            { Earned = true, Powers = new[] { (Boost.Dodge, 0.2f), (Boost.MaxMana, 20f), (Boost.MoveSpeed, 0.15f) }, Gift = "After dark nothing with teeth sees you until it's nearly on your toes, or until you've hit it. (Bosses do.)" },
        new(Heirlooms.Boots, "The Dancing Boots", ClothingSlot.Shoes, DanceBoots, 0xC8303A, 0xF2C14E, 0, false, "Vesna's grandmother's. They've been to eleven villages, and they want to go to a twelfth.")
            { Earned = true, Powers = new[] { (Boost.MoveSpeed, 0.25f), (Boost.RollRest, 0.3f), (Boost.EnergySaver, 0.1f) }, Gift = $"Off you go: faster, lighter, and you roll again sooner. Dance, and you're less tired than before: {Heirlooms.DanceEnergy} energy every {Heirlooms.DanceSeconds} seconds." },
    };

    /// <summary>What the witch sells: the magic clothes.</summary>
    public static IEnumerable<ClothingDef> Witch => All.Where(c => c.Magic && !c.Earned);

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
    public string Glasses { get; set; } = "";
    public string Neck { get; set; } = "";
    public string Wrist { get; set; } = "";
    public string Back { get; set; } = "";

    public Appearance Clone() => (Appearance)MemberwiseClone();

    public string Worn(ClothingSlot slot) => slot switch
    {
        ClothingSlot.Hat => Hat,
        ClothingSlot.Top => Top,
        ClothingSlot.Bottom => Bottom,
        ClothingSlot.Shoes => Shoes,
        ClothingSlot.Glasses => Glasses,
        ClothingSlot.Neck => Neck,
        ClothingSlot.Wrist => Wrist,
        ClothingSlot.Back => Back,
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
            case ClothingSlot.Glasses: Glasses = id; break;
            case ClothingSlot.Neck: Neck = id; break;
            case ClothingSlot.Wrist: Wrist = id; break;
            case ClothingSlot.Back: Back = id; break;
            default: Cloak = id; break;
        }
    }

    /// <summary>A short code that changes whenever the look changes, so pictures can be cached.</summary>
    public string Key => $"{Body}.{Skin}.{HairStyle}.{HairColor}.{Eyes}.{Lips}.{Shadow}.{Blush}.{Marks}.{Hat}.{Top}.{Bottom}.{Shoes}.{Cloak}.{Glasses}.{Neck}.{Wrist}.{Back}";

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
            // The accessories came later: leaving them out keeps the older picks as they were.
            var list = ClothingDb.All.Where(c => c.Slot == slot && !c.Magic && !c.Accessory).ToList();
            return list[rng.Next(list.Count)].Id;
        }
        string Trinket(ClothingSlot slot)
        {
            var list = ClothingDb.All.Where(c => c.Slot == slot && !c.Magic && !c.Found && c.Accessory).ToList();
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
        // Then the odd pair of glasses, a necklace or scarf, a watch, a pack: drawn after everything
        // else, so these only add to how people looked.
        if (rng.NextDouble() < 0.2) a.Glasses = Trinket(ClothingSlot.Glasses);
        if (rng.NextDouble() < 0.25) a.Neck = Trinket(ClothingSlot.Neck);
        if (rng.NextDouble() < 0.15) a.Wrist = Trinket(ClothingSlot.Wrist);
        if (rng.NextDouble() < 0.12) a.Back = Trinket(ClothingSlot.Back);
        return a;
    }
}
