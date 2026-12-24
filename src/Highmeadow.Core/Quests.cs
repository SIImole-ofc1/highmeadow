namespace Highmeadow.Core;

/// <summary>What a quest asks for: something brought, something done, somebody asked, something to have or be, or something hidden to find.</summary>
public enum GoalKind { Bring, Do, See, Have, Find }

/// <summary>When something done counts.</summary>
[Flags]
public enum During { Always = 0, Night = 1, Morning = 2, Rain = 4, Snow = 8, Dark = 16 }

/// <summary>
/// One thing a quest asks for. What it counts goes by its <see cref="Key"/>: an item or a kind of item to bring
/// ("wood", "#fish", "gold"), a deed (the counters, and the signals of <see cref="GameState.Signal"/>), a person to
/// see, something the farmer has or is ("level", "hearts:hanne"), or the kind of land something is hidden in ("Marsh", "castle").
/// </summary>
public sealed record Goal(GoalKind Kind, string Key, int Count, string? Words = null)
{
    public During When { get; init; }
    /// <summary>A blow puts it back to nothing.</summary>
    public bool Unhurt { get; init; }
    /// <summary>All of it in one day: the morning puts it back to nothing.</summary>
    public bool OneDay { get; init; }
    /// <summary>Each has to be a different one: kinds of fish, villages, dishes.</summary>
    public bool Different { get; init; }
    /// <summary>For somebody to see: what the farmer says to them, what they answer, and the parcel it's about (an item for its picture).</summary>
    public string Say { get; init; } = "";
    public string[] Answer { get; init; } = Array.Empty<string>();
    public string? Parcel { get; init; }
    /// <summary>For something hidden: what marks the place, and what's there.</summary>
    public Hunt? Hunt { get; init; }
    /// <summary>It only comes when everything above it is done: the next step of a trail.</summary>
    public bool After { get; init; }

    public Goal At(During when) => this with { When = when };
    public Goal Then() => this with { After = true };
    /// <summary>Something's lying in wait there.</summary>
    public Goal Guarded(MonsterKind by, int count, string wakes) => this with { Hunt = Hunt! with { Guards = (by, count), Wakes = wakes } };
    /// <summary>What's found goes into the farmer's bag.</summary>
    public Goal Keeps(string item, int count = 1) => this with { Hunt = Hunt! with { Keep = (item, count), Thing = Hunt.Thing ?? item } };

    /// <summary>What it says on the list, without the numbers.</summary>
    public string Text => Words ?? Quests.WordsFor(this);
}

/// <summary>
/// Something one of the valley's people asks of the farmer. They have fifty each, told in their own words, and each a
/// little harder than the last: from ten pieces of wood to a trail across half the valley with something asleep at its end.
/// </summary>
/// <param name="Ask">How they ask it, a box at a time ('|' between two).</param>
/// <param name="Hint">What they say to "Where would I find that?".</param>
/// <param name="Thanks">What they say when it's done.</param>
public sealed record Quest(string Id, string Title, string Ask, string Hint, string Thanks, params Goal[] Goals)
{
    /// <summary>Whose it is, and which of their fifty (1 to 50). Set when the lists are put together.</summary>
    public string Folk { get; init; } = "";
    public int Number { get; init; }
    /// <summary>How hard it is, 0 to 4: each is ten quests long.</summary>
    public int Tier => Math.Clamp((Number - 1) / 10, 0, 4);
    /// <summary>Every tenth is a big one, with something special for it.</summary>
    public bool Big => Number % 10 == 0;
    /// <summary>One of the great ones has to be beaten for it.</summary>
    public bool Fights => Goals.Any(g => g.Hunt?.Boss != null || g.Key is "boss" or "vault" or "summoned" or Achievements.Kings || g.Key.StartsWith("beast:") && Bestiary.All.Any(b => b.Boss && b.Counter == g.Key));

    /// <summary>The only seasons it's asked in (none: any).</summary>
    public Season[] In { get; init; } = Array.Empty<Season>();
    /// <summary>Something useful that comes with the gold.</summary>
    public (string Item, int Count)? Gift { get; init; }
    /// <summary>What they put into the farmer's hands to do it with.</summary>
    public (string Item, int Count)? Hands { get; init; }
    /// <summary>What the farmer says to it, instead of "I'll do it!".</summary>
    public string Yes { get; init; } = "I'll do it!";

    public Quest Gives(string item, int count = 1) => this with { Gift = (item, count) };
    public Quest With(string item, int count = 1) => this with { Hands = (item, count) };
    public Quest InSeason(params Season[] seasons) => this with { In = seasons };
    public Quest Say(string yes) => this with { Yes = yes };

    public bool Fits(Season s) => In.Length == 0 || In.Contains(s);
}

/// <summary>A quest being done: how far each of its goals has come.</summary>
public sealed class QuestRun
{
    public string Id { get; set; } = "";
    /// <summary>What's been done of each goal. (What's to be brought is counted in the bag.)</summary>
    public int[] Have { get; set; } = Array.Empty<int>();
    /// <summary>Which ones have counted already, where they have to be different ("0:carp").</summary>
    public List<string> Seen { get; set; } = new();
    /// <summary>The day it was taken on.</summary>
    public int Day { get; set; }
    /// <summary>It's on the list at the side of the screen.</summary>
    public bool Followed { get; set; } = true;
    /// <summary>The farmer has been told that it's done and only wants handing in.</summary>
    public bool Rung { get; set; }
    /// <summary>Where what's hidden for it lies.</summary>
    public List<QuestSpot> Spots { get; set; } = new();
    /// <summary>How wide the valley was when there was no place in it for what's next.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int Tried { get; set; }
}

/// <summary>What a quest pays.</summary>
public sealed record QuestPay(int Gold, int Xp, int Friendship)
{
    public (string Item, int Count)? Gift { get; init; }
    /// <summary>A skill point, a whole level.</summary>
    public bool Point { get; init; }
    public bool Level { get; init; }
    /// <summary>Something there's only one of: a piece of clothing, or a thing.</summary>
    public string? Treasure { get; init; }
    /// <summary>What they'll call the farmer from now on.</summary>
    public string? Title { get; init; }
}

/// <summary>
/// The quests of the farmer's village: who asks for what, how it's counted, and what it pays. Every farmer has their
/// own (they're kept with their friendships, see <see cref="Bond"/>).
/// </summary>
public static partial class Quests
{
    /// <summary>How many each of them has.</summary>
    public const int Each = 50;
    /// <summary>How many of somebody's quests can be handed in on one day.</summary>
    public const int ADay = 2;
    /// <summary>How many are on the list at the side of the screen at most.</summary>
    public const int FollowedAtOnce = 3;
    /// <summary>How many of somebody's there are to choose from at a time: one that can't be done just now doesn't hold up the others for good.</summary>
    const int Ahead = 3;
    /// <summary>How many days they wait before they ask again for something that was given up.</summary>
    const int AskAgain = 4;

    /// <summary>The eleven who ask, in the order of the Quests page.</summary>
    public static readonly string[] Folk = { "tobiah", "marigold", "hanne", "brannock", "dorran", "aldous", "ysolde", "bruno", "witch", "ilse", "vesna" };

    static readonly Dictionary<string, Quest[]> Lists = new Dictionary<string, Quest[]>
    {
        ["tobiah"] = Tobiah(), ["marigold"] = Marigold(), ["hanne"] = Hanne(), ["brannock"] = Brannock(), ["dorran"] = Dorran(),
        ["aldous"] = Aldous(), ["ysolde"] = Ysolde(), ["bruno"] = Bruno(), ["witch"] = BabaYaga(),
        ["ilse"] = Ilse(), ["vesna"] = Vesna(),
    }.ToDictionary(p => p.Key, p => Weave(p.Value, More(p.Key)).Select((q, i) => q with { Folk = p.Key, Number = i + 1, Id = p.Key + "." + q.Id }).ToArray());

    /// <summary>The twenty that came later, by whose they are: most of them lead out into the valley.</summary>
    static Quest[] More(string folk) => folk switch
    {
        "tobiah" => MoreTobiah(), "marigold" => MoreMarigold(), "hanne" => MoreHanne(), "brannock" => MoreBrannock(), "dorran" => MoreDorran(),
        "aldous" => MoreAldous(), "ysolde" => MoreYsolde(), "bruno" => MoreBruno(), "ilse" => MoreIlse(), "vesna" => MoreVesna(), _ => MoreBabaYaga(),
    };

    /// <summary>
    /// The thirty of old and the twenty new ones, turn about: five times five of the one and four of the other, and at
    /// the end of each ten the big one that used to be every sixth.
    /// </summary>
    static IEnumerable<Quest> Weave(Quest[] old, Quest[] more)
    {
        for (int g = 0; g < 5; g++)
        {
            for (int i = 0; i < 5; i++)
            {
                yield return old[g * 6 + i];
                if (i < 4) yield return more[g * 4 + i];
            }
            yield return old[g * 6 + 5];
        }
    }

    static readonly Dictionary<string, Quest> ById = Lists.Values.SelectMany(l => l).ToDictionary(q => q.Id);

    /// <summary>Somebody's quests, in their order.</summary>
    public static IReadOnlyList<Quest> Of(string? folk) => folk != null && Lists.TryGetValue(folk, out var l) ? l : Array.Empty<Quest>();
    public static IEnumerable<Quest> All => Folk.SelectMany(f => Lists[f]);
    public static Quest? Get(string? id) => id != null && ById.TryGetValue(id, out var q) ? q : null;

    // ───────────────────────── What they pay ─────────────────────────

    static readonly int[] GoldFrom = { 60, 160, 380, 800, 1700 }, GoldStep = { 8, 20, 38, 80, 150 };
    static readonly int[] XpFrom = { 15, 35, 70, 130, 220 }, Points = { 2, 3, 3, 4, 4 };

    /// <summary>What a quest pays. Every tenth is a big one: a skill point, something to wear, a whole level, and at last what nobody else has.</summary>
    public static QuestPay PayFor(Quest q)
    {
        int t = q.Tier, place = (q.Number - 1) % 10;
        string? treasure = q.Number switch { 20 => Treasures[q.Folk].Wear, 40 => Treasures[q.Folk].Thing, 50 => Treasures[q.Folk].Legend, _ => null };
        return new QuestPay(GoldFrom[t] + place * GoldStep[t], XpFrom[t] + place * XpFrom[t] / 16, Points[t])
        {
            Gift = q.Gift,
            Point = q.Number == 10,
            Level = q.Number == 30,
            Treasure = treasure,
            Title = q.Number == Each ? Treasures[q.Folk].Title : null,
        };
    }

    /// <summary>What each of them has that nobody else does: something to wear, something to use, something to tell of, and a name for whoever earned it.</summary>
    public static readonly IReadOnlyDictionary<string, (string Wear, string Thing, string Legend, string Title)> Treasures =
        new Dictionary<string, (string, string, string, string)>
        {
            ["tobiah"] = ("lucky_hat", "tobiahs_crate", "golden_turnip_seeds", "Prize Grower"),
            ["marigold"] = ("flower_crown", "marigolds_gloves", "everbloom", "Green Thumb"),
            ["hanne"] = ("bakers_apron", "little_oven", "endless_loaf", "Heart of the Hearth"),
            ["brannock"] = ("badger_boots", "grandfathers_bow", "badger_whistle", "Friend of the Forest"),
            ["dorran"] = ("smiths_gloves", "masterhammer", "star_armour", "Master of the Forge"),
            ["aldous"] = ("reading_glasses", "travelling_stone", "highmeadow_crown", "Keeper of the Valley"),
            ["ysolde"] = ("captains_cape", "wyns_shield", "dawnbreaker", "Shield of Highmeadow"),
            ["bruno"] = ("finch_hat", "seed_satchel", "last_bean", "Sower of Highmeadow"),
            ["witch"] = ("moth_shawl", "little_moon", "flying_broom", "Friend of the Night"),
            ["ilse"] = ("stargazer_hat", "small_lighthouse", "night_cloak", "Keeper of the Light"),
            ["vesna"] = ("dancing_boots", "eleven_bells", "second_fiddle", "Life of the Party"),
        };

    /// <summary>Only had for a quest: it can't be sold, given away or lost.</summary>
    public static readonly IReadOnlySet<string> Unique = Treasures.Values.SelectMany(t => new[] { t.Wear, t.Thing, t.Legend }).ToHashSet();

    /// <summary>Whose treasure something is.</summary>
    public static string? From(string item) => Treasures.FirstOrDefault(t => t.Value.Wear == item || t.Value.Thing == item || t.Value.Legend == item).Key;

    // ───────────────────────── How things stand ─────────────────────────

    /// <summary>The quest they've given the farmer, if there's one running.</summary>
    public static Quest? Running(Villager v) => v.Bond.Quest is { } run ? Get(run.Id) : null;

    public static bool IsDone(Villager v, Quest q) => v.Bond.QuestsDone.Contains(q.Id);
    public static int Done(Villager v) => v.Bond.QuestsDone.Count;
    /// <summary>Quests done for everybody.</summary>
    public static int DoneInAll(GameState s) => Givers(s).Sum(Done);

    /// <summary>Those who ask, as they live in this valley, in the order of the Quests page.</summary>
    public static IEnumerable<Villager> Givers(GameState s)
    {
        foreach (var folk in Folk)
            if (s.Somebody(folk) is { } v) yield return v;
    }

    /// <summary>They've had as much done for them as they'd ask in a day.</summary>
    static bool EnoughToday(GameState s, Villager v) => v.Bond.QuestDay == s.Clock.TotalDays && v.Bond.QuestsToday >= ADay;

    /// <summary>What they'd ask for if it were their turn (see <see cref="Offer"/>): the first of theirs that isn't done and fits the season. Null while one is running, or when that's enough for one day.</summary>
    public static Quest? Wants(GameState s, Villager v) => v.Passing || v.Bond.Quest != null || EnoughToday(s, v) ? null : Next(s, v);

    /// <summary>What they'd ask for next, whether or not one is running or it's enough for today.</summary>
    public static Quest? Next(GameState s, Villager v)
    {
        // (The last of the fifty is the last: at most a couple can be left out on the way to it.)
        var ahead = Of(v.Folk).Where(q => !IsDone(v, q) && q.Fits(s.Clock.Season) && (q.Number < Each || Done(v) > Each - Ahead)).Take(Ahead).ToList();
        int GivenUp(Quest q) => v.Bond.QuestsDropped.GetValueOrDefault(q.Id, int.MinValue / 2);
        return ahead.FirstOrDefault(q => s.Clock.TotalDays - GivenUp(q) >= AskAgain) ?? ahead.MinBy(GivenUp);
    }

    /// <summary>Everything the farmer has taken on, the followed ones first.</summary>
    public static List<(Villager Who, Quest What, QuestRun Run)> Active(GameState s) => Givers(s)
        .Where(v => Running(v) != null).Select(v => (v, Running(v)!, v.Bond.Quest!)).OrderBy(x => x.Item3.Followed ? 0 : 1).ThenBy(x => x.Item3.Day).ToList();

    /// <summary>Somebody has asked for this ("hunted:boar"), and it isn't all done yet. (There's more of it to be found then.)</summary>
    public static bool Wanted(GameState s, string key) => Active(s).Any(a => Enumerable.Range(0, a.What.Goals.Length).Any(i => a.What.Goals[i].Key == key && !Met(s, a.Run, a.What, i)));

    /// <summary>How much of a goal is there: what's in the bag, what's been done, or how things are.</summary>
    public static int Have(GameState s, QuestRun run, Quest q, int i)
    {
        var g = q.Goals[i];
        int have = g.Kind switch
        {
            GoalKind.Bring => InBag(s, g.Key),
            GoalKind.Have => State(s, g.Key),
            _ => i < run.Have.Length ? run.Have[i] : 0,
        };
        return Math.Clamp(have, 0, g.Count);
    }

    public static bool Met(GameState s, QuestRun run, Quest q, int i) => Have(s, run, q, i) >= q.Goals[i].Count;

    /// <summary>Everything's there, and only wants bringing.</summary>
    public static bool Ready(GameState s, Villager v)
    {
        if (v.Bond.Quest is not { } run || Get(run.Id) is not { } q) return false;
        for (int i = 0; i < q.Goals.Length; i++) if (!Met(s, run, q, i)) return false;
        return true;
    }

    /// <summary>What to bring, counted in the bag: an item, a kind of item, or gold.</summary>
    public static int InBag(GameState s, string key)
    {
        int n = key == "gold" ? s.Gold : s.Inventory.Count(new Need(key, 1));
        return s.IsCreative && n > 0 ? int.MaxValue : n; // (a creative bag never runs out)
    }

    /// <summary>How things are with the farmer: their level, their friends, what stands on the farm.</summary>
    public static int State(GameState s, string key)
    {
        int colon = key.IndexOf(':');
        string what = colon < 0 ? key : key[..colon], of = colon < 0 ? "" : key[(colon + 1)..];
        return what switch
        {
            "level" => s.Level,
            "learned" => s.Perks.Count,
            "hearts" => s.Somebody(of)?.Hearts ?? 0,
            "friends" => Givers(s).Count(v => v.Hearts >= int.Parse(of)),
            "animals" => of.Length == 0 ? s.Animals.Count : s.Animals.Count(a => a.Kind.ToString().Equals(of, StringComparison.OrdinalIgnoreCase)),
            "waystones" => s.Waystones.Count,
            "clothes" => s.OwnedClothes.Count,
            "achieved" => s.Achieved.Count,
            "growing" => s.Outdoors.Crops.Count(c => c is { Dead: false } && (of.Length == 0 || c.CropId == of)),
            // (On the farm or in one of its rooms.)
            "stands" => s.Interiors.Values.Prepend(s.Outdoors).Sum(w => w.Objects.Count(o => o.Type == ObjType.Placed && o.Item == of)),
            // (One this good or better in the bag: "tool:Pickaxe:3", "weapon:1".)
            "tool" => of.Split(':') is [var kind, var tier] && Enum.TryParse<ToolType>(kind, out var tool)
                && s.Inventory.Slots.Any(x => x?.Def.Tool == tool && x.Def.Tier >= int.Parse(tier)) ? 1 : 0,
            "weapon" => s.Inventory.Slots.Any(x => x is { Def: { Kind: ItemKind.Weapon, Damage: > 0 } d } && d.Tier >= int.Parse(of)) ? 1 : 0,
            "beasts" => Bestiary.All.Count(b => s.Counter(b.Counter) > 0),
            "quests" => DoneInAll(s),
            _ => s.Counter(key),
        };
    }

    // ───────────────────────── Taking one on, and handing it in ─────────────────────────

    /// <summary>The farmer takes it on. What they need for it is put into their hands.</summary>
    public static void Accept(GameState s, Villager v, Quest q, List<GameEvent> ev)
    {
        v.Bond.Quest = new QuestRun
        {
            Id = q.Id, Have = new int[q.Goals.Length], Day = s.Clock.TotalDays,
            Followed = Active(s).Count(a => a.Run.Followed) < FollowedAtOnce,
        };
        v.Bond.QuestTurn = 0;
        if (q.Hands is { } h) Bonds.Hand(s, v, h.Item, h.Count, ev);
        PlaceHunts(s, q, v.Bond.Quest);
    }

    /// <summary>The farmer gives it up. They'll ask again some time, and for something else until then.</summary>
    public static void Drop(GameState s, Villager v)
    {
        if (v.Bond.Quest is not { } run) return;
        v.Bond.QuestsDropped[run.Id] = s.Clock.TotalDays;
        v.Bond.Quest = null;
        EndTurn(s, v);
    }

    /// <summary>
    /// It's done: what was to be brought is handed over, and they pay. Null if there's something missing after all.
    /// </summary>
    public static QuestPay? HandIn(GameState s, Villager v, List<GameEvent> ev)
    {
        if (!Ready(s, v) || Running(v) is not { } q) return null;
        foreach (var g in q.Goals)
        {
            if (g.Kind != GoalKind.Bring) continue;
            if (g.Key != "gold") s.Inventory.RemoveCheapest(new Need(g.Key, g.Count));
            else if (!s.IsCreative) s.Gold -= g.Count;
        }
        var b = v.Bond;
        b.Quest = null;
        b.QuestsDone.Add(q.Id);
        b.QuestsDropped.Remove(q.Id);
        if (b.QuestDay != s.Clock.TotalDays) (b.QuestDay, b.QuestsToday) = (s.Clock.TotalDays, 0);
        b.QuestsToday++;
        EndTurn(s, v);

        var pay = PayFor(q);
        // (Bruno's "some seeds": whatever's still worth sowing this season.)
        if (pay.Gift is ("#seeds", var some)) pay = pay with { Gift = (Bonds.SeedsToday(s), some) };
        s.Gold += pay.Gold;
        s.TotalEarned += pay.Gold;
        if (pay.Gift is { } gift) Pays(s, v, gift.Item, gift.Count, ev);
        if (pay.Point) s.SkillPoints++;
        if (pay.Treasure is { } t) Pays(s, v, t, 1, ev);
        s.Befriend(v, pay.Friendship);
        Courting.Soothe(s, v, Courting.ByQuest);
        s.Bump(Achievements.QuestsDone);
        s.GainXp(pay.Xp, 0, 0, ev);
        if (pay.Level) s.GainXp(Skills.XpToNext(s.Level), 0, 0, ev);
        return pay;
    }

    /// <summary>Clothes go to the wardrobe, everything else into the bag (or they keep it until there's room).</summary>
    static void Pays(GameState s, Villager v, string item, int count, List<GameEvent> ev)
    {
        if (ClothingDb.Get(item) != null) s.OwnedClothes.Add(item);
        else Bonds.Hand(s, v, item, count, ev);
    }

    // ───────────────────────── People to see ─────────────────────────

    /// <summary>What there is to take to somebody, or to ask them, for somebody else's quest.</summary>
    public static List<(Villager For, Quest What, int Goal)> Errands(GameState s, Villager to)
    {
        var all = new List<(Villager, Quest, int)>();
        if (to.Folk == null) return all;
        foreach (var (who, q, run) in Active(s))
            for (int i = 0; i < q.Goals.Length; i++)
                if (q.Goals[i] is { Kind: GoalKind.See } g && g.Key == to.Folk && !Met(s, run, q, i) && Open(s, run, q, i)) all.Add((who, q, i));
        return all;
    }

    /// <summary>The parcel's delivered, or the question asked. Gives what they say to it.</summary>
    public static string[] Deliver(GameState s, Villager asker, int goal)
    {
        if (asker.Bond.Quest is not { } run || Get(run.Id) is not { } q || goal >= run.Have.Length) return Array.Empty<string>();
        run.Have[goal] = q.Goals[goal].Count;
        s.QuestSteps.Enqueue((asker, q, goal));
        return q.Goals[goal].Answer;
    }

    // ───────────────────────── Counting ─────────────────────────

    static bool Now(GameState s, During when) =>
        (!when.HasFlag(During.Night) || s.Clock.IsNight)
        && (!when.HasFlag(During.Dark) || s.Clock.Minutes >= 22 * 60)
        && (!when.HasFlag(During.Morning) || s.Clock.Minutes < 10 * 60)
        && (!when.HasFlag(During.Rain) || s.Weather == Weather.Rain)
        && (!when.HasFlag(During.Snow) || s.Weather == Weather.Snow);

    /// <summary>
    /// The farmer did something: it counts for every quest that asks for it. <paramref name="what"/> says which one it
    /// was, for goals that want different ones.
    /// </summary>
    internal static void Note(GameState s, string key, int by, string? what = null)
    {
        if (by <= 0) return;
        foreach (var v in Givers(s))
        {
            if (v.Bond.Quest is not { } run || Get(run.Id) is not { } q) continue;
            for (int i = 0; i < q.Goals.Length && i < run.Have.Length; i++)
            {
                var g = q.Goals[i];
                if (g.Kind != GoalKind.Do || g.Key != key || run.Have[i] >= g.Count || !Now(s, g.When) || !Open(s, run, q, i)) continue;
                if (g.Different)
                {
                    string mark = $"{i}:{what}";
                    if (what == null || run.Seen.Contains(mark)) continue;
                    run.Seen.Add(mark);
                }
                run.Have[i] = Math.Min(g.Count, run.Have[i] + (g.Different ? 1 : by));
                s.QuestSteps.Enqueue((v, q, i));
            }
        }
        Beaten(s, key);
    }

    /// <summary>The farmer took a blow: whatever was to be done without a scratch starts again.</summary>
    internal static void Hurt(GameState s) => StartAgain(s, g => g.Unhurt);

    /// <summary>A new day: whatever was to be done in one starts again.</summary>
    internal static void Morning(GameState s) => StartAgain(s, g => g.OneDay);

    static void StartAgain(GameState s, Func<Goal, bool> which)
    {
        foreach (var v in Givers(s))
        {
            if (v.Bond.Quest is not { } run || Get(run.Id) is not { } q) continue;
            for (int i = 0; i < q.Goals.Length && i < run.Have.Length; i++)
            {
                if (!which(q.Goals[i]) || run.Have[i] == 0 || run.Have[i] >= q.Goals[i].Count) continue;
                run.Have[i] = 0;
                run.Seen.RemoveAll(m => m.StartsWith(i + ":"));
                s.QuestSteps.Enqueue((v, q, i));
            }
        }
    }

    // ───────────────────────── Words ─────────────────────────

    /// <summary>Kinds of things to bring, by the way they're asked for.</summary>
    static readonly Dictionary<string, string> Kinds = new()
    {
        ["#fish"] = "Any fish", ["#milk"] = "Milk", ["#meat"] = "Raw meat", ["#gem"] = "Gems", ["#sweet"] = "Something sweet", ["#flower"] = "Flowers",
        ["#potion"] = "Potions", ["#cooked"] = "Cooked food", ["#crop"] = "Crops", ["#forage"] = "Wild forage", ["#animal"] = "Eggs, milk or wool",
        ["#bar"] = "Metal bars", ["#ore"] = "Ore", ["#jewel"] = "Jewellery", ["#seed"] = "Seeds (any)", ["#home"] = "Things for the house", ["#junk"] = "Odds and ends",
    };

    public static string KindName(string tag) => Kinds.GetValueOrDefault(tag, tag);

    /// <summary>What each deed is called on the list.</summary>
    static readonly Dictionary<string, string> Deeds = new()
    {
        [Achievements.Planted] = "Sow seeds", [Achievements.Harvested] = "Harvest crops", [Achievements.Watered] = "Water patches", [Achievements.Foraged] = "Pick wild things",
        [Achievements.Trees] = "Fell trees", [Achievements.Rocks] = "Break rocks", [Achievements.Ore] = "Dig out ore", [Achievements.Crafted] = "Craft things",
        [Achievements.Cooked] = "Cook something", [Achievements.Built] = "Build something", [Achievements.Shipped] = "Sell at Tobiah's stand", [Achievements.Sold] = "Sell things",
        [Achievements.Talks] = "Talk with people", [Achievements.Given] = "Give presents", [Achievements.LovedGifts] = "Give presents they love",
        [Achievements.Monsters] = "Beat monsters", [Achievements.Gnomes] = "Beat night gnomes", [Achievements.Skeletons] = "Beat skeletons",
        [Achievements.Golems] = "Topple golems", [Achievements.Kings] = "Beat a hollow king", [Achievements.Champions] = "Beat champions",
        [Achievements.Spells] = "Cast spells", [Achievements.Hunted] = "Hunt wild game", [Achievements.CastleChests] = "Open a castle's great chest",
        [Achievements.CryptChests] = "Open a crypt's great chest", [Achievements.CatsPetted] = "Pet the shop cats", [Achievements.Heard] = "Hear new stories",
        ["fished"] = "Catch fish", ["tilled"] = "Till soil", ["petted"] = "Pet your animals", ["ate"] = "Eat something", ["bought"] = "Buy things", ["boss"] = "Beat a boss",
        ["vault"] = "Beat the boss of a vault", ["summoned"] = "Summon a boss and beat it", ["earned"] = "Earn gold by selling", ["land"] = "Buy a piece of land",
        ["nights"] = "Sleep", ["in:castle"] = "Go into a castle", ["in:crypt"] = "Go down into a crypt", ["walked"] = "Walk", ["rolled"] = "Roll", ["jumped"] = "Jump",
        ["spun"] = "Use a superpower", ["village"] = "Visit other villages", ["land:seen"] = "See kinds of land", ["teleports"] = "Travel by waystone",
        ["swim_seconds"] = "Swim (seconds)", ["dives"] = "Dive", ["mimics_opened"] = "Find a mimic", ["sewn"] = "Sew clothes", ["cut"] = "Cut weeds",
        ["drank"] = "Drink potions", ["brewed"] = "Brew potions", ["smelted"] = "Smelt bars", ["song"] = "Play the guitar", ["treasure"] = "Open treasure chests",
        ["bloomed"] = "Make crops shoot up", ["bought_land"] = "Buy land (tiles)", ["lands"] = "See kinds of land", ["roasted"] = "Roast something just right",
        ["woods"] = "Stand in the woods", [Achievements.Sat] = "Sit down", [Achievements.HiddenFound] = "Find hidden things",
    };

    /// <summary>What a goal says on the list, if it brings no words of its own.</summary>
    public static string WordsFor(Goal g)
    {
        string Thing(string id) => ItemDb.Exists(id) ? ItemDb.Get(id).Name : id;
        string Some(string id) => g.Count > 1 ? Several(Thing(id).ToLowerInvariant()) : Thing(id).ToLowerInvariant();
        string Set(string id) => g.Count > 1 ? Several(Thing(id).ToLowerInvariant()) : Hearsay.A(ItemDb.Get(id));
        string Person(string folk) => folk == "witch" ? "Baba Yaga" : folk.Length == 0 ? "" : char.ToUpperInvariant(folk[0]) + folk[1..];
        int colon = g.Key.IndexOf(':');
        string of = colon < 0 ? "" : g.Key[(colon + 1)..];
        string text = g.Kind switch
        {
            GoalKind.Bring => g.Key == "gold" ? "Gold" : g.Key[0] == '#' ? KindName(g.Key) : Thing(g.Key),
            GoalKind.Find => "Find what's hidden there",
            GoalKind.See => g.Parcel != null ? $"Take it to {Person(g.Key)}" : $"Ask {Person(g.Key)}",
            GoalKind.Have => (colon < 0 ? g.Key : g.Key[..colon]) switch
            {
                "level" => "Reach level", "learned" => "Learn skills", "hearts" => $"Friendship with {Person(of)}", "friends" => $"Friends with {of} clover leaves",
                "animals" => "Animals on the farm", "waystones" => "Waystones standing", "clothes" => "Clothes to wear", "growing" => of.Length == 0 ? "Crops growing at once" : $"{Several(Thing(of))} growing at once",
                "stands" => $"Have {Hearsay.A(ItemDb.Get(of))} standing", "beasts" => "Beasts in your book", "quests" => "Quests done", _ => g.Key,
            },
            _ => Deeds.TryGetValue(g.Key, out var deed) ? deed : (colon < 0 ? g.Key : g.Key[..colon]) switch
            {
                "made" => $"Make {Set(of)}", "crop" => $"Harvest {Some(of)}", "fish" => $"Catch {Thing(of).ToLowerInvariant()}",
                "ore" => $"Dig out {Some(of)}", "forage" => $"Pick {Some(of)}", "placed" => $"Set up {Set(of)}",
                "collected" => $"Collect {Thing(of).ToLowerInvariant()}", "ate" => $"Eat {Hearsay.A(ItemDb.Get(of))}", "drank" => $"Drink {Hearsay.A(ItemDb.Get(of))}",
                "hunted" => $"Hunt {of}", "land" => $"Go to {of}", "beast" => $"Beat {(g.Count > 1 ? Beasts(of) : (of[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + of)}", _ => g.Key,
            },
        };
        string when = g.When switch
        {
            During.Night => " at night", During.Dark => " after ten at night", During.Morning => " before ten", During.Rain => " in the rain", During.Snow => " in the snow", _ => "",
        };
        return text + when + (g.OneDay ? " in one day" : "") + (g.Unhurt ? ", unhurt" : "");
    }

    /// <summary>More than one of something: "torches", "pumpkins". (What isn't counted stays as it is: "wheat", "iron ore".)</summary>
    static string Several(string name) => name.EndsWith("wheat") || name.EndsWith("ore") || name.EndsWith("coal") || name.EndsWith("fish") || name.EndsWith('s') ? name
        : name.EndsWith("ch") || name.EndsWith("sh") || name.EndsWith("ato") ? name + "es"
        : name.EndsWith('y') && !name.EndsWith("ey") && !name.EndsWith("ay") ? name[..^1] + "ies" : name + "s";

    static string Beasts(string kind) => kind switch { "wolf" => "wolves", "weaver" => "web weavers", "skeleton" or "ghost" or "bat" or "slime" or "gnome" or "boar" or "spider" or "mage" => kind + "s", _ => Several(kind) };

    // ───────────────────────── Short ways of writing them down ─────────────────────────

    static Goal Bring(string item, int count = 1, string? words = null) => new(GoalKind.Bring, item, count, words);
    static Goal Do(string key, int count = 1, string? words = null) => new(GoalKind.Do, key, count, words);
    /// <summary>So many different ones: kinds of fish, villages, dishes.</summary>
    static Goal Kinds_(string key, int count, string words) => new(GoalKind.Do, key, count, words) { Different = true };
    static Goal Be(string key, int count = 1, string? words = null) => new(GoalKind.Have, key, count, words);
    /// <summary>Somebody to ask: what the farmer says, and what they answer.</summary>
    static Goal Ask(string folk, string say, params string[] answer) => new(GoalKind.See, folk, 1) { Say = say, Answer = answer };
    /// <summary>Something to take to somebody.</summary>
    static Goal Take(string folk, string parcel, string words, string say, params string[] answer) =>
        new(GoalKind.See, folk, 1, words) { Say = say, Answer = answer, Parcel = parcel };
}
