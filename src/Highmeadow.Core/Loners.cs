namespace Highmeadow.Core;

/// <summary>
/// Two who belong to the farmer's village without having a house in it: Bruno, who's at his stand by the fountain, and
/// Baba Yaga, who's out in the marsh wherever her hut has sat down. They're friends to be made like all the others.
/// </summary>
public static partial class VillagerDb
{
    public static readonly IReadOnlyList<FolkDef> Loners = new FolkDef[]
    {
        new("bruno", "Bruno", VillagerRole.Neighbor, "The Seed Seller", Keepers.BrunoVoice,
            new Appearance { Body = 0, Skin = 1, HairStyle = 0, HairColor = 13, Hat = "alpine_hat", Top = "overalls_denim", Bottom = "trousers_brown", Shoes = "boots_brown" },
            Keepers.BrunoHello[0], "{happy}There's my best customer! Well, my muddiest.", Array.Empty<string>(), LifeStage.Old),
        new("witch", WitchHut.Witch, VillagerRole.Neighbor, "The Marsh Witch", Keepers.WitchVoice,
            new Appearance { Body = 1, Skin = 1, HairStyle = 1, HairColor = 6, Eyes = 2, Hat = "star_hat", Top = "robe_night", Bottom = "moon_skirt", Shoes = "mire_boots", Cloak = "cloak_shadow" },
            Keepers.WitchHello(false)[0], "{happy}Ah, my favourite farmer. The other one turned into a toad. His own fault.", Array.Empty<string>(), LifeStage.Old),
    };

    /// <summary>The two of them as people a farmer can know, one set for each farmer's game. (No house, so no home to go to.)</summary>
    public static IReadOnlyList<Villager> MakeLoners() => Loners.Select((f, i) => new Villager
    {
        Id = -2 - i, Name = f.Name, LookSeed = Seeds.Mix(f.Key.Length, f.Name[0], 31), HomeId = -1, Role = f.Role, Voice = f.Voice, Folk = f.Key,
    }).ToList();

    /// <summary>Whether somebody is Bruno or Baba Yaga.</summary>
    public static bool IsLoner(Villager v) => v.Folk is "bruno" or "witch";

    /// <summary>
    /// The merchants of the road as people to talk with. They're passing through, so there's no friendship to be had,
    /// but they do remember, from one visit to the next, what they've told.
    /// </summary>
    public static IReadOnlyList<Villager> MakeRoadFolk() => Merchants.Select((m, i) => OnTheRoad(m.Name, i)).ToList();

    public static Villager OnTheRoad(string name, int number = 99) => new()
    {
        Id = TravellerIds + 900_000 + number, Name = name, LookSeed = Seeds.Mix(number, 77, 19), HomeId = -1, Role = VillagerRole.Trader,
        Voice = MerchantByName(name)?.Voice ?? 0.1f, Folk = RoadKey + name,
    };

    public const string RoadKey = "road:";
}

public static partial class Bonds
{
    /// <summary>Bruno and Baba Yaga as friends. (They've no painted chapters: theirs is told in talk.)</summary>
    public static readonly IReadOnlyList<Nature> Loners = new[]
    {
        new Nature("bruno", Season.Spring, 3)
        {
            Stages = new[] { "Passer-by", "Customer", "Good customer", "Bench companion", "Old friend", "Fellow worm" },
            Way = "Sowing. Every seed you put in the ground, he hears about.",
            Loves = new[] { "mushroom_soup", "veggie_stew", "beer", "radish", "hot_cocoa" },
            Likes = new[] { "#crop", "#cooked", "#flower", "#seed" },
            Dislikes = new[] { "#gem", "#potion", "#jewel", "#bar" },
            Hates = new[] { "cigarette", "charred_meat", "snowball" },
            Thanks = new[]
            {
                "{sad}Oh. {thinking}...I'll give it to the goats. {cross}No, I won't. I wouldn't do that to a goat.",
                "{thinking}{Item}. Hm. {shy}Will it come up, if I plant it? {calm}No? Well. It's the thought.",
                "{happy}For me? Well, look at that. {calm}{Item}. I'll find it a drawer.",
                "{happy}{Item}! Now that's a proper present. You can tell somebody's had their hands in the soil.",
                "{surprised}{Item}? {happy}Oh, you're a marvel! Mrs. Finch, LOOK! {laugh}She says it's hers.",
            },
            Again = "{laugh}{Item} again! {happy}You sow it once, and it comes up everywhere.",
            OnBirthday = "{surprised}You remembered! {shy}I sell flowers to half the valley for birthdays, you know. {happy}Nobody's ever thought I might have one.",
            Birthday = "{happy}I'm a year older today! {thinking}So is the soup.",
            News = "{happy}You've been sowing! I can tell. {wink}You've got it under your fingernails. It's the best jewellery there is.",
            Later = new[]
            {
                (2, "{happy}I was just thinking of you! I was thinking, 'That one'll want seeds.'"),
                (2, "{calm}Sit down on the barrel a moment. No, the other one. That one's got a hen in it."),
                (4, "{happy}Gregor's brought his wife. {cross}Now I've got TWO crows who aren't welcome."),
                (4, "{calm}There was a pike down the chimney the size of a door. {sad}I let him go. He lives there, after all."),
                (6, "{shy}It rained on Monday, and it rained on Tuesday, and then I saw you coming, and I put the chest down again."),
                (6, "{happy}Another letter! 'Dear Bruno, where does the dark go.' {calm}I'm still working on that one."),
                (8, "{happy}I had a whole barrel swept off for you. {thinking}Then a goat sat on it. We've come to an arrangement."),
                (8, "{calm}You know what I like about you? You walk away and you don't dig it up again."),
                (10, "{laugh}My fellow worm! {happy}Turned anything over in the dark today?"),
            },
            Favours = new Favour[]
            {
                new(3, "Charges you 5% less.") { Cheaper = 0.05f },
                new(6, "Slips you a packet of seeds with the first hello of the day.") { Daily = "#seeds" },
                new(9, "Charges you 10% less.") { Cheaper = 0.1f },
            },
            About = new[]
            {
                (0, "Sells seeds by the fountain, from eight till six. Mind the goats."),
                (2, "Has a sparrow in his beard. She's called Mrs. Finch."),
                (4, "His farm is at the bottom of a lake. He fishes down the chimney."),
                (6, "Keeps the last bean from his own field in a tin."),
                (8, "Knows who posts the coin, and won't tell him he knows."),
                (10, "Has bought a second oar."),
            },
            Leaves = new[] { "radish_seeds", "hot_cocoa", "trail_mix", "sunflower" },
            Scenes = Array.Empty<HeartScene>(),
        },
        new Nature("witch", Season.Fall, 28)
        {
            Stages = new[] { "Supper", "Customer", "Amusing", "Little dove", "Apprentice", "Kin of the hut" },
            Way = "Magic. Every spell you cast makes her windows rattle.",
            Loves = new[] { "dumplings", "spider_eye", "moonfish", "obsidian", "charred_meat" },
            Likes = new[] { "shadow_essence", "bone", "silk", "cheese", "beet", "#gem", "#potion", "#forage", "#fish" },
            Dislikes = new[] { "#flower", "#jewel", "bread", "#sweet" },
            Hates = new[] { "snowball", "garden_salad", "cigarette" },
            Thanks = new[]
            {
                "{cross}{Item}! {thinking}There was a time when I'd have turned you into one.",
                "{thinking}How... clean. {calm}Put it over there. No, further. {wink}The hut'll eat it when I'm not looking.",
                "{calm}{Item}. {thinking}People used to bring me goats. {happy}This takes up less room.",
                "{happy}{Item}! {thinking}Fresh, too. It's still a little bit cross. Lovely.",
                "{surprised}{Item}! {laugh}Fu-fu-fu! {happy}Who told you? It was the frog. It was the frog, wasn't it?",
            },
            Again = "{wink}{Item}, again? {happy}Do it a third time, and it's a spell.",
            OnBirthday = "{surprised}My birthday? {thinking}Which one? {shy}...This one's the one with cake in it. {happy}Nobody's got it right since the ice.",
            Birthday = "{happy}It's my birthday, little dove! {thinking}One of them. {wink}It's the one I admit to.",
            News = "{surprised}Was that YOU? My cups were dancing! {happy}You've been throwing magic about again. {calm}Lower, with the elbow.",
            Later = new[]
            {
                (2, "{thinking}The hut heard your boots. It's been hopping. {cross}I was holding the soup."),
                (2, "{happy}Ah, it's only you. {shy}Not that I'd say 'only' to just anybody."),
                (4, "{laugh}The toad says good evening. {calm}He's got tadpoles now. They've all got his nose."),
                (4, "{thinking}I read about you in the porridge this morning. {wink}It was mostly good."),
                (6, "{calm}You're late. {shy}I mean, I hadn't noticed. I was looking the other way. {cross}All day!"),
                (6, "{happy}Ivan's finished the crossword! {thinking}Now we'll never get him out of the bath."),
                (8, "{happy}In, in, in! You'll let the dark out."),
                (8, "{calm}I've told the marsh about you. It'll hold still under your feet. {wink}Mostly."),
                (10, "{happy}There's my little dove. {calm}The door was open. It's always open now. {cross}The hut won't shut it."),
            },
            Favours = new Favour[]
            {
                new(3, "Charges you 5% less.") { Cheaper = 0.05f },
                new(6, "Lends you a little of her own magic: 15 more mana.") { Boost = Boost.MaxMana, Amount = 15 },
                new(9, "Charges you 10% less.") { Cheaper = 0.1f },
            },
            About = new[]
            {
                (0, "Lives in the marsh, in a hut on chicken legs. It chose them itself."),
                (2, "Has a cat with a bakery, and a knight in the bath."),
                (4, "Is one of three sisters. They're all called Baba Yaga."),
                (6, "Hasn't spoken to the youngest for two hundred years, over some salt."),
                (8, "Sits up at night with a little moon that's afraid of the dark."),
                (10, "Slept for an hour, and dreamt of your farm."),
            },
            Leaves = new[] { "mana_tonic", "morel", "heal_draught", "dumplings" },
            Scenes = Array.Empty<HeartScene>(),
        },
    };

    /// <summary>What somebody of another village likes best of all things.</summary>
    public static string FavouriteOf(Villager v) => Of(v)?.Loves[0] ?? Plain(v).Loves[0];

    /// <summary>What falls out of Bruno's drawers this morning: seeds there's still time for.</summary>
    internal static string SeedsToday(GameState s)
    {
        var still = Hearsay.StillTime(s);
        if (still.Count == 0) still = CropDb.Usual.Where(c => c.GrowsIn(s.Clock.Season.Next())).ToList();
        return still.Count == 0 ? "radish_seeds" : still[(int)((uint)Seeds.Mix(s.Seed, s.Clock.TotalDays, 3391) % still.Count)].SeedId;
    }
}
