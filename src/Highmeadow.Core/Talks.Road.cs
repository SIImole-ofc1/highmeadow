namespace Highmeadow.Core;

/// <summary>Talking to whoever comes down the road: people passing through, and the merchants with their wagons.</summary>
public static partial class Talks
{
    /// <summary>What somebody passing through can be asked. (Their {village} is the one they come from.)</summary>
    static readonly Topic[] PassingBy =
    {
        V(0, "why", Subject.Talk, "What brings you here?",
            L("{happy}The bakery. {thinking}I'd have said something grander, but you asked."),
            L("{calm}I'm on my way to my cousin's. {thinking}I've been on my way for four days. It's half an hour."),
            L("{shy}Somebody said there was a well-dressed scarecrow. {happy}And there IS!"),
            L("{calm}I needed a button. {thinking}You can get buttons at home. {shy}But then I'd have been at home.")),
        V(0, "home", Subject.Place, "What's {village} like?",
            L("{happy}Like this, but with my mother in it."),
            L("{calm}Very flat. {thinking}Even the hill."),
            L("{laugh}We've got a rooster who does noon as well!"),
            L("{thinking}It smells of apples and wet dog. {happy}You'd like it.")),
        V(0, "road", Subject.Fight, "How was the road?",
            L("{calm}Long, and then hilly, and then there was a goose. {cross}I don't want to talk about the goose."),
            L("{surprised}There was something in the trees, all the way along. {thinking}I sang at it. {calm}It went away at the second verse."),
            L("{happy}Lovely! You can see your fountain from the top of the last rise. {shy}I sat down and looked at it for a bit."),
            L("{thinking}I met three people, and they all said, 'Nearly there.' {cross}They all said it at DIFFERENT PLACES!")),
        Q(0, "sky2", Subject.Sky, "What's the weather doing, where you come from?", (s, _, _) => Hearsay.Tomorrow(s) switch
        {
            Weather.Rain => L("{thinking}Black as a boot, over there, and coming this way. {calm}You'll have it by tomorrow."),
            Weather.Snow => L("{surprised}Snowing already! {calm}It'll be here by the morning. Get your washing in."),
            _ => L("{happy}Blue from one end to the other. {calm}You'll have it fine tomorrow."),
        }),
        V(0, "seen", Subject.Place, "Have you seen anything strange on the way?",
            L("{thinking}A house. {surprised}On LEGS! {calm}It was having a scratch. We didn't speak."),
            L("{calm}A door, in a hill, and somebody knocking. {thinking}From the inside."),
            L("{happy}A cow in a boat. {thinking}It seemed to be in charge."),
            L("{surprised}A light, going along the marsh, with nobody holding it! {shy}I said good evening. You never know.")),
        V(0, "joke2", Subject.Joke, "Tell me a joke for the road.",
            L("{happy}Why don't mountains get cold in the winter? {laugh}They've got snow caps!"),
            L("{happy}What did the big hill say to the little hill? {laugh}'Stay where you are!' {thinking}It's better in {village}. We've got hills there."),
            L("{thinking}I only know the one, and it takes two days. {happy}Are you walking my way?")),
        V(0, "eat", Subject.Food, "Are you hungry?",
            L("{shy}I've had a bun. {thinking}I've had three buns. {calm}I could eat."),
            L("{happy}Always! {thinking}My father says I was born between meals."),
            L("{calm}I've got a cheese. {shy}I've had it since {village}. We've got rather close.")),
        V(0, "stay", Subject.Heart, "Wouldn't you like to stay?",
            L("{thinking}You know, I was just thinking that, by the fountain. {happy}And then I thought, who'd feed the ducks?"),
            L("{shy}Don't ask me twice. {laugh}I've got my good shoes on, I might say yes."),
            L("{calm}I'm from the other sort. If I sit down for too long, somebody gives me a job.")),
        V(0, "next", Subject.Place, "Where are you off to next?",
            L("{happy}Home! {thinking}By a different road, so that it takes longer."),
            L("{calm}I go where the hat goes. {laugh}It's windy up there!"),
            L("{thinking}Wherever that smell's coming from.")),
        V(0, "remember", Subject.Heart, "Will you tell them about us, at home?",
            L("{happy}I'll tell them there's a farmer who stops and talks. {thinking}They won't believe me. {calm}They'll want to come and see."),
            L("{calm}I always bring back one thing to tell. {happy}You're it."),
            L("{laugh}I'll tell them you're nine feet tall and you eat turnips whole. {shy}It's a slow village.")),
    };

    /// <summary>What there is to ask a merchant of the road: things anybody can ask them, and what each has to tell.</summary>
    public static IReadOnlyList<Topic> OfMerchant(string name)
    {
        lock (Woven)
        {
            if (Woven.TryGetValue("road:" + name, out var have)) return have;
            var own = Wagon.GetValueOrDefault(name) ?? Array.Empty<Topic>();
            return Woven["road:" + name] = own.Take(2).Concat(Road.Take(2)).Concat(own.Skip(2)).Concat(Road.Skip(2)).ToArray();
        }
    }

    static readonly Topic[] Road =
    {
        Q(0, "prices", Subject.Trade, "Why is everything dearer on a wagon?", (_, _, _) => null,
            "{calm}Because it's come over a mountain. {thinking}And so has the horse, and she eats the whole way. {happy}You're not paying for the hat, you're paying for the hill."),
        Q(0, "pass", Subject.Sky, "What's coming over the pass?", (s, _, _) => Hearsay.Tomorrow(s) switch
        {
            Weather.Rain => L("{calm}Rain. I had it on my back all the way down. {thinking}It'll be with you in the morning."),
            Weather.Snow => L("{calm}Snow. The pass was white at dawn. {thinking}You'll have it tomorrow, and I'll be glad I've gone."),
            _ => L("{happy}Nothing but blue! {calm}You could see all the way to the sea. You'll have it fine tomorrow."),
        }),
        N(0, "where", Subject.Place, "Where do you go from here?", (s, _, _) => Hearsay.NextVillage(s) is { } v
            ? L($"{{calm}}On to {v.Name}, tonight, if the wheel holds. {{thinking}}And then the next one. {{happy}}There's always a next one. That's what I like about it.")
            : null, "{calm}Wherever the road does. {happy}It hasn't run out yet."),
        N(0, "back", Subject.Talk, "When will you be back?", (_, _, _) => null,
            "{thinking}When I am. {happy}There's a wagon through here every two or three days. One of these days it'll be mine again."),
    };

    static readonly Dictionary<string, Topic[]> Wagon = new()
    {
        ["Mira the Tailor"] = new[]
        {
            T(0, "dress", Subject.Story, "Have you ever sewn on the road?",
                "I once sewed a wedding dress in a moving wagon, in a storm. {happy}The bride never knew. The groom's trousers were another matter."),
            T(0, "hems", Subject.Joke, "What do my clothes say about me?",
                "{thinking}You can tell everything about a person from their hems. {calm}Yours say: brambles. {wink}And that you didn't go round."),
            T(0, "needles", Subject.Trade, "Where do you get such fine needles?",
                "My needles are from the lowlands. {calm}My patience is not. {thinking}I'm still looking for the shop."),
            T(0, "baker", Subject.Story, "Did you always want to sew?",
                "{sad}My mother wanted me to be a baker. {wink}I burn water. It was cloth or nothing."),
        },
        ["Old Tobin"] = new[]
        {
            T(0, "bess", Subject.Joke, "What's your horse called?",
                "Bess. She's the third Bess. {happy}They've all been called Bess. Saves learning a new name."),
            T(0, "dragon", Subject.Fight, "Have you ever seen a dragon?",
                "Once, up on the high pass. {thinking}It looked at me. I looked at it. {calm}We both had somewhere to be."),
            T(0, "nine", Subject.Story, "Have you been driving for long?",
                "{sad}There used to be nine of us on this road. {happy}Now it's mostly youngsters. They drive too fast and they don't wave."),
            T(0, "old", Subject.Talk, "How do you get to be so old?",
                "{surprised}Who's old? {calm}Porridge, walking, and never argue with a goose."),
        },
        ["Sella of the Roads"] = new[]
        {
            T(0, "bridges", Subject.Place, "Where do you sleep, on the road?",
                "I've got a list of every bridge I've ever slept under. {happy}Yours is in the top five!"),
            T(0, "legs", Subject.Joke, "What's the oddest thing you've seen?",
                "{surprised}Oh! I saw a fish with legs! It might have been a frog. {laugh}But I like it better my way."),
            T(0, "lute", Subject.Story, "Do you play that lute?",
                "He's called Ferdinand. {sad}He's got a string missing. {happy}So have I, probably."),
            T(0, "stop", Subject.Heart, "Will you ever settle down?",
                "{thinking}One day I'll stop somewhere. {happy}Not today, though. Today there's a hill I haven't seen the back of."),
        },
        ["Garrick Vane"] = new[]
        {
            T(0, "dukes", Subject.Story, "Do you know any important people?",
                "I have dined with three dukes. {thinking}Two of them owed me money. {happy}The third does now."),
            T(0, "monocle", Subject.Joke, "Can you see anything through that?",
                "{cross}Someone in the last village called my monocle 'a bit much'. {calm}A bit much! It is exactly enough."),
            T(0, "vigorous", Subject.Farm, "I've a farm. You should visit!",
                "One hears that you farm. {thinking}With one's own hands? {surprised}How very vigorous."),
            T(0, "crystal", Subject.Secret, "Is that crystal really worth the money?",
                "{wink}Between you and me, it's worth twice what I ask. {calm}Don't tell the crystal."),
        },
        ["Isaura Quill"] = new[]
        {
            T(0, "read", Subject.Story, "You used to be a teacher?",
                "I taught half this valley to read. {happy}The other half taught me to milk goats. I had the worse of it."),
            T(0, "stories", Subject.Talk, "Where do you find your stories?",
                "{thinking}A story is like a seed, dear. You never know which ones will come up. {happy}So I pick up all of them."),
            T(0, "husband", Subject.Heart, "Have you always travelled alone?",
                "{sad}My husband drove this wagon before me. {happy}He never once knew where we were. We saw everything."),
            T(0, "book", Subject.Secret, "What are you writing?",
                "I'm writing a book about the valley. {wink}You're in chapter nine. You come out of it rather well."),
        },
        ["Fennick Roe"] = new[]
        {
            T(0, "packed", Subject.Joke, "Is your wagon leaning?",
                "I packed it by size! {sad}My uncle says you pack it by weight. {thinking}That does explain the hills."),
            T(0, "turnip", Subject.Trade, "What's your best sale so far?",
                "{surprised}Did you know there are villages where they've never seen a turnip? {happy}I sold one as a lamp!"),
            T(0, "horse", Subject.Secret, "Is that your horse?",
                "{shy}This one's borrowed. I'm saving up for my own. {calm}Don't tell her, she thinks we're friends."),
            T(0, "lost", Subject.Place, "Do you ever get lost?",
                "{sad}For two days, last week. {happy}But I found a really good stick!"),
        },
        ["Wendeline"] = new[]
        {
            T(0, "moon", Subject.Sky, "Do you read the stars?",
                "The stars, yes. The moon and I are not on speaking terms. {thinking}It knows what it did."),
            T(0, "shadow", Subject.Secret, "Why are you looking at my feet?",
                "Your shadow is a little ahead of you today. {happy}That's good luck. {thinking}Or noon."),
            T(0, "leaves", Subject.Joke, "What do your tea leaves say?",
                "{thinking}I read them this morning. They said: more tea."),
            T(0, "roads", Subject.Place, "How do you find your way?",
                "Every road is one road. {wink}Some of it just has potholes."),
        },
        ["Corvin Ashby"] = new[]
        {
            T(0, "bell", Subject.Story, "What's the heaviest thing you've carried?",
                "I once carried a church bell over the pass on my back. {laugh}Well, half the pass. Well, to the door of the church."),
            T(0, "buns", Subject.Food, "Why do you come this way?",
                "{happy}The honey cake, from the bakery by the fountain. {calm}I plan the whole year round it. The mule does, too."),
            T(0, "wheel", Subject.Joke, "Have you had any bad luck on the way?",
                "Lost a wheel in the river, found a trout in my boot. {happy}I call that even."),
            T(0, "nine", Subject.Talk, "That's a lot in one wagon.",
                "{thinking}You learn to pack a wagon by packing it wrong nine times. {happy}This is time nine."),
        },
    };
}
