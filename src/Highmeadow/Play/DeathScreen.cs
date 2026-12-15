using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// When the last heart runs out: the picture freezes like an old tape on pause, with scanlines,
/// static, a rolling tracking band and the odd tear. Everything fades in: the words, then a
/// heart, which cracks in two. Click it (or press E) and it mends with a glow, the picture goes
/// dark, and the farmer wakes again.
/// </summary>
public sealed class DeathScreen
{
    // When each part arrives, in seconds from the faint.
    const float FadeIn = 1.2f, TitleAt = 0.7f, HeartAt = 1.3f, BreakAt = 2.3f, HintAt = 2.9f, MendFrom = 2.6f;
    const float JoinTime = 0.45f, MendEnd = 1.7f;
    const int S = 5; // the heart's pixels, scaled up

    static readonly string[] HeartRows =
    {
        "..XXX...XXX..",
        ".XXXXX.XXXXX.",
        "XXXXXXXXXXXXX",
        "XXXXXXXXXXXXX",
        "XXXXXXXXXXXXX",
        ".XXXXXXXXXXX.",
        "..XXXXXXXXX..",
        "...XXXXXXX...",
        "....XXXXX....",
        ".....XXX.....",
        "......X......",
    };

    /// <summary>The column of the crack in each row: a zigzag down the middle.</summary>
    static readonly int[] Crack = { 6, 6, 5, 7, 6, 5, 7, 6, 5, 6, 6 };

    static readonly Color Red = new(222, 42, 64), RedLight = new(255, 132, 146), RedDark = new(146, 20, 40), Ink = new(34, 8, 16);
    static readonly Color Ghost = new(255, 40, 60), Cyan = new(60, 220, 255), Paper = new(242, 232, 228), Stamp = new(255, 236, 150);

    readonly string _stamp;
    readonly Random _rng = new();
    float _burst = 0.9f, _burstLeft = 0.5f;
    bool _broke;
    float _mendT = -1;
    readonly List<(Vector2 Pos, Vector2 Vel, float Life)> _bits = new();

    public float T { get; private set; }
    public bool Broken => _broke;
    public bool Mending => _mendT >= 0;
    public bool Done => _mendT >= MendEnd;

    /// <summary>How loud the music may be: it sinks away as the picture freezes.</summary>
    public float MusicDuck => Mending ? 0.08f : Math.Max(0.08f, 1 - T);

    /// <param name="stamp">The camcorder's date and time in the corner.</param>
    public DeathScreen(string stamp) => _stamp = stamp;

    public bool CanMend => !Mending && T >= MendFrom;

    Rectangle HeartBox(int vw, int vh) => new(vw / 2 - 13 * S / 2 - 6, vh / 2 - 11 * S / 2 - 2, 13 * S + 12, 11 * S + 12);

    /// <summary>Mends the heart, if it's ready to be mended.</summary>
    public bool TryMend(Action<string, float> sfx)
    {
        if (!CanMend) return false;
        _mendT = 0;
        sfx("heartmend", 0.7f);
        return true;
    }

    public void Update(float dt, Input input, int vw, int vh, Action<string, float> sfx)
    {
        if (T == 0)
        {
            sfx("vhs", 0.4f);
            sfx("deathsting", 0.6f);
        }
        T += dt;
        if (Mending) _mendT += dt;

        // Now and then the tape tears for a moment.
        _burstLeft -= dt;
        _burst -= dt;
        if (_burst <= 0 && !Done)
        {
            _burst = 0.7f + (float)_rng.NextDouble() * 1.9f;
            _burstLeft = 0.08f + (float)_rng.NextDouble() * 0.1f;
            if (_rng.NextDouble() < 0.4) sfx("vhs", 0.08f);
        }

        if (!_broke && T >= BreakAt)
        {
            _broke = true;
            sfx("heartbreak", 0.75f);
            var c = new Vector2(vw / 2f, vh / 2f);
            for (int i = 0; i < 9; i++)
                _bits.Add((c + new Vector2(R(-4, 4), R(-20, 20)), new Vector2(R(-40, 40), R(-70, -10)), R(0.6f, 1.1f)));
        }
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var (p, v, life) = _bits[i];
            v.Y += 260 * dt;
            p += v * dt;
            life -= dt;
            if (life <= 0) _bits.RemoveAt(i);
            else _bits[i] = (p, v, life);
        }

        if (CanMend)
        {
            bool clicked = input.LeftPressed && input.MouseInView && HeartBox(vw, vh).Contains(input.Mouse);
            if (clicked || input.InteractPressed || input.Confirm) TryMend(sfx);
        }
    }

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    static float Ease(float t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t);

    public void Draw(SpriteBatch sb, Input input, int vw, int vh, float time)
    {
        float a = Ease(T / FadeIn);
        bool tear = _burstLeft > 0 || T < 0.45f;
        float outro = Mending ? Ease((_mendT - 1.05f) / (MendEnd - 1.05f)) : 0;

        // The picture dims and reddens, then the tape effects over it.
        sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * (0.58f * a));
        sb.Fill(new Rectangle(0, 0, vw, vh), new Color(90, 0, 14) * (0.22f * a));
        if (T < 0.12f) sb.Fill(new Rectangle(0, 0, vw, vh), Color.White * (0.5f * (1 - T / 0.12f)));
        for (int y = (int)(time * 30) % 2; y < vh; y += 2) sb.Fill(0, y, vw, 1, Color.Black * (0.17f * a));
        for (int i = 0; i < 90; i++)
            sb.Fill(_rng.Next(vw), _rng.Next(vh), 1 + _rng.Next(2), 1, Color.White * (R(0.04f, 0.28f) * a));
        float band = (T * 34) % (vh + 40) - 20;
        sb.Fill(0, band, vw, 13, Color.White * (0.045f * a));
        for (int i = 0; i < 22; i++)
            sb.Fill(_rng.Next(vw), band + _rng.Next(13), 3 + _rng.Next(26), 1, Color.White * (0.18f * a));
        if (tear)
            for (int i = 0; i < 5; i++)
            {
                int y = _rng.Next(vh), h = 1 + _rng.Next(9);
                sb.Fill(0, y, vw, h, (i % 2 == 0 ? Ghost : Cyan) * (0.1f * a));
                sb.Fill(_rng.Next(vw / 2), y, _rng.Next(vw / 2), 1, Color.White * 0.25f);
            }

        // Camcorder writing in the corners.
        float osd = a * (0.75f + 0.25f * MathF.Sin(time * 3));
        Gfx.Font.DrawShadowed(sb, "PAUSE", new Vector2(12, 10), Paper * osd, Color.Black * osd);
        sb.Fill(46, 11, 2, 7, Paper * osd);
        sb.Fill(50, 11, 2, 7, Paper * osd);
        Gfx.Font.DrawShadowed(sb, _stamp, new Vector2(12, vh - 18), Stamp * a, Color.Black * a);

        int split = tear ? 2 + _rng.Next(2) : 1;
        float jitter = tear ? _rng.Next(-3, 4) : 0;

        // "You fainted", fading in with its colours not quite lined up.
        float ta = Ease((T - TitleAt) / 0.8f) * (1 - outro);
        if (ta > 0)
        {
            const string title = "YOU FAINTED";
            int w = Gfx.Font.Measure(title) * 3;
            var at = new Vector2(vw / 2 - w / 2 + jitter, vh / 2 - 11 * S / 2 - 46);
            Gfx.Font.Draw(sb, title, at - new Vector2(split, 0), Ghost * (0.6f * ta), 3);
            Gfx.Font.Draw(sb, title, at + new Vector2(split, 0), Cyan * (0.5f * ta), 3);
            Gfx.Font.Draw(sb, title, at, Paper * ta, 3);
        }

        // The heart: whole, then cracked and parting; mended, it glows and sparkles.
        float ha = Ease((T - HeartAt) / 0.6f) * (1 - outro);
        var mid = new Vector2(vw / 2f, vh / 2f + 4);
        if (ha > 0)
        {
            float part = _broke ? Ease((T - BreakAt) / 0.35f) * 5 : 0;
            if (Mending) part *= 1 - Ease(_mendT / JoinTime);
            bool hover = CanMend && input.MouseInView && HeartBox(vw, vh).Contains(input.Mouse);
            if (_broke && !Mending) part += 0.6f * MathF.Max(0, MathF.Sin(time * (hover ? 9 : 5)));   // a weak flutter, toward each other
            float glow = Mending ? Math.Clamp(1 - Math.Abs(_mendT - JoinTime) / 0.6f, 0, 1) : hover ? 0.35f : 0;
            if (glow > 0) sb.Draw(Gfx.Glow, new Rectangle((int)mid.X - 70, (int)mid.Y - 60, 140, 120), new Color(255, 120, 150) * (glow * ha));
            float bob = MathF.Round(MathF.Sin(time * 2.2f));
            bool whole = !_broke || Mending && _mendT >= JoinTime;
            var origin = mid - new Vector2(13 * S / 2f, 11 * S / 2f) + new Vector2(jitter, bob);
            float dull = _broke && !whole ? 0.62f : 1;
            DrawHeart(sb, origin - new Vector2(split, 0), part, whole, Ghost * (0.35f * ha), true);
            DrawHeart(sb, origin + new Vector2(split, 0), part, whole, Cyan * (0.3f * ha), true);
            DrawHeart(sb, origin, part, whole, Color.White * ha, false, dull);
            if (Mending && _mendT >= JoinTime)
            {
                float flash = 1 - Ease((_mendT - JoinTime) / 0.35f);
                if (flash > 0) DrawHeart(sb, origin, 0, true, Color.White * (flash * ha), true);
                Sparkles(sb, mid, _mendT - JoinTime, ha);
            }
        }
        foreach (var (p, _, life) in _bits)
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 2, 2, RedDark * Math.Min(1, life * 2));

        // How to get up again.
        float hint = Ease((T - HintAt) / 0.7f) * (Mending ? 0 : 1);
        if (hint > 0)
        {
            const string line = "Click the heart to mend it";
            var at = new Vector2(vw / 2 - Gfx.Font.Measure(line) / 2, mid.Y + 11 * S / 2f + 16);
            float pulse = 0.75f + 0.25f * MathF.Sin(time * 3.4f);
            Gfx.Font.DrawShadowed(sb, line, at, Paper * (hint * pulse), Color.Black * hint);
            const string keys = "(or press E)";
            Gfx.Font.DrawShadowed(sb, keys, new Vector2(vw / 2 - Gfx.Font.Measure(keys) / 2, at.Y + 12), Paper * (hint * 0.6f), Color.Black * hint);
        }

        if (outro > 0) sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * outro);
    }

    /// <param name="part">How far the two halves have drifted apart, in pixels.</param>
    /// <param name="flat">Every pixel in <paramref name="tint"/> (for the colour fringes and the flash).</param>
    static void DrawHeart(SpriteBatch sb, Vector2 origin, float part, bool whole, Color tint, bool flat, float dull = 1)
    {
        for (int pass = flat ? 1 : 0; pass < 2; pass++)
            for (int y = 0; y < HeartRows.Length; y++)
                for (int x = 0; x < 13; x++)
                {
                    if (HeartRows[y][x] != 'X') continue;
                    bool crack = x == Crack[y];
                    if (crack && !whole) continue;
                    bool left = x < Crack[y];
                    var shift = whole ? Vector2.Zero : left ? new Vector2(-part, part * 0.4f) : new Vector2(part, part * 0.7f);
                    float px = MathF.Round(origin.X + x * S + shift.X), py = MathF.Round(origin.Y + y * S + shift.Y);
                    if (pass == 0)
                    {
                        sb.Fill(px - 1, py - 1, S + 2, S + 2, Ink * (tint.A / 255f));
                        continue;
                    }
                    Color c = flat ? tint : Shade(x, y);
                    if (!flat)
                    {
                        if (dull < 1) c = Color.Lerp(new Color(110, 70, 80), c, dull);
                        c = Mul(c, tint);
                    }
                    sb.Fill(px, py, S, S, c);
                }
    }

    static Color Shade(int x, int y)
    {
        if (y <= 2 && x is >= 1 and <= 3 || y == 1 && x == 9) return RedLight;
        if (y >= 6 && x >= 7 || x >= 11 && y >= 3) return RedDark;
        return Red;
    }

    static Color Mul(Color c, Color by) => new((byte)(c.R * by.R / 255), (byte)(c.G * by.G / 255), (byte)(c.B * by.B / 255), (byte)(c.A * by.A / 255));

    static void Sparkles(SpriteBatch sb, Vector2 mid, float t, float alpha)
    {
        if (t > 0.9f) return;
        float k = t / 0.9f, fade = (1 - k) * alpha;
        for (int i = 0; i < 10; i++)
        {
            float ang = i * MathF.Tau / 10 + 0.3f;
            var p = mid + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.8f) * (20 + 50 * k);
            int arm = k < 0.5f ? 2 : 1;
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y) - arm, 1, arm * 2 + 1, Color.White * fade);
            sb.Fill(MathF.Round(p.X) - arm, MathF.Round(p.Y), arm * 2 + 1, 1, Color.White * fade);
        }
    }
}
