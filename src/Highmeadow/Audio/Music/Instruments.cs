namespace Highmeadow.Audio.Music;

/// <summary>One note to play: when (seconds), how long, which pitch (MIDI), how hard, where, and how much reverb.</summary>
public readonly record struct Hit(double Time, double Dur, double Pitch, float Vel, float Pan, float Send, float Amp = 1);

/// <summary>
/// A pitched instrument. Each one measures its own loudness the first time it plays, so a flute
/// and a harp arrive at the mix at the same level and the arranger only has to think about balance.
/// </summary>
public abstract class Voice
{
    /// <summary>A pitch the instrument usually plays at, for measuring its loudness.</summary>
    public int RefPitch = 64;

    float _norm = -1;

    public void Play(Mix m, Hit h, ref Rng rng)
    {
        if (_norm < 0) _norm = Calibrate();
        Render(m, h, _norm * h.Amp, ref rng);
    }

    protected abstract void Render(Mix m, Hit h, float gain, ref Rng rng);

    /// <summary>The note played to measure the loudness: how long it is, and from when on it counts (slow ones swell for a while first).</summary>
    protected virtual (float Seconds, float From) Trial => (0.9f, 0);

    float Calibrate()
    {
        var (seconds, from) = Trial;
        var test = new Mix(seconds + 0.5f);
        var r = new Rng(5);
        Render(test, new Hit(0.02, seconds, RefPitch, 0.75f, 0, 0), 1, ref r);
        double sum = 0;
        int a = (int)(from * Dsp.Rate), b = (int)((seconds + 0.1) * Dsp.Rate);
        for (int i = a; i < b; i++) sum += test.L[i] * test.L[i] + test.R[i] * test.R[i];
        float rms = (float)Math.Sqrt(sum / (b - a));
        return rms > 1e-6f ? 0.1f / rms : 1;
    }

    /// <summary>Where a note's samples land in the mix, clipped to its end.</summary>
    protected static bool Span(Mix m, double time, double seconds, out int start, out int count)
    {
        start = (int)(time * Dsp.Rate);
        count = (int)(seconds * Dsp.Rate);
        if (start < 0)
        {
            count += start;
            start = 0;
        }
        count = Math.Min(count, m.Length - start);
        return count > 8;
    }

    protected static void Emit(Mix m, int i, float v, float gl, float gr, float send)
    {
        m.L[i] += v * gl;
        m.R[i] += v * gr;
        m.Send[i] += v * send;
    }

    /// <summary>Seconds for a note to fade 60 dB, as a per-sample multiplier.</summary>
    protected static float Fall(float seconds) => MathF.Pow(10f, -3f / (Math.Max(0.005f, seconds) * Dsp.Rate));

    /// <summary>A short fade at both ends so no note clicks.</summary>
    protected static float Edge(int i, int count)
    {
        const int In = 24, Out = 260;
        if (i < In) return i / (float)In;
        int left = count - i;
        return left < Out ? left / (float)Out : 1;
    }
}

/// <summary>
/// A plucked string (Karplus–Strong): a burst of noise circulating in a tuned delay that loses
/// its highs as it goes round. Guitar, harp, mandolin, pizzicato and double bass are all this,
/// set differently.
/// </summary>
public sealed class Pluck : Voice
{
    /// <summary>0 dark and woody, 1 bright and steely.</summary>
    public float Bright = 0.5f;
    /// <summary>Seconds a G3 rings before fading away; higher notes ring shorter.</summary>
    public float Sustain = 3f;
    /// <summary>Seconds to die away once the note is let go.</summary>
    public float Release = 0.12f;
    /// <summary>Where along the string it is plucked (0.5 is the middle: hollow).</summary>
    public float Position = 0.18f;
    /// <summary>How much the wooden body resonates, and at what pitch.</summary>
    public float Body = 0.3f, BodyHz = 110;
    /// <summary>A sine under the string, for the weight of a double bass.</summary>
    public float Thump;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        double period = Dsp.Rate / f;
        float s = 0.5f - 0.38f * Math.Clamp(Bright, 0, 1);
        int n = (int)Math.Floor(period - s - 0.15);
        if (n < 2) return;
        float d = (float)(period - s - n);
        float c = (1 - d) / (1 + d);
        float t60 = Math.Clamp(Sustain * MathF.Pow((float)f / 196f, -0.55f), 0.12f, 14f);
        float dur = (float)Math.Min(h.Dur, t60);
        if (!Span(m, h.Time, dur + Release * 1.1f, out int start, out int count)) return;

        var buf = new float[n];
        float cut = Math.Clamp(0.1f + Bright * (0.25f + 0.65f * h.Vel), 0.05f, 1f);
        float lp = 0;
        for (int i = 0; i < n; i++)
        {
            lp += (rng.White() - lp) * cut;
            buf[i] = lp;
        }
        int p = Math.Clamp((int)(n * Position), 1, n - 1);
        for (int i = n - 1; i >= p; i--) buf[i] -= buf[i - p];
        float mean = 0;
        for (int i = 0; i < n; i++) mean += buf[i];
        mean /= n;
        for (int i = 0; i < n; i++) buf[i] -= mean;

        float gHold = MathF.Pow(10f, -3f * (float)period / (t60 * Dsp.Rate));
        float gRel = MathF.Pow(10f, -3f * (float)period / (Math.Max(0.01f, Release) * Dsp.Rate));
        int off = (int)(dur * Dsp.Rate);
        var (gl, gr) = Dsp.Pan(h.Pan);
        float amp = gain * MathF.Pow(h.Vel, 1.2f);
        gl *= amp;
        gr *= amp;
        var b1 = Biquad.BandPass(BodyHz, 1.3f);
        var b2 = Biquad.BandPass(BodyHz * 2.2f, 1.7f);
        double tw = Math.Tau * f / Dsp.Rate;
        float thumpFall = Fall(0.9f), thumpEnv = Thump;
        int pos = 0;
        float last = 0, apX = 0, apY = 0, dcX = 0, dcY = 0;
        for (int i = 0; i < count; i++)
        {
            float y = buf[pos];
            float g = i < off ? gHold : gRel;
            float filt = g * ((1 - s) * y + s * last);
            last = y;
            float ap = c * filt + apX - c * apY;
            apX = filt;
            apY = ap;
            buf[pos] = ap;
            if (++pos >= n) pos = 0;

            float v = y + Body * (1.6f * b1.Process(y) + b2.Process(y));
            if (Thump > 0)
            {
                v += thumpEnv * MathF.Sin((float)(tw * i));
                thumpEnv *= i < off ? thumpFall : gRel;
            }
            float dc = v - dcX + 0.995f * dcY;
            dcX = v;
            dcY = dc;
            Emit(m, start + i, dc * Edge(i, count), gl, gr, h.Send);
        }
    }
}

/// <summary>
/// A piano from its partials: slightly stretched overtones, two strings a hair apart, a quick
/// first fade then a long singing tail, and the felt hammer's knock.
/// </summary>
public sealed class Piano : Voice
{
    public float Bright = 0.6f, Decay = 1f, Release = 0.16f, Hammer = 0.04f;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        int k = Math.Clamp((int)(9000 / f), 1, 10);
        double inharm = 0.00007 * Math.Exp((h.Pitch - 48) / 17.0);
        float slow = Math.Clamp(Decay * 7.5f * MathF.Pow(2f, -(float)(h.Pitch - 40) / 15f), 0.7f, 14f);
        float dur = (float)Math.Min(h.Dur, slow);
        if (!Span(m, h.Time, dur + Release * 1.15f, out int start, out int count)) return;

        int voices = k + Math.Min(3, k);
        var co = new double[voices];
        var y1 = new double[voices];
        var y2 = new double[voices];
        var amp = new float[voices];
        var dFast = new float[voices];
        var dSlow = new float[voices];
        var eFast = new float[voices];
        var eSlow = new float[voices];
        float tilt = 2.1f - 1.3f * Math.Clamp(Bright * (0.4f + 0.8f * h.Vel), 0, 1.2f);
        float norm = 0;
        for (int j = 0; j < voices; j++)
        {
            int part = j < k ? j + 1 : j - k + 1;
            double fp = part * f * Math.Sqrt(1 + inharm * part * part);
            if (j >= k) fp *= 1.0007;
            if (fp > Dsp.Rate * 0.45) continue;
            double w = Math.Tau * fp / Dsp.Rate;
            co[j] = 2 * Math.Cos(w);
            y1[j] = Math.Sin(w);
            y2[j] = 0;
            float a = MathF.Pow(part, -tilt) * (0.35f + 0.65f * MathF.Abs(MathF.Sin(MathF.PI * part * 0.118f)));
            if (j >= k) a *= 0.55f;
            amp[j] = a;
            norm += a;
            float ts = slow / (1 + 0.32f * (part - 1));
            dSlow[j] = Fall(ts);
            dFast[j] = Fall(ts * 0.13f);
            eFast[j] = 0.62f;
            eSlow[j] = 0.38f;
        }
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * MathF.Pow(h.Vel, 1.1f) / Math.Max(0.5f, norm);
        int off = (int)(dur * Dsp.Rate);
        float rel = 1, relFall = Fall(Release);
        float hammer = Hammer * h.Vel, hamFall = Fall(0.03f), hlp = 0;
        // Partials are summed a block at a time, their fades stepped once per block.
        const int Block = 32;
        var buf = new float[Block];
        var dfB = new float[voices];
        var dsB = new float[voices];
        for (int j = 0; j < voices; j++)
        {
            dfB[j] = MathF.Pow(dFast[j], Block);
            dsB[j] = MathF.Pow(dSlow[j], Block);
        }
        for (int b0 = 0; b0 < count; b0 += Block)
        {
            int nb = Math.Min(Block, count - b0);
            Array.Clear(buf, 0, nb);
            for (int j = 0; j < voices; j++)
            {
                if (amp[j] == 0) continue;
                float e0 = (eFast[j] + eSlow[j]) * amp[j];
                eFast[j] *= dfB[j];
                eSlow[j] *= dsB[j];
                float e1 = (eFast[j] + eSlow[j]) * amp[j];
                if (e0 < 1e-5f)
                {
                    amp[j] = 0;
                    continue;
                }
                float de = (e1 - e0) / nb, e = e0;
                double c = co[j], a1 = y1[j], a2 = y2[j];
                for (int i = 0; i < nb; i++)
                {
                    double y = c * a1 - a2;
                    a2 = a1;
                    a1 = y;
                    buf[i] += (float)a2 * e;
                    e += de;
                }
                y1[j] = a1;
                y2[j] = a2;
            }
            for (int i = 0; i < nb; i++)
            {
                int ii = b0 + i;
                hlp += (rng.White() - hlp) * 0.25f;
                float v = buf[i] + hlp * hammer;
                hammer *= hamFall;
                if (ii >= off) rel *= relFall;
                v *= level * rel * Edge(ii, count);
                Emit(m, start + ii, v, gl, gr, h.Send);
            }
        }
    }
}

/// <summary>A tine electric piano by frequency modulation: warm and bell-ish, with a slow stereo tremolo.</summary>
public sealed class EPiano : Voice
{
    public float Index = 1.4f, Tine = 0.18f, Decay = 2.6f, Release = 0.2f, Trem = 0.22f, TremHz = 4.2f;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        float decay = Decay * MathF.Pow(2f, -(float)(h.Pitch - 60) / 24f);
        float dur = (float)Math.Min(h.Dur, decay * 1.5f);
        if (!Span(m, h.Time, dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * MathF.Pow(h.Vel, 1.15f);
        double ph = 0, dph = f / Dsp.Rate;
        float env = 1, fall = Fall(decay), relFall = Fall(Release), idxEnv = 1, idxFall = Fall(0.9f), tine = Tine * h.Vel, tineFall = Fall(0.25f);
        float idx = Index * (0.5f + 0.7f * h.Vel);
        int off = (int)(dur * Dsp.Rate);
        double trem = rng.Next();
        for (int i = 0; i < count; i++)
        {
            float mod = Dsp.Sin(ph) * idx * (0.3f + 0.7f * idxEnv);
            float v = Dsp.Sin(ph + mod / Math.Tau) + tine * Dsp.Sin(ph * 7.0);
            ph += dph;
            idxEnv *= idxFall;
            tine *= tineFall;
            env *= i < off ? fall : relFall;
            v *= env * level * Edge(i, count);
            float tr = Trem * Dsp.Sin(trem + i * TremHz / Dsp.Rate);
            m.L[start + i] += v * gl * (1 + tr);
            m.R[start + i] += v * gr * (1 - tr);
            m.Send[start + i] += v * h.Send;
        }
    }
}

/// <summary>
/// Struck bars and tines, from their ringing modes: marimba, vibraphone, glockenspiel, celesta,
/// music box, kalimba and bells.
/// </summary>
public sealed class Mallet : Voice
{
    public (float Ratio, float Amp, float Decay)[] Modes = { (1, 1, 1) };
    /// <summary>Seconds a C5 rings; low notes ring longer.</summary>
    public float Decay = 1.2f;
    public float Click = 0.04f, Trem, TremHz = 5.2f, Detune, Attack = 0.0015f;
    /// <summary>When true the bar is damped at the end of the written note (vibraphone pedal up).</summary>
    public bool Damped;

    public static Mallet Marimba() => new() { Modes = new[] { (1f, 1f, 1f), (3.99f, 0.3f, 0.3f), (10.6f, 0.08f, 0.1f) }, Decay = 0.9f, Click = 0.06f, RefPitch = 67 };
    public static Mallet Vibes() => new() { Modes = new[] { (1f, 1f, 1f), (4.0f, 0.2f, 0.35f), (10.1f, 0.05f, 0.12f) }, Decay = 3.2f, Trem = 0.28f, Damped = true, Click = 0.02f, RefPitch = 69 };
    public static Mallet Glock() => new() { Modes = new[] { (1f, 1f, 1f), (2.76f, 0.35f, 0.55f), (5.4f, 0.16f, 0.35f), (8.93f, 0.08f, 0.25f) }, Decay = 2.4f, Click = 0.03f, RefPitch = 84 };
    public static Mallet Celesta() => new() { Modes = new[] { (1f, 1f, 1f), (2f, 0.18f, 0.5f), (3f, 0.08f, 0.35f), (4.07f, 0.06f, 0.3f) }, Decay = 1.6f, Click = 0.02f, Attack = 0.002f, RefPitch = 79 };
    public static Mallet MusicBox() => new() { Modes = new[] { (1f, 1f, 1f), (2.0f, 0.22f, 0.55f), (3.01f, 0.1f, 0.4f), (5.93f, 0.12f, 0.2f) }, Decay = 1.9f, Click = 0.05f, Detune = 4, RefPitch = 84 };
    public static Mallet Kalimba() => new() { Modes = new[] { (1f, 1f, 1f), (5.95f, 0.18f, 0.18f), (13.3f, 0.06f, 0.07f) }, Decay = 1.3f, Click = 0.07f, Detune = 3, RefPitch = 72 };
    public static Mallet Bell() => new() { Modes = new[] { (0.5f, 0.35f, 1.3f), (1f, 1f, 1f), (1.19f, 0.3f, 0.7f), (1.5f, 0.25f, 0.6f), (2.0f, 0.2f, 0.5f), (2.74f, 0.12f, 0.35f) }, Decay = 4f, Click = 0.02f, RefPitch = 72 };

    /// <summary>A great church bell: its hum an octave below, and the minor third in it that makes bells sound sad.</summary>
    public static Mallet Toll() => new() { Modes = new[] { (0.5f, 0.6f, 1.2f), (1f, 1f, 1f), (1.19f, 0.62f, 0.8f), (1.5f, 0.3f, 0.6f), (2.0f, 0.75f, 0.55f), (2.52f, 0.3f, 0.35f), (2.66f, 0.24f, 0.3f), (3.01f, 0.3f, 0.26f), (4.16f, 0.24f, 0.16f), (5.43f, 0.14f, 0.1f) }, Decay = 5f, Click = 0.05f, RefPitch = 50 };
    /// <summary>Iron on iron.</summary>
    public static Mallet Anvil() => new() { Modes = new[] { (1f, 1f, 1f), (1.47f, 0.8f, 0.8f), (2.09f, 0.7f, 0.6f), (2.56f, 0.55f, 0.5f), (3.41f, 0.5f, 0.35f), (4.93f, 0.35f, 0.25f), (6.7f, 0.25f, 0.15f) }, Decay = 0.9f, Click = 0.25f, Detune = 12, RefPitch = 74 };
    /// <summary>A xylophone, dry as old bones.</summary>
    public static Mallet Bones() => new() { Modes = new[] { (1f, 1f, 1f), (3.01f, 0.5f, 0.4f), (6.1f, 0.22f, 0.2f), (9.8f, 0.1f, 0.1f) }, Decay = 0.42f, Click = 0.35f, Detune = 6, RefPitch = 70 };
    /// <summary>A music box that has lain in the damp for a hundred years: every tooth of its comb is a little out.</summary>
    public static Mallet BrokenBox() => new() { Modes = new[] { (1f, 1f, 1f), (1.012f, 0.7f, 0.9f), (2.03f, 0.24f, 0.5f), (3.04f, 0.12f, 0.35f), (5.93f, 0.14f, 0.18f) }, Decay = 2.1f, Click = 0.09f, Detune = 26, RefPitch = 80 };

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch + (Detune > 0 ? rng.White() * Detune / 100 : 0));
        float t = Math.Clamp(Decay * MathF.Pow(2f, -(float)(h.Pitch - 72) / 20f), 0.15f, 8f);
        float len = Damped ? Math.Min(t, (float)h.Dur + 0.25f) : t;
        if (!Span(m, h.Time, len, out int start, out int count)) return;
        int k = Modes.Length;
        var co = new double[k];
        var y1 = new double[k];
        var y2 = new double[k];
        var amp = new float[k];
        var fall = new float[k];
        for (int j = 0; j < k; j++)
        {
            double fp = f * Modes[j].Ratio;
            if (fp > Dsp.Rate * 0.45) continue;
            double w = Math.Tau * fp / Dsp.Rate;
            co[j] = 2 * Math.Cos(w);
            y1[j] = Math.Sin(w);
            amp[j] = Modes[j].Amp * (j == 0 ? 1 : 0.6f + 0.6f * h.Vel);
            fall[j] = Fall(t * Modes[j].Decay);
        }
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * MathF.Pow(h.Vel, 1.1f);
        int off = Damped ? (int)(h.Dur * Dsp.Rate) : int.MaxValue;
        float damp = 1, dampFall = Fall(0.18f), click = Click * h.Vel, clickFall = Fall(0.012f), clp = 0;
        int attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        for (int i = 0; i < count; i++)
        {
            double sum = 0;
            for (int j = 0; j < k; j++)
            {
                if (amp[j] == 0) continue;
                double y = co[j] * y1[j] - y2[j];
                y2[j] = y1[j];
                y1[j] = y;
                sum += y2[j] * amp[j];
                amp[j] *= fall[j];
            }
            clp += (rng.White() - clp) * 0.35f;
            float v = (float)sum + clp * click;
            click *= clickFall;
            if (i >= off) damp *= dampFall;
            if (Trem > 0) v *= 1 - Trem * (0.5f + 0.5f * Dsp.Sin(i * TremHz / (double)Dsp.Rate));
            if (i < attack) v *= i / (float)attack;
            Emit(m, start + i, v * level * damp * Edge(i, count), gl, gr, h.Send);
        }
    }
}

/// <summary>
/// Bowed strings: a solo fiddle or cello with a singing vibrato, or a whole section of slightly
/// different players spread across the stereo field.
/// </summary>
public sealed class Bowed : Voice
{
    public int Players = 1;
    public float Detune = 7, Attack = 0.08f, Release = 0.28f, Bright = 0.55f, Vibrato = 0.2f, VibHz = 5.4f, Spread = 0.6f, Body = 0.4f, Noise = 0.012f;

    public static Bowed Fiddle() => new() { Players = 1, Attack = 0.05f, Release = 0.18f, Bright = 0.62f, Vibrato = 0.17f, RefPitch = 76 };
    public static Bowed Cello() => new() { Players = 1, Attack = 0.09f, Release = 0.3f, Bright = 0.45f, Vibrato = 0.15f, VibHz = 5f, RefPitch = 52 };
    public static Bowed Section() => new() { Players = 3, Attack = 0.16f, Release = 0.5f, Bright = 0.45f, Vibrato = 0.1f, Detune = 9, RefPitch = 67 };
    public static Bowed Pad() => new() { Players = 2, Attack = 0.6f, Release = 1.1f, Bright = 0.3f, Vibrato = 0.06f, Detune = 10, Noise = 0.004f, RefPitch = 60 };

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        int n = Players;
        var ph = new double[n];
        var inc = new double[n];
        var pl = new float[n];
        var pr = new float[n];
        for (int v = 0; v < n; v++)
        {
            ph[v] = rng.Next();
            float spread = n == 1 ? 0 : (v / (float)(n - 1) * 2 - 1);
            float cents = spread * Detune + rng.White() * Detune * 0.3f;
            inc[v] = f * Math.Pow(2, cents / 1200) / Dsp.Rate;
            (pl[v], pr[v]) = Dsp.Pan(Math.Clamp(h.Pan + spread * Spread, -1, 1));
        }
        var fl = new Svf();
        var fr = new Svf();
        var b1 = Biquad.BandPass(2700, 1.1f);
        var b2 = Biquad.BandPass(440, 0.9f);
        float level = gain * (0.4f + 0.6f * h.Vel) / MathF.Sqrt(n);
        int off = (int)(h.Dur * Dsp.Rate);
        int attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release);
        double vibPh = rng.Next(), vibRate = (VibHz + rng.White() * 0.3f) / Dsp.Rate;
        float noiseLp = 0;
        double vib = 1;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            a = a * a * (3 - 2 * a);
            if (i >= off) rel *= relFall;
            float env = a * rel;
            if ((i & 15) == 0)
            {
                // Filter and vibrato move slowly; working them out every 16 samples is plenty.
                float cut = (float)f * (1.6f + 7f * Bright * h.Vel * (0.5f + 0.5f * env));
                fl.Set(Math.Min(cut, 7500), 0.7f);
                fr.Set(Math.Min(cut, 7500), 0.7f);
                float vibDepth = Vibrato * Math.Clamp((i / (float)Dsp.Rate - 0.18f) / 0.35f, 0, 1);
                vib = 1 + vibDepth * Dsp.Sin(vibPh) * 0.0578;
                vibPh += vibRate * 16;
            }
            float sl = 0, sr = 0;
            for (int v = 0; v < n; v++)
            {
                double d = inc[v] * vib;
                ph[v] += d;
                if (ph[v] >= 1) ph[v] -= 1;
                float s = Dsp.SawWrapped(ph[v], d);
                sl += s * pl[v];
                sr += s * pr[v];
            }
            noiseLp += (rng.White() - noiseLp) * 0.5f;
            float nz = noiseLp * Noise * 4;
            sl = fl.Low(sl + nz);
            sr = fr.Low(sr + nz);
            float mid = 0.5f * (sl + sr);
            float body = Body * (b1.Process(mid) + 1.2f * b2.Process(mid));
            sl += body;
            sr += body;
            float e = env * level * Edge(i, count);
            m.L[start + i] += sl * e;
            m.R[start + i] += sr * e;
            m.Send[start + i] += (sl + sr) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>
/// Breath instruments. Flutes and whistles are a few soft harmonics and air; reeds (clarinet,
/// oboe, accordion) are a pulse wave shaped by filters.
/// </summary>
public sealed class Wind : Voice
{
    public float[] Harmonics = { 1, 0.2f, 0.07f };
    public float Breath = 0.035f, Chiff = 0.1f, Attack = 0.045f, Release = 0.09f, Vibrato = 0.12f, VibHz = 5f, VibDelay = 0.22f;
    /// <summary>Above zero, a pulse wave of this width (reeds) instead of the harmonics.</summary>
    public float Duty;
    /// <summary>For reeds: the low-pass cutoff as a multiple of the pitch, and an optional nasal formant.</summary>
    public float Cutoff = 5, Formant, FormantHz = 1200;
    /// <summary>A second reed a few cents away, for the shimmer of an accordion.</summary>
    public float Musette;

    public static Wind Flute() => new() { Harmonics = new[] { 1f, 0.22f, 0.07f, 0.03f }, Breath = 0.045f, Chiff = 0.12f, Attack = 0.05f, RefPitch = 79 };
    public static Wind Whistle() => new() { Harmonics = new[] { 1f, 0.3f, 0.1f, 0.04f }, Breath = 0.03f, Chiff = 0.18f, Attack = 0.02f, Vibrato = 0.06f, VibDelay = 0.35f, RefPitch = 81 };
    public static Wind Ocarina() => new() { Harmonics = new[] { 1f, 0.04f, 0.06f }, Breath = 0.03f, Chiff = 0.05f, Attack = 0.06f, Vibrato = 0.1f, RefPitch = 76 };
    public static Wind Clarinet() => new() { Duty = 0.5f, Cutoff = 4.5f, Breath = 0.01f, Chiff = 0.03f, Attack = 0.04f, Vibrato = 0.04f, RefPitch = 67 };
    public static Wind Oboe() => new() { Duty = 0.16f, Cutoff = 9f, Formant = 0.9f, FormantHz = 1150, Breath = 0.008f, Chiff = 0.04f, Attack = 0.035f, Vibrato = 0.13f, VibHz = 5.6f, RefPitch = 72 };
    public static Wind Accordion() => new() { Duty = 0.38f, Cutoff = 8f, Musette = 9, Breath = 0.004f, Chiff = 0.02f, Attack = 0.03f, Vibrato = 0, Release = 0.07f, RefPitch = 69 };
    public static Wind SoftLead() => new() { Harmonics = new[] { 1f, 0.12f, 0.05f }, Breath = 0.02f, Chiff = 0.04f, Attack = 0.07f, Vibrato = 0.08f, RefPitch = 74 };

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * (0.35f + 0.65f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate);
        int attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), chiff = Chiff * (0.5f + h.Vel), chiffFall = Fall(0.06f);
        var air = Biquad.BandPass((float)Math.Min(f * 2, 9000), 2.2f);
        var hiss = Biquad.HighPass(3000, 0.7f);
        var lp = new Svf();
        lp.Set((float)Math.Min(f * Cutoff, 8000), 0.75f);
        var lp2 = new Svf();
        lp2.Set((float)Math.Min(f * Cutoff * 1.3, 9000), 0.6f);
        var form = Biquad.BandPass(FormantHz, 2.2f);
        var form2 = Biquad.BandPass(FormantHz * 2.4f, 3f);
        double ph = 0, ph2 = rng.Next(), vibPh = rng.Next(), inc = f / Dsp.Rate;
        double musette = Math.Pow(2, Musette / 1200);
        int nh = Harmonics.Length;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            if (i >= off) rel *= relFall;
            if ((i & 15) == 0)
            {
                float t = i / (float)Dsp.Rate;
                float vd = Vibrato * Math.Clamp((t - VibDelay) / 0.3f, 0, 1);
                inc = f * (1 + vd * Dsp.Sin(vibPh) * 0.0578) / Dsp.Rate;
                vibPh += VibHz * 16.0 / Dsp.Rate;
            }
            ph += inc;
            float v;
            if (Duty > 0)
            {
                v = Dsp.Pulse(ph, inc, Duty);
                if (Musette > 0)
                {
                    ph2 += inc * musette;
                    v = 0.6f * (v + Dsp.Pulse(ph2, inc * musette, Duty)) + 0.25f * Dsp.Pulse(ph * 0.5, inc * 0.5, 0.5);
                }
                v = lp2.Low(lp.Low(v));
                if (Formant > 0) v += Formant * (form.Process(v) * 1.4f + form2.Process(v) * 0.7f);
            }
            else
            {
                v = 0;
                for (int k = 0; k < nh; k++) v += Harmonics[k] * Dsp.Sin(ph * (k + 1));
            }
            float nz = rng.White();
            v += air.Process(nz) * Breath * 6 + hiss.Process(nz) * chiff;
            chiff *= chiffFall;
            Emit(m, start + i, v * a * rel * level * Edge(i, count), gl, gr, h.Send);
        }
    }
}

/// <summary>A French horn: a mellow saw that opens up as it is blown harder.</summary>
public sealed class Horn : Voice
{
    public float Attack = 0.09f, Release = 0.22f, Bright = 0.5f;

    public Horn() => RefPitch = 60;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * (0.35f + 0.65f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate);
        int attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release);
        var lp = new Svf();
        var lp2 = new Svf();
        double p1 = rng.Next(), p2 = rng.Next(), vibPh = rng.Next();
        double i1 = f / Dsp.Rate, i2 = f * 1.0025 / Dsp.Rate;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            float blat = i < attack * 2 ? 1 - i / (2f * attack) : 0;
            if (i >= off) rel *= relFall;
            float env = a * rel;
            if ((i & 15) == 0)
            {
                float cut = (float)f * (1.3f + Bright * h.Vel * (2.2f * env + 2.5f * blat));
                lp.Set(Math.Min(cut, 4000), 0.8f);
                lp2.Set(Math.Min(cut * 1.2f, 4500), 0.6f);
            }
            double vib = 1 + 0.0025 * Dsp.Sin(vibPh) * Math.Clamp(i / (float)Dsp.Rate - 0.3f, 0, 1);
            vibPh += 4.8 / Dsp.Rate;
            p1 += i1 * vib;
            p2 += i2 * vib;
            float v = 0.5f * (Dsp.Saw(p1, i1) + Dsp.Saw(p2, i2)) + 0.4f * Dsp.Sin(p1);
            v = lp2.Low(lp.Low(v));
            Emit(m, start + i, v * env * level * Edge(i, count), gl, gr, h.Send);
        }
    }
}

/// <summary>Voices singing a vowel: saws through three formant filters, slow to swell and slow to fade.</summary>
public sealed class Choir : Voice
{
    public float Attack = 0.35f, Release = 0.8f;
    /// <summary>0 is "ah", 1 is "oo".</summary>
    public float Vowel;

    public Choir() => RefPitch = 64;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        float f1 = 750 - 420 * Vowel, f2 = 1150 - 350 * Vowel, f3 = 2700 - 400 * Vowel;
        var b1 = Biquad.BandPass(f1, 4);
        var b2 = Biquad.BandPass(f2, 6);
        var b3 = Biquad.BandPass(f3, 9);
        var c1 = Biquad.BandPass(f1 * 1.04f, 4);
        var c2 = Biquad.BandPass(f2 * 1.03f, 6);
        var c3 = Biquad.BandPass(f3 * 1.02f, 9);
        var (gl, gr) = Dsp.Pan(h.Pan - 0.25f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.25f);
        float level = gain * (0.4f + 0.6f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate);
        int attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release);
        double pa = rng.Next(), pb = rng.Next(), pc = rng.Next(), vib = rng.Next();
        double ia = f / Dsp.Rate, ib = f * 1.004 / Dsp.Rate, ic = f * 0.9965 / Dsp.Rate;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            if (i >= off) rel *= relFall;
            double v = 1 + 0.003 * Dsp.Sin(vib);
            vib += 5.1 / Dsp.Rate;
            pa += ia * v;
            pb += ib * v;
            pc += ic * v;
            float s1 = Dsp.Saw(pa, ia) + 0.7f * Dsp.Saw(pc, ic);
            float s2 = Dsp.Saw(pb, ib) + 0.7f * Dsp.Saw(pc, ic);
            float l = b1.Process(s1) + 0.5f * b2.Process(s1) + 0.18f * b3.Process(s1);
            float r = c1.Process(s2) + 0.5f * c2.Process(s2) + 0.18f * c3.Process(s2);
            float e = a * a * rel * level * Edge(i, count);
            m.L[start + i] += (l * gl + r * hl) * e;
            m.R[start + i] += (l * gr + r * hr) * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>A round sine bass for lo-fi, warmed with a little saturation.</summary>
public sealed class SubBass : Voice
{
    public float Release = 0.07f, Drive = 1.6f;

    public SubBass() => RefPitch = 40;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * (0.45f + 0.55f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate);
        float rel = 1, relFall = Fall(Release), env = 1, fall = Fall(3.5f);
        int attack = (int)(0.006f * Dsp.Rate);
        double ph = 0, inc = f / Dsp.Rate;
        for (int i = 0; i < count; i++)
        {
            ph += inc;
            float v = Dsp.Sin(ph) + 0.18f * Dsp.Sin(ph * 2);
            v = MathF.Tanh(v * Drive) / MathF.Tanh(Drive);
            if (i >= off) rel *= relFall;
            env *= fall;
            float a = i < attack ? i / (float)attack : 1;
            Emit(m, start + i, v * a * env * rel * level * Edge(i, count), gl, gr, h.Send);
        }
    }
}

public enum ChipWave { Pulse12, Pulse25, Pulse50, Triangle }

/// <summary>
/// An old game-console channel: a pulse at one of three widths or a stepped triangle, with its
/// volume moving in sixteen steps sixty times a second, delayed vibrato and an optional scoop up.
/// </summary>
public sealed class Chip : Voice
{
    public ChipWave Wave = ChipWave.Pulse25;
    public float Decay = 0.5f, Sustain = 0.55f, Release = 0.04f, Vibrato = 0.18f, VibDelay = 0.22f, VibHz = 6f, Scoop;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 2f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain;
        int off = (int)(h.Dur * Dsp.Rate);
        double duty = Wave switch { ChipWave.Pulse12 => 0.125, ChipWave.Pulse25 => 0.25, _ => 0.5 };
        double ph = 0;
        int frame = Dsp.Rate / 60;
        float vol = 0;
        double inc = f / Dsp.Rate;
        for (int i = 0; i < count; i++)
        {
            if (i % frame == 0)
            {
                float t = i / (float)Dsp.Rate;
                float env = t < Decay ? 1 - (1 - Sustain) * (t / Decay) : Sustain;
                if (i >= off) env *= Math.Max(0, 1 - (i - off) / (Release * Dsp.Rate));
                if (Wave == ChipWave.Triangle) env = i < off ? 1 : 0;
                vol = MathF.Round(env * h.Vel * 15) / 15f;
                float semis = Vibrato * Math.Clamp((t - VibDelay) / 0.15f, 0, 1) * Dsp.Sin(t * VibHz);
                if (Scoop > 0 && t < 0.06f) semis -= Scoop * (1 - t / 0.06f);
                inc = f * Math.Pow(2, semis / 12) / Dsp.Rate;
            }
            ph += inc;
            float v = Wave == ChipWave.Triangle
                ? MathF.Round(Dsp.Tri(ph) * 7.5f) / 7.5f
                : Dsp.Pulse(ph, inc, duty);
            Emit(m, start + i, v * vol * level * Edge(i, count), gl, gr, h.Send);
        }
    }
}

public enum Drum
{
    Kick, Snare, Rim, Clap, Hat, OpenHat, Shaker, Tambourine, Crash, Swell, Frame, Timpani, Triangle, Woodblock, Brush, BassDrum,
}

public enum KitStyle { Acoustic, Lofi, Chip, Orchestral }

/// <summary>Every drum and shaker, each with a set of different kits: acoustic, dusty lo-fi, console noise, or orchestra.</summary>
public sealed class Drums
{
    public KitStyle Style;
    readonly Dictionary<Drum, float> _norm = new();

    public Drums(KitStyle style) => Style = style;

    /// <summary>The level each drum sits at against the others.</summary>
    static float Level(Drum d) => d switch
    {
        Drum.Kick => 1f,
        Drum.BassDrum => 0.9f,
        Drum.Snare => 0.75f,
        Drum.Rim => 0.45f,
        Drum.Clap => 0.6f,
        Drum.Hat => 0.3f,
        Drum.OpenHat => 0.3f,
        Drum.Shaker => 0.28f,
        Drum.Tambourine => 0.32f,
        Drum.Crash => 0.45f,
        Drum.Swell => 0.4f,
        Drum.Frame => 0.8f,
        Drum.Timpani => 0.9f,
        Drum.Triangle => 0.22f,
        Drum.Woodblock => 0.35f,
        Drum.Brush => 0.4f,
        _ => 0.5f,
    };

    public void Play(Mix m, Drum d, double time, float vel, float pan, float send, double pitch, double dur, float amp, ref Rng rng)
    {
        if (!_norm.TryGetValue(d, out float norm))
        {
            var test = new Mix(3f);
            var r = new Rng(9);
            Render(test, d, 0, 1, 0, 0, d == Drum.Timpani ? 45 : 60, 0.6, 1, ref r);
            double sum = 0;
            float peak = 0;
            int n = (int)(0.15f * Dsp.Rate);
            for (int i = 0; i < test.Length; i++) peak = Math.Max(peak, Math.Abs(test.L[i]));
            int at = 0;
            while (at < test.Length - 1 && Math.Abs(test.L[at]) < peak * 0.05f) at++;
            for (int i = at; i < at + n && i < test.Length; i++) sum += test.L[i] * test.L[i];
            float rms = (float)Math.Sqrt(sum / n);
            norm = rms > 1e-6f ? 0.16f / rms : 1;
            _norm[d] = norm;
        }
        Render(m, d, time, vel, pan, send, pitch, dur, norm * Level(d) * amp, ref rng);
    }

    void Render(Mix m, Drum d, double time, float vel, float pan, float send, double pitch, double dur, float gain, ref Rng rng)
    {
        bool lofi = Style == KitStyle.Lofi, chip = Style == KitStyle.Chip;
        float v = gain * MathF.Pow(vel, 1.3f);
        switch (d)
        {
            case Drum.Kick when chip:
                ChipKick(m, time, v, pan, send);
                break;
            case Drum.Kick:
                Kick(m, time, v, pan, send, lofi ? 105 : 130, lofi ? 48 : 50, lofi ? 0.045f : 0.032f, lofi ? 0.5f : 0.38f, lofi ? 0.08f : 0.25f, ref rng);
                break;
            case Drum.BassDrum:
                Kick(m, time, v, pan, send, 75, 42, 0.06f, 1.4f, 0.05f, ref rng);
                Noise(m, time, v * 0.5f, pan, send, 0.002f, 0.35f, 40, 260, ref rng);
                break;
            case Drum.Snare when chip:
                ChipNoise(m, time, v, pan, send, 7000, 0.14f, false, ref rng);
                ChipTone(m, time, v * 0.5f, pan, send, 220, 110, 0.06f);
                break;
            case Drum.Snare:
                Tone(m, time, v * 0.55f, pan, send, lofi ? 175 : 190, lofi ? 160 : 175, 0.12f);
                Tone(m, time, v * 0.3f, pan, send, 330, 320, 0.08f);
                Noise(m, time, v, pan, send, 0.001f, lofi ? 0.26f : 0.22f, lofi ? 1200 : 1800, lofi ? 6500 : 11000, ref rng);
                break;
            case Drum.Rim when chip:
                ChipNoise(m, time, v, pan, send, 12000, 0.03f, true, ref rng);
                break;
            case Drum.Rim:
                Tone(m, time, v * 0.6f, pan, send, 520, 500, 0.035f);
                Noise(m, time, v * 0.8f, pan, send, 0.0005f, 0.05f, 1400, 2600, ref rng);
                break;
            case Drum.Clap:
                for (int k = 0; k < 3; k++) Noise(m, time + k * 0.011, v * 0.7f, pan, send, 0.0005f, 0.03f, 900, 2400, ref rng);
                Noise(m, time + 0.033, v * 0.8f, pan, send, 0.001f, 0.2f, 900, 2400, ref rng);
                break;
            case Drum.Hat when chip:
                ChipNoise(m, time, v, pan, send, 16000, 0.035f, false, ref rng);
                break;
            case Drum.Hat:
                Metal(m, time, v, pan, send, lofi ? 0.05f : 0.06f, 7000, lofi ? 9000 : 14000, ref rng);
                break;
            case Drum.OpenHat when chip:
                ChipNoise(m, time, v, pan, send, 16000, 0.22f, false, ref rng);
                break;
            case Drum.OpenHat:
                Metal(m, time, v, pan, send, 0.38f, 6500, lofi ? 9000 : 14000, ref rng);
                break;
            case Drum.Shaker:
                Noise(m, time, v, pan, send, 0.012f, 0.085f, 4500, 11000, ref rng);
                break;
            case Drum.Tambourine:
                Metal(m, time, v * 0.6f, pan, send, 0.2f, 5000, 13000, ref rng, 1.9);
                Noise(m, time, v * 0.6f, pan, send, 0.002f, 0.16f, 6000, 13000, ref rng);
                Noise(m, time + 0.012, v * 0.35f, pan, send, 0.002f, 0.12f, 6000, 13000, ref rng);
                break;
            case Drum.Crash when chip:
                ChipNoise(m, time, v, pan, send, 10000, 0.8f, false, ref rng);
                break;
            case Drum.Crash:
                Metal(m, time, v * 0.7f, pan, send, 2.4f, 3500, 13000, ref rng, 1.3);
                Noise(m, time, v * 0.6f, pan, send, 0.002f, 1.9f, 4000, 13000, ref rng);
                break;
            case Drum.Swell:
                Swell(m, time, v, pan, send, (float)dur, ref rng);
                break;
            case Drum.Frame:
                Tone(m, time, v, pan, send, 105, 80, 0.32f);
                Noise(m, time, v * 0.35f, pan, send, 0.001f, 0.06f, 200, 1400, ref rng);
                break;
            case Drum.Timpani:
                Timpani(m, time, v, pan, send, pitch, ref rng);
                break;
            case Drum.Triangle:
                Tone(m, time, v * 0.6f, pan, send, 4200, 4200, 1.6f);
                Tone(m, time, v * 0.35f, pan, send, 6900, 6900, 1.1f);
                break;
            case Drum.Woodblock:
                Tone(m, time, v, pan, send, 1050, 1000, 0.06f);
                Noise(m, time, v * 0.3f, pan, send, 0.0005f, 0.02f, 800, 2500, ref rng);
                break;
            case Drum.Brush:
                Noise(m, time, v, pan, send, 0.03f, 0.16f, 2500, 9000, ref rng);
                break;
        }
    }

    static void Kick(Mix m, double time, float v, float pan, float send, float f0, float f1, float sweep, float decay, float click, ref Rng rng)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(decay * 1.2f * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        double ph = 0;
        float env = 1, fall = MathF.Pow(10f, -3f / (decay * Dsp.Rate));
        float clk = click, clkFall = MathF.Pow(10f, -3f / (0.006f * Dsp.Rate)), lp = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Dsp.Rate;
            float f = f1 + (f0 - f1) * MathF.Exp(-t / sweep);
            ph += f / Dsp.Rate;
            lp += (rng.White() - lp) * 0.3f;
            float s = MathF.Tanh(1.4f * Dsp.Sin(ph)) * env + lp * clk;
            env *= fall;
            clk *= clkFall;
            float a = i < 32 ? i / 32f : 1;
            int at = start + i;
            m.L[at] += s * v * a * gl;
            m.R[at] += s * v * a * gr;
            m.Send[at] += s * v * a * send * 0.3f;
        }
    }

    static void Tone(Mix m, double time, float v, float pan, float send, float f0, float f1, float decay)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(decay * 1.1f * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        double ph = 0;
        float env = 1, fall = MathF.Pow(10f, -3f / (decay * Dsp.Rate));
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            ph += (f0 + (f1 - f0) * t) / Dsp.Rate;
            float s = Dsp.Sin(ph) * env * v * (i < 16 ? i / 16f : 1);
            env *= fall;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    static void Noise(Mix m, double time, float v, float pan, float send, float attack, float decay, float low, float high, ref Rng rng)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)((attack + decay * 1.1f) * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        var hp = Biquad.HighPass(low, 0.7f);
        var lp = Biquad.LowPass(high, 0.7f);
        int a = Math.Max(1, (int)(attack * Dsp.Rate));
        float env = 1, fall = MathF.Pow(10f, -3f / (decay * Dsp.Rate));
        for (int i = 0; i < count; i++)
        {
            float s = lp.Process(hp.Process(rng.White()));
            float e = i < a ? i / (float)a : env;
            if (i >= a) env *= fall;
            s *= e * v;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    static readonly double[] MetalHz = { 205.3, 304.4, 369.6, 522.7, 540, 800 };

    /// <summary>Six square waves at clashing pitches, filtered high: the shimmer of cymbals and hats.</summary>
    static void Metal(Mix m, double time, float v, float pan, float send, float decay, float low, float high, ref Rng rng, double scale = 1)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(decay * 1.1f * Dsp.Rate) + 8, m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        var hp = Biquad.HighPass(low, 0.7f);
        var hp2 = Biquad.HighPass(low, 0.7f);
        var lp = Biquad.LowPass(high, 0.7f);
        var ph = new double[6];
        for (int k = 0; k < 6; k++) ph[k] = rng.Next();
        float env = 1, fall = MathF.Pow(10f, -3f / (decay * Dsp.Rate));
        for (int i = 0; i < count; i++)
        {
            float s = 0;
            for (int k = 0; k < 6; k++)
            {
                double inc = MetalHz[k] * scale * 1.4 / Dsp.Rate;
                ph[k] += inc;
                s += Dsp.Pulse(ph[k], inc, 0.5);
            }
            s = s * 0.12f + rng.White() * 0.35f;
            s = lp.Process(hp2.Process(hp.Process(s)));
            s *= env * v * (i < 8 ? i / 8f : 1);
            env *= fall;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    /// <summary>A cymbal rolled softly with mallets, rising to its peak at the given time.</summary>
    static void Swell(Mix m, double peakTime, float v, float pan, float send, float rise, ref Rng rng)
    {
        rise = Math.Max(0.5f, rise);
        int peak = (int)(peakTime * Dsp.Rate);
        int start = Math.Max(0, peak - (int)(rise * Dsp.Rate));
        int count = Math.Min(peak - start + (int)(0.9f * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        var hp = Biquad.HighPass(2500, 0.7f);
        var lp = Biquad.LowPass(11000, 0.7f);
        float tail = 1, fall = MathF.Pow(10f, -3f / (0.8f * Dsp.Rate));
        for (int i = 0; i < count; i++)
        {
            int at = start + i;
            float e;
            if (at < peak)
            {
                float x = 1 - (peak - at) / (float)(peak - start + 1);
                e = x * x * x;
            }
            else
            {
                e = tail;
                tail *= fall;
            }
            float s = lp.Process(hp.Process(rng.White())) * e * v;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    static readonly (float Ratio, float Amp, float Decay)[] TimpaniModes =
    {
        (1f, 1f, 1f), (1.504f, 0.5f, 0.8f), (1.742f, 0.25f, 0.6f), (2.0f, 0.2f, 0.5f), (2.245f, 0.12f, 0.4f), (0.5f, 0.15f, 0.4f),
    };

    static void Timpani(Mix m, double time, float v, float pan, float send, double pitch, ref Rng rng)
    {
        double f = Dsp.Midi(pitch);
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(2.2f * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        int k = TimpaniModes.Length;
        var ph = new double[k];
        var amp = new float[k];
        var fall = new float[k];
        for (int j = 0; j < k; j++)
        {
            amp[j] = TimpaniModes[j].Amp;
            fall[j] = MathF.Pow(10f, -3f / (1.9f * TimpaniModes[j].Decay * Dsp.Rate));
        }
        float thud = 1, thudFall = MathF.Pow(10f, -3f / (0.05f * Dsp.Rate)), lp = 0;
        for (int i = 0; i < count; i++)
        {
            float s = 0;
            float bend = 1 + 0.02f * MathF.Exp(-i / (0.04f * Dsp.Rate));
            for (int j = 0; j < k; j++)
            {
                ph[j] += f * TimpaniModes[j].Ratio * bend / Dsp.Rate;
                s += Dsp.Sin(ph[j]) * amp[j];
                amp[j] *= fall[j];
            }
            lp += (rng.White() - lp) * 0.06f;
            s += lp * thud * 2.5f;
            thud *= thudFall;
            s *= v * (i < 24 ? i / 24f : 1);
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    static void ChipKick(Mix m, double time, float v, float pan, float send)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(0.16f * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        double ph = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Dsp.Rate;
            float f = 50 + 190 * MathF.Exp(-t / 0.025f);
            ph += f / Dsp.Rate;
            float s = MathF.Round(Dsp.Tri(ph) * 7.5f) / 7.5f * MathF.Round((1 - t / 0.16f) * 15) / 15f * v;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    static void ChipTone(Mix m, double time, float v, float pan, float send, float f0, float f1, float len)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(len * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        double ph = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            ph += (f0 + (f1 - f0) * t) / Dsp.Rate;
            float s = MathF.Round(Dsp.Tri(ph) * 7.5f) / 7.5f * (1 - t) * v;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }

    /// <summary>The console's noise channel: a shift register clocked at some rate, short mode for a metallic tick.</summary>
    static void ChipNoise(Mix m, double time, float v, float pan, float send, float clock, float decay, bool shortMode, ref Rng rng)
    {
        int start = (int)(time * Dsp.Rate);
        int count = Math.Min((int)(decay * Dsp.Rate), m.Length - start);
        var (gl, gr) = Dsp.Pan(pan);
        uint reg = 1 + (uint)(rng.Next() * 30000);
        double ph = 0;
        int frame = Dsp.Rate / 60;
        float vol = 1;
        for (int i = 0; i < count; i++)
        {
            ph += clock / Dsp.Rate;
            while (ph >= 1)
            {
                ph -= 1;
                uint bit = (reg ^ (reg >> (shortMode ? 6 : 1))) & 1;
                reg = (reg >> 1) | (bit << 14);
            }
            if (i % frame == 0) vol = MathF.Round((1 - i / (float)count) * 15) / 15f;
            float s = ((reg & 1) == 0 ? 1 : -1) * vol * v;
            int at = start + i;
            m.L[at] += s * gl;
            m.R[at] += s * gr;
            m.Send[at] += s * send;
        }
    }
}
