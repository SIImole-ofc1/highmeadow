using Highmeadow.Core;
using Highmeadow.Engine;
using Color = Microsoft.Xna.Framework.Color;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Spring, storm, the deep woods, the high pass, and a rainy day indoors.</summary>
public static partial class Scenery
{
    // ───────────────────────── Orchard in blossom ─────────────────────────

    static void Orchard(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.46f), vx = e.X(0.56f);
        var toSun = V(0.65f, -0.75f);

        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C80B8, 0x5CA0CC, 0x8CC4D8, 0xC0E0DC, 0xECF0D8), 5, 0.05f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xC0DCD0));
        var clouds = e.Sheet(0.05f);
        var white = new Ramp(0x90B0CC, 0xB4CCDC, 0xDCE0E4, 0xFCF0E4, 0xFFFEF4);
        Brush.Cumulus(clouds, e.X(0.30f), e.X(0.82f), hz - 16 * U, e.Y(0.05f), white, new V3(0.6f, -0.65f, 0.4f), 52, 20 * U);
        Brush.Cumulus(clouds, e.X(0.86f), e.X(1.2f), hz - 26 * U, e.Y(0.14f), white, new V3(0.6f, -0.65f, 0.4f), 58, 15 * U);
        e.Stir(new Birds(e, 5, e.X(0.52f), e.Y(0.20f), 110 * U, 0x40607C));

        var far = e.Sheet(0.12f);
        Brush.Slope(far, Brush.Ridge(hz - 12 * U, 16 * U, 170 * U, 6), H, new Ramp(0x6A94A4, 0x8CB4B0, 0xB4D0B8), (x, y) => 0.7f, rng, 3, 7, 0.14f);
        Brush.Slope(far, Brush.Ridge(hz + 2 * U, 12 * U, 120 * U, 9), H, new Ramp(0x4C7C70, 0x74A070, 0xACC480), (x, y) => 0.62f - (y - hz) / (90 * U) + (N.F(x / 24f, y / 6f, 3, 3) - 0.5f) * 0.5f, rng, 3, 7, 0.16f);
        for (int i = 0; i < 80; i++) { float x = (float)rng.NextDouble() * W; Brush.FarTree(far, x, hz + (4 + 12 * (float)rng.NextDouble()) * U, (3 + 5 * (float)rng.NextDouble()) * U, new Ramp(0x3C6458, 0x5A8858, 0x94B068), toSun, rng); }
        // The white farmhouse at the end of the lane.
        Build.Cottage(far, vx - 24 * U, hz + 15 * U, 46 * U, new Ramp(0x7C8C98, 0xC4CCC4, 0xF4F0DC, 0xFFFFF4), Build.Tiles.Through(0xE0A080, 0.24f), 1, 0.6f, false, new Random(4));
        e.Stir(new Smoke(e, vx + 8 * U, hz - 26 * U, 0xF0F0E8, 38, 18, 1, 6, 0.3f));

        // The grass, striped with shade, and the lane between the rows.
        var lawn = e.Sheet(0.4f);
        var grass = new Ramp(0x14302C, 0x24503A, 0x44783E, 0x7CA84A, 0xBCD468, 0xF0F0A0);
        float Z(float y) => 100 / MathF.Max(1, y - hz + 2);
        float Across(float x, float y) => (x - vx) / MathF.Max(1, y - hz + 2);
        float Shade(float x, float y)
        {
            // Under the rows it's shady, with spots of sun coming through.
            float a = MathF.Abs(MathF.Abs(Across(x, y)) - 1.75f), under = N.Smooth(1.15f, 0.4f, a);
            float dapple = N.F(Across(x, y) * 4.2f, Z(y) * 7 + 3, 9, 3);
            return under * (dapple > 0.56f ? 0.2f : 1);
        }
        float Light(float x, float y) => 0.66f - 0.36f * Shade(x, y) + (N.F(x / (30 * U), y / (9 * U), 8, 3) - 0.5f) * 0.24f;
        Brush.Slope(lawn, x => hz + 14 * U + (N.V(x / (30 * U), 3, 3) - 0.5f) * 3 * U, H, grass, Light, rng, 2, 7, 0.14f);
        var path = new Ramp(0x4A3C34, 0x80664C, 0xB8966A, 0xE8CC98);
        for (int y = (int)(hz + 15 * U); y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = Across(x, y) + MathF.Sin(Z(y) * 1.4f) * 0.06f, rut = MathF.Min(MathF.Abs(a - 0.2f), MathF.Abs(a + 0.24f));
                if (rut < 0.075f + (N.V(x / (6 * U), y / (3 * U), 3) - 0.5f) * 0.07f) lawn.Set(x, y, path[Light(x, y) + (N.F(x / 5f, y / 2f, 8, 2) - 0.5f) * 0.3f]);
            }
        Brush.Grass(lawn, x => hz + 24 * U, H, 2 * U, 15 * U, grass, (x, y) => Light(x, y) + 0.06f, rng, 0.1f, 0.55f, (x, y) => { float a = MathF.Abs(Across(x, y)); return a is < 0.12f or > 0.34f; });
        // Daisies, buttercups and a few tulips.
        var colours = new uint[] { 0xFFFFFF, 0xFFE860, 0xFFFFFF, 0xF89AB0, 0xE85868 };
        for (int i = 0; i < 1500; i++)
        {
            float y = hz + 30 * U + MathF.Pow((float)rng.NextDouble(), 0.8f) * (H - hz - 30 * U), x = (float)rng.NextDouble() * W, a = MathF.Abs(Across(x, y));
            if (a is > 0.1f and < 0.36f || N.F(x / (40 * U), y / (12 * U), 77, 2) < 0.46f) continue;
            float q = (y - hz) / (H - hz), d = 1 - 0.4f * Shade(x, y);
            var c = Tone.Rgb(colours[rng.Next(5)]) * d;
            lawn.Set((int)x, (int)y, c);
            if (q > 0.45f) { lawn.Set((int)x + 1, (int)y, c * 0.92f); lawn.Set((int)x, (int)y + 1, c * 0.8f); }
        }
        // Two rows of trees, the far ones first.
        var bark = new Ramp(0x1C1820, 0x3C302E, 0x685040, 0xA07C58, 0xD8B480);
        var pink = new Ramp(0x6A3C5C, 0xA85C80, 0xE090A8, 0xF8C0C8, 0xFFE4E0, 0xFFFFFF);
        var cream = new Ramp(0x6C6470, 0xA898A0, 0xDCCCC8, 0xF8F0E4, 0xFFFFFF);
        var leaf = new Ramp(0x24503A, 0x4C8444, 0xA0C45C, 0xE8F090);
        void Tree(float side, float z, int seed, Ramp bloom)
        {
            var r = new Random(seed);
            float s = 100 / z, x = vx + side * 1.75f * s, y = hz + s, k = s / 100 * 1.6f;
            float air = MathF.Min(0.5f, z / 14);
            var b = bloom.Through(0xC8DCDC, air * 0.7f);
            var w = bark.Through(0xA8C4C0, air * 0.8f);
            for (int yy = (int)(-6 * k); yy < 7 * k; yy++) for (int xx = (int)(-46 * k); xx < 46 * k; xx++) if (xx * xx / (2116 * k * k) + yy * yy / (49 * k * k) < 1) lawn.Tint((int)(x + xx - 14 * k), (int)y + yy, Tone.Rgb(0x1C4038), 0.34f);
            Brush.Beam(lawn, V(x, y + 2), V(x + 3 * k * side, y - 46 * k), 13 * k, w, 0.42f, 1, seed);
            for (int i = 0; i < 5; i++) { float a = -2.6f + i * 0.52f + (float)r.NextDouble() * 0.2f; Brush.Beam(lawn, V(x + 3 * k * side, y - 42 * k), V(x + MathF.Cos(a) * 48 * k, y - 42 * k + MathF.Sin(a) * 48 * k), 6 * k, w, 0.44f, 1, seed + i); }
            for (int i = 0; i < 9; i++)
            {
                float a = -MathF.PI * (0.02f + 0.96f * i / 8f), d = (36 + 12 * (float)r.NextDouble()) * k;
                float cx = x + MathF.Cos(a) * d * 1.1f, cy = y - 58 * k + MathF.Sin(a) * d * 0.8f, rr = (25 + 9 * (float)r.NextDouble()) * k;
                Brush.Crown(lawn, cx, cy, rr, rr * 0.76f, b, toSun, r, 0.10f + 0.24f * MathF.Min(1, k * 0.6f), 0.04f, 0.98f, 7);
                if (r.NextDouble() < 0.6) Brush.Clump(lawn, cx + rr * 0.3f, cy + rr * 0.5f, rr * 0.4f, rr * 0.24f, leaf.Through(0xC8DCDC, air * 0.7f), toSun, r, 0.16f, 0.2f, 0.9f, 0.6f);
            }
            Brush.Crown(lawn, x, y - 84 * k, 36 * k, 27 * k, b, toSun, r, 0.10f + 0.24f * MathF.Min(1, k * 0.6f), 0.1f, 1, 9);
            // Petals on the grass below.
            for (int i = 0; i < 90 * k; i++) lawn.Set((int)(x + ((float)r.NextDouble() - 0.5f) * 110 * k), (int)(y + ((float)r.NextDouble() - 0.4f) * 18 * k), b[0.7f + 0.3f * (float)r.NextDouble()]);
        }
        float[] rows = { 6.6f, 4.9f, 3.65f, 2.7f, 2.0f, 1.48f, 1.02f };
        for (int i = 0; i < rows.Length; i++)
        {
            Tree(-1, rows[i], 100 + i, i % 3 == 1 ? cream : pink);
            if (i < 6) Tree(1, rows[i] * 0.94f, 200 + i, i % 3 == 0 ? cream : pink);
            if (i == 3)
            {
                // Three straw hives on a plank under the trees, and somebody with a basket.
                float s = 100 / 2.35f, by = hz + s * 1.02f;
                for (int q = 0; q < 3; q++)
                {
                    float hx = vx + (0.95f + q * 0.27f) * s, hh = 9.5f * U;
                    for (int yy = 0; yy < hh; yy++) { float v = yy / hh, hw = 5.6f * U * MathF.Sqrt(1 - v * v * 0.94f); for (int xx = (int)-hw; xx <= hw; xx++) lawn.Set((int)hx + xx, (int)(by - 4 * U) - yy, new Ramp(0x5A3A18, 0xA87830, 0xE8BC60, 0xFFECA8)[0.5f + xx / (hw + 0.1f) * 0.24f + (yy % Math.Max(2, (int)(2.4f * U)) == 0 ? -0.2f : 0)]); }
                    for (int xx = -1; xx <= 1; xx++) lawn.Set((int)hx + xx, (int)(by - 5 * U), Tone.Rgb(0x2A1810));
                }
                Brush.Beam(lawn, V(vx + 0.8f * s, by - 3 * U), V(vx + 1.66f * s, by - 3 * U), 2.4f * U, bark, 0.6f, -1, 4);
                e.Stir(new Motes(e, 26, vx + 0.7f * s, by - 34 * U, vx + 1.8f * s, by + 6 * U, (_, _) => 0.9f, 0xFFE060));
            }
        }
        var at = V(vx - 34 * U, hz + 100 / 1.18f * 1.0f + 38 * U);
        for (int x = -18; x < 12; x++) for (int y = -1; y < 3; y++) lawn.Tint((int)(at.X + x * U), (int)(at.Y + y), Tone.Rgb(0x1C4038), 0.45f);
        new Figure(lawn, e.Look, at.X, at.Y, U * 1.34f, V(0.8f, -0.5f), 0.55f, 0x90B890, 0.06f).Side(carry: true, what: 0xC89A58);
        var basket = new Figure(lawn, e.Look, at.X, at.Y, U * 1.34f, V(0.8f, -0.5f)).At(12, -31);
        if (e.Friend is { } friend)
        {
            float fx = at.X + 62 * U, fy = at.Y - 4 * U;
            for (int x = -12; x < 18; x++) for (int y = -1; y < 3; y++) lawn.Tint((int)(fx + x * U), (int)(fy + y), Tone.Rgb(0x1C4038), 0.45f);
            new Figure(lawn, friend, fx, fy, U * 1.3f, V(0.8f, -0.5f), 0.55f, 0x90B890, 0.06f, left: true).Side();
        }
        for (int i = 0; i < 12; i++) Brush.Rose(lawn, basket.X + ((float)rng.NextDouble() - 0.5f) * 14 * U, basket.Y - (float)rng.NextDouble() * 5 * U, 2.2f * U, i % 2 == 0 ? pink : cream, toSun, rng, 0.62f);
        Brush.Rays(lawn, e.X(0.98f), -60 * U, 1.7f, 2.9f, 560 * U, 0xFFF8D0, 0.16f, 5, 5);

        // A bough hanging into the picture, and long grass.
        var front = e.Sheet(1);
        var near = new Random(31);
        void Branch(V2 a, float angle, float len, float wide, int deep)
        {
            var p = a;
            for (int i = 0; i < 7; i++)
            {
                angle += ((float)near.NextDouble() - 0.5f) * 0.4f;
                var q = p + V(MathF.Cos(angle), MathF.Sin(angle)) * len / 7;
                Brush.Beam(front, p, q + (q - p) * 0.2f, wide * (1 - i / 9f), bark.Through(0x2A2430, 0.4f), 0.3f, 1, i);
                if (deep < 2 && i is 1 or 3 or 5) Branch(q, angle + (i == 3 ? -0.7f : 0.7f), len * 0.42f, wide * 0.5f, deep + 1);
                for (int k = 0; k < 2; k++) Brush.Clump(front, q.X + ((float)near.NextDouble() - 0.5f) * 20 * U, q.Y + ((float)near.NextDouble() - 0.3f) * 14 * U, (8 + 7 * (float)near.NextDouble()) * U, (6 + 5 * (float)near.NextDouble()) * U, pink, toSun, near, 0.5f, 0.0f, 0.8f, 0.8f, 0.6f);
                p = q;
            }
        }
        Branch(V(e.X(-0.06f), e.Y(0.05f)), 0.24f, 250 * U, 13 * U, 0);
        var low = new Ramp(0x0E2424, 0x1C4032, 0x386A3C, 0x74A048, 0xC0D870);
        float Edge(float x) => e.Y(0.955f) - 24 * U * N.Smooth(0.3f, 0, x / W) - 30 * U * N.Smooth(0.72f, 1.02f, x / W) + (N.V(x / (24 * U), 3, 7) - 0.5f) * 12 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, low, (x, y) => 0.12f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 26 * U, 20 * U, 46 * U, low, (x, y) => 0.62f - (y - Edge(x)) / H * 2.8f, rng, 0.14f, 0.8f);
        for (int i = 0; i < 40; i++) { float x = (float)rng.NextDouble() * W, y = Edge(x) - (4 + 24 * (float)rng.NextDouble()) * U; if (MathF.Abs(x / W - 0.5f) < 0.2f) continue; Brush.Rose(front, x, y, (1.6f + 1.8f * (float)rng.NextDouble()) * U, i % 3 == 0 ? cream : new Ramp(0x7A2438, 0xD04C58, 0xF89088, 0xFFD8C8), toSun, rng, 0.5f); }
        Brush.Sink(front, e.Y(0.90f), H, 0x0A2020, 0.55f);
        e.Stir(new Falling(e, 70, new uint[] { 0xFFE4E8, 0xF8B8C8, 0xFFFFFF }, 17, 13, 11, 2, turning: true));
    }

    // ───────────────────────── The door under the roots ─────────────────────────

    static void Door(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        var toSun = V(-0.5f, -0.8f);
        float ground = e.Y(0.72f);
        var mist = e.Sheet(0);
        mist.Each((x, y) => new Ramp(0x0E2A2C, 0x1E4A44, 0x3C7862, 0x7CB48C, 0xC8E8B8)[0.62f - MathF.Abs(x / (float)W - 0.40f) * 0.9f - MathF.Abs(y / (float)H - 0.36f) * 0.5f + (N.F(x / (60 * U), y / (60 * U), 5, 3) - 0.5f) * 0.3f]);
        // Trunks behind trunks, paler the further off.
        for (int layer = 0; layer < 3; layer++)
        {
            var s = e.Sheet(0.08f + layer * 0.10f);
            uint air = new uint[] { 0x6CA888, 0x3C7864, 0x1E4C46 }[layer];
            var wood = new Ramp(0x0C1618, 0x1C2A26, 0x3A4634, 0x74784C).Through(air, 0.66f - layer * 0.2f);
            var leaves = new Ramp(0x0E2420, 0x1E442C, 0x447038, 0x94A854).Through(air, 0.56f - layer * 0.2f);
            int n = 13 - layer * 3;
            for (int i = 0; i < n; i++)
            {
                float x = e.X((i + 0.5f * (float)rng.NextDouble()) / (n - 1f) * 1.1f - 0.05f), w = (9 + 9 * (float)rng.NextDouble()) * U * (0.8f + layer * 0.6f), lean = ((float)rng.NextDouble() - 0.5f) * 40 * U;
                if (layer == 2 && MathF.Abs(x / W - 0.56f) < 0.2f) continue;
                Brush.Beam(s, V(x, ground + 14 * U), V(x + lean, -20), w, wood, 0.42f, -1, i + layer * 40);
                for (int q = 0; q < 5; q++)
                {
                    // Boughs: each at its own height and its own way, thinning out and bending up.
                    var p = V2.Lerp(V(x, ground), V(x + lean, -20), 0.46f + 0.11f * q + 0.05f * (float)rng.NextDouble());
                    float way = rng.Next(2) == 0 ? -1 : 1, rise = 0.15f + 0.8f * (float)rng.NextDouble(), len = (22 + 40 * (float)rng.NextDouble()) * U, bw = w * (0.12f + 0.12f * (float)rng.NextDouble());
                    for (int k = 0; k < 5; k++)
                    {
                        float an = rise + k * 0.13f + ((float)rng.NextDouble() - 0.5f) * 0.5f;
                        var to = p + V(MathF.Cos(an) * way, -MathF.Sin(an)) * len / 5;
                        Brush.Beam(s, p, to + (to - p) * 0.2f, bw * (1 - k / 5.5f), wood, 0.4f, -1, q + k);
                        if (k is 1 or 3) Brush.Beam(s, to, to + V(way * 0.5f, -1) * len * 0.22f, bw * 0.4f, wood, 0.4f, -1, q);
                        p = to;
                    }
                }
            }
            for (int i = 0; i < 46; i++) Brush.Clump(s, (float)rng.NextDouble() * W, (float)rng.NextDouble() * 70 * U - 10 * U, (18 + 16 * (float)rng.NextDouble()) * U, (10 + 9 * (float)rng.NextDouble()) * U, leaves, toSun, rng, 0.14f + layer * 0.1f, 0.05f, 0.9f, 0.8f);
            Brush.Slope(s, x => ground - (12 - layer * 6) * U + (N.F(x / (50 * U), layer, 4, 3) - 0.5f) * 20 * U, H, new Ramp(0x0E2A24, 0x1E4830, 0x44743C, 0x9CB85C).Through(air, 0.5f - layer * 0.2f), (x, y) => 0.6f - (y - ground) / H, rng, 3, 7, 0.24f);
            Brush.Haze(s, ground - 70 * U, ground + 30 * U, air, 0.44f, layer + 3, 0.5f);
            if (layer < 2) Brush.Rays(s, e.X(0.20f), -120 * U, 0.5f, 1.7f, 640 * U, 0xE8FFC0, 0.4f, 4, 6);
        }

        // The mound and the door in it.
        var hill = e.Sheet(0.45f);
        float cx = e.X(0.58f), foot = e.Y(0.80f);
        var moss = new Ramp(0x08181A, 0x123024, 0x24522E, 0x4C7C38, 0x94AC4C, 0xE0E88C);
        float Mound(float x) { float u = (x - cx) / (225 * U); return e.Y(0.80f) - 150 * U * MathF.Exp(-u * u * 1.7f) + (N.F(x / (26 * U), 3, 9, 3) - 0.5f) * 16 * U; }
        Brush.Slope(hill, Mound, H, moss, (x, y) => 0.46f - (x - cx) / (300 * U) * 0.3f - (y - Mound(x)) / (190 * U) * 0.34f + (N.F(x / 20f, y / 9f, 6, 4) - 0.5f) * 0.6f, rng, 2, 6, 0.26f, -0.2f);
        // The stonework: a deep arch of big blocks, steps going down, dark with something shining behind.
        var stone = new Ramp(0x0A1618, 0x1C2E2E, 0x3C5048, 0x6C7C64, 0xA8B088, 0xE8E8B8);
        float dw = 34 * U, dh = 62 * U, spring = foot - dh;
        bool InDoor(float x, float y, float grow) { float ax = MathF.Abs(x - cx); if (y > spring) return ax < dw + grow && y < foot; float r = dw + grow; return ax * ax + (y - spring) * (y - spring) < r * r; }
        Brush.Masonry(hill, (int)(cx - 78 * U), (int)(foot - 128 * U), (int)(cx + 78 * U), (int)foot, (x, y) => { float ax = MathF.Abs(x - cx); return !InDoor(x, y, 0) && ax < 72 * U - (foot - y) * 0.14f && y > foot - 116 * U + ax * ax / (110 * U) + (N.F(x / (12 * U), 1, 5, 3) - 0.5f) * 18 * U; }, stone, (x, y) => 0.42f - (x - cx) / (80 * U) * 0.16f - (y - foot + 60 * U) / (200 * U), 31, 15 * U, 25 * U, 0.24f, -1);
        // The ring of wedge stones.
        for (int y = (int)(spring - dw - 16 * U); y < foot; y++)
            for (int x = (int)(cx - dw - 16 * U); x <= cx + dw + 16 * U; x++)
            {
                if (!InDoor(x, y, 14 * U) || InDoor(x, y, 0)) continue;
                float a = y > spring ? (x < cx ? -1 : 1) * (100 + (y - spring) / (13 * U)) : MathF.Atan2(x - cx, spring - y) * 3.6f;
                int id = (int)MathF.Floor(a);
                float f = a - id;
                hill.Set(x, y, stone[0.56f + (N.H(id, 3, 8) - 0.5f) * 0.18f - (x - cx) / (90 * U) * 0.2f + (f < 0.10f ? -0.36f : 0) + (N.F(x / 4f, y / 4f, id, 2) - 0.5f) * 0.22f + (InDoor(x, y, 2 * U) ? -0.16f : InDoor(x, y, 12 * U) ? 0 : 0.10f)]);
            }
        // Inside: steps down into a green-blue light, one leaf of the door ajar.
        var glow = new Ramp(0x041014, 0x0A3438, 0x147A74, 0x4CD8B8, 0xD0FFE8);
        for (int y = (int)(spring - dw); y < foot; y++)
            for (int x = (int)(cx - dw); x <= cx + dw; x++)
            {
                if (!InDoor(x, y, 0)) continue;
                float u = (x - cx) / dw, v = (foot - y) / (dh + dw);
                bool leafL = u < -0.12f - v * 0.02f, leafR = u > 0.42f;
                if (leafL || leafR)
                {
                    float q = leafL ? (u + 1) / 0.88f : (u - 0.42f) / 0.58f;
                    float t = 0.40f + (N.F(x / (5 * U), y / (24 * U), leafL ? 5 : 6, 3) - 0.5f) * 0.3f - (leafL ? 0 : 0.14f) + (q > 0.95f && leafL ? 0.3f : 0);
                    // A ring of runes and an iron ring.
                    float rx = (q - 0.5f) * (leafL ? 1 : 0.7f), ry = (v - 0.46f) * 1.6f, rr = MathF.Sqrt(rx * rx + ry * ry);
                    // (Signs in a ring: each a few strokes in its own small square, with a thin line inside and outside.)
                    float turn = (MathF.Atan2(ry, rx) / MathF.Tau + 1) * 11 % 11, band = (rr - 0.26f) / 0.12f;
                    int sign = (int)turn;
                    float a1 = (turn - sign) * 1.5f - 0.25f;
                    bool rune = leafL && (band is > 0 and < 1 && a1 is > 0 and < 1 && N.H(sign * 9 + (int)(a1 * 3), (int)(band * 4), 5) < 0.56f || MathF.Abs(rr - 0.235f) < 0.012f || MathF.Abs(rr - 0.405f) < 0.012f);
                    hill.Set(x, y, rune ? glow[0.86f] : new Ramp(0x0A1210, 0x20281E, 0x3E4430, 0x787A50)[t]);
                    continue;
                }
                float d = MathF.Sqrt(MathF.Pow((u - 0.15f) * 1.5f, 2) + MathF.Pow((v - 0.18f) * 1.4f, 2));
                bool step = v < 0.4f && (v * 13 - MathF.Floor(v * 13)) < 0.3f;
                hill.Set(x, y, glow[0.95f - d * 0.95f + (step ? -0.2f : 0) + (N.V(x / 3f, y / 3f, 4) - 0.5f) * 0.1f]);
            }
        // The great tree on top: a trunk that spreads into its roots, and the roots running down over the mound and round the arch.
        var bark = new Ramp(0x0A1012, 0x1C2620, 0x3C4430, 0x6C6C44, 0xB0A868, 0xF0E8A8);
        void Root(Func<float, V2> way, float w0, float w1, int seed)
        {
            // A shadow on the ground beside it, then the root itself, knotted and thinning.
            for (int pass = 0; pass < 2; pass++)
            {
                var p = way(0);
                for (int i = 1; i <= 30; i++)
                {
                    float t = i / 30f;
                    var q = way(t) + V(N.V(t * 5, seed, 5) - 0.5f, N.V(t * 5, seed, 9) - 0.5f) * 13 * U * MathF.Sin(t * MathF.PI);
                    float w = (w0 + (w1 - w0) * MathF.Pow(t, 0.7f)) * (0.86f + 0.3f * N.V(t * 9, seed, 3));
                    if (pass == 0) for (int k = 0; k < 12 * U; k++) { var at = V2.Lerp(p, q, k / (12 * U)); for (float g = 0; g < w * 0.95f; g++) hill.Tint((int)(at.X + w * 0.12f), (int)(at.Y + g), Tone.Rgb(0x040C0E), 0.10f); }
                    else Brush.Beam(hill, p, q + (q - p) * 0.3f, w, bark, 0.46f - t * 0.05f, -1, seed);
                    p = q;
                }
            }
        }
        float peak = Mound(cx);
        for (int i = 0; i < 12; i++)
        {
            // Out to the sides, each a little lower on the slope than the last.
            float sd = i % 2 == 0 ? -1 : 1, far = (250 - i * 13 + 26 * N.H(i, 1, 7)) * U, deep = (4 + i * 10) * U, from = (12 + i * 2.2f) * U;
            Root(t => { float x = cx + sd * (from + (far - from) * t); return V(x, Mound(x) - 6 * U * (1 - t) + deep * MathF.Pow(t, 0.8f) + 4 * U); }, (25 - i * 0.9f) * U, 3.4f * U, 60 + i * 9);
        }
        foreach (float sd in new[] { -1f, 1f })
        {
            // Two that come down on either side of the door, and take hold in the ground.
            Root(t => V(cx + sd * (18 + 44 * MathF.Sin(MathF.Min(1, t * 1.5f) * MathF.PI / 2) + 12 * MathF.Max(0, t - 0.7f) * 3) * U, peak - 4 * U + (foot + 10 * U - peak) * MathF.Pow(t, 1.25f)), 27 * U, 9 * U, sd < 0 ? 201 : 211);
            Root(t => V(cx + sd * (22 + 66 * MathF.Sin(MathF.Min(1, t * 1.4f) * MathF.PI / 2) + 30 * MathF.Max(0, t - 0.6f)) * U, peak - 2 * U + (foot + 4 * U - peak) * MathF.Pow(t, 1.5f)), 20 * U, 6 * U, sd < 0 ? 221 : 231);
        }
        hill.Each((int)(cx - 110 * U), 0, (int)(cx + 120 * U), (int)(peak + 74 * U), (x, y) =>
        {
            float up = (peak + 10 * U - y) / U, mid = cx + 6 * U + up * 0.075f * U;
            float rise = (Mound(x) + 8 * U - y) / U;
            float half = (37 - 13 * MathF.Min(1, up / 300f) + 44 * MathF.Exp(-MathF.Max(-14, rise) / 19f)) * U, u = (x - mid) / half;
            // Its foot isn't cut off straight: it breaks up into the first of the roots, which run on over the mound.
            float toe = MathF.Pow(MathF.Abs(MathF.Sin((x - cx) / (8.5f * U) + N.V(y / (12 * U), 7, 3) * 1.2f)), 1.6f);
            if (y > Mound(x) - 2 * U + toe * (44 - MathF.Abs(x - cx) / U * 0.18f) * U) return null;
            u += (N.V(y / (16 * U), 2, 5) - 0.5f) * 0.10f;
            if (MathF.Abs(u) > 1) return null;
            // Ridges of bark that follow the trunk and spread with it; a hollow, and light from the left.
            float grain = N.R(u * 5.2f + N.V(y / (40 * U), 3, 8) * 0.8f, y / (70 * U), 55, 3), fine = N.F(u * 15, y / (9 * U), 57, 2) - 0.5f;
            float t = 0.40f - u * 0.17f - MathF.Pow(MathF.Abs(u), 4) * 0.16f + (grain - 0.55f) * 0.62f + fine * 0.2f - MathF.Max(0, up - 90) / 900f;
            if (rise < 14) t += (toe - 0.55f) * 0.34f * MathF.Min(1, (14 - rise) / 16);
            float hx = (x - mid + 9 * U) / (8 * U), hy = (up - 74) / 15, hole = hx * hx + hy * hy;
            if (hole < 1) t = 0.04f + 0.1f * hole; else if (hole < 1.7f) t += 0.14f;
            var c = bark[t];
            // Moss on the side the light comes from, thicker near the ground.
            float grow = N.F(x / (10 * U), y / (15 * U), 77, 3) + 0.24f * MathF.Exp(-MathF.Max(0, up) / 50f) - (u + 1) * 0.12f;
            return grow > 0.56f ? moss[t + 0.12f] : c;
        });
        for (int i = 0; i < 34; i++)
        {
            // Moss where the trunk meets the mound.
            float x = cx + ((float)rng.NextDouble() - 0.5f) * 170 * U, y = Mound(x) + (4 + 26 * (float)rng.NextDouble()) * U;
            if (InDoor(x, y, 18 * U)) continue;
            Brush.Clump(hill, x, y, (5 + 7 * (float)rng.NextDouble()) * U, (3 + 3 * (float)rng.NextDouble()) * U, moss, toSun, rng, -0.14f, 0.05f, 0.95f, 0.8f);
        }
        for (int i = 0; i < 46; i++)
        {
            // Moss and ivy over it all.
            float x = cx + ((float)rng.NextDouble() - 0.5f) * 230 * U, y = MathF.Max(Mound(x), foot - 118 * U) + (float)rng.NextDouble() * 34 * U;
            if (InDoor(x, y, 16 * U)) continue;
            Brush.Clump(hill, x, y, (7 + 9 * (float)rng.NextDouble()) * U, (3 + 4 * (float)rng.NextDouble()) * U, moss, toSun, rng, i % 3 == 0 ? 0.14f : -0.04f, 0.05f, 0.95f, 0.9f);
        }
        for (int i = 0; i < 15; i++) { float x = cx + (-30 + 60 * i / 14f) * U; int n = (int)((6 + 22 * N.H(i, 3, 4)) * U); float ty = spring - MathF.Sqrt(MathF.Max(0, dw * dw - (x - cx) * (x - cx))) - 3 * U; for (int q = 0; q < n; q++) { hill.Set((int)(x + MathF.Sin(q * 0.3f) * 1.2f), (int)ty + q, moss[0.5f]); if (q % 4 == 0) hill.Set((int)(x + MathF.Sin(q * 0.3f) * 1.2f) + (q % 8 == 0 ? 1 : -1), (int)ty + q, moss[0.72f]); } }
        // Steps up to it, worn hollow; a standing stone on either side.
        for (int i = 0; i < 4; i++)
        {
            float w = (44 + i * 13) * U, y = foot + i * 8 * U;
            for (int x = (int)-w; x <= w; x++) for (int q = 0; q < 8 * U; q++) hill.Set((int)cx + x, (int)(y + q + MathF.Cos(x / w * 1.5f) * 2 * U), stone[(q < 3 * U ? 0.66f : 0.34f) - x / w * 0.12f + (N.F(x / (7 * U), i * 3, 5, 3) - 0.5f) * 0.36f]);
        }
        foreach (float sx in new[] { -112f, 118f })
            Brush.Rock(hill, (int)(cx + (sx - 18) * U), (int)(foot - 62 * U), (int)(cx + (sx + 18) * U), (int)(foot + 12 * U), (x, y) => MathF.Abs(x - cx - sx * U) < 13 * U - MathF.Max(0, foot - 44 * U - y) * 0.5f + (N.V(y / (6 * U), sx, 3) - 0.5f) * 5 * U, stone, (x, y) => 0.46f, toSun, 71, 16 * U, 1.8f);
        // Teal light on the steps, the roots and the ground.
        Brush.Lamp(hill, cx + 4 * U, foot - 4 * U, 100 * U, 60 * U, 0x60F0C8, 0.7f);
        Brush.Grass(hill, x => foot + 14 * U, H, 5 * U, 15 * U, moss, (x, y) => 0.46f - (y - foot) / H * 0.8f + 0.4f * MathF.Exp(-MathF.Pow((x - cx) / (90 * U), 2)) * MathF.Max(0, 1 - (y - foot) / (60 * U)), rng, 0.1f, 0.5f, (x, y) => MathF.Abs(x - cx) > (60 + (y - foot) * 0.8f / U * 0.4f) * U);
        e.Stir(new Flicker(new[] { (cx + 5 * U, foot - 26 * U, 78 * U), (cx + 5 * U, foot - 30 * U, 30 * U) }, 0x40E8C0, 0.3f, 0.35f, 0.9f));
        e.Stir(new Sparks(e, cx + 5 * U, foot - 14 * U, 30 * U, 16, 3.4f, 0, 0xE8FFF0, 0x70F0D0, 0x30A898));
        e.Stir(new MistBanks(e, 9, ground - 6 * U, e.Y(0.90f), 0x90D8B0, 0.13f, 4, 44));
        e.Stir(new Motes(e, 90, 0, 0, W, e.Y(0.85f), (x, y) => { float a = MathF.Atan2(y + 120 * U, x - e.X(0.20f)); return a is > 0.6f and < 1.6f ? 0.75f : 0.1f; }, 0xF0FFC8));

        // The farmer before it, staff in hand.
        var walk = e.Sheet(0.7f);
        var by = V(e.X(0.405f), e.Y(0.895f));
        for (int x = -18; x < 18; x++) for (int y = -2; y < 4; y++) hill.Tint((int)(by.X + x * U), (int)(by.Y + y), Tone.Rgb(0x04100E), 0.5f);
        var hand = new Figure(walk, e.Look, by.X, by.Y, U * 1.5f, V(0.7f, -0.3f), 0.40f, 0x0E2C2A, 0.26f).Stand(cloak: true, lantern: true, wind: 0.3f);
        if (e.Friend is { } friend)
        {
            float fx = by.X + 58 * U, fy = by.Y - 4 * U;
            for (int x = -18; x < 18; x++) for (int y = -2; y < 4; y++) hill.Tint((int)(fx + x * U), (int)(fy + y), Tone.Rgb(0x04100E), 0.5f);
            new Figure(walk, friend, fx, fy, U * 1.5f, V(-0.5f, -0.3f), 0.40f, 0x0E2C2A, 0.24f).Stand(wind: 0.2f);
        }
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 44 * U), (hand.X, hand.Y, 13 * U) }, 0xFFB050, 0.38f, 0.2f, 3));
        // Ferns, shining toadstools and a fallen trunk in front.
        var front = e.Sheet(1);
        var dark = new Ramp(0x030A0A, 0x081814, 0x10301E, 0x265030, 0x5C8040, 0xB0C870);
        Brush.Beam(front, V(e.X(0.70f), e.Y(1.02f)), V(e.X(1.06f), e.Y(0.86f)), 46 * U, new Ramp(0x050A08, 0x101A14, 0x222E20, 0x4A5434, 0x8C8C50), 0.32f, -1, 5);
        for (int i = 0; i < 26; i++)
        {
            float t = (float)rng.NextDouble(), x = e.X(0.72f + 0.34f * t), y = e.Y(0.945f - 0.155f * t);
            Brush.Clump(front, x, y, (8 + 9 * (float)rng.NextDouble()) * U, (3 + 3 * (float)rng.NextDouble()) * U, dark, toSun, rng, 0.16f, 0.1f, 1, 0.9f);
        }
        void Fern(float x, float y, float size, int seed)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = -MathF.PI / 2 + (i - 4) * 0.30f, len = size * (1 - MathF.Abs(i - 4) * 0.07f);
                for (float t = 0; t < 1; t += 0.8f / len)
                {
                    float bend = a + MathF.Sign(i - 4) * t * t * 0.8f;
                    float fx = x + MathF.Cos((a + bend) / 2) * len * t, fy = y + MathF.Sin((a + bend) / 2) * len * t + t * t * len * 0.16f, w = size * 0.13f * MathF.Sin(MathF.PI * MathF.Pow(t, 0.6f));
                    if ((int)(t * len) % 3 != 0) { front.Set((int)fx, (int)fy, dark[0.4f]); continue; }
                    for (float q = -w; q <= w; q++) front.Set((int)(fx - MathF.Sin(bend) * q), (int)(fy + MathF.Cos(bend) * q + MathF.Abs(q) * 0.3f), dark[0.34f + 0.4f * t + (q < 0 ? 0.12f : 0)]);
                }
            }
        }
        for (int i = 0; i < 9; i++) Fern(e.X(i < 5 ? -0.02f + 0.065f * i : 0.78f + 0.07f * (i - 5)), e.Y(1.0f) - (i < 5 ? (4 - i) * 5 : (i - 5) * 8) * U, (46 + 26 * (float)rng.NextDouble()) * U, i);
        var caps = new List<(float, float, float)>();
        for (int i = 0; i < 8; i++)
        {
            float t = (float)rng.NextDouble(), x = e.X(0.74f + 0.22f * t), y = e.Y(0.925f - 0.14f * t), k = (3 + 4 * (float)rng.NextDouble()) * U;
            for (int b = 0; b < k * 1.4f; b++) front.Set((int)x, (int)y - b, Tone.Rgb(0xB8E8D0));
            for (int b = 0; b < k; b++) for (int a = (int)(-k * MathF.Sqrt(1 - b * b / (k * k))); a <= k * MathF.Sqrt(1 - b * b / (k * k)); a++) front.Set((int)x + a, (int)(y - k * 1.3f) - b, new Ramp(0x14564E, 0x3CC8A0, 0xC8FFD8)[0.4f + b / k * 0.4f - a / k * 0.2f]);
            caps.Add((x, y - k * 1.4f, k * 4.4f));
        }
        e.Stir(new Flicker(caps, 0x40E8B0, 0.26f, 0.4f, 0.7f));
        // A big trunk at the edge.
        for (int k = 0; k < 9; k++) Brush.Beam(front, V(e.X(0.0f) + k * 1.5f * U, H - k * 50 * U + 20), V(e.X(0.0f) + (k + 1.4f) * 1.5f * U, H - (k + 1.4f) * 50 * U + 20), (74 - 22 * MathF.Pow(k / 9f, 0.5f)) * U, new Ramp(0x040A0A, 0x0C1612, 0x1C2A1E, 0x3C4830, 0x7C8450), 0.34f, 1, 91);
        for (int i = 0; i < 30; i++) Brush.Clump(front, e.X(-0.03f + 0.17f * (float)rng.NextDouble()), (float)rng.NextDouble() * 60 * U - 16 * U, (12 + 14 * (float)rng.NextDouble()) * U, (8 + 8 * (float)rng.NextDouble()) * U, dark, toSun, rng, 0.4f, 0, 0.8f, 0.8f, 0.5f);
        Brush.Sink(front, e.Y(0.88f), H, 0x030A0A, 0.6f);
        e.Stir(new Fireflies(e, 14, e.X(0.05f), e.Y(0.5f), e.X(0.95f), e.Y(0.92f), 0xD8FFE8, 0x40D8A8, 8));
    }

    // ───────────────────────── Above the clouds ─────────────────────────

    static void Pass(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.56f);
        var sun = V(e.X(0.315f), hz - 6 * U);
        var toSun = V(-0.85f, -0.35f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1E2C68, 0x34508C, 0x5C80A8, 0xA0AEB8, 0xE8C0A0, 0xFFD88C, 0xFFF0B8), 5, 0.04f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xE8B49C));
        Brush.Stars(sky, e.Y(0.2f), 40, rng);
        Brush.Glow(sky, sun.X, sun.Y, 300 * U, 170 * U, 0xFFE8A0, 0.8f);
        Brush.Streaks(sky, e.Y(0.10f), e.Y(0.44f), new Ramp(0x4C5C94, 0x8C84A4, 0xE8A898, 0xFFD8A0, 0xFFF4D0), 19, 0.36f, 1, 150 * U, 7 * U);
        Brush.Rays(sky, sun.X, sun.Y, -3.0f, -0.14f, 420 * U, 0xFFE8B0, 0.34f, 6, 7);
        Brush.Disc(sky, sun.X, sun.Y, 15 * U, 0xFFFFF0, 0xFFF0B0, 80 * U, 0.9f);

        var cloud = new Ramp(0x5C5C94, 0x8476A4, 0xB88EA8, 0xECAC9C, 0xFFD09C, 0xFFEEC4, 0xFFFFF0);
        var snow = new Ramp(0x46508C, 0x7078B0, 0xAC98BC, 0xF0B4A8, 0xFFDCB8, 0xFFF8E4);
        var rock = new Ramp(0x22264C, 0x383A62, 0x5C5078, 0x9C6E7C, 0xE4A084);
        // Far summits standing out of the cloud, then cloud, then nearer ones.
        var far = e.Sheet(0.06f);
        Brush.Peaks(far, Brush.Range(hz + 20 * U, 3, 0.5f, (e.X(0.05f), 70 * U, 90 * U), (e.X(0.17f), 44 * U, 80 * U), (e.X(0.47f), 58 * U, 90 * U), (e.X(0.60f), 84 * U, 100 * U)), H, rock.Through(0xE8B49C, 0.42f), snow.Through(0xF0C0A4, 0.3f), toSun, 7, hz + 10 * U, 26 * U, 0.5f);
        void Sea(Sheet s, float y, float high, float puff, int seed, float air)
        {
            var r = cloud.Through(0xF4C0A0, air);
            for (int i = 0; i < 6; i++) Brush.Cumulus(s, e.X(-0.2f + i * 0.22f), e.X(0.16f + i * 0.22f), y + high * 0.8f, y - high * (0.6f + 0.5f * N.H(i, 2, seed)), r, new V3(-0.6f, -0.6f, 0.3f), seed + i, puff, 6);
            s.Each(0, (int)(y + high * 0.4f), W, H, (x, yy) => s.Has(x, yy) ? null : r[0.36f + (N.F(x / (30 * U), yy / (7 * U), seed, 4) - 0.5f) * 1.1f]);
        }
        Sea(e.Sheet(0.10f), hz + 16 * U, 15 * U, 9 * U, 11, 0.4f);
        e.Stir(new Glitter(e, Enumerable.Range(0, 24).Select(_ => (sun.X + ((float)rng.NextDouble() - 0.5f) * 180 * U, hz + (4 + 20 * (float)rng.NextDouble()) * U)), 0xFFFFF0, 0.7f, 0.5f, 5));
        var mid = e.Sheet(0.18f);
        Brush.Peaks(mid, Brush.Range(e.Y(0.76f), 23, 0.6f, (e.X(0.86f), 268 * U, 210 * U), (e.X(0.72f), 150 * U, 140 * U), (e.X(1.02f), 200 * U, 170 * U)), H, rock, snow, toSun, 27, e.Y(0.36f), 40 * U, 0.48f);
        Brush.Haze(mid, e.Y(0.48f), e.Y(0.80f), 0xE8B0A4, 0.4f, 3, 0.4f);
        var low = e.Sheet(0.28f);
        Sea(low, e.Y(0.72f), 24 * U, 15 * U, 41, 0.12f);
        e.Stir(new MistBanks(e, 9, e.Y(0.62f), e.Y(0.74f), 0xFFE0C4, 0.16f, 6, 50));
        e.Stir(new Birds(e, 4, e.X(0.50f), e.Y(0.34f), 90 * U, 0x2C2C58));

        // The ledge: rock with snow on top, a cairn with flags, and the farmer.
        var ledge = e.Sheet(0.6f);
        float Top(float x)
        {
            float u = x / W;
            return e.Y(0.80f) + 90 * U * N.Smooth(0.44f, 0.26f, u) - 22 * U * N.Smooth(0.60f, 0.98f, u) + (N.V(x / (18 * U), 3, 5) - 0.5f) * 7 * U;
        }
        Brush.Rock(ledge, 0, 0, W, H, (x, y) => y > Top(x), rock, (x, y) => 0.44f - (y - Top(x)) / H * 0.7f + (x < e.X(0.42f) ? 0.12f : 0), toSun, 61, 26 * U, 1.1f);
        for (int x = 0; x < W; x++)
        {
            int n = (int)((9 + 13 * N.F(x / (16 * U), 4, 7, 3)) * U);
            for (int y = 0; y < n; y++) ledge.Set(x, (int)(Top(x) - 3 * U + y), snow[(y < 2 * U ? 0.92f : 0.66f - y / (float)n * 0.3f) + (N.F(x / (14 * U), y / (4 * U), 9, 2) - 0.5f) * 0.3f]);
        }
        // Footprints coming up from the right.
        for (int i = 0; i < 26; i++) { float x = e.X(0.545f + 0.018f * i), y = Top(x) + (2 + (i % 2) * 3) * U; for (int a = 0; a < 4 * U; a++) for (int b = 0; b < 2 * U; b++) ledge.Set((int)x + a, (int)y + b, snow[0.18f]); }
        float px = e.X(0.505f);
        var cairn = V(e.X(0.70f), Top(e.X(0.70f)));
        for (int i = 0; i < 7; i++)
        {
            float w = (34 - i * 4.2f) * U, y = cairn.Y - i * 8.4f * U;
            Brush.Rock(ledge, (int)(cairn.X - w / 2), (int)(y - 9 * U), (int)(cairn.X + w / 2), (int)(y + 2 * U), (x, yy) => { float u = (x - cairn.X) / (w / 2), v = (yy - y + 3.6f * U) / (5 * U); return u * u * u * u + v * v < 1; }, rock, (x, y2) => 0.56f + (N.H(i, 3, 5) - 0.5f) * 0.2f, toSun, 80 + i, 14 * U, 0.7f);
        }
        for (int i = 0; i < 9 * U; i++) for (int a = (int)(-5 * U); a < 5 * U; a++) if (i < 3 * U) ledge.Set((int)cairn.X + a, (int)(cairn.Y - 57 * U) - i, snow[0.9f]);
        var pole = V(cairn.X, cairn.Y - 100 * U);
        Brush.Beam(ledge, cairn - V(0, 50 * U), pole, 2.6f * U, Build.Timber, 0.5f, -1, 3);
        var post = V(e.X(0.93f), Top(e.X(0.93f)) - 62 * U);
        Brush.Beam(ledge, V(post.X, Top(post.X)), post, 3 * U, Build.Timber, 0.5f, -1, 5);
        e.Stir(new Bunting(e, pole.X, pole.Y + 3 * U, post.X, post.Y + 2 * U, 30 * U, 13, 9 * U, 0xE8584A, 0xF8C850, 0x58B080, 0x5890D0, 0xF4F0E4));
        for (int x = -16; x < 34; x++) for (int y = 0; y < 3; y++) ledge.Tint((int)(px + x * U), (int)(Top(px) + 3 * U + y), Tone.Rgb(0x34386C), 0.5f * (1 - MathF.Abs(x - 8) / 28f));
        if (e.Friend is { } friend)
        {
            float fx = px - 52 * U;
            for (int x = -16; x < 34; x++) for (int y = 0; y < 3; y++) ledge.Tint((int)(fx + x * U), (int)(Top(fx) + 3 * U + y), Tone.Rgb(0x34386C), 0.5f * (1 - MathF.Abs(x - 8) / 28f));
            new Figure(ledge, friend, fx, Top(fx) + 3 * U, U * 1.42f, V(-0.95f, -0.2f), 0.46f, 0x34386C, 0.24f, left: true).Stand(cloak: true, wind: 1.6f);
        }
        new Figure(ledge, e.Look, px, Top(px) + 3 * U, U * 1.42f, V(-0.95f, -0.2f), 0.44f, 0x34386C, 0.26f, left: true).Walk(2.0f, cloak: true, staff: true);

        // Nearest: drifts and a dark crag.
        var front = e.Sheet(1);
        float Edge(float x) => e.Y(0.955f) - 70 * U * N.Smooth(0.20f, -0.02f, x / W) - 30 * U * N.Smooth(0.78f, 1.02f, x / W) + (N.V(x / (26 * U), 5, 5) - 0.5f) * 10 * U;
        var dim = new Ramp(0x0E1230, 0x1A2046, 0x2E3260, 0x544C7C, 0xA87C94);
        Brush.Rock(front, 0, 0, W, H, (x, y) => y > Edge(x), dim, (x, y) => 0.42f - (y - Edge(x)) / H, toSun, 91, 24 * U, 1);
        for (int x = 0; x < W; x++) { int n = (int)((5 + 12 * N.F(x / (18 * U), 6, 7, 3)) * U); for (int y = 0; y < n; y++) front.Set(x, (int)Edge(x) - 2 + y, new Ramp(0x2E3468, 0x5C64A0, 0xA098C4, 0xF0C0BC)[0.86f - y / (float)n * 0.6f]); }
        Brush.Sink(front, e.Y(0.90f), H, 0x0C1030, 0.6f);
        e.Stir(new Falling(e, 70, new uint[] { 0xFFFFFF, 0xFFE8D0, 0xD8D8F8 }, 13, 46, 7, 2));
    }

    // ───────────────────────── Before the storm ─────────────────────────

    static void Storm(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.60f);
        var toSun = V(-0.9f, -0.3f);
        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz, new Ramp(0x0C121E, 0x141E2C, 0x20303E, 0x344A56, 0x5A7270, 0xA0A67C, 0xE8D890, 0xFFF4C4), 47, U * 1.35f, 0.62f, -0.03f, V(e.X(0.06f), hz - 10 * U), 1.0f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0x8A926C));
        // The front of the storm: a dark shelf of cloud in layers, right across.
        for (int layer = 0; layer < 3; layer++)
        {
            float low = e.Y(0.20f + 0.085f * layer);
            var r = new Ramp(0x0A101A, 0x141E2A, 0x263642, 0x486068, 0x90A088);
            int seed = 60 + layer;
            sky.Over(0, 0, W, (int)(low + 60 * U), (x, y, was) =>
            {
                float edge = low + 34 * U * (x / (float)W - 0.5f) * -1 + (N.F(x / (90 * U), layer, seed, 4) - 0.5f) * 46 * U + 12 * U * MathF.Sin(x / (120 * U) + layer);
                float d = (edge - y) / (52 * U);
                if (d < 0 || d > 1) return was;
                float t = 0.16f + 0.75f * MathF.Pow(1 - d, 3) * N.Smooth(1.05f, 0.1f, x / (float)W) + (N.F(x / (30 * U), (y - edge) / (6 * U), seed + 5, 3) - 0.5f) * 0.3f;
                return Tone.Mix(was, r[t], N.Smooth(1, 0.55f, d) * 0.92f);
            });
        }
        // Rain falling already, far away on the right.
        sky.Over(0, (int)e.Y(0.26f), W, (int)hz, (x, y, was) =>
        {
            float u = (x + (y - e.Y(0.3f)) * 0.42f) / W, k = N.Smooth(0.52f, 0.72f, u) * N.Smooth(1.24f, 0.95f, u) * N.Smooth(e.Y(0.26f), e.Y(0.36f), y);
            return Tone.Mix(was, new Ramp(0x1E2C38, 0x465A62, 0x7C8C84)[0.42f + (N.F((x + y * 0.42f) / (7 * U), y / (120 * U), 9, 3) - 0.5f) * 1.2f], k * 0.72f);
        });
        e.Stir(new Lightning(e, e.X(0.66f), e.Y(0.25f), 170 * U, 0xE0E8FF, 1.4f));
        e.Stir(new Bolt(e, e.X(0.78f), e.Y(0.27f), hz - 2 * U, 0xF8F8FF));

        var far = e.Sheet(0.12f);
        Brush.Slope(far, Brush.Ridge(hz + 0 * U, 15 * U, 160 * U, 8), H, new Ramp(0x1E2E38, 0x344648, 0x68745A, 0xC4B46C), (x, y) => 0.66f - x / (float)W * 0.6f - (y - hz) / (120 * U) + (N.F(x / 26f, y / 6f, 4, 3) - 0.5f) * 0.36f, rng, 3, 7, 0.18f);
        for (int i = 0; i < 60; i++) { float x = (float)rng.NextDouble() * W; Brush.FarTree(far, x, hz + (6 + 14 * (float)rng.NextDouble()) * U, (4 + 6 * (float)rng.NextDouble()) * U, new Ramp(0x14222A, 0x28383A, 0x5C6444, 0xB8A85C), toSun, rng); }
        // The farm on its rise: a red barn and the cabin with the lamp lit.
        var farm = e.Sheet(0.35f);
        var gold = new Ramp(0x2A2018, 0x5E4422, 0xA8782C, 0xE8B040, 0xFFDC70, 0xFFF6B8);
        float Rise(float x) => hz + 22 * U - 30 * U * MathF.Exp(-MathF.Pow((x / W - 0.80f) / 0.16f, 2)) + (N.V(x / (40 * U), 2, 5) - 0.5f) * 4 * U;
        Brush.Slope(farm, Rise, H, gold, (x, y) => 0.62f - x / W * 0.36f - (y - Rise(x)) / H * 0.3f + (N.F(x / (60 * U), y / (10 * U), 8, 3) - 0.5f) * 0.4f, rng, 3, 8, 0.2f);
        var barn = V(e.X(0.845f), Rise(e.X(0.845f)) + 7 * U);
        var red = new Ramp(0x1C0C10, 0x4A1A1A, 0x8A3224, 0xD0623A, 0xFFAC70);
        void Slab(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, Ramp r, float t, float board) => Build.Poly(farm, (x, y) => r[t + ((x - barn.X) % (board * U) < 1 ? -0.16f : 0) + (N.F(x / 3f, y / 14f, 5, 2) - 0.5f) * 0.24f], barn + V(x0, y0) * U, barn + V(x1, y1) * U, barn + V(x2, y2) * U, barn + V(x3, y3) * U);
        Slab(22, 0, 22, -34, 78, -32, 78, -2, red, 0.24f, 5);
        Build.Poly(farm, (x, y) => red[0.50f + ((int)(x - barn.X) % (int)MathF.Max(2, 5 * U) == 0 ? -0.16f : 0) + (N.F(x / 3f, y / 14f, 5, 2) - 0.5f) * 0.24f], barn + V(-22, 0) * U, barn + V(-22, -34) * U, barn + V(-14, -50) * U, barn + V(0, -58) * U, barn + V(14, -50) * U, barn + V(22, -34) * U, barn + V(22, 0) * U);
        Build.Poly(farm, (x, y) => Build.Slates[0.36f + ((int)(y - barn.Y) % (int)MathF.Max(2, 4 * U) == 0 ? -0.12f : 0)], barn + V(0, -61) * U, barn + V(56, -58) * U, barn + V(82, -30) * U, barn + V(24, -33) * U, barn + V(14, -52) * U);
        Build.Poly(farm, (x, y) => Tone.Rgb(0x1A1014), barn + V(-9, 0) * U, barn + V(-9, -24) * U, barn + V(9, -24) * U, barn + V(9, 0) * U);
        foreach (var (x0, y0, x1, y1) in new[] { (-10f, 0f, -10f, -25f), (10f, 0f, 10f, -25f), (-10f, -25f, 10f, -25f), (-22f, -34f, -14f, -51f), (-14f, -51f, 0f, -59f), (0f, -59f, 14f, -51f), (14f, -51f, 22f, -34f), (-5f, -34f, 5f, -34f), (-5f, -42f, 5f, -42f), (-5f, -34f, -5f, -42f), (5f, -34f, 5f, -42f) }) Brush.Beam(farm, barn + V(x0, y0) * U, barn + V(x1, y1) * U, 2 * U, Build.Plaster, 0.62f, -1, 3);
        Build.Cabin(farm, barn.X - 116 * U, barn.Y + 8 * U, 0.62f * U, 0.42f, -1, 8, true);
        e.Stir(new Smoke(e, barn.X - 66 * U, barn.Y - 40 * U, 0x9CA8A0, 24, 70, 2, 9, 0.3f));
        e.Stir(new Flicker(new[] { (barn.X - 80 * U, barn.Y - 2 * U, 34 * U) }, 0xFFB050, 0.2f, 0.2f, 2));
        float Bright(float x, float y) => 0.86f - x / W * 0.5f + (N.F((x + y) / (80 * U), y / (22 * U), 12, 3) - 0.5f) * 0.6f - (y - hz) / H * 0.7f;
        Brush.Wheat(farm, x => Rise(x) + 9 * U, H, 5 * U, 16 * U, gold, Bright, rng, 0.9f, 0.7f, (x, y) => !(x > barn.X - 122 * U && x < barn.X + 84 * U && y < barn.Y + 14 * U));

        // The scarecrow, the last sun on him.
        var field = e.Sheet(0.65f);
        var man = V(e.X(0.285f), e.Y(0.86f));
        var pole = new Ramp(0x1A1210, 0x442C1E, 0x7C5432, 0xC08C50, 0xFFD890);
        V2 S(float x, float y) => man + V(x + y * 0.05f, y) * U;
        Brush.Beam(field, S(0, 20), S(0, -128), 6 * U, pole, 0.44f, -1, 3);
        Brush.Beam(field, S(-54, -96), S(52, -104), 4.4f * U, pole, 0.50f, -1, 4);
        var coat = new Ramp(0x12141E, 0x262C3E, 0x46506A, 0x8088A0, 0xE8DCC0);
        Build.Poly(field, (x, y) => coat[0.42f - (x - man.X) / (60 * U) * 0.36f + (N.F(x / (5 * U), y / (16 * U), 5, 3) - 0.5f) * 0.5f], S(-48, -104), S(-14, -112), S(12, -113), S(50, -112), S(52, -96), S(22, -90), S(24, -60), S(40, -30), S(30, -34), S(26, -22), S(14, -36), S(6, -24), S(-4, -38), S(-14, -26), S(-20, -44), S(-18, -88), S(-50, -88));
        Build.Poly(field, (x, y) => new Ramp(0x3A1418, 0x8A2C24, 0xD86040, 0xFFB880)[0.5f - (x - man.X) / (40 * U) * 0.3f + ((x / (int)(4 * U) + y / (int)(4 * U)) % 2 == 0 ? 0.08f : -0.08f)], S(-14, -112), S(12, -113), S(8, -100), S(60, -84), S(56, -76), S(8, -92), S(-10, -100));
        // Straw at the cuffs and neck, a sack for a head, stitches for a smile, a hat with a hole in it.
        void Straw(float x, float y, float dx, float dy, int n) { for (int i = 0; i < n; i++) { var p = S(x, y); Brush.Beam(field, p + V(0, (i - n / 2f) * 1.4f * U), p + V(dx * (0.6f + 0.6f * N.H(i, 1, (int)x + 99)), dy + (i - n / 2f) * 3 + 4 * N.H(i, 2, (int)x + 99)) * U, 1.2f, gold, 0.72f, -1, i); } }
        Straw(-49, -96, -14, 2, 8); Straw(51, -104, 16, 3, 8); Straw(0, -36, 6, 18, 9); Straw(-8, -112, -8, 4, 5); Straw(10, -112, 14, 4, 6);
        var head = S(-1, -128);
        for (int y = (int)(-15 * U); y <= 14 * U; y++) for (int x = (int)(-14 * U); x <= 14 * U; x++) { float u = x / (13 * U), v = y / (14 * U); if (u * u + v * v < 1) field.Set((int)head.X + x, (int)head.Y + y, new Ramp(0x3A2818, 0x8C6840, 0xD0A468, 0xFFE4A4)[0.54f - u * 0.34f - v * 0.12f + (N.H(x / 2, y / 2, 4) - 0.5f) * 0.12f]); }
        var ink = Tone.Rgb(0x1C1418);
        foreach (float ex in new[] { -5.4f, 4.6f }) for (int q = -2; q <= 2; q++) { field.Set((int)(head.X + (ex + q * 0.8f) * U), (int)(head.Y + (-3 + q * 0.8f) * U), ink); field.Set((int)(head.X + (ex - q * 0.8f) * U), (int)(head.Y + (-3 + q * 0.8f) * U), ink); }
        for (float q = -7; q <= 7; q += 0.6f) { var m = head + V(q, 6 - q * q * 0.06f + 1) * U; field.Set((int)m.X, (int)m.Y, ink); if ((int)(q + 9) % 3 == 0) { field.Set((int)m.X, (int)m.Y - 1, ink); field.Set((int)m.X, (int)m.Y + 1, ink); } }
        var hat = new Ramp(0x1C1410, 0x4C3420, 0x906434, 0xD8A450, 0xFFE498);
        Build.Poly(field, (x, y) => hat[0.5f - (x - head.X) / (30 * U) * 0.3f + (N.F(x / (3 * U), y / (2 * U), 6, 2) - 0.5f) * 0.3f], head + V(-14, -8) * U, head + V(-10, -30) * U, head + V(2, -36) * U, head + V(12, -28) * U, head + V(13, -9) * U);
        Build.Poly(field, (x, y) => hat[0.62f - (x - head.X) / (50 * U) * 0.3f + (N.F(x / (3 * U), y / (2 * U), 7, 2) - 0.5f) * 0.3f], head + V(-28, -4) * U, head + V(-14, -13) * U, head + V(13, -14) * U, head + V(29, -8) * U, head + V(12, -7) * U, head + V(-12, -5) * U);
        Brush.Beam(field, head + V(-13, -13) * U, head + V(13, -14) * U, 3 * U, new Ramp(0x3A1418, 0x8A2C24, 0xD86040), 0.5f, -1, 4);
        Build.Crow(field, S(38, -107).X, S(38, -107).Y, 1.35f * U, true, 0.44f);
        // The farmer runs for home with a hat to hold on to.
        var run = V(e.X(0.575f), e.Y(0.845f));
        // (With a friend along, nobody runs: they stand and watch it come.)
        if (e.Friend is { } friend)
        {
            new Figure(field, e.Look, run.X, run.Y, U * 1.22f, V(-0.9f, -0.2f), 0.52f, 0x3A3A34, 0.12f).Stand(cloak: true, wind: 2.2f);
            new Figure(field, friend, run.X + 34 * U, run.Y, U * 1.22f, V(-0.9f, -0.2f), 0.52f, 0x3A3A34, 0.12f, left: true).Stand(wind: 2.0f);
        }
        else new Figure(field, e.Look, run.X, run.Y, U * 1.22f, V(-0.9f, -0.2f), 0.52f, 0x3A3A34, 0.12f).Walk(2.4f, cloak: true);
        Brush.Wheat(field, x => e.Y(0.795f) + (N.V(x / (30 * U), 3, 5) - 0.5f) * 10 * U, H + 20 * U, 18 * U, 42 * U, gold, (x, y) => Bright(x, y) + 0.12f, rng, 0.95f, 0.62f, (x, y) => !(MathF.Abs(x - run.X) < 24 * U && y < run.Y - 3 * U) && !(MathF.Abs(x - man.X) < 9 * U && y < man.Y));

        var front = e.Sheet(1);
        var shade = new Ramp(0x0A0C12, 0x1A1816, 0x382A1C, 0x745024, 0xD0963C, 0xFFE080);
        float Edge(float x) => e.Y(0.95f) - 26 * U * N.Smooth(0.2f, 0, x / W) - 20 * U * N.Smooth(0.75f, 1, x / W) + (N.V(x / (30 * U), 3, 7) - 0.5f) * 12 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, shade, (x, y) => 0.1f, rng, 3, 7, 0.08f);
        Brush.Wheat(front, Edge, H + 34 * U, 34 * U, 60 * U, shade, (x, y) => 0.62f - x / W * 0.3f - (y - Edge(x)) / H * 2.6f, rng, 0.95f, 0.8f);
        Brush.Sink(front, e.Y(0.89f), H, 0x080A10, 0.6f);
        e.Stir(new Birds(e, 12, e.X(0.44f), e.Y(0.30f), 210 * U, 0x0A0E16, across: true));
        e.Stir(new Falling(e, 46, new uint[] { 0xF0C850, 0xFFE898, 0xA87830 }, 16, 190, 12, 2, turning: true));
        e.Stir(new Rain(e, 26, 0.9f, 0xC8D8E0, 420, 9, 0.24f));
    }

    // ───────────────────────── Rain on the seed shop window ─────────────────────────

    /// <summary>
    /// Somebody leaning on a counter with their arms folded, as finely drawn as in their portrait: they blink, look aside
    /// now and then and smile. line is where the counter begins; what's hidden stands in front of them. base is the light
    /// in the room, side the light from the left, rim the light on their edge from the right.
    /// </summary>
    static Frames Keeper(Easel e, BustLook who, Mood mood, float cx, float line, int scale, Func<int, int, bool> hidden, V3 room, V3 side, V3 rim)
    {
        const int bw = Sprites.BustW, bh = Sprites.BustH, more = 9, arms = 8;
        var sheet = Sprites.PaintBust(who, mood);
        int[] shots = { Sprites.BustRest, Sprites.BustBlink, Sprites.BustGlance, Sprites.BustSmall };
        int w = bw * scale, h = (bh + more + arms) * scale, left = (int)MathF.Round(cx) - w / 2, top = (int)MathF.Round(line) - (bh + more) * scale;
        var skin = sheet.Get(bw / 2 - 5, 27);
        var cloth = sheet.Get(5, bh - 3);
        if (cloth.A == 0) cloth = sheet.Get(8, bh - 2);
        var all = new Color[shots.Length][];
        for (int f = 0; f < shots.Length; f++)
        {
            var c = new Canvas(bw, bh + more + arms);
            for (int y = 0; y < bh + more; y++)
                for (int x = 0; x < bw; x++)
                {
                    var p = sheet.Get(shots[f] * bw + x, y < bh ? y : bh - 1 - (y - bh) % 3);
                    if (p.A > 0) c.Set(x, y, p);
                }
            // The arms, one laid over the other.
            void Arm(float x0, float y0, float x1, float y1, float shade)
            {
                float len = MathF.Max(1, MathF.Abs(x1 - x0));
                for (float t = 0; t <= 1; t += 0.5f / len)
                {
                    float ax = x0 + (x1 - x0) * t, ay = y0 + (y1 - y0) * t, r = 4.1f - 0.9f * t;
                    bool hand = t > 0.80f;
                    if (hand) r = 2.9f;
                    for (float q = -r; q <= r; q++)
                    {
                        var col = hand ? skin : cloth;
                        float lit = 1.10f - (q / r) * 0.24f - shade - (MathF.Abs(q) > r - 1 ? 0.18f : 0) - (t is > 0.76f and < 0.80f ? 0.22f : 0);
                        c.Set((int)MathF.Round(ax), (int)MathF.Round(ay + q), new Color((byte)Math.Clamp(col.R * lit, 0, 255), (byte)Math.Clamp(col.G * lit, 0, 255), (byte)Math.Clamp(col.B * lit, 0, 255)));
                    }
                }
            }
            int by = bh + more;
            Arm(bw - 3, by - 2, 9, by + 3, 0.12f);
            Arm(2, by - 2, bw - 10, by + 3.4f, 0);
            var px = all[f] = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = x / scale, sy = y / scale;
                    var p = c.Get(sx, sy);
                    if (p.A == 0 || left + x < 0 || top + y < 0 || left + x >= e.W || top + y >= e.H || hidden(left + x, top + y)) continue;
                    float k = 1 - sx / (float)bw;
                    var l = room + side * (0.15f + 0.95f * k * k);
                    if (!c.Has(sx + 1, sy) || !c.Has(sx + 1, sy - 1)) l += rim * 2.2f;
                    px[y * w + x] = new Color((byte)Math.Min(255, p.R * l.X), (byte)Math.Min(255, p.G * l.Y), (byte)Math.Min(255, p.B * l.Z));
                }
        }
        return new Frames(left, top, w, h, all, 1)
        {
            Which = t =>
            {
                float c = t % 11.4f;
                return c is > 2.9f and < 3.03f or > 7.1f and < 7.23f or > 7.4f and < 7.52f ? 1 : c is > 4.4f and < 6 ? 2 : c is > 9.2f and < 9.5f ? 3 : 0;
            },
        };
    }

    static void SeedShop(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.47f), vx = e.X(0.48f);
        // The wet street outside, blue and blurred.
        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz + 10 * U, new Ramp(0x2C3E54, 0x40566C, 0x5C7488, 0x8498A8, 0xB0C0C8), 9, U, 0.4f);
        sky.Each(0, (int)(hz + 8 * U), W, H, (_, _) => Tone.Rgb(0x6C8494));
        var outside = new Space(e, vx, hz, 400 * U) { Sky = 0.26f, Up = 0.16f, Corners = 0.1f, Air = 0x7C94A4, Far = 14 };
        const float g = -1.4f;
        outside.Pane(new(-20, g, 5.6f), new(40, 0, 0), new(0, 0, 40), s => new Mat(new Ramp(0x24323E, 0x465A68, 0x7C929C, 0xC0D0D0), 0.1f + (N.F(s.U * 0.9f, s.V * 0.5f, 5, 4) - 0.5f) * 0.9f));
        var blue = Walls.Select(w => w.Through(0x587084, 0.34f)).ToArray();
        for (int i = 0; i < 4; i++) House(outside, -9.6f + i * 5.2f, -4.6f + i * 5.2f, 13, 18, g, i % 2 == 0 ? 5.4f : 4.6f, 2.8f, 'f', 31 + i * 5, blue[(i + 1) % 5], RoofTiles[(i + 2) % 4].Through(0x587084, 0.3f), Shutters[i], 0.45f, i % 3);
        outside.Paint(sky);
        Person(e, outside, sky, 1.15f, g, 9.4f, VillagerDb.SeededLook(41, true, LifeStage.Grown), V(0, -1), 0.42f, true, 0x4C6478, 0.4f, f => f.Walk(0.6f, cloak: true));
        // Their umbrella.
        var um = outside.At(1.02f, g + 1.95f, 9.4f);
        for (int x = (int)(-26 * U); x <= 26 * U; x++) { float u = x / (26 * U); for (int y = (int)(-15 * U * MathF.Sqrt(1 - u * u)); y < -1.6f * U * MathF.Abs(MathF.Sin(u * 7)); y++) sky.Set((int)um.X + x, (int)um.Y + y, new Ramp(0x4A1A24, 0x9A3A3C, 0xD8705C, 0xF8B090)[0.5f - y / (30 * U) - u * 0.14f - (MathF.Abs(u * 2.2f - MathF.Round(u * 2.2f)) < 0.05f ? 0.2f : 0)]); }
        Brush.Beam(sky, um, um + V(1.5f * U, 22 * U), 1.6f, Build.Timber, 0.4f, -1, 3);
        Brush.Haze(sky, e.Y(0.1f), e.Y(0.8f), 0x9CB0BC, 0.24f, 5, 0.5f);
        e.Stir(new Rain(e, 200, 0.10f, 0xD0E0EC, 380, 11, 0.4f));

        // The shop.
        var room = e.Sheet(0.4f);
        var sp = new Space(e, vx, hz, 400 * U) { Sky = 0.13f, Up = 0.05f, From = V3.Normalize(new V3(0, 0.6f, 0.8f)), Corners = 0.16f, CornerReach = 0.5f };
        var wood = new Ramp(0x120C10, 0x2E1C18, 0x5A3824, 0x8E5E38, 0xC8925A, 0xF8D49C);
        var lime = new Ramp(0x2A2428, 0x5C4A40, 0x9C7C5C, 0xDCB484, 0xFFE8B8);
        const float wz = 5.1f, floor = -1.4f, wx0 = -1.55f, wx1 = 1.75f, wy0 = -0.42f, wy1 = 1.42f;
        bool Win(Spot s) => s.P.X > wx0 && s.P.X < wx1 && s.P.Y > wy0 && s.P.Y < wy1;
        sp.Box(-5, floor, wz, 5, 2.4f, wz + 0.35f, Stuff.Plaster(lime, 3, 0.04f).But(Win));
        sp.Pane(new(-5, floor, 1), new(10, 0, 0), new(0, 0, 4.2f), Stuff.Boards(wood, 0.2f, false, 5, 0.06f));
        sp.Pane(new(-5, 2.05f, 1), new(10, 0, 0), new(0, 0, 4.2f), Stuff.Boards(wood, 0.26f, true, 7, -0.02f));
        for (float x = -3.6f; x < 4; x += 1.5f) sp.Box(x, 1.86f, 1, x + 0.16f, 2.05f, wz, Stuff.Boards(wood, 0.2f, false, (int)(x * 9) + 50, 0.04f));
        // The frame and bars of the window, and a deep sill.
        foreach (var (x0, y0, x1, y1) in new[] { (wx0 - 0.12f, wy0 - 0.02f, wx0, wy1 + 0.12f), (wx1, wy0 - 0.02f, wx1 + 0.12f, wy1 + 0.12f), (wx0 - 0.12f, wy1, wx1 + 0.12f, wy1 + 0.12f) }) sp.Box(x0, y0, wz - 0.05f, x1, y1, wz + 0.2f, Stuff.Boards(wood, 0.12f, x1 - x0 > 1, 9, 0.14f));
        for (int i = 1; i < 4; i++) { float x = wx0 + (wx1 - wx0) * i / 4; sp.Box(x - (i == 2 ? 0.045f : 0.024f), wy0, wz + 0.05f, x + (i == 2 ? 0.045f : 0.024f), wy1, wz + 0.12f, Stuff.Plain(wood, 0.12f)); }
        for (int i = 1; i < 3; i++) { float y = wy0 + (wy1 - wy0) * i / 3; sp.Box(wx0, y - 0.022f, wz + 0.05f, wx1, y + 0.022f, wz + 0.12f, Stuff.Plain(wood, 0.12f)); }
        sp.Box(wx0 - 0.25f, wy0 - 0.1f, wz - 0.5f, wx1 + 0.25f, wy0, wz + 0.3f, Stuff.Boards(wood, 0.2f, true, 11, 0.2f));
        // Forty little drawers on the left, shelves of jars above; shelves and pots on the right.
        sp.Box(-4.4f, floor, 4.1f, -2.05f, 0.42f, wz, s => s.N.Z < -0.5f ? Stuff.Drawers(wood, 0.29f, 0.2f, 13, 0.14f)(s with { V = s.V - floor }) : Stuff.Boards(wood, 0.2f, false, 14, 0.06f)(s));
        sp.Box(-4.5f, 0.42f, 4.0f, -1.97f, 0.48f, wz, Stuff.Boards(wood, 0.2f, true, 15, 0.2f));
        foreach (float y in new[] { 0.98f, 1.5f }) sp.Box(-4.4f, y, 4.7f, -2.05f, y + 0.045f, wz, Stuff.Boards(wood, 0.2f, true, 17, 0.14f));
        sp.Box(2.25f, floor, 4.35f, 4.6f, -0.35f, wz, s => s.N.Z < -0.5f ? Stuff.Drawers(wood, 0.42f, 0.33f, 19, 0.1f)(s with { V = s.V - floor }) : Stuff.Boards(wood, 0.2f, false, 20, 0.06f)(s));
        sp.Box(2.16f, -0.35f, 4.25f, 4.7f, -0.29f, wz, Stuff.Boards(wood, 0.2f, true, 21, 0.2f));
        foreach (float y in new[] { 0.35f, 0.92f, 1.46f }) sp.Box(2.25f, y, 4.7f, 4.6f, y + 0.045f, wz, Stuff.Boards(wood, 0.2f, true, 23, 0.14f));
        var glass = new Ramp(0x2C3C3C, 0x6C8880, 0xB4CCB8, 0xF8FCE4);
        void Jar(float x, float y, float z, float r, float h, uint of) { var fill = Ramp.Of(Highmeadow.Engine.ColorX.Hex(of)); sp.Drum(x, z, r, y, y + h, s => new Mat(s.V < h * 0.68f ? fill : glass, 0.24f + (N.H((int)(s.U * 60), (int)(s.V * 60), 4) - 0.5f) * 0.2f + (MathF.Abs(s.U + r * 0.7f) < r * 0.24f ? 0.24f : 0))); sp.Drum(x, z, r * 0.8f, y + h, y + h + 0.04f, Stuff.Plain(wood, 0.24f)); }
        var seeds = new uint[] { 0xC89A50, 0x7A4A2A, 0xE8D8A8, 0x8A9A4A, 0xB8553A, 0x4A3A34, 0xE0B040, 0x9A7A9A };
        for (int i = 0; i < 9; i++) { Jar(-4.2f + i * 0.255f, 1.025f, 4.88f, 0.085f, 0.24f + 0.07f * (i % 3), seeds[i % 8]); if (i % 4 != 3) Jar(-4.2f + i * 0.255f, 1.545f, 4.88f, 0.09f, 0.2f + 0.05f * (i % 2), seeds[(i + 3) % 8]); Jar(-4.2f + i * 0.26f, 0.48f, 4.75f, 0.1f, 0.2f + 0.06f * ((i + 1) % 3), seeds[(i * 3 + 1) % 8]); }
        for (int i = 0; i < 7; i++) { Jar(2.45f + i * 0.31f, 0.965f, 4.88f, 0.095f, 0.22f + 0.06f * (i % 3), seeds[(i * 5 + 2) % 8]); Jar(2.45f + i * 0.31f, 1.505f, 4.88f, 0.09f, 0.2f + 0.05f * (i % 2), seeds[(i * 3 + 4) % 8]); }
        // Clay pots with seedlings on the sill and the right-hand shelf.
        var clay = new Ramp(0x2C1410, 0x6C3420, 0xB06038, 0xE89C64, 0xFFD8A8);
        var pots = new List<(float X, float Y, float Z, float R)>();
        void Pot(float x, float y, float z, float r) { sp.Drum(x, z, r * 0.72f, y, y + r * 1.5f, Stuff.Plain(clay, 0.12f, 0.1f), r); sp.Drum(x, z, r * 1.12f, y + r * 1.5f, y + r * 1.9f, Stuff.Plain(clay, 0.16f, 0.1f)); pots.Add((x, y + r * 1.9f, z, r)); }
        foreach (float x in new[] { -1.4f, -1.1f, 1.18f, 1.5f }) Pot(x, wy0, wz - 0.16f, 0.105f);
        for (int i = 0; i < 6; i++) Pot(2.5f + i * 0.34f, 0.395f, 4.86f, 0.1f);
        for (int i = 0; i < 3; i++) Pot(2.55f + i * 0.46f, -0.29f, 4.6f, 0.13f);
        // The counter in front with a scale, a lamp and paper packets.
        sp.Box(-5, floor, 2.55f, 5, -0.62f, 3.05f, Stuff.Boards(wood, 0.22f, false, 31, 0.02f));
        sp.Box(-5, -0.62f, 2.42f, 5, -0.55f, 3.15f, Stuff.Boards(wood, 0.24f, true, 33, 0.16f));
        sp.Drum(1.05f, 2.8f, 0.12f, -0.55f, -0.5f, Stuff.Plain(Brass, 0.1f)); sp.Drum(1.05f, 2.8f, 0.018f, -0.5f, -0.12f, Stuff.Plain(Brass, 0.2f));
        sp.Drum(0.84f, 2.8f, 0.1f, -0.42f, -0.395f, Stuff.Plain(Brass, 0.24f)); sp.Drum(1.26f, 2.8f, 0.1f, -0.36f, -0.335f, Stuff.Plain(Brass, 0.24f)); sp.Box(0.84f, -0.135f, 2.79f, 1.26f, -0.115f, 2.81f, Stuff.Plain(Brass, 0.3f));
        sp.Lamp(-1.25f, 0.12f, 2.9f, 6.5f, 0.86f, 0xFFB050, true, 0.12f);
        sp.Lamp(-1.25f, 0.4f, 3.6f, 4, 0.2f, 0xFFB050, false);
        sp.Lamp(0.1f, 0.6f, wz - 0.6f, 2.6f, 0.3f, 0x9CC4E0, false);
        sp.Lamp(3.2f, 1.7f, 3.9f, 3, 0.4f, 0xFFB050, true);
        sp.Paint(room);
        // Seedlings, bunches of dried flowers and strings of onions.
        var green = new Ramp(0x14281C, 0x2C5430, 0x5C8C40, 0xB0CC64, 0xF0F4A8);
        foreach (var (x, y, z, r) in pots)
        {
            var q = sp.At(x, y, z);
            float k = sp.Scale(z) * r;
            if (rng.NextDouble() < 0.6) Brush.Crown(room, q.X, q.Y - k * 1.1f, k * 1.3f, k * 1.3f, green, V(-0.7f, 0.1f), rng, 0.12f, 0.1f, 0.9f, 5);
            else for (int i = 0; i < 6; i++) Brush.Blade(room, q.X + (i - 2.5f) * k * 0.3f, q.Y, k * (2 + 1.4f * (float)rng.NextDouble()), (i - 2.5f) * 0.4f, green, 0.7f);
            if (rng.NextDouble() < 0.5) Brush.Rose(room, q.X, q.Y - k * 2.2f, MathF.Max(1.6f, k * 0.42f), Ramp.Of(Highmeadow.Engine.ColorX.Hex(Blooms[rng.Next(6)])), V(-0.7f, 0.1f), rng, 0.6f);
        }
        for (int i = 0; i < 9; i++)
        {
            float bx = -3.3f + i * 0.78f;
            var q = sp.At(bx, 1.84f, 4.1f);
            float k = sp.Scale(4.1f) * 0.12f;
            var r = Ramp.Of(Highmeadow.Engine.ColorX.Hex(new uint[] { 0xB87A9A, 0xD8B060, 0xC86A50, 0x8A7AB0 }[i % 4])).Through(0x5C4A40, 0.24f);
            for (int s = 0; s < 9; s++) Brush.Beam(room, q, q + V((s - 4) * k * 0.26f, k * 2.2f), 1.2f, green, 0.4f, -1, s);
            Brush.Crown(room, q.X, q.Y + k * 2.7f, k * 1.2f, k * 1.0f, r, V(-0.5f, 0.5f), rng, 0.12f, 0.1f, 0.9f, 5);
        }
        // The lamp on the counter, packets, a ledger, a scoop of beans.
        var lamp = sp.At(-1.25f, -0.55f, 2.85f);
        float lk = sp.Scale(2.85f);
        var bare = (V3[])room.C.Clone();
        for (int y = 0; y < lk * 0.3f; y++) { float v = y / (lk * 0.3f), hw = lk * (v < 0.12f ? 0.075f : v < 0.3f ? 0.03f : 0.065f * MathF.Sin(1.3f + v)); for (int x = (int)-hw; x <= hw; x++) room.Set((int)lamp.X + x, (int)lamp.Y - y, v < 0.42f ? Brass[0.6f - x / (hw + 0.1f) * 0.3f] : WarmGlass[0.96f - MathF.Abs(x) / (hw + 0.1f) * 0.4f]); }
        for (int y = 0; y < lk * 0.17f; y++) { float hw = lk * (0.065f + 0.10f * y / (lk * 0.17f)); for (int x = (int)-hw; x <= hw; x++) room.Set((int)lamp.X + x, (int)(lamp.Y - lk * 0.42f) + y, new Ramp(0x8A4A1C, 0xE09840, 0xFFD88C, 0xFFF8DC)[0.5f + y / (lk * 0.17f) * 0.4f - MathF.Abs(x) / hw * 0.2f]); }
        for (int i = 0; i < 7; i++)
        {
            var q = sp.At(i < 4 ? -1.02f + i * 0.155f : 1.36f + (i - 4) * 0.17f, -0.55f, 2.75f);
            float k = lk * 0.12f;
            var c = Ramp.Of(Highmeadow.Engine.ColorX.Hex(Blooms[i % 6]));
            for (int y = 0; y < k * 1.3f; y++) for (int x = 0; x < k; x++) room.Set((int)(q.X + x + y * 0.12f * (i % 2 == 0 ? 1 : -1)), (int)q.Y - y, y > k * 1.1f || x < 1 ? new Ramp(0x8A6A44, 0xE8D0A0, 0xFFF8DC)[0.6f] : MathF.Pow(x - k * 0.5f, 2) + MathF.Pow(y - k * 0.68f, 2) < k * k * 0.07f ? c[0.62f] : new Ramp(0x8A6A44, 0xE8D0A0, 0xFFF8DC)[0.52f]);
        }
        // Marigold leaning on the counter behind it all, and the cat asleep on it in the light of the lamp.
        var her = sp.At(-0.16f, -0.55f, 3.15f);
        e.Stir(Keeper(e, new BustLook("marigold", Folk("marigold"), BustScene.Garden) { Rosy = true }, Mood.Happy, her.X, her.Y, U >= 1.45f ? 2 : 1,
            (x, y) => room.C[y * W + x] != bare[y * W + x], new V3(0.60f, 0.50f, 0.50f), new V3(0.72f, 0.52f, 0.26f), new V3(0.10f, 0.15f, 0.20f)));
        var cat = sp.At(0.42f, -0.55f, 2.84f);
        float ck = lk * 0.0098f;
        for (int x = (int)(-20 * ck); x < 24 * ck; x++) for (int y = (int)(-1.5f * ck); y < 2.6f * ck; y++) if (MathF.Pow(x / (22 * ck), 2) + MathF.Pow((y - 0.6f * ck) / (2 * ck), 2) < 1) room.Tint((int)cat.X + x, (int)cat.Y + y, Tone.Rgb(0x2A140C), 0.42f);
        Ramp ginger = new(0x2E140C, 0x7A3A1C, 0xC8742E, 0xF0AC54, 0xFFE0A0), cream = new(0x4A2C20, 0xA8784C, 0xE8C490, 0xFFF0CC);
        int cw = (int)(50 * ck), ch = (int)(24 * ck), mx = (int)(25 * ck), my = (int)(20 * ck);
        var naps = new Color[2][];
        for (int i = 0; i < 2; i++) { var s = new Sheet(cw, ch, 0); Build.CatNapping(s, mx, my, ck, ginger, cream, new V3(-0.62f, -0.55f, 0.55f), i); naps[i] = e.Colour(s); }
        e.Stir(new Frames(cat.X - mx, cat.Y - my, cw, ch, naps, 0.72f));
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y - lk * 0.26f, 120 * U), (lamp.X, lamp.Y - lk * 0.26f, 40 * U) }, 0xFFB050, 0.2f, 0.12f, 2));
        var p0 = sp.At(wx0, wy1, wz + 0.06f);
        var p1 = sp.At(wx1, wy0, wz + 0.06f);
        e.Stir(new Drops(e, 60, p0.X, p0.Y, p1.X, p1.Y, 0xE8F4FC, (x, y) => sp.Z((int)x, (int)y) > 100));
        e.Stir(new Smoke(e, sp.At(2.0f, -0.3f, 2.9f).X, sp.At(0, -0.28f, 2.9f).Y, 0xF0E8DC, 34, 6, 2, 7, 0.3f, 8));
        // A cup of tea for whoever comes in.
        var cup = sp.At(2.0f, -0.55f, 2.8f);
        for (int y = 0; y < lk * 0.1f; y++) for (int x = (int)(-lk * (0.045f + 0.02f * y / (lk * 0.1f))); x <= lk * (0.045f + 0.02f * y / (lk * 0.1f)); x++) room.Set((int)cup.X + x, (int)cup.Y - y, new Ramp(0x3A5C80, 0xA8C8DC, 0xFFFFFF)[0.7f - x / (lk * 0.12f) - (MathF.Abs(y - lk * 0.05f) < 1 ? 0.4f : 0)]);

        var front = e.Sheet(1);
        var dark = new Ramp(0x080508, 0x140C0E, 0x281814, 0x4A2C1C, 0x8A5830);
        var nsp = new Space(e, vx, hz, 400 * U) { Sky = 0.14f, Up = 0.1f, Corners = 0 };
        nsp.Box(1.02f, floor, 1.4f, 2.4f, -0.62f, 1.75f, Stuff.Boards(dark, 0.16f, true, 3, 0.1f));
        nsp.Drum(-1.35f, 1.7f, 0.26f, floor, -0.66f, s => new Mat(s.N.Y > 0.5f ? new Ramp(0x1A0E08, 0x4A3018, 0x8A6434) : dark, 0.2f + (N.H((int)MathF.Floor(s.U * 12), 2, 5) - 0.5f) * 0.2f));
        nsp.Lamp(-0.6f, 0.2f, 2.2f, 4, 0.5f, 0xFFA848, false);
        nsp.Paint(front);
        for (int i = 0; i < 26; i++) Brush.Clump(front, e.X(0.90f + 0.14f * (float)rng.NextDouble()), e.Y(0.80f - 0.14f * (float)rng.NextDouble()), (10 + 10 * (float)rng.NextDouble()) * U, (7 + 7 * (float)rng.NextDouble()) * U, new Ramp(0x060E0A, 0x10241A, 0x204430, 0x4A6C38, 0xA0A850), V(-0.9f, -0.1f), rng, 0.4f, 0, 0.8f);
        Brush.Sink(front, e.Y(0.86f), H, 0x080506, 0.5f);
    }
}
