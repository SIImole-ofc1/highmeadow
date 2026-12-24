namespace Highmeadow.Core;

/// <summary>
/// Something to play: which of the band's voices it has, the note of its first key, and whether a note goes on for as long
/// as the key is held (a bow or a breath) or rings by itself (a string, a bar or a bell).
/// </summary>
public sealed record Instrument(string Id, string Name, string Voice, int Root, bool Holds)
{
    /// <summary>It's played at the mouth, so nobody can chew meanwhile.</summary>
    public bool Blown { get; init; }
}

/// <summary>
/// A song of the valley. Its first few notes are what the farmer has to play; the rest comes by itself. The tune is written
/// as KEY:LENGTH in eighths, bar by bar; the chords are one a bar, by the key they stand on.
/// </summary>
public sealed record Song(string Id, string Name, string Teacher, int Opens, float Eighth, string Tune, string Chords, string Does, string[] Taught)
{
    public readonly record struct Note(int Key, int Start, int Length);

    IReadOnlyList<Note>? _notes;

    /// <summary>All of it: which key (1 is the first), when, and how long, in eighths.</summary>
    public IReadOnlyList<Note> Notes => _notes ??= Read();

    /// <summary>The keys that call it up.</summary>
    public int[] Opening => Notes.Take(Opens).Select(n => n.Key).ToArray();

    public int Bars => Tune.Split('/').Length;
    public int BarLength => Notes.Count == 0 ? 8 : Length / Bars;
    public int Length { get; private set; }
    public float Seconds { get { _ = Notes; return Length * Eighth; } }
    public int[] ChordKeys => Chords.Split(' ').Select(int.Parse).ToArray();

    List<Note> Read()
    {
        var all = new List<Note>();
        int at = 0;
        foreach (string word in Tune.Split(new[] { ' ', '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = word.Split(':');
            int long_ = int.Parse(parts[1]);
            if (parts[0] != "-") all.Add(new(int.Parse(parts[0]), at, long_));
            at += long_;
        }
        Length = at;
        return all;
    }
}

/// <summary>A horn: it has one voice, and nobody ever mistook it for another.</summary>
public sealed record Horn(string Id, string Name, string About);

/// <summary>Instruments, songs and horns, and what the farmer knows of them. What a song does is in <see cref="GameState.Perform"/>.</summary>
public static class Minstrel
{
    /// <summary>Keys there are: ten, a step of the scale apart.</summary>
    public const int Keys = 10;

    /// <summary>The octaves above and below that an instrument can be shifted by.</summary>
    public const int Shift = 1;

    static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 11, 12, 14, 16 };

    /// <summary>How many half steps a key (1 to 10) lies above the first.</summary>
    public static int Steps(int key) => Scale[Math.Clamp(key, 1, Keys) - 1];

    /// <summary>The same for any step at all, below and above: the seventh starts over an octave higher.</summary>
    public static int Degree(int step) => (int)MathF.Floor(step / 7f) * 12 + Scale[(step % 7 + 7) % 7];

    public static readonly Instrument[] Instruments =
    {
        new("guitar", "Guitar", "steel", 55, false),
        new(Heirlooms.Fiddle, "Second Fiddle", "fiddle", 67, true),
        new("bard_lute", "Bard's Lute", "lute", 57, false),
        new("lap_harp", "Lap Harp", "harp", 60, false),
        new("ocarina", "Ocarina", "ocarina", 72, true) { Blown = true },
        new("wooden_flute", "Wooden Flute", "flute", 72, true) { Blown = true },
        new("panpipes", "Panpipes", "panpipes", 69, true) { Blown = true },
        new("shawm", "Shawm", "oboe", 65, true) { Blown = true },
        new("trumpet", "Trumpet", "trumpet", 60, true) { Blown = true },
        new("squeezebox", "Squeezebox", "accordion", 62, true),
        new("thumb_piano", "Thumb Piano", "kalimba", 67, false),
        new("xylophone", "Xylophone", "marimba", 60, false),
        new("hand_bells", "Hand Bells", "glock", 79, false),
        new("hand_drum", "Hand Drum", "drum", 48, false),
    };

    public static Instrument? Of(string? item) => item == null ? null : Array.Find(Instruments, i => i.Id == item);

    public static readonly Song[] Songs =
    {
        new("nobody", "Nobody's Tune", "", 6, 0.21f,
            "1:1 3:1 5:2 6:1 5:1 3:2 / 2:1 4:1 6:2 5:1 4:1 2:2 / 1:1 3:1 5:2 8:2 6:1 5:1 / 4:1 3:1 2:2 1:4 / 6:1 8:1 6:1 5:1 3:2 5:2 / 4:1 6:1 5:1 4:1 2:4 / 1:1 3:1 5:2 8:1 9:1 8:2 / 6:1 5:1 2:2 1:4",
            "1 5 1 5 4 2 1 5", "Whoever is near has to dance.", Array.Empty<string>()),
        new("rooster", "The Rooster's Waltz", "hanne", 6, 0.20f,
            "5:2 5:1 8:3 / 7:1 6:1 5:1 3:3 / 4:2 4:1 6:3 / 5:1 4:1 3:1 2:3 / 5:2 5:1 8:3 / 9:1 8:1 7:1 8:3 / 6:1 7:1 8:1 5:2 3:1 / 4:1 3:1 2:1 1:3",
            "1 1 4 5 1 5 4 5", "As good as a nap: sixty energy, once a day.",
            new[] { "{happy}You've brought that thing along! {wink}Then I'll show you what I hum at four in the morning, so that I don't fall into the dough.", "{laugh}Five, five, EIGHT! Like a rooster who's just remembered. {happy}Seven, six, five, and down again. You can't stay tired with that in your ears. I've tried." }),
        new("rain", "Round for the Rain", "marigold", 6, 0.22f,
            "3:1 5:1 3:1 5:1 6:2 5:2 / 3:1 5:1 3:1 5:1 2:4 / 1:1 2:1 3:1 5:1 6:2 8:2 / 6:1 5:1 3:1 2:1 3:4 / 8:1 6:1 8:1 6:1 5:2 3:2 / 5:1 3:1 5:1 3:1 2:4 / 1:1 2:1 3:1 5:1 6:1 5:1 3:1 2:1 / 1:8",
            "6 5 4 1 4 5 4 1", "Every dry bed near by is watered, once a day.",
            new[] { "{shy}My grandmother had a song for when it wouldn't rain. {happy}You play it round and round, like drops.", "{calm}Three, five, three, five, six, five. {laugh}It never did rain. But the beds were always wet afterwards, and nobody ever saw her with a can." }),
        new("home", "The Long Way Home", "tobiah", 7, 0.27f,
            "1:2 2:1 3:3 5:2 / 6:2 5:1 3:5 / 2:2 3:1 5:3 3:2 / 2:8 / 1:2 2:1 3:3 5:2 / 8:2 6:1 5:5 / 6:2 5:1 3:3 2:2 / 1:8",
            "1 6 5 5 1 4 4 1", "Takes you home to your own door.",
            new[] { "{thinking}This one my father whistled, walking home behind the cart. {calm}You don't hurry it. That's the whole trick of it.", "{happy}One, two, three, five, six, five, three. By the time it's over you're standing at your gate. {surprised}I never understood how. {laugh}The horse didn't, either!" }),
        new("hammer", "The Hammer Song", "dorran", 7, 0.19f,
            "1:2 1:1 3:1 1:2 5:2 / 4:1 3:1 2:1 3:1 1:4 / 1:2 1:1 3:1 5:2 6:2 / 5:1 4:1 3:1 2:1 5:4 / 6:2 6:1 5:1 6:2 8:2 / 5:2 5:1 4:1 5:4 / 4:1 5:1 4:1 3:1 2:2 5:2 / 1:2 1:2 1:4",
            "1 1 1 5 4 1 5 1", "You strike harder for six hours, once a day.",
            new[] { "{calm}You want a song? {thinking}...There's the one for the big hammer. You need it, or two smiths hit each other.", "{happy}One, one, three. One, five. Four, three. {calm}The beat's the iron. The rest is so nobody notices how heavy it is." }),
        new("comeby", "Come By, Come By", "brannock", 6, 0.21f,
            "8:2 6:2 5:4 / 8:2 6:2 5:4 / 3:1 5:1 6:1 5:1 3:2 2:2 / 1:4 -:4 / 8:2 6:2 5:4 / 9:2 8:2 6:4 / 5:1 6:1 5:1 3:1 2:2 3:2 / 1:8",
            "1 4 4 1 1 2 5 1", "Every animal of yours has been stroked for today.",
            new[] { "{calm}Before I was a butcher I was a herd boy. {shy}I don't tell everybody that.", "{happy}Eight, six, five, and wait. Eight, six, five. They come. {thinking}They always came. {calm}It's a kind song. Play it to yours." }),
        new("eleven", "Eleven Villages", "aldous", 8, 0.20f,
            "1:1 1:1 5:1 5:1 6:1 6:1 5:2 / 4:1 4:1 3:1 3:1 2:2 5:2 / 1:1 1:1 5:1 5:1 8:1 8:1 6:2 / 5:1 4:1 3:1 2:1 1:4 / 9:1 9:1 8:1 8:1 6:1 6:1 5:2 / 4:1 5:1 6:1 4:1 5:4 / 1:1 1:1 5:1 5:1 8:1 8:1 10:2 / 9:1 7:1 5:1 7:1 8:4",
            "1 5 1 5 2 5 1 5", "Everybody who hears it likes you better, once a day.",
            new[] { "{happy}Ah! There's one that they know in all eleven villages. And in every one of them they'll tell you that it's THEIRS.", "{laugh}One, one, five, five, six, six, FIVE! {wink}It's ours, of course." }),
        new("ground", "Stand Your Ground", "ysolde", 6, 0.24f,
            "6:3 5:1 3:4 / 6:3 5:1 8:4 / 9:3 8:1 6:2 5:2 / 3:8 / 2:3 3:1 5:2 6:2 / 8:3 6:1 5:4 / 3:1 5:1 6:2 5:2 2:2 / 6:8",
            "6 4 2 6 2 1 5 6", "Blows hurt you less for six hours, once a day.",
            new[] { "{calm}We sang it before the gate, with our shields up. {thinking}It's slow. You breathe out on the long notes.", "{happy}Six, five, three. Six, five, EIGHT. {calm}And you don't step back. That isn't in the notes, but it's in the song." }),
        new("lullaby", "Lullaby for a Small Star", "ilse", 7, 0.27f,
            "5:2 3:1 5:2 3:1 / 6:2 5:1 3:3 / 4:2 2:1 4:2 2:1 / 3:6 / 5:2 3:1 5:2 8:1 / 7:2 6:1 5:3 / 4:1 5:1 4:1 2:2 5:1 / 1:6",
            "1 4 5 1 1 4 5 1", "Monsters near by fall asleep on their feet.",
            new[] { "{shy}...It's for the smallest one. Left of the Ladle. It flickers. {calm}I thought it might be afraid.", "{calm}Five, three, five, three, six, five, three. Very softly. {surprised}The owls fall asleep, too. {happy}So does everything else, I'm afraid." }),
        new("thursday", "Leaving on Thursday", "vesna", 8, 0.17f,
            "1:1 2:1 3:1 5:1 3:1 5:1 8:2 / 7:1 5:1 6:1 4:1 5:4 / 1:1 2:1 3:1 5:1 3:1 5:1 9:2 / 8:1 7:1 6:1 7:1 8:4 / 10:1 8:1 9:1 7:1 8:1 6:1 7:1 5:1 / 6:1 4:1 5:1 3:1 4:2 2:2 / 1:1 2:1 3:1 5:1 8:1 5:1 7:1 5:1 / 8:2 5:2 1:4",
            "1 5 5 1 1 4 1 1", "Quicker on your feet for six hours, once a day.",
            new[] { "{happy}FINALLY! {laugh}I thought you'd never ask! This one's mine. I wrote it on a Wednesday, with my bag packed.", "{happy}One two three five, three five EIGHT! And faster! {wink}I never did leave. {laugh}But my FEET have been halfway there ever since!" }),
        new("grow", "Up You Come", "bruno", 7, 0.20f,
            "1:1 1:1 2:1 2:1 3:2 5:2 / 4:1 3:1 2:1 4:1 3:4 / 1:1 1:1 2:1 2:1 3:2 6:2 / 5:1 4:1 3:1 2:1 1:4 / 8:2 7:1 6:1 5:2 3:2 / 4:1 5:1 6:1 4:1 5:4 / 1:1 2:1 3:1 4:1 5:1 6:1 7:1 8:1 / 9:2 7:2 8:4",
            "1 5 1 5 1 4 1 5", "Nine plants near by grow a whole day further, once a day.",
            new[] { "{happy}You've got to TALK to seeds. {wink}But singing's better, they don't have to answer.", "{laugh}One, one, two, two, three, FIVE! Four, three! It goes up, see? Everything in it goes up. {thinking}Don't play it to the weeds. I did, once. It was a long summer." }),
        new("marsh", "What the Marsh Hums", "witch", 7, 0.25f,
            "3:3 4:1 3:4 / 6:3 5:1 3:4 / 2:2 3:2 4:2 2:2 / 3:8 / 3:3 4:1 6:4 / 8:3 7:1 6:4 / 5:1 4:1 3:1 2:1 4:2 3:2 / 6:8",
            "3 6 2 3 6 4 2 6", "Your mana is full, and spells are stronger for six hours, once a day.",
            new[] { "{thinking}Hm! Has it got a voice, that thing? {happy}Then listen. No, not to me. Down there. Under the frogs.", "{calm}Three, four, three. Six, five, three. Two. {wink}It has hummed that since before there was a road. {laugh}The frogs are always half a beat behind!" }),
    };

    public static Song? SongOf(string id) => Array.Find(Songs, s => s.Id == id);

    public static bool Knows(GameState s, Song song) => song.Teacher.Length == 0 || s.Counter("song:" + song.Id) > 0;

    public static void Learn(GameState s, Song song) { if (!Knows(s, song)) s.Bump("song:" + song.Id); }

    /// <summary>Carries something to play.</summary>
    public static bool HasOne(GameState s) => Instruments.Any(i => s.Inventory.Count(i.Id) > 0);

    /// <summary>The song somebody would teach the farmer now: there's something to play in the bag, and they're friends enough for it (two leaves or hearts).</summary>
    public static Song? Teaches(GameState s, string who) =>
        HasOne(s) && Array.Find(Songs, x => x.Teacher == who) is { } song && !Knows(s, song) && s.Somebody(who) is { } v && v.Hearts >= 2 && v.Bond.Hurt == 0 ? song : null;

    /// <summary>The song that the last keys pressed begin, known or not; null if they don't begin any.</summary>
    public static Song? Begun(IReadOnlyList<int> keys) =>
        Songs.FirstOrDefault(s => keys.Count >= s.Opens && s.Opening.SequenceEqual(keys.Skip(keys.Count - s.Opens)));

    // ───────────────────────── The horns ─────────────────────────

    public static readonly Horn[] Horns =
    {
        new("horn_bellow", "The Old Bellow", "Deep, broad and a little hoarse. Cows look up two villages away."),
        new("horn_fog", "Fog on the Lake", "One long, low note that goes looking for boats."),
        new("horn_boar", "Boar's Breakfast", "A short grunt, another, and then the real one. Everybody's awake now."),
        new("horn_wolfmoon", "Wolfmoon", "It climbs, it hangs there, it falls. Something always answers."),
        new("horn_dragon", "The Dragon's Yawn", "A growl from right down in the cellar, with teeth in it."),
        new("horn_thunder", "Thunder Under the Hill", "You feel it in your knees before you hear it."),
        new("horn_stag", "Stag at Dawn", "Hoarse, proud, and over far too soon."),
        new("horn_ferry", "The Last Ferry", "Two notes, and you know that you've missed it."),
        new("horn_winter", "The Long Winter", "It howls like wind in a chimney, and doesn't stop when you do."),
        new("horn_king", "The Hollow King's Snore", "In, and out. It rattles the hinges."),
        new("horn_giant", "Giant's Hiccup", "Three huge jumps, each more surprised than the last."),
        new("horn_first", "First Light", "Bright as brass, straight up, with the sun on it."),
    };

    /// <summary>Seconds until a horn can be blown again.</summary>
    public const float HornRest = 7;

    /// <summary>How far away its call can still be heard, in pixels: most of a village and the fields behind it.</summary>
    public const float HornReach = 2600;

    public static Horn? HornOf(string? item) => item == null ? null : Array.Find(Horns, h => h.Id == item);
    public static bool IsHorn(string item) => item.StartsWith("horn_", StringComparison.Ordinal);

    /// <summary>One the farmer hasn't had yet, or null when they've had them all.</summary>
    public static Horn? NextHorn(GameState s, Random rng)
    {
        var left = Horns.Where(h => s.Counter("found:" + h.Id) == 0 && s.Inventory.Count(h.Id) == 0).ToList();
        return left.Count == 0 ? null : left[rng.Next(left.Count)];
    }

    // ───────────────────────── The things ─────────────────────────

    public static void Register(Action<ItemDef> add)
    {
        void Play(string id, string name, int sell, int buy, string about) =>
            add(new ItemDef(id, name, ItemKind.Resource, sell, buy, ToolType.None, null, 0, about + " Press C to play it: your number keys are its notes."));
        Play("bard_lute", "Bard's Lute", 420, 1000, "A round back, a bent neck, and always a little out of tune when it rains.");
        Play("lap_harp", "Lap Harp", 520, 1300, "Small enough for a knee. Every note goes on a while after you've let it go.");
        Play("ocarina", "Ocarina", 180, 450, "Clay, the shape of a fat bird, with holes in it. It sounds rounder than anything has a right to.");
        Play("wooden_flute", "Wooden Flute", 160, 400, "Elder wood, hollowed out by somebody patient.");
        Play("panpipes", "Panpipes", 170, 420, "Ten reeds and a bit of string. Mostly breath, and lovely.");
        Play("shawm", "Shawm", 240, 600, "Nasal, cheerful and very hard to ignore.");
        Play("trumpet", "Trumpet", 460, 1150, "Brass from end to end. There's no playing it secretly.");
        Play("squeezebox", "Squeezebox", 480, 1200, "Pull, push, and mind your sleeves.");
        Play("thumb_piano", "Thumb Piano", 150, 380, "Ten tongues of metal on a box. You play it with your thumbs, and it sounds like rain on glasses.");
        Play("xylophone", "Xylophone", 220, 550, "Bars of old pear wood on a strap, and two sticks.");
        Play("hand_bells", "Hand Bells", 380, 950, "Ten small bells on a bow of wood. Snow falls more slowly while you play.");
        Play("hand_drum", "Hand Drum", 140, 350, "Goatskin on a hoop. Ten places to hit it, and each one sounds different.");
        foreach (var h in Horns)
            add(new ItemDef(h.Id, h.Name, ItemKind.Resource, 320, 1500, ToolType.None, null, 0, "A horn. " + h.About + " Blow it with C."));
    }
}
