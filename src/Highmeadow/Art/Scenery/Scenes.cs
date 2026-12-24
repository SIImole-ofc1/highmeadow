using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// One of the big pictures of the valley: its name, how it's painted, the seasons it could be, the weather in it (if it's
/// a picture of the weather), the colour of its light, and what there is to hear in it.
/// </summary>
public sealed record Scene(string Name, Action<Easel> Paint, uint Light, Season[] Seasons, Weather? Of = null, params (string Loop, float Volume)[] Sounds)
{
    /// <summary>What the light is like in it, for things that are put in front of it.</summary>
    public Daylight Time { get; init; } = Daylight.Day;
    /// <summary>It's under a roof: no bough reaches into it, but there may be a beam.</summary>
    public bool Inside { get; init; }
    /// <summary>What there is to see in it lies on the left, where the title's menu hangs: behind the menu it's put up the other way round.</summary>
    public bool Turned { get; init; }
}

/// <summary>
/// The valley's big pictures, for the loading screen, the morning page and the installer: wide skies, strong
/// light, something dark in front, and the player's own farmer somewhere in them, small. Every one of them moves
/// a little: rain, lamps, sails, fireflies.
/// </summary>
public static partial class Scenery
{
    const Season Sp = Season.Spring, Su = Season.Summer, Fa = Season.Fall, Wi = Season.Winter;

    public static readonly IReadOnlyList<Scene> All = new Scene[]
    {
        new("Harvest at the old mill", Harvest, 0xFFF0D8, new[] { Su, Fa }, null, ("leaves", 0.10f)) { Time = Daylight.Evening },
        new("Homeward in the rain", Homeward, 0xB4C4CC, new[] { Sp, Su, Fa }, Weather.Rain, ("rain", 0.42f), ("wind", 0.10f)) { Time = Daylight.Night },
        new("Tea on the porch", Porch, 0xE4C4CC, new[] { Sp, Su, Fa }, null, ("crickets", 0.16f)) { Time = Daylight.Evening, Inside = true, Turned = true },
        new("Night at Dorran's forge", Forge, 0xF0CCA4, new[] { Sp, Su, Fa, Wi }, null, ("candles", 0.8f)) { Time = Daylight.Night, Inside = true },
        new("The hall of books", Books, 0xBCD0C0, new[] { Sp, Su, Fa, Wi }, null, ("candles", 0.3f)) { Inside = true },
        new("Market morning", Market, 0xFFFDF4, new[] { Sp, Su, Fa }, null, ("leaves", 0.06f)) { Turned = true },
        new("First snow at the bakery", Bakery, 0xC4CCEC, new[] { Wi }, Weather.Snow, ("wind", 0.12f)) { Time = Daylight.Night },
        new("The castle over the falls", Castle, 0xE4C0BC, new[] { Sp, Su, Fa }, null, ("water", 0.42f), ("wind", 0.10f)) { Time = Daylight.Evening },
        new("Early bite", Lake, 0xFFECE4, new[] { Sp, Su, Fa }, null, ("water", 0.22f)) { Time = Daylight.Dawn },
        new("The witch's marsh", Marsh, 0xA8D8C4, new[] { Su, Fa }, null, ("crickets", 0.18f), ("water", 0.08f)) { Time = Daylight.Night },
        new("The merchant's fire", Camp, 0xB4BCE0, new[] { Sp, Su, Fa }, null, ("crickets", 0.16f), ("candles", 0.7f)) { Time = Daylight.Night, Turned = true },
        new("Orchard in blossom", Orchard, 0xFFFFF8, new[] { Sp }, null, ("leaves", 0.12f)),
        new("The door under the roots", Door, 0xB0E0C8, new[] { Sp, Su, Fa }, null, ("leaves", 0.10f), ("cryptair", 0.05f)),
        new("Above the clouds", Pass, 0xFFE8DC, new[] { Sp, Fa, Wi }, null, ("wind", 0.28f)) { Time = Daylight.Dawn },
        new("Before the storm", Storm, 0xE0D8B8, new[] { Su, Fa }, Weather.Rain, ("wind", 0.24f), ("leaves", 0.10f)),
        new("Rain on the shop window", SeedShop, 0xF4D8B0, new[] { Sp, Su, Fa }, Weather.Rain, ("roofrain", 0.42f), ("candles", 0.2f)) { Time = Daylight.Evening, Inside = true },
        new("Northern lights", Aurora, 0xA8E0CC, new[] { Wi }, null, ("wind", 0.16f)) { Time = Daylight.Night },
        new("The lighthouse", Lighthouse, 0xE8B8B8, new[] { Sp, Su, Fa, Wi }, null, ("water", 0.40f), ("wind", 0.18f)) { Time = Daylight.Evening },
        new("Lavender evening", Lavender, 0xFFE4D4, new[] { Su }, null, ("crickets", 0.14f), ("leaves", 0.06f)) { Time = Daylight.Evening },
        new("The bridge in the gorge", Gorge, 0xFFF0DC, new[] { Fa }, null, ("water", 0.30f), ("leaves", 0.12f)),
        new("Summer under glass", Glasshouse, 0xF4F8E8, new[] { Wi }, null, ("water", 0.05f), ("candles", 0.2f)) { Inside = true },
        new("The night of the lanterns", LanternNight, 0xE4BCB0, new[] { Su, Fa }, null, ("water", 0.16f), ("crickets", 0.12f)) { Time = Daylight.Night },
        new("Where the dragon sleeps", Dragon, 0xC4DCC0, new[] { Sp, Su, Fa, Wi }, null, ("cryptair", 0.10f), ("water", 0.06f)) { Time = Daylight.Night, Inside = true, Turned = true },
        new("Balloons over the valley", Balloons, 0xFFFAEC, new[] { Sp, Su, Fa }, null, ("leaves", 0.08f)),
    };

    /// <summary>
    /// The picture to show next: one that could be this season, in this weather if it's a picture of the weather, and
    /// of those the one not seen for longest (seen lists the last ones, the latest at the end). Any time suits when the
    /// season isn't known.
    /// </summary>
    public static int Choose(Season? season, Weather? weather, IReadOnlyList<int> seen, Random rng)
    {
        int best = 0;
        double most = double.MinValue;
        for (int i = 0; i < All.Count; i++)
        {
            var s = All[i];
            if (season is { } now && !s.Seasons.Contains(now)) continue;
            // A wet picture on a dry morning looks wrong.
            if (weather != null && s.Of != null && s.Of != weather) continue;
            int last = -1;
            for (int k = seen.Count - 1; k >= 0 && last < 0; k--) if (seen[k] == i) last = k;
            double ago = last < 0 ? All.Count : seen.Count - 1 - last;
            double score = ago + rng.NextDouble() * 1.5 + (weather != null && s.Of == weather ? 6 : 0) + (season != null && s.Seasons.Length == 1 ? 3 : 0);
            if (ago < 3) score -= 20;
            if (score > most) (best, most) = (i, score);
        }
        return best;
    }

    /// <summary>The number of a picture among <see cref="Every"/>, by its name or a part of it.</summary>
    public static int Find(string name)
    {
        var every = Every.ToList();
        int i = every.FindIndex(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return Math.Max(0, i >= 0 ? i : every.FindIndex(s => s.Name.Contains(name, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Paints a scene for a screen this big (in the game's own pixels). Safe on any thread.</summary>
    public static Picture Paint(int which, int viewW, int viewH, Appearance look, int seed = 7, Appearance? friend = null)
    {
        var scene = Every[(which % Every.Count + Every.Count) % Every.Count];
        var e = new Easel(viewW, viewH, seed, look, friend);
        scene.Paint(e);
        return Picture.Finish(scene.Name, e);
    }

    static V2 V(float x, float y) => new(x, y);

    // ───────────────────────── Harvest at the old mill ─────────────────────────

    static void Harvest(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.48f);
        var sun = V(e.X(0.93f), e.Y(0.40f));
        var toSun = V(0.8f, -0.45f);

        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x4E5E9C, 0x7C74AC, 0xB889AE, 0xEE9E94, 0xFBB884, 0xFFD694, 0xFFEAB4), 11, 0.07f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0xE8B08A));
        Brush.Glow(sky, sun.X, sun.Y, 300 * U, 170 * U, 0xFFD890, 0.6f);

        var clouds = e.Sheet(0.05f);
        clouds.Drift = 0.5f;
        var cl = new Ramp(0x8A7CA6, 0xA986A6, 0xD0949C, 0xEFA892, 0xFCC898, 0xFFE8B4, 0xFFF8DC);
        Brush.Cumulus(clouds, e.X(0.64f), e.X(1.12f), hz - 24 * U, e.Y(0.17f), cl, new V3(0.75f, -0.5f, 0.35f), 23, 19 * U);
        Brush.Cumulus(clouds, e.X(0.02f), e.X(0.66f), hz - 26 * U, e.Y(0.02f), cl, new V3(0.75f, -0.5f, 0.35f), 5, 26 * U);
        Brush.Cumulus(clouds, e.X(-0.2f), e.X(0.2f), hz - 20 * U, e.Y(0.23f), cl, new V3(0.75f, -0.5f, 0.35f), 31, 15 * U);

        // The valley: hills far off, fields, the river and the village.
        var far = e.Sheet(0.12f);
        var ridge = Brush.Ridge(hz - 4 * U, 15 * U, 190 * U, 3);
        Brush.Slope(far, ridge, hz + 14 * U, new Ramp(0x8A7C9C, 0xB08A9C, 0xD8A092), (x, y) => 0.35f + (N.V(x / 40f, y / 9f, 4) - 0.5f) * 0.5f, rng, 3, 6, 0.16f);
        float Sun(float x, float y) => Math.Clamp(0.32f + 0.9f * N.Smooth(0.4f, 0.62f, N.F(x / (150f * U), y / (26f * U), 77, 3)) + (x / W - 0.6f) * 0.3f, 0, 1);
        float vb = e.Y(0.86f);
        Brush.Fields(far, hz, vb, e.X(0.55f), 26 * U, new[]
        {
            new Ramp(0x5A4A3E, 0xA87A44, 0xE8AC52, 0xFFDC84), new Ramp(0x3C4A3C, 0x6A7A42, 0xA8A84C, 0xE4D06A), new Ramp(0x5C4640, 0x9C6A4C, 0xD8945C, 0xF8C484), new Ramp(0x46503A, 0x7C8240, 0xBCB050, 0xF0DC78),
        }, new Ramp(0x2C3438, 0x46503C, 0x6E7440, 0xA89A4C), Sun, 9, 62 * U, 0xE0A296, 0.86f);
        // The river comes round the foot of the hill.
        V2 River(float t) => V(e.X(0.10f + 0.34f * t + 0.07f * MathF.Sin(t * 7)), hz + (vb - hz) * (0.09f + 0.62f * t * t + 0.05f * t));
        var glints = new List<(float, float)>();
        for (float t = 0; t < 1; t += 0.0016f)
        {
            var p = River(t);
            float half = (1.6f + 17 * t * t) * U * 1.5f;
            for (int x = (int)(p.X - half); x <= p.X + half; x++)
            {
                float u = (x - p.X) / half;
                far.Set(x, (int)p.Y, MathF.Abs(u) > 0.9f ? Tone.Rgb(0x6A6048) : new Ramp(0xC08A8C, 0xF0AE92, 0xFFDCA4, 0xFFF4D0)[0.45f + 0.4f * N.V(x / 9f, p.Y / 1.4f, 5) + u * 0.12f]);
                if (rng.NextDouble() < 0.012) glints.Add((x, (int)p.Y));
            }
        }
        // Trees along the river and the hedges, small ones first.
        var wood = new Ramp(0x2A3038, 0x3E4638, 0x646A3A, 0xA0924A, 0xDCC066);
        foreach (var (tx, ty) in Enumerable.Range(0, 210).Select(_ => ((float)rng.NextDouble() * W, hz + MathF.Pow((float)rng.NextDouble(), 1.4f) * (vb - hz) * 0.8f)).OrderBy(p => p.Item2))
        {
            float d = (ty - hz) / (vb - hz);
            if (Enumerable.Range(0, 24).Any(i => { var r = River(i / 24f); return MathF.Abs(r.Y - ty) < 7 * U && MathF.Abs(r.X - tx) < 9 * U; })) continue;
            Brush.FarTree(far, tx, ty, (2.2f + 11 * d) * U, wood.Through(0xD89C90, 0.55f * MathF.Exp(-d * 4)), toSun, rng);
        }
        // The village by the river, its church in the middle.
        var home = V(e.X(0.33f), hz + (vb - hz) * 0.27f);
        foreach (var (hx, hy) in Enumerable.Range(0, 30).Select(_ => (home.X + (float)(rng.NextDouble() + rng.NextDouble() - 1) * 74 * U, home.Y + (float)(rng.NextDouble() - 0.5) * 20 * U)).OrderBy(p => p.Item2))
            Build.Cottage(far, hx, hy, (7 + (hy - home.Y) / U * 0.14f + 3 * (float)rng.NextDouble()) * U, Build.Plaster.Through(0xE0A090, 0.25f), Build.Tiles.Through(0xB07880, 0.28f), 1, 0.5f, rng.NextDouble() < 0.5, rng);
        var spire = new Ramp(0x3C3C50, 0x6E6478, 0xB08C8C);
        for (int y = 0; y < 26 * U; y++) for (int x = 0; x <= 5 * U * Math.Min(1, y / (13 * U)); x++) far.Set((int)(home.X + x - 2.5f * U * Math.Min(1, y / (13 * U))), (int)(home.Y - 32 * U + y), (y < 13 * U ? spire : Build.Plaster)[0.4f + x * 0.08f]);
        Brush.Haze(far, hz - 6 * U, hz + 60 * U, 0xF0AC90, 0.42f, 8);
        Brush.Lamp(far, sun.X, hz + 20 * U, 330 * U, 120 * U, 0xFFC070, 0.16f);
        e.Stir(new Glitter(e, glints.Take(46), 0xFFF8E0, 1, 1, 3));
        e.Stir(new Smoke(e, home.X - 12 * U, home.Y - 9 * U, 0xE8C4B8, 34, 26, 1, 5, 0.3f));
        e.Stir(new Birds(e, 7, e.X(0.46f), e.Y(0.30f), 90 * U, 0x5A4658));

        // The hill with the mill on it.
        var hill = e.Sheet(0.4f);
        float Crest(float x) => e.Y(0.80f) - e.Y(0.24f) * N.Smooth(0.28f, 0.86f, x / W) + MathF.Sin(x / (60 * U)) * 2 * U + (N.V(x / (24 * U), 1, 6) - 0.5f) * 5 * U;
        var gold = new Ramp(0x3A2420, 0x7A4A28, 0xC07C34, 0xEAAC48, 0xFFD676, 0xFFF2B4);
        float Lit(float x, float y) => 0.46f + 0.34f * (x / W) + (N.F(x / (50 * U), y / (12 * U), 14, 3) - 0.5f) * 0.6f - (y - Crest(x)) / H * 0.5f;
        Brush.Slope(hill, Crest, H, gold, Lit, rng, 3, 8, 0.24f);
        for (int i = 0; i < 9; i++)
        {
            float tx = e.X(0.80f + 0.24f * i / 9f + 0.02f * (float)rng.NextDouble());
            Brush.Crown(hill, tx, Crest(tx) - 17 * U, (15 + 9 * (float)rng.NextDouble()) * U, (17 + 10 * (float)rng.NextDouble()) * U, new Ramp(0x1C2024, 0x343A26, 0x5E5E2A, 0x9C8436, 0xE0B450, 0xFFE08A), toSun, rng, 0.2f, 0.04f, 0.95f);
        }
        var mill = V(e.X(0.735f), Crest(e.X(0.735f)) + 5 * U);
        var hub = Build.Mill(hill, mill.X, mill.Y, 128 * U, 0.5f, 1, 21, new Ramp(0x4A3C48, 0x8A6A6A, 0xD09C78, 0xF8D09A, 0xFFF4D0));
        Build.Cottage(hill, mill.X - 78 * U, mill.Y + 5 * U, 40 * U, Build.Plaster.Through(0xC07860, 0.18f), new Ramp(0x3A2018, 0x7A4826, 0xB87C38, 0xE8B45C, 0xFFE09A), 1, 0.5f, true, rng);
        Build.Fence(hill, V(mill.X - 100 * U, mill.Y + 10 * U), V(mill.X + 62 * U, mill.Y - 3 * U), 12 * U, 12 * U, 14, 0.42f, 8);
        Brush.Wheat(hill, x => Crest(x) + 4 * U, H, 5 * U, 15 * U, gold, (x, y) => Lit(x, y) + 0.06f, rng, 0.35f, 0.75f);
        e.Stir(Build.Sails(hub.X, hub.Y, 72 * U, Build.Timber.Through(0x7A4A3A, 0.2f), new Ramp(0x6A5458, 0xB08A80, 0xF0CCA0, 0xFFF2D4), 0.58f));

        // The path between the corn, and the farmer on the way home.
        var near = e.Sheet(0.75f);
        float Path(float y) => e.X(0.60f) + MathF.Sin((y / H - 0.7f) * 8) * 34 * U - (y - e.Y(0.8f)) * 0.35f;
        float Wide(float y) => (5 + (y - e.Y(0.76f)) * 0.34f) * 1;
        float Top(float x) => Math.Max(Crest(x) + 40 * U, e.Y(0.775f)) + (N.V(x / (30 * U), 4, 9) - 0.5f) * 9 * U;
        bool OnPath(float x, float y) => MathF.Abs(x - Path(y)) < Wide(y);
        Brush.Slope(near, Top, H, new Ramp(0x2A1A1C, 0x5C3A28, 0xA06C3A, 0xDCA058, 0xFFD488), (x, y) => 0.5f + (x / W - 0.6f) * 0.5f + (N.F(x / 20f, y / 5f, 30, 3) - 0.5f) * 0.5f, rng, 3, 9, 0.22f);
        Brush.Wheat(near, x => Top(x) - 3 * U, H + 20 * U, 15 * U, 40 * U, gold, (x, y) => 0.72f - (y - e.Y(0.78f)) / H * 1.5f + (x / W - 0.55f) * 0.32f + (N.F(x / (40 * U), y / (12 * U), 12, 3) - 0.5f) * 0.5f, rng, 0.4f, 0.9f, (x, y) => !OnPath(x, y - 5 * U));
        var at = V(Path(e.Y(0.865f)), e.Y(0.865f));
        for (int x = -16; x < 34; x++) for (int y = 0; y < 3; y++) near.Tint((int)(at.X - x * U), (int)(at.Y + y - 1), Tone.Rgb(0x3A2024), 0.5f * (1 - MathF.Abs(x - 6) / 30f));
        new Figure(near, e.Look, at.X, at.Y, U * 1.16f, V(1, -0.35f), 0.47f, 0x7A3A30, 0.16f, left: true).Walk(0.7f, cloak: false, staff: true);
        if (e.Friend is { } friend)
        {
            float fx = at.X - 40 * U, fy = at.Y + 2 * U;
            for (int x = -16; x < 34; x++) for (int y = 0; y < 3; y++) near.Tint((int)(fx - x * U), (int)(fy + y - 1), Tone.Rgb(0x3A2024), 0.5f * (1 - MathF.Abs(x - 6) / 30f));
            new Figure(near, friend, fx, fy, U * 1.16f, V(1, -0.35f), 0.47f, 0x7A3A30, 0.16f).Side(carry: true, what: 0xD89048);
        }

        // In front, in the shade: the garden fence and its roses.
        var front = e.Sheet(1);
        var shade = new Ramp(0x120E18, 0x241C24, 0x3E3028, 0x6A4C30, 0xB07C3E, 0xF0B860);
        float Edge(float x) => e.Y(0.93f) - 34 * U * N.Smooth(0.40f, 0.0f, x / W) - 26 * U * N.Smooth(0.72f, 1.02f, x / W) + (N.V(x / (26 * U), 8, 3) - 0.5f) * 12 * U;
        Brush.Slope(front, Edge, H, shade, (x, y) => 0.12f, rng, 3, 8, 0.1f);
        Build.Fence(front, V(-8, e.Y(0.90f)), V(e.X(0.30f), e.Y(0.985f)), 92 * U, 66 * U, 6, 0.34f, 5, new Ramp(0x140E14, 0x2C2020, 0x5A3C2A, 0x9C6A3C, 0xE8AC60));
        var leaf = new Ramp(0x10141A, 0x1E2A22, 0x34442A, 0x66702E, 0xB0A040, 0xF0D070);
        for (int i = 0; i < 30; i++)
        {
            float t = i / 30f, x = e.X(-0.04f + 0.30f * t) + (float)(rng.NextDouble() - 0.5) * 16 * U;
            Brush.Clump(front, x, e.Y(0.63f + 0.20f * t + 0.24f * (float)rng.NextDouble() * (1 - t * 0.5f)), (10 + 12 * (float)rng.NextDouble()) * U, (9 + 9 * (float)rng.NextDouble()) * U, leaf, toSun, rng, 0.42f, 0, 0.92f, 0.9f, 0.5f);
        }
        var rose = new Ramp(0x4A1A30, 0x8E3648, 0xD8685E, 0xF8A084, 0xFFD8B0);
        for (int i = 0; i < 34; i++)
        {
            float t = (float)rng.NextDouble(), x = e.X(-0.03f + 0.29f * t);
            Brush.Rose(front, x + (float)(rng.NextDouble() - 0.5) * 16 * U, e.Y(0.61f + 0.21f * t + 0.27f * (float)rng.NextDouble() * (1 - t * 0.5f)), (2.6f + 2.6f * (float)rng.NextDouble()) * U, rose, toSun, rng, 0.42f + 0.3f * (float)rng.NextDouble());
        }
        Brush.Grass(front, x => Edge(x) + 2 * U, H + 26 * U, 22 * U, 46 * U, shade, (x, y) => 0.62f - (y - Edge(x)) / H * 3.2f + (x / W - 0.5f) * 0.3f, rng, 0.3f, 0.8f);
        Brush.Sink(front, e.Y(0.86f), H, 0x120C16, 0.55f);
        e.Stir(new Falling(e, 34, new uint[] { 0xFFE8A8, 0xFFD070, 0xF8A890 }, 9, 17, 7, 2, turning: true));
    }

    // ───────────────────────── Homeward in the rain ─────────────────────────

    static void Homeward(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float hz = e.Y(0.56f);
        var toSky = V(0.35f, -0.8f);

        var sky = e.Sheet(0);
        Brush.Overcast(sky, hz, new Ramp(0x141E26, 0x1E2C34, 0x2E4048, 0x485C68, 0x6E8296, 0x9CACC4, 0xCAD2E4), 17, U * 1.05f, 0.62f);
        sky.Each(0, (int)hz, W, H, (_, _) => Tone.Rgb(0x8A9AB0));
        e.Stir(new Lightning(e, e.X(0.44f), e.Y(0.26f), 190 * U, 0xC8D4FF, 2.2f));

        // Hills behind hills, each with less rain in front of it.
        var far = e.Sheet(0.1f);
        Brush.Slope(far, Brush.Ridge(hz - 6 * U, 26 * U, 170 * U, 5), H, new Ramp(0x64788A, 0x7C8EA2, 0x98A8BC), (x, y) => 0.6f - (y - hz) / H * 1.2f, rng, 4, 9, 0.12f, 0.2f);
        Brush.Slope(far, Brush.Ridge(hz + 16 * U, 30 * U, 130 * U, 8), H, new Ramp(0x44586A, 0x586E80, 0x74889A), (x, y) => 0.7f - (y - hz) / H * 1.4f + (N.F(x / 22f, y / 7f, 2, 3) - 0.5f) * 0.4f, rng, 3, 8, 0.18f, 0.2f);
        for (int i = 0; i < 70; i++)
        {
            float x = (float)rng.NextDouble() * W, y = hz + (16 + 34 * (float)rng.NextDouble()) * U;
            Brush.FarTree(far, x, y, (5 + 5 * (float)rng.NextDouble()) * U, new Ramp(0x3A4C5C, 0x4C6070, 0x687E8C), toSky, rng);
        }
        Brush.Haze(far, hz - 10 * U, hz + 90 * U, 0x9CACC0, 0.55f, 4);

        // The hill with the farm on it.
        var hill = e.Sheet(0.3f);
        float Crest(float x)
        {
            float u = x / W;
            return e.Y(0.74f) - e.Y(0.265f) * N.Smooth(0.30f, 0.66f, u) + e.Y(0.10f) * N.Smooth(0.86f, 1.06f, u) + (N.V(x / (26 * U), 2, 3) - 0.5f) * 7 * U;
        }
        var green = new Ramp(0x0E1A1A, 0x1A2C26, 0x2C4230, 0x46603C, 0x6E8650, 0xA0AE78);
        float Moss(float x, float y) => 0.42f + (N.F(x / (44 * U), y / (17 * U), 41, 4) - 0.5f) * 0.9f + N.Smooth(0.44f, 0.72f, x / W) * 0.1f - (y - Crest(x)) / H * 0.55f;
        Brush.Slope(hill, Crest, H, green, Moss, rng, 2, 7, 0.26f, 0.25f);
        // Firs behind the cabin.
        var fir = new Ramp(0x0A1416, 0x12221F, 0x1E342C, 0x30493A, 0x50684C);
        foreach (var (fx, fh) in new[] { (0.605f, 92f), (0.64f, 124f), (0.675f, 104f), (0.86f, 134f), (0.90f, 108f), (0.935f, 140f), (0.97f, 116f), (1.0f, 128f) })
            Brush.Spruce(hill, e.X(fx), Crest(e.X(fx)) + 6 * U, fh * U, fir, toSky, (int)(fx * 1000));
        var farm = V(e.X(0.665f), Crest(e.X(0.74f)) + 9 * U);
        var chimney = Build.Cabin(hill, farm.X, farm.Y, U * 0.98f, 0.30f, -1, 12, true, new Ramp(0x120E14, 0x2A2026, 0x4A3230, 0x70483C, 0x9C6E54));
        Build.Fence(hill, V(farm.X - 52 * U, farm.Y + 15 * U), V(farm.X - 4 * U, farm.Y + 5 * U), 15 * U, 13 * U, 6, 0.3f, 4);
        Build.Fence(hill, V(farm.X + 54 * U, farm.Y + 5 * U), V(farm.X + 170 * U, farm.Y + 30 * U), 13 * U, 17 * U, 9, 0.3f, 6);
        for (int i = 0; i < 26; i++)
        {
            float bx = e.X(0.30f + 0.72f * (float)rng.NextDouble()), by = Crest(bx) + (24 + 80 * (float)rng.NextDouble()) * U;
            if (bx > farm.X - 40 * U && bx < farm.X + 120 * U && by < farm.Y + 26 * U) continue;
            Brush.Crown(hill, bx, by, (8 + 13 * (float)rng.NextDouble()) * U, (6 + 7 * (float)rng.NextDouble()) * U, green.Through(0x142026, 0.25f), toSky, rng, 0.2f, 0.02f, 0.6f, 6);
        }

        // The road winds down from the door, full of puddles.
        (float X, float Wide) Road(float t)
        {
            float x = farm.X + 24 * U + (MathF.Sin(t * 4.1f) * 78 - 190 * t * t + 30 * t) * U;
            return (x, (5 + 74 * MathF.Pow(t, 1.5f)) * U);
        }
        var mud = new Ramp(0x12161A, 0x252A2C, 0x3C3E3C, 0x5A5A54, 0x868A8A);
        var wet = new Ramp(0x2C3C4C, 0x485C72, 0x70849E, 0xA8B8D0);
        var puddles = new List<(float, float)>();
        float y0 = farm.Y + 1 * U, y1 = H + 4;
        for (float y = y0; y < y1; y++)
        {
            float t = (y - y0) / (y1 - y0);
            var (cx, wide) = Road(t);
            for (int x = (int)(cx - wide); x <= cx + wide; x++)
            {
                float u = (x - cx) / wide, ragged = MathF.Abs(u) + (N.V(x / 5f, y / 3f, 6) - 0.5f) * 0.34f;
                if (ragged > 1) continue;
                // Two ruts, with water standing in them.
                float rut = MathF.Exp(-MathF.Pow((MathF.Abs(u) - 0.45f) * 5.4f, 2));
                float pool = N.F(x / ((14 + 30 * t) * U), y / ((3.2f + 7 * t) * U), 19, 3) + rut * 0.2f - MathF.Abs(u) * 0.08f;
                if (pool > 0.63f)
                {
                    hill.Set(x, (int)y, wet[0.2f + 0.5f * (1 - t) + (pool - 0.63f) * 2.2f + (N.V(x / 7f, y / 1.3f, 3) - 0.5f) * 0.4f]);
                    if (rng.NextDouble() < 0.05) puddles.Add((x, y));
                }
                else hill.Set(x, (int)y, mud[0.36f + (N.F(x / 6f, y / 2.4f, 7, 3) - 0.5f) * 0.9f - rut * 0.12f + (pool > 0.6f ? -0.12f : 0) + 0.12f * (1 - t)]);
            }
        }
        // Lamplight from the windows, on the grass and the wet road.
        Brush.Lamp(hill, farm.X + 22 * U, farm.Y - 2 * U, 88 * U, 36 * U, 0xFFA040, 0.62f, (x, y) => y > farm.Y - 34 * U ? 1 : 0.4f);
        Brush.Lamp(hill, farm.X + 82 * U, farm.Y + 4 * U, 84 * U, 26 * U, 0xFFA040, 0.5f);
        Brush.Haze(hill, e.Y(0.60f), e.Y(0.84f), 0x8C9CB2, 0.3f, 12, 0.8f);
        e.Stir(new Smoke(e, chimney.X, chimney.Y, 0x9AA6B4, 66, -54, 2, 12, 0.34f));
        e.Stir(new Flicker(new[] { (farm.X + 8 * U, farm.Y - 15 * U, 17 * U), (farm.X + 39 * U, farm.Y - 15 * U, 17 * U), (farm.X + 23 * U, farm.Y - 44 * U, 14 * U), (farm.X + 62 * U, farm.Y - 14 * U, 18 * U), (farm.X + 88 * U, farm.Y - 13 * U, 17 * U) }, 0xFF9A3A, 0.34f, 0.25f, 3));
        e.Stir(new Rain(e, 150, 0.42f, 0x9CB0CC, 330, 8, 0.32f));

        // The farmer, nearly home, with a lantern.
        var walk = e.Sheet(0.55f);
        float ft = 0.50f, fy = y0 + (y1 - y0) * ft;
        var (fx0, _) = Road(ft);
        if (e.Friend is { } friend) new Figure(walk, friend, fx0 + 26 * U, fy - 5 * U, U * 0.98f, V(-0.6f, 0.1f), 0.36f, 0x18242C, 0.32f, left: true).Side(carry: true, what: 0xC08A48);
        var hand = new Figure(walk, e.Look, fx0 - 8 * U, fy, U * 1.0f, V(0.5f, -0.5f), 0.36f, 0x18242C, 0.34f).Walk(1.3f, cloak: true, lantern: true);
        Brush.Lamp(hill, hand.X, fy + 2 * U, 62 * U, 26 * U, 0xFFB050, 0.95f);
        Brush.Lamp(walk, hand.X, hand.Y, 34 * U, 40 * U, 0xFFB050, 0.7f);
        e.Stir(new Flicker(new[] { (hand.X, hand.Y, 40 * U), (hand.X, hand.Y, 12 * U) }, 0xFFAA4A, 0.42f, 0.2f, 4));
        e.Stir(new Splash(e, puddles, 26, 0xD8E2F4));

        // The dark oak and the old wall that frame it.
        var front = e.Sheet(1);
        var bark = new Ramp(0x06090C, 0x0E1518, 0x1A2424, 0x2E3A34, 0x50604C);
        var leaves = new Ramp(0x070C10, 0x0D181A, 0x152624, 0x22382E, 0x3A5440, 0x64805C);
        Oak(e, front, V(e.X(0.035f), e.Y(0.98f)), 300 * U, bark, leaves, rng, toSky);
        float WallTop(float x) => e.Y(0.70f) + e.Y(0.20f) * N.Smooth(0.02f, 0.42f, x / W) + (N.V(x / (13 * U), 4, 4) - 0.5f) * 9 * U;
        Brush.DryStone(front, WallTop, x => H, 0, (int)e.X(0.40f), new Ramp(0x080C10, 0x141C20, 0x263236, 0x42504E, 0x6C7A72, 0xA2AC9E), (x, y) => 0.36f - (y - WallTop(x)) / H * 0.95f + x / W * 0.1f, V(0.3f, -0.8f), 5, 25 * U);
        for (int i = 0; i < 30; i++)
        {
            float x = e.X(0.42f * (float)rng.NextDouble());
            Brush.Clump(front, x, WallTop(x) + 1 * U, (7 + 10 * (float)rng.NextDouble()) * U, (3 + 3 * (float)rng.NextDouble()) * U, new Ramp(0x0C1614, 0x1C2E20, 0x34502C, 0x5C7A3C, 0x92A85C), toSky, rng, 0.16f, 0, 0.85f, 1, 0.5f);
        }
        float Low(float x) => e.Y(0.955f) - 26 * U * N.Smooth(0.30f, 0.0f, x / W) - 44 * U * N.Smooth(0.66f, 1.02f, x / W) + (N.V(x / (20 * U), 6, 2) - 0.5f) * 11 * U;
        var weeds = new Ramp(0x070B0E, 0x101A1A, 0x1C2E26, 0x30482F, 0x54703E, 0x8CA05C);
        Brush.Slope(front, x => Low(x) + 4 * U, H, weeds, (x, y) => 0.14f, rng, 3, 7, 0.1f);
        Brush.Grass(front, Low, H + 24 * U, 18 * U, 42 * U, weeds, (x, y) => 0.6f - (y - Low(x)) / H * 3 + (N.V(x / (50 * U), y / 30f, 5) - 0.5f) * 0.5f, rng, -0.45f, 0.85f);
        Brush.Sink(front, e.Y(0.85f), H, 0x05080C, 0.6f);
        e.Stir(new Rain(e, 90, 0.42f, 0xC4D4EC, 470, 15, 0.42f));
    }

    /// <summary>
    /// A big old tree at the edge of a picture: a leaning trunk, boughs you can follow, and leaves in clumps at their
    /// ends with the sky showing between. way 1 reaches to the right, -1 to the left; leafy 0 is a bare one.
    /// </summary>
    static void Oak(Easel e, Sheet s, V2 foot, float h, Ramp bark, Ramp leaves, Random rng, V2 light, float reach = 1, int way = 1, float leafy = 1, float moss = 0.12f, float thick = 1)
    {
        float U = e.U;
        var tufts = new List<(V2 At, float R)>();
        void Bough(V2 at, float angle, float len, float wide, int deep)
        {
            var p = at;
            int parts = Math.Max(2, (int)(len / (10 * U)));
            for (int i = 0; i < parts; i++)
            {
                angle += ((float)rng.NextDouble() - 0.5f) * 0.36f;
                var q = p + V(MathF.Cos(angle) * way, MathF.Sin(angle)) * (len / parts);
                float w = wide * (1 - 0.5f * i / parts);
                Brush.Beam(s, p, q + (q - p) * 0.3f, Math.Max(1.4f, w), bark, 0.36f, -1, rng.Next(9999));
                if (deep < 3 && i > 0 && rng.NextDouble() < 0.55)
                    Bough(q, angle + (rng.NextDouble() < 0.5 ? -1 : 1) * (0.5f + 0.5f * (float)rng.NextDouble()), len * (0.4f + 0.25f * (float)rng.NextDouble()), w * 0.55f, deep + 1);
                if (deep >= 2 && i == parts - 1 || deep >= 1 && rng.NextDouble() < 0.2) tufts.Add((q, (8 + 9 * (float)rng.NextDouble()) * U));
                p = q;
            }
            if (deep < 3) Bough(p, angle + ((float)rng.NextDouble() - 0.5f) * 0.5f, len * 0.58f, wide * 0.5f, deep + 1);
        }
        V2 T(float t) => foot + V(MathF.Sin(t * 1.9f) * 17 * U * way, -h * 0.52f * t);
        // The trunk, broad at the foot, in overlapping pieces.
        for (int k = 0; k < 14; k++) Brush.Beam(s, T(k / 14f), T((k + 1.6f) / 14f), (62 - 32 * MathF.Pow(k / 14f, 0.45f)) * (k > 10 ? 1.16f - (k - 10) * 0.2f : 1) * U * thick, bark, 0.32f, light.X * way > 0 ? -way : way, 77);
        // (The boughs start inside the trunk, so it goes over into them.)
        var top = T(0.86f);
        Bough(top, -0.5f, 128 * U * reach, 23 * U * thick, 0);
        Bough(top - V(3 * U * way, 4 * U), -1.15f, 116 * U * reach, 23 * U * thick, 0);
        Bough(top - V(6 * U * way, 2 * U), -2.2f, 100 * U, 20 * U * thick, 0);
        Bough(top + V(4 * U * way, 30 * U), -0.06f, 74 * U * reach, 10 * U * thick, 1);
        if (leafy <= 0) return;
        foreach (var (at, r) in tufts.OrderBy(t => -t.At.Y))
        {
            if (rng.NextDouble() > leafy) continue;
            // Each tuft is a few small ones, so its outline is broken and light gets through.
            for (int i = 0; i < 3; i++)
            {
                var o = V((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * r * 1.5f;
                Brush.Clump(s, at.X + o.X, at.Y + o.Y * 0.7f, r * (0.6f + 0.35f * (float)rng.NextDouble()), r * (0.36f + 0.24f * (float)rng.NextDouble()), leaves, light, rng, 0.34f, 0.04f, 0.86f, 0.7f, 0.5f);
            }
            if (rng.NextDouble() > moss) continue;
            int n = (int)((5 + 12 * rng.NextDouble()) * U);
            for (int i = 0; i < n; i++) s.Set((int)(at.X + (rng.NextDouble() < 0.2 ? 1 : 0)), (int)(at.Y + r * 0.4f + i), leaves[0.24f + 0.2f * (float)rng.NextDouble()]);
        }
    }
}
