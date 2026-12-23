namespace Highmeadow.Core;

/// <summary>Talking to Aldous: fifty-one years of village records, a great many goats, and a dry sort of kindness.</summary>
public static partial class Talks
{
    static readonly Topic[] Aldous =
    {
        Q(0, "record", Subject.Story, "What have you written about me?", (s, _, rng) =>
        {
            int days = s.DaysPlayed;
            var lines = new List<string>();
            if (s.Counter(Achievements.Harvested) is > 0 and var h) lines.Add($"{{happy}}'Harvested: {Hearsay.Many(h, "thing", "things")}.' {{wink}}I don't say what. It's more impressive without the radishes.");
            if (s.Counter(Achievements.Trees) is > 0 and var t) lines.Add($"{{thinking}}'Trees felled: {t:N0}.' {{calm}}I've added, 'It is hoped that some were asked first.'");
            if (s.Counter(Achievements.Monsters) is > 0 and var m) lines.Add($"{{surprised}}'Monsters seen off: {m:N0}.' {{calm}}I had to rule a new column. We'd never needed one.");
            if (s.Counter(Achievements.Talks) is > 0 and var k) lines.Add($"{{happy}}'Stopped to talk: {Hearsay.Many(k, "time", "times")}.' {{shy}}That's the column I'm fondest of.");
            if (s.TotalEarned > 0) lines.Add($"{{calm}}'Earned: {s.TotalEarned:N0} gold.' {{wink}}Tobiah wanted it in larger letters.");
            if (s.FishCaught is > 0 and var f) lines.Add($"{{happy}}'Fish: {f:N0}.' {{thinking}}The one that got away is entered separately, as an estimate.");
            string first = $"{{thinking}}Let me see. {{calm}}'{Hearsay.Cap(Hearsay.Many(days, "day", "days"))} in {{village}}.'";
            return lines.Count == 0 ? L(first, "{happy}The rest of the page is empty. I find that very exciting.") : L(first, lines[rng.Next(lines.Count)]);
        }),
        Q(0, "castle", Subject.Place, "Are there any old castles near here?", (s, _, _) =>
        {
            if (Hearsay.Ruin(s, BuildingKind.Castle) is not { } c) return L("{thinking}None that my books know of. {calm}But the valley goes on a good deal further than my books do.");
            string about = s.BossesBeaten.Contains(c.Id) ? "{happy}You've been there, of course. I've got it in your own words, with the mud still on." : Dungeons.Tier(c) switch
            {
                0 => "{calm}One of the smaller ones. A sensible person might come back from it.",
                1 => "{thinking}Two people have come home from it. {calm}One of them was in a very bad mood.",
                2 => "{sad}The records say 'party of six'. And the next line says 'party of two'.",
                _ => "{shy}There's no more about it. Only a line where somebody pressed very hard with the pen.",
            };
            return L($"{{happy}}{Dungeons.Name(c)}! {{calm}}{Hearsay.Cap(Hearsay.Way(s, c.X + c.W / 2))}, by the old road.", about);
        }),
        Q(0, "crypt", Subject.Place, "And crypts?", (s, _, _) =>
        {
            if (Hearsay.Ruin(s, BuildingKind.Crypt) is not { } c) return L("{thinking}The register of tombs is a thin one. {calm}None close by, I'm glad to say.");
            return L($"{{thinking}}{Dungeons.Name(c)}. {{calm}}{Hearsay.Cap(Hearsay.Way(s, c.X + c.W / 2))}. {(s.BossesBeaten.Contains(c.Id) ? "{happy}Quiet now, thanks to you." : "{shy}I'd be so grateful for a rubbing of whatever's on the walls.")}",
                "{calm}Do look up when you go in. People always look for the treasure, and nobody ever notices the ceiling.");
        }),
        Q(2, "neighbours", Subject.Place, "Which village is closest to ours?", (s, _, _) =>
        {
            if (Hearsay.NextVillage(s) is not { } n) return L("{thinking}We may be the only one for quite some way. {calm}It keeps the paperwork down.");
            return L($"{{happy}}{n.Name}. {{calm}}{Hearsay.Cap(Hearsay.Way(s, n.X))}. {Hearsay.Many(n.Houses.Count, "house", "houses")}, and we've been arguing with them over a well since before I could write.",
                "{wink}It's our well. {happy}Do be nice to them. They've got a very good elder, he sends me his mistakes to laugh at.");
        }),
        T(0, "goats", Subject.Joke, "Why are there so many goats in the records?",
            "{calm}Because there were so many goats. {happy}And because a goat, unlike a person, never comes round afterwards to say it wasn't like that."),
        T(0, "fifty", Subject.Story, "Fifty years of writing! Doesn't it get dull?",
            "{surprised}Dull? {happy}There was a year when nothing happened at all. I described it for eleven pages. It was the happiest year we ever had, and nobody would have noticed."),
        T(0, "founding", Subject.Story, "How did the village begin?",
            "{calm}Nine people and two goats came over the pass, and it was raining, and somebody said, 'Well, we can't stay here.' {happy}That was three hundred years ago.",
            "{thinking}We think that was the first joke ever made in the valley. We've had it carved over the hall door, and nobody's laughed since."),
        T(0, "fountain", Subject.Story, "What's the story behind the fountain?",
            "{calm}The long winter. The brook froze to the bottom, and stayed frozen for five months. People melted snow in their hats.",
            "{happy}And when it finally ran again, everybody came out and stood round it in their nightshirts, and nobody said a word. {calm}So they built something there. So that it would always have somewhere to arrive."),
        T(0, "land", Subject.Trade, "How do I go about buying land?",
            "{happy}You ask me, I put on my other hat, and we go and look at it. You mark out the piece you'd like, and I tell you what it costs.",
            "{calm}Further from a village it's cheaper. {thinking}You can only till and build on what's yours, so do leave room for the barn you haven't thought of yet."),
        T(0, "glasses", Subject.Joke, "Are you looking for your glasses?",
            "{surprised}How did you know? {thinking}I had them only a moment ago.").Asks(
            R(3, "They're on your nose.", "{surprised}...So they are! {laugh}That explains why I could see you so well!"),
            R(2, "Are they in the goat register?", "{thinking}Under 'G'. {surprised}Good heavens. They ARE! {happy}No. They're on my nose. But how clever of you."),
            R(3, "I'll help you look.", "{happy}That's very kind. {calm}We looked for quite some time. {shy}They were on my nose. I noticed straight away, but I was enjoying the company.")),
        T(0, "write", Subject.Talk, "What are you writing just now?",
            "{calm}'The farmer came in, and asked what I was writing.' {happy}You see how it can run away with one."),
        T(0, "joke", Subject.Joke, "Is there a joke in all those books?",
            "{thinking}One. It's from two hundred years ago. {calm}'Two farmers met on the road. One had a duck.' {thinking}...And the rest of the page has been eaten by a mouse.",
            "{laugh}I've been trying to work it out since I was a young man!").Asks(
            R(3, "'Nice pig.' 'It's a duck.' 'I asked the duck.'", "{surprised}'I asked the...' {laugh}Oh! Oh, that's IT! That's the missing piece! I must sit down! I must write it in!"),
            R(2, "Maybe the mouse got the joke.", "{laugh}It must have died happy!"),
            R(2, "Some things are better unknown.", "{calm}Spoken like an archivist. {thinking}...No. I want to know about the duck.")),
        T(0, "winter", Subject.Sky, "How do you keep warm with all this paper about?",
            "{shy}Not with a fire, certainly! {calm}I put on a second pair of socks, and I read about the summer of the great heat. {happy}Page forty. You'd have to loosen your collar.").Only(s => s.Clock.Season == Season.Winter),
        T(0, "spring", Subject.Story, "What do you write in spring?",
            "{happy}Beginnings. Lambs, seedlings, and who's been seen walking with whom. {wink}One has to be very careful about the order of those.").Only(s => s.Clock.Season == Season.Spring),
        T(0, "weather", Subject.Sky, "Do you write down the weather, too?",
            "{calm}Every day. 'Rain.' {thinking}My predecessor used to write 'Wet.' And the one before him wrote 'Again.' {laugh}You can tell a good deal about a man that way.").Only(s => s.Weather != Weather.Sunny),

        // ───────────────────────── A neighbour ─────────────────────────
        T(2, "lost_page", Subject.Secret, "Have you ever left something out?",
            "{shy}Twice. {calm}Once because it would have hurt somebody. And once because it was mine.",
            "{thinking}A record's a kind of promise, you see. You promise it all happened. {happy}You don't promise that you've told."),
        T(2, "married", Subject.Heart, "Were you ever married, Aldous?",
            "{calm}To the lower shelf. {thinking}No. There was somebody once. She came through with a travelling theatre, and stayed for eleven days.",
            "{shy}I have the date she arrived, and the date she left. {calm}And I've eleven blank pages, that I've never explained to anyone."),
        T(2, "eleven_days", Subject.Heart, "What was her name?",
            "{surprised}Do you know, nobody's ever asked me that. {happy}Colette. She played the back half of a horse, and she told me it was the better half.",
            "{calm}Would you have gone with her, do you think? If you'd been me?").Asks(
            R(4, "Yes. Without a hat.", "{laugh}Without a hat! {thinking}...Yes. I got as far as the hat. I couldn't decide which, and then the wagon had gone."),
            R(4, "No. You belong here.", "{calm}That's what I told myself. {happy}And do you know, after thirty years or so it had become true."),
            R(3, "You could still write to her.", "{shy}Where to? 'The back half of a horse, somewhere'? {thinking}...{surprised}Merchants go everywhere, don't they?")).Then("married"),
        N(2, "colette", Subject.Heart, "You're very cheerful this morning!", (_, _, _) => L(
            "{surprised}Oh, is it showing? {shy}I gave a letter to Isaura Quill, for the road. {happy}And there's been an answer. She's got a little theatre by the sea. She says she's 'been promoted to the front'.",
            "{calm}I've written it in. All of it. {happy}It's taken me eleven pages.")).Then("eleven_days", 2, 4),
        T(2, "handwriting", Subject.Joke, "Is this word 'marriage' or 'manure'?",
            "{thinking}Let me see. {thinking}...Which year? {thinking}...{surprised}Ah. {laugh}In that case, both."),
        T(2, "names", Subject.People, "What's the best name in the register?",
            "{happy}Oh, there's no contest! 'Bartholomew Ottokar Pim, called Bop.' {calm}He was a very serious man. Undertaker.",
            "{thinking}Yours isn't bad either. It looks well at the start of a line."),
        T(2, "quarrel", Subject.People, "Who's right about the rye?",
            "{calm}I've been asked to be neutral. I've been neutral for twenty years, and I've been given bread by one side and seedlings by the other. {wink}I shouldn't like to see it settled."),
        T(2, "advice", Subject.Talk, "What's worth writing down?",
            "{thinking}Not the big things. Everybody remembers the big things, and they remember them wrong. {calm}Write down what was for supper. Write down who laughed.",
            "{happy}In a hundred years somebody will be dying to know."),

        // ───────────────────────── A reader ─────────────────────────
        T(4, "read_first", Subject.Story, "Which was the first book you ever read?",
            "{calm}A book of tides. We're a hundred miles from any sea. {happy}I read it from end to end, and knew when it was high water at places I'd never heard of. I'd be cleaning my teeth, and I'd think: it's coming in now, at Farwell."),
        T(4, "stars", Subject.Sky, "Do you know the names of the stars?",
            "{happy}The proper ones, and ours. That's the Ladle. That's the Old Goat. And that bright one, low down, is called the Baker's Window. It's up before anybody else. {wink}I named that one. It's not in the books yet. It will be."),
        T(4, "forget", Subject.Heart, "Do people mind being written about?",
            "{calm}They say so. And then they come in, on a wet afternoon, and ask if they might just see what it says about their father.",
            "{thinking}What would you like yours to say, one day?").Asks(
            R(4, "That I left things better.", "{calm}Then I'd better start leaving a margin. It's already filling up."),
            R(4, "That I was good company.", "{happy}I've written it. Third of the month. {wink}I wrote it in pencil, but I shall ink it."),
            R(3, "That I beat every boss.", "{laugh}I'll make a chart! {happy}Ysolde will want to correct it.")),
        T(4, "paperweight", Subject.Secret, "Where did these stones come from?",
            "{thinking}A child gives me one, now and then. 'This is for the book.' {calm}I never had the heart to say that one doesn't put stones in a book. So I put the book under the stones.",
            "{happy}Here, take this one. She said it was a piece of the moon. I've looked into it, and I couldn't rule it out.").Hands("quartz", 2),

        // ───────────────────────── Trusted eyes ─────────────────────────
        T(6, "eyes", Subject.Heart, "How are your eyes, Aldous?",
            "{calm}Going out like a good fire. Slowly, and still warm. {happy}I've started learning the shelves by hand. Births are smooth. Weddings have a ribbon. And the goats have been chewed."),
        T(6, "read_me", Subject.Story, "Shall I read to you for a bit?",
            "{happy}Would you? {calm}Take the third one along. No, that's a dictionary. Next to that.",
            "{thinking}'The winter was long. Nobody complained, because everybody was cold.' {happy}Isn't that good? That was a woman called Agna, she kept the book for two years, and she had eight children.").Asks(
            R(4, "Read the next line, too.", "{calm}'In spring we found the plough where we'd left it, and were very glad of the plough.' {shy}...I always have to stop there for a minute."),
            R(4, "She sounds like Hanne.", "{surprised}She does! {thinking}...Wait. Look at the back. The family tree. {happy}Well, I'm blessed. She's her great-great-grandmother!"),
            R(3, "I'll do the voices.", "{laugh}In the land register? {happy}Oh, please do. Give the ditch a deep one.")),
        T(6, "dark_hall", Subject.Talk, "Don't you want another candle in here?",
            "{calm}It makes no odds to me, these days. But it's very thoughtful. {happy}Light it for yourself. I like to know that somebody can see how nice it is."),
        T(6, "told", Subject.Heart, "Were they kind, when you told them?",
            "{laugh}Dreadfully! {shy}Brannock came round and moved all the furniture out from the walls, so that I shouldn't bump into it. Now I bump into it in the middle.",
            "{calm}I haven't said anything. I think he's proud of it."),

        // ───────────────────────── A keeper of secrets ─────────────────────────
        T(8, "secret_shelf", Subject.Secret, "What's on the shelf behind the curtain?",
            "{thinking}Ah. {calm}Things people have asked me to forget. I write them down, seal them, and put them there, and then I do forget. That's the service.",
            "{happy}There's one of yours. {wink}I couldn't tell you what's in it."),
        T(8, "wish", Subject.Heart, "Is there anything you wish you'd seen?",
            "{calm}The valley from above. All of it at once. I've got it written down, field by field, and I've never seen it joined up.",
            "{happy}But then you came along and told me what you'd seen from up on that ridge. {thinking}So that's one more thing I needn't wish for."),
        T(8, "goat_name", Subject.Joke, "Is it true there's a goat named after me?",
            "{shy}Who told you? {happy}Born on Tuesday. Brown. It had its head in a bucket within the hour. {laugh}There was really no other name for it."),
        T(8, "cocoa", Subject.Food, "Two cups, Aldous?",
            "{happy}It's cocoa weather. It's always cocoa weather, if you're firm about it. {calm}I've learned to tell when it's full by the sound. Listen. It goes up, and up, and then it says 'ah'.").Hands("hot_cocoa", 2),

        // ───────────────────────── An heir to the pen ─────────────────────────
        T(10, "first_entry", Subject.Heart, "I wrote in the book today.",
            "{happy}Did you? Read it to me. {calm}...Yes. {thinking}Take out the 'very'. {calm}Yes. {happy}There. It could have been any one of us, in three hundred years. That's how you know it's right."),
        T(10, "end", Subject.Heart, "What will you write on the last page?",
            "{calm}I shan't. That's the whole beauty of it. {happy}There's always somebody who comes in with mud on their boots and asks what I'm writing.",
            "{shy}I used to think that I was keeping the book. {calm}It was only ever keeping me company until you got here."),
    };
}
