namespace Highmeadow.Core;

public static partial class Courting
{
    // ───────────────────────── Hanne: be there early, eat what's put before you, and dry the plates ─────────────────────────
    static Courtship Hanne() => new("hanne")
    {
        Manner = "Through the kitchen. Fine words don't impress her: be there when it's early, eat what she bakes, and for once let somebody cook for HER.",
        Steps = new CourtStep[]
        {
            new("early", "Drop in before nine, on four mornings", 4,
                "{thinking}Four mornings. Before nine. With your hair like that. {happy}Most people say they'd get up early for me. {shy}You're the first that did it."),
            new("eat", "Eat four different things that she bakes", 4,
                "{happy}You've eaten your way right along the second shelf! {thinking}And you never once left the crust. {wink}I looked. I always look."),
            new("cook", "Cook for her: give her two dishes that she doesn't bake", 2,
                "{shy}Do you know how long it's been since anybody cooked for me? {calm}They all think I must be sick of food. {happy}I sat down for it. On a chair. With a napkin!"),
            new("wash", "Help her wash up after five, on two evenings", 2,
                "{surprised}You came back and washed up a second time! {laugh}Now that's either love or you've lost a ring in there. {shy}...{happy}I'm only joking, dear. Pass me the big tin."),
        },
        Asking = new HeartScene("hanne_ask", AskFrom, "The first loaf", "On the square, before anybody's up", "Market morning",
            "{thinking}You've got a question in your mouth, I can see it from here. {happy}Not on an empty stomach! Come out on the square. I've got the first loaf under my arm.",
            new[]
            {
                "{calm}This is my hour. Nobody wants anything yet. {happy}And that's the first loaf. I've never sold a first loaf in my life. I always eat the end of it on my own, just here, on this step.",
                "{shy}Go on, break it. You have that end, and I'll have this one. {happy}There. Now there's nobody in the whole world who's had any but us.",
                "{thinking}Chew. Swallow. {cross}Don't you dare ask me anything with your mouth full. {shy}...All right. NOW ask me.",
            },
            new[]
            {
                new Reply("Will you go out with me, Hanne?", 8, "{surprised}Well! {laugh}Took you long enough! I've been proving since harvest! {shy}Yes. {happy}Yes, you daft thing, of course I will. Come here, you've got crumbs."),
                new Reply("I'd like to have the other end of the first loaf. Every day.", 10, "{surprised}... {shy}Oh, now, that's not fair. I'd got something funny ready. {sad}I had, I'd got a whole... {happy}Yes. Every day. It's yours. It was always too much for one."),
                new Reply("(Brush the flour off her cheek.)", 8, "{shy}There's more where that came from, dear. {laugh}I'm forty per cent flour! {happy}...Yes. If that was a question. {wink}If it wasn't, you'd better make it one."),
            },
            new[]
            {
                "{happy}Right! There's a tray wants turning, and I've gone all wobbly in the knees. {laugh}Hold me up as far as the oven, will you?",
                "{shy}I'm going to have to tell Bertha. {happy}She'll rise a foot.",
            }),
        Taken = new[]
        {
            "{thinking}That's funny. {other} was in here this morning. She bought two of everything. {calm}'It's for the two of us,' she said.",
            "{cross}And I said, how nice, and I put a rose on it. In SUGAR. {sad}I put a sugar rose on it.",
            "{cross}You don't put two loaves in for one table and tell each of them that it's the only one! I'm going round to her now, with my coat over my apron. {sad}Mind the door. It's hot, and so am I.",
        },
        Loyal = "{thinking}That's right, so you are. {happy}Good. I'd have boxed your ears! {wink}Now take a roll, and take one for {other}.",
        Stay = "{happy}Boots off, then, and sit yourself down! {thinking}No, on THAT one. That's the warm one. {shy}It's nice to lay for two.",
        Cold = new[]
        {
            "{cross}Oh, it's you. {calm}Prices are on the board. They've changed.",
            "{cross}I burnt the rolls. {sad}All forty of them. I hope that you're pleased with yourself.",
            "{thinking}You look thin. {cross}Good. {sad}...No, not good. Have you eaten? {cross}I didn't ask that!",
            "{cross}Wipe your feet. {thinking}No. Wipe them again.",
            "{thinking}I made one too many this morning, by mistake. {calm}It's gone cold. It's not for you. It's just... there. On the end.",
            "{calm}Mm. {thinking}A dough that's collapsed, you can knock it back and leave it in the warm. {shy}I'm only saying. About dough.",
        },
        Refuses = "{cross}I've got my hands full. {sad}And if I hadn't, I'd find something to put in them. Buy, or let the next one in.",
        Short = new[]
        {
            "{cross}Is that so.", "{thinking}I've a tray in.", "{cross}Ask {other}. {sad}She'll have plenty to say. So had I, once.", "{calm}Mm-hm.",
            "{cross}You're letting the warm out.", "{sad}I used to save you the corner piece, you know.",
        },
        Sorry = new[]
        {
            new Reply("I hurt you, and it was my fault. I'm sorry.", 14, "{thinking}...Well. That's got no sugar on it, at least. {calm}I'll let it stand. We'll see if it comes up."),
            new Reply("Give me an apron. I'll do the washing up all week.", 22, "{surprised}All week? {thinking}The big tins, too? {cross}I know what you're doing. {shy}...The apron's behind the door. {cross}I'm STILL not talking to you! {calm}You've missed a bit."),
            new Reply("You're the best cook in the whole valley!", 4, "{cross}I know that. I don't need you to come in here and tell me what I know. {sad}That's not what I needed you for."),
        },
        Peace = "{cross}You think that you can get round me with {item}. {thinking}...It's good {item}. {cross}Put it there. No, THERE. I'm still not smiling.",
        NoPeace = "{cross}{Item}. {sad}Well, now I know how much thought went into it.",
        MadeUp = "{thinking}I laid the table last night, and I put out two plates. {surprised}I looked at them. I thought, Hanne, who's that for? {shy}...{happy}Sit down. It's getting cold. {cross}And if you EVER do that again, I'll bake you into something!",
        Feels = new[]
        {
            (Feeling.Fond, "{happy}There's my favourite mouth! {shy}I've kept you the corner piece. I've been slapping hands off it since seven."),
            (Feeling.Fond, "{thinking}I could hear that it was you, by the boots. {happy}I'd got the plate down before the door was open."),
            (Feeling.InLove, "{happy}Come here and let me look at you! {thinking}Hm. {laugh}Yes. Still want you."),
            (Feeling.InLove, "{shy}I sang this morning. At four. {laugh}Brannock banged on the wall! Then he asked for the second verse!"),
            (Feeling.InLove, "{happy}I put your initial on a bun, by accident. {surprised}On ALL of them! {laugh}The whole village has had you for breakfast!"),
            (Feeling.InLove, "{calm}You know what I like? I don't have to ask if you're hungry. {happy}I know when you are. {wink}You're always hungry."),
            (Feeling.InLove, "{shy}Forty ovens, they offered me. {calm}And I'd have had nobody to leave the end of the loaf for."),
            (Feeling.Missing, "{cross}And where have YOU been? {shy}I'd made pie. Then I'd made another. {happy}You've got three days of pie to catch up on. Sit!"),
            (Feeling.Missing, "{thinking}There's been somebody's plate standing here since the day before yesterday. {cross}I'm not saying whose. {happy}Oh, come here!"),
            (Feeling.Worried, "{surprised}What happened to you? {cross}No, don't tell me. Sit. Soup first, and then you can tell me, and then I'll be angry."),
            (Feeling.Worried, "{sad}You're white as flour. {cross}Eat. That's not a question. You're not going back out there with nothing inside you but courage."),
            (Feeling.Proud, "{surprised}They say you knocked that great brute flat! {happy}On MY bread! {laugh}I've put a sign in the window: 'As eaten by'!"),
            (Feeling.Proud, "{happy}Come in, hero. There's cake. {shy}I iced it before I heard if you'd won. {calm}I'd have needed you to eat it either way."),
            (Feeling.Jealous, "{thinking}{rival} came in with something in her hand and a face like a lantern. {cross}'From you-know-who.' {calm}Oh, I know who. That'll be twice the price for your bun, today. {wink}I'm joking. {cross}Nearly."),
            (Feeling.Jealous, "{cross}I'm kneading. {thinking}It's got nothing to do with {rival}. {cross}This dough just needs a LOT of kneading."),
            (Feeling.Sad, "{calm}Hello, dear. {sad}No, I'm fine. I keep making too much, that's all. I'd got used to the amount."),
            (Feeling.Sad, "{sad}Onions. {calm}It's the onions. {thinking}Never mind that it's a cake."),
        },
        Hugs = new[]
        {
            "{happy}Oof! {laugh}Now you've got two white hands on your back! Everybody'll know where you've been!",
            "{calm}Mm. {happy}You're just the right temperature. If you were a loaf, I'd take you out now.",
            "{shy}Another minute. {thinking}The buns have got four minutes. {happy}So have you.",
            "{happy}Tighter! {laugh}I knead sixty pounds of dough before breakfast, you won't break me!",
        },
        Kisses = new[]
        {
            "{shy}Well! {laugh}In the middle of the morning! With the door open! {happy}Do the other one, then, it's jealous.",
            "{happy}Sweet. {thinking}A bit of salt. {laugh}You've been at the toffee!",
            "{surprised}I had my hands full! {shy}...I've still got my hands full. {wink}I'm just mentioning it.",
            "{happy}Now the whole tray's going to come out heart-shaped. {laugh}What am I going to tell Aldous?",
        },
        Walk = "{surprised}A walk? With no basket? Just... walking? {happy}Give me a minute. {laugh}I'll bring a SMALL basket.",
        WalkEnd = "{happy}My feet are killing me, and I've had a lovely time. {calm}I'd forgotten that there's a sky. I mostly see ceiling.",
        WalkLate = "{surprised}Look at the time! I've got to be up in six hours! {happy}Night, dear. {wink}Dream of something with cream in it.",
        Waits = "{cross}In there? Absolutely not, and I don't like it that you do. {thinking}I'll be here. I've got a sandwich for when you come out. {sad}So you've got to come out.",
        Strolls = new[]
        {
            ("woods", "{happy}Hazelnuts! Hold my basket. {thinking}No, hold ME, I'm going up."),
            ("woods", "{calm}Smell that? Mushrooms, wet leaves, a bit of smoke. {happy}I'd put that in a pie, if I knew how to catch it."),
            ("woods", "{thinking}Brannock says you're never lost in a wood, you're only late for supper. {surprised}That's the longest thing he's ever said to me!"),
            ("water", "{thinking}I can't swim, you know. {happy}I float, though. {laugh}Like a dumpling!"),
            ("water", "{calm}I should have brought the stale bread for the ducks. {surprised}What am I saying? I've never HAD stale bread!"),
            ("village", "{shy}I know what every one of them had for breakfast. {happy}Every window. It's like having two hundred children."),
            ("village", "{happy}That's my chimney. You can see it from the pass. {calm}When I came home from the city, that's what I looked for."),
            ("farm", "{happy}So THIS is where it all comes from! I always see it with its hat off, and washed."),
            ("farm", "{thinking}You've got a good kitchen window there. {wink}Morning sun. {happy}I'm only saying that it's a good window."),
            ("ruin", "{thinking}A kitchen for two hundred, that'll have had. {cross}And look at the state of it. Nobody's swept in there for a hundred years."),
            ("night", "{surprised}So that's what stars look like from THIS end! {calm}I only ever see the ones that are left over in the morning."),
            ("night", "{shy}I'm normally asleep by now. {happy}This is like being let stay up."),
            ("rain", "{laugh}My hair's going to go like a brioche! {happy}Don't you dare laugh. {laugh}Go on, then, laugh!"),
            ("snow", "{happy}Icing sugar! {calm}All over everything, and no lumps. {thinking}I couldn't have done it better."),
            ("", "{happy}Here, I've got a bun in my pocket. {thinking}I've always got a bun in my pocket. {wink}It's how I tell which coat's mine."),
            ("", "{calm}You don't talk much, when you walk. {happy}I like that. I've got enough for two."),
            ("", "{thinking}What do you want for your supper on Sunday? {shy}...That's not a question about supper, really. {happy}It's just nice to have somebody to ask."),
            ("", "{surprised}You've got a hole in your sleeve! {cross}How long have you been walking about like that? {happy}Give it to me when we're home. My mother'd turn in her grave."),
        },
        Parting = new[]
        {
            "{surprised}Oh. {thinking}I see. {calm}Sit down a minute. I'm not going to shout.",
            "{sad}It happens. You do everything right, you weigh it, you keep it out of the draught, and it doesn't come up. {calm}And you don't throw the bowl at the wall. You wash it.",
            "{shy}You'll still come for your bread. {cross}You WILL still come for your bread. {sad}I'd worry.",
        },
        AtHome = (17 * 60 + 30, 20 * 60 + 30),
        Dawn = "Hanne was here before it was light. There's a warm breakfast under a cloth in your backpack, and somebody has scrubbed your pan.",
        Evenings = new Evening[]
        {
            new("dough", new[]
                {
                    "{happy}You're just in time! Sleeves up. {laugh}Further up. You're going in to the elbows!",
                    "{calm}That's tomorrow's bread. You don't fight it. You push it away, and you fold it back, and you give it a turn. Like an argument with somebody you're fond of.",
                    "{thinking}You're too polite with it. Give me your hands. {shy}There. Like that. Feel it? That's when it starts to push back.",
                },
                new[]
                {
                    new Reply("(Push. Fold. Turn.)", 5, "{calm}...That's it. That's it! {happy}You've got it! {shy}I could let go of your hands now. {wink}I'm not going to."),
                    new Reply("It's stuck to my nose.", 5, "{laugh}How did you get it THERE? {happy}Hold still. No, don't laugh, it's in your eyebrow! Oh, you look like Aldous!"),
                    new Reply("How do you know when it's done?", 4, "{happy}You press it with your thumb, and it comes back. {calm}If it comes back slowly, it's ready. {shy}Same with me."),
                },
                "{calm}Now it sleeps, and we don't make a noise. {happy}Tomorrow somebody'll have that with butter on, and they won't know that you were in it."),
            new("supper", new[]
                {
                    "{happy}No flour tonight. No apron! {shy}I've got a dress on. {thinking}I had to look for it. There was a cake tin on top of it.",
                    "{calm}I've lit the good candle, and I've made us a proper supper, and I'm going to sit down through all of it. {cross}If I get up to look at the oven, stop me.",
                    "{thinking}...Is that burning? Can you smell burning? {surprised}I'm only ASKING!",
                },
                new[]
                {
                    new Reply("Sit down, Hanne.", 5, "{shy}I'm sitting. {thinking}I'm sitting, and it's all being eaten, and nobody's asked me for anything. {happy}Is this what it's like? For everybody else? Every DAY?"),
                    new Reply("(Get up, and look at the oven for her.)", 6, "{surprised}You're... {shy}That's the most romantic thing that anybody's ever done. {laugh}Is it burning, though?"),
                    new Reply("That's a very nice dress.", 5, "{shy}It's got a pocket. {happy}I put a pocket in it myself. {laugh}There's a bun in it!"),
                },
                "{happy}You've had three helpings. {calm}My mother used to say that you can lie with your mouth, but you can't with your plate."),
            new("plates", new[]
                {
                    "{calm}You wash, and I'll dry. {thinking}No, I'll wash. You're too slow, you look at everything.",
                    "{happy}That one's got a chip. That's from when Dorran fixed the shelf. This one's my grandmother's, and that's from the fair. They don't match, not two of them. I wouldn't have a set if you gave it me.",
                    "{shy}People say I ought to get new ones. {calm}But I'd not know who'd eaten off them.",
                },
                new[]
                {
                    new Reply("Which one's mine?", 6, "{surprised}...That one. The blue one. With the wonky rim. {shy}It's been yours since the spring. Nobody else has had it. {happy}Did you never notice?"),
                    new Reply("(Drop one.)", 4, "{surprised}! {thinking}... {laugh}That was the one from the tax man! {happy}I've been trying to break that for YEARS!"),
                    new Reply("I'll bring you one of mine.", 5, "{happy}Would you? With a chip in it? {calm}Then there's one of yours on my shelf. That's how it starts, you know. {wink}With crockery."),
                },
                "{calm}All done. {happy}I like a clean kitchen at the end of the day. It looks as if nothing had ever happened, and you know that everything did."),
            new("bertha", new[]
                {
                    "{thinking}Shh. She's working. {happy}Come and look. Look at that bubble!",
                    "{calm}Sixty-one years old, and she's never had a day off. My mother carried her here in a shawl. There was nothing in {village} but a well and two houses, and she knocked on the one with smoke, and she said, 'I've got a crock. Have you got an oven?'",
                    "{shy}That's how my mother moved in. She was going to stay the night.",
                },
                new[]
                {
                    new Reply("Good evening, Bertha.", 4, "{laugh}She bubbled! Did you see that? {happy}She doesn't do that for just anybody! She gave Tobiah nothing, he was hurt!"),
                    new Reply("I've got an oven, too.", 6, "{surprised}... {shy}Have you, now. {happy}I'll bear that in mind. {laugh}I'll bear that in mind, about your oven!"),
                    new Reply("What does she want most?", 5, "{thinking}Flour. Water. Somebody who remembers her. {calm}That's all that anything wants, I think. {happy}And a bit of gossip."),
                },
                "{calm}She'll be good for another sixty. {happy}Longer than me! Somebody'll have to be told how she likes it."),
            new("feet", new[]
                {
                    "{sad}Oh, my feet. {laugh}Don't look at them! They've been standing since four. Sit there. No, there, so that I can put them on you.",
                    "{calm}You know what I think, when it's ten at night, and I've still got the sugar to weigh out? I think, forty ovens, Hanne. With people to weigh it for you. A man just for the sugar.",
                    "{thinking}And then I think... {shy}No. What do YOU think that I think?",
                },
                new[]
                {
                    new Reply("That nobody there would know your name.", 6, "{surprised}...'The kitchen.' That's what they said. 'Tell the kitchen that it was good.' {calm}Here they put their heads round the door. {happy}'HANNE!' they shout. With their mouths full."),
                    new Reply("(Rub her feet.)", 6, "{shy}Oh, you don't have to... {calm}Oh. {happy}Oh, that's... {laugh}What was I saying? I've got no idea. Something about sugar."),
                    new Reply("I'll weigh the sugar.", 5, "{happy}Would you? {thinking}Level, not heaped. {surprised}LEVEL! {laugh}Oh, give it here! No. No, I'm sitting. You do it. I'm not looking."),
                },
                "{calm}Wake me if I nod off. {happy}No. Don't."),
            new("cake", new[]
                {
                    "{happy}I'm making something up, and I need a mouth! {thinking}It's got pears in, and pepper, and a thing I'm not going to tell you.",
                    "{shy}I only ever make up new ones when I'm happy. I looked in my book. There's one from the spring that I got the shop, and then there's nothing for four years. {calm}And now it's nine since the summer.",
                    "{happy}Close your eyes. Open. {thinking}Well?",
                },
                new[]
                {
                    new Reply("It tastes like the first warm day.", 6, "{surprised}... {shy}I was going to call it 'Pear with things'. {happy}I'll write that down. That's its name now. How do you spell 'day'? {laugh}I've gone all silly."),
                    new Reply("Is it... cheese?", 5, "{laugh}It IS cheese! {happy}Nobody's going to guess that! You've got a tongue like a customs officer!"),
                    new Reply("I'll need another piece to be sure.", 4, "{happy}That's what I hoped you'd say. {laugh}That's what they ALL say, but you say it with your whole face!"),
                },
                "{happy}That's number ten, then. {shy}It's your fault. I'll be fat as butter, and it's all your fault."),
        },
        Letters = new[]
        {
            ("hanne_1", "Now then,\n\nI don't write letters. I write lists. So:\n\nFLOUR\nBUTTER\nSomebody who gets up early for me\nSomebody who dries the big tins without being asked\nSomebody who cooked ME something and sat there wringing their hands till I'd tried it\nEGGS\n\nI went round the shop with it, and it turns out I've got everything on the list but eggs.\n\nIf you want to ask me something, ask me early. I'm at my best before six.\n\nHanne"),
            ("hanne_2", "My dear,\n\nI've told Bertha. She went right over the side of the crock. I had to put a plate on her.\n\nI'm not a girl who swoons. I haven't got the time, and there's nowhere to do it, it's all hot. But I leaned on the flour sack for a bit this morning and just stood there. Marigold came in and asked if I was ill.\n\nI said, no. I said, I'm proving.\n\nYour Hanne\n\n(There's a bun in with this. If there isn't a bun, ask Tobiah why he's got crumbs on him.)"),
            ("hanne_3", "My dear,\n\nTHINGS YOU LIKE (so that I don't forget)\n- the corner piece\n- not being asked before you've had something hot\n- the smell when I open the door. You always stop on the step for it. You think that nobody sees.\n\nTHINGS I LIKE\n- that\n\nYour Hanne"),
            ("hanne_4", "My dear,\n\nI had a bad day. The yeast was sulking, a tray went on the floor, and a man from the road told me that his mother's was better.\n\nAnd then I thought: at six I'll tell you about it. And by the time I'd thought how I was going to tell it, I'd made it funny, and it wasn't a bad day any more. It was just a story with a tray in it.\n\nThat's what you're for, I think. That and the washing up.\n\nYour Hanne"),
            ("hanne_5", "My dear,\n\nA whole season! I've made you a cake for it, but it's got to stand for a day, so this is to say: don't eat too much today.\n\nMy mother stayed for one night, and it was forty-four years. She said she never decided it. She said there was always just something in the oven.\n\nI've got something in the oven.\n\nAlways your\nHanne"),
        },
    };
}
