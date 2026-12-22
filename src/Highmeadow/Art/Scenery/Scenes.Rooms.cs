using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>The pictures with rooms and houses in them.</summary>
public static partial class Scenery
{
    static Appearance Folk(string id) => VillagerDb.FolkByKey(id)!.Look.Clone();

    static readonly Ramp WarmGlass = new(0x8A3A14, 0xE0822E, 0xFFBE52, 0xFFE79C, 0xFFFBE0);
    static readonly Ramp Brass = new(0x3A2008, 0x8A5A1A, 0xD09A3A, 0xFFE08A, 0xFFF8D0);
    static readonly Ramp ColdWood = new(0x0E0A14, 0x241A20, 0x46302A, 0x6E4A34, 0x9E7048, 0xD0A06A);

    /// <summary>A window in a wall that faces us: a frame, bars across, and light (or the sky) behind.</summary>
    static void WindowIn(Space sp, float x0, float y0, float x1, float y1, float z, Func<Spot, Mat?> glass, Ramp frame, float t = 0, int across = 2, int up = 2)
    {
        const float f = 0.07f;
        var wood = Stuff.Boards(frame, 0.08f, true, 3, t);
        sp.Box(x0 - f, y0 - f * 1.5f, z - 0.09f, x1 + f, y0, z, wood); sp.Box(x0 - f, y1, z - 0.07f, x1 + f, y1 + f, z, wood);
        sp.Box(x0 - f, y0, z - 0.06f, x0, y1, z, wood); sp.Box(x1, y0, z - 0.06f, x1 + f, y1, z, wood);
        for (int i = 1; i < across; i++) { float x = x0 + (x1 - x0) * i / across; sp.Box(x - 0.022f, y0, z - 0.05f, x + 0.022f, y1, z, wood); }
        for (int i = 1; i < up; i++) { float y = y0 + (y1 - y0) * i / up; sp.Box(x0, y - 0.022f, z - 0.05f, x1, y + 0.022f, z, wood); }
        sp.Box(x0, y0, z - 0.012f, x1, y1, z, glass, casts: false);
    }

    /// <summary>A lit window with curtains drawn to the sides.</summary>
    static Func<Spot, Mat?> LitWindow(float x0, float y0, float x1, float y1, Ramp? curtain = null) => s =>
    {
        float u = (s.P.X - x0) / (x1 - x0), v = (s.P.Y - y0) / (y1 - y0), side = MathF.Abs(u * 2 - 1);
        if (curtain != null && side > 0.5f + 0.34f * v * v - 0.1f * (1 - v)) return new Mat(curtain, 0.5f + MathF.Sin(u * 46) * 0.16f + (1 - side) * 0.3f, 1);
        return new Mat(WarmGlass, 0.74f - MathF.Abs(u - 0.45f) * 0.36f - MathF.Abs(v - 0.5f) * 0.3f, 1);
    };

    /// <summary>A lantern hanging at a spot: its light flickers.</summary>
    static void HangLantern(Easel e, Space sp, Sheet s, float x, float y, float z, float size = 0.3f, float cord = 0.3f)
    {
        var at = sp.At(x, y, z);
        float q = sp.Scale(z) * size;
        for (int i = 0; i < sp.Scale(z) * cord; i++) s.Set((int)at.X, (int)(at.Y - q * 0.6f - i), Build.Iron[0.3f]);
        for (int yy = (int)(-q * 0.62f); yy <= q * 0.5f; yy++)
            for (int xx = (int)(-q * 0.34f); xx <= q * 0.34f; xx++)
            {
                float w = yy < -q * 0.34f ? q * 0.3f * (yy + q * 0.64f) / (q * 0.3f) : q * 0.3f;
                if (MathF.Abs(xx) > w) continue;
                bool iron = yy < -q * 0.32f || yy > q * 0.36f || MathF.Abs(xx) > w - 1;
                s.Set((int)at.X + xx, (int)at.Y + yy, iron ? Build.Iron[0.36f + (xx < 0 ? 0.2f : 0)] : WarmGlass[0.95f - MathF.Abs(xx) / (w + 0.1f) * 0.3f]);
            }
        e.Stir(new Flicker(new[] { (at.X, at.Y, q * 1.1f), (at.X, at.Y, q * 3.4f) }, 0xFFB050, 0.3f, 0.2f, 3));
    }

    // ───────────────────────── Tea on the porch ─────────────────────────

    static void Porch(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.56f);
        var toSun = V(0.85f, -0.3f);

        // Dusk: the last orange along the hills, violet and blue above, the first stars.
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1A2050, 0x2C2E6A, 0x4A3E80, 0x7E5088, 0xBE6480, 0xF08A64, 0xFFBE66, 0xFFE394), 4, 0.05f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xE08A64));
        Brush.Stars(sky, hz * 0.55f, (int)(90 * W / 668f), rng);
        Brush.Moon(sky, e.X(0.84f), e.Y(0.13f), 10 * U, 0xFFF4D8, 0xB8A0D0, 60 * U, 0.34f, 0.92f, 0.7f);
        Brush.Glow(sky, e.X(0.86f), hz, 260 * U, 90 * U, 0xFFE08A, 0.7f);
        Brush.Streaks(sky, e.Y(0.10f), hz - 6 * U, new Ramp(0x4A3A74, 0x7E4C80, 0xD06A72, 0xFF9E66, 0xFFD48A), 21, 0.52f, 1, 130 * U, 10 * U);

        var far = e.Sheet(0.1f);
        Brush.Slope(far, Brush.Ridge(hz - 10 * U, 22 * U, 160 * U, 8), H, new Ramp(0x4E3A6C, 0x6E4C78, 0x9A6078), (x, y) => 0.8f - (y - hz + 20 * U) / (70 * U), rng, 3, 7, 0.1f);
        Brush.Slope(far, Brush.Ridge(hz + 8 * U, 16 * U, 120 * U, 12), H, new Ramp(0x2E2A54, 0x443660, 0x68486C), (x, y) => 0.8f - (y - hz) / (80 * U), rng, 3, 7, 0.12f);
        // The valley floor with a lake that keeps the last light, and the village's windows.
        float vb = e.Y(0.80f);
        Brush.Slope(far, x => hz + 14 * U, H, new Ramp(0x181C3C, 0x26284A, 0x3C3858, 0x5C4A62), (x, y) => 0.66f - (y - hz) / (vb - hz) * 0.4f + (N.F(x / 30f, y / 6f, 5, 3) - 0.5f) * 0.6f, rng, 3, 8, 0.2f);
        var lake = new Ramp(0x6A4A78, 0xC06A78, 0xFF9E68, 0xFFD68A);
        var glints = new List<(float, float)>();
        for (int y = (int)(hz + 19 * U); y < hz + 45 * U; y++)
            for (int x = (int)e.X(0.6f); x < W; x++)
            {
                float t = (y - hz - 19 * U) / (26 * U), cx = e.X(0.87f), wide = 128 * U * MathF.Sin(MathF.PI * MathF.Pow(t, 0.7f)) * (0.8f + 0.3f * N.V(y / (5 * U), 2, 3));
                if (MathF.Abs(x - cx + 30 * U * t) > wide) continue;
                far.Set(x, y, lake[0.8f - t * 0.55f + (N.V(x / 16f, y / 1.2f, 9) - 0.5f) * 0.5f]);
                if (rng.NextDouble() < 0.02) glints.Add((x, y));
            }
        var dusk = new Ramp(0x10142C, 0x1C2040, 0x302C52, 0x54405E);
        foreach (var (tx, ty) in Enumerable.Range(0, 130).Select(_ => (e.X(0.5f + 0.55f * (float)rng.NextDouble()), hz + (20 + 60 * (float)rng.NextDouble()) * U)).OrderBy(p => p.Item2))
        {
            if (far.Get((int)tx, (int)ty).X > 0.6f) continue;
            float d = (ty - hz) / (80 * U);
            Brush.FarTree(far, tx, ty, (3 + 9 * d) * U, dusk, toSun, rng);
        }
        foreach (var (hx, hy) in Enumerable.Range(0, 24).Select(_ => (e.X(0.69f) + (float)(rng.NextDouble() + rng.NextDouble() - 1) * 66 * U, hz + (52 + 24 * (float)rng.NextDouble()) * U)).OrderBy(p => p.Item2))
            Build.Cottage(far, hx, hy, (10 + 5 * (float)rng.NextDouble()) * U, new Ramp(0x1E1C38, 0x3A3252, 0x6A4E62), new Ramp(0x181830, 0x2C2644, 0x4C3850), 1, 0.45f, true, rng);
        Brush.Haze(far, hz - 4 * U, hz + 50 * U, 0xB46A78, 0.3f, 6);
        e.Stir(new Glitter(e, glints.Take(30), 0xFFF0C0, 0.9f, 0.8f, 3));
        e.Stir(new Smoke(e, e.X(0.70f), hz + 48 * U, 0x9A7A90, 40, 20, 1, 6, 0.24f));
        e.Stir(new Birds(e, 5, e.X(0.74f), e.Y(0.30f), 120 * U, 0x2A2450));

        // The house from the garden, the porch along its front.
        var home = e.Sheet(0.55f);
        var lawn = new Ramp(0x0A1020, 0x141E2C, 0x223430, 0x3A5038, 0x66743E, 0xA0964E);
        float Lawn(float x) => e.Y(0.735f) + 12 * U * N.Smooth(0.5f, 1.05f, x / W) + (N.V(x / (40 * U), 3, 5) - 0.5f) * 6 * U;
        Brush.Slope(home, Lawn, H, lawn, (x, y) => 0.36f + (N.F(x / 34f, y / 9f, 8, 3) - 0.5f) * 0.4f - (y - Lawn(x)) / H * 0.5f, rng, 2, 6, 0.2f);
        var sp = new Space(e, e.X(0.575f), hz - 10 * U, 415 * U) { Sky = 0.2f, Up = 0.05f, From = V3.Normalize(new V3(0.8f, 0.3f, 0.3f)), Corners = 0.14f };
        var logs = new Ramp(0x120C14, 0x2C1C1E, 0x55342A, 0x865638, 0xC0884E, 0xF4C47C);
        const float deck = -0.72f, wall = 9;
        sp.Box(-14, deck, wall, -1, 2.35f, wall + 0.25f, Stuff.Logs(logs, 0.235f, 3, 0.02f));
        // The gable end, in the last light.
        sp.Pane(new(-1, -1.5f, wall), new(0, 0, 4.4f), new(0, 7, 0), Stuff.Logs(logs, 0.235f, 5, 0.06f).But(s => s.V > 3.75f + (2.2f - MathF.Abs(s.U - 2.2f)) * 1.02f));
        sp.Pane(new(-0.98f, 2.0f, wall + 1.75f), new(0, 0, 0.9f), new(0, 0.9f, 0), Stuff.Glow(WarmGlass, 0.72f), false);
        // The roof, front and back.
        var slate = new Ramp(0x0E0C1C, 0x201C34, 0x3A2E48, 0x664A58, 0xA47060);
        sp.Pane(new(-14.4f, 2.12f, wall - 0.35f), new(13.8f, 0, 0), new(0, 2.65f, 2.55f), Stuff.Shingles(slate, 0.26f, 0.3f, 6, 0.12f, 0.36f, new Ramp(0x0E1618, 0x243026, 0x46502E)));
        sp.Pane(new(-0.7f, 2.05f, wall - 0.4f), new(0, 2.7f, 2.6f), new(0, 0.18f, 0), Stuff.Boards(logs, 0.2f, true, 4, 0.16f));
        sp.Box(-4.6f, 3.4f, 10.4f, -3.9f, 5.6f, 11.1f, Stuff.Stones(Build.Stone.Through(0x5A4468, 0.3f), 0.16f, 0.26f, 9, 0.12f));
        sp.Box(-4.7f, 5.6f, 10.3f, -3.8f, 5.72f, 11.2f, Stuff.Plain(Build.Stone.Through(0x5A4468, 0.3f), 0.2f));
        // The porch: its floor, steps, posts and roof.
        sp.Box(-14, deck - 0.1f, 6.6f, -0.75f, deck, wall, Stuff.Boards(logs, 0.17f, false, 7, 0.06f, 0.35f));
        sp.Box(-14, -1.6f, 6.75f, -0.9f, deck - 0.1f, wall, Stuff.Stones(Build.Stone.Through(0x3A3050, 0.35f), 0.17f, 0.3f, 12, -0.12f));
        for (int i = 0; i < 2; i++) sp.Box(-5.9f, deck - 0.26f - 0.2f * i, 6.6f - 0.34f * (i + 1), -4.3f, deck - 0.12f - 0.2f * i, 6.6f - 0.34f * i, Stuff.Boards(logs, 0.17f, true, 8 + i, 0.08f));
        foreach (float x in new[] { -0.95f, -3.7f, -6.5f, -9.3f }) sp.Box(x - 0.08f, deck, 6.72f, x + 0.08f, 1.62f, 6.88f, Stuff.Boards(logs, 0.2f, false, (int)(x * 7) + 90, 0.06f));
        sp.Box(-14.2f, 1.6f, 6.66f, -0.72f, 1.8f, 6.92f, Stuff.Boards(logs, 0.24f, true, 31, 0.04f));
        for (float x = -12; x < -0.8f; x += 0.62f) sp.Pane(new(x, 1.86f, 6.45f), new(0.1f, 0, 0), new(0, 0.42f, 2.55f), Stuff.Boards(logs, 0.12f, false, 17, 0.02f), false);
        sp.Pane(new(-14.4f, 1.9f, 6.3f), new(13.9f, 0, 0), new(0, 0.44f, 2.7f), Stuff.Boards(logs, 0.2f, true, 33, 0.02f));
        sp.Box(-14.4f, 1.84f, 6.24f, -0.5f, 2.0f, 6.32f, Stuff.Boards(logs, 0.2f, true, 35, 0.16f));
        // Rails, but not where one sits to look at the view.
        foreach (var (x0, x1) in new[] { (-3.7f, -0.95f), (-9.3f, -6.5f) })
        {
            sp.Box(x0, -0.06f, 6.77f, x1, 0.02f, 6.85f, Stuff.Boards(logs, 0.1f, true, 41, 0.12f));
            if (x0 < -5) for (float x = x0 + 0.22f; x < x1; x += 0.24f) sp.Box(x, deck, 6.79f, x + 0.05f, -0.06f, 6.83f, Stuff.Plain(logs, 0.05f));
        }
        WindowIn(sp, -3.35f, -0.12f, -1.85f, 1.12f, wall, LitWindow(-3.35f, -0.12f, -1.85f, 1.12f, new Ramp(0x6A2418, 0xC05A34, 0xF0A060)), logs, 0.12f, 3, 2);
        WindowIn(sp, -8.1f, -0.12f, -6.6f, 1.12f, wall, LitWindow(-8.1f, -0.12f, -6.6f, 1.12f, new Ramp(0x6A2418, 0xC05A34, 0xF0A060)), logs, 0.12f, 3, 2);
        sp.Box(-5.62f, deck, wall - 0.06f, -4.62f, 1.3f, wall, Stuff.Boards(new Ramp(0x101820, 0x1E3438, 0x34585A, 0x5C8478, 0x9CB898), 0.2f, false, 51, 0.06f));
        sp.Box(-5.74f, deck, wall - 0.1f, -5.62f, 1.42f, wall, Stuff.Plain(logs, 0.14f)); sp.Box(-4.62f, deck, wall - 0.1f, -4.5f, 1.42f, wall, Stuff.Plain(logs, 0.14f)); sp.Box(-5.74f, 1.3f, wall - 0.1f, -4.5f, 1.42f, wall, Stuff.Plain(logs, 0.16f));
        // The bench, a small table, a crate and a barrel.
        sp.Box(-2.75f, -0.34f, 7.75f, -1.5f, -0.27f, 8.3f, Stuff.Boards(logs, 0.14f, true, 61, 0.16f));
        sp.Box(-2.7f, deck, 7.8f, -2.62f, -0.34f, 7.88f, Stuff.Plain(logs, 0.05f)); sp.Box(-1.62f, deck, 7.8f, -1.54f, -0.34f, 7.88f, Stuff.Plain(logs, 0.05f));
        sp.Box(-2.75f, -0.27f, 8.3f, -1.5f, 0.22f, 8.36f, Stuff.Boards(logs, 0.12f, false, 63, 0.1f));
        sp.Drum(-3.35f, 8.0f, 0.3f, -0.2f, -0.15f, Stuff.Boards(logs, 0.12f, false, 65, 0.2f)); sp.Drum(-3.35f, 8.0f, 0.05f, deck, -0.2f, Stuff.Plain(logs, 0));
        sp.Drum(-3.42f, 7.95f, 0.1f, -0.15f, 0.03f, Stuff.Plain(new Ramp(0x1E2A48, 0x4A6A9A, 0xA8C4E0, 0xF0F8FF), 0.2f), 0.07f);
        sp.Drum(-7.4f, 8.2f, 0.3f, deck, 0.0f, s => new Mat(logs, 0.08f + (s.N.Y < 0.5f && (MathF.Abs(s.V - 0.16f) < 0.03f || MathF.Abs(s.V - 0.56f) < 0.03f) ? -0.2f : (N.H((int)(s.U * 11), 1, 3) - 0.5f) * 0.14f)));
        sp.Box(-6.35f, deck, 7.0f, -5.95f, -0.42f, 7.4f, Stuff.Boards(logs, 0.12f, true, 67, 0.12f));
        sp.Lamp(-2.6f, 0.5f, wall - 0.5f, 5.5f, 0.62f, 0xFFA040, true, 0.7f);
        sp.Lamp(-7.3f, 0.5f, wall - 0.5f, 5.5f, 0.6f, 0xFFA040, true, 0.7f);
        sp.Lamp(-4.75f, 1.05f, 7.0f, 6, 0.55f, 0xFFB050, true);
        sp.Sun(new V3(0.9f, 0.10f, 0.42f), 0.2f, 0xFF7A60);
        sp.Paint(home);
        // Light from the porch falls on the grass.
        var door = sp.At(-5, -1.5f, 6);
        Brush.Lamp(home, door.X, door.Y + 6 * U, 190 * U, 40 * U, 0xFFA850, 0.62f, (x, y) => sp.Z(x, y) > 100 ? 1 : 0);
        Brush.Lamp(home, sp.At(-1.6f, 0, 7).X, door.Y + 4 * U, 90 * U, 26 * U, 0xFFA850, 0.45f, (x, y) => sp.Z(x, y) > 100 ? 1 : 0);
        var seat = sp.At(-1.92f, -0.27f, 8.0f);
        V2 mug = default;
        sp.Stand(home, 7.9f, t => mug = new Figure(t, e.Look, seat.X, seat.Y, sp.Scale(8) * 0.0262f, V(-0.75f, -0.5f), 0.5f, 0x2A2048, 0.12f).Sit(mug: true));
        // A friend comes up the path to the step, with something in their hands.
        if (e.Friend is { } friend)
        {
            var by = sp.At(-3.05f, deck, 7.9f);
            sp.Stand(home, 7.85f, t => new Figure(t, friend, by.X, by.Y, sp.Scale(8) * 0.0302f, V(-0.75f, -0.5f), 0.5f, 0x2A2048, 0.12f).Side(carry: true, what: 0xE0C8A0));
        }
        var cat = sp.At(-1.22f, deck, 7.2f);
        sp.Stand(home, 7.1f, t => Build.Cat(t, cat.X, cat.Y, sp.Scale(7.2f) * 0.0215f, new Ramp(0x2A1410, 0x7A3E1E, 0xC87A34, 0xF4B868), 0.42f, V(-0.8f, -0.4f), false));
        // Pots of flowers on the steps and along the rail, a climbing rose on the posts.
        var leaf = new Ramp(0x0A1220, 0x142428, 0x28422E, 0x4C6A36, 0x8C9648, 0xD8C870);
        var rose = new Ramp(0x3A1230, 0x86284C, 0xD85464, 0xFF9A84, 0xFFDCC0);
        foreach (var (x, z, n) in new[] { (-0.98f, 6.7f, 44), (-3.7f, 6.7f, 26), (-6.5f, 6.7f, 34), (-9.3f, 6.7f, 26) })
            for (int i = 0; i < n; i++)
            {
                float t = MathF.Pow((float)rng.NextDouble(), 0.7f), y = deck - 0.5f + t * 2.65f, spread = 0.16f + 0.3f * MathF.Pow(t, 4) * 2;
                var q = sp.At(x + ((float)rng.NextDouble() - 0.5f) * spread * 2.6f, y, z);
                Brush.Clump(home, q.X, q.Y, (4 + 5 * (float)rng.NextDouble()) * U, (3 + 4 * (float)rng.NextDouble()) * U, leaf, V(-0.5f, -0.6f), rng, 0.24f, 0.05f, 0.8f, 0.9f);
                if (rng.NextDouble() < 0.7) Brush.Rose(home, q.X + (float)(rng.NextDouble() - 0.5) * 9 * U, q.Y + (float)(rng.NextDouble() - 0.5) * 7 * U, (1.5f + 1.3f * (float)rng.NextDouble()) * U, rose, V(-0.4f, -0.7f), rng, 0.52f + 0.2f * (float)rng.NextDouble());
            }
        Brush.Grass(home, x => Lawn(x) + 6 * U, H + 10 * U, 5 * U, 15 * U, lawn, (x, y) => 0.42f + Tone.Lum(home.Get((int)Math.Clamp(x, 0, W - 1), (int)Math.Min(H - 1, y))) * 0.9f - (y - Lawn(x)) / H * 0.6f, rng, 0.1f, 0.42f, (x, y) => sp.Z((int)x, (int)y) > 100);
        HangLantern(e, sp, home, -4.75f, 1.12f, 7.0f, 0.36f, 0.4f);
        e.Stir(new Smoke(e, mug.X, mug.Y - 2 * U, 0xF0D8C8, 20, 5, 1, 3.4f, 0.3f, 6));
        e.Stir(new Smoke(e, sp.At(-4.25f, 5.75f, 10.7f).X, sp.At(-4.25f, 5.75f, 10.7f).Y, 0x8A7898, 50, 40, 2, 10, 0.26f));
        var glow = new List<(float, float, float)>();
        foreach (float x in new[] { -2.6f, -7.35f }) { var q = sp.At(x, 0.5f, wall); glow.Add((q.X, q.Y, 66 * U)); }
        e.Stir(new Flicker(glow, 0xFF9A40, 0.16f, 0.25f, 2.4f));
        e.Stir(new Fireflies(e, 24, e.X(0.30f), e.Y(0.64f), e.X(1), e.Y(0.94f)));

        // In front: the garden's roses and tall grass, dark against the light.
        var front = e.Sheet(1);
        var shade = new Ramp(0x070A16, 0x0E1624, 0x182A2C, 0x2C4632, 0x58683A, 0xA08C4C);
        float Edge(float x) => e.Y(0.945f) - 30 * U * N.Smooth(0.30f, 0, x / W) - 52 * U * N.Smooth(0.62f, 1.03f, x / W) + (N.V(x / (24 * U), 6, 4) - 0.5f) * 12 * U;
        Brush.Slope(front, x => Edge(x) + 4 * U, H, shade, (x, y) => 0.1f, rng, 3, 8, 0.08f);
        for (int i = 0; i < 46; i++)
        {
            float t = (float)rng.NextDouble(), x = e.X(0.72f + 0.33f * t), y = Edge(x) - (4 + 44 * t * (float)rng.NextDouble()) * U;
            Brush.Clump(front, x, y, (8 + 10 * (float)rng.NextDouble()) * U, (6 + 8 * (float)rng.NextDouble()) * U, shade, V(-0.8f, -0.4f), rng, 0.4f, 0, 0.84f, 0.9f, 0.5f);
        }
        for (int i = 0; i < 26; i++)
        {
            float t = (float)rng.NextDouble(), x = e.X(0.73f + 0.31f * t), y = Edge(x) - (6 + 52 * t * (float)rng.NextDouble()) * U;
            Brush.Rose(front, x, y, (2.4f + 2.8f * (float)rng.NextDouble()) * U, rose, V(-0.8f, -0.4f), rng, 0.36f + 0.24f * (float)rng.NextDouble());
        }
        Brush.Grass(front, Edge, H + 24 * U, 18 * U, 40 * U, shade, (x, y) => 0.56f - (y - Edge(x)) / H * 3 + 0.16f * N.Smooth(0.6f, 0.1f, x / W), rng, 0.2f, 0.8f);
        Brush.Sink(front, e.Y(0.87f), H, 0x080A18, 0.55f);
    }

    // ───────────────────────── Night at Dorran's forge ─────────────────────────

    static void Forge(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        // The night outside the window.
        var sky = e.Sheet(0);
        Brush.Sky(sky, e.Y(0.62f), new Ramp(0x0C1434, 0x16265A, 0x2C4A88, 0x5C86B8), 3, 0.05f);
        sky.Each(0, (int)e.Y(0.62f), W, H, (_, _) => Tone.Rgb(0x1C3058));
        Brush.Stars(sky, e.Y(0.6f), 260, rng);
        Brush.Moon(sky, e.X(0.895f), e.Y(0.245f), 12 * U, 0xF4FAFF, 0x9CC4F0, 70 * U, 0.6f, 0);

        var room = e.Sheet(0.45f);
        var sp = new Space(e, e.X(0.52f), e.Y(0.47f), 345 * U) { Sky = 0.1f, Up = 0.03f, Corners = 0.12f, CornerReach = 0.6f };
        var brick = new Ramp(0x0C0910, 0x24161A, 0x4A2A24, 0x7E4630, 0xB87446, 0xF0B070);
        var stone = new Ramp(0x0A0A14, 0x1C1C28, 0x34323C, 0x565050, 0x887A6C, 0xC4AC8C);
        var wood = new Ramp(0x0A080E, 0x1E1418, 0x3E2820, 0x68442C, 0x9C6E40, 0xD8A868);
        const float floor = -1.45f, top = 2.15f, back = 7;
        sp.Box(-3.9f, floor, back, 4, top, back + 0.3f, Stuff.Stones(stone, 0.24f, 0.44f, 3, 0.06f));
        sp.Pane(new(-3.7f, floor, 1), new(0, 0, 6), new(0, 3.6f, 0), Stuff.Stones(stone, 0.24f, 0.44f, 5, 0.04f));
        sp.Pane(new(3.7f, floor, 1), new(0, 0, 6), new(0, 3.6f, 0), Stuff.Stones(stone, 0.24f, 0.44f, 7, 0.04f).But(s => s.U > 3.0f && s.U < 4.5f && s.V > 1.35f && s.V < 2.75f));
        sp.Pane(new(-3.7f, floor, 1), new(7.4f, 0, 0), new(0, 0, 6), s => Stuff.Stones(stone, 0.62f, 0.8f, 9, 0.05f, 0.2f)(s));
        sp.Pane(new(-3.7f, top, 1), new(7.4f, 0, 0), new(0, 0, 6), Stuff.Boards(wood, 0.24f, false, 11, -0.04f));
        for (float z = 2.6f; z < 7; z += 1.45f) sp.Box(-3.7f, top - 0.24f, z, 3.7f, top, z + 0.2f, Stuff.Boards(wood, 0.3f, true, (int)(z * 9), 0.02f));
        sp.Box(-1.9f, floor, 5.6f, -1.72f, top, 5.78f, Stuff.Boards(wood, 0.2f, false, 21, 0.02f), true);
        // The window on the right, barred.
        var iron = Build.Iron;
        sp.Box(3.6f, floor + 1.27f, 3.92f, 3.78f, floor + 1.37f, 5.58f, Stuff.Boards(wood, 0.2f, false, 23, 0.1f));
        sp.Box(3.66f, floor + 1.35f, 4.72f, 3.72f, floor + 2.75f, 4.78f, Stuff.Plain(wood, 0.02f)); sp.Box(3.66f, floor + 2.02f, 4, 3.72f, floor + 2.08f, 5.5f, Stuff.Plain(wood, 0.02f));
        // The hearth: brick, waist high, coals glowing on top, a hood over it.
        const float hx0 = -3.35f, hx1 = -0.95f, hz0 = 5.55f, hy = -0.5f;
        sp.Box(hx0, floor, hz0, hx1, hy, back, Stuff.Stones(brick, 0.13f, 0.3f, 13, 0.06f, 0.22f, 1).But(s => s.N.Z < -0.5f && MathF.Pow((s.U + 2.15f) / 0.42f, 2) + MathF.Pow(MathF.Max(0, s.V + 1.05f) / 0.3f, 2) < 1 && s.V > floor + 0.04f, s => new Mat(brick, -0.2f)));
        sp.Box(hx0 - 0.05f, hy, hz0 - 0.06f, hx1 + 0.05f, hy + 0.09f, back, Stuff.Stones(stone, 0.3f, 0.6f, 15, 0.12f));
        sp.Pane(new(hx0, 0.72f, hz0 + 0.1f), new(hx1 - hx0, 0, 0), new(0, 1.5f, 0.75f), s => { float u = s.U / (hx1 - hx0), k = s.V / 1.68f; return u < 0.3f * k || u > 1 - 0.3f * k ? null : Stuff.Stones(brick, 0.13f, 0.3f, 17, 0.04f, 0.22f, 1)(s); });
        sp.Pane(new(hx1, 0.72f, hz0 + 0.1f), new(0, 0, 1.4f), new(-0.72f, 1.5f, 0.4f), Stuff.Stones(brick, 0.13f, 0.3f, 18, 0.0f, 0.22f, 1));
        sp.Box(hx0 - 0.06f, 0.6f, hz0 + 0.02f, hx1 + 0.06f, 0.74f, back, Stuff.Boards(wood, 0.3f, true, 19, 0.06f));
        // Coals.
        var coal = new Ramp(0x3A0C08, 0xB02A10, 0xFF6A1A, 0xFFB43A, 0xFFF0A0);
        sp.Pane(new(hx0 + 0.3f, hy + 0.12f, hz0 + 0.2f), new(1.8f, 0, 0), new(0, 0.1f, 1.1f), s => { float d = MathF.Pow((s.U - 0.9f) / 0.9f, 2) + MathF.Pow((s.V - 0.55f) / 0.55f, 2); return d > 1 ? null : new Mat(coal, 1.02f - d * 0.7f + (N.V(s.U * 15, s.V * 13, 4) - 0.5f) * 0.9f, 1); }, false);
        // The anvil on its block, a barrel of water, a bench, racks and tools.
        sp.Drum(0.35f, 4.75f, 0.32f, floor, -0.86f, s => new Mat(wood, 0.1f + (s.N.Y > 0.5f ? 0.1f - (MathF.Sqrt(s.U * s.U + s.V * s.V) * 22 % 1) * 0.08f : (N.F(s.U * 16, s.V * 2, 4, 3) - 0.5f) * 0.3f)));
        sp.Box(0.05f, -0.86f, 4.6f, 0.65f, -0.79f, 4.9f, Stuff.Plain(iron, 0.14f)); sp.Box(0.2f, -0.79f, 4.65f, 0.5f, -0.66f, 4.85f, Stuff.Plain(iron, 0.1f)); sp.Box(-0.02f, -0.66f, 4.58f, 0.72f, -0.5f, 4.92f, Stuff.Plain(iron, 0.24f));
        sp.Pane(new(0.72f, -0.66f, 4.66f), new(0.42f, 0.13f, 0.09f), new(0, 0.15f, 0), s => s.V > 0.15f - s.U * 0.1f ? null : new Mat(iron, 0.3f));
        sp.Box(-0.16f, -0.5f, 4.7f, 0.42f, -0.455f, 4.77f, Stuff.Glow(coal, 0.86f));
        void Cask(float x, float z, float r, float h, float t) => sp.Drum(x, z, r, floor, floor + h, s => s.N.Y > 0.5f ? new Mat(new Ramp(0x0A1420, 0x1E3448, 0x4A7088, 0x9AC0C8), 0.3f + (N.V(s.U * 12, s.V * 12, 3) - 0.5f) * 0.2f) : new Mat(MathF.Abs(s.V - h * 0.2f) < 0.035f || MathF.Abs(s.V - h * 0.78f) < 0.035f ? iron : wood, t + (N.H((int)MathF.Floor(s.U * 9), 2, 5) - 0.5f) * 0.16f + (s.U * 9 - MathF.Floor(s.U * 9) < 0.12f ? -0.16f : 0)));
        Cask(-0.62f, 5.9f, 0.3f, 0.8f, 0.1f); Cask(2.95f, 6.3f, 0.36f, 0.95f, 0.08f); Cask(-3.1f, 3.3f, 0.36f, 0.9f, 0.06f);
        sp.Box(1.0f, floor + 0.78f, 6.1f, 2.5f, floor + 0.86f, 6.95f, Stuff.Boards(wood, 0.16f, true, 27, 0.12f));
        foreach (float x in new[] { 1.05f, 2.36f }) sp.Box(x, floor, 6.15f, x + 0.1f, floor + 0.78f, 6.25f, Stuff.Plain(wood, 0.05f));
        sp.Box(1.1f, floor + 0.86f, 6.5f, 1.5f, floor + 0.96f, 6.7f, Stuff.Plain(new Ramp(0x2A1008, 0x8A4420, 0xE09050, 0xFFD8A0), 0.2f)); sp.Box(1.16f, floor + 0.96f, 6.52f, 1.46f, floor + 1.05f, 6.68f, Stuff.Plain(new Ramp(0x2A1008, 0x8A4420, 0xE09050, 0xFFD8A0), 0.24f));
        sp.Box(1.7f, floor + 0.86f, 6.4f, 2.2f, floor + 0.92f, 6.6f, Stuff.Plain(iron, 0.3f));
        // Shelves with what's finished, and the sign of the trade.
        sp.Box(0.7f, 0.78f, 6.72f, 2.9f, 0.84f, 7, Stuff.Boards(wood, 0.2f, true, 29, 0.1f));
        for (int i = 0; i < 6; i++) { float x = 0.86f + i * 0.34f; sp.Drum(x, 6.86f, 0.09f + 0.03f * (i % 3), 0.84f, 1.02f + 0.05f * (i % 2), Stuff.Plain(i % 3 == 0 ? Brass : iron, 0.2f), i % 2 == 0 ? 0.05f : -1); }
        sp.Lamp(-2.2f, -0.1f, 6.1f, 9.5f, 1.05f, 0xFF7A28, true, 0.5f);
        sp.Lamp(-2.2f, -0.2f, 5.4f, 4, 0.5f, 0xFF8A30, false);
        sp.Lamp(2.4f, 1.1f, 5.6f, 3.2f, 0.36f, 0xFFB45A, true);
        sp.Sun(new V3(0.86f, 0.46f, 0.16f), 0.4f, 0x7AA8F0);
        sp.Paint(room);
        // Tools on the wall: tongs, hammers, horseshoes and three good blades.
        void Hang(float x, float y, float len, int kind)
        {
            var a = sp.At(x, y, back - 0.03f);
            float q = sp.Scale(back) * len;
            float t = 0.42f + 0.3f * MathF.Max(0, 1 - MathF.Abs(x + 2) / 5);
            if (kind == 0) { Brush.Beam(room, a, a + V(-q * 0.1f, q), 1.6f, iron, t, -1, 2); Brush.Beam(room, a + V(q * 0.06f, 0), a + V(q * 0.16f, q), 1.6f, iron, t, -1, 3); }
            else if (kind == 1) { Brush.Beam(room, a, a + V(0, q), 2, wood, t + 0.1f, -1, 4); Brush.Beam(room, a + V(-q * 0.24f, 1), a + V(q * 0.24f, 1), q * 0.24f, iron, t + 0.06f, -1, 5); }
            else if (kind == 2) for (float w = 0.6f; w < 5.7f; w += 0.08f) { room.Set((int)(a.X + MathF.Sin(w) * q * 0.4f), (int)(a.Y + q * 0.5f + MathF.Cos(w) * q * 0.46f), iron[t + 0.1f]); room.Set((int)(a.X + MathF.Sin(w) * q * 0.4f) + 1, (int)(a.Y + q * 0.5f + MathF.Cos(w) * q * 0.46f), iron[t - 0.1f]); }
            else { Brush.Beam(room, a + V(0, q * 0.2f), a + V(0, q), 3 * U + 1, new Ramp(0x2A3444, 0x6A7C94, 0xB8C8D8, 0xF8FCFF), t + 0.16f, -1, 6); Brush.Beam(room, a + V(-q * 0.13f, q * 0.2f), a + V(q * 0.13f, q * 0.2f), 2, Brass, t + 0.1f, -1, 7); Brush.Beam(room, a, a + V(0, q * 0.2f), 2, wood, t, -1, 8); }
        }
        Hang(-0.55f, 1.35f, 0.5f, 0); Hang(-0.25f, 1.38f, 0.46f, 1); Hang(0.1f, 1.36f, 0.42f, 0); Hang(-0.1f, 0.62f, 0.26f, 2); Hang(0.3f, 0.62f, 0.26f, 2);
        Hang(3.12f, 1.5f, 0.95f, 3); Hang(3.42f, 1.5f, 1.0f, 3); Hang(0.66f, 1.4f, 0.4f, 1);
        // The farmer watches, warming their hands.
        var by = sp.At(2.05f, floor, 5.1f);
        sp.Stand(room, 5.1f, t => new Figure(t, e.Look, by.X, by.Y, sp.Scale(5.1f) * 0.0315f, V(-1, -0.1f), 0.42f, 0x141428, 0.24f, left: true).Side());
        Shadow(room, by, sp.Scale(5.1f), 1.6f, 0.5f);
        var glow = sp.At(-2.2f, -0.15f, 6);
        e.Stir(new Flames(e, glow.X, sp.At(0, hy + 0.12f, 6).Y, 62 * U, 44 * U, 5));
        e.Stir(new Flicker(new[] { (glow.X, glow.Y, 150 * U), (glow.X, glow.Y, 60 * U) }, 0xFF7020, 0.3f, 0.4f, 5));
        e.Stir(new Sparks(e, glow.X, glow.Y, 40 * U, 20, 7));

        // Dorran at the anvil, and the sparks his hammer strikes.
        var at = sp.At(-0.3f, floor, 4.6f);
        float k = sp.Scale(4.6f) * 0.0325f;
        var dorran = Folk("dorran");
        var hot = sp.At(0.2f, -0.46f, 4.7f);
        var sparks = new Sparks(e, hot.X + 4 * U, hot.Y, 4, 46, 0, 1.7f);
        const int poses = 9;
        int fw = (int)(96 * k), fh = (int)(84 * k), ox = (int)(34 * k), oy = (int)(80 * k);
        var shots = new Sheet[poses];
        for (int i = 0; i < poses; i++)
        {
            shots[i] = new Sheet(fw, fh, 0);
            new Figure(shots[i], dorran, ox, oy, k, V(-0.9f, 0.1f), 0.5f, 0x1A1018, 0.12f).Smith(i / (poses - 1f));
        }
        Shadow(room, at, sp.Scale(4.6f), 1.5f, 0.6f);
        var man = new Frames(at.X - ox, at.Y - oy, fw, fh, shots.Select(e.Colour).ToArray(), 1);
        // He lifts it slowly, holds it, and brings it down just as the sparks fly.
        man.Which = _ =>
        {
            float since = sparks.Since, left = 1.7f - since;
            if (left < 0.16f) return (int)Math.Clamp((1 - left / 0.16f) * (poses - 1), 0, poses - 1);
            if (since < 0.14f) return poses - 1;
            if (since < 0.8f) return (int)Math.Clamp((1 - N.Smooth(0.14f, 0.8f, since)) * (poses - 1), 0, poses - 1);
            return 0;
        };
        e.Stir(man);
        e.Stir(sparks);
        e.Stir(new Flicker(new[] { (hot.X, hot.Y, 26 * U) }, 0xFF8A30, 0.36f, 0.3f, 4));
        HangLantern(e, sp, room, 2.4f, 1.12f, 5.6f, 0.34f, 0.6f);
        var pane = sp.At(3.7f, 0.6f, 4.75f);
        e.Stir(new Motes(e, 50, e.X(0.60f), e.Y(0.36f), e.X(0.94f), e.Y(0.86f), (x, y) => { float u = (pane.X - x) / (150 * U), c = pane.Y + (pane.X - x) * 0.86f; return u < 0 || u > 1 ? 0 : MathF.Max(0, 1 - MathF.Abs(y - c) / (40 * U)) * 0.5f; }, 0xB8D4FF));

        // In front, dark: a post, chains and a workbench.
        var front = e.Sheet(1);
        var dark = new Ramp(0x050408, 0x0E0A10, 0x1E1418, 0x3E2620, 0x7A4826);
        Brush.Planks(front, (int)e.X(-0.05f), 0, (int)e.X(0.045f), H, dark, (x, y) => 0.3f + (x - e.X(0.0f)) / (40 * U) * 0.3f, 4, 12 * U);
        var nsp = new Space(e, e.X(0.52f), e.Y(0.47f), 345 * U) { Sky = 0.16f, Up = 0.1f, Corners = 0 };
        nsp.Box(0.16f, -0.88f, 1.5f, 3, -0.78f, 2.0f, Stuff.Boards(dark, 0.13f, true, 6, 0.1f, 0.6f));
        nsp.Box(0.24f, -1.6f, 1.6f, 0.36f, -0.88f, 1.7f, Stuff.Plain(dark, 0)); nsp.Lamp(-1.4f, 0.5f, 2.6f, 5, 0.55f, 0xFF8030, false);
        nsp.Paint(front);
        // A helmet, an ingot stack and a pair of gloves on the bench.
        var hel = V(e.X(0.86f), e.Y(0.945f));
        for (int y = (int)(-30 * U); y <= 0; y++)
            for (int x = (int)(-17 * U); x <= 17 * U; x++)
            {
                float u = x / (17 * U), v = y / (30 * U);
                if (u * u + MathF.Pow(MathF.Max(0, -v - 0.42f) / 0.58f, 2) > 1) continue;
                bool slit = v > -0.52f && v < -0.4f && u < 0.4f || u > -0.42f && u < -0.3f && v > -0.42f;
                front.Set((int)hel.X + x, (int)hel.Y + y, slit ? dark[0] : new Ramp(0x0A0A12, 0x2A2A36, 0x5E5650, 0xC08A50, 0xFFD890)[0.46f - u * 0.4f - v * 0.1f + (MathF.Abs(u) < 0.06f ? 0.1f : 0)]);
            }
        for (int i = 0; i < 5; i++)
        {
            float x = e.X(0.66f) + (i % 3) * 19 * U + (i > 2 ? 9 * U : 0), y = e.Y(0.935f) - (i > 2 ? 8 * U : 0);
            for (int b = 0; b < 8 * U; b++) for (int a = 0; a < 17 * U - b * 0.5f; a++) front.Set((int)(x + a + b * 0.25f), (int)(y - b), Brass.Through(0x3A1810, 0.35f)[0.3f + b / (8 * U) * 0.5f - a / (17 * U) * 0.25f]);
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x06040A, 0.6f);
    }

    /// <summary>The soft dark under somebody's feet.</summary>
    static void Shadow(Sheet s, V2 at, float scale, float wide, float k)
    {
        float rx = scale * 0.3f * wide, ry = scale * 0.07f;
        for (int y = (int)-ry; y <= ry; y++)
            for (int x = (int)-rx; x <= rx; x++)
            {
                float d = x * x / (rx * rx) + y * y / (ry * ry);
                if (d < 1) s.Tint((int)at.X + x, (int)at.Y + y, Tone.Rgb(0x04040A), k * (1 - d));
            }
    }

    // ───────────────────────── The hall of books ─────────────────────────

    static void Books(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        // The view through the tall window: a cloud over a lake.
        var sky = e.Sheet(0);
        float hz = e.Y(0.60f);
        Brush.Sky(sky, hz, new Ramp(0x3E78A8, 0x5E9CC0, 0x94C4D0, 0xCCE4DC, 0xF0F4DC), 5, 0.04f);
        Brush.Cumulus(sky, e.X(0.42f), e.X(0.74f), hz - 14 * U, e.Y(0.10f), new Ramp(0x8AA0BC, 0xA8B4C4, 0xD0CCCC, 0xF0E4CC, 0xFFF8E0), new V3(-0.7f, -0.6f, 0.4f), 14, 17 * U);
        Brush.Slope(sky, Brush.Ridge(hz - 8 * U, 10 * U, 60 * U, 5), H, new Ramp(0x5A8090, 0x7CA09C, 0xA8C0A4), (x, y) => 0.7f, rng, 3, 6, 0.2f);
        sky.Each(0, (int)hz, W, H, (x, y) => new Ramp(0x4E8CA4, 0x86BCC0, 0xD0ECD8, 0xFFFFF0)[0.4f + (N.F(x / 14f, y / 1.3f, 8, 3) - 0.5f) * 1.6f]);
        e.Stir(new Glitter(e, Enumerable.Range(0, 40).Select(_ => (e.X(0.46f + 0.18f * (float)rng.NextDouble()), hz + (float)rng.NextDouble() * 40 * U)), 0xFFFFFF, 1, 1, 3));

        var hall = e.Sheet(0.4f);
        const float floor = -1.55f, top = 4.7f, back = 12.6f;
        var sp = new Space(e, e.X(0.545f), e.Y(0.56f), 335 * U) { Sky = 0.13f, Up = 0.05f, From = V3.Normalize(new V3(0, 0.35f, 1)), Corners = 0.14f, CornerReach = 0.8f, Air = 0x5A8078, Far = 26 };
        var oak = new Ramp(0x0C1016, 0x1C2222, 0x3A3626, 0x64522E, 0xA0803E, 0xE4C46C);
        var wall = new Ramp(0x101820, 0x22322E, 0x44543E, 0x74805A, 0xB0B482, 0xE8E4B4);
        var covers = new[] { new Ramp(0x140C10, 0x48201E, 0x8A3A2C, 0xC87850), new Ramp(0x0A1418, 0x1C3C3C, 0x3A6A5C, 0x84A880), new Ramp(0x120E0C, 0x46341E, 0x8A6A34, 0xD8B468), new Ramp(0x0C1020, 0x22305A, 0x4A6090, 0x98B0C4), new Ramp(0x140E10, 0x3E2A22, 0x74523A, 0xBC9468), new Ramp(0x101410, 0x3A4426, 0x6E7A3C, 0xB8BC74), new Ramp(0x1A1412, 0x6A5A42, 0xB4A074, 0xECDCA8) };
        // The end wall with its window: three lights and a round arch.
        bool Hole(float x, float y)
        {
            float ax = MathF.Abs(x);
            if (y < 0.1f || ax > 1.62f) return false;
            if (ax is > 0.5f and < 0.62f || MathF.Abs(y - 1.55f) < 0.05f && ax < 1.7f) return false;
            float r = y - 2.9f;
            return r < 0 || ax * ax + r * r < 1.62f * 1.62f && !(r < 0.07f) && !(MathF.Abs(MathF.Sqrt(ax * ax + r * r) - 0.85f) < 0.05f);
        }
        sp.Box(-5, floor, back, 5, top, back + 0.5f, Stuff.Stones(wall, 0.34f, 0.66f, 3, 0.02f, 0.16f).But(s => Hole(s.P.X, s.P.Y)));
        // Thin leads in the glass.
        sp.Pane(new(-1.62f, 0.1f, back + 0.2f), new(3.24f, 0, 0), new(0, 4.5f, 0), s => (MathF.Abs(s.U * 3.4f - MathF.Round(s.U * 3.4f)) < 0.05f || MathF.Abs(s.V * 2.6f - MathF.Round(s.V * 2.6f)) < 0.045f) && Hole(s.U - 1.62f, s.V + 0.1f) ? new Mat(oak, 0.05f) : null, false);
        sp.Pane(new(-3.6f, floor, 1), new(7.2f, 0, 0), new(0, 0, 12), s =>
        {
            // A long carpet down the middle, boards at its sides.
            float x = MathF.Abs(s.U - 3.6f);
            if (x < 0.86f)
            {
                var red = new Ramp(0x1C0A14, 0x4E1A24, 0x8E2E30, 0xCC5E44, 0xF8B070);
                float d = MathF.Abs((s.U * 2.2f + s.V * 2.2f) % 1 - 0.5f) + MathF.Abs((s.U * 2.2f - s.V * 2.2f + 90) % 1 - 0.5f);
                return new Mat(red, x > 0.72f ? (x > 0.8f ? 0.0f : 0.4f) : (d < 0.34f ? 0.22f : 0.06f) + (N.V(s.U * 30, s.V * 30, 3) - 0.5f) * 0.1f);
            }
            return Stuff.Boards(oak, 0.22f, false, 5, 0.12f)(s);
        });
        sp.Pane(new(-3.6f, top, 1), new(7.2f, 0, 0), new(0, 0, 12), Stuff.Boards(oak, 0.3f, false, 7, -0.06f));
        for (float z = 2.2f; z < 12; z += 1.75f)
        {
            sp.Box(-3.6f, top - 0.3f, z, 3.6f, top, z + 0.24f, Stuff.Boards(oak, 0.3f, true, (int)(z * 7), 0.02f));
            // Curved braces.
            for (int q = -1; q <= 1; q += 2) sp.Pane(new(q * 3.6f, top - 1.7f, z + 0.12f), new(q * -1.8f, 0, 0), new(0, 1.5f, 0), s => { float u = s.U / 1.8f, v = 1 - s.V / 1.5f, d = MathF.Sqrt((1 - u) * (1 - u) + v * v); return d is > 0.88f and < 1.02f ? new Mat(oak, 0.04f) : null; });
        }
        // Tall cases standing out into the hall on both sides, and shelves along the walls behind them.
        for (int q = -1; q <= 1; q += 2)
        {
            float side = q * 3.6f;
            sp.Pane(new(side, floor, 1), new(0, 0, 12), new(0, 6.3f, 0), Stuff.Books(oak, covers, 0.42f, 30 + q, -0.04f));
            for (int i = 0; i < 5; i++)
            {
                float z = 2.5f + i * 2.05f, x0 = q < 0 ? side : 1.75f, x1 = q < 0 ? -1.75f : side;
                int id = i * 2 + (q > 0 ? 1 : 0);
                var book = Stuff.Books(oak, covers, 0.4f, 40 + id * 3, 0.05f, 0.88f);
                sp.Box(x0, floor, z, x1, 2.75f, z + 0.55f, s => MathF.Abs(s.N.X) > 0.5f
                    // The end of a case: a carved panel.
                    ? new Mat(oak, 0.1f + (MathF.Abs(s.U - z - 0.275f) > 0.2f ? 0.06f : MathF.Abs(s.U - z - 0.275f) > 0.17f ? -0.16f : MathF.Abs(s.V - 0.4f) < 0.05f ? 0.14f : 0) + (N.F(s.U * 20, s.V * 2, 4 + id, 3) - 0.5f) * 0.2f)
                    : s.N.Y > 0.5f ? new Mat(oak, 0.1f) : book(s with { V = s.V - floor }));
                sp.Box(x0 - 0.06f, 2.75f, z - 0.07f, x1 + 0.06f, 2.92f, z + 0.62f, Stuff.Boards(oak, 0.12f, true, 9 + id, 0.14f));
                sp.Box(x0 - 0.04f, floor, z - 0.05f, x1 + 0.04f, floor + 0.16f, z + 0.6f, Stuff.Boards(oak, 0.12f, true, 12 + id, 0.06f));
                // Piles and a bust on top.
                if (id % 3 == 0) for (int b = 0; b < 4; b++) sp.Box(q * 2.4f - 0.2f + 0.02f * b, 2.92f + b * 0.09f, z + 0.1f, q * 2.4f + 0.22f - 0.03f * b, 3.0f + b * 0.09f, z + 0.45f, Stuff.Plain(covers[(id + b * 2) % covers.Length], 0.12f));
                if (id % 3 == 1) { sp.Drum(q * 2.3f, z + 0.28f, 0.14f, 2.92f, 3.06f, Stuff.Plain(Build.Plaster, 0.1f)); sp.Drum(q * 2.3f, z + 0.28f, 0.1f, 3.06f, 3.34f, Stuff.Plain(Build.Plaster, 0.1f), 0.12f); }
            }
        }
        // The long table on the carpet.
        void Table(float x0, float x1, float z0, float z1, float y)
        {
            sp.Box(x0, y - 0.08f, z0, x1, y, z1, Stuff.Boards(oak, 0.2f, false, 71, 0.2f));
            foreach (float x in new[] { x0 + 0.05f, x1 - 0.17f }) foreach (float z in new[] { z0 + 0.05f, z1 - 0.17f }) sp.Box(x, floor, z, x + 0.12f, y - 0.08f, z + 0.12f, Stuff.Plain(oak, 0.05f));
        }
        const float tab = -0.72f;
        Table(-1.35f, -0.1f, 5.1f, 6.5f, tab);
        for (int b = 0; b < 5; b++) sp.Box(-1.22f + 0.03f * (b % 2), tab + b * 0.075f, 5.25f, -0.86f + 0.03f * (b % 3), tab + 0.07f + b * 0.075f, 5.55f, Stuff.Plain(covers[(b * 3 + 1) % covers.Length], 0.12f));
        for (int b = 0; b < 3; b++) sp.Box(-0.5f, tab + b * 0.075f, 6.0f, -0.18f, tab + 0.07f + b * 0.075f, 6.3f, Stuff.Plain(covers[(b * 2 + 3) % covers.Length], 0.12f));
        sp.Box(-0.2f, -1.13f, 5.3f, 0.35f, -1.06f, 6.1f, Stuff.Boards(oak, 0.12f, true, 75, 0.12f));
        sp.Box(-0.16f, floor, 5.36f, -0.08f, -1.13f, 5.44f, Stuff.Plain(oak, 0)); sp.Box(0.23f, floor, 5.36f, 0.31f, -1.13f, 5.44f, Stuff.Plain(oak, 0));
        // A globe on its stand.
        sp.Drum(1.18f, 4.1f, 0.03f, floor, -0.95f, Stuff.Plain(Brass, 0)); sp.Drum(1.18f, 4.1f, 0.22f, floor, floor + 0.06f, Stuff.Plain(oak, 0.1f));
        sp.Sun(new V3(-0.24f, 0.36f, 0.9f), 0.62f, 0xFFE8A0);
        sp.Lamp(-0.95f, tab + 0.62f, 5.85f, 2.8f, 0.55f, 0xFFC060, true);
        sp.Lamp(-2.7f, 0.6f, 4.0f, 2.4f, 0.5f, 0xFFB050, true);
        sp.Paint(hall);
        // The globe itself.
        var gl = sp.At(1.18f, -0.7f, 4.1f);
        float gr = sp.Scale(4.1f) * 0.25f;
        for (int y = (int)-gr; y <= gr; y++)
            for (int x = (int)-gr; x <= gr; x++)
            {
                float u = x / gr, v = y / gr, d = u * u + v * v;
                if (d > 1) continue;
                float nz = MathF.Sqrt(1 - d);
                bool land = N.F((MathF.Atan2(u, nz) * 2 + 3) * 1.1f, v * 2.6f + 5, 12, 4) > 0.53f;
                hall.Set((int)gl.X + x, (int)gl.Y + y, (land ? new Ramp(0x1E1C10, 0x5E5A2C, 0xA89A50, 0xF0E0A0) : new Ramp(0x0E1C28, 0x2A5060, 0x5E9098, 0xC0E0D0))[0.46f - u * 0.2f - v * 0.34f]);
            }
        for (float w = -2.2f; w < 1.4f; w += 0.04f) hall.Set((int)(gl.X + MathF.Cos(w) * gr * 1.14f), (int)(gl.Y + MathF.Sin(w) * gr * 1.14f), Brass[0.6f]);
        // Aldous on the ladder's foot? No: on the bench, the farmer; Aldous stands by a case with an open book.
        var seat = sp.At(0.1f, -1.06f, 5.7f);
        sp.Stand(hall, 5.7f, t => new Figure(t, e.Look, seat.X, seat.Y, sp.Scale(5.7f) * 0.0262f, V(-0.2f, -0.8f), 0.5f, 0x203838, 0.12f, left: true).Sit(book: true));
        var old = sp.At(1.3f, floor, 7.6f);
        sp.Stand(hall, 7.6f, t => new Figure(t, Folk("aldous"), old.X, old.Y, sp.Scale(7.6f) * 0.031f, V(-0.3f, -0.8f), 0.46f, 0x3A5A54, 0.22f).Side(carry: true, what: 0x8A3A2C));
        // The cat has the warmest place there is.
        var cat = sp.At(-0.62f, tab, 5.3f);
        sp.Stand(hall, 5.25f, t => Build.Cat(t, cat.X, cat.Y + 1, sp.Scale(5.3f) * 0.02f, new Ramp(0x181410, 0x4A4038, 0x8E8070, 0xE4D8BC), 0.46f, V(-0.2f, -0.8f), true));
        // A lamp with a green shade.
        var lamp = sp.At(-0.95f, tab, 5.85f);
        float lq = sp.Scale(5.85f);
        for (int i = 0; i < lq * 0.4f; i++) hall.Set((int)lamp.X, (int)lamp.Y - i, Brass[0.6f]);
        for (int y = 0; y < lq * 0.17f; y++) for (int x = (int)(-lq * (0.08f + 0.7f * y / lq)); x <= lq * (0.08f + 0.7f * y / lq); x++) hall.Set((int)lamp.X + x, (int)(lamp.Y - lq * 0.56f) + y, new Ramp(0x0E3A28, 0x2A7A50, 0x7AD890, 0xE0FFC8)[0.4f + y / (lq * 0.17f) * 0.4f - MathF.Abs(x) / (lq * 0.22f) * 0.2f]);
        for (int x = (int)(-lq * 0.16f); x <= lq * 0.16f; x++) hall.Set((int)lamp.X + x, (int)(lamp.Y - lq * 0.39f), WarmGlass[0.95f]);
        // A ladder against the left-hand case.
        V2 L(float x, float y) => sp.At(x, y, 4.35f);
        Brush.Beam(hall, L(-2.75f, floor), L(-2.3f, 2.5f), 3 * U, oak, 0.5f, 1, 3); Brush.Beam(hall, L(-2.35f, floor), L(-1.95f, 2.5f), 3 * U, oak, 0.5f, 1, 4);
        for (float y = floor + 0.3f; y < 2.4f; y += 0.34f) { float t = (y - floor) / 4.05f; Brush.Beam(hall, L(-2.75f + 0.45f * t, y), L(-2.35f + 0.4f * t, y), 2.4f * U, oak, 0.58f, 1, 5); }
        // The shafts of light.
        var win = sp.At(0, 2.2f, back);
        Brush.Rays(hall, win.X - 60 * U, win.Y - 170 * U, 0.85f, 1.8f, 520 * U, 0xF0ECB8, 0.42f, 9, 3.2f);
        Brush.Lamp(hall, win.X, win.Y - 6 * U, 92 * U, 92 * U, 0xE8F4D0, 0.3f);
        e.Stir(new Motes(e, 130, e.X(0.26f), e.Y(0.2f), e.X(0.86f), e.Y(0.94f), (x, y) => { float dx = x - win.X + 60 * U, dy = y - win.Y + 170 * U, a = MathF.Atan2(dy, dx); return a is > 0.95f and < 1.7f ? 0.9f * N.Smooth(0.9f, 1.1f, a) * N.Smooth(1.75f, 1.55f, a) : 0.05f; }));
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y - lq * 0.34f, 30 * U) }, 0xFFC060, 0.26f, 0.12f, 2));

        // In front, in shadow: the last case on either side, and a table with an inkwell.
        var front = e.Sheet(1);
        var nsp = new Space(e, e.X(0.545f), e.Y(0.56f), 335 * U) { Sky = 0.06f, Up = 0.02f, Corners = 0 };
        var dim = new Ramp(0x05080C, 0x0C1214, 0x1A201C, 0x302E20, 0x5A4C2C);
        var low = covers.Select(c => c.Through(0x080C12, 0.72f)).ToArray();
        nsp.Box(-2.2f, floor, 1.55f, -1.18f, 3, 1.9f, s => MathF.Abs(s.N.X) > 0.5f ? Stuff.Boards(dim, 0.12f, false, 4, 0.2f)(s) : Stuff.Books(dim, low, 0.4f, 93, 0.16f, 0.9f)(s with { V = s.V - floor }));
        nsp.Box(1.02f, floor, 1.55f, 2.4f, 3, 1.9f, s => MathF.Abs(s.N.X) > 0.5f ? Stuff.Boards(dim, 0.12f, false, 5, 0.2f)(s) : Stuff.Books(dim, low, 0.4f, 97, 0.16f, 0.9f)(s with { V = s.V - floor }));
        nsp.Paint(front);
        Brush.Sink(front, e.Y(0.7f), H, 0x04070A, 0.5f);
    }
}
