using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The celebration on reaching a new level: a ribbon drops in with "LEVEL UP!", rockets whistle up
/// from the bottom of the screen and burst into fireworks, and confetti flutters down. It plays over
/// the game without stopping it.
/// </summary>
public sealed class LevelUpShow
{
    struct Spark
    {
        public Vector2 P, Last, V;
        public float Life, Max, Fall;
        public Color A, B;
    }

    sealed class Rocket
    {
        public Vector2 P, V;
        public float Apex;
        public int Palette, Style;
    }

    struct Bit
    {
        public Vector2 P;
        public float Fall, Phase, Spin;
        public Color C;
    }

    static readonly (Color Core, Color Tip)[] Palettes =
    {
        (Hex(0xFF5A5A), Hex(0xFFD6A8)), (Hex(0x5AD2FF), Hex(0xE6FAFF)), (Hex(0xFFE04A), Hex(0xFFF7C8)),
        (Hex(0x9BF04A), Hex(0xF0FFD4)), (Hex(0xE45AE8), Hex(0xFFD8FF)), (Hex(0xFF9A3A), Hex(0xFFE6B8)),
    };

    static readonly Color[] ConfettiColors =
    {
        Hex(0xE8423A), Hex(0xF2C14E), Hex(0x6DBE4A), Hex(0x4B90C2), Hex(0xE45AE8), Hex(0xFFF3D6), Hex(0xFF9A3A),
    };

    readonly List<Spark> _sparks = new();
    readonly List<Rocket> _rockets = new();
    readonly List<Bit> _confetti = new();
    readonly List<(Vector2 P, float Life, Color C)> _flashes = new();
    readonly Random _rng = new();
    float _t = End, _nextRocket;
    int _rocketsLeft, _level, _points;
    string? _gift;

    const float Delay = 0.45f, Hold = 4.4f, End = 5.2f;

    /// <summary>Plays a sound: set by the scene.</summary>
    public Action<string, float>? Sound { get; set; }

    /// <summary>True while the banner or any of the fireworks are still on the screen.</summary>
    public bool Busy => _t < End || _sparks.Count > 0 || _rockets.Count > 0 || _confetti.Count > 0 || _flashes.Count > 0;

    /// <summary>Starts the show for a level just reached, with this many skill points waiting.</summary>
    public void Start(int level, int points, string? gift = null)
    {
        bool running = _t > -Delay && _t < Hold - 1;
        _level = level;
        _points = points;
        _gift = gift;
        if (!running) _t = -Delay;   // a second level at once just changes the number on the ribbon
        _rocketsLeft = Math.Min(_rocketsLeft + 7, 12);
        _nextRocket = Math.Min(_nextRocket, Delay + 0.1f);
        int vw = HighmeadowGame.ViewW;
        for (int i = 0; i < 110; i++)
            _confetti.Add(new Bit
            {
                P = new Vector2(R(0, vw), R(-90, -4)),
                Fall = R(40, 78),
                Phase = R(0, 6.3f),
                Spin = R(5, 11),
                C = ConfettiColors[_rng.Next(ConfettiColors.Length)],
            });
    }

    /// <summary>Something bigger has begun: it's over at once.</summary>
    public void Cut()
    {
        _t = End;
        _rocketsLeft = 0;
        _rockets.Clear();
        _confetti.Clear();
    }

    float R(float lo, float hi) => lo + (float)_rng.NextDouble() * (hi - lo);

    public void Update(float dt)
    {
        if (!Busy) return;
        float before = _t;
        _t += dt;
        if (before < 0 && _t >= 0) Sound?.Invoke("levelup", 0.85f);
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;

        _nextRocket -= dt;
        if (_rocketsLeft > 0 && _nextRocket <= 0 && _t > -0.2f)
        {
            _rocketsLeft--;
            _nextRocket = R(0.22f, 0.5f);
            float x = R(135, vw - 135);   // between the tips and the clock
            _rockets.Add(new Rocket
            {
                P = new Vector2(x, vh + 4),
                V = new Vector2(R(-14, 14), -R(235, 270)),
                Apex = R(28, 110),
                Palette = _rng.Next(Palettes.Length),
                Style = _rng.Next(4),
            });
            Sound?.Invoke("firework_launch", 0.22f);
        }

        for (int i = _rockets.Count - 1; i >= 0; i--)
        {
            var r = _rockets[i];
            r.V.Y += 95 * dt;
            r.P += r.V * dt;
            // A trail of fading embers behind it.
            if (_rng.NextDouble() < 0.8)
                _sparks.Add(new Spark { P = r.P, Last = r.P, V = new Vector2(R(-8, 8), R(10, 30)), Life = 0.45f, Max = 0.45f, Fall = 20, A = Hex(0xFFE6A8), B = Hex(0xFF7A3A) });
            if (r.P.Y <= r.Apex || r.V.Y >= -20)
            {
                Burst(r);
                _rockets.RemoveAt(i);
            }
        }

        for (int i = _flashes.Count - 1; i >= 0; i--)
        {
            var fl = _flashes[i];
            fl.Life -= dt;
            if (fl.Life <= 0) _flashes.RemoveAt(i);
            else _flashes[i] = fl;
        }

        float drag = MathF.Exp(-1.7f * dt);
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Life -= dt;
            if (s.Life <= 0)
            {
                _sparks.RemoveAt(i);
                continue;
            }
            s.Last = s.P;
            s.V *= drag;
            s.V.Y += s.Fall * dt;
            s.P += s.V * dt;
            _sparks[i] = s;
        }

        for (int i = _confetti.Count - 1; i >= 0; i--)
        {
            var b = _confetti[i];
            b.Phase += dt * 2.2f;
            b.P += new Vector2(MathF.Sin(b.Phase) * 22, b.Fall) * dt;
            if (b.P.Y > vh + 6)
            {
                _confetti.RemoveAt(i);
                continue;
            }
            _confetti[i] = b;
        }
    }

    void Burst(Rocket r)
    {
        Sound?.Invoke("firework", 0.45f);
        var (core, tip) = Palettes[r.Palette];
        int n = r.Style switch { 1 => 36, 2 => 48, _ => 56 };
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * MathF.Tau + R(-0.08f, 0.08f);
            float speed = r.Style switch
            {
                1 => 95,                     // a clean ring
                2 => R(40, 95),              // a drooping golden willow
                3 => R(25, 120),             // a scattered chrysanthemum
                _ => R(75, 105),             // a round peony
            };
            bool willow = r.Style == 2;
            float life = willow ? R(1.8f, 2.4f) : R(1.0f, 1.5f);
            _sparks.Add(new Spark
            {
                P = r.P,
                Last = r.P,
                V = new Vector2(MathF.Cos(a), MathF.Sin(a)) * speed,
                Life = life,
                Max = life,
                Fall = willow ? 26 : 42,
                A = willow ? Hex(0xFFD77A) : tip,
                B = willow ? Hex(0xC8862A) : core,
            });
        }
        // A bright flash at the heart of it.
        _sparks.Add(new Spark { P = r.P, Last = r.P, Life = 0.22f, Max = 0.22f, A = Color.White, B = tip });
        _flashes.Add((r.P, 0.35f, tip));
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (!Busy) return;
        // The day dims a little so the fireworks show up, even over snow.
        float dim = _t < 0 ? 0 : _t < 0.4f ? _t / 0.4f : _t > Hold ? Math.Max(0, 1 - (_t - Hold) / (End - Hold)) : 1;
        if (dim > 0) sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), new Color(18, 12, 34) * (0.32f * dim));

        foreach (var fl in _flashes)
        {
            float k = fl.Life / 0.35f;
            int rad = (int)(14 + (1 - k) * 26);
            sb.Draw(Gfx.Glow, new Rectangle((int)fl.P.X - rad, (int)fl.P.Y - rad, rad * 2, rad * 2), fl.C * (0.7f * k));
        }

        foreach (var b in _confetti)
        {
            // Turning over as it falls: the strip narrows and widens, and its back is darker.
            float turn = MathF.Sin(b.Phase * b.Spin * 0.45f);
            int w = Math.Max(1, (int)MathF.Round(MathF.Abs(turn) * 4));
            var c = turn < 0 ? Color.Lerp(b.C, Color.Black, 0.3f) : b.C;
            sb.Fill(new Rectangle((int)b.P.X, (int)b.P.Y, w, 3), c);
        }

        foreach (var s in _sparks)
        {
            float k = s.Life / s.Max;
            var c = Color.Lerp(s.B, s.A, k);
            // Sparks twinkle as they die out.
            if (k < 0.35f && ((int)(time * 30 + s.P.X) & 1) == 0) c *= 0.4f;
            float a = Math.Min(1, k * 2.2f);
            if (s.Max > 0.5f && k > 0.4f)
                sb.Draw(Gfx.Glow, new Rectangle((int)s.P.X - 4, (int)s.P.Y - 4, 9, 9), s.A * (0.4f * a));
            sb.Fill(new Rectangle((int)s.Last.X, (int)s.Last.Y, 1, 1), c * (0.6f * a));
            int size = s.Max < 0.25f ? 4 : s.Max > 0.5f && k > 0.5f ? 2 : 1;
            sb.Fill(new Rectangle((int)s.P.X - size / 2, (int)s.P.Y - size / 2, size, size), c * a);
        }
        foreach (var r in _rockets)
        {
            sb.Draw(Gfx.Glow, new Rectangle((int)r.P.X - 6, (int)r.P.Y - 6, 13, 13), Hex(0xFFE0A0) * 0.85f);
            sb.Fill(new Rectangle((int)r.P.X - 1, (int)r.P.Y, 2, 3), Color.White);
        }

        if (_t >= 0 && _t < End) DrawBanner(sb, time);
    }

    void DrawBanner(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        int cx = HighmeadowGame.ViewW / 2;
        float drop = _t < 0.7f ? EaseOutBack(_t / 0.7f) : 1;
        float fade = _t > Hold ? Math.Max(0, 1 - (_t - Hold) / (End - Hold)) : 1;
        int y = (int)MathF.Round(MathHelper.Lerp(-50, 58, drop) - (1 - fade) * 20);

        // A warm glow behind it, strongest as it lands.
        float glow = 0.45f + 0.35f * Math.Max(0, 1 - _t * 1.5f);
        sb.Draw(Gfx.Glow, new Rectangle(cx - 130, y - 34, 260, 96), Hex(0xFFD86A) * (glow * fade));

        // The ribbon, with forked tails.
        var band = new Rectangle(cx - 92, y, 184, 26);
        var red = Hex(0xC23A30);
        var redDark = Hex(0x7E2019);
        DrawTail(sb, band.X - 22, band.Y + 6, -1, fade);
        DrawTail(sb, band.Right + 4, band.Y + 6, 1, fade);
        sb.Fill(new Rectangle(band.X, band.Y + 1, band.Width, band.Height - 2), red * fade);
        sb.Fill(new Rectangle(band.X + 1, band.Y, band.Width - 2, band.Height), red * fade);
        sb.Fill(new Rectangle(band.X + 1, band.Y + 1, band.Width - 2, 1), Hex(0xE86A50) * fade);
        sb.Fill(new Rectangle(band.X + 1, band.Bottom - 2, band.Width - 2, 1), redDark * fade);
        sb.Fill(new Rectangle(band.X + 3, band.Y + 3, band.Width - 6, 1), Hex(0xF2C14E) * (0.7f * fade));
        sb.Fill(new Rectangle(band.X + 3, band.Bottom - 4, band.Width - 6, 1), Hex(0xF2C14E) * (0.7f * fade));

        // "LEVEL UP!", each letter bobbing in turn.
        const string title = "LEVEL UP!";
        const int scale = 2;
        int tw = f.Measure(title) * scale;
        float x = cx - tw / 2f;
        for (int i = 0; i < title.Length; i++)
        {
            string ch = title[i].ToString();
            float bob = MathF.Round(MathF.Sin(time * 7 - i * 0.7f) * 1.5f);
            var gold = Color.Lerp(Hex(0xFFE27A), Color.White, 0.5f + 0.5f * MathF.Sin(time * 5 - i * 0.6f));
            f.DrawOutlined(sb, ch, new Vector2(MathF.Round(x), band.Y + 5 + bob), gold * fade, Hex(0x3A1410) * fade, scale);
            x += (ch == " " ? 3 : f.Measure(ch) + 1) * scale;
        }

        // A plate under the ribbon: the level, and what to do with the point.
        float plateIn = Math.Clamp((_t - 0.45f) / 0.35f, 0, 1);
        if (plateIn <= 0) return;
        string line1 = $"You reached level {_level}";
        string line2 = _points > 1 ? $"{_points} skill points to spend" : "A skill point to spend";
        string? line3 = _gift != null ? "Gift: " + _gift : null;
        int pw = Math.Max(Math.Max(f.Measure(line1), f.Measure(line2) + 6 + Gfx.KeyCapWidth("K") + 4), line3 != null ? f.Measure(line3) : 0) + 20;
        var plate = new Rectangle(cx - pw / 2, band.Bottom + 2 - (int)((1 - plateIn) * 8), pw, line3 != null ? 41 : 30);
        if (plateIn * fade > 0.5f)
        {
            sb.Panel(plate);
            f.DrawCentered(sb, line1, new Vector2(cx, plate.Y + 6), Gfx.TextDark);
            int lw = f.Measure(line2) + 4 + Gfx.KeyCapWidth("K");
            int lx = cx - lw / 2;
            f.Draw(sb, line2, new Vector2(lx, plate.Y + 17), Gfx.TextMid);
            sb.KeyCap(new Vector2(lx + f.Measure(line2) + 4, plate.Y + 15), "K");
            if (line3 != null) f.DrawCentered(sb, line3, new Vector2(cx, plate.Y + 28), Hex(0x2E7D32));
        }

        // Little stars twinkling around the ribbon.
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * MathF.Tau + time * 0.6f;
            float tw2 = 0.5f + 0.5f * MathF.Sin(time * 6 + i * 1.7f);
            var p = new Vector2(cx + MathF.Cos(a) * 112, y + 13 + MathF.Sin(a) * 30);
            DrawStar(sb, p, Hex(0xFFF3B0) * (tw2 * fade), tw2 > 0.6f ? 2 : 1);
        }
    }

    static void DrawTail(SpriteBatch sb, int x, int y, int dir, float fade)
    {
        // A short band end with a notch cut into it, folded behind the ribbon.
        var c = Hex(0xA02E26) * fade;
        for (int row = 0; row < 16; row++)
        {
            int notch = 6 - Math.Abs(row - 8) * 6 / 8;   // the V cut into the end
            int w = 18 - notch;
            int x0 = dir < 0 ? x + notch : x;
            sb.Fill(new Rectangle(x0, y + row, w, 1), c);
        }
        int fold = dir < 0 ? x + 18 : x - 4;
        sb.Fill(new Rectangle(fold, y, 4, 16), Hex(0x5E1712) * fade);
    }

    static void DrawStar(SpriteBatch sb, Vector2 p, Color c, int arm)
    {
        int x = (int)p.X, y = (int)p.Y;
        sb.Fill(new Rectangle(x, y, 1, 1), c);
        for (int i = 1; i <= arm; i++)
        {
            sb.Fill(new Rectangle(x - i, y, 1, 1), c);
            sb.Fill(new Rectangle(x + i, y, 1, 1), c);
            sb.Fill(new Rectangle(x, y - i, 1, 1), c);
            sb.Fill(new Rectangle(x, y + i, 1, 1), c);
        }
    }

    static float EaseOutBack(float k)
    {
        k = Math.Clamp(k, 0, 1);
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * MathF.Pow(k - 1, 3) + c1 * MathF.Pow(k - 1, 2);
    }
}
