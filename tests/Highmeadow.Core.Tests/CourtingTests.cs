using System.Text.RegularExpressions;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Falling in love: how each of the four wants to be approached, one sweetheart at a time, and what comes of going out with two.</summary>
public class CourtingTests
{
    static readonly string[] Four = { "marigold", "hanne", "ilse", "vesna" };

    static (GameState S, Villager V) With(string key, int friendship = 20)
    {
        var s = GameState.NewGame(1234);
        var v = s.Villagers.Single(x => x.Folk == key);
        v.Friendship = friendship;
        s.RefreshFriends();
        return (s, v);
    }

    /// <summary>Everything that has to be done before she can be asked.</summary>
    static void WinOver(GameState s, Villager v)
    {
        v.Friendship = 85;
        foreach (var st in Courting.Of(v)!.Steps) v.Bond.Court[st.Id] = st.Count;
        v.Bond.Scenes.AddRange(Bonds.Of(v)!.Scenes.Take(2).Select(c => c.Id));
        s.RefreshFriends();
    }

    static IEnumerable<string> LinesOf(Courtship c) =>
        c.Steps.Select(s => s.Done).Concat(c.Asking.Say).Concat(c.Asking.End).Append(c.Asking.Ask).Concat(c.Asking.Replies.SelectMany(r => r.Answer))
            .Concat(c.Taken).Concat(c.Cold).Append(c.Refuses).Concat(c.Short).Concat(c.Sorry.SelectMany(r => r.Answer)).Append(c.Peace).Append(c.NoPeace).Append(c.MadeUp)
            .Concat(c.Feels.Select(f => f.Line)).Concat(c.Hugs).Concat(c.Kisses).Append(c.Walk).Append(c.WalkEnd).Append(c.WalkLate).Append(c.Waits)
            .Concat(c.Strolls.Select(l => l.Line)).Concat(c.Parting).Concat(c.Evenings.SelectMany(e => e.Say.Concat(e.End).Concat(e.Replies.SelectMany(r => r.Answer))));

    [Fact]
    public void Only_those_the_farmer_can_fall_in_love_with_can_be_courted_and_no_two_are_alike()
    {
        Assert.Equal(Bonds.All.Where(n => n.Love).Select(n => n.Key).OrderBy(k => k), Courting.All.Select(c => c.Key).OrderBy(k => k));
        Assert.Equal(Four.OrderBy(k => k), Courting.All.Select(c => c.Key).OrderBy(k => k));
        Assert.Equal(4, Courting.All.Select(c => c.Manner).Distinct().Count());
        Assert.Equal(4, Courting.All.Select(c => c.AtHome).Distinct().Count());
        Assert.Equal(16, Courting.All.SelectMany(c => c.Steps).Select(s => s.Id).Distinct().Count());
        // Which way of saying sorry goes furthest isn't the same with everybody.
        Assert.True(Courting.All.Select(c => Array.IndexOf(c.Sorry, c.Sorry.MaxBy(r => r.Points))).Distinct().Count() >= 2);
        var lines = Courting.All.SelectMany(LinesOf).ToList();
        Assert.Equal(lines.Count, lines.Distinct().Count());
    }

    [Fact]
    public void Each_of_them_has_all_that_belongs_to_it()
    {
        foreach (var c in Courting.All)
        {
            Assert.Equal(4, c.Steps.Length);
            Assert.All(c.Steps, st => Assert.True(st.Count > 0 && st.Text.Length is > 10 and < 90, st.Text));
            Assert.Equal(6, c.Cold.Length);
            Assert.Equal(3, c.Sorry.Length);
            Assert.Equal(3, c.Asking.Replies.Length);
            Assert.All(c.Asking.Replies, r => Assert.True(r.Points > 0));
            foreach (var how in Enum.GetValues<Feeling>().Where(f => f is not (Feeling.Calm or Feeling.Hurt)))
                Assert.True(c.Feels.Count(f => f.How == how) >= 2, $"{c.Key} {how}");
            foreach (string where in new[] { "woods", "water", "village", "farm", "ruin", "night", "rain", "snow", "" })
                Assert.Contains(c.Strolls, l => l.Where == where);
            Assert.True(c.Evenings.Length >= 6);
            Assert.Equal(c.Evenings.Length, c.Evenings.Select(e => e.Id).Distinct().Count());
            Assert.All(c.Evenings, e => Assert.True(e.Say.Length >= 2 && e.Replies.Length == 3 && e.End.Length >= 1 && e.Replies.All(r => r.Points > 0 && r.Answer.Length > 0)));
            Assert.Equal(5, c.Letters.Length);
            Assert.True(c.AtHome.To > c.AtHome.From);
        }
        Assert.Equal(20, Courting.All.SelectMany(c => c.Letters).Select(l => l.Id).Distinct().Count());
    }

    [Fact]
    public void No_line_has_a_mood_or_a_name_in_it_that_the_game_doesnt_know()
    {
        var moods = Enum.GetNames<Mood>().Select(m => m.ToLowerInvariant()).ToHashSet();
        foreach (var c in Courting.All)
        {
            foreach (string line in LinesOf(c))
                foreach (Match m in Regex.Matches(line, @"\{([^}]*)\}"))
                    Assert.True(moods.Contains(m.Groups[1].Value) || m.Groups[1].Value is "village" or "other" or "rival" or "item" or "Item", $"{c.Key}: {line}");
            Assert.All(c.Letters, l => Assert.DoesNotContain("{", l.Text));
            // What the farmer says is said by the farmer: no faces in it.
            Assert.All(c.Asking.Replies.Concat(c.Sorry).Concat(c.Evenings.SelectMany(e => e.Replies)), r => Assert.True(r.Label.Length is > 2 and < 70 && !r.Label.Contains('{'), r.Label));
        }
    }

    [Fact]
    public void Nobody_among_them_belongs_to_anybody_else()
    {
        // (They're single, all four, and there's nobody they'd have to hide the farmer from.)
        var no = new Regex(@"\b(husband|boyfriend|fianc|engaged|married|admirer|secret admirer|my ex)\b", RegexOptions.IgnoreCase);
        foreach (var c in Courting.All)
            Assert.All(LinesOf(c).Concat(c.Letters.Select(l => l.Text)), l => Assert.False(no.IsMatch(l), l));
    }

    // ───────────────────────── Winning them over ─────────────────────────

    [Fact]
    public void Marigold_is_won_by_daylight_by_what_one_grows_by_flowers_and_by_a_light_at_her_door()
    {
        var (s, v) = With("marigold");
        var ev = new List<GameEvent>();
        for (int day = 0; day < 6; day++)
        {
            s.Clock.Minutes = 20 * 60;
            s.TalkTo(v, ev);
            Assert.Equal(Math.Min(4, day), v.Bond.Court.GetValueOrDefault("daylight"));   // (by night it doesn't count)
            s.Clock.Minutes = 11 * 60;
            s.TalkTo(v, ev);
            s.TalkTo(v, ev);
            Assert.Equal(Math.Min(4, day + 1), v.Bond.Court.GetValueOrDefault("daylight"));   // (and only once a day)
            s.Clock.NextDay();
        }
        foreach (string crop in new[] { "carrot", "carrot", "potato", "wheat", "corn" }) s.Bump(Achievements.Harvested, 3, crop);
        Assert.Equal(4, v.Bond.Court["beds"]);
        Assert.False(Courting.Won(v));
        s.Bump(Achievements.Harvested, 1, "pumpkin");
        s.Inventory.Add("sunflower", 3);
        s.Inventory.Add("edelweiss", 1);
        Bonds.Give(s, v, "sunflower", ev);
        v.Bond.GivenToday = false;
        v.Bond.GiftsThisWeek = 0;
        Bonds.Give(s, v, "edelweiss", ev);
        var door = s.Outdoors.BuildingById(v.HomeId)!.DoorFront;
        Assert.Null(Courting.LightAt(s, door.X + 9, door.Y));
        Assert.False(Courting.Won(v));
        Assert.NotNull(Courting.LightAt(s, door.X + 2, door.Y + 1));
        Assert.True(Courting.Won(v));
        // She writes to say so.
        var post = Assert.Single(Courting.Post(s));
        Assert.Equal((v, "marigold_1"), post);
        Assert.Empty(Courting.Post(s));
        Assert.Contains("Dumpling", Courting.LetterText(v, "marigold_1"));
    }

    [Fact]
    public void Hanne_is_won_early_by_a_good_appetite_by_cooking_and_by_washing_up()
    {
        var (s, v) = With("hanne");
        var ev = new List<GameEvent>();
        for (int day = 0; day < 4; day++)
        {
            s.Clock.Minutes = 7 * 60;
            s.TalkTo(v, ev);
            if (day < 2)
            {
                Assert.Null(Courting.Pastime(s, v));
                s.Clock.Minutes = 18 * 60;
                Assert.Null(Courting.Pastime(s, v));   // (not in the street: she's got nothing to wash up there)
                s.Visit(s.Outdoors.BuildingById(v.HomeId)!, v);
                Assert.Equal("Wash up", Courting.Pastime(s, v));
                Assert.NotNull(Courting.PassTime(s, v, s.Rng));
                Assert.Equal(18 * 60 + 35, s.Clock.Minutes);
                Assert.Null(Courting.PassTime(s, v, s.Rng));
                s.GoOutside();
            }
            s.Clock.NextDay();
        }
        foreach (string dish in new[] { "bread", "bread", "honey_cake", "grilled_fish", "pancakes", "sweet_bun" }) s.Signal("ate", 1, dish);
        Assert.Equal(4, v.Bond.Court["eat"]);
        Assert.False(Courting.Won(v));
        foreach (string dish in new[] { "bread", "goulash", "goulash", "mushroom_soup" })
        {
            s.Inventory.Add(dish, 1);
            v.Bond.GivenToday = false;
            v.Bond.GiftsThisWeek = 0;
            Assert.NotNull(Bonds.Give(s, v, dish, ev));
        }
        Assert.True(Courting.Won(v));
    }

    [Fact]
    public void Ilse_is_won_after_dark_in_silence_with_one_crystal_and_five_lamps()
    {
        var (s, v) = With("ilse");
        var ev = new List<GameEvent>();
        for (int day = 0; day < 4; day++)
        {
            s.Clock.Minutes = 12 * 60;
            s.TalkTo(v, ev);
            Assert.Null(Courting.Pastime(s, v));
            s.Clock.Minutes = 21 * 60;
            s.TalkTo(v, ev);
            if (day < 3)
            {
                Assert.Equal("(Say nothing.)", Courting.Pastime(s, v));
                Assert.NotNull(Courting.PassTime(s, v, s.Rng));
            }
            s.Clock.NextDay();
        }
        s.Inventory.Add("crystal", 1);
        Bonds.Give(s, v, "crystal", ev);
        for (int lamp = 0; lamp < 4; lamp++)
        {
            Courting.LampLit(s, lamp);
            Courting.LampLit(s, lamp);
        }
        Assert.False(Courting.Won(v));
        Courting.LampLit(s, 9);
        Assert.True(Courting.Won(v));
    }

    [Fact]
    public void One_present_a_week_is_lovely_for_Ilse_and_two_are_too_many()
    {
        var (s, v) = With("ilse", 40);
        s.Inventory.Add("crystal", 1);
        s.Inventory.Add("hot_cocoa", 1);
        Assert.True(Bonds.Give(s, v, "crystal", new())!.Points > 0);
        int before = v.Friendship;
        v.Bond.GivenToday = false;
        Assert.True(Bonds.Give(s, v, "hot_cocoa", new())!.Points < 0);
        Assert.True(v.Friendship < before);
    }

    [Fact]
    public void Vesna_is_won_by_joining_in()
    {
        var (s, v) = With("vesna");
        var ev = new List<GameEvent>();
        for (int day = 0; day < 3; day++)
        {
            s.Clock.Minutes = 18 * 60;
            s.Signal("emote:Dance@vesna");
            s.Signal("emote:Dance@vesna");
            if (day < 2) s.Signal("emote:Guitar@vesna");
            s.Clock.NextDay();
        }
        Assert.Equal(3, v.Bond.Court["dance"]);
        Assert.Equal(2, v.Bond.Court["play"]);
        Assert.NotEmpty(Courting.Raced(s, v, false, s.Rng));
        Assert.Equal(0, v.Bond.Court.GetValueOrDefault("race"));
        Courting.Raced(s, v, true, s.Rng);
        Assert.Equal(1, v.Bond.Court["race"]);
        s.TalkTo(v, ev);
        Assert.Equal(0, v.Bond.Court.GetValueOrDefault("story"));
        s.MonsterDefeated(MonsterKind.Golem, ev);
        s.MonsterDefeated(MonsterKind.Golem, ev);
        s.TalkTo(v, ev);   // (two at once are one story)
        s.TalkTo(v, ev);
        Assert.Equal(1, v.Bond.Court["story"]);
        s.Bump(Achievements.CastleChests);
        s.TalkTo(v, ev);
        Assert.True(Courting.Won(v));
    }

    [Fact]
    public void What_was_done_for_her_is_told_and_thanked_for()
    {
        var (s, v) = With("ilse", 30);
        s.Inventory.Add("crystal", 1);
        Bonds.Give(s, v, "crystal", new());
        Assert.Equal(("crystal", v), s.CourtSteps.Dequeue() is var (who, step) ? (step.Id, who) : default);
        s.Clock.Minutes = 12 * 60;
        Assert.StartsWith(Courting.Of(v)!.Steps.Single(x => x.Id == "crystal").Done, s.TalkTo(v, new()));
        Assert.False(s.TalkTo(v, new()).StartsWith(Courting.Of(v)!.Steps.Single(x => x.Id == "crystal").Done));
    }

    [Fact]
    public void She_can_be_asked_when_everything_that_matters_is_done_and_not_before()
    {
        foreach (string key in Four)
        {
            var (s, v) = With(key, 85);
            Assert.False(Courting.CanAsk(s, v));
            Assert.NotNull(Courting.Missing(v));
            WinOver(s, v);
            Assert.True(Courting.CanAsk(s, v));
            v.Friendship = 70;
            Assert.False(Courting.CanAsk(s, v));
            v.Friendship = 85;
            Courting.Begin(s, v);
            Assert.Equal(v, Courting.Sweetheart(s));
            Assert.False(Courting.CanAsk(s, v));
            Assert.Equal(1, s.Counter(Achievements.Sweetheart));
        }
        var (t, hunter) = With("brannock", 100);
        Assert.False(Courting.CanAsk(t, hunter));
        Courting.Begin(t, hunter);
        Assert.Null(Courting.Sweetheart(t));
    }

    // ───────────────────────── Two at once ─────────────────────────

    static (GameState S, Villager Hanne, Villager Marigold) Caught()
    {
        var (s, hanne) = With("hanne");
        var marigold = s.Somebody("marigold")!;
        WinOver(s, hanne);
        WinOver(s, marigold);
        Courting.Begin(s, hanne);
        Assert.Null(Courting.Behind(s, hanne));
        Assert.Equal(hanne, Courting.Behind(s, marigold));
        Assert.Null(Courting.Behind(s, s.Somebody("brannock")!));   // (a morning's fishing with a friend is nobody's business)
        Courting.FoundOut(s, marigold, hanne);
        return (s, hanne, marigold);
    }

    [Fact]
    public void Going_out_with_two_loses_both_and_both_put_their_prices_up()
    {
        var (s, hanne, marigold) = Caught();
        Assert.Null(Courting.Sweetheart(s));
        var fresh = GameState.NewGame(1234);
        foreach (var v in new[] { hanne, marigold })
        {
            Assert.True(Courting.IsHurt(v) && Courting.Refuses(v));
            Assert.Equal(85 - Courting.LostByLies, v.Friendship);
            var plain = fresh.Villagers.Single(x => x.Folk == v.Folk);
            Assert.Equal(150, s.Cost(100, v));
            Assert.Equal(100, fresh.Cost(100, plain));
            var wants = ItemDb.All.Where(d => fresh.OfferFor(plain, d) > 30).ToList();
            Assert.All(wants, d => Assert.True(s.OfferFor(v, d) < fresh.OfferFor(plain, d), d.Id));
            if (v == hanne) Assert.NotEmpty(wants);
            Assert.False(Courting.CanAsk(s, v));
            Assert.Null(Bonds.Due(v));
            Assert.Null(Courting.NextEvening(s, v));
            Assert.False(Courting.Receives(s, v));
            // Her greeting says so, with the other one's name where it's wanted.
            s.Clock.Minutes = 18 * 60;
            Assert.Contains(s.TalkTo(v, new()), Courting.Of(v)!.Cold.Take(2).Select(l => l.Replace("{village}", v.Village)));
        }
        Assert.DoesNotContain(hanne, Quests.Deal(s));
    }

    [Fact]
    public void It_mends_with_time_presents_and_the_right_words_and_prices_come_down_with_it()
    {
        var (s, hanne, _) = Caught();
        int friendship = hanne.Friendship, dear = s.Cost(1000, hanne);
        int best = Array.IndexOf(Courting.Of(hanne)!.Sorry, Courting.Of(hanne)!.Sorry.MaxBy(r => r.Points));
        Assert.NotNull(Courting.SaySorry(s, hanne, best));
        Assert.Null(Courting.SaySorry(s, hanne, best));   // (once a day)
        Assert.Equal(Courting.Hurts - 22, hanne.Bond.Hurt);
        Assert.True(s.Cost(1000, hanne) < dear);
        s.Inventory.Add("honey", 1);
        var got = Bonds.Give(s, hanne, "honey", new())!;
        Assert.Contains("honey", got.Line);
        Assert.Equal(Courting.Hurts - 22 - Courting.ByLovedGift, hanne.Bond.Hurt);
        int days = 0;
        while (Courting.IsHurt(hanne) && days < 60)
        {
            DayCycle.EndDay(s, false);
            Courting.SaySorry(s, hanne, days % 2 == 0 ? 0 : best);
            days++;
        }
        Assert.InRange(days, 3, 8);
        Assert.StartsWith(Courting.Of(hanne)!.MadeUp, s.TalkTo(hanne, new()));
        Assert.True(s.Cost(1000, hanne) <= 1000);
        Assert.True(hanne.Friendship >= friendship);
        // And she can be asked again, when it has grown again.
        hanne.Friendship = 85;
        Assert.True(Courting.CanAsk(s, hanne));
    }

    [Fact]
    public void Time_alone_heals_it_too_only_slowly()
    {
        var (s, hanne, marigold) = Caught();
        for (int day = 0; day < 24; day++) DayCycle.EndDay(s, false);
        Assert.InRange(hanne.Bond.Hurt, 1, 10);
        for (int day = 0; day < 3; day++) DayCycle.EndDay(s, false);
        Assert.False(Courting.IsHurt(hanne) || Courting.IsHurt(marigold));
    }

    [Fact]
    public void Somebody_who_has_been_hurt_hardly_talks_and_it_isnt_counted_as_heard()
    {
        var (s, hanne, _) = Caught();
        var talk = new Conversation(s, hanne, new Random(4));
        int curt = 0, friendship = hanne.Friendship;
        for (int i = 0; i < 6 && talk.Lines.Count > 0; i++)
            if (talk.Say(talk.Lines[0], new()) is { Points: 0, Lines: [var one] } && Courting.Of(hanne)!.Short.Any(l => l.Replace("{other}", "Marigold") == one)) curt++;
        Assert.True(curt >= 5);
        Assert.Equal(friendship, hanne.Friendship);
    }

    [Fact]
    public void Two_can_part_without_a_hard_word()
    {
        var (s, v) = With("ilse");
        WinOver(s, v);
        Courting.Begin(s, v);
        Courting.Part(s, v);
        Assert.Null(Courting.Sweetheart(s));
        Assert.False(Courting.IsHurt(v));
        Assert.Equal(85 - Courting.LostByParting, v.Friendship);
        Assert.Equal(Feeling.Sad, Courting.Feels(s, v));
        for (int day = 0; day < 6; day++) DayCycle.EndDay(s, false);
        Assert.NotEqual(Feeling.Sad, Courting.Feels(s, v));
    }

    // ───────────────────────── Feelings, evenings, letters ─────────────────────────

    [Fact]
    public void How_she_feels_goes_by_what_has_happened()
    {
        var (s, v) = With("vesna");
        Assert.Equal(Feeling.Calm, Courting.Feels(s, v));
        WinOver(s, v);
        Assert.Equal(Feeling.Fond, Courting.Feels(s, v));
        Courting.Begin(s, v);
        Assert.Equal(Feeling.InLove, Courting.Feels(s, v));
        s.TalkTo(v, new());
        for (int day = 0; day < 3; day++) s.Clock.NextDay();
        Assert.Equal(Feeling.Missing, Courting.Feels(s, v));
        s.TalkTo(v, new());
        var hanne = s.Somebody("hanne")!;
        s.Inventory.Add("honey", 1);
        Bonds.Give(s, hanne, "honey", new());
        Assert.Equal(Feeling.Jealous, Courting.Feels(s, v));
        hanne.Bond.GivenToday = false;
        s.MonsterDefeated(MonsterKind.Golem, new());
        Assert.Equal(Feeling.Proud, Courting.Feels(s, v));
        s.Health = 10;
        Assert.Equal(Feeling.Worried, Courting.Feels(s, v));
    }

    [Fact]
    public void There_is_one_evening_a_day_and_a_new_one_as_long_as_there_are_any()
    {
        var (s, v) = With("hanne", 50);
        var had = new List<string>();
        for (int day = 0; day < 8; day++)
        {
            var e = Courting.NextEvening(s, v)!;
            Courting.FinishEvening(s, v, e, 0, new());
            Assert.Null(Courting.NextEvening(s, v));
            had.Add(e.Id);
            DayCycle.EndDay(s, false);
        }
        Assert.Equal(6, had.Take(6).Distinct().Count());
        Assert.Equal(had.Take(2), had.Skip(6));
        Assert.Equal(6, v.Bond.Evenings.Count);
    }

    [Fact]
    public void She_writes_and_some_mornings_she_has_helped()
    {
        foreach (string key in Four)
        {
            var (s, v) = With(key);
            WinOver(s, v);
            Courting.Begin(s, v);
            var letters = new List<string>();
            int helped = 0;
            for (int day = 0; day < 30; day++)
            {
                letters.AddRange(Courting.Post(s).Select(p => p.Id));
                if (DayCycle.EndDay(s, false).Friends.Any(l => l == Courting.Of(v)!.Dawn)) helped++;
            }
            Assert.Equal(new[] { key + "_2", key + "_3", key + "_4", key + "_5" }, letters);
            Assert.Equal(letters, v.Bond.Letters);
            if (key is "hanne" or "ilse") Assert.InRange(helped, 3, 20);
        }
    }

    [Fact]
    public void Marigold_waters_what_is_dry_and_Vesna_strokes_the_animals()
    {
        var (s, v) = With("marigold");
        WinOver(s, v);
        Courting.Begin(s, v);
        var w = s.Outdoors;
        int x = w.Layout.CabinDoorFront.X + 2, y = w.Layout.CabinDoorFront.Y + 2, wet = 0;
        for (int day = 0; day < 40; day++)
        {
            w.ObjectAt(x, y) = default;
            w.SetGround(x, y, Ground.Tilled);
            w.Crops[w.Idx(x, y)] ??= new Crop("carrot");
            w.Watered[w.Idx(x, y)] = false;
            s.Weather = Weather.Sunny;
            if (Courting.Morning(s, s.Rng, true).Contains(Courting.Of(v)!.Dawn) && w.Watered[w.Idx(x, y)]) wet++;
        }
        Assert.InRange(wet, 5, 25);
    }

    [Fact]
    public void Ilse_tells_the_weather_in_the_evening_and_keeps_a_lamp_at_the_door()
    {
        var (s, v) = With("ilse", 30);
        s.Clock.Minutes = 20 * 60;
        Assert.DoesNotContain("tomorrow", s.TalkTo(v, new()));
        Assert.False(Courting.DoorstepLamp(s));
        s.Clock.NextDay();
        v.Friendship = 70;
        s.Clock.Minutes = 20 * 60;
        Assert.Contains("tomorrow", s.TalkTo(v, new()));
        Assert.DoesNotContain(" It'll ", s.TalkTo(v, new()));
        Assert.True(Courting.DoorstepLamp(s));
    }

    [Fact]
    public void A_walk_has_something_to_say_about_wherever_it_goes()
    {
        var (_, v) = With("marigold");
        var said = new HashSet<string>();
        var rng = new Random(3);
        var lines = Enumerable.Range(0, 9).Select(_ => Courting.Stroll(v, new[] { "woods" }, said, rng)!).ToList();
        Assert.Equal(9 - 2, lines.Distinct().Count());   // (three about woods and four about anything, and then they start again)
        Assert.All(lines, l => Assert.Contains(Courting.Of(v)!.Strolls, x => x.Line == l && x.Where is "woods" or ""));
    }

    [Fact]
    public void What_is_between_them_is_kept_with_the_farm()
    {
        var (s, hanne, _) = Caught();
        var ilse = s.Somebody("ilse")!;
        WinOver(s, ilse);
        Courting.Begin(s, ilse);
        Courting.Hug(s, ilse, s.Rng, false);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal("ilse", Courting.Sweetheart(back)!.Folk);
        Assert.True(Courting.DoneToday(back, back.Somebody("ilse")!, "hug"));
        Assert.True(Courting.Won(back.Somebody("ilse")!));
        var again = back.Somebody("hanne")!;
        Assert.Equal((Courting.Hurts, "Marigold"), (again.Bond.Hurt, again.Bond.HurtOver));
        Assert.Equal(s.Cost(200, hanne), back.Cost(200, again));
    }
}
