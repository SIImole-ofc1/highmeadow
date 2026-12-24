using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Pictures from further off: the far north, the sea, a gorge in autumn, a cave with somebody asleep in it.</summary>
public static partial class Scenery
{
    // ───────────────────────── Northern lights ─────────────────────────

    static void Aurora(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.585f);
        var glow = V(0.1f, -1);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x050920, 0x091232, 0x0E2048, 0x17365E, 0x265A70, 0x4E8E8C), 5, 0.05f);
        Brush.Stars(sky, hz - 16 * U, (int)(460 * W / 668f), rng);
        // Three curtains, each hanging in folds: the light stands on its lower edge and goes up in rays.
        var veil = new List<(float X, float Foot, float Tall)>();
        void Curtain(float y0, float amp, float high, uint low, uint top, float k, int seed)
        {
            float[] foot = new float[W], tall = new float[W], ray = new float[W];
            for (int x = 0; x < W; x++)
            {
                float u = x / U;
                foot[x] = y0 + (N.F(u / 170f, 0.5f, seed, 3) - 0.5f) * 2.4f * amp + MathF.Sin(u / 74f + seed) * 9 * U;
                tall[x] = high * (0.55f + 0.8f * N.V(u / 38f, 0.5f, seed + 5));
                // Where a fold is seen from its edge it's brightest.
                ray[x] = (0.30f + 0.9f * MathF.Pow(N.F(u / 11f, 0.5f, seed + 3, 3), 1.4f)) * (0.35f + 1.1f * N.V(u / 90f, 0.5f, seed + 9));
                if (x % Math.Max(3, (int)(4 * U)) == 0) veil.Add((x, foot[x], tall[x]));
            }
            V3 a = Tone.Rgb(low), b = Tone.Rgb(top);
            sky.Over(0, 0, W, (int)hz, (x, y, was) =>
            {
                float v = (foot[x] - y) / tall[x], q = v < 0 ? MathF.Max(0, 1 + v * tall[x] / (9 * U)) : v > 1 ? 0 : MathF.Pow(1 - v, 1.5f);
                if (q <= 0) return was;
                q *= ray[x] * k;
                return V3.Min(V3.One, was * (1 - 0.35f * q) + Tone.Mix(a, b, Math.Clamp(v * 1.25f, 0, 1)) * q);
            });
        }
        Curtain(e.Y(0.27f), 34 * U, 120 * U, 0x3CE0A0, 0x7C4AC8, 0.62f, 31);
        Curtain(e.Y(0.40f), 40 * U, 170 * U, 0x5CF4A8, 0x3C6CC8, 0.92f, 12);
        Curtain(e.Y(0.47f), 18 * U, 80 * U, 0x9CFFC0, 0x2C9C9C, 0.55f, 47);
        e.Stir(new Veils(e, veil, 0x8CFFC4));
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => ((float)rng.NextDouble() * W, (float)rng.NextDouble() * hz * 0.7f)), 0xFFFFFF, 0.8f, 0.9f, 1, 3));
        e.Stir(new Shooting(e, W, hz * 0.5f, 0xF0FFF8));

        var hills = e.Sheet(0.06f);
        var white = new Ramp(0x14284E, 0x264A6E, 0x44808C, 0x86C8B4, 0xDCFFE8);
        Brush.Peaks(hills, Brush.Range(hz + 4 * U, 41, 0.55f, (e.X(0.03f), 96 * U, 150 * U), (e.X(0.20f), 62 * U, 120 * U), (e.X(0.40f), 44 * U, 110 * U), (e.X(0.68f), 92 * U, 150 * U), (e.X(0.82f), 124 * U, 160 * U), (e.X(0.99f), 82 * U, 130 * U)), hz + 6 * U, new Ramp(0x0C1836, 0x16304E, 0x2C5866), white, V(-0.5f, -0.8f), 9, hz - 8 * U, 34 * U, 0.44f);
        var fir = new Ramp(0x060E20, 0x0C1C32, 0x163446, 0x2E5C60);
        for (int i = 0; i < 90; i++)
        {
            float x = (float)rng.NextDouble() * W, q = MathF.Abs(x / W - 0.46f);
            Brush.Spruce(hills, x, hz + 3 * U, (9 + 46 * q * (float)rng.NextDouble() + 6) * U, fir, glow, i, 0.4f, white);
        }

        // The lake is frozen: it still holds the sky, under a dusting of snow.
        var ice = e.Sheet(0.12f);
        Brush.Water(ice, new[] { sky, hills }, hz + 2 * U, H, new Ramp(0x2E6C78, 0x1C4660, 0x10284A, 0x0A1836), 5, 0.35f, 0.72f, null, 0.86f);
        ice.Over(0, (int)hz, W, H, (x, y, was) =>
        {
            float d = (y - hz) / (H - hz), drift = N.F(x / (60 * U) + 3, y / ((3 + 22 * d) * U), 8, 4);
            float k = N.Smooth(0.52f, 0.60f, drift);
            var c = Tone.Mix(was, white[0.46f - d * 0.2f + (drift - 0.5f) * 0.8f], k * 0.82f);
            // Cracks run across it.
            float crack = N.R(x / (90 * U), y / ((8 + 30 * d) * U), 77, 2);
            return crack > 0.965f && k < 0.4f ? Tone.Mix(c, Tone.Rgb(0xB8F0DC), 0.45f) : c;
        });

        // A hut out on the ice with a light in it, and somebody on the way there.
        var near = e.Sheet(0.32f);
        var hut = V(e.X(0.665f), e.Y(0.735f));
        for (int y = 0; y < 26 * U; y++) for (int x = (int)(-70 * U); x < 74 * U; x++) { float q = 1 - MathF.Abs(x) / (74 * U) - y / (40 * U); if (q > 0 && N.V(x / 8f, y / 1.3f, 4) < q) near.Lay((int)hut.X + x, (int)hut.Y - (int)(3 * U) + y, Tone.Rgb(0xE8A050), 0.55f * q); }
        var top = Build.Cabin(near, hut.X, hut.Y, 0.62f * U, 0.20f, -1, 5, true, new Ramp(0x0C1020, 0x2A2A38, 0x54484A, 0x8C7864), 1);
        e.Stir(new Smoke(e, top.X, top.Y, 0x9CC8C8, 80, 14, 2, 10, 0.26f));
        e.Stir(new Flicker(new[] { (hut.X, hut.Y - 16 * U, 46 * U) }, 0xFFA040, 0.22f, 0.25f, 3));
        // A line of small flags to find the way by.
        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f, x = MathHelperLerp(e.X(0.37f), hut.X - 58 * U, t), y = MathHelperLerp(e.Y(0.90f), hut.Y + 2 * U, MathF.Pow(t, 0.8f)), h = (25 - 15 * t) * U;
            Brush.Beam(near, V(x, y), V(x + 1 * U, y - h), MathF.Max(1, 1.8f * U * (1 - 0.5f * t)), Build.Timber, 0.42f, -1, i);
            for (int a = 0; a < h * 0.36f; a++) for (int b = 0; b < h * 0.24f * (1 - a / (h * 0.36f)) + 1; b++) near.Set((int)(x + 2 * U) + a, (int)(y - h) + b, new Ramp(0x4C1A28, 0xB03A34, 0xF08050)[0.6f - b * 0.06f]);
        }
        var at = V(e.X(0.455f), e.Y(0.865f));
        for (int y = (int)(-5 * U); y < 9 * U; y++) for (int x = (int)(-34 * U); x < 40 * U; x++) { float q = 1 - V((x - 5 * U) / (38 * U), y / (8 * U)).Length(); if (q > 0 && N.V((at.X + x) / 7f, y / 1.2f, 9) < 0.35f + q) near.Lay((int)at.X + x, (int)at.Y + y, Tone.Rgb(0xFFB860), 0.5f * q); }
        if (e.Friend is { } friend) new Figure(near, friend, at.X - 34 * U, at.Y + 3 * U, U * 1.16f, V(0.8f, -0.3f), 0.40f, 0x143050, 0.24f).Walk(0.8f);
        var hand = new Figure(near, e.Look, at.X, at.Y, U * 1.16f, V(0.8f, -0.3f), 0.42f, 0x143050, 0.22f).Walk(0.8f, lantern: true);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 9 * U), (hand.X, hand.Y, 42 * U) }, 0xFFB050, 0.32f, 0.2f, 4));

        // Drifts and firs in front, dark against the ice.
        var front = e.Sheet(1);
        var dark = new Ramp(0x04081A, 0x081228, 0x10233A, 0x20444E);
        var rime = new Ramp(0x0C1C38, 0x1C3E58, 0x3C7478, 0x8CD0B4);
        Brush.Spruce(front, e.X(0.965f), e.Y(1.04f), 330 * U, dark, V(-0.7f, -0.6f), 71, 0.28f, rime, 0.23f);
        Brush.Spruce(front, e.X(0.865f), e.Y(1.05f), 190 * U, dark, V(-0.7f, -0.6f), 75, 0.28f, rime, 0.24f);
        Brush.Spruce(front, e.X(0.045f), e.Y(1.05f), 300 * U, dark, V(0.7f, -0.6f), 73, 0.28f, rime, 0.22f);
        Brush.Spruce(front, e.X(0.150f), e.Y(1.05f), 150 * U, dark, V(0.7f, -0.6f), 78, 0.28f, rime, 0.25f);
        float Edge(float x) => e.Y(0.965f) - 26 * U * N.Smooth(0.30f, 0, x / W) - 26 * U * N.Smooth(0.72f, 1, x / W) + (N.V(x / (44 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, Edge, H, rime, (x, y) => 0.60f - (y - Edge(x)) / (62 * U) + (N.F(x / (30 * U), y / (7 * U), 3, 3) - 0.5f) * 0.4f, rng, 4, 11, 0.05f);
        e.Stir(new Falling(e, 34, new uint[] { 0xE8FFF4, 0xB8E8DC }, 9, 7, 9, 2));
    }

    static float MathHelperLerp(float a, float b, float t) => a + (b - a) * t;

    // ───────────────────────── The lighthouse ─────────────────────────

    static void Lighthouse(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.54f);
        var sun = V(e.X(0.17f), hz - 4 * U);
        var toSun = V(-0.92f, -0.30f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1A2456, 0x34347A, 0x64488C, 0xA85E8C, 0xE8807C, 0xFFB070, 0xFFE098), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.24f), 50, rng);
        Brush.Glow(sky, sun.X, sun.Y, 300 * U, 130 * U, 0xFFD080, 0.7f);
        Brush.Streaks(sky, e.Y(0.08f), e.Y(0.46f), new Ramp(0x40306E, 0x7C4480, 0xC8647C, 0xFF9C6C, 0xFFDC94), 23, 0.42f, 1, 200 * U, 11 * U);
        Brush.Disc(sky, sun.X, sun.Y, 17 * U, 0xFFF8D8, 0xFFC870, 70 * U, 0.85f);
        var isle = e.Sheet(0.03f);
        Brush.Slope(isle, Brush.Range(hz + 5 * U, 14, 0.5f, (e.X(0.36f), 16 * U, 60 * U), (e.X(0.42f), 24 * U, 50 * U), (e.X(0.47f), 12 * U, 40 * U)), hz + 1, new Ramp(0x4C3A74, 0x7C4E80, 0xC06C80), (x, y) => 0.4f, rng, 2, 5, 0.2f);

        // The sea, with the sun's road on it and swell coming in.
        var sea = e.Sheet(0.08f);
        Brush.Water(sea, new[] { sky, isle }, hz, H, new Ramp(0xD07C80, 0x7C5488, 0x443E78, 0x26305E, 0x141E44), 9, 1.5f, 0.42f, null, 0.8f);
        var road = new Ramp(0xE87C64, 0xFFB468, 0xFFECB0);
        sea.Over(0, (int)hz, W, H, (x, y, was) =>
        {
            float d = (y - hz) / (H - hz), wide = (14 + 120 * d) * U, off = MathF.Abs(x - sun.X - d * 40 * U) / wide;
            float swell = N.F(x / ((26 + 90 * d) * U), y / ((1.6f + 9 * d) * U), 33, 3);
            if (off < 1 && swell > 0.47f + off * 0.16f + d * 0.08f) return road[0.9f - d * 0.8f - off * 0.4f];
            return swell > 0.64f ? was + Tone.Rgb(0x503858) * 0.5f : swell < 0.38f ? was * 0.84f : was;
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 80).Select(_ => { float d = MathF.Pow((float)rng.NextDouble(), 1.4f); return (sun.X + ((float)rng.NextDouble() - 0.5f) * (30 + 170 * d) * U + d * 40 * U, hz + d * (H - hz) * 0.7f); }), 0xFFF0C0, 1, 1.4f, 5));
        // A fishing boat coming home.
        var sail = V(e.X(0.335f), hz + 25 * U);
        for (int x = (int)(-13 * U); x <= 13 * U; x++) for (int y = 0; y < 5 * U * (1 - MathF.Pow(MathF.Abs(x) / (14 * U), 3)); y++) sea.Set((int)sail.X + x, (int)sail.Y + y, new Ramp(0x1C1838, 0x44305A, 0x8C5468)[0.4f - y * 0.05f / U]);
        for (int y = 0; y < 27 * U; y++) { float q = y / (27 * U); for (int x = 0; x < 11 * U * q; x++) sea.Set((int)(sail.X - 1 * U - x), (int)(sail.Y - 29 * U + y), new Ramp(0x8C4A60, 0xE08A70, 0xFFD4A0)[0.75f - x * 0.02f / U]); for (int x = 0; x < 8 * U * q; x++) sea.Set((int)(sail.X + 1 * U + x), (int)(sail.Y - 27 * U + y), new Ramp(0x54345C, 0x9C5C68, 0xE09880)[0.5f]); }

        // The headland: a wall of rock with grass on it.
        var land = e.Sheet(0.35f);
        var rock = new Ramp(0x120E2A, 0x2A2044, 0x503456, 0x8E5464, 0xD88A70, 0xFFC890);
        var turf = new Ramp(0x141830, 0x26303E, 0x465044, 0x86804E, 0xD8B060, 0xFFE49A);
        float Head(float x) { float u = (x - e.Side) / (W - 2 * e.Side); return e.Y(0.50f) + (u < 0.52f ? 400 * U * N.Smooth(0.52f, 0.44f, u) : 0) + 26 * U * MathF.Pow(MathF.Abs(u - 0.76f) * 3.4f, 2) + (N.F(x / (30 * U), 3, 5, 3) - 0.5f) * 16 * U; }
        // It stands in the sea: rock down to a ragged line where the swell breaks.
        float Shore(float x) => e.Y(0.835f) + (x - e.X(0.50f)) * 0.16f + (N.F(x / (17 * U), 5, 9, 3) - 0.5f) * 22 * U;
        Brush.Rock(land, 0, 0, W, H, (x, y) => y > Head(x) && y < Shore(x), rock, (x, y) => 0.42f - (y - hz) / H * 0.35f + (N.V(x / (24 * U), 2, 4) - 0.5f) * 0.2f, toSun, 21, 24 * U, 1.9f);
        Brush.Slope(land, Head, e.Y(0.80f), turf, (x, y) => 0.56f + (N.F(x / (22 * U), y / (6 * U), 7, 3) - 0.5f) * 0.5f - (y - Head(x)) / (90 * U), rng, 2, 6, 0.1f);
        Brush.Rock(land, 0, 0, W, H, (x, y) => y > Head(x) + (22 + 26 * N.F(x / (15 * U), 9, 8, 3)) * U && y < Shore(x), rock, (x, y) => 0.44f - (y - hz) / H * 0.4f + (x < e.X(0.56f) ? 0.16f : 0), toSun, 21, 24 * U, 1.9f);

        // The tower: white with two red bands, a gallery, the lamp under its dome.
        var foot = V(e.X(0.765f), Head(e.X(0.765f)) + 9 * U);
        float tall = 136 * U;
        var white = new Ramp(0x2C2450, 0x5C4878, 0xA87C90, 0xF0B49C, 0xFFE8C8, 0xFFFAE8);
        var red = new Ramp(0x240E28, 0x5A1C34, 0xA03A3C, 0xE06C50, 0xFFAC80);
        for (int y = 0; y < tall; y++)
        {
            float t = y / tall, half = (26 - 10 * MathF.Pow(t, 0.8f)) * U;
            bool band = t is > 0.26f and < 0.44f or > 0.66f and < 0.84f;
            for (int x = (int)-half; x <= half; x++)
            {
                float u = x / half, turn = 0.52f - 0.42f * u - 0.16f * u * u + (N.V((foot.X + x) / (7 * U), (foot.Y - y) / (12 * U), 3) - 0.5f) * 0.12f;
                if (y < 7 * U) turn -= 0.12f;
                land.Set((int)foot.X + x, (int)foot.Y - y, (band ? red : white)[turn]);
            }
        }
        foreach (float t in new[] { 0.20f, 0.50f, 0.76f })
            for (int y = 0; y < 13 * U; y++) for (int x = 0; x < 7 * U; x++) land.Set((int)(foot.X - 6 * U + x), (int)(foot.Y - tall * t - y), y < 1.4f * U || x < 1.2f * U ? red[0.1f] : Tone.Mix(Build.Lit, Build.Bright, 0.4f));
        for (int y = 0; y < 24 * U; y++) for (int x = (int)(-7 * U); x < 7 * U; x++) if (y < 17 * U || x * x + (y - 17 * U) * (y - 17 * U) < 49 * U * U) land.Set((int)foot.X + x, (int)foot.Y - y, new Ramp(0x140C20, 0x3E2438, 0x7C4848)[0.5f - x * 0.03f / U]);
        var iron = new Ramp(0x0C0A1C, 0x241E38, 0x54405A, 0xB0707C);
        float up = foot.Y - tall;
        for (int x = (int)(-24 * U); x <= 24 * U; x++) { for (int y = 0; y < 5 * U; y++) land.Set((int)foot.X + x, (int)up - y, iron[0.7f - x / (60 * U)]); land.Set((int)foot.X + x, (int)(up - 14 * U), iron[0.9f]); if (Math.Abs(x) % Math.Max(3, (int)(5 * U)) == 0) for (int y = 0; y < 14 * U; y++) land.Set((int)foot.X + x, (int)up - y, iron[0.7f]); }
        for (int y = 0; y < 27 * U; y++) for (int x = (int)(-12 * U); x <= 12 * U; x++) land.Set((int)foot.X + x, (int)(up - 5 * U - y), Math.Abs(x) % Math.Max(4, (int)(8 * U)) == 0 || y > 25 * U ? iron[0.5f] : Tone.Mix(Tone.Rgb(0xFFF8D8), Tone.Rgb(0xFFC060), MathF.Abs(x) / (14 * U)));
        for (int y = 0; y < 14 * U; y++) { float half = 15 * U * MathF.Sqrt(MathF.Max(0, 1 - y * y / (196 * U * U))); for (int x = (int)-half; x <= half; x++) land.Set((int)foot.X + x, (int)(up - 32 * U - y), red[0.56f - x / (34 * U) + y / (60 * U)]); }
        Brush.Beam(land, V(foot.X, up - 45 * U), V(foot.X, up - 58 * U), 1.6f * U, iron, 0.6f, -1, 3);
        var lamp = V(foot.X, up - 18 * U);
        // The keeper's cottage beside it.
        var chim = Build.Cabin(land, e.X(0.895f), Head(e.X(0.895f)) + 11 * U, 0.80f * U, 0.30f, -1, 9, true, new Ramp(0x1C1030, 0x44284A, 0x84485A, 0xD08068));
        e.Stir(new Smoke(e, chim.X, chim.Y, 0xC8A0B0, 60, 26, 2, 10, 0.26f));
        // The path up to it, and who's on it.
        for (float t = 0; t < 1; t += 0.002f)
        {
            float x = MathHelperLerp(e.X(0.585f), foot.X - 4 * U, t), y = Head(x) + MathHelperLerp(17, 4, t) * U, w = MathHelperLerp(9, 6, t) * U;
            for (int k = (int)(-w * 0.35f); k < w * 0.35f; k++) land.Set((int)(x + ((float)rng.NextDouble() - 0.5f) * 3), (int)y + k, new Ramp(0x5C4454, 0xB08468, 0xFFD09C)[0.6f + (N.V(x / 3f, k, 5) - 0.5f) * 0.5f]);
        }
        float px = e.X(0.605f);
        if (e.Friend is { } friend) new Figure(land, friend, px - 25 * U, Head(px - 25 * U) + 14 * U, U * 0.92f, toSun, 0.44f, 0x4C3460, 0.16f).Walk(1.8f);
        var hand = new Figure(land, e.Look, px, Head(px) + 14 * U, U * 0.92f, toSun, 0.46f, 0x4C3460, 0.14f).Walk(1.8f, lantern: true);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 7 * U), (hand.X, hand.Y, 24 * U) }, 0xFFB050, 0.3f, 0.2f, 4));
        e.Stir(new Beacon(e, lamp.X, lamp.Y, 380 * U, 0xFFF0C0));
        // Surf at the foot of the rock.
        var surf = e.Sheet(0.35f);
        float rim = e.X(0.488f);
        surf.Each((int)(rim - 60 * U), (int)e.Y(0.70f), W, H, (x, y) =>
        {
            // White where it breaks, then torn lace sliding back.
            float at = x < rim ? Shore(rim) + (rim - x) * 0.35f : Shore(x), down = (y - at) / U, fade = x < rim ? 1 - (rim - x) / (60 * U) : 1;
            float lace = N.F(x / (11 * U), y / (3.4f * U), 13, 3), edge = 5 + 9 * N.V(x / (9 * U), 1, 6);
            if (down < -edge * 0.5f * fade || down > 34) return null;
            return lace > (down < edge ? 0.30f + (1 - fade) * 0.4f : 0.46f + (down - edge) * 0.010f + (1 - fade) * 0.3f) && (down < edge || lace < 0.60f) ? new Ramp(0x8C6C9C, 0xD8A8B4, 0xFFE4D8, 0xFFFFF8)[0.9f - down * 0.022f + (lace - 0.5f)] : null;
        });
        e.Stir(new Splash(e, Enumerable.Range(0, 30).Select(_ => { float t = (float)rng.NextDouble(); return (MathHelperLerp(e.X(0.47f), e.X(0.86f), t), Shore(MathHelperLerp(e.X(0.47f), e.X(0.86f), t)) - 3 * U); }), 18, 0xFFF0E8));
        e.Stir(new Birds(e, 7, e.X(0.52f), e.Y(0.30f), 110 * U, 0x2C2450));

        // In front: rock and thrift, black against the water.
        var front = e.Sheet(1);
        var dark = new Ramp(0x080818, 0x141430, 0x2A2446, 0x54385A, 0xA8606C);
        float Edge(float x) => e.Y(0.985f) - 70 * U * N.Smooth(0.34f, -0.02f, x / W) - 34 * U * N.Smooth(0.76f, 1.02f, x / W) + (N.F(x / (24 * U), 3, 7, 3) - 0.5f) * 18 * U;
        Brush.Rock(front, 0, 0, W, H, (x, y) => y > Edge(x) + 5 * U, dark, (x, y) => 0.40f - (y - Edge(x)) / H, toSun, 31, 24 * U, 1.1f);
        Brush.Grass(front, x => Edge(x) + 3 * U, H + 20 * U, 14 * U, 34 * U, dark, (x, y) => 0.72f - (y - Edge(x)) / H * 3, rng, 0.35f, 0.5f);
        for (int i = 0; i < 60; i++)
        {
            float f = (float)rng.NextDouble(), x = i % 3 == 0 ? e.X(0.76f + 0.26f * f) : e.X(0.32f * f - 0.02f), y = Edge(x) + 5 * U, h = (22 + 20 * (float)rng.NextDouble()) * U, bend = 0.25f + 0.3f * (float)rng.NextDouble();
            Brush.Blade(front, x, y, h, bend, dark, 0.7f);
            Brush.Rose(front, x + bend * h * 0.6f, y - h * 0.93f, (2.6f + 1.6f * (float)rng.NextDouble()) * U, new Ramp(0x5C2450, 0xB04870, 0xF08890, 0xFFD0B8), toSun, rng, 0.56f);
        }
        Brush.Sink(front, e.Y(0.92f), H, 0x080818, 0.5f);
    }

    // ───────────────────────── Lavender evening ─────────────────────────

    static void Lavender(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.47f);
        var sun = V(e.X(0.40f), hz - 17 * U);
        var toSun = V(-0.45f, -0.75f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x44569C, 0x6C70B4, 0xA48CC0, 0xDCA4B8, 0xFFC0A0, 0xFFDC9C, 0xFFF0BC), 9, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 320 * U, 150 * U, 0xFFE8A0, 0.75f);
        Brush.Cumulus(sky, e.X(0.60f), e.X(1.10f), hz - 22 * U, e.Y(0.08f), new Ramp(0x8878B4, 0xB48CBC, 0xE4A4B0, 0xFFC4A4, 0xFFE4B8, 0xFFFBE4), new V3(-0.7f, -0.2f, 0.4f), 19, 19 * U);
        Brush.Streaks(sky, e.Y(0.03f), e.Y(0.30f), new Ramp(0x7470B4, 0xB48CC0, 0xF4B4B0, 0xFFE0B4), 51, 0.28f, 1, 200 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 13 * U, 0xFFFFF0, 0xFFF0B0, 70 * U, 0.85f);
        var far = e.Sheet(0.05f);
        Brush.Slope(far, Brush.Ridge(hz - 20 * U, 17 * U, 170 * U, 8), H, new Ramp(0x7C7CB8, 0xA890BC, 0xE0A8B0), (x, y) => 0.4f + (N.F(x / (40 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        Brush.Slope(far, Brush.Ridge(hz - 5 * U, 9 * U, 90 * U, 18), H, new Ramp(0x54649C, 0x7C7CA0, 0xC09C98), (x, y) => 0.45f + (N.F(x / (30 * U), y / (7 * U), 4, 3) - 0.5f) * 0.5f, rng, 3, 7, 0.14f);
        for (int i = 0; i < 60; i++) Brush.FarTree(far, (float)rng.NextDouble() * W, hz + 5 * U * (float)rng.NextDouble(), (5 + 7 * (float)rng.NextDouble()) * U, new Ramp(0x3A4C70, 0x5C6C74, 0xA49C78, 0xF0D090), toSun, rng);
        Brush.Haze(far, hz - 26 * U, hz + 12 * U, 0xFFD8B4, 0.38f, 6, 0.4f);

        // The rows: every one runs to the same spot under the sun.
        var field = e.Sheet(0.22f);
        var bloom = new Ramp(0x1E1648, 0x3E2C78, 0x6A48A8, 0x9C70CC, 0xD0A0E0, 0xFFD8E8);
        var soil = new Ramp(0x2A1C3C, 0x54384C, 0x906058, 0xD89C70);
        float vx = e.X(0.455f);
        float Row(float x, float y, out float s) { float d = MathF.Max(2, y - hz + 7 * U), r = (x - vx) / d * 3.1f + 0.5f; s = r - MathF.Floor(r); return MathF.Floor(r); }
        field.Each(0, (int)hz, W, H, (x, y) =>
        {
            float row = Row(x, y, out float s), d = (y - hz) / (H - hz), m = MathF.Abs(s - 0.5f) * 2;
            float bush = N.F(x / ((2 + 9 * d) * U), y / ((1.4f + 7 * d) * U), 12 + (int)row, 3) - 0.5f, edge = 0.70f + bush * 0.34f;
            if (m > edge) return soil[0.34f + (N.V(x / 5f, y / 2f, 3) - 0.5f) * 0.4f - d * 0.16f + (s > 0.5f ? 0.16f : -0.06f)];
            // Each row is a long round hedge: light along the top and on the side the sun is on.
            float round = 1 - m / edge;
            float side = (s - 0.5f) * ((x - vx) > 0 ? -1 : 1);
            return bloom[0.36f + 0.34f * MathF.Sqrt(round) + side * 0.22f + bush * 0.56f - d * 0.10f + 0.24f * MathF.Exp(-d * 7)];
        });
        // Far off the rows run together into one sheet of colour.
        field.Over(0, (int)hz, W, (int)(hz + 40 * U), (x, y, was) => Tone.Mix(bloom[0.70f + (N.F(x / (26 * U), y / (2.4f * U), 6, 3) - 0.5f) * 0.5f], was, N.Smooth(hz + 7 * U + MathF.Abs(x - vx) * 0.045f, hz + 17 * U + MathF.Abs(x - vx) * 0.075f, y)));
        // The farm at the end of the rows, with its cypresses.
        var farm = V(e.X(0.700f), hz + 13 * U);
        var cy = new Ramp(0x141E3C, 0x24344A, 0x44584E, 0x8C8C58, 0xF0C878);
        foreach (var (x, h) in new[] { (0.585f, 60f), (0.605f, 78f), (0.788f, 92f), (0.812f, 70f), (0.836f, 84f), (0.86f, 58f) }) Brush.Spruce(field, e.X(x), farm.Y + 2 * U, h * U, cy, toSun, (int)(x * 999), 0, null, 0.085f);
        var roof = Build.Cabin(field, farm.X, farm.Y, 0.92f * U, 0.50f, -1, 4, true, Build.Tiles.Through(0xE0A090, 0.2f));
        e.Stir(new Smoke(e, roof.X, roof.Y, 0xE8D0D0, 60, 18, 2, 9, 0.24f));
        Brush.Glow(field, sun.X, hz, 260 * U, 60 * U, 0xFFD8A0, 0.45f);
        e.Stir(new Birds(e, 6, e.X(0.52f), e.Y(0.20f), 100 * U, 0x54508C, across: true));

        // Straw hives between the rows, and the farmer with a basket full.
        var mid = e.Sheet(0.5f);
        var straw = new Ramp(0x3A2434, 0x7C5440, 0xC08C50, 0xF4C878, 0xFFF0B4);
        void Hive(float x, float y, float k)
        {
            for (int yy = 0; yy < 24 * k; yy++)
            {
                float half = 13 * k * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(yy / (25 * k), 2.4f)));
                for (int xx = (int)-half; xx <= half; xx++) mid.Set((int)x + xx, (int)y - yy, xx * xx + (yy - 4 * k) * (yy - 4 * k) < 7 * k * k ? straw[0] : straw[0.58f - xx / (half + 1) * 0.3f + (yy % (4 * k) < 1.2f * k ? -0.2f : 0.04f) + yy / (90 * k)]);
            }
            for (int xx = (int)(-17 * k); xx < 17 * k; xx++) for (int yy = 0; yy < 4 * k; yy++) mid.Set((int)x + xx, (int)y + yy, Build.Timber[0.5f - yy * 0.08f / k]);
        }
        Hive(e.X(0.808f), e.Y(0.715f), 0.95f * U);
        Hive(e.X(0.885f), e.Y(0.745f), 1.1f * U);
        var at = V(e.X(0.545f), e.Y(0.800f));
        if (e.Friend is { } friend) new Figure(mid, friend, at.X + 48 * U, at.Y - 3 * U, U * 1.34f, V(-0.6f, -0.5f), 0.50f, 0x54408C, 0.14f, left: true).Side();
        new Figure(mid, e.Look, at.X, at.Y, U * 1.36f, V(-0.6f, -0.5f), 0.50f, 0x54408C, 0.14f).Side(carry: true, what: 0xC08848);
        // Their feet are among the flowers.
        void Spikes(Sheet s, float x, float y, float h, float tone)
        {
            float bend = ((float)rng.NextDouble() - 0.4f) * 0.35f;
            Brush.Blade(s, x, y, h, bend, new Ramp(0x1C2440, 0x3C4C50, 0x7C8860), tone - 0.1f);
            for (int k = 0; k < h * 0.46f; k++)
            {
                float t = k / (h * 0.46f), w = (0.6f + 1.5f * MathF.Sin(t * 2.7f + 0.3f)) * MathF.Min(2.2f, h / (26 * U)) * U, px = x + bend * h * 0.62f * (1 - 0.3f * t * 0.5f), py = y - h * 0.98f + k;
                for (int q = (int)-w; q <= w; q++) if (N.H((int)px + q, (int)py, 9) > 0.16f) s.Set((int)px + q, (int)py, bloom[tone + 0.26f - q / (w + 1) * 0.18f - t * 0.16f + (N.H((int)px + q, (int)py, 4) - 0.5f) * 0.3f]);
            }
        }
        foreach (int i in Enumerable.Range(0, 54).OrderBy(i => N.H(i, 4, 8))) Spikes(mid, at.X + (N.H(i, 5, 8) - 0.5f) * (e.Friend == null ? 62 : 150) * U + (e.Friend == null ? 0 : 24 * U), at.Y + (4 + 11 * N.H(i, 4, 8)) * U, (13 + 9 * (float)rng.NextDouble()) * U, 0.40f);
        e.Stir(new Motes(e, 60, e.X(0.3f), e.Y(0.45f), e.X(1), e.Y(0.9f), (x, y) => 0.8f, 0xFFF0B0));

        // Lavender right in front of us, big, dark at its foot and bright at the tips.
        var front = e.Sheet(1);
        float Edge(float x) => e.Y(1.0f) - 22 * U * N.Smooth(0.42f, 0, x / W) - 26 * U * N.Smooth(0.64f, 1, x / W);
        foreach (int i in Enumerable.Range(0, (int)(330 * W / 668f)).OrderBy(i => N.H(i, 3, 3)))
        {
            float x = N.H(i, 1, 5) * W, q = MathF.Abs(x / W - 0.52f) * 2;
            Spikes(front, x, Edge(x) + 26 * U * N.H(i, 3, 3), (42 + 52 * q * (0.5f + N.H(i, 2, 5) * 0.7f)) * U, 0.34f + 0.2f * N.H(i, 3, 3) - 0.08f * q);
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x140E34, 0.62f);
        e.Stir(new Fireflies(e, 9, e.X(0.05f), e.Y(0.66f), e.X(0.95f), e.Y(0.9f), 0xFFE070, 0xFFB850, 4));
    }

    // ───────────────────────── The bridge in the gorge ─────────────────────────

    static void Gorge(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        var toSun = V(0.75f, -0.62f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.Y(0.60f), new Ramp(0x7CA8C8, 0xA4C4D0, 0xD0DCD0, 0xF4ECD0, 0xFFF6DC), 5, 0.05f);
        sky.Each(0, (int)e.Y(0.60f), W, H, (_, _) => Tone.Rgb(0xE8E0D0));
        Brush.Glow(sky, e.X(0.62f), e.Y(0.10f), 260 * U, 170 * U, 0xFFF8DC, 0.7f);
        // Wall behind wall, each paler than the one before it, and a fall coming down at the end of them.
        var stone = new Ramp(0x1C1C2C, 0x38343E, 0x625650, 0x9C8468, 0xD8BC8C, 0xFFEAC0);
        var maple = new Ramp(0x3A1018, 0x7C1E1C, 0xC23A22, 0xF07030, 0xFFB050, 0xFFE490);
        var gold = new Ramp(0x4C2A14, 0x94561C, 0xDC9428, 0xFFCC50, 0xFFF0A0);
        void Wall(Sheet s, Func<float, float, bool> inside, Func<float, float> brow, float x0, float x1, float air, int seed, float size, float leaf)
        {
            var r = stone.Through(0xDCD8CC, air);
            Brush.Rock(s, (int)x0, 0, (int)x1, H, (x, y) => inside(x, y), r, (x, y) => 0.46f + (N.V(x / (20 * U), y / (90 * U), seed) - 0.5f) * 0.24f - (y / H - 0.4f) * 0.35f, toSun, seed, size * U, 2.3f);
            for (int i = 0; i < 40 * (x1 - x0) / W * 2; i++)
            {
                float x = MathHelperLerp(x0, x1, (float)rng.NextDouble()), y = brow(x) + ((float)rng.NextDouble() - 0.2f) * 26 * U;
                if (!inside(x, y + 30 * U)) continue;
                float q = leaf * (0.6f + 0.7f * (float)rng.NextDouble()) * U;
                Brush.Crown(s, x, y, q * 1.2f, q, (rng.NextDouble() < 0.66 ? maple : gold).Through(0xE8DCC8, air), toSun, rng, 0.3f, 0, 1, 7);
            }
        }
        var far = e.Sheet(0.04f);
        float FarL(float x) => e.Y(0.24f) + (N.F(x / (50 * U), 1, 3, 3) - 0.5f) * 40 * U;
        Wall(far, (x, y) => y > FarL(x), FarL, 0, W, 0.66f, 7, 26, 11);
        var fall = V(e.X(0.515f), e.Y(0.27f));
        for (int y = (int)fall.Y; y < H; y++) { float t = (y - fall.Y) / e.Y(0.5f), w = (9 + 13 * MathF.Min(1.2f, t)) * U; for (int x = (int)-w; x <= w; x++) if (N.H((int)fall.X + x, y / 7, 3) > MathF.Abs(x) / w * 0.6f - 0.1f) far.Set((int)fall.X + x, y, new Ramp(0xA8BCC8, 0xDCE8E8, 0xFFFFFF)[0.5f + (N.F(x / (2.4f * U), y / (34 * U), 5, 3) - 0.5f) * 1.4f]); }
        e.Stir(new Fall(e, fall.X, fall.Y, e.Y(0.97f), 9 * U, 25 * U, 0xFFFFFF));
        Brush.Haze(far, e.Y(0.52f), e.Y(1.05f), 0xE4E0D4, 0.60f, 3, 0.5f);
        e.Stir(new MistBanks(e, 10, e.Y(0.60f), e.Y(0.84f), 0xFFF8EC, 0.24f, 5, 52));
        e.Stir(new Birds(e, 5, e.X(0.58f), e.Y(0.17f), 80 * U, 0x54586C, across: true));
        var mid = e.Sheet(0.12f);
        bool MidL(float x, float y) => x < e.X(0.335f) + (N.F(y / (46 * U), 3, 9, 3) - 0.5f) * 60 * U - (y / H - 0.5f) * 30 * U && y > MidTop(x);
        bool MidR(float x, float y) => x > e.X(0.700f) + (N.F(y / (46 * U), 7, 9, 3) - 0.5f) * 60 * U + (y / H - 0.5f) * 30 * U && y > MidTop(x);
        float MidTop(float x) => e.Y(0.27f) + (N.F(x / (44 * U), 6, 5, 3) - 0.5f) * 50 * U;
        Wall(mid, (x, y) => MidL(x, y) || MidR(x, y), MidTop, 0, W, 0.34f, 17, 25, 18);
        Brush.Haze(mid, e.Y(0.62f), e.Y(1.06f), 0xDCD4C8, 0.55f, 5, 0.5f);

        // The bridge: one arch of old stone from rock to rock.
        var bridge = e.Sheet(0.32f);
        float left = e.X(0.215f), right = e.X(0.815f), cx = (left + right) / 2, span = (right - left) / 2;
        float Deck(float x) { float u = (x - cx) / span; return e.Y(0.545f) + 15 * U * u * u; }
        bool Arch(float x, float y) { float u = (x - cx) / (span * 0.80f), v = (e.Y(0.90f) - y) / (e.Y(0.90f) - Deck(cx) - 25 * U); return MathF.Abs(u) < 1 && v < MathF.Sqrt(MathF.Max(0, 1 - u * u)); }
        bool Stone(float x, float y) => x > left - 20 * U && x < right + 20 * U && y > Deck(x) && !Arch(x, y) && (y < e.Y(0.90f) || MathF.Abs(x - cx) > span * 0.80f);
        Brush.Masonry(bridge, (int)(left - 20 * U), 0, (int)(right + 20 * U), H, (x, y) => Stone(x, y), stone, (x, y) =>
        {
            float u = (x - cx) / (span * 0.80f), v = (e.Y(0.90f) - y) / (e.Y(0.90f) - Deck(cx) - 25 * U), ring = MathF.Sqrt(u * u + v * v);
            return 0.50f - (y - Deck(x)) / (190 * U) * 0.3f + (ring < 1.06f && v > 0 ? 0.14f : 0) + (y < Deck(x) + 4 * U ? 0.24f : y < Deck(x) + 7 * U ? -0.22f : 0);
        }, 41, 7 * U, 14 * U, 0.26f);
        // Under the arch, the stone in shade.
        for (int x = (int)left; x < right; x++) for (int y = (int)Deck(cx); y < e.Y(0.90f); y++) if (Arch(x, y) && !Arch(x - 9 * U, y - 5 * U)) bridge.Set(x, y, stone[0.10f + 0.12f * N.V(x / (6 * U), y / (4 * U), 3)]);
        Brush.Haze(bridge, e.Y(0.80f), e.Y(1.20f), 0xDCD4C8, 0.7f, 9, 0.4f);
        for (int i = 0; i < 90; i++) { float x = MathHelperLerp(left, right, (float)rng.NextDouble()), y = Deck(x) + (6 + 20 * (float)rng.NextDouble()) * U; if (Stone(x, y + 6 * U)) Brush.Clump(bridge, x, y, (5 + 7 * (float)rng.NextDouble()) * U, (5 + 9 * (float)rng.NextDouble()) * U, rng.NextDouble() < 0.4 ? maple : new Ramp(0x1C2418, 0x3C4C24, 0x7C843C, 0xC8C064), toSun, rng, 0.3f, 0, 0.9f, 0.7f); }
        // Who crosses it (their feet are behind the parapet).
        var over = V(e.X(0.555f), Deck(e.X(0.555f)) + 3 * U);
        if (e.Friend is { } friend) new Figure(bridge, friend, over.X - 35 * U, over.Y + 0.6f * U, U * 1.12f, toSun, 0.48f, 0x6C5C5C, 0.12f).Walk(1.4f);
        new Figure(bridge, e.Look, over.X, over.Y, U * 1.12f, toSun, 0.50f, 0x6C5C5C, 0.10f).Walk(1.4f, staff: true);
        for (int x = (int)(left - 10 * U); x < right + 10 * U; x++) for (int y = 0; y < 7 * U; y++) { if ((x + (int)(4000 * U)) % (int)(13 * U) < 1.2f && y > 2 * U) { bridge.Set(x, (int)(Deck(x) - 4 * U) + y, stone[0.16f]); continue; } bridge.Set(x, (int)(Deck(x) - 4 * U) + y, stone[y < 2 * U ? 0.92f : 0.56f - y / (30 * U) + (N.H((int)((x + 4000 * U) / (13 * U)), 1, 4) - 0.5f) * 0.18f]); }
        foreach (float f in new[] { 0.30f, 0.735f }) { var l = Build.LampPost(bridge, e.X(f), Deck(e.X(f)) - 3 * U, 34 * U, 0.4f); e.Stir(new Flicker(new[] { (l.X, l.Y, 12 * U) }, 0xFFD080, 0.2f, 0.2f, 2)); }

        // The near rocks on both sides, with their maples hanging out over it all.
        var near = e.Sheet(0.7f);
        bool Near(float x, float y) => x < e.X(0.235f) + (N.F(y / (40 * U), 3, 29, 3) - 0.5f) * 44 * U - MathF.Pow(MathF.Max(0, 0.62f - y / H), 1.2f) * 260 * U || x > e.X(0.800f) + (N.F(y / (40 * U), 8, 29, 3) - 0.5f) * 44 * U + MathF.Pow(MathF.Max(0, 0.60f - y / H), 1.2f) * 260 * U;
        bool Rock(float x, float y) => y > Deck(x) - 5 * U + (N.V(x / (14 * U), 3, 3) - 0.5f) * 10 * U && Near(x, y);
        Brush.Rock(near, 0, 0, W, H, (x, y) => Rock(x, y), stone.Through(0x2A2030, 0.18f), (x, y) => 0.40f - (y / H - 0.5f) * 0.5f, toSun, 57, 28 * U, 1.7f);
        for (int i = 0; i < 46; i++) { float x = (float)rng.NextDouble() * W, y = Deck(x) + ((float)rng.NextDouble() - 0.1f) * 26 * U; if (Rock(x, y + 24 * U)) Brush.Crown(near, x, y, (15 + 10 * (float)rng.NextDouble()) * U, (11 + 7 * (float)rng.NextDouble()) * U, rng.NextDouble() < 0.6 ? maple : gold, toSun, rng, 0.34f, 0, 0.94f, 7); }
        Oak(e, near, V(e.X(0.075f), e.Y(0.66f)), 300 * U, new Ramp(0x140C14, 0x2C1C22, 0x543832, 0x94684A), maple, rng, toSun, 1.15f, 1, 1, 0, 0.62f);
        Oak(e, near, V(e.X(0.945f), e.Y(0.64f)), 260 * U, new Ramp(0x140C14, 0x2C1C22, 0x543832, 0x94684A), gold, rng, toSun, 0.9f, -1, 1, 0, 0.56f);
        Brush.Sink(near, e.Y(0.72f), H, 0x1C1626, 0.55f);
        e.Stir(new Falling(e, 46, new uint[] { 0xF07030, 0xC23A22, 0xFFB050, 0xFFE490 }, 19, 16, 13, 3, turning: true));
    }

    // ───────────────────────── Summer under glass ─────────────────────────

    static void Glasshouse(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        // Outside it's winter.
        var sky = e.Sheet(0);
        Brush.Sky(sky, H, new Ramp(0x7C9CC8, 0x9CB8D8, 0xC0D0E0, 0xE4DCDC, 0xFCE8D4, 0xE8ECF4), 5, 0.04f);
        var white = new Ramp(0x7C90BC, 0xA8BCD8, 0xD8E0EC, 0xFFF4E8);
        for (int i = 0; i < 46; i++) Brush.Spruce(sky, (float)rng.NextDouble() * W, e.Y(0.66f), (60 + 110 * (float)rng.NextDouble()) * U, new Ramp(0x4C6080, 0x687C94, 0x94A4AC).Through(0xD0D8E4, 0.3f * (float)rng.NextDouble()), V(0.6f, -0.6f), i, 0.35f, white, 0.24f);
        e.Stir(new Falling(e, 110, new uint[] { 0xFFFFFF, 0xF0F4FF }, 26, 6, 8, 2));

        // The house of glass: brick below, iron and panes above.
        var room = e.Sheet(0.3f);
        const float floor = -1.5f, sill = -0.62f, eave = 1.7f, ridge = 3.5f, side = 2.9f, back = 11.4f;
        var sp = new Space(e, e.X(0.52f), e.Y(0.555f), 345 * U) { Sky = 0.38f, Up = 0.08f, Corners = 0.12f, CornerReach = 0.6f, Air = 0xD8E4D8, Far = 40 };
        sp.Sun(new V3(0.62f, 0.62f, 0.30f), 0.26f, 0xFFE4B0);
        var iron = new Ramp(0x16241E, 0x2C4438, 0x4C7058, 0x88A884, 0xD4E4B8);
        var brick = new Ramp(0x2C1816, 0x5C3428, 0x985C44, 0xCC8C64, 0xF4C49C);
        var tile = new Ramp(0x3A2C28, 0x7C5C48, 0xB48C68, 0xE4C498, 0xFFEAC8);
        sp.Pane(new(-side, floor, 1.2f), new(side * 2, 0, 0), new(0, 0, back - 1.2f), s =>
        {
            float a = s.U * 2.1f, b = s.V * 2.1f, fa = a - MathF.Floor(a), fb = b - MathF.Floor(b);
            if (fa < 0.05f || fb < 0.05f) return new Mat(tile, 0.02f);
            bool odd = ((int)MathF.Floor(a) + (int)MathF.Floor(b)) % 2 == 0;
            return new Mat(odd ? tile : new Ramp(0x243430, 0x4C6858, 0x84A084, 0xC4D8B0), 0.14f + (N.H((int)MathF.Floor(a), (int)MathF.Floor(b), 3) - 0.5f) * 0.12f);
        });
        // Bars every so far, and thin ones between them: everything else is glass.
        Func<Spot, Mat?> Panes(float w, float h, float thick) => s =>
        {
            float a = MathF.Abs(s.U / w - MathF.Round(s.U / w)) * w, b = MathF.Abs(s.V / h - MathF.Round(s.V / h)) * h, big = MathF.Abs(s.U / (w * 3) - MathF.Round(s.U / (w * 3))) * w * 3;
            return big < thick * 1.7f ? new Mat(iron, 0.10f) : a < thick * 0.6f || b < thick * 0.6f ? new Mat(iron, 0.2f) : null;
        };
        for (int q = -1; q <= 1; q += 2)
        {
            float x = q * side;
            sp.Box(q < 0 ? x - 0.2f : x, floor, 1.2f, q < 0 ? x : x + 0.2f, sill, back, Stuff.Stones(brick, 0.14f, 0.34f, 3 + q, 0.06f, 0.16f));
            sp.Box(x - 0.14f, sill, 1.2f, x + 0.14f, sill + 0.08f, back, Stuff.Plain(tile, 0.2f));
            sp.Pane(new(x, sill, 1.2f), new(0, 0, back - 1.2f), new(0, eave - sill, 0), Panes(0.68f, 0.78f, 0.045f), false);
            sp.Pane(new(x, eave, 1.2f), new(0, 0, back - 1.2f), new(-x, ridge - eave, 0), Panes(0.68f, 0.86f, 0.045f), false);
            sp.Box(x - 0.07f, eave - 0.07f, 1.2f, x + 0.07f, eave + 0.07f, back, Stuff.Plain(iron, 0.12f), false);
        }
        sp.Box(-0.07f, ridge - 0.1f, 1.2f, 0.07f, ridge + 0.05f, back, Stuff.Plain(iron, 0.1f), false);
        sp.Box(-side, floor, back, side, sill, back + 0.2f, Stuff.Stones(brick, 0.14f, 0.34f, 9, 0.06f, 0.16f).But(s => MathF.Abs(s.P.X) < 0.62f));
        sp.Pane(new(-side, sill, back), new(side * 2, 0, 0), new(0, ridge - sill, 0), s =>
        {
            float x = MathF.Abs(s.P.X), y = s.P.Y;
            if (y > eave + (ridge - eave) * (1 - x / side)) return null;
            float r = MathF.Sqrt(x * x + (y - eave) * (y - eave));
            if (y > eave && (MathF.Abs(r - 0.9f) < 0.04f || MathF.Abs(r - 1.5f) < 0.04f)) return new Mat(iron, 0.14f);
            return Panes(0.62f, 0.78f, 0.045f)(s);
        }, false);
        // Benches down both sides, a round table in the middle.
        for (int q = -1; q <= 1; q += 2)
        {
            float x0 = q < 0 ? -side + 0.02f : 1.62f, x1 = q < 0 ? -1.62f : side - 0.02f;
            for (float z = 3.2f; z < 10; z += 2.5f)
            {
                sp.Box(x0, sill - 0.12f, z, x1, sill, z + 2.2f, Stuff.Boards(Build.Timber, 0.16f, false, (int)(z * 5) + q, 0.22f));
                foreach (float zz in new[] { z + 0.08f, z + 2.02f }) sp.Box(q < 0 ? x1 - 0.12f : x0, floor, zz, q < 0 ? x1 : x0 + 0.12f, sill - 0.12f, zz + 0.1f, Stuff.Plain(Build.Timber, 0.1f));
            }
        }
        var clay = new Ramp(0x3A1A14, 0x7C3C28, 0xBC6844, 0xE89C6C, 0xFFD0A0);
        var pots = new List<(float X, float Y, float Z, float R, int Kind)>();
        for (float z = 3.5f; z < 10.4f; z += 0.62f) foreach (int q in new[] { -1, 1 }) { float r = 0.13f + 0.06f * (float)rng.NextDouble(); pots.Add((q * (2.0f + 0.5f * (float)rng.NextDouble()), sill, z, r, rng.Next(5))); }
        pots.Add((-1.25f, floor, 4.2f, 0.27f, 9)); pots.Add((1.28f, floor, 5.6f, 0.27f, 9)); pots.Add((-1.22f, floor, 7.3f, 0.27f, 9)); pots.Add((1.24f, floor, 8.8f, 0.27f, 9));
        foreach (var p in pots) sp.Drum(p.X, p.Z, p.R * 0.78f, p.Y, p.Y + p.R * 1.5f, Stuff.Plain(clay, 0.12f), p.R);
        // A small iron stove at the end keeps it warm.
        sp.Drum(0.02f, 10.4f, 0.34f, floor + 0.2f, floor + 1.1f, Stuff.Plain(Build.Iron, 0.05f)); sp.Drum(0.02f, 10.4f, 0.07f, floor + 1.1f, ridge, Stuff.Plain(Build.Iron, 0.05f));
        sp.Paint(room);
        var fire = sp.At(0.02f, floor + 0.62f, 10.05f);
        for (int y = (int)(-5 * U); y < 5 * U; y++) for (int x = (int)(-6 * U); x < 6 * U; x++) if (Math.Abs(x) % 3 != 0) room.Set((int)fire.X + x, (int)fire.Y + y, new Ramp(0xC04818, 0xFF9838, 0xFFE088)[0.5f + (N.H(x, y, 3) - 0.5f) * 0.5f]);
        e.Stir(new Flicker(new[] { (fire.X, fire.Y, 34 * U) }, 0xFF9030, 0.3f, 0.4f, 5));

        // What grows in it.
        var lush = new Ramp(0x0E2A20, 0x1E4C2C, 0x3C7C38, 0x78B04C, 0xC0E070, 0xF8FFB8);
        var sun = V(0.6f, -0.7f);
        foreach (var p in pots.OrderByDescending(p => p.Z))
        {
            var at = sp.At(p.X, p.Y + p.R * 1.5f, p.Z);
            float q = sp.Scale(p.Z);
            sp.Stand(room, p.Z - p.R, s =>
            {
                if (p.Kind == 9)
                {
                    // An orange tree, clipped round.
                    Brush.Beam(s, at, at - V(0, q * 0.95f), q * 0.075f, Build.Timber, 0.5f, 1, 3);
                    Brush.Crown(s, at.X, at.Y - q * 1.32f, q * 0.52f, q * 0.50f, lush, sun, rng, 0.3f, 0, 0.95f, 12);
                    for (int i = 0; i < 13; i++) { float a = (float)rng.NextDouble() * 6.3f, d = 0.42f * MathF.Sqrt((float)rng.NextDouble()); Brush.Rose(s, at.X + MathF.Cos(a) * d * q, at.Y - q * 1.3f + MathF.Sin(a) * d * q, q * 0.052f, new Ramp(0x9C3C10, 0xF07C18, 0xFFB040, 0xFFE8A0), sun, rng); }
                    return;
                }
                var flower = p.Kind switch { 0 => new Ramp(0x7C1C40, 0xD84870, 0xFF90A8, 0xFFD8DC), 1 => new Ramp(0xA85C10, 0xF0A828, 0xFFDC60, 0xFFFAC0), 2 => new Ramp(0x4C2C90, 0x8C60D0, 0xC8A0F0, 0xF4E4FF), _ => null };
                Brush.Crown(s, at.X, at.Y - q * 0.16f, q * 0.24f, q * 0.24f, lush, sun, rng, 0.3f, 0.1f, 1, 7);
                for (int i = 0; i < 9; i++) Brush.Blade(s, at.X + ((float)rng.NextDouble() - 0.5f) * q * 0.2f, at.Y, q * (0.3f + 0.4f * (float)rng.NextDouble()), ((float)rng.NextDouble() - 0.5f) * 1.6f, lush, 0.6f, broad: p.Kind == 4);
                if (flower != null) for (int i = 0; i < 8; i++) Brush.Rose(s, at.X + ((float)rng.NextDouble() - 0.5f) * q * 0.44f, at.Y - q * (0.1f + 0.34f * (float)rng.NextDouble()), q * 0.045f, flower, sun, rng);
            });
        }
        // Climbers along the ridge and baskets hanging from it.
        for (float z = 4.4f; z < 11; z += 2.1f)
            foreach (int q in new[] { -1, 1 })
            {
                var at = sp.At(q * 1.3f, 1.35f, z);
                float k = sp.Scale(z);
                Props.Line(room, sp.At(q * 1.3f, 2.68f, z), at, Tone.Rgb(0x3C5444), 1, 1);
                Brush.Crown(room, at.X, at.Y + k * 0.06f, k * 0.30f, k * 0.20f, lush, sun, rng, 0.3f, 0.05f, 1, 8);
                for (int i = 0; i < 9; i++) { float x = at.X + ((float)rng.NextDouble() - 0.5f) * k * 0.5f; for (int y = 0; y < k * (0.2f + 0.36f * (float)rng.NextDouble()); y += 2) Brush.Leaf(room, x + MathF.Sin(y * 0.3f) * 1.5f, at.Y + k * 0.1f + y, lush[0.3f + 0.4f * (float)rng.NextDouble()], rng, 0.2f); }
                for (int i = 0; i < 7; i++) Brush.Rose(room, at.X + ((float)rng.NextDouble() - 0.5f) * k * 0.5f, at.Y + ((float)rng.NextDouble() - 0.3f) * k * 0.24f, k * 0.04f, new Ramp(0x9C2430, 0xF06058, 0xFFB4A0, 0xFFF0E0), sun, rng);
            }
        // The farmer in the middle of it, and the cat on the warm tiles.
        if (e.Friend is { } friend) Person(e, sp, room, 0.72f, floor, 6.1f, friend, V(0.7f, -0.5f), 0.54f, true, 0xC8D8C8, 0.08f, f => f.Side());
        Person(e, sp, room, -0.28f, floor, 5.7f, e.Look, V(0.7f, -0.5f), 0.54f, false, 0xC8D8C8, 0.06f, f => f.Side(carry: true, what: 0x5C9C48));
        var nap = sp.At(0.55f, floor, 4.6f);
        Build.CatNapping(room, nap.X, nap.Y, 0.95f * U, new Ramp(0x3A2018, 0x8C5030, 0xD88C4C, 0xFFD090), new Ramp(0x9C8468, 0xE8D4B0, 0xFFF8E4), new V3(0.6f, -0.7f, 0.4f));
        // The sun comes in slanting, through the wet air.
        room.Over((x, y, was) =>
        {
            float a = (x - e.X(0.52f)) * 0.62f + y * 0.62f, ray = N.V(a / (26 * U), 0.5f, 8) * N.Smooth(0, e.Y(0.3f), y) * N.Smooth(e.Y(1.0f), e.Y(0.6f), y);
            return ray > 0.5f ? V3.Min(V3.One, was + Tone.Rgb(0xFFE8B0) * (ray - 0.5f) * 0.26f) : was;
        });
        e.Stir(new Motes(e, 70, e.X(0.15f), e.Y(0.15f), e.X(0.9f), e.Y(0.85f), (x, y) => 0.7f, 0xFFF8D0));

        // Great dark leaves close by.
        var front = e.Sheet(1);
        var deep = new Ramp(0x061410, 0x0E2A20, 0x1C4A30, 0x3C7844, 0x90B860);
        void Palm(V2 foot, float from, float to, int count, float len, float tone)
        {
            for (int i = 0; i < count; i++)
            {
                float a = MathHelperLerp(from, to, (i + 0.5f * (float)rng.NextDouble()) / count), l = len * (0.75f + 0.4f * (float)rng.NextDouble()) * U;
                var p = foot;
                for (int k = 0; k < 34; k++)
                {
                    float t = k / 33f, bend = a + t * t * 0.9f * (MathF.Cos(a) > 0 ? 1 : -1);
                    var step = V(MathF.Cos(bend), MathF.Sin(bend)) * (l / 34);
                    var nrm = V2.Normalize(V(-step.Y, step.X));
                    float w = l * 0.24f * MathF.Sin(MathF.Min(1, t * 1.3f + 0.12f) * 3.1f) * (1 - t * 0.3f);
                    foreach (int s in new[] { -1, 1 }) Props.Line(front, p, p + nrm * s * w + step * 5, deep[tone + (s < 0 ? 0.12f : -0.08f) + t * 0.2f], 1, 1.8f * U);
                    Props.Line(front, p, p + step, deep[tone + 0.3f], 1, 1.4f * U);
                    p += step;
                }
            }
        }
        Palm(V(e.X(-0.04f), e.Y(0.98f)), -1.5f, 0.05f, 9, 185, 0.30f);
        Palm(V(e.X(1.04f), e.Y(1.02f)), -3.1f, -1.6f, 9, 190, 0.34f);
        Palm(V(e.X(0.98f), e.Y(-0.10f)), 1.6f, 2.7f, 4, 120, 0.24f);
        Brush.Sink(front, e.Y(0.80f), H, 0x061410, 0.45f);
    }

    // ───────────────────────── The night of the lanterns ─────────────────────────

    static void LanternNight(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float bank = e.Y(0.62f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, bank, new Ramp(0x0A0C2C, 0x141644, 0x262460, 0x443678, 0x744C84, 0xB87080), 5, 0.05f);
        Brush.Stars(sky, bank - 60 * U, (int)(260 * W / 668f), rng);
        Brush.Moon(sky, e.X(0.86f), e.Y(0.15f), 15 * U, 0xFFF6DC, 0xB0A8E0, 60 * U, 0.6f, 0);
        Brush.Streaks(sky, e.Y(0.30f), e.Y(0.52f), new Ramp(0x1C1C50, 0x3C306C, 0x74508C, 0xB07890), 9, 0.32f, 1, 220 * U, 9 * U);
        e.Stir(new Lanterns(e, 46, bank - 26 * U, e.Y(-0.04f), 2.2f, 4.4f));
        var hills = e.Sheet(0.05f);
        Brush.Slope(hills, Brush.Ridge(bank - 44 * U, 24 * U, 150 * U, 8), H, new Ramp(0x14143C, 0x221E50, 0x3C2E60), (x, y) => 0.45f + (N.F(x / (30 * U), y / (8 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);

        // The village on the other bank: gables shoulder to shoulder, every window lit.
        var town = e.Sheet(0.12f);
        var walls = new[] { new Ramp(0x1E1838, 0x443050, 0x8C5C5C, 0xE0A070, 0xFFDCA0), new Ramp(0x181A3C, 0x34385C, 0x6C6070, 0xC09880, 0xF8D8A8), new Ramp(0x24142C, 0x542C40, 0x9C5048, 0xE8905C, 0xFFD090) };
        var tiles = new Ramp(0x120E28, 0x2C1E40, 0x583450, 0x94545C);
        void Gable(float x, float w, float h, int i)
        {
            var r = walls[i % 3];
            float foot = bank + 2 * U;
            for (int yy = 0; yy < h + w * 0.62f; yy++)
            {
                float half = yy < h ? w / 2 : w / 2 * (1 - (yy - h) / (w * 0.62f));
                for (int xx = (int)-half; xx <= half; xx++)
                {
                    float edge = half - MathF.Abs(xx);
                    bool beam = yy < h + w * 0.3f && (MathF.Abs(yy % (17 * U) - 1) < 1.1f || MathF.Abs(MathF.Abs(xx) - w * 0.27f) < 0.9f * U && yy < h || edge < 1.5f * U);
                    town.Set((int)x + xx, (int)foot - yy, yy > h && edge < 3 * U ? tiles[0.75f - MathF.Abs(xx) / w * 0.4f] : beam ? tiles[0.16f] : r[0.42f - yy / (h * 3.4f) + 0.22f * MathF.Exp(-yy / (12 * U)) + (N.V((x + xx) / 5f, yy / 5f, i) - 0.5f) * 0.12f]);
                }
            }
            for (float wy = 8 * U; wy < h + w * 0.12f; wy += 17 * U)
                for (int c = -1; c <= 1; c++)
                {
                    if (wy > h - 6 * U && c != 0 || N.H(i, c + (int)wy, 6) < 0.16f) continue;
                    for (int yy = 0; yy < 8.6f * U; yy++) for (int xx = 0; xx < 5.6f * U; xx++) town.Set((int)(x + c * w * 0.30f - 2.8f * U) + xx, (int)(foot - wy) - yy, xx == (int)(2.8f * U) || yy == (int)(4.6f * U) ? tiles[0.3f] : Tone.Mix(Build.Lit, Build.Bright, 0.3f + 0.5f * N.H(xx, yy, i)));
                }
        }
        int n = 0;
        for (float x = e.X(-0.03f); x < e.X(1.04f); n++)
        {
            float w = (32 + 20 * N.H(n, 1, 4)) * U;
            if (n != 6) Gable(x + w / 2, w, (36 + 32 * N.H(n, 2, 4)) * U, n);
            else
            {
                // The church between them.
                float cx = x + w / 2;
                for (int yy = 0; yy < 150 * U; yy++) { float half = yy < 96 * U ? 13 * U : 14 * U * (1 - (yy - 96 * U) / (54 * U)); for (int xx = (int)-half; xx <= half; xx++) town.Set((int)cx + xx, (int)bank - yy, yy > 96 * U ? tiles[0.7f - xx / (30 * U)] : walls[1][0.36f - xx / (60 * U) + (yy % (int)(6 * U) == 0 ? -0.1f : 0) + 0.2f * MathF.Exp(-yy / (30 * U))]); }
                for (int yy = (int)(-7 * U); yy < 7 * U; yy++) for (int xx = (int)(-7 * U); xx < 7 * U; xx++) if (xx * xx + yy * yy < 44 * U * U) town.Set((int)cx + xx, (int)(bank - 82 * U) + yy, xx == 0 && yy < 0 || yy == 0 && xx > 0 ? tiles[0] : Tone.Rgb(0xFFEEB8));
            }
            x += w * 0.94f;
        }
        // The quay, with people along it and paper lanterns on strings.
        for (int x = 0; x < W; x++) for (int y = 0; y < 9 * U; y++) town.Set(x, (int)bank + y, new Ramp(0x1C1834, 0x4C3450, 0xA8685C, 0xF0AC74)[y < 2 * U ? 0.84f : 0.36f - y / (30 * U) + (N.H((int)(x / (8 * U)), (int)(y / (4 * U)), 3) - 0.5f) * 0.2f]);
        for (int i = 0; i < 34; i++)
        {
            float x = (float)rng.NextDouble() * W, h = (12.5f + 3 * (float)rng.NextDouble()) * U;
            var coat = Ramp.Of(new Microsoft.Xna.Framework.Color(90 + rng.Next(130), 60 + rng.Next(90), 70 + rng.Next(100)));
            for (int y = 0; y < h; y++) { float half = (y < h * 0.72f ? 2.5f - y / h : 1.6f) * U; for (int xx = (int)-half; xx <= half; xx++) town.Set((int)x + xx, (int)bank + (int)(1 * U) - y, y < h * 0.72f ? coat[0.34f + xx * 0.08f] : new Ramp(0x2C1820, 0xC08864)[y > h * 0.86f ? 0.1f : 0.8f]); }
        }
        for (int k = 0; k < 6; k++) e.Stir(new Bunting(e, e.X(-0.02f + k * 0.175f), bank - 22 * U, e.X(0.155f + k * 0.175f), bank - 22 * U, 9 * U, 7, 5 * U, 0xFFB050, 0xFF7848, 0xFFE080, 0xFF9CA0));
        e.Stir(new Flicker(Enumerable.Range(0, 9).Select(i => (e.X(0.06f + 0.11f * i), bank - 14 * U, 44 * U)), 0xFF9840, 0.13f, 0.2f, 2));

        // The river holds all of it a second time.
        var river = e.Sheet(0.16f);
        Brush.Water(river, new[] { sky, hills, town }, bank + 9 * U, H, new Ramp(0x8C5470, 0x443464, 0x1E1C4C, 0x0C0E30), 7, 1.1f, 0.62f, null, 0.95f);
        var float0 = new List<(float X, float Y)>();
        for (int i = 0; i < 60; i++)
        {
            // Small ones set on the water, carried down in a long line.
            float t = (float)rng.NextDouble(), y = bank + (22 + 118 * t * t) * U, x = e.X(0.62f) + (MathF.Sin(t * 5.2f) * 120 + ((float)rng.NextDouble() - 0.5f) * 210 * t) * U, k = (1.4f + 3.4f * t) * U;
            if (y > e.Y(0.93f)) continue;
            for (int yy = (int)(-k * 1.5f); yy <= 0; yy++) for (int xx = (int)-k; xx <= k; xx++) river.Set((int)x + xx, (int)y + yy, new Ramp(0xD06828, 0xFFA848, 0xFFE498)[0.9f + yy / (k * 2) - MathF.Abs(xx) / k * 0.3f]);
            for (int yy = 1; yy < k * 3.6f; yy++) if (N.V(x / 3f, (y + yy) / 1.2f, 8) > 0.35f) for (int xx = (int)(-k * 0.7f); xx <= k * 0.7f; xx++) river.Lay((int)x + xx + (int)((N.V(y + yy, 1, 3) - 0.5f) * 3), (int)y + yy, Tone.Rgb(0xFF9C48), 0.7f * (1 - yy / (k * 3.6f)));
            float0.Add((x, y - k * 0.7f));
        }
        e.Stir(new Flicker(float0.Select(p => (p.X, p.Y, 13 * U)), 0xFF9838, 0.24f, 0.25f, 3));
        e.Stir(new Glitter(e, Enumerable.Range(0, 70).Select(_ => ((float)rng.NextDouble() * W, bank + (12 + 120 * (float)rng.NextDouble()) * U)), 0xFFD890, 0.9f, 1.2f, 5));

        // On the landing stage the farmer lets one go.
        var pier = e.Sheet(0.55f);
        var wood = new Ramp(0x0E0C20, 0x261C38, 0x54384C, 0x9C6858, 0xF0B078);
        float px0 = e.X(0.10f), px1 = e.X(0.475f), py = e.Y(0.865f);
        for (int x = (int)px0 - (int)(80 * U); x < px1; x++)
            for (int y = 0; y < 22 * U; y++)
            {
                float board = (x + y * 0.9f) / (9 * U), f = board - MathF.Floor(board);
                bool lip = y > 15 * U;
                float warm = MathF.Exp(-MathF.Pow((x - e.X(0.40f)) / (74 * U), 2));
                pier.Set(x, (int)py + y, lip ? wood[0.16f + warm * 0.2f] : wood[f < 0.1f ? 0.12f : 0.30f + warm * 0.36f + (N.H((int)MathF.Floor(board), 1, 5) - 0.5f) * 0.14f]);
            }
        foreach (float f in new[] { 0.16f, 0.31f, 0.455f }) { Brush.Beam(pier, V(e.X(f), py + 60 * U), V(e.X(f), py - 11 * U), 8 * U, wood, 0.42f, 1, 5); for (int x = (int)(-5 * U); x < 5 * U; x++) for (int y = 0; y < 3 * U; y++) pier.Set((int)e.X(f) + x, (int)(py - 13 * U) + y, wood[0.7f]); }
        var me = V(e.X(0.385f), py + 9 * U);
        if (e.Friend is { } friend) new Figure(pier, friend, me.X + 58 * U, me.Y, U * 1.5f, V(-0.6f, -0.5f), 0.48f, 0x201C48, 0.2f, left: true).Side(wave: true);
        new Figure(pier, e.Look, me.X, me.Y, U * 1.5f, V(0.7f, -0.6f), 0.50f, 0x201C48, 0.18f).Side(wave: true);
        var let = V(me.X + 27 * U, me.Y - 101 * U);
        Lantern(pier, let, 14 * U);
        e.Stir(new Flicker(new[] { (let.X, let.Y, 26 * U), (let.X, let.Y, 84 * U) }, 0xFFA040, 0.26f, 0.18f, 3));
        // And a great many more, near ones, going up past us.
        e.Stir(new Lanterns(e, 9, e.Y(0.80f), e.Y(-0.12f), 8, 14, 0.46f, 1.02f));

        var front = e.Sheet(1);
        var dark = new Ramp(0x060618, 0x0E0E2A, 0x1C1A3C, 0x3C2C48, 0x9C6450);
        float Edge(float x) => e.Y(1.0f) - 52 * U * N.Smooth(0.20f, -0.02f, x / W) - 56 * U * N.Smooth(0.74f, 1.02f, x / W) + (N.V(x / (24 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, dark, (x, y) => 0.1f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 24 * U, 26 * U, 66 * U, dark, (x, y) => 0.68f - (y - Edge(x)) / H * 3, rng, 0.16f, 0.6f, (x, y) => x / W < 0.24f || x / W > 0.70f);
        // Willow hanging in from above.
        for (int i = 0; i < 40; i++)
        {
            float x = e.X(0.80f + 0.24f * (float)rng.NextDouble()), len = (50 + 150 * (float)rng.NextDouble() * N.Smooth(0.76f, 1, x / W)) * U, ph = (float)rng.NextDouble() * 6;
            for (int y = (int)(-10 * U); y < len; y++) { float xx = x + MathF.Sin(y / (50 * U) + ph) * 6 * U; front.Set((int)xx, y, dark[0.4f]); if (y % Math.Max(2, (int)(4 * U)) == 0) Brush.Beam(front, V(xx, y), V(xx + (N.H(i, y, 3) - 0.5f) * 9 * U, y + 7 * U), 1.8f * U, dark, 0.42f + 0.3f * N.H(i, y, 5), 1, y); }
        }
        Brush.Sink(front, e.Y(0.92f), H, 0x060618, 0.6f);
    }

    /// <summary>A paper lantern, lit from inside.</summary>
    static void Lantern(Sheet s, V2 at, float size)
    {
        var paper = new Ramp(0xA03C18, 0xE87828, 0xFFB450, 0xFFE8A0, 0xFFFAE0);
        for (int y = (int)(-size); y <= size * 0.8f; y++)
        {
            float t = (y + size) / (size * 1.8f), half = size * (0.62f + 0.2f * MathF.Sin(t * 2.4f)) * (t < 0.12f ? 0.72f + t * 2.3f : 1);
            for (int x = (int)-half; x <= half; x++) s.Set((int)at.X + x, (int)at.Y + y, y > size * 0.72f ? paper[0] : paper[0.34f + 0.56f * t - MathF.Abs(x) / half * 0.24f + (MathF.Abs(MathF.Abs(x) - half * 0.4f) < 0.8f ? -0.12f : 0)]);
        }
    }

    // ───────────────────────── Where the dragon sleeps ─────────────────────────

    static void Dragon(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        var light = V(0.35f, -0.9f);
        var hole = V(e.X(0.665f), e.Y(-0.04f));
        // The back of the cave, and the day falling in from above.
        var back = e.Sheet(0);
        var rock = new Ramp(0x080A18, 0x121A2C, 0x20303E, 0x3A5450, 0x6C8468, 0xB4B884);
        Brush.Rock(back, 0, 0, W, H, (_, _) => true, rock, (x, y) =>
        {
            float d = V((x - hole.X) / (240 * U), (y - hole.Y) / (330 * U)).Length();
            return 0.62f - 0.44f * MathF.Min(1.2f, d) + (N.F(x / (70 * U), y / (70 * U), 5, 3) - 0.5f) * 0.3f;
        }, light, 11, 34 * U, 1.8f);
        for (int y = 0; y < 62 * U; y++) for (int x = (int)(-90 * U); x < 90 * U; x++) { float r = V(x / (74 * U), y / (40 * U)).Length() + (N.F(x / (16 * U), y / (16 * U), 3, 3) - 0.5f) * 0.6f; if (r < 1) back.Set((int)hole.X + x, y, new Ramp(0xA8D8D0, 0xE0F4D8, 0xFFFFF0)[1 - r * 0.7f]); else if (r < 1.25f && N.H(x / 3, y / 3, 5) < 0.6f) back.Set((int)hole.X + x, y, new Ramp(0x24402C, 0x5C8C40, 0xC0DC78)[0.5f + 0.5f * N.H(x, y, 9)]); }
        Brush.Haze(back, e.Y(0.40f), e.Y(0.86f), 0x34585C, 0.5f, 7, 0.5f);
        // Pillars of stone going up into the dark.
        var pillars = e.Sheet(0.1f);
        foreach (var (f, w, k) in new[] { (0.12f, 40f, 0.36f), (0.36f, 26f, 0.44f), (0.93f, 46f, 0.40f) })
            Brush.Rock(pillars, 0, 0, W, H, (x, y) => MathF.Abs(x - e.X(f)) < (w * (0.55f + 0.9f * MathF.Pow(MathF.Abs(y / H - 0.42f) * 1.7f, 2)) + (N.F(y / (18 * U), f * 9, 3, 3) - 0.5f) * 16) * U, rock, (x, y) => k + (x - e.X(f)) / (w * U) * (f < 0.66f ? 0.16f : -0.16f) - MathF.Abs(y / H - 0.5f) * 0.3f, V(f < 0.66f ? 0.9f : -0.9f, -0.3f), 31 + (int)(f * 99), 20 * U, 2.2f);
        Brush.Rays(back, hole.X, hole.Y - 40 * U, 1.14f, 2.0f, 480 * U, 0xD8F0C8, 0.34f, 5, 7);

        // The hoard.
        var bed = e.Sheet(0.24f);
        var gold = new Ramp(0x2C1810, 0x6C3C14, 0xB87420, 0xF0B438, 0xFFE27C, 0xFFFCD8);
        float Heap(float x) { float u = (x - e.X(0.60f)) / (330 * U); return e.Y(0.905f) - 118 * U * MathF.Exp(-u * u * 2.6f) + (N.F(x / (34 * U), 3, 5, 3) - 0.5f) * 20 * U; }
        bed.Each(0, 0, W, H, (x, y) =>
        {
            float top = Heap(x);
            if (y < top) return null;
            return gold[Day(x, y) - 0.06f + (N.V(x / 2.4f, y / 1.7f, 7) - 0.5f) * 0.4f];
        });
        // Coins, coins, coins: each a small disc that catches the light in its own way.
        float Day(float x, float y) => 0.30f + MathF.Exp(-MathF.Pow((x - e.X(0.63f)) / (210 * U), 2)) * 0.34f - (y - Heap(x)) / (160 * U) * 0.36f;
        foreach (int i in Enumerable.Range(0, (int)(5200 * W / 668f)).OrderBy(i => N.H(i, 2, 3)))
        {
            float x = N.H(i, 1, 3) * W, top = Heap(x), y = top + (H - top) * N.H(i, 2, 3), rx = (2.3f + 1.7f * N.H(i, 3, 3)) * U, ry = rx * (0.36f + 0.4f * N.H(i, 4, 3)), t = Day(x, y) + (N.H(i, 5, 3) - 0.5f) * 0.44f;
            for (int yy = (int)-ry - 1; yy <= ry + 1; yy++) for (int xx = (int)-rx; xx <= rx; xx++)
            {
                float d = xx * xx / (rx * rx) + yy * yy / (ry * ry);
                if (d < 1) bed.Set((int)x + xx, (int)y + yy, gold[t + (d > 0.5f ? (yy < 0 ? 0.22f : -0.16f) : 0)]);
                else if (yy > 0 && xx * xx / (rx * rx) + (yy - 1) * (yy - 1) / (ry * ry) < 1) bed.Tint((int)x + xx, (int)y + yy, Tone.Rgb(0x3C1C0C), 0.6f);
            }
        }
        for (int i = 0; i < 15; i++) { float x = e.X(0.24f + 0.72f * (float)rng.NextDouble()); var c = (i % 4) switch { 0 => new Ramp(0x2C0C24, 0x9C2048, 0xF05870, 0xFFD0D0), 1 => new Ramp(0x0C2440, 0x2068A8, 0x68C0F0, 0xE4FFFF), 2 => new Ramp(0x0C2C20, 0x209058, 0x70E098, 0xE8FFE0), _ => new Ramp(0x281848, 0x6C3CB0, 0xB888F0, 0xF4E8FF) }; Props.Shard(bed, V(x, Heap(x) + 14 * U), V(x + (i % 3 - 1) * 3 * U, Heap(x) + 1 * U), 8 * U, c, light, 0.6f); }

        // Asleep on it, curled round.
        var scale = new Ramp(0x100E22, 0x1C2A3C, 0x24545A, 0x3C9078, 0x8CD090, 0xF0FCC0);
        var belly = new Ramp(0x3A2420, 0x8C5C34, 0xD8A858, 0xFFE8A8);
        void Coil(V2[] path, Func<float, float> thick, float tone, int seed, bool spines, float under = 0.45f)
        {
            // How far along each spot of the way is, for the pattern of its scales.
            var pts = new List<(V2 P, V2 D, float L)>();
            float len = 0;
            for (float t = 0; t < 1; t += 0.0015f)
            {
                var p = Bend(path, t);
                if (pts.Count > 0) { var d = p - pts[^1].P; if (d.Length() < 0.8f) continue; len += d.Length(); pts.Add((p, V2.Normalize(d), len)); }
                else pts.Add((p, V2.Normalize(Bend(path, 0.01f) - p), 0));
            }
            if (spines)
                for (float l = 12 * U; l < len; l += 15 * U)
                {
                    var (p, d, at) = pts.First(q => q.L >= l);
                    float r = thick(at / len), h = MathF.Min(15 * U, r * 0.62f);
                    var nrm = V(d.Y, -d.X); if (nrm.Y > 0) nrm = -nrm;
                    var tip = p + nrm * (r + h) + d * h * 0.6f;
                    Build.Poly(bed, (x, y) => scale[0.62f + (x - p.X) * 0.01f], p + nrm * r * 0.86f - d * h * 0.55f, tip, p + nrm * r * 0.86f + d * h * 0.55f);
                }
            foreach (var (p, d, at) in pts)
            {
                float r = thick(at / len);
                var nrm = V(-d.Y, d.X); if (nrm.Y < 0) nrm = -nrm;
                for (float s = -r; s <= r; s += 0.6f)
                    for (int w = 0; w < 2; w++)
                    {
                        var q = p + nrm * s + d * w * 0.6f;
                        float v = s / r, a = at / (6.4f * U), b = MathF.Asin(Math.Clamp(v, -1, 1)) * r / (5.4f * U), col = b + 0.5f * (MathF.Floor(a) % 2), fb = col - MathF.Floor(col) - 0.5f, fa = a - MathF.Floor(a);
                        float t = tone - v * 0.34f - v * v * 0.16f - (fa * fa + fb * fb * 2.2f > 0.62f ? 0.13f : 0) + (N.H((int)MathF.Floor(a), (int)MathF.Floor(col), seed) - 0.5f) * 0.1f;
                        bed.Set((int)q.X, (int)q.Y, v > under + 0.1f ? belly[t + 0.16f - (at / (7 * U) % 1 < 0.2f ? 0.2f : 0)] : scale[t]);
                    }
            }
        }
        float bx = e.X(0.62f), by = Heap(e.X(0.62f));
        // The tail goes round behind and comes forward again; then the great back; then the neck, with the head on its paws.
        Coil(new[] { V(bx + 60 * U, by - 34 * U), V(bx + 168 * U, by - 20 * U), V(bx + 190 * U, by + 42 * U), V(bx + 96 * U, by + 66 * U), V(bx - 10 * U, by + 70 * U), V(bx - 60 * U, by + 58 * U) }, t => MathF.Max(1.5f, 32 * MathF.Pow(1 - t, 0.8f)) * U, 0.40f, 5, true, 0.55f);
        Coil(new[] { V(bx + 118 * U, by + 14 * U), V(bx + 84 * U, by - 58 * U), V(bx + 6 * U, by - 74 * U), V(bx - 74 * U, by - 36 * U), V(bx - 92 * U, by + 16 * U) }, t => (30 + 34 * MathF.Sin(MathF.Min(1, 0.12f + t * 0.92f) * MathF.PI)) * U, 0.52f, 9, true, 0.62f);
        // The wing, folded along its side.
        var web = new Ramp(0x1C1024, 0x3E2034, 0x7C3C40, 0xC4704C, 0xFFC078);
        V2 joint = V(bx - 30 * U, by - 92 * U);
        var tips = new[] { V(bx + 146 * U, by - 26 * U), V(bx + 128 * U, by + 10 * U), V(bx + 92 * U, by + 30 * U), V(bx + 44 * U, by + 34 * U), V(bx + 2 * U, by + 18 * U) };
        for (int i = 0; i + 1 < tips.Length; i++)
        {
            V2 a = tips[i], b = tips[i + 1], m = (a + b) / 2 + V2.Normalize(joint - (a + b) / 2) * 15 * U;
            Build.Poly(bed, (x, y) => { float q = V2.Distance(V(x, y), joint) / (180 * U); return web[0.66f - q * 0.42f - i * 0.05f + (N.F(x / (14 * U), y / (14 * U), 3, 3) - 0.5f) * 0.2f]; }, joint, a, V2.Lerp(a, m, 0.6f), m, V2.Lerp(b, m, 0.6f), b);
        }
        foreach (var t in tips) Brush.Beam(bed, joint, t, 4.4f * U, scale, 0.62f, -1, 7);
        Brush.Beam(bed, joint, V(bx - 66 * U, by - 6 * U), 11 * U, scale, 0.54f, -1, 9);
        // Paws, then the neck coming round to lie on them.
        Coil(new[] { V(bx - 60 * U, by + 26 * U), V(bx - 110 * U, by + 40 * U), V(bx - 158 * U, by + 52 * U) }, t => (17 - 6 * t) * U, 0.44f, 13, false, 0.8f);
        for (int i = 0; i < 4; i++) { var c = V(bx - (157 - i * 5) * U, by + (46 + i * 5) * U); Brush.Beam(bed, c, c + V(-15 * U, 6 * U), 5 * U, new Ramp(0x54483C, 0xC8B890, 0xFFFCE0), 0.6f, -1, i); }
        Coil(new[] { V(bx - 82 * U, by - 8 * U), V(bx - 124 * U, by - 44 * U), V(bx - 176 * U, by - 26 * U), V(bx - 186 * U, by + 14 * U), V(bx - 164 * U, by + 26 * U) }, t => (30 - 12 * t) * U, 0.54f, 17, true, 0.6f);
        var head = V(bx - 164 * U, by + 24 * U);
        // Horns first, then the skull, the long jaw, a brow, a shut eye, a nostril.
        foreach (var (o, l) in new[] { (V(20, -15), 46f), (V(12, -20), 58f) }) { var p = head + o * U; for (int k = 0; k < 14; k++) { float t = k / 13f; var q = p + V(l / 14, -l / 26 * (1.4f - t * 2.4f)) * U; Brush.Beam(bed, p, q, MathF.Max(1.4f, 8 * (1 - t)) * U, new Ramp(0x2C2024, 0x7C6450, 0xD8C498, 0xFFFCE4), 0.55f, -1, k); p = q; } }
        void Lump(V2 c, float rx, float ry, float turn, float tone, Ramp r)
        {
            float ca = MathF.Cos(turn), sa = MathF.Sin(turn), m = MathF.Max(rx, ry);
            for (int y = (int)-m; y <= m; y++) for (int x = (int)-m; x <= m; x++)
            {
                float u = (x * ca + y * sa) / rx, v = (-x * sa + y * ca) / ry, d = u * u + v * v;
                if (d > 1) continue;
                float a = (x * ca + y * sa) / (5 * U), b = (-x * sa + y * ca) / (4.4f * U) + 0.5f * (MathF.Floor(a) % 2), fa = a - MathF.Floor(a), fb = b - MathF.Floor(b) - 0.5f;
                bed.Set((int)c.X + x, (int)c.Y + y, r[tone + (u * light.X + v * light.Y) * 0.3f - d * 0.1f - (fa * fa + fb * fb * 2.2f > 0.66f ? 0.08f : 0)]);
            }
        }
        Lump(head + V(-34, 20) * U, 37 * U, 9 * U, -0.10f, 0.42f, belly);
        Lump(head, 27 * U, 21 * U, 0.1f, 0.54f, scale);
        Lump(head + V(-35, 9) * U, 39 * U, 13.5f * U, -0.13f, 0.56f, scale);
        Lump(head + V(-62, 5) * U, 13 * U, 9 * U, -0.2f, 0.62f, scale);
        for (int k = 0; k < 60; k++) { float t = k / 59f; var p = head + V(-72 + 64 * t, 17 + 5 * MathF.Sin(t * 5)) * U; for (int q = 0; q < 1.6f * U; q++) bed.Set((int)p.X, (int)p.Y + q, scale[0.02f]); if (k % 9 == 4) for (int q = 0; q < 6 * U; q++) for (int w = 0; w < 3 * U * (1 - q / (6 * U)); w++) bed.Set((int)p.X + w, (int)p.Y + q, Tone.Rgb(0xFFF4D0)); }
        for (int k = 0; k < 40; k++) { float t = k / 39f; var p = head + V(-20 + 20 * t, -1 + 5 * MathF.Sin(t * MathF.PI)) * U; for (int q = 0; q < 2.2f * U; q++) bed.Set((int)p.X, (int)p.Y + q, scale[0]); if (t is > 0.1f and < 0.9f) bed.Set((int)p.X, (int)(p.Y - 2 * U), scale[0.9f]); }
        Brush.Beam(bed, head + V(-24, -7) * U, head + V(7, -13) * U, 6 * U, scale, 0.72f, -1, 3);
        var nose = head + V(-67, 2) * U;
        for (int y = 0; y < 3.4f * U; y++) for (int x = 0; x < 5 * U; x++) bed.Set((int)nose.X + x, (int)nose.Y + y, scale[0]);
        e.Stir(new Smoke(e, nose.X - 2 * U, nose.Y, 0xD8E4D8, 66, -20, 2, 11, 0.34f, 9));
        e.Stir(new Glitter(e, Enumerable.Range(0, 90).Select(_ => { float x = e.X(0.18f + 0.8f * (float)rng.NextDouble()); return (x, Heap(x) + (2 + 70 * (float)rng.NextDouble()) * U); }), 0xFFFCE0, 1, 1.1f, 2, 4));
        e.Stir(new Motes(e, 80, e.X(0.48f), 0, e.X(0.86f), e.Y(0.8f), (x, y) => 0.9f, 0xF4FFD8));

        // On tiptoe past the crystals comes somebody very small.
        var near = e.Sheet(0.6f);
        var dim = new Ramp(0x06070F, 0x0E1420, 0x1C2A34, 0x3C4C48, 0xB08C50);
        float Ledge(float x) => e.Y(0.90f) + (N.F(x / (40 * U), 3, 9, 3) - 0.5f) * 14 * U + 70 * U * N.Smooth(0.30f, 0.52f, x / W);
        Brush.Rock(near, 0, 0, W, H, (x, y) => y > Ledge(x), dim, (x, y) => 0.44f + 0.4f * MathF.Exp(-MathF.Pow((x - e.X(0.20f)) / (58 * U), 2) - MathF.Pow((y - Ledge(x)) / (22 * U), 2)) - (y - Ledge(x)) / (90 * U) * 0.4f, V(0.3f, -0.9f), 61, 22 * U, 0.8f);
        float gx = e.X(0.185f);
        if (e.Friend is { } friend) new Figure(near, friend, gx - 40 * U, Ledge(gx - 40 * U) + 3 * U, U * 1.2f, V(0.8f, -0.2f), 0.40f, 0x0C1828, 0.24f).Walk(0.1f, cloak: false);
        var hand = new Figure(near, e.Look, gx, Ledge(gx) + 3 * U, U * 1.2f, V(0.8f, -0.2f), 0.46f, 0x0C1828, 0.18f).Walk(0.1f, cloak: false, lantern: true);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 10 * U), (hand.X, hand.Y, 62 * U) }, 0xFFB050, 0.30f, 0.22f, 4));
        var glass = new Ramp(0x0C1838, 0x1C4470, 0x3C94B0, 0x8CE4DC, 0xF0FFF4);
        Props.Cluster(near, e.X(0.055f), e.Y(0.945f), 74 * U, -MathF.PI / 2 + 0.2f, glass, V(0.7f, -0.6f), rng, 8, 0.5f);
        e.Stir(new Flicker(new[] { (e.X(0.055f), e.Y(0.86f), 60 * U) }, 0x40B0D0, 0.22f, 0.1f, 1));

        var front = e.Sheet(1);
        var black = new Ramp(0x030409, 0x080B14, 0x121B26, 0x24343A);
        // Stone teeth above and below.
        Brush.Rock(front, 0, 0, W, H, (x, y) =>
        {
            float u = (float)x / W, tooth = MathF.Pow(MathF.Abs(N.V(x / (21 * U), 1, 5) - 0.5f) * 2, 1.5f) * 58 * U;
            float over = 118 * U * N.Smooth(0.34f, -0.05f, u) + 104 * U * N.Smooth(0.84f, 1.05f, u) + 4 * U, under = 34 * U * N.Smooth(0.16f, 0, u) + 84 * U * N.Smooth(0.74f, 1.04f, u);
            return y < over + (over > 12 * U ? tooth : 0) || y > H - under - (under > 12 * U ? tooth * 0.5f : 0);
        }, black, (_, _) => 0.42f, light, 81, 26 * U, 1.8f);
    }

    /// <summary>A soft way through some points.</summary>
    static V2 Bend(V2[] p, float t)
    {
        float at = Math.Clamp(t, 0, 0.9999f) * (p.Length - 1);
        int i = (int)at;
        float f = at - i;
        V2 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
        return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
    }

    // ───────────────────────── Balloons over the valley ─────────────────────────

    static void Balloons(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.60f);
        var toSun = V(-0.80f, -0.45f);
        var sun = V(e.X(0.10f), hz - 26 * U);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x4C8CCC, 0x74ACDC, 0xA4CCE4, 0xD4E0DC, 0xFCE8C8, 0xFFE4AC), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 190 * U, 0xFFF4C8, 0.8f);
        Brush.Streaks(sky, e.Y(0.02f), e.Y(0.30f), new Ramp(0xA8C4E0, 0xD4E0E8, 0xFFF4E4, 0xFFFFFF), 14, 0.30f, 1, 180 * U, 8 * U);
        Brush.Disc(sky, sun.X, sun.Y, 12 * U, 0xFFFFF4, 0xFFF4C0, 70 * U, 0.8f);
        var far = e.Sheet(0.05f);
        Brush.Peaks(far, Brush.Range(hz + 4 * U, 13, 0.5f, (e.X(0.24f), 54 * U, 120 * U), (e.X(0.42f), 84 * U, 150 * U), (e.X(0.58f), 62 * U, 120 * U), (e.X(0.80f), 96 * U, 170 * U), (e.X(0.97f), 70 * U, 130 * U)), H, new Ramp(0x7C94BC, 0x9CACC4, 0xC4C4C8, 0xF4DCC4), new Ramp(0xA4B8D8, 0xD4DCE8, 0xFFF4E4), toSun, 9, hz - 44 * U, 32 * U, 0.55f);
        Brush.Haze(far, hz - 40 * U, hz + 20 * U, 0xFCE8D0, 0.6f, 3, 0.4f);
        var land = e.Sheet(0.12f);
        float vb = e.Y(0.93f);
        Brush.Slope(land, Brush.Ridge(hz - 4 * U, 7 * U, 120 * U, 6), hz + 10 * U, new Ramp(0x6C9084, 0x94AC88, 0xD0CC9C), (x, y) => 0.5f, rng, 2, 5, 0.2f);
        Brush.Fields(land, hz, vb, e.X(0.5f), 22 * U, new[]
        {
            new Ramp(0x3C6434, 0x64983C, 0xA0CC54, 0xE0F08C), new Ramp(0x7C6C2C, 0xC0A440, 0xF0D868, 0xFFF4AC), new Ramp(0x2C5438, 0x4C8448, 0x84B45C, 0xD0E08C), new Ramp(0x8C5448, 0xC88C64, 0xF0C08C, 0xFFE4B8), new Ramp(0x54407C, 0x8C68AC, 0xC49CD0, 0xF4D4E4),
        }, new Ramp(0x1C3C34, 0x34603C, 0x64904C, 0xB8CC74), (x, y) => 0.45f + 0.5f * N.F(x / (130 * U), y / (30 * U), 7, 3), 9, 58 * U, 0xF0E0CC, 0.8f);
        // A river winding through, bright as tin.
        for (float t = 0; t < 1; t += 0.0016f)
        {
            float x = e.X(0.52f + 0.16f * MathF.Sin(t * 6.5f) * (0.3f + t) + 0.1f * t), y = hz + 5 * U + (vb - hz) * 0.78f * t * t, half = (1.4f + 11 * t * t) * U * 1.4f;
            for (int k = (int)-half; k <= half; k++) land.Set((int)x + k, (int)y, new Ramp(0x7CACD0, 0xC0E0EC, 0xFFFFF4)[0.5f + (N.V((x + k) / 8f, y / 1.3f, 5) - 0.5f) + (MathF.Abs(k) > half - 1.4f ? -0.4f : 0)]);
        }
        foreach (var (tx, ty) in Enumerable.Range(0, 120).Select(_ => ((float)rng.NextDouble() * W, hz + MathF.Pow((float)rng.NextDouble(), 1.3f) * (vb - hz) * 0.8f)).OrderBy(p => p.Item2))
        { float d = (ty - hz) / (vb - hz); Brush.FarTree(land, tx, ty, (2.4f + 10 * d) * U, new Ramp(0x1C4034, 0x34643C, 0x6C9C48, 0xC4DC74).Through(0xE8E0CC, 0.5f * MathF.Exp(-d * 4)), toSun, rng); }
        for (int i = 0; i < 16; i++) { float x = e.X(0.675f) + (float)(rng.NextDouble() + rng.NextDouble() - 1) * 56 * U, y = hz + (26 + 13 * (float)rng.NextDouble()) * U; Build.Cottage(land, x, y, (8 + 3 * (float)rng.NextDouble()) * U, Build.Plaster, Build.Tiles, -1, 0.56f, false, rng); }
        e.Stir(new MistBanks(e, 9, hz + 2 * U, hz + 46 * U, 0xFFF8E8, 0.20f, 4, 44));

        // The balloons, the far ones first.
        var kinds = new[]
        {
            new[] { new Ramp(0x6C1C2C, 0xC03C38, 0xF07850, 0xFFC890), new Ramp(0xA89078, 0xF0DCB8, 0xFFF8E0) },
            new[] { new Ramp(0x1C3C74, 0x3470B0, 0x68B0E0, 0xD0F0FC), new Ramp(0xA87820, 0xF0B838, 0xFFE888) },
            new[] { new Ramp(0x94500C, 0xE8902C, 0xFFC858, 0xFFF0B0), new Ramp(0x7C2430, 0xD05048, 0xFFA080) },
            new[] { new Ramp(0x1C5444, 0x389070, 0x80CC98, 0xE0F8D0), new Ramp(0xA89C80, 0xF4ECC8, 0xFFFFF0) },
            new[] { new Ramp(0x4C2870, 0x8450A8, 0xC090D8, 0xF4DCFC), new Ramp(0xB0608C, 0xF0A0B8, 0xFFE0E4) },
        };
        void One(float x, float y, float r, int kind, float air, float depth, int seed)
        {
            var on = new Sheet((int)(r * 2) + 6, (int)(r * 3.4f) + 4, 0);
            Balloon(on, on.W / 2f, 2, r, kinds[kind].Select(k => k.Through(0xE8E8E4, air)).ToArray(), toSun, seed, air);
            if (e.Sheets[^1].Depth != depth) e.Sheet(depth);
            float slow = 0.25f + 0.1f * N.H(seed, 1, 3), wide = MathF.Max(3, r * 0.25f);
            e.Stir(new Frames(x - on.W / 2f, y, on.W, on.H, new[] { e.Colour(on) }, 1) { Drift = t => V(MathF.Sin(t * slow * 0.6f + seed) * wide * 1.4f, MathF.Sin(t * slow + seed * 2) * wide) });
        }
        One(e.X(0.500f), e.Y(0.300f), 11 * U, 1, 0.45f, 0.13f, 3);
        One(e.X(0.325f), e.Y(0.385f), 9 * U, 2, 0.50f, 0.13f, 5);
        One(e.X(0.905f), e.Y(0.340f), 14 * U, 4, 0.38f, 0.13f, 7);
        One(e.X(0.590f), e.Y(0.110f), 21 * U, 3, 0.24f, 0.16f, 9);
        One(e.X(0.240f), e.Y(0.090f), 27 * U, 2, 0.15f, 0.2f, 11);
        One(e.X(0.770f), e.Y(0.030f), 62 * U, 0, 0.02f, 0.3f, 13);
        One(e.X(0.420f), e.Y(0.190f), 36 * U, 1, 0.08f, 0.32f, 15);
        e.Stir(new Birds(e, 7, e.X(0.62f), e.Y(0.44f), 90 * U, 0x4C6484, across: true));

        // The hilltop they're watched from: grass, flowers, a blanket with a picnic on it.
        var hill = e.Sheet(0.6f);
        var grass = new Ramp(0x143028, 0x245430, 0x4C8838, 0x90BC4C, 0xDCE880, 0xFFFCC0);
        float Top(float x) { float u = x / W; return e.Y(0.845f) + 30 * U * MathF.Pow((u - 0.36f) * 1.9f, 2) + (N.V(x / (34 * U), 3, 5) - 0.5f) * 7 * U; }
        Brush.Slope(hill, Top, H, grass, (x, y) => 0.62f - (y - Top(x)) / (110 * U) * 0.4f + (N.F(x / (26 * U), y / (7 * U), 8, 3) - 0.5f) * 0.34f, rng, 2, 6, 0.12f);
        Brush.Grass(hill, x => Top(x) + 2 * U, H, 5 * U, 14 * U, grass, (x, y) => 0.70f - (y - Top(x)) / (120 * U) * 0.4f + (N.V(x / (20 * U), y / (9 * U), 6) - 0.5f) * 0.3f, rng, 0.14f, 0.5f);
        var cloth = V(e.X(0.575f), e.Y(0.900f));
        for (int y = 0; y < 17 * U; y++) for (int x = (int)(-40 * U); x < 40 * U; x++) { float sl = x + y * 0.8f; if (MathF.Abs(sl) > 33 * U) continue; bool a = ((int)MathF.Floor((sl + 99 * U) / (6 * U)) + (int)(y / (3.4f * U))) % 2 == 0; hill.Set((int)cloth.X + x, (int)cloth.Y + y, (a ? new Ramp(0x7C1C28, 0xD04840, 0xFF9070) : new Ramp(0xB8A890, 0xF4ECD8, 0xFFFFFF))[0.62f - y / (60 * U)]); }
        for (int y = 0; y < 10 * U; y++) for (int x = (int)(-9 * U); x < 9 * U; x++) hill.Set((int)(cloth.X + 14 * U) + x, (int)(cloth.Y + 6 * U) - y, new Ramp(0x4C2C18, 0x9C683C, 0xE0B070)[0.5f + ((x / 2 + y / 2) % 2 == 0 ? 0.2f : -0.1f)]);
        Build.Cat(hill, cloth.X - 14 * U, cloth.Y + 9 * U, 0.95f * U, new Ramp(0x2C2830, 0x6C6470, 0xB4A8B0, 0xF8F0F0), 0.55f, toSun, false);
        float px = e.X(0.435f);
        if (e.Friend is { } friend) new Figure(hill, friend, px - 40 * U, Top(px - 40 * U) + 6 * U, U * 1.5f, toSun, 0.50f, 0x8CA49C, 0.08f).Side(wave: true);
        new Figure(hill, e.Look, px, Top(px) + 6 * U, U * 1.5f, toSun, 0.52f, 0x8CA49C, 0.06f).Side(wave: true);

        var front = e.Sheet(1);
        var dark = new Ramp(0x0A2020, 0x143830, 0x285C38, 0x5C9040, 0xC0D468);
        float Edge(float x) => e.Y(0.985f) - 40 * U * N.Smooth(0.22f, -0.02f, x / W) - 48 * U * N.Smooth(0.68f, 1.02f, x / W) + (N.V(x / (26 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, dark, (x, y) => 0.12f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 24 * U, 22 * U, 50 * U, dark, (x, y) => 0.70f - (y - Edge(x)) / H * 3, rng, 0.18f, 0.7f);
        for (int i = 0; i < 70; i++)
        {
            float f = (float)rng.NextDouble(), x = i % 2 == 0 ? e.X(0.24f * f - 0.02f) : e.X(0.66f + 0.36f * f), y = Edge(x) + 8 * U, h = (28 + 34 * (float)rng.NextDouble()) * U, bend = ((float)rng.NextDouble() - 0.4f) * 0.5f;
            Brush.Blade(front, x, y, h, bend, dark, 0.6f);
            Brush.Rose(front, x + bend * h * 0.62f, y - h * 0.95f, (3 + 2.4f * (float)rng.NextDouble()) * U, (i % 5) switch { 0 or 1 => new Ramp(0x7C1820, 0xD83C30, 0xFF8458, 0xFFD0A0), 2 => new Ramp(0x9CA8C0, 0xF0F4F4, 0xFFFFFF), 3 => new Ramp(0x34449C, 0x6480D8, 0xB0C8F8), _ => new Ramp(0xB07410, 0xF8C030, 0xFFF090) }, toSun, rng, 0.6f);
        }
        Brush.Sink(front, e.Y(0.92f), H, 0x0A2020, 0.5f);
    }

    /// <summary>A hot-air balloon, its top at y: gores in two colours, a skirt, ropes, and a basket with somebody in it.</summary>
    static void Balloon(Sheet s, float cx, float y, float r, Ramp[] cloth, V2 light, int seed, float air)
    {
        float mouth = r * 2.42f;
        const int gores = 12;
        for (int yy = 0; yy < mouth; yy++)
        {
            float half = yy < r ? MathF.Sqrt(r * r - (r - yy) * (r - yy)) : r * (1 - 0.80f * MathF.Pow((yy - r) / (mouth - r), 1.75f));
            for (int xx = (int)-half; xx <= half; xx++)
            {
                float u = xx / (half + 0.01f), turn = MathF.Asin(Math.Clamp(u, -1, 1)) / MathF.PI + 0.5f, g = turn * gores / 2, f = g - MathF.Floor(g);
                float v = (yy - r) / r;
                bool belt = yy > r * 0.86f && yy < r * 1.22f;
                int which = belt ? ((int)MathF.Floor(g * 2) + (int)(yy / (r * 0.18f))) % 2 : (int)MathF.Floor(g) % 2;
                float t = 0.52f + u * light.X * 0.36f + Math.Clamp(v, -1, 1) * light.Y * 0.34f - u * u * 0.10f - (f < 0.10f ? 0.10f : 0);
                s.Set((int)cx + xx, (int)y + yy, cloth[which][t]);
            }
        }
        float by = y + mouth + r * 0.46f, bw = MathF.Max(2, r * 0.24f), bh = MathF.Max(2, r * 0.30f);
        var rope = Tone.Mix(Tone.Rgb(0x3C2C28), Tone.Rgb(0xE8E8E4), air);
        foreach (float q in new[] { -1f, 1f }) Props.Line(s, V(cx + q * r * 0.19f, y + mouth), V(cx + q * bw * 0.94f, by), rope, 1, 1);
        var basket = new Ramp(0x3C2010, 0x8C5830, 0xD09C5C, 0xFFDCA0).Through(0xE8E8E4, air);
        if (r > 14)
        {
            // A head or two over the rim, and the flame.
            for (int i = 0; i < 2; i++) for (int yy = 0; yy < r * 0.17f; yy++) for (int xx = 0; xx < r * 0.12f; xx++) s.Set((int)(cx + (i == 0 ? -0.15f : 0.05f) * r + xx), (int)(by - r * 0.16f + yy), yy < r * 0.06f ? Tone.Rgb(i == 0 ? 0x8C3C2Cu : 0x5C3C24) : Tone.Rgb(0xF0C09C));
            for (int yy = 0; yy < r * 0.16f; yy++) for (int xx = (int)(-r * 0.03f); xx <= r * 0.03f; xx++) s.Set((int)cx + xx, (int)(y + mouth + r * 0.04f + yy), Tone.Rgb(yy < r * 0.06f ? 0xFFF8C0u : 0xFFA840));
        }
        for (int yy = 0; yy < bh; yy++) for (int xx = (int)-bw; xx <= bw; xx++) s.Set((int)cx + xx, (int)by + yy, basket[yy < MathF.Max(1, bh * 0.16f) ? 0.84f : 0.48f + xx / bw * light.X * 0.2f + ((xx + yy) % 3 == 0 ? -0.14f : 0)]);
    }
}
