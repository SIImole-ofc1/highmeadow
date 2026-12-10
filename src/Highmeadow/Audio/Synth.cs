using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio;

/// <summary>Tiny software synthesizer: every sound in the game is generated here at startup.</summary>
public static class Synth
{
    public const int Rate = 22050;

    public enum Wave { Sine, Triangle, Square, Saw }

    public static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];

    public static SoundEffect ToEffect(float[] samples, float gain = 1f)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float v = Math.Clamp(samples[i] * gain, -1f, 1f);
            short s = (short)(v * 32000);
            bytes[i * 2] = (byte)s;
            bytes[i * 2 + 1] = (byte)(s >> 8);
        }
        return new SoundEffect(bytes, Rate, AudioChannels.Mono);
    }

    static float Osc(Wave w, double phase)
    {
        double p = phase - Math.Floor(phase);
        return w switch
        {
            Wave.Sine => (float)Math.Sin(p * Math.Tau),
            Wave.Triangle => (float)(p < 0.5 ? 4 * p - 1 : 3 - 4 * p),
            Wave.Square => p < 0.5 ? 0.6f : -0.6f,
            _ => (float)(2 * p - 1),
        };
    }

    /// <summary>A tone that glides from f0 to f1, with a quick attack and exponential decay.</summary>
    public static void Tone(float[] buf, float start, float dur, float f0, float f1, float amp, Wave wave = Wave.Sine,
        float attack = 0.005f, float decay = 8f, float vibratoHz = 0, float vibratoDepth = 0)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double phase = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float k = n > 1 ? i / (float)(n - 1) : 0;
            float f = f0 * MathF.Pow(f1 / f0, k);
            if (vibratoHz > 0) f += MathF.Sin(t * vibratoHz * MathF.Tau) * vibratoDepth;
            phase += f / Rate;
            float env = t < attack ? t / attack : MathF.Exp(-(t - attack) * decay);
            float tail = Math.Min(1f, (n - i) / (0.01f * Rate));
            buf[s0 + i] += Osc(wave, phase) * amp * env * tail;
        }
    }

    /// <summary>
    /// One spoken-sounding syllable: a buzzy voice at pitch f0 shaped by two vowel resonances
    /// (f1, f2), with a little pitch drop at the end like a word.
    /// </summary>
    public static void Syllable(float[] buf, float start, float dur, float f0, float f1, float f2, float amp)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double phase = 0;
        // Two resonant band-pass filters (biquads) for the vowel.
        static (double, double, double, double, double) Band(double f, double q)
        {
            double w0 = Math.Tau * f / Rate, alpha = Math.Sin(w0) / (2 * q), a0 = 1 + alpha;
            return (alpha / a0, -alpha / a0, -2 * Math.Cos(w0) / a0, (1 - alpha) / a0, 0);
        }
        var (b0a, b2a, a1a, a2a, _) = Band(f1, 5);
        var (b0b, b2b, a1b, a2b, _) = Band(f2, 7);
        double xa1 = 0, xa2 = 0, ya1 = 0, ya2 = 0, yb1 = 0, yb2 = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float k = i / (float)n;
            float f = f0 * (1 - 0.12f * k * k);
            phase += f / Rate;
            double x = 2 * (phase - Math.Floor(phase)) - 1; // a buzzy saw, like vocal cords
            double ya = b0a * x + b2a * xa2 - a1a * ya1 - a2a * ya2;
            double yb = b0b * x + b2b * xa2 - a1b * yb1 - a2b * yb2;
            xa2 = xa1; xa1 = x;
            ya2 = ya1; ya1 = ya;
            yb2 = yb1; yb1 = yb;
            float env = MathF.Min(1, k * 12) * MathF.Min(1, (1 - k) * 5);
            buf[s0 + i] += (float)(ya * 1.6 + yb * 0.9) * amp * env;
        }
    }

    /// <summary>Filtered noise burst. The low-pass cutoff glides from c0 to c1 Hz.</summary>
    public static void Noise(float[] buf, float start, float dur, float amp, float c0, float c1, float attack = 0.003f,
        float decay = 12f, bool highpass = false, int seed = 1)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        uint state = (uint)(seed * 2654435761u) | 1u;
        float lp = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            float white = (state & 0xFFFF) / 32768f - 1f;
            float k = n > 1 ? i / (float)(n - 1) : 0;
            float cutoff = c0 * MathF.Pow(c1 / c0, k);
            float a = 1 - MathF.Exp(-MathF.Tau * cutoff / Rate);
            lp += (white - lp) * a;
            float v = highpass ? white - lp : lp;
            float t = i / (float)Rate;
            float env = t < attack ? t / attack : MathF.Exp(-(t - attack) * decay);
            float tail = Math.Min(1f, (n - i) / (0.01f * Rate));
            buf[s0 + i] += v * amp * env * tail;
        }
    }

    /// <summary>
    /// Noise between two cutoffs, for rustles, splashes and grit: a low-pass at <paramref name="high"/>
    /// with everything below <paramref name="low"/> taken out.
    /// </summary>
    public static void Band(float[] buf, float start, float dur, float amp, float low, float high, float attack = 0.003f,
        float decay = 12f, int seed = 1)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        uint state = (uint)(seed * 2654435761u) | 1u;
        float hi = 0, lo = 0;
        float aHi = 1 - MathF.Exp(-MathF.Tau * high / Rate), aLo = 1 - MathF.Exp(-MathF.Tau * low / Rate);
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            float white = (state & 0xFFFF) / 32768f - 1f;
            hi += (white - hi) * aHi;
            lo += (hi - lo) * aLo;
            float t = i / (float)Rate;
            float env = t < attack ? t / attack : MathF.Exp(-(t - attack) * decay);
            float tail = Math.Min(1f, (n - i) / (0.01f * Rate));
            buf[s0 + i] += (hi - lo) * 1.6f * amp * env * tail;
        }
    }

    /// <summary>A plucked string made of decaying harmonics: in tune at any pitch.</summary>
    public static void Pluck(float[] buf, int startSample, float freq, float dur, float amp, float brightness = 1f)
    {
        int n = (int)(dur * Rate);
        for (int h = 1; h <= 6; h++)
        {
            float f = freq * h;
            if (f > Rate / 2.2f) break;
            float ha = amp / MathF.Pow(h, 1.3f) * (h == 1 ? 1 : brightness);
            float dec = 1.6f + 1.4f * h;
            double inc = f / Rate;
            double phase = h * 0.13;
            for (int i = 0; i < n; i++)
            {
                int idx = startSample + i;
                if (idx >= buf.Length) break;
                float t = i / (float)Rate;
                float env = (t < 0.004f ? t / 0.004f : 1f) * MathF.Exp(-t * dec);
                buf[idx] += (float)Math.Sin(phase * Math.Tau) * ha * env;
                phase += inc;
            }
        }
    }

    /// <summary>A soft music-box / bell note.</summary>
    public static void Bell(float[] buf, int startSample, float freq, float dur, float amp)
    {
        int n = (int)(dur * Rate);
        var partials = new (float Mul, float Amp, float Dec)[] { (1f, 1f, 1.6f), (2f, 0.28f, 2.6f), (4.07f, 0.1f, 4.5f) };
        foreach (var (mul, pa, dec) in partials)
        {
            double inc = freq * mul / Rate, phase = 0;
            for (int i = 0; i < n; i++)
            {
                int idx = startSample + i;
                if (idx >= buf.Length) break;
                float t = i / (float)Rate;
                float env = (t < 0.003f ? t / 0.003f : 1f) * MathF.Exp(-t * dec);
                buf[idx] += (float)Math.Sin(phase * Math.Tau) * amp * pa * env;
                phase += inc;
            }
        }
    }

    public static float Midi(int note) => 440f * MathF.Pow(2f, (note - 69) / 12f);

    /// <summary>Schroeder reverb, mixed into the buffer in place.</summary>
    public static void Reverb(float[] buf, float wet, float feedback = 0.78f)
    {
        int[] combs = { 558, 594, 638, 678 };
        int[] allpasses = { 112, 278 };
        var outBuf = new float[buf.Length];
        foreach (int d in combs)
        {
            var line = new float[d];
            int p = 0;
            float damp = 0;
            for (int i = 0; i < buf.Length; i++)
            {
                float y = line[p];
                damp = y * 0.7f + damp * 0.3f;
                line[p] = buf[i] + damp * feedback;
                outBuf[i] += y * 0.25f;
                p = (p + 1) % d;
            }
        }
        foreach (int d in allpasses)
        {
            var line = new float[d];
            int p = 0;
            for (int i = 0; i < outBuf.Length; i++)
            {
                float bufOut = line[p];
                float input = outBuf[i];
                float y = -input + bufOut;
                line[p] = input + bufOut * 0.5f;
                outBuf[i] = y;
                p = (p + 1) % d;
            }
        }
        for (int i = 0; i < buf.Length; i++) buf[i] = buf[i] * (1 - wet * 0.5f) + outBuf[i] * wet;
    }

    public static void Normalize(float[] buf, float peak)
    {
        float max = 0.0001f;
        foreach (float v in buf) max = Math.Max(max, Math.Abs(v));
        float g = peak / max;
        for (int i = 0; i < buf.Length; i++) buf[i] *= g;
    }

    /// <summary>Makes a buffer loop seamlessly by cross-fading its end into its start.</summary>
    public static float[] MakeLoop(float[] buf, float fadeSeconds)
    {
        int fade = (int)(fadeSeconds * Rate);
        int n = buf.Length - fade;
        var outBuf = new float[n];
        Array.Copy(buf, outBuf, n);
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            outBuf[i] = buf[i] * t + buf[n + i] * (1 - t);
        }
        return outBuf;
    }
}
