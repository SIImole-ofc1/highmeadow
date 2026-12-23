namespace Highmeadow.Core;

/// <summary>Talking to Baba Yaga: older than the mountains, up since the year of the two moons, and fond of dumplings.</summary>
public static partial class Talks
{
    static readonly Topic[] BabaYaga =
    {
        // ───────────────────────── Anybody may ask ─────────────────────────
        Q(0, "brew", Subject.Food, "What could I brew with what I've got?", (s, _, rng) =>
        {
            var can = Hearsay.CanBrew(s);
            if (can.Count > 0)
            {
                var d = can[rng.Next(can.Count)];
                string more = can.Count > 1 ? $" {{wink}}And there's {Hearsay.A(can.First(x => x != d))} in there, too, if you shake it." : "";
                return L($"{{thinking}}Turn it out. All of it. {{surprised}}Oh! {{happy}}You're carrying {Hearsay.A(d)} about, and you don't even know it. {{calm}}Into the cauldron with it.{more}", $"{{calm}}{Witchcraft.Potion(d.Id)?.Effect}");
            }
            var brew = RecipeDb.All.Where(r => r.Station == Station.Cauldron && Witchcraft.Potion(r.Output) != null).ToList();
            var one = brew[rng.Next(brew.Count)];
            return L($"{{thinking}}Turn it out. {{cross}}String. Crumbs. Ambition. {{calm}}Bring {Hearsay.Needs(one.Needs.Select(n => (n.Item, n.Count)))}, and there's {Hearsay.A(one.Def)} in it.", $"{{calm}}{Witchcraft.Potion(one.Output)?.Effect}");
        }),
        Q(0, "calls", Subject.Fight, "What sleeps under the valley?", (s, _, rng) =>
        {
            var left = Summons.All.Where(d => s.Counter("beast:" + d.Boss.ToString().ToLowerInvariant()) == 0).ToList();
            if (left.Count == 0) return L("{surprised}Nothing that hasn't met you. {laugh}Fu-fu-fu! You've had them all up, and sent them all back down! {happy}They complain about it, you know. I hear them through the floor.");
            var one = left[rng.Next(left.Count)];
            return L($"{{thinking}}{one.Name}, {one.Epithet}. {{calm}}{Hearsay.Cap(one.Calls)}. Snoring.",
                $"{{thinking}}It'd wake for a {one.ItemName.ToLowerInvariant()}. {Hearsay.Cap(Hearsay.Needs(one.Needs))}. {{wink}}You didn't hear it from me. And not near my hut!");
        }),
        Q(0, "fortune", Subject.Secret, "Will you tell my fortune?", (s, v, rng) =>
        {
            var see = new List<string>
            {
                Hearsay.Tomorrow(s) switch
                {
                    Weather.Rain => "{thinking}I see water. {surprised}It's coming from above! {calm}Tomorrow. All day. {wink}Bring a hat.",
                    Weather.Snow => "{thinking}I see feathers, thousands of them, and no bird. {calm}Tomorrow. Wear two socks. On each foot.",
                    _ => "{thinking}I see a great yellow eye, wide open, looking straight at you. {calm}All day tomorrow. {wink}Wear a hat.",
                },
            };
            if (Hearsay.NextBirthday(s, v) is { Days: > 0 and < 8 } b)
                see.Add($"{{thinking}}I see a candle. {{calm}}And somebody who's telling everybody not to make a fuss. {b.Who.Name}. {{wink}}{Hearsay.Cap(b.Days == 1 ? "tomorrow" : $"in {b.Days} days")}. Make a fuss.");
            if (Hearsay.Field(s).Ripe is > 0 and var ripe)
                see.Add($"{{thinking}}I see something of yours, standing in a field. It's ready. It's been ready for a while. {{cross}}It's sulking. {{calm}}{Hearsay.Cap(Hearsay.Many(ripe, "of it", "of them"))}.");
            if (GameClock.DaysPerSeason - s.Clock.Day is <= 6 and var end)
                see.Add($"{{thinking}}I see your field, lying down. {{calm}}{(end == 0 ? "Tonight" : $"In {Hearsay.Many(end + 1, "day", "days")}")}. {{wink}}That isn't magic, little dove. That's the calendar.");
            if (Hearsay.Nearest(s, x => Dungeons.IsDungeon(x.Kind) && !s.BossesBeaten.Contains(x.Id)) is { } hall)
                see.Add($"{{thinking}}I see a great door, and something behind it that's never heard your name. {{calm}}{Hearsay.Cap(Hearsay.Way(s, hall.X + hall.W / 2))}. {{wink}}It could stand to hear it.");
            see.Add($"{{thinking}}I see a purse, with {s.Gold:N0} gold in it. {{surprised}}It's YOURS! {{laugh}}Fu-fu! {{wink}}I looked while you were wiping your feet.");
            return L(see[rng.Next(see.Count)]);
        }),
        Q(0, "look", Subject.Talk, "How do I look?", (s, _, rng) =>
        {
            var on = Enum.GetValues<ClothingSlot>().Select(x => ClothingDb.Get(s.Look.Worn(x))).OfType<ClothingDef>().ToList();
            var magic = on.Where(c => c.Magic && !c.Earned).ToList();
            if (magic.Count >= 3) return L("{surprised}Like one of us! {laugh}The frogs bowed when you came up the path, did you see? {happy}You could turn a head in that. Clean off.");
            if (magic.Count > 0) return L($"{{happy}}The {magic[rng.Next(magic.Count)].Name.ToLowerInvariant()}! {{calm}}It's settled in. It's stopped looking for the door. {{wink}}The rest of you looks like laundry.");
            if (s.Look.Hat.Length == 0) return L("{cross}Bareheaded! {thinking}With all those thoughts in there, and nothing to keep them in. {wink}I've something for that. It only whispers on Tuesdays.");
            var one = on[rng.Next(on.Count)];
            return L($"{{thinking}}Hm. The {one.Name.ToLowerInvariant()}. {{calm}}Good honest stitches. No opinions. It'll never do anything for you, and it'll never do anything to you. {{wink}}How dull for you both.");
        }),
        T(0, "age", Subject.Joke, "How old are you, really?",
            "{cross}What a question. {thinking}Let me see. There was the ice. Then there was that business with the mountains. {calm}Then it got noisy.",
            "{laugh}I stopped counting when I ran out of toes. And I'd borrowed some."),
        T(0, "legs", Subject.Story, "Why has your hut got chicken legs?",
            "{calm}It grew them. {cross}I went to bed in a respectable house! {thinking}That is, I didn't go to bed. But I'd shut the curtains.",
            "{laugh}And in the morning I open the door, and there's no step. There's a VIEW."),
        T(0, "cat", Subject.Story, "Where's your cat? Witches have cats.",
            "{sad}He left. {calm}He said the hours were bad. He's got a bakery in the next valley now, with his name over the door. 'Soot and Sons.' {cross}He hasn't got any sons!",
            "{shy}...I have his card. If you're ever passing. The poppy seed ones."),
        T(0, "elbows", Subject.Joke, "Do you really eat children?",
            "{cross}Who's been saying that? {calm}One came to the door once, and I asked it in for supper. {thinking}I meant WITH me. {sad}They never let you finish a sentence."),
        T(0, "smell", Subject.Joke, "What do I smell of?",
            "{thinking}Fu-fu-fu... {happy}Wet dog. Radishes. A little bit of thunder. {calm}And good intentions. It's all right. It washes out."),
        T(0, "pot", Subject.Food, "What's in the cauldron?",
            "{wink}Guess.").Asks(
            R(3, "A potion of terrible power.", "{laugh}It's LAUNDRY! {thinking}...Though you're not wrong. I'd stand back when the socks come up."),
            R(2, "Soup?", "{happy}Soup! {thinking}With something in it. {surprised}There's always something in it. {calm}Don't look, and it doesn't look."),
            R(3, "...Somebody?", "{surprised}How dare you! {calm}He's only having a bath. {laugh}Ivan! Say good evening to the farmer!")),
        T(0, "own_pot", Subject.Trade, "Could I have a cauldron of my own?",
            "{calm}Buy mine. Or make one: five bars of iron and three lumps of coal. {thinking}Any fool with a hammer can do it. It's what you put in it that counts.",
            "{wink}And talk to it. An iron pot that's ignored turns everything into gravy."),
        T(0, "frog_hat", Subject.Joke, "What happens if you sell a frog a hat?",
            "{cross}It comes back for the gloves. {thinking}Then it wants a cane. And one evening you come home, and it's in your chair, and it asks you when supper is. {sad}And you hear yourself saying, 'At seven, sir.'"),
        T(0, "swamp", Subject.Secret, "Why shouldn't I thank a swamp?",
            "{calm}Because it'll say, 'You're welcome.' {thinking}...And then you are. {wink}For ever."),
        T(0, "gold", Subject.Trade, "Why do you only take gold?",
            "{thinking}It used to be firstborns. {cross}Do you know how much a firstborn eats? {calm}And then they want to know where everything comes from. {happy}Gold just lies there. I could look at it for hours."),
        T(0, "curse", Subject.Secret, "Do you put curses on people?",
            "{happy}By appointment! {wink}The first one's free. Who shall it be?").Asks(
            R(3, "The crows on my field.", "{surprised}The crows? {sad}I've tried. {cross}They ENJOYED it. They brought their friends."),
            R(3, "Nobody.", "{thinking}Nobody. {laugh}Fu-fu-fu! He's had that coming for years, that Nobody! {wink}Always the one who left the gate open."),
            R(2, "My rooster. He crows at five.", "{happy}Done! {calm}He'll crow at ten past. {thinking}Don't ask for more. I've seen you at six.")),
        T(0, "riddle", Subject.Joke, "Ask me a riddle!",
            "{happy}Oh, I like you. {thinking}It has a mouth, and it never eats. It has a bed, and it never sleeps. {wink}What is it?").Asks(
            R(3, "A river.", "{cross}You've heard it before. {thinking}...You haven't? {happy}You haven't! {calm}I'll have to get out the good ones. I haven't needed the good ones since the monks."),
            R(4, "You.", "{surprised}I beg your... {thinking}A mouth... never sleeps... {laugh}FU-FU-FU! {happy}No, no. Leave it. That's the answer from now on. I eat, though!"),
            R(2, "I don't know.", "{calm}Good. {happy}People who say that live twice as long. A river, little dove. Listen for it, it'll be ever so pleased you know.")),
        T(0, "broom", Subject.Secret, "Is that a flying broom?",
            "{calm}It's a broom that flies. {cross}Don't stare. It's shy about it. {thinking}It doesn't carry just anybody. It dropped a bishop once.",
            "{wink}Do an old woman a favour or two, some day, and we'll see what it says."),
        T(0, "rain", Subject.Sky, "Isn't this rain dreadful?",
            "{surprised}Dreadful? {happy}It's a concert! Listen. That's the bass, under the lily. {cross}And that one's flat. He's always flat. {calm}But he does it with such feeling."),
        T(0, "snow", Subject.Sky, "Don't its feet get cold, in the snow?",
            "{shy}...I knit. {calm}It's two very long stockings. It takes me till spring. {laugh}And by then it's stepped out of the first one!").Only(s => s.Clock.Season == Season.Winter),
        T(0, "nesting", Subject.Joke, "Is the hut sitting down?",
            "{cross}It's nesting. {thinking}Every spring. It finds a rock it likes, and down it goes, and for a week I've got to climb out of the window.",
            "{sad}It's never hatched. {happy}But it's a very warm rock.").Only(s => s.Clock.Season == Season.Spring),
        T(0, "leaves", Subject.Joke, "What was that crash?",
            "{sad}My good cups. {cross}It kicks the leaves about! At its age! {thinking}It thinks I'm asleep. {happy}I hold on to the stove, and I let it."
            ).Only(s => s.Clock.Season == Season.Fall),
        T(0, "night", Subject.Sky, "Aren't you ever frightened, out here at night?",
            "{laugh}Fu-fu! Of what? {calm}I'm what the others are frightened of. {thinking}It's restful. Nobody comes up behind you, if you're the one behind."
            ).Only(s => s.Clock.Minutes is >= 20 * 60 or < 5 * 60),

        // ───────────────────────── A customer ─────────────────────────
        T(2, "visitors", Subject.Story, "Do many people come out here?",
            "{thinking}It used to be heroes. One every Thursday. 'O Grandmother, I seek the such and such.' {cross}Not one of them ever wiped his boots.",
            "{calm}Now it's farmers. Well. It's you. {happy}You said good evening. The hut talked about it for a week."),
        T(2, "dove", Subject.Heart, "Why do you call me little dove?",
            "{thinking}Because you came straight here, over all that marsh, with your head bobbing. {happy}And you looked at everything twice, and you left a bit of straw."),
        T(2, "left_leg", Subject.Secret, "What's the matter with the left leg?",
            "{cross}It wants to go to the sea. {calm}The right one's happy here. It likes mud. {thinking}So at night, when it thinks I'm busy, the left one takes one step west. And in the morning the right one takes it back.",
            "{sad}Four hundred years. We've worn a hole."),
        T(2, "toad", Subject.Story, "Did you really turn a farmer into a toad?",
            "{cross}He was rude to the hut! {calm}I only said, 'You'd make a better toad.' {thinking}And I was right. {happy}He's third lily from the left. Wave. He likes it when they wave."),
        T(2, "sew", Subject.Story, "Who taught you to sew spells?",
            "{thinking}One of my sisters. {calm}You catch the spell when it's young, you don't pull the thread too tight, and you never, ever hum. {cross}It gets into the cloth. I've a cape here that only does waltzes."),
        T(2, "learn", Subject.Farm, "Could I learn magic?",
            "{surprised}Learn it? {calm}You take a dry little crumb, and you put it in the mud, and you give it water, and you go away. And you come back, and it's SOUP. {thinking}And you ask me if you could learn magic.",
            "{wink}The other sort's only faster."),
        T(2, "ivan", Subject.Joke, "Who's Ivan?",
            "{calm}He's in the bath. {thinking}He came to slay me in the spring of the long mud. He was so dirty. I said, 'Not like that, you're not.' {happy}He's been in ever since. He does the crossword."),
        T(2, "moons", Subject.Sky, "What was the year of the two moons?",
            "{calm}What it sounds like. There was the big one, that you know. And there was a little one. {thinking}It couldn't keep up.",
            "{shy}...That's all. It's a long time ago. {cross}Haven't you got turnips?"),

        // ───────────────────────── Amusing ─────────────────────────
        T(4, "sisters", Subject.Story, "You've got sisters?",
            "{calm}Two. {thinking}We're all called Baba Yaga. Our mother had one good idea, and she used it three times.",
            "{happy}The eldest's in the mountains. She's the wind, mostly, these days. {cross}And the youngest lives by the sea, and we don't speak of her."),
        T(4, "afraid", Subject.Secret, "Is there anything you're afraid of?",
            "{thinking}Hm. {calm}People who are never afraid of anything. They break things. {wink}And moths. In the wool. What about you, little dove?").Asks(
            R(3, "You, a little.", "{happy}As you should be! {calm}...How much is a little? {shy}You needn't be. Don't tell the others."),
            R(4, "Being forgotten.", "{calm}Ah. {thinking}...{happy}Then come here by the front, always, and stamp. The marsh never forgets a foot. It's still got the giants'."),
            R(3, "That something happens to my farm.", "{calm}Something will. {happy}It always does. It's called Wednesday. {thinking}And you'll be out there on Thursday with a bucket. I've seen it.")),
        T(4, "king", Subject.Story, "Did you really dance with the King under the castle?",
            "{happy}Three times! He'd still got his cheeks. {thinking}And he said, 'Stay.' And I said, 'I've left something on the stove.'",
            "{sad}...I really had left something on the stove. {laugh}He didn't believe me either!"),
        T(4, "toad_back", Subject.Joke, "Couldn't you turn him back?",
            "{calm}I offered. He thought it over for a whole summer. {thinking}He's got a wife. He's got a lily. He hasn't got a mortgage. {happy}He said, 'I'll stay as I am, thank you,' and he ate a fly at me."),
        T(4, "tonic", Subject.Fight, "What's that you're writing on the bottles?",
            "{calm}Your name. {cross}Don't look like that! It's so that nobody else drinks them. {thinking}You wave that staff about till you're grey in the face. I've seen it from the roof. {happy}Take them with you. Little sips."
            ).Hands("mana_tonic", 3),
        T(4, "kind", Subject.Heart, "You're kinder than you pretend to be.",
            "{surprised}Take that back! {cross}I've a REPUTATION! {thinking}It took me nine hundred years, that reputation. {shy}...Who else have you told?"),

        // ───────────────────────── Little dove ─────────────────────────
        T(6, "sea", Subject.Heart, "Who lives by the sea?",
            "{calm}...My little sister. {thinking}Two hundred years, we haven't spoken. Do you know what about? Dumplings. She tasted mine, and she put down the spoon, and she said, 'A little more salt, perhaps.'",
            "{sad}The hut was always fonder of her. {cross}So now you know, and you can tell me what I should do about it. You're so clever.").Asks(
            R(5, "Write to her.", "{cross}Write to her! {thinking}And what would I put? {calm}...What would I put, though? {shy}Have you got a pen? Not that I'd use it."),
            R(5, "Send her some dumplings.", "{surprised}Send her... {thinking}With MORE salt? {calm}...Or with exactly as much. {happy}Oh, that's wicked. {shy}The heron owes me a favour."),
            R(5, "Let the hut decide.", "{thinking}Let the hut... {surprised}...You're mad. {calm}It'd be halfway there by midnight. {shy}...I should put the cups away.")),
        T(6, "no_sleep", Subject.Secret, "Don't you miss sleeping?",
            "{calm}Somebody has to sit up. {thinking}...{shy}The little moon. It fell. Nobody saw it but me. It's in the bog, behind the hut, where it's soft.",
            "{calm}It's afraid of the dark. {happy}So I sit by it, and I tell it things, till it's light. That's all. {cross}You needn't make a face about it."),
        T(6, "young", Subject.Story, "Were you ever young?",
            "{thinking}For an afternoon. {happy}It was lovely. I'd a red scarf, and I stole a horse. {calm}Then it was evening, and I noticed that the horse was somebody's uncle."),
        T(6, "future", Subject.Secret, "Can you really see the future?",
            "{calm}Everybody can. You put a seed in the ground, and you put the pumpkin money in the drawer in your head. {thinking}I only see a little further round the corner.",
            "{shy}You're in rather a lot of it. {cross}Wipe your feet."),

        // ───────────────────────── An apprentice ─────────────────────────
        N(8, "sister_wrote", Subject.Heart, "Any news from the sea?", (_, v, _) => SaidTo(v, "sea") switch
        {
            0 => L("{calm}It took me four nights. Do you know what I wrote, in the end? 'More salt, then.' {thinking}Three words. I nearly didn't sign it.",
                "{surprised}And there was a gull on the sill this morning! {happy}Look. It's her writing. 'No. I was wrong. It was the pepper. Come to supper, you old boot.' {laugh}The PEPPER!"),
            1 => L("{calm}The heron came back. With the plate. {thinking}Empty. {surprised}LICKED!",
                "{happy}And there's a note. 'How dare you. They were perfect. Come and make them here, there's something wrong with my stove.' {shy}...There's nothing wrong with her stove."),
            _ => L("{surprised}It RAN! All night! I had to hold on to the chimney! {thinking}And then it stopped, and there was this noise. In, and out. In, and out.",
                "{happy}And she was sitting on her step with two spoons. {calm}She said, 'What kept you?' {laugh}We were back by morning. Look at its feet. Look! SAND!"),
        }).Then("sea", -1, 4),
        T(8, "never_turned", Subject.Heart, "Why did you never turn me into anything?",
            "{thinking}I did think about it. The first day. {calm}Something with a tail.",
            "{happy}And then you asked how I was. {shy}I'd got my hand up already. I had to pretend I was waving."),
        T(8, "tiptoe", Subject.Joke, "Why's the hut on tiptoe?",
            "{happy}It's looking over the trees, for you. {cross}It does it every evening now, and the soup runs down to one side. {thinking}I've started laying your bowl at the low end."),
        T(8, "dumplings", Subject.Food, "Is that smell dumplings?",
            "{happy}Sit! {calm}No, not there, that's Ivan's. {thinking}There's one in there with a button in it, for luck. Mind your teeth.",
            "{shy}Is it... {cross}don't be polite. Is it enough salt?").Hands("dumplings", 3).Asks(
            R(5, "It's perfect.", "{happy}Two hundred years! {laugh}Two hundred years I've waited for somebody to say that with their mouth full!"),
            R(5, "A little more, perhaps.", "{surprised}... {cross}... {laugh}FU-FU-FU! {happy}Oh, you're family. Nobody else would dare. Pass me the jar."),
            R(4, "I've found the button!", "{happy}Then you've a year of luck, and I'm missing it off my sleeve. {thinking}Give it here. {wink}The button. You can keep the luck.")),
        N(8, "little_moon", Subject.Secret, "How's the little moon?", (s, _, _) => s.Clock.Minutes is >= 20 * 60 or < 5 * 60
            ? L("{calm}Shh. It's just gone off. {thinking}Come round the back, on your toes. There. Under the reeds. You see it, how it goes brighter when it breathes?",
                "{shy}I've told it about your farm. It asks for the one with the goats and the awning, every single night.")
            : L("{calm}Asleep, it's day. {happy}I've told it about your farm. It asks for the one with the goats and the awning, every single night. {thinking}It says it'd like to see a turnip.",
                "{wink}Come by after dark some time, and I'll show you.")),

        // ───────────────────────── Kin of the hut ─────────────────────────
        T(10, "kin", Subject.Heart, "There's something scratched into your doorframe.",
            "{calm}That's your name. {thinking}I didn't do it. {happy}It did it itself, with its big toe. It's spelt it wrong. {shy}Don't say anything. It was up all night.",
            "{calm}There's only ever been the three of us in that doorframe. {happy}It's a good wide door."),
        T(10, "slept", Subject.Heart, "You look different today.",
            "{surprised}I SLEPT! {thinking}The little one said, 'You go. I'm not frightened any more, there's a lamp over at the farm.' {calm}And I sat down, only for a moment.",
            "{happy}One whole hour. I dreamt about your turnips. {shy}So. Leave that lamp on, little dove."),
    };
}
