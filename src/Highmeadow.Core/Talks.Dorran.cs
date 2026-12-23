namespace Highmeadow.Core;

/// <summary>Talking to Dorran, over the hammer: everything's a story about metal, and he's usually shouting.</summary>
public static partial class Talks
{
    static readonly Topic[] Dorran =
    {
        Q(0, "next_tool", Subject.Farm, "Which of my tools should go first?", (s, _, _) =>
        {
            if (Hearsay.NextTool(s) is not { } n) return L("{surprised}Let me see those. {happy}...There's nothing I could make you that's better than that. {shy}Can I hold it? {calm}Just for a minute.");
            return L($"{{thinking}}Show me. {{cross}}Hm. That one's holding you back. {{happy}}Make yourself {Hearsay.A(n.Tool)}! {{calm}}{Hearsay.Cap(n.Needs)}, at your own workbench.",
                n.Tool.Tier >= 2 ? "{happy}Bars come out of a furnace, and the ore comes out of the hills. {laugh}The sweat comes out of you!" : "{happy}Or buy one off me, if you're in a hurry. Copper I've always got on the hook.");
        }),
        Q(0, "ore", Subject.Place, "Where's the best rock?", (s, _, _) =>
        {
            string? hills = Hearsay.LandAt(s, Biome.Highlands), quarry = Hearsay.LandAt(s, Biome.Quarry);
            var best = s.Inventory.Slots.Where(x => x != null && x.Def.Tool == ToolType.Pickaxe).Select(x => x!.Def.Tier).DefaultIfEmpty(-1).Max();
            string tip = best switch
            {
                < 0 => "{cross}But you'll want a pickaxe with you! Where's your pickaxe?",
                0 => "{thinking}With that pickaxe you'll get copper and coal. Iron will just laugh at you, till you've got copper in your hand.",
                1 => "{happy}Copper pick? Then iron's yours. Gold wants an iron one.",
                2 => "{happy}Iron pick! Then gold and crystal will open up for you. The red and blue stones want gold.",
                3 => "{happy}With a gold pick there's hardly a stone that can say no. Only mithril, and that wants diamond.",
                _ => "{surprised}With THAT pickaxe? {laugh}Anywhere! The rock'll come out to meet you!",
            };
            if (hills == null && quarry == null) return L("{thinking}Not near here. Further along the valley, where the ground turns grey. {calm}You'll hear it. It sounds different under your boots.", tip);
            return L($"{{happy}}The {(quarry != null ? "quarry" : "highlands")}! {{calm}}That's {quarry ?? hills}.{(quarry != null && hills != null ? $" And there's highland {hills}, that's good for copper." : "")}", tip);
        }),
        Q(2, "sell_ore", Subject.Trade, "What would you give for my metal?", (s, v, _) =>
        {
            var want = s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).DistinctBy(d => d.Id).Where(d => s.OfferFor(v, d) > 0).OrderByDescending(d => s.OfferFor(v, d)).Take(2).ToList();
            return want.Count == 0
                ? L("{laugh}What metal? You don't even clink! {happy}Go and dig something up.")
                : L($"{{surprised}}Ooh, I heard that clink! {{happy}}{want[0].Name}, that's {s.OfferFor(v, want[0])}g apiece from me{(want.Count > 1 ? $", and {s.OfferFor(v, want[1])} for the {want[1].Name.ToLowerInvariant()}" : "")}. {{thinking}}But smelt it first if you can. Five ore and a coal make a bar, and a bar's worth more than its crumbs.");
        }),
        T(0, "metals", Subject.Story, "Copper's soft, iron's honest... what's silver?",
            "{thinking}Silver's vain, too, but it's shy about it. {happy}Tin's friendly. Tin will go with anybody. Put it with copper and you've got bronze, and bronze sings!",
            "{calm}And mithril. {shy}I've held it twice. It doesn't weigh anything. It's like holding a secret."),
        T(0, "loud", Subject.Talk, "ISN'T IT VERY LOUD IN HERE?",
            "{surprised}WHAT?",
            "{laugh}NO, I'M FINE, I HAD A SANDWICH!"),
        T(0, "listen", Subject.Fight, "How do you know when the metal's right?",
            "{happy}It tells you! Dull, dull, dull, and then it rings. {calm}You're not hitting it to make it flat. You're hitting it and asking.",
            "{thinking}It takes about ten years to hear the answer. {laugh}And then your ears are gone!"),
        T(0, "horse", Subject.Joke, "Do you shoe horses, too?",
            "{happy}All of them! Bess is my favourite, Old Tobin's Bess. {laugh}She lifts her own foot, and then she leans on me and goes to sleep.",
            "{thinking}There was a mule, once. {cross}We don't talk about the mule."),
        T(0, "mule", Subject.Joke, "What happened with the mule?",
            "{cross}I said we don't talk about it! {thinking}...{shy}It sat down. {surprised}On me! For an HOUR! {laugh}Brannock walked past, looked in, said 'Mule', and walked on!").Then("horse"),
        T(0, "coal", Subject.Farm, "I'm always running out of coal.",
            "{happy}Everybody is! It's in the grey rocks, black specks, you'll see it. Even an old pickaxe will do for coal.",
            "{calm}One for every bar, and a few to keep the lamp going. {thinking}Never go home with an empty bag if there's a rock on the way."),
        T(0, "joke", Subject.Joke, "Do smiths tell jokes?",
            "{happy}We've got one! What does a smith do when he's tired? {thinking}...He strikes! {laugh}HA! Strikes! With the hammer!").Asks(
            R(3, "(Groan loudly.)", "{laugh}That's the one! That's the noise! Father used to make exactly that noise!"),
            R(3, "I'll forge-t I heard that.", "{surprised}Forge... {laugh}FORGE-T! Oh, that's wicked! Brannock! {thinking}No, he won't laugh. I'm telling him anyway!"),
            R(2, "Is that the only one?", "{happy}It's the only one in the trade. {thinking}We've been busy.")),
        T(0, "nails", Subject.Story, "What do you make most of?",
            "{calm}Nails. Everybody wants a sword, and what they need's a nail. {happy}Look round {village}. Every door, every shutter. That's four thousand nails holding up everyone you know.",
            "{shy}I think about that when I can't sleep. It's very soothing."),
        T(0, "sword", Subject.Fight, "What makes a good sword?",
            "{thinking}That it comes home. {calm}That's all. I've made them pretty and I've made them ugly. {happy}The good ones are the ones that come back and want sharpening."),
        T(0, "winter", Subject.Sky, "This must be the warmest place in the village.",
            "{happy}It is! They all find some reason, about now. 'Oh, Dorran, my spoon's bent.' {laugh}Aldous brought in a spoon he'd bent himself! I could see the thumb marks! He'd brought a book to read while he waited!").Only(s => s.Clock.Season == Season.Winter),
        T(0, "summer", Subject.Sky, "How do you stand it in here in this heat?",
            "{sleepy}I start before the sun, and I keep a bucket. {happy}First I put the iron in it, and then my head.").Only(s => s.Clock.Season == Season.Summer),
        T(0, "rain", Subject.Farm, "Does the rain get at the iron?",
            "{cross}It's never done anything else! Oil your tools, wipe your blade, and hang things up. {calm}Rust isn't wicked. It's only patient.").Only(s => s.Weather == Weather.Rain),
        T(0, "hinge", Subject.Joke, "Why does your own door squeak?",
            "{shy}...The smith's door always squeaks. The baker's always got yesterday's bread, and Aldous can't find his glasses. {laugh}It's how you know we're busy!"),

        // ───────────────────────── A regular ─────────────────────────
        T(2, "father", Subject.Story, "Did your father teach you?",
            "{calm}He put a hammer in my hand when I was six and said, 'Hit that until it stops being a problem.' {laugh}It was a spoon! It took me all day!",
            "{happy}I've still got it. It's the worst spoon in the world. I eat my porridge with it every morning."),
        T(2, "apprentice", Subject.Farm, "Why haven't you got an apprentice?",
            "{thinking}I had a lad once, for a week. He was good! {cross}Then he said, 'What's it for?' I said, 'It's a hinge.' And he said, 'But what's it FOR?'",
            "{laugh}He's a philosopher now, in the city. He sends me his books. I've got them under the short leg of the bench."),
        T(2, "best_thing", Subject.Story, "What's the best thing you ever made?",
            "{thinking}Do you know, I'd say the bucket hook on the village well? {calm}Nobody's ever noticed it. It's just always there when you reach for it.",
            "{happy}What about you? What's the best thing you ever made?").Asks(
            R(3, "My first fence.", "{happy}Was it straight? {laugh}Of course it wasn't! That's why it's the best!"),
            R(3, "A really good stew.", "{surprised}That counts! {happy}Heat, time and something that wasn't anything before. That's smithing, that is, with carrots."),
            R(4, "Friends, mostly.", "{surprised}...Well. {shy}Go and stand over there, there's something in my eye. {laugh}It's a spark. It's a SPARK!")),
        T(2, "burns", Subject.Talk, "Don't you ever burn yourself?",
            "{laugh}Every day! Look, that's Tuesday. That's the gate. That one's a kettle. {happy}Aldous has his books, and I've got my arms."),
        T(2, "gold", Subject.Trade, "You don't like gold much, do you?",
            "{thinking}It's all right to look at. {cross}But it won't DO anything! You can't cut with it, you can't hang a door on it, and it wants everybody's eyes on it the whole time.",
            "{calm}Good for a pickaxe, mind you, once there's iron behind it. {wink}Like some people I could name."),
        T(2, "crooked_gate", Subject.People, "Is anybody ever hard to work for?",
            "{laugh}Aldous! He pays in advance and then writes down what I said while I was doing it. {happy}I've learned a lot about my language."),
        T(2, "sparks", Subject.Fight, "Do you get monsters in here at night?",
            "{surprised}In here? With the fire going? {laugh}They hate it! One of those slimes came in once by mistake. It took one look at the forge and apologised!",
            "{calm}Light and heat. If you're out there late, get to a torch and turn your back to it."),

        // ───────────────────────── A steady hand ─────────────────────────
        T(4, "hill", Subject.Heart, "Where's your father now?",
            "{calm}Up on the hill, across the water, next to my mother. {thinking}He'd been a big man, he'd filled that door. And at the end he'd sit where you're standing, and just hold the hammer. He didn't use it. He held it.",
            "{shy}I never asked him what happened. I thought there'd be time. {calm}That's my advice, if you want any. Ask."),
        T(4, "dream", Subject.Story, "If you could make anything at all, what would it be?",
            "{happy}Something that rings. {thinking}Everything I make is for keeping quiet. Hinges, latches, nails. {surprised}I'd like to make one thing that's meant to be loud!"),
        T(4, "singing", Subject.Joke, "Do you sing while you work?",
            "{laugh}Loudest in the valley! {happy}Ysolde says it scares off more monsters than her sword ever did. {thinking}She says it very often. {surprised}...Oh!"),
        T(4, "tongs", Subject.Heart, "Shall I hold the tongs for a bit?",
            "{surprised}Would you? {happy}There. No, thumb underneath. {calm}See, there's a kind of quiet when two people are doing the same job. You can't get it on your own, not for money.").Asks(
            R(4, "It's a loud sort of quiet.", "{laugh}It IS! {happy}That's what it is! It's a loud sort of quiet!"),
            R(4, "I like it here.", "{shy}Good. That's good. {calm}So does the iron. It's stopped spitting."),
            R(3, "My arm's getting tired.", "{laugh}Ha! Everybody's does! Mine did for eleven years! {happy}Put it down. You held it longer than the philosopher.")),
        T(4, "present_bars", Subject.Trade, "What are those bars on the shelf?",
            "{happy}Left over! I always make a bit more than I need, in case somebody says, 'You wouldn't happen to have...' {wink}You wouldn't happen to need some, would you?").Hands("iron_bar", 2),

        // ───────────────────────── A friend at the forge ─────────────────────────
        T(6, "old_smiths", Subject.Secret, "Who were the old smiths?",
            "{calm}Nobody knows. They were here before the valley had a name. They built those halls down there, and cast bells for them, and then one day they put their tools down and went.",
            "{thinking}They swept up first. That's what gets me. You go down there, and it's all in ruins, and there isn't one loose nail. {shy}You don't sweep up if you're running away."),
        T(6, "nail", Subject.Secret, "Have you worked out that nail yet?",
            "{surprised}Nearly! It's not in the iron. It's in the cooling. They didn't quench it, they let it get cold by itself. {happy}All night, I think. Somebody must have sat with it.",
            "{calm}Three hundred years without rust, because somebody sat up with a nail."),
        T(6, "scared", Subject.Heart, "Were you scared, as a boy, when he went under the hill?",
            "{thinking}I sat in here and kept the fire going. I thought, if it goes out, he won't find his way. {calm}Two nights. I was eleven.",
            "{shy}He came in, and he saw it was still lit. He put his hand on my head. {calm}He never lit it again himself. But he never let me stop, either."),
        T(6, "thanks", Subject.Heart, "You've been whistling all morning.",
            "{happy}Have I? {thinking}It's you, I think. You come in with mud on your boots and a bag full of rocks, and you say 'What's this?' {laugh}Nobody's asked me 'What's this?' since I was a boy asking it!"),

        // ───────────────────────── A right hand ─────────────────────────
        T(8, "sign", Subject.Heart, "Are you painting a new sign?",
            "{shy}It said 'Dorran, Smith'. There's always been that bit of room underneath. I thought it was just bad spacing.",
            "{happy}What would you want on it?").Asks(
            R(5, "'And friend.'", "{surprised}...'Dorran, Smith, and Friend'. {happy}That's the best sign there's ever been. {laugh}They'll all want to know who it is!"),
            R(5, "'Mind the mule.'", "{surprised}You... {laugh}You REMEMBERED the mule! Right! It's going up! In red!"),
            R(5, "'Hinges. Honestly.'", "{laugh}Iron's honest! {happy}'Dorran. Hinges. Honestly.' Oh, father would have liked that.")),
        N(8, "sign_up", Subject.Talk, "I saw the new sign!", (_, v, _) => SaidTo(v, "sign") switch
        {
            0 => L("{happy}'And Friend'! Five people have asked me who it is. {laugh}I say, 'Which one's muddy?'"),
            1 => L("{laugh}'Mind the Mule'! People come in sideways now! {happy}And then they ask, and I've got to tell them, and they've bought a pan by the time I'm done!"),
            _ => L("{happy}'Hinges. Honestly.' {thinking}Aldous says there ought to be a verb in it. {laugh}I said there's a hammer in it!"),
        }).Then("sign", days: 2),
        T(8, "proud", Subject.Heart, "What would he say, your father, if he came in now?",
            "{thinking}He'd look at the fire. He'd look at the tools on their hooks. He'd say, 'That one's crooked.' {happy}And he'd straighten it, and then he wouldn't let go of it for a while.",
            "{calm}And then he'd ask who the second hook's for."),
        T(8, "box", Subject.Secret, "What have you got in that box?",
            "{surprised}Shut the door! {shy}I've been putting this by, a crumb at a time. It turns up in with the other ore, if you look at every single piece. {happy}You should have it. You'd know what it's for.").Hands("mithril_ore", 2),

        // ───────────────────────── A partner at the anvil ─────────────────────────
        T(10, "bell_rings", Subject.Heart, "Do you ever ring the big bell yourself?",
            "{happy}Every new moon! I walk up there, and I ring it once, and I listen until it's stopped. {calm}It takes four minutes. You wouldn't think it, but if you hold your breath, it's four minutes.",
            "{shy}And then I say, 'Did you hear that?' {happy}He heard it."),
        T(10, "partner", Subject.Heart, "Partner!",
            "{laugh}PARTNER! {happy}Hold this! No, the other end! No, that's hot! {laugh}THERE you go!"),
    };
}
