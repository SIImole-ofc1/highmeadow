using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Journeys with Marigold: eleven places where something grows.</summary>
public static partial class Scenery
{
    // ───────────────────────── Tulips and windmills ─────────────────────────

    static void TulipMills(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.545f);
        var toSun = V(-0.6f, -0.65f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3478C4, 0x4C98D8, 0x80C0E8, 0xBCE0EC, 0xF4F0DC, 0xFFF0D0), 5, 0.04f);
        var clouds = e.Sheet(0.05f);
        clouds.Drift = 0.6f;
        var cl = new Ramp(0x86A4CC, 0xACC4DE, 0xDCE4EA, 0xFFF4E0, 0xFFFFF8);
        Brush.Cumulus(clouds, e.X(0.44f), e.X(1.08f), hz - 10 * U, e.Y(0.05f), cl, new V3(-0.7f, -0.6f, 0.4f), 44, 23 * U);
        Brush.Cumulus(clouds, e.X(-0.1f), e.X(0.34f), hz - 16 * U, e.Y(0.20f), cl, new V3(-0.7f, -0.6f, 0.4f), 12, 16 * U);
        Brush.Streaks(clouds, e.Y(0.02f), e.Y(0.14f), new Ramp(0x9CC8E8, 0xD8ECF4, 0xFFFFFF), 8, 0.24f, 1, 160 * U, 6 * U);
        var far = e.Sheet(0.07f);
        Brush.Slope(far, Brush.Ridge(hz - 3 * U, 3 * U, 160 * U, 6), hz + 6 * U, new Ramp(0x5C8C8C, 0x84A890, 0xC4D4A8), (_, _) => 0.45f, rng, 2, 5, 0.2f);
        for (int i = 0; i < 80; i++) Brush.FarTree(far, R() * W, hz + 2 * U * R(), (4 + 6 * R()) * U, new Ramp(0x3C6C68, 0x5C8C6C, 0x94B480, 0xD8DCA0), toSun, rng);
        for (int i = 0; i < 9; i++) Build.Cottage(far, e.X(0.76f) + (R() + R() - 1) * 46 * U, hz + 3 * U, (8 + 3 * R()) * U, Build.Plaster, Build.Tiles, -1, 0.6f, false, rng);
        Build.Tower(far, e.X(0.768f), hz + 2 * U, 7 * U, 34 * U, Build.Plaster, 0.55f, -1, 4, true, Build.Slates);

        // Bed beside bed, each in one colour, all running to the same spot; a canal comes in from the left.
        var land = e.Sheet(0.22f);
        float vx = e.X(0.60f);
        var beds = new[] { Hue(0xE83C34), Hue(0xFFC030), Hue(0xF478A8), Hue(0xFFF0E0), Hue(0x9048B8), Hue(0xFF7C30), Hue(0xE83C34), Hue(0xFFDC50) };
        var green = new Ramp(0x143C2C, 0x2C6434, 0x5C9840, 0xA8CC58, 0xE4F090);
        var water = new Ramp(0x2C5C94, 0x5094C4, 0x9CD0E8, 0xF4FCFC);
        land.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = MathF.Max(1.5f, y - hz + 3 * U), s = (x - vx) / d, deep = d / (H - hz);
            if (s is > -1.75f and < -1.24f)
            {
                float m = MathF.Abs(s + 1.495f) / 0.255f;
                if (m > 0.86f) return green[0.42f + N.V(x / 3f, y / 2f, 5) * 0.4f];
                return water[0.34f + (1 - m) * 0.26f + (N.F(x / ((8 + 30 * deep) * U), y / ((1 + 3 * deep) * U), 7, 3) - 0.5f) * 0.9f];
            }
            float r = s * 5.4f + 200, bed = MathF.Floor(r / 4), row = r - MathF.Floor(r), edge = r / 4 - bed;
            if (edge < 0.10f) return green[0.46f + (N.V(x / 4f, y / 2f, 3) - 0.5f) * 0.5f];
            float c = (0.9f + 6.5f * deep) * U, a = N.H((int)(x / c), (int)(y / (c * 0.62f)), 3), b = N.V(x / (c * 0.7f), y / (c * 0.5f), 4);
            if (d > 12 * U && (row < 0.26f && b > 0.35f || a < 0.14f)) return green[0.28f + b * 0.44f];
            return beds[((int)bed % beds.Length + beds.Length) % beds.Length][0.46f + (a - 0.5f) * 0.36f + (b - 0.5f) * 0.34f + (row - 0.5f) * -0.14f + 0.12f * MathF.Exp(-deep * 6)];
        });
        // The mills along the canal, and a white drawbridge.
        var cloth = new Ramp(0xA89880, 0xE8DCC0, 0xFFFFF0);
        foreach (var (x, y, h, s) in new[] { (0.440f, 7f, 48f, 3), (0.335f, 16f, 84f, 5), (0.150f, 34f, 158f, 7) })
        {
            var hub = Build.Mill(land, e.X(x), hz + y * U, h * U, 0.54f, -1, s, x < 0.2f ? new Ramp(0x2C2420, 0x6C5444, 0xAC8C6C, 0xE4CCA0, 0xFFF4D4) : null);
            e.Stir(Build.Sails(hub.X, hub.Y, h * 0.66f * U, Build.Timber, cloth, 0.6f, 0.30f + s * 0.02f));
        }
        e.Stir(new Glitter(e, Enumerable.Range(0, 40).Select(_ => { float d = 12 * U + R() * R() * (H - hz); return (vx + (-1.68f + 0.38f * R()) * d, hz + d); }), 0xFFFFFF, 1, 1.4f, 3));
        e.Stir(new Birds(e, 7, e.X(0.55f), e.Y(0.24f), 110 * U, 0x4C6C94, across: true));

        var mid = e.Sheet(0.5f);
        var at = V(e.X(0.560f), e.Y(0.845f));
        for (int y = (int)(-10 * U); y < 60 * U; y++) for (int x = (int)(-44 * U); x < 78 * U; x++) if (MathF.Abs(x - 14 * U + y * 0.2f) < (26 + y * 0.35f / U) * U + (N.V(y / 4f, 1, 3) - 0.5f) * 8 * U) mid.Set((int)at.X + x, (int)at.Y + y, green[0.5f + (N.V((at.X + x) / 3f, y / 1.6f, 9) - 0.5f) * 0.5f]);
        Two(e, mid, at.X, at.Y, U * 1.46f, toSun, 0.54f, 0xA0C0C0, 0.05f, f => f.Side(carry: true, what: 0xE84038), f => f.Side(carry: true, what: 0xFFC840));
        foreach (int i in Enumerable.Range(0, 40).OrderBy(i => N.H(i, 4, 8))) { float x = at.X + (N.H(i, 5, 8) - 0.42f) * 260 * U; Props.Tulip(mid, x, at.Y + (9 + 13 * N.H(i, 4, 8)) * U, (15 + 8 * R()) * U, beds[i % 3 == 0 ? 1 : 0], green, toSun, rng); }

        var front = e.Sheet(1);
        foreach (int i in Enumerable.Range(0, (int)(96 * W / 668f)).OrderBy(i => N.H(i, 3, 3)))
        {
            float x = N.H(i, 1, 5) * W, q = MathF.Abs(x / W - 0.5f) * 2, deep = N.H(i, 3, 3);
            Props.Tulip(front, x, e.Y(1.0f) + (4 + 22 * deep) * U, (34 + 62 * MathF.Pow(q, 1.6f) * (0.6f + 0.5f * N.H(i, 2, 5))) * U, beds[(int)(x / W * 5 + N.H(i, 6, 6)) % 5], new Ramp(0x0C2C24, 0x1C4C30, 0x3C7C3C, 0x84B450), toSun, rng);
        }
        Brush.Sink(front, e.Y(0.93f), H, 0x102C2C, 0.42f);
    }

    // ───────────────────────── The sunflower sea ─────────────────────────

    static void SunflowerSea(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.46f);
        var sun = V(e.X(0.73f), hz - 30 * U);
        var toSun = V(0.55f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C5CA8, 0x6880BC, 0xA8A4C4, 0xF0B49C, 0xFFC878, 0xFFE89C), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 170 * U, 0xFFF0A0, 0.8f);
        Brush.Cumulus(sky, e.X(-0.08f), e.X(0.52f), hz - 24 * U, e.Y(0.06f), new Ramp(0x7C7CB4, 0xB494B4, 0xF0AC9C, 0xFFD09C, 0xFFF4C8), new V3(0.8f, -0.2f, 0.4f), 27, 21 * U);
        Brush.Streaks(sky, e.Y(0.04f), e.Y(0.34f), new Ramp(0x8C8CBC, 0xDCA8AC, 0xFFD49C, 0xFFF4C4), 21, 0.30f, 1, 190 * U, 8 * U);
        Brush.Disc(sky, sun.X, sun.Y, 16 * U, 0xFFFFF0, 0xFFF0A0, 80 * U, 0.85f);
        var far = e.Sheet(0.05f);
        Brush.Slope(far, Brush.Ridge(hz - 12 * U, 15 * U, 190 * U, 3), H, new Ramp(0x8078A4, 0xB48CA0, 0xF0B48C), (x, y) => 0.4f + (N.F(x / (40 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        for (int i = 0; i < 50; i++) Brush.FarTree(far, R() * W, hz + 3 * U * R(), (4 + 7 * R()) * U, new Ramp(0x4C4C70, 0x74685C, 0xC09C5C, 0xFFD880), toSun, rng);

        // Swell behind swell of yellow, down into the valley and up again.
        var gold = new Ramp(0x5C3A14, 0xA8681C, 0xE8A020, 0xFFC834, 0xFFE874, 0xFFFAC0);
        var green = new Ramp(0x142C20, 0x2C4C24, 0x5C7C2C, 0xA8AC44, 0xE8DC80);
        void Swell(Sheet s, Func<float, float> top, float bottom, float size, float grow, int seed, float air)
        {
            var g = gold.Through(0xF8C08C, air);
            var l = green.Through(0xE0B088, air);
            Brush.Slope(s, top, H, l, (x, y) => 0.42f + (N.V(x / 14f, y / 5f, seed) - 0.5f) * 0.5f, rng, 2, 5, 0.1f);
            var heads = new List<(float X, float Y, float R)>();
            for (float y = 0; y < bottom; y += MathF.Max(0.9f, (size + grow * y) * 0.92f))
                for (float x = -(size + grow * y) * R() * 2; x < W; x += (size + grow * y) * (1.7f + 0.9f * R())) { float yy = top(x) + y + (R() - 0.5f) * size; heads.Add((x, yy, size + grow * y)); }
            foreach (var (x, y, r) in heads)
            {
                float t = 0.56f + (N.F(x / (90 * U), y / (24 * U), seed + 3, 3) - 0.5f) * 0.7f + (N.H((int)x, (int)y, 3) - 0.5f) * 0.24f;
                for (int yy = (int)-r; yy <= r; yy++) for (int xx = (int)(-r * 1.1f); xx <= r * 1.1f; xx++)
                {
                    float d = MathF.Sqrt(xx * xx / 1.2f + yy * yy) / r;
                    if (d > 1 || d > 0.72f && N.H((int)x + xx, (int)y + yy, 7) < 0.4f) continue;
                    s.Set((int)x + xx, (int)y + yy, d < 0.42f && r > 1.7f ? new Ramp(0x2C140C, 0x6C3814, 0xB87028)[0.4f - yy / r * 0.3f] : g[t - yy / r * 0.12f + xx / r * 0.1f]);
                }
            }
        }
        var hills = e.Sheet(0.10f);
        Swell(hills, Brush.Ridge(hz + 2 * U, 9 * U, 150 * U, 13), 30 * U, 0.9f * U, 0.010f, 4, 0.45f);
        Build.Cottage(hills, e.X(0.30f), hz + 6 * U, 15 * U, Build.Plaster, Build.Tiles, 1, 0.55f, true, rng);
        Build.Tower(hills, e.X(0.334f), hz + 7 * U, 8 * U, 26 * U, Build.Plaster, 0.5f, 1, 4, true);
        foreach (float x in new[] { 0.262f, 0.274f, 0.350f }) Brush.Spruce(hills, e.X(x), hz + 8 * U, 30 * U, new Ramp(0x1C2C38, 0x3C4C40, 0x8C8C50, 0xF0CC78), toSun, (int)(x * 999), 0, null, 0.10f);
        var slope = e.Sheet(0.18f);
        Swell(slope, x => hz + 30 * U + 13 * U * MathF.Sin(x / (120 * U) + 0.8f), 60 * U, 2.0f * U, 0.024f, 9, 0.18f);
        e.Stir(new Birds(e, 8, e.X(0.42f), e.Y(0.22f), 90 * U, 0x5C4C70));
        var near = e.Sheet(0.4f);
        float Near(float x) => e.Y(0.665f) + 8 * U * MathF.Sin(x / (150 * U) + 2.4f);
        Swell(near, Near, 96 * U, 4.2f * U, 0.05f, 15, 0.04f);

        // A path mown through them, and the two on it with their arms full.
        var mid = e.Sheet(0.55f);
        var earth = new Ramp(0x4C3018, 0x9C6C34, 0xE0A858, 0xFFE09C);
        for (int y = (int)e.Y(0.70f); y < H; y++)
        {
            float d = (y - e.Y(0.70f)) / (H - e.Y(0.70f)), cx = e.X(0.505f) + MathF.Sin(d * 2.4f + 0.5f) * 16 * U, half = (7 + 74 * d) * U + (N.V(y / 3f, 2, 4) - 0.5f) * 6 * U;
            for (int x = (int)(cx - half); x < cx + half; x++) mid.Set(x, y, N.V(x / 4f, y / 2f, 6) > 0.62f + (0.5f - MathF.Abs(x - cx) / half) * 0.5f ? green[0.55f] : earth[0.5f + (N.F(x / (9 * U), y / (3 * U), 5, 3) - 0.5f) * 0.6f + (x - cx) / half * 0.12f]);
        }
        Two(e, mid, e.X(0.470f), e.Y(0.850f), U * 1.42f, toSun, 0.52f, 0xD89868, 0.06f, f => f.Side(carry: true, what: 0xFFC834), f => f.Side(wave: true), 30, 1.5f);
        foreach (var (x, y, h) in new[] { (0.335f, 0.90f, 92f), (0.365f, 0.93f, 104f), (0.290f, 0.92f, 100f), (0.640f, 0.90f, 92f), (0.675f, 0.93f, 108f), (0.720f, 0.92f, 98f) }) Props.Sunflower(mid, e.X(x), e.Y(y), h * U, 13 * U, toSun, rng);
        e.Stir(new Motes(e, 70, e.X(0.2f), e.Y(0.4f), e.X(1), e.Y(0.9f), (_, _) => 0.9f, 0xFFF0B0));

        var front = e.Sheet(1);
        foreach (var (x, h, r) in new[] { (0.045f, 190f, 34f), (0.140f, 142f, 27f), (0.215f, 92f, 20f), (0.955f, 214f, 36f), (0.865f, 156f, 29f), (0.785f, 98f, 20f), (0.10f, 84f, 19f), (0.91f, 92f, 21f) }) Props.Sunflower(front, e.X(x), e.Y(1.05f), h * U, r * U, V(0.5f, -0.6f), rng);
        Brush.Sink(front, e.Y(0.90f), H, 0x1C1A14, 0.55f);
    }

    // ───────────────────────── The rose maze ─────────────────────────

    static void RoseMaze(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.30f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz + 30 * U, new Ramp(0x2C2C64, 0x4C4484, 0x84609C, 0xC880A0, 0xF8A890, 0xFFCC94), 5, 0.05f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xD890A0));
        Brush.Stars(sky, e.Y(0.14f), 60, rng);
        Brush.Streaks(sky, e.Y(0.05f), e.Y(0.30f), new Ramp(0x6C5490, 0xB8749C, 0xFFA48C, 0xFFD49C), 13, 0.36f, 1, 200 * U, 8 * U);
        var far = e.Sheet(0.05f);
        for (int i = 0; i < 120; i++) { float x = (float)rng.NextDouble() * W; Brush.Crown(far, x, hz + (6 - 14 * (float)rng.NextDouble()) * U, 14 * U, 11 * U, new Ramp(0x2C2848, 0x44385C, 0x745468, 0xB87C74), V(0.5f, -0.5f), rng, 0.3f, 0, 0.9f, 6); }
        for (int i = 0; i < 90; i++) Brush.Crown(far, (float)rng.NextDouble() * W, hz + (14 + 16 * (float)rng.NextDouble()) * U, 15 * U, 12 * U, new Ramp(0x201C3C, 0x342C50, 0x5C4460, 0x9C6C70), V(0.5f, -0.5f), rng, 0.3f, 0, 0.9f, 6);
        Brush.Slope(far, _ => hz + 24 * U, hz + 60 * U, new Ramp(0x201C3C, 0x342C50, 0x4C3C5C), (_, _) => 0.4f, rng, 2, 6, 0.1f);
        foreach (var (x, h) in new[] { (0.10f, 56f), (0.17f, 70f), (0.84f, 64f), (0.92f, 78f) }) Brush.Spruce(far, e.X(x), hz + 16 * U, h * U, new Ramp(0x201C3C, 0x34304C, 0x5C4C58, 0xA8786C), V(0.5f, -0.5f), (int)(x * 99), 0, null, 0.10f);

        // From the terrace: hedge within hedge, and a pavilion in the middle of them.
        var maze = e.Sheet(0.35f);
        const float g = -4.1f;
        var sp = new Space(e, e.X(0.52f), hz, 360 * U) { Sky = 0.40f, Up = 0.14f, Corners = 0.16f, CornerReach = 0.9f, Air = 0xB07C9C, Far = 52 };
        var gravel = new Ramp(0x3C2C48, 0x6C5064, 0xA88080, 0xE0B49C, 0xFFE0BC);
        var leaf = new Ramp(0x0C1C28, 0x183434, 0x2C5C40, 0x5C8C50, 0xA8C070, 0xF0E8A0);
        var roses = new[] { new Ramp(0x7C1838, 0xD03C5C, 0xFF8C94, 0xFFD8D0), new Ramp(0x9C4C70, 0xF098B0, 0xFFD0D4, 0xFFF4F0), new Ramp(0x8C2014, 0xE05030, 0xFF9C64, 0xFFE0B0) };
        sp.Pane(new(-24, g, 3.4f), new(48, 0, 0), new(0, 0, 44), Stuff.Plain(gravel, 0.02f, 0.2f, 3));
        int kind = 0;
        Func<Spot, Mat?> Hedge(int k) => s =>
        {
            // Leaves in clumps, and roses wherever one has opened.
            // (Each somewhere else in its patch of the hedge, big ones and buds.)
            for (int layer = 0; layer < 2; layer++)
            {
                float cell = layer == 0 ? 0.27f : 0.19f, su = s.U / cell + layer * 0.37f, sv = s.V / cell + layer * 0.61f;
                int a = (int)MathF.Floor(su), b = (int)MathF.Floor(sv);
                float size = 0.16f + 0.16f * N.H(a, b, k + 3), du = su - a - size - (1 - 2 * size) * N.H(a, b, k + 1), dv = sv - b - size - (1 - 2 * size) * N.H(a, b, k + 2), d = (du * du + dv * dv) / (size * size);
                if (d < 1 && N.H(a, b, k + layer * 9) < 0.62f * N.Smooth(0.40f, 0.66f, N.F(a / 5f, b / 4f, k + 7, 2))) return new Mat(roses[(k + (int)(N.H(a, b, k + 5) * 1.3f)) % 3], 0.16f - d * 0.22f - dv * 0.3f + (d is > 0.2f and < 0.4f ? -0.10f : 0));
            }
            return new Mat(leaf, -0.02f + (N.F(s.U * 8, s.V * 8, k, 3) - 0.5f) * 0.44f);
        };
        void Row(float x0, float z0, float x1, float z1, float high = 1.45f) => sp.Box(MathF.Min(x0, x1) - 0.32f, g, MathF.Min(z0, z1) - 0.32f, MathF.Max(x0, x1) + 0.32f, g + high, MathF.Max(z0, z1) + 0.32f, Hedge(++kind));
        const float cz = 17.5f;
        for (int ring = 0; ring < 4; ring++)
        {
            float rx = 3.5f + ring * 2.7f, rz = 2.8f + ring * 2.15f, gap = 0.95f;
            float gate = ring % 2 == 0 ? 0 : rx * 0.55f * (ring == 1 ? 1 : -1);
            Row(-rx, cz - rz, gate - gap, cz - rz); Row(gate + gap, cz - rz, rx, cz - rz);
            Row(-rx, cz + rz, rx, cz + rz);
            Row(-rx, cz - rz, -rx, ring == 2 ? cz - 0.8f : cz + rz); if (ring == 2) Row(-rx, cz + 1.2f, -rx, cz + rz);
            Row(rx, cz - rz, rx, ring == 1 ? cz : cz + rz); if (ring == 1) Row(rx, cz + 1.8f, rx, cz + rz);
        }
        Row(1.4f, cz - 7.0f, 1.4f, cz - 5.3f); Row(-4.8f, cz - 9.1f, -4.8f, cz - 7.3f); Row(4.6f, cz - 9.1f, 4.6f, cz - 7.3f);
        // The pavilion: eight pillars and a round roof.
        var marble = new Ramp(0x4C3C5C, 0x8C6C80, 0xD0A49C, 0xFFDCC0, 0xFFF8E8);
        var copper = new Ramp(0x1C3444, 0x3C6468, 0x6C9C8C, 0xB8D0A8, 0xFFF0C8);
        sp.Drum(0, cz, 1.9f, g, g + 0.28f, Stuff.Stones(marble, 0.14f, 0.5f, 5, 0.08f, 0.1f));
        for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4 + 0.39f; sp.Drum(MathF.Cos(a) * 1.5f, cz + MathF.Sin(a) * 1.5f, 0.12f, g + 0.28f, g + 2.7f, Stuff.Plain(marble, 0.14f)); }
        sp.Drum(0, cz, 1.8f, g + 2.7f, g + 2.95f, Stuff.Plain(marble, 0.16f));
        sp.Drum(0, cz, 1.85f, g + 2.95f, g + 3.9f, Stuff.Plain(copper, 0.12f), 0.9f);
        sp.Drum(0, cz, 0.9f, g + 3.9f, g + 4.4f, Stuff.Plain(copper, 0.18f), 0.1f);
        sp.Lamp(0, g + 1.9f, cz, 8.5f, 0.62f, 0xFFB860, true);
        foreach (var (x, z) in new[] { (-6.0f, 10.4f), (5.9f, 9.6f), (-0.9f, 8.0f) }) sp.Lamp(x, g + 1.9f, z, 5.5f, 0.42f, 0xFFB060, false);
        sp.Paint(maze);
        var lamp = sp.At(0, g + 1.9f, cz);
        Brush.Glow(maze, lamp.X, lamp.Y, 30 * U, 24 * U, 0xFFD890, 0.8f);
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y, 24 * U), (lamp.X, lamp.Y, 90 * U) }, 0xFFB050, 0.22f, 0.15f, 2));
        foreach (var (x, z) in new[] { (-6.0f, 10.4f), (5.9f, 9.6f), (-0.9f, 8.0f) })
        {
            var p = sp.At(x, g, z);
            float q = sp.Scale(z);
            var l = Build.LampPost(maze, p.X, p.Y, q * 2.1f, 0.4f);
            e.Stir(new Flicker(new[] { (l.X, l.Y, 9 * U), (l.X, l.Y, 40 * U) }, 0xFFB860, 0.24f, 0.15f, 2));
        }
        var light = V(0.1f, -0.7f);
        if (e.Friend is { } friend) Person(e, sp, maze, 1.10f, g, 7.6f, friend, light, 0.52f, true, 0x6C4C74, 0.06f, f => f.Side(carry: true, what: 0xF07088), 0.030f);
        Person(e, sp, maze, 0.40f, g, 7.5f, e.Look, light, 0.52f, false, 0x6C4C74, 0.06f, f => f.Side(wave: true), 0.030f);
        e.Stir(new Fireflies(e, 26, e.X(0.05f), e.Y(0.42f), e.X(0.95f), e.Y(0.92f)));

        // The terrace: a stone rail, and more roses climbing over it.
        var front = e.Sheet(1);
        var stone = new Ramp(0x181430, 0x342A48, 0x64506C, 0xA88490, 0xF0C4AC);
        float rail = e.Y(0.875f);
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < 11 * U; y++) front.Set(x, (int)rail + y, stone[y < 3 * U ? 0.80f : 0.46f - y / (40 * U)]);
            for (int y = (int)(41 * U); y < 60 * U; y++) front.Set(x, (int)rail + y, stone[0.34f]);
        }
        for (float x = -6 * U; x < W + 10 * U; x += 25 * U)
            for (int y = (int)(10 * U); y < 42 * U; y++) { float t = (y / U - 10) / 32, half = (3.0f + 5.6f * MathF.Pow(MathF.Sin(MathF.PI * MathF.Min(1, t * 1.15f)), 1.4f)) * U; for (int xx = (int)-half; xx <= half; xx++) front.Set((int)x + xx, (int)rail + y, stone[0.44f - xx / half * 0.24f]); }
        foreach (var (x0, x1) in new[] { (-0.03f, 0.30f), (0.66f, 1.03f) })
            for (int i = 0; i < 46; i++)
            {
                float f = (float)rng.NextDouble(), edge = x0 < 0.3f ? 1 - f : f, x = e.X(MathHelperLerp(x0, x1, f)), y = rail - 2 * U - 46 * U * edge * edge * (float)rng.NextDouble() + 12 * U * (float)rng.NextDouble();
                Brush.Clump(front, x, y, 13 * U, 10 * U, new Ramp(0x080E1C, 0x142830, 0x2C4C3C, 0x6C8858), V(0.2f, -0.7f), rng, 0.34f, 0, 0.9f);
                if (i % 2 == 0) Brush.Rose(front, x, y - 4 * U, (4.4f + 3 * (float)rng.NextDouble()) * U, roses[i % 3], V(0.2f, -0.7f), rng, 0.52f);
            }
        Brush.Sink(front, e.Y(0.93f), H, 0x120E28, 0.5f);
        e.Stir(new Falling(e, 14, new uint[] { 0xFF9CA8, 0xFFD0D0, 0xF07088 }, 11, 6, 9, 2, turning: true));
    }

    // ───────────────────────── The lily pond ─────────────────────────

    static void LilyPond(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float shore = e.Y(0.50f);
        var toSun = V(0.6f, -0.65f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, shore, new Ramp(0x9CD0DC, 0xC4E4D8, 0xECF4CC, 0xFFF8D0), 5, 0.05f);
        Brush.Glow(sky, e.X(0.66f), e.Y(0.14f), 230 * U, 150 * U, 0xFFFFE0, 0.8f);
        // The garden round it: soft trees, one before the other.
        var trees = e.Sheet(0.04f);
        var pale = new Ramp(0x4C8C7C, 0x74AC80, 0xACD08C, 0xE4F0A8, 0xFFFFD8);
        for (int i = 0; i < 60; i++) { float x = R() * W, u = MathF.Abs(x / W - 0.63f); Brush.Crown(trees, x, shore - (16 + 190 * u * R()) * U, (22 + 16 * R()) * U, (18 + 14 * R()) * U, pale.Through(0xE8F4D0, 0.35f * R()), toSun, rng, 0.3f, 0, 1, 8); }
        var lush = new Ramp(0x123C38, 0x1F5C40, 0x3F8848, 0x84B858, 0xD0E484, 0xFFFFC8);
        for (int i = 0; i < 34; i++) { float x = R() * W, u = MathF.Abs(x / W - 0.60f); if (u < 0.10f) continue; Brush.Crown(trees, x, shore - (6 + 120 * u * R()) * U, (20 + 16 * R()) * U, (16 + 13 * R()) * U, lush, toSun, rng, 0.32f, 0, 1, 8); }
        Brush.Slope(trees, x => shore - 7 * U - 3 * U * N.V(x / (20 * U), 4, 2), shore + 1, lush, (_, _) => 0.5f, rng, 2, 4, 0.3f);
        for (int i = 0; i < 120; i++) Brush.Rose(trees, R() * W, shore - 8 * U * R(), (1.4f + 1.6f * R()) * U, Hue(new uint[] { 0xF078A0, 0xF8D848, 0xB070D8, 0xFFFFFF }[i % 4]), toSun, rng, 0.62f);
        Brush.Haze(trees, shore - 40 * U, shore + 6 * U, 0xFFFFE0, 0.30f, 5, 0.6f);

        // The bridge, green, in one low bow from bank to bank.
        var bridge = e.Sheet(0.10f);
        var paint = new Ramp(0x0C3430, 0x1C5C48, 0x3C9068, 0x84C894, 0xE4FCC8);
        float b0 = e.X(0.16f), b1 = e.X(0.84f), mid = (b0 + b1) / 2;
        float Deck(float x) { float u = (x - mid) / ((b1 - b0) / 2); return e.Y(0.415f) + 46 * U * u * u; }
        for (int x = (int)b0; x < b1; x++)
        {
            for (int y = 0; y < 9 * U; y++) bridge.Set(x, (int)Deck(x) + y, y < 2 * U ? new Ramp(0x6C5438, 0xC8A870, 0xFFF0C0)[0.7f] : paint[0.34f - y / (40 * U)]);
        }
        foreach (float f in new[] { 0.28f, 0.42f, 0.58f, 0.72f }) for (int q = 0; q < 2; q++) Brush.Beam(bridge, V(e.X(f) + q * 7 * U, Deck(e.X(f)) + 6 * U), V(e.X(f) + q * 7 * U, shore + 26 * U), 4 * U, paint, 0.36f + q * 0.1f, 1, 3);
        Two(e, bridge, e.X(0.470f), Deck(e.X(0.470f)) + 2 * U, U * 1.18f, toSun, 0.54f, 0xB0D8B8, 0.08f, f => f.Side(), f => f.Side(wave: true), 27);
        for (int x = (int)b0; x < b1; x++)
        {
            foreach (var (up, thick, t) in new[] { (27f, 3.4f, 0.74f), (14f, 2.2f, 0.60f) }) for (int y = 0; y < thick * U; y++) bridge.Set(x, (int)(Deck(x) - up * U) + y, paint[t - y / (12 * U)]);
            if ((x - (int)b0) % (int)(22 * U) < 3 * U) for (int y = (int)(-31 * U); y < 4 * U; y++) bridge.Set(x, (int)Deck(x) + y, paint[0.62f - (x - (int)b0) % (int)(22 * U) * 0.08f]);
        }

        // The pond: everything once more, upside down, and the lilies lying on it.
        var pond = e.Sheet(0.12f);
        Brush.Water(pond, new[] { sky, trees, bridge }, shore, H, new Ramp(0x9CCCA8, 0x5CA08C, 0x34787C, 0x1C5468, 0x103C54), 5, 0.45f, 0.74f, null, 0.9f);
        var pad = new Ramp(0x0C3C38, 0x1C6444, 0x4C9C4C, 0x9CD064, 0xECFCA0);
        var bloom = new[] { new Ramp(0xC0587C, 0xF8A0B8, 0xFFE0E4, 0xFFFFFF), new Ramp(0xC0A8B8, 0xF4ECF0, 0xFFFFFF), new Ramp(0xC88820, 0xFFDC60, 0xFFFCC8) };
        var pads = new List<(float X, float Y, float R, int K)>();
        for (int i = 0; i < 300; i++)
        {
            float d = 0.05f + 0.95f * MathF.Pow(R(), 1.3f), x = R() * W, y = shore + d * (H - shore) * 0.98f;
            if (N.F(x / (90 * U), y / (34 * U), 6, 3) < 0.50f) continue;
            pads.Add((x, y, (3 + 17 * d) * U * (0.7f + 0.5f * R()), i));
        }
        foreach (var (x, y, r, k) in pads.OrderBy(p => p.Y))
        {
            float notch = N.H(k, 1, 4) * 6.3f;
            for (int yy = (int)(-r * 0.36f); yy <= r * 0.36f + 1; yy++) for (int xx = (int)-r; xx <= r; xx++)
            {
                float d = xx * xx / (r * r) + yy * yy / (r * r * 0.13f);
                if (d > 1) { if (d < 1.5f && yy > 0) pond.Tint((int)x + xx, (int)y + yy, Tone.Rgb(0x0C3444), 0.5f); continue; }
                float a = MathF.Atan2(yy / 0.36f, xx), off = MathF.Abs(MathF.IEEERemainder(a - notch, MathF.Tau));
                if (off < 0.22f && d > 0.02f) continue;
                pond.Set((int)x + xx, (int)y + yy, pad[0.52f + (d > 0.8f ? 0.18f : 0) + xx / r * 0.12f + (MathF.Abs(MathF.Sin(a * 5)) < 0.16f ? 0.1f : 0) + (N.H(k, 2, 3) - 0.5f) * 0.24f]);
            }
            if (N.H(k, 3, 5) < 0.30f && r > 5 * U)
            {
                // A lily, its petals in two rings.
                var b = bloom[k % 3];
                float q = r * 0.42f, cy = y - q * 0.5f;
                for (int ring = 0; ring < 2; ring++) for (int p = 0; p < 9; p++)
                {
                    float a = MathF.PI * (p + ring * 0.5f) / 8.5f, len = q * (ring == 0 ? 1.25f : 0.85f);
                    Brush.Beam(pond, V(x, cy + q * 0.35f), V(x + MathF.Cos(a) * len, cy + q * 0.2f - MathF.Sin(a) * len * (ring == 0 ? 0.7f : 0.95f)), MathF.Max(1.2f, q * 0.34f), b, 0.56f + ring * 0.16f + MathF.Cos(a) * 0.12f, -1, p);
                }
                for (int yy = (int)(-q * 0.2f); yy <= q * 0.2f; yy++) for (int xx = (int)(-q * 0.2f); xx <= q * 0.2f; xx++) pond.Set((int)x + xx, (int)(cy - q * 0.1f) + yy, Tone.Rgb(0xFFD040));
            }
        }
        e.Stir(new Rings(e, Enumerable.Range(0, 5).Select(_ => (R() * W, shore + (0.2f + 0.6f * R()) * (H - shore), 12 * U)), 0xF4FFE8, 5));
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => (R() * W, shore + R() * (H - shore) * 0.8f)), 0xFFFFF0, 0.9f, 1.1f, 4));
        e.Stir(new Motes(e, 60, e.X(0.2f), e.Y(0.1f), e.X(1), e.Y(0.8f), (_, _) => 0.8f, 0xFFFFD0));

        // Willows let their branches down in front of it.
        var front = e.Sheet(1);
        var dark = new Ramp(0x0A2828, 0x144038, 0x2C6840, 0x70A04C, 0xD4E47C);
        for (int i = 0; i < 74; i++)
        {
            float u = i % 2 == 0 ? 0.27f * MathF.Pow(R(), 1.3f) - 0.02f : 1.02f - 0.20f * MathF.Pow(R(), 1.3f), edge = u < 0.5f ? 1 - (u + 0.02f) / 0.29f : (u - 0.80f) / 0.22f;
            float x = e.X(u), len = (60 + 250 * edge * R()) * U, ph = R() * 6;
            for (int y = (int)(-10 * U); y < len; y++) { float xx = x + MathF.Sin(y / (50 * U) + ph) * 6 * U; front.Set((int)xx, y, dark[0.4f]); if (y % Math.Max(2, (int)(4 * U)) == 0) Brush.Beam(front, V(xx, y), V(xx + (N.H(i, y, 3) - 0.5f) * 10 * U, y + 8 * U), 2 * U, dark, 0.46f + 0.36f * N.H(i, y, 5) + (y / len) * 0.1f, 1, y); }
        }
        Verge(e, front, dark, toSun, (0.24f, 34), (0.74f, 38), 24, 58, 34, 0x0A2828, Hue(0x7C64D8), Hue(0xF0D040), Hue(0x5C88E8));
    }

    // ───────────────────────── Tea hills in the mist ─────────────────────────

    static void TeaHills(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.44f);
        var sun = V(e.X(0.24f), e.Y(0.20f));
        var toSun = V(-0.6f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x90B8CC, 0xB4D0D0, 0xDCE4D0, 0xFCECC8, 0xFFF4D8), 5, 0.05f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xF4ECD4));
        Brush.Glow(sky, sun.X, sun.Y, 260 * U, 160 * U, 0xFFFCE0, 0.8f);
        Brush.Disc(sky, sun.X, sun.Y, 15 * U, 0xFFFFF8, 0xFFF8D8, 70 * U, 0.8f);
        var far = e.Sheet(0.04f);
        foreach (var (y, amp, c0, c1, s) in new[] { (0.30f, 62f, 0xA4C4C8u, 0xDCE4D8u, 3), (0.38f, 44f, 0x7CAAA8u, 0xC4D8C4u, 7) })
        {
            var ridge = Brush.Ridge(e.Y(y), amp * U, 130 * U, s, 4, 0.42f);
            Brush.Slope(far, ridge, H, new Ramp(c0, c1, 0xF8F4DC), (x, yy) => 0.36f + (N.F(x / (30 * U), yy / (10 * U), s, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.14f);
            Brush.Haze(far, e.Y(y) + 10 * U, e.Y(y) + 80 * U, 0xF8F0DC, 0.8f, s, 0.4f);
        }

        // Round hills combed with rows of tea, one behind the other, with mist lying between them.
        var tea = new Ramp(0x103828, 0x1F5C34, 0x4A8C3C, 0x8CBC4C, 0xD4E878, 0xFFFFC0);
        float Hill(Sheet s, float cx, float top, float rx, float ry, float rowH, float air, int seed)
        {
            var r = tea.Through(0xE8ECD0, air);
            s.Each((int)(cx - rx), (int)top, (int)(cx + rx), H, (x, y) =>
            {
                float u = (x - cx) / rx, brow = top + ry * (1 - MathF.Sqrt(MathF.Max(0, 1 - u * u))) * 1.05f;
                if (y < brow) return null;
                // The rows follow the hill round: level near the brow, falling away to its sides.
                float down = (y - top - ry * u * u * 0.62f) / (rowH * (1 + (y - top) / ry * 1.3f)) + (N.V(x / (50 * U), y / (60 * U), seed) - 0.5f) * 1.1f, row = MathF.Floor(down), f = down - row;
                float bush = N.F(x / (3.6f * U) + row * 7, row * 3 + f * 1.6f, seed, 2) - 0.5f;
                if (f > 0.80f + bush * 0.3f) return new Ramp(0x24302C, 0x5C5438, 0x9C8C54).Through(0xE8ECD0, air)[0.5f];
                return r[0.72f - f * 0.62f + bush * 0.5f + u * toSun.X * 0.30f - (y - brow) / (H * 1.7f)];
            });
            return top;
        }
        var back = e.Sheet(0.10f);
        Hill(back, e.X(0.74f), e.Y(0.375f), 210 * U, 130 * U, 6 * U, 0.42f, 3);
        Hill(back, e.X(0.10f), e.Y(0.40f), 190 * U, 130 * U, 6 * U, 0.40f, 5);
        for (int i = 0; i < 26; i++) Brush.FarTree(back, e.X(0.74f) + (R() - 0.5f) * 130 * U, e.Y(0.385f) + 5 * U, (9 + 9 * R()) * U, new Ramp(0x3C7470, 0x5C9478, 0x9CBC84, 0xE4E8B0), toSun, rng);
        Brush.Haze(back, e.Y(0.52f), e.Y(0.80f), 0xFCF4E0, 0.85f, 8, 0.5f);
        e.Stir(new MistBanks(e, 14, e.Y(0.50f), e.Y(0.64f), 0xFFFCF0, 0.30f, 6, 60));
        var mids = e.Sheet(0.20f);
        Hill(mids, e.X(0.40f), e.Y(0.505f), 200 * U, 130 * U, 9 * U, 0.18f, 9);
        // A resting house on top, with a curved roof.
        var hut = V(e.X(0.415f), e.Y(0.520f));
        var roof = new Ramp(0x141C28, 0x2C3C48, 0x5C7070, 0xA8B49C);
        foreach (float x in new[] { -16f, -6f, 6f, 16f }) Brush.Beam(mids, hut + V(x * U, 0), hut + V(x * U, -22 * U), 2.6f * U, new Ramp(0x3C1414, 0x8C2C24, 0xD86040), 0.6f, -1, 3);
        for (int y = 0; y < 6 * U; y++) for (int x = (int)(-18 * U); x < 18 * U; x++) mids.Set((int)hut.X + x, (int)hut.Y - y, new Ramp(0x4C2C1C, 0xA06C3C, 0xE8B870)[y > 4.6f * U ? 0.9f : 0.5f]);
        for (int y = 0; y < 17 * U; y++) { float t = y / (17 * U), half = (31 * MathF.Pow(1 - t, 1.8f) + 2) * U; for (int x = (int)-half; x <= half; x++) mids.Set((int)hut.X + x, (int)(hut.Y - 21 * U - y - 5 * U * MathF.Pow(MathF.Abs(x) / (31 * U), 3)), roof[0.55f - x / (70 * U) - (y % (int)(4 * U) == 0 ? 0.16f : 0)]); }
        Brush.Haze(mids, e.Y(0.68f), e.Y(0.90f), 0xF8F4DC, 0.7f, 4, 0.5f);
        e.Stir(new MistBanks(e, 10, e.Y(0.64f), e.Y(0.74f), 0xFFFCF0, 0.26f, 8, 66));
        e.Stir(new Birds(e, 5, e.X(0.56f), e.Y(0.22f), 90 * U, 0x5C7C84, across: true));

        var near = e.Sheet(0.45f);
        Hill(near, e.X(0.66f), e.Y(0.700f), 400 * U, 150 * U, 17 * U, 0, 15);
        Two(e, near, e.X(0.600f), e.Y(0.800f), U * 1.44f, toSun, 0.52f, 0xC0D4B8, 0.08f, f => f.Side(carry: true, what: 0x8CB848), f => f.Side(carry: true, what: 0xA8C858), 32, 1);
        foreach (int i in Enumerable.Range(0, 24).OrderBy(i => N.H(i, 4, 8))) Brush.Crown(near, e.X(0.600f) + (N.H(i, 5, 8) - 0.40f) * 210 * U, e.Y(0.822f) + 9 * U * N.H(i, 4, 8), 14 * U, 9 * U, tea, toSun, rng, 0.3f, 0, 1, 6);

        // Tea close by, dewy, with a white flower here and there, and a branch across the top.
        var front = e.Sheet(1);
        var dark = new Ramp(0x0A2824, 0x14442C, 0x2F6C34, 0x74A444, 0xD4E47C);
        for (int i = 0; i < 120; i++)
        {
            float x = R() * W, q = MathF.Pow(MathF.Abs(x / W - 0.55f) * 1.9f, 1.4f), y = e.Y(1.02f) - 62 * U * q * R() + 4 * U;
            Brush.Clump(front, x, y, 17 * U, 12 * U, dark, toSun, rng, 0.42f, 0, 1);
            if (i % 6 == 0) { Brush.Rose(front, x, y - 8 * U, 4 * U, new Ramp(0xB8C0A0, 0xF8F8EC, 0xFFFFFF), toSun, rng, 0.7f); Brush.Rose(front, x, y - 8 * U, 1.4f * U, Hue(0xFFC840), toSun, rng); }
        }
        Oak(e, front, V(e.X(1.05f), e.Y(0.80f)), 330 * U, new Ramp(0x140C14, 0x2C2020, 0x5C4434, 0x9C7C54), new Ramp(0x0A2824, 0x164834, 0x3C7440, 0x8CAC50, 0xE4E88C), rng, toSun, 0.9f, -1, 0.9f, 0.1f, 0.5f);
        Brush.Sink(front, e.Y(0.92f), H, 0x0A2420, 0.45f);
    }

    // ───────────────────────── The grape harvest ─────────────────────────

    static void GrapeHarvest(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.50f);
        var sun = V(e.X(0.20f), hz - 26 * U);
        var toSun = V(-0.75f, -0.45f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x4C74B4, 0x7C98C4, 0xB8B8C8, 0xF4C8A4, 0xFFDC94, 0xFFF0B4), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 300 * U, 160 * U, 0xFFF0A8, 0.8f);
        Brush.Streaks(sky, e.Y(0.03f), e.Y(0.32f), new Ramp(0x9CA8CC, 0xE0C0B8, 0xFFDCA8, 0xFFF8D8), 31, 0.40f, 1, 180 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 13 * U, 0xFFFFF0, 0xFFF0A8, 70 * U, 0.85f);
        var far = e.Sheet(0.04f);
        Brush.Slope(far, Brush.Ridge(hz - 22 * U, 20 * U, 170 * U, 5), H, new Ramp(0x8088B4, 0xAC9CB4, 0xECBCA0), (x, y) => 0.4f + (N.F(x / (40 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        Brush.Slope(far, Brush.Ridge(hz - 4 * U, 13 * U, 110 * U, 15), H, new Ramp(0x6C7494, 0x9C8C88, 0xE4B884), (x, y) => 0.45f + (N.F(x / (24 * U), y / (6 * U), 4, 3) - 0.5f) * 0.5f, rng, 3, 7, 0.14f);
        Brush.Haze(far, hz - 30 * U, hz + 14 * U, 0xFFDCB0, 0.4f, 6, 0.4f);

        // The village on its hill: walls, a gate, a tower, roofs one over the other.
        var hill = e.Sheet(0.10f);
        float Hump(float x) { float u = (x - e.X(0.70f)) / (190 * U); return hz + 14 * U - 92 * U * MathF.Exp(-u * u * 3.4f) - 26 * U * MathF.Exp(-MathF.Pow((x - e.X(0.93f)) / (110 * U), 2)) - 20 * U * MathF.Exp(-MathF.Pow((x - e.X(0.50f)) / (90 * U), 2)) + (N.F(x / (44 * U), 7, 9, 3) - 0.5f) * 26 * U + (N.V(x / (30 * U), 3, 4) - 0.5f) * 8 * U; }
        Brush.Slope(hill, Hump, H, new Ramp(0x34402C, 0x5C6838, 0xA0944C, 0xE8C870), (x, y) => 0.42f + (Hump(x + 8 * U) - Hump(x - 8 * U)) / (16 * U) * -0.34f + (N.F(x / (16 * U), y / (5 * U), 5, 3) - 0.5f) * 0.5f, rng, 2, 6, 0.2f);
        var wall = new Ramp(0x4C3834, 0x8C6850, 0xCCA070, 0xF8D498, 0xFFF4CC);
        var tiles = new Ramp(0x4C2420, 0x8C4430, 0xCC7444, 0xF4B070);
        for (int row = 0; row < 4; row++) for (int i = 0; i < 10 - row * 2; i++) { float x = e.X(0.70f) + (i - (9 - row * 2) / 2f + (R() - 0.5f) * 0.4f) * 14.5f * U; Build.Cottage(hill, x, Hump(x) + (12 - row * 9) * U, (13 + 4 * R()) * U, wall, tiles, -1, 0.58f, false, rng); }
        Build.Tower(hill, e.X(0.715f), Hump(e.X(0.70f)) - 12 * U, 13 * U, 52 * U, wall, 0.56f, -1, 4, true, tiles, 0.3f);
        Build.Tower(hill, e.X(0.665f), Hump(e.X(0.70f)) - 4 * U, 10 * U, 34 * U, wall, 0.56f, -1, 8);
        foreach (var (x, h) in new[] { (0.545f, 40f), (0.560f, 52f), (0.850f, 48f), (0.868f, 60f), (0.885f, 42f), (0.60f, 30f) }) Brush.Spruce(hill, e.X(x), Hump(e.X(x)) + 7 * U, h * U, new Ramp(0x18282C, 0x2C4434, 0x68744C, 0xE0C070), toSun, (int)(x * 999), 0, null, 0.09f);
        e.Stir(new Birds(e, 9, e.X(0.52f), e.Y(0.20f), 70 * U, 0x5C5468));

        // The rows of vines, running down to us.
        var field = e.Sheet(0.25f);
        var vine = new Ramp(0x2C2018, 0x5C3C1C, 0xA86C24, 0xE0A434, 0xFFD868, 0xFFF4B4);
        var red = new Ramp(0x34141C, 0x742420, 0xC04C28, 0xF08C44, 0xFFD084);
        var soil = new Ramp(0x4C3428, 0x8C6040, 0xCC9860, 0xF8D09C);
        float vx = e.X(0.36f), vy = hz - 2 * U;
        field.Each(0, (int)hz + 8, W, H, (x, y) =>
        {
            float d = MathF.Max(2, y - vy), r = (x - vx) / d * 2.3f + 100.35f, row = MathF.Floor(r), s = r - row, deep = d / (H - vy), m = MathF.Abs(s - 0.5f) * 2;
            float bush = N.F(x / ((2 + 8 * deep) * U), y / ((1.6f + 7 * deep) * U), 12 + (int)row, 3) - 0.5f;
            if (m > 0.58f + bush * 0.6f) return soil[0.52f + (N.V(x / 5f, y / 2f, 3) - 0.5f) * 0.5f - deep * 0.14f + (s < 0.5f ? 0.1f : -0.14f)];
            return ((int)row % 3 == 0 ? red : vine)[0.50f + bush * 0.8f + (1 - m) * 0.14f - (s - 0.5f) * 0.34f + 0.10f * MathF.Exp(-deep * 6)];
        });
        Brush.Glow(field, sun.X, hz + 6 * U, 260 * U, 60 * U, 0xFFE0A0, 0.4f);
        // Pickers far down between the rows.
        Crowd(field, e.X(0.10f), e.X(0.62f), x => hz + (30 + 16 * N.V(x / 9f, 1, 4)) * U, 15 * U, 7, 6, 0.5f, 0xE0B080, 0.2f);

        var mid = e.Sheet(0.5f);
        // A cart with a tub of grapes on it.
        var wood = new Ramp(0x1C1014, 0x4C2C1C, 0x8C5C34, 0xD09C5C, 0xFFE0A0);
        var grape = new Ramp(0x1C1030, 0x44205C, 0x7C3C8C, 0xB878B8, 0xF4C8E4);
        var cart = V(e.X(0.760f), e.Y(0.850f));
        Brush.Planks(mid, (int)(cart.X - 52 * U), (int)(cart.Y - 42 * U), (int)(cart.X + 52 * U), (int)(cart.Y - 24 * U), wood, (x, y) => 0.52f - (x - cart.X) / (260 * U), 5, 6 * U, false);
        foreach (float x in new[] { -28f, 22f })
        {
            for (int y = 0; y < 34 * U; y++) { float half = (20 + 2.6f * MathF.Sin(y / (34 * U) * MathF.PI)) * U; for (int xx = (int)-half; xx <= half; xx++) mid.Set((int)(cart.X + x * U) + xx, (int)(cart.Y - 42 * U) - y, y > 7 * U && y < 11 * U || y > 24 * U && y < 28 * U ? Build.Iron[0.55f - xx / (60 * U)] : wood[0.56f - xx / (56 * U) + (((xx + 400) % (int)(6 * U)) < 1 ? -0.2f : 0)]); }
            for (int i = 0; i < 90; i++) { float a = R() * 6.3f, d = MathF.Sqrt(R()); Brush.Rose(mid, cart.X + (x + MathF.Cos(a) * d * 19) * U, cart.Y + (-77 - 9 * (1 - d) * R() + MathF.Sin(a) * d * 3) * U, 3 * U, grape, toSun, rng, 0.52f); }
        }
        Props.Gear(mid, cart.X - 34 * U, cart.Y - 16 * U, 18 * U, 0, wood, toSun, 0.2f, 0.56f, 8);
        Props.Gear(mid, cart.X + 34 * U, cart.Y - 16 * U, 18 * U, 0, wood, toSun, 0.5f, 0.56f, 8);
        Two(e, mid, e.X(0.520f), e.Y(0.870f), U * 1.46f, toSun, 0.52f, 0xC88C60, 0.06f, f => f.Side(carry: true, what: 0x7C3C8C), f => f.Side(carry: true, what: 0x9C50A0), 31);
        e.Stir(new Motes(e, 60, e.X(0), e.Y(0.4f), e.X(0.8f), e.Y(0.9f), (_, _) => 0.8f, 0xFFF0B8));

        // A pergola over us, heavy with grapes.
        var front = e.Sheet(1);
        var leafDark = new Ramp(0x1C1414, 0x44281C, 0x8C5420, 0xD89834, 0xFFE07C);
        Brush.Beam(front, V(0, e.Y(0.035f)), V(W, e.Y(0.015f)), 13 * U, wood, 0.34f, 1, 3);
        Brush.Beam(front, V(e.X(0.035f), H), V(e.X(0.030f), 0), 17 * U, wood, 0.36f, 1, 5);
        for (int i = 0; i < 90; i++) { float x = R() * W, edge = MathF.Pow(MathF.Abs(x / W - 0.55f) * 2, 1.4f); Brush.Clump(front, x, e.Y(0.02f) + (6 + 34 * edge * R()) * U, 17 * U, 11 * U, i % 4 == 0 ? red.Through(0x1C1414, 0.3f) : leafDark, toSun, rng, 0.46f, 0.05f, 1); }
        foreach (var (x, y, n) in new[] { (0.09f, 0.115f, 6), (0.165f, 0.085f, 5), (0.245f, 0.07f, 4), (0.80f, 0.075f, 5), (0.875f, 0.10f, 6), (0.955f, 0.12f, 7), (0.40f, 0.055f, 3) })
            for (int r = 0; r < n; r++) for (int i = 0; i < Math.Max(1, n - r); i++) Brush.Rose(front, e.X(x) + (i - (n - r - 1) / 2f) * 7.6f * U + (R() - 0.5f) * 2 * U, e.Y(y) + r * 6.6f * U, 4.4f * U, grape, toSun, rng, 0.46f);
        Verge(e, front, new Ramp(0x140E14, 0x2C2018, 0x5C441C, 0xA88030, 0xF0CC70), toSun, (0.30f, 26), (0.70f, 34), 18, 44, 24, 0x140E18, Hue(0xE04830), Hue(0xF8C848));
        e.Stir(new Falling(e, 22, new uint[] { 0xF0A030, 0xD05C28, 0xFFD468 }, 14, 9, 11, 3, turning: true));
    }

    // ───────────────────────── The bluebell wood ─────────────────────────

    static void BluebellWood(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.56f);
        var toSun = V(0.6f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, H, new Ramp(0xC4E89C, 0xE4F8B4, 0xF8FFD4, 0xE8F4CC, 0xB8D4C4, 0x9CB8D0), 5, 0.05f);
        Brush.Glow(sky, e.X(0.64f), e.Y(0.28f), 230 * U, 190 * U, 0xFFFFE8, 0.85f);
        // Beeches, tall and grey, row behind row, into the light.
        var far = e.Sheet(0.04f);
        var bark = new Ramp(0x1C2830, 0x3C4C4C, 0x6C7C6C, 0xA8B08C, 0xE4E8B4);
        void Trunk(Sheet s, float x, float foot, float w, float air, int seed, float top = 0)
        {
            var r = bark.Through(0xDCECC4, air);
            float lean = (N.H(seed, 2, 3) - 0.5f) * 0.10f;
            for (int y = (int)top; y < foot; y++)
            {
                float t = (foot - y) / H, half = w * (0.5f - 0.10f * t + 0.5f * MathF.Exp(-(foot - y) / (w * 0.8f))), cx = x + lean * (foot - y) + (N.V(y / (60 * U), 1, seed) - 0.5f) * w * 0.3f;
                for (int xx = (int)-half; xx <= half; xx++) { float u = xx / half; s.Set((int)cx + xx, y, r[0.36f + u * 0.30f * toSun.X / 0.6f - u * u * 0.08f + (N.F((cx + xx) / (4 * U), y / (22 * U), seed, 3) - 0.5f) * 0.4f + (N.V(xx / 3f, y / (7 * U), seed) > 0.8f ? -0.12f : 0)]); }
            }
        }
        for (int i = 0; i < 44; i++) Trunk(far, R() * W, hz + 6 * U * R(), (3 + 4 * R()) * U, 0.72f - 0.1f * R(), i);
        var leaf = new Ramp(0x3C7C3C, 0x6CAC44, 0xA8D858, 0xE0F888, 0xFFFFD0);
        for (int i = 0; i < 70; i++) Brush.Crown(far, R() * W, e.Y(0.30f) * MathF.Pow(R(), 0.8f), (24 + 18 * R()) * U, (12 + 9 * R()) * U, leaf.Through(0xF4FFD8, 0.5f), toSun, rng, 0.3f, 0.1f, 1, 7);
        var mid = e.Sheet(0.12f);
        for (int i = 0; i < 17; i++) Trunk(mid, (i + R() * 0.8f) / 16 * W, hz + (10 + 12 * R()) * U, (8 + 6 * R()) * U, 0.42f - 0.1f * R(), i + 60);

        // The ground is blue as far as there is ground, with one path through it.
        var floor = e.Sheet(0.20f);
        var blue = new Ramp(0x1C2458, 0x34409C, 0x5C6CD0, 0x94A0F0, 0xCCD4FF, 0xF4F4FF);
        var moss = new Ramp(0x143424, 0x2C5C30, 0x5C9040, 0xB0CC64, 0xF0FCA8);
        float Path(float y) { float d = (y - hz) / (H - hz); return e.X(0.565f) + MathF.Sin(d * 4.4f + 0.4f) * (12 + 50 * d) * U; }
        floor.Each(0, (int)hz, W, H, (x, y) =>
        {
            float top = hz + (N.V(x / (40 * U), 3, 5) - 0.5f) * 8 * U + 2 * U;
            if (y < top) return null;
            float d = (y - hz) / (H - hz), off = MathF.Abs(x - Path(y)) / ((5 + 58 * d) * U);
            float sunny = N.Smooth(0.45f, 0.66f, N.F(x / (70 * U), y / (12 * U), 9, 3));
            if (off < 1 + (N.V(x / 5f, y / 3f, 4) - 0.5f) * 0.4f) return new Ramp(0x4C4038, 0x8C7854, 0xC8B47C, 0xF8ECB8)[0.42f + sunny * 0.34f + (N.F(x / (10 * U), y / (3 * U), 5, 3) - 0.5f) * 0.6f];
            float c = (1 + 5 * d) * U, a = N.H((int)(x / c), (int)(y / (c * 0.8f)), 3), b = N.F(x / (c * 2.4f), y / (c * 1.4f), 6, 2);
            if (d > 0.05f && a < 0.26f) return moss[0.24f + b * 0.5f + sunny * 0.24f];
            return blue[0.30f + (a - 0.4f) * 0.34f + (b - 0.5f) * 0.5f + sunny * 0.30f + 0.14f * MathF.Exp(-d * 8)];
        });
        Brush.Rays(floor, e.X(0.80f), e.Y(-0.30f), 1.7f, 2.7f, 620 * U, 0xFFFFD8, 0.34f, 7, 10);
        Brush.Rays(mid, e.X(0.80f), e.Y(-0.30f), 1.7f, 2.7f, 620 * U, 0xFFFFD8, 0.30f, 7, 10);

        var near = e.Sheet(0.45f);
        void Bells(Sheet s, float x, float y, float h, float tone)
        {
            float bend = (R() - 0.5f) * 0.7f;
            Brush.Blade(s, x, y, h, bend, moss, tone);
            float hx = x + bend * h * 0.62f, way = MathF.Sign(bend + 0.001f);
            for (int k = 0; k < 6; k++) { float t = k / 5f; Brush.Beam(s, V(hx + way * (1 - t) * h * 0.14f - bend * h * 0.3f * t, y - h * (1 - 0.42f * t)), V(hx + way * (1 - t) * h * 0.14f - bend * h * 0.3f * t + way * h * 0.05f, y - h * (1 - 0.42f * t) + h * 0.13f), MathF.Max(1.4f, h * 0.085f), blue, tone + 0.14f + 0.2f * R(), 1, k); }
        }
        foreach (var (x, w) in new[] { (0.265f, 24f), (0.815f, 28f) }) Trunk(near, e.X(x), e.Y(0.78f), w * U, 0.10f, (int)(x * 100));
        float py = e.Y(0.845f);
        Two(e, near, Path(py) - 8 * U, py, U * 1.42f, toSun, 0.52f, 0x9CB8B0, 0.08f, f => f.Side(), f => f.Side(carry: true, what: 0x6C7CE0), 29);
        foreach (int i in Enumerable.Range(0, 130).OrderBy(i => N.H(i, 4, 8))) { float x = R() * W, y = e.Y(0.80f) + 60 * U * N.H(i, 4, 8); if (MathF.Abs(x - Path(y)) > (44 + 20 * N.H(i, 4, 8)) * U) Bells(near, x, y, (13 + 12 * N.H(i, 4, 8)) * U, 0.42f); }
        e.Stir(new Motes(e, 90, e.X(0.2f), e.Y(0.1f), e.X(1), e.Y(0.9f), (_, _) => 0.8f, 0xFFFFD8));
        e.Stir(new Birds(e, 3, e.X(0.50f), e.Y(0.36f), 60 * U, 0x4C6C5C, across: true));

        var front = e.Sheet(1);
        bark = new Ramp(0x080E18, 0x141E28, 0x2C3C3C, 0x5C6C58, 0xC0CC90);
        Trunk(front, e.X(0.045f), e.Y(1.02f), 60 * U, 0, 7);
        Trunk(front, e.X(0.985f), e.Y(1.02f), 46 * U, 0, 9);
        for (int i = 0; i < 44; i++) { float x = R() * W, edge = MathF.Pow(MathF.Abs(x / W - 0.55f) * 2, 1.3f); Brush.Clump(front, x, (-6 + 70 * edge * R()) * U, 26 * U, 15 * U, new Ramp(0x0C2C1C, 0x1C5428, 0x4C8C34, 0xACD450, 0xF4FFA0), toSun, rng, 0.42f, 0.1f, 1); }
        blue = new Ramp(0x101440, 0x242C78, 0x4450B4, 0x7C8CE8, 0xC4D0FF);
        moss = new Ramp(0x0A1C1C, 0x163828, 0x346034, 0x88AC50);
        foreach (int i in Enumerable.Range(0, 100).OrderBy(i => N.H(i, 3, 3))) { float x = N.H(i, 1, 5) * W, q = MathF.Abs(x / W - 0.55f) * 2; Bells(front, x, e.Y(1.0f) + 20 * U * N.H(i, 3, 3), (30 + 50 * q * (0.5f + 0.7f * N.H(i, 2, 5))) * U, 0.40f); }
        Brush.Sink(front, e.Y(0.93f), H, 0x0A1028, 0.5f);
    }

    // ───────────────────────── Poppies above the sea ─────────────────────────

    static void PoppyCliffs(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.36f);
        var toSun = V(-0.5f, -0.75f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3480CC, 0x58A4E0, 0x94CCEC, 0xD4ECF0, 0xF8F8E4), 5, 0.04f);
        Brush.Cumulus(sky, e.X(0.30f), e.X(0.80f), hz - 6 * U, e.Y(0.10f), new Ramp(0x90B4D8, 0xB8D0E4, 0xE8F0F0, 0xFFFFF8), new V3(-0.6f, -0.7f, 0.4f), 31, 15 * U);
        Brush.Streaks(sky, e.Y(0.02f), e.Y(0.2f), new Ramp(0x94C4E8, 0xD8ECF8, 0xFFFFFF), 8, 0.30f, 1, 200 * U, 7 * U);
        var sea = e.Sheet(0.05f);
        sea.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = (y - hz) / (H - hz), wave = N.F(x / ((20 + 90 * d) * U), y / ((1.2f + 8 * d) * U), 3, 4);
            // Darker over the deep, green where it's shallow.
            return new Ramp(0x1C5C9C, 0x2C80B8, 0x48A8CC, 0x7CD0D4, 0xC8F4E8)[0.22f + d * 0.85f + (wave - 0.5f) * 0.42f + (x / W - 0.5f) * -0.2f];
        });
        foreach (var (x, y, k) in new[] { (0.16f, 12f, 0.62f), (0.33f, 30f, 0.95f), (0.24f, 7f, 0.42f), (0.46f, 9f, 0.5f) }) SailBoat(sea, V(e.X(x), hz + y * U), k * U, new Ramp(0x3C2C2C, 0x8C5C44, 0xE0B08C), new Ramp(0xB8C8D8, 0xF4F4F0, 0xFFFFFF), 0.7f);
        e.Stir(new Glitter(e, Enumerable.Range(0, 90).Select(_ => (R() * W * 0.66f, hz + 6 * U + R() * R() * 170 * U)), 0xFFFFFF, 1, 1.6f, 3));

        // White cliffs, going on and on, with the green on top of them.
        var chalk = new Ramp(0x6C88A8, 0xA4B8C4, 0xDCE0D8, 0xFCF8E8, 0xFFFFFF);
        var turf = new Ramp(0x2C5C38, 0x54883C, 0x98BC4C, 0xDCE884);
        var cliffs = e.Sheet(0.10f);
        void Cliff(float x0, float top, float foot, float fall, float air, int seed)
        {
            float Brow(float x) => top - (x - x0) * fall + (N.F(x / (40 * U), 3, seed, 3) - 0.5f) * 20 * U;
            float Edge(float y) => x0 + (N.F(y / (24 * U), 3, seed + 1, 3) - 0.5f) * 34 * U - (y - top) * 0.10f;
            Brush.Rock(cliffs, (int)(x0 - 40 * U), (int)(top - 60 * U), W, (int)(foot + 10 * U), (x, y) => x > Edge(y) && y > Brow(x) && y < foot + (N.V(x / (12 * U), 1, seed) - 0.5f) * 8 * U, chalk.Through(0xB4D8E8, air), (x, y) => 0.66f - (x - x0) / (260 * U) * 0.2f - (y - top) / (foot - top) * 0.12f, toSun, seed, 20 * U, 2.6f);
            var green = turf.Through(0xB4D8D8, air);
            cliffs.Each((int)(x0 - 30 * U), (int)(top - 70 * U), W, (int)foot, (x, y) =>
            {
                float brow = Brow(x), deep = (3 + 9 * N.F(x / (13 * U), 2, seed + 5, 3)) * U;
                return x < Edge(brow) - 1 || y < brow - 2 * U || y > brow + deep ? null : green[0.70f - (y - brow) / deep * 0.3f + (N.V(x / 5f, y / 3f, seed) - 0.5f) * 0.4f];
            });
            for (int x = (int)(x0 - 20 * U); x < W; x++) for (int y = (int)(foot - 2 * U); y < foot + 8 * U; y++) if (N.F(x / (9 * U), y / (2 * U), seed, 3) > 0.45f + MathF.Abs(y - foot - 2 * U) / (10 * U)) cliffs.Set(x, y, Tone.Rgb(0xF8FFFC));
        }
        Cliff(e.X(0.50f), hz + 4 * U, hz + 30 * U, 0.05f, 0.46f, 3);
        Cliff(e.X(0.60f), hz + 2 * U, hz + 70 * U, 0.10f, 0.26f, 5);
        Cliff(e.X(0.735f), hz + 4 * U, hz + 148 * U, 0.20f, 0.06f, 7);
        e.Stir(new Birds(e, 9, e.X(0.52f), e.Y(0.30f), 130 * U, 0x5C7C94));

        // The meadow at the edge, red from end to end.
        var field = e.Sheet(0.40f);
        var grass = new Ramp(0x183C2C, 0x34682F, 0x74A03C, 0xC0D45C, 0xF4F4A0);
        var poppy = new Ramp(0x5C0C14, 0xB01C1C, 0xF04028, 0xFF7C48, 0xFFC890);
        float Top(float x) { float u = x / W; return e.Y(0.665f) - 30 * U * u + 36 * U * MathF.Pow(MathF.Max(0, 0.42f - u) * 2, 2) + (N.V(x / (50 * U), 3, 5) - 0.5f) * 10 * U; }
        Brush.Slope(field, Top, H, grass, (x, y) => 0.60f - (y - Top(x)) / (260 * U) + (N.F(x / (26 * U), y / (7 * U), 8, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.12f);
        Brush.Grass(field, x => Top(x) + 1 * U, H, 5 * U, 17 * U, grass, (x, y) => 0.66f - (y - Top(x)) / (260 * U) + (N.V(x / (20 * U), y / (9 * U), 6) - 0.5f) * 0.3f, rng, 0.2f, 0.45f);
        var heads = Enumerable.Range(0, 1500).Select(_ => (X: R() * W, D: MathF.Pow(R(), 1.5f))).Where(p => N.F(p.X / (70 * U), p.D * 5, 7, 3) > 0.40f).OrderBy(p => p.D).ToList();
        var pair = V(e.X(0.555f), Top(e.X(0.555f)) + 40 * U);
        bool drawn = false;
        foreach (var (x, d) in heads)
        {
            float y = Top(x) + 2 * U + d * 130 * U, r = (1.1f + 4.6f * d) * U;
            if (!drawn && y > pair.Y - 1 * U)
            {
                Two(e, field, pair.X, pair.Y, U * 1.40f, toSun, 0.56f, 0xA0C8D0, 0.05f, f => f.Side(wave: true), f => f.Side(carry: true, what: 0xF04028), 30);
                drawn = true;
            }
            for (int yy = (int)(-r * 0.7f); yy <= r * 0.7f; yy++) for (int xx = (int)-r; xx <= r; xx++) { float q = xx * xx / (r * r) + yy * yy / (r * r * 0.5f); if (q > 1) continue; field.Set((int)x + xx, (int)y + yy, q < 0.12f && r > 2.4f * U ? Tone.Rgb(0x2C0C18) : poppy[0.56f - yy / r * 0.34f + xx / r * toSun.X * 0.3f + (N.H((int)x, (int)y, 5) - 0.5f) * 0.2f]); }
        }
        e.Stir(new Motes(e, 30, e.X(0.1f), e.Y(0.5f), e.X(0.95f), e.Y(0.9f), (_, _) => 0.8f, 0xFFFFE0));

        var front = e.Sheet(1);
        Verge(e, front, new Ramp(0x0A2424, 0x164030, 0x347038, 0x80AC48, 0xE0E88C), toSun, (0.34f, 50), (0.66f, 44), 26, 66, 0, 0x0A2028);
        for (int i = 0; i < 46; i++)
        {
            float f = R(), x = i % 2 == 0 ? e.X(0.34f * f - 0.02f) : e.X(0.68f + 0.34f * f), q = MathF.Abs(x / W - 0.5f) * 2, y = e.Y(1.0f), h = (34 + 74 * q * q * (0.5f + R() * 0.7f)) * U, bend = (R() - 0.4f) * 0.4f, r = (6 + 6 * R()) * U;
            Brush.Blade(front, x, y, h, bend, new Ramp(0x143828, 0x3C6C38, 0x94B850), 0.5f);
            float cx = x + bend * h * 0.62f, cy = y - h * 0.97f;
            for (int yy = (int)(-r * 0.8f); yy <= r * 0.8f; yy++) for (int xx = (int)-r; xx <= r; xx++)
            {
                float a = MathF.Atan2(yy / 0.8f, xx), d = MathF.Sqrt(xx * xx + yy * yy / 0.64f) / r, edge = 0.90f + 0.10f * MathF.Cos(a * 4 + i);
                if (d > edge) continue;
                front.Set((int)cx + xx, (int)cy + yy, d < 0.16f ? Tone.Rgb(0x141420) : d < 0.30f ? poppy[0.10f] : poppy[0.46f - yy / r * 0.30f - xx / r * 0.16f + (MathF.Cos(a * 4 + i) < -0.8f ? -0.16f : 0) + d * 0.16f]);
            }
        }
    }

    // ───────────────────────── The palace garden ─────────────────────────

    static void PalaceGarden(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.385f);
        var toSun = V(-0.6f, -0.7f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C88D0, 0x64ACE0, 0xA0D0EC, 0xDCF0EC, 0xFFF8DC), 5, 0.04f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xC8E0C8));
        var clouds = e.Sheet(0.04f);
        clouds.Drift = 0.4f;
        var cl = new Ramp(0x94B4D8, 0xB8CCE0, 0xE4ECEC, 0xFFF8E8, 0xFFFFFF);
        Brush.Cumulus(clouds, e.X(-0.05f), e.X(0.40f), hz - 6 * U, e.Y(0.06f), cl, new V3(-0.6f, -0.7f, 0.4f), 21, 18 * U);
        Brush.Cumulus(clouds, e.X(0.66f), e.X(1.08f), hz - 2 * U, e.Y(0.10f), cl, new V3(-0.6f, -0.7f, 0.4f), 37, 17 * U);
        var woods = e.Sheet(0.06f);
        for (int i = 0; i < 110; i++) { float x = (float)rng.NextDouble() * W, u = MathF.Abs(x / W - 0.5f) * 2; Brush.Crown(woods, x, hz + (8 - 34 * u * (float)rng.NextDouble()) * U, 15 * U, 12 * U, new Ramp(0x2C6458, 0x4C8C5C, 0x8CB868, 0xD8E890), toSun, rng, 0.3f, 0, 1, 6); }

        var main = e.Sheet(0.30f);
        const float g = -2.9f;
        var sp = new Space(e, e.X(0.5f), hz, 400 * U) { Sky = 0.20f, Up = 0.06f, Corners = 0.14f, CornerReach = 0.9f, Air = 0xCCE4E0, Far = 150 };
        sp.Sun(new V3(-0.62f, 0.66f, -0.30f), 0.34f, 0xFFECB8);
        var gravel = new Ramp(0x4C4040, 0x84705C, 0xBCA47C, 0xE8D4A4, 0xFFF4D0);
        var lawn = new Ramp(0x1C4C30, 0x347838, 0x68A844, 0xACD460, 0xE8F8A0);
        var box = new Ramp(0x0C2C28, 0x1C5034, 0x3C7C3C, 0x7CB04C, 0xC8E078);
        var tulips = new[] { Hue(0xE84050), Hue(0xFFC840), Hue(0xF488B0), Hue(0x9058C8), Hue(0xFFF4E4) };
        // The whole pattern lies on the ground, the same on both sides.
        sp.Pane(new(-26, g, 3.2f), new(52, 0, 0), new(0, 0, 60), s =>
        {
            float x = MathF.Abs(s.P.X), z = s.P.Z;
            float rough = (N.F(s.U * 5, s.V * 5, 3, 3) - 0.5f) * 0.2f;
            if (x < 1.9f || x is > 7.6f and < 8.9f || z is > 19.5f and < 26.5f && (x * x + (z - 23) * (z - 23) < 22)) return new Mat(gravel, 0.04f + rough);
            if (x > 14.5f) return new Mat(lawn, 0.02f + rough);
            // Beds nine metres long, edged with box, a curl of flowers in each.
            float bz = z % 9.2f, cx = x < 7.6f ? x - 4.75f : x - 11.7f, hx = x < 7.6f ? 2.65f : 2.6f, cz = bz - 4.6f;
            float edge = MathF.Min(hx - MathF.Abs(cx), 3.9f - MathF.Abs(cz));
            if (edge < 0) return new Mat(gravel, 0.04f + rough);
            if (edge < 0.32f) return new Mat(box, 0.02f + rough);
            float curl = MathF.Abs(MathF.Sqrt(cx * cx + cz * cz * 0.55f) - 1.35f - 0.5f * MathF.Sin(MathF.Atan2(cz, cx) * 4)), which = (int)(z / 9.2f) + (x < 7.6f ? 0 : 2);
            if (curl < 0.14f) return new Mat(box, 0.04f + rough);
            float dot = N.H((int)MathF.Floor(s.U / 0.16f), (int)MathF.Floor(s.V / 0.16f), 5);
            if (curl < 0.62f || edge < 0.8f) return dot < 0.2f ? new Mat(box, 0.02f) : new Mat(tulips[((int)which + (edge < 0.8f ? 1 : 0)) % 5], -0.04f + (dot - 0.5f) * 0.3f);
            return new Mat(lawn, 0.05f + rough + (MathF.Floor(s.U * 1.6f) % 2 == 0 ? 0.05f : -0.03f));
        });
        for (float z = 5.6f; z < 44; z += 4.6f)
            foreach (int q in new[] { -1, 1 })
            {
                // Yews cut to points, and round ones between them.
                bool ball = (int)(z / 4.6f) % 2 == 0;
                if (z is > 18 and < 28 && !ball) continue;
                Func<Spot, Mat?> yew = s => new Mat(box, 0.02f + (N.F(s.U * 9, s.V * 9, (int)z, 2) - 0.5f) * 0.3f);
                if (ball) { sp.Drum(q * 2.7f, z, 0.62f, g, g + 0.5f, yew, 0.7f); sp.Drum(q * 2.7f, z, 0.7f, g + 0.5f, g + 1.1f, yew, 0.34f); }
                else { sp.Drum(q * 2.7f, z, 0.56f, g, g + 2.5f, yew, 0.03f); }
            }
        // The palace across the end of it.
        var stone = new Ramp(0x4C4854, 0x8C8080, 0xCCB898, 0xF8E8BC, 0xFFFCE4);
        var slate = new Ramp(0x1C2C44, 0x3C5470, 0x6C8CA0, 0xACC8CC);
        Func<Spot, Mat?> Face(float bay) => s =>
        {
            float u = (s.U + 400) % bay - bay / 2, v = s.V - g, fl = v < 5 ? v : v - 5, high = v < 5 ? 3.6f : 2.9f;
            if (v is > 4.6f and < 5 || v > 9) return new Mat(stone, 0.18f);
            if (MathF.Abs(u) < bay * 0.24f && fl > 0.7f && (fl < high || (fl - high) * (fl - high) + u * u < bay * bay * 0.056f)) return MathF.Abs(u) < 0.06f || (fl % 1.1f) < 0.12f ? new Mat(stone, 0.1f) : new Mat(new Ramp(0x24405C, 0x5C8CA8, 0xBCE4EC), 0.14f + fl * 0.05f);
            if (MathF.Abs(u) < bay * 0.30f && fl > 0.6f && fl < high + 0.8f) return new Mat(stone, 0.2f);
            return new Mat(stone, 0.02f + (MathF.Abs(MathF.Abs(u) - bay * 0.5f) < 0.22f ? 0.14f : 0));
        };
        sp.Box(-22, g, 62, 22, g + 9.8f, 72, Face(2.75f));
        sp.Box(-5.4f, g, 60.6f, 5.4f, g + 11.4f, 72, Face(2.7f));
        foreach (var (x0, x1, z) in new[] { (-22.4f, -5f, 61.6f), (5f, 22.4f, 61.6f) }) sp.Pane(new(x0, g + 9.8f, z), new(x1 - x0, 0, 0), new(0, 3.2f, 3), Stuff.Shingles(slate, 0.4f, 0.4f, 3, 0.06f));
        sp.Drum(0, 66, 5.2f, g + 11.4f, g + 14.6f, Stuff.Shingles(slate, 0.4f, 0.4f, 5, 0.08f), 3.6f);
        sp.Drum(0, 66, 3.6f, g + 14.6f, g + 16.6f, Stuff.Shingles(slate, 0.4f, 0.4f, 6, 0.1f), 0.8f);
        sp.Drum(0, 66, 0.7f, g + 16.6f, g + 18.6f, Stuff.Plain(stone, 0.16f), 0.5f);
        foreach (float x in new[] { -20f, 20f }) { sp.Drum(x, 64, 2.6f, g, g + 11, Face(1.9f)); sp.Drum(x, 64, 2.9f, g + 11, g + 15.6f, Stuff.Shingles(slate, 0.4f, 0.4f, 9, 0.06f), 0.1f); }
        // The fountain, in three bowls.
        var basin = Stuff.Stones(stone, 0.26f, 0.6f, 11, 0.08f, 0.1f);
        var wet = new Ramp(0x2C6C94, 0x64B0C8, 0xBCECEC, 0xFFFFFF);
        Func<Spot, Mat?> Bowl(float r) => s => s.N.Y > 0.5f && s.U * s.U + s.V * s.V < r * r * 0.8f ? new Mat(wet, 0.26f + (N.V(s.U * 6, s.V * 9, 3) - 0.5f) * 0.6f) : basin(s);
        sp.Drum(0, 23, 3.0f, g, g + 0.6f, Bowl(3.0f)); sp.Drum(0, 23, 0.4f, g + 0.4f, g + 1.7f, basin); sp.Drum(0, 23, 0.4f, g + 1.7f, g + 2.0f, Bowl(1.6f), 1.6f); sp.Drum(0, 23, 0.24f, g + 2.0f, g + 3.0f, basin); sp.Drum(0, 23, 0.24f, g + 3.0f, g + 3.2f, Bowl(0.8f), 0.8f);
        sp.Paint(main);
        var jet = sp.At(0, g + 3.2f, 23);
        float m = sp.Scale(23);
        for (int k = 0; k < 900; k++)
        {
            float a = (float)rng.NextDouble() * 2 - 1, t = (float)rng.NextDouble(), x = jet.X + a * m * 1.5f * t, y = jet.Y - m * (3.4f * t * (1 - t) * 2.2f * (1 - MathF.Abs(a) * 0.35f)) + m * t * t * 2.2f;
            main.Lay((int)x, (int)y, Tone.Rgb(0xFFFFFF), 0.75f);
        }
        for (int y = (int)(jet.Y - 3.2f * m); y < jet.Y; y++) for (int x = -1; x <= 1; x++) if (N.H(x, y, 5) > 0.3f) main.Set((int)jet.X + x, y, Tone.Rgb(0xF8FFFF));
        e.Stir(new Fall(e, jet.X, jet.Y - 3.0f * m, jet.Y + 3 * m, 2 * U, 2.6f * m, 0xFFFFFF));
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => (jet.X + ((float)rng.NextDouble() - 0.5f) * 5.4f * m, jet.Y + (-1 + 6 * (float)rng.NextDouble()) * m)), 0xFFFFFF, 1, 1.8f, 1, 3));
        if (e.Friend is { } friend) Person(e, sp, main, 0.95f, g, 8.4f, friend, toSun, 0.56f, true, 0xC0D8D0, 0.05f, f => f.Side(carry: true, what: 0xF488B0));
        Person(e, sp, main, 0.10f, g, 8.3f, e.Look, toSun, 0.56f, false, 0xC0D8D0, 0.05f, f => f.Side());
        foreach (var (x, z, s) in new[] { (-8.2f, 17f, 5), (-7.7f, 17.2f, 8), (8.3f, 26f, 11), (1.2f, 34f, 14), (0.6f, 34f, 17) }) Person(e, sp, main, x, g, z, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)1), toSun, 0.56f, s % 3 == 0, 0xC0D8D0, 0.2f, f => f.Side());
        e.Stir(new Birds(e, 8, e.X(0.44f), e.Y(0.17f), 100 * U, 0x4C6C8C, across: true));

        // Two stone urns on their pedestals, spilling over.
        var front = e.Sheet(1);
        var shade = new Ramp(0x1C2030, 0x3C4454, 0x747C84, 0xBCBCAC, 0xF8F0D0);
        foreach (int q in new[] { -1, 1 })
        {
            float cx = q < 0 ? e.X(0.085f) : e.X(0.915f), foot = H;
            for (int y = 0; y < 74 * U; y++) { float half = (y > 66 * U || y < 8 * U ? 40 : 33) * U; for (int x = (int)-half; x <= half; x++) front.Set((int)cx + x, (int)foot - y, shade[(y > 66 * U ? 0.72f : 0.46f) - x / (half * 5) + (N.V((cx + x) / 4f, y / 4f, 3) - 0.5f) * 0.14f]); }
            for (int y = 0; y < 60 * U; y++) { float t = y / (60 * U), half = (t < 0.16f ? 15 - 40 * t : t < 0.24f ? 8 : 8 + 27 * MathF.Pow((t - 0.24f) / 0.76f, 0.6f)) * U; if (t > 0.92f) half += 4 * U; for (int x = (int)-half; x <= half; x++) front.Set((int)cx + x, (int)(foot - 74 * U) - y, shade[0.50f - x / half * 0.28f + (t > 0.92f ? 0.16f : 0) + (t is > 0.4f and < 0.86f && MathF.Sin(x / half * 9) > 0.6f ? 0.10f : 0)]); }
            for (int i = 0; i < 30; i++) { float a = (float)rng.NextDouble() * 6.3f, d = MathF.Sqrt((float)rng.NextDouble()); float x = cx + MathF.Cos(a) * d * 44 * U, y = foot - 144 * U + MathF.Sin(a) * d * 22 * U + MathF.Abs(MathF.Cos(a) * d) * 16 * U; Brush.Clump(front, x, y, 12 * U, 9 * U, new Ramp(0x0C2424, 0x1C4830, 0x44783C, 0xA0C45C), toSun, rng, 0.34f); if (i % 3 != 0) Brush.Rose(front, x, y - 3 * U, (4 + 3 * (float)rng.NextDouble()) * U, tulips[i % 3 == 1 ? 0 : 2], toSun, rng, 0.58f); }
        }
        Brush.Sink(front, e.Y(0.92f), H, 0x141C2C, 0.4f);
    }

    // ───────────────────────── The pumpkin fair ─────────────────────────

    static void PumpkinFair(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.52f);
        var toSun = V(0.6f, -0.55f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x2C3468, 0x54508C, 0x94689C, 0xDC8494, 0xFFAC7C, 0xFFD890), 5, 0.05f);
        Brush.Glow(sky, e.X(0.82f), hz - 8 * U, 280 * U, 120 * U, 0xFFD888, 0.7f);
        Brush.Streaks(sky, e.Y(0.06f), e.Y(0.40f), new Ramp(0x5C5088, 0xA8709C, 0xF49488, 0xFFC884), 17, 0.42f, 1, 190 * U, 10 * U);
        var far = e.Sheet(0.06f);
        Brush.Slope(far, Brush.Ridge(hz - 14 * U, 16 * U, 150 * U, 8), H, new Ramp(0x4C3C68, 0x7C5070, 0xC07C70), (x, y) => 0.45f + (N.F(x / (24 * U), y / (7 * U), 4, 3) - 0.5f) * 0.5f, rng, 3, 7, 0.14f);
        var leaves = new[] { new Ramp(0x3C1C20, 0x842C20, 0xD0582C, 0xF89C50, 0xFFDC98), new Ramp(0x44281C, 0x945420, 0xE09830, 0xFFD060, 0xFFF0B0), new Ramp(0x3C2024, 0x7C3C24, 0xC07830, 0xF0B850) };
        for (int i = 0; i < 60; i++) Brush.Crown(far, R() * W, hz - 4 * U - 20 * U * R(), (13 + 9 * R()) * U, (11 + 7 * R()) * U, leaves[i % 3].Through(0x9C6070, 0.34f), toSun, rng, 0.3f, 0, 1, 7);

        // The green: stalls with striped roofs all round it, and everybody there.
        var green = e.Sheet(0.20f);
        var grass = new Ramp(0x1C2030, 0x34382C, 0x64602C, 0xA8903C, 0xF0C868);
        Brush.Slope(green, _ => hz + 4 * U, H, grass, (x, y) => 0.60f - (y - hz) / H * 0.30f + 0.16f * MathF.Exp(-MathF.Pow((y - hz - 44 * U) / (30 * U), 2)) + (N.F(x / (24 * U), y / (6 * U), 8, 3) - 0.5f) * 0.4f, rng, 2, 6, 0.12f);
        Brush.Grass(green, _ => hz + 40 * U, H, 4 * U, 10 * U, grass, (x, y) => 0.62f - (y - hz) / H * 0.30f + (N.V(x / (24 * U), y / (12 * U), 6) - 0.5f) * 0.4f, rng, 0.12f, 0.35f);
        var stripes = new uint[] { 0xD8483C, 0x3C8C70, 0xE8A030, 0x5C70B8, 0xC05088 };
        for (int i = 0; i < 7; i++)
        {
            float x = e.X(-0.02f + i * 0.165f), w = 78 * U, foot = hz + 26 * U;
            if (i == 3) continue;
            var c = Hue(stripes[i % 5]);
            for (int xx = 0; xx < w; xx++) for (int y = 0; y < 18 * U; y++) { float slant = (xx - w / 2) * (y / (18 * U)) * 0.18f; green.Set((int)(x + xx + slant), (int)(foot - 52 * U + y), ((int)(xx / (7.8f * U)) % 2 == 0 ? c : new Ramp(0x9C7C70, 0xF0D8B0, 0xFFFCE4))[0.62f - y / (60 * U)]); }
            for (int xx = 0; xx < w; xx++) for (int y = 0; y < 4 * U + 2 * U * MathF.Sin(xx / (7.8f * U) * MathF.PI); y++) green.Set((int)x + xx, (int)(foot - 34 * U + y), ((int)(xx / (7.8f * U)) % 2 == 0 ? c : new Ramp(0x9C7C70, 0xF0D8B0, 0xFFFCE4))[0.42f]);
            for (int xx = (int)(3 * U); xx < w - 3 * U; xx++) for (int y = 0; y < 30 * U; y++) green.Set((int)x + xx, (int)(foot - 30 * U + y), y > 14 * U ? Build.Timber[0.40f - (xx % (int)(9 * U) < 1 ? 0.2f : 0)] : new Ramp(0x5C2C20, 0xD07838, 0xFFD078)[0.36f + 0.5f * MathF.Exp(-MathF.Pow((xx - w / 2) / (22 * U), 2)) - y / (90 * U)]);
            for (int k = 0; k < 9; k++) Props.Pumpkin(green, x + (9 + k * 7.4f) * U, foot - 15 * U, (3.4f + 1.6f * R()) * U, toSun, k + i * 9, k % 4 == 0 ? new Ramp(0x2C4438, 0x6C8860, 0xB8C48C) : null, false, 0.5f);
            e.Stir(new Flicker(new[] { (x + w / 2, foot - 24 * U, 40 * U) }, 0xFFA040, 0.16f, 0.2f, 2));
        }
        Crowd(green, e.X(0), e.X(1), x => hz + (34 + 12 * N.V(x / 7f, 1, 4)) * U, 27 * U, 34, 6, 0.40f, 0xB07060, 0.12f);
        foreach (var (a, b, y0, y1) in new[] { (-0.02f, 0.36f, 0.20f, 0.30f), (0.36f, 0.72f, 0.30f, 0.27f), (0.72f, 1.02f, 0.27f, 0.16f) }) Lights(e, green, V(e.X(a), e.Y(y0)), V(e.X(b), e.Y(y1)), 26 * U, 11, 2.4f * U, 0xFFC860, 0xFFE8A0, 0xFF9C50);
        foreach (float x in new[] { 0.36f, 0.72f }) Brush.Beam(green, V(e.X(x), hz + 40 * U), V(e.X(x), e.Y(x < 0.5f ? 0.30f : 0.27f)), 4 * U, Build.Timber, 0.4f, 1, 3);

        // The winner, on a wagon of its own, with a wreath.
        var mid = e.Sheet(0.5f);
        var big = V(e.X(0.690f), e.Y(0.850f));
        Brush.Planks(mid, (int)(big.X - 100 * U), (int)(big.Y - 12 * U), (int)(big.X + 100 * U), (int)(big.Y + 6 * U), new Ramp(0x1C1014, 0x4C2C1C, 0x8C5C34, 0xD09C5C, 0xFFE0A0), (_, _) => 0.5f, 5, 7 * U, false);
        foreach (float x in new[] { -72f, 72f }) Props.Gear(mid, big.X + x * U, big.Y + 12 * U, 15 * U, 0, Build.Timber, toSun, 0.2f, 0.52f, 8);
        Props.Pumpkin(mid, big.X, big.Y - 9 * U, 88 * U, toSun, 7, null, false, 0.50f);
        for (int i = 0; i < 60; i++) { float a = MathF.PI * (0.10f + 0.80f * i / 59f), x = big.X + MathF.Cos(a) * 60 * U, y = big.Y - 84 * U + MathF.Sin(a) * 40 * U; Brush.Clump(mid, x, y, 8 * U, 6 * U, new Ramp(0x142C20, 0x34582C, 0x84983C, 0xE0D070), toSun, rng, 0.3f); if (i % 4 == 0) Brush.Rose(mid, x, y - 2 * U, 4.4f * U, Hue(i % 8 == 0 ? 0xF0E8D8u : 0xD84838), toSun, rng, 0.6f); }
        // Its ribbon: first prize.
        for (int yy = (int)(-11 * U); yy <= 11 * U; yy++) for (int xx = (int)(-11 * U); xx <= 11 * U; xx++) { float d = MathF.Sqrt(xx * xx + yy * yy) / U, a = MathF.Atan2(yy, xx); if (d < 9.5f + 1.4f * MathF.Sin(a * 12)) mid.Set((int)big.X + xx, (int)(big.Y - 44 * U) + yy, d < 5 ? new Ramp(0xC89030, 0xFFE070, 0xFFFCD0)[0.6f - yy / (22 * U)] : Hue(0x3C6CC0)[0.55f + 0.2f * MathF.Sin(a * 12)]); }
        foreach (int q in new[] { -1, 1 }) for (int y = 0; y < 18 * U; y++) for (int x = 0; x < 5 * U; x++) if (y < 15 * U + MathF.Abs(x - 2.5f * U)) mid.Set((int)(big.X + q * (3 + y * 0.2f / U) * U + x - 2.5f * U), (int)(big.Y - 36 * U) + y, Hue(0x3C6CC0)[0.44f]);
        Two(e, mid, e.X(0.400f), e.Y(0.875f), U * 1.50f, V(0.7f, -0.5f), 0.50f, 0x94604C, 0.06f, f => f.Side(wave: true), f => f.Side(), 31, 0, false);
        foreach (var (x, y, r, k) in new[] { (0.900f, 0.90f, 22f, 0), (0.955f, 0.92f, 17f, 1), (0.845f, 0.925f, 13f, 2), (0.300f, 0.90f, 13f, 1), (0.255f, 0.885f, 17f, 0) }) Props.Pumpkin(mid, e.X(x), e.Y(y), r * U, toSun, k + 3, k == 1 ? new Ramp(0x243C38, 0x5C7C60, 0xA8BC88, 0xF0F0C8) : k == 2 ? new Ramp(0x7C5C30, 0xD0A860, 0xFFECB0) : null, false, 0.46f);

        var front = e.Sheet(1);
        Oak(e, front, V(e.X(-0.04f), e.Y(0.98f)), 420 * U, new Ramp(0x100A14, 0x281820, 0x503028, 0x94603C), leaves[0], rng, toSun, 1.0f, 1, 0.9f, 0, 0.7f);
        foreach (var (x, r, k) in new[] { (0.045f, 46f, 0), (0.155f, 30f, 2), (0.955f, 40f, 0), (0.865f, 25f, 1) }) Props.Pumpkin(front, e.X(x), e.Y(1.04f), r * U, toSun, k + 30, k == 1 ? new Ramp(0x1C3030, 0x4C6854, 0x94A878) : k == 2 ? new Ramp(0x6C4C28, 0xB8904C, 0xF4D898) : null, false, 0.36f);
        Brush.Sink(front, e.Y(0.92f), H, 0x140E1C, 0.5f);
        e.Stir(new Falling(e, 26, new uint[] { 0xF08C40, 0xD05028, 0xFFC860 }, 15, 10, 11, 3, turning: true));
    }

    // ───────────────────────── The desert in flower ─────────────────────────

    static void DesertBloom(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.55f);
        var sun = V(e.X(0.44f), hz - 40 * U);
        var toSun = V(0.1f, -0.7f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C2C70, 0x6C3C84, 0xB8508C, 0xF47474, 0xFFA45C, 0xFFD478, 0xFFECA0), 5, 0.04f);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 170 * U, 0xFFE088, 0.7f);
        Brush.Streaks(sky, e.Y(0.05f), e.Y(0.40f), new Ramp(0x6C3C80, 0xC0548C, 0xFF846C, 0xFFC46C), 25, 0.40f, 1, 220 * U, 10 * U);
        Brush.Disc(sky, sun.X, sun.Y, 31 * U, 0xFFFBD8, 0xFFE088, 90 * U, 0.8f);
        // Table mountains, red, standing far apart.
        var rock = new Ramp(0x44183C, 0x842C40, 0xC85038, 0xF88C48, 0xFFCC78);
        void Mesa(Sheet s, float x0, float x1, float high, float air, int seed)
        {
            float top = hz - high * U;
            bool In(float x, float y)
            {
                float apron = MathF.Max(0, y - (hz - high * 0.42f * U)) * 1.5f, rag = (N.F(y / (16 * U), 3, seed, 3) - 0.5f) * 18 * U;
                return x > e.X(x0) - apron + rag && x < e.X(x1) + apron - rag && y > top + (N.V(x / (22 * U), 1, seed) - 0.5f) * 5 * U;
            }
            Brush.Rock(s, 0, 0, W, (int)hz + 8, (x, y) => In(x, y), rock.Through(0xE87868, air), (x, y) => 0.52f + (MathF.Floor((y - top) / (9 * U)) % 2 == 0 ? 0.06f : -0.05f) - MathF.Abs(x - sun.X) / W * 0.12f - ((x + x) / 2f > (e.X(x0) + e.X(x1)) / 2 == sun.X < (e.X(x0) + e.X(x1)) / 2 ? 0.16f : 0), V(sun.X > e.X(x0) ? 0.7f : -0.7f, -0.4f), seed, 15 * U, 3.0f);
        }
        var far = e.Sheet(0.05f);
        Mesa(far, 0.60f, 0.72f, 46, 0.50f, 3); Mesa(far, 0.20f, 0.27f, 38, 0.52f, 5);
        Brush.Haze(far, hz - 16 * U, hz + 6 * U, 0xFFA070, 0.6f, 3, 0.4f);
        var near = e.Sheet(0.09f);
        Mesa(near, 0.80f, 0.97f, 104, 0.16f, 7); Mesa(near, 0.02f, 0.13f, 84, 0.18f, 9); Mesa(near, 0.745f, 0.768f, 78, 0.20f, 11);

        // After the one rain of the year.
        var land = e.Sheet(0.20f);
        var sand = new Ramp(0x4C2040, 0x8C3C48, 0xD07050, 0xFFAC70, 0xFFE0A8);
        var bushes = new Ramp(0x24283C, 0x445048, 0x889060, 0xE0D090);
        var blooms = new[] { new Ramp(0x8C1C6C, 0xE0489C, 0xFF90B8, 0xFFDCDC), new Ramp(0xB87010, 0xFFC430, 0xFFF090), new Ramp(0x6C2C9C, 0xB068D8, 0xE8B8F8), new Ramp(0xC04020, 0xFF7C40, 0xFFC890) };
        land.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = (y - hz) / (H - hz), band = N.F(x / ((90 + 200 * d) * U), y / ((5 + 34 * d) * U), 7, 3), c = (1 + 5.4f * d) * U, a = N.H((int)(x / c), (int)(y / (c * 0.6f)), 3), b = N.V(x / (c * 1.3f), y / (c * 0.8f), 5);
            var ground = sand[0.50f + (N.F(x / (40 * U), y / ((2 + 9 * d) * U), 9, 3) - 0.5f) * 0.6f - d * 0.16f];
            if (band < 0.47f) return ground;
            float k = N.Smooth(0.47f, 0.58f, band);
            if (a > k * 0.86f) return a > 0.8f ? ground : bushes[0.3f + b * 0.5f];
            return blooms[(int)(N.F(x / ((130 + 160 * d) * U), y / ((12 + 40 * d) * U), 21, 2) * 7.9f) % 4][0.42f + (b - 0.5f) * 0.6f + 0.16f * MathF.Exp(-d * 6)];
        });
        Brush.Glow(land, sun.X, hz, 280 * U, 56 * U, 0xFFD080, 0.45f);
        var cactus = new Ramp(0x1C1C34, 0x2C3C40, 0x4C6C4C, 0x9C9C5C, 0xFFD88C);
        foreach (var (x, y, h) in new[] { (0.30f, 10f, 26f), (0.35f, 18f, 38f), (0.62f, 14f, 32f), (0.70f, 26f, 50f), (0.17f, 24f, 46f), (0.88f, 20f, 40f), (0.53f, 7f, 20f) }.OrderBy(p => p.Item2)) Cactus(land, e.X(x), hz + y * U, h * U, h * 0.075f * U, cactus, V(sun.X > e.X(x) ? 0.8f : -0.8f, -0.4f), (int)(x * 100), 2 + (int)(x * 10) % 2);
        e.Stir(new Birds(e, 4, e.X(0.62f), e.Y(0.22f), 80 * U, 0x4C2450));

        var mid = e.Sheet(0.5f);
        Cactus(mid, e.X(0.775f), e.Y(0.83f), 184 * U, 13.5f * U, cactus, V(-0.8f, -0.4f), 5, 3, blooms[0]);
        Two(e, mid, e.X(0.520f), e.Y(0.850f), U * 1.44f, V(-0.4f, -0.6f), 0.48f, 0xB0506C, 0.10f, f => f.Side(), f => f.Side(carry: true, what: 0xE0489C), 30);
        foreach (int i in Enumerable.Range(0, 80).OrderBy(i => N.H(i, 4, 8)))
        {
            float x = R() * W, y = e.Y(0.845f) + 34 * U * N.H(i, 4, 8), q = (3 + 3 * R()) * U;
            if (y < e.Y(0.87f) && x > e.X(0.47f) && x < e.X(0.62f)) continue;
            Brush.Clump(mid, x, y, q * 2.2f, q * 1.3f, bushes, toSun, rng, 0.3f);
            for (int k = 0; k < 4; k++) Brush.Rose(mid, x + (R() - 0.5f) * q * 4, y - q * (0.6f + R()), q * 0.8f, blooms[(int)(x / W * 6 + i % 2) % 4], toSun, rng, 0.56f);
        }
        e.Stir(new Motes(e, 50, e.X(0.1f), e.Y(0.4f), e.X(0.95f), e.Y(0.9f), (_, _) => 0.8f, 0xFFD890));

        var front = e.Sheet(1);
        var dark = new Ramp(0x100C24, 0x201C34, 0x34343C, 0x6C6048, 0xE8A868);
        Cactus(front, e.X(0.035f), e.Y(1.06f), 330 * U, 27 * U, dark, V(0.8f, -0.3f), 15, 1);
        // Prickly pears, flat and round, with fruit along their edges.
        void Pear(float x, float y, float r, int deep, float lean)
        {
            for (int yy = (int)(-r * 1.25f); yy <= r * 1.25f; yy++) for (int xx = (int)-r; xx <= r; xx++) { float d = xx * xx / (r * r) + yy * yy / (r * r * 1.56f); if (d < 1) front.Set((int)x + xx, (int)y + yy, dark[0.40f - xx / r * 0.24f - yy / r * 0.14f + ((xx + yy) % (int)(8 * U) == 0 && (xx - yy) % (int)(8 * U) == 0 ? 0.4f : 0) + (d > 0.86f ? 0.16f : 0)]); }
            for (int i = 0; i < 4; i++) { float a = -MathF.PI / 2 + lean + (i - 1.5f) * 0.42f; if (deep == 0 || i % 2 == 0) Brush.Rose(front, x + MathF.Cos(a) * r, y + MathF.Sin(a) * r * 1.25f, r * 0.24f, blooms[i % 2 == 0 ? 0 : 1], toSun, rng, 0.56f); }
            if (deep > 0) { Pear(x - r * 0.8f, y - r * 1.8f, r * 0.8f, deep - 1, lean - 0.3f); Pear(x + r * 0.9f, y - r * 1.6f, r * 0.74f, deep - 1, lean + 0.3f); }
        }
        Pear(e.X(0.93f), e.Y(0.98f), 32 * U, 2, 0);
        Verge(e, front, dark, toSun, (0.30f, 26), (0.70f, 30), 14, 38, 54, 0x100C24, blooms[0], blooms[1], blooms[3]);
    }
}
