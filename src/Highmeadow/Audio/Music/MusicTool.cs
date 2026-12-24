using System.Diagnostics;

namespace Highmeadow.Audio.Music;

/// <summary>
/// Command-line checks for the music, run without opening the game:
/// <c>--music-list</c> names every track; <c>--music-check [filter]</c> composes and renders them and
/// reports loudness, clipping and how the melodies sit on the chords; <c>--music-wav path [filter]</c>
/// writes tracks as .wav files to listen to.
/// </summary>
public static class MusicTool
{
    public static int Run(string[] args)
    {
        string cmd = args[0];
        string? Arg(int i) => args.Length > i ? args[i] : null;
        switch (cmd)
        {
            case "--music-list":
                for (int i = 0; i < Library.Tracks.Length; i++)
                {
                    var t = Library.Tracks[i];
                    Console.WriteLine($"{i,2}  {t.StyleName,-10} {t.Name,-28} {t.Key,-2} {t.Mode,-13} {t.Bpm,3} bpm {t.Meter}/4  {t.Lead}/{t.LeadB}  {t.Moods}");
                }
                return 0;
            case "--music-time":
                foreach (var (i, t) in Select(Arg(1)))
                {
                    var times = new Dictionary<string, double>();
                    var song = Composer.Compose(t);
                    song.Render(times);
                    Console.WriteLine($"{i,2} {t.Name,-28} " + string.Join("  ", times.Select(kv => $"{kv.Key} {kv.Value:0}ms")));
                }
                return 0;
            case "--music-score":
                foreach (var (i, t) in Select(Arg(1)))
                {
                    var song = Composer.Compose(t);
                    Console.WriteLine($"{i} {t.Name} ({t.Key} {t.Mode}, {t.Bpm} bpm, {t.Meter}/4)");
                    string partName = Arg(2) ?? "lead";
                    var part = song.Parts.First(p => p.Name == partName);
                    int bars = (int)(song.Beats / t.Meter);
                    for (int b = 0; b < bars; b++)
                    {
                        double from = b * t.Meter, to = from + t.Meter;
                        var notes = part.Events.Where(e => e.Beat >= from - 0.001 && e.Beat < to - 0.001).OrderBy(e => e.Beat)
                            .Select(e => $"{NoteName((int)e.Pitch)}{(e.Beat - from == Math.Floor(e.Beat - from) ? "" : "'")}:{e.Len:0.##}");
                        var chord = song.ChordAt(from)?.Name ?? "";
                        Console.WriteLine($"  {b + 1,3} {chord,-8} {string.Join(" ", notes)}");
                    }
                }
                return 0;
            case "--music-check":
                return Check(Select(Arg(1)));
            case "--music-wav":
            {
                string path = Arg(1) ?? "music";
                var tracks = Select(Arg(2));
                bool dir = tracks.Count > 1 || Directory.Exists(path);
                if (dir) Directory.CreateDirectory(path);
                foreach (var (i, t) in tracks)
                {
                    var pcm = Composer.Compose(t).Render();
                    string file = dir ? Path.Combine(path, $"{i:00} {t.Name.Replace(',', ' ').Replace('\'', ' ')}.wav") : path;
                    Dsp.WriteWav(file, pcm);
                    Console.WriteLine("wrote " + file);
                }
                return 0;
            }
            default:
                Console.WriteLine("Unknown music command: " + cmd);
                return 1;
        }
    }

    static string NoteName(int midi) => new[] { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" }[midi % 12] + (midi / 12 - 1);

    static List<(int Index, TrackSpec Track)> Select(string? filter)
    {
        var all = Library.Tracks.Concat(Outings.All).Select((t, i) => (i, t)).ToList();
        if (string.IsNullOrEmpty(filter)) return all;
        if (filter == "outings") return all.Where(x => x.t.Moods.HasFlag(Moods.Company)).ToList();
        if (int.TryParse(filter, out int n)) return all.Where(x => x.i == n).ToList();
        return all.Where(x => x.t.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || x.t.StyleName == filter).ToList();
    }

    static int Check(List<(int Index, TrackSpec Track)> tracks)
    {
        var results = new (string Line, bool Bad)[tracks.Count];
        var names = new HashSet<string>();
        int problems = 0;
        foreach (var (_, t) in tracks)
            if (!names.Add(t.Name))
            {
                Console.WriteLine("Two tracks are called " + t.Name);
                problems++;
            }
        var clock = Stopwatch.StartNew();
        Parallel.For(0, tracks.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, k =>
        {
            var (i, t) = tracks[k];
            try
            {
                var sw = Stopwatch.StartNew();
                var song = Composer.Compose(t);
                double composeMs = sw.Elapsed.TotalMilliseconds;
                var pcm = song.Render();
                double renderMs = sw.Elapsed.TotalMilliseconds - composeMs;
                var (peak, loud, quiet, clipped) = Levels(pcm);
                var (fit, leaps, range) = MelodyStats(song);
                int notes = song.Parts.Sum(p => p.Events.Count);
                bool bad = clipped > 0 || loud < 0.08 || loud > 0.3 || fit < 0.85 || double.IsNaN(peak) || song.Seconds < 70 || song.Seconds > 200;
                results[k] = ($"{i,2} {t.Name,-28} {song.Seconds,5:0}s  notes {notes,5}  peak {peak:0.00} loud {loud:0.000} quiet {quiet:0.000} clip {clipped,3}  " +
                              $"on-chord {fit:P0} leaps {leaps} range {range,2}  {renderMs / 1000:0.0}s", bad);
            }
            catch (Exception e)
            {
                results[k] = ($"{i,2} {t.Name,-28} FAILED: {e.GetType().Name}: {e.Message}\n{e.StackTrace}", true);
            }
        });
        foreach (var (line, bad) in results)
        {
            Console.WriteLine((bad ? "!! " : "   ") + line);
            if (bad) problems++;
        }
        Console.WriteLine($"{tracks.Count} tracks in {clock.Elapsed.TotalSeconds:0.0}s, problems {problems}");
        return problems == 0 ? 0 : 1;
    }

    /// <summary>Peak, the level of the loud passages and the quiet ones (RMS over 0.4 s windows), and samples at the ceiling.</summary>
    static (double Peak, double Loud, double Quiet, int Clipped) Levels(byte[] pcm)
    {
        int frames = pcm.Length / 4;
        double peak = 0;
        int clipped = 0;
        var windows = new List<double>();
        int win = (int)(0.4 * Dsp.Rate);
        double sum = 0;
        int count = 0;
        for (int i = 0; i < frames; i++)
        {
            double l = (short)(pcm[i * 4] | pcm[i * 4 + 1] << 8) / 32768.0;
            double r = (short)(pcm[i * 4 + 2] | pcm[i * 4 + 3] << 8) / 32768.0;
            peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r)));
            if (Math.Abs(l) > 0.976 || Math.Abs(r) > 0.976) clipped++;
            sum += l * l + r * r;
            if (++count == win)
            {
                windows.Add(Math.Sqrt(sum / (2 * win)));
                sum = 0;
                count = 0;
            }
        }
        windows.Sort();
        var active = windows.Where(w => w > 0.003).ToList();
        if (active.Count == 0) return (peak, 0, 0, clipped);
        return (peak, active[(int)(active.Count * 0.85)], active[(int)(active.Count * 0.15)], clipped);
    }

    /// <summary>
    /// How many of the lead's notes on strong beats are notes of the chord under them, how many
    /// leaps of more than an octave, and the melody's range in semitones.
    /// </summary>
    static (double Fit, int Leaps, int Range) MelodyStats(Song song)
    {
        var lead = song.Parts.FirstOrDefault(p => p.Name == "lead");
        if (lead == null || lead.Events.Count == 0) return (1, 0, 0);
        int strong = 0, fit = 0, leaps = 0;
        int lo = int.MaxValue, hi = int.MinValue;
        Ev? prev = null;
        foreach (var e in lead.Events.OrderBy(e => e.Beat))
        {
            int p = (int)e.Pitch;
            lo = Math.Min(lo, p);
            hi = Math.Max(hi, p);
            if (prev is { } pv && Math.Abs(p - (int)pv.Pitch) > 12 && e.Beat - (pv.Beat + pv.Len) < 0.5) leaps++;
            prev = e;
            double inBar = e.Beat % song.Spec.Meter;
            bool onBeat = Math.Abs(inBar) < 0.01 || song.Spec.Meter == 4 && Math.Abs(inBar - 2) < 0.01;
            if (!onBeat || e.Len < 0.4) continue;
            var c = song.ChordAt(e.Beat);
            if (c == null) continue;
            strong++;
            if (c.Has(p)) fit++;
        }
        return (strong == 0 ? 1 : fit / (double)strong, leaps, hi - lo);
    }
}
