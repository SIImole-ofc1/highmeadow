namespace Highmeadow.Core;

/// <summary>The two who moved into the home village later, as friends: Ilse, who lights its lamps, and Vesna, who has been leaving on Thursday for three years.</summary>
public static partial class Bonds
{
    // ───────────────────────── Ilse: somebody to be quiet with ─────────────────────────
    static Nature Ilse() => new("ilse", Season.Winter, 11)
    {
        Love = true,
        Stages = new[] { "Somebody with a lantern", "Passer-by", "Night bird", "Quiet company", "Fellow stargazer", "North Star" },
        Way = "Quiet company after dark. A light set up where there wasn't one pleases her. Too many presents don't.",
        Loves = new[] { "crystal", "edelweiss", "owl_statue", "hot_cocoa", "star_globe" },
        Likes = new[] { "#gem", "mint", "bread", "fish_soup", "floor_lamp", "lamp_post", "bookshelf", "coal", "candied_hazelnuts" },
        Dislikes = new[] { "#jewel", "#potion", "#meat", "beer", "#crop" },
        Hates = new[] { "cigarette", "charred_meat", "spider_eye", "shadow_essence" },
        Thanks = new[]
        {
            "{thinking}...{calm}I'm going to put this down over there. {thinking}And then I'm going to stand over here.",
            "{shy}{Item}. {calm}That's a great deal of {item} for one person. Thank you.",
            "{calm}Thank you. {thinking}I'll find a shelf. I've got a shelf.",
            "{happy}Oh. {calm}{Item}. {shy}I'd have said something cleverer if you'd warned me.",
            "{surprised}...{happy}{Item}. {shy}Would you turn round a minute? I'm smiling, and I haven't practised it.",
        },
        Again = "{calm}Another {item}. {thinking}Now they can talk to each other, and I needn't.",
        OnBirthday = "{surprised}Who told you? {thinking}It was Tobiah. It's always Tobiah. {shy}...{happy}Nobody's done that since I was nine. Thank you.",
        Birthday = "{calm}It's my birthday. The longest nights of the year. {happy}I've always taken it as a present.",
        News = "{thinking}There's a new light over at your place. I saw it from the hill. {happy}I've put it on my map.",
        Later = new[]
        {
            (2, "{calm}You walk quietly, for somebody in boots like that. {happy}I mean it as a compliment."),
            (2, "{thinking}Fourteen lamps, and I know which one flickers. {calm}The one by the smithy. He shouts at it."),
            (4, "{calm}When it's cloudy, I put my chair out all the same. {thinking}They're still there. It'd be rude."),
            (4, "{shy}I kept the ladder out another five minutes. {calm}In case you were coming by. It's a good ladder. It didn't mind."),
            (6, "{calm}I read somewhere that the light from that one left before the village was built. {thinking}And it came all this way, and here we are, talking about soup."),
            (6, "{happy}I've started leaving a gap. When I'm telling somebody something. {shy}It's where you'd have said something silly."),
            (8, "{calm}You can sit here till I've finished being quiet. {happy}It might be a while. I'm enjoying it."),
            (8, "{shy}I lit the last one twice tonight. {thinking}I'd forgotten that I'd done it. I was thinking about something. {happy}No, I'm not going to tell you what."),
            (10, "{happy}There you are. {calm}I was just about to look up, and I looked down the road instead."),
        },
        Favours = new Favour[]
        {
            new(4, "Tells you with the first hello of the evening what the sky will do tomorrow."),
            new(7, "Lights a lamp on your doorstep every night: nothing with teeth comes near your door."),
            new(10, "Taught you to see in the dark: your blows find the weak spot 5% more often.") { Boost = Boost.CritChance, Amount = 0.05f },
        },
        About = new[]
        {
            (0, "Lights the village's lamps at dusk, and puts them out again at dawn."),
            (2, "Lights one at the end of the road, too, where nobody lives."),
            (4, "Thirty-one. Grew up in a lighthouse, a long way north."),
            (6, "Went away from there after a quarrel, and never wrote."),
            (8, "Did write, in the end. It took her four nights and one sentence."),
            (10, "Has a father who has put a lamp in the south window every night for nine years."),
        },
        Leaves = new[] { "hot_cocoa", "crystal", "mint", "torch" },
        Scenes = new[]
        {
            new HeartScene("ilse3", 3, "The last lamp", "A clear night, along the road", "Homeward in the rain",
                "{thinking}Are you doing anything? {shy}You don't have to talk. I've got a ladder that wants carrying, and it's a long road.",
                new[]
                {
                    "{calm}You hold it, and I go up. Mind the wet, it came on out of nowhere. {thinking}Thirteen done. That's the village.",
                    "{calm}And there's this one. {thinking}There's nothing here, is there? No house, no gate. Dorran asked me once what it's for. I said it was for the moths.",
                    "{shy}It isn't for the moths. {calm}It's for whoever's still on the road. You can't see the village from the bend. You'd think there wasn't one. {thinking}You'd be surprised what people do, when they think there isn't one.",
                },
                new[]
                {
                    new Reply("(Hold the ladder, and say nothing.)", 8, "{calm}...{happy}That's right. That's just what I'd have said."),
                    new Reply("Did somebody light one for you?", 7, "{surprised}... {shy}Yes. {calm}I'd turned round already. I'd walked back as far as the bridge. And then somebody lit it. It was only Tobiah, looking for his hat."),
                    new Reply("Fourteen, then.", 6, "{happy}Fourteen. {calm}Everybody else says thirteen. I've never put them right."),
                },
                new[]
                {
                    "{calm}There. It'll burn till five. {happy}Go on home. You'll see it all the way, if you look back.",
                    "{shy}And have these. I always carry too many. It's a habit you get into.",
                }, "torch", 10),
            new HeartScene("ilse6", 6, "The dark half", "Past midnight, above the clouds", "Above the clouds",
                "{calm}It's going to be clear, up on the pass. Properly clear. {shy}There's room for two at the glass. Not at the same time. We'd take turns.",
                new[]
                {
                    "{happy}Look there. No, left of that. {calm}It doesn't twinkle. That's how you know it's near. The ones that make a fuss are a long way off.",
                    "{thinking}My father kept a light. On a rock, up north, with the sea all round it. He could tell you any ship by her lamps. He couldn't tell you what day it was.",
                    "{calm}He wanted me to have it, after him. And I said I'd rather look at lights than be one. {sad}I was very pleased with that. I said it at the top of the stairs, and I went down them, and that's nine years.",
                    "{shy}I can take a glass to pieces in the dark. I can't write a letter. I get as far as 'Dear', and then I go and polish something.",
                },
                new[]
                {
                    new Reply("Write him one sentence.", 10, "{thinking}One. {calm}...I could do one. {shy}It'd have to be a good one. {happy}It wouldn't, would it? It'd only have to get there."),
                    new Reply("Tell him what you can see from here.", 9, "{surprised}... {happy}He'd like that. He'd say I'd got it wrong. {shy}Oh, he'd LOVE that."),
                    new Reply("(Move over, and share the blanket.)", 8, "{shy}... {calm}You've let the cold in. {happy}Stay there, though."),
                },
                new[]
                {
                    "{calm}The bit of the moon you can't see is there the whole time, you know. {happy}People forget. It's only the light that's gone somewhere else for a while.",
                    "{shy}Here. It came out of a glass that I couldn't save. Hold it up to a lamp some time.",
                }, "crystal", 2),
            new HeartScene("ilse9", 9, "A lamp in the south window", "An evening on your porch", "Tea on the porch",
                "{surprised}It's come. {shy}I haven't opened it. {thinking}I've been up the ladder with it twice. Are you home tonight?",
                new[]
                {
                    "{shy}You read it. No. {surprised}No, don't. {calm}I'll read it. You sit there, and look as if it were nothing.",
                    "{calm}'Ilse. It's the North Star you're looking at, not Vega, and you've always held the glass too low.' {happy}He's told me off. He's told me off for the whole of the first page!",
                    "{shy}And then it says... {calm}'I put a lamp in the south window the night you went. I've not missed one yet. It isn't on any chart, and I've had two ships ask me about it. I tell them that it's for somebody who's still on the road.'",
                    "{sad}Nine years. {shy}...{happy}And I've been up here, lighting one for nobody, at the end of a lane. {laugh}We're the same. We're exactly the same, and neither of us said a word!",
                },
                new[]
                {
                    new Reply("It wasn't for nobody. I saw it.", 10, "{surprised}... {shy}Yes. {happy}You did, didn't you? You came round the bend, and there you were."),
                    new Reply("What will you write back?", 8, "{thinking}That he's wrong. It WAS Vega. {happy}And that there's somebody here who holds the ladder."),
                    new Reply("(Light the lamp beside her.)", 9, "{calm}...{happy}Fifteen."),
                },
                new[]
                {
                    "{calm}I'm not going back to stay. {happy}But I thought in the summer, for a week. I could show somebody the stairs.",
                    "{shy}This is the first glass I ever ground. He gave me the sand for it. It's scratched, and it's no use at all. {happy}It's got every star I ever saw go through it. I'd like it to be where you are.",
                }, "first_lens"),
        },
    };

    // ───────────────────────── Vesna: somebody who joins in ─────────────────────────
    static Nature Vesna() => new("vesna", Season.Summer, 15)
    {
        Love = true,
        Stages = new[] { "Audience", "Foot-tapper", "Dance partner", "Partner in crime", "The one she looks for", "Her second fiddle" },
        Way = "Joining in. Dance when she plays, make a bit of music, come back with a story. She doesn't care what things cost.",
        Loves = new[] { "guitar", "honey_cake", "beer", "wild_berries", "enchanted_rose", "music_box" },
        Likes = new[] { "#sweet", "#flower", "goulash", "pizza", "roast_duck", "trail_mix", "silk", "campfire" },
        Dislikes = new[] { "#jewel", "#bar", "#ore", "#seed", "bookshelf", "porridge" },
        Hates = new[] { "charred_meat", "spider_eye", "bone", "shadow_essence" },
        Thanks = new[]
        {
            "{laugh}Oh, that's HORRIBLE! {happy}I love it that you carried it all this way. {surprised}No, you keep it!",
            "{thinking}{Item}? {laugh}What do I do with it, wear it? {happy}Never mind. You came over, that's the main thing.",
            "{happy}For me? {wink}Put it down, then, and you've got both hands free.",
            "{happy}{Item}! {laugh}Oh, you know how to talk to a girl! Half for me, half for you. No? Then two thirds for me!",
            "{surprised}{Item}? {happy}Wait. Wait! I've got to turn round once. {laugh}There! That was for you!",
        },
        Again = "{laugh}{Item} again! {wink}You've only got the one tune, haven't you? {happy}It's a good one, mind.",
        OnBirthday = "{surprised}You REMEMBERED! {happy}Right. That's the day settled. Nobody's doing any work. {laugh}Where's my bow?",
        Birthday = "{laugh}It's my birthday! And I'm twenty-nine! {wink}I was twenty-nine last year as well. I liked it.",
        News = "{happy}I heard you! Last night! {wink}You're flat on the third string. {laugh}Don't you dare put it right, that's the best bit!",
        Later = new[]
        {
            (2, "{happy}I'm off on Thursday, you know. {wink}So you'd better get your dances in."),
            (2, "{thinking}Do you know you hum when you water things? {happy}It's in three-four. The cabbages must be giddy."),
            (4, "{laugh}I taught Brannock a step. ONE step. {happy}He's been doing it behind the counter. He thinks nobody can see his feet."),
            (4, "{calm}You know the bit just before it starts? When everybody's stopped talking, and nobody's played yet? {happy}I'd live in there, if you could get a bed in."),
            (6, "{thinking}I've counted. I've had eleven beds in eleven villages. {shy}This one's got a dent in it, now. In the shape of me."),
            (6, "{happy}Somebody asked me where I'm from. And I opened my mouth, and I said, '{village}'. {surprised}It just came out!"),
            (8, "{shy}I play it differently when you're there. {cross}Don't look so pleased. {laugh}Oh, go on, then. Look pleased."),
            (8, "{calm}I walked past your window last night, and I didn't play anything. {happy}I just stood there. I've never done that. It was lovely."),
            (10, "{happy}It's Thursday. {wink}I've unpacked."),
        },
        Favours = new Favour[]
        {
            new(4, "Her tunes stay in your legs: you walk a little faster.") { Boost = Boost.MoveSpeed, Amount = 0.04f },
            new(7, "Whistles while you work: what you do tires you 8% less.") { Boost = Boost.EnergySaver, Amount = 0.08f },
            new(10, "Tells everybody about you: you win friends quicker.") { Boost = Boost.Friendship, Amount = 1 },
        },
        About = new[]
        {
            (0, "Plays the fiddle by the fountain, and is leaving on Thursday."),
            (2, "Has been leaving on Thursday for three years."),
            (4, "Twenty-nine. Came with a travelling company, whose cart broke an axle here."),
            (6, "Has an old tune from her grandmother that stops in the middle."),
            (8, "Has never stayed anywhere long enough to be asked to."),
            (10, "Was asked. Has unpacked."),
        },
        Leaves = new[] { "honey_cake", "wild_berries", "sweet_bun", "sunflower" },
        Scenes = new[]
        {
            new HeartScene("vesna3", 3, "Thursday", "Market day, by the fountain", "Market morning",
                "{happy}You! Yes, you with the feet! I'm playing on the square, and there's nobody dancing but a dog. {wink}Come and save me.",
                new[]
                {
                    "{happy}Look at them. They've got their arms folded. Every village has got the same arms. {wink}It takes just one, you know. One person who doesn't mind looking a fool.",
                    "{laugh}And it's usually me! But I can't hold the fiddle AND go round. I've tried. I put my elbow through a cheese.",
                    "{calm}I'm off on Thursday, so it hardly matters if you're dreadful. {happy}That's the nice thing about people who are leaving. You can be as dreadful as you like in front of them.",
                },
                new[]
                {
                    new Reply("(Dance. Badly.)", 9, "{surprised}Oh, that's AWFUL! {laugh}That's the worst I've ever seen! DON'T STOP! {happy}Look! Look, Dorran's put his hammer down!"),
                    new Reply("Which Thursday?", 7, "{surprised}... {laugh}Now, who told you to ask that? {wink}A Thursday. There's one every week, I'm told."),
                    new Reply("I'll fetch the dog a partner.", 7, "{laugh}He's particular! {happy}He turned down Aldous."),
                },
                new[]
                {
                    "{happy}There, you see? Eleven of them, and Hanne in her apron. And who started it? {wink}Some fool.",
                    "{laugh}Here! They threw us cake! Well, they threw it at the dog. He's got no reflexes.",
                }, "honey_cake", 2),
            new HeartScene("vesna6", 6, "Half a tune", "Up in the orchard, in the evening", "Orchard in blossom",
                "{thinking}Have you got an hour? {shy}Not for dancing. {happy}I know! I was surprised, too.",
                new[]
                {
                    "{calm}I've never played you this one. I don't play it on squares. {thinking}Listen. It goes up, here, and it turns round. And then there's this bit, like somebody on a stair. And then...",
                    "{calm}That's it. That's all there is. It stops there, with one foot in the air. {thinking}It's my grandmother's. She'd play it in the evening, and she'd stop, and she'd say, 'And the rest when you're older.'",
                    "{sad}And then I was older. {shy}And she'd gone, and she'd never told anybody. I've asked in forty villages. I thought somebody must have the other half.",
                    "{shy}I say that I like the road. I do like the road. {calm}But I think I'm just still looking for the end of that tune.",
                },
                new[]
                {
                    new Reply("Perhaps she wanted you to finish it.", 10, "{surprised}... {cross}Don't say that. {shy}If I finish it, then I've... {thinking}Then I've got to stop. Don't I? {calm}Say it again some time. Not now."),
                    new Reply("Play it again.", 9, "{happy}...All right. {calm}For you. {thinking}It sounds different out here. It sounds as if it knew where it was."),
                    new Reply("(Hum what comes next.)", 9, "{surprised}No, that's... {laugh}That's terrible! {thinking}...Do the last bit again. {shy}Only the last three. Go on."),
                },
                new[]
                {
                    "{happy}Well! That's quite enough of that. Come on, race you down to the gate! {laugh}I'll give you to three! ONE!",
                    "{wink}And take these. I found them on the way up, and I've eaten the others.",
                }, "wild_berries", 12),
            new HeartScene("vesna9", 9, "And the rest when you're older", "The road, on a Thursday", "Harvest at the old mill",
                "{shy}They're here. The company. {thinking}They've mended the cart, and they've come back for me. It only took them three years. {calm}Will you walk down with me?",
                new[]
                {
                    "{calm}That's them, there, with the blue cover. That's Pavle on the box. He taught me to juggle. {happy}They've kept my corner free. They've put a cushion in it.",
                    "{shy}It's Thursday. {laugh}It's actually Thursday! I've had my bag packed for three years, and I went to get it this morning, and there was a mouse living in it. With a family!",
                    "{thinking}And I stood there, and I thought, I can't turn them out. They've only just got settled. {surprised}And then I heard myself think it.",
                    "{happy}So I sat down on the bed, and I played it. Right through. It just went on, over the place where it stops, as if there'd never been a hole. {shy}It comes home. That's what it does. It goes all the way round, and it comes home.",
                },
                new[]
                {
                    new Reply("Stay.", 12, "{surprised}... {shy}Do you know, in eleven villages nobody's ever just said it. {happy}They always said, 'When are you off?' {calm}Yes. All right. Yes."),
                    new Reply("What will you tell them?", 8, "{happy}That there's a mouse. {laugh}That there's a mouse, and it can't be helped!"),
                    new Reply("(Take her bag out of her hand.)", 10, "{surprised}It's empty! {laugh}I only brought it so that I'd have something to hold! {shy}...You could hold the hand, if you want something to do."),
                },
                new[]
                {
                    "{happy}Pavle cried! {laugh}He cries at everything, he cried at the cheese! And they're coming back every summer, and we'll play till the stones fall out of the fountain!",
                    "{shy}I wrote it down. I've never written anything down in my life, look at the state of it, there's jam on it. {calm}That's her half, and that's mine. {happy}Hang it up where you can see it. Then I know where I've got to come back to.",
                }, "half_a_tune"),
        },
    };
}
