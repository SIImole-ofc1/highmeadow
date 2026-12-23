namespace Highmeadow.Audio.Music;

// The instruments of the castles and crypts (see Dread.cs): a church organ, deep strings that beat
// against each other, monks, a lone ghostly voice, strings that slide and screech, bowed metal,
// whispers, war drums, a heartbeat and low brass that swells.

/// <summary>A church organ: pipes at several octaves and fifths at once, two ranks slightly out of tune, a breath of wind in it.</summary>
public sealed class Organ : Voice
{
    /// <summary>How loud each pipe is, by which harmonic of the note an octave below it sounds.</summary>
    public (int Harmonic, float Amp)[] Stops = { (1, 0.6f), (2, 1), (4, 0.3f) };
    public float Attack = 0.06f, Release = 0.4f, Wind = 0.02f, Cents = 5;

    /// <summary>Everything drawn, with the reeds: for the great chords.</summary>
    public static Organ Full() => new()
    {
        Stops = new[] { (1, 0.55f), (2, 1f), (4, 0.75f), (6, 0.34f), (8, 0.5f), (10, 0.16f), (12, 0.2f), (14, 0.12f), (16, 0.26f), (20, 0.08f), (24, 0.1f) },
        RefPitch = 60,
    };
    /// <summary>The soft wooden pipes.</summary>
    public static Organ Soft() => new() { Stops = new[] { (1, 0.45f), (2, 1f), (4, 0.22f), (6, 0.07f) }, Attack = 0.1f, Release = 0.55f, RefPitch = 60 };
    /// <summary>The pedals: the longest pipes of all, with a growling reed so that small speakers have something of it too.</summary>
    public static Organ Pedal() => new()
    {
        Stops = new[] { (1, 0.7f), (2, 1f), (4, 0.6f), (6, 0.4f), (8, 0.32f), (10, 0.24f), (12, 0.18f), (16, 0.12f), (20, 0.07f) },
        Attack = 0.09f, Release = 0.5f, Cents = 4, RefPitch = 38,
    };

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch) / 2;
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        // One turn of the wave of all the pipes together, read by both ranks.
        const int Size = 2048;
        var wave = new float[Size + 1];
        foreach (var (k, amp) in Stops)
        {
            if (k * f > Dsp.Rate * 0.42) continue;
            float at = rng.Next();
            for (int i = 0; i <= Size; i++) wave[i] += amp * Dsp.Sin(k * i / (double)Size + at);
        }
        double detune = Math.Pow(2, Cents / 1200);
        double p1 = rng.Next(), p2 = rng.Next(), i1 = f * detune / Dsp.Rate, i2 = f / detune / Dsp.Rate;
        var (gl, gr) = Dsp.Pan(h.Pan - 0.3f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.3f);
        float level = gain * (0.5f + 0.5f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate), attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), lp = 0;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            if (i >= off) rel *= relFall;
            p1 += i1;
            p2 += i2;
            if (p1 >= 1) p1 -= 1;
            if (p2 >= 1) p2 -= 1;
            double x1 = p1 * Size, x2 = p2 * Size;
            int n1 = (int)x1, n2 = (int)x2;
            float w1 = wave[n1] + (wave[n1 + 1] - wave[n1]) * (float)(x1 - n1);
            float w2 = wave[n2] + (wave[n2 + 1] - wave[n2]) * (float)(x2 - n2);
            lp += (rng.White() - lp) * 0.3f;
            float air = lp * Wind * (i < attack * 2 ? 5 : 1);
            float e = a * rel * level * Edge(i, count);
            m.L[start + i] += ((w1 + air) * gl + (w2 + air) * hl) * e;
            m.R[start + i] += ((w1 + air) * gr + (w2 + air) * hr) * e;
            m.Send[start + i] += (w1 + w2) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>A note from far below: three strings a hair apart, so that they throb against each other, opening and closing very slowly.</summary>
public sealed class Abyss : Voice
{
    /// <summary>How many times a second the strings beat.</summary>
    public float Beat = 0.8f;
    public float Attack = 2.2f, Release = 2.6f, Bright = 1, Rumble = 0.25f;

    public Abyss() => RefPitch = 33;
    protected override (float Seconds, float From) Trial => (4.5f, 2.5f);

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan - 0.35f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.35f);
        float level = gain * (0.4f + 0.6f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate), attack = Math.Max(1, (int)(Math.Min(Attack, h.Dur * 0.6) * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), low = 0;
        double pa = rng.Next(), pb = rng.Next(), pc = rng.Next(), ps = rng.Next(), sway = rng.Next();
        double ia = f / Dsp.Rate, ib = (f + Beat) / Dsp.Rate, ic = (f - Beat * 0.62) / Dsp.Rate;
        var fl = new Svf();
        var fr = new Svf();
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            a = a * a * (3 - 2 * a);
            if (i >= off) rel *= relFall;
            if ((i & 63) == 0)
            {
                float open = 0.5f + 0.5f * Dsp.Sin(sway);
                fl.Set((float)f * (4.5f + 9f * Bright * h.Vel * open) + 140, 0.9f);
                fr.Set((float)f * (4.5f + 9f * Bright * h.Vel * (1 - open * 0.6f)) + 140, 0.9f);
                sway += 0.083 * 64 / Dsp.Rate;
            }
            pa += ia;
            pb += ib;
            pc += ic;
            ps += ia;
            if (pa >= 1) pa -= 1;
            if (pb >= 1) pb -= 1;
            if (pc >= 1) pc -= 1;
            float s = Dsp.SawWrapped(pa, ia), t = Dsp.SawWrapped(pb, ib), u = Dsp.SawWrapped(pc, ic);
            low += (rng.White() - low) * 0.012f;
            // (Mostly the octave above: small speakers can't play the lowest one, and the ear fills it in.)
            float deep = 0.22f * Dsp.Sin(ps) + 0.34f * Dsp.Sin(ps * 2) + 0.2f * Dsp.Sin(ps * 3) + low * Rumble * 9;
            float l = fl.Low(s + 0.9f * t) + deep, r = fr.Low(s + 0.9f * u) + deep;
            float e = a * rel * level * Edge(i, count);
            m.L[start + i] += (l * gl + r * hl) * e;
            m.R[start + i] += (l * gr + r * hr) * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>Men's voices in a stone hall: four of them on a dark vowel, never quite together.</summary>
public sealed class Monks : Voice
{
    /// <summary>0 is "oo", 0.5 "oh", 1 "ah".</summary>
    public float Vowel = 0.45f;
    public float Attack = 0.22f, Release = 0.9f;
    /// <summary>How much of the note an octave below growls along in the throat.</summary>
    public float Growl = 0.25f;

    public Monks() => RefPitch = 50;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        float v = Vowel, f1 = 310 + 360 * v, f2 = 690 + 420 * v, f3 = 2250 + 250 * v;
        var a1 = Biquad.BandPass(f1, 3.6f);
        var a2 = Biquad.BandPass(f2, 6);
        var a3 = Biquad.BandPass(f3, 9);
        var c1 = Biquad.BandPass(f1 * 0.95f, 3.6f);
        var c2 = Biquad.BandPass(f2 * 1.05f, 6);
        var c3 = Biquad.BandPass(f3 * 1.04f, 9);
        var (gl, gr) = Dsp.Pan(h.Pan - 0.4f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.4f);
        float level = gain * (0.35f + 0.65f * h.Vel);
        const int Men = 4;
        var ph = new double[Men];
        var inc = new double[Men];
        var vib = new double[Men];
        for (int k = 0; k < Men; k++)
        {
            ph[k] = rng.Next();
            vib[k] = rng.Next();
            inc[k] = f * Math.Pow(2, ((k - 1.5) * 7 + rng.White() * 4) / 1200) / Dsp.Rate;
        }
        double sub = rng.Next();
        int off = (int)(h.Dur * Dsp.Rate), attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), l = 0, r = 0;
        var bend = new double[Men];
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            if (i >= off) rel *= relFall;
            if ((i & 31) == 0)
                for (int k = 0; k < Men; k++)
                {
                    // They come up to the note from just under it, and waver on it.
                    bend[k] = 1 + 0.0032 * Dsp.Sin(vib[k]) - 0.02 * Math.Exp(-i / (0.07 * Dsp.Rate));
                    vib[k] += (4.3 + 0.35 * k) * 32 / Dsp.Rate;
                }
            float s1 = 0, s2 = 0;
            for (int k = 0; k < Men; k++)
            {
                double d = inc[k] * bend[k];
                ph[k] += d;
                if (ph[k] >= 1) ph[k] -= 1;
                float s = Dsp.SawWrapped(ph[k], d);
                if ((k & 1) == 0) s1 += s;
                else s2 += s;
            }
            sub += inc[0] * 0.5;
            float throat = 1 - Growl * (0.5f + 0.5f * Dsp.Sin(sub));
            s1 = (s1 + 0.35f * s2) * throat;
            s2 = (s2 + 0.35f * s1) * throat;
            l = a1.Process(s1) + 0.6f * a2.Process(s1) + 0.14f * a3.Process(s1);
            r = c1.Process(s2) + 0.6f * c2.Process(s2) + 0.14f * c3.Process(s2);
            float e = a * a * rel * level * Edge(i, count);
            m.L[start + i] += (l * gl + r * hl) * e;
            m.R[start + i] += (l * gr + r * hr) * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>One thin voice a long way off: it slides up into its notes, trembles, and sinks as it lets them go.</summary>
public sealed class Ghost : Voice
{
    public float Attack = 0.3f, Release = 0.9f, Slide = 2.2f, Sink = 3, Breath = 0.05f;

    public Ghost() => RefPitch = 74;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var b1 = Biquad.BandPass(420, 1.6f);
        var b2 = Biquad.BandPass(1050, 4);
        var b3 = Biquad.BandPass(2900, 7);
        var air = Biquad.BandPass((float)Math.Min(f * 2.5, 6000), 1.4f);
        var (gl, gr) = Dsp.Pan(h.Pan);
        float level = gain * (0.35f + 0.65f * h.Vel);
        int off = (int)(h.Dur * Dsp.Rate), attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release);
        double p = rng.Next(), vib = rng.Next(), inc = f / Dsp.Rate;
        for (int i = 0; i < count; i++)
        {
            float a = i < attack ? i / (float)attack : 1;
            if (i >= off) rel *= relFall;
            if ((i & 31) == 0)
            {
                float t = i / (float)Dsp.Rate, over = Math.Max(0, i - off) / (Release * Dsp.Rate);
                double semis = -Slide * Math.Exp(-t / 0.13) - Sink * over + 0.38 * Math.Clamp((t - 0.35) / 0.5, 0, 1) * Dsp.Sin(vib);
                vib += 5.3 * 32 / Dsp.Rate;
                inc = f * Math.Pow(2, semis / 12) / Dsp.Rate;
            }
            p += inc;
            if (p >= 1) p -= 1;
            float s = Dsp.SawWrapped(p, inc);
            float v = 0.55f * Dsp.Sin(p) + b1.Process(s) + 0.45f * b2.Process(s) + 0.16f * b3.Process(s) + air.Process(rng.White()) * Breath * 6;
            Emit(m, start + i, v * a * a * rel * level * Edge(i, count), gl, gr, h.Send);
        }
    }
}

/// <summary>What a <see cref="Swarm"/> of strings does with its note.</summary>
public enum Swarming
{
    /// <summary>Everybody starts somewhere else and slides into a tight knot round the note.</summary>
    Gather,
    /// <summary>Out of the knot and away in all directions.</summary>
    Scatter,
    /// <summary>All of them up, louder and louder, and then nothing.</summary>
    Climb,
    /// <summary>All of them down, like something falling into a well.</summary>
    Sink,
    /// <summary>The knot itself, bowed in fast little strokes close to the bridge.</summary>
    Shiver,
}

/// <summary>Violins that aren't playing a tune any more: six of them in a knot of half tones, sliding, shivering and screeching.</summary>
public sealed class Swarm : Voice
{
    public Swarming How = Swarming.Gather;
    public float Width = 0.75f, Release = 0.5f, Glassy = 0.5f;

    protected override (float Seconds, float From) Trial => (2.4f, 0.8f);
    public Swarm() => RefPitch = 72;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        const int Players = 6;
        var ph = new double[Players];
        var inc = new double[Players];
        var from = new float[Players];
        var to = new float[Players];
        var pl = new float[Players];
        var pr = new float[Players];
        var bow = new double[Players];
        var amp = new float[Players];
        for (int k = 0; k < Players; k++)
        {
            float knot = (k - 2.5f) * Width + rng.White() * 0.12f, wild = rng.White() * 13;
            (from[k], to[k]) = How switch
            {
                Swarming.Gather => (wild, knot),
                Swarming.Scatter => (knot, wild),
                Swarming.Climb => (knot - 1, knot * 1.6f + 11 + rng.Next() * 4),
                Swarming.Sink => (knot, knot * 1.6f - 14 - rng.Next() * 5),
                _ => (knot, knot + rng.White() * 0.2f),
            };
            ph[k] = rng.Next();
            bow[k] = rng.Next();
            amp[k] = 1;
            (pl[k], pr[k]) = Dsp.Pan(Math.Clamp(h.Pan + (k / (float)(Players - 1) * 2 - 1) * 0.8f, -1, 1));
        }
        var hpL = Biquad.HighPass(260 + 700 * Glassy, 0.7f);
        var hpR = hpL;
        var lpL = new Svf();
        var lpR = new Svf();
        int off = Math.Max(1, (int)(h.Dur * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), level = gain * (0.35f + 0.65f * h.Vel) / MathF.Sqrt(Players);
        float env = 0;
        for (int i = 0; i < count; i++)
        {
            float t = Math.Min(1, i / (float)off);
            if (i >= off) rel *= relFall;
            if ((i & 15) == 0)
            {
                float go = How switch { Swarming.Climb => t * t * (2 - t), Swarming.Sink => t * t, _ => t * t * (3 - 2 * t) };
                float soft = Math.Min(1, i / (0.12f * Dsp.Rate));
                env = How switch
                {
                    Swarming.Gather => 0.2f + 0.8f * t,
                    Swarming.Climb => 0.1f + 0.9f * t * t,
                    Swarming.Sink => 1 - 0.65f * t,
                    _ => 1,
                } * soft;
                for (int k = 0; k < Players; k++)
                {
                    inc[k] = f * Math.Pow(2, (from[k] + (to[k] - from[k]) * go) / 12) / Dsp.Rate;
                    bow[k] += (11.5 + k * 0.7) * 16 / Dsp.Rate;
                    amp[k] = How == Swarming.Shiver ? 0.35f + 0.65f * MathF.Abs(Dsp.Sin(bow[k])) : 0.8f + 0.2f * Dsp.Sin(bow[k] * 0.4);
                }
                float cut = Math.Min((float)f * (3 + 5 * h.Vel * env) + 900, 9000);
                lpL.Set(cut, 0.8f);
                lpR.Set(cut, 0.8f);
            }
            float l = 0, r = 0;
            for (int k = 0; k < Players; k++)
            {
                ph[k] += inc[k];
                if (ph[k] >= 1) ph[k] -= 1;
                float s = Dsp.SawWrapped(ph[k], inc[k]) * amp[k];
                l += s * pl[k];
                r += s * pr[k];
            }
            float rosin = rng.White() * 0.05f;
            l = hpL.Process(lpL.Low(l + rosin));
            r = hpR.Process(lpR.Low(r + rosin));
            float e = env * rel * level * Edge(i, count);
            m.L[start + i] += l * e;
            m.R[start + i] += r * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>A bow drawn over the rim of a cymbal, or a door that hasn't been opened for a very long time.</summary>
public sealed class Scrape : Voice
{
    static readonly float[] Ratios = { 1, 1.413f, 1.932f, 2.371f, 2.968f, 3.617f, 4.283f, 5.121f };
    public float Droop = 0.6f;

    protected override (float Seconds, float From) Trial => (2.5f, 0.7f);
    public Scrape() => RefPitch = 74;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        float tail = 1.2f;
        if (!Span(m, h.Time, h.Dur + tail, out int start, out int count)) return;
        int n = Ratios.Length;
        var ph = new double[n];
        var lfo = new double[n];
        var lhz = new double[n];
        var amp = new float[n];
        for (int k = 0; k < n; k++)
        {
            ph[k] = rng.Next();
            lfo[k] = rng.Next();
            lhz[k] = 0.5 + rng.Next() * 3.2;
        }
        var (gl, gr) = Dsp.Pan(h.Pan - 0.3f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.3f);
        var hiss = Biquad.BandPass((float)Math.Min(f * 4, 9000), 1.5f);
        float level = gain * MathF.Pow(h.Vel, 1.1f);
        double drop = 1;
        float env = 0;
        for (int i = 0; i < count; i++)
        {
            if ((i & 15) == 0)
            {
                float t = i / (float)count;
                env = MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f)), 1.6f);
                drop = Math.Pow(2, -Droop * t * t / 12);
                for (int k = 0; k < n; k++)
                {
                    float w = 0.5f + 0.5f * Dsp.Sin(lfo[k]);
                    amp[k] = w * w / (1 + k * 0.28f);
                    lfo[k] += lhz[k] * 16 / Dsp.Rate;
                }
            }
            float l = 0, r = 0;
            for (int k = 0; k < n; k++)
            {
                double at = f * Ratios[k];
                if (at > Dsp.Rate * 0.42) continue;
                ph[k] += at * drop / Dsp.Rate;
                float s = Dsp.Sin(ph[k]) * amp[k];
                if ((k & 1) == 0) l += s;
                else r += s;
            }
            float noise = hiss.Process(rng.White()) * 0.25f;
            l += noise;
            r += noise;
            float e = env * level * Edge(i, count);
            m.L[start + i] += (l * gl + r * hl) * e;
            m.R[start + i] += (l * gr + r * hr) * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}

/// <summary>Whispering: no words, only the breath of them, now at one ear and now at the other.</summary>
public sealed class Whisper : Voice
{
    protected override (float Seconds, float From) Trial => (3f, 0);
    public Whisper() => RefPitch = 60;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        if (!Span(m, h.Time, h.Dur + 0.4f, out int start, out int count)) return;
        double tune = Math.Pow(2, (h.Pitch - 60) / 24);
        float level = gain * h.Vel;
        int i = 0;
        float side = rng.Next() < 0.5f ? -0.75f : 0.75f;
        while (i < count)
        {
            // A few syllables in one breath, then none for a while.
            int words = 3 + (int)(rng.Next() * 6);
            for (int w = 0; w < words && i < count; w++)
            {
                float kind = rng.Next();
                float f1 = (float)(tune * (kind < 0.3f ? 4200 + rng.Next() * 2200 : 700 + rng.Next() * 1500)), f2 = (float)(tune * (kind < 0.3f ? 6500 : 2300 + rng.Next() * 1200));
                var b1 = Biquad.BandPass(f1, 2.2f);
                var b2 = Biquad.BandPass(f2, 3.2f);
                int len = Math.Min((int)((0.08f + rng.Next() * 0.16f) * Dsp.Rate), count - i);
                float loud = (0.55f + 0.45f * rng.Next()) * level * MathF.Sin(MathF.PI * Math.Min(1, 0.12f + i / (float)count));
                var (gl, gr) = Dsp.Pan(side + rng.White() * 0.2f);
                for (int k = 0; k < len; k++)
                {
                    float t = k / (float)len, env = MathF.Sin(MathF.PI * MathF.Pow(t, 0.6f));
                    float s = rng.White();
                    Emit(m, start + i + k, (b1.Process(s) + 0.55f * b2.Process(s)) * env * loud, gl, gr, h.Send);
                }
                i += len;
            }
            i += (int)((0.25f + rng.Next() * 0.9f) * Dsp.Rate);
            side = -side;
        }
    }
}

/// <summary>A drum as big as a cartwheel, or a row of them struck together: a skin that drops in pitch, a thud, and a long roll of the hall.</summary>
public sealed class WarDrum : Voice
{
    public int Drummers = 1;
    public float Ring = 1.5f, Slap = 0.25f;

    public WarDrum() => RefPitch = 36;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        for (int d = 0; d < Drummers; d++)
        {
            double f = Dsp.Midi(h.Pitch) * (1 + rng.White() * 0.03 * (Drummers - 1));
            double at = h.Time + (d == 0 ? 0 : rng.Next() * 0.03);
            float ring = Ring * (0.6f + 0.4f * h.Vel);
            if (!Span(m, at, ring, out int start, out int count)) continue;
            var (gl, gr) = Dsp.Pan(Math.Clamp(h.Pan + (Drummers == 1 ? 0 : (d / (float)(Drummers - 1) * 2 - 1) * 0.6f), -1, 1));
            float level = gain * MathF.Pow(h.Vel, 1.35f) / MathF.Sqrt(Drummers);
            float env = 1, fall = Fall(ring), env2 = 0.55f, fall2 = Fall(ring * 0.35f), slap = Slap * h.Vel, slapFall = Fall(0.05f), thud = 0.8f, thudFall = Fall(0.16f);
            double p = 0, p2 = 0;
            float lp = 0, lp2 = 0;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)Dsp.Rate, now = f * (1 + 1.4 * Math.Exp(-t / 0.035));
                p += now / Dsp.Rate;
                p2 += now * 1.594 / Dsp.Rate;
                float w = rng.White();
                lp += (w - lp) * 0.06f;
                lp2 += (w - lp2) * 0.45f;
                float v = MathF.Tanh(3.2f * Dsp.Sin(p)) * 0.72f * env + 1.25f * Dsp.Sin(p2) * env2 + lp * 3.2f * thud + lp2 * slap * 1.7f;
                env *= fall;
                env2 *= fall2;
                thud *= thudFall;
                slap *= slapFall;
                Emit(m, start + i, v * level * (i < 12 ? i / 12f : 1) * Edge(i, count), gl, gr, h.Send);
            }
        }
    }
}

/// <summary>A heart, as heard from inside: lub, dub.</summary>
public sealed class Heart : Voice
{
    public Heart() => RefPitch = 33;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        for (int beat = 0; beat < 2; beat++)
        {
            double f = Dsp.Midi(h.Pitch) * (beat == 0 ? 1 : 1.18);
            if (!Span(m, h.Time + beat * 0.27, 0.34f, out int start, out int count)) continue;
            var (gl, gr) = Dsp.Pan(h.Pan);
            float level = gain * h.Vel * (beat == 0 ? 1 : 0.7f), env = 1, fall = Fall(0.26f), lp = 0;
            double p = 0;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)Dsp.Rate;
                p += f * (1 + 0.9 * Math.Exp(-t / 0.03)) / Dsp.Rate;
                lp += (rng.White() - lp) * 0.05f;
                float v = (MathF.Tanh(3.4f * Dsp.Sin(p)) * 0.8f + 0.35f * Dsp.Sin(p * 2) + lp * 2.4f) * env;
                env *= fall;
                Emit(m, start + i, v * level * Math.Min(1, i / 90f) * Edge(i, count), gl, gr, h.Send);
            }
        }
    }
}

/// <summary>Low brass: trombones and a tuba with a rasp in them. A swelling one starts from nothing and opens until it roars.</summary>
public sealed class DarkBrass : Voice
{
    public float Attack = 0.07f, Release = 0.35f, Bright = 0.7f, Rasp = 1.6f;
    public bool Swells;

    public DarkBrass() => RefPitch = 43;
    protected override (float Seconds, float From) Trial => Swells ? (2.4f, 1f) : base.Trial;

    protected override void Render(Mix m, Hit h, float gain, ref Rng rng)
    {
        double f = Dsp.Midi(h.Pitch);
        if (!Span(m, h.Time, h.Dur + Release * 1.15f, out int start, out int count)) return;
        var (gl, gr) = Dsp.Pan(h.Pan - 0.3f);
        var (hl, hr) = Dsp.Pan(h.Pan + 0.3f);
        double pa = rng.Next(), pb = rng.Next(), pc = rng.Next();
        double ia = f / Dsp.Rate, ib = f * 1.0045 / Dsp.Rate, ic = f * 0.9962 / Dsp.Rate;
        int off = Math.Max(1, (int)(h.Dur * Dsp.Rate)), attack = Math.Max(1, (int)(Attack * Dsp.Rate));
        float rel = 1, relFall = Fall(Release), level = gain * (0.35f + 0.65f * h.Vel), env = 0;
        var fl = new Svf();
        var fr = new Svf();
        for (int i = 0; i < count; i++)
        {
            if (i >= off) rel *= relFall;
            if ((i & 15) == 0)
            {
                float t = Math.Min(1, i / (float)off), a = Math.Min(1, i / (float)attack);
                env = Swells ? a * (0.06f + 0.94f * t * t) : a * (0.86f + 0.14f * MathF.Exp(-i / (0.25f * Dsp.Rate)));
                float cut = Math.Min((float)f * (1.4f + 11 * Bright * h.Vel * env * env * rel) + 60, 5200);
                fl.Set(cut, 0.95f);
                fr.Set(cut * 0.94f, 0.95f);
            }
            pa += ia;
            pb += ib;
            pc += ic;
            if (pa >= 1) pa -= 1;
            if (pb >= 1) pb -= 1;
            if (pc >= 1) pc -= 1;
            float s = Dsp.SawWrapped(pa, ia), t2 = Dsp.SawWrapped(pb, ib), u = Dsp.SawWrapped(pc, ic);
            float l = MathF.Tanh(fl.Low(s + 0.8f * t2) * Rasp * 0.6f), r = MathF.Tanh(fr.Low(s + 0.8f * u) * Rasp * 0.6f);
            float e = env * rel * level * Edge(i, count);
            m.L[start + i] += (l * gl + r * hl) * e;
            m.R[start + i] += (l * gr + r * hr) * e;
            m.Send[start + i] += (l + r) * 0.5f * e * h.Send;
        }
    }
}
