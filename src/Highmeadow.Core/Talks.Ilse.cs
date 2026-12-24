namespace Highmeadow.Core;

/// <summary>Talking to Ilse: fourteen lamps, one ladder, and a good deal of sky. She says little, and means all of it.</summary>
public static partial class Talks
{
    static bool After_dark(GameState s) => s.Clock.Minutes >= 19 * 60 || s.Clock.Minutes < 5 * 60;

    static readonly Topic[] Ilse =
    {
        Q(0, "sky", Subject.Sky, "What will the sky do tomorrow?", (s, _, _) => DayCycle.Tomorrow(s) switch
        {
            Weather.Rain => L("{calm}Rain. {thinking}The far hills are too close this evening. They come closer to have a look at it."),
            Weather.Snow => L("{calm}Snow. {happy}You can smell it. It smells of nothing at all, very strongly."),
            _ => L("{calm}Clear. {happy}All the way up. You could drop something, and it'd never land."),
        }),
        Q(0, "tonight", Subject.Sky, "Anything to see up there tonight?", (s, _, _) =>
        {
            if (s.Weather != Weather.Sunny) return L("{calm}Clouds. {thinking}I look at them as well. Somebody ought to.");
            return s.Clock.Season switch
            {
                Season.Spring => L("{calm}The Ladle's right overhead, and it's upside down. {happy}That's why it rains so much in spring. {shy}...That was a joke."),
                Season.Summer => L("{happy}The Swan. Look straight up, and she's flying down the middle of the milky bit. {calm}Lie on your back for it, or you'll walk into the fountain."),
                Season.Fall => L("{calm}The Seven Sisters are up by ten. {thinking}Count them. If you can see all seven, you don't need my glass."),
                _ => L("{happy}The Hunter. Everybody knows him, he's got a belt. {calm}And at his heel there's the brightest one of all. It's a dog. I've always liked that."),
            };
        }),
        Q(2, "seen", Subject.People, "Did you see anything last night?", (s, _, rng) => rng.Next(5) switch
        {
            0 => L("{calm}Hanne's oven, at four. {happy}It's the first light that isn't mine."),
            1 => L("{thinking}Brannock went into the woods with two loaves. He came out with none. {calm}I didn't see that."),
            2 => L("{calm}Something green, over the marsh. It went on and off. {thinking}I waved a lantern at it, and it waved back."),
            3 => L("{calm}A fox, on the fountain. He sat there as if he'd paid for it."),
            _ => L("{happy}You. {calm}Going round your beds with a light at midnight, talking to something. {thinking}I hope it answered."),
        }),
        T(0, "lamps", Subject.Story, "How do you light them all?",
            "{calm}One at a time. {thinking}People always look as if there ought to be more to it."),
        T(0, "ladder", Subject.Talk, "That's a big ladder.",
            "{calm}It's got eleven rungs. {thinking}It's the ninth you've got to watch."),
        T(0, "why_night", Subject.Ask, "Don't you like the daytime?",
            "{thinking}I've nothing against it. {calm}It's only that there's a great deal in it."),
        T(0, "talk", Subject.Talk, "You don't say much, do you?",
            "{calm}No.",
            "{thinking}...{shy}Were you waiting for the rest of it?").Asks(
            R(3, "No, that'll do nicely.", "{surprised}... {happy}Good. {calm}That's very restful. You've no idea."),
            R(3, "(Say nothing.)", "{calm}...", "{happy}...{calm}Yes. Just like that."),
            R(1, "Yes. Go on!", "{shy}Oh. {thinking}...The ladder's new. {calm}That's all I've got today.")),
        T(0, "moths", Subject.Joke, "Do the moths bother you?",
            "{calm}They're the only ones who come to look at the lamps on purpose. {happy}I think of them as my public."),
        T(0, "count", Subject.Ask, "How many lamps are there?",
            "{calm}Fourteen. {thinking}Aldous has got thirteen in his book. {wink}Don't tell him. I want to see how long it takes."),
        T(0, "glass", Subject.Sky, "What's the brass thing by your door?",
            "{calm}It's for looking at things that are a long way off. {thinking}It doesn't bring them any nearer. People are always disappointed about that. {happy}I think it's the best part."),
        T(0, "wish", Subject.Sky, "Do you wish on falling stars?",
            "{thinking}It isn't a star. It's a bit of dust, and it's having the worst moment of its life. {shy}...{calm}Yes. Every time.").Asks(
            R(3, "What do you wish for?", "{calm}That it's quick. {thinking}For the dust. {shy}And then the other thing."),
            R(3, "Me, too.", "{happy}Then somebody up there's got a very long list. {calm}I hope they're keeping it in order."),
            R(2, "That's silly.", "{calm}Yes. {thinking}Most of the good things are, when you say them out loud.")),
        T(0, "cold", Subject.Food, "Aren't you cold out here?",
            "{calm}You get cold from the feet up. So I've got three pairs of socks. {happy}Then it gives up at the knee, and goes to look for somebody else."),
        T(0, "dark", Subject.Secret, "Are you ever afraid of the dark?",
            "{thinking}It's only a very big shadow. {calm}It's ours. We're standing in front of the sun, the whole lot of us. {happy}I've always thought that was rather rude."),
        T(0, "rain", Subject.Sky, "No stars tonight.",
            "{calm}They haven't gone. {happy}It's like when somebody's in the next room.").Only(s => s.Weather != Weather.Sunny),
        T(0, "daylight", Subject.Talk, "You're up in the daytime!",
            "{thinking}Somebody's hammering. {calm}It's always at eleven. I lie there, and I think, that's a horseshoe. That's a hinge. {happy}You can tell, after a while.").Only(s => !After_dark(s)),
        T(0, "snow", Subject.Sky, "Does snow make it harder?",
            "{happy}Easier. {calm}You light one lamp, and the whole street does the rest for you.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "midsummer", Subject.Sky, "The nights are short now.",
            "{calm}I get them half finished. {thinking}In June I light the last lamp, and I turn round, and it's time to put the first one out. {happy}It's a bit like sweeping a beach.").Only(s => s.Clock.Season == Season.Summer),

        // ───────────────────────── A night bird ─────────────────────────
        T(2, "names", Subject.Sky, "Do you know all their names?",
            "{calm}The ones that have got names. {thinking}Most of them haven't. They've got numbers. {shy}I've given a few of them names of my own. There's one called Soup."),
        T(2, "soup", Subject.Joke, "Why is a star called Soup?",
            "{calm}I found it while mine was getting cold. {happy}It's a good one. It's yellow, and it's always there when you come home.").Then("names"),
        T(2, "map", Subject.Place, "Is that a map of the stars?",
            "{calm}No. It's the valley. {thinking}From up on the hill, at night. Every light that's on. That's the smithy. That's the baker. {shy}That's you.",
            "{calm}Some nights you're the only one on it, besides me."),
        T(2, "smithy", Subject.People, "Which lamp gives you trouble?",
            "{calm}The one by the smithy. It goes out whenever Dorran laughs. {thinking}I've moved it twice. {happy}Now I just walk past there last, when he's gone to bed."),
        T(2, "gifts", Subject.Secret, "Don't you like presents?",
            "{shy}I like them. I don't know what to do with my face. {calm}One's lovely. When there's three, I start to feel that I've been doing something, and I don't know what it was."),
        T(2, "company", Subject.Ask, "Do you mind if I stand here a bit?",
            "{calm}It's a big sky. {thinking}...").Asks(
            R(3, "(Stand there, and look up.)", "{calm}...", "{happy}...{calm}You've got a good neck for this."),
            R(2, "What are we looking at?", "{calm}That one. {thinking}No. {happy}It doesn't matter, really. You can have the one next to it."),
            R(1, "So, how was your day?", "{thinking}I slept through it. {calm}I believe that it was sunny.")),
        T(2, "cat", Subject.Joke, "There's a cat following you.",
            "{calm}He does the round with me. As far as Hanne's. {thinking}Then he sits down, and looks at me as if I'd forgotten something. {happy}I haven't forgotten. It's just that the door's shut till four."),

        // ───────────────────────── Quiet company ─────────────────────────
        T(4, "lighthouse", Subject.Story, "You grew up in a lighthouse?",
            "{calm}Ninety-one steps. {thinking}You go up them for your breakfast, and down them for your shoes. {happy}I was eleven before I saw a tree. I thought that somebody had left it there.",
            "{calm}I didn't like it. The tree. It kept moving."),
        T(4, "sea", Subject.Place, "What does the sea sound like?",
            "{thinking}Like somebody breathing, in the next bed. {calm}When I first came here, I couldn't sleep. It was as if they'd stopped.",
            "{happy}The oaks do it, though, when there's a wind. I sleep very well in October."),
        T(4, "father", Subject.People, "What was your father like?",
            "{calm}He knew every ship by her lamps. {thinking}He'd say, 'That's the Halcyon, she's late, and the cook's drunk.' He could tell. It was how she swung.",
            "{shy}He never once said that he was pleased with me. {calm}He'd just hand me the good cloth. For the glass. That was the same thing."),
        T(4, "grind", Subject.Story, "How do you make a lens?",
            "{calm}You take two bits of glass, and sand, and you rub them together. {thinking}For about three weeks.",
            "{happy}And one of them goes hollow, and the other one goes round. Every time. I've never got tired of that. Neither of them meant to."),
        T(4, "candle", Subject.Talk, "This is for me?",
            "{shy}It gets dark on your side, by the well. {calm}I've noticed that you walk faster there. {thinking}So I thought.").Hands("lamp_post"),

        // ───────────────────────── A stargazer ─────────────────────────
        T(6, "quarrel", Subject.Heart, "What did you quarrel about?",
            "{calm}A lamp. {thinking}You wouldn't think that you could. He said, 'Somebody's got to stay with it.' And I said, 'Then somebody can.'",
            "{sad}It was a good sentence. I've had nine years to admire it."),
        T(6, "distance", Subject.Sky, "How far away are they?",
            "{thinking}You know the light on your hand, from that one there? {calm}It set out when Aldous's grandfather was a boy.",
            "{happy}It went past everything. It didn't stop for anybody. And it ended up on your thumb.").Asks(
            R(4, "I feel very small.", "{calm}Yes. {happy}Isn't it nice? There's so much less that's your fault."),
            R(4, "I'm glad that I was in.", "{surprised}... {laugh}Ha! {shy}I'm going to be thinking about that all night."),
            R(3, "(Hold still, so it can land.)", "{happy}...{calm}You're the only one who'd do that.")),
        T(6, "alone", Subject.Heart, "Aren't you lonely up there?",
            "{thinking}I thought that I wasn't. {calm}You can do a thing for so long that you take it for your nature. {shy}And then somebody holds the ladder, and you find out it was only a habit."),
        T(6, "comet", Subject.Sky, "Will there be a comet?",
            "{calm}There's one that comes every seventy-five years. My grandmother saw it. {happy}She told me to say hello from her.",
            "{thinking}I'll be sixty-eight. {shy}I've written it down. I've put 'two chairs'."),

        // ───────────────────────── Something steady ─────────────────────────
        T(8, "north", Subject.Heart, "Which one's the North Star?",
            "{calm}That one. It isn't the brightest. {thinking}Everybody expects it to be the brightest. {happy}It's just the one that stays where it is, and then all the others know where they are.",
            "{shy}...{calm}I know a person like that."),
        T(8, "words", Subject.Heart, "You've talked for ten minutes.",
            "{surprised}Have I? {thinking}Without stopping? {shy}...{calm}You ought to have said. {happy}What did I say?"),
        T(8, "round", Subject.Secret, "You came round the long way.",
            "{calm}It's quicker by the lane. {thinking}But then I don't come past your door. {happy}It's only another four hundred steps. I've got the legs."),

        // ───────────────────────── The North Star ─────────────────────────
        T(10, "fifteen", Subject.Heart, "How many lamps is it now?",
            "{happy}Fifteen. {calm}There's the thirteen, and there's the one on the road. {shy}And there's the one that I light first."),
        T(10, "nothing", Subject.Heart, "(Say nothing at all.)",
            "{calm}...",
            "{happy}...{calm}I was just going to say that."),
    };
}
