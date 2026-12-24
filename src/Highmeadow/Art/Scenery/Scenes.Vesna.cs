using Highmeadow.Core;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Art.Scenery;

/// <summary>Where Vesna goes: wherever there's music, dancing, lights and water.</summary>
public static partial class Scenery
{
    /// <summary>Two people dancing with each other, small: a wide gown and a coat, their hands together.</summary>
    static void Couple(Sheet s, float x, float foot, float h, uint gown, uint coat, int seed, int way, float tone = 0.5f, uint air = 0x806070, float airK = 0.06f, float swing = 0.4f)
    {
        var a = Tone.Rgb(air);
        Ramp dress = Hue(gown), jacket = Hue(coat), skin = new(0x7C4838, 0xD8A078, 0xFFD8B0);
        var hair = new[] { new Ramp(0x140C10, 0x442818, 0x8C5830), new Ramp(0x1C0E0C, 0x6C2C14, 0xC06028), new Ramp(0x40301C, 0xA88040, 0xF0D088), new Ramp(0x0A0810, 0x241C28, 0x54485C) };
        void Put(float px, float py, V3 c) => s.Set((int)px, (int)py, Tone.Mix(c, a, airK));
        float hx = x + way * h * 0.12f, mx = x - way * h * 0.13f;
        for (int y = 0; y < h; y++)
        {
            float q = y / h;
            // He's in his coat, with his back half to us.
            float mh = (q < 0.46f ? 0.075f : q < 0.62f ? 0.10f : q < 0.82f ? 0.115f : 0.066f) * h;
            if (q < 0.97f) for (int xx = (int)-mh; xx <= mh; xx++) { if (q < 0.42f && MathF.Abs(xx + way) < 0.018f * h) continue; Put(mx + xx, foot - y, q > 0.83f ? (q > 0.89f || xx * way < 0 ? hair[seed % 4][0.5f] : skin[0.6f]) : q < 0.46f ? new Ramp(0x14121C, 0x34303C, 0x6C6470)[tone - 0.06f + xx / mh * 0.2f] : jacket[tone + xx / (mh + 1) * 0.18f * way]); }
        }
        for (int y = 0; y < h * 0.93f; y++)
        {
            float q = y / h, half = (q < 0.56f ? 0.30f - 0.24f * MathF.Pow(q / 0.56f, 0.62f) + 0.012f : q < 0.78f ? 0.062f + (q - 0.56f) * 0.08f : q < 0.81f ? 0.028f : 0.062f) * h, lean = q < 0.56f ? -way * swing * h * 0.12f * MathF.Pow(1 - q / 0.56f, 2) : 0;
            for (int xx = (int)-half; xx <= half; xx++)
            {
                float u = xx / (half + 0.5f), fold = q < 0.56f ? MathF.Sin(u * 7 + seed) * 0.12f * (1 - q) : 0;
                Put(hx + lean + xx, foot - y, q > 0.81f ? (xx * way > 0 || q > 0.89f ? hair[(seed / 4) % 4][0.6f] : skin[0.8f]) : q > 0.76f ? skin[0.7f] : q < 0.03f ? dress[0.92f] : dress[tone + 0.05f + u * 0.18f + fold - (q < 0.56f ? (0.3f - q) * 0.18f : 0)]);
            }
        }
        for (int y = 0; y < h * 0.05f; y++) for (int xx = 0; xx < h * 0.06f; xx++) Put(hx + way * h * 0.05f + xx - h * 0.03f, foot - h * 0.90f - y, hair[(seed / 4) % 4][0.5f]);
        float wide = MathF.Max(1.2f, h * 0.04f);
        V2 hand = V(x + way * h * 0.02f, foot - h * 0.80f) + V(way * h * 0.26f, 0) * (seed % 2 == 0 ? 1 : -1);
        Props.Line(s, V(mx, foot - h * 0.77f), hand, Tone.Mix(jacket[tone + 0.1f], a, airK), 1, wide);
        Props.Line(s, V(hx, foot - h * 0.75f), hand, Tone.Mix(skin[0.7f], a, airK), 1, wide * 0.8f);
    }

    /// <summary>A guitar in somebody's lap, or a fiddle at their chin, on a figure that's been drawn already.</summary>
    static void Guitar(Sheet s, Figure f, float k)
    {
        var wood = new Ramp(0x4C2010, 0xA85820, 0xE8A048, 0xFFD890);
        V2 body = f.At(4, -10), neck = V2.Normalize(f.At(24, -19) - body), side = V(-neck.Y, neck.X);
        for (float t = -9 * k; t < 8 * k; t += 0.45f)
        {
            float q = t / k, half = (q < 1 ? MathF.Sqrt(MathF.Max(0, 49 - (q + 2) * (q + 2))) : MathF.Sqrt(MathF.Max(0, 27 - (q - 3) * (q - 3)))) * 0.86f * k;
            for (float w = -half; w <= half; w += 0.45f) { var p = body + neck * t + side * w; bool hole = (q - 0.6f) * (q - 0.6f) + w * w / (k * k) < 4; s.Set((int)p.X, (int)p.Y, hole ? wood[0.02f] : half - MathF.Abs(w) < 0.9f ? wood[0.16f] : wood[0.62f - w / (half + 1) * 0.2f]); }
        }
        Props.Line(s, body + neck * 6 * k, body + neck * 23 * k, wood[0.14f], 1, MathF.Max(1.4f, 1.7f * k));
        Props.Line(s, body + neck * 22 * k, body + neck * 26 * k, wood[0.34f], 1, MathF.Max(1.6f, 2.8f * k));
        var skin = new Ramp(0x7C4838, 0xE0A880, 0xFFDCB8);
        foreach (var p in new[] { body + neck * 15 * k + side * 1.4f * k, body + side * 1.4f * k }) for (float y = -1.7f * k; y <= 1.7f * k; y++) for (float x = -1.7f * k; x <= 1.7f * k; x++) if (x * x + y * y <= 2.9f * k * k) s.Set((int)(p.X + x), (int)(p.Y + y), skin[0.62f]);
    }

    static void Fiddle(Sheet s, Figure f, float k, int way)
    {
        var wood = new Ramp(0x4C1810, 0xA04418, 0xE07C34, 0xFFC078);
        V2 chin = f.At(4, -36), scroll = f.At(17, -39.5f), dir = V2.Normalize(scroll - chin), side = V(-dir.Y, dir.X);
        for (float t = 0; t < 8.6f * k; t += 0.45f) { float q = t / k, half = (q is > 3.2f and < 5.2f ? 1.5f : 2.5f) * k; for (float w = -half; w <= half; w += 0.45f) { var p = chin + dir * t + side * w; s.Set((int)p.X, (int)p.Y, half - MathF.Abs(w) < 0.8f ? wood[0.2f] : wood[0.66f - w / half * 0.2f]); } }
        Props.Line(s, chin + dir * 7 * k, scroll + dir * 1.5f * k, wood[0.05f], 1, MathF.Max(1.2f, 1.2f * k));
        var at = chin + dir * 6 * k;
        Props.Line(s, at + V(-way * 4 * k, -11 * k), at + V(way * 4 * k, 9 * k), Tone.Rgb(0xF8ECD0), 1, MathF.Max(1, 0.7f * k));
        Props.Line(s, f.At(1, -31), at + V(way * 4 * k, 9 * k), new Ramp(0x7C4838, 0xE0A880)[0.7f], 1, MathF.Max(1.4f, 2.2f * k));
    }

    /// <summary>A ship with tall masts lying at anchor, her sails taken in, lamps in her rigging.</summary>
    static List<(float, float, float)> TallShip(Sheet s, V2 at, float k, Ramp hull, Ramp mast, float tone, int seed)
    {
        var lamps = new List<(float, float, float)>();
        for (int x = (int)(-46 * k); x <= 52 * k; x++)
        {
            float u = x / (49 * k), top = -(9 + 7 * u * u + (x < -28 * k ? 5 : 0)) * k, deep = 3 * k;
            for (int y = (int)top; y < deep; y++) if (x > -46 * k + (y + 9 * k) * 0.3f && x < 52 * k - (y + 14 * k) * 0.9f) s.Set((int)at.X + x, (int)at.Y + y, y < top + 2 * k ? hull[tone + 0.24f] : MathF.Abs(y + 4 * k) < 0.8f * k ? Brass[0.5f] : hull[tone - (y - top) / (24 * k) * 0.2f]);
            if (x < -26 * k && x > -44 * k && (x + 400) % (int)MathF.Max(3, 5 * k) < 2 * k) for (int y = 0; y < 3 * k; y++) s.Set((int)at.X + x, (int)(at.Y + top + 4 * k) + y, Build.Lit);
        }
        Brush.Beam(s, at + V(46 * k, -13 * k), at + V(76 * k, -25 * k), 1.6f * k, mast, tone, 1, 3);
        foreach (var (mx, h) in new[] { (-26f, 62f), (2f, 84f), (28f, 70f) })
        {
            Brush.Beam(s, at + V(mx * k, -8 * k), at + V(mx * k, -h * k), MathF.Max(1.2f, 1.9f * k), mast, tone, 1, 5);
            foreach (float q in new[] { 0.46f, 0.68f, 0.86f })
            {
                float half = (21 - 12 * q) * k;
                for (int x = (int)-half; x <= half; x++) for (int y = 0; y < 2.6f * k * (0.7f + 0.3f * MathF.Cos(x / k * 1.4f)); y++) s.Set((int)(at.X + mx * k) + x, (int)(at.Y - h * q * k) + y, new Ramp(0x3C3854, 0x8C809C, 0xD8CCD0)[tone + 0.1f - y / (5 * k)]);
            }
            foreach (int q in new[] { -1, 1 }) Props.Line(s, at + V((mx + q * 9) * k, -9 * k), at + V(mx * k, -h * 0.9f * k), mast[tone - 0.1f], 0.7f);
            lamps.Add((at.X + mx * k, at.Y - h * k, 5 * k));
            s.Set((int)(at.X + mx * k), (int)(at.Y - h * k), Build.Bright);
        }
        Props.Line(s, at + V(76 * k, -25 * k), at + V(28 * k, -66 * k), mast[tone - 0.1f], 0.7f); Props.Line(s, at + V(28 * k, -68 * k), at + V(2 * k, -82 * k), mast[tone - 0.1f], 0.7f);
        return lamps;
    }

    /// <summary>A crowd of small houses up a hillside, with lamps in their windows.</summary>
    static void Hillside(Sheet s, float x0, float x1, Func<float, float> top, float foot, int count, float size, Ramp[] walls, Ramp roof, float tone, float lit, int seed, List<(float, float, float)>? glow = null)
    {
        foreach (var (x, y, i) in Enumerable.Range(0, count).Select(n => { float hx = MathHelperLerp(x0, x1, N.H(n, 1, seed)), t = top(hx); return (hx, MathHelperLerp(t, foot, MathF.Sqrt(N.H(n, 2, seed))), n); }).Where(p => p.Item2 <= foot).OrderBy(p => p.Item2))
        {
            float k = 0.7f + 0.6f * N.H(i, 3, seed), w = size * k, h = size * (0.8f + 0.5f * N.H(i, 4, seed)) * k;
            var wall = walls[i % walls.Length];
            for (int yy = 0; yy < h + w * 0.42f; yy++)
            {
                float half = yy < h ? w / 2 : (w / 2 + 1) * (1 - (yy - h) / (w * 0.42f));
                for (int xx = (int)-half; xx <= half; xx++) s.Set((int)x + xx, (int)y - yy, yy >= h ? roof[tone + 0.1f - xx / w * 0.2f] : wall[tone + xx / w * 0.24f + yy / h * 0.1f]);
            }
            int pw = Math.Max(1, (int)(size * 0.15f)), ph = Math.Max(1, (int)(size * 0.2f));
            for (int r = 0; r < 2; r++) for (int c = -1; c <= 1; c += 2)
                if (N.H(i * 4 + r * 2 + c, 6, seed) < lit) { for (int yy = 0; yy < ph; yy++) for (int xx = 0; xx < pw; xx++) s.Set((int)(x + c * w * 0.22f) + xx, (int)(y - h * (0.30f + r * 0.38f)) - yy, Tone.Mix(Build.Lit, Build.Bright, N.H(i, r + c + 5, 4) * 0.6f)); if (i % 5 == 0 && r == 0) glow?.Add((x + c * w * 0.22f, y - h * 0.3f, size * 0.9f)); }
        }
    }

    static void HarbourFires(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.60f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz + 8 * U, new Ramp(0x080A28, 0x121848, 0x262C6C, 0x4C4088, 0x885888, 0xC07C80), 5, 0.05f);
        Brush.Stars(sky, hz - 60 * U, 260, rng);
        Brush.Streaks(sky, e.Y(0.10f), e.Y(0.40f), new Ramp(0x24285C, 0x443C70, 0x74507C), 21, 0.36f, 1, 130 * U, 9 * U);
        // The town goes up its hills on both sides of the bay, a lamp in every other window.
        var land = e.Sheet(0.05f);
        float Hill(float x) { float u = x / W; return hz - (96 * N.Smooth(0.44f, 0.02f, u) + 74 * N.Smooth(0.66f, 1.02f, u)) * U - (N.V(x / (50 * U), 2, 5) - 0.5f) * 20 * U; }
        Brush.Slope(land, Hill, hz + 3 * U, new Ramp(0x0C1034, 0x1C2450, 0x343C6C, 0x5C5C84), (x, y) => 0.34f - (y - Hill(x)) / (200 * U), rng, 2, 5, 0.1f);
        var glow = new List<(float, float, float)>();
        var walls = new[] { new Ramp(0x24204C, 0x5C4870, 0xA47C84, 0xE8B890), new Ramp(0x20284C, 0x4C5880, 0x8898A8, 0xD0D0C0), new Ramp(0x2C1C44, 0x74405C, 0xC07870, 0xF0B088) };
        var roof = new Ramp(0x180E2C, 0x44204C, 0x844458, 0xC87864);
        Hillside(land, -10 * U, e.X(0.40f), x => Hill(x) + 10 * U, hz - 1, 120, 12 * U, walls, roof, 0.40f, 0.55f, 3, glow);
        Hillside(land, e.X(0.70f), W + 10 * U, x => Hill(x) + 10 * U, hz - 1, 100, 12 * U, walls, roof, 0.40f, 0.55f, 7, glow);
        // A church above them, and the light at the end of the mole.
        Build.Tower(land, e.X(0.135f), Hill(e.X(0.135f)) + 16 * U, 13 * U, 52 * U, walls[1], 0.34f, 1, 5, true, roof, 0.5f);
        for (int x = (int)e.X(0.56f); x < e.X(0.72f); x++) for (int y = 0; y < 5 * U; y++) land.Set(x, (int)hz - y + 1, walls[1][0.30f + y / (12 * U)]);
        float lx = e.X(0.565f);
        for (int y = 0; y < 40 * U; y++) { float half = (5.4f - y / U * 0.05f) * U; for (int x = (int)-half; x <= half; x++) land.Set((int)lx + x, (int)(hz - 3 * U) - y, y > 33 * U ? Tone.Rgb(0xFFF0B0) : (int)(y / (8 * U)) % 2 == 0 ? new Ramp(0x5C1C34, 0xC04850, 0xFF9C80)[0.44f - x / half * 0.2f] : new Ramp(0x5C5880, 0xC0B4C0, 0xFFF0E0)[0.44f - x / half * 0.2f]); }
        Dome(land, lx, hz - 42 * U, 4.4f * U, 5 * U, roof, V(0, -0.5f), 0.4f);
        glow.Add((lx, hz - 39 * U, 30 * U));
        glow.AddRange(TallShip(land, V(e.X(0.315f), hz + 5 * U), 0.92f * U, new Ramp(0x140C24, 0x3C2440, 0x74485C, 0xB88078), new Ramp(0x140E24, 0x3C2C48, 0x786074), 0.44f, 3));
        glow.AddRange(TallShip(land, V(e.X(0.80f), hz + 8 * U), 1.12f * U, new Ramp(0x0C1830, 0x24405C, 0x54788C, 0xA0B8B0), new Ramp(0x140E24, 0x3C2C48, 0x786074), 0.44f, 5));
        e.Stir(new Flicker(glow, 0xFFC070, 0.14f, 0.2f, 2));
        var sea = e.Sheet(0.06f);
        Brush.Water(sea, new[] { sky, land }, hz + 6 * U, H, new Ramp(0x4C4880, 0x2C3470, 0x182054, 0x0C1038), 5, 1, 0.72f);
        sea.Over(0, (int)hz, W, H, (x, y, was) => N.F(x / ((22 + 80 * (y - hz) / H) * U), y / (2.2f * U), 33, 3) > 0.66f ? was + (Tone.Rgb(0xC0A0D0) - was) * 0.16f : was);
        for (int i = 0; i < 5; i++) SailBoat(sea, V(e.X(0.08f + 0.17f * i + 0.05f * R()), hz + (22 + 9 * R()) * U), (0.5f + 0.2f * R()) * U, new Ramp(0x140C24, 0x4C3050, 0x906878), new Ramp(0x4C4870, 0x9C90A8, 0xE8D8D0), 0.4f);
        e.Stir(new Fireworks(e, 6, e.X(0.16f), e.X(0.88f), e.Y(0.10f), e.Y(0.34f), hz, 74 * U, hz + 6 * U, 0xFF5C6C, 0xFFC04C, 0x6CD8FF, 0xB07CFF, 0x7CF08C, 0xFF8CD0, 0xFFF0C0));
        e.Stir(new Glitter(e, Enumerable.Range(0, 90).Select(_ => (R() * W, hz + 10 * U + R() * 100 * U)), 0xFFD8A0, 0.8f, 1.6f, 4));

        // The quay, with the two of them at its edge, and others who came to see.
        var near = e.Sheet(0.45f);
        var stone = new Ramp(0x0C0C28, 0x24244C, 0x4C4870, 0x8C7C90, 0xE0BCA0);
        float quay = e.Y(0.855f);
        near.Each(0, (int)quay, W, H, (x, y) =>
        {
            float v = (y - quay) / (H - quay), z = 1 / (0.24f + v), row = z * 7, fu = (x - W / 2f) * z / (34 * U) + (MathF.Floor(row) % 2) * 0.5f;
            bool joint = row - MathF.Floor(row) < 0.10f || fu - MathF.Floor(fu) < 0.05f;
            return stone[(v < 0.09f ? 0.66f : 0.36f) + (N.H((int)MathF.Floor(fu), (int)MathF.Floor(row), 3) - 0.5f) * 0.14f - (joint ? 0.14f : 0) + 0.10f * (1 - v)];
        });
        foreach (float x in new[] { 0.20f, 0.72f }) { for (int y = 0; y < 15 * U; y++) { float half = (y > 10 * U ? 8 : 5) * U; for (int xx = (int)-half; xx <= half; xx++) near.Set((int)e.X(x) + xx, (int)(quay + 5 * U) - y, new Ramp(0x0A0A20, 0x282848, 0x68607C, 0xC8A898)[0.40f - xx / half * 0.24f + (y > 13 * U ? 0.2f : 0)]); } }
        for (float t = 0; t < 1; t += 0.002f) for (int q = 0; q < 2.6f * U; q++) near.Set((int)MathHelperLerp(e.X(0.20f), e.X(0.72f), t), (int)(quay - 4 * U + 26 * U * 4 * t * (1 - t) * 0.34f) + q, new Ramp(0x3C2C34, 0x8C6C5C, 0xE0B890)[0.4f + ((int)(t * 260) % 3) * 0.12f]);
        foreach (var (x, s, left) in new[] { (0.09f, 9, false), (0.13f, 14, true), (0.80f, 6, false), (0.845f, 23, true), (0.93f, 12, false) }) new Figure(near, VillagerDb.SeededLook(s, s % 2 == 0, (LifeStage)(1 + s % 2)), e.X(x), quay + (12 + 8 * R()) * U, U * 1.22f, V(0.2f, -0.7f), 0.36f, 0x1C1C50, 0.30f, left).Stand(pack: false);
        Two(e, near, e.X(0.445f), quay + 25 * U, U * 1.55f, V(0.3f, -0.7f), 0.46f, 0x24245C, 0.14f, f => f.Stand(pack: false), f => f.Stand(pack: false), 23);

        var front = e.Sheet(1);
        var iron = new Ramp(0x06061C, 0x1C1C40, 0x443C64, 0x9C7C8C);
        var lamp = Build.LampPost(front, e.X(0.045f), H + 10 * U, 236 * U, 0.24f);
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y, 20 * U), (lamp.X, lamp.Y, 90 * U) }, 0xFFC878, 0.2f, 0.12f, 2));
        e.Stir(new Bunting(e, lamp.X, lamp.Y + 8 * U, W + 20 * U, e.Y(0.10f), 44 * U, 22, 11 * U, 0xD04858, 0xF0C060, 0x4C88C0, 0xE8E0D8));
        foreach (var (x, y, w) in new[] { (0.93f, 0.99f, 62f), (0.985f, 0.90f, 50f) }) { for (int yy = 0; yy < 50 * U; yy++) for (int xx = 0; xx < w * U; xx++) { bool rim = xx < 4 * U || xx > (w - 4) * U || yy < 4 * U || yy > 46 * U; front.Set((int)(e.X(x) - w * U / 2) + xx, (int)e.Y(y) - yy + 14, new Ramp(0x100818, 0x34203C, 0x6C4854, 0xB08070)[(rim ? 0.52f : 0.32f) + ((yy % (int)(10 * U)) < 1.4f * U ? -0.16f : 0)]); } }
        Brush.Sink(front, e.Y(0.93f), H, 0x080820, 0.5f);
    }

    static void BeachFire(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.46f);
        var sun = V(e.X(0.60f), hz + 3 * U);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x101844, 0x2C2C6C, 0x64408C, 0xB8548C, 0xFF8068, 0xFFC070), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.24f), 150, rng);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 110 * U, 0xFFC070, 0.8f);
        Brush.Streaks(sky, e.Y(0.14f), e.Y(0.42f), new Ramp(0x3C2C74, 0x8C4488, 0xF0686C, 0xFFB068), 29, 0.44f, 1, 190 * U, 8 * U);
        Brush.Disc(sky, sun.X, sun.Y, 15 * U, 0xFFF4C0, 0xFFC070, 70 * U, 0.7f);
        var far = e.Sheet(0.03f);
        Brush.Slope(far, x => hz + 4 * U - (54 * N.Smooth(0.34f, 0.04f, x / W) + 34 * N.Smooth(0.82f, 1.02f, x / W)) * U * (0.7f + 0.6f * N.F(x / (60 * U), 1, 5, 4)), hz + 3 * U, new Ramp(0x241C50, 0x4C2C68, 0x8C4478), (x, y) => 0.4f - (y - hz) / (90 * U) * 0.2f, rng, 2, 5, 0.1f);
        var sea = e.Sheet(0.05f);
        float shore = e.Y(0.62f);
        Brush.Water(sea, new[] { sky, far }, hz + 1, H, new Ramp(0xE07C74, 0x8C4C88, 0x443474, 0x1C1C50), 5, 1, 0.62f);
        Road(e, sea, hz, sun, new Ramp(0xC05068, 0xFF9068, 0xFFD890, 0xFFFFE0), 16, 90, 0xFFE8B0);
        // Wet sand, dry sand, and the last wave running up it.
        var beach = e.Sheet(0.2f);
        var sand = new Ramp(0x181444, 0x40285C, 0x7C4468, 0xC0706C, 0xF4B080, 0xFFE4AC);
        float Shore(float x) => shore + (22 * MathF.Sin(x / W * 3.4f + 0.5f) + (N.V(x / (44 * U), 2, 5) - 0.5f) * 10) * U;
        var fire = V(e.X(0.50f), e.Y(0.845f));
        beach.Each(0, (int)(shore - 40 * U), W, H, (x, y) =>
        {
            float t = y - Shore(x);
            if (t < 0) return null;
            if (t < 3 * U) return Tone.Rgb(0xFFE0D0);
            float d = MathF.Sqrt(MathF.Pow((x - fire.X) / (230 * U), 2) + MathF.Pow((y - fire.Y) / (92 * U), 2)), lit = MathF.Pow(MathF.Max(0, 1 - d), 1.4f);
            float dune = N.F(x / (46 * U), y / (9 * U), 7, 4) - 0.5f;
            var c = sand[(t < 17 * U ? 0.42f - t / (120 * U) : 0.30f) + dune * 0.24f + lit * 0.50f + (N.H(x, y, 3) > 0.985f ? 0.1f : 0)];
            return t < 17 * U ? Tone.Mix(c, sky.Get(x, (int)MathF.Max(0, hz - t * 1.2f)), 0.42f * (1 - t / (17 * U))) : c;
        });
        // Boats drawn up, and people dancing in the light.
        var boat = new Ramp(0x140C34, 0x3C2450, 0x844468, 0xE08870);
        foreach (var (x, y, k, way) in new[] { (0.135f, 0.70f, 1.1f, 1), (0.245f, 0.675f, 0.86f, 1) })
            for (int xx = (int)(-44 * k * U); xx <= 44 * k * U; xx++) { float u = xx / (44 * k * U), top = -(8 + 13 * u * u) * k * U, deep = 8 * k * U * MathF.Sqrt(MathF.Max(0, 1 - u * u)); for (int yy = (int)top; yy < deep; yy++) beach.Set((int)e.X(x) + xx, (int)e.Y(y) + yy, boat[yy < top + 2 * U ? 0.86f : 0.50f + u * 0.24f * way - (yy - top) / (28 * k * U) * 0.3f + (MathF.Abs((yy - top) % (5 * U)) < 1 ? -0.1f : 0)]); }
        foreach (var (x, y, g, c, s) in new[] { (0.345f, 0.725f, 0xE05060u, 0x4C5C8Cu, 3), (0.655f, 0.715f, 0xF0C050u, 0x7C3C50u, 6), (0.715f, 0.755f, 0x58B0A8u, 0x54447Cu, 9), (0.275f, 0.775f, 0xF08848u, 0x3C5C5Cu, 12) }) Couple(beach, e.X(x), e.Y(y), 58 * U * (y + 0.18f), g, c, s, s % 2 == 0 ? 1 : -1, 0.46f, 0x602C58, 0.14f, 0.8f);
        // The fire, stones round it, a log to each side.
        var near = e.Sheet(0.4f);
        var bark = new Ramp(0x180C24, 0x4C2838, 0x945048, 0xE8945C, 0xFFD898);
        void Log(float x0, float y0, float x1, float y1, float w, int seed) { Brush.Beam(near, V(x0, y0), V(x1, y1), w, bark, 0.44f, -1, seed); for (int yy = (int)(-w / 2); yy <= w / 2; yy++) for (int xx = (int)(-w * 0.3f); xx <= w * 0.3f; xx++) { float d = xx * xx / (w * w * 0.09f) + yy * yy / (w * w * 0.25f); if (d < 1) near.Set((int)x1 + xx, (int)y1 + yy, bark[d is > 0.3f and < 0.5f ? 0.5f : 0.82f]); } }
        Log(e.X(0.275f), e.Y(0.905f), e.X(0.415f), e.Y(0.895f), 15 * U, 3); Log(e.X(0.725f), e.Y(0.905f), e.X(0.585f), e.Y(0.895f), 15 * U, 5);
        for (int i = 0; i < 11; i++) { float a = i * MathF.Tau / 11; Props.Boulder(near, fire.X + MathF.Cos(a) * 32 * U, fire.Y + (4 + MathF.Sin(a) * 9) * U, 7 * U, 5 * U, new Ramp(0x1C1438, 0x54344C, 0xA8685C, 0xFFC080), V(-MathF.Cos(a), -0.4f), i, 0.40f); }
        foreach (var (a, b) in new[] { (-18f, 10f), (15f, -9f), (-9f, 4f), (10f, -2f) }) Brush.Beam(near, fire + V(a * U, 3 * U), fire + V(b * U, -20 * U), 5 * U, bark, 0.34f, 1, (int)a + 40);
        e.Stir(new Flames(e, fire.X, fire.Y + 2 * U, 38 * U, 66 * U, 7, 0xFF6020, 0xFF9C30, 0xFFD860, 0xFFFFD0));
        e.Stir(new Flicker(new[] { (fire.X, fire.Y - 16 * U, 60 * U), (fire.X, fire.Y - 10 * U, 170 * U) }, 0xFF9040, 0.30f, 0.3f, 7));
        e.Stir(new Sparks(e, fire.X, fire.Y - 30 * U, 16 * U, 34, 13, 0, 0xFFD070, 0xFF9040, 0xFFF0B0));
        e.Stir(new Smoke(e, fire.X, fire.Y - 54 * U, 0x9C7088, 90, 20, 5, 22, 0.14f, 12));
        // Vesna has the guitar.
        float k2 = 1.52f * U;
        new Figure(near, e.Look, e.X(0.352f), e.Y(0.888f), k2, V(0.7f, -0.1f), 0.52f, 0x40205C, 0.10f).Sit(mug: true);
        var player = new Figure(near, e.Friend ?? VillagerDb.SeededLook(31, true, (LifeStage)1), e.X(0.648f), e.Y(0.888f), k2, V(-0.7f, -0.1f), 0.52f, 0x40205C, 0.10f, left: true);
        player.Sit();
        Guitar(near, player, k2);

        var front = e.Sheet(1);
        var dark = new Ramp(0x080824, 0x181C44, 0x342C5C, 0x7C4C70, 0xE08C70);
        PalmTree(front, V(e.X(0.055f), H + 6 * U), 330 * U, 0.16f, dark, dark, V(0.7f, 0.2f), 5, 0.44f); PalmTree(front, V(e.X(0.965f), H + 6 * U), 290 * U, -0.17f, dark, dark, V(-0.7f, 0.2f), 9, 0.46f);
        Lights(e, front, V(e.X(0.09f), e.Y(0.22f)), V(e.X(0.93f), e.Y(0.27f)), 46 * U, 19, 2.6f * U, 0xFFC860, 0xFF8C60, 0xFFE8A0);
        Brush.Slope(front, x => e.Y(0.985f) - 30 * U * N.Smooth(0.20f, 0, x / W) - 28 * U * N.Smooth(0.82f, 1, x / W), H, dark, (_, _) => 0.24f, rng, 3, 8, 0.08f);
        Brush.Sink(front, e.Y(0.94f), H, 0x0C0828, 0.4f);
    }

    static void TheBigWheel(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.66f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x0C1038, 0x1C2058, 0x3C307C, 0x74488C, 0xC06C84), 5, 0.05f);
        Brush.Stars(sky, hz - 70 * U, 240, rng);
        Brush.Glow(sky, e.X(0.60f), hz, 340 * U, 130 * U, 0xFFA068, 0.5f);
        Brush.Streaks(sky, e.Y(0.30f), e.Y(0.60f), new Ramp(0x2C2C68, 0x60407C, 0xB0607C), 21, 0.34f, 1, 150 * U, 7 * U);
        var far = e.Sheet(0.04f);
        Brush.Slope(far, Brush.Ridge(hz - 22 * U, 15 * U, 130 * U, 7), H, new Ramp(0x141440, 0x2C2458, 0x54386C), (_, _) => 0.36f, rng, 3, 7, 0.1f);
        Hillside(far, 0, W, x => hz - 18 * U, hz + 6 * U, 90, 11 * U, new[] { new Ramp(0x1C1848, 0x443460, 0x84587C) }, new Ramp(0x100E34, 0x2C1C4C, 0x5C3860), 0.4f, 0.4f, 5);

        // The wheel on its iron legs.
        var hub = V(e.X(0.665f), e.Y(0.375f));
        float wheel = 118 * U;
        var legs = e.Sheet(0.10f);
        var steel = new Ramp(0x100C30, 0x34284C, 0x6C5078, 0xC08C98);
        var show = e.Sheet(0.11f);
        foreach (int q in new[] { -1, 1 }) { Brush.Beam(legs, hub, V(hub.X + q * 62 * U, hz + 20 * U), 6 * U, steel, 0.5f, q, 3); Brush.Beam(legs, V(hub.X + q * 24 * U, e.Y(0.375f) + (hz + 20 * U - hub.Y) * 0.4f), V(hub.X + q * 24 * U * 0.2f, hz + 20 * U), 2.4f * U, steel, 0.4f, q, 5); }
        Brush.Beam(legs, V(hub.X - 36 * U, hub.Y + (hz + 20 * U - hub.Y) * 0.58f), V(hub.X + 36 * U, hub.Y + (hz + 20 * U - hub.Y) * 0.58f), 3 * U, steel, 0.5f, 1, 7);
        e.Stir(new BigWheel(e, hub.X, hub.Y, wheel, 14, 0.11f, new uint[] { 0xFFD060, 0xFF6C7C, 0x70D8F0, 0xC090FF }, new uint[] { 0xD84458, 0x3C8CC8, 0xE8A838, 0x58A868, 0x9C5CC0 }));

        // Tents with stripes, and stalls under them.
        var ground = new Ramp(0x181438, 0x3C2448, 0x744458, 0xB87860, 0xF8C080);
        show.Each(0, (int)(hz + 8 * U), W, H, (x, y) => { float v = (y - hz) / (H - hz); return ground[0.40f + (N.F(x / (30 * U), y / (6 * U), 5, 4) - 0.5f) * 0.3f + 0.12f * (1 - v) + 0.2f * MathF.Exp(-MathF.Pow((x - e.X(0.5f)) / (190 * U), 2)) * (1 - v)]; });
        var bulbs = new List<(float, float, float)>();
        void Tent(Sheet s, float x, float foot, float w, float h, uint a, uint b, int seed, bool open = true)
        {
            Ramp ca = Hue(a), cb = Hue(b);
            float wall = h * 0.50f;
            for (int yy = 0; yy < h; yy++)
            {
                float t = (yy - wall) / (h - wall), half = yy < wall ? w / 2 * 0.94f : w / 2 * MathF.Pow(1 - t, 1.5f) + 1;
                for (int xx = (int)-half; xx <= half; xx++)
                {
                    float u = MathF.Asin(Math.Clamp(xx / (half + 0.5f), -1, 1)) / MathF.PI + 0.5f;
                    bool stripe = (int)(u * 9) % 2 == 0;
                    bool inside = open && yy < wall * 0.92f && MathF.Abs(xx) < w * 0.33f;
                    if (inside) { s.Set((int)x + xx, (int)foot - yy, yy < wall * 0.36f ? new Ramp(0x54281C, 0xA8643C, 0xF0B070)[0.5f + (yy > wall * 0.32f ? 0.3f : 0) - ((int)(xx / (7 * U)) % 2 == 0 ? 0.08f : 0)] : Tone.Mix(Tone.Rgb(0xFFC060), Tone.Rgb(0xFFF0B0), 1 - MathF.Abs(xx) / (w * 0.4f)) * (0.72f + 0.28f * yy / wall)); continue; }
                    s.Set((int)x + xx, (int)foot - yy, (stripe ? ca : cb)[0.50f - xx / (w / 2) * 0.16f + (yy < wall ? -0.10f : 0.06f)]);
                }
            }
            for (int xx = (int)(-w * 0.5f); xx <= w * 0.5f; xx++) { float scallop = 5 * U * MathF.Abs(MathF.Sin(xx / w * 9 * MathF.PI)); for (int yy = 0; yy < scallop + 2 * U; yy++) s.Set((int)x + xx, (int)(foot - wall) + yy, ((int)((xx / w + 0.5f) * 9) % 2 == 0 ? ca : cb)[0.72f]); }
            if (open) for (int i = 0; i < 9; i++) { float gx = x + (N.H(i, 1, seed) - 0.5f) * w * 0.54f, gy = foot - wall * (0.52f + 0.28f * N.H(i, 2, seed)); for (int yy = (int)(-3 * U); yy <= 3 * U; yy++) for (int xx = (int)(-2.4f * U); xx <= 2.4f * U; xx++) if (xx * xx / 5.8f + yy * yy / 9f <= U * U) s.Set((int)gx + xx, (int)gy + yy, Hue(new[] { 0xE04858u, 0x4890D0u, 0xF0C040u, 0x60B870u, 0xC070C8u }[i % 5])[0.62f - yy / (9 * U)]); }
            for (int yy = 0; yy < 11 * U; yy++) s.Set((int)x, (int)(foot - h) - yy, steel[0.5f]);
            for (int yy = 0; yy < 6 * U; yy++) for (int xx = 0; xx < 10 * U - yy * 0.8f; xx++) s.Set((int)x + xx, (int)(foot - h - 11 * U) + yy, ca[0.7f]);
            bulbs.Add((x, foot - wall * 0.6f, w * 0.62f));
        }
        Tent(show, e.X(0.93f), hz + 26 * U, 120 * U, 112 * U, 0x4C88C0, 0xF4E8D0, 3); Tent(show, e.X(0.49f), hz + 22 * U, 78 * U, 74 * U, 0x58A078, 0xF8ECC8, 4); Tent(show, e.X(0.80f), hz + 30 * U, 84 * U, 76 * U, 0xE09838, 0xF8F0D8, 5);

        // The carousel.
        var ca0 = V(e.X(0.215f), hz + 52 * U);
        float cw = 196 * U;
        var gold = Brass;
        for (int yy = 0; yy < 78 * U; yy++) for (int xx = (int)(-cw * 0.44f); xx < cw * 0.44f; xx++) { float u = xx / (cw * 0.44f), c = MathF.Cos(u * 1.4f); show.Set((int)ca0.X + xx, (int)(ca0.Y - 7 * U) - yy, MathF.Abs(u) < 0.34f ? (MathF.Abs((u / 0.34f * 3 + 9) % 1 - 0.5f) < 0.34f ? new Ramp(0xB06838, 0xFFC868, 0xFFF4C8)[0.44f + 0.4f * MathF.Sin(yy / (78 * U) * 3)] : gold[0.7f]) : Tone.Rgb(0x5C2C50) * (0.5f + c * 0.7f)); }
        var horses = new[] { Hue(0xF0E8E0), Hue(0xB87848), Hue(0xE8C8D8), Hue(0x7C7090), Hue(0xF0D8A0) };
        void Horse(Sheet s, V2 at, float k, Ramp c, uint saddle, int way)
        {
            void P(float t, params (float X, float Y)[] pts) => Build.Poly(s, (x, y) => c[t - (y - at.Y) / (60 * k)], pts.Select(p => at + V(p.X * way * k, p.Y * k)).ToArray());
            P(0.40f, (-11, -3), (-17, 6), (-13, 9), (-6, 1)); P(0.40f, (8, -3), (16, 3), (19, 10), (15, 10), (11, 4), (4, 0));
            P(0.60f, (-13, -10), (-9, -14), (8, -14), (12, -10), (10, -1), (-10, -1)); P(0.62f, (6, -13), (12, -26), (17, -28), (25, -21), (24, -18), (17, -19), (14, -6)); P(0.55f, (-13, -11), (-19, -12), (-22, -2), (-18, -4), (-12, -6));
            Build.Poly(s, (_, _) => Hue(saddle)[0.6f], new[] { (-5f, -15f), (5f, -15f), (6f, -6f), (-6f, -6f) }.Select(p => at + V(p.Item1 * way * k, p.Item2 * k)).ToArray());
            Build.Poly(s, (_, _) => gold[0.7f], new[] { (7f, -15f), (11f, -28f), (16f, -30f), (12f, -20f), (10f, -12f) }.Select(p => at + V(p.Item1 * way * k, p.Item2 * k)).ToArray());
            var eye = at + V(18 * way * k, -23 * k); s.Set((int)eye.X, (int)eye.Y, Tone.Rgb(0x1C1020));
        }
        for (int i = 0; i < 6; i++)
        {
            float u = (i - 2.5f) / 2.5f, x = ca0.X + MathF.Sin(u * 1.36f) * cw * 0.42f, down = MathF.Cos(u * 1.36f) * 8 * U, y = ca0.Y - 26 * U + down + MathF.Sin(i * 2.1f) * 8 * U;
            for (int yy = (int)(ca0.Y - 84 * U); yy < ca0.Y - 6 * U + down; yy++) for (int q = 0; q < 2.4f * U; q++) show.Set((int)x + q, yy, gold[0.62f + ((yy + q * 2) / 3 % 3 == 0 ? 0.2f : 0)]);
            Horse(show, V(x, y), (1.0f + 0.26f * MathF.Cos(u * 1.36f)) * U, horses[i % 5], new[] { 0xD04050u, 0x3C80C0u, 0x50A070u, 0xD0903Cu, 0x9858B0u }[i % 5], 1);
        }
        for (int yy = 0; yy < 9 * U; yy++) for (int xx = (int)(-cw / 2); xx <= cw / 2; xx++) { float dip = 7 * U * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(xx / (cw / 2), 2))); show.Set((int)ca0.X + xx, (int)(ca0.Y - 9 * U + dip) + yy, yy < 2 * U ? gold[0.8f] : Hue((int)((xx + cw) / (12 * U)) % 2 == 0 ? 0xC84858u : 0xF0E0C0)[0.48f]); }
        for (int yy = 0; yy < 66 * U; yy++)
        {
            float t = yy / (66 * U), half = yy < 13 * U ? cw / 2 : cw / 2 * MathF.Pow(1 - (yy - 13 * U) / (53 * U), 1.3f) + 2 * U;
            for (int xx = (int)-half; xx <= half; xx++) { float u = MathF.Asin(Math.Clamp(xx / (half + 0.5f), -1, 1)) / MathF.PI + 0.5f, dip = 6 * U * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(xx / (half + 1), 2))); bool st = (int)(u * 14) % 2 == 0; show.Set((int)ca0.X + xx, (int)(ca0.Y - 84 * U + dip * (1 - t)) - yy, yy < 13 * U ? (yy < 2 * U || yy > 11 * U ? gold[0.74f] : (st ? Hue(0x3C70B0) : Hue(0xF4E4C0))[0.56f - xx / cw * 0.2f]) : (st ? Hue(0xC83C50) : Hue(0xF8ECD0))[0.58f - xx / cw * 0.3f - t * 0.1f]); }
        }
        for (int i = 0; i < 17; i++) { float u = (i - 8) / 8f, x = ca0.X + MathF.Sin(u * 1.5f) * cw / 2, y = ca0.Y - 78 * U + 7 * U * MathF.Cos(u * 1.5f) - 11 * U; for (int yy = -1; yy < 2 * U; yy++) for (int xx = -1; xx < 2 * U; xx++) show.Set((int)x + xx, (int)y + yy, Tone.Rgb(0xFFF4C0)); bulbs.Add((x, y, 8 * U)); }
        Dome(show, ca0.X, ca0.Y - 148 * U, 5 * U, 8 * U, gold, V(-0.4f, -0.5f), 0.6f);
        bulbs.Add((ca0.X, ca0.Y - 44 * U, 120 * U));
        e.Stir(new Flicker(bulbs, 0xFFB860, 0.16f, 0.16f, 3));
        Crowd(show, e.X(0.33f), W, x => hz + (22 + 24 * N.H((int)x, 3, 9)) * U, 27 * U, 30, 5, 0.42f, 0x5C3C68, 0.18f);

        var near = e.Sheet(0.45f);
        Two(e, near, e.X(0.49f), e.Y(0.935f), U * 1.55f, V(0.1f, -0.6f), 0.54f, 0x3C2458, 0.08f, f => f.Side(carry: true, what: 0xF090B8), f => f.Side(wave: true), 34);
        // His prize: sugar on a stick; and hers, a bear as big as a child.
        var bear = new Ramp(0x4C2418, 0xA8643C, 0xE8A868, 0xFFE0A8);
        void Ball(float x, float y, float rx, float ry, Ramp c, float t) { for (int yy = (int)(-ry); yy <= ry; yy++) for (int xx = (int)-rx; xx <= rx; xx++) if (xx * xx / (rx * rx) + yy * yy / (ry * ry) < 1) near.Set((int)x + xx, (int)y + yy, c[t - xx / rx * 0.1f - yy / ry * 0.2f]); }
        float bx = e.X(0.615f), by = e.Y(0.935f);
        foreach (int q in new[] { -1, 1 }) { Ball(bx + q * 8 * U, by - 42 * U, 5 * U, 5 * U, bear, 0.5f); Ball(bx + q * 11 * U, by - 4 * U, 7 * U, 6 * U, bear, 0.5f); Ball(bx + q * 13 * U, by - 18 * U, 5 * U, 7 * U, bear, 0.46f); }
        Ball(bx, by - 13 * U, 13 * U, 14 * U, bear, 0.5f); Ball(bx, by - 32 * U, 12 * U, 11 * U, bear, 0.58f); Ball(bx, by - 28 * U, 5 * U, 4 * U, bear, 0.84f); Ball(bx, by - 30 * U, 1.8f * U, 1.4f * U, new Ramp(0x1C1020, 0x3C2430), 0.4f);
        foreach (int q in new[] { -1, 1 }) Ball(bx + q * 5 * U, by - 35 * U, 1.3f * U, 1.5f * U, new Ramp(0x1C1020, 0x3C2430), 0.3f);
        Ball(bx, by - 22 * U, 8 * U, 2.6f * U, Hue(0xD04058), 0.6f);

        var front = e.Sheet(1);
        var inkR = new Ramp(0x0C0A28, 0x241C44, 0x54385C, 0xB07870);
        foreach (float x in new[] { 0.02f, 0.985f }) Brush.Beam(front, V(e.X(x), H), V(e.X(x), e.Y(0.08f)), 7 * U, inkR, 0.4f, x < 0.5f ? 1 : -1, 5);
        Lights(e, front, V(e.X(0.02f), e.Y(0.11f)), V(e.X(0.985f), e.Y(0.11f)), 34 * U, 21, 3 * U, 0xFFD060, 0xFF7080, 0x78D0F0, 0xA8E080);
        for (int xx = 0; xx < 150 * U; xx++) for (int yy = 0; yy < 34 * U; yy++) { bool rim = yy < 3 * U; front.Set(W - 1 - xx, H - 1 - yy + (int)(MathF.Pow(xx / (150 * U), 8) * 34 * U), rim || yy > 31 * U ? gold[0.42f] : Hue(((xx + yy) / (int)(14 * U)) % 2 == 0 ? 0x7C2C48u : 0xB09890)[0.30f]); }
        Brush.Sink(front, e.Y(0.92f), H, 0x0C0828, 0.4f);
    }

    static void Theatre(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        var red = new Ramp(0x1C0410, 0x5C0C1C, 0xA81C2C, 0xE84C44, 0xFFA080);
        var cream = new Ramp(0x2C1818, 0x7C5440, 0xCCA06C, 0xF8DCA0, 0xFFF8DC);
        const float g = -4.0f, side = 8.4f, end = 18;
        // What's on the stage: a wood by a lake, all of it painted on canvas, and a moon on a string.
        var stage = e.Sheet(0.12f);
        var sp = new Space(e, e.X(0.515f), e.Y(0.44f), 372 * U) { Sky = 0.10f, Up = 0.08f, Corners = 0.16f, CornerReach = 1.4f, Air = 0x5C2430, Far = 60 };
        V2 a0 = sp.At(-5.2f, -2.5f, end + 6), a1 = sp.At(5.2f, 5.0f, end + 6), floor = sp.At(0, -2.5f, end);
        int sx0 = (int)sp.At(-5.4f, 0, end).X, sx1 = (int)sp.At(5.4f, 0, end).X, sy0 = (int)sp.At(0, 5.2f, end).Y, sy1 = (int)floor.Y + 4;
        float line = a0.Y;
        var night = new Ramp(0x102058, 0x204890, 0x4C88C0, 0xA0D0E0);
        stage.Each(sx0, sy0, sx1, sy1, (x, y) => y > line ? new Ramp(0x2C2C50, 0x6C6888, 0xB8B0B8, 0xF0E8D8)[0.62f - (y - line) / (sy1 - line) * 0.16f + ((x + 4000) % (int)(9 * U) < 1 ? -0.06f : 0)] : night[0.24f + (y - sy0) / (line - sy0) * 0.56f + (N.F(x / (40 * U), y / (10 * U), 5, 3) - 0.5f) * 0.2f]);
        Brush.Disc(stage, e.X(0.525f), sy0 + (line - sy0) * 0.56f, 17 * U, 0xFFF8E0, 0xC0E0F0, 56 * U, 0.6f);
        for (int y = (int)(line - 15 * U); y < line; y++) for (int x = sx0; x < sx1; x++) if (N.V(x / (14 * U), y / (1.6f * U), 5) > 0.5f) stage.Set(x, y, night[0.86f - MathF.Abs(x - e.X(0.525f)) / (190 * U)]);
        for (int depth = 0; depth < 3; depth++)
            foreach (int q in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                {
                    float tx = e.X(0.515f) + q * ((60 + depth * 17) + i * 19 + 8 * N.H(i, depth, 3)) * U, foot = line + depth * 5 * U;
                    var flat = new Ramp(0x0C2440, 0x18444C, 0x3C7C60, 0x8CC88C).Through(0x3C70A0, 0.5f - depth * 0.2f);
                    for (int yy = 0; yy < line - sy0; yy++) for (int xx = -1; xx <= 2 * U; xx++) stage.Set((int)tx + xx, (int)foot - yy, new Ramp(0x181830, 0x3C3848, 0x7C6860)[0.5f - xx * 0.1f]);
                    for (int c = 0; c < 6; c++) { float cx = tx + (N.H(c, i, 7) - 0.5f) * 34 * U, cy = foot - (40 + 66 * N.H(c, i, 8)) * U, r = (10 + 8 * N.H(c, i, 9)) * U; for (int yy = (int)-r; yy <= r; yy++) for (int xx = (int)(-r * 1.4f); xx <= r * 1.4f; xx++) if (xx * xx / (r * r * 1.96f) + yy * yy / (r * r) < 0.8f + 0.3f * N.H((int)(xx / (3 * U)) + 50, (int)(yy / (3 * U)) + 50, c)) stage.Set((int)cx + xx, (int)cy + yy, flat[0.5f - yy / r * 0.24f]); }
                }
        // Dancers in white, and one couple in front of them.
        void Dancer(float x, float foot, float h, int way, Ramp c)
        {
            var skin = new Ramp(0x9C6858, 0xF0C0A0, 0xFFE4D0);
            Props.Line(stage, V(x, foot), V(x, foot - h * 0.5f), skin[0.6f], 1, MathF.Max(1, h * 0.05f)); Props.Line(stage, V(x, foot - h * 0.46f), V(x - way * h * 0.34f, foot - h * 0.40f), skin[0.7f], 1, MathF.Max(1, h * 0.05f));
            for (int yy = 0; yy < h * 0.12f; yy++) { float half = h * (0.29f - yy / (h * 0.12f) * 0.2f); for (int xx = (int)-half; xx <= half; xx++) stage.Set((int)x + xx, (int)(foot - h * 0.46f) - yy, c[0.62f + yy / (h * 0.3f) + ((xx & 1) == 0 ? 0.1f : 0)]); }
            for (int yy = 0; yy < h * 0.2f; yy++) for (int xx = (int)(-h * 0.05f); xx <= h * 0.05f; xx++) stage.Set((int)x + xx, (int)(foot - h * 0.57f) - yy, c[0.7f]);
            foreach (int q in new[] { -1, 1 }) { Props.Line(stage, V(x, foot - h * 0.74f), V(x + q * h * 0.17f, foot - h * 0.90f), skin[0.7f], 1, MathF.Max(1, h * 0.035f)); Props.Line(stage, V(x + q * h * 0.17f, foot - h * 0.90f), V(x + q * h * 0.05f, foot - h * 1.06f), skin[0.7f], 1, MathF.Max(1, h * 0.035f)); }
            for (int yy = 0; yy < h * 0.11f; yy++) for (int xx = (int)(-h * 0.045f); xx <= h * 0.045f; xx++) stage.Set((int)x + xx, (int)(foot - h * 0.79f) - yy, yy > h * 0.07f ? Tone.Rgb(0x40241C) : skin[0.8f]);
        }
        var tutu = new Ramp(0x8CA0C8, 0xD0E0F0, 0xFFFFFF);
        for (int i = 0; i < 8; i++) { float u = (i - 3.5f) / 3.5f; Dancer(e.X(0.515f) + u * 74 * U, line + (6 + 4 * (1 - u * u)) * U, 33 * U, u < 0 ? -1 : 1, tutu); }
        Dancer(e.X(0.50f), line + 21 * U, 44 * U, -1, new Ramp(0xB0405C, 0xF08C94, 0xFFE0DC));
        Person(e, sp, stage, 0.55f, -2.5f, end + 1.2f, VillagerDb.SeededLook(41, false, (LifeStage)1), V(0, -0.7f), 0.6f, true, 0x4C70A0, 0.04f, f => f.Side(wave: true));
        e.Stir(new Motes(e, 26, sx0, sy0, sx1, line, (_, _) => 0.7f, 0xE8F4FF));

        // The house: tiers of boxes in red, cream and gold round it.
        var hall = e.Sheet(0.3f);
        const float tier = 2.35f;
        Mat? Tier(Spot s, float u)
        {
            float y = s.P.Y - g - 0.7f, v = y - MathF.Floor(y / tier) * tier, w = u - MathF.Floor(u / 1.9f) * 1.9f, orn = N.H((int)MathF.Floor(u * 5), (int)MathF.Floor(y * 5), 3);
            if (y < 0) return new Mat(red, 0.02f);
            if (y > tier * 3.7f) return new Mat(cream, 0.06f + (MathF.Abs(MathF.Sin(u * 3.3f)) > 0.94f ? 0.2f : 0));
            if (v < 0.09f || v is > 0.80f and < 0.92f) return new Mat(Brass, 0.26f);
            if (v < 0.80f) { float m = w - 0.95f, n = v - 0.44f; return m * m * 0.5f + n * n < 0.045f || MathF.Abs(MathF.Abs(m) - 0.62f) < 0.06f || orn > 0.86f ? new Mat(Brass, 0.22f) : new Mat(cream, 0.12f); }
            if (w is < 0.13f or > 1.77f) return new Mat(Brass, 0.16f + (w is < 0.05f or > 1.85f ? -0.2f : 0));
            // Into the box: dark red, a little lamp at the back, somebody's head.
            float dx = MathF.Abs(w - 0.95f), top = v - 0.92f;
            if (top > 1.02f + 0.26f * MathF.Cos(dx * 1.7f)) return new Mat(red, 0.16f + 0.08f * MathF.Sin(w * 24));
            if (dx > 0.62f - top * 0.08f) return new Mat(red, 0.10f + 0.10f * MathF.Sin(w * 34));
            int id = (int)MathF.Floor(u / 1.9f) * 7 + (int)MathF.Floor(y / tier);
            foreach (float at in new[] { 0.66f, 1.2f }) if (N.H(id, (int)(at * 10), 5) < 0.75f) { float hx = w - at, hy = top - 0.42f; if (hx * hx + hy * hy < 0.022f) return new Mat(new Ramp(0x1C0C10, 0x4C2C20, 0xA87850), -0.02f); if (hy < -0.1f && MathF.Abs(hx) < 0.22f) return new Mat(Hue(new[] { 0x3C3048u, 0x7C4C5Cu, 0x4C5C78u, 0xB09070u }[id & 3]), -0.06f); }
            return new Mat(red, 0.02f + 0.24f * MathF.Exp(-(dx * dx * 6 + (top - 0.9f) * (top - 0.9f) * 6)), 0.25f);
        }
        foreach (int q in new[] { -1, 1 }) { int way = q; sp.Pane(new(q * side, g, 1.4f), new(0, 0, end - 1.4f), new(0, 11.2f, 0), s => Tier(s, s.P.Z + (way > 0 ? 0.4f : 0))); }
        sp.Pane(new(-side, g, 1.4f), new(side * 2, 0, 0), new(0, 0, end - 1.4f), Stuff.Plain(red, -0.06f));
        // The arch over the stage, and its curtain.
        sp.Pane(new(-side, g, end), new(side * 2, 0, 0), new(0, 11.2f, 0), s =>
        {
            float x = MathF.Abs(s.P.X), y = s.P.Y + 2.5f, arch = 6.5f + 0.9f * MathF.Sqrt(MathF.Max(0, 1 - x * x / 30));
            if (y < 0) return y < -0.9f ? new Mat(new Ramp(0x1C0C10, 0x3C1C1C), 0) : y > -0.14f ? new Mat(Brass, 0.4f) : new Mat(cream, (int)(s.P.X * 2.2f + 40) % 2 == 0 ? 0.10f : -0.02f);
            if (x < 5.3f && y < arch)
            {
                float fold = MathF.Sin(s.P.X * 9 + MathF.Sin(s.P.Y) * 0.4f), hang = 5.4f - 0.55f * MathF.Abs(MathF.Sin(s.P.X * 0.92f));
                if (y > hang) return new Mat(y < hang + 0.16f ? Brass : red, 0.22f + fold * 0.10f + (y < hang + 0.16f ? 0.14f : 0));
                float gather = 3.75f + 0.95f * MathF.Pow(MathF.Abs(y - 2.1f) / 3.4f, 1.4f) * (y > 2.1f ? -1.5f : 0.5f);
                if (x > gather) return new Mat(x < gather + 0.10f || MathF.Abs(y - 2.1f) < 0.16f ? Brass : red, 0.20f + fold * 0.15f);
                return null;
            }
            float band = x > 5.3f && y < 6.5f ? x - 5.3f : MathF.Max(x - 5.3f, y - arch);
            if (band < 0.22f) return new Mat(Brass, 0.36f);
            if (band < 0.95f) return new Mat(((int)MathF.Floor((x + y) * 3) & 1) == 0 && band is > 0.4f and < 0.76f ? Brass : cream, 0.20f);
            if (band < 1.1f) return new Mat(Brass, 0.30f);
            return Tier(s, s.P.X + 30);
        });
        // A painted sky for a ceiling.
        sp.Pane(new(-side, 7.2f, 1.4f), new(side * 2, 0, 0), new(0, 0, end - 1.4f), s => { float x = s.P.X, z = s.P.Z - 10.5f, r = MathF.Sqrt(x * x + z * z), a = MathF.Atan2(z, x); return r < 0.7f || MathF.Abs(r - 5.6f) < 0.18f || MathF.Abs(r - 6.4f) < 0.07f || r > 5.6f && MathF.Abs(MathF.Sin(a * 9)) < 0.08f ? new Mat(Brass, 0.24f) : r < 5.6f ? new Mat(new Ramp(0x2C4C7C, 0x6C94B4, 0xC8D8D0, 0xFFF0D8), 0.10f + (N.F(x * 0.7f, z * 0.7f, 5, 4) - 0.5f) * 0.9f) : new Mat(cream, 0.08f); });
        sp.Lamp(0, 4.2f, 9.5f, 15, 0.62f, 0xFFD890, false); sp.Lamp(0, -1.2f, end - 0.8f, 7, 0.44f, 0xC8D8F0, false); sp.Lamp(-6.6f, 0.4f, 6, 6, 0.30f, 0xFFB860, false); sp.Lamp(6.6f, 0.4f, 6, 6, 0.30f, 0xFFB860, false);
        sp.Paint(hall);
        // Little lamps between the boxes, the orchestra, and rows and rows of heads.
        var lamps = new List<(float, float, float)>();
        foreach (int q in new[] { -1, 1 }) for (float z = 3.8f; z < end; z += 1.9f) for (int t = 1; t < 4; t++) { var p = sp.At(q * (side - 0.1f), g + 0.7f + tier * t + 1.05f, z + (q > 0 ? -0.4f : 0)); float r = MathF.Max(1.2f, sp.Scale(z) * 0.07f); if (p.X < -20 || p.X > W + 20) continue; for (int yy = (int)-r; yy <= r; yy++) for (int xx = (int)-r; xx <= r; xx++) if (xx * xx + yy * yy <= r * r) hall.Set((int)p.X + xx, (int)p.Y + yy, Tone.Rgb(0xFFF4C8)); lamps.Add((p.X, p.Y, r * 6)); }
        for (float z = 15.6f; z > 4.4f; z -= 0.95f)
        {
            float q = sp.Scale(z);
            for (float x = -6.6f; x <= 6.6f; x += 0.66f)
            {
                if (MathF.Abs(x) < 0.4f && z < 15 || N.H((int)(x * 10) + 99, (int)(z * 10), 3) < 0.12f) continue;
                var p = sp.At(x + (N.H((int)(x * 10) + 99, (int)(z * 10), 4) - 0.5f) * 0.14f, g + 1.18f + (z < 15 ? 0 : -0.1f), z);
                var coat = Hue(new[] { 0x34283Cu, 0x5C2C40u, 0x2C3C54u, 0x7C5C50u, 0x40483Cu }[(int)(N.H((int)(x * 10) + 99, (int)(z * 10), 5) * 5) % 5]);
                var hair = new[] { new Ramp(0x100810, 0x30201C, 0x7C5438), new Ramp(0x1C1010, 0x5C2C18, 0xB87040), new Ramp(0x2C2820, 0x847050, 0xE0C890), new Ramp(0x24222C, 0x6C6870, 0xC8C4C0) }[(int)(N.H((int)(x * 10) + 99, (int)(z * 10), 6) * 4) % 4];
                for (int yy = (int)(-q * 0.15f); yy < q * 0.46f; yy++) for (int xx = (int)(-q * 0.25f); xx <= q * 0.25f; xx++) { float hx = xx / q, hy = yy / q; if (hx * hx / 0.0115f + hy * hy / 0.0190f < 1) hall.Set((int)p.X + xx, (int)p.Y + yy, hair[0.24f - hy * 1.9f]); else if (hy > 0.10f && hx * hx / 0.05f + (hy - 0.34f) * (hy - 0.34f) / 0.055f < 1) hall.Set((int)p.X + xx, (int)p.Y + yy, coat[0.34f - (hy - 0.12f) * 1.2f]); }
            }
        }
        // The great lustre.
        var hang0 = sp.At(0, 4.6f, 9.5f);
        float lk = sp.Scale(9.5f);
        for (int y = 0; y < hang0.Y - lk * 0.5f; y++) hall.Set((int)hang0.X, y, Brass[0.4f]);
        foreach (var (dy, rx, n) in new[] { (-0.62f, 0.42f, 7), (-0.22f, 0.80f, 11), (0.24f, 1.20f, 17) })
        {
            for (float a = 0; a < MathF.Tau; a += 0.01f) for (int k = 0; k < 2 * U; k++) hall.Set((int)(hang0.X + MathF.Cos(a) * rx * lk), (int)(hang0.Y + (dy + MathF.Sin(a) * rx * 0.20f) * lk) + k, Brass[0.62f]);
            for (int i = 0; i < n; i++)
            {
                float a = i * MathF.Tau / n + 0.2f, x = hang0.X + MathF.Cos(a) * rx * lk, y = hang0.Y + (dy + MathF.Sin(a) * rx * 0.20f) * lk;
                for (int yy = 0; yy < 8 * U; yy++) hall.Set((int)x, (int)y - yy, yy > 4 * U ? Tone.Rgb(0xFFFFE8) : Tone.Rgb(0xF0E0C0));
                for (int yy = 0; yy < 10 * U; yy++) hall.Lay((int)(x + MathF.Sin(i * 3f)), (int)y + yy + 2, Tone.Rgb(yy % 3 == 0 ? 0xFFFFFFu : 0xD0E0F0), 0.8f);
                lamps.Add((x, y - 6 * U, 9 * U));
            }
        }
        lamps.Add((hang0.X, hang0.Y, 150 * U));
        e.Stir(new Flicker(lamps, 0xFFD080, 0.15f, 0.12f, 1.6f));
        e.Stir(new Glitter(e, Enumerable.Range(0, 50).Select(_ => (hang0.X + (R() - 0.5f) * 2.4f * lk, hang0.Y + (R() - 0.3f) * lk)), 0xFFFFFF, 1, 1.4f, 2));

        // Our own box: the rail with its velvet, and the two of them at it.
        var near = e.Sheet(0.6f);
        float rail = e.Y(0.815f);
        for (int x = 0; x < W; x++)
        {
            float dip = 7 * U * MathF.Sin(x / (float)W * MathF.PI);
            for (int y = (int)(rail - dip); y < H; y++)
            {
                float v = (y - rail + dip) / U, u = MathF.Abs((x + 6000 * U) % (92 * U) / U - 46);
                near.Set(x, y, v < 10 ? red[0.64f - v * 0.02f + (N.H(x, y, 3) - 0.5f) * 0.06f] : v < 13 ? Brass[0.66f] : v < 42 ? (u < 2 || u is > 24 and < 26 || MathF.Pow(u / 16, 2) + MathF.Pow((v - 27) / 9, 2) is > 0.8f and < 1.1f ? Brass[0.44f] : cream[0.34f - v * 0.002f]) : red[0.14f]);
            }
        }
        Two(e, near, e.X(0.40f), H + 7 * U, U * 1.90f, V(0.1f, -0.7f), 0.36f, 0x3C1020, 0.20f, f => f.Stand(pack: false), f => f.Stand(pack: false), 30);

        var front = e.Sheet(1);
        for (int x = 0; x < W; x++)
        {
            foreach (int q in new[] { 0, 1 })
            {
                float d = q == 0 ? x : W - 1 - x;
                if (d > 128 * U) continue;
                for (int y = 0; y < H; y++)
                {
                    float v = y / (float)H, wide = v < 0.62f ? 118 * U * (1 - MathF.Pow(v / 0.62f, 1.6f) * 0.72f) : (33 + 20 * MathF.Min(1, (v - 0.62f) * 5)) * U;
                    if (d > wide) continue;
                    float fold = MathF.Sin(d / wide * 15 + v * 2), tie = MathF.Abs(v - 0.62f);
                    front.Set(x, y, tie < 0.012f || wide - d < 3 * U ? Brass[0.52f] : red[0.24f + fold * 0.13f + (wide - d < 16 * U ? 0.06f : 0)]);
                }
            }
        }
        Brush.Sink(front, e.Y(0.90f), H, 0x14040C, 0.5f);
    }

    /// <summary>One dolphin that comes up out of the water, goes over in a high curve and dives in again, every few seconds.</summary>
    static Frames Leap(Easel e, float x, float water, float across, float high, float k, int way, float wait, float phase, int seed)
    {
        const int n = 22;
        float U = e.U;
        int w = (int)(across + 90 * k), h = (int)(high + 60 * k);
        var back = new Ramp(0x142C4C, 0x2C5478, 0x5C8CA8, 0xB0D8E0);
        var belly = new Ramp(0x7C9CB4, 0xC8DCE4, 0xFFFFFF);
        var all = new Microsoft.Xna.Framework.Color[n + 1][];
        Parallel.For(0, n + 1, Easel.Hands, f =>
        {
            var px = all[f] = new Microsoft.Xna.Framework.Color[w * h];
            if (f == n) return;
            float line = h - 12 * k;
            void Put(float fx, float fy, V3 c) { int ix = (int)fx, iy = (int)fy; if (ix >= 0 && iy >= 0 && ix < w && iy < h) px[iy * w + ix] = new((byte)(Math.Clamp(c.X, 0, 1) * 255), (byte)(Math.Clamp(c.Y, 0, 1) * 255), (byte)(Math.Clamp(c.Z, 0, 1) * 255)); }
            V2 On(float t) => V(45 * k + across * (way > 0 ? t : 1 - t), line - high * 4 * t * (1 - t) + 10 * k);
            // Its body lies along the curve it flies: nose first.
            float q = f / (n - 1f) * 1.26f - 0.02f, len = 0.26f;
            for (float s = 0; s < 1; s += 0.35f / (len * (across + 2 * high)))
            {
                float t = q - s * len;
                if (t is < 0 or > 1) continue;
                V2 p = On(t), d = V2.Normalize(On(t + 0.01f) - On(t - 0.01f)), up = V(d.Y, -d.X) * way;
                float fat = (s < 0.12f ? 1.6f + s * 14 : s < 0.40f ? 3.3f + 4.6f * MathF.Sin((s - 0.12f) / 0.28f * 1.57f) : 7.9f * MathF.Pow(1 - (s - 0.40f) / 0.62f, 1.1f) + 0.7f) * k;
                for (float a = -fat; a <= fat; a += 0.5f) { var at = p + up * a; if (at.Y < line) Put(at.X, at.Y, a < -fat * 0.2f ? belly[0.62f - a / fat * 0.1f] : back[0.38f + a / fat * 0.42f]); }
                if (s is > 0.40f and < 0.56f) for (float a = 0; a < (1 - MathF.Abs(s - 0.42f) / 0.14f) * 7 * k; a += 0.5f) { var at = p + up * (fat + a) - d * a * 0.7f; if (at.Y < line) Put(at.X, at.Y, back[0.36f]); }
                if (s is > 0.30f and < 0.42f) for (float a = 0; a < (1 - (s - 0.30f) / 0.12f) * 8 * k; a += 0.5f) { var at = p - up * (fat * 0.6f + a) - d * a * 0.8f; if (at.Y < line) Put(at.X, at.Y, back[0.30f]); }
                if (s > 0.93f) for (float a = -7 * k; a <= 7 * k; a += 0.5f) { var at = p - d * (4 * k * (s - 0.93f) / 0.07f + MathF.Abs(a) * 0.5f) + up * a * 0.55f; if (at.Y < line) Put(at.X, at.Y, back[0.42f]); }
                if (MathF.Abs(s - 0.16f) < 0.012f) { var at = p + up * fat * 0.12f; if (at.Y < line) Put(at.X, at.Y, Tone.Rgb(0x081020)); }
            }
            // Where it breaks the water, and where it goes in again.
            foreach (var (at, since) in new[] { (On(0.03f), q), (On(0.97f), q - 0.90f) })
            {
                if (since is < 0 or > 0.42f) continue;
                float go = since / 0.42f;
                for (int i = 0; i < 70; i++) { float a = (N.H(i, 1, seed) - 0.5f) * 2, v = 0.4f + 0.9f * N.H(i, 2, seed), bx = at.X + a * 26 * k * go * (0.5f + v), by = line - (v * 34 * k * go * 2 * (1 - go * 1.15f)) * (1 - a * a * 0.5f); if (by < line) { Put(bx, by, V3.One); if (k > 1.2f) Put(bx + 1, by, Tone.Rgb(0xD8F0F8)); } }
                for (int xx = (int)(-24 * k * (0.4f + go)); xx <= 24 * k * (0.4f + go); xx++) if (N.H(xx + 99, f, seed) < 0.75f - go * 0.5f) { Put(at.X + xx, line + 1 * U, V3.One); Put(at.X + xx, line + 2 * U, Tone.Rgb(0xE0F8FF)); }
            }
        });
        float air = 1.75f;
        return new Frames(x - w / 2f, water - h + 12 * k, w, h, all, 1) { Which = t => { float at = (t + phase) % (air + wait); return at < air ? (int)(at / air * n) : n; } };
    }

    static void Dolphins(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.47f);
        var toSun = V(-0.5f, -0.65f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x2C78C4, 0x4C9CD8, 0x84C4E8, 0xC4E8F0, 0xF4F8E8), 5, 0.04f);
        Brush.Glow(sky, e.X(0.20f), e.Y(0.12f), 220 * U, 140 * U, 0xFFFFF0, 0.7f);
        var puff = new Ramp(0x7CA8CC, 0xB4D0E4, 0xECF4F4, 0xFFFFFF);
        Brush.Cumulus(sky, e.X(-0.05f), e.X(0.34f), hz - 4 * U, hz - 84 * U, puff, new V3(-0.5f, -0.7f, 0.5f), 7, 34 * U); Brush.Cumulus(sky, e.X(0.30f), e.X(0.62f), hz - 2 * U, hz - 48 * U, puff, new V3(-0.5f, -0.7f, 0.5f), 11, 24 * U);
        var far = e.Sheet(0.03f);
        Brush.Slope(far, x => hz + 4 * U - 44 * U * MathF.Exp(-MathF.Pow((x - e.X(0.14f)) / (70 * U), 2)) - 24 * U * MathF.Exp(-MathF.Pow((x - e.X(0.27f)) / (60 * U), 2)) + (N.V(x / (12 * U), 2, 5) - 0.5f) * 5 * U, hz + 2, new Ramp(0x3C7C94, 0x6CA89C, 0xA8D0A8), (x, y) => 0.5f - (y - hz) / (100 * U) - 0.1f * N.V(x / 9f, y / 9f, 3), rng, 2, 4, 0.1f);
        var sea = e.Sheet(0.06f);
        Brush.Water(sea, new[] { sky, far }, hz + 1, H, new Ramp(0x90D8E4, 0x3CA8CC, 0x1878B0, 0x105090, 0x0C3468), 5, 0.9f, 0.4f, null, 0.9f);
        sea.Over(0, (int)hz, W, H, (x, y, was) => { float d = (y - hz) / (H - hz), w = N.F(x / ((26 + 100 * d) * U), y / ((1.8f + 12 * d) * U), 33, 4); return w > 0.62f ? Tone.Mix(was, Tone.Rgb(w > 0.70f ? 0xFFFFFFu : 0xA0E8F0), 0.4f) : w < 0.38f ? was * 0.86f : was; });
        e.Stir(new Glitter(e, Enumerable.Range(0, 130).Select(_ => { float d = MathF.Pow(R(), 1.5f); return (e.X(0.20f) + (R() - 0.5f) * (160 + 360 * d) * U, hz + 3 * U + d * (H - hz)); }), 0xFFFFFF, 1, 1.4f, 3));
        e.Stir(new Birds(e, 7, e.X(0.30f), e.Y(0.20f), 120 * U, 0x3C5C7C));
        SailBoat(sea, V(e.X(0.40f), hz + 8 * U), 0.8f * U, Hue(0x9C4838), new Ramp(0xB0C0D0, 0xF4F0E8, 0xFFFFFF), 0.7f);
        e.Stir(Leap(e, e.X(0.30f), e.Y(0.62f), 74 * U, 38 * U, 0.78f * U, 1, 1.2f, 2.1f, 3)); e.Stir(Leap(e, e.X(0.15f), e.Y(0.76f), 120 * U, 66 * U, 1.12f * U, 1, 1.0f, 1.3f, 5)); e.Stir(Leap(e, e.X(0.34f), e.Y(0.90f), 146 * U, 92 * U, 1.50f * U, 1, 1.5f, 2.3f, 8)); e.Stir(Leap(e, e.X(0.09f), e.Y(0.64f), 70 * U, 34 * U, 0.70f * U, 1, 1.8f, 0.2f, 13));

        // Our ship, close by: her side, her rail, the mast with all its canvas full of wind.
        var ship = e.Sheet(0.40f);
        var wood = new Ramp(0x2C1418, 0x6C3828, 0xA86438, 0xE0A058, 0xFFDC98);
        var hull = new Ramp(0x0C1C34, 0x1C3C5C, 0x34648C, 0x74A8C0);
        var canvas = new Ramp(0x8C8498, 0xC8B8B0, 0xF4E4C8, 0xFFFCF0);
        float Deck(float x) { float u = (x - e.X(0.46f)) / (W - e.X(0.46f)); return e.Y(0.735f) + (1 - MathF.Pow(1 - Math.Clamp(u, 0, 1), 2.2f)) * 38 * U - 6 * U; }
        void Sail(float x0, float x1, float y0, float y1, float belly, int seed) => ship.Each((int)(MathF.Min(x0, x1) - belly - 9 * U), (int)y0, W, (int)y1, (x, y) => { float v = (y - y0) / (y1 - y0), bow = MathF.Sin(v * 3.1416f) * belly, l = x0 - bow + 8 * U * MathF.Sin(v * 3.14f), r = x1 - bow * 0.3f; if (x < l || x > r) return null; float u = (x - l) / (r - l), seam = MathF.Abs(u * 6 - MathF.Round(u * 6)); return canvas[0.80f - u * 0.36f + 0.16f * MathF.Sin(v * 3.1f) - (seam < 0.04f ? 0.10f : 0) - (v > 0.94f ? 0.2f : 0) + (N.F(x / (20 * U), y / (30 * U), seed, 3) - 0.5f) * 0.16f]; });
        Brush.Beam(ship, V(e.X(0.875f), e.Y(1)), V(e.X(0.865f), -10), 13 * U, wood, 0.46f, -1, 3);
        foreach (float y in new[] { 0.05f, 0.47f }) Brush.Beam(ship, V(e.X(0.60f), e.Y(y) + 5 * U), V(W + 20, e.Y(y) - 7 * U), 6 * U, wood, 0.5f, -1, 5);
        Sail(e.X(0.625f), W + 40 * U, e.Y(0.06f), e.Y(0.455f), 40 * U, 5);
        // The jibs, down to the bowsprit.
        var tip = V(e.X(0.335f), e.Y(0.545f));
        var root = V(e.X(0.50f), e.Y(0.735f));
        Brush.Beam(ship, root + V(40 * U, 14 * U), tip, 7 * U, wood, 0.5f, -1, 7);
        Build.Poly(ship, (x, y) => canvas[0.62f + (y - tip.Y) / (260 * U) + ((x + y) % (int)(15 * U) < 1 ? -0.1f : 0)], tip + V(4 * U, -4 * U), V(e.X(0.60f), e.Y(0.12f)), V(e.X(0.575f), e.Y(0.36f)), V(e.X(0.50f), e.Y(0.64f)));
        Props.Line(ship, tip, V(e.X(0.86f), -30 * U), wood[0.3f], 1, MathF.Max(1, 1.1f * U)); Props.Line(ship, tip, V(e.X(0.50f), e.Y(0.90f)), wood[0.2f], 1, MathF.Max(1, 1.1f * U));
        ship.Each((int)e.X(0.44f), (int)e.Y(0.60f), W, H, (x, y) =>
        {
            float top = Deck(x), stem = e.X(0.47f) + (y - top) * 0.34f + MathF.Pow(MathF.Max(0, y - top) / (60 * U), 2) * 5 * U;
            if (x < stem || y < top) return null;
            float v = (y - top) / U;
            if (v < 6) return wood[0.76f - v * 0.02f];
            if (v is > 14 and < 19 || v is > 40 and < 43) return Brass[0.56f];
            return v < 40 ? wood[0.40f + ((v % 7) < 1 ? -0.14f : 0) - (x - stem) / W * 0.1f + (N.H((int)(x / (30 * U)), (int)(v / 7), 3) - 0.5f) * 0.1f] : hull[0.52f - (v - 40) / 160 - (v % 9 < 1 ? 0.12f : 0) + 0.12f * MathF.Exp(-(x - stem) / (30 * U))];
        });
        for (float x = e.X(0.49f); x < W; x += 21 * U) { float d = Deck(x); for (int y = 0; y < 22 * U; y++) { float half = (1.6f + 1.3f * MathF.Abs(MathF.Sin(y / (22 * U) * 9))) * U; for (int xx = (int)-half; xx <= half; xx++) ship.Set((int)x + xx, (int)d - y, wood[0.52f - xx / half * 0.2f]); } }
        // Behind her rail, looking down at them.
        Two(e, ship, e.X(0.685f), Deck(e.X(0.685f)) + 3 * U, U * 1.56f, toSun, 0.54f, 0x6CB0CC, 0.04f, f => f.Side(), f => f.Side(wave: true), 30, 0, true);
        for (int x = (int)e.X(0.485f); x < W; x++) for (int y = 0; y < 5 * U; y++) ship.Set(x, (int)(Deck(x) - 25 * U) + y, wood[0.86f - y / (8 * U)]);
        // Foam along her side, and a white wave at her bow.
        for (int x = (int)e.X(0.40f); x < W; x++)
        {
            float bow = MathF.Exp(-MathF.Pow((x - e.X(0.52f)) / (46 * U), 2)), top = (11 + 26 * bow + 9 * N.F(x / (15 * U), 1, 5, 3)) * U * N.Smooth(e.X(0.40f), e.X(0.50f), x);
            for (int y = 0; y < top; y++) if (N.F(x / (7 * U), y / (4 * U), 9, 3) > 0.30f + 0.34f * MathF.Pow(y / top, 2)) ship.Set(x, H - 1 - y, Tone.Rgb(N.F(x / (9 * U), y / (3 * U), 13, 2) > 0.56f ? 0xC0E8F0u : 0xFFFFFF));
        }
        e.Stir(new Splash(e, Enumerable.Range(0, 40).Select(_ => (e.X(0.54f + 0.12f * R()), e.Y(0.97f + 0.03f * R()))), 34, 0xFFFFFF));
        for (int i = 0; i < 5; i++) { float x = e.X(0.93f), y = e.Y(0.66f) + i * 9 * U; for (float a = 0; a < MathF.Tau; a += 0.02f) for (int q = 0; q < 2 * U; q++) ship.Set((int)(x + MathF.Cos(a) * (15 - i) * U), (int)(y + MathF.Sin(a) * 6 * U) + q, new Ramp(0x6C4C34, 0xC8A070, 0xF8E0B0)[0.5f + 0.3f * MathF.Sin(a * 9)]); }
        var front = e.Sheet(1);
        for (float t = 0; t < 1; t += 0.0012f) { var p = V2.Lerp(V(e.X(0.995f), H), V(e.X(0.80f), -20), t); for (int q = 0; q < 5 * U; q++) front.Set((int)p.X + q, (int)p.Y, new Ramp(0x3C241C, 0x8C6440, 0xD8B078)[0.3f + ((int)(t * 380 + q / U) % 3) * 0.13f]); }
        for (int i = 1; i < 14; i++) { float t = i / 14f; Props.Line(front, V2.Lerp(V(e.X(0.995f), H), V(e.X(0.80f), -20), t), V(W + 10, H * (1 - t) + 6 * U), new Ramp(0x3C241C, 0x8C6440)[0.6f], 1, MathF.Max(1, 1.6f * U)); }
    }

    static void MaskedBall(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        const float g = -2.0f, side = 7.2f, end = 25, up = 5.6f;
        var sky = e.Sheet(0);
        Brush.Sky(sky, H, new Ramp(0x101C50, 0x1C3470, 0x3C5C98, 0x7C94C4), 5, 0.05f);
        Brush.Stars(sky, H, 500, rng);
        var hall = e.Sheet(0.3f);
        var sp = new Space(e, e.X(0.47f), e.Y(0.40f), 372 * U) { Sky = 0.13f, Up = 0.08f, Corners = 0.14f, CornerReach = 1.2f, Air = 0xA06848, Far = 60 };
        var cream = new Ramp(0x34202C, 0x84604C, 0xD0A878, 0xF8E4B4, 0xFFFCE8);
        var blue = new Ramp(0x101C3C, 0x283C64, 0x4C6C94, 0x94B4C4, 0xE0ECE0);
        var red = new Ramp(0x240814, 0x641420, 0xAC2C34, 0xE8604C, 0xFFB088);
        // The floor: squares of light and dark stone, polished, with the lamps in it.
        sp.Pane(new(-side, g, 1.2f), new(side * 2, 0, 0), new(0, 0, end - 1.2f), s =>
        {
            float a = (s.P.X + s.P.Z) * 0.62f, b = (s.P.X - s.P.Z) * 0.62f;
            bool dark = ((int)MathF.Floor(a) + (int)MathF.Floor(b) & 1) == 0;
            float seam = MathF.Min(MathF.Abs(a - MathF.Round(a)), MathF.Abs(b - MathF.Round(b))), vein = N.F(s.P.X * 2, s.P.Z * 2, dark ? 5 : 8, 4) - 0.5f;
            float shine = 0; foreach (float z in new[] { 7f, 13f, 19f }) shine += MathF.Exp(-(s.P.X * s.P.X * 1.4f + MathF.Pow((s.P.Z - z) * 0.62f, 2)));
            return MathF.Abs(s.P.X) > side - 0.7f ? new Mat(red, 0.10f) : seam < 0.02f ? new Mat(Brass, 0.1f) : new Mat(dark ? new Ramp(0x1C1828, 0x4C3C4C, 0x8C6C68, 0xE0B890) : cream, (dark ? 0.06f : 0.04f) + vein * 0.16f + shine * 0.30f);
        });
        foreach (int q in new[] { -1, 1 })
        {
            int way = q;
            sp.Pane(new(q * side, g, 1.2f), new(0, 0, end - 1.2f), new(0, up - g, 0), s =>
            {
                float w = s.P.Z - MathF.Floor(s.P.Z / 3.4f) * 3.4f, v = s.P.Y - g, m = MathF.Abs(w - 1.7f), arch = 4.4f + MathF.Sqrt(MathF.Max(0, 1.0f - m * m)) * 0.9f;
                if (v > 6.7f) return new Mat(v is < 6.85f or > 7.4f ? Brass : cream, 0.14f + ((int)(s.P.Z * 4) % 2 == 0 && v is > 7f and < 7.3f ? 0.16f : 0));
                if (m > 1.42f) { float c = (m - 1.42f) / 0.28f; return new Mat(v is < 0.6f or > 6.3f ? Brass : cream, 0.20f - c * 0.1f + (MathF.Abs(c * 3 % 1) < 0.25f ? -0.10f : 0)); }
                if (m < 1.0f && v > 0.35f && v < arch)
                {
                    if (m > 0.93f || v > arch - 0.08f || v < 0.45f) return new Mat(Brass, 0.34f);
                    if (way < 0)
                    {
                        // Tall windows, and the winter night in them.
                        if (m < 0.03f || v % 0.9f < 0.05f) return new Mat(cream, 0.2f);
                        if (m > 0.66f + 0.10f * MathF.Sin(v * 1.1f)) return new Mat(red, 0.16f + 0.14f * MathF.Sin(w * 40));
                        return null;
                    }
                    // Mirrors across from them, that give the lamps back.
                    float lampY = v - 3.6f, k = MathF.Exp(-(m * m * 5 + lampY * lampY * 3));
                    return m < 0.02f || v % 1.1f < 0.03f ? new Mat(Brass, 0.2f) : new Mat(new Ramp(0x4C3438, 0xA87858, 0xF0C888, 0xFFFCE0), 0.20f + 0.5f * k + (N.F(s.P.Z * 1.4f, v * 0.9f, 5, 3) - 0.5f) * 0.3f, 0.3f);
                }
                return MathF.Abs(m - 1.16f) < 0.04f || MathF.Abs(v - 0.3f) < 0.05f ? new Mat(Brass, 0.2f) : new Mat(blue, 0.12f);
            });
        }
        // The far end: a stair, a gallery with the band, and great doors.
        sp.Pane(new(-side, g, end), new(side * 2, 0, 0), new(0, up - g, 0), s =>
        {
            float x = MathF.Abs(s.P.X), v = s.P.Y - g;
            if (v is > 3.0f and < 3.9f) return v is < 3.12f or > 3.78f ? new Mat(Brass, 0.4f) : (s.P.X * 3 + 60) % 1 < 0.3f ? new Mat(Brass, 0.3f) : new Mat(red, 0.1f);
            if (v > 3.9f) return x < 5 && v < 6.3f + 0.5f * MathF.Cos(x * 0.4f) ? new Mat(new Ramp(0xA86838, 0xF0B868, 0xFFECB8), 0.50f, 0.8f) : new Mat(cream, 0.14f);
            if (x < 1.5f && v < 2.6f) return x < 0.04f ? new Mat(Brass, 0.1f) : MathF.Abs(x - 0.75f) < 0.5f && v % 1.2f is > 0.15f and < 1.05f ? new Mat(cream, 0.34f) : new Mat(Brass, 0.24f);
            return x % 2.4f < 0.4f ? new Mat(Brass, 0.2f) : new Mat(red, 0.10f + 0.1f * MathF.Sin(s.P.X * 14));
        });
        sp.Pane(new(-side, up, 1.2f), new(side * 2, 0, 0), new(0, 0, end - 1.2f), s => { float z = s.P.Z % 6 - 3, r = MathF.Sqrt(s.P.X * s.P.X * 0.6f + z * z); return MathF.Abs(r - 2.3f) < 0.12f || MathF.Abs(s.P.X) > side - 0.5f || MathF.Abs(z) > 2.88f ? new Mat(Brass, 0.26f) : r < 2.2f ? new Mat(blue, 0.2f + (N.F(s.P.X, s.P.Z, 5, 4) - 0.5f) * 0.9f) : new Mat(cream, 0.14f); });
        foreach (float z in new[] { 7f, 13f, 19f }) sp.Lamp(0, 2.7f, z, 9.5f, 0.52f, 0xFFD890, false);
        foreach (float z in new[] { 4.6f, 11.4f, 18f }) sp.Lamp(-side + 0.8f, 1.4f, z, 4, 0.16f, 0x90B4FF, false);
        sp.Paint(hall);
        // The band up in its gallery.
        for (int i = 0; i < 7; i++) { var p = sp.At(-3.6f + i * 1.2f, g + 3.75f, end - 0.1f); float q = sp.Scale(end); for (int yy = 0; yy < q * 0.62f; yy++) for (int xx = (int)(-q * 0.16f); xx <= q * 0.16f; xx++) if (yy < q * 0.40f || MathF.Abs(xx) < q * 0.09f) hall.Set((int)p.X + xx, (int)p.Y - yy, yy > q * 0.52f ? new Ramp(0x201418, 0x5C3828)[0.5f] : yy > q * 0.42f ? Tone.Rgb(0xE8B890) : MathF.Abs(xx) < q * 0.03f ? Tone.Rgb(0xF4ECE0) : Tone.Rgb(0x2C2434)); if (i % 2 == 0) Props.Line(hall, p + V(-q * 0.2f, -q * 0.36f), p + V(q * 0.16f, -q * 0.26f), Brass[0.6f], 1, MathF.Max(1, q * 0.05f)); }
        // Lustres, one behind the other.
        var lamps = new List<(float, float, float)>();
        foreach (float z in new[] { 19f, 13f, 7f })
        {
            var c = sp.At(0, 3.3f, z);
            float q = sp.Scale(z);
            for (int y = (int)sp.At(0, up, z).Y; y < c.Y; y++) hall.Set((int)c.X, y, Brass[0.5f]);
            foreach (var (dy, rx, n) in new[] { (-0.44f, 0.46f, 8), (0f, 0.98f, 14) })
            {
                for (float a = 0; a < MathF.Tau; a += 0.012f) for (int k = 0; k < MathF.Max(1, q * 0.045f); k++) hall.Set((int)(c.X + MathF.Cos(a) * rx * q), (int)(c.Y + (dy + MathF.Sin(a) * rx * 0.16f) * q) + k, Brass[0.62f]);
                for (int i = 0; i < n; i++)
                {
                    float a = i * MathF.Tau / n + 0.2f, x = c.X + MathF.Cos(a) * rx * q, y = c.Y + (dy + MathF.Sin(a) * rx * 0.16f) * q;
                    for (int yy = 0; yy < q * 0.17f; yy++) for (int xx = 0; xx < MathF.Max(1, q * 0.03f); xx++) hall.Set((int)x + xx, (int)y - yy, yy > q * 0.09f ? Tone.Rgb(0xFFFFE0) : Tone.Rgb(0xF4E4C8));
                    for (int yy = 0; yy < q * 0.2f; yy++) if (yy % 3 != 2) hall.Lay((int)x, (int)y + yy + 2, V3.One, 0.75f);
                    lamps.Add((x, y - q * 0.13f, q * 0.2f));
                }
            }
            lamps.Add((c.X, c.Y, q * 2.2f));
            e.Stir(new Glitter(e, Enumerable.Range(0, 22).Select(_ => (c.X + (R() - 0.5f) * 2 * q, c.Y + (R() - 0.4f) * 0.7f * q)), 0xFFFFFF, 1, 1.4f, 2));
        }
        e.Stir(new Flicker(lamps, 0xFFD890, 0.16f, 0.12f, 1.8f));
        // Everybody's dancing. Gowns in every colour, feathers, and a circle left free in the middle.
        var gowns = new uint[] { 0xD84C5C, 0x5C8CD0, 0xF0C860, 0x8C5CB8, 0x58B090, 0xF0A0B8, 0xF4ECE0, 0xE07838 };
        var coats = new uint[] { 0x2C2C4C, 0x5C2434, 0x24483C, 0x4C3C5C, 0x7C5C3C };
        int id = 0;
        for (float z = 21; z > 6.2f; z -= 1.5f)
            for (float x = -5.2f; x <= 5.3f; x += 2.1f, id++)
            {
                float px = x + (N.H(id, 1, 5) - 0.5f) * 1.1f, pz = z + (N.H(id, 2, 5) - 0.5f) * 0.8f;
                if (pz < 9.6f && MathF.Abs(px + 0.1f) < 2.5f || N.H(id, 3, 5) < 0.2f) continue;
                var p = sp.At(px, g, pz);
                float tall = sp.Scale(pz) * 1.72f;
                for (int yy = (int)(-tall * 0.04f); yy <= tall * 0.04f; yy++) for (int xx = (int)(-tall * 0.4f); xx <= tall * 0.4f; xx++) if (xx * xx / (tall * tall * 0.16f) + yy * yy / (tall * tall * 0.0016f) < 1) hall.Tint((int)p.X + xx, (int)p.Y + yy, Tone.Rgb(0x201018), 0.4f);
                Couple(hall, p.X, p.Y, tall, gowns[id * 5 % 8], coats[id * 3 % 5], id, id % 2 == 0 ? 1 : -1, 0.52f, 0xC08C60, 0.02f + pz * 0.012f, 0.9f);
            }
        // The two in the middle of it, with their masks on.
        var at = sp.At(-0.42f, g, 6.3f);
        float k0 = sp.Scale(6.3f) * 0.0325f;
        for (int yy = (int)(-6 * k0); yy <= 6 * k0; yy++) for (int xx = (int)(-14 * k0); xx <= 40 * k0; xx++) { float d = MathF.Pow((xx - 13 * k0) / (27 * k0), 2) + yy * yy / (36 * k0 * k0); if (d < 1) hall.Tint((int)at.X + xx, (int)at.Y + yy, Tone.Rgb(0x201018), 0.44f * (1 - d * 0.6f)); }
        void Mask(Figure f, uint c, uint feather) { for (float y = -45.5f; y < -42; y += 0.4f / k0) for (float x = 0.5f; x < 7.4f; x += 0.4f / k0) { var p = f.At(x, y); if (MathF.Abs(y + 43.8f) < 1.7f - MathF.Abs(x - 4) * 0.12f) hall.Set((int)p.X, (int)p.Y, MathF.Abs(x - 4.6f) < 0.9f && MathF.Abs(y + 43.7f) < 0.8f ? Tone.Rgb(0x1C1420) : Hue(c)[0.66f]); } for (float t = 0; t < 1; t += 0.04f) for (float q = -1; q <= 1; q += 0.3f) { var p = f.At(-1 - t * 5 + q * (1 - t) * 1.4f, -45.5f - t * 10 + t * t * 3); hall.Set((int)p.X, (int)p.Y, Hue(feather)[0.6f + q * 0.2f]); } }
        if (e.Friend is { } friend) { var f = new Figure(hall, friend, at.X + 25 * k0, at.Y, k0, V(-0.2f, -0.7f), 0.56f, 0xA06848, 0.03f, left: true); f.Side(wave: true); Mask(f, 0xE8B840, 0xD84C5C); }
        var mine = new Figure(hall, e.Look, at.X, at.Y, k0, V(0.2f, -0.7f), 0.56f, 0xA06848, 0.03f);
        mine.Side(); Mask(mine, 0x3C5CA0, 0xF0E8E0);
        e.Stir(new Falling(e, 70, new uint[] { 0xFFE090, 0xF090A8, 0x90C8F0, 0xFFFFFF, 0xB0E0A0 }, 17, 4, 12, 3, true));

        // Close by: a pillar, a curtain drawn aside, a table with glasses.
        var front = e.Sheet(1);
        for (int x = 0; x < 74 * U; x++) for (int y = 0; y < H; y++) { float v = y / (float)H, wide = (v < 0.56f ? 72 - 38 * MathF.Pow(v / 0.56f, 1.8f) : 34 + 12 * MathF.Min(1, (v - 0.56f) * 5)) * U; if (x < wide) front.Set(x, y, MathF.Abs(v - 0.56f) < 0.012f || wide - x < 3 * U ? Brass[0.56f] : red[0.26f + 0.14f * MathF.Sin(x / wide * 13 + v * 2)]); }
        float ty = e.Y(0.845f), tx = e.X(0.925f);
        for (int x = (int)(-112 * U); x <= 112 * U; x++) { float s = x / (112 * U), top = ty + 13 * U * (1 - MathF.Sqrt(MathF.Max(0, 1 - s * s))) * -1; for (int y = (int)(ty - 13 * U * MathF.Sqrt(MathF.Max(0, 1 - s * s))); y < H; y++) front.Set((int)tx + x, y, y < ty + 13 * U * MathF.Sqrt(MathF.Max(0, 1 - s * s)) ? new Ramp(0xA08C94, 0xECDCD0, 0xFFFFF8)[0.72f - s * 0.1f] : new Ramp(0x6C5460, 0xB8A0A0, 0xF0E0D4)[0.44f + 0.18f * MathF.Sin(x / (8 * U)) - s * 0.1f]); }
        foreach (var (x, y, c) in new[] { (-62f, 0f, 0xE8B040u), (-38f, 6f, 0xD04858u), (-14f, -2f, 0xE8B040u), (8f, 6f, 0xD04858u) })
            for (int yy = 0; yy < 27 * U; yy++) { float q = yy / U, half = (q < 2 ? 5 : q < 12 ? 0.9f : 1 + 5 * MathF.Sin(MathF.Min(1.5f, (q - 12) / 7))) * U; for (int xx = (int)-half; xx <= half; xx++) front.Lay((int)(tx + x * U) + xx, (int)(ty + y * U) - yy, q > 12 && q < 22 ? Hue(c)[0.62f - xx / half * 0.2f] : Tone.Rgb(0xF4F8FF), MathF.Abs(xx) > half - 1.4f || q is < 12 ? 0.9f : q < 22 ? 0.88f : 0.3f); }
        Brush.Sink(front, e.Y(0.94f), H, 0x20081C, 0.4f);
    }

    static void Lagoon(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.43f);
        var toSun = V(0.5f, -0.7f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1C7CCC, 0x3CA0DC, 0x74C8EC, 0xB8ECF0, 0xF0FCEC), 5, 0.04f);
        var puff = new Ramp(0x78B0D0, 0xB4D8E8, 0xF0F8F4, 0xFFFFFF);
        Brush.Cumulus(sky, e.X(0.50f), e.X(1.04f), hz - 3 * U, hz - 122 * U, puff, new V3(0.4f, -0.7f, 0.5f), 7, 40 * U); Brush.Cumulus(sky, e.X(0.06f), e.X(0.34f), hz - 2 * U, hz - 50 * U, puff, new V3(0.4f, -0.7f, 0.5f), 12, 24 * U);
        var leaf = new Ramp(0x0C3830, 0x1C6440, 0x3C9C48, 0x94D45C, 0xE8F8A0);
        var bark = new Ramp(0x34242C, 0x6C5044, 0xAC8860, 0xE8C890);
        // An island out there, with its own small mountain.
        var far = e.Sheet(0.04f);
        Brush.Slope(far, x => hz + 5 * U - (72 * MathF.Exp(-MathF.Pow((x - e.X(0.27f)) / (52 * U), 2)) + 34 * MathF.Exp(-MathF.Pow((x - e.X(0.41f)) / (44 * U), 2)) + 30 * MathF.Exp(-MathF.Pow((x - e.X(0.14f)) / (40 * U), 2))) * U + (N.F(x / (13 * U), 2, 5, 3) - 0.5f) * 14 * U, hz + 2, leaf.Through(0x74C0D0, 0.42f), (x, y) => 0.44f + (N.F(x / (14 * U), y / (9 * U), 5, 3) - 0.5f) * 0.6f + (x - e.X(0.27f)) / (300 * U), rng, 2, 5, 0.3f);
        for (int x = (int)e.X(0.08f); x < e.X(0.50f); x++) for (int y = 0; y < 3 * U; y++) far.Set(x, (int)hz - 1 + y, Tone.Rgb(0xFFF4D0));
        for (int i = 0; i < 9; i++) PalmTree(far, V(e.X(0.10f + 0.045f * i), hz + 1), (16 + 9 * R()) * U, (R() - 0.5f) * 0.5f, bark, leaf.Through(0x74C0D0, 0.2f), toSun, i, 0.55f);
        // Water so clear that one sees the sand, and the reef in dark patches.
        var sea = e.Sheet(0.06f);
        var shallow = new Ramp(0x0C5C98, 0x1484B4, 0x20B0C4, 0x58D8D0, 0xA8F4DC, 0xF0FFE8);
        sea.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = (y - hz) / (H - hz), z = 1 / (0.05f + d), wx = (x - W / 2f) * z / (110 * U), reef = N.F(wx * 1.1f + 7, z * 1.7f, 5, 4), deep = 0.18f + 0.62f * N.Smooth(0, 0.34f, d);
            float net = MathF.Abs(N.F(wx * 7, z * 11, 9, 2) - 0.5f), t = deep - MathF.Max(0, reef - 0.54f) * 2.6f * N.Smooth(0.03f, 0.2f, d);
            if (d > 0.12f && net < 0.035f) t += 0.16f;
            float wave = N.F(x / ((22 + 90 * d) * U), y / ((1.5f + 8 * d) * U), 33, 3);
            return shallow[t + (wave > 0.64f ? 0.10f : wave < 0.36f ? -0.05f : 0)];
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 140).Select(_ => (R() * W, hz + 2 * U + MathF.Pow(R(), 1.5f) * (H - hz) * 0.8f)), 0xFFFFFF, 1, 1.3f, 3));
        SailBoat(sea, V(e.X(0.575f), hz + 7 * U), 0.8f * U, Hue(0xD04838), new Ramp(0xC05038, 0xF08848, 0xFFD888), 0.6f);
        // The hut on its stilts, with a roof of leaves, and the walk out to it.
        var hut = e.Sheet(0.14f);
        var plank = new Ramp(0x4C3034, 0x8C6450, 0xC89C6C, 0xF4D8A0, 0xFFF8DC);
        var straw = new Ramp(0x4C3828, 0x8C6C3C, 0xCCA85C, 0xF4DC90, 0xFFF8C8);
        var h0 = V(e.X(0.775f), e.Y(0.575f));
        foreach (float x in new[] { -66f, -34f, 0f, 34f, 66f }) { Brush.Beam(hut, h0 + V(x * U, 0), h0 + V(x * U, 46 * U), 5 * U, plank, 0.34f, 1, (int)x + 90); for (int y = 0; y < 26 * U; y++) for (int xx = (int)(-3 * U); xx <= 3 * U; xx++) if (y / (2.4f * U) % 1 < 0.6f) hut.Lay((int)(h0.X + x * U + 1.6f * U * MathF.Sin(y / (3 * U))) + xx, (int)(h0.Y + 47 * U) + y, Tone.Rgb(0x0C6884), 0.36f); }
        Brush.Planks(hut, (int)(h0.X - 84 * U), (int)(h0.Y - 2 * U), (int)(h0.X + 90 * U), (int)(h0.Y + 7 * U), plank, (_, y) => y < h0.Y + 1 * U ? 0.86f : 0.42f, 3, 9 * U, false);
        Brush.Planks(hut, (int)(h0.X - 52 * U), (int)(h0.Y - 52 * U), (int)(h0.X + 62 * U), (int)(h0.Y - 1 * U), plank, (x, _) => 0.52f + (x - h0.X) / (400 * U), 5, 8 * U);
        for (int y = 0; y < 42 * U; y++) for (int x = 0; x < 24 * U; x++) hut.Set((int)(h0.X - 16 * U) + x, (int)(h0.Y - 2 * U) - y, x < 2 * U || x > 22 * U || y > 40 * U ? plank[0.24f] : new Ramp(0x3C2028, 0x8C4C3C, 0xE89058)[0.36f + y / (90 * U)]);
        for (int q = 0; q < 2; q++) for (int y = 0; y < 18 * U; y++) for (int x = 0; x < 20 * U; x++) hut.Set((int)(h0.X + (q == 0 ? -46 : 30) * U) + x, (int)(h0.Y - 20 * U) - y, x < 2 * U || x > 18 * U || y < 2 * U || y > 16 * U ? plank[0.86f] : MathF.Abs(x - 10 * U) > 5 * U ? Tone.Rgb(0xFFF4E0) : Tone.Rgb(0x5C3C40));
        for (int y = 0; y < 74 * U; y++) { float t = y / (74 * U), half = (86 - 74 * MathF.Pow(t, 0.86f)) * U; for (int x = (int)-half; x <= half; x++) { float tuft = (y / (9 * U)) % 1; if (y < 4 * U && N.H((int)(x / (2 * U)), 1, 3) < 0.4f) continue; hut.Set((int)(h0.X + 4 * U) + x, (int)(h0.Y - 44 * U) - y, straw[0.42f + x / (230 * U) + 0.20f * tuft + (N.H((int)(x / (1.4f * U)), (int)(y / (9 * U)), 5) - 0.5f) * 0.34f]); } }
        for (int i = 0; i < 6; i++) { float x = h0.X + (-74 + i * 13) * U; hut.Set((int)x, (int)(h0.Y - 20 * U), Tone.Rgb(0xF0F0E0)); }
        // Their own jetty, coming out towards us, and their feet nearly in the water.
        var near = e.Sheet(0.45f);
        float jy = e.Y(0.815f), jx = e.X(0.30f), jr = e.X(0.745f);
        foreach (float t in new[] { 0.06f, 0.36f, 0.66f, 0.95f }) { float x = MathHelperLerp(jx, jr, t); Brush.Beam(near, V(x, jy), V(x, jy + 48 * U), 8 * U, plank, 0.32f, 1, (int)(t * 50)); for (int y = 0; y < 5 * U; y++) for (int xx = (int)(-9 * U); xx <= 9 * U; xx++) if (N.V(xx / 5f, y / 2f, 3) > 0.35f) near.Lay((int)x + xx, (int)(jy + 45 * U) + y, V3.One, 0.6f); }
        Build.Poly(near, (x, y) => { float v = (y - (jy - 25 * U)) / (25 * U); int b = (int)MathF.Floor((x - v * -22 * U) / (17 * U)); return plank[0.68f + (N.H(b, 3, 5) - 0.5f) * 0.20f - (MathF.Abs((x + v * 22 * U) / (17 * U) % 1) < 0.07f ? 0.3f : 0) + (N.V(x / (4 * U), y / (9 * U), b) - 0.5f) * 0.12f]; }, V(jx + 22 * U, jy - 25 * U), V(jr + 14 * U, jy - 25 * U), V(jr, jy), V(jx, jy));
        for (int x = (int)jx; x < jr; x++) for (int y = 0; y < 7 * U; y++) near.Set(x, (int)jy + y, plank[0.40f - y / (30 * U)]);
        near.Over(0, (int)jy, W, H, (_, _, was) => was);
        if (e.Friend is { } friend) new Figure(near, friend, e.X(0.565f), jy - 4 * U, U * 1.55f, toSun, 0.56f, 0x80D8D8, 0.03f, left: true).Sit(mug: true);
        new Figure(near, e.Look, e.X(0.455f), jy - 4 * U, U * 1.55f, toSun, 0.56f, 0x80D8D8, 0.03f).Sit(mug: true);
        for (int i = 0; i < 26; i++) { float x = e.X(0.30f + 0.45f * R()), y = e.Y(0.90f + 0.07f * R()); var c = Hue(new[] { 0xF0A030u, 0xF0E040u, 0x4060D0u, 0xE85060u }[i % 4]); int s = i % 2 == 0 ? 1 : -1; for (int yy = (int)(-2 * U); yy <= 2 * U; yy++) for (int xx = (int)(-5 * U); xx <= 5 * U; xx++) if (MathF.Pow((xx - s * U) / (3.4f * U), 2) + yy * yy / (3 * U * U) < 1 || xx * s < -1.5f * U && MathF.Abs(yy) < (MathF.Abs(xx) - 1.5f * U) * 0.6f) near.Lay((int)x + xx, (int)y + yy, c[0.62f - yy / (5 * U)], 0.86f); }
        e.Stir(new Rings(e, new[] { (e.X(0.49f), jy + 40 * U, 17 * U), (e.X(0.545f), jy + 42 * U, 15 * U), (e.X(0.16f), e.Y(0.70f), 12 * U) }, 0xF0FFFF, 3));

        var front = e.Sheet(1);
        var dark = new Ramp(0x08282C, 0x144838, 0x2C7840, 0x7CB84C);
        PalmTree(front, V(e.X(0.02f), e.Y(1.08f)), 385 * U, 0.24f, new Ramp(0x1C1420, 0x4C3834, 0x8C6C50, 0xD0A878), dark, V(0.7f, -0.3f), 5, 0.42f);
        for (int i = 0; i < 6; i++) Frond(front, V(e.X(1.03f), e.Y(0.98f)), -MathF.PI * (0.54f + 0.09f * i), (150 + 30 * N.H(i, 1, 3)) * U, dark, 0.42f + 0.1f * (i % 2), -0.9f, 0.20f);
        var pink = new Ramp(0x8C1C4C, 0xE84C74, 0xFFA0A0, 0xFFF0C0);
        foreach (var (x, y, q) in new[] { (0.955f, 0.86f, 13f), (0.90f, 0.93f, 10f), (0.985f, 0.95f, 12f), (0.03f, 0.95f, 12f), (0.085f, 0.985f, 10f) }) for (int p = 0; p < 5; p++) { float a = p * MathF.Tau / 5 + x * 9; for (int yy = (int)(-q * 0.6f * U); yy <= q * 0.6f * U; yy++) for (int xx = (int)(-q * 0.6f * U); xx <= q * 0.6f * U; xx++) { float d = MathF.Sqrt(xx * xx + yy * yy) / (q * 0.55f * U); if (d < 1) front.Set((int)(e.X(x) + MathF.Cos(a) * q * 0.6f * U) + xx, (int)(e.Y(y) + MathF.Sin(a) * q * 0.5f * U) + yy, pink[0.60f - yy / (q * U) * 0.4f - (d > 0.85f ? 0.2f : 0)]); } if (p == 4) Brush.Rose(front, e.X(x), e.Y(y), q * 0.24f * U, new Ramp(0xC87818, 0xFFD848, 0xFFFFC0), toSun, rng, 0.7f); }
    }

    static void MidsummerDance(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.45f);
        var sun = V(e.X(0.30f), hz - 38 * U);
        var toSun = V(-0.6f, -0.45f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x5C7CC0, 0x8C98C8, 0xD0A8B8, 0xFFC498, 0xFFE4A0), 5, 0.05f);
        Brush.Glow(sky, sun.X, sun.Y, 330 * U, 150 * U, 0xFFF0B0, 0.8f);
        Brush.Streaks(sky, e.Y(0.05f), e.Y(0.36f), new Ramp(0x9C98C8, 0xE8B0B0, 0xFFD8A8), 29, 0.42f, 1, 200 * U, 8 * U);
        Brush.Disc(sky, sun.X, sun.Y, 15 * U, 0xFFFFE0, 0xFFE8A0, 70 * U, 0.7f);
        var far = e.Sheet(0.04f);
        var fir = new Ramp(0x24385C, 0x3C5C68, 0x6C8C70, 0xC8C088);
        Brush.Slope(far, Brush.Ridge(hz - 9 * U, 17 * U, 150 * U, 7), hz + 4, fir.Through(0xE8B498, 0.4f), (_, _) => 0.44f, rng, 3, 7, 0.2f);
        var lake = e.Sheet(0.05f);
        Brush.Water(lake, new[] { sky, far }, hz + 2 * U, e.Y(0.60f), new Ramp(0xFFD8A0, 0xD8A8A8, 0x8890B8, 0x5C70A0), 5, 0.6f, 0.8f);
        Road(e, lake, hz, sun, new Ramp(0xF0A878, 0xFFD890, 0xFFFFE0), 13, 90, 0xFFFFE0);
        var land = e.Sheet(0.12f);
        var grass = new Ramp(0x1C3C38, 0x3C6440, 0x74943C, 0xC0C058, 0xFFF098);
        float Shore(float x) => hz + (26 - 20 * N.Smooth(0.46f, 0.98f, x / W) + 5 * MathF.Sin(x / (70 * U))) * U;
        Brush.Slope(land, Shore, H, grass, (x, y) => 0.50f + (N.F(x / (60 * U), y / (13 * U), 5, 3) - 0.5f) * 0.3f + 0.10f * MathF.Exp(-MathF.Pow((x - e.X(0.32f)) / (200 * U), 2)), rng, 3, 8, 0.1f);
        for (int i = 0; i < 46; i++) { float x = e.X(0.62f + 0.42f * R()); Brush.Spruce(land, x, Shore(x) + (4 + 6 * R()) * U, (26 + 22 * R()) * U, fir, toSun, i, 0); }
        // Red wooden houses with white corners.
        void Red(float x, float foot, float w, float h, int seed)
        {
            var wall = new Ramp(0x3C1420, 0x7C2424, 0xB84430, 0xE87848);
            for (int y = 0; y < h + w * 0.40f; y++)
            {
                float half = y < h ? w / 2 : (w / 2 + 4 * U) * (1 - (y - h) / (w * 0.40f));
                for (int xx = (int)-half; xx <= half; xx++) { float edge = half - MathF.Abs(xx); bool trim = y < h ? edge < 3 * U : edge < 4 * U; land.Set((int)x + xx, (int)foot - y, trim ? new Ramp(0xA88C94, 0xF4E4D0, 0xFFFFF0)[0.6f - xx / w * 0.3f] : wall[0.56f - xx / w * 0.30f + (((int)MathF.Abs(xx) % (int)(5 * U)) < 1 ? -0.14f : 0)]); }
            }
            foreach (var (wx, wy, d) in new[] { (-0.26f, 0.34f, false), (0.26f, 0.34f, false), (0f, 0f, true), (0f, 1.02f, false) })
                for (int yy = 0; yy < (d ? 27 : 14) * U; yy++) for (int xx = (int)(-7 * U); xx <= 7 * U; xx++) { bool frame = MathF.Abs(xx) > 5 * U || yy > (d ? 25 : 12) * U || !d && yy < 2 * U || !d && xx == 0; land.Set((int)(x + wx * w) + xx, (int)(foot - wy * h) - yy, frame ? Tone.Rgb(0xFCF0DC) : d ? new Ramp(0x244C48, 0x4C8C78)[0.5f] : Tone.Mix(Tone.Rgb(0xFFD890), Tone.Rgb(0x8CA8C0), yy / (20 * U))); }
        }
        Red(e.X(0.885f), e.Y(0.605f), 92 * U, 40 * U, 3); Red(e.X(0.715f), e.Y(0.565f), 62 * U, 28 * U, 5);
        Build.Fence(land, V(e.X(0.60f), e.Y(0.60f)), V(e.X(1.02f), e.Y(0.665f)), 13 * U, 17 * U, 15, 0.5f, 3);

        // The pole: green from top to bottom, two wreaths hanging from its arms, ribbons down to those who dance.
        var pole = V(e.X(0.525f), e.Y(0.735f));
        float tall = 224 * U;
        var green = new Ramp(0x143828, 0x2C6438, 0x5CA040, 0xB8DC68);
        var petals = new[] { new Ramp(0xB08C98, 0xFFF4F0, 0xFFFFFF), new Ramp(0x8C2450, 0xE85C80, 0xFFC0C0), new Ramp(0x3C489C, 0x6C80E0, 0xC0D0FF), new Ramp(0xC07818, 0xFFD040, 0xFFFFB0) };
        var ribbons = new uint[] { 0xE84C5C, 0xF8D050, 0x4C90E0, 0xF4F0E8, 0x60B860, 0xE88CC0 };
        var ring = new List<(float X, float Y, int I)>();
        for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12 + 0.26f; ring.Add((pole.X + MathF.Cos(a) * 158 * U, pole.Y + 6 * U + MathF.Sin(a) * 37 * U, i)); }
        void Ribbon(int i) { var (x, y, _) = ring[i]; var from = pole - V(0, tall * 0.965f); var hand = V(x, y - 40 * U * (0.72f + y / H * 0.4f)); for (float t = 0; t < 1; t += 0.0022f) { var p = V2.Lerp(from, hand, t) + V(0, 17 * U * 4 * t * (1 - t)); for (int q = 0; q < 2.2f * U; q++) land.Set((int)p.X, (int)p.Y + q, Hue(ribbons[i % 6])[0.62f + 0.2f * MathF.Sin(t * 24 + i)]); } }
        void Dance(bool behind) { foreach (var (x, y, i) in ring.Where(r => r.Y < pole.Y + 6 * U == behind).OrderBy(r => r.Y)) { Ribbon(i); float k = 0.90f * (0.72f + y / H * 0.4f); Person2(x, y, k, i); } }
        void Person2(float x, float y, float k, int i) { for (int yy = (int)(-3 * U); yy <= 3 * U; yy++) for (int xx = (int)(-15 * U); xx <= 15 * U; xx++) if (xx * xx / 225f + yy * yy / 9f < U * U) land.Tint((int)x + xx + (int)(5 * U), (int)y + yy, Tone.Rgb(0x203040), 0.34f); var f = new Figure(land, VillagerDb.SeededLook(50 + i, i % 2 == 0, (LifeStage)(1 + i % 5 / 4)), x, y - (i % 3 == 0 ? 3 * U : 0), k * U, toSun, 0.52f, 0xE0B090, 0.08f, left: y < pole.Y); if (i % 2 == 0) f.Walk(0.6f, cloak: false); else f.Side(wave: true); }
        Dance(true);
        for (int y = 0; y < tall; y++) { float half = (5 - y / tall * 1.6f) * U; for (int x = (int)-half; x <= half; x++) land.Set((int)pole.X + x, (int)pole.Y - y, green[0.46f - x / half * 0.24f + (N.H((int)(x / U), (int)(y / (2 * U)), 3) - 0.5f) * 0.5f]); }
        float arm = pole.Y - tall * 0.80f;
        for (int x = (int)(-58 * U); x <= 58 * U; x++) for (int y = (int)(-3.5f * U); y <= 3.5f * U; y++) land.Set((int)pole.X + x, (int)arm + y, green[0.50f - y / (8 * U) + (N.H((int)(x / (2 * U)), (int)(y / U), 5) - 0.5f) * 0.5f]);
        foreach (int q in new[] { -1, 1 })
        {
            var c = V(pole.X + q * 50 * U, arm + 27 * U);
            for (float a = 0; a < MathF.Tau; a += 0.012f) for (float d = 15; d < 22; d += 0.5f / U) land.Set((int)(c.X + MathF.Cos(a) * d * U), (int)(c.Y + MathF.Sin(a) * d * U), green[0.46f - MathF.Sin(a) * 0.14f - MathF.Cos(a) * 0.12f + (N.H((int)(a * 30), (int)d / 2, 7) - 0.5f) * 0.5f]);
            for (int i = 0; i < 13; i++) { float a = i * MathF.Tau / 13; Brush.Rose(land, c.X + MathF.Cos(a) * 18.5f * U, c.Y + MathF.Sin(a) * 18.5f * U, 3.4f * U, petals[i % 4], toSun, rng, 0.62f); }
        }
        for (int i = 0; i < 30; i++) Brush.Rose(land, pole.X + (i % 2 == 0 ? -1 : 1) * 2 * U, pole.Y - 20 * U - i * 6.6f * U, 3 * U, petals[i % 4], toSun, rng, 0.62f);
        for (int i = 0; i < 11; i++) { float a = i * MathF.Tau / 11; Brush.Rose(land, pole.X + MathF.Cos(a) * 8 * U, pole.Y - tall + MathF.Sin(a) * 6 * U, 4.4f * U, petals[i % 4], toSun, rng, 0.64f); }
        Dance(false);
        // Long tables with those who only watch.
        Crowd(land, e.X(0.66f), e.X(0.98f), x => e.Y(0.665f) + 7 * U * N.H((int)x, 2, 5), 34 * U, 13, 9, 0.52f, 0xE0B090, 0.1f);

        // Vesna plays, and has a wreath in her hair.
        var near = e.Sheet(0.45f);
        float k2 = 1.6f * U;
        var at = V(e.X(0.225f), e.Y(0.935f));
        foreach (float x in new[] { at.X, at.X + 52 * U }) for (int yy = (int)(-4 * U); yy <= 4 * U; yy++) for (int xx = (int)(-22 * U); xx <= 22 * U; xx++) if (xx * xx / 484f + yy * yy / 16f < U * U) near.Lay((int)x + xx + (int)(6 * U), (int)at.Y + yy, Tone.Rgb(0x1C3438), 0.36f);
        var she = new Figure(near, e.Friend ?? VillagerDb.SeededLook(31, true, (LifeStage)1), at.X + 52 * U, at.Y + 1 * U, k2, toSun, 0.52f, 0xE0B090, 0.04f, left: true);
        she.Side(); Fiddle(near, she, k2, -1);
        for (int i = 0; i < 7; i++) { var p = she.At(-6 + i * 2.1f, -49.5f - 2.0f * MathF.Sin(i / 6f * 3.14f)); Brush.Rose(near, p.X, p.Y, 2.1f * k2, petals[i % 4], toSun, rng, 0.64f); }
        new Figure(near, e.Look, at.X, at.Y, k2, toSun, 0.52f, 0xE0B090, 0.04f).Side(wave: true);
        e.Stir(new Falling(e, 40, new uint[] { 0xFFFFFF, 0xFFC0D0, 0xFFE8A0 }, 13, 14, 12, 3, true));
        e.Stir(new Motes(e, 60, 0, e.Y(0.4f), W, e.Y(0.95f), (_, _) => 0.8f, 0xFFF4B0));
        e.Stir(new Birds(e, 8, e.X(0.66f), e.Y(0.15f), 130 * U, 0x6C6484));

        var front = e.Sheet(1);
        var dark = new Ramp(0x0C2428, 0x1C4034, 0x3C6C38, 0x90A848);
        Verge(e, front, dark, toSun, (0.16f, 26), (0.70f, 34), 26, 52, 40, 0x102828, petals);
        // A birch leans in, with its thin branches.
        var birch = new Ramp(0x34343C, 0x9C948C, 0xECE0CC, 0xFFFFF0);
        for (int y = 0; y < H; y++) { float cx = e.X(0.965f) + MathF.Sin(y / (H * 0.9f) * 2) * -16 * U, half = (9 + 5 * y / (float)H) * U; for (int x = (int)-half; x <= half; x++) front.Set((int)cx + x, y, N.F(x / (9 * U), y / (3.2f * U), 5, 3) > 0.60f ? birch[0.06f] : birch[0.62f - x / half * 0.24f]); }
        for (int i = 0; i < 19; i++) { float x = e.X(0.80f + 0.22f * N.H(i, 1, 3)), l = (30 + 74 * N.H(i, 2, 3)) * U; Props.Line(front, V(x, -4), V(x - 7 * U, l), dark[0.4f], 1, 1); for (float t = 0.1f; t < 1; t += 0.022f) Brush.Leaf(front, x - 7 * U * t + (R() - 0.5f) * 15 * U, l * t, new Ramp(0x2C5430, 0x5C8C3C, 0xB0C858, 0xF4F098)[0.3f + 0.6f * R()], rng, 2.4f * U); }
    }

    static void WhiteVillage(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.40f);
        var light = V(-0.55f, -0.6f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1C64B8, 0x3488D0, 0x68B4E4, 0xACDCEC, 0xECF4E8), 5, 0.04f);
        Brush.Streaks(sky, e.Y(0.05f), e.Y(0.26f), new Ramp(0x8CC4E4, 0xD8ECF0, 0xFFFFFF), 23, 0.28f, 1, 190 * U, 5 * U);
        var far = e.Sheet(0.03f);
        Brush.Slope(far, x => hz + 3 * U - (34 * MathF.Exp(-MathF.Pow((x - e.X(0.16f)) / (90 * U), 2)) + 19 * MathF.Exp(-MathF.Pow((x - e.X(0.40f)) / (60 * U), 2))) * U * (0.8f + 0.4f * N.F(x / (30 * U), 1, 5, 3)), hz + 2, new Ramp(0x5C80B0, 0x90A8C4, 0xD0C8CC), (x, y) => 0.5f + (N.F(x / (16 * U), y / (12 * U), 5, 3) - 0.5f) * 0.5f, rng, 2, 5, 0.3f);
        var sea = e.Sheet(0.05f);
        Brush.Water(sea, new[] { sky, far }, hz + 1, H, new Ramp(0x78BCD8, 0x2C80BC, 0x145C9C, 0x0C3C78), 5, 0.8f, 0.4f, null, 0.9f);
        sea.Over(0, (int)hz, W, H, (x, y, was) => { float d = (y - hz) / (H - hz), w = N.F(x / ((26 + 90 * d) * U), y / ((1.6f + 9 * d) * U), 33, 3); return w > 0.64f ? was + (V3.One - was) * 0.24f : w < 0.37f ? was * 0.88f : was; });
        e.Stir(new Glitter(e, Enumerable.Range(0, 120).Select(_ => { float d = MathF.Pow(R(), 1.5f); return (e.X(0.24f) + (R() - 0.5f) * (240 + 300 * d) * U, hz + 3 * U + d * 170 * U); }), 0xFFFFFF, 1, 1.3f, 3));
        foreach (var (x, y, k) in new[] { (0.12f, 26f, 0.8f), (0.30f, 13f, 0.5f), (0.22f, 62f, 1.3f) }) SailBoat(sea, V(e.X(x), hz + y * U), k * U, new Ramp(0x4C3C5C, 0xB8B0B8, 0xFFFFFF), new Ramp(0xC0C8D8, 0xF8F4F0, 0xFFFFFF), 0.7f);

        // The cliff, dark red and grey in bands, and the village like snow all over the top of it.
        var cliff = e.Sheet(0.16f);
        float Top(float x) { float u = x / W; return hz + (174 - 214 * N.Smooth(0.34f, 1.0f, u)) * U + (N.V(x / (34 * U), 2, 5) - 0.5f) * 15 * U; }
        float Foot(float x) => e.Y(0.80f) + 100 * U * N.Smooth(0.42f, 0.62f, x / W);
        var rock = new Ramp(0x3C2434, 0x74484C, 0xB07C68, 0xE0B894, 0xFCE8C8);
        Brush.Rock(cliff, (int)e.X(0.33f), 0, W, H, (x, y) => y > Top(x) && y < Foot(x) && x > e.X(0.345f) + (y - Top(x)) * -0.05f, rock, (x, y) => 0.46f + 0.13f * MathF.Sin((y + 0.16f * x) / (13 * U)) - (y - Top(x)) / (700 * U), light, 5, 24 * U, 1.5f);
        for (int x = (int)e.X(0.33f); x < e.X(0.58f); x++) for (int y = 0; y < 4 * U; y++) if (N.V(x / (6 * U), y / 2f, 5) > 0.34f) cliff.Lay(x, (int)Foot(x) + y - 2, V3.One, 0.8f);
        var lime = new Ramp(0x7480AC, 0xB4BCD4, 0xF0ECE8, 0xFFFDF4, 0xFFFFFF);
        var dome = new Ramp(0x0C3474, 0x1C5CB0, 0x3C8CDC, 0x90CCF4);
        var paint = new[] { lime, lime, lime, new Ramp(0x9C7480, 0xE0B0A4, 0xFFDCC4, 0xFFF4E0), new Ramp(0xA08C74, 0xECD4A0, 0xFFF0C8, 0xFFFCEC), lime };
        void Cube(Sheet s, float x, float foot, float w, float h, int id, float k)
        {
            var r = paint[(int)(N.H(id, 9, 3) * 6) % 6];
            float deep = w * 0.34f, lift = 4 * k * U;
            // Its front in the light, its right side in blue shade, and a flat roof with a rim.
            for (int y = 0; y < h; y++) for (int xx = 0; xx < w; xx++) s.Set((int)x + xx, (int)foot - y, r[0.70f + y / h * 0.10f - xx / w * 0.06f + (N.V(xx / (7 * U), y / (7 * U), id) - 0.5f) * 0.06f]);
            for (int xx = 0; xx < deep; xx++) for (int y = 0; y < h; y++) s.Set((int)(x + w) + xx, (int)(foot - xx / deep * lift) - y, r[0.26f + y / h * 0.06f]);
            for (int y = 0; y < lift; y++) for (int xx = 0; xx < w; xx++) s.Set((int)(x + y / lift * deep) + xx, (int)(foot - h) - y, r[0.90f]);
            for (int xx = 0; xx < w; xx++) for (int y = 0; y < 2 * k * U; y++) s.Set((int)x + xx, (int)(foot - h) - y + (int)(2 * U), r[0.98f]);
            float dw = 4.6f * k * U, dh = 9.5f * k * U, dx = x + w * (0.2f + 0.5f * N.H(id, 1, 7));
            for (int y = 0; y < dh; y++) for (int xx = 0; xx < dw; xx++) if (y < dh - dw / 2 || MathF.Pow(xx - dw / 2, 2) + MathF.Pow(y - dh + dw / 2, 2) < dw * dw / 4) s.Set((int)dx + xx, (int)foot - y, dome[0.42f + (xx < 1 ? -0.2f : 0)]);
            for (int i = 0; i < 2; i++) { float wx = x + w * (0.12f + 0.6f * N.H(id, i + 3, 7)), wy = foot - h * (0.50f + 0.2f * i); if (wy - 4 * k * U < foot - h) continue; for (int y = 0; y < 4.4f * k * U; y++) for (int xx = 0; xx < 3.4f * k * U; xx++) s.Set((int)wx + xx, (int)wy - y, xx < 1 || y < 1 ? dome[0.7f] : new Ramp(0x1C3454, 0x3C6488)[0.4f]); }
            if (N.H(id, 6, 7) < 0.17f) { Dome(s, x + w * 0.55f, foot - h - 1 * U, w * 0.36f, w * 0.40f, dome, light, 0.56f, 7, id); for (int y = 0; y < 7 * k * U; y++) { s.Set((int)(x + w * 0.55f), (int)(foot - h - w * 0.40f) - y, V3.One); if ((int)y == (int)(4 * k * U)) for (int xx = (int)(-2 * k * U); xx <= 2 * k * U; xx++) s.Set((int)(x + w * 0.55f) + xx, (int)(foot - h - w * 0.40f) - y, V3.One); } }
        }
        foreach (var (x, t, i) in Enumerable.Range(0, 230).Select(n => (e.X(0.36f + 0.68f * N.H(n, 1, 11)), N.H(n, 2, 11), n)).OrderBy(p => Top(p.Item1) + p.Item2 * 128 * U))
        {
            float u = (x / W - 0.36f) / 0.64f, foot = Top(x) + (4 + t * (52 + 96 * u)) * U, k = 0.74f + 0.62f * t * (0.4f + u);
            Cube(cliff, x, foot, (17 + 15 * N.H(i, 3, 11)) * k * U, (14 + 12 * N.H(i, 4, 11)) * k * U, i, k);
            if (i % 7 == 0) Brush.Clump(cliff, x, foot, 8 * k * U, 6 * k * U, new Ramp(0x5C1450, 0xB82C80, 0xF064A8, 0xFFB0D0), light, rng, 1.4f * U);
        }
        // A mill at the very top.
        var ml = Build.Mill(cliff, e.X(0.885f), Top(e.X(0.885f)) + 10 * U, 58 * U, 0.66f, -1, 3, lime);
        e.Stir(Build.Sails(ml.X, ml.Y, 34 * U, new Ramp(0x4C3430, 0x9C7858, 0xE0C090), new Ramp(0xB8BCD0, 0xF4F0E8, 0xFFFFFF), 0.6f, 0.4f));

        // A terrace: steps, a little wall, pots, a table for two.
        var near = e.Sheet(0.42f);
        float ty = e.Y(0.835f);
        near.Each(0, (int)(ty - 26 * U), e.W, H, (x, y) =>
        {
            float v = (y - ty) / (H - ty);
            if (y < ty) return x > e.X(0.66f) ? null : y > ty - 25 * U + 3 * U * N.V(x / (30 * U), 1, 3) && x < e.X(0.645f) ? lime[0.42f + (y < ty - 19 * U ? 0.44f : 0) + (N.V(x / (12 * U), y / (8 * U), 5) - 0.5f) * 0.08f] : null;
            float z = 1 / (0.26f + v), a = (x - W / 2f) * z / (30 * U), b = z * 8;
            var cell = (X: MathF.Floor(a + 0.6f * N.V(MathF.Floor(b), 3, 5)), Y: MathF.Floor(b));
            float fx = a + 0.6f * N.V(MathF.Floor(b), 3, 5) - cell.X, fy = b - cell.Y;
            return fx < 0.10f || fy < 0.14f ? lime[0.86f] : new Ramp(0x6C5C6C, 0xA89490, 0xDCC8B0, 0xFFF0D4)[0.50f + (N.H((int)cell.X, (int)cell.Y, 5) - 0.5f) * 0.3f + 0.1f * (1 - v)];
        });
        // The gate with its bell at the right, blue door open.
        float gx = e.X(0.83f);
        near.Each((int)(gx - 78 * U), (int)e.Y(0.24f), W, (int)(ty + 14 * U), (x, y) =>
        {
            float dx = MathF.Abs(x - gx) / U, up = (ty + 14 * U - y) / U, top = dx < 34 ? 208 - MathF.Pow(dx / 34, 2) * 26 : 168 - (x < gx ? 0 : 0);
            if (up > top || x < gx - 58 * U) return null;
            if (dx < 27 && up < 104 + MathF.Sqrt(MathF.Max(0, 27 * 27 - dx * dx))) return null;
            float bell = up - 160; if (dx < 10 && bell is > 0 && bell < 20 + MathF.Sqrt(MathF.Max(0, 100 - dx * dx))) { float by = bell - 7; return by is > 0 and < 14 && dx < 6.5f - by * 0.28f ? Brass[0.6f - (x - gx) / (22 * U)] : null; }
            return lime[0.70f - (x - gx) / (320 * U) + (dx is > 27 and < 32 ? 0.12f : 0) + (up > top - 5 ? 0.16f : 0) + (N.V(x / (9 * U), y / (9 * U), 5) - 0.5f) * 0.06f];
        });
        for (int y = 0; y < 116 * U; y++) for (int x = 0; x < 17 * U; x++) near.Set((int)(gx - 27 * U) + x, (int)(ty + 13 * U - x * 0.24f) - y, dome[(x % (int)(6 * U)) < 1 ? 0.2f : 0.50f - x / (90 * U)]);
        Two(e, near, e.X(0.415f), e.Y(0.945f), U * 1.58f, light, 0.58f, 0x90C0E0, 0.03f, f => f.Side(), f => f.Side(wave: true), 32);
        void Pot(Sheet s, float x, float foot, float r, Ramp c, Ramp bloom) { for (int y = 0; y < r * 1.5f; y++) { float half = r * (0.62f + 0.34f * y / (r * 1.5f)) + (y > r * 1.25f ? 2 * U : 0); for (int xx = (int)-half; xx <= half; xx++) s.Set((int)x + xx, (int)foot - y, c[0.54f + xx / half * light.X * 0.4f + (y > r * 1.25f ? 0.14f : 0)]); } Brush.Clump(s, x, foot - r * 2.2f, r * 1.4f, r * 1.0f, new Ramp(0x1C4438, 0x3C7C48, 0x84B858), light, rng, 2.2f * U); for (int i = 0; i < 13; i++) Brush.Rose(s, x + (R() - 0.5f) * r * 2.5f, foot - r * (1.5f + 1.5f * R()), 2.6f * U, bloom, light, rng, 0.62f); }
        var clay = new Ramp(0x5C2C24, 0xA85838, 0xE09058, 0xFFD0A0);
        var geranium = new Ramp(0x8C1424, 0xE8343C, 0xFF9480);
        Pot(near, e.X(0.60f), e.Y(0.90f), 13 * U, clay, geranium); Pot(near, e.X(0.07f), e.Y(0.905f), 16 * U, new Ramp(0x1C4478, 0x3C80B8, 0x98D0E8), geranium); Pot(near, e.X(0.155f), e.Y(0.89f), 11 * U, clay, new Ramp(0xB0A0B0, 0xFFFFFF, 0xFFFFFF));
        Build.CatNapping(near, e.X(0.255f), ty - 22 * U, 1.0f * U, new Ramp(0x5C3018, 0xC87830, 0xF8B860), new Ramp(0xD0B8A0, 0xFFF4E0, 0xFFFFFF), new V3(-0.5f, -0.6f, 0.6f));

        // Bougainvillea all over the near corner.
        var front = e.Sheet(1);
        var pink = new Ramp(0x4C1048, 0x9C2070, 0xE84C98, 0xFF94BC, 0xFFD8E0);
        for (int i = 0; i < 62; i++) { float t = N.H(i, 1, 3), a = N.H(i, 2, 3), x = e.X(1.01f) - t * 250 * U * (1 - a * 0.7f), y = -10 * U + a * 168 * U * (1 - t * 0.5f); Brush.Clump(front, x, y, 25 * U, 17 * U, i % 6 == 0 ? new Ramp(0x0C2C24, 0x1C5434, 0x4C8C40, 0x9CC058) : pink, light, rng, 2.6f * U, 0.05f, 0.95f); }
        for (int i = 0; i < 9; i++) { float x = e.X(0.70f + 0.29f * N.H(i, 3, 5)), l = (90 + 74 * N.H(i, 4, 5)) * U; for (float t = 0.3f; t < 1; t += 0.05f) Brush.Clump(front, x + 9 * U * MathF.Sin(t * 4 + i), l * t, (12 - 7 * t) * U, (9 - 4 * t) * U, pink, light, rng, 2.4f * U); }
        e.Stir(new Falling(e, 26, new uint[] { 0xF064A8, 0xFF94BC }, 20, 9, 14, 3, true));
        e.Stir(new Birds(e, 9, e.X(0.36f), e.Y(0.16f), 140 * U, 0x5C7494));
    }

    static void RiverSteamer(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.575f);
        var sky = e.Sheet(0);
        Brush.Sky(sky, hz, new Ramp(0x1C2460, 0x44387C, 0x885088, 0xE07474, 0xFFAC68, 0xFFE094), 5, 0.05f);
        Brush.Stars(sky, e.Y(0.20f), 90, rng);
        Brush.Glow(sky, e.X(0.14f), hz - 6 * U, 300 * U, 130 * U, 0xFFE090, 0.8f);
        Brush.Streaks(sky, e.Y(0.10f), e.Y(0.50f), new Ramp(0x4C3C80, 0xA85888, 0xFF8C74, 0xFFD088), 29, 0.44f, 1, 210 * U, 9 * U);
        Brush.Moon(sky, e.X(0.44f), e.Y(0.12f), 11 * U, 0xFFF8E0, 0xE0B0C0, 50 * U, 0.5f, 0.45f, 0.5f);
        var far = e.Sheet(0.04f);
        var bush = new Ramp(0x1C1C44, 0x3C2C58, 0x74486C, 0xD08070);
        for (int row = 0; row < 2; row++) for (int i = 0; i < 46; i++) { float x = W * (i + R()) / 46f, s = (15 + 19 * R() - row * 5) * U; Brush.FarTree(far, x, hz + (1 + row * 2) * U, s, bush.Through(0xF09078, 0.3f - row * 0.2f), V(-0.5f, -0.5f), rng); }
        for (int x = 0; x < W; x++) for (int y = (int)(-5 * U); y < 4 * U; y++) far.Set(x, (int)hz + y, bush[0.3f]);

        var bend = e.Sheet(0.05f);
        Brush.Water(bend, new[] { sky, far }, hz + 3 * U, hz + 40 * U, new Ramp(0xFFC088, 0xE08C80, 0xA86080), 5, 0.6f, 0.8f, null, 0.92f);
        // She comes round the bend with every lamp lit: three decks, two black funnels, and the great red wheel behind.
        var ship = e.Sheet(0.10f);
        var white = new Ramp(0x4C4070, 0x9C80A0, 0xE8C8C0, 0xFFF0DC, 0xFFFFF8);
        var red = new Ramp(0x4C1030, 0x982838, 0xE04C40, 0xFF9468);
        var black = new Ramp(0x0C0C24, 0x28243C, 0x544858, 0xA88080);
        var warm = new Ramp(0xC06828, 0xFFB848, 0xFFE898, 0xFFFFE0);
        float sx = e.X(0.575f), wl = hz + 25 * U, k = 1.12f * U;
        var glow = new List<(float, float, float)>();
        void Box(float x0, float x1, float y0, float y1, Func<int, int, V3> c) { for (int y = (int)(wl - y1 * k); y < wl - y0 * k; y++) for (int x = (int)(sx + x0 * k); x < sx + x1 * k; x++) ship.Set(x, y, c(x, y)); }
        ship.Each((int)(sx - 190 * k), (int)(wl - 20 * k), (int)(sx + 170 * k), (int)wl + 1, (x, y) => { float u = (x - sx) / k, v = (wl - y) / k; return u < -176 + (14 - v) * 1.5f || v > 15 + MathF.Max(0, -u - 130) * 0.10f ? null : v < 4 ? red[0.44f] : v > 12.5f ? red[0.7f] : white[0.60f - (u + 180) / 900]; });
        for (int d = 0; d < 3; d++)
        {
            float y0 = 16 + d * 27, x0 = -140 + d * 21, x1 = 142 - d * 13;
            // The lit wall with doors and windows, the rail and the thin posts before it, and the deck over it.
            Box(x0 + 9, x1 - 6, y0, y0 + 23, (x, y) => { float u = (x - sx) / k + 400, v = (wl - y) / k - y0, w = u % 13; return w is > 2.4f and < 10 && v is > 4 and < 18.5f ? (MathF.Abs(w - 6.2f) < 0.5f ? white[0.3f] : warm[0.58f + 0.2f * N.H((int)(u / 13), d, 5) - MathF.Abs(w - 6.2f) * 0.04f]) : white[0.25f + 0.06f * MathF.Sin(w) + 0.10f * v / 23]; });
            Box(x0, x1, y0 + 23, y0 + 27, (_, y) => (wl - y) / k - y0 > 25.4f ? red[0.72f] : white[0.86f]);
            for (float x = x0; x <= x1; x += 13) { Box(x, x + 1.4f, y0, y0 + 23, (_, _) => white[0.62f]); if ((int)((x - x0) / 13) % 2 == 0) glow.Add((sx + (x + 6) * k, wl - (y0 + 20) * k, 9 * U)); for (float a = 0; a < 3.14f; a += 0.1f) ship.Set((int)(sx + (x + 7 - MathF.Cos(a) * 6) * k), (int)(wl - (y0 + 19 + MathF.Sin(a) * 4) * k), white[0.9f]); }
            Box(x0, x1, y0 + 8, y0 + 9, (_, _) => white[0.78f]); for (float x = x0; x < x1; x += 3.2f) Box(x, x + 0.9f, y0, y0 + 8, (_, _) => white[0.52f]);
        }
        for (int i = 0; i < 26; i++) { float x = -110 + i * 9.2f + 4 * R(); int d = i % 3; if (x < -110 + d * 21 || x > 130 - d * 13) continue; float py = 16 + d * 27; var c = Hue(new[] { 0x4C5C98u, 0xC04858u, 0xE0B050u, 0x4C8870u, 0x8C5C98u }[i % 5]); Box(x, x + 4.6f, py + 2, py + 11, (_, _) => c[0.36f]); Box(x + 1, x + 3.8f, py + 11, py + 14.6f, (_, y) => (wl - y) / k - py > 13 ? Tone.Rgb(0x3C2024) : Tone.Rgb(0xD89C80)); }
        // The pilot's house and the funnels with their crowns.
        Box(-62, -30, 97, 121, (x, y) => { float u = (x - sx) / k + 62, v = (wl - y) / k - 97; return v is > 8 and < 20 && u % 8 > 1.4f ? warm[0.6f] : white[0.7f]; }); Box(-65, -27, 121, 124, (_, _) => red[0.7f]);
        Dome(ship, sx - 46 * k, wl - 124 * k, 15 * k, 9 * k, red, V(-0.5f, -0.5f), 0.5f, 7);
        foreach (float fx in new[] { -84f, -2f }) { Box(fx, fx + 13, 97, 172, (x, _) => black[0.60f - (x - sx - fx * k) / (13 * k) * 0.5f]); Box(fx, fx + 13, 146, 152, (_, _) => red[0.6f]); for (int i = 0; i < 9; i++) { float a = (i - 4) / 4f; Brush.Beam(ship, V(sx + (fx + 6.5f + a * 6) * k, wl - 171 * k), V(sx + (fx + 6.5f + a * 12) * k, wl - 183 * k), 2.6f * k, black, 0.5f - a * 0.2f, 1, i); } e.Stir(new Smoke(e, sx + (fx + 6.5f) * k, wl - 184 * k, 0x7C5C80, 90, 46, 6, 34, 0.36f, 18)); }
        Props.Line(ship, V(sx - 78 * k, wl - 160 * k), V(sx + 4 * k, wl - 160 * k), black[0.5f], 1, 1.4f);
        // Its wheel turns.
        var wc = V(sx + 160 * k, wl - 24 * k);
        float wr = 37 * k;
        int size = (int)(wr * 2) + 8;
        var frames = new Microsoft.Xna.Framework.Color[10][];
        Parallel.For(0, 10, Easel.Hands, f =>
        {
            var px = frames[f] = new Microsoft.Xna.Framework.Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f, dy = y - size / 2f, d = MathF.Sqrt(dx * dx + dy * dy) / wr, a = MathF.Atan2(dy, dx) - f / 10f * MathF.Tau / 12, sp12 = a / (MathF.Tau / 12), off = MathF.Abs(sp12 - MathF.Round(sp12)) * d * wr * MathF.Tau / 12;
                if (d > 1.04f || y + wc.Y - size / 2f > wl) continue;
                V3? c = d > 0.80f && off < 5 * k ? red[0.74f - dy / wr * 0.2f] : MathF.Abs(d - 0.80f) < 0.035f || MathF.Abs(d - 0.52f) < 0.03f ? red[0.46f] : off < 1.4f * k ? red[0.58f] : d < 0.12f ? Brass[0.6f] : null;
                if (c is { } q) px[y * size + x] = new((byte)(Math.Clamp(q.X, 0, 1) * 255), (byte)(Math.Clamp(q.Y, 0, 1) * 255), (byte)(Math.Clamp(q.Z, 0, 1) * 255));
            }
        });
        e.Stir(new Frames(wc.X - size / 2f, wc.Y - size / 2f, size, size, frames, 14));
        for (int y = 0; y < size * 0.8f; y++) for (int x = 0; x < wr * 2; x++) { float dx = x - wr, dy = y - wr; if (dx * dx + dy * dy < wr * wr && wc.Y - wr + y < wl) ship.Set((int)(wc.X - wr) + x, (int)(wc.Y - wr) + y, black[0.16f]); }
        e.Stir(new Splash(e, Enumerable.Range(0, 34).Select(_ => (wc.X + (R() - 0.2f) * wr * 1.7f, wl + 5 * U * R())), 30, 0xFFE8E0));
        e.Stir(new Bunting(e, sx - 178 * k, wl - 26 * k, sx - 46 * k, wl - 132 * k, 9 * U, 13, 6 * U, 0xE04858, 0xF8D060, 0x5890D8, 0xF8F0E0)); e.Stir(new Bunting(e, sx + 4 * k, wl - 160 * k, sx + 150 * k, wl - 62 * k, 11 * U, 14, 6 * U, 0xE04858, 0xF8D060, 0x5890D8, 0xF8F0E0));
        glow.Add((sx, wl - 50 * k, 170 * U));
        e.Stir(new Flicker(glow, 0xFFC060, 0.13f, 0.1f, 1.6f));

        var river = e.Sheet(0.11f);
        Brush.Water(river, new[] { sky, far, ship }, wl, H, new Ramp(0xF0A078, 0xA86080, 0x54447C, 0x24285C), 5, 0.9f, 0.86f, null, 0.92f);
        Road(e, river, wl, V(e.X(0.14f), hz), new Ramp(0xE07C68, 0xFFB070, 0xFFE8A0), 26, 110, 0xFFF0B8, 0, 0.4f);
        for (int x = (int)(sx - 186 * k); x < sx + 240 * k; x++) for (int y = 0; y < 5 * U; y++) if (N.V(x / (7 * U), y / 1.6f, 5) > (x > sx + 130 * k || x < sx - 160 * k ? 0.3f : 0.62f)) river.Lay(x, (int)wl + y, Tone.Rgb(0xFFF0E0), 0.8f);

        // The landing where they're waiting for her.
        var near = e.Sheet(0.45f);
        var plank = new Ramp(0x140E2C, 0x3C2840, 0x7C5054, 0xC8846C, 0xFFCC98);
        float jy = e.Y(0.865f);
        foreach (float x in new[] { 0.02f, 0.20f, 0.385f }) Brush.Beam(near, V(e.X(x), jy - 30 * U), V(e.X(x), H + 8 * U), 10 * U, plank, 0.38f, -1, (int)(x * 99));
        Build.Poly(near, (x, y) => { float v = (y - jy) / (24 * U); int b = (int)MathF.Floor((x + v * 20 * U) / (16 * U)); return plank[0.56f + (N.H(b, 3, 5) - 0.5f) * 0.2f - ((x + v * 20 * U + 900 * U) / (16 * U) % 1 < 0.08f ? 0.24f : 0)]; }, V(-10, jy - 6 * U), V(e.X(0.425f), jy - 6 * U), V(e.X(0.405f), jy + 20 * U), V(-10, jy + 20 * U));
        for (int x = 0; x < e.X(0.405f); x++) for (int y = 0; y < 8 * U; y++) near.Set(x, (int)(jy + 20 * U) + y, plank[0.26f]);
        Two(e, near, e.X(0.205f), jy + 10 * U, U * 1.58f, V(0.5f, -0.4f), 0.50f, 0x44306C, 0.10f, f => f.Side(), f => f.Stand(pack: false), 30);
        for (int y = 0; y < 20 * U; y++) for (int x = 0; x < 30 * U; x++) near.Set((int)e.X(0.105f) + x, (int)(jy + 8 * U) - y, MathF.Abs(x - 7 * U) < 1.4f * U || MathF.Abs(x - 23 * U) < 1.4f * U ? Brass[0.5f] : Hue(0x8C4838)[0.44f + (y > 17 * U ? 0.2f : 0)]);
        var lamp = Build.LampPost(near, e.X(0.375f), jy + 8 * U, 104 * U, 0.40f);
        e.Stir(new Flicker(new[] { (lamp.X, lamp.Y, 16 * U), (lamp.X, lamp.Y, 80 * U) }, 0xFFC868, 0.24f, 0.12f, 2));

        // Hanging moss and reeds.
        var front = e.Sheet(1);
        var dark = new Ramp(0x080A24, 0x181A40, 0x382C58, 0x84506C);
        Oak(e, front, V(e.X(1.0f), H + 20 * U), 410 * U, dark, dark, rng, V(-0.6f, 0.1f), 1.1f, -1, 0.9f, 0.1f);
        for (int i = 0; i < 40; i++) { float x = e.X(0.62f + 0.42f * R()), y0 = e.Y(0.02f + 0.13f * R()), l = (26 + 70 * R()) * U; for (float t = 0; t < 1; t += 0.6f / l) for (int xx = 0; xx < (1 - t) * 5 * U * (0.6f + 0.4f * MathF.Sin(t * 20 + i)); xx++) front.Set((int)(x + 4 * U * MathF.Sin(t * 3 + i)) + xx, (int)(y0 + t * l), dark[0.42f - t * 0.1f + (xx == 0 ? 0.18f : 0)]); }
        for (int i = 0; i < 90; i++) { float x = i % 3 == 0 ? e.X(-0.01f + 0.10f * R()) : e.X(0.72f + 0.30f * R()), h = (46 + 60 * R()) * U; Brush.Blade(front, x, H + 6 * U, h, (R() - 0.5f) * 0.5f, dark, 0.34f + 0.3f * R()); if (i % 4 == 0) for (int y = 0; y < 13 * U; y++) for (int xx = (int)(-2 * U); xx <= 2 * U; xx++) front.Set((int)x + xx, (int)(H - h * 0.92f) - y, new Ramp(0x1C1028, 0x54303C)[0.5f - xx / (5 * U)]); }
        e.Stir(new Fireflies(e, 34, 0, e.Y(0.60f), W, e.Y(0.98f), 0xFFF8A0, 0xE0D060, 7));
    }

    static void BlueGrotto(Easel e)
    {
        float U = e.U;
        int W = e.W, H = e.H;
        var rng = e.Rng;
        float R() => (float)rng.NextDouble();
        float hz = e.Y(0.545f);
        var gate = V(e.X(0.715f), hz + 2 * U);
        // Daylight comes in low, through one small opening, and from under the water.
        var sky = e.Sheet(0);
        sky.Each(0, 0, W, H, (x, y) => Tone.Mix(Tone.Rgb(0xFFFFF0), Tone.Rgb(0x90D8F0), Math.Clamp((hz - y) / (60 * U), 0, 1)));
        var rock = new Ramp(0x040C2C, 0x0C2454, 0x1C4C84, 0x3C88B8, 0x90DCE8, 0xF0FFFC);
        var cave = e.Sheet(0.12f);
        bool Open(float x, float y) => MathF.Pow((x - gate.X) / (62 * U), 2) + MathF.Pow((y - gate.Y) / (47 * U), 2) + (N.F(x / (13 * U), y / (13 * U), 5, 3) - 0.5f) * 0.5f < 1;
        float Net(float x, float y, int seed) { float a = N.F(x / (26 * U) + 0.7f * N.V(y / (20 * U), 1, seed), y / (13 * U), seed, 3); return MathF.Pow(MathF.Max(0, 1 - MathF.Abs(a - 0.5f) * 14), 2); }
        Brush.Rock(cave, 0, 0, W, (int)hz + 4, (x, y) => !Open(x, y), rock, (x, y) =>
        {
            float d = MathF.Sqrt(MathF.Pow((x - gate.X) / (330 * U), 2) + MathF.Pow((y - gate.Y) / (250 * U), 2));
            return 0.20f + 0.44f * MathF.Exp(-d * d * 2.6f) + 0.30f * N.Smooth(hz - 120 * U, hz, y) + 0.24f * Net(x, y, 7) * N.Smooth(e.Y(-0.1f), hz, y);
        }, V(0.2f, 0.7f), 5, 30 * U, 1.5f);
        // Stone hanging down from above.
        for (int i = 0; i < 24; i++) { float x = e.X(N.H(i, 1, 9)), l = (22 + 74 * MathF.Pow(N.H(i, 2, 9), 2)) * U, w = (5 + 9 * N.H(i, 3, 9)) * U, y0 = e.Y(0.10f + 0.12f * N.H(i, 4, 9)); if (MathF.Abs(x - gate.X) < 60 * U) l *= 0.5f; for (int y = 0; y < l; y++) { float half = w * MathF.Pow(1 - y / l, 0.8f); for (int xx = (int)-half; xx <= half; xx++) cave.Set((int)x + xx, (int)y0 + y, rock[0.24f + y / l * 0.28f + xx / (half + 1) * 0.14f * MathF.Sign(gate.X - x) + (N.V(xx / (3 * U), y / (9 * U), i) - 0.5f) * 0.14f]); } if (i % 3 == 0) e.Stir(new Rings(e, new[] { (x, hz + (24 + 60 * N.H(i, 5, 9)) * U, 9 * U) }, 0xE0FFFF, 3.5f + 2 * N.H(i, 6, 9))); }

        // The water shines by itself: brightest by the way in, with a net of light all through it.
        var water = e.Sheet(0.14f);
        var glow = new Ramp(0x042C74, 0x0454B4, 0x088CE4, 0x30C4FC, 0x98F4FF, 0xFFFFFF);
        water.Each(0, (int)hz, W, H, (x, y) =>
        {
            float d = (y - hz) / (H - hz), z = 1 / (0.12f + d), wx = (x - W / 2f) * z / (90 * U), near0 = MathF.Exp(-MathF.Pow((x - gate.X - d * -170 * U) / ((70 + 330 * d) * U), 2));
            float net = MathF.Abs(N.F(wx * 3.4f, z * 3.6f, 9, 3) - 0.5f), t = 0.34f + 0.36f * near0 * (1 - d * 0.42f) + (net < 0.03f ? 0.24f : net < 0.06f ? 0.11f : 0) - d * 0.10f;
            float wave = N.F(x / ((22 + 90 * d) * U), y / ((1.5f + 8 * d) * U), 33, 3);
            t += 0.5f * MathF.Exp(-MathF.Pow((x - gate.X) / (52 * U), 2)) * N.Smooth(0.16f, 0, d);
            return glow[t + (wave > 0.64f ? 0.08f : wave < 0.35f ? -0.08f : 0)];
        });
        e.Stir(new Glitter(e, Enumerable.Range(0, 170).Select(_ => { float d = MathF.Pow(R(), 1.3f); return (gate.X - d * 170 * U + (R() - 0.5f) * (120 + 620 * d) * U, hz + 2 * U + d * (H - hz) * 0.94f); }), 0xF0FFFF, 1, 1.5f, 3));
        e.Stir(new Glitter(e, Enumerable.Range(0, 70).Select(_ => (e.X(R()), hz - 110 * U * R())), 0x90F0FF, 0.6f, 0.8f, 2));
        e.Stir(new Flicker(new[] { (gate.X, gate.Y - 10 * U, 60 * U), (gate.X, gate.Y, 150 * U) }, 0xD0F8FF, 0.24f, 0.1f, 1.2f));
        water.Over((x, y, was) => was);
        cave.Over((x, y, was) => { float d = MathF.Sqrt(MathF.Pow((x - gate.X) / (120 * U), 2) + MathF.Pow((y - gate.Y) / (80 * U), 2)); return was + (Tone.Rgb(0xD8FCFF) - was) * 0.34f * MathF.Max(0, 1 - d); });

        // Their boat floats on light; everything on it is lit from below.
        var boat = e.Sheet(0.40f);
        var hull = new Ramp(0x0C1840, 0x2C3C74, 0x5C88B4, 0xB0F0F8);
        var wood = new Ramp(0x101438, 0x3C3058, 0x7C6880, 0xC8C0C0);
        var at = V(e.X(0.41f), e.Y(0.80f));
        for (int y = 0; y < 15 * U; y++) for (int x = (int)(-112 * U); x < 112 * U; x++) { float q = x * x / (12544 * U * U) + MathF.Pow((y - 5 * U) / (12 * U), 2); if (q < 1) water.Lay((int)at.X + x, (int)(at.Y + 14 * U) + y, glow[0.10f], 0.66f * (1 - q * 0.4f)); }
        RowBoat(boat, at, 102 * U, hull, wood, 0.34f);
        var below = V(0.35f, 0.75f);
        if (e.Friend is { } friend) new Figure(boat, friend, at.X + 38 * U, at.Y - 6 * U, U * 1.5f, V(0.3f, 0.6f), 0.46f, 0x1060B0, 0.20f, left: true).Sit();
        new Figure(boat, e.Look, at.X - 26 * U, at.Y - 6 * U, U * 1.5f, below, 0.46f, 0x1060B0, 0.20f).Sit();
        RowBoatSide(boat, at, 102 * U, hull, 0.40f);
        for (int x = (int)(-88 * U); x <= 88 * U; x++) for (int y = 0; y < 2 * U; y++) boat.Lay((int)at.X + x, (int)(at.Y + 13 * U - 4 * U * MathF.Pow(x / (88 * U), 4)) - y, glow[0.86f], 0.7f);
        Brush.Beam(boat, at + V(-46 * U, -13 * U), at + V(-120 * U, 21 * U), 3.4f * U, wood, 0.6f, 1, 3);
        for (int y = (int)(-5 * U); y <= 5 * U; y++) for (int x = (int)(-13 * U); x <= 13 * U; x++) if (x * x / (169 * U * U) + y * y / (25 * U * U) < 1) boat.Set((int)(at.X - 129 * U) + x, (int)(at.Y + 25 * U + x * -0.45f) + y, wood[0.7f]);
        e.Stir(new Rings(e, new[] { (at.X - 130 * U, at.Y + 28 * U, 24 * U), (at.X + 96 * U, at.Y + 10 * U, 16 * U) }, 0xE0FFFF, 2.8f));
        // A starfish and shells on the ledge, fishes in the light.
        for (int i = 0; i < 22; i++) { float x = e.X(0.56f + 0.40f * R()), y = e.Y(0.68f + 0.24f * R()); int s = i % 3 == 0 ? -1 : 1; for (int yy = (int)(-2 * U); yy <= 2 * U; yy++) for (int xx = (int)(-6 * U); xx <= 6 * U; xx++) if (xx * xx / 24f + yy * yy / 3f < U * U || xx * s < -4 * U && MathF.Abs(yy) < MathF.Abs(xx) - 3.4f * U) water.Lay((int)x + xx, (int)y + yy, glow[0.06f], 0.55f); }

        var front = e.Sheet(1);
        var dark = new Ramp(0x02061C, 0x081638, 0x143460, 0x2C70A0, 0x80D8EC);
        float Side(float y) => (58 + 54 * MathF.Pow(MathF.Abs(y / H - 0.52f) * 2, 1.7f)) * U + 20 * U * N.F(y / (30 * U), 1, 5, 3);
        float Roof(float x) => (24 + 60 * MathF.Pow(MathF.Abs(x / W - 0.5f) * 2, 2)) * U + 24 * U * N.F(x / (26 * U), 1, 8, 3);
        float Ledge(float x) => H - (10 + 66 * MathF.Pow(MathF.Abs(x / W - 0.52f) * 2, 2.4f)) * U - 14 * U * N.F(x / (22 * U), 1, 11, 3);
        Brush.Rock(front, 0, 0, W, H, (x, y) => x < Side(y) - 24 * U || x > W - Side(y) * 0.8f + 24 * U || y < Roof(x) || y > Ledge(x), dark, (x, y) => 0.20f + 0.32f * MathF.Exp(-MathF.Max(0, MathF.Min(MathF.Min(Side(y) - 24 * U - x < 0 ? 999 : Side(y) - 24 * U - x, y < Roof(x) ? Roof(x) - y : 999), y > Ledge(x) ? y - Ledge(x) : 999)) / (13 * U)), V(0.3f, 0.6f), 9, 26 * U, 1.4f);
        foreach (var (x, y, c) in new[] { (0.865f, 0.925f, 0xF08048u), (0.12f, 0.945f, 0xE85C78u) }) for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5 - 1.2f; for (float t = 0; t < 1; t += 0.03f) { float w = (1 - t * 0.7f) * 4.4f * U; for (float q = -w; q <= w; q += 0.5f) front.Set((int)(e.X(x) + MathF.Cos(a) * t * 15 * U - MathF.Sin(a) * q), (int)(e.Y(y) + (MathF.Sin(a) * t * 15 * U + MathF.Cos(a) * q) * 0.72f), Hue(c)[0.52f + q / w * 0.14f + ((int)(t * 9) % 2 == 0 && MathF.Abs(q) < 1 ? 0.2f : 0)]); } }
    }
}
