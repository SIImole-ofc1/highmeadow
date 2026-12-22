using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>
/// What people say and how their faces go with it: moods written into the words or worked out from them, mouths
/// that shape the letters, and everybody the same person each time, with a face, an age and lines of their own.
/// </summary>
public class SpeechTests
{
    [Fact]
    public void A_mood_in_brackets_is_for_the_face_and_never_read_out()
    {
        var s = new Speech("I had a farm once. {sad}Then I had a flood. {happy}Now I have a stall. A stall floats.");
        Assert.Equal("I had a farm once. Then I had a flood. Now I have a stall. A stall floats.", s.Text);
        Assert.Equal(Mood.Calm, s.MoodAt(0));
        Assert.Equal(Mood.Sad, s.MoodAt(s.Text.IndexOf("flood")));
        Assert.Equal(Mood.Happy, s.MoodAt(s.Text.IndexOf("Now")));
        // It only lasts to the end of its sentence.
        Assert.Equal(Mood.Calm, s.MoodAt(s.Text.IndexOf("floats")));
        Assert.Equal(Mood.Calm, s.MoodAt(s.Text.Length + 50));
    }

    [Theory]
    [InlineData("Welcome to the shop.", Mood.Happy)]
    [InlineData("What a day!", Mood.Happy)]
    [InlineData("Hmm. The blue one.", Mood.Thinking)]
    [InlineData("Let me see...", Mood.Thinking)]
    [InlineData("Ha! That's a good one.", Mood.Laugh)]
    [InlineData("I'm sorry about your turnips.", Mood.Sad)]
    [InlineData("Oh! You startled me.", Mood.Surprised)]
    [InlineData("Don't tell my geraniums I said so.", Mood.Wink)]
    [InlineData("The road goes east from here.", Mood.Calm)]
    public void Without_a_tag_the_mood_comes_from_the_words(string line, Mood mood) => Assert.Equal(mood, new Speech(line).MoodAt(0));

    [Fact]
    public void A_word_inside_another_word_says_nothing()
    {
        // "sad" isn't in "saddle", as far as faces go... but "bah" isn't in "rhubarb" either.
        Assert.Equal(Mood.Calm, Speech.Guess("The rhubarb is by the door."));
        Assert.Equal(Mood.Calm, new Speech("").MoodAt(0));
        Assert.Equal("", new Speech("{happy}").Text);
        // Something in brackets that isn't a mood is left as it is.
        Assert.Equal("{turnip}Hello", new Speech("{turnip}Hello").Text);
    }

    [Fact]
    public void Three_dots_and_marks_in_a_row_stay_together()
    {
        var s = new Speech("Curios, clothes, one very rude parrot... no, wait, I sold the parrot. Really?! Yes.");
        Assert.Equal("Curios, clothes, one very rude parrot... no, wait, I sold the parrot. Really?! Yes.", s.Text);
        Assert.Equal(3, s.Moods.Count);
        Assert.Equal(Mood.Surprised, s.MoodAt(s.Text.IndexOf("Really")));
    }

    [Fact]
    public void Mouths_shape_the_letters_and_rest_between_sentences()
    {
        Assert.Equal(Lips.Wide, Speech.LipsFor("Apple", 0));
        Assert.Equal(Lips.Rest, Speech.LipsFor("Apple", 1));
        Assert.Equal(Lips.Round, Speech.LipsFor("Oh", 0));
        Assert.Equal(Lips.Small, Speech.LipsFor("Eggs", 0));
        Assert.Equal(Lips.Rest, Speech.LipsFor("Eggs, milk", 4));
        Assert.Equal(Lips.Rest, Speech.LipsFor("Eggs", 99));
        Assert.Equal(Lips.Rest, Speech.LipsFor("Eggs", -1));

        string t = "Eggs, milk. Two of 1.5 each... and bread";
        Assert.True(Speech.PauseAfter(t, t.IndexOf('.')) > Speech.PauseAfter(t, t.IndexOf(',')));
        Assert.True(Speech.PauseAfter(t, t.IndexOf(',')) > 0);
        Assert.Equal(0, Speech.PauseAfter(t, t.IndexOf("1.5") + 1)); // not in the middle of a number
        Assert.Equal(0, Speech.PauseAfter(t, t.Length - 1));
        Assert.Equal(0, Speech.PauseAfter(t, 0));
    }

    /// <summary>Everything anybody in the game can say in a talk.</summary>
    static IEnumerable<string> EverythingSaid()
    {
        var s = GameState.NewGame(5);
        foreach (var l in Keepers.BrunoHello) yield return l;
        foreach (bool night in new[] { false, true }) foreach (var l in Keepers.WitchHello(night)) yield return l;
        foreach (var m in VillagerDb.Merchants)
        {
            foreach (var l in m.Hello.Concat(m.Again)) yield return l;
            foreach (var l in Keepers.MerchantHello(new MerchantVisit { Name = m.Name })) yield return l;
        }
        foreach (var l in Keepers.MerchantHello(new MerchantVisit { Name = "Somebody New" })) yield return l;
        foreach (var f in VillagerDb.Folk)
            foreach (var l in f.Lines.Append(f.Hello).Append(f.Friendly)) yield return l.Replace("{village}", "Eichenau").Replace("{farm}", "Highmeadow");
        foreach (var role in Enum.GetValues<VillagerRole>()) yield return Keepers.NothingForMe(role);

        for (int seed = 0; seed < 220; seed++)
        {
            var rng = new Random(seed);
            s.Clock.Season = (Season)(seed % 4);
            s.Clock.Day = 1 + seed % 28;
            s.Clock.Minutes = 6 * 60 + seed * 5 % (18 * 60);
            s.Weather = (Weather)(seed % Enum.GetValues<Weather>().Length);
            bool traded = seed % 2 == 0;
            yield return Keepers.BrunoAgain(s, rng);
            yield return Keepers.BrunoChat(s, rng);
            yield return Keepers.BrunoBye(traded, rng);
            yield return Keepers.WitchAgain(s, rng);
            yield return Keepers.WitchChat(s, rng);
            yield return Keepers.WitchBye(traded, rng);
            yield return Keepers.MerchantBye(traded, rng);
            yield return Keepers.ShopBye(traded, rng);
            yield return Keepers.Sold(rng);
            yield return Keepers.Bought(rng);
            yield return Keepers.TooDear(rng);
            yield return Keepers.NoRoom(rng);
            var visit = new MerchantVisit { Name = VillagerDb.Merchants[seed % VillagerDb.Merchants.Count].Name };
            yield return Keepers.MerchantAgain(visit, rng);
            yield return Keepers.MerchantChat(visit, rng);
            foreach (var v in s.Villagers)
            {
                v.Friendship = seed % 101;
                v.TalkedToday = seed % 3 == 0;
                yield return VillagerDb.Greeting(v, s, rng);
            }
        }
    }

    [Fact]
    public void Every_line_reads_clean()
    {
        foreach (var line in EverythingSaid().Distinct())
        {
            var s = new Speech(line);
            Assert.True(s.Text.Trim().Length > 0, line);
            Assert.True(!s.Text.Contains('{') && !s.Text.Contains('}'), "left in the words: " + s.Text);
            Assert.True(!s.Text.Contains("  "), "two spaces: " + s.Text);
            Assert.True(!char.IsWhiteSpace(s.Text[0]), "starts with a space: " + s.Text);
            // No long dashes: people here talk in plain sentences.
            Assert.True(!s.Text.Contains('—') && !s.Text.Contains('–'), "dash: " + s.Text);
        }
    }

    [Fact]
    public void The_talk_moves_the_face()
    {
        // Not everything said with the same face: most moods turn up somewhere, and plenty of lines change it half way.
        var said = EverythingSaid().Distinct().Select(l => new Speech(l)).ToList();
        var moods = said.SelectMany(s => s.Moods).Select(m => m.Mood).ToHashSet();
        Assert.True(moods.Count >= 9, string.Join(", ", moods));
        Assert.True(said.Count(s => s.Moods.Select(m => m.Mood).Distinct().Count() > 1) > 60);
    }

    [Fact]
    public void The_merchants_of_the_road_are_the_same_people_every_time()
    {
        Assert.Equal(8, VillagerDb.Merchants.Count);
        Assert.Equal(8, VillagerDb.Merchants.Select(m => m.Name).Distinct().Count());
        // Eight different faces and voices.
        Assert.Equal(8, VillagerDb.Merchants.Select(m => m.Look.Key()).Distinct().Count());
        Assert.Equal(8, VillagerDb.Merchants.Select(m => m.Voice).Distinct().Count());
        foreach (var m in VillagerDb.Merchants)
        {
            var visit = new MerchantVisit { Name = m.Name };
            Assert.Equal(m.Look.Key(), VillagerDb.MerchantLook(visit).Key());
            Assert.Equal(m.Voice, Keepers.MerchantVoice(visit));
            Assert.Equal(m.Hello, Keepers.MerchantHello(visit));
            // Things of their own to talk about, not the same old line.
            Assert.True(Enumerable.Range(0, 60).Select(i => Keepers.MerchantChat(visit, new Random(i))).Distinct().Count() >= 4, m.Name);
        }
        // Whoever comes by is one of them (nobody comes on most days, but after a month somebody always does).
        var came = Enumerable.Range(0, 80).Select(i => MerchantVisit.Roll(new Random(i), 30, new HashSet<string>(), (Season)(i % 4))).OfType<MerchantVisit>().ToList();
        Assert.NotEmpty(came);
        Assert.All(came, v => Assert.NotNull(VillagerDb.MerchantByName(v.Name)));
        Assert.True(came.Select(v => v.Name).Distinct().Count() >= 6);
    }

    [Fact]
    public void People_look_like_who_they_are()
    {
        // The home village's people are who their names say.
        foreach (var f in VillagerDb.Folk) Assert.Equal(f.Look.Female, VillagerDb.IsWomansName(f.Name));
        Assert.Equal(LifeStage.Old, VillagerDb.Folk.Single(f => f.Name == "Aldous").Stage);
        Assert.Equal(LifeStage.Old, VillagerDb.Folk.Single(f => f.Name == "Tobiah").Stage);

        int old = 0, all = 0, women = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            var v = new Villager { Name = seed % 2 == 0 ? "Frida" : "Gunnar", LookSeed = seed * 7919 + 3, Role = VillagerRole.Neighbor };
            var stage = VillagerDb.StageOf(v);
            var look = VillagerDb.LookOf(v);
            Assert.Equal(look.Key(), VillagerDb.LookOf(v).Key()); // the same every time
            all++;
            if (stage == LifeStage.Old) old++;
            if (VillagerDb.IsWoman(v)) women++;
            Assert.Equal(seed % 2 == 0, VillagerDb.IsWoman(v));
            if (seed % 2 == 0) Assert.Equal(1, look.Body);
            else
            {
                Assert.False(ClothingDb.Get(look.Top)?.Style is ClothingDb.Dress or ClothingDb.Bodice, look.Top);
                Assert.False(ClothingDb.Get(look.Bottom)?.Style is ClothingDb.Skirt or ClothingDb.LongSkirt, look.Bottom);
            }
            if (stage == LifeStage.Old) Assert.Contains(look.HairColor, new[] { 6, 13, 11 });
            else Assert.NotEqual(6, look.HairColor);
        }
        Assert.Equal(200, women);
        Assert.InRange(old, all / 10, all * 3 / 10);
        Assert.Equal(LifeStage.Old, VillagerDb.StageOf(new Villager { Name = "Wim", LookSeed = 1, Role = VillagerRole.Elder }));
    }

    [Fact]
    public void Every_name_in_the_valley_is_a_womans_or_a_mans()
    {
        // Both kinds live in every valley, and nobody's name is a mystery: the women's names are all in use.
        var names = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
            foreach (var v in GameState.NewGame(seed).Villagers) names.Add(v.Name);
        Assert.Contains(names, VillagerDb.IsWomansName);
        Assert.Contains(names, n => !VillagerDb.IsWomansName(n));
        Assert.InRange(names.Count(VillagerDb.IsWomansName), names.Count / 3, names.Count * 2 / 3);
    }

    [Fact]
    public void A_shopkeeper_only_wants_what_they_buy()
    {
        var s = GameState.NewGame(3);
        var smith = s.Villagers.First(v => v.Role == VillagerRole.Smith);
        var baker = s.Villagers.First(v => v.Role == VillagerRole.Baker);
        s.Inventory.Clear();
        Assert.Empty(VillagerDb.WouldBuy(smith, s.Inventory));
        s.Inventory.Add("egg", 2);
        Assert.Empty(VillagerDb.WouldBuy(smith, s.Inventory));
        Assert.Equal("egg", Assert.Single(VillagerDb.WouldBuy(baker, s.Inventory)).Id);
        s.Inventory.Add("copper_ore", 3);
        Assert.Equal("copper_ore", Assert.Single(VillagerDb.WouldBuy(smith, s.Inventory)).Id);
    }
}

static class LookKey
{
    /// <summary>Everything about a look in one string, to compare two of them.</summary>
    public static string Key(this Appearance a) => System.Text.Json.JsonSerializer.Serialize(a);
}
