namespace Highmeadow.Core;

/// <summary>Talking to Marigold: seeds with names, a fearsome grandmother, and a map she has walked about an inch of.</summary>
public static partial class Talks
{
    static readonly Topic[] Marigold =
    {
        Q(0, "sow", Subject.Farm, "What still has time to ripen?", (s, _, _) =>
        {
            var there = Hearsay.StillTime(s);
            int left = GameClock.DaysPerSeason - s.Clock.Day;
            if (there.Count == 0) return L($"{{sad}}Nothing, not any more. {(left == 0 ? "It's the last day!" : $"There's only {Hearsay.Many(left, "day", "days")} left.")} {{happy}}But you could turn the soil and tell it who's coming. I always do. It likes to be prepared.");
            var quick = there.OrderBy(c => c.DaysToMature).First();
            return L($"{{thinking}}{Hearsay.Many(left, "day", "days")}, so... {{happy}}{Hearsay.List(there.Take(4).Select(c => c.Name.ToLowerInvariant()))}! All of those would make it, if you start today and never forget the water.",
                $"{{wink}}And if you can't bear waiting, {quick.Name.ToLowerInvariant()} is the quickest. {Hearsay.Cap(Hearsay.Many(quick.DaysToMature, "day", "days"))}, and it's all grown up.");
        }),
        Q(0, "garden", Subject.Food, "What have you picked this morning?", (s, v, _) =>
        {
            var ids = VillagerDb.Garden(s.Clock.Season).Where(ItemDb.Exists).Select(ItemDb.Get).Where(d => s.LeftAt(v, d) > 0).Select(d => d.Name.ToLowerInvariant()).ToList();
            if (ids.Count == 0) return L("{surprised}It's all gone! Every last one! {happy}They've all found homes. Come back in the morning, I'll have more.");
            return L($"{{happy}}{Hearsay.Cap(Hearsay.List(ids.Take(4)))}{(ids.Count > 4 ? ", and there's more in the baskets" : "")}. All of them picked with a 'good morning'.",
                "{shy}You have to say good morning. Otherwise it's just stealing, isn't it?");
        }),
        Q(0, "wild", Subject.Place, "What can I find out in the woods just now?", (s, _, _) =>
        {
            var season = s.Clock.Season;
            string easy = ItemDb.Get(DayCycle.ForageFor(season)).Name.ToLowerInvariant(), rare = ItemDb.Get(DayCycle.WoodForageFor(season)).Name.ToLowerInvariant();
            string? wood = Hearsay.LandAt(s, Biome.OakWood, Biome.PineForest, Biome.BirchGrove, Biome.MapleWood);
            return L($"{{happy}}{Hearsay.Cap(easy)}, all along the road, you've only to look down. {{thinking}}And if you go in under the trees, {rare}. That's shy, it hides.",
                wood == null ? "{calm}Leave a little behind, so there's some next year." : $"{{calm}}The nearest proper wood's {wood}. Leave a little behind, so there's some next year.");
        }),
        Q(2, "fancies", Subject.People, "What would make somebody here happy?", (s, v, rng) =>
        {
            if (Hearsay.Fancy(s, v, rng) is not { } f) return L("{laugh}You know all of them better than I do by now! {happy}I should be asking you.");
            string they = f.Who.Name;
            return L($"{{thinking}}Ooh, let me think. {{happy}}{they}! Give {they} {Hearsay.A(f.What)}. {{wink}}I once saw {they} get one, and it was like watching a window open.",
                "{calm}It's the same as with plants. You only have to look at what they lean towards.");
        }),
        T(0, "names", Subject.Farm, "Do all your plants have names?",
            "{happy}Of course! {shy}Well, the lettuces share one. There are forty of them, and when I call it they all turn round at once."),
        T(0, "water", Subject.Farm, "How often should I water things?",
            "{happy}Every day it doesn't rain. If they go a day without, they don't die of it. They just sit down and sulk, and don't grow.",
            "{thinking}You would too, if somebody forgot your breakfast."),
        T(0, "sprinkler", Subject.Farm, "Is there a way not to water at all?",
            "{surprised}Oh, there is! You put a pump beside the water, and lay pipe from it to your beds, and set a sprinkler on the end. It waters everything round it, every morning, while you're asleep!",
            "{calm}I've got three. {shy}I still go round with the can afterwards. I'd miss the conversation."),
        T(0, "grandmother", Subject.Story, "Who taught you all this?",
            "{calm}Grandmother. She could have made a broom grow. {happy}Once, in a drought, she went out into the yard, put her hands on her hips, and looked at the sky.",
            "{surprised}And it rained! {shy}I think it was embarrassed."),
        T(0, "hat", Subject.Story, "Is that really her hat on the scarecrow?",
            "{happy}It is! I hung it up there to dry, just the once. And no crow came for a week.",
            "{calm}So I left it. She always hated sitting about. I think she'd be pleased to be still working."),
        T(0, "geraniums", Subject.Talk, "Do you talk to your flowers?",
            "{happy}All day long! I told them about you. I said you've got mud up to your knees, and that you wave at people. {thinking}The tulips want to know if you snore.").Asks(
            R(2, "Tell them I don't.", "{thinking}I'll tell them. {laugh}They won't believe it. They can hear you from here, they say."),
            R(3, "Tell them I do, like a bear.", "{laugh}Oh, they'll be thrilled! They've never met a bear!"),
            R(2, "How do they know I sleep?", "{surprised}...That's a very good question. {laugh}They shut up at night themselves, I suppose they think everybody does.")),
        T(0, "weeds", Subject.Farm, "What do you do about weeds?",
            "{calm}First I ask them politely. {cross}Then I ask them with a hoe."),
        T(0, "joke", Subject.Joke, "Do you know any gardening jokes?",
            "{happy}Why did the tomato go red? {thinking}Wait for it. {laugh}Because it saw the salad dressing!",
            "{shy}Grandmother couldn't stand that one. She said no tomato of hers would have looked.").Asks(
            R(3, "Lettuce hear another!", "{surprised}Lettuce... {laugh}LETTUCE! Oh, I have to sit down. I have to tell the lettuces!"),
            R(1, "That's terrible.", "{happy}It IS, isn't it? {laugh}I've got forty of them!"),
            R(2, "What did the potato think?", "{thinking}It kept its eyes shut. {laugh}All of them!")),
        T(0, "sunflowers", Subject.Farm, "Why do sunflowers turn round?",
            "{happy}They're following the sun! All day long, like somebody watching a parade. {calm}And when they're old they stop, and only look east.",
            "{thinking}I don't think they're tired. I think they've just worked out where it comes from."),
        T(0, "bees", Subject.Farm, "Are you not afraid of the bees?",
            "{surprised}Of the bees? No! They're the only ones who work harder than I do. {happy}Get yourself a bee house. They fill it with honey all by themselves, except in winter. In winter they hold hands and hum."),
        T(0, "rye", Subject.Food, "Rye. Is it a seed or a bread?",
            "{surprised}You've been talking to Hanne! {cross}It's a SEED. You put it in the ground and it comes up. Try that with a loaf!",
            "{thinking}What do you say it is?").Asks(
            R(3, "A seed.", "{laugh}Ha! {happy}I knew it! I'm going to write that on a plate and eat my lunch off it, right in front of her!"),
            R(-1, "A bread.", "{surprised}Oh. {shy}Oh dear. {laugh}And I thought we were friends! {wink}I'll forgive you. By Thursday."),
            R(2, "It's a grass.", "{thinking}That's what Aldous says. {cross}That's not an answer, that's somebody hiding behind a book!")),
        N(0, "rye_both", Subject.Joke, "Has Hanne said anything about the rye?", (s, _, _) => (SaidTo(s, "marigold", "rye"), SaidTo(s, "hanne", "rye")) switch
        {
            (0, 0) => L("{cross}She has! You told her it's a BREAD! And you told me it's a SEED! {laugh}You two-faced turnip! {happy}We sat there and laughed until the kettle boiled dry."),
            (1, 1) or (1, 0) => L("{sad}She has. She's told everybody. She's put a loaf in the window with a little flag on it. {laugh}The flag's got your name on."),
            (0, _) => L("{happy}She's gone very quiet about it. {wink}That's how you know you've won, with Hanne. She bakes louder."),
            _ => L("{laugh}She says you're sitting on the fence. {happy}I said, leave them there, it's a nice fence."),
        }).Once((s, v) => SaidTo(v, "rye") >= 0 && SaidTo(s, "hanne", "rye") >= 0),
        T(0, "rain", Subject.Sky, "You look happy about this rain.",
            "{laugh}I am! Listen to it! Everybody's drinking at once! {happy}If you stand very still in the beds you can hear them say 'ahh'.").Only(s => s.Weather == Weather.Rain),
        T(0, "spring", Subject.Farm, "Is spring your favourite?",
            "{happy}Everything's so surprised in spring! Every single year, as if it had never happened before! {shy}Me too.").Only(s => s.Clock.Season == Season.Spring),
        T(0, "fall", Subject.Farm, "Are you sad when it's all over in fall?",
            "{calm}No. It isn't over. It's all gone downstairs, that's all. {happy}Put your ear to the ground some time. {thinking}Only do it when it's dry. {laugh}I've had a muddy ear since Monday.").Only(s => s.Clock.Season == Season.Fall),
        T(0, "winter", Subject.Farm, "What do you do when nothing grows?",
            "{happy}I read them the seed catalogue. The bulbs like to know who's coming.",
            "{thinking}And I knit. {shy}I've knitted a jumper for a pear tree. It's a very cold corner.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "evening", Subject.Talk, "It's nearly dark. Are you walking home alone?",
            "{shy}It's only over there. I've got a lamp. {thinking}And another lamp. {happy}And I sing, so that whatever it is can hear me coming and be somewhere else.").Only(s => s.Clock.Minutes is >= 16 * 60 and < 21 * 60),

        // ───────────────────────── A regular ─────────────────────────
        T(2, "favourite", Subject.Heart, "What's your favourite flower?",
            "{surprised}You can't ask me that in front of them! {shy}Come here. Closer. {calm}Edelweiss. It grows where nothing else would dare to, and then it wears a little woolly coat.",
            "{happy}What's yours? You have to say. I said mine.").Asks(
            R(3, "Sunflowers.", "{happy}You would! They're so cheerful, and so tall, and they've got no idea. {shy}That's a compliment."),
            R(4, "Edelweiss, too.", "{surprised}Really? Or are you just saying it? {happy}You're not. You went and looked at it before you said it. I saw you."),
            R(3, "The one nobody's found yet.", "{surprised}Oh! {calm}Oh, that's a lovely answer. {thinking}...I'm going to be thinking about that all day.")),
        N(2, "remembered", Subject.Heart, "What are you hiding behind your back?", (_, v, _) => SaidTo(v, "favourite") switch
        {
            0 => L("{shy}You said sunflowers. So I grew you one. {happy}She's called Henrietta, she's a bit bossy, and she's yours."),
            1 => L("{shy}You said edelweiss. I found one, up behind the mill, all by itself. {calm}I asked it, and it said it didn't mind."),
            _ => L("{shy}You said the one nobody's found yet. I looked! I really did look. {sad}I didn't find it. {happy}But I found this one while I was looking, and nobody'd found THAT."),
        }).Then("favourite", days: 2).Hands("sunflower"),
        T(2, "leftover", Subject.Food, "What happens to what you don't sell?",
            "{happy}Soup on Tuesday. Soup on Wednesday. On Thursday I take soup to Aldous, and he pretends it's a surprise."),
        T(2, "scarecrow_talk", Subject.Secret, "Were you just talking to that scarecrow?",
            "{surprised}No! {shy}Yes. {calm}I practise on it. What I'm going to say to customers. It's got a very patient hat.",
            "{thinking}It never says anything back, though, so I never know how it ends. {happy}You're much better at it."),
        T(2, "moths", Subject.Talk, "What are you afraid of?",
            "{thinking}Moths. No, not moths. {shy}What moths like.",
            "{calm}Late frost. Slugs. People who say 'it's only a plant'. {happy}There! That's all of them. I feel better, how do you feel?"),
        T(2, "catalogue", Subject.Story, "Do you ever write letters?",
            "{happy}To the seed catalogue! I told them their description of a leek was cruel. {surprised}And they changed it!",
            "{calm}It used to say 'dull but reliable'. Now it says 'steadfast'. {shy}I've cut it out and kept it."),
        T(2, "slugs", Subject.Joke, "How do you get rid of slugs?",
            "{thinking}I carry them down to the brook in a bucket. They're back by morning. {surprised}Every morning! {laugh}I think they like the bucket. I think it's their coach."),
        T(2, "carrots", Subject.Joke, "Is it true carrots help you see in the dark?",
            "{thinking}I've eaten a carrot every day for twenty years, and I still walked into the pump last night. {laugh}Twice! {happy}But I saw it very clearly the second time."),

        // ───────────────────────── A fellow gardener ─────────────────────────
        T(4, "child", Subject.Story, "What were you like as a child?",
            "{laugh}Muddy! Grandmother used to stand me in the bean row while she worked, so that she'd know where I was.",
            "{happy}Everybody says I came up very well."),
        T(4, "map", Subject.Place, "What's that map you keep looking at?",
            "{calm}The valley, and what's over the pass. Grandmother drew the garden on it herself, that green bit. It's as big as a kingdom. {laugh}She got the scale a little wrong.",
            "{shy}Where would you go, if you could go anywhere?").Asks(
            R(3, "To the sea.", "{surprised}All that water! {thinking}You couldn't grow a thing in it. {happy}You'd have to just look. I think I'd like to try just looking."),
            R(4, "I like it right here.", "{happy}Do you? {calm}I do too. {shy}I'd only like to have been somewhere else first, so that I could come home to it."),
            R(4, "Wherever you'd want to go.", "{shy}Oh. {surprised}Well, I. {laugh}I'll have to choose carefully, then!")),
        T(4, "crooked", Subject.Farm, "Why do you keep the crooked ones?",
            "{happy}Because nobody else does! Look at him. Two legs and a nose! {calm}The straight ones will always be all right. Somebody always takes the straight ones."),
        T(4, "quiet_day", Subject.Talk, "What's a perfect day for you?",
            "{thinking}Dew. Then toast. Then somebody comes in and says 'I don't know what I want', and I get to find out. {happy}And then rain at about four, when everything's in.",
            "{shy}And then the bell over the door goes once more. {calm}I don't mind who it is. {wink}I mind a little."),
        T(4, "rain_hat", Subject.Joke, "Why is that lettuce wearing a hat?",
            "{cross}Because it rained on him all yesterday and nobody else had thought of it!"),

        // ───────────────────────── A garden friend ─────────────────────────
        T(6, "parents", Subject.Story, "Where are your parents, Marigold?",
            "{calm}Over the pass. They went when I was four, to sell bulbs, and they liked it there. They write. They always say 'soon'.",
            "{thinking}Grandmother never said 'soon'. She said 'Supper's at six', and it was. {shy}Do you think I ought to go and find them?").Asks(
            R(6, "Only if you want to.", "{calm}Nobody's ever put it like that. {thinking}I'd want them to see the garden. That's all. {happy}So perhaps they ought to come and find me."),
            R(5, "I'd help you look.", "{surprised}You'd do that? {happy}Then it isn't nearly so far."),
            R(5, "Supper's at six is worth more.", "{shy}...Yes. {happy}Yes, it is. {laugh}It was usually turnips, but it was at six!")),
        N(6, "parents_wrote", Subject.Heart, "Have you written to your parents?", (_, v, _) => SaidTo(v, "parents") switch
        {
            0 => L("{happy}I have! I didn't say 'when are you coming'. I said 'the peas are ready on the ninth, and there are two chairs'. {calm}And then I put the kettle on and didn't mind so much."),
            1 => L("{shy}I wrote that I might come to see them, and that I'd be bringing somebody with good boots. {happy}They've written back already! They want to know what you eat!"),
            _ => L("{calm}I did. I told them all about Grandmother's suppers. I don't think they knew. {happy}Father wrote back that he'd eaten those same turnips for eighteen years. {laugh}We've got something in common!"),
        }).Then("parents", days: 3),
        T(6, "dark", Subject.Secret, "Are you still afraid of the dark?",
            "{thinking}A bit less. {calm}Since the marsh I've been trying to think of it as soil. It's black, and it's quiet, and it's where everything starts.",
            "{shy}It works very well until something rustles."),
        T(6, "anything", Subject.Farm, "If you could grow anything at all, what would it be?",
            "{happy}A tree with a different fruit on every branch, so that nobody would ever have to say 'I don't like those'.",
            "{thinking}Or a hedge that goes all the way round the valley, with a gate in it. {calm}The gate would be the important part."),
        T(6, "lamp", Subject.Heart, "I saw your lamp on, late last night.",
            "{shy}I was writing labels. {thinking}And then I'd written all the labels, so I wrote one for you. {laugh}It says 'full sun, plenty of water, do not transplant'."),

        // ───────────────────────── Somebody to tell things to ─────────────────────────
        T(8, "cant_sleep", Subject.Secret, "What do you think about when you can't sleep?",
            "{shy}What I'd say, if YOU asked me something. {thinking}I've got it nearly right. There's a bit in the middle that still needs work.",
            "{happy}And then I always fall asleep before you ask."),
        T(8, "grandmother_book", Subject.Story, "What did she write in her garden book?",
            "{calm}Rainfall. Frosts. 'Beans poor.' 'Beans poor again, spoke to them.' And then, right at the back, in pencil...",
            "{shy}'Marigold has planted a pebble. She has watered it for a week. Did not tell her. It looked well.' {sad}...{happy}I've still got the pebble."),
        T(8, "brave", Subject.Heart, "You've changed, you know.",
            "{surprised}Have I? {thinking}I went to the end of the lane without a lamp on Tuesday. {happy}I stood there and I thought, well, here I am, at the end of the lane!",
            "{calm}It's you, I think. You go off into the dark with a sword and come back wanting carrots. It makes it all look possible."),
        T(8, "present", Subject.Heart, "What have you got there?",
            "{happy}These are off the best row. I put a little sign in front of them. {shy}It's got your name on it. It's been there since the spring.").Hands("strawberry", 5),

        // ───────────────────────── A kindred spirit ─────────────────────────
        T(10, "map_now", Subject.Place, "You've drawn something new on the map.",
            "{happy}I have! There's a line on it now. It goes from the garden, up past your house, and all the way to the top of the pass. {calm}It's in red. It says 'been here'.",
            "{shy}I left the rest of the ink out. There's a lot of map left."),
        T(10, "root", Subject.Heart, "Are you happy, Marigold?",
            "{calm}You know when you turn a pot out, and all the roots have gone round and round and got nowhere? {thinking}I think I was a bit like that. {happy}And then you came along, and tipped me out, and planted me properly.",
            "{surprised}Oh! That sounded much nicer in my head! {laugh}It's a compliment!"),
    };
}
