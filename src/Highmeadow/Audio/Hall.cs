namespace Highmeadow.Audio;

/// <summary>
/// What a sound becomes in the stone halls of a castle or a crypt: quick reflections off the
/// near walls, slaps coming back from the far end of a corridor, and a long dark tail.
/// </summary>
public static class Hall
{
    static readonly (float Seconds, float Gain)[] Taps =
    {
        (0.019f, 0.3f), (0.037f, 0.24f), (0.061f, 0.19f), (0.089f, 0.14f),   // the walls close by
        (0.18f, 0.34f), (0.36f, 0.2f), (0.54f, 0.1f), (0.72f, 0.05f),        // the far end of the corridor, again and again
    };

    static readonly float[] Combs = { 0.0451f, 0.0507f, 0.0571f, 0.0629f };

    public static float[] Reverb(float[] dry)
    {
        int rate = Synth.Rate;
        var o = new float[dry.Length + (int)(1.9f * rate)];
        float peak = 0;
        for (int i = 0; i < dry.Length; i++)
        {
            o[i] = dry[i] * 0.8f;
            peak = Math.Max(peak, Math.Abs(dry[i]));
        }

        // The slaps lose their top end as they travel.
        foreach (var (sec, gain) in Taps)
        {
            int d = (int)(sec * rate);
            float lp = 0, k = sec > 0.1f ? 0.45f : 0.2f;
            for (int i = 0; i < dry.Length; i++)
            {
                lp += (dry[i] - lp) * (1 - k);
                o[i + d] += lp * gain;
            }
        }

        // The tail: four damped combs in parallel, then two allpasses to smear them.
        var wet = new float[o.Length];
        foreach (float sec in Combs)
        {
            var buf = new float[(int)(sec * rate)];
            int idx = 0;
            float filt = 0;
            for (int n = 0; n < o.Length; n++)
            {
                float input = n < dry.Length ? dry[n] : 0;
                float y = buf[idx];
                filt = y * 0.62f + filt * 0.38f;
                buf[idx] = input + filt * 0.83f;
                if (++idx == buf.Length) idx = 0;
                wet[n] += y;
            }
        }
        foreach (int len in new[] { 113, 278 })
        {
            var buf = new float[len];
            int idx = 0;
            for (int n = 0; n < wet.Length; n++)
            {
                float b = buf[idx], x = wet[n];
                float y = -x * 0.5f + b;
                buf[idx] = x + b * 0.5f;
                if (++idx == len) idx = 0;
                wet[n] = y;
            }
        }
        for (int n = 0; n < o.Length; n++) o[n] += wet[n] * 0.14f;

        // Fade out the very end, and keep it no louder than the dry sound was.
        int fade = (int)(0.25f * rate);
        for (int n = 0; n < fade; n++) o[o.Length - 1 - n] *= n / (float)fade;
        float top = 0;
        foreach (float v in o) top = Math.Max(top, Math.Abs(v));
        if (top > 0 && peak > 0 && top > peak * 1.05f)
        {
            float k = peak * 1.05f / top;
            for (int n = 0; n < o.Length; n++) o[n] *= k;
        }
        return o;
    }
}
