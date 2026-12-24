namespace Highmeadow.Core;

public static partial class Journeys
{
    // ───────────────────────── Ilse, who goes where it's dark enough ─────────────────────────
    static Travels Ilse() => new("ilse")
    {
        Dream = "Wherever it's dark enough to see.",
        Where = new[]
        {
            "{thinking}Away. {calm}I came here to stop going away. {shy}...It's different if you're carrying the other bag. Where?",
            "{calm}The lamps will keep till dusk. {happy}I've got a map. It's mostly of the sky, but there's a bit of ground round the edge.",
            "{shy}I had a dream that you'd ask. {thinking}You were a heron, but it was you. {calm}Yes. Where?",
        },
        Again = "{calm}We've been to all of them. {thinking}They won't look the same. The Earth has gone round a bit. {happy}Which one?",
        TooLate = "{calm}It's too late to start. {thinking}You've got to leave by day, to be there when it's dark. {shy}Before three. I'll be up.",
        TooSoon = "{calm}I'm still looking at the last one. {thinking}When I shut my eyes. {happy}Ask me {days}.",
        Another = "{calm}All right. {shy}They're not going anywhere. That's what's good about them.",
        Far = "{thinking}It's {season} here. {calm}It isn't on the other side. We lean, you know. All of us, all the time. {happy}That's all a season is.",
        Trips = new Trip[]
        {
            new("telescope", "The great telescope", "On top of the mountain, the dome open", Always,
                "{surprised}The big one? {shy}I wrote to them, when I was twelve. They wrote back. It said, 'When you're older.' {thinking}...I'm older.",
                new[]
                {
                    "{surprised}It's a building. {calm}It's a whole building, and all it does is look up.",
                    "{thinking}He says that the light that's coming down it now set out before there were people. All that way. Nothing in between. {shy}And the last thing that happens to it is me.",
                    "{calm}It ought to have been somebody who'd say something clever.",
                },
                new[]
                {
                    new Reply("What does it look like?", 5, "{thinking}Like... {calm}You know when you've left one lamp on, and you see it from the road? {shy}Like that. Like a very great many people have left one on."),
                    new Reply("I'm glad that it was you.", 6, "{shy}...{calm}I'll tell it so. If it comes by again. {happy}You have a go. Mind your eyelashes."),
                    new Reply("(Show him the letter that she kept.)", 6, "{surprised}You BROUGHT it! {shy}I didn't know that you'd... {happy}He's reading it. He's gone and got a pen. {surprised}He's crossed out 'When you're older', and he's written 'Tuesdays.'"),
                },
                new[] { "{calm}When a mirror's done for, they break it up. {happy}He says that these have seen more than any of us." }, "crystal", 3),
            new("comet", "The comet", "At the old stones, long after bedtime", SpFa,
                "{calm}It comes every seventy-six years. {thinking}I've had it in my diary since I could write.",
                new[]
                {
                    "{calm}There. {thinking}It doesn't move. It's going faster than anything that you've ever seen, and it doesn't look it. I know people like that.",
                    "{thinking}They put these stones up to see it come back. They'd have been dead by then. They dragged them all this way so that somebody else would be standing in the right place.",
                    "{shy}So we ought to stand in it. {calm}Here. Here's where it's worn.",
                },
                new[]
                {
                    new Reply("Thank you! It worked!", 6, "{surprised}Who are you shout... {shy}Oh. {happy}Oh, yes. {calm}THANK YOU! {laugh}I've never shouted at night before! It goes a long way!"),
                    new Reply("We'll be a hundred and something.", 5, "{thinking}A hundred and seven, me. {calm}I'll need my stick. {happy}You'll be late. I'll have kept you a stone."),
                    new Reply("(Stand in the worn place with her.)", 5, "{calm}...{shy}It's worn for two. {surprised}Look. It is. There are two hollows. {happy}Somebody else had somebody."),
                },
                new[] { "{calm}The man at the gate sells lanterns with a tail on. {shy}I know. {happy}I bought one anyway." }, "star_lantern"),
            new("icecave", "The blue cave", "Under a glacier, in the middle of the day", Wi,
                "{calm}It's the oldest light that you can stand in. {thinking}Wear two pairs of socks.",
                new[]
                {
                    "{calm}It isn't the sky's blue. {thinking}It's what's left. The ice has had all the others, on the way down, and it's kept them.",
                    "{shy}Put your hand on it. That was snow. It fell before there was a village, and it's been going down to the sea ever since, a hand's breadth a day.",
                    "{thinking}You can hear it, if you wait. It isn't cracking. It's more like somebody turning over in bed.",
                },
                new[]
                {
                    new Reply("(Whisper, so as not to wake it.)", 6, "{calm}...{happy}You whispered. {shy}Everybody else says it aloud, 'Isn't it quiet?' Every time. {calm}And then it isn't."),
                    new Reply("It's the colour of your lamps at dawn.", 5, "{surprised}Just before I put them out. {calm}...Nobody's ever up for that. {shy}You've been up for that."),
                    new Reply("My nose has gone blue, too.", 4, "{laugh}It's kept all the other colours! {happy}Come here. I've got a spare scarf. I always have. I never knew what for."),
                },
                new[] { "{calm}This was in the stream, where it comes out. {thinking}I think that it's a bit of blue that didn't melt." }, "sapphire"),
            new("midnightsun", "The sun at midnight", "Beyond the last town in the north", Su,
                "{thinking}It doesn't go down. {surprised}It goes along, and then it goes UP again. {calm}I'd be out of work.",
                new[]
                {
                    "{calm}Five to twelve. {thinking}It's sitting on the sea. It ought to have the decency to go under.",
                    "{shy}I don't know what to do with my hands. It's midnight, and there's nothing to light. {surprised}I've got the matches out! Look! I didn't even notice!",
                    "{calm}The children here play till they fall over. {thinking}And then in winter it's dark for as long as this is light. It's all handed back. It comes out even.",
                },
                new[]
                {
                    new Reply("(Blow out the match for her.)", 5, "{surprised}Oh. {laugh}...{happy}You've put out the sun's night light. It's all right. It wasn't using it."),
                    new Reply("So tonight you've got the night off.", 6, "{thinking}I've never... {calm}...{happy}What do people do? When they've got the night off? {shy}Yes. I suppose that we could just sit. We could do that until it's tomorrow. It won't notice."),
                    new Reply("And who lights the lamps in winter?", 5, "{calm}I asked. A woman called Solveig. She does a hundred and four, and it takes her all day, because it's all night. {shy}I've got her address."),
                },
                new[] { "{happy}They let me have two. They don't need them here till August. {shy}I promised that I'd keep them in practice." }, "lamp_post", 2),
            new("frozenfalls", "The frozen falls", "By moonlight, in the snow", Wi,
                "{calm}You can hear it from two valleys off, in summer. {thinking}I want to hear it when it isn't saying anything.",
                new[]
                {
                    "{calm}It stopped. {thinking}In the middle of falling. All of it. Like somebody who's just remembered something.",
                    "{shy}I was like that for about nine years.",
                    "{calm}It's still going, underneath. Put your ear there. It looks as if it's stopped, and it's only gone inside.",
                },
                new[]
                {
                    new Reply("And then there's a spring.", 6, "{calm}...There is. {shy}It doesn't happen all at once. First there's a drip. {happy}You were a drip. {surprised}That came out wrong! {laugh}You know what I mean!"),
                    new Reply("What had you remembered?", 5, "{thinking}That I'd left without my gloves. {calm}It sounds silly. He ran after me with them, as far as the gate. {shy}And I didn't turn round. I heard him, though. I wrote him that. He's still got them."),
                    new Reply("(Put your ear to the ice, beside hers.)", 5, "{calm}...{happy}There. {shy}Your ear's cold. {calm}No, leave it."),
                },
                new[] { "{calm}These were at the bottom, where it lands. {thinking}They aren't ice. I licked one. {shy}Don't tell anybody that I licked one." }, "quartz", 5),
            new("saltmirror", "The mirror of stars", "Out on the great salt lake, with no wind", Mild,
                "{shy}It's as flat as a plate, and there's a finger of water on it. {surprised}And then it gets dark. {calm}You can work out the rest.",
                new[]
                {
                    "{surprised}...",
                    "{calm}Don't move your feet. {thinking}There. It's stopped shaking. There's one between your boots.",
                    "{shy}All my life I've had to look UP at them. My neck hurts, if you want to know. {surprised}And now they've come down, and gone all the way round, and we're just... {calm}in.",
                },
                new[]
                {
                    new Reply("Which way's up?", 5, "{thinking}I don't know. {happy}I don't KNOW! {laugh}Hold on to me! No, don't, then we'll both fall off!"),
                    new Reply("Dance with me. Very slowly.", 6, "{shy}I don't... {thinking}Nobody can see. {calm}Nobody but all of them. {happy}...Oh. We leave rings. Look at the rings. We're making it twinkle."),
                    new Reply("(Give her neck a rub.)", 5, "{surprised}What are you... {calm}...Oh. Lower. {shy}Thirty-one years. {happy}You should have come sooner."),
                },
                new[] { "{calm}The salt grows into these, where the water's deepest. {shy}Hold it up. It's got one in it. It's still got one in it." }, "crystal", 3),
            new("eclipse", "Eclipse over the dunes", "Three days' ride into the desert, at noon", Always,
                "{thinking}It lasts for four minutes and eleven seconds. {calm}It's three days on a camel. {happy}I've done the sum, and it comes out in favour.",
                new[]
                {
                    "{surprised}It's gone. {calm}The birds have stopped. The camel's lain down. He thinks that it's bedtime.",
                    "{thinking}And there's the bit that's always there, and you never see it. All round the edge. {shy}It's only the plain bright middle that's been in the way.",
                    "{calm}Three minutes. {surprised}You're not looking at it! You're looking at me!",
                },
                new[]
                {
                    new Reply("You can see an eclipse any time.", 6, "{surprised}You CAN'T! It's a hundred and forty years until... {shy}...Oh. {calm}Two minutes and fifty. {happy}I'm looking at you, too, now. We're missing it."),
                    new Reply("(Look up, and take her hand.)", 5, "{calm}...{thinking}There's Venus. In the middle of the day. {shy}She must be so surprised."),
                    new Reply("Are you frightened?", 5, "{thinking}People used to be. They banged pots. {calm}No. {happy}I put lights out every morning. It's nice to see how it looks when somebody does it properly."),
                },
                new[] { "{calm}Here. It's black glass, for looking at the sun through. {shy}I looked at you through it, as well. You came out very well." }, "obsidian", 2),
            new("hotsprings", "Hot springs in the snow", "In the hills, with the lanterns lit", Wi,
                "{shy}You sit in hot water, outside, and it snows on you. {thinking}I don't see how it can be true. {calm}I'd like to check.",
                new[]
                {
                    "{surprised}It IS true. {laugh}There's snow on your head! {happy}You look like a gatepost!",
                    "{calm}The snow comes down, and it gets as far as here, and then it isn't. {thinking}It doesn't make a sound. You'd think that it would mind.",
                    "{shy}I'm always cold, you know. I've been cold since the lighthouse. I thought that that's just what I was like.",
                },
                new[]
                {
                    new Reply("And now?", 5, "{calm}...{happy}My toes are warm. {surprised}I've got TOES! {laugh}I'd quite forgotten! There are ten of them!"),
                    new Reply("There's a monkey over there. In the water.", 5, "{surprised}There... {happy}He's got a towel on his head! {calm}He's nodded to me. {shy}I nodded back. I think that that's all he wanted. I LIKE him."),
                    new Reply("(Move closer.)", 6, "{shy}...{calm}You needn't say anything. {happy}You didn't. {calm}You're very good at it by now."),
                },
                new[] { "{calm}They've sold me a fire bowl, like the ones along the path. {shy}For your garden. So that there's one warm place in it, in the winter, with room for two." }, "brazier"),
            new("whale", "The whale", "In a small boat, on a big sea", SpSu,
                "{thinking}Father used to log them. 'One, going north.' {calm}I never saw one. I was always asleep. I'd like to put that right.",
                new[]
                {
                    "{surprised}THERE! {shy}I shouted. {surprised}It's as big as the... {calm}It's bigger than the lighthouse.",
                    "{calm}He's looking at us. Do you see? He's put his eye up, and he's having a look. {thinking}It's a very old eye. It's like being looked at by a well.",
                    "{thinking}They sing, and it goes right across the sea, and another one hears it a thousand miles off, and it answers. {shy}And I couldn't write one letter.",
                },
                new[]
                {
                    new Reply("You did, though. And he answered.", 6, "{calm}...He did. Four pages. {happy}About a gull. {shy}I'll write him this one tonight. 'One, going north. I was awake.'"),
                    new Reply("(Sing something, low, over the side.)", 5, "{surprised}What are you... {laugh}You sound like the kettle! {surprised}...He's coming CLOSER! {happy}He LIKES it! Do the kettle again!"),
                    new Reply("What do you think that he sees?", 5, "{thinking}Two very small things, holding on to each other. {calm}In something made of twigs. {happy}I expect that he'll tell somebody."),
                },
                new[] { "{happy}There was a man on the quay who paints the bay. He'd done the boats, and the light, and all the rocks. {laugh}I said, 'You've missed the whale.' He's put it in! It's still wet!" }, "painting"),
            new("clouds", "Above the sea of clouds", "At a monastery on a rock, towards evening", Mild,
                "{calm}There's a basket, and a rope, and a monk who winds. {thinking}He's never dropped anybody. He's told everybody so. {shy}Twice.",
                new[]
                {
                    "{calm}It's come up as far as the wall. {thinking}You could step out on to it. It's got waves.",
                    "{thinking}They don't talk here. Not from supper till breakfast. {happy}Nobody asks you if anything's the matter. {surprised}Forty people, and nobody asks!",
                    "{shy}I could have lived here. Before. I'd have been very good at it.",
                },
                new[]
                {
                    new Reply("And now?", 6, "{thinking}...I'd want to tell you things. {surprised}At supper! I'd be sitting there with my soup, and I'd have seen something, and I'd have to WAIT! {shy}No. It's too late for me. You've spoilt it."),
                    new Reply("(Say nothing till she does.)", 6, "{calm}... {thinking}... {calm}... {happy}...You win. {laugh}The monk's smiling! He's not supposed to!"),
                    new Reply("What's under all that?", 5, "{calm}Rain, I should think. {thinking}Somebody down there's saying, 'What a horrible evening.' {shy}I'll remember that. When it's me. That it's got a top."),
                },
                new[] { "{calm}They make their own candles. He gave me something to put them in. {happy}He didn't say what for. He just looked at you, and held up two fingers." }, "candelabra"),
            new("fallingstars", "Falling stars", "In a meadow, on the best night of the year", Su,
                "{happy}The eleventh of August! {calm}You don't need a telescope. You need a rug. {shy}It's the only one that's better lying down.",
                new[]
                {
                    "{happy}Two! Three! {surprised}Oh, a long one! {laugh}I've lost count! I NEVER lose count!",
                    "{thinking}They're no bigger than a grain of sand, you know. That's all. A crumb, going very fast, and there's a whole valley that sees it.",
                    "{shy}You're supposed to wish. I never have. I always thought, somebody else will need that one.",
                },
                new[]
                {
                    new Reply("There's enough tonight for everybody.", 6, "{thinking}...There are, aren't there? {calm}All right. {shy}... {happy}Done. {surprised}I can't TELL you! {shy}...It's lying next to me. That's all I'm saying."),
                    new Reply("I've made mine.", 5, "{surprised}Which one did you use? {thinking}The long one? {happy}That's a good one. That'll hold. {shy}Was I... no. Don't tell me. Was I?"),
                    new Reply("(Point.) There!", 4, "{happy}Where? {surprised}Oh, over THERE! {calm}...You've left your arm there. {shy}I mean, round me. {happy}I'm only mentioning it."),
                },
                new[] { "{surprised}One came down! Behind the barn! {happy}It was still warm. {shy}I carried it in my sock. I want you to have it." }, "mithril_ore", 2),
        },
    };
}
