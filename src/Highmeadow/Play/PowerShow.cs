using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A superpower at work, as it's seen in the valley: the ice going out over the ground, the lightning, the falling stars, the
/// swords flying round. Whoever used it, everybody near sees the same. (The fire whirl is drawn by <see cref="FireVortex"/>.)
/// </summary>
public sealed class PowerShow
{
    public required Power Kind;
    public required int Strong;
    /// <summary>Where it was used, and which way.</summary>
    public required Vector2 At;
    public Vector2 Dir;
    /// <summary>Whom it goes along with, for the ones that stay with somebody.</summary>
    public Func<Vector2>? With;
    /// <summary>What it struck: the monsters the lightning went through, or where each star comes down.</summary>
    public List<Vector2> Marks = new();
    /// <summary>What each star is after (the farmer's own only).</summary>
    public List<Monster?> Prey = new();
    public int Landed;
    public float T;
    /// <summary>It was this farmer who did it.</summary>
    public bool Mine;
    public readonly HashSet<object> Hit = new();

    /// <summary>Between one star and the next, and how long each of them falls.</summary>
    public const float StarGap = 0.11f, StarFalls = 0.42f, DashTime = 0.15f;

    public Vector2 Middle => With?.Invoke() ?? At;
    float Reach => Powers.Reach(Kind, Strong);
    float Works => Powers.Lasts(Kind, Strong);

    /// <summary>For how long there's something to see.</summary>
    public float Lasts => Kind switch
    {
        Power.Fire => 0.6f, Power.Frost => Works + 0.4f, Power.Bolt => 0.6f, Power.Quake => 3.2f, Power.Dash => 0.65f, Power.Heal => 1.5f,
        Power.Stars => Marks.Count * StarGap + StarFalls + 0.6f, Power.Rain => 3.4f, Power.Wind => 1.6f, _ => Works,
    };
    public bool Over => T >= Lasts;
    /// <summary>The last second of something that wears off: it flickers.</summary>
    bool Fading => Works > 0 && Works - T < 1.2f && (int)(T * 12) % 2 == 0;

    Color Light => Hex(Powers.Def(Kind).Colour);
    static float Out(float k) => 1 - (1 - k) * (1 - k);
    static float H(int i, int j) => Noise.Hash(i, j, 911);

    static void Dot(SpriteBatch sb, Vector2 p, int w, int h, Color c) => sb.Fill(new Rectangle((int)MathF.Round(p.X), (int)MathF.Round(p.Y), w, h), c);
    static Vector2 Round(float a, float r) => new(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f);

    static void Ring(SpriteBatch sb, Vector2 c, float r, Color a, Color b, float alpha, int thick = 1)
    {
        int n = Math.Max(24, (int)(r * 2.2f));
        for (int i = 0; i < n; i++) Dot(sb, c + Round(i * MathF.Tau / n, r), 2, thick, (i % 4 == 0 ? a : b) * alpha);
    }

    // ───────────────────────── On the ground, under everybody ─────────────────────────

    public void DrawGround(SpriteBatch sb, Vector2 cam)
    {
        var c = Middle - cam;
        switch (Kind)
        {
            case Power.Frost:
            {
                float k = Math.Min(1, T / 0.45f), r = Reach * Out(k), fade = Math.Clamp((Lasts - T) / 1.2f, 0, 1);
                // Hoar frost on the ground as far as it has come, thicker towards the edge.
                for (int i = 0; i < 420; i++)
                {
                    float far = MathF.Sqrt(H(i, 1)) * Reach, a = H(i, 2) * MathF.Tau;
                    if (far > r) continue;
                    var p = c + Round(a, far);
                    float b = H(i, 3);
                    Dot(sb, p, b > 0.7f ? 3 : 2, 1, (b > 0.5f ? Hex(0xEAF8FF) : Hex(0xA8D8F4)) * (0.75f * fade));
                    if (b > 0.88f) { Dot(sb, p - new Vector2(-1, 1), 1, 3, Color.White * (0.8f * fade)); }
                }
                if (k < 1) Ring(sb, c, r, Color.White, Hex(0x9ADCFF), 1 - k * 0.5f, 2);
                break;
            }
            case Power.Quake:
            {
                float k = Math.Min(1, T / 0.35f), fade = Math.Clamp((Lasts - T) / 1.4f, 0, 1);
                // Cracks run out from where the fists came down.
                for (int i = 0; i < 9; i++)
                {
                    float a = i * MathF.Tau / 9 + H(i, 5) * 0.5f, len = Reach * (0.6f + 0.4f * H(i, 6)) * Out(k);
                    for (float d = 5; d < len; d += 1.5f)
                    {
                        float bend = 0.22f * MathF.Sin(d * 0.21f + i * 2.3f) + 0.12f * MathF.Sin(d * 0.57f + i);
                        var p = c + Round(a + bend * 9 / (d + 9), d);
                        int w = d < len * 0.4f ? 3 : 2;
                        Dot(sb, p + new Vector2(0, 1), w, 1, Hex(0xE8C890) * (0.30f * fade));
                        Dot(sb, p, w, 1, Hex(0x2A170C) * (0.85f * fade));
                    }
                }
                if (T < 0.5f) for (int j = 0; j < 3; j++) Ring(sb, c, Reach * Out(Math.Clamp((T - j * 0.07f) / 0.35f, 0, 1)), Hex(0xFFE6B0), Hex(0xB88A50), 0.8f * (1 - T / 0.5f), 2);
                break;
            }
            case Power.Stone when !Fading:
                for (int i = 0; i < 26; i++) Dot(sb, c + Round(i * MathF.Tau / 26 + T * 0.6f, 15), 2, 1, (i % 3 == 0 ? Hex(0xF2F4F4) : Hex(0x8C9298)) * 0.8f);
                break;
            case Power.Hush:
            {
                if (T < 0.7f) Ring(sb, c, Reach * Out(T / 0.7f), Hex(0xF2FFFA), Light, 1 - T / 0.7f, 2);
                if (Fading) break;
                // A clock's face round the feet, and its hand going very slowly.
                for (int i = 0; i < 12; i++) Dot(sb, c + Round(i * MathF.Tau / 12, 22), i % 3 == 0 ? 3 : 2, i % 3 == 0 ? 2 : 1, Light * 0.85f);
                for (int d = 4; d < 19; d++) Dot(sb, c + Round(T * 0.5f - MathF.PI / 2, d), 1, 1, Hex(0xF2FFFA) * 0.8f);
                break;
            }
            case Power.Heal:
                for (int j = 0; j < 2; j++)
                {
                    float k = (T - j * 0.25f) / 0.9f;
                    if (k is > 0 and < 1) Ring(sb, c, Reach * Out(k), Hex(0xFFF6E0), Light, 0.8f * (1 - k));
                }
                break;
            case Power.Stars:
                for (int i = 0; i < Marks.Count; i++)
                {
                    float t = T - i * StarGap - StarFalls;
                    if (t is > 0 and < 0.35f) Ring(sb, Marks[i] - cam, 20 * Out(t / 0.35f), Color.White, Light, 1 - t / 0.35f, 2);
                }
                break;
        }
    }

    // ───────────────────────── In the air ─────────────────────────

    /// <param name="back">What's behind the farmer (drawn before them), or else what's in front.</param>
    public void Draw(SpriteBatch sb, Vector2 cam, bool back)
    {
        var c = Middle - cam;
        switch (Kind)
        {
            case Power.Blades when !Fading:
            {
                int n = Powers.Many(Kind, Strong);
                float grow = Math.Min(1, T / 0.3f);
                for (int i = 0; i < n; i++)
                {
                    float a = T * 5.2f + i * MathF.Tau / n;
                    if (MathF.Sin(a) < 0 != back) continue;
                    var mid = c - new Vector2(0, 11);
                    // The light it leaves behind it, and then the sword, point outwards.
                    for (int j = 1; j < 12; j++) Dot(sb, mid + Round(a - j * 0.07f, 27 * grow), 2, 1, Hex(0xBFD8FF) * (0.55f * (1 - j / 12f)));
                    for (int d = 0; d < 15; d++)
                    {
                        var p = mid + Round(a, (17 + d) * grow);
                        Dot(sb, p + new Vector2(0, 1), 2, 1, Hex(0x2C4468));
                        Dot(sb, p, 2, 1, d < 3 ? Hex(0x8A5A2C) : d == 3 ? Hex(0xF2C14E) : d > 12 ? Color.White : Hex(0xDCEBFF));
                    }
                    var guard = mid + Round(a, 20 * grow);
                    Dot(sb, guard - new Vector2(0, 2), 1, 5, Hex(0xF2C14E));
                }
                break;
            }
            case Power.Stone when !Fading:
                for (int i = 0; i < 6; i++)
                {
                    float a = T * 2.2f + i * MathF.Tau / 6;
                    if (MathF.Sin(a) < 0 != back) continue;
                    var p = c + Round(a, 16) - new Vector2(2, 9 + 5 * MathF.Sin(T * 3 + i * 1.7f)) * Math.Min(1, T * 3);
                    Dot(sb, p, 5, 5, Hex(0x3A3E44));
                    Dot(sb, p + new Vector2(1, 1), 3, 3, Hex(0x9AA0A6));
                    Dot(sb, p + new Vector2(1, 1), 2, 1, Hex(0xE4E8EA));
                }
                break;
            case Power.Bolt when !back && T < 0.42f && Marks.Count > 1:
            {
                // Forked anew many times a second, from one to the next.
                int beat = (int)(T * 24);
                float a = T < 0.28f ? 1 : 1 - (T - 0.28f) / 0.14f;
                for (int i = 0; i + 1 < Marks.Count; i++)
                {
                    if (T < i * 0.03f) break;
                    Fork(sb, Marks[i] - cam, Marks[i + 1] - cam, beat * 31 + i, a);
                }
                break;
            }
            case Power.Dash when !back:
                for (int i = 0; i < 9; i++)
                {
                    // Where the farmer was, one after another, going out like candles.
                    float when = i / 9f * DashTime, k = (T - when) / 0.42f;
                    if (k is < 0 or > 1) continue;
                    var p = At + Dir * (i / 8f) - cam;
                    for (int y = 0; y < 21; y++)
                    {
                        float wide = (y < 9 ? 4.5f : 3.6f) * (1 - k * 0.6f);
                        float sway = MathF.Sin(y * 0.5f + T * 14 + i) * 2.4f * k;
                        Dot(sb, p + new Vector2(sway - wide, -21 + y - k * 7), (int)(wide * 2), 1, (y % 3 == 0 ? Hex(0x8E62D8) : Hex(0x2E1E52)) * (0.55f * (1 - k)));
                    }
                }
                break;
            case Power.Heal when !back:
                for (int i = 0; i < 46; i++)
                {
                    float k = (T * (0.7f + 0.5f * H(i, 1)) + H(i, 2)) % 1, a = H(i, 3) * MathF.Tau, r = 6 + 16 * H(i, 4);
                    float fade = Math.Clamp((Lasts - T) * 2, 0, 1) * MathF.Sin(k * MathF.PI);
                    var p = c + Round(a + T, r) - new Vector2(0, k * 44);
                    Dot(sb, p, 1, i % 3 == 0 ? 3 : 2, (i % 2 == 0 ? Hex(0xFFF2C8) : Light) * fade);
                    if (i % 9 == 0) { Dot(sb, p + new Vector2(-1, 1), 3, 1, Color.White * fade); }
                }
                break;
            case Power.Stars when !back:
                for (int i = 0; i < Marks.Count; i++)
                {
                    float k = (T - i * StarGap) / StarFalls;
                    if (k is < 0 or > 1) continue;
                    var to = Marks[i] - cam;
                    var p = to + new Vector2(66, -170) * (1 - k * k);
                    for (int j = 1; j < 22; j++) Dot(sb, p + new Vector2(0.36f, -0.93f) * j * 2, j < 8 ? 2 : 1, 2, Color.Lerp(Hex(0xFFF6D0), Hex(0x7A8AFF), j / 22f) * (0.9f * (1 - j / 22f)));
                    Star(sb, p, 4 + i % 2);
                }
                break;
            case Power.Rain when !back:
            {
                float a = Math.Clamp(T * 3, 0, 1) * Math.Clamp((Lasts - T) * 2, 0, 1);
                var cloud = c - new Vector2(0, 74 + 6 * MathF.Sin(T));
                float wide = Reach * 16 * 0.62f;
                // (The drops first: they come out from under it.)
                for (int i = 0; i < 40 + (int)(Reach * 14); i++)
                {
                    float k = (T * 2.1f + H(i, 7)) % 1;
                    var land = c + Round(H(i, 8) * MathF.Tau, MathF.Sqrt(H(i, 9)) * Reach * 16);
                    var from = new Vector2(cloud.X + (land.X - cloud.X) * 0.62f, cloud.Y + 4);
                    var p = Vector2.Lerp(from, land, k * k);
                    if (T < 0.35f) continue;
                    if (k > 0.94f) { Dot(sb, land - new Vector2(1, 0), 3, 1, Hex(0xD8F0FF) * (0.7f * a)); continue; }
                    Dot(sb, p, 1, 4, Hex(0xA8D4FF) * (0.8f * a));
                }
                for (int i = 0; i < 26; i++)
                {
                    float x = (H(i, 11) - 0.5f) * 2, s = 9 + 7 * H(i, 12) * (1 - MathF.Abs(x));
                    var p = cloud + new Vector2(x * wide * Math.Min(1, T * 2.5f) + 3 * MathF.Sin(T * 1.4f + i), 5 * (H(i, 13) - 0.5f) - (1 - MathF.Abs(x)) * 6);
                    for (int row = (int)-s / 2; row <= s / 2; row++)
                    {
                        int half = (int)MathF.Sqrt(Math.Max(0, s * s - row * row * 4f));
                        Dot(sb, p + new Vector2(-half, row), half * 2, 1, (row < -s * 0.22f ? Hex(0xDCE6F2) : row < s * 0.2f ? Hex(0x9CB0CC) : Hex(0x647A9C)) * a);
                    }
                }
                break;
            }
            case Power.Wind:
                for (int i = 0; i < 9; i++)
                {
                    // Long threads of wind going in, round and round, with leaves in them.
                    float k = Math.Clamp((T - i * 0.05f) / 1.1f, 0, 1);
                    if (k is <= 0 or >= 1) continue;
                    float a0 = i * MathF.Tau / 9 + k * 5.5f, r0 = Reach * 16 * (1 - k * 0.86f);
                    for (int j = 0; j < 26; j++)
                    {
                        float a = a0 - j * 0.035f;
                        if (MathF.Sin(a) < 0 != back) continue;
                        Dot(sb, c + Round(a, r0 + j * 0.5f) - new Vector2(0, 8 + 10 * k), 2, 1, (j < 3 ? Color.White : Hex(0xE4F6C0)) * (0.7f * (1 - j / 26f) * MathF.Sin(k * MathF.PI)));
                    }
                    var leaf = c + Round(a0 + 0.15f, r0) - new Vector2(0, 10 + 12 * k);
                    if (MathF.Sin(a0) < 0 == back) Dot(sb, leaf, (int)(T * 14 + i) % 2 == 0 ? 3 : 2, 2, i % 3 == 0 ? Hex(0xF2C14E) : Hex(0x7AB83E));
                }
                break;
        }
    }

    static void Star(SpriteBatch sb, Vector2 p, int r)
    {
        for (int d = -r; d <= r; d++)
        {
            int w = Math.Max(1, (r - Math.Abs(d)) / 2 * 2 - 1);
            Dot(sb, p + new Vector2(-w / 2, d), w, 1, Hex(0xFFE27A));
            Dot(sb, p + new Vector2(d, -w / 2), 1, w, Hex(0xFFE27A));
        }
        Dot(sb, p - new Vector2(1, 1), 3, 3, Color.White);
    }

    static void Fork(SpriteBatch sb, Vector2 from, Vector2 to, int seed, float a)
    {
        var way = to - from;
        float len = Math.Max(1, way.Length());
        var side = new Vector2(-way.Y, way.X) / len;
        int steps = Math.Max(3, (int)(len / 9));
        var last = from;
        for (int s = 1; s <= steps; s++)
        {
            var next = from + way * s / steps + (s == steps ? Vector2.Zero : side * (H(seed, s) - 0.5f) * 15);
            Thread(sb, last, next, 5, Hex(0x7A5AE8) * (0.28f * a));
            Thread(sb, last, next, 3, Hex(0xC8B4FF) * (0.6f * a));
            Thread(sb, last, next, 1, Color.White * a);
            if (H(seed, s + 40) > 0.72f) Thread(sb, next, next + (side * (H(seed, s + 60) - 0.5f) * 2 + way / len) * 13, 1, Hex(0xD8C8FF) * (0.8f * a));
            last = next;
        }
    }

    static void Thread(SpriteBatch sb, Vector2 a, Vector2 b, int w, Color c)
    {
        int n = (int)Math.Max(1, Math.Max(MathF.Abs(b.X - a.X), MathF.Abs(b.Y - a.Y)));
        for (int i = 0; i < n; i++) Dot(sb, Vector2.Lerp(a, b, i / (float)n) - new Vector2(w / 2, w / 2), w, w, c);
    }

    // ───────────────────────── Its light ─────────────────────────

    public void AddLights(Lights lights, Vector2 cam)
    {
        float rest = Lasts - T;
        var c = Middle - cam - new Vector2(0, 10);
        switch (Kind)
        {
            case Power.Frost when T < 0.8f: lights.Add(c, Reach, Light * (0.5f * (1 - T / 0.8f)), 0.1f * (1 - T / 0.8f)); break;
            case Power.Bolt when T < 0.4f:
                foreach (var m in Marks) lights.Add(m - cam, 44, new Color(215, 205, 255) * (0.5f * (1 - T / 0.4f)), 0.2f * (1 - T / 0.4f));
                break;
            case Power.Heal: lights.Add(c, 66, new Color(255, 225, 190) * (0.5f * Math.Clamp(rest, 0, 1)), 0.12f * Math.Clamp(rest, 0, 1)); break;
            case Power.Blades: lights.Add(c, 50, Light * (0.4f * Math.Clamp(rest, 0, 1)), 0.08f); break;
            case Power.Hush: lights.Add(c, 60, Light * (0.4f * Math.Clamp(rest, 0, 1)), 0.08f); break;
            case Power.Stars:
                for (int i = 0; i < Marks.Count; i++)
                {
                    float t = T - i * StarGap;
                    if (t is > 0 and < StarFalls + 0.35f) lights.Add((t < StarFalls ? Marks[i] + new Vector2(66, -170) * (1 - t * t / (StarFalls * StarFalls)) : Marks[i]) - cam, 38, new Color(255, 230, 160) * 0.55f, 0.2f);
                }
                break;
        }
    }
}
