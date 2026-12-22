using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>The pictures with a village street in them.</summary>
public static partial class Scenery
{
    static readonly uint[] Blooms = { 0xE85A6A, 0xFFC04A, 0xF8A0B8, 0xFFF0D0, 0xB070D0, 0xFF7A3A };

    /// <summary>
    /// The front of a village house: a timber frame with plaster between, windows with shutters and flower boxes on
    /// every floor, a stone foot, and a door in one of its bays.
    /// </summary>
    static Func<Spot, Mat?> Front(Ramp wall, Ramp timber, Ramp shutter, float u0, float wide, float ground, int seed, float lit = 0, int door = -1, float floor = 2.7f, bool flowers = true, float t = 0, bool snow = false)
    {
        int bays = Math.Max(2, (int)MathF.Round(wide / 1.55f));
        float bay = wide / bays;
        var stones = Stuff.Stones(Build.Stone, 0.2f, 0.36f, seed + 9, t);
        var lime = Stuff.Plaster(wall, seed, t);
        return s =>
        {
            float u = s.U - u0, v = s.V - ground;
            int fl = (int)MathF.Floor(v / floor), b = Math.Clamp((int)MathF.Floor(u / bay), 0, bays - 1);
            float fv = v - fl * floor, fu = u - b * bay, off = fu - bay / 2, wx = MathF.Abs(off), px = s.Px;
            Mat Wood(float k) => new(timber, t + k + (N.F(s.U * 6, s.V * 6, seed + 2, 2) - 0.5f) * 0.16f);
            if (fl == 0 && b == door)
            {
                float arch = 1.95f + 0.16f * (1 - off * off / 0.2f);
                if (wx < 0.46f && fv < arch)
                {
                    float plank = (off + 1) / 0.15f;
                    if (MathF.Abs(off - 0.32f) < Math.Max(0.03f, px) && MathF.Abs(fv - 1) < Math.Max(0.04f, px)) return new Mat(Brass, 0.7f);
                    return new Mat(shutter, t + 0.02f + (plank - MathF.Floor(plank) < 0.16f ? -0.16f : 0) + (fv > 1.45f && wx < 0.2f && fv < 1.8f ? 0.3f : 0));
                }
                if (wx < 0.58f && fv < arch + 0.14f) return Wood(0.12f);
                if (fv < 0.14f && wx < 0.8f) return new Mat(Build.Stone, t + 0.24f);
            }
            else
            {
                float mid = fl == 0 ? 1.36f : 1.3f, dy = fv - mid;
                if (wx < 0.38f && MathF.Abs(dy) < 0.52f)
                {
                    if (wx < Math.Max(0.025f, px * 0.5f) || MathF.Abs(dy - 0.1f) < Math.Max(0.025f, px * 0.5f)) return Wood(0.24f);
                    if (N.H(b, fl, seed + 4) < lit) return new Mat(WarmGlass, 0.72f - wx * 0.5f - MathF.Abs(dy) * 0.24f, 1);
                    return new Mat(new Ramp(0x141C28, 0x2C4454, 0x6A94A0, 0xCCE8E4), t + 0.04f + (off + dy > 0.1f ? 0.18f : 0));
                }
                if (wx < 0.45f && MathF.Abs(dy) < 0.6f) return Wood(0.2f);
                if (wx < 0.76f && MathF.Abs(dy) < 0.56f) return new Mat(shutter, t + 0.04f + ((dy * 9 - MathF.Floor(dy * 9)) < 0.3f ? -0.1f : 0.02f));
                if (flowers && wx < 0.5f && dy is < -0.6f and > -0.94f)
                {
                    if (snow) return dy > -0.76f ? new Mat(new Ramp(0x4A5C8C, 0xA0B4DC, 0xF4F8FF), t + 0.3f) : Wood(0);
                    if (dy < -0.8f) return Wood(0.05f);
                    int q = (int)MathF.Floor(s.U / 0.07f) * 57 + (int)MathF.Floor(s.V / 0.07f);
                    return N.H(q, 3, seed) < 0.5f ? new Mat(Ramp.Of(Highmeadow.Engine.ColorX.Hex(Blooms[(int)(N.H(b, fl, seed + 6) * 5.9f)])), t + 0.14f) : new Mat(new Ramp(0x14241A, 0x34562C, 0x7C9A44), t + 0.08f);
                }
            }
            if (fl == 0 && fv < 0.62f) return stones(s);
            // The frame: posts, rails, and a slanting brace in some of the bays.
            float post = Math.Max(0.07f, px * 0.7f);
            if (fu < post || fu > bay - post || fv < post * 1.3f || fv > floor - post) return Wood(0);
            if (N.H(b, fl, seed + 12) < 0.4f && MathF.Abs(fu / bay * floor * 0.8f - fv) < post * 1.4f && dyOff(fv, fl) > 0.62f) return Wood(-0.02f);
            return lime(s);
        };
        static float dyOff(float fv, int fl) => MathF.Abs(fv - 1.33f);
    }

    /// <summary>
    /// A house in a street: its front to the street (to the right, to the left or to us), a tiled roof with the
    /// ridge along the street (or, with gable, its gable to it).
    /// </summary>
    static void House(Space sp, float x0, float x1, float z0, float z1, float ground, float high, float roof, char side, int seed, Ramp wall, Ramp tiles, Ramp shutter, float lit = 0, int door = 1, float snow = 0, float t = 0, bool flowers = true)
    {
        var timber = new Ramp(0x140C10, 0x33201A, 0x5C3E28, 0x8E6640, 0xC8A070);
        float u0 = side == 'f' ? x0 : z0, wide = side == 'f' ? x1 - x0 : z1 - z0;
        var front = Front(wall, timber, shutter, u0, wide, ground, seed, lit, door, 2.7f, flowers, t, snow > 0);
        var plain = Front(wall, timber, shutter, side == 'f' ? z0 : x0, side == 'f' ? z1 - z0 : x1 - x0, ground, seed + 40, lit * 0.6f, -1, 2.7f, false, t, snow > 0);
        sp.Box(x0, ground, z0, x1, ground + high, z1, s => MathF.Abs(s.N.X) > 0.5f == (side != 'f') ? front(s) : plain(s));
        var tile = Stuff.Shingles(tiles, 0.24f, 0.26f, seed + 3, t + 0.02f, 0.2f, new Ramp(0x1A2418, 0x3A4A28, 0x7A8440), snow);
        float top = ground + high, o = 0.35f;
        if (side == 'f')
        {
            // The ridge runs across; the slope to us.
            float mz = (z0 + z1) / 2, dz = mz - z0 + o, k = roof / (mz - z0);
            sp.Pane(new(x0 - o, top - o * k, z0 - o), new(x1 - x0 + o * 2, 0, 0), new(0, dz * k, dz), tile);
            sp.Pane(new(x0 - o, top - o * k, z1 + o), new(x1 - x0 + o * 2, 0, 0), new(0, dz * k, -dz), tile);
            foreach (float x in new[] { x0, x1 }) sp.Pane(new(x, top, z0), new(0, 0, z1 - z0), new(0, roof, 0), Stuff.Plaster(wall, seed + 1, t).But(s => s.V > roof - MathF.Abs(s.U - (z1 - z0) / 2) * roof / ((z1 - z0) / 2)));
        }
        else
        {
            float mx = (x0 + x1) / 2, dx = mx - x0 + o, k = roof / (mx - x0);
            sp.Pane(new(x0 - o, top - o * k, z0 - o), new(0, 0, z1 - z0 + o * 2), new(dx, dx * k, 0), tile);
            sp.Pane(new(x1 + o, top - o * k, z0 - o), new(0, 0, z1 - z0 + o * 2), new(-dx, dx * k, 0), tile);
            var gable = Front(wall, timber, shutter, x0, x1 - x0, ground, seed + 60, lit, -1, 2.7f, false, t, snow > 0);
            foreach (float z in new[] { z0, z1 }) sp.Pane(new(x0, top, z), new(x1 - x0, 0, 0), new(0, roof, 0), s =>
            {
                float edge = roof - MathF.Abs(s.U - (x1 - x0) / 2) * roof / ((x1 - x0) / 2) - s.V;
                return edge < 0 ? null : edge < 0.2f ? new Mat(timber, t + 0.1f) : gable(s with { U = s.P.X, V = s.P.Y });
            });
        }
        // A chimney.
        float cx = side == 'f' ? x0 + (x1 - x0) * 0.75f : (x0 + x1) / 2 + 0.5f, cz = side == 'f' ? (z0 + z1) / 2 + 0.3f : z0 + (z1 - z0) * 0.3f;
        sp.Box(cx - 0.3f, top + roof * 0.5f, cz - 0.3f, cx + 0.3f, top + roof + 0.7f, cz + 0.3f, Stuff.Stones(new Ramp(0x1C1012, 0x4A2A24, 0x86503C, 0xC08860), 0.13f, 0.26f, seed + 5, t, 0.24f, 1));
        if (snow > 0) sp.Box(cx - 0.36f, top + roof + 0.7f, cz - 0.36f, cx + 0.36f, top + roof + 0.84f, cz + 0.36f, Stuff.Plain(new Ramp(0x4A5C8C, 0xA0B4DC, 0xF4F8FF), t + 0.3f));
    }

    static readonly Ramp[] Walls =
    {
        new(0x3A2E30, 0x7C6654, 0xBCA47C, 0xECDAA8, 0xFFF6D8), new(0x3C2A28, 0x8A5C44, 0xCC946A, 0xF4C898, 0xFFEACC), new(0x2C3238, 0x62706C, 0xA0AC98, 0xD8DCBC, 0xF8F6E0), new(0x40282C, 0x94504C, 0xD0806C, 0xF4B898, 0xFFE4CC), new(0x38342A, 0x807244, 0xC8B05E, 0xF4DC94, 0xFFF4CC),
    };
    static readonly Ramp[] Shutters = { new(0x0E1C28, 0x24465A, 0x4A7C8C, 0x94C0BC), new(0x14201A, 0x2E4E34, 0x5C8450, 0xA8C480), new(0x2A1014, 0x6A2628, 0xB04A3C, 0xE8946C), new(0x201828, 0x4C3C5E, 0x84709A, 0xC4B0D0) };
    static readonly Ramp[] RoofTiles = { new(0x1E1012, 0x56261E, 0x964230, 0xCC6C44, 0xF4A870), new(0x1A1418, 0x4A3630, 0x845E48, 0xBC9068, 0xECC898), new(0x141824, 0x303C50, 0x586C80, 0x90A4AC, 0xCCDCD8), new(0x20120E, 0x6A3420, 0xB05A30, 0xE48C48, 0xFFC884) };

    /// <summary>Somebody in the street, in clothes of their own.</summary>
    static void Person(Easel e, Space sp, Sheet s, float x, float ground, float z, Appearance who, V2 light, float tone, bool left, uint air, float airK, Action<Figure> pose, float tall = 0.0318f)
    {
        var at = sp.At(x, ground, z);
        float q = sp.Scale(z);
        for (int yy = (int)(-q * 0.07f); yy <= q * 0.07f; yy++)
            for (int xx = (int)(-q * 0.34f); xx <= q * 0.34f; xx++)
            {
                float d = xx * xx / (q * q * 0.115f) + yy * yy / (q * q * 0.0049f);
                if (d < 1 && sp.Z((int)at.X + xx, (int)at.Y + yy) > z - 0.4f) s.Tint((int)at.X + xx, (int)at.Y + yy, Tone.Rgb(0x141428), 0.42f * (1 - d * 0.6f));
            }
        sp.Stand(s, z, t => pose(new Figure(t, who, at.X, at.Y, q * tall, light, tone, air, airK, left)));
    }

    // ───────────────────────── Market morning ─────────────────────────

    static void Market(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.50f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz + 20 * U, new Ramp(0x2F6EA8, 0x4C92BE, 0x7EB8CC, 0xB8DCD4, 0xF0F0D0, 0xFFE8B8), 6, 0.05f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xD8E0C0));
        var clouds = e.Sheet(0.06f);
        var white = new Ramp(0x86A4C4, 0xA8BED2, 0xD4D8DC, 0xFAEED8, 0xFFFCEC);
        Brush.Cumulus(clouds, e.X(0.22f), e.X(0.86f), hz - 4 * U, e.Y(0.07f), white, new V3(0.7f, -0.6f, 0.4f), 44, 21 * U);
        e.Stir(new Birds(e, 9, e.X(0.5f), e.Y(0.16f), 160 * U, 0x38506A));

        var town = e.Sheet(0.4f);
        const float g = -1.62f;
        var sp = new Space(e, e.X(0.5f), hz, 400 * U) { Sky = 0.26f, Up = 0.12f, From = V3.Normalize(new V3(0.2f, 1, -0.2f)), Corners = 0.16f, CornerReach = 0.9f, Air = 0xB8D0CC, Far = 60 };
        sp.Sun(new V3(0.72f, 0.6f, -0.34f), 0.46f, 0xFFDC98);
        // The square: cobbles, with a paler band where everybody walks.
        var cobble = Stuff.Stones(new Ramp(0x241E28, 0x463E48, 0x74665E, 0xA48E72, 0xD0B88C), 0.21f, 0.27f, 3, -0.16f, 0.3f);
        sp.Pane(new(-14, g, 1), new(28, 0, 0), new(0, 0, 44), s => { var m = cobble(s)!.Value; return m with { T = m.T + 0.08f * MathF.Exp(-MathF.Pow((s.U - 14) / 2.2f, 2)) }; });
        float[] zs = { 5.4f, 10.2f, 14.6f, 19.8f, 24.6f };
        for (int i = 0; i < 4; i++)
        {
            House(sp, -13, -5.2f - 0.3f * (i % 2), zs[i], zs[i + 1] - 0.1f, g, i % 2 == 0 ? 5.4f : 6.9f, 3.0f, 'r', 11 + i * 7, Walls[i], RoofTiles[(i + 1) % 4], Shutters[i], 0, i % 3 + 0);
            House(sp, 5.3f + 0.3f * (i % 2), 13, zs[i], zs[i + 1] - 0.1f, g, i % 2 == 0 ? 6.4f : 5.4f, 3.1f, 'l', 51 + i * 7, Walls[(i + 2) % 5], RoofTiles[i % 4], Shutters[(i + 2) % 4], 0.0f, 1);
        }
        House(sp, -7, -2.2f, 27, 32, g, 5.4f, 3, 'f', 91, Walls[1], RoofTiles[0], Shutters[0], 0, 1);
        House(sp, 3.4f, 8.6f, 27, 32, g, 5.4f, 3, 'f', 97, Walls[2], RoofTiles[3], Shutters[2], 0, 1);
        // The clock tower at the end.
        var tower = Stuff.Stones(new Ramp(0x2A2830, 0x5C5658, 0x968A78, 0xCCBC98, 0xF4E8C4), 0.3f, 0.5f, 101, 0.02f);
        sp.Box(-1.5f, g, 28, 1.9f, 9.2f, 31.4f, s => s.N.Z < -0.5f && s.V < g + 2.6f && MathF.Abs(s.U - 0.2f) < 0.9f && (s.V < g + 1.8f || MathF.Pow(s.U - 0.2f, 2) + MathF.Pow(s.V - g - 1.8f, 2) < 0.81f) ? new Mat(Build.Timber, 0.04f) : tower(s));
        sp.Box(-1.7f, 9.2f, 27.8f, 2.1f, 9.6f, 31.6f, Stuff.Plain(Build.Plaster, 0.1f));
        foreach (var (px, pz, ux, uz) in new[] { (-1.9f, 27.6f, 4.2f, 0f), (2.3f, 27.6f, 0f, 4.2f), (-1.9f, 27.6f, 0f, 4.2f) })
            sp.Pane(new(px, 9.6f, pz), new(ux, 0, uz), new(ux > 0 ? 0 : px > 0 ? -2.1f : 2.1f, 5.4f, ux > 0 ? 2.1f : 0), s => MathF.Abs(s.U - 2.1f) > 2.1f * (1 - s.V / 5.8f) ? null : Stuff.Shingles(RoofTiles[2], 0.3f, 0.3f, 7, 0.06f)(s));
        // The fountain in the middle.
        var basin = Stuff.Stones(new Ramp(0x2A2C34, 0x5E6064, 0x9A9486, 0xD4C8A8, 0xF8F0D0), 0.22f, 0.44f, 111, 0.08f);
        sp.Drum(-0.9f, 14.5f, 1.35f, g, g + 0.55f, s => s.N.Y > 0.5f && s.U * s.U + s.V * s.V < 1.2f ? new Mat(new Ramp(0x1E4A60, 0x4A94A4, 0xA8DCD8, 0xF8FFF8), 0.3f + (N.V(s.U * 9, s.V * 14, 3) - 0.5f) * 0.6f) : basin(s));
        sp.Drum(-0.9f, 14.5f, 0.17f, g + 0.4f, g + 1.7f, basin); sp.Drum(-0.9f, 14.5f, 0.2f, g + 1.7f, g + 1.95f, basin, 0.62f);
        // Three stalls with striped awnings, heaped with what the farms bring.
        var wood = new Ramp(0x1A1210, 0x442C1E, 0x7C5432, 0xB4844C, 0xE8C080);
        void Stall(float x, float z, float w, uint stripe, bool right)
        {
            foreach (float px in new[] { x, x + w }) foreach (float pz in new[] { z, z + 1.5f }) sp.Box(px - 0.04f, g, pz - 0.04f, px + 0.04f, g + (pz > z ? 2.75f : 2.2f), pz + 0.04f, Stuff.Plain(wood, 0.1f));
            sp.Box(x, g + 0.1f, z + 0.2f, x + w, g + 0.86f, z + 1.2f, Stuff.Boards(wood, 0.16f, false, 5, 0.1f));
            sp.Box(x - 0.08f, g + 0.86f, z + 0.1f, x + w + 0.08f, g + 0.93f, z + 1.3f, Stuff.Boards(wood, 0.2f, true, 6, 0.2f));
            var cloth = Ramp.Of(Highmeadow.Engine.ColorX.Hex(stripe));
            var cream = new Ramp(0x6A5C5A, 0xB8A48C, 0xF0E0BC, 0xFFFCEC);
            Mat Cloth(Spot s) => new((int)MathF.Floor(s.U / 0.3f) % 2 == 0 ? cloth : cream, 0.12f + (N.F(s.U * 3, s.V * 3, 4, 2) - 0.5f) * 0.14f);
            sp.Pane(new(x - 0.2f, g + 2.14f, z - 0.35f), new(w + 0.4f, 0, 0), new(0, 0.68f, 2.0f), s => Cloth(s));
            sp.Pane(new(x - 0.2f, g + 1.86f, z - 0.35f), new(w + 0.4f, 0, 0), new(0, 0.28f, 0), s => s.V < 0.1f + 0.1f * MathF.Abs(MathF.Sin(s.U / 0.3f * MathF.PI)) * -1 + 0.08f ? null : Cloth(s) with { T = 0.02f });
        }
        Stall(-4.6f, 6.4f, 2.5f, 0xC8443A, false); Stall(2.4f, 7.4f, 2.4f, 0x3E8A6A, true); Stall(-4.7f, 11.0f, 2.3f, 0xE0A038, false); Stall(2.6f, 12.4f, 2.2f, 0x4A78B0, true);
        sp.Box(-2.2f, g, 5.5f, -1.75f, g + 0.4f, 5.95f, Stuff.Boards(wood, 0.13f, true, 41, 0.12f)); sp.Box(-2.75f, g, 5.6f, -2.3f, g + 0.36f, 6.05f, Stuff.Boards(wood, 0.12f, true, 43, 0.1f));
        sp.Drum(4.9f, 6.6f, 0.34f, g, g + 0.9f, s => s.N.Y > 0.5f ? new Mat(wood, 0) : new Mat(MathF.Abs(s.V - 0.2f) < 0.04f || MathF.Abs(s.V - 0.7f) < 0.04f ? Build.Iron : wood, 0.1f + (N.H((int)MathF.Floor(s.U * 9), 1, 4) - 0.5f) * 0.18f));
        sp.Paint(town);
        // What's on the stalls and in the crates.
        var toSun = V(0.7f, -0.7f);
        void Heap(float x0, float x1, float y, float z, uint colour, uint leaves, float size)
        {
            var r = Ramp.Of(Highmeadow.Engine.ColorX.Hex(colour));
            var l = Ramp.Of(Highmeadow.Engine.ColorX.Hex(leaves));
            float q = sp.Scale(z);
            var a = sp.At(x0, y, z);
            var b = sp.At(x1, y, z);
            for (int row = 0; row < 3; row++)
                for (float x = a.X + row * q * size * 0.6f; x < b.X - row * q * size * 0.6f; x += q * size * 1.3f)
                {
                    float cy = a.Y - q * size * (0.5f + row * 0.85f);
                    if (rng.NextDouble() < 0.3) Brush.Clump(town, x, cy - q * size * 0.6f, q * size * 0.7f, q * size * 0.5f, l, toSun, rng, 0.05f, 0.1f, 0.9f, 1);
                    Brush.Rose(town, x, cy, Math.Max(1, q * size * 0.6f), r, toSun, rng, 0.56f);
                }
        }
        float ty = g + 0.93f;
        Heap(-4.5f, -3.8f, ty, 6.7f, 0xE8762A, 0x5A9A3A, 0.1f); Heap(-3.7f, -3.0f, ty, 6.7f, 0xC83A34, 0x4A8A34, 0.1f); Heap(-2.9f, -2.2f, ty, 6.7f, 0x8ABA4A, 0x3E7A30, 0.13f);
        Heap(2.5f, 3.2f, ty, 7.7f, 0xF0C84A, 0x6AA03A, 0.12f); Heap(3.3f, 4.0f, ty, 7.7f, 0x7A4A9A, 0x4A8A3A, 0.1f); Heap(4.1f, 4.7f, ty, 7.7f, 0xD87A9A, 0x5A9A4A, 0.1f);
        Heap(-4.6f, -2.5f, ty, 11.3f, 0xD8A060, 0xB88040, 0.13f); Heap(2.7f, 4.7f, ty, 12.7f, 0xA8C0D0, 0x7890A0, 0.12f);
        Heap(-2.15f, -1.8f, g + 0.4f, 5.6f, 0xF08A2A, 0x5A9A3A, 0.1f); Heap(-2.7f, -2.35f, g + 0.36f, 5.7f, 0xB04A7A, 0x4A8A3A, 0.09f);
        // The people.
        Appearance Any(int seed, bool woman) => VillagerDb.SeededLook(seed, woman, (LifeStage)(seed % 3 == 0 ? 2 : 1));
        const uint air = 0x9CB8BC;
        Person(e, sp, town, -3.4f, g, 7.95f, Folk("tobiah"), toSun, 0.42f, false, air, 0.08f, f => f.Side());
        Person(e, sp, town, 3.4f, g, 9.0f, Folk("marigold"), toSun, 0.42f, true, air, 0.1f, f => f.Side(wave: true));
        Person(e, sp, town, 0.9f, g, 17, Any(5, true), toSun, 0.54f, true, air, 0.24f, f => f.Side(carry: true, what: 0xC89A58));
        Person(e, sp, town, 0.1f, g, 17.2f, Any(8, false), toSun, 0.54f, false, air, 0.24f, f => f.Side());
        Person(e, sp, town, -2.6f, g, 19, Any(12, true), toSun, 0.54f, false, air, 0.28f, f => f.Walk(0.3f, cloak: false));
        Person(e, sp, town, 2.2f, g, 21, Any(17, false), toSun, 0.54f, true, air, 0.3f, f => f.Walk(0.3f, cloak: false));
        Person(e, sp, town, 1.6f, g, 11.2f, Any(23, true), toSun, 0.55f, false, air, 0.14f, f => f.Side());
        Person(e, sp, town, -1.8f, g, 10.4f, Any(31, false), toSun, 0.55f, true, air, 0.12f, f => f.Side(carry: true, what: 0x9A6A3A));
        Person(e, sp, town, -1.35f, g, 6.6f, e.Look, toSun, 0.55f, true, air, 0.02f, f => f.Side(carry: true, what: 0xC08A48));
        if (e.Friend is { } friend) Person(e, sp, town, -0.62f, g, 6.7f, friend, toSun, 0.55f, true, air, 0.02f, f => f.Side(carry: true, what: 0xE0A860));
        // Strings of little flags across the street.
        foreach (var (z, y0, y1, sag) in new[] { (8.6f, 3.0f, 3.5f, 1.0f), (13.4f, 3.7f, 3.3f, 1.0f), (20f, 4.2f, 3.8f, 1.1f) })
            for (float t = 0; t < 1; t += 0.35f / (sp.Scale(z) * 10.6f))
            {
                float x = -5.3f + 10.6f * t, y = y0 + (y1 - y0) * t - sag * 4 * t * (1 - t);
                var p = sp.At(x, y, z);
                town.Set((int)p.X, (int)p.Y, Tone.Rgb(0x4A3A38));
                int n = (int)MathF.Floor(t * 24);
                float f = t * 24 - n - 0.5f, len = sp.Scale(z) * 0.34f * (1 - MathF.Abs(f) * 2.2f);
                var c = Ramp.Of(Highmeadow.Engine.ColorX.Hex(new uint[] { 0xE0503C, 0xF8C848, 0x4A9A6A, 0x4A80B8, 0xF4E4C0 }[n % 5]));
                for (int i = 1; i < len; i++) town.Set((int)p.X, (int)p.Y + i, c[0.62f - f * 0.4f]);
            }
        Brush.Lamp(town, e.X(0.32f), e.Y(0.7f), 260 * U, 110 * U, 0xFFE0A0, 0.12f);
        var spray = sp.At(-0.9f, g + 1.95f, 14.5f);
        e.Stir(new Glitter(e, Enumerable.Range(0, 34).Select(_ => (spray.X + ((float)rng.NextDouble() - 0.5f) * 30 * U, spray.Y + (float)rng.NextDouble() * 32 * U)), 0xF4FFFF, 0.9f, 1.6f, 1, 2));
        foreach (var (x, y, z) in new[] { (-8.5f, 9.4f, 11.6f), (9.8f, 9.6f, 16f) }) { var c = sp.At(x, y, z); e.Stir(new Smoke(e, c.X, c.Y, 0xE8E4D8, 46, -26, 2, 10, 0.24f)); }

        // In front, in the shade of an archway: a wall with a lamp, crates and a sleeping cat.
        var front = e.Sheet(1);
        var dark = new Ramp(0x100C16, 0x20182A, 0x3A2C3C, 0x5E4848, 0x9A7A5C);
        float Arch(float x) { float u = (x - e.X(0.5f)) / (W * 0.62f); return MathF.Abs(u) > 1 ? H : e.Y(-0.22f) + H * 0.34f * (1 - MathF.Sqrt(1 - u * u)) * 2.6f; }
        Brush.Masonry(front, 0, 0, W, H, (x, y) => y < Arch(x) || x < e.X(0.02f) || x > e.X(0.985f), dark, (x, y) => 0.36f, 9, 17 * U, 32 * U, 0.2f);
        var box = V(e.X(0.02f), H);
        Brush.Planks(front, 0, (int)e.Y(0.80f), (int)e.X(0.125f), H, dark, (x, y) => 0.46f, 4, 13 * U, false);
        Brush.Planks(front, (int)e.X(0.06f), (int)e.Y(0.90f), (int)e.X(0.22f), H, dark, (x, y) => 0.5f, 5, 12 * U, false);
        Build.Cat(front, e.X(0.065f), e.Y(0.80f), 1.7f * U, new Ramp(0x120E16, 0x2C2430, 0x544450, 0xC8A080), 0.42f, V(0.6f, -0.7f), true);
        for (int i = 0; i < 12; i++)
        {
            Brush.Clump(front, e.X(0.10f + 0.10f * (float)rng.NextDouble()), e.Y(0.89f) - (float)rng.NextDouble() * 12 * U, 9 * U, 6 * U, new Ramp(0x0E141A, 0x1C2C28, 0x344C34, 0x6A7E44, 0xC0B868), V(0.6f, -0.7f), rng, 0.3f);
        }
        for (int i = 0; i < 12; i++) Brush.Rose(front, e.X(0.09f + 0.12f * (float)rng.NextDouble()), e.Y(0.885f) - (float)rng.NextDouble() * 16 * U, (2.4f + 1.6f * (float)rng.NextDouble()) * U, new Ramp(0x4A1A28, 0xA83E3A, 0xF08A4A, 0xFFD88A), V(0.6f, -0.7f), rng, 0.5f);
        Brush.Sink(front, e.Y(0.86f), H, 0x0C0814, 0.5f);
        e.Stir(new Falling(e, 16, new uint[] { 0xFFE0E8, 0xFFC0C8, 0xFFF4D8 }, 9, 10, 8, 2, turning: true));
    }

    // ───────────────────────── First snow at the bakery ─────────────────────────

    static void Bakery(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.52f);
        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz + 30 * U, new Ramp(0x0C1230, 0x16204C, 0x263870, 0x405A98, 0x6C88BC), 9, U * 1.3f, 0.34f);
        sky.Each(0, (int)(hz + 28 * U), W, H, (_, _) => Tone.Rgb(0x5A74A8));
        Brush.Stars(sky, hz * 0.5f, 60, rng);
        e.Stir(new Falling(e, 130, new uint[] { 0x8CA4D8, 0xB0C4EC }, 15, 5, 6, 1));

        var town = e.Sheet(0.4f);
        const float g = -1.45f;
        var snow = new Ramp(0x1A2450, 0x34488A, 0x6480BC, 0xA8C0E8, 0xE4EEFF, 0xFFFFFF);
        var sp = new Space(e, e.X(0.56f), hz, 400 * U) { Sky = 0.17f, Up = 0.18f, Corners = 0.15f, CornerReach = 0.9f, Air = 0x3C5490, Far = 34 };
        sp.Sun(new V3(-0.3f, 0.7f, -0.5f), 0.1f, 0x9CB8FF);
        sp.Pane(new(-16, g, 1), new(32, 0, 0), new(0, 0, 46), s =>
        {
            float x = s.U - 16, z = s.V + 1, path = MathF.Abs(x - 1.9f - MathF.Sin(z * 0.24f) * 0.9f);
            float t = 0.06f + (N.F(s.U * 0.8f, s.V * 0.5f, 5, 4) - 0.5f) * 0.4f;
            // Where people have walked it's grey and trodden.
            if (path < 1.2f) t -= 0.12f * (1 - path / 1.2f) + (N.H((int)(s.U * 5), (int)(s.V * 3), 7) < 0.3f ? 0.07f : 0);
            return new Mat(snow, t);
        });
        var cold = Walls.Select(w => w.Through(0x24346A, 0.42f)).ToArray();
        var roofs = RoofTiles.Select(w => w.Through(0x1C2858, 0.5f)).ToArray();
        var shut = Shutters.Select(w => w.Through(0x1C2858, 0.35f)).ToArray();
        // The street running back on the right.
        House(sp, 4.6f, 11, 6.5f, 11.6f, g, 5.4f, 2.8f, 'l', 21, cold[2], roofs[2], shut[1], 0.5f, 1, 0.62f, 0, true);
        House(sp, 4.9f, 11, 11.8f, 17, g, 4.6f, 2.8f, 'l', 27, cold[3], roofs[0], shut[0], 0.55f, 2, 0.62f);
        House(sp, 4.6f, 11, 17.2f, 23, g, 5.4f, 2.8f, 'l', 33, cold[0], roofs[1], shut[2], 0.6f, 1, 0.62f);
        House(sp, -1.2f, 4.0f, 27, 32, g, 5.4f, 3, 'f', 35, cold[1], roofs[0], shut[3], 0.7f, 1, 0.62f);
        // The bakery: we look right in through its big window.
        const float z0 = 7.4f, x0 = -7.6f, x1 = 0.4f, wx0 = -4.9f, wx1 = -1.5f, wy0 = g + 0.75f, wy1 = g + 2.35f;
        var wall = Walls[4].Through(0x3A3A6A, 0.2f);
        var timber = new Ramp(0x120C14, 0x2E1E22, 0x563A2C, 0x8A6240, 0xC8A070);
        bool Shop(Spot s) => s.N.Z < -0.5f && s.P.X > wx0 && s.P.X < wx1 && s.P.Y > wy0 && s.P.Y < wy1;
        var face = Front(wall, timber, shut[2], x0, x1 - x0, g, 3, 0.9f, 4, 2.7f, true, 0.02f, true);
        sp.Box(x0, g, z0, x1, g + 5.2f, z0 + 0.22f, s => s.P.Y < g + 2.62f && s.P.X > wx0 - 0.5f && s.P.X < wx1 + 0.14f ? (s.P.Y > g + 0.7f || MathF.Abs(s.P.Y - g) > 0.62f ? new Mat(timber, 0.14f + (N.F(s.U * 7, s.V * 2, 5, 2) - 0.5f) * 0.2f) : Stuff.Stones(Build.Stone.Through(0x3A3A6A, 0.3f), 0.2f, 0.36f, 9, 0.04f)(s)) : face(s), true);
        // (The window itself is cut out of the wall by building the wall round it.)
        var side = Front(wall, timber, shut[2], 0, 6, g, 43, 0.4f, -1, 2.7f, true, -0.02f, true);
        sp.Pane(new(x1, g, z0 + 0.2f), new(0, 0, 6), new(0, 5.2f, 0), s => side(s with { V = s.P.Y }));
        var tile = Stuff.Shingles(roofs[0], 0.24f, 0.26f, 5, 0.04f, 0, null, 0.6f);
        sp.Pane(new(x0 - 0.4f, g + 4.9f, z0 - 0.4f), new(x1 - x0 + 0.8f, 0, 0), new(0, 2.9f, 3.4f), tile);
        sp.Pane(new(x0 - 0.4f, g + 4.8f, z0 - 0.42f), new(x1 - x0 + 0.8f, 0, 0), new(0, 0.16f, 0), Stuff.Plain(snow, 0.3f));
        sp.Pane(new(x1, g + 5.2f, z0 + 0.1f), new(0, 0, 6), new(0, 2.6f, 0), Stuff.Plaster(wall, 7, -0.02f).But(s => s.V > 2.6f - MathF.Abs(s.U - 3) * 0.87f));
        sp.Box(-5.9f, g + 6.6f, 9.4f, -5.1f, g + 9.0f, 10.2f, Stuff.Stones(new Ramp(0x140E1C, 0x38283A, 0x6A4A4C, 0xA47C68), 0.13f, 0.26f, 8, 0.04f, 0.24f, 1));
        sp.Box(-6, g + 9.0f, 9.3f, -5, g + 9.16f, 10.3f, Stuff.Plain(snow, 0.3f));
        // An awning over the window with snow on it, and a sill.
        sp.Pane(new(wx0 - 0.3f, g + 2.5f, z0 - 0.95f), new(wx1 - wx0 + 0.6f, 0, 0), new(0, 0.5f, 0.95f), s => N.F(s.U * 1.2f, s.V * 2.4f, 5, 3) + s.V * 0.2f > 0.42f ? new Mat(snow, 0.26f) : new Mat((int)MathF.Floor(s.U / 0.32f) % 2 == 0 ? new Ramp(0x2A0E18, 0x7A2A30, 0xC85A4A, 0xFFB08A) : Build.Plaster, 0.1f));
        sp.Pane(new(wx0 - 0.3f, g + 2.24f, z0 - 0.95f), new(wx1 - wx0 + 0.6f, 0, 0), new(0, 0.27f, 0), s => s.V < 0.1f * MathF.Abs(MathF.Cos(s.U / 0.32f * MathF.PI)) ? null : new Mat((int)MathF.Floor(s.U / 0.32f) % 2 == 0 ? new Ramp(0x2A0E18, 0x7A2A30, 0xC85A4A, 0xFFB08A) : Build.Plaster, 0.1f));
        sp.Box(wx0 - 0.15f, wy0 - 0.12f, z0 - 0.22f, wx1 + 0.15f, wy0, z0, Stuff.Boards(timber, 0.2f, true, 7, 0.16f));
        // A bench by the wall and a barrel with a fir in it, both under snow.
        sp.Box(-0.95f, g, z0 - 0.7f, -0.87f, g + 0.45f, z0 - 0.3f, Stuff.Plain(timber, 0)); 
        sp.Drum(-5.75f, z0 - 0.5f, 0.32f, g, g + 0.7f, s => new Mat(MathF.Abs(s.V - 0.16f) < 0.04f || MathF.Abs(s.V - 0.54f) < 0.04f ? Build.Iron : timber, 0.08f));
        // Lamps: one on a post, the light of the shop falling on the snow.
        const float lx = 2.75f, lz = 7.2f;
        sp.Drum(lx, lz, 0.05f, g, g + 2.5f, Stuff.Plain(Build.Iron, 0.05f)); sp.Drum(lx, lz, 0.14f, g, g + 0.3f, Stuff.Plain(Build.Iron, 0.05f), 0.07f);
        sp.Lamp(lx, g + 2.65f, lz - 0.05f, 7.5f, 0.34f, 0xFFB050, false);
        sp.Lamp((wx0 + wx1) / 2, wy0 + 0.8f, z0 - 0.35f, 6.4f, 0.46f, 0xFFA040, false);
        sp.Lamp(3.9f, 1, 13.5f, 6, 0.4f, 0xFFA648, false); sp.Lamp(1.4f, 0.6f, 25.5f, 8, 0.45f, 0xFFA648, false);
        sp.Paint(town);
        // Inside the shop: warm walls, shelves of bread, and Hanne.
        var inn = new Space(e, e.X(0.56f), hz, 400 * U) { Sky = 0.3f, Up = 0.05f, Corners = 0.16f };
        var warm = new Ramp(0x4A1E12, 0x8E4A24, 0xD08A44, 0xFFC878, 0xFFECB8);
        var crust = new[] { new Ramp(0x4A1E0C, 0x9A5420, 0xDC9440, 0xFFD48A), new Ramp(0x5A2A10, 0xB87030, 0xF0B25C, 0xFFE8B0), new Ramp(0x3A160C, 0x7A3E1C, 0xBC7838, 0xF0BC78) };
        inn.Pane(new(wx0 - 2, g, 10.6f), new(wx1 - wx0 + 4, 0, 0), new(0, 3, 0), s =>
        {
            float v = (s.P.Y - g - 0.55f) / 0.5f;
            int row = (int)MathF.Floor(v);
            float f = v - row;
            if (row < 0) return Stuff.Boards(warm, 0.2f, false, 3, -0.1f)(s);
            if (f < 0.12f) return new Mat(warm, 0.06f);
            int i = (int)MathF.Floor(s.U / 0.36f);
            float u = s.U / 0.36f - i - 0.5f, hump = 0.2f + 0.5f * MathF.Sqrt(Math.Max(0, 1 - u * u * 5)) * (0.7f + 0.3f * N.H(i, row, 4));
            if (f - 0.12f < hump && MathF.Abs(u) < 0.44f && N.H(i, row, 8) < 0.86f) return new Mat(crust[(int)(N.H(i / 2, row, 6) * 2.99f)], 0.16f + (f - 0.12f) / hump * 0.3f - MathF.Abs(u) * 0.3f + (MathF.Abs((u + f * 0.4f) * 6 % 1) < 0.24f ? 0.16f : 0));
            return new Mat(warm, -0.06f);
        });
        inn.Pane(new(wx0 - 0.5f, g, z0 + 0.1f), new(0, 0, 3.4f), new(0, 3, 0), Stuff.Plain(warm, 0.1f)); inn.Pane(new(wx1 + 0.6f, g, z0 + 0.1f), new(0, 0, 3.4f), new(0, 3, 0), Stuff.Plain(warm, 0.0f));
        inn.Pane(new(wx0 - 1, g + 2.6f, z0 + 0.1f), new(6, 0, 0), new(0, 0, 3.4f), Stuff.Boards(warm, 0.2f, false, 5, 0.02f));
        inn.Box(wx0 - 0.4f, g, 8.9f, wx1 + 0.4f, g + 0.98f, 9.3f, Stuff.Boards(warm, 0.18f, false, 7, 0.02f));
        inn.Box(wx0, wy0 - 0.06f, z0 + 0.25f, wx1, wy0 + 0.02f, z0 + 0.95f, Stuff.Boards(warm, 0.18f, true, 9, 0.14f));
        inn.Lamp((wx0 + wx1) / 2, g + 2.3f, 8.5f, 6, 0.6f, 0xFFC870, false);
        var shop = new Sheet(W, H, 0);
        inn.Paint(shop);
        var hanne = inn.At(-2.55f, g, 9.6f);
        inn.Stand(shop, 9.6f, t => new Figure(t, Folk("hanne"), hanne.X, hanne.Y, inn.Scale(9.6f) * 0.0318f, V(-0.4f, -0.7f), 0.56f, 0xC87030, 0.16f, left: true).Side(carry: true, what: 0xE0A050));
        // Cakes and loaves right behind the glass.
        for (int i = 0; i < 9; i++)
        {
            var q = inn.At(wx0 + 0.28f + i * 0.36f, wy0 + 0.02f, z0 + 0.5f);
            float k = inn.Scale(z0 + 0.5f);
            if (i % 3 == 1)
            {
                // A cake on a stand, iced.
                for (int y = 0; y < k * 0.24f; y++) for (int x = (int)(-k * 0.14f); x < k * 0.14f; x++) shop.Set((int)q.X + x, (int)q.Y - y - (int)(k * 0.08f), y > k * 0.14f + MathF.Sin(x * 0.9f) * 1.5f ? new Ramp(0xC08070, 0xF8D8CC, 0xFFFFFF)[0.6f - x / (k * 0.4f)] : crust[i % 3 == 1 ? 2 : 0][0.6f - x / (k * 0.5f)]);
                for (int x = (int)(-k * 0.17f); x < k * 0.17f; x++) shop.Set((int)q.X + x, (int)(q.Y - k * 0.08f) + 1, Build.Plaster[0.9f]);
                Brush.Rose(shop, q.X, q.Y - k * 0.36f, Math.Max(1.4f, k * 0.035f), new Ramp(0x8A1A20, 0xE04040, 0xFFB090), V(-0.4f, -0.8f), rng);
            }
            else for (int y = 0; y < k * 0.15f; y++) for (int x = (int)(-k * 0.16f); x < k * 0.16f; x++) { float u = x / (k * 0.16f), v = y / (k * 0.15f); if (u * u + v * v < 1) shop.Set((int)q.X + x, (int)q.Y - y, crust[i % 2][0.34f + v * 0.5f - u * 0.1f + (MathF.Abs((u * 2.4f + 9) % 1 - 0.5f) < 0.14f && v > 0.4f ? 0.24f : 0)]); }
        }
        var c0 = sp.At(wx0, wy1, z0);
        var c1 = sp.At(wx1, wy0, z0);
        for (int y = (int)c0.Y; y <= c1.Y; y++)
            for (int x = (int)c0.X; x <= c1.X; x++)
            {
                float u = (x - c0.X) / (c1.X - c0.X) * 4, v = (y - c0.Y) / (c1.Y - c0.Y);
                if (sp.Z(x, y) < z0 - 0.02f) continue;
                bool bar = MathF.Abs(u - MathF.Round(u)) < 0.034f || v < 0.03f || v > 0.97f || MathF.Abs(v - 0.3f) < 0.022f;
                town.Set(x, y, bar ? timber[0.5f] : shop.Has(x, y) ? shop.Get(x, y) : warm[0.5f]);
                // Frost in the corners of the panes.
                float cu = MathF.Abs(u - MathF.Floor(u) - 0.5f) * 2, cv = v < 0.3f ? MathF.Abs(v / 0.15f - 1) : MathF.Abs((v - 0.3f) / 0.35f - 1);
                if (!bar && cu * cu + cv * cv * 0.7f + (N.V(x / 2.4f, y / 2.4f, 9) - 0.5f) * 0.5f > 1.5f) town.Set(x, y, Tone.Mix(town.Get(x, y), Tone.Rgb(0xFFF4E0), 0.5f));
            }
        // The sign, icicles, a snowman, the little fir, a wreath on the door.
        var sign = sp.At(0.62f, g + 3.1f, z0 - 0.1f);
        Brush.Beam(town, sign, sign + V(26 * U, 0), 2.4f, Build.Iron, 0.4f, -1, 3);
        for (float a = 0; a < MathF.Tau; a += 0.05f) for (int r = 0; r < 3 * U; r++) { float q = 8.5f * U - r; town.Set((int)(sign.X + 16 * U + MathF.Cos(a) * q), (int)(sign.Y + 14 * U + MathF.Sin(a) * q * 0.86f), crust[1][0.7f - MathF.Sin(a) * 0.2f - r * 0.05f]); }
        Brush.Beam(town, sign + V(9 * U, 14 * U), sign + V(22 * U, 21 * U), 3 * U, crust[1], 0.6f, -1, 4); Brush.Beam(town, sign + V(23 * U, 14 * U), sign + V(11 * U, 21 * U), 3 * U, crust[1], 0.66f, -1, 5);
        for (float x = x0; x < x1 + 0.3f; x += 0.11f)
        {
            var q = sp.At(x, g + 4.8f, z0 - 0.42f);
            int n = (int)(N.H((int)(x * 100), 3, 5) * N.H((int)(x * 37), 4, 5) * 15 * U);
            for (int i = 0; i < n; i++) town.Set((int)q.X, (int)q.Y + i, snow[0.95f - i / (float)n * 0.4f]);
        }
        foreach (var (tx, tz, th, sd) in new[] { (3.55f, 5.2f, 2.7f, 5), (-6.9f, 5.6f, 3.4f, 9) })
        {
            var q = sp.At(tx, g, tz);
            sp.Stand(town, tz, t => Brush.Spruce(t, q.X, q.Y, sp.Scale(tz) * th, new Ramp(0x0A1424, 0x12243A, 0x1E3C48, 0x34585A, 0x6A8A78), V(tx > 0 ? -0.8f : 0.7f, -0.5f), sd, 0.9f, snow));
        }
        var man = sp.At(1.35f, g, 6.1f);
        float m = sp.Scale(6.1f);
        foreach (var (cy, r) in new[] { (0.27f, 0.3f), (0.72f, 0.21f), (1.05f, 0.145f) })
            for (int y = (int)(-r * m); y <= r * m; y++) for (int x = (int)(-r * m); x <= r * m; x++) { float u = x / (r * m), v = y / (r * m); if (u * u + v * v < 1) town.Set((int)man.X + x, (int)(man.Y - cy * m) + y, Tone.Mix(snow[0.62f + u * 0.24f - v * 0.24f], Tone.Rgb(0xFFC070), Math.Clamp(u * 0.3f, 0, 1) + Math.Clamp(-u * 0.24f, 0, 1))); }
        Brush.Beam(town, man + V(m * 0.02f, -m * 1.05f), man + V(m * 0.17f, -m * 1.02f), 2.6f, new Ramp(0x8A3A10, 0xF08A2A, 0xFFC070), 0.5f, -1, 3);
        foreach (var (dx, dy) in new[] { (-0.05f, 1.1f), (0.05f, 1.1f), (0f, 0.8f), (0f, 0.66f) }) town.Set((int)(man.X + dx * m), (int)(man.Y - dy * m), Tone.Rgb(0x0C1020));
        for (int y = 0; y < m * 0.05f; y++) for (int x = (int)(-m * 0.15f); x < m * 0.15f; x++) town.Set((int)man.X + x, (int)(man.Y - m * 0.93f) + y, new Ramp(0x5A1418, 0xC03A34, 0xF08A6A)[0.6f - y * 0.1f]);
        for (int y = 0; y < m * 0.2f; y++) for (int x = (int)(-m * (y > m * 0.16f ? 0.16f : 0.1f)); x < m * (y > m * 0.16f ? 0.16f : 0.1f); x++) town.Set((int)man.X + x, (int)(man.Y - m * 1.34f) + y, new Ramp(0x0A0E1E, 0x1E2438, 0x4A5068)[0.4f - x / m]);
        // The farmer at the window, warm light on their face; a neighbour hurrying home.
        Person(e, sp, town, -0.75f, g, 6.3f, e.Look, V(-0.85f, -0.2f), 0.44f, true, 0x24346A, 0.22f, f => f.Side());
        Person(e, sp, town, 3.1f, g, 11.5f, VillagerDb.SeededLook(77, true, LifeStage.Grown), V(0.3f, -0.6f), 0.4f, false, 0x3C5490, 0.4f, f => f.Walk(0.4f, cloak: true));
        var lp = sp.At(lx, g + 2.62f, lz);
        Build.LampPost(town, lp.X, lp.Y + 8 * U, 34 * U, 0.3f);
        e.Stir(new Flicker(new[] { (lp.X, lp.Y - 26 * U, 30 * U), (lp.X, lp.Y - 26 * U, 10 * U) }, 0xFFB860, 0.34f, 0.08f, 1.5f));
        var mid = sp.At((wx0 + wx1) / 2, (wy0 + wy1) / 2, z0);
        e.Stir(new Flicker(new[] { (mid.X, mid.Y, 90 * U) }, 0xFF9A40, 0.12f, 0.2f, 1.5f));
        var ch = sp.At(-5.5f, g + 9.2f, 9.8f);
        e.Stir(new Smoke(e, Math.Max(ch.X, 30), Math.Max(4, ch.Y), 0x90A0C8, 60, 40, 3, 12, 0.3f));
        e.Stir(new Falling(e, 110, new uint[] { 0xE0EAFF, 0xFFFFFF }, 30, 9, 9, 2));

        // In front: a snowy hedge and fence in the dark.
        var front = e.Sheet(1);
        float Edge(float x) => e.Y(0.93f) - 24 * U * N.Smooth(0.34f, 0, x / W) - 16 * U * N.Smooth(0.7f, 1, x / W) + (N.V(x / (32 * U), 2, 4) - 0.5f) * 9 * U;
        var near = new Ramp(0x0A1028, 0x141E44, 0x24346C, 0x44609C, 0x88A4D4, 0xD0E0FF);
        Build.Fence(front, V(-6, e.Y(0.94f)), V(e.X(0.24f), e.Y(1.0f)), 70 * U, 52 * U, 5, 0.24f, 7, new Ramp(0x080A18, 0x141830, 0x283050, 0x4A5880));
        Brush.Slope(front, Edge, H, near, (x, y) => 0.78f - (y - Edge(x)) / (46 * U) * 0.6f + (N.F(x / 30f, y / 12f, 4, 3) - 0.5f) * 0.2f, rng, 4, 10, 0.05f);
        for (int i = 0; i <= 4; i++)
        {
            float t = MathF.Pow(i / 4f, 1.5f), x = -6 + (e.X(0.24f) + 6) * (1 - MathF.Pow(1 - i / 4f, 1.5f)), y = e.Y(0.94f) + (e.Y(1.0f) - e.Y(0.94f)) * (x + 6) / (e.X(0.24f) + 6) - (70 - 18 * (x + 6) / (e.X(0.24f) + 6)) * U;
            for (int a = (int)(-7 * U); a < 7 * U; a++) for (int b = 0; b < 5 * U * MathF.Sqrt(1 - a * a / (49 * U * U + 1)); b++) front.Set((int)x + a, (int)y - b + 2, near[0.9f - b * 0.02f]);
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x080C22, 0.62f);
        e.Stir(new Falling(e, 34, new uint[] { 0xFFFFFF, 0xDCE8FF }, 52, 16, 14, 3));
    }
}
