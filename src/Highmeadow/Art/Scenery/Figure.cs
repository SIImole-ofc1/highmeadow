using Highmeadow.Core;
using Highmeadow.Engine;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;
using static Highmeadow.Core.ClothingDb;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art.Scenery;

/// <summary>
/// The player's own farmer in a picture, in their own clothes, hat and hair, bigger than they are in the game:
/// walking, standing with their back to us, or sitting down. Lit from the side the light comes from.
/// </summary>
public sealed class Figure
{
    readonly Sheet _s;
    readonly Appearance _a;
    readonly float _x, _y, _k, _tone;
    readonly V2 _light;
    readonly V3 _air;
    readonly float _airK;
    readonly int _way;
    readonly Ramp _skin, _hair, _top, _trim, _bottom, _shoes, _cloak, _hat, _hatTrim, _pack;
    readonly ClothingDef? _hatDef;

    /// <summary>Hair that falls past the shoulders, and hair that's tied up or in plaits.</summary>
    static readonly HashSet<int> LongHair = new() { 1, 5, 7, 10, 11, 12, 16 }, TiedHair = new() { 2, 3, 15, 18 };

    /// <param name="k">How big: 1 is about 52 pixels tall.</param>
    /// <param name="tone">How much light there is: 0.5 is plain day.</param>
    /// <param name="air">The colour of the air and shadow over them, and how strong it is.</param>
    public Figure(Sheet s, Appearance a, float x, float y, float k, V2 light, float tone = 0.5f, uint air = 0x203040, float airK = 0.2f, bool left = false)
    {
        (_s, _a, _x, _y, _k, _light, _tone, _air, _airK, _way) = (s, a, x, y, k, light, tone, Tone.Rgb(air), airK, left ? -1 : 1);
        static Ramp Cloth(string id, uint otherwise) => Ramp.Of(Hex(Get(id)?.Main ?? otherwise));
        _skin = Ramp.Of(Sprites.SkinTones[a.Skin % Sprites.SkinTones.Length], 0.5f, 0.25f);
        _hair = a.HairStyle == 19 ? _skin : Ramp.Of(Sprites.HairColors[a.HairColor % Sprites.HairColors.Length]);
        _top = Cloth(a.Top, 0x5A7A3A);
        _trim = Ramp.Of(Hex(Get(a.Top)?.Trim ?? 0x3A2A1A));
        _bottom = Cloth(a.Bottom, 0x6A4A32);
        _shoes = Cloth(a.Shoes, 0x4A3222);
        _cloak = a.Cloak != "" ? Cloth(a.Cloak, 0x4A5A4A) : Ramp.Of(Hex(Get(a.Top)?.Main ?? 0x5A7A3A).Mix(Hex(0x4A4238), 0.55f));
        _hatDef = Get(a.Hat);
        _hat = Ramp.Of(Hex(_hatDef?.Main ?? 0x6A4A32));
        _hatTrim = Ramp.Of(Hex(_hatDef?.Trim ?? 0x3A2A1A));
        _pack = a.Back != "" ? Cloth(a.Back, 0x7A5434) : Ramp.Of(Hex(0x7A5434));
    }

    /// <summary>A spot on the figure, in its own measure (feet at 0, 0, up is less), as it is on the sheet.</summary>
    public V2 At(float x, float y) => new(_x + x * _way * _k, _y + y * _k);

    V3 Air(V3 c) => Tone.Mix(c, _air, _airK);

    /// <summary>One piece of the figure: a shape, shaded round from the light, with a few folds in the cloth.</summary>
    void Shape(Ramp r, float tone, float roll, float folds, params (float X, float Y)[] pts)
    {
        var p = pts.Select(q => At(q.X, q.Y)).ToArray();
        float x0 = p.Min(q => q.X), x1 = p.Max(q => q.X), y0 = p.Min(q => q.Y), y1 = p.Max(q => q.Y);
        float mx = (x0 + x1) / 2, my = (y0 + y1) / 2, rx = Math.Max(1, (x1 - x0) / 2), ry = Math.Max(1, (y1 - y0) / 2);
        var cut = new List<float>();
        for (int y = (int)MathF.Floor(y0); y <= y1 + 0.5f; y++)
        {
            float sy = y + 0.5f;
            cut.Clear();
            for (int i = 0; i < p.Length; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % p.Length];
                if (a.Y <= sy && b.Y > sy || b.Y <= sy && a.Y > sy) cut.Add(a.X + (sy - a.Y) / (b.Y - a.Y) * (b.X - a.X));
            }
            cut.Sort();
            for (int i = 0; i + 1 < cut.Count; i += 2)
                for (int x = (int)MathF.Round(cut[i]); x < MathF.Round(cut[i + 1]); x++)
                {
                    float dx = (x + 0.5f - mx) / rx, dy = (y + 0.5f - my) / ry;
                    float t = tone + _tone - 0.5f + (dx * _light.X + dy * _light.Y) * roll;
                    if (folds > 0) t += (N.V(x / (2.2f * _k), y / (9f * _k), 41) - 0.5f) * folds;
                    // The edge turned to the light catches it.
                    if (_light.X > 0 && x + 1 >= MathF.Round(cut[i + 1]) || _light.X < 0 && x == (int)MathF.Round(cut[i])) t += roll * 0.45f;
                    _s.Set(x, y, Air(r[t]));
                }
        }
    }

    void Ball(Ramp r, float tone, float roll, float cx, float cy, float rx, float ry)
    {
        var pts = Enumerable.Range(0, 14).Select(i => (cx + MathF.Cos(i / 14f * MathF.Tau) * rx, cy + MathF.Sin(i / 14f * MathF.Tau) * ry)).ToArray();
        Shape(r, tone, roll, 0, pts);
    }

    void Line(Ramp r, float tone, float x0, float y0, float x1, float y1, float wide = 1)
    {
        var a = At(x0, y0);
        var b = At(x1, y1);
        int n = (int)Math.Max(1, V2.Distance(a, b) * 1.5f);
        int w = Math.Max(1, (int)MathF.Round(wide * _k));
        for (int i = 0; i <= n; i++)
        {
            var q = V2.Lerp(a, b, i / (float)n);
            for (int yy = 0; yy < w; yy++) for (int xx = 0; xx < w; xx++) _s.Set((int)MathF.Round(q.X) + xx, (int)MathF.Round(q.Y) + yy, Air(r[tone + _tone - 0.5f]));
        }
    }

    static readonly Ramp Wood = new(0x2A1A10, 0x5A3C22, 0x9A6E40, 0xC89A5C), Iron = new(0x14141A, 0x3A3C44, 0x7A7E86), Clay = new(0x3A2418, 0x9A5A3A, 0xE0A070);

    /// <summary>The head with its hair and whatever is worn on it; looking says how much of the face shows (0 from behind, 1 from the side).</summary>
    void Head(float x, float y, float looking)
    {
        bool longHair = LongHair.Contains(_a.HairStyle), tied = TiedHair.Contains(_a.HairStyle);
        int style = _hatDef?.Style ?? -1;
        if (longHair) Shape(_hair, 0.36f, 0.2f, 0.3f, (x - 5, y - 3), (x + 3.4f, y - 3), (x + 2 - looking * 2, y + 9), (x - 4, y + 11), (x - 6.4f, y + 6));
        Ball(_skin, 0.52f, 0.24f, x + looking * 0.6f, y, 4.1f, 4.7f);
        if (looking > 0.4f)
        {
            // A nose, and the shade under the cheek.
            Shape(_skin, 0.6f, 0.1f, 0, (x + 4, y - 0.8f), (x + 5.8f, y + 1.2f), (x + 4, y + 1.8f));
            Line(_skin, 0.02f, x + 2.8f, y - 0.6f, x + 2.8f, y - 0.4f);
        }
        // Hair at the back of the head.
        if (looking < 0.4f) Ball(_hair, 0.42f, 0.22f, x, y - 0.4f, 4.5f, 4.6f);
        else Shape(_hair, 0.42f, 0.2f, 0.2f, (x - 5, y - 4.6f), (x + 2.6f, y - 5), (x + 1, y - 2), (x - 0.6f, y + 1.6f), (x - 2.4f, y + 3.4f), (x - 5, y + 2));
        if (tied) Ball(_hair, 0.5f, 0.24f, x - 4.6f, y - 3.6f, 2.6f, 2.6f);
        if (_a.HairStyle is 2 or 5 or 10 or 16) Shape(_hair, 0.46f, 0.2f, 0.4f, (x - 5, y + 1), (x - 2.6f, y + 1), (x - 3, y + 12), (x - 5, y + 13));

        switch (style)
        {
            case StrawHat or AlpineHat or FeatherCap:
                float b = style == StrawHat ? 9.4f : 7.4f;
                Shape(_hat, 0.44f, 0.3f, 0, (x - 4.6f, y - 3), (x - 4, y - 9.4f), (x - 1, y - 10.6f), (x + 3.4f, y - 9.8f), (x + 4.6f, y - 3));
                Line(_hatTrim, 0.5f, x - 4.4f, y - 4.4f, x + 4.4f, y - 4.4f, 1.4f);
                Shape(_hat, 0.6f, 0.26f, 0, (x - b, y - 1.8f), (x - b * 0.6f, y - 3.6f), (x + b * 0.6f, y - 3.8f), (x + b, y - 2.4f), (x + b * 0.5f, y - 1.6f), (x - b * 0.5f, y - 1.2f));
                if (style != StrawHat) { Line(_hatTrim, 0.7f, x - 3, y - 5, x - 6, y - 13, 1); Line(_hatTrim, 0.55f, x - 4, y - 7, x - 7, y - 12, 1); }
                break;
            case WizardHat:
                Shape(_hat, 0.44f, 0.3f, 0.2f, (x - 5.4f, y - 3), (x - 3, y - 11), (x - 7, y - 18.6f), (x - 1, y - 15), (x + 2.6f, y - 9), (x + 5, y - 3));
                Line(_hatTrim, 0.55f, x - 5, y - 4.4f, x + 4.6f, y - 4.4f, 1.4f);
                Shape(_hat, 0.52f, 0.26f, 0, (x - 10, y - 1.4f), (x - 6, y - 3.6f), (x + 6, y - 3.8f), (x + 10, y - 2.6f), (x + 5, y - 1.6f), (x - 5, y - 1));
                break;
            case Cap:
                Shape(_hat, 0.5f, 0.28f, 0, (x - 5, y - 2), (x - 4.6f, y - 5), (x - 1.6f, y - 7), (x + 2.6f, y - 6.6f), (x + 4.6f, y - 3.6f), (x + 4.8f, y - 2));
                Shape(_hat, 0.34f, 0.2f, 0, (x + 2, y - 3), (x + 5 + looking * 2.6f, y - 2.8f), (x + 5 + looking * 3, y - 1.6f), (x + 2, y - 1.8f));
                break;
            case Beanie:
                Shape(_hat, 0.5f, 0.28f, 0, (x - 5, y - 2), (x - 4.8f, y - 5.6f), (x - 2, y - 8), (x + 2, y - 8), (x + 4.8f, y - 5.6f), (x + 5, y - 2));
                Line(_hatTrim, 0.6f, x - 5, y - 2.8f, x + 4.6f, y - 2.8f, 1.4f);
                Ball(_hatTrim, 0.62f, 0.2f, x, y - 9, 1.7f, 1.7f);
                break;
            case Beret:
                Shape(_hat, 0.5f, 0.3f, 0, (x - 6.8f, y - 3.4f), (x - 5, y - 6.6f), (x + 1, y - 7), (x + 5, y - 4.6f), (x + 4.6f, y - 2.6f), (x - 4, y - 2.4f));
                break;
            case Hood:
                Shape(_hat, 0.42f, 0.3f, 0.2f, (x - 6, y + 6), (x - 6.6f, y - 1), (x - 4, y - 6.6f), (x + 1, y - 7.6f), (x + 4.6f - (1 - looking) * -1, y - 4), (x + 4.4f - looking * 2.4f, y + 5), (x + 2, y + 7));
                break;
            case Headscarf:
                Shape(_hat, 0.5f, 0.28f, 0.1f, (x - 5.2f, y + 1.4f), (x - 5.2f, y - 4), (x - 1.6f, y - 6.6f), (x + 3, y - 5.6f), (x + 4.4f - looking, y - 2), (x + 1, y + 1));
                Shape(_hat, 0.42f, 0.2f, 0, (x - 5, y + 0.4f), (x - 9, y + 3), (x - 7.4f, y + 5), (x - 3.6f, y + 2));
                break;
            case HornedHelm:
                Shape(_hat, 0.5f, 0.34f, 0, (x - 5, y - 1), (x - 4.6f, y - 5), (x, y - 7.6f), (x + 4.6f, y - 5), (x + 5, y - 1));
                Line(_hatTrim, 0.62f, x - 5, y - 4, x - 8.6f, y - 6, 1.6f); Line(_hatTrim, 0.7f, x - 8.6f, y - 6, x - 9, y - 10, 1);
                Line(_hatTrim, 0.62f, x + 4.4f, y - 4, x + 8, y - 6, 1.6f); Line(_hatTrim, 0.7f, x + 8, y - 6, x + 8.6f, y - 10, 1);
                break;
            default:
                Shape(_hair, 0.5f, 0.28f, 0.2f, (x - 5, y - 1.6f), (x - 4.8f, y - 4.4f), (x - 1.6f, y - 6.2f), (x + 2.6f, y - 6), (x + 4.6f, y - 3.4f), (x + 3.6f, y - 2.4f));
                if (style == Circlet) Line(_hat, 0.75f, x - 4.6f, y - 3, x + 4.4f, y - 3);
                if (style == Wreath)
                    for (int i = 0; i < 6; i++)
                    {
                        Ball(_hat, 0.5f, 0.2f, x - 4.6f + i * 1.8f, y - 3.6f, 1.2f, 1.2f);
                        if (i % 2 == 0) Ball(new Ramp(0xC05A7A, 0xF0A0B8, 0xFFE0E8), 0.6f, 0.2f, x - 4.6f + i * 1.8f, y - 4, 0.9f, 0.9f);
                    }
                break;
        }
    }

    /// <summary>Walking, seen from the side and a little behind, a cloak blowing and a pack on the back; returns where the hand is.</summary>
    public V2 Walk(float wind = 1, bool cloak = true, bool lantern = false, bool staff = false)
    {
        Shape(_bottom, 0.3f, 0.2f, 0.2f, (-3, -21), (1, -21), (-3, -10), (-8, -3), (-11, -4), (-7, -12));
        Shape(_shoes, 0.34f, 0.2f, 0, (-12, -5), (-8, -4.4f), (-7, -0.6f), (-13, -1));
        Shape(_bottom, 0.46f, 0.24f, 0.2f, (-2, -22), (5, -22), (8, -11), (8, -3), (4, -3), (3.4f, -11));
        Shape(_shoes, 0.5f, 0.2f, 0, (3.6f, -5), (8, -5), (11, -1.6f), (11, 0), (3.6f, 0));
        bool skirt = Get(_a.Bottom)?.Style is Skirt or LongSkirt;
        if (skirt) Shape(_bottom, 0.46f, 0.26f, 0.35f, (-5, -24), (6, -24), (10, -7), (4, -5), (-9, -6));
        Shape(_top, 0.46f, 0.26f, 0.2f, (-5, -39), (4, -40), (6.4f, -34), (6, -25), (7.4f, -17), (-6.4f, -16), (-6.4f, -28));
        Line(_trim, 0.4f, -6, -23.6f, 6, -24, 1.4f);
        if (cloak)
            Shape(_cloak, 0.4f, 0.28f, 0.5f, (-3, -41), (4, -41), (5, -36), (0, -29), (-3, -15), (-10 - 3 * wind, -7), (-15 - 5 * wind, -10), (-13 - 3 * wind, -16), (-12 - 2 * wind, -24), (-9, -33));
        if (_a.Back != "" || !cloak)
        {
            Shape(_pack, 0.46f, 0.28f, 0.1f, (-13, -36), (-5, -39), (-4, -25), (-12, -23));
            Line(_pack, 0.2f, -12.6f, -31, -4.8f, -32.6f);
            Ball(Ramp.Of(Hex(0xB8A070)), 0.5f, 0.24f, -9.4f, -40, 5, 2.5f);
        }
        Head(1.4f, -45, 1);
        // The arm in front.
        if (staff) Line(Wood, 0.5f, 13.6f, 0, 11.4f, -52, 1.6f);
        Shape(_top, 0.56f, 0.24f, 0.2f, (0, -38), (3.6f, -38.4f), (8, -30), (13, -28), (13, -25.4f), (7, -26.4f), (0, -33));
        Ball(_skin, 0.56f, 0.2f, 13.6f, -26.6f, 1.6f, 1.6f);
        if (lantern) Lantern(14, -25);
        return At(14, -21);
    }

    void Lantern(float x, float y)
    {
        Line(Iron, 0.3f, x, y, x, y + 2);
        Shape(Iron, 0.4f, 0.2f, 0, (x - 2.4f, y + 2), (x + 2.6f, y + 2), (x + 3, y + 9), (x - 2.8f, y + 9));
        var a = At(x - 1.3f, y + 3.4f);
        var b = At(x + 1.7f, y + 7.8f);
        for (int yy = (int)MathF.Round(a.Y); yy <= MathF.Round(b.Y); yy++)
            for (int xx = (int)MathF.Round(Math.Min(a.X, b.X)); xx <= MathF.Round(Math.Max(a.X, b.X)); xx++) _s.Set(xx, yy, Tone.Rgb(0xFFE9A0));
    }

    /// <summary>Standing with their back to us, looking at the view.</summary>
    public V2 Stand(bool cloak = false, bool staff = false, bool lantern = false, float wind = 0.6f, bool pack = true)
    {
        Shape(_bottom, 0.36f, 0.22f, 0.2f, (-5, -21), (-0.6f, -21), (-1, -3), (-5, -3));
        Shape(_bottom, 0.4f, 0.22f, 0.2f, (0.6f, -21), (5, -21), (5, -3), (1, -3));
        Shape(_shoes, 0.4f, 0.2f, 0, (-5.6f, -5), (-0.8f, -5), (-0.8f, 0), (-6.4f, 0));
        Shape(_shoes, 0.44f, 0.2f, 0, (0.8f, -5), (5.4f, -5), (6.4f, 0), (0.8f, 0));
        if (Get(_a.Bottom)?.Style is Skirt or LongSkirt) Shape(_bottom, 0.46f, 0.28f, 0.4f, (-5.6f, -24), (5.6f, -24), (9, -6), (-9, -6));
        Shape(_top, 0.44f, 0.28f, 0.25f, (-7, -38), (-3, -40), (3, -40), (7, -38), (8, -30), (6, -24), (7, -16), (-7, -16), (-6, -24), (-8, -30));
        Line(_trim, 0.38f, -6, -23.4f, 5.6f, -23.4f, 1.4f);
        // Arms down at the sides.
        Shape(_top, 0.42f, 0.22f, 0.2f, (-7, -38), (-9.6f, -32), (-10, -23), (-7.6f, -22), (-6, -32));
        if (cloak)
            Shape(_cloak, 0.42f, 0.32f, 0.6f, (-7, -39), (0, -41), (7, -39), (9, -26), (11 + 6 * wind, -7), (4 + 4 * wind, -5), (-2, -7), (-9, -5), (-10, -22));
        if (pack && (_a.Back != "" || !cloak))
        {
            Shape(_pack, 0.48f, 0.3f, 0.12f, (-6, -36.6f), (6, -36.6f), (7, -24), (5, -21.6f), (-5, -21.6f), (-7, -24));
            Shape(_pack, 0.6f, 0.2f, 0, (-5, -36.4f), (5, -36.4f), (5.6f, -31), (-5.6f, -31));
            Ball(Ramp.Of(Hex(0xB8A070)), 0.5f, 0.26f, 0, -38.4f, 7, 2.6f);
        }
        Head(0, -45, 0);
        if (staff) Line(Wood, 0.5f, 11, 0, 11.6f, -54, 1.6f);
        Shape(_top, 0.52f, 0.22f, 0.2f, (5.6f, -38), (8, -36), (10.6f, -30), (12, -26), (10, -24.6f), (7, -29));
        Ball(_skin, 0.54f, 0.2f, 11.4f, -25, 1.6f, 1.6f);
        if (lantern) Lantern(12, -24);
        return At(12, -20);
    }

    /// <summary>At the anvil, from the side: the hammer goes from high up (0) down onto it (1).</summary>
    public V2 Smith(float down)
    {
        Shape(_bottom, 0.34f, 0.22f, 0.2f, (-6, -21), (0, -21), (-3, -3), (-8, -3));
        Shape(_bottom, 0.44f, 0.24f, 0.2f, (-1, -21), (6, -21), (9, -3), (4.4f, -3));
        Shape(_shoes, 0.4f, 0.2f, 0, (-9, -4), (-3, -4), (-1.6f, 0), (-9, 0));
        Shape(_shoes, 0.46f, 0.2f, 0, (4, -4), (9, -4), (12, 0), (4, 0));
        float lean = 1.6f + down * 2.4f;
        // The arm with the tongs, behind.
        Shape(_top, 0.38f, 0.2f, 0.2f, (2 + lean, -36), (6 + lean, -34), (13, -27), (12, -24.6f), (3 + lean, -30));
        Line(Iron, 0.5f, 12, -25.6f, 22, -23.6f, 1.2f);
        Shape(_top, 0.46f, 0.28f, 0.2f, (-7 + lean, -38), (-2 + lean, -40.6f), (5 + lean, -40), (8 + lean, -36), (7 + lean * 0.5f, -25), (6, -17), (-7, -17), (-7, -27));
        // A leather apron.
        var apron = new Ramp(0x2A1810, 0x5A3620, 0x8E5C34, 0xC08A54);
        Shape(apron, 0.44f, 0.26f, 0.3f, (1 + lean, -34), (7.4f + lean, -35), (8, -24), (10.4f, -7), (0, -6), (-1, -22));
        Head(2 + lean * 1.5f, -45 + down * 1.6f, 1);
        float a = -2.5f + down * 2.42f;
        float ex = 0 + lean + MathF.Cos(a + 0.5f) * 8.4f, ey = -36 + MathF.Sin(a + 0.5f) * 8.4f, hx = ex + MathF.Cos(a) * 9.4f, hy = ey + MathF.Sin(a) * 9.4f;
        Limb(_top, 0.56f, lean - 1, -36, ex, ey, 5);
        Limb(_skin, 0.54f, ex, ey, hx, hy, 3.6f);
        float q = a + 0.6f - down * 0.5f, tx = hx + MathF.Cos(q) * 10, ty = hy + MathF.Sin(q) * 10;
        Line(Wood, 0.6f, hx - MathF.Cos(q) * 2, hy - MathF.Sin(q) * 2, tx, ty, 1.6f);
        float nx = -MathF.Sin(q), ny = MathF.Cos(q);
        Shape(Iron, 0.6f, 0.4f, 0, (tx + nx * 4.4f - MathF.Cos(q) * 2, ty + ny * 4.4f - MathF.Sin(q) * 2), (tx + nx * 4.4f + MathF.Cos(q) * 2.4f, ty + ny * 4.4f + MathF.Sin(q) * 2.4f), (tx - nx * 3.6f + MathF.Cos(q) * 2.4f, ty - ny * 3.6f + MathF.Sin(q) * 2.4f), (tx - nx * 3.6f - MathF.Cos(q) * 2, ty - ny * 3.6f - MathF.Sin(q) * 2));
        Ball(_skin, 0.6f, 0.2f, hx, hy, 2, 2);
        return At(tx, ty);
    }

    /// <summary>An arm or a leg from one point to another.</summary>
    void Limb(Ramp r, float tone, float x0, float y0, float x1, float y1, float wide)
    {
        float dx = x1 - x0, dy = y1 - y0, d = MathF.Max(0.1f, MathF.Sqrt(dx * dx + dy * dy)), nx = -dy / d * wide / 2, ny = dx / d * wide / 2;
        Shape(r, tone, 0.24f, 0.15f, (x0 + nx, y0 + ny), (x1 + nx * 0.8f, y1 + ny * 0.8f), (x1 - nx * 0.8f, y1 - ny * 0.8f), (x0 - nx, y0 - ny));
        Ball(r, tone, 0.2f, x0, y0, wide * 0.5f, wide * 0.5f);
    }

    /// <summary>Standing side on, a thing in both hands in front: a basket, a loaf, a crate (or just talking, hand out).</summary>
    public V2 Side(bool carry = false, bool wave = false, uint what = 0xB08850)
    {
        Shape(_bottom, 0.34f, 0.22f, 0.2f, (-4, -21), (1, -21), (0, -3), (-4.6f, -3));
        Shape(_shoes, 0.38f, 0.2f, 0, (-5, -4), (0, -4), (2.4f, 0), (-5, 0));
        Shape(_bottom, 0.46f, 0.24f, 0.2f, (-1, -21), (5, -21), (5.4f, -3), (1, -3));
        Shape(_shoes, 0.46f, 0.2f, 0, (0.8f, -4), (5.4f, -4), (8.4f, 0), (0.8f, 0));
        if (Get(_a.Bottom)?.Style is Skirt or LongSkirt) Shape(_bottom, 0.46f, 0.28f, 0.4f, (-5, -24), (6, -24), (8.6f, -5), (-7.6f, -5));
        Shape(_top, 0.46f, 0.28f, 0.22f, (-5.6f, -38), (-2, -40.4f), (3.6f, -40), (6.4f, -35), (6, -25), (6.6f, -17), (-6, -16.6f), (-5.6f, -27));
        Line(_trim, 0.4f, -5.4f, -23.4f, 5.6f, -23.6f, 1.4f);
        Head(1, -45, 1);
        if (carry)
        {
            var r = Ramp.Of(Hex(what));
            Shape(r, 0.5f, 0.3f, 0.5f, (6, -30), (18, -30), (16.6f, -21), (7.4f, -21));
            Line(r, 0.75f, 5.6f, -30.6f, 18.4f, -30.6f, 1.4f);
            Limb(_top, 0.56f, 0, -36, 5, -29, 4.4f); Limb(_skin, 0.56f, 5, -29, 10, -26, 3);
        }
        else if (wave) { Limb(_top, 0.56f, 1, -36, 7, -41, 4.4f); Limb(_skin, 0.58f, 7, -41, 9.6f, -49, 3); Ball(_skin, 0.6f, 0.2f, 10, -50.4f, 1.8f, 1.8f); }
        else { Limb(_top, 0.56f, 0, -36, 3, -28.6f, 4.4f); Limb(_skin, 0.56f, 3, -28.6f, 9, -29.6f, 3); }
        return At(12, -31);
    }

    /// <summary>Sitting with a fishing rod out over the water; returns the tip of the rod.</summary>
    public V2 Fish()
    {
        Sit();
        Line(Wood, 0.6f, 9, -9.4f, 30, -30, 1.4f);
        Line(Wood, 0.7f, 30, -30, 52, -44, 1);
        return At(52, -44);
    }

    /// <summary>Sitting on a step or an edge (0, 0 is the seat), legs over it; returns where the hand is.</summary>
    public V2 Sit(bool mug = false, bool book = false)
    {
        Shape(_bottom, 0.34f, 0.2f, 0.2f, (-3, -5), (8, -6.4f), (9, 7), (5.4f, 7), (4.6f, -1), (-3, 0));
        Shape(_shoes, 0.34f, 0.2f, 0, (5, 6), (9, 6), (12, 9.6f), (5, 10));
        Shape(_bottom, 0.48f, 0.24f, 0.2f, (-5, -5.4f), (10, -7), (11.6f, -5), (12, 8), (8.4f, 8), (7.4f, -1), (-5, 0.6f));
        Shape(_shoes, 0.48f, 0.2f, 0, (8, 7), (12, 7), (15.4f, 10.4f), (15, 11.4f), (8, 11.4f));
        Shape(_top, 0.46f, 0.28f, 0.25f, (-7, 0.6f), (-7.6f, -10), (-5, -19), (0, -21), (4, -18.6f), (4.6f, -10), (3.6f, 0));
        Line(_trim, 0.38f, -7, -3.4f, 3.6f, -4, 1.4f);
        Head(1, -26, 1);
        Shape(_top, 0.56f, 0.24f, 0.2f, (-3, -18.6f), (1, -19), (4, -12), (10, -12.4f), (10.4f, -9.6f), (2, -8.4f), (-3, -13));
        Ball(_skin, 0.56f, 0.2f, 11, -11, 1.6f, 1.6f);
        if (mug)
        {
            Shape(Clay, 0.55f, 0.3f, 0, (10.6f, -14.6f), (14.6f, -14.6f), (14.2f, -9.6f), (11, -9.6f));
            Line(Clay, 0.4f, 15, -13.4f, 15, -11);
        }
        if (book) Shape(new Ramp(0x8A7A5A, 0xE8DCBC, 0xFFF8E4), 0.6f, 0.2f, 0, (9, -13), (16, -15.6f), (17, -9), (10, -8));
        return At(12.6f, -14);
    }
}
