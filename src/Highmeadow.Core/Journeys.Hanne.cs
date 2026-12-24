namespace Highmeadow.Core;

public static partial class Journeys
{
    // ───────────────────────── Hanne, who wants to know how they make it ─────────────────────────
    static Travels Hanne() => new("hanne")
    {
        Dream = "Wherever there's something on the stove.",
        Where = new[]
        {
            "{happy}A day off? {surprised}A whole one? {thinking}The bread's done, Bertha's fed... {happy}Give me two minutes, I'll put a clean apron on! Where to?",
            "{happy}I'll pack us something. {thinking}I'll pack us rather a lot. {laugh}What do you mean, they've got food there? THEIR food!",
            "{wink}I was hoping that you'd ask. I've been baking double since Monday. {happy}Where are you taking me?",
        },
        Again = "{happy}We've eaten our way round the lot! {thinking}I wouldn't say no to seconds, though. Where was it best?",
        TooLate = "{surprised}At this hour? The coach has gone, and I've got dough to set! {happy}Come before three, and I'm yours.",
        TooSoon = "{laugh}I'm still full from last time! {happy}Let me get a batch or two done. Ask me {days}.",
        Another = "{happy}Suit yourself! {thinking}I'll eat the sandwiches, then. They won't keep.",
        Far = "{thinking}Isn't it {season}? {happy}Well, it'll be something else when we get there. It's always harvest somewhere, that's how you get a full larder.",
        Trips = new Trip[]
        {
            new("fishmarket", "The fish market at dawn", "Down at the harbour, before the sun's up", Mild,
                "{happy}You've got to be there at five, or all the good ones are gone. {laugh}FIVE! That's a lie-in!",
                new[]
                {
                    "{happy}Smell that! {laugh}No, breathe in! That's what fresh smells like, it smells of nothing, and a bit of wet rope!",
                    "{calm}See him, with the big hands? Up all night in a boat. And she's been up since two for the ice, and that boy for the baskets. {thinking}And there I was, thinking it was just me and the ovens.",
                    "{shy}There's a whole lot of us, isn't there? Everybody who's up, so that there's something on the table.",
                },
                new[]
                {
                    new Reply("I'll carry the baskets!", 5, "{laugh}You've picked up the eels! {happy}Hold them by the... no, there's no end that you can hold them by! That's the trouble with eels!"),
                    new Reply("They should all get a bun.", 6, "{surprised}They... {happy}I've got four dozen in the bag! I KNEW I'd packed them for something! {shy}You are a good one. Go on, you take that side."),
                    new Reply("That one's looking at me.", 4, "{laugh}He's looking at everybody, that's a halibut! {happy}They've got both eyes on the one side, like Aldous when there's cake."),
                },
                new[] { "{happy}She's shown me how they do the pie, with the crust left open for the steam. {wink}I've shown her a thing or two, too." }, "fisher_pie", 2),
            new("noodles", "Noodles in the rain", "In a lane behind the big street, at night", Mild,
                "{thinking}There's a man with a pot, and eight stools, and that's all he's got. {happy}And people cross the sea for it. I want to see that pot.",
                new[]
                {
                    "{happy}Get in under the cloth, you're getting wet! {laugh}Now slurp. You've GOT to slurp, it's rude if you don't. Oh, my mother would faint.",
                    "{surprised}He's never washed it out. The pot! It's been on since his grandfather. {calm}He takes some out, and he puts some in, and it's never the same, and it's never another one.",
                    "{shy}It's Bertha. {happy}He's got a Bertha!",
                },
                new[]
                {
                    new Reply("(Slurp as loudly as you can.)", 6, "{laugh}THAT'S it! He's bowing! {happy}Everybody's looking! {shy}I've never been so proud of anybody's soup."),
                    new Reply("What's in it?", 4, "{thinking}Bones. Ginger. Something from the sea. And there's one that I can't get. {cross}I've had three bowls, and I can't GET it. {happy}I'll need another."),
                    new Reply("Did you tell him about Bertha?", 5, "{happy}I did! With my hands! {laugh}He thinks that she's my grandmother. He sends her his respects."),
                },
                new[] { "{happy}He wouldn't tell me. He just tapped his nose, and gave me a parcel. {wink}I'll have it worked out by Friday." }, "dumplings", 3),
            new("cheese", "The cheese cellar", "Under a mountain, forty steps down", Always,
                "{happy}They keep it in a hole in a mountain, and they go down every day, and they TURN it. {shy}Nobody's in a hurry. I'd like to see what that looks like.",
                new[]
                {
                    "{surprised}Look at them all! {calm}That's four hundred wheels. That one's as old as I am. {laugh}It's kept better!",
                    "{thinking}He knocks on them, see? With a little hammer. And he puts his ear to it, and it tells him when it's ready. {happy}I do that! I do that with loaves!",
                    "{calm}Bread's got a day. You're up at four, and it's gone by six, and you do it again. {shy}This one, he put on the shelf for somebody that he hadn't met yet.",
                },
                new[]
                {
                    new Reply("(Knock on her forehead, and listen.)", 6, "{laugh}Cheeky! {happy}Well? What does it say? {shy}...Ready. {laugh}You're making that up, it says 'What's for supper?'"),
                    new Reply("Do you wish that yours kept longer?", 5, "{thinking}...No. {calm}No. If it kept, they'd not come back in the morning. {happy}And I like it when they come back in the morning."),
                    new Reply("Which one's the oldest?", 4, "{happy}That one, at the back, with the hair on it! {laugh}No, that's the man. The cheese is behind him!"),
                },
                new[] { "{happy}He let me turn one. {shy}He's going to write my name on it. It'll be ready in nine years, and we've got to come and fetch it." }, "cheese", 4),
            new("chocolate", "The chocolate kitchen", "In the city, behind a brass door", FaWi,
                "{surprised}They've got a kitchen where they ONLY do chocolate? {happy}What do they do in the afternoon? {laugh}Don't tell me! More!",
                new[]
                {
                    "{surprised}Copper pans! Look at the SIZE of them! {happy}You could give a sheep a bath in that!",
                    "{calm}She pours it on the marble, and she goes at it with a knife, back and forth, and it goes from dull to... {surprised}Look! There! Did you see? It SHONE!",
                    "{shy}I was offered a place in a kitchen like this, once. White hats, and everybody in a row. I never even saw it by daylight. {thinking}I've sometimes wondered.",
                },
                new[]
                {
                    new Reply("And now that you've seen it?", 5, "{thinking}Nobody's come in. {calm}We've been here for an hour, and there's no bell on the door. Nobody's come in and said good morning. {happy}No. I'm all right where I am."),
                    new Reply("You'd have been the best in the row.", 6, "{shy}I'd have been the one with flour on her hat. {happy}...Say it again, though. The best in the row."),
                    new Reply("(Lick the spoon.)", 5, "{surprised}That's the MASTER'S spoon! {laugh}Give it here! Quick, before she turns round! ...Oh. Oh, that's not fair on other food."),
                },
                new[] { "{happy}She's given us the makings for a pot of it. {wink}And I had a good look at that knife." }, "hot_cocoa", 4),
            new("roofs", "Above the roofs", "In the big city, at supper time", SpSu,
                "{happy}You sit on top of a HOUSE, and somebody brings you things! {thinking}And I just sit there? {shy}What do I do with my hands?",
                new[]
                {
                    "{shy}He's put my napkin on my knees for me. {surprised}I didn't know what he was doing! I nearly hit him!",
                    "{calm}All those chimneys. Every one's somebody's supper. That one's got onions on, and somebody over there's burnt the milk.",
                    "{thinking}I've been up twice to help carry. He says that if I get up again, he'll have to give me wages.",
                },
                new[]
                {
                    new Reply("(Take both her hands, so that they've got something to do.)", 6, "{shy}Oh. {happy}Well, yes. That's one way. {laugh}How do I eat my soup? ...I don't mind. It can go cold."),
                    new Reply("Tonight you're the guest.", 5, "{thinking}Guest. {happy}I've had eleven thousand of them, and I never once... {shy}It's nice, isn't it? I hope that they thought it was this nice."),
                    new Reply("Is the bread any good?", 4, "{cross}It's from YESTERDAY. {thinking}They've warmed it up. They think that people can't tell. {laugh}I've left him a note!"),
                },
                new[] { "{happy}The pudding wobbled! All on its own! {surprised}I went in and asked, and they've written it down for me. {wink}He'd read my note." }, "panna_cotta", 2),
            new("spices", "The spice bazaar", "Under the great vaults, out of the sun", Always,
                "{happy}There's a street where it's nothing but cinnamon. A STREET! {thinking}I'll need a bigger bag. I'll need a cart.",
                new[]
                {
                    "{surprised}Stand still! {happy}That's cardamom. That's clove. That's... oh, that goes right up behind your eyes! What IS that?",
                    "{thinking}I buy cinnamon in a paper twist. That big. It has to do me till midwinter, and I count the pinches. {calm}They've got it here in hills. There's a cat asleep on it.",
                    "{happy}You've got to haggle, they're hurt if you don't. He said forty, and I said, 'What have your children had for breakfast?' {laugh}And now I'm invited on Sunday!",
                },
                new[]
                {
                    new Reply("What's the red one?", 5, "{wink}Try it. Just the tip of your finger. {surprised}Not all of... {laugh}WATER! Somebody! Milk! {happy}Oh, your face! You match it!"),
                    new Reply("You smell of all of it now.", 6, "{shy}Do I? Is it bad? {happy}...Good, then. You can have me in the cupboard with the gingerbread."),
                    new Reply("Take the cat home, too.", 4, "{laugh}She's not for sale! I asked! {thinking}He said that the shop belongs to HER."),
                },
                new[] { "{happy}I went in for a pinch of saffron, and I've come out with a carpet. {laugh}I don't know HOW! He was so nice about it!" }, "rug"),
            new("wintermarket", "The winter market", "Round the big tree, with snow falling", Wi,
                "{happy}Gingerbread as big as a door! {thinking}I've heard that they put pepper in it. {cross}I'd like a word about that.",
                new[]
                {
                    "{happy}Hold my mug. No, hold it with both hands, that's what it's FOR. Nobody drinks it. {laugh}It's a stove with a handle!",
                    "{calm}Everybody's got red noses, and nobody's cross. It's the one time of the year. They stand about in the freezing cold, and they're warm as toast.",
                    "{shy}I'm always behind the counter for this. Twenty winters. I hand it over, and I say, 'Merry Christmas', and they go off to somebody.",
                },
                new[]
                {
                    new Reply("This year you go off with somebody.", 6, "{shy}...I do, don't I? {happy}Look at me! I'm on the OTHER SIDE of the counter! {surprised}Oh, now I'm crying in the mulled wine. That's thrown the spices right out."),
                    new Reply("And the pepper?", 4, "{thinking}...It's good. {cross}It's GOOD, it's got no business being so good. {laugh}Don't you ever tell Aldous that I said so!"),
                    new Reply("(Share your scarf with her.)", 6, "{happy}It's not long enough! {shy}You'll have to come closer. No, closer. {laugh}There. We're a parcel."),
                },
                new[] { "{happy}Hot nuts, in a paper bag! Put them in your pocket, they'll keep you warm all the way home. {wink}If you leave them alone." }, "candied_hazelnuts", 4),
            new("canals", "The city on the water", "By boat, because there's no other way", SpSu,
                "{surprised}The streets are WATER? {thinking}How do they get the flour in? {happy}I've got to know how they get the flour in.",
                new[]
                {
                    "{happy}There! That's how! A flour boat! {laugh}He's got the sacks at the front, and his dog at the back, to keep it level!",
                    "{calm}She lets down a basket from the third floor, look, and the baker puts the rolls in, and up they go. They've been doing that since her mother. They've never been closer than that.",
                    "{thinking}I'd want to see who's eating them. I'd be up those stairs.",
                },
                new[]
                {
                    new Reply("(Rock the boat a bit.)", 5, "{surprised}DON'T you... {laugh}I can't swim! I float! There's a difference! {happy}Stop it! ...Do it again."),
                    new Reply("I'd climb up to the third floor for you.", 6, "{shy}With the rolls? {happy}You'd eat them on the way. You'd get there with a bag of crumbs, and I'd let you in."),
                    new Reply("Does the man at the back sing?", 4, "{thinking}He says that it's extra. {laugh}I said, 'I'll give you a bun', and now he won't STOP!"),
                },
                new[] { "{happy}They blow lamps here, out of nothing but sand and puff! {shy}I thought, for beside your bed. So that you've got one on, when I'm up at four." }, "floor_lamp"),
            new("station", "The great station", "Under the clock, with an hour to spare", Always,
                "{shy}You can go anywhere from there. Anywhere at all. {thinking}I went through it once, with my case. I never looked up.",
                new[]
                {
                    "{calm}I sat on that bench. When I'd been to see the forty ovens. I had an hour, and I sat there with my case on my knees, and I looked at my shoes.",
                    "{surprised}It's got STARS on the ceiling! {laugh}Twenty platforms, and gold stars, and I was looking at my shoes!",
                    "{happy}They're all running, look at them. And there's one fellow with flowers, who isn't. He's been looking at that clock since we came in.",
                },
                new[]
                {
                    new Reply("What were you thinking, on the bench?", 6, "{calm}That it was half past three. {shy}And that somebody would be coming in for their loaf, and that they'd find the door shut. {happy}And that it'd be you."),
                    new Reply("Shall we just take the next one?", 5, "{surprised}Where's it go? {laugh}You don't KNOW! {thinking}...We'd be back for the ovens? {happy}Then go on! One stop! I've never been one stop to nowhere!"),
                    new Reply("There she is! The one he's waiting for!", 5, "{happy}Oh, LOOK at them! {surprised}Mind the flowers! {shy}...They've squashed the flowers. {laugh}Good."),
                },
                new[] { "{happy}I've bought us a clock. {wink}So that we know what we're NOT hurrying for." }, "cuckoo_clock"),
            new("fondue", "Fondue in the snow", "At the last inn before the pass", Wi,
                "{happy}It's cheese, and it's hot, and you sit round it with a fork! {laugh}Whoever thought of that ought to have a statue!",
                new[]
                {
                    "{happy}Feet up on the stove! Everybody does! {laugh}That's not your sock. That's that gentleman's!",
                    "{thinking}Now, there are rules. You stir it round to the right. You never drink cold water. And if you lose your bread in it, you've got to pay a forfeit.",
                    "{wink}The forfeit's a kiss. The landlord says so. {happy}...You're holding on to that bread very tight.",
                },
                new[]
                {
                    new Reply("(Let go of your bread.)", 6, "{laugh}You did that on PURPOSE! {shy}...Rules are rules. {happy}Oh, look, now I've dropped mine. What a pity. I'm normally so good with a fork."),
                    new Reply("Is this bread yours?", 5, "{happy}I brought four loaves! {thinking}You've got to have a crust on it, or it's all over. The landlord cried. {laugh}He's got one under his arm. He won't put it down."),
                    new Reply("We're snowed in, by the look of it.", 5, "{surprised}Are we? {thinking}Who'll light the... {calm}...Dorran's got a key. {happy}Dorran's got a key, and there's a whole wheel left. Move up."),
                },
                new[] { "{happy}The landlord's given us what was hanging over the stove. {laugh}He says that he'll marry the bread, if you don't." }, "salami", 3),
            new("aqueduct", "Under the aqueduct", "By the river, with a rug and a basket", SpSu,
                "{happy}A proper picnic! {thinking}There's a bridge there that's two thousand years old. {laugh}I've got a cake tin that's older!",
                new[]
                {
                    "{calm}No mortar in it. Not a spoonful. They just cut every stone so that it leans on the next one, and they've all been leaning ever since.",
                    "{happy}Sit down! Not there, that's the cake. {thinking}There's the pie, and the other pie, and the eggs, and that's in case we want something.",
                    "{shy}I timed it. It's twenty past two. I don't think that I've been outside at twenty past two since I was a girl. {calm}It's got a different light.",
                },
                new[]
                {
                    new Reply("(Lean on her, like the stones.)", 6, "{shy}You're heavy. {happy}No, stay there. That's how it works. If one of us moves, there's two thousand years gone."),
                    new Reply("What's in the other pie?", 4, "{happy}The first pie! {laugh}No! Gooseberries. But you believed me! You looked!"),
                    new Reply("We could do this every week.", 5, "{surprised}Every... {thinking}If I set the dough at three, and Dorran did the shutters... {happy}You'd better mean it! I've started working it OUT!"),
                },
                new[] { "{happy}Take the cake with you. {laugh}What's left. I don't know how there's any left. I made three." }, "strawberry_cake", 2),
        },
    };
}
