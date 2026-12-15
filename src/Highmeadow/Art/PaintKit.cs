using Microsoft.Xna.Framework;
using static Highmeadow.Art.Painting;

namespace Highmeadow.Art;

/// <summary>
/// The things the loading screen's paintings are made of: skies for every hour, mountains, meadows and
/// water, trees of each kind in each season, farmers and villagers, the golem, the hollow king, a dragon,
/// cottages, castles, torchlit halls and fires. Each is painted with light from the mood's sun.
/// </summary>
public static partial class Paintings
{
    public enum Hour { Dawn, Morning, Noon, Golden, Dusk, Night, Storm }
    public enum Season { Spring, Summer, Fall, Winter }
    public enum Kind { Pine, Oak, Birch, Maple, Cherry, Willow }

    /// <summary>The light of one hour: sky colours, the sun (or moon), the haze, and how lit and shadowed things look.</summary>
    public sealed class Mood
    {
        public Vector3 Top, Mid, Horizon, Sun, Haze, Amb, Shade;
        public Vector2 SunAt;
        public bool Night, Storm;
    }

    public static Mood MoodOf(Hour h) => h switch
    {
        Hour.Dawn => M(0x2C3A6A, 0xC27A8A, 0xFFC08A, 0xFFD8A0, 0xE8A890, 0xF4CCC0, 0x4A4A70, 470, 250),
        Hour.Morning => M(0x4A86C8, 0x8CC0E8, 0xE6F0F0, 0xFFF4D8, 0xC8DCEA, 0xF8F6EC, 0x56607A, 150, 90),
        Hour.Noon => M(0x3478C8, 0x78B4E8, 0xD8ECF4, 0xFFFFF0, 0xC4DAEC, 0xFFFFF8, 0x5A6478, 330, 50),
        Hour.Golden => M(0x3A5A9A, 0xE0A060, 0xFFD890, 0xFFE0A0, 0xF0C890, 0xFFE2B8, 0x5A4A6A, 160, 215),
        Hour.Dusk => M(0x1A1C40, 0x7A3A6A, 0xF07A4A, 0xFF9A5A, 0xA05A6A, 0xC89098, 0x2A2440, 420, 258),
        Hour.Night => M(0x060A1C, 0x142448, 0x2A4068, 0xDDE6FF, 0x2A3A5C, 0x6474A4, 0x101830, 470, 80, night: true),
        _ => M(0x1E242E, 0x3A4450, 0x6A7480, 0xB0C0D0, 0x50606C, 0x8A96A0, 0x222A34, 320, -60, storm: true),
    };

    static Mood M(uint top, uint mid, uint hor, uint sun, uint haze, uint amb, uint shade, float sx, float sy, bool night = false, bool storm = false) => new()
    {
        Top = C(top), Mid = C(mid), Horizon = C(hor), Sun = C(sun), Haze = C(haze), Amb = C(amb), Shade = C(shade),
        SunAt = new Vector2(sx, sy), Night = night, Storm = storm,
    };

    /// <summary>A colour in shadow and in light, for this mood.</summary>
    static (Vector3 D, Vector3 L) T(Mood m, uint hex)
    {
        var c = C(hex);
        return (c * m.Shade * 1.6f, c * m.Amb * 1.06f);
    }

    static (Vector3 D, Vector3 L) T(Mood m, int hex) => T(m, (uint)hex);

    static void LightFrom(Painting p, Mood m, Vector2 at) => p.Light = Vector2.Normalize(at - new Vector2(320, 330));

    /// <summary>The sky, the sun or moon, clouds, and far mountains down to the horizon.</summary>
    // What the painting under way is like, for the touches added after its scene: set by Backdrop, Tree, Meadow and Hall.
    [ThreadStatic] static Mood? _mood;
    [ThreadStatic] static bool _indoors;
    [ThreadStatic] static Season _season;

    static void Backdrop(Painting p, Mood m, int seed, float horizon, int mountains = 2, bool snowPeaks = true, float cloud = 0.45f)
    {
        _mood = m;
        LightFrom(p, m, m.SunAt);
        p.Sky((0, m.Top), (horizon * 0.6f, m.Mid), (horizon, m.Horizon), (SH, m.Horizon));
        if (m.Night)
        {
            p.Stars(320, horizon, seed);
            // A faint band of the Milky Way across the sky.
            p.Shape(0, 0, SW, horizon, (x, y) =>
            {
                float d = MathF.Abs(y - (horizon * 0.15f + x * 0.35f)) / 70;
                return d >= 1 ? 0 : (1 - d) * (1 - d) * 0.22f * Fbm(x * 0.02f, y * 0.04f, seed + 2, 4);
            }, (_, _) => C(0xB8C4F0), add: true);
            p.Glow(m.SunAt.X, m.SunAt.Y, 150, C(0x8090C0), 0.35f);
            p.Ball(m.SunAt.X, m.SunAt.Y, 17, 17, C(0xB8C0D8), C(0xFFFCF0), tex: 0.3f, seed: 4);
            p.Dots(5, seed, m.SunAt.X - 10, m.SunAt.Y - 10, m.SunAt.X + 8, m.SunAt.Y + 8, C(0xA8B0C8), 1.5f, 3.5f, 0.35f);
        }
        else if (!m.Storm)
        {
            p.Glow(m.SunAt.X, m.SunAt.Y, 300, m.Sun, 0.28f);
            p.Glow(m.SunAt.X, m.SunAt.Y, 60, m.Sun, 0.55f);
            p.Ellipse(m.SunAt.X, m.SunAt.Y, 13, 13, Mix(m.Sun, Vector3.One, 0.6f));
        }
        float cov = m.Storm ? 0.9f : m.Night ? cloud * 0.6f : cloud;
        p.Clouds(horizon * 0.08f, horizon * 0.72f, Mix(m.Mid, m.Shade, m.Storm ? 0.6f : 0.35f), Mix(m.Sun, m.Horizon, 0.35f), cov, seed + 11, alpha: m.Night ? 0.55f : 0.95f);
        if (!m.Night && !m.Storm && m.SunAt.Y > 0)
            p.Rays(m.SunAt.X, m.SunAt.Y, 520, m.Sun * 0.5f, 0.07f, seed + 5);
        var rock = C(0x6A7088);
        if (mountains >= 2)
            p.Ridge(horizon - 6, 170, 190, seed + 20, Mix(rock * m.Shade * 1.6f, m.Haze, 0.35f), Mix(rock * m.Amb * 1.3f, m.Sun * 0.85f, 0.3f), 0.8f, snowPeaks ? 0.5f : 0, m.Haze, 0.3f, 0.45f, Mix(m.Haze, m.Sun, 0.8f));
        if (mountains >= 1)
            p.Ridge(horizon + 10, 85, 120, seed + 21, Mix(Mix(m.Haze, C(0x2A4A3A), 0.4f), m.Shade, 0.6f), Mix(Mix(m.Haze, C(0x5A7A4A), 0.4f), m.Sun, 0.3f), 0.55f, 0, m.Haze, 0.18f, 0.4f);
        p.Fog(horizon + 8, 18, m.Haze, 0.4f, seed + 30);
    }

    static Vector3 GrassCol(Season s) => C(s switch { Season.Spring => 0x86B84E, Season.Summer => 0x5E9A3A, Season.Fall => 0xA8964A, _ => 0xE4ECF4 });

    /// <summary>A rolling meadow from y down to the bottom, with blades of grass and flowers. Returns its height at any x.</summary>
    static Func<float, float> Meadow(Painting p, Mood m, Season s, float y, int seed, float amp = 16, bool flowers = true)
    {
        _season = s;
        var (d, l) = T(m, s == Season.Winter ? 0xE8EEF6 : GrassCol(s) switch { var c => Pack(c) });
        var ground = p.Ridge(y, amp, 220, seed, d, l, 0, 0, m.Haze, 0.0f, 0);
        var rng = new Random(seed);
        if (s != Season.Winter)
        {
            for (int i = 0; i < 2200; i++)
            {
                float x = rng.NextSingle() * SW;
                float gy = ground(x) + 4 + MathF.Pow(rng.NextSingle(), 1.6f) * (SH - ground(x));
                float k = 0.3f + (gy - y) / (SH - y);
                float len = 4 + 10 * k * rng.NextSingle();
                var c = Mix(d, l, rng.NextSingle());
                p.Stroke(x, gy, x + (rng.NextSingle() - 0.4f) * 4, gy - len, 1.4f * k + 0.6f, 0.3f, c, 0.8f);
            }
            if (flowers)
                foreach (var f in new uint[] { 0xF6E27A, 0xF4F0F0, 0xE87AA0, 0xB890E8 })
                    for (int i = 0; i < 60; i++)
                    {
                        float x = rng.NextSingle() * SW, gy = ground(x) + 6 + rng.NextSingle() * (SH - ground(x));
                        float k = 0.5f + (gy - y) / (SH - y);
                        p.Ellipse(x, gy, 1.2f * k + 0.4f, 1.0f * k + 0.4f, C(f) * m.Amb, 0.9f);
                    }
        }
        else
            p.Dots(200, seed, 0, y, SW, SH, C(0xFFFFFF) * m.Amb, 0.5f, 1.4f, 0.5f);
        return ground;
    }

    /// <summary>
    /// Close leaves in shade: boughs reaching in from the top corners with vines hanging from them, and dark
    /// ferns at the bottom corners, rimmed with light on the sun's side, so the scene is seen from under the trees.
    /// </summary>
    static void Framing(Painting p, Mood m, Season s, int seed)
    {
        var rng = new Random(seed * 31 + 7);
        uint hex = s switch { Season.Fall => 0x7A5020u, Season.Winter => 0x34443Eu, Season.Spring => 0x3A6A2Au, _ => 0x2E5426u };
        var (d0, l0) = T(m, hex);
        var dark = d0 * 0.3f; var lit = Mix(d0, l0, 0.7f) * 0.8f;
        bool left = rng.NextSingle() < 0.85f, right = rng.NextSingle() < 0.85f || !left;
        foreach (var (on, sx) in new[] { (left, -1f), (right, 1f) })
        {
            if (!on) continue;
            float ox = sx < 0 ? 0 : SW;
            float reach = 120 + rng.NextSingle() * 90, sag = 30 + rng.NextSingle() * 40;
            p.Ellipse(ox, -14, reach * 0.38f, sag + 12, dark, 1, 0);
            for (int i = 0; i < 30; i++)
            {
                float t = i / 29f;
                float bx = ox - sx * reach * t, by = -6 + sag * t * t + 10 * MathF.Sin(t * 3 + seed);
                float size = (1 - t * 0.6f) * (36 + rng.NextSingle() * 18);
                for (int j = 0; j < 45; j++)
                {
                    float a = rng.NextSingle() * MathF.Tau, r = MathF.Sqrt(rng.NextSingle()) * size;
                    float lx = bx + MathF.Cos(a) * r, ly = by + MathF.Sin(a) * r * 0.8f + size * 0.3f;
                    float face = Sat(0.5f + 0.5f * (MathF.Cos(a) * p.Light.X + MathF.Sin(a) * p.Light.Y)) * (r / Math.Max(1, size));
                    float lr = 3.5f + rng.NextSingle() * 5;
                    p.Ellipse(lx, ly, lr * 1.4f, lr, Mix(dark, lit, face * (0.3f + 0.7f * rng.NextSingle())), 1);
                }
            }
            // Leafy strands hanging from the bough.
            for (int i = 0; i < 3; i++)
            {
                float vx = ox - sx * (25 + rng.NextSingle() * reach * 0.7f);
                float top = 20 + sag * 0.5f, len = 25 + rng.NextSingle() * 55;
                for (float y = 0; y < len; y += 5)
                {
                    float wob = MathF.Sin(y * 0.09f + i) * 3, sz = 4.5f * (1 - y / len * 0.5f);
                    p.Ellipse(vx + wob - sz * 0.6f, top + y, sz, sz * 0.7f, Mix(dark, lit, 0.3f + 0.6f * rng.NextSingle()), 1);
                    p.Ellipse(vx + wob + sz * 0.6f, top + y + 2, sz, sz * 0.7f, Mix(dark, lit, 0.2f + 0.5f * rng.NextSingle()), 1);
                }
            }
        }
        for (int i = 0; i < 90; i++)
        {
            bool l = i % 2 == 0;
            float off = MathF.Pow(rng.NextSingle(), 1.5f) * 130;
            float bx = l ? off : SW - off, k = 1 - off / 130;
            float len = 20 + 80 * k * (0.4f + 0.6f * rng.NextSingle());
            float lean = (l ? 1 : -1) * (8 + rng.NextSingle() * 30);
            p.Stroke(bx, SH + 4, bx + lean, SH - len, 3 + 4 * k, 0.5f, Mix(dark, lit, rng.NextSingle() * 0.7f), 1);
        }
    }

    static uint Pack(Vector3 c) => ((uint)(c.X * 255) << 16) | ((uint)(c.Y * 255) << 8) | (uint)(c.Z * 255);

    static uint LeafHex(Kind k, Season s) => k switch
    {
        Kind.Oak => s switch { Season.Spring => 0x7CB84Cu, Season.Summer => 0x4C8A34u, _ => 0xC8782Au },
        Kind.Birch => s switch { Season.Spring => 0x9CCC5Cu, Season.Summer => 0x7AB044u, _ => 0xE8C040u },
        Kind.Maple => s == Season.Fall ? 0xE86A28u : 0xC8402Au,
        Kind.Cherry => 0xF2A6C6u,
        Kind.Willow => s == Season.Fall ? 0xC0B040u : 0x88A84Au,
        _ => 0x2F5A3Au,
    };

    /// <summary>A tree of the kind and season, standing with its foot at (x, baseY), h tall.</summary>
    static void Tree(Painting p, Mood m, Season s, Kind k, float x, float baseY, float h, int seed)
    {
        _season = s;
        var rng = new Random(seed);
        p.Ellipse(x + p.Light.X * -h * 0.25f, baseY, h * 0.3f, h * 0.05f, Vector3.Zero, 0.25f, 2);
        if (k == Kind.Pine)
        {
            var (bd, bl) = T(m, 0x4A3424);
            p.Stroke(x, baseY, x, baseY - h * 0.2f, h * 0.06f, h * 0.05f, bd, 1, bl);
            var (d, l) = T(m, 0x2F5A3A);
            var snow = C(0xF4F8FC) * m.Amb;
            float top = baseY - h, hw = h * 0.27f;
            p.Shape(x - hw * 1.3f, top, x + hw * 1.3f, baseY - h * 0.08f, (px, py) =>
            {
                float t = (baseY - py) / h;
                if (t < 0.1f || t > 1) return 0;
                float tier = (t * 6) % 1;
                float w = hw * (1 - t) * (0.62f + 0.5f * (1 - tier)) * (0.85f + 0.3f * Noise(py * 0.35f, seed, seed));
                return Sat((w - MathF.Abs(px - x)) / p.Soft + 0.5f);
            }, (px, py) =>
            {
                float t = (baseY - py) / h;
                float tier = (t * 6) % 1;
                float w = Math.Max(1, hw * (1 - t));
                float nx = (px - x) / w;
                float lt = Sat(0.45f + 0.5f * (nx * p.Light.X * 1.4f - p.Light.Y * 0.3f) + (Noise(px * 0.4f, py * 0.4f, seed) - 0.5f) * 0.5f - tier * 0.25f);
                var c = Mix(d, l, lt);
                if (s == Season.Winter && tier > 0.62f) c = Mix(c, snow * (0.7f + 0.3f * lt), 0.85f);
                return c;
            });
            return;
        }
        // Trunk and a few branches.
        var (td, tl) = T(m, k == Kind.Birch ? 0xE8E4DA : k == Kind.Cherry ? 0x5A3A34 : 0x5A4030);
        float lean = (rng.NextSingle() - 0.5f) * h * 0.08f;
        p.Stroke(x, baseY, x + lean, baseY - h * 0.6f, h * 0.09f, h * 0.05f, td, 1, tl);
        if (k == Kind.Birch)
            for (int i = 0; i < 6; i++)
            {
                float yy = baseY - h * (0.08f + i * 0.08f);
                p.Stroke(x - h * 0.03f, yy, x + h * 0.01f, yy - 1, 2, 1.5f, C(0x2A2420), 0.8f);
            }
        for (int i = 0; i < 3; i++)
        {
            float by = baseY - h * (0.42f + i * 0.08f), dir = i % 2 == 0 ? -1 : 1;
            p.Stroke(x + lean * 0.6f, by, x + dir * h * 0.2f, by - h * 0.15f, h * 0.035f, h * 0.01f, td, 1, tl);
        }
        bool bare = s == Season.Winter && k is not (Kind.Pine);
        if (bare)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = -MathF.PI / 2 + (rng.NextSingle() - 0.5f) * 2.2f;
                float bx = x + lean, by = baseY - h * 0.55f;
                p.Stroke(bx, by, bx + MathF.Cos(a) * h * 0.35f, by + MathF.Sin(a) * h * 0.4f, h * 0.025f, 0.6f, td, 1, tl);
            }
            p.Dots(25, seed, x - h * 0.3f, baseY - h * 0.95f, x + h * 0.3f, baseY - h * 0.5f, C(0xF4F8FC) * m.Amb, 0.8f, 1.8f, 0.8f);
            return;
        }
        var (ld, ll) = T(m, LeafHex(k, s));
        var g = new Vector2(x + lean, baseY - h * 0.66f);
        float R = h * (k == Kind.Willow ? 0.36f : 0.33f);
        var blobs = new List<Vector3>();
        for (int i = 0; i < 9; i++)
        {
            float a = rng.NextSingle() * MathF.Tau, d = MathF.Sqrt(rng.NextSingle()) * R * 0.6f;
            blobs.Add(new Vector3(g.X + MathF.Cos(a) * d * 1.15f, g.Y + MathF.Sin(a) * d * 0.8f, R * (0.42f + rng.NextSingle() * 0.25f)));
        }
        // Back blobs first: the ones on the shadow side, then toward the light.
        foreach (var b in blobs.OrderBy(b => (b.X - g.X) * p.Light.X + (b.Y - g.Y) * p.Light.Y))
            p.Ball(b.X, b.Y, b.Z, b.Z * 0.88f, ld, ll, 0.28f, seed + (int)b.X, 0.35f, 1, g, R * 1.1f);
        // Clusters of leaves over the crown, lit on the sun's side and dark beneath, so it reads as foliage.
        int dabs = (int)Math.Clamp(R * R * 0.4f, 30, 1100);
        for (int i = 0; i < dabs; i++)
        {
            var b = blobs[rng.Next(blobs.Count)];
            float a = rng.NextSingle() * MathF.Tau, d = MathF.Sqrt(rng.NextSingle()) * b.Z;
            float dx = MathF.Cos(a) * d, dy = MathF.Sin(a) * d * 0.88f;
            float lit = Sat(0.45f + 0.7f * (dx * p.Light.X + dy * p.Light.Y) / b.Z + (rng.NextSingle() - 0.5f) * 0.45f);
            float rr = MathF.Max(0.7f, R * (0.04f + rng.NextSingle() * 0.05f));
            p.Ellipse(b.X + dx, b.Y + dy, rr * 1.35f, rr, Mix(ld * 0.75f, ll * 1.18f, lit * lit), 0.9f);
        }
        if (k == Kind.Willow)
            for (int i = 0; i < 40; i++)
            {
                float sx = g.X + (rng.NextSingle() - 0.5f) * R * 2.1f, sy = g.Y + (rng.NextSingle() - 0.2f) * R * 0.6f;
                p.Stroke(sx, sy, sx + (rng.NextSingle() - 0.5f) * 4, sy + h * (0.25f + rng.NextSingle() * 0.25f), 2.2f, 0.6f, Mix(ld, ll, rng.NextSingle()), 0.85f);
            }
        if (k is Kind.Cherry or Kind.Maple || s == Season.Fall)
            p.Dots(30, seed + 1, x - h * 0.5f, baseY - 2, x + h * 0.5f, baseY + h * 0.06f, ll, 0.8f, 1.8f, 0.8f);
    }

    /// <summary>A row of trees along a skyline (or ground line), back ones smaller, sorted so near ones overlap far ones.</summary>
    static void Trees(Painting p, Mood m, Season s, Kind[] kinds, Func<float, float> ground, float x0, float x1, int n, float hMin, float hMax, int seed, float yOff = 3)
    {
        var rng = new Random(seed);
        var list = new List<(float X, float H, Kind K)>();
        for (int i = 0; i < n; i++)
            list.Add((x0 + rng.NextSingle() * (x1 - x0), hMin + rng.NextSingle() * (hMax - hMin), kinds[rng.Next(kinds.Length)]));
        foreach (var t in list.OrderBy(t => t.H))
            Tree(p, m, s, t.K, t.X, ground(t.X) + yOff + (t.H - hMin) * 0.15f, t.H, seed + (int)(t.X * 7));
    }

    /// <summary>How a person looks: clothes, skin, hair, a hat (0 for none), a dress, and whether we see their back.</summary>
    public record struct Look(uint Shirt, uint Pants, uint Skin, uint Hair, uint Hat, bool Dress = false, bool Back = false);

    public static readonly Look FarmerLook = new(0xC0402E, 0x3A5A9A, 0xF0C8A0, 0x6A4026, 0xE8C46A);
    static readonly Look[] Villagers =
    {
        new(0x5A8A4A, 0x4A3A2A, 0xE8B890, 0x3A2A1A, 0, true),
        new(0x3A5A9A, 0x2A2A3A, 0xC08A60, 0x1A1410, 0x6A4A2A),
        new(0xD8A040, 0x5A4030, 0xF4D0B0, 0xC87A3A, 0, true),
        new(0x8A3A5A, 0x3A3040, 0x8A5A3A, 0x101010, 0),
        new(0xE8E0D0, 0x6A4A3A, 0xF0C8A8, 0xE0C890, 0xA03A2A),
        new(0x4A7A8A, 0x3A3A3A, 0xD8A880, 0x8A8A8A, 0, true),
    };

    /// <summary>Items a person can hold.</summary>
    public const int None = 0, Can = 1, Sword = 2, Meat = 3, Rod = 4, Lantern = 5, Basket = 6;

    /// <summary>
    /// A person standing with their feet at (x, baseY), h tall. Arm angles are measured from hanging straight
    /// down, toward the way they face (face = 1 right, -1 left); the item goes in the front hand.
    /// </summary>
    static void Person(Painting p, Mood m, float x, float baseY, float h, Look lk, float armBack, float armFront, int item = None, float face = 1)
    {
        p.Ellipse(x, baseY, h * 0.22f, h * 0.045f, Vector3.Zero, 0.35f, 1.5f);
        var (pd, pl) = T(m, lk.Pants);
        var (sd, sl) = T(m, lk.Shirt);
        var (kd, kl) = T(m, lk.Skin);
        var (hd, hl) = T(m, lk.Hair);
        var boot = T(m, 0x3A2A20);
        float hip = baseY - h * 0.46f;
        var sb = new Vector2(x - face * h * 0.115f, baseY - h * 0.74f);
        var sf = new Vector2(x + face * h * 0.115f, baseY - h * 0.74f);
        Vector2 Hand(Vector2 s, float a) => s + new Vector2(MathF.Sin(a) * face, MathF.Cos(a)) * h * 0.3f;
        // The back arm, in shadow.
        var hb = Hand(sb, armBack);
        p.Stroke(sb.X, sb.Y, hb.X, hb.Y, h * 0.075f, h * 0.06f, sd * 0.8f, 1, sd);
        p.Ellipse(hb.X, hb.Y, h * 0.035f, h * 0.035f, kd);
        for (int side = -1; side <= 1; side += 2)
        {
            p.Stroke(x + side * h * 0.05f, hip, x + side * h * 0.065f, baseY - h * 0.04f, h * 0.09f, h * 0.075f, pd, 1, pl);
            p.Ball(x + side * h * 0.065f + face * h * 0.015f, baseY - h * 0.025f, h * 0.05f, h * 0.03f, boot.D, boot.L);
        }
        if (lk.Dress)
            p.Poly(Pts(x - h * 0.1f, baseY - h * 0.58f, x + h * 0.1f, baseY - h * 0.58f, x + h * 0.17f, baseY - h * 0.17f, x - h * 0.17f, baseY - h * 0.17f),
                (px, py) => Mix(sd, sl, Sat(0.5f + (px - x) / (h * 0.17f) * p.Light.X * 0.8f + (Noise(px * 0.3f, 1, 5) - 0.5f) * 0.4f)));
        p.Ball(x, baseY - h * 0.6f, h * 0.135f, h * 0.18f, sd, sl, 0.04f, 3);
        p.Stroke(x - h * 0.12f, hip + h * 0.02f, x + h * 0.12f, hip + h * 0.02f, h * 0.03f, h * 0.03f, boot.D * 1.2f);
        // Head, hair and hat.
        float hy = baseY - h * 0.86f;
        p.Ball(x, hy, h * 0.095f, h * 0.105f, kd, kl, 0, 9);
        if (lk.Back) p.Ball(x, hy - h * 0.01f, h * 0.1f, h * 0.105f, hd, hl, 0.15f, 7);
        else
        {
            p.Ball(x - face * h * 0.03f, hy - h * 0.045f, h * 0.1f, h * 0.075f, hd, hl, 0.15f, 7);
            p.Ellipse(x + face * h * 0.05f, hy + h * 0.005f, h * 0.012f, h * 0.016f, C(0x201418));
            p.Ellipse(x + face * h * 0.06f, hy + h * 0.035f, h * 0.02f, h * 0.012f, C(0xE88A80) * m.Amb, 0.5f);
        }
        if (lk.Hat != 0)
        {
            var (ad, al) = T(m, lk.Hat);
            p.Ball(x, hy - h * 0.075f, h * 0.18f, h * 0.035f, ad, al);
            p.Ball(x, hy - h * 0.115f, h * 0.095f, h * 0.06f, ad, al, 0.05f, 2);
            p.Stroke(x - h * 0.09f, hy - h * 0.085f, x + h * 0.09f, hy - h * 0.085f, h * 0.02f, h * 0.02f, C(0x8A3A2A) * m.Amb);
        }
        // The front arm and what's in its hand.
        var hf = Hand(sf, armFront);
        var dir = Vector2.Normalize(hf - sf);
        if (item == Sword)
        {
            var tip = hf + dir * h * 0.55f;
            p.Stroke(hf.X, hf.Y, tip.X, tip.Y, h * 0.04f, h * 0.012f, C(0x8A94A8) * m.Amb, 1, C(0xF4F8FF));
            var perp = new Vector2(-dir.Y, dir.X) * h * 0.07f;
            p.Stroke(hf.X - perp.X, hf.Y - perp.Y, hf.X + perp.X, hf.Y + perp.Y, h * 0.025f, h * 0.025f, C(0xD8A840) * m.Amb);
            p.Glow(tip.X, tip.Y, h * 0.15f, C(0xFFFFFF), 0.5f);
        }
        else if (item == Rod)
        {
            var tip = hf + new Vector2(face * 0.8f, -0.6f) * h * 1.1f;
            p.Stroke(hf.X, hf.Y, tip.X, tip.Y, h * 0.022f, h * 0.008f, C(0x6A4A2A) * m.Amb);
            p.Stroke(tip.X, tip.Y, tip.X + face * h * 0.15f, baseY + h * 0.2f, 0.7f, 0.7f, C(0xE8E8E8) * m.Amb, 0.6f);
        }
        else if (item == Meat)
        {
            var tip = hf + new Vector2(face * 0.9f, 0.1f) * h * 0.42f;
            p.Stroke(hf.X, hf.Y, tip.X, tip.Y, h * 0.02f, h * 0.015f, C(0x6A4A2A) * m.Amb);
            p.Ball(tip.X - face * h * 0.03f, tip.Y, h * 0.06f, h * 0.045f, C(0x5A2A18) * m.Amb, C(0xC8703A) * m.Amb, 0.2f, 4);
        }
        p.Stroke(sf.X, sf.Y, hf.X, hf.Y, h * 0.075f, h * 0.06f, sd, 1, sl);
        p.Ball(hf.X, hf.Y, h * 0.038f, h * 0.038f, kd, kl);
        if (item == Can)
        {
            p.Ball(hf.X + face * h * 0.06f, hf.Y + h * 0.06f, h * 0.08f, h * 0.065f, C(0x3A5A4A) * m.Amb, C(0x8AB0A0) * m.Amb, 0, 3);
            float sx = hf.X + face * h * 0.13f, sy = hf.Y + h * 0.05f;
            p.Stroke(sx, sy, sx + face * h * 0.1f, sy - h * 0.06f, h * 0.025f, h * 0.018f, C(0x5A7A6A) * m.Amb);
            for (int i = 0; i < 8; i++)
                p.Stroke(sx + face * h * (0.1f + i * 0.015f), sy - h * 0.05f + i * h * 0.04f, sx + face * h * (0.12f + i * 0.015f), sy - h * 0.02f + i * h * 0.04f, 1.2f, 0.8f, C(0xA8D8FF), 0.7f);
        }
        else if (item == Lantern)
        {
            p.Glow(hf.X, hf.Y + h * 0.08f, h * 1.2f, C(0xFFB050), 0.55f);
            p.Ball(hf.X, hf.Y + h * 0.08f, h * 0.04f, h * 0.05f, C(0xFFB040), C(0xFFF0B0));
        }
        else if (item == Basket)
        {
            p.Ball(hf.X + face * h * 0.04f, hf.Y + h * 0.05f, h * 0.09f, h * 0.06f, C(0x6A4A2A) * m.Amb, C(0xC09050) * m.Amb, 0.05f, 2);
            p.Dots(5, (int)x, hf.X - h * 0.03f, hf.Y - h * 0.01f, hf.X + h * 0.11f, hf.Y + h * 0.02f, C(0xE84A3A) * m.Amb, h * 0.02f, h * 0.03f);
        }
    }

    static void Villager(Painting p, Mood m, float x, float baseY, float h, int which, float face = 1, int item = None) =>
        Person(p, m, x, baseY, h, Villagers[which % Villagers.Length], -0.15f, item == None ? 0.2f : 0.7f, item, face);

    /// <summary>
    /// A stone golem: a hunched mountain of rock with long arms to the ground, moss and flowers on its back,
    /// glowing cracks, and two burning eyes (red when it's angry).
    /// </summary>
    static void Golem(Painting p, Mood m, float x, float baseY, float h, bool red, int seed = 5, bool asleep = false)
    {
        var rock = T(m, 0x7A7C88);
        var (dk, lt) = (rock.D * 0.8f, rock.L);
        var eye = red ? C(0xFF3018) : C(0x7CFF6A);
        var g = new Vector2(x, baseY - h * 0.45f);
        p.Ellipse(x, baseY, h * 0.65f, h * 0.08f, Vector3.Zero, 0.4f, 3);
        if (!asleep)
        {
            for (int side = -1; side <= 1; side += 2)
                p.Ball(x + side * h * 0.2f, baseY - h * 0.1f, h * 0.15f, h * 0.12f, dk, lt, 0.2f, seed + side + 3, 0.4f, 1, g, h * 0.6f);
            // The far arm.
            p.Path(Pts(x - h * 0.38f, baseY - h * 0.6f, x - h * 0.55f, baseY - h * 0.35f, x - h * 0.52f, baseY - h * 0.1f), h * 0.2f, h * 0.15f, dk * 0.8f, lt * 0.8f);
            p.Ball(x - h * 0.52f, baseY - h * 0.08f, h * 0.13f, h * 0.1f, dk * 0.8f, lt * 0.8f, 0.25f, seed + 9);
        }
        p.Ball(g.X, g.Y, h * 0.44f, asleep ? h * 0.3f : h * 0.36f, dk, lt, 0.2f, seed, 0.5f);
        if (!asleep)
        {
            p.Ball(x - h * 0.33f, baseY - h * 0.64f, h * 0.2f, h * 0.17f, dk, lt, 0.22f, seed + 1, 0.4f, 1, g, h * 0.6f);
            p.Ball(x + h * 0.33f, baseY - h * 0.64f, h * 0.2f, h * 0.17f, dk, lt, 0.22f, seed + 2, 0.4f, 1, g, h * 0.6f);
        }
        // Moss and little flowers along the top.
        var moss = T(m, 0x5A8A3A);
        p.Shape(x - h * 0.6f, baseY - h * 0.95f, x + h * 0.6f, baseY - h * 0.3f, (px, py) =>
        {
            float top = g.Y - (asleep ? h * 0.3f : h * 0.36f) * MathF.Sqrt(Sat(1 - MathF.Pow((px - x) / (h * 0.44f), 2)));
            float d = py - top;
            return d < 0 ? 0 : Smooth(h * 0.16f, h * 0.02f, d) * Smooth(0.35f, 0.6f, Fbm(px * 0.05f, py * 0.05f, seed + 4, 3)) * 0.9f;
        }, (px, py) => Mix(moss.D, moss.L, Fbm(px * 0.2f, py * 0.2f, seed, 2)));
        var rng = new Random(seed);
        for (int i = 0; i < 14; i++)
        {
            float fx = x + (rng.NextSingle() - 0.5f) * h * 0.7f;
            float fy = g.Y - (asleep ? h * 0.27f : h * 0.33f) * MathF.Sqrt(Sat(1 - MathF.Pow((fx - x) / (h * 0.44f), 2))) + rng.NextSingle() * h * 0.06f;
            p.Ellipse(fx, fy, 1.6f, 1.6f, C(i % 3 == 0 ? 0xF48FB4u : i % 3 == 1 ? 0xF6D64Au : 0xF6F2E8u) * m.Amb);
        }
        if (asleep)
        {
            p.Stroke(x - h * 0.12f, baseY - h * 0.5f, x - h * 0.04f, baseY - h * 0.5f, 2, 2, C(0x202024), 0.8f);
            p.Stroke(x + h * 0.04f, baseY - h * 0.5f, x + h * 0.12f, baseY - h * 0.5f, 2, 2, C(0x202024), 0.8f);
            return;
        }
        // Glowing cracks.
        for (int i = 0; i < 5; i++)
        {
            float cx = x + (rng.NextSingle() - 0.5f) * h * 0.5f, cy = g.Y + (rng.NextSingle() - 0.3f) * h * 0.3f;
            var pts = new Vector2[4];
            for (int j = 0; j < 4; j++) { pts[j] = new Vector2(cx, cy); cx += (rng.NextSingle() - 0.5f) * h * 0.1f; cy += h * 0.05f; }
            p.Path(pts, 2.2f, 0.8f, eye * 0.9f);
            p.Glow(pts[1].X, pts[1].Y, h * 0.1f, eye, 0.35f);
        }
        // The head, low between the shoulders, with a heavy brow.
        float hx = x + h * 0.02f, hy = baseY - h * 0.66f;
        p.Ball(hx, hy, h * 0.17f, h * 0.14f, dk, lt, 0.18f, seed + 6, 0.4f);
        p.Ball(hx, hy - h * 0.06f, h * 0.18f, h * 0.06f, dk * 0.9f, lt * 0.9f, 0.2f, seed + 8);
        for (int side = -1; side <= 1; side += 2)
        {
            float ex = hx + side * h * 0.065f, ey = hy + h * 0.01f;
            p.Glow(ex, ey, h * 0.4f, eye, 0.5f);
            p.Glow(ex, ey, h * 0.12f, eye, 0.9f);
            p.Ellipse(ex, ey, h * 0.03f, h * 0.018f, Mix(eye, Vector3.One, 0.6f));
        }
        // The near arm, knuckles on the ground.
        p.Path(Pts(x + h * 0.38f, baseY - h * 0.6f, x + h * 0.56f, baseY - h * 0.35f, x + h * 0.54f, baseY - h * 0.1f), h * 0.22f, h * 0.17f, dk, lt);
        p.Ball(x + h * 0.54f, baseY - h * 0.08f, h * 0.14f, h * 0.11f, dk, lt, 0.25f, seed + 10);
    }

    /// <summary>
    /// The hollow king: a giant in dark plate under a crimson cape and an ermine collar, a gold crown on his helm,
    /// red embers behind the visor and a sword as long as a man. Pose 0 sits on the throne, 1 raises the sword
    /// in fury, 2 stands with it planted, 3 charges.
    /// </summary>
    static void King(Painting p, Mood m, float x, float baseY, float h, int pose, float face = 1)
    {
        var steel = T(m, 0x5A6274);
        var (sd, sl) = (steel.D * 0.7f, steel.L * 1.1f);
        var cape = T(m, 0xA01828);
        var gold = T(m, 0xE8B83A);
        var ember = C(0xFF3A1A);
        float sh = baseY - h * 0.72f;
        if (pose == 1 || pose == 3)
        {
            p.Glow(x, baseY - h * 0.5f, h * 1.1f, C(0xFF2010), 0.45f);
            p.Dots(40, (int)x, x - h * 0.8f, baseY - h * 1.2f, x + h * 0.8f, baseY, C(0xFF7A3A), 0.8f, 2f, 0.9f, glow: true);
        }
        p.Ellipse(x, baseY, h * 0.45f, h * 0.06f, Vector3.Zero, 0.45f, 3);
        // The cape, flaring behind him (blown back when charging).
        float flare = pose == 3 ? -face * h * 0.5f : 0;
        p.Poly(Pts(x - h * 0.2f, sh, x + h * 0.2f, sh, x + h * 0.36f + flare, baseY - h * 0.02f, x - h * 0.36f + flare, baseY - h * 0.02f),
            (px, py) => Mix(cape.D * 0.7f, cape.L, Sat(0.35f + 0.5f * MathF.Sin(px * 0.25f + Noise(py * 0.02f, 0, 3) * 4) * 0.5f + (px - x) / h * p.Light.X)));
        if (pose != 0)
            for (int side = -1; side <= 1; side += 2)
            {
                float step = pose == 3 ? side * h * 0.12f : 0;
                p.Stroke(x + side * h * 0.09f, baseY - h * 0.42f, x + side * h * 0.12f + step, baseY - h * 0.03f, h * 0.11f, h * 0.09f, sd, 1, sl);
                p.Ball(x + side * h * 0.12f + step + face * h * 0.02f, baseY - h * 0.02f, h * 0.07f, h * 0.03f, sd, sl);
            }
        else
            for (int side = -1; side <= 1; side += 2)
            {
                p.Stroke(x + side * h * 0.1f, baseY - h * 0.4f, x + side * h * 0.2f, baseY - h * 0.38f, h * 0.12f, h * 0.11f, sd, 1, sl);
                p.Stroke(x + side * h * 0.2f, baseY - h * 0.38f, x + side * h * 0.2f, baseY - h * 0.03f, h * 0.1f, h * 0.09f, sd, 1, sl);
            }
        // Torso, belt, and the ermine collar.
        p.Ball(x, baseY - h * 0.56f, h * 0.17f, h * 0.2f, sd, sl, 0.03f, 4, 0.2f);
        p.Stroke(x - h * 0.15f, baseY - h * 0.42f, x + h * 0.15f, baseY - h * 0.42f, h * 0.04f, h * 0.04f, gold.D, 1, gold.L);
        p.Stroke(x, baseY - h * 0.7f, x, baseY - h * 0.45f, h * 0.015f, h * 0.015f, gold.L, 0.8f);
        p.Ball(x, sh + h * 0.01f, h * 0.2f, h * 0.06f, C(0xA8A49C) * m.Amb, C(0xFFFCF4) * m.Amb, 0.1f, 6);
        p.Dots(7, 3, x - h * 0.16f, sh - h * 0.01f, x + h * 0.16f, sh + h * 0.03f, C(0x101010), 0.8f, 1.2f);
        // The sword arm and the sword.
        Vector2 hand, tip;
        if (pose == 1) { hand = new Vector2(x + face * h * 0.16f, sh - h * 0.2f); tip = hand + new Vector2(-face * 0.25f, -1) * h * 0.75f; }
        else if (pose == 3) { hand = new Vector2(x + face * h * 0.28f, baseY - h * 0.5f); tip = hand + new Vector2(face, 0.15f) * h * 0.8f; }
        else { hand = new Vector2(x + face * h * 0.24f, baseY - h * 0.4f); tip = new Vector2(hand.X + face * h * 0.05f, baseY + h * 0.02f); }
        var bladeStart = hand + Vector2.Normalize(tip - hand) * h * 0.06f;
        if (pose == 2 || pose == 0) { var t0 = tip; tip = hand + Vector2.Normalize(hand - t0) * h * 0.18f; (bladeStart, tip) = (t0, hand); }
        p.Stroke(bladeStart.X, bladeStart.Y, tip.X, tip.Y, h * 0.06f, h * 0.035f, C(0x6A7486) * m.Amb, 1, C(0xF0F4FF));
        if (pose == 2 || pose == 0)
        {
            p.Stroke(hand.X - h * 0.07f, hand.Y + h * 0.04f, hand.X + h * 0.07f, hand.Y + h * 0.04f, h * 0.03f, h * 0.03f, gold.D, 1, gold.L);
            p.Stroke(hand.X, hand.Y + h * 0.04f, hand.X, hand.Y - h * 0.1f, h * 0.03f, h * 0.03f, C(0x3A2018));
        }
        else
        {
            var dir = Vector2.Normalize(tip - hand); var perp = new Vector2(-dir.Y, dir.X) * h * 0.08f;
            p.Stroke(hand.X - perp.X, hand.Y - perp.Y, hand.X + perp.X, hand.Y + perp.Y, h * 0.03f, h * 0.03f, gold.D, 1, gold.L);
            p.Glow(tip.X, tip.Y, h * 0.25f, C(0xFFE0D0), 0.5f);
        }
        p.Stroke(x + face * h * 0.17f, sh + h * 0.02f, hand.X, hand.Y, h * 0.1f, h * 0.08f, sd, 1, sl);
        p.Stroke(x - face * h * 0.17f, sh + h * 0.02f, x - face * h * 0.25f, baseY - h * 0.38f, h * 0.1f, h * 0.08f, sd * 0.8f, 1, sl * 0.8f);
        for (int side = -1; side <= 1; side += 2)
            p.Ball(x + side * h * 0.17f, sh + h * 0.02f, h * 0.09f, h * 0.07f, sd, sl, 0.05f, 8, 0.2f);
        // The helm, visor and the embers behind it.
        float hy = sh - h * 0.09f;
        p.Ball(x, hy, h * 0.1f, h * 0.11f, sd, sl, 0, 2, 0.15f);
        p.Stroke(x - h * 0.07f, hy + h * 0.01f, x + h * 0.07f, hy + h * 0.01f, h * 0.025f, h * 0.025f, C(0x08080C));
        for (int side = -1; side <= 1; side += 2)
        {
            p.Glow(x + side * h * 0.035f, hy + h * 0.01f, h * 0.3f, ember, 0.45f);
            p.Ellipse(x + side * h * 0.035f, hy + h * 0.01f, h * 0.014f, h * 0.008f, C(0xFFD0A0));
        }
        // The crown.
        float cy = hy - h * 0.08f, cw = h * 0.09f;
        p.Poly(Pts(x - cw, cy + h * 0.03f, x - cw, cy - h * 0.04f, x - cw * 0.6f, cy - h * 0.01f, x - cw * 0.3f, cy - h * 0.06f, x, cy - h * 0.015f,
            x + cw * 0.3f, cy - h * 0.06f, x + cw * 0.6f, cy - h * 0.01f, x + cw, cy - h * 0.04f, x + cw, cy + h * 0.03f),
            (px, py) => Mix(gold.D, gold.L, Sat(0.4f + (px - x) / cw * p.Light.X * 0.6f + (cy - py) / (h * 0.06f) * 0.4f)));
        p.Ellipse(x, cy + h * 0.005f, h * 0.012f, h * 0.012f, C(0xE02040));
        p.Glow(x - cw * 0.3f, cy - h * 0.05f, h * 0.08f, C(0xFFF0C0), 0.6f);
        if (pose == 3)
            for (int i = 0; i < 9; i++)
            {
                float ly = baseY - h * (0.1f + i * 0.1f);
                p.Stroke(x - face * h * 0.4f, ly, x - face * h * (0.9f + (i % 3) * 0.2f), ly, 2, 0.5f, C(0xFFD0C0), 0.4f);
            }
    }

    /// <summary>A dragon on the wing, s across, its fire breath streaming ahead if asked.</summary>
    static void Dragon(Painting p, Mood m, float x, float y, float s, float face, bool fire, uint hide = 0x7A2A24)
    {
        var (d, l) = T(m, hide);
        var mem = T(m, Pack(C(hide) * 1.25f));
        Vector2 P(float u, float v) => new(x + u * s * face, y + v * s);
        // Far wing, darker.
        p.Poly(new[] { P(-0.05f, -0.05f), P(0.15f, -0.55f), P(0.35f, -0.62f), P(0.28f, -0.35f), P(0.2f, -0.2f), P(0.08f, 0.0f) }, (px, py) => mem.D * 0.7f);
        var body = new[] { P(0.42f, -0.12f), P(0.3f, -0.05f), P(0.12f, 0), P(-0.1f, 0.02f), P(-0.3f, 0.06f), P(-0.5f, 0.02f), P(-0.68f, 0.1f), P(-0.8f, 0.04f) };
        p.Path(body, s * 0.12f, s * 0.015f, d, l);
        p.Ball(P(0.02f, 0.01f).X, P(0.02f, 0.01f).Y, s * 0.13f, s * 0.08f, d, l, 0.05f, 3);
        p.Path(new[] { P(0.12f, 0), P(0.28f, -0.08f), P(0.4f, -0.12f) }, s * 0.07f, s * 0.05f, d, l);
        var head = P(0.47f, -0.13f);
        p.Ball(head.X, head.Y, s * 0.06f, s * 0.04f, d, l, 0.1f, 5);
        p.Poly(new[] { P(0.48f, -0.15f), P(0.6f, -0.12f), P(0.58f, -0.1f), P(0.48f, -0.1f) }, d);
        p.Stroke(P(0.45f, -0.16f).X, P(0.45f, -0.16f).Y, P(0.38f, -0.24f).X, P(0.38f, -0.24f).Y, s * 0.015f, 0.5f, l);
        p.Stroke(P(0.43f, -0.15f).X, P(0.43f, -0.15f).Y, P(0.34f, -0.21f).X, P(0.34f, -0.21f).Y, s * 0.013f, 0.5f, l);
        var eye = P(0.49f, -0.14f);
        p.Glow(eye.X, eye.Y, s * 0.06f, C(0xFFD040), 0.8f);
        // Near wing with its bones.
        var wing = new[] { P(0, -0.02f), P(-0.05f, -0.5f), P(0.1f, -0.75f), P(0.05f, -0.45f), P(-0.15f, -0.48f), P(-0.3f, -0.2f), P(-0.15f, 0.02f) };
        p.Poly(wing, (px, py) => Mix(mem.D, mem.L, Sat(0.4f + Fbm(px * 0.05f, py * 0.05f, 4, 2) * 0.4f - (py - y) / s * 0.4f)), 0.96f);
        foreach (var b in new[] { P(-0.05f, -0.5f), P(0.1f, -0.75f), P(-0.15f, -0.48f), P(-0.3f, -0.2f) })
            p.Stroke(P(0, -0.02f).X, P(0, -0.02f).Y, b.X, b.Y, s * 0.02f, s * 0.006f, d * 0.8f);
        if (fire)
        {
            var mouth = P(0.6f, -0.11f);
            p.Glow(mouth.X + face * s * 0.35f, mouth.Y + s * 0.08f, s * 0.6f, C(0xFF6A20), 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                var c = Mix(C(0xFFF0A0), C(0xE8401A), t);
                p.Ellipse(mouth.X + face * s * (0.08f + t * 0.5f), mouth.Y + s * t * 0.12f, s * (0.04f + t * 0.1f), s * (0.03f + t * 0.06f), c, 0.85f - t * 0.4f, 3);
            }
        }
    }

    /// <summary>A cottage with its foot at baseY: walls (half-timbered in style 1, stone in 2), a roof, windows (lit at night) and a chimney.</summary>
    static void House(Painting p, Mood m, float x, float baseY, float w, float h, uint wall, uint roof, int style, bool lit, int seed)
    {
        var (wd, wl) = T(m, wall);
        var (rd, rl) = T(m, roof);
        bool lightLeft = p.Light.X < 0;
        p.Ellipse(x, baseY + 1, w * 0.7f, w * 0.08f, Vector3.Zero, 0.3f, 2);
        // Chimney first, behind the roof.
        float chx = x + w * 0.25f;
        p.Poly(Pts(chx - w * 0.06f, baseY - h - w * 0.45f, chx + w * 0.06f, baseY - h - w * 0.45f, chx + w * 0.06f, baseY - h, chx - w * 0.06f, baseY - h), T(m, 0x7A5A4A).D);
        var smoke = Mix(C(0xC8C8D0), m.Haze, 0.4f);
        for (int i = 0; i < 6; i++)
            p.Ball(chx + i * w * 0.07f + MathF.Sin(i) * 3, baseY - h - w * 0.5f - i * w * 0.12f, w * (0.05f + i * 0.02f), w * (0.04f + i * 0.015f), smoke * 0.7f, smoke, 0.3f, seed + i, alpha: 0.5f - i * 0.07f);
        p.Poly(Pts(x - w / 2, baseY, x - w / 2, baseY - h, x + w / 2, baseY - h, x + w / 2, baseY), (px, py) =>
        {
            float tex = Fbm(px * 0.15f, py * 0.15f, seed, 3);
            if (style == 2) tex = (Noise(px * 0.18f + MathF.Floor(py / 6) * 0.5f, py / 6, seed) > 0.85f ? 0.2f : tex) * 0.9f + 0.1f * ((py % 6) < 1 ? 0 : 1);
            float side = (px - x) / (w / 2) * (lightLeft ? -1 : 1);
            return Mix(wd, wl, Sat(0.55f + side * 0.15f + (tex - 0.5f) * 0.4f));
        });
        if (style == 1)
        {
            var beam = C(0x3A2418) * m.Amb;
            p.Stroke(x - w / 2, baseY - h * 0.5f, x + w / 2, baseY - h * 0.5f, 2.2f, 2.2f, beam);
            for (int i = 0; i <= 4; i++) p.Stroke(x - w / 2 + w * i / 4, baseY, x - w / 2 + w * i / 4, baseY - h, 2.2f, 2.2f, beam);
            p.Stroke(x - w / 2, baseY - h * 0.5f, x - w / 4, baseY - h, 1.8f, 1.8f, beam);
            p.Stroke(x + w / 2, baseY - h * 0.5f, x + w / 4, baseY - h, 1.8f, 1.8f, beam);
        }
        // The roof, its two slopes lit differently.
        float ry = baseY - h, peak = ry - w * 0.42f;
        p.Poly(Pts(x - w * 0.6f, ry + 2, x, peak, x + w * 0.6f, ry + 2), (px, py) =>
        {
            bool left = px < x;
            float shingle = ((py - peak) % 5) < 1.2f ? 0.75f : 1;
            float t = (left == lightLeft ? 0.75f : 0.3f) + (Noise(px * 0.2f, py * 0.4f, seed) - 0.5f) * 0.3f;
            return Mix(rd, rl, Sat(t)) * shingle;
        });
        // Door and windows.
        var glass = lit ? C(0xFFC86A) : Mix(C(0x2A3A5A), m.Horizon * 0.6f, 0.4f);
        p.Poly(Pts(x - w * 0.08f, baseY, x - w * 0.08f, baseY - h * 0.55f, x + w * 0.08f, baseY - h * 0.55f, x + w * 0.08f, baseY), T(m, 0x5A3A24).D * 1.2f);
        for (int side = -1; side <= 1; side += 2)
        {
            float wx = x + side * w * 0.28f, wy = baseY - h * 0.55f;
            p.Poly(Pts(wx - w * 0.08f, wy - h * 0.13f, wx + w * 0.08f, wy - h * 0.13f, wx + w * 0.08f, wy + h * 0.13f, wx - w * 0.08f, wy + h * 0.13f), glass);
            p.Stroke(wx, wy - h * 0.13f, wx, wy + h * 0.13f, 1.4f, 1.4f, C(0x3A2418) * m.Amb);
            p.Stroke(wx - w * 0.08f, wy, wx + w * 0.08f, wy, 1.4f, 1.4f, C(0x3A2418) * m.Amb);
            if (lit) p.Glow(wx, wy, w * 0.45f, C(0xFFA040), 0.45f);
            p.Stroke(wx - w * 0.1f, wy + h * 0.15f, wx + w * 0.1f, wy + h * 0.15f, 2.5f, 2.5f, T(m, 0x7A4A2A).L);
            p.Dots(4, seed + side, wx - w * 0.09f, wy + h * 0.12f, wx + w * 0.09f, wy + h * 0.15f, C(side < 0 ? 0xE84A6Au : 0xF0D040u) * m.Amb, 1.2f, 1.8f);
        }
        if (lit) p.Glow(x + w * 0.12f, baseY - h * 0.6f, w * 0.3f, C(0xFFB050), 0.6f);
    }

    /// <summary>A castle on its hill: a keep, two towers with pointed roofs and banners, a gate, and lit windows.</summary>
    static void Castle(Painting p, Mood m, float x, float baseY, float s, bool lit, int seed)
    {
        var (sd, sl) = T(m, 0x8A8A96);
        var (rd, rl) = T(m, 0x3A3A5A);
        bool lightLeft = p.Light.X < 0;
        Func<float, float, Vector3> Stone(float cx, float hw) => (px, py) =>
        {
            float block = ((py % 8) < 1 || ((px + MathF.Floor(py / 8) * 6) % 12) < 1) ? 0.78f : 1;
            float side = (px - cx) / hw * (lightLeft ? -1 : 1);
            return Mix(sd, sl, Sat(0.5f + side * 0.35f + (Fbm(px * 0.1f, py * 0.1f, seed, 3) - 0.5f) * 0.4f)) * block;
        };
        void Block(float cx, float hw, float top, bool crenel)
        {
            p.Poly(Pts(cx - hw, baseY, cx - hw, top, cx + hw, top, cx + hw, baseY), Stone(cx, hw));
            if (crenel)
                for (float bx = cx - hw; bx < cx + hw - 1; bx += s * 0.06f)
                    p.Poly(Pts(bx, top, bx, top - s * 0.04f, bx + s * 0.035f, top - s * 0.04f, bx + s * 0.035f, top), Stone(cx, hw));
        }
        void Tower(float cx, float hw, float top)
        {
            Block(cx, hw, top, false);
            p.Poly(Pts(cx - hw * 1.25f, top + 1, cx, top - hw * 2.6f, cx + hw * 1.25f, top + 1), (px, py) => Mix(rd, rl, (px < cx) == lightLeft ? 0.75f : 0.25f));
            float fx = cx, fy = top - hw * 2.6f;
            p.Stroke(fx, fy, fx, fy - s * 0.1f, 1.5f, 1.2f, C(0x2A2A2A));
            p.Poly(Pts(fx, fy - s * 0.1f, fx + s * 0.08f, fy - s * 0.085f, fx, fy - s * 0.065f), T(m, 0xC02838).L);
            for (int i = 0; i < 2; i++)
            {
                float wy = top + (baseY - top) * (0.25f + i * 0.3f);
                p.Ellipse(cx, wy, hw * 0.18f, hw * 0.3f, lit ? C(0xFFC060) : C(0x101018));
                if (lit) p.Glow(cx, wy, hw * 1.4f, C(0xFFA040), 0.4f);
            }
        }
        Block(x, s * 0.45f, baseY - s * 0.45f, true);
        Tower(x - s * 0.45f, s * 0.1f, baseY - s * 0.75f);
        Tower(x + s * 0.45f, s * 0.1f, baseY - s * 0.7f);
        Block(x, s * 0.15f, baseY - s * 0.8f, true);
        Tower(x + s * 0.05f, s * 0.07f, baseY - s * 1.05f);
        p.Poly(Pts(x - s * 0.08f, baseY, x - s * 0.08f, baseY - s * 0.15f, x, baseY - s * 0.22f, x + s * 0.08f, baseY - s * 0.15f, x + s * 0.08f, baseY), C(0x0C0A10));
        if (lit) p.Glow(x, baseY - s * 0.08f, s * 0.2f, C(0xFF9040), 0.3f);
        for (int i = 0; i < 6; i++)
        {
            float wx = x - s * 0.35f + i * s * 0.14f, wy = baseY - s * 0.32f;
            if (Math.Abs(wx - x) < s * 0.12f) continue;
            p.Ellipse(wx, wy, s * 0.012f, s * 0.025f, lit && i % 2 == 0 ? C(0xFFC060) : C(0x101018));
        }
    }

    /// <summary>A campfire at (x, y): logs, embers, layered flames and sparks, and a pool of warm light on the ground.</summary>
    static void Fire(Painting p, float x, float y, float s, int seed)
    {
        p.Glow(x, y - s, s * 9, C(0xFF8A3A), 0.45f);
        p.Glow(x, y, s * 6, C(0xFF7A2A), 0.5f, 0.35f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * MathF.PI / 3;
            p.Ball(x + MathF.Cos(a) * s * 1.3f, y + MathF.Sin(a) * s * 0.4f, s * 0.35f, s * 0.28f, C(0x4A4448), C(0x9A9090), 0.2f, seed + i);
        }
        p.Stroke(x - s * 1.1f, y + s * 0.1f, x + s * 1.0f, y - s * 0.3f, s * 0.35f, s * 0.3f, C(0x3A2418), 1, C(0x8A5A3A));
        p.Stroke(x + s * 1.1f, y + s * 0.1f, x - s * 0.9f, y - s * 0.35f, s * 0.35f, s * 0.3f, C(0x3A2418), 1, C(0x8A5A3A));
        p.Ellipse(x, y - s * 0.1f, s * 0.8f, s * 0.25f, C(0xFF6020), 0.9f, 2);
        var rng = new Random(seed);
        foreach (var (col, sc) in new[] { (0xD8401Au, 1f), (0xF88A2Au, 0.75f), (0xFFD060u, 0.5f), (0xFFF4D0u, 0.28f) })
            for (int i = 0; i < 3; i++)
            {
                float ox = (i - 1) * s * 0.4f * sc, hh = s * (2.2f + rng.NextSingle()) * sc;
                p.Poly(Pts(x + ox - s * 0.45f * sc, y - s * 0.1f, x + ox + (rng.NextSingle() - 0.5f) * s * 0.4f, y - hh, x + ox + s * 0.45f * sc, y - s * 0.1f), C(col), 0.85f);
            }
        p.Dots(18, seed, x - s * 1.5f, y - s * 6, x + s * 1.5f, y - s * 2.5f, C(0xFFB050), 0.5f, 1.1f, 1, glow: true);
    }

    /// <summary>
    /// A torchlit hall seen down its length: a stone back wall, a tiled floor running to the far end,
    /// pillars receding on both sides with torches (or crypt lanterns) and dust in the air.
    /// </summary>
    static void Hall(Painting p, int seed, bool crypt, float vy = 260, bool banners = true)
    {
        _indoors = true;
        var stone = crypt ? C(0x3A3A44) : C(0x4E4648);
        var warm = crypt ? C(0x6AE0B0) : C(0xFF9A40);
        p.Light = new Vector2(0, -1);
        p.Shape(0, 0, SW, SH, (_, _) => 1, (x, y) =>
        {
            if (y > vy)
            {
                float z = 70 / (y - vy + 6);
                float wx = (x - 320) * z / 70, wz = z;
                float tile = ((wx * 3) % 1 + 1) % 1 < 0.06f || ((wz * 2) % 1 + 1) % 1 < 0.08f ? 0.6f : 1;
                float light = 0.25f + 0.55f * Sat(1 - MathF.Abs(x - 320) / 400) * Sat((y - vy) / 220);
                return stone * (0.55f + Fbm(x * 0.04f, y * 0.06f, seed, 3) * 0.5f) * tile * light;
            }
            float row = MathF.Floor(y / 16);
            float bx = (x + row * 13) / 30;
            float mortar = (bx % 1) < 0.07f || (y % 16) < 1.5f ? 0.55f : 1;
            float dark = 0.2f + 0.5f * Smooth(0, vy, y);
            return stone * (0.6f + Fbm(x * 0.05f, y * 0.05f, seed + 1, 3) * 0.6f) * mortar * dark;
        });
        p.Glow(320, vy - 20, 260, warm * 0.6f, 0.35f, 0.7f);
        for (int i = 3; i >= 0; i--)
        {
            float d = 1 / (1 + i * 0.75f);
            float floorY = vy + 210 * d, topY = vy - 330 * d, pw = 46 * d;
            for (int side = -1; side <= 1; side += 2)
            {
                float px0 = 320 + side * 300 * d;
                float lightAmt = 0.5f + 0.5f * d;
                p.Poly(Pts(px0 - pw / 2, floorY, px0 - pw / 2, topY, px0 + pw / 2, topY, px0 + pw / 2, floorY), (x, y) =>
                {
                    float u = (x - px0) / (pw / 2);
                    float shade = Sat(0.25f + 0.75f * (1 - u * u) - u * side * 0.35f);
                    return stone * 1.3f * shade * lightAmt * (0.75f + Fbm(x * 0.1f, y * 0.03f, seed + i, 3) * 0.5f);
                });
                p.Poly(Pts(px0 - pw * 0.7f, floorY, px0 - pw * 0.7f, floorY - 14 * d, px0 + pw * 0.7f, floorY - 14 * d, px0 + pw * 0.7f, floorY), stone * 0.9f * lightAmt);
                float ty = vy - 80 * d, tx = px0 - side * pw * 0.6f;
                if (banners && !crypt && i < 3)
                {
                    float bxx = px0 - side * pw * 1.6f;
                    p.Poly(Pts(bxx - 14 * d, topY + 30 * d, bxx + 14 * d, topY + 30 * d, bxx + 14 * d, ty - 10 * d, bxx, ty + 6 * d, bxx - 14 * d, ty - 10 * d),
                        (x, y) => Mix(C(0x4A0810), C(0xA01828), Sat(0.4f + MathF.Sin(x * 0.4f) * 0.3f)) * lightAmt);
                    p.Stroke(bxx - 14 * d, topY + 34 * d, bxx + 14 * d, topY + 34 * d, 3 * d, 3 * d, C(0xC89A30) * lightAmt);
                }
                p.Glow(tx, ty, 120 * d, warm, 0.55f);
                if (crypt)
                {
                    p.Ball(tx, ty, 5 * d, 6 * d, warm * 0.6f, Mix(warm, Vector3.One, 0.5f));
                    p.Glow(tx, ty, 30 * d, warm, 0.8f);
                }
                else Fire(p, tx, ty, 3.2f * d, seed + i * 10 + side);
            }
        }
        if (crypt)
            for (int i = 0; i < 8; i++)
            {
                float cx = i % 2 == 0 ? 10 + i * 6 : 630 - i * 6;
                p.Stroke(cx, 0, cx + (i % 2 == 0 ? 60 : -60), 40 + i * 6, 0.8f, 0.6f, C(0xD8D8E0), 0.35f);
            }
        p.Dots(70, seed + 3, 40, 40, 600, vy + 120, warm * 0.8f, 0.4f, 1.0f, 0.5f);
    }

    static void Chest(Painting p, float x, float baseY, float s, bool open)
    {
        p.Glow(x, baseY - s * 0.6f, s * 3, C(0xFFC040), open ? 0.6f : 0.25f);
        p.Poly(Pts(x - s, baseY, x - s, baseY - s * 0.7f, x + s, baseY - s * 0.7f, x + s, baseY), (px, py) => Mix(C(0x3A2010), C(0x8A5A2A), Sat(0.5f + (px - x) / s * 0.3f)));
        p.Stroke(x - s, baseY - s * 0.35f, x + s, baseY - s * 0.35f, s * 0.12f, s * 0.12f, C(0xC89A30));
        if (open)
        {
            p.Poly(Pts(x - s, baseY - s * 0.7f, x - s * 0.9f, baseY - s * 1.5f, x + s * 0.9f, baseY - s * 1.5f, x + s, baseY - s * 0.7f), C(0x5A3418));
            p.Dots(40, 5, x - s * 0.9f, baseY - s * 0.95f, x + s * 0.9f, baseY - s * 0.65f, C(0xFFD040), s * 0.08f, s * 0.15f, 1, glow: false);
            p.Glow(x, baseY - s * 0.85f, s * 1.5f, C(0xFFE080), 0.7f);
        }
        else p.Ball(x, baseY - s * 0.8f, s, s * 0.25f, C(0x3A2010), C(0x9A6A3A));
    }

    static void Skeleton(Painting p, float x, float baseY, float h, int seed, float face = 1)
    {
        var bone = C(0xD8D0BC); var dark = C(0x6A6458);
        p.Ellipse(x, baseY, h * 0.18f, h * 0.04f, Vector3.Zero, 0.35f, 1.5f);
        for (int side = -1; side <= 1; side += 2)
            p.Stroke(x + side * h * 0.05f, baseY - h * 0.45f, x + side * h * 0.07f, baseY, h * 0.04f, h * 0.035f, dark, 1, bone);
        p.Stroke(x, baseY - h * 0.45f, x, baseY - h * 0.75f, h * 0.035f, h * 0.035f, dark, 1, bone);
        for (int i = 0; i < 4; i++)
            p.Stroke(x - h * 0.1f, baseY - h * (0.55f + i * 0.05f), x + h * 0.1f, baseY - h * (0.55f + i * 0.05f), h * 0.025f, h * 0.025f, dark, 1, bone);
        p.Stroke(x - h * 0.12f, baseY - h * 0.74f, x - h * 0.2f, baseY - h * 0.45f, h * 0.035f, h * 0.03f, dark, 1, bone);
        p.Stroke(x + h * 0.12f, baseY - h * 0.74f, x + face * h * 0.28f, baseY - h * 0.9f, h * 0.035f, h * 0.03f, dark, 1, bone);
        p.Stroke(x + face * h * 0.28f, baseY - h * 0.9f, x + face * h * 0.4f, baseY - h * 1.15f, h * 0.07f, h * 0.05f, C(0x4A3020), 1, C(0x8A6040));
        p.Ball(x, baseY - h * 0.86f, h * 0.1f, h * 0.1f, dark, bone, 0, seed);
        for (int side = -1; side <= 1; side += 2)
        {
            p.Ellipse(x + side * h * 0.035f, baseY - h * 0.86f, h * 0.025f, h * 0.03f, C(0x101010));
            p.Glow(x + side * h * 0.035f, baseY - h * 0.86f, h * 0.06f, C(0x60E0FF), 0.6f);
        }
    }

    static void Slime(Painting p, float x, float baseY, float s, uint col)
    {
        var c = C(col);
        p.Glow(x, baseY - s * 0.4f, s * 2.2f, c, 0.35f);
        p.Ball(x, baseY - s * 0.45f, s, s * 0.6f, c * 0.45f, Mix(c, Vector3.One, 0.3f), 0, 2, 0.05f, 0.9f);
        p.Ellipse(x - s * 0.35f, baseY - s * 0.75f, s * 0.2f, s * 0.12f, Vector3.One, 0.7f);
        p.Ellipse(x - s * 0.25f, baseY - s * 0.45f, s * 0.08f, s * 0.12f, C(0x101010));
        p.Ellipse(x + s * 0.25f, baseY - s * 0.45f, s * 0.08f, s * 0.12f, C(0x101010));
    }

    static void Waystone(Painting p, Mood m, float x, float baseY, float h)
    {
        var (d, l) = T(m, 0x8A8C98);
        var rune = C(0x7ADFFF);
        p.Glow(x, baseY - h * 0.55f, h * 1.6f, rune, 0.4f);
        p.Ellipse(x, baseY, h * 0.35f, h * 0.06f, Vector3.Zero, 0.4f, 2);
        p.Poly(Pts(x - h * 0.2f, baseY, x - h * 0.17f, baseY - h * 0.8f, x - h * 0.04f, baseY - h, x + h * 0.16f, baseY - h * 0.85f, x + h * 0.2f, baseY),
            (px, py) => Mix(d, l, Sat(0.5f + (px - x) / (h * 0.2f) * p.Light.X * 0.5f + (Fbm(px * 0.1f, py * 0.1f, 4, 3) - 0.5f) * 0.6f)));
        p.Path(Pts(x - h * 0.06f, baseY - h * 0.35f, x, baseY - h * 0.6f, x + h * 0.06f, baseY - h * 0.35f, x - h * 0.05f, baseY - h * 0.48f, x + h * 0.05f, baseY - h * 0.48f), 2.4f, 2.4f, Mix(rune, Vector3.One, 0.4f));
        p.Glow(x, baseY - h * 0.47f, h * 0.35f, rune, 0.8f);
        p.Dots(14, 9, x - h * 0.5f, baseY - h * 1.2f, x + h * 0.5f, baseY - h * 0.2f, rune, 0.6f, 1.3f, 1, glow: true);
    }

    static void Animal(Painting p, Mood m, float x, float baseY, float s, int kind, float face = 1, int seed = 1)
    {
        // kind 0 cow, 1 sheep, 2 deer, 3 horse
        uint body = kind switch { 0 => 0xF0EEE8, 1 => 0xF4F0E4, 2 => 0xA8703A, _ => 0x6A4028 };
        var (d, l) = T(m, body);
        var leg = T(m, kind == 1 ? 0x3A3030u : body);
        p.Ellipse(x, baseY, s * 0.6f, s * 0.08f, Vector3.Zero, 0.3f, 1.5f);
        for (int i = 0; i < 4; i++)
        {
            float lx = x + (i < 2 ? -0.32f : 0.3f) * s + (i % 2) * s * 0.06f;
            p.Stroke(lx, baseY - s * 0.35f, lx, baseY, s * 0.08f, s * 0.06f, leg.D, 1, leg.L);
        }
        if (kind == 1) p.Ball(x, baseY - s * 0.5f, s * 0.5f, s * 0.3f, d, l, 0.12f, seed, 0.4f);
        else p.Ball(x, baseY - s * 0.5f, s * 0.48f, s * 0.24f, d, l, 0.02f, seed, 0.15f);
        if (kind == 0)
        {
            p.Ellipse(x - s * 0.1f, baseY - s * 0.55f, s * 0.15f, s * 0.12f, C(0x2A2420) * m.Amb, 0.95f);
            p.Ellipse(x + s * 0.25f, baseY - s * 0.45f, s * 0.1f, s * 0.09f, C(0x2A2420) * m.Amb, 0.95f);
        }
        float hx = x + face * s * 0.55f, hy = baseY - s * (kind is 2 or 3 ? 0.9f : 0.62f);
        p.Stroke(x + face * s * 0.35f, baseY - s * 0.6f, hx, hy, s * 0.18f, s * 0.12f, kind == 1 ? leg.D : d, 1, kind == 1 ? leg.L : l);
        p.Ball(hx + face * s * 0.05f, hy, s * 0.13f, s * 0.1f, kind == 1 ? leg.D : d, kind == 1 ? leg.L : l, 0, seed + 1);
        if (kind == 2)
            for (int side = -1; side <= 1; side += 2)
                p.Path(Pts(hx, hy - s * 0.08f, hx + side * s * 0.1f, hy - s * 0.3f, hx + side * s * 0.05f, hy - s * 0.42f), s * 0.03f, s * 0.015f, T(m, 0xD8C8A8).L);
        if (kind == 3) p.Stroke(hx - face * s * 0.1f, hy - s * 0.05f, x + face * s * 0.2f, baseY - s * 0.7f, s * 0.06f, s * 0.04f, C(0x201410) * m.Amb);
    }
}
