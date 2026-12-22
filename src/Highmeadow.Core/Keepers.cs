namespace Highmeadow.Core;

/// <summary>
/// What Bruno, Baba Yaga and the merchants of the road have to say: who they are, the first time; a word of
/// greeting every time after; something about themselves when asked; and a parting word. (A mood in curly
/// brackets is for their face: see <see cref="Speech"/>.)
/// </summary>
public static class Keepers
{
    static string Pick(Random rng, params string[] from) => from[rng.Next(from.Length)];

    // ───────────────────────── Bruno ─────────────────────────

    public const float BrunoVoice = -0.2f;

    public static readonly string[] BrunoHello =
    {
        "{surprised}Well, look at that! The new farmer from the cabin across the square. I'm Bruno. I've sold seeds by this fountain for thirty years.",
        "Radishes for the impatient, pumpkins for the patient, and frost kale for the stubborn. I'm here from eight every morning.",
        "Plant it, water it, sell it. Then come back and buy more from me. {laugh}That's farming!",
    };

    public static string BrunoAgain(GameState s, Random rng)
    {
        var lines = new List<string>
        {
            "{happy}There's my best customer! Well, my muddiest.",
            "Back for more? {happy}Good. An empty field makes me nervous.",
            "Morning, noon or evening, there's always time for a turnip.",
        };
        switch (s.Weather)
        {
            case Weather.Rain: lines.Add("Rain's good for the seeds and bad for my hat. {happy}What can I get you?"); break;
            case Weather.Snow: lines.Add("{shy}Brr! Frost kale is the only thing brave enough for this cold. Have a look."); break;
        }
        lines.Add(s.Clock.Season switch
        {
            Season.Spring => "{happy}Fresh spring seeds, straight from the valley! Radishes are quick, edelweiss pays well.",
            Season.Summer => "Summer up here is short, so plant fast! {happy}Blueberries keep giving all season.",
            Season.Fall => "Pumpkins take their time, but folks pay a lot for them at the harvest fair.",
            _ => "{thinking}Not much grows in winter. Frost kale doesn't mind the snow, though.",
        });
        if (s.NextSeedsIn && s.Clock.Season != Season.Winter)
            lines.Add($"The {s.Clock.Season.Next().ToString().ToLowerInvariant()} seeds have come in! {{thinking}}Have them by all means, but don't sow them before the first.");
        if (s.Clock.Day >= 25) lines.Add("{thinking}Mind the calendar, eh? Anything still in the ground when the season turns is gone.");
        if (s.Clock.Minutes < 9 * 60) lines.Add("{sleepy}First one here again. {happy}You'll make an old man look lazy.");
        return lines[rng.Next(lines.Count)];
    }

    public static string BrunoChat(GameState s, Random rng) => Pick(rng,
        "I had a farm once. {sad}Then I had a flood. {happy}Now I have a stall. A stall floats.",
        "{thinking}Folks ask me what grows best. I tell them: whatever you remember to water.",
        "That beard? {laugh}Thirty years. There's a sparrow in it somewhere.",
        "Tobiah and I play checkers on Sundays. {wink}He cheats. So do I. It evens out.",
        "Some seeds only turn up in odd places. Old chests, chickens, wizards. {thinking}I don't ask.",
        "If a crow so much as looks at your field, put up a scarecrow. {cross}No talking it over. Crows don't listen.",
        "{happy}You know the best smell in the world? Wet soil, just after rain. Second best is soup.",
        "A sprinkler's a fine thing. {sad}But a watering can never let anyone down.");

    public static string BrunoBye(bool traded, Random rng) => traded
        ? Pick(rng, "{happy}Straight into the ground with those! Don't let them sit in your pocket.", "{happy}Good choice. Plant them deep and think nice thoughts.", "That's the stuff. {wink}Come back when you're rich.")
        : Pick(rng, "Just looking? {happy}Looking's free. For now.", "Take your time. The seeds aren't going anywhere.", "{thinking}Nothing today? Ah well. Mind the goats.");

    // ───────────────────────── Baba Yaga ─────────────────────────

    public const float WitchVoice = -0.35f;

    public static string[] WitchHello(bool night) => new[]
    {
        night
            ? "{laugh}Fu-fu-fu! A farmer at my door, in the dead of night, and not even trembling. {thinking}Bold. I like bold."
            : "{laugh}Fu-fu-fu! I smell a farmer. A farmer at my door, and not even trembling. {thinking}Bold. I like bold.",
        "I am Baba Yaga. {cross}This old hut has walked the marshes on its chicken legs since before your valley had a name.",
        "I sew spells into cloth. {surprised}Boots that walk on water! A mantle that rides the wind. A robe that drinks fire.",
        "Gold for magic, little dove, that's my only price. {wink}Today. Come, see what my needle has made.",
    };

    public static string WitchAgain(GameState s, Random rng)
    {
        bool night = s.Clock.Minutes >= 20 * 60 || s.Clock.Minutes < 5 * 60;
        var lines = new List<string>
        {
            "{thinking}Back again, little dove? The marsh told me you were coming.",
            "{laugh}Fu-fu! Still got all your fingers. Good. You'll need them to count out the gold.",
            "Mind the left leg. {cross}The hut's in a temper today. It wanted to go to the sea.",
            "{happy}Ah, my favourite farmer. The other one turned into a toad. His own fault.",
        };
        if (night) lines.Add("{wink}At this hour, only owls, thieves and good customers come calling. Which are you?");
        if (s.Weather == Weather.Rain) lines.Add("{happy}Lovely weather. The frogs have been singing since noon.");
        if (s.OwnedClothes.Any(id => ClothingDb.Get(id) is { Magic: true })) lines.Add("{happy}You wear my stitching well. It likes you. It doesn't like everyone.");
        return lines[rng.Next(lines.Count)];
    }

    public static string WitchChat(GameState s, Random rng) => Pick(rng,
        "How old am I? {cross}Rude. {laugh}Older than your mountains, younger than their gossip.",
        "The hut chose the chicken legs itself. {thinking}I wanted a goose. We didn't speak for a century.",
        "I had a black cat. {sad}Then he had me. Then he opened a bakery in the next valley. {thinking}I hear it does well.",
        "Never stir a brew the same way twice, never thank a swamp, {wink}and never, ever sell a frog a hat.",
        "The King under the castle? {thinking}I danced with him once. He was taller. And less hollow.",
        "{sleepy}I haven't slept since the year of the two moons. {happy}Dreams are for people with free afternoons.",
        "People say I eat children. {cross}Nonsense! All elbows. {wink}I much prefer dumplings.",
        "There are things under the valley that only wake when they're called. {thinking}If you find a strange thing in an old chest, ask yourself what it wants.");

    public static string WitchBye(bool traded, Random rng) => traded
        ? Pick(rng, "{laugh}Fu-fu! It bites a little at first. Wear it anyway.", "{happy}Spend the magic, little dove. It goes stale in cupboards.", "{wink}No refunds. The marsh doesn't do refunds.")
        : Pick(rng, "{cross}Looking and not buying? The hut will remember.", "Come back when your purse is heavier. {wink}Or your courage.", "{thinking}Off you go, then. Don't step on the frogs.");

    // ───────────────────────── The merchants of the road ─────────────────────────

    /// <summary>What each merchant talks about when there's time to talk.</summary>
    static readonly Dictionary<string, string[]> OnTheRoad = new()
    {
        ["Mira the Tailor"] = new[]
        {
            "I once sewed a wedding dress in a moving wagon, in a storm. {happy}The bride never knew. The groom's trousers were another matter.",
            "{thinking}You can tell everything about a person from their hems. Yours say: brambles.",
            "My needles are from the lowlands. My patience is not.",
            "{sad}My mother wanted me to be a baker. {wink}I burn water. It was cloth or nothing.",
        },
        ["Old Tobin"] = new[]
        {
            "Bess here is the third Bess. {happy}They've all been called Bess. Saves learning a new name.",
            "I saw a dragon up on the high pass, once. {thinking}It looked at me. I looked at it. We both had somewhere to be.",
            "{sad}There used to be nine of us on this road. {happy}Now it's mostly youngsters. They drive too fast and they don't wave.",
            "You want to live long? Porridge, walking, and never argue with a goose.",
        },
        ["Sella of the Roads"] = new[]
        {
            "I've got a list of every bridge I've ever slept under. {happy}Yours is in the top five!",
            "{surprised}Oh! I saw a fish with legs! It might have been a frog. {laugh}But I like it better my way.",
            "My lute's called Ferdinand. {sad}He's got a string missing. {happy}So have I, probably.",
            "{thinking}One day I'll stop somewhere. Not today, though. Today there's a hill I haven't seen the back of.",
        },
        ["Garrick Vane"] = new[]
        {
            "I have dined with three dukes. {thinking}Two of them owed me money. The third does now.",
            "{cross}Someone in the last village called my monocle 'a bit much'. A bit much! It is exactly enough.",
            "One hears that you farm. {thinking}With one's own hands? How very vigorous.",
            "{wink}Between you and me, the crystal is worth twice what I ask. Don't tell the crystal.",
        },
        ["Isaura Quill"] = new[]
        {
            "I taught half this valley to read. {happy}The other half taught me to milk goats. I had the worse of it.",
            "{thinking}A story is like a seed, dear. You never know which ones will come up.",
            "{sad}My husband drove this wagon before me. {happy}He never once knew where we were. We saw everything.",
            "I'm writing a book about the valley. {wink}You're in chapter nine. You come out of it rather well.",
        },
        ["Fennick Roe"] = new[]
        {
            "I packed the wagon by size! {sad}My uncle says you pack it by weight. {thinking}That does explain the hills.",
            "{surprised}Did you know there are villages where they've never seen a turnip? I sold one as a lamp!",
            "I'm saving up for my own horse. {shy}This one's borrowed. Don't tell her, she thinks we're friends.",
            "{sad}I got lost for two days last week. {happy}But I found a really good stick!",
        },
        ["Wendeline"] = new[]
        {
            "The moon and I are not on speaking terms. {thinking}It knows what it did.",
            "Your shadow is a little ahead of you today. {happy}That's good luck. Or noon.",
            "{thinking}I read the leaves this morning. They said: more tea.",
            "Every road is one road. {wink}Some of it just has potholes.",
        },
        ["Corvin Ashby"] = new[]
        {
            "I once carried a church bell over the pass on my back. {laugh}Well, half the pass. Well, to the door of the church.",
            "{happy}Hanne's buns. That's the only reason I take this road. Don't tell the other roads.",
            "Lost a wheel in the river, found a trout in my boot. {happy}I call that even.",
            "{thinking}You learn to pack a wagon by packing it wrong nine times. This is time nine.",
        },
    };

    static readonly string[] HelloFromTheRoad =
    {
        "Whoa there, friend! {name}, at your service. I drive the high passes with whatever's worth the carrying.",
        "Fine clothes from over the mountains, curios you won't find in any village, and seeds for the season to come.",
        "I'm only here till dusk, then it's on down the road. {happy}So have a good look!",
    };

    public static string[] MerchantHello(MerchantVisit visit) =>
        VillagerDb.MerchantByName(visit.Name)?.Hello ?? HelloFromTheRoad.Select(l => l.Replace("{name}", visit.Name)).ToArray();

    public static string MerchantAgain(MerchantVisit visit, Random rng) =>
        Pick(rng, VillagerDb.MerchantByName(visit.Name)?.Again ?? new[] { "{happy}Good to see you again! Wares from over the passes, as ever. Have a look." });

    public static string MerchantChat(MerchantVisit visit, Random rng) =>
        Pick(rng, OnTheRoad.GetValueOrDefault(visit.Name) ?? new[] { "The pass was clear, but the wind has teeth. {happy}It's good to stop somewhere friendly." });

    public static float MerchantVoice(MerchantVisit visit) => VillagerDb.MerchantByName(visit.Name)?.Voice ?? 0.1f;

    public static string MerchantBye(bool traded, Random rng) => traded
        ? Pick(rng, "{happy}Wear it in good health! And tell people where you got it.", "{happy}A pleasure. That's a mile less for the horse to pull.", "{wink}You've an eye for the good things. Safe roads!")
        : Pick(rng, "Sleep on it. {thinking}But I'm gone at dusk.", "{happy}No matter. It's good to see a friendly face.", "Another time, then. The road always comes round again.");

    // ───────────────────────── Over the counter ─────────────────────────

    /// <summary>A word when something changes hands, or doesn't: what a keeper says while the shop is open.</summary>
    public static string Sold(Random rng) => Pick(rng, "{happy}Good choice!", "{happy}There you are.", "{happy}All yours.", "{wink}You won't regret it.", "{happy}A favourite of mine, that one.", "{happy}Thank you kindly!");
    public static string Bought(Random rng) => Pick(rng, "{happy}I'll take it, and gladly.", "{happy}Lovely. Here's your coin.", "{happy}That's a good one!", "{happy}Fair's fair. Thank you!");
    public static string TooDear(Random rng) => Pick(rng, "{sad}That's a little more than you have, I'm afraid.", "{shy}Ah. Your purse says no.", "{thinking}Come back for it. I'll try not to sell it.");
    public static string NoRoom(Random rng) => Pick(rng, "{surprised}Your bag's bursting! Make some room first.", "{thinking}And where would you put it? Your bag's full.");

    /// <summary>What a shopkeeper says to a farmer who wants to sell, but has nothing they'd buy.</summary>
    public static string NothingForMe(VillagerRole role) => role switch
    {
        VillagerRole.Baker => "{thinking}Hm, nothing in there I could bake with. {happy}Bring me eggs, milk or good vegetables!",
        VillagerRole.Smith => "{thinking}No metal on you, is there? {calm}Ore, bars, coal or stone, that's what I buy.",
        VillagerRole.Florist => "{shy}Not a flower on you! {happy}Bring me blossoms, or anything pretty from the woods.",
        VillagerRole.Fisher => "{laugh}I don't smell any fish on you! {happy}Come back when something's bitten.",
        VillagerRole.Butcher => "{thinking}No meat in that bag. {calm}Venison, boar, rabbit or duck, and we'll talk.",
        _ => "{surprised}Your bag's empty of anything I could sell on. {happy}Come back after the harvest!",
    };

    /// <summary>What a shopkeeper says when the farmer comes back from the goods to the counter.</summary>
    public static string ShopBye(bool traded, Random rng) => traded
        ? Pick(rng, "{happy}Pleasure doing business!", "{happy}Thank you kindly. Come again!", "{happy}Good trade. Mind how you go!", "{happy}That's put a smile on my day.")
        : Pick(rng, "{thinking}Nothing caught your eye? Maybe next time.", "No worries, I'm here most days.", "Come back whenever you like.");
}
