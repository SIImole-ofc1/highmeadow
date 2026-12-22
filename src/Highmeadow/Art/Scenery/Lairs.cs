using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// The pictures in the storybook that opens when a boss wakes: on its left page the farm, in the colours of the season,
/// on its right page the place the boss comes from. Whoever stands in them hides the middle, so what there is to see
/// is above and beside them, and the last sheet of each picture goes in front of their feet.
/// </summary>
public static partial class Lairs
{
    static V2 V(float x, float y) => new(x, y);

    public static Picture Farm(Season season, int w, int h, Appearance look)
    {
        var e = new Easel(w, h, 7, look) { Colours = 64 };
        PaintFarm(e, season);
        return Picture.Finish("the farm", e);
    }

    public static Picture Of(MonsterKind kind, int w, int h)
    {
        var e = new Easel(w, h, 11 + (int)kind, new Appearance()) { Colours = 60 };
        (Paints.GetValueOrDefault(kind) ?? ThroneHall)(e);
        return Picture.Finish(kind.ToString(), e);
    }

    static readonly Dictionary<MonsterKind, Action<Easel>> Paints = new()
    {
        [MonsterKind.King] = ThroneHall,
        [MonsterKind.Golem] = Ruin,
        [MonsterKind.IronGolem] = Foundry,
        [MonsterKind.BoneColossus] = Ossuary,
        [MonsterKind.WraithLord] = Tombs,
        [MonsterKind.Archmage] = Sanctum,
        [MonsterKind.ClockworkKnight] = Clockworks,
        [MonsterKind.BroodQueen] = e => Webs(e, 0),
        [MonsterKind.FrostWidow] = e => Webs(e, 1),
        [MonsterKind.VenomMother] = e => Webs(e, 2),
        [MonsterKind.SlimeSovereign] = Slimes,
        [MonsterKind.MagmaSalamander] = Magma,
        [MonsterKind.MoleTyrant] = Burrow,
        [MonsterKind.CrystalBasilisk] = Crystals,
        [MonsterKind.HiveEmpress] = Hive,
        [MonsterKind.AmberScorpion] = Canyon,
        [MonsterKind.ElderTreant] = GreatWood,
        [MonsterKind.ShadowStag] = NightWood,
        [MonsterKind.MoonMoth] = MoonGlade,
        [MonsterKind.DireAlpha] = WinterWood,
        [MonsterKind.MushroomMatriarch] = Glowcaps,
        [MonsterKind.PumpkinKing] = PumpkinField,
        [MonsterKind.ScarecrowBaron] = CornField,
        [MonsterKind.BogMonarch] = Bog,
        [MonsterKind.StormRoc] = Eyrie,
        [MonsterKind.Yeti] = Glacier,
    };

    // ───────────────────────── The farm ─────────────────────────

    static readonly Ramp[] Grass =
    {
        new(0x12301E, 0x245030, 0x43803C, 0x82B24C, 0xCCDC78), new(0x103020, 0x1E522C, 0x398638, 0x74B844, 0xC8E070),
        new(0x2A2016, 0x5A4222, 0x92702C, 0xC8A242, 0xF4D87A), new(0x4C5C88, 0x8092BC, 0xB4C4E0, 0xE2EAF6, 0xFFFFFF),
    };

    static void PaintFarm(Easel e, Season season)
    {
        float U = e.U;
        int W = e.W, H = e.H, s = (int)season;
        var rng = e.Rng;
        float hz = e.Y(0.50f);
        var toSun = V(-0.75f, -0.5f);
        var sun = V(e.X(0.10f), e.Y(0.30f));

        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, season switch
        {
            Season.Spring => new Ramp(0x4C78C4, 0x7CA6DC, 0xB4D0E4, 0xF4E2C8, 0xFFECBC),
            Season.Summer => new Ramp(0x2C6CC4, 0x58A0E0, 0x9CD0EC, 0xE4F0DC, 0xFFF2C0),
            Season.Fall => new Ramp(0x4C5090, 0x8A709E, 0xD48C8C, 0xFCBC80, 0xFFE2A0),
            _ => new Ramp(0x5A6CB0, 0x8C9CD0, 0xC8C4DC, 0xF8DAD0, 0xFFECD0),
        }, 11, 0.06f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(season == Season.Winter ? 0xC8D4E8u : season == Season.Fall ? 0xD89A70u : 0xB8D0A0u));
        Brush.Glow(sky, sun.X, sun.Y, 240 * U, 200 * U, 0xFFF0B0, 0.75f);
        Brush.Disc(sky, sun.X, sun.Y, 17 * U, 0xFFFEF0, 0xFFF0B0, 70 * U, 0.8f);
        Brush.Rays(sky, sun.X, sun.Y, -0.9f, 1.9f, 330 * U, 0xFFF4C0, 0.34f, 5, 4);
        var cl = season == Season.Fall ? new Ramp(0x8A7CA0, 0xC08C98, 0xF0AC90, 0xFFD8A0, 0xFFF6D8) : season == Season.Winter ? new Ramp(0x8C98C0, 0xB4BCD8, 0xDCD8E8, 0xFFF2EC, 0xFFFFFF) : new Ramp(0x7C9CC8, 0xA8C4E0, 0xDCE8F0, 0xFFFFFF, 0xFFFFFF);
        Brush.Cumulus(sky, e.X(0.44f), e.X(1.24f), e.Y(0.36f), e.Y(0.03f), cl, new V3(-0.8f, -0.5f, 0.4f), 23, 17 * U);
        Brush.Cumulus(sky, e.X(-0.12f), e.X(0.30f), e.Y(0.16f), e.Y(0.03f), cl, new V3(-0.5f, 0.6f, 0.4f), 9, 9 * U);
        e.Stir(new Birds(e, 4, e.X(0.66f), e.Y(0.11f), 60 * U, 0x4A5878));

        // Hills behind hills, with hedges and woods.
        var far = e.Sheet(0.12f);
        uint air = season switch { Season.Fall => 0xD8A08Cu, Season.Winter => 0xC4CCE4u, _ => 0xA8C8D4u };
        Brush.Slope(far, Brush.Ridge(hz - 8 * U, 22 * U, 120 * U, 3), H, Grass[s].Through(air, 0.62f), (x, y) => 0.62f - (y - hz) / H * 0.7f, rng, 2, 5, 0.16f);
        var wood = season switch { Season.Fall => new Ramp(0x4A2A20, 0x8A4A24, 0xC87A30, 0xF0B050), Season.Winter => new Ramp(0x4A5478, 0x6C7AA0, 0x98A6C8, 0xD8E0F0), _ => new Ramp(0x163428, 0x2A5638, 0x4C843E, 0x8CB450) };
        for (int i = 0; i < 46; i++) { float x = (float)rng.NextDouble() * W, y = hz + (4 + 26 * (float)rng.NextDouble()) * U; Brush.FarTree(far, x, y, (6 + 5 * (float)rng.NextDouble()) * U, wood.Through(air, 0.42f), toSun, rng); }
        Brush.Haze(far, hz - 8 * U, hz + 50 * U, air, 0.3f, 4);

        // The hill with the cabin on it, rows of crops running down it.
        var hill = e.Sheet(0.4f);
        float Crest(float x) => e.Y(0.625f) - 24 * U * N.Smooth(0.52f, 0.02f, x / W) - 14 * U * N.Smooth(0.6f, 1, x / W) + (N.V(x / (30 * U), 2, 5) - 0.5f) * 5 * U;
        Brush.Slope(hill, Crest, H, Grass[s], (x, y) => 0.62f - (y - Crest(x)) / H * 0.5f + (N.F(x / (36 * U), y / (11 * U), 14, 3) - 0.5f) * 0.44f - x / W * 0.14f, rng, 2, 6, 0.24f);
        var bloom = season switch
        {
            Season.Spring => new Ramp(0x6A3458, 0xB06488, 0xECA0B8, 0xFFD6DE, 0xFFF8F4), Season.Summer => new Ramp(0x0E2A1C, 0x1C4C2A, 0x387C36, 0x74AE44, 0xC8DC6C),
            Season.Fall => new Ramp(0x3A1814, 0x7E3818, 0xC4641E, 0xF29C36, 0xFFD678), _ => new Ramp(0x3A3040, 0x6A5C70, 0xA89CB4, 0xE4E4F0, 0xFFFFFF),
        };
        foreach (var (tx, size) in new[] { (0.90f, 25f), (1.03f, 30f), (0.70f, 15f) })
        {
            float bx = e.X(tx), by = Crest(bx) + 4 * U;
            Brush.Beam(hill, V(bx, by), V(bx - 2 * U, by - size * 1.4f * U), size * 0.2f * U, Build.Timber, 0.4f, -1, (int)(tx * 100));
            Brush.Crown(hill, bx - 2 * U, by - size * 1.9f * U, size * U, size * 0.92f * U, bloom, toSun, rng, 0.2f, 0.04f, 1);
        }
        for (int row = 0; row < 7; row++)
        {
            // (Each row runs away over the hill towards one point.)
            var end = V(e.X(0.62f), Crest(e.X(0.62f)) - 6 * U);
            var near = V(e.X(0.30f + 0.16f * row), H);
            for (float t = 0.12f; t < 1; t += 0.035f)
            {
                var p = V2.Lerp(end, near, t * t);
                if (p.Y < Crest(p.X) + 2 * U) continue;
                float q = (1.4f + 9 * t * t) * U;
                for (int x = (int)(-q * 1.5f); x <= q * 1.5f; x++) for (int y = 0; y < q * 0.5f; y++) hill.Tint((int)p.X + x, (int)p.Y + y, Tone.Rgb(season == Season.Winter ? 0x8C98BCu : 0x5A3A24u), 0.7f);
                Brush.Clump(hill, p.X, p.Y - q * 0.4f, q, q * 0.8f, season == Season.Winter ? new Ramp(0x6A7AA4, 0xB4C0DC, 0xF4F8FF) : new Ramp(0x163A20, 0x2E6A2E, 0x5CA03C, 0xB4D85C), toSun, rng, 0.16f);
            }
        }
        float cx = e.X(0.155f);
        var chimney = Build.Cabin(hill, cx - 34 * U, Crest(cx) + 9 * U, 0.98f * U, 0.5f, -1, 12, true, season == Season.Winter ? null : new Ramp(0x2A1614, 0x5C2C20, 0x9A4C30, 0xD07C4C, 0xF8BC80), season == Season.Winter ? 0.75f : 0);
        Build.Fence(hill, V(e.X(-0.06f), Crest(e.X(0)) + 24 * U), V(e.X(0.44f), Crest(e.X(0.44f)) + 18 * U), 15 * U, 14 * U, 9, 0.5f, 4);
        e.Stir(new Smoke(e, chimney.X, chimney.Y, 0xF4ECE0, 40, 16, 1, 6, 0.4f));
        Brush.Lamp(hill, e.X(0), e.Y(0.55f), 200 * U, 90 * U, 0xFFE8A0, 0.28f);

        // In front of the farmer: what grows this season.
        var front = e.Sheet(1);
        float Edge(float x) => e.Y(0.955f) - 16 * U * N.Smooth(0.30f, 0, x / W) - 18 * U * N.Smooth(0.74f, 1.02f, x / W) + (N.V(x / (18 * U), 6, 4) - 0.5f) * 6 * U;
        Brush.Slope(front, x => Edge(x) + 3 * U, H, Grass[s], (x, y) => 0.3f, rng, 2, 6, 0.14f);
        Brush.Grass(front, Edge, H + 16 * U, 10 * U, 24 * U, Grass[s], (x, y) => 0.72f - (y - Edge(x)) / H * 3.4f, rng, 0.15f, 0.9f);
        // (Spots along the lower edge, the ones at the sides standing higher.)
        IEnumerable<(float X, float K)> Along(int n) => Enumerable.Range(0, n).Select(i => ((i + 0.5f) / n + ((float)rng.NextDouble() - 0.5f) * 0.6f / n, 0f)).Select(p => (p.Item1, MathF.Pow(MathF.Abs(p.Item1 - 0.46f) * 2, 1.6f))).OrderBy(_ => rng.Next());
        var leaf = new Ramp(0x0E2A1E, 0x1E4C2C, 0x3C7E38, 0x7CB44A, 0xD0E47C);
        if (season == Season.Spring)
        {
            var cups = new[] { new Ramp(0x6A1220, 0xB42638, 0xF0505A, 0xFF9A8C), new Ramp(0x8A3A5C, 0xD8709C, 0xFFA8C4, 0xFFE0E8), new Ramp(0x9A5A10, 0xE8A020, 0xFFD448, 0xFFF4A8), new Ramp(0x4A2A6A, 0x7E4CA8, 0xB488DC, 0xE8D0FF) };
            foreach (var (x, k) in Along(30)) Props.Tulip(front, e.X(x), H + 4 * U, (30 + 44 * k + 10 * (float)rng.NextDouble()) * U, cups[rng.Next(cups.Length)], leaf, toSun, rng);
            e.Stir(new Falling(e, 16, new uint[] { 0xFFD8E0, 0xF8B0C4, 0xFFF4F4 }, 14, 10, 9, 2, turning: true));
        }
        else if (season == Season.Summer)
        {
            foreach (var (x, k) in Along(15)) Props.Sunflower(front, e.X(x), H + 6 * U, (24 + 74 * k + 12 * (float)rng.NextDouble()) * U, (11 + 6 * k + 3 * (float)rng.NextDouble()) * U, toSun, rng, null, leaf);
            e.Stir(new Fireflies(e, 7, e.X(0), e.Y(0.55f), e.X(1), e.Y(0.95f), 0xFFFBE0, 0xFFE880, 4));
        }
        else if (season == Season.Fall)
        {
            var gold = new Ramp(0x3A2018, 0x8A5424, 0xD09034, 0xF8C858, 0xFFF0B0);
            Brush.Wheat(front, x => Edge(x) + 4 * U - 10 * U * MathF.Abs(x / W - 0.5f), H + 26 * U, 24 * U, 44 * U, gold, (x, y) => 0.78f - (y - Edge(x)) / H * 1.4f, rng, 0.25f, 0.7f, (x, _) => MathF.Abs(x / W - 0.47f) > 0.16f);
            foreach (var (x, k) in Along(9)) Props.Pumpkin(front, e.X(x), H + (4 - 8 * (float)rng.NextDouble()) * U, (12 + 13 * k + 4 * (float)rng.NextDouble()) * U, toSun, rng.Next(999), null, false, 0.30f);
            e.Stir(new Falling(e, 20, new uint[] { 0xF09A34, 0xD8602A, 0xFFD070 }, 20, 14, 10, 2, turning: true));
        }
        else
        {
            var holly = new Ramp(0x0C2A24, 0x1A4A36, 0x34704A, 0x6CA070);
            foreach (var (x, k) in Along(16))
            {
                float bx = e.X(x), by = e.Y(0.99f) - (4 + 34 * k * (float)rng.NextDouble()) * U;
                Brush.Clump(front, bx, by, (13 + 8 * k) * U, (9 + 7 * k) * U, holly, toSun, rng, 0.5f, 0, 0.95f, 1, 0.4f);
                for (int i = 0; i < 6; i++) Brush.Rose(front, bx + ((float)rng.NextDouble() - 0.5f) * 20 * U, by + ((float)rng.NextDouble() - 0.6f) * 12 * U, 2.6f * U, new Ramp(0x5A0E18, 0xB8202C, 0xF04848, 0xFFC0A8), toSun, rng);
                for (int i = 0; i < 26; i++) front.Lay((int)(bx + ((float)rng.NextDouble() - 0.5f) * 26 * U), (int)(by - (4 + 6 * (float)rng.NextDouble()) * U), Tone.Rgb(0xF8FBFF), 1);
            }
            e.Stir(new Falling(e, 46, new uint[] { 0xFFFFFF, 0xE8F0FF }, 22, 6, 10, 2));
        }
    }

    // ───────────────────────── Halls ─────────────────────────

    /// <summary>
    /// A vaulted hall looking down its middle: a floor, two rows of pillars, dim aisles behind them, and a tall window (or
    /// whatever glass gives) in the end wall. y0 is the height of the end wall's opening.
    /// </summary>
    static Space Hall(Easel e, Ramp stone, Ramp floor, Func<Spot, Mat?>? carpet, Func<Spot, Mat?>? end, float sky, float tone = 0, bool vault = true, float pillar = 0.44f, bool round = true)
    {
        float U = e.U;
        const float low = -1.75f, top = 4.7f, aisle = 2.55f, side = 4.3f, back = 12.5f;
        var sp = new Space(e, e.X(0.5f), e.Y(0.47f), 330 * U) { Sky = sky, Up = 0.07f, Corners = 0.22f, CornerReach = 1.1f };
        var slabs = Stuff.Stones(floor, 0.85f, 1.05f, 4, tone, 0.18f, 0.7f);
        sp.Box(-6, low - 0.4f, 1.2f, 6, low, back + 1, carpet == null ? slabs : s => s.N.Y > 0.5f ? carpet(s) ?? slabs(s) : slabs(s));
        // (What the end gives as far too dark to be seen, below -5, is a hole in the wall.)
        sp.Box(-6, -3, back, 6, 8, back + 0.5f, s => { var m = end?.Invoke(s) ?? Stuff.Stones(stone, 0.36f, 0.7f, 8, tone - 0.02f)(s); return m is { T: < -5 } ? null : m; });
        sp.Box(-side - 0.5f, -3, 1, -side, 8, back + 1, Stuff.Stones(stone, 0.36f, 0.7f, 9, tone - 0.1f));
        sp.Box(side, -3, 1, side + 0.5f, 8, back + 1, Stuff.Stones(stone, 0.36f, 0.7f, 10, tone - 0.1f));
        for (int i = 0; i < 4; i++)
        {
            float z = 4.1f + i * 2.5f;
            foreach (int k in new[] { -1, 1 })
            {
                float x = k * aisle;
                if (round) sp.Drum(x, z, pillar, low, top, Stuff.Stones(stone, 0.5f, 0.6f, 20 + i, tone + 0.04f, 0.16f));
                else sp.Box(x - pillar, low, z - pillar, x + pillar, top, z + pillar, Stuff.Stones(stone, 0.44f, 0.62f, 20 + i, tone + 0.04f, 0.16f));
                sp.Box(x - pillar * 1.45f, low, z - pillar * 1.45f, x + pillar * 1.45f, low + 0.34f, z + pillar * 1.45f, Stuff.Plain(stone, tone + 0.06f));
                sp.Box(x - pillar * 1.4f, 2.5f, z - pillar * 1.4f, x + pillar * 1.4f, 2.8f, z + pillar * 1.4f, Stuff.Plain(stone, tone + 0.1f));
            }
            if (!vault) continue;
            // A pointed arch from pillar to pillar.
            sp.Pane(new(-aisle - 1.8f, 2.6f, z), new(2 * aisle + 3.6f, 0, 0), new(0, 4, 0), Stuff.Stones(stone, 0.4f, 0.55f, 30 + i, tone).But(s =>
            {
                float x = MathF.Abs(s.P.X), y = s.P.Y - 2.8f;
                if (x > aisle + pillar) { x -= aisle + 1.2f; return x * x + y * y < 0.9f; }
                // (Two circles that meet in a point.)
                return y > 0 && (x + 0.7f) * (x + 0.7f) + y * y < 8.0f || y <= 0 && x < aisle - pillar;
            }), true);
        }
        return sp;
    }

    /// <summary>The shape of a pointed window: 0 outside it, else how far in from its edge.</summary>
    static float Lancet(float x, float y, float wide, float foot, float spring, float point)
    {
        x = MathF.Abs(x);
        if (y < foot || x > wide) return 0;
        if (y <= spring) return Math.Min(wide - x, y - foot);
        float h = point - spring, r = (wide * wide + h * h) / (2 * wide), d = r - MathF.Sqrt((x + r - wide) * (x + r - wide) + (y - spring) * (y - spring));
        return Math.Max(0, d);
    }

    /// <summary>A torch in an iron bracket: its fire, and the light it throws.</summary>
    static void Torch(Easel e, Space sp, Sheet s, float x, float y, float z, uint[]? fire = null, uint glow = 0xFF9A3A)
    {
        var at = sp.At(x, y, z);
        float q = sp.Scale(z);
        Brush.Beam(s, V(at.X, at.Y + q * 0.42f), V(at.X, at.Y), Math.Max(2, q * 0.10f), Build.Iron, 0.4f, -1, 3);
        e.Stir(new Flames(e, at.X, at.Y + 1, q * 0.26f, q * 0.52f, (int)(x * 7 + z * 3) + 40, fire ?? Array.Empty<uint>()));
        e.Stir(new Flicker(new[] { (at.X, at.Y - q * 0.14f, q * 0.7f), (at.X, at.Y - q * 0.14f, q * 1.9f) }, glow, 0.26f, 0.3f, 6));
    }

    /// <summary>What's dark in front, at the foot of a hall: broken stones at the sides.</summary>
    static Sheet Rubble(Easel e, Ramp stone, float tone, int seed, Ramp? moss = null, float high = 1)
    {
        var rng = new Random(seed);
        var f = e.Sheet(1);
        foreach (var (x, r) in new[] { (0.02f, 30f), (0.13f, 19f), (0.99f, 32f), (0.88f, 20f), (0.22f, 10f), (0.79f, 11f) })
            Props.Boulder(f, e.X(x), e.H + 3 * e.U, r * e.U, r * (0.62f + 0.2f * (float)rng.NextDouble()) * e.U * high, stone, V(x < 0.5f ? 0.6f : -0.6f, -0.5f), rng.Next(999), tone, moss);
        return f;
    }

    static void ThroneHall(Easel e)
    {
        float U = e.U;
        var stone = new Ramp(0x0E0C18, 0x221E30, 0x403A4C, 0x6A6070, 0x9C8E8C, 0xD8C4A4);
        var red = new Ramp(0x240610, 0x561020, 0x961E28, 0xD0443A, 0xF08A5C);
        var gold = new Ramp(0x4A2A0C, 0x9A6418, 0xE0A834, 0xFFE07C);
        Mat? Window(Spot s)
        {
            float d = Lancet(s.P.X, s.P.Y, 1.45f, 0.9f, 3.2f, 5.0f);
            if (d <= 0) return null;
            if (d < 0.12f) return new Mat(stone, 0.7f);
            // Leaded panes: a crown over a sun, in red, gold and blue.
            float x = s.P.X, y = s.P.Y, gx = MathF.Abs(x * 2.4f - MathF.Round(x * 2.4f)), gy = MathF.Abs(y * 2.1f - MathF.Round(y * 2.1f)), r = MathF.Sqrt(x * x + (y - 3.1f) * (y - 3.1f));
            if (gx < 0.05f || gy < 0.045f || MathF.Abs(r - 0.8f) < 0.05f) return new Mat(Build.Iron, 0.16f, 1);
            float own = N.H((int)MathF.Round(x * 2.4f + 0.5f), (int)MathF.Round(y * 2.1f + 0.5f), 4);
            if (r < 0.8f) return new Mat(gold, 0.72f + own * 0.3f - r * 0.2f, 1);
            return own < 0.4f ? new Mat(new Ramp(0x6A1020, 0xD03A34, 0xFF8A5A), 0.5f + own * 0.6f, 1) : own < 0.72f ? new Mat(new Ramp(0x1A2A6A, 0x3E68B8, 0x9CC8F0), 0.3f + own * 0.5f, 1) : new Mat(gold, 0.62f + own * 0.3f, 1);
        }
        Mat? Carpet(Spot s) => MathF.Abs(s.P.X) < 0.95f ? new Mat(MathF.Abs(s.P.X) > 0.78f && MathF.Abs(s.P.X) < 0.88f ? gold : red, 0.12f + (N.V(s.P.X * 9, s.P.Z * 9, 3) - 0.5f) * 0.12f) : null;
        var room = e.Sheet(0.2f);
        var sp = Hall(e, stone, stone.Through(0x3A2A4A, 0.2f), Carpet, Window, 0.10f);
        // Crimson banners with a gold crown between the pillars.
        for (int i = 0; i < 3; i++)
            foreach (int k in new[] { -1, 1 })
            {
                float z = 5.35f + i * 2.5f;
                sp.Pane(new(k * 2.5f, 3.0f, z - 0.5f), new(0, 0, 1.0f), new(0, -2.7f, 0), s =>
                {
                    float u = s.U - 0.5f, v = s.V;
                    if (v > 2.45f - MathF.Abs(u) * 0.8f + 0.3f) return null;
                    bool crown = v is > 0.9f and < 1.4f && MathF.Abs(u) < 0.3f && v > 1.15f - 0.2f * MathF.Abs(MathF.Cos(u * 15.7f));
                    return new Mat(crown || MathF.Abs(MathF.Abs(u) - 0.42f) < 0.035f ? gold : red, 0.3f + MathF.Sin(u * 11 + v) * 0.1f);
                }, false);
            }
        foreach (int k in new[] { -1, 1 }) { sp.Lamp(k * 1.95f, 1.1f, 3.9f, 6.5f, 0.75f, 0xFF9A40); sp.Lamp(k * 1.95f, 1.1f, 6.5f, 6.5f, 0.6f, 0xFF9A40); }
        sp.Lamp(0, 2.6f, 10.6f, 8, 0.45f, 0xFFC890, false);
        sp.Paint(room);
        var win = sp.At(0, 3.1f, 12.4f);
        Brush.Glow(room, win.X, win.Y, 190 * U, 190 * U, 0xFFB870, 0.4f);
        Brush.Rays(room, win.X, win.Y, 0.25f, 2.9f, 330 * U, 0xFFD090, 0.34f, 8, 4);
        foreach (int k in new[] { -1, 1 }) { Torch(e, sp, room, k * 2.05f, 1.0f, 3.65f); Torch(e, sp, room, k * 2.05f, 1.0f, 6.15f); }
        e.Stir(new Motes(e, 26, e.X(0.2f), e.Y(0.1f), e.X(0.8f), e.Y(0.9f), (_, _) => 0.8f, 0xFFE0A0));
        var front = Rubble(e, stone, 0.32f, 5);
        Brush.Sink(front, e.Y(0.9f), e.H, 0x0A0814, 0.4f);
    }

    static void Ruin(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var stone = new Ramp(0x0E1614, 0x22302A, 0x445248, 0x707C68, 0xA8AE8C, 0xE4E2B8);
        var moss = new Ramp(0x0E1C10, 0x1E3A1C, 0x3E682A, 0x7CA040, 0xC8D870);
        var room = e.Sheet(0.2f);
        // The roof fell in long ago: the end of the hall is open to a green wood in the sun.
        Brush.Sky(room, e.H, new Ramp(0xF8FCD0, 0xD8ECA0, 0x8CB860, 0x406C38), 4, 0.2f);
        for (int i = 0; i < 16; i++) Brush.Crown(room, e.X(0.2f + 0.6f * (float)rng.NextDouble()), e.Y(0.34f + 0.3f * (float)rng.NextDouble()), 24 * U, 20 * U, new Ramp(0x3A6A34, 0x6C9C44, 0xB4D064, 0xF0F4A8), V(0.2f, -0.9f), rng, 0.2f);
        var sp = Hall(e, stone, stone, null, s => s.P.Y > -0.5f + 2.2f * N.L(s.P.X * 0.9f, 1, 5) + s.P.X * s.P.X * 0.20f ? new Mat(stone, -9) : null, 0.2f, 0.02f);
        sp.Sun(V3.Normalize(new V3(-0.25f, 0.8f, 0.45f)), 0.5f, 0xFFF0B0);
        sp.Paint(room);
        Brush.Glow(room, e.X(0.5f), e.Y(0.22f), 170 * U, 200 * U, 0xF8F0B0, 0.55f);
        Brush.Rays(room, e.X(0.64f), e.Y(-0.12f), 1.0f, 2.7f, 420 * U, 0xFFF6C0, 0.5f, 6, 4);
        // Ivy on the pillars, and grass between the slabs.
        foreach (int k in new[] { -1, 1 })
            for (int i = 0; i < 46; i++)
            {
                float z = rng.Next(2) == 0 ? 4.0f : 6.5f, t = (float)rng.NextDouble();
                var p = sp.At(k * (2.5f + ((float)rng.NextDouble() - 0.5f) * 0.8f), -1.7f + 5.6f * t, z);
                Brush.Clump(room, p.X, p.Y, sp.Scale(z) * 0.14f, sp.Scale(z) * 0.12f, moss, V(-k * 0.6f, -0.6f), rng, 0.24f, 0.05f, 0.95f, 0.8f, 0.5f);
            }
        Brush.Grass(room, x => e.Y(0.80f), e.H + 6, 5 * U, 15 * U, moss, (x, y) => 0.62f, rng, 0.1f, 0.32f, (x, y) => N.F(x / (16 * U), y / (7 * U), 9, 3) > 0.52f);
        e.Stir(new Motes(e, 34, e.X(0.1f), e.Y(0.05f), e.X(0.9f), e.Y(0.95f), (_, _) => 0.9f, 0xFFFCD0));
        e.Stir(new Falling(e, 12, new uint[] { 0xB8D060, 0xE8E080 }, 14, 6, 9, 2, turning: true));
        var front = Rubble(e, stone, 0.42f, 8, moss, 1.1f);
        Brush.Grass(front, x => e.Y(0.975f) - 12 * U * MathF.Pow(MathF.Abs(x / e.W - 0.5f) * 2, 2), e.H + 14 * U, 9 * U, 22 * U, moss, (x, y) => 0.6f, rng, 0.1f, 0.8f);
    }

    static readonly Ramp Molten = new(0x5A0E08, 0xB82A10, 0xF0641C, 0xFFAC38, 0xFFF0A0, 0xFFFFF0);

    static void Foundry(Easel e)
    {
        float U = e.U;
        var rng = e.Rng;
        var iron = new Ramp(0x0A080C, 0x1C161C, 0x382C30, 0x64504A, 0x9C7E68, 0xE0BC90);
        Mat? Furnace(Spot s)
        {
            float d = Lancet(s.P.X, s.P.Y, 1.7f, -0.6f, 2.0f, 3.9f);
            if (d <= 0) return null;
            if (d < 0.26f) return new Mat(iron, 0.4f + (MathF.Abs(MathF.Sin(MathF.Atan2(s.P.Y - 1.6f, s.P.X) * 12)) > 0.9f ? -0.2f : 0));
            if (MathF.Abs(s.P.X * 1.5f - MathF.Round(s.P.X * 1.5f)) < 0.075f) return new Mat(iron, 0.05f, 1);
            return new Mat(Molten, 0.50f + 0.5f * N.F(s.P.X * 1.4f, s.P.Y * 0.8f, 7, 4) - (s.P.Y - 1) * 0.07f, 1);
        }
        // Channels of melted iron run along the floor.
        Mat? Channel(Spot s) => MathF.Abs(MathF.Abs(s.P.X) - 1.75f) < 0.26f ? new Mat(Molten, 0.56f + 0.5f * (N.F(s.P.X * 3, s.P.Z * 1.4f, 5, 3) - 0.3f), 1) : MathF.Abs(MathF.Abs(s.P.X) - 1.75f) < 0.36f ? new Mat(iron, 0.3f) : null;
        var room = e.Sheet(0.2f);
        var sp = Hall(e, iron, iron, Channel, Furnace, 0.06f, 0, true, 0.42f, round: false);
        sp.Lamp(0, 1.2f, 10.8f, 11, 1.1f, 0xFF7A30, false);
        for (int i = 0; i < 4; i++) foreach (int k in new[] { -1, 1 }) sp.Lamp(k * 1.75f, -1.4f, 2.6f + i * 2.3f, 3.6f, 0.62f, 0xFF6A20, false);
        // Great kettles over the channels, on chains.
        foreach (int k in new[] { -1, 1 })
        {
            sp.Drum(k * 2.0f, 7.4f, 0.5f, 1.2f, 2.1f, Stuff.Plain(iron, 0.12f), 0.7f);
            sp.Drum(k * 2.0f, 7.4f, 0.05f, 2.1f, 6, Stuff.Plain(iron, 0.1f));
        }
        sp.Paint(room);
        var mouth = sp.At(0, 1.3f, 12.4f);
        Brush.Glow(room, mouth.X, mouth.Y, 210 * U, 170 * U, 0xFF7A28, 0.55f);
        Brush.Glow(room, e.X(0.5f), e.H, 260 * U, 80 * U, 0xFF5A18, 0.3f);
        // Chains hang down in front.
        foreach (var (x, len, z) in new[] { (0.10f, 0.42f, 6f), (0.25f, 0.25f, 4.2f), (0.80f, 0.34f, 4.6f), (0.93f, 0.52f, 6.4f) })
            for (int i = 0; i * z * U < e.Y(len); i++)
                for (int y = 0; y < z * U; y++) for (int q = (int)(-z * 0.42f * U); q <= z * 0.42f * U; q++)
                    {
                        float u = q / (z * 0.42f * U), v = y / (z * U) * 2 - 1;
                        if (i % 2 == 0 ? MathF.Abs(u * u + v * v - 0.75f) < 0.34f : MathF.Abs(u) < 0.36f) room.Set((int)e.X(x) + q, (int)(i * z * U * 0.9f) + y, iron[0.52f + (x < 0.5f ? u : -u) * 0.3f]);
                    }
        e.Stir(new Flicker(new[] { (mouth.X, mouth.Y, 70 * U), (mouth.X, mouth.Y, 140 * U) }, 0xFF7A28, 0.24f, 0.3f, 5));
        e.Stir(new Sparks(e, e.X(0.5f), e.Y(0.9f), e.W * 0.8f, 60, 26, 0, 0xFFF0A0, 0xFFB040, 0xFF6A20));
        var front = Rubble(e, iron, 0.26f, 6);
        Brush.Glow(front, e.X(0.5f), e.H, 150 * U, 60 * U, 0xFF6A20, 0.4f);
    }

    static readonly Ramp Bone = new(0x1C1814, 0x4A4234, 0x8C7E60, 0xC8B88C, 0xF4E8C0);

    static void Ossuary(Easel e)
    {
        float U = e.U;
        var stone = new Ramp(0x0A0E12, 0x1A2226, 0x343E3E, 0x5C6558, 0x929678, 0xD0CCA0);
        Mat? Altar(Spot s)
        {
            float d = Lancet(s.P.X, s.P.Y, 1.9f, -1.2f, 2.2f, 4.2f);
            if (d <= 0) return null;
            if (d < 0.2f) return new Mat(stone, 0.5f);
            return new Mat(new Ramp(0x0C2A2A, 0x1E5E54, 0x5CB890, 0xD8FFD8), 0.62f - MathF.Abs(s.P.X) * 0.1f - MathF.Abs(s.P.Y - 1.6f) * 0.12f + (N.F(s.P.X, s.P.Y * 1.6f, 7, 3) - 0.5f) * 0.4f, 1);
        }
        var room = e.Sheet(0.2f);
        var sp = Hall(e, stone, stone, null, Altar, 0.10f, 0);
        sp.Lamp(0, 1.4f, 10.4f, 10, 0.7f, 0x70E8B8, false);
        foreach (int k in new[] { -1, 1 }) { sp.Lamp(k * 1.7f, -0.7f, 3.4f, 5, 0.75f, 0xFFB860, false); sp.Lamp(k * 1.7f, -0.7f, 6.0f, 5, 0.6f, 0xFFB860, false); }
        sp.Paint(room);
        Brush.Glow(room, e.X(0.5f), e.Y(0.34f), 160 * U, 150 * U, 0x70E8C0, 0.4f);
        // Skulls in rows between the pillars, and heaps of them at the pillars' feet.
        foreach (int k in new[] { -1, 1 })
            for (int i = 0; i < 2; i++)
                for (int row = 0; row < 7; row++)
                    for (int c = 0; c < 4; c++)
                    {
                        float z = 4.85f + i * 2.5f + c * 0.36f;
                        var p = sp.At(k * 4.2f, -0.9f + row * 0.52f, z);
                        Props.Skull(room, p.X, p.Y, sp.Scale(z) * 0.17f, Bone, V(-k * 0.6f, 0.2f), 0.42f - row * 0.03f);
                    }
        var rng = e.Rng;
        for (int i = 0; i < 40; i++)
        {
            int k = i % 2 == 0 ? -1 : 1;
            float z = 3.2f + 5 * (float)rng.NextDouble();
            var p = sp.At(k * (1.6f + 1.5f * (float)rng.NextDouble()), -1.62f, z);
            Props.Skull(room, p.X, p.Y, sp.Scale(z) * 0.14f, Bone, V(-k * 0.6f, -0.5f), 0.5f);
        }
        Brush.Haze(room, e.Y(0.6f), e.H, 0x4A9484, 0.3f, 4);
        foreach (int k in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Candles(e, sp, room, k * 1.75f, -1.75f, 3.5f + i * 2.4f, 5, 0xFFC860);
        e.Stir(new MistBanks(e, 8, e.Y(0.8f), e.Y(1), 0x7CD0B0, 0.14f, 5, 36 * U));
        var front = e.Sheet(1);
        for (int i = 0; i < 30; i++)
        {
            float t = (float)rng.NextDouble(), x = t < 0.5f ? t * 0.6f - 0.06f : 1.06f - (1 - t) * 0.6f, d = MathF.Abs(x - 0.5f) * 2;
            Props.Skull(front, e.X(x), e.H + 6 * U - 44 * U * MathF.Max(0, d - 0.5f) * (float)rng.NextDouble() * 1.7f, (9 + 5 * (float)rng.NextDouble()) * U, Bone, V(x < 0.5f ? 0.5f : -0.5f, -0.6f), 0.4f);
        }
    }

    /// <summary>A few candles of different heights on the floor, burning.</summary>
    static void Candles(Easel e, Space sp, Sheet s, float x, float y, float z, int count, uint light)
    {
        var rng = new Random((int)(x * 31 + z * 7));
        var glow = new List<(float, float, float)>();
        for (int i = 0; i < count; i++)
        {
            float h = 0.14f + 0.3f * (float)rng.NextDouble(), at = z + (float)rng.NextDouble() * 0.4f;
            var p = sp.At(x + (i - count / 2f) * 0.13f, y, at);
            float q = sp.Scale(at), w = Math.Max(1, q * 0.045f);
            for (int yy = 0; yy < h * q; yy++) for (int xx = (int)-w; xx <= w; xx++) s.Set((int)p.X + xx, (int)p.Y - yy, new Ramp(0x6A4A30, 0xC8A878, 0xFFF0CC)[0.4f + yy / (h * q) * 0.5f - xx / (w + 1) * 0.2f]);
            e.Stir(new Flames(e, p.X, p.Y - h * q, Math.Max(2, q * 0.05f), q * 0.14f, i + (int)(z * 9)));
            glow.Add((p.X, p.Y - h * q - 2, q * 0.35f));
        }
        var m = sp.At(x, y + 0.4f, z);
        glow.Add((m.X, m.Y, sp.Scale(z) * 1.1f));
        e.Stir(new Flicker(glow, light, 0.24f, 0.25f, 4));
    }

    static void Tombs(Easel e)
    {
        float U = e.U;
        var stone = new Ramp(0x0A0A18, 0x1A1830, 0x32304E, 0x565678, 0x8A8CB0, 0xCCD0EC);
        Mat? Window(Spot s)
        {
            // A broken window with the moon in it.
            float d = Lancet(s.P.X, s.P.Y, 1.7f, 0.4f, 2.8f, 4.9f);
            if (d <= 0) return null;
            if (d < 0.14f) return new Mat(stone, 0.6f);
            float x = s.P.X, y = s.P.Y, mx = x - 0.35f, my = y - 3.0f, r = MathF.Sqrt(mx * mx + my * my);
            bool lead = MathF.Abs(x * 1.4f - MathF.Round(x * 1.4f)) < 0.045f || MathF.Abs(y * 1.1f - MathF.Round(y * 1.1f)) < 0.035f;
            if (lead && N.V(x * 1.7f, y * 1.7f, 4) > 0.42f) return new Mat(Build.Iron, 0.1f, 1);
            if (r < 0.72f) return new Mat(new Ramp(0xB0A8F0, 0xE8E4FF, 0xFFFFFF), 0.8f - r * 0.4f + (N.F(x * 3, y * 3, 3, 3) - 0.5f) * 0.5f, 1);
            return new Mat(new Ramp(0x1C1850, 0x4A3E9C, 0x9C8CE8, 0xE0D8FF), 0.72f - r * 0.24f + (N.F(x * 0.8f, y * 2.2f, 9, 3) - 0.5f) * 0.4f, 1);
        }
        var room = e.Sheet(0.2f);
        var sp = Hall(e, stone, stone, null, Window, 0.12f, 0);
        // Tombs down both sides, a stone sleeper on each.
        for (int i = 0; i < 3; i++)
            foreach (int k in new[] { -1, 1 })
            {
                float z = 4.6f + i * 2.5f, x = k * 2.3f;
                sp.Box(x - 0.55f, -1.75f, z, x + 0.55f, -0.95f, z + 1.7f, Stuff.Stones(stone, 0.4f, 0.55f, 40 + i, 0.1f, 0.1f, 1));
                sp.Box(x - 0.66f, -0.95f, z - 0.1f, x + 0.66f, -0.8f, z + 1.8f, Stuff.Plain(stone, 0.2f));
                sp.Box(x - 0.24f, -0.8f, z + 0.1f, x + 0.24f, -0.52f, z + 1.5f, Stuff.Plain(stone, 0.16f));
            }
        sp.Lamp(0.35f, 2.6f, 11, 11, 0.8f, 0xB0A0FF, false);
        foreach (int k in new[] { -1, 1 }) { sp.Lamp(k * 1.5f, 0.6f, 3.6f, 5, 0.6f, 0x50E0E8, false); }
        sp.Paint(room);
        Brush.Glow(room, e.X(0.53f), e.Y(0.24f), 190 * U, 170 * U, 0xB0A0FF, 0.45f);
        Brush.Rays(room, e.X(0.53f), e.Y(0.2f), 0.4f, 2.7f, 360 * U, 0xC8BCFF, 0.36f, 5, 4);
        foreach (int k in new[] { -1, 1 }) Torch(e, sp, room, k * 2.05f, 0.8f, 3.65f, new uint[] { 0x1A5A8A, 0x30B8D0, 0x9CF4F0, 0xF0FFFF }, 0x40D8E8);
        Brush.Haze(room, e.Y(0.62f), e.H, 0x5A5AA0, 0.4f, 4);
        e.Stir(new MistBanks(e, 12, e.Y(0.72f), e.Y(1), 0x9C98E0, 0.2f, 7, 40 * U));
        e.Stir(new Fireflies(e, 9, e.X(0.05f), e.Y(0.2f), e.X(0.95f), e.Y(0.8f), 0xC8F8FF, 0x50D0F0, 8));
        var front = Rubble(e, stone, 0.34f, 9);
        Brush.Sink(front, e.Y(0.9f), e.H, 0x0A0A20, 0.4f);
        e.Stir(new MistBanks(e, 5, e.Y(0.93f), e.Y(1.02f), 0x9C98E0, 0.16f, -5, 34 * U));
    }

    static void Sanctum(Easel e)
    {
        float U = e.U;
        var stone = new Ramp(0x0E0A18, 0x221A34, 0x40345A, 0x6E5C86, 0xA892B4, 0xE4D4E0);
        var rune = new Ramp(0x3A1870, 0x7A3CD0, 0xC88CFF, 0xFFF0FF);
        Mat? Circle(Spot s)
        {
            // A great circle of runes on the end wall, alight.
            float x = s.P.X, y = s.P.Y - 2.2f, r = MathF.Sqrt(x * x + y * y), a = MathF.Atan2(y, x);
            bool ring = MathF.Abs(r - 2.05f) < 0.07f || MathF.Abs(r - 1.55f) < 0.05f || MathF.Abs(r - 0.6f) < 0.05f;
            float q = (a / MathF.Tau + 1) * 18;
            int c = (int)q;
            float u = (q - c) * 5, v = (r - 1.62f) / 0.36f * 5;
            bool letter = r is > 1.62f and < 1.98f && u < 4 && N.H((int)u + c * 7, (int)v, 5) < 0.5f;
            bool star = false;
            for (int i = 0; i < 5 && !star; i++)
            {
                float t0 = i * 2 * MathF.Tau / 5 + 1.57f, t1 = (i + 1) * 2 * MathF.Tau / 5 + 1.57f;
                V2 p0 = V(MathF.Cos(t0), MathF.Sin(t0)) * 1.52f, d = V(MathF.Cos(t1), MathF.Sin(t1)) * 1.52f - p0;
                float k = Math.Clamp(V2.Dot(V(x, y) - p0, d) / d.LengthSquared(), 0, 1);
                star = V2.Distance(V(x, y), p0 + d * k) < 0.045f;
            }
            if (ring || letter || star) return new Mat(rune, 0.86f, 1);
            return r < 2.05f ? new Mat(new Ramp(0x1C0E3C, 0x3E2478, 0x7A4CC0), 0.34f + 0.3f * (1 - r / 2) + (N.F(x * 2, y * 2, 3, 3) - 0.5f) * 0.3f, 1) : null;
        }
        var room = e.Sheet(0.2f);
        var sp = Hall(e, stone, stone, s => MathF.Abs(s.P.X) < 1 ? new Mat(new Ramp(0x140A30, 0x34206A, 0x6A48A8, 0xB08CE0), 0.2f + (MathF.Abs(s.P.X) is > 0.8f and < 0.88f ? 0.4f : 0)) : null, Circle, 0.10f, 0);
        var covers = new[] { new Ramp(0x2A0C18, 0x6A2030, 0xA84848), new Ramp(0x0E2030, 0x24506A, 0x5C94A8), new Ramp(0x2C200C, 0x7A5A20, 0xC8A050), new Ramp(0x14280E, 0x3C5C28, 0x88A058), new Ramp(0x201030, 0x503078, 0x9470B8) };
        foreach (int k in new[] { -1, 1 }) sp.Box(k * 4.25f - 0.35f, -1.75f, 2, k * 4.25f + 0.35f, 4.4f, 12, Stuff.Books(Build.Timber.Through(0x3A2050, 0.3f), covers, 0.56f, 7 + k, 0.02f));
        sp.Lamp(0, 2.2f, 10.4f, 11, 0.95f, 0xB070FF, false);
        foreach (int k in new[] { -1, 1 }) { sp.Lamp(k * 1.8f, -0.5f, 3.6f, 5.5f, 0.8f, 0xFFB050, false); sp.Lamp(k * 3.2f, 0.6f, 6.5f, 5, 0.6f, 0xFFB050, false); }
        sp.Paint(room);
        var at = sp.At(0, 2.2f, 12.4f);
        Brush.Glow(room, at.X, at.Y, 180 * U, 180 * U, 0xA060FF, 0.5f);
        foreach (int k in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Candles(e, sp, room, k * 1.8f, -1.75f, 3.4f + i * 2.4f, 6, 0xFFB850);
        // Open books that float in the air, pages turning.
        foreach (var (x, y, r, tilt) in new[] { (0.13f, 0.30f, 13f, 0.2f), (0.86f, 0.22f, 15f, -0.24f), (0.22f, 0.12f, 9f, -0.16f), (0.80f, 0.44f, 9f, 0.24f) })
            for (int xx = (int)(-r * U); xx <= r * U; xx++)
                for (int yy = (int)(-r * 0.6f * U); yy <= r * 0.8f * U; yy++)
                {
                    float u = xx / (r * U), v = yy / (r * U) - u * tilt, fold = -0.24f * MathF.Sin(MathF.Abs(u) * 2.6f);
                    if (v < fold - 0.22f || v > fold + 0.36f) continue;
                    room.Set((int)e.X(x) + xx, (int)e.Y(y) + yy, v > fold + 0.27f ? covers[4][0.7f] : new Ramp(0x6A4A78, 0xC8A8C8, 0xFFF4E4)[0.86f - (1 - MathF.Abs(u)) * 0.24f - (u > 0 ? 0.16f : 0) - (((int)(v * 30) & 1) == 0 && MathF.Abs(u) is > 0.16f and < 0.86f ? 0.24f : 0)]);
                }
        e.Stir(new Flicker(new[] { (at.X, at.Y, 60 * U), (at.X, at.Y, 130 * U) }, 0xA060FF, 0.24f, 0.2f, 2));
        e.Stir(new Fireflies(e, 22, e.X(0.02f), e.Y(0.05f), e.X(0.98f), e.Y(0.9f), 0xF4D8FF, 0xA860FF, 7));
        var front = e.Sheet(1);
        var gem = new Ramp(0x2A1050, 0x6A34B8, 0xB880FF, 0xF8E8FF);
        foreach (var (x, size) in new[] { (0.02f, 44f), (0.12f, 28f), (0.99f, 46f), (0.89f, 30f) }) Props.Cluster(front, e.X(x), e.H + 4 * U, size * U, -1.57f, gem, V(x < 0.5f ? 0.7f : -0.7f, -0.5f), e.Rng, 6, 0.4f);
    }

    static void Clockworks(Easel e)
    {
        float U = e.U;
        var wood = new Ramp(0x120A08, 0x2C1A12, 0x54341E, 0x865A30, 0xC08C4C, 0xF4CC88);
        var brass = new Ramp(0x2A1608, 0x6A4214, 0xAE7A28, 0xE4B44C, 0xFFE898, 0xFFFBE0);
        var room = e.Sheet(0.2f);
        Mat? Face(Spot s)
        {
            // The back of a great clock's face, the evening behind it.
            float x = s.P.X, y = s.P.Y - 2.1f, r = MathF.Sqrt(x * x + y * y);
            if (r > 2.5f) return null;
            if (r > 2.2f) return new Mat(brass, 0.36f + (MathF.Abs(MathF.Sin(MathF.Atan2(y, x) * 12)) > 0.94f ? 0.3f : 0));
            float a = MathF.Atan2(y, x), q = a / MathF.Tau * 12;
            bool mark = r is > 1.7f and < 2.05f && MathF.Abs(q - MathF.Round(q)) < 0.12f;
            bool hand = MathF.Abs(x * 0.9f + y * 0.42f) < 0.07f && -x * 0.42f + y * 0.9f is > -0.3f and < 1.6f || MathF.Abs(x * 0.5f - y * 0.86f) < 0.09f && x * 0.86f + y * 0.5f is > -0.3f and < 1.1f || r < 0.2f;
            if (mark || hand || MathF.Abs(r - 1.62f) < 0.03f) return new Mat(wood, 0.04f, 1);
            return new Mat(new Ramp(0xC8641C, 0xF0A038, 0xFFD878, 0xFFF8D8), 0.86f - r * 0.24f + (N.F(x, y, 3, 3) - 0.5f) * 0.16f, 1);
        }
        var sp = Hall(e, wood, wood, null, Face, 0.12f, 0, false, 0.34f, round: false);
        sp.Lamp(0, 2.1f, 10.6f, 12, 1.0f, 0xFFB850, false);
        foreach (int k in new[] { -1, 1 }) { sp.Lamp(k * 1.7f, 1.6f, 4, 5.5f, 0.62f, 0xFFB050, false); sp.Box(k * 2.55f - 0.2f, 3.4f, 2, k * 2.55f + 0.2f, 3.8f, 12, Stuff.Boards(wood, 0.2f, true, 5)); }
        for (int i = 0; i < 5; i++) sp.Box(-4.2f, 3.8f, 3.4f + i * 2.1f, 4.2f, 4.15f, 3.75f + i * 2.1f, Stuff.Boards(wood, 0.2f, true, 9 + i));
        sp.Paint(room);
        var at = sp.At(0, 2.1f, 12.4f);
        Brush.Glow(room, at.X, at.Y, 210 * U, 200 * U, 0xFFC860, 0.5f);
        Brush.Rays(room, at.X, at.Y, -3.2f, 3.2f, 300 * U, 0xFFDC90, 0.3f, 5, 4);
        // Wheels upon wheels at both sides, turning into each other.
        void Wheel(float x, float y, float r, int teeth, bool back, float tone, float speed)
        {
            int n = (int)(r * U) + 2, size = n * 2 + 1;
            var frames = Enumerable.Range(0, 8).Select(i =>
            {
                var t = new Sheet(size, size, 0);
                Props.Gear(t, n, n, r * U, teeth, brass, V(x < 0.5f ? 0.8f : -0.8f, -0.2f), (back ? 1 : -1) * i / 8f, tone, 4 + teeth % 3);
                return e.Colour(t);
            }).ToArray();
            e.Stir(new Frames(e.X(x) - n, e.Y(y) - n, size, size, frames, speed));
        }
        Wheel(0.04f, 0.26f, 46, 18, false, 0.30f, 5); Wheel(0.26f, 0.10f, 26, 10, true, 0.36f, 9);
        Wheel(0.97f, 0.40f, 50, 20, true, 0.30f, 5); Wheel(0.80f, 0.15f, 30, 12, false, 0.38f, 8);
        Wheel(0.13f, 0.56f, 30, 12, true, 0.42f, 8); Wheel(0.88f, 0.70f, 26, 10, false, 0.42f, 9);
        e.Stir(new Smoke(e, e.X(0.06f), e.Y(0.98f), 0xF0DCB8, 90, 20, 3, 16, 0.3f, 10));
        e.Stir(new Smoke(e, e.X(0.95f), e.Y(0.98f), 0xF0DCB8, 90, -20, 3, 16, 0.3f, 10));
        e.Stir(new Motes(e, 26, e.X(0.1f), e.Y(0.05f), e.X(0.9f), e.Y(0.9f), (_, _) => 0.9f, 0xFFE8A0));
        var front = e.Sheet(1);
        Props.Gear(front, e.X(-0.02f), e.H + 10 * U, 54 * U, 18, brass, V(0.8f, -0.4f), 0.2f, 0.30f, 6);
        Props.Gear(front, e.X(1.02f), e.H + 14 * U, 60 * U, 20, brass, V(-0.8f, -0.4f), 0.6f, 0.30f, 6);
        Props.Gear(front, e.X(0.20f), e.H + 12 * U, 26 * U, 10, brass, V(0.8f, -0.4f), 0.1f, 0.38f, 4);
        Props.Gear(front, e.X(0.80f), e.H + 14 * U, 26 * U, 10, brass, V(-0.8f, -0.4f), 0.5f, 0.38f, 4);
    }
}
