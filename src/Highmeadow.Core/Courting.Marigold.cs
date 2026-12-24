namespace Highmeadow.Core;

public static partial class Courting
{
    // ───────────────────────── Marigold: slowly, by daylight, with earth on your hands ─────────────────────────
    static Courtship Marigold() => new("marigold")
    {
        Manner = "Slowly, and by daylight. She goes by what people grow, not by what they say, and she's afraid of the dark road home.",
        Steps = new CourtStep[]
        {
            new("daylight", "Come and talk by daylight, between 9 and 5, on four days", 4,
                "{shy}That's the fourth day you've come by while the sun's up. {happy}I've started putting my good apron on at nine. {surprised}I didn't mean to tell you that!"),
            new("beds", "Harvest five different crops", 5,
                "{happy}Five kinds! I've been counting, over the wall. {thinking}You can tell everything about people from their beds. {surprised}Their VEGETABLE beds! {shy}Yours are very straight."),
            new("flowers", "Give her two different flowers", 2,
                "{shy}You know what's silly? I sell flowers all day. {calm}Nobody ever thinks that I'd like to be given one. {happy}They're by my bed. They face the same way that I do."),
            new("light", "Put up a light near the door of her house", 1,
                "{surprised}There's a light by my door! {shy}I came round the corner last night with my eyes shut, the way I always do. And it was orange. {happy}So I opened them."),
        },
        Asking = new HeartScene("marigold_ask", AskFrom, "The crooked apple tree", "At noon, under the best tree of all", "Orchard in blossom",
            "{surprised}Ask me something? {shy}Not here! The radishes are listening. {happy}Come out to the orchard. I think better under something.",
            new[]
            {
                "{happy}This is the crooked one. The one I named after you. {laugh}It leans! Grandmother said to cut it down, and I said it's only trying to see round the corner.",
                "{thinking}You had something to ask. {surprised}Is it blight? It's blight, isn't it. {shy}No. You've got the wrong face for blight.",
                "{shy}I've got earth on my nose, haven't I? I always have, when it matters. {calm}Go on. I'm holding on to the tree.",
            },
            new[]
            {
                new Reply("Would you like to be my girlfriend?", 8, "{surprised}Oh! {shy}Oh, you said it just like that, out loud, in front of a TREE! {happy}Yes. {laugh}Yes! I'd been practising how to say it to you, and I'd only got as far as 'Dear'!"),
                new Reply("I'd like to grow old next to you. Like those two trees.", 9, "{shy}...Their roots have grown together, you know. Under there. You can't see it. {calm}Nobody planned it. They just stood next to each other for long enough. {happy}Yes. Please."),
                new Reply("(Wipe the earth off her nose.)", 8, "{surprised}... {shy}You've put more on. {laugh}You've got it all over your hands, you've made it much worse! {happy}Yes. Whatever the question was. Yes!"),
            },
            new[]
            {
                "{happy}I've got to tell somebody. I've got to tell Dumpling. {surprised}I've got to tell HANNE! {laugh}She'll say that she knew, and she did, she's been saying it since Tuesday!",
                "{shy}Will you walk me back? {calm}You needn't, it's broad daylight. {happy}I'd just like to be walked back.",
            }),
        Taken = new[]
        {
            "{shy}...You're going out with {other}. {sad}{other} told me. She was so pleased. She'd brought me a cutting to celebrate.",
            "{sad}And I stood there, and I said, 'How lovely.' {cross}And now you come here, and ask me. ME!",
            "{cross}I'm going to tell her. She ought to hear it from somebody who's fond of her. {sad}And then I'm going to go and be with my beans. They only ever go round ONE pole.",
        },
        Loyal = "{surprised}Oh! Yes. Of course you are. {shy}{other}'s lucky. {happy}And it's nice of you to say so, instead of... well. Not saying so.",
        Stay = "{surprised}You can stay? {happy}Then I'll put the big pot on! {shy}I've only got the one good cup. You have it.",
        Cold = new[]
        {
            "{cross}The shop's open. {sad}I'm not.",
            "{sad}I pulled up a whole row of carrots this morning, and they weren't even ready. {cross}That's your doing.",
            "{thinking}You're standing in the light. {sad}Of the seedlings, I mean. They notice who's kind.",
            "{sad}Grandmother said never to plant angry. {cross}So I haven't planted anything all week!",
            "{thinking}I've looked at that patch where I pulled you up. {calm}There's a bit of root left. You can never get all of it.",
            "{calm}Morning. {thinking}I've not decided what sort of 'morning' that was. {shy}Not the worst sort.",
        },
        Refuses = "{sad}No. I've got nothing to say, and I've been saying it to the watering can since six. {cross}Please buy something, or go.",
        Short = new[]
        {
            "{sad}If you say so.", "{thinking}Ask {other}. {cross}She'd know.", "{cross}I'm counting seeds. {sad}Now I've got to start again.", "{sad}Mm.",
            "{thinking}Funny. I used to like that question.", "{cross}The beans need me.",
        },
        Sorry = new[]
        {
            new Reply("I hurt you, and it was my fault. I'm sorry.", 22, "{sad}...You didn't say 'but'. {thinking}People always say 'but'. {calm}That's something. It's a small something. I'll put it in water."),
            new Reply("I'll dig your whole back garden. Today.", 14, "{surprised}You can't dig your way out of... {thinking}The whole of it? {cross}Mind the rhubarb. {sad}I'm still cross. I'm cross, and I've got a dug garden."),
            new Reply("Let me explain how it happened...", 4, "{cross}I know how it happened. I was THERE. I was one of the people it happened to."),
        },
        Peace = "{sad}{Item}. {cross}You can't just give me {item}, and then it's all right again. {thinking}...I'll look after it. It's not ITS fault.",
        NoPeace = "{sad}{Item}. {cross}You might at least have asked somebody what I like. {sad}You could have asked ME, once.",
        MadeUp = "{thinking}I planted something today. The first thing in ages. {shy}And I noticed that I wasn't angry any more, and I looked for it, and it had just gone. {happy}Hello. {cross}Don't do it again. {happy}Hello!",
        Feels = new[]
        {
            (Feeling.Fond, "{shy}I put you a chair out, by the potting bench. {happy}It's not for anybody else. I've told them that it's broken."),
            (Feeling.Fond, "{happy}Oh! It's you! {surprised}I was just thinking that it might be you. {shy}I think that every time the bell goes."),
            (Feeling.InLove, "{happy}There you are! {laugh}I've told the sweet peas about you, and they've gone up another inch!"),
            (Feeling.InLove, "{shy}I was thinking about you, and I watered the same pot four times. {laugh}It's more of a pond now."),
            (Feeling.InLove, "{happy}Hold still. You've a ladybird on your collar. {calm}That's luck. {shy}Well, I'd got mine already."),
            (Feeling.InLove, "{calm}Do you know, I walked home in the dark last night? On my own? {happy}I hummed. I got the whole way there before I remembered to be frightened."),
            (Feeling.InLove, "{laugh}Hanne says I'm no use to anybody at the moment! {happy}She says I put sugar on the lettuces!"),
            (Feeling.Missing, "{surprised}You're back! {shy}Four carrots ago I said I wouldn't make a fuss. {happy}I'm making a fuss!"),
            (Feeling.Missing, "{sad}It's been days. {shy}I went and talked to the scarecrow again. {happy}He's no good at it any more. I've got used to answers."),
            (Feeling.Worried, "{surprised}You're BLEEDING! {cross}Sit down. Sit! {sad}I've got marigold salve. It's for bruised stems, but a stem's a stem."),
            (Feeling.Worried, "{sad}Look at the state of you. {shy}I can't graft you back together, you know. There's only the one of you. Eat something. Please."),
            (Feeling.Proud, "{surprised}You fought THAT? {happy}I've told everybody who came in! I acted it out, with a pumpkin! {shy}You were the trowel."),
            (Feeling.Proud, "{happy}They're saying it's gone, that horrible great thing. {shy}And I said, yes, that's mine who did that. {laugh}MINE, I said! To the postman!"),
            (Feeling.Jealous, "{thinking}{rival} says that you gave her something nice. {shy}That's good. It's good to be nice to people. {cross}I'm just going to go and prune something."),
            (Feeling.Jealous, "{shy}I'm not jealous. {thinking}The ivy's jealous. {cross}The ivy wants to know why {rival} got a present."),
            (Feeling.Sad, "{sad}Hello. {calm}I'm all right. I'm like the garden in November. Everything's still there, you know. It's only underneath."),
            (Feeling.Sad, "{sad}I took your chair in. It was going to rain. {calm}I expect I'll put it out again. Some time."),
        },
        Hugs = new[]
        {
            "{surprised}Oh! {happy}Mind the seedling in my pocket. {shy}...No, stay. He's hardy.",
            "{happy}You smell of rain and turnips. {laugh}It's my favourite smell! I'd bottle it!",
            "{shy}I can hear your heart. {calm}It's going like a little pump. {happy}Mine too, I expect.",
            "{calm}Grandmother said that plants grow better if you hold them. {happy}I'm going to be eight feet tall.",
        },
        Kisses = new[]
        {
            "{surprised}! {shy}...I've gone the colour of a radish, haven't I? {laugh}I can feel it! All the way down!",
            "{shy}You missed. No, you didn't. {happy}Do it again, and I'll tell you.",
            "{laugh}You've got soil on your lip now! {happy}That's what you get. That's what you get for courting a gardener.",
            "{happy}One for the other side. {shy}Otherwise I'll lean.",
        },
        Walk = "{happy}Now? With you? {laugh}Let me just turn the sign round. BACK SOON. {shy}I've never known what it's for till now.",
        WalkEnd = "{happy}That was lovely. {shy}I've got six kinds of leaf in my pockets, and I'm not telling you which one's from today.",
        WalkLate = "{surprised}Is that the MOON? {shy}I've got to be up with the lettuces. Night-night. {happy}No, I'll manage. There's a light at my door.",
        Waits = "{surprised}In THERE? {shy}I'll... I'll wait here. I'll hold the bag. {sad}Come out again, will you? The same way you went in. With all of you.",
        Strolls = new[]
        {
            ("woods", "{happy}That one's an oak, and she's older than the village. {calm}I always say good morning to her first. She's earned it."),
            ("woods", "{surprised}Stop! {happy}Don't step there. Look! That's a whole forest, that. It's only an inch high, it's just got to get on with it."),
            ("woods", "{shy}I used to stop at the first tree and turn round. {calm}I couldn't have told you what was behind it. {happy}It's more trees! That's all it was!"),
            ("water", "{thinking}Do water lilies know that they're wet? {happy}I lie awake over that sort of thing."),
            ("water", "{calm}Look, there's the two of us, upside down. {laugh}You look better that way up than I do!"),
            ("village", "{shy}Everybody's looking. {thinking}Aldous has walked past that window three times. {happy}Let's go round again!"),
            ("village", "{happy}When I was small I thought that this was all there was. One fountain, and then the edge."),
            ("farm", "{happy}Look at your rows! I'd know them anywhere. {thinking}That one there's sulking. {calm}Talk to it. Not about anything. Just so that it knows."),
            ("farm", "{shy}I keep thinking where I'd put the sweet peas. {surprised}If I lived here. {shy}Which I don't. {happy}By that wall."),
            ("ruin", "{surprised}People LIVED in that? With no window boxes? {sad}No wonder that they turned out the way they did."),
            ("night", "{shy}It's dark. {thinking}I don't mind it so much, on this side of you."),
            ("night", "{calm}The evening primroses are open. They wait all day till nobody's looking. {shy}I've always understood them."),
            ("rain", "{laugh}It's RAINING! Oh, good! {happy}Stand still a minute, and see if we grow!"),
            ("snow", "{calm}They're all under there, you know. Asleep. With their knees up. {happy}Walk softly."),
            ("", "{happy}What's your favourite vegetable? {surprised}No, don't tell me. {thinking}No, do. {shy}It's important."),
            ("", "{shy}Your hand's all rough here. {happy}So's mine, look. The same places. It's the hoe."),
            ("", "{thinking}If we walked on, and didn't stop. Where would we come out? {happy}I never used to want to know that."),
            ("", "{laugh}There's a snail on your boot. He's been there since the gate! {happy}Leave him. He's never been out either."),
        },
        Parting = new[]
        {
            "{sad}...Oh. {shy}I thought that you'd come about the mulch.",
            "{calm}No. It's all right. Some things don't take, and it's nobody's fault. It's not the seed, and it's not the soil. {sad}They just don't.",
            "{shy}Can I keep the chair out, though? {calm}Not for that. Just for sitting.",
        },
        AtHome = (18 * 60, 21 * 60),
        Dawn = "Marigold was here before you woke up. Your beds are watered, and there are small footprints all round them.",
        Evenings = new Evening[]
        {
            new("names", new[]
                {
                    "{happy}Come in, come in! Mind the bean on the third stair, he's in a growing phase. {shy}I've saved the best job till you came.",
                    "{calm}These are the packets for next season. Two hundred of them. And every one's got to have a name, because you can't just plant a stranger.",
                    "{thinking}This one's got a nose. Look. What do you call a marrow with a nose?",
                },
                new[]
                {
                    new Reply("Aldous.", 4, "{surprised}You can't... {laugh}Oh, you CAN! It's got his eyebrows, too! {happy}He's coming to buy one of these! What do I SAY?"),
                    new Reply("Sir Reginald Longbottom.", 5, "{laugh}He'll want a bigger pot! {happy}He'll want a butler!"),
                    new Reply("After you, of course.", 3, "{shy}You want to call a marrow after me? {happy}...That's the nicest thing. {thinking}It IS the nicest thing, isn't it?"),
                },
                "{calm}That's sixty-one done. {laugh}At this rate we'll be finished by the spring after next! {happy}You'd better come back."),
            new("soup", new[]
                {
                    "{shy}I've cooked. {surprised}Don't look like that! It's soup! It's only got things in it that I know personally.",
                    "{thinking}Hanne gave me the recipe. It says 'until done'. {cross}What does that MEAN? How would I know? Nobody's told ME that it's done!",
                    "{shy}So it's either very nearly soup, or it was soup some time ago.",
                },
                new[]
                {
                    new Reply("(Eat all of it.)", 5, "{surprised}All of it? {happy}Even the hard bit? {laugh}That was the spoon rest!"),
                    new Reply("It could do with a bit of salt.", 4, "{surprised}SALT! {laugh}I put salt in the flower pot! {thinking}So what's in... {surprised}Oh, no. Oh, poor soup."),
                    new Reply("Shall we ask Bertha for some bread?", 4, "{laugh}Yes! You run, you're faster! {happy}And don't tell Hanne why. She'll come and look at it."),
                },
                "{happy}I like it when there's two bowls. {shy}One bowl makes a sort of... clink. Two bowls make a noise like a house."),
            new("dark", new[]
                {
                    "{shy}The lamp's gone out. {surprised}I haven't got any oil! {calm}It's all right. I'm all right. You're there, aren't you? Say something.",
                    "{thinking}When I was seven I got shut in the seed cellar. It was only for an hour. {sad}I could hear all the seeds. I know that seeds don't make a noise. I could hear them, though.",
                    "{shy}I've never told anybody what they said. They said, 'Is it time yet?'",
                },
                new[]
                {
                    new Reply("What did you tell them?", 6, "{thinking}...I said, 'Not yet. But I'll stay with you.' {surprised}Oh. {calm}I wasn't the one who was frightened, then. Was I? {happy}I'd forgotten that bit."),
                    new Reply("(Take her hand, and listen.)", 6, "{calm}...{shy}No. They're quiet tonight. {happy}They can tell that there's two of us."),
                    new Reply("I'll fetch a torch.", 3, "{surprised}No! {shy}No. Stay. {calm}I'd sooner have the dark with you in it than a torch without."),
                },
                "{happy}There, look, you can see quite well after a while. That's the window. That's the fern. {laugh}And that's you! I'd know that hat anywhere!"),
            new("book", new[]
                {
                    "{calm}This is Grandmother's book. All the beds she ever planted, for fifty-one years. {thinking}She wasn't one for feelings. Look. 'March the third. Leeks.' That's the day that my mother was born.",
                    "{happy}But if you look at the corners, there are the flowers she pressed. And she only ever pressed one on a good day.",
                    "{shy}There are seven of them. In fifty-one years. {calm}I've been wondering what you'd have to do to get an eighth.",
                },
                new[]
                {
                    new Reply("Start your own book.", 5, "{surprised}Mine? {thinking}What would I put for today? {shy}'Radishes. Fair.' {happy}And a flower in the corner."),
                    new Reply("Which was the first of them?", 5, "{happy}The day she planted the crooked apple tree. {calm}She said to cut it down, later on. {shy}But she never fetched the saw."),
                    new Reply("I bet you were one of the seven.", 6, "{thinking}There's one on the day I was... {surprised}Oh. {sad}Oh, I never looked at the date. {happy}It's a marigold. It's a MARIGOLD!"),
                },
                "{shy}I'll read you the one about the slugs, next time. {laugh}She was so rude about them. She'd got names for them, too."),
            new("map", new[]
                {
                    "{happy}Look what Tobiah brought me! A map of EVERYTHING! It's bigger than the table, so we'll have to do it on the floor.",
                    "{thinking}That's us. That dot. No, that's a crumb. {surprised}THAT'S us! And that's the pass, where we... {happy}And look how much there is on the other side!",
                    "{shy}I've put a pin in all the places where I'd like to see what's growing. {calm}You put one in.",
                },
                new[]
                {
                    new Reply("(Put it in by the sea.)", 5, "{surprised}The sea! {happy}Things grow in that, too! Imagine it, a garden that goes up and down!"),
                    new Reply("(Put it right where we are.)", 6, "{shy}...That's here. That's this floor. {happy}You great soft thing. {laugh}You've pinned my skirt!"),
                    new Reply("(Give her the whole box of pins.)", 4, "{laugh}ALL of them? {happy}I'll be a hundred and four! {thinking}You'd have to carry the sandwiches."),
                },
                "{happy}I'm going to leave it down here. {shy}I'll walk round it, in my socks. For practice."),
            new("frost", new[]
                {
                    "{surprised}Quick, there's going to be a frost! Help me get them in! That's the lemon, and that's the little fig, and this is Philippa, and she BITES!",
                    "{laugh}Look at us! There's nowhere left to sit! {happy}You're in the ferns, and I'm in the herbs. It's like being a slug!",
                    "{calm}Grandmother did this every autumn. She'd sit up all night with them, and keep the stove in. {shy}I asked her once why she didn't just let the weak ones go.",
                },
                new[]
                {
                    new Reply("What did she say?", 6, "{thinking}She said, 'Because I don't know yet which ones they are.' {calm}...{happy}I thought that it was about lemons. For YEARS I thought that it was about lemons."),
                    new Reply("I'll keep the stove in. You sleep.", 5, "{shy}You'll wake me if the fig looks cold? {happy}...You're a good gardener. I'd have said so on the first day, but you'd got your boots on the wrong feet."),
                    new Reply("Philippa has bitten me.", 4, "{laugh}She likes you! She only ever chews people she likes! {happy}Aldous can put his whole hand in, and nothing!"),
                },
                "{calm}Listen to that. That's all of them, breathing. {happy}And that's you."),
        },
        Letters = new[]
        {
            ("marigold_1", "Dear you,\n\nI got as far as Dear and had to go and water something.\n\nThis is what I wanted to say. You came in the daytime. You put a light by my door. You gave flowers to somebody who SELLS flowers, which nobody has ever thought of, not in nine years.\n\nI've been told that I'm slow. I'm not slow. I'm a bulb.\n\nIf you had anything you wanted to ask me, I think I'd hear it better under the crooked apple tree.\n\nMarigold\n\nP.S. Dumpling says hello."),
            ("marigold_2", "Dear you,\n\nI know that I saw you yesterday. I just wanted to write to somebody and have it be you.\n\nI've told the shop. I read it out to them, all the seed trays. Then I went outside and told the wall, and somebody said \"Congratulations\" from the other side of it. It was Bruno.\n\nI woke up at four and I was already smiling. I hadn't even done anything yet.\n\nYour\nMarigold\n\n(I've never written YOUR in front of it before. I did it nine times on another piece of paper first.)"),
            ("marigold_3", "Dear you,\n\nThings I've noticed:\n1. You always shut gates.\n2. You step over ants.\n3. When you think that nobody's there you say sorry to the weeds.\n\nI'm keeping a list. I'm on page two.\n\nYour Marigold\n\nP.S. I've put a seed in with this. I'm not telling you what it is. Grandmother would be furious."),
            ("marigold_4", "Dear you,\n\nI walked to the bend in the road by myself today. Then I walked to the next bend. There was a yellow bird on a post, and there was nobody to show it to, so I looked at it twice as hard, to bring it back for you.\n\nIt was about as big as a pear. It had a black cap on. It looked at me as if I'd come to read the meter.\n\nThat's all. That's the bird. It's yours.\n\nMarigold"),
            ("marigold_5", "Dear you,\n\nA whole season! I looked it up in Grandmother's book: it's how long an onion takes.\n\nI don't mean that you're like an onion. (You are a bit. There's always more of you further in.)\n\nI've pressed a flower. It's the first one that I've ever pressed, for my own book. I've put it in the corner of today.\n\nAlways your\nMarigold"),
        },
    };
}
