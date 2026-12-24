using System.Text.RegularExpressions;

namespace Highmeadow.Core.Tests;

public class GuideTests
{
    [Fact]
    public void EveryChapterIsWholeAndSortedIntoItsPart()
    {
        Assert.Equal(Guide.All.Count, Guide.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(Guide.All.Count, Guide.All.Select(p => p.Name).Distinct().Count());
        // (A part's chapters stand together: its name comes up once in the list.)
        var parts = new List<string>();
        foreach (var p in Guide.All) if (parts.LastOrDefault() != p.Part) parts.Add(p.Part);
        Assert.Equal(parts.Count, parts.Distinct().Count());
        foreach (var p in Guide.All)
        {
            Assert.NotEmpty(p.Lines);
            foreach (var l in p.Lines)
            {
                if (l.Kind is GuideKind.Girls or GuideKind.Bosses) continue;
                string words = Guide.Words(l.Text); // (throws if a thing in curly brackets doesn't exist)
                Assert.DoesNotContain("{", words);
                Assert.DoesNotContain("  ", words);
                Assert.True(words.Length is > 5 and < 300, $"{p.Id}: {words}");
                if (l.Kind != GuideKind.Head) Assert.Matches(new Regex("[.!?:)\"]$"), words);
            }
        }
    }

    [Fact]
    public void EveryBossIsInTheGuideOnceWithHowToBeatIt()
    {
        var ruins = Guide.Bosses("ruins").ToList();
        var called = Guide.Bosses("called").ToList();
        Assert.Equal(Bestiary.All.Count(b => b.Boss), ruins.Count + called.Count);
        Assert.Equal(Summons.All.Length, called.Count);
        Assert.All(ruins.Concat(called), b => Assert.True(b.Fight.Length > 60, b.Name));
    }

    [Fact]
    public void EverythingThatMattersToHerIsExplained()
    {
        var s = GameState.NewGame(5);
        var four = s.Everybody.Where(v => Courting.Of(v) != null).ToList();
        Assert.Equal(4, four.Count);
        foreach (var v in four)
        {
            foreach (var step in Courting.Of(v)!.Steps) Assert.True(Courting.How(v.Folk!, step.Id).Length > 10, $"{v.Folk}: {step.Id}");
            Assert.NotEmpty(Courting.Favourites(v.Folk!));
        }
    }

    [Fact]
    public void WhatToDoNextFollowsHowItGoes()
    {
        var s = GameState.NewGame(5);
        var v = s.Everybody.First(o => o.Folk == "hanne");
        Assert.StartsWith("Go and say hello", Courting.Next(s, v));
        s.Bump("met:v" + v.Id);
        Assert.Contains(Courting.Of(v)!.Steps[0].Text, Courting.Next(s, v));
        Courting.Begin(s, v);
        Assert.StartsWith("You're together", Courting.Next(s, v));
    }

    [Theory]
    [InlineData("torch", 3, "three torches")]
    [InlineData("quartz", 2, "two quartz")]
    [InlineData("topaz", 2, "two topazes")]
    [InlineData("game_meat", 2, "two pieces of small game")]
    [InlineData("tomato", 4, "four tomatoes")]
    [InlineData("copper_ore", 3, "three copper ore")]
    [InlineData("crystal", 1, "one crystal")]
    public void What_goes_into_a_thing_is_counted_as_people_do(string item, int count, string said) => Assert.Equal(said, Hearsay.Needs(new[] { (item, count) }));

    [Fact]
    public void Every_chapter_has_a_picture()
    {
        foreach (var page in Guide.All.Where(p => p.Icon is not ("journey_book" or "quest_letter"))) Assert.True(ItemDb.All.Any(d => d.Id == page.Icon), page.Id + ": " + page.Icon);
    }
}
