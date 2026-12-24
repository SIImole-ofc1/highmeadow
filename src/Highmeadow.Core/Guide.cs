using System.Text.RegularExpressions;

namespace Highmeadow.Core;

/// <summary>
/// What a line of the guide is: a heading, words, a numbered step, a point, a tip, a key and what it does; or something
/// the page fills in for itself: how things stand with the four girls, or how to beat each boss of a kind.
/// </summary>
public enum GuideKind { Head, Say, Step, Point, Tip, Key, Girls, Bosses }

/// <summary>A line of the guide. <paramref name="Key"/>: the key it's about, or which bosses.</summary>
public sealed record GuideLine(GuideKind Kind, string Text, string Key = "");

/// <summary>One chapter of the guide, with the picture on its card and what it's about in a few words.</summary>
public sealed record GuidePage(string Id, string Part, string Name, string Icon, string About, params GuideLine[] Lines);

/// <summary>
/// The guide in the backpack: how to play, in plain words, one thing at a time. An item's id in curly brackets stands for its
/// name, so that the guide always calls things what they're called.
/// </summary>
public static partial class Guide
{
    static GuideLine H(string t) => new(GuideKind.Head, t);
    static GuideLine S(string t) => new(GuideKind.Say, t);
    static GuideLine N(string t) => new(GuideKind.Step, t);
    static GuideLine P(string t) => new(GuideKind.Point, t);
    static GuideLine T(string t) => new(GuideKind.Tip, t);
    static GuideLine K(string key, string t) => new(GuideKind.Key, t, key);

    public static readonly IReadOnlyList<GuidePage> All = new GuidePage[]
    {
        // ───────────────────────── To begin with ─────────────────────────
        new("start", "To begin with", "Your first days", "hoe", "What to do first, step by step",
            N("Choose the hoe (the keys 1 to 0, or the mouse wheel), aim at the grass near your cabin and press C. That tills a patch."),
            N("Choose your seeds and press C over the tilled patch. Hold C and walk, and you sow as you go."),
            N("Choose the watering can and water every patch. Do it again each day: a crop only grows in a night after it was watered."),
            N("Fell a few trees with the axe and break some rocks with the pickaxe. Nearly everything is made of wood and stone."),
            N("Press Tab, open Craft and make a {workbench} and a {chest}. Choose them and press C to set them down. Better tools are made at the workbench."),
            N("Walk to the village and say hello to everybody. Tobiah at the market stand buys whatever you bring, from six in the morning till seven at night."),
            N("In the evening press E at the bed in your cabin. Sleeping saves the game, mends all your hearts and gives you your strength back."),
            T("Take it slowly. The valley never ends, and nothing in it runs away from you.")),

        new("keys", "To begin with", "The keys", "journey_book", "What every button does",
            K("W A S D", "Walk. Hold Shift to run."),
            K("C", "Use what's in your hand: till, water, chop, fight, eat."),
            K("E", "Talk, open, pick up, harvest, go in, sit down."),
            K("Space", "Jump, over bushes, fences and little streams too."),
            K("Ctrl", "Roll out of the way. Nothing hits you in the middle of a roll."),
            K("Tab", "Your backpack: things, crafting, building, clothes, people."),
            K("L", "Your quests."),
            K("K", "Level up: spend your skill points."),
            K("P", "Superpowers. You use them with F, R, B and Y."),
            K("T", "Torch up or down. G sets one down."),
            K("O", "Your friends, and messages to them."),
            K("U", "This guide."),
            K("Alt", "Your horse: whistle, get on, get off."),
            K("Esc", "Pause, settings and friends."),
            T("Hold the right mouse button for the action wheel: sit down, wave, dance, or take out a starred thing.")),

        new("day", "To begin with", "The year", "sundial", "The clock, weather and seasons",
            P("A season is 28 days: spring, summer, fall and winter. The clock in the corner shows the day and what the sky is doing."),
            P("Press X, or click on the clock, for the calendar. It knows everybody's birthday, when the season turns, and on which day your crops will be ripe."),
            P("Every season has crops of its own. The ones that don't belong to the new season wither on its first day."),
            P("Rain waters your fields for you. Snow doesn't."),
            P("The shops are open from eight in the morning till five. Bruno sells seeds from eight till six, and Tobiah buys at the market stand from six till seven at night."),
            P("After nine at night the monsters come out. By morning they're gone."),
            T("In the last week of a season Bruno already sells the seeds of the next one.")),

        // ───────────────────────── The farm ─────────────────────────
        new("crops", "The farm", "Growing crops", "tomato", "From seed to basket",
            N("Buy seeds from Bruno at his stand by the fountain. The card tells you how many days each takes."),
            N("Till, sow and water. Water every day that it doesn't rain."),
            N("When a crop sparkles, it's ripe. Press E, or swing the scythe through the whole bed."),
            P("Some plants, like tomatoes, stay and bear again. Leave them standing and go on watering."),
            P("A {sprinkler} waters for you. It needs water led to it: a pump by a lake or the well, and channels from there."),
            P("In a greenhouse everything grows in every season."),
            P("In winter only frost kale grows outside, or what stands close to a campfire or a brazier."),
            T("The can holds 40 patches of water. Fill it up at the well or at any lake with C.")),

        new("animals", "The farm", "Animals", "egg", "Eggs, wool and milk",
            N("Build a chicken coop or a barn: press Tab, then Build."),
            N("Buy a chick, a lamb or a calf from Bruno."),
            N("Pet every animal once a day with E. Animals that are petted give twice as much."),
            N("In the morning press E at the coop or the barn to collect what they've given."),
            P("Four fit in at first. Press E at the coop or barn when there's nothing to collect, and you can build two lofts on, for four more each.")),

        new("stables", "The farm", "Horses and pets", "barding_quilt", "Where they come from, and riding",
            P("In the villages along the road there's a horse stand, with two horses tied up at it. Nobody's there: choose, and the gold goes in the tin."),
            N("Press E at the stand. There are sixteen colours of horse, sixteen sorts of armour, and twenty kinds each of cat and dog. Q and E turn the pages."),
            N("Out of doors, tap Alt and your horse comes. Tap Alt beside it, or press E, and you're in the saddle."),
            N("Ride as you'd walk. Shift is a gallop and Space jumps a fence. Alt takes you down again, and so does any tool."),
            P("Armour keeps off part of every blow while you ride, and at a gallop it knocks small monsters about. Buy it at the stand, or make it at the workbench or the loom: then hold it and press C."),
            P("Up to three cats and dogs come along with you. The others are round your cabin, and indoors at night and in the rain."),
            P("Turn to one and press E to stroke it. The first stroke of a day counts, and from three hearts on it brings you something now and then."),
            P("Press E again for the page with all your animals: along or at home, another name, which horse comes, armour off. Indoors, Alt opens it too.")),
        new("money", "The farm", "Making money", "gold_bar", "What sells, and to whom",
            P("Tobiah at the market stand buys everything. The others pay more for what they need."),
            P("Bakers pay well for crops, the smith for ore and bars, the butcher for raw meat, the florist for wild flowers and fishers for fish."),
            P("Cook before you sell. A dish is always worth more than what went into it."),
            P("Don't bring forty of the same thing. After a while they pay less for it, until the next morning. Mix it up."),
            P("\"Wanted\" beside something at Tobiah's means that he pays a good deal more for it today."),
            P("After he's gone home, put things in the crate at his stand. The money's there in the morning."),
            T("Chests in castles and crypts, bosses and quests bring the big money.")),

        new("fish", "The farm", "Fishing", "perch", "From the first cast to the pond",
            N("Make a {fishing_rod} at the workbench, or buy one from a fisher. Nobody starts with one."),
            N("Stand at the water with the rod in your hand and press C to cast."),
            N("Wait until the float dips, and press C at once."),
            N("Now hold C to lift the green bar and let go to lower it. Keep the fish inside the bar until it's landed."),
            P("What bites goes by the season, the hour and the weather."),
            P("Build a fish pond (Tab, then Build) and fish come to live in it by themselves. Walk out on the jetty and cast: they bite in half the time.")),

        // ───────────────────────── Making things ─────────────────────────
        new("craft", "Making things", "Crafting", "workbench", "Workbench, furnace and the rest",
            N("Press Tab and open Craft, or Decor for walls, floors and furniture."),
            N("Pick something. On the right you see what it takes. Red means you haven't enough."),
            N("Under its name it says where it's made. Stand near that thing, and the button turns green."),
            P("By hand: torches, a {workbench}, a {chest}, a {campfire}. At the workbench: tools, weapons, furniture."),
            P("The furnace melts ore into bars. Press E at it, put in ore, and come back when it's done: the bar over it shows how far it is. It goes on while you do other things."),
            P("Potions want a witch's cauldron, dishes a campfire or a stove, clothes a loom."),
            T("Press F on the Craft page and type a word, \"lamp\" or \"wool\" say, to find what you're looking for.")),

        new("food", "Making things", "Food and hearts", "veggie_stew", "Staying on your feet",
            P("Hearts are your health. The bar in the corner is your strength: tools use it up."),
            P("Choose something to eat and press C. Cooked food mends hearts and gives strength; the better the dish, the more. You can eat while you run."),
            P("Cook at a campfire or a stove: stand near it and look under Craft, Food."),
            P("A night in bed mends everything."),
            P("If your hearts run out, you faint and wake up at home. What that costs you was chosen when the world was made."),
            T("Always have three dishes with you when you leave the village.")),

        new("build", "Making things", "Building", "fence", "Houses, barns and wallpaper",
            N("Press Tab and open Build. Pick a building, press Place, and choose the spot. Green is good."),
            N("You can only build on land that's yours. Aldous, the elder, sells you more."),
            P("In your own house press E at the back wall: there you change the wallpaper, the floor and the windows, and build more rooms on."),
            P("For another bed, press E at yours and choose \"Choose another bed\". There are sixteen; each is paid for once. Or make one at a workbench."),
            P("Furniture is under Decor. Choose it and press C to set it down, indoors or out. Tap it with the axe or the pickaxe to pick it up again."),
            P("Walls and fences join up by themselves, and monsters can't get through them.")),

        new("potions", "Making things", "Potions", "swift_draught", "The witch in the marsh",
            P("Baba Yaga lives in a hut in the marsh. It's marked on the map at your waystone when you've found it. She sells herbs, bottles and a cauldron."),
            P("Set the {cauldron} down at home and brew in it: stand near and look under Craft, Potions."),
            P("{heal_draught}: mends every heart at once. {giant_brew}: you hit harder for three hours. {swift_draught}: you run much faster."),
            P("{owl_tonic}: see in the dark. {leap_potion}: jump higher and glide. {luck_brew}: more loot and better prices."),
            P("{growth_elixir}: every crop within three paces grows on by one stage. {rain_bottle}: waters every patch within five paces."),
            T("Things that call a boss are made there, too. See \"Called bosses\".")),

        // ───────────────────────── People ─────────────────────────
        new("friends", "People", "Making friends", "hot_cocoa", "Leaves, presents and birthdays",
            N("Talk to people. The first word every day brings you closer."),
            N("Give them presents: talk to them and choose Give. One a day, and two a week."),
            N("Find out what they love. The People page remembers what you've given and how they liked it."),
            N("Do quests for them. That helps most of all."),
            P("Under People you see every friendship, ten leaves long, and what each leaf brings: better prices, presents, recipes."),
            P("On their birthday a present counts three times. The cake on their page shows the day."),
            P("Giving the same thing twice running pleases them only half as much."),
            T("A mark on somebody in the People list means that they've a chapter of their story for you. Go and talk to them.")),

        new("love", "People", "Falling in love", "rose_bouquet", "How to win one of the four girls",
            S("Marigold, Hanne, Ilse and Vesna can fall in love with you. Their friendship has red hearts instead of leaves. It takes four things:"),
            N("Hearts: talk to her every day, and give her two presents a week that she loves. You need 8 of 10."),
            N("What matters to her: each has four small wishes. They're ticked off below, and on her page under People."),
            N("Her story: at 3 hearts and again at 6 she has something to tell you. Talk to her when the mark shows beside her name."),
            N("Ask her: when all of that is done, talk to her and choose \"Ask her out\"."),
            T("Every wish of hers that you do brings you nearly a whole heart, too."),
            new(GuideKind.Girls, "")),

        new("together", "People", "Together", "chocolate_box", "Walks, evenings and travelling",
            P("Talk to her and choose \"Us\" to hold her, kiss her, or go for a walk together."),
            P("From 4 hearts on you're welcome at her house. Knock when she's in, and choose \"Stay a while\"."),
            P("Every three days she'll go travelling with you. Ask her before three in the afternoon (\"Go travelling\"). Each of them has eleven places she'd like to show you, and every one gives you a photograph for the album."),
            P("Go out with one at a time. Ask a second one out behind her back, and it comes out, and you lose both."),
            P("If she's hurt: say sorry every day (with new words each time), bring presents she likes, do a quest for her, and give it time."),
            T("You can part as friends, too: it's the last thing but one under \"Us\".")),

        new("quests", "People", "Quests", "quest_letter", "Who needs you, and how to find it",
            N("A gold ! over somebody's head: they've something to ask you. Talk to them."),
            N("Press L to see your quests. Open one and you can read where to look, and how to beat what lives there."),
            N("Do it. Something hidden glints when you're near, and there's a ring on the map round the place."),
            N("A gold ? over their head means that they're waiting for you. Go back and get your reward."),
            P("Everybody in the village has fifty quests, and they get harder and stranger. Two people at most have one for you at a time."),
            P("The twentieth, the fortieth and the fiftieth bring something nobody else has."),
            T("Press F on a quest to have it at the side of the screen, or not.")),

        new("village", "People", "The village", "lamp_post", "How the village grows with you",
            P("Shops start small. Now and then, when you reach a new level, one of them gets more and better goods."),
            P("The board under a shopkeeper's portrait tells at which level theirs grows next. On the day it opens again everything is a tenth cheaper."),
            P("Ask Aldous what the village needs: bigger houses, stone roads, lamps, flowers, a market and more. You give as much as you like at a time, and everybody has something from it, you most of all."),
            P("Houses and roads take wood, stone and iron besides gold: choose Materials, and he takes what's needed out of your backpack."),
            P("Houses grow one at a time: first a second floor, then a balcony, a porch and roses. The builders are at each for two days, and whoever lives there likes you a whole heart better."),
            P("Travelling merchants come by every few days with clothes you can't buy anywhere else.")),

        // ───────────────────────── Danger ─────────────────────────
        new("night", "Danger", "At night", "torch", "Light, sword and a good roll",
            P("They come after nine and go at dawn. In the first nights there are only slimes."),
            P("Light keeps them away: lamps, campfires, torches in the ground and lit windows. Put some round your farm."),
            N("Face it and press C to strike. Hold C to go on striking."),
            N("Every monster gives a sign before it hits: it crouches, lifts its club or glows. That's when you step aside or roll (Ctrl)."),
            N("Then strike back, while it's still off balance."),
            P("In the air nothing on the ground can reach you. Jump over them."),
            P("The Journey page of the backpack tells about each monster: where it lives and how to fight it."),
            T("You don't want monsters at all? Turn them off in the settings.")),

        new("ruins", "Danger", "Dark ruins", "bone", "Castles, crypts and their chests",
            N("Look for them along the valley, a good way from home. People in the village can tell you where the nearest is."),
            N("Go in with full hearts, three dishes or more and your best weapon. Your torch lights itself."),
            N("Go from hall to hall and open every chest. About one in four bites: look for a lid that chatters."),
            N("At the far end is the great chest, with a boss asleep in front of it. A castle has a king on his throne as well."),
            N("Leave the way you came in, by walking down out of the entrance."),
            P("Chests stay opened, but the monsters are back each time you go in."),
            T("The line under the name when you go in tells you whether the boss is still there.")),

        new("boss", "Danger", "Beating a boss", "ruby", "These tricks work on all of them",
            H("Before you go in"),
            N("Take at least five cooked dishes. Eating mends your hearts in the middle of the fight."),
            N("Make a better sword at the workbench. Nothing helps more."),
            N("Take a {heal_draught} if you can: it mends every heart at once."),
            N("Sleep first, so that your hearts are full."),
            H("In the fight"),
            N("Watch the picture at the beginning: it shows what the boss can do. Nothing hurts you until it's over."),
            N("Don't rush in. Before every big blow there's a sign: it stops, crouches, lifts its arm or glows red."),
            N("At the sign, get out of the way. Press Ctrl to roll: nothing can hit you in the middle of a roll."),
            N("A ring running over the floor? Jump it with Space. A red circle on the floor? Something lands there. Walk out of it."),
            N("Then strike two or three times, while it's getting its breath back, and step away again."),
            N("Few hearts left? Run first, then eat."),
            H("What helps"),
            P("At half its health a boss gets angry, quicker, and has a new trick. Keep your distance until you've seen it."),
            P("Beat the little ones it calls first, before there are too many."),
            P("One that charges into a wall is dazed. Stand in front of a wall and step aside at the last moment."),
            P("Superpowers (P): Winter's Breath and the Earthshaker stop it for a moment, Stone Skin lets it hit you for nothing, Healing Light mends you."),
            T("Lost? You wake up at home, and you can try again as often as you like.")),

        new("bosses", "Danger", "Ruin bosses", "crystal", "How to beat each one",
            S("They sleep in front of the great chests, and kings sit on their thrones. Once beaten, they stay beaten."),
            new(GuideKind.Bosses, "", "ruins")),

        new("called", "Danger", "Called bosses", "snow_globe", "How to call and beat each one",
            S("These come when you want them to. Make the thing that calls one, go somewhere open, choose it and press C."),
            new(GuideKind.Bosses, "", "called")),

        // ───────────────────────── Out and about ─────────────────────────
        new("levels", "Out and about", "Getting stronger", "star_globe", "Levels and superpowers",
            P("Nearly everything you do brings XP: farming, fishing, crafting, fighting, talking."),
            N("With each new level you get a skill point. Press K and spend it on the tree. Two young leaves show what you can learn."),
            N("You also get a spark. Press P and learn a superpower with it, or make one better."),
            N("Put up to four powers on the keys F, R, B and Y."),
            P("After you've used a power it rests, a minute at first. More sparks make it quicker."),
            P("The first time you beat each kind of boss you get a spark as well.")),

        new("travel", "Out and about", "Waystones", "waystone", "Getting about quickly",
            N("Press E at a waystone. The map of the valley opens, with every stone, village and ruin you've found."),
            N("Click a stone on the map, or choose it from the list, and you're there."),
            N("Make more at the workbench and set them down where you want to come back to."),
            P("Star a stone and it stands at the top of the list."),
            P("The valley goes on east and west for ever, and every land has plants, animals and berries of its own."),
            T("Bridges can be put down on any water, one after another.")),

        new("songs", "Out and about", "Playing music", "guitar", "Instruments, songs and horns",
            N("Get an instrument: some are made at the workbench, some are bought, some are found."),
            N("Choose it and press C. Then play the notes with the keys that are shown. You can sit down or walk about with it."),
            P("Friends teach you songs. Play one right, and something good happens."),
            P("Horns make a noise you can hear all over the valley."),
            T("Vesna likes it when you play the guitar near her in the evening.")),

        new("coop", "Out and about", "With friends", "banner", "Up to eight farmers in one valley",
            N("Press Esc and choose \"Invite friends\". That opens your world and gives you a code."),
            N("Your friends choose \"Join a friend\" on the first page of the game and type in the code. They need the same version of the game."),
            P("Everybody has their own bag, gold and friendships. The valley and the clock belong to all of you."),
            P("The night comes when everybody's in bed."),
            P("Press Enter to write to each other, and hold V to talk.")),
    };

    public static GuidePage Get(string id) => All.First(p => p.Id == id);

    [GeneratedRegex(@"\{([a-z_]+)\}")]
    private static partial Regex Named();

    /// <summary>The words as they're to be read: with the names of the things in it.</summary>
    public static string Words(string text) => Named().Replace(text, m => ItemDb.Get(m.Groups[1].Value).Name);

    /// <summary>The bosses of the ruins, or the ones that are called up, each with how to beat it.</summary>
    public static IEnumerable<BeastPage> Bosses(string which) => Bestiary.All.Where(b => b.Boss && Summons.All.Any(d => d.Boss == b.Kind) == (which == "called"));
}
