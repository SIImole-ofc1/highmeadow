using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Highmeadow.Core;
using Highmeadow.Core.Net;

namespace Highmeadow.Core.Tests;

/// <summary>
/// Friendships: the home village's seven people each have a nature of their own, presents they love and can't stand,
/// a birthday, things they do for a friend and a story in three chapters; and every farmer has their own.
/// </summary>
public class BondTests
{
    static (GameState S, Villager V) With(string key, int friendship = 0)
    {
        var s = GameState.NewGame(1234);
        var v = s.Villagers.Single(x => x.Folk == key);
        v.Friendship = friendship;
        s.RefreshFriends();
        return (s, v);
    }

    static void To(GameState s, Season season, int day)
    {
        s.Clock.Season = season;
        s.Clock.Day = day;
    }

    // ───────────────────────── What's written about them ─────────────────────────

    [Fact]
    public void Everybody_of_the_home_village_has_a_nature_of_their_own()
    {
        Assert.Equal(VillagerDb.Folk.Select(f => f.Key).OrderBy(k => k), Bonds.All.Select(n => n.Key).OrderBy(k => k));
        Assert.Equal(7, Bonds.All.Select(n => (n.Season, n.Day)).Distinct().Count());
        Assert.Equal(7, Bonds.All.Select(n => n.Way).Distinct().Count());
        Assert.Equal(7, Bonds.All.Select(n => string.Join(",", n.Loves)).Distinct().Count());
        Assert.Equal(7, Bonds.All.Select(n => string.Join(",", n.Stages.Skip(1))).Distinct().Count());
        foreach (var n in Bonds.All)
        {
            Assert.InRange(n.Day, 1, GameClock.DaysPerSeason);
            Assert.Equal(6, n.Stages.Length);
            Assert.Equal(5, n.Thanks.Length);
            Assert.NotEmpty(n.Favours);
            Assert.All(n.Favours, f => Assert.InRange(f.Hearts, 1, 10));
            Assert.Equal(new[] { 3, 6, 9 }, n.Scenes.Select(c => c.Hearts));
            Assert.All(n.Scenes, c => Assert.Equal(3, c.Replies.Length));
            Assert.All(n.Scenes, c => Assert.True(c.Say.Length >= 2 && c.End.Length >= 1 && c.Replies.All(r => r.Points > 0 && r.Answer.Length > 0)));
            // The last chapter ends with a keepsake.
            Assert.Contains(n.Scenes[2].Gift!, Bonds.Keepsakes);
        }
        Assert.Equal(21, Bonds.All.SelectMany(n => n.Scenes).Select(c => c.Id).Distinct().Count());
        Assert.Equal(7, Bonds.All.Select(n => n.Scenes[2].Gift).Distinct().Count());
    }

    [Fact]
    public void Everything_they_like_leave_or_give_exists()
    {
        var kinds = ItemDb.All.SelectMany(Bonds.KindsOf).Distinct().ToHashSet();
        foreach (var n in Bonds.All)
        {
            var named = n.Loves.Concat(n.Likes).Concat(n.Dislikes).Concat(n.Hates).ToList();
            Assert.All(named, id => Assert.True(id.StartsWith('#') ? kinds.Contains(id) : ItemDb.Exists(id), $"{n.Key}: {id}"));
            Assert.Equal(named.Count, named.Distinct().Count());
            Assert.All(n.Leaves, id => Assert.True(ItemDb.Exists(id), $"{n.Key} leaves {id}"));
            Assert.All(n.Scenes.Where(c => c.Gift != null), c => Assert.True(ItemDb.Exists(c.Gift!), $"{c.Id} gives {c.Gift}"));
            Assert.All(n.Favours.Where(f => f.Daily != null), f => Assert.True(ItemDb.Exists(f.Daily!), f.Daily));
        }
        Assert.All(Bonds.Keepsakes, id => Assert.NotNull(ItemDb.Get(id).Place));
        Assert.All(Bonds.Keepsakes, id => Assert.False(string.IsNullOrEmpty(Bonds.Remember(id, new Random(1)))));
        Assert.Null(Bonds.Remember("painting", new Random(1)));
    }

    [Fact]
    public void No_line_has_a_mood_or_a_name_in_it_that_the_game_doesnt_know()
    {
        var known = Enum.GetNames<Mood>().Select(m => m.ToLowerInvariant()).Append("village").ToHashSet();
        var named = new HashSet<string> { "item", "Item" };
        foreach (var n in Bonds.All)
        {
            var said = n.Scenes.SelectMany(c => c.Say.Concat(c.End).Append(c.Ask).Concat(c.Replies.SelectMany(r => r.Answer)))
                .Concat(n.Later.Select(l => l.Line)).Append(n.News).Append(n.Birthday).Select(l => (l, false));
            foreach (var (line, item) in said.Concat(n.Thanks.Append(n.Again).Append(n.OnBirthday).Select(l => (l, true))))
                foreach (Match m in Regex.Matches(line, @"\{(\w+)\}"))
                    Assert.True(known.Contains(m.Groups[1].Value) || item && named.Contains(m.Groups[1].Value), $"{n.Key}: {{{m.Groups[1].Value}}} in \"{line}\"");
        }
    }

    // ───────────────────────── Presents ─────────────────────────

    [Fact]
    public void A_present_goes_out_of_the_bag_and_is_remembered()
    {
        var (s, v) = With("hanne", 20);
        s.Inventory.Add("honey", 2);
        var ev = new List<GameEvent>();
        var got = Bonds.Give(s, v, "honey", ev)!;
        Assert.Equal(Taste.Loves, got.Taste);
        Assert.Equal(Bonds.PointsFor(Taste.Loves), got.Points);
        Assert.Equal(20 + got.Points, v.Friendship);
        Assert.Equal(1, s.Inventory.Count("honey"));
        Assert.Contains("honey", v.Bond.Known);
        Assert.DoesNotContain("{item}", got.Line, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, s.Counter(Achievements.Given));
        Assert.Equal(1, s.Counter(Achievements.LovedGifts));

        // One a day; and nobody gives what isn't in the bag.
        Assert.NotNull(Bonds.WhyNot(v, s.Clock));
        Assert.Null(Bonds.Give(s, v, "honey", ev));
        Assert.Equal(1, s.Inventory.Count("honey"));
        v.Bond.GivenToday = false;
        Assert.Null(Bonds.Give(s, v, "ruby", ev));
    }

    [Fact]
    public void The_same_thing_twice_running_pleases_less_and_two_a_week_are_enough()
    {
        var (s, v) = With("hanne");
        To(s, Season.Spring, 1);
        s.Inventory.Add("honey", 9);
        s.Inventory.Add("bread", 9);
        var ev = new List<GameEvent>();
        int first = Bonds.Give(s, v, "honey", ev)!.Points;
        DayCycle.EndDay(s, passedOut: false);
        Assert.False(v.Bond.GivenToday);
        int second = Bonds.Give(s, v, "honey", ev)!.Points;
        Assert.Equal(first / 2, second);
        DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(0, Bonds.GiftsLeft(v, s.Clock));
        Assert.Null(Bonds.Give(s, v, "honey", ev));
        // Next week they've room for more, and something in between makes it a treat again.
        while (Bonds.GiftsLeft(v, s.Clock) == 0) DayCycle.EndDay(s, passedOut: false);
        Assert.NotNull(Bonds.Give(s, v, "bread", ev));
        DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(first, Bonds.Give(s, v, "honey", ev)!.Points);
    }

    [Fact]
    public void On_a_birthday_a_present_counts_three_times_and_there_is_always_room_for_one()
    {
        foreach (var n in Bonds.All)
        {
            var (s, v) = With(n.Key);
            To(s, n.Season, n.Day);
            Assert.True(Bonds.IsBirthday(v, s.Clock));
            Assert.Equal(0, Bonds.DaysToBirthday(v, s.Clock));
            string loved = ItemDb.All.First(d => Bonds.CanGive(d) && Bonds.TasteFor(v, d) == Taste.Loves).Id;
            s.Inventory.Add(loved, 1);
            (v.Bond.GiftWeek, v.Bond.GiftsThisWeek) = (s.Clock.TotalDays / 7, 2);
            Assert.Equal(0, Bonds.GiftsLeft(v, s.Clock));
            var got = Bonds.Give(s, v, loved, new())!;
            Assert.True(got.Birthday);
            Assert.Equal(36, got.Points);
            // The day after isn't one any more, and the next is a year off.
            DayCycle.EndDay(s, passedOut: false);
            Assert.False(Bonds.IsBirthday(v, s.Clock));
            Assert.Equal(4 * GameClock.DaysPerSeason - 1, Bonds.DaysToBirthday(v, s.Clock));
        }
    }

    [Fact]
    public void They_dont_all_like_the_same_things()
    {
        var s = GameState.NewGame(5);
        var home = s.Villagers.Where(v => v.Folk != null).ToList();
        var things = ItemDb.All.Where(Bonds.CanGive).ToList();
        foreach (var v in home)
        {
            // Everybody has something to be won with, and something to be put off by.
            Assert.Contains(things, d => Bonds.TasteFor(v, d) == Taste.Loves);
            Assert.Contains(things, d => Bonds.TasteFor(v, d) == Taste.Likes);
            Assert.Contains(things, d => Bonds.TasteFor(v, d) == Taste.Hates);
        }
        for (int i = 0; i < home.Count; i++)
            for (int j = i + 1; j < home.Count; j++)
                Assert.True(things.Count(d => Bonds.TasteFor(home[i], d) != Bonds.TasteFor(home[j], d)) > things.Count / 12, $"{home[i].Name} and {home[j].Name}");
        // Something they hate costs friendship, but never below nothing.
        var h = home[0];
        string hated = things.First(d => Bonds.TasteFor(h, d) == Taste.Hates).Id;
        s.Inventory.Add(hated, 1);
        h.Friendship = 4;
        Assert.True(Bonds.Give(s, h, hated, new())!.Points < 0);
        Assert.Equal(0, h.Friendship);
    }

    [Fact]
    public void Tools_and_keepsakes_arent_presents_and_travellers_take_none()
    {
        Assert.False(Bonds.CanGive(ItemDb.Get("hoe")));
        Assert.All(Bonds.Keepsakes, id => Assert.False(Bonds.CanGive(ItemDb.Get(id))));
        var (s, v) = With("tobiah");
        Assert.All(Bonds.Givable(s.Inventory), d => Assert.False(d.IsTool));
        Assert.Null(Bonds.WhyNot(v, s.Clock));
        var passing = new Villager { Id = VillagerDb.TravellerIds + 3, Name = "Somebody" };
        Assert.True(passing.Passing);
        Assert.NotNull(Bonds.WhyNot(passing, s.Clock));
    }

    // ───────────────────────── What friends do ─────────────────────────

    [Fact]
    public void Good_friends_charge_less_and_pay_more()
    {
        foreach (var n in Bonds.All)
        {
            var (s, v) = With(n.Key);
            int before = s.Cost(1000, v), offer = s.OfferFor(v, ItemDb.Get("venison"));
            v.Friendship = 100;
            s.RefreshFriends();
            if (Bonds.Cheaper(v) > 0) Assert.Equal((int)MathF.Round(before * (1 - Bonds.Cheaper(v))), s.Cost(1000, v));
            else Assert.Equal(before, s.Cost(1000, v));
            if (Bonds.Pays(v) > 0 && offer > 0) Assert.True(s.OfferFor(v, ItemDb.Get("venison")) > offer, n.Key);
            // Each of them is good for something.
            Assert.True(Bonds.Cheaper(v) > 0 || Bonds.Pays(v) > 0 || n.Favours.Any(f => f.Boost != null || f.Daily != null), n.Key);
            foreach (var f in n.Favours)
                if (f.Boost is { } b)
                {
                    v.Friendship = f.Hearts * 10 - 1;
                    s.RefreshFriends();
                    float less = s.Bonus(b);
                    s.Befriend(v, 1);
                    Assert.True(s.Bonus(b) > less, $"{n.Key}: {f.Text}");
                }
        }
    }

    [Fact]
    public void Aldous_finds_a_friend_cheaper_land()
    {
        var (s, v) = With("aldous");
        var plot = new TileRect(10, 10, 6, 5);
        int before = s.LandPrice(plot);
        v.Friendship = 100;
        Assert.True(s.LandPrice(plot) < before);
    }

    [Fact]
    public void Hanne_has_a_bun_for_a_friend_once_a_day()
    {
        var (s, v) = With("hanne", 10);
        var daily = Bonds.Of(v)!.Favours.Single(f => f.Daily != null);
        var ev = new List<GameEvent>();
        s.TalkTo(v, ev);
        Assert.Equal(0, s.Inventory.Count(daily.Daily!));
        DayCycle.EndDay(s, passedOut: false);
        v.Friendship = daily.Hearts * 10;
        s.TalkTo(v, ev);
        Assert.Equal(1, s.Inventory.Count(daily.Daily!));
        s.TalkTo(v, ev);
        Assert.Equal(1, s.Inventory.Count(daily.Daily!));
        DayCycle.EndDay(s, passedOut: false);
        s.TalkTo(v, ev);
        Assert.Equal(2, s.Inventory.Count(daily.Daily!));
    }

    [Fact]
    public void They_hear_of_what_they_care_about_but_only_so_much_in_a_day()
    {
        var (s, hanne) = With("hanne", 10);
        var brannock = s.Villagers.Single(v => v.Folk == "brannock");
        for (int i = 0; i < 9; i++) s.Bump(Achievements.Cooked);
        Assert.Equal(10 + Bonds.DeedsADay, hanne.Friendship);
        Assert.True(hanne.Bond.News);
        // She says so, once.
        Assert.Equal(Bonds.Of(hanne)!.News, VillagerDb.Greeting(hanne, s, new Random(1)));
        Assert.False(hanne.Bond.News);
        // Strangers don't hear of it, and cooking means nothing to a hunter.
        Assert.Equal(0, brannock.Friendship);
        s.Bump(Achievements.Hunted, 5);
        Assert.Equal(0, brannock.Friendship);
        brannock.Friendship = 10;
        s.Bump(Achievements.Cooked, 5);
        Assert.Equal(10, brannock.Friendship);
        s.Bump(Achievements.Hunted);
        Assert.Equal(11, brannock.Friendship);
        // A new day, a new count.
        DayCycle.EndDay(s, passedOut: false);
        s.Bump(Achievements.Cooked);
        Assert.Equal(11 + Bonds.DeedsADay, hanne.Friendship);
    }

    [Fact]
    public void Each_heart_is_told_about_once()
    {
        var (s, v) = With("dorran", 8);
        s.Befriend(v, 1);
        Assert.Empty(s.NewHearts);
        s.Befriend(v, 2);
        Assert.Equal((v, 1), s.NewHearts.Dequeue());
        s.Befriend(v, -5);
        Assert.Empty(s.NewHearts);
        s.Befriend(v, 500);
        Assert.Equal(100, v.Friendship);
        Assert.Equal((v, 10), Assert.Single(s.NewHearts));
        Assert.Equal(Bonds.Of(v)!.Stages[5], Bonds.Stage(v));
    }

    // ───────────────────────── The chapters ─────────────────────────

    [Fact]
    public void The_chapters_come_one_after_the_other()
    {
        foreach (var n in Bonds.All)
        {
            var (s, v) = With(n.Key, 29);
            var ev = new List<GameEvent>();
            Assert.Null(Bonds.Due(v));
            v.Friendship = 95;
            // Even with all the hearts there are, the story begins at the beginning.
            foreach (var c in n.Scenes)
            {
                Assert.Equal(c, Bonds.Due(v));
                int had = c.Gift == null ? 0 : s.Inventory.Count(c.Gift);
                Assert.Equal(c.Gift != null, Bonds.Finish(s, v, c, 1, ev));
                if (c.Gift != null) Assert.Equal(had + c.Count, s.Inventory.Count(c.Gift));
                // Only once.
                int friendship = v.Friendship;
                Assert.False(Bonds.Finish(s, v, c, 1, ev));
                Assert.Equal(friendship, v.Friendship);
            }
            Assert.Null(Bonds.Due(v));
            Assert.Equal(3, s.Counter(Achievements.HeartScenes));
        }
    }

    [Fact]
    public void What_theres_no_room_for_is_kept_until_there_is()
    {
        var (s, v) = With("ysolde", 95);
        var ev = new List<GameEvent>();
        while (s.Inventory.CanAdd("stone", 1)) s.Inventory.Add("stone", 99);
        var gifts = new List<string>();
        foreach (var c in Bonds.Of(v)!.Scenes)
        {
            Assert.False(Bonds.Finish(s, v, c, 0, ev));
            if (c.Gift != null) gifts.Add(c.Gift);
        }
        Assert.Equal(gifts, v.Bond.Holding.Select(h => h.Id));
        s.TalkTo(v, ev);
        Assert.Equal(gifts.Count, v.Bond.Holding.Count);
        s.Inventory.Remove("stone", s.Inventory.Count("stone"));
        // One thing each time they're spoken to, until it's all handed over.
        for (int i = gifts.Count - 1; i >= 0; i--)
        {
            s.TalkTo(v, ev);
            Assert.Equal(i, v.Bond.Holding.Count);
        }
        Assert.All(gifts, g => Assert.True(s.Inventory.Count(g) > 0, g));
    }

    // ───────────────────────── Mornings ─────────────────────────

    [Fact]
    public void The_morning_tells_of_birthdays_and_of_what_was_left_on_the_step()
    {
        var (s, v) = With("hanne", 60);
        var n = Bonds.Of(v)!;
        To(s, n.Season, n.Day - 2);
        Assert.Contains(DayCycle.EndDay(s, passedOut: false).Friends, l => l.Contains("Hanne") && l.Contains("tomorrow"));
        Assert.Contains(DayCycle.EndDay(s, passedOut: false).Friends, l => l.Contains("Hanne") && l.Contains("today"));
        // A good friend leaves something now and then; a stranger never does.
        int left = 0;
        for (int i = 0; i < 200; i++) left += DayCycle.EndDay(s, passedOut: false).Friends.Count(l => l.Contains("Hanne left"));
        Assert.InRange(left, 1, 40);
        var (s2, _) = With("hanne");
        for (int i = 0; i < 100; i++) Assert.DoesNotContain(DayCycle.EndDay(s2, passedOut: false).Friends, l => l.Contains(" left "));
    }

    // ───────────────────────── Kept, and everybody's own ─────────────────────────

    [Fact]
    public void Friendships_are_saved_with_everything_in_them()
    {
        var (s, v) = With("marigold", 34);
        s.Inventory.Add("sunflower", 1);
        Bonds.Give(s, v, "sunflower", new());
        Bonds.Finish(s, v, Bonds.Due(v)!, 0, new());
        v.Bond.Holding.Add(new ItemStack("bread", 3));
        var stranger = s.Villagers.First(x => x.Folk == null);
        stranger.Friendship = 42;
        string path = Path.Combine(Path.GetTempPath(), $"highmeadow-bonds-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var back = SaveSystem.Load(path);
            var b = back.Villagers.Single(x => x.Folk == "marigold").Bond;
            Assert.Equal(v.Friendship, b.Friendship);
            Assert.True(b.GivenToday);
            Assert.Equal(new[] { "sunflower" }, b.Known);
            Assert.Equal(new[] { "marigold3" }, b.Scenes);
            Assert.Equal(("bread", 3), (b.Holding.Single().Id, b.Holding.Single().Count));
            Assert.Equal(42, back.Villagers.Single(x => x.Id == stranger.Id).Friendship);

            // A world from before friendships were kept apart: they were on the villagers themselves.
            var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(json.Remove("Bonds"));
            foreach (var x in json["Villagers"]!.AsArray()) x!.AsObject().Remove("Bond");
            File.WriteAllText(path, json.ToJsonString());
            var old = SaveSystem.Load(path);
            Assert.Equal(v.Friendship, old.Villagers.Single(x => x.Folk == "marigold").Friendship);
            Assert.Equal(42, old.Villagers.Single(x => x.Id == stranger.Id).Friendship);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Playing_together_every_farmer_has_their_own_friends()
    {
        var (host, v) = With("tobiah", 70);
        v.Bond.Known.Add("honey");
        var farmer = Farmhands.NewFarmer(host.Rules, new Appearance());
        var guest = Farmhands.GuestGame(Farmhands.WorldForGuest(host), farmer, out _);
        var theirs = guest.Villagers.Single(x => x.Folk == "tobiah");
        Assert.Equal(0, theirs.Friendship);
        Assert.Empty(theirs.Bond.Known);

        guest.Befriend(theirs, 25);
        guest.Befriend(guest.Villagers.First(x => x.Folk == null), 12);
        var file = new FarmhandFile { ClientId = "abc", Name = "Robin", Farmer = Farmhands.FarmerOf(guest, new SavedSpot(0, 160, 200)) };
        var reread = JsonSerializer.Deserialize<FarmhandFile>(JsonSerializer.Serialize(file, SaveSystem.Options), SaveSystem.Options)!;
        var again = Farmhands.GuestGame(Farmhands.WorldForGuest(host), reread.Farmer, out _);
        Assert.Equal(25, again.Villagers.Single(x => x.Folk == "tobiah").Friendship);
        Assert.Equal(1, again.Villagers.Count(x => x.Folk == null && x.Friendship == 12));
        Assert.Equal(70, v.Friendship);
    }
}
