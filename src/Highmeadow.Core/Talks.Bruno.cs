namespace Highmeadow.Core;

/// <summary>Talking to Bruno: thirty years by the fountain, a sparrow in his beard, and a farm at the bottom of a lake.</summary>
public static partial class Talks
{
    static readonly Topic[] Bruno =
    {
        // ───────────────────────── Anybody may ask ─────────────────────────
        Q(0, "ahead", Subject.Farm, "What's coming in next season?", (s, _, _) =>
        {
            var next = CropDb.Usual.Where(c => c.GrowsIn(s.Clock.Season.Next()) && !c.GrowsIn(s.Clock.Season)).OrderBy(c => c.SeedPrice).ToList();
            int days = GameClock.DaysPerSeason - s.Clock.Day + 1;
            string name = s.Clock.Season.Next().ToString().ToLowerInvariant();
            if (next.Count == 0) return L($"{{thinking}}For {name}? Same as now, only colder. {{happy}}Save your money. I never thought I'd say that to a customer.");
            string list = Hearsay.List(next.Select(c => $"{c.Name.ToLowerInvariant()} at {VillagerDb.PriceOf(ItemDb.Get(c.SeedId))}g"));
            return s.NextSeedsIn
                ? L($"{{happy}}It's in already! {{calm}}{Hearsay.Cap(list)}. {{cross}}But not in the ground before the first, or I'll come round and tell them off myself.")
                : L($"{{thinking}}{Hearsay.Cap(name)}'s {Hearsay.Many(days, "day", "days")} off. {{calm}}There'll be {list}. {{happy}}I get them in a week early, for people who like to be ready.",
                    "{wink}And for the other sort, I'm still here on the first.");
        }),
        Q(0, "biting", Subject.Food, "What are people catching?", (s, _, rng) =>
        {
            var fish = Hearsay.Biting(s);
            if (fish.Count == 0) return L("{thinking}At this hour? Colds, mostly.");
            string rare = fish[0].Name.ToLowerInvariant();
            string usual = fish.Count > 1 ? $"{{calm}}{Hearsay.Cap(fish[^1].Name.ToLowerInvariant())}, as ever. " : "";
            string hook = new[]
            {
                "{happy}Put a bit of bread on the hook. They've got better taste than you'd think.",
                "{wink}A carrot on the hook does it, too. Don't ask me what a fish wants with a carrot.",
                "{calm}And bring something for the hook! A bare one's an insult. They talk about it down there.",
            }[rng.Next(3)];
            return L($"{{thinking}}I hear it all from here, they come past with their buckets. {usual}{{surprised}}And somebody swears to a {rare}, about now, in this weather.", hook);
        }),
        Q(0, "wagon", Subject.Trade, "Is there a wagon in today?", (s, _, _) =>
        {
            if (s.Merchant is not { } m) return L("{calm}Not today. {thinking}They never leave it longer than three days. The horses like the fountain.", "{happy}So that's one day more to save up for something silly.");
            if (s.Clock.Minutes < MerchantVisit.Arrives) return L("{thinking}I can hear a harness, down the road. {happy}Give them till eight.");
            if (s.Clock.Minutes >= MerchantVisit.Leaves) return L($"{{sad}}You've missed {m.Name}. Gone at six, on the dot. {{calm}}The road doesn't wait. It's the one thing they all agree on.");
            int seeds = s.MerchantStock().Count(d => d.Kind == ItemKind.Seed);
            return L($"{{happy}}{m.Name}, just along from me! There till six. {(seeds > 0 ? "{cross}With seeds on board! At THOSE prices! {calm}...Well. They are for next season, I'll give them that." : "{calm}Good clothes. No seeds, so we're still friends.")}");
        }),
        Q(2, "pipes", Subject.Farm, "How many sprinklers would my field take?", (s, _, _) =>
        {
            int n = Hearsay.Field(s).All;
            if (n == 0) return L("{thinking}For what you've got in the ground now? {laugh}None! {happy}Shall we start with the seeds?");
            int copper = (n + 7) / 8, iron = (n + 23) / 24;
            return L($"{{thinking}}{Hearsay.Many(n, "plant", "plants")}, if I counted right on my way past. {{calm}}That's {Hearsay.Many(copper, "sprinkler", "sprinklers")} of the copper sort, or {Hearsay.Many(iron, "iron one", "iron ones")}, if you plant in squares round them.",
                "{cross}And each of them on a channel with water in it! {sad}You wouldn't believe how many people come back and say, 'Bruno, it's just sitting there.'");
        }),
        T(0, "thirty", Subject.Story, "Thirty years at one fountain?",
            "{happy}Eight till six, bar the one day. {thinking}I overslept. Aldous wrote it down. {laugh}When I came at nine there were four people standing here, and one of them had brought a blanket."),
        T(0, "flood", Subject.Story, "What happened to your farm?",
            "{calm}It rained. {thinking}You know when you say, 'it can't go on like this'? I said that on the Monday.",
            "{sad}On the Thursday I was sitting on the roof with a chest of seeds and a hen. {happy}The hen took it very well."),
        T(0, "counter", Subject.Secret, "Has your counter got a letter slot?",
            "{happy}You noticed! That's my front door. {calm}It came floating after me. I thought, well, if you're going to be like that about it. So I laid it on two barrels and stood behind it.",
            "{laugh}I've been answering the door for thirty years!"),
        T(0, "sparrow", Subject.Joke, "Is there really a sparrow in your beard?",
            "{surprised}Shh! She's got eggs. {thinking}...",
            "{calm}She's called Mrs. Finch. {shy}Which is awkward, with her being a sparrow. But she'd picked it by the time I found out."),
        T(0, "goats", Subject.Farm, "Why should I mind the goats?",
            "{cross}You've not met them, then. {thinking}One goat, that's a pet. Two goats is a conversation. Three goats, that's a plan.",
            "{surprised}They ate my awning. They ate the PRICES. I had to remember them all!"),
        T(0, "sow_how", Subject.Farm, "How deep do seeds go in?",
            "{calm}Twice as deep as the seed is thick. Then a pat. Then you walk away. {happy}That's the hard bit, the walking away. Everybody wants to dig it up again and look."),
        T(0, "too_much", Subject.Farm, "Can I water a plant too much?",
            "{thinking}Once a day's a drink. Twice is only you wanting something to do. {calm}It won't mind. {wink}But your fence would like a word."),
        T(0, "soup", Subject.Food, "What's in the flask?",
            "{happy}Soup! {thinking}What did you think? {calm}Mushroom on a Monday, beet on a Tuesday, and after that it's whatever was in the flask on Tuesday.",
            "{laugh}By Friday it's very wise."),
        T(0, "drawer", Subject.Secret, "What's in the drawer with no label?",
            "{thinking}The ones I don't know. {calm}People bring them. 'Bruno, what's this?' And I say, 'It's a seed.' I'm never wrong.",
            "{happy}I put one in a pot every spring. So far I've had a thistle, two cabbages, and something that followed me home."),
        T(0, "joke", Subject.Joke, "Have you got a joke?",
            "{happy}Three seeds are in a drawer. The first one says, 'It's dark in here.' The second one says, 'It'll be darker outside.' {thinking}What does the third one say?").Asks(
            R(3, "'Aah! A talking seed!'", "{laugh}HA! Yes! That's it, that's the one! {surprised}You've been to the lowlands! That's a lowlands joke!"),
            R(2, "'Nice weather we're having.'", "{thinking}No... {laugh}No, but that's better! That's exactly what a turnip would say!"),
            R(2, "'Is it spring yet?'", "{calm}...That's what I'd say. {happy}That's not even a joke, that's just the truth. I'm telling it that way from now on.")),
        T(0, "hat", Subject.Talk, "That's a fine green hat.",
            "{happy}Isn't it? It was brown when I bought it. {thinking}Then there was a wet spring."),
        T(0, "bargain", Subject.Trade, "Will you give me a better price?",
            "{thinking}Let's see. {happy}For you, today, special, out of friendship: the same price. {wink}But I'll say it more warmly.",
            "{calm}Give me a few seasons. I've been known to get soft on people who water properly."),
        T(0, "animals", Subject.Farm, "Do you sell animals, too?",
            "{happy}Chicks, lambs and calves! {cross}But not to somebody with nowhere to put them. Build a coop, and I've got chicks. Build a barn, and I've got the rest.",
            "{shy}I had a lamb sleep in the seed drawer once. {thinking}It was the oats drawer. It was never the same."),
        T(0, "rain", Subject.Sky, "It's raining into your soup.",
            "{happy}It stretches it! {calm}Smell that? That's the best smell there is. Everything that's asleep down there has just heard its name."),
        T(0, "snow", Subject.Sky, "Who buys seeds in the snow?",
            "{thinking}Nobody. {calm}They come and look. They stand here, with their noses running, and they read the packets. 'Sow in spring.' {happy}And off they go again, all warm."),
        T(0, "spring", Subject.Farm, "Is this your busiest time?",
            "{happy}It's bedlam! {thinking}There's one of you! {laugh}But you should see how much you buy."),
        T(0, "fall_plan", Subject.Farm, "It smells of the end of the season.",
            "{calm}So bring it in, all of it. Whatever's still standing out there when the season turns is gone by the morning. {sad}I've seen people cry over a pumpkin that needed one more day.",
            "{thinking}Count the days on the packet. If there are more of them than there are left, leave it in the packet."),
        T(0, "morning", Subject.Talk, "You're cheerful, this early.",
            "{sleepy}I'm not. It's the beard. {happy}It turns up at the ends all by itself. I've been miserable for weeks at a time, and nobody's ever noticed."),

        // ───────────────────────── A customer ─────────────────────────
        T(2, "duchess", Subject.Story, "Did something happen with a goat?",
            "{cross}Duchess. {thinking}The spring of the long queue. I turn round to get the change. I turn back. Eleven drawers, open. Every packet, gone. And she's looking at me.",
            "{sad}A whole spring, in one goat. {happy}And do you know, they grew. {laugh}All the way up the hill behind her! Best radishes we ever had. You just had to follow the goat."),
        T(2, "chest", Subject.Story, "How did you end up here, of all places?",
            "{calm}The chest floated off with my seeds in it, and I went after it in the washtub. Two days, with a soup ladle.",
            "{happy}It got stuck, by this fountain. So did I. Aldous came out in his nightshirt with a pen. {thinking}He asked me, 'Name? Business?' And I looked at the chest. {calm}'Seeds,' I said."),
        T(2, "first_crop", Subject.Farm, "Does everybody start with radishes?",
            "{happy}Everybody with any sense. Four days, and you feel like a king. {thinking}What was the first thing you ever got to grow, all on your own?").Asks(
            R(3, "A radish.", "{laugh}Naturally! {calm}How did it taste? No, don't tell me. Like the best thing in the world. It was woody, wasn't it?"),
            R(3, "A sunflower, in a pot.", "{happy}Against a wall. And every morning you stood next to it, to see who was winning. {calm}Yes. I know the sort."),
            R(3, "A potato I'd forgotten about.", "{surprised}In a cupboard! {laugh}They do that! It's not even farming, that, it's a rescue.")),
        T(2, "first_radish", Subject.Heart, "You've been looking for me?",
            "{happy}There you are! I turned out the bottom drawers on Sunday, and look. An old sort. Woody as a gatepost. {laugh}You'll love them!",
            "{calm}You said a radish was your first. A person ought to be able to go back.").Then("first_crop", 0, 3).Hands("radish_seeds", 8),
        T(2, "first_sunflower", Subject.Heart, "You've been looking for me?",
            "{happy}There you are! I turned out the bottom drawers on Sunday, and look. The tall sort. {thinking}I had a customer who had to go up a ladder to say good morning to his.",
            "{calm}You said a sunflower was your first. Find it a good wall.").Then("first_crop", 1, 3).Hands("sunflower_seeds", 6),
        T(2, "first_potato", Subject.Heart, "You've been looking for me?",
            "{happy}There you are! I moved the big cabinet on Sunday, and there they were at the back, all by themselves, growing for the light.",
            "{calm}And I thought of you and your cupboard. {happy}They've done all the hard work already. Just show them where up is.").Then("first_crop", 2, 3).Hands("potato_seeds", 8),
        T(2, "letters", Subject.Secret, "Does anybody post you letters?",
            "{happy}In my door? All the time! Children, mostly. They think there's a house in there. {thinking}'Dear Bruno, why are worms.' {calm}Just that. 'Why are worms.'",
            "{shy}I wrote four pages."),
        T(2, "checkers", Subject.People, "Who's ahead at checkers, you or Tobiah?",
            "{thinking}In thirty years? {calm}He says he is. I say I am. We've each got a book. {laugh}We've never let the other one look in it, in case we've got to stop."),
        T(2, "crow_deal", Subject.Farm, "Is that a crow on your awning?",
            "{shy}That's Gregor. {cross}He's not welcome! {thinking}He's got a bad wing. {calm}He gets the sweepings. And he's told the others, and the others think I'm soft.",
            "{happy}Which I am. But buy a scarecrow. YOU don't have to be."),

        // ───────────────────────── A good customer ─────────────────────────
        T(4, "lake", Subject.Place, "Is your old farm still there?",
            "{calm}It's under a lake. {happy}Lovely lake! On a still day, you can see the chimney. I row out there every summer and tie the boat up to it.",
            "{thinking}I fish down my own chimney. {surprised}I once had a pike out of the kitchen that long!"),
        T(4, "why_seeds", Subject.Heart, "Why did you never go back to farming?",
            "{thinking}I meant to. I'd just sell off the chest first, I said. {calm}And then somebody comes past in the fall with a pumpkin in their arms like a baby, and says, 'Bruno, look. That's one of yours.'",
            "{happy}I've got more fields than anybody in this valley. I just don't have to weed them."),
        T(4, "coin", Subject.Secret, "Do you get robbed, standing out here?",
            "{calm}The other way about. {thinking}Every Friday, there's a coin comes through the letter slot. Thirty years! Never a word with it. I've asked everybody.",
            "{surprised}I tried hiding once, to see. In a barrel. {sad}I went to sleep in it."),
        T(4, "beard", Subject.Joke, "Would you ever shave it off?",
            "{surprised}The beard? {thinking}I'd have to give her notice. In writing. {happy}What do you think? Honestly.").Asks(
            R(3, "Never. It's half of you.", "{happy}It's more than half. I weighed it. {laugh}Well, I stood on the scales before and after a bath."),
            R(3, "Think of Mrs. Finch.", "{surprised}You're right. She's three children in here, and the summer's coming. {calm}You're a good person. She'll be so relieved."),
            R(2, "Just a little trim?", "{cross}'Just a little trim,' said the goat to the awning!")),
        T(4, "patience", Subject.Farm, "How do you stand all that waiting?",
            "{calm}I don't wait. I've got something in the ground, that's different. {happy}People who wait look at the clock. People with something in the ground sleep like stones."),
        T(4, "spare", Subject.Trade, "What's in the little parcel?",
            "{calm}Sprinklers. The iron sort. A man ordered them, and then he moved to the city, and there's nothing there to sprinkle.",
            "{shy}I can't sell them. It says 'returned' all over them. {wink}I wrote it on myself. Go on, take them.").Hands("iron_sprinkler", 2),

        // ───────────────────────── A bench companion ─────────────────────────
        T(6, "roof", Subject.Heart, "Wouldn't you like a proper shop, with walls?",
            "{thinking}They've offered. Aldous had a plan drawn, with a chimney. {calm}Do you know why I said no?").Asks(
            R(3, "You couldn't see who's coming.", "{happy}That's half of it! {calm}I'd have to wait for people to come in. Out here I've got them the moment they turn the corner."),
            R(4, "Walls are for water to get behind.", "{surprised}... {calm}Thirty years, and you're the first to say it. {thinking}I sleep right at the top of the old mill, too. Forty-one steps. {happy}You don't miss much, do you?"),
            R(3, "The sparrow voted against it.", "{laugh}Three to one! And I only got the one because I counted my hat!")),
        T(6, "bean", Subject.Secret, "What do you keep in that little tin?",
            "{shy}You're not supposed to have seen that. {calm}It's a bean. It's the last one, from my own field. It was in my pocket.",
            "{thinking}I've had it for thirty years. A bean's good for about four. {sad}So I don't plant it, you see. As long as I don't plant it, it might. What would you do?").Asks(
            R(5, "Plant it.", "{surprised}Just like that? {thinking}...{shy}Just like that. {calm}I say it to people forty times a day. 'It's no good to anybody in the packet.'"),
            R(4, "Keep it.", "{calm}Yes. {happy}It's a good thing to have in a pocket, a 'might'. There's not many of them about."),
            R(5, "Plant it with me.", "{surprised}With you? {calm}...{shy}I'd not have to look on my own, then. In the mornings.")),
        T(6, "worry", Subject.Sky, "You keep looking at the sky.",
            "{shy}Do I? {calm}When it's rained for three days I put the chest up on the counter. {thinking}There's no sense in it. We're on a hill.",
            "{happy}You could stand here with me for a bit, though. If it's the third day. I'd not say no."),
        T(6, "why_worms", Subject.Heart, "What did you write back, about the worms?",
            "{calm}I said: because somebody has to turn everything over in the dark, so that it's ready. And nobody claps. {happy}And I drew a worm.",
            "{shy}It's a girl with one shoe. She came by the next day, and stood there, and clapped at the ground."),

        // ───────────────────────── An old friend ─────────────────────────
        N(8, "bean_up", Subject.Heart, "Whatever became of the bean?", (_, v, _) => SaidTo(v, "bean") switch
        {
            0 => L("{calm}I planted it. By the fountain, at five in the morning, so that nobody'd see. {thinking}Nothing. Nothing. I stopped looking.",
                "{surprised}And then on Tuesday Mrs. Finch starts shouting. {happy}It's that high! It's got TWO LEAVES! {laugh}I've written its name on a stick! It's called 'Might'!"),
            1 => L("{calm}It's still in the tin. {thinking}But I took it with me this summer, out to the chimney. I held it over the side a good while.",
                "{happy}And then I thought, no. It's come this far. And I rowed home with it. {shy}It's nice that somebody else knows it's there."),
            _ => L("{happy}It's time, I think. {calm}Here. You make the hole, twice as deep as it's thick. I'll do the pat. {shy}...Now we walk away. That's the hard bit.",
                "{surprised}...Don't dig it up! {laugh}I saw you looking!"),
        }).Then("bean", -1, 3),
        T(8, "coin_who", Subject.Secret, "Did you ever find out who posts the coin?",
            "{calm}I did. {thinking}I dropped a packet last Friday, and I was down behind the barrels when it came. I saw the boots.",
            "{happy}There was a big lad once, thirty years ago, who took a handful of sunflower seeds when I wasn't looking. For the birds. {calm}I was looking. {shy}I never said. And I'm not going to tell Brannock I know. He'd stop."),
        T(8, "let_win", Subject.People, "Do you let Tobiah win?",
            "{surprised}Who's been... {calm}...Since Maren. {thinking}The first Sunday after, he came and he sat down, and he set out the board, and his hands weren't right. So I left my king standing there.",
            "{shy}And he looked at it, and he looked at me, and he left his. {laugh}We sat there till dark! Neither of us would take it!"),
        T(8, "book", Subject.Farm, "Is all this about my farm?",
            "{shy}It's my book. What you bought, and when, and how it came up. {calm}I do it for everybody. {thinking}Yours has got rather long. There are drawings.",
            "{happy}That's your first pumpkin. I'd have held it like a baby, too."),

        // ───────────────────────── A brother in soil ─────────────────────────
        T(10, "chimney", Subject.Heart, "Are you rowing out to the chimney this summer?",
            "{happy}WE are. I've bought a second oar. {calm}You bring bread, I've got the soup. We tie up, and we have our lunch on my roof.",
            "{shy}I've told them about you. {laugh}The pike!"),
        T(10, "stall", Subject.Heart, "Who'll have the stall one day?",
            "{thinking}I've thought about that. {calm}Mrs. Finch. She knows the prices, and she's not frightened of goats.",
            "{wink}But she can't lift the shutters. {happy}So you'll have to come in and do that. Eight o'clock. Don't oversleep. Aldous writes it down."),
    };
}
