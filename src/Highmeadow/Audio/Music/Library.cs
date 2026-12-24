using Highmeadow.Core;

namespace Highmeadow.Audio.Music;

public enum Style { Acoustic, Orchestral, Chiptune, Lofi, Dark, Calm }

/// <summary>Which styles the player wants to hear (the Settings menu's "Music style").</summary>
public enum StylePick { Mixed, Acoustic, Orchestral, Chiptune, Lofi, Dark, Calm }

/// <summary>When and where a track suits best.</summary>
[Flags]
public enum Moods
{
    None = 0,
    Morning = 1, Day = 2, Evening = 4, Night = 8,
    Spring = 16, Summer = 32, Fall = 64, Winter = 128,
    Rain = 256, Snow = 512, Indoors = 1024, Title = 2048,
    /// <summary>Only for the halls under old stone; and if it says so, only for castles, or only for crypts.</summary>
    Dungeon = 4096, Castle = 8192, Crypt = 16384,
    /// <summary>Only for being out with somebody (see <see cref="Outings"/>).</summary>
    Company = 32768,
}

/// <summary>
/// One piece of music, described the way a composer would sketch it: key, tempo, metre, the
/// chords of its A and B sections (eight bars each, as Roman numerals), who plays the tune in
/// each, how the band accompanies, and the moods it suits. The <see cref="Composer"/> writes the
/// actual notes; the same description always gives the same piece.
/// </summary>
/// <param name="Options">Extras as "name:value" words: counter, pad, sparkle, swing, accb (accompaniment in B), keys (accompaniment instrument).</param>
public sealed record TrackSpec(
    string Name, Style Style, string Key, Mode Mode, int Bpm, int Meter,
    string ProgA, string ProgB, string Lead, string LeadB, string Accomp, string Bass, string Groove,
    Moods Moods, string Options = "", int Seed = 0)
{
    public static int TonicOf(string key) => key switch
    {
        "C" => 0, "C#" or "Db" => 1, "D" => 2, "D#" or "Eb" => 3, "E" => 4, "F" => 5,
        "F#" or "Gb" => 6, "G" => 7, "G#" or "Ab" => 8, "A" => 9, "A#" or "Bb" => 10, "B" => 11,
        _ => throw new FormatException("Unknown key: " + key),
    };

    public static Dictionary<string, string> ParseOptions(string text)
    {
        var d = new Dictionary<string, string>();
        foreach (var w in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int c = w.IndexOf(':');
            if (c > 0) d[w[..c]] = w[(c + 1)..];
        }
        return d;
    }

    public string StyleName => Style switch
    {
        Style.Orchestral => "orchestral",
        Style.Chiptune => "chiptune",
        Style.Lofi => "lo-fi",
        Style.Dark => "dark fantasy",
        Style.Calm => "calm piano",
        _ => "acoustic",
    };
}

/// <summary>What the game is doing, for choosing music that fits.</summary>
public sealed record MusicContext(bool Title, float Hour, Season Season, bool Rain, bool Snow, bool Indoors, bool Dungeon = false, bool Crypt = false)
{
    /// <summary>A castle's gate or a crypt's steps close by: its music is made ready, so that it's there when the farmer goes in.</summary>
    public MusicContext? Ahead { get; init; }

    /// <summary>Where the farmer is: "home", "shop", "village", "farm", "woods", "water", "high", "flowers" or "meadow".</summary>
    public string Place { get; init; } = "meadow";
    /// <summary>Who they're out with, if it's one of the four; and the outing the two are on.</summary>
    public string? With { get; init; }
    public string? Trip { get; init; }

    /// <summary>What's going on, in a word: when that changes, so does the music. Company comes before the weather, and the weather before the place.</summary>
    public string Setting => Title ? "title" : Trip != null ? "trip:" + Trip : With != null ? $"with:{With}:{(Indoors ? "in" : Slot is Moods.Night or Moods.Evening ? "dark" : "day")}"
        : Rain ? "rain" : Snow ? "snow" : $"{Slot}:{Place}";
    /// <summary>It's something the music follows at once: company, or rain. (A walk from a wood into a meadow can wait a little.)</summary>
    public bool Pressing => Trip != null || With != null || Rain;

    public Moods Slot => Title ? Moods.Title
        : Hour >= 5 && Hour < 10 ? Moods.Morning
        : Hour >= 10 && Hour < 17 ? Moods.Day
        : Hour >= 17 && Hour < 20.5f ? Moods.Evening
        : Moods.Night;

    public Moods SeasonMood => Season switch
    {
        Season.Spring => Moods.Spring,
        Season.Summer => Moods.Summer,
        Season.Fall => Moods.Fall,
        _ => Moods.Winter,
    };
}

/// <summary>Every track in the game, and the disc jockey that picks the next one.</summary>
public static class Library
{
    const Mode Maj = Mode.Major, Min = Mode.Minor, Dor = Mode.Dorian, Mix = Mode.Mixolydian, Lyd = Mode.Lydian, Hm = Mode.HarmonicMinor, Phr = Mode.Phrygian;
    const Style Ac = Style.Acoustic, Or = Style.Orchestral, Ch = Style.Chiptune, Lo = Style.Lofi, Dk = Style.Dark, Ca = Style.Calm;
    const Moods Mo = Moods.Morning, Dy = Moods.Day, Ev = Moods.Evening, Ni = Moods.Night, Sp = Moods.Spring, Su = Moods.Summer,
        Fa = Moods.Fall, Wi = Moods.Winter, Ra = Moods.Rain, Sn = Moods.Snow, In = Moods.Indoors, Ti = Moods.Title;

    public static readonly TrackSpec[] Tracks =
    {
        // ── Cozy acoustic: guitars, fiddles, flutes and accordion ──
        new("Morning in Highmeadow", Ac, "D", Maj, 100, 4, "I vi IV V I vi ii,V I", "IV V iii vi ii V I V", "flute", "fiddle", "fingerpick", "upright", "shaker", Mo | Sp | Su | Ti),
        new("Dew on the Fence Posts", Ac, "G", Maj, 92, 4, "I IV I V I IV V I", "vi IV I V vi IV ii V", "whistle", "clarinet", "fingerpick", "folk", "folk", Mo | Sp),
        new("The Turnip Waltz", Ac, "F", Maj, 100, 3, "I IV V V I IV V I", "IV I V I IV I ii V", "accordion", "fiddle", "waltz", "waltzbass", "waltz", Dy | Su | Fa),
        new("Market Day", Ac, "G", Maj, 122, 4, "I V IV V I V IV,V I", "IV I IV V IV I ii V", "fiddle", "accordion", "strum", "folk", "tamb", Dy | Su | Fa),
        new("Kettle On", Ac, "C", Maj, 84, 4, "Imaj7 vi7 ii7 V7 Imaj7 vi7 ii7,V7 Imaj7", "IVmaj7 iii7 ii7 Imaj7 IVmaj7 iii7 ii7 V7", "clarinet", "flute", "pianoflow", "upright", "brush", In | Ev | Ra | Wi, "swing:0.6 counter:none"),
        new("Rain on the Barn Roof", Ac, "A", Min, 76, 4, "i bVI bIII bVII i bVI iv bVII", "bVI bVII i i bVI bVII iv bVII", "softpiano", "cello", "fingerpick", "upright", "none", Ra | In | Fa),
        new("Apple Picking", Ac, "E", Maj, 108, 4, "I iii IV V I iii IV,V I", "vi IV I V vi IV V V", "mandolin", "whistle", "strum", "folk", "tamb", Dy | Fa),
        new("Hearth and Harvest Moon", Ac, "E", Dor, 88, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "fiddle", "flute", "fingerpick", "upright", "frame", Ev | Fa),
        new("Wildflower Lane", Ac, "F", Maj, 104, 4, "I iii IV V vi IV ii,V I", "IV V iii vi ii V IV V", "ocarina", "mandolin", "fingerpick", "folk", "shaker", Sp | Dy, "sparkle:glock"),
        new("Sunday at the Mill", Ac, "Bb", Maj, 92, 3, "I IV V V vi IV V I", "IV IV I I ii ii V V", "clarinet", "accordion", "waltz", "waltzbass", "waltz", Dy | Su | In),
        new("Firefly Meadow", Ac, "G", Maj, 80, 4, "I IV vi V I IV V I", "IV vi IV V IV vi ii V", "flute", "ocarina", "fingerpick", "upright", "none", Ev | Su, "sparkle:celesta"),
        new("Snow on the Chimney", Ac, "C", Maj, 90, 3, "I vi IV V I vi V I", "IV I IV V vi iii IV V", "flute", "celesta", "pianoarp", "upright", "brush", Wi | Sn | In, "sparkle:glock"),
        new("Old Road to the Hills", Ac, "D", Mix, 112, 4, "I bVII IV I I bVII IV,bVII I", "IV I bVII I IV I v bVII", "fiddle", "whistle", "strum", "folk", "folk", Dy | Su | Fa),
        new("Goodnight, Little Farm", Ac, "F", Maj, 68, 4, "I IV I V I IV V I", "vi iii IV I ii I/3 IV V", "musicbox", "cello", "harp", "upright", "none", Ni | In, "counter:none"),

        // ── Orchestral fantasy: strings, woodwinds, horns, harp and timpani ──
        new("The Valley Wakes", Or, "D", Maj, 84, 4, "I iii IV V vi IV V I", "vi IV I V vi IV bVII V", "flute", "violins", "harp", "cello", "orch", Mo | Sp | Ti),
        new("Old Stones Remember", Or, "D", Hm, 72, 4, "i bVI bVII V i bVI iv,V i", "bIII bVII bVI bVII iv i V V", "oboe", "violins", "strings", "cello", "orch", Ev | Fa | Ni),
        new("Starlit Meadow", Or, "Eb", Maj, 66, 4, "I IV vi V I IV V I", "vi iii IV I ii vi IV V", "violins", "horn", "harp", "cello", "orch", Ni | Su, "pad:oochoir"),
        new("Over the Ridge", Or, "C", Maj, 116, 4, "I bVII IV V I bVII IV,V I", "vi IV I V vi IV II V", "horn", "violins", "pizz", "pizzbass", "march", Dy | Su | Ti),
        new("Guardian of the Grove", Or, "E", Hm, 92, 4, "i bVI bIII V i bVI iv,V i", "iv i bVI V iv i bVI V", "cello", "horn", "pizz", "cello", "orch", Ev | Ni | Fa, "pad:choir"),
        new("The Willow Pond", Or, "F", Maj, 76, 4, "I iii IV V I iii IV,V I", "IV V iii vi ii V I V", "flute", "clarinet", "harp", "cello", "none", Sp | Su | Ra | Dy),
        new("Lanterns Along the River", Or, "Ab", Maj, 84, 3, "I vi IV V I vi V I", "IV V iii vi IV V ii V", "violins", "oboe", "harp", "cello", "none", Ev | Su | Fa),
        new("The Harvest Festival", Or, "G", Maj, 126, 4, "I V IV V I V IV,V I", "IV V vi iii IV V ii V", "violins", "flute", "pizz", "pizzbass", "march", Fa | Dy, "sparkle:glock"),
        new("First Snowfall", Or, "A", Hm, 70, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "celesta", "violins", "strings", "cello", "none", Wi | Sn | Ni | In, "pad:oochoir sparkle:glock"),
        new("Ruins at Dusk", Or, "B", Min, 80, 4, "i bVII bVI bVII i bVII bVI,bVII i", "iv bVII bIII bVI iv i bVI bVII", "horn", "cello", "strings", "cello", "orch", Ev | Fa),
        new("The Shepherd's Hymn", Or, "G", Maj, 76, 3, "I IV I V I IV V I", "vi iii IV I IV I ii V", "oboe", "flute", "harp", "cello", "none", Mo | Sp, "pad:choir"),
        new("Clouds Above the Tower", Or, "F", Lyd, 88, 4, "I II vi IV I II IV,V I", "IV V iii vi IV II V V", "flute", "violins", "harp", "cello", "orch", Dy | Ti | Su),
        new("A Long Way Home", Or, "D", Maj, 96, 4, "I V vi V IV I ii,V I", "vi IV I V vi IV ii V", "violins", "horn", "pianoflow", "cello", "orch", Ev | Ti),
        new("Night Watch", Or, "C", Hm, 64, 4, "i iv V i bVI iv V i", "bVI bIII iv i bVI iv V V", "cello", "oboe", "strings", "cello", "none", Ni, "pad:oochoir"),

        // ── Chiptune: two pulse channels, a triangle and a noise channel ──
        new("Pixel Sprouts", Ch, "C", Maj, 132, 4, "I V vi IV I V IV,V I", "IV V iii vi IV V ii V", "pulse25", "pulse50", "chiparp", "chip", "chip", Dy | Sp),
        new("Slime Bounce", Ch, "F", Maj, 140, 4, "I vi IV V I vi IV,V I", "IV V vi I IV V ii V", "pulse50", "pulse25", "chipchords", "chipdrive", "chipfast", Dy | Su),
        new("Snowball Fight", Ch, "D", Maj, 150, 4, "I IV vi V I IV V I", "vi IV V I vi IV ii V", "pulse25scoop", "trilead", "chiparp", "chip", "chipfast", Wi | Sn | Dy),
        new("Mine Cart Rush", Ch, "A", Min, 156, 4, "i bVI bVII i i bVI bVII i", "iv bVII bIII bVI iv bVII v v", "pulse25", "pulse12", "chiparp", "chipdrive", "chipfast", Dy | Fa),
        new("Moonlit Arcade", Ch, "E", Min, 108, 4, "i bVI bIII bVII i bVI bVII i", "bVI bVII i i bVI bVII iv iv", "pulse12", "trilead", "chiparp", "chip", "chiphalf", Ni),
        new("Turnip Tycoon", Ch, "G", Maj, 124, 4, "I vi ii V I vi ii,V I", "IV iii ii I IV iii ii V", "pulse50", "pulse25", "chipchords", "chip", "chip", Dy | In, "swing:0.6"),
        new("Fishing at Noon", Ch, "Bb", Maj, 104, 4, "I IV I V I IV V I", "IV I vi V IV I ii V", "trilead", "pulse25", "chiparp", "chip", "chiphalf", Su | Dy),
        new("Crystal Caverns", Ch, "D", Dor, 116, 4, "i IV bVII i i IV bVII i", "bIII IV i bVII bIII IV v v", "pulse12", "pulse25", "chiparp", "chipdrive", "chip", Ni | Fa),
        new("Harvest Rush", Ch, "E", Maj, 144, 4, "I V IV V I V IV,V I", "vi IV I V vi IV ii V", "pulse25", "pulse50", "chipchords", "chipdrive", "chipfast", Fa | Dy),
        new("Bedtime Bleeps", Ch, "F", Maj, 86, 4, "I vi IV V I vi IV,V I", "IV iii vi I IV iii ii V", "pulse12", "trilead", "chiparp", "chip", "none", Ni | In),
        new("Rainy Day Cartridge", Ch, "A", Min, 96, 4, "i iv bVII bIII bVI iv bVII i", "bVI bVII i i bVI bVII iv iv", "pulse25", "pulse12", "chiparp", "chip", "chiphalf", Ra | In),
        new("Sky Island", Ch, "Eb", Lyd, 128, 4, "I II vi IV I II IV,V I", "IV V iii vi IV II V V", "pulse25scoop", "pulse50", "chiparp", "chipdrive", "chip", Ti | Dy | Su),
        new("Festival of Lights", Ch, "G", Maj, 132, 3, "I V V I I IV V I", "IV I V I IV I ii V", "pulse50", "pulse25", "chipchords", "chip", "chip", Ev | Fa | Wi),
        new("Pocket Dragon", Ch, "B", Hm, 138, 4, "i bVI iv V i bVI V i", "bVI bIII iv V bVI bIII V V", "pulse25", "pulse50", "chiparp", "chipdrive", "chipfast", Ti | Dy),

        // ── Lo-fi: dusty keys, soft beats, tape wobble and vinyl crackle ──
        new("Slow Morning Tea", Lo, "F", Maj, 78, 4, "Imaj7 vi7 ii7 V7 Imaj7 vi7 ii7,V7 Imaj7", "IVmaj7 iii7 vi7 Imaj7 IVmaj7 iii7 ii7 V7sus4", "vibes", "softlead", "lofikeys", "sub", "lazy", Mo | In),
        new("Rainy Window", Lo, "A", Min, 72, 4, "i9 iv9 bVIImaj7 bIIImaj7 i9 iv9 bVImaj7 v7", "bVImaj7 bVII9 i9 i9 bVImaj7 bVII9 iv9 v7", "epiano", "kalimba", "lofipad", "sub", "boombap", Ra | In | Ni),
        new("Moss and Vinyl", Lo, "D", Dor, 82, 4, "i9 IV9 i9 IV9 bIIImaj7 IV9 v7 i9", "bVIImaj7 IV9 bIIImaj7 IV9 bVIImaj7 IV9 v7 IV9", "lofiguitar", "vibes", "lofikeys", "lofiupright", "lazy", Dy | Fa),
        new("Late Night Sketches", Lo, "E", Min, 70, 4, "i7 bVImaj7 bIIImaj7 bVII7 i7 bVImaj7 iv7 i7", "iv7 bVII7 bIIImaj7 bVImaj7 iv7 bVII7 bIIImaj7 v7", "musicbox", "softlead", "lofipad", "sub", "lazy", Ni),
        new("Cozy Quilt", Lo, "Ab", Maj, 74, 4, "IVmaj7 V7 iii7 vi7 IVmaj7 V7 Imaj7 Imaj7", "ii7 V7 Imaj7 vi7 ii7 V7 iii7 V7", "epiano", "vibes", "lofikeys", "sub", "boombap", In | Wi | Ev),
        new("Garden Notes", Lo, "G", Maj, 84, 4, "Imaj7 IVmaj7 Imaj7 IVmaj7 vi7 ii7 V7 Imaj7", "IVmaj7 V7 iii7 vi7 IVmaj7 V7 ii7 V7", "kalimba", "softlead", "lofiguitar", "lofiupright", "lazy", Sp | Dy | Mo),
        new("Puddles", Lo, "C", Min, 76, 4, "i9 iv9 i9 iv9 bVImaj7 bVII7 i9 i9", "bVImaj7 bIIImaj7 iv9 bVII7 bVImaj7 bIIImaj7 iv9 v7", "vibes", "epiano", "lofikeys", "sub", "boombap", Ra),
        new("Lazy River", Lo, "D", Maj, 80, 4, "Imaj7 iii7 IVmaj7 V7 Imaj7 iii7 ii7,V7 Imaj7", "vi7 ii7 V7 Imaj7 vi7 ii7 IVmaj7 V7", "lofiguitar", "kalimba", "lofikeys", "lofiupright", "lazy", Su | Dy),
        new("Lantern Light Study", Lo, "Bb", Maj, 72, 4, "ii7 V7 Imaj7 vi7 ii7 V7 Imaj7 Imaj7", "IVmaj7 iii7 ii7 Imaj7 IVmaj7 iii7 vi7 V7", "epiano", "softlead", "lofipad", "sub", "lazy", Ev | In),
        new("Falling Leaves", Lo, "F", Min, 78, 4, "i7 iv7 bVII7 bIIImaj7 bVImaj7 iv7 v7 i7", "bVImaj7 bVII7 bIIImaj7 bVImaj7 iv7 bVII7 v7 v7", "softlead", "vibes", "lofikeys", "sub", "boombap", Fa | Ev),
        new("Frosty Window", Lo, "Eb", Maj, 70, 4, "Imaj9 vi9 IVmaj9 V9 Imaj9 vi9 IVmaj9,V9 Imaj9", "IVmaj9 iii7 vi9 Imaj9 IVmaj9 iii7 ii9 V9", "musicbox", "epiano", "lofipad", "sub", "lazy", Wi | Sn | In),
        new("Sleepy Sprouts", Lo, "C", Maj, 68, 4, "Imaj7 vi7 IVmaj7 V7sus4 Imaj7 vi7 IVmaj7,V7 Imaj7", "IVmaj7 Imaj7 IVmaj7 Imaj7 ii7 iii7 IVmaj7 V7sus4", "kalimba", "musicbox", "lofipad", "sub", "none", Ni | In),
        new("Barn Cat Nap", Lo, "A", Maj, 80, 4, "Imaj7 IVmaj7 iii7 vi7 ii7 V7 Imaj7 Imaj7", "IVmaj7 V7 iii7 vi7 ii7 iii7 IVmaj7 V7", "lofiguitar", "vibes", "lofikeys", "lofiupright", "boombap", Dy | Su),

        // ── Cozy fantasy: warm strings, harp and woodwinds, for days in the fields and walks in the woods ──
        new("Bramble Gate", Or, "G", Maj, 96, 4, "I V vi IV I V IV,V I", "IV I V vi IV I ii V", "flute", "violins", "harp", "cello", "orch", Dy | Sp | Su),
        new("Mossy Footbridge", Ac, "D", Maj, 88, 4, "I iii IV I vi IV ii,V I", "IV V iii vi IV I ii V", "whistle", "harp", "fingerpick", "upright", "frame", Dy | Sp | Fa),
        new("The Hollow Oak", Or, "C", Lyd, 84, 4, "I II I II vi IV V I", "IV V iii vi IV II V V", "oboe", "flute", "harp", "cello", "none", Dy | Su, "sparkle:celesta"),
        new("Bees in the Clover", Ac, "A", Maj, 110, 4, "I IV I V I IV V I", "vi IV I V vi IV ii V", "mandolin", "flute", "strum", "folk", "shaker", Dy | Su | Sp),
        new("Woodland Path", Or, "F", Maj, 92, 4, "I vi ii V I vi IV,V I", "IV iii vi I IV V iii V", "clarinet", "violins", "pizz", "pizzbass", "orch", Dy | Mo | Sp),
        new("Thistledown", Ac, "E", Maj, 98, 3, "I IV V I vi IV V I", "IV I V vi IV I ii V", "ocarina", "fiddle", "waltz", "waltzbass", "waltz", Mo | Su, "sparkle:glock"),
        new("Under the Elder Tree", Or, "Bb", Maj, 76, 4, "I IV vi V I IV V I", "vi iii IV I IV vi ii V", "horn", "violins", "harp", "cello", "none", Ev | Su | Fa, "pad:oochoir"),
        new("Sunbeams Through the Leaves", Or, "D", Lyd, 90, 4, "I II vi IV I II IV,V I", "vi IV I V vi IV II V", "flute", "oboe", "harp", "cello", "orch", Dy | Su | Ti, "sparkle:celesta"),
        new("Hedgerow Hop", Ac, "G", Mix, 118, 4, "I bVII IV I I bVII IV,bVII I", "IV I bVII I IV I v bVII", "whistle", "fiddle", "strum", "folk", "tamb", Dy | Sp | Fa),
        new("The Kindly Wizard", Or, "Eb", Maj, 100, 4, "I vi IV V I vi ii,V I", "IV V iii vi ii V I V", "clarinet", "horn", "pizz", "pizzbass", "march", Dy | In),
        new("Fern Hollow", Ac, "C", Maj, 86, 4, "Imaj7 IVmaj7 Imaj7 IVmaj7 vi7 ii7 V7 Imaj7", "IVmaj7 iii7 vi7 Imaj7 IVmaj7 iii7 ii7 V7", "flute", "clarinet", "fingerpick", "upright", "brush", Dy | Mo | Ra),
        new("Pebbles in the Brook", Or, "A", Maj, 104, 4, "I V vi iii IV I IV,V I", "vi IV I V vi IV ii V", "flute", "violins", "pianoarp", "cello", "orch", Dy | Sp | Su, "sparkle:glock"),
        new("A Fox at the Edge of the Wood", Ac, "D", Dor, 94, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "fiddle", "whistle", "fingerpick", "upright", "frame", Ev | Fa),
        new("Toadstool Ring", Or, "G", Lyd, 108, 3, "I II I II vi IV V I", "IV V iii vi IV II V V", "celesta", "flute", "harp", "pizzbass", "none", Ev | Sp | Su, "sparkle:glock"),
        new("Riverbank Lullaby", Or, "F", Maj, 66, 3, "I vi IV V I vi V I", "IV I IV V vi iii IV V", "violins", "oboe", "harp", "cello", "none", Ev | Ni | Su, "pad:oochoir counter:none"),
        new("Blossom Road", Ac, "Bb", Maj, 102, 4, "I iii IV V I iii IV,V I", "IV V iii vi IV I ii V", "accordion", "flute", "strum", "folk", "shaker", Sp | Dy),
        new("High Pasture", Or, "E", Maj, 112, 4, "I bVII IV V I bVII IV,V I", "vi IV I V vi IV II V", "horn", "violins", "strings", "cello", "orch", Dy | Su | Fa),
        new("The Orchard Keeper", Ac, "A", Maj, 92, 4, "I IV vi V I IV V I", "IV vi IV V IV vi ii V", "mandolin", "clarinet", "fingerpick", "upright", "brush", Fa | Dy | Mo),
        new("Hearthstone Tales", Or, "C", Maj, 80, 3, "I IV V V I IV V I", "vi iii IV I ii vi IV V", "oboe", "clarinet", "harp", "cello", "none", In | Ev | Wi, "sparkle:celesta"),
        new("Frost on the Ferns", Or, "D", Min, 74, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "celesta", "flute", "harp", "cello", "none", Wi | Sn | Mo, "pad:oochoir sparkle:glock"),
        new("Sheltering Pines", Ac, "G", Maj, 78, 4, "I vi IV V I vi IV,V I", "IV iii vi I IV iii ii V", "softpiano", "cello", "pianoflow", "upright", "none", Wi | In | Ra),
        new("Golden Hour Gathering", Or, "Ab", Maj, 88, 4, "I iii IV V vi IV V I", "IV V iii vi ii V IV V", "violins", "horn", "harp", "cello", "orch", Ev | Fa | Su, "pad:choir"),

        // ── Dark fantasy: low strings, horns and choir, for the night and what walks in it ──
        new("Shadows on the Fields", Or, "D", Hm, 70, 4, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "cello", "horn", "strings", "cello", "orch", Ni, "pad:choir"),
        new("The Wolf Moon", Or, "E", Min, 76, 4, "i bVII bVI V i bVII bVI,V i", "iv bVII bIII bVI iv i bVI V", "horn", "violins", "strings", "cello", "orch", Ni | Wi | Fa, "pad:oochoir"),
        new("Lanterns Going Out", Or, "A", Hm, 64, 4, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "oboe", "cello", "harp", "cello", "none", Ni | Ev, "pad:oochoir counter:none"),
        new("Bat Wings at the Window", Or, "C", Hm, 84, 3, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "violins", "oboe", "pizz", "pizzbass", "none", Ni | Fa),
        new("The Dark Mage's Tower", Or, "B", Hm, 72, 4, "i bVI bIII V i bVI iv,V i", "iv i bVI V iv i bVI V", "horn", "cello", "strings", "cello", "orch", Ni | Ti, "pad:choir"),
        new("Graveyard Fog", Or, "F", Min, 58, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "celesta", "oboe", "strings", "cello", "none", Ni | Fa | Ra, "pad:oochoir counter:none"),
        new("Wind in the Dead Trees", Ac, "D", Dor, 68, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "cello", "whistle", "fingerpick", "upright", "none", Ni | Fa | Wi),
        new("A Howl Across the Hills", Or, "G", Min, 80, 4, "i bVII bVI bVII i bVII bVI,bVII i", "iv bVII bIII bVI iv i bVI bVII", "horn", "violins", "strings", "cello", "orch", Ni | Wi),
        new("Midnight Vigil", Or, "Eb", Hm, 62, 4, "i iv V i bVI iv V i", "bVI bIII iv i bVI iv V V", "violins", "cello", "strings", "cello", "none", Ni | In, "pad:choir"),
        new("The Crooked Stars", Or, "C#", Min, 70, 3, "i bVI bIII bVII i bVI bVII i", "bVI bVII i i bVI bVII iv iv", "celesta", "violins", "harp", "cello", "none", Ni | Su, "pad:oochoir sparkle:glock"),
        new("Ghostlight Marsh", Or, "F#", Hm, 66, 4, "i bVI i bVI iv bVI V V", "iv iv i i bVI bVI V V", "oboe", "celesta", "harp", "cello", "none", Ni | Ra | Su, "pad:oochoir counter:none"),
        new("Ironwood Watch", Or, "A", Min, 88, 4, "i bVII bVI V i bVII bVI,V i", "iv bVII bIII bVI iv i bVI V", "cello", "horn", "pizz", "pizzbass", "march", Ni | Fa),
        new("Embers and Ash", Or, "D", Min, 74, 4, "i bVI bVII i i bVI bVII i", "iv bVII bIII bVI iv bVII v v", "horn", "oboe", "strings", "cello", "orch", Ev | Fa | Ni, "pad:choir"),
        new("The Long Night", Or, "B", Min, 56, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "cello", "violins", "strings", "cello", "none", Ni | Wi | Sn, "pad:oochoir"),
        new("Raven's Errand", Ac, "E", Hm, 90, 4, "i bVI iv V i bVI V i", "bVI bIII iv V bVI bIII V V", "fiddle", "cello", "fingerpick", "upright", "frame", Ni | Ev | Fa),
        new("Candle in the Window", Ac, "G", Min, 64, 3, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "softpiano", "cello", "harp", "upright", "none", Ni | In | Wi, "counter:none"),
        new("Moon over the Barrows", Or, "F", Hm, 68, 4, "i bVI bIII V i bVI iv,V i", "iv i bVI V iv i bVI V", "violins", "horn", "harp", "cello", "orch", Ni | Fa, "pad:choir"),
        new("Thorn and Hollow", Or, "C", Dor, 82, 4, "i IV bVII i i IV bVII i", "bIII IV i bVII bIII IV v v", "oboe", "cello", "pizz", "pizzbass", "none", Ev | Ni),
        new("Restless Spirits", Or, "Ab", Hm, 72, 3, "i iv V i bVI iv V i", "bVI bIII iv i bVI iv V V", "celesta", "violins", "strings", "cello", "none", Ni | Fa, "pad:oochoir"),
        new("Before the Dawn", Or, "D", Min, 70, 4, "i bVI bIII bVII i bVI bVII i", "bVI bVII i i bVI bVII iv iv", "horn", "flute", "strings", "cello", "orch", Ni | Mo, "pad:choir"),

        // ── Dark fantasy: soft and slow, in a great dark hall: string ensembles, choirs, felt piano,
        //    harp and lute, a lonely duduk or alto flute, low drones and deep bells ──
        new("Ashen Vale", Dk, "D", Min, 66, 4, "i bVI bIII bVII i bVI iv,V i", "iv i bVI bVII iv i bVI V", "cello", "voice", "harp", "cello", "none", Ev | Fa | Ni | Ti, "pad:oochoir"),
        new("The Pale Lantern", Dk, "A", Hm, 60, 3, "i iv V i bVI iv V i", "bVI bIII iv i bVI iv V V", "felt", "glass", "harp", "cello", "none", Ni | In, "pad:drone counter:none"),
        new("Hollow Crown", Dk, "C", Min, 58, 4, "i bVII bVI V i bVII bVI,V i", "iv bVII bIII bVI iv i bVI V", "horn", "ensemble", "ensemble", "cello", "orch", Ni | Ti, "pad:choir"),
        new("Requiem for the Fields", Dk, "E", Min, 62, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "voice", "cello", "ensemble", "cello", "none", Ev | Fa, "pad:drone sparkle:glass"),
        new("Lament of the Willow Witch", Dk, "F", Hm, 64, 3, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "duduk", "felt", "harp", "cello", "none", Ev | Ni | Ra, "pad:oochoir"),
        new("The Drowned Bell", Dk, "G", Phr, 56, 4, "i bII i bII bVII bII i i", "iv bII i bVII iv bII bVII i", "glass", "voice", "drone", "cello", "none", Ni | Ra, "pad:oochoir counter:none"),
        new("Grey Pilgrim", Dk, "D", Dor, 72, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "duduk", "lute", "lute", "cello", "orch", Dy | Fa | Ev, "pad:drone", Seed: 3),
        new("Wolves Beneath the Snow", Dk, "B", Min, 68, 4, "i bVI bVII i i bVI bVII i", "iv bVII bIII bVI iv bVII v v", "violins", "horn", "ensemble", "cello", "orch", Ni | Wi | Sn, "pad:choir"),
        new("A Candle for the Lost", Dk, "Eb", Min, 60, 3, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "felt", "cello", "pianoflow", "cello", "none", In | Ni | Wi, "pad:oochoir counter:none"),
        new("Black Thorn Road", Dk, "A", Phr, 70, 4, "i bII bVII i i bII iv i", "bVI bVII i bII bVI bVII iv i", "duduk", "violins", "lute", "cello", "orch", Ev | Fa | Ni, "pad:drone"),
        new("The Quiet Barrow", Dk, "F#", Min, 54, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "voice", "glass", "drone", "cello", "none", Ni | Wi, "pad:oochoir counter:none"),
        new("Ember Psalm", Dk, "C", Dor, 76, 4, "i IV bVII i i IV bVII i", "bIII IV i bVII bIII IV v v", "horn", "voice", "ensemble", "cello", "orch", Ev | Fa | Ti, "pad:choir"),
        new("Mist over Elderfen", Dk, "E", Dor, 64, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "altoflute", "harp", "harp", "cello", "none", Mo | Ra | Fa, "pad:drone sparkle:glass"),
        new("Crows at Vespers", Dk, "G", Hm, 70, 3, "i bVI iv V i bVI V i", "bVI bIII iv V bVI bIII V V", "oboe", "cello", "harp", "pizzbass", "none", Ev | Fa, "pad:oochoir"),
        new("The Sleeping Giant", Dk, "D", Phr, 52, 4, "i bII i bVII i bII bVII i", "iv bII i i iv bII bVII bVII", "cello", "horn", "drone", "cello", "orch", Ni | Wi, "pad:choir counter:none"),
        new("Moonmoth", Dk, "Bb", Min, 66, 3, "i bVI bIII bVII i bVI bVII i", "bVI bVII i i bVI bVII iv iv", "glass", "altoflute", "harp", "cello", "none", Ni | Su, "pad:oochoir"),
        new("Long Winter's Hymn", Dk, "C#", Min, 58, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "voice", "ensemble", "ensemble", "cello", "none", Wi | Sn | In | Ni, "pad:choir"),
        new("Ruins of the First Keep", Dk, "A", Min, 62, 4, "i bVII bVI bVII i bVII bVI,bVII i", "iv bVII bIII bVI iv i bVI bVII", "horn", "cello", "ensemble", "cello", "orch", Dy | Fa | Ti, "pad:drone"),
        new("Old Gods of the Hill", Dk, "F", Phr, 60, 4, "i bII bVII i i bII iv i", "bVI bVII i bII bVI bVII iv i", "duduk", "voice", "drone", "cello", "orch", Ni | Ev, "pad:choir"),
        new("Ferryman's Song", Dk, "D", Min, 70, 3, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "lute", "altoflute", "lute", "cello", "none", Ev | Su | Ra, "pad:oochoir"),
        new("The Witchlight Path", Dk, "E", Hm, 74, 4, "i bVI bIII V i bVI iv,V i", "iv i bVI V iv i bVI V", "altoflute", "glass", "harp", "pizzbass", "none", Ni | Fa, "pad:drone sparkle:glass"),
        new("Rain upon the Cairn", Dk, "G", Min, 64, 4, "i iv i bVI iv i bVII i", "bVI bIII bVII i bVI bIII iv V", "felt", "violins", "pianoarp", "cello", "none", Ra | In | Fa, "pad:oochoir"),
        new("Sorrowmere", Dk, "Ab", Min, 56, 4, "i bVI iv V i bVI V i", "bVI bIII iv i bVI iv V V", "cello", "voice", "ensemble", "cello", "none", Ni | Ev, "pad:choir"),
        new("The Hunter's Moon", Dk, "B", Dor, 78, 4, "i IV bVII i i IV bVII i", "bIII IV i bVII bIII IV v v", "horn", "violins", "ensemble", "pizzbass", "orch", Ni | Fa, "pad:drone"),
        new("Iron Bells at Dusk", Dk, "C", Hm, 66, 4, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "glass", "cello", "drone", "cello", "orch", Ev | Wi, "pad:choir"),
        new("Smoke and Silver", Dk, "F", Min, 72, 4, "i bVI bIII bVII i bVI bVII i", "bVI bVII i i bVI bVII iv iv", "violins", "duduk", "harp", "cello", "none", Ev | Su | Fa, "pad:oochoir"),
        new("The Last Shepherd", Dk, "D", Dor, 68, 3, "i IV i bVII i IV bVII i", "bIII bVII IV i bIII bVII IV IV", "altoflute", "lute", "lute", "cello", "none", Mo | Sp | Fa, "pad:drone"),
        new("Under a Starless Sky", Dk, "A", Phr, 58, 4, "i bII i bII bVII bII i i", "iv bII i bVII iv bII bVII i", "voice", "felt", "drone", "cello", "none", Ni, "pad:oochoir sparkle:glass"),
        new("Hearth of the Forgotten", Dk, "E", Min, 60, 3, "i bVI bIII bVII i bVI iv i", "iv bVII bIII bVI iv i bVI bVII", "felt", "cello", "pianoflow", "cello", "none", In | Wi | Ev, "counter:none pad:oochoir"),
        new("Thornwood Lullaby", Dk, "G", Min, 56, 3, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "glass", "voice", "harp", "cello", "none", Ni | In, "pad:oochoir counter:none"),
        new("Wraiths in the Wheat", Dk, "C", Phr, 64, 4, "i bII bVII i i bII iv i", "bVI bVII i bII bVI bVII iv i", "violins", "voice", "ensemble", "cello", "none", Ni | Su | Fa, "pad:choir"),
        new("The Lantern Bearer", Dk, "F#", Dor, 74, 4, "i IV i bVII i IV bVII,IV i", "bIII bVII IV i bIII bVII IV IV", "lute", "altoflute", "lute", "cello", "none", Ev | Sp | Su, "pad:drone"),
        new("Bleak Harvest", Dk, "Bb", Hm, 68, 4, "i bVI iv V i bVI V i", "bVI bIII iv V bVI bIII V V", "cello", "oboe", "ensemble", "cello", "orch", Fa | Ev, "pad:choir"),
        new("Song of the Barrow Queen", Dk, "D", Hm, 60, 4, "i bVI bIII V i bVI iv,V i", "iv i bVI V iv i bVI V", "voice", "violins", "harp", "cello", "none", Ni | Ti, "pad:choir"),
        new("The Cold Mill", Dk, "A", Dor, 70, 3, "i IV i bVII i IV bVII i", "bIII bVII IV i bIII bVII IV IV", "duduk", "felt", "pianoarp", "cello", "none", Dy | Wi | Fa, "pad:drone"),
        new("Embers in the Snow", Dk, "E", Min, 62, 4, "i iv bVII bIII bVI iv V i", "bVI bVII bIII bVI iv bVII V V", "felt", "glass", "pianoflow", "cello", "none", Wi | Sn | In, "pad:oochoir"),
        new("Night Market of Shades", Dk, "C#", Phr, 76, 4, "i bII bVII i i bII iv i", "bVI bVII i bII bVI bVII iv i", "oboe", "lute", "lute", "pizzbass", "orch", Ni | Su, "pad:drone"),
        new("The Oath Stone", Dk, "G", Dor, 66, 4, "i IV bVII i i IV bVII i", "bIII IV i bVII bIII IV v v", "horn", "ensemble", "ensemble", "cello", "orch", Dy | Ti, "pad:choir"),
        new("Weeping Pines", Dk, "F", Min, 58, 4, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "cello", "altoflute", "harp", "cello", "none", Ra | Wi | Ev, "pad:oochoir"),
        new("Dusk Procession", Dk, "B", Hm, 70, 4, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "horn", "voice", "ensemble", "cello", "orch", Ev, "pad:choir"),
        new("The Glass Orchard", Dk, "Eb", Dor, 64, 3, "i IV i bVII i IV bVII i", "bIII bVII IV i bIII bVII IV IV", "glass", "harp", "harp", "cello", "none", Mo | Fa | Sp, "pad:drone"),
        new("Ravenhold Gate", Dk, "A", Min, 72, 4, "i bVI bVII i i bVI bVII i", "iv bVII bIII bVI iv bVII v v", "violins", "horn", "ensemble", "cello", "orch", Ni | Fa, "pad:choir"),
        new("Silent Choir", Dk, "D", Min, 54, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "voice", "ensemble", "drone", "cello", "none", Ni | In, "pad:choir counter:none"),
        new("Wanderer of the Moors", Dk, "E", Phr, 68, 4, "i bII bVII i i bII iv i", "bVI bVII i bII bVI bVII iv i", "duduk", "cello", "lute", "cello", "none", Dy | Ev | Fa, "pad:drone"),
        new("The Last Light", Dk, "A", Min, 66, 4, "i bVI bIII bVII i bVI iv,V i", "iv i bVI bVII iv i bVI V", "violins", "voice", "ensemble", "cello", "orch", Ti | Ev, "pad:choir sparkle:glass"),

        new("The Bone Harp", Dk, "G", Hm, 62, 3, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "harp", "glass", "drone", "cello", "none", Ni | Ev, "pad:oochoir counter:none"),
        new("Deep Roots", Dk, "C", Min, 54, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "cello", "voice", "drone", "cello", "none", Ni | Wi, "pad:choir counter:none"),
        new("Echoes of the Fallen", Dk, "F#", Hm, 56, 4, "i bVI i bVI iv bVI V V", "iv iv i i bVI bVI V V", "voice", "duduk", "ensemble", "cello", "none", Ni | Fa, "pad:choir counter:none"),
        new("The Ossuary Waltz", Dk, "Bb", Min, 60, 3, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "glass", "felt", "harp", "cello", "none", Ni | In, "pad:oochoir counter:none"),
        new("Veil of Ash", Dk, "D", Phr, 52, 4, "i bII i bII bVII bII i i", "iv bII i bVII iv bII bVII i", "duduk", "glass", "drone", "cello", "none", Ni | Ra, "pad:choir counter:none"),

        // ── For the castles and crypts, and only there: written out by hand to be frightening (see Dread.cs):
        //    organs, low brass, monks and war drums; bells, whispers, bones, a heartbeat, strings that screech ──
        new("The Throne Is Not Empty", Dk, "D", Phr, 56, 4, "", "", "organ", "monks", "dread", "pedal", "none", Moods.Dungeon | Moods.Castle),
        new("March of the Hollow Guard", Dk, "C", Phr, 66, 4, "", "", "brass", "monks", "dread", "basses", "none", Moods.Dungeon | Moods.Castle),
        new("Vespers for a Dead King", Dk, "F#", Phr, 63, 4, "", "", "monks", "organ", "dread", "pedal", "none", Moods.Dungeon | Moods.Castle),
        new("Black Banners", Dk, "A", Phr, 74, 4, "", "", "horns", "strings", "dread", "basses", "none", Moods.Dungeon | Moods.Castle),
        new("The Last Door", Dk, "G", Hm, 62, 4, "", "", "organ", "horns", "dread", "pedal", "none", Moods.Dungeon | Moods.Castle),
        new("What the Walls Remember", Dk, "C#", Phr, 58, 4, "", "", "whispers", "strings", "dread", "drone", "none", Moods.Dungeon | Moods.Crypt),
        new("Nine Fathoms Under Stone", Dk, "E", Phr, 60, 4, "", "", "bell", "monks", "dread", "basses", "none", Moods.Dungeon | Moods.Crypt),
        new("Waltz for Nobody Living", Dk, "G", Hm, 104, 3, "", "", "bones", "ghost", "dread", "pizz", "none", Moods.Dungeon | Moods.Crypt),
        new("Lullaby Under the Floor", Dk, "A", Min, 80, 3, "", "", "musicbox", "ghost", "dread", "drone", "none", Moods.Dungeon | Moods.Crypt),
        new("The Widow's Thread", Dk, "B", Phr, 72, 4, "", "", "pizz", "cello", "dread", "drone", "none", Moods.Dungeon | Moods.Crypt),
        new("Something on the Stairs", Dk, "F", Phr, 64, 4, "", "", "steps", "basses", "dread", "basses", "none", Moods.Dungeon),
        new("Hunger", Dk, "Eb", Phr, 60, 4, "", "", "brass", "cello", "dread", "drone", "none", Moods.Dungeon),
        new("Candles, Going Out", Dk, "D", Hm, 64, 4, "", "", "cello", "harp", "dread", "basses", "none", Moods.Dungeon),

        // ── Calm piano: slow and quiet, written out note by note (see Calm.cs): a felt piano with the
        //    pedal down, and now and then a warm pad, glass bells, a music box or a soft synth ──
        new("Snowmelt", Ca, "D", Maj, 72, 4, "", "", "piano", "piano", "pedal", "piano", "none", Mo | Sp | Ti),
        new("Hayloft", Ca, "Eb", Lyd, 64, 4, "", "", "piano", "piano", "pedal", "piano", "none", Dy | Su | In),
        new("Woodsmoke", Ca, "B", Min, 60, 4, "", "", "piano", "piano", "pedal", "piano", "none", Ev | Fa | Wi),
        new("Paper Boats", Ca, "Eb", Maj, 84, 4, "", "", "piano", "musicbox", "pedal", "piano", "none", Ra | Sp | Dy),
        new("Wren", Ca, "G", Maj, 80, 4, "", "", "piano", "celesta", "pedal", "piano", "none", Mo | Sp | Su),
        new("Sundial", Ca, "E", Dor, 92, 4, "", "", "piano", "glass", "pedal", "piano", "none", Dy | Su | Fa),
        new("Long Shadows", Ca, "A", Mix, 58, 4, "", "", "piano", "sine", "pedal", "piano", "none", Ev | Fa),
        new("Dandelion Clock", Ca, "Ab", Maj, 76, 3, "", "", "piano", "musicbox", "pedal", "piano", "none", Ev | Ni | Su),
        new("Weathervane", Ca, "C", Dor, 76, 4, "", "", "sine", "piano", "pedal", "piano", "none", Dy | Fa | Ra),
        new("Sleeping Hills", Ca, "Bb", Maj, 54, 4, "", "", "piano", "glass", "pedal", "piano", "none", Ni | Wi | In | Ti),

        new("Starlight Radio", Lo, "B", Dor, 74, 4, "i9 IV9 bVIImaj7 i9 i9 IV9 bIIImaj7 i9", "bIIImaj7 IV9 i9 bVIImaj7 bIIImaj7 IV9 v7 IV9", "softlead", "epiano", "lofikeys", "sub", "lazy", Ni | Ti),
    };

    /// <summary>Mixed is everything but the old-console tunes (those only when asked for).</summary>
    static bool Allowed(TrackSpec t, StylePick pick) => pick == StylePick.Mixed ? t.Style != Style.Chiptune : (int)t.Style == (int)pick - 1;

    /// <summary>How well a track suits the moment; above zero means it may be picked.</summary>
    public static float Score(TrackSpec t, MusicContext ctx)
    {
        var m = t.Moods;
        // Ruin music only in the ruins, and only ruin music there.
        if (m.HasFlag(Moods.Dungeon) != ctx.Dungeon) return 0;
        if (ctx.Dungeon) return (m & (Moods.Castle | Moods.Crypt)) == 0 ? 3 : m.HasFlag(ctx.Crypt ? Moods.Crypt : Moods.Castle) ? 4 : 0;
        if (Outings.For(ctx) is { } own) return t == own ? 10 : 0;
        if (m.HasFlag(Moods.Company)) return 0;
        if (ctx.Title) return m.HasFlag(Moods.Title) ? 8 : 1;
        float s = 1;
        var slot = ctx.Slot;
        const Moods times = Moods.Morning | Moods.Day | Moods.Evening | Moods.Night;
        if ((m & times) == 0) s += 1.5f;
        else if (m.HasFlag(slot)) s += 4;
        else
        {
            bool nightTrack = (m & (Moods.Night | Moods.Evening)) != 0 && (m & (Moods.Morning | Moods.Day)) == 0;
            bool dayTrack = (m & (Moods.Morning | Moods.Day)) != 0 && (m & (Moods.Night | Moods.Evening)) == 0;
            if (slot == Moods.Night && dayTrack || slot is Moods.Morning or Moods.Day && nightTrack) s *= 0.12f;
            else s += 1;
        }
        const Moods seasons = Moods.Spring | Moods.Summer | Moods.Fall | Moods.Winter;
        if (m.HasFlag(ctx.SeasonMood)) s += 2;
        else if ((m & seasons) != 0) s *= 0.55f;
        // In the rain it's calm: the pieces about rain, the quiet piano, and whatever else goes slowly and means no harm.
        if (ctx.Rain) s = m.HasFlag(Moods.Rain) && t.Style != Style.Dark ? s + 6 : t.Style == Style.Calm ? s + 3 : t.Style == Style.Dark || t.Bpm > 84 ? s * 0.12f : s * 0.6f;
        else if (m.HasFlag(Moods.Rain) && (m & ~(Moods.Rain | Moods.Indoors)) == 0) s *= 0.3f;
        if (ctx.Snow && (m & (Moods.Snow | Moods.Winter)) != 0) s += 3;
        if (ctx.Indoors && m.HasFlag(Moods.Indoors)) s += 2;
        return s * Fits(t, ctx);
    }

    // What a piece is about, by the words in its name.
    static readonly Dictionary<string, string[]> About = new()
    {
        ["woods"] = new[] { "Wood", "Oak", "Fern", "Moss", "Thistle", "Fox", "Hollow", "Pines", "Leaves", "Toadstool", "Bramble", "Hedgerow", "Trees", "Thorn", "Elder", "Grove", "Wolves", "Wren" },
        ["water"] = new[] { "Pond", "River", "Brook", "Footbridge", "Fishing", "Boats", "Ferryman", "Marsh", "Willow", "Mist", "Drowned", "Puddles" },
        ["high"] = new[] { "Ridge", "Hills", "Pasture", "Clouds", "Shepherd", "Pilgrim", "Moors", "Tower", "Giant", "Stone", "Mine Cart", "Weathervane" },
        ["flowers"] = new[] { "flower", "Blossom", "Bees", "Garden", "Dandelion", "Clover", "Orchard", "Moonmoth", "Sprouts" },
        ["farm"] = new[] { "Highmeadow", "Turnip", "Barn", "Harvest", "Fields", "Apple", "Hayloft", "Dew", "Farm", "Wheat", "Sundial", "Tea" },
        ["home"] = new[] { "Kettle", "Hearth", "Quilt", "Window", "Candle", "Study", "Tea", "Nap", "Chimney", "Tales", "Woodsmoke" },
        ["shop"] = new[] { "Kettle", "Mill", "Market", "Tycoon", "Wizard", "Kindly", "Notes" },
        ["village"] = new[] { "Market", "Festival", "Mill", "Lanterns", "Gathering", "Waltz", "Hearth", "Road", "Lane", "Vespers" },
    };

    /// <summary>How much better, or worse, a piece fits because of the place the farmer's in.</summary>
    static float Fits(TrackSpec t, MusicContext ctx)
    {
        if (ctx.Rain) return 1;
        if (About.TryGetValue(ctx.Place, out var words) && words.Any(w => t.Name.Contains(w))) return 2.6f;
        return ctx.Place switch
        {
            // In a village there's always something going on; indoors it's quieter.
            "village" when ctx.Slot != Moods.Night => t.Groove is "strum" or "tamb" or "waltz" or "march" or "folk" ? 1.6f : t.Style is Style.Dark ? 0.4f : 1,
            "home" or "shop" => t.Style is Style.Calm or Style.Lofi || t.Moods.HasFlag(Moods.Indoors) ? 1.5f : t.Bpm > 104 ? 0.4f : 1,
            _ => 1,
        };
    }

    /// <summary>Picks the next track: one that suits the moment, in the styles allowed, and not heard lately.</summary>
    public static TrackSpec Pick(MusicContext ctx, StylePick style, IReadOnlyList<string> recent, Random rng)
    {
        // Being out with somebody has a tune of its own, and the ruins have their music, whatever style is chosen.
        if (!ctx.Dungeon && Outings.For(ctx) is { } own) return own;
        var allowed = Tracks.Where(t => (ctx.Dungeon || Allowed(t, style)) && Score(t, ctx) > 0).ToList();
        if (allowed.Count == 0) allowed = Tracks.ToList();
        int avoid = Math.Min(recent.Count, Math.Max(0, allowed.Count - 3));
        var skip = recent.Skip(recent.Count - avoid).ToHashSet();
        var pool = allowed.Where(t => !skip.Contains(t.Name)).ToList();
        if (pool.Count == 0) pool = allowed;
        // In the mix, the dark fantasy pieces come up twice as often.
        var weights = pool.Select(t => MathF.Pow(Score(t, ctx), 2) * (style == StylePick.Mixed && t.Style == Style.Dark ? 2 : 1)).ToArray();
        double total = weights.Sum(), roll = rng.NextDouble() * total;
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= weights[i];
            if (roll <= 0) return pool[i];
        }
        return pool[^1];
    }

    public static bool Suits(TrackSpec t, MusicContext ctx, StylePick style) =>
        (Allowed(t, style) || ctx.Dungeon || t.Moods.HasFlag(Moods.Company)) && Score(t, ctx) >= 1;
}
