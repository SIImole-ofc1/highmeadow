namespace Highmeadow.Core;

/// <summary>
/// How somebody talks about their quests: when the farmer says yes (<see cref="Good"/>), not now (<see cref="Later"/>),
/// comes by while it isn't done yet (<see cref="How"/>), or gives it up (<see cref="Never"/>).
/// </summary>
public sealed record Manners(string[] Good, string[] Later, string[] How, string[] Never);

public static partial class Quests
{
    static readonly Dictionary<string, Manners> Ways = new()
    {
        ["tobiah"] = new(
            new[]
            {
                "{happy}I knew it. I said to the scales this morning, 'Somebody'll do it.' {calm}No hurry. I'll be sitting here.",
                "{happy}Good. {thinking}I'd come along, but somebody's got to watch the chair.",
                "{laugh}That's settled, then! {happy}I feel better already, and I haven't done a thing.",
            },
            new[]
            {
                "{calm}It'll keep. {happy}Most things do, if you put them in the shade.",
                "{calm}Right you are. {thinking}I wasn't going anywhere.",
            },
            new[]
            {
                "{happy}There you are! {thinking}I was just thinking about it. How far have you got?",
                "{calm}Sit down a minute. {happy}How's it coming along?",
            },
            new[]
            {
                "{calm}Never mind. {thinking}I've not done all sorts of things in my life, and here I am. {happy}I'll think of something else.",
                "{calm}Fair enough. {happy}Ask me tomorrow, I'll have forgotten that I was sad about it.",
            }),
        ["marigold"] = new(
            new[]
            {
                "{happy}Oh, lovely! I'll go and tell the beans. {shy}They worry.",
                "{surprised}Really? {happy}Oh, you're a good one! I'd give you a hug, but I'm all over compost.",
                "{happy}I knew you would! {wink}The sunflowers turned round when you came in. They never do that.",
            },
            new[]
            {
                "{calm}That's all right. {happy}Nothing worth having ever came up in a hurry.",
                "{shy}No, no, of course. You've got your own garden to look after. {happy}Come by when you like!",
            },
            new[]
            {
                "{happy}Hello, you! {surprised}You've got a leaf in your hair. {calm}How's it going with my little job?",
                "{happy}Is it done? {shy}Sorry. I ask the seeds that, too, and it doesn't help them either.",
            },
            new[]
            {
                "{calm}Then it wasn't its season, that's all. {happy}We'll put something else in instead.",
                "{shy}Oh. Well! {happy}You can't make everything grow. I'll find you something you'll like better.",
            }),
        ["hanne"] = new(
            new[]
            {
                "{laugh}Oh, you treasure! {happy}Off you go, then, before I start crying into the dough!",
                "{happy}Wonderful! I'll put the kettle on. {thinking}No, wait, you'll be ages. {laugh}I'll put it on anyway!",
                "{happy}I could kiss you! {surprised}I've got flour on my face, haven't I? {laugh}Go on, go!",
            },
            new[]
            {
                "{calm}No? {happy}Well, take a biscuit all the same. You look like somebody who's got a lot on.",
                "{happy}Another time, then! {wink}I'll only ask you again, you know. I'm terrible.",
            },
            new[]
            {
                "{happy}There you are! {thinking}And? How far are we? {shy}I say 'we'. I've been sitting here eating the crusts.",
                "{surprised}Is it done? {happy}No, don't tell me, I can see it on your face. {calm}What's still missing?",
            },
            new[]
            {
                "{calm}Oh, pet, that's all right. {happy}Some loaves don't rise. You eat them with soup, and you start a new one.",
                "{happy}Then we won't talk about it any more! {calm}I'll have something else for you, I always have.",
            }),
        ["brannock"] = new(
            new[]
            {
                "{calm}Good.",
                "{thinking}...Good. {shy}Thank you.",
                "{calm}I thought so. {thinking}The badger thought so, too.",
            },
            new[]
            {
                "{calm}Mm.",
                "{calm}No hurry. {thinking}The woods aren't going anywhere.",
            },
            new[]
            {
                "{thinking}You walk louder when you're looking for something. {calm}Did you find it?",
                "{calm}Still at it? {happy}Good.",
            },
            new[]
            {
                "{calm}Then not. {thinking}I've turned round in the woods as well. That's how you come home.",
                "{thinking}...All right. {calm}There's always something else.",
            }),
        ["dorran"] = new(
            new[]
            {
                "{laugh}HAH! That's what I like to hear! {happy}Go on, then! I'll keep the fire up!",
                "{happy}Good! Shake on it! {surprised}Sorry! {shy}Was that the hand you write with?",
                "{laugh}I told the anvil you'd say yes! {happy}It owes me a beer now!",
            },
            new[]
            {
                "{happy}No? Not a bother! {laugh}The iron'll still be hard tomorrow!",
                "{calm}Right! Another day! {happy}Mind the bucket on your way out! {surprised}The OTHER bucket!",
            },
            new[]
            {
                "{surprised}WELL? {shy}Sorry. I'm not shouting. That's just how it comes out. {happy}Well? How is it going?",
                "{happy}Aha! There you are! {thinking}You don't look as if you'd finished. {laugh}I never do either!",
            },
            new[]
            {
                "{calm}Bah. Doesn't matter. {happy}You should see the things I've thrown in that corner!",
                "{thinking}Didn't take the heat, did it? {happy}Happens to the best steel! I'll have something else for you!",
            }),
        ["aldous"] = new(
            new[]
            {
                "{happy}Splendid! {thinking}I shall write that down. 'Said yes.' {laugh}There! It looks well, doesn't it?",
                "{happy}Oh, excellent. {calm}Most people say they'll think about it, and then one meets them in the street for years.",
                "{surprised}You will? {happy}My dear neighbour. I'd got a whole speech ready to persuade you. {thinking}I'll keep it for next time.",
            },
            new[]
            {
                "{calm}Quite right. {thinking}I've been meaning to do it myself since the spring of the big hail.",
                "{calm}Of course, of course. {happy}The valley's stood for eight hundred years. It'll stand till Thursday.",
            },
            new[]
            {
                "{happy}Ah! {thinking}Now, don't tell me. You're either finished, or you'd like to hear it all once more.",
                "{calm}There you are. {happy}I've left half a page free for you. How is it getting on?",
            },
            new[]
            {
                "{calm}Then we'll cross it out, very neatly. {happy}You wouldn't believe how much of history is crossed out.",
                "{thinking}Hm. {calm}No shame in that. {happy}There are whole shelves in here of things that nobody ever finished.",
            }),
        ["ysolde"] = new(
            new[]
            {
                "{calm}Good. {thinking}Eat something first. {happy}I mean that as an order.",
                "{happy}That's the spirit. {calm}Come back in one piece. It's the only thing I'm strict about.",
                "{calm}I thought you would. {wink}I've already told everybody that you'd said yes.",
            },
            new[]
            {
                "{calm}Knowing when not to is half of it. {happy}Off you go.",
                "{calm}As you like. {thinking}It won't go away. They never do.",
            },
            new[]
            {
                "{calm}Report. {laugh}Sorry. Old habit. {happy}How's it going?",
                "{thinking}You're standing better than last week. {calm}Is it done?",
            },
            new[]
            {
                "{calm}Then we go back, and we try another door. {happy}That isn't losing. Losing's when you're too proud to.",
                "{calm}All right. {thinking}I once walked away from a very small goose. {happy}I'll find you something else.",
            }),
        ["bruno"] = new(
            new[]
            {
                "{happy}You hear that? {thinking}That little click? That was something starting. {laugh}Or it was my knee.",
                "{laugh}Ha! I had a feeling about you. {happy}It was in my left boot. They're usually right, the left ones.",
                "{happy}Good! {calm}It's in the ground now. All it needs is you.",
            },
            new[]
            {
                "{calm}Then it stays in the packet a while. {happy}Seeds don't mind. They've got no idea what day it is.",
                "{happy}Later, then. {thinking}'Later' is a very big field. You can put nearly anything in it.",
            },
            new[]
            {
                "{happy}Ah, there it comes, up the road, on two legs! {calm}How's it growing?",
                "{thinking}Don't dig it up to look at it, that's what I always say. {happy}But since you're here: how far is it?",
            },
            new[]
            {
                "{calm}Not everything comes up. {happy}You'd be surprised how nice the ground is afterwards, though.",
                "{calm}Then that one's compost. {happy}And do you know what grows best on compost? {wink}The next one.",
            }),
        ["ilse"] = new(
            new[]
            {
                "{calm}Good. {thinking}I had two more reasons ready. {happy}I'll save them.",
                "{shy}You will? {calm}...{happy}I'd only got as far as your saying no.",
                "{calm}Thank you. {thinking}I'll leave a light on.",
            },
            new[]
            {
                "{calm}That's all right. {thinking}It's waited a hundred years. It's good at it.",
                "{calm}Later, then. {happy}I'm up.",
            },
            new[]
            {
                "{calm}Evening. {thinking}...You've got something to tell me, or you haven't. {happy}Both are all right.",
                "{thinking}I saw a light go by, a long way out. {calm}I thought, that'll be you. {shy}How far did you get?",
            },
            new[]
            {
                "{calm}Not every night's a clear one. {happy}There's always another one behind it.",
                "{thinking}Then not. {calm}You did go and look. Most people don't go and look.",
            }),
        ["vesna"] = new(
            new[]
            {
                "{happy}YES! {laugh}I knew it! I'd already told the dog!",
                "{laugh}Look at you! You said yes before I'd finished! {happy}I do that! It's how I got the goat!",
                "{happy}Ha! Off you go, then! {wink}I'll play you as far as the corner!",
            },
            new[]
            {
                "{happy}Later, then! {laugh}But it's got to be before Thursday!",
                "{thinking}No? {happy}Never mind! I'll hum it at you till you change your mind!",
            },
            new[]
            {
                "{happy}Well? WELL? {laugh}Tell me from the beginning! And do the voices!",
                "{surprised}There you are! {thinking}You're not done. You've got a half-done sort of walk. {happy}Go on, what's missing?",
            },
            new[]
            {
                "{laugh}Oh, leave it lying! {happy}I've left whole songs lying. Somebody'll trip over it, and be pleased.",
                "{calm}Doesn't matter. {happy}Wrong tune, that's all! I've got plenty more!",
            }),
        ["witch"] = new(
            new[]
            {
                "{surprised}What, just like that? {thinking}No bargain? No 'and what's in it for me'? {cross}You've got to be more careful in this marsh! {shy}...Good.",
                "{happy}Fu-fu! {calm}Then why are you still dripping on my floor?",
                "{laugh}The house likes that! {thinking}It's shaken its feathers. {cross}Now there's plaster in my soup.",
            },
            new[]
            {
                "{cross}Oh, NOW it's got things to do. {thinking}It came all the way through the marsh to tell me that. {calm}Go on, then.",
                "{calm}Hmpf. {wink}I've waited three hundred years for a decent cup of tea. I can wait for this.",
            },
            new[]
            {
                "{thinking}Fu-fu. I smell somebody who hasn't finished. {calm}Well?",
                "{cross}It isn't done. Don't tell me, I can see it, it's written on the back of your head. {calm}What do you want to know?",
            },
            new[]
            {
                "{thinking}Turn you into a newt, I could. {calm}But then who'd do the next one? {cross}Off with you.",
                "{calm}Can't, can't. {thinking}The last one who said that is a very happy hedgehog now. {laugh}I'm joking! {thinking}He wasn't happy.",
            }),
    };

    public static Manners WaysOf(string folk) => Ways[folk];
}
