namespace Highmeadow.Core;

/// <summary>What the songs of the valley do when they're played to the end (see <see cref="Minstrel.Songs"/>).</summary>
public sealed partial class GameState
{
    /// <summary>How far a song's rain falls, and how far its plants listen, in tiles.</summary>
    const int SongRain = 7, SongRows = 6, SongPlants = 9;
    public const int SongEnergy = 60;

    static readonly Dictionary<string, PotionDef> InTheEars = new()
    {
        ["hammer"] = new("hand_drum", new[] { (Boost.MeleeDamage, 3f) }, 360, "The Hammer Song: hit harder for six hours."),
        ["ground"] = new("trumpet", new[] { (Boost.Armor, 0.15f) }, 360, "Stand Your Ground: blows hurt less for six hours."),
        ["thursday"] = new("bard_lute", new[] { (Boost.MoveSpeed, 0.12f) }, 360, "Leaving on Thursday: quicker on your feet for six hours."),
        ["marsh"] = new("panpipes", new[] { (Boost.SpellPower, 2f) }, 360, "What the Marsh Hums: stronger spells for six hours."),
    };

    /// <summary>What a song leaves in the ears for a while, or null.</summary>
    public static PotionDef? HumOf(Song song) => InTheEars.GetValueOrDefault(song.Id);

    /// <summary>The songs that only do what they do once a day. (All of them can be played as often as anybody likes.)</summary>
    static bool OnceADay(Song song) => song.Id is not ("nobody" or "home" or "lullaby");

    public bool SongFresh(Song song) => !OnceADay(song) || Counter("sung:" + song.Id) != Clock.TotalDays + 1;

    /// <summary>
    /// A song has been played to its end, here, and these people heard it. Going home and sending monsters to sleep is up to
    /// the scene. Returns whether it did anything (else today's has been played, or there was nothing for it to do).
    /// </summary>
    public bool Perform(Song song, int x, int y, IReadOnlyList<Villager> listeners, List<GameEvent> ev)
    {
        if (Counter("played:" + song.Id) == 0) Bump("played:" + song.Id);
        Bump(Achievements.Songs);
        Signal("song", 1, song.Id);
        if (!SongFresh(song)) return false;
        string? said = null;
        switch (song.Id)
        {
            case "rooster":
                if (Energy >= MaxEnergy) return false;
                Energy = Math.Min(MaxEnergy, Energy + SongEnergy);
                said = "Wide awake! As if you'd had a nap.";
                break;
            case "rain":
                int wet = World.IsInterior ? 0 : RainOn(x, y, SongRain, ev);
                if (wet == 0) return false;
                said = $"Drops, out of nowhere: {wet} bed{(wet == 1 ? " is" : "s are")} watered.";
                break;
            case "comeby":
                int stroked = 0;
                foreach (var a in Animals.Where(a => !a.PettedToday))
                {
                    a.PettedToday = true;
                    a.Hearts = Math.Min(10, a.Hearts + 1);
                    stroked++;
                }
                if (stroked == 0) return false;
                said = stroked == 1 ? $"{Animals[0].Name} has heard you, and is very pleased." : $"All {stroked} of your animals have heard you, and are very pleased.";
                break;
            case "eleven":
                var heard = listeners.Where(v => !v.Passing && v.Bond.Hurt == 0).ToList();
                if (heard.Count == 0) return false;
                foreach (var v in heard) Befriend(v, 3);
                said = heard.Count == 1 ? $"{heard[0].Name} knows it, too, and hums along." : $"{heard.Count} people know it, too, and hum along.";
                break;
            case "grow":
                int grown = GrowBySong(x, y, ev);
                if (grown == 0) return false;
                said = $"Up they come! {grown} plant{(grown == 1 ? " has" : "s have")} grown a day.";
                break;
            default:
                if (HumOf(song) is not { } hum) return song.Id != "nobody";
                if (song.Id == "marsh") Mana = MaxMana;
                Brewing(hum);
                said = hum.Effect;
                break;
        }
        Counters["sung:" + song.Id] = Clock.TotalDays + 1;
        ev.Add(new(Fx.Twinkle, x, y, said));
        return true;
    }

    int GrowBySong(int x, int y, List<GameEvent> ev)
    {
        if (World.IsInterior) return 0;
        var near = new List<(int Far, int X, int Y)>();
        for (int cy = y - SongRows; cy <= y + SongRows; cy++)
            for (int cx = x - SongRows; cx <= x + SongRows; cx++)
                if (World.InBounds(cx, cy) && World.CropAt(cx, cy) is { Dead: false, IsMature: false }) near.Add(((cx - x) * (cx - x) + (cy - y) * (cy - y), cx, cy));
        foreach (var (_, cx, cy) in near.OrderBy(n => n.Far).Take(SongPlants))
        {
            World.CropAt(cx, cy)!.Grow();
            ev.Add(new(Fx.Bloom, cx, cy));
        }
        return Math.Min(near.Count, SongPlants);
    }

    /// <summary>The last time a horn was found: chests and bosses give one the farmer hasn't had yet, for as long as there are any.</summary>
    void MaybeHorn(double chance, List<GameEvent> ev, bool sure = false)
    {
        if (Minstrel.NextHorn(this, Rng) is not { } horn || !sure && Rng.NextDouble() >= chance) return;
        if (Inventory.Add(horn.Id, 1) > 0) return;
        FoundHorn(horn.Id);
        ev.Add(new(Fx.Twinkle, 0, 0, $"And an old horn: {horn.Name}. Blow it with C!", horn.Id, 1));
    }

    /// <summary>A horn is the farmer's now, however they came by it: it isn't found a second time.</summary>
    public void FoundHorn(string id)
    {
        if (!Minstrel.IsHorn(id) || Counter("found:" + id) > 0) return;
        Bump("found:" + id);
        Bump(Achievements.HornsFound);
    }

    /// <summary>A horn has been blown.</summary>
    public void HornBlown(string id)
    {
        FoundHorn(id);
        Signal("horn", 1, id);
        if (Counter("blown:" + id) == 0) { Bump("blown:" + id); Bump(Achievements.HornsBlown); }
    }

    /// <summary>A note was played on something; the first on each instrument counts.</summary>
    public void NotePlayed(string instrument)
    {
        if (Counter("played:" + instrument) == 0) { Bump("played:" + instrument); Bump(Achievements.InstrumentsPlayed); }
    }
}
