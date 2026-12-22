using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>The pictures of wild places: gorges, water, woods and mountains.</summary>
public static partial class Scenery
{
    // ───────────────────────── The castle over the falls ─────────────────────────

    static void Castle(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.62f);
        var toSun = V(-0.8f, -0.35f);
        var sun = V(e.X(0.20f), e.Y(0.47f));

        // A storm going over at sunset: heavy cloud above, a burning gap under it.
        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz, new Ramp(0x1C1C3A, 0x2A2850, 0x443662, 0x7A4A6A, 0xC46A62, 0xF49A5C, 0xFFD084, 0xFFF0B8), 23, U * 1.25f, 0.55f, 0.02f, sun, 1.1f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xC87868));
        Brush.Glow(sky, sun.X, sun.Y, 250 * U, 110 * U, 0xFFE8A0, 0.8f);
        Brush.Streaks(sky, e.Y(0.34f), e.Y(0.60f), new Ramp(0x6A4668, 0xB0606A, 0xF4905C, 0xFFDC94), 33, 0.40f, 1, 120 * U, 7 * U);
        Brush.Disc(sky, sun.X, sun.Y, 12 * U, 0xFFFDE8, 0xFFE8A0, 60 * U, 0.8f);
        Brush.Rays(sky, sun.X, sun.Y, -2.6f, -0.4f, 380 * U, 0xFFC878, 0.3f, 8, 5);

        var far = e.Sheet(0.12f);
        Brush.Peaks(far, Brush.Range(hz + 6 * U, 5, 0.5f, (e.X(0.04f), 90 * U, 150 * U), (e.X(0.36f), 74 * U, 120 * U), (e.X(0.50f), 118 * U, 130 * U), (e.X(0.62f), 80 * U, 120 * U), (e.X(0.98f), 96 * U, 150 * U)), H, new Ramp(0x4A3A5C, 0x7A5068, 0xB46A68, 0xEC9A70), new Ramp(0x6A5878, 0xB07C84, 0xF4B490, 0xFFE4B8), toSun, 5, hz - 58 * U, 30 * U, 0.5f);
        Brush.Haze(far, hz - 40 * U, H, 0xE88A68, 0.5f, 5, 0.4f);
        var mid = e.Sheet(0.2f);
        Brush.Slope(mid, x => hz - 6 * U - 26 * U * N.F(x / (70 * U), 2, 14, 4) + 40 * U * N.Smooth(0.3f, 0.55f, x / W), H, new Ramp(0x2E2A44, 0x4C3C54, 0x7C5260, 0xB8706A), (x, y) => 0.75f - (y - hz + 20 * U) / (150 * U) - x / W * 0.24f, rng, 3, 7, 0.2f);
        var pines = new Ramp(0x1E2036, 0x32304A, 0x54445A, 0x8A5C60);
        for (int i = 0; i < 90; i++) { float x = (float)rng.NextDouble() * W; Brush.Spruce(mid, x, hz + (-8 + 50 * (float)rng.NextDouble()) * U + 30 * U * N.Smooth(0.3f, 0.55f, x / W), (12 + 14 * (float)rng.NextDouble()) * U, pines, toSun, i); }
        Brush.Haze(mid, hz, H, 0xD08070, 0.36f, 9, 0.5f);

        // The crag the castle stands on, and the cliff on this side of the gorge.
        var crag = e.Sheet(0.35f);
        var rock = new Ramp(0x100E1C, 0x241E30, 0x443446, 0x74525A, 0xB87C64, 0xF4BC80);
        void Cliff(Sheet s, Func<float, float> top, Func<float, float> inner, int seed, float tone, int side)
        {
            float Edge(float y) => inner(y) + (N.R(3, y / (22 * U), seed, 3) - 0.5f) * 30 * U;
            Brush.Rock(s, 0, 0, W, H, (x, y) => y >= top(x) && (side > 0 ? x >= Edge(y) : x <= Edge(y)), rock, (x, y) =>
            {
                float face = MathF.Abs(x - Edge(y));
                return tone + 0.16f * MathF.Exp(-face / (16 * U)) * (side > 0 ? 1 : -0.4f) - (y - e.Y(0.45f)) / H * 0.42f + (N.F(x / (60 * U), y / (90 * U), seed + 3, 2) - 0.5f) * 0.3f;
            }, toSun, seed, 21 * U, 1.7f);
            // Grass and moss along the top and on ledges.
            for (int x = 0; x < W; x++)
            {
                int ty = (int)top(x), n = (int)((3 + 7 * N.V(x / (9 * U), 1, seed)) * U);
                for (int y = ty; y < ty + n; y++) if (s.Has(x, y)) s.Set(x, y, new Ramp(0x1C2424, 0x3C4430, 0x7A6A3C, 0xD0A050)[tone + 0.16f - (y - ty) / (float)n * 0.4f + (N.H(x, y, seed) - 0.5f) * 0.24f]);
            }
        }
        float CragTop(float x) => e.Y(0.475f) + 26 * U * MathF.Pow(MathF.Abs(x / W - 0.77f) / 0.2f, 2) + (N.V(x / (13 * U), 3, 5) - 0.5f) * 8 * U;
        Cliff(crag, CragTop, y => e.X(0.60f) + 10 * U * MathF.Sin(y / (40 * U)) - (y - e.Y(0.5f)) * 0.14f, 21, 0.42f, 1);
        // Water comes out of the rock under the walls and falls into the gorge, over a ledge on its way.
        void Water(float x, float y0, float ledge, float w0, float w1)
        {
            for (int y = (int)(-w0 * 0.9f); y < 3 * U; y++) for (int q = (int)(-w0 * 0.8f); q <= w0 * 0.8f; q++) if (y > 0 || q * q + y * y < w0 * w0 * 0.64f) crag.Set((int)x + q, (int)y0 + y, rock[MathF.Abs(q) > w0 * 0.64f || q * q + y * y > w0 * w0 * 0.42f && y < 0 ? 0.5f : 0.02f]);
            var r = new Ramp(0x6A6A90, 0xB0A0B0, 0xF0CEB4, 0xFFF4DC);
            void Sheet_(float cx, float a, float b, float wa, float wb)
            {
                for (int y = (int)a; y < b; y++)
                {
                    float k = (y - a) / (b - a), w = (wa + (wb - wa) * MathF.Sqrt(k)) / 2;
                    for (int q = (int)-w; q <= w; q++)
                    {
                        float ragged = MathF.Abs(q) / (w + 0.1f) + (N.V(q / 1.5f, y / (9 * U), 6) - 0.5f) * 0.5f;
                        if (ragged < 1) crag.Set((int)cx + q, y, r[0.70f + (N.V(q / 1.3f, y / (16 * U), 4) - 0.5f) * 0.9f - MathF.Abs(q) / (w + 1) * 0.2f - k * 0.1f]);
                    }
                }
                e.Stir(new Fall(e, cx, a, b, wa, wb, 0xFFF4E4));
            }
            Sheet_(x, y0, ledge, w0, w0 * 1.25f);
            Brush.Rock(crag, (int)(x - w1), (int)ledge, (int)(x + w1), (int)(ledge + 9 * U), (q, y) => MathF.Abs(q - x) < w1 * (1 - (y - ledge) / (30 * U)), rock, (_, _) => 0.52f, toSun, 9, 9 * U, 0.7f);
            Sheet_(x + 3 * U, ledge, H, w1 * 0.9f, w1 * 1.9f);
        }
        // The castle.
        var wall = new Ramp(0x1C1828, 0x3A3040, 0x6A5058, 0xA87868, 0xE8AC7C, 0xFFE0A8);
        var roof = new Ramp(0x14142A, 0x2A2844, 0x4A3E5C, 0x86586A, 0xD08670);
        float B(float x) => CragTop(e.X(x)) + 6 * U;
        Build.Tower(crag, e.X(0.815f), B(0.815f) - 30 * U, 30 * U, 118 * U, wall, 0.44f, -1, 3, true, roof, 0.6f);
        Build.Tower(crag, e.X(0.765f), B(0.765f) - 24 * U, 24 * U, 86 * U, wall, 0.46f, -1, 5, true, roof, 0.6f);
        Build.Curtain(crag, e.X(0.745f), e.X(0.87f), B(0.75f) - 8 * U, B(0.86f) - 8 * U, 52 * U, wall, 0.44f, 9, 4 * U);
        Build.Tower(crag, e.X(0.875f), B(0.875f), 26 * U, 84 * U, wall, 0.42f, -1, 7, true, roof, 0.5f);
        Build.Curtain(crag, e.X(0.665f), e.X(0.92f), B(0.67f), B(0.90f), 32 * U, wall, 0.46f, 11, 4 * U);
        Build.Tower(crag, e.X(0.925f), B(0.925f) + 4 * U, 24 * U, 62 * U, wall, 0.40f, -1, 13, false, null, 0.5f);
        // The gatehouse at the bridge's end.
        Build.Tower(crag, e.X(0.638f), B(0.64f) + 8 * U, 23 * U, 72 * U, wall, 0.5f, -1, 15, true, roof, 0.5f);
        Build.Tower(crag, e.X(0.693f), B(0.69f) + 8 * U, 23 * U, 72 * U, wall, 0.48f, -1, 17, true, roof, 0.5f);
        Build.Curtain(crag, e.X(0.645f), e.X(0.69f), B(0.65f) + 6 * U, B(0.69f) + 6 * U, 46 * U, wall, 0.46f, 19, 4 * U);
        var gate = V(e.X(0.6655f), B(0.66f) + 7 * U);
        for (int y = 0; y < 26 * U; y++)
            for (int x = (int)(-9 * U); x <= 9 * U; x++)
                if (y < 17 * U || x * x + (y - 17 * U) * (y - 17 * U) < 81 * U * U) crag.Set((int)gate.X + x, (int)gate.Y - y, y > 15 * U && (x + 40 * U) % (4 * U) < 1.2f ? Build.Iron[0.2f] : Tone.Mix(Tone.Rgb(0x2A1420), Build.Lit, 0.2f + 0.5f * MathF.Max(0, 1 - MathF.Sqrt(x * x + (y - 8 * U) * (y - 8 * U)) / (13 * U))));
        Water(e.X(0.775f), e.Y(0.575f), e.Y(0.70f), 11 * U, 17 * U);
        Water(e.X(0.905f), e.Y(0.61f), e.Y(0.76f), 7 * U, 10 * U);
        // Flags on the towers.
        foreach (var (fx, fy, c, s) in new[] { (0.815f, B(0.815f) - 30 * U - 170 * U, 0xE0483Cu, 1f), (0.638f, B(0.64f) + 8 * U - 112 * U, 0xE0483Cu, 0.8f), (0.693f, B(0.69f) + 8 * U - 112 * U, 0xE0483Cu, 0.8f) })
            e.Stir(Pennant(e, e.X(fx), Math.Max(2 * U, fy), 22 * U * s, 9 * U * s, c));
        // The bridge: tall arches over the gorge.
        var span = e.Sheet(0.42f);
        float by = gate.Y + 1, bx0 = e.X(0.19f), bx1 = e.X(0.668f);
        float Deck(float x) => by - 9 * U * MathF.Sin(MathF.PI * Math.Clamp((x - bx0) / (bx1 - bx0), 0, 1)) + 22 * U * MathF.Pow(1 - Math.Clamp((x - bx0) / (bx1 - bx0), 0, 1), 1.6f);
        const int arches = 5;
        Brush.Masonry(span, (int)bx0, (int)(by - 20 * U), (int)bx1, H, (x, y) =>
        {
            float d = Deck(x);
            if (y < d) return false;
            float u = (x - bx0) / (bx1 - bx0) * arches, f = u - MathF.Floor(u) - 0.5f, w = 0.39f, spring = d + 44 * U;
            if (y > spring) return MathF.Abs(f) > w;
            float r = MathF.Abs(f) / w;
            return r >= 1 || y < spring - 34 * U * MathF.Sqrt(1 - r * r);
        }, wall, (x, y) =>
        {
            float u = (x - bx0) / (bx1 - bx0) * arches, f = u - MathF.Floor(u) - 0.5f;
            return 0.44f + (f > 0.39f ? 0.18f : f < -0.42f ? -0.06f : 0) - (y - Deck(x)) / H * 0.6f + (y - Deck(x) < 5 * U ? 0.14f : 0);
        }, 23, 4.6f * U, 9 * U, 0.2f, -1, (x, y) => (x, y - Deck(x)));
        for (int x = (int)bx0; x < bx1; x++) for (int k = 0; k < 6 * U; k++) if (k < 4 * U || (x / (int)Math.Max(1, 3 * U)) % 2 == 0) span.Set(x, (int)(Deck(x) - k), wall[0.56f + (k > 5 * U ? 0.14f : 0) - k * 0.004f]);
        Brush.Sink(span, e.Y(0.66f), H, 0x5A4058, 0.55f, 0.8f);
        Brush.Sink(crag, e.Y(0.68f), H, 0x5A4058, 0.5f, 0.8f);
        e.Stir(new MistBanks(e, 12, e.Y(0.80f), e.Y(1.0f), 0xF0B49C, 0.16f, 6, 46));
        e.Stir(new Birds(e, 8, e.X(0.50f), e.Y(0.30f), 150 * U, 0x241E34));
        var lit = new List<(float, float, float)> { (gate.X, gate.Y - 9 * U, 26 * U) };
        e.Stir(new Flicker(lit, 0xFFA040, 0.3f, 0.2f, 3));

        // This side: the cliff the bridge starts from, the farmer setting out over it.
        var near = e.Sheet(0.7f);
        float Top(float x) => e.Y(0.735f) - 30 * U * N.Smooth(0.16f, 0.02f, x / W) + 34 * U * MathF.Pow(MathF.Max(0, x / W - 0.13f) / 0.2f, 2) + (N.V(x / (12 * U), 5, 3) - 0.5f) * 6 * U;
        Cliff(near, Top, y => e.X(0.27f) - (y - e.Y(0.72f)) * 0.3f, 41, 0.46f, -1);
        var turf = new Ramp(0x141420, 0x282832, 0x4A4234, 0x8C6A3C, 0xE8AC5C);
        Brush.Grass(near, x => Top(x) + 2 * U, e.Y(0.80f), 5 * U, 10 * U, turf, (x, y) => 0.7f - (y - Top(x)) / (50 * U), rng, 0.4f, 0.7f, (x, y) => x < e.X(0.27f));
        float px = e.X(0.215f);
        if (e.Friend is { } friend)
        {
            // (Out on the ledge, clear of the leaves.)
            float fx = px + 27 * U;
            new Figure(near, friend, fx, Top(fx) + 3 * U, U * 1.06f, V(-0.9f, -0.2f), 0.45f, 0x3A2844, 0.22f).Stand(cloak: true, wind: 1.2f);
        }
        new Figure(near, e.Look, px, Top(px) + 3 * U, U * 1.06f, V(-0.9f, -0.2f), 0.44f, 0x3A2844, 0.24f).Walk(1.3f, cloak: true, staff: true);
        // A pine that has held on to the edge for a hundred years.
        var front = e.Sheet(1);
        var bark = new Ramp(0x08070E, 0x161220, 0x2A2028, 0x523830, 0xA06A44);
        var needles = new Ramp(0x08101A, 0x101E26, 0x1E3430, 0x3C5038, 0x807C44, 0xE0B468);
        Oak(e, front, V(e.X(-0.01f), e.Y(1.02f)), 340 * U, bark, needles, new Random(12), toSun, 0.78f, 1, 0.8f, 0, 0.8f);
        float Edge(float x) => e.Y(0.93f) - 60 * U * N.Smooth(0.30f, 0.0f, x / W) + 26 * U * N.Smooth(0.3f, 0.6f, x / W) + (N.V(x / (22 * U), 6, 4) - 0.5f) * 12 * U;
        var shade = new Ramp(0x08070E, 0x14121E, 0x242430, 0x443C38, 0x88684A);
        Brush.Slope(front, x => Edge(x) + 3 * U, H, shade, (x, y) => 0.14f, rng, 3, 8, 0.1f);
        Brush.Grass(front, Edge, H + 20 * U, 14 * U, 34 * U, shade, (x, y) => 0.6f - (y - Edge(x)) / H * 3, rng, 0.5f, 0.8f);
        Brush.Sink(front, e.Y(0.87f), H, 0x0A0814, 0.6f);
    }

    /// <summary>A long flag streaming from a pole.</summary>
    static Frames Pennant(Easel e, float x, float y, float len, float high, uint colour)
    {
        const int n = 16;
        int w = (int)len + 3, h = (int)(high * 2.2f) + 4;
        var r = Ramp.Of(Highmeadow.Engine.ColorX.Hex(colour));
        var all = new Microsoft.Xna.Framework.Color[n][];
        for (int f = 0; f < n; f++)
        {
            var s = new Sheet(w, h, 0);
            for (int q = 0; q < h; q++) s.Set(0, q, Build.Iron[0.5f]);
            for (int a = 1; a < len; a++)
            {
                float u = a / len, wave = MathF.Sin(u * 7 - f / (float)n * MathF.Tau) * u * high * 0.34f, half = high * 0.5f * (1 - u * 0.75f), slope = MathF.Cos(u * 7 - f / (float)n * MathF.Tau);
                for (float q = -half; q <= half; q++) s.Set(a, (int)(high * 0.75f + wave + u * high * 0.3f + q), r[0.56f - slope * 0.24f - q / high * 0.14f]);
            }
            all[f] = e.Colour(s);
        }
        return new Frames(x, y, w, h, all, 13);
    }

    // ───────────────────────── Early bite ─────────────────────────

    static void Lake(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float shore = e.Y(0.53f);
        var toSun = V(0.85f, -0.35f);
        var sun = V(e.X(0.70f), shore - 24 * U);

        var sky = e.Sheet(0);
        Brush.Sky(sky, shore, new Ramp(0x4C6C9C, 0x7088B4, 0xA8A0C0, 0xE8B4B0, 0xFFD0A4, 0xFFEFC0), 7, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 260 * U, 130 * U, 0xFFF4C0, 0.85f);
        Brush.Streaks(sky, e.Y(0.02f), e.Y(0.40f), new Ramp(0x8A88B4, 0xC09AB4, 0xF4B4AC, 0xFFDCB4, 0xFFF6DC), 41, 0.46f, 1, 140 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 9 * U, 0xFFFFF0, 0xFFF0B8, 50 * U, 0.8f);
        var hills = e.Sheet(0);
        Brush.Peaks(hills, Brush.Range(shore + 4 * U, 23, 0.55f, (e.X(-0.02f), 92 * U, 170 * U), (e.X(0.12f), 122 * U, 130 * U), (e.X(0.27f), 166 * U, 190 * U), (e.X(0.40f), 126 * U, 140 * U), (e.X(0.53f), 78 * U, 140 * U), (e.X(0.84f), 66 * U, 130 * U), (e.X(0.98f), 104 * U, 150 * U)), shore, new Ramp(0x586A94, 0x7C84A8, 0xB49CB0, 0xF0C0AC), new Ramp(0x8494BC, 0xC0B4CC, 0xFFD4C4, 0xFFF6E4), toSun, 11, shore - 66 * U, 34 * U, 0.48f);
        Brush.Haze(hills, shore - 60 * U, shore + 30 * U, 0xF8D0BC, 0.62f, 4, 0.4f);
        var woods = e.Sheet(0);
        var fir = new Ramp(0x24384C, 0x3C5464, 0x627884, 0xA0A09A, 0xE8C8A8);
        for (int i = 0; i < 130; i++)
        {
            float x = (float)rng.NextDouble() * W, u = x / W, back = 0.5f + 0.5f * N.V(x / (60 * U), 3, 8);
            if (u is > 0.55f and < 0.80f && rng.NextDouble() < 0.8) continue;
            Brush.Spruce(woods, x, shore + 1, (14 + 40 * back * (float)rng.NextDouble()) * U, fir.Through(0xE8C0B4, 0.3f * (float)rng.NextDouble()), toSun, i);
        }
        Brush.Slope(woods, x => shore - 3 * U - 3 * U * N.V(x / (20 * U), 4, 2), shore + 1, new Ramp(0x2C4454, 0x4C6468, 0x8C9080), (x, y) => 0.5f, rng, 2, 4, 0.3f);
        Brush.Haze(woods, shore - 24 * U, shore + 14 * U, 0xFCDCC8, 0.55f, 7, 0.5f);

        // The lake, as still as glass.
        var lake = e.Sheet(0.05f);
        Brush.Water(lake, new[] { sky, hills, woods }, shore, H, new Ramp(0xF0C4B0, 0xB0A4BC, 0x6C88A8, 0x3C6484, 0x244C68), 5, 0.6f, 0.66f, null, 0.92f);
        for (int y = (int)shore; y < H; y++)
        {
            float d = (y - shore) / (H - shore), wide = (10 + 60 * d) * U;
            for (int x = (int)(sun.X - wide); x < sun.X + wide; x++) if (N.V(x / (6f + 10 * d), y / 1.1f, 31) > 0.46f + MathF.Abs(x - sun.X) / wide * 0.5f + d * 0.16f) lake.Set(x, y, new Ramp(0xFFD0A0, 0xFFF0C8, 0xFFFFF4)[0.8f - d * 0.5f]);
        }
        e.Stir(new MistBanks(e, 18, shore - 4 * U, shore + 44 * U, 0xFFF0E4, 0.24f, 4, 34));
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => { float d = MathF.Pow((float)rng.NextDouble(), 1.4f); return (sun.X + ((float)rng.NextDouble() - 0.5f) * (24 + 150 * d) * U, shore + d * (H - shore) * 0.8f); }), 0xFFFFF0, 1, 1.1f, 4));
        e.Stir(new Rings(e, new[] { (e.X(0.18f), e.Y(0.68f), 16 * U), (e.X(0.86f), e.Y(0.63f), 10 * U), (e.X(0.34f), e.Y(0.60f), 8 * U) }, 0xFFF4E0, 5));
        e.Stir(new Birds(e, 6, e.X(0.30f), e.Y(0.24f), 90 * U, 0x4C5878, across: true));

        // The jetty, the farmer at its end with a rod, a rowing boat.
        var pier = e.Sheet(0.55f);
        var sp = new Space(e, e.X(0.60f), shore, 400 * U) { Sky = 0.24f, Up = 0.12f, Corners = 0.14f, CornerReach = 0.4f };
        sp.Sun(new V3(0.72f, 0.34f, 0.62f), 0.5f, 0xFFD8A0);
        var wood = new Ramp(0x181A28, 0x382E38, 0x64504C, 0xA07C64, 0xDCB088, 0xFFE4B8);
        const float y0 = -1.5f;
        sp.Box(-2.9f, y0 - 0.09f, 2, -1.5f, y0, 8.2f, Stuff.Boards(wood, 0.2f, true, 3, 0.08f));
        foreach (float z in new[] { 3.4f, 5.0f, 6.6f, 8.05f }) foreach (float x in new[] { -2.95f, -1.45f }) sp.Drum(x, z, 0.075f, y0 - 1.2f, y0 + (z > 8 ? 0.55f : 0.2f), Stuff.Boards(wood, 0.05f, false, (int)(z * 9), 0.02f));
        sp.Box(-2.75f, y0, 6.4f, -2.35f, y0 + 0.34f, 6.8f, Stuff.Boards(wood, 0.1f, true, 21, 0.12f));
        sp.Drum(-1.75f, 6.1f, 0.15f, y0, y0 + 0.3f, Stuff.Plain(new Ramp(0x1E2C38, 0x4C6A78, 0x9ABAC0, 0xF0FCF4), 0.1f), 0.18f);
        sp.Paint(pier);
        // Its shadow and its picture in the water.
        for (int y = H - 1; y > shore; y--) for (int x = 0; x < W; x++)
        {
            if (sp.Z(x, y) < 100) continue;
            float q = N.F(x / 20f, y / 1.4f, 9, 2) - 0.5f;
            int up = (int)(y - (3 + 0.03f * (y - shore)) * U * 3 + q * 4), sx = (int)(x + q * 6);
            if (sp.Z(sx, up) < 100 && up > shore) lake.Tint(x, y, Tone.Rgb(0x2A3C54), 0.55f);
        }
        var seat = sp.At(-1.72f, y0, 7.9f);
        V2 tip = default;
        sp.Stand(pier, 7.9f, t => tip = new Figure(t, e.Look, seat.X, seat.Y, sp.Scale(7.9f) * 0.0275f, V(0.8f, -0.4f), 0.46f, 0x3C5070, 0.16f).Fish());
        if (e.Friend is { } friend)
        {
            var next = sp.At(-2.62f, y0, 7.95f);
            sp.Stand(pier, 7.95f, t => new Figure(t, friend, next.X, next.Y, sp.Scale(7.95f) * 0.0275f, V(0.8f, -0.4f), 0.46f, 0x3C5070, 0.16f).Fish());
        }
        var bob = V(tip.X + 26 * U, e.Y(0.745f));
        for (float t = 0; t < 1; t += 0.006f) { var p = V2.Lerp(tip, bob, t) + V(0, MathF.Sin(t * MathF.PI) * 11 * U); if ((int)(t * 160) % 3 != 2) pier.Set((int)p.X, (int)p.Y, Tone.Rgb(0xF4E8D8)); }
        for (int k = 0; k < 4 * U; k++) for (int a = 0; a < 2; a++) pier.Set((int)bob.X + a, (int)(bob.Y - k), k < 2 * U ? Tone.Rgb(0xF8F4E8) : Tone.Rgb(0xE84838));
        e.Stir(new Rings(e, new[] { (bob.X, bob.Y, 13 * U) }, 0xFFFFFF, 3.4f));
        // The boat, tied up.
        var boat = V(e.X(0.235f), e.Y(0.80f));
        float bl = 62 * U;
        for (int x = (int)-bl; x <= bl; x++)
        {
            float u = x / bl, rise = 9 * U * u * u, depth = 15 * U * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(u), 3.2f)));
            for (int y = 0; y <= depth; y++) pier.Set((int)boat.X + x, (int)(boat.Y - rise + y), new Ramp(0x141C30, 0x24405A, 0x3E6E80, 0x86AEA8, 0xE8E4C8)[y < 2 * U ? 0.86f + u * 0.1f : 0.44f + u * 0.2f - y / depth * 0.24f + (MathF.Abs(y % (5 * U)) < 1 ? -0.12f : 0)]);
            float inside = 6 * U * MathF.Sqrt(MathF.Max(0, 1 - u * u * 1.15f));
            for (int y = 1; y < inside; y++) pier.Set((int)boat.X + x, (int)(boat.Y - rise - y), wood[0.24f + y / inside * 0.4f + (MathF.Abs((u + 2) * 3 % 1) < 0.12f ? 0.24f : 0)]);
            if (inside > 1) pier.Set((int)boat.X + x, (int)(boat.Y - rise - inside), new Ramp(0x24405A, 0x86AEA8, 0xF8F4D8)[0.7f]);
        }
        Brush.Beam(pier, boat + V(-30 * U, -11 * U), boat + V(26 * U, -3 * U), 2.4f * U, wood, 0.7f, -1, 3);
        for (int x = (int)(-bl * 0.94f); x < bl * 0.94f; x++) for (int y = 0; y < 8 * U; y++) if (N.V(x / 9f, y / 1.2f, 5) > 0.3f + y / (12 * U)) lake.Set((int)boat.X + x, (int)(boat.Y + 13 * U + y), Tone.Rgb(0x2C4C68));

        // Reeds in front, and a heron who was here first.
        var front = e.Sheet(1);
        var reed = new Ramp(0x0C1824, 0x18303A, 0x2E4C46, 0x5C7450, 0xB0A468, 0xFFE0A0);
        float Edge(float x) => e.Y(0.97f) - 22 * U * N.Smooth(0.24f, 0, x / W) - 40 * U * N.Smooth(0.70f, 1, x / W) + (N.V(x / (26 * U), 3, 7) - 0.5f) * 10 * U;
        Heron(front, V(e.X(0.845f), e.Y(0.90f)), 1.5f * U, toSun);
        Brush.Slope(front, x => Edge(x) + 5 * U, H, reed, (x, y) => 0.1f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 26 * U, 24 * U, 62 * U, reed, (x, y) => 0.66f - (y - Edge(x)) / H * 2.6f, rng, 0.16f, 0.5f, (x, y) => x / W < 0.26f || x / W > 0.66f || y > e.Y(0.98f));
        for (int i = 0; i < 26; i++)
        {
            // Bulrushes.
            float x = i < 9 ? e.X(0.2f * (float)rng.NextDouble()) : e.X(0.76f + 0.27f * (float)rng.NextDouble()), y = Edge(x) + 8 * U, h = (56 + 52 * (float)rng.NextDouble()) * U, bend = ((float)rng.NextDouble() - 0.3f) * 0.4f;
            Brush.Blade(front, x, y, h, bend, reed, 0.62f);
            var top = V(x + bend * h * 0.62f, y - h * (1 - 0.2f * MathF.Abs(bend)));
            Brush.Beam(front, top + V(0, 2 * U), top + V(-bend * 3 * U, 17 * U), 4 * U, new Ramp(0x1C1218, 0x4A2C24, 0x8C5838, 0xE0A060), 0.46f, 1, i);
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x0C1826, 0.6f);
    }

    /// <summary>A heron, standing on one leg and thinking about fish.</summary>
    static void Heron(Sheet s, V2 at, float k, V2 light)
    {
        var r = new Ramp(0x1C2A40, 0x44587A, 0x8094AC, 0xC8D0D4, 0xFFF4E4);
        void Blob(float cx, float cy, float rx, float ry, float t, float turn = 0)
        {
            for (float y = -ry; y <= ry; y += 0.7f / k) for (float x = -rx; x <= rx; x += 0.7f / k)
                if (x * x / (rx * rx) + y * y / (ry * ry) <= 1) { float a = x * MathF.Cos(turn) - y * MathF.Sin(turn), b = x * MathF.Sin(turn) + y * MathF.Cos(turn); s.Set((int)(at.X + (cx + a) * k), (int)(at.Y + (cy + b) * k), r[t + x / rx * light.X * 0.2f + y / ry * light.Y * 0.24f]); }
        }
        void Line(float x0, float y0, float x1, float y1, float w, float t) => Brush.Beam(s, at + V(x0, y0) * k, at + V(x1, y1) * k, w * k, r, t, light.X > 0 ? 1 : -1, 4);
        Line(0, 0, 0.6f, -20, 1, 0.24f); Line(0.6f, -20, 3, -13, 1, 0.2f);
        Blob(0, -26, 9, 5, 0.42f, -0.42f);
        Line(-7, -23, -13, -18, 2.4f, 0.24f);
        // The neck, folded in an S.
        for (float t = 0; t < 1; t += 0.02f) Blob(6 + MathF.Sin(t * 5.4f) * 3.2f, -29 - t * 15, 1.6f - t * 0.4f, 1.6f, 0.62f);
        Blob(5.6f, -45, 2.7f, 1.9f, 0.7f);
        Line(3.6f, -46, -2, -44, 1, 0.1f);
        Brush.Beam(s, at + V(7.6f, -45) * k, at + V(16, -43.4f) * k, 1.3f * k, new Ramp(0x6A4420, 0xE0A040, 0xFFE090), 0.6f, -1, 3);
        s.Set((int)(at.X + 6.4f * k), (int)(at.Y - 45.6f * k), Tone.Rgb(0x101820));
    }

    // ───────────────────────── The witch's marsh ─────────────────────────

    static void Marsh(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float shore = e.Y(0.66f);
        var moon = V(e.X(0.33f), e.Y(0.27f));
        var toMoon = V(-0.6f, -0.6f);

        var sky = e.Sheet(0);
        Brush.Sky(sky, shore, new Ramp(0x0A1826, 0x10283A, 0x1A4650, 0x347068, 0x74A888, 0xC0DCA8), 5, 0.06f);
        Brush.Stars(sky, e.Y(0.3f), 70, rng);
        Brush.Moon(sky, moon.X, moon.Y, 44 * U, 0xF8FAD8, 0xA8E0B8, 210 * U, 0.72f, 0);
        Brush.Streaks(sky, e.Y(0.06f), e.Y(0.52f), new Ramp(0x0E2A38, 0x1E4C54, 0x4C8878, 0xA8CC9C, 0xF0F4C8), 27, 0.40f, -1, 130 * U, 8 * U);
        e.Stir(new Birds(e, 7, moon.X + 10 * U, moon.Y + 6 * U, 90 * U, 0x0A1820));

        var back = e.Sheet(0.1f);
        for (int layer = 0; layer < 3; layer++)
        {
            var r = new Ramp(0x0C2430, 0x163A40, 0x2C5C54).Through(0x5E9C84, 0.42f - layer * 0.17f);
            for (int i = 0; i < 46; i++)
            {
                float x = (float)rng.NextDouble() * W, h = (30 + 60 * (float)rng.NextDouble()) * U * (0.7f + layer * 0.24f);
                if (MathF.Abs(x - moon.X) < 50 * U && rng.NextDouble() < 0.75) continue;
                if (rng.NextDouble() < 0.5) Brush.Spruce(back, x, shore + layer * 2, h, r, toMoon, i + layer * 100, 0, null, 0.16f);
                else { Brush.Beam(back, V(x, shore + 2), V(x + 3 * U, shore - h * 0.8f), 3 * U, r, 0.4f, -1, i); for (int b = 0; b < 5; b++) { float t = 0.3f + 0.14f * b; int sd = b % 2 == 0 ? 1 : -1; Brush.Beam(back, V(x + 2 * U * t, shore - h * 0.8f * t), V(x + sd * h * 0.2f, shore - h * (0.8f * t + 0.12f)), 1.5f * U, r, 0.4f, -1, i + b); } }
            }
            Brush.Haze(back, shore - 60 * U, shore + 6, 0x7CB494, 0.34f, 3 + layer, 0.5f);
        }
        Brush.Slope(back, x => shore - 5 * U - 5 * U * N.V(x / (26 * U), 4, 2), shore + 2, new Ramp(0x0A1E26, 0x143438, 0x2C5448), (x, y) => 0.5f, rng, 2, 5, 0.3f);

        // The hut on its crooked legs (some say they're a hen's).
        var hut = e.Sheet(0.35f);
        var wood = new Ramp(0x080E16, 0x14222A, 0x2A3A38, 0x4E5C48, 0x8C9468, 0xD8D898);
        var foot = V(e.X(0.70f), shore + 16 * U);
        foreach (var (x0, x1, h, w) in new[] { (-46f, -30f, 74f, 6f), (-14f, -16f, 72f, 5f), (22f, 16f, 74f, 5f), (52f, 34f, 76f, 6f) })
        {
            var knee = foot + V((x0 + x1) / 2 - 7, -h * 0.5f) * U;
            Brush.Beam(hut, foot + V(x0, 6) * U, knee, w * U, wood, 0.32f, -1, (int)x0 + 99); Brush.Beam(hut, knee, foot + V(x1, -h) * U, w * U, wood, 0.36f, -1, (int)x0 + 98);
        }
        Brush.Planks(hut, (int)(foot.X - 62 * U), (int)(foot.Y - 78 * U), (int)(foot.X + 60 * U), (int)(foot.Y - 71 * U), wood, (x, y) => 0.5f, 5, 9 * U);
        // Leaning walls, a roof like an old hat.
        V2 P(float x, float y) => foot + V(x + (-y - 76) * 0.10f, y) * U;
        Build.Poly(hut, (x, y) => { float v = (y - foot.Y) / (7.4f * U), f = v - MathF.Floor(v); return wood[0.40f - (x - foot.X) / (90 * U) * 0.2f + (N.F(x / 13f, v * 2, 7, 3) - 0.5f) * 0.34f - (f < 0.16f ? 0.2f : 0)]; }, P(-44, -77), P(-47, -138), P(42, -132), P(38, -77));
        var thatch = new Ramp(0x080E14, 0x162620, 0x2E4430, 0x5C6E44, 0xA0A868, 0xE4E0A0);
        Build.Poly(hut, (x, y) => thatch[0.44f - (x - foot.X) / (90 * U) * 0.34f + (N.F(x / 2.6f, y / 11f, 9, 3) - 0.5f) * 0.6f - ((y + (int)(3 * MathF.Sin(x * 0.2f))) % (int)(11 * U) < 2 ? 0.16f : 0)], P(-62, -128), P(-34, -166), P(-14, -206), P(8, -222), P(16, -198), P(34, -164), P(60, -122), P(30, -130), P(-20, -134));
        for (int i = 0; i < 40; i++) { float t = (float)rng.NextDouble(); Brush.Clump(hut, P(-56 + 108 * t, -132 + 5 * MathF.Sin(t * 9)).X, P(0, -130 + 5 * MathF.Sin(t * 9)).Y, 6 * U, 3.4f * U, new Ramp(0x0A181A, 0x1C3828, 0x3C6038, 0x84A058), toMoon, rng, 0.2f); }
        // A stovepipe that has been mended often, a round window, a door with a moon in it.
        Brush.Beam(hut, P(30, -166), P(34, -192), 8 * U, Build.Iron, 0.36f, -1, 3); Brush.Beam(hut, P(34, -190), P(48, -206), 8 * U, Build.Iron, 0.4f, -1, 4); Brush.Beam(hut, P(47, -204), P(45, -222), 8 * U, Build.Iron, 0.38f, -1, 5);
        var eye = P(16, -108);
        for (int y = (int)(-13 * U); y <= 13 * U; y++) for (int x = (int)(-13 * U); x <= 13 * U; x++)
        {
            float d = MathF.Sqrt(x * x + y * y) / (13 * U);
            if (d > 1) continue;
            hut.Set((int)eye.X + x, (int)eye.Y + y, d > 0.8f || MathF.Abs(x) < 1 || MathF.Abs(y) < 1 ? wood[0.3f] : new Ramp(0x9A4A10, 0xF08A20, 0xFFD060, 0xFFF8C0)[0.86f - d * 0.6f]);
        }
        var door = P(-22, -77);
        for (int y = 0; y < 42 * U; y++) for (int x = (int)(-11 * U); x <= 11 * U; x++)
        {
            float r = y - 31 * U;
            if (r > 0 && x * x + r * r > 121 * U * U) continue;
            bool rim = MathF.Abs(x) > 9 * U || r > 0 && x * x + r * r > 81 * U * U;
            bool cut = (x * x + (y - 29 * U) * (y - 29 * U) < 20 * U * U) && (x - 2.4f * U) * (x - 2.4f * U) + (y - 30 * U) * (y - 30 * U) > 13 * U * U;
            hut.Set((int)(door.X + x + y * 0.08f), (int)door.Y - y, cut ? WarmGlass[0.7f] : wood[(rim ? 0.6f : 0.26f) + (MathF.Abs(x % (5 * U)) < 1 ? -0.14f : 0)]);
        }
        // A ladder down to the landing, washing lines, bundles of herbs, a cauldron with something green in it.
        Brush.Beam(hut, P(-32, -76), foot + V(-60, 2) * U, 2.4f * U, wood, 0.5f, -1, 6); Brush.Beam(hut, P(-18, -76), foot + V(-46, 2) * U, 2.4f * U, wood, 0.5f, -1, 7);
        for (int i = 1; i < 8; i++) { float t = i / 8f; Brush.Beam(hut, V2.Lerp(P(-32, -76), foot + V(-60, 2) * U, t), V2.Lerp(P(-18, -76), foot + V(-46, 2) * U, t), 2 * U, wood, 0.6f, -1, 8 + i); }
        for (int i = 0; i < 5; i++) { var b = P(-40 + i * 7 + (i > 1 ? 22 : 0), -129); for (int y = 0; y < 13 * U; y++) for (int x = 0; x <= (int)(3 * U * MathF.Sin(MathF.Min(1, y / (9 * U)) * 2)); x++) hut.Set((int)b.X + x, (int)b.Y + y, new Ramp(0x14281C, 0x3C5C34, 0x98A050)[0.4f + 0.4f * N.H(x, y, i)]); }
        Brush.Slope(hut, x => { float u = (x - foot.X + 40 * U) / (110 * U); return MathF.Abs(u) > 1 ? H : shore + 15 * U - 10 * U * MathF.Sqrt(1 - u * u); }, shore + 24 * U, new Ramp(0x0A1418, 0x18302A, 0x34523A, 0x6C8450), (x, y) => 0.6f - (y - shore - 5 * U) / (24 * U), rng, 2, 5, 0.3f);
        var pot = V(foot.X - 106 * U, shore + 9 * U);
        for (int y = (int)(-24 * U); y <= 0; y++) for (int x = (int)(-20 * U); x <= 20 * U; x++) { float u = x / (19 * U), v = (y + 11 * U) / (12.5f * U); if (u * u + v * v < 1 && v > -0.78f) hut.Set((int)pot.X + x, (int)pot.Y + y, new Ramp(0x0A1016, 0x1C282C, 0x3C5048, 0x8AA87C)[0.40f - u * 0.34f + v * 0.1f]); }
        for (int x = (int)(-15 * U); x <= 15 * U; x++) for (int y = 0; y < 4 * U; y++) hut.Set((int)pot.X + x, (int)(pot.Y - 22 * U) + y, y < 1.4f * U ? Build.Iron[0.8f] : new Ramp(0x1E7A40, 0x5AE070, 0xD8FFB0)[0.6f + 0.4f * N.H(x / 2, y, 3)]);
        e.Stir(new Flames(e, pot.X, pot.Y + 5 * U, 26 * U, 13 * U, 5));
        Build.Crow(hut, P(-40, -160).X, P(0, -164).Y, 1.0f * U, true, 0.5f);

        // The water, black and bright by turns.
        var water = e.Sheet(0.35f);
        Brush.Water(water, new[] { sky, back, hut }, shore + 2 * U, H, new Ramp(0x9CC8A4, 0x3C7468, 0x18444A, 0x0C2A34, 0x081A24), 8, 1, 0.62f, (x, y) => !hut.Has(x, y), 1);
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => { float d = (float)rng.NextDouble(); return (moon.X + ((float)rng.NextDouble() - 0.5f) * (40 + 70 * d) * U, shore + (6 + 100 * d) * U); }), 0xF0FFE0, 0.9f, 0.9f, 4));
        e.Stir(new MistBanks(e, 16, shore - 8 * U, shore + 40 * U, 0x9CD8B4, 0.14f, 5, 42));
        e.Stir(new Smoke(e, P(45, -224).X, P(0, -224).Y, 0x7CC890, 66, -46, 2, 13, 0.36f));
        e.Stir(new Smoke(e, pot.X, pot.Y - 24 * U, 0x78F090, 56, -18, 4, 13, 0.34f, 10));
        e.Stir(new Flicker(new[] { (pot.X, pot.Y - 24 * U, 44 * U) }, 0x50F070, 0.36f, 0.3f, 3));
        e.Stir(new Flicker(new[] { (eye.X, eye.Y, 46 * U), (eye.X, eye.Y, 18 * U) }, 0xFFA030, 0.32f, 0.3f, 3));
        e.Stir(new Fireflies(e, 14, e.X(0.05f), shore - 30 * U, e.X(0.95f), e.Y(0.92f), 0xE8FFC0, 0x60F0A0, 11));
        e.Stir(new Rings(e, new[] { (e.X(0.52f), e.Y(0.82f), 12 * U), (e.X(0.30f), e.Y(0.90f), 15 * U), (e.X(0.86f), e.Y(0.86f), 10 * U) }, 0xC8F0C8, 4.4f));

        // The boardwalk, with the farmer on it.
        var walk = e.Sheet(0.6f);
        V2 Way(float t) => V(e.X(0.13f + 0.37f * t), e.Y(0.90f - 0.165f * t) + MathF.Sin(t * 9) * 3 * U);
        for (int i = 0; i < 23; i++)
        {
            float t = i / 23f, k = 1.5f - 0.8f * t;
            var a = Way(t);
            var b = Way((i + 0.8f) / 23f);
            float lean = (N.H(i, 3, 5) - 0.5f) * 4 * U;
            Build.Poly(walk, (x, y) => wood[0.5f + (N.H(i, 7, 5) - 0.5f) * 0.3f + (N.F(x / 9f, y / 1.5f, i, 2) - 0.5f) * 0.3f], a + V(-3 * U, -7 * U * k + lean), b + V(-3 * U, -7 * U * k + lean), b + V(6 * U * k, 7 * U * k + lean), a + V(6 * U * k, 7 * U * k + lean));
            for (float x = a.X + 6 * U * k; x < b.X + 6 * U * k; x++) for (int q = 0; q < 2.4f * U; q++) walk.Set((int)x, (int)(a.Y + 7 * U * k + lean + q), wood[0.16f]);
            if (i % 4 == 0) { Brush.Beam(walk, a + V(6 * U * k, 8 * U * k), a + V(6 * U * k, 22 * U * k), 4 * U * k, wood, 0.22f, -1, i); Brush.Beam(walk, a + V(-2 * U, -5 * U * k), a + V(-4 * U, -26 * U * k), 3.4f * U * k, wood, 0.42f, -1, i + 50); }
        }
        var at = Way(0.5f) + V(4 * U, 2 * U);
        if (e.Friend is { } friend)
        {
            var behind = Way(0.31f) + V(4 * U, 2 * U);
            new Figure(walk, friend, behind.X, behind.Y, U * 1.2f, V(0.8f, -0.2f), 0.38f, 0x123038, 0.28f).Side(carry: true, what: 0x6A7480);
        }
        var hand = new Figure(walk, e.Look, at.X, at.Y, U * 1.12f, V(0.7f, -0.3f), 0.38f, 0x123038, 0.32f).Walk(0.7f, cloak: true, lantern: true);
        Brush.Lamp(walk, hand.X, hand.Y + 8 * U, 46 * U, 40 * U, 0xFFB050, 0.7f);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 38 * U), (hand.X, hand.Y, 12 * U) }, 0xFFAA4A, 0.4f, 0.2f, 4));

        // A dead tree and reeds in front.
        var front = e.Sheet(1);
        var bark = new Ramp(0x04080C, 0x0A1418, 0x142426, 0x2C403A, 0x688068);
        Oak(e, front, V(e.X(0.02f), e.Y(1.0f)), 330 * U, bark, bark, new Random(5), toMoon, 0.8f, 1, 0, 0, 0.7f);
        Build.Crow(front, e.X(0.135f), e.Y(0.352f), 1.3f * U, false, 0.4f);
        var reed = new Ramp(0x050A0E, 0x0A181C, 0x12302C, 0x28503C, 0x6A9060, 0xC8E098);
        float Edge(float x) => e.Y(0.965f) - 36 * U * N.Smooth(0.22f, 0, x / W) - 44 * U * N.Smooth(0.68f, 1.02f, x / W) + (N.V(x / (24 * U), 3, 7) - 0.5f) * 12 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, reed, (x, y) => 0.08f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 26 * U, 22 * U, 54 * U, reed, (x, y) => 0.58f - (y - Edge(x)) / H * 3, rng, 0.14f, 0.6f);
        // Toadstools that shine a little.
        var caps = new List<(float, float, float)>();
        for (int i = 0; i < 7; i++)
        {
            float x = e.X(0.80f + 0.18f * (float)rng.NextDouble()), y = Edge(x) + 3 * U, k = (4 + 5 * (float)rng.NextDouble()) * U;
            for (int b = 0; b < k * 1.7f; b++) for (int a = 0; a < k * 0.3f + 1; a++) front.Set((int)x + a, (int)y - b, new Ramp(0x2A4A48, 0x9AD0B8, 0xF0FFE8)[0.5f]);
            for (int b = 0; b < k; b++) for (int a = (int)(-k * MathF.Sqrt(1 - b * b / (k * k))); a <= k * MathF.Sqrt(1 - b * b / (k * k)); a++) front.Set((int)x + a, (int)(y - k * 1.6f) - b, new Ramp(0x14564E, 0x3CC8A0, 0xC8FFD8)[0.4f + b / k * 0.4f - a / k * 0.2f]);
            caps.Add((x, y - k * 1.6f, k * 4));
        }
        e.Stir(new Flicker(caps, 0x40E8B0, 0.24f, 0.4f, 0.7f));
        Brush.Sink(front, e.Y(0.89f), H, 0x04090E, 0.6f);
    }

    // ───────────────────────── The merchant's fire ─────────────────────────

    static void Camp(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.60f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x080C26, 0x0E1840, 0x182C5E, 0x2C4C80, 0x587CA0, 0x98AEB4), 5, 0.05f);
        // The Milky Way, leaning across.
        V2 a0 = V(e.X(0.30f), hz), a1 = V(e.X(0.86f), -40 * U), dir = V2.Normalize(a1 - a0), off = V(-dir.Y, dir.X);
        sky.Over(0, 0, W, (int)hz, (x, y, was) =>
        {
            var p = V(x, y) - a0;
            float v = V2.Dot(p, off) / (62 * U), u = V2.Dot(p, dir) / (120 * U);
            float cloud = N.F(u * 2.2f + 3, v * 1.6f, 15, 5), lane = N.F(u * 1.7f, v * 3.4f, 25, 4);
            float k = MathF.Exp(-v * v * 1.3f) * MathF.Max(0, cloud * 1.7f - 0.42f) - MathF.Exp(-v * v * 9) * MathF.Max(0, lane - 0.46f) * 2.4f;
            if (k <= 0) return was;
            return was + (Tone.Mix(Tone.Rgb(0x7C6CB0), Tone.Rgb(0xF0D8C8), Math.Clamp(k * 1.1f, 0, 1)) - was) * Math.Clamp(k * 0.62f * N.Smooth(hz, hz - 90 * U, y), 0, 0.8f);
        });
        Brush.Stars(sky, hz - 10 * U, (int)(620 * W / 668f), rng);
        for (int i = 0; i < 900; i++) { float t = (float)rng.NextDouble(), g = (float)(rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 62 * U; var p = V2.Lerp(a0, a1, t) + off * g; if (p.Y < hz - 20 * U) sky.Lay((int)p.X, (int)p.Y, Tone.Rgb(0xE8E4F8), 0.25f + 0.5f * (float)rng.NextDouble()); }
        e.Stir(new Glitter(e, Enumerable.Range(0, 70).Select(_ => ((float)rng.NextDouble() * W, (float)rng.NextDouble() * (hz - 40 * U))), 0xFFFFFF, 0.9f, 1.2f, 1, 3));
        e.Stir(new Shooting(e, W, hz * 0.6f, 0xF4F8FF));

        var far = e.Sheet(0.1f);
        Brush.Peaks(far, Brush.Range(hz + 4 * U, 33, 0.5f, (e.X(0.06f), 70 * U, 140 * U), (e.X(0.30f), 56 * U, 120 * U), (e.X(0.46f), 100 * U, 130 * U), (e.X(0.60f), 62 * U, 110 * U), (e.X(0.80f), 88 * U, 150 * U)), H, new Ramp(0x14224C, 0x1E3462, 0x345080), new Ramp(0x2C4678, 0x5078A4, 0x90B0C8), V(-0.4f, -0.8f), 13, hz - 46 * U, 32 * U, 0.46f);
        Brush.Haze(far, hz - 30 * U, hz + 20 * U, 0x5A7CA0, 0.42f, 5, 0.4f);
        Brush.Slope(far, Brush.Ridge(hz + 2 * U, 9 * U, 90 * U, 4), H, new Ramp(0x0C1634, 0x14244A, 0x243A5C), (x, y) => 0.6f - (y - hz) / (80 * U), rng, 3, 7, 0.16f);
        var pine = new Ramp(0x080E22, 0x0E1A34, 0x182C48, 0x304A5C);
        for (int i = 0; i < 70; i++) { float x = (float)rng.NextDouble() * W, q = MathF.Abs(x / W - 0.55f); Brush.Spruce(far, x, hz + (6 + 18 * (float)rng.NextDouble()) * U, (16 + 60 * q * (float)rng.NextDouble() + 10) * U, pine, V(-0.4f, -0.8f), i); }

        // The clearing: grass lit by the fire.
        var camp = e.Sheet(0.5f);
        var grass = new Ramp(0x060A1C, 0x0C162A, 0x182C38, 0x365038, 0x7C7A3C, 0xE0B058, 0xFFE8A0);
        var fire = V(e.X(0.565f), e.Y(0.80f));
        float Fire(float x, float y) { float dx = (x - fire.X) / (210 * U), dy = (y - fire.Y) / (74 * U), d = MathF.Sqrt(dx * dx + dy * dy); return MathF.Pow(MathF.Max(0, 1 - d), 1.5f); }
        float Ground(float x) => e.Y(0.665f) + (N.V(x / (50 * U), 3, 5) - 0.5f) * 8 * U;
        Brush.Slope(camp, Ground, H, grass, (x, y) => 0.20f + 0.66f * Fire(x, y) + (N.F(x / 18f, y / 5f, 8, 3) - 0.5f) * 0.24f - (y - Ground(x)) / H * 0.2f, rng, 2, 6, 0.14f);
        Brush.Grass(camp, x => Ground(x) + 3 * U, H, 4 * U, 13 * U, grass, (x, y) => 0.26f + 0.72f * Fire(x, y) - (y - Ground(x)) / H * 0.2f, rng, 0.1f, 0.5f, (x, y) => MathF.Pow((x - fire.X) / (44 * U), 2) + MathF.Pow((y - fire.Y) / (15 * U), 2) > 1);
        // The wagon: a round canvas on hoops, painted boards, four wheels, a lantern.
        Wagon(e, camp, V(e.X(0.235f), e.Y(0.775f)), 1.0f * U);
        // Stones round the fire, logs in it, and logs to sit on.
        for (int i = 0; i < 15; i++)
        {
            float a = i / 15f * MathF.Tau, x = fire.X + MathF.Cos(a) * 25 * U, y = fire.Y + MathF.Sin(a) * 8 * U;
            for (int yy = (int)(-4 * U); yy <= 3 * U; yy++) for (int xx = (int)(-5 * U); xx <= 5 * U; xx++) if (xx * xx / (25 * U * U) + yy * yy / (14 * U * U) < 1) camp.Set((int)x + xx, (int)y + yy, new Ramp(0x14121E, 0x3A3238, 0x8A6A54, 0xF0C080)[0.44f + (fire.X - x) / (25 * U) * xx / (5 * U) * 0.3f - MathF.Sin(a) * yy / (4 * U) * 0.3f]);
        }
        var bark = new Ramp(0x120C14, 0x33201E, 0x66402A, 0xA87040, 0xF4BC70);
        for (int i = 0; i < 4; i++) Brush.Beam(camp, fire + V(-17 + i * 11, 3) * U, fire + V(9 - i * 7, -9) * U, 5 * U, bark, 0.44f, -1, i);
        void Log(V2 p, float len, float lean) { Brush.Beam(camp, p + V(-len / 2, lean) * U, p + V(len / 2, -lean) * U, 13 * U, bark, 0.44f, p.X < fire.X ? 1 : -1, 9); for (int yy = (int)(-6 * U); yy <= 6 * U; yy++) for (int xx = (int)(-3.4f * U); xx <= 3.4f * U; xx++) if (xx * xx / (11.6f * U * U) + yy * yy / (36 * U * U) < 1) camp.Set((int)(p.X + (p.X < fire.X ? 1 : -1) * len / 2 * U) + xx, (int)(p.Y + (p.X < fire.X ? -lean : lean) * U) + yy, new Ramp(0x4A2A18, 0xA87040, 0xFFD898)[0.6f + 0.2f * MathF.Sin(MathF.Sqrt(xx * xx * 3 + yy * yy) * 1.6f / U)]); }
        var m1 = V(e.X(0.445f), e.Y(0.805f));
        var m2 = V(e.X(0.685f), e.Y(0.815f));
        Log(m1, 40, 1); Log(m2, 40, -1);
        var merchant = e.Friend ?? VillagerDb.Merchants[3].Look.Clone();
        new Figure(camp, merchant, m1.X - 2 * U, m1.Y - 4 * U, U * 1.14f, V(0.9f, 0.1f), 0.5f, 0x0E1838, 0.2f).Sit(mug: true);
        new Figure(camp, e.Look, m2.X + 2 * U, m2.Y - 4 * U, U * 1.14f, V(-0.9f, 0.1f), 0.5f, 0x0E1838, 0.2f, left: true).Sit(mug: true);
        Build.Cat(camp, e.X(0.620f), e.Y(0.868f), 0.9f * U, new Ramp(0x1A1420, 0x4A3430, 0xA87048, 0xFFC880), 0.44f, V(-0.4f, -0.7f), true);
        // A pot on a tripod over the flames.
        foreach (float x in new[] { -28f, 28f, 6f }) Brush.Beam(camp, fire + V(x, x == 6 ? -4 : 2) * U, fire + V(0, -56) * U, 1.8f * U, bark, 0.6f, x < 0 ? 1 : -1, 5);
        e.Stir(new Flames(e, fire.X, fire.Y + 1, 30 * U, 40 * U, 9));
        var pot = e.Sheet(0.5f);
        for (int y = 0; y < 13 * U; y++) pot.Set((int)fire.X, (int)(fire.Y - 56 * U) + y, Build.Iron[0.5f]);
        for (int y = (int)(-8 * U); y <= 8 * U; y++) for (int x = (int)(-10 * U); x <= 10 * U; x++) { float u = x / (10 * U), v = y / (8 * U); if (u * u + v * v < 1 && v > -0.7f) pot.Set((int)fire.X + x, (int)(fire.Y - 37 * U) + y, new Ramp(0x08080E, 0x1E1A22, 0x54382C, 0xE08A40)[0.24f + v * 0.5f]); }
        e.Stir(new Smoke(e, fire.X, fire.Y - 48 * U, 0xC8D0D8, 90, 34, 3, 15, 0.22f));
        e.Stir(new Sparks(e, fire.X, fire.Y - 20 * U, 20 * U, 34, 13));
        e.Stir(new Flicker(new[] { (fire.X, fire.Y - 10 * U, 130 * U), (fire.X, fire.Y - 12 * U, 48 * U) }, 0xFF8A30, 0.26f, 0.4f, 5));
        e.Stir(new Fireflies(e, 12, e.X(0.7f), e.Y(0.68f), e.X(1), e.Y(0.92f)));

        // Big firs on both sides, rimmed with firelight.
        var front = e.Sheet(1);
        var dark = new Ramp(0x04060E, 0x080E1C, 0x101C2C, 0x263440, 0x7A6440);
        Brush.Spruce(front, e.X(0.985f), e.Y(1.06f), 420 * U, dark, V(-1, 0.1f), 71, 0, null, 0.24f);
        Brush.Spruce(front, e.X(-0.03f), e.Y(1.06f), 380 * U, dark, V(1, 0.1f), 73, 0, null, 0.20f);
        float Edge(float x) => e.Y(0.945f) - 24 * U * N.Smooth(0.25f, 0, x / W) - 24 * U * N.Smooth(0.78f, 1, x / W) + (N.V(x / (24 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, dark, (x, y) => 0.1f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 22 * U, 16 * U, 36 * U, dark, (x, y) => 0.72f - (y - Edge(x)) / H * 3 - MathF.Abs(x / W - 0.56f) * 0.6f, rng, 0.14f, 0.8f);
        Brush.Sink(front, e.Y(0.90f), H, 0x04060E, 0.6f);
    }

    static void Wagon(Easel e, Sheet s, V2 at, float k)
    {
        var wood = new Ramp(0x0E0A16, 0x2A1A20, 0x5C3426, 0x9C5C34, 0xE8A458, 0xFFDC94);
        var paint = new Ramp(0x0C1024, 0x1A2A44, 0x2E5060, 0x6A8870, 0xE4C47C);
        var cloth = new Ramp(0x1C1C38, 0x40385A, 0x8A6C6C, 0xE0A878, 0xFFE0A4, 0xFFF6D8);
        V2 P(float x, float y) => at + V(x, y) * k;
        // Hoops under the canvas: it swells between them.
        for (int y = (int)(-132 * k); y < -46 * k; y++)
            for (int x = (int)(-88 * k); x <= 92 * k; x++)
            {
                float u = (x / k + 88) / 180, dome = -50 - 78 * MathF.Pow(MathF.Sin(MathF.PI * (0.10f + 0.80f * u)), 0.36f);
                float yy = y / k;
                if (yy < dome) continue;
                float hoop = MathF.Abs(u * 5 - MathF.Round(u * 5)), v = (yy - dome) / (-46 - dome);
                float t = 0.30f + 0.36f * u + (1 - v) * 0.10f - (hoop < 0.06f ? 0.10f : 0) + MathF.Sin(MathF.PI * (u * 5 % 1)) * 0.08f + (N.F(x / (14 * k), y / (30 * k), 5, 3) - 0.5f) * 0.2f - (v < 0.06f ? -0.1f : 0);
                s.Set((int)at.X + x, (int)at.Y + y, cloth[t]);
            }
        // The open end, warm inside, with goods hanging in it.
        for (int y = (int)(-116 * k); y < -48 * k; y++)
            for (int x = (int)(62 * k); x <= 91 * k; x++)
            {
                float u = (x / k - 78) / 14, v = (y / k + 80) / 34;
                if (u * u + (v < 0 ? v * v : 0) > 1) continue;
                float d = MathF.Sqrt(u * u * 0.6f + (v + 0.3f) * (v + 0.3f) * 0.5f);
                s.Set((int)at.X + x, (int)at.Y + y, u * u + (v < 0 ? v * v : 0) > 0.8f ? cloth[0.8f] : new Ramp(0x3A1A14, 0x8A4420, 0xE89040, 0xFFD880)[0.9f - d * 0.8f]);
            }
        foreach (var (x, len, c) in new[] { (70f, 12f, 0xC84A3Au), (75f, 17f, 0x4A8A6Au), (81f, 10f, 0xE0B040u), (86f, 14f, 0x6A5AA0u) })
            for (int i = 0; i < len * k; i++) for (int a = 0; a < 3 * k; a++) s.Set((int)(P(x, -104).X + a), (int)(P(0, -104 + 6 * MathF.Abs(x - 78) / 12).Y + i), i < 3 * k ? wood[0.2f] : Ramp.Of(Highmeadow.Engine.ColorX.Hex(c))[0.55f - a * 0.08f]);
        // The body, painted, with a carved rail.
        Build.Poly(s, (x, y) => { float v = (y - at.Y) / k; int b = (int)MathF.Floor((v + 50) / 9); return paint[0.36f + (x - at.X) / (88 * k) * 0.16f + (N.F(x / (16 * k), v * 0.6f, 6, 3) - 0.5f) * 0.24f - ((v + 50) / 9 - b < 0.14f ? 0.2f : 0)]; }, P(-86, -50), P(92, -50), P(84, -20), P(-78, -20));
        Brush.Beam(s, P(-90, -49), P(96, -49), 5 * k, wood, 0.6f, -1, 3); Brush.Beam(s, P(-80, -20), P(86, -20), 4 * k, wood, 0.46f, -1, 4);
        for (int i = 0; i < 6; i++) { float x = -66 + i * 28; for (float a = 0; a < MathF.Tau; a += 0.1f) s.Set((int)(P(x, -35).X + MathF.Cos(a) * 6 * k), (int)(P(0, -35).Y + MathF.Sin(a) * 6 * k), wood[0.8f]); s.Set((int)P(x, -35).X, (int)P(0, -35).Y, wood[0.9f]); }
        // Wheels.
        foreach (float x in new[] { -56f, 60f })
        {
            var c = P(x, -19);
            float r = 21 * k;
            for (int y = (int)-r; y <= r; y++)
                for (int xx = (int)-r; xx <= r; xx++)
                {
                    float d = MathF.Sqrt(xx * xx + y * y) / r, a = MathF.Atan2(y, xx) / MathF.Tau * 10;
                    if (d > 1) continue;
                    if (d > 0.82f || d < 0.2f || MathF.Abs(a - MathF.Round(a)) < 0.045f / Math.Max(0.1f, d)) s.Set((int)c.X + xx, (int)c.Y + y, d > 0.95f ? Build.Iron[0.5f + xx / r * 0.2f] : wood[0.5f + xx / r * 0.2f - y / r * 0.14f]);
                }
        }
        // The shafts resting on the ground, a bucket, crates, a lantern on the back.
        Brush.Beam(s, P(-80, -24), P(-132, -2), 3.4f * k, wood, 0.34f, -1, 5);
        for (int i = 0; i < 3; i++) Brush.Planks(s, (int)P(100 + i * 9 - (i == 2 ? 14 : 0), 0).X, (int)P(0, -17 - (i == 2 ? 15 : 0)).Y, (int)P(118 + i * 9 - (i == 2 ? 14 : 0), 0).X, (int)P(0, i == 2 ? -17 : 0).Y, wood, (x, y) => 0.56f, i, 5 * k, false);
        var l = P(97, -84);
        Brush.Beam(s, P(90, -92), P(98, -92), 1.6f, Build.Iron, 0.5f, -1, 3);
        for (int y = 0; y < 11 * k; y++) for (int x = (int)(-3 * k); x <= 3 * k; x++) s.Set((int)l.X + x, (int)(l.Y - 6 * k) + y, y < 2 * k || y > 9 * k || MathF.Abs(x) > 2.4f * k ? Build.Iron[0.5f] : WarmGlass[0.95f]);
        e.Stir(new Flicker(new[] { (l.X, l.Y, 34 * k), (l.X, l.Y, 11 * k) }, 0xFFB050, 0.36f, 0.16f, 3));
    }
}
