using Highmeadow.Core;

namespace Highmeadow.Audio.Music;

/// <summary>
/// The music for being out with somebody. Each of the four has instruments and a way of moving of her own; every place she's
/// taken the farmer to colours that in its own way, so that each of the forty-four outings has a tune that's heard nowhere
/// else. For a walk, for after dark and for an evening at her table she has one each, too.
/// </summary>
public static class Outings
{
    enum Kind { Garden, Sea, City, Snow, Night, Fair, Hills, Indoors }

    /// <summary>Somebody's own sound: her key, who plays the tune, and how fast she walks.</summary>
    sealed record Voice(string[] Keys, Mode Mode, string Lead, string LeadB, int Bpm, Style Style);

    static readonly Dictionary<string, Voice> Who = new()
    {
        // Marigold: flute and ocarina, unhurried, in the open air.
        ["marigold"] = new(new[] { "G", "D", "A", "C" }, Mode.Major, "flute", "ocarina", 88, Style.Acoustic),
        // Hanne: clarinet and accordion, round and warm, and half of it in three.
        ["hanne"] = new(new[] { "F", "Bb", "C", "G" }, Mode.Major, "clarinet", "accordion", 96, Style.Acoustic),
        // Ilse: celesta over long strings, slow, as if somebody were listening.
        ["ilse"] = new(new[] { "Eb", "Ab", "E", "B" }, Mode.Lydian, "celesta", "violins", 66, Style.Orchestral),
        // Vesna: fiddle and mandolin, and her feet never still.
        ["vesna"] = new(new[] { "D", "A", "E", "G" }, Mode.Mixolydian, "fiddle", "mandolin", 112, Style.Acoustic),
    };

    static readonly Dictionary<string, Kind> Where = new()
    {
        ["tulips"] = Kind.Garden, ["sunflowers"] = Kind.Garden, ["roses"] = Kind.Garden, ["lilies"] = Kind.Garden, ["tea"] = Kind.Hills, ["grapes"] = Kind.Hills,
        ["bluebells"] = Kind.Garden, ["poppies"] = Kind.Sea, ["palace"] = Kind.City, ["fair"] = Kind.Fair, ["desert"] = Kind.Hills,
        ["fishmarket"] = Kind.Sea, ["noodles"] = Kind.City, ["cheese"] = Kind.Indoors, ["chocolate"] = Kind.Indoors, ["roofs"] = Kind.City, ["spices"] = Kind.Fair,
        ["wintermarket"] = Kind.Snow, ["canals"] = Kind.Sea, ["station"] = Kind.City, ["fondue"] = Kind.Snow, ["aqueduct"] = Kind.Garden,
        ["telescope"] = Kind.Night, ["comet"] = Kind.Night, ["icecave"] = Kind.Snow, ["midnightsun"] = Kind.Hills, ["frozenfalls"] = Kind.Snow, ["saltmirror"] = Kind.Night,
        ["eclipse"] = Kind.Night, ["hotsprings"] = Kind.Snow, ["whale"] = Kind.Sea, ["clouds"] = Kind.Hills, ["fallingstars"] = Kind.Night,
        ["harbour"] = Kind.Sea, ["beachfire"] = Kind.Sea, ["bigwheel"] = Kind.Fair, ["theatre"] = Kind.City, ["dolphins"] = Kind.Sea, ["maskedball"] = Kind.Indoors,
        ["lagoon"] = Kind.Sea, ["midsummer"] = Kind.Fair, ["whitevillage"] = Kind.Hills, ["steamer"] = Kind.City, ["grotto"] = Kind.Night,
    };

    // Chords to walk along to: four ways for the first half, and four for the second.
    static readonly string[] First =
    {
        "I V vi IV I V IV,V I", "I iii IV V I iii IV,V I", "I IV vi V I IV V I", "I vi IV V I vi ii,V I",
    };
    static readonly string[] Second =
    {
        "IV V iii vi ii V I V", "vi IV I V vi IV ii V", "IV I V vi IV I ii V", "vi iii IV I ii vi IV V",
    };

    static readonly Dictionary<string, TrackSpec> ByTrip = Journeys.All.SelectMany(t => t.Trips.Select((trip, i) => (trip.Id, Track: Tune(t.Key, trip.Title, Where.GetValueOrDefault(trip.Id, Kind.Garden), i)))).ToDictionary(x => x.Id, x => x.Track);

    static readonly Dictionary<string, TrackSpec[]> ByGirl = Who.Keys.ToDictionary(k => k, k => new[]
    {
        Tune(k, $"A Walk with {Cap(k)}", k is "vesna" ? Kind.Fair : Kind.Garden, 11), Tune(k, $"{Cap(k)} after Dark", Kind.Night, 12), Tune(k, $"Supper at {Cap(k)}'s", Kind.Indoors, 13),
    });

    /// <summary>All of them, for checking.</summary>
    public static IEnumerable<TrackSpec> All => ByTrip.Values.Concat(ByGirl.Values.SelectMany(t => t));

    static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    static TrackSpec Tune(string who, string name, Kind where, int n)
    {
        var v = Who[who];
        // In three where people dance or rock on the water; Hanne does it wherever she can.
        bool three = where == Kind.Sea && n % 2 == 0 || who == "hanne" && n % 3 != 1 || where == Kind.Indoors && n % 2 == 1;
        int bpm = v.Bpm + where switch { Kind.Fair => 12, Kind.City => 4, Kind.Night => -14, Kind.Snow => -8, Kind.Indoors => -6, Kind.Sea => -4, _ => 0 } + n % 3 * 2;
        var (accomp, bass, groove, options) = where switch
        {
            Kind.Garden => ("fingerpick", "upright", "shaker", "sparkle:glock"),
            Kind.Sea => ("harp", "upright", "none", "pad:oochoir"),
            Kind.City => ("pianoflow", "upright", "brush", ""),
            Kind.Snow => ("pianoarp", "cello", "none", "sparkle:glock pad:oochoir"),
            Kind.Night => ("harp", "cello", "none", "pad:oochoir sparkle:celesta counter:none"),
            Kind.Fair => ("strum", "folk", "tamb", ""),
            Kind.Hills => ("harp", "cello", "orch", ""),
            _ => ("pianoflow", "upright", "brush", "counter:none"),
        };
        if (three) (accomp, bass, groove) = where is Kind.Fair or Kind.City or Kind.Indoors ? ("waltz", "waltzbass", "waltz") : (accomp, bass, "none");
        if (who == "vesna" && where is Kind.Garden or Kind.Hills) (accomp, bass, groove) = ("strum", "folk", "folk");
        // (Ilse's tune is the celesta: nothing else twinkles over it.)
        if (who == "ilse") options = options.Replace("sparkle:celesta", "").Replace("sparkle:glock", "");
        bool minor = name is "The comet" or "Eclipse over the dunes" or "The masked ball" or "The blue cave";
        var (a, b) = minor ? ("i bVI bIII bVII i bVI iv,V i", "bVI bVII i i bVI bVII iv V") : (First[(n + who.Length) % 4], Second[(n * 3 + who.Length) % 4]);
        return new TrackSpec(name, v.Style, v.Keys[n % 4], minor ? Mode.Minor : where is Kind.Night or Kind.Hills || who != "ilse" && who != "vesna" ? v.Mode : who == "vesna" && n % 2 == 0 ? Mode.Major : v.Mode,
            bpm, three ? 3 : 4, a, b, v.Lead, v.LeadB, accomp, bass, groove, Moods.Company, options.Trim(), 900 + n);
    }

    /// <summary>The tune for what the farmer's doing with somebody just now, or null.</summary>
    public static TrackSpec? For(MusicContext ctx) =>
        ctx.Trip != null && ByTrip.TryGetValue(ctx.Trip, out var there) ? there
        : ctx.With != null && ByGirl.TryGetValue(ctx.With, out var hers) ? hers[ctx.Indoors ? 2 : ctx.Slot is Moods.Night or Moods.Evening ? 1 : 0]
        : null;
}
