namespace Highmeadow.Core;

public static partial class Courting
{
    // ───────────────────────── Ilse: after dark, and without a word ─────────────────────────
    static Courtship Ilse() => new("ilse")
    {
        Manner = "After dark, and quietly. She's not used to company: keep her some, hold your tongue now and then, and don't heap presents on her. More than one a week is too much.",
        Steps = new CourtStep[]
        {
            new("night", "Find her after dark, on four nights", 4,
                "{thinking}That's four nights. I thought that the first one was a coincidence. {calm}Two's a pattern. Four's an orbit. {shy}...I looked it up."),
            new("quiet", "Keep her company and say nothing, on three nights", 3,
                "{calm}...{happy}You're good at that. {shy}Most people get as far as eleven seconds. Then they tell me about their knees."),
            new("crystal", "Bring her a crystal, for a lens", 1,
                "{surprised}I've ground it. The crystal. It took me six nights. {happy}You can see the rings of the big one with it. {shy}I wrote down who it was from. In the log. Under 'Instruments'."),
            new("lamps", "Go round with her at dusk, and see five lamps lit", 5,
                "{calm}Five. It goes faster with two. {thinking}No. It takes exactly as long. {shy}It just doesn't seem to."),
        },
        Asking = new HeartScene("ilse_ask", AskFrom, "The morning star", "Before sunrise, down by the water", "Early bite",
            "{shy}You want to ask me something. {thinking}I can tell, you've breathed in twice. {calm}Not in the street. Come with me when I put the lamps out. There's a place by the water.",
            new[]
            {
                "{calm}That's the last one out. {thinking}This is the bit that nobody sees. Everybody's either still asleep, or already asleep.",
                "{happy}There's one left, look. Over the hill. That's not a star at all, it's another world. {calm}It's the first to come, and it's the last to go, and it's been the same one all along. People gave it two names. They didn't know.",
                "{shy}I've written down some answers. On a card. For whatever it is that you want to ask. {surprised}I've left the card at home.",
            },
            new[]
            {
                new Reply("(Say nothing. Hold out your hand.)", 10, "{shy}... {calm}... {happy}... {shy}Yes. {surprised}That was on the card!"),
                new Reply("Will you go out with me, Ilse?", 8, "{thinking}Out. {calm}I go out every night. {surprised}Oh. Oh, you mean... {shy}Yes. That as well. {happy}Yes."),
                new Reply("I'd like to be the last to go, too.", 9, "{surprised}... {shy}Say that again. No. Don't. I've got it. {happy}I'm going to have it for quite a long time. {calm}Yes. Stay till it's light. Then stay."),
            },
            new[]
            {
                "{happy}The sun's coming up. {thinking}I always go in when the sun comes up. {shy}I don't think I will.",
                "{calm}You've got a lamp's worth of soot on your sleeve. {happy}That's me. I did that. Leave it on.",
            }),
        Taken = new[]
        {
            "{calm}You're going out with {other}. {thinking}I light the lamp by her window. I see who walks past it.",
            "{sad}I thought, that's nice, she's happy. I thought, I'll leave that one burning a bit longer. For the two of you.",
            "{calm}I'll tell her. I'll only need the one sentence. {sad}I've been practising those. {cross}I just didn't think that it was for this.",
        },
        Loyal = "{calm}I know. {thinking}I only wondered whether you did. {happy}Say hello to {other}.",
        Stay = "{shy}You'd like to stay? {thinking}It's clear until late. {happy}Then I'll clear the other chair. It's got Mars on it.",
        Cold = new[]
        {
            "{calm}...{sad}No.",
            "{thinking}I've moved my chair. {sad}You can see your place from the old spot. So I've moved it.",
            "{sad}It's cloudy. {calm}It isn't, I know. I've just not looked up.",
            "{thinking}Do you know what you do when a glass has a crack in it? {calm}You put it in a drawer. You don't throw it away. You just don't look through it.",
            "{calm}Evening. {thinking}That's all I'd got ready.",
            "{thinking}I lit your lamp last night. {surprised}It was a mistake. {calm}...I didn't put it out again, though.",
        },
        Refuses = "{sad}... {calm}(She goes on polishing the glass. It's already clean.)",
        Short = new[]
        {
            "{calm}Possibly.", "{thinking}...", "{sad}{other} talks more than I do. Ask {other}.", "{calm}I don't think I want to say.",
            "{sad}It's late.", "{thinking}I had an answer to that. It was a nice one. I've put it away.",
        },
        Sorry = new[]
        {
            new Reply("I hurt you, and it was my fault. I'm sorry.", 16, "{thinking}That's ten words. {calm}You counted them. No, you didn't. {sad}...I did."),
            new Reply("(Say nothing. Just stay there.)", 22, "{sad}... {thinking}... {calm}... {shy}You could at least have brought a blanket."),
            new Reply("I can explain! You see, it all started when...", 3, "{cross}Please don't. {sad}You've used up all of your words. You used them up on both of us."),
        },
        Peace = "{thinking}{Item}. {sad}...You remembered that I like it. {calm}I don't know if that makes it better or worse. {shy}Leave it on the step.",
        NoPeace = "{calm}No. {sad}Thank you. No.",
        MadeUp = "{calm}Light takes a while. {thinking}You see something go out, and it went out a long time ago. And then you see it come on again. {shy}...It's come on again. {happy}I thought that you ought to know.",
        Feels = new[]
        {
            (Feeling.Fond, "{shy}I knew that it was you. {calm}You're the only one who stops where the light stops, and looks up."),
            (Feeling.Fond, "{calm}I made too much cocoa. {thinking}I've made too much cocoa since autumn. {shy}You'd think I'd have noticed."),
            (Feeling.InLove, "{happy}Evening. {shy}I had a sentence ready, and now you've come round the corner, and it's gone."),
            (Feeling.InLove, "{calm}I've drawn you on the map. {thinking}Not to scale. {happy}You came out rather large."),
            (Feeling.InLove, "{shy}I smiled at Aldous today. He asked me what was wrong. {laugh}He went and fetched Hanne!"),
            (Feeling.InLove, "{calm}Fourteen lamps. {happy}And you."),
            (Feeling.InLove, "{thinking}I used to like it that nobody was waiting for me. {calm}I'd have told you that it was freedom. {happy}It was only quiet."),
            (Feeling.Missing, "{calm}Four nights. {thinking}I didn't count. {shy}I had nothing else to count, it was cloudy."),
            (Feeling.Missing, "{shy}There you are. {calm}I kept the last lamp in till it was light. The last few nights. {happy}In case somebody was still on the road."),
            (Feeling.Worried, "{surprised}You're hurt. {calm}Don't talk. Lean on the ladder. No. {shy}Lean on me."),
            (Feeling.Worried, "{sad}I could see you coming. You weren't walking straight. {thinking}I counted your steps. I got to eighty before I remembered to breathe."),
            (Feeling.Proud, "{thinking}I watched, from the hill. Through the big glass. {surprised}I dropped it twice. {happy}You were very small, and it was very big, and then it was the other way round."),
            (Feeling.Proud, "{calm}I put it in the log. The date, the weather, and what you did. {shy}Then I underlined it. {thinking}I don't underline."),
            (Feeling.Jealous, "{thinking}{rival} was carrying something this morning. As if it were made of glass. {calm}I expect that it was from you. {shy}I only mention it because it's dark, and I say things in the dark."),
            (Feeling.Jealous, "{calm}Somebody gave {rival} a present. {thinking}I noticed that I noticed. {shy}It's a new one, that. I'll have to look it up."),
            (Feeling.Sad, "{calm}Hello. {sad}It's all right. The sky's still there. It's just gone back to being a long way off."),
            (Feeling.Sad, "{thinking}It's quieter than it was. {sad}I used to like it."),
        },
        Hugs = new[]
        {
            "{surprised}...Oh. {shy}Where do my arms go? {calm}...There. They go there.",
            "{calm}... {happy}...",
            "{shy}You're warm. {thinking}About as warm as a lamp glass, ten minutes after. {happy}That's the best ten minutes.",
            "{shy}I'm counting. {thinking}I don't know what I'm counting. {happy}It's going up.",
        },
        Kisses = new[]
        {
            "{surprised}... {shy}I've forgotten what day it is. {thinking}I've forgotten what a day is.",
            "{shy}You've got soot on you now. {happy}Everybody'll know. {calm}Good.",
            "{thinking}That's never happened to me on a ladder before. {shy}Hold it steady. {happy}Again.",
            "{happy}... {shy}That one twinkled.",
        },
        Walk = "{thinking}A walk. Without a ladder. {shy}What do I do with my hands? {happy}...Oh. That.",
        WalkEnd = "{calm}That's far enough. {happy}Any further, and we'd be coming back from the other side.",
        WalkLate = "{calm}It's ten. I've got the rest of them to see to. {shy}You could look out of your window in a while. {happy}The one that moves is me.",
        Waits = "{calm}I'll hold the lantern here. Where you can see it from the stairs. {thinking}If you can't see it, you've gone too far. {sad}Come back before it needs oil.",
        Strolls = new[]
        {
            ("woods", "{calm}Listen. {thinking}... {happy}That was an owl. She says it once if she's seen you. She says it twice if she minds."),
            ("woods", "{thinking}You can't see the sky from in here. {calm}I used to hold my breath till I was through. {happy}I forgot to, this time."),
            ("water", "{calm}There are twice as many of them, over water. {happy}I always start with the ones that are nearer."),
            ("water", "{thinking}You could hear it all night, at home. The sea. {calm}I couldn't sleep when I came here. It was so quiet, I thought that something had stopped."),
            ("village", "{calm}That one there flickers, when there's rain coming. {shy}I never told Dorran. He'd fix it."),
            ("village", "{thinking}It looks different in the daytime. {surprised}That door's GREEN?"),
            ("farm", "{shy}I can see this from the hill. {calm}There's a window that goes out last. I used to wonder who that was."),
            ("farm", "{calm}You ought to leave that bit dark. Over there, behind the barn. {happy}It's the best sky you've got."),
            ("ruin", "{thinking}Somebody lit a lamp in there, once, every evening. And went up to look if anybody was coming. {sad}And one evening he didn't."),
            ("night", "{happy}That's the Plough. That's the Dragon's tail. {thinking}And that's a very small one, that nobody's named. {shy}I have. {calm}I'm not going to tell you. You'd be unbearable."),
            ("night", "{calm}Don't look straight at it. Look a bit to the side. {shy}You see faint things better that way. {happy}It's how I looked at you for a year."),
            ("night", "{surprised}There! {happy}Did you see it? {thinking}You're supposed to wish. {shy}I couldn't think of anything that I hadn't got."),
            ("rain", "{calm}The lamps have got rings round them, when it rains. {happy}I think that's what music looks like."),
            ("snow", "{happy}It never gets really dark, when there's snow. {calm}The ground keeps a bit back."),
            ("", "{thinking}Do you mind that I don't say much? {shy}I'm saying quite a lot. It's just not very loud."),
            ("", "{shy}We're in step. {thinking}I've tried getting out of it. {happy}It doesn't work."),
            ("", "{calm}My father would like you. He'd not say so. {happy}He'd show you the pump."),
            ("", "{thinking}I had three things to tell you today. {calm}The first was about a moth. {shy}The other two were also about the moth."),
        },
        Parting = new[]
        {
            "{calm}... {thinking}I saw it coming. You can, if you look at the same thing every night. It gets a little further off.",
            "{sad}It doesn't mean that it wasn't there. {calm}It was the brightest thing in the sky, for a while. I've got it written down.",
            "{shy}I'll still light the one at the end of the road. {calm}It was never just for you. {sad}...It was mostly for you.",
        },
        AtHome = (14 * 60, 18 * 60),
        Dawn = "There's a flask of cocoa on your step, still hot, and a footprint with soot in it. Ilse went by with her ladder.",
        Evenings = new Evening[]
        {
            new("lens", new[]
                {
                    "{calm}Don't move. {thinking}Don't breathe out, either. This is the last bit, and there's a speck on it, and it's yours.",
                    "{happy}There. Look through. No, close the other eye. {laugh}The OTHER other eye!",
                    "{calm}It's upside down, I know. They all are. It isn't the glass that puts it right, it's you. {shy}I've always thought that was good of people.",
                },
                new[]
                {
                    new Reply("I can see you in it.", 6, "{surprised}You're looking through the wrong end. {shy}...What do I look like? {calm}Small, I expect. {happy}Oh. No, tell me that again."),
                    new Reply("I can see a spoon.", 4, "{laugh}That's the spoon! {happy}That's eleven nights' work, and you've found the spoon! {calm}It's a very clear spoon, though."),
                    new Reply("(Breathe out, very slowly.)", 5, "{calm}...{happy}You held it the whole time. {shy}I'd forgotten that I'd told you to. You've gone blue."),
                },
                "{calm}I'll give it another night. {happy}They're never finished. You just decide to stop, and look at something."),
            new("cocoa", new[]
                {
                    "{shy}I've got two cups now. {thinking}I went and bought one. {calm}Tobiah asked if I was expecting somebody, and I said, 'It's a spare.' And he said, 'For what?'",
                    "{calm}I didn't know that that was a question. {thinking}I've been thinking about it since Tuesday.",
                    "{shy}...It's got a handle on the left. I noticed that you're always holding something in the other one.",
                },
                new[]
                {
                    new Reply("What did you tell Tobiah?", 5, "{thinking}I said, 'For when I'm not on my own.' {shy}And he didn't make a joke. {surprised}TOBIAH didn't!"),
                    new Reply("It's the best cup in the valley.", 4, "{calm}It cost eight gold. It's got a sheep on it. {happy}...Yes. It is, isn't it?"),
                    new Reply("(Clink it against hers.)", 5, "{surprised}What's that for? {shy}...{happy}Oh, I like that. Do it again. It's like a very small bell."),
                },
                "{calm}You needn't wash it. {shy}I'll do it. I like seeing two on the shelf."),
            new("letter", new[]
                {
                    "{thinking}I've got another one to write. To my father. He's sent me four pages about a gull.",
                    "{calm}I'm up to 'Dear Father, it's dry here.' {sad}I don't know what people put next. What do people put?",
                    "{shy}I thought that I might tell him about you. {thinking}But then I'd have to say what you are.",
                },
                new[]
                {
                    new Reply("What am I?", 6, "{thinking}... {shy}'Somebody who holds the ladder.' {calm}He'll know what that means. {happy}He'll have to sit down."),
                    new Reply("Ask after the gull.", 5, "{surprised}Ask him a question? {thinking}Then he'd have to answer it. And then I'd... {happy}Oh. That's how it WORKS."),
                    new Reply("Tell him that I'm tall and brave.", 4, "{laugh}He'll want to know if you can row! {calm}...Can you row? {shy}I'll put that you're learning."),
                },
                "{happy}That's a page and a half! {shy}There's a blot, there. That's where you made me laugh. I've drawn an arrow to it, and written your name."),
            new("fog", new[]
                {
                    "{calm}You won't see anything tonight. It's thick as wool out there. {happy}Come in and listen, then.",
                    "{thinking}When it was like this at home, my father used to sound the horn. All night, every two minutes. I could do my sums by it.",
                    "{shy}I was in bed, and I'd think, there's somebody out there who doesn't know where they are. And they're hearing that. And they're thinking, there's a house.",
                },
                new[]
                {
                    new Reply("Were you ever the one out there?", 6, "{sad}...Nine years. {calm}Yes. I didn't think of it like that. {shy}And I'd stopped listening for it. {happy}And then somebody asked if they could hold my ladder."),
                    new Reply("(Make a noise like a foghorn.)", 5, "{surprised}! {laugh}That's... that's EXACTLY it! {happy}Do it again! {laugh}Oh, the dog's answered!"),
                    new Reply("Put the lamp in the window.", 5, "{calm}It's in the window. {happy}It's always in the window. {shy}Look how far it goes. That's nearly to your gate."),
                },
                "{calm}It'll lift by morning. {shy}You could wait for that. {thinking}...I meant that you could wait and look at it. {happy}No. I meant the first thing."),
            new("chart", new[]
                {
                    "{happy}I've got something to show you. Hold that end. {calm}It's my chart. I started it when I was twelve. That's nineteen years, and there's just that corner left.",
                    "{thinking}I've been leaving it. It's not that I can't see that bit. It's that I don't know what you do on the night after.",
                    "{shy}You could do one. With the thin brush. I've never let anybody. {cross}Not a BIG one.",
                },
                new[]
                {
                    new Reply("(Paint one very small star.)", 6, "{calm}...{shy}That's crooked. {thinking}It's a hair's breadth off to the left. {happy}No, leave it. Leave it! It's the only one on there that I didn't have to look for."),
                    new Reply("On the night after, you start another.", 6, "{thinking}Another sky? {surprised}There's the one from the south. {calm}You can't see that from here. You'd have to go. {shy}You'd have to have somebody to carry the ink."),
                    new Reply("I'd only spill something on it.", 3, "{calm}I did, when I was fourteen. Look. That's not a nebula. {laugh}That's fish soup!"),
                },
                "{calm}I'll leave it up tonight. {happy}I want to look at it with that one in it."),
            new("sleep", new[]
                {
                    "{shy}I've only just got up. {thinking}I know that it's four in the afternoon. {calm}That's my breakfast. That's my hair.",
                    "{thinking}People think it's sad, sleeping when everybody else is up. They say, 'Don't you miss things?'",
                    "{calm}I get all the ends. Everybody going in, and the doors, and the last voice, and then a window, and then no window. {happy}Somebody's got to be there for the ends.",
                },
                new[]
                {
                    new Reply("And who's there for yours?", 7, "{surprised}... {calm}Nobody's asked me that. {shy}Dawn, I suppose. {happy}And now somebody with straw on their coat, who gets up as I go to bed. We overlap by about an hour. {shy}I live for that hour, a bit."),
                    new Reply("(Pour her some more tea.)", 5, "{calm}...{happy}Thank you. {shy}You didn't say anything about the hair."),
                    new Reply("I like your hair like that.", 5, "{surprised}It's got a pencil in it! {thinking}...Two. {happy}I was looking for that one."),
                },
                "{calm}I'd better go and start. {happy}It'll be dark soon. {shy}I used to say that as if it were good news. It's still good news. It's just got competition."),
        },
        Letters = new[]
        {
            ("ilse_1", "I've started this nine times.\n\nYou came at night. Four times, and then I stopped writing it down.\n\nYou can be quiet. I didn't know that people could be quiet AT somebody. In a friendly way.\n\nThe crystal has turned into a very good lens. Everything I look at goes through it now. So everything I look at goes through you, a bit. That's just how it works, I'm not being poetic.\n\nIf there's something that you'd like to say, I'm in after dark. I'm in all night. I'm the one with the light.\n\nIlse"),
            ("ilse_2", "This is to say that I got home all right.\n\nIt's only four hundred steps, so you'll have thought so. But nobody was ever waiting to hear, and I wanted to see what it's like to send it.\n\nIt's nice.\n\nI lay down, and I didn't sleep, and I wasn't even looking at anything.\n\nYour Ilse\n\n(That word took the longest.)"),
            ("ilse_3", "Observations.\n\nMonday. Clear. Saw you at 9.14 pm, by the well. Magnitude: bright.\nTuesday. Cloud. Saw you all the same.\nWednesday. Clear. You waved with a hoe.\nThursday. You weren't there. Nothing to report.\nFriday. Rain. You brought me a hat. It was your hat.\n\nConclusion: more observations are needed. It may take years.\n\nYour Ilse"),
            ("ilse_4", "My father has written back.\n\nHe says: 'Can they row?' He says: 'Bring them in the summer, when the steps are dry.' He says: 'I have painted the railing.'\n\nHe hasn't painted that railing in nineteen years.\n\nI've read it to the lamp by the smithy. I hadn't anybody else up.\n\nYour Ilse"),
            ("ilse_5", "It's been a season. The whole sky has moved round by a quarter. That's what it does, it isn't anything to do with us.\n\nBut I was standing in the same place as the first night, looking up at the same time, and it was all different, everything had moved on. And then I looked down, and there you were, holding the ladder, just where you'd been.\n\nI've been navigating by the wrong things.\n\nAlways your\nIlse"),
        },
    };
}
