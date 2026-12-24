using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    /// <summary>How fast each mountain layer slides sideways with the camera (far to near).</summary>
    public static readonly float[] LayerParallax = { 0.1f, 0.2f, 0.35f, 0.55f };

    /// <summary>The widest view the game allows, in game pixels.</summary>
    const int MaxViewWidth = 1400;

    /// <summary>Each layer is wide enough to cover the view from one end of the valley to the other.</summary>
    public static readonly int[] LayerWidth = LayerParallax
        .Select(f => MaxViewWidth + (int)MathF.Ceiling(WorldGen.MaxWidth * World.Tile * f) + 8).ToArray();
    public static readonly int[] LayerHeight = { 250, 190, 110, 52 };

    static readonly Sprite?[][] MountainCache = { new Sprite?[4], new Sprite?[4], new Sprite?[4], new Sprite?[4] };

    /// <summary>The four mountain layers for a season, painted the first time they are needed.</summary>
    public static Sprite Mountain(int season, int layer)
    {
        var t = MountainCache[season][layer];
        if (t != null) return t;
        var c = layer switch { 0 or 1 => MakePeaks(season, layer), 2 => MakeHills(season), _ => MakeTreeline(season) };
        t = c.ToTexture(_gd);
        MountainCache[season][layer] = t;
        // Its skyline: the first solid row down each column (its height where the column is empty).
        var line = new int[c.W];
        for (int x = 0; x < c.W; x++)
        {
            int y = 0;
            while (y < c.H && c.Px[y * c.W + x].A < 128) y++;
            line[x] = y;
        }
        SkylineCache[season][layer] = line;
        return t;
    }

    static readonly int[]?[][] SkylineCache = { new int[]?[4], new int[]?[4], new int[]?[4], new int[]?[4] };

    /// <summary>A mountain layer's skyline: for each column of its picture, how far down its first solid pixel is.</summary>
    public static int[] Skyline(int season, int layer)
    {
        if (SkylineCache[season][layer] is { } line) return line;
        Mountain(season, layer);
        return SkylineCache[season][layer]!;
    }

    /// <summary>
    /// The near meadow: low rolling grass with round trees and bushes, between the forest on the
    /// horizon and the farm. It tiles sideways, so it can be any width.
    /// </summary>
    public const int MeadowW = 640, MeadowH = 44;
    static readonly Sprite?[] MeadowCache = new Sprite?[4];

    public static Sprite Meadow(int season) => MeadowCache[season] ??= MakeMeadow(season).ToTexture(_gd);

    /// <summary>How high the near meadow rises above its bottom edge; repeats every MeadowW pixels.</summary>
    public static float MeadowRidge(float x)
    {
        float t = x / MeadowW * MathF.PI * 2;
        return 15 + MathF.Sin(t) * 4 + MathF.Sin(t * 3 + 1.3f) * 3.5f + MathF.Sin(t * 7 + 0.4f) * 1.5f;
    }

    public static Sprite[] Clouds = null!;
    public static Sprite Sun = null!, Moon = null!;
    public static Sprite Bird = null!; // 2 frames of 5x3
    public static Sprite Dragon = null!; // 4 frames of 64x32, facing right
    public static Sprite Fog = null!;    // tiles sideways
    public static Sprite SunBeam = null!; // a soft slanted shaft of light, 40x200

    public const int DragonW = 64, DragonH = 32;

    static void BuildSky()
    {
        foreach (var seasonLayers in MountainCache) Array.Clear(seasonLayers);
        Array.Clear(MeadowCache);

        Clouds = new[] { Bake(MakeCloud(56, 20, 1), "cloud0"), Bake(MakeCloud(72, 24, 2), "cloud1"), Bake(MakeCloud(40, 16, 3), "cloud2") };

        var sun = new Canvas(16, 16);
        sun.Ellipse(8, 8, 7, 7, Hex(0xFFE08A));
        sun.Ellipse(8, 8, 5.6f, 5.6f, Hex(0xFFF2C2));
        sun.Ellipse(7, 7, 2.5f, 2.5f, Hex(0xFFFBEA));
        Sun = Bake(sun, "sun");

        var moon = new Canvas(12, 12);
        moon.Ellipse(6, 6, 5.5f, 5.5f, Hex(0xF2F0E6));
        moon.Ellipse(4, 5, 1.4f, 1.4f, Hex(0xD6D2C2));
        moon.Ellipse(8, 8, 1.1f, 1.1f, Hex(0xD6D2C2));
        moon.Set(7, 3, Hex(0xD6D2C2));
        Moon = Bake(moon, "moon");

        var bird = new Canvas(10, 3);
        var bp = new Dictionary<char, Color> { ['#'] = Hex(0x2E3440) };
        bird.Ascii(new[] { "#...#", ".#.#.", "..#.." }, bp, 0, 0);
        bird.Ascii(new[] { ".....", "##.##", "..#.." }, bp, 5, 0);
        Bird = Bake(bird, "bird");

        var dragon = new Canvas(DragonW * 4, DragonH);
        for (int f = 0; f < 4; f++) dragon.Blit(MakeDragon(f), f * DragonW, 0);
        Dragon = Bake(dragon, "dragon");
        Fog = Bake(MakeFog(), "fog");
        SunBeam = Bake(MakeSunBeam(), "sunbeam");
        BuildHeavens();
        BuildBalloons();
    }

    static Canvas MakePeaks(int s, int layer)
    {
        int w = LayerWidth[layer], h = LayerHeight[layer];
        var c = new Canvas(w, h);
        var rng = new Random(4242 + layer * 17);

        Color lit, shade, snowLit, snowShade, haze;
        if (layer == 0)
        {
            lit = Hex(0xA9B4D0); shade = Hex(0x8792B5); snowLit = Hex(0xF6F8FD); snowShade = Hex(0xCBD5EA); haze = Hex(0xC9D3E8);
        }
        else
        {
            lit = Hex(0x8090B2); shade = Hex(0x5F6C92); snowLit = Hex(0xEEF3FA); snowShade = Hex(0xB4C1DB); haze = Hex(0xA9B6D2);
        }
        float snowDepth = (s, layer) switch
        {
            (3, _) => 999,
            (0, 0) => 92, (1, 0) => 62, (2, 0) => 78,
            (0, 1) => 46, (1, 1) => 22, _ => 34,
        };

        // Peaks as overlapping triangles.
        var peaks = new List<(float X, float H, float SlopeL, float SlopeR, float Wander)>();
        float px = -30;
        while (px < w + 40)
        {
            float ph = layer == 0 ? 150 + (float)rng.NextDouble() * 92 : 96 + (float)rng.NextDouble() * 86;
            if (rng.NextDouble() < 0.25) ph *= 0.75f;
            peaks.Add((px, ph, 0.75f + (float)rng.NextDouble() * 0.55f, 0.75f + (float)rng.NextDouble() * 0.55f,
                ((float)rng.NextDouble() - 0.5f) * 0.6f));
            px += (layer == 0 ? 110 : 85) + (float)rng.NextDouble() * (layer == 0 ? 120 : 90);
        }

        // Each peak gets a depth; where peaks overlap, the front one wins, so the seams between
        // mountains follow their slopes instead of running straight down.
        var depth = peaks.Select(_ => rng.NextDouble()).ToArray();
        float Height(int i, int x)
        {
            var p = peaks[i];
            float dx = x - p.X;
            return p.H - Math.Abs(dx) * (dx < 0 ? p.SlopeL : p.SlopeR);
        }

        var owner = new int[w * h];
        for (int x = 0; x < w; x++)
        {
            float jag = (Noise.Smooth(x * 0.18f, 0, 50 + layer) - 0.5f) * 6f + (Noise.Smooth(x * 0.05f, 0, 55 + layer) - 0.5f) * 10f;
            for (int y = 0; y < h; y++)
            {
                float alt = h - y;
                int best = -1;
                for (int i = 0; i < peaks.Count; i++)
                {
                    if (Height(i, x) + jag < alt) continue;
                    if (best < 0 || depth[i] > depth[best]) best = i;
                }
                owner[y * w + x] = best;
            }
        }

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                int o = owner[y * w + x];
                if (o < 0) continue;
                var p = peaks[o];
                float peakTop = h - p.H;
                float ridgeX = p.X + (y - peakTop) * p.Wander;
                bool isLit = x < ridgeX;
                float alt = h - y;
                float snowLine = p.H - snowDepth + (Noise.Smooth(x * 0.12f, y * 0.04f, 60 + layer) - 0.5f) * 28f;
                bool snow = alt > snowLine || s == 3;
                Color col = snow ? (isLit ? snowLit : snowShade) : (isLit ? lit : shade);
                if (!snow && Noise.Hash(x / 2, y, 80 + layer) < 0.05f) col = isLit ? lit.Mul(0.93f) : shade.Mul(0.92f);
                if (s == 3 && alt < p.H - 56 && Noise.Smooth(x * 0.09f, y * 0.11f, 90 + layer) > 0.66f) col = isLit ? lit : shade;

                // Light rim where this peak's edge stands in front of something else.
                int above = y > 0 ? owner[(y - 1) * w + x] : -1;
                if (above != o) col = above < 0 ? col.Mul(1.05f) : (isLit ? snowLit : col.Mul(1.12f));

                float hz = MathHelper.Clamp((y - (h - 70f)) / 70f, 0, 1) * (layer == 0 ? 0.45f : 0.3f);
                c.Set(x, y, Color.Lerp(col, haze, hz));
            }
        return c;
    }

    /// <summary>Height of the forested hills (layer 2) above the bottom of their image.</summary>
    public static float HillRidge(float x) =>
        70 + MathF.Sin(x * 0.009f + 1.3f) * 20 + MathF.Sin(x * 0.027f) * 9 + MathF.Sin(x * 0.07f + 2) * 3;

    /// <summary>Where shepherds and hunters light their fires on the hills at night (layer 2 image coordinates).</summary>
    public static readonly Vector2[] HillFires = MakeHillFires();

    static Vector2[] MakeHillFires()
    {
        var rng = new Random(606);
        var list = new List<Vector2>();
        int w = LayerWidth[2], h = LayerHeight[2];
        for (float x = 60 + (float)rng.NextDouble() * 80; x < w - 60; x += 130 + (float)rng.NextDouble() * 170)
        {
            float top = h - HillRidge(x);
            float y = top + 10 + (float)rng.NextDouble() * 34;
            list.Add(new Vector2(MathF.Round(x), MathF.Round(Math.Min(y, h - 14))));
        }
        return list.ToArray();
    }

    static Canvas MakeHills(int s)
    {
        int w = LayerWidth[2], h = LayerHeight[2];
        var c = new Canvas(w, h);
        Color lit, shade, tree, treeLight;
        switch (s)
        {
            case 2: lit = Hex(0x8A7A4A); shade = Hex(0x6E603C); tree = Hex(0x4E5A3A); treeLight = Hex(0xB58A3E); break;
            case 3: lit = Hex(0xDDE6F0); shade = Hex(0xB5C3D6); tree = Hex(0x3E5A58); treeLight = Hex(0x5E7A78); break;
            default: lit = Hex(0x55806E); shade = Hex(0x416656); tree = Hex(0x2E5048); treeLight = Hex(0x6A9480); break;
        }

        var ridge = new float[w];
        for (int x = 0; x < w; x++) ridge[x] = HillRidge(x);

        for (int x = 0; x < w; x++)
        {
            int top = (int)(h - ridge[x]);
            float slope = ridge[Math.Min(w - 1, x + 2)] - ridge[Math.Max(0, x - 2)];
            for (int y = top; y < h; y++)
            {
                float t = MathHelper.Clamp(slope * 0.6f + 0.5f, 0, 1);
                c.Set(x, y, Color.Lerp(shade, lit, t));
            }
        }
        // Forest on the slopes: rows of tiny pines.
        var rng = new Random(77);
        for (int y = 6; y < h + 6; y += 5)
            for (int x = (y / 5 % 2) * 3; x < w; x += 4 + rng.Next(4))
            {
                int baseY = y + rng.Next(3);
                if (baseY - 4 < h - ridge[Math.Clamp(x, 0, w - 1)] + 3) continue;
                int th = 3 + rng.Next(3);
                for (int k = 0; k < th; k++)
                    for (int dx = -(k / 2); dx <= k / 2; dx++)
                        c.Tint(x + dx, baseY - th + k, dx < 0 ? tree.Mul(1.15f) : tree);
                if (s == 3) c.Tint(x, baseY - th, Snow);
            }
        // Little pines along the crest
        for (int x = 2; x < w - 2; x += 3 + rng.Next(4))
        {
            int baseY = (int)(h - ridge[x]) + 2;
            int th = 5 + rng.Next(6);
            for (int k = 0; k < th; k++)
            {
                int half = (int)(k * 0.45f);
                for (int dx = -half; dx <= half; dx++)
                    c.Set(x + dx, baseY - th + k, dx < 0 ? tree : tree.Mul(0.85f));
            }
            if (s == 3) c.Set(x, baseY - th, Snow);
        }
        return c;
    }

    static Canvas MakeTreeline(int s)
    {
        int w = LayerWidth[3], h = LayerHeight[3];
        var c = new Canvas(w, h);
        Color dark = Hex(0x284A3D), mid = Hex(0x2F5545), light = Hex(0x3E6A55);
        Color[] autumn = { Hex(0xD9822E), Hex(0xE8B04A), Hex(0xB0582A) };
        // Ground band
        for (int x = 0; x < w; x++)
            for (int y = h - 10; y < h; y++)
                c.Set(x, y, s == 3 ? Hex(0xC9D6E6) : dark);

        var rng = new Random(91);
        for (int x = -4; x < w + 4; x += 3 + rng.Next(3))
        {
            int th = 16 + rng.Next(22);
            int baseY = h - 6 + rng.Next(3);
            bool round = s == 2 && rng.NextDouble() < 0.3;
            if (round)
            {
                var col = autumn[rng.Next(autumn.Length)];
                c.Ball(x, baseY - 7, 5, 6, col.Mul(1.15f), col, col.Mul(0.75f));
                c.VLine(x, baseY - 2, baseY + 2, Hex(0x3E2716));
                continue;
            }
            for (int k = 0; k < th; k++)
            {
                int half = (int)(k * 0.38f) + (k % 3 == 2 ? 1 : 0);
                for (int dx = -half; dx <= half; dx++)
                {
                    Color col = dx < -half / 2 ? light : dx > half / 2 ? dark : mid;
                    c.Set(x + dx, baseY - th + k, col);
                }
            }
            if (s == 3)
            {
                for (int k = 0; k < th; k += 3)
                {
                    int half = (int)(k * 0.38f);
                    c.Set(x - half, baseY - th + k, Snow);
                    c.Set(x - half + 1, baseY - th + k, Snow);
                }
                c.Set(x, baseY - th, Snow);
            }
        }
        return c;
    }

    static Canvas MakeMeadow(int s)
    {
        var p = Pal[s];
        int w = MeadowW, h = MeadowH;
        var c = new Canvas(w, h);
        var ridge = new float[w];
        for (int x = 0; x < w; x++) ridge[x] = MeadowRidge(x);

        // Rolling grass: lit where it faces the sky, a little shade on the far slopes, and fading
        // into exactly the farm's own grass colour at the bottom.
        for (int x = 0; x < w; x++)
        {
            int top = (int)MathF.Round(h - ridge[x]);
            float slope = ridge[(x + 3) % w] - ridge[(x - 3 + w) % w];
            for (int y = top; y < h; y++)
            {
                float depth = (y - top) / 6f;
                Color col = depth < 1
                    ? Color.Lerp(slope > 0 ? p.GrassLight : p.GrassDark, p.Grass, depth)
                    : p.Grass;
                float n = H(x, y, 1400 + s);
                if (y > top + 1 && n < 0.06f) col = p.GrassDark;
                else if (y > top + 1 && n > 0.95f) col = p.GrassLight;
                c.Set(x, y, col.Mul(0.96f));
            }
            // A soft rim of grass blades on the crest.
            if (!p.Snow && H(x, 0, 1410 + s) < 0.5f) c.Set(x, top - 1, p.GrassLight.Mul(0.96f));
        }

        // Round trees and bushes along the slopes; never on the seam where the band repeats.
        var rng = new Random(4242 + s);
        Color leafDark = p.LeafDark, leaf = p.Leaf, leafLight = p.LeafLight;
        if (p.Snow) { leafDark = SnowShade; leaf = Hex(0xE6EEF6); leafLight = Snow; }
        for (int x = 20 + rng.Next(30); x < w - 24; x += 34 + rng.Next(70))
        {
            int baseY = (int)(h - ridge[x]) + 4 + rng.Next(4);
            bool tree = rng.NextDouble() < 0.55;
            if (tree)
            {
                float r = 5 + (float)rng.NextDouble() * 3;
                c.VLine(x, baseY - 5, baseY, TrunkDarkSky);
                c.Ball(x, baseY - 5 - r * 0.8f, r, r * 0.85f, leafLight, leaf, leafDark, 0.4f, -0.25f);
                if (rng.NextDouble() < 0.5)
                {
                    int x2 = x + 7 + rng.Next(4);
                    c.VLine(x2, baseY - 3, baseY + 1, TrunkDarkSky);
                    c.Ball(x2, baseY - 4 - r * 0.6f, r * 0.75f, r * 0.65f, leafLight, leaf, leafDark, 0.4f, -0.25f);
                }
            }
            else
            {
                for (int k = 0; k < 3; k++)
                    c.Ball(x + k * 4 - 4, baseY - 2 - (k == 1 ? 1 : 0), 3.2f, 2.6f, leafLight, leaf, leafDark, 0.4f, -0.25f);
            }
        }
        return c;
    }

    static readonly Color TrunkDarkSky = Hex(0x4A3424);

    /// <summary>A shaft of sunlight: slanting down to the right, bright at the top and fading out below.</summary>
    static Canvas MakeSunBeam()
    {
        const int W = 40, H = 200;
        var c = new Canvas(W, H);
        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            float center = 10 + y * 0.1f, half = 5 + y * 0.03f;
            float fade = MathF.Pow(1 - t, 0.9f) * MathF.Min(1, y / 24f);
            for (int x = 0; x < W; x++)
            {
                float d = (x - center) / half;
                float a = MathF.Exp(-d * d * 1.1f) * fade;
                if (a > 0.01f) c.Set(x, y, new Color(255, 255, 255, (int)(a * 255)));
            }
        }
        return c;
    }

    /// <summary>A dragon far away, as a dark shape against the sky. Frames: wings up, level, down, level.</summary>
    static Canvas MakeDragon(int frame)
    {
        var c = new Canvas(DragonW, DragonH);
        Color body = Hex(0x2A2433), light = Hex(0x3E3550), wing = Hex(0x352C45), bone = Hex(0x1A1622);
        // Tail: a long curve ending in a spade.
        for (int x = 2; x < 24; x++)
        {
            float t = (x - 2) / 22f;
            int y = (int)MathF.Round(19 - t * 3 + MathF.Sin(t * 3.4f) * 2.5f);
            c.Set(x, y, body);
            if (t > 0.4f) c.Set(x, y - 1, body);
        }
        c.Poly(body, new Vector2(0, 17), new Vector2(4, 15), new Vector2(5, 20), new Vector2(1, 21));
        // Body and neck.
        c.Ellipse(30, 16, 10, 3.6f, body);
        c.HLine(22, 36, 14, light);
        c.Line(38, 14, 47, 10, body, 3);
        // Head with a horn and a jaw.
        c.Poly(body, new Vector2(46, 8), new Vector2(54, 9), new Vector2(57, 11), new Vector2(52, 12), new Vector2(46, 12));
        c.Line(47, 8, 44, 5, bone);
        c.Set(52, 10, Hex(0xE8A040));
        // Legs tucked under.
        c.Line(26, 19, 24, 22, body);
        c.Line(34, 19, 33, 22, body);
        // Wings: shoulder near x 30, y 14.
        var shoulder = new Vector2(30, 14);
        Vector2[] tips = frame switch
        {
            0 => new[] { new Vector2(18, 0), new Vector2(26, 1), new Vector2(36, 2) },
            2 => new[] { new Vector2(16, 30), new Vector2(26, 31), new Vector2(36, 28) },
            _ => new[] { new Vector2(10, 11), new Vector2(18, 8), new Vector2(40, 9) },
        };
        var back = frame switch { 0 => new Vector2(22, 13), 2 => new Vector2(22, 17), _ => new Vector2(22, 14) };
        c.Poly(wing, shoulder, tips[2], tips[1], tips[0], back);
        foreach (var t in tips) c.Line((int)shoulder.X, (int)shoulder.Y, (int)t.X, (int)t.Y, bone);
        return c;
    }

    /// <summary>Soft white blotches that tile sideways, for night mist.</summary>
    static Canvas MakeFog()
    {
        const int w = 256, h = 64;
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = x / (float)w * MathHelper.TwoPi;
                float n = MathF.Sin(a * 2 + y * 0.09f) * 0.35f + MathF.Sin(a * 5 + 1.3f + y * 0.05f) * 0.25f
                          + MathF.Sin(a * 9 + 2.1f - y * 0.11f) * 0.15f + MathF.Sin(a * 3 - 0.7f) * 0.25f;
                float edge = MathF.Sin(y / (float)(h - 1) * MathF.PI);
                float v = MathHelper.Clamp((n + 0.45f) * 0.9f, 0, 1) * edge;
                c.Set(x, y, new Color(1f, 1f, 1f, v));
            }
        return c;
    }

    static Canvas MakeCloud(int w, int h, int seed)
    {
        var c = new Canvas(w, h);
        var rng = new Random(seed * 31);
        int puffs = w / 7;
        for (int i = 0; i < puffs; i++)
        {
            float t = (i + 0.5f) / puffs;
            float cx = 6 + t * (w - 12) + ((float)rng.NextDouble() - 0.5f) * 4;
            float bulge = 1 - MathF.Abs(t - 0.5f) * 1.5f;
            float r = 3 + bulge * h * 0.42f + (float)rng.NextDouble() * 2.5f;
            float cy = h - 4 - r * 0.7f;
            c.Ellipse(cx, cy, r * 1.1f, r, Color.White);
        }
        c.Rect(4, h - 6, w - 8, 3, Color.White);
        // Shade the underside
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!c.Has(x, y)) continue;
                if (!c.Has(x, y + 2) || y >= h - 4) c.Set(x, y, Hex(0xD3DDEC));
                else if (!c.Has(x, y - 1)) c.Set(x, y, Color.White);
                else c.Set(x, y, Hex(0xF2F6FB));
            }
        return c;
    }

    // ───────────────────────── HUD icons ─────────────────────────

    public static Sprite Coin = null!;
    public static Sprite[] WeatherIcon = null!; // sunny, rain, snow
    public static Sprite[] SeasonIcon = null!;  // spring, summer, fall, winter
    public static Sprite Drop = null!;

    static void BuildUi()
    {
        BuildWheel();
        var coin = new Canvas(8, 8);
        coin.Ball(4, 4, 3.6f, 3.6f, Hex(0xFFE08A), Gfx.Gold, Hex(0xC9932E));
        coin.Set(4, 3, Hex(0xC9932E));
        coin.Set(4, 4, Hex(0xC9932E));
        coin.Outline(Hex(0x7A4A1A));
        Coin = Bake(coin, "coin");

        var sun = new Canvas(11, 11);
        sun.Ellipse(5.5f, 5.5f, 3, 3, Hex(0xF2C14E));
        foreach (var (x, y) in new[] { (5, 0), (5, 10), (0, 5), (10, 5), (2, 2), (8, 2), (2, 8), (8, 8) }) sun.Set(x, y, Hex(0xF2A93E));
        sun.Set(4, 4, Hex(0xFFE9A8));
        var rain = new Canvas(11, 11);
        rain.Ellipse(4, 4, 3, 2.4f, Hex(0xC4CEDA));
        rain.Ellipse(7, 3.5f, 3, 2.8f, Hex(0xDDE4EC));
        rain.Rect(2, 4, 8, 2, Hex(0xC4CEDA));
        foreach (var (x, y) in new[] { (3, 8), (6, 9), (8, 7) }) { rain.Set(x, y, Hex(0x4B90C2)); rain.Set(x, y - 1, Hex(0x6CAEDC)); }
        var snow = new Canvas(11, 11);
        snow.Line(5, 1, 5, 9, Hex(0x8FB8E0));
        snow.Line(1, 5, 9, 5, Hex(0x8FB8E0));
        snow.Line(2, 2, 8, 8, Hex(0xBFD8F0));
        snow.Line(2, 8, 8, 2, Hex(0xBFD8F0));
        snow.Set(5, 5, Color.White);
        WeatherIcon = new[] { Bake(sun, "w_sun"), Bake(rain, "w_rain"), Bake(snow, "w_snow") };

        var spring = new Canvas(9, 9);
        foreach (var (x, y) in new[] { (4, 1), (1, 4), (7, 4), (4, 7), (2, 2), (6, 2), (2, 6), (6, 6) }) spring.Set(x, y, Hex(0xEC7FA4));
        spring.Ellipse(4.5f, 4.5f, 2, 2, Hex(0xF7B6CC));
        spring.Set(4, 4, Hex(0xF2D14B));
        var summer = new Canvas(9, 9);
        summer.Ellipse(4.5f, 4.5f, 3, 3, Hex(0xF2C14E));
        summer.Set(3, 3, Hex(0xFFE9A8));
        var fall = new Canvas(9, 9);
        fall.Poly(Hex(0xD9822E), new Vector2(4.5f, 0), new Vector2(8.5f, 4), new Vector2(4.5f, 8.5f), new Vector2(0.5f, 4));
        fall.Line(4, 2, 4, 8, Hex(0x9A4A1E));
        var winter = new Canvas(9, 9);
        winter.Line(4, 0, 4, 8, Hex(0x8FB8E0));
        winter.Line(0, 4, 8, 4, Hex(0x8FB8E0));
        winter.Line(1, 1, 7, 7, Hex(0xBFD8F0));
        winter.Line(1, 7, 7, 1, Hex(0xBFD8F0));
        SeasonIcon = new[] { Bake(spring, "s_spring"), Bake(summer, "s_summer"), Bake(fall, "s_fall"), Bake(winter, "s_winter") };

        var drop = new Canvas(5, 7);
        drop.Ascii(new[] { "..b..", "..b..", ".bbb.", "bblbb", "bbbbb", "bbbbb", ".bbb." },
            new Dictionary<char, Color> { ['b'] = Hex(0x4B90C2), ['l'] = Hex(0xBFE3F5) });
        Drop = Bake(drop, "drop");
    }
}
