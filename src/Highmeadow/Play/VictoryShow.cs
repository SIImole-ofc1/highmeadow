using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>What a boss's fall is about: who fell, in which colours, and how it's told.</summary>
/// <param name="Size">How big a fight it was, see <see cref="Victories"/>.</param>
/// <param name="Holds">The game stands still for it (otherwise it plays over the game).</param>
/// <param name="Speaks">The boss has some last words, and gets the time for them.</param>
/// <param name="Words">What became of it.</param>
public sealed record FallTale(int Size, bool Holds, bool Speaks, Color Main, Color Bright, string Title, string Epithet, string Words, string Verdict, string Tale);

/// <summary>
/// A boss's last moment, as it's seen on the screen. The world stands still, drawn in ink on old paper, with one red stroke
/// through the boss. Light breaks out of it, crack by crack, each with a splash of the world's own colours; then it bursts,
/// and the colours run back over everything. What follows goes by how big a fight it was: a ribbon of silk with its name
/// and a paper tag with a seal, or, for the greatest, a pillar of light, golden leaves, and VICTORY between laurels.
/// </summary>
public sealed class VictoryShow : IDisposable
{
    /// <summary>What every fall needs from its first moment on: painted once, while the first boss is still up.</summary>
    sealed class Kit
    {
        public readonly Print Ray = new(VictoryArt.Ray, ahead: true), Stroke = new(() => VictoryArt.Stroke(230, 44, 2), ahead: true), Spike = new(VictoryArt.Spike, ahead: true);
    }

    static Kit? _kit;
    public static void Ahead() => _kit ??= new Kit();

    struct Beam { public float Angle, Long, Wide, Turn, At; }
    struct Leaf { public Vector2 P; public float Fall, Phase, Turn, Life; public int Size; public Color C; }
    struct Spark { public float X, Y, V, Life, Max; public int Size; public Color C; }

    static readonly Color Ink = Hex(0x23120D), Red = Hex(0xB4141C), Gilt = Hex(0xFFD884);
    static readonly Color[] Gold = { Hex(0xFFF3B4), Hex(0xF2CA5A), Hex(0xE0A63A), Hex(0xC98E2A), Hex(0xD8702E) };

    public readonly FallTale Of;
    readonly Random _rng = new();
    readonly List<Beam> _beams = new();
    readonly List<Leaf> _leaves = new();
    readonly List<Spark> _sparks = new();
    readonly Print[] _letters = Array.Empty<Print>();
    readonly Print? _laurel, _sun, _over, _ribbon, _seal, _verdict;
    readonly int _verdictLine, _tagWide;
    float _leafWait;

    /// <summary>Seconds since the last blow.</summary>
    public float T { get; private set; }
    /// <summary>How long everything stands still, when it bursts, and when the world has come to itself again.</summary>
    public readonly float Freeze, BurstAt, Calm;
    public readonly int Cracks;
    /// <summary>VICTORY: for the greatest, if there's nobody to be kept waiting by it.</summary>
    public bool Sings => Of.Holds && Of.Size >= Victories.Legend;
    public float LettersAt => BurstAt + 0.75f;
    /// <summary>When the storybook may be opened.</summary>
    /// <remarks>The sword in it falls on the last chord of the horns: 1.46 seconds after it opens.</remarks>
    public float BookAt => FanfareAt + (Sings ? 3.70f : 2.34f) - VsCard.Strike;
    /// <summary>The horns: for VICTORY, their first long chord is there when the last of its letters is.</summary>
    public float FanfareAt => Sings ? LettersAt + 0.24f : BurstAt + 0.22f;
    public const float LetterGap = 0.085f;
    /// <summary>The ribbon with its name (and nothing more than that when the storybook tells the tale).</summary>
    public bool Tagged => !Of.Holds;
    public float RibbonAt => BurstAt + 0.30f;
    public float RibbonGone => BurstAt + 5.4f;
    public bool Over => Tagged && T > RibbonGone;

    public VictoryShow(FallTale of, int vw, int vh)
    {
        Of = of;
        Ahead();
        (Freeze, BurstAt, Calm, Cracks) =
            !of.Holds ? of.Size == Victories.Good ? (0.20f, 0.95f, 1.45f, 2) : (0.20f, 1.45f, 1.95f, 2 + of.Size)
            : of.Size == Victories.Great ? (0.35f, 1.80f, 2.5f, 4)
            : of.Speaks ? (0.50f, 3.40f, 4.2f, 7) : (0.50f, 2.20f, 3.0f, 5);
        if (Sings)
        {
            int px = Lettering.Fit("VICTORY", (int)(vw * 0.575f), (int)(vh * 0.235f), 24);
            _letters = "VICTORY".Select(ch => new Print(() => Storybook.Crop(Lettering.Paint(ch.ToString(), px, Lettering.BigGold).Picture))).ToArray();
            _laurel = new Print(() => VictoryArt.Laurel((int)(vh * 0.50f) / 2 * 2));
            _sun = new Print(() => VictoryArt.Sunburst((int)(vh * 1.5f) / 2 * 2, 26));
            string over = $"over {of.Title}, {of.Epithet}";
            // (No wider than there's room for between the feet of the laurels.)
            int room = (int)Math.Min(vw * 0.74f, Lettering.Measure("VICTORY", px) * 1.06f);
            _over = new Print(() => Lettering.Paint(over, Lettering.Fit(over, room, (int)(vh * 0.066f), 10), Lettering.Cream).Picture);
        }
        if (Tagged)
        {
            string name = $"{of.Title} is beaten!";
            int px = Lettering.Fit(name, (int)(vw * 0.39f), Math.Clamp((int)(vh * 0.088f), 16, 34), 12);
            _ribbon = new Print(() => VictoryArt.Ribbon(name, px, px * 2 / 5));
            _seal = new Print(() => VictoryArt.Seal(0.42f, of.Size >= Victories.Legend));
            _tagWide = Math.Clamp(VictoryArt.RibbonMiddle(name, px) - 8, 190, 250);
            int small = Lettering.Fit(of.Verdict, _tagWide - 20, 15, 10);
            _verdictLine = Lettering.Paint(" ", small, Lettering.Blood).Line;
            _verdict = new Print(() => Lettering.Paint(of.Verdict, small, Lettering.Blood).Picture);
        }
    }

    IEnumerable<Print> Prints => _letters.Concat(new[] { _laurel, _sun, _over, _ribbon, _seal, _verdict }.OfType<Print>());

    public void Dispose()
    {
        foreach (var p in Prints) p.Dispose();
    }

    // ───────────────────────── Time ─────────────────────────

    /// <summary>When each crack opens: closer and closer together.</summary>
    public float CrackAt(int i)
    {
        float from = Freeze + 0.10f, to = BurstAt - 0.46f, u = Cracks < 2 ? 0 : i / (Cracks - 1f);
        return from + (to - from) * (1 - MathF.Pow(1 - u, 1.45f));
    }

    /// <summary>When everything's drawn in, just before it bursts.</summary>
    public float GatherAt => BurstAt - (Of.Size == Victories.Good ? 0.30f : 0.42f);

    /// <summary>How fast the world goes meanwhile.</summary>
    public float Pace => T < Freeze ? 0.004f : T < BurstAt ? 0.14f : T < Calm ? 0.30f + 0.70f * Smooth((T - BurstAt) / (Calm - BurstAt)) : 1;

    /// <summary>How far the light has eaten its way out of it: 0 to 1.</summary>
    public float Glow
    {
        get
        {
            float g = 0;
            for (int i = 0; i < Cracks; i++)
            {
                float q = T - CrackAt(i);
                if (q >= 0) g = (i + 1f) / Cracks * 0.55f + 0.45f * MathF.Exp(-q * 9);
            }
            return T < BurstAt ? Math.Min(1, g + 0.8f * Smooth((T - GatherAt) / (BurstAt - GatherAt))) : 0;
        }
    }

    /// <summary>How close the camera is to it.</summary>
    public float Zoom
    {
        get
        {
            if (!Of.Holds) return 1;
            float far = Of.Size >= Victories.Legend ? 0.8f : 0.5f;
            if (T < BurstAt) return 1 + far * (0.55f * EaseOut((T - 0.04f) / 0.30f) + 0.45f * Smooth((T - Freeze) / (BurstAt - Freeze)));
            return 1 + far * (1 - EaseOut((T - BurstAt) / 0.24f));
        }
    }

    /// <summary>How much of the world is ink, how far its colours have run back over it from where the boss stands, and how hard their edge beats.</summary>
    public (float Amount, float Radius, float Wave) World
    {
        get
        {
            const float over = 0.72f;
            if (T >= BurstAt + over) return default;
            if (T >= BurstAt)
            {
                float b = (T - BurstAt) / over;
                return (1, 0.03f + 2.5f * MathF.Pow(b, 0.8f), 1 - b * 0.65f);
            }
            float r = 0, wave = 0;
            for (int i = 0; i < Cracks; i++)
            {
                float q = T - CrackAt(i);
                if (q < 0) break;
                float from = i == 0 ? 0 : 0.05f + 0.16f * i / Cracks, to = 0.05f + 0.16f * (i + 1) / Cracks;
                r = from + (to - from) * EaseOut(q / 0.10f) + 0.035f * MathF.Exp(-q * 8) * MathF.Sin(Math.Min(q * 26, 9));
                wave = 0.30f * MathF.Exp(-q * 7);
            }
            float gather = Smooth((T - GatherAt) / (BurstAt - GatherAt - 0.03f));
            return (1, MathHelper.Lerp(r, 0.03f, gather), wave);
        }
    }

    /// <summary>Straight on to a later moment, without what's between.</summary>
    public void SkipTo(float when)
    {
        for (int i = 0; i < Cracks; i++)
            if (T < CrackAt(i) && when >= CrackAt(i)) Crack(i);
        T = Math.Max(T, when);
    }

    /// <summary>Moves on by this many seconds of real time.</summary>
    public void Update(float dt, int vw, int vh)
    {
        float before = T;
        T += dt;
        for (int i = 0; i < Cracks; i++)
            if (before < CrackAt(i) && T >= CrackAt(i)) Crack(i);
        bool burst = before < BurstAt && T >= BurstAt;
        // Golden leaves come down over it: a few for a good fight, a whole wood of them for a great one.
        int all = Of.Size switch { Victories.Legend => 150, Victories.Great => 46, _ => 22 };
        float rain = Of.Size switch { Victories.Legend => 5.2f, Victories.Great => 2.2f, _ => 1.3f };
        if (T > BurstAt + 0.12f && T < BurstAt + rain)
        {
            _leafWait -= dt;
            while (_leafWait <= 0)
            {
                _leafWait += rain / all;
                _leaves.Add(new Leaf
                {
                    P = new Vector2(R(-10, vw + 40), R(-14, -4)), Fall = R(26, 58), Phase = R(0, 6.3f), Turn = R(3, 7), Life = R(4, 9),
                    Size = vh > 330 ? 2 + _rng.Next(3) : 2 + _rng.Next(2), C = Gold[_rng.Next(Gold.Length)],
                });
            }
        }
        if (burst && Of.Size >= Victories.Great)
            for (int i = 0; i < (Of.Size >= Victories.Legend ? 70 : 26); i++)
                _sparks.Add(new Spark { X = R(-1, 1), Y = R(-8, 26), V = R(60, 260), Life = R(0.5f, 2.2f), Max = 2.2f, Size = _rng.Next(4) == 0 ? 2 : 1, C = _rng.Next(3) == 0 ? Of.Bright : Gold[_rng.Next(3)] });
        for (int i = _leaves.Count - 1; i >= 0; i--)
        {
            var l = _leaves[i];
            l.P += new Vector2(MathF.Sin(T * 1.7f + l.Phase) * 22 - 9, l.Fall) * dt;
            l.Life -= dt;
            if (l.P.Y > vh + 8 || l.Life <= 0) _leaves.RemoveAt(i);
            else _leaves[i] = l;
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Y += s.V * dt;
            s.V *= MathF.Exp(-dt * 0.7f);
            s.Life -= dt;
            if (s.Life <= 0) _sparks.RemoveAt(i);
            else _sparks[i] = s;
        }
    }

    void Crack(int i)
    {
        for (int k = 0; k < 2; k++)
            _beams.Add(new Beam
            {
                Angle = (_beams.Count * 2.399f + 0.6f + R(-0.25f, 0.25f)) % MathHelper.TwoPi, At = T,
                Long = R(0.24f, 0.36f) + 0.07f * i * (Of.Size >= Victories.Legend ? 0.6f : 0.8f), Wide = R(0.6f, 1.25f), Turn = R(-0.10f, 0.10f),
            });
    }

    float R(float lo, float hi) => lo + (float)_rng.NextDouble() * (hi - lo);
    static float Smooth(float q) { q = Math.Clamp(q, 0, 1); return q * q * (3 - 2 * q); }
    static float EaseOut(float q) { q = 1 - Math.Clamp(q, 0, 1); return 1 - q * q; }
    static float OutBack(float q) { q = Math.Clamp(q, 0, 1) - 1; return 1 + 2.7f * q * q * q + 1.7f * q * q; }
    static float H(int i, int seed) { uint h = (uint)(i * 374761393 + seed * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65536f; }
    static Color Lit(Color c) => new(c.R, c.G, c.B, (byte)0);

    /// <summary>The same colour as strong as it gets.</summary>
    static Color Vivid(Color c)
    {
        float top = Math.Max(c.R, Math.Max(c.G, c.B)) / 255f, low = Math.Min(c.R, Math.Min(c.G, c.B)) / 255f * 0.55f;
        if (top - low < 0.05f) return c;
        float Up(byte v) => Math.Clamp((v / 255f - low) / (top - low), 0, 1);
        return new Color(Up(c.R), Up(c.G), Up(c.B));
    }

    // ───────────────────────── Over the world, under everything written on the screen ─────────────────────────

    /// <param name="at">Where the middle of the boss is on the screen, <paramref name="feet"/> where it stands, <paramref name="tall"/> how tall it is there.</param>
    /// <param name="from">The way the last blow went: from the farmer to the boss.</param>
    public void DrawUnder(SpriteBatch sb, int vw, int vh, Vector2 at, Vector2 feet, float tall, Vector2 from)
    {
        if (_kit is not { } kit) return;
        var all = new Rectangle(0, 0, vw, vh);
        var (ink, radius, _) = World;
        if (!WorldShader.On)
        {
            // Without shaders the world can't be drawn in ink: old paper is laid over it, and a ring runs out when it lifts.
            float wash = T < BurstAt ? ink * Math.Min(1, T / 0.05f) : ink * (1 - Smooth((T - BurstAt) / 0.4f));
            if (wash > 0) sb.Fill(all, Hex(0xD9BE8C) * (0.55f * wash));
            if (T >= BurstAt && T < BurstAt + 0.72f) Ring(sb, at, radius * vh, vw, vh, 1 - (T - BurstAt) / 0.72f);
        }
        Lines(sb, kit, vw, vh, at);
        Slash(sb, kit, vh, at, tall, from);
        Rays(sb, kit, vh, at);
        if (Of.Size >= Victories.Great) Pillar(sb, vh, feet);
        // The moment it goes.
        float flash = (T - BurstAt) / 0.20f;
        if (flash is < 0 or >= 1) return;
        sb.Fill(all, Lit(Hex(0xE8B060)) * (0.34f * (1 - flash) * (1 - flash)));
        for (int i = 0; i < 3; i++)
        {
            int r = (int)(vh * (0.10f + 0.42f * EaseOut(flash)) * (1 - 0.27f * i) * (Of.Size >= Victories.Great ? 1.25f : 1));
            sb.Draw(SceneryView.Round(Math.Max(1, r), light: false), at - new Vector2(Math.Max(1, r)), (i switch { 0 => Vivid(Of.Bright), 1 => Gilt, _ => Hex(0xFFFBEA) }) * ((0.55f + 0.2f * i) * (1 - flash)));
        }
    }

    /// <summary>The lines all round the screen that point at a great blow.</summary>
    void Lines(SpriteBatch sb, Kit kit, int vw, int vh, Vector2 at)
    {
        if (Of.Size < Victories.Great || kit.Spike.Tex is not { } spike) return;
        float leave = Smooth((T - Freeze + 0.02f) / 0.20f);
        if (leave >= 1) return;
        int again = (int)(T / 0.06f), n = Of.Size >= Victories.Legend ? 58 : 42;
        float rim = MathF.Sqrt(vw * vw + vh * vh) * 0.62f;
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.8f * H(i, again)) / n * MathHelper.TwoPi, inner = vh * (0.34f + 0.26f * H(i, again + 50)) * (1 + 1.4f * leave);
            if (inner >= rim) continue;
            var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
            sb.Draw(spike, at + d * rim, null, Ink * (0.92f * (1 - leave * 0.5f)), a + MathHelper.Pi, new Vector2(0, spike.Height / 2f),
                new Vector2((rim - inner) / spike.Width, (0.35f + 0.85f * H(i, again + 90)) * vh / 270f), SpriteEffects.None, 0);
        }
    }

    /// <summary>The last blow: a flash of light across it, that stays there as one stroke of red ink.</summary>
    void Slash(SpriteBatch sb, Kit kit, int vh, Vector2 at, float tall, Vector2 from)
    {
        if (T >= BurstAt || kit.Stroke.Tex is not { } stroke) return;
        float run = Math.Clamp(T / 0.075f, 0, 1), white = 1 - Smooth((T - 0.10f) / 0.09f), gone = 1 - Smooth((T - GatherAt) / (BurstAt - GatherAt));
        bool left = from.X < 0;
        float angle = -0.46f, scale = Math.Clamp(tall * 2.1f, vh * 0.42f, vh * 0.95f) / stroke.Width;
        var way = new Vector2(MathF.Cos(angle) * (left ? -1 : 1), MathF.Sin(angle));
        var start = at - way * stroke.Width * scale * 0.5f;
        var src = new Rectangle(0, 0, Math.Max(1, (int)(stroke.Width * run)), stroke.Height);
        float turn = left ? MathHelper.Pi - angle : angle;
        var flip = left ? SpriteEffects.FlipVertically : SpriteEffects.None;
        var o = new Vector2(0, stroke.Height * 0.5f);
        var slim = new Vector2(scale, scale * 0.62f);
        sb.Draw(stroke, start + new Vector2(1, 2), src, Ink * (0.55f * gone), turn, o, slim, flip, 0);
        sb.Draw(stroke, start, src, Color.Lerp(Red, Hex(0xFFF6D8), white) * (0.94f * gone), turn, o, slim, flip, 0);
        if (white > 0) sb.Draw(stroke, start, src, Lit(Hex(0xFFE9A8)) * white, turn, o, new Vector2(scale, scale * 1.5f), flip, 0);
    }

    /// <summary>Light breaking out of it: bands of colour with a dark edge, as a painter would draw them on paper.</summary>
    void Rays(SpriteBatch sb, Kit kit, int vh, Vector2 at)
    {
        if (_beams.Count == 0 || kit.Ray.Tex is not { } ray) return;
        float after = T - BurstAt, die = Smooth(after / 0.42f);
        if (die >= 1) return;
        float gather = T < BurstAt ? 1 - 0.72f * Smooth((T - GatherAt) / (BurstAt - GatherAt)) : 1 + 1.6f * EaseOut(after / 0.09f);
        Color shine = Color.Lerp(Vivid(Of.Bright), Gilt, 0.30f), core = Color.Lerp(Of.Bright, Hex(0xFFFBEA), 0.82f);
        var o = new Vector2(0, ray.Height / 2f);
        for (int layer = 0; layer < 3; layer++)
            foreach (var b in _beams)
            {
                float q = T - b.At, a = b.Angle + b.Turn * q;
                float len = b.Long * vh * OutBack(q / 0.13f) * gather * (0.94f + 0.06f * MathF.Sin(T * 23 + b.Angle * 9));
                float wide = b.Wide * (0.55f + 0.45f * MathF.Min(1, q / 0.5f)) * (1 - die) * vh / 270f * (len / (0.40f * vh));
                var (c, w, l) = layer switch { 0 => (Ink * 0.70f, wide * 1.18f + 0.05f, len * 1.02f), 1 => (shine, wide, len), _ => (core, wide * 0.36f, len * 0.86f) };
                // (The dark edge only as far as the ray is whole: round its dots it would look like dirt.)
                sb.Draw(ray, at, layer == 0 ? new Rectangle(0, 0, ray.Width * 2 / 5, ray.Height) : null, c * (1 - die * die), a, o, new Vector2(l / ray.Width, w), SpriteEffects.None, 0);
            }
        // Where they come from.
        float r = (3 + 5 * Glow + (after > 0 ? 10 * (1 - die) : 0)) * vh / 270f;
        if (Glow > 0 || after > 0) sb.Draw(SceneryView.Round(Math.Max(1, (int)r), light: false), at - new Vector2((int)r), core * (0.9f * (1 - die)));
    }

    /// <summary>For the great ones: a pillar of light where it stood, and sparks going up in it.</summary>
    void Pillar(SpriteBatch sb, int vh, Vector2 feet)
    {
        float q = T - BurstAt, last = Of.Size >= Victories.Legend ? 2.3f : 0.9f, K = vh / 270f;
        if (q < 0) return;
        if (q < last)
        {
            float open = OutBack(q / 0.14f), thin = 1 - MathF.Pow(q / last, 1.6f), wide = (Of.Size >= Victories.Legend ? 62 : 34) * K * open * thin;
            foreach (var (part, c, a) in new[] { (1f, Of.Bright, 0.24f), (0.72f, Color.Lerp(Of.Bright, Gilt, 0.6f), 0.34f), (0.42f, Gilt, 0.55f), (0.16f, Hex(0xFFFBEA), 0.92f) })
            {
                int w = (int)MathF.Round(wide * part / 2) * 2;
                if (w < 1) continue;
                sb.Fill(new Rectangle((int)feet.X - w / 2, -4, w, (int)feet.Y + 4), c * (a * MathF.Min(1, thin * 1.6f)));
                // It stands on the ground in a round, not on an edge.
                for (int y = 0; y < w / 5; y++)
                {
                    int half = (int)(w / 2f * MathF.Sqrt(1 - MathF.Pow(y / (w / 5f), 2)));
                    sb.Fill(new Rectangle((int)feet.X - half, (int)feet.Y + y, half * 2, 1), c * (a * MathF.Min(1, thin * 1.6f)));
                }
            }
        }
        foreach (var s in _sparks)
            sb.Fill(new Rectangle((int)(feet.X + (s.X * 26 + MathF.Sin(s.Y * 0.05f + s.X * 9) * 4) * K), (int)(feet.Y - s.Y * K), s.Size, s.Size + (s.V > 90 ? 1 : 0)), s.C * MathF.Min(1, s.Life * 2.5f));
    }

    static void Ring(SpriteBatch sb, Vector2 at, float r, int vw, int vh, float a)
    {
        int n = Math.Clamp((int)(r * 2.1f), 24, 900);
        for (int i = 0; i < n; i++)
        {
            float t = i * MathHelper.TwoPi / n, c = MathF.Cos(t), s = MathF.Sin(t);
            var p = at + new Vector2(c, s) * r;
            if (p.X < -3 || p.Y < -3 || p.X > vw || p.Y > vh) continue;
            sb.Fill(new Rectangle((int)p.X, (int)p.Y, 3, 3), Hex(0xFFF0C8) * a);
            sb.Fill(new Rectangle((int)(p.X - c * 4), (int)(p.Y - s * 4), 2, 2), Hex(0xF2CA5A) * (a * 0.7f));
        }
    }

    // ───────────────────────── Over everything ─────────────────────────

    /// <param name="top">Where there's room for the ribbon, from the top of the screen.</param>
    /// <param name="leaving">0 while VICTORY stands there, up to 1 as it makes way for the book.</param>
    public void DrawOver(SpriteBatch sb, int vw, int vh, int top, float leaving)
    {
        if (Sings) Song(sb, vw, vh, leaving);
        foreach (var l in _leaves)
        {
            float w = MathF.Sin(T * l.Turn + l.Phase);
            int across = Math.Max(1, (int)MathF.Round(MathF.Abs(w) * l.Size)), x = (int)l.P.X, y = (int)l.P.Y;
            var c = (w > 0 ? l.C : Color.Lerp(l.C, Hex(0x8A4A1A), 0.35f)) * Math.Min(1, l.Life);
            sb.Fill(new Rectangle(x, y, across, l.Size), c);
            sb.Fill(new Rectangle(x + across, y - 1, 1, 1), c);
            if (l.Size > 2) sb.Fill(new Rectangle(x - 1, y + l.Size - 1, 1, 1), Color.Lerp(l.C, Hex(0x5A2A10), 0.6f) * Math.Min(1, l.Life));
        }
        if (Tagged) Tag(sb, vw, top);
    }

    /// <summary>VICTORY, letter by letter, between two branches of golden laurel with the sun behind it.</summary>
    void Song(SpriteBatch sb, int vw, int vh, float leaving)
    {
        float q = T - LettersAt;
        if (q < -0.25f || leaving >= 1) return;
        var letters = _letters.Select(l => l.Tex).ToArray();
        if (letters.Any(l => l == null)) return;
        float fa = 1 - leaving * leaving, dim = Smooth((q + 0.25f) / 0.4f) * fa;
        sb.Fill(new Rectangle(0, 0, vw, vh), Hex(0x1A0C10) * (0.46f * dim));
        const int gap = 2;
        int wide = letters.Sum(l => l!.Width + gap) - gap, tall = letters.Max(l => l!.Height);
        var mid = new Vector2(vw / 2, (int)(vh * 0.42f));
        if (_sun?.Tex is { } sun)
        {
            float up = Smooth((q - 0.35f) / 0.6f) * fa;
            var o = new Vector2(sun.Width / 2, sun.Height / 2);
            sb.Draw(sun, mid, null, Hex(0xE8A83A) * (0.42f * up), T * 0.09f, o, 1, SpriteEffects.None, 0);
            sb.Draw(sun, mid, null, Lit(Hex(0xFFD070)) * (0.30f * up), -T * 0.06f, o, 0.8f, SpriteEffects.None, 0);
        }
        float end = letters.Length * LetterGap;
        if (_laurel?.Tex is { } laurel)
        {
            float grow = (q - end - 0.05f) / 0.34f;
            if (grow > 0)
                foreach (int side in new[] { -1, 1 })
                {
                    float s = OutBack(grow), off = wide / 2f + laurel.Width * 0.47f + leaving * vw * 0.3f, turn = side * ((1 - s) * 0.9f + 0.012f * MathF.Sin(T * 1.6f));
                    // They grow out of the ground at their foot.
                    var foot = mid + new Vector2(side * off + side * -laurel.Width * 0.40f, laurel.Height * 0.48f);
                    var o = new Vector2(side < 0 ? laurel.Width * 0.90f : laurel.Width * 0.10f, laurel.Height * 0.98f);
                    var flip = side < 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
                    float size = MathF.Abs(s - 1) < 0.01f ? 1 : s;
                    sb.Draw(laurel, foot + new Vector2(3, 4), null, Color.Black * (0.40f * fa * Math.Min(1, grow * 2)), turn, o, size, flip, 0);
                    sb.Draw(laurel, foot, null, Color.White * (fa * Math.Min(1, grow * 2)), turn, o, size, flip, 0);
                }
        }
        float x = mid.X - wide / 2f;
        for (int i = 0; i < letters.Length; i++)
        {
            var t = letters[i]!;
            // They stand along an arch, the middle ones a little higher.
            float u = (i - (letters.Length - 1) / 2f) / ((letters.Length - 1) / 2f);
            var p = new Vector2(x + t.Width / 2f, mid.Y + (tall - t.Height) / 2f - (1 - u * u) * vh * 0.030f);
            x += t.Width + gap;
            float li = q - i * LetterGap;
            if (li < 0) continue;
            float scale = li < 0.10f ? MathHelper.Lerp(3.0f, 1, li / 0.10f * (li / 0.10f)) : 1 - 0.10f * MathF.Exp(-(li - 0.10f) * 13) * MathF.Cos((li - 0.10f) * 32);
            float turn = li < 0.10f ? (1 - li / 0.10f) * (i % 2 == 0 ? -0.35f : 0.35f) : 0;
            if (li > 0.5f) scale = 1;
            scale *= 1 + leaving * 0.4f;
            p = mid + (p - mid) * (1 + leaving * 0.7f);
            p.Y += li > 0.5f ? MathF.Round(MathF.Sin(q * 3.1f + i * 0.7f) * 1.4f) : 0;
            p = new Vector2(MathF.Round(p.X), MathF.Round(p.Y));
            var o = new Vector2(t.Width / 2, t.Height / 2);
            sb.Draw(t, p + new Vector2(3, 5), null, Color.Black * (0.5f * fa), turn, o, scale, SpriteEffects.None, 0);
            sb.Draw(t, p, null, Color.White * fa, turn, o, scale, SpriteEffects.None, 0);
        }
        if (_over?.Tex is { } over && q > end + 0.25f)
        {
            float a = Smooth((q - end - 0.25f) / 0.35f) * fa;
            int ox = vw / 2 - over.Width / 2, oy = (int)(mid.Y + tall / 2f + vh * 0.045f);
            sb.Draw(over, new Vector2(ox + 1, oy + 2), Color.Black * (0.5f * a));
            sb.Draw(over, new Vector2(ox, oy), Color.White * a);
        }
        // The light runs over the letters once they all stand there, and again.
        foreach (float when in new[] { end + 0.30f, end + 1.7f })
        {
            float g = (q - when) / 0.55f;
            if (g is >= 0 and < 1 && leaving <= 0)
                Star(sb, new Vector2(mid.X + (g - 0.5f) * wide, mid.Y - tall * 0.30f - MathF.Sin(g * MathF.PI) * vh * 0.028f), (vh / 270f * 11 + 2) * MathF.Sin(MathF.PI * g), Color.White);
        }
    }

    /// <summary>The ribbon with its name, let down from the top, and a tag of paper hanging from it: how it went, sealed.</summary>
    void Tag(SpriteBatch sb, int vw, int top)
    {
        float q = T - RibbonAt, away = Smooth((T - RibbonGone + 0.5f) / 0.45f);
        if (q < 0 || away >= 1 || _ribbon?.Tex is not { } ribbon) return;
        var f = Gfx.Font;
        int lift = (int)(away * (ribbon.Height + 90 + top)), cx = vw / 2;
        // The tag first: it hangs from behind the ribbon.
        float drop = OutBack((q - 0.42f) / 0.34f);
        int w = _tagWide;
        var words = f.Wrap(Of.Words, w - 58);
        int h = 33 + words.Count * 9 + 13;
        int y = top + ribbon.Height * 3 / 5 - lift, down = (int)((h + 4) * Math.Max(0, drop));
        if (q > 0.42f && down > 3)
        {
            var clip = new Rectangle(cx - w / 2 - 6, y, w + 60, down + 40);
            Scroller.BeginClip(sb, clip);
            var r = new Rectangle(cx - w / 2, y + down - h, w, h);
            QuestPaper.Sheet(sb, r);
            if (_verdict?.Tex is { } verdict) sb.Draw(verdict, new Vector2(Math.Max(r.X + 8, cx - 14 - verdict.Width / 2), r.Y + 27 - _verdictLine), Color.White);
            for (int i = 0; i < words.Count; i++) f.Draw(sb, words[i], new Vector2(cx - 14 - f.Measure(words[i]) / 2, r.Y + 32 + i * 9), Hex(0x4A2C1A));
            f.Draw(sb, Of.Tale, new Vector2(cx - 14 - f.Measure(Of.Tale) / 2, r.Bottom - 12), Hex(0x94683E));
            Scroller.EndClip(sb);
            float stamp = (q - 1.02f) / 0.10f;
            if (stamp > -1.2f && _seal?.Tex is { } seal)
            {
                float size = stamp < 0 ? MathHelper.Lerp(3.2f, 1, MathF.Pow((stamp + 1.2f) / 1.2f, 2)) : 1 - 0.12f * MathF.Exp(-stamp * 1.1f) * MathF.Cos(stamp * 2.4f);
                if (MathF.Abs(size - 1) < 0.015f) size = 1;
                var p = new Vector2(r.Right - 20, r.Bottom - 22);
                var o = new Vector2(seal.Width / 2, seal.Height / 2);
                sb.Draw(seal, p + new Vector2(1, 3), null, Color.Black * 0.4f, 0.12f, o, size, SpriteEffects.None, 0);
                sb.Draw(seal, p, null, Color.White * Math.Clamp(stamp + 1.6f, 0, 1), 0.12f, o, size, SpriteEffects.None, 0);
            }
        }
        // The ribbon runs out from its middle to both sides.
        float run = OutBack(q / 0.30f);
        int rw = Math.Min(ribbon.Width, (int)(ribbon.Width * run)) / 2 * 2;
        if (rw < 4) return;
        var src = new Rectangle((ribbon.Width - rw) / 2, 0, rw, ribbon.Height);
        int sway = (int)MathF.Round(MathF.Sin(T * 2.2f) * 1.2f);
        sb.Draw(ribbon, new Vector2(cx - rw / 2 + 2, top - lift + sway + 4), src, Color.Black * 0.34f);
        sb.Draw(ribbon, new Vector2(cx - rw / 2, top - lift + sway), src, Color.White);
        float shine = (q - 0.55f) / 0.5f;
        if (shine is >= 0 and < 1) Star(sb, new Vector2(cx + (shine - 0.5f) * ribbon.Width * 0.7f, top - lift + ribbon.Height * 0.34f), 8 * MathF.Sin(MathF.PI * shine), Color.White);
    }

    /// <summary>A four-pointed glint.</summary>
    static void Star(SpriteBatch sb, Vector2 p, float size, Color c)
    {
        int n = (int)MathF.Round(size), x = (int)MathF.Round(p.X), y = (int)MathF.Round(p.Y);
        if (n < 1) return;
        sb.Fill(new Rectangle(x - n, y, n * 2 + 1, 1), c * 0.9f);
        sb.Fill(new Rectangle(x, y - n, 1, n * 2 + 1), c * 0.9f);
        int m = n / 3;
        sb.Fill(new Rectangle(x - m, y - 1, m * 2 + 1, 3), c * 0.9f);
        sb.Fill(new Rectangle(x - 1, y - m, 3, m * 2 + 1), c * 0.9f);
    }
}
