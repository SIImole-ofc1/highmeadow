namespace Highmeadow.Audio.Music;

/// <summary>
/// Writes a whole piece from a <see cref="TrackSpec"/>: an intro, a main theme (A) heard three
/// times with growing arrangements, a contrasting middle (B), and an ending that slows to a
/// held chord. Melodies are built from short motifs that repeat and answer each other, lean on
/// chord tones on the strong beats, and close their phrases with proper cadences.
/// </summary>
public sealed class Composer
{
    enum Kind { Intro, A, A2, B, A3, B2, A4, Outro, Final }

    sealed class Section
    {
        public Kind Kind;
        public int Bar;
        public int Bars;
        public float Energy;
        public Chord[][] Chords = Array.Empty<Chord[]>();
    }

    enum Anchor { Home, Same, Continue, Sequence }
    enum Cadence { None, Half, Full }

    /// <summary>A short musical idea: rhythm (in sixteenths from its start) and the shape of its line (in scale steps).</summary>
    sealed class Motif
    {
        public List<(int Step, int Len)> Rhythm = new();
        public List<int> Contour = new();
        /// <summary>Notes that restart from the unit's anchor (plus an offset) instead of following the previous note.</summary>
        public Dictionary<int, int> Restart = new();
    }

    sealed class Unit
    {
        public required Motif M;
        public Anchor A;
        public int Ref, Shift;
        public Cadence End;
    }

    /// <summary>An eight-bar theme: four two-bar units.</summary>
    sealed class Theme
    {
        public readonly List<Unit> Units = new();
        public int StartDeg;
    }

    /// <summary>A melody note as written: when (in sixteenths from the section start), how long, which scale degree.</summary>
    record struct MNote(int Step, int Len, int Deg, float Vel, bool Strong, bool PhraseEnd);

    readonly TrackSpec _t;
    readonly Random _r;
    readonly Key _key;
    readonly int _meter, _bar;
    readonly Style _style;
    readonly bool _dark;
    readonly Dictionary<string, string> _opt;
    readonly List<Section> _sections = new();
    readonly List<(int Step, int Len, Chord Chord)> _harmony = new();
    Chord[][] _progA = null!, _progB = null!;
    Theme _themeA = null!, _themeB = null!;

    Part _lead = null!, _leadB = null!, _bass = null!, _accomp = null!;
    Part? _counter, _pad, _drums, _sparkle, _harmonyPart, _perc;
    Inst _leadI, _leadBI, _accompI, _counterI;
    string _accompKind = "", _accompKindB = "", _bassKind = "", _groove = "";
    int _lofiBassShape;

    Composer(TrackSpec t)
    {
        _t = t;
        _r = new Random(Song.StableHash(t.Name) ^ t.Seed);
        _key = new Key(TrackSpec.TonicOf(t.Key), t.Mode);
        _meter = t.Meter;
        _bar = _meter * 4;
        // Dark fantasy is written like the orchestral pieces, with its own band, hall and habits.
        _dark = t.Style == Style.Dark;
        _style = _dark ? Style.Orchestral : t.Style;
        _opt = TrackSpec.ParseOptions(t.Options);
    }

    public static Song Compose(TrackSpec t)
    {
        // The calm piano pieces are written out by hand.
        if (t.Style == Style.Calm) return Calm.Write(t);
        // And so is the music of the castles and crypts.
        if (Dread.Has(t.Name)) return Dread.Write(t);
        var c = new Composer(t);
        return c.Write();
    }

    string Opt(string key, string fallback) => _opt.TryGetValue(key, out var v) ? v : fallback;
    double OptNum(string key, double fallback) =>
        _opt.TryGetValue(key, out var v) && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) ? d : fallback;

    T Pick<T>(IReadOnlyList<T> list) => list[_r.Next(list.Count)];
    bool Chance(double p) => _r.NextDouble() < p;

    // ───────────────────────── Form ─────────────────────────

    Song Write()
    {
        _progA = ParseProgression(_t.ProgA);
        _progB = ParseProgression(_t.ProgB);
        double barSeconds = _meter * 60.0 / _t.Bpm;
        bool longForm = 41 * barSeconds < 108;

        var plan = new List<(Kind, int, float)>
        {
            (Kind.Intro, 4, 0.35f), (Kind.A, 8, 0.6f), (Kind.A2, 8, 0.8f), (Kind.B, 8, 0.78f), (Kind.A3, 8, 1f),
        };
        if (longForm)
        {
            plan.Add((Kind.B2, 8, 0.82f));
            plan.Add((Kind.A4, 8, 0.92f));
        }
        plan.Add((Kind.Outro, 4, 0.5f));
        plan.Add((Kind.Final, barSeconds < 2.2 ? 2 : 1, 0.4f));

        int bar = 0;
        foreach (var (kind, bars, energy) in plan)
        {
            var s = new Section { Kind = kind, Bar = bar, Bars = bars, Energy = energy };
            s.Chords = kind switch
            {
                Kind.Intro => _progA[..4],
                Kind.B or Kind.B2 => _progB,
                Kind.Outro => _progA[4..],
                Kind.Final => Enumerable.Repeat(new[] { FinalChord() }, bars).ToArray(),
                _ => _progA,
            };
            _sections.Add(s);
            for (int b = 0; b < bars; b++)
            {
                var chords = s.Chords[b];
                int each = _bar / chords.Length;
                for (int k = 0; k < chords.Length; k++)
                    _harmony.Add(((bar + b) * _bar + k * each, each, chords[k]));
            }
            bar += bars;
        }
        int totalBars = bar;
        double beats = totalBars * _meter;

        bool rit = _style != Style.Chiptune;
        var outro = _sections.First(s => s.Kind == Kind.Outro);
        double ritFrom = (outro.Bar + 2) * _meter, finalAt = (outro.Bar + outro.Bars) * _meter;
        double swing = OptNum("swing", _style == Style.Lofi ? 0.57 : 0.5);
        double unit = _style == Style.Lofi ? 0.5 : 1;
        var map = new TimeMap(_t.Bpm, beats + 8, b =>
        {
            if (!rit) return b >= finalAt ? 1.25 : 1;
            if (b >= finalAt) return 1.5;
            if (b >= ritFrom) return 1 + 0.32 * Math.Pow((b - ritFrom) / (finalAt - ritFrom), 1.6);
            return 1;
        }, swing, unit);

        var song = new Song { Spec = _t, Map = map, Beats = beats };
        foreach (var (st, len, c) in _harmony) song.Chart.Add((st / 4.0, len / 4.0, c));
        SetUpParts(song);
        _themeA = MakeTheme(false);
        _themeB = MakeTheme(true);
        foreach (var s in _sections) WriteSection(s);
        return song;
    }

    Chord FinalChord()
    {
        string tonic = _key.IsMinor ? "i" : "I";
        if (_style == Style.Lofi) tonic += _key.IsMinor ? "9" : "maj9";
        else if (_key.IsMinor && _style == Style.Orchestral && !_dark && Chance(0.4)) tonic = "I"; // a bright last chord
        return Chord.Parse(tonic, _key.Tonic);
    }

    Chord[][] ParseProgression(string text)
    {
        var bars = text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(b => b.Split(',').Select(c => Chord.Parse(c, _key.Tonic)).ToArray())
            .ToArray();
        if (bars.Length != 8) throw new FormatException($"'{_t.Name}' needs 8 bars of chords, not {bars.Length}: {text}");
        return bars;
    }

    Chord ChordAt(int step)
    {
        foreach (var (s, len, c) in _harmony)
            if (step >= s && step < s + len) return c;
        return _harmony[^1].Chord;
    }

    // ───────────────────────── The band ─────────────────────────

    /// <summary>An instrument and the range its melodies use.</summary>
    record struct Inst(string Name, int Low, int High, bool Legato, bool Folk);

    internal static Voice MakeVoice(string name) => name switch
    {
        "panpipes" => new Wind { Harmonics = new[] { 1f, 0.05f, 0.16f, 0.02f, 0.05f }, Breath = 0.11f, Chiff = 0.34f, Attack = 0.03f, Release = 0.12f, Vibrato = 0.05f, VibDelay = 0.5f, RefPitch = 74 },
        "trumpet" => new Horn { Attack = 0.035f, Release = 0.1f, Bright = 2.1f, RefPitch = 66 },
        "flute" => Wind.Flute(),
        "whistle" => Wind.Whistle(),
        "ocarina" => Wind.Ocarina(),
        "softlead" => Wind.SoftLead(),
        "clarinet" => Wind.Clarinet(),
        "oboe" => Wind.Oboe(),
        "accordion" => Wind.Accordion(),
        "fiddle" => Bowed.Fiddle(),
        "violins" => Bowed.Section(),
        "cello" => Bowed.Cello(),
        "strings" => Bowed.Section(),
        "pad" => Bowed.Pad(),
        "horn" => new Horn(),
        "choir" => new Choir(),
        "oochoir" => new Choir { Vowel = 1 },
        "mandolin" => new Pluck { Bright = 0.85f, Sustain = 1.1f, Body = 0.25f, BodyHz = 320, Position = 0.11f, RefPitch = 74 },
        "guitar" => new Pluck { Bright = 0.5f, Sustain = 2.6f, Body = 0.35f, BodyHz = 105, Position = 0.17f, RefPitch = 62 },
        "steel" => new Pluck { Bright = 0.72f, Sustain = 2.2f, Body = 0.3f, BodyHz = 115, Position = 0.13f, RefPitch = 60 },
        "nylon" => new Pluck { Bright = 0.38f, Sustain = 2.4f, Body = 0.45f, BodyHz = 100, Position = 0.2f, RefPitch = 62 },
        "lofiguitar" => new Pluck { Bright = 0.3f, Sustain = 1.4f, Body = 0.45f, BodyHz = 120, Release = 0.06f, Position = 0.22f, RefPitch = 62 },
        "harp" => new Pluck { Bright = 0.42f, Sustain = 4.5f, Body = 0.12f, BodyHz = 180, Position = 0.32f, Release = 0.9f, RefPitch = 67 },
        // The dark fantasy band.
        "ensemble" => new Bowed { Players = 4, Attack = 0.32f, Release = 0.9f, Bright = 0.34f, Vibrato = 0.08f, Detune = 12, Noise = 0.006f, RefPitch = 62 },
        "drone" => new Bowed { Players = 2, Attack = 1.1f, Release = 1.6f, Bright = 0.2f, Vibrato = 0.03f, Detune = 8, Noise = 0.003f, RefPitch = 48 },
        "voice" => new Choir { Attack = 0.14f, Release = 0.55f },
        "felt" => new Piano { Bright = 0.24f, Hammer = 0.008f, Decay = 1.3f, Release = 0.4f },
        "lute" => new Pluck { Bright = 0.5f, Sustain = 2.2f, Body = 0.4f, BodyHz = 150, Position = 0.16f, Release = 0.3f, RefPitch = 62 },
        "duduk" => new Wind { Duty = 0.3f, Cutoff = 3.2f, Formant = 0.8f, FormantHz = 650, Breath = 0.02f, Chiff = 0.02f, Attack = 0.09f, Release = 0.2f, Vibrato = 0.11f, VibHz = 4.6f, VibDelay = 0.35f, RefPitch = 62 },
        "altoflute" => new Wind { Harmonics = new[] { 1f, 0.16f, 0.05f, 0.02f }, Breath = 0.06f, Chiff = 0.07f, Attack = 0.08f, Release = 0.18f, Vibrato = 0.07f, VibDelay = 0.4f, RefPitch = 70 },
        "glass" => new Mallet { Modes = new[] { (1f, 1f, 1f), (2.0f, 0.22f, 0.6f), (3.0f, 0.09f, 0.4f), (5.4f, 0.04f, 0.2f) }, Decay = 3.6f, Click = 0.01f, Attack = 0.004f, RefPitch = 76 },
        "pizz" => new Pluck { Bright = 0.32f, Sustain = 0.55f, Body = 0.5f, BodyHz = 260, Position = 0.25f, Release = 0.05f, RefPitch = 55 },
        "upright" => new Pluck { Bright = 0.22f, Sustain = 1.8f, Body = 0.5f, BodyHz = 85, Thump = 0.55f, Position = 0.28f, Release = 0.07f, RefPitch = 38 },
        "folkbass" => new Pluck { Bright = 0.32f, Sustain = 1.6f, Body = 0.35f, BodyHz = 95, Thump = 0.4f, Position = 0.2f, Release = 0.06f, RefPitch = 40 },
        "piano" => new Piano(),
        "softpiano" => new Piano { Bright = 0.38f, Hammer = 0.02f },
        "epiano" => new EPiano(),
        "vibes" => Mallet.Vibes(),
        "kalimba" => Mallet.Kalimba(),
        "musicbox" => Mallet.MusicBox(),
        "celesta" => Mallet.Celesta(),
        "glock" => Mallet.Glock(),
        "marimba" => Mallet.Marimba(),
        "bell" => Mallet.Bell(),
        "sub" => new SubBass(),
        "pulse12" => new Chip { Wave = ChipWave.Pulse12, RefPitch = 74 },
        "pulse25" => new Chip { Wave = ChipWave.Pulse25, RefPitch = 74 },
        "pulse50" => new Chip { Wave = ChipWave.Pulse50, Sustain = 0.45f, RefPitch = 72 },
        "pulse25scoop" => new Chip { Wave = ChipWave.Pulse25, Scoop = 1, RefPitch = 74 },
        "tri" => new Chip { Wave = ChipWave.Triangle, Vibrato = 0, RefPitch = 45 },
        "trilead" => new Chip { Wave = ChipWave.Triangle, Vibrato = 0.25f, RefPitch = 67 },
        _ => throw new FormatException("Unknown instrument: " + name),
    };

    static Inst Info(string name) => name switch
    {
        "flute" => new(name, 72, 93, true, true),
        "whistle" => new(name, 74, 93, true, true),
        "ocarina" => new(name, 67, 88, true, false),
        "softlead" => new(name, 67, 86, true, false),
        "clarinet" => new(name, 58, 81, true, false),
        "oboe" => new(name, 64, 84, true, false),
        "accordion" => new(name, 62, 84, true, true),
        "fiddle" => new(name, 67, 90, true, true),
        "violins" => new(name, 67, 90, true, false),
        "cello" => new(name, 48, 69, true, false),
        "horn" => new(name, 53, 74, true, false),
        "choir" or "oochoir" => new(name, 60, 77, true, false),
        "mandolin" => new(name, 67, 88, false, true),
        "guitar" or "nylon" or "steel" => new(name, 59, 81, false, false),
        "lofiguitar" => new(name, 59, 79, false, false),
        "harp" => new(name, 62, 88, false, false),
        "ensemble" => new(name, 60, 84, true, false),
        "voice" => new(name, 62, 79, true, false),
        "felt" => new(name, 60, 86, false, false),
        "lute" => new(name, 57, 81, false, false),
        "duduk" => new(name, 55, 76, true, false),
        "altoflute" => new(name, 64, 86, true, false),
        "glass" => new(name, 67, 91, false, false),
        "drone" => new(name, 40, 60, true, false),
        "piano" or "softpiano" => new(name, 64, 88, false, false),
        "epiano" => new(name, 60, 82, false, false),
        "vibes" => new(name, 62, 86, false, false),
        "kalimba" => new(name, 64, 86, false, false),
        "musicbox" or "celesta" => new(name, 72, 96, false, false),
        "glock" => new(name, 79, 103, false, false),
        "marimba" => new(name, 60, 84, false, false),
        "bell" => new(name, 64, 84, false, false),
        "pulse12" or "pulse25" or "pulse50" or "pulse25scoop" => new(name, 67, 91, false, false),
        "trilead" => new(name, 60, 81, false, false),
        _ => new(name, 60, 84, false, false),
    };

    float Send(float acoustic, float orchestral, float chip, float lofi) => _style switch
    {
        Style.Orchestral => orchestral,
        Style.Chiptune => chip,
        Style.Lofi => lofi,
        _ => acoustic,
    };

    void SetUpParts(Song song)
    {
        _leadI = Info(_t.Lead);
        _leadBI = Info(_t.LeadB);
        _lead = new Part("lead", MakeVoice(_t.Lead)) { Send = Send(0.3f, 0.5f, 0.14f, 0.32f), Gain = 1f, Humanize = 0.005f };
        _leadB = _t.LeadB == _t.Lead ? _lead : new Part("leadB", MakeVoice(_t.LeadB)) { Pan = 0.06f, Send = Send(0.3f, 0.5f, 0.14f, 0.32f), Gain = 0.95f, Humanize = 0.005f };
        song.Parts.Add(_lead);
        if (_leadB != _lead) song.Parts.Add(_leadB);
        if (_style == Style.Chiptune)
        {
            _lead.EchoBeats = 0.75;
            _lead.EchoGain = 0.3f;
            _lead.Humanize = 0;
            _leadB.EchoBeats = 0.75;
            _leadB.EchoGain = 0.3f;
            _leadB.Humanize = 0;
        }
        if (_style == Style.Lofi)
        {
            _lead.Late = 0.012f;
            _leadB.Late = 0.012f;
            _lead.Humanize = 0.01f;
            _leadB.Humanize = 0.01f;
        }

        _accompKind = _t.Accomp;
        _accompKindB = Opt("accb", _accompKind);
        string accompVoice = Opt("keys", _accompKind switch
        {
            "fingerpick" => "nylon",
            "strum" => "steel",
            "pianoarp" or "pianoflow" or "pianoblock" or "waltz" => "piano",
            "harp" => "harp",
            "pizz" => "pizz",
            "strings" => "strings",
            "ensemble" => "ensemble",
            "drone" => "drone",
            "lute" => "lute",
            "chiparp" => "pulse12",
            "chipchords" => "pulse25",
            "lofikeys" or "lofipad" => "epiano",
            "malletarp" => "marimba",
            "lofiguitar" => "lofiguitar",
            _ => "piano",
        });
        _accompI = Info(accompVoice);
        _accomp = new Part("accomp", MakeVoice(accompVoice))
        {
            Pan = _accompKind is "fingerpick" or "strum" or "lofiguitar" ? -0.28f : _accompKind == "harp" ? 0.3f : 0,
            Send = Send(0.25f, 0.5f, 0.1f, 0.25f),
            Gain = _accompKind switch { "strings" => 0.5f, "ensemble" => 0.46f, "drone" => 0.5f, "chiparp" => 0.34f, "chipchords" => 0.36f, "lofipad" => 0.5f, _ => 0.62f },
            Humanize = _style == Style.Chiptune ? 0 : 0.007f,
            Late = _style == Style.Lofi ? 0.018f : 0,
        };
        song.Parts.Add(_accomp);

        _bassKind = _t.Bass;
        if (_bassKind != "none")
        {
            string bassVoice = _bassKind switch
            {
                "upright" or "lofiupright" or "waltzbass" => "upright",
                "folk" => "folkbass",
                "cello" => "cello",
                "pizzbass" => "pizz",
                "chip" or "chipdrive" => "tri",
                "sub" => "sub",
                _ => "upright",
            };
            _bass = new Part("bass", MakeVoice(bassVoice))
            {
                Send = Send(0.06f, 0.3f, 0.02f, 0.04f),
                Gain = _bassKind switch { "cello" => 0.7f, "chip" or "chipdrive" => 0.55f, "sub" => 0.85f, _ => 0.82f },
                Humanize = _style == Style.Chiptune ? 0 : 0.006f,
            };
            song.Parts.Add(_bass);
        }
        else _bass = new Part("bass", new SubBass());
        _lofiBassShape = _r.Next(3);

        string counter = Opt("counter", _dark ? (_leadI.Name == "cello" ? "violins" : "cello") : _style switch
        {
            Style.Acoustic => _leadI.Low >= 64 ? "cello" : "flute",
            Style.Orchestral => _leadI.Name == "horn" ? "cello" : "horn",
            Style.Lofi => "none",
            _ => "none",
        });
        if (counter != "none")
        {
            _counterI = Info(counter);
            _counter = new Part("counter", MakeVoice(counter)) { Pan = -0.3f, Send = Send(0.3f, 0.5f, 0.12f, 0.3f), Gain = 0.48f };
            song.Parts.Add(_counter);
        }

        string pad = Opt("pad", _dark ? "drone" : _style == Style.Orchestral && _accompKind != "strings" ? "pad" : "none");
        if (pad != "none")
        {
            _pad = new Part("pad", MakeVoice(pad)) { Send = 0.5f, Gain = pad is "choir" or "oochoir" ? 0.32f : 0.36f, Humanize = 0.01f };
            song.Parts.Add(_pad);
        }

        string sparkle = Opt("sparkle", _style == Style.Orchestral && !_dark ? "celesta" : "none");
        if (sparkle != "none")
        {
            _sparkle = new Part("sparkle", MakeVoice(sparkle)) { Pan = 0.42f, Send = 0.5f, Gain = 0.3f };
            song.Parts.Add(_sparkle);
        }

        if (_style == Style.Chiptune)
        {
            _harmonyPart = new Part("harmony", MakeVoice(Opt("harmony", "pulse12"))) { Pan = -0.25f, Send = 0.12f, Gain = 0.42f, Humanize = 0 };
            song.Parts.Add(_harmonyPart);
        }

        _groove = _t.Groove;
        if (_groove != "none")
        {
            var kit = _style switch
            {
                Style.Chiptune => KitStyle.Chip,
                Style.Lofi => KitStyle.Lofi,
                Style.Orchestral => KitStyle.Orchestral,
                _ => KitStyle.Acoustic,
            };
            _drums = new Part("drums", new Drums(kit)) { Send = Send(0.14f, 0.35f, 0.05f, 0.1f), Gain = _style == Style.Lofi ? 0.62f : 0.55f };
            song.Parts.Add(_drums);
        }
        if (_style == Style.Orchestral || Opt("perc", "") == "orch")
        {
            _perc = new Part("perc", new Drums(KitStyle.Orchestral)) { Send = 0.45f, Gain = 0.5f };
            song.Parts.Add(_perc);
        }
    }

    // ───────────────────────── Sections ─────────────────────────

    void WriteSection(Section s)
    {
        int start = s.Bar * _bar;
        switch (s.Kind)
        {
            case Kind.A:
                Melody(_lead, _leadI, _themeA, s, 0);
                break;
            case Kind.A2:
                Melody(_lead, _leadI, _themeA, s, 1);
                Counter(s);
                Harmony(s);
                break;
            case Kind.B:
                Melody(_leadB, _leadBI, _themeB, s, 0);
                if (_style == Style.Orchestral) Counter(s);
                break;
            case Kind.B2:
                Melody(_leadB, _leadBI, _themeB, s, 1);
                Counter(s);
                Harmony(s);
                break;
            case Kind.A3:
                Melody(_lead, _leadI, _themeA, s, 2);
                if (_leadB != _lead && _style != Style.Chiptune && _style != Style.Lofi) Melody(_leadB, _leadBI, _themeA, s, 0, 0.5f);
                Counter(s);
                Harmony(s);
                break;
            case Kind.A4:
                Melody(_lead, _leadI, _themeA, s, 1);
                Counter(s);
                Harmony(s);
                break;
            case Kind.Outro:
                OutroMelody(s);
                break;
            case Kind.Final:
                FinalNotes(s);
                break;
        }

        for (int b = 0; b < s.Bars; b++)
        {
            int barStep = start + b * _bar;
            var chords = s.Chords[b];
            if (s.Kind == Kind.Final) break;
            bool introQuiet = s.Kind == Kind.Intro && b < 2;
            Accompany(s, b, barStep, chords);
            if (!(introQuiet && _style is Style.Acoustic or Style.Lofi)) Bass(s, b, barStep, chords);
            Pad(s, b, barStep, chords);
            Groove(s, b, barStep);
        }
        Percussion(s);
        Sparkle(s);
    }

    // ───────────────────────── Melody ─────────────────────────

    static List<(int Step, int Len)> Rhythm(string text, int offset)
    {
        var list = new List<(int, int)>();
        int at = offset;
        foreach (var tok in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            bool rest = tok[0] == 'r';
            int len = int.Parse(rest ? tok[1..] : tok);
            if (!rest) list.Add((at, len));
            at += len;
        }
        return list;
    }

    string[] OpenPool(bool b)
    {
        if (_meter == 3)
            return _style switch
            {
                Style.Chiptune => new[] { "2 2 2 2 4", "4 2 2 4", "2 2 4 2 2", "4 4 2 2" },
                Style.Orchestral => new[] { "8 4", "6 2 4", "4 4 4", "4 8" },
                _ => new[] { "4 4 4", "6 2 4", "4 2 2 4", "2 2 4 4", "8 4", "4 6 2" },
            };
        return _style switch
        {
            Style.Chiptune => b
                ? new[] { "4 4 4 4", "6 2 4 4", "8 4 4", "4 2 2 8" }
                : new[] { "2 2 2 2 4 4", "2 2 4 2 2 4", "1 1 2 2 2 4 4", "3 3 2 4 4", "4 2 2 4 4", "2 4 2 4 4" },
            Style.Orchestral => b
                ? new[] { "4 4 4 4", "6 2 4 4", "4 2 2 8" }
                : new[] { "8 4 4", "6 2 8", "12 4", "4 4 8", "6 2 4 4" },
            Style.Lofi => b
                ? new[] { "4 4 8", "r4 4 4 4", "6 2 8", "4 2 2 8" }
                : new[] { "r2 2 4 r2 6", "3 3 4 r2 4", "r4 2 2 4 4", "6 4 6", "r2 4 2 8", "4 r2 2 8" },
            _ => b
                ? new[] { "8 4 4", "6 2 8", "4 4 8", "4 4 4 4" }
                : new[] { "4 4 4 4", "6 2 4 4", "4 2 2 4 4", "2 2 4 4 4", "4 6 2 4", "2 4 2 4 4", "4 2 2 2 2 4" },
        };
    }

    string[] ClosePool()
    {
        if (_meter == 3) return new[] { "4 8", "12", "8 r4", "2 2 8" };
        return _style switch
        {
            Style.Orchestral => new[] { "16", "12 r4", "8 8", "4 12" },
            Style.Lofi => new[] { "4 12", "r2 6 8", "8 r8", "2 2 12", "4 4 r8" },
            Style.Chiptune => new[] { "4 4 8", "8 8", "2 2 4 8", "4 4 4 r4" },
            _ => new[] { "4 4 8", "8 8", "6 2 8", "4 8 r4", "12 r4", "2 2 4 8", "4 4 4 r4" },
        };
    }

    string[] CadencePool() => _meter == 3
        ? new[] { "12", "4 8" }
        : _style == Style.Lofi ? new[] { "4 12", "16" } : new[] { "16", "4 12", "8 8", "12 r4" };

    List<int> Contour(int count, int shape)
    {
        var c = new List<int>(count) { 0 };
        int leap = 0;
        for (int i = 1; i < count; i++)
        {
            float x = i / (float)Math.Max(1, count - 1);
            int dir = shape switch
            {
                0 => x < 0.55f ? 1 : -1,     // an arch
                1 => -1,                     // falling
                2 => 1,                      // rising
                3 => x < 0.45f ? -1 : 1,     // a valley
                _ => i % 3 == 0 ? -1 : 1,    // a wave
            };
            if (Chance(0.2)) dir = -dir;
            double roll = _r.NextDouble();
            int size = roll < 0.56 ? 1 : roll < 0.8 ? 2 : roll < 0.9 ? 0 : _r.Next(3, 5);
            if (leap != 0)
            {
                // After a leap, step back the other way: the gap gets filled.
                dir = -Math.Sign(leap);
                size = 1;
            }
            leap = size >= 3 ? dir * size : 0;
            c.Add(dir * size);
        }
        return c;
    }

    Motif MakeMotif(string bar1, string bar2, bool pickup)
    {
        var m = new Motif();
        if (pickup)
        {
            if (Chance(0.5)) m.Rhythm.Add((-2, 2));
            else
            {
                m.Rhythm.Add((-4, 2));
                m.Rhythm.Add((-2, 2));
            }
        }
        m.Rhythm.AddRange(Rhythm(bar1, 0));
        m.Rhythm.AddRange(Rhythm(bar2, _bar));
        m.Contour = Contour(m.Rhythm.Count, _r.Next(5));
        if (pickup)
        {
            // The pickup climbs into the first downbeat.
            int lead = m.Rhythm.Count(n => n.Step < 0);
            m.Restart[lead] = 0;
            for (int i = 1; i < lead; i++) m.Contour[i] = 1;
        }
        return m;
    }

    Theme MakeTheme(bool b)
    {
        var th = new Theme();
        var open = OpenPool(b);
        var close = ClosePool();
        bool pickup = _style != Style.Orchestral && Chance(b ? 0.25 : 0.35);
        var idea = MakeMotif(Pick(open), Pick(close), pickup);
        th.StartDeg = b ? Pick(new[] { 4, 5, 7 }) : Pick(new[] { 2, 4, 0, 4 });
        bool sentence = Chance(0.45);
        th.Units.Add(new Unit { M = idea, A = Anchor.Home });
        if (sentence)
        {
            th.Units.Add(new Unit { M = idea, A = Anchor.Sequence, Ref = 0, Shift = Pick(new[] { 1, 1, 2, -1 }) });
            // Continuation: the idea's first bar twice, climbing.
            var frag = new Motif();
            var first = idea.Rhythm.Where(n => n.Step >= 0 && n.Step < _bar).ToList();
            int firstIndex = idea.Rhythm.FindIndex(n => n.Step >= 0);
            var firstContour = idea.Contour.Skip(firstIndex).Take(first.Count).ToList();
            frag.Rhythm.AddRange(first);
            frag.Contour.AddRange(firstContour);
            frag.Rhythm.AddRange(first.Select(n => (n.Step + _bar, n.Len)));
            frag.Contour.AddRange(firstContour);
            frag.Restart[0] = 1;
            frag.Restart[first.Count] = 2;
            th.Units.Add(new Unit { M = frag, A = Anchor.Sequence, Ref = 0, Shift = 0 });
            var cad = MakeMotif(Pick(OpenPool(false)), Pick(CadencePool()), false);
            th.Units.Add(new Unit { M = cad, A = Anchor.Continue, End = b ? Cadence.Half : Cadence.Full });
        }
        else
        {
            var contrast = MakeMotif(Pick(open), Pick(close), false);
            th.Units.Add(new Unit { M = contrast, A = Anchor.Continue, End = Cadence.Half });
            th.Units.Add(new Unit { M = idea, A = Anchor.Same, Ref = 0 });
            var answer = new Motif();
            var bar1 = contrast.Rhythm.Where(n => n.Step < _bar).ToList();
            answer.Rhythm.AddRange(bar1);
            answer.Rhythm.AddRange(Rhythm(Pick(CadencePool()), _bar));
            answer.Contour = contrast.Contour.Take(bar1.Count).ToList();
            answer.Contour.AddRange(Contour(answer.Rhythm.Count - bar1.Count + 1, 1).Skip(1));
            th.Units.Add(new Unit { M = answer, A = Anchor.Continue, End = b ? Cadence.Half : Cadence.Full });
        }
        return th;
    }

    bool IsStrong(int step) => step % _bar == 0 || _meter == 4 && step % _bar == 8;

    /// <summary>Finds a chord tone near a degree, looking first in the direction the line is going.</summary>
    int Snap(int deg, Chord c, int home, int dir, bool sevenths)
    {
        int d0 = dir >= 0 ? 1 : -1;
        for (int d = 0; d <= 3; d++)
        {
            int a = deg + d * d0, b = deg - d * d0;
            if (Fits(a)) return a;
            if (Fits(b)) return b;
        }
        return deg;

        bool Fits(int g)
        {
            int p = _key.Pitch(g, home);
            return sevenths ? c.Has(p) : c.IsTriadTone(p);
        }
    }

    int CadenceDeg(int prev, Chord c, int home, bool full)
    {
        int best = prev, bestScore = int.MaxValue;
        for (int g = prev - 5; g <= prev + 5; g++)
        {
            int p = _key.Pitch(g, home);
            if (!c.IsTriadTone(p)) continue;
            int m7 = ((g % 7) + 7) % 7;
            int score = Math.Abs(g - prev) * 2;
            if (full) score += m7 == 0 ? 0 : m7 == 2 ? 5 : 12;
            else score += m7 is 4 or 1 ? 0 : 6;
            if (score < bestScore)
            {
                bestScore = score;
                best = g;
            }
        }
        return best;
    }

    /// <summary>Writes a theme over eight bars of chords, as scale degrees.</summary>
    List<MNote> Realize(Theme th, Func<int, Chord> chordAt, int home, int lo, int hi, int lift)
    {
        var notes = new List<MNote>();
        var anchors = new int[th.Units.Count];
        int deg = th.StartDeg + lift;
        int pendingLeap = 0;
        for (int u = 0; u < th.Units.Count; u++)
        {
            var unit = th.Units[u];
            int unitStart = u * 2 * _bar;
            var m = unit.M;
            int anchor = unit.A switch
            {
                Anchor.Home => th.StartDeg + lift,
                Anchor.Same => anchors[unit.Ref],
                Anchor.Sequence => anchors[unit.Ref] + unit.Shift,
                _ => deg + (m.Contour.Count > 0 ? m.Contour[0] : 0),
            };
            if (u == 2 && unit.A == Anchor.Sequence) anchor += lift > 0 ? 0 : 1; // the continuation climbs
            int firstReal = m.Rhythm.FindIndex(n => n.Step >= 0);
            int firstStep = unitStart + m.Rhythm[Math.Max(0, firstReal)].Step;
            anchor = Snap(anchor, chordAt(Math.Max(0, firstStep)), home, 1, false);
            anchors[u] = anchor;

            for (int i = 0; i < m.Rhythm.Count; i++)
            {
                var (st, len) = m.Rhythm[i];
                int step = unitStart + st;
                var chord = chordAt(Math.Max(0, step));
                bool strong = IsStrong(step) || len >= 4 && step % 4 == 0;
                int target;
                if (m.Restart.TryGetValue(i, out int off)) target = anchor + off;
                else if (i == 0) target = m.Rhythm[0].Step < 0 ? anchor - m.Rhythm.Count(n => n.Step < 0) : anchor;
                else target = deg + m.Contour[i];
                if (pendingLeap != 0 && !m.Restart.ContainsKey(i))
                {
                    target = deg - Math.Sign(pendingLeap);
                    pendingLeap = 0;
                }
                if (target > hi) target -= target - hi > 2 ? 7 : 2;
                if (target < lo) target += lo - target > 2 ? 7 : 2;
                int dir = Math.Sign(target - deg);
                if (strong || len >= 3) target = Snap(target, chord, home, dir, _style == Style.Lofi);
                target = Math.Clamp(target, lo - 1, hi + 1);
                int jump = _key.Pitch(target, home) - _key.Pitch(deg, home);
                if (notes.Count > 0 && Math.Abs(jump) == 6) target += jump > 0 ? -1 : 1;
                if (notes.Count > 0 && Math.Abs(target - deg) >= 4) pendingLeap = target - deg;
                deg = target;
                notes.Add(new MNote(step, len, deg, 0.7f, IsStrong(step), false));
            }

            if (unit.End != Cadence.None && notes.Count > 1)
            {
                var last = notes[^1];
                var chord = chordAt(last.Step);
                int g = CadenceDeg(notes[^2].Deg, chord, home, unit.End == Cadence.Full);
                notes[^1] = last with { Deg = g, PhraseEnd = true };
                var pen = notes[^2];
                if (Math.Abs(pen.Deg - g) > 2 && !pen.Strong)
                    notes[^2] = pen with { Deg = g + (unit.End == Cadence.Full && Chance(0.6) ? 1 : -1) };
                deg = g;
            }
            else if (notes.Count > 0) notes[^1] = notes[^1] with { PhraseEnd = u % 2 == 1 };
        }
        return notes;
    }

    /// <summary>Decorates a melody: passing notes between thirds, a turn on repeated notes, folk grace notes.</summary>
    List<(double Beat, double Len, int Deg, float Vel)> Vary(List<MNote> notes, int level, bool folk)
    {
        var outList = new List<(double, double, int, float)>();
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i];
            double beat = n.Step / 4.0, len = n.Len / 4.0;
            if (level >= 1 && i + 1 < notes.Count && n.Len >= 4 && !n.PhraseEnd)
            {
                var next = notes[i + 1];
                int gap = next.Deg - n.Deg;
                bool touching = next.Step == n.Step + n.Len;
                if (touching && Math.Abs(gap) == 2 && Chance(0.45))
                {
                    double half = len / 2;
                    outList.Add((beat, half, n.Deg, n.Vel));
                    outList.Add((beat + half, half, n.Deg + Math.Sign(gap), n.Vel * 0.85f));
                    continue;
                }
                if (touching && gap == 0 && Chance(0.35))
                {
                    double half = len / 2;
                    outList.Add((beat, half, n.Deg, n.Vel));
                    outList.Add((beat + half, half, n.Deg + 1, n.Vel * 0.85f));
                    continue;
                }
            }
            if (level >= 1 && folk && n.Strong && n.Len >= 4 && i > 0 && Chance(0.3))
                outList.Add((beat - 0.09, 0.09, n.Deg + 1, n.Vel * 0.6f));
            outList.Add((beat, len, n.Deg, n.Vel));
        }
        return outList;
    }

    void Melody(Part part, Inst inst, Theme th, Section s, int variation, float level = 1f)
    {
        int home = _key.HomeNear((inst.Low + inst.High) / 2 - 4);
        int lo = Math.Max(_key.DegreeNear(inst.Low, home), -4), hi = Math.Min(_key.DegreeNear(inst.High, home), 10);
        int start = s.Bar * _bar;
        var notes = Realize(th, step => ChordAt(start + Math.Min(step, s.Bars * _bar - 1)), home, lo, hi, 0);
        int octave = 0;
        if (variation >= 2 && _key.Pitch(notes.Max(n => n.Deg), home) + 12 <= inst.High + 2) octave = 12;
        Emit(part, inst, notes, start, home, octave, variation, s.Energy * level, 0);
    }

    void Emit(Part part, Inst inst, List<MNote> notes, int start, int home, int octave, int variation, float energy, int fromStep)
    {
        var shaped = new List<MNote>();
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i];
            int inPhrase = ((n.Step % (4 * _bar)) + 4 * _bar) % (4 * _bar);
            float arch = MathF.Sin(MathF.PI * inPhrase / (4f * _bar));
            float v = 0.56f + 0.12f * arch + (n.Strong ? 0.08f : 0) - (n.Len <= 2 ? 0.06f : 0) + 0.18f * energy;
            if (n.PhraseEnd) v -= 0.05f;
            shaped.Add(n with { Vel = v });
        }
        bool first = true;
        foreach (var (beat, len, deg, vel) in Vary(shaped, variation, inst.Folk))
        {
            double at = start / 4.0 + beat;
            if (beat * 4 < fromStep) continue;
            int pitch = _key.Pitch(deg, home) + octave;
            if (first)
            {
                part.CutAt(at);
                first = false;
            }
            double l = inst.Legato ? len * 0.98 : Math.Max(len * 0.9, Math.Min(len, 0.25));
            if (_style == Style.Chiptune) l = len * 0.85;
            part.Add(at, l, pitch, vel);
        }
    }

    void OutroMelody(Section s)
    {
        // The last half of the main theme, slowing to its final note.
        int home = _key.HomeNear((_leadI.Low + _leadI.High) / 2 - 4);
        int lo = Math.Max(_key.DegreeNear(_leadI.Low, home), -4), hi = Math.Min(_key.DegreeNear(_leadI.High, home), 10);
        int virtualStart = (s.Bar - 4) * _bar;
        var notes = Realize(_themeA, step => _progA[Math.Clamp(step / _bar, 0, 7)][0], home, lo, hi, 0);
        // Only the second half: units 3 and 4, which land on the tonic.
        var kept = notes.Where(n => n.Step >= 4 * _bar - 4).ToList();
        if (kept.Count > 0 && kept[^1].Len < _bar) kept[^1] = kept[^1] with { Len = Math.Max(kept[^1].Len, _bar) };
        Emit(_lead, _leadI, kept, virtualStart, home, 0, 1, s.Energy, 4 * _bar - 4);
    }

    void FinalNotes(Section s)
    {
        int start = s.Bar * _bar;
        double beat = start / 4.0, len = s.Bars * _meter;
        var c = s.Chords[0][0];
        int home = _key.HomeNear((_leadI.Low + _leadI.High) / 2 - 4);
        var lastLead = _lead.Events.Count > 0 ? _lead.Events[^1] : default;
        if (lastLead.Beat + lastLead.Len < beat - 0.01)
            _lead.Add(beat, len * 0.9, _key.Pitch(_key.DegreeNear((int)lastLead.Pitch, home) >= 3 ? 7 : 0, home), 0.55f);
        var v = Voicing.Close(c, 4, 52, 72, null);
        for (int k = 0; k < v.Length; k++) _accomp.Add(beat + k * 0.03, len, v[k], 0.55f - k * 0.03f);
        if (_bassKind != "none") _bass.Add(beat, len, c.RootNear(_bassKind is "chip" or "chipdrive" ? 45 : 38), 0.7f);
        if (_pad != null) foreach (int p in Voicing.Close(c, 3, 55, 72, null)) _pad.Add(beat, len, p, 0.5f);
        if (_drums != null)
        {
            if (_style == Style.Chiptune) _drums.Hit(Drum.Crash, beat, 0.7f);
            else if (_style == Style.Acoustic && _groove is "folk" or "tamb" or "march" or "frame") _drums.Hit(Drum.Kick, beat, 0.6f);
        }
        if (_perc != null)
        {
            _perc.Timpani(beat, c.RootNear(43), 0.55f);
            _perc.Hit(Drum.Swell, beat, 0.35f, 0, 1);
        }
        _sparkle?.Add(beat, 2, c.RootNear(84), 0.4f);
    }

    /// <summary>A second line under the melody, mostly on the chords' thirds and sevenths, moving against it.</summary>
    void Counter(Section s)
    {
        if (_counter == null) return;
        int start = s.Bar * _bar;
        int lo = _counterI.Low, hi = Math.Min(_counterI.High, _counterI.Low + 16);
        int prev = (lo + hi) / 2;
        int half = _meter == 4 ? 8 : 12;
        for (int st = 0; st < s.Bars * _bar; st += half)
        {
            int step = start + st;
            var c = ChordAt(step);
            var options = new List<int> { c.Third, c.Seventh >= 0 ? c.Seventh : c.Fifth, 0 };
            int best = prev, bestCost = int.MaxValue;
            foreach (int iv in options)
            {
                for (int p = c.Above(iv % 12, lo); p <= hi; p += 12)
                {
                    int cost = Math.Abs(p - prev) * 2 + (iv == 0 ? 3 : 0);
                    if (p == prev) cost += 2;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = p;
                    }
                }
            }
            bool tieNext = st + half < s.Bars * _bar && ChordAt(step + half) == c && Chance(0.5);
            int len = tieNext ? half * 2 : half;
            if (st % (4 * _bar) >= 3 * _bar + half) len = half;
            float vel = 0.5f + 0.15f * s.Energy;
            if (_meter == 4 && !tieNext && Chance(0.3))
            {
                // A step on the way to the next note.
                _counter.Add(step / 4.0, 1.9, best, vel);
                int next = best + (Chance(0.5) ? 2 : -1);
                _counter.Add(step / 4.0 + 2, 1.9, _key.InScale(next) ? next : best, vel * 0.9f);
            }
            else _counter.Add(step / 4.0, len / 4.0 - 0.05, best, vel);
            prev = best;
            if (tieNext) st += half;
        }
    }

    /// <summary>For the console tracks: the second channel follows the melody a third (or sixth) below.</summary>
    void Harmony(Section s)
    {
        if (_harmonyPart == null) return;
        double from = s.Bar * _meter, to = (s.Bar + s.Bars) * _meter;
        int home = _key.HomeNear((_leadI.Low + _leadI.High) / 2 - 4);
        foreach (var e in _lead.Events.Where(e => e.Beat >= from - 0.01 && e.Beat < to).ToList())
        {
            int deg = _key.DegreeNear((int)e.Pitch, home);
            var c = ChordAt((int)(e.Beat * 4));
            int below = _key.Pitch(deg - 2, home);
            if (e.Len >= 0.9 && !c.Has(below)) below = _key.Pitch(deg - 5, home);
            if ((int)e.Pitch - below > 10 && e.Len < 0.9) below = _key.Pitch(deg - 2, home);
            _harmonyPart.Add(e.Beat, e.Len, below, e.Vel * 0.8f);
        }
    }

    // ───────────────────────── Accompaniment ─────────────────────────

    int[]? _lastVoicing;

    void Accompany(Section s, int b, int barStep, Chord[] chords)
    {
        string kind = s.Kind is Kind.B or Kind.B2 ? _accompKindB : _accompKind;
        float e = s.Energy;
        double bar = barStep / 4.0;
        int half = _bar / chords.Length;
        for (int k = 0; k < chords.Length; k++)
        {
            var c = chords[k];
            double at = bar + k * half / 4.0;
            double span = half / 4.0;
            switch (kind)
            {
                case "fingerpick": Fingerpick(c, at, span, e); break;
                case "strum": Strum(c, at, span, e, s.Kind == Kind.Intro); break;
                case "pianoarp": PianoArp(c, at, span, e); break;
                case "pianoflow": PianoFlow(c, at, span, e); break;
                case "pianoblock": PianoBlock(c, at, span, e); break;
                case "harp": Harp(c, at, span, e); break;
                case "pizz": Pizz(c, at, span, e); break;
                case "strings": Sustained(_accomp, c, at, span, 0.42f + 0.3f * e, 4, 55, 76); break;
                case "ensemble": Sustained(_accomp, c, at, span, 0.38f + 0.3f * e, 4, 50, 74); break;
                case "drone": Sustained(_accomp, c, at, span, 0.4f + 0.2f * e, 2, 38, 55); break;
                case "lute": Fingerpick(c, at, span, e); break;
                case "chiparp": ChipArp(c, at, span, e); break;
                case "chipchords": ChipChords(c, at, span, e); break;
                case "lofikeys": LofiKeys(c, at, span, e, b); break;
                case "lofipad": LofiPad(c, at, span, e); break;
                case "waltz": Waltz(c, at, span, e); break;
                case "malletarp": MalletArp(c, at, span, e); break;
                case "lofiguitar": LofiGuitar(c, at, span, e); break;
                default: Sustained(_accomp, c, at, span, 0.5f, 3, 55, 72); break;
            }
        }
    }

    void Fingerpick(Chord c, double at, double span, float e)
    {
        var v = Voicing.Guitar(c);
        int bass = v[0], alt = c.RootNear(bass + 7) == bass ? bass + 7 : c.Above(c.Fifth % 12, bass + 1);
        if (alt > bass + 9) alt -= 12;
        if (alt < 38) alt += 12;
        int Top(int i) => v[Math.Min(v.Length - 1, i)];
        double end = at + span;
        float vb = 0.62f + 0.15f * e, vt = 0.45f + 0.15f * e;
        if (_meter == 3)
        {
            Note(_accomp, at, end - at, bass, vb);
            int[] up = { Top(2), Top(3), Top(4), Top(3), Top(2) };
            for (int i = 0; i < up.Length && 0.5 * (i + 1) < span; i++) Note(_accomp, at + 0.5 * (i + 1), end - at - 0.5 * (i + 1), up[i], vt);
            return;
        }
        var pattern = new (double Off, int Which)[]
        {
            (0, -1), (0, 5), (0.5, 2), (1, -2), (1.5, 3), (2, -1), (2.5, 4), (3, -2), (3.5, 3),
        };
        foreach (var (off, which) in pattern)
        {
            if (off >= span - 0.01) break;
            if (e < 0.45f && which >= 0 && off % 1 != 0 && off != 1.5) continue;
            int p = which == -1 ? bass : which == -2 ? alt : Top(which);
            double ring = which < 0 ? Math.Min(1, end - at - off) : end - at - off;
            Note(_accomp, at + off, ring, p, which < 0 ? vb : vt + (off == 0 ? 0.05f : 0));
        }
    }

    void Strum(Chord c, double at, double span, float e, bool intro)
    {
        var v = Voicing.Guitar(c);
        double spread = 0.011 * _t.Bpm / 60;
        var downs = _meter == 3 ? new[] { 0.0, 1, 2 } : e < 0.5f || intro ? new[] { 0.0, 2 } : new[] { 0.0, 1, 2.5 };
        var ups = _meter == 3 ? new[] { 1.5, 2.5 } : e < 0.5f || intro ? Array.Empty<double>() : new[] { 1.5, 3, 3.5 };
        var hits = downs.Select(d => (d, true)).Concat(ups.Select(u => (u, false))).OrderBy(h => h.Item1).ToList();
        for (int i = 0; i < hits.Count; i++)
        {
            var (off, down) = hits[i];
            if (off >= span - 0.01) continue;
            double next = i + 1 < hits.Count ? Math.Min(hits[i + 1].Item1, span) : span;
            float vel = (down ? 0.6f : 0.42f) + (off == 0 ? 0.12f : 0) + 0.12f * e;
            var strings = down ? v : v.Skip(Math.Max(0, v.Length - 4)).Reverse().ToArray();
            for (int k = 0; k < strings.Length; k++)
                Note(_accomp, at + off + k * spread, next - off - k * spread + 0.05, strings[k], vel * (down ? 1 - k * 0.04f : 1 - k * 0.06f));
        }
    }

    void PianoArp(Chord c, double at, double span, float e)
    {
        int root = c.RootNear(43);
        Note(_accomp, at, span, root, 0.55f + 0.1f * e);
        if (span >= 2 && _meter == 4) Note(_accomp, at, span, root + 12, 0.4f);
        var v = Voicing.Close(c, 3, 60, 77, _lastVoicing);
        _lastVoicing = v;
        int[] order = _meter == 3 ? new[] { 0, 1, 2, 1, 2, 1 } : new[] { 0, 2, 1, 2, 0, 2, 1, 2 };
        for (int i = 0; i < order.Length && i * 0.5 < span - 0.01; i++)
            Note(_accomp, at + i * 0.5, 0.7, v[order[i]], 0.38f + 0.12f * e + (i == 0 ? 0.05f : 0));
    }

    void PianoFlow(Chord c, double at, double span, float e)
    {
        int root = c.RootNear(41);
        if (root < 36) root += 12;
        int fifth = c.Above(c.Fifth % 12, root + 1), third = c.Above(c.Third % 12, root + 13);
        int[] line = _meter == 3
            ? new[] { root, fifth, root + 12, third, fifth + 12, third }
            : new[] { root, fifth, root + 12, third, fifth + 12, third, root + 12, fifth };
        double step = span >= _meter ? 0.5 : 0.5;
        for (int i = 0; i < line.Length && i * step < span - 0.01; i++)
            Note(_accomp, at + i * step, span - i * step, line[i], (i == 0 ? 0.6f : 0.42f) + 0.12f * e);
    }

    void PianoBlock(Chord c, double at, double span, float e)
    {
        int root = c.RootNear(41);
        Note(_accomp, at, span, root, 0.55f + 0.1f * e);
        Note(_accomp, at, span, root - 12 >= 31 ? root - 12 : root + 12, 0.35f);
        var v = Voicing.Close(c, 4, 57, 76, _lastVoicing);
        _lastVoicing = v;
        var hits = e < 0.5f || span < 2 ? new[] { (0.0, span) } : _meter == 3 ? new[] { (0.0, 1.0), (1.0, 1.0), (2.0, 1.0) } : new[] { (0.0, 1.5), (1.5, 2.5) };
        foreach (var (off, len) in hits)
        {
            if (off >= span) continue;
            for (int k = 0; k < v.Length; k++) Note(_accomp, at + off + k * 0.01, Math.Min(len, span - off) - 0.05, v[k], 0.38f + 0.12f * e);
        }
    }

    void Harp(Chord c, double at, double span, float e)
    {
        int root = c.RootNear(48);
        var ladder = new List<int>();
        foreach (int oct in new[] { 0, 12, 24 })
        {
            ladder.Add(root + oct);
            ladder.Add(c.Above(c.Third % 12, root + oct + 1));
            ladder.Add(c.Above(c.Fifth % 12, root + oct + 1));
        }
        ladder = ladder.Where(p => p <= 84).Distinct().OrderBy(p => p).ToList();
        double step = _t.Bpm < 84 && _meter == 4 ? 0.25 : 0.5;
        int n = (int)Math.Round(span / step);
        for (int i = 0; i < n; i++)
        {
            int idx = i < ladder.Count ? i : 2 * ladder.Count - i - 2;
            idx = Math.Clamp(idx, 0, ladder.Count - 1);
            Note(_accomp, at + i * step, span - i * step + 0.5, ladder[idx], 0.4f + 0.15f * e - i * 0.008f);
        }
    }

    void Pizz(Chord c, double at, double span, float e)
    {
        int root = c.RootNear(50);
        int fifth = c.Above(c.Fifth % 12, root + 1), third = c.Above(c.Third % 12, root + 1);
        int[] line = _meter == 3 ? new[] { root, third, fifth, third, fifth, third } : new[] { root, fifth, root + 12, fifth, third + 12, fifth, root + 12, third };
        for (int i = 0; i < line.Length && i * 0.5 < span - 0.01; i++)
        {
            if (e < 0.5f && i % 2 == 1) continue;
            Note(_accomp, at + i * 0.5, 0.3, line[i], 0.45f + 0.2f * e + (i % (_meter == 3 ? 6 : 4) == 0 ? 0.08f : 0));
        }
    }

    void Sustained(Part p, Chord c, double at, double span, float vel, int count, int lo, int hi)
    {
        var v = Voicing.Close(c, count, lo, hi, p == _accomp ? _lastVoicing : null);
        if (p == _accomp) _lastVoicing = v;
        // Notes that stay through the chord change are held instead of played again.
        foreach (int n in v) Hold(p, n, at, span, vel);
    }

    /// <summary>Plays a long note, or lengthens the same note if it is already sounding up to this beat.</summary>
    static void Hold(Part p, int pitch, double at, double span, float vel)
    {
        int idx = p.Events.FindLastIndex(ev => ev.Pitch == pitch && Math.Abs(ev.Beat + ev.Len - at) < 0.2);
        if (idx >= 0 && p.Events[idx].Len < 8) p.Events[idx] = p.Events[idx] with { Len = p.Events[idx].Len + span };
        else p.Add(at, span + 0.05, pitch, vel);
    }

    void ChipArp(Chord c, double at, double span, float e)
    {
        var v = Voicing.Close(c, 3, 60, 76, null).ToList();
        v.Add(v[0] + 12);
        double step = _t.Bpm >= 120 ? 0.25 : 0.125;
        int n = (int)Math.Round(span / step);
        for (int i = 0; i < n; i++) Note(_accomp, at + i * step, step * 0.9, v[i % v.Count], 0.55f + 0.2f * e);
    }

    void ChipChords(Chord c, double at, double span, float e)
    {
        var v = Voicing.Close(c, 3, 60, 76, _lastVoicing);
        _lastVoicing = v;
        for (double off = 0.5; off < span; off += 1)
            foreach (int p in v) Note(_accomp, at + off, 0.3, p, 0.5f + 0.2f * e);
    }

    static readonly string[] LofiRhythms = { "0:10 10:6", "0:6 6:4 12:4", "0:16", "2:6 10:6", "0:3 3:7 10:6", "0:6 6:10" };
    int _lofiRhythm = -1;

    void LofiKeys(Chord c, double at, double span, float e, int bar)
    {
        if (_lofiRhythm < 0 || bar % 4 == 0) _lofiRhythm = _r.Next(LofiRhythms.Length);
        var v = Voicing.Rootless(c, _lastVoicing);
        _lastVoicing = v;
        string pattern = span < _meter ? "0:" + (int)(span * 4) : LofiRhythms[_lofiRhythm];
        foreach (var hit in pattern.Split(' '))
        {
            var parts = hit.Split(':');
            double off = int.Parse(parts[0]) / 4.0, len = int.Parse(parts[1]) / 4.0;
            if (off >= span) continue;
            len = Math.Min(len, span - off);
            for (int k = 0; k < v.Length; k++) Note(_accomp, at + off + k * 0.015, len - 0.05, v[k], 0.42f + 0.12f * e - k * 0.02f);
        }
    }

    void LofiPad(Chord c, double at, double span, float e)
    {
        var v = Voicing.Rootless(c, _lastVoicing);
        _lastVoicing = v;
        for (int k = 0; k < v.Length; k++) Note(_accomp, at + k * 0.02, span - 0.05, v[k], 0.36f + 0.1f * e);
    }

    void Waltz(Chord c, double at, double span, float e)
    {
        var v = Voicing.Close(c, 3, 55, 70, _lastVoicing);
        _lastVoicing = v;
        for (double off = 1; off < span; off += 1)
            for (int k = 0; k < v.Length; k++) Note(_accomp, at + off, 0.55, v[k], 0.36f + 0.14f * e);
    }

    void MalletArp(Chord c, double at, double span, float e)
    {
        var v = Voicing.Close(c, 3, 60, 74, _lastVoicing);
        _lastVoicing = v;
        int[] order = _meter == 3 ? new[] { 0, 2, 1, 2, 0, 2 } : new[] { 0, 2, 1, 2, 0, 2, 1, 2 };
        for (int i = 0; i < order.Length && i * 0.5 < span - 0.01; i++)
            Note(_accomp, at + i * 0.5, 0.45, v[order[i]] + (i % 4 == 2 ? 12 : 0), 0.42f + 0.15f * e);
    }

    void LofiGuitar(Chord c, double at, double span, float e)
    {
        var v = Voicing.Rootless(c, _lastVoicing);
        _lastVoicing = v;
        var hits = span < 2 ? new[] { 0.0 } : new[] { 0.0, 1.5, 2.75 };
        foreach (double off in hits)
        {
            if (off >= span) continue;
            for (int k = 0; k < 3 && k < v.Length; k++) Note(_accomp, at + off + k * 0.02, 0.6, v[k + (v.Length > 3 ? 1 : 0)], 0.4f + 0.12f * e);
        }
    }

    static void Note(Part p, double beat, double len, int pitch, float vel) => p.Add(beat, Math.Max(0.1, len), pitch, vel);

    // ───────────────────────── Bass ─────────────────────────

    int _lastBass = 40;

    void Bass(Section s, int b, int barStep, Chord[] chords)
    {
        if (_bassKind == "none") return;
        double bar = barStep / 4.0;
        float e = s.Energy;
        int center = _bassKind switch { "chip" or "chipdrive" => 45, "cello" => 43, "pizzbass" => 43, _ => 38 };
        int half = _bar / chords.Length;
        var nextChord = ChordAt(barStep + _bar);
        for (int k = 0; k < chords.Length; k++)
        {
            var c = chords[k];
            double at = bar + k * half / 4.0, span = half / 4.0;
            int root = c.BassNear(center);
            if (Math.Abs(root - _lastBass) > 7 && Math.Abs(root + (root < _lastBass ? 12 : -12) - _lastBass) < Math.Abs(root - _lastBass)
                && root + (root < _lastBass ? 12 : -12) is >= 28 and <= 55)
                root += root < _lastBass ? 12 : -12;
            int fifth = c.Above(c.Fifth % 12, root + 1);
            if (fifth - root > 7) fifth -= 12;
            if (fifth < 28) fifth += 12;
            _lastBass = root;
            float v = 0.62f + 0.2f * e;
            bool lastOfBar = k == chords.Length - 1;
            switch (_bassKind)
            {
                case "cello":
                    Hold(_bass, root, at, span, 0.5f + 0.25f * e);
                    break;
                case "pizzbass":
                    for (double off = 0; off < span; off += 1) _bass.Add(at + off, 0.4, off % 2 == 0 ? root : fifth, v - (off % 2 == 1 ? 0.1f : 0));
                    break;
                case "chip":
                    for (double off = 0; off < span; off += 0.5) _bass.Add(at + off, 0.42, (int)(off * 2) % 2 == 0 ? root : root + 12, 0.9f);
                    break;
                case "chipdrive":
                    for (double off = 0; off < span; off += 0.5)
                        _bass.Add(at + off, 0.42, off >= span - 1 && (int)(off * 2) % 2 == 1 ? fifth + 12 : off >= span - 1 ? fifth : root, 0.9f);
                    break;
                case "sub":
                case "lofiupright":
                    LofiBass(c, root, fifth, at, span, v, lastOfBar ? nextChord : c);
                    break;
                case "waltzbass":
                    _bass.Add(at, 0.9, b % 2 == 0 || span < _meter ? root : fifth, v);
                    break;
                default:
                    if (_meter == 3)
                    {
                        _bass.Add(at, 0.95, b % 2 == 0 || span < _meter ? root : fifth, v);
                        if (e > 0.7f && span >= 3) _bass.Add(at + 2, 0.9, root + 12 <= 52 ? root + 12 : fifth, v - 0.15f);
                        break;
                    }
                    _bass.Add(at, Math.Min(span, 2) - 0.1, root, v);
                    if (span >= 4)
                    {
                        _bass.Add(at + 2, 1.4, fifth, v - 0.08f);
                        if (lastOfBar && nextChord != c && Chance(0.45))
                        {
                            int target = nextChord.BassNear(root);
                            int step = target > root ? target - 1 : target + 1;
                            if (!_key.InScale(step)) step = target > root ? target - 2 : target + 2;
                            _bass.Add(at + 3.5, 0.45, step, v - 0.12f);
                        }
                        else if (e > 0.7f) _bass.Add(at + 3.5, 0.4, root, v - 0.2f);
                    }
                    break;
            }
        }
    }

    void LofiBass(Chord c, int root, int fifth, double at, double span, float v, Chord next)
    {
        if (span < 4)
        {
            _bass.Add(at, span - 0.15, root, v);
            return;
        }
        switch (_lofiBassShape)
        {
            case 0:
                _bass.Add(at, 1.4, root, v);
                _bass.Add(at + 1.75, 0.4, root, v - 0.25f);
                _bass.Add(at + 2.5, 1.2, fifth, v - 0.1f);
                break;
            case 1:
                _bass.Add(at, 2.4, root, v);
                _bass.Add(at + 2.75, 0.5, root, v - 0.2f);
                int target = next.BassNear(root);
                _bass.Add(at + 3.5, 0.45, target == root ? fifth : target + (target > root ? -1 : 1), v - 0.15f);
                break;
            default:
                _bass.Add(at, 0.7, root, v);
                _bass.Add(at + 0.75, 1.1, root, v - 0.15f);
                _bass.Add(at + 2.5, 1.3, root + 12 <= 50 ? root + 12 : fifth, v - 0.12f);
                break;
        }
    }

    void Pad(Section s, int b, int barStep, Chord[] chords)
    {
        if (_pad == null || s.Kind == Kind.A && _style != Style.Orchestral) return;
        double bar = barStep / 4.0;
        int half = _bar / chords.Length;
        float vel = 0.3f + 0.35f * s.Energy;
        for (int k = 0; k < chords.Length; k++)
            Sustained(_pad, chords[k], bar + k * half / 4.0, half / 4.0, vel, 3, 55, 74);
    }

    // ───────────────────────── Drums ─────────────────────────

    /// <summary>Drum patterns, one character per sixteenth: X accent, x hit, o soft, . nothing.</summary>
    (Drum Drum, string Line, float Pan, bool Light)[] Pattern(string groove, bool alt)
    {
        if (_meter == 3)
            return groove switch
            {
                "none" => Array.Empty<(Drum, string, float, bool)>(),
                "chip" or "chipfast" or "chiphalf" => new[] { (Drum.Kick, "x...........", 0f, true), (Drum.Snare, "....x...x...", 0.05f, false), (Drum.Hat, "x.x.x.x.x.x.", 0.3f, true) },
                "lazy" or "boombap" => new[] { (Drum.Kick, "x.......x...", 0f, true), (Drum.Rim, "....x.......", 0.1f, false), (Drum.Hat, "x.o.x.o.x.o.", 0.3f, true) },
                _ => new[] { (Drum.Kick, "x...........", 0f, true), (groove == "brush" ? Drum.Brush : Drum.Rim, "....x...x...", 0.1f, false), (Drum.Shaker, "xoxoxoxoxoxo", -0.35f, true) },
            };
        return groove switch
        {
            "shaker" => new[] { (Drum.Shaker, "xoxoXoxoxoxoXoxo", -0.35f, true), (Drum.Kick, "x.......x.......", 0f, false) },
            "folk" => new[] { (Drum.Kick, "x.......x.......", 0f, true), (Drum.Rim, "....x.......x...", 0.1f, false), (Drum.Shaker, "xoxoxoxoxoxoxoxo", -0.35f, true) },
            "frame" => new[] { (Drum.Frame, alt ? "X.....x.x...x..." : "X.....x...x.x...", 0f, true), (Drum.Shaker, "xoxoxoxoxoxoxoxo", -0.35f, true), (Drum.Tambourine, "....x.......x...", 0.4f, false) },
            "tamb" => new[] { (Drum.Kick, alt ? "x.....x.x......." : "x.......x.......", 0f, true), (Drum.Snare, "....x.......x...", 0.05f, false), (Drum.Tambourine, "..o.x.o...o.x.o.", 0.4f, true) },
            "brush" => new[] { (Drum.Brush, "x.o.x.o.x.o.x.o.", -0.2f, true), (Drum.Kick, "x.......x.......", 0f, false), (Drum.Rim, "....x.......x...", 0.15f, false) },
            "march" => new[] { (Drum.Snare, alt ? "x.oox.o.x.oox.xo" : "x.oox.o.x.oox.o.", 0.05f, false), (Drum.BassDrum, "x.......x.......", 0f, true) },
            "chip" => new[] { (Drum.Kick, alt ? "x.......x.x....." : "x.......x.......", 0f, true), (Drum.Snare, "....x.......x...", 0.05f, false), (Drum.Hat, "x.x.x.x.x.x.x.x.", 0.3f, true) },
            "chipfast" => new[] { (Drum.Kick, "x...x...x...x...", 0f, true), (Drum.Snare, alt ? "....x.......x.xx" : "....x.......x..x", 0.05f, false), (Drum.Hat, "xoxoxoxoxoxoxoxo", 0.3f, true) },
            "chiphalf" => new[] { (Drum.Kick, "x.........x.....", 0f, true), (Drum.Snare, "........x.......", 0.05f, false), (Drum.Hat, "x.x.x.x.x.x.x.x.", 0.3f, true) },
            "boombap" => new[] { (Drum.Kick, alt ? "x......x..x....." : "x.........x.....", 0f, true), (Drum.Snare, "....x.......x...", 0.05f, false), (Drum.Hat, "x.x.x.xox.x.x.xo", 0.3f, true), (Drum.Rim, "..........o.....", -0.2f, false) },
            "lazy" => new[] { (Drum.Kick, alt ? "x.....x...x....." : "x.....x.........", 0f, true), (Drum.Rim, "....x.......x...", 0.1f, false), (Drum.Hat, "x.xox.xox.xox.xo", 0.3f, true) },
            _ => Array.Empty<(Drum, string, float, bool)>(),
        };
    }

    void Groove(Section s, int b, int barStep)
    {
        if (_drums == null || _groove is "none" or "orch") return;
        float e = s.Energy * (_t.Moods.HasFlag(Moods.Night) && !_t.Moods.HasFlag(Moods.Day) ? 0.85f : 1);
        if (s.Kind == Kind.Intro && (b < 2 || _style == Style.Orchestral)) return;
        if (s.Kind == Kind.Outro && b == s.Bars - 1 && _style != Style.Chiptune) return;
        bool light = e < 0.7f || s.Kind == Kind.Intro;
        bool lastBar = b == s.Bars - 1;
        // Lo-fi drops the beat out for the last half bar of a section: a breath before the next.
        bool drop = _style == Style.Lofi && lastBar && s.Kind is Kind.A2 or Kind.B && Chance(0.6);
        bool fill = lastBar && !light && s.Kind != Kind.Outro && _style != Style.Lofi;
        double bar = barStep / 4.0;
        foreach (var (drum, line, pan, lightOk) in Pattern(_groove, b % 2 == 1))
        {
            if (light && !lightOk) continue;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '.') continue;
                if (drop && i >= line.Length / 2) break;
                if (fill && i >= line.Length - 4 && drum != Drum.Kick) continue;
                float vel = ch == 'X' ? 0.95f : ch == 'x' ? 0.78f : 0.5f;
                vel *= 0.8f + 0.25f * e;
                _drums.Hit(drum, bar + i / 4.0, vel, pan);
            }
        }
        if (fill) Fill(bar);
        bool sectionStart = b == 0 && s.Kind is Kind.A2 or Kind.B or Kind.A3 or Kind.B2 or Kind.A4;
        if (sectionStart && _groove is "tamb" or "march" or "folk" or "chip" or "chipfast" or "frame")
            _drums.Hit(Drum.Crash, bar, 0.55f + 0.2f * e, -0.3f);
        if (sectionStart && _style == Style.Lofi) _drums.Hit(Drum.OpenHat, bar, 0.5f, 0.3f);
    }

    void Fill(double bar)
    {
        if (_drums == null) return;
        double from = bar + _meter - 1;
        Drum d = _style == Style.Chiptune ? Drum.Snare : _groove == "frame" ? Drum.Frame : _groove is "brush" or "shaker" ? Drum.Rim : Drum.Snare;
        for (int i = 0; i < 4; i++) _drums.Hit(d, from + i * 0.25, 0.45f + i * 0.12f, i % 2 == 0 ? -0.1f : 0.1f);
    }

    /// <summary>Orchestral colour: timpani at the big moments, cymbal swells into them, a bass drum under the climax.</summary>
    void Percussion(Section s)
    {
        if (_perc == null) return;
        double start = s.Bar * _meter, end = (s.Bar + s.Bars) * _meter;
        var tonic = ChordAt(s.Bar * _bar);
        int tp = tonic.RootNear(43);
        switch (s.Kind)
        {
            case Kind.Intro:
                Roll(end - _meter, end, 0.2f, 0.55f, tp + (tonic.RootNear(43) == tp ? 0 : 0));
                break;
            case Kind.B:
            case Kind.B2:
                _perc.Hit(Drum.Swell, start, 0.55f, 0, _meter * 2);
                for (int b = 0; b < s.Bars; b += 2) _perc.Timpani(start + b * _meter, ChordAt((s.Bar + b) * _bar).RootNear(43), 0.6f);
                break;
            case Kind.A3:
                _perc.Hit(Drum.Swell, start, 0.75f, 0, _meter * 2);
                _perc.Hit(Drum.BassDrum, start, 0.8f);
                _perc.Hit(Drum.Crash, start, 0.5f, 0.3f);
                for (int b = 0; b < s.Bars; b += 4) _perc.Timpani(start + b * _meter, ChordAt((s.Bar + b) * _bar).RootNear(43), 0.75f);
                Roll(end - _meter, end, 0.3f, 0.6f, _key.Pitch(4, _key.HomeNear(43)) is int dom && dom > 48 ? dom - 12 : _key.Pitch(4, _key.HomeNear(43)));
                break;
            case Kind.A2:
            case Kind.A4:
                _perc.Timpani(start, tp, 0.5f);
                break;
        }
    }

    void Roll(double from, double to, float v0, float v1, int pitch)
    {
        if (_perc == null) return;
        int n = (int)((to - from) * 6);
        for (int i = 0; i < n; i++) _perc.Timpani(from + i / 6.0, pitch, v0 + (v1 - v0) * i / Math.Max(1, n - 1));
    }

    /// <summary>A bell-like instrument doubling the long notes of the melody high above, in the bigger sections.</summary>
    void Sparkle(Section s)
    {
        if (_sparkle is not { } sparkle || s.Kind is not (Kind.A3 or Kind.B or Kind.A4)) return;
        double from = s.Bar * _meter, to = (s.Bar + s.Bars) * _meter;
        var src = s.Kind == Kind.B ? _leadB : _lead;
        var info = Info(Opt("sparkle", "celesta"));
        foreach (var e in src.Events.Where(e => e.Beat >= from && e.Beat < to && e.Len >= 0.9).ToList())
        {
            int p = (int)e.Pitch;
            while (p < info.Low) p += 12;
            while (p > info.High) p -= 12;
            sparkle.Add(e.Beat, Math.Min(e.Len, 2), p, 0.45f);
        }
    }
}
