using Microsoft.Xna.Framework;
using static Highmeadow.Art.Painting;

namespace Highmeadow.Art;

/// <summary>
/// The loading screen's gallery: over fifty painted scenes of the valley, each with its name. A few kinds
/// of scene (vistas, lakes, villages, farms, groves, marshes, campfires, castles, halls and their bosses,
/// dragons, storms) are painted in different hours, seasons and lands.
/// </summary>
public static partial class Paintings
{
    public static readonly (string Name, Action<Painting> Paint)[] All =
    {
        ("Dawn over Highmeadow", p => Vista(p, Hour.Dawn, Season.Spring, Kind.Oak, 1, 11)),
        ("High Summer", p => Vista(p, Hour.Noon, Season.Summer, Kind.Oak, 2, 12)),
        ("The Long Golden Hour", p => Vista(p, Hour.Golden, Season.Summer, Kind.Birch, 3, 13)),
        ("First Frost", p => Vista(p, Hour.Morning, Season.Winter, Kind.Pine, 4, 14)),
        ("Pinewood Morning", p => Vista(p, Hour.Morning, Season.Summer, Kind.Pine, 4, 15)),
        ("Moonrise over the Valley", p => Vista(p, Hour.Night, Season.Fall, Kind.Pine, 5, 16)),
        ("The Peaks at Dusk", p => Vista(p, Hour.Dusk, Season.Spring, Kind.Pine, 7, 17)),
        ("Autumn on the Terraces", p => Vista(p, Hour.Golden, Season.Fall, Kind.Oak, 2, 18)),
        ("Lake of Mirrors", p => Lake(p, Hour.Dawn, Season.Summer, Kind.Pine, 0, 21)),
        ("The Quiet Pier", p => Lake(p, Hour.Golden, Season.Fall, Kind.Birch, 1, 22)),
        ("Night Fishing", p => Lake(p, Hour.Night, Season.Summer, Kind.Pine, 2, 23)),
        ("Noon on the Water", p => Lake(p, Hour.Noon, Season.Spring, Kind.Oak, 3, 24)),
        ("Blossom Season", p => Grove(p, Hour.Morning, Kind.Cherry, 0, 31)),
        ("Petals on the Wind", p => Grove(p, Hour.Golden, Kind.Cherry, 1, 32)),
        ("The Red Maples", p => Grove(p, Hour.Morning, Kind.Maple, 0, 33)),
        ("Maple Wood at Dusk", p => Grove(p, Hour.Dusk, Kind.Maple, 1, 34)),
        ("Willow Marsh", p => Marsh(p, Hour.Dawn, 41)),
        ("Fireflies on the Marsh", p => Marsh(p, Hour.Night, 42)),
        ("Mist in the Reeds", p => Marsh(p, Hour.Morning, 43)),
        ("Evening in the Village", p => Village(p, Hour.Dusk, Season.Summer, 1, 51)),
        ("Market Morning", p => Village(p, Hour.Morning, Season.Spring, 0, 52)),
        ("Snow on the Rooftops", p => Village(p, Hour.Night, Season.Winter, 2, 53)),
        ("Neighbours", p => Village(p, Hour.Golden, Season.Fall, 1, 54)),
        ("Lantern Night", p => Village(p, Hour.Night, Season.Summer, 0, 55)),
        ("Seed Time", p => Farm(p, Hour.Morning, Season.Spring, 0, 61)),
        ("Harvest Moon", p => Farm(p, Hour.Night, Season.Fall, 1, 62)),
        ("Rows of Gold", p => Farm(p, Hour.Golden, Season.Summer, 2, 63)),
        ("Rain on the Fields", p => Storm(p, false, 71)),
        ("The Storm Rolls In", p => Storm(p, true, 72)),
        ("Campfire Supper", p => Campfire(p, 0, 81)),
        ("Stories by the Fire", p => Campfire(p, 1, 82)),
        ("A Fire in the Snow", p => Campfire(p, 2, 83)),
        ("The Cabin in Winter", p => Winter(p, false, 91)),
        ("Christmas Eve", p => Winter(p, true, 92)),
        ("Castle on the Hill", p => CastleView(p, Hour.Night, 101)),
        ("The Ruin at Sunset", p => CastleView(p, Hour.Golden, 102)),
        ("Thunder over the Keep", p => CastleView(p, Hour.Storm, 103)),
        ("The Crypt in the Fog", p => Crypt(p, 104)),
        ("The Golem Wakes", p => GolemHall(p, 0, 111)),
        ("Eyes in the Dark", p => GolemHall(p, 1, 112)),
        ("The Mossy Guardian", p => GolemHall(p, 2, 113)),
        ("The Great Chest", p => GolemHall(p, 3, 114)),
        ("The Hollow King", p => KingHall(p, 0, 121)),
        ("The King's Wrath", p => KingHall(p, 1, 122)),
        ("Face the Throne", p => KingHall(p, 2, 123)),
        ("The Charge", p => KingHall(p, 3, 124)),
        ("Rattling Bones", p => Bones(p, 125)),
        ("Dragon over the Peaks", p => DragonView(p, Hour.Golden, 0, 131)),
        ("Wings at Dusk", p => DragonView(p, Hour.Dusk, 1, 132)),
        ("Dragonfire", p => DragonView(p, Hour.Night, 2, 133)),
        ("The Waystone", p => Vista(p, Hour.Dusk, Season.Fall, Kind.Birch, 5, 141)),
        ("The Merchant's Road", p => Merchant(p, 142)),
        ("Into the Quarry", p => Quarry(p, 143)),
        ("The Hero's Rest", p => Vista(p, Hour.Golden, Season.Spring, Kind.Oak, 6, 144)),
        ("Starry Meadow", p => Vista(p, Hour.Night, Season.Summer, Kind.Birch, 0, 145)),
        ("Slimes at Midnight", p => Slimes(p, 146)),
        ("Sword in the Sunrise", p => Vista(p, Hour.Dawn, Season.Summer, Kind.Pine, 8, 147)),
        ("Under the Northern Lights", p => Aurora(p, 148)),
    };

    public static int Count => All.Length;

    /// <summary>Paints scene number which on a canvas w by h and returns its pixels.</summary>
    public static Color[] Paint(int which, int w, int h)
    {
        var p = new Painting(w, h);
        _mood = null; _indoors = false; _season = Season.Summer;
        int n = (which % Count + Count) % Count;
        All[n].Paint(p);
        // Outdoors, the scene is seen from under the trees; and everywhere, specks of light hang in the air.
        if (_mood != null && !_indoors) Framing(p, _mood, _season, n + 3);
        if (_indoors || _mood == null) p.Motes(50, n, C(0xFFB060), false);
        else if (_mood.Night) p.Motes(55, n, C(0xE4F07A), true);
        else p.Motes(70, n, Mix(_mood.Sun, Vector3.One, 0.5f), false);
        return p.Finish();
    }

    /// <summary>
    /// The open valley: far peaks, wooded hills and a meadow, with something in front: 1 the farmer looking
    /// out, 2 cows, 3 sheep, 4 deer, 5 a waystone, 6 the farmer resting under a tree, 7 a lone pine, 8 the farmer with a raised sword.
    /// </summary>
    static void Vista(Painting p, Hour hour, Season s, Kind k, int subject, int seed)
    {
        var m = MoodOf(hour);
        float hz = 250;
        Backdrop(p, m, seed, hz, 2, true);
        var (hd, hl) = T(m, s == Season.Winter ? 0xC8D4E0u : 0x4A7A3Au);
        var hills = p.Ridge(hz + 34, 46, 140, seed + 2, hd, hl, 0.1f, 0, m.Haze, 0.25f, 0.1f);
        Trees(p, m, s, new[] { k, Kind.Pine }, hills, 0, SW, 38, 16, 30, seed + 3);
        Trees(p, m, s, new[] { k, Kind.Pine }, x => hills(x) + 34, 0, SW, 30, 26, 44, seed + 8);
        p.Fog(hz + 60, 24, m.Haze, 0.18f, seed + 4);
        var ground = Meadow(p, m, s, 352, seed + 5, 20);
        Tree(p, m, s, k, 590, ground(590) + 40, 230, seed + 6);
        switch (subject)
        {
            case 1: Person(p, m, 250, 448, 120, FarmerLook with { Back = true }, 0.1f, -0.1f); break;
            case 2: Animal(p, m, 210, 420, 70, 0, 1, seed); Animal(p, m, 330, 400, 52, 0, -1, seed + 1); Animal(p, m, 120, 395, 46, 0, 1, seed + 2); break;
            case 3: for (int i = 0; i < 6; i++) Animal(p, m, 90 + i * 70 + (i % 2) * 20, 395 + (i % 3) * 18, 34 + (i % 3) * 8, 1, i % 2 == 0 ? 1 : -1, seed + i); break;
            case 4: Animal(p, m, 240, 410, 62, 2, 1, seed); Animal(p, m, 330, 392, 44, 2, -1, seed + 1); break;
            case 5: Waystone(p, m, 300, 430, 130); Person(p, m, 160, 450, 100, FarmerLook, 0, 0.5f, Lantern); break;
            case 6:
                Tree(p, m, s, Kind.Oak, 330, 420, 260, seed + 9);
                Person(p, m, 300, 452, 96, FarmerLook, 0.3f, 0.6f, None, -1);
                break;
            case 7: Tree(p, m, s, Kind.Pine, 300, 440, 240, seed + 9); break;
            case 8: Person(p, m, 280, 455, 130, FarmerLook with { Back = true }, -0.2f, 2.8f, Sword); break;
        }
        if (s == Season.Winter) p.Dots(220, seed + 9, 0, 0, SW, SH, Vector3.One * 0.95f, 0.8f, 2f, 0.8f);
    }

    /// <summary>A lake under the hills, mirroring them: 0 a boat, 1 the farmer fishing off the pier, 2 a lantern-lit night fisher, 3 ducks.</summary>
    static void Lake(Painting p, Hour hour, Season s, Kind k, int subject, int seed)
    {
        var m = MoodOf(hour);
        float hz = 236;
        Backdrop(p, m, seed, hz, 2, true);
        var (hd, hl) = T(m, 0x3A6A3A);
        var shore = p.Ridge(hz + 24, 30, 120, seed + 2, hd, hl, 0.1f, 0, m.Haze, 0.3f, 0.2f);
        Trees(p, m, s, new[] { k, Kind.Pine }, shore, 0, SW, 44, 18, 38, seed + 3, 6);
        float wl = 268;
        p.Water(wl, SH, Mix(m.Horizon, m.Shade, 0.5f) * 0.7f, 0.25f, seed, m.Sun * (m.Night ? 0.5f : 1));
        if (!m.Night) p.Glow(m.SunAt.X, wl + 40, 160, m.Sun, 0.25f, 0.25f);
        else p.Shape(m.SunAt.X - 30, wl, m.SunAt.X + 30, SH, (x, y) => Smooth(0.6f, 0.9f, Noise(x * 0.2f, y * 0.6f, seed)) * (1 - MathF.Abs(x - m.SunAt.X) / 30) * 0.6f, (_, _) => m.Sun, add: true);
        var (gd, gl) = T(m, s == Season.Fall ? 0x8A8A3Au : 0x4E8A34u);
        p.Ridge(452, 30, 160, seed + 7, gd, gl, 0, 0);
        for (int i = 0; i < 40; i++)
        {
            float rx = 20 + i * 15 + (i * 37 % 11);
            p.Stroke(rx, 440, rx + (i % 3 - 1) * 4, 400 - (i % 5) * 6, 2.2f, 0.6f, Mix(gd, gl, (i % 4) / 3f));
        }
        switch (subject)
        {
            case 0:
                {
                    var boat = T(m, 0x8A5A3A);
                    p.Poly(Pts(250, 330, 340, 330, 325, 345, 265, 345), (x, y) => Mix(boat.D, boat.L, Sat((345 - y) / 15)));
                    p.Poly(Pts(250, 348, 340, 348, 325, 360, 265, 360), boat.D * 0.5f, 0.5f);
                    p.Stroke(300, 330, 300, 270, 2, 1.5f, boat.D);
                    p.Poly(Pts(302, 274, 302, 326, 334, 326), T(m, 0xF0E8D8).L);
                    break;
                }
            case 1 or 2:
                {
                    var wood = T(m, 0x6A4A30);
                    p.Poly(Pts(330, 360, 640, 360, 640, 382, 330, 382), (x, y) => Mix(wood.D, wood.L, ((x / 14) % 1) < 0.1f ? 0.1f : 0.6f));
                    for (int i = 0; i < 6; i++) p.Stroke(340 + i * 55, 382, 340 + i * 55, 420, 7, 7, wood.D);
                    Person(p, m, 400, 362, 110, FarmerLook, 0.2f, 1.2f, Rod, -1);
                    if (subject == 2)
                    {
                        p.Glow(450, 350, 140, C(0xFFB050), 0.5f);
                        p.Ball(450, 352, 6, 8, C(0xFFA030), C(0xFFF0B0));
                    }
                    break;
                }
            default:
                for (int i = 0; i < 4; i++)
                {
                    float dx = 200 + i * 60, dy = 320 + (i % 2) * 20;
                    p.Ball(dx, dy, 12, 6, T(m, 0x7A5A3A).D, T(m, 0xA88A5A).L);
                    p.Ball(dx + 10, dy - 6, 5, 4.5f, T(m, 0x1A5A2A).D, T(m, 0x3A9A4A).L);
                    p.Ellipse(dx + 15, dy - 5, 3, 1.5f, C(0xF0A030));
                }
                break;
        }
    }

    /// <summary>A grove of cherry or maple trees around a winding path, light coming down through them and petals or leaves drifting.</summary>
    static void Grove(Painting p, Hour hour, Kind k, int subject, int seed)
    {
        var m = MoodOf(hour);
        var s = k == Kind.Maple ? Season.Fall : Season.Spring;
        float hz = 230;
        Backdrop(p, m, seed, hz, 1, false, 0.3f);
        var (hd, hl) = T(m, 0x5A8A3A);
        var far = p.Ridge(hz + 20, 30, 120, seed + 1, hd, hl, 0, 0, m.Haze, 0.4f);
        Trees(p, m, s, new[] { k }, far, 0, SW, 30, 30, 50, seed + 2);
        p.Fog(hz + 40, 20, m.Haze, 0.4f, seed);
        var ground = Meadow(p, m, s, 300, seed + 3, 10, false);
        var path = T(m, 0xB8946A);
        p.Shape(0, 300, SW, SH, (x, y) =>
        {
            float t = (y - 300) / 180f;
            float cx = 320 + MathF.Sin(t * 3 + 1) * 60 * (1 - t);
            float hw = 8 + t * 110;
            return Sat((hw - MathF.Abs(x - cx)) / 3);
        }, (x, y) => Mix(path.D, path.L, Fbm(x * 0.05f, y * 0.05f, seed, 3) * 0.6f + 0.3f));
        Trees(p, m, s, new[] { k }, ground, 0, 230, 4, 110, 170, seed + 4, 20);
        Trees(p, m, s, new[] { k }, ground, 420, SW, 4, 110, 170, seed + 5, 20);
        Tree(p, m, s, k, 40, 500, 330, seed + 6);
        Tree(p, m, s, k, 610, 510, 340, seed + 7);
        if (subject == 1) Villager(p, m, 300, 420, 100, 2, 1, Basket);
        else Person(p, m, 330, 430, 96, FarmerLook with { Back = true }, 0.05f, -0.05f);
        if (!m.Night) p.Rays(m.SunAt.X, m.SunAt.Y - 40, 600, m.Sun * 0.6f, 0.18f, seed + 8);
        var leaf = C(k == Kind.Maple ? 0xE8603Au : 0xF8B8D0u) * m.Amb;
        p.Dots(120, seed + 9, 0, 0, SW, SH, leaf, 1.2f, 2.6f, 0.9f);
    }

    /// <summary>A marsh of ponds and reeds under weeping willows, misty by day and full of fireflies at night.</summary>
    static void Marsh(Painting p, Hour hour, int seed)
    {
        var m = MoodOf(hour);
        float hz = 250;
        Backdrop(p, m, seed, hz, 1, false, 0.35f);
        var (hd, hl) = T(m, 0x3A5A3A);
        var far = p.Ridge(hz + 14, 18, 90, seed + 1, hd, hl, 0, 0, m.Haze, 0.35f);
        Trees(p, m, Season.Summer, new[] { Kind.Willow }, far, 0, SW, 16, 26, 40, seed + 2, 6);
        p.Water(272, SH, Mix(C(0x2A4A3A), m.Horizon, 0.3f), 0.3f, seed, m.Sun * 0.6f, 1.5f);
        var (gd, gl) = T(m, 0x4A6A30);
        var rng = new Random(seed);
        for (int i = 0; i < 3; i++)
        {
            float ix = 100 + i * 220 + rng.Next(-30, 30), iy = 330 + i % 2 * 50;
            p.Ball(ix, iy, 90, 16, gd, gl, 0.2f, seed + i);
            Tree(p, m, Season.Summer, Kind.Willow, ix + 10, iy - 2, 150 + i * 30, seed + 10 + i);
        }
        for (int i = 0; i < 220; i++)
        {
            float x = rng.NextSingle() * SW, y = 300 + MathF.Pow(rng.NextSingle(), 0.7f) * 180;
            float len = 10 + (y - 300) * 0.25f * rng.NextSingle();
            p.Stroke(x, y, x + (rng.NextSingle() - 0.5f) * 6, y - len, 1.6f, 0.4f, Mix(gd, gl, rng.NextSingle()), 0.9f);
            if (rng.NextSingle() < 0.12f) p.Ellipse(x, y - len, 1.6f, 3.5f, T(m, 0x6A4028).L);
        }
        p.Fog(300, 40, m.Haze, m.Night ? 0.3f : 0.6f, seed + 4);
        p.Fog(380, 40, m.Haze, m.Night ? 0.2f : 0.4f, seed + 5);
        if (m.Night) p.Dots(70, seed + 6, 0, 230, SW, SH, C(0xD8FF70), 0.8f, 1.6f, 1, glow: true);
        else p.Dots(40, seed + 6, 0, 260, SW, 420, Vector3.One, 0.5f, 1, 0.5f);
    }

    /// <summary>A village street: cottages on both sides down a road, villagers by their doors, lanterns lit at night. Style 1 half-timbered, 2 stone.</summary>
    static void Village(Painting p, Hour hour, Season s, int style, int seed)
    {
        var m = MoodOf(hour);
        float hz = 236;
        Backdrop(p, m, seed, hz, 2, true, 0.35f);
        var (hd, hl) = T(m, s == Season.Winter ? 0xC8D4E0u : 0x4A7A3Au);
        var hills = p.Ridge(hz + 24, 30, 140, seed + 1, hd, hl, 0, 0, m.Haze, 0.3f, 0.3f);
        Trees(p, m, s, new[] { Kind.Oak, Kind.Pine }, hills, 0, SW, 30, 14, 24, seed + 2);
        Meadow(p, m, s, 290, seed + 3, 4, true);
        var road = T(m, s == Season.Winter ? 0xD8DCE4u : 0xA8865Au);
        p.Poly(Pts(300, 290, 340, 290, 560, SH, 80, SH), (x, y) => Mix(road.D, road.L, 0.4f + Fbm(x * 0.06f, y * 0.06f, seed, 3) * 0.5f));
        bool lit = m.Night || hour == Hour.Dusk;
        uint[] walls = style switch { 1 => new uint[] { 0xF0E4C8, 0xE8DCC0, 0xF4ECD8 }, 2 => new uint[] { 0xA8A49C, 0x9A948A, 0xB8B0A4 }, _ => new uint[] { 0xF0D8B0, 0xE8C8A0, 0xF8E8D0 } };
        uint[] roofs = style switch { 1 => new uint[] { 0xB0402E, 0xA03A2A }, 2 => new uint[] { 0x4A4A5A, 0x5A4A4A }, _ => new uint[] { 0xC8803A, 0x8A5A3A } };
        var rng = new Random(seed);
        for (int i = 3; i >= 0; i--)
        {
            float d = 1 / (1 + i * 0.8f);
            float by = 290 + 175 * d;
            for (int side = -1; side <= 1; side += 2)
            {
                float hx = 320 + side * (60 + 260 * d);
                House(p, m, hx, by, 150 * d, 85 * d, walls[rng.Next(walls.Length)], roofs[rng.Next(roofs.Length)], style, lit, seed + i * 3 + side);
                if (i <= 2)
                {
                    float vx = hx - side * 95 * d;
                    Villager(p, m, vx, by + 6 * d, 92 * d, rng.Next(6), -side, rng.Next(3) == 0 ? Basket : None);
                }
                if (lit && i <= 2)
                {
                    float lx = 320 + side * (40 + 140 * d), ly = by + 10 * d;
                    p.Stroke(lx, ly, lx, ly - 90 * d, 3 * d, 2.5f * d, C(0x1A1418));
                    p.Glow(lx, ly - 90 * d, 90 * d, C(0xFFB050), 0.6f);
                    p.Ball(lx, ly - 90 * d, 5 * d, 6 * d, C(0xFFA030), C(0xFFF4C0));
                }
            }
        }
        if (s == Season.Winter) p.Dots(260, seed + 9, 0, 0, SW, SH, Vector3.One * 0.95f, 0.8f, 2.2f, 0.8f);
    }

    /// <summary>The farm: crop rows running away to the farmhouse. Action 0 the farmer watering, 1 pumpkins under a harvest moon, 2 golden wheat.</summary>
    static void Farm(Painting p, Hour hour, Season s, int action, int seed)
    {
        var m = MoodOf(hour);
        float hz = 230;
        Backdrop(p, m, seed, hz, 2, true, 0.35f);
        if (action == 1)
        {
            p.Glow(m.SunAt.X - 20, m.SunAt.Y + 40, 200, C(0xFFB060), 0.4f);
            p.Ball(m.SunAt.X - 20, m.SunAt.Y + 40, 44, 44, C(0xC8803A), C(0xFFE0A0), 0, 3, 0.25f);
        }
        var (hd, hl) = T(m, 0x4A7A3A);
        var hills = p.Ridge(hz + 30, 34, 150, seed + 1, hd, hl, 0, 0, m.Haze, 0.3f, 0.3f);
        Trees(p, m, s, new[] { Kind.Oak, Kind.Birch }, hills, 0, SW, 26, 16, 30, seed + 2);
        Meadow(p, m, s, 290, seed + 3, 6);
        House(p, m, 470, 300, 120, 70, 0xF0E0C0, 0xB0402E, 1, m.Night, seed + 4);
        House(p, m, 590, 306, 90, 80, 0xA8402E, 0x5A3A2A, 0, false, seed + 5);
        var soil = T(m, 0x6A4A30);
        var crop = T(m, action == 2 ? 0xE8C050u : action == 1 ? 0x3A7A2Au : 0x6AB040u);
        for (int row = 0; row < 9; row++)
        {
            float x0 = 200 + row * 22, x1 = -120 + row * 110;
            p.Poly(Pts(x0 - 6, 312, x0 + 6, 312, x1 + 30, SH, x1 - 30, SH), (x, y) => Mix(soil.D, soil.L, Fbm(x * 0.1f, y * 0.1f, seed, 2) * 0.6f));
            for (int i = 0; i < 12; i++)
            {
                float t = MathF.Pow(i / 11f, 1.6f);
                float px = x0 + (x1 - x0) * t, py = 314 + (SH - 314) * t, sc = 0.25f + t * 1.4f;
                if (action == 2)
                    for (int st = 0; st < 3; st++)
                        p.Stroke(px + (st - 1) * 4 * sc, py, px + (st - 1) * 6 * sc, py - 26 * sc, 2 * sc, 3.5f * sc, crop.D, 1, crop.L);
                else if (action == 1 && i % 3 == 0)
                {
                    p.Ball(px, py - 6 * sc, 12 * sc, 9 * sc, C(0xA04A10) * m.Amb, C(0xF89030) * m.Amb, 0.05f, i);
                    if (i % 2 == 0) p.Glow(px, py - 8 * sc, 30 * sc, C(0xFFA040), 0.5f);
                }
                else p.Ball(px, py - 5 * sc, 9 * sc, 7 * sc, crop.D, crop.L, 0.25f, i + row);
            }
        }
        if (action == 0) Person(p, m, 360, 445, 120, FarmerLook, -0.2f, 1.1f, Can);
        else if (action == 2) Person(p, m, 150, 455, 115, FarmerLook, 0.1f, 0.6f, Basket);
        else Person(p, m, 330, 450, 110, FarmerLook, 0, 0.7f, Lantern, -1);
    }

    /// <summary>Fields under a storm: rain sweeping across, and lightning if asked.</summary>
    static void Storm(Painting p, bool lightning, int seed)
    {
        var m = MoodOf(Hour.Storm);
        float hz = 250;
        Backdrop(p, m, seed, hz, 1, false, 0.9f);
        if (lightning)
        {
            var rng = new Random(seed);
            float x = 380, y = 40;
            var pts = new List<Vector2> { new(x, y) };
            while (y < hz + 20) { x += rng.Next(-24, 24); y += rng.Next(14, 30); pts.Add(new Vector2(x, y)); }
            p.Glow(400, 140, 300, C(0xB0C8FF), 0.4f);
            p.Path(pts.ToArray(), 4, 1.5f, C(0xF0F4FF));
            foreach (var pt in pts) p.Glow(pt.X, pt.Y, 30, C(0xC8D8FF), 0.4f);
        }
        var (hd, hl) = T(m, 0x3A5A3A);
        var hills = p.Ridge(hz + 20, 30, 140, seed + 1, hd, hl, 0, 0, m.Haze, 0.3f, 0.3f);
        Trees(p, m, Season.Summer, new[] { Kind.Oak }, hills, 0, SW, 20, 16, 26, seed + 2);
        var ground = Meadow(p, m, Season.Summer, 330, seed + 3, 12, false);
        House(p, m, 180, ground(180) + 20, 120, 70, 0xE8DCC0, 0x8A3A2A, 0, true, seed + 4);
        Tree(p, m, Season.Summer, Kind.Oak, 520, ground(520) + 50, 240, seed + 5);
        Person(p, m, 360, 450, 110, FarmerLook with { Back = true }, 0.1f, 2.6f, Lantern);
        var rain = C(0xC0CCD8);
        var r2 = new Random(seed + 7);
        for (int i = 0; i < 700; i++)
        {
            float x = r2.NextSingle() * (SW + 80), y = r2.NextSingle() * SH;
            p.Stroke(x, y, x - 8, y + 18, 0.9f, 0.6f, rain, 0.35f);
        }
        p.Wash(C(0x1A2028), 0.08f, 0.3f);
    }

    /// <summary>A night camp in the pines: 0 the farmer cooking meat, 1 sharing the fire with a traveller, 2 in falling snow.</summary>
    static void Campfire(Painting p, int variant, int seed)
    {
        var m = MoodOf(Hour.Night);
        float hz = 270;
        var s = variant == 2 ? Season.Winter : Season.Summer;
        Backdrop(p, m, seed, hz, 1, variant == 2, 0.25f);
        var (hd, hl) = T(m, 0x2A4A3A);
        var far = p.Ridge(hz + 10, 30, 100, seed + 1, hd, hl, 0, 0, m.Haze, 0.2f);
        Trees(p, m, s, new[] { Kind.Pine }, far, 0, SW, 40, 40, 90, seed + 2, 6);
        Meadow(p, m, s, 340, seed + 3, 8, false);
        Tree(p, m, s, Kind.Pine, 40, 470, 360, seed + 4);
        Tree(p, m, s, Kind.Pine, 600, 480, 380, seed + 5);
        float fx = 320, fy = 410;
        p.Light = Vector2.Normalize(new Vector2(1, -0.2f));
        var warm = new Mood { Amb = C(0xFFB080), Shade = C(0x2A1A28), Haze = m.Haze, Sun = m.Sun, Horizon = m.Horizon, Mid = m.Mid, Top = m.Top };
        Person(p, warm, 230, 430, 120, FarmerLook, 0.1f, 1.4f, Meat);
        if (variant == 1)
        {
            p.Light = Vector2.Normalize(new Vector2(-1, -0.2f));
            Villager(p, warm, 420, 425, 112, 1, -1);
            p.Ball(470, 438, 40, 12, C(0x3A2418), C(0x8A5A3A), 0, 3);
        }
        Fire(p, fx, fy, 14, seed);
        if (variant == 2) p.Dots(300, seed + 9, 0, 0, SW, SH, Vector3.One * 0.9f, 0.8f, 2.2f, 0.8f);
        p.Wash(C(0x060A18), 0.0f, 0.5f);
    }

    /// <summary>The cabin in deep snow, smoke rising, a snowman in the yard; on Christmas Eve, a lit tree and a night sky.</summary>
    static void Winter(Painting p, bool xmas, int seed)
    {
        var m = MoodOf(xmas ? Hour.Night : Hour.Morning);
        float hz = 250;
        Backdrop(p, m, seed, hz, 2, true, 0.4f);
        var (hd, hl) = T(m, 0xD8E0EC);
        var hills = p.Ridge(hz + 26, 40, 140, seed + 1, hd, hl, 0.1f, 0, m.Haze, 0.25f);
        Trees(p, m, Season.Winter, new[] { Kind.Pine }, hills, 0, SW, 40, 18, 36, seed + 2);
        var ground = Meadow(p, m, Season.Winter, 330, seed + 3, 12);
        House(p, m, 260, 380, 180, 100, 0x8A5A3A, 0x5A3A2A, 0, xmas, seed + 4);
        p.Ball(260, 300 - 72, 110, 14, C(0xC8D4E8) * m.Amb, C(0xFFFFFF) * m.Amb, 0.3f, 5);
        Tree(p, m, Season.Winter, Kind.Pine, 520, 420, 200, seed + 5);
        if (xmas)
            p.Dots(26, seed + 6, 470, 250, 570, 400, C(0xFFD060), 1.4f, 2.4f, 1, glow: true);
        var snow = T(m, 0xF4F8FC);
        p.Ball(430, 440, 26, 22, snow.D, snow.L, 0.05f, 1);
        p.Ball(430, 404, 19, 17, snow.D, snow.L, 0.05f, 2);
        p.Ball(430, 376, 13, 12, snow.D, snow.L, 0.05f, 3);
        p.Stroke(430, 377, 442, 380, 4, 1, C(0xF08030));
        p.Stroke(418, 368, 442, 368, 3, 3, C(0xC02838) * m.Amb);
        p.Dots(260, seed + 9, 0, 0, SW, SH, Vector3.One * 0.95f, 0.8f, 2.2f, 0.85f);
    }

    /// <summary>A castle on its hill above the valley: by moonlight, at sunset, or under a thunderstorm.</summary>
    static void CastleView(Painting p, Hour hour, int seed)
    {
        var m = MoodOf(hour);
        float hz = 260;
        Backdrop(p, m, seed, hz, 2, true, hour == Hour.Storm ? 0.9f : 0.4f);
        if (hour == Hour.Storm)
        {
            p.Glow(150, 80, 260, C(0xB0C8FF), 0.35f);
            p.Path(Pts(150, 30, 170, 70, 150, 100, 185, 150, 175, 190, 205, 230), 3.5f, 1.2f, C(0xF0F4FF));
        }
        var (hd, hl) = T(m, 0x4A6A3A);
        var hill = p.Ridge(300, 120, 200, seed + 1, hd, hl, 0.2f, 0, m.Haze, 0.15f);
        float top = hill(380);
        Castle(p, m, 380, top + 14, 190, m.Night || hour == Hour.Storm, seed);
        Trees(p, m, Season.Summer, new[] { Kind.Pine }, x => hill(x) + 40, 0, SW, 30, 30, 60, seed + 2);
        var ground = Meadow(p, m, Season.Summer, 420, seed + 3, 10, false);
        Person(p, m, 140, 462, 100, FarmerLook with { Back = true }, 0.1f, -0.1f, m.Night ? Lantern : None);
        if (hour == Hour.Storm)
        {
            var r2 = new Random(seed);
            for (int i = 0; i < 600; i++) { float x = r2.NextSingle() * 700, y = r2.NextSingle() * SH; p.Stroke(x, y, x - 8, y + 18, 0.9f, 0.6f, C(0xC0CCD8), 0.3f); }
        }
    }

    /// <summary>A grassy barrow in the fog at night, its doorway glowing.</summary>
    static void Crypt(Painting p, int seed)
    {
        var m = MoodOf(Hour.Night);
        float hz = 270;
        Backdrop(p, m, seed, hz, 1, false, 0.3f);
        var (hd, hl) = T(m, 0x3A5A3A);
        var far = p.Ridge(hz + 10, 24, 100, seed + 1, hd, hl, 0, 0, m.Haze, 0.3f);
        Trees(p, m, Season.Fall, new[] { Kind.Oak }, far, 0, SW, 14, 40, 70, seed + 2);
        Meadow(p, m, Season.Fall, 360, seed + 3, 8, false);
        p.Ball(330, 360, 170, 80, T(m, 0x3A5A30).D, T(m, 0x6A8A4A).L, 0.15f, seed + 4, 0.4f);
        var stone = T(m, 0x8A8A96);
        p.Poly(Pts(290, 372, 290, 320, 330, 296, 370, 320, 370, 372), (x, y) => Mix(stone.D, stone.L, 0.5f + (x - 330) / 40 * p.Light.X * 0.4f));
        p.Poly(Pts(305, 372, 305, 330, 330, 314, 355, 330, 355, 372), C(0x0A1410));
        p.Glow(330, 350, 120, C(0x6AE0B0), 0.6f);
        for (int i = 0; i < 5; i++)
        {
            float gx = 120 + i * 100 + (i % 2) * 30, gy = 400 + (i % 3) * 18;
            p.Poly(Pts(gx - 10, gy, gx - 10, gy - 26, gx, gy - 32, gx + 10, gy - 26, gx + 10, gy), (x, y) => Mix(stone.D, stone.L, 0.4f + (x - gx) / 10 * p.Light.X * 0.4f));
        }
        p.Fog(380, 60, Mix(m.Haze, C(0x8AA0B0), 0.4f), 0.6f, seed + 5);
        p.Fog(440, 50, Mix(m.Haze, C(0x8AA0B0), 0.4f), 0.5f, seed + 6);
        p.Dots(20, seed + 7, 200, 300, 460, 400, C(0x8AFFD0), 0.6f, 1.2f, 1, glow: true);
    }

    /// <summary>The golem in its hall: 0 waking with red eyes before the farmer, 1 its eyes in the dark close up, 2 asleep in a beam of light, 3 before the open great chest.</summary>
    static void GolemHall(Painting p, int variant, int seed)
    {
        var m = new Mood { Amb = C(0xD8B898), Shade = C(0x2A2430), Haze = C(0x2A2028) };
        Hall(p, seed, variant != 2 && variant != 3, 250);
        switch (variant)
        {
            case 0:
                p.Light = new Vector2(0.3f, -1);
                Golem(p, m, 330, 400, 250, true, seed);
                p.Light = new Vector2(0, -1);
                Person(p, m, 170, 478, 150, FarmerLook with { Back = true }, -0.3f, 2.2f, Sword);
                break;
            case 1:
                p.Wash(C(0x05040A), 0.55f);
                p.Light = new Vector2(0, -1);
                Golem(p, m, 320, 760, 720, true, seed);
                p.Wash(C(0x05040A), 0.15f, 0.6f);
                break;
            case 2:
                p.Rays(300, -80, 560, C(0xFFE8B0), 0.5f, seed, 160, 0, 460, SH);
                p.Light = new Vector2(-0.2f, -1);
                Chest(p, 330, 330, 30, false);
                Golem(p, m, 320, 420, 220, false, seed, asleep: true);
                p.Dots(40, seed, 220, 60, 420, 400, C(0xFFF0C0), 0.6f, 1.4f, 0.8f, glow: true);
                break;
            default:
                p.Light = new Vector2(0, -1);
                Golem(p, m, 160, 380, 170, false, seed, asleep: true);
                Chest(p, 380, 420, 50, true);
                Person(p, m, 470, 470, 130, FarmerLook, -0.2f, 0.9f, None, -1);
                break;
        }
    }

    /// <summary>The hollow king in his great hall: 0 brooding on the throne, 1 risen in fury with his sword up, 2 waiting as the farmer comes down the hall, 3 charging.</summary>
    static void KingHall(Painting p, int variant, int seed)
    {
        var m = new Mood { Amb = C(0xE0C0A8), Shade = C(0x2A2028), Haze = C(0x2A2028) };
        Hall(p, seed, false, 250);
        // The throne on its steps.
        var stone = C(0x5A5258);
        for (int i = 0; i < 3; i++)
            p.Poly(Pts(220 + i * 18, 330 - i * 12, 420 - i * 18, 330 - i * 12, 420 - i * 18, 342 - i * 12, 220 + i * 18, 342 - i * 12), stone * (0.7f + i * 0.1f));
        if (variant != 3)
        {
            p.Poly(Pts(270, 306, 270, 130, 300, 100, 320, 120, 340, 100, 370, 130, 370, 306), (x, y) => Mix(C(0x2A1A18), C(0x6A4A3A), Sat(0.4f + (x - 320) / 50 * 0.2f)));
            p.Poly(Pts(285, 300, 285, 140, 320, 128, 355, 140, 355, 300), (x, y) => Mix(C(0x4A0A14), C(0x9A1A2A), Sat(0.5f + MathF.Sin(y * 0.2f) * 0.2f)));
            foreach (var fx in new[] { 270f, 370f })
            {
                p.Ball(fx, 128, 8, 8, C(0x8A6A20), C(0xFFE070));
                p.Glow(fx, 124, 16, C(0xFFE0A0), 0.4f);
            }
        }
        switch (variant)
        {
            case 0:
                p.Light = new Vector2(-0.4f, -1);
                King(p, m, 320, 318, 200, 0);
                break;
            case 1:
                p.Light = new Vector2(0.4f, -1);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.1f;
                    p.Path(Pts(320, 360, 320 + MathF.Cos(a) * 60, 360 + MathF.Sin(a) * 14 + 10, 320 + MathF.Cos(a) * 140, 370 + MathF.Sin(a) * 30 + 20), 3, 1, C(0xFF5A20));
                }
                p.Glow(320, 370, 200, C(0xFF3010), 0.4f, 0.3f);
                King(p, m, 320, 372, 260, 1);
                break;
            case 2:
                p.Light = new Vector2(0, -1);
                King(p, m, 320, 318, 150, 2);
                Person(p, m, 300, 500, 220, FarmerLook with { Back = true }, -0.2f, 0.6f, Sword);
                break;
            default:
                p.Light = new Vector2(0.5f, -1);
                King(p, m, 380, 420, 260, 3, -1);
                p.Dots(60, seed, 100, 300, 600, 430, C(0x8A7A6A), 1, 2.5f, 0.6f);
                break;
        }
        p.Wash(C(0x0A0608), 0, 0.5f);
    }

    /// <summary>Skeletons rising among the coffins of a crypt.</summary>
    static void Bones(Painting p, int seed)
    {
        Hall(p, seed, true, 250);
        p.Light = new Vector2(0, -1);
        var wood = C(0x3A2A20);
        for (int i = 0; i < 3; i++)
            p.Poly(Pts(80 + i * 200, 420, 110 + i * 200, 360, 160 + i * 200, 360, 190 + i * 200, 420), (x, y) => Mix(wood * 0.6f, wood * 1.6f, Sat((420 - y) / 60)));
        Skeleton(p, 220, 400, 120, 1, 1);
        Skeleton(p, 420, 390, 110, 2, -1);
        Skeleton(p, 320, 330, 70, 3, 1);
        Skeleton(p, 120, 340, 60, 4, 1);
        p.Dots(80, seed, 0, 400, SW, SH, C(0xD8D0BC) * 0.6f, 1, 3, 0.7f);
        p.Wash(C(0x040608), 0, 0.5f);
    }

    /// <summary>A dragon over the valley: 0 over golden peaks, 1 over a village at dusk, 2 breathing fire at night.</summary>
    static void DragonView(Painting p, Hour hour, int variant, int seed)
    {
        var m = MoodOf(hour);
        float hz = 290;
        Backdrop(p, m, seed, hz, 2, true, 0.5f);
        Dragon(p, m, variant == 1 ? 380 : 300, variant == 1 ? 120 : 150, variant == 0 ? 260 : 220, variant == 1 ? -1 : 1, variant == 2, variant == 2 ? 0x3A5A4Au : 0x7A2A24u);
        var (hd, hl) = T(m, 0x3A5A3A);
        var hills = p.Ridge(hz + 30, 40, 140, seed + 1, hd, hl, 0.1f, 0, m.Haze, 0.3f, 0.3f);
        Trees(p, m, Season.Summer, new[] { Kind.Pine }, hills, 0, SW, 34, 16, 34, seed + 2);
        var ground = Meadow(p, m, Season.Summer, 390, seed + 3, 14, false);
        if (variant == 1)
            for (int i = 0; i < 3; i++) House(p, m, 140 + i * 180, ground(140 + i * 180) + 30, 90, 50, 0xF0E4C8, 0xB0402E, 1, true, seed + i);
        Person(p, m, 500, 466, 110, FarmerLook with { Back = true }, 0.1f, 2.7f, variant == 2 ? Sword : None);
        if (variant == 2) p.Dots(50, seed + 5, 300, 100, 640, 300, C(0xFF9040), 0.7f, 1.6f, 1, glow: true);
    }

    /// <summary>A travelling merchant's wagon on the valley road at sunset.</summary>
    static void Merchant(Painting p, int seed)
    {
        var m = MoodOf(Hour.Golden);
        float hz = 250;
        Backdrop(p, m, seed, hz, 2, true, 0.45f);
        var (hd, hl) = T(m, 0x5A7A3A);
        var hills = p.Ridge(hz + 30, 40, 150, seed + 1, hd, hl, 0, 0, m.Haze, 0.3f, 0.3f);
        Trees(p, m, Season.Summer, new[] { Kind.Oak, Kind.Birch }, hills, 0, SW, 26, 16, 30, seed + 2);
        Meadow(p, m, Season.Summer, 340, seed + 3, 8);
        var road = T(m, 0xB8946A);
        p.Poly(Pts(0, 400, SW, 370, SW, 430, 0, 470), (x, y) => Mix(road.D, road.L, 0.4f + Fbm(x * 0.05f, y * 0.08f, seed, 3) * 0.5f));
        var wood = T(m, 0x7A5030);
        p.Ball(330, 330, 80, 46, T(m, 0xE8DCC0).D, T(m, 0xFFF4E0).L, 0.03f, 3);
        p.Poly(Pts(250, 360, 410, 360, 410, 395, 250, 395), (x, y) => Mix(wood.D, wood.L, ((x / 16) % 1) < 0.1f ? 0.1f : 0.6f));
        foreach (var wx in new[] { 275f, 385f })
        {
            p.Ellipse(wx, 410, 22, 22, wood.D * 0.7f);
            p.Ellipse(wx, 410, 16, 16, C(0x000000), 0.0f);
            for (int i = 0; i < 6; i++) p.Stroke(wx, 410, wx + MathF.Cos(i) * 20, 410 + MathF.Sin(i) * 20, 2, 2, wood.L);
            p.Ellipse(wx, 410, 4, 4, wood.D);
        }
        Animal(p, m, 470, 425, 80, 3, 1, seed);
        Person(p, m, 300, 360, 60, new Look(0x6A3A8A, 0x3A2A2A, 0xE8B890, 0x5A3A20, 0x3A2A4A), 0.4f, 1.2f);
    }

    /// <summary>The quarry by night: crystals glowing in the rock and a lantern on the path.</summary>
    static void Quarry(Painting p, int seed)
    {
        var m = MoodOf(Hour.Dusk);
        float hz = 230;
        Backdrop(p, m, seed, hz, 1, false, 0.4f);
        var (rd, rl) = T(m, 0x8A8070);
        p.Ridge(300, 150, 120, seed + 1, rd, rl, 0.6f, 0, m.Haze, 0.1f);
        p.Ridge(380, 60, 90, seed + 2, rd * 0.8f, rl * 0.9f, 0.7f, 0);
        var rng = new Random(seed);
        for (int i = 0; i < 9; i++)
        {
            float cx = 60 + i * 66 + rng.Next(-20, 20), cy = 330 + rng.Next(-60, 80);
            var col = C(i % 3 == 0 ? 0x7ADFFFu : i % 3 == 1 ? 0xC07AFFu : 0x7AFFB0u);
            p.Glow(cx, cy, 50, col, 0.5f);
            for (int j = 0; j < 3; j++)
            {
                float a = -MathF.PI / 2 + (j - 1) * 0.4f, len = 18 + rng.Next(14);
                p.Poly(Pts(cx - 5, cy, cx + MathF.Cos(a) * len - 2, cy + MathF.Sin(a) * len, cx + MathF.Cos(a) * len + 2, cy + MathF.Sin(a) * len - 3, cx + 5, cy), (x, y) => Mix(col * 0.5f, Mix(col, Vector3.One, 0.5f), Sat((x - cx) / 6 + 0.5f)));
            }
        }
        Person(p, m, 330, 460, 120, FarmerLook, 0.1f, 0.6f, Lantern);
        p.Dots(40, seed + 3, 0, 300, SW, SH, C(0x9A9080), 1, 3, 0.8f);
    }

    /// <summary>Slimes glowing in the night field, and the farmer with a torch and a sword.</summary>
    static void Slimes(Painting p, int seed)
    {
        var m = MoodOf(Hour.Night);
        float hz = 260;
        Backdrop(p, m, seed, hz, 1, false, 0.3f);
        var (hd, hl) = T(m, 0x2A4A3A);
        var far = p.Ridge(hz + 16, 26, 120, seed + 1, hd, hl, 0, 0, m.Haze, 0.2f);
        Trees(p, m, Season.Summer, new[] { Kind.Oak, Kind.Pine }, far, 0, SW, 24, 30, 60, seed + 2);
        Meadow(p, m, Season.Summer, 330, seed + 3, 10);
        Slime(p, 160, 410, 30, 0x6AE04A);
        Slime(p, 470, 400, 26, 0x4AB0E0);
        Slime(p, 360, 350, 16, 0x6AE04A);
        Slime(p, 90, 360, 14, 0xE04A8A);
        p.Light = new Vector2(0.6f, -0.8f);
        var warm = new Mood { Amb = C(0xFFC090), Shade = C(0x1A1428), Haze = m.Haze };
        Person(p, warm, 300, 455, 130, FarmerLook, 2.6f, 1.8f, Sword);
        p.Glow(262, 345, 160, C(0xFFA040), 0.55f);
        Fire(p, 262, 345, 4, seed);
    }

    /// <summary>The northern lights over a snowy valley and a lone cabin.</summary>
    static void Aurora(Painting p, int seed)
    {
        var m = MoodOf(Hour.Night);
        float hz = 270;
        Backdrop(p, m, seed, hz, 2, true, 0.1f);
        p.Shape(0, 0, SW, hz, (x, y) =>
        {
            float c1 = 70 + MathF.Sin(x * 0.012f + 1) * 40 + Fbm(x * 0.01f, 0, seed, 3) * 50;
            float d = (y - c1) / 60;
            if (d < -1 || d > 2.5f) return 0;
            float curtain = Fbm(x * 0.05f, y * 0.005f, seed + 2, 3);
            return (d < 0 ? 1 + d : 1 - d / 2.5f) * curtain * 0.7f;
        }, (x, y) => Mix(C(0x40FF9A), C(0x9A6AFF), Sat((90 - y) / 80 + 0.3f)), add: true);
        var (hd, hl) = T(m, 0xD8E0EC);
        var hills = p.Ridge(hz + 24, 40, 140, seed + 1, hd, hl, 0.1f, 0, m.Haze, 0.2f);
        Trees(p, m, Season.Winter, new[] { Kind.Pine }, hills, 0, SW, 40, 18, 40, seed + 2);
        Meadow(p, m, Season.Winter, 350, seed + 3, 12);
        House(p, m, 440, 400, 140, 80, 0x8A5A3A, 0x4A3A2A, 0, true, seed + 4);
        Person(p, m, 230, 450, 110, FarmerLook with { Back = true }, 0.1f, -0.1f);
    }
}
