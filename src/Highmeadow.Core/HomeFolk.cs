namespace Highmeadow.Core;

/// <summary>Someone of the home village: who they are, how they look, and what they talk about.</summary>
public sealed record FolkDef(string Key, string Name, VillagerRole Role, string? Title, float Voice, Appearance Look,
    string Hello, string Friendly, string[] Lines, LifeStage Stage = LifeStage.Grown);

/// <summary>
/// The people of the farm's own village. They are the same in every world, each with their own look and
/// their own things to say: Tobiah at the market stand, Marigold's garden shop, Hanne's bakery, Brannock the
/// butcher, Dorran the smith, Aldous who keeps the land records, Ysolde, who used to clear crypts, Ilse, who
/// lights the lamps, and Vesna with her fiddle.
/// </summary>
public static partial class VillagerDb
{
    public static readonly IReadOnlyList<FolkDef> Folk = new FolkDef[]
    {
        new("tobiah", "Tobiah", VillagerRole.Buyer, null, -0.22f,
            new Appearance { Body = 0, Skin = 2, HairStyle = 14, HairColor = 6, Hat = "straw_hat", Top = "overalls_denim",
                Bottom = "trousers_brown", Shoes = "boots_brown", Neck = "scarf_red" },
            "Ho there, neighbour! Tobiah's the name. I sit at this stand from six till seven and buy whatever your farm makes. Crops, eggs, milk, fish, the lot, paid on the spot. If I'm not here, leave it in my crate and the coin's yours by morning.",
            "You know, you remind me of me, forty years ago. Muddier, though. Ha!",
            new[]
            {
                "Forty years I farmed the land next to yours. Same mud, same crows, same stubborn turnips.",
                "My knees can tell rain a day early. Today they say: sit down, Tobiah. So I'm sitting.",
                "The carts from the city come for my crates every night. Don't ask me what city folk do with all those turnips.",
                "Brannock pays more for meat than I do, and Hanne pays more for eggs and milk. Go on, I won't be offended. Much.",
                "My late wife grew the biggest marrows in the valley. Won the fair three years running. I still keep the ribbons.",
                "Bring me your best and I'll pay what it's worth. A good pumpkin pays its way.",
                "Sit with me a bit if you like. The road's busy at this hour. Well, busy for {village}.",
            }, LifeStage.Old),
        new("marigold", "Marigold", VillagerRole.Seeds, null, 0.26f,
            new Appearance { Body = 1, Skin = 1, HairStyle = 16, HairColor = 4, Marks = 1, Blush = 2, Hat = "flower_wreath", Top = "bodice_green",
                Bottom = "long_skirt_blue", Shoes = "clogs", Back = "basket_pack" },
            "Oh! Hello, hello! I'm Marigold, and everything in here grew in my own garden. Pulled, picked or dug up this morning! {shy}The seeds in the drawers are for me to sow. {happy}Bruno has some for you, by the fountain.",
            "You've the greenest thumbs in {village}! {happy}Even my carrots stand up straighter when you come in.",
            new[]
            {
                "Talk to your seedlings. It doesn't help them, but it helps you.",
                "Water in the morning, not at midday. Wet leaves in the noon sun, and, well. You'll see.",
                "A sprinkler on a channel of water does the watering for you. Then there's time for a second breakfast.",
                "A scarecrow keeps the crows away. Mine wears my grandmother's hat. The crows still fear her.",
                "I name every seed packet. This one is Dumpling. Dumpling is going to be a carrot.",
                "When they're gone, they're gone. But tomorrow there'll be more! That's the nice thing about gardens.",
                "Potatoes keep all winter, if you put them somewhere dark and dry, and don't wake them.",
                "Hanne and I have argued for years about whether rye is a seed or a bread. It's a seed. Obviously.",
            }),
        new("hanne", "Hanne", VillagerRole.Baker, null, 0.1f,
            new Appearance { Body = 1, Skin = 0, HairStyle = 3, HairColor = 3, Blush = 1, Hat = "headscarf_red", Top = "sweater_cream",
                Bottom = "long_skirt_red", Shoes = "clogs" },
            "Welcome, welcome! I'm Hanne, and this is my bakery. {shy}The ovens are lit at four every morning, so forgive the flour on my nose. {happy}Bring me eggs, milk and good vegetables, and I'll pay better than Tobiah!",
            "I've started saving the best bun of every batch for you. {happy}It's got your name on it, in sugar.",
            new[]
            {
                "Rye in the morning, honey cake at noon and a sweet bun for the walk home. That's the proper order.",
                "Bread doesn't rush, and neither should you. Sit by the fountain a while.",
                "Brannock comes in every morning for two loaves and says one is for his dog. He has no dog.",
                "Your eggs make the best sponge I've ever baked. It rose so high it knocked on the shelf.",
                "In winter the whole village comes to warm up by my ovens. I don't mind. More mouths to feed!",
            }),
        new("brannock", "Brannock", VillagerRole.Butcher, null, -0.34f,
            new Appearance { Body = 0, Skin = 3, HairStyle = 0, HairColor = 14, Hat = "", Top = "shepherd_vest",
                Bottom = "trousers_black", Shoes = "boots_black", Wrist = "cuff_leather" },
            "Brannock. Butcher. Don't mind the cleaver, it's friendlier than it looks. Bring me venison, boar, rabbit or duck from your hunts and I'll pay half again what Tobiah would. Good meat deserves good coin.",
            "You're all right, farmer. Most people flinch at the cleaver. You never did.",
            new[]
            {
                "Hunt the woods at dawn. The deer come down to drink, and the boar are still half asleep.",
                "Salt, smoke and time. That's all a ham needs. And someone to guard it from Hanne.",
                "Bring your cuts straight from the hunt and we'll both be happy. I pay best for meat.",
                "My grandfather swung this cleaver. His grandfather had Dorran's grandfather forge it. I just keep it sharp.",
                "A good stew needs two meats, a mushroom and patience. Ysolde says it needs a dragon's tear too. She's joking. I think.",
            }),
        new("dorran", "Dorran", VillagerRole.Smith, null, -0.14f,
            new Appearance { Body = 0, Skin = 4, HairStyle = 15, HairColor = 0, Hat = "", Top = "vest_black",
                Bottom = "trousers_brown", Shoes = "boots_brown", Wrist = "watch_leather" },
            "Ah, the new farmer! Dorran, smith of {village}. Tools, bars, blades, hinges. I buy ore and coal at a fair price, and my copper tools won't bend on the first rock.",
            "Here's a thing I don't say often: your swing's getting good. Keep the edge clean.",
            new[]
            {
                "Copper's soft, iron's honest, gold's vain. Coal's the only one that never complains.",
                "Listen to the anvil. When it rings clear, the metal's right.",
                "If you find a strange ore down in the castles, bring it here. I'd like to know what the old smiths used.",
                "Brannock wants a new cleaver. I've made him four. He keeps giving them to his nephews.",
            }),
        new("aldous", "Aldous", VillagerRole.Elder, null, -0.05f,
            new Appearance { Body = 0, Skin = 1, HairStyle = 11, HairColor = 6, Hat = "felt_hat", Top = "embroidered_shirt",
                Bottom = "trousers_green", Shoes = "boots_tan", Glasses = "glasses_halfmoon" },
            "Welcome to {village}, young farmer. I'm Aldous, and I keep the land records for the farm and the village. When your field grows too small for you, come and see me. I'll find you a plot.",
            "I've written your name in the village book. Not the land book, the other one. The one for people who belong here.",
            new[]
            {
                "Your farm was the first in the valley, did you know? {village} grew up along the road to it.",
                "I've written every birth, every wedding and every lost goat in these books for fifty years.",
                "The fountain went up the year of the long winter, to remind us the water always comes back.",
                "Marigold and Hanne have argued about rye for twenty years. I keep the minutes.",
                "Land's cheapest out in the wilds. But nothing beats a plot you can see from your own door.",
            }, LifeStage.Old),
        new("ysolde", "Ysolde", VillagerRole.Neighbor, "Retired Adventurer", 0.02f,
            new Appearance { Body = 1, Skin = 3, HairStyle = 2, HairColor = 13, Marks = 2, Hat = "", Top = "jerkin",
                Bottom = "trousers_black", Shoes = "boots_black", Cloak = "cape_short_green", Back = "quiver" },
            "Hm? Oh, the farmer. I'm Ysolde. I used to clear crypts for a living, now I grow tomatoes. Much safer. Mostly. If you ever go down into the old castles, come and talk to me first.",
            "If I were twenty years younger I'd follow you into a castle. As it is, I'll have the kettle on when you get back.",
            new[]
            {
                "Watch a boss before you swing. Every one of them gives itself away a heartbeat before it strikes.",
                "Always carry food into a crypt. There's no bakery down there.",
                "Skeletons aren't evil, you know. Just very, very tidy. They hate it when you move things.",
                "I lost three swords in a castle east of here. If you find them, keep them. I'm retired.",
                "Light keeps the night things away. A torch by your door and you'll sleep sound.",
                "Tomatoes don't bite. I find that very restful.",
            }),
        new("ilse", "Ilse", VillagerRole.Neighbor, "Lamplighter", -0.04f,
            new Appearance { Body = 1, Skin = 0, HairStyle = 12, HairColor = 0, Eyes = 1, Hat = "beret_navy", Top = "robe_night",
                Bottom = "trousers_black", Shoes = "boots_fur", Neck = "scarf_wool", Glasses = "glasses_round" },
            "{calm}Hello. {thinking}You're the farm. {shy}I'm the lamps. {calm}Ilse. I light them when it gets dark, and I put them out when it's light. That's the whole of it, really.",
            "The light at your place was on when I came up the road. I like it when it's on.",
            new[]
            {
                "It's quicker to light a lamp than to be cross about the dark.",
                "Tobiah says that I've got a cat's eyes. I haven't. I've got a map.",
                "If you look a little to one side of a faint star, you see it better. It works with people, too.",
                "I sleep till noon. Then somebody drops an anvil.",
                "When the clouds go, come up to the hill. You needn't bring anything.",
                "Vesna plays at sundown. That's how I know that it's time to get up.",
            }),
        new("vesna", "Vesna", VillagerRole.Neighbor, "Fiddler", 0.2f,
            new Appearance { Body = 1, Skin = 3, HairStyle = 11, HairColor = 1, Eyes = 2, Lips = 1, Blush = 1, Hat = "", Top = "bodice_red",
                Bottom = "long_skirt_black", Shoes = "boots_red", Neck = "beads_wood", Wrist = "bangles" },
            "{happy}Oh, a new face! And feet! Have you brought both of them? {laugh}Vesna! I play the fiddle, and I'm only here till Thursday, so don't get attached!",
            "I kept you a place at the front. It's the dog's, really, but I talked to him.",
            new[]
            {
                "There's a tune in that fountain. I've nearly got it.",
                "Never trust a village where nobody whistles.",
                "I've got everything I own in one bag. And there's still room for a cheese!",
                "Dorran's hammer is in four-four. Hanne's rolling pin is in three. When the wind's right, it's a waltz with a limp.",
                "I'm off on Thursday. Did I say?",
                "If you've got nothing nice to say, sing it. They'll never notice.",
            }),
    };

    public static FolkDef? FolkByKey(string? key) => key == null ? null : Folk.FirstOrDefault(f => f.Key == key) ?? Loners.FirstOrDefault(f => f.Key == key);
    public static FolkDef? FolkOf(Villager v) => FolkByKey(v.Folk);

    /// <summary>The home village's people, one for each of its houses, with ids from firstId.</summary>
    public static List<Villager> HomeFolk(VillageSite site, int firstId)
    {
        var list = new List<Villager>();
        for (int i = 0; i < site.Houses.Count && i < site.Folk.Count; i++)
        {
            var f = FolkByKey(site.Folk[i]);
            if (f == null) continue;
            list.Add(new Villager
            {
                Id = firstId + list.Count,
                Name = f.Name,
                LookSeed = Seeds.Mix(f.Key.Length, f.Name[0], 31),
                HomeId = site.Houses[i],
                Village = site.Name,
                Role = f.Role,
                Voice = f.Voice,
                Folk = f.Key,
            });
        }
        return list;
    }

    /// <summary>
    /// The home village has been built again somewhere else: each of its people moves into their new house,
    /// the same people with the same friendships. Anyone without a house there now moves out.
    /// </summary>
    public static void MoveIn(List<Villager> villagers, VillageSite site)
    {
        var lost = new List<Villager>();
        foreach (var v in villagers.Where(v => v.Folk != null))
        {
            int i = site.Folk.IndexOf(v.Folk!);
            if (i >= 0 && i < site.Houses.Count)
            {
                v.HomeId = site.Houses[i];
                v.Village = site.Name;
            }
            else lost.Add(v);
        }
        foreach (var v in lost) villagers.Remove(v);
    }

    /// <summary>Everybody who has a house in the home village and isn't about yet moves into it.</summary>
    public static void Join(List<Villager> villagers, WorldLayout layout)
    {
        if (layout.Villages.FirstOrDefault(v => v.Home) is not { } site) return;
        foreach (var v in ForHomeVillage(site, villagers))
            if (villagers.All(o => o.Folk != v.Folk))
            {
                v.Id = villagers.Count == 0 ? 1 : villagers.Max(o => o.Id) + 1;
                villagers.Add(v);
            }
    }

    /// <summary>For a world from before the home village: its people, numbered after everyone already living in the valley.</summary>
    public static List<Villager> ForHomeVillage(VillageSite site, IReadOnlyCollection<Villager> existing) =>
        HomeFolk(site, existing.Count == 0 ? 1 : existing.Max(v => v.Id) + 1);

    /// <summary>Marigold on what can go in the ground right now.</summary>
    public static string SowingTip(Season season)
    {
        var now = CropDb.Usual.Where(c => c.GrowsIn(season)).Select(c => c.Name.ToLowerInvariant()).Take(4).ToList();
        if (now.Count == 0) return "Nothing much wants sowing this time of year. Plan for spring, and rest your soil.";
        string list = now.Count == 1 ? now[0] : string.Join(", ", now.Take(now.Count - 1)) + " and " + now[^1];
        return $"Right now you can sow {list}. Bruno has the seeds. And if you can't wait for them to grow, well, here I am!";
    }
}
