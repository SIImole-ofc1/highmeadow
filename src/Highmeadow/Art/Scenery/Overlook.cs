using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>What the light is like over the valley.</summary>
public enum Daylight { Dawn, Day, Evening, Night }

/// <summary>What there is of the big view: the valley, or only the old tree's bough, or a beam, to hang things from in front of another picture.</summary>
public enum Around { Valley, Bough, Beam }

/// <summary>
/// One layer of the big view, cut down to what's painted on it. It lies somewhere in depth: the nearer ones slide
/// further as the view leans, and come towards you faster when it moves forward.
/// </summary>
public sealed class ViewLayer
{
    public string Name = "";
    public required Color[] Px;
    public required int W, H;
    /// <summary>Where its top left corner lies: 0, 0 is the corner of the screen while the view is at rest.</summary>
    public required float X, Y;
    /// <summary>How far it moves: next to nothing for the sky, 1 for what's right in front, more for what's nearer than that.</summary>
    public required float Depth;
    /// <summary>How far the wind bends each spot of it (0 to 255), for every fourth pixel; null if it stands still.</summary>
    public byte[]? Sway;
    public int SwayW, SwayH;
    /// <summary>Its own way across in pixels a second, for the clouds.</summary>
    public float Drift;
    /// <summary>What moves right in front of it.</summary>
    public readonly List<Stir> Life = new();
}

/// <summary>
/// The view behind the title: the whole valley from the top of a hill, where the player's farmer sits by an old tree
/// with the cat. The castle over its falls, the river, the village, the mill, all under a big sky. It's painted for the
/// time of year and the time of day, in many layers, for a view that leans, sinks down from the sky and flies out over
/// the valley.
/// </summary>
public sealed partial class Overlook
{
    /// <summary>How far the layers reach past the screen at its sides and its foot, in pixels.</summary>
    public const int Side = 48, Below = 26;
    /// <summary>The cat's frames: for every way its head can look (left, at the valley, right), its tail once to and fro.</summary>
    public const int CatHeads = 3, CatTails = 10;

    public required int ViewW, ViewH;
    public required Season Season;
    public required Daylight Light;
    public required bool Rain;
    public required IReadOnlyList<ViewLayer> Layers;
    /// <summary>How far the sky goes on above the screen.</summary>
    public required int Above;
    /// <summary>The old tree's long bough, from its trunk to its end: what's hung on it hangs from here.</summary>
    public required V2[] Bough;
    /// <summary>The middle of the village: where the view flies to.</summary>
    public required V2 Village;
    /// <summary>The sun or the moon, the farmer's lantern and where the cat sits.</summary>
    public required V2 Sun, Lamp, Cat;
    /// <summary>The colour of the light on what's near, for things that are hung up in the picture.</summary>
    public required Color Tint;
    public float U => ViewH / 400f;
    public Around What = Around.Valley;

    /// <summary>The long bough of the oak at a spot across the screen: its middle there, and how thick it is.</summary>
    public (V2 At, float Thick) BoughAt(float x)
    {
        float len = 0, here = 0;
        var at = Bough[^1];
        for (int i = 1; i < Bough.Length; i++)
        {
            V2 a = Bough[i - 1], b = Bough[i];
            float l = V2.Distance(a, b);
            if (a.X <= x && b.X > x) { at = V2.Lerp(a, b, (x - a.X) / (b.X - a.X)); here = len + l * (x - a.X) / (b.X - a.X); }
            len += l;
        }
        return (at, (What == Around.Beam ? BeamThick : BoughThick(here / len)) * U);
    }

    /// <summary>How thick the bough is so far along it (0 at the trunk, 1 at its tip), on a screen 400 high.</summary>
    static float BoughThick(float t) => 32 * MathF.Pow(MathF.Max(0, 1 - t), 0.75f) + 5;

    const float BeamThick = 30;

    /// <summary>
    /// Only the old tree's bough, or a beam under a roof, with nothing behind it: for hanging the menu in front of another
    /// picture. tint is the light of that picture.
    /// </summary>
    public static Overlook Alone(int viewW, int viewH, Around what, Season season, Daylight light, bool rain, Color tint, int seed = 7)
    {
        // (A beam is lit by the lamps of its room, whatever it's like outside.)
        bool beam = what == Around.Beam;
        var o = new Hand(new Easel(viewW, viewH, seed, new Appearance(), null, Side, Below), viewW, viewH, season, beam ? Daylight.Evening : light, rain && !beam && season != Season.Winter).Alone(what);
        (o.Tint, o.Light) = (tint, light);
        return o;
    }

    /// <summary>The light at an hour of the day: it gets dark sooner in winter.</summary>
    public static Daylight At(float hour, Season season)
    {
        float up = season switch { Season.Winter => 7.2f, Season.Fall => 6.4f, Season.Spring => 5.8f, _ => 5.2f };
        float down = season switch { Season.Winter => 16.2f, Season.Fall => 17.6f, Season.Spring => 18.6f, _ => 19.6f };
        return hour < up || hour >= down + 2 ? Daylight.Night : hour < up + 2 ? Daylight.Dawn : hour < down - 0.6f ? Daylight.Day : Daylight.Evening;
    }

    /// <summary>Paints it for a screen this big (in the game's own pixels). Safe on any thread.</summary>
    public static Overlook Paint(int viewW, int viewH, Season season, Daylight light, bool rain, Appearance look, int seed = 7)
        => new Hand(new Easel(viewW, viewH, seed, look, null, Side, Below), viewW, viewH, season, light, rain && season != Season.Winter).Work();

    /// <summary>
    /// A small picture of the valley, as a photograph has it: only what lies below the hill, painted three times as big
    /// and made smaller, so that it's as fine as it can be.
    /// </summary>
    public static Canvas Photograph(int w, int h, Season season, Daylight light)
    {
        const int k = 3;
        // The photograph shows the middle of a wider view: the castle, the river and the village under it.
        int vw = (int)(w * k * 1.18f), vh = (int)(h * k * 1.24f), x0 = (int)(vw * 0.145f), y0 = (int)(vh * 0.10f);
        var view = new Hand(new Easel(vw, vh, 7, new Appearance(), null, Side, Below), vw, vh, season, light, false).Work(near: false);
        var sum = new V3[w * h];
        var line = new V3[w * k];
        for (int y = 0; y < h * k; y++)
        {
            Array.Clear(line);
            foreach (var l in view.Layers)
            {
                int ly = y + y0 - (int)l.Y;
                if (ly < 0 || ly >= l.H) continue;
                for (int x = 0; x < w * k; x++)
                {
                    int lx = x + x0 - (int)l.X;
                    if (lx < 0 || lx >= l.W) continue;
                    var c = l.Px[ly * l.W + lx];
                    if (c.A == 0) continue;
                    line[x] = line[x] * (1 - c.A / 255f) + new V3(c.R, c.G, c.B);
                }
            }
            for (int x = 0; x < w * k; x++) sum[y / k * w + x / k] += line[x];
        }
        var o = new Canvas(w, h);
        for (int i = 0; i < sum.Length; i++) { var c = sum[i] / (k * k); o.Px[i] = new Color((int)Math.Min(255, c.X), (int)Math.Min(255, c.Y), (int)Math.Min(255, c.Z)); }
        return o;
    }

    /// <summary>The colours a time of day gives to everything.</summary>
    sealed record Mood(Ramp Sky, Ramp Cloud, V2 Sun, uint Glow, uint Air, float Thick, Func<V3, V3> Under, bool Lamps, float Tone);

    /// <summary>
    /// Changes colours as the light does: how dark the darkest and how light the lightest get, how much colour is left,
    /// and which way the shadows and the lights are tinted (both in <see cref="Tone.Lab"/>).
    /// </summary>
    static Func<V3, V3> Grade(float lo, float hi, float curve, float colour, V2 dark, V2 light) => c =>
    {
        var l = Tone.Lab(c);
        float t = Math.Clamp(l.X, 0, 1);
        return Tone.FromLab(new V3(lo + (hi - lo) * MathF.Pow(t, curve), l.Y * colour + dark.X + (light.X - dark.X) * t, l.Z * colour + dark.Y + (light.Y - dark.Y) * t));
    };

    static Mood MoodOf(Daylight light, Season season, bool rain)
    {
        bool winter = season == Season.Winter, fall = season == Season.Fall;
        if (rain)
            return light == Daylight.Night
                ? new(new Ramp(0x060812, 0x0B1020, 0x141C30, 0x202C42, 0x2E3E54), new Ramp(0x0C101E, 0x182034, 0x2A3850), new(0.46f, 0.30f), 0x5A7090, 0x24344C, 1.1f, Grade(0.06f, 0.52f, 1.05f, 0.42f, new(-0.004f, -0.040f), new(-0.014f, -0.034f)), true, -0.02f)
                : new(new Ramp(0x26323C, 0x3A4A56, 0x566A78, 0x7C90A0, 0xA4B4C0, 0xC4CED4), new Ramp(0x3A4854, 0x647684, 0xA8B6C0), new(0.46f, 0.20f), 0xC8D4DC, 0x9AAAB8, 1.25f, Grade(0.05f, 0.80f, 1.05f, 0.66f, new(-0.006f, -0.022f), new(-0.010f, -0.014f)), true, -0.03f);
        return light switch
        {
            Daylight.Dawn => new(
                winter ? new Ramp(0x46568E, 0x6A74AC, 0x9C94C0, 0xCCACC4, 0xF0C4BC, 0xFFDDB8, 0xFFF0D0) : new Ramp(0x33488C, 0x5464A8, 0x8A80B8, 0xC69ABA, 0xF2B2A2, 0xFFD096, 0xFFEBB8),
                new Ramp(0x7A76A8, 0xA48CB2, 0xD8A0AC, 0xF8BE9E, 0xFFE2B0, 0xFFF8DC), new(0.905f, 0.375f), 0xFFD8A0, winter ? 0xD8BCCCu : 0xE4B4B4, 1.15f,
                Grade(0.07f, 0.97f, 1.0f, 0.92f, new(0.012f, -0.034f), new(0.018f, 0.030f)), true, 0),
            Daylight.Evening => new(
                new Ramp(0x2A2C66, 0x46397C, 0x764C8E, 0xB4648A, 0xE98470, 0xFFAE5A, 0xFFDA84),
                new Ramp(0x5C4078, 0x8E507E, 0xCC6A74, 0xF6985E, 0xFFCC7A, 0xFFF0B8), new(0.452f, 0.435f), 0xFFC870, 0xDC9078, 1.05f,
                Grade(0.03f, 0.97f, 1.08f, 1.0f, new(0.024f, -0.038f), new(0.028f, 0.060f)), true, 0),
            Daylight.Night => new(
                winter ? new Ramp(0x070C26, 0x0D1838, 0x172A52, 0x244068, 0x38587E, 0x587C98) : new Ramp(0x060922, 0x0A1232, 0x11204A, 0x1A3460, 0x2A4C78, 0x44708E),
                new Ramp(0x121A38, 0x1E2C50, 0x34486E, 0x5C7A98, 0x9CBCC8, 0xDCEEE8), new(0.458f, 0.315f), 0xA8D0F0, winter ? 0x38547Cu : 0x263F68, 0.95f,
                Grade(0.085f, 0.70f, 1.0f, 0.68f, new(-0.004f, -0.056f), new(-0.020f, -0.032f)), true, 0),
            _ => new(
                winter ? new Ramp(0x4080C4, 0x5C9AD4, 0x84B8E2, 0xB0D4EC, 0xD8EAF2, 0xF0F6F4) : fall ? new Ramp(0x2C66B4, 0x4484C8, 0x6CA4D8, 0x9CC4DE, 0xD0DED4, 0xF6EBCC) : new Ramp(0x2462BC, 0x3880D2, 0x58A0E2, 0x86C0EE, 0xB6DEF2, 0xE2F4EE),
                new Ramp(0x7C98C0, 0xA2BCDA, 0xCADCEC, 0xEAF4FA, 0xFFFFFF), new(0.34f, -0.05f), 0xFFF6D8, winter ? 0xC4D8E8u : 0xA6CCE2, 0.95f,
                Grade(0.0f, 1.0f, 1.0f, 1.06f, new(-0.004f, -0.018f), new(0, 0.012f)), false, 0),
        };
    }

    /// <summary>The painter at work on one of them.</summary>
    sealed partial class Hand
    {
        readonly Easel e;
        readonly float U;
        readonly int W, H, VW, VH;
        readonly Season season;
        readonly Daylight light;
        readonly bool rain, night, winter, dusk;
        readonly Mood m;
        readonly Random rng;
        /// <summary>Which way the light comes from, for things in the valley and up here, and which side that is.</summary>
        readonly V2 toSun;
        readonly float sunSide;
        readonly List<(ViewLayer Of, Sheet From)> _made = new();
        readonly Dictionary<Sheet, Func<float, float, float>> _sway = new();
        readonly List<(Sheet S, string Name)> _names = new();
        int _above;
        Sheet _sky = null!;
        readonly List<(Sheet S, float X, float Y, float Depth, float Drift)> _clouds = new();
        V2[] _bough = Array.Empty<V2>();
        V2 _village, _lamp, _cat;

        public Hand(Easel easel, int viewW, int viewH, Season s, Daylight l, bool wet)
        {
            e = easel;
            (U, W, H, VW, VH) = (e.U, e.W, e.H, viewW, viewH);
            (season, light, rain) = (s, l, wet);
            (night, winter, dusk) = (l == Daylight.Night, s == Season.Winter, l is Daylight.Evening or Daylight.Dawn);
            m = MoodOf(l, s, wet);
            rng = e.Rng;
            e.Colours = 104;
            var d = new V2((m.Sun.X - 0.62f) * VW, (m.Sun.Y - 0.72f) * VH);
            toSun = V2.Normalize(rain ? V(0.1f, -1) : d);
            sunSide = toSun.X < 0 ? -1 : 1;
        }

        static V2 V(float x, float y) => new(x, y);
        float X(float f) => e.X(f);
        float Y(float f) => e.Y(f);
        float R() => (float)rng.NextDouble();
        /// <summary>Where across the screen a spot of a sheet is: 0 at its left edge, 1 at its right.</summary>
        float F(float x) => (x - e.Side) / VW;

        /// <summary>A thing's own colours in this light, and behind so much air (0 near to 1 far off).</summary>
        Ramp In(Ramp r, float far = 0) => far <= 0 ? r.Map(m.Under) : r.Map(m.Under).Through(m.Air, Math.Min(0.92f, far * m.Thick));

        Sheet New(string name, float depth, Func<float, float, float>? sway = null)
        {
            var s = e.Sheet(depth);
            _names.Add((s, name));
            if (sway != null) _sway[s] = sway;
            return s;
        }

        /// <summary>Paints all of it; without what's near, only as far as the slope below the hill.</summary>
        public Overlook Work(bool near = true)
        {
            Sky();
            Clouds();
            Mountains();
            Castle();
            Woods();
            Valley();
            Knoll();
            Slope();
            if (near)
            {
                Hilltop();
                Tree();
                Front();
            }
            return Finish();
        }

        /// <summary>Only what the menu hangs from.</summary>
        public Overlook Alone(Around what)
        {
            _what = what;
            e.Colours = 56;
            _village = V(X(0.55f), Y(0.45f));
            if (what == Around.Beam) Beam();
            else Tree();
            return Finish();
        }

        Around _what;

        // ───────────────────────── The sky ─────────────────────────

        float Hz => Y(0.475f);

        void Sky()
        {
            _above = (int)(150 * U);
            float full = Hz + _above;
            var s = _sky = new Sheet(W, (int)(full + 26 * U), 0.02f);
            var at = V(X(m.Sun.X), Y(m.Sun.Y) + _above);
            if (rain) Brush.Overcast(s, full, m.Sky, 17, U * 1.2f, night ? 0.4f : 0.6f);
            else Brush.Sky(s, full, m.Sky, 11, 0.06f);
            s.Each(0, (int)full, W, s.H, (_, _) => m.Sky[1]);
            if (rain) return;
            if (night)
            {
                // The Milky Way across it, then the stars.
                s.Over(0, 0, W, (int)full, (x, y, was) =>
                {
                    float along = (x - W * 0.62f) * 0.55f + (y - full * 0.38f) * 0.84f, across = ((x - W * 0.62f) * 0.84f - (y - full * 0.38f) * 0.55f) / (58 * U);
                    float band = MathF.Exp(-across * across), dust = N.F(x / (46 * U), y / (34 * U), 91, 5), rift = N.F(x / (70 * U) + 5, y / (26 * U), 93, 4);
                    float k = band * MathF.Max(0, dust * 1.5f - 0.42f) * (1 - 0.75f * N.Smooth(0.50f, 0.66f, rift) * MathF.Exp(-across * across * 5)) * (1 - 0.7f * y / full);
                    return was + (Tone.Mix(Tone.Rgb(0x5A6CB4), Tone.Rgb(0xC8B4D8), dust) - was * 0.3f) * MathF.Min(0.5f, k * 0.62f);
                });
                Brush.Stars(s, full, (int)(W * full / 520), rng);
                var glint = Enumerable.Range(0, 60).Select(_ => (R() * W, R() * full * 0.8f - _above));
                _twinkle = new Glitter(e, glint, 0xF4F8FF, 0.9f, 0.5f, 1, 3);
            }
            else if (dusk) Brush.Stars(s, full * 0.42f, 60, rng);
            if (light == Daylight.Day)
            {
                Brush.Glow(s, at.X, at.Y, 330 * U, 240 * U, m.Glow, 0.55f);
                return;
            }
            if (night)
            {
                Brush.Glow(s, at.X, at.Y, 300 * U, 200 * U, 0x5C94D0, 0.42f, 1.7f);
                Brush.Moon(s, at.X, at.Y, 25 * U, 0xFFF9E4, 0xB8D8F0, 96 * U, 0.75f, 0);
                // Its craters and the shade along one side, so that it's a ball and not a disc.
                float r = 25 * U;
                s.Over((int)(at.X - r), (int)(at.Y - r), (int)(at.X + r) + 1, (int)(at.Y + r) + 1, (x, y, was) =>
                {
                    float dx = (x + 0.5f - at.X) / r, dy = (y + 0.5f - at.Y) / r, d = dx * dx + dy * dy;
                    if (d > 1) return was;
                    float shade = N.Smooth(0.2f, 1.1f, d * 0.7f + (dx * 0.6f + dy * 0.6f) * 0.5f);
                    foreach (var (cx, cy, cr) in Craters)
                    {
                        float q = V2.Distance(V(dx, dy), V(cx, cy)) / cr;
                        if (q < 1) shade += 0.16f;
                        else if (q < 1.3f && dx - cx + dy - cy > 0) shade -= 0.12f;
                    }
                    return Tone.Mix(was, Tone.Rgb(0x8AA4C4), Math.Clamp(shade * 0.55f, 0, 1));
                });
                // Thin cloud passing in front of it, silver along its edges.
                Brush.Streaks(s, at.Y - 84 * U, at.Y + 70 * U, new Ramp(0x16244C, 0x243864, 0x40608E, 0x7C9CC0), 61, 0.24f, -1, 230 * U, 16 * U);
                return;
            }
            // A low sun: long bands of cloud lit from below, and shafts of light.
            Brush.Glow(s, at.X, at.Y, 340 * U, 150 * U, m.Glow, 0.75f);
            Brush.Streaks(s, _above * 0.2f, _above + Y(0.30f), Heaps.Through(m.Glow, 0.10f), light == Daylight.Dawn ? 52 : 38, 0.30f, 1, 230 * U, 24 * U);
            Brush.Streaks(s, _above + Y(0.26f), full - 10 * U, m.Cloud.Through(m.Glow, 0.16f), light == Daylight.Dawn ? 57 : 33, 0.28f, 1, 190 * U, 10 * U);
            Brush.Glow(s, at.X, at.Y, 130 * U, 60 * U, m.Glow, 0.8f);
            Brush.Disc(s, at.X, at.Y, 15 * U, 0xFFFDEC, m.Glow, 66 * U, 0.85f);
            Brush.Rays(s, at.X, at.Y, -2.9f, -0.24f, 420 * U, m.Glow, 0.26f, 8, 5);
        }

        Glitter? _twinkle;
        static readonly (float X, float Y, float R)[] Craters = { (-0.34f, -0.30f, 0.17f), (0.20f, -0.52f, 0.10f), (0.42f, 0.10f, 0.19f), (-0.10f, 0.46f, 0.15f), (-0.55f, 0.22f, 0.09f), (0.06f, 0.02f, 0.08f) };

        /// <summary>Heaped clouds in this light, from their shadow to where the sun or the moon catches them.</summary>
        Ramp Heaps => light switch
        {
            Daylight.Dawn => new(0x9A8CB8, 0xC49CBC, 0xEAB4B4, 0xFFD0AE, 0xFFEAC8, 0xFFFBEA),
            Daylight.Evening => new(0x7E5C92, 0xAE6C94, 0xE08A86, 0xFFB27A, 0xFFDA96, 0xFFF6CE),
            Daylight.Night => new(0x16224A, 0x22325E, 0x344A78, 0x4E6A94, 0x7492B4, 0xB4CCDC),
            _ => m.Cloud,
        };

        /// <summary>Clouds, each on a sheet of its own, to drift past one another.</summary>
        void Clouds()
        {
            if (rain) return;
            var l3 = new V3(toSun.X * 0.8f, light is Daylight.Evening or Daylight.Dawn ? 0.35f : -0.7f, 0.4f);
            void One(float x, float y, float wide, float high, float puff, float depth, float drift, int seed, float solid = 1)
            {
                int w = (int)(wide * U) + 8, h = (int)((high + puff * 1.6f) * U) + 6;
                var s = new Sheet(w, h, depth);
                Brush.Cumulus(s, 4, w - 4, h - puff * 0.5f * U, puff * 1.1f * U, Heaps, l3, seed, puff * U, 7, solid);
                _clouds.Add((s, X(x) - w / 2f, Y(y) - h, depth, drift * U));
            }
            if (light == Daylight.Day)
            {
                One(0.10f, 0.42f, 150, 34, 9, 0.030f, 0.8f, 5);
                One(0.52f, 0.40f, 190, 40, 10, 0.032f, 0.8f, 23);
                One(0.98f, 0.43f, 170, 44, 10, 0.034f, 0.8f, 41);
                One(0.30f, 0.30f, 210, 74, 16, 0.045f, 1.7f, 12);
                One(0.80f, 0.27f, 270, 96, 19, 0.050f, 1.9f, 31);
                One(1.25f, 0.20f, 180, 54, 13, 0.055f, 2.6f, 8);
                One(0.02f, 0.10f, 200, 60, 14, 0.055f, 2.6f, 77);
            }
            else if (dusk)
            {
                One(0.16f, 0.37f, 170, 40, 11, 0.030f, 0.7f, 5);
                One(0.82f, 0.31f, 300, 104, 20, 0.040f, 1.1f, 31);
                One(1.30f, 0.22f, 190, 50, 13, 0.050f, 1.8f, 41);
            }
            else
            {
                One(0.22f, 0.35f, 190, 40, 12, 0.030f, 0.8f, 5);
                One(0.78f, 0.27f, 250, 66, 17, 0.040f, 1.2f, 31);
                One(1.30f, 0.18f, 190, 44, 13, 0.050f, 1.9f, 41);
            }
        }

        // ───────────────────────── Mountains and the castle ─────────────────────────

        static readonly Ramp Crags = new(0x241F34, 0x443C54, 0x6E6478, 0xA0949C, 0xD4C6BC, 0xF6ECDC);
        static readonly Ramp Snows = new(0x5E76A4, 0x92A8CC, 0xC2D4E8, 0xE8F2FA, 0xFFFFFF);

        void Mountains()
        {
            // Two ranges, the farther one all snow.
            var far = New("far range", 0.05f);
            Brush.Peaks(far, Brush.Range(Hz + 8 * U, 5, 0.5f, (X(-0.02f), 66 * U, 150 * U), (X(0.17f), 84 * U, 140 * U), (X(0.33f), 62 * U, 120 * U), (X(0.60f), 104 * U, 160 * U), (X(0.99f), 92 * U, 150 * U)),
                Hz + 24 * U, In(Crags, 0.62f), In(Snows, 0.42f), toSun, 5, Hz - (winter ? -30 : 26) * U, 30 * U, 0.52f);
            var mid = New("mountains", 0.075f);
            Brush.Peaks(mid, Brush.Range(Hz + 14 * U, 9, 0.62f, (X(0.06f), 48 * U, 110 * U), (X(0.27f), 58 * U, 110 * U), (X(0.505f), 40 * U, 90 * U), (X(0.72f), 118 * U, 150 * U), (X(0.86f), 74 * U, 110 * U), (X(1.05f), 82 * U, 130 * U)),
                Hz + 40 * U, In(Crags, 0.40f), In(Snows, 0.20f), toSun, 19, Hz - (winter ? -20 : 46) * U, 26 * U, 0.50f);
            Brush.Haze(mid, Hz - 40 * U, Hz + 60 * U, m.Air, 0.55f * m.Thick, 5, 0.5f);
        }

        void Castle()
        {
            // A long wooded shoulder of the mountains, and the crag that stands out of it.
            var s = New("castle", 0.11f);
            var pines = In(new Ramp(0x0E1E24, 0x1C3630, 0x32543A, 0x587A48, 0x90A866), 0.40f);
            var white = In(Snows, 0.3f);
            float Back(float x) => Hz + (6 - 30 * N.F(x / (80 * U), 2, 14, 4) - 16 * N.Smooth(0.52f, 0.78f, F(x))) * U;
            var ground = In(Grass(), 0.45f);
            Brush.Slope(s, Back, Y(0.60f), ground, (x, y) => 0.36f + (N.F(x / 24f, y / 8f, 6, 3) - 0.5f) * 0.5f, rng, 3, 6, 0.2f);
            foreach (var (tx, ty) in Enumerable.Range(0, 190).Select(_ => { float x = R() * W; return (x, Back(x) + (2 + 40 * R()) * U); }).OrderBy(p => p.Item2))
                Brush.Spruce(s, tx, ty, (9 + 8 * R()) * U, pines, toSun, rng.Next(9999), winter ? 0.7f : 0, white);
            Brush.Haze(s, Hz - 14 * U, Hz + 46 * U, m.Air, 0.46f * m.Thick, 9, 0.6f);

            var c = New("crag", 0.13f);
            var rock = In(new Ramp(0x1C1A2A, 0x383446, 0x5E5866, 0x8C8486, 0xC2B6A6, 0xEEE4CC), 0.20f);
            float mid = X(0.838f), wide = 74 * U, top = Y(0.405f), foot = Y(0.565f);
            float Edge(float y, int side) => mid + side * (wide * (0.62f + 0.5f * (y - top) / (foot - top)) + (N.R(side + 3, y / (12 * U), 21, 3) - 0.5f) * 15 * U);
            float Top(float x) => top + 12 * U * MathF.Pow(MathF.Abs(x - mid) / wide, 2) + (N.V(x / (8 * U), 3, 5) - 0.5f) * 5 * U;
            Brush.Rock(c, (int)(mid - wide * 1.5f), (int)(top - 6 * U), (int)(mid + wide * 1.5f), (int)foot, (x, y) => y >= Top(x) && x > Edge(y, -1) && x < Edge(y, 1), rock,
                (x, y) => 0.48f + (x - mid) / wide * toSun.X * 0.22f - (y - top) / (foot - top) * 0.2f, toSun, 21, 10 * U, 1.7f);
            var turf = In(Grass(), 0.22f);
            for (int x = (int)(mid - wide * 1.3f); x < mid + wide * 1.3f; x++)
            {
                int ty = (int)Top(x), n = (int)((2 + 4 * N.V(x / (6 * U), 1, 3)) * U) + 1;
                for (int y = ty; y < ty + n; y++) if (c.Has(x, y)) c.Set(x, y, turf[0.66f - (y - ty) / (float)n * 0.4f]);
            }
            var wall = In(new Ramp(0x2A2632, 0x4E4652, 0x7E7474, 0xB0A492, 0xDCD0B4, 0xFAF2D8), 0.14f);
            var roof = In(winter ? new Ramp(0x4A5C84, 0x9CB2D2, 0xE8F2FC) : new Ramp(0x1A2040, 0x2E3A62, 0x4C5C8A, 0x7E90B4, 0xB4C2D4), 0.14f);
            float B(float dx) => Top(mid + dx * U) + 3 * U;
            float lamps = m.Lamps ? 0.75f : 0;
            void Tower(float dx, float up, float w, float h, bool roofed, int seed) => Build.Tower(c, mid + dx * U, B(dx) - up * U, w * U, h * U, wall, 0.50f, sunSide, seed, roofed, roof, lamps);
            void Wall(float a, float b, float up, float h, int seed) => Build.Curtain(c, mid + a * U, mid + b * U, B(a) - up * U, B(b) - up * U, h * U, wall, 0.48f, seed, 2.6f * U);
            Tower(3, 12, 14, 50, true, 3); Tower(-15, 9, 11, 36, true, 5);
            Wall(-24, 24, 3, 22, 9);
            Tower(24, 4, 11, 33, true, 7);
            Wall(-42, 42, -1, 14, 11);
            Tower(-34, -2, 11, 28, true, 15); Tower(42, -2, 10, 24, false, 13); Tower(-47, -3, 9, 21, false, 17);
            for (int y = 0; y < 9 * U; y++) for (int x = (int)(-3 * U); x <= 3 * U; x++) if (y < 6 * U || x * x + (y - 6 * U) * (y - 6 * U) < 9 * U * U) c.Set((int)(mid - 22 * U) + x, (int)B(-22) - y, m.Lamps ? Tone.Mix(Build.Lit, Tone.Rgb(0x3A1C18), 0.35f) : wall[0.04f]);
            foreach (var (dx, y, sz) in new[] { (3f, B(3) - (12 + 50 + 23) * U, 1f), (-34f, B(-34) - (-2 + 28 + 18) * U, 0.8f) })
                e.Stir(Pennant(mid + dx * U, y, 10 * U * sz, 4.4f * U * sz, 0xE0483C));
            // The falls come out of the rock under the walls.
            var water = In(new Ramp(0x6E90B8, 0xA8C8E0, 0xDCEEF6, 0xFFFFFF), 0.06f);
            void Falls(float dx, float y0, float w0, float w1)
            {
                float cx = mid + dx * U, a = top + y0 * U, b = foot + 5 * U;
                for (int y = (int)a; y < b; y++)
                {
                    float k = (y - a) / (b - a), w = (w0 + (w1 - w0) * MathF.Sqrt(k)) * U / 2;
                    for (int q = (int)-w; q <= w; q++) if (MathF.Abs(q) / (w + 0.1f) + (N.V(q / 1.5f, y / (7 * U), 6) - 0.5f) * 0.5f < 1) c.Set((int)cx + q, y, water[0.72f + (N.V(q / 1.3f, y / (10 * U), 4) - 0.5f) * 0.8f - k * 0.12f]);
                }
                e.Stir(new Fall(e, cx, a, b, w0 * U, w1 * U, night ? 0xB8D4F0u : 0xFFFFFF));
            }
            Falls(-6, 17, 5, 10);
            Falls(33, 24, 3, 5);
            Brush.Haze(c, foot - 26 * U, foot + 12 * U, m.Air, 0.7f * m.Thick, 9, 0.5f);
            if (m.Lamps) e.Stir(new Flicker(new[] { (mid - 22 * U, B(-22) - 4 * U, 13 * U), (mid + 3 * U, B(3) - 34 * U, 16 * U) }, 0xFFA848, night ? 0.4f : 0.2f, 0.2f, 3));
            if (!night && !rain) e.Stir(new Birds(e, 7, X(0.70f), Y(0.36f), 90 * U, light == Daylight.Day ? 0x3A4A6Au : 0x4A3454));
        }

        /// <summary>Grass and what's under it at this time of year, in plain light.</summary>
        Ramp Grass() => season switch
        {
            Season.Spring => new(0x14301E, 0x285428, 0x4A8432, 0x80B446, 0xBCDA6C, 0xECF6A6),
            Season.Summer => new(0x15301A, 0x2C5424, 0x52802C, 0x8AAA3C, 0xC6CC5C, 0xF2EC98),
            Season.Fall => new(0x33231A, 0x5C4420, 0x926C2A, 0xC4983C, 0xE8C662, 0xFBEBA4),
            _ => new(0x586E98, 0x8299BE, 0xACC2DC, 0xD0E0EE, 0xEAF3FA, 0xFFFFFF),
        };

        static readonly Ramp Green = new(0x10261C, 0x204626, 0x3A6E30, 0x669A40, 0xA2C658, 0xDEEC94);
        static readonly Ramp Lush = new(0x102818, 0x204A20, 0x3C742A, 0x6C9E38, 0xA8C850, 0xE4EC90);
        static readonly Ramp Blossom = new(0x6A3452, 0xA25478, 0xD884A2, 0xF4B2C4, 0xFFD8E0, 0xFFF6F4);
        static readonly Ramp Cream = new(0x6E5A66, 0xA89098, 0xD8C4C0, 0xF4E6DA, 0xFFF8EC);
        static readonly Ramp Russet = new(0x4A1814, 0x862C1A, 0xC65222, 0xEC8830, 0xFCBE50, 0xFFE89A);
        static readonly Ramp Gold = new(0x4E2E10, 0x8E5C18, 0xD0962A, 0xF4C444, 0xFFE67C, 0xFFF8BC);
        static readonly Ramp Red = new(0x3E0E16, 0x7A1A20, 0xB4302A, 0xDE5A3A, 0xF89058, 0xFFCC8C);
        static readonly Ramp Rime = new(0x44506E, 0x6E7EA0, 0xA6B6D0, 0xDCE8F4, 0xFFFFFF);

        /// <summary>The leaves of a tree in the valley: what colour, for this one.</summary>
        Ramp Leaves(int n) => season switch
        {
            Season.Spring => (n % 5) switch { 0 => Blossom, 1 => Cream, _ => Green },
            Season.Summer => n % 3 == 0 ? Green : Lush,
            Season.Fall => (n % 4) switch { 0 => Gold, 1 => Red, _ => Russet },
            _ => Rime,
        };

        /// <summary>A flag streaming from a pole.</summary>
        Frames Pennant(float x, float y, float len, float high, uint colour)
        {
            const int n = 14;
            int w = (int)len + 3, h = (int)(high * 2.2f) + 4;
            var r = In(Ramp.Of(Highmeadow.Engine.ColorX.Hex(colour)), 0.1f);
            var pole = In(Build.Iron);
            var all = new Color[n][];
            for (int f = 0; f < n; f++)
            {
                var s = new Sheet(w, h, 0);
                for (int q = 0; q < h; q++) s.Set(0, q, pole[0.5f]);
                for (int a = 1; a < len; a++)
                {
                    float u = a / len, turn = u * 6 - f / (float)n * MathF.Tau, half = high * 0.5f * (1 - u * 0.7f);
                    for (float q = -half; q <= half; q++) s.Set(a, (int)(high * 0.75f + MathF.Sin(turn) * u * high * 0.3f + q), r[0.56f - MathF.Cos(turn) * 0.24f - q / high * 0.14f]);
                }
                all[f] = e.Colour(s);
            }
            return new Frames(x, y, w, h, all, 12);
        }

        // ───────────────────────── Everything together ─────────────────────────

        Overlook Finish()
        {
            // The colours are chosen for what's seen while the view is at rest, and for the sky above it.
            var seen = new List<V3>();
            for (int y = 0; y < VH; y++)
                for (int x = e.Side + (y * 3) % 7; x < e.Side + VW; x += 7)
                {
                    bool got = false;
                    for (int k = e.Sheets.Count - 1; k >= 0 && !got; k--)
                    {
                        var s = e.Sheets[k];
                        if (s.Soft || s.A[y * s.W + x] <= 0.5f) continue;
                        seen.Add(Tone.Lab(s.C[y * s.W + x]));
                        got = true;
                    }
                    if (!got && _what == Around.Valley && y + _above < _sky.H) seen.Add(Tone.Lab(_sky.C[(y + _above) * W + x]));
                }
            if (_what != Around.Valley) _sky = new Sheet(1, 1, 0.02f);
            for (int i = 0; i < _above * W; i += 29) seen.Add(Tone.Lab(_sky.C[i]));
            foreach (var c in _clouds) for (int i = 0; i < c.S.C.Length; i += 23) if (c.S.A[i] > 0.5f) seen.Add(Tone.Lab(c.S.C[i]));
            if (seen.Count == 0) seen.Add(default);
            Picture.Settle(e.Sheets.Append(_sky).Concat(_clouds.Select(c => c.S)), seen, e.Colours, e.Seed);

            var layers = new List<ViewLayer>();
            var sky = new ViewLayer { Name = "sky", Px = _sky.Px!, W = _sky.W, H = _sky.H, X = -e.Side, Y = -_above, Depth = 0.02f };
            if (_twinkle != null) sky.Life.Add(_twinkle);
            if (night) sky.Life.Add(new Shooting(e, W, Hz * 0.8f, 0xE8F4FF));
            if (_what == Around.Valley) layers.Add(sky);
            foreach (var c in _clouds) layers.Add(new ViewLayer { Name = "cloud", Px = c.S.Px!, W = c.S.W, H = c.S.H, X = c.X - e.Side, Y = c.Y, Depth = c.Depth, Drift = c.Drift });
            for (int i = 0; i < e.Sheets.Count; i++)
            {
                var s = e.Sheets[i];
                if (_names[i].Name is "far range" or "mountains" or "castle" or "woods" or "valley") Deepen(s, 90 * U);
                var l = Cut(s);
                l.Name = _names[i].Name;
                foreach (var life in e.Life) if (life.After == i) l.Life.Add(life);
                layers.Add(l);
            }
            var tint = light switch { Daylight.Night => new Color(176, 190, 232), Daylight.Evening => new Color(255, 226, 196), Daylight.Dawn => new Color(255, 236, 226), _ => Color.White };
            V2 Off(V2 p) => p - V(e.Side, 0);
            return new Overlook
            {
                What = _what, ViewW = VW, ViewH = VH, Season = season, Light = light, Rain = rain, Layers = layers, Above = _above, Bough = _bough.Select(Off).ToArray(),
                Village = Off(_village), Sun = V(m.Sun.X * VW, m.Sun.Y * VH), Lamp = Off(_lamp), Cat = Off(_cat), Tint = rain ? new Color(206, 216, 226) : tint,
            };
        }

        /// <summary>
        /// Lets land go on below its foot, mirrored there: nobody sees it at rest, but no gap may open under it while the
        /// layers slide past each other, or when we fly over it.
        /// </summary>
        static void Deepen(Sheet s, float by)
        {
            var px = s.Px!;
            // Its foot is the last row that's painted nearly all the way across; a tree or the river may reach below it.
            int foot = s.H - 1;
            for (; foot > 0; foot--)
            {
                int solid = 0;
                for (int x = 0; x < s.W; x++) if (px[foot * s.W + x].A == 255) solid++;
                if (solid > s.W * 0.9f) break;
            }
            for (int y = foot + 1; y < Math.Min(s.H, foot + 1 + by) && 2 * foot + 1 - y >= 0; y++)
                for (int x = 0; x < s.W; x++)
                {
                    var from = px[(2 * foot + 1 - y) * s.W + x];
                    if (px[y * s.W + x].A < 255 && from.A == 255) px[y * s.W + x] = from;
                }
        }

        /// <summary>A sheet cut down to what's on it, with how far the wind bends it.</summary>
        ViewLayer Cut(Sheet s)
        {
            int x0 = s.W, x1 = -1, y0 = s.H, y1 = -1;
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                    if (s.Px![y * s.W + x].A != 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            if (x1 < x0) (x0, x1, y0, y1) = (0, 0, 0, 0);
            bool sways = _sway.TryGetValue(s, out var bend);
            // (Room round what sways, for it to bend into.)
            if (sways) (x0, x1, y0, y1) = (Math.Max(0, x0 - 6), Math.Min(s.W - 1, x1 + 6), Math.Max(0, y0 - 6), Math.Min(s.H - 1, y1 + 2));
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) Array.Copy(s.Px!, (y + y0) * s.W + x0, px, y * w, w);
            var l = new ViewLayer { Px = px, W = w, H = h, X = x0 - e.Side, Y = y0, Depth = s.Depth };
            if (!sways) return l;
            (l.SwayW, l.SwayH) = ((w + 3) / 4, (h + 3) / 4);
            var by = l.Sway = new byte[l.SwayW * l.SwayH];
            Parallel.For(0, l.SwayH, Easel.Hands, y =>
            {
                for (int x = 0; x < l.SwayW; x++) by[y * l.SwayW + x] = (byte)(Math.Clamp(bend!(x * 4 + 2 + x0, y * 4 + 2 + y0), 0, 1) * 255);
            });
            return l;
        }
    }
}
