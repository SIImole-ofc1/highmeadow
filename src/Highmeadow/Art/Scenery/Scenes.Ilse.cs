using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Journeys with Ilse: eleven places with a great deal of sky, or with none at all.</summary>
public static partial class Scenery
{
    // ───────────────────────── The great telescope ─────────────────────────

    static void Telescope(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var sky = e.Sheet(0);
        Brush.Sky(sky, H, new Ramp(0x080C2C, 0x101A4C, 0x1C2C6C, 0x3C4890, 0x6C6CA8), 5, 0.05f);
        Brush.Stars(sky, H, (int)(700 * W / 668f), rng);
        Galaxy(e, sky, V(e.X(0.45f), H), V(e.X(0.66f), -60 * U), H + 100, 80, 1.2f, 0x6C70C8, 0xF4E0D8);
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => (e.X(0.42f + 0.3f * R()), e.Y(0.6f * R()))), 0xFFFFFF, 1, 1.2f, 1, 3));
        e.Stir(new Shooting(e, W, H * 0.5f, 0xF4F8FF));

        // The dome stands open: a slit from the sill to the top, ribs to both sides of it.
        var room = e.Sheet(0.3f);
        var copper = new Ramp(0x080C18, 0x142430, 0x28444C, 0x4C7470, 0x98B898);
        var brick = new Ramp(0x100C1C, 0x2C2034, 0x543C48, 0x906858, 0xE0AC78);
        var cx = e.X(0.555f);
        float sill = e.Y(0.56f), slit = 82 * U;
        room.Each(0, 0, W, (int)sill, (x, y) =>
        {
            float v = (sill - y) / (e.Y(0.62f)), lean = (1 - v * 0.42f), u = (x - cx) / lean;
            if (MathF.Abs(u) < slit) return null;
            float a = u / (118 * U) * (0.8f + v * 0.5f), rib = MathF.Abs(a - MathF.Round(a)), ring = MathF.Abs(v * 5 - MathF.Round(v * 5));
            float lit = 0.34f + 0.30f * MathF.Exp(-(MathF.Abs(u) - slit) / (60 * U)) - v * 0.12f;
            if (MathF.Abs(u) < slit + 9 * U) return Brass[0.40f + (u > 0 ? -0.12f : 0.12f) + v * 0.1f];
            return copper[lit + (rib < 0.035f ? 0.18f : rib < 0.06f ? -0.10f : 0) + (ring < 0.04f ? 0.14f : 0) + (N.F(x / (30 * U), y / (12 * U), 5, 3) - 0.5f) * 0.14f];
        });
        // Below it the round wall: books, charts, lamps.
        const float g = -1.55f;
        var sp = new Space(e, cx, e.Y(0.47f), 345 * U) { Sky = 0.11f, Up = 0.06f, Corners = 0.16f, CornerReach = 0.7f, Air = 0x18204C, Far = 60 };
        var wood = new Ramp(0x120A12, 0x34201C, 0x6C4428, 0xAC7840, 0xF0BC74);
        sp.Pane(new(-9, g, 1.5f), new(18, 0, 0), new(0, 0, 9.5f), s =>
        {
            // A star map let into the floor.
            float x = s.P.X, z = s.P.Z - 6.4f, r = MathF.Sqrt(x * x + z * z), a = MathF.Atan2(z, x);
            if (MathF.Abs(r - 3.2f) < 0.05f || MathF.Abs(r - 2.9f) < 0.03f || r is < 3.2f and > 2.9f && MathF.Abs(a * 12 / MathF.PI - MathF.Round(a * 12 / MathF.PI)) < 0.05f) return new Mat(Brass, 0.12f);
            if (r < 2.9f) return N.H((int)(s.U * 9), (int)(s.V * 9), 5) > 0.965f && MathF.Abs(s.U * 9 % 1 - 0.5f) + MathF.Abs(s.V * 9 % 1 - 0.5f) < 0.42f ? new Mat(Brass, 0.4f) : new Mat(new Ramp(0x0C1030, 0x1C2858, 0x3C4C88, 0x8C98C0), 0.10f + (N.F(s.U, s.V, 5, 3) - 0.5f) * 0.2f);
            return Stuff.Boards(wood, 0.22f, false, 3, 0.06f)(s);
        });
        var covers = new[] { Hue(0x7C3430), Hue(0x34587C), Hue(0x3C6C50), Hue(0xA07C34), Hue(0x5C4474) };
        for (int i = -4; i <= 4; i++)
        {
            float a0 = (i - 0.5f) * 0.27f, a1 = (i + 0.5f) * 0.27f, rr = 9.6f;
            V3 A(float a) => new(MathF.Sin(a) * rr, g, MathF.Cos(a) * rr + 0.6f);
            var p = A(a0);
            var q = A(a1);
            sp.Pane(p, q - p, new(0, 2.02f, 0), MathF.Abs(i) is 1 or 3 ? Stuff.Books(wood, covers, 0.42f, i + 9, 0.04f) : MathF.Abs(i) == 2 ? s => MathF.Abs(s.U - 1.25f) < 0.85f && s.V is > 0.5f and < 1.7f ? new Mat(new Ramp(0x5C4838, 0xB09468, 0xF0DCA8), MathF.Abs(MathF.Sqrt(MathF.Pow(s.U - 1.25f, 2) + MathF.Pow(s.V - 1.1f, 2)) - 0.42f) < 0.02f || N.H((int)(s.U * 20), (int)(s.V * 20), i) > 0.95f ? -0.3f : 0.06f) : new Mat(brick, 0.06f) : Stuff.Stones(brick, 0.2f, 0.42f, i + 20, 0.04f));
            sp.Box(p.X - 0.07f, g, p.Z - 0.1f, p.X + 0.07f, g + 2.1f, p.Z, Stuff.Plain(wood, 0.1f), false);
        }
        // The iron stand it turns on, and a desk with papers.
        var iron = new Ramp(0x0C0E1C, 0x242838, 0x4C5464, 0x949CA0, 0xF0ECD0);
        sp.Drum(0.10f, 7.0f, 0.95f, g, g + 0.32f, Stuff.Plain(iron, 0.10f), 0.80f); sp.Drum(0.10f, 7.0f, 0.42f, g + 0.32f, g + 1.7f, Stuff.Plain(iron, 0.10f), 0.24f); sp.Drum(0.10f, 7.0f, 0.36f, g + 1.7f, g + 2.0f, Stuff.Plain(Brass, 0.0f));
        sp.Box(-3.9f, g + 0.74f, 5.0f, -2.3f, g + 0.82f, 5.9f, Stuff.Boards(wood, 0.2f, true, 9, 0.16f)); foreach (float x in new[] { -3.85f, -2.42f }) sp.Box(x, g, 5.1f, x + 0.08f, g + 0.74f, 5.8f, Stuff.Plain(wood, 0.1f));
        sp.Box(-3.6f, g + 0.82f, 5.2f, -2.9f, g + 0.84f, 5.7f, Stuff.Plain(new Ramp(0x8C7858, 0xE8D8A8, 0xFFFCE8), 0.2f));
        sp.Lamp(-2.7f, g + 1.3f, 5.3f, 5.6f, 0.62f, 0xFFB860, true); sp.Lamp(3.6f, g + 1.7f, 7.4f, 5.4f, 0.46f, 0xFFB860, false); sp.Lamp(0.4f, 2.2f, 5.6f, 8, 0.24f, 0x90A8F0, false);
        sp.Paint(room);
        HangLantern(e, sp, room, 3.6f, g + 1.95f, 7.4f, 0.34f, 0.3f);
        var lamp = sp.At(-2.7f, g + 1.02f, 5.4f);
        Dome(room, lamp.X, lamp.Y - 6 * U, 9 * U, 9 * U, new Ramp(0x1C5C44, 0x4CA878, 0xC8F0B0), V(0, 0.4f), 0.6f); Brush.Beam(room, V(lamp.X, lamp.Y + 9 * U), V(lamp.X, lamp.Y - 6 * U), 2 * U, Brass, 0.5f, 1, 3);
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y, 70 * U) }, 0xFFB050, 0.18f, 0.15f, 2));

        // The telescope: brass tubes one inside the other, pointing out through the slit.
        var tube = e.Sheet(0.34f);
        var pivot = sp.At(0.10f, g + 2.15f, 7.0f);
        var dir = V2.Normalize(V(0.20f, -1));
        var side = V(-dir.Y, dir.X);
        void Barrel(float a, float b, float r0, float r1, Ramp c, float tone)
        {
            for (float t = a; t < b; t += 0.45f) { float q = (t - a) / (b - a), r = r0 + (r1 - r0) * q; var m = pivot + dir * t; for (float s = -r; s <= r; s += 0.45f) { float u = s / r; tube.Set((int)(m.X + side.X * s), (int)(m.Y + side.Y * s), c[tone + 0.34f * MathF.Exp(-MathF.Pow((u + 0.42f) * 3.4f, 2)) - u * 0.24f - (q < 0.03f || q > 0.97f ? 0.2f : 0)]); } }
        }
        Barrel(-78 * U, -46 * U, 8 * U, 9 * U, Brass, 0.44f); Barrel(-90 * U, -78 * U, 5 * U, 6 * U, iron, 0.40f);
        Barrel(-46 * U, 40 * U, 17 * U, 17 * U, new Ramp(0x140C1C, 0x3C2030, 0x74383C, 0xB06850, 0xF0B880), 0.42f);
        Barrel(40 * U, 128 * U, 21 * U, 23 * U, Brass, 0.42f); Barrel(128 * U, 138 * U, 28 * U, 28 * U, Brass, 0.5f);
        foreach (float t in new[] { -46f, -6f, 40f }) Barrel((t - 4) * U, (t + 4) * U, 21 * U, 21 * U, Brass, 0.54f);
        Props.Gear(tube, pivot.X + 2 * U, pivot.Y, 25 * U, 24, Brass, V(-0.5f, -0.6f), 0.1f, 0.46f, 6);
        // Steps up to the eyepiece, and the two of them.
        var near = e.Sheet(0.45f);
        var eye = pivot - dir * 90 * U;
        const uint air = 0x1C2450;
        float k = 1.40f * U;
        var stand = V(eye.X - 25 * U, eye.Y + 74 * U);
        for (int s = 0; s < 2; s++) Brush.Planks(near, (int)(stand.X - (34 - s * 12) * U), (int)(stand.Y + (12 - s * 11) * U), (int)(stand.X + (26 - s * 4) * U), (int)(stand.Y + (24 - s * 11) * U), wood, (_, yy) => yy < stand.Y + (15 - s * 11) * U ? 0.66f : 0.36f, s, 5 * U, false);
        Two(e, near, stand.X, stand.Y + 1 * U, k, V(0.5f, -0.6f), 0.50f, air, 0.08f, f => f.Side(), f => f.Side(wave: true), 44, 17, true);
        e.Stir(new Motes(e, 40, e.X(0.35f), e.Y(0.2f), e.X(0.75f), e.Y(0.85f), (_, _) => 0.7f, 0xC0D0FF));

        // Close by: a globe of the sky, and books in heaps.
        var front = e.Sheet(1);
        var globe = V(e.X(0.095f), e.Y(0.80f));
        var night = new Ramp(0x060818, 0x101A44, 0x24387C, 0x5C74B4, 0xC0D0F0);
        float gr = 56 * U;
        for (int y = (int)-gr; y <= gr; y++) for (int x = (int)-gr; x <= gr; x++) { float u = x / gr, v = y / gr, d = u * u + v * v; if (d > 1) continue; float zz = MathF.Sqrt(1 - d), lon = MathF.Atan2(u, zz) * 3.4f + v * 0.8f, lat = MathF.Asin(v) * 3.4f; front.Set((int)globe.X + x, (int)globe.Y + y, N.H((int)MathF.Floor(lon * 7), (int)MathF.Floor(lat * 7), 4) > 0.955f ? Brass[0.9f] : MathF.Abs(lon - MathF.Round(lon)) < 0.03f || MathF.Abs(lat - MathF.Round(lat)) < 0.03f ? night[0.56f + u * 0.2f] : night[0.36f + u * 0.30f - v * 0.18f]); }
        for (float a = -1.9f; a < 1.9f; a += 0.006f) for (int q = 0; q < 5 * U; q++) front.Set((int)(globe.X - MathF.Cos(a) * (gr + 3 * U + q)), (int)(globe.Y + MathF.Sin(a) * (gr + 3 * U + q)), Brass[0.40f + q / (9 * U) - MathF.Sin(a) * 0.14f]);
        Brush.Beam(front, V(globe.X, globe.Y + gr), V(globe.X, H + 10), 9 * U, wood, 0.4f, 1, 3);
        float by = H;
        foreach (var (w, h, c) in new[] { (76f, 15f, 0), (66f, 12f, 1), (70f, 14f, 3), (52f, 11f, 2) }) { for (int y = 0; y < h * U; y++) for (int x = 0; x < w * U; x++) front.Set((int)(e.X(0.93f) - w * U / 2 + N.H(c, 3, 3) * 14 * U) + x, (int)by - y, x > (w - 5) * U ? new Ramp(0x5C4C3C, 0xC8B080)[0.4f + (y % 2) * 0.2f] : covers[c][0.28f + (y > (h - 3) * U ? 0.16f : 0) - (y < 2 * U ? 0.1f : 0)]); by -= h * U; }
        Brush.Sink(front, e.Y(0.92f), H, 0x080818, 0.4f);
    }

    // ───────────────────────── The comet ─────────────────────────

    static void CometStones(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.66f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x080C24, 0x0E1840, 0x1A2C60, 0x34507C, 0x6C7C94, 0xC09C90), 5, 0.05f);
        Brush.Stars(sky, hz - 10 * U, (int)(520 * W / 668f), rng);
        // Its head low down, two tails across half the sky: one of dust, bent and golden, one thin, straight and blue.
        var head = V(e.X(0.36f), e.Y(0.40f));
        var gas = V2.Normalize(V(0.80f, -0.62f));
        sky.Over(0, 0, W, (int)hz, (x, y, was) =>
        {
            var p = V(x, y) - head;
            float along = V2.Dot(p, gas) / U, off = (p.X * -gas.Y + p.Y * gas.X) / U;
            if (along < -14) return was;
            float a = MathF.Max(0, along), bend = a * a / 1500f, dust = (off - bend - a * 0.05f) / (5 + a * 0.20f), blue = off / (2.4f + a * 0.045f);
            float streak = 0.72f + 0.5f * N.V((off - bend) / (3 + a * 0.05f), a / 150f, 5), fade = MathF.Exp(-a / 300f) * N.Smooth(-14, 2, along);
            float kd = MathF.Exp(-dust * dust * 1.6f) * fade * streak * 0.86f, kb = MathF.Exp(-blue * blue * 1.2f) * MathF.Exp(-a / 360f) * N.Smooth(-14, 2, along) * (0.6f + 0.6f * N.V(off * 0.7f, a / 40f, 9)) * 0.62f;
            return V3.Min(V3.One, was + Tone.Rgb(0xFFE4B4) * kd * 0.82f + Tone.Rgb(0x70B8FF) * kb * 0.8f);
        });
        Brush.Glow(sky, head.X, head.Y, 60 * U, 60 * U, 0xD8F0FF, 0.7f);
        Brush.Disc(sky, head.X, head.Y, 5 * U, 0xFFFFFF, 0xE8F8FF, 30 * U, 0.9f);
        e.Stir(new Flicker(new[] { (head.X, head.Y, 60 * U) }, 0xC8E8FF, 0.24f, 0.2f, 1.4f));
        e.Stir(new Glitter(e, Enumerable.Range(0, 90).Select(_ => { float a = R() * 330; return (head.X + (gas.X * a - gas.Y * (a * a / 1500f + (R() - 0.5f) * a * 0.3f)) * U, head.Y + (gas.Y * a + gas.X * (a * a / 1500f + (R() - 0.5f) * a * 0.3f)) * U); }), 0xFFF8E8, 0.9f, 1.2f, 1, 3));
        var far = e.Sheet(0.06f);
        Brush.Slope(far, Brush.Ridge(hz - 22 * U, 20 * U, 170 * U, 6), H, new Ramp(0x1C2C54, 0x34486C, 0x6C7484), (x, y) => 0.42f + (N.F(x / (30 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        Brush.Haze(far, hz - 20 * U, hz + 16 * U, 0x9C9098, 0.4f, 4, 0.5f);

        // A hill with heather on it, and the old stones standing in their ring.
        var hill = e.Sheet(0.3f);
        var heath = new Ramp(0x0C1030, 0x1C1E44, 0x3C305C, 0x74507C, 0xC890A8);
        float Brow(float x) { float u = (x - e.X(0.57f)) / W; return e.Y(0.735f) + 120 * U * u * u + (N.V(x / (40 * U), 3, 5) - 0.5f) * 7 * U; }
        Brush.Slope(hill, Brow, H, heath, (x, y) => 0.54f - (y - Brow(x)) / (190 * U) * 0.4f + (N.F(x / (22 * U), y / (6 * U), 8, 3) - 0.5f) * 0.44f, rng, 2, 6, 0.14f);
        var stone = new Ramp(0x0C1028, 0x202848, 0x445070, 0x8894A4, 0xE0E8E4);
        var light = V(-0.55f, -0.7f);
        void Monolith(float x, float foot, float w, float h, int seed, float tone = 0.42f)
        {
            float lean = (N.H(seed, 1, 3) - 0.5f) * 0.12f;
            Brush.Rock(hill, (int)(x - w), (int)(foot - h - 6 * U), (int)(x + w), (int)foot + 2, (xx, yy) => { float t = (foot - yy) / h, cx = x + lean * (foot - yy), half = w / 2 * (1 - 0.22f * t + (N.V(yy / (11 * U), 2, seed) - 0.5f) * 0.16f); return MathF.Abs(xx - cx) < half && t < 1 - 0.10f * (N.V(xx / (7 * U), 1, seed) + (xx - cx) / half * (N.H(seed, 4, 3) - 0.5f)); }, stone, (xx, yy) => tone - (xx - x) / w * 0.24f + (foot - yy) / h * 0.10f, light, seed, 13 * U, 1.7f);
        }
        foreach (var (x, y, w, h) in new[] { (0.50f, 2f, 13f, 48f), (0.575f, 0f, 14f, 54f), (0.655f, 2f, 13f, 46f), (0.44f, 8f, 16f, 62f), (0.72f, 9f, 17f, 66f) }) Monolith(e.X(x), Brow(e.X(x)) + (6 + y) * U, w * U, h * U, (int)(x * 1000), 0.34f);
        foreach (var (x, y, w, h) in new[] { (0.385f, 26f, 25f, 96f), (0.795f, 30f, 27f, 104f) }) Monolith(e.X(x), Brow(e.X(x)) + y * U, w * U, h * U, (int)(x * 1000));
        // Two with a third across them.
        foreach (float x in new[] { 0.862f, 0.948f }) Monolith(e.X(x), Brow(e.X(x)) + 46 * U, 27 * U, 128 * U, (int)(x * 1000), 0.40f);
        Brush.Rock(hill, (int)e.X(0.83f), (int)(Brow(e.X(0.9f)) - 104 * U), (int)e.X(0.985f), (int)(Brow(e.X(0.9f)) - 66 * U), (xx, yy) => { float v = yy - (Brow(e.X(0.9f)) - 86 * U) - (N.V(xx / (14 * U), 1, 5) - 0.5f) * 5 * U; return MathF.Abs(v) < 13 * U; }, stone, (_, yy) => 0.56f, light, 77, 14 * U, 0.8f);
        Brush.Grass(hill, x => Brow(x) + 2 * U, H, 5 * U, 13 * U, heath, (x, y) => 0.62f - (y - Brow(x)) / (190 * U) * 0.4f + (N.V(x / (16 * U), y / (7 * U), 6) - 0.5f) * 0.4f, rng, 0.2f, 0.4f);
        var at = V(e.X(0.565f), Brow(e.X(0.565f)) + 40 * U);
        Two(e, hill, at.X, at.Y, U * 1.40f, light, 0.46f, 0x24305C, 0.14f, f => f.Side(wave: true), f => f.Side(), 30);
        e.Stir(new MistBanks(e, 8, Brow(e.X(0.5f)) + 6 * U, Brow(e.X(0.5f)) + 40 * U, 0x8C9CC8, 0.12f, 5, 50));

        Verge(e, e.Sheet(1), new Ramp(0x060818, 0x10122C, 0x241E44, 0x54406C, 0xB080A0), light, (0.40f, 42), (0.62f, 38), 18, 52, 90, 0x060818, new Ramp(0x4C2460, 0x9C54A0, 0xE0A0D0), new Ramp(0x5C3078, 0xA868C0, 0xE8C0F0));
    }

    // ───────────────────────── The blue cave ─────────────────────────

    static void IceCave(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var mouth = V(e.X(0.62f), e.Y(0.44f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.Y(0.60f), new Ramp(0x90C8E8, 0xC0E4F0, 0xECF8F4, 0xFFF4DC), 5, 0.05f);
        sky.Each(0, (int)e.Y(0.60f), W, H, (_, _) => Tone.Rgb(0xE8F4F8));
        Brush.Peaks(sky, Brush.Range(e.Y(0.56f), 31, 0.5f, (e.X(0.55f), 40 * U, 70 * U), (e.X(0.64f), 62 * U, 80 * U), (e.X(0.72f), 44 * U, 70 * U)), e.Y(0.60f), new Ramp(0x7C9CC0, 0xA8BCD0, 0xD0D8DC), new Ramp(0xB0C8E0, 0xE4F0F4, 0xFFFFFF), V(0.6f, -0.6f), 9, e.Y(0.56f), 20 * U, 0.6f);
        Brush.Glow(sky, mouth.X, mouth.Y, 120 * U, 90 * U, 0xFFFFF0, 0.6f);

        // Ring behind ring of ice, scooped out by the water that made it, and light coming through it.
        var ice = new Ramp(0x041030, 0x0A2C64, 0x1458A0, 0x2C94D0, 0x70CCEC, 0xCCF4FC, 0xFFFFFF);
        for (int ring = 0; ring < 5; ring++)
        {
            var s = e.Sheet(0.06f + ring * 0.09f);
            float k = MathF.Pow(1.52f, ring), rx = 92 * U * k, ry = 74 * U * k, seed = ring * 13 + 5;
            float cx = mouth.X + (e.X(0.50f) - mouth.X) * ring / 5f, cy = mouth.Y + ring * 5 * U;
            int sd = (int)seed;
            s.Each((x, y) =>
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry, a = MathF.Atan2(dy, dx), d = MathF.Sqrt(dx * dx + dy * dy);
                float edge = 1 + (N.F(MathF.Cos(a) * 2.2f + 5, MathF.Sin(a) * 2.2f + ring * 3, sd, 3) - 0.5f) * 0.44f;
                if (d < edge) return null;
                // Each scoop is a shallow bowl with a bright rim.
                float size = (15 + 9 * ring) * U, gx = x / size + N.V(x / (50 * U), y / (50 * U), sd) * 1.5f, gy = y / (size * 0.72f) + N.V(x / (50 * U), y / (50 * U), sd + 1) * 1.5f;
                float best = 9, second = 9, bx = 0, by = 0;
                int ix = (int)MathF.Floor(gx), iy = (int)MathF.Floor(gy);
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    float px = ix + i + N.H(ix + i, iy + j, sd), py = iy + j + N.H(ix + i, iy + j, sd + 2), q = (px - gx) * (px - gx) + (py - gy) * (py - gy);
                    if (q < best) { second = best; best = q; bx = px - gx; by = py - gy; } else if (q < second) second = q;
                }
                float rim = MathF.Sqrt(second) - MathF.Sqrt(best), toMouth = (bx * dx + by * dy) / (MathF.Sqrt(best) * d + 0.01f);
                float t = 0.66f - ring * 0.105f - (d - edge) * 0.20f + 0.16f * MathF.Exp(-(d - edge) * 9) + toMouth * 0.13f + (rim < 0.10f ? 0.14f : 0);
                return ice[t + (N.V(x / 3f, y / 3f, sd) - 0.5f) * 0.06f];
            });
        }
        // The floor: a stream of melt running out to the light, over black pebbles and ice.
        var floor = e.Sheet(0.42f);
        float Lip(float x) => e.Y(0.715f) + 26 * U * MathF.Pow(MathF.Abs(x / W - 0.56f) * 2, 2) + (N.V(x / (34 * U), 3, 5) - 0.5f) * 9 * U;
        floor.Each(0, (int)e.Y(0.66f), W, H, (x, y) =>
        {
            float top = Lip(x);
            if (y < top) return null;
            float d = (y - top) / (H - top), mid = e.X(0.625f) - d * 62 * U + MathF.Sin(d * 6) * 16 * U, off = MathF.Abs(x - mid) / ((14 + 70 * d) * U);
            float w = N.F(x / ((8 + 26 * d) * U), y / ((1.2f + 4 * d) * U), 7, 3);
            if (off < 1) return w > 0.63f ? Tone.Rgb(0xF0FFFF) : ice[0.70f - off * 0.12f - d * 0.24f + (w - 0.5f) * 0.8f];
            float peb = N.H((int)(x / ((2 + 5 * d) * U)), (int)(y / ((1.3f + 3 * d) * U)), 4);
            return N.F(x / (40 * U), y / (12 * U), 9, 3) > 0.48f ? ice[0.62f - d * 0.24f + (w - 0.5f) * 0.4f] : new Ramp(0x0C2850, 0x1C4C80, 0x4488B0, 0xA0D4E4)[0.40f + (peb - 0.5f) * 0.5f];
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 60).Select(_ => { float d = R(); return (e.X(0.625f) - d * 62 * U + (R() - 0.5f) * (20 + 110 * d) * U, Lip(e.X(0.6f)) + d * (H - Lip(e.X(0.6f)))); }), 0xFFFFFF, 1, 1.4f, 3));
        e.Stir(new Glitter(e, Enumerable.Range(0, 70).Select(_ => (R() * W, R() * e.Y(0.7f))), 0xE0FCFF, 0.8f, 0.8f, 1, 3));
        var at = V(e.X(0.475f), e.Y(0.855f));
        if (e.Friend is { } friend) new Figure(floor, friend, at.X + 42 * U, at.Y - 2 * U, U * 1.40f, V(0.6f, -0.5f), 0.44f, 0x1C5490, 0.18f, left: true).Side(wave: true);
        var hand = new Figure(floor, e.Look, at.X, at.Y, U * 1.40f, V(0.7f, -0.4f), 0.44f, 0x1C5490, 0.16f).Stand(lantern: true);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 9 * U), (hand.X, hand.Y, 60 * U) }, 0xFFB860, 0.30f, 0.2f, 3));
        e.Stir(new Motes(e, 50, e.X(0.4f), e.Y(0.3f), e.X(0.85f), e.Y(0.8f), (_, _) => 0.8f, 0xE8FFFF));

        // Icicles, and blocks of old dark ice to both sides.
        var front = e.Sheet(1);
        var deep = new Ramp(0x020818, 0x061C44, 0x0E3C74, 0x2C78B0, 0x98DCF0);
        for (int i = 0; i < 60; i++)
        {
            float x = R() * W, u = MathF.Abs(x / W - 0.56f) * 2, len = (14 + 120 * u * u * R() + 16 * R()) * U, w = (3 + 6 * R()) * U;
            for (int y = 0; y < len; y++) { float half = w * (1 - y / len) * (0.9f + 0.2f * N.V(y / (6 * U), i, 3)); for (int xx = (int)-half; xx <= half; xx++) front.Set((int)x + xx, y, deep[0.42f + (x < e.X(0.56f) ? xx : -xx) / (half + 1) * 0.36f + y / len * 0.2f]); }
        }
        for (int x = 0; x < W; x++) for (int y = 0; y < (5 + 9 * N.V(x / (20 * U), 2, 4)) * U; y++) front.Set(x, y, deep[0.24f]);
        foreach (var (x, h, w, lean) in new[] { (0.02f, 150f, 42f, 0.2f), (0.10f, 96f, 34f, 0.3f), (0.17f, 52f, 26f, 0.1f), (0.99f, 170f, 46f, -0.2f), (0.905f, 104f, 36f, -0.3f), (0.84f, 54f, 26f, 0.1f) }) Props.Shard(front, V(e.X(x), H + 8 * U), V(e.X(x) + lean * h * U, H - h * U), w * U, deep, V(x < 0.5f ? 0.7f : -0.7f, -0.4f), 0.44f);
        Brush.Sink(front, e.Y(0.90f), H, 0x030A20, 0.5f);
    }

    // ───────────────────────── The sun at midnight ─────────────────────────

    static void MidnightSun(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.53f);
        var sun = V(e.X(0.50f), hz - 15 * U);
        var toSun = V(0, -0.5f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x4C6CA4, 0x7C88B8, 0xBCA0B8, 0xF4B09C, 0xFFC880, 0xFFE8A4), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 140 * U, 0xFFF0A8, 0.85f);
        Brush.Streaks(sky, e.Y(0.03f), e.Y(0.40f), new Ramp(0x8088B4, 0xC89CB0, 0xFFB494, 0xFFDC9C), 29, 0.40f, 1, 200 * U, 9 * U);
        Brush.Disc(sky, sun.X, sun.Y, 16 * U, 0xFFFFF0, 0xFFF0A0, 90 * U, 0.9f);
        // Walls of rock on both sides, straight down into the water, each paler than the last.
        var back = e.Sheet(0.03f);
        foreach (var (l, r, h, air, seed) in new[] { (0.40f, 0.60f, 74f, 0.62f, 3), (0.33f, 0.68f, 126f, 0.42f, 7), (0.23f, 0.79f, 196f, 0.20f, 11) })
        {
            var rock = new Ramp(0x1C2848, 0x3C486C, 0x707490, 0xB89C98, 0xF8D0A0).Through(0xF8BC94, air);
            var snow = new Ramp(0x7C8CB4, 0xBCB8CC, 0xF8DCC8, 0xFFF8E8).Through(0xF8BC94, air * 0.6f);
            foreach (int q in new[] { -1, 1 })
            {
                float foot = e.X(q < 0 ? l : r);
                float Top(float x) { float into = (q < 0 ? foot - x : x - foot) / U; return into < 0 ? hz + 9 : hz - h * U * MathF.Min(1.35f, MathF.Pow(into / 90f, 0.52f)) + (N.F(x / (30 * U), 2, seed + q, 4) - 0.5f) * 56 * U * MathF.Min(1, into / 40f); }
                Brush.Peaks(back, Top, hz + 1, rock, snow, V(-q * 0.8f, -0.4f), seed + q, hz - h * 0.72f * U, 34 * U, 0.46f);
            }
            Brush.Haze(back, hz - 24 * U, hz + 4 * U, 0xFFD0A0, 0.5f, seed, 0.4f);
        }
        // A thread of water comes down on the left.
        var fall = V(e.X(0.185f), hz - 120 * U);
        for (int y = (int)fall.Y; y < hz; y++) for (int x = -1; x <= 1 + (y - fall.Y) / (60 * U); x++) if (N.H(x, y / 3, 5) > 0.2f) back.Set((int)(fall.X + MathF.Sin(y / (22 * U)) * 3 * U) + x, y, Tone.Rgb(0xFFF4E8));
        // Red houses on piles at the foot of it, and their boats.
        var shore = e.Sheet(0.05f);
        var turf = new Ramp(0x24403C, 0x4C6C48, 0x94A060, 0xE8D890);
        Brush.Slope(shore, x => hz + 2 * U - 20 * U * N.Smooth(0.34f, 0.10f, x / W) - (x / W > 0.70f ? 16 * U * N.Smooth(0.70f, 0.95f, x / W) : 0) + (N.V(x / (20 * U), 3, 5) - 0.5f) * 5 * U, hz + 2 * U, turf, (_, _) => 0.52f, rng, 2, 5, 0.14f);
        var red = new Ramp(0x4C1420, 0x942C2C, 0xD8543C, 0xFF9468);
        var slate = new Ramp(0x24303C, 0x4C5C64, 0x94988C, 0xE8D8B0);
        foreach (var (x, y, w, s) in new[] { (0.10f, -14f, 25f, 1), (0.165f, -7f, 27f, 2), (0.235f, 1f, 28f, 3), (0.06f, 0f, 26f, 4), (0.86f, -6f, 26f, 5), (0.92f, 1f, 28f, 6) }) { Gabled(shore, e.X(x), hz + y * U, w * U, w * 0.55f * U, s % 3 == 0 ? new Ramp(0x8C6830, 0xD8A84C, 0xFFE090) : red, slate, new Ramp(0xA89880, 0xF4E8D0, 0xFFFFF4), s, 0.5f, U * 0.72f, 0.50f, false, 0.52f); if (y >= 0) foreach (float q in new[] { -0.4f, 0f, 0.4f }) Brush.Beam(shore, V(e.X(x) + q * w * U, hz + y * U), V(e.X(x) + q * w * U, hz + 8 * U), 1.6f * U, Build.Timber, 0.3f, -1, 3); }

        var fjord = e.Sheet(0.06f);
        Brush.Water(fjord, new[] { sky, back, shore }, hz + 2 * U, H, new Ramp(0xE8AC98, 0xA08CA8, 0x5C7098, 0x34507C, 0x203C60), 5, 0.6f, 0.72f, null, 0.92f);
        Road(e, fjord, hz + 2 * U, sun, new Ramp(0xFFB47C, 0xFFDC94, 0xFFFFE0), 12, 70, 0xFFF8C8, 0, 0.3f);
        e.Stir(new Birds(e, 6, e.X(0.40f), e.Y(0.26f), 100 * U, 0x4C5478, across: true));
        e.Stir(new Rings(e, new[] { (e.X(0.72f), e.Y(0.70f), 14 * U), (e.X(0.24f), e.Y(0.66f), 9 * U) }, 0xFFECD0, 5));

        // Their boat lies quite still in the middle of it.
        var mid = e.Sheet(0.45f);
        var hull = new Ramp(0x141C34, 0x28405C, 0x4C7488, 0xA0B4A8, 0xFFECC4);
        var wood = new Ramp(0x1C1420, 0x4C3030, 0x8C5C44, 0xD89C64, 0xFFDC9C);
        var at = V(e.X(0.515f), e.Y(0.815f));
        float len = 98 * U;
        RowBoat(mid, at, len, hull, wood);
        if (e.Friend is { } friend) new Figure(mid, friend, at.X + 32 * U, at.Y - 6 * U, U * 1.42f, V(-0.2f, -0.7f), 0.46f, 0x60587C, 0.10f, left: true).Sit(mug: true);
        new Figure(mid, e.Look, at.X - 34 * U, at.Y - 6 * U, U * 1.42f, V(0.2f, -0.7f), 0.46f, 0x60587C, 0.10f).Sit(mug: true);
        RowBoatSide(mid, at, len, hull);
        foreach (int q in new[] { -1, 1 }) Brush.Beam(mid, V(at.X + q * 10 * U, at.Y - 6 * U), V(at.X + q * 122 * U, at.Y + 25 * U), 3 * U, wood, 0.7f, -1, 3);
        for (int y = 0; y < 26 * U; y++) for (int x = (int)(-len * 0.96f); x < len * 0.96f; x++) if (N.V(x / 11f, y / 1.4f, 5) > 0.30f + y / (34 * U)) fjord.Lay((int)at.X + x, (int)(at.Y + 20 * U) + y, Tone.Rgb(0x283458), 0.7f);

        var front = e.Sheet(1);
        var dark = new Ramp(0x0A1024, 0x182440, 0x344458, 0x7C7868, 0xF0C48C);
        Props.Boulder(front, e.X(0.03f), H + 14 * U, 92 * U, 62 * U, dark, V(0.6f, -0.6f), 5, 0.40f, new Ramp(0x182C2C, 0x3C5438, 0x9C9C58)); Props.Boulder(front, e.X(0.965f), H + 14 * U, 84 * U, 54 * U, dark, V(-0.6f, -0.6f), 8, 0.40f, new Ramp(0x182C2C, 0x3C5438, 0x9C9C58));
        Verge(e, front, new Ramp(0x0C1828, 0x1C3438, 0x3C5840, 0x9C9C58, 0xFCE098), V(0, -0.7f), (0.24f, 42), (0.78f, 38), 18, 44, 52, 0x0A1024, new Ramp(0x7C2C6C, 0xD060A8, 0xFFB0D0), new Ramp(0xB08860, 0xF8ECD0, 0xFFFFFF), Hue(0xF0C840));
    }

    // ───────────────────────── The frozen falls ─────────────────────────

    static void FrozenFalls(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var moon = V(e.X(0.585f), e.Y(0.13f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.Y(0.5f), new Ramp(0x060C28, 0x0E1C4C, 0x1C3870, 0x3C6498, 0x74A0C0), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.4f), 260, rng);
        Brush.Moon(sky, moon.X, moon.Y, 21 * U, 0xFFFCEC, 0xB8D8FF, 120 * U, 0.8f, 0);
        var ice = new Ramp(0x0C2050, 0x1C4C88, 0x3C84B8, 0x7CBCDC, 0xC8ECF8, 0xFFFFFF);
        var rock = new Ramp(0x060A20, 0x121C40, 0x283C64, 0x54749C, 0xA8CCE0);
        var white = new Ramp(0x1C3468, 0x4468A4, 0x88B0DC, 0xDCF0FF, 0xFFFFFF);
        // Cliffs in a half circle.
        var cliff = e.Sheet(0.08f);
        float Brow(float x) { float u = (x - e.X(0.56f)) / W; return e.Y(0.235f) - 40 * U * MathF.Abs(u) * 2 + (N.F(x / (40 * U), 3, 5, 3) - 0.5f) * 34 * U; }
        Brush.Rock(cliff, 0, 0, W, H, (x, y) => y > Brow(x), rock, (x, y) => 0.44f - MathF.Abs(x - e.X(0.56f)) / W * 0.34f - (y / (float)H - 0.4f) * 0.2f + (N.V(x / (26 * U), 1, 4) - 0.5f) * 0.2f, V(0.1f, -0.7f), 11, 26 * U, 2.4f);
        for (int x = 0; x < W; x++) for (int y = (int)(Brow(x) - 5 * U); y < Brow(x) + (5 + 8 * N.V(x / (14 * U), 2, 3)) * U; y++) cliff.Set(x, y, white[0.62f - (y - Brow(x)) / (22 * U)]);
        for (int i = 0; i < 260; i++) { float x = R() * W, y = e.Y(0.30f + 0.45f * R()), w = (8 + 22 * R()) * U; for (int xx = (int)-w; xx < w; xx++) { float t = 1 - MathF.Abs(xx) / w; for (int k = 0; k < 5 * U * t; k++) cliff.Set((int)x + xx, (int)y - k + (int)(xx * 0.12f), white[0.5f + 0.2f * R()]); } }
        for (int i = 0; i < 50; i++) { float x = R() * W; if (MathF.Abs(x - e.X(0.56f)) < 100 * U) continue; Brush.Spruce(cliff, x, Brow(x) + 3 * U, (22 + 30 * R()) * U, new Ramp(0x061028, 0x102444, 0x28506C, 0x6C98AC), V(0.2f, -0.7f), i, 0.4f, white, 0.22f); }

        // The falls, stopped in the middle of falling: columns of ice, side by side, lit from behind.
        var fall = e.Sheet(0.13f);
        float x0 = e.X(0.395f), x1 = e.X(0.725f), foot = e.Y(0.735f);
        for (int layer = 0; layer < 3; layer++)
            for (float x = x0; x < x1; x += (6 + 5 * R()) * U)
            {
                float u = (x - x0) / (x1 - x0), mid = MathF.Abs(u - 0.5f) * 2, top = Brow(x) + (layer == 0 ? -2 : 26 * layer + 60 * R()) * U, end = foot + (R() - 0.3f) * 16 * U - (layer == 0 ? 50 * mid * R() * U : 0), w = (5 + 5 * R() - layer) * U, tone = 0.50f + 0.26f * (1 - mid) + (R() - 0.5f) * 0.3f + layer * 0.05f;
                for (int y = (int)top; y < end; y++)
                {
                    float t = (y - top) / (end - top), half = w * (0.7f + 0.5f * N.V(y / (26 * U), x, 3) + 0.4f * t) * (layer > 0 ? 1 - MathF.Pow(t, 5) : 1);
                    for (int xx = (int)-half; xx <= half; xx++) { float q = xx / half; fall.Set((int)x + xx, y, ice[tone - q * q * 0.30f - q * 0.10f + (N.V(xx / 2f, y / (9 * U), 7) - 0.5f) * 0.14f + (y < Brow(x) + 6 * U ? 0.2f : 0)]); }
                }
            }
        Brush.Glow(fall, e.X(0.56f), e.Y(0.40f), 120 * U, 150 * U, 0xD8F4FF, 0.34f);
        e.Stir(new Glitter(e, Enumerable.Range(0, 110).Select(_ => (MathHelperLerp(x0, x1, R()), e.Y(0.24f + 0.5f * R()))), 0xFFFFFF, 1, 0.9f, 1, 4));

        // The pool at its foot: ice, swept by the wind, with the moon lying in it.
        var pool = e.Sheet(0.16f);
        Brush.Water(pool, new[] { sky, cliff, fall }, foot - 4 * U, H, new Ramp(0x5C9CC4, 0x34689C, 0x1C3C74, 0x102454), 5, 0.3f, 0.60f, null, 0.80f);
        pool.Over(0, (int)foot - 6, W, H, (x, y, was) => { float d = (y - foot) / (H - foot), k = N.Smooth(0.50f, 0.60f, N.F(x / (60 * U) + 3, y / ((3 + 22 * d) * U), 8, 4) + MathF.Abs(x / (float)W - 0.56f) * 0.3f); var c = Tone.Mix(was, white[0.52f - d * 0.14f], k * 0.85f); return N.R(x / (80 * U), y / ((8 + 30 * d) * U), 77, 2) > 0.965f && k < 0.4f ? Tone.Mix(c, Tone.Rgb(0xE0F8FF), 0.5f) : c; });
        foreach (var (x, y, r) in new[] { (0.40f, 0.755f, 24f), (0.47f, 0.765f, 17f), (0.70f, 0.76f, 26f), (0.63f, 0.77f, 15f) }) Dome(pool, e.X(x), e.Y(y), r * U, r * 0.7f * U, ice, V(0, -0.7f), 0.60f, 5);
        e.Stir(new MistBanks(e, 7, foot - 12 * U, foot + 14 * U, 0xD8ECFF, 0.18f, 4, 50));

        var near = e.Sheet(0.42f);
        var at = V(e.X(0.440f), e.Y(0.880f));
        if (e.Friend is { } friend) new Figure(near, friend, at.X + 44 * U, at.Y, U * 1.46f, V(0.2f, -0.7f), 0.46f, 0x1C3C74, 0.14f, left: true).Side();
        for (int y = (int)(-6 * U); y < 9 * U; y++) for (int x = (int)(-50 * U); x < 60 * U; x++) { float q = 1 - V(x / (54 * U), y / (9 * U)).Length(); if (q > 0) pool.Lay((int)at.X + x, (int)at.Y + y, Tone.Rgb(0xFFC878), 0.5f * q); }
        var hand = new Figure(near, e.Look, at.X, at.Y, U * 1.46f, V(0.3f, -0.6f), 0.46f, 0x1C3C74, 0.12f).Stand(lantern: true);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 9 * U), (hand.X, hand.Y, 50 * U) }, 0xFFB858, 0.30f, 0.2f, 3));

        var front = e.Sheet(1);
        var dark = new Ramp(0x040818, 0x0A1630, 0x162E4C, 0x346078);
        var rime = new Ramp(0x10204C, 0x284880, 0x6090C0, 0xC8E8F8);
        Brush.Spruce(front, e.X(0.05f), e.Y(1.05f), 360 * U, dark, V(0.7f, -0.5f), 71, 0.26f, rime, 0.22f); Brush.Spruce(front, e.X(0.165f), e.Y(1.05f), 180 * U, dark, V(0.7f, -0.5f), 73, 0.26f, rime, 0.24f);
        Brush.Spruce(front, e.X(0.965f), e.Y(1.05f), 330 * U, dark, V(-0.7f, -0.5f), 75, 0.26f, rime, 0.23f); Brush.Spruce(front, e.X(0.86f), e.Y(1.06f), 160 * U, dark, V(-0.7f, -0.5f), 77, 0.26f, rime, 0.25f);
        float Edge(float x) => e.Y(0.965f) - 30 * U * N.Smooth(0.30f, 0, x / W) - 28 * U * N.Smooth(0.72f, 1, x / W) + (N.V(x / (44 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, Edge, H, rime, (x, y) => 0.62f - (y - Edge(x)) / (70 * U) + (N.F(x / (30 * U), y / (7 * U), 3, 3) - 0.5f) * 0.36f, rng, 4, 11, 0.05f);
        e.Stir(new Falling(e, 34, new uint[] { 0xFFFFFF, 0xC8E4FF }, 9, 6, 9, 2));
    }

    // ───────────────────────── The mirror of stars ─────────────────────────

    static void SaltMirror(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.555f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x060824, 0x0C1440, 0x182860, 0x3C4484, 0x8C6494, 0xE89480), 5, 0.04f);
        Brush.Stars(sky, hz - 6 * U, (int)(900 * W / 668f), rng);
        Galaxy(e, sky, V(e.X(0.22f), hz), V(e.X(0.80f), -80 * U), hz, 74, 1.35f, 0x7470D0, 0xFFE4D0);
        // A thin moon, just going down.
        Brush.Moon(sky, e.X(0.18f), hz - 48 * U, 11 * U, 0xFFF0D8, 0xF0B0A0, 60 * U, 0.6f, 0.62f, -0.6f);
        Brush.Glow(sky, e.X(0.18f), hz, 240 * U, 50 * U, 0xFFA880, 0.55f);
        var far = e.Sheet(0.02f);
        Brush.Slope(far, x => hz + 1 - (3 + 13 * N.F(x / (90 * U), 3, 9, 4) * N.Smooth(0.10f, 0.30f, N.V(x / (190 * U), 1, 5))) * U, hz + 1, new Ramp(0x141C48, 0x2C305C, 0x5C4870), (_, _) => 0.4f, rng, 2, 5, 0.2f);

        // The salt lies under a finger of water, and there isn't a breath of wind.
        var salt = e.Sheet(0.02f);
        salt.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = (y - hz) / (H - hz), wave = (N.F(x / ((40 + 90 * d) * U), y / ((2 + 8 * d) * U), 5, 3) - 0.5f) * 5 * d * U;
            int up = Math.Clamp((int)(2 * hz - y + wave), 0, H - 1), sx = Math.Clamp((int)(x + wave), 0, W - 1);
            var c = far.Has(sx, up) ? far.Get(sx, up) : sky.Get(sx, up);
            // Six-sided plates of salt, just to be seen through it.
            float gx = (x - e.X(0.5f)) / (y - hz + 14 * U) * 4.2f, gy = 260 * U / (y - hz + 14 * U) * 1.6f;
            float best = 9, second = 9;
            int ix = (int)MathF.Floor(gx), iy = (int)MathF.Floor(gy);
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float px = ix + i + 0.5f + (N.H(ix + i, iy + j, 3) - 0.5f) * 0.5f, py = iy + j + 0.5f + (N.H(ix + i, iy + j, 4) - 0.5f) * 0.5f, q = MathF.Sqrt((px - gx) * (px - gx) + (py - gy) * (py - gy)); if (q < best) { second = best; best = q; } else if (q < second) second = q; }
            float seam = N.Smooth(0.10f, 0.02f, second - best) * N.Smooth(0.05f, 0.3f, d);
            return Tone.Mix(c * (0.94f - d * 0.12f), Tone.Rgb(0x90A0D8), 0.05f + seam * 0.34f);
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 80).Select(_ => (R() * W, R() * (hz - 20 * U))).SelectMany(p => new[] { p, (p.Item1, 2 * hz - p.Item2) }), 0xFFFFFF, 0.9f, 1.1f, 1, 3));
        e.Stir(new Shooting(e, W, hz * 0.6f, 0xF4F8FF));

        // The two of them, and once more upside down, on nothing at all.
        var near = e.Sheet(0.10f);
        var at = V(e.X(0.525f), e.Y(0.745f));
        var on = new Sheet(W, H, 0);
        if (e.Friend is { } friend) new Figure(on, friend, at.X + 38 * U, at.Y, U * 1.36f, V(-0.3f, -0.7f), 0.44f, 0x24306C, 0.16f, left: true).Side();
        new Figure(on, e.Look, at.X, at.Y, U * 1.36f, V(-0.3f, -0.7f), 0.44f, 0x24306C, 0.16f).Side(wave: true);
        for (int y = 0; y < 90 * U; y++) for (int x = (int)(at.X - 60 * U); x < at.X + 100 * U; x++) { int sx = x + (int)((N.V(x / 9f, y / 2.4f, 3) - 0.5f) * y * 0.06f), sy = (int)(at.Y - y); if (on.Has(sx, sy)) near.Set(x, (int)at.Y + 1 + y, Tone.Mix(on.Get(sx, sy), Tone.Rgb(0x1C2458), 0.34f)); }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (on.Has(x, y)) near.Set(x, y, on.Get(x, y));
        e.Stir(new Rings(e, new[] { (at.X, at.Y + 1 * U, 18 * U), (at.X + 38 * U, at.Y + 1 * U, 18 * U) }, 0xC8D4FF, 4));

        var front = e.Sheet(1);
        var dark = new Ramp(0x080A24, 0x1C2048, 0x484C80, 0x9CA0C8, 0xF0E4F0);
        // Salt has grown on some old posts.
        foreach (var (x, h, w) in new[] { (0.06f, 96f, 9f), (0.125f, 66f, 8f), (0.18f, 44f, 6f), (0.945f, 78f, 9f), (0.885f, 50f, 7f) })
        {
            Brush.Beam(front, V(e.X(x), H + 4), V(e.X(x) + 3 * U, H - h * U), w * U, new Ramp(0x080818, 0x1C1830, 0x3C3048, 0x7C607C), 0.42f, x < 0.5f ? 1 : -1, (int)h);
            for (int i = 0; i < 18; i++) { float t = MathF.Pow(R(), 2.2f), px = e.X(x) + (R() - 0.5f) * w * 1.9f * U, py = H - 34 * U * t - 2 * U; Props.Shard(front, V(px, py + 5 * U), V(px + (R() - 0.5f) * 5 * U, py - 6 * U * R()), 5 * U, dark, V(0.2f, -0.7f), 0.56f); }
        }
        Brush.Sink(front, e.Y(0.94f), H, 0x080A24, 0.3f);
    }

    // ───────────────────────── Eclipse over the dunes ─────────────────────────

    static void EclipseDunes(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.60f);
        var sun = V(e.X(0.565f), e.Y(0.235f));
        var sky = e.Sheet(0);
        // Night overhead, and a sunset all the way round.
        Brush.Sky(sky, hz, new Ramp(0x080A24, 0x141440, 0x2C2458, 0x5C3868, 0xB8605C, 0xF8A058, 0xFFD88C), 5, 0.03f);
        Brush.Stars(sky, hz - 60 * U, 210, rng);
        float r = 30 * U;
        sky.Over(0, 0, W, (int)hz, (x, y, was) =>
        {
            float dx = (x - sun.X) / r, dy = (y - sun.Y) / r, d = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
            if (d < 1) return Tone.Rgb(0x04040C);
            // The corona, in long feathers.
            float ray = 0.5f + 1.1f * MathF.Pow(N.F(MathF.Cos(a) * 3 + 9, MathF.Sin(a) * 3 + 9, 7, 4), 1.5f) + 0.5f * MathF.Pow(MathF.Abs(MathF.Cos(a - 0.4f)), 6);
            float k = MathF.Exp(-(d - 1) * 1.25f / ray) * 0.9f + MathF.Exp(-(d - 1) * 14) * 0.9f + 0.16f * MathF.Exp(-(d - 1) * 0.3f);
            return V3.Min(V3.One, was + Tone.Mix(Tone.Rgb(0xC8D8FF), Tone.Rgb(0xFFF8EC), Math.Clamp(k, 0, 1)) * k);
        });
        foreach (var (a, q) in new[] { (2.2f, 4f), (-0.6f, 3f), (0.9f, 3.4f) }) Brush.Glow(sky, sun.X + MathF.Cos(a) * r, sun.Y + MathF.Sin(a) * r, q * U, q * U, 0xFF5070, 0.95f);
        // One bead of sun is just coming back.
        var bead = sun + V(MathF.Cos(-0.95f), MathF.Sin(-0.95f)) * r;
        Brush.Disc(sky, bead.X, bead.Y, 3.4f * U, 0xFFFFFF, 0xFFFFFF, 26 * U, 0.95f);
        e.Stir(new Flicker(new[] { (bead.X, bead.Y, 26 * U), (sun.X, sun.Y, 110 * U) }, 0xF0F4FF, 0.22f, 0.2f, 1.2f));

        // Dunes: one side silver, the other in shadow, a sharp crest between them.
        var sand = new Ramp(0x1C1438, 0x44284C, 0x84485C, 0xC88068, 0xF8C894, 0xFFF4DC);
        void Dune(Sheet s, float y0, float amp, float wide, float air, int seed, float ripple)
        {
            var c = sand.Through(0xE89868, air);
            float Top(float x) => y0 - amp * U * MathF.Pow(N.V(x / (wide * U) + seed * 3.3f, 0.5f, seed), 1.4f) - amp * 0.4f * U * N.V(x / (wide * 0.42f * U), 0.5f, seed + 4);
            s.Each(0, (int)(y0 - amp * 1.6f * U), W, H, (x, y) =>
            {
                float top = Top(x);
                if (y < top) return null;
                float slope = (Top(x + 5 * U) - Top(x - 5 * U)) / (10 * U), down = (y - top) / U;
                // The crest wanders down the face; on its far side it's dark.
                float crest = MathF.Sin((x + down * 1.7f * U) / (wide * 0.5f * U) + seed) + (N.V(x / (70 * U), y / (40 * U), seed) - 0.5f) * 0.8f;
                float lit = crest > 0 ? 0.62f - slope * 0.4f : 0.30f - slope * 0.2f;
                float rip = ripple > 0 ? MathF.Sin(down / ripple * 2.2f + N.F(x / (30 * U), y / (14 * U), seed, 3) * 13) * 0.05f : 0;
                return c[lit + rip - down / 700 + 0.22f * MathF.Exp(-down / 2.4f) + (N.H(x, y, seed) - 0.5f) * 0.05f];
            });
        }
        var far = e.Sheet(0.05f);
        Dune(far, hz + 6 * U, 30, 150, 0.46f, 3, 0);
        var mid = e.Sheet(0.12f);
        Dune(mid, hz + 34 * U, 46, 210, 0.18f, 7, 0);
        // Tents in the hollow, and their fire.
        var cloth = new Ramp(0x2C1830, 0x6C3844, 0xB87058, 0xF8C088);
        foreach (var (x, y, k) in new[] { (0.185f, 0.700f, 1.0f), (0.265f, 0.712f, 0.8f), (0.125f, 0.715f, 0.7f) })
        {
            float cx = e.X(x), fy = e.Y(y);
            for (int yy = 0; yy < 32 * k * U; yy++) { float t = yy / (32 * k * U), half = 29 * k * U * (1 - MathF.Pow(t, 0.72f)) + 1; for (int xx = (int)-half; xx <= half; xx++) mid.Set((int)cx + xx, (int)fy - yy, MathF.Abs(xx - 4 * k * U) < 6 * k * U * (1 - t * 1.5f) ? new Ramp(0xC06028, 0xFFB850, 0xFFE8A0)[0.6f - t * 0.4f] : cloth[0.42f + xx / half * 0.18f + (((int)MathF.Floor(xx / (half + 1) * 5 + 9)) % 2 == 0 ? 0.14f : -0.06f)]); }
        }
        e.Stir(new Flicker(new[] { (e.X(0.215f), e.Y(0.70f), 60 * U) }, 0xFFA040, 0.24f, 0.3f, 4)); e.Stir(new Smoke(e, e.X(0.225f), e.Y(0.69f), 0xC89C98, 70, 14, 1.6f, 9, 0.22f));
        // A line of camels on the ridge, small and black.
        for (int i = 0; i < 5; i++)
        {
            float cx = e.X(0.72f) + i * 27 * U, fy = e.Y(0.672f) - 2 * U * MathF.Sin(i * 1.2f), k = 1.0f * U;
            var c = Tone.Rgb(0x24183C);
            for (int xx = (int)(-9 * k); xx <= 9 * k; xx++) for (int yy = 0; yy < (6 + 5 * MathF.Exp(-xx * xx / (12 * k * k))) * k; yy++) mid.Set((int)cx + xx, (int)(fy - 9 * k) - yy, c);
            foreach (float lx in new[] { -7f, -4.5f, 5f, 7.5f }) for (int yy = 0; yy < 10 * k; yy++) mid.Set((int)(cx + lx * k), (int)fy - yy, c);
            Brush.Beam(mid, V(cx - 8 * k, fy - 13 * k), V(cx - 13 * k, fy - 21 * k), 2.6f * k, new Ramp(0x24183C, 0x34204C), 0.2f, 1, 3); for (int xx = 0; xx < 6 * k; xx++) for (int yy = 0; yy < 2.6f * k; yy++) mid.Set((int)(cx - 17 * k) + xx, (int)(fy - 22.5f * k) + yy, c);
        }
        var near = e.Sheet(0.45f);
        Dune(near, e.Y(0.90f), 58, 330, 0, 12, 7);
        var at = V(e.X(0.480f), e.Y(0.875f));
        var light = V(0.2f, -0.8f);
        Two(e, near, at.X, at.Y, U * 1.48f, light, 0.44f, 0x5C3458, 0.10f, f => f.Side(wave: true), f => f.Side(), 31);
        e.Stir(new Motes(e, 50, e.X(0.1f), e.Y(0.6f), e.X(0.95f), e.Y(0.95f), (_, _) => 0.7f, 0xFFE0C0));

        var front = e.Sheet(1);
        var dark = new Ramp(0x0C0820, 0x20143C, 0x44284C, 0x84506C, 0xF0B098);
        float Edge(float x) => e.Y(0.985f) - 62 * U * N.Smooth(0.32f, -0.04f, x / W) - 30 * U * N.Smooth(0.70f, 1.04f, x / W);
        front.Each(0, (int)e.Y(0.7f), W, H, (x, y) => { float down = (y - Edge(x)) / U; return down < 0 ? null : dark[0.44f + 0.34f * MathF.Exp(-down / 2) + MathF.Sin(down / 3.4f + N.F(x / (36 * U), y / (16 * U), 5, 3) * 12) * 0.08f - down / 160]; });
        Brush.Grass(front, x => Edge(x) + 4 * U, H + 10 * U, 18 * U, 46 * U, dark, (_, _) => 0.42f, rng, 0.4f, 0.10f, (x, _) => x / W < 0.20f || x / W > 0.86f);
    }

    // ───────────────────────── Hot springs in the snow ─────────────────────────

    static void HotSprings(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.42f);
        var glow = V(-0.4f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x141C50, 0x2C3474, 0x5C5494, 0x9C70A0, 0xE09CA0, 0xFFC4A0), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.24f), 130, rng);
        Brush.Moon(sky, e.X(0.80f), e.Y(0.14f), 13 * U, 0xFFF8E8, 0xD0C0F0, 60 * U, 0.6f, 0.45f, 0.5f);
        var white = new Ramp(0x2C3C7C, 0x5C74B4, 0xA4B8E0, 0xE8ECFC, 0xFFFFFF);
        var far = e.Sheet(0.04f);
        Brush.Peaks(far, Brush.Range(hz + 6 * U, 47, 0.55f, (e.X(0.10f), 70 * U, 130 * U), (e.X(0.32f), 104 * U, 150 * U), (e.X(0.55f), 66 * U, 120 * U), (e.X(0.92f), 88 * U, 150 * U)), hz + 14 * U, new Ramp(0x34407C, 0x5C6098, 0x9C84B0), white, glow, 9, hz, 32 * U, 0.46f);
        Brush.Haze(far, hz - 26 * U, hz + 18 * U, 0xC098B8, 0.5f, 4, 0.5f);
        var fir = new Ramp(0x101C40, 0x1C3454, 0x345868, 0x7C9498);
        for (int i = 0; i < 70; i++) { float x = R() * W, u = MathF.Abs(x / W - 0.5f); Brush.Spruce(far, x, hz + (12 + 12 * R()) * U, (22 + 70 * u * R() + 14 * R()) * U, fir, glow, i, 0.5f, white, 0.23f); }

        // Pools like bowls, one spilling into the next, turquoise at the rim and deep blue in the middle.
        var land = e.Sheet(0.16f);
        Brush.Slope(land, x => hz + 16 * U + (N.V(x / (50 * U), 3, 5) - 0.5f) * 8 * U, H, white, (x, y) => 0.52f + (N.F(x / (50 * U), y / (12 * U), 5, 3) - 0.5f) * 0.36f - (y - hz) / H * 0.16f, rng, 3, 9, 0.06f);
        var water = new Ramp(0x0C4C84, 0x1C80A8, 0x3CB8C0, 0x94ECD8, 0xF0FFF4);
        var lime = new Ramp(0x54648C, 0x94A0B8, 0xDCD8D4, 0xFFF8EC, 0xFFFFFF);
        void Pool(Sheet s, float cx, float cy, float rx, float ry, float wall, int seed)
        {
            for (int y = (int)(cy - ry - 6 * U); y < cy + ry + wall + 6 * U; y++)
                for (int x = (int)(cx - rx * 1.16f); x < cx + rx * 1.16f; x++)
                {
                    float a = MathF.Atan2((y - cy) / ry, (x - cx) / rx), wob = 1 + (N.F(MathF.Cos(a) * 1.6f + 4, MathF.Sin(a) * 1.6f + 4, seed, 3) - 0.5f) * 0.34f;
                    float d = MathF.Sqrt(MathF.Pow((x - cx) / rx, 2) + MathF.Pow((y - cy) / ry, 2)) / wob;
                    if (d < 0.93f) { float w = N.F(x / (16 * U), y / (3 * U), seed, 3) - 0.5f; s.Set(x, y, w > 0.17f ? Tone.Rgb(0xE8FFF8) : water[0.24f + 0.56f * MathF.Pow(d, 3) + w * 0.5f + (y < cy ? 0.06f : 0)]); }
                    else if (d < 1.02f) s.Set(x, y, lime[y > cy ? 0.90f : 0.62f]);
                    else if (y > cy - ry * 0.1f)
                    {
                        // Its outer wall hangs down in folds, with water running over it.
                        float edge = cy + ry * wob * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((x - cx) / (rx * wob * 1.02f), 2)));
                        if (y > edge && y < edge + wall * (0.7f + 0.5f * N.V(x / (9 * U), 2, seed))) { float fold = N.V(x / (4 * U), y / (26 * U), seed + 3); s.Set(x, y, fold > 0.72f ? water[0.8f] : lime[0.60f - (y - edge) / wall * 0.34f + (fold - 0.5f) * 0.4f]); }
                    }
                }
        }
        Pool(land, e.X(0.63f), hz + 34 * U, 66 * U, 11 * U, 9 * U, 3); Pool(land, e.X(0.83f), hz + 48 * U, 82 * U, 13 * U, 11 * U, 5); Pool(land, e.X(0.36f), hz + 54 * U, 88 * U, 14 * U, 13 * U, 7); Pool(land, e.X(0.60f), hz + 76 * U, 110 * U, 19 * U, 17 * U, 9);
        e.Stir(new Rings(e, new[] { (e.X(0.60f), hz + 76 * U, 13 * U), (e.X(0.36f), hz + 54 * U, 9 * U), (e.X(0.83f), hz + 48 * U, 9 * U) }, 0xF0FFFF, 3.4f));
        var near = e.Sheet(0.40f);
        var pool = V(e.X(0.45f), e.Y(0.805f));
        Pool(near, pool.X, pool.Y, 215 * U, 34 * U, 26 * U, 12);
        Brush.Slope(near, x => e.Y(0.905f) + 9 * U * N.V(x / (40 * U), 1, 4) - 20 * U * N.Smooth(0.2f, 0, x / W) - 60 * U * N.Smooth(0.80f, 0.95f, x / W), H, white, (x, y) => 0.44f + (N.F(x / (50 * U), y / (12 * U), 5, 3) - 0.5f) * 0.36f, rng, 3, 9, 0.06f);
        e.Stir(new Rings(e, new[] { (pool.X + 10 * U, pool.Y + 4 * U, 18 * U), (pool.X + 48 * U, pool.Y + 6 * U, 18 * U), (pool.X - 90 * U, pool.Y - 4 * U, 14 * U) }, 0xF0FFFF, 3));
        // The two sit on the far rim with their feet in it: a bench of stone, towels, a lantern.
        var bench = V(pool.X + 22 * U, pool.Y - 27 * U);
        Props.Boulder(near, bench.X, bench.Y + 13 * U, 62 * U, 19 * U, new Ramp(0x1C2448, 0x3C4870, 0x7C88A8, 0xC8CCD8), glow, 5, 0.46f, white);
        if (e.Friend is { } friend) new Figure(near, friend, bench.X + 26 * U, bench.Y - 1 * U, U * 1.42f, V(-0.5f, -0.5f), 0.50f, 0x4C5C98, 0.08f, left: true).Sit(mug: true);
        new Figure(near, e.Look, bench.X - 24 * U, bench.Y - 1 * U, U * 1.42f, V(0.5f, -0.5f), 0.50f, 0x4C5C98, 0.08f).Sit(mug: true);
        // Their feet are under water.
        for (int y = (int)(pool.Y - 6 * U); y < pool.Y + 12 * U; y++) for (int x = (int)(bench.X - 60 * U); x < bench.X + 60 * U; x++) near.Lay(x, y, water[0.50f + (N.F(x / (16 * U), y / (3 * U), 12, 3) - 0.5f) * 0.6f], 0.80f * N.Smooth(pool.Y - 6 * U, pool.Y, y));
        var lamp = V(e.X(0.665f), e.Y(0.775f));
        for (int y = 0; y < 22 * U; y++) for (int x = (int)(-15 * U); x <= 15 * U; x++) { float t = y / (22 * U); bool roof = t > 0.72f, open = t is > 0.30f and < 0.72f; float half = (roof ? 15 * (1 - (t - 0.72f) * 2.4f) : open ? 7 : 4.6f) * U; if (MathF.Abs(x) <= half) near.Set((int)lamp.X + x, (int)lamp.Y - y, open && MathF.Abs(x) < 5 * U ? Tone.Mix(Build.Lit, Build.Bright, 0.4f) : roof && t > 0.80f ? white[0.7f] : new Ramp(0x24284C, 0x545C80, 0x9CA0B4)[0.5f + x / half * -0.2f]); }
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y - 11 * U, 14 * U), (lamp.X, lamp.Y - 11 * U, 80 * U) }, 0xFFB450, 0.28f, 0.2f, 3));
        // Three monkeys had the same idea.
        var fur = new Ramp(0x2C2438, 0x6C5C64, 0xB09C94, 0xF0E0D0);
        foreach (var (x, y, k) in new[] { (0.255f, 0.795f, 1f), (0.285f, 0.808f, 0.8f), (0.215f, 0.805f, 1.05f) })
        {
            float cx = e.X(x), cy = e.Y(y), r = 11 * k * U;
            for (int yy = (int)(-r * 1.1f); yy < r * 0.9f; yy++) for (int xx = (int)-r; xx <= r; xx++) { float d = xx * xx / (r * r) + yy * yy / (r * r * 1.1f); if (d > 1) continue; float fx = xx / r - 0.12f, fy = yy / r - 0.10f; bool face = fx * fx / 0.30f + fy * fy / 0.26f < 1; near.Set((int)cx + xx, (int)(cy - r) + yy, face ? fy is > -0.16f and < 0.0f && MathF.Abs(MathF.Abs(fx) - 0.24f) < 0.11f ? Tone.Rgb(0x34182C) : new Ramp(0x9C4C54, 0xE88C84, 0xFFC8B4)[0.56f - fy * 0.2f] : fur[0.54f - xx / r * 0.12f - yy / r * 0.22f + (N.H(xx, yy, 3) - 0.5f) * 0.2f]); }
            for (int yy = 0; yy < r * 0.6f; yy++) for (int xx = (int)(-r * 1.2f); xx <= r * 1.2f; xx++) if (xx * xx < r * r * 1.4f) near.Set((int)cx + xx, (int)(cy - r * 0.2f) + yy, yy < r * 0.16f ? Tone.Rgb(0xE0FFF8) : water[0.46f + (N.V(xx / 5f, yy / 2f, 4) - 0.5f) * 0.4f]);
            for (int xx = (int)(-r * 0.7f); xx <= r * 0.7f; xx++) for (int yy = 0; yy < 3 * U * MathF.Sqrt(1 - xx * xx / (r * r * 0.5f)); yy++) near.Set((int)cx + xx, (int)(cy - r * 2.06f) - yy, white[0.8f]);
        }
        for (int i = 0; i < 6; i++) e.Stir(new Smoke(e, e.X(0.22f + 0.10f * i), pool.Y - 8 * U + 8 * U * R(), 0xF0F0FF, 90, 10, 9, 34, 0.20f, 10));
        e.Stir(new MistBanks(e, 12, hz + 20 * U, pool.Y, 0xF4ECFF, 0.20f, 5, 60));

        var front = e.Sheet(1);
        var dark = new Ramp(0x080C24, 0x142040, 0x24405C, 0x587C88);
        var rime = new Ramp(0x18265C, 0x3C5498, 0x8098D0, 0xDCE4FC);
        Brush.Spruce(front, e.X(0.035f), e.Y(1.05f), 350 * U, dark, V(0.6f, -0.5f), 71, 0.28f, rime, 0.22f); Brush.Spruce(front, e.X(0.975f), e.Y(1.05f), 290 * U, dark, V(-0.6f, -0.5f), 74, 0.28f, rime, 0.23f);
        float Edge(float x) => e.Y(0.975f) - 34 * U * N.Smooth(0.26f, 0, x / W) - 34 * U * N.Smooth(0.76f, 1, x / W) + (N.V(x / (44 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, Edge, H, rime, (x, y) => 0.60f - (y - Edge(x)) / (70 * U) + (N.F(x / (30 * U), y / (7 * U), 3, 3) - 0.5f) * 0.36f, rng, 4, 11, 0.05f);
        e.Stir(new Falling(e, 60, new uint[] { 0xFFFFFF, 0xE0E8FF }, 14, 5, 9, 3));
    }

    // ───────────────────────── The whale ─────────────────────────

    static void WhaleBay(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.49f);
        var toSun = V(0.6f, -0.55f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x5C94C8, 0x88B8DC, 0xBCD8E4, 0xF0E4D8, 0xFFE0BC), 5, 0.05f);
        Brush.Glow(sky, e.X(0.84f), hz - 40 * U, 260 * U, 130 * U, 0xFFF4D0, 0.7f);
        Brush.Streaks(sky, e.Y(0.03f), e.Y(0.30f), new Ramp(0x9CC0DC, 0xD8E4E8, 0xFFF4E4), 11, 0.36f, 1, 200 * U, 8 * U);
        var white = new Ramp(0x7090BC, 0xA8C0D8, 0xE4ECF0, 0xFFF8EC, 0xFFFFFF);
        var far = e.Sheet(0.03f);
        Brush.Peaks(far, Brush.Range(hz + 4 * U, 61, 0.55f, (e.X(0.02f), 110 * U, 150 * U), (e.X(0.18f), 142 * U, 160 * U), (e.X(0.36f), 92 * U, 130 * U), (e.X(0.62f), 74 * U, 130 * U), (e.X(0.80f), 106 * U, 150 * U), (e.X(0.98f), 84 * U, 130 * U)), hz + 2, new Ramp(0x5474A0, 0x7C94B4, 0xB4B8C4, 0xF4DCC4), white, toSun, 9, hz - 30 * U, 34 * U, 0.50f);
        Brush.Haze(far, hz - 34 * U, hz + 6 * U, 0xF0E4DC, 0.55f, 4, 0.5f);
        // The glacier comes down between them and ends in a wall of blue.
        var ice = new Ramp(0x1C5C9C, 0x3C90C4, 0x7CC4E0, 0xCCECF4, 0xFFFFFF);
        var gl = e.Sheet(0.05f);
        float Wall(float x) => hz - (40 + 11 * N.F(x / (9 * U), 1, 5, 2) + 9 * N.V(x / (40 * U), 1, 6)) * U * N.Smooth(e.X(0.29f), e.X(0.36f), x) * N.Smooth(e.X(0.74f), e.X(0.66f), x) + 3 * U;
        gl.Each((int)e.X(0.27f), 0, (int)e.X(0.76f), (int)hz + 3, (x, y) =>
        {
            float top = Wall(x), u = (x - e.X(0.51f)) / (e.X(0.72f) - e.X(0.51f)), up = hz - (70 + 34 * (1 - u * u)) * U;
            if (y > top) { float crack = N.V(x / (4 * U), y / (36 * U), 3); return ice[0.52f + (crack - 0.5f) * 0.7f - (y - top) / (90 * U) + (N.V(x / (12 * U), 2, 8) - 0.5f) * 0.3f + (y < top + 2 * U ? 0.3f : 0)]; }
            if (y < up + 40 * U * MathF.Abs(u) || top > hz) return null;
            float v = (y - up) / (top - up), fold = N.V((x - e.X(0.51f)) / ((5 + 16 * v) * U) + 40, v * 3, 7);
            return ice[0.80f + (fold - 0.5f) * 0.5f];
        });
        var sea = e.Sheet(0.06f);
        Brush.Water(sea, new[] { sky, far, gl }, hz + 2 * U, H, new Ramp(0xB8D0D8, 0x6CA0BC, 0x347098, 0x1C4C78, 0x10345C), 5, 0.9f, 0.60f, null, 0.86f);
        sea.Over(0, (int)hz, W, H, (x, y, was) => { float d = (y - hz) / (H - hz), w = N.F(x / ((26 + 90 * d) * U), y / ((1.6f + 9 * d) * U), 33, 3); return w > 0.65f ? was + (V3.One - was) * 0.26f : w < 0.37f ? was * 0.86f : was; });
        void Floe(Sheet s, float x, float y, float w, float h, int seed)
        {
            for (int xx = (int)-w; xx <= w; xx++) { float u = xx / w, top = h * (0.4f + 0.8f * N.F(xx / (w * 0.4f) + seed, 1, seed, 3)) * (1 - MathF.Pow(MathF.Abs(u), 3)), deep = h * 0.34f * (1 - u * u); for (int yy = (int)-top; yy < deep; yy++) s.Set((int)x + xx, (int)y + yy, yy > 0 ? ice[0.36f - yy / deep * 0.2f] : ice[0.74f + (u * toSun.X) * 0.2f + (-yy / (top + 1)) * 0.12f + (N.V(xx / (4 * U), yy / (7 * U), seed) - 0.5f) * 0.4f]); }
        }
        foreach (var (x, y, w, h, s) in new[] { (0.12f, 10f, 26f, 12f, 1), (0.22f, 20f, 18f, 7f, 2), (0.90f, 14f, 32f, 18f, 3), (0.76f, 9f, 15f, 6f, 4), (0.95f, 40f, 34f, 13f, 5), (0.06f, 46f, 40f, 15f, 6), (0.42f, 14f, 13f, 4f, 7) }) Floe(sea, e.X(x), hz + y * U, w * U, h * U, s);
        e.Stir(new Glitter(e, Enumerable.Range(0, 100).Select(_ => { float d = MathF.Pow(R(), 1.4f); return (e.X(0.80f) + (R() - 0.5f) * (120 + 300 * d) * U, hz + 5 * U + d * (H - hz) * 0.8f); }), 0xFFFFF4, 1, 1.4f, 3));
        e.Stir(new Birds(e, 9, e.X(0.60f), e.Y(0.27f), 140 * U, 0x4C6484));

        // And up she comes, half out of the sea, and turns on her side in the air.
        var mid = e.Sheet(0.22f);
        var skin = new Ramp(0x0A1830, 0x1C3450, 0x3C5C78, 0x7C98A8, 0xD8E8E8);
        var belly = new Ramp(0x5C7488, 0xA0B4BC, 0xE0E4DC, 0xFFFFF4);
        var baseAt = V(e.X(0.705f), e.Y(0.685f));
        var axis = V2.Normalize(V(-0.46f, -1));
        var across = V(-axis.Y, axis.X);
        float lenW = 142 * U;
        for (float t = -0.12f; t < 1; t += 0.4f / lenW)
        {
            float half = 33 * U * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, t), 2.7f)), 0.62f) * (0.86f + 0.14f * MathF.Min(1, t * 3 + 0.4f));
            var m = baseAt + axis * lenW * t + across * MathF.Sin(t * 2.2f) * 13 * U;
            for (float s = -half; s <= half; s += 0.5f)
            {
                float u = s / half;
                bool below = u < -0.14f + 0.10f * MathF.Sin(t * 4) && t > 0.02f;
                float groove = MathF.Abs(MathF.Sin(u * 15)) < 0.34f ? -0.18f : 0.02f;
                mid.Set((int)(m.X + across.X * s), (int)(m.Y + across.Y * s), below ? belly[0.62f + u * 0.18f + groove] : skin[0.44f + u * 0.34f - u * u * 0.12f + (N.V(s / (3 * U), t * 40, 3) > 0.86f ? 0.22f : 0)]);
            }
        }
        // Her eye, the corner of her mouth, and one long flipper flung out.
        var eyeAt = baseAt + axis * lenW * 0.60f + across * -1 * U;
        for (int y = -2; y <= 1; y++) for (int x = -1; x <= 2; x++) mid.Set((int)eyeAt.X + x, (int)eyeAt.Y + y, Tone.Rgb(x == 0 && y == -1 ? 0xFFFFFFu : 0x080C18));
        for (float t = 0.62f; t < 0.99f; t += 0.003f) { var m = baseAt + axis * lenW * t + across * (MathF.Sin(t * 2.2f) * 13 - 6 * (1 - t) * 3) * U; mid.Set((int)m.X, (int)m.Y, skin[0.1f]); mid.Set((int)m.X + 1, (int)m.Y, skin[0.1f]); }
        void Flipper(V2 a, V2 b, V2 c, float w) { for (float t = 0; t < 1; t += 0.005f) { var p = V2.Lerp(V2.Lerp(a, b, t), V2.Lerp(b, c, t), t); float half = w * MathF.Sin(MathF.Min(1, t * 1.1f + 0.24f) * 3.0f); for (float s = -half; s <= half; s += 0.5f) mid.Set((int)(p.X + s * 0.4f), (int)(p.Y + s), s > half * 0.3f ? belly[0.7f - t * 0.2f] : skin[0.52f - s / half * 0.2f]); } }
        Flipper(baseAt + axis * lenW * 0.42f + across * -20 * U, baseAt + axis * lenW * 0.52f + across * -66 * U, baseAt + axis * lenW * 0.30f + across * -98 * U, 9 * U);
        // The sea falls off her, white.
        for (int i = 0; i < 2600; i++) { float a = R() * 2 - 1, h = MathF.Pow(R(), 1.7f), x = baseAt.X + a * (54 + 34 * h) * U, y = baseAt.Y + 9 * U - h * 58 * U * (1 - a * a * 0.7f) + 6 * U * R(); if (N.F(x / (6 * U), y / (9 * U), 7, 3) > 0.36f + h * 0.22f) mid.Lay((int)x, (int)y, Tone.Rgb(R() < 0.7f ? 0xFFFFFFu : 0xC0E0EC), 0.9f); }
        for (int y = (int)(-4 * U); y < 14 * U; y++) for (int x = (int)(-96 * U); x < 96 * U; x++) { float q = x * x / (9216 * U * U) + y * y / (196 * U * U); if (q < 1 && N.F(x / (10 * U), y / (2.4f * U), 9, 3) > 0.40f + q * 0.22f) mid.Set((int)baseAt.X + x, (int)(baseAt.Y + 8 * U) + y, Tone.Rgb(0xF8FFFF)); }
        e.Stir(new Splash(e, Enumerable.Range(0, 50).Select(_ => (baseAt.X + (R() - 0.5f) * 190 * U, baseAt.Y + (4 + 14 * R()) * U)), 40, 0xFFFFFF));
        e.Stir(new Sparks(e, baseAt.X, baseAt.Y - 8 * U, 110 * U, 60, 26, 0, 0xFFFFFF, 0xD8F0F8, 0xB0D8E8));

        // Their boat, not very big beside her.
        var near = e.Sheet(0.45f);
        var hull = new Ramp(0x3C1018, 0x84282C, 0xCC5440, 0xFF9C6C, 0xFFE4C0);
        var wood = new Ramp(0x241820, 0x5C4038, 0x9C7450, 0xE0B478, 0xFFE8B8);
        var at = V(e.X(0.285f), e.Y(0.830f));
        RowBoat(near, at, 98 * U, hull, wood);
        if (e.Friend is { } friend) new Figure(near, friend, at.X + 36 * U, at.Y + 1 * U, U * 1.44f, toSun, 0.52f, 0x7CA4B8, 0.06f).Side(wave: true);
        new Figure(near, e.Look, at.X - 22 * U, at.Y - 6 * U, U * 1.44f, toSun, 0.52f, 0x7CA4B8, 0.06f).Sit();
        RowBoatSide(near, at, 98 * U, hull);
        for (int y = 0; y < 18 * U; y++) for (int x = (int)(-94 * U); x < 94 * U; x++) if (N.V(x / 11f, y / 1.4f, 5) > 0.32f + y / (24 * U)) sea.Lay((int)at.X + x, (int)(at.Y + 20 * U) + y, Tone.Rgb(0x103050), 0.6f);

        var front = e.Sheet(1);
        Floe(front, e.X(0.96f), e.Y(0.985f), 96 * U, 58 * U, 11); Floe(front, e.X(0.03f), e.Y(1.0f), 70 * U, 40 * U, 13); Floe(front, e.X(0.55f), e.Y(1.02f), 90 * U, 20 * U, 15);
        Brush.Sink(front, e.Y(0.93f), H, 0x103860, 0.3f);
    }

    // ───────────────────────── The monastery above the clouds ─────────────────────────

    static void CloudMonastery(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float sea = e.Y(0.66f);
        var moon = V(e.X(0.625f), e.Y(0.335f));
        var sky = e.Sheet(0);
        Brush.Sky(sky, sea, new Ramp(0x101440, 0x24286C, 0x4C4090, 0x8C5C9C, 0xD88C9C, 0xFFC4A0), 5, 0.05f);
        sky.Each(0, (int)sea - 1, W, H, (_, y) => Tone.Mix(Tone.Rgb(0xFFC4A0), Tone.Rgb(0xB87CA8), (y - sea) / (H - sea) * 1.6f));
        Brush.Stars(sky, e.Y(0.40f), 190, rng);
        // The moon comes up behind it, enormous.
        Brush.Disc(sky, moon.X, moon.Y, 88 * U, 0xFFF4DC, 0xFFD8C0, 70 * U, 0.5f);
        sky.Over((int)(moon.X - 90 * U), (int)(moon.Y - 90 * U), (int)(moon.X + 90 * U), (int)(moon.Y + 90 * U), (x, y, was) => { float d = V(x - moon.X, y - moon.Y).Length() / (88 * U); return d > 1 ? was : was - Tone.Rgb(0x34405C) * N.Smooth(0.46f, 0.70f, N.F(x / (40 * U), y / (34 * U), 9, 4)) * 0.36f; });
        Brush.Streaks(sky, e.Y(0.34f), e.Y(0.60f), new Ramp(0x4C3C80, 0xA4709C, 0xF0A09C, 0xFFD0B0), 19, 0.28f, 1, 210 * U, 8 * U);
        e.Stir(new Birds(e, 7, e.X(0.52f), e.Y(0.24f), 90 * U, 0x4C3C74, across: true));

        var rock = new Ramp(0x100E30, 0x2C2450, 0x5C4470, 0xA0748C, 0xF0B8A4);
        var pine = new Ramp(0x0C1030, 0x1C2444, 0x34445C, 0x74787C);
        var light = V(-0.5f, -0.5f);
        void Pillar(Sheet s, float cx, float top, float w0, float w1, float air, int seed)
        {
            var c = rock.Through(0xC88CA0, air);
            Brush.Rock(s, (int)(cx - w1 * 1.4f), (int)(top - 12 * U), (int)(cx + w1 * 1.4f), H, (x, y) => { float t = (y - top) / (H - top), half = (w0 + (w1 - w0) * MathF.Pow(MathF.Max(0, t), 0.8f)) * (1 + (N.F(y / (26 * U), 3, seed, 3) - 0.5f) * 0.5f); return y > top + (N.V(x / (12 * U), 1, seed) - 0.5f) * 9 * U && MathF.Abs(x - cx - (N.V(y / (50 * U), 1, seed + 2) - 0.5f) * 16 * U) < half; }, c, (x, y) => 0.48f - (x - cx) / w1 * 0.24f - (y - top) / H * 0.2f, light, seed, 15 * U, 2.8f);
        }
        var far = e.Sheet(0.05f);
        Pillar(far, e.X(0.16f), e.Y(0.42f), 16 * U, 34 * U, 0.50f, 3); Pillar(far, e.X(0.265f), e.Y(0.52f), 13 * U, 26 * U, 0.56f, 5); Pillar(far, e.X(0.92f), e.Y(0.38f), 18 * U, 40 * U, 0.46f, 7);
        foreach (var (x, y) in new[] { (0.16f, 0.42f), (0.92f, 0.38f), (0.265f, 0.52f) }) for (int i = 0; i < 6; i++) Brush.FarTree(far, e.X(x) + (R() - 0.5f) * 30 * U, e.Y(y) + 4 * U, (7 + 6 * R()) * U, pine.Through(0xC88CA0, 0.4f), light, rng);
        var cl = new Ramp(0x443C78, 0x74589C, 0xB87CA8, 0xF0A8A8, 0xFFD4BC, 0xFFF4E4);
        Brush.Cumulus(far, e.X(-0.05f), e.X(0.55f), sea + 14 * U, sea - 34 * U, cl, new V3(0.4f, -0.7f, 0.4f), 5, 13 * U); Brush.Cumulus(far, e.X(0.5f), e.X(1.08f), sea + 12 * U, sea - 30 * U, cl, new V3(-0.2f, -0.7f, 0.4f), 9, 12 * U);

        // The rock it stands on, and roof over roof up to the bell.
        var main = e.Sheet(0.12f);
        float px = e.X(0.655f), py = e.Y(0.465f);
        Pillar(main, px, py, 62 * U, 104 * U, 0.10f, 11);
        for (int i = 0; i < 16; i++) { float x = px + (R() - 0.5f) * 130 * U, y = py + (6 + 60 * R()) * U; Brush.Crown(main, x, y, (8 + 6 * R()) * U, (5 + 3 * R()) * U, pine, light, rng, 0.34f, 0, 1, 6); }
        var wall = new Ramp(0x2C2040, 0x74505C, 0xC89880, 0xFFE0B8);
        var beam = new Ramp(0x24101C, 0x6C2428, 0xB8483C, 0xF08860);
        var tile = new Ramp(0x101834, 0x24385C, 0x4C6C84, 0xA4B4AC);
        void Hall(float cx, float foot, float w, float h, float roof)
        {
            for (int y = 0; y < h; y++) for (int x = (int)(-w / 2); x < w / 2; x++) { float u = (x + w / 2) / (9 * U), f = u - MathF.Floor(u); main.Set((int)cx + x, (int)foot - y, f < 0.18f ? beam[0.56f] : y > h * 0.3f && y < h * 0.76f && (int)u % 2 == 1 ? Tone.Mix(Build.Lit, Build.Bright, 0.2f + 0.3f * N.V(x, y, 3)) : wall[0.46f - x / w * 0.2f]); }
            for (int y = 0; y < roof; y++) { float t = y / roof, half = w * (0.72f * MathF.Pow(1 - t, 1.6f) + 0.12f); for (int x = (int)-half; x <= half; x++) main.Set((int)cx + x, (int)(foot - h - y - 6 * U * MathF.Pow(MathF.Abs(x) / (w * 0.84f), 4)), tile[0.44f - x / (w * 2.4f) + (y < 2 * U ? 0.26f : 0) + (x % 3 == 0 ? -0.08f : 0)]); }
        }
        Hall(px - 36 * U, py + 8 * U, 46 * U, 18 * U, 15 * U); Hall(px + 38 * U, py + 5 * U, 42 * U, 17 * U, 14 * U); Hall(px + 2 * U, py - 2 * U, 62 * U, 22 * U, 17 * U); Hall(px + 2 * U, py - 38 * U, 42 * U, 17 * U, 14 * U); Hall(px + 2 * U, py - 67 * U, 25 * U, 14 * U, 17 * U);
        Brush.Beam(main, V(px + 2 * U, py - 95 * U), V(px + 2 * U, py - 110 * U), 2 * U, Brass, 0.7f, -1, 3);
        e.Stir(new Flicker(new[] { (px, py - 12 * U, 50 * U), (px - 36 * U, py, 30 * U), (px + 38 * U, py - 2 * U, 30 * U) }, 0xFFA848, 0.16f, 0.2f, 1.6f));
        // A bridge of ropes, from our rock to theirs.
        var bridge = e.Sheet(0.20f);
        var a0 = V(e.X(0.300f), e.Y(0.735f));
        var a1 = V(px - 58 * U, py + 26 * U);
        for (float t = 0; t < 1; t += 0.0012f)
        {
            var p = V2.Lerp(a0, a1, t) + V(0, 46 * U * 4 * t * (1 - t));
            float k = 1.5f - t;
            foreach (float up in new[] { 24f, 0f }) for (int q = 0; q < MathF.Max(1, 1.6f * k * U); q++) bridge.Set((int)p.X, (int)(p.Y - up * k * 0.72f * U) + q, Build.Timber[0.5f]);
            float b = t * 60;
            if (b - MathF.Floor(b) < 0.5f) for (int q = 0; q < 3.4f * k * U; q++) bridge.Set((int)p.X, (int)p.Y + q, Build.Timber[0.62f]);
            if (MathF.Abs(t * 26 - MathF.Round(t * 26)) < 0.02f) for (int q = 0; q < 17 * k * U; q++) bridge.Set((int)p.X, (int)p.Y - q, Build.Timber[0.4f]);
            if (MathF.Abs(t * 9 - MathF.Round(t * 9)) < 0.006f && t is > 0.05f and < 0.95f) for (int y = 0; y < 8 * k * U; y++) for (int x = 0; x < 6 * k * U; x++) bridge.Set((int)p.X + x, (int)(p.Y - 17 * k * U) + y, Hue(new uint[] { 0xE84C40, 0xF0C040, 0x4CA878, 0x5080D0, 0xF4F0E0 }[(int)MathF.Round(t * 9) % 5])[0.5f]);
        }
        Brush.Cumulus(bridge, e.X(0.30f), e.X(1.10f), H, sea + 6 * U, cl, new V3(-0.1f, -0.8f, 0.4f), 21, 19 * U);
        e.Stir(new MistBanks(e, 14, sea - 6 * U, sea + 60 * U, 0xFFE0D8, 0.20f, 7, 80));

        // Our own rock, with a lantern on a post and a crooked pine.
        var near = e.Sheet(0.5f);
        float Ledge(float x) => e.Y(0.835f) + 9 * U * (N.V(x / (24 * U), 1, 3) - 0.5f) + 300 * U * MathF.Pow(MathF.Max(0, x / W - 0.46f) * 2.2f, 2);
        Brush.Rock(near, 0, 0, W, H, (x, y) => y > Ledge(x), rock, (x, y) => 0.52f - (y - Ledge(x)) / (150 * U) * 0.4f, V(0.5f, -0.6f), 31, 26 * U, 1.0f);
        Brush.Slope(near, x => x < e.X(0.50f) ? Ledge(x) - 1 * U : H * 2, H * 0.89f, new Ramp(0x141C38, 0x2C4048, 0x5C7054, 0xB0AC78), (x, y) => y < Ledge(x) + 7 * U ? 0.56f : 0.30f, rng, 2, 5, 0.1f);
        var at = V(e.X(0.300f), Ledge(e.X(0.300f)) + 9 * U);
        Two(e, near, at.X, at.Y, U * 1.46f, V(0.5f, -0.5f), 0.46f, 0x54407C, 0.10f, f => f.Side(), f => f.Side(wave: true), 33, 0, false);
        var lampPost = Build.LampPost(near, e.X(0.445f), Ledge(e.X(0.445f)) + 6 * U, 62 * U, 0.4f);
        e.Stir(new Flicker(new[] { (lampPost.X, lampPost.Y, 12 * U), (lampPost.X, lampPost.Y, 66 * U) }, 0xFFB450, 0.26f, 0.2f, 3));

        var front = e.Sheet(1);
        Oak(e, front, V(e.X(-0.02f), e.Y(0.99f)), 380 * U, new Ramp(0x0A0820, 0x1C1430, 0x3C2840, 0x7C5464), new Ramp(0x080C28, 0x14203C, 0x2C4450, 0x6C7C70, 0xD8B890), rng, V(0.6f, -0.5f), 1.0f, 1, 0.8f, 0, 0.55f);
        Verge(e, front, new Ramp(0x080820, 0x141834, 0x283848, 0x605C60, 0xD8A890), V(0.4f, -0.6f), (0.34f, 34), (0.70f, 30), 16, 42, 26, 0x080820, Hue(0xD870A0), Hue(0xF0E0F0));
    }

    // ───────────────────────── Falling stars ─────────────────────────

    static void FallingStars(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.66f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x080C28, 0x101C48, 0x203870, 0x3C6090, 0x7C98A4, 0xD8C8A0), 5, 0.05f);
        Brush.Stars(sky, hz - 10 * U, (int)(620 * W / 668f), rng);
        Galaxy(e, sky, V(e.X(0.90f), hz), V(e.X(0.52f), -80 * U), hz, 66, 0.8f);
        // They all come from one spot, up on the left.
        var from = V(e.X(0.26f), e.Y(-0.10f));
        foreach (var (a, d, l, k) in new[] { (0.62f, 170f, 120f, 1f), (0.95f, 130f, 90f, 0.9f), (0.36f, 240f, 150f, 1f), (1.35f, 150f, 74f, 0.8f), (0.50f, 380f, 110f, 0.7f), (0.80f, 290f, 80f, 0.8f), (1.12f, 250f, 60f, 0.7f), (1.75f, 130f, 60f, 0.8f), (0.20f, 330f, 90f, 0.6f), (2.1f, 150f, 50f, 0.7f) })
        {
            var dir = V(MathF.Cos(a), MathF.Sin(a));
            for (float t = 0; t < 1; t += 0.3f / (l * U)) { var p = from + dir * (d + l * t) * U; if (p.Y > hz - 30 * U) break; float w = MathF.Max(1, 2.6f * k * t * U); var c = Tone.Mix(Tone.Rgb(0x70B0E8), Tone.Rgb(0xFFFFF0), t); for (float s = -w / 2; s <= w / 2; s++) sky.Lay((int)(p.X - dir.Y * s), (int)(p.Y + dir.X * s), c, t * t * k); }
            var end = from + dir * (d + l) * U;
            if (end.Y < hz - 30 * U) Brush.Glow(sky, end.X, end.Y, 9 * k * U, 9 * k * U, 0xFFFFF0, 0.9f);
        }
        for (int i = 0; i < 3; i++) e.Stir(new Shooting(e, W, hz * (0.45f + 0.15f * i), 0xF8FCFF, i * 7));
        e.Stir(new Glitter(e, Enumerable.Range(0, 80).Select(_ => (R() * W, R() * (hz - 50 * U))), 0xFFFFFF, 1, 1.2f, 1, 3));
        var far = e.Sheet(0.05f);
        Brush.Slope(far, Brush.Ridge(hz - 14 * U, 17 * U, 170 * U, 6), H, new Ramp(0x182C54, 0x30486C, 0x74807C), (x, y) => 0.40f + (N.F(x / (30 * U), y / (9 * U), 4, 3) - 0.5f) * 0.4f, rng, 3, 7, 0.14f);
        for (int i = 0; i < 60; i++) Brush.FarTree(far, R() * W, hz + 5 * U * R(), (6 + 8 * R()) * U, new Ramp(0x0C1C3C, 0x1C3450, 0x485C5C), V(0, -0.7f), rng);
        foreach (var (x, y) in new[] { (0.14f, 2f), (0.17f, 4f), (0.88f, 1f) }) Build.Cottage(far, e.X(x), hz + y * U, 14 * U, Build.Plaster.Through(0x24345C, 0.6f), Build.Tiles.Through(0x24345C, 0.6f), 1, 0.36f, true, rng);

        // A mown meadow, with the hay standing in heaps.
        var field = e.Sheet(0.18f);
        var hay = new Ramp(0x14203C, 0x343C48, 0x6C6850, 0xB8A464, 0xF8E4A0);
        field.Each(0, (int)hz - 4, W, H, (x, y) =>
        {
            float top = hz + 3 * U + (N.V(x / (50 * U), 3, 5) - 0.5f) * 8 * U;
            if (y < top) return null;
            float d = (y - hz) / (H - hz), row = (x - e.X(0.5f)) / (y - hz + 26 * U) * 5.4f, f = row - MathF.Floor(row);
            return hay[0.46f - d * 0.10f + (f < 0.4f ? 0.10f : -0.05f) + (N.F(x / (12 * U), y / (3 * U), 5, 3) - 0.5f) * 0.4f + 0.1f * MathF.Exp(-d * 8)];
        });
        void Stack(Sheet s, float x, float foot, float r, float tone, int seed)
        {
            for (int y = 0; y < r * 1.7f; y++) { float t = y / (r * 1.7f), half = r * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(t, 1.9f)), 0.62f) * (0.93f + 0.14f * MathF.Sin(t * 3)); for (int xx = (int)-half; xx <= half; xx++) s.Set((int)x + xx, (int)foot - y, hay[tone - xx / half * 0.20f + t * 0.12f + (N.V((x + xx) / (1.8f * U) + y * 0.3f, y / (5 * U), seed) - 0.5f) * 0.4f]); }
            Brush.Beam(s, V(x, foot - r * 1.6f), V(x + 1, foot - r * 2.0f), 2 * U, Build.Timber, 0.36f, -1, 3);
        }
        foreach (var (x, y, r) in new[] { (0.10f, 16f, 13f), (0.24f, 13f, 11f), (0.38f, 20f, 15f), (0.55f, 14f, 11f), (0.92f, 18f, 14f), (0.83f, 13f, 10f), (0.065f, 40f, 25f) }) Stack(field, e.X(x), hz + y * U, r * U, 0.42f, (int)(x * 100));
        // The cart, heaped high, and the two on top of it, looking up.
        var mid = e.Sheet(0.45f);
        var wood = new Ramp(0x100C1C, 0x2C2030, 0x5C4440, 0x9C7C5C, 0xE8CC94);
        var cart = V(e.X(0.650f), e.Y(0.905f));
        Props.Gear(mid, cart.X - 62 * U, cart.Y - 22 * U, 24 * U, 0, wood, V(-0.4f, -0.6f), 0.2f, 0.50f, 10); Props.Gear(mid, cart.X + 66 * U, cart.Y - 22 * U, 24 * U, 0, wood, V(-0.4f, -0.6f), 0.5f, 0.50f, 10);
        for (int x = (int)(-112 * U); x <= 112 * U; x++) { float u = x / (112 * U), high = 50 * U * MathF.Pow(1 - u * u, 0.42f) + (N.V(x / (12 * U), 1, 4) - 0.5f) * 9 * U; for (int y = (int)-high; y < 9 * U; y++) mid.Set((int)cart.X + x, (int)(cart.Y - 48 * U) + y, hay[0.52f - (y + high) / (high + 9 * U) * 0.22f - u * 0.14f + (N.V((x + y * 0.6f) / (1.8f * U), y / (5 * U), 9) - 0.5f) * 0.44f]); }
        Brush.Planks(mid, (int)(cart.X - 100 * U), (int)(cart.Y - 44 * U), (int)(cart.X + 100 * U), (int)(cart.Y - 28 * U), wood, (x, _) => 0.46f - (x - cart.X) / (700 * U), 5, 8 * U, false);
        Brush.Beam(mid, V(cart.X - 96 * U, cart.Y - 32 * U), V(cart.X - 176 * U, cart.Y - 2 * U), 5 * U, wood, 0.46f, -1, 3);
        float top2 = cart.Y - 97 * U;
        if (e.Friend is { } friend) new Figure(mid, friend, cart.X + 26 * U, top2, U * 1.46f, V(-0.5f, -0.7f), 0.46f, 0x283C68, 0.10f, left: true).Sit();
        new Figure(mid, e.Look, cart.X - 26 * U, top2, U * 1.46f, V(-0.5f, -0.7f), 0.46f, 0x283C68, 0.10f).Sit(mug: true);
        for (int i = 0; i < 90; i++) { float x = cart.X + (R() - 0.5f) * 150 * U, y = top2 + (6 + 14 * R()) * U; Brush.Blade(mid, x, y + 8 * U, (9 + 9 * R()) * U, (R() - 0.5f) * 1.4f, hay, 0.44f + 0.2f * R()); }
        var lamp = V(cart.X - 86 * U, cart.Y - 56 * U);
        Lantern(mid, lamp, 7 * U);
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y, 12 * U), (lamp.X, lamp.Y, 66 * U) }, 0xFFB050, 0.26f, 0.2f, 3));
        e.Stir(new Fireflies(e, 26, e.X(0.02f), hz + 14 * U, e.X(0.98f), e.Y(0.94f)));

        Verge(e, e.Sheet(1), new Ramp(0x060A20, 0x101C34, 0x243A44, 0x5C6C58, 0xD8D49C), V(0, -0.7f), (0.40f, 44), (0.86f, 30), 24, 62, 54, 0x060A20, Hue(0xE8E4F4), Hue(0x8C9CF0), Hue(0xF0D880));
    }
}
