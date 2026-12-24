namespace Highmeadow.Core;

/// <summary>Roughly how old somebody is: it shows in their face, their hair and their voice.</summary>
public enum LifeStage { Young, Grown, Old }

/// <summary>One of the merchants who drive the valley road: the same person each time their wagon comes by.</summary>
public sealed record MerchantDef(string Name, LifeStage Stage, float Voice, Appearance Look, string[] Hello, string[] Again);

/// <summary>
/// Who people are, worked out from what's already kept about them: whether they're a woman or a man (by their
/// name), how old they are, and what they look like. The same person is the same everywhere and for everybody.
/// </summary>
public static partial class VillagerDb
{
    static readonly HashSet<string> Women = new()
    {
        "Agna", "Cora", "Dagny", "Frida", "Hedda", "Ilka", "Jorun", "Liesl", "Oda", "Petra", "Ragna", "Sigrid", "Ulla", "Wenna", "Ylva",
        "Brina", "Dorit", "Elsa", "Fenna", "Greta", "Jutta", "Lotte", "Mira", "Ottilie", "Rosalind", "Tilda", "Valborg", "Zenzi",
        "Annelie", "Dalia", "Flora", "Gisela", "Ingrid", "Marigold", "Hanne", "Ysolde", "Ilse", "Vesna", "Sella", "Isaura", "Wendeline",
    };

    public static bool IsWomansName(string name) => Women.Contains(name.Split(' ')[0]);

    public static bool IsWoman(Villager v) => FolkOf(v)?.Look.Female ?? IsWomansName(v.Name);

    /// <summary>How old a villager is: elders are old, and so is about one in five of everybody else.</summary>
    public static LifeStage StageOf(Villager v)
    {
        if (FolkOf(v) is { } f) return f.Stage;
        if (v.Role == VillagerRole.Elder) return LifeStage.Old;
        return (int)((uint)Seeds.Mix(v.LookSeed, 17, 5) % 10) switch { < 4 => LifeStage.Young, < 8 => LifeStage.Grown, _ => LifeStage.Old };
    }

    /// <summary>How a villager looks: their own clothes for the home village's people, or a look from their seed that suits who they are.</summary>
    public static Appearance LookOf(Villager v) => FolkOf(v)?.Look.Clone() ?? SeededLook(v.LookSeed, IsWoman(v), StageOf(v));

    // Hair that suits each: long, tied up, in plaits and so on; and what grey hair turns to.
    static readonly int[] WomensHair = { 1, 2, 3, 5, 6, 7, 9, 10, 11, 12, 16, 18 }, OldWomensHair = { 3, 3, 5, 7, 11, 1 };
    static readonly int[] MensHair = { 0, 0, 4, 6, 13, 14, 15, 17, 17, 1 }, OldMensHair = { 0, 14, 19, 17, 0, 1 };
    static readonly int[] GreyHair = { 6, 6, 13, 11 }, PlainHair = { 0, 1, 1, 2, 3, 4, 5, 12, 14 };
    static readonly string[] WomensTops = { "dress_rose", "dress_blue", "dress_sun", "bodice_green", "bodice_red", "embroidered_shirt", "embroidered_blue", "sweater_cream", "sweater_moss" };
    static readonly string[] WomensSkirts = { "skirt_green", "skirt_plum", "skirt_red", "long_skirt_blue", "long_skirt_red", "long_skirt_black", "wool_skirt" };
    static readonly string[] MensTops = { "tunic_green", "tunic_blue", "tunic_ochre", "vest_brown", "vest_black", "overalls_denim", "overalls_brown", "sweater_nordic", "shepherd_vest" };
    static readonly string[] MensTrousers = { "trousers_brown", "trousers_blue", "trousers_black", "trousers_green", "wool_trousers" };

    /// <summary>
    /// Somebody from a seed: clothes as <see cref="Appearance.Random"/> picks them, then hair, a dress or a pair of
    /// trousers to suit them, and grey hair on the old.
    /// </summary>
    public static Appearance SeededLook(int seed, bool woman, LifeStage stage)
    {
        var a = Appearance.Random(new Random(seed));
        var rng = new Random(Seeds.Mix(seed, 4111, 29));
        T Pick<T>(IReadOnlyList<T> from) => from[rng.Next(from.Count)];
        bool old = stage == LifeStage.Old;
        var top = ClothingDb.Get(a.Top);
        var bottom = ClothingDb.Get(a.Bottom);
        if (woman)
        {
            a.Body = 1;
            a.HairStyle = Pick(old ? OldWomensHair : WomensHair);
            if (rng.NextDouble() < 0.55) a.Top = Pick(WomensTops);
            if (rng.NextDouble() < 0.6) a.Bottom = Pick(WomensSkirts);
            if (rng.NextDouble() < 0.45) a.Lips = 1 + rng.Next(3);
            if (rng.NextDouble() < 0.4) a.Blush = 1 + rng.Next(3);
        }
        else
        {
            a.HairStyle = Pick(old ? OldMensHair : MensHair);
            if (top?.Style is ClothingDb.Dress or ClothingDb.Bodice) a.Top = Pick(MensTops);
            if (bottom?.Style is ClothingDb.Skirt or ClothingDb.LongSkirt) a.Bottom = Pick(MensTrousers);
            if (ClothingDb.Get(a.Hat)?.Style is ClothingDb.Headscarf or ClothingDb.Wreath) a.Hat = "cap_blue";
        }
        if (rng.NextDouble() < 0.3) a.Marks = 1 + rng.Next(3);
        if (old) a.HairColor = Pick(GreyHair);
        else if (a.HairColor == 6 || stage == LifeStage.Grown && a.HairColor is 7 or 8 or 9 or 10) a.HairColor = Pick(PlainHair);
        return a;
    }

    // ───────────────────────── The merchants of the road ─────────────────────────

    public static readonly IReadOnlyList<MerchantDef> Merchants = new MerchantDef[]
    {
        new("Mira the Tailor", LifeStage.Grown, 0.18f,
            new Appearance { Body = 1, Skin = 2, HairStyle = 16, HairColor = 5, Eyes = 2, Lips = 2, Hat = "beret_navy", Top = "vest_black", Bottom = "long_skirt_black",
                Shoes = "boots_black", Neck = "scarf_red", Glasses = "glasses_round", Back = "satchel_brown" },
            new[]
            {
                "Stand still a moment. Hmm. Long in the arm, short in the leg. Oh! Forgive me, I measure everyone. Mira. I'm a tailor.",
                "Everything on this wagon I've cut, sewn or haggled for myself, in eleven towns on the far side of the passes.",
                "Go on, feel the cloth. I'm here till dusk, and I don't mind waiting while people dream.",
            },
            new[]
            {
                "There's my farmer! Those seams are holding up, I see. Come and look at what's new.",
                "I thought of you when I cut this week's cloth. Mostly of the mud on you.",
                "Turn round. Yes. You've put on muscle. That's farming for you. I'll let the sleeves out.",
            }),
        new("Old Tobin", LifeStage.Old, -0.3f,
            new Appearance { Body = 0, Skin = 1, HairStyle = 19, HairColor = 6, Eyes = 1, Hat = "felt_hat", Top = "shepherd_vest", Bottom = "wool_trousers",
                Shoes = "boots_tan", Neck = "scarf_red", Back = "bedroll_pack" },
            new[]
            {
                "Whoa, Bess. Whoa. There we are. Tobin's my name. They call me Old Tobin, on account of how long I've been Tobin.",
                "Fifty-one years I've driven these passes. The road's got shorter. Or I've got slower. One of the two.",
                "I carry what people need, and a few things nobody does. Have a good rummage.",
            },
            new[]
            {
                "Ah, it's you. Bess knew. Her ears went up a mile back.",
                "Still here, the both of us. That's worth something. Come and see what I've brought.",
                "My back says there's snow over the pass. My back's never been wrong, more's the pity.",
            }),
        new("Sella of the Roads", LifeStage.Young, 0.32f,
            new Appearance { Body = 1, Skin = 4, HairStyle = 6, HairColor = 0, Eyes = 3, Marks = 1, Hat = "", Top = "jerkin", Bottom = "trousers_green",
                Shoes = "boots_red", Neck = "beads_wood", Back = "lute" },
            new[]
            {
                "Oh, brilliant, a person! I've been talking to the horse since Tuesday. I'm Sella! Of the Roads. I added that bit myself.",
                "I've been to the sea and back this year. Twice! You can smell it on the boxes if you try.",
                "Curios, clothes, seeds, one very rude parrot... no, wait, I sold the parrot. Have a look!",
            },
            new[]
            {
                "You! I told a whole inn about your farm. They didn't believe the bit about the dragon.",
                "Quick, look at everything before I get bored and sell it to a goat.",
                "I learned a new song on the way here. It's about you. It doesn't rhyme yet.",
            }),
        new("Garrick Vane", LifeStage.Grown, -0.16f,
            new Appearance { Body = 0, Skin = 1, HairStyle = 17, HairColor = 0, Eyes = 0, Hat = "feather_cap", Top = "robe_night", Bottom = "trousers_black",
                Shoes = "boots_black", Glasses = "monocle", Neck = "chain_gold" },
            new[]
            {
                "Good day. Garrick Vane. You'll have heard of me. No? Then today is a day you'll remember.",
                "Silks from the lowland courts. Curios with papers, and one or two without. I ask few questions and I answer fewer.",
                "Quality has a price, naturally. I think you'll find I'm worth it.",
            },
            new[]
            {
                "Ah. The one with taste. Or the one with mud. Either way, your coin is spotless.",
                "I kept the best aside for you. I say that to everyone, but this time I nearly mean it.",
                "Punctual as ever. I do admire that in a customer.",
            }),
        new("Isaura Quill", LifeStage.Old, 0.04f,
            new Appearance { Body = 1, Skin = 3, HairStyle = 3, HairColor = 6, Eyes = 4, Hat = "", Top = "wool_robe", Bottom = "wool_skirt", Shoes = "boots_fur",
                Glasses = "glasses_halfmoon", Neck = "pearls" },
            new[]
            {
                "Come closer, dear, I won't shout. Isaura Quill. I was a schoolmistress for forty years, and then I bought a horse.",
                "Every object on this wagon has a story. I've written them all down. Some of them are even true.",
                "Take your time. Good things are chosen slowly.",
            },
            new[]
            {
                "Hello again, dear. Have you been eating properly? You look like you've been eating properly.",
                "I put you in my diary. A good page, don't worry.",
                "Wipe your hands before you touch the silks, there's a dear.",
            }),
        new("Fennick Roe", LifeStage.Young, 0.12f,
            new Appearance { Body = 0, Skin = 0, HairStyle = 4, HairColor = 4, Eyes = 1, Marks = 1, Hat = "cap_blue", Top = "overalls_brown", Bottom = "trousers_brown",
                Shoes = "boots_brown", Glasses = "goggles_brass", Back = "pack_canvas" },
            new[]
            {
                "Hello! Sorry! One second! The wheel's squeaking again. Fennick! Fennick Roe! It's my first year on the road!",
                "I've got loads of good stuff! I think! My uncle packed it, and he said to say it's all good stuff!",
                "If anything falls apart, I can fix it. I'm good at fixing. I'm still learning the selling.",
            },
            new[]
            {
                "You came back! People don't always come back! Hi!",
                "I sold six things last week! Six! Want to make it seven?",
                "The wheel's fixed. Now it's the other wheel.",
            }),
        new("Wendeline", LifeStage.Grown, 0.1f,
            new Appearance { Body = 1, Skin = 1, HairStyle = 12, HairColor = 11, Eyes = 2, Shadow = 3, Hat = "", Top = "robe_night", Bottom = "long_skirt_blue",
                Shoes = "boots_black", Cloak = "cloak_plum", Neck = "moon_amulet" },
            new[]
            {
                "I knew you'd come. The cards said a farmer, or possibly a turnip. I'm Wendeline.",
                "I go where the road wants to go. This month it wanted to come here. Roads have moods, you know.",
                "Look with your left hand first. It chooses better.",
            },
            new[]
            {
                "You dreamt of a door last night. No? You will.",
                "The road and I have been talking about you. All good.",
                "Something on this wagon already belongs to you. You just haven't paid for it yet.",
            }),
        new("Corvin Ashby", LifeStage.Grown, -0.26f,
            new Appearance { Body = 0, Skin = 5, HairStyle = 15, HairColor = 0, Eyes = 0, Hat = "", Top = "embroidered_blue", Bottom = "trousers_blue",
                Shoes = "boots_tan", Cloak = "cloak_ochre", Wrist = "cuff_leather" },
            new[]
            {
                "Well met, friend! Corvin Ashby. Big wagon, bigger appetite. Is that a bakery I smell?",
                "I haul for half the valley villages. If it's heavy, awkward or alive, they send for Corvin.",
                "Prices are fair, and I'll laugh at your jokes for nothing. Have a look!",
            },
            new[]
            {
                "Ha! There's that face! Come here and tell me the news.",
                "I could eat a horse. Don't tell the horse. Now, what are you after?",
                "Good road, good weather, good customer. That's three out of three!",
            }),
    };

    public static MerchantDef? MerchantByName(string name) => Merchants.FirstOrDefault(m => m.Name == name);

    /// <summary>How a merchant looks: always the same for the ones we know, and from their seed for one from an older world.</summary>
    public static Appearance MerchantLook(MerchantVisit visit) =>
        MerchantByName(visit.Name)?.Look.Clone() ?? SeededLook(visit.LookSeed, IsWomansName(visit.Name), LifeStage.Grown);
}
