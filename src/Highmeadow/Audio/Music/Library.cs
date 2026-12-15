using Highmeadow.Core;

namespace Highmeadow.Audio.Music;

public enum Style { Acoustic, Orchestral, Chiptune, Lofi }

/// <summary>Which styles the player wants to hear (the Settings menu's "Music style").</summary>
public enum StylePick { Mixed, Acoustic, Orchestral, Chiptune, Lofi }

/// <summary>When and where a track suits best.</summary>
[Flags]
public enum Moods
{
    None = 0,
    Morning = 1, Day = 2, Evening = 4, Night = 8,
    Spring = 16, Summer = 32, Fall = 64, Winter = 128,
    Rain = 256, Snow = 512, Indoors = 1024, Title = 2048, Dungeon = 4096,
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
        _ => "acoustic",
    };
}

/// <summary>What the game is doing, for choosing music that fits.</summary>
public sealed record MusicContext(bool Title, float Hour, Season Season, bool Rain, bool Snow, bool Indoors, bool Dungeon = false)
{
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
    const Mode Maj = Mode.Major, Min = Mode.Minor, Dor = Mode.Dorian, Mix = Mode.Mixolydian, Lyd = Mode.Lydian, Hm = Mode.HarmonicMinor;
    const Style Ac = Style.Acoustic, Or = Style.Orchestral, Ch = Style.Chiptune, Lo = Style.Lofi;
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

        // ── Down in the ruins: soft and slow and a little frightening, for castles and crypts only ──
        new("Dust in the Crypt", Or, "D", Hm, 52, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "musicbox", "celesta", "strings", "cello", "none", Moods.Dungeon, "pad:oochoir counter:none"),
        new("The Empty Throne", Or, "C", Min, 56, 3, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "cello", "oboe", "strings", "cello", "none", Moods.Dungeon, "pad:choir"),
        new("Candles Gutter", Or, "A", Hm, 50, 4, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "celesta", "musicbox", "harp", "cello", "none", Moods.Dungeon, "pad:oochoir counter:none"),
        new("Bones Below", Or, "E", Min, 48, 4, "i bVI i bVI iv bVI V V", "iv iv i i bVI bVI V V", "oboe", "cello", "strings", "cello", "none", Moods.Dungeon, "pad:choir counter:none"),
        new("Moth Light", Ac, "F", Hm, 58, 3, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "musicbox", "softpiano", "harp", "upright", "none", Moods.Dungeon, "counter:none"),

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

        // ── More for the ruins ──
        new("Cold Stone Halls", Or, "G", Hm, 55, 4, "i i iv iv bVI bVI V V", "iv iv i i bVI bVI V V", "cello", "celesta", "strings", "cello", "none", Moods.Dungeon, "pad:oochoir counter:none"),
        new("The Sealed Door", Or, "Bb", Min, 54, 3, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "oboe", "musicbox", "harp", "cello", "none", Moods.Dungeon, "pad:choir counter:none"),
        new("Drip, Drip", Ac, "E", Hm, 52, 4, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "musicbox", "celesta", "harp", "upright", "none", Moods.Dungeon, "counter:none"),
        new("Kings Long Dead", Or, "C#", Hm, 55, 4, "i bVI i bVI iv bVI V V", "iv iv i i bVI bVI V V", "horn", "cello", "strings", "cello", "none", Moods.Dungeon, "pad:choir counter:none"),
        new("Whispers in the Walls", Or, "F#", Min, 56, 4, "i i bVI bVI iv iv V V", "bVI bVI iv iv i i V V", "celesta", "oboe", "strings", "cello", "none", Moods.Dungeon, "pad:oochoir counter:none"),
        new("Torchlit Stair", Or, "A", Min, 58, 3, "i bVII bVI V i bVII bVI V", "iv i bVI V iv i V V", "violins", "cello", "harp", "cello", "none", Moods.Dungeon, "pad:oochoir"),
        new("Under the Barrow", Ac, "D", Hm, 55, 4, "i bVI iv V i bVI V i", "iv i bVI V iv i bVI V", "softpiano", "musicbox", "harp", "upright", "none", Moods.Dungeon, "counter:none"),
        new("The Lich's Lullaby", Or, "Eb", Hm, 46, 3, "i iv i V i iv V i", "bVI iv bVI V bVI iv V V", "musicbox", "celesta", "strings", "cello", "none", Moods.Dungeon, "pad:oochoir counter:none"),

        new("Starlight Radio", Lo, "B", Dor, 74, 4, "i9 IV9 bVIImaj7 i9 i9 IV9 bIIImaj7 i9", "bIIImaj7 IV9 i9 bVIImaj7 bIIImaj7 IV9 v7 IV9", "softlead", "epiano", "lofikeys", "sub", "lazy", Ni | Ti),
    };

    static bool Allowed(TrackSpec t, StylePick pick) => pick == StylePick.Mixed || (int)t.Style == (int)pick - 1;

    /// <summary>How well a track suits the moment; above zero means it may be picked.</summary>
    public static float Score(TrackSpec t, MusicContext ctx)
    {
        var m = t.Moods;
        // Ruin music only in the ruins, and only ruin music there.
        if (m.HasFlag(Moods.Dungeon) != ctx.Dungeon) return 0;
        if (ctx.Dungeon) return 4;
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
        if (ctx.Rain && m.HasFlag(Moods.Rain)) s += 4;
        if (ctx.Snow && (m & (Moods.Snow | Moods.Winter)) != 0) s += 3;
        if (ctx.Indoors && m.HasFlag(Moods.Indoors)) s += 2;
        return s;
    }

    /// <summary>Picks the next track: one that suits the moment, in the styles allowed, and not heard lately.</summary>
    public static TrackSpec Pick(MusicContext ctx, StylePick style, IReadOnlyList<string> recent, Random rng)
    {
        // The ruins have their own few tunes, whatever style is chosen.
        var allowed = ctx.Dungeon ? Tracks.Where(t => t.Moods.HasFlag(Moods.Dungeon)).ToList() : Tracks.Where(t => Allowed(t, style) && Score(t, ctx) > 0).ToList();
        if (allowed.Count == 0) allowed = Tracks.ToList();
        int avoid = Math.Min(recent.Count, Math.Max(0, allowed.Count - 3));
        var skip = recent.Skip(recent.Count - avoid).ToHashSet();
        var pool = allowed.Where(t => !skip.Contains(t.Name)).ToList();
        if (pool.Count == 0) pool = allowed;
        var weights = pool.Select(t => MathF.Pow(Score(t, ctx), 2)).ToArray();
        double total = weights.Sum(), roll = rng.NextDouble() * total;
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= weights[i];
            if (roll <= 0) return pool[i];
        }
        return pool[^1];
    }

    public static bool Suits(TrackSpec t, MusicContext ctx, StylePick style) =>
        (Allowed(t, style) || ctx.Dungeon) && Score(t, ctx) >= 1;
}
