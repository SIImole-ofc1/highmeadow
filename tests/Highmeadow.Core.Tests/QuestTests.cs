using System.Text.Json;
using System.Text.RegularExpressions;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>
/// The quests: fifty for each of the eleven, all of them in order, all of them possible. Taking one on, doing it, handing
/// it in, giving it up; what counts and when; and that nothing of it is lost when the game is saved.
/// </summary>
public class QuestTests
{
    readonly ITestOutputHelper _out;
    public QuestTests(ITestOutputHelper output) => _out = output;

    static GameState Fresh(int seed = 1234) => GameState.NewGame(seed);
    static GameState Reloaded(GameState s) =>
        SaveSystem.FromData(JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!);

    static Villager Who(GameState s, string folk) => s.Somebody(folk)!;
    static Quest Q(string id) => Quests.Get(id)!;
    static readonly List<GameEvent> Ev = new();

    /// <summary>Everybody asks about everything: a farm with room in the bag, on the first day of a season.</summary>
    static GameState On(Season season)
    {
        var s = Fresh();
        while (s.Clock.Season != season) s.Clock.NextDay();
        return s;
    }

    public static IEnumerable<object[]> Eleven => Quests.Folk.Select(k => new object[] { k });

    // ───────────────────────── What's written ─────────────────────────

    [Fact]
    public void Everybody_has_exactly_fifty_and_no_two_are_the_same()
    {
        var s = Fresh();
        Assert.Equal(11, Quests.Givers(s).Count());
        foreach (var folk in Quests.Folk)
        {
            var own = Quests.Of(folk);
            Assert.Equal(Quests.Each, own.Count);
            Assert.Equal(Enumerable.Range(1, Quests.Each), own.Select(q => q.Number));
            Assert.All(own, q => Assert.Equal(folk, q.Folk));
        }
        var all = Quests.All.ToList();
        Assert.Equal(550, all.Count);
        Assert.Equal(550, all.Select(q => q.Id).Distinct().Count());
        Assert.Equal(550, all.Select(q => q.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(550, all.Select(q => q.Ask).Distinct().Count());
    }

    static readonly Regex Tag = new(@"\{([^}]*)\}");

    static string? Wrong(string line)
    {
        line = line.Replace("{village}", "Sonnenbergen");
        string read = new Speech(line).Text;
        if (string.IsNullOrWhiteSpace(read)) return "says nothing";
        if (Tag.Matches(line).FirstOrDefault(m => !Enum.TryParse<Mood>(m.Groups[1].Value, true, out _)) is { } tag) return $"no such mood {tag.Value}: {read}";
        if (read.IndexOfAny(new[] { '{', '}', '\u2014' }) >= 0 || read.Trim().Contains("  ") || read.Contains(" ,") || read.Contains("..,") || read.Contains(" .") && !read.Contains(" ...")) return "a slip: " + read;
        if (Regex.IsMatch(read, @"\b(a|an|the|some) (a|an|the|some)\b|\b(\w{3,}) \3\b") && !read.Contains("that that")) return "a word twice: " + read;
        return read.Length > 330 ? $"{read.Length} letters: {read}" : null;
    }

    [Theory]
    [MemberData(nameof(Eleven))]
    public void What_they_say_fits_and_reads_well(string folk)
    {
        var bad = new List<string>();
        foreach (var q in Quests.Of(folk))
        {
            if (q.Title.Length is < 4 or > 34) bad.Add($"{q.Id}: title of {q.Title.Length}: {q.Title}");
            if (q.Yes.Length is < 3 or > 46) bad.Add($"{q.Id}: yes of {q.Yes.Length}: {q.Yes}");
            foreach (var box in q.Ask.Split('|').Concat(q.Hint.Split('|')).Concat(q.Thanks.Split('|')))
                if (Wrong(box) is { } w) bad.Add($"{q.Id}: {w}");
            if (q.Hint.Length < 12) bad.Add($"{q.Id}: no hint");
            foreach (var g in q.Goals)
            {
                if (g.Text.Length is < 3 or > 44) bad.Add($"{q.Id}: goal of {g.Text.Length}: {g.Text}");
                if (g.Kind != GoalKind.See) continue;
                if (g.Say.Length is < 4 or > 58) bad.Add($"{q.Id}: say of {g.Say.Length}: {g.Say}");
                if (g.Answer.Length == 0) bad.Add($"{q.Id}: no answer");
                foreach (var a in g.Answer.SelectMany(a => a.Split('|')))
                    if (Wrong(a) is { } w) bad.Add($"{q.Id} (answer): {w}");
            }
        }
        var ways = Quests.WaysOf(folk);
        foreach (var said in ways.Good.Concat(ways.Later).Concat(ways.How).Concat(ways.Never))
            if (Wrong(said) is { } w) bad.Add($"{folk}: {w}");
        foreach (var b in bad) _out.WriteLine(b);
        Assert.Empty(bad);
    }

    [Fact]
    public void Everything_asked_for_and_given_exists_and_can_be_had()
    {
        var s = Fresh();
        var bad = new List<string>();
        foreach (var q in Quests.All)
        {
            Assert.InRange(q.Goals.Length, 1, 6);
            foreach (var g in q.Goals)
            {
                if (g.Count < 1) bad.Add($"{q.Id}: {g.Key} x{g.Count}");
                switch (g.Kind)
                {
                    case GoalKind.Bring when g.Key != "gold":
                        var takes = ItemDb.All.Where(d => new Need(g.Key, 1).Matches(d)).ToList();
                        if (takes.Count == 0) bad.Add($"{q.Id}: nothing is {g.Key}");
                        if (takes.Count > 0 && takes.All(d => ItemDb.IsUnique(d.Id) || d.Bound)) bad.Add($"{q.Id}: {g.Key} can't be handed over");
                        // (It has to fit into a bag that's got other things in it.)
                        if (!g.Key.StartsWith('#') && ItemDb.Exists(g.Key) && g.Count > ItemDb.Get(g.Key).MaxStack * 8) bad.Add($"{q.Id}: {g.Count} {g.Key} don't fit");
                        break;
                    case GoalKind.See:
                        if (s.Somebody(g.Key) == null || g.Key == q.Folk) bad.Add($"{q.Id}: who is {g.Key}?");
                        if (g.Parcel is { } p && p != "gold" && !ItemDb.Exists(p)) bad.Add($"{q.Id}: no parcel {p}");
                        break;
                    case GoalKind.Have:
                        Quests.State(s, g.Key); // (it's understood)
                        break;
                    case GoalKind.Do when g.Key.StartsWith("beast:"):
                        if (Bestiary.All.All(b => b.Counter != g.Key)) bad.Add($"{q.Id}: no beast like {g.Key}");
                        break;
                    case GoalKind.Find:
                        var hunt = g.Hunt!;
                        if (hunt.Thing is { } th && !ItemDb.Exists(th) && ClothingDb.Get(th) == null) bad.Add($"{q.Id}: shows {th}?");
                        if (hunt.Boss is { } boss && Bestiary.All.All(b => b.Counter != Quests.BeastKey(boss))) bad.Add($"{q.Id}: no beast like {boss}");
                        var boxes = hunt.Found.Split('|');
                        if (g.Count > 1 && boxes.Length != g.Count) bad.Add($"{q.Id}: {boxes.Length} boxes for {g.Count} finds");
                        if (boxes.Length > 3) bad.Add($"{q.Id}: {boxes.Length} boxes");
                        foreach (var box in boxes.Append(hunt.Wakes))
                            if (box.Length > 215 || box.Contains('{') || box.Length > 0 && Wrong(box) != null) bad.Add($"{q.Id}: {box.Length} letters: {(box.Length > 0 ? Wrong(box) : "")} {box}");
                        if ((hunt.Boss != null || hunt.Guards != null) != hunt.Wakes.Length > 0) bad.Add($"{q.Id}: wakes what?");
                        break;
                }
            }
            if (q.Gift is { } gift && gift.Item != "#seeds" && ClothingDb.Get(gift.Item) == null && !ItemDb.Exists(gift.Item)) bad.Add($"{q.Id}: gives {gift.Item}?");
            if (q.Gift is { } many && many.Count < 1) bad.Add($"{q.Id}: gives none");
            if (q.Hands is { } h && !ItemDb.Exists(h.Item)) bad.Add($"{q.Id}: hands over {h.Item}?");
            // Two that bring must not be after the same thing: it would count twice and be taken once.
            var brings = q.Goals.Where(g => g.Kind == GoalKind.Bring && g.Key != "gold").ToList();
            for (int i = 0; i < brings.Count; i++)
                for (int k = i + 1; k < brings.Count; k++)
                    if (ItemDb.All.Any(d => new Need(brings[i].Key, 1).Matches(d) && new Need(brings[k].Key, 1).Matches(d))) bad.Add($"{q.Id}: {brings[i].Key} is {brings[k].Key} too");
        }
        foreach (var b in bad) _out.WriteLine(b);
        Assert.Empty(bad);
    }

    [Fact]
    public void Every_tenth_is_a_big_one_and_never_waits_for_a_season()
    {
        foreach (var q in Quests.All)
        {
            var pay = Quests.PayFor(q);
            if (q.Big)
            {
                Assert.True(q.In.Length == 0, q.Id);
                Assert.True(pay.Point || pay.Level || pay.Treasure != null, q.Id);
            }
            else Assert.True(!pay.Point && !pay.Level && pay.Treasure == null && pay.Title == null, q.Id);
            Assert.True(pay.Gold >= 60 && pay.Xp >= 15 && pay.Friendship >= 2, q.Id);
        }
        // Harder ones pay better, all the way up.
        foreach (var folk in Quests.Folk)
            Assert.Equal(Quests.Of(folk).Select(q => Quests.PayFor(q).Gold).OrderBy(g => g), Quests.Of(folk).Select(q => Quests.PayFor(q).Gold));
        // A thing to wear and two more from each of the eleven, and nobody has the same.
        Assert.Equal(33, Quests.Unique.Count);
        Assert.All(Quests.Treasures.Values, t =>
        {
            Assert.NotNull(ClothingDb.Get(t.Wear));
            Assert.True(ItemDb.Exists(t.Thing) || ClothingDb.Get(t.Thing) != null, t.Thing);
            Assert.True(ItemDb.Exists(t.Legend) || ClothingDb.Get(t.Legend) != null, t.Legend);
        });
    }

    [Fact]
    public void In_every_season_there_is_plenty_to_do()
    {
        foreach (var season in Enum.GetValues<Season>())
            foreach (var folk in Quests.Folk)
            {
                Assert.True(Quests.Of(folk).Count(q => q.Fits(season)) >= 35, $"{folk} in {season}");
                // Nobody has nothing to ask for on the first day of any season.
                var s = On(season);
                Assert.NotNull(Quests.Wants(s, Who(s, folk)));
            }
    }

    // ───────────────────────── Doing them ─────────────────────────

    /// <summary>The hour and the weather a goal asks for.</summary>
    static void Then(GameState s, Goal g)
    {
        s.Clock.Minutes = g.When.HasFlag(During.Dark) ? 23 * 60 : g.When.HasFlag(During.Night) ? 22 * 60 : g.When.HasFlag(During.Morning) ? 7 * 60 : 12 * 60;
        s.Weather = g.When.HasFlag(During.Rain) ? Weather.Rain : g.When.HasFlag(During.Snow) ? Weather.Snow : Weather.Sunny;
    }

    /// <summary>Does what a goal asks for the quick way: puts it into the bag, says the word, or makes it so.</summary>
    static void Do(GameState s, Villager v, Quest q, int i)
    {
        var g = q.Goals[i];
        switch (g.Kind)
        {
            case GoalKind.Bring when g.Key == "gold":
                s.Gold += g.Count;
                break;
            case GoalKind.Bring:
                var item = ItemDb.All.Where(d => new Need(g.Key, 1).Matches(d) && !ItemDb.IsUnique(d.Id)).OrderByDescending(d => d.MaxStack).ThenBy(d => d.Id).First();
                Assert.Equal(0, s.Inventory.Add(item.Id, g.Count));
                break;
            case GoalKind.See:
                Assert.Contains(Quests.Errands(s, Who(s, g.Key)), e => e.For == v && e.Goal == i);
                Assert.NotEmpty(Quests.Deliver(s, v, i));
                break;
            case GoalKind.Do:
                Then(s, g);
                if (g.Different) for (int n = 0; n < g.Count; n++) s.Signal(g.Key, 1, "kind" + n);
                else s.Signal(g.Key, g.Count);
                break;
            case GoalKind.Find when g.Hunt!.Boss is { } boss:
                Then(s, g);
                s.Signal(Quests.BeastKey(boss));
                break;
            case GoalKind.Find:
                Then(s, g);
                for (int n = 0; n < g.Count; n++) Quests.Found(s, v, i, Ev);
                break;
        }
    }

    [Theory]
    [MemberData(nameof(Eleven))]
    public void All_fifty_can_be_done_one_after_the_other(string folk)
    {
        var s = Fresh();
        s.Rules.Creative = false;
        var v = Who(s, folk);
        int days = 0;
        while (Quests.Done(v) < Quests.Each && days++ < 400)
        {
            while (Quests.Wants(s, v) is { } q)
            {
                // The last of the fifty waits for the others (but for one or two that want another season).
                if (q.Number == Quests.Each) Assert.True(Quests.Done(v) >= Quests.Each - 2, $"{q.Id} after {Quests.Done(v)}");
                Array.Clear(s.Inventory.Slots);
                s.Weather = Weather.Sunny;
                Quests.Accept(s, v, q, Ev);
                Assert.Same(q, Quests.Running(v));
                Assert.Null(Quests.Wants(s, v)); // one at a time
                for (int i = 0; i < q.Goals.Length; i++) Do(s, v, q, i);
                // (What has to be so, and not done: the farmer has got that far some other way.)
                bool be = q.Goals.Any(g => g.Kind == GoalKind.Have);
                if (!be) Assert.True(Quests.Ready(s, v), $"{q.Id}: " + string.Join(", ", q.Goals.Select((g, i) => $"{g.Text} {Quests.Have(s, v.Bond.Quest!, q, i)}/{g.Count}")));
                if (be) { v.Bond.Quest = null; v.Bond.QuestsDone.Add(q.Id); continue; }
                int gold = s.Gold - q.Goals.Where(g => g.Kind == GoalKind.Bring && g.Key == "gold").Sum(g => g.Count), points = s.SkillPoints, level = s.Level;
                var pay = Quests.HandIn(s, v, Ev);
                Assert.NotNull(pay);
                Assert.True(s.Gold >= gold + pay!.Gold, q.Id); // (a new level brings a little of its own)
                if (pay.Point) Assert.True(s.SkillPoints > points, q.Id);
                if (pay.Level) Assert.True(s.Level > level, q.Id);
                if (pay.Treasure is { } t) Assert.True(s.OwnedClothes.Contains(t) || s.Inventory.Count(t) == 1 || v.Bond.Holding.Any(h => h.Id == t), $"{q.Id}: where's {t}?");
                Assert.Null(v.Bond.Quest);
                Assert.True(Quests.IsDone(v, q));
            }
            s.Clock.NextDay();
        }
        _out.WriteLine($"{folk}: all fifty in {days} days");
        Assert.Equal(Quests.Each, Quests.Done(v));
        Assert.Equal(Quests.Each, v.Bond.QuestsDone.Distinct().Count());
        Assert.Null(Quests.Wants(s, v));
        // Two a day, and the seasons to wait for: a year is enough.
        Assert.InRange(days, 10, 4 * GameClock.DaysPerSeason);
    }

    [Fact]
    public void Two_a_day_from_each_of_them()
    {
        var s = Fresh();
        var v = Who(s, "tobiah");
        for (int n = 0; n < Quests.ADay; n++)
        {
            var q = Quests.Wants(s, v)!;
            Quests.Accept(s, v, q, Ev);
            for (int i = 0; i < q.Goals.Length; i++) Do(s, v, q, i);
            Assert.NotNull(Quests.HandIn(s, v, Ev));
        }
        Assert.Null(Quests.Wants(s, v));
        Assert.NotNull(Quests.Wants(s, Who(s, "hanne"))); // the others don't mind
        s.Clock.NextDay();
        Assert.NotNull(Quests.Wants(s, v));
    }

    [Fact]
    public void One_that_is_given_up_comes_back_and_does_not_hold_up_the_rest()
    {
        var s = Fresh();
        var v = Who(s, "brannock");
        var first = Quests.Wants(s, v)!;
        Quests.Accept(s, v, first, Ev);
        Quests.Drop(s, v);
        Assert.Null(v.Bond.Quest);
        var second = Quests.Wants(s, v)!;
        Assert.NotEqual(first.Id, second.Id);
        for (int d = 0; d < 4; d++) s.Clock.NextDay();
        Assert.Equal(first.Id, Quests.Wants(s, v)!.Id);
    }

    [Fact]
    public void What_somebody_wants_hunted_is_wanted_until_it_is_done()
    {
        var s = Fresh();
        foreach (var key in new[] { "hunted:boar", "beast:wolf" })
        {
            var q = Quests.All.First(q => q.Goals.Any(g => g.Key == key));
            var v = Who(s, q.Folk);
            Assert.False(Quests.Wanted(s, key));
            Quests.Accept(s, v, q, Ev);
            Assert.True(Quests.Wanted(s, key));
            for (int i = 0; i < q.Goals.Length; i++) Do(s, v, q, i);
            Assert.False(Quests.Wanted(s, key));
            Quests.HandIn(s, v, Ev);
        }
    }

    [Fact]
    public void Nothing_is_handed_over_before_everything_is_there()
    {
        var s = Fresh();
        var v = Who(s, "tobiah");
        var q = Quests.All.First(q => q.Goals is [{ Kind: GoalKind.Bring, Key: "wood" }]);
        v = Who(s, q.Folk);
        Quests.Accept(s, v, q, Ev);
        int want = q.Goals[0].Count;
        s.Inventory.Add("wood", want - 1);
        Assert.False(Quests.Ready(s, v));
        Assert.Null(Quests.HandIn(s, v, Ev));
        Assert.Equal(want - 1, s.Inventory.Count("wood"));
        s.Inventory.Add("wood", 4);
        Assert.True(Quests.Ready(s, v));
        Assert.NotNull(Quests.HandIn(s, v, Ev));
        Assert.Equal(3, s.Inventory.Count("wood"));
    }

    [Fact]
    public void A_scratch_or_a_new_day_puts_some_of_them_back()
    {
        var s = Fresh();
        foreach (var q in Quests.All.Where(q => q.Goals.Any(g => g.Unhurt || g.OneDay)))
        {
            var v = Who(s, q.Folk);
            int i = Array.FindIndex(q.Goals, g => g.Unhurt || g.OneDay);
            var g = q.Goals[i];
            if (g.Count < 2) continue;
            Quests.Accept(s, v, q, Ev);
            Then(s, g);
            s.Signal(g.Key, 1, "one");
            Assert.True(Quests.Have(s, v.Bond.Quest!, q, i) == 1, q.Id);
            s.Health = s.MaxHealth;
            if (g.Unhurt) s.Hurt(1);
            else DayCycle.EndDay(s, false);
            Assert.True(Quests.Have(s, v.Bond.Quest!, q, i) == 0, q.Id);
            Then(s, g);
            // Once it's done it's done.
            if (g.Different) for (int n = 0; n < g.Count; n++) s.Signal(g.Key, 1, "kind" + n);
            else s.Signal(g.Key, g.Count);
            s.Hurt(1);
            DayCycle.EndDay(s, false);
            Assert.True(Quests.Met(s, v.Bond.Quest!, q, i), q.Id);
            v.Bond.Quest = null;
        }
    }

    [Fact]
    public void Different_ones_count_once_each()
    {
        var s = Fresh();
        var q = Quests.All.First(q => q.Goals.Any(g => g.Different && g.Count >= 3 && g.When == During.Always));
        var v = Who(s, q.Folk);
        int i = Array.FindIndex(q.Goals, g => g.Different);
        Quests.Accept(s, v, q, Ev);
        for (int n = 0; n < 5; n++) s.Signal(q.Goals[i].Key, 1, "the same");
        Assert.Equal(1, Quests.Have(s, v.Bond.Quest!, q, i));
        s.Signal(q.Goals[i].Key, 1, "another");
        Assert.Equal(2, Quests.Have(s, v.Bond.Quest!, q, i));
    }

    [Fact]
    public void At_most_three_are_followed_to_begin_with()
    {
        var s = Fresh();
        foreach (var v in Quests.Givers(s)) Quests.Accept(s, v, Quests.Wants(s, v)!, Ev);
        Assert.Equal(11, Quests.Active(s).Count);
        Assert.Equal(Quests.FollowedAtOnce, Quests.Active(s).Count(a => a.Run.Followed));
        Assert.True(Quests.Active(s).Take(Quests.FollowedAtOnce).All(a => a.Run.Followed));
    }

    // ───────────────────────── Counting what's really done ─────────────────────────

    /// <summary>The counters the quests go by, from the farmer's real work.</summary>
    [Fact]
    public void Real_work_counts()
    {
        var s = Fresh();
        var seen = new Dictionary<string, int>();
        // A made-up errand for each deed: take one that has it, wherever there is one.
        void Counts(string key, Action act, int atLeast = 1)
        {
            var q = Quests.All.FirstOrDefault(q => q.Goals.Any(g => g.Kind == GoalKind.Do && g.Key == key && g.When == During.Always));
            Assert.True(q != null, "nobody asks for " + key);
            var v = Who(s, q!.Folk);
            v.Bond.Quest = null;
            Quests.Accept(s, v, q, Ev);
            int i = Array.FindIndex(q.Goals, g => g.Kind == GoalKind.Do && g.Key == key);
            Ev.Clear();
            act();
            Achievements.Observe(s, Ev);
            int have = Quests.Have(s, v.Bond.Quest!, q, i);
            Assert.True(have >= Math.Min(atLeast, q.Goals[i].Count), $"{key}: {have} for {q.Id}");
            v.Bond.Quest = null;
        }
        void Hold(string id, int n = 1)
        {
            Array.Clear(s.Inventory.Slots);
            s.Inventory.Slots[0] = new ItemStack(id, n);
            s.Inventory.Selected = 0;
            s.Energy = s.MaxEnergy;
        }
        var w = s.Outdoors;
        (int X, int Y) Free(int skip = 0)
        {
            for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
                for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W; x++)
                    if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y) && skip-- <= 0) return (x, y);
            throw new Exception("no room");
        }

        var (tx, ty) = Free(30);
        Counts("tilled", () => { Hold("hoe"); s.UseSelected(tx, ty, Ev); });
        Counts("planted", () => { Hold("radish_seeds", 5); s.UseSelected(tx, ty, Ev); });
        Counts("watered", () => { Hold("watering_can"); s.UseSelected(tx, ty, Ev); });
        var (rx, ry) = Free(60);
        Counts("rocks", () => { w.ObjectAt(rx, ry) = new WorldObject { Type = ObjType.Rock, Hp = 1 }; Hold("pickaxe"); for (int i = 0; i < 12 && !w.ObjectAt(rx, ry).IsEmpty; i++) { s.Energy = s.MaxEnergy; s.UseSelected(rx, ry, Ev); } });
        Counts("ore", () => { w.ObjectAt(rx, ry) = new WorldObject { Type = ObjType.Ore, Hp = 1, Item = "copper_ore" }; Hold("pickaxe"); for (int i = 0; i < 12 && !w.ObjectAt(rx, ry).IsEmpty; i++) { s.Energy = s.MaxEnergy; s.UseSelected(rx, ry, Ev); } });
        Counts("placed:torch", () => { Hold("torch", 3); s.UseSelected(rx, ry, Ev); });
        Counts("placed:fence", () => { var (fx, fy) = Free(90); Hold("fence", 3); s.UseSelected(fx, fy, Ev); });
        Counts("cooked", () => { Hold("wood", 1); s.Inventory.Add("egg", 9); s.Inventory.Add("wheat", 9); s.Inventory.Add("flour", 9); s.Inventory.Add("milk", 9); s.Inventory.Add("sugar", 9); s.Inventory.Add("carp", 5);
            foreach (var r in RecipeDb.All.Where(r => r.Station == Station.Campfire && r.Def.Kind == ItemKind.Food)) if (s.Craft(r, new HashSet<Station> { Station.Campfire }, Ev)) break; });
    }

    [Fact]
    public void They_are_saved_with_the_friendship()
    {
        var s = Fresh();
        var v = Who(s, "aldous");
        var q = Quests.All.First(q => q.Folk == "aldous" && q.Goals.Any(g => g.Different));
        int i = Array.FindIndex(q.Goals, g => g.Different);
        v.Bond.QuestsDone.Add("aldous.none");
        Quests.Accept(s, v, q, Ev);
        s.Signal(q.Goals[i].Key, 1, "Oakby");
        v.Bond.Quest!.Followed = false;
        var other = Quests.Wants(s, Who(s, "witch"))!;
        Quests.Accept(s, Who(s, "witch"), other, Ev);
        Quests.Drop(s, Who(s, "witch"));

        var back = Reloaded(s);
        var b = Who(back, "aldous").Bond;
        Assert.Equal(q.Id, b.Quest!.Id);
        Assert.Equal(1, Quests.Have(back, b.Quest, q, i));
        Assert.False(b.Quest.Followed);
        back.Signal(q.Goals[i].Key, 1, "Oakby"); // it remembers which one it was
        Assert.Equal(1, Quests.Have(back, b.Quest, q, i));
        Assert.Contains("aldous.none", b.QuestsDone);
        Assert.NotEqual(other.Id, Quests.Wants(back, Who(back, "witch"))!.Id);
    }

    [Fact]
    public void A_farm_from_before_the_quests_opens_and_has_all_of_them()
    {
        var s = Fresh();
        string json = JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options);
        string old = Regex.Replace(json, "\"Quest(sDone|sDropped|Day|sToday|Turn|Had)?\":(null|\\[\\]|\\{\\}|-?\\d+),?", "").Replace(",}", "}");
        Assert.DoesNotContain("QuestsDone", old);
        var back = SaveSystem.FromData(JsonSerializer.Deserialize<SaveData>(old, SaveSystem.Options)!);
        Assert.All(Quests.Givers(back), v => Assert.NotNull(Quests.Wants(back, v)));
    }

    // ───────────────────────── Whose turn it is ─────────────────────────

    static void Finish(GameState s, Villager v)
    {
        var q = Quests.Running(v)!;
        // (However it was done.)
        v.Bond.Quest = null;
        v.Bond.QuestsDone.Add(q.Id);
        (v.Bond.QuestTurn, v.Bond.QuestHad) = (0, s.Clock.TotalDays + 1);
    }

    [Fact]
    public void Only_two_of_them_have_something_to_ask_at_a_time()
    {
        var s = Fresh();
        Assert.Empty(Quests.Asking(s));
        var called = Quests.Deal(s);
        Assert.Equal(new[] { "tobiah", "bruno" }, called.Select(v => v.Folk));
        Assert.Equal(2, Quests.Asking(s).Count);
        Assert.Empty(Quests.Deal(s));
        // One taken on: the other still asks, and nobody else. Both: nobody does.
        var tobiah = Who(s, "tobiah");
        Quests.Accept(s, tobiah, Quests.Offer(s, tobiah)!, Ev);
        Assert.Empty(Quests.Deal(s));
        Assert.Equal("bruno", Assert.Single(Quests.Asking(s)).Folk);
        var bruno = Who(s, "bruno");
        Quests.Accept(s, bruno, Quests.Offer(s, bruno)!, Ev);
        Assert.Empty(Quests.Deal(s));
        Assert.Empty(Quests.Asking(s));
        // One done: somebody else has their turn.
        Finish(s, tobiah);
        var next = Assert.Single(Quests.Deal(s));
        Assert.DoesNotContain(next.Folk, new[] { "tobiah", "bruno" });
        Assert.Same(next, Assert.Single(Quests.Asking(s)));
    }

    [Fact]
    public void Everybody_gets_their_turn_and_nobody_twice_before_the_others()
    {
        var s = Fresh();
        s.Bump("met:witch");
        var order = new List<string>();
        for (int n = 0; n < 60; n++)
        {
            order.AddRange(Quests.Deal(s).Select(v => v.Folk!));
            var asking = Quests.Asking(s);
            Assert.InRange(asking.Count + Quests.Active(s).Count, 1, Quests.AtOnce);
            var v = asking[n % asking.Count];
            Quests.Accept(s, v, Quests.Offer(s, v)!, Ev);
            Finish(s, v);
            if (n % 3 == 2) s.Clock.NextDay();
        }
        for (int i = 0; i + 9 <= order.Count; i += 9) Assert.True(order.Skip(i).Take(9).Distinct().Count() >= 7, string.Join(" ", order));
        Assert.All(Quests.Folk, f => Assert.InRange(order.Count(o => o == f), 5, 9));
    }

    [Fact]
    public void Whoever_waits_in_vain_lets_somebody_else_ask()
    {
        var s = Fresh();
        var first = Quests.Deal(s).Select(v => v.Folk).ToList();
        s.Clock.NextDay();
        Assert.Empty(Quests.Deal(s));
        s.Clock.NextDay();
        var second = Quests.Deal(s).Select(v => v.Folk).ToList();
        Assert.Equal(2, second.Count);
        Assert.Empty(first.Intersect(second));
        // Given up: it's somebody else's turn as well.
        var v = Quests.Asking(s)[0];
        Quests.Accept(s, v, Quests.Offer(s, v)!, Ev);
        Quests.Drop(s, v);
        Assert.NotSame(v, Assert.Single(Quests.Deal(s)));
        Assert.Null(Quests.Offer(s, v));
    }

    [Fact]
    public void Nobody_is_sent_to_a_witch_they_have_not_found()
    {
        var s = Fresh();
        for (int day = 0; day < 40; day++)
        {
            Assert.DoesNotContain(Quests.Deal(s), v => v.Folk == "witch");
            s.Clock.NextDay();
        }
        s.Bump("met:witch");
        var asked = new List<string?>();
        for (int day = 0; day < 40; day++)
        {
            asked.AddRange(Quests.Deal(s).Select(v => v.Folk));
            s.Clock.NextDay();
        }
        Assert.Contains("witch", asked);
    }

    [Fact]
    public void A_farm_with_a_lot_on_hand_keeps_it_all_and_nobody_asks_for_more()
    {
        var s = Fresh();
        Quests.Deal(s);
        foreach (var v in Quests.Givers(s).Take(5)) Quests.Accept(s, v, Quests.Wants(s, v)!, Ev);
        var back = Reloaded(s);
        Assert.Equal(5, Quests.Active(back).Count);
        for (int done = 0; done < 4; done++)
        {
            Assert.Empty(Quests.Deal(back));
            Assert.Empty(Quests.Asking(back));
            Finish(back, Quests.Active(back)[0].Who);
        }
        Assert.Single(Quests.Deal(back));
        // And whose turn it is is kept with the farm.
        var asks = Assert.Single(Quests.Asking(back));
        asks.Friendship += 1;
        Assert.Equal(asks.Folk, Assert.Single(Quests.Asking(Reloaded(back))).Folk);
    }

    // ───────────────────────── Looking for things ─────────────────────────

    [Theory]
    [MemberData(nameof(Eleven))]
    public void Everybody_sends_the_farmer_out_to_look_and_to_fight(string folk)
    {
        var own = Quests.Of(folk);
        Assert.True(own.Count(q => q.Goals.Any(g => g.Kind == GoalKind.Find)) >= 8, $"{folk}: {own.Count(q => q.Goals.Any(g => g.Kind == GoalKind.Find))} searches");
        Assert.True(own.Count(q => q.Fights) >= 4, $"{folk}: {own.Count(q => q.Fights)} fights");
        Assert.True(own.Count(q => q.Goals.Any(g => g.Hunt?.Boss != null)) >= 3, folk);
    }

    [Theory]
    [InlineData(1234)]
    [InlineData(77)]
    [InlineData(20260)]
    public void Everything_hidden_has_its_place_somewhere_in_the_valley(int seed)
    {
        var s = Fresh(seed);
        var later = new List<string>();
        for (int wider = 0; wider < 9; wider++)
        {
            later.Clear();
            foreach (var q in Quests.All.Where(q => q.Goals.Any(g => g.Kind == GoalKind.Find)))
            {
                var v = Who(s, q.Folk);
                Quests.Accept(s, v, q, Ev);
                for (int i = 0; i < q.Goals.Length; i++)
                {
                    if (q.Goals[i].Kind != GoalKind.Find) { v.Bond.Quest!.Have[i] = q.Goals[i].Count; continue; }
                    Quests.PlaceHunts(s);
                    for (int n = 0; n < q.Goals[i].Count; n++)
                    {
                        if (Quests.SpotOf(v.Bond.Quest!, i) is not { } at) { later.Add($"{q.Id}.{i} ({q.Goals[i].Key})"); break; }
                        // Open ground, and not in anybody's garden.
                        Assert.False(s.Outdoors.IsSolid(at.X, at.Y));
                        Assert.False(s.Outdoors.Farm.Contains(at.X, at.Y));
                        Assert.Null(s.Outdoors.BuildingAt(at.X, at.Y));
                        Quests.Found(s, v, i, Ev);
                    }
                    v.Bond.Quest!.Have[i] = q.Goals[i].Count;
                }
                v.Bond.Quest = null;
                s.QuestFinds.Clear();
                s.QuestSteps.Clear();
            }
            _out.WriteLine($"{seed}: valley {s.Outdoors.Width - s.Outdoors.MinX} wide, {later.Count} without a place: {string.Join(", ", later.Take(12))}");
            if (later.Count == 0) return;
            Wider(s);
        }
        Assert.Empty(later);
    }

    static void Wider(GameState s)
    {
        s.GrowValleyAsHost(true);
        s.GrowValleyAsHost(false);
    }

    [Fact]
    public void A_trail_opens_one_step_after_the_other()
    {
        var s = Fresh();
        foreach (var q in Quests.All.Where(q => q.Goals.Any(g => g.After)))
        {
            var v = Who(s, q.Folk);
            Quests.Accept(s, v, q, Ev);
            var run = v.Bond.Quest!;
            for (int i = 0; i < q.Goals.Length; i++)
            {
                if (q.Goals[i].After) Assert.True(Quests.Open(s, run, q, i), q.Id);
                for (int k = i + 1; k < q.Goals.Length; k++)
                {
                    if (!q.Goals[k].After) continue;
                    Assert.False(Quests.Open(s, run, q, k), q.Id);
                    Assert.Null(Quests.SpotOf(run, k));
                    if (q.Goals[k].Kind != GoalKind.Do) continue;
                    Then(s, q.Goals[k]);
                    s.Signal(q.Goals[k].Key, 1, "x");
                    Assert.Equal(0, run.Have[k]);
                }
                Do(s, v, q, i);
            }
            Assert.True(Quests.Ready(s, v), q.Id);
            v.Bond.Quest = null;
            Array.Clear(s.Inventory.Slots);
        }
    }

    [Fact]
    public void What_is_found_is_told_and_the_great_ones_count_however_they_were_met()
    {
        var s = Fresh();
        s.QuestFinds.Clear();
        var v = Who(s, "tobiah");
        Quests.Accept(s, v, Q("tobiah.wheel"), Ev);
        var at = Quests.SpotOf(v.Bond.Quest!, 0)!;
        Assert.Contains(Quests.Hidden(s), h => h.At == at);
        Quests.Found(s, v, 0, Ev);
        Assert.True(Quests.Ready(s, v));
        var find = s.QuestFinds.Dequeue();
        Assert.Equal(2, find.Tells.Length);
        Assert.True(at.Found);
        Assert.Contains(Quests.Hidden(s), h => h.At == at); // (the traces stay until it's handed in)
        Quests.Found(s, v, 0, Ev); // twice is nothing more
        Assert.Empty(s.QuestFinds);

        // Somebody after the pumpkins gets it for beating them, wherever they came from.
        v.Bond.Quest = null;
        Quests.Accept(s, v, Q("tobiah.nose"), Ev);
        s.Signal("beast:mimic");
        Assert.False(Quests.Ready(s, v));
        s.Signal("beast:pumpkinking");
        Assert.True(Quests.Ready(s, v));
        Assert.True(s.QuestFinds.Dequeue().Boss);
    }

    [Fact]
    public void Where_it_lies_is_saved_and_only_seen_at_its_hour()
    {
        var s = Fresh();
        var v = Who(s, "tobiah");
        Quests.Accept(s, v, Q("tobiah.tin_four"), Ev);
        for (int n = 0; n < 6 && Quests.SpotOf(v.Bond.Quest!, 0) == null; n++) { Wider(s); Quests.PlaceHunts(s); }
        var at = Quests.SpotOf(v.Bond.Quest!, 0)!;
        at.Woken = true;
        s.Clock.Minutes = 12 * 60;
        Assert.DoesNotContain(Quests.Hidden(s), h => h.At == at);
        s.Clock.Minutes = 23 * 60;
        Assert.Contains(Quests.Hidden(s), h => h.At == at);
        var back = Reloaded(s);
        QuestSpot There() => Quests.SpotOf(Who(back, "tobiah").Bond.Quest!, 0)!;
        Assert.Equal((at.X, at.Y, true), (There().X, There().Y, There().Woken));
        // It stays where it is while the valley grows.
        Wider(back);
        Quests.PlaceHunts(back);
        Assert.Equal((at.X, at.Y), (There().X, There().Y));
    }

    [Fact]
    public void Every_goal_can_be_explained()
    {
        var s = Fresh();
        var bad = new List<string>();
        foreach (var q in Quests.All)
            for (int i = 0; i < q.Goals.Length; i++)
            {
                var help = Quests.HelpFor(s, q, null, i);
                if (help.Count == 0) bad.Add($"{q.Id}.{i} {q.Goals[i].Kind} {q.Goals[i].Key}: nothing");
                foreach (var h in help) if (Wrong(h) is { } w || h.Length > 300) bad.Add($"{q.Id}.{i}: {h.Length} {h}");
            }
        foreach (var b in bad.Distinct()) _out.WriteLine(b);
        Assert.Empty(bad);
    }
}
