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
    string Description);

public static class ClothingDb
{
    // Hat styles
    public const int Cap = 0, Beanie = 1, StrawHat = 2, WizardHat = 3, FeatherCap = 4, HornedHelm = 5, Circlet = 6, Hood = 7;
    // Top styles
    public const int Tunic = 0, Sweater = 1, Vest = 2, Robe = 3, Dress = 4, Jerkin = 5;
    // Bottom styles
    public const int Trousers = 0, Shorts = 1, Skirt = 2;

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

        new("tunic_green", "Green Tunic", ClothingSlot.Top, Tunic, 0x5C8F3E, 0x3E6A2A, 0, true, "Plain and practical."),
        new("tunic_blue", "Blue Tunic", ClothingSlot.Top, Tunic, 0x3F6FB0, 0x2B4E82, 0, true, "The colour of the lake."),
        new("sweater_cream", "Cream Sweater", ClothingSlot.Top, Sweater, 0xE9DFC8, 0xB9A98A, 0, true, "Thick wool, a little itchy."),
        new("vest_brown", "Leather Vest", ClothingSlot.Top, Vest, 0x7A4A2A, 0xE8E0CF, 0, true, "Over a clean linen shirt."),
        new("sweater_red", "Holly Sweater", ClothingSlot.Top, Sweater, 0xB23A32, 0xF0E6D2, 320, false, "Stripes for the long nights."),
        new("tunic_black", "Raven Tunic", ClothingSlot.Top, Tunic, 0x2A2730, 0x6E5A8A, 360, false, "Dark as the pass at midnight."),
        new("robe_night", "Night Robe", ClothingSlot.Top, Robe, 0x2C3566, 0xF2C14E, 700, false, "Embroidered with tiny stars."),
        new("dress_rose", "Rose Dress", ClothingSlot.Top, Dress, 0xC85A7A, 0xF4D7DF, 480, false, "Twirls nicely."),
        new("jerkin", "Ranger Jerkin", ClothingSlot.Top, Jerkin, 0x5A4630, 0x9C7A4A, 560, false, "Studded leather for the wild roads."),

        new("trousers_brown", "Brown Trousers", ClothingSlot.Bottom, Trousers, 0x6A4A32, 0x4E3423, 0, true, "Patched at the knees."),
        new("trousers_blue", "Blue Trousers", ClothingSlot.Bottom, Trousers, 0x3E5A8A, 0x2C4166, 0, true, "Sturdy work trousers."),
        new("skirt_green", "Green Skirt", ClothingSlot.Bottom, Skirt, 0x4E7A3A, 0x36582A, 0, true, "Good for walking the meadow."),
        new("shorts_tan", "Tan Shorts", ClothingSlot.Bottom, Shorts, 0xC4A36E, 0x9A7C4E, 180, false, "For the three hot days of summer."),
        new("trousers_black", "Black Trousers", ClothingSlot.Bottom, Trousers, 0x2A2730, 0x1C1A20, 260, false, "Smart enough for the city."),
        new("skirt_plum", "Plum Skirt", ClothingSlot.Bottom, Skirt, 0x6B3A6E, 0x4A2850, 300, false, "Deep purple wool."),

        new("boots_brown", "Brown Boots", ClothingSlot.Shoes, 0, 0x5A3A22, 0x3A2416, 0, true, "Broken in already."),
        new("boots_black", "Black Boots", ClothingSlot.Shoes, 0, 0x2E2A30, 0x1A181C, 0, true, "Polished, mostly."),
        new("boots_red", "Red Boots", ClothingSlot.Shoes, 0, 0xA8322A, 0x6E1E1A, 240, false, "You'll be seen from the peaks."),
        new("boots_fur", "Fur Boots", ClothingSlot.Shoes, 1, 0xD8CBB0, 0x8A6A4A, 340, false, "Toasty in the deepest snow."),

        new("cloak_red", "Red Cloak", ClothingSlot.Cloak, 0, 0xA8322A, 0x6E1E1A, 600, false, "Flaps dramatically in the wind."),
        new("cloak_forest", "Forest Cloak", ClothingSlot.Cloak, 0, 0x3E5E34, 0x2A4224, 520, false, "Smells of pine needles."),
        new("cloak_shadow", "Shadow Cloak", ClothingSlot.Cloak, 0, 0x2B2433, 0x17131C, 800, false, "Woven from a moonless night."),
        new("cloak_royal", "Royal Cloak", ClothingSlot.Cloak, 0, 0x3B4FA8, 0xF2C14E, 1500, false, "Fit for a mountain queen or king."),
    };

    public static ClothingDef? Get(string? id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(c => c.Id == id);

    public static IEnumerable<ClothingDef> Starters(ClothingSlot slot) => All.Where(c => c.Slot == slot && c.Starter);
}

/// <summary>How the farmer looks: body, hair and the clothes they wear.</summary>
public sealed class Appearance
{
    public const int SkinCount = 6, HairStyleCount = 6, HairColorCount = 8, EyeCount = 5;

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
    public string Key => $"{Skin}.{HairStyle}.{HairColor}.{Eyes}.{Hat}.{Top}.{Bottom}.{Shoes}.{Cloak}";

    /// <summary>Makes a random look, for the merchants on the road.</summary>
    public static Appearance Random(Random rng)
    {
        var a = new Appearance
        {
            Skin = rng.Next(SkinCount),
            HairStyle = rng.Next(HairStyleCount),
            HairColor = rng.Next(HairColorCount),
            Eyes = rng.Next(EyeCount),
        };
        string Pick(ClothingSlot slot)
        {
            var list = ClothingDb.All.Where(c => c.Slot == slot).ToList();
            return list[rng.Next(list.Count)].Id;
        }
        a.Hat = rng.NextDouble() < 0.75 ? Pick(ClothingSlot.Hat) : "";
        a.Top = Pick(ClothingSlot.Top);
        a.Bottom = Pick(ClothingSlot.Bottom);
        a.Shoes = Pick(ClothingSlot.Shoes);
        a.Cloak = rng.NextDouble() < 0.5 ? Pick(ClothingSlot.Cloak) : "";
        return a;
    }
}
