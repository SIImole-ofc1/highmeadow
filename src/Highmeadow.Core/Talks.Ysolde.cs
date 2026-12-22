namespace Highmeadow.Core;

/// <summary>Talking to Ysolde: nine years of crypts, a field of tomatoes, and always the seat that faces the door.</summary>
public static partial class Talks
{
    static readonly Topic[] Ysolde =
    {
        Q(0, "boss", Subject.Fight, "Who's down there that I haven't met?", (s, _, rng) =>
        {
            if (Hearsay.Unbeaten(s, true, rng) is not { } b) return L("{surprised}You've had every one of them? {laugh}Then sit down! You tell ME!");
            return L($"{{thinking}}{b.Name}. {{calm}}{b.Where}", $"{{calm}}{b.Fight}", "{wink}It's all in the book in your bag. But books don't look at you to see if you were listening.");
        }),
        Q(0, "prowl", Subject.Fight, "What comes out at night around here?", (s, _, rng) =>
        {
            if (Hearsay.Unbeaten(s, false, rng) is not { } b) return L("{happy}Nothing you haven't sent home already. {calm}Which is when people get careless. So don't.");
            return L($"{{thinking}}Have you met a {b.Name.ToLowerInvariant()} yet? {{calm}}{b.When}", $"{{calm}}{b.Fight}", "{wink}There. That's cost me two good shirts to find out, and you've had it for nothing.");
        }),
        Q(0, "ruin", Subject.Place, "Where should I try my luck?", (s, _, _) =>
        {
            var c = Hearsay.Nearest(s, b => Dungeons.IsDungeon(b.Kind) && !s.BossesBeaten.Contains(b.Id));
            if (c == null) return L("{surprised}You've cleaned out everything I know of! {calm}Keep walking. The valley doesn't end, and neither do they.");
            string how = Dungeons.Tier(c) switch
            {
                0 => "{calm}A gentle one, as they go. Take food and a torch.",
                1 => "{thinking}That one's got teeth. Copper won't do. Iron, and a full bag of supper.",
                2 => "{calm}Not on an empty stomach. Not on a whim, and not without a gold blade or a good staff.",
                _ => "{cross}Not yet. {thinking}...You're going anyway, I can see it. {calm}Best steel you've got, best armour, and tell somebody. Tell me.",
            };
            return L($"{{thinking}}{Dungeons.Name(c)}. {{calm}}{Hearsay.Cap(Hearsay.Way(s, c.X + c.W / 2))}.", how);
        }),
        Q(2, "ready", Subject.Fight, "Do I look ready to you?", (s, _, _) =>
        {
            var mine = s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).ToList();
            var blade = mine.Where(d => d.Kind == ItemKind.Weapon).OrderByDescending(d => d.Damage).FirstOrDefault();
            int food = s.Inventory.Slots.Where(x => x != null && x.Def.Edible).Sum(x => x!.Count), torches = s.Inventory.TorchSlot[0]?.Count ?? 0;
            if (blade == null) return L("{surprised}Where's your blade? {cross}You're standing there with a hoe! {laugh}It's a very threatening hoe, but no.");
            if (food < 3) return L($"{{thinking}}{blade.Name}. Good. {{cross}}And {(food == 0 ? "nothing to eat" : "next to nothing to eat")}! {{calm}}It's never the first blow that gets you. It's the one after you should have had lunch.");
            if (torches == 0) return L($"{{thinking}}{blade.Name}, enough to eat... {{cross}}no torch. {{calm}}They're fond of people with no torch.");
            if (s.Health < s.MaxHealth / 2) return L("{cross}You're bleeding on my tomatoes. {calm}Sleep first. The crypt'll still be there. They're very patient, crypts.");
            return L($"{{thinking}}{blade.Name}. {food} bites to eat. Torches. Both your boots. {{happy}}You'll do.", "{wink}Now look at the door before you look at me.");
        }),
        T(0, "retired", Subject.Story, "Why did you give up crypts?",
            "{calm}My knees. {thinking}The damp. {wink}The hours were dreadful. {calm}Pick whichever one you like."),
        T(0, "tomatoes", Subject.Farm, "Why tomatoes?",
            "{thinking}They grow upwards, they don't move, and when they go red it's good news. {calm}In my old trade it was never good news."),
        T(0, "seat", Subject.Secret, "Do you always sit facing the door?",
            "{calm}Always. {wink}You're the fourth person today. Marigold came in backwards, carrying something, so she doesn't count.",
            "{thinking}Which way would you go, if it all went wrong? Right now. Quick.").Asks(
            R(3, "Out of the window.", "{happy}Good. You'd looked at it already. {calm}Most people say 'the door', and that's where the trouble's standing."),
            R(3, "Behind you.", "{laugh}Ha! {happy}That's what I'd have done, at your age. It isn't brave, but it's very sensible."),
            R(2, "What do you mean, went wrong?", "{calm}Bless you. {happy}Keep that, if you can. I'll do the windows.")),
        T(0, "skeletons", Subject.Fight, "What are skeletons really like?",
            "{thinking}Tidy. {calm}I once moved a candlestick, just to see. It followed me for three rooms. It didn't want to fight me. {laugh}It wanted the candlestick back!"),
        T(0, "roll", Subject.Fight, "How do I dodge?",
            "{calm}You roll. Tuck your head in, and go. {happy}Not away from it. Everyone rolls away, and gets the next one in the back. Roll past it.",
            "{wink}Then you're behind it, and it has to have a think."),
        T(0, "shield", Subject.Fight, "What about the ones with shields?",
            "{calm}The shield takes your first blow and splits. So make the first one count for nothing. A tap. {happy}Then hit it as if you meant it."),
        T(0, "swords", Subject.Story, "You lost three swords?",
            "{calm}In a castle east of here. {wink}Careless of me. {thinking}If you find one, keep it. I've got a very good watering can now."),
        T(0, "joke", Subject.Joke, "Do adventurers have jokes?",
            "{calm}One. How many people does it take to clear a crypt? {thinking}...Two. One to go in, and one to say 'I told you so'.").Asks(
            R(3, "Which one were you?", "{happy}We took turns. {calm}...That's a good question. Nobody ever asks that."),
            R(2, "That's not very cheerful.", "{laugh}You should hear the one about the well!"),
            R(3, "I told you so.", "{surprised}... {laugh}HA! Oh, very quick. Very quick!")),
        T(0, "rain", Subject.Sky, "You don't mind the rain?",
            "{calm}It's coming from above and it's only water. {happy}You've no idea how refreshing that is.").Only(s => s.Weather == Weather.Rain),
        T(0, "winter", Subject.Farm, "What do you do without tomatoes in winter?",
            "{calm}I've eleven jars of them. I line them up and look at them. {thinking}I could be persuaded to part with one. {wink}Not today.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "summer", Subject.Farm, "The tomatoes look wonderful!",
            "{happy}Don't they? {calm}Fourteen plants, and I've got my back to a wall and a clear view of every one. {laugh}It's the best defended vegetable patch in the valley.").Only(s => s.Clock.Season == Season.Summer),
        T(0, "night_owl", Subject.Talk, "You're up late.",
            "{calm}Somebody's got to be. {thinking}You get used to taking the second watch. Then there's no first watch and no third, and you're still doing the second.").Only(s => s.Clock.Minutes is >= 19 * 60 or < 5 * 60),
        T(0, "scar", Subject.Story, "How did you get that scar?",
            "{thinking}Dragon. {calm}...Bread knife. {laugh}I was making a sandwich, and I was looking at the door!"),

        // ───────────────────────── The curious one ─────────────────────────
        T(2, "first", Subject.Story, "What was your first crypt like?",
            "{laugh}Short! I went in with a borrowed sword and a hat with a feather in it. A bat got the feather. {happy}I came out faster than I went in, and I told everyone it had been a draw.",
            "{calm}And then I couldn't sleep. And in the morning I went back for the feather."),
        T(2, "bosses", Subject.Fight, "How do you fight something three times your size?",
            "{calm}You don't fight it. You wait for it to make a mistake, and you're there. {thinking}They all flash, or breathe in, or lift something. Every single one. They can't help it. They're proud.",
            "{happy}So let it finish. Count one. And then it's your turn."),
        T(2, "summons", Subject.Secret, "Is it true some of them have to be called?",
            "{thinking}Fifteen that I know of. They sleep out there, under the valley, and there's a thing for each of them that wakes it. You'd have to make it yourself. {calm}Your book of beasts has what goes into each.",
            "{cross}And don't do it next to the village."),
        T(2, "fear", Subject.Fight, "Were you ever frightened?",
            "{calm}Every time. {happy}That's what it's for. It's the bit of you that's paying attention.").Asks(
            R(3, "I'm frightened, too.", "{happy}Good. {calm}Then I don't have to worry about you half as much."),
            R(2, "I'm never frightened.", "{thinking}Hm. {calm}Then take somebody with you who is."),
            R(3, "What do you do about it?", "{calm}I say hello to it. 'Oh, there you are.' {happy}It hates that. It wants to be a surprise.")),
        T(2, "magic", Subject.Fight, "Sword or staff?",
            "{calm}Both. A staff keeps them off you, and a sword tells them why. {thinking}Frost first, it slows them down. Then you've got all the time in the world.",
            "{wink}I never had the patience for staffs, myself. I like to be introduced."),
        T(2, "spiders", Subject.Fight, "I hate spiders.",
            "{calm}Everybody does. That's why they do so well. {thinking}The little ones run in and out again, so stand still and let them come to you. The big ones glow red. {cross}When it's red, move.",
            "{happy}If you get stuck in a web, stay calm. It's two seconds. {wink}They're long ones."),
        T(2, "quiet", Subject.Talk, "Don't you miss it?",
            "{thinking}I miss the soup. You've no idea how good soup is after two days underground. {calm}You can't get it to taste like that up here. I've tried. {happy}I've even tried eating it in the cellar."),

        // ───────────────────────── A student ─────────────────────────
        T(4, "wyn", Subject.Heart, "What was Wyn like?",
            "{happy}Late. For everything. {calm}Whistled on the stairs, so I'd know who it was. Never once carried the right key. Never once left without me.",
            "{thinking}There's a sort of person who makes you braver just by being bad at packing."),
        T(4, "habit", Subject.Secret, "Why do you count the steps?",
            "{shy}Was I doing it out loud? {calm}Eleven to your gate. Twenty-six to the fountain. Four to the cellar, and the third one creaks.",
            "{thinking}You don't stop. I've tried. {happy}So now I do it for my own pleasure. It was thirty-one to the bakery, and I've got it down to twenty-eight."),
        T(4, "hands", Subject.Fight, "Show me something you never showed anyone.",
            "{thinking}Hm. {calm}All right. When you're down to your last bit of strength, everyone grips harder. {happy}Let go. Not all the way. As if you were holding a bird.",
            "{calm}You'll be faster, and it'll surprise it. {wink}It'll surprise you, too."),
        T(4, "kids", Subject.People, "Would you teach other people?",
            "{thinking}The young ones ask. I tell them to go and weed the tomatoes first. {calm}The ones who are cross about it go home. {happy}And the ones who do it, and then ask why, those I give a stick."),
        T(4, "draught", Subject.Fight, "What's in the bottle?",
            "{calm}That's for you. You came by last week holding your side, and you said it was nothing. {cross}It's never nothing. {happy}Drink it when you've got one heart left, and not when you've got none.").Hands("heal_draught", 2),

        // ───────────────────────── A sparring partner ─────────────────────────
        T(6, "stone", Subject.Heart, "What does it say on the stone?",
            "{calm}Nothing. I'd no chisel. {thinking}I sat there, and I tried to think what you'd put, and all I could think of was 'Late again'.",
            "{shy}...{laugh}Wyn would have loved that. I nearly did it with the pommel."),
        T(6, "sleep", Subject.Heart, "Do you still have bad dreams?",
            "{calm}Fewer. {thinking}It used to be the stairs. Every night, the same stairs, going down, and I'd know. {happy}Now sometimes I'm going down them and there's somebody in front of me, falling over the bottom step.",
            "{wink}You really must learn to look where you're going."),
        T(6, "again", Subject.Fight, "Would you do it all again?",
            "{thinking}The crypts? No. {calm}The company? {happy}Every day of it. Even the last one.").Asks(
            R(4, "I'd have liked to know Wyn.", "{happy}You'd have been unbearable together. {calm}You'd have been out of bread by the first evening, both of you, and I'd have had to carry everything."),
            R(4, "You've got company now.", "{surprised}... {shy}So I have. {happy}So I have. Mind the step."),
            R(3, "What was the best day?", "{thinking}There was one, by a lake. Nothing happened. We dried our socks. {calm}...Yes. That was it. That was the best one.")),
        T(6, "notch", Subject.Story, "What are the notches on your doorpost?",
            "{thinking}Every time somebody I've taught comes home. {calm}Those low ones are from the first year. That one's Anders. That one's the girl with the red scarf.",
            "{happy}And all of these are you. {laugh}I'm going to need a new door!"),

        // ───────────────────────── A comrade ─────────────────────────
        T(8, "kettle", Subject.Heart, "The kettle was on when I got back.",
            "{calm}It's always on. {shy}I tell myself it's for me. {thinking}I've had so much tea this year that I can hear it when I walk."),
        T(8, "trust", Subject.Heart, "You sat with your back to the door today.",
            "{surprised}Did I? {thinking}...{surprised}I did. {calm}The whole time? {shy}Well.",
            "{happy}You were facing it. I suppose I thought it was covered."),
        T(8, "sword_you", Subject.Fight, "What would you tell yourself, at twenty?",
            "{calm}Bring more cheese. Leave the feather. {thinking}And when somebody whistles on the stairs, whistle back. {happy}Every time. Even if you're cross."),
        T(8, "luck", Subject.Fight, "What's this for?",
            "{shy}I made it from the last of the sunflowers. {calm}It's not that I think you need the luck. {wink}It's that I think THEY do, and I'd rather you had it than them.").Hands("luck_brew", 2),

        // ───────────────────────── A sworn companion ─────────────────────────
        T(10, "left", Subject.Heart, "I'll take the left.",
            "{happy}I know you will. {calm}Do you know, I went to market yesterday, and I kept to the right all the way there. There was nobody on my left. {laugh}I left room anyway!"),
        T(10, "whistle", Subject.Heart, "(Whistle on the stairs.)",
            "{surprised}...",
            "{happy}(She whistles back.)"),
    };
}
