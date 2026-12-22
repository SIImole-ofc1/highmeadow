using System.Text;

namespace Highmeadow.Core;

/// <summary>What somebody's face is showing while they talk.</summary>
public enum Mood { Calm, Happy, Laugh, Sad, Surprised, Cross, Shy, Thinking, Sleepy, Wink }

/// <summary>What a mouth is doing: shut, or shaping a sound (ee and the consonants, ah, oh).</summary>
public enum Lips { Rest, Small, Wide, Round }

/// <summary>
/// Something somebody says, ready to be shown: the words as they're read, and the mood their face takes from each
/// sentence on. A mood can be written into the words ("{sad}I still keep the ribbons."), lasting to the end of the
/// sentence; otherwise it's worked out from what they say.
/// </summary>
public sealed class Speech
{
    readonly List<(int From, Mood Mood)> _moods = new();

    public string Text { get; }
    public IReadOnlyList<(int From, Mood Mood)> Moods => _moods;

    public Speech(string raw, Mood fallback = Mood.Calm)
    {
        var text = new StringBuilder();
        int i = 0;
        while (i < raw.Length)
        {
            Mood? told = null;
            // A tag in front of the sentence.
            while (i < raw.Length && (raw[i] == '{' || raw[i] == ' ' && text.Length == 0))
            {
                if (raw[i] == ' ') { i++; continue; }
                int close = raw.IndexOf('}', i);
                if (close < 0 || !Enum.TryParse<Mood>(raw[(i + 1)..close], true, out var m)) break;
                told = m;
                i = close + 1;
            }
            int end = SentenceEnd(raw, i);
            string sentence = raw[i..end];
            if (sentence.Trim().Length > 0 || told != null) _moods.Add((text.Length, told ?? Guess(sentence, fallback)));
            text.Append(sentence);
            i = end;
        }
        Text = text.ToString();
        if (_moods.Count == 0) _moods.Add((0, fallback));
    }

    /// <summary>The mood at a letter of the text.</summary>
    public Mood MoodAt(int letter)
    {
        var mood = _moods[0].Mood;
        foreach (var (from, m) in _moods)
            if (from <= letter) mood = m;
            else break;
        return mood;
    }

    /// <summary>Where the sentence that starts at i ends: after its full stops, marks, closing quotes and the space behind them.</summary>
    static int SentenceEnd(string s, int i)
    {
        int j = i;
        while (j < s.Length)
        {
            if (s[j] == '{' && j > i) return j;
            if (s[j] is '.' or '!' or '?')
            {
                while (j < s.Length && s[j] is '.' or '!' or '?' or '"' or '\'') j++;
                // (Three dots in the middle of a sentence aren't the end of it.)
                if (j >= s.Length) return j;
                if (s[j] == ' ')
                {
                    if (j + 1 < s.Length && char.IsLower(s[j + 1])) { j++; continue; }
                    return j + 1;
                }
                continue;
            }
            j++;
        }
        return s.Length;
    }

    static readonly (Mood Mood, string[] Words)[] Tells =
    {
        (Mood.Laugh, new[] { "ha!", "haha", "hah!", "hee hee", "ho ho", "fu-fu", "only joking" }),
        (Mood.Surprised, new[] { "oh!", "ooh", "wow", "goodness", "my word", "well, look", "really?", "brilliant, a", "you came back", "?!" }),
        (Mood.Sad, new[] { "sorry", "miss her", "miss him", "miss them", "my late", "passed away", "sad", "alas", "lonely", "lost three", "used to be" }),
        (Mood.Cross, new[] { "how dare", "hmph", "bah", "get out", "leave me", "stubborn", "nonsense", "thief", "no dog" }),
        (Mood.Sleepy, new[] { "yawn", "sleepy", "tired", "zzz", "before the sun", "half asleep" }),
        (Mood.Wink, new[] { "don't tell", "between you and me", "won't tell", "secret", "i nearly mean", "didn't hear it from me" }),
        (Mood.Shy, new[] { "forgive me", "forgive the", "um,", "blush", "it's nothing", "i didn't mean" }),
        (Mood.Thinking, new[] { "hmm", "hm?", "hm.", "let me see", "let me think", "did you know", "i wonder", "i think", "perhaps", "or possibly", "one of the two", "they say", "of course, ", "my knees" }),
        (Mood.Happy, new[]
        {
            "welcome", "hello", "thank", "wonderful", "lovely", "love ", "friend", "glad", "good morning", "morning!", "pleasure", "beautiful", "best ",
            "prettiest", "delicious", "proud", "happy", "sweet", "congratulations", "well done", "neighbour!", "at your service", "gift", "for you",
        }),
    };

    /// <summary>What a sentence sounds like: from its words first, and then from how it ends.</summary>
    public static Mood Guess(string sentence, Mood fallback = Mood.Calm)
    {
        string s = sentence.Trim().ToLowerInvariant();
        if (s.Length == 0) return fallback;
        foreach (var (mood, words) in Tells)
            foreach (var w in words)
                if (Has(s, w)) return mood;
        if (s.EndsWith("...")) return Mood.Thinking;
        if (s.EndsWith('!')) return Mood.Happy;
        return fallback;
    }

    /// <summary>Whether a phrase is in a sentence as words of its own ("ha!" isn't in "alpha!").</summary>
    static bool Has(string s, string w)
    {
        for (int at = s.IndexOf(w, StringComparison.Ordinal); at >= 0; at = s.IndexOf(w, at + 1, StringComparison.Ordinal))
            if (at == 0 || !char.IsLetter(s[at - 1]) || !char.IsLetter(w[0])) return true;
        return false;
    }

    /// <summary>The shape a mouth makes for a letter of what's being said.</summary>
    public static Lips LipsFor(string text, int letter)
    {
        if (letter < 0 || letter >= text.Length) return Lips.Rest;
        char c = char.ToLowerInvariant(text[letter]);
        char next = letter + 1 < text.Length ? char.ToLowerInvariant(text[letter + 1]) : ' ';
        return c switch
        {
            'a' => next is 'w' or 'u' ? Lips.Round : Lips.Wide,
            'o' or 'u' or 'w' or 'q' => Lips.Round,
            'e' or 'i' or 'y' => Lips.Small,
            'm' or 'b' or 'p' => Lips.Rest,
            'h' or 'r' or 'l' => Lips.Wide,
            >= 'a' and <= 'z' => Lips.Small,
            >= '0' and <= '9' => Lips.Small,
            _ => Lips.Rest,
        };
    }

    /// <summary>
    /// How long the voice rests after a letter, as so many letters' worth: a breath at a comma, longer at the end of
    /// a sentence.
    /// </summary>
    public static float PauseAfter(string text, int letter)
    {
        if (letter < 0 || letter >= text.Length - 1) return 0;
        char c = text[letter], next = text[letter + 1];
        if (next != ' ' && next != '"') return 0;
        return c switch
        {
            '.' => letter >= 2 && text[letter - 1] == '.' ? 16 : 11,
            '!' or '?' => 11,
            ',' or ';' or ':' => 5,
            _ => 0,
        };
    }
}
