using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// The places to travel to with whoever the farmer is going out with: eleven for each of the four, painted like the
/// valley's own pictures, but kept apart from them, so that no loading screen gives one away. Which one is when, and what's
/// said there, is in <see cref="Journeys"/>. Here are the list and what several of them have in common.
/// </summary>
public static partial class Scenery
{
    static readonly Season[] Whenever = { Sp, Su, Fa, Wi };

    public static readonly IReadOnlyList<Scene> Travels = new Scene[]
    {
        // With Marigold: what grows.
        new("Tulips and windmills", TulipMills, 0xFFFCF0, new[] { Sp }, null, ("wind", 0.12f), ("leaves", 0.08f)),
        new("The sunflower sea", SunflowerSea, 0xFFE8C8, new[] { Su }, null, ("crickets", 0.12f), ("leaves", 0.08f)) { Time = Daylight.Evening },
        new("The rose maze", RoseMaze, 0xE4C4D4, new[] { Su }, null, ("crickets", 0.16f), ("water", 0.08f)) { Time = Daylight.Evening },
        new("The lily pond", LilyPond, 0xF8FFF0, new[] { Su }, null, ("water", 0.16f), ("leaves", 0.06f)) { Time = Daylight.Dawn },
        new("Tea hills in the mist", TeaHills, 0xF4F8E8, new[] { Sp, Su }, null, ("wind", 0.10f)) { Time = Daylight.Dawn },
        new("The grape harvest", GrapeHarvest, 0xFFE8CC, new[] { Fa }, null, ("leaves", 0.12f), ("crickets", 0.06f)) { Time = Daylight.Evening },
        new("The bluebell wood", BluebellWood, 0xF0FFE8, new[] { Sp }, null, ("leaves", 0.14f)),
        new("Poppies above the sea", PoppyCliffs, 0xFFFCF4, new[] { Su }, null, ("water", 0.30f), ("wind", 0.16f)),
        new("The palace garden", PalaceGarden, 0xFFFFF4, new[] { Sp, Su }, null, ("water", 0.26f), ("leaves", 0.04f)),
        new("The pumpkin fair", PumpkinFair, 0xF4D0B0, new[] { Fa }, null, ("leaves", 0.10f), ("candles", 0.3f)) { Time = Daylight.Evening },
        new("The desert in flower", DesertBloom, 0xFFDCC8, new[] { Sp }, null, ("wind", 0.18f)) { Time = Daylight.Evening },
        // With Hanne: what's good to eat.
        new("The fish market at dawn", FishMarket, 0xFFDCCC, new[] { Sp, Su, Fa }, null, ("water", 0.28f), ("wind", 0.08f)) { Time = Daylight.Dawn },
        new("Noodles in the rain", NoodleLane, 0xE0A8A0, new[] { Sp, Su, Fa }, null, ("rain", 0.34f), ("candles", 0.3f)) { Time = Daylight.Night },
        new("The cheese cellar", CheeseCellar, 0xF4D0A0, Whenever, null, ("candles", 0.5f), ("cryptair", 0.05f)) { Time = Daylight.Night, Inside = true },
        new("The chocolate kitchen", ChocolateKitchen, 0xFFECCC, new[] { Fa, Wi }, null, ("candles", 0.6f)) { Inside = true },
        new("Above the roofs", RoofCafe, 0xF4C0B0, new[] { Sp, Su }, null, ("crickets", 0.10f), ("wind", 0.06f)) { Time = Daylight.Evening },
        new("The spice bazaar", SpiceBazaar, 0xFFE4B8, Whenever, null, ("candles", 0.3f)) { Inside = true },
        new("The winter market", WinterMarket, 0xC0C8EC, new[] { Wi }, null, ("wind", 0.08f), ("candles", 0.4f)) { Time = Daylight.Night },
        new("The city on the water", CanalCity, 0xFFFCEC, new[] { Sp, Su }, null, ("water", 0.26f)),
        new("The great station", GreatStation, 0xFFF0D0, Whenever, null, ("wind", 0.10f)) { Inside = true },
        new("Fondue in the snow", SnowInn, 0xCCC4E8, new[] { Wi }, null, ("wind", 0.14f), ("candles", 0.5f)) { Time = Daylight.Night },
        new("Under the aqueduct", Aqueduct, 0xFFFFF0, new[] { Sp, Su }, null, ("water", 0.24f), ("leaves", 0.10f)),
        // With Ilse: the sky, mostly.
        new("The great telescope", Telescope, 0xB4BCE8, Whenever, null, ("candles", 0.3f), ("wind", 0.06f)) { Time = Daylight.Night, Inside = true },
        new("The comet", CometStones, 0xB8C0E0, new[] { Sp, Fa }, null, ("wind", 0.18f), ("crickets", 0.06f)) { Time = Daylight.Night },
        new("The blue cave", IceCave, 0xC0E8FF, new[] { Wi }, null, ("water", 0.16f), ("cryptair", 0.06f)) { Inside = true },
        new("The sun at midnight", MidnightSun, 0xFFDCC0, new[] { Su }, null, ("water", 0.20f)) { Time = Daylight.Evening },
        new("The frozen falls", FrozenFalls, 0xB4CCF0, new[] { Wi }, null, ("wind", 0.16f)) { Time = Daylight.Night },
        new("The mirror of stars", SaltMirror, 0xACB0E4, new[] { Sp, Su, Fa }, null, ("wind", 0.06f)) { Time = Daylight.Night },
        new("Eclipse over the dunes", EclipseDunes, 0xE0B8B0, new[] { Sp, Su, Fa, Wi }, null, ("wind", 0.20f)) { Time = Daylight.Night },
        new("Hot springs in the snow", HotSprings, 0xD0CCF0, new[] { Wi }, null, ("water", 0.26f), ("wind", 0.06f)) { Time = Daylight.Night },
        new("The whale", WhaleBay, 0xF8FCFF, new[] { Sp, Su }, null, ("water", 0.36f), ("wind", 0.12f)),
        new("Above the sea of clouds", CloudMonastery, 0xE4C0D8, new[] { Sp, Su, Fa }, null, ("wind", 0.24f)) { Time = Daylight.Evening },
        new("Falling stars", FallingStars, 0xB0C0E0, new[] { Su }, null, ("crickets", 0.18f)) { Time = Daylight.Night },
        // With Vesna: music, lights, and the sea.
        new("Fireworks over the harbour", HarbourFires, 0xC8B0D8, new[] { Su }, null, ("water", 0.20f)) { Time = Daylight.Night },
        new("A fire on the beach", BeachFire, 0xE8A890, new[] { Sp, Su }, null, ("water", 0.24f), ("candles", 0.6f)) { Time = Daylight.Evening },
        new("The big wheel", TheBigWheel, 0xE8B4A8, new[] { Sp, Su, Fa }, null, ("wind", 0.06f), ("candles", 0.2f)) { Time = Daylight.Night },
        new("First night at the theatre", Theatre, 0xFFD8A0, new[] { Fa, Wi }, null, ("candles", 0.3f)) { Time = Daylight.Night, Inside = true },
        new("Dolphins", Dolphins, 0xFFFFF8, new[] { Sp, Su }, null, ("water", 0.36f), ("wind", 0.16f)),
        new("The masked ball", MaskedBall, 0xFFE0B0, new[] { Wi }, null, ("candles", 0.4f)) { Time = Daylight.Night, Inside = true },
        new("The lagoon", Lagoon, 0xFFFFF4, new[] { Sp, Su, Wi }, null, ("water", 0.26f), ("leaves", 0.08f)),
        new("Midsummer dance", MidsummerDance, 0xFFE8C0, new[] { Su }, null, ("leaves", 0.08f), ("crickets", 0.08f)) { Time = Daylight.Evening },
        new("The white village", WhiteVillage, 0xFFFFF8, new[] { Sp, Su, Fa }, null, ("water", 0.16f), ("wind", 0.10f)),
        new("The river steamer", RiverSteamer, 0xF0B0A0, new[] { Sp, Su, Fa }, null, ("water", 0.26f), ("crickets", 0.12f)) { Time = Daylight.Evening },
        new("The blue grotto", BlueGrotto, 0xB8F0FF, new[] { Su, Fa }, null, ("water", 0.22f), ("cryptair", 0.05f)) { Inside = true },
    };

    static Scene[]? _every;
    /// <summary>All the pictures there are: the valley's, and after them the ones of places far off.</summary>
    public static IReadOnlyList<Scene> Every => _every ??= All.Concat(Travels).ToArray();

    // ───────────────────────── What several of them need ─────────────────────────

    static Ramp Hue(uint colour) => Ramp.Of(Highmeadow.Engine.ColorX.Hex(colour));

    /// <summary>The two of them: the farmer, and beside them, on the right, whoever is along.</summary>
    static void Two(Easel e, Sheet s, float x, float y, float k, V2 light, float tone, uint air, float airK, Action<Figure> mine, Action<Figure> hers, float gap = 28, float down = 0, bool facing = true)
    {
        foreach (float at in e.Friend == null ? new[] { x } : new[] { x, x + gap * k })
            for (int yy = (int)(-3 * k); yy <= 3 * k; yy++) for (int xx = (int)(-15 * k); xx <= 15 * k; xx++) { float d = xx * xx / (225 * k * k) + yy * yy / (9 * k * k); if (d < 1) s.Tint((int)at + xx, (int)y + yy, Tone.Rgb(0x101020), 0.36f * (1 - d * 0.7f)); }
        if (e.Friend is { } friend) hers(new Figure(s, friend, x + gap * k, y + down * k, k, light, tone, air, airK, left: facing));
        mine(new Figure(s, e.Look, x, y, k, light, tone, air, airK));
    }

    /// <summary>Dark grass with flowers in it at the foot of the picture, highest towards its sides.</summary>
    static void Verge(Easel e, Sheet front, Ramp dark, V2 light, (float To, float Rise) left, (float From, float Rise) right, float h0, float h1, int flowers, uint sink, params Ramp[] petals)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = new Random(e.Seed + 5);
        float Edge(float x) => e.Y(0.985f) - left.Rise * U * N.Smooth(left.To, -0.02f, x / W) - right.Rise * U * N.Smooth(right.From, 1.02f, x / W) + (N.V(x / (26 * U), 3, 7) - 0.5f) * 10 * U;
        Brush.Slope(front, x => Edge(x) + 5 * U, H, dark, (_, _) => 0.12f, rng, 3, 7, 0.08f);
        Brush.Grass(front, Edge, H + 24 * U, h0 * U, h1 * U, dark, (x, y) => 0.70f - (y - Edge(x)) / H * 3, rng, 0.18f, 0.7f);
        for (int i = 0; i < flowers && petals.Length > 0; i++)
        {
            float f = (float)rng.NextDouble(), x = i % 2 == 0 ? e.X(left.To * f - 0.02f) : e.X(right.From + (1.02f - right.From) * f), y = Edge(x) + 8 * U, h = (h0 + (h1 - h0) * (0.4f + 0.8f * (float)rng.NextDouble())) * U, bend = ((float)rng.NextDouble() - 0.4f) * 0.5f;
            Brush.Blade(front, x, y, h, bend, dark, 0.6f);
            Brush.Rose(front, x + bend * h * 0.62f, y - h * 0.95f, (3 + 2.4f * (float)rng.NextDouble()) * U, petals[i % petals.Length], light, rng, 0.58f);
        }
        Brush.Sink(front, e.Y(0.92f), H, sink, 0.5f);
    }

    /// <summary>Swell on the sea, the light's own road across it, and what glitters there.</summary>
    static void Road(Easel e, Sheet sea, float hz, V2 sun, Ramp road, float far, float near, uint glint, float slant = 0, float swell = 0.5f)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        sea.Over(0, (int)hz, W, H, (x, y, was) =>
        {
            float d = (y - hz) / (H - hz), wide = (far + near * d) * U, off = MathF.Abs(x - sun.X - d * slant * U) / wide;
            float wave = N.F(x / ((26 + 90 * d) * U), y / ((1.6f + 9 * d) * U), 33, 3);
            if (off < 1 && wave > 0.47f + off * 0.16f + d * 0.08f) return road[0.9f - d * 0.6f - off * 0.4f];
            return wave > 0.64f ? was + (V3.One - was) * 0.22f * swell : wave < 0.38f ? was * (1 - 0.3f * swell) : was;
        });
        var rng = new Random(e.Seed + 9);
        e.Stir(new Glitter(e, Enumerable.Range(0, 80).Select(_ => { float d = MathF.Pow((float)rng.NextDouble(), 1.4f); return (sun.X + ((float)rng.NextDouble() - 0.5f) * 2 * (far + near * d) * 0.8f * U + d * slant * U, hz + d * (H - hz) * 0.8f); }), glint, 1, 1.3f, 4));
    }

    /// <summary>People far enough off to be no more than a coat, a head and two legs.</summary>
    static void Crowd(Sheet s, float x0, float x1, Func<float, float> foot, float tall, int count, int seed, float tone = 0.4f, uint air = 0x808090, float airK = 0.1f, float dancing = 0)
    {
        var a = Tone.Rgb(air);
        for (int i = 0; i < count; i++)
        {
            float x = MathHelperLerp(x0, x1, N.H(i, 1, seed)), h = tall * (0.88f + 0.22f * N.H(i, 2, seed)), y0 = foot(x) - dancing * h * 0.12f * N.H(i, 8, seed);
            var coat = Ramp.Of(new Microsoft.Xna.Framework.Color(70 + (int)(160 * N.H(i, 3, seed)), 60 + (int)(110 * N.H(i, 4, seed)), 70 + (int)(120 * N.H(i, 5, seed))));
            var hair = new Ramp(0x140C10, 0x3A2418, 0x7C5030)[0.2f + 0.7f * N.H(i, 6, seed)];
            bool skirt = N.H(i, 7, seed) < 0.5f;
            for (int y = 0; y < h; y++)
            {
                float q = y / h, half = (q < 0.42f ? skirt ? 0.20f - q * 0.18f : 0.10f : q < 0.78f ? 0.125f : 0.085f) * h;
                for (int xx = (int)-half; xx <= half; xx++)
                {
                    if (q < 0.42f && !skirt && xx == 0 && h > 14) continue;
                    var c = q > 0.90f ? hair : q > 0.78f ? Tone.Rgb(0xE0AC84) * (0.55f + tone) : q < 0.42f && !skirt ? hair * 1.3f : coat[tone + xx / (half + 1) * 0.16f];
                    s.Set((int)x + xx, (int)y0 - y, Tone.Mix(c, a, airK));
                }
            }
        }
    }

    /// <summary>One great leaf of a palm, bending over.</summary>
    static void Frond(Sheet s, V2 foot, float a, float l, Ramp r, float tone, float droop = 0.9f, float wide = 0.24f)
    {
        var p = foot;
        const int n = 34;
        for (int k = 0; k < n; k++)
        {
            float t = k / (n - 1f), bend = a + t * t * droop * (MathF.Cos(a) > 0 ? 1 : -1);
            var step = V(MathF.Cos(bend), MathF.Sin(bend)) * (l / n);
            var nrm = V2.Normalize(V(-step.Y, step.X));
            float w = l * wide * MathF.Sin(MathF.Min(1, t * 1.3f + 0.12f) * 3.1f) * (1 - t * 0.3f);
            foreach (int q in new[] { -1, 1 }) Props.Line(s, p, p + nrm * q * w + step * 5, r[tone + (q * nrm.Y < 0 ? 0.14f : -0.08f) + t * 0.2f], 1, MathF.Max(1, l / 90));
            Props.Line(s, p, p + step, r[tone + 0.3f], 1, MathF.Max(1, l / 110));
            p += step;
        }
    }

    /// <summary>A palm: a leaning trunk in rings, and its crown.</summary>
    static void PalmTree(Sheet s, V2 foot, float h, float lean, Ramp bark, Ramp leaf, V2 light, int seed, float len = 0.5f)
    {
        V2 At(float t) => foot + V(lean * h * t * t, -h * t);
        for (float t = 0; t < 1; t += 0.4f / h)
        {
            var p = At(t);
            float w = h * (0.034f - 0.014f * t + 0.02f * MathF.Exp(-t * 14));
            for (int x = (int)-w; x <= w; x++) s.Set((int)p.X + x, (int)p.Y, bark[0.46f + x / (w + 1) * light.X * 0.34f + ((int)(t * h / MathF.Max(3, h * 0.035f)) % 2 == 0 ? 0.08f : -0.06f)]);
        }
        var top = At(1);
        for (int i = 0; i < 13; i++)
        {
            float a = -MathF.PI * (0.5f + ((i * 5 % 13 + 0.5f) / 13 - 0.5f) * 1.36f);
            Frond(s, top, a, h * len * (0.8f + 0.35f * N.H(i, 1, seed)), leaf, 0.34f + 0.26f * (MathF.Cos(a) * light.X > 0 ? 1 : 0) + 0.1f * N.H(i, 2, seed), 1.3f, 0.20f);
        }
        for (int i = 0; i < 4; i++) for (int y = (int)(-h * 0.02f); y <= h * 0.02f; y++) for (int x = (int)(-h * 0.02f); x <= h * 0.02f; x++) if (x * x + y * y <= h * h * 0.0004f) s.Set((int)(top.X + (i - 1.5f) * h * 0.026f) + x, (int)(top.Y + h * 0.03f) + y, bark[0.4f + x / (h * 0.02f) * light.X * 0.3f]);
    }

    /// <summary>A house seen from the front, its gable to us: timber, rows of windows, some of them lit.</summary>
    static void Gabled(Sheet s, float x, float foot, float w, float h, Ramp wall, Ramp tiles, Ramp timber, int seed, float lit, float U, float tone = 0.44f, bool beams = true, float steep = 0.62f, Ramp? glass = null, float snow = 0)
    {
        glass ??= new Ramp(0x1C2C40, 0x4C6C84, 0xA8C8D0);
        var white = new Ramp(0x6C80B0, 0xB4C4E0, 0xF0F4FC);
        for (int yy = 0; yy < h + w * steep; yy++)
        {
            float half = yy < h ? w / 2 : w / 2 * (1 - (yy - h) / (w * steep));
            for (int xx = (int)-half; xx <= half; xx++)
            {
                float edge = half - MathF.Abs(xx);
                bool beam = beams && yy < h + w * steep * 0.5f && (MathF.Abs(yy % (17 * U) - 1) < 1.1f || MathF.Abs(MathF.Abs(xx) - w * 0.27f) < 0.9f * U && yy < h || edge < 1.5f * U);
                s.Set((int)x + xx, (int)foot - yy, yy > h && edge < 3.4f * U ? snow > 0 ? white[0.75f] : tiles[0.75f - MathF.Abs(xx) / w * 0.4f] : beam ? timber[0.3f] : wall[tone + (xx / w) * 0.12f + yy / (h * 9) + (N.V((x + xx) / 5f, yy / 5f, seed) - 0.5f) * 0.14f]);
            }
        }
        for (float wy = 8 * U; wy < h + w * 0.12f; wy += 17 * U)
            for (int c = -1; c <= 1; c++)
            {
                if (wy > h - 6 * U && c != 0) continue;
                bool on = N.H(seed, c + (int)wy, 6) < lit;
                for (int yy = -1; yy < 8.6f * U + 1; yy++)
                    for (int xx = -1; xx < 5.6f * U + 1; xx++)
                    {
                        bool frame = yy < 0 || xx < 0 || yy >= 8.6f * U || xx >= 5.6f * U || xx == (int)(2.8f * U) || yy == (int)(4.6f * U);
                        s.Set((int)(x + c * w * 0.30f - 2.8f * U) + xx, (int)(foot - wy) - yy, frame ? timber[0.42f] : on ? Tone.Mix(Build.Lit, Build.Bright, 0.3f + 0.5f * N.H(xx, yy, seed)) : glass[0.3f + (xx + yy) / (15 * U) * 0.6f]);
                    }
            }
    }

    /// <summary>A small sailing boat, seen from the side.</summary>
    static void SailBoat(Sheet s, V2 at, float k, Ramp hull, Ramp cloth, float light = 0.6f)
    {
        for (int x = (int)(-13 * k); x <= 13 * k; x++) for (int y = 0; y < 5 * k * (1 - MathF.Pow(MathF.Abs(x) / (14 * k), 3)); y++) s.Set((int)at.X + x, (int)at.Y + y, hull[(y < 1.4f * k ? 0.8f : 0.5f) - y * 0.05f / k]);
        for (int y = 0; y < 27 * k; y++)
        {
            float q = y / (27 * k);
            for (int x = 0; x < 11 * k * q; x++) s.Set((int)(at.X - 1 * k - x), (int)(at.Y - 29 * k + y), cloth[light + 0.16f - x * 0.02f / k]);
            for (int x = 0; x < 8 * k * q; x++) s.Set((int)(at.X + 1 * k + x), (int)(at.Y - 27 * k + y), cloth[light - 0.16f]);
        }
    }

    /// <summary>A rowing boat with what's in it to be seen over the side: (0,0) is the middle of the gunwale.</summary>
    static void RowBoat(Sheet s, V2 at, float len, Ramp hull, Ramp wood, float tone = 0.44f)
    {
        for (int x = (int)-len; x <= len; x++)
        {
            float u = x / len, k = len / 62, rise = 9 * k * u * u, inside = 6 * k * MathF.Sqrt(MathF.Max(0, 1 - u * u * 1.15f));
            for (int y = 1; y < inside; y++) s.Set((int)at.X + x, (int)(at.Y - rise - y), wood[0.24f + y / inside * 0.4f + (MathF.Abs((u + 2) * 3 % 1) < 0.12f ? 0.24f : 0)]);
        }
    }

    /// <summary>The near side of a rowing boat, over whoever is sitting in it.</summary>
    static void RowBoatSide(Sheet s, V2 at, float len, Ramp hull, float tone = 0.44f)
    {
        for (int x = (int)-len; x <= len; x++)
        {
            float u = x / len, k = len / 62, rise = 9 * k * u * u, depth = 15 * k * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(u), 3.2f)));
            for (int y = 0; y <= depth; y++) s.Set((int)at.X + x, (int)(at.Y - rise + y), hull[y < 2 * k ? tone + 0.42f + u * 0.1f : tone + u * 0.2f - y / depth * 0.24f + (MathF.Abs(y % (5 * k)) < 1 ? -0.12f : 0)]);
        }
    }

    /// <summary>Bulbs or little lamps on a cord.</summary>
    static void Lights(Easel e, Sheet s, V2 a, V2 b, float sag, int n, float size, params uint[] colours)
    {
        var glow = new List<(float, float, float)>();
        float len = V2.Distance(a, b);
        for (float t = 0; t <= 1; t += 0.5f / len) s.Set((int)MathHelperLerp(a.X, b.X, t), (int)(MathHelperLerp(a.Y, b.Y, t) + sag * 4 * t * (1 - t)), Tone.Rgb(0x1C1620));
        for (int i = 0; i < n; i++)
        {
            float t = (i + 0.5f) / n, x = MathHelperLerp(a.X, b.X, t), y = MathHelperLerp(a.Y, b.Y, t) + sag * 4 * t * (1 - t) + size;
            var c = Tone.Rgb(colours[i % colours.Length]);
            for (int yy = (int)-size; yy <= size; yy++) for (int xx = (int)-size; xx <= size; xx++) if (xx * xx + yy * yy <= size * size + 0.5f) s.Set((int)x + xx, (int)y + yy, Tone.Mix(c, V3.One, xx * xx + yy * yy < size * size * 0.3f ? 0.7f : 0.1f));
            glow.Add((x, y, size * 6));
        }
        e.Stir(new Flicker(glow, colours[0], 0.16f, 0.14f, 1.6f));
    }

    /// <summary>A cloth on the grass with a basket on it, seen from a little above.</summary>
    static void Picnic(Sheet s, V2 at, float k, Ramp check)
    {
        var cream = new Ramp(0xB8A890, 0xF4ECD8, 0xFFFFFF);
        for (int y = 0; y < 17 * k; y++) for (int x = (int)(-40 * k); x < 40 * k; x++) { float sl = x + y * 0.8f; if (MathF.Abs(sl) > 33 * k) continue; bool a = ((int)MathF.Floor((sl + 99 * k) / (6 * k)) + (int)(y / (3.4f * k))) % 2 == 0; s.Set((int)at.X + x, (int)at.Y + y, (a ? check : cream)[0.62f - y / (60 * k)]); }
        for (int y = 0; y < 10 * k; y++) for (int x = (int)(-9 * k); x < 9 * k; x++) s.Set((int)(at.X + 14 * k) + x, (int)(at.Y + 6 * k) - y, new Ramp(0x4C2C18, 0x9C683C, 0xE0B070)[0.5f + ((x / 2 + y / 2) % 2 == 0 ? 0.2f : -0.1f)]);
        foreach (var (x, y, c) in new[] { (-10f, 5f, 0xD89048u), (-3f, 9f, 0xE05040u), (-18f, 10f, 0xF0D070u) }) for (int yy = (int)(-2.4f * k); yy <= 2.4f * k; yy++) for (int xx = (int)(-3.4f * k); xx <= 3.4f * k; xx++) if (xx * xx / (11.6f * k * k) + yy * yy / (5.8f * k * k) < 1) s.Set((int)(at.X + x * k) + xx, (int)(at.Y + y * k) + yy, Hue(c)[0.6f - yy / (6 * k)]);
    }

    /// <summary>The Milky Way from one side of the sky to the other, with its dark lanes, and all the small stars in it.</summary>
    static void Galaxy(Easel e, Sheet sky, V2 a0, V2 a1, float hz, float wide, float k0 = 1, uint dim = 0x7C6CB0, uint bright = 0xF0D8C8)
    {
        float U = e.U;
        var rng = new Random(e.Seed + 3);
        V2 dir = V2.Normalize(a1 - a0), off = V(-dir.Y, dir.X);
        sky.Over(0, 0, e.W, (int)hz, (x, y, was) =>
        {
            var p = V(x, y) - a0;
            float v = V2.Dot(p, off) / (wide * U), u = V2.Dot(p, dir) / (120 * U);
            float cloud = N.F(u * 2.2f + 3, v * 1.6f, 15, 5), lane = N.F(u * 1.7f, v * 3.4f, 25, 4);
            float k = (MathF.Exp(-v * v * 1.3f) * MathF.Max(0, cloud * 1.7f - 0.42f) - MathF.Exp(-v * v * 9) * MathF.Max(0, lane - 0.46f) * 2.4f) * k0;
            return k <= 0 ? was : was + (Tone.Mix(Tone.Rgb(dim), Tone.Rgb(bright), Math.Clamp(k * 1.1f, 0, 1)) - was) * Math.Clamp(k * 0.66f * N.Smooth(hz, hz - 70 * U, y), 0, 0.85f);
        });
        for (int i = 0; i < 1100; i++) { float t = (float)rng.NextDouble(), g = (float)(rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * wide * U; var p = V2.Lerp(a0, a1, t) + off * g; if (p.Y < hz - 12 * U) sky.Lay((int)p.X, (int)p.Y, Tone.Rgb(0xE8E4F8), 0.25f + 0.5f * (float)rng.NextDouble()); }
    }

    /// <summary>A rounded thing: half an ellipse standing on its foot, lit from one side.</summary>
    static void Dome(Sheet s, float cx, float foot, float rx, float ry, Ramp c, V2 light, float tone = 0.5f, int ribs = 0, int seed = 1)
    {
        for (int y = 0; y < ry; y++)
        {
            float half = rx * MathF.Sqrt(MathF.Max(0, 1 - y * y / (ry * ry)));
            for (int x = (int)-half; x <= half; x++)
            {
                float u = x / rx, v = y / ry, turn = MathF.Asin(Math.Clamp(x / (half + 0.01f), -1, 1)) / MathF.PI + 0.5f;
                float rib = ribs > 0 && (turn * ribs) % 1 < 0.12f ? -0.12f : 0;
                s.Set((int)cx + x, (int)foot - y, c[tone + u * light.X * 0.36f + v * -light.Y * 0.26f + rib + (N.V((cx + x) / 5f, y / 5f, seed) - 0.5f) * 0.1f]);
            }
        }
    }

    /// <summary>A cactus as tall as a tree, with arms.</summary>
    static void Cactus(Sheet s, float x, float foot, float h, float r, Ramp c, V2 light, int seed, int arms = 2, Ramp? flower = null)
    {
        void Limb(float cx, float y0, float y1, float w)
        {
            for (int y = (int)y1; y < y0; y++)
            {
                float round = y - y1 < w ? MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(1 - (y - y1) / w, 2))) : 1;
                for (int xx = (int)(-w * round); xx <= w * round; xx++)
                {
                    float u = xx / w, rib = (MathF.Asin(Math.Clamp(u, -1, 1)) / MathF.PI + 0.5f) * 7 % 1;
                    s.Set((int)cx + xx, y, c[0.44f + u * light.X * 0.40f + (rib < 0.3f ? -0.14f : 0.04f) + (N.H((int)cx + xx, y, seed) > 0.95f ? 0.3f : 0)]);
                }
            }
            if (flower != null) for (int i = 0; i < 4; i++) Brush.Rose(s, cx + (i - 1.5f) * w * 0.55f, y1 + w * 0.12f * MathF.Abs(i - 1.5f), MathF.Max(1.4f, w * 0.30f), flower, light, new Random(seed + i), 0.62f);
        }
        for (int i = 0; i < arms; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float y = foot - h * (0.36f + 0.16f * N.H(i, 1, seed)), reach = r * (2.5f + 0.5f * N.H(i, 2, seed)), w = r * 0.66f;
            for (float t = 0; t < 1; t += 0.5f / reach) for (int yy = (int)-w; yy <= w; yy++) s.Set((int)(x + side * reach * t), (int)(y + MathF.Sin(t * 1.5f) * w * 0.3f) + yy, c[0.50f - yy / w * 0.30f + (((int)MathF.Floor(yy * 3.5f / w) & 1) == 0 ? 0.06f : -0.08f)]);
            Limb(x + side * reach, y + w, y - h * (0.22f + 0.16f * N.H(i, 3, seed)), w);
        }
        Limb(x, foot, foot - h, r);
    }
}
