using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class MinstrelTests
{
    static readonly List<GameEvent> Ev = new();
    static GameState Fresh() => GameState.NewGame(1234);

    [Fact]
    public void There_are_more_than_ten_of_each_and_all_of_them_are_things()
    {
        Assert.True(Minstrel.Instruments.Length >= 10);
        Assert.True(Minstrel.Horns.Length >= 10);
        Assert.Equal(Minstrel.Horns.Length, Minstrel.Horns.Select(h => h.Name).Distinct().Count());
        foreach (string id in Minstrel.Instruments.Select(i => i.Id).Concat(Minstrel.Horns.Select(h => h.Id))) Assert.True(ItemDb.Exists(id), id);
        Assert.Equal(Minstrel.Instruments.Length, Minstrel.Instruments.Select(i => i.Voice).Distinct().Count());
        Assert.All(Minstrel.Instruments, i => Assert.Same(i, Minstrel.Of(i.Id)));
    }

    [Fact]
    public void Every_song_fills_its_bars_and_has_a_chord_to_each()
    {
        foreach (var s in Minstrel.Songs)
        {
            var bars = s.Tune.Split('/').Select(b => b.Split(' ', StringSplitOptions.RemoveEmptyEntries).Sum(n => int.Parse(n.Split(':')[1]))).ToList();
            Assert.True(bars.Distinct().Count() == 1, $"{s.Name}: {string.Join(",", bars)}");
            Assert.Equal(s.BarLength, bars[0]);
            Assert.Contains(s.BarLength, new[] { 6, 8 });
            Assert.Equal(s.Bars, s.ChordKeys.Length);
            Assert.All(s.Notes, n => Assert.InRange(n.Key, 1, Minstrel.Keys));
            Assert.InRange(s.Seconds, 8, 20);
            Assert.InRange(s.Opens, 5, 8);
        }
    }

    [Fact]
    public void No_song_begins_inside_the_beginning_of_another()
    {
        foreach (var a in Minstrel.Songs)
            foreach (var b in Minstrel.Songs)
            {
                if (a == b) continue;
                string x = string.Join(",", a.Opening) + ",", y = "," + string.Join(",", b.Opening) + ",";
                Assert.False(y.Contains("," + x), $"{a.Name} is hidden in {b.Name}");
            }
        var keys = new List<int> { 4, 4 };
        foreach (var s in Minstrel.Songs)
        {
            foreach (int k in s.Opening[..^1]) { keys.Add(k); Assert.NotSame(s, Minstrel.Begun(keys)); }
            keys.Add(s.Opening[^1]);
            Assert.Same(s, Minstrel.Begun(keys));
        }
    }

    [Fact]
    public void Friends_teach_a_song_once_they_like_you_and_there_is_something_to_play()
    {
        var s = Fresh();
        foreach (var song in Minstrel.Songs.Where(x => x.Teacher.Length > 0))
        {
            var who = s.Somebody(song.Teacher);
            Assert.True(who != null, song.Teacher);
            Assert.True(song.Taught.Length >= 2);
            who!.Friendship = 0;
            Assert.Null(Minstrel.Teaches(s, song.Teacher));
        }
        var hanne = s.Somebody("hanne")!;
        while (hanne.Hearts < 2) s.Befriend(hanne, 20);
        Assert.Null(Minstrel.Teaches(s, "hanne"));
        s.Inventory.Add("bard_lute", 1);
        var rooster = Minstrel.Teaches(s, "hanne");
        Assert.Equal("rooster", rooster?.Id);
        Assert.False(Minstrel.Knows(s, rooster!));
        Minstrel.Learn(s, rooster!);
        Assert.True(Minstrel.Knows(s, rooster!));
        Assert.Null(Minstrel.Teaches(s, "hanne"));
        Assert.True(Minstrel.Knows(s, Minstrel.SongOf("nobody")!));
    }

    [Fact]
    public void A_song_does_its_work_once_a_day()
    {
        var s = Fresh();
        var song = Minstrel.SongOf("rooster")!;
        s.Energy = 10;
        Assert.True(s.Perform(song, 0, 0, Array.Empty<Villager>(), Ev));
        Assert.Equal(10 + GameState.SongEnergy, s.Energy, 1);
        s.Energy = 10;
        Assert.False(s.SongFresh(song));
        Assert.False(s.Perform(song, 0, 0, Array.Empty<Villager>(), Ev));
        Assert.Equal(10, s.Energy, 1);
        s.Clock.Day++;
        Assert.True(s.SongFresh(song));
        Assert.Equal(2, s.Counter(Achievements.Songs));
    }

    [Theory]
    [InlineData("hammer")]
    [InlineData("ground")]
    [InlineData("thursday")]
    [InlineData("marsh")]
    public void Four_songs_stay_in_the_ears(string id)
    {
        var s = Fresh();
        var song = Minstrel.SongOf(id)!;
        int before = s.Brews.Count;
        s.Mana = 0;
        Assert.True(s.Perform(song, 0, 0, Array.Empty<Villager>(), Ev));
        Assert.Equal(before + 1, s.Brews.Count);
        Assert.True(ItemDb.Exists(GameState.HumOf(song)!.Id));
        if (id == "marsh") Assert.Equal(s.MaxMana, s.Mana);
    }

    [Fact]
    public void Plants_grow_a_day_and_dry_beds_are_watered()
    {
        var s = Fresh();
        var w = s.Outdoors;
        int x = w.Farm.X + w.Farm.W / 2, y = w.Farm.Y + w.Farm.H / 2;
        for (int i = 0; i < 4; i++)
        {
            w.ObjectAt(x + i, y) = default;
            w.SetGround(x + i, y, Ground.Tilled);
            w.Watered[w.Idx(x + i, y)] = false;
            w.Crops[w.Idx(x + i, y)] = new Crop("radish");
        }
        int Days() => Enumerable.Range(0, 4).Sum(i => w.CropAt(x + i, y)!.Stage * 10 + w.CropAt(x + i, y)!.DaysInStage);
        int was = Days();
        Assert.True(s.Perform(Minstrel.SongOf("grow")!, x, y, Array.Empty<Villager>(), Ev));
        Assert.True(Days() > was);
        Assert.True(s.Perform(Minstrel.SongOf("rain")!, x, y, Array.Empty<Villager>(), Ev));
        Assert.All(Enumerable.Range(0, 4), i => Assert.True(w.Watered[w.Idx(x + i, y)]));
    }

    [Fact]
    public void Horns_are_found_until_there_are_none_left()
    {
        var s = Fresh();
        var seen = new HashSet<string>();
        while (Minstrel.NextHorn(s, new Random(seen.Count)) is { } horn)
        {
            Assert.True(seen.Add(horn.Id));
            s.FoundHorn(horn.Id);
            s.FoundHorn(horn.Id);
            s.HornBlown(horn.Id);
            s.HornBlown(horn.Id);
        }
        Assert.Equal(Minstrel.Horns.Length, seen.Count);
        Assert.Equal(Minstrel.Horns.Length, s.Counter(Achievements.HornsFound));
        Assert.Equal(Minstrel.Horns.Length, s.Counter(Achievements.HornsBlown));
    }
}
