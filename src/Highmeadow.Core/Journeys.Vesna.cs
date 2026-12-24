namespace Highmeadow.Core;

public static partial class Journeys
{
    // ───────────────────────── Vesna, who has been everywhere, but never with a return ticket ─────────────────────────
    static Travels Vesna() => new("vesna")
    {
        Dream = "Wherever there's music, or ought to be.",
        Where = new[]
        {
            "{surprised}Is it Thursday? {laugh}I don't CARE if it's Thursday! {happy}Fiddle, boots, you! I'm packed! Where to?",
            "{happy}YES! {thinking}Who feeds the mice? {laugh}I'll leave them the cheese and a note! Where are we going?",
            "{shy}You know what I like about this? {happy}I'm going away, and I'm coming BACK! I've never done the second half before! Where to?",
        },
        Again = "{laugh}We've done them ALL! I've got eleven songs, and I've worn out a heel! {happy}Encore! Which one?",
        TooLate = "{laugh}Now? They'll be stacking the chairs by the time that we get there! {happy}Come before three, and bring your dancing feet!",
        TooSoon = "{surprised}Again? {laugh}I can't feel my FEET yet! {happy}Ask me {days}, I'll have found them!",
        Another = "{happy}All right! {wink}But I'm sleeping in my boots, in case you change your mind.",
        Far = "{laugh}It's {season} here! {happy}So what? I've been round the back of the world, and it's the other way about there! They have their snowmen in July!",
        Trips = new Trip[]
        {
            new("harbour", "Fireworks over the harbour", "On the last night of the regatta", Su,
                "{happy}They set fire to the whole SKY! On purpose! And they've got a band! {laugh}The band can't hear itself, it's wonderful!",
                new[]
                {
                    "{happy}Wait for it... wait for it... {surprised}OH! {laugh}Did you feel that? That was in my TEETH!",
                    "{thinking}It's the gap that I like. It goes up, and everybody's stopped breathing, and it hasn't happened yet. {shy}A thousand people, all with their mouths open.",
                    "{happy}And then they all say the same word! {laugh}'Oooh!' It's the only song that everybody knows!",
                },
                new[]
                {
                    new Reply("OOOOH!", 6, "{laugh}Louder! OOOOH! {happy}You've got the whole pier going! Listen to them! You're the CONDUCTOR!"),
                    new Reply("(Look at the light on her face.)", 6, "{happy}Green! Did you see the green one? {thinking}You didn't. {shy}You're not even... {calm}...What colour am I now?"),
                    new Reply("Could you play that?", 4, "{thinking}Whee... {happy}...and then nothing... and then all four strings at once! {laugh}I'd need a new bow every night! Let's do it!"),
                },
                new[] { "{happy}They throw sweets off the big ship at the end! {laugh}I caught these in my hat! And one in my eye!" }, "sugar_candy", 5),
            new("beachfire", "A fire on the beach", "Where the road stops, at sundown", SpSu,
                "{calm}You light one, and you sit down. {happy}And you wait. In half an hour there'll be ten people, and one of them's got a drum. {wink}It's never failed me.",
                new[]
                {
                    "{happy}What did I say? A drum! And a man with a pot, and two sisters who know all the words to everything!",
                    "{calm}I used to do this in every place that I came to. The first night. {thinking}So that I'd know somebody. And I'd go before they'd found out that I don't know how to stay.",
                    "{shy}They always asked, 'Who are you with?' And I'd say, 'With the fiddle.' {thinking}The sisters have just asked me.",
                },
                new[]
                {
                    new Reply("What did you say?", 6, "{shy}I pointed. {happy}With the bow! At you! {laugh}They said, 'Can that one play?' And I said, 'Badly!' And everybody cheered!"),
                    new Reply("(Pick up the guitar.)", 6, "{surprised}You're going to... {happy}Give me an A! {laugh}That's not an A! {happy}It doesn't matter! Go on! I'll meet you wherever that was!"),
                    new Reply("You know how to stay now.", 5, "{thinking}...I do. {calm}It's not that hard. You just don't go. {laugh}Nobody ever TOLD me!"),
                },
                new[] { "{happy}The man with the pot says that we've got to take some! {laugh}He says that nobody's ever sung 'The Drowned Cook' that cheerfully!" }, "grilled_fish", 4),
            new("bigwheel", "The big wheel", "At the fair, with all the lamps on", Mild,
                "{happy}It goes round, and it goes up, and it STOPS at the top! {wink}You've got to know the man. {laugh}I know the man!",
                new[]
                {
                    "{surprised}We've stopped. {laugh}We've stopped at the top! I gave him a bun!",
                    "{happy}You can see the tent, and the sausage man, and look, there's somebody being sick behind the swans! {calm}I had a caravan down there. That's where it stood, for one whole summer.",
                    "{thinking}I never came up. All summer. I used to say that it was the money. {shy}You're not supposed to go up on your own. It says so. There's a sign.",
                },
                new[]
                {
                    new Reply("There's no sign.", 6, "{thinking}No. {shy}There isn't. {happy}...I just didn't want to get to the top, and have nobody to say 'Look!' to. {surprised}LOOK! That's the sea!"),
                    new Reply("(Kiss her, while it's stopped.)", 6, "{surprised}! {laugh}You made it swing! {shy}...Do you think that he'd like another bun?"),
                    new Reply("Don't rock it.", 4, "{wink}Like this? {laugh}Or like THIS? {happy}You've gone the colour of the ghost train! All right, all right, I'm sitting. I'm holding your hand. Look, both hands!"),
                },
                new[] { "{happy}I won it on the hoops! {laugh}It's the kind that pulls your teeth out! Have it all!" }, "toffee", 4),
            new("theatre", "First night at the theatre", "In a box, just before the lights go down", FaWi,
                "{surprised}In the SEATS? {thinking}I've only ever seen it from the back. It's mostly ropes. {happy}What's it look like from the front?",
                new[]
                {
                    "{shy}Red velvet. {thinking}I've got a dress on, and I've got gloves on, and I don't know where to put my elbows. I keep listening for my cue.",
                    "{happy}See that moon? That's a man called Pim, with a lantern, up a ladder. He'll be dying for a sneeze.",
                    "{calm}From behind, you see that it's all paint. You see the glue. {shy}I thought that if I sat out here, I'd know it, and it wouldn't work on me. {sad}...She's only just come in, and I'm crying.",
                },
                new[]
                {
                    new Reply("(Give her your handkerchief.)", 5, "{shy}Thanks. {happy}It's got jam on it. {laugh}That's the best thing that anybody's ever done in a box!"),
                    new Reply("It's real if you cry.", 6, "{surprised}...Pavle used to say that! {thinking}He said, 'The tears are the only thing in here that isn't painted.' {happy}I thought that he meant the ONIONS!"),
                    new Reply("Bravo, Pim!", 6, "{laugh}You can't shout THAT! {surprised}...The moon's WAVING! {happy}Oh, he'll live on that for ten years! BRAVO, PIM!"),
                },
                new[] { "{happy}We went round the back, and they all KNEW me! {laugh}Pim's given us the curtain from the second act. He says it was always a bit long." }, "banner", 2),
            new("dolphins", "Dolphins", "Under full sail, with a following wind", SpSu,
                "{happy}A real ship! With SAILS! {thinking}I play for the passage. If I stop, I've got to scrub. {laugh}So I don't stop!",
                new[]
                {
                    "{surprised}They're racing us! {happy}Look at him! He's looking back! He's LAUGHING at us!",
                    "{happy}Watch this. I play fast... and there they go! I play slow... {surprised}They've come up to see what's wrong! {laugh}I've got an audience! In the SEA!",
                    "{thinking}Nobody's making them. They've got the whole ocean, and there's nothing in it for them. {shy}They just can't see somebody going along without going along, too.",
                },
                new[]
                {
                    new Reply("That's you.", 6, "{surprised}ME? {thinking}...I can't see somebody going along. {laugh}Without... {shy}Oh. That's the nicest thing that anybody's called me. A fish!"),
                    new Reply("Race you to the front of the ship!", 6, "{happy}GO! {laugh}Mind the rope! Mind the captain! {surprised}SORRY, CAPTAIN! {happy}I won! I WON! ...What do you mean, we're all going the same speed?"),
                    new Reply("They aren't fish.", 4, "{laugh}Don't tell HIM that, he's doing so well! {happy}Look at that! That was a somersault! Show me a cow that can do that!"),
                },
                new[] { "{wink}The cook brews it himself, for luck. {happy}He's never been shipwrecked. {laugh}He's never been off the ship, either!" }, "luck_brew"),
            new("maskedball", "The masked ball", "In a palace, on the longest night", Wi,
                "{happy}Nobody knows who anybody is! {wink}You could be a prince. I could be a duchess. {laugh}I could be a duchess with a HOLE in her stocking!",
                new[]
                {
                    "{happy}There's one with a beak, and there's the sun, and there's a very small lion. {wink}I'm looking for the one with mud on their boots.",
                    "{thinking}I've played at these. Up there, behind the palms, in a hired coat. You see them all go round, and nobody ever looks up.",
                    "{shy}I looked up. Just now. {calm}There's a girl on second fiddle, and she's got a hired coat on. I curtsied. She nearly dropped her bow.",
                },
                new[]
                {
                    new Reply("May I have this one, Duchess?", 6, "{happy}You may, Your Mud! {laugh}Ow! That's my foot! {shy}That's how I'd know you. They could put you in a bear. I'd know you by my toes."),
                    new Reply("(Look up, and clap for the band.)", 6, "{surprised}Nobody EVER... {happy}Look at them! Look at their faces! {shy}Oh, now they're playing it twice as fast. They're playing it for US. Come ON!"),
                    new Reply("How did you know that it was me?", 5, "{laugh}You said 'Excuse me' to the statue! {happy}Twice!"),
                },
                new[] { "{happy}They come off the masks! They were all over the floor! {laugh}Everybody was dancing on them, so I picked some up in between!" }, "amethyst", 3),
            new("lagoon", "The lagoon", "On an island with no name on the map", new[] { Season.Spring, Season.Summer, Season.Winter },
                "{thinking}There's an island where nothing happens. {surprised}NOTHING! All day! {laugh}I give it an hour. {shy}I'd like to try it, though. With you.",
                new[]
                {
                    "{calm}...",
                    "{thinking}It's been an hour. {surprised}It's been THREE! {happy}I haven't said anything! Did you notice? I thought of something funny, and I just let it go by!",
                    "{calm}That bird's been going 'pee-oo' since we got here. Just the two notes. I thought, 'Somebody ought to teach him the rest.' {shy}And then I thought... that's all there is to it. He's finished it. It's two notes long.",
                },
                new[]
                {
                    new Reply("Pee-oo.", 6, "{laugh}Pee-oo! {happy}...He's answered! {shy}That's the best conversation I've had all week. Sorry. You know what I mean."),
                    new Reply("What was the funny thing?", 5, "{thinking}...It's gone. {happy}It's just GONE! {laugh}Somebody down the beach has got it now!"),
                    new Reply("(Bury her feet in the sand.)", 5, "{happy}That's it, then! I can't leave! {laugh}It's official! {shy}...You could have just asked, you know. I'd have said yes."),
                },
                new[] { "{happy}It was at the bottom, right where it goes dark blue! {laugh}I went down for a shell, and I came up with THAT! And no breath!" }, "emerald"),
            new("midsummer", "Midsummer dance", "In the north, round the pole, all night long", Su,
                "{happy}They put up a pole with flowers on, and they dance round it like FROGS! {laugh}I'm not making it up! There's a song about it!",
                new[]
                {
                    "{happy}Hop! Hands on your ears! No ears! No tail! {laugh}You're doing it! You're a FROG! You're the best frog here!",
                    "{thinking}That grandmother's danced with everybody. Every one. She does one round, and then she passes you on. {happy}She told me, 'You go round, and round, and you see who's still there.'",
                    "{shy}They pick seven flowers tonight, and they put them under their pillow, and then they dream who it's going to be. {calm}You mustn't say a word while you're picking. {laugh}So that's me out!",
                },
                new[]
                {
                    new Reply("(Pick seven flowers, without a word.)", 6, "{surprised}You're... {calm}... {shy}... {happy}Seven! {laugh}Give me four of them. Go on. Then we'll dream it from both ends."),
                    new Reply("You're still here. I went round.", 6, "{shy}...{happy}I am, aren't I? {laugh}I'm dizzy, I couldn't go if I wanted to! {shy}I don't want to."),
                    new Reply("Ribbit.", 5, "{laugh}RIBBIT! {happy}Did you hear that, Granny? That's MINE, that one! That one's with me!"),
                },
                new[] { "{happy}It's got to be honey tonight, everybody gets some! {laugh}The grandmother's put in extra. She says that you're too thin for a frog." }, "honey_cake", 3),
            new("whitevillage", "The white village", "Four hundred steps above the harbour", Mild,
                "{happy}They paint it every spring! All of it! The steps, the walls, the TREES! {laugh}If you sit still for too long, they'll paint you!",
                new[]
                {
                    "{surprised}Four hundred and TWELVE! I counted! {laugh}I left a lung on step two hundred!",
                    "{happy}That donkey's called Mister Costas. He goes up and down all day with the lemons, and he's got a hat. He's got a better hat than I have.",
                    "{calm}Look at the old ones, on their chairs, by the door. {thinking}They carry them out in the morning, and they carry them in at night. They've been sitting next to each other for fifty years. He's just said something, and she's hit him with the beans.",
                },
                new[]
                {
                    new Reply("That'll be us.", 6, "{surprised}Fifty... {shy}...{happy}I'd want the side with the sun! {laugh}And I'd want the BEANS!"),
                    new Reply("What did he say?", 5, "{thinking}I went and asked. {laugh}He said, 'It's warm.' He says it every day! She says it's the way that he SAYS it!"),
                    new Reply("(Buy the donkey a lemon ice.)", 5, "{laugh}He's eaten the paper, too! {happy}He's following us! {surprised}Four hundred and twelve steps, he's coming DOWN with us! Mister Costas! Think of your job!"),
                },
                new[] { "{happy}The old ones say that we've got to have their other bench. {shy}They say that they're not getting any younger, and that somebody's got to sit on it." }, "garden_bench"),
            new("steamer", "The river steamer", "On the big river, in the evening", Mild,
                "{happy}It's got a wheel at the back as big as a church, and a piano, and a man who cheats at cards! {wink}I cheat better.",
                new[]
                {
                    "{calm}Hear that? Ch-ch-ch. That's a waltz, if you leave one out. {happy}Everything's got a tune in it that goes along by itself. You've only got to hang on.",
                    "{thinking}You go past things, on a river. That's what's good about it. A house, and somebody's washing, and a boy who waves. And they've gone, and you never had to say goodbye.",
                    "{shy}I waved back at that one. {calm}I thought, 'There goes a boy who's got to be in by eight.' And I wasn't sorry for him. {surprised}I used to be!",
                },
                new[]
                {
                    new Reply("What time have you got to be in?", 6, "{laugh}Whenever YOU say! {shy}...I've got a window with a light in it. I leave it on, now. {happy}I've got to be in some time!"),
                    new Reply("Dance with me. One, two, ch.", 6, "{happy}One, two, ch! One, two, ch! {laugh}The captain's joined in! He's doing it with the WHISTLE!"),
                    new Reply("Did you win?", 4, "{wink}He had four aces. {happy}I had FIVE!"),
                },
                new[] { "{laugh}He paid up like a gentleman! In gold! {happy}You hold it. I'd only bet it on the wheel." }, "gold_bar"),
            new("grotto", "The blue grotto", "Lying flat in a rowing boat", SuFa,
                "{surprised}You've got to lie down in the boat to get in! Flat! Or it takes your head off! {happy}I love it ALREADY!",
                new[]
                {
                    "{surprised}...It's lit from UNDERNEATH! {happy}Put your hand in! Go on! {surprised}You've got a silver hand!",
                    "{happy}Listen. HO! {calm}...ho... ho... {thinking}It keeps it. It holds it up, and has a look at it, and it gives it back nicer than it was.",
                    "{shy}I've got the end of it now. Grandmother's tune, the half one. {thinking}I've never played it to anybody all through. I think that I'd like it to be in here.",
                },
                new[]
                {
                    new Reply("(Hold the boat still.)", 6, "{calm}... {shy}... {calm}... {happy}Did you hear that? It played it back. {sad}It played it BACK! With her in it. {shy}Come here. Mind the bow."),
                    new Reply("I'd like that, too.", 5, "{calm}Then shh. {shy}... {happy}There. That's all of it. {thinking}It goes home at the end. I'd always thought that it was a tune about going away."),
                    new Reply("HO!", 4, "{laugh}...ho... ho... {happy}It likes you! It kept yours for longer! {thinking}It's got better manners than I have."),
                },
                new[] { "{happy}The boatman does them for people who can't leave. {shy}It's a jar with the blue in it. {laugh}He says that it goes off a bit in the daytime, and so does everybody." }, "moon_jar"),
        },
    };
}
