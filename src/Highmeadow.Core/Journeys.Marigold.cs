namespace Highmeadow.Core;

public static partial class Journeys
{
    // ───────────────────────── Marigold, who had never left the valley ─────────────────────────
    static Travels Marigold() => new("marigold")
    {
        Dream = "Wherever something grows.",
        Where = new[]
        {
            "{surprised}Away? Away AWAY? {happy}Over the pass? {shy}I've made a list. I made it when I was nine. It's got jam on it.",
            "{happy}Oh, yes! {thinking}Dumpling can mind the shop. He's a marrow, but he's got a very steady manner. {shy}Where to?",
            "{shy}I've had my hat on since breakfast. {happy}I had a feeling! Where are we going?",
        },
        Again = "{happy}I've crossed them all off! All eleven! {shy}...Can we go back to one? I'd like to see how it's getting on.",
        TooLate = "{surprised}Now? We'd be home in the dark! {shy}Ask me before three, and I'll bring sandwiches.",
        TooSoon = "{happy}I've still got sand in my watering can from last time! {shy}Ask me again {days}.",
        Another = "{happy}Another day, then! {shy}I'll leave my hat by the door.",
        Far = "{thinking}It's {season} here, isn't it? {happy}But not THERE! It's a different season round the other side. The swallows told Tobiah.",
        Trips = new Trip[]
        {
            new("tulips", "Tulips and windmills", "In the flat country, on a windy morning", Sp,
                "{surprised}Fields of ONLY tulips? {happy}Oh, the poor things must be so pleased to see each other!",
                new[]
                {
                    "{surprised}It's so FLAT! {laugh}You can see somebody sneeze in the next village!",
                    "{happy}Red, and then yellow, and then red. They've put them in rows. They're standing there like children who've been told that there's cake.",
                    "{thinking}I count the ones that I sell. Forty bulbs is a good year. {shy}There are more than forty here. I stopped at nine hundred.",
                },
                new[]
                {
                    new Reply("What would you call that one?", 5, "{thinking}The one that's leaning? {happy}Wilhelmina. {laugh}She's not leaning, she's LISTENING. She wants to know what we'll have for lunch."),
                    new Reply("Yours are nicer.", 5, "{surprised}They're NOT! {shy}...Are they? {happy}They've each got somebody to talk to, mine. I suppose that shows."),
                    new Reply("(Turn round with your arms out, like a mill.)", 6, "{laugh}You'll take off! {happy}Wait, I'm a mill, too! Whoosh! {surprised}Oh! Sorry, sir! {laugh}I've hit a tulip farmer!"),
                },
                new[] { "{happy}He's let me have two in a pot. {shy}He said that anybody who says sorry to the flowers first can have what they like." }, "potted_plant", 2),
            new("sunflowers", "The sunflower sea", "South of everything, late in the afternoon", Su,
                "{happy}They all look the same way, did you know? {shy}I'd like to see a whole hill that's made up its mind.",
                new[]
                {
                    "{calm}They've turned round. All day they've been looking over there, and now they're all looking at us.",
                    "{shy}No, not at us. It's behind us, isn't it? The sun. {laugh}I curtsied! I curtsied to forty thousand sunflowers, and they weren't even looking!",
                    "{thinking}It must be nice, always knowing where to look.",
                },
                new[]
                {
                    new Reply("I know where to look.", 6, "{surprised}Where? {thinking}What? What is it? Is there a bee? {shy}...Oh. {happy}Oh, you mean ME."),
                    new Reply("What do they do at night?", 5, "{calm}They turn back again. In the dark, when nobody can see. {shy}So that they're ready. I think that's the bravest thing that a flower does."),
                    new Reply("They'd have liked the curtsy.", 5, "{happy}Do you think so? {laugh}Then I'll do another one! {shy}You do one, too. It's only manners."),
                },
                new[] { "{happy}Look, my pockets! I'm all seeds. {laugh}I'll have to be planted when we get home." }, "sunflower", 5),
            new("roses", "The rose maze", "In an old castle's garden, at sundown", Su,
                "{thinking}You go in, and then you can't get out, and it's all roses. {happy}What's the bad bit?",
                new[]
                {
                    "{happy}Left, I think. {thinking}We've been past that one before. He's got a chewed leaf. {laugh}We've been past him FOUR times!",
                    "{calm}The gardener said that there's a trick to it. You keep one hand on the hedge, and you never let go. {shy}I'm not very good at this. I keep letting go to smell things.",
                    "{shy}It'll be dark soon. {surprised}It's funny. I'm not minding it.",
                },
                new[]
                {
                    new Reply("(Give her your hand to hold instead.)", 6, "{shy}That's not a hedge. {happy}It's a lot warmer than the hedge. {laugh}We'll never get out like this! ...Good."),
                    new Reply("Why aren't you minding it?", 5, "{thinking}Because we're lost already. {happy}You can't get lost when you ARE lost! {shy}And you're in here, too."),
                    new Reply("Let's ask the one with the chewed leaf.", 5, "{laugh}Excuse me, sir! Which way's out? {thinking}...He says left. {happy}He's said left four times. I don't think that he gets out much."),
                },
                new[] { "{happy}We've done it! {surprised}And they gave me a bit of the HEDGE! {laugh}In a sack! They said that I'd earned it, I'd talked to all of it." }, "hedge", 10),
            new("lilies", "The lily pond", "By a green bridge, very early", Su,
                "{shy}Somebody planted a pond. {happy}Not beside it. The POND! I didn't know that you were allowed.",
                new[]
                {
                    "{calm}Shh. They're only just opening. {shy}You can hear it, if you hold your breath. It goes 'pip'.",
                    "{thinking}They've got their feet in the mud, right down there where it's black. And then they come up, and they're THAT. {calm}And they've not got a mark on them.",
                    "{shy}My grandmother said that I'd got mud on my face the day I was born, and that I'd never quite got it off.",
                },
                new[]
                {
                    new Reply("You're a lily, then.", 6, "{shy}I'm... {surprised}Is that how it works? {happy}...I'd always thought that I was the mud. I don't mind being the mud! {shy}But thank you."),
                    new Reply("(Hold your breath and listen.)", 5, "{calm}...{happy}There! Pip! {laugh}You heard it! You've gone as pink as they are, you can breathe now!"),
                    new Reply("There's a frog on that one.", 4, "{happy}He's got the best seat! {thinking}He looks like Aldous when they've put out the good cushions. {laugh}Good morning, Mayor!"),
                },
                new[] { "{surprised}Look what was at the edge, in the reeds! It's green right through. {happy}I think that the pond wanted you to have it." }, "jade"),
            new("tea", "Tea hills in the mist", "High up in the wet mountains, at first light", SpSu,
                "{thinking}It's a HEDGE. Tea is. It's a hedge that you drink! {happy}Why has nobody told me this before?",
                new[]
                {
                    "{happy}Look how round they've made them! Like a hundred green cats, all asleep, and all the same way up.",
                    "{calm}That lady there says that you only take the two top leaves, and the little one that's still folded. The rest you leave in peace. {thinking}She's done it for fifty years. She said it to me with her hands, because we haven't got a word in common.",
                    "{shy}I showed her my hands back. And she laughed, and she put them next to hers. {happy}They're the SAME! It's the same dirt!",
                },
                new[]
                {
                    new Reply("What did she say then?", 5, "{shy}She pointed at you. And then she did this. {surprised}...It either means 'good soil', or it means 'marry'. {laugh}I just nodded!"),
                    new Reply("(Pick two leaves and a folded one.)", 5, "{happy}Gently! There. {calm}You've got it. {thinking}Now do that four thousand times, and we can have a cup."),
                    new Reply("I'd like to wake up here.", 5, "{calm}You'd hear the mist. It drips. {shy}I'd want my own kettle, though. And you. And Dumpling. {happy}It's getting to be a very full hill."),
                },
                new[] { "{happy}She's given us some for the road. She wouldn't take anything! {shy}So I gave her a packet of radishes. She'll have a surprise." }, "mint", 6),
            new("grapes", "The grape harvest", "Among the vineyards, with the sun going down", Fa,
                "{happy}They need people who don't mind being purple! {shy}I've been in training for that all my life.",
                new[]
                {
                    "{laugh}I've eaten more than I've picked! Don't tell the man. {thinking}I think he knows. It's all round my mouth, isn't it?",
                    "{happy}You take your boots off, and you get in, and you tread! It's cold, and it's warm, and it goes up between your toes! {surprised}And there's a WASP in there with me!",
                    "{calm}Listen to them singing, up on the hill. They've been at it since five this morning, and they've got their arms round each other.",
                },
                new[]
                {
                    new Reply("(Take off your boots, and get in.)", 6, "{laugh}You're up to your knees! {happy}Hold on to me! Not there, that's slippery! {surprised}Oh! {laugh}We're BOTH sitting in it now!"),
                    new Reply("It's on your nose as well.", 5, "{shy}Is it? Where? {happy}Leave it on. I want people to ask me about it."),
                    new Reply("Will it be good, this year's?", 4, "{thinking}He says to ask him in ten years. {calm}Ten years! {shy}...Shall we? Come back and ask him?"),
                },
                new[] { "{happy}He's given us two of the old barrels. {laugh}They smell like the whole day!" }, "barrel", 2),
            new("bluebells", "The bluebell wood", "Under the beeches, in the morning", Sp,
                "{shy}Grandmother went once. She never said much about it. {calm}She just got very quiet, and gave me an extra potato.",
                new[]
                {
                    "{calm}...",
                    "{shy}I was going to say something. {calm}I had it all ready. And then we came round the tree.",
                    "{thinking}Nobody planted this. Nobody waters it, and nobody's ever told them that they're doing well. {sad}They come up every year anyway. In case somebody comes.",
                },
                new[]
                {
                    new Reply("You're doing well! All of you!", 6, "{laugh}You shouted at a WOOD! {happy}Look, they're nodding! That's not the wind, there isn't any wind! {shy}...Oh, I do love you."),
                    new Reply("(Say nothing, and take her hand.)", 6, "{calm}...{shy}Now I know why she never said much."),
                    new Reply("And we did come.", 5, "{happy}We did! {thinking}I hope that we're what they had in mind. {shy}I'd have combed my hair."),
                },
                new[] { "{calm}I haven't picked one. They only last an hour, once you do. {happy}But there was a beekeeper at the gate, and he's got the whole wood in a jar." }, "honey", 3),
            new("poppies", "Poppies above the sea", "On the white cliffs, with a good wind", Su,
                "{surprised}The SEA? {shy}I've seen it on Tobiah's biscuit tin. {thinking}Is it really that colour?",
                new[]
                {
                    "{surprised}It doesn't STOP! {shy}I thought that it'd be like the lake, but more so. {surprised}Where's the other side?",
                    "{happy}And they grow right up to the edge, look. Poppies! With the thinnest petals there are, in all this wind. You'd think they'd have the sense to live in a ditch.",
                    "{shy}I'd have been too frightened to come, a year ago. I'd have said that the shop needed me. {thinking}It didn't, you know. It never said so.",
                },
                new[]
                {
                    new Reply("There's no other side. Not from here.", 5, "{thinking}So it just goes on, and you can't see to the end, and people get into boats anyway. {happy}...I think that I understand boats, now."),
                    new Reply("You're like the poppies.", 6, "{shy}Thin? {surprised}Oh, on the EDGE! {happy}In all this wind! {laugh}Yes! Look at my hat! Oh, there GOES my hat!"),
                    new Reply("(Hold on to her hat for her.)", 5, "{happy}Thank you. {shy}It's Grandmother's. She'd never have forgiven the sea."),
                },
                new[] { "{happy}The lady at the tea room had some boxes over, with the salt still on them. {shy}I'm going to grow things in them that aren't afraid." }, "planter", 2),
            new("palace", "The palace garden", "Among the fountains, at noon", SpSu,
                "{shy}Will they let me in? {thinking}I've got a clean apron. {happy}I've got a clean apron with only one hole!",
                new[]
                {
                    "{surprised}They've cut that one into a BALL. And that one's a cone. {thinking}What did it want to be? Did anybody ask it?",
                    "{calm}There are two hundred gardeners here, and they've got a man who does nothing but edges. {shy}He came over to look at my hands. He said, 'Vegetables?' And I said yes. And he bowed.",
                    "{happy}He BOWED! To my carrots!",
                },
                new[]
                {
                    new Reply("Everybody should bow to your carrots.", 5, "{laugh}You'd never get to the end of the row! {shy}...You did, once. You were tying your boot. I pretended that you weren't."),
                    new Reply("Would you like a garden like this?", 5, "{thinking}Where would I put the beans? {surprised}You couldn't put beans here! They'd be asked to leave! {happy}No. I like mine. Mine answers back."),
                    new Reply("(Bow to her, as deep as you can.)", 6, "{surprised}Get up! People are looking! {laugh}There's a duchess! {shy}...One more, then. A small one."),
                },
                new[] { "{surprised}The man with the edges says that they're throwing one out. A FOUNTAIN! {happy}It's only a little one, it was for the ducks. It's on the cart already!" }, "fountain"),
            new("fair", "The pumpkin fair", "On a village green, when the lamps are lit", Fa,
                "{surprised}The Great Pumpkin Fair? {happy}They weigh them with a CRANE! Oh, please, please, please!",
                new[]
                {
                    "{surprised}That one's bigger than my shop! {thinking}What did he feed it? I bet it's milk. {cross}Milk's cheating.",
                    "{happy}Look at them with their candles in! Every one's got a face, and not one of them's cross. {shy}I'd know who made which. You can always tell. They carve their mothers.",
                    "{thinking}They've got a table over there, with little ones. You can do your own.",
                },
                new[]
                {
                    new Reply("Let's carve each other!", 6, "{laugh}Is that me? I've got no neck! {happy}And you've got ears like jugs! {shy}Put them next to each other. Closer. There, they look very happy."),
                    new Reply("Yours would've won.", 5, "{shy}Dumpling? He'd have been too nervous. {thinking}He'd have rolled off. {happy}He's all character, Dumpling. You can't put that on a crane."),
                    new Reply("What did your mother look like?", 5, "{calm}Round. {happy}Round, and orange, with a big smile! {laugh}No! ...Well, a bit. In the evenings, by the stove."),
                },
                new[] { "{happy}Second prize for the faces! It's pie! {laugh}It's all pie here. First prize was a bigger pie." }, "pumpkin_pie", 3),
            new("desert", "The desert in flower", "After the only rain in seven years", Sp,
                "{calm}Seven years they wait. In the sand, in the dark. {shy}Seeds can do that. I've always thought it was the best thing about them.",
                new[]
                {
                    "{surprised}There was nothing here last week! The man said so! {happy}Nothing! Just sand, for seven years, and people saying what a pity it was!",
                    "{calm}And they were there all along. They heard it rain, and they said, 'That's us.'",
                    "{shy}I had a seed that I didn't dare to plant. You remember. {thinking}I was the seed, wasn't I? {laugh}I've only just noticed!",
                },
                new[]
                {
                    new Reply("And who was the rain?", 6, "{shy}You KNOW who was the rain. {happy}You came in with wet boots, and you asked for parsnips."),
                    new Reply("(Pour out the last of your water for them.)", 6, "{surprised}That's all we've got! {shy}...{happy}They'll talk about you for the next seven years."),
                    new Reply("How long will they flower?", 5, "{calm}Two weeks. And then it's sand again. {happy}But it's not NOTHING, then. It never was. I'm going to look at everything differently now."),
                },
                new[] { "{happy}This was lying where the rain had been. {shy}It's the colour of the whole evening." }, "topaz", 2),
        },
    };
}
