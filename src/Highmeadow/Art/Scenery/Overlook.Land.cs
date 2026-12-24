using Highmeadow.Core;
using Microsoft.Xna.Framework;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>The land under that sky: the woods, the valley with its river and village, the mill's knoll, and the hill we're on.</summary>
public sealed partial class Overlook
{
    sealed partial class Hand
    {
        /// <summary>A smooth line through some points.</summary>
        static V2[] Curve(int each, params V2[] p)
        {
            var o = new List<V2>();
            for (int i = 0; i + 1 < p.Length; i++)
            {
                V2 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
                for (int k = 0; k < each; k++)
                {
                    float t = k / (float)each, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3));
                }
            }
            o.Add(p[^1]);
            return o.ToArray();
        }

        static V2 On(V2[] line, float t)
        {
            float k = Math.Clamp(t, 0, 1) * (line.Length - 1);
            int i = Math.Min((int)k, line.Length - 2);
            return V2.Lerp(line[i], line[i + 1], k - i);
        }

        static readonly Ramp Firs = new(0x0B1A1C, 0x173028, 0x294A34, 0x487045, 0x7E9E60);

        /// <summary>A tree in the distance, of whatever grows there at this time of year.</summary>
        void FarTree(Sheet s, float x, float y, float size, float far)
        {
            int n = rng.Next(99);
            if (n % 4 == 3 || winter && n % 3 != 0) Brush.Spruce(s, x, y, size * 1.9f, In(Firs, far), toSun, n, winter ? 0.75f : 0, In(Snows, far * 0.8f));
            else Brush.FarTree(s, x, y, size, In(Leaves(n), far), winter ? V(0.2f, -0.9f) : toSun, rng);
        }

        void Woods()
        {
            var s = New("woods", 0.165f);
            float Line(float x)
            {
                float f = F(x);
                return Hz + (30 - 30 * N.Smooth(0.46f, 0.02f, f) - 6 * N.Smooth(0.86f, 1.05f, f) + (N.F(x / (52 * U), 3, 8, 3) - 0.5f) * 18) * U;
            }
            Brush.Slope(s, Line, Y(0.66f), In(Grass(), 0.30f), (x, y) => 0.42f + (N.F(x / 20f, y / 7f, 3, 3) - 0.5f) * 0.5f, rng, 3, 6, 0.2f);
            foreach (var (x, y) in Enumerable.Range(0, 330).Select(_ => { float x = R() * W; return (x, Line(x) + (2 + 46 * MathF.Pow(R(), 1.3f)) * U); }).OrderBy(p => p.Item2))
                if (F(x) is < 0.5f or > 0.93f || R() < 0.45f) FarTree(s, x, y, (5 + 3.4f * R()) * U, 0.27f);
            Brush.Haze(s, Hz, Y(0.60f), m.Air, 0.30f * m.Thick, 14, 0.8f);
            if (light == Daylight.Dawn || rain) e.Stir(new MistBanks(e, 9, Y(0.50f), Y(0.57f), m.Air, 0.17f, 4, 36));
        }

        // ───────────────────────── The valley ─────────────────────────

        void Valley()
        {
            var s = New("valley", 0.215f);
            float hz = Hz + 6 * U, end = Y(0.88f);
            float Top(float x) => Hz + (36 + 8 * N.Smooth(0.45f, 0.05f, F(x)) + (N.V(x / (30 * U), 2, 6) - 0.5f) * 8) * U;
            // Clouds throw shadows on the fields by day; by night the moon lies on them.
            float Sun(float x, float y)
            {
                float patch = N.Smooth(0.36f, 0.62f, N.F(x / (120 * U), y / (24 * U), 77, 3));
                if (light == Daylight.Day && !rain) return Math.Clamp(0.34f + 0.72f * patch, 0, 1);
                float near = 1 - MathF.Min(1, MathF.Abs(F(x) - m.Sun.X) / 0.55f);
                return rain ? 0.42f + 0.16f * patch : 0.34f + 0.20f * patch + 0.34f * near;
            }
            Ramp[] crops = season switch
            {
                Season.Spring => new[] { Grass(), Green, new Ramp(0x2A3A20, 0x5C7A34, 0x9CB84C, 0xDCE67C), new Ramp(0x4C2440, 0x9A3E6C, 0xE4709C, 0xFFC0D2), new Ramp(0x4E3812, 0xA8801E, 0xF0C83C, 0xFFF29A), new Ramp(0x2E2018, 0x5E4230, 0x92694A, 0xC49A70) },
                Season.Summer => new[] { new Ramp(0x4A3412, 0xA0742A, 0xE4B04A, 0xFFE48C), Grass(), Lush, new Ramp(0x4E3A10, 0xB0841C, 0xF6C832, 0xFFF08C), new Ramp(0x2E2650, 0x5E4C94, 0x9A80CC, 0xD4BEF0), new Ramp(0x3C4A20, 0x7A8C36, 0xBCC05A, 0xECE298) },
                Season.Fall => new[] { new Ramp(0x4A3014, 0x986428, 0xD89C42, 0xFBD684), new Ramp(0x2C1C16, 0x583826, 0x8C5E3C, 0xC09060), new Ramp(0x46301A, 0x8C5A26, 0xCC7C2E, 0xF6B056), new Ramp(0x3A3A1E, 0x72702E, 0xAEA246, 0xE0D07A), new Ramp(0x3E2018, 0x7E3A22, 0xBC5E30, 0xEE9A58) },
                _ => new[] { Snows, new Ramp(0x6A80A8, 0x9CB2D0, 0xC8D8E8, 0xF4FAFE), new Ramp(0x7284A4, 0xA8B6CA, 0xD0D8E2, 0xFAFCFE) },
            };
            Brush.Fields(s, hz, end, X(0.56f), 27 * U, crops.Select(c => In(c)).ToArray(), In(winter ? Rime : new Ramp(0x14261E, 0x2A4626, 0x4C6E30, 0x86A048)), Sun, 9, 64 * U, m.Air, 0.80f * m.Thick);
            for (int x = 0; x < W; x++) for (int y = (int)hz; y < Top(x); y++) s.Clear(x, y);

            // The river comes from the falls and winds past the village.
            var bed = Curve(26, V(X(0.822f), Y(0.572f)), V(X(0.745f), Y(0.582f)), V(X(0.70f), Y(0.592f)), V(X(0.735f), Y(0.612f)), V(X(0.728f), Y(0.638f)), V(X(0.655f), Y(0.660f)), V(X(0.58f), Y(0.682f)), V(X(0.575f), Y(0.720f)), V(X(0.655f), Y(0.768f)), V(X(0.67f), Y(0.84f)), V(X(0.62f), Y(0.90f)));
            var glints = new List<(float, float)>();
            float Half(float t) => (1.8f + 17 * MathF.Pow(t, 1.7f)) * U;
            bool Wet(float x, float y, float more)
            {
                for (int i = 0; i <= 90; i++) { float t = i / 90f; var p = On(bed, t); if (MathF.Abs(p.Y - y) < more * 0.8f + 2 * U && MathF.Abs(p.X - x) < Half(t) * 1.5f + more) return true; }
                return false;
            }
            float moon = X(m.Sun.X);
            for (int i = 0; i <= 2600; i++)
            {
                float t = i / 2600f;
                var p = On(bed, t);
                float half = Half(t) * 1.5f;
                for (int x = (int)(p.X - half); x <= p.X + half; x++)
                {
                    float u = (x - p.X) / half;
                    if (MathF.Abs(u) > 0.90f) { s.Set(x, (int)p.Y, In(winter ? Snows : new Ramp(0x3A3424, 0x6E6A44, 0xA8A468), 0.2f)[u > 0 ? 0.35f : 0.6f]); continue; }
                    // The sky in it: the light from the horizon far off, the blue from higher up nearer to us.
                    float up = 0.93f - 0.46f * t + (N.V(x / (9 * U), p.Y / 1.3f, 5) - 0.5f) * 0.34f;
                    var c = m.Sky[up];
                    float shine = MathF.Exp(-MathF.Pow((x - moon) / (120 * U), 2)) * (dusk ? 0.34f : night ? 0.30f : 0.12f);
                    c = Tone.Mix(c, Tone.Rgb(m.Glow), shine * (0.4f + N.V(x / (6 * U), p.Y / 1.1f, 15)));
                    s.Set(x, (int)p.Y, Tone.Mix(c, Tone.Rgb(winter ? 0xE8F2FCu : 0xFFFFFF), light == Daylight.Day ? 0.16f : 0.03f));
                    if (rng.NextDouble() < 0.006) glints.Add((x, (int)p.Y));
                }
            }
            e.Stir(new Glitter(e, glints.Take(70), night ? 0xE4F4FFu : m.Glow == 0 ? 0xFFFFFFu : 0xFFFBE8, 1, 1, 3 * U));

            // A road from the village up to us; what drives along it is drawn later.
            _village = V(X(0.625f), Y(0.612f));
            var road = Curve(26, V(X(0.50f), Y(0.578f)), V(X(0.56f), Y(0.594f)), V(X(0.625f), Y(0.622f)), V(X(0.60f), Y(0.652f)), V(X(0.50f), Y(0.688f)), V(X(0.475f), Y(0.735f)), V(X(0.52f), Y(0.80f)));
            var dust = In(winter ? new Ramp(0x8698B4, 0xC0CEDE, 0xE4ECF4) : new Ramp(0x5A4A34, 0x9C8660, 0xD8C492, 0xF6E8BC), 0.12f);
            for (int i = 0; i <= 1800; i++)
            {
                float t = i / 1800f, half = (0.9f + 5 * t * t) * U * 1.3f;
                var p = On(road, t);
                for (int x = (int)(p.X - half); x <= p.X + half; x++) if (!Wet(x, p.Y, 0)) s.Set(x, (int)p.Y, dust[0.62f + (N.V(x / 3f, p.Y / 1.5f, 8) - 0.5f) * 0.4f - (MathF.Abs(x - p.X) > half * 0.75f ? 0.18f : 0)]);
            }

            // Trees along the hedges and the banks, and the village among them.
            float far(float y) => 0.30f * MathF.Exp(-(y - hz) / (40 * U));
            var trees = Enumerable.Range(0, 300).Select(_ => (X: R() * W, Y: hz + (32 + MathF.Pow(R(), 1.4f) * 150) * U)).Where(p => p.Y > Top(p.X) + 3 * U && !Wet(p.X, p.Y, 5 * U) && V2.Distance(V(p.X, p.Y * 1.8f), V(_village.X, _village.Y * 1.8f)) > 66 * U && !Enumerable.Range(0, 30).Any(i => V2.Distance(On(road, i / 29f), V(p.X, p.Y)) < 8 * U)).ToList();
            var houses = Houses().ToList();
            foreach (var (_, draw) in trees.Select(p => (p.Y, (Action)(() => FarTree(s, p.X, p.Y, (3 + 8.5f * N.Smooth(hz, end, p.Y)) * U, far(p.Y))))).Concat(houses.Select(h => (h.Foot, (Action)(() => House(s, h))))).OrderBy(p => p.Item1)) draw();
            Bridge(s, On(bed, 0.565f), On(bed, 0.60f));
            Brush.Haze(s, Hz + 20 * U, Y(0.62f), m.Air, 0.36f * m.Thick, 8, 0.8f);
            if (dusk) Brush.Lamp(s, X(m.Sun.X), Hz + 40 * U, 360 * U, 110 * U, m.Glow, 0.20f);
            if (night)
            {
                Brush.Lamp(s, _village.X, _village.Y - 4 * U, 74 * U, 26 * U, 0xFFB050, winter ? 0.26f : 0.5f);
                e.Stir(new Flicker(houses.Where((_, i) => i % 3 == 0).Select(h => (h.X + h.Wide * 0.4f, h.Foot - h.Wide * 0.2f, 9 * U)), 0xFFA040, 0.34f, 0.25f, 3));
            }
            else if (m.Lamps) e.Stir(new Flicker(houses.Where((_, i) => i % 5 == 0).Select(h => (h.X + h.Wide * 0.4f, h.Foot - h.Wide * 0.2f, 7 * U)), 0xFFB060, 0.2f, 0.25f, 3));
            uint smoke = night ? 0x7088A8u : dusk ? 0xE0B8B8u : 0xE8F0F4;
            foreach (var h in houses.Where((_, i) => i % 6 == 1)) e.Stir(new Smoke(e, h.X + h.Wide * 0.66f, h.Foot - h.Wide * 0.95f, smoke, 26, 14, 0.8f, 4, 0.26f, 9));
            e.Stir(new Wayfarer(road, U, night || m.Lamps, In(Build.Timber), In(new Ramp(0x6A5A48, 0xB8A488, 0xF0E4C8)), In(new Ramp(0x24160E, 0x5A3820, 0x8E5E38))));
            if (light == Daylight.Dawn || rain) e.Stir(new MistBanks(e, 10, Y(0.60f), Y(0.72f), m.Air, 0.13f, 5, 34));
        }

        readonly record struct Home(float X, float Foot, float Wide, int Roof, bool Church);

        IEnumerable<Home> Houses()
        {
            // Two crooked rows round the green, and a few that stand by themselves.
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * MathF.Tau, ring = i % 3 == 0 ? 0.55f : 1;
                float x = _village.X + (MathF.Cos(a) * 58 * ring + (R() - 0.5f) * 14) * U, y = _village.Y + (MathF.Sin(a) * 17 * ring + (R() - 0.5f) * 5) * U;
                yield return new(x, y, (10.5f + (y - _village.Y) / U * 0.16f + 2.4f * R()) * U, rng.Next(3), false);
            }
            yield return new(_village.X - 4 * U, _village.Y - 7 * U, 12 * U, 1, true);
        }

        void House(Sheet s, Home h)
        {
            float air = 0.16f;
            var roof = In(winter ? new Ramp(0x4E6288, 0x90A8CA, 0xDCE8F4, 0xFFFFFF) : h.Roof switch { 0 => Build.Tiles, 1 => Build.Slates, _ => Build.Thatch }, air);
            var wall = In(Build.Plaster, air);
            if (!h.Church)
            {
                Build.Cottage(s, h.X, h.Foot, h.Wide, wall, roof, sunSide, 0.55f, m.Lamps && R() < (night ? 0.95f : 0.6f), rng);
                return;
            }
            // The church: its nave and a tower with a pointed roof.
            Build.Cottage(s, h.X, h.Foot, h.Wide * 1.25f, In(Build.Stone, air), roof, sunSide, 0.62f, m.Lamps, rng);
            float w = 6.4f * U, high = 20 * U, spire = 17 * U;
            var st = In(Build.Stone, air);
            for (int y = 0; y < high; y++) for (int x = 0; x < w; x++) s.Set((int)(h.X - w + x), (int)h.Foot - y, st[0.62f + (x / w - 0.5f) * sunSide * 0.4f + (N.H(x, y, 4) - 0.5f) * 0.12f]);
            for (int y = 0; y < spire; y++) { float half = (w / 2 + 1) * (1 - y / spire); for (float x = -half; x <= half; x++) s.Set((int)(h.X - w / 2 + x), (int)(h.Foot - high - y), roof[0.45f + x / (half + 1) * sunSide * 0.3f]); }
            if (m.Lamps) for (int y = 0; y < 3 * U; y++) s.Set((int)(h.X - w / 2), (int)(h.Foot - high * 0.8f) + y, Build.Bright);
        }

        /// <summary>A little humpbacked bridge of stone.</summary>
        void Bridge(Sheet s, V2 a, V2 b)
        {
            var at = (a + b) / 2;
            float half = 17 * U, rise = 6 * U;
            var st = In(Build.Stone, 0.14f);
            for (int x = (int)-half; x <= half; x++)
            {
                float u = x / half, deck = at.Y - 3 * U - rise * (1 - u * u), arch = MathF.Abs(u) < 0.62f ? at.Y + 2 * U - 6.4f * U * MathF.Sqrt(1 - u * u / 0.385f) : 1e6f;
                for (int y = (int)deck; y < at.Y + 3 * U; y++) if (y < arch) s.Set((int)at.X + x, y, st[(y < deck + 1.5f * U ? 0.86f : 0.60f) + (N.H(x / 2, y / 2, 5) - 0.5f) * 0.16f]);
            }
        }

        // ───────────────────────── The mill's knoll and the wooded slope ─────────────────────────

        void Knoll()
        {
            var s = New("knoll", 0.37f);
            float Line(float x)
            {
                float f = F(x);
                float left = Y(0.655f) - 14 * U * N.Smooth(0.10f, 0.40f, f) + 100 * U * MathF.Pow(N.Smooth(0.44f, 0.64f, f), 1.4f);
                float right = Y(0.93f) - 130 * U * N.Smooth(0.82f, 1.04f, f);
                return MathF.Min(left, right) + (N.V(x / (22 * U), 1, 6) - 0.5f) * 5 * U;
            }
            float Lit(float x, float y) => 0.50f + (N.F(x / (44 * U), y / (13 * U), 14, 3) - 0.5f) * 0.5f - (y - Line(x)) / VH * 0.7f + (winter ? 0.14f : 0);
            var grass = In(Grass(), 0.08f);
            Brush.Slope(s, Line, H, grass, Lit, rng, 3, 7, 0.22f);
            // Rows of corn, tulips or stubble down the side of it.
            var crop = season switch { Season.Spring => new Ramp(0x4A2038, 0x9C3A62, 0xE86C92, 0xFFC4D0), Season.Summer => new Ramp(0x54380E, 0xB07C24, 0xF0BC48, 0xFFEE9C), Season.Fall => new Ramp(0x4A2C14, 0x94602A, 0xD49A48, 0xFAD88C), _ => null };
            // (It lies on the slope: wider towards us, its edges worn.)
            bool Patch(float x, float y)
            {
                float d = (y - Line(x)) / U, worn = (N.V(x / (9 * U), y / (7 * U), 33) - 0.5f) * 9, f = F(x) + worn * 0.0018f;
                d += worn * 0.7f;
                return d is > 15 and < 60 && f > 0.150f - d * 0.0024f && f < 0.345f + d * 0.0011f;
            }
            if (crop != null)
            {
                var c = In(crop, 0.08f);
                if (season == Season.Spring)
                    s.Each(0, 0, W, H, (x, y) => !Patch(x, y) || !s.Has(x, y) ? null : MathF.Sin((x - X(0.24f)) / (0.62f * U + (y - Line(x)) * 0.052f) + N.V(x / 12f, y / 5f, 3) * 0.8f) > -0.15f ? c[Lit(x, y) + 0.2f + (N.H(x / 2, y / 2, 4) - 0.5f) * 0.4f] : grass[Lit(x, y) - 0.12f]);
                else Brush.Wheat(s, x => Line(x) + 14 * U, Y(0.86f), 4 * U, 8 * U, c, (x, y) => Lit(x, y) + 0.12f, rng, 0.3f, 0.8f, Patch);
            }
            // The wood on the right, down to the river.
            foreach (var (x, y) in Enumerable.Range(0, 60).Select(_ => { float x = X(0.82f + 0.27f * R()); return (x, Line(x) + (4 + 84 * R()) * U); }).OrderBy(p => p.Item2))
            {
                int n = rng.Next(99);
                float size = (9 + 8 * R()) * U * (0.9f + 0.4f * N.Smooth(Y(0.6f), Y(0.9f), y));
                if (n % 3 == 0 || winter && n % 4 != 1) Brush.Spruce(s, x, y, size * 3.4f, In(Firs, 0.06f), toSun, n, winter ? 0.8f : 0, In(Snows));
                else
                {
                    Brush.Beam(s, V(x, y), V(x, y - size), MathF.Max(2, size * 0.16f), In(Build.Timber, 0.06f), 0.3f, -1, n);
                    Brush.Crown(s, x, y - size * 1.25f, size * 0.95f, size * 0.85f, In(Leaves(n), 0.06f), winter ? V(0.1f, -1) : toSun, rng, 0.2f, 0.06f, 0.96f, 8);
                }
            }
            // The farm's cabin, trees behind it, the mill beside.
            foreach (var (f, h) in new[] { (0.322f, 50f), (0.340f, 62f), (0.362f, 54f), (0.415f, 46f) })
                Brush.Spruce(s, X(f), Line(X(f)) + 3 * U, h * U, In(Firs, 0.10f), toSun, (int)(f * 999), winter ? 0.8f : 0, In(Snows));
            var home = V(X(0.352f), Line(X(0.375f)) + 9 * U);
            var smoke = Build.Cabin(s, home.X, home.Y, 0.50f * U, 0.50f + m.Tone, sunSide, 12, m.Lamps, null, winter ? 0.8f : 0);
            // (The cabin and the mill come in their own colours: the light over them is laid on afterwards.)
            void Shaded(int x0, int y0, int x1, int y1) => s.Over(x0, y0, x1, y1, (_, _, c) => c);
            Shaded((int)home.X, (int)(home.Y - 40 * U), (int)(home.X + 60 * U), (int)home.Y);
            var mill = V(X(0.468f), Line(X(0.468f)) + 6 * U);
            var hub = Build.Mill(s, mill.X, mill.Y, 74 * U, 0.52f, sunSide, 21, In(new Ramp(0x4A4048, 0x8A7470, 0xCCB494, 0xF2E0BC, 0xFFF8E0), 0.05f));
            Build.Fence(s, V(home.X - 30 * U, home.Y + 8 * U), V(mill.X - 14 * U, mill.Y + 7 * U), 7 * U, 7 * U, 12, 0.46f, 8, In(Build.Timber));
            for (int i = 0; i < 26; i++)
            {
                float bx = X(0.02f + 0.5f * R()), by = Line(bx) + (12 + 70 * R()) * U;
                if (Patch(bx, by) || bx > home.X - 8 * U && bx < mill.X + 24 * U && by < home.Y + 12 * U) continue;
                Brush.Crown(s, bx, by, (4 + 5 * R()) * U, (3 + 3 * R()) * U, In(winter ? Rime : season == Season.Fall ? Russet : Lush, 0.06f), toSun, rng, 0.12f, 0.05f, 0.9f, 5);
            }
            e.Stir(Build.Sails(hub.X, hub.Y, 41 * U, In(Build.Timber), In(new Ramp(0x8A8078, 0xC8BCA4, 0xF4ECD4, 0xFFFFFF)), 0.62f, rain ? 0.7f : 0.32f));
            e.Stir(new Smoke(e, smoke.X, smoke.Y, night ? 0x7890B0u : dusk ? 0xE8C0BCu : 0xF0F4F6, 48, 26, 1.4f, 7, 0.32f));
            if (m.Lamps)
            {
                float k = 0.5f * U;
                Brush.Lamp(s, home.X + 24 * k, home.Y, 60 * k, 22 * k, 0xFFB050, night ? 0.8f : 0.4f);
                e.Stir(new Flicker(new[] { (home.X + 8 * k, home.Y - 15 * k, 15 * k), (home.X + 39 * k, home.Y - 15 * k, 15 * k), (home.X + 62 * k, home.Y - 14 * k, 17 * k), (home.X + 88 * k, home.Y - 13 * k, 16 * k), (hub.X, hub.Y + 28 * U, 8 * U) }, 0xFFA040, night ? 0.36f : 0.2f, 0.25f, 3));
            }
        }

        void Slope()
        {
            // Our own hill falling away below us, with bushes and the path down.
            float Line(float x) => Y(0.862f) - 24 * U * N.Smooth(0.26f, 0.56f, F(x)) * (1 - 0.5f * N.Smooth(0.62f, 0.95f, F(x))) + (N.V(x / (28 * U), 4, 9) - 0.5f) * 8 * U;
            var s = New("slope", 0.60f, (x, y) => 0.30f * N.Smooth(Line(x) + 6 * U, Line(x) - 16 * U, y));
            float Lit(float x, float y) => 0.46f + (N.F(x / (40 * U), y / (12 * U), 24, 3) - 0.5f) * 0.5f - (y - Line(x)) / VH * 1.2f + (winter ? 0.12f : 0);
            Brush.Slope(s, Line, H, In(Grass()), Lit, rng, 3, 8, 0.2f);
            Brush.Grass(s, x => Line(x) + 1 * U, Y(0.97f), 5 * U, 10 * U, In(Grass()), (x, y) => Lit(x, y) + 0.06f, rng, 0.25f, 0.6f);
            foreach (var (x, y, r, n) in Enumerable.Range(0, 26).Select(i => { float x = X(-0.05f + 1.12f * R()); return (x, Line(x) + (2 + 30 * R()) * U, (6 + 8 * R()) * U, i); }).OrderBy(p => p.Item2))
                Brush.Crown(s, x, y - r * 0.3f, r * 1.25f, r, In(winter ? Rime : season == Season.Fall ? (n % 2 == 0 ? Russet : Gold) : n % 3 == 0 && season == Season.Spring ? Blossom : Lush), winter ? V(0.1f, -1) : toSun, rng, 0.26f, 0.03f, 0.92f, 7);
        }

        // ───────────────────────── The hilltop ─────────────────────────

        float Hill(float x)
        {
            float f = F(x);
            return Y(0.935f) - 46 * U * N.Smooth(0.30f, 0.66f, f) + 20 * U * N.Smooth(0.80f, 1.06f, f) - 12 * U * N.Smooth(0.20f, -0.04f, f) + (N.V(x / (24 * U), 8, 3) - 0.5f) * 6 * U;
        }

        static V2 Up(V2 p, float y) => new(p.X, p.Y - y);

        void Hilltop()
        {
            // Lit from behind when the sun's low: the blades along the top glow.
            float Lit(float x, float y) => 0.60f + (dusk ? 0.10f : 0) + (N.F(x / (34 * U), y / (9 * U), 12, 3) - 0.5f) * 0.44f - (y - Hill(x)) / VH * 2.1f + (winter ? 0.10f : 0);
            float Bend(float x, float y) => N.Smooth(Hill(x) + 10 * U, Hill(x) - 20 * U, y) * 0.8f + 0.12f;
            var grass = In(Grass());
            var back = New("crest", 0.86f, Bend);
            Brush.Slope(back, x => Hill(x) + 2 * U, H, grass, (x, y) => Lit(x, y) - 0.10f, rng, 3, 8, 0.2f);
            if (winter)
            {
                // Snow, soft and blue in its hollows, with dry stalks standing out of it.
                Brush.Slope(back, Hill, H, grass, (x, y) => 0.74f + (N.F(x / (46 * U), y / (12 * U), 5, 3) - 0.5f) * 0.5f - (y - Hill(x)) / VH * 1.1f, rng, 5, 14, 0.07f);
                Brush.Grass(back, x => Hill(x) + 2 * U, H, 9 * U, 17 * U, In(new Ramp(0x4A3A30, 0x86704E, 0xC4AC78, 0xF0E4BC)), (x, y) => 0.6f, rng, 0.3f, 0.11f);
            }
            else Brush.Grass(back, Hill, Y(0.965f), 9 * U, 15 * U, grass, Lit, rng, 0.28f, 0.9f);
            Flowers(back, 44, x => Hill(x), 3, 0.7f);

            // A flat old rock to sit on: the farmer, the cat, a basket, and a lantern when it's dark.
            var who = New("friends", 0.885f);
            float rx = X(0.722f), ry = Hill(rx) + 10 * U;
            var rock = In(new Ramp(0x1E1C24, 0x3C3A42, 0x64626A, 0x96928E, 0xC8C2AE, 0xEEE8D0));
            Props.Boulder(who, rx + 3 * U, ry, 31 * U, 20 * U, rock, toSun, 31, 0.44f, winter ? In(Snows) : In(Green));
            float seat = ry - 30 * U;
            for (int x = (int)(rx - 36 * U); x < rx + 40 * U; x++)
            {
                // Its top is worn flat.
                float cut = seat + 3 * U + MathF.Pow((x - rx) / (24 * U), 2) * 4 * U;
                for (int y = (int)(ry - 50 * U); y < cut; y++) who.Clear(x, y);
                for (int q = 0; q < 2 * U + 1; q++) if (who.Has(x, (int)cut + q)) who.Set(x, (int)cut + q, winter ? In(Snows)[night ? 0.7f : 0.85f] : rock[(night ? 0.56f : 0.82f) - q * 0.1f]);
            }
            _lamp = V(rx + 20 * U, seat + 6.6f * U);
            _cat = V(rx + 50 * U, Hill(rx + 50 * U) + 1 * U);
            uint shade = night ? 0x16264Au : dusk ? 0x5A3450u : rain ? 0x34444Eu : 0x2C3C50;
            float dark = night ? 0.40f : dusk ? 0.16f : rain ? 0.2f : 0.05f;
            new Figure(who, e.Look, rx - 3 * U, seat + 2.4f * U, 1.42f * U, toSun, night ? 0.36f : 0.50f, shade, dark, left: true).Sit(mug: true);
            Basket(who, rx - 46 * U, Hill(rx - 46 * U) + 4 * U, 1.2f * U);
            if (m.Lamps)
            {
                Lantern(who, _lamp.X, _lamp.Y, U * 1.1f);
                var l = Up(_lamp, 6 * U);
                Brush.Lamp(who, l.X, l.Y, 54 * U, 46 * U, 0xFFB050, night ? 0.66f : 0.34f);
                Brush.Lamp(back, l.X, l.Y + 12 * U, 100 * U, 40 * U, 0xFFB050, night ? 0.75f : 0.28f);
                e.Stir(new Flicker(new[] { (l.X, l.Y, 46 * U), (l.X, l.Y, 15 * U) }, 0xFFA848, night ? 0.40f : 0.22f, 0.2f, 4));
            }
            e.Stir(CatFrames());

            var front = New("crest front", 0.90f, (x, y) => N.Smooth(Hill(x) + 24 * U, Hill(x) - 14 * U, y) * 0.8f + 0.12f);
            float Low(float x) => Hill(x) + 11 * U + 9 * U * MathF.Exp(-MathF.Pow((x - rx) / (62 * U), 4)) + (N.V(x / (14 * U), 3, 7) - 0.5f) * 5 * U;
            if (winter)
            {
                Brush.Slope(front, Low, H, grass, (x, y) => 0.80f + (N.F(x / (40 * U), y / (11 * U), 15, 3) - 0.5f) * 0.44f - (y - Low(x)) / VH * 1.3f, rng, 5, 14, 0.06f);
                Brush.Grass(front, x => Low(x) + 2 * U, H, 9 * U, 18 * U, In(new Ramp(0x4A3A30, 0x86704E, 0xC4AC78, 0xF0E4BC)), (x, y) => 0.55f, rng, 0.35f, 0.09f);
            }
            else
            {
                Brush.Slope(front, x => Low(x) + 4 * U, H, grass, (x, y) => 0.2f, rng, 3, 8, 0.1f);
                Brush.Grass(front, Low, H + 6 * U, 10 * U, 22 * U, grass, (x, y) => Lit(x, y) + 0.05f, rng, 0.30f, 0.85f);
            }
            Flowers(front, 78, x => Low(x) + 5 * U * MathF.Exp(-MathF.Pow((x - rx) / (62 * U), 4)), 3.4f, 1);
            if (m.Lamps) Brush.Lamp(front, _lamp.X, _lamp.Y + 16 * U, 96 * U, 34 * U, 0xFFB050, night ? 0.62f : 0.22f);
            if (night && season is Season.Spring or Season.Summer or Season.Fall && !rain) { if (night) e.Stir(new Fireflies(e, 34, X(0.02f), Y(0.62f), X(0.98f), Y(0.94f))); }
        }

        /// <summary>What's in flower on the hill: small heads on stalks, in groups of a kind.</summary>
        void Flowers(Sheet s, int count, Func<float, float> line, float size, float down)
        {
            if (winter) return;
            (uint Petal, uint Heart)[] kinds = season switch
            {
                Season.Spring => new[] { (0xFFFFFFu, 0xFFD24Au), (0xF8D84Au, 0xF09A2Au), (0xF07A9Cu, 0xFFE08Au), (0x9A8CF0u, 0xFFF0B0u) },
                Season.Summer => new[] { (0xE8402Eu, 0x3A1418u), (0xFFFFFFu, 0xFFC83Au), (0x6E86F0u, 0x3A3A8Au), (0xFFC83Au, 0x8A4A1Au) },
                _ => new[] { (0xE88A2Eu, 0x7A3414u), (0xC4588Cu, 0xFFD070u), (0xF4D05Au, 0xA8601Au) },
            };
            var stalk = In(Lush);
            for (int i = 0; i < count; i++)
            {
                float gx = X(-0.06f + 1.12f * R());
                var (petal, heart) = kinds[(int)(N.V(gx / (60 * U), 3, 44) * 1.3f * kinds.Length + R() * 0.8f) % kinds.Length];
                V3 p = m.Under(Tone.Rgb(petal)), h = m.Under(Tone.Rgb(heart)), dim = Tone.Mix(p, m.Under(Tone.Rgb(0x3A2A4A)), 0.34f);
                for (int k = 0; k < 2 + rng.Next(3); k++)
                {
                    float x = gx + (R() - 0.5f) * 26 * U, foot = line(x) + (2 + 26 * down * R()) * U, tall = (11 + 11 * R()) * U, q = size * U * (0.62f + 0.5f * R());
                    float bend = 0.2f + (R() - 0.5f) * 0.6f, hx = x + bend * tall * 0.4f, hy = foot - tall;
                    for (int y = 0; y < tall; y++) { float t = y / tall; s.Set((int)(x + bend * t * t * tall * 0.4f), (int)(foot - y), stalk[0.3f + 0.4f * t]); }
                    int n = Math.Max(1, (int)MathF.Round(q));
                    for (int yy = -n; yy <= n; yy++)
                        for (int xx = -n; xx <= n; xx++)
                        {
                            float d = MathF.Sqrt(xx * xx + yy * yy * 1.5f) / (n + 0.3f), a = MathF.Atan2(yy, xx);
                            if (d > 0.72f + 0.34f * MathF.Abs(MathF.Cos(a * 2.5f + i))) continue;
                            s.Set((int)hx + xx, (int)hy + yy, d < 0.36f ? h : (xx * toSun.X + yy * toSun.Y) > -0.2f * n ? p : dim);
                        }
                }
            }
        }

        /// <summary>A lantern standing on something: an iron cage with a flame in it and a ring on top.</summary>
        void Lantern(Sheet s, float x, float foot, float k)
        {
            var iron = In(Build.Iron);
            for (int y = 0; y < 14 * k; y++)
            {
                float v = y / (14 * k), half = v < 0.14f ? 3.6f * k : v < 0.70f ? 3 * k : (1 - v) / 0.30f * 3.6f * k;
                for (int q = (int)-half; q <= half; q++)
                {
                    bool glass = v is > 0.16f and < 0.68f && MathF.Abs(q) < half - 0.8f;
                    s.Set((int)x + q, (int)(foot - y), glass ? Tone.Mix(Tone.Rgb(0xFFF6C8), Tone.Rgb(0xFFB040), Math.Clamp(MathF.Abs(q) / half + MathF.Abs(v - 0.36f), 0, 1)) : iron[0.42f - q / half * 0.2f * -sunSide]);
                }
            }
            for (float a = 0; a < MathF.Tau; a += 0.3f) s.Set((int)(x + MathF.Cos(a) * 1.8f * k), (int)(foot - 15 * k + MathF.Sin(a) * 1.8f * k), iron[0.5f]);
        }

        /// <summary>A picnic basket with a cloth over the edge and a loaf looking out.</summary>
        void Basket(Sheet s, float x, float foot, float k)
        {
            var cane = In(new Ramp(0x2E1C0E, 0x6A4422, 0xA87440, 0xD8A864, 0xF6D898));
            var bread = In(new Ramp(0x5A2E12, 0xA8642A, 0xE0A04E, 0xFFDC94));
            var cloth = In(new Ramp(0x5A1A22, 0xB03A3A, 0xE86A58, 0xFFC0A8));
            for (float t = 0; t <= 1; t += 0.02f) { float a = MathF.PI * t; for (int q = 0; q < 1.6f * k; q++) s.Set((int)(x - MathF.Cos(a) * 9 * k), (int)(foot - 9 * k - MathF.Sin(a) * 10 * k) + q, cane[0.6f - t * 0.2f]); }
            for (int y = 0; y < 5 * k; y++) for (int q = (int)(-7 * k); q <= 7 * k; q++) { float u = q / (7 * k), v = y / (5 * k); if (u * u + v * v < 1) s.Set((int)(x + 1 * k + q), (int)(foot - 10 * k - y), bread[0.55f + v * 0.3f - u * 0.15f * -sunSide + (MathF.Sin(u * 9) > 0.7f ? 0.14f : 0)]); }
            for (int y = 0; y < 11 * k; y++)
            {
                float v = y / (11 * k), half = (8.4f + 2 * v) * k;
                for (int q = (int)-half; q <= half; q++)
                {
                    bool weave = ((int)(q / (2 * k) + 40) + (int)(y / (2 * k))) % 2 == 0;
                    float t = 0.46f + (weave ? 0.12f : -0.08f) + q / half * 0.2f * sunSide + (v > 0.84f ? 0.12f : 0);
                    s.Set((int)x + q, (int)(foot - y), cane[t]);
                }
            }
            for (int q = (int)(-3 * k); q < 9 * k; q++) { float hang = (3 + 3 * MathF.Abs(MathF.Sin(q / (3f * k)))) * k; for (int y = 0; y < hang; y++) s.Set((int)x + q, (int)(foot - 11 * k + y), cloth[((int)(q / (1.6f * k) + 20) + (int)(y / (1.6f * k))) % 2 == 0 ? 0.62f : 0.95f]); }
        }


        /// <summary>
        /// The cat, sitting with its back half to us: a frame for every way its head can be turned (left, ahead, right)
        /// and for each place of its tail.
        /// </summary>
        Frames CatFrames()
        {
            float k = 1.12f * U;
            int w = (int)(44 * k), h = (int)(32 * k);
            var fur = In(new Ramp(0x3A1C0E, 0x7A3E18, 0xBC6A26, 0xEC9C40, 0xFFCC7C, 0xFFEEC0));
            var pale = In(new Ramp(0x7A6A5C, 0xC8B49C, 0xF4E6CC, 0xFFFFFF));
            var ink = In(new Ramp(0x1A1014, 0x1A1014))[0];
            var frames = new Color[CatHeads * CatTails][];
            V2 l = toSun;
            Parallel.For(0, frames.Length, Easel.Hands, f =>
            {
                int head = f / CatTails - 1;
                float swing = MathF.Sin(f % CatTails / (float)CatTails * MathF.Tau);
                var s = new Sheet(w, h, 0);
                float x = w * 0.42f, y = h - 2;
                void Blob(float cx, float cy, float rx, float ry, Ramp of, float lift, Func<float, float, float>? mark = null)
                {
                    for (int yy = (int)(y + (cy - ry) * k); yy <= y + (cy + ry) * k; yy++)
                        for (int xx = (int)(x + (cx - rx) * k); xx <= x + (cx + rx) * k; xx++)
                        {
                            float dx = ((xx + 0.5f - x) / k - cx) / rx, dy = ((yy + 0.5f - y) / k - cy) / ry, d = dx * dx + dy * dy;
                            if (d > 1) continue;
                            float t = 0.44f + (dx * l.X + dy * l.Y) * 0.26f + MathF.Sqrt(1 - d) * 0.10f + lift + (N.H(xx, yy / 2, 5) - 0.5f) * 0.08f + (mark?.Invoke((xx + 0.5f - x) / k, (yy + 0.5f - y) / k) ?? 0);
                            s.Set(xx, yy, of[t]);
                        }
                }
                // The tail lies out to the right and curls up at its end, to and fro.
                for (float t = 0; t <= 1; t += 0.02f)
                {
                    float px = 5 + t * 15, py = -2 - MathF.Pow(t, 2.2f) * (9 + 4 * swing) + MathF.Sin(t * 3) * 0.6f, r = 1.9f - 0.5f * t;
                    px += t * t * 3 * swing;
                    Blob(px, py, r, r, t > 0.86f ? pale : fur, MathF.Sin(t * 26) > 0.3f ? -0.13f : 0.02f);
                }
                float Stripes(float px, float py) => MathF.Abs(px) < 6 && MathF.Sin(py * 1.5f + MathF.Abs(px) * 0.5f) > 0.5f && py is < -3.5f and > -15 ? -0.15f : 0;
                Blob(0, -6, 7.2f, 6.4f, fur, 0, Stripes);
                Blob(-0.4f, -11.4f, 5, 6, fur, 0.02f, Stripes);
                Blob(-4.6f, -2, 3, 2, pale, 0);
                // Its head, turned the way it looks: both ears always, a bit of the cheek and the muzzle from the side.
                float hx = -0.6f + head * 1.1f, hy = -19.4f;
                foreach (int side in new[] { -1, 1 })
                    for (int q = 0; q <= 4.6f * k; q++)
                    {
                        float v = q / (4.6f * k), half = (1 - v) * 2 * k, mx = x + (hx + side * 3.1f + side * 0.7f * v) * k;
                        for (int xx = (int)MathF.Round(mx - half); xx <= mx + half; xx++) s.Set(xx, (int)(y + (hy - 3) * k) - q, fur[0.40f + 0.14f * v + side * l.X * 0.1f]);
                    }
                Blob(hx, hy, 5.4f, 4.6f, fur, 0.04f, (px, py) => py < hy - 0.6f && MathF.Abs(MathF.Sin((px - hx) * 1.5f)) > 0.88f ? -0.15f : 0);
                if (head != 0)
                {
                    Blob(hx + head * 4.4f, hy + 1.5f, 2.2f, 1.7f, pale, 0.02f);
                    s.Set((int)(x + (hx + head * 6.2f) * k), (int)(y + (hy + 0.8f) * k), m.Under(Tone.Rgb(0xD07A70)));
                    for (int q = 0; q < MathF.Max(1, 1.4f * k); q++) s.Set((int)(x + (hx + head * 3) * k), (int)(y + (hy - 0.8f) * k) + q, ink);
                    for (float t = 0; t < 1; t += 0.2f) s.Tint((int)(x + (hx + head * (5.4f + t * 4)) * k), (int)(y + (hy + 1.6f + t) * k), Tone.Rgb(0xFFF4DC), 0.6f);
                }
                if (m.Lamps && night) s.Over((_, _, c) => V3.Min(V3.One, c * new V3(1.34f, 1.08f, 0.80f)));
                frames[f] = e.Colour(s);
            });
            return new Frames(_cat.X - w * 0.42f, _cat.Y - h + 2, w, h, frames, 1) { Tag = "cat" };
        }

        // ───────────────────────── The old tree ─────────────────────────

        /// <summary>
        /// A limb of a big old tree along a line: round, lit from one side, its bark in ridges that run along it, with
        /// moss or snow on its upper side.
        /// </summary>
        void Limb(Sheet s, V2[] line, Func<float, float> wide, Ramp bark, float tone, int seed, Ramp? on = null, float cover = 0)
        {
            int n = line.Length;
            var at = new float[n];
            for (int i = 1; i < n; i++) at[i] = at[i - 1] + V2.Distance(line[i], line[i - 1]);
            float len = at[^1], most = Enumerable.Range(0, 20).Max(i => wide(i / 19f));
            int x0 = (int)(line.Min(p => p.X) - most), x1 = (int)(line.Max(p => p.X) + most), y0 = (int)(line.Min(p => p.Y) - most), y1 = (int)(line.Max(p => p.Y) + most);
            s.Each(x0, y0, x1, y1, (x, y) =>
            {
                var p = V(x + 0.5f, y + 0.5f);
                float best = 9, u = 0, v = 0, w = 1;
                V2 nor = default;
                for (int i = 0; i + 1 < n; i++)
                {
                    var d = line[i + 1] - line[i];
                    float l2 = d.LengthSquared();
                    if (l2 < 0.01f) continue;
                    float t = Math.Clamp(V2.Dot(p - line[i], d) / l2, 0, 1), here = (at[i] + (at[i + 1] - at[i]) * t) / len, half = wide(here) / 2;
                    var off = p - (line[i] + d * t);
                    float q = off.Length() / half;
                    if (q >= best) continue;
                    var nn = V2.Normalize(V(-d.Y, d.X));
                    (best, u, w, nor) = (q, here * len, half, nn);
                    v = V2.Dot(off, nn) / half;
                }
                float rag = 1 + (N.V(u / (5 * U), v > 0 ? 1 : 9, seed) - 0.5f) * 0.16f;
                if (best > rag) return null;
                v = Math.Clamp(v / rag, -1, 1);
                float nz = MathF.Sqrt(MathF.Max(0, 1 - v * v)), side = (nor.X * toSun.X + nor.Y * toSun.Y) * v;
                // Ridges of bark, wandering, closer together towards the edges as on anything round.
                float across = MathF.Asin(v) * w / (4.6f * U) + (N.V(u / (16 * U), v * 1.4f, seed + 2) - 0.5f) * 2.2f;
                float ridge = N.R(across, u / (26 * U), seed + 4, 3), crack = N.V(across * 2.1f, u / (7 * U), seed + 6);
                float t0 = tone + side * 0.34f + nz * 0.10f + (ridge - 0.5f) * 0.46f + (crack - 0.5f) * 0.16f - (MathF.Abs(v) > 0.86f ? 0.08f : 0);
                float above = -(nor.Y * v) - 0.30f;
                if (on != null && above > 0 && N.F(u / (11 * U), v * 2, seed + 8, 3) < cover + above * 0.7f) return on[0.50f + side * 0.2f + above * 0.4f + (N.H(x, y, 3) - 0.5f) * 0.14f];
                return bark[t0];
            });
        }

        void Tree()
        {
            var bark = In(new Ramp(0x120C0C, 0x2A1E1A, 0x4C3A2E, 0x786048, 0xA88C6A, 0xDCC49C));
            var moss = winter ? In(Snows) : In(new Ramp(0x1C2A14, 0x3E5424, 0x6E8636, 0xA8B85A));
            Ramp leaf = season switch { Season.Spring => Blossom, Season.Summer => Lush, Season.Fall => Russet, _ => Rime };
            var main = In(leaf);
            var other = In(season switch { Season.Spring => new Ramp(0x1E4024, 0x3E702E, 0x74A440, 0xB4D464, 0xE8F8A8), Season.Summer => Green, Season.Fall => Gold, _ => Rime });

            _bough = Curve(10, V(X(-0.030f), Y(0.33f)), V(X(0.022f), Y(0.190f)), V(X(0.085f), Y(0.118f)), V(X(0.17f), Y(0.105f)), V(X(0.26f), Y(0.118f)), V(X(0.345f), Y(0.098f)), V(X(0.415f), Y(0.105f)), V(X(0.475f), Y(0.075f)));
            float Thick(float t) => BoughThick(t) * U;
            var twigs = new List<(V2 At, float Size, bool Low)>();
            var arms = new List<(V2[] Line, float Wide)>();
            var tr = new Random(5);
            float Q() => (float)tr.NextDouble();
            void Twig(V2 from, float angle, float len, float wide, int deep)
            {
                var line = new List<V2> { from };
                var p = from;
                int parts = 5;
                for (int i = 0; i < parts; i++)
                {
                    angle += (Q() - 0.5f) * 0.5f;
                    p += V(MathF.Cos(angle), MathF.Sin(angle)) * (len / parts);
                    line.Add(p);
                    if (deep < 2 && i > 0 && Q() < 0.62f) Twig(p, angle + (Q() < 0.5f ? -1 : 1) * (0.5f + 0.5f * Q()), len * (0.45f + 0.2f * Q()), wide * 0.55f, deep + 1);
                    if (deep > 0 || i > 1) twigs.Add((p, (9 + 9 * Q()) * U, angle is > 0.1f and < 3));
                }
                arms.Add((Curve(3, line.ToArray()), wide));
            }
            for (int i = 0; i < 17; i++)
            {
                float t = 0.16f + 0.84f * i / 16f;
                bool down = i % 4 == 2 && t > 0.80f;
                Twig(On(_bough, t), down ? 0.7f : -MathF.PI * (0.24f + 0.42f * Q()), (34 + 34 * Q()) * U * (1.15f - 0.45f * t), Thick(t) * 0.42f, 0);
            }
            // The leaves behind the wood, the wood, and the leaves in front of it.
            void Leaves(Sheet s, bool front)
            {
                if (winter) return;
                var spots = twigs.Select(q => (q.At, q.Size)).ToList();
                // The crown in the corner is so thick that there's no seeing through it.
                for (int i = 0; i < 46; i++) spots.Add((V(X(-0.10f + 0.30f * Q()), Y(-0.06f + 0.13f * Q() * (1 - i / 60f))), (15 + 9 * Q()) * U));
                foreach (var (p, size) in spots.OrderByDescending(q => q.At.Y - q.Size))
                {
                    if (front ? Q() < 0.42f : Q() < 0.12f) continue;
                    for (int i = 0; i < 2; i++)
                    {
                        var o = V(Q() - 0.5f, Q() - 0.62f) * size * 1.3f;
                        // Nothing hangs down where the boards are.
                        if (front && F(p.X) is > 0.05f and < 0.40f && p.Y + o.Y > On(_bough, Math.Clamp((F(p.X) + 0.045f) / 0.52f, 0, 1)).Y + 1 * U) o.Y -= 14 * U;
                        var of = Q() < (season == Season.Spring ? 0.20f : 0.34f) ? other : main;
                        Brush.Clump(s, p.X + o.X, p.Y + o.Y, size * (0.62f + 0.4f * Q()), size * (0.42f + 0.26f * Q()), of, toSun, tr, 0.40f, front ? 0.10f : 0.0f, front ? 0.98f : 0.58f, front ? 0.72f : 0.95f, 0.5f);
                    }
                }
            }
            float LeafBend(float x, float y) => 0.35f + 0.65f * N.V(x / (22 * U), y / (16 * U), 71);
            if (!winter) Leaves(New("leaves behind", 0.93f, LeafBend), false);
            var wood = New("tree", 0.95f);
            foreach (var (line, w) in arms.OrderBy(a => a.Wide)) Limb(wood, line, t => MathF.Max(1.5f, w * (1 - 0.7f * t)), bark, 0.42f, 5 + (int)w, moss, winter ? 0.62f : -0.1f);
            Limb(wood, _bough, Thick, bark, 0.44f, 21, moss, winter ? 0.66f : 0.12f);
            var trunk = Curve(8, V(X(-0.052f), Y(1.12f)), V(X(-0.030f), Y(0.86f)), V(X(-0.018f), Y(0.60f)), V(X(-0.026f), Y(0.36f)), V(X(-0.040f), Y(0.14f)), V(X(-0.03f), Y(-0.08f)));
            Limb(wood, trunk, t => (96 - 44 * MathF.Pow(MathF.Min(1, t * 1.6f), 0.6f) + 22 * MathF.Max(0, t - 0.62f)) * U, bark, 0.40f, 77, moss, winter ? 0.30f : 0.05f);
            if (winter)
                for (int i = 0; i < 40; i++)
                {
                    // Icicles along the underside of the bough.
                    float t = 0.14f + 0.84f * Q();
                    var p = On(_bough, t);
                    float len = (3 + 9 * Q()) * U;
                    for (int y = 0; y < len; y++) { int half = y < len * 0.4f ? 1 : 0; for (int q = 0; q <= half; q++) wood.Set((int)p.X + q, (int)(p.Y + Thick(t) * 0.46f) + y, In(new Ramp(0x86A8D0, 0xD4E8F8, 0xFFFFFF))[0.5f + q * 0.4f]); }
                }
            if (!winter) Leaves(New("leaves", 1.0f, LeafBend), true);
            if (rain) return;
            uint[] fall = season switch { Season.Spring => new uint[] { 0xFFE4EA, 0xF8B8C8, 0xFFFFFF }, Season.Summer => new uint[] { 0xC8DC70, 0x8CB048 }, Season.Fall => new uint[] { 0xF09838, 0xD85A28, 0xFCC850, 0xB83A28 }, _ => new uint[] { 0xFFFFFF, 0xE4EEFA } };
            var shades = fall.Select(c => { var v = V3.Clamp(m.Under(Tone.Rgb(c)), V3.Zero, V3.One); return (uint)((int)(v.X * 255) << 16 | (int)(v.Y * 255) << 8 | (int)(v.Z * 255)); }).ToArray();
            e.Stir(winter ? new Falling(e, 130, shades, 24, 9, 9) : new Falling(e, season switch { Season.Summer => 7, Season.Spring => 40, _ => 30 }, shades, season == Season.Fall ? 17 : 11, 20, 10, 2, turning: true));
        }

        /// <summary>Under a roof: a thick old beam right across, on a post at the left with a brace, hewn by hand and dark with age.</summary>
        void Beam()
        {
            var wood = New("tree", 0.95f);
            var timber = In(new Ramp(0x140C0A, 0x2E1D14, 0x503522, 0x7A5636, 0xA67E52, 0xD8B480));
            var iron = In(Build.Iron);
            float mid = Y(0.043f), thick = BeamThick * U;
            _bough = new[] { V(X(-0.2f), mid), V(X(1.2f), mid) };
            float post = X(-0.008f);
            Brush.Beam(wood, V(post, -4), V(post, H + 4), 40 * U, timber, 0.34f, -1, 5);
            Brush.Beam(wood, V(post + 6 * U, Y(0.30f)), V(X(0.088f), mid + 4 * U), 17 * U, timber, 0.36f, -1, 9);
            Brush.Beam(wood, V(-4, mid), V(W + 4, mid), thick, timber, 0.40f, 1, 11);
            // The marks of the axe along it, and cracks that opened as it dried.
            for (int i = 0; i < (int)(W / (9 * U)); i++)
            {
                float x = R() * W, y = mid + (R() - 0.5f) * thick * 0.8f;
                int len = (int)((3 + 7 * R()) * U) + 1;
                bool crack = i % 5 == 0;
                if (crack) len *= 5;
                for (int q = 0; q < len; q++)
                {
                    int px = (int)x + q, py = (int)(y + (crack ? MathF.Sin(q * 0.13f + i) * 1.2f : q * 0.35f));
                    wood.Tint(px, py, timber[0.02f], crack ? 0.7f : 0.45f);
                    wood.Tint(px, py + 1, timber[0.9f], crack ? 0.35f : 0.28f);
                }
            }
            // Iron straps where the beam lies on the post, with their nails.
            foreach (float at in new[] { X(0.034f), X(0.50f), X(0.965f) })
            {
                float w = 9 * U;
                for (int y = (int)(mid - thick / 2); y <= mid + thick / 2; y++)
                    for (int x = (int)(at - w / 2); x <= at + w / 2; x++)
                    {
                        float v = (y - mid) / thick * 2, u = (x - at) / w * 2;
                        wood.Set(x, y, iron[0.50f + v * 0.16f - MathF.Abs(u) * 0.12f + (N.H(x, y, 7) - 0.5f) * 0.12f]);
                    }
                foreach (int k in new[] { -1, 1 })
                    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) wood.Set((int)at + x, (int)(mid + k * thick * 0.30f) + y, iron[0.62f - (x + y) * 0.14f]);
            }
            // Its shade on itself, just under the ceiling.
            wood.Over(0, 0, W, (int)mid, (x, y, was) => was * (0.62f + 0.38f * y / mid));
        }

        // ───────────────────────── Right in front ─────────────────────────

        void Front()
        {
            float Edge(float x)
            {
                float f = F(x);
                return Y(1.012f) - 20 * U * N.Smooth(0.20f, -0.05f, f) - 40 * U * N.Smooth(0.80f, 1.05f, f) + (N.V(x / (20 * U), 8, 3) - 0.5f) * 9 * U;
            }
            var s = New("front", 1.26f, (x, y) => N.Smooth(Edge(x) + 8 * U, Edge(x) - 52 * U, y));
            // It stands in the shade of the tree: darker than the hill behind it.
            var shade = In(Grass()).Through(night ? 0x050A1Cu : dusk ? 0x2A1634u : 0x0C1C1C, winter ? 0.30f : 0.42f);
            Brush.Slope(s, x => Edge(x) + 4 * U, H, shade, (x, y) => winter ? 0.6f : 0.2f, rng, 3, 9, 0.1f);
            if (winter) Brush.Slope(s, Edge, H, shade, (x, y) => 0.72f + (N.F(x / (36 * U), y / (10 * U), 6, 3) - 0.5f) * 0.4f, rng, 5, 12, 0.06f);
            float leaf(float x) => N.Smooth(0.30f, 0.0f, F(x)) + N.Smooth(0.72f, 1.0f, F(x));
            var blades = winter ? In(new Ramp(0x3A2C28, 0x6E5A42, 0xA8906A, 0xE0D0A8)) : shade;
            Brush.Grass(s, x => Edge(x) + 2 * U, H + 10 * U, 24 * U, 42 * U, blades, (x, y) => 0.66f - (y - Edge(x)) / VH * 2.6f, rng, 0.35f, winter ? 0.16f : 0.62f);
            var lt = V(toSun.X, MathF.Min(toSun.Y, -0.3f));
            Ramp Dim(Ramp r) => In(r).Through(night ? 0x0A1230u : 0x201830, dusk || night ? 0.22f : 0.12f);
            var green = Dim(new Ramp(0x10201A, 0x20402A, 0x3E7034, 0x78A840, 0xC8DC70));
            // The season's own flowers in the two corners.
            var spots = Enumerable.Range(0, 17).Select(i => i < 6 ? X(-0.05f + 0.19f * R()) : X(0.80f + 0.26f * R())).OrderBy(x => MathF.Abs(F(x) - 0.5f)).ToArray();
            for (int i = 0; i < spots.Length; i++)
            {
                float x = spots[i], foot = Edge(x) + (12 + 10 * R()) * U, tall = (30 + 34 * leaf(x) * (0.6f + 0.4f * R())) * U;
                switch (season)
                {
                    case Season.Spring: Props.Tulip(s, x, foot, tall, Dim(new[] { new Ramp(0x5A1A34, 0xB03460, 0xF06A90, 0xFFC0CC), new Ramp(0x6A3A0C, 0xC8841C, 0xFFC83C, 0xFFF4A8), new Ramp(0x3E1A56, 0x7A3E9C, 0xB878D0, 0xECC8F4), new Ramp(0x5A1418, 0xB02A28, 0xF0584A, 0xFFB8A0) }[i % 4]), green, lt, rng); break;
                    case Season.Summer: Props.Sunflower(s, x, foot, tall * 1.14f, (10 + 3 * R()) * U, lt, rng, Dim(new Ramp(0x6A2E10, 0xB8641A, 0xF0A428, 0xFFD24A, 0xFFF3A8)), green); break;
                    case Season.Fall:
                        if (i % 2 == 0) Props.Pumpkin(s, x, Edge(x) + (2 + 8 * R()) * U, (15 + 9 * R()) * U, lt, i * 7 + 3, Dim(Props.Gourd), face: m.Lamps && i % 4 == 0);
                        else Brush.Clump(s, x, foot - tall * 0.5f, 13 * U, 16 * U, Dim(i % 4 == 1 ? Red : Gold), lt, rng, 0.45f, 0.05f, 0.95f, 0.7f, 0.6f);
                        break;
                    default:
                        if (i % 3 != 2) Brush.Spruce(s, x, foot + 6 * U, tall * 1.5f, Dim(Firs), lt, i * 13, 0.85f, Dim(Snows), 0.27f);
                        break;
                }
            }
            if (season == Season.Fall && m.Lamps) e.Stir(new Flicker(spots.Where((_, i) => i % 4 == 0).Select(x => (x, Edge(x) + 4 * U, 22 * U)), 0xFF9A30, 0.26f, 0.35f, 5));
            Brush.Sink(s, Y(0.93f), H, night ? 0x040816u : dusk ? 0x1A1028u : 0x0A1616, winter ? 0.25f : 0.5f);
            if (light == Daylight.Day && !rain && season is Season.Spring or Season.Summer) { if (light == Daylight.Day) e.Stir(new Butterflies(e, 6, X(0.36f), Y(0.62f), X(0.98f), Y(0.92f))); }
            if (rain) { e.Stir(new Rain(e, 130, 0.30f, 0xBCCCE0, 400, 13, 0.40f)); e.Stir(new Rain(e, 60, 0.30f, 0xDCE8F4, 560, 20, 0.42f)); }
        }
    }
}

/// <summary>A horse and its covered wagon on a road far below, going one way and, after a while, back again.</summary>
public sealed class Wayfarer : Stir
{
    readonly V2[] _road;
    readonly float _u;
    readonly bool _lamp;
    readonly Color _wood, _dark, _cloth, _shade, _horse, _mane;

    public Wayfarer(V2[] road, float u, bool lamp, Ramp wood, Ramp cloth, Ramp horse)
    {
        (_road, _u, _lamp) = (road, u, lamp);
        static Color C(V3 v) => new(v.X, v.Y, v.Z);
        (_wood, _dark, _cloth, _shade, _horse, _mane) = (C(wood[0.6f]), C(wood[0.2f]), C(cloth[0.9f]), C(cloth[0.5f]), C(horse[0.7f]), C(horse[0.1f]));
    }

    public override void Draw(IStroke g)
    {
        // It's on the road two thirds of the time.
        const float There = 70, Rest = 34;
        float t = (T + 12) % ((There + Rest) * 2);
        bool back = t > There + Rest;
        if (back) t -= There + Rest;
        if (t > There) return;
        float at = back ? 1 - t / There : t / There;
        V2 On(float k) { k = Math.Clamp(k, 0, 1) * (_road.Length - 1); int i = Math.Min((int)k, _road.Length - 2); return V2.Lerp(_road[i], _road[i + 1], k - i); }
        V2 p = On(at), q = On(at + (back ? -0.012f : 0.012f));
        float size = (0.55f + 0.95f * at * at) * _u;
        int way = q.X >= p.X ? 1 : -1;
        float jolt = MathF.Sin(T * 7) > 0.6f ? 1 : 0;
        void Box(float x, float y, float w, float h, Color c) => g.Dab(MathF.Round(p.X + way * x * size - (way < 0 ? w * size : 0)), MathF.Round(p.Y + y * size - (y < -3 ? jolt * 0.5f : 0)), w * size, h * size, c, 1);
        // Wheels, the bed, the round cover, the horse in front.
        Box(-7, -2.6f, 2.6f, 2.6f, _dark); Box(-1, -2.6f, 2.6f, 2.6f, _dark);
        Box(-8, -4.4f, 10, 2, _wood);
        Box(-7.6f, -9, 9, 4.8f, _cloth); Box(-6.4f, -10.2f, 6.6f, 1.4f, _cloth); Box(-7.6f, -5.4f, 9, 1.2f, _shade);
        Box(5, -5.6f, 6, 2.8f, _horse); Box(10, -8.4f, 2, 3.6f, _horse); Box(11, -8.4f, 2.4f, 1.6f, _horse); Box(9.4f, -8.4f, 1, 3, _mane);
        float leg = MathF.Sin(T * 9);
        Box(5.4f + leg * 0.8f, -2.8f, 1, 2.8f, _mane); Box(9.4f - leg * 0.8f, -2.8f, 1, 2.8f, _mane);
        if (_lamp) { g.Light(p.X + way * 3 * size, p.Y - 5 * size, 9 * _u, new Color(255, 176, 80), 0.6f); g.Dab(MathF.Round(p.X + way * 3 * size), MathF.Round(p.Y - 5 * size), 1, 1, new Color(255, 236, 170), 1); }
    }
}

/// <summary>Butterflies tumbling about over the grass, their wings open and shut.</summary>
public sealed class Butterflies : Stir
{
    readonly (float X, float Y, float P, float V, Color A, Color B)[] _d;
    readonly float _u;

    public Butterflies(Easel e, int count, float x0, float y0, float x1, float y1)
    {
        _u = e.U;
        (Color, Color)[] kinds = { (new(255, 214, 84), new(214, 138, 40)), (new(255, 255, 255), new(196, 206, 226)), (new(120, 170, 255), new(62, 92, 190)), (new(255, 138, 74), new(170, 62, 34)) };
        _d = Enumerable.Range(0, count).Select(i => { var k = kinds[i % kinds.Length]; return (x0 + (float)e.Rng.NextDouble() * (x1 - x0), y0 + (float)e.Rng.NextDouble() * (y1 - y0), (float)e.Rng.NextDouble() * 100, 0.7f + 0.6f * (float)e.Rng.NextDouble(), k.Item1, k.Item2); }).ToArray();
    }

    public override void Draw(IStroke g)
    {
        foreach (var d in _d)
        {
            float t = T * 0.16f * d.V;
            float x = d.X + (Wave(t, (int)(d.P * 77)) - 0.5f) * 260 * _u + MathF.Sin(T * 2.3f + d.P) * 4 * _u, y = d.Y + (Wave(t, (int)(d.P * 77) + 3) - 0.5f) * 110 * _u + MathF.Sin(T * 5.1f + d.P) * 3 * _u;
            float open = MathF.Abs(MathF.Sin(T * 9 * d.V + d.P));
            float w = MathF.Max(1, MathF.Round(3 * open * _u)), h = MathF.Max(2, MathF.Round(3 * _u));
            x = MathF.Round(x); y = MathF.Round(y);
            g.Dab(x - w, y - h + 1, w, h, d.A, 1); g.Dab(x + 1, y - h + 1, w, h, d.A, 1);
            g.Dab(x - MathF.Max(1, w - 1), y + 1, MathF.Max(1, w - 1), MathF.Max(1, h - 1), d.B, 1); g.Dab(x + 1, y + 1, MathF.Max(1, w - 1), MathF.Max(1, h - 1), d.B, 1);
            g.Dab(x, y - h + 1, 1, h + 2, new Color(44, 30, 34), 1);
        }
    }
}
