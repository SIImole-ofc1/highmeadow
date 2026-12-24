namespace Highmeadow.Core;

public static partial class Courting
{
    // ───────────────────────── Vesna: don't ask, join in ─────────────────────────
    static Courtship Vesna() => new("vesna")
    {
        Manner = "Don't talk about it: join in. Dance when she plays, outrun her, bring back a story worth a song. She couldn't care less what anything costs.",
        Steps = new CourtStep[]
        {
            new("dance", "Dance near her, on three days", 3,
                "{happy}Three days running, you've danced! {laugh}And you haven't got ANY better! {shy}...Don't you dare practise. I'm serious. I wait for that bit with the elbow."),
            new("race", "Race her to the end of the village, and win", 1,
                "{laugh}You BEAT me! {surprised}Nobody beats me! I've got legs like a crane fly! {happy}I had to stop and laugh. {wink}That's what I'm telling people. That I stopped to laugh."),
            new("story", "Come back with a story, twice: from a boss, or out of a castle or a crypt", 2,
                "{happy}That's two of your stories that I've got a tune to now! {thinking}The one with the king's got a verse too many. {laugh}Go and fight something shorter!"),
            new("play", "Play the guitar near her, on two evenings", 2,
                "{shy}I heard where you were going, on that last bit. Before you went there. {thinking}I've played with forty people. You're always waiting for them, or they're always waiting for you. {happy}And then there's that."),
        },
        Asking = new HeartScene("vesna_ask", AskFrom, "The bit before it starts", "By a fire, beside the road", "The merchant's fire",
            "{happy}A question? {laugh}I love questions! {thinking}Hang on. You've gone pale. {shy}It's one of THOSE. {happy}Come on. Not on the square. I know a man with a fire.",
            new[]
            {
                "{happy}He's asleep, look. He always is. I play him something, and he's gone by the second verse. {laugh}It's not a compliment!",
                "{calm}Listen, though. It's stopped. Everybody's stopped talking, and nobody's started playing. {shy}That's my favourite bit. I told you that. That's the bit I'd live in.",
                "{shy}I've got the bow up. I don't know what I'm going to play. {thinking}I think that it depends on you.",
            },
            new[]
            {
                new Reply("Be my girlfriend, and stay for a Thursday.", 9, "{surprised}A THURSDAY! {laugh}You don't ask for much! {shy}...{happy}All of them. You can have all the Thursdays. I wasn't using them for anything."),
                new Reply("(Take the bow out of her hand, and kiss it.)", 9, "{surprised}! {laugh}You've got rosin on your lip! {shy}Oh, now I can't play a note. Look at my hand. {happy}Yes! YES! Wake up, you, this one said... {laugh}What DID you say? You never said anything!"),
                new Reply("Dance with me. Without music.", 10, "{thinking}Without... {shy}There's no... {calm}Oh. {happy}There is, isn't there? {shy}It's just very quiet. Mind my feet. {happy}Yes. The answer's yes, keep going."),
            },
            new[]
            {
                "{laugh}Right! NOW I can play! {happy}Sit there. No, closer, I'll go round you. This one's got no name. It's about four minutes old.",
                "{shy}And you're in it. {wink}You're the wrong note. {happy}The whole thing would be nothing without it.",
            }),
        Taken = new[]
        {
            "{laugh}Oh, that's a good one! {thinking}...You're not joking. {cross}You're going out with {other}!",
            "{cross}I PLAYED for you two! On the square! I did the slow one! {sad}I don't do the slow one for just anybody!",
            "{cross}Do you know what I am? I'm somebody who goes on Thursday. I've never once gone on a Monday, and then said that I didn't! I'm going straight to her. {sad}And I'm not going to dance on the way.",
        },
        Loyal = "{laugh}Right answer! {happy}I'd have had to hit you with the bow! Go on, off you go to {other}! {wink}And dance on the way!",
        Stay = "{happy}YES! Throw your coat anywhere! {surprised}Not on the mice! {laugh}Sit, sit, sit!",
        Cold = new[]
        {
            "{cross}Nothing to see. I'm restringing. {sad}It takes ages. It might take till you're gone.",
            "{cross}I've written a song about you. {sad}It's in a minor key, and it's got your name in it, and Dorran knows the chorus.",
            "{thinking}I went to dance yesterday, and my feet just stood there. {cross}That's you. You did that to my FEET.",
            "{sad}I nearly told you something funny just now. {cross}I remembered in time.",
            "{thinking}I've cut a verse from that song. {calm}It was getting a bit long. {shy}I was running out of rhymes for 'rat'.",
            "{calm}Hm. {thinking}You were tapping your foot. {cross}I saw it. {shy}...It was in time, and all.",
        },
        Refuses = "{cross}(She puts the fiddle under her chin and plays something very loud, and very sad, until you go away.)",
        Short = new[]
        {
            "{cross}La, la, la.", "{sad}Ask {other}. I hear that you two get on.", "{cross}Not in the mood. {sad}I'm ALWAYS in the mood. That's how bad it is.",
            "{thinking}That's a flat one.", "{cross}Mind the fiddle.", "{sad}I had such a good answer to that. Last week.",
        },
        Sorry = new[]
        {
            new Reply("I hurt you, and it was my fault. I'm sorry.", 14, "{sad}...That's a plain sort of tune. {thinking}No twiddles. {calm}I can't find anything wrong with it. {cross}I'm looking, though."),
            new Reply("(Dance. All alone, in front of everybody.)", 22, "{cross}Stop that. {thinking}People are looking. {surprised}You're doing the elbow! {cross}Don't do the ELBOW! {laugh}Oh, that's not... {cross}I'm not laughing. I'm NOT! Go away!"),
            new Reply("You leave everybody on a Thursday anyway!", 2, "{surprised}... {sad}I'd unpacked. {cross}I'd UNPACKED, you great turnip!"),
        },
        Peace = "{cross}I don't want your {item}! {thinking}...Give it here. {cross}I'm taking it, but I'm taking it ANGRILY!",
        NoPeace = "{cross}{Item}?! {sad}That's not even funny. I'd have forgiven you a bit, if it had been funny.",
        MadeUp = "{thinking}I went to play the sad one about you this morning. {surprised}And it came out in major! {cross}I tried it three times! {laugh}It's a POLKA now! {shy}...{happy}Oh, come here, you idiot. {cross}Once. You get that ONCE!",
        Feels = new[]
        {
            (Feeling.Fond, "{happy}There's that walk! {laugh}Da-dum, da-dum, da-DUM, and then you trip over the well. {shy}I've got it all written down."),
            (Feeling.Fond, "{thinking}Funny. I'd stopped playing, and I didn't know why. {happy}And then you came round the corner."),
            (Feeling.InLove, "{laugh}There you are! {happy}Catch! {surprised}I wasn't throwing anything! I was throwing ME!"),
            (Feeling.InLove, "{happy}I woke up, and I knew where I was! {laugh}I didn't even have to look at the ceiling!"),
            (Feeling.InLove, "{shy}I played for an hour, and I didn't notice that there was nobody there. {happy}I'd been playing it to your chimney."),
            (Feeling.InLove, "{happy}Quick, what rhymes with your name? {laugh}I've got one, but it's a vegetable!"),
            (Feeling.InLove, "{calm}You know, I've been on that road for eleven years, looking for the good bit. {happy}It's a fence. It's got you leaning on it."),
            (Feeling.Missing, "{cross}You were gone for DAYS! {shy}So that's what it's like, when somebody goes. {thinking}I've only ever done the other side of it. {happy}I don't care for it!"),
            (Feeling.Missing, "{surprised}You're BACK! {laugh}I've got eleven things to tell you, and a frog! {happy}No, the frog got out. Ten things!"),
            (Feeling.Worried, "{surprised}That's not red paint, is it? {cross}It's NOT a good story if you die in it! Sit down. Sit DOWN, or I'll sing!"),
            (Feeling.Worried, "{sad}Don't you make a joke. That's my job. {shy}Hold on to me. Tighter. {cross}You've got a waltz still owing."),
            (Feeling.Proud, "{happy}I've HEARD! The whole square's heard! {laugh}I've done six verses, and you haven't even drawn your sword yet!"),
            (Feeling.Proud, "{surprised}You did it! {happy}I knew it, I felt it in the E string! {laugh}It snapped! Right in the middle of Aldous's favourite!"),
            (Feeling.Jealous, "{laugh}{rival}'s got a present, I hear! {thinking}From you, I hear! {cross}I'm not bothered. {laugh}I've only broken two strings!"),
            (Feeling.Jealous, "{wink}I met {rival}. She was glowing like a stove. {thinking}I said, 'Who lit you?' {cross}And she TOLD me!"),
            (Feeling.Sad, "{calm}Hello, you. {sad}I'm all right. I'm playing the slow ones. They're good tunes, you know. They just don't get asked for."),
            (Feeling.Sad, "{sad}I looked at my bag this morning. {calm}I didn't pack it. {thinking}I just looked at it."),
        },
        Hugs = new[]
        {
            "{laugh}Off the ground! Pick me up off the... {happy}HA! Now I'll do you! {laugh}One, two... no. No, I won't.",
            "{happy}Your heart's in three-four! {laugh}Did you know that? You're a WALTZ!",
            "{shy}Don't let go first. {calm}I always let go first. {happy}I want to see what happens.",
            "{happy}Mmm! {laugh}You've got hay down your neck. Now I've got hay down MY neck!",
        },
        Kisses = new[]
        {
            "{surprised}! {happy}Encore! {laugh}ENCORE!",
            "{shy}...That's put me right out of my rhythm. {happy}Four, one, two... {laugh}No, it's gone!",
            "{wink}You call that a kiss? {happy}THIS is a... {laugh}Oh, there's Aldous. Good morning, Aldous!",
            "{shy}You did that very quietly. {happy}I heard it all the way down to my boots.",
        },
        Walk = "{happy}Where to? {laugh}No, don't tell me! Let's just see where our feet go! Mine usually go left!",
        WalkEnd = "{happy}What, is that it? {laugh}I'd only just got warm! {shy}I like it that we stop, though. I never used to do that bit.",
        WalkLate = "{happy}Ten o'clock! {thinking}I used to be just getting started at ten o'clock. {shy}Now I want my bed. MY bed. {laugh}Listen to me!",
        Waits = "{surprised}Down THERE? {happy}I'll play you in! {thinking}I'll keep playing, so that you know which way is up. {sad}If I stop, it's only a string. All right? {shy}Hurry.",
        Strolls = new[]
        {
            ("woods", "{happy}Shout something! Go on! {laugh}HELLO! {thinking}...It said it back. It's got better manners than Tobiah."),
            ("woods", "{thinking}You could make a good fiddle out of that one. {surprised}Sorry! {laugh}Sorry, tree! I didn't mean it!"),
            ("water", "{laugh}Last one in's a turnip! {surprised}It's FREEZING! {cross}You never told me that it's freezing!"),
            ("water", "{calm}It's never the same bit of river, is it? {thinking}I always thought that was the good thing about it. {shy}But the bank's nice, too."),
            ("village", "{happy}Good morning! Good MORNING! {laugh}I'm waving at everybody. I want them all to see what I've got here!"),
            ("village", "{thinking}I know all of their names. All of them. {surprised}I've never known ALL of them before. I've never been anywhere for long enough!"),
            ("farm", "{happy}You've got a tune here, did you know that? There's the hens, and the gate, and that thing that goes 'donk'. {laugh}What IS that?"),
            ("farm", "{thinking}So you put it in the ground, and then you STAY there? Till it comes up? {shy}...And what if you'd left? {calm}Who eats it?"),
            ("ruin", "{surprised}What an ECHO that'll have! {thinking}And what a crowd. {laugh}Tough audience! They're all dead!"),
            ("night", "{calm}Shh. {happy}Crickets. They've got just the one note, and look what they do with it."),
            ("night", "{shy}I've slept under this one in eleven places. {happy}It's the same one, you know. I used to think that they were different."),
            ("rain", "{laugh}Run! No, don't run! DANCE! {happy}It's got a beat, listen, it's got a BEAT!"),
            ("snow", "{happy}Look at that. Not one footprint. {laugh}RACE YOU TO SPOIL IT!"),
            ("", "{happy}Do you know any songs? {laugh}Not good ones. I'm full up with good ones."),
            ("", "{thinking}I'm trying to walk like you. {laugh}How do you DO that with the shoulders?"),
            ("", "{shy}People always ask me where I've been. {calm}You always ask me where I'm going to sit. {happy}I like that better."),
            ("", "{happy}I juggled three eggs yesterday! {thinking}I juggled two eggs yesterday. {laugh}I've got one egg."),
            ("", "{wink}Left foot, right foot, left foot... {laugh}See? You're dancing. You've been dancing the whole way."),
        },
        Parting = new[]
        {
            "{surprised}Oh. {laugh}You're doing MY bit! {sad}That's my line, that. I know how it goes.",
            "{calm}It's all right. I've said it in eleven villages, and nobody ever made it easy for me. So I'll make it easy for you. {sad}Off you go. It was a lovely tune.",
            "{shy}I'm not leaving, though. {happy}I want you to know that. {sad}It isn't Thursday. It's just a sad sort of Tuesday.",
        },
        AtHome = (19 * 60, 23 * 60),
        Dawn = "You heard a fiddle in your sleep. All of your animals have been stroked, and one of the hens is wearing a ribbon.",
        Evenings = new Evening[]
        {
            new("chord", new[]
                {
                    "{happy}Give me your hand. No, the left one. That finger goes there. That one there. {laugh}Not THERE, that's my knee!",
                    "{calm}Now you hold it down, and I'll bow. {happy}There! That's a chord! You and me, that is. You can't do that one on your own, you need three hands for it.",
                    "{shy}My grandmother used to play it with my grandfather. Every night, just the one. And then they'd go to bed.",
                },
                new[]
                {
                    new Reply("(Hold it till it's quite gone.)", 6, "{calm}... {shy}... {happy}You can still hear it. You can. It's in the kettle."),
                    new Reply("My finger's gone numb.", 4, "{laugh}That's how you know you're playing! {happy}Let me see. Ah! You've got a groove! {laugh}You're one of us now, you can never go back!"),
                    new Reply("What did they call it?", 5, "{thinking}...'The door.' {surprised}I'd forgotten that! 'Have you shut the door?' he'd say. {shy}And they'd play it. {happy}Oh, I'm so glad that you asked me that!"),
                },
                "{happy}Every time that you come round, then. Just the one. {shy}Then I know that the door's shut."),
            new("cards", new[]
                {
                    "{wink}Do you play cards? {happy}Good! Pavle taught me. It's called the Miller's Thief, and there's just the one rule, and that's that I'm not allowed to tell you.",
                    "{laugh}You've lost! {thinking}You've won. {laugh}No, you've lost! You put down a seven, on a Tuesday!",
                    "{happy}What are we playing for? It's got to be something. It's no good if it isn't something.",
                },
                new[]
                {
                    new Reply("The loser tells a secret.", 6, "{happy}Oh, that's a good one! {surprised}I've lost! {thinking}Right. A secret. {shy}...I could have mended that axle myself. In an afternoon. {happy}I just told everybody that it was a really bad one."),
                    new Reply("The loser does the winner's washing up.", 4, "{laugh}Then I've won! I've definitely won! {happy}There are eleven bowls. Don't look at the bottom one."),
                    new Reply("You've got a card up your sleeve.", 5, "{surprised}How DARE you! {laugh}I've got four! {happy}Look! And one in my boot!"),
                },
                "{happy}Best of ninety-nine? {laugh}We'll be at it till we're old! {shy}...That's the idea."),
            new("mouse", new[]
                {
                    "{calm}Shh! Come in slowly. {happy}Look. Under the bed, in my bag. That's Mrs Pavle. And that's the children. There are seven of them!",
                    "{thinking}I cut up my good scarf for them. The red one. I've had that on in eleven villages. {laugh}It's a mouse's bedroom now!",
                    "{shy}I never had anything that I'd have to get up in the night for. {calm}I get up. They're fine. I just go and look.",
                },
                new[]
                {
                    new Reply("You're a good landlady.", 5, "{laugh}They're months behind with the rent! {happy}I get paid in droppings! {shy}...It's nice, though. Isn't it? A house with somebody in it."),
                    new Reply("(Push a crumb of cake over to them.)", 5, "{surprised}She took it! Out of your HAND! {happy}She's never done that! {cross}She BIT me! {laugh}I've got a mouse that prefers you!"),
                    new Reply("What if you want to travel some day?", 6, "{thinking}Then I'll buy another bag. {calm}And I'll put it down next to that one when I'm back. {happy}BACK! {laugh}Did you hear that? I said 'back'!"),
                },
                "{calm}The little one there's asleep on my programme from the opera in the capital. {happy}Best review I've ever had."),
            new("story", new[]
                {
                    "{happy}Feet up, lamp down! I'll tell you one. {thinking}It's a true one. {wink}I was there for some of it.",
                    "{calm}There was a girl who could never stay till the end. She'd heard the first half of every story there is. She always had to be off before anybody found out who did it.",
                    "{thinking}And one night she came to a house. And there was somebody there with a light on, and they said... {shy}I haven't got that bit yet. What did they say?",
                },
                new[]
                {
                    new Reply("'Sit down. It's just getting good.'", 6, "{shy}... {happy}And she sat down. {calm}And she never found out who did it, because they'd both fallen asleep. {laugh}THE END!"),
                    new Reply("'You've got mud on your boots.'", 5, "{laugh}They DID! That's just what they said! {happy}And she'd walked over eleven carpets in eleven villages, and nobody'd ever minded before! {shy}Nobody'd ever had a carpet that they wanted to keep her on."),
                    new Reply("'How does the first half go?'", 6, "{surprised}Oh! {thinking}Oh, that's clever. Because nobody had ever asked HER one. {happy}So she had to stay till she'd told it. {laugh}All of them! There were HUNDREDS!"),
                },
                "{shy}It's quite a good one, that. {happy}I'll have to find out how it goes on."),
            new("steps", new[]
                {
                    "{happy}Push the table back! Tonight you learn the Kolo! {laugh}You need eleven people for it, but we'll go round fast!",
                    "{happy}Hop, step, hop, and CLAP! {laugh}That was the bowl! Never mind! Hop, step, and round, and round, and ROUND...",
                    "{shy}...Oh. {laugh}I'm giddy! {calm}Hold on to me. No. {happy}The room's still going. Don't let go till it's stopped.",
                },
                new[]
                {
                    new Reply("(Don't let go.)", 6, "{calm}... {shy}It stopped a while ago. {happy}I wasn't going to say."),
                    new Reply("Again! Faster!", 5, "{laugh}You're MAD! {happy}That's what I LIKE about you! HOP! STEP! {surprised}Not the lamp!"),
                    new Reply("(Hop. Step. Fall over the chair.)", 5, "{laugh}That's NEW! {happy}That's going in! 'Hop, step, chair!' They'll be doing it all along the coast by summer!"),
                },
                "{happy}The man downstairs has banged on the ceiling! {thinking}There isn't a man downstairs. {laugh}There isn't a DOWNSTAIRS!"),
            new("quiet", new[]
                {
                    "{thinking}I want to try something. {shy}I want to try sitting here, and not saying anything, and not playing anything. {calm}Ilse says that it's nice.",
                    "{calm}... {thinking}... {surprised}How long was that? {laugh}Is that ALL?",
                    "{shy}I think that I'm afraid of it, a bit. When it's quiet you can hear what you want.",
                },
                new[]
                {
                    new Reply("And what do you want?", 7, "{shy}... {calm}A hook. {happy}By the door. With my coat on it. {laugh}That's it! That's the whole thing! Eleven years on the road, and I want a HOOK!"),
                    new Reply("(Take her hand, and try again.)", 6, "{calm}... {shy}... {calm}... {happy}Oh. {shy}There's somebody ELSE in it. That's what I'd been doing wrong."),
                    new Reply("That was eleven seconds.", 5, "{laugh}That's my RECORD! {happy}Write it down! Put the date on it!"),
                },
                "{calm}That's enough of that. {happy}I liked it. {laugh}WHERE'S MY FIDDLE?"),
        },
        Letters = new[]
        {
            ("vesna_1", "YOU!\n\nI'm no good at letters so I've drawn it. That's you (the one with the elbow). That's me. That's the fountain. That's a dog.\n\nYou danced, and you raced me, and you came back with straw in your hair and told me a story with the sword still in your hand, and then you picked up that guitar as if it might bite you, and you PLAYED it.\n\nDo you know how long I've been doing all that on my own?\n\nI've got a feeling that you're going to ask me something. Ask me! ASK ME! I'll be on the square, pretending to tune.\n\nVesna"),
            ("vesna_2", "MY LOVE (ha! I've always wanted to write that at the top of something)\n\nI tried to write you a song and it turned into eleven songs. They're all the same song. It goes up at the end.\n\nI played it on the square and Hanne cried into the rolls. They were very good rolls. She says they're going to be on the board from now on, \"Vesna rolls, slightly salty\".\n\nYours, yours, yours, da capo,\nVESNA"),
            ("vesna_3", "My love,\n\nI've counted up. I've left eleven villages, and I never wrote to one of them. I always thought: they've got the tune, haven't they? What do they want with a letter?\n\nAnd you only live up the road, and I've got ink on my chin.\n\nThere's nothing in this letter. I just like it that it's going to be in your pocket.\n\nVESNA"),
            ("vesna_4", "My love!\n\nPavle writes that they had two bears and a flood and that the new fiddler plays everything too fast. He says: \"Are you not bored?\"\n\nI read it, and I looked out of the window, and you were chasing a hen. You'd got your hat in one hand and you were TALKING to it. The hen won.\n\nI wrote back: \"No.\"\n\nVESNA"),
            ("vesna_5", "My love,\n\nA SEASON! That's thirteen Thursdays or something, I've stopped counting, that's the point!\n\nI've got a hook now. Dorran made it. I said, what do I owe you, and he said, put your coat on it. So I did. And we both stood there and looked at it, a coat on a hook. He had something in his eye. It was a spark, he says.\n\nCome and see it. It's just a coat. Come and SEE it.\n\nAlways, and I mean it, I looked the word up,\nVESNA"),
        },
    };

    /// <summary>Everybody the farmer can fall in love with.</summary>
    public static readonly Courtship[] All = { Marigold(), Hanne(), Ilse(), Vesna() };
}
