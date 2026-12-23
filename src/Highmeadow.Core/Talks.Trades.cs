namespace Highmeadow.Core;

/// <summary>
/// Talking to the people of the other villages. They share what there is to ask about, but not the answers: each of
/// them has their own, and it stays theirs.
/// </summary>
public static partial class Talks
{
    /// <summary>Something everybody answers in their own way: one of these is theirs, always the same one.</summary>
    static Topic V(int hearts, string id, Subject about, string say, params string[][] ways) =>
        N(hearts, id, about, say, (_, v, _) => ways[(int)((uint)Seeds.Mix(v.LookSeed, id.Length * 31 + id[0], 97) % ways.Length)]);

    static readonly Dictionary<VillagerRole, Topic[]> Trades = new()
    {
        [VillagerRole.Baker] = new[]
        {
            V(0, "bake", Subject.Food, "What do you like baking best?",
                L("{happy}Whatever comes out last. {thinking}That's the one I get to eat."),
                L("{calm}Plain bread. {thinking}Cake's all talk. There's nowhere to hide in a loaf."),
                L("{happy}Anything with a lid on it. {laugh}I like watching people wonder.")),
            T(0, "oven", Subject.Farm, "Can I bake at home?",
                "{calm}Two wheat make a flour, by hand. Two flour make a bread, over a campfire. {happy}And if it comes out black, give it a name and say it's from the old country."),
            T(2, "hanne", Subject.People, "Do you know Hanne, in my village?",
                "{surprised}Do I know Hanne! {thinking}I sent my sister over there with a basket, to buy one of everything, and we took it to bits on the table. {shy}...We still don't know how she does it."),
            T(4, "early", Subject.Talk, "Is it hard, getting up so early?",
                "{calm}I've seen every sunrise for eleven years. {sleepy}And I couldn't tell you how one single evening ends."),
        },
        [VillagerRole.Smith] = new[]
        {
            V(0, "forge", Subject.Trade, "What are you working on?",
                L("{calm}A hinge. {thinking}It's always a hinge. {happy}You'd not believe how much of the world hangs on hinges."),
                L("{happy}A ploughshare! For someone who asked nicely. {thinking}And a bucket. For someone who didn't."),
                L("{shy}It was going to be a sword. {thinking}It's more of a poker now. {laugh}It knew what it wanted to be before I did.")),
            T(0, "bars", Subject.Trade, "How do I get iron out of rock?",
                "{calm}Five of ore and one of coal, and a furnace. Then you wait. {thinking}And don't poke it. {cross}Everybody pokes it."),
            T(2, "dorran", Subject.People, "Have you met Dorran?",
                "{happy}HAVE I MET DORRAN! {shy}Sorry. {laugh}I spent a week at his forge, as a boy. I'm told I'll get over it."),
            T(4, "hands", Subject.Heart, "What do you do when you're not hammering?",
                "{shy}I knit. {thinking}It's the same thing, really. It's only that nobody shouts. {happy}What size are your feet?"),
        },
        [VillagerRole.Florist] = new[]
        {
            V(0, "flower", Subject.Heart, "Which flower do people buy most?",
                L("{thinking}The one next to the one they came for. {happy}Every time."),
                L("{calm}Sunflowers, for a birthday. Edelweiss, for 'I'm sorry'. {wink}I can always tell what sort of week the village has had."),
                L("{happy}Whatever's cheapest, on the way home, at five to five. {laugh}And they always say it's for their mother.")),
            T(0, "wild", Subject.Trade, "Do you buy things from the woods?",
                "{happy}Always! Mushrooms, berries, herbs, a nice bit of root. I give more for them than anybody. {thinking}I like things that nobody planted. They've got better stories."),
            T(2, "marigold", Subject.People, "Do you know Marigold?",
                "{happy}Everybody in the trade does! {calm}She sends round a packet of seeds every spring, and there's always a name on it. {laugh}Last year's was called Susan. Susan was a cabbage."),
            T(4, "last", Subject.Heart, "What happens to flowers nobody buys?",
                "{calm}I walk round in the evening and I put them on doorsteps. {thinking}Always different ones. {shy}There's been talk of a ghost. {happy}I'm rather proud of that."),
        },
        [VillagerRole.Fisher] = new[]
        {
            Q(0, "biting", Subject.Food, "What's biting?", (s, _, rng) =>
            {
                var fish = Hearsay.Biting(s);
                if (fish.Count == 0) return L("{thinking}Now? Nothing. {calm}That's the best time to go. You've got it all to yourself.");
                return L($"{{thinking}}{Hearsay.Cap(Hearsay.List(fish.AsEnumerable().Reverse().Take(3).Select(f => f.Name.ToLowerInvariant())))}. {{calm}}And if you've a great deal of patience, {fish[0].Name.ToLowerInvariant()}. {{wink}}I never told you that.");
            }),
            V(0, "big", Subject.Story, "What's the biggest thing you ever caught?",
                L("{happy}THIS big! {thinking}...{shy}This big. {thinking}It had a very big voice, though."),
                L("{calm}A door. {surprised}With the key in it! {thinking}I've often wondered."),
                L("{laugh}My brother! By the hat. {happy}He put up a better fight than most.")),
            T(0, "bait", Subject.Food, "What do you put on the hook?",
                "{calm}Bread for the small ones, vegetables for the choosy ones, and a bit of dried fish for the ones with no morals."),
            T(4, "quiet", Subject.Heart, "Don't you get bored, waiting?",
                "{surprised}Waiting? {calm}The fish is what you tell people you're there for."),
        },
        [VillagerRole.Trader] = new[]
        {
            V(0, "odd", Subject.Trade, "What's the oddest thing you've sold?",
                L("{happy}Half a ladder. {surprised}And a week later somebody came in and asked for the other half!"),
                L("{thinking}A jar of fog. He was ever so pleased with it. {shy}I believe he's opened it by now."),
                L("{calm}A left boot. {laugh}To a man who said, 'At last!'")),
            T(0, "under", Subject.Secret, "Have you got anything under the counter?",
                "{surprised}Me? {thinking}Now and then. {wink}It isn't every day, and it isn't cheap, and I'd be obliged if you asked more quietly."),
            T(2, "deal", Subject.Trade, "How do you get a good price?",
                "{calm}You look at it as though it had let you down. {thinking}Then you put it back. Then you say, 'Well, if nobody else wants it...' {laugh}Why am I telling YOU this?"),
            T(4, "keep", Subject.Heart, "Is there anything you'd never sell?",
                "{calm}The bell over the door. {thinking}I've been offered good money. {happy}But then how would I know you'd come in?"),
        },
        [VillagerRole.Elder] = new[]
        {
            V(0, "village", Subject.Story, "How did {village} begin?",
                L("{calm}Two brothers fell out over a cow, and one of them stopped walking here. {happy}The cow's in the coat of arms."),
                L("{thinking}Somebody's cart broke. {calm}By the time it was mended they'd planted beans. And you can't leave beans."),
                L("{happy}There was a bridge toll. {wink}And people got tired of going round, and tired of paying, and sat down.")),
            T(0, "lead", Subject.Talk, "What does an elder do all day?",
                "{thinking}I listen to both sides. {calm}Then I say, 'Hm.' And then they go off and settle it, because they can't bear the thought of what I might be going to say."),
            T(2, "aldous", Subject.People, "Do you write to Aldous?",
                "{happy}Once a month. We play chess by post. {thinking}We've been at this game for six years. {shy}I believe I've lost a knight, or else it was the postman."),
            T(4, "young", Subject.Story, "Were you wild, when you were young?",
                "{surprised}ME? {thinking}...Who's asking? {wink}There's a weathercock on that roof that didn't get there by itself."),
        },
        [VillagerRole.Neighbor] = new[]
        {
            V(0, "day", Subject.Talk, "What are you up to today?",
                L("{happy}I'm between things. {thinking}I've been between them since Tuesday."),
                L("{calm}I'm going to the well, by way of everybody."),
                L("{thinking}I'm looking for my other glove. {sad}It's been a year. {happy}You meet a lot of people, though.")),
            V(0, "trade", Subject.Trade, "What do you do for a living?",
                L("{calm}Roofs, mostly. {thinking}And in the summer I walk about under them, looking up."),
                L("{happy}Baskets! {shy}They're all a bit round on one side. People say it's my style."),
                L("{calm}I mind the geese. {cross}Nobody minds geese. You just go where they're going, and say it was your idea.")),
            T(2, "grass", Subject.Farm, "Wouldn't you like a farm of your own?",
                "{thinking}I've got a pot with a leek in it. {calm}I lie awake over that leek. {surprised}I don't know how you DO it!"),
            T(4, "window", Subject.Heart, "Were you waving at me from the window?",
                "{laugh}At you? At the goose behind you! She owes me a hat. {happy}But I'll wave at the two of you from now on."),
        },
    };

    /// <summary>What anybody in any village can be asked.</summary>
    static readonly Topic[] Common =
    {
        Q(0, "sky", Subject.Sky, "What will the weather do tomorrow?", (s, v, _) => (Hearsay.Tomorrow(s), v.LookSeed & 1) switch
        {
            (Weather.Rain, 0) => L("{thinking}The swallows are low, and my cat's washing behind her ears. {calm}Rain. Tomorrow, all day."),
            (Weather.Rain, _) => L("{calm}Rain. {thinking}The smoke went down the hill this morning instead of up. It's never been wrong."),
            (Weather.Snow, 0) => L("{surprised}Smell that? No? {calm}That's what I mean. When there's no smell at all, it's snow."),
            (Weather.Snow, _) => L("{calm}Snow. {happy}The children have got their sledges out already, and children always know."),
            (_, 0) => L("{happy}Dry! {calm}The cobwebs were full of dew this morning. That's as good as a promise."),
            _ => L("{calm}Fine, I'd say. {thinking}My washing thinks so, too. It's hanging very straight."),
        }),
        Q(0, "heard", Subject.People, "Have you heard anything interesting?", (s, v, rng) =>
        {
            var tell = new List<Func<string[]?>>
            {
                () => Hearsay.Nearest(s, b => Dungeons.IsDungeon(b.Kind) && !s.BossesBeaten.Contains(b.Id)) is { } c
                    ? L($"{{thinking}}They say there's still something walking about in {Dungeons.Name(c)}. {{calm}}{Hearsay.Cap(Hearsay.Way(s, c.X + c.W / 2))} from your place. {{shy}}I'd not go. But you've got that look.") : null,
                () => s.Merchant is { } m && s.Clock.Minutes < MerchantVisit.Leaves
                    ? L($"{{happy}}{m.Name} is on the road today! {{calm}}Stopping by your fountain till six, somebody said.") : null,
                () => Hearsay.NextBirthday(s, v) is { Days: < 10 } b
                    ? L($"{{happy}}It's {b.Who.Name}'s birthday {(b.Days == 0 ? "today" : b.Days == 1 ? "tomorrow" : $"in {b.Days} days")}, over in your village! {{thinking}}Aldous puts it in his letters. He puts everything in his letters.") : null,
                () => Hearsay.Fancy(s, v, rng) is { } f
                    ? L($"{{thinking}}I had it from somebody who had it from somebody. {{happy}}{f.Who.Name} would do anything for {Hearsay.A(f.What)}! {{wink}}You didn't hear it here.") : null,
            };
            for (int n = tell.Count; n > 0; n--)
            {
                int i = rng.Next(n);
                if (tell[i]() is { } words) return words;
                tell.RemoveAt(i);
            }
            return L("{thinking}Mrs. Pim's goat got into the choir. {calm}...That's all. It was a good week, though.");
        }),
        V(0, "living", Subject.Place, "What's it like, living in {village}?",
            L("{happy}Quiet. {thinking}You can hear a door shut and know whose it was, and what about."),
            L("{calm}The bread's good, the hill's steep, and everybody knows my business. {laugh}I wouldn't live anywhere else."),
            L("{thinking}It's got a road in and a road out. {happy}I've never needed the second one."),
            L("{calm}You wake up, and it's all still there. {thinking}You don't know what that's worth till you've been away.")),
        N(0, "my_farm", Subject.Farm, "Have you heard of my farm?", (s, _, _) =>
        {
            int cut = s.Counter(Achievements.Harvested), monsters = s.Counter(Achievements.Monsters);
            if (cut >= 400) return L("{surprised}{farm}? THE {farm}? {happy}We had one of your pumpkins at the fair! I touched it!");
            if (monsters >= 60) return L("{surprised}You're the one who goes out at NIGHT! {thinking}My mother says I'm not to talk to you. {happy}How do you do?");
            if (cut >= 40) return L("{happy}{farm}? Yes! It's good, what you grow. {thinking}The carter always says, 'That's from {farm},' and then he puts his hat on again.");
            return L("{thinking}{farm}... {calm}Is that the one with the mud? {shy}I mean that kindly. {happy}Everybody starts with the mud.");
        }),
        N(0, "likes", Subject.Heart, "What's your favourite thing in the world?", (_, v, _) =>
        {
            string id = Bonds.FavouriteOf(v);
            var d = ItemDb.Get(id);
            if (!v.Bond.Known.Contains(id)) v.Bond.Known.Add(id);
            return L($"{{happy}}{Hearsay.Cap(Hearsay.A(d))}! {{thinking}}No, let me think about it properly. {{laugh}}...Yes. {Hearsay.Cap(Hearsay.A(d))}.", "{shy}Why do you ask? {happy}No, don't tell me!");
        }),
        N(0, "birthday", Subject.Heart, "When's your birthday?", (s, v, _) =>
        {
            var (season, day) = Bonds.BirthdayOf(v);
            int days = Bonds.DaysToBirthday(v, s.Clock);
            return days == 0 ? L("{surprised}Today! {happy}How did you KNOW? I haven't told a soul! {shy}...I've been dying for somebody to ask.")
                : L($"{{happy}}{season} {day}! {{thinking}}That's {(days == 1 ? "tomorrow" : $"{days} days off")}. {{shy}}Not that I'm counting.");
        }),
        V(0, "joke", Subject.Joke, "Do you know a joke?",
            L("{happy}Why did the scarecrow get a prize? {laugh}Because he was outstanding in his field!"),
            L("{happy}What do you call a cow with no legs? {laugh}Ground beef! {shy}...The butcher told me that one."),
            L("{thinking}A horse goes into the inn, and the innkeeper says, 'Why the long face?' {calm}And the horse says, 'I've been pulling a cart since six.' {thinking}I don't think that's a joke, now that I say it."),
            L("{happy}What's brown and sticky? {laugh}A stick!")).Asks(
            R(2, "(Laugh.)", "{laugh}I KNOW! {happy}I've told it to everybody in {village}, and you're the first one who let me get to the end."),
            R(1, "(Groan.)", "{laugh}That's the noise! {happy}That's the noise my whole family makes. {wink}It means they like it."),
            R(2, "I've got a worse one.", "{surprised}Go on! {thinking}... {laugh}Oh, that's DREADFUL! I'm telling everybody!")),
        V(0, "monsters", Subject.Fight, "Do you get monsters here at night?",
            L("{shy}We shut the shutters and sing. {thinking}I don't know that it helps. {happy}But we've got very good at the singing."),
            L("{calm}One came up to the well last winter. My grandmother told it to wipe its feet. {surprised}IT DID!"),
            L("{thinking}Skeletons, on the road. {calm}You put a lamp out, and they go round. {happy}They're very polite about lamps.")),
        V(0, "times", Subject.Sky, "How do you like the season?",
            L("{happy}I like them all, when they start. {thinking}It's about the third week that we stop talking."),
            L("{calm}My favourite's the week between two of them. You can wear anything you like, and you're wrong."),
            L("{thinking}Too much of it. {laugh}I say that every time. Then I miss it when it's gone.")),
        V(2, "family", Subject.Story, "Have you got family here?",
            L("{happy}Two sisters, nine cousins and an aunt who counts for four."),
            L("{calm}They went down to the lowlands. I said I'd come after them when I'd finished the roof. {thinking}...I've been very careful not to finish the roof."),
            L("{thinking}Just me and the clock. {happy}It's a good clock. It's got a lot to say about noon.")),
        V(2, "wish", Subject.Place, "If you could go anywhere, where would you go?",
            L("{happy}The sea! {thinking}Just to look at it. I've some questions."),
            L("{calm}Up there. {thinking}Every morning I look at that mountain, and it looks at me. {happy}One of us ought to say something."),
            L("{shy}Your farm. {calm}Everybody who's been comes back with something in their pockets, smiling.")),
        V(2, "advice", Subject.Talk, "What's the best advice you ever got?",
            L("{calm}'Never go to bed cross, and never go to bed with the stove open.' {thinking}The second one's saved more marriages."),
            L("{happy}'If it's worth doing, somebody's already doing it. Go and help.' {shy}That was my gran."),
            L("{thinking}'Look where the cow's looking.' {calm}I never knew what he meant by it. {surprised}But it's never been wrong!")),
        V(4, "glad", Subject.Heart, "I'm glad I stopped by.",
            L("{happy}So am I! You're the only one who asks about my turnips. {thinking}Everybody else walks faster."),
            L("{happy}You're the only one who comes here for no reason! {thinking}It's the best reason there is."),
            L("{calm}It's a long way, over here. {happy}I tell people that. 'All that way,' I say.")),
        V(6, "secret", Subject.Secret, "Can you keep a secret?",
            L("{shy}I've written a poem. {thinking}It's about a cheese. {happy}...It's got eleven verses, and the cheese doesn't last past the third."),
            L("{shy}It was me who let the goats into the choir. {laugh}You should have HEARD it!"),
            L("{calm}I'm learning to swim. In the pond, before anybody's up. {shy}I can do four strokes. {happy}It's five to the other side.")),
        V(8, "friend", Subject.Heart, "You look as if you've got something on your mind.",
            L("{calm}I was only thinking that this is a good place, with good neighbours in it. {happy}You're one of those, in case nobody's told you."),
            L("{happy}I've put up another hook by the door, for friends' coats. {thinking}That makes five. {laugh}I've only got four chairs, so mind you come early!"),
            L("{thinking}If I ever do go off to see the world, will you water my leek? {happy}...Good. Then I don't have to go. It was only the leek that was worrying me.")),
    };

    /// <summary>What there is to talk about with somebody of another village: what everybody can be asked, and their trade.</summary>
    static Topic[] ByTrade(VillagerRole role)
    {
        var trade = Trades.GetValueOrDefault(role) ?? Trades[VillagerRole.Neighbor];
        // Something about their work after every other thing.
        var all = new List<Topic>();
        for (int i = 0, k = 0; i < Common.Length || k < trade.Length; i++)
        {
            if (i < Common.Length) all.Add(Common[i]);
            if (i % 2 == 1 && k < trade.Length) all.Add(trade[k++]);
        }
        return all.ToArray();
    }
}
