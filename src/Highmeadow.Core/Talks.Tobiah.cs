namespace Highmeadow.Core;

/// <summary>Talking to Tobiah: forty years of farming, one marriage, one nephew, and a good deal of opinion.</summary>
public static partial class Talks
{
    static readonly Topic[] Tobiah =
    {
        // ───────────────────────── Anybody may ask ─────────────────────────
        Q(0, "knees", Subject.Sky, "What do your knees say about tomorrow?", (s, _, _) => Hearsay.Tomorrow(s) switch
        {
            Weather.Rain => L("{thinking}Hold on, let me ask them. {sad}Ooh. Ow. {calm}That's rain, tomorrow. The left one's certain, and the right one's seconding it.", "{happy}So leave the watering can on its hook, and find something to do indoors."),
            Weather.Snow => L("{thinking}Hm. They've gone quiet. {surprised}That's not rain, when they go quiet. {calm}That's snow. Get your wood in tonight."),
            _ => L("{surprised}Not a twinge! {happy}Dry tomorrow, then, and you'll be watering. My knees have never been wrong. My back lies, but not my knees."),
        }),
        Q(0, "best_price", Subject.Trade, "Who pays best for what's in my bag?", (s, _, _) =>
        {
            var better = Hearsay.BetterPrices(s);
            if (better.Count == 0) return L("{thinking}Let's have a look. {calm}Nothing in there that anybody'd pay more for than I would. {happy}So you may as well stay and sell it to me. I've got the chair warm.");
            var (d, who, price) = better[0];
            string more = better.FirstOrDefault(b => b.Who != who) is { What: not null } two ? $" And the {two.What.Name.ToLowerInvariant()} wants to go to {two.Who.Name}, that's {two.Price}." : "";
            return L($"{{thinking}}Let's have a look. {{surprised}}Don't you sell me that {d.Name.ToLowerInvariant()}! {{calm}}{who.Name} gives {price}g apiece for it.{more}", "{laugh}I'm a terrible businessman. Maren always said so.");
        }),
        Q(0, "plant_now", Subject.Farm, "What's worth planting just now?", (s, _, _) =>
        {
            int left = GameClock.DaysPerSeason - s.Clock.Day;
            if (Hearsay.BestCrop(s) is not { } best) return s.Clock.Season == Season.Winter && left > 8
                ? L("{thinking}In this? Frost kale, and nothing else under the open sky. A brazier keeps a little bed warm, if you can't sit still.")
                : L($"{{thinking}}{Hearsay.Cap(Hearsay.Many(left, "day", "days"))} left of {{season}}. Nothing'd make it. {{calm}}Mend your fences, sharpen your hoe, and wait for the first.");
            return L($"{{thinking}}{Hearsay.Many(left, "day", "days")} left in the season, so do your sums. {{happy}}I'd put in {best.Name.ToLowerInvariant()}. {best.DaysToMature} days to ripen, {best.SellPrice}g apiece{(best.Regrows ? $", and it bears again every {best.RegrowDays}" : "")}.",
                "{calm}Forty years of farming, and that's all it is, really. Counting backwards from the frost.");
        }),
        Q(2, "look_field", Subject.Farm, "How does my field look to you?", (s, _, _) =>
        {
            var (all, dry, ripe) = Hearsay.Field(s);
            if (all == 0) return L("{thinking}Your field? {laugh}It looks like a field that's waiting for somebody. {calm}Bruno's just there, by the fountain. Go on.");
            if (ripe > 0) return L($"{{surprised}}There's {Hearsay.Many(ripe, "plant", "plants")} standing there ripe! {{cross}}What are you doing talking to me? {{laugh}}Go and pick, before the crows get ideas.");
            if (dry > 0) return L($"{{thinking}}{Hearsay.Many(all, "plant", "plants")}, by my count, and {(dry == all ? "every one of them" : dry.ToString())} with dry feet. {{calm}}They don't die of a dry day. They just don't get any further.");
            return L($"{{happy}}{Hearsay.Many(all, "plant", "plants")}, all watered, straight rows. {{shy}}I had a look over the fence this morning. I always have a look over the fence.");
        }),
        T(0, "stand", Subject.Trade, "How does this stand of yours work?",
            "{happy}You hand me things, and I hand you coin. Crops, eggs, milk, fish, jam, boots if they're clean. From six till seven.",
            "After seven my chair's empty, but the crate's never locked. Drop it in and the city cart pays you overnight. {wink}Nobody's ever stolen from it. Nobody wants that many turnips."),
        T(0, "city", Subject.Trade, "What do city folk do with it all?",
            "{thinking}I asked a driver that once. He said they put one carrot on a big white plate, look at it, and pay for it. {surprised}ONE carrot. {laugh}I've not slept properly since."),
        T(0, "forty", Subject.Story, "You used to farm here yourself?",
            "{calm}Forty years, in the field next to yours. Same mud, same crows. I know that mud by its first name.",
            "Do you know what I miss most about it? {wink}Go on, guess.").Asks(
            R(2, "The harvest?", "{happy}Close. It's the hour after the harvest. When it's all in, and you can't lift your arms to eat your supper, and somebody laughs at you."),
            R(3, "The quiet in the mornings?", "{surprised}That's it! {calm}Five o'clock, and the whole valley holding its breath. {happy}So you've heard it too. Most people sleep through it."),
            R(1, "The turnips?", "{laugh}Nobody in history has ever missed a turnip!")),
        T(0, "hum", Subject.Talk, "What's that tune you're always humming?",
            "{surprised}Am I humming? I'm not humming. {thinking}...{shy}I was humming. {calm}It's a dance. The band played it the night I met my wife. It moved in with us, and it's never once paid rent."),
        T(0, "chair", Subject.Talk, "Is that chair comfortable?",
            "{happy}It was Maren's idea. 'If you're going to sit, Tobiah, sit properly.' {calm}Thirty years, and it's the only thing in {village} that's never asked me to get up."),
        T(0, "crows", Subject.Farm, "How do you keep the crows off a field?",
            "{thinking}Give them a scarecrow, and give him a decent hat. Crows judge a man by his hat.",
            "{happy}My father didn't hold with scarecrows. He used to go out at dawn and shout. {laugh}The crows brought their children to watch."),
        T(0, "joke", Subject.Joke, "Do you know any jokes?",
            "{happy}I do! What did the marrow say to the pumpkin? {thinking}...Hang on. {thinking}It said... {laugh}no, it's gone. Maren told it. It was very good, everybody cried.").Asks(
            R(2, "'You're looking very round today.'", "{surprised}That might be it! {laugh}No, that isn't it. But I'm keeping that one."),
            R(2, "'Your place or vine?'", "{thinking}Your place or... {surprised}VINE! {laugh}Oh, she'd have had you at our table every Sunday for that."),
            R(1, "(Laugh anyway.)", "{happy}See? You don't even need the end. {wink}That's the secret of my jokes.")),
        T(0, "checkers", Subject.People, "I hear you play checkers with Bruno.",
            "{happy}Every Sunday, by the fountain. {cross}He cheats. He moves a piece whenever I look at the water.",
            "{wink}So I've stopped looking at the water. I look at his sleeves. And when he feeds the sparrow, I move two."),
        T(0, "old_days", Subject.Story, "What was my farm like in the old days?",
            "{calm}White fence, red barn, and a dog called Admiral who couldn't swim. The old farmer had hands like shovels, and he sang to his cows.",
            "{laugh}Badly! They gave more milk to make him stop."),
        T(0, "day_off", Subject.Talk, "Don't you ever take a day off?",
            "{thinking}And do what? Sit down? {laugh}I sit down for a living!"),
        T(0, "hands", Subject.Farm, "Does it ever stop hurting? The digging?",
            "{calm}First your hands hurt. Then your back hurts, and you forget about your hands. {happy}Then one morning nothing hurts, and you look up, and you've got a farm.",
            "{wink}Eat something when you're tired, though. I've seen a grown man go to sleep in his own cabbages."),
        T(0, "rain", Subject.Sky, "Doesn't the rain bother you out here?",
            "{happy}I've a roof, a hat and a cup of tea. It's the rain that's got the problem. It has to be out in it.").Only(s => s.Weather == Weather.Rain),
        T(0, "snow", Subject.Sky, "You're sitting out here in the snow?",
            "{calm}Snow's all right. It's the only time the whole valley looks as if somebody's tidied up. {happy}And it's marvellous for the milk. You just stand it on the ground.").Only(s => s.Weather == Weather.Snow),
        T(0, "winter", Subject.Farm, "What did you do all winter, as a farmer?",
            "{thinking}You mend things, and you tell lies about things. {happy}By the thaw, my biggest pumpkin had usually grown another two feet.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "fair", Subject.Story, "What was the harvest fair like?",
            "{happy}Oh, you should have seen it! Long tables from the fountain to the well, lanterns in all the trees, and a pig-guessing.",
            "{surprised}You had to guess what the pig weighed. {laugh}One year the pig got out and nobody won. Well. The pig won.").Only(s => s.Clock.Season == Season.Fall),
        T(0, "dusk", Subject.Talk, "Aren't you going home? It's getting late.",
            "{calm}In a minute. I like to see the lamps come on. Hanne's first, always. Then Aldous's, and then yours. {happy}It's nice to count one more than I used to.").Only(s => s.Clock.Minutes is >= 17 * 60 and < 20 * 60),

        // ───────────────────────── A good neighbour ─────────────────────────
        T(2, "maren", Subject.Story, "What was your wife like?",
            "{happy}Loud! {calm}You could hear Maren laugh from the top field when she was down at the gate. She'd argue with anybody, and they'd go home feeling better for it.",
            "{thinking}I think she'd have liked you. How do you get on with loud people?").Asks(
            R(3, "The louder the better.", "{laugh}Then you'd have had a fine time! She once shouted a thunderstorm down."),
            R(3, "I'm rather quiet, myself.", "{calm}So was I. I'd hardly said a word since I was nine. {happy}She'd have had you talking by supper."),
            R(2, "Not before breakfast.", "{surprised}Nobody did, before breakfast! {laugh}Not even her!")),
        T(2, "met", Subject.Heart, "How did you two meet?",
            "{shy}She came up to me at a dance and told me my boots were on the wrong feet. {happy}They were. I'd put them on in the dark, I was that nervous.",
            "She said, 'Well, you can't dance like that.' So we sat. {calm}We sat for thirty-eight years.").Then("maren"),
        T(2, "advice", Subject.Farm, "What's the best advice you ever got?",
            "{calm}My father told me: never name the pig. {sad}I named the pig. {happy}She lived to nineteen, and slept in the kitchen.",
            "Have you got one? A bit of advice, for an old man?").Asks(
            R(2, "Sit down more.", "{laugh}I'm already doing all the sitting I can!"),
            R(4, "Go dancing again.", "{surprised}Dancing! On these? {thinking}...{happy}Well. The left one could dance. The right one could stand by and clap."),
            R(3, "Stop cheating at checkers.", "{laugh}You've been talking to Bruno! I only cheat because he cheats. Somebody's got to keep it fair.")),
        N(2, "danced", Subject.Talk, "What's that behind your chair?", (_, _, _) => L(
            "{shy}Nothing. {thinking}...It's my good boots. You said I should go dancing.",
            "{happy}I tried it in the kitchen, last night, with a broom. The left knee remembered all of it. {laugh}The broom's a bit stiff, but she follows well.")).Then("advice", 1, 2),
        T(2, "lost", Subject.Farm, "Did you ever lose a harvest?",
            "{thinking}Twice. Once to the hail, and once to goats.",
            "{calm}You forgive the hail, it didn't know any better. {cross}But those goats looked me in the eye."),
        T(2, "book", Subject.People, "Aldous says you take up a lot of his book.",
            "{surprised}Does he? {happy}Well, somebody's got to. Has he told you about the turnip that looked like the mayor? {laugh}We never even had a mayor! He came from the city to complain!"),
        T(2, "money", Subject.Trade, "Did you ever get rich, farming?",
            "{laugh}Rich! {calm}One year I had four hundred gold, all at once, in a tin. I sat up all night looking after it.",
            "{happy}So in the morning I bought Maren a hat and slept like a baby. {wink}Money's like manure. No good till it's spread about."),
        T(2, "thaw", Subject.Farm, "Is a farm ever finished?",
            "{thinking}I thought so once. I'd got every stone out of the bottom field, eleven years it took me. {calm}I stood there and felt grand.",
            "{laugh}Then it froze and thawed, and up came some more. They grow, you know. Don't let anybody tell you they don't."),

        // ───────────────────────── Porch company ─────────────────────────
        T(4, "lonely", Subject.Heart, "Do you get lonely, Tobiah?",
            "{thinking}Not at the stand. The stand's got people. It's the kitchen. {calm}It's a kitchen for two, and nobody's ever told it.").Asks(
            R(5, "Come and eat at mine sometime.", "{surprised}I might, you know. {happy}I'll bring the pickles. Nobody ever wants the pickles, but I'll bring them."),
            R(3, "Get yourself a cat.", "{laugh}I had a cat! It moved in with Hanne. {happy}I can't even be angry. I've seen her cheese."),
            R(5, "(Sit with him for a while.)", "{calm}... {happy}There. That's better than talking, that is. And I like talking.")),
        T(4, "wall", Subject.Farm, "What are you proudest of?",
            "{thinking}A wall. {calm}Up by the top field, no mortar in it, just stones that get on with one another. I built it the year I was married.",
            "{happy}It's still standing. When I've had a bad day I go up and lean on it. And when it's had a bad day, I expect it leans on me."),
        T(4, "trumpet", Subject.Story, "Did you never want to be anything else?",
            "{shy}A trumpeter. {happy}I'd the lips for it, everybody said so. {sad}I hadn't the trumpet.",
            "{calm}I used to play the watering can. If you hold it to your mouth just so, it moans like a cow. {laugh}That's how I got the cow to come home, so it wasn't wasted."),
        T(4, "young_folk", Subject.People, "Were you like me, when you started?",
            "{laugh}Worse! I planted a whole field of onions upside down. {calm}They came up all the same. Took them a week longer, and they looked surprised.",
            "{happy}That's what I like about growing things. They want to come right. You've only to not get in the way too much."),
        T(4, "ruins", Subject.Fight, "Did you ever go down into one of the castles?",
            "{surprised}Me? Once! For a bet, when I was twenty. I got as far as the first door, and something behind it said 'Good evening.'",
            "{thinking}Very polite. {laugh}I was home before my hat was!"),

        // ───────────────────────── An old friend ─────────────────────────
        T(6, "still_talk", Subject.Heart, "Do you still talk to her?",
            "{shy}Every morning, while the kettle's on. The price of eggs. Who's courting. What you've put in that bottom field.",
            "{calm}She doesn't say much. {happy}But then she never did, before breakfast."),
        T(6, "nephew", Subject.Heart, "What's your nephew like?",
            "{thinking}He's in paper. I don't know what that means. Last time I saw him he'd got a very clean collar.",
            "{shy}I've started a letter to him, four times now. What do you say to somebody you only ever meet at funerals?").Asks(
            R(5, "Ask him to come for the harvest.", "{thinking}For the harvest. And put a fork in his hand. {happy}You can't stay a stranger to a man once you've sworn at the same potatoes."),
            R(5, "Tell him about Maren.", "{surprised}He liked her. She used to put coins behind his ears. {calm}Yes. I'll write that down. I'll start with the ears."),
            R(3, "Send him a turnip.", "{laugh}With a ribbon on it! He'd have to write back, if only to ask me why!")),
        N(6, "nephew_wrote", Subject.Heart, "Any word from your nephew?", (_, v, _) => SaidTo(v, "nephew") switch
        {
            0 => L("{happy}He's coming! For a week, at the harvest. {shy}He asked me if he should bring gloves. {laugh}I've told him to bring his collar. We'll soon sort that out."),
            1 => L("{calm}Four pages. {surprised}FOUR! He remembers the ears. He remembers what she had on. He's got a little girl, did you know that? {shy}He's called her Maren."),
            2 => L("{laugh}He's sent it back! In a box! With a little paper hat on! {happy}He says it's got my nose. We've sent it to and fro three times now. It's the best talk we've ever had."),
            _ => L("{thinking}Not yet. {calm}I'll get that letter written one of these days."),
        }).Then("nephew", days: 3),
        T(6, "last_field", Subject.Farm, "Why did you stop farming?",
            "{calm}One spring I walked out with the seed bag, same as ever, and I stood there. {thinking}And I couldn't think who I'd be telling about it at supper.",
            "{happy}So I gave the plough to a lad in the next village and got a chair. {calm}I'm telling you about it now, though. That's something."),

        // ───────────────────────── Like family ─────────────────────────
        T(8, "sea", Subject.Place, "Is there anything you'd still like to do?",
            "{thinking}I'd like to see the sea. Fennick says it's like a field that can't make up its mind.",
            "{shy}I don't suppose you'd come, if I went?").Asks(
            R(6, "I'll carry the sandwiches.", "{laugh}Then I'll carry the pickles! {happy}We'd better wait until the beans are in. But we'll go. I've said it out loud now."),
            R(6, "Who'd mind the stand?", "{surprised}Brannock! {laugh}Imagine it. 'How much for this pumpkin?' 'No.' {happy}Oh, it'd be worth going just for that."),
            R(5, "Let's start with the lake.", "{calm}That's sensible. Work up to it. {happy}You bring the towel, I'll bring the two of us home in one piece.")),
        T(8, "afraid", Subject.Heart, "Are you ever afraid of getting old?",
            "{laugh}Getting! {calm}No. You think it'll come through the door with a scythe. It doesn't. It comes and asks where you've put your glasses.",
            "{happy}I'd rather be old in good company than young in a rush. Write that down for Aldous, I'd like it in ink."),
        T(8, "recipe", Subject.Food, "What was the best thing she cooked?",
            "{surprised}Cooked? Maren? {laugh}She burnt water! I did the cooking! {happy}She did the eating, and the shouting, and she did both beautifully.",
            "{calm}She'd have eaten this, though. Here. It's nothing much. I made two again. I always make two.").Hands("pumpkin_soup", 2),

        // ───────────────────────── Family ─────────────────────────
        T(10, "why_kind", Subject.Heart, "Why were you so good to me, back then?",
            "{surprised}Good to you? I gave you a chair's worth of opinions, that's all.",
            "{calm}You were standing in that yard with your hat on back to front, looking at nothing but weeds, and you were smiling. {happy}And I thought: I know that look. That's somebody with their boots on the wrong feet."),
        T(10, "toast", Subject.Heart, "How's the family?",
            "{happy}Muddy! Always out! Never writes! {laugh}Lives forty paces off, and I have to hear from Hanne that it's eaten nothing since breakfast.",
            "{calm}Best harvest I ever had. And I never planted a thing."),
    };
}
