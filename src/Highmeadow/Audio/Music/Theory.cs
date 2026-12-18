namespace Highmeadow.Audio.Music;

public enum Mode { Major, Minor, Dorian, Mixolydian, Lydian, HarmonicMinor, Phrygian }

/// <summary>A key: a tonic and a scale. Melodies move in scale degrees and become MIDI pitches here.</summary>
public sealed class Key
{
    public readonly int Tonic;
    public readonly Mode Mode;
    readonly int[] _steps;

    public Key(int tonic, Mode mode)
    {
        Tonic = ((tonic % 12) + 12) % 12;
        Mode = mode;
        _steps = mode switch
        {
            Mode.Minor => new[] { 0, 2, 3, 5, 7, 8, 10 },
            Mode.Dorian => new[] { 0, 2, 3, 5, 7, 9, 10 },
            Mode.Mixolydian => new[] { 0, 2, 4, 5, 7, 9, 10 },
            Mode.Lydian => new[] { 0, 2, 4, 6, 7, 9, 11 },
            Mode.HarmonicMinor => new[] { 0, 2, 3, 5, 7, 8, 11 },
            Mode.Phrygian => new[] { 0, 1, 3, 5, 7, 8, 10 },
            _ => new[] { 0, 2, 4, 5, 7, 9, 11 },
        };
    }

    public bool IsMinor => Mode is Mode.Minor or Mode.Dorian or Mode.HarmonicMinor or Mode.Phrygian;

    static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);

    /// <summary>The MIDI pitch of a scale degree (0 is the tonic at <paramref name="home"/>, 7 an octave up).</summary>
    public int Pitch(int degree, int home)
    {
        int o = FloorDiv(degree, 7);
        return home + _steps[degree - 7 * o] + 12 * o;
    }

    /// <summary>The tonic nearest to a pitch, as a MIDI note.</summary>
    public int HomeNear(int midi)
    {
        int h = midi - ((midi - Tonic) % 12 + 12) % 12;
        return midi - h > 6 ? h + 12 : h;
    }

    /// <summary>The scale degree whose pitch is closest to a MIDI note.</summary>
    public int DegreeNear(int midi, int home)
    {
        int best = 0, bestD = int.MaxValue;
        int guess = (int)Math.Round((midi - home) * 7 / 12.0);
        for (int d = guess - 2; d <= guess + 2; d++)
        {
            int dist = Math.Abs(Pitch(d, home) - midi);
            if (dist < bestD)
            {
                bestD = dist;
                best = d;
            }
        }
        return best;
    }

    public bool InScale(int midi)
    {
        int pc = ((midi - Tonic) % 12 + 12) % 12;
        return Array.IndexOf(_steps, pc) >= 0;
    }
}

/// <summary>A chord: its root and the intervals above it, and which of its notes is in the bass.</summary>
public sealed class Chord
{
    public readonly int Root;
    public readonly int[] Tones;
    public readonly int Bass;
    public readonly string Name;

    public Chord(int root, int[] tones, int bass, string name)
    {
        Root = ((root % 12) + 12) % 12;
        Tones = tones;
        Bass = ((bass % 12) + 12) % 12;
        Name = name;
    }

    public int Third => Tones.Length > 1 ? Tones[1] : 4;
    public int Fifth => Tones.Length > 2 ? Tones[2] : 7;
    public int Seventh => Tones.FirstOrDefault(t => t is 10 or 11, -1);

    /// <summary>The triad's pitch classes (root, third, fifth): what a melody leans on.</summary>
    public bool IsTriadTone(int midi)
    {
        int i = ((midi - Root) % 12 + 12) % 12;
        return i == 0 || i == Third % 12 || i == Fifth % 12;
    }

    /// <summary>Any of the chord's notes, the sevenths and ninths included.</summary>
    public bool Has(int midi)
    {
        int i = ((midi - Root) % 12 + 12) % 12;
        foreach (int t in Tones)
            if (t % 12 == i) return true;
        return false;
    }

    /// <summary>The nearest MIDI pitch at or above <paramref name="low"/> with this pitch class offset from the root.</summary>
    public int Above(int interval, int low)
    {
        int pc = (Root + interval) % 12;
        int p = low + ((pc - low) % 12 + 12) % 12;
        return p;
    }

    public int BassNear(int target)
    {
        int p = target - ((target - Bass) % 12 + 12) % 12;
        return target - p > 6 ? p + 12 : p;
    }

    public int RootNear(int target)
    {
        int p = target - ((target - Root) % 12 + 12) % 12;
        return target - p > 6 ? p + 12 : p;
    }

    /// <summary>
    /// Reads a chord written as a Roman numeral, relative to the tonic: "IV", "vi7", "bVII", "V7",
    /// "Imaj7", "ii9", "IVadd9", "Vsus4", "viio", "I/3" (first inversion). Uppercase is major,
    /// lowercase minor, "o" diminished; flats and sharps move the root.
    /// </summary>
    public static Chord Parse(string token, int tonic)
    {
        string s = token.Trim();
        string name = s;
        int bassTone = 0;
        int slash = s.IndexOf('/');
        if (slash >= 0)
        {
            bassTone = s[(slash + 1)..] switch { "3" => 1, "5" => 2, "7" => 3, _ => 0 };
            s = s[..slash];
        }
        int shift = 0;
        while (s.Length > 0 && (s[0] == 'b' || s[0] == '#'))
        {
            shift += s[0] == 'b' ? -1 : 1;
            s = s[1..];
        }
        int n = 0;
        while (n < s.Length && "IViv".Contains(s[n])) n++;
        string numeral = s[..n];
        string rest = s[n..];
        int degree = numeral.ToUpperInvariant() switch
        {
            "I" => 0, "II" => 2, "III" => 4, "IV" => 5, "V" => 7, "VI" => 9, "VII" => 11,
            _ => throw new FormatException("Not a chord: " + token),
        };
        bool minor = char.IsLower(numeral[0]);
        var tones = new List<int> { 0, minor ? 3 : 4, 7 };
        if (rest.StartsWith('o'))
        {
            tones = new List<int> { 0, 3, 6 };
            rest = rest[1..];
            if (rest.StartsWith('7'))
            {
                tones.Add(10);
                rest = rest[1..];
            }
        }
        else if (rest.StartsWith('+'))
        {
            tones[2] = 8;
            rest = rest[1..];
        }
        switch (rest)
        {
            case "": break;
            case "7": tones.Add(10); break;
            case "maj7": tones.Add(11); break;
            case "9": tones.Add(10); tones.Add(14); break;
            case "maj9": tones.Add(11); tones.Add(14); break;
            case "add9": tones.Add(14); break;
            case "6": tones.Add(9); break;
            case "sus4": tones[1] = 5; break;
            case "sus2": tones[1] = 2; break;
            case "7sus4": tones[1] = 5; tones.Add(10); break;
            default: throw new FormatException("Unknown chord suffix: " + token);
        }
        int root = tonic + degree + shift;
        int bass = root + tones[Math.Min(bassTone, tones.Count - 1)];
        return new Chord(root, tones.ToArray(), bass, name);
    }
}

/// <summary>Spreads a chord's notes over a range so each chord moves as little as possible from the last.</summary>
public static class Voicing
{
    /// <summary>
    /// A close voicing of <paramref name="count"/> notes between <paramref name="low"/> and
    /// <paramref name="high"/>, chosen to move least from <paramref name="previous"/>.
    /// </summary>
    public static int[] Close(Chord c, int count, int low, int high, int[]? previous)
    {
        var pcs = c.Tones.Select(t => t % 12).Distinct().ToList();
        // With fewer voices than notes, drop the fifth first (it adds least), then the root.
        while (pcs.Count > count)
        {
            int drop = pcs.IndexOf(7);
            if (drop < 0) drop = pcs.IndexOf(0);
            if (drop < 0) drop = pcs.Count - 1;
            pcs.RemoveAt(drop);
        }
        int[]? best = null;
        float bestCost = float.MaxValue;
        for (int inv = 0; inv < pcs.Count; inv++)
        {
            for (int baseNote = low; baseNote < low + 12; baseNote++)
            {
                if (((baseNote - c.Root) % 12 + 12) % 12 != pcs[inv]) continue;
                var notes = new int[Math.Max(count, pcs.Count)];
                int at = baseNote;
                for (int k = 0; k < notes.Length; k++)
                {
                    int pc = pcs[(inv + k) % pcs.Count];
                    while (((at - c.Root) % 12 + 12) % 12 != pc) at++;
                    notes[k] = at;
                    at++;
                }
                if (notes[^1] > high) continue;
                float cost = 0;
                if (previous is { Length: > 0 })
                {
                    foreach (int n in notes) cost += previous.Min(p => Math.Abs(p - n));
                }
                else cost = (float)Math.Abs(notes.Average() - (low + high) / 2f);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = notes;
                }
            }
        }
        return best ?? new[] { c.Above(0, low), c.Above(c.Third, low), c.Above(c.Fifth, low) };
    }

    /// <summary>A guitar-like spread: the bass note, then chord tones stacked a fourth or so apart, as open strings fall.</summary>
    public static int[] Guitar(Chord c)
    {
        int bass = c.BassNear(45);
        if (bass > 52) bass -= 12;
        var notes = new List<int> { bass };
        var order = new[] { 7, 12, c.Third + 12, 19, 24 };
        foreach (int iv in order)
        {
            int p = c.Above(iv % 12, notes[^1] + 3);
            if (p > 69) break;
            if (c.Tones.Length > 3 && notes.Count == 3) p = c.Above(c.Tones[3] % 12, notes[^1] + 2);
            notes.Add(p);
            if (notes.Count >= 6) break;
        }
        return notes.ToArray();
    }

    /// <summary>
    /// A jazz pianist's left hand without the root: third, fifth, seventh and ninth, kept in the
    /// middle of the keyboard. The bass player has the root.
    /// </summary>
    public static int[] Rootless(Chord c, int[]? previous)
    {
        int seventh = c.Tones.Contains(11) ? 11 : c.Tones.Contains(10) ? 10 : c.Tones.Contains(9) ? 9 : 12;
        // Diminished chords take the root on top in place of a (clashing) ninth.
        int ninth = c.Third == 3 && c.Fifth == 6 ? 12 : 14;
        // Two shapes: third on the bottom or seventh on the bottom; keep the one nearer the last chord.
        int[] A = Spread(new[] { c.Third, c.Fifth, seventh, ninth }, c, 52);
        int[] B = Spread(new[] { seventh, ninth, c.Third + 12, c.Fifth + 12 }, c, 50);
        if (previous == null) return A;
        float ca = A.Sum(n => previous.Min(p => Math.Abs(p - n)));
        float cb = B.Sum(n => previous.Min(p => Math.Abs(p - n)));
        return cb < ca ? B : A;
    }

    static int[] Spread(int[] intervals, Chord c, int low)
    {
        var notes = new int[intervals.Length];
        int at = low;
        for (int k = 0; k < intervals.Length; k++)
        {
            int p = c.Above(intervals[k] % 12, at);
            notes[k] = p;
            at = p + 1;
        }
        if (notes[^1] > 74) for (int k = 0; k < notes.Length; k++) notes[k] -= 12;
        if (notes[0] < 46) for (int k = 0; k < notes.Length; k++) notes[k] += 12;
        return notes;
    }
}
