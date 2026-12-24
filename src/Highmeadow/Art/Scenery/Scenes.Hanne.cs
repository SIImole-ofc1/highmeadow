using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Journeys with Hanne: eleven places where there's something good to eat.</summary>
public static partial class Scenery
{
    // ───────────────────────── The fish market at dawn ─────────────────────────

    static void FishMarket(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.47f);
        var sun = V(e.X(0.30f), hz - 14 * U);
        var toSun = V(-0.6f, -0.45f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C5490, 0x6474A8, 0xA48CB0, 0xF0A89C, 0xFFC898, 0xFFE8B4), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 290 * U, 150 * U, 0xFFF0B8, 0.8f);
        Brush.Streaks(sky, e.Y(0.04f), e.Y(0.40f), new Ramp(0x7C80AC, 0xC494AC, 0xFFB49C, 0xFFDCB0), 33, 0.42f, 1, 170 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 12 * U, 0xFFFFF0, 0xFFF0B0, 60 * U, 0.85f);
        var coast = e.Sheet(0.04f);
        Brush.Slope(coast, x => hz + 3 * U - 34 * U * N.Smooth(0.52f, 1.0f, x / W) - (N.F(x / (50 * U), 2, 4, 3) - 0.3f) * 16 * U * N.Smooth(0.45f, 0.6f, x / W), hz + 2, new Ramp(0x54648C, 0x84809C, 0xD09CA0), (_, _) => 0.42f, rng, 2, 6, 0.16f);
        var walls = new[] { new Ramp(0x5C4458, 0x986870, 0xD49C84, 0xFFD0A4, 0xFFF0CC), new Ramp(0x4C4C6C, 0x7C7C8C, 0xB8ACA0, 0xF0D8B4, 0xFFF4D8), new Ramp(0x5C3C4C, 0xA05C58, 0xDC8C6C, 0xFFC090, 0xFFE4BC) };
        for (int i = 0; i < 15; i++) { float x = e.X(0.66f + i * 0.026f); Gabled(coast, x, hz + 3 * U, (15 + 5 * R()) * U, (17 + 13 * R()) * U, walls[i % 3], new Ramp(0x54343C, 0x945048, 0xD0805C), new Ramp(0x3C2C3C, 0x6C4C50, 0xA07868), i, 0.3f, U * 0.62f, 0.5f, false); }

        // Boats at their moorings, a wood of masts, and the light coming in between them.
        var harbour = e.Sheet(0.08f);
        var spar = new Ramp(0x2C2038, 0x5C4048, 0xA07458, 0xF0C080);
        void Ship(float x, float y, float k, uint hull, bool sail, int seed)
        {
            var h = Hue(hull);
            for (int xx = (int)(-46 * k); xx <= 46 * k; xx++) { float u = xx / (46 * k), rise = (u > 0 ? 9 * u * u : 5 * u * u) * k, deep = 17 * k * (1 - MathF.Pow(MathF.Abs(u), 5)); for (int yy = 0; yy < deep; yy++) harbour.Set((int)x + xx, (int)(y - 12 * k - rise) + yy, yy < 2.4f * k ? new Ramp(0x8C6C5C, 0xF0D8B0, 0xFFFFF0)[0.6f] : h[0.42f - u * 0.2f - yy / deep * 0.2f]); }
            foreach (var (mx, mh) in new[] { (-6f, 92f), (18f, 66f) })
            {
                Brush.Beam(harbour, V(x + mx * k, y - 14 * k), V(x + mx * k, y - mh * k), MathF.Max(1.4f, 2.4f * k), spar, 0.5f, -1, seed);
                foreach (float s in new[] { -34f, 38f }) Props.Line(harbour, V(x + mx * k, y - mh * k), V(x + s * k, y - 18 * k), spar[0.3f], 1, 1);
                Brush.Beam(harbour, V(x + (mx - 22) * k, y - 30 * k), V(x + mx * k, y - 26 * k), 2 * k, spar, 0.4f, -1, 4);
                if (sail) for (int yy = 0; yy < 9 * k; yy++) for (int xx = (int)(-22 * k); xx < 0; xx++) harbour.Set((int)(x + mx * k) + xx, (int)(y - 32 * k + xx * -0.18f + yy + MathF.Sin(xx / (3 * k)) * k), new Ramp(0x8C6C80, 0xE0B8A0, 0xFFF0D4)[0.5f + MathF.Sin(xx / (3 * k)) * 0.2f]);
            }
            for (int yy = 0; yy < 14 * k; yy++) for (int xx = 0; xx < 17 * k; xx++) harbour.Set((int)(x - 30 * k) + xx, (int)(y - 27 * k) + yy, yy < 2 * k ? h[0.7f] : xx > 4 * k && xx < 10 * k && yy > 4 * k && yy < 9 * k ? Build.Lit : new Ramp(0x7C6470, 0xE0C8B0, 0xFFFAE8)[0.62f - xx / (40 * k)]);
        }
        foreach (var (x, y, k, c, s) in new[] { (0.44f, 9f, 0.55f, 0x3C6C8Cu, 1), (0.56f, 11f, 0.62f, 0xA04840u, 2), (0.10f, 16f, 0.8f, 0x487C64u, 3), (0.70f, 20f, 0.95f, 0x3C5C98u, 4), (0.24f, 32f, 1.2f, 0xB8503Cu, 5), (0.90f, 34f, 1.25f, 0x3C7C80u, 6) }) Ship(e.X(x), hz + y * U, k * U, c, s % 2 == 1, s);
        var water = e.Sheet(0.09f);
        Brush.Water(water, new[] { sky, coast, harbour }, hz, H, new Ramp(0xE0A8A4, 0x9484A8, 0x54688C, 0x344C74, 0x243C5C), 5, 0.9f, 0.62f, null, 0.86f);
        Road(e, water, hz, sun, new Ramp(0xFFB08C, 0xFFD8A4, 0xFFFFE0), 12, 70, 0xFFF4C8, 20, 0.4f);
        e.Sheets.Remove(harbour); e.Sheets.Add(harbour);
        e.Stir(new Birds(e, 11, e.X(0.55f), e.Y(0.22f), 170 * U, 0x4C5474));

        // The quay: wet stone, tables of ice, crates and barrels, and everybody shouting.
        var quay = e.Sheet(0.45f);
        const float g = -1.55f;
        var sp = new Space(e, e.X(0.52f), hz, 400 * U) { Sky = 0.26f, Up = 0.12f, Corners = 0.16f, CornerReach = 0.8f, Air = 0xD0A8A4, Far = 60 };
        sp.Sun(new V3(-0.55f, 0.36f, 0.62f), 0.36f, 0xFFCC90);
        var slab = new Ramp(0x2C2438, 0x544458, 0x8C6C70, 0xD4A08C, 0xFFDCB4);
        sp.Box(-16, g - 0.7f, 2.4f, 16, g, 9.4f, Stuff.Stones(slab, 0.5f, 0.8f, 3, 0.04f, 0.2f));
        var wood = new Ramp(0x241820, 0x543830, 0x906044, 0xD09868, 0xFFD8A0);
        foreach (float x in new[] { -6.5f, -2.2f, 2.4f, 6.4f }) { sp.Drum(x, 9.1f, 0.17f, g, g + 0.62f, Stuff.Plain(Build.Iron, 0.14f)); sp.Drum(x, 9.1f, 0.24f, g + 0.62f, g + 0.74f, Stuff.Plain(Build.Iron, 0.2f)); }
        var ice = new Ramp(0x6C88AC, 0xA8C4D8, 0xE4F0F4, 0xFFFFFF);
        void Table(float x0, float x1, float z, uint stripe)
        {
            foreach (float px in new[] { x0, x1 }) foreach (float pz in new[] { z, z + 1.6f }) sp.Box(px - 0.05f, g, pz - 0.05f, px + 0.05f, g + (pz > z ? 2.7f : 2.2f), pz + 0.05f, Stuff.Plain(wood, 0.1f));
            sp.Box(x0, g + 0.6f, z + 0.1f, x1, g + 0.84f, z + 1.3f, Stuff.Boards(wood, 0.2f, true, 5, 0.12f));
            sp.Pane(new(x0 + 0.06f, g + 0.86f, z + 0.14f), new(x1 - x0 - 0.12f, 0, 0), new(0, 0.16f, 1.1f), Stuff.Plain(ice, 0.1f, 0.2f, 3));
            var cloth = Hue(stripe);
            Mat Cloth(Spot s) => new((int)MathF.Floor(s.U / 0.34f) % 2 == 0 ? cloth : new Ramp(0x7C6470, 0xD0B09C, 0xFFE8C8, 0xFFFCEC), 0.12f + (N.F(s.U * 3, s.V * 3, 4, 2) - 0.5f) * 0.14f);
            sp.Pane(new(x0 - 0.25f, g + 2.14f, z - 0.4f), new(x1 - x0 + 0.5f, 0, 0), new(0, 0.6f, 2.2f), s => Cloth(s));
            sp.Pane(new(x0 - 0.25f, g + 1.88f, z - 0.4f), new(x1 - x0 + 0.5f, 0, 0), new(0, 0.27f, 0), s => Cloth(s) with { T = 0.02f });
        }
        Table(-5.9f, -3.2f, 6.2f, 0x3C74A8); Table(2.7f, 5.6f, 6.4f, 0xD04C40);
        foreach (var (x, z, c) in new[] { (-2.7f, 5.3f, 0), (-2.65f, 5.95f, 1), (5.6f, 5.4f, 0), (1.75f, 7.3f, 1), (-6.6f, 5.4f, 1) }) sp.Box(x, g, z, x + 0.62f, g + 0.36f, z + 0.5f, Stuff.Boards(wood, 0.12f, true, 11 + c, 0.12f));
        sp.Drum(6.7f, 6.4f, 0.36f, g, g + 0.92f, Stuff.Boards(wood, 0.12f, false, 7, 0.1f)); sp.Drum(-7.2f, 6.4f, 0.36f, g, g + 0.92f, Stuff.Boards(wood, 0.12f, false, 8, 0.1f));
        sp.Paint(quay);
        // Fish of every colour on the ice.
        void Fish(Sheet s, float x, float y, float l, uint c, bool left)
        {
            var r = Hue(c);
            for (int xx = (int)-l; xx <= l; xx++) { float u = xx / l, h = u > 0.62f ? l * (0.10f + (u - 0.62f) * 0.75f) : l * 0.30f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((u + 0.2f) / 0.84f, 2))); for (int yy = (int)-h; yy <= h; yy++) s.Set((int)x + (left ? xx : -xx), (int)y + yy, u is > -0.76f and < -0.62f && yy is <= 0 and > -2 ? Tone.Rgb(0x101420) : r[0.62f - yy / (h + 1) * -0.24f - (yy > 0 ? -0.2f : 0.14f)]); }
        }
        foreach (var (x0, x1, z) in new[] { (-5.8f, -3.3f, 6.34f), (2.8f, 5.5f, 6.54f) })
            for (int row = 0; row < 3; row++) for (float x = x0 + 0.2f + row * 0.1f; x < x1 - 0.1f; x += 0.40f) { var p = sp.At(x, g + 0.90f + row * 0.055f, z + row * 0.34f); Fish(quay, p.X, p.Y, sp.Scale(z) * 0.17f, new uint[] { 0x7C9CB8, 0xF08C6C, 0xA8B8C0, 0x5C8CA0, 0xF0C060 }[(int)(N.H((int)(x * 9), row, 5) * 4.99f)], row % 2 == 0); }
        foreach (var (x, z) in new[] { (-2.4f, 5.4f), (5.9f, 5.5f), (-6.3f, 5.5f) }) for (int i = 0; i < 5; i++) { var p = sp.At(x + (i - 2) * 0.11f, g + 0.38f + 0.03f * (i % 2), z); Fish(quay, p.X, p.Y, sp.Scale(z) * 0.13f, i % 2 == 0 ? 0xA8C0D0u : 0xF0A080u, i % 2 == 0); }
        const uint air = 0xB890A0;
        foreach (var (x, z, s, left) in new[] { (-4.4f, 8.0f, 11, false), (4.1f, 8.2f, 14, true), (-1.2f, 8.3f, 17, true), (6.9f, 7.6f, 20, true), (1.7f, 8.6f, 23, false), (-7.4f, 7.6f, 26, false) }) Person(e, sp, quay, x, g, z, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)(1 + s % 2)), toSun, 0.46f, left, air, 0.10f, f => f.Side(wave: s == 11, carry: s is 17 or 20, what: 0x8CA8B8));
        if (e.Friend is { } friend) Person(e, sp, quay, 0.62f, g, 6.0f, friend, toSun, 0.50f, true, air, 0.03f, f => f.Side(carry: true, what: 0xF08C6C));
        Person(e, sp, quay, -0.34f, g, 5.9f, e.Look, toSun, 0.50f, false, air, 0.03f, f => f.Side());
        e.Stir(new Glitter(e, Enumerable.Range(0, 40).Select(i => { var p = sp.At(i % 2 == 0 ? -5.7f + 2.4f * R() : 2.9f + 2.5f * R(), g + 0.95f, 6.7f); return (p.X, p.Y - 6 * U * R()); }), 0xFFFFFF, 0.9f, 1.2f, 1, 4));

        var front = e.Sheet(1);
        var dark = new Ramp(0x0E0C1C, 0x241C30, 0x483444, 0x846058, 0xE0A880);
        Brush.Planks(front, -4, (int)e.Y(0.86f), (int)e.X(0.13f), H, dark, (_, _) => 0.44f, 4, 13 * U, false);
        for (int i = 0; i < 9; i++) Fish(front, e.X(0.01f + 0.013f * i), e.Y(0.855f) - (i % 3) * 5 * U, 17 * U, i % 2 == 0 ? 0x8CA8C0u : 0xE88868u, i % 2 == 0);
        // Nets hung up to dry.
        for (float a = 0; a < 1; a += 0.0016f)
        {
            float x = e.X(0.80f + 0.24f * a), sag = e.Y(0.60f) + 60 * U * MathF.Sin(a * MathF.PI) * 0.6f;
            for (float q = 0; q < 1; q += 0.007f) { float y = sag + q * (H - sag); float u = a * 24 + q * 13, v = a * 24 - q * 13; if (MathF.Abs(u - MathF.Round(u)) < 0.05f || MathF.Abs(v - MathF.Round(v)) < 0.05f) front.Lay((int)x, (int)y, dark[0.6f], 0.85f); }
            for (int t = 0; t < 3; t++) front.Set((int)x, (int)sag + t, dark[0.7f]);
        }
        Brush.Beam(front, V(e.X(0.80f), H), V(e.X(0.80f), e.Y(0.52f)), 9 * U, dark, 0.5f, -1, 3);
        for (int i = 0; i < 6; i++) Brush.Rose(front, e.X(0.82f + 0.035f * i), e.Y(0.60f) + 36 * U * MathF.Sin((0.09f + 0.146f * i) * MathF.PI), 5.4f * U, Hue(i % 2 == 0 ? 0xE0743Cu : 0xE8D8B0u), toSun, rng, 0.5f);
        Brush.Sink(front, e.Y(0.90f), H, 0x0E0C1C, 0.4f);
    }

    // ───────────────────────── Noodles in the rain ─────────────────────────

    static void NoodleLane(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.52f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x0C1030, 0x1A1C48, 0x34305C, 0x5C4468), 5, 0.06f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0x34304C));
        Brush.Overcast(sky, hz, new Ramp(0x0C1030, 0x1C2048, 0x3C3460, 0x6C4C70), 7, 1, 0.5f, 0.1f);

        var lane = e.Sheet(0.35f);
        const float g = -1.6f;
        var sp = new Space(e, e.X(0.5f), hz, 380 * U) { Sky = 0.13f, Up = 0.08f, Corners = 0.16f, CornerReach = 0.8f, Air = 0x54406C, Far = 46 };
        var plank = new Ramp(0x100C1C, 0x2C1C28, 0x5C3830, 0xA0683C, 0xF0B060, 0xFFE8A8);
        var plaster = new Ramp(0x181830, 0x343450, 0x646070, 0xAC9C90, 0xF4DCB0);
        var tile = new Ramp(0x0C1024, 0x1C2840, 0x3C4C60, 0x7C8890);
        sp.Pane(new(-9, g, 1.6f), new(18, 0, 0), new(0, 0, 44), Stuff.Stones(new Ramp(0x10122C, 0x24284C, 0x444868, 0x8C7C80, 0xF0C088), 0.44f, 0.6f, 3, -0.04f, 0.2f));
        // Shops shoulder to shoulder: open fronts below, paper windows above, eaves nearly touching.
        var paper = new Ramp(0x8C4C24, 0xE09848, 0xFFD080, 0xFFF4C8);
        var signs = new uint[] { 0xD83C30, 0x3C70B0, 0xE8A028, 0x2C8C6C, 0xB04088 };
        int n = 0;
        foreach (int q in new[] { -1, 1 })
            for (float z = 3.2f; z < 38; z += 4.2f + (n % 3) * 0.5f, n++)
            {
                float x = q * (3.0f + 0.25f * (n % 2)), far = q * 9f, z1 = z + 4.1f, up = g + 2.75f, top = g + 5.4f + (n % 3) * 0.6f;
                int k = n;
                float z0 = z;
                float x0 = MathF.Min(x, far), x1 = MathF.Max(x, far);
                sp.Box(x0, g, z, x1, top, z1, s =>
                {
                    if (MathF.Abs(s.N.X) < 0.5f) return new Mat(plaster, 0);
                    float u = s.P.Z - z0, v = s.P.Y - g;
                    if (v < 2.7f)
                    {
                        if (u < 0.14f || u > 3.96f || v > 2.5f) return new Mat(plank, 0.06f);
                        if (v < 0.95f) return new Mat(plank, 0.10f + ((u / 0.2f) % 1 < 0.1f ? -0.12f : 0));
                        // Looking in: shelves and bowls in warm light.
                        float shelf = (v - 0.95f) % 0.5f;
                        if (shelf < 0.05f) return new Mat(plank, 0.3f, 0.6f);
                        if (shelf < 0.26f && N.H((int)(u / 0.17f), (int)(v / 0.5f), k) < 0.6f) return new Mat(Hue(signs[(int)(N.H((int)(u / 0.17f), (int)(v / 0.5f), k + 3) * 4.9f)]), 0.6f, 0.8f);
                        return new Mat(paper, 0.44f + 0.16f * MathF.Sin(u * 1.5f) - (v - 1.6f) * 0.10f, 1);
                    }
                    float wv = v - 2.9f, wu = u % 1.35f;
                    if (wv is > 0.55f and < 1.75f && wu > 0.2f) return (wu / 0.23f) % 1 < 0.13f || (wv / 0.3f) % 1 < 0.1f ? new Mat(plank, 0.1f) : N.H((int)(u / 1.35f), k, 6) < 0.62f ? new Mat(paper, 0.52f + (N.V(u * 3, wv * 3, k) - 0.5f) * 0.2f, 1) : new Mat(plaster, 0.1f);
                    if (wu < 0.12f || wv < 0.12f) return new Mat(plank, 0.02f);
                    return new Mat(plaster, 0.02f + (N.F(s.U * 2, s.V * 2, k, 3) - 0.5f) * 0.2f);
                });
                // A little roof over the shop, and the big one over it all.
                sp.Pane(new(x - q * 0.95f, up - 0.28f, z - 0.1f), new(0, 0, 4.3f), new(q * 1.0f, 0.5f, 0), Stuff.Shingles(tile, 0.2f, 0.24f, k, 0.10f));
                sp.Pane(new(x - q * 0.8f, top - 0.3f, z - 0.2f), new(0, 0, 4.5f), new(q * 3.4f, 1.9f, 0), Stuff.Shingles(tile, 0.24f, 0.28f, k + 9, 0.08f));
                // The curtain over the door, in strips.
                var c = Hue(signs[k % 5]);
                sp.Pane(new(x - q * 0.5f, up - 0.86f, z + 0.5f), new(0, 0, 3.1f), new(0, 0.62f, 0), s => (s.U / 0.62f) % 1 < 0.07f ? null : new Mat(MathF.Pow((s.U / 0.62f) % 1 - 0.53f, 2) + MathF.Pow((s.V - 0.32f) * 1.5f, 2) < 0.05f ? new Ramp(0xC0A898, 0xFFF4E0) : c, 0.24f + MathF.Sin(s.U * 11) * 0.05f, 0.35f));
                sp.Lamp(x - q * 0.7f, g + 1.9f, z + 2, 5.2f, 0.50f, 0xFFA850, false);
            }
        sp.Paint(lane);
        // Rows of red lanterns under the eaves, and across the lane.
        var red = new Ramp(0x7C1418, 0xD8302C, 0xFF6C40, 0xFFC878, 0xFFF4C0);
        var glow = new List<(float, float, float)>();
        void Red(float x, float y, float z, float size)
        {
            var p = sp.At(x, y, z);
            float r = sp.Scale(z) * size;
            if (r < 1.2f) return;
            for (int yy = (int)(-r * 1.2f); yy <= r * 1.2f; yy++) for (int xx = (int)-r; xx <= r; xx++)
            {
                float d = xx * xx / (r * r) + yy * yy / (r * r * 1.44f);
                if (d > 1) continue;
                lane.Set((int)p.X + xx, (int)p.Y + yy, MathF.Abs(yy) > r * 1.02f ? Build.Iron[0.3f] : red[0.80f - d * 0.46f + (MathF.Abs(MathF.Sin(yy / r * 7)) < 0.2f ? -0.1f : 0)]);
            }
            for (int yy = 0; yy < r * 0.8f; yy++) lane.Set((int)p.X, (int)(p.Y + r * 1.2f) + yy, red[0.4f]);
            glow.Add((p.X, p.Y, r * 3.4f));
        }
        foreach (int q in new[] { -1, 1 }) for (float z = 34; z > 3.4f; z -= 1.45f) Red(q * 2.05f, g + 2.12f, z, 0.17f);
        foreach (float z in new[] { 24f, 16f, 10.5f, 7f }) for (int i = 0; i < 6; i++) { float t = (i + 0.5f) / 6; Red(-2.6f + 5.2f * t, g + 4.5f - 1.2f * 4 * t * (1 - t) * 0.6f, z, 0.21f); }
        e.Stir(new Flicker(glow, 0xFF6C38, 0.16f, 0.16f, 1.6f));
        // The cook at the counter, steam, and guests with their umbrellas.
        var warm = V(0.8f, -0.3f);
        const uint air = 0x34284C;
        void Brolly(float x, float z, uint c)
        {
            var p = sp.At(x, g + 1.95f, z);
            float r = sp.Scale(z) * 0.62f;
            Brush.Beam(lane, p + V(0, r * 0.2f), p + V(0, r * 1.5f), MathF.Max(1, r * 0.05f), plank, 0.6f, 1, 3);
            Dome(lane, p.X, p.Y + r * 0.1f, r, r * 0.52f, Hue(c), V(0.2f, -0.7f), 0.44f, 9);
        }
        foreach (var (x, z, s, left, c) in new[] { (1.0f, 17f, 5, true, 0xE0C060u), (-0.9f, 13.5f, 8, false, 0xC84848u), (0.2f, 23f, 12, true, 0x5C80C0u), (1.6f, 10.4f, 16, false, 0x4C9C80u) }) { Person(e, sp, lane, x, g, z, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)1), warm, 0.44f, left, air, 0.2f, f => f.Side()); Brolly(x, z, c); }
        Person(e, sp, lane, -2.75f, g, 7.1f, VillagerDb.SeededLook(31, false, (LifeStage)2), warm, 0.54f, false, air, 0.02f, f => f.Side(wave: true));
        if (e.Friend is { } friend) Person(e, sp, lane, 0.16f, g, 5.9f, friend, V(-0.8f, -0.3f), 0.50f, true, air, 0.04f, f => f.Side(carry: true, what: 0xF0E0C0));
        Person(e, sp, lane, -0.76f, g, 5.8f, e.Look, V(-0.8f, -0.3f), 0.50f, false, air, 0.04f, f => f.Side(carry: true, what: 0xF0E0C0));
        Brolly(-0.30f, 5.7f, 0xE8A83C);
        foreach (var (x, z) in new[] { (-2.3f, 6.4f), (2.4f, 8.8f), (-2.4f, 11.6f) }) { var p = sp.At(x, g + 1.05f, z); e.Stir(new Smoke(e, p.X, p.Y, 0xF8E0C8, 74, 8, 3, 13, 0.24f)); }

        // The wet stones have it all once more.
        var before = new V3[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) before[y * W + x] = lane.Has(x, y) ? lane.Get(x, y) : sky.Get(x, y);
        lane.Over(0, (int)hz, W, H, (x, y, was) =>
        {
            float z = sp.Z(x, y);
            if (z > 60 || MathF.Abs(sp.At(0, g, z).Y - y) > 1.6f) return was;
            float foot = y, up = 2 * hz - y - (sp.At(0, g, z).Y - hz) * 0.04f, q = N.F(x / (9 * U), y / (2.4f * U), 5, 3) - 0.5f;
            int sx = Math.Clamp((int)(x + q * 9 * U), 0, W - 1), sy = Math.Clamp((int)(foot - (foot - hz) * 1.62f + q * 26 * U), 0, H - 1);
            var m = before[sy * W + sx];
            float wet = 0.34f + 0.42f * N.Smooth(0.40f, 0.62f, N.F(x / (50 * U), y / (9 * U), 9, 3));
            return was * (1 - wet * 0.5f) + m * wet * 0.86f;
        });
        e.Stir(new Rain(e, 150, 0.05f, 0xC8B8D8, 430, 12, 0.34f));
        e.Stir(new Splash(e, Enumerable.Range(0, 70).Select(_ => { float z = 3.2f + 14 * R() * R(); var p = sp.At((R() - 0.5f) * 5, g, z); return (p.X, p.Y); }), 34, 0xF0D8D0));

        var front = e.Sheet(1);
        var dark = new Ramp(0x06081A, 0x101228, 0x241E38, 0x54384C, 0xD87848);
        Brush.Beam(front, V(e.X(0.028f), H), V(e.X(0.028f), 0), 26 * U, dark, 0.40f, 1, 3);
        for (int x = 0; x < W; x++) { float u = (float)x / W; int y1 = (int)((16 + 22 * MathF.Pow(MathF.Abs(u - 0.5f) * 2, 2)) * U); for (int y = 0; y < y1; y++) front.Set(x, y, y > y1 - 3 * U ? dark[0.62f] : (x % (int)(17 * U)) < 5 * U ? dark[0.36f] : dark[0.2f]); }
        foreach (var (x, y, r) in new[] { (0.105f, 0.215f, 25f), (0.915f, 0.195f, 22f), (0.215f, 0.13f, 15f) })
        {
            float cx = e.X(x), cy = e.Y(y), rr = r * U;
            for (int k = 0; k < cy - rr; k++) front.Set((int)cx, k, dark[0.5f]);
            for (int yy = (int)(-rr * 1.25f); yy <= rr * 1.25f; yy++) for (int xx = (int)-rr; xx <= rr; xx++) { float d = xx * xx / (rr * rr) + yy * yy / (rr * rr * 1.56f); if (d < 1) front.Set((int)cx + xx, (int)cy + yy, MathF.Abs(yy) > rr * 1.06f ? dark[0.4f] : red[0.70f - d * 0.44f + (MathF.Abs(MathF.Sin(yy / rr * 8)) < 0.2f ? -0.12f : 0)]); }
            for (int yy = 0; yy < rr * 0.9f; yy++) for (int xx = -2; xx <= 2; xx += 2) front.Set((int)cx + xx, (int)(cy + rr * 1.25f) + yy, red[0.36f]);
            e.Stir(new Flicker(new[] { (cx, cy, rr * 3) }, 0xFF6C38, 0.18f, 0.16f, 1.6f));
        }
        Brush.Sink(front, e.Y(0.94f), H, 0x080A1C, 0.4f);
    }

    // ───────────────────────── The cheese cellar ─────────────────────────

    static void CheeseCellar(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var room = e.Sheet(0.3f);
        const float g = -1.5f, side = 2.75f, spring = 0.35f;
        var sp = new Space(e, e.X(0.5f), e.Y(0.47f), 345 * U) { Sky = 0.07f, Up = 0.03f, Corners = 0.18f, CornerReach = 0.7f, Air = 0x241820, Far = 30 };
        var brick = new Ramp(0x140C14, 0x3C2420, 0x784830, 0xB87C4C, 0xF0BC78, 0xFFE8B0);
        var flag = new Ramp(0x14101A, 0x382C30, 0x6C5648, 0xAC8C68, 0xE8CC94);
        var wood = new Ramp(0x140C0C, 0x3C2416, 0x744A28, 0xB48048, 0xF0C47C);
        sp.Pane(new(-side, g, 1.4f), new(side * 2, 0, 0), new(0, 0, 19), Stuff.Stones(flag, 0.5f, 0.6f, 3, 0.02f, 0.26f));
        // The vault: a barrel of brick, with ribs.
        const int arcs = 14;
        for (int i = 0; i < arcs; i++)
        {
            float a0 = MathF.PI * i / arcs, a1 = MathF.PI * (i + 1) / arcs;
            var p0 = V(-MathF.Cos(a0) * side, spring + MathF.Sin(a0) * 1.75f);
            var p1 = V(-MathF.Cos(a1) * side, spring + MathF.Sin(a1) * 1.75f);
            int k = i;
            sp.Pane(new(p0.X, p0.Y, 1.4f), new(0, 0, 19), new(p1.X - p0.X, p1.Y - p0.Y, 0), s =>
            {
                bool rib = s.U % 3.1f < 0.42f;
                float bu = s.U / 0.30f + (k % 2) * 0.5f, f = bu - MathF.Floor(bu);
                return new Mat(rib ? flag : brick, (rib ? 0.14f : 0.02f) + (f < 0.08f && !rib ? -0.14f : 0) + (N.H((int)MathF.Floor(bu), k, 5) - 0.5f) * 0.16f);
            });
        }
        foreach (int q in new[] { -1, 1 }) sp.Box(q < 0 ? -side - 0.2f : side, g, 1.4f, q < 0 ? -side : side + 0.2f, spring, 20.4f, Stuff.Stones(brick, 0.14f, 0.3f, 7 + q, 0.02f, 0.2f));
        sp.Box(-side, g, 20.4f, side, 2.3f, 20.6f, Stuff.Stones(brick, 0.14f, 0.3f, 9, 0.02f, 0.2f).But(s => MathF.Abs(s.P.X) < 0.75f && s.P.Y < 0.5f, Stuff.Boards(wood, 0.2f, false, 5, 0.2f)));
        // Shelves all the way down, and wheel beside wheel on them.
        var rinds = new[] { new Ramp(0x5C3410, 0xA86C20, 0xE8AC40, 0xFFDC80, 0xFFF8C8), new Ramp(0x4C2010, 0x984818, 0xD87C30, 0xFFB860, 0xFFE8B0), new Ramp(0x54483C, 0x988870, 0xD8CCA8, 0xFFFAE0), new Ramp(0x44280C, 0x8C5C20, 0xCC9440, 0xF8CC74) };
        for (int q = -1; q <= 1; q += 2)
        {
            float xa = q * (side - 0.02f), xb = q * 1.62f, x0 = MathF.Min(xa, xb), x1 = MathF.Max(xa, xb);
            for (int row = 0; row < 4; row++) sp.Box(x0, g + 0.16f + row * 0.56f, 2.6f, x1, g + 0.22f + row * 0.56f, 20, Stuff.Boards(wood, 0.3f, true, row + 3, 0.16f), row > 0);
            for (float z = 2.6f; z < 20; z += 2.9f) sp.Box(q < 0 ? xb - 0.08f : xb, g, z, q < 0 ? xb : xb + 0.08f, g + 2.35f, z + 0.1f, Stuff.Plain(wood, 0.14f));
            for (int row = 0; row < 4; row++)
                for (float z = 3.05f; z < 17; z += 0.82f)
                {
                    int k = (int)(z * 7) + row * 31 + q;
                    var r = rinds[(int)(N.H(k, 1, 3) * 3.99f)];
                    float rr = 0.33f, hh = 0.13f + 0.12f * N.H(k, 2, 3), y = g + 0.22f + row * 0.56f;
                    if (N.H(k, 4, 3) < 0.08f) continue;
                    for (int pile = 0; pile < (hh < 0.18f ? 2 : 1); pile++) sp.Drum(q * 2.12f, z, rr, y + pile * hh, y + (pile + 1) * hh - 0.012f, Stuff.Plain(r, 0.08f, 0.14f, k), -1, z < 9);
                }
        }
        // The table in the middle, with one cut open on it, bread, and a candle.
        sp.Box(-0.72f, g + 0.80f, 5.1f, 0.92f, g + 0.88f, 6.1f, Stuff.Boards(wood, 0.22f, true, 15, 0.2f));
        foreach (float x in new[] { -0.66f, 0.80f }) foreach (float z in new[] { 5.16f, 5.98f }) sp.Box(x, g, z, x + 0.09f, g + 0.80f, z + 0.09f, Stuff.Plain(wood, 0.12f));
        sp.Drum(0.40f, 5.6f, 0.30f, g + 0.88f, g + 1.08f, s => s.N.Y > 0.5f || s.U > 9 ? new Mat(new Ramp(0xA87C28, 0xF0C850, 0xFFF0A0), 0.26f - (N.H((int)(s.U * 16), (int)(s.V * 16), 4) < 0.16f ? 0.3f : 0)) : new Mat(rinds[1], 0.1f));
        sp.Lamp(-0.10f, g + 1.5f, 5.4f, 7.0f, 0.72f, 0xFFB45C, true);
        foreach (float z in new[] { 9.4f, 14.6f }) sp.Lamp(0, 1.15f, z, 7.5f, 0.62f, 0xFFA850, z < 10);
        sp.Lamp(-1.2f, 0.9f, 2.6f, 4.0f, 0.26f, 0xFFB060, false);
        sp.Paint(room);
        foreach (float z in new[] { 14.6f, 9.4f }) HangLantern(e, sp, room, 0, 1.15f, z, 0.34f, 0.8f);
        var flame = sp.At(-0.10f, g + 1.12f, 5.6f);
        float m = sp.Scale(5.6f);
        for (int y = 0; y < m * 0.22f; y++) for (int x = (int)(-m * 0.028f); x <= m * 0.028f; x++) room.Set((int)flame.X + x, (int)flame.Y + (int)(m * 0.02f) + y, Tone.Rgb(0xF8ECC8) * (1 - x / m * 6));
        for (int y = 0; y < m * 0.10f; y++) { float half = m * 0.022f * MathF.Sin(y / (m * 0.10f) * 3); for (int x = (int)-half; x <= half; x++) room.Set((int)flame.X + x, (int)flame.Y - y, Tone.Rgb(y < m * 0.05f ? 0xFFF8C0u : 0xFFC050)); }
        e.Stir(new Flicker(new[] { (flame.X, flame.Y, 18 * U), (flame.X, flame.Y, 90 * U) }, 0xFFA848, 0.24f, 0.3f, 4));
        // A loaf, a knife, a bunch of grapes.
        var loaf = sp.At(-0.42f, g + 0.88f, 5.5f);
        Dome(room, loaf.X, loaf.Y, m * 0.20f, m * 0.13f, new Ramp(0x4C2410, 0xA85C24, 0xE8A04C, 0xFFDC98), V(0.6f, -0.6f), 0.5f, 5);
        for (int i = 0; i < 14; i++) Brush.Rose(room, loaf.X + m * (0.98f + 0.13f * R()), loaf.Y - m * 0.08f * R(), m * 0.030f, Hue(0x7C3C8C), V(-0.6f, -0.6f), rng, 0.5f);
        const uint air = 0x1C1018;
        if (e.Friend is { } friend) Person(e, sp, room, 1.32f, g, 5.2f, friend, V(-0.8f, -0.2f), 0.50f, true, air, 0.04f, f => f.Side(carry: true, what: 0xFFD860));
        Person(e, sp, room, -1.05f, g, 5.2f, e.Look, V(0.8f, -0.2f), 0.50f, false, air, 0.04f, f => f.Side());
        Person(e, sp, room, 0.35f, g, 11.4f, VillagerDb.SeededLook(33, false, (LifeStage)2), V(-0.2f, -0.8f), 0.46f, true, air, 0.16f, f => f.Side(carry: true, what: 0xE8AC40));
        e.Stir(new Motes(e, 50, e.X(0.25f), e.Y(0.2f), e.X(0.75f), e.Y(0.8f), (_, _) => 0.7f, 0xFFD890));

        // Close by: the ends of two shelves, with great wheels on them.
        var front = e.Sheet(1);
        var dark = new Ramp(0x080608, 0x1C1210, 0x402814, 0x84582C, 0xE0A860);
        foreach (int q in new[] { -1, 1 })
        {
            float x0 = q < 0 ? -10 : e.X(0.865f), x1 = q < 0 ? e.X(0.135f) : W + 10;
            for (int row = 0; row < 3; row++)
            {
                float y = e.Y(0.40f + row * 0.29f);
                Brush.Planks(front, (int)x0, (int)y, (int)x1, (int)(y + 9 * U), dark, (x, _) => 0.44f + (q < 0 ? x - x0 : x1 - x) / (x1 - x0) * 0.18f, row, 9 * U, false);
                float cx = q < 0 ? e.X(0.045f) : e.X(0.955f), r = 44 * U, h = (28 + 10 * (row % 2)) * U;
                var c = rinds[(row + (q + 1)) % 4].Through(0x140C0C, 0.34f);
                for (int yy = 0; yy < h + r * 0.16f; yy++) for (int xx = (int)-r; xx <= r; xx++)
                {
                    float u = xx / r, lid = r * 0.16f * MathF.Sqrt(MathF.Max(0, 1 - u * u));
                    if (yy > h + lid) continue;
                    front.Set((int)cx + xx, (int)y - 1 - yy, yy > h - lid ? c[0.62f - u * q * 0.2f] : c[0.40f - u * q * 0.30f + (yy % (int)(9 * U) < 1 ? -0.06f : 0)]);
                }
            }
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x0C080C, 0.4f);
    }

    // ───────────────────────── The chocolate kitchen ─────────────────────────

    static void ChocolateKitchen(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var room = e.Sheet(0.3f);
        const float g = -1.5f, side = 3.5f, back = 8.2f, top = 1.75f;
        var sp = new Space(e, e.X(0.5f), e.Y(0.46f), 345 * U) { Sky = 0.20f, Up = 0.10f, Corners = 0.16f, CornerReach = 0.7f };
        var cream = new Ramp(0x4C3834, 0x907060, 0xD4B48C, 0xF8E4BC, 0xFFFCE8);
        var wood = new Ramp(0x1C0E0C, 0x4C2818, 0x8C5430, 0xCC9054, 0xFFD494);
        var mint = new Ramp(0x1C342C, 0x3C6450, 0x7CA47C, 0xC4DCA8, 0xF4F8D8);
        sp.Pane(new(-side, g, 1.4f), new(side * 2, 0, 0), new(0, 0, back - 1.4f), s =>
        {
            int a = (int)MathF.Floor(s.U / 0.5f), b = (int)MathF.Floor(s.V / 0.5f);
            float fu = s.U / 0.5f - a, fv = s.V / 0.5f - b;
            return fu < 0.04f || fv < 0.04f ? new Mat(wood, 0) : new Mat((a + b) % 2 == 0 ? cream : new Ramp(0x34181C, 0x743430, 0xB46450, 0xE8A07C), 0.02f + (N.H(a, b, 3) - 0.5f) * 0.1f);
        });
        // Tiles to shoulder height, plaster above, beams across.
        Func<Spot, Mat?> Tiles = s =>
        {
            if (s.P.Y > 0.25f) return s.P.Y < 0.36f ? new Mat(wood, 0.14f) : Stuff.Plaster(cream, 5, 0.04f)(s);
            float a = s.U / 0.19f, b = (s.P.Y - g) / 0.19f, fa = a - MathF.Floor(a), fb = b - MathF.Floor(b);
            if (fa < 0.07f || fb < 0.07f) return new Mat(cream, -0.12f);
            float r = MathF.Abs(fa - 0.53f) + MathF.Abs(fb - 0.53f);
            return new Mat(((int)a + (int)b) % 4 == 0 && r < 0.32f ? new Ramp(0x24507C, 0x4C88B4, 0xA8D0E0) : cream, 0.12f + (N.H((int)a, (int)b, 4) - 0.5f) * 0.12f);
        };
        sp.Box(-side - 0.2f, g, 1.4f, -side, top, back, Tiles); sp.Box(side, g, 1.4f, side + 0.2f, top, back, Tiles);
        const float wx0 = -0.72f, wx1 = 0.98f, wy0 = -0.15f, wy1 = 1.25f;
        sp.Box(-side, g, back, side, top, back + 0.2f, Tiles.But(s => s.P.X > wx0 && s.P.X < wx1 && s.P.Y > wy0 && s.P.Y < wy1));
        sp.Pane(new(-side, top, 1.4f), new(side * 2, 0, 0), new(0, 0, back - 1.4f), Stuff.Boards(wood, 0.3f, true, 3, 0.02f));
        for (float z = 2.6f; z < back; z += 1.9f) sp.Box(-side, top - 0.2f, z, side, top, z + 0.22f, Stuff.Plain(wood, 0.08f));
        // It snows outside.
        WindowIn(sp, wx0, wy0, wx1, wy1, back + 0.02f, s => new Mat(new Ramp(0x3C5484, 0x6C8CB8, 0xB0C8DC, 0xECF4F8), 0.30f + (1.2f - s.P.Y) * 0.22f + (N.F(s.P.X * 2.4f, s.P.Y * 3, 7, 3) - 0.5f) * 0.5f + (N.H((int)(s.P.X * 40), (int)(s.P.Y * 40), 9) > 0.93f ? 0.4f : 0), 0.9f), wood, 0.1f, 3, 2);
        // The range along the left wall, with copper pots; shelves of jars on the right.
        sp.Box(-side, g, 3.0f, -side + 0.95f, g + 0.92f, 7.2f, Stuff.Plain(Build.Iron, 0.06f).But(s => s.N.X > 0.5f && s.P.Y < g + 0.62f && s.P.Y > g + 0.2f && (s.P.Z - 3.0f) % 1.4f is > 0.35f and < 1.1f, s => new Mat(new Ramp(0x8C2C10, 0xF07824, 0xFFD070), 0.5f + (N.V(s.P.Z * 9, s.P.Y * 9, 3) - 0.5f) * 0.6f, 1)));
        sp.Box(-side, g + 0.92f, 2.95f, -side + 1.0f, g + 0.98f, 7.25f, Stuff.Plain(Build.Iron, 0.2f));
        var copper = new Ramp(0x3C140C, 0x8C3C1C, 0xD87C40, 0xFFBC78, 0xFFF0CC);
        var choc = new Ramp(0x1C0C08, 0x44200F, 0x7C4420, 0xB87840, 0xE8B884);
        foreach (var (z, r) in new[] { (3.9f, 0.27f), (5.0f, 0.32f), (6.2f, 0.28f) }) { sp.Drum(-side + 0.52f, z, r, g + 0.98f, g + 1.36f, s => s.N.Y > 0.5f && s.U * s.U + s.V * s.V < r * r * 0.86f ? new Mat(choc, 0.22f + (N.V(s.U * 6, s.V * 6, 3) - 0.5f) * 0.3f) : new Mat(copper, 0.10f), r * 1.08f); }
        for (int row = 0; row < 3; row++)
        {
            float y = g + 1.15f + row * 0.56f;
            sp.Box(side - 0.42f, y, 3.2f, side, y + 0.05f, 7.4f, Stuff.Boards(wood, 0.2f, false, row, 0.14f));
            for (float z = 3.36f; z < 7.3f; z += 0.32f) { int k = (int)(z * 20) + row * 7; sp.Drum(side - 0.22f, z, 0.11f, y + 0.05f, y + 0.30f + 0.08f * N.H(k, 1, 3), Stuff.Plain(new[] { choc, Hue(0xE04C48), Hue(0xF0B840), mint, Hue(0xD878A0), cream }[(int)(N.H(k, 2, 3) * 5.99f)], 0.14f), -1, false); }
        }
        sp.Box(side - 0.9f, g, 3.0f, side, g + 0.9f, 7.4f, Stuff.Drawers(mint, 0.7f, 0.42f, 4, 0.08f));
        sp.Box(side - 0.95f, g + 0.9f, 2.95f, side, g + 0.97f, 7.45f, Stuff.Plain(cream, 0.2f));
        // The marble table, with a river of chocolate being spread on it.
        var marble = new Ramp(0x5C5C70, 0xA0A0AC, 0xE0DCD8, 0xFFFFF8);
        sp.Box(-1.55f, g + 0.80f, 4.5f, 1.75f, g + 0.92f, 6.0f, s =>
        {
            if (s.N.Y > 0.5f && MathF.Pow((s.P.X + 0.25f) / 0.95f, 2) + MathF.Pow((s.P.Z - 5.2f + 0.2f * MathF.Sin(s.P.X * 4)) / 0.45f, 2) < 1) return new Mat(choc, 0.24f + 0.22f * MathF.Sin(s.P.X * 14 + s.P.Z * 8) * 0.5f);
            return new Mat(marble, 0.12f + (N.R(s.U * 1.1f, s.V * 1.1f, 5, 3) > 0.86f ? -0.18f : 0));
        });
        foreach (float x in new[] { -1.45f, 1.55f }) foreach (float z in new[] { 4.6f, 5.8f }) sp.Box(x, g, z, x + 0.12f, g + 0.80f, z + 0.12f, Stuff.Plain(wood, 0.1f));
        sp.Lamp(-0.1f, 1.0f, 4.7f, 7.5f, 0.52f, 0xFFC880, true);
        sp.Lamp(-2.4f, g + 0.5f, 5, 3.2f, 0.44f, 0xFF8C40, false);
        sp.Lamp(0.1f, 0.7f, 7.4f, 5, 0.22f, 0xB8D0F0, false);
        sp.Paint(room);
        HangLantern(e, sp, room, -0.1f, 1.02f, 4.7f, 0.36f, 0.5f);
        e.Stir(new Drops(e, 46, sp.At(wx0, 0, back).X, sp.At(0, wy1, back).Y, sp.At(wx1, 0, back).X, sp.At(0, wy0, back).Y, 0xFFFFFF, (x, y) => sp.Z((int)x, (int)y) > back - 0.05f));
        // On the table: rows of pralines, a heap of strawberries, a stack of bars.
        float m = sp.Scale(4.8f);
        for (int row = 0; row < 3; row++) for (int i = 0; i < 6; i++) { var p = sp.At(0.82f + i * 0.145f, g + 0.93f, 4.72f + row * 0.32f); Dome(room, p.X, p.Y, m * 0.052f, m * 0.062f, (i + row) % 4 == 0 ? cream : (i + row) % 4 == 2 ? Hue(0xD85C70) : choc, V(-0.4f, -0.7f), 0.5f); }
        var berries = sp.At(-1.22f, g + 0.93f, 4.8f);
        for (int i = 0; i < 16; i++) Brush.Rose(room, berries.X + (R() - 0.5f) * m * 0.32f, berries.Y - m * 0.12f * R() * (1 - MathF.Abs(i % 8 - 4) / 8f), m * 0.036f, Hue(0xE83C38), V(0.3f, -0.7f), rng, 0.55f);
        // Pans and whisks hang from the beam.
        foreach (var (x, r) in new[] { (-2.0f, 0.17f), (-1.5f, 0.21f), (-1.0f, 0.15f), (1.2f, 0.19f), (1.7f, 0.15f), (2.15f, 0.2f) })
        {
            var p = sp.At(x, 0.98f, 6.4f);
            float q = sp.Scale(6.4f) * r;
            Brush.Beam(room, p - V(0, q * 3.2f), p - V(0, q * 0.8f), MathF.Max(1, q * 0.22f), copper, 0.5f, -1, 3);
            for (int yy = (int)-q; yy <= q; yy++) for (int xx = (int)-q; xx <= q; xx++) { float d = MathF.Sqrt(xx * xx + yy * yy) / q; if (d < 1) room.Set((int)p.X + xx, (int)p.Y + yy, copper[d > 0.84f ? 0.8f : 0.52f - (xx + yy) / q * 0.22f]); }
        }
        const uint air = 0x4C2C24;
        Person(e, sp, room, -2.15f, g, 5.4f, VillagerDb.SeededLook(41, true, (LifeStage)2), V(-0.7f, 0.1f), 0.52f, true, air, 0.04f, f => f.Side(wave: true));
        if (e.Friend is { } friend) Person(e, sp, room, 0.62f, g, 4.15f, friend, V(-0.3f, -0.7f), 0.54f, true, air, 0.02f, f => f.Side(carry: true, what: 0x5C2C14));
        Person(e, sp, room, -0.32f, g, 4.1f, e.Look, V(0.3f, -0.7f), 0.54f, false, air, 0.02f, f => f.Side());
        foreach (float z in new[] { 3.7f, 4.9f, 6.2f }) { var p = sp.At(-side + 0.52f, g + 1.45f, z); e.Stir(new Smoke(e, p.X, p.Y, 0xFFF0DC, 60, 6, 2, 10, 0.22f)); }
        e.Stir(new Flicker(new[] { (sp.At(-side + 0.96f, g + 0.4f, 4.5f).X, sp.At(-side + 0.96f, g + 0.4f, 4.5f).Y, 60 * U) }, 0xFF8030, 0.2f, 0.4f, 5));

        // Close by: a shelf with boxes in ribbons, and a tray.
        var front = e.Sheet(1);
        var dark = new Ramp(0x100808, 0x2C1610, 0x54301C, 0x946038, 0xF0B878);
        Brush.Planks(front, -4, (int)e.Y(0.90f), W + 4, H, dark, (x, _) => 0.42f - MathF.Abs((float)x / W - 0.5f) * 0.1f, 5, 12 * U, false);
        void Gift(float x, float w, float h, uint c, uint r)
        {
            var box = Hue(c);
            var rib = Hue(r);
            float foot = e.Y(0.905f);
            for (int yy = 0; yy < h * U; yy++) for (int xx = (int)(-w * U / 2); xx < w * U / 2; xx++) front.Set((int)e.X(x) + xx, (int)foot - yy, MathF.Abs(xx) < 3 * U ? rib[0.56f] : box[0.40f - xx / (w * U) * 0.2f + (yy > (h - 8) * U ? 0.16f : 0)]);
            foreach (int q in new[] { -1, 1 }) for (float t = 0; t < 1; t += 0.02f) for (int k = 0; k < 3 * U; k++) front.Set((int)(e.X(x) + q * MathF.Sin(t * 3.1f) * 11 * U), (int)(foot - h * U - MathF.Sin(t * 6.2f) * 5 * U - t * 6 * U) + k, rib[0.5f + t * 0.2f]);
        }
        Gift(0.055f, 54, 34, 0x7C3438, 0xF0D8A0); Gift(0.050f, 40, 62, 0x3C6454, 0xF0D8A0); Gift(0.150f, 40, 25, 0xE0C8A0, 0xC03C40); Gift(0.945f, 56, 40, 0x40507C, 0xF4E0B0); Gift(0.865f, 36, 24, 0xC05C70, 0xFFF0D8);
        for (int i = 0; i < 9; i++) Dome(front, e.X(0.70f) + (i % 5) * 15 * U + (i / 5) * 7 * U, e.Y(0.915f) - (i / 5) * 9 * U, 7.4f * U, 8.6f * U, i % 3 == 0 ? cream : choc, V(-0.3f, -0.7f), 0.46f);
        Brush.Sink(front, e.Y(0.94f), H, 0x100808, 0.4f);
    }

    // ───────────────────────── Above the roofs ─────────────────────────

    static void RoofCafe(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.50f);
        var sun = V(e.X(0.64f), hz - 26 * U);
        var toSun = V(0.35f, -0.55f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x283468, 0x504C8C, 0x90609C, 0xE47C8C, 0xFFA474, 0xFFD888), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.16f), 40, rng);
        Brush.Glow(sky, sun.X, sun.Y, 310 * U, 150 * U, 0xFFE090, 0.75f);
        Brush.Streaks(sky, e.Y(0.08f), e.Y(0.42f), new Ramp(0x54488C, 0xA8649C, 0xFF9080, 0xFFCC80), 29, 0.40f, 1, 200 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 17 * U, 0xFFFBD8, 0xFFD880, 80 * U, 0.8f);
        var far = e.Sheet(0.04f);
        Brush.Slope(far, Brush.Ridge(hz - 10 * U, 13 * U, 170 * U, 7), H, new Ramp(0x584878, 0x8C5C80, 0xD88880), (_, _) => 0.42f, rng, 3, 7, 0.14f);

        // The old town: roofs behind roofs, domes and towers, and lamps coming on.
        var stone = new Ramp(0x2C2444, 0x5C4458, 0xA47468, 0xF0B484, 0xFFE4B0);
        var tiles = new Ramp(0x2C1C38, 0x5C3044, 0xA04C48, 0xE08058, 0xFFC084);
        var copper = new Ramp(0x1C3044, 0x3C6068, 0x74A08C, 0xD0D0A0, 0xFFF0C0);
        for (int row = 0; row < 4; row++)
        {
            var town = e.Sheet(0.06f + row * 0.05f);
            float foot = hz + (12 + row * 27) * U, size = 15 + row * 8.5f, air = 0.5f - row * 0.14f;
            var w = stone.Through(0xE08C84, air);
            var t = tiles.Through(0xE08C84, air);
            if (row == 1)
            {
                // The cathedral, with its great dome.
                float cx = e.X(0.345f), by = foot - 20 * U;
                for (int y = 0; y < 40 * U; y++) for (int x = (int)(-34 * U); x < 34 * U; x++) town.Set((int)cx + x, (int)by - y, w[0.44f + x / (110 * U) + (MathF.Abs((x + 400 * U) % (11 * U) - 5 * U) < 2 * U && y is > 8 and < 26 ? -0.24f : 0)]);
                for (int y = 0; y < 13 * U; y++) for (int x = (int)(-24 * U); x < 24 * U; x++) town.Set((int)cx + x, (int)(by - 40 * U) - y, w[0.50f + x / (90 * U) + ((x + 400) % (int)(7 * U) < 2 * U ? -0.22f : 0)]);
                Dome(town, cx, by - 53 * U, 26 * U, 33 * U, copper.Through(0xE08C84, air * 0.7f), toSun, 0.48f, 9);
                for (int y = 0; y < 14 * U; y++) for (int x = (int)(-3.6f * U); x <= 3.6f * U; x++) town.Set((int)cx + x, (int)(by - 85 * U) - y, w[0.55f + x / (12 * U)]);
                Brush.Beam(town, V(cx, by - 98 * U), V(cx, by - 116 * U), 2 * U, copper, 0.7f, -1, 3);
                foreach (float q in new[] { -48f, 48f }) Build.Tower(town, cx + q * U, by, 14 * U, 66 * U, w, 0.46f, 0.6f, 5, true, t, 0.5f);
            }
            if (row == 0) foreach (var (x, h) in new[] { (0.08f, 44f), (0.52f, 52f), (0.80f, 60f), (0.93f, 40f) }) Build.Tower(town, e.X(x), foot, 9 * U, h * U, w, 0.46f, 0.6f, (int)(x * 99), true, t, 0.4f);
            if (row == 2) { Build.Tower(town, e.X(0.80f), foot + 8 * U, 21 * U, 118 * U, w, 0.44f, 0.6f, 77, true, t, 0.5f); Build.Tower(town, e.X(0.105f), foot + 4 * U, 15 * U, 74 * U, w, 0.44f, 0.6f, 78, true, copper, 0.5f); }
            for (float x = -10; x < W + 20; x += size * (0.72f + 0.3f * R()) * U)
            {
                float hh = foot - (6 + 13 * R()) * U * (0.7f + row * 0.2f), ww = size * (0.9f + 0.5f * R()) * U, tall = size * 0.42f * U, shade = 0.46f + (R() - 0.5f) * 0.2f;
                // One house: a wall in shade, windows, a slope of tiles to us.
                for (int y = 0; y < size * 1.6f * U; y++) for (int xx = 0; xx < ww; xx++) town.Set((int)x + xx, (int)hh + y, w[0.34f + xx / ww * 0.12f - y / (size * 6 * U)]);
                for (int y = 0; y < tall; y++) { float q = y / tall, ins = ww * 0.12f * (1 - q); for (int xx = (int)ins; xx < ww - ins; xx++) town.Set((int)x + xx, (int)(hh - tall) + y, t[shade + 0.26f * (1 - q) + ((xx + y) % 3 == 0 ? -0.05f : 0.02f) + (y < 1.5f ? 0.2f : 0)]); }
                for (int k = 0; k < 2 + row; k++) { float wx = x + ww * (0.16f + 0.26f * k); if (wx > x + ww * 0.86f) break; if (R() < 0.7f) for (int y = 0; y < size * 0.20f * U; y++) for (int xx = 0; xx < size * 0.12f * U; xx++) town.Set((int)wx + xx, (int)(hh + size * 0.16f * U) + y, R() < 0.92f ? Tone.Mix(Build.Lit, Build.Bright, 0.3f) : t[0.2f]); }
                if (R() < 0.35f) for (int y = 0; y < size * 0.36f * U; y++) for (int xx = 0; xx < size * 0.14f * U; xx++) town.Set((int)(x + ww * 0.7f) + xx, (int)(hh - tall * 1.3f) + y, t[0.40f]);
                if (row > 1 && R() < 0.10f) e.Stir(new Smoke(e, x + ww * 0.75f, hh - tall * 1.3f, 0xE8B0A8, 40, 16, 1.6f, 7, 0.2f));
            }
            Brush.Haze(town, foot - 6 * U, foot + 26 * U, 0xE8948C, 0.34f - row * 0.08f, row, 0.5f);
        }
        e.Stir(new Birds(e, 12, e.X(0.46f), e.Y(0.24f), 120 * U, 0x44305C));

        // The terrace: boards, two chairs at a small round table, vines on a frame, lamps.
        var deck = e.Sheet(0.5f);
        float edge = e.Y(0.815f);
        var board = new Ramp(0x1C1428, 0x44283C, 0x844C48, 0xCC8458, 0xFFD090);
        for (int y = (int)edge; y < H; y++) for (int x = 0; x < W; x++) { float d = (y - edge) / (H - edge), b = (x - e.X(0.5f)) / ((9 + 13 * d) * U) + 200, f = b - MathF.Floor(b); deck.Set(x, y, f < 0.07f ? board[0.14f] : board[0.44f - d * 0.12f + (N.H((int)b, 1, 3) - 0.5f) * 0.14f + (N.V(b * 3, y / (30 * U), 5) - 0.5f) * 0.14f + 0.22f * MathF.Exp(-MathF.Pow((x - e.X(0.5f)) / (110 * U), 2))]); }
        var iron = new Ramp(0x100C1C, 0x241C34, 0x4C3C50, 0x9C6C6C);
        for (int x = 0; x < W; x++) { for (int y = 0; y < 3.4f * U; y++) deck.Set(x, (int)(edge - 40 * U) + y, iron[0.7f]); for (int y = 0; y < 3 * U; y++) deck.Set(x, (int)(edge - 5 * U) + y, iron[0.5f]); if (x % (int)(12 * U) < 1.6f * U) for (int y = (int)(-40 * U); y < 0; y++) deck.Set(x, (int)edge + y, iron[0.6f]); }
        float tx = e.X(0.505f), ty = e.Y(0.885f);
        var white = new Ramp(0x54406C, 0xA47C90, 0xF0C8B4, 0xFFF4E0);
        // Behind the table the two of them, sitting; then the cloth over it.
        foreach (float q in new[] { -1f, 1f }) { Brush.Beam(deck, V(tx + q * 56 * U, ty + 3 * U), V(tx + q * 58 * U, ty - 48 * U), 3 * U, iron, 0.6f, -1, 3); for (int xx = 0; xx < 26 * U; xx++) for (int y = 0; y < 3 * U; y++) deck.Set((int)(tx + q * 44 * U - 13 * U) + xx, (int)(ty - 20 * U) + y, iron[0.7f]); Brush.Beam(deck, V(tx + q * 34 * U, ty - 18 * U), V(tx + q * 33 * U, ty + 4 * U), 2.6f * U, iron, 0.5f, -1, 3); }
        if (e.Friend is { } friend) new Figure(deck, friend, tx + 46 * U, ty - 21 * U, U * 1.42f, V(-0.7f, -0.2f), 0.52f, 0x5C3454, 0.08f, left: true).Sit(mug: true);
        new Figure(deck, e.Look, tx - 46 * U, ty - 21 * U, U * 1.42f, V(0.7f, -0.2f), 0.52f, 0x5C3454, 0.08f).Sit(mug: true);
        for (int y = 0; y < 30 * U; y++) for (int x = (int)(-25 * U); x <= 25 * U; x++) { float fold = MathF.Sin(x / (4 * U)) * 0.10f, hem = 22 * U + MathF.Sin(x / (5 * U)) * 3 * U; if (y < hem) deck.Set((int)tx + x, (int)(ty - 34 * U) + y, white[0.56f + fold - y / (80 * U) - MathF.Abs(x) / (120 * U)]); }
        for (int y = (int)(-6 * U); y <= 6 * U; y++) for (int x = (int)(-30 * U); x <= 30 * U; x++) if (x * x / (900 * U * U) + y * y / (34 * U * U) < 1) deck.Set((int)tx + x, (int)(ty - 35 * U) + y, white[0.78f - y / (40 * U)]);
        Brush.Beam(deck, V(tx, ty - 14 * U), V(tx, ty + 6 * U), 4 * U, iron, 0.5f, -1, 4);
        for (int y = 0; y < 10 * U; y++) for (int x = (int)(-1.6f * U); x <= 1.6f * U; x++) deck.Set((int)tx + x, (int)(ty - 46 * U) + y, Tone.Rgb(0xFFF4DC));
        for (int y = 0; y < 7 * U; y++) { float half = 1.7f * U * MathF.Sin(y / (7 * U) * 3); for (int x = (int)-half; x <= half; x++) deck.Set((int)tx + x, (int)(ty - 47 * U) - y, Tone.Rgb(y < 3 * U ? 0xFFFFD0u : 0xFFC050)); }
        foreach (var (x, c) in new[] { (-15f, 0xD88C48u), (14f, 0xC04848u) }) for (int y = (int)(-2.4f * U); y <= 2.4f * U; y++) for (int xx = (int)(-7 * U); xx <= 7 * U; xx++) { float d = xx * xx / (49 * U * U) + y * y / (5.8f * U * U); if (d < 1) deck.Set((int)(tx + x * U) + xx, (int)(ty - 36 * U) + y, d < 0.42f ? Hue(c)[0.6f] : Tone.Rgb(0xF8F0F0)); }
        e.Stir(new Flicker(new[] { (tx, ty - 50 * U, 16 * U), (tx, ty - 46 * U, 74 * U) }, 0xFFB050, 0.26f, 0.3f, 4));

        var front = e.Sheet(1);
        var dark = new Ramp(0x0E0C20, 0x1C2030, 0x344038, 0x6C6C48, 0xE0B070);
        Brush.Beam(front, V(e.X(0.055f), H), V(e.X(0.055f), 0), 9 * U, iron, 0.4f, 1, 3); Brush.Beam(front, V(e.X(0.945f), H), V(e.X(0.945f), 0), 9 * U, iron, 0.4f, -1, 3); Brush.Beam(front, V(0, e.Y(0.05f)), V(W, e.Y(0.05f)), 7 * U, iron, 0.4f, -1, 3);
        for (int i = 0; i < 110; i++) { float x = R() * W, u = MathF.Pow(MathF.Abs(x / W - 0.5f) * 2, 2.2f); Brush.Clump(front, x, e.Y(0.04f) + 90 * U * u * R() * R(), 13 * U, 9 * U, dark, toSun, rng, 0.4f, 0, 1); if (i % 5 == 0) Brush.Rose(front, x, e.Y(0.05f) + 80 * U * u * R(), 4 * U, Hue(i % 2 == 0 ? 0xE05890u : 0xB050B0u), toSun, rng, 0.52f); }
        Lights(e, front, V(e.X(0.055f), e.Y(0.10f)), V(e.X(0.50f), e.Y(0.07f)), 30 * U, 8, 3.4f * U, 0xFFD070, 0xFFE8A8); Lights(e, front, V(e.X(0.50f), e.Y(0.07f)), V(e.X(0.945f), e.Y(0.10f)), 30 * U, 8, 3.4f * U, 0xFFD070, 0xFFE8A8);
        var clay = new Ramp(0x24101C, 0x5C2C2C, 0xA85C40, 0xF0A068);
        foreach (var (x, w) in new[] { (0.06f, 30f), (0.945f, 28f), (0.155f, 19f) })
        {
            for (int y = 0; y < w * 1.3f * U; y++) { float half = w * U * (0.72f + 0.28f * y / (w * 1.3f * U)); for (int xx = (int)-half; xx <= half; xx++) front.Set((int)e.X(x) + xx, (int)(H - y), clay[0.42f + (x < 0.5f ? xx : -xx) / half * 0.2f + (y > w * 1.08f * U ? 0.12f : 0)]); }
            for (int i = 0; i < 20; i++) { float px = e.X(x) + (R() - 0.5f) * w * 2.2f * U, py = H - w * 1.4f * U - R() * w * 0.9f * U; Brush.Clump(front, px, py, 11 * U, 9 * U, dark, toSun, rng, 0.4f); if (i % 2 == 0) Brush.Rose(front, px, py - 3 * U, (3.4f + 2 * R()) * U, Hue(x is > 0.1f and < 0.5f ? 0xF0C040u : 0xE84848u), toSun, rng, 0.54f); }
        }
    }

    // ───────────────────────── The spice bazaar ─────────────────────────

    static void SpiceBazaar(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var hall = e.Sheet(0.3f);
        const float g = -1.6f, side = 3.6f;
        var sp = new Space(e, e.X(0.5f), e.Y(0.52f), 360 * U) { Sky = 0.13f, Up = 0.06f, Corners = 0.18f, CornerReach = 1.0f, Air = 0x9C6844, Far = 44 };
        var stone = new Ramp(0x24141C, 0x5C3828, 0xA06C40, 0xE0AC68, 0xFFE4AC);
        var tile = new Ramp(0x0C2C44, 0x1C5C7C, 0x48A0A8, 0xB0E0CC);
        sp.Pane(new(-side - 3, g, 1.6f), new(side * 2 + 6, 0, 0), new(0, 0, 34), Stuff.Stones(stone, 0.6f, 0.8f, 3, 0.02f, 0.16f));
        // Bay after bay: an arch across, shops in the walls, a hole in the roof of every vault.
        for (int b = 0; b < 8; b++)
        {
            float z = 3.4f + b * 3.9f;
            const int arcs = 12;
            for (int i = 0; i < arcs; i++)
            {
                float a0 = MathF.PI * i / arcs, a1 = MathF.PI * (i + 1) / arcs;
                float x0 = -MathF.Cos(a0) * side, y0 = 1.0f + MathF.Sin(a0) * 2.0f, x1 = -MathF.Cos(a1) * side, y1 = 1.0f + MathF.Sin(a1) * 2.0f;
                int k = i;
                sp.Pane(new(x0, y0, z), new(0, 0, 0.6f), new(x1 - x0, y1 - y0, 0), _ => new Mat(k % 2 == 0 ? stone : tile, 0.14f));
                sp.Pane(new(x0, y0, z), new(x1 - x0, y1 - y0, 0), new(x0 * 0.10f, 0.5f, 0), _ => new Mat(k % 2 == 0 ? stone : tile, 0.20f));
                sp.Pane(new(x0 * 1.03f, y0 + 0.16f, z + 0.6f), new(0, 0, 3.3f), new(x1 * 1.03f - x0 * 1.03f, y1 - y0, 0), s =>
                {
                    if (k is 5 or 6 && MathF.Pow((s.U - 1.65f) / 0.5f, 2) + MathF.Pow((s.P.X) / 0.62f, 2) < 1) return new Mat(new Ramp(0xE0C890, 0xFFFFF0), 1, 1);
                    float star = MathF.Abs(MathF.Sin(s.U * 3.8f) * MathF.Cos(k * 1.05f + s.V));
                    return new Mat(star > 0.88f ? tile : stone, 0.02f + (N.F(s.U * 2, k + s.V * 2, 5, 3) - 0.5f) * 0.2f);
                });
            }
            foreach (int q in new[] { -1, 1 })
            {
                float xa = q * side, xb = q * (side + 0.5f);
                sp.Box(MathF.Min(xa, xb) - (q < 0 ? 0 : 0.25f), g, z - 0.1f, MathF.Max(xa, xb) + (q < 0 ? 0.25f : 0), 1.15f, z + 0.75f, s => new Mat(s.P.Y < g + 1.1f && s.P.Y > g + 0.3f ? tile : stone, 0.10f + (MathF.Abs(MathF.Sin(s.U * 12) * MathF.Sin(s.V * 12)) > 0.6f ? 0.1f : 0)));
                int k = b * 2 + (q > 0 ? 1 : 0);
                sp.Pane(new(q * (side + 0.9f), g, z), new(0, 0, 3.9f), new(0, 2.7f, 0), s =>
                {
                    float shelf = s.V % 0.46f;
                    if (shelf < 0.05f) return new Mat(Build.Timber, 0.16f);
                    int jar = (int)(s.U / 0.22f);
                    float ju = s.U / 0.22f - jar - 0.5f;
                    return MathF.Abs(ju) < 0.36f && shelf < 0.30f && N.H(jar, (int)(s.V / 0.46f), k) < 0.86f ? new Mat(Hue(new uint[] { 0xE0902C, 0xC84030, 0x3C8C80, 0xE8C860, 0x8C4C98, 0xB87040 }[(int)(N.H(jar, (int)(s.V / 0.46f), k + 3) * 5.99f)]), 0.12f - ju * ju) : new Mat(Build.Timber, -0.04f);
                });
                sp.Box(MathF.Min(q * (side - 0.95f), xa), g, z + 0.8f, MathF.Max(q * (side - 0.95f), xa), g + 0.62f, z + 3.75f, Stuff.Boards(Build.Timber, 0.2f, true, k, 0.16f));
            }
        }
        foreach (int q in new[] { -1, 1 }) sp.Pane(new(q * (side - 0.1f), 1.08f, 3.2f), new(q * 1.2f, 0, 0), new(0, 0, 32), Stuff.Plain(stone, 0.02f));
        // At the far end a gate, and the bright street outside.
        sp.Pane(new(-6, g, 34.4f), new(12, 0, 0), new(0, 6, 0), s => { float x = MathF.Abs(s.P.X), y = s.P.Y - g; return x < 1.5f && (y < 2.2f || (y - 2.2f) * (y - 2.2f) + x * x < 2.25f) ? new Mat(new Ramp(0xD8A868, 0xFFF0C0, 0xFFFFF4), 0.8f, 1) : new Mat(x < 1.9f && y < 4.2f ? tile : stone, 0.08f); });
        // Light falls in shafts from the holes: a lamp under each.
        for (int b = 0; b < 8; b++) sp.Lamp(0.15f, 1.3f, 3.4f + b * 3.9f + 2.2f, 6.6f, 0.60f, 0xFFE0A0, b < 4);
        sp.Paint(hall);
        // Spices in cones, in every colour there is.
        var spice = new uint[] { 0xF0A020, 0xD03C24, 0xF8D048, 0x8C4420, 0x6C9C3C, 0xE86C28, 0xB03050, 0xF0E4C0, 0x7C3C8C };
        void Cone(Sheet s, V2 at, float r, float h, uint c, int seed)
        {
            var ramp = Hue(c);
            for (int y = 0; y < h; y++) { float half = r * (1 - y / h) + 0.5f; for (int x = (int)-half; x <= half; x++) s.Set((int)at.X + x, (int)at.Y - y, ramp[0.52f - x / (half + 1) * 0.22f + (N.H((int)at.X + x, y, seed) - 0.5f) * 0.2f + y / h * 0.1f]); }
            for (int y = 0; y < r * 0.55f; y++) { float half = r * 1.12f * (1 - y / (r * 1.3f)); for (int x = (int)-half; x <= half; x++) s.Set((int)at.X + x, (int)at.Y + y, y < r * 0.12f ? Brass[0.75f] : Brass[0.46f - x / half * 0.24f]); }
        }
        for (int b = 7; b >= 0; b--) foreach (int q in new[] { -1, 1 }) for (int i = 5; i >= 0; i--)
        {
            float z = 3.4f + b * 3.9f + 0.98f + i * 0.5f;
            var p = sp.At(q * (side - 0.62f), g + 0.72f, z);
            float m = sp.Scale(z);
            sp.Stand(hall, z - 0.3f, s => Cone(s, p, m * 0.21f, m * 0.40f, spice[(b * 5 + i + (q > 0 ? 4 : 0)) % 9], i));
        }
        // Lamps of coloured glass on long chains, carpets hung out over the shops.
        var lampAt = new List<(float, float, float)>();
        foreach (var (x, y, z, c) in new[] { (-1.5f, 1.35f, 22f, 0xF0A040u), (1.5f, 1.30f, 18.6f, 0x48C0C0u), (-1.8f, 1.25f, 14.6f, 0xE05850u), (1.7f, 1.35f, 11f, 0xF0C850u), (-1.6f, 1.38f, 8.2f, 0x50B8A8u), (1.9f, 1.22f, 6.4f, 0xE0605Cu) })
        {
            var p = sp.At(x, y, z);
            float r = sp.Scale(z) * 0.24f;
            for (int k = 0; k < sp.Scale(z) * 1.3f; k++) hall.Set((int)p.X, (int)(p.Y - r) - k, Brass[0.4f]);
            for (int yy = (int)(-r * 1.3f); yy <= r * 1.5f; yy++) { float t = yy / r, half = r * (t < -0.9f ? 0.3f : MathF.Sqrt(MathF.Max(0, 1 - t * t * 0.7f)) * (t > 1 ? 0.4f : 1)); for (int xx = (int)-half; xx <= half; xx++) hall.Set((int)p.X + xx, (int)p.Y + yy, MathF.Abs(t) > 0.92f || MathF.Abs(xx) > half - 1 ? Brass[0.7f] : ((int)MathF.Floor((xx + yy) / (r * 0.4f)) + (int)MathF.Floor((xx - yy) / (r * 0.4f))) % 2 == 0 ? Hue(c)[0.72f] : Tone.Rgb(0xFFF0B8)); }
            lampAt.Add((p.X, p.Y, r * 3.6f));
        }
        e.Stir(new Flicker(lampAt, 0xFFC060, 0.18f, 0.14f, 1.4f));
        var light = V(0.1f, -0.8f);
        const uint air = 0x9C6844;
        foreach (var (x, z, s, left) in new[] { (-1.7f, 17f, 5, false), (1.3f, 20f, 8, true), (0.3f, 25f, 12, false), (1.9f, 13f, 15, false), (-0.9f, 12.4f, 18, true), (-2.4f, 9.2f, 21, true), (2.5f, 8.4f, 24, false) }) Person(e, sp, hall, x, g, z, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)(1 + s % 2)), light, 0.48f, left, air, 0.06f + z * 0.010f, f => f.Side(carry: s % 3 == 0, what: spice[s % 9]));
        if (e.Friend is { } friend) Person(e, sp, hall, 0.55f, g, 6.0f, friend, light, 0.54f, true, air, 0.03f, f => f.Side(carry: true, what: 0xF0A020));
        Person(e, sp, hall, -0.42f, g, 5.9f, e.Look, light, 0.54f, false, air, 0.03f, f => f.Side());
        for (int b = 5; b >= 0; b--)
        {
            // The shafts themselves, thin, with dust turning in them.
            float z = 3.4f + b * 3.9f + 2.2f;
            var a = sp.At(0, 3.1f, z);
            var f = sp.At(0.5f, g, z);
            float w0 = sp.Scale(z) * 0.34f, w1 = sp.Scale(z) * 0.85f;
            for (int y = Math.Max(0, (int)a.Y); y < f.Y; y++) { float t = (y - a.Y) / (f.Y - a.Y), cx = MathHelperLerp(a.X, f.X, t), half = MathHelperLerp(w0, w1, t); for (int x = (int)(cx - half); x < cx + half; x++) if (sp.Z(x, y) > z - 1.2f) hall.Lay(x, y, Tone.Rgb(0xFFE8B0), 0.13f * (1 - MathF.Pow(MathF.Abs(x - cx) / half, 2)) * (1 - t * 0.5f)); }
        }
        e.Stir(new Motes(e, 90, e.X(0.3f), e.Y(0.1f), e.X(0.7f), e.Y(0.85f), (_, _) => 0.9f, 0xFFF0C0));

        // Our side of a counter: sacks with their mouths rolled open, and brass scales.
        var front = e.Sheet(1);
        var sack = new Ramp(0x1C1010, 0x4C3424, 0x8C6A48, 0xCCA878, 0xFFE4B8);
        foreach (var (x, r, c) in new[] { (0.035f, 56f, 0xD03C24u), (0.165f, 46f, 0xF0A020u), (0.965f, 58f, 0x6C9C3Cu), (0.845f, 46f, 0xF8D048u) })
        {
            float cx = e.X(x), foot = H + 6 * U, rr = r * U, h = rr * 1.02f;
            for (int y = 0; y < h; y++) { float half = rr * (0.92f + 0.14f * MathF.Sin(y / h * 3)); for (int xx = (int)-half; xx <= half; xx++) front.Set((int)cx + xx, (int)foot - y, sack[0.42f + (x < 0.5f ? xx : -xx) / half * 0.22f + (N.F((cx + xx) / (5 * U), y / (12 * U), 5, 2) - 0.5f) * 0.3f + ((xx + y) % 3 == 0 ? -0.05f : 0)]); }
            Dome(front, cx, foot - h + 6 * U, rr * 0.86f, rr * 0.50f, Hue(c), V(x < 0.5f ? 0.4f : -0.4f, -0.7f), 0.46f, 0, (int)r);
            for (int xx = (int)(-rr * 0.98f); xx <= rr * 0.98f; xx++) { float q = xx / (rr * 0.98f), y = foot - h + 7 * U + 5 * U * MathF.Sqrt(MathF.Max(0, 1 - q * q)); for (int k = (int)(-6 * U); k <= 5 * U; k++) front.Set((int)cx + xx, (int)y + k, sack[0.66f - k / (18 * U) + MathF.Sin(xx / (5 * U)) * 0.08f]); }
        }
        Brush.Sink(front, e.Y(0.93f), H, 0x180C10, 0.4f);
    }

    // ───────────────────────── The winter market ─────────────────────────

    static void WinterMarket(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.60f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x0A1030, 0x141E4C, 0x24346C, 0x445488, 0x7C7CA0), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.40f), 170, rng);
        var white = new Ramp(0x2C3C70, 0x5870A8, 0xA0B8DC, 0xF0F4FF, 0xFFFFFF);
        var walls = new[] { new Ramp(0x241C38, 0x4C3850, 0x90645C, 0xE4A474, 0xFFDCA4), new Ramp(0x1C2444, 0x3C4868, 0x787C88, 0xC4B49C, 0xF8E4BC), new Ramp(0x2C1830, 0x5C2C40, 0xA45048, 0xEC9468, 0xFFD49C), new Ramp(0x1C2C34, 0x3C5850, 0x7C8C70, 0xC8C08C, 0xFCECB8) };
        var tiles = new Ramp(0x1C1430, 0x3C2440, 0x6C3C50, 0xA8645C);
        var timber = new Ramp(0x140E20, 0x2C1C2C, 0x5C3C38, 0x9C6C50);
        var town = e.Sheet(0.08f);
        Build.Tower(town, e.X(0.205f), hz + 4 * U, 30 * U, 148 * U, walls[1], 0.40f, 0.2f, 5, true, Build.Slates, 0.5f);
        for (int i = 0; i < 12; i++) { float x = e.X(-0.02f + i * 0.095f + 0.01f * R()); Gabled(town, x, hz + 6 * U, (50 + 14 * R()) * U, (52 + 26 * R()) * U, walls[i % 4], tiles, timber, i, 0.72f, U * 1.05f, 0.42f, true, 0.66f, null, 1); }
        // The tree in the middle, higher than the houses.
        var mid = e.Sheet(0.16f);
        float tx = e.X(0.635f), foot = hz + 26 * U;
        Brush.Spruce(mid, tx, foot, 262 * U, new Ramp(0x081C24, 0x123C38, 0x246048, 0x5C9458), V(0.1f, -0.5f), 11, 0.12f, white, 0.30f);
        var lamps = new List<(float, float, float)>();
        var bulbs = new uint[] { 0xFFD860, 0xFF6048, 0xFFF0C0, 0x60D0F0, 0xFFA040 };
        for (int row = 1; row < 11; row++)
        {
            float t = row / 11f, half = 76 * t * U, y = foot - 262 * U * (1 - t) - 6 * U;
            for (int i = 0; i <= row + 3; i++)
            {
                float u = i / (row + 3f) * 2 - 1, x = tx + u * half * 0.94f, yy = y + 13 * U * (1 - u * u);
                var c = Tone.Rgb(bulbs[(i * 3 + row) % 5]);
                float r = (1.5f + 0.9f * t) * U;
                for (int b = (int)-r; b <= r; b++) for (int a = (int)-r; a <= r; a++) if (a * a + b * b <= r * r + 0.4f) mid.Set((int)x + a, (int)yy + b, a * a + b * b < r * r * 0.3f ? V3.One : c);
                if ((i + row) % 2 == 0) lamps.Add((x, yy, 9 * U));
            }
        }
        e.Stir(new Flicker(lamps, 0xFFD070, 0.26f, 0.5f, 2.4f));
        // A star on top of it.
        for (int yy = (int)(-13 * U); yy <= 13 * U; yy++) for (int xx = (int)(-13 * U); xx <= 13 * U; xx++) { float a = MathF.Atan2(yy, xx) + MathF.PI / 2, d = MathF.Sqrt(xx * xx + yy * yy) / U, p = MathF.Abs(((a / (MathF.Tau / 5) + 10) % 1) - 0.5f) * 2; if (d < 5 + 7.5f * p * p) mid.Set((int)tx + xx, (int)(foot - 266 * U) + yy, Tone.Mix(Tone.Rgb(0xFFC840), Tone.Rgb(0xFFFCE0), 1 - d / 12)); }
        Brush.Glow(mid, tx, foot - 266 * U, 50 * U, 50 * U, 0xFFE8A0, 0.4f);
        e.Stir(new Flicker(new[] { (tx, foot - 266 * U, 40 * U) }, 0xFFE090, 0.3f, 0.2f, 1.6f));

        // The square under snow, and huts in two rows, every one lit from inside.
        var square = e.Sheet(0.24f);
        var gold = new Ramp(0x5C3438, 0xC87C48, 0xFFC870, 0xFFF4C0);
        Brush.Slope(square, _ => hz + 3 * U, H, white, (x, y) => 0.40f + (N.F(x / (40 * U), y / (9 * U), 5, 3) - 0.5f) * 0.3f - (y - hz) / H * 0.24f, rng, 3, 9, 0.05f);
        void Warm(float x, float y, float rx, float ry, float k) { for (int yy = (int)-ry; yy <= ry; yy++) for (int xx = (int)-rx; xx <= rx; xx++) { float d = xx * xx / (rx * rx) + yy * yy / (ry * ry); if (d < 1 && square.Has((int)x + xx, (int)y + yy)) square.Lay((int)x + xx, (int)y + yy, Tone.Rgb(0xFFC878), k * (1 - d)); } }
        var wood = new Ramp(0x1C0E14, 0x4C2820, 0x8C5430, 0xD0904C, 0xFFD890);
        void Hut(float x, float y, float k, int seed)
        {
            float w = 78 * k, h = 44 * k;
            Warm(x, y + 5 * k, w * 0.9f, 20 * k, 0.5f);
            for (int yy = 0; yy < h; yy++) for (int xx = (int)(-w / 2); xx < w / 2; xx++)
            {
                bool open = yy > 17 * k && yy < 39 * k && MathF.Abs(xx) < w * 0.42f;
                if (open)
                {
                    float shelf = (yy - 17 * k) % (9 * k);
                    square.Set((int)x + xx, (int)y - yy, shelf < 1.4f * k ? wood[0.5f] : shelf < 6 * k && N.H((int)((xx + w) / (4.6f * k)), (int)((yy - 17 * k) / (9 * k)), seed) < 0.62f ? Hue(new uint[] { 0xD84838, 0xF0B040, 0x4C9C78, 0xF0E0C0, 0x6C8CD0 }[(int)(N.H((int)((xx + w) / (4.6f * k)), (int)((yy - 17 * k) / (9 * k)), seed + 3) * 4.99f)])[0.66f] : gold[0.72f - MathF.Abs(xx) / w * 0.6f]);
                }
                else square.Set((int)x + xx, (int)y - yy, wood[0.36f + (((xx + 900) % Math.Max(3, (int)(7 * k))) < 1 ? -0.16f : 0) + (yy is > 0 && yy < 17 * k && yy > 14 * k ? 0.3f : 0)]);
            }
            for (int yy = 0; yy < 24 * k; yy++) { float half = w * 0.60f * (1 - yy / (27 * k)); for (int xx = (int)-half; xx <= half; xx++) square.Set((int)x + xx, (int)(y - h) - yy, white[0.70f - xx / w * 0.2f - (yy < 3 * k ? 0.26f : 0) + (N.V(xx / 6f, yy / 4f, seed) - 0.5f) * 0.14f]); }
            Lights(e, square, V(x - w * 0.56f, y - h + 2 * k), V(x + w * 0.56f, y - h + 2 * k), 4 * k, 8, 1.7f * k, bulbs);
            e.Stir(new Flicker(new[] { (x, y - 28 * k, 60 * k) }, 0xFFA848, 0.14f, 0.2f, 2));
        }
        foreach (var (x, y, k) in new[] { (0.44f, 22f, 0.62f), (0.83f, 24f, 0.66f), (0.33f, 34f, 0.86f), (0.95f, 38f, 0.95f), (0.155f, 54f, 1.25f) }) Hut(e.X(x), hz + y * U, k * U, (int)(x * 100));
        Crowd(square, e.X(0.36f), e.X(0.92f), x => hz + (34 + 13 * N.V(x / 7f, 1, 4)) * U, 27 * U, 26, 6, 0.40f, 0x505C90, 0.14f);
        Warm(tx, foot + 6 * U, 110 * U, 26 * U, 0.42f);
        var near = e.Sheet(0.5f);
        var at = V(e.X(0.460f), e.Y(0.885f));
        Warm(at.X + 20 * U, at.Y + 2 * U, 150 * U, 22 * U, 0.40f); Warm(e.X(0.735f), at.Y, 90 * U, 20 * U, 0.55f);
        Two(e, near, at.X, at.Y, U * 1.52f, V(0.5f, -0.5f), 0.50f, 0x34447C, 0.08f, f => f.Side(carry: true, what: 0xD89048), f => f.Side(carry: true, what: 0xE04C40), 30);
        // A brazier with chestnuts on it.
        var fire = V(e.X(0.735f), e.Y(0.875f));
        for (int y = 0; y < 26 * U; y++) { float half = (9 + 7 * y / (26 * U)) * U; for (int x = (int)-half; x <= half; x++) near.Set((int)fire.X + x, (int)fire.Y - y, y > 6 * U && y < 21 * U && (x + 400) % (int)(6 * U) > 2.4f * U ? new Ramp(0xB03810, 0xFF8830, 0xFFE080)[0.4f + 0.6f * N.H(x, y, 5)] : Build.Iron[0.4f]); }
        for (int i = 0; i < 16; i++) Brush.Rose(near, fire.X + (R() - 0.5f) * 28 * U, fire.Y - (27 + 3 * R()) * U, 2.6f * U, new Ramp(0x2C140C, 0x743818, 0xC87C40), V(0, -0.7f), rng);
        e.Stir(new Flicker(new[] { (fire.X, fire.Y - 14 * U, 70 * U) }, 0xFF8830, 0.3f, 0.4f, 5));
        e.Stir(new Sparks(e, fire.X, fire.Y - 28 * U, 14 * U, 16, 6)); e.Stir(new Smoke(e, fire.X, fire.Y - 30 * U, 0xC8D0E8, 80, 18, 2, 11, 0.24f));
        new Figure(near, VillagerDb.SeededLook(52, false, (LifeStage)2), fire.X + 34 * U, fire.Y + 1 * U, U * 1.46f, V(-0.8f, 0), 0.46f, 0x34447C, 0.1f, left: true).Side(wave: true);

        var front = e.Sheet(1);
        var dark = new Ramp(0x060A1C, 0x0C1830, 0x183440, 0x346054, 0x9CB88C);
        for (int i = 0; i < 90; i++) { float x = R() * W, u = MathF.Pow(MathF.Abs(x / W - 0.5f) * 2, 1.7f); Brush.Clump(front, x, (2 + 44 * u * R()) * U, 17 * U, 9 * U, dark, V(0.1f, 0.6f), rng, 0.34f, 0.05f, 1); if (i % 4 == 0) Brush.Rose(front, x, (6 + 44 * u * R()) * U, 4 * U, Hue(0xD83434), V(0.1f, 0.5f), rng, 0.5f); }
        Lights(e, front, V(0, e.Y(0.10f)), V(e.X(0.5f), e.Y(0.03f)), 16 * U, 12, 2.8f * U, bulbs); Lights(e, front, V(e.X(0.5f), e.Y(0.03f)), V(W, e.Y(0.10f)), 16 * U, 12, 2.8f * U, bulbs);
        float Edge(float x) => e.Y(0.97f) - 24 * U * N.Smooth(0.30f, 0, x / W) - 26 * U * N.Smooth(0.72f, 1, x / W) + (N.V(x / (44 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, Edge, H, white, (x, y) => 0.44f - (y - Edge(x)) / (90 * U) + (N.F(x / (30 * U), y / (7 * U), 3, 3) - 0.5f) * 0.3f, rng, 4, 11, 0.05f);
        e.Stir(new Falling(e, 90, new uint[] { 0xFFFFFF, 0xE8F0FF, 0xFFF0D8 }, 22, 6, 9, 3));
    }

    // ───────────────────────── The city on the water ─────────────────────────

    static void CanalCity(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.56f);
        var toSun = V(-0.6f, -0.65f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x3C84C8, 0x68ACDC, 0xA8D4E8, 0xE4ECDC, 0xFFF0CC), 5, 0.04f);
        Brush.Cumulus(sky, e.X(0.24f), e.X(0.76f), hz - 40 * U, e.Y(0.04f), new Ramp(0x90B0D4, 0xBCD0E0, 0xF0ECE0, 0xFFFFF4), new V3(-0.6f, -0.7f, 0.4f), 15, 20 * U);
        var city = e.Sheet(0.30f);
        const float g = -1.0f;
        var sp = new Space(e, e.X(0.52f), hz, 360 * U) { Sky = 0.24f, Up = 0.10f, Corners = 0.14f, CornerReach = 0.9f, Air = 0xD0DCD4, Far = 70 };
        sp.Sun(new V3(-0.60f, 0.62f, -0.22f), 0.30f, 0xFFE4A8);
        var paints = new[] { new Ramp(0x4C2028, 0x9C4438, 0xE08458, 0xFFC090, 0xFFE8C8), new Ramp(0x54401C, 0xA8843C, 0xF0C868, 0xFFECA8, 0xFFFCE0), new Ramp(0x3C3840, 0x8C7C74, 0xD8C4A4, 0xFFF0CC, 0xFFFFF0), new Ramp(0x4C2434, 0xA05464, 0xE8949C, 0xFFCCC4, 0xFFF0E4), new Ramp(0x1C3C44, 0x44807C, 0x90C0A8, 0xDCECC8, 0xF8FFE8) };
        var trim = new Ramp(0x4C4448, 0x9C8C80, 0xE4D4B4, 0xFFFCE8);
        // Palaces with their feet in the water: pointed windows, balconies, striped poles.
        int n = 0;
        foreach (int q in new[] { -1, 1 })
            for (float z = 3.6f; z < 52; n++)
            {
                float deep = 4.0f + (n * 7 % 5) * 0.5f, x = q * (4.1f + 0.3f * (n % 3)), high = 6.4f + (n * 5 % 4) * 0.9f, z0 = z;
                var wall = paints[(n * 3 + (q > 0 ? 2 : 0)) % 5];
                int k = n;
                Func<Spot, Mat?> plain = Stuff.Plaster(wall, k, 0.02f), worn = Stuff.Plaster(wall, k, 0.02f, Build.Tiles, 0.12f);
                Func<Spot, Mat?> facade = s =>
                {
                    if (MathF.Abs(s.N.X) < 0.5f) return plain(s);
                    float u = s.P.Z - z0, v = s.P.Y - g, bay = deep / 3, bu = u % bay - bay / 2, fl = v < 0.5f ? -1 : (v - 0.5f) % 2.05f;
                    if (v < 0.42f) return new Mat(new Ramp(0x1C2C30, 0x3C5450, 0x7C8C74), 0.1f + (N.V(s.U * 5, s.V * 5, k) - 0.5f) * 0.4f);
                    if (fl < 0.10f) return new Mat(trim, 0.10f);
                    float w = bay * 0.24f, arch = 1.45f + (1 - MathF.Pow(MathF.Abs(bu) / w, 1.3f)) * 0.26f;
                    if (MathF.Abs(bu) < w && fl > 0.42f && fl < arch) return MathF.Abs(bu) < 0.04f || fl is > 0.95f and < 1.02f ? new Mat(trim, 0.16f) : new Mat(new Ramp(0x1C2C3C, 0x3C6070, 0x94C0C8), 0.06f + fl * 0.12f);
                    if (MathF.Abs(bu) < w + 0.10f && fl > 0.32f && fl < arch + 0.14f) return new Mat(trim, 0.18f);
                    if (MathF.Abs(bu) < w + 0.34f && fl > 0.42f && fl < 1.44f) return new Mat(Shutters[k % 4], 0.10f + ((fl * 9) % 1 < 0.3f ? -0.1f : 0));
                    return worn(s);
                };
                sp.Box(MathF.Min(x, q * 12), g - 0.3f, z, MathF.Max(x, q * 12), g + high, z + deep - 0.05f, facade);
                sp.Pane(new(x - q * 0.35f, g + high - 0.05f, z - 0.1f), new(0, 0, deep + 0.1f), new(q * 3.4f, 1.3f, 0), Stuff.Shingles(Build.Tiles, 0.26f, 0.28f, k, 0.10f));
                if (z > 6) sp.Box(MathF.Min(x, x - q * 0.45f), g + 2.60f, z + deep * 0.36f, MathF.Max(x, x - q * 0.45f), g + 2.72f, z + deep * 0.64f, Stuff.Plain(trim, 0.14f));
                foreach (float pz in new[] { z + 0.5f, z + deep - 0.7f }) sp.Drum(x - q * 0.75f, pz, 0.07f, g - 0.4f, g + 1.5f, s => new Mat(((int)MathF.Floor(s.V * 4 + s.U * 2) & 1) == 0 ? trim : Hue(k % 2 == 0 ? 0xC83C38u : 0x3C64B0u), 0.12f));
                z += deep;
            }
        // The bridge at the end, one white arch with a row of arches on top; a dome behind it.
        sp.Box(-5, g - 0.3f, 30, 6, g + 5.6f, 32.4f, s =>
        {
            float u = s.P.X, v = s.P.Y - g, deck = 3.6f - MathF.Abs(u) * 0.30f;
            if (MathF.Abs(s.N.Z) > 0.5f && u * u / 14.5f + v * v / 6.4f < 1) return null;
            if (v > deck + 1.7f) return null;
            if (v > deck + 0.2f && v < deck + 1.4f && MathF.Abs(u % 0.95f) is > 0.16f and < 0.72f) return new Mat(new Ramp(0x3C3C4C, 0x7C7C84), 0.1f);
            return new Mat(trim, 0.14f + (MathF.Abs(v - deck) < 0.12f ? 0.14f : 0));
        });
        sp.Drum(0.9f, 62, 5.2f, g, g + 12, Stuff.Plain(trim, 0.08f)); sp.Drum(0.9f, 62, 5.4f, g + 12, g + 16, Stuff.Plain(new Ramp(0x3C5C74, 0x6C98A8, 0xB8D8D4, 0xF4FCF0), 0.1f), 3.9f); sp.Drum(0.9f, 62, 3.9f, g + 16, g + 18.4f, Stuff.Plain(new Ramp(0x3C5C74, 0x6C98A8, 0xB8D8D4, 0xF4FCF0), 0.14f), 1.0f); sp.Drum(0.9f, 62, 0.9f, g + 18.4f, g + 21, Stuff.Plain(trim, 0.14f), 0.4f);
        sp.Paint(city);
        // Washing across the canal, and geraniums on the balconies.
        foreach (var (z, y, c) in new[] { (13f, 3.9f, 5), (19f, 4.4f, 9) }) for (int i = 0; i < 9; i++) { float t = (i + 1) / 10f; var p = sp.At(-4 + 8 * t, g + y - 0.7f * 4 * t * (1 - t), z); float m = sp.Scale(z); int w = (int)(m * 0.42f), h = (int)(m * (0.4f + 0.3f * N.H(i, c, 3))); for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) city.Set((int)p.X + xx, (int)p.Y + yy, Hue(new uint[] { 0xF4F0E8, 0xE86C5C, 0x6CA8D0, 0xF0D070, 0xF4F0E8 }[(i + c) % 5])[0.62f + MathF.Sin(xx * 0.9f) * 0.08f]); for (float a = -0.05f; a < 0.06f; a += 0.002f) { var l = sp.At(-4 + 8 * (t + a), g + y - 0.7f * 4 * (t + a) * (1 - t - a), z); city.Set((int)l.X, (int)l.Y, Tone.Rgb(0x5C5450)); } }
        n = 0;
        foreach (int q in new[] { -1, 1 }) for (float z = 3.6f; z < 30; n++) { float deep = 4.0f + (n * 7 % 5) * 0.5f, x = q * (4.1f + 0.3f * (n % 3)); if (z > 6) for (int i = 0; i < 11; i++) { var p = sp.At(x - q * 0.45f, g + 2.78f + 0.1f * R(), z + deep * (0.37f + 0.026f * i)); Brush.Rose(city, p.X, p.Y, MathF.Max(1.2f, sp.Scale(z) * 0.06f), i % 3 == 0 ? new Ramp(0x1C4C2C, 0x4C8C40, 0xA8D068) : Hue(n % 2 == 0 ? 0xE83C44u : 0xF080B0u), toSun, rng, 0.58f); } z += deep; }

        var water = e.Sheet(0.31f);
        float line = sp.At(0, g, 60).Y;
        for (int y = (int)line - 2; y < H; y++) for (int x = 0; x < W; x++)
        {
            // Wherever there's no house, there's water, and in it the house above.
            float z = g * -360 * U / MathF.Max(1, y - hz);
            if (sp.Z(x, y) < z - 0.02f && city.Has(x, y)) continue;
            float d = (y - line) / (H - line), wave = N.F(x / ((12 + 60 * d) * U), y / ((1.2f + 5 * d) * U), 5, 3) - 0.5f;
            int sx = Math.Clamp((int)(x + wave * (6 + 30 * d) * U), 0, W - 1), sy = Math.Clamp((int)(2 * hz - y + (y - hz) * 0.10f + wave * 16 * U * d), 0, H - 1);
            var up = city.Has(sx, sy) ? city.Get(sx, sy) : sky.Get(sx, sy);
            water.Set(x, y, Tone.Mix(up, new Ramp(0x1C6C78, 0x3C9C9C, 0x90D4C0, 0xF4FFF0)[0.42f + wave * 1.1f - d * 0.12f], 0.52f));
        }
        e.Stir(new Glitter(e, Enumerable.Range(0, 80).Select(_ => { float d = R(); return (e.X(0.52f) + (R() - 0.5f) * (60 + 560 * d) * U, line + d * (H - line) * 0.94f); }), 0xFFFFF4, 1, 1.5f, 4));

        // Theirs is a long black boat with a red cushion, and somebody to row it.
        var mid = e.Sheet(0.5f);
        var black = new Ramp(0x0A0A14, 0x1C1C2C, 0x3C3C50, 0x8C8C98, 0xF0E8D8);
        var at = V(e.X(0.500f), e.Y(0.835f));
        float len = 176 * U;
        float Rim(float u) => at.Y - (14 * u * u + 44 * MathF.Pow(MathF.Abs(u), 9)) * U;
        for (int x = (int)-len; x <= len; x++) { float u = x / len, ins = 9 * U * MathF.Sqrt(MathF.Max(0, 1 - u * u * 1.2f)); for (int y = 1; y < ins; y++) mid.Set((int)at.X + x, (int)Rim(u) - y, MathF.Abs(u) < 0.28f ? Hue(0xB82C38)[0.34f + y / ins * 0.2f] : black[0.2f]); }
        new Figure(mid, VillagerDb.SeededLook(61, false, (LifeStage)1), at.X + len * 0.72f, Rim(0.72f) - 1 * U, U * 1.40f, toSun, 0.54f, 0x80A8B0, 0.05f, left: true).Side(wave: true);
        Brush.Beam(mid, V(at.X + len * 0.62f, Rim(0.6f) - 74 * U), V(at.X + len * 0.98f, at.Y + 30 * U), 3 * U, Build.Timber, 0.7f, -1, 3);
        if (e.Friend is { } friend) new Figure(mid, friend, at.X + 26 * U, at.Y - 7 * U, U * 1.40f, toSun, 0.54f, 0x80A8B0, 0.05f, left: true).Sit();
        new Figure(mid, e.Look, at.X - 24 * U, at.Y - 7 * U, U * 1.40f, toSun, 0.54f, 0x80A8B0, 0.05f).Sit();
        for (int x = (int)-len; x <= len; x++) { float u = x / len, dep = 19 * U * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(u), 2.6f))); for (int y = 0; y <= dep; y++) mid.Set((int)at.X + x, (int)Rim(u) + y, y < 2 * U ? Brass[0.7f] : black[0.40f - u * 0.2f - y / dep * 0.24f]); }
        for (int k = 0; k < 6; k++) for (int y = 0; y < 4 * U; y++) for (int x = 0; x < 9 * U; x++) mid.Set((int)(at.X - len - 5 * U + x), (int)(Rim(-1) - 4 * U + k * 6 * U + y), black[k == 0 ? 0.9f : 0.8f]);
        for (int y = 0; y < 14 * U; y++) for (int x = (int)(-len * 0.94f); x < len * 0.94f; x++) if (N.V(x / 9f, y / 1.3f, 5) > 0.30f + y / (20 * U)) mid.Lay((int)at.X + x, (int)(at.Y + 18 * U) + y, Tone.Rgb(0x143C48), 0.6f);
        e.Stir(new Birds(e, 7, e.X(0.50f), e.Y(0.20f), 80 * U, 0x54708C));

        var front = e.Sheet(1);
        foreach (var (x, c) in new[] { (0.055f, 0xC83C38u), (0.115f, 0xC83C38u), (0.955f, 0x3C64B0u) })
        {
            float top = e.Y(x < 0.08f ? 0.36f : x < 0.5f ? 0.46f : 0.40f), w = 10 * U;
            for (int y = (int)top; y < H; y++) for (int xx = (int)-w; xx <= w; xx++) { float t = (y + xx * 1.1f) / (26 * U); front.Set((int)e.X(x) + xx, y, ((int)MathF.Floor(t) & 1) == 0 ? Hue(c)[0.42f - xx / w * 0.26f] : new Ramp(0x4C4458, 0xB8A8A0, 0xFFF4E0)[0.44f - xx / w * 0.3f]); }
            Dome(front, e.X(x), top + 2, 12 * U, 13 * U, Brass, toSun, 0.5f);
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x102C38, 0.35f);
    }

    // ───────────────────────── The great station ─────────────────────────

    static void GreatStation(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.58f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, H, new Ramp(0xA8C8D8, 0xD0DCD4, 0xFCECC0, 0xFFE4A0, 0xF0D098), 5, 0.04f);
        Brush.Glow(sky, e.X(0.46f), hz - 40 * U, 250 * U, 170 * U, 0xFFFBE0, 0.9f);
        var hall = e.Sheet(0.3f);
        const float g = -1.5f, rail = -2.5f, side = 11.5f;
        var sp = new Space(e, e.X(0.46f), hz, 350 * U) { Sky = 0.20f, Up = 0.12f, Corners = 0.14f, CornerReach = 1.0f, Air = 0xE8CC98, Far = 74 };
        sp.Sun(new V3(0.55f, 0.72f, 0.16f), 0.34f, 0xFFE4A0);
        var iron = new Ramp(0x14201C, 0x2C4038, 0x50705C, 0x90A880, 0xE4E0AC);
        var brick = new Ramp(0x2C1618, 0x64342C, 0xA86448, 0xDCA06C, 0xFFDCA4);
        var slab = new Ramp(0x2C2834, 0x5C5450, 0x9C8C70, 0xDCC898, 0xFFF4D0);
        // Two platforms, tracks between them, iron pillars, and a roof like the ribs of a whale.
        sp.Pane(new(-side, rail, 1.2f), new(side * 2, 0, 0), new(0, 0, 70), s => MathF.Abs(MathF.Abs(s.P.X - 2.2f) - 0.75f) < 0.06f || MathF.Abs(MathF.Abs(s.P.X + 6.2f) - 0.75f) < 0.06f ? new Mat(Build.Iron, 0.5f) : (s.P.Z % 0.8f) < 0.26f ? new Mat(Build.Timber, 0.06f) : new Mat(new Ramp(0x1C1A20, 0x3C3836, 0x6C6454), 0.06f + (N.H((int)(s.U * 9), (int)(s.V * 9), 3) - 0.5f) * 0.4f));
        sp.Box(-4.6f, rail, 1.2f, 0.5f, g, 66, s => s.N.Y > 0.5f ? s.P.X > 0.18f || s.P.X < -4.3f ? new Mat(slab, 0.22f) : Stuff.Stones(slab, 0.7f, 0.7f, 3, 0.02f, 0.14f)(s) : new Mat(brick, 0));
        sp.Box(3.9f, rail, 1.2f, side, g, 66, s => s.N.Y > 0.5f ? Stuff.Stones(slab, 0.7f, 0.7f, 5, 0.02f, 0.14f)(s) : new Mat(brick, 0));
        foreach (int q in new[] { -1, 1 }) sp.Box(q < 0 ? -side - 0.3f : side, rail, 1.2f, q < 0 ? -side : side + 0.3f, 3.4f, 66, s => { float u = s.P.Z % 5, v = s.P.Y - g; return MathF.Abs(u - 2.5f) < 1.5f && v is > 0.4f && (v < 3 || (v - 3) * (v - 3) + (u - 2.5f) * (u - 2.5f) < 2.25f) ? (u % 0.5f < 0.06f || v % 0.8f < 0.06f ? new Mat(iron, 0.1f) : new Mat(new Ramp(0xB8B088, 0xFFF0C0, 0xFFFFF0), 0.6f, 1)) : Stuff.Stones(brick, 0.2f, 0.42f, 7, 0.04f)(s); });
        const int arcs = 18;
        for (int i = 0; i < arcs; i++)
        {
            float a0 = MathF.PI * i / arcs, a1 = MathF.PI * (i + 1) / arcs;
            float x0 = -MathF.Cos(a0) * side, y0 = 3.2f + MathF.Sin(a0) * 6.4f, x1 = -MathF.Cos(a1) * side, y1 = 3.2f + MathF.Sin(a1) * 6.4f;
            int k = i;
            sp.Pane(new(x0, y0, 1.2f), new(0, 0, 65), new(x1 - x0, y1 - y0, 0), s =>
            {
                float rib = s.U % 5f, bar = s.U % 1.0f, len = MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                if (rib < 0.40f) return new Mat(iron, 0.12f);
                if (k is < 2 or > 15) return new Mat(iron, 0.02f + (bar < 0.1f ? 0.12f : 0));
                return bar < 0.09f || s.V < 0.08f || s.V > len - 0.08f ? new Mat(iron, 0.10f) : k is 5 or 12 ? new Mat(iron, 0.06f) : null;
            });
        }
        for (float z = 5; z < 62; z += 5) foreach (float x in new[] { -3.9f, 5.0f }) { sp.Drum(x, z, 0.14f, g, g + 4.4f, Stuff.Plain(iron, 0.10f), 0.10f); sp.Drum(x, z, 0.24f, g, g + 0.7f, Stuff.Plain(iron, 0.14f), 0.16f); sp.Box(x - 0.8f, g + 4.2f, z - 0.06f, x + 0.8f, g + 4.32f, z + 0.06f, Stuff.Plain(iron, 0.14f)); }
        // The end is open: a screen of iron and glass over it, with the clock.
        sp.Pane(new(-side, 3.2f, 62), new(side * 2, 0, 0), new(0, 6.6f, 0), s => { float x = s.P.X, y = s.P.Y - 3.2f; if (x * x / (side * side) + y * y / 41 > 1) return null; float r = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x) * 5.1f; return r % 2.4f < 0.22f || MathF.Abs(a - MathF.Round(a)) < 0.06f ? new Mat(iron, 0.06f) : null; });
        // Carriages at the platform, red and cream, with their lamps on.
        var red = new Ramp(0x2C0C14, 0x6C1C20, 0xB83C30, 0xF07C54, 0xFFCC98);
        var cream = new Ramp(0x4C3C34, 0xA08868, 0xECD4A0, 0xFFFAE0);
        for (float z = 13.6f; z < 50; z += 9.4f)
        {
            float z0 = z;
            sp.Box(0.95f, rail + 0.75f, z, 3.45f, g + 2.55f, z + 9, s =>
            {
                float v = s.P.Y - g, u = MathF.Abs(s.N.X) > 0.5f ? s.P.Z - z0 : s.P.X - 0.95f;
                if (v > 2.42f || v is > 0.94f and < 1.02f) return new Mat(Brass, 0.3f);
                float w = u % 1.25f;
                if (v is > 1.16f and < 2.05f && w is > 0.24f and < 1.02f) return new Mat(new Ramp(0xC07830, 0xFFC868, 0xFFF4C0), 0.62f - MathF.Abs(w - 0.62f) * 0.3f, 1);
                return v < 0.98f ? new Mat(red, 0.08f) : new Mat(cream, 0.04f);
            });
            sp.Box(0.85f, g + 2.55f, z - 0.1f, 3.55f, g + 2.85f, z + 9.1f, Stuff.Plain(new Ramp(0x1C1C20, 0x44403C, 0x847864, 0xD4C498), 0.12f));
        }
        sp.Lamp(-2.2f, g + 3.4f, 6, 5, 0.2f, 0xFFD890, false);
        sp.Paint(hall);

        // The engine itself comes out at us: a black drum with brass about it.
        var front = sp.At(2.2f, rail, 12.4f);
        float m = sp.Scale(12.4f);
        var steel = new Ramp(0x080A0E, 0x1C2226, 0x3C4848, 0x788880, 0xDCDCB0);
        V2 P(float x, float y) => V(front.X + x * m, front.Y - y * m);
        Build.Poly(hall, (x, y) => steel[0.24f], P(-1.25f, 0.55f), P(1.25f, 0.55f), P(1.25f, 1.25f), P(-1.25f, 1.25f));
        for (int yy = (int)(-m * 1.02f); yy <= m * 1.02f; yy++) for (int xx = (int)(-m * 1.02f); xx <= m * 1.02f; xx++)
        {
            float d = MathF.Sqrt(xx * xx + yy * yy) / m, a = MathF.Atan2(yy, xx);
            if (d > 1.02f) continue;
            var c = P(0, 2.15f);
            hall.Set((int)c.X + xx, (int)c.Y + yy, d > 0.95f ? Brass[0.62f + MathF.Cos(a + 2.2f) * 0.3f] : d > 0.80f && MathF.Abs(MathF.Sin(a * 9)) > 0.985f - 0.02f / d ? steel[0.8f] : d is > 0.60f and < 0.64f ? steel[0.62f] : steel[0.34f + MathF.Cos(a + 2.4f) * 0.20f * d]);
        }
        foreach (var (x, y, r) in new[] { (0f, 2.15f, 0.10f), (0f, 3.36f, 0.28f), (-0.86f, 1.12f, 0.17f), (0.86f, 1.12f, 0.17f) }) { var c = P(x, y); for (int yy = (int)(-m * r); yy <= m * r; yy++) for (int xx = (int)(-m * r); xx <= m * r; xx++) { float d = MathF.Sqrt(xx * xx + yy * yy) / (m * r); if (d <= 1) hall.Set((int)c.X + xx, (int)c.Y + yy, d > 0.76f ? Brass[0.74f - yy / (m * r) * 0.2f] : r > 0.12f ? Tone.Mix(Tone.Rgb(0xFFFFF0), Tone.Rgb(0xFFD070), d) : Brass[0.8f]); } }
        for (int yy = 0; yy < m * 0.85f; yy++) { float t = yy / (m * 0.85f), half = m * (t > 0.8f ? 0.34f : 0.24f - 0.04f * t); for (int xx = (int)-half; xx <= half; xx++) { var c = P(-0.0f, 3.0f); if (t > 0.16f) hall.Set((int)(c.X + xx - m * 0.0f), (int)(c.Y - m * 0.55f - yy), t > 0.82f ? Brass[0.66f - xx / half * 0.2f] : steel[0.36f - xx / half * 0.24f]); } }
        Build.Poly(hall, (x, y) => ((x + y) % 7 < 2 ? red[0.7f] : red[0.44f]), P(-1.45f, 0.52f), P(1.45f, 0.52f), P(1.45f, 0.86f), P(-1.45f, 0.86f));
        foreach (float x in new[] { -0.95f, 0.95f }) { var c = P(x, 0.70f); for (int yy = (int)(-m * 0.16f); yy <= m * 0.16f; yy++) for (int xx = (int)(-m * 0.16f); xx <= m * 0.16f; xx++) if (xx * xx + yy * yy < m * m * 0.0256f) hall.Set((int)c.X + xx, (int)c.Y + yy, steel[0.62f - (xx + yy) / (m * 0.5f)]); }
        for (int i = -5; i <= 5; i++) Brush.Beam(hall, P(i * 0.13f, 0.52f), P(i * 0.24f, 0.10f), MathF.Max(1.4f, m * 0.05f), steel, 0.5f, -1, i + 9);
        var eye = P(0, 3.36f);
        e.Stir(new Flicker(new[] { (eye.X, eye.Y, m * 0.9f), (eye.X, eye.Y, m * 3f) }, 0xFFE8A0, 0.24f, 0.1f, 1.5f));
        var pipe = P(0, 4.4f);
        e.Stir(new Smoke(e, pipe.X, pipe.Y, 0xFFFFFF, 150, 40, 8, 40, 0.42f, 20));
        foreach (int q in new[] { -1, 1 }) { var c = P(q * 1.3f, 0.5f); e.Stir(new Smoke(e, c.X, c.Y, 0xFFFFFF, 26, q * 46, 5, 26, 0.40f, 16)); }
        e.Stir(new MistBanks(e, 7, front.Y - 14 * U, front.Y + 10 * U, 0xFFFFF4, 0.26f, 9, 44));

        // The clock hangs over the platform; people, trunks, a stall with buns.
        var cl = sp.At(-2.1f, g + 4.1f, 11);
        float cr = sp.Scale(11) * 0.62f;
        for (int y = 0; y < cl.Y - cr; y++) for (int x = -1; x <= 1; x++) hall.Set((int)cl.X + x, y, iron[0.3f]);
        for (int yy = (int)-cr; yy <= cr; yy++) for (int xx = (int)-cr; xx <= cr; xx++) { float d = MathF.Sqrt(xx * xx + yy * yy) / cr, a = MathF.Atan2(yy, xx) / (MathF.Tau / 12); if (d <= 1) hall.Set((int)cl.X + xx, (int)cl.Y + yy, d > 0.84f ? Brass[0.55f - (xx + yy) / cr * 0.2f] : d > 0.64f && MathF.Abs(a - MathF.Round(a)) < 0.09f ? Tone.Rgb(0x2C2420) : Tone.Rgb(0xFFF8DC)); }
        Brush.Beam(hall, cl, cl + V(cr * 0.34f, -cr * 0.24f), MathF.Max(1.6f, cr * 0.10f), Build.Iron, 0.2f, 1, 3); Brush.Beam(hall, cl, cl + V(-cr * 0.1f, -cr * 0.58f), MathF.Max(1.4f, cr * 0.08f), Build.Iron, 0.2f, 1, 3);
        var light = V(0.4f, -0.6f);
        const uint air = 0xD8BC90;
        void Trunk(float x, float z, float w, float h, uint c) { var p = sp.At(x, g, z); float q = sp.Scale(z); for (int y = 0; y < h * q; y++) for (int xx = 0; xx < w * q; xx++) hall.Set((int)p.X + xx, (int)p.Y - y, MathF.Abs(xx - w * q * 0.24f) < q * 0.03f || MathF.Abs(xx - w * q * 0.76f) < q * 0.03f ? Brass[0.6f] : Hue(c)[0.46f + (y > h * q * 0.86f ? 0.16f : 0) - xx / (w * q) * 0.12f]); }
        foreach (var (x, z, s, left) in new[] { (-0.8f, 26f, 5, false), (-2.9f, 21f, 8, false), (-0.3f, 18.5f, 12, true), (-3.1f, 14f, 15, true), (6.2f, 16f, 18, true), (7.0f, 13f, 21, true), (-1.0f, 32f, 24, true), (5.8f, 24f, 27, false) }) Person(e, sp, hall, x, g, z, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)(1 + s % 2)), light, 0.50f, left, air, 0.04f + z * 0.010f, f => { if (s % 3 == 0) f.Walk(0.3f, cloak: false); else f.Side(wave: s == 8); });
        Trunk(-3.5f, 9.2f, 0.9f, 0.5f, 0x8C5430); Trunk(-3.4f, 9.1f, 0.6f, 0.95f, 0x4C6C54);
        if (e.Friend is { } friend) Person(e, sp, hall, -0.80f, g, 7.0f, friend, light, 0.54f, true, air, 0.03f, f => f.Side(carry: true, what: 0xE0A050));
        Person(e, sp, hall, -1.80f, g, 6.9f, e.Look, light, 0.54f, false, air, 0.03f, f => f.Side());
        Trunk(-2.95f, 6.8f, 0.62f, 0.42f, 0xA04C3C); Trunk(-0.28f, 6.9f, 0.5f, 0.36f, 0x5C6CA0);
        // Sun falls through the glass in long bars.
        hall.Over((x, y, was) => { float a = x * 0.80f + y * 0.60f, ray = N.V(a / (30 * U), 0.5f, 8) * N.Smooth(e.Y(0.9f), e.Y(0.3f), y); return ray > 0.5f ? V3.Min(V3.One, was + Tone.Rgb(0xFFE8B0) * (ray - 0.5f) * 0.34f) : was; });
        e.Stir(new Motes(e, 70, e.X(0.05f), e.Y(0.15f), e.X(0.75f), e.Y(0.85f), (_, _) => 0.8f, 0xFFF4C8));
        e.Stir(new Birds(e, 5, e.X(0.40f), e.Y(0.24f), 60 * U, 0x4C4C44));

        var close = e.Sheet(1);
        var dark = new Ramp(0x0A0E10, 0x1A2422, 0x344840, 0x6C8468, 0xD8D8A0);
        for (int y = 0; y < H; y++) { float half = (13 + 9 * N.Smooth(0.72f, 1, (float)y / H)) * U; for (int x = (int)-half; x <= half; x++) close.Set((int)e.X(0.035f) + x, y, dark[0.36f + x / half * 0.22f + (MathF.Abs((x / half * 3) % 1) < 0.2f ? 0.08f : 0)]); }
        for (float t = 0; t < 1; t += 0.002f) { float a = t * MathF.PI / 2; var p = V(e.X(0.05f) + (1 - MathF.Cos(a)) * 110 * U, e.Y(0.36f) - MathF.Sin(a) * 120 * U); for (int k = 0; k < 6 * U; k++) for (int j = 0; j < 3; j++) close.Set((int)p.X + j, (int)p.Y + k, dark[0.5f]); }
        for (float a = 0; a < 12; a += 0.02f) { float r = (30 - a * 2.2f) * U; if (r > 0) for (int k = 0; k < 3 * U; k++) close.Set((int)(e.X(0.05f) + 40 * U + MathF.Cos(a) * r), (int)(e.Y(0.24f) + MathF.Sin(a) * r) + k, dark[0.46f]); }
        Brush.Sink(close, e.Y(0.92f), H, 0x0C1012, 0.4f);
    }

    // ───────────────────────── Fondue in the snow ─────────────────────────

    static void SnowInn(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.56f);
        var glow = V(0.7f, -0.4f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x182458, 0x34407C, 0x6460A0, 0xAC80AC, 0xF0A4A4, 0xFFC8A0), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.26f), 90, rng);
        Brush.Streaks(sky, e.Y(0.14f), e.Y(0.44f), new Ramp(0x44488C, 0x9470A8, 0xF09CA0, 0xFFD0AC), 9, 0.30f, 1, 200 * U, 8 * U);
        var peaks = e.Sheet(0.04f);
        // The last light is only on the tops now.
        var snowLit = new Ramp(0x54649C, 0x8C8CBC, 0xE0A0B0, 0xFFB898, 0xFFE4C4);
        Brush.Peaks(peaks, Brush.Range(hz + 6 * U, 21, 0.55f, (e.X(0.04f), 110 * U, 150 * U), (e.X(0.22f), 172 * U, 170 * U), (e.X(0.38f), 122 * U, 130 * U), (e.X(0.54f), 92 * U, 120 * U), (e.X(0.72f), 138 * U, 150 * U), (e.X(0.93f), 160 * U, 170 * U)), hz + 10 * U, new Ramp(0x2C3468, 0x54548C, 0x9C7CA0, 0xE8A49C), snowLit, glow, 9, hz - 30 * U, 36 * U, 0.46f);
        Brush.Haze(peaks, hz - 40 * U, hz + 12 * U, 0x7C84B8, 0.55f, 4, 0.5f);
        var white = new Ramp(0x24346C, 0x4C64A0, 0x8CA4D4, 0xD4DCF4, 0xFFF4EC);
        var fir = new Ramp(0x0C1838, 0x182C4C, 0x2C4C60, 0x5C7C80);
        var mid = e.Sheet(0.12f);
        Brush.Slope(mid, x => hz - 2 * U + (N.F(x / (90 * U), 1, 5, 3) - 0.5f) * 26 * U, H, white, (x, y) => 0.44f + (N.F(x / (50 * U), y / (12 * U), 5, 3) - 0.5f) * 0.4f, rng, 3, 9, 0.06f);
        for (int i = 0; i < 60; i++) { float x = R() * W; Brush.Spruce(mid, x, hz + (4 + 16 * R()) * U, (26 + 34 * R()) * U, fir, glow, i, 0.5f, white, 0.23f); }
        // Lights of a village, far down.
        for (int i = 0; i < 26; i++) { float x = e.X(0.36f) + (R() + R() - 1) * 60 * U, y = hz + (18 + 9 * R()) * U; for (int k = 0; k < 2 * U; k++) for (int j = 0; j < 2 * U; j++) mid.Set((int)x + j, (int)y + k, Tone.Rgb(0xFFD070)); }

        // The inn: dark logs under a thick white roof, every window alight, a terrace in front of it.
        var inn = e.Sheet(0.35f);
        const float g = -1.45f;
        var sp = new Space(e, e.X(0.40f), hz, 360 * U) { Sky = 0.20f, Up = 0.12f, Corners = 0.16f, CornerReach = 0.8f, Air = 0x6474A8, Far = 60 };
        var log = new Ramp(0x140C1C, 0x34202C, 0x6C4038, 0xB4744C, 0xFFC884);
        var snow = Stuff.Plain(new Ramp(0x2C3C74, 0x6078B0, 0xACBCE4, 0xF4F4FF), 0.22f, 0.16f, 3);
        sp.Pane(new(-20, g, 2), new(40, 0, 0), new(0, 0, 30), s => { float path = MathF.Abs(s.P.X + 1.2f + MathF.Sin(s.P.Z * 0.6f) * 0.5f); return new Mat(new Ramp(0x2C3C74, 0x6078B0, 0xACBCE4, 0xF4F4FF), 0.12f + (N.F(s.U * 1.4f, s.V * 1.4f, 5, 4) - 0.5f) * 0.4f - (path < 0.8f ? 0.10f : 0)); });
        var glass = Stuff.Glow(new Ramp(0xC87830, 0xFFC460, 0xFFF0B4), 0.6f);
        Func<Spot, Mat?> Wall(char face) => s =>
        {
            float u = face == 'f' ? s.P.X - 1.9f : s.P.Z - 7.2f, v = s.P.Y - g, w = (u + 0.1f) % 1.75f;
            float fl = v < 2.6f ? v : v - 2.6f;
            if (w is > 0.45f and < 1.35f && fl is > 0.85f and < 1.95f) return w is > 0.86f and < 0.94f || fl is > 1.4f and < 1.47f ? new Mat(log, 0.2f) : glass(s);
            if (w is > 0.16f and < 1.64f && fl is > 0.78f and < 2.0f) return new Mat(Hue(0x3C7058), 0.14f + ((fl * 9) % 1 < 0.3f ? -0.1f : 0));
            if (v is > 2.45f and < 2.62f) return new Mat(log, 0.26f);
            return Stuff.Logs(log, 0.26f, 5, 0.06f)(s);
        };
        sp.Box(1.9f, g, 7.2f, 10.5f, g + 4.9f, 13.6f, s => MathF.Abs(s.N.Z) > 0.5f ? Wall('f')(s) : Wall('s')(s));
        // The gable looks at us.
        sp.Pane(new(1.9f, g + 4.9f, 7.2f), new(8.6f, 0, 0), new(0, 2.6f, 0), s => s.V > 2.6f * (1 - MathF.Abs(s.U - 4.3f) / 4.3f) ? null : MathF.Abs(s.U - 4.3f) < 0.5f && s.V is > 0.5f and < 1.5f ? glass(s) : Stuff.Logs(log, 0.26f, 6, 0.06f)(s));
        foreach (int q in new[] { -1, 1 }) for (int k = 0; k < 2; k++) sp.Pane(new(6.2f + q * 5.3f, g + 4.35f + k * 0.34f, 6.1f - k * 0.05f), new(0, 0, 8.4f), new(-q * 5.3f, 3.2f, 0), k == 0 ? Stuff.Boards(log, 0.3f, false, 3, 0.1f) : snow);
        foreach (int q in new[] { -1, 1 }) sp.Pane(new(6.2f + q * 5.3f, g + 4.35f, 6.08f), new(-q * 5.3f, 3.2f, 0), new(0, 0.36f, 0), snow);
        sp.Box(7.6f, g + 6, 9.4f, 8.4f, g + 8.7f, 10.2f, Stuff.Stones(Build.Stone, 0.2f, 0.36f, 3, 0.08f)); sp.Box(7.5f, g + 8.7f, 9.3f, 8.5f, g + 8.95f, 10.3f, snow);
        // The balcony, and the terrace with its rail.
        sp.Box(1.7f, g + 2.5f, 6.2f, 10.5f, g + 2.62f, 7.2f, Stuff.Boards(log, 0.2f, true, 7, 0.16f));
        sp.Pane(new(1.7f, g + 2.62f, 6.2f), new(8.8f, 0, 0), new(0, 0.75f, 0), s => s.V > 0.66f || (s.U % 0.26f) < 0.13f ? new Mat(log, 0.2f) : null);
        sp.Box(-2.2f, g, 4.0f, 10.5f, g + 0.18f, 7.2f, Stuff.Boards(log, 0.24f, false, 9, 0.2f));
        foreach (float x in new[] { 1.75f, 4.6f, 7.4f }) sp.Box(x, g, 6.2f, x + 0.16f, g + 2.5f, 6.36f, Stuff.Plain(log, 0.14f));
        for (float x = 2.3f; x < 9; x += 1.75f) sp.Lamp(x + 0.9f, g + 1.4f, 6.4f, 3.8f, 0.34f, 0xFFB458, false);
        sp.Lamp(-0.1f, g + 1.45f, 4.9f, 5.5f, 0.70f, 0xFFB050, true); sp.Lamp(-2.0f, g + 1.7f, 6.9f, 3.6f, 0.34f, 0xFFB050, false);
        // The table, with a pot over a small flame.
        sp.Box(-0.62f, g + 0.88f, 4.55f, 0.72f, g + 0.95f, 5.35f, Stuff.Boards(log, 0.2f, true, 12, 0.26f));
        foreach (float x in new[] { -0.55f, 0.57f }) sp.Box(x, g + 0.18f, 4.9f, x + 0.09f, g + 0.88f, 5.0f, Stuff.Plain(log, 0.14f));
        foreach (float x in new[] { -1.55f, 1.0f }) { sp.Box(x, g + 0.55f, 4.6f, x + 0.62f, g + 0.61f, 5.3f, Stuff.Boards(log, 0.2f, true, 14, 0.2f)); sp.Box(x + 0.26f, g + 0.18f, 4.9f, x + 0.36f, g + 0.55f, 5.0f, Stuff.Plain(log, 0.14f)); }
        sp.Drum(0.05f, 4.95f, 0.19f, g + 1.07f, g + 1.26f, s => s.N.Y > 0.5f && s.U * s.U + s.V * s.V < 0.026f ? new Mat(Hue(0xFFD860), 0.4f, 0.6f) : new Mat(Hue(0xC8402C), 0.12f), 0.22f);
        sp.Drum(0.05f, 4.95f, 0.10f, g + 0.95f, g + 1.07f, Stuff.Glow(new Ramp(0xFF9030, 0xFFE8A0), 0.6f), -1, false);
        sp.Paint(inn);
        const uint air = 0x34406C;
        float q2 = sp.Scale(4.95f);
        if (e.Friend is { } friend) { var p = sp.At(1.28f, g + 0.61f, 4.95f); sp.Stand(inn, 4.6f, s => new Figure(s, friend, p.X, p.Y, q2 * 0.0318f, V(-0.8f, -0.2f), 0.52f, air, 0.05f, left: true).Sit(mug: true)); }
        { var p = sp.At(-1.22f, g + 0.61f, 4.95f); sp.Stand(inn, 4.6f, s => new Figure(s, e.Look, p.X, p.Y, q2 * 0.0318f, V(0.8f, -0.2f), 0.52f, air, 0.05f).Sit(mug: true)); }
        HangLantern(e, sp, inn, -2.0f, g + 1.75f, 6.6f, 0.34f, 0.1f);
        var post = sp.At(-2.0f, g + 1.95f, 6.6f);
        Brush.Beam(inn, sp.At(-2.2f, g, 6.6f), sp.At(-2.2f, g + 2.15f, 6.6f), sp.Scale(6.6f) * 0.10f, log, 0.4f, 1, 3); Brush.Beam(inn, sp.At(-2.24f, g + 2.1f, 6.6f), sp.At(-1.85f, g + 2.1f, 6.6f), sp.Scale(6.6f) * 0.08f, log, 0.5f, -1, 3);
        var pot = sp.At(0.05f, g + 1.28f, 4.95f);
        e.Stir(new Smoke(e, pot.X, pot.Y, 0xFFF4E0, 60, 12, 2, 10, 0.28f));
        e.Stir(new Flicker(new[] { (pot.X, pot.Y + 12 * U, 14 * U), (pot.X, pot.Y, 86 * U) }, 0xFFA848, 0.22f, 0.3f, 4));
        var chimney = sp.At(8, g + 9, 9.8f);
        e.Stir(new Smoke(e, chimney.X, chimney.Y, 0xC8C0DC, 90, 40, 4, 20, 0.34f, 18));

        var front = e.Sheet(1);
        var dark = new Ramp(0x080E24, 0x101E3C, 0x1E3850, 0x44687C);
        var rime = new Ramp(0x142450, 0x2C447C, 0x5C7CB4, 0xA8BCE0);
        Brush.Spruce(front, e.X(0.045f), e.Y(1.05f), 330 * U, dark, glow, 71, 0.24f, rime, 0.23f);
        Brush.Spruce(front, e.X(0.145f), e.Y(1.06f), 170 * U, dark, glow, 74, 0.26f, rime, 0.25f);
        Brush.Spruce(front, e.X(0.975f), e.Y(1.07f), 210 * U, dark, V(-0.7f, -0.4f), 77, 0.26f, rime, 0.24f);
        float Edge(float x) => e.Y(0.965f) - 26 * U * N.Smooth(0.34f, 0, x / W) - 20 * U * N.Smooth(0.76f, 1, x / W) + (N.V(x / (44 * U), 3, 7) - 0.5f) * 9 * U;
        Brush.Slope(front, Edge, H, white, (x, y) => 0.42f - (y - Edge(x)) / (90 * U) + (N.F(x / (30 * U), y / (7 * U), 3, 3) - 0.5f) * 0.3f, rng, 4, 11, 0.05f);
        e.Stir(new Falling(e, 60, new uint[] { 0xFFFFFF, 0xE0E8FF, 0xFFE8D8 }, 17, 7, 9, 3));
    }

    // ───────────────────────── Under the aqueduct ─────────────────────────

    static void Aqueduct(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.56f);
        var toSun = V(-0.65f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x4084CC, 0x68A8E0, 0xA8D0EC, 0xE0ECE4, 0xFFF4D0), 5, 0.04f);
        Brush.Cumulus(sky, e.X(-0.05f), e.X(0.46f), hz - 34 * U, e.Y(0.05f), new Ramp(0x94B4D8, 0xBCD0E4, 0xF0F0E8, 0xFFFFF8), new V3(-0.6f, -0.7f, 0.4f), 25, 20 * U);
        Brush.Cumulus(sky, e.X(0.70f), e.X(1.1f), hz - 30 * U, e.Y(0.14f), new Ramp(0x94B4D8, 0xBCD0E4, 0xF0F0E8, 0xFFFFF8), new V3(-0.6f, -0.7f, 0.4f), 45, 16 * U);
        var far = e.Sheet(0.05f);
        Brush.Slope(far, Brush.Ridge(hz - 26 * U, 24 * U, 170 * U, 5), H, new Ramp(0x7C9CB8, 0x9CB4B8, 0xD0D4B4), (x, y) => 0.42f + (N.F(x / (30 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        Brush.Slope(far, Brush.Ridge(hz - 6 * U, 13 * U, 120 * U, 11), H, new Ramp(0x5C8468, 0x84A464, 0xC8CC7C, 0xF4E8A8), (x, y) => 0.44f + (N.F(x / (24 * U), y / (6 * U), 4, 3) - 0.5f) * 0.6f, rng, 3, 7, 0.14f);
        var olive = new Ramp(0x2C3C34, 0x54644C, 0x8C9870, 0xD0D0A0, 0xF8F4D0);
        for (int i = 0; i < 90; i++) { float y = hz + 34 * U * R(); Brush.FarTree(far, R() * W, y, (5 + 7 * (y - hz) / (34 * U)) * U, olive.Through(0xD8DCC0, 0.24f), toSun, rng); }
        foreach (var (x, h) in new[] { (0.09f, 34f), (0.11f, 44f), (0.88f, 40f), (0.90f, 30f) }) Brush.Spruce(far, e.X(x), hz + 14 * U, h * U, new Ramp(0x1C3434, 0x34503C, 0x748450, 0xD8D088), toSun, (int)(x * 99), 0, null, 0.09f);

        // Three rows of arches, one on the other, from hill to hill.
        var bridge = e.Sheet(0.16f);
        var stone = new Ramp(0x4C3834, 0x8C6C50, 0xC8A070, 0xF4D49C, 0xFFF4D0);
        float top = e.Y(0.125f);
        float Valley(float x) { float u = (x - e.X(0.52f)) / (W * 0.5f); return hz + 74 * U - 190 * U * MathF.Pow(MathF.Abs(u), 3.2f); }
        var tiers = new[] { (Y0: 10f, Y1: 40f, Bay: 21f, Pier: 0.30f), (Y0: 47f, Y1: 118f, Bay: 63f, Pier: 0.24f), (Y0: 126f, Y1: 270f, Bay: 63f, Pier: 0.26f) };
        bool Solid(float x, float y, out float rim)
        {
            rim = 9;
            float v = (y - top) / U;
            foreach (var t in tiers)
            {
                if (v < t.Y0 || v > t.Y1) continue;
                float u = (x - e.X(0.52f)) / U / t.Bay + 100.5f, f = MathF.Abs(u - MathF.Floor(u) - 0.5f) * 2, r = 1 - t.Pier, half = t.Bay * r / 2, into = v - t.Y0;
                float d = into < half ? MathF.Sqrt(f * t.Bay / 2 * (f * t.Bay / 2) + (half - into) * (half - into)) : f * t.Bay / 2;
                rim = d - half;
                return d > half;
            }
            return v >= 0;
        }
        Brush.Masonry(bridge, 0, (int)top, W, H, (x, y) => y < Valley(x) + 6 * U && Solid(x, y, out _), stone, (x, y) =>
        {
            Solid(x, y, out float rim);
            float v = (y - top) / U;
            bool ledge = v is < 3 or (> 42 and < 46) or (> 120 and < 125);
            return 0.54f + (rim < 3.4f ? 0.12f : 0) + (ledge ? 0.16f : 0) - v / 900 + (N.F(x / (26 * U), y / (40 * U), 5, 3) - 0.5f) * 0.24f;
        }, 41, 6 * U, 12 * U, 0.2f, -1);
        // The inside of every arch on its shady side.
        for (int y = (int)top; y < H; y++) for (int x = 0; x < W; x++) { if (y > Valley(x) + 4 * U || Solid(x, y, out _)) continue; bool sideways = false; for (int k = 1; k <= 5 && !sideways; k++) sideways = Solid(x - k * U * 1.3f, y - k * U * 0.5f, out _); if (sideways) bridge.Set(x, y, stone[0.16f + 0.10f * N.V(x / 3f, y / (5 * U), 3)]); }
        for (int i = 0; i < 40; i++) { float x = R() * W, y = top + (R() < 0.5f ? 44 : 122) * U; if (Solid(x, y + 4 * U, out _)) Brush.Clump(bridge, x, y - 2 * U, (4 + 5 * R()) * U, (3 + 5 * R()) * U, olive, toSun, rng, 0.3f, 0, 1, 0.7f); }
        e.Stir(new Birds(e, 9, e.X(0.60f), e.Y(0.34f), 110 * U, 0x5C6470));

        // The river goes through under it, green and quick.
        var land = e.Sheet(0.28f);
        var grass = new Ramp(0x1C4430, 0x3C7438, 0x7CA848, 0xC4D868, 0xF4F8A8);
        float River(float y) { float d = (y - hz) / (H - hz); return e.X(0.70f) - 90 * U * d * d + MathF.Sin(d * 5) * 14 * U; }
        land.Each(0, (int)hz, W, H, (x, y) =>
        {
            float brow = Valley(x) - 2 * U + (N.V(x / (30 * U), 3, 5) - 0.5f) * 8 * U;
            if (y < brow) return null;
            float d = (y - hz) / (H - hz), off = MathF.Abs(x - River(y)) / ((16 + 74 * d) * U);
            if (off < 1 && y > hz + 58 * U)
            {
                float w = N.F(x / ((8 + 30 * d) * U), y / ((1 + 4 * d) * U), 7, 3);
                return off > 0.93f ? stone[0.4f] : w > 0.66f ? Tone.Rgb(0xF4FFF4) : new Ramp(0x1C5C64, 0x3C9490, 0x84CCB4, 0xE0F8DC)[0.40f + (w - 0.5f) * 1.2f - off * 0.12f];
            }
            return grass[0.56f - d * 0.10f + (N.F(x / (26 * U), y / (7 * U), 8, 3) - 0.5f) * 0.5f];
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 50).Select(_ => { float y = hz + (60 + 110 * R()) * U; return (River(y) + (R() - 0.5f) * 90 * U, y); }), 0xFFFFFF, 1, 1.7f, 3));
        foreach (var (x, y, s) in new[] { (0.18f, 0.72f, 17f), (0.28f, 0.70f, 13f), (0.90f, 0.72f, 18f), (0.96f, 0.76f, 21f), (0.07f, 0.76f, 21f) })
        {
            float fx = e.X(x), fy = e.Y(y);
            Brush.Beam(land, V(fx, fy), V(fx + 3 * U, fy - s * 1.2f * U), s * 0.26f * U, new Ramp(0x2C2020, 0x5C4838, 0x94805C, 0xD8C890), 0.5f, -1, 3);
            Brush.Crown(land, fx, fy - s * 1.7f * U, s * 1.2f * U, s * 0.9f * U, olive, toSun, rng, 0.34f, 0, 1, 9);
        }
        var mid = e.Sheet(0.5f);
        float Bank(float x) => e.Y(0.80f) + 9 * U * MathF.Sin(x / (120 * U)) + (N.V(x / (40 * U), 3, 5) - 0.5f) * 6 * U + 90 * U * N.Smooth(0.56f, 0.74f, x / W);
        Brush.Slope(mid, Bank, H, grass, (x, y) => 0.66f - (y - Bank(x)) / (150 * U) * 0.3f + (N.F(x / (26 * U), y / (7 * U), 8, 3) - 0.5f) * 0.36f, rng, 2, 6, 0.12f);
        Brush.Grass(mid, x => Bank(x) + 2 * U, H, 5 * U, 13 * U, grass, (x, y) => 0.72f - (y - Bank(x)) / (150 * U) * 0.3f + (N.V(x / (20 * U), y / (9 * U), 6) - 0.5f) * 0.3f, rng, 0.14f, 0.45f);
        Picnic(mid, V(e.X(0.470f), e.Y(0.875f)), 1.1f * U, Hue(0x3C78B0));
        if (e.Friend is { } friend) new Figure(mid, friend, e.X(0.515f), e.Y(0.868f), U * 1.50f, toSun, 0.56f, 0xA8C0A8, 0.04f, left: true).Sit(mug: true);
        new Figure(mid, e.Look, e.X(0.370f), e.Y(0.868f), U * 1.50f, toSun, 0.56f, 0xA8C0A8, 0.04f).Sit(mug: true);

        var front = e.Sheet(1);
        var dark = new Ramp(0x0C2020, 0x1C3828, 0x44602F, 0x94A050, 0xF0E48C);
        Oak(e, front, V(e.X(-0.05f), e.Y(0.98f)), 400 * U, new Ramp(0x140E14, 0x34241E, 0x6C5038, 0xB4946C), new Ramp(0x14281C, 0x2C4C28, 0x6C8440, 0xC0C068, 0xF8F0B0), rng, toSun, 1.0f, 1, 0.9f, 0.1f, 0.7f);
        Verge(e, front, dark, toSun, (0.30f, 40), (0.70f, 40), 22, 56, 60, 0x0C1C1C, Hue(0xE83C30), Hue(0xF8D040), Hue(0x7C70D0));
    }
}
