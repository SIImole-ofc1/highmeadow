using System.Text.Json;
using System.Text.RegularExpressions;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>
/// Talking to people: every one of the eleven of the farmer's village has far more than thirty things to say, all of
/// them can be reached, what they tell about the world is true, and what they were told they remember.
/// </summary>
public class TalkTests
{
    readonly ITestOutputHelper _out;
    public TalkTests(ITestOutputHelper output) => _out = output;

    static GameState Fresh(int seed = 1234) => GameState.NewGame(seed);

    static Villager Meet(GameState s, string folk, int hearts = 10)
    {
        var v = s.Somebody(folk)!;
        v.Friendship = hearts * 10;
        return v;
    }

    public static IEnumerable<object[]> Nine => Talks.Everybody.Select(k => new object[] { k });

    /// <summary>All the lists of things to talk about there are, with somebody who has them.</summary>
    static IEnumerable<(string Name, Villager Who, IReadOnlyList<Topic> All)> Everything(GameState s)
    {
        foreach (var folk in Talks.Everybody) yield return (folk, s.Somebody(folk)!, Talks.For(s.Somebody(folk)!));
        foreach (var v in s.Villagers.Where(v => v.Folk == null).DistinctBy(v => v.Role)) yield return ("a " + v.Role, v, Talks.For(v));
        var walker = VillagerDb.Traveller(new Random(3), new[] { "Farwell" }, new HashSet<string>());
        yield return ("a traveller", walker, Talks.For(walker));
        foreach (var m in VillagerDb.Merchants) yield return (m.Name, walker, Talks.OfMerchant(m.Name));
    }

    // ───────────────────────── What's written ─────────────────────────

    [Theory]
    [MemberData(nameof(Nine))]
    public void Each_of_the_nine_has_more_than_thirty_replies_of_their_own(string folk)
    {
        var own = Talks.Own(folk)!;
        Assert.True(own.Length >= 36, $"{folk}: {own.Length}");
        var s = Fresh();
        var all = Talks.For(s.Somebody(folk)!);
        // And something to say about every one of the others.
        foreach (var other in Talks.Everybody.Where(k => k != folk)) Assert.Contains(all, t => t.Id == "of:" + other);
        Assert.Equal(own.Length + Talks.Everybody.Length - 1, all.Count);
        // Some of it's for anybody, some for friends, and there's something new at every step.
        Assert.True(own.Count(t => t.Hearts == 0) >= 12, folk);
        foreach (int hearts in new[] { 2, 4, 6, 8, 10 }) Assert.Contains(own, t => t.Hearts == hearts);
        // They ask something back now and then, and there's something worth asking every day.
        Assert.True(own.Count(t => t.Back != null) >= 3, folk);
        Assert.True(own.Count(t => t.Always) >= 2, folk);
    }

    [Fact]
    public void Everything_there_is_to_say_is_in_order()
    {
        var s = Fresh();
        foreach (var (name, _, all) in Everything(s))
        {
            Assert.Equal(all.Count, all.Select(t => t.Id).Distinct().Count());
            foreach (var t in all)
            {
                string where = $"{name}: {t.Id}";
                Assert.True(t.Say.Length is > 3 and <= 58, $"{where}: \"{t.Say}\" ({t.Say.Length})");
                Assert.True(t.Answer.Length > 0 || t.Now != null, where);
                Assert.InRange(t.Hearts, 0, 10);
                if (t.Gives is { } g) Assert.True(ItemDb.Exists(g.Item) && g.Count > 0, where);
                if (t.Back is { } back)
                {
                    Assert.InRange(back.Length, 2, 4);
                    Assert.All(back, r => Assert.True(r.Label.Length is > 1 and <= 46 && r.Answer.Length > 0 && r.Points is >= -3 and <= 6, $"{where}: {r.Label} ({r.Label.Length})"));
                }
                if (t.After is { } first)
                {
                    var before = all.SingleOrDefault(x => x.Id == first);
                    Assert.True(before != null && before.Hearts <= t.Hearts, where);
                    if (t.If >= 0) Assert.True(before!.Back is { } b && t.If < b.Length, where);
                }
            }
        }
    }

    static readonly Regex Tag = new(@"\{([^}]*)\}");

    /// <summary>What's wrong with a line somebody says, or null.</summary>
    static string? Wrong(string line)
    {
        string read = new Speech(line).Text;
        if (string.IsNullOrWhiteSpace(read)) return "says nothing";
        if (Tag.Matches(line).FirstOrDefault(m => !Enum.TryParse<Mood>(m.Groups[1].Value, true, out _)) is { } tag) return $"no such mood {tag.Value}: {read}";
        if (read.IndexOfAny(new[] { '{', '}', '\u2014' }) >= 0 || read.Trim().Contains("  ") || read.Contains(" ,") || read.Contains("..,") || read.Contains(" .") && !read.Contains(" ...")) return "a stray sign: " + read;
        if (Regex.Match(read, @"(^|(?<![.])[.!?] )[a-z]") is { Success: true }) return "a sentence starts small: " + read;
        if (Regex.IsMatch(read, @"\b(a|an|the|some) (a|an|the|some)\b|\b(\w{3,}) \3\b", RegexOptions.IgnoreCase) && !read.Contains("that that")) return "a word twice: " + read;
        return read.Length > 330 ? $"{read.Length} letters: {read}" : null;
    }

    static void Proper(string where, string line) => Assert.True(Wrong(line) == null, $"{where}: {Wrong(line)}");

    [Fact]
    public void Answers_are_never_broken_in_any_season_weather_or_hour()
    {
        // A farmer on the first day, and one with a full bag, a field, a name for beating things, and friends.
        var poor = Fresh();
        var rich = Fresh(77);
        foreach (var v in rich.Everybody) v.Friendship = 100;
        rich.Gold = 123_456;
        rich.TotalEarned = 400_000;
        rich.FishCaught = 61;
        foreach (var (id, n) in new[] { ("mint", 5), ("wild_berries", 9), ("chanterelle", 4), ("iron_ore", 30), ("egg", 6), ("milk", 3), ("venison", 2), ("salmon", 1), ("gold_bar", 4), ("bread", 5), ("crystal", 3) })
            if (ItemDb.Exists(id)) rich.Inventory.Add(id, n);
        rich.Bump(Achievements.Harvested, 900);
        rich.Bump(Achievements.Monsters, 200);
        rich.OwnedClothes.Add("star_hat");
        rich.Look.Hat = "star_hat";
        rich.Merchant = MerchantVisit.Roll(new Random(7), 99, rich.OwnedClothes, Season.Spring);
        int said = 0;
        var wrong = new HashSet<string>();
        void Check(string where, string line)
        {
            said++;
            if (Wrong(line) is { } what) wrong.Add($"{where}: {what}");
        }
        foreach (var s in new[] { poor, rich })
        foreach (var (name, who, all) in Everything(s))
        foreach (var t in all)
        {
            foreach (var line in t.Answer.Concat(t.Back?.SelectMany(r => r.Answer) ?? Array.Empty<string>()))
                Check($"{name}: {t.Id}", Talks.Fill(s, who, line));
            if (t.Now == null) continue;
            foreach (var (season, day, hour, weather) in new[]
            {
                (Season.Spring, 1, 6, Weather.Rain), (Season.Spring, 14, 12, Weather.Sunny), (Season.Summer, 28, 23, Weather.Sunny), (Season.Summer, 9, 17, Weather.Rain),
                (Season.Fall, 27, 9, Weather.Rain), (Season.Fall, 20, 19, Weather.Sunny), (Season.Winter, 24, 7, Weather.Snow), (Season.Winter, 12, 21, Weather.Sunny),
            })
            {
                (s.Clock.Season, s.Clock.Day, s.Clock.Minutes, s.Weather) = (season, day, hour * 60, weather);
                for (int answer = -1; answer < 3; answer++)
                {
                    // Whatever they were told before.
                    if (t.After != null) who.Bond.Told[t.After] = Talks.Remembered(s.Clock.TotalDays - 9, answer);
                    var words = t.Now(s, who, new Random(day * 7 + hour + answer)) is { Length: > 0 } w ? w : t.Answer;
                    Assert.NotEmpty(words);
                    foreach (var line in words) Check($"{name}: {t.Id} in {season}", Talks.Fill(s, who, line));
                }
            }
        }
        _out.WriteLine($"{said:N0} lines");
        Assert.True(wrong.Count == 0, string.Join("\n", wrong.Take(60)));
        Assert.True(said > 2000);
    }

    [Fact]
    public void Nobody_repeats_what_somebody_else_says()
    {
        var s = Fresh();
        var heard = new Dictionary<string, string>();
        foreach (var folk in Talks.Everybody)
            foreach (var t in Talks.Own(folk)!)
                foreach (var line in t.Answer.Concat(t.Back?.SelectMany(r => r.Answer) ?? Array.Empty<string>()).Where(l => new Speech(l).Text.Length > 12))
                {
                    if (t.After == "first_crop") continue; // (The same hello to one of three presents.)
                    Assert.False(heard.TryGetValue(line, out var who), $"{folk} says what {who} said: {line}");
                    heard[line] = folk;
                }
        _out.WriteLine($"{heard.Count} different answers from the eleven of them");
        Assert.True(heard.Count > 600, heard.Count.ToString());
    }

    // ───────────────────────── Having a talk ─────────────────────────

    [Theory]
    [MemberData(nameof(Nine))]
    public void Everything_somebody_has_to_tell_can_be_heard_in_a_year_or_two(string folk)
    {
        var s = Fresh();
        var v = Meet(s, folk);
        // (Some of it's about what the farmer has told somebody else.)
        foreach (var other in new[] { "marigold", "hanne" }) s.Somebody(other)!.Bond.Told["rye"] = Talks.Remembered(0, 1);
        v.Bond.Told.Clear();
        var rng = new Random(5);
        var ev = new List<GameEvent>();
        int day = 0;
        for (; day < 2 * 4 * GameClock.DaysPerSeason && Conversation.Known(v) is var k && k.Heard < k.All; day++)
        {
            (s.Clock.Season, s.Clock.Day) = ((Season)(day / GameClock.DaysPerSeason % 4), day % GameClock.DaysPerSeason + 1);
            s.Clock.Year = 1 + day / (4 * GameClock.DaysPerSeason);
            s.Clock.Minutes = new[] { 8, 13, 18, 21 }[day % 4] * 60;
            s.Weather = s.Clock.Season == Season.Winter ? (day % 3 == 0 ? Weather.Snow : Weather.Sunny) : day % 4 == 1 ? Weather.Rain : Weather.Sunny;
            v.Friendship = 100;
            var talk = new Conversation(s, v, rng);
            for (int i = 0; i < 10; i++)
            {
                Assert.InRange(talk.Lines.Count, 2, Conversation.Shown);
                Assert.Equal(talk.Lines.Count, talk.Lines.Distinct().Count());
                var t = talk.Lines.FirstOrDefault(talk.IsNew) ?? talk.Lines[rng.Next(talk.Lines.Count)];
                Assert.NotEmpty(talk.Say(t, ev).Lines);
                if (talk.Asked is { Back: { } back } asked)
                {
                    int answer = rng.Next(back.Length);
                    Assert.NotEmpty(talk.Reply(answer, ev).Lines);
                    Assert.Equal(answer, Talks.SaidTo(v, asked.Id));
                }
                Assert.Null(talk.Asked);
            }
        }
        // (Of the three that follow from the three answers to one question, only the one that fits is ever said.)
        var left = Talks.For(v).Where(t => !v.Bond.Told.ContainsKey(t.Id) && !(t.If >= 0 && Talks.SaidTo(v, t.After!) != t.If)).Select(t => t.Id).ToList();
        var (heard, all) = Conversation.Known(v);
        Assert.True(left.Count == 0, $"{folk}: {heard} of {all} after {day} days; never: {string.Join(", ", left)}");
        _out.WriteLine($"{folk}: {all} things to talk about, {heard} heard in {day} days");
    }

    [Fact]
    public void A_stranger_hears_only_what_a_stranger_would()
    {
        var s = Fresh();
        foreach (var folk in Talks.Everybody)
        {
            var v = Meet(s, folk, 0);
            for (int seed = 0; seed < 6; seed++)
            {
                s.Clock.Day = 1 + seed * 3;
                Assert.All(new Conversation(s, v, new Random(seed)).Lines, t => Assert.Equal(0, t.Hearts));
            }
        }
    }

    [Fact]
    public void There_are_eight_new_things_a_day_and_then_only_what_is_always_worth_asking_or_was_told_before()
    {
        var s = Fresh();
        var v = Meet(s, "tobiah");
        var ev = new List<GameEvent>();
        var talk = new Conversation(s, v, new Random(1));
        int fresh = 0;
        for (int i = 0; i < 30; i++)
        {
            if (talk.Lines.FirstOrDefault(t => talk.IsNew(t) && !t.Always) is not { } t) break;
            talk.Say(t, ev);
            if (talk.Asked != null) talk.Reply(0, ev);
            fresh++;
        }
        Assert.Equal(Conversation.NewADay, fresh);
        Assert.NotEmpty(talk.Lines);
        // Nor by starting over.
        Assert.DoesNotContain(new Conversation(s, v, new Random(2)).Lines, t => !v.Bond.Told.ContainsKey(t.Id) && !t.Always);
        s.Clock.Day++;
        Assert.Contains(new Conversation(s, v, new Random(2)).Lines, t => !v.Bond.Told.ContainsKey(t.Id) && !t.Always);
    }

    [Fact]
    public void A_days_talk_does_a_friendship_good_but_only_so_much()
    {
        var s = Fresh();
        var v = Meet(s, "hanne", 4);
        var ev = new List<GameEvent>();
        int before = v.Friendship;
        for (int round = 0; round < 3; round++)
        {
            var talk = new Conversation(s, v, new Random(round));
            for (int i = 0; i < 8; i++)
            {
                talk.Say(talk.Lines[i % talk.Lines.Count], ev);
                if (talk.Asked != null) talk.Reply(0, ev);
            }
        }
        Assert.Equal(before + Conversation.PointsADay, v.Friendship);
        Assert.True(s.Counter(Achievements.Heard) >= 8);
        s.Clock.Day++;
        var next = new Conversation(s, v, new Random(9));
        next.Say(next.Lines.First(next.IsNew), ev);
        Assert.Equal(before + Conversation.PointsADay + 1, v.Friendship);
    }

    [Fact]
    public void They_ask_something_and_remember_what_they_were_told()
    {
        var s = Fresh();
        var v = Meet(s, "bruno", 3);
        var ev = new List<GameEvent>();
        var ask = Talks.For(v).Single(t => t.Id == "first_crop");
        var talk = new Conversation(s, v, new Random(1));
        var heard = talk.Say(ask, ev);
        Assert.Same(ask, talk.Asked);
        Assert.NotEmpty(heard.Lines);
        int before = v.Friendship;
        talk.Reply(1, ev); // a sunflower, in a pot
        Assert.Null(talk.Asked);
        Assert.True(v.Friendship > before);
        // Not the same day...
        Assert.DoesNotContain(new Conversation(s, v, new Random(1)).Lines, t => t.After == "first_crop");
        // ...but three days later he's found something, and it's sunflowers.
        s.Clock.Day += 3;
        var later = new Conversation(s, v, new Random(1));
        var follow = Assert.Single(later.Lines, t => t.After == "first_crop");
        Assert.Equal("first_sunflower", follow.Id);
        int had = s.Inventory.Count("sunflower_seeds");
        Assert.Equal("sunflower_seeds", later.Say(follow, ev).Gift);
        Assert.Equal(had + 6, s.Inventory.Count("sunflower_seeds"));
        // Told again, there's no second present.
        Assert.Null(new Conversation(s, v, new Random(1)).Say(follow, ev).Gift);
        Assert.Equal(had + 6, s.Inventory.Count("sunflower_seeds"));
    }

    [Fact]
    public void The_first_answer_counts_and_a_later_one_is_only_remembered()
    {
        var s = Fresh();
        var v = Meet(s, "witch", 6);
        var ev = new List<GameEvent>();
        var sea = Talks.For(v).Single(t => t.Id == "sea");
        var talk = new Conversation(s, v, new Random(1));
        talk.Say(sea, ev);
        talk.Shrug(); // Walked off without an answer.
        Assert.Equal(-1, Talks.SaidTo(v, "sea"));
        talk.Say(sea, ev);
        Assert.True(talk.Reply(0, ev).Points > 0);
        talk.Say(sea, ev);
        Assert.Equal(0, talk.Reply(2, ev).Points);
        Assert.Equal(2, Talks.SaidTo(v, "sea"));
        Assert.Equal(s.Clock.TotalDays, Talks.DayOf(v, "sea"));
        Assert.Empty(talk.Reply(0, ev).Lines); // nothing was asked
    }

    [Fact]
    public void What_was_said_is_kept_with_the_farm()
    {
        var s = Fresh();
        var ev = new List<GameEvent>();
        foreach (var folk in new[] { "aldous", "bruno", "witch" })
        {
            var talk = new Conversation(s, Meet(s, folk, 5), new Random(4));
            for (int i = 0; i < 3; i++)
            {
                talk.Say(talk.Lines[0], ev);
                if (talk.Asked != null) talk.Reply(1, ev);
            }
        }
        var json = JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options);
        var back = SaveSystem.FromData(JsonSerializer.Deserialize<SaveData>(json, SaveSystem.Options)!);
        foreach (var folk in new[] { "aldous", "bruno", "witch" })
        {
            Bond was = s.Somebody(folk)!.Bond, now = back.Somebody(folk)!.Bond;
            Assert.Equal(was.Told, now.Told);
            Assert.Equal((was.ChatDay, was.ChatNew, was.ChatPoints, was.Friendship), (now.ChatDay, now.ChatNew, now.ChatPoints, now.Friendship));
            Assert.True(was.Told.Count >= 3);
        }
        Assert.Empty(back.Somebody("hanne")!.Bond.Told);
    }

    // ───────────────────────── What they tell is true ─────────────────────────

    [Fact]
    public void Tobiahs_knees_and_the_witchs_eye_know_tomorrows_weather()
    {
        var s = Fresh(99);
        int wet = 0;
        for (int i = 0; i < 80; i++)
        {
            var told = Hearsay.Tomorrow(s);
            string knees = string.Join(" ", Talks.For(s.Somebody("tobiah")!).Single(t => t.Id == "knees").Now!(s, s.Somebody("tobiah")!, new Random(i))!);
            DayCycle.EndDay(s, false);
            Assert.Equal(told, s.Weather);
            Assert.Equal(s.Weather == Weather.Rain, knees.Contains("That's rain, tomorrow"));
            Assert.Equal(s.Weather == Weather.Snow, knees.Contains("That's snow"));
            if (s.Weather != Weather.Sunny) wet++;
        }
        Assert.InRange(wet, 5, 60);
    }

    [Fact]
    public void A_brew_they_name_can_really_be_brewed()
    {
        var s = Fresh();
        Assert.Empty(Hearsay.CanBrew(s));
        s.Inventory.Add("mint", 1);
        s.Inventory.Add("wild_berries", 2);
        Assert.Equal(new[] { "swift_draught" }, Hearsay.CanBrew(s).Select(d => d.Id));
        Assert.Equal("one mountain mint, two wild berries and three crystals", Hearsay.Needs(new[] { ("mint", 1), ("wild_berries", 2), ("crystal", 3) }));
        var v = Meet(s, "witch", 0);
        string said = string.Join(" ", Talks.For(v).Single(t => t.Id == "brew").Now!(s, v, new Random(1))!);
        Assert.Contains(ItemDb.Get("swift_draught").Name, said, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Run much faster", said);
    }

    [Fact]
    public void Sprinklers_are_counted_right()
    {
        var s = Fresh();
        var v = Meet(s, "bruno", 2);
        var crop = CropDb.All[0];
        for (int i = 0, n = 0; n < 30; i++)
        {
            if (s.Outdoors.Crops[i] != null) continue;
            s.Outdoors.Crops[i] = new Crop(crop.Id);
            n++;
        }
        int all = Hearsay.Field(s).All;
        string said = string.Join(" ", Talks.For(v).Single(t => t.Id == "pipes").Now!(s, v, new Random(1))!);
        Assert.Contains($"{all} plants", said);
        Assert.Contains($"{(all + 7) / 8} sprinklers", said);
    }

    // ───────────────────────── Bruno and Baba Yaga ─────────────────────────

    [Fact]
    public void Bruno_and_Baba_Yaga_are_friends_to_be_made()
    {
        var s = Fresh();
        Assert.Equal(new[] { "bruno", "witch" }, s.Loners.Select(v => v.Folk));
        Assert.DoesNotContain(s.Villagers, VillagerDb.IsLoner);
        Assert.Equal(11, Bonds.All.Concat(Bonds.Loners).Select(n => (n.Season, n.Day)).Distinct().Count());
        foreach (var v in s.Loners)
        {
            var n = Bonds.Of(v)!;
            Assert.Equal((6, 5), (n.Stages.Length, n.Thanks.Length));
            foreach (var id in n.Loves.Concat(n.Likes).Concat(n.Dislikes).Concat(n.Hates).Concat(n.Leaves).Where(x => !x.StartsWith('#'))) Assert.True(ItemDb.Exists(id), id);
            var ev = new List<GameEvent>();
            int before = v.Friendship;
            string hello = s.TalkTo(v, ev);
            Proper(v.Name, hello);
            Assert.True(v.TalkedToday && v.Friendship > before);
            s.Inventory.Add(n.Loves[0], 1);
            var given = Bonds.Give(s, v, n.Loves[0], ev)!;
            Assert.Equal(Taste.Loves, given.Taste);
            Proper(v.Name, given.Line);
            Assert.Null(Bonds.Due(v));
            Assert.False(v.Passing);
        }
        // The day after, they've time again.
        DayCycle.EndDay(s, false);
        Assert.All(s.Loners, v => Assert.False(v.TalkedToday || v.Bond.GivenToday));
    }

    [Fact]
    public void What_you_do_warms_their_hearts_and_they_do_something_for_you()
    {
        var s = Fresh();
        Villager bruno = Meet(s, "bruno", 1), witch = Meet(s, "witch", 1);
        int b = bruno.Friendship, w = witch.Friendship;
        s.Bump(Achievements.Planted, 16);
        s.Bump(Achievements.Spells, 12);
        Assert.Equal((b + 2, w + 2), (bruno.Friendship, witch.Friendship));
        Assert.True(bruno.Bond.News && witch.Bond.News);
        // Prices.
        Assert.Equal(100, s.Cost(100, bruno));
        bruno.Friendship = 30;
        Assert.Equal(95, s.Cost(100, bruno));
        bruno.Friendship = 90;
        Assert.Equal(90, s.Cost(100, bruno));
        // Mana.
        int mana = s.MaxMana;
        witch.Friendship = 60;
        s.RefreshFriends();
        Assert.Equal(mana + 15, s.MaxMana);
        // Seeds out of a leaky drawer, that still have time to ripen.
        (s.Clock.Season, s.Clock.Day) = (Season.Spring, 5);
        bruno.Bond.TalkedToday = bruno.Bond.GiftToday = false;
        bruno.Bond.News = false;
        var ev = new List<GameEvent>();
        s.TalkTo(bruno, ev);
        var got = Assert.Single(ev, e => e.Kind == Fx.Pickup);
        Assert.EndsWith("_seeds", got.ItemId);
        Assert.Contains(Hearsay.StillTime(s), c => c.SeedId == got.ItemId);
    }

    [Fact]
    public void Somebody_far_away_has_answers_of_their_own_that_stay_theirs()
    {
        var s = Fresh();
        var far = s.Villagers.Where(v => v.Folk == null).ToList();
        Assert.True(far.Count > 4);
        string Say(Villager v, string id) => string.Join(" ", Talks.For(v).Single(t => t.Id == id).Now!(s, v, new Random(1))!);
        Assert.True(far.Select(v => Say(v, "living")).Distinct().Count() >= 2);
        Assert.All(far, v => Assert.Equal(Say(v, "living"), Say(v, "living")));
        foreach (var v in far)
        {
            // What they say they like is what they like.
            var likes = Bonds.FavouriteOf(v);
            Assert.Equal(Taste.Loves, Bonds.TasteFor(v, ItemDb.Get(likes)));
            Assert.Contains(ItemDb.Get(likes).Name, Say(v, "likes"), StringComparison.OrdinalIgnoreCase);
            Assert.Contains(likes, v.Bond.Known);
            var (season, day) = Bonds.BirthdayOf(v);
            (s.Clock.Season, s.Clock.Day) = (season, day == 1 ? 2 : 1);
            Assert.Contains($"{season} {day}!", Say(v, "birthday"));
        }
    }

    [Fact]
    public void Hearing_all_that_somebody_has_to_tell_is_worth_a_prize()
    {
        var s = Fresh();
        var ears = Achievements.All.Single(a => a.Id == "all_ears");
        Assert.False(ears.Met(s));
        var v = s.Somebody("dorran")!;
        foreach (var t in Talks.For(v)) v.Bond.Told[t.Id] = 1;
        Assert.True(ears.Met(s));
    }

    [Fact]
    public void A_merchant_remembers_from_one_visit_to_the_next()
    {
        var s = Fresh();
        s.Merchant = new MerchantVisit { Name = "Old Tobin" };
        var tobin = s.Driver!;
        Assert.Equal("Old Tobin", tobin.Name);
        var talk = new Conversation(s, tobin, new Random(1));
        var first = talk.Lines[0];
        talk.Say(first, new());
        Assert.False(talk.IsNew(first));
        Assert.Equal((1, Talks.OfMerchant("Old Tobin").Count), Conversation.Known(tobin));

        // He's no friend to be won, but he's still told it when he comes back, and after the game is loaded again.
        Assert.Equal(0, tobin.Friendship);
        var back = SaveSystem.FromData(JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!);
        back.Merchant = new MerchantVisit { Name = "Old Tobin" };
        Assert.Equal((1, Talks.OfMerchant("Old Tobin").Count), Conversation.Known(back.Driver!));
        // Somebody nobody knows can drive a wagon, too.
        back.Merchant = new MerchantVisit { Name = "Somebody New" };
        Assert.Equal("Somebody New", back.Driver!.Name);
        Assert.Same(back.Driver, back.Driver);
        Assert.NotEmpty(new Conversation(back, back.Driver!, new Random(1)).Lines);
    }

    [Fact]
    public void The_tab_says_how_much_is_new_today()
    {
        var s = Fresh();
        var v = s.Somebody("hanne")!;
        var talk = new Conversation(s, v, new Random(1));
        Assert.Equal(Conversation.NewADay, talk.NewToday);
        for (int i = 0; i < Conversation.NewADay; i++)
        {
            talk.Say(talk.Lines.First(t => talk.IsNew(t) && !t.Always), new());
            talk.Shrug();
        }
        Assert.Equal(0, talk.NewToday);
        Assert.Equal("more tomorrow", talk.Later);

        // All a stranger gets to hear has been heard: the rest is for friends. And in the end that's everything.
        foreach (var t in Talks.For(v)) if (t.Hearts == 0) v.Bond.Told[t.Id] = Talks.Remembered(0, 0);
        v.Bond.ChatNew = 0;
        Assert.Equal("more for good friends", new Conversation(s, v, new Random(1)).Later);
        foreach (var t in Talks.For(v)) v.Bond.Told[t.Id] = Talks.Remembered(0, 0);
        Assert.Equal("that's everything!", new Conversation(s, v, new Random(1)).Later);
    }

    [Fact]
    public void Bruno_and_the_witch_charge_their_friends_less()
    {
        var s = Fresh();
        var bruno = s.Somebody("bruno")!;
        int full = s.Cost(200, bruno);
        bruno.Friendship = 30;
        Assert.Equal((int)MathF.Round(full * 0.95f), s.Cost(200, bruno));
        bruno.Friendship = 90;
        Assert.Equal((int)MathF.Round(full * 0.9f), s.Cost(200, bruno));
    }

    [Fact]
    public void The_crystal_ball_shows_tomorrows_weather()
    {
        var s = Fresh();
        s.Outdoors.ObjectAt(30, 30) = WorldObject.Placed("crystal_ball");
        var seen = new HashSet<Weather>();
        for (int day = 0; day < 40; day++)
        {
            var ev = new List<GameEvent>();
            Assert.True(s.CanInteract(30, 30));
            s.Interact(30, 30, ev);
            var promised = ev.Single().Text!.Contains("rain") ? Weather.Rain : ev.Single().Text!.Contains("snow") ? Weather.Snow : Weather.Sunny;
            DayCycle.EndDay(s, passedOut: false);
            Assert.Equal(promised, s.Weather);
            seen.Add(promised);
            s.Outdoors.ObjectAt(30, 30) = WorldObject.Placed("crystal_ball");
        }
        Assert.Contains(Weather.Rain, seen);
        Assert.Contains(Weather.Sunny, seen);
    }
}
