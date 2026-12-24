namespace Highmeadow.Core;

/// <summary>One of the things that win somebody's heart: what it is, how often, and what they say when it's been done.</summary>
public sealed record CourtStep(string Id, string Text, int Count, string Done);

/// <summary>A little evening at somebody's home: what they say, what the farmer can say to it, and how it ends.</summary>
public sealed record Evening(string Id, string[] Say, Reply[] Replies, params string[] End);

/// <summary>How somebody feels about the farmer just now.</summary>
public enum Feeling { Calm, Fond, InLove, Missing, Worried, Proud, Jealous, Sad, Hurt }

/// <summary>
/// One of the four the farmer can fall in love with, as that: how she wants to be approached, how she takes it when
/// she's asked, what she's like to be with, and what she's like when she's been hurt. No two of them are alike.
/// </summary>
public sealed record Courtship(string Key)
{
    /// <summary>How she wants to be approached, in a sentence or two.</summary>
    public required string Manner { get; init; }
    public required CourtStep[] Steps { get; init; }
    /// <summary>The farmer asks her: one of the big pictures, like a chapter.</summary>
    public required HeartScene Asking { get; init; }
    /// <summary>What she says when she's asked by somebody who's going out with {other}.</summary>
    public required string[] Taken { get; init; }
    /// <summary>What she says when the farmer thinks better of it, for the sake of {other}; and when they'd like to stay for the evening.</summary>
    public required string Loyal { get; init; }
    public required string Stay { get; init; }
    /// <summary>How she greets somebody who has hurt her: two for when it's fresh, two for later, two for when it's nearly over.</summary>
    public required string[] Cold { get; init; }
    /// <summary>She won't talk; and all she answers when she does.</summary>
    public required string Refuses { get; init; }
    public required string[] Short { get; init; }
    /// <summary>Ways of saying sorry: what each does (see <see cref="Courting.Hurts"/>), and what she says to it.</summary>
    public required Reply[] Sorry { get; init; }
    /// <summary>What she says to a present while she's hurt: one that she likes, and one that she doesn't.</summary>
    public required string Peace { get; init; }
    public required string NoPeace { get; init; }
    /// <summary>It's all right again.</summary>
    public required string MadeUp { get; init; }
    public required (Feeling How, string Line)[] Feels { get; init; }
    public required string[] Hugs { get; init; }
    public required string[] Kisses { get; init; }
    /// <summary>Asked for a walk; told that that's far enough; when it's late; and at the door of a castle or a crypt.</summary>
    public required string Walk { get; init; }
    public required string WalkEnd { get; init; }
    public required string WalkLate { get; init; }
    public required string Waits { get; init; }
    /// <summary>What she says by the way, and where: "woods", "water", "village", "farm", "ruin", "night", "rain", "snow", or "" for anywhere.</summary>
    public required (string Where, string Line)[] Strolls { get; init; }
    /// <summary>The two of them part, kindly.</summary>
    public required string[] Parting { get; init; }
    /// <summary>When she's at home to a visitor, in minutes of the day.</summary>
    public required (int From, int To) AtHome { get; init; }
    public required Evening[] Evenings { get; init; }
    /// <summary>Letters she writes: the first when she's won, the others while the two of them are together.</summary>
    public required (string Id, string Text)[] Letters { get; init; }
    /// <summary>What there is to be said in the morning when she has been over and helped.</summary>
    public required string Dawn { get; init; }
}

/// <summary>
/// Falling in love in Highmeadow. Four women can be courted, by any farmer, and each has a manner of her own. One at a
/// time: whoever goes out with two loses both, and has a good deal to put right before either has a kind word for them.
/// </summary>
public static partial class Courting
{
    /// <summary>From this many hearts on, and with everything done that matters to her, she can be asked.</summary>
    public const int AskFrom = 8, ChaptersFirst = 2;
    /// <summary>From this many hearts on the farmer is welcome at her home.</summary>
    public const int HomeFrom = 4;
    /// <summary>Points for a thing done that matters to her.</summary>
    public const int StepPoints = 8;
    /// <summary>How hurt somebody is at the most, and what a night, a present and a kind word take off it.</summary>
    public const int Hurts = 100, ByNight = 4, ByGift = 12, ByLovedGift = 20, ByQuest = 25;
    /// <summary>Friendship lost when it comes out, and when the two part in peace.</summary>
    public const int LostByLies = 40, LostByParting = 12;

    public static Courtship? Of(Villager? v) => v?.Folk == null ? null : All.FirstOrDefault(c => c.Key == v.Folk);

    /// <summary>One of the four.</summary>
    public static bool IsOne(Villager? v) => Of(v) != null;

    static int Today(GameState s) => s.Clock.TotalDays + 1;

    /// <summary>Whether something was done with her today already ("hug", "kiss", "sorry", "evening"...).</summary>
    public static bool DoneToday(GameState s, Villager v, string what) => v.Bond.Days.GetValueOrDefault(what) == Today(s);
    static bool Once(GameState s, Villager v, string what)
    {
        if (DoneToday(s, v, what)) return false;
        v.Bond.Days[what] = Today(s);
        return true;
    }

    // ───────────────────────── Winning her ─────────────────────────

    public static int Count(Villager v, CourtStep step) => Math.Min(step.Count, v.Bond.Court.GetValueOrDefault(step.Id));
    public static bool Done(Villager v, CourtStep step) => Count(v, step) >= step.Count;
    public static bool Won(Villager v) => Of(v) is { } c && c.Steps.All(st => Done(v, st));

    /// <summary>
    /// Something happened that may matter to one of them. <paramref name="what"/>: it only counts once for each of these
    /// (a kind of crop, a day). Returns the step if that was the last of it.
    /// </summary>
    public static CourtStep? Note(GameState s, string who, string step, string? what = null)
    {
        if (s.Somebody(who) is not { } v || Of(v) is not { } c || v.Bond.Hurt > 0) return null;
        // (Not before the two have met.)
        if (!v.Bond.Any && s.Counter("met:v" + v.Id) == 0) return null;
        var it = c.Steps.FirstOrDefault(x => x.Id == step);
        if (it == null || Done(v, it)) return null;
        if (what != null)
        {
            string mark = step + ":" + what;
            if (v.Bond.CourtSeen.Contains(mark)) return null;
            v.Bond.CourtSeen.Add(mark);
        }
        v.Bond.Court[step] = v.Bond.Court.GetValueOrDefault(step) + 1;
        s.CourtSteps.Enqueue((v, it));
        if (!Done(v, it)) return null;
        v.Bond.CourtSeen.RemoveAll(m => m.StartsWith(step + ":"));
        v.Bond.CourtNews.Add(step);
        s.Befriend(v, StepPoints);
        if (Won(v)) Write(v, 0);
        return it;
    }

    static string Day(GameState s) => s.Clock.TotalDays.ToString();

    /// <summary>She has said hello: from now on it's counted how long the farmer stays away.</summary>
    internal static void Greeted(GameState s, Villager v)
    {
        if (Of(v) != null) v.Bond.Days["hello"] = Today(s);
    }

    /// <summary>The farmer has stopped to talk to somebody.</summary>
    internal static void Talked(GameState s, Villager v)
    {
        int m = s.Clock.Minutes;
        switch (v.Folk)
        {
            case "marigold" when m is >= 9 * 60 and < 17 * 60: Note(s, "marigold", "daylight", Day(s)); break;
            case "hanne" when m is >= 5 * 60 and < 9 * 60: Note(s, "hanne", "early", Day(s)); break;
            case "ilse" when AfterDark(s): Note(s, "ilse", "night", Day(s)); break;
            case "vesna" when v.Bond.Days.Remove("story"): Note(s, "vesna", "story"); break;
        }
    }

    /// <summary>It's dark out, or getting there.</summary>
    public static bool AfterDark(GameState s) => s.Clock.Minutes >= 19 * 60 || s.Clock.Minutes < 5 * 60;

    /// <summary>Ilse tells a friend what tomorrow's sky will do, once in an evening. Null when there's nothing to tell.</summary>
    internal static string? SkyTonight(GameState s, Villager v)
    {
        if (v.Folk != "ilse" || v.Hearts < 4 || v.Bond.Hurt > 0 || !AfterDark(s) || !Once(s, v, "sky")) return null;
        return DayCycle.Tomorrow(s) switch
        {
            Weather.Rain => " {thinking}The moon's got a ring round it. {calm}It'll rain tomorrow. You can leave your can at home.",
            Weather.Snow => " {calm}Smell that? It'll snow tomorrow. {happy}They always go a bit quiet up there, before it does.",
            _ => " {calm}It'll be fine tomorrow. {thinking}They're twinkling, but they're not in a hurry.",
        };
    }

    /// <summary>Ilse keeps a lamp burning on the farmer's doorstep.</summary>
    public static bool DoorstepLamp(GameState s) => s.Somebody("ilse") is { Hearts: >= 7 } v && v.Bond.Hurt == 0;

    /// <summary>One of the counters went up (see <see cref="GameState.Bump"/>), or something else was done.</summary>
    internal static void Deed(GameState s, string key, string? what)
    {
        switch (key)
        {
            case Achievements.Harvested when what != null: Note(s, "marigold", "beds", what); break;
            case "emote:Dance@vesna": Note(s, "vesna", "dance", Day(s)); break;
            case "emote:Guitar@vesna" when s.Clock.Minutes >= 17 * 60 || s.Clock.Minutes < 5 * 60: Note(s, "vesna", "play", Day(s)); break;
            case "emote:Guitar": s.Bump(Achievements.Tunes); break;
            case "ate" when what != null && HannesOwn(s, what): Note(s, "hanne", "eat", what); break;
            case "boss" or Achievements.CastleChests or Achievements.CryptChests:
                if (s.Somebody("vesna") is { } v && Of(v) is { } c && !Done(v, c.Steps.First(x => x.Id == "story"))) v.Bond.Days["story"] = Today(s);
                break;
        }
    }

    /// <summary>It's something out of Hanne's oven.</summary>
    static bool HannesOwn(GameState s, string item) => s.Somebody("hanne") is { } h && VillagerDb.Bakes(h).Contains(item);

    /// <summary>She was given something.</summary>
    internal static void Given(GameState s, Villager v, ItemDef def)
    {
        switch (v.Folk)
        {
            case "marigold" when Bonds.KindsOf(def).Contains("#flower"): Note(s, "marigold", "flowers", def.Id); break;
            case "hanne" when Bonds.KindsOf(def).Contains("#cooked") && !HannesOwn(s, def.Id): Note(s, "hanne", "cook", def.Id); break;
            case "ilse" when def.Id == "crystal": Note(s, "ilse", "crystal"); break;
        }
    }

    /// <summary>A light was put down somewhere: is it by Marigold's door?</summary>
    public static CourtStep? LightAt(GameState s, int x, int y)
    {
        if (s.World.IsInterior || s.Somebody("marigold") is not { } v || s.Outdoors.BuildingById(v.HomeId) is not { } home) return null;
        var door = home.DoorFront;
        return Math.Abs(door.X - x) <= 5 && Math.Abs(door.Y - y) <= 5 ? Note(s, "marigold", "light") : null;
    }

    /// <summary>Things to do with each of them that nobody else would think of: Hanne's washing up, being quiet with Ilse, a race with Vesna.</summary>
    public static string? Pastime(GameState s, Villager v) => v.Bond.Hurt > 0 || v.Hearts < 1 ? null : v.Folk switch
    {
        "hanne" when s.World.IsSomebodys && s.Clock.Minutes >= 17 * 60 && !DoneToday(s, v, "wash") => "Wash up",
        "ilse" when AfterDark(s) && !DoneToday(s, v, "quiet") => "(Say nothing.)",
        "vesna" when !s.World.IsInterior && !DoneToday(s, v, "race") => "Race you!",
        _ => null,
    };

    static readonly string[] Washing =
    {
        "{happy}You wash, I'll dry! {thinking}Not like that. In CIRCLES. {laugh}Who brought you up, wolves?",
        "{calm}You can tell a lot about people by how they do the bottom of a pan. {happy}You do the bottom. {wink}You'll do.",
        "{laugh}You've got suds on your ear! {thinking}No, the other one. {happy}No, both!",
        "{happy}That's the last of the big tins. {shy}Do you know, it's my favourite bit of the day, now? I used to put it off till ten.",
        "{calm}My mother sang when she washed up. {thinking}I never do. {happy}I would, if somebody held the low part.",
    };
    static readonly string[] Quiet =
    {
        "{calm}... {thinking}... {calm}... {happy}Thank you.",
        "{calm}... {surprised}There, a shooting... {calm}...",
        "{calm}... {thinking}(An owl goes over. The lamp hums. Neither of you says anything, and it isn't awkward at all.) {happy}...",
        "{calm}... {shy}I nearly said something. {calm}...",
        "{calm}... {happy}... {thinking}You can hear the fountain from here, if nobody talks. {calm}...",
    };
    /// <summary>What Vesna says before a race, when she's lost it, and when she's won.</summary>
    static readonly string[] Off =
    {
        "{happy}To the end of the village! {laugh}Last one there's a pickled egg! {wink}Ready? One, two...", "{wink}You'll lose! {happy}To the last house, and no holding on to my skirt! One, two...",
        "{laugh}In THOSE boots? {happy}Come on, then! The last house! One, two...",
    };
    static readonly string[] Beaten =
    {
        "{surprised}You WON! {laugh}You great long-legged heron! {happy}I had a stone in my shoe. I had two shoes in my shoe!", "{laugh}All right, all RIGHT! {happy}Stop jumping about! {shy}...No, don't stop. It suits you.",
        "{surprised}How did you...! {thinking}You cut the corner by the fountain. {laugh}So did I!",
    };
    static readonly string[] Ahead =
    {
        "{laugh}HA! {happy}Pickled egg! PICKLED EGG! {wink}Same again tomorrow? I'll do it hopping.", "{happy}What kept you? {laugh}I've been here for DAYS, I've had a birthday!", "{laugh}I looked round, and you were going like a wardrobe! {happy}Take a run-up tomorrow!",
    };

    public static string RaceStart(Random rng) => Off[rng.Next(Off.Length)];
    /// <summary>The race is run: what she says to it.</summary>
    public static string Raced(GameState s, Villager v, bool won, Random rng)
    {
        if (Once(s, v, "race")) s.Befriend(v, won ? 3 : 2);
        if (won) Note(s, "vesna", "race");
        return won ? Beaten[rng.Next(Beaten.Length)] : Ahead[rng.Next(Ahead.Length)];
    }

    /// <summary>The washing up is done, or a while has gone by in silence. Null if it has been today.</summary>
    public static string? PassTime(GameState s, Villager v, Random rng)
    {
        if (v.Folk is not ("hanne" or "ilse") || !Once(s, v, v.Folk == "hanne" ? "wash" : "quiet")) return null;
        bool wash = v.Folk == "hanne";
        s.Clock.Minutes = Math.Min(s.Clock.Minutes + (wash ? 35 : 20), Math.Max(s.Clock.Minutes, 25 * 60));
        s.Befriend(v, 2);
        Note(s, v.Folk, wash ? "wash" : "quiet", Day(s));
        var lines = wash ? Washing : Quiet;
        return lines[rng.Next(lines.Length)];
    }

    /// <summary>Ilse has lit a lamp with the farmer beside her.</summary>
    public static void LampLit(GameState s, int lamp) => Note(s, "ilse", "lamps", $"{Day(s)}:{lamp}");

    // ───────────────────────── One at a time ─────────────────────────

    /// <summary>Whoever the farmer is going out with, or null.</summary>
    public static Villager? Sweetheart(GameState s) => s.Villagers.FirstOrDefault(v => v.Bond.Since > 0);
    public static bool Together(Villager v) => v.Bond.Since > 0;

    /// <summary>For how many days the two have been together.</summary>
    public static int DaysTogether(GameState s, Villager v) => v.Bond.Since > 0 ? Today(s) - v.Bond.Since : 0;

    /// <summary>She can be asked now. (Going out with somebody else doesn't stop anybody from asking. It ought to.)</summary>
    public static bool CanAsk(GameState s, Villager v) =>
        Of(v) != null && !Together(v) && v.Bond.Hurt == 0 && v.Hearts >= AskFrom && Won(v) && v.Bond.Scenes.Count >= ChaptersFirst;

    /// <summary>What's still missing, for her page.</summary>
    public static string? Missing(Villager v) =>
        Of(v) is not { } c || Together(v) ? null
        : v.Bond.Hurt > 0 ? "First there's something to put right."
        : !Won(v) ? "Do what matters to her, and be there."
        : v.Bond.Scenes.Count < ChaptersFirst ? "There's more of her story to hear first."
        : v.Hearts < AskFrom ? "Give it a little more time."
        : "You could ask her.";

    /// <summary>The two of them are together from today.</summary>
    public static void Begin(GameState s, Villager v)
    {
        if (Of(v) == null || Together(v)) return;
        v.Bond.Since = Today(s);
        v.Bond.Parted = 0;
        s.Bump(Achievements.Sweetheart, 1, v.Folk);
        Write(v, 1);
        s.RefreshFriends();
    }

    /// <summary>Something with a heart to it is being done with somebody else, while there's a sweetheart: who, or null if all's well.</summary>
    public static Villager? Behind(GameState s, Villager with) => Of(with) != null && Sweetheart(s) is { } own && own != with ? own : null;

    /// <summary>They've talked to each other, those two. Neither wants anything to do with the farmer now.</summary>
    public static void FoundOut(GameState s, Villager one, Villager other)
    {
        foreach (var v in new[] { one, other })
        {
            var b = v.Bond;
            b.Since = 0;
            b.Hurt = Hurts;
            b.MadeUp = false;
            b.CourtNews.Clear();
            s.Befriend(v, -LostByLies);
        }
        (one.Bond.HurtOver, other.Bond.HurtOver) = (other.Name, one.Name);
        s.Bump(Achievements.TwoAtOnce);
        s.RefreshFriends();
    }

    /// <summary>The two part, without a hard word. She's sad for some days, and that's all.</summary>
    public static void Part(GameState s, Villager v)
    {
        if (!Together(v)) return;
        v.Bond.Since = 0;
        v.Bond.Parted = Today(s);
        s.Befriend(v, -LostByParting);
        s.RefreshFriends();
    }

    // ───────────────────────── When she's been hurt ─────────────────────────

    public static bool IsHurt(Villager v) => v.Bond.Hurt > 0;

    /// <summary>What's added to every price of hers while she's hurt: up to half as much again.</summary>
    public static float Dearer(Villager v) => v.Bond.Hurt <= 0 ? 0 : 0.2f + 0.3f * v.Bond.Hurt / Hurts;
    /// <summary>And how much less she pays.</summary>
    public static float PaysLess(Villager v) => v.Bond.Hurt <= 0 ? 0 : 0.1f + 0.2f * v.Bond.Hurt / Hurts;

    /// <summary>What she says over the counter when it's somebody she's cross with. Null if she isn't.</summary>
    public static string? AtTheTill(Villager v, bool selling) => v.Bond.Hurt <= 0 ? null : (v.Folk, selling, Refuses(v)) switch
    {
        ("marigold", false, true) => "{cross}Everything's dearer today. {sad}No, not for everybody. {cross}For YOU.",
        ("marigold", false, _) => "{thinking}It's still a bit dearer, for you. {sad}I did put it down a little this morning. I don't know why.",
        ("marigold", true, _) => "{sad}I'll take them. {cross}I won't pay what I used to. {sad}I think that I used to pay for who was bringing them.",
        ("hanne", false, true) => "{cross}Those are the prices. {thinking}Funny, they went up when the bell rang. {cross}It must be the damp.",
        ("hanne", false, _) => "{thinking}I've rubbed some of it off the slate again. {cross}Not all of it! Don't you go looking pleased.",
        ("hanne", true, _) => "{cross}Put it on the scales. {sad}I've changed the scales.",
        (_, true, _) => "{cross}I'll give you half of what I'd give a stranger. {sad}Strangers haven't done anything.",
        _ => "{cross}It costs what it costs. {sad}It costs more when it's you.",
    };

    /// <summary>Whether she'll talk at all.</summary>
    public static bool Refuses(Villager v) => v.Bond.Hurt > Hurts * 2 / 3;

    /// <summary>One of her answers when she's in no mood to give one, or null if she'll answer properly.</summary>
    public static string? Shortly(Villager v, Random rng) =>
        v.Bond.Hurt > 0 && Of(v) is { } c && rng.Next(Hurts) < 35 + v.Bond.Hurt ? Fill(c.Short[rng.Next(c.Short.Length)], v) : null;

    /// <summary>The farmer says sorry, one way or another: once a day. Her answer, or null if it's been said today.</summary>
    public static string[]? SaySorry(GameState s, Villager v, int which)
    {
        if (Of(v) is not { } c || v.Bond.Hurt <= 0 || !Once(s, v, "sorry")) return null;
        var r = c.Sorry[Math.Clamp(which, 0, c.Sorry.Length - 1)];
        // (The same words again do less.)
        int does = v.Bond.LastSorry == which ? r.Points / 3 : r.Points;
        v.Bond.LastSorry = which;
        Soothe(s, v, does);
        return r.Answer;
    }

    /// <summary>It hurts a little less.</summary>
    public static void Soothe(GameState s, Villager v, int by)
    {
        if (v.Bond.Hurt <= 0) return;
        v.Bond.Hurt = Math.Max(0, v.Bond.Hurt - by);
        if (v.Bond.Hurt > 0) return;
        v.Bond.MadeUp = true;
        v.Bond.HurtOver = null;
        s.RefreshFriends();
    }

    // ───────────────────────── How she feels ─────────────────────────

    public static Feeling Feels(GameState s, Villager v)
    {
        if (Of(v) == null) return Feeling.Calm;
        var b = v.Bond;
        if (b.Hurt > 0) return Feeling.Hurt;
        if (b.Parted > 0 && Today(s) - b.Parted < 5) return Feeling.Sad;
        bool love = Together(v);
        if (!love && v.Hearts < 5) return Feeling.Calm;
        if (s.Health <= s.MaxHealth * 0.35f) return Feeling.Worried;
        if (love && Rival(s, v) != null) return Feeling.Jealous;
        if (s.Counter("bossday") is > 0 and var won && Today(s) - won <= 1) return Feeling.Proud;
        int seen = b.Days.GetValueOrDefault("hello");
        if (seen > 0 && Today(s) - seen >= (love ? 3 : 6)) return Feeling.Missing;
        return love ? Feeling.InLove : Feeling.Fond;
    }

    /// <summary>Another of the four who had a present from the farmer today, which she has heard about.</summary>
    static Villager? Rival(GameState s, Villager v) => s.Villagers.FirstOrDefault(o => o != v && Of(o) != null && o.Bond.GivenToday && o.Bond.LastGift is { } g
        && ItemDb.Exists(g) && Bonds.TasteFor(o, ItemDb.Get(g)) == Taste.Loves && !Bonds.IsBirthday(o, s.Clock));

    /// <summary>
    /// What she says to the farmer out of what she feels, or null if she's got nothing on her heart just now. Asked at
    /// each hello: what has only just happened comes first, and then the first hello of the day.
    /// </summary>
    internal static string? Hello(GameState s, Villager v, Random rng)
    {
        if (Of(v) is not { } c) return null;
        var b = v.Bond;
        if (b.Hurt > 0)
        {
            int band = b.Hurt > Hurts * 2 / 3 ? 0 : b.Hurt > Hurts / 3 ? 2 : 4;
            return Fill(c.Cold[band + rng.Next(2)], v);
        }
        if (b.MadeUp)
        {
            b.MadeUp = false;
            return Fill(c.MadeUp, v);
        }
        if (b.CourtNews.Count > 0)
        {
            string id = b.CourtNews[0];
            b.CourtNews.RemoveAt(0);
            if (c.Steps.FirstOrDefault(st => st.Id == id) is { } done) return Fill(done.Done, v);
        }
        var how = Feels(s, v);
        if (how == Feeling.Calm || b.TalkedToday && (how is not Feeling.Worried || !Once(s, v, "worried"))) return null;
        if (how == Feeling.Fond && rng.Next(3) > 0) return null;
        if (how == Feeling.InLove && rng.Next(4) == 0) return null;
        var lines = c.Feels.Where(f => f.How == how).Select(f => f.Line).ToList();
        if (lines.Count == 0) return null;
        return Fill(lines[rng.Next(lines.Count)], v).Replace("{rival}", Rival(s, v)?.Name ?? "somebody");
    }

    static string Fill(string line, Villager v) => line.Replace("{village}", v.Village).Replace("{other}", v.Bond.HurtOver ?? "somebody else");
    public static string[] Fill(IEnumerable<string> lines, string other, Villager v) => lines.Select(l => l.Replace("{village}", v.Village).Replace("{other}", other)).ToArray();

    // ───────────────────────── Together ─────────────────────────

    /// <summary>A hug, or a kiss on the cheek: as often as anybody likes, but the first of the day does something.</summary>
    public static string Hug(GameState s, Villager v, Random rng, bool kiss)
    {
        var lines = kiss ? Of(v)!.Kisses : Of(v)!.Hugs;
        if (Once(s, v, kiss ? "kiss" : "hug")) s.Befriend(v, 1);
        return Fill(lines[rng.Next(lines.Length)], v);
    }

    /// <summary>They've been out for a good while together: it counts once a day.</summary>
    public static void Walked(GameState s, Villager v)
    {
        if (Together(v) && Once(s, v, "walk")) s.Befriend(v, 2);
    }

    /// <summary>What she says on a walk, by where the two of them are; not the same thing twice until all has been said.</summary>
    public static string? Stroll(Villager v, IReadOnlyCollection<string> where, HashSet<string> said, Random rng)
    {
        if (Of(v) is not { } c) return null;
        for (int go = 0; go < 2; go++)
        {
            var fit = c.Strolls.Where(l => (l.Where == "" || where.Contains(l.Where)) && !said.Contains(l.Line)).ToList();
            // (What belongs just here comes before what could be said anywhere.)
            var here = fit.Where(l => l.Where != "").ToList();
            if (here.Count > 0 && rng.Next(4) > 0) fit = here;
            if (fit.Count > 0)
            {
                string line = fit[rng.Next(fit.Count)].Line;
                said.Add(line);
                return Fill(line, v);
            }
            said.Clear();
        }
        return null;
    }

    /// <summary>She's at home and would open the door to the farmer.</summary>
    public static bool Receives(GameState s, Villager v) => Of(v) is { } c && v.Hearts >= HomeFrom && v.Bond.Hurt == 0 && s.Clock.Minutes >= c.AtHome.From && s.Clock.Minutes < c.AtHome.To;

    /// <summary>What she says through the door when she doesn't, or null for anybody who hasn't got one of her own to say it through.</summary>
    public static string? AtTheDoor(GameState s, Villager v)
    {
        if (Of(v) is not { } c) return null;
        if (v.Bond.Hurt > 0) return $"You knock at {v.Name}'s door. \"Go away,\" says somebody inside.";
        string from = GameClock.FormatTime(c.AtHome.From), to = GameClock.FormatTime(c.AtHome.To);
        return v.Hearts < HomeFrom ? $"You knock at {v.Name}'s door. You don't know each other well enough for that yet."
            : $"You knock at {v.Name}'s door. She's at home to friends from {from} to {to}.";
    }

    /// <summary>The next evening to be had with her, or null for today: a new one as long as there are any, and then the one that's longest ago.</summary>
    public static Evening? NextEvening(GameState s, Villager v)
    {
        if (Of(v) is not { } c || v.Bond.Hurt > 0 || DoneToday(s, v, "evening")) return null;
        return c.Evenings.FirstOrDefault(e => !v.Bond.Evenings.Contains(e.Id))
            ?? c.Evenings.OrderBy(e => v.Bond.Evenings.LastIndexOf(e.Id)).First();
    }

    /// <summary>The evening's over: it's late, and the two know each other better.</summary>
    public static void FinishEvening(GameState s, Villager v, Evening e, int reply, List<GameEvent> ev)
    {
        if (!Once(s, v, "evening")) return;
        bool first = !v.Bond.Evenings.Contains(e.Id);
        v.Bond.Evenings.Remove(e.Id);
        v.Bond.Evenings.Add(e.Id);
        int points = reply >= 0 && reply < e.Replies.Length ? e.Replies[reply].Points : 2;
        s.Befriend(v, first ? points : Math.Min(2, points));
        s.GainXp(first ? 20 : 8, 0, 0, ev);
        // A good evening does a body good.
        s.Health = Math.Min(s.MaxHealth, s.Health + s.MaxHealth / 4);
        s.Energy = Math.Min(s.MaxEnergy, s.Energy + s.MaxEnergy * 0.25f);
    }

    // ───────────────────────── Letters ─────────────────────────

    static void Write(Villager v, int which)
    {
        if (Of(v) is not { } c || which >= c.Letters.Length || v.Bond.Letters.Contains(c.Letters[which].Id)) return;
        v.Bond.Post = c.Letters[which].Id;
    }

    public static string? LetterText(Villager v, string id) => Of(v)?.Letters.FirstOrDefault(l => l.Id == id).Text is { } t ? Fill(t, v) : null;

    /// <summary>The letters on the step this morning: whose, and which. (They're the farmer's from then on, to be read again on her page.)</summary>
    public static List<(Villager From, string Id)> Post(GameState s)
    {
        var post = new List<(Villager, string)>();
        foreach (var v in s.Villagers)
            if (v.Bond.Post is { } id && Of(v) != null)
            {
                v.Bond.Post = null;
                if (v.Bond.Letters.Contains(id)) continue;
                v.Bond.Letters.Add(id);
                post.Add((v, id));
            }
        return post;
    }

    // ───────────────────────── Mornings ─────────────────────────

    /// <summary>A night has gone by: it hurts a little less, she may have written, and some mornings she has been over to help. What there is to tell.</summary>
    public static List<string> Morning(GameState s, Random rng, bool here)
    {
        var said = new List<string>();
        foreach (var v in s.Villagers)
        {
            if (Of(v) is not { } c) continue;
            var b = v.Bond;
            if (b.Hurt > 0) Soothe(s, v, ByNight);
            if (b.Since == 0) continue;
            int days = DaysTogether(s, v);
            for (int i = 2; i < c.Letters.Length; i++)
                if (days == LetterDays[Math.Min(i - 2, LetterDays.Length - 1)]) Write(v, i);
            if (days % GameClock.DaysPerSeason == 0 && days > 0) said.Add($"You and {v.Name} have been together for {Seasons(days / GameClock.DaysPerSeason)} today.");
            if (rng.NextDouble() < 0.35 && Helps(s, v, rng, here)) said.Add(Fill(c.Dawn, v));
        }
        return said;
    }

    static readonly int[] LetterDays = { 5, 14, 28 };
    static string Seasons(int n) => n == 1 ? "a season" : n == 4 ? "a year" : n % 4 == 0 ? $"{n / 4} years" : $"{n} seasons";

    /// <summary>She's been up before the farmer: what she's like is what she does. <paramref name="here"/>: it's this game's own farm (and not a friend's, where only what's handed over counts).</summary>
    static bool Helps(GameState s, Villager v, Random rng, bool here)
    {
        switch (v.Folk)
        {
            case "marigold" when here && s.Weather != Weather.Rain:
            {
                int wet = 0;
                var w = s.Outdoors;
                for (int i = 0; i < w.Crops.Length && wet < 40; i++)
                {
                    if (w.Crops[i] == null || w.Watered[i] || !w.Drinks(i)) continue;
                    w.Watered[i] = true;
                    wet++;
                }
                return wet > 0;
            }
            case "vesna" when here && s.Animals.Count > 0:
                foreach (var a in s.Animals) a.PettedToday = true;
                return true;
            default:
                string gift = v.Folk switch
                {
                    "hanne" => new[] { "pancakes", "porridge", "sweet_bun", "bacon_eggs" }[rng.Next(4)], "marigold" => "sunflower",
                    "ilse" => "hot_cocoa", _ => "honey_cake",
                };
                return ItemDb.Exists(gift) && s.Inventory.Add(gift, v.Folk == "hanne" ? 2 : 1) == 0;
        }
    }
}
