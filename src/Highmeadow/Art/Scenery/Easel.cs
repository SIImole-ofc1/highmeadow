using System.Runtime.CompilerServices;
using Highmeadow.Core;
using Microsoft.Xna.Framework;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Colours as they're mixed while a picture is painted: red, green and blue from 0 to 1.</summary>
public static class Tone
{
    public static V3 Rgb(uint hex) => new(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
    public static V3 Rgb(Color c) => new(c.R / 255f, c.G / 255f, c.B / 255f);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
    public static float Lum(V3 c) => c.X * 0.3f + c.Y * 0.59f + c.Z * 0.11f;

    static float Lin(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
    static float Gam(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(Math.Max(0, v), 1 / 2.4f) - 0.055f;

    /// <summary>Into a space where the same step looks like the same change of colour (OKLab).</summary>
    public static V3 Lab(V3 c)
    {
        float r = Lin(c.X), g = Lin(c.Y), b = Lin(c.Z);
        float l = MathF.Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        float m = MathF.Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        float s = MathF.Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return new(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s, 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
            0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    public static V3 FromLab(V3 c)
    {
        float l = c.X + 0.3963377774f * c.Y + 0.2158037573f * c.Z, m = c.X - 0.1055613458f * c.Y - 0.0638541728f * c.Z, s = c.X - 0.0894841775f * c.Y - 1.2914855480f * c.Z;
        l = l * l * l; m = m * m * m; s = s * s * s;
        return new(Gam(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s), Gam(-1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s),
            Gam(-0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s));
    }
}

/// <summary>The colours of one thing from its deepest shadow to its brightest light, mixed smoothly.</summary>
public sealed class Ramp
{
    readonly V3[] _c = new V3[256];

    public Ramp(params uint[] stops)
    {
        var lab = stops.Select(s => Tone.Lab(Tone.Rgb(s))).ToArray();
        for (int i = 0; i < 256; i++)
        {
            float t = i / 255f * (lab.Length - 1);
            int k = Math.Min((int)t, lab.Length - 2);
            _c[i] = lab.Length == 1 ? Tone.Rgb(stops[0]) : V3.Clamp(Tone.FromLab(Tone.Mix(lab[k], lab[k + 1], t - k)), V3.Zero, V3.One);
        }
    }

    Ramp(V3[] c) => _c = c;

    public V3 this[float t]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _c[(int)(Math.Clamp(t, 0, 1) * 255)];
    }

    /// <summary>The same colours seen through air (or under a light) of another colour.</summary>
    public Ramp Through(uint colour, float k)
    {
        var to = Tone.Rgb(colour);
        return new Ramp(_c.Select(c => Tone.Mix(c, to, k)).ToArray());
    }

    /// <summary>The same colours, each changed in the same way (under moonlight, say).</summary>
    public Ramp Map(Func<V3, V3> change) => new(_c.Select(c => V3.Clamp(change(c), V3.Zero, V3.One)).ToArray());

    /// <summary>A cloth, a coat of paint or a head of hair of one colour, from its shadow to its light.</summary>
    public static Ramp Of(Color main, float dark = 0.34f, float light = 0.3f)
    {
        var m = Tone.Lab(Tone.Rgb(main));
        var c = new V3[256];
        for (int i = 0; i < 256; i++)
        {
            float t = i / 255f * 2 - 1;
            // Shadows turn a little cooler and deeper, lights a little warmer.
            var l = t < 0 ? new V3(m.X * (1 + t * (1 - dark)), m.Y * (1 + t * 0.25f), m.Z * (1 + t * 0.2f) + t * 0.018f)
                : new V3(m.X + (1 - m.X) * t * light, m.Y * (1 - t * 0.2f), m.Z + t * 0.02f);
            c[i] = V3.Clamp(Tone.FromLab(l), V3.Zero, V3.One);
        }
        return new Ramp(c);
    }
}

/// <summary>Noise for everything nature is made of. All of it is the same each time for the same numbers.</summary>
public static class N
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float H(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) * (1f / 16777216f);
        }
    }

    /// <summary>Soft noise, 0 to 1.</summary>
    public static float V(float x, float y, int s)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = H(x0, y0, s), b = H(x0 + 1, y0, s), c = H(x0, y0 + 1, s), d = H(x0 + 1, y0 + 1, s);
        a += (b - a) * fx;
        c += (d - c) * fx;
        return a + (c - a) * fy;
    }

    /// <summary>Noise in straight lines from point to point: edges that break instead of bending.</summary>
    public static float L(float x, float y, int s)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        float a = H(x0, y0, s), b = H(x0 + 1, y0, s), c = H(x0, y0 + 1, s), d = H(x0 + 1, y0 + 1, s);
        // (Two triangles to a square, so every patch is flat.)
        return fx + fy < 1 ? a + (b - a) * fx + (c - a) * fy : d + (c - d) * (1 - fx) + (b - d) * (1 - fy);
    }

    /// <summary>Soft noise with smaller and smaller noise on it: clouds, hills, bark. 0 to 1, mostly near the middle.</summary>
    public static float F(float x, float y, int s, int octaves = 4, float gain = 0.5f)
    {
        float sum = 0, amp = 1, all = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += V(x, y, s + i * 57) * amp;
            all += amp;
            amp *= gain;
            // (Turned a little each time, so no grid shows through.)
            (x, y) = (x * 1.62f - y * 1.18f + 7.3f, x * 1.18f + y * 1.62f - 3.1f);
        }
        return sum / all;
    }

    /// <summary>Noise with sharp crests: cracks, ridges and folds.</summary>
    public static float R(float x, float y, int s, int octaves = 4)
    {
        float sum = 0, amp = 1, all = 0;
        for (int i = 0; i < octaves; i++)
        {
            float v = 1 - MathF.Abs(V(x, y, s + i * 71) * 2 - 1);
            sum += v * v * amp;
            all += amp;
            amp *= 0.5f;
            (x, y) = (x * 1.62f - y * 1.18f + 5.7f, x * 1.18f + y * 1.62f - 9.4f);
        }
        return sum / all;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Smooth(float a, float b, float v)
    {
        float t = Math.Clamp((v - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}

/// <summary>
/// One see-through sheet of a picture. Sheets lie one in front of the other, the sky at the back; the nearer ones
/// slide a little further as the view drifts.
/// </summary>
public sealed class Sheet
{
    public readonly int W, H;
    public readonly V3[] C;
    public readonly float[] A;

    /// <summary>How far it moves as the view drifts: 0 for the sky, 1 for what's right in front.</summary>
    public float Depth;
    /// <summary>Its own way across, in pixels a second (clouds, mist), for a sheet that repeats from side to side.</summary>
    public float Drift;
    /// <summary>Mist and light keep their see-through edges; everything else is either there or not.</summary>
    public bool Soft;

    /// <summary>The sheet in the picture's few colours, once it's finished.</summary>
    public Color[]? Px;

    public Sheet(int w, int h, float depth)
    {
        W = w;
        H = h;
        Depth = depth;
        C = new V3[w * h];
        A = new float[w * h];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool In(int x, int y) => (uint)x < (uint)W && (uint)y < (uint)H;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Set(int x, int y, V3 c)
    {
        if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
        int i = y * W + x;
        C[i] = c;
        A[i] = 1;
    }

    /// <summary>Lays a colour over what's there; on empty sheet it's as solid as given.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Lay(int x, int y, V3 c, float a)
    {
        if (a <= 0 || (uint)x >= (uint)W || (uint)y >= (uint)H) return;
        int i = y * W + x;
        if (A[i] <= 0) { C[i] = c; A[i] = a; return; }
        C[i] += (c - C[i]) * a;
        A[i] = Math.Max(A[i], a);
    }

    /// <summary>Changes a colour only where something is painted.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Tint(int x, int y, V3 c, float a)
    {
        if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
        int i = y * W + x;
        if (A[i] > 0) C[i] += (c - C[i]) * a;
    }

    public bool Has(int x, int y) => In(x, y) && A[y * W + x] > 0.5f;
    public V3 Get(int x, int y) => In(x, y) ? C[y * W + x] : V3.Zero;
    public void Clear(int x, int y) { if (In(x, y)) A[y * W + x] = 0; }

    /// <summary>Paints every pixel of a part of the sheet, rows side by side on the computer's cores: null leaves it be.</summary>
    public void Each(int x0, int y0, int x1, int y1, Func<int, int, V3?> paint)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W, x1); y1 = Math.Min(H, y1);
        if (x1 <= x0 || y1 <= y0) return;
        Parallel.For(y0, y1, Easel.Hands, y =>
        {
            for (int x = x0; x < x1; x++)
                if (paint(x, y) is { } c)
                {
                    int i = y * W + x;
                    C[i] = c;
                    A[i] = 1;
                }
        });
    }

    public void Each(Func<int, int, V3?> paint) => Each(0, 0, W, H, paint);

    /// <summary>Changes every painted pixel of a part of the sheet.</summary>
    public void Over(int x0, int y0, int x1, int y1, Func<int, int, V3, V3> change)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W, x1); y1 = Math.Min(H, y1);
        if (x1 <= x0 || y1 <= y0) return;
        Parallel.For(y0, y1, Easel.Hands, y =>
        {
            for (int x = x0; x < x1; x++)
            {
                int i = y * W + x;
                if (A[i] > 0) C[i] = change(x, y, C[i]);
            }
        });
    }

    public void Over(Func<int, int, V3, V3> change) => Over(0, 0, W, H, change);
}

/// <summary>
/// A picture being painted: its size, its sheets from back to front, and what will move in it. Sizes in the scenes
/// go by the picture's height (<see cref="U"/> is a 400th of it), so the same picture fits any screen.
/// </summary>
public sealed class Easel
{
    /// <summary>How many pixels wider than the screen the sheets are on each side, for the view to drift.</summary>
    public const int Margin = 14;

    /// <summary>Half the computer's cores at most: the game goes on while a picture is painted.</summary>
    public static readonly ParallelOptions Hands = new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };

    public readonly int W, H;
    public readonly float U;
    /// <summary>How many pixels wider than the screen the sheets are on each side (most pictures: <see cref="Margin"/>), and how many taller at the bottom.</summary>
    public readonly int Side, Below;
    public readonly Random Rng;
    public readonly int Seed;
    public readonly Appearance Look;
    /// <summary>Somebody who has come along with the farmer, for the pictures of a friendship's chapters.</summary>
    public readonly Appearance? Friend;
    public readonly List<Sheet> Sheets = new();
    public readonly List<Stir> Life = new();

    /// <summary>How many colours the finished picture has.</summary>
    public int Colours = 72;

    public Easel(int viewW, int viewH, int seed, Appearance look, Appearance? friend = null, int side = Margin, int below = 0)
    {
        Friend = friend;
        (Side, Below) = (side, below);
        W = viewW + side * 2;
        H = viewH + below;
        U = viewH / 400f;
        Seed = seed;
        Rng = new Random(seed);
        Look = look;
    }

    public float X(float f) => Side + (W - Side * 2) * f;
    public float Y(float f) => (H - Below) * f;

    /// <summary>A fresh sheet in front of the others.</summary>
    public Sheet Sheet(float depth)
    {
        var s = new Sheet(W, H, depth);
        Sheets.Add(s);
        return s;
    }

    /// <summary>A small sheet's colours just as they are, for painted frames.</summary>
    public Color[] Colour(Sheet s)
    {
        var px = new Color[s.W * s.H];
        for (int i = 0; i < px.Length; i++)
            if (s.A[i] > 0.5f) { var c = V3.Clamp(s.C[i], V3.Zero, V3.One); px[i] = new Color((byte)(c.X * 255), (byte)(c.Y * 255), (byte)(c.Z * 255)); }
        return px;
    }

    /// <summary>Something that moves, in front of the last sheet so far.</summary>
    public T Stir<T>(T life) where T : Stir
    {
        life.After = Sheets.Count - 1;
        life.Depth = Sheets.Count > 0 ? Sheets[^1].Depth : 0;
        Life.Add(life);
        return life;
    }
}

/// <summary>A finished picture: its sheets in a few colours, and what moves in it.</summary>
public sealed class Picture
{
    public required string Name { get; init; }
    public required int W { get; init; }
    public required int H { get; init; }
    public required IReadOnlyList<Sheet> Sheets { get; init; }
    public required IReadOnlyList<Stir> Life { get; init; }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    /// <summary>
    /// Finishes the sheets: picks the few colours that suit the whole picture best, and sets every pixel to one of
    /// them, with a dither pattern where one runs into the next.
    /// </summary>
    public static Picture Finish(string name, Easel e)
    {
        int w = e.W, h = e.H;
        var seen = new List<V3>(w * h / 7 + 64);
        for (int i = 0, n = 0; i < w * h; i += 7, n++)
            for (int k = e.Sheets.Count - 1; k >= 0; k--)
            {
                var s = e.Sheets[k];
                if (s.Soft || s.A[i] <= 0.5f) continue;
                seen.Add(Tone.Lab(s.C[i]));
                break;
            }
        Settle(e.Sheets, seen, e.Colours, e.Seed);
        return new Picture { Name = name, W = w, H = h, Sheets = e.Sheets, Life = e.Life };
    }

    /// <summary>
    /// Sets every pixel of some sheets to one of the few colours that suit best what's seen of them (in <see cref="Tone.Lab"/>),
    /// with a dither pattern where one runs into the next.
    /// </summary>
    public static void Settle(IEnumerable<Sheet> sheets, List<V3> seen, int colours, int seed)
    {
        var pal = Pick(seen, colours, seed);
        var rgb = pal.Select(c => V3.Clamp(Tone.FromLab(c), V3.Zero, V3.One)).ToArray();
        var ready = rgb.Select(c => new Color((byte)(c.X * 255 + 0.5f), (byte)(c.Y * 255 + 0.5f), (byte)(c.Z * 255 + 0.5f))).ToArray();
        // For each of 32 x 32 x 32 colours, the nearest one we have and the next nearest.
        var near = new (byte A, byte B)[32768];
        Parallel.For(0, 32, Easel.Hands, r =>
        {
            for (int g = 0; g < 32; g++)
                for (int b = 0; b < 32; b++)
                {
                    var c = Tone.Lab(new V3((r + 0.5f) / 32, (g + 0.5f) / 32, (b + 0.5f) / 32));
                    int one = 0, two = 0;
                    float d1 = float.MaxValue, d2 = float.MaxValue;
                    for (int i = 0; i < pal.Length; i++)
                    {
                        float d = V3.DistanceSquared(c, pal[i]);
                        if (d < d1) { (d2, two) = (d1, one); (d1, one) = (d, i); }
                        else if (d < d2) (d2, two) = (d, i);
                    }
                    near[(r << 10) | (g << 5) | b] = ((byte)one, (byte)two);
                }
        });
        foreach (var s in sheets)
        {
            int w = s.W, h = s.H;
            var px = new Color[w * h];
            Parallel.For(0, h, Easel.Hands, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float a = s.A[i];
                    if (a <= 0) continue;
                    var c = V3.Clamp(s.C[i], V3.Zero, V3.One);
                    float dot = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
                    if (s.Soft)
                    {
                        // Mist: its own colour, in a few steps of thickness.
                        float th = MathF.Floor(Math.Min(1, a) * 10 + dot) / 10;
                        px[i] = new Color(c.X * th, c.Y * th, c.Z * th, th);
                        continue;
                    }
                    if (a <= dot) continue;
                    var (one, two) = near[((int)Math.Min(31, c.X * 32) << 10) | ((int)Math.Min(31, c.Y * 32) << 5) | (int)Math.Min(31, c.Z * 32)];
                    var to = rgb[two] - rgb[one];
                    float len = to.LengthSquared();
                    float t = len < 1e-6f ? 0 : V3.Dot(c - rgb[one], to) / len;
                    // (Steeper than it should be, so there are flat patches of one colour with a patterned edge between them.)
                    t = (t - 0.5f) * 1.5f + 0.5f;
                    px[i] = ready[t > dot ? two : one];
                }
            });
            s.Px = px;
        }
    }

    /// <summary>The colours that stand for all the others: spread out first, so small bright things keep theirs, then moved to the middle of what they stand for.</summary>
    static V3[] Pick(List<V3> seen, int count, int seed)
    {
        var rng = new Random(seed);
        if (seen.Count == 0) return new[] { V3.Zero, V3.One };
        var pal = new List<V3> { seen[rng.Next(seen.Count)] };
        var d = new float[seen.Count];
        Array.Fill(d, float.MaxValue);
        while (pal.Count < Math.Min(count, seen.Count))
        {
            var last = pal[^1];
            double sum = 0;
            for (int i = 0; i < seen.Count; i++)
            {
                d[i] = Math.Min(d[i], V3.DistanceSquared(seen[i], last));
                sum += d[i];
            }
            if (sum < 1e-7) break;
            double at = rng.NextDouble() * sum;
            int k = 0;
            for (; k < seen.Count - 1 && (at -= d[k]) > 0; k++) { }
            pal.Add(seen[k]);
        }
        var p = pal.ToArray();
        var of = new int[seen.Count];
        for (int round = 0; round < 7; round++)
        {
            Parallel.For(0, 8, Easel.Hands, part =>
            {
                for (int i = part * seen.Count / 8, to = (part + 1) * seen.Count / 8; i < to; i++)
                {
                    float best = float.MaxValue;
                    for (int k = 0; k < p.Length; k++)
                    {
                        float dd = V3.DistanceSquared(seen[i], p[k]);
                        if (dd < best) { best = dd; of[i] = k; }
                    }
                }
            });
            var total = new V3[p.Length];
            var n = new int[p.Length];
            for (int i = 0; i < seen.Count; i++) { total[of[i]] += seen[i]; n[of[i]]++; }
            for (int k = 0; k < p.Length; k++) if (n[k] > 0) p[k] = total[k] / n[k];
        }
        return p;
    }

    /// <summary>The whole picture on one sheet, as it is before anything moves (for the installer, and to look at).</summary>
    public Color[] Flat()
    {
        var o = new Color[W * H];
        Array.Fill(o, Color.Black);
        foreach (var s in Sheets)
            for (int i = 0; i < o.Length; i++)
            {
                var c = s.Px![i];
                if (c.A == 0) continue;
                float k = 1 - c.A / 255f;
                o[i] = new Color((byte)Math.Min(255, c.R + o[i].R * k), (byte)Math.Min(255, c.G + o[i].G * k), (byte)Math.Min(255, c.B + o[i].B * k), (byte)255);
            }
        return o;
    }
}
