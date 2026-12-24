namespace Highmeadow.Core;

/// <summary>The people of the home village as friends: who they are when you get to know them. (The two who came later are in BondFolk.Newcomers.)</summary>
public static partial class Bonds
{
    /// <summary>The things friends give at the end of their story: they hang on a wall or stand in a room, and are never sold.</summary>
    public static readonly HashSet<string> Keepsakes = new()
        { "marens_ribbon", "pressed_flower", "old_bertha", "hunters_knife", "hand_bell", "first_page", "wyns_sword", "first_lens", "half_a_tune" };

    /// <summary>What comes to mind on stopping in front of one of them.</summary>
    static readonly Dictionary<string, string[]> Memories = new()
    {
        ["marens_ribbon"] = new[]
        {
            "The ribbon's gone soft with being carried. It still smells a little of waistcoat.",
            "First prize, third year running. She never did tell anyone her secret. Don't crowd them, and don't fuss.",
            "You straighten it. It hangs crooked again at once. It must have been Tobiah's all right.",
        },
        ["pressed_flower"] = new[]
        {
            "Blue all the way through, even now. There isn't another like it on any wall in the world.",
            "It leans a little towards the window, though it's been flat between two panes for ages.",
            "Black marsh soil, a lantern, and somebody who was afraid of the dark. That's how you make one.",
        },
        ["old_bertha"] = new[]
        {
            "You tell Bertha the news. She bubbles in all the right places.",
            "Good evening, Bertha. She's doubled since this morning, and looks pleased about it.",
            "You feed her a spoon of flour. Sixty-one years old, and still growing.",
        },
        ["hunters_knife"] = new[]
        {
            "The handle's worn to the shape of three people's hands. Four, now.",
            "You didn't hear a knock, did you? No. It's not that time of year yet.",
            "One edge is enough for anybody.",
        },
        ["hand_bell"] = new[]
        {
            "It rings clear. Far away, somebody drops a hammer and starts to run.",
            "It rings, and it goes on ringing a little longer than you'd think it could.",
            "One clear note. Your ore, an old nail, and a bell that cracked in the long winter.",
        },
        ["first_page"] = new[]
        {
            "'Came over the pass. Valley green. Will stay.' Nobody ever found out who wrote it.",
            "Nine people and two goats. Somebody has drawn the goats in the margin.",
            "Under the glass the ink has gone brown. The words haven't gone anywhere.",
        },
        ["wyns_sword"] = new[]
        {
            "You count the notches. You always get a different number.",
            "The stick by the door is for lessons. This is for remembering.",
            "The shoulder always knows first.",
        },
        ["first_lens"] = new[]
        {
            "Scratched, and no use at all. Every star she ever saw has been through it.",
            "You hold it up to the window. The window's upside down in it, and very far away, and quite happy.",
            "Three weeks of sand. Neither of the two bits of glass meant to.",
        },
        ["half_a_tune"] = new[]
        {
            "There's jam on it. It's just where the tune turns round.",
            "Two halves, in two hands, on one sheet of paper. You find that you're humming it.",
            "At the very bottom she's written: 'And home.' It's underlined twice.",
        },
    };

    /// <summary>A word on something a friend gave, or null for any other thing.</summary>
    public static string? Remember(string item, Random rng) => Memories.TryGetValue(item, out var lines) ? lines[rng.Next(lines.Length)] : null;

    public static readonly IReadOnlyList<Nature> All = new[]
    {
        // ───────────────────────── Tobiah: a grandfather by choice ─────────────────────────
        new Nature("tobiah", Season.Fall, 9)
        {
            Stages = new[] { "New neighbour", "Good neighbour", "Porch company", "Old friend", "Like family", "Family" },
            Way = "Company. He counts visits, so stop for a chat every day.",
            Loves = new[] { "pumpkin", "pumpkin_pie", "pumpkin_soup", "rocking_chair", "beer" },
            Likes = new[] { "#crop", "#sweet", "bread", "baked_potato", "veggie_stew", "leek_soup", "egg" },
            Dislikes = new[] { "#fish", "#gem", "#ore", "#potion" },
            Hates = new[] { "shadow_essence", "spider_eye", "charred_meat" },
            Thanks = new[]
            {
                "{cross}What in the valley is that? Take it outside. Further. Past the fence.",
                "{thinking}Ah. {Item}. Well. It's the thought, isn't it? {wink}What was the thought?",
                "{happy}That's kind of you. I'll find a use for it. I find a use for everything, ask my shed.",
                "{happy}Now that's neighbourly. {Item}! I'll have it with my feet up.",
                "{surprised}For me? {Item}? {happy}Well, I'll be. You've been talking to my stomach behind my back.",
            },
            Again = "{wink}{Item} again! I've still got half of the last. {happy}I'll manage.",
            OnBirthday = "{surprised}You remembered! {happy}Seventy-three, and that's the first birthday present I've had since Maren. Come here, you.",
            Birthday = "{happy}It's my birthday. Don't tell anyone. {laugh}I've already told everyone.",
            News = "{happy}Heard good things about your farm today. All right, I said them. But people nodded.",
            Later = new[]
            {
                (2, "{thinking}You know what this stand needs? A second chair. No reason. Just in case somebody wanted to sit."),
                (2, "{happy}That's four days running you've stopped. Not that I count. {wink}I count."),
                (4, "{calm}Maren used to say a farm's like a dog. Feed it every day and it'll forgive you the rest."),
                (4, "{laugh}Brannock helped me with a crate this morning. Said nothing the whole way. Best conversation I've had all week."),
                (6, "{calm}I walked past your place last night and the lamp was lit. {happy}Eleven years that window was dark."),
                (6, "{happy}I've started bringing two apples to the stand. One's for you. If you're late I eat it, mind."),
                (8, "{calm}If my nephew comes asking, I've told him: the farmer down the road is who you talk to about me."),
                (8, "{shy}I was telling Maren about you this morning. I do that. {happy}She'd have had you fed and married by now."),
                (10, "{happy}Here's my family. {laugh}Late, muddy, and no hat on."),
            },
            Favours = new Favour[]
            {
                new(4, "Pays you 5% more at his stand.") { Pays = 0.05f },
                new(7, "Pays you 10% more at his stand.") { Pays = 0.1f },
                new(10, "Puts in a word with the city: everything you sell brings 5% more.") { Pays = 0.1f, Boost = Boost.SellPrice, Amount = 0.05f },
            },
            About = new[]
            {
                (0, "Buys whatever the farm makes, at his stand, from six till seven."),
                (2, "Farmed the land next to yours for forty years."),
                (4, "Was married to Maren, who took the ribbon at the fair three years running."),
                (6, "Has grown Maren's marrows from her own seed every year since."),
                (8, "Kept away from the orchard for eleven springs."),
                (10, "Has left you the orchard, and won't discuss it."),
            },
            Leaves = new[] { "egg", "honey", "wild_berries", "strawberry_jam" },
            Scenes = new[]
            {
                new HeartScene("tobiah3", 3, "Two cups", "An evening on your porch", "Tea on the porch",
                    "{happy}Are you home this evening? I've a mind to bring you a cup of something. Two cups, if I don't trip.",
                    new[]
                    {
                        "{happy}There you are. I've carried two cups all the way from my own kitchen, and spilled only one and a half.",
                        "{calm}I used to sit on this very porch, you know. The old farmer and I, and Maren, my wife. She'd shell peas and tell us both what we'd done wrong that day.",
                        "{thinking}Nobody's sat here with a cup of anything for eleven years. I'd walk by, look at the empty step, and walk a bit faster.",
                        "{calm}So. What made you take on a place like this? Weeds to the windowsill, roof like a sieve. A sensible person would have kept walking.",
                    },
                    new[]
                    {
                        new Reply("I wanted to grow something.", 6, "{laugh}Ha! That's what I said at your age. {calm}Grew mostly blisters, the first year. Then the marrows came."),
                        new Reply("I'm not very sensible.", 6, "{laugh}Good! Sensible folk make terrible farmers. They look at the sky and stay in bed."),
                        new Reply("It was cheap.", 4, "{laugh}Honest, too! Maren would have liked you. She haggled over the price of our wedding."),
                    },
                    new[]
                    {
                        "{happy}Well, the step's not empty any more. Drink up, it's better warm. {wink}It isn't good warm, mind. Only better.",
                        "Oh, and these. For the bed along the fence. It always did well with pumpkins, that bed.",
                    }, "pumpkin_seeds", 6) { Yes = "Share a cup" },
                new HeartScene("tobiah6", 6, "Maren's marrows", "Harvest time, up by the mill", "Harvest at the old mill",
                    "{thinking}Would you walk up to the mill with me? There's a field there I'd like somebody to see. {shy}Somebody besides the crows.",
                    new[]
                    {
                        "{calm}This field was hers. I did the turnips, down there where nobody looks. Maren had the good soil and the sun, and she'd earned both.",
                        "{happy}Three years running she took the ribbon at the fair. The fourth year the judge's own cousin won, with a marrow like a boiled sock, and she clapped louder than anyone.",
                        "{sad}The last autumn she couldn't lift the basket. So she sat on the wall there and pointed. 'Left, Tobiah. No. Left.' {calm}I'd have carried that basket to the moon.",
                        "{thinking}I've kept some of her seed every year since. Plant it, pick it, keep the seed. Never told anyone. It seemed a daft sort of thing to do.",
                    },
                    new[]
                    {
                        new Reply("It isn't daft at all.", 8, "{shy}No. No, I suppose it isn't. {calm}Blow your nose, Tobiah, there's company."),
                        new Reply("Let's plant some on my farm.", 10, "{surprised}On the old place? {happy}She'd be back where she started. We courted over that fence, you know."),
                        new Reply("You could sell them.", 2, "{laugh}Sell them! To the city? They'd slice her up with vinegar. {calm}No. Some things you just keep going."),
                    },
                    new[]
                    {
                        "{happy}Come on. If we're quick we'll get the whole row in before the light goes. You lift, I'll point.",
                        "{calm}And I want you to have this. It's no good to anybody in my attic. She'd rock in it and tell me I was holding the pea bowl wrong.",
                    }, "rocking_chair") { Yes = "Walk to the mill" },
                new HeartScene("tobiah9", 9, "Eleven springs", "A spring morning, in the orchard", "Orchard in blossom",
                    "{shy}I put my hat on this morning, and my feet wanted to go somewhere they haven't been in a long while. {calm}Would you come with me?",
                    new[]
                    {
                        "{calm}We planted these the week we were married. Maren dug, and I held the trees. I was better at holding.",
                        "{sad}Eleven springs I've kept to the road while they were in flower. I'd smell it, and turn round. {thinking}And today I find I only wanted somebody to stand next to.",
                        "{calm}I've no children, you know that. There's a nephew in the city who sends a card when he remembers which month I was born in.",
                        "{calm}So I went to see Aldous. He's written it in his book. When I'm done with this orchard, it's yours. {cross}Don't argue. I'm old, I'm allowed to be stubborn.",
                    },
                    new[]
                    {
                        new Reply("You're not going anywhere.", 6, "{laugh}I should hope not! I've beans in. {happy}But when I do, I'll go easier."),
                        new Reply("I'd be proud to look after it.", 8, "{happy}I know you would. I knew it the first week, when I saw you down on your knees talking to a radish."),
                        new Reply("(Put an arm round him.)", 8, "{surprised}Oh. {shy}Well. {happy}Well, now. You'll have my hat off."),
                    },
                    new[]
                    {
                        "{happy}There's a bench under the big one. Two can sit on it. I measured.",
                        "{shy}And this has been in my waistcoat long enough. It's the third one, the best one. {calm}Hang it where you'll see it in the mornings.",
                    }, "marens_ribbon") { Yes = "Walk with him" },
            },
        },

        // ───────────────────────── Marigold: a garden friend ─────────────────────────
        new Nature("marigold", Season.Spring, 17)
        {
            Love = true,
            Stages = new[] { "Customer", "Regular", "Fellow gardener", "Garden friend", "Confidante", "Kindred spirit" },
            Way = "Growing things. Every good harvest makes her happy.",
            Loves = new[] { "sunflower", "edelweiss", "enchanted_rose", "strawberry_cake", "growth_elixir" },
            Likes = new[] { "#flower", "#crop", "#seed", "#forage", "honey", "berry_tart", "owl_statue" },
            Dislikes = new[] { "#meat", "#ore", "#bar", "steak", "roast_meat", "salami" },
            Hates = new[] { "cigarette", "charred_meat", "bone", "spider_eye" },
            Thanks = new[]
            {
                "{surprised}Oh! It's... {cross}no. No, I'm sorry. The seedlings are already hiding.",
                "{shy}{Item}. How... sturdy. I'll put it behind the watering cans, where it's safe. And out of sight.",
                "{happy}Aren't you kind! I'll give it a name and a shelf.",
                "{happy}Ooh, {item}! Look at the colour of it! Look, everyone! {shy}There's nobody here. I was telling the seedlings.",
                "{surprised}{Item}? {laugh}Oh, oh, OH! I'm going to put it right in the window, and then I'm going to stand outside and look at it!",
            },
            Again = "{laugh}Another {item}! I'll introduce it to its cousin.",
            OnBirthday = "{surprised}You didn't! {laugh}You did! {happy}I'm going to press the ribbon and keep it. I don't care if there isn't a ribbon, I'll find one!",
            Birthday = "{happy}Guess what day it is! No, guess! {laugh}It's my birthday! I've had cake for breakfast! With a candle in it, and a radish!",
            News = "{happy}I saw your cart go by! All that, out of my little packets! {shy}I may have waved at a radish.",
            Later = new[]
            {
                (2, "{happy}I kept the good carrots back for you. {laugh}They've been asking all morning when you're coming."),
                (2, "{thinking}Do you ever feel a plant looking at you? {shy}No. Me neither."),
                (4, "{calm}Grandmother had one rule: never plant angry. {wink}She broke it once, and we had nettles for ten years."),
                (4, "{cross}Hanne says rye is a bread. {laugh}I said, then plant a loaf and see! She's not spoken to me since Tuesday. She'll be round at noon with cake."),
                (6, "{shy}I used to practise talking on the scarecrow, you know. {happy}You're much easier. You answer."),
                (6, "{thinking}When the shop's quiet I look at the map on the wall. {calm}All those roads. I've walked about an inch of it."),
                (8, "{happy}I dreamed we had a garden so big that we needed a boat. You were bailing out the lettuces."),
                (8, "{calm}You know the best part of the day? {happy}When the bell goes, and it's you."),
                (10, "{happy}I've named the best apple tree after you. {laugh}It's crooked, and it never stops!"),
            },
            Favours = new Favour[]
            {
                new(4, "Everything in her shop is 10% cheaper.") { Cheaper = 0.1f },
                new(7, "Everything in her shop is 20% cheaper.") { Cheaper = 0.2f },
                new(10, "Taught you her grandmother's way with soil: watered crops grow two steps in a night 8% more often.")
                    { Cheaper = 0.2f, Boost = Boost.CropGrowth, Amount = 0.08f },
            },
            About = new[]
            {
                (0, "Grows all that's in the garden shop herself, and names every packet of seeds."),
                (2, "Learned it all from her grandmother, who was fearsome."),
                (4, "Has a packet with no name on it, and has never dared to plant it."),
                (6, "Is afraid of the dark, and has never left the valley."),
                (8, "Planted the seed after all."),
                (10, "Has stood on the pass, and seen that it goes on."),
            },
            Leaves = new[] { "sunflower", "carrot", "strawberry", "potted_plant" },
            Scenes = new[]
            {
                new HeartScene("marigold3", 3, "The packet with no name", "A rainy day in the garden shop", "Rain on the shop window",
                    "{happy}It's going to rain, I can feel it in the bulbs. Come by the shop, will you? {happy}There's a seed packet I want to show you.",
                    new[]
                    {
                        "{happy}Perfect weather! Nobody comes out for carrots in the rain, so I can introduce you properly. These are next year's. This is Dumpling. That's Philippa. Those are the twins.",
                        "{thinking}And this one hasn't got a name. Grandmother left it in the bottom drawer with no label on. And she labelled everything. She labelled the labels.",
                        "{shy}I've had it nine years, and I've never planted it. If it comes to nothing, then it's nothing, isn't it? {calm}As long as it's in the packet, it could be anything.",
                    },
                    new[]
                    {
                        new Reply("Plant it. That's what seeds are for.", 6, "{surprised}You say it just like that! {thinking}That's what she'd have said. Right before she hit me with the trowel."),
                        new Reply("Keep it until you're ready.", 7, "{happy}That's kind. Everybody else says 'plant it' as if it were like posting a letter."),
                        new Reply("What if it's a turnip?", 6, "{laugh}Then it'll be the most looked-forward-to turnip in history!"),
                    },
                    new[]
                    {
                        "{happy}I'll put it here on the windowsill, where I can see it. And it can see me.",
                        "And you take these home. They've got names already, but you may change them.",
                    }, "sunflower_seeds", 8),
                new HeartScene("marigold6", 6, "Moon soil", "Midnight, in the marsh", "The witch's marsh",
                    "{shy}I'm going to do something silly tonight, and I need somebody with a lantern. {surprised}And boots! Have you got boots?",
                    new[]
                    {
                        "{surprised}You came! In boots! {happy}Good. Stay off the green bits. The green bits aren't ground.",
                        "{calm}Baba Yaga says my seed wants black marsh soil, dug at night. I asked her why at night. {cross}She said, because in the day she's asleep, and couldn't watch me fall in.",
                        "{shy}I don't like the dark. I sell sunflowers! Everything I know about happens before supper.",
                        "{sad}I've never been out of the valley, either. Hanne's been to the city twice. I always say I've the shop to mind. {shy}The truth is, I get as far as the foot of the pass, and my knees stop.",
                    },
                    new[]
                    {
                        new Reply("We'll go up the pass together.", 10, "{surprised}Would you? Slowly? {happy}With sandwiches?"),
                        new Reply("You're in a swamp at midnight.", 9, "{surprised}I am, aren't I? {laugh}I'm in a swamp! At midnight! Hanne will never believe it!"),
                        new Reply("Home isn't a bad place to be.", 6, "{calm}No. It isn't. {thinking}It's only that I'd like to have chosen it."),
                    },
                    new[]
                    {
                        "{happy}There! One bucket of the blackest muck in the world. Smell that! {surprised}No, don't.",
                        "{calm}Hold the light. I'm planting it tonight, before I change my mind. {happy}And this is for you. The witch gave me two, and one is plenty for one seed.",
                    }, "growth_elixir"),
                new HeartScene("marigold9", 9, "As far as the pass", "The top of the pass, at sunrise", "Above the clouds",
                    "{surprised}I've made sandwiches. {shy}You said, once. Up the pass. {happy}I think it has to be today, because I've made so many sandwiches.",
                    new[]
                    {
                        "{surprised}Don't say anything. Don't say 'nearly there'. {shy}Is that the edge? That's the edge. I'm at the edge.",
                        "{happy}Look at it! It goes on! There are whole other valleys just lying about down there, with nobody from here looking at them!",
                        "{calm}It came up, you know. Grandmother's seed. One stalk, and this morning, one flower. Blue. {surprised}It isn't in any of her books. It isn't in any book!",
                        "{shy}So it needs a name. A real one, to be written down. And I thought, well. You held the lantern.",
                    },
                    new[]
                    {
                        new Reply("Lantern bell.", 8, "{happy}Lantern bell. Oh, that's good. It even hangs its head a bit, the way you do when you're tired."),
                        new Reply("Marigold's courage.", 10, "{shy}You can't call it... {happy}Oh, go on, then. Write it down before I get sensible."),
                        new Reply("Dumpling the Second.", 8, "{laugh}Dumpling the Second! She'll be unbearable about it! {happy}Yes. Yes!"),
                    },
                    new[]
                    {
                        "{happy}I'm leaving the first flower up here, where she can see the view. {calm}She never came up either, you know. She told me so once. I'd forgotten that.",
                        "{shy}The second one's for you. I pressed it between two panes. {happy}It's the only one in the world on anybody's wall.",
                    }, "pressed_flower"),
            },
        },

        // ───────────────────────── Hanne: somebody who feeds you ─────────────────────────
        new Nature("hanne", Season.Winter, 4)
        {
            Love = true,
            Stages = new[] { "Hungry stranger", "Regular", "Official taster", "Kitchen friend", "Favourite mouth", "One of the family" },
            Way = "Cooking. She can smell it when you've made something good.",
            Loves = new[] { "honey", "strawberry", "egg", "cheese", "hazelnut", "candied_hazelnuts" },
            Likes = new[] { "#animal", "#crop", "flour", "sugar", "wild_berries", "blueberry", "mint", "hot_cocoa", "#flower" },
            Dislikes = new[] { "bread", "#ore", "#bar", "#fish", "#potion" },
            Hates = new[] { "cigarette", "charred_meat", "spider_eye", "shadow_essence", "bone" },
            Thanks = new[]
            {
                "{cross}Not in my bakery! Out, out, and wash your hands!",
                "{shy}{Item}. You've brought {item} to a bakery. {laugh}Well, you're a brave one.",
                "{happy}Thank you, dear. I'll see what I can bake round it.",
                "{happy}Oh, lovely {item}! That's going straight in the bowl.",
                "{surprised}{Item}! {happy}Look at that. Sit down, sit down, I'm lighting an oven just for this.",
            },
            Again = "{wink}More {item}! You'll have me baking the same cake all week. {happy}Not that I mind.",
            OnBirthday = "{surprised}For me? {shy}I always bake the birthday cakes, you know. Nobody ever thinks to... {happy}come here and get flour on you.",
            Birthday = "{happy}It's my birthday, so today everything's a bit bigger than it should be. {laugh}Including me!",
            News = "{thinking}You've been cooking. I can smell it on your sleeves. {happy}Good. A bit more salt next time.",
            Later = new[]
            {
                (2, "{thinking}You're thinner than last week. {cross}Don't tell me you're not. I've an eye for dough."),
                (2, "{happy}You can tell everything about people by which end of the loaf they start."),
                (4, "{calm}Four in the morning is the best hour there is. Nobody wants anything. It's just me, and the fire, and the bread thinking about it."),
                (4, "{laugh}Marigold's been round. We had a terrible row about rye, and she stayed for lunch."),
                (6, "{shy}I burnt a tray today. First in nine years. {happy}I was thinking up something for you."),
                (6, "{thinking}Brannock's second loaf. I've thought about it. {happy}Whoever it's for, they've been eating well for six years. That's good enough for me."),
                (8, "{calm}My mother said, you bake for the people at the table, not for the bread. {happy}Yours is the first place I lay now."),
                (8, "{happy}Leave your boots on, never mind the floor. {cross}No, the other floor. {laugh}Oh, come in!"),
                (10, "{happy}Bertha sends her love. How's yours? Is she bubbling? {surprised}You ARE feeding her?"),
            },
            Favours = new Favour[]
            {
                new(4, "Gives you a warm sweet bun with the first hello of the day.") { Daily = "sweet_bun" },
                new(7, "Everything in her bakery is 20% cheaper.") { Cheaper = 0.2f },
                new(10, "Showed you how to season: food gives you 15% more energy and health.") { Cheaper = 0.2f, Boost = Boost.FoodBoost, Amount = 0.15f },
            },
            About = new[]
            {
                (0, "Bakes for all of the village. The ovens are lit at four."),
                (2, "Doesn't trust anybody who leaves the crust."),
                (4, "Has given you the job of taster. No wages, all the crumbs."),
                (6, "Was asked to run forty ovens in the city."),
                (8, "Went to see them, and was home before the bread was stale."),
                (10, "Has split Old Bertha with you. That's how it's done, with family."),
            },
            Leaves = new[] { "honey_cake", "bread", "berry_tart", "cookies" },
            Scenes = new[]
            {
                new HeartScene("hanne3", 3, "Taster wanted", "Early on market day", "Market morning",
                    "{happy}You eat, don't you? Good. Come and find me on the square before the market opens. {wink}And come hungry!",
                    new[]
                    {
                        "{happy}Quick, before they open! Three loaves, the same flour, the same oven. One of them is going on these tables for the rest of my life. Close your eyes.",
                        "First one. {thinking}Second one. {cross}Don't make a face, you don't know which it is yet. {calm}Third.",
                        "{shy}I'd ask Brannock, but Brannock says 'bread' to everything. And Marigold only wants to know if it's rye.",
                    },
                    new[]
                    {
                        new Reply("The first. It's the crust.", 6, "{happy}The crust! Yes! I turned the tray that time. You've a tongue in your head."),
                        new Reply("The second. It tastes like home.", 8, "{surprised}That one's my mother's. I didn't change a thing. {shy}I only wanted to see if anybody would notice."),
                        new Reply("Can I try all three again?", 6, "{laugh}That is the best answer anybody has ever given me!"),
                    },
                    new[]
                    {
                        "{happy}You've got the job. No wages, all the crumbs.",
                        "{wink}And take these home with you. I can't sell a loaf that's had a bite out of it.",
                    }, "bread", 4),
                new HeartScene("hanne6", 6, "The letter", "In the fields, before a storm", "Before the storm",
                    "{shy}Have you got a minute? Not here. {thinking}Somewhere there's nobody listening who eats my bread.",
                    new[]
                    {
                        "{surprised}I ran. I've flour in my shoes. {shy}Just let me get my breath. There's a letter.",
                        "{thinking}The Grand Hotel, in the city. Forty ovens! They tasted the honey cake that goes down with Tobiah's crates, and they want me to come and run the whole kitchen.",
                        "{sad}I've read it nine times. I keep thinking: forty ovens. {calm}And then I think: and who lights mine?",
                        "{shy}I've told nobody. If I tell Marigold she'll cry, and if I tell Aldous he'll write it down. So I'm telling you. What would you do?",
                    },
                    new[]
                    {
                        new Reply("Go and see. You can come back.", 9, "{thinking}Go and see. Not go. Go and see. {happy}That's a much smaller suitcase."),
                        new Reply("We'd miss you terribly.", 9, "{shy}There. That's all I wanted somebody to say, and I hadn't the nerve to ask for it."),
                        new Reply("Forty ovens is a lot of washing up.", 7, "{surprised}It is! {laugh}It IS! Forty! I've got one scraper!"),
                    },
                    new[]
                    {
                        "{surprised}Look at that sky! Come on, run, or we'll both be dough!",
                        "{calm}And thank you. I'll sleep on it. No, {happy}I'll bake on it. That's better. Here, I had this in my apron the whole time.",
                    }, "honey_cake", 2),
                new HeartScene("hanne9", 9, "Old Bertha", "An evening on your porch", "Tea on the porch",
                    "{happy}Are you in tonight? I'm bringing somebody round to live with you. {laugh}Don't look like that! She's very quiet.",
                    new[]
                    {
                        "{happy}Shove up. I've walked all the way with this on my hip, like a baby. {cross}Don't shake it. She doesn't like being shaken.",
                        "{calm}This is Old Bertha. My mother's sourdough, and her mother's before that. She's sixty-one, she lives in a crock, and every loaf in {village} comes out of her.",
                        "{thinking}I went to the city, you know. Two days. Lovely kitchen. They keep theirs in a steel drum with a number on it. {cross}A number!",
                        "{shy}And on the way home I thought: nobody's ever had a piece of Bertha outside the family. So I've split her. This half's yours. If my roof ever falls in, she's safe with you, and if yours does, she's safe with me. {calm}That's how it's done, with family.",
                    },
                    new[]
                    {
                        new Reply("I'll feed her every day.", 8, "{happy}Twice, in summer. And talk to her. She likes gossip."),
                        new Reply("I don't know what to say.", 8, "{laugh}Say 'good evening, Bertha'. She's right there."),
                        new Reply("(Hug her, round the crock.)", 8, "{surprised}Oh! Mind the... {happy}oh, never mind. She's been squashed by better."),
                    },
                    new[]
                    {
                        "{happy}Now. Have you got flour in? {laugh}Of course you haven't. I've brought flour.",
                    }, "old_bertha"),
            },
        },

        // ───────────────────────── Brannock: quiet company ─────────────────────────
        new Nature("brannock", Season.Fall, 22)
        {
            Stages = new[] { "Stranger", "Customer", "Quiet company", "Hunting friend", "Trusted hand", "Sworn friend" },
            Way = "Hunting. He thinks more of what you bring home than of what you say.",
            Loves = new[] { "venison", "hunters_stew", "goulash", "beer", "meat_pie" },
            Likes = new[] { "#meat", "#forage", "roast_meat", "steak", "jerky", "bread", "salami", "rabbit_stew", "roast_duck", "iron_bar" },
            Dislikes = new[] { "#sweet", "#flower", "#jewel", "garden_salad" },
            Hates = new[] { "charred_meat", "snowball", "enchanted_rose" },
            Thanks = new[]
            {
                "{cross}No.",
                "{thinking}...{Item}. {calm}My sister might want it. I haven't got a sister.",
                "{calm}Hm. Thanks. It'll get used.",
                "{happy}Good. {Item}. {calm}Good.",
                "{surprised}...{Item}. {happy}Now you're talking. {calm}You weren't talking. That's what I like.",
            },
            Again = "{calm}{Item} again. {happy}Good. I don't like surprises.",
            OnBirthday = "{surprised}Who told you? {cross}Hanne told you. {shy}...It's a good present.",
            Birthday = "{cross}It's my birthday. I'd rather nobody mentioned it. {shy}...You can mention it.",
            News = "{happy}Heard you brought something down in the woods. {calm}Clean shot, they said. Good.",
            Later = new[]
            {
                (2, "{calm}You don't chatter. People who don't chatter get the good cuts."),
                (2, "{thinking}Fourteen days of rain once. My father and I sat in the hut and said three things. {happy}Good trip."),
                (4, "{calm}If you're ever in the woods and it goes quiet, stop. It's not quiet. Something's listening."),
                (4, "{cross}Tobiah hums. {calm}All day. The same bit. I've started humming it."),
                (6, "{shy}Button took the bread out of my hand and then he sat on my foot. {calm}Just thought you'd want to know."),
                (6, "{thinking}I don't have a lot of friends. {calm}I've got enough. It was nearly enough before you came."),
                (8, "{calm}Dorran asked who I'd want along if something bad came down off the hills. I said your name. {happy}He said, me too."),
                (8, "{happy}Sit. I'll cut you something. {calm}No, not from there. That's the shop side."),
                (10, "{calm}...{happy}Aye. Good to see you."),
            },
            Favours = new Favour[]
            {
                new(4, "Pays you 10% more for meat and meat dishes.") { Pays = 0.1f },
                new(7, "Pays you 20% more, and his cuts are 10% cheaper.") { Pays = 0.2f, Cheaper = 0.1f },
                new(10, "Showed you how to hold a blade: swords hit 2 harder.") { Pays = 0.2f, Cheaper = 0.1f, Boost = Boost.MeleeDamage, Amount = 2 },
            },
            About = new[]
            {
                (0, "Butcher. Don't mind the cleaver."),
                (2, "Buys two loaves every morning, and says one's for his dog. He has no dog."),
                (4, "Goes fishing without bait, so that nothing bites."),
                (6, "Feeds a blind badger called Button. Nobody's to know."),
                (8, "Hadn't had anybody to go hunting with for fourteen years."),
                (10, "Gave you his grandfather's knife, and knocks on your door before dawn."),
            },
            Leaves = new[] { "jerky", "salami", "venison", "morel" },
            Scenes = new[]
            {
                new HeartScene("brannock3", 3, "Nobody talks", "The lake, before breakfast", "Early bite",
                    "{thinking}...You fish? {calm}The pier. Before it's light. Don't bring anyone.",
                    new[]
                    {
                        "{cross}You're late. The sun's been up nearly a minute.",
                        "{calm}Sit. Line in. Don't talk. The fish don't like talk. {thinking}...That's why I come.",
                        "{calm}...",
                        "{thinking}Two years I've been coming to this pier, and I've never caught one. Not one. {shy}If anybody asks, I say they were small, and I put them back.",
                    },
                    new[]
                    {
                        new Reply("(Say nothing. Watch the water.)", 10, "{happy}...Good. {calm}You're good at this."),
                        new Reply("There's no bait on your hook.", 7, "{surprised}I know. {calm}If I put bait on, something might bite. Then I'd have to get up."),
                        new Reply("I'll teach you, if you like.", 5, "{thinking}Hm. {calm}Maybe. Next year."),
                    },
                    new[]
                    {
                        "{calm}Same time next week. Bring something to eat. {cross}Don't bring Tobiah. He hums.",
                        "{happy}Here. For the walk back.",
                    }, "jerky", 3) { Yes = "Go fishing" },
                new HeartScene("brannock6", 6, "Two loaves", "A wet evening on the forest path", "Homeward in the rain",
                    "{shy}If you see me go up the forest path tonight, you didn't see me. {thinking}...{calm}You could bring a lantern.",
                    new[]
                    {
                        "{surprised}What are you doing out in this? {cross}...You followed the bread. {calm}Fine. Keep your voice down, then.",
                        "Every morning I buy two loaves and say one's for my dog. Hanne laughs, because I've got no dog. {thinking}Come here. Slowly. Under the bank, by the stump.",
                        "{happy}That's Button. Badger. Blind as a boot. {calm}Something got at him when he was small, and his own lot left him. He knows my step. He takes it out of my hand, see? Like a gentleman.",
                        "{shy}I cut up animals for a living. I know what it looks like. That's why I say it's a dog.",
                    },
                    new[]
                    {
                        new Reply("You've got a good heart.", 9, "{cross}Don't. {shy}...Don't say it where people can hear."),
                        new Reply("I won't tell a soul.", 8, "{calm}I know. I wouldn't have let you catch me, otherwise. {happy}You walk like a cow."),
                        new Reply("Can I feed him?", 10, "{calm}Flat hand. Let him find it. {surprised}...There. {happy}He doesn't do that for anybody."),
                    },
                    new[]
                    {
                        "{calm}If I'm ever ill, the second loaf's your job. Rye. He spits out the white.",
                        "{happy}Come on, you're soaked. There's stew. Take a pot with you.",
                    }, "hunters_stew", 2) { Yes = "Bring a lantern" },
                new HeartScene("brannock9", 9, "The second night", "By the fire, a long way up the valley", "The merchant's fire",
                    "{calm}I'm going up the valley. Two nights. {thinking}One hunt a year, my grandfather did. {shy}You'd need a blanket.",
                    new[]
                    {
                        "{happy}Good fire. You can lay a fire now. {calm}When you came, you built them like a bird's nest.",
                        "{calm}This knife was my grandfather's. Dorran's grandfather made it, the same iron as the cleaver. He took it on one hunt a year, with one other person. He said you find out who somebody is by the second night.",
                        "{thinking}He took my father. My father took me. Then there was nobody to take. Dorran talks. Tobiah's got his knees. So it's hung on a nail for fourteen years.",
                        "{shy}...This is the second night.",
                    },
                    new[]
                    {
                        new Reply("And who am I, then?", 8, "{thinking}Somebody who gives away the dry blanket and says they weren't cold. {calm}I saw."),
                        new Reply("Next year it's my turn to cook.", 8, "{surprised}Next year, is it? {laugh}Ha! {happy}Good. You can't be worse than me."),
                        new Reply("(Put another log on the fire.)", 10, "{happy}...Aye. {calm}That's what he'd have done."),
                    },
                    new[]
                    {
                        "{calm}Take it. The knife. I've got the cleaver, and one edge is enough for anybody.",
                        "{happy}Hang it where you can see it. And come when I knock.",
                    }, "hunters_knife") { Yes = "Go on the hunt" },
            },
        },

        // ───────────────────────── Dorran: a master and his right hand ─────────────────────────
        new Nature("dorran", Season.Summer, 26)
        {
            Stages = new[] { "Customer", "Regular", "Steady hand", "Forge friend", "Right hand", "Partner at the anvil" },
            Way = "Ore. Every vein you open up is a story he wants to hear.",
            Loves = new[] { "mithril_ore", "mithril_bar", "gold_bar", "obsidian", "steak" },
            Likes = new[] { "#ore", "#bar", "#gem", "beer", "roast_meat", "bacon_eggs", "goulash" },
            Dislikes = new[] { "#flower", "#potion", "garden_salad", "#forage" },
            Hates = new[] { "snowball", "charred_meat", "spider_eye" },
            Thanks = new[]
            {
                "{surprised}What's that? {cross}Not near the fire! Not near me!",
                "{thinking}{Item}. Hm. I could try melting it. {shy}I'll say I tried melting it.",
                "{happy}That's decent of you. There's always a hook for one more thing in here.",
                "{happy}Ha! {Item}! Now that's a present. None of your ribbons.",
                "{surprised}Is that... {laugh}{Item}! Listen to it! {happy}No, listen. Flick it with your nail. Beautiful!",
            },
            Again = "{laugh}{Item}, and {item} again! You strike the same spot twice, like a proper smith.",
            OnBirthday = "{surprised}A birthday present! {laugh}I've made thirty for other people this year, and do you know how many I've had? {happy}Look at that. One!",
            Birthday = "{happy}It's my birthday. I'm shutting early! {thinking}Well. I'm finishing two hinges and a pan, and then I'm shutting early.",
            News = "{happy}You've been down at the rock again. It's under your nails. {thinking}What was it, grey or brown? How did it break?",
            Later = new[]
            {
                (2, "{thinking}People bring me things to mend and say 'it just broke'. {laugh}Nothing just breaks! Somebody stood on it."),
                (2, "{happy}Go on, warm your hands. That's what half of them come for, and I don't mind."),
                (4, "{calm}You can tell a hammer by its handle. That dip there is my father's thumb. {happy}Mine fits right in it."),
                (4, "{laugh}Brannock wants his cleaver sharp. It IS sharp! He just likes to come and watch, and won't say so."),
                (6, "{thinking}That nail from the old door's been on my bench a month. I look at it over my tea. {happy}It looks back."),
                (6, "{calm}I set your hammer on the left side now. {shy}I've two hooks. I never had two hooks before."),
                (8, "{happy}Heard the bell this morning? That's our bell. {laugh}I say 'our' and people think I've gone grand."),
                (8, "{calm}My father never took an apprentice. He said you can't teach listening. {happy}He was wrong about that, too."),
                (10, "{happy}Partner! {laugh}Good. Hold this."),
            },
            Favours = new Favour[]
            {
                new(4, "Everything in his smithy is 10% cheaper.") { Cheaper = 0.1f },
                new(7, "Everything in his smithy is 20% cheaper, and he pays you 10% more for ore and bars.") { Cheaper = 0.2f, Pays = 0.1f },
                new(10, "Taught you to listen to the rock: a 10% chance of one more ore from a vein.") { Cheaper = 0.2f, Pays = 0.1f, Boost = Boost.OreYield, Amount = 0.1f },
            },
            About = new[]
            {
                (0, "Smith. Tools, bars, blades and hinges."),
                (2, "Says iron's honest and gold's vain."),
                (4, "Learned at his father's anvil, and still uses his hammer."),
                (6, "His father went under the hill once, and never lit the forge again."),
                (8, "Can't pass an old nail without wondering how it was made."),
                (10, "Cast a bell with you that's heard in the whole valley."),
            },
            Leaves = new[] { "copper_bar", "iron_bar", "coal", "quartz" },
            Scenes = new[]
            {
                new HeartScene("dorran3", 3, "Hold this", "Late, at the forge", "Night at Dorran's forge",
                    "{happy}You've got two hands, haven't you? {thinking}I'm short of one tonight. Come by when it's dark. You can see the colour better.",
                    new[]
                    {
                        "{cross}Shut the door, you're letting the dark in! {happy}Here. Tongs. Hold that end, don't let it drop, and don't look straight at it.",
                        "{calm}Hear that? Dull. Dull. Dull. {surprised}There! Did you hear? It rang! {happy}That's when it stops being a lump and starts being a hinge.",
                        "{thinking}It's for Aldous's gate. That gate's squeaked for thirty years. He says he likes it, it tells him somebody's come. {happy}So I'm making him one that sings a little.",
                        "{happy}Your turn. Big end of the hammer. {laugh}The other big end.",
                    },
                    new[]
                    {
                        new Reply("(Swing hard.)", 6, "{laugh}Ha! You've killed it! That's all right. Iron forgives. Heat it up, and it's forgotten everything."),
                        new Reply("(Swing lightly, and listen.)", 10, "{surprised}...You listened. Nobody listens the first time. {happy}I didn't. I've still got the thumb to show for it."),
                        new Reply("Can I just hold the tongs?", 6, "{happy}There's no 'just' about tongs! Half the smiths in the world are nothing but hammers."),
                    },
                    new[]
                    {
                        "{happy}That'll do for a night. Take some of this home, you've earned it.",
                        "{laugh}And wash your face. You look like me.",
                    }, "iron_bar", 3) { Yes = "Lend a hand" },
                new HeartScene("dorran6", 6, "Old iron", "An old door, under the roots", "The door under the roots",
                    "{thinking}There's a door in the woods I've been meaning to look at. {shy}For about thirty years. {calm}Would you walk there with me?",
                    new[]
                    {
                        "{surprised}Look at that! {thinking}No, not the door. Anybody can make a door. The nails.",
                        "{calm}Three hundred years in the wet, and not a speck of rust. I've spent half my life trying to work out how they did it. My father spent the other half of his.",
                        "{sad}He went in here to find out. I was eleven. He came out again, it isn't that sort of story. He came out, put his hammer down, never said what he'd seen, and never lit the forge again.",
                        "{shy}And I've walked us all this way, and now I can't put my hand on it.",
                    },
                    new[]
                    {
                        new Reply("Then we'll stand here till you can.", 10, "{calm}...That's all right, then. {happy}It's not a bad door, as doors go."),
                        new Reply("I'll go first.", 8, "{surprised}You would, too. You'd walk straight in, with a lantern and a sandwich. {calm}Not today. But I'll remember you said it."),
                        new Reply("Some doors can stay shut.", 8, "{thinking}He'd have said that. {calm}Maybe that's what he was saying, all those years."),
                    },
                    new[]
                    {
                        "{happy}One nail. I'll take one nail, and we'll find out how it's made at my own anvil, with the lamp lit. {calm}That's the right way to go into the dark.",
                        "{happy}And you take these. I was saving them for something that mattered.",
                    }, "gold_bar", 2) { Yes = "Look at the door" },
                new HeartScene("dorran9", 9, "It rings clear", "The castle over the falls", "The castle over the falls",
                    "{happy}It's done. The big thing. The thing I wouldn't tell you about! {surprised}I've borrowed a mule. Come on, it's a long way up!",
                    new[]
                    {
                        "{happy}We made it! You, and me, and the mule. {wink}Don't tell the mule, but I'd have given up at the second bridge.",
                        "{calm}My father cast the bell for that tower. It cracked in the long winter, and he took it as his fault. {thinking}That's what he saw behind that door. The old smiths' bells. Every one of them still whole.",
                        "{calm}So I melted his down. His bell, with your ore in it, and that nail. {happy}You pumped the bellows till you couldn't stand, remember? And I never said what it was for.",
                        "{shy}It's hanging up there now. Nobody's rung it yet. I thought whoever helped pour it ought to do that.",
                    },
                    new[]
                    {
                        new Reply("Together. Both on the rope.", 10, "{happy}Both on the rope. On three! {surprised}...Oh, listen to that. {happy}Listen to it go!"),
                        new Reply("Your father should hear it.", 10, "{sad}He's under the hill just there, across the water. {happy}He'll hear it. That's why I cast it so loud!"),
                        new Reply("What if it cracks?", 6, "{laugh}Then we do it again! That's the whole trade! {happy}Pull!"),
                    },
                    new[]
                    {
                        "{happy}It rings clear.",
                        "{calm}There's a small one that goes with it, out of the same pour. That's yours. Ring it, and I'll come, wherever I am. {laugh}I'll be out of breath, but I'll come!",
                    }, "hand_bell") { Yes = "Climb up with him" },
            },
        },

        // ───────────────────────── Aldous: a keeper of the valley's memory ─────────────────────────
        new Nature("aldous", Season.Winter, 19)
        {
            Stages = new[] { "A name in the book", "Neighbour", "Reader", "Trusted eyes", "Keeper of secrets", "Heir to the pen" },
            Way = "Old things. He wants to know what's left in the castles and crypts.",
            Loves = new[] { "hot_cocoa", "bookshelf", "candelabra", "spell_lectern", "moon_jar", "sapphire" },
            Likes = new[] { "#gem", "#sweet", "#flower", "rune_stone", "cuckoo_clock", "bone", "mushroom_soup", "porridge", "mint" },
            Dislikes = new[] { "#ore", "#meat", "beer", "guitar" },
            Hates = new[] { "campfire", "torch", "charred_meat", "snowball" },
            Thanks = new[]
            {
                "{surprised}Good heavens. Near the books? {cross}Take it away, please. Gently. Backwards.",
                "{thinking}{Item}. I shall enter it under 'curiosities'. {wink}It'll have company.",
                "{happy}How very thoughtful. I'll note the date.",
                "{happy}Ah, {item}! Now that brightens the page considerably.",
                "{surprised}{Item}! {happy}Do you know, the last time anybody gave me that, the fountain hadn't been built. Thank you, my friend.",
            },
            Again = "{happy}{Item} once more. I shall simply write 'ditto'.",
            OnBirthday = "{surprised}You looked it up! {happy}You went to the shelf and looked it up. {shy}Nobody's ever looked me up before.",
            Birthday = "{happy}By the register, I'm seventy-eight today. {wink}I wrote the register, so I might have been seventy-six.",
            News = "{happy}You've been down among the old stones. {thinking}Tell me everything. Slowly. What was on the walls?",
            Later = new[]
            {
                (2, "{thinking}There's a gap in the records of three days, forty years ago. {shy}I had a cold. Nobody's noticed."),
                (2, "{happy}You wipe your boots. I've a whole page of people who don't."),
                (4, "{calm}The first farmer on your land signed with a drawing of a hen. We think it's a hen. {laugh}It could be the farmer."),
                (4, "{happy}Marigold and Hanne came to have the rye matter settled in writing. {laugh}I've ruled that it's a grass."),
                (6, "{calm}Your writing's getting better. {wink}The goats look very fine this month."),
                (6, "{thinking}When you read aloud, you leave a little pause before the sad bits. {calm}I'd never known where they were."),
                (8, "{happy}I told Hanne, about my eyes. {laugh}Within the hour I had soup from four houses."),
                (8, "{calm}I've begun to remember colours better than I ever saw them. {happy}Your barn is a splendid red, I've decided."),
                (10, "{happy}Ah, that's your step. {calm}Have you brought the pen? Good. I've thought of something."),
            },
            Favours = new Favour[]
            {
                new(4, "Finds you land 10% cheaper.") { Cheaper = 0.1f },
                new(7, "Finds you land 25% cheaper.") { Cheaper = 0.25f },
                new(10, "Taught you to notice: 5% more XP from everything.") { Cheaper = 0.25f, Boost = Boost.XpGain, Amount = 0.05f },
            },
            About = new[]
            {
                (0, "Keeps the land records, and every birth, wedding and lost goat."),
                (2, "Has been writing in the village book for fifty years."),
                (4, "Wrote the first line about you the day you came."),
                (6, "Is losing his sight. You read to him, and see to the goats."),
                (8, "Told Hanne in the end, and had soup from four houses."),
                (10, "Has given you the pen."),
            },
            Leaves = new[] { "hot_cocoa", "crystal", "mint", "quartz" },
            Scenes = new[]
            {
                new HeartScene("aldous3", 3, "The long shelf", "In the hall of books", "The hall of books",
                    "{happy}Have you ever seen the books? No, not the land book. The books. {calm}Come round this evening. Mind the third step.",
                    new[]
                    {
                        "{happy}Mind the third step. It's a dictionary.",
                        "{calm}Fifty years of {village}. Births there, weddings there, and that whole lower shelf is goats. {wink}People will tell you nothing happens in a small place. They haven't had to index it.",
                        "{thinking}Now, this page is yours. The day you came. I wrote: 'New farmer. Small bag. Big boots.' I like to put down what I noticed first.",
                        "{happy}The line underneath is empty. You may tell me what to write. I don't offer that to everyone. Tobiah's would have run to a second volume.",
                    },
                    new[]
                    {
                        new Reply("'Stayed.'", 9, "{surprised}One word. {happy}Oh, that's very good. That's the best line in the book, and I wrote most of the others."),
                        new Reply("'Still learning.'", 8, "{happy}So is the man who's writing it down."),
                        new Reply("'Owes Tobiah four turnips.'", 8, "{laugh}It's in! It's in, in ink! He'll want it witnessed!"),
                    },
                    new[]
                    {
                        "{happy}There. Blow on it for me, would you? Gently. {calm}You're in the record now. That's about as permanent as anybody gets.",
                        "{happy}And you'll need somewhere to start a shelf of your own.",
                    }, "bookshelf") { Yes = "See the books" },
                new HeartScene("aldous6", 6, "Small print", "In the fields, before a storm", "Before the storm",
                    "{thinking}I should like to go and look at the wind in the fields. {calm}Properly look. Would you come? I'd be glad of an arm.",
                    new[]
                    {
                        "{calm}Thank you for walking out with me. I wanted to see the field with the wind in it. I wanted to be sure I'd have it right.",
                        "{shy}You'll have noticed the magnifying glass. And the second one. {thinking}Last week I entered a wedding under goats.",
                        "{sad}It's my eyes. The doctor in the city was very polite about it. A year or two for the small print, he thinks. {happy}I can still see you. You're a cheerful sort of smudge.",
                        "{calm}I haven't told the village. They'd be kind. I don't think I could stand it, if they were all kind at once.",
                    },
                    new[]
                    {
                        new Reply("I could read to you. And write.", 10, "{shy}Could you? {happy}My handwriting's not much to live up to. But you must put in the goats. People skip the goats."),
                        new Reply("What does the field look like now?", 10, "{thinking}Gold, with a black edge coming. Moving, like an animal. {surprised}I hadn't thought... {happy}that's rather better than the small print."),
                        new Reply("They'd want to know, Aldous.", 8, "{calm}Yes. They would. {thinking}I'll tell Hanne. Then I shan't have to tell the others."),
                    },
                    new[]
                    {
                        "{happy}Here's the rain. I can't see it, but I can hear it's on time.",
                        "{calm}Give me your arm, would you? There's a ditch along here somewhere, and we've never got on. And have these. They were my paperweights. I shall just have to hold things down.",
                    }, "crystal", 2) { Yes = "Lend an arm" },
                new HeartScene("aldous9", 9, "The first line", "The top of the pass, at sunrise", "Above the clouds",
                    "{calm}I want to go up to the pass once more. {happy}I've packed the book. Yes, the book. {wink}You'll be carrying it, naturally.",
                    new[]
                    {
                        "{happy}We're up? We're up. I can tell by the quiet. {calm}Tell me what there is.",
                        "{thinking}This is where they came over. Nine people and two goats. It's the first line of the first book: 'Came over the pass. Valley green. Will stay.' No name. We never knew who wrote it.",
                        "{calm}I've kept the book for fifty-one years, and I've been wondering who'd write in it after me. It has to be someone who notices. And it has to be someone who stays.",
                        "{shy}I've brought the pen. I'd like it to be you. {happy}You needn't say so at once. It's only that the light's good, I'm told.",
                    },
                    new[]
                    {
                        new Reply("'Valley green. Will stay.'", 10, "{sad}...Yes. {happy}Yes. Write it just like that. Under mine."),
                        new Reply("Only if you tell me what to write.", 9, "{laugh}Oh, I'll tell you. I'll go on telling you until you hide the pen."),
                        new Reply("I'll keep the goats in.", 9, "{laugh}Then it's in safe hands!"),
                    },
                    new[]
                    {
                        "{calm}This is the very first page. I had it framed, years ago, so the moths wouldn't read it. It should hang where the next one lives.",
                        "{happy}Shall we go down? You'll have to do the looking. I'll do the talking, as usual.",
                    }, "first_page") { Yes = "Climb to the pass" },
            },
        },

        // ───────────────────────── Ysolde: a teacher at arms ─────────────────────────
        new Nature("ysolde", Season.Summer, 8)
        {
            Stages = new[] { "Civilian", "Curious one", "Student", "Sparring partner", "Comrade", "Sworn companion" },
            Way = "Courage. Beat monsters, and best of all a boss, and come and tell her.",
            Loves = new[] { "cheese", "tomato_soup", "pizza", "ruby", "heal_draught" },
            Likes = new[] { "tomato", "#potion", "#gem", "#cooked", "#bar", "shadow_essence", "bone" },
            Dislikes = new[] { "#flower", "#sweet", "#home", "silk" },
            Hates = new[] { "cigarette", "charred_meat", "spider_eye" },
            Thanks = new[]
            {
                "{cross}I've had friendlier things thrown at me by skeletons.",
                "{thinking}{Item}. {calm}You're testing me. It's a test. {wink}I'm keeping my guard up.",
                "{happy}Useful. Thank you. I like a present that can be carried in one hand.",
                "{happy}{Item}! You've been paying attention. That's nine tenths of it.",
                "{surprised}{Item}? {happy}Oh, you're good. {shy}That got right under my guard.",
            },
            Again = "{wink}The same move twice? {Item}? {happy}It still landed.",
            OnBirthday = "{surprised}A present? Today? {shy}I never told anyone the... {happy}Aldous. It's in the book, isn't it? Thank you.",
            Birthday = "{wink}I'm a year older today, and nobody's managed to stop me yet.",
            News = "{happy}You've been in a fight. It's in your shoulders. {surprised}Sit. Tell me everything. {wink}Start with the shoulder.",
            Later = new[]
            {
                (2, "{thinking}You looked at the door, then the window, then me. {happy}Good. Keep doing that."),
                (2, "{laugh}My tomatoes have more scars than I do. It's the hail. It's always the hail."),
                (4, "{calm}Being brave isn't the trick. Anybody can be brave. The trick is still being there at supper."),
                (4, "{wink}Brannock moves well, for a man who says he only cuts sausages."),
                (6, "{calm}I sleep better, these days. {happy}It might be the tomatoes. It might be the lamp in your window."),
                (6, "{thinking}Wyn used to whistle on the stairs, so I'd know who it was. {calm}You kick the bottom step. I'd know it anywhere."),
                (8, "{happy}Sticks. Tomorrow. {wink}I've a new one, and I think I can finally get you on the left."),
                (8, "{calm}When you go down, I put the kettle on. When it boils dry, I fill it again. {shy}Don't be too long."),
                (10, "{happy}There you are. {calm}Back to back, whatever comes. {laugh}Even hail."),
            },
            Favours = new Favour[]
            {
                new(4, "Taught you to watch the shoulder: a 3% chance to dodge a blow completely.") { Boost = Boost.Dodge, Amount = 0.03f },
                new(7, "Taught you to wait for the opening: 8% more damage to bosses.") { Boost = Boost.BossDamage, Amount = 0.08f },
                new(10, "Has your back: a 5% chance that a sword blow does double damage.") { Boost = Boost.CritChance, Amount = 0.05f },
            },
            About = new[]
            {
                (0, "Used to clear crypts for a living. Now she grows tomatoes."),
                (2, "Says she lost three swords in a castle east of here."),
                (4, "Learned to fight with sticks, from somebody called Wyn."),
                (6, "Lost two swords. The third she left, for Wyn."),
                (8, "Keeps the kettle on until you're back."),
                (10, "Has been back to the great hall. You took the left."),
            },
            Leaves = new[] { "tomato", "tomato_soup", "cheese", "heal_draught" },
            Scenes = new[]
            {
                new HeartScene("ysolde3", 3, "Lesson one", "An afternoon by the old mill", "Harvest at the old mill",
                    "{thinking}You swing like somebody chopping wood. {wink}Meet me by the mill this afternoon. Leave the sword at home.",
                    new[]
                    {
                        "{happy}No swords. Here's a stick. That one's a stick too. If you can hit me with yours, I'll cook supper. {wink}You don't want that, so think it over.",
                        "{calm}Stop looking at the stick. The stick's got no plans. Look at my shoulder. The shoulder always knows first.",
                        "{surprised}There! You moved before I did. {happy}You didn't decide to, did you? That's all it is. The rest is just shopping.",
                        "{thinking}Somebody taught me that in a field like this one. Wyn. We cleared crypts together for nine years. Always made me practise with sticks. {calm}Always brought the good cheese.",
                    },
                    new[]
                    {
                        new Reply("What happened to Wyn?", 6, "{sad}...{calm}Ask me another day. When there's a fire, and you've got time."),
                        new Reply("Again. I nearly had you.", 9, "{laugh}You did not! {happy}Again, then. Shoulder. Shoulder!"),
                        new Reply("Is there cheese now?", 8, "{surprised}Is there... {laugh}In the bag! You're going to do well at this."),
                    },
                    new[]
                    {
                        "{calm}That's enough. You'll be stiff tomorrow.",
                        "{happy}Carry these when you go down there. I always had one left on the day I needed two.",
                    }, "heal_draught", 2) { Yes = "Go for a training", Lesson = true },
                new HeartScene("ysolde6", 6, "Three swords", "A clear night, by a fire", "The merchant's fire",
                    "{calm}Night lesson. There's a fire pit up the road, and it's going to be a clear night. {shy}And I think I'd like to tell somebody something.",
                    new[]
                    {
                        "{calm}I always tell people I lost three swords in a castle east of here. It's a good line. They laugh.",
                        "{sad}I lost two. The third one I left. It's standing in the floor of the great hall with a stone at its foot, because you can't dig in a castle.",
                        "{calm}Wyn saw it before I did. The blow. Looked at its shoulder, the way you do now, and stepped in front. {thinking}I've gone over it a thousand times. There wasn't any thinking in it at all.",
                        "{shy}So now I grow tomatoes. And I tell young idiots to come and see me before they go down. {calm}You're the first one who came back up and told me about it.",
                    },
                    new[]
                    {
                        new Reply("(Say nothing. Pass the cheese.)", 10, "{surprised}...That's good cheese. {happy}Where did you get good cheese?"),
                        new Reply("Wyn would like the tomatoes.", 9, "{laugh}Wyn hated vegetables! {happy}Would have eaten every one, though. And complained."),
                        new Reply("I'll be careful down there.", 8, "{calm}No, you won't. Nobody is. {happy}But you'll look at the shoulder. That'll do."),
                    },
                    new[]
                    {
                        "{calm}The fire's going down. You sleep first, I'll watch. Old habit. {happy}It's nice to have somebody to watch for.",
                        "{shy}Take these. I kept them for luck, and I've had mine.",
                    }, "luck_brew", 2) { Yes = "Go on a lesson", Lesson = true },
                new HeartScene("ysolde9", 9, "The great hall", "The castle over the falls", "The castle over the falls",
                    "{calm}Last lesson. I'm going back. To the castle. Only to look. {shy}...Would you take the left side?",
                    new[]
                    {
                        "{calm}That's the one. I haven't stood here in twelve years. {thinking}It was bigger.",
                        "{shy}I was going to go in alone. {wink}Then I thought, that's exactly what Wyn would have thrown a boot at me for.",
                        "{calm}Here's how it goes. You take the left. Don't touch anything shiny. If I stop, you stop. {shy}And if I can't go on, you tell me a joke. A bad one.",
                        "{calm}And when we get to the stone, I'd like to introduce you. I've been telling it all to a field of tomatoes for so long.",
                    },
                    new[]
                    {
                        new Reply("What do skeletons play? Trombones.", 10, "{surprised}That's... {laugh}That's TERRIBLE! {happy}Oh, that's perfect. Wyn would have cried. Come on."),
                        new Reply("Left side. I've got you.", 10, "{happy}I know you have. That's why I asked."),
                        new Reply("We should have brought tomatoes.", 10, "{surprised}...I did. {laugh}I did! They're in the bag! I've been carrying tomatoes up a mountain all day!"),
                    },
                    new[]
                    {
                        "{calm}...Thank you. It was good to see it. {happy}It's only a room.",
                        "{calm}I brought one thing out. It's notched to bits, and I'm retired. Hang it up. {wink}And when somebody young and stupid comes to your door, give them a stick.",
                    }, "wyns_sword") { Yes = "Go on a lesson", Lesson = true },
            },
        },
        Ilse(),
        Vesna(),
    };
}
