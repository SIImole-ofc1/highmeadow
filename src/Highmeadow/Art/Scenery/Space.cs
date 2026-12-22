using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Where a line of sight ends: the spot, which way the surface faces, and the spot's place on that surface.</summary>
public struct Spot
{
    public V3 P, N;
    /// <summary>Along the surface and up it, in metres (for the painted boards, stones and books).</summary>
    public float U, V;
    /// <summary>How many metres one pixel covers there: finer things than that are left out.</summary>
    public float Px;
}

/// <summary>What a spot is made of: its colours from dark to light, and how light it is of itself. Glow is light it gives off.</summary>
public readonly record struct Mat(Ramp R, float T, float Glow = 0);

/// <summary>
/// Rooms, houses and streets: flat and round pieces put together in metres, seen in true perspective and lit by lamps,
/// fires, the sky and the sun, with the shadows they throw. The eye is at the origin and looks along z; x runs to the
/// right and y up.
/// </summary>
public sealed class Space
{
    abstract class Piece
    {
        public required Func<Spot, Mat?> Paint;
        public bool Casts = true;
        public int X0, Y0, X1, Y1;
        public abstract bool Hit(V3 from, V3 d, float most, out float t, ref Spot s);
        public abstract IEnumerable<V3> Corners();
    }

    sealed class Block : Piece
    {
        public V3 Lo, Hi;

        public override bool Hit(V3 o, V3 d, float most, out float t, ref Spot s)
        {
            t = 0;
            float t0 = 1e-4f, t1 = most;
            int axis = -1, side = 0;
            for (int a = 0; a < 3; a++)
            {
                float oo = a == 0 ? o.X : a == 1 ? o.Y : o.Z, dd = a == 0 ? d.X : a == 1 ? d.Y : d.Z, lo = a == 0 ? Lo.X : a == 1 ? Lo.Y : Lo.Z, hi = a == 0 ? Hi.X : a == 1 ? Hi.Y : Hi.Z;
                if (MathF.Abs(dd) < 1e-8f) { if (oo < lo || oo > hi) return false; continue; }
                float ta = (lo - oo) / dd, tb = (hi - oo) / dd;
                int sd = -1;
                if (ta > tb) { (ta, tb) = (tb, ta); sd = 1; }
                if (ta > t0) { t0 = ta; axis = a; side = sd; }
                if (tb < t1) t1 = tb;
                if (t0 > t1) return false;
            }
            if (axis < 0) return false;
            t = t0;
            s.P = o + d * t;
            s.N = axis == 0 ? new V3(side, 0, 0) : axis == 1 ? new V3(0, side, 0) : new V3(0, 0, side);
            (s.U, s.V) = axis == 0 ? (s.P.Z, s.P.Y) : axis == 1 ? (s.P.X, s.P.Z) : (s.P.X, s.P.Y);
            return true;
        }

        public override IEnumerable<V3> Corners()
        {
            for (int i = 0; i < 8; i++) yield return new((i & 1) == 0 ? Lo.X : Hi.X, (i & 2) == 0 ? Lo.Y : Hi.Y, (i & 4) == 0 ? Lo.Z : Hi.Z);
        }
    }

    sealed class Flat : Piece
    {
        public V3 A, U, V, N;
        public float Lu, Lv, Uu, Uv, Vv, Det;

        public override bool Hit(V3 o, V3 d, float most, out float t, ref Spot s)
        {
            t = 0;
            float dn = V3.Dot(d, N);
            if (MathF.Abs(dn) < 1e-7f) return false;
            t = V3.Dot(A - o, N) / dn;
            if (t < 1e-4f || t > most) return false;
            var p = o + d * t;
            var w = p - A;
            float wu = V3.Dot(w, U), wv = V3.Dot(w, V);
            float a = (Vv * wu - Uv * wv) / Det, b = (Uu * wv - Uv * wu) / Det;
            if (a < 0 || a > 1 || b < 0 || b > 1) return false;
            s.P = p;
            s.N = dn < 0 ? N : -N;
            s.U = a * Lu;
            s.V = b * Lv;
            return true;
        }

        public override IEnumerable<V3> Corners() => new[] { A, A + U, A + V, A + U + V };
    }

    sealed class Barrel : Piece
    {
        public float Cx, Cz, R, Y0_, Y1_, R1;

        public override bool Hit(V3 o, V3 d, float most, out float t, ref Spot s)
        {
            t = 0;
            float best = most;
            bool hit = false;
            // The side: a cylinder, or a cone if it narrows.
            float k = (R1 - R) / (Y1_ - Y0_), ox = o.X - Cx, oz = o.Z - Cz, oy = R + (o.Y - Y0_) * k;
            float a = d.X * d.X + d.Z * d.Z - k * k * d.Y * d.Y, b = ox * d.X + oz * d.Z - oy * k * d.Y, c = ox * ox + oz * oz - oy * oy, q = b * b - a * c;
            if (q >= 0 && MathF.Abs(a) > 1e-9f)
            {
                float r = MathF.Sqrt(q), ta = (-b - r) / a, tb = (-b + r) / a;
                if (ta > tb) (ta, tb) = (tb, ta);
                foreach (float at in stackalloc[] { ta, tb })
                {
                    float y = o.Y + d.Y * at;
                    if (at < 1e-4f || at > best || y < Y0_ || y > Y1_) continue;
                    best = at;
                    hit = true;
                    var p = o + d * at;
                    s.P = p;
                    s.N = V3.Normalize(new V3(p.X - Cx, -k * (R + (y - Y0_) * k), p.Z - Cz));
                    s.U = MathF.Atan2(p.X - Cx, -(p.Z - Cz)) * R;
                    s.V = y - Y0_;
                    break;
                }
            }
            if (MathF.Abs(d.Y) > 1e-7f)
                foreach (float y in stackalloc[] { Y0_, Y1_ })
                {
                    float at = (y - o.Y) / d.Y;
                    if (at < 1e-4f || at > best) continue;
                    var p = o + d * at;
                    float dx = p.X - Cx, dz = p.Z - Cz, rr = y == Y0_ ? R : R1;
                    if (dx * dx + dz * dz > rr * rr) continue;
                    best = at;
                    hit = true;
                    s.P = p;
                    s.N = new V3(0, y == Y0_ ? -1 : 1, 0);
                    (s.U, s.V) = (dx, dz);
                }
            t = best;
            return hit;
        }

        public override IEnumerable<V3> Corners()
        {
            float r = MathF.Max(R, R1);
            for (int i = 0; i < 8; i++) yield return new(Cx + ((i & 1) == 0 ? -r : r), (i & 2) == 0 ? Y0_ : Y1_, Cz + ((i & 4) == 0 ? -r : r));
        }
    }

    readonly record struct Bulb(V3 At, float Reach, float K, V3 C, bool Shadow, float Size);

    readonly List<Piece> _all = new();
    readonly List<Bulb> _lamps = new();
    readonly Easel _e;
    readonly float _vx, _vy, _f;
    V3 _sun, _sunC;
    float _sunK;
    float[]? _z;

    /// <summary>Light that's everywhere, and how much more of it falls on what faces up (or towards the way given).</summary>
    public float Sky = 0.3f, Up = 0.1f;
    public V3 From = new(0, 1, 0);
    /// <summary>The colour the distance takes on, and how far off half of it is there (0 for none).</summary>
    public uint Air = 0x8090A0;
    public float Far;
    /// <summary>How dark corners and the undersides of things get, and how far from them that reaches.</summary>
    public float Corners = 0.16f, CornerReach = 0.7f;

    /// <summary>The eye looks at this spot of the picture straight on; f is how many pixels a metre takes up at a metre's distance.</summary>
    public Space(Easel e, float vx, float vy, float f) => (_e, _vx, _vy, _f) = (e, vx, vy, f);

    // ───────────────────────── Building ─────────────────────────

    public void Box(float x0, float y0, float z0, float x1, float y1, float z1, Func<Spot, Mat?> paint, bool casts = true)
        => _all.Add(new Block { Lo = V3.Min(new(x0, y0, z0), new(x1, y1, z1)), Hi = V3.Max(new(x0, y0, z0), new(x1, y1, z1)), Paint = paint, Casts = casts });

    /// <summary>A flat piece: a corner, one edge and the other. Its paint can leave holes or cut it to shape by giving nothing.</summary>
    public void Pane(V3 a, V3 u, V3 v, Func<Spot, Mat?> paint, bool casts = true)
    {
        float uu = V3.Dot(u, u), uv = V3.Dot(u, v), vv = V3.Dot(v, v);
        _all.Add(new Flat { A = a, U = u, V = v, N = V3.Normalize(V3.Cross(u, v)), Lu = u.Length(), Lv = v.Length(), Uu = uu, Uv = uv, Vv = vv, Det = uu * vv - uv * uv, Paint = paint, Casts = casts });
    }

    /// <summary>A round piece standing up: a post, a barrel, a tower (r1 is its size at the top).</summary>
    public void Drum(float x, float z, float r, float y0, float y1, Func<Spot, Mat?> paint, float r1 = -1, bool casts = true)
        => _all.Add(new Barrel { Cx = x, Cz = z, R = r, R1 = r1 < 0 ? r : Math.Max(0.001f, r1), Y0_ = y0, Y1_ = y1, Paint = paint, Casts = casts });

    public void Lamp(float x, float y, float z, float reach, float k, uint colour, bool shadow = true, float size = 0) => _lamps.Add(new(new(x, y, z), reach, k, Tone.Rgb(colour), shadow, size));

    /// <summary>The sun (or the moon): towards it, how strong, and its colour.</summary>
    public void Sun(V3 towards, float k, uint colour) => (_sun, _sunK, _sunC) = (V3.Normalize(towards), k, Tone.Rgb(colour));

    // ───────────────────────── Seeing ─────────────────────────

    /// <summary>Where a spot is in the picture.</summary>
    public V2 At(float x, float y, float z) => new(_vx + x / z * _f, _vy - y / z * _f);
    /// <summary>How many pixels a metre takes up at a distance.</summary>
    public float Scale(float z) => _f / z;
    /// <summary>How far off the nearest thing is at a pixel.</summary>
    public float Z(int x, int y) => _z != null && (uint)x < (uint)_e.W && (uint)y < (uint)_e.H ? _z[y * _e.W + x] : float.MaxValue;

    bool Blocked(V3 from, V3 d, float most)
    {
        Spot s = default;
        foreach (var p in _all)
            if (p.Casts && p.Hit(from, d, most, out _, ref s) && p.Paint(s) != null) return true;
        return false;
    }

    /// <summary>How much sun gets to a spot (1 all of it): for the dust in a beam of light.</summary>
    public float Sunny(V3 p) => _sunK > 0 && !Blocked(p, _sun, 200) ? 1 : 0;

    V3 Shade(Spot s, Mat m, int px, int py)
    {
        if (m.Glow > 0) return m.R[m.T];
        float tone = m.T + Sky + V3.Dot(s.N, From) * Up;
        var warm = V3.Zero;
        var at = s.P + s.N * (0.004f + s.Px * 0.5f);
        if (_sunK > 0)
        {
            float n = V3.Dot(s.N, _sun);
            if (n > 0 && !Blocked(at, _sun, 200)) { float k = _sunK * (0.35f + 0.65f * n); tone += k; warm += _sunC * k; }
        }
        foreach (var l in _lamps)
        {
            var to = l.At - at;
            float d = to.Length();
            if (d >= l.Reach || d < 1e-4f) continue;
            to /= d;
            float n = MathF.Max(0, V3.Dot(s.N, to)) * 0.8f + 0.2f, k = l.K * (1 - d / l.Reach) * (1 - d / l.Reach) * n;
            if (k < 0.006f) continue;
            if (l.Shadow)
            {
                if (l.Size <= 0) { if (Blocked(at, to, d - 0.02f)) k *= 0.12f; }
                else
                {
                    // A big soft light: some of it gets round the edges.
                    int seen = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        var q = l.At + new V3(((i & 1) - 0.5f) * l.Size, ((i >> 1) - 0.5f) * l.Size, ((i ^ (px + py)) % 2 - 0.5f) * l.Size) - at;
                        float dq = q.Length();
                        if (!Blocked(at, q / dq, dq - 0.02f)) seen++;
                    }
                    k *= 0.1f + 0.9f * seen / 4;
                }
            }
            tone += k;
            warm += l.C * k;
        }
        if (Corners > 0)
        {
            // Looks round from the spot: the more there is close by, the less light gets in.
            var side = MathF.Abs(s.N.Y) > 0.9f ? new V3(1, 0, 0) : new V3(0, 1, 0);
            var a = V3.Normalize(V3.Cross(s.N, side));
            var b = V3.Cross(s.N, a);
            float turn = ((px & 1) * 2 + (py & 1)) * 0.4f;
            int shut = 0;
            for (int i = 0; i < 4; i++)
            {
                float w = turn + i * MathF.PI / 2;
                if (Blocked(at, V3.Normalize(s.N * 0.75f + a * MathF.Cos(w) + b * MathF.Sin(w)), CornerReach)) shut++;
            }
            tone -= Corners * shut / 4f;
        }
        var c = m.R[tone];
        c += (c * 1.5f + new V3(0.03f)) * warm * 0.55f;
        if (Far > 0) c = Tone.Mix(c, Tone.Rgb(Air), 1 - MathF.Pow(0.5f, s.P.Z / Far));
        return V3.Min(c, V3.One);
    }

    /// <summary>Paints everything built so far onto a sheet. Where there's nothing, or a hole, the sheet stays as it was.</summary>
    public void Paint(Sheet to)
    {
        int w = to.W, h = to.H;
        _z = new float[w * h];
        Array.Fill(_z, float.MaxValue);
        foreach (var p in _all)
        {
            // The part of the picture it can be in.
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            bool close = false;
            foreach (var c in p.Corners())
            {
                if (c.Z < 0.05f) { close = true; continue; }
                var q = At(c.X, c.Y, c.Z);
                (x0, y0, x1, y1) = (Math.Min(x0, q.X), Math.Min(y0, q.Y), Math.Max(x1, q.X), Math.Max(y1, q.Y));
            }
            (p.X0, p.Y0, p.X1, p.Y1) = close ? (0, 0, w, h) : ((int)Math.Clamp(x0 - 1, 0, w), (int)Math.Clamp(y0 - 1, 0, h), (int)Math.Clamp(x1 + 2, 0, w), (int)Math.Clamp(y1 + 2, 0, h));
        }
        Parallel.For(0, h, Easel.Hands, y =>
        {
            var row = _all.Where(p => y >= p.Y0 && y < p.Y1).ToArray();
            for (int x = 0; x < w; x++)
            {
                var d = new V3((x + 0.5f - _vx) / _f, (_vy - y - 0.5f) / _f, 1);
                float best = 400;
                Spot at = default;
                Mat? mat = null;
                foreach (var p in row)
                {
                    if (x < p.X0 || x >= p.X1) continue;
                    Spot s = default;
                    if (!p.Hit(V3.Zero, d, best, out float t, ref s)) continue;
                    s.Px = t / _f;
                    if (p.Paint(s) is { } m) { (best, at, mat) = (t, s, m); continue; }
                    // Through a hole: the far side of a box may still be there.
                    if (p is not Block) continue;
                    var past = d * (t + 0.0005f);
                    Spot b = default;
                    if (Inside((Block)p, past, d, best - t, out float t2, ref b)) { b.Px = (t + t2) / _f; if (p.Paint(b) is { } m2) (best, at, mat) = (t + t2, b, m2); }
                }
                if (mat is not { } stuff) continue;
                to.Set(x, y, Shade(at, stuff, x, y));
                _z[y * w + x] = best;
            }
        });
    }

    static bool Inside(Block b, V3 o, V3 d, float most, out float t, ref Spot s)
    {
        t = float.MaxValue;
        int axis = -1, side = 0;
        for (int a = 0; a < 3; a++)
        {
            float oo = a == 0 ? o.X : a == 1 ? o.Y : o.Z, dd = a == 0 ? d.X : a == 1 ? d.Y : d.Z, lo = a == 0 ? b.Lo.X : a == 1 ? b.Lo.Y : b.Lo.Z, hi = a == 0 ? b.Hi.X : a == 1 ? b.Hi.Y : b.Hi.Z;
            if (MathF.Abs(dd) < 1e-8f) continue;
            float q = ((dd > 0 ? hi : lo) - oo) / dd;
            if (q > 0 && q < t) { t = q; axis = a; side = dd > 0 ? -1 : 1; }
        }
        if (axis < 0 || t > most) return false;
        s.P = o + d * t;
        s.N = axis == 0 ? new V3(side, 0, 0) : axis == 1 ? new V3(0, side, 0) : new V3(0, 0, side);
        (s.U, s.V) = axis == 0 ? (s.P.Z, s.P.Y) : axis == 1 ? (s.P.X, s.P.Z) : (s.P.X, s.P.Y);
        return true;
    }

    /// <summary>Paints something flat (a person, a cat, a bush) standing at a distance: what's nearer stays in front of it.</summary>
    public void Stand(Sheet on, float z, Action<Sheet> paint)
    {
        var t = new Sheet(on.W, on.H, 0);
        paint(t);
        for (int i = 0; i < t.A.Length; i++)
        {
            if (t.A[i] <= 0 || _z != null && _z[i] < z) continue;
            on.C[i] = on.A[i] > 0 ? Tone.Mix(on.C[i], t.C[i], t.A[i]) : t.C[i];
            on.A[i] = Math.Max(on.A[i], t.A[i]);
            if (_z != null) _z[i] = z;
        }
    }
}

/// <summary>What rooms and houses are made of, for <see cref="Space"/>: boards, stones, logs, shingles, books.</summary>
public static class Stuff
{
    static float Fine(float size, float px) => Math.Clamp(1.7f - px / size * 1.6f, 0, 1);

    public static Func<Spot, Mat?> Plain(Ramp r, float t = 0, float rough = 0.06f, int seed = 1) => s => new Mat(r, t + (N.F(s.U * 7, s.V * 7, seed, 3) - 0.5f) * rough * 2);

    /// <summary>Something that shines of itself: a lamp's glass, a window with light behind it.</summary>
    public static Func<Spot, Mat?> Glow(Ramp r, float t = 0.7f) => s => new Mat(r, t, 1);

    /// <summary>Boards, with their grain and the dark between them: along V, or along U (across).</summary>
    public static Func<Spot, Mat?> Boards(Ramp r, float wide, bool across, int seed, float t = 0, float wear = 1) => s =>
    {
        var (u, v) = across ? (s.V, s.U) : (s.U, s.V);
        int b = (int)MathF.Floor(u / wide);
        float f = u - b * wide, own = N.H(b, 3, seed) - 0.5f, fine = Fine(wide, s.Px);
        float grain = N.F(u / (wide * 0.2f) + b * 13, v / (wide * 3), seed + b * 7, 3) - 0.5f;
        float k = own * 0.2f + grain * 0.32f * fine * wear;
        if (f < Math.Max(wide * 0.06f, s.Px * 0.9f)) k -= 0.26f * fine;
        else if (f < Math.Max(wide * 0.14f, s.Px * 1.9f)) k += 0.07f * fine;
        float len = wide * 13, cut = v + N.H(b, 9, seed) * len;
        if (cut - MathF.Floor(cut / len) * len < s.Px) k -= 0.2f * fine;
        return new Mat(r, t + k);
    };

    /// <summary>Stones or bricks in rows.</summary>
    public static Func<Spot, Mat?> Stones(Ramp r, float row, float wide, int seed, float t = 0, float rough = 0.24f, float even = 0) => s =>
    {
        float fine = Fine(row, s.Px), wob = 1 - even;
        float v = s.V + (N.V(s.U / (row * 2), s.V / (row * 2), seed + 2) - 0.5f) * row * 0.28f * wob;
        int ry = (int)MathF.Floor(v / row);
        float w = wide * (even > 0.5f ? 1 : 0.8f + 0.5f * N.H(ry, 1, seed));
        float uu = s.U + (even > 0.5f ? (ry & 1) * 0.5f : N.H(ry, 2, seed)) * w + (N.V(s.U / (row * 1.6f), s.V / (row * 1.6f), seed + 3) - 0.5f) * row * 0.24f * wob;
        int col = (int)MathF.Floor(uu / w);
        if (even < 0.5f && N.H(col >> 1, ry, seed + 5) < 0.24f) { col >>= 1; col += 7000; uu = s.U + N.H(ry, 2, seed) * w; w *= 2; }
        float fu = uu - MathF.Floor(uu / w) * w, fv = v - ry * row, gap = Math.Max(row * 0.09f, s.Px * 0.9f);
        float k = (N.H(col, ry, seed + 7) - 0.5f) * rough + (N.F(s.U / (row * 0.5f), s.V / (row * 0.5f), seed + 11, 3) - 0.5f) * 0.26f * fine;
        if (fv < gap || fu < gap) k -= 0.24f * fine;
        else if (fv > row - gap * 1.4f) k += 0.1f * fine;
        else if (fv < gap * 2.2f) k -= 0.07f * fine;
        return new Mat(r, t + k);
    };

    /// <summary>Round logs one on the other.</summary>
    public static Func<Spot, Mat?> Logs(Ramp r, float row, int seed, float t = 0) => s =>
    {
        float q = s.V / row;
        int b = (int)MathF.Floor(q);
        float f = q - b, fine = Fine(row, s.Px);
        float k = (MathF.Sin(f * MathF.PI) * 0.26f - 0.16f) * fine + (N.H(b, 2, seed) - 0.5f) * 0.1f + (N.F(s.U / (row * 1.5f), q * 3.2f, seed + b, 3) - 0.5f) * 0.26f * fine;
        if (f < Math.Max(0.09f, s.Px / row)) k -= 0.2f * fine;
        // A long crack here and there.
        if (N.V(s.U / (row * 3), b * 7, seed + 5) > 0.66f && MathF.Abs(f - 0.55f) < Math.Max(0.03f, s.Px / row * 0.5f)) k -= 0.16f * fine;
        return new Mat(r, t + k);
    };

    /// <summary>Shingles or tiles in rows, each lying on the one below.</summary>
    public static Func<Spot, Mat?> Shingles(Ramp r, float row, float wide, int seed, float t = 0, float moss = 0, Ramp? green = null, float snow = 0) => s =>
    {
        float q = s.V / row, fine = Fine(row, s.Px);
        int b = (int)MathF.Floor(q);
        float f = q - b;
        int c = (int)MathF.Floor(s.U / wide + (b & 1) * 0.5f + (N.H(b, 4, seed) - 0.5f) * 0.3f);
        float g = s.U / wide + (b & 1) * 0.5f + (N.H(b, 4, seed) - 0.5f) * 0.3f - c;
        float own = N.H(c, b, seed + 5) - 0.5f, k = own * 0.24f + (N.F(s.U * 5, s.V * 5, seed + 3, 3) - 0.5f) * 0.16f;
        if (snow > 0 && N.F(s.U * 0.9f, s.V * 1.6f, seed + 8, 3) < snow) return new Mat(new Ramp(0x3C4C78, 0x7C90BC, 0xC0D0EC, 0xF2F6FF), t + 0.22f + own * 0.06f);
        if (f < Math.Max(0.16f, s.Px / row)) k -= 0.2f * fine;
        else if (f < Math.Max(0.34f, s.Px / row * 2)) k += 0.07f * fine;
        if (g < Math.Max(0.07f, s.Px / wide * 0.8f)) k -= 0.14f * fine;
        if (moss > 0 && green != null && N.F(s.U * 1.3f, s.V * 2.1f, seed + 9, 4) < moss) return new Mat(green, t + k + 0.06f);
        return new Mat(r, t + k);
    };

    /// <summary>Lime plaster: uneven, with stains running down and a bare patch now and then.</summary>
    public static Func<Spot, Mat?> Plaster(Ramp r, int seed, float t = 0, Ramp? under = null, float bare = 0) => s =>
    {
        float n = N.F(s.U * 1.6f, s.V * 1.9f, seed, 4);
        if (bare > 0 && under != null && n < bare) return new Mat(under, t - 0.04f + (N.H((int)(s.U * 9), (int)(s.V * 14), seed) - 0.5f) * 0.16f);
        return new Mat(r, t + (n - 0.5f) * 0.22f + (N.V(s.U * 9, s.V * 0.8f, seed + 3) - 0.5f) * 0.08f);
    };

    /// <summary>Shelves full of books: hundreds of backs in every colour, some leaning, some lying in a pile.</summary>
    public static Func<Spot, Mat?> Books(Ramp shelf, Ramp[] covers, float high, int seed, float t = 0, float full = 0.92f) => s =>
    {
        int row = (int)MathF.Floor(s.V / high);
        float v = s.V - row * high;
        if (v < high * 0.1f) return new Mat(shelf, t + 0.1f + (N.F(s.U * 8, s.V * 30, seed, 2) - 0.5f) * 0.2f);
        // Uprights every metre or so.
        float bay = 1.15f, bu = s.U / bay - MathF.Floor(s.U / bay);
        if (bu < 0.05f) return new Mat(shelf, t + 0.04f + (N.F(s.U * 40, s.V * 5, seed + 1, 2) - 0.5f) * 0.2f);
        v = (v / high - 0.1f) / 0.9f;
        int bayId = (int)MathF.Floor(s.U / bay);
        // The books stand in thin slots; two slots side by side may be one thick book.
        const float slot = 0.042f;
        int i = (int)MathF.Floor(s.U / slot);
        if (N.H(i >> 1, row, seed + 2) < 0.45f) i = (i >> 1) * 2 + 100000;
        float tall = 0.6f + 0.3f * N.H(i, row, seed + 3), f = s.U / slot - MathF.Floor(s.U / slot);
        bool gap = N.H(bayId * 7 + (int)(bu * 5), row, seed + 6) > full;
        if (gap && v < 0.34f)
        {
            // A pile lying down.
            int q = (int)(v / 0.09f);
            return new Mat(covers[(int)(N.H(q, bayId * 31 + row, seed + 8) * covers.Length) % covers.Length], t + (v / 0.09f - q < 0.3f ? -0.16f : 0.04f));
        }
        if (gap || v > tall) return new Mat(shelf, t - 0.34f);
        float k = (N.H(i, row, seed + 5) - 0.5f) * 0.24f + (i < 90000 && f < 0.24f ? -0.13f : 0);
        // Gold bands on the backs.
        float band = MathF.Abs(v / tall - 0.8f);
        if (N.H(i, row, seed + 9) < 0.5f && (band < 0.03f || MathF.Abs(v / tall - 0.2f) < 0.03f)) k += 0.26f * Fine(0.05f, s.Px);
        if (v > tall - 0.05f) k += 0.08f;
        return new Mat(covers[(int)(N.H(i, row, seed + 4) * covers.Length) % covers.Length], t + k);
    };

    /// <summary>Little drawers, each with a knob and a paper label.</summary>
    public static Func<Spot, Mat?> Drawers(Ramp wood, float w, float h, int seed, float t = 0) => s =>
    {
        int c = (int)MathF.Floor(s.U / w), r = (int)MathF.Floor(s.V / h);
        float u = s.U / w - c, v = s.V / h - r, ex = Math.Max(0.06f, s.Px / w), ey = Math.Max(0.09f, s.Px / h);
        if (u < ex || v < ey) return new Mat(wood, t - 0.24f);
        if (v > 1 - ey) return new Mat(wood, t + 0.14f);
        if (MathF.Abs(u - 0.53f) < 0.26f && v > 0.52f && v < 0.8f) return new Mat(new Ramp(0x4A3A28, 0xB49C70, 0xF0E0B4), t + 0.24f + (N.H((int)(u * 14), c * 3 + r, seed) < 0.4f && v < 0.7f && v > 0.58f ? -0.3f : 0));
        if (MathF.Abs(u - 0.53f) < Math.Max(0.06f, s.Px / w) && MathF.Abs(v - 0.3f) < Math.Max(0.1f, s.Px / h)) return new Mat(new Ramp(0x3A2410, 0xB07C2C, 0xFFE08C), t + 0.2f);
        return new Mat(wood, t + (N.H(c, r, seed) - 0.5f) * 0.14f + (N.F(s.U * 12, s.V * 60, seed + c, 2) - 0.5f) * 0.2f);
    };

    /// <summary>Paint only where asked, with something else (or nothing) elsewhere.</summary>
    public static Func<Spot, Mat?> But(this Func<Spot, Mat?> paint, Func<Spot, bool> where, Func<Spot, Mat?>? other = null) => s => where(s) ? other?.Invoke(s) : paint(s);
}
