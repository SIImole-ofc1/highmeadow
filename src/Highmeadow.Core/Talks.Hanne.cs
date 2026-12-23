namespace Highmeadow.Core;

/// <summary>Talking to Hanne: four in the morning, sixty-one years of sourdough, and an eye for who hasn't eaten.</summary>
public static partial class Talks
{
    static readonly Topic[] Hanne =
    {
        Q(0, "today", Subject.Food, "What smells so good?", (s, v, _) =>
        {
            var bakes = VillagerDb.TodaysBakes(v, s.Clock.Season, s.Clock.TotalDays).Where(ItemDb.Exists).Select(id => ItemDb.Get(id).Name.ToLowerInvariant()).ToList();
            return L($"{{happy}}That'll be the {bakes[0]}. {{calm}}And there's {Hearsay.List(bakes.Skip(1))} to come after. {{wink}}Different tomorrow, so don't stand there thinking about it.");
        }),
        Q(0, "cook", Subject.Food, "What could I cook with what I've got?", (s, _, _) =>
        {
            var can = Hearsay.CanCook(s);
            if (can.Count == 0) return L("{thinking}Turn out your bag. {surprised}Is that all? {laugh}I've had better-stocked mice! {calm}Wheat's the place to start. Grind it by hand into flour, two flour make a loaf over a campfire, and you'll never be hungry again.");
            var best = can[0];
            string more = can.Count > 1 ? $" Or {Hearsay.List(can.Skip(1).Take(3).Select(d => d.Name.ToLowerInvariant()), "or")}." : "";
            return L($"{{thinking}}Turn out your bag. {{happy}}Well now! There's {Hearsay.A(best)} in there, and you never noticed.{more}",
                "{calm}A campfire's all you need. Or your stove, if you've a fireplace in. {cross}And don't walk off while it's on.");
        }),
        Q(2, "eggs", Subject.Trade, "Is there anything you'd like from my farm?", (s, v, _) =>
        {
            var want = s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).DistinctBy(d => d.Id).Where(d => s.OfferFor(v, d) > 0).OrderByDescending(d => s.OfferFor(v, d)).Take(2).ToList();
            if (want.Count == 0) return L("{happy}Eggs, milk, or anything that grew. I pay a good quarter more than Tobiah. {thinking}You've nothing of the kind on you, though. I can always tell. You'd be standing differently.");
            return L($"{{surprised}}Is that {Hearsay.A(want[0])} I see in there? {{happy}}I'd give you {s.OfferFor(v, want[0])}g apiece for that{(want.Count > 1 ? $", and {s.OfferFor(v, want[1])} for the {want[1].Name.ToLowerInvariant()}" : "")}. That's more than the stand, and I'll throw in a crust.");
        }),
        Q(2, "birthday", Subject.People, "Is there a birthday coming up?", (s, v, _) =>
        {
            if (Hearsay.NextBirthday(s, v) is not { } b) return L("{thinking}Not that I know of. {happy}I'd have flour on the calendar.");
            string when = b.Days == 0 ? "today! {surprised}Haven't you said anything yet?" : b.Days == 1 ? "tomorrow. I've the cake in already." : $"in {b.Days} days.";
            string? loves = Bonds.Of(b.Who)?.Loves.Where(id => !id.StartsWith('#') && ItemDb.Exists(id) && b.Who.Bond.Known.Contains(id)).Select(id => Hearsay.A(ItemDb.Get(id))).FirstOrDefault();
            return L($"{{happy}}I bake all the cakes, so I ought to know! {{thinking}}It's {b.Who.Name}, {when}",
                loves != null ? $"{{wink}}And you know what goes down well there. You've seen what {loves} does." : "{calm}A present counts three times on a birthday. Four, if there's a ribbon round it.");
        }),
        T(0, "hour", Subject.Talk, "When do you get up?",
            "{calm}Four. The ovens are lit by ten past. {happy}Don't pull that face! You get the whole world to yourself, and it's warm, and it smells of bread.",
            "{sleepy}Mind you, ask me anything after supper and I'll agree to it."),
        T(0, "done", Subject.Food, "How do you know when bread's done?",
            "{happy}You turn it over and knock on it. If it sounds hollow, nobody's home, and it's done. {laugh}If it says 'come in', give it ten more minutes."),
        T(0, "learn", Subject.Food, "How do I start baking?",
            "{happy}With wheat. Two ears make a bag of flour, you can do that in your lap. Two flour, over a fire, and that's a loaf.",
            "Then you find an egg and a bit of sugar, and the whole world opens up. {wink}Sugar's only cane that's been boiled until it gives in."),
        T(0, "dog", Subject.People, "Is it true about Brannock's dog?",
            "{laugh}Two loaves, every morning! 'One's for the dog.' {thinking}And I say, 'What's he called?' And he looks at me, and he looks at the loaf, and he says, 'Dog.'"),
        T(0, "crust", Subject.Food, "Are you watching how I eat?",
            "{cross}I'm not! {shy}I am. {thinking}You can tell everything about people from which end of the loaf they start. Which end do you?").Asks(
            R(3, "The crust.", "{happy}I knew it! Somebody who does the hard bit first, and has the soft bit to look forward to. {wink}Trust a crust, my mother used to say."),
            R(2, "The soft middle.", "{laugh}And leave a tunnel for the rest of us! {happy}At least you're honest. Tobiah says it was mice."),
            R(3, "I tear it in half and share.", "{surprised}Oh. {happy}Oh, you're one of those. Sit down. You're having soup.")),
        T(0, "flour_nose", Subject.Joke, "You've got flour on your nose.",
            "{thinking}Which side? {laugh}It doesn't matter. I wipe it off here, and it turns up there. {happy}I've stopped fighting it. It's my hat now."),
        T(0, "rye", Subject.Food, "Rye. Is it a seed or a bread?",
            "{surprised}She's sent you! Marigold's sent you! {cross}It's a BREAD. You ask anybody for some rye, and see if they hand you a little bag of grass.",
            "{thinking}Go on, then. What do you say?").Asks(
            R(3, "A bread.", "{laugh}THANK you! {happy}Twenty years I've been waiting for somebody with sense. You get the end piece."),
            R(-1, "A seed.", "{surprised}In my bakery! {cross}Standing there, eating my rye, and calling it a seed! {laugh}Go on, get out. Take a bun with you."),
            R(2, "It's delicious.", "{thinking}...{happy}Well, that's the only answer that's never come up.")),
        T(0, "winter_oven", Subject.Talk, "Is it always this full in here in winter?",
            "{happy}It's the ovens, it's the warmest place for miles. Aldous brings a book, Marigold brings her seedlings, and the children bring the snow. {calm}I put a bench by the oven. That way they can thaw sitting down.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "joke", Subject.Joke, "Do you know any jokes?",
            "{thinking}I know one. A man comes in and asks, 'Is this bread from today?' And I say, 'No, it's from yesterday.'",
            "He says, 'But I want some from today!' {happy}So I say, 'Then you'll have to come back tomorrow.' {laugh}That isn't a joke. That was Tobiah."),
        T(0, "summer", Subject.Sky, "Isn't it too hot for ovens?",
            "{sleepy}By noon you could prove dough on my forehead. {happy}So in summer I bake in the dark and sleep in the pantry with my feet on the butter. {laugh}You should try it. It's bliss.").Only(s => s.Clock.Season == Season.Summer),
        T(0, "rain", Subject.Sky, "Does the rain do anything to the bread?",
            "{surprised}Nobody ever asks that! {happy}It does! It's slower when it's wet out. It sulks. You have to put a cloth over it and hum.").Only(s => s.Weather == Weather.Rain),
        T(0, "wedding_cake", Subject.Story, "What's the biggest thing you ever baked?",
            "{happy}A wedding cake, five storeys, for a couple in the next village. We had to take the door off to get it out.",
            "{sad}And then the goats. {calm}...{laugh}But the goats were very happy together, everyone said so."),

        // ───────────────────────── A regular ─────────────────────────
        T(2, "mother", Subject.Story, "Who taught you to bake?",
            "{calm}My mother. She never measured a thing. She'd throw in a handful and say, 'That's enough.' And I'd say, 'How do you know?' And she'd say, 'Because I've stopped.'",
            "{happy}It took me fifteen years to see that she'd told me everything there was."),
        T(2, "thin", Subject.Heart, "Why are you looking at me like that?",
            "{thinking}When did you last eat something hot? {cross}And don't say berries. Berries aren't a meal, berries are a walk.").Asks(
            R(3, "This morning, I promise.", "{thinking}Hm. {happy}All right. There's some colour in you. I'll believe it, but I'm keeping an eye out."),
            R(4, "...I don't remember.", "{surprised}You don't REMEMBER? {cross}Sit. Sit! {happy}There's a pot on the back, it's been waiting for somebody to need it."),
            R(2, "Berries are lovely.", "{cross}They are. On top of something. {laugh}You're as bad as the birds!")).Hands("bread"),
        T(2, "sing", Subject.Talk, "Do you sing to the dough?",
            "{surprised}Who told you that? {shy}I count. It's kneading, you've got to count. {happy}It only sounds like singing because I've run out of numbers I like."),
        T(2, "neighbours", Subject.People, "You know everything that goes on here.",
            "{happy}I don't go looking for it! It comes in for buns. {thinking}People tell a baker things. You've got your hands full, and your back half turned. That's when they say it.",
            "{calm}I never pass it on. {wink}I bake it into things. When there's extra honey on it, somebody's had bad news."),
        T(2, "burnt", Subject.Joke, "Do you ever burn anything?",
            "{cross}No. {thinking}...{shy}I've got a shelf for things that are 'rustic'."),
        T(2, "secret_bun", Subject.Food, "What's in the honey cake?",
            "{happy}Flour, honey, an egg and sugar. Anybody can know that. {wink}What they don't know is that I put it in to bake and then go outside and sit on the step until it's done.",
            "{calm}If you stand over a cake it gets nervous. It's not in any book, but it's true."),
        T(2, "hands", Subject.Talk, "You've got strong hands.",
            "{laugh}Two hundred loaves a day since I was fourteen! Dorran offered me a job once. {happy}I beat him at arm-wrestling, and he offered me the job."),
        T(2, "marigold_row", Subject.People, "Are you and Marigold really quarrelling?",
            "{surprised}Quarrelling? We have lunch together every day of the week! {thinking}It's just that you can't sit there and agree for twenty years, can you? {happy}You'd fall asleep in the soup."),

        // ───────────────────────── An official taster ─────────────────────────
        T(4, "city_wedding", Subject.Place, "Have you ever been out of the valley?",
            "{happy}Twice! Once for a wedding and once for a cake tin. {calm}The tin was better. I've still got the tin.",
            "{thinking}Everybody walks so fast there, and they eat standing up. I followed an old lady for three streets, I wanted so badly to get her a chair."),
        T(4, "children", Subject.Heart, "Did you ever want children?",
            "{calm}I've always thought it'd be nice, one day. {thinking}And then one morning I looked round, and I'd got Marigold not eating, and Brannock not talking, and Tobiah with his coat done up wrong.",
            "{laugh}And I thought, how many do you want, Hanne?"),
        T(4, "crumbs", Subject.Secret, "Who are the crumbs on your windowsill for?",
            "{shy}There's a robin. She taps when I'm late. {thinking}I had a word with her about it. {laugh}And now I'm not late.",
            "{calm}It's nice, having somebody small to get up for."),
        T(4, "bad_day", Subject.Heart, "What do you do on a bad day?",
            "{cross}Pretzels. You get to twist them. {thinking}What do you do?").Asks(
            R(3, "I chop wood.", "{laugh}Same thing! It's just that you can't put salt on it afterwards."),
            R(4, "I come here.", "{shy}...Do you? {happy}Then I'll never close on a bad day. You tell me when they are, and I'll put the light on."),
            R(3, "I go and hit a skeleton.", "{surprised}Goodness! {thinking}Does it help? {laugh}Bring me one some time, I'll have a go with the rolling pin!")),
        N(4, "bad_day2", Subject.Heart, "Is that a new sign on your door?", (_, v, _) => SaidTo(v, "bad_day") switch
        {
            1 => L("{shy}It says 'Open on bad days'. {happy}Four people have come in already, just this morning, and not one of them had a bad day. They wanted to know what they'd get!"),
            2 => L("{laugh}It says 'Skeletons will be hit'. Dorran painted it. {happy}Trade's never been better, and I've not seen one skeleton. So it works."),
            _ => L("{happy}It says 'Pretzels, when needed'. {thinking}Brannock had six. {calm}I didn't ask. I gave him a bit more salt."),
        }).Then("bad_day", days: 2),

        // ───────────────────────── A kitchen friend ─────────────────────────
        T(6, "letter", Subject.Heart, "Are you still thinking about that hotel?",
            "{thinking}Now and then, when the scraper breaks. Forty ovens. {calm}And then somebody comes in and says 'the usual', and I know what it is, and I know why they need it.",
            "{happy}Nobody in a hotel has a usual."),
        T(6, "table", Subject.Heart, "Who's the extra plate for?",
            "{calm}My mother always laid one more than there were people. 'In case,' she said. I used to think it was superstition.",
            "{happy}Then I noticed that it was never still empty at the end of supper. {shy}It's mostly yours, just lately."),
        T(6, "bertha", Subject.Secret, "Do you really talk to your sourdough?",
            "{surprised}Of course I do! She's older than I am, it'd be rude not to. {thinking}She was here before the fountain. She's risen through two floods and a wedding.",
            "{happy}When something good happens, she nearly takes the lid off. {wink}She did it the day you moved in."),
        T(6, "recipe_book", Subject.Story, "Is that your recipe book?",
            "{calm}My grandmother's. Look, there isn't one amount in it. 'Enough flour.' 'Butter, if there is any.' 'Bake until Ernestine comes home.'",
            "{laugh}Nobody knows who Ernestine was! I think she was a cow! {happy}But I've worked out that she came home at about twenty to six."),

        // ───────────────────────── A favourite mouth ─────────────────────────
        T(8, "first_day", Subject.Heart, "What did you think of me, the first day?",
            "{thinking}I thought: that one's going to need feeding. {happy}And I thought: that one says thank you to the door when it closes.",
            "{shy}You do, you know. You say it under your breath. I've never told anyone."),
        T(8, "new_bread", Subject.Food, "You're baking something new.",
            "{happy}I am! It's got your wheat in it, and hazelnuts, and a crust like a good argument. {shy}It needs a name. I've got it on the slate as 'the farmer', but you can't very well say 'cut me a slice of the farmer'.").Asks(
            R(5, "Muddy Boots.", "{laugh}Muddy Boots! {happy}'Two Muddy Boots and a bun, please!' Oh, they'll love it. That's its name."),
            R(5, "Four in the Morning.", "{surprised}...Oh. {calm}Yes. That's what it tastes of. {happy}You do listen, don't you?"),
            R(5, "Rye Not.", "{surprised}Rye... {laugh}RYE NOT! Marigold will move out of the valley!")),
        N(8, "bread_sold", Subject.Trade, "How's the new bread going?", (_, v, _) => SaidTo(v, "new_bread") switch
        {
            0 => L("{happy}I can't bake enough Muddy Boots! {laugh}Tobiah had a crate of them go down to the city, and now there's a duke who won't start the day without one."),
            1 => L("{calm}Four in the Morning. They come in and lower their voices to ask for it. {happy}It's the only bread I've ever sold that people say please to."),
            _ => L("{laugh}Rye Not's sold out by nine! Marigold buys one every day. {happy}She says it's 'to stop it getting into the wrong hands'. She ate it on the step!"),
        }).Then("new_bread", days: 2).Hands("bread", 3),

        // ───────────────────────── One of the family ─────────────────────────
        T(10, "roof", Subject.Heart, "What if your roof really does fall in?",
            "{happy}Then I'll come to you, with a rolling pin and a wet hat. {calm}I've thought about it. I'm not even worried.",
            "{shy}Isn't that a funny thing? I used to be so worried about that roof."),
        T(10, "enough", Subject.Heart, "How do you know when it's enough, Hanne?",
            "{calm}That's what I used to ask her. {happy}Because I've stopped, love. I've looked round the table, and I've stopped."),
    };
}
