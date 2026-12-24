namespace Highmeadow.Core;

/// <summary>What something to say is about: its little picture, and the face the farmer makes over it.</summary>
public enum Subject { Talk, Ask, Farm, Food, Fight, Sky, Story, Joke, Secret, Trade, Heart, People, Place }

/// <summary>
/// Something the farmer can say to somebody (<see cref="Say"/>), and what comes back. Some of it is only for friends,
/// some fits only a certain moment, some they answer from what's really so in this valley today, and sometimes they
/// ask something back, and remember what they were told.
/// </summary>
public sealed record Topic(string Id, Subject About, string Say, params string[] Answer)
{
    /// <summary>How good a friend it takes.</summary>
    public int Hearts { get; init; }
    /// <summary>Only when it's so: in the rain, in fall, once something has been done.</summary>
    public Func<GameState, Villager, bool>? When { get; init; }
    /// <summary>The answer, worked out from how things are. (Null: they say <see cref="Answer"/>.)</summary>
    public Func<GameState, Villager, Random, string[]?>? Now { get; init; }
    /// <summary>Worth asking again and again: the weather, what bites, who pays best.</summary>
    public bool Always { get; init; }
    /// <summary>They ask something back, and these are the answers there are to it.</summary>
    public Reply[]? Back { get; init; }
    /// <summary>It follows from another talk, <see cref="Wait"/> days later at the earliest, and only if that was answered so (<see cref="If"/>, -1 for anyhow).</summary>
    public string? After { get; init; }
    public int If { get; init; } = -1;
    public int Wait { get; init; }
    /// <summary>Something they put into the farmer's hand along with it, the first time.</summary>
    public (string Item, int Count)? Gives { get; init; }

    public Topic Asks(params Reply[] back) => this with { Back = back };
    public Topic Then(string after, int said = -1, int days = 0) => this with { After = after, If = said, Wait = days };
    public Topic Only(Func<GameState, bool> when) => this with { When = (s, _) => when(s) };
    public Topic Once(Func<GameState, Villager, bool> when) => this with { When = when };
    public Topic Hands(string item, int count = 1) => this with { Gives = (item, count) };
}

/// <summary>What was said, and what it did to the friendship.</summary>
public readonly record struct Heard(string[] Lines, int Points, string? Gift = null);

/// <summary>
/// What there is to talk about with everybody in the valley. Each of the people of the farmer's village has far
/// more than thirty things of their own to say; everyone else has what their trade and their village give them.
/// </summary>
public static partial class Talks
{
    // ───────────────────────── What they remember ─────────────────────────
    // (One number for each talk: the day it was last had, and which answer the farmer gave.)

    const int Answers = 8;

    public static int Remembered(int day, int reply) => day * Answers + reply + 1;

    /// <summary>The day something was last talked about with somebody, or -1.</summary>
    public static int DayOf(Villager v, string id) => v.Bond.Told.TryGetValue(id, out int n) ? n / Answers : -1;

    /// <summary>What the farmer answered when they asked, or -1.</summary>
    public static int SaidTo(Villager v, string id) => v.Bond.Told.TryGetValue(id, out int n) ? n % Answers - 1 : -1;

    /// <summary>What the farmer answered somebody else: word gets round a village.</summary>
    public static int SaidTo(GameState s, string folk, string id) => s.Somebody(folk) is { } v ? SaidTo(v, id) : -1;

    // ───────────────────────── Who talks about what ─────────────────────────

    static readonly Dictionary<string, Topic[]> Woven = new();

    /// <summary>Everything there is to talk about with somebody.</summary>
    public static IReadOnlyList<Topic> For(Villager v)
    {
        if (v.Folk is { } road && road.StartsWith(VillagerDb.RoadKey)) return OfMerchant(road[VillagerDb.RoadKey.Length..]);
        string key = v.Passing ? "passing" : v.Folk ?? "role:" + v.Role;
        lock (Woven)
        {
            if (Woven.TryGetValue(key, out var have)) return have;
            return Woven[key] = v.Passing ? PassingBy : v.Folk is { } f && Own(f) is { } own ? Weave(own, About(f)) : ByTrade(v.Role);
        }
    }

    /// <summary>The stories and questions of one of the village's own people.</summary>
    public static Topic[]? Own(string folk) => folk switch
    {
        "tobiah" => Tobiah,
        "marigold" => Marigold,
        "hanne" => Hanne,
        "brannock" => Brannock,
        "dorran" => Dorran,
        "aldous" => Aldous,
        "ysolde" => Ysolde,
        "bruno" => Bruno,
        "witch" => BabaYaga,
        "ilse" => Ilse,
        "vesna" => Vesna,
        _ => null,
    };

    /// <summary>The people of the farmer's village, by key.</summary>
    public static readonly string[] Everybody = { "tobiah", "marigold", "hanne", "brannock", "dorran", "aldous", "ysolde", "bruno", "witch", "ilse", "vesna" };

    /// <summary>What somebody makes of the others, as things to ask.</summary>
    static IEnumerable<Topic> About(string folk) => Opinions.TryGetValue(folk, out var of)
        ? of.Select(o => new Topic("of:" + o.Whom, Subject.People, $"What do you make of {NameOf(o.Whom)}?", o.Says) { Hearts = o.Hearts })
        : Enumerable.Empty<Topic>();

    static string NameOf(string folk) => folk == "witch" ? "Baba Yaga" : VillagerDb.FolkByKey(folk)?.Name ?? folk;

    /// <summary>A word about somebody else after every third thing of their own, so that it isn't all in one heap at the end.</summary>
    static Topic[] Weave(Topic[] own, IEnumerable<Topic> others)
    {
        var rest = new Queue<Topic>(others);
        var all = new List<Topic>();
        for (int i = 0; i < own.Length; i++)
        {
            all.Add(own[i]);
            if (i % 3 == 2 && rest.Count > 0) all.Add(rest.Dequeue());
        }
        all.AddRange(rest);
        return all.ToArray();
    }

    // ───────────────────────── Short ways of writing them down ─────────────────────────

    static Topic T(int hearts, string id, Subject about, string say, params string[] answer) => new(id, about, say, answer) { Hearts = hearts };

    /// <summary>A question that's worth asking every day, answered from how things are.</summary>
    static Topic Q(int hearts, string id, Subject about, string say, Func<GameState, Villager, Random, string[]?> now, params string[] otherwise) =>
        new(id, about, say, otherwise) { Hearts = hearts, Now = now, Always = true };

    /// <summary>Something told once, but in words that depend on how things are.</summary>
    static Topic N(int hearts, string id, Subject about, string say, Func<GameState, Villager, Random, string[]?> now, params string[] otherwise) =>
        new(id, about, say, otherwise) { Hearts = hearts, Now = now };

    static Reply R(int points, string label, params string[] answer) => new(label, points, answer);
    static string[] L(params string[] lines) => lines;

    /// <summary>Puts names into what somebody says: {village}, {farm}, {farmer} and {season}.</summary>
    public static string Fill(GameState s, Villager v, string line) => line
        .Replace("{village}", v.Village.Length > 0 ? v.Village : s.Outdoors.Layout.Villages.FirstOrDefault(x => x.Home)?.Name ?? "the village")
        .Replace("{farm}", s.Name)
        .Replace("{farmer}", string.IsNullOrWhiteSpace(s.FarmerName) ? "farmer" : s.FarmerName)
        .Replace("{season}", s.Clock.Season.ToString().ToLowerInvariant());
}

/// <summary>
/// A talk between the farmer and somebody: which things there are to say just now, what's said to them, and what
/// they ask back.
/// </summary>
public sealed class Conversation
{
    /// <summary>Things to pick from at once; new ones somebody has to tell in a day; points a day's talk makes at most.</summary>
    public const int Shown = 4, NewADay = 8, PointsADay = 6;

    readonly GameState _s;
    readonly Villager _v;
    readonly Random _rng;
    readonly IReadOnlyList<Topic> _all;
    readonly HashSet<string> _had = new();
    Topic? _last;

    public Conversation(GameState s, Villager v, Random rng, IReadOnlyList<Topic>? topics = null)
    {
        (_s, _v, _rng) = (s, v, rng);
        _all = topics ?? Talks.For(v);
        Deal();
    }

    public Villager Who => _v;

    /// <summary>What there is to say now.</summary>
    public IReadOnlyList<Topic> Lines { get; private set; } = Array.Empty<Topic>();

    /// <summary>They've asked something, and wait for one of its answers.</summary>
    public Topic? Asked { get; private set; }

    /// <summary>It's never been talked about with them.</summary>
    public bool IsNew(Topic t) => !_v.Bond.Told.ContainsKey(t.Id);

    /// <summary>How many of their stories and answers the farmer has heard, of how many.</summary>
    public static (int Heard, int All) Known(Villager v)
    {
        var all = Talks.For(v);
        return (all.Count(t => v.Bond.Told.ContainsKey(t.Id)), all.Count);
    }

    /// <summary>New things they'd still tell the farmer today.</summary>
    public int NewToday
    {
        get
        {
            NewDay();
            return Math.Min(NewADay - _v.Bond.ChatNew, _all.Count(t => !t.Always && IsNew(t) && Open(t)));
        }
    }

    /// <summary>What to look forward to, when there's nothing new to be had just now.</summary>
    public string Later
    {
        get
        {
            var (heard, all) = Known(_v);
            return heard >= all ? "that's everything!" : _v.Bond.ChatNew >= NewADay ? "more tomorrow"
                : _all.Any(t => IsNew(t) && t.Hearts > _v.Hearts) ? "more for good friends" : "more some other day";
        }
    }

    bool Open(Topic t)
    {
        if (_v.Hearts < t.Hearts || _had.Contains(t.Id)) return false;
        if (t.After is { } first)
        {
            int day = Talks.DayOf(_v, first);
            if (day < 0 || _s.Clock.TotalDays - day < t.Wait) return false;
            if (t.If >= 0 && Talks.SaidTo(_v, first) != t.If) return false;
        }
        return t.When == null || t.When(_s, _v);
    }

    void NewDay()
    {
        var b = _v.Bond;
        if (b.ChatDay == _s.Clock.TotalDays) return;
        (b.ChatDay, b.ChatNew, b.ChatPoints) = (_s.Clock.TotalDays, 0, 0);
    }

    /// <summary>
    /// Works out what there is to say: what follows from what was just told, something that fits the moment, the next
    /// new things in their order (stories unfold), something worth asking any day, and then what's been told before.
    /// </summary>
    void Deal()
    {
        NewDay();
        var b = _v.Bond;
        var open = _all.Where(Open).ToList();
        var fresh = open.Where(t => IsNew(t) && !t.Always).ToList();
        var pick = new List<Topic>();
        void Take(IEnumerable<Topic> from, int most)
        {
            foreach (var t in from)
            {
                if (most <= 0 || pick.Count >= Shown) return;
                if (pick.Contains(t)) continue;
                pick.Add(t);
                most--;
            }
        }
        if (_last != null) Take(fresh.Where(t => t.After == _last.Id && t.Wait == 0), 2);
        if (b.ChatNew < NewADay)
        {
            Take(fresh.Where(t => t.When != null || t.Wait > 0), 1);
            Take(fresh, Shown - 1 - pick.Count);
        }
        Take(open.Where(t => t.Always).OrderBy(t => b.Told.GetValueOrDefault(t.Id, -1)), pick.Count >= Shown - 1 ? 1 : 2);
        Take(open.Where(t => !t.Always && !IsNew(t)).OrderBy(t => b.Told[t.Id]), Shown);
        Lines = pick;
    }

    /// <summary>A day's talk only does so much for a friendship; a wrong word always counts.</summary>
    int Count(int points)
    {
        NewDay();
        var b = _v.Bond;
        if (points > 0)
        {
            points = Math.Min(points, PointsADay - b.ChatPoints);
            if (points <= 0) return 0;
            b.ChatPoints += points;
        }
        if (points != 0) _s.Befriend(_v, points);
        return points;
    }

    /// <summary>The farmer says it. Gives what they answer.</summary>
    public Heard Say(Topic t, List<GameEvent> ev)
    {
        // (Somebody who has been hurt hasn't much to say, and it isn't counted as heard.)
        if (Courting.Shortly(_v, _rng) is { } curt)
        {
            _had.Add(t.Id);
            Asked = null;
            Deal();
            return new Heard(new[] { curt }, 0, null);
        }
        var words = t.Now?.Invoke(_s, _v, _rng);
        if (words is not { Length: > 0 }) words = t.Answer;
        bool first = IsNew(t);
        int reply = Talks.SaidTo(_v, t.Id), points = 0;
        _had.Add(t.Id);
        _last = t;
        _v.Bond.Told[t.Id] = Talks.Remembered(_s.Clock.TotalDays, reply);
        string? gift = null;
        if (first)
        {
            NewDay();
            if (!t.Always) _v.Bond.ChatNew++;
            points = Count(1);
            _s.GainXp(3, 0, 0, ev);
            if (!_v.Passing) _s.Bump(Achievements.Heard);
            if (t.Gives is { } g && Bonds.Hand(_s, _v, g.Item, g.Count, ev)) gift = g.Item;
        }
        Asked = t.Back != null ? t : null;
        if (Asked == null) Deal();
        return new Heard(words.Select(w => Talks.Fill(_s, _v, w)).ToArray(), points, gift);
    }

    /// <summary>The farmer answers what they asked. The first answer counts; a later one is only remembered.</summary>
    public Heard Reply(int i, List<GameEvent> ev)
    {
        if (Asked is not { Back: { } back } t || i < 0 || i >= back.Length) return new Heard(Array.Empty<string>(), 0);
        bool first = Talks.SaidTo(_v, t.Id) < 0;
        _v.Bond.Told[t.Id] = Talks.Remembered(_s.Clock.TotalDays, i);
        int points = first ? Count(back[i].Points) : 0;
        Asked = null;
        Deal();
        return new Heard(back[i].Answer.Select(w => Talks.Fill(_s, _v, w)).ToArray(), points);
    }

    /// <summary>The farmer walks off without an answer.</summary>
    public void Shrug()
    {
        Asked = null;
        Deal();
    }
}
