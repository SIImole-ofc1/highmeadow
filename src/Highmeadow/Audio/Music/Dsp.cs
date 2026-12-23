using Microsoft.Xna.Framework.Audio;

namespace Highmeadow.Audio.Music;

/// <summary>
/// The building blocks of the music: a stereo mix to play into, fast oscillators, filters,
/// a hall reverb, and the mastering that evens out loudness between tracks.
/// </summary>
public static class Dsp
{
    public const int Rate = 32000;
    const int SineSize = 4096;
    static readonly float[] SineTab = MakeSine();

    static float[] MakeSine()
    {
        var t = new float[SineSize + 1];
        for (int i = 0; i <= SineSize; i++) t[i] = MathF.Sin(i * MathF.Tau / SineSize);
        return t;
    }

    /// <summary>sin(2π·phase), with the phase in cycles, from a table.</summary>
    public static float Sin(double phase)
    {
        double p = phase - Math.Floor(phase);
        double x = p * SineSize;
        int i = (int)x;
        float f = (float)(x - i);
        return SineTab[i] + (SineTab[i + 1] - SineTab[i]) * f;
    }

    public static float Midi(double note) => 440f * MathF.Pow(2f, (float)(note - 69) / 12f);

    /// <summary>Smooths the corner of a jump in a waveform, so saws and pulses don't alias.</summary>
    public static float PolyBlep(double t, double dt)
    {
        if (t < dt)
        {
            t /= dt;
            return (float)(t + t - t * t - 1);
        }
        if (t > 1 - dt)
        {
            t = (t - 1) / dt;
            return (float)(t * t + t + t + 1);
        }
        return 0;
    }

    public static float Saw(double phase, double dt)
    {
        double t = phase - Math.Floor(phase);
        return (float)(2 * t - 1) - PolyBlep(t, dt);
    }

    /// <summary>A saw for a phase already kept between 0 and 1.</summary>
    public static float SawWrapped(double t, double dt) => (float)(2 * t - 1) - PolyBlep(t, dt);

    public static float Pulse(double phase, double dt, double duty)
    {
        double t = phase - Math.Floor(phase);
        float v = t < duty ? 1f : -1f;
        v += PolyBlep(t, dt);
        double t2 = t - duty;
        if (t2 < 0) t2 += 1;
        v -= PolyBlep(t2, dt);
        return v;
    }

    public static float Tri(double phase)
    {
        double t = phase - Math.Floor(phase);
        return (float)(t < 0.5 ? 4 * t - 1 : 3 - 4 * t);
    }

    public static (float L, float R) Pan(float pan)
    {
        float a = (Math.Clamp(pan, -1, 1) + 1) * MathF.PI / 4;
        return (MathF.Cos(a), MathF.Sin(a));
    }

    public static float Db(float db) => MathF.Pow(10f, db / 20f);

    // ───────────────────────── Mastering ─────────────────────────

    /// <summary>
    /// Finishes a track: the reverb from the send, tape and vinyl for lo-fi, the fades, then
    /// loudness evened out to the same level as every other track, with a soft limiter on top.
    /// </summary>
    public static void Master(Mix m, float wet, float room, float damp, bool lofi, int seed, float fadeIn, float fadeOut, float target = 0.17f, float floor = 32)
    {
        int n = m.Length;
        // Reverb: the send loses its lows (less mud) and comes in a moment late (a sense of space).
        var hp = Biquad.HighPass(180, 0.7f);
        int pre = (int)(0.018f * Rate);
        var ring = new float[pre];
        // The hall runs at half the sample rate (its tail has no high notes left to lose), which halves its cost.
        var rv = new Freeverb(room, damp, Rate / 2);
        float lastL = 0, lastR = 0;
        for (int i = 0; i + 1 < n; i += 2)
        {
            float v = 0.5f * (hp.Process(m.Send[i]) + hp.Process(m.Send[i + 1]));
            int slot = (i / 2) % (pre / 2);
            float late = ring[slot];
            ring[slot] = v;
            var (l, r) = rv.Process(late);
            m.L[i] += 0.5f * (l + lastL) * wet;
            m.R[i] += 0.5f * (r + lastR) * wet;
            m.L[i + 1] += l * wet;
            m.R[i + 1] += r * wet;
            lastL = l;
            lastR = r;
        }

        if (lofi) Lofi(m, seed);

        // Take out rumble and any offset.
        var hl = Biquad.HighPass(floor, 0.7f);
        var hr = Biquad.HighPass(floor, 0.7f);
        for (int i = 0; i < n; i++)
        {
            m.L[i] = hl.Process(m.L[i]);
            m.R[i] = hr.Process(m.R[i]);
        }

        int fi = (int)(fadeIn * Rate), fo = (int)(fadeOut * Rate);
        for (int i = 0; i < fi && i < n; i++)
        {
            float k = i / (float)fi;
            m.L[i] *= k;
            m.R[i] *= k;
        }
        for (int i = 0; i < fo && i < n; i++)
        {
            float k = i / (float)fo;
            k *= k;
            m.L[n - 1 - i] *= k;
            m.R[n - 1 - i] *= k;
        }

        // Loudness: the loud passages of every track sit at the same level.
        int win = (int)(0.4f * Rate);
        var levels = new List<float>();
        for (int s = 0; s + win <= n; s += win)
        {
            double sum = 0;
            for (int i = s; i < s + win; i++) sum += m.L[i] * m.L[i] + m.R[i] * m.R[i];
            levels.Add((float)Math.Sqrt(sum / (2 * win)));
        }
        levels.Sort();
        float loud = levels.Count > 0 ? levels[(int)(levels.Count * 0.85f)] : 0.1f;
        float gain = target / Math.Max(0.0005f, loud);
        for (int i = 0; i < n; i++)
        {
            m.L[i] = SoftLimit(m.L[i] * gain);
            m.R[i] = SoftLimit(m.R[i] * gain);
        }
    }

    /// <summary>Straight up to 0.75, then a smooth knee that never passes 0.97.</summary>
    public static float SoftLimit(float x)
    {
        float a = MathF.Abs(x);
        if (a <= 0.75f) return x;
        float over = (a - 0.75f) / 0.22f;
        return MathF.Sign(x) * (0.75f + 0.22f * MathF.Tanh(over));
    }

    /// <summary>An old cassette and a record: wobbling pitch, rounded highs, warm saturation, crackle and hiss.</summary>
    static void Lofi(Mix m, int seed)
    {
        int n = m.Length;
        var rng = new Rng(seed * 31 + 7);
        // Wow and flutter: read the track back through a gently swaying delay.
        const int Size = 1024;
        int max = (int)(0.012f * Rate);
        var ringL = new float[Size];
        var ringR = new float[Size];
        double wowHz = 0.42 + rng.Next() * 0.2, flutHz = 5.5 + rng.Next() * 1.5;
        for (int i = 0; i < n; i++)
        {
            ringL[i & (Size - 1)] = m.L[i];
            ringR[i & (Size - 1)] = m.R[i];
            double t = i / (double)Rate;
            double d = max * 0.5 + max * 0.38 * Sin(t * wowHz) + max * 0.04 * Sin(t * flutHz);
            double p = i - d;
            int i0 = (int)Math.Floor(p);
            float f = (float)(p - i0);
            if (i0 < 0)
            {
                m.L[i] = 0;
                m.R[i] = 0;
                continue;
            }
            float l0 = ringL[i0 & (Size - 1)], l1 = ringL[(i0 + 1) & (Size - 1)];
            float r0 = ringR[i0 & (Size - 1)], r1 = ringR[(i0 + 1) & (Size - 1)];
            m.L[i] = l0 + (l1 - l0) * f;
            m.R[i] = r0 + (r1 - r0) * f;
        }
        var lpL = Biquad.LowPass(4300, 0.6f);
        var lpR = Biquad.LowPass(4300, 0.6f);
        var lp2L = Biquad.LowPass(7000, 0.5f);
        var lp2R = Biquad.LowPass(7000, 0.5f);
        float hissLp = 0;
        float crackle = 0;
        var crackleHp = Biquad.HighPass(1500, 0.7f);
        for (int i = 0; i < n; i++)
        {
            float l = lp2L.Process(lpL.Process(m.L[i]));
            float r = lp2R.Process(lpR.Process(m.R[i]));
            l = MathF.Tanh(l * 1.6f) / 1.6f;
            r = MathF.Tanh(r * 1.6f) / 1.6f;
            // Hiss: soft, low, filtered.
            hissLp += (rng.White() - hissLp) * 0.25f;
            // Crackle: now and then a dust speck.
            float c = 0;
            if (rng.Next() < 0.00045f) crackle = (rng.Next() * 0.6f + 0.4f) * (rng.Next() < 0.5f ? -1 : 1);
            c = crackle;
            crackle *= 0.55f;
            float dust = crackleHp.Process(c) * 0.035f + hissLp * 0.0035f;
            m.L[i] = l + dust;
            m.R[i] = r + dust * 0.9f;
        }
    }

    // ───────────────────────── Output ─────────────────────────

    /// <summary>Interleaved 16-bit stereo, ready for the sound device.</summary>
    public static byte[] ToPcm(Mix m)
    {
        var bytes = new byte[m.Length * 4];
        for (int i = 0; i < m.Length; i++)
        {
            short l = (short)(Math.Clamp(m.L[i], -1f, 1f) * 32000);
            short r = (short)(Math.Clamp(m.R[i], -1f, 1f) * 32000);
            bytes[i * 4] = (byte)l;
            bytes[i * 4 + 1] = (byte)(l >> 8);
            bytes[i * 4 + 2] = (byte)r;
            bytes[i * 4 + 3] = (byte)(r >> 8);
        }
        return bytes;
    }

    public static SoundEffect ToEffect(byte[] pcm) => new(pcm, Rate, AudioChannels.Stereo);

    /// <summary>Writes a track as a .wav file, for listening outside the game.</summary>
    public static void WriteWav(string path, byte[] pcm)
    {
        using var f = File.Create(path);
        using var w = new BinaryWriter(f);
        w.Write("RIFF"u8);
        w.Write(36 + pcm.Length);
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)2);
        w.Write(Rate);
        w.Write(Rate * 4);
        w.Write((short)4);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(pcm.Length);
        w.Write(pcm);
    }
}

/// <summary>The stereo mix the instruments play into, plus a mono send to the reverb.</summary>
public sealed class Mix
{
    public readonly float[] L, R, Send;
    public readonly int Length;

    public Mix(int frames)
    {
        L = new float[frames];
        R = new float[frames];
        Send = new float[frames];
        Length = frames;
    }

    public Mix(float seconds) : this((int)(seconds * Dsp.Rate)) { }

    Mix(Mix spare, int frames)
    {
        L = spare.L;
        R = spare.R;
        Send = spare.Send;
        Length = frames;
        Array.Clear(L, 0, frames);
        Array.Clear(R, 0, frames);
        Array.Clear(Send, 0, frames);
    }

    static Mix? _spare;

    /// <summary>
    /// A mix of this many seconds, reusing the big buffers of the last one when they are large
    /// enough: a song's buffers are tens of megabytes, and making new ones for every track makes
    /// the garbage collector work hard while the game is running.
    /// </summary>
    public static Mix Rent(float seconds)
    {
        int frames = (int)(seconds * Dsp.Rate);
        var spare = Interlocked.Exchange(ref _spare, null);
        return new Mix(spare != null && spare.L.Length >= frames ? spare : new Mix(frames + Dsp.Rate * 20), frames);
    }

    public static void Return(Mix m) => _spare = m;
}

/// <summary>A small fast random number source for noise.</summary>
public struct Rng
{
    uint _s;
    public Rng(int seed) => _s = ((uint)seed * 2654435761u) ^ 0x9E3779B9u | 1u;

    public float Next()
    {
        _s ^= _s << 13;
        _s ^= _s >> 17;
        _s ^= _s << 5;
        return (_s & 0xFFFFFF) / 16777216f;
    }

    public float White() => Next() * 2 - 1;
}

/// <summary>A two-pole filter (the cookbook kinds), run sample by sample.</summary>
public struct Biquad
{
    float _b0, _b1, _b2, _a1, _a2, _z1, _z2;

    static Biquad Make(double b0, double b1, double b2, double a0, double a1, double a2) => new()
    {
        _b0 = (float)(b0 / a0), _b1 = (float)(b1 / a0), _b2 = (float)(b2 / a0), _a1 = (float)(a1 / a0), _a2 = (float)(a2 / a0),
    };

    public static Biquad LowPass(float f, float q)
    {
        double w = Math.Tau * Math.Min(f, Dsp.Rate * 0.45) / Dsp.Rate, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a);
    }

    public static Biquad HighPass(float f, float q)
    {
        double w = Math.Tau * Math.Min(f, Dsp.Rate * 0.45) / Dsp.Rate, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return Make((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + a, -2 * c, 1 - a);
    }

    /// <summary>Band-pass with a peak gain of 1.</summary>
    public static Biquad BandPass(float f, float q)
    {
        double w = Math.Tau * Math.Min(f, Dsp.Rate * 0.45) / Dsp.Rate, c = Math.Cos(w), a = Math.Sin(w) / (2 * q);
        return Make(a, 0, -a, 1 + a, -2 * c, 1 - a);
    }

    public float Process(float x)
    {
        float y = _b0 * x + _z1;
        _z1 = _b1 * x - _a1 * y + _z2;
        _z2 = _b2 * x - _a2 * y;
        return y;
    }
}

/// <summary>A state-variable low-pass whose cutoff can sweep smoothly (strings swelling, horns opening).</summary>
public struct Svf
{
    float _ic1, _ic2, _a1, _a2, _a3, _k;

    public void Set(float cutoff, float q)
    {
        float g = MathF.Tan(MathF.PI * Math.Clamp(cutoff, 20, Dsp.Rate * 0.45f) / Dsp.Rate);
        _k = 1 / q;
        _a1 = 1 / (1 + g * (g + _k));
        _a2 = g * _a1;
        _a3 = g * _a2;
    }

    public float Low(float x)
    {
        float v3 = x - _ic2;
        float v1 = _a1 * _ic1 + _a2 * v3;
        float v2 = _ic2 + _a2 * _ic1 + _a3 * v3;
        _ic1 = 2 * v1 - _ic1;
        _ic2 = 2 * v2 - _ic2;
        return v2;
    }
}

/// <summary>
/// A stereo hall reverb in the classic Freeverb layout: eight damped combs and four all-passes
/// for each side, the right side's delays a little longer so the two sides differ.
/// </summary>
public sealed class Freeverb
{
    static readonly int[] Combs = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
    static readonly int[] Passes = { 556, 441, 341, 225 };
    const int Spread = 23;
    readonly float[][] _cl, _cr, _al, _ar;
    readonly int[] _icl, _icr, _ial, _iar;
    readonly float[] _fl, _fr;
    readonly float _feedback, _damp1, _damp2;

    public Freeverb(float room, float damp, int rate = Dsp.Rate)
    {
        double k = rate / 44100.0;
        _cl = Combs.Select(d => new float[(int)(d * k)]).ToArray();
        _cr = Combs.Select(d => new float[(int)((d + Spread) * k)]).ToArray();
        _al = Passes.Select(d => new float[(int)(d * k)]).ToArray();
        _ar = Passes.Select(d => new float[(int)((d + Spread) * k)]).ToArray();
        _icl = new int[8];
        _icr = new int[8];
        _ial = new int[4];
        _iar = new int[4];
        _fl = new float[8];
        _fr = new float[8];
        _feedback = room * 0.28f + 0.7f;
        _damp1 = damp * 0.4f;
        _damp2 = 1 - _damp1;
    }

    public (float L, float R) Process(float input)
    {
        float x = input * 0.015f, l = 0, r = 0;
        for (int c = 0; c < 8; c++)
        {
            l += Comb(_cl[c], ref _icl[c], ref _fl[c], x);
            r += Comb(_cr[c], ref _icr[c], ref _fr[c], x);
        }
        for (int a = 0; a < 4; a++)
        {
            l = Pass(_al[a], ref _ial[a], l);
            r = Pass(_ar[a], ref _iar[a], r);
        }
        return (l, r);
    }

    float Comb(float[] buf, ref int i, ref float store, float x)
    {
        float y = buf[i];
        store = y * _damp2 + store * _damp1;
        buf[i] = x + store * _feedback;
        if (++i >= buf.Length) i = 0;
        return y;
    }

    static float Pass(float[] buf, ref int i, float x)
    {
        float b = buf[i];
        buf[i] = x + b * 0.5f;
        if (++i >= buf.Length) i = 0;
        return b - x;
    }
}
