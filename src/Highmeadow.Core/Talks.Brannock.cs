namespace Highmeadow.Core;

/// <summary>Talking to Brannock, who would rather you didn't. He says little, and means all of it.</summary>
public static partial class Talks
{
    static readonly Topic[] Brannock =
    {
        Q(0, "game", Subject.Place, "Where's the game just now?", (s, _, _) =>
        {
            string? wood = Hearsay.LandAt(s, Biome.OakWood, Biome.PineForest, Biome.MapleWood, Biome.BirchGrove), lake = Hearsay.LandAt(s, Biome.Lakeland, Biome.Marsh);
            return L($"{{thinking}}Woods. {(wood == null ? "{calm}Any of them." : $"{{calm}}Nearest is {wood}.")} Deer, early. Boar, if you're loud.",
                lake == null ? "{calm}Go quiet. Come back with something." : $"{{calm}}Ducks are on the water. {Hearsay.Cap(lake)}.");
        }),
        Q(0, "offer", Subject.Trade, "Is there anything in my bag for you?", (s, v, _) =>
        {
            var want = s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).DistinctBy(d => d.Id).Where(d => s.OfferFor(v, d) > 0).OrderByDescending(d => s.OfferFor(v, d)).ToList();
            if (want.Count == 0) return L("{calm}No.", "{thinking}...Venison. Boar. Rabbit. Duck. {calm}Then yes.");
            return L($"{{happy}}{want[0].Name}. {{calm}}{s.OfferFor(v, want[0])}g. {(want.Count > 1 ? $"{want[1].Name}, {s.OfferFor(v, want[1])}." : "Each.")}", "{thinking}Tobiah'd give you less. Tobiah'd talk more.");
        }),
        Q(2, "night", Subject.Fight, "Is it safe out there tonight?", (s, _, rng) =>
        {
            if (Hearsay.Unbeaten(s, false, rng) is not { } b) return L("{calm}For you? {happy}It's them I'd worry about.");
            return L($"{{thinking}}No. {{calm}}You've not met the {b.Name.ToLowerInvariant()} yet. {b.Fight}", "{calm}Take a torch. {thinking}...Take two.");
        }),
        T(0, "cleaver", Subject.Fight, "That's a very big cleaver.",
            "{calm}It's a very big ham."),
        T(0, "talk", Subject.Talk, "You don't say much, do you?",
            "{calm}No."),
        T(0, "talk2", Subject.Talk, "...Why not?",
            "{thinking}You learn more. {calm}You've told me four things since you came in, and you've only said two.").Then("talk"),
        T(0, "dog", Subject.Secret, "What's your dog called?",
            "{surprised}...Dog.",
            "{cross}He's shy. {thinking}What do you want to know about him?").Asks(
            R(2, "What does he look like?", "{thinking}Low. {calm}Stripy. {surprised}...Brown! Brown, like a dog."),
            R(3, "Nothing. Give him a pat from me.", "{surprised}... {happy}I'll do that. {calm}He'd like that. If there was one."),
            R(1, "You haven't got a dog.", "{cross}Who's been talking? {thinking}...Hanne's been talking.")),
        T(0, "nephews", Subject.Joke, "Four cleavers for your nephews?",
            "{calm}They're growing lads. {thinking}The youngest's three. {calm}He's got the small one."),
        T(0, "ham", Subject.Food, "What makes a good ham?",
            "{happy}Time. {calm}Salt. Smoke. More time. {cross}People ask how long. If you have to ask how long, buy a sausage."),
        T(0, "stew", Subject.Food, "How do I make a proper stew?",
            "{calm}Two meats. A potato. A chanterelle. Pot, fire. {happy}Then go and do something else.",
            "{thinking}Everybody stirs. {cross}Stop stirring. It knows what it's doing."),
        T(0, "hunt", Subject.Fight, "Any advice for hunting?",
            "{calm}Walk slower. {thinking}Slower than that. {calm}When you think you're standing still, the deer can still see you walking.",
            "{happy}Then one clean shot. Never two. Two's a mess."),
        T(0, "smile", Subject.Joke, "Do you ever smile?",
            "{calm}I'm smiling now."),
        T(0, "meat", Subject.Food, "How do I keep meat from spoiling?",
            "{calm}Roast it, dry it or sell it. {happy}Salami's the best. Two cuts, one fire, two salamis. {thinking}Nobody's ever been sad with a salami."),
        T(0, "rain", Subject.Sky, "Miserable weather, isn't it?",
            "{happy}No. {calm}Everybody stays home.").Only(s => s.Weather == Weather.Rain),
        T(0, "snow", Subject.Sky, "Isn't it hard to hunt in snow?",
            "{happy}Easy. {calm}It's all written down. Who went where. Who was in a hurry. {thinking}You drag your left foot.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "fall", Subject.Sky, "Is this a good time of year for you?",
            "{happy}Best there is. {calm}Mushrooms. Fat boar. Leaves loud enough to hear Tobiah coming.").Only(s => s.Clock.Season == Season.Fall),
        T(0, "early", Subject.Talk, "You're open early.",
            "{calm}Been up since three. {thinking}Hanne gets up at four. She thinks she's first. {happy}Don't tell her.").Only(s => s.Clock.Minutes < 10 * 60),
        T(0, "veg", Subject.Food, "Do you ever eat vegetables?",
            "{thinking}I've eaten things that ate them. {calm}It comes to the same."),

        // ───────────────────────── A customer ─────────────────────────
        T(2, "learn_name", Subject.Talk, "You remembered my name.",
            "{calm}Took a while. {thinking}I had you down as 'Boots'."),
        T(2, "quiet_place", Subject.Place, "Where do you go when you want to be alone?",
            "{thinking}...The pier. {calm}Don't go telling people. It's a small pier."),
        T(2, "fear", Subject.Fight, "Is there anything you're afraid of?",
            "{calm}Speeches.",
            "{thinking}Aldous asked me to say a few words at the harvest once. {calm}I said four. {happy}People clapped. I think they were relieved."),
        T(2, "three_things", Subject.Story, "You and your father said three things in fourteen days?",
            "{calm}Aye. {thinking}'Roof's leaking.' That was him. 'Aye.' That was me. {happy}And on the last day he said, 'That was good, that.'",
            "{calm}It was the most he ever said to me."),
        T(2, "present", Subject.Heart, "What do you do with presents you don't like?",
            "{calm}Give them to my sister."),
        T(2, "sister", Subject.Joke, "I thought you hadn't got a sister?",
            "{calm}No. {happy}She's got a lot of vases.").Then("present"),
        T(2, "song", Subject.Joke, "Were you humming Tobiah's tune?",
            "{cross}No.",
            "{thinking}...{shy}It's stuck. It's been stuck since spring. {cross}If you tell him, I'll have to move."),
        T(2, "arm", Subject.Story, "How did you get that scar?",
            "{thinking}Goose. {calm}Everybody thinks bear. {cross}The bear and I got on."),
        T(2, "advice", Subject.Fight, "What do you do when something big comes at you?",
            "{calm}Step to the side. {thinking}Nothing big can turn. {calm}Works for boar. Works for bosses, Ysolde says. {happy}Works for Tobiah, when he's got a story."),

        // ───────────────────────── Quiet company ─────────────────────────
        T(4, "why_butcher", Subject.Story, "Did you always want to be a butcher?",
            "{thinking}Nobody asked. {calm}There was a cleaver, and there was me.",
            "{shy}I wanted to be a boatman. {calm}You sit there. People get in. People get out. Nobody expects you to say anything clever."),
        T(4, "woodcarving", Subject.Secret, "What's that you've got in your pocket?",
            "{surprised}Nothing. {shy}...It's a duck. {calm}I carve them. In the evenings.",
            "{thinking}What do you think of it?").Asks(
            R(4, "It's beautiful.", "{shy}It's all right. {calm}The beak's wrong. {happy}...It's all right, though, isn't it?"),
            R(4, "It looks like Aldous.", "{surprised}... {laugh}Ha! {happy}It does. It's the eyebrows. {laugh}I can't sell him now."),
            R(3, "You should sell them.", "{thinking}No. {calm}Then somebody'd want one by Thursday.")),
        N(4, "duck", Subject.Heart, "Is that a second duck?", (_, v, _) => SaidTo(v, "woodcarving") switch
        {
            1 => L("{calm}It's Tobiah. {happy}Look. The hat. {thinking}I'm doing all of them. Hanne's difficult. She doesn't hold still, even in wood."),
            _ => L("{calm}It's company for the first one. {thinking}He looked lonely, up on that shelf. {shy}...That sounds daft."),
        }).Then("woodcarving", days: 2),
        T(4, "listening", Subject.Fight, "What do you listen for, in the woods?",
            "{calm}Birds. {thinking}When they sing, it's fine. When they shout, something's walking. {calm}When they stop, something's standing.",
            "{thinking}Nobody's afraid of the noise. {calm}You should be afraid of the stop."),
        T(4, "friend", Subject.Heart, "Are we friends, Brannock?",
            "{thinking}...",
            "{calm}I gave you the good cuts, didn't I?"),

        // ───────────────────────── A hunting friend ─────────────────────────
        T(6, "button", Subject.Secret, "How's Button?",
            "{surprised}Shh! {happy}...Fat. {calm}He's got a wife. She doesn't like me yet. She comes as far as the stump.",
            "{thinking}Takes time. {happy}I've got time."),
        T(6, "button_name", Subject.Story, "Why did you call him Button?",
            "{shy}He was that small. {calm}I'd got him inside my coat, walking home. Snow up to here. And I kept checking the button was done up.",
            "{happy}So he heard it a lot. 'Button. Button.' {calm}He thought that was him."),
        T(6, "mother", Subject.Story, "What was your mother like?",
            "{thinking}Talked. {calm}All day. To us, to the hens. To the soup. {thinking}When she'd gone the house was that quiet we didn't know what to do in it.",
            "{calm}So we went hunting. {shy}...That's why Tobiah's humming is all right, really. Don't tell him."),
        T(6, "sundays", Subject.Talk, "What do you do on Sundays?",
            "{calm}Sharpen things. {thinking}Then I go round and see if anybody's got anything that wants sharpening. {shy}They mostly haven't. They mostly say, 'Come in, then.'"),

        // ───────────────────────── A trusted hand ─────────────────────────
        T(8, "words", Subject.Heart, "You've got quite talkative lately.",
            "{surprised}Have I? {thinking}...How many is it?").Asks(
            R(5, "At least forty words today.", "{surprised}Forty! {calm}That's me done till Sunday. {happy}...Forty-five."),
            R(5, "I don't count. I like it.", "{shy}Hm. {calm}It's easier when somebody isn't waiting for it."),
            R(5, "(Say nothing. Nod.)", "{happy}... {calm}Aye. That's it exactly.")),
        T(8, "worry", Subject.Heart, "You were on the road when I came back last night.",
            "{calm}Checking the fence.",
            "{thinking}There isn't a fence there. {shy}...It was late. You'd said you'd be back by dark."),
        T(8, "bow_story", Subject.Story, "Who taught your grandfather to hunt?",
            "{calm}Nobody. He was lost. Eleven years old, three nights out. {thinking}On the second night a deer lay down next to him, and he didn't shoot it. He'd got the bow. He was starving.",
            "{calm}He said he'd have frozen. {happy}That's why it's one hunt a year. The rest is work. That one's to say thank you."),
        T(8, "parcel", Subject.Heart, "What's in the parcel?",
            "{calm}Yours. {thinking}Best of the year. Smoked it three weeks. {happy}Don't share it with Tobiah. {calm}...Share it with Tobiah.").Hands("salami", 4),

        // ───────────────────────── A sworn friend ─────────────────────────
        T(10, "duck_you", Subject.Heart, "Is there a duck of me?",
            "{shy}...Aye.",
            "{calm}It's by the bed. It's got boots. {happy}It took me four goes to get the boots."),
        T(10, "speech", Subject.Heart, "Say a few words, Brannock.",
            "{thinking}...",
            "{calm}When it's my turn to go quiet for good, I'd like you to have the bread run. {happy}And until then I'd like you to come fishing. {calm}That's all the words. There's nothing under them. That's the lot."),
    };
}
