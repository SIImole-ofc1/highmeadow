namespace Highmeadow.Core;

/// <summary>What somebody thinks of a present.</summary>
public enum Taste { Hates, Dislikes, Fine, Likes, Loves }

/// <summary>Something to say back in a heart scene: what it does to the friendship, and their answer.</summary>
public sealed record Reply(string Label, int Points, params string[] Answer);

/// <summary>
/// A chapter of a friendship, there to be had once somebody has this many hearts: they ask the farmer along
/// (<see cref="Ask"/>), and the two of them talk in one of the big painted pictures.
/// </summary>
public sealed record HeartScene(string Id, int Hearts, string Title, string When, string Picture, string Ask, string[] Say, Reply[] Replies, string[] End,
    string? Gift = null, int Count = 1)
{
    /// <summary>
    /// The words on the button that says yes to it. "Go along" (with a heart beside it) is only for those the farmer can
    /// fall in love with; a friend's say what it is: a cup on the porch, a morning's fishing, a training.
    /// </summary>
    public string Yes { get; init; } = "Go along";
    /// <summary>It's a lesson, and not an outing.</summary>
    public bool Lesson { get; init; }
}

/// <summary>What a friend does for the farmer from this many hearts on.</summary>
public sealed record Favour(int Hearts, string Text)
{
    public Boost? Boost { get; init; }
    public float Amount { get; init; }
    /// <summary>How much less their own shop charges.</summary>
    public float Cheaper { get; init; }
    /// <summary>How much more they pay.</summary>
    public float Pays { get; init; }
    /// <summary>Something they hand over with the first hello of each day.</summary>
    public string? Daily { get; init; }
}

/// <summary>
/// One of the home village's people as a friend. Every friendship is of its own kind: each has its own names for how
/// close you are, its own way of growing, presents that please or offend, stories, and things a friend does for you.
/// </summary>
public sealed record Nature(string Key, Season Season, int Day)
{
    /// <summary>What you are to them at 0, 2, 4, 6, 8 and 10 hearts.</summary>
    public required string[] Stages { get; init; }
    /// <summary>What wins them over, besides talk and presents.</summary>
    public required string Way { get; init; }
    public required string[] Loves { get; init; }
    public required string[] Likes { get; init; }
    public required string[] Dislikes { get; init; }
    public required string[] Hates { get; init; }
    /// <summary>What they say to a present they hate, dislike, find all right, like and love.</summary>
    public required string[] Thanks { get; init; }
    /// <summary>The same thing as last time.</summary>
    public required string Again { get; init; }
    /// <summary>A present on their birthday, and how they greet you that day.</summary>
    public required string OnBirthday { get; init; }
    public required string Birthday { get; init; }
    /// <summary>They've heard what you did (see <see cref="Way"/>).</summary>
    public required string News { get; init; }
    /// <summary>What they talk about once they know you better.</summary>
    public required (int Hearts, string Line)[] Later { get; init; }
    public required Favour[] Favours { get; init; }
    /// <summary>What you've come to know about them.</summary>
    public required (int Hearts, string Text)[] About { get; init; }
    public required HeartScene[] Scenes { get; init; }
    /// <summary>What they leave on the farm's step some mornings.</summary>
    public required string[] Leaves { get; init; }
    /// <summary>Somebody the farmer can fall in love with. (The others are friends.)</summary>
    public bool Love { get; init; }
}

/// <summary>
/// How things stand between one farmer and one of the valley's people. Playing together, every farmer has their own.
/// </summary>
public sealed class Bond
{
    /// <summary>Friendship points: 10 make a heart, 100 is the most.</summary>
    public int Friendship { get; set; }
    public bool TalkedToday { get; set; }
    /// <summary>They've given the farmer something today.</summary>
    public bool GiftToday { get; set; }
    /// <summary>The farmer has given them something today.</summary>
    public bool GivenToday { get; set; }
    /// <summary>The week the last present was given in, and how many there were in it.</summary>
    public int GiftWeek { get; set; } = -1;
    public int GiftsThisWeek { get; set; }
    public string? LastGift { get; set; }
    /// <summary>The presents tried on them so far: what they think of these is known.</summary>
    public List<string> Known { get; set; } = new();
    /// <summary>The heart scenes played.</summary>
    public List<string> Scenes { get; set; } = new();
    /// <summary>Things done that count with them, on the way to the next point, and points made that way today.</summary>
    public int Deeds { get; set; }
    public int DeedsToday { get; set; }
    /// <summary>They've heard about it and will say so.</summary>
    public bool News { get; set; }
    /// <summary>What they mean to give the farmer, who had no room for it.</summary>
    public List<ItemStack> Holding { get; set; } = new();
    /// <summary>What they've talked about: when it was last, and what the farmer answered (see <see cref="Talks"/>).</summary>
    public Dictionary<string, int> Told { get; set; } = new();
    /// <summary>The day of the last talk, how much was new in it, and what the day's talk has done for the friendship.</summary>
    public int ChatDay { get; set; }
    public int ChatNew { get; set; }
    public int ChatPoints { get; set; }
    /// <summary>What the farmer is doing for them (see <see cref="Quests"/>), what's been done, and what was given up, with the day.</summary>
    public QuestRun? Quest { get; set; }
    public List<string> QuestsDone { get; set; } = new();
    public Dictionary<string, int> QuestsDropped { get; set; } = new();
    /// <summary>The day the last one was handed in, and how many there were on it.</summary>
    public int QuestDay { get; set; }
    public int QuestsToday { get; set; }
    /// <summary>The day it became their turn to ask, and the day their last turn was over, each counted from 1; 0 if it isn't, or never was (see <see cref="Quests.Deal"/>).</summary>
    public int QuestTurn { get; set; }
    public int QuestHad { get; set; }

    // (Only with those the farmer can fall in love with: see Courting.)
    /// <summary>What has been done of the things that matter to her: how often, by step, and which ones they were.</summary>
    public Dictionary<string, int> Court { get; set; } = new();
    public List<string> CourtSeen { get; set; } = new();
    /// <summary>Steps she has yet to say something about.</summary>
    public List<string> CourtNews { get; set; } = new();
    /// <summary>The day the two of them got together, or parted in peace, counted from 1; 0 if they aren't, or never did.</summary>
    public int Since { get; set; }
    public int Parted { get; set; }
    /// <summary>How hurt she is, from 100 down to 0, over whom, and that it's only just been mended.</summary>
    public int Hurt { get; set; }
    public string? HurtOver { get; set; }
    public bool MadeUp { get; set; }
    public int LastSorry { get; set; } = -1;
    /// <summary>The day something was last done with her ("hello", "hug", "sorry"...), counted from 1.</summary>
    public Dictionary<string, int> Days { get; set; } = new();
    /// <summary>The evenings spent with her, the latest last; her letters; and the one that's on its way.</summary>
    public List<string> Evenings { get; set; } = new();
    public List<string> Letters { get; set; } = new();
    public string? Post { get; set; }
    /// <summary>The places the two have been to (see <see cref="Journeys"/>), and the day it was, counted from 1: they stay in the album even if the two part.</summary>
    public Dictionary<string, int> Trips { get; set; } = new();

    /// <summary>Whether there's anything in it worth keeping.</summary>
    public bool Any => Friendship != 0 || TalkedToday || GivenToday || GiftWeek >= 0 || Known.Count > 0 || Scenes.Count > 0 || Holding.Count > 0 || Told.Count > 0
        || Quest != null || QuestsDone.Count > 0 || QuestsDropped.Count > 0
        || Court.Count > 0 || Since > 0 || Parted > 0 || Hurt > 0 || Days.Count > 0 || Letters.Count > 0 || Post != null || Trips.Count > 0;
}

/// <summary>How a present went.</summary>
public sealed record GiftResult(Taste Taste, int Points, bool Birthday, string Line);

/// <summary>Friendships: presents, birthdays, what friends do for each other, and the chapters of each story.</summary>
public static partial class Bonds
{
    public const int GiftsAWeek = 2, WeekDays = 7;
    /// <summary>Points at most in a day from doing what somebody cares about.</summary>
    public const int DeedsADay = 3;

    /// <summary>Whether the farmer can fall in love with them: their friendship is counted in hearts. Everybody else's is counted in clover leaves.</summary>
    public static bool CanLove(Villager v) => Of(v) is { Love: true };
    public static bool CanLove(string folk) => All.Any(n => n.Key == folk && n.Love);

    static readonly string[] CommonStages = { "Stranger", "Familiar face", "Friend", "Good friend", "Close friend", "Best friend" };

    /// <summary>One of the home village's people as a friend, or null for anyone else.</summary>
    public static Nature? Of(Villager v) => v.Folk == null ? null : ByFolk(v.Folk);
    public static Nature? ByFolk(string key)
    {
        foreach (var n in All) if (n.Key == key) return n;
        foreach (var n in Loners) if (n.Key == key) return n;
        return null;
    }

    /// <summary>What the farmer is to them by now.</summary>
    public static string Stage(Villager v) => StageAt(v, v.Hearts);
    public static string StageAt(Villager v, int hearts) => (Of(v)?.Stages ?? CommonStages)[Math.Clamp(hearts / 2, 0, 5)];

    // ───────────────────────── Birthdays ─────────────────────────

    public static (Season Season, int Day) BirthdayOf(Villager v)
    {
        if (Of(v) is { } n) return (n.Season, n.Day);
        var rng = new Random(Seeds.Mix(v.LookSeed, v.Id, 4177));
        return ((Season)rng.Next(4), 1 + rng.Next(GameClock.DaysPerSeason));
    }

    public static bool IsBirthday(Villager v, GameClock c) => !v.Passing && BirthdayOf(v) == (c.Season, c.Day);

    /// <summary>Days until their next birthday: 0 today.</summary>
    public static int DaysToBirthday(Villager v, GameClock c)
    {
        var (season, day) = BirthdayOf(v);
        const int year = 4 * GameClock.DaysPerSeason;
        int now = (int)c.Season * GameClock.DaysPerSeason + c.Day, then = (int)season * GameClock.DaysPerSeason + day;
        return ((then - now) % year + year) % year;
    }

    // ───────────────────────── Tastes ─────────────────────────

    static readonly HashSet<string> Sweets = new()
    {
        "berry_tart", "honey_cake", "strawberry_cake", "pumpkin_pie", "candied_hazelnuts", "snow_cream", "syrup_waffle", "berry_strudel", "sweet_bun",
        "panna_cotta", "blueberry_muffin", "cookies", "toffee", "sugar_candy", "pancakes", "strawberry_jam", "honey", "hot_cocoa",
    };
    static readonly HashSet<string> Flowers = new() { "edelweiss", "sunflower", "enchanted_rose", "potted_plant", "planter" };
    static readonly HashSet<string> Jewels = new()
        { "silver_ring", "gold_ring", "amethyst_pendant", "ruby_amulet", "sapphire_brooch", "emerald_circlet", "diamond_ring" };
    static readonly HashSet<string> Junk = new()
        { "wood", "stone", "fiber", "snowball", "bone", "charred_meat", "spider_eye", "shadow_essence", "pine_cone", "roasting_stick", "silk" };

    /// <summary>Every kind a thing belongs to: "#sweet", "#cooked", "#gem" and so on, the closest first.</summary>
    public static IEnumerable<string> KindsOf(ItemDef d)
    {
        if (Junk.Contains(d.Id)) { yield return "#junk"; yield break; }
        if (Sweets.Contains(d.Id)) yield return "#sweet";
        if (Flowers.Contains(d.Id)) yield return "#flower";
        if (Jewels.Contains(d.Id)) yield return "#jewel";
        if (Array.IndexOf(ItemDb.Gems, d.Id) >= 0 || d.Id is "crystal" or "obsidian") yield return "#gem";
        if (Furnishings.IsPresent(d.Id)) yield return "#present";
        if (d.Id.EndsWith("_ore") || d.Id == "coal") yield return "#ore";
        if (d.Id.EndsWith("_bar")) yield return "#bar";
        if (d.IsPotion) yield return "#potion";
        switch (d.Kind)
        {
            case ItemKind.Food: yield return "#cooked"; break;
            case ItemKind.Crop: yield return "#crop"; break;
            case ItemKind.Fish: yield return "#fish"; break;
            case ItemKind.Meat: yield return "#meat"; break;
            case ItemKind.Forage: yield return "#forage"; break;
            case ItemKind.AnimalProduct: yield return "#animal"; break;
            case ItemKind.Seed: yield return "#seed"; break;
            case ItemKind.Placeable: yield return "#home"; break;
        }
    }

    /// <summary>What anybody thinks of a thing, if they've no opinion of their own.</summary>
    static readonly string[] AllLove = { "#jewel" }, AllLike = { "#sweet", "#flower", "#gem", "#cooked", "#present" }, AllDislike = { "cigarette", "#junk", "#seed" };

    static readonly string[] Favourites =
    {
        "strawberry_cake", "pumpkin_pie", "honey_cake", "cheese", "blueberry_muffin", "hot_cocoa", "pizza", "sunflower", "jade", "topaz", "goulash",
        "mushroom_soup", "fisher_pie", "berry_strudel", "edelweiss", "dumplings", "roast_duck", "candied_hazelnuts",
    };

    /// <summary>The likes and dislikes of somebody who isn't from the home village: by their work, and one thing of their own.</summary>
    static (string[] Loves, string[] Likes, string[] Dislikes) Plain(Villager v)
    {
        string own = Favourites[(int)((uint)Seeds.Mix(v.LookSeed, v.Id, 271) % Favourites.Length)];
        return v.Role switch
        {
            VillagerRole.Baker => (new[] { own, "honey", "strawberry" }, new[] { "#crop", "#animal" }, new[] { "#ore", "#fish" }),
            VillagerRole.Smith => (new[] { own, "gold_bar", "mithril_bar" }, new[] { "#ore", "#bar", "beer" }, new[] { "#flower" }),
            VillagerRole.Florist => (new[] { own, "#flower" }, new[] { "#forage", "honey" }, new[] { "#meat" }),
            VillagerRole.Fisher => (new[] { own, "fish_soup", "fisher_pie" }, new[] { "#fish", "beer" }, new[] { "#flower" }),
            VillagerRole.Trader => (new[] { own, "#gem" }, new[] { "#bar", "#potion", "#home" }, new[] { "#forage" }),
            VillagerRole.Elder => (new[] { own, "hot_cocoa" }, new[] { "#forage" }, new[] { "#potion" }),
            _ => (new[] { own }, new[] { "#animal" }, Array.Empty<string>()),
        };
    }

    /// <summary>What somebody thinks of getting this.</summary>
    public static Taste TasteFor(Villager v, ItemDef def)
    {
        var kinds = KindsOf(def).ToList();
        string[] loves, likes, dislikes, hates = Array.Empty<string>();
        if (Of(v) is { } n) (loves, likes, dislikes, hates) = (n.Loves, n.Likes, n.Dislikes, n.Hates);
        else (loves, likes, dislikes) = Plain(v);
        if (Furnishings.AlwaysWanted(def.Id, v.Folk)) return Taste.Loves;
        // Their opinion of the very thing first, then of its kind, then what everyone thinks.
        foreach (var name in kinds.Prepend(def.Id))
        {
            if (loves.Contains(name)) return Taste.Loves;
            if (likes.Contains(name)) return Taste.Likes;
            if (dislikes.Contains(name)) return Taste.Dislikes;
            if (hates.Contains(name)) return Taste.Hates;
        }
        foreach (var name in kinds.Prepend(def.Id))
        {
            if (AllLove.Contains(name)) return Taste.Loves;
            if (AllLike.Contains(name)) return Taste.Likes;
            if (AllDislike.Contains(name)) return Taste.Dislikes;
        }
        return Taste.Fine;
    }

    public static int PointsFor(Taste t) => t switch { Taste.Loves => 12, Taste.Likes => 7, Taste.Fine => 3, Taste.Dislikes => -3, _ => -6 };

    // ───────────────────────── Giving ─────────────────────────

    /// <summary>Things that make a present: anything but tools, weapons, living animals, clothes and what summons a boss.</summary>
    public static bool CanGive(ItemDef d) => !d.IsTool && !d.Bound && !ItemDb.IsUnique(d.Id) && d.Kind is not (ItemKind.Animal or ItemKind.Clothing) && !Keepsakes.Contains(d.Id);

    /// <summary>What's in the bag that could be given, each thing once.</summary>
    public static List<ItemDef> Givable(Inventory bag) =>
        bag.Slots.Where(st => st != null).Select(st => st!.Def).DistinctBy(d => d.Id).Where(CanGive).ToList();

    static int WeekOf(GameClock c) => c.TotalDays / WeekDays;

    /// <summary>Presents they'd still take this week.</summary>
    public static int GiftsLeft(Villager v, GameClock c) => v.Bond.GiftWeek != WeekOf(c) ? GiftsAWeek : Math.Max(0, GiftsAWeek - v.Bond.GiftsThisWeek);

    /// <summary>Why they won't take a present now, in their words; null if they will.</summary>
    public static string? WhyNot(Villager v, GameClock c)
    {
        if (v.Passing) return "{shy}Oh, I couldn't. I've still the whole road to walk, and my pockets are full.";
        if (v.Bond.GivenToday) return "{laugh}You've given me something today already! Save it for another day.";
        if (GiftsLeft(v, c) == 0 && !IsBirthday(v, c))
        {
            int days = WeekDays - c.TotalDays % WeekDays;
            return $"{{shy}}That was two presents this week. You'll spoil me! {{happy}}Ask me again {(days == 1 ? "tomorrow" : $"in {days} days")}.";
        }
        return null;
    }

    /// <summary>Gives somebody a thing out of the bag. Null if they won't take it now, or there's none.</summary>
    public static GiftResult? Give(GameState s, Villager v, string itemId, List<GameEvent> ev)
    {
        if (!ItemDb.Exists(itemId)) return null;
        var def = ItemDb.Get(itemId);
        if (!CanGive(def) || WhyNot(v, s.Clock) != null || s.Inventory.Count(itemId) == 0) return null;
        s.Inventory.Remove(itemId, 1);
        var b = v.Bond;
        var taste = TasteFor(v, def);
        bool again = b.LastGift == itemId && taste >= Taste.Fine, birthday = IsBirthday(v, s.Clock);
        int points = PointsFor(taste);
        // The same thing twice running pleases less.
        if (again) points = Math.Max(1, points / 2);
        if (birthday && points > 0) points *= 3;
        if (points > 0) points += (int)s.Bonus(Boost.Friendship);
        // (Ilse isn't used to being given things. One a week is lovely.)
        bool heaped = v.Folk == "ilse" && !birthday && b.GiftWeek == WeekOf(s.Clock) && b.GiftsThisWeek > 0 && b.Hurt == 0;
        if (heaped) points = Math.Min(points, -2);
        int week = WeekOf(s.Clock);
        if (b.GiftWeek != week) (b.GiftWeek, b.GiftsThisWeek) = (week, 0);
        b.GiftsThisWeek++;
        b.GivenToday = true;
        b.LastGift = itemId;
        if (!b.Known.Contains(itemId)) b.Known.Add(itemId);
        s.Befriend(v, points);
        s.Bump(Achievements.Given, 1, v.BondKey);
        bool hurt = b.Hurt > 0;
        if (hurt && taste >= Taste.Likes) Courting.Soothe(s, v, taste == Taste.Loves ? Courting.ByLovedGift : Courting.ByGift);
        else if (!hurt) Courting.Given(s, v, def);
        if (taste == Taste.Loves) s.Bump(Achievements.LovedGifts);
        s.GainXp(taste >= Taste.Likes ? 6 : 3, 0, 0, ev);
        var n = Of(v);
        string line = hurt && Courting.Of(v) is { } c ? taste >= Taste.Likes ? c.Peace : c.NoPeace
            : heaped ? "{shy}That's two this week. {thinking}I've only got the one shelf. {calm}...I like it better when you just come by."
            : birthday && points > 0 ? n?.OnBirthday ?? "{surprised}For my birthday? {happy}You remembered! Oh, you've made my whole day."
            : again ? n?.Again ?? "{wink}Another {item}? {happy}You do know what you like. Thank you."
            : (n?.Thanks ?? CommonThanks)[(int)taste];
        return new GiftResult(taste, points, birthday, Named(line, def));
    }

    static readonly string[] CommonThanks =
    {
        "{cross}Is this a joke? I'll put it... somewhere. Outside.",
        "{thinking}Oh. {Item}. That's... thank you, I'm sure it's useful to somebody.",
        "{happy}For me? That's kind of you. {Item} always comes in handy.",
        "{happy}{Item}! Oh, I like that. Thank you, truly.",
        "{surprised}{Item}? {happy}How did you know? It's my favourite thing in the world!",
    };

    /// <summary>Puts the name of a thing into a line: {item}, or {Item} at the start of a sentence.</summary>
    static string Named(string line, ItemDef def)
    {
        string name = def.Name.ToLowerInvariant();
        return line.Replace("{item}", name).Replace("{Item}", char.ToUpperInvariant(name[0]) + name[1..]);
    }

    // ───────────────────────── What they care about ─────────────────────────

    /// <summary>Things counted that somebody of the home village cares about: whose heart it warms, and how many of them make a point.</summary>
    static readonly Dictionary<string, (string Who, int Each)> Ways = new()
    {
        [Achievements.Harvested] = ("marigold", 8),
        [Achievements.Cooked] = ("hanne", 1),
        [Achievements.Hunted] = ("brannock", 1),
        [Achievements.Ore] = ("dorran", 5),
        [Achievements.CastleChests] = ("aldous", 1),
        [Achievements.CryptChests] = ("aldous", 1),
        [Achievements.Monsters] = ("ysolde", 4),
        [Achievements.Planted] = ("bruno", 8),
        [Achievements.Spells] = ("witch", 6),
        [Achievements.Lights] = ("ilse", 1),
        [Achievements.Tunes] = ("vesna", 1),
    };

    /// <summary>The farmer did something worth counting: somebody may think the better of them for it.</summary>
    internal static void Deed(GameState s, string key, int by)
    {
        if (by <= 0 || !Ways.TryGetValue(key, out var way)) return;
        var v = s.Somebody(way.Who);
        if (v == null || v.Friendship == 0 || v.Bond.Hurt > 0) return;
        var b = v.Bond;
        b.Deeds += by;
        while (b.Deeds >= way.Each)
        {
            b.Deeds -= way.Each;
            if (b.DeedsToday >= DeedsADay) continue;
            b.DeedsToday++;
            b.News = true;
            s.Befriend(v, 1);
        }
    }

    /// <summary>A boss is down: Ysolde hears about it before anybody else does.</summary>
    internal static void BossDown(GameState s)
    {
        if (s.Villagers.FirstOrDefault(x => x.Folk == "ysolde") is not { Friendship: > 0 } v) return;
        v.Bond.News = true;
        s.Befriend(v, 6);
    }

    /// <summary>Points for the day's first chat: Tobiah counts visits, Brannock doesn't think much of talk.</summary>
    public static int ForTalking(Villager v) => v.Bond.Hurt > 0 ? 0 : v.Folk switch { "tobiah" => 5, "brannock" => 2, _ => 3 };

    // ───────────────────────── What friends do for you ─────────────────────────

    static readonly Favour[] ShopFavours =
    {
        new(5, "Charges you 5% less, and pays you 5% more.") { Cheaper = 0.05f, Pays = 0.05f },
        new(10, "Charges you 10% less, and pays you 10% more.") { Cheaper = 0.1f, Pays = 0.1f },
    };
    static readonly Favour[] NoShopFavours = { new(2, "Gives you a little something now and then.") };

    public static IReadOnlyList<Favour> FavoursOf(Villager v) => Of(v)?.Favours ?? (v.KeepsShop ? ShopFavours : NoShopFavours);

    /// <summary>How much less their shop charges this farmer, and how much more they pay.</summary>
    /// <remarks>(And whoever the farmer has hurt charges more, and pays less.)</remarks>
    /// <param name="cross">With what's added while she's hurt; without, it's what she'd take if all were well.</param>
    public static float Cheaper(Villager v, bool cross = true) => cross && v.Bond.Hurt > 0 ? -Courting.Dearer(v) : FavoursOf(v).Where(f => v.Hearts >= f.Hearts).Select(f => f.Cheaper).DefaultIfEmpty(0).Max();
    public static float Pays(Villager v, bool cross = true) => cross && v.Bond.Hurt > 0 ? -Courting.PaysLess(v) : FavoursOf(v).Where(f => v.Hearts >= f.Hearts).Select(f => f.Pays).DefaultIfEmpty(0).Max();

    /// <summary>Everything the home village's friends add to what the farmer can do.</summary>
    internal static Dictionary<Boost, float> Gains(GameState s)
    {
        var sum = new Dictionary<Boost, float>();
        foreach (var v in s.Everybody)
            if (Of(v) is { } n && v.Bond.Hurt == 0)
                foreach (var f in n.Favours)
                    if (f.Boost is { } b && v.Hearts >= f.Hearts) sum[b] = sum.GetValueOrDefault(b) + f.Amount;
        // The further Ysolde has come as a teacher, the harder the farmer hits.
        if (s.Villagers.FirstOrDefault(v => v.Folk == "ysolde") is { } y && ShopGrowth.Rank(y) > 1)
            sum[Boost.MeleeDamage] = sum.GetValueOrDefault(Boost.MeleeDamage) + ShopGrowth.SwordARank * (ShopGrowth.Rank(y) - 1);
        return sum;
    }

    /// <summary>What Aldous's friendship takes off the price of land.</summary>
    public static float LandCheaper(GameState s) => s.Villagers.FirstOrDefault(v => v.Folk == "aldous") is { } a ? Cheaper(a) : 0;

    // ───────────────────────── The chapters ─────────────────────────

    /// <summary>The next chapter there is to have with somebody, or null.</summary>
    public static HeartScene? Due(Villager v) => v.Bond.Hurt > 0 ? null : Of(v)?.Scenes.FirstOrDefault(c => v.Hearts >= c.Hearts && !v.Bond.Scenes.Contains(c.Id));

    /// <summary>
    /// The end of a chapter: it's remembered, the reply counts, and what they give goes into the bag (or they hold on
    /// to it until there's room). True if it went into the bag.
    /// </summary>
    public static bool Finish(GameState s, Villager v, HeartScene c, int reply, List<GameEvent> ev)
    {
        if (v.Bond.Scenes.Contains(c.Id)) return false;
        v.Bond.Scenes.Add(c.Id);
        s.Bump(Achievements.HeartScenes);
        if (reply >= 0 && reply < c.Replies.Length) s.Befriend(v, c.Replies[reply].Points);
        s.GainXp(20 + c.Hearts * 5, 0, 0, ev);
        return c.Gift is { } gift && Hand(s, v, gift, c.Count, ev);
    }

    /// <summary>They give the farmer something, or keep it safe until there's room in the bag.</summary>
    internal static bool Hand(GameState s, Villager v, string id, int count, List<GameEvent> ev)
    {
        if (!ItemDb.Exists(id)) return false;
        if (!s.Inventory.CanAdd(id, count))
        {
            v.Bond.Holding.Add(new ItemStack(id, count));
            return false;
        }
        s.Inventory.Add(id, count);
        ev.Add(new(Fx.Pickup, 0, 0, $"+{count} {ItemDb.Get(id).Name}", id, count));
        return true;
    }

    /// <summary>Hands over what somebody was keeping for the farmer, if there's room now. Their words, or null.</summary>
    internal static string? HandOver(GameState s, Villager v, List<GameEvent> ev)
    {
        if (v.Bond.Holding.FirstOrDefault(h => s.Inventory.CanAdd(h.Id, h.Count)) is not { } kept) return null;
        v.Bond.Holding.Remove(kept);
        Hand(s, v, kept.Id, kept.Count, ev);
        return $"{{happy}}There you are! I've been keeping this for you: {(kept.Count > 1 ? kept.Count + " " : "")}{ItemDb.Get(kept.Id).Name.ToLowerInvariant()}. You had no room for it.";
    }

    // ───────────────────────── Mornings ─────────────────────────

    /// <summary>
    /// A new day: everybody has time for the farmer again. Good friends sometimes leave something on the step in the
    /// night. Gives what there is to say about it in the morning: that, and whose birthday it is.
    /// </summary>
    internal static List<string> Morning(GameState s, Random rng)
    {
        var said = new List<string>();
        bool left = false;
        foreach (var v in s.Everybody)
        {
            var b = v.Bond;
            b.TalkedToday = b.GiftToday = b.GivenToday = false;
            b.DeedsToday = 0;
            if (Of(v) is not { } n) continue;
            if (IsBirthday(v, s.Clock)) said.Insert(0, $"It's {v.Name}'s birthday today.");
            else if (v.Friendship > 0 && DaysToBirthday(v, s.Clock) == 1) said.Add($"{v.Name}'s birthday is tomorrow.");
            if (left || v.Hearts < 5 || b.Hurt > 0 || rng.NextDouble() >= 0.05) continue;
            string gift = n.Leaves[rng.Next(n.Leaves.Length)];
            if (!ItemDb.Exists(gift) || s.Inventory.Add(gift, 1) != 0) continue;
            left = true;
            said.Add($"{v.Name} left {Article(ItemDb.Get(gift).Name.ToLowerInvariant())} on your step.");
        }
        return said;
    }

    static string Article(string name) =>
        name.EndsWith('s') || name is "bread" or "beer" or "honey" or "jerky" or "cheese" or "hot cocoa" or "strawberry jam" ? "some " + name
        : ("aeiou".Contains(name[0]) ? "an " : "a ") + name;
}
