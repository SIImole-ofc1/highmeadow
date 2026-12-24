using Highmeadow.Core;

namespace Highmeadow.Audio;

/// <summary>"--tones [FOLDER]": makes every horn's call and three notes of every instrument, measures them, and keeps them as WAV files if there's a folder.</summary>
public static class TonesProof
{
    public static int Run(string[] args)
    {
        string? to = args.Length > 1 ? args[1] : null;
        if (to != null) Directory.CreateDirectory(to);
        var jobs = Minstrel.Horns.Select(h => (h.Name, File: h.Id, Midi: 0, Make: (Func<float[]>)(() => HornCalls.Make(h.Id)))).ToList();
        foreach (var i in Minstrel.Instruments)
            foreach (int m in new[] { i.Root - 12, i.Root, i.Root + 16 + 12 })
                jobs.Add(($"{i.Name} {m}", $"{i.Id}_{m}", i.Voice == "drum" ? 0 : m,   /* (a skin has no clear note) */ () => Band.Note(i, m)));
        int bad = 0;
        foreach (var (name, line, ok) in jobs.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(j =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var b = j.Make();
            double took = clock.Elapsed.TotalSeconds;
            if (to != null) Save(Path.Combine(to, j.File + ".wav"), b);
            float peak = b.Max(MathF.Abs), rms = MathF.Sqrt(b.Average(x => x * x)), lead = Tuned(b, j.Midi);
            double cross = b.Zip(b.Skip(1)).Count(p => p.First < 0 != p.Second < 0) / 2.0 / (b.Length / (double)Synth.Rate), step = b.Zip(b.Skip(1)).Max(p => Math.Abs(p.First - p.Second));
            bool fine = !b.Any(float.IsNaN) && peak is > 0.3f and < 0.99f && rms > 0.015f && MathF.Abs(b[^1]) < 0.02f && MathF.Abs(b[0]) < 0.1f && (j.Midi == 0 || lead > 0.25f);
            return (j.Name, $"{b.Length / (float)Synth.Rate:0.0} s, peak {peak:0.00}, loud {rms:0.000}, crosses {cross:0}/s, jump {step:0.00}{(j.Midi > 0 ? $", in tune {lead:0.00}" : "")}, took {took:0.00} s", fine);
        }))
        {
            Console.WriteLine($"{(ok ? "ok  " : "BAD ")} {name,-26} {line}");
            if (!ok) bad++;
        }
        Console.WriteLine($"tones: {jobs.Count - bad} fine, {bad} bad");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>How well a sound repeats itself at the length of the note's wave (1 is perfectly), a moment after it began.</summary>
    static float Tuned(float[] b, int midi)
    {
        if (midi == 0) return 1;
        float lag = Synth.Rate / Synth.Midi(midi), best = -1;
        int from = (int)(0.15f * Synth.Rate), n = (int)(0.12f * Synth.Rate);
        for (float l = lag * 0.985f; l <= lag * 1.015f; l += 0.05f)
        {
            double sum = 0, aa = 0, bb = 0;
            // (Several waves on, so that a small fault shows.)
            float off = l * 4;
            for (int i = 0; i < n; i++)
            {
                int j = from + i + (int)off;
                if (j + 1 >= b.Length) break;
                float fr = off - (int)off, x = b[from + i], y = b[j] * (1 - fr) + b[j + 1] * fr;
                sum += x * y; aa += x * x; bb += y * y;
            }
            best = Math.Max(best, (float)(sum / Math.Sqrt(aa * bb + 1e-12)));
        }
        return best;
    }

    static void Save(string file, float[] b)
    {
        using var w = new BinaryWriter(File.Create(file));
        w.Write("RIFF"u8); w.Write(36 + b.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(Synth.Rate); w.Write(Synth.Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(b.Length * 2);
        foreach (float x in b) w.Write((short)(Math.Clamp(x, -1, 1) * 32000));
    }
}
