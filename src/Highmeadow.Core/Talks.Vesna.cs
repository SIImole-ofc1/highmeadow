namespace Highmeadow.Core;

/// <summary>Talking to Vesna: a fiddle, a red skirt, eleven villages, and a Thursday that doesn't come.</summary>
public static partial class Talks
{
    static readonly Topic[] Vesna =
    {
        Q(0, "tune", Subject.Talk, "What are you playing today?", (s, _, rng) => rng.Next(6) switch
        {
            0 => L("{happy}'The Miller's Trousers'! {wink}You don't want to know the words. {laugh}Well, YOU do."),
            1 => L("{happy}'Three Geese and a Bishop'. {thinking}The geese win. It's very old, everybody's on the side of the geese."),
            2 => L("{calm}'Rain on the Washing'. {happy}It starts out sad, and then it stops caring."),
            3 => L("{laugh}'Tobiah's Chair'! I made it up this morning! {thinking}It goes along very nicely, and then it creaks."),
            4 => L("{happy}'Halfway over the Bridge'. {wink}It's got forty verses, and by the ninth they've still only got to the bridge."),
            _ => L("{thinking}It hasn't got a name. It's only been going since breakfast. {happy}What does it sound like to you? {surprised}...Turnips? {laugh}All right! 'Turnips'!"),
        }),
        Q(0, "news", Subject.Place, "What's going on in the world?", (s, _, _) =>
        {
            var next = Hearsay.Nearest(s, b => Dungeons.IsDungeon(b.Kind) && !s.BossesBeaten.Contains(b.Id));
            if (s.Merchant is { } m) return L($"{{happy}}{m.Name}'s in the valley! With the wagon! {{wink}}Go early. By four o'clock there's nothing left but hats.");
            if (next != null) return L($"{{thinking}}They say there's something moving about in {Dungeons.Name(next)}. {{happy}}Well, a man said so, who'd had it from a woman with a goat. {{wink}}So it's as good as true.");
            return L("{happy}Nothing! {laugh}Isn't it marvellous? I've been to places where there was news every day. You couldn't hear yourself play.");
        }),
        Q(2, "bored", Subject.Joke, "I'm bored.", (s, _, rng) => rng.Next(4) switch
        {
            0 => L("{surprised}Bored! {happy}Go and jump in the lake. No, really. Then tell me what the ducks said."),
            1 => L("{wink}Then go and wish Dorran a good morning in a whisper. {laugh}He'll whisper back. They'll hear it on the pass."),
            2 => L("{happy}Dance somewhere where nobody's ever danced. {thinking}I did the inside of a well once. {laugh}I had to do the whole of it going round."),
            _ => L("{happy}Pick a road, and when you come to a corner, take the silly one. {calm}I've met nearly everybody I like that way."),
        }),
        T(0, "thursday", Subject.Story, "Are you staying long?",
            "{happy}Me? No, no, I'm off on Thursday! {wink}So whatever you've got to say to me, you'd better be quick about it."),
        T(0, "thursday2", Subject.Joke, "It was Thursday yesterday.",
            "{surprised}Was it? {thinking}Well, there you are, then. That's gone. {laugh}I can't very well leave on a Friday, can I? It's bad luck for the axle.").Then("thursday", days: 2),
        T(0, "fiddle", Subject.Story, "That's an old fiddle.",
            "{happy}She's older than Tobiah, and she's in better voice! {calm}She's been sat on twice, and dropped down a mountain once. {wink}The mountain came off worse."),
        T(0, "feet", Subject.Talk, "I can't dance.",
            "{surprised}Who told you that? {cross}Give me a name. {happy}You can walk, can't you? It's just walking when you've changed your mind about where you're going.").Asks(
            R(3, "Show me.", "{happy}Left. Right. And now as if somebody'd called you. {laugh}THERE! That was it! You've been doing it your whole life!"),
            R(2, "I'd rather watch.", "{wink}They all say that. {happy}Your foot's going, though. No, the other one. {laugh}Got you."),
            R(2, "My boots are too big.", "{laugh}Take them OFF, then! {happy}The best I ever saw was a man in one sock. We never did find out about the other.")),
        T(0, "money", Subject.Trade, "Do you make a living at it?",
            "{happy}I make a supper at it! {calm}And a bed, and generally a pie. {thinking}I had a purse with gold in it once. It was dreadfully heavy. I had to hold it the whole time."),
        T(0, "loud", Subject.Joke, "Doesn't anybody ask you to play quieter?",
            "{wink}Every day! {happy}So I play it quieter, and they come closer to hear. {laugh}And then there's a crowd!"),
        T(0, "scared", Subject.Fight, "Isn't the road dangerous?",
            "{calm}I met a bandit once. I played him 'The Hangman's Holiday'. {thinking}He cried so much that I had to lend him a handkerchief. {laugh}He stole it!"),
        T(0, "food", Subject.Food, "What do they eat on the road?",
            "{happy}Whatever they've got! {thinking}I've had eel in one village and jam in the next, and once I had eel in jam. {surprised}It was a wedding, you can't say no. {laugh}The marriage didn't last, either."),
        T(0, "rain", Subject.Sky, "Do you play in the rain?",
            "{laugh}She'd warp! {happy}No, I sing in the rain. Loud, and out of tune, and all the way down the road. {wink}It's the only time that nobody can come and join in.").Only(s => s.Weather == Weather.Rain),
        T(0, "winter", Subject.Sky, "Your fingers must be freezing.",
            "{happy}You cut the tips off your gloves, and then you play FAST. {laugh}Why do you think that all the winter tunes are quick ones?").Only(s => s.Clock.Season == Season.Winter),
        T(0, "summer", Subject.Sky, "It's too hot to dance.",
            "{surprised}It's never too hot to dance! {thinking}It's too hot to dance in the sun. {happy}So you wait till ten, and you do it in the fountain.").Only(s => s.Clock.Season == Season.Summer),
        T(0, "night", Subject.Talk, "Don't you ever go to bed?",
            "{wink}I'm just seeing the evening home. {happy}You can't leave it standing about on its own.").Only(After_dark),
        T(0, "skirt", Subject.Talk, "I like your skirt.",
            "{happy}Nine yards of it! It goes all the way out when you turn. {thinking}It took a candle off a table in Lindau. {surprised}Lit! {laugh}They clapped!"),
        T(0, "dog", Subject.Joke, "Whose dog is that?",
            "{thinking}Nobody's. He's an independent dog. {happy}He comes to all my concerts. {laugh}He leaves before the collection."),

        // ───────────────────────── A foot-tapper ─────────────────────────
        T(2, "villages", Subject.Place, "Where have you been?",
            "{happy}Eleven villages in three countries, and one of them twice, by mistake! {calm}I'll tell you something. They've all got one man who thinks that his is the only one with a proper cheese.",
            "{wink}Here it's Tobiah. With marrows."),
        T(2, "company", Subject.Story, "Who did you travel with?",
            "{happy}There were seven of us, and a bear! {thinking}He wasn't a bear. He was called Radovan, he'd just got the coat. {laugh}People ran away, and he'd run after them to explain!"),
        T(2, "axle", Subject.Story, "How did you end up here?",
            "{calm}The axle went, just by the fountain. BANG. Like a gun. {thinking}And they said it'd take a week to mend. And after a week they said, 'We'll go on ahead, you follow on Thursday.'",
            "{happy}So I'm just waiting for Thursday, really."),
        T(2, "hands", Subject.Secret, "What's the hardest thing to play?",
            "{thinking}One long note. {calm}Anybody can be quick. If you're quick, they can't see what you're doing. {happy}But one long note, and you've got to mean it the whole way along."),
        T(2, "trick", Subject.Joke, "Go on, show me a trick.",
            "{wink}Look over there! {happy}...And there's an egg in your ear. {surprised}What have you been DOING with those ears?").Hands("egg"),
        T(2, "sad", Subject.Ask, "Do you know any sad ones?",
            "{calm}The best ones are sad. {happy}You dance to those, too. You just hold on tighter.").Asks(
            R(3, "Play me one some time.", "{thinking}...{calm}All right. Some time when there's nobody else about. {wink}I've got a reputation."),
            R(2, "I like the cheerful ones.", "{happy}So do I! {thinking}Mostly it's the same tune, you know. {wink}You only walk into it by a different door."),
            R(3, "Who do you hold on to?", "{surprised}... {laugh}The fiddle! {shy}...{calm}It's a bit bony, for a dance partner. But it's never let go.")),

        // ───────────────────────── A dance partner ─────────────────────────
        T(4, "grandmother", Subject.People, "Who taught you to play?",
            "{calm}My grandmother. She'd got a voice like a gate, and hands like a bird. {happy}She'd rap my knuckles with the bow. 'Don't play it at them! Play it WITH them!'",
            "{thinking}She never owned a chair in her life. She'd sit on the instrument case, and then we'd have to ask her to get up."),
        T(4, "leave", Subject.Heart, "Why do you always leave?",
            "{happy}Because I like arriving! {thinking}You come round the bend, and there's a new lot of chimneys, and nobody knows a thing about you. You could be anybody.",
            "{calm}...You can't arrive anywhere, if you don't go. {shy}That's just how it works. Isn't it?"),
        T(4, "aldous", Subject.People, "What did you do to Aldous?",
            "{laugh}I ASKED him to dance! {happy}He said, 'I haven't, since the year of the two harvests.' And I said, 'Then you're owed.' {shy}He's got a lovely light step. He closed his eyes.",
            "{calm}He wrote it down. He showed me. 'Danced.' And then the date."),
        T(4, "strings", Subject.Secret, "Where do you get your strings?",
            "{thinking}I make them. {wink}You don't want to know out of what. {happy}The bow's off a horse called Desmond. He was very proud."),
        T(4, "cake", Subject.Food, "Have you had anything to eat?",
            "{surprised}I had... {thinking}I had half of a bun, on Tuesday. {laugh}Oh, don't look at me like Hanne! {happy}Here, share this with me, then you can stop worrying.").Hands("berry_tart"),

        // ───────────────────────── A partner in crime ─────────────────────────
        T(6, "bells", Subject.Secret, "Was that you, with the bell?",
            "{shy}What bell? {thinking}...{laugh}All right! It was four in the morning, and I'd never rung one! {happy}Everybody was out in the street in their nightshirts. We had such a nice time!"),
        T(6, "afraid", Subject.Heart, "Are you afraid of anything?",
            "{happy}No! {thinking}...Goodbyes. {calm}I'm very good at them. I do them quickly, and I make a joke, and I'm round the corner before anybody's got their mouth open.",
            "{shy}I've never seen what happens after. I've often wondered."),
        T(6, "home", Subject.Heart, "What do you think a home is?",
            "{thinking}Somewhere you know which stair creaks. {happy}I know it here. It's the third.").Asks(
            R(4, "It's where they know your tune.", "{surprised}... {shy}Dorran was whistling it yesterday. All of it. Even the turn. {thinking}Oh dear."),
            R(4, "It's where somebody waits for you.", "{calm}...{shy}Don't look at me like that. I'm trying to be interesting and free."),
            R(3, "It's just a place to put your boots.", "{laugh}HA! That's what I'd have said! {thinking}...I've got a hook for mine now. When did I put up a hook?")),
        T(6, "roof", Subject.Place, "Where do you go to practise?",
            "{wink}On Dorran's roof. {happy}He hammers, and I play along. He doesn't know! He thinks that he's got good rhythm!"),

        // ───────────────────────── The one she looks for ─────────────────────────
        T(8, "crowd", Subject.Heart, "You were looking for somebody today.",
            "{thinking}I always look over the crowd. You've got to pick one face, and play it to them. {shy}You were late. {laugh}I played it to a goat, till you came!"),
        T(8, "quiet", Subject.Heart, "You've gone all quiet.",
            "{calm}I'm listening. {thinking}There's the fountain, and there's somebody shutting a window. There's you, breathing. {happy}It's not bad, you know. It's not bad at all. Give me four bars, and I'll come in."),
        T(8, "unpacked", Subject.Secret, "You've hung up your coat.",
            "{surprised}It was creased! {cross}It doesn't MEAN anything! {shy}...{laugh}And the other one was creased, too."),

        // ───────────────────────── Her second fiddle ─────────────────────────
        T(10, "stay", Subject.Heart, "So, when are you off?",
            "{happy}Thursday. {wink}To Hanne's, for buns. {laugh}I'll be back by ten!"),
        T(10, "duet", Subject.Heart, "(Hum the second half.)",
            "{surprised}...",
            "{happy}(She comes in on the third note. She was waiting for it.)"),
    };
}
