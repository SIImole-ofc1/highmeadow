namespace Highmeadow.Core;

/// <summary>What they all make of one another.</summary>
public static partial class Talks
{
    sealed record Opinion(string Whom, int Hearts, string[] Says);

    static Opinion O(string whom, params string[] says) => new(whom, 0, says);
    /// <summary>One that's only for a friend's ears.</summary>
    static Opinion O(int hearts, string whom, params string[] says) => new(whom, hearts, says);

    static readonly Dictionary<string, Opinion[]> Opinions = new()
    {
        ["tobiah"] = new[]
        {
            O("bruno", "{cross}He cheats. {happy}I've had thirty years of being cheated by that man, every Sunday, and I wouldn't swap a single one of them."),
            O("marigold", "{happy}She talks to her plants. {thinking}The trouble is, they've started leaning in when she comes past. {laugh}I tried it once. I had a marrow turn its back on me."),
            O("aldous", "{thinking}He's got me down in that book as 'disputatious'. {cross}I've been arguing with him about it for years."),
            O("dorran", "{surprised}HE'S A GOOD LAD! {shy}Sorry. {calm}You get used to talking to Dorran."),
            O("brannock", "{calm}When there's a storm coming he carries my chair indoors for me. {laugh}With me in it. He doesn't ask."),
            O(2, "hanne", "{calm}The year Maren died there was a loaf on my step every morning. A whole year. {thinking}I said thank you to her once. {happy}She said, 'What loaf?'"),
            O(2, "ysolde", "{calm}She came with one bag, and she slept sitting up for a month. Maren took her a tomato plant. 'She wants something to look after,' she said.", "{happy}Have you seen it now, over there?"),
            O(4, "witch", "{calm}I walked out there once, when Maren was ill. In the rain. She gave me a bottle, and she told me it wouldn't mend anything. {thinking}And she wouldn't take my gold.", "{calm}But Maren slept, that night. {shy}I send her turnips, every fall."),
            O("ilse", "{calm}She goes by at dusk, and she says, 'Evening.' And at dawn she says, 'Morning.' {happy}It's the best conversation I have all day. It's got a beginning and an end."),
            O("vesna", "{cross}She's written a tune about my CHAIR! {thinking}It's got the creak in it and everything. {happy}I've had to ask her to play it eleven times, to make sure."),
        },
        ["marigold"] = new[]
        {
            O("hanne", "{cross}She's WRONG about rye. {happy}And she's my best friend. {thinking}I think if she ever told me I was right, I'd have to sit down."),
            O("tobiah", "{happy}He looks over my hedge every morning and says 'Hm.' {thinking}There are five of them. There's 'Hm', and there's 'HM', and there's 'Hm?' {shy}I got a 'Hm!' for the beans."),
            O("bruno", "{happy}He keeps the sweepings for me! Everything that falls out of the drawers. It's the best bed in my garden, and nobody knows what's in it. {laugh}Not even the bed!"),
            O("brannock", "{shy}I used to be frightened of him. {thinking}And then I saw him carry a snail over the road. {surprised}He looked BOTH WAYS!"),
            O("dorran", "{happy}He mended my watering can, and he put a daisy on it, where the hole was. {laugh}He says it's 'a load-bearing daisy'."),
            O("ysolde", "{thinking}She ties up her tomatoes with real climbing knots. {surprised}I tried to pick one, and I couldn't get it out!"),
            O("aldous", "{shy}He asks me how you spell the flowers. {thinking}He knows how you spell the flowers! {happy}He just thinks I ought to sit down for a bit."),
            O("witch", "{happy}She's lovely! {thinking}She gave me a frog to hold while she looked for her glasses. {surprised}She doesn't wear glasses."),
            O("ilse", "{shy}She put a lamp by my gate. I'd never told her that I don't like the dark. {happy}She just said that the hedge looked as if it could do with one."),
            O("vesna", "{surprised}She played to my beans! {happy}They've gone up twice round the pole, and they're leaning over the fence towards the square!"),
        },
        ["hanne"] = new[]
        {
            O("tobiah", "{calm}White, no seeds in it, on account of his teeth. He tells me it's for the taste. {happy}And I say, 'Of course it is, Tobiah.'"),
            O("marigold", "{cross}Rye is a BREAD. {happy}She was this high when she first came in here, and she pushed a bean into my flour, to see if it'd grow. {laugh}It did!"),
            O("brannock", "{calm}The winter my chimney caught fire, he was up on the roof before I'd finished shouting. And then he went home without his hat. {thinking}I've still got it. I keep meaning to give it back."),
            O("dorran", "{laugh}He can't whisper! He told me about Marigold's surprise party, right across the square. {happy}She came anyway, bless her. She was ever so surprised."),
            O("aldous", "{thinking}He doesn't eat when he's writing. {wink}So I send it over cut up small and buttered already. Then it goes in without him noticing."),
            O("bruno", "{cross}That soup! He's lived on it since I've known him. {shy}I tasted it once, when he wasn't looking. {thinking}It only wanted a bit of pepper."),
            O(2, "ysolde", "{calm}She says thank you for every single thing, as if it might be the last one. {thinking}She keeps the crust in her pocket. In case. {happy}So I bake hers with rather a lot of crust."),
            O("witch", "{shy}She sends a frog with her order. {surprised}I'm not joking! It sits there on the counter, with a note round its neck. {laugh}And it waits for the change!"),
            O("ilse", "{calm}She's my last customer, and my first. She's going to bed when I'm getting up. {happy}We have a cup of something at the back door, and we don't say a word. I say one or two."),
            O("vesna", "{laugh}She pays in songs! {thinking}I've got a waltz for a week's bread, and a polka for the plum cake. {happy}Don't tell anybody, but I think that I'm the one who's cheating."),
        },
        ["brannock"] = new[]
        {
            O("tobiah", "{calm}Talks. {thinking}It's good. Then I don't have to."),
            O("marigold", "{thinking}Loud. {calm}Like birds. {happy}You'd notice, if it stopped."),
            O("hanne", "{calm}Up at four. Every day. I hear her light the ovens. {thinking}Then I know what time it is. {happy}Never needed a clock."),
            O("dorran", "{thinking}Loud. {calm}Good steel. Made me four cleavers. Never asked where they went."),
            O("aldous", "{calm}Wrote my father's name down properly. People get it wrong. {thinking}He came back twice, and asked my mother."),
            O("ysolde", "{thinking}Quiet feet. {calm}We met in the woods once, at night. Neither of us had heard the other one. {shy}We don't talk about it."),
            O(2, "bruno", "{surprised}Why? {cross}What's he said? {thinking}...Nothing. {calm}Good seeds."),
            O("witch", "{calm}Buys bones. Doesn't say what for. {thinking}I don't ask. {shy}She doesn't ask about the dog."),
            O("ilse", "{calm}Good. {thinking}She knows about the loaves. {calm}She's never said."),
            O("vesna", "{thinking}Noise. {calm}...{shy}Left, right, and turn. {surprised}What? {cross}I didn't say anything."),
        },
        ["dorran"] = new[]
        {
            O("tobiah", "{happy}When I was a lad he'd let me hit his scales with a hammer. 'Go on,' he'd say. 'See if they're honest.' {calm}They always were."),
            O("marigold", "{laugh}SHE WANTS A TROWEL 'with a kind face'! {thinking}I've had it on the bench for a week. {happy}I think I've got the nose right."),
            O("hanne", "{calm}That oven door of hers is my father's work. You can kick it, you can swing on it. {happy}I grease it for her every spring, and she gives me a loaf the size of a calf."),
            O("brannock", "{thinking}He'll want the fifth cleaver by next week. {calm}I could ask him where they go. {laugh}But he gives me that look, and I hear myself saying, 'Same as last time?'"),
            O("aldous", "{happy}He read me the smiths' names, out of the back of the old book. Eleven of them, and then me. {shy}He's left some room underneath."),
            O("ysolde", "{laugh}She had me make a watering can out of her HELMET! {happy}It's the only one in the valley with a visor."),
            O("bruno", "{thinking}I offered to oil his letter slot. It squeaks like a pig! {calm}He wouldn't have it. He says that's how he knows there's post."),
            O("witch", "{surprised}She had me out there to shoe the HUT! {thinking}Well, it's got claws. What do you do with claws? So I filed them. {laugh}IT PURRED!"),
            O("ilse", "{surprised}I THOUGHT SHE DIDN'T LIKE ME! {thinking}Because she always goes past last. {surprised}And then I found out that I blow her lamp out. {laugh}WHEN I LAUGH!"),
            O("vesna", "{happy}There's something wrong with my roof! It's got a TUNE in it! {thinking}I went up to look, and there was only a hairpin. {laugh}Best week's work I ever did!"),
        },
        ["aldous"] = new[]
        {
            O("tobiah", "{happy}He corrects my dates. 'That wasn't the year of the comet, Aldous. That was the year of the good beans.' {calm}I put down both."),
            O("marigold", "{thinking}She once came to register the birth of a marrow. {happy}It had a name and a weight. I could see no legal objection."),
            O("hanne", "{calm}I can only tell you how the village was. If you want to know how it IS, ask Hanne. {happy}She can tell by what they buy."),
            O("brannock", "{thinking}Under 'occupation' he put 'butcher'. Under 'other remarks' he put 'no'. {calm}And every winter I have to add something in the margin. Who he's dug out. Whose roof it was."),
            O("dorran", "{surprised}He came in to tell me a secret once. They heard it at the mill. {happy}It was a very nice secret."),
            O("bruno", "{happy}'One washtub, one man, one chest, one hen. Staying.' {calm}It's my favourite line in all these books. I've never been able to improve on 'staying'."),
            O(2, "ysolde", "{calm}She asked me not to write down what she used to be. So I put, 'Grower of tomatoes.' {thinking}She stood and looked at that for quite some time."),
            O("witch", "{thinking}I went out there to put her in the register. 'Date of birth?' I said. {surprised}And she said, 'Which one?' {calm}I've left it blank. It seemed safest."),
            O("ilse", "{thinking}She tells me that there are thirteen lamps in the village. {calm}I've counted fourteen. {wink}I'm waiting to see how long it takes her to mention it."),
            O("vesna", "{shy}I danced. {thinking}I looked it up. It had been twenty-six years, four months and a Sunday. {happy}I've underlined it."),
        },
        ["ysolde"] = new[]
        {
            O("tobiah", "{calm}He waves at everybody. {thinking}It's the first thing I look for, when I come home. If Tobiah's waving, nothing's wrong."),
            O("marigold", "{thinking}No sense of danger whatsoever. She came up behind me and put a wreath on my head. {surprised}Do you know how long it's been since anybody came up behind me? {shy}I wore it till supper."),
            O("hanne", "{happy}Give me six of her rolls from last week, and a sling, and I'd hold a bridge for you. {laugh}The fresh ones are for eating."),
            O("brannock", "{calm}Somebody taught that man to hunt, and somebody else taught him to be gentle about it. {thinking}You don't often get both in one coat."),
            O("dorran", "{calm}I took him my helmet. He put his thumb in the dent, and he looked at me, and he didn't ask. {happy}It's a marvellous watering can."),
            O("aldous", "{calm}He's the bravest of the lot. {thinking}He writes things down the way they were. I've known people who'd walk up to a dragon and couldn't do that."),
            O("bruno", "{thinking}Fountain at his back, two ways out, and a clear view of the road on both sides. {wink}For a man who says he's only selling radishes, that's a very good position."),
            O(2, "witch", "{calm}Wyn asked her the way once, on the marsh road. She sent us round in a circle three times, and home. {cross}We were furious! {thinking}...We'd have walked straight into something. She never said."),
            O("ilse", "{calm}I used to sit up and keep watch, the first winter. And I'd see her go round, and every light would come on. {thinking}One night I thought, 'She's got it', and I went to bed."),
            O("vesna", "{calm}She's got her back to the wall, and one eye on the road, and her bag packed. {thinking}I know that. I did that for years. {happy}She'll be all right. It wears off."),
        },
        ["bruno"] = new[]
        {
            O("tobiah", "{cross}He cheats! {calm}The day I put up my stall he came over with a chair. 'You'll want one of these,' he said. 'I'm not stopping,' I said. {happy}And he said, 'No. Nor was I.'"),
            O("marigold", "{happy}She wouldn't buy a thing off me for a year, because my seeds hadn't got names. {calm}So now I write the label twice. Once for the customers, and once for Marigold."),
            O("hanne", "{wink}She thinks I don't know about the pepper. She puts it in my flask, when I'm serving. {happy}I've got the best soup in the valley, and it's none of my doing."),
            O("dorran", "{laugh}He wished me a good morning once, from inside the smithy, with the door shut, and my awning moved!"),
            O("aldous", "{calm}He writes to the people the goats belong to. Very polite. {surprised}The goats have learned to open envelopes."),
            O("ysolde", "{thinking}Fourteen tomato seeds, every spring. Counted. I slipped her a fifteenth, for luck. {calm}She brought it back. She said she'd only got cover for fourteen."),
            O(2, "brannock", "{thinking}Brannock? {wink}Big boots. {surprised}No, nothing! {calm}Nice boots."),
            O("witch", "{shy}She comes at dusk, when I'm letting down the canvas. She wants the packets that nobody else will have. {thinking}I asked her once what comes up. {happy}'Nothing yet,' she said. 'It's shy.'"),
            O("ilse", "{calm}She's got a glass for looking at stars, and I've got one for looking at seeds. {happy}We swapped, one evening. {thinking}You know, it's much the same thing."),
            O("vesna", "{happy}'Off on Thursday,' she said. {laugh}I said, 'I was off on a Tuesday, myself. Thirty years ago.' {wink}She's not spoken to me since."),
        },
        ["witch"] = new[]
        {
            O("bruno", "{surprised}That beard! {thinking}There's a sparrow in there who knows more about the weather than I do. {calm}He keeps the back drawer for me. The seeds nobody believes in. {happy}Somebody has to."),
            O("marigold", "{laugh}She wished my hut a good morning! She asked it if it wanted anything from the village! {happy}It's been standing up straight ever since."),
            O("aldous", "{thinking}He asked for my date of birth. I gave him three. {laugh}And he said, 'Which would you prefer?' {happy}Such manners! I've put him down for a long life."),
            O("dorran", "{happy}The one who shouts? He did my hut's toenails. {calm}It still talks about it."),
            O("hanne", "{thinking}She's got something in a crock that's older than half my spells. It's alive, and she FEEDS it, and she's given it a name. {cross}And I'm the one they call a witch!"),
            O("brannock", "{happy}Good bones. {wink}A good heart, too, but he wouldn't sell me that."),
            O(4, "tobiah", "{calm}He came to me once, on foot, in the rain, for somebody else. {sad}I couldn't help. There aren't many I say that to. {thinking}He sends me forty turnips every fall. I never cared for turnips.", "{shy}I do now."),
            O(4, "ysolde", "{calm}There were two of them, once. I sent them home. {thinking}It only works the one time, that road. The next time they came by the other way. {sad}I've thought about that a good deal."),
            O("ilse", "{calm}She waves her lantern at my marsh lights. {happy}They wave back. They don't do that for anybody! {cross}They're supposed to be LURING her."),
            O("vesna", "{happy}She played at my door till the house got up and danced! {surprised}On those legs! {cross}Three hundred years of jam jars, all over the floor. {laugh}I've asked her back for Sunday."),
        },
        ["ilse"] = new[]
        {
            O("tobiah", "{calm}He takes his hat off to me at dusk, and puts it on again at dawn. {thinking}I asked him why. {happy}He said that somebody ought to keep count of me."),
            O("marigold", "{calm}She walks very fast between the lamps, and slowly under them. {thinking}So I put one more in. {happy}Now she only skips."),
            O("hanne", "{calm}She talks, and I don't, and the bread rises. {happy}It's a very good arrangement."),
            O("brannock", "{thinking}...{calm}Yes. {happy}He'd say the same."),
            O("dorran", "{calm}He's the loudest thing for thirty miles. {thinking}And he goes on tiptoe past my window at noon, with his boots in his hand. {happy}I can hear him doing it."),
            O("aldous", "{calm}He's got thirteen lamps in his book, and I know that he's counted. {happy}He goes past the fourteenth one very slowly, and he looks at me out of the corner of his eye."),
            O("ysolde", "{calm}Her light used to be on till four. {thinking}It's off by eleven now. {happy}I look at that window every night. It's the best dark window in the village."),
            O("bruno", "{thinking}He says that a seed's a star that's gone the wrong way. {calm}I've been trying to find something wrong with that for a year."),
            O("witch", "{calm}There are lights out there on the marsh. They want you to follow them. {thinking}I don't, but I always say good evening. {happy}It must be hard to be a light, and have nobody trust you."),
            O("vesna", "{calm}She plays at sundown, by the fountain. Something quick, with a lot of feet in it. {thinking}I've sold my clock. {happy}By the second verse I'm on the ladder."),
        },
        ["vesna"] = new[]
        {
            O("tobiah", "{laugh}He taps his foot, and when you look at it, it stops! {happy}I've got a tune now that only goes when nobody's looking."),
            O("marigold", "{happy}She sings along, and she gets every word wrong! {laugh}'The Miller's Trousers' has got a turnip in it now. I've kept it in."),
            O("hanne", "{happy}She feeds me as if I were seven people. {thinking}I had a coat with room in it, when I came. {laugh}It's just a coat now!"),
            O("brannock", "{surprised}He's got the best sense of time in the whole valley! {happy}He doesn't know. {wink}I'm not going to tell him, he'd stop."),
            O("dorran", "{laugh}The best audience in the valley! {happy}He applauds with HAMMERS!"),
            O("aldous", "{calm}You think that he's all paper, and then he puts out his hand for the next dance as if he'd never been away. {shy}Whoever taught him, she was good."),
            O("ysolde", "{thinking}She never sits near the music. She stands by the door. {calm}So I go and play by the door."),
            O("bruno", "{cross}We don't talk about Bruno. {thinking}He said a thing about Tuesdays."),
            O("witch", "{happy}Her house DANCES! {laugh}It's got no sense of rhythm at all, it only knows how to stamp! But it's so HAPPY about it!"),
            O("ilse", "{happy}She works the whole night so that everybody else can sleep! So I play her something quick at sundown, to get her up that ladder. {laugh}She nodded once. In time! I had to sit down."),
        },
    };
}
