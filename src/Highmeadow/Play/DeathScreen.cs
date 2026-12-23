using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// When the last heart runs out: the picture hangs, tears and sinks into the dark like a dying old tape (see
/// <see cref="DeathTape"/>); brambles grow in from the corners and blood runs down the glass; "You died" stands there in
/// broken letters, and one of a few hundred lines is typed out under it, torn away for another now and then. A heart of
/// red cloth comes out of the dark and rips in two. Click it (or press E) and a needle with golden thread sews it up,
/// stitch by stitch: it beats again, the colours run back over the valley from it, the brambles burst into roses, and
/// after a moment of dark the farmer wakes again.
/// </summary>
public sealed class DeathScreen
{
    // When each part arrives, in seconds from the faint.
    const float FadeIn = 1.2f, TitleAt = 0.7f, HeartAt = 1.3f, BreakAt = 2.3f, HintAt = 2.9f, MendFrom = 2.6f;
    // And from the click on the heart: the needle comes, sews, the heart beats again, and it gets dark.
    const float SewAt = 0.16f, StitchTime = 0.125f, Whole = SewAt + DeathArt.Stitches * StitchTime + 0.10f, DarkAt = Whole + 1.45f, MendEnd = DarkAt + 0.55f;
    const float LineAt = 1.5f, TypeSpeed = 26, LineHold = 4.5f;

    static readonly Ink Dead = new("dead", 0xFF5A44, 0x8E0F1A, 0x12030A, 2, 0xFFB898, 0x4C0812);
    static readonly Ink Ashes = new("ashes", 0xF8E0CC, 0xC8907E, 0x1A080E, 1);

    // ───────────────────────── Its pictures ─────────────────────────

    sealed class Kit
    {
        public readonly int W, H, R;
        public readonly Print Heart, Hedge;
        DeathArt.Hedge? _hedge;
        /// <summary>What grows on the brambles, once they're painted.</summary>
        public DeathArt.Hedge? Growth => Hedge.Done ? _hedge : null;

        public Kit(int w, int h)
        {
            (W, H, R) = (w, h, DeathArt.HeartSize(h));
            int r = R;
            Heart = new Print(() => DeathArt.Heart(r), ahead: true);
            Hedge = new Print(() => (_hedge = DeathArt.Brambles(w, h, 1)).Picture, ahead: true, plain: true);
        }

        public void Dispose() { Heart.Dispose(); Hedge.Dispose(); }
    }

    static Kit? _kit;
    static Print? _roses, _needle;

    /// <summary>Has all of it painted ahead, on other threads, for a view of this size.</summary>
    public static void GetReady()
    {
        DeathTape.GetReady();
        _roses ??= new Print(DeathArt.Roses, ahead: true);
        _needle ??= new Print(DeathArt.Needle, ahead: true);
        LevelUpShow.LeavesOf(1);
        if (_kit is { } had && had.W == HighmeadowGame.ViewW && had.H == HighmeadowGame.ViewH) return;
        var old = _kit;
        _kit = new Kit(HighmeadowGame.ViewW, HighmeadowGame.ViewH);
        old?.Dispose();
    }

    // ───────────────────────── What happens ─────────────────────────

    /// <summary>A run of blood down the glass.</summary>
    struct Trickle { public float X, Wide, Long, After, Slow; }
    struct Bit { public Vector2 P, V; public float Life, Turn; public int Size; public Color C; public bool Rises; }

    readonly Random _rng = new();
    readonly DeathTape _tape = new();
    readonly List<Bit> _bits = new();
    readonly List<Trickle> _runs = new();
    readonly float[] _down;
    string _line;
    float _lineT, _burst = 0.9f, _burstLeft = 0.5f, _burstAll = 0.5f, _hold = 0.10f, _seed, _seedT, _rememberT, _roll, _rollV;
    bool _broke, _kept, _remember;
    float _mendT = -1;
    int _sewn;

    public float T { get; private set; }
    public bool Broken => _broke;
    public bool Mending => _mendT >= 0;
    public bool Done => _mendT >= MendEnd;

    /// <summary>How loud the music may be: it sinks away as the picture freezes.</summary>
    public float MusicDuck => Mending ? 0.08f : Math.Max(0.08f, 1 - T);

    /// <summary>The line the dark is saying now.</summary>
    public string Line => _line;

    public bool CanMend => !Mending && T >= MendFrom;

    public DeathScreen()
    {
        _line = DeathLines.Pick(_rng);
        _down = new float[HighmeadowGame.ViewW];
        GetReady();
        for (float x = R(3, 12); x < HighmeadowGame.ViewW - 3; x += R(9, 34))
        {
            // Long ones at the sides, short ones where the words are.
            float u = MathF.Abs(x / HighmeadowGame.ViewW - 0.5f) * 2;
            _runs.Add(new Trickle { X = x, Wide = R(1.6f, 3.4f), Long = R(8, 22) + R(10, 74) * u * u, After = R(0.1f, 1.5f), Slow = R(0.8f, 2.2f) });
        }
    }

    static Vector2 HeartAtSpot(int vw, int vh) => new(vw / 2, vh / 2 + (int)(vh * 0.070f));
    static Rectangle HeartBox(int vw, int vh)
    {
        int r = DeathArt.HeartSize(vh);
        var m = HeartAtSpot(vw, vh);
        return new Rectangle((int)m.X - r - 8, (int)m.Y - r - 6, r * 2 + 16, r * 2 + 12);
    }

    /// <summary>Mends the heart, if it's ready to be mended.</summary>
    public bool TryMend(Action<string, float> sfx)
    {
        if (!CanMend) return false;
        _mendT = 0;
        _hold = 0;
        sfx("needle", 0.5f);
        return true;
    }

    /// <summary>For looks at it: straight to this moment, and so far into the mending.</summary>
    public void Skip(float to, float mend = -1)
    {
        while (T < to) Tick(1 / 60f, HighmeadowGame.ViewW, HighmeadowGame.ViewH, (_, _) => { });
        if (mend < 0) return;
        T = Math.Max(T, MendFrom);
        TryMend((_, _) => { });
        while (_mendT < mend) Tick(1 / 60f, HighmeadowGame.ViewW, HighmeadowGame.ViewH, (_, _) => { });
    }

    public void Update(float dt, Input input, int vw, int vh, Action<string, float> sfx)
    {
        Tick(dt, vw, vh, sfx);
        if (!CanMend) return;
        bool clicked = input.LeftPressed && input.MouseInView && HeartBox(vw, vh).Contains(input.Mouse);
        if (clicked || input.InteractPressed || input.Confirm) TryMend(sfx);
    }

    void Tick(float dt, int vw, int vh, Action<string, float> sfx)
    {
        if (T == 0)
        {
            sfx("vhs", 0.4f);
            sfx("deathsting", 0.6f);
        }
        T += dt;
        if (Mending) _mendT += dt;
        var mid = HeartAtSpot(vw, vh);
        int r = DeathArt.HeartSize(vh);

        // Once a line has been typed out and read, the tape tears and another takes its place.
        if (T >= LineAt && !Mending)
        {
            _lineT += dt;
            if (_lineT > _line.Length / TypeSpeed + LineHold)
            {
                _line = DeathLines.Pick(_rng);
                _lineT = 0;
                Tear(0.24f);
                sfx("vhs", 0.1f);
            }
        }

        // Now and then the tape tears for a moment, and often it hangs first.
        _burstLeft -= dt;
        _hold -= dt;
        if ((_seedT -= dt) <= 0) { _seedT = 0.05f; _seed = R(0, 40); }
        if ((_burst -= dt) <= 0 && !Mending)
        {
            _burst = R(0.7f, 2.6f);
            Tear(R(0.09f, 0.26f));
            if (_rng.NextDouble() < 0.55) _hold = R(0.06f, 0.20f);
            // Once in a while the whole picture rolls over.
            if (T > 3 && _rng.NextDouble() < 0.20) _rollV = vh * 3.4f;
            if (_rng.NextDouble() < 0.4) sfx("vhs", 0.08f);
        }
        if (_rollV > 0 && (_roll += _rollV * dt) >= vh) (_roll, _rollV) = (0, 0);
        if (Mending) (_roll, _rollV) = (0, 0);
        if ((_rememberT -= dt) <= 0) { _rememberT = 0.33f; _remember = true; }

        if (!_broke && T >= BreakAt)
        {
            _broke = true;
            sfx("heartbreak", 0.6f);
            sfx("rip", 0.7f);
            Tear(0.16f);
            // Its stuffing comes out.
            for (int i = 0; i < 26; i++)
            {
                float y = R(-0.5f, 0.8f) * r;
                _bits.Add(new Bit { P = mid + new Vector2(DeathArt.Tear(r, y), y), V = new Vector2(R(-46, 46), R(-74, 4)), Life = R(1.2f, 2.6f), Turn = R(0, 6), Size = 1 + _rng.Next(3), C = i % 4 == 0 ? Hex(0xD8545A) : i % 4 == 1 ? Hex(0xD8C6A2) : Hex(0xF6EAD0) });
            }
        }
        else if (_broke && !Mending && _rng.NextDouble() < dt * 0.9)
            _bits.Add(new Bit { P = mid + new Vector2(R(-4, 4), R(-0.3f, 0.7f) * r), V = new Vector2(R(-6, 6), 4), Life = R(1.5f, 3), Turn = R(0, 6), Size = 1 + _rng.Next(2), C = Hex(0xEFE0C2) });

        if (Mending)
        {
            while (_sewn < DeathArt.Stitches && _mendT >= SewAt + (_sewn + 0.5f) * StitchTime)
            {
                sfx("stitch", 0.45f);
                _sewn++;
            }
            if (_mendT >= Whole && _mendT - dt < Whole)
            {
                sfx("heartmend", 0.7f);
                sfx("sprout", 0.6f);
                for (int i = 0; i < 34; i++)
                {
                    float a = R(0, MathF.Tau), v = R(24, 96);
                    _bits.Add(new Bit { P = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r * 0.6f, V = new Vector2(MathF.Cos(a) * v, MathF.Sin(a) * v - 14), Life = R(0.9f, 2), Turn = R(0, 6), Size = 2, C = Hex(new[] { 0xFFE28Au, 0xFFF6CCu, 0xF2606Au, 0xFFC0B0u }[_rng.Next(4)]), Rises = true });
                }
            }
        }
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i];
            b.Turn += dt;
            // Fluff and petals: the air holds them.
            b.V = Vector2.Lerp(b.V, new Vector2(MathF.Sin(b.Turn * 2.3f) * 11, b.Rises ? -9 : 20), 1 - MathF.Exp(-2.2f * dt));
            b.P += b.V * dt;
            if ((b.Life -= dt) <= 0) _bits.RemoveAt(i);
            else _bits[i] = b;
        }
    }

    void Tear(float seconds) => _burstLeft = _burstAll = seconds;

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    static float Ease(float t) => t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t);
    static float OutBack(float q) { q = Math.Clamp(q, 0, 1) - 1; return 1 + 2.7f * q * q * q + 1.7f * q * q; }

    // ───────────────────────── Drawing it ─────────────────────────

    public void Draw(SpriteBatch sb, Input input, int vw, int vh, float time)
    {
        if (!_tape.Has) { _tape.Keep(sb); _kept = false; }
        float back = Mending ? Math.Max(0, _mendT - Whole) : 0, well = Ease(back / 0.5f);
        // While it hangs, nothing new is drawn: that's what a picture that has stuck looks like.
        if (_hold <= 0 || !_kept)
        {
            _kept = true;
            var mid = HeartAtSpot(vw, vh);
            var fade = new DeathTape.Fade { Sunk = Ease(T / FadeIn), Grown = Ease((T - 0.25f) / 2.6f), From = mid, Back = back > 0 ? 14 + vw * 0.72f * (1 - MathF.Pow(1 - Math.Min(1, back / 0.95f), 2)) : 0 };
            _tape.Paint(sb, fade, _kit?.Hedge.Tex, time, _remember, () => DrawOver(sb, input, vw, vh, time, fade));
            _remember = false;
        }

        // How the tape runs: badly at first, at every tear, and not at all any more once the heart is whole.
        float worn = 1 - well, tear = _burstLeft > 0 ? Math.Min(1, 0.35f + _burstLeft / _burstAll) : 0;
        if (T < 0.5f) tear = Math.Max(tear, 1 - T);
        if (Mending) tear *= 0.3f;
        var run = new DeathTape.Run
        {
            Slip = tear * worn, Split = worn > 0.5f ? tear > 0 ? 2 + (int)(_seed * 3) % 2 : 0.5f : 0, Late = tear * 0.30f * worn, Roll = _roll,
            Specks = Ease(T / 0.5f) * worn, Lines = 0.15f * Ease(T / FadeIn) * worn, Band = (T * 34) % (vh + 40) - 20,
            White = T < 0.12f ? 0.55f * (1 - T / 0.12f) : 0, Seed = MathF.Floor(_seed),
        };
        _tape.Play(sb, run, time);

        float dark = Mending ? Ease((_mendT - DarkAt) / (MendEnd - DarkAt)) : 0;
        if (dark > 0) sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * dark);
    }

    /// <summary>All that comes over the picture, onto the same tape.</summary>
    void DrawOver(SpriteBatch sb, Input input, int vw, int vh, float time, in DeathTape.Fade fade)
    {
        float back = Mending ? Math.Max(0, _mendT - Whole) : 0;
        DrawGrowth(sb, fade, time);
        DrawBlood(sb, vw, vh, Ease((T - 0.1f) / 1.8f) * (1 - Ease(back / 0.7f)), time);

        var mid = HeartAtSpot(vw, vh);
        int r = DeathArt.HeartSize(vh);
        float words = 1 - Ease((Mending ? _mendT - 0.1f : -1) / 0.7f);

        // ── "You died", in broken letters, with blood running from them ──
        string title = Lettering.Gothic("You died");
        int px = Lettering.Fit(title, vw - 60, (int)(vh * 0.135f));
        float ta = Ease((T - TitleAt) / 0.8f) * words, base_ = MathF.Round(vh * 0.255f);
        if (ta > 0)
        {
            float x = vw / 2 - Lettering.Measure(title, px) / 2;
            for (int i = 0; i < 5; i++)
            {
                // (From the feet of its letters.)
                int dx = (int)(x + Lettering.Measure(title, px) * (0.07f + 0.205f * i + 0.03f * (i * 7 % 3))), len = (int)(Ease((T - 1.5f - i * 0.45f) / 3.2f) * (5 + i * 5 % 12) * vh / 270f);
                if (len < 1) continue;
                sb.Fill(new Rectangle(dx - 1, (int)base_ - 1, 4, len + 1), Hex(0x12030A) * ta);
                sb.Fill(new Rectangle(dx - 1, (int)base_ + len - 1, 4, 3), Hex(0x12030A) * ta);
                sb.Fill(new Rectangle(dx, (int)base_ - 2, 2, len + 1), Hex(0x8E0F1A) * ta);
                sb.Fill(new Rectangle(dx, (int)base_ + len - 2, 2, 2), Hex(0xC4222C) * ta);
                sb.Fill(new Rectangle(dx, (int)base_ + len - 2, 1, 1), Hex(0xFF8A78) * ta);
            }
            Lettering.Draw(sb, title, new Vector2(x, base_), px, Dead, ta);
        }

        // ── The line, typed out letter by letter ──
        float la = Math.Min(1, Ease(T / FadeIn) * 1.2f) * words;
        if (T >= LineAt && la > 0)
        {
            int shown = Math.Min(_line.Length, (int)(_lineT * TypeSpeed));
            bool typing = shown < _line.Length, on = !typing || (int)(time * 6) % 2 == 0;
            float y = base_ + MathF.Round(vh * 0.118f), end;
            if (Lettering.Knows(_line) && Lettering.Fit(_line, vw - 40, 13) is var size && Lettering.Measure(_line, size) <= vw - 24)
            {
                float x = vw / 2 - Lettering.Measure(_line, size) / 2;
                Lettering.Draw(sb, _line, new Vector2(x, y), size, Ashes, la, shown / (float)_line.Length);
                end = x + (shown == 0 ? 0 : Lettering.Measure(_line[..shown], size));
            }
            else
            {
                float x = vw / 2 - Gfx.Font.Measure(_line) / 2;
                Gfx.Font.DrawOutlined(sb, _line[..shown], new Vector2(x, y - 8), Hex(0xF0D0BC) * la, Hex(0x1A080E) * la);
                end = x + Gfx.Font.Measure(_line[..shown]);
            }
            // (Where the typing has got to; it stays there and blinks when it's done.)
            if (typing ? on : (int)(time * 1.6f) % 2 == 0) sb.Fill(MathF.Round(end) + 2, y - 9, 5, 9, Hex(0xD8303A) * la);
        }

        DrawHeart(sb, input, mid, r, vw, vh, time);

        foreach (var b in _bits)
        {
            float w = MathF.Sin(b.Turn * 4);
            sb.Fill(MathF.Round(b.P.X), MathF.Round(b.P.Y), b.Rises ? Math.Max(1, MathF.Round(MathF.Abs(w) * b.Size)) : b.Size, b.Size, b.C.Mul(w > 0 ? 1 : 0.85f) * Math.Min(1, b.Life * 1.6f));
        }

        // ── How to get up again ──
        float hint = Ease((T - HintAt) / 0.7f) * (Mending ? 1 - Ease(_mendT / 0.2f) : 1);
        if (hint > 0)
        {
            var f = Gfx.Font;
            string how = Pads.InUse ? "To mend it, press" : "Click the heart to mend it, or press";
            int cap = Gfx.KeyCapWidth("E"), all = f.Measure(how) + 5 + cap, x = vw / 2 - all / 2, y = (int)mid.Y + r + 13;
            float pulse = 0.80f + 0.20f * MathF.Sin(time * 3.4f);
            f.DrawOutlined(sb, how, new Vector2(x, y), Hex(0xF2D2C0) * (hint * pulse), Hex(0x14060C) * hint);
            if (hint > 0.5f) sb.KeyCap(new Vector2(x + f.Measure(how) + 5, y - 2), "E");
        }
    }

    /// <summary>What grows on the brambles: buds as long as it's dark, and leaves and roses where the colours have come back.</summary>
    void DrawGrowth(SpriteBatch sb, in DeathTape.Fade fade, float time)
    {
        if (_kit?.Growth is not { } hedge || _kit.Hedge.Tex == null || _roses?.Tex is not { } roses) return;
        const int cell = DeathArt.RoseCell;
        // How long the light has been here, as the light goes.
        var (lit, heart) = (fade.Back, fade.From);
        float Since(Vector2 at, float after) => lit <= 0 ? -1 : (lit - Vector2.Distance(at, heart) - after) / 130f;
        if (fade.Back > 0 && LevelUpShow.LeavesOf(1).Tex is { } leaves)
            foreach (var l in hedge.Leaves)
                if (Since(l.At, 0) is > 0 and var g) LevelUpShow.Leaf(sb, leaves, l.At, l.Way + 0.1f * MathF.Sin(time * 2 + l.At.X), l.Kind, Math.Min(0.74f, g), Color.White);
        foreach (var rose in hedge.Roses)
        {
            float g = Since(rose.At, 14);
            if (fade.Grown < rose.Born && g <= 0) continue;
            int step = g <= 0 ? 0 : Math.Clamp((int)(g * 6), 0, DeathArt.RoseSteps - 1);
            sb.Draw(roses, new Vector2((int)rose.At.X - cell / 2, (int)rose.At.Y - cell / 2), new Rectangle(step * cell, rose.Kind * cell, cell, cell), g > 0 ? Color.White : new Color(150, 118, 130));
        }
    }

    /// <summary>Blood over the upper edge of the glass, running down it, slower and slower.</summary>
    void DrawBlood(SpriteBatch sb, int vw, int vh, float amount, float time)
    {
        if (amount <= 0.01f) return;
        float k = vh / 270f;
        for (int x = 0; x < _down.Length && x < vw; x++)
        {
            float u = MathF.Abs(x / (float)vw - 0.5f) * 2;
            _down[x] = (2.5f + 5 * Noise.Smooth(x * 0.045f, 3, 1307) + 9 * u * u * u) * amount * k;
        }
        foreach (var d in _runs)
        {
            float age = T - d.After;
            if (age <= 0) continue;
            // It runs, and creeps on after that.
            float len = (d.Long * (1 - MathF.Exp(-age / d.Slow)) + MathF.Min(16, age * 0.9f)) * amount * k, wide = d.Wide * MathF.Sqrt(k);
            for (int x = (int)(d.X - wide - 5); x <= d.X + wide + 5; x++)
            {
                if (x < 0 || x >= _down.Length || x >= vw) continue;
                float off = MathF.Abs(x - d.X), sheet = _down[x];
                // Round at its end, and drawn out of the sheet above it.
                float y = off <= wide ? sheet + len - (wide - MathF.Sqrt(Math.Max(0, wide * wide - off * off))) : sheet + MathF.Min(len, 0.45f * MathF.Pow(wide + 5 - off, 2)) * 0.5f;
                _down[x] = Math.Max(sheet, y);
            }
        }
        for (int x = 0; x < _down.Length && x < vw; x++)
        {
            int h = (int)_down[x];
            if (h < 1) continue;
            float left = x > 0 ? _down[x - 1] : _down[x], right = x < _down.Length - 1 ? _down[x + 1] : _down[x];
            // Which way the glass of it slopes: the left of every run is lit.
            float slope = Math.Clamp((right - left) * 0.14f, -1, 1);
            var body = Color.Lerp(Hex(0x7A0A16), slope > 0 ? Hex(0xB81C28) : Hex(0x4A0510), MathF.Abs(slope));
            sb.Fill(new Rectangle(x, 0, 1, h), body);
            sb.Fill(new Rectangle(x, 0, 1, Math.Min(h, (int)(3 * k))), Hex(0x4A0510));
            sb.Fill(new Rectangle(x, h, 1, 1), Hex(0x1E0208));
            if (h > 3) sb.Fill(new Rectangle(x, h - 1, 1, 1), Hex(0xC42A32));
        }
        foreach (var d in _runs)
        {
            // A glint on every drop.
            int x = (int)MathF.Round(d.X - d.Wide * 0.4f);
            if (x < 0 || x >= _down.Length || x >= vw || _down[x] < 9 * k) continue;
            int y = (int)_down[x];
            sb.Fill(new Rectangle(x, y - 6, 1, 3), Hex(0xFFA494));
            sb.Fill(new Rectangle(x, y - 9, 1, 2), Hex(0xE05A54));
        }
    }

    void DrawHeart(SpriteBatch sb, Input input, Vector2 mid, int r, int vw, int vh, float time)
    {
        float ha = Ease((T - HeartAt) / 0.6f);
        if (ha <= 0 || _kit?.Heart.Tex is not { } pic || pic.Height != DeathArt.HeartCell(r)) return;
        int cell = pic.Height;
        var o = new Vector2(cell / 2, cell / 2);
        Rectangle Src(int part) => new(part * cell, 0, cell, cell);
        bool hover = CanMend && input.MouseInView && HeartBox(vw, vh).Contains(input.Mouse);
        float bob = MathF.Round(MathF.Sin(time * 2.2f) * 1.4f), back = Mending ? _mendT - Whole : -1;
        var at = mid + new Vector2(0, bob);

        if (!_broke || back >= 0)
        {
            // Whole: before it breaks it beats once more or twice, and once it's mended it beats for good.
            float beat = back >= 0 ? BloodEdge.Beat(back + 0.02f, 84) : BloodEdge.Beat(T - HeartAt, 58) * 0.6f, size = 1 + 0.10f * beat;
            if (back >= 0) sb.Draw(Gfx.Glow, new Rectangle((int)at.X - r * 2, (int)at.Y - r * 2, r * 4, r * 4), Hex(0xFFB45A) * (0.5f * Math.Max(0, 1 - back / 0.8f)));
            sb.Draw(pic, at + new Vector2(2, 4), Src(3), Color.Black * (0.35f * ha), 0, o, size, SpriteEffects.None, 0);
            sb.Draw(pic, at, Src(2), Color.White * ha, 0, o, size, SpriteEffects.None, 0);
            if (back >= 0)
            {
                for (int i = 0; i < DeathArt.Stitches; i++)
                {
                    var (a, b) = DeathArt.Stitch(r, i);
                    Thread(sb, at + a * size, at + b * size, 1);
                }
                float flash = 1 - Ease(back / 0.3f);
                if (flash > 0) sb.Draw(pic, at, Src(3), Hex(0xFFF2D0) * (0.8f * flash), 0, o, size, SpriteEffects.None, 0);
            }
            else if (T > BreakAt - 0.16f)
                // The tear runs down it.
                for (float y = -0.5f * r; y < -0.5f * r + 1.4f * r * (T - BreakAt + 0.16f) / 0.16f; y++) sb.Fill(MathF.Round(at.X + DeathArt.Tear(r, y)), MathF.Round(at.Y + y), 1, 1, Hex(0x1A0408));
            return;
        }

        // ── In two: the halves hang apart, and reach for each other ──
        float part = OutBack((T - BreakAt) / 0.35f) * r * 0.20f;
        if (!Mending) part -= 0.9f * MathF.Max(0, MathF.Sin(time * (hover ? 9 : 4.6f)));
        float sewn = Mending ? Math.Clamp((_mendT - SewAt) / (DeathArt.Stitches * StitchTime), 0, 1) : 0;
        part *= 1 - 0.92f * sewn;
        float lean = 0.10f * (part / (r * 0.20f));
        Vector2 left = at + new Vector2(-part, part * 0.25f), right = at + new Vector2(part, part * 0.45f);
        var tint = hover || Mending ? Color.White : new Color(214, 196, 200);
        foreach (bool shadow in new[] { true, false })
        {
            var off = shadow ? new Vector2(2, 4) : Vector2.Zero;
            var c = shadow ? Color.Black * (0.4f * ha) : tint * ha;
            sb.Draw(pic, left + off, Src(0), c, -lean, o, 1, SpriteEffects.None, 0);
            sb.Draw(pic, right + off, Src(1), c, lean, o, 1, SpriteEffects.None, 0);
        }
        if (hover)
        {
            float glow = 0.5f + 0.5f * MathF.Sin(time * 6);
            sb.Draw(Gfx.Glow, new Rectangle((int)at.X - r * 2, (int)at.Y - r * 2, r * 4, r * 4), Hex(0xFF9A6A) * (0.10f + 0.10f * glow));
        }
        DrawNeedle(sb, at, left, right, lean, r, time, hover, ha);
    }

    static Vector2 Turn(Vector2 p, float a) => new(p.X * MathF.Cos(a) - p.Y * MathF.Sin(a), p.X * MathF.Sin(a) + p.Y * MathF.Cos(a));

    /// <summary>The needle: it waits beside the heart with its thread in, and then sews it up from the top to the tip.</summary>
    void DrawNeedle(SpriteBatch sb, Vector2 at, Vector2 left, Vector2 right, float lean, int r, float time, bool hover, float ha)
    {
        if (_needle?.Tex is not { } needle) return;
        (Vector2 A, Vector2 B) Ends(int i) { var (a, b) = DeathArt.Stitch(r, i); return (left + Turn(a, -lean), right + Turn(b, lean)); }
        void Needle(Vector2 middle, float way, float a)
        {
            int turn = ((int)MathF.Round(way / MathF.Tau * DeathArt.NeedleTurns) % DeathArt.NeedleTurns + DeathArt.NeedleTurns) % DeathArt.NeedleTurns;
            sb.Draw(needle, new Vector2(MathF.Round(middle.X) - DeathArt.NeedleCell / 2, MathF.Round(middle.Y) - DeathArt.NeedleCell / 2), new Rectangle(turn * DeathArt.NeedleCell, 0, DeathArt.NeedleCell, DeathArt.NeedleCell), Color.White * a);
        }

        var waits = at + new Vector2(r + 21, -r * 0.30f + 2 * MathF.Sin(time * 1.9f));
        const float rest = 2.05f;
        float ready = Ease((T - MendFrom) / 0.5f) * ha;
        if (!Mending)
        {
            if (ready <= 0) return;
            // It comes down on its thread.
            var here = waits - new Vector2(0, (1 - ready) * 60);
            var eye = here - new Vector2(MathF.Cos(rest), MathF.Sin(rest)) * 10;
            Loose(sb, eye, eye + new Vector2(13, 26 + 2 * MathF.Sin(time * 1.3f)), 15, ready);
            Needle(here, rest, ready);
            float glint = (time * 0.7f) % 1;
            if (glint < 0.25f || hover)
            {
                var g = here + new Vector2(MathF.Cos(rest), MathF.Sin(rest)) * (hover ? 8 : -8 + 60 * glint);
                sb.Fill(MathF.Round(g.X) - 2, MathF.Round(g.Y), 5, 1, Color.White * ready);
                sb.Fill(MathF.Round(g.X), MathF.Round(g.Y) - 2, 1, 5, Color.White * ready);
            }
            return;
        }
        for (int i = 0; i < _sewn; i++) { var (a, b) = Ends(i); Thread(sb, a, b, 1); }
        float t = (_mendT - SewAt) / StitchTime;
        if (t < 0)
        {
            var (a, _) = Ends(0);
            float q = Ease(_mendT / SewAt);
            Needle(Vector2.Lerp(waits, a - new Vector2(9, 0), q), MathHelper.Lerp(rest, 0.2f, q), 1);
        }
        else if (t < DeathArt.Stitches)
        {
            int i = (int)t;
            float u = t - i;
            var (a, b) = Ends(i);
            var next = i + 1 < DeathArt.Stitches ? Ends(i + 1).A : b + new Vector2(30, -20);
            // Over the tear, and back behind it to where the next one begins.
            var tip = u < 0.5f ? Vector2.Lerp(a, b, u * 2) : Vector2.Lerp(b, next, u * 2 - 1);
            var way = u < 0.5f ? b - a : new Vector2(1, -0.5f);
            if (u < 0.5f) Thread(sb, a, tip, 1);
            float dir = MathF.Atan2(way.Y, way.X);
            var mid = u < 0.5f ? tip + Vector2.Normalize(way) * 10 : b + Vector2.Normalize(way) * (10 + 9 * MathF.Sin((u * 2 - 1) * MathF.PI));
            Thread(sb, u < 0.5f ? tip : b, mid - Vector2.Normalize(way) * 10, 1);
            Needle(mid, dir, 1);
        }
        else
        {
            // Done: the thread is pulled tight, and off it goes.
            var (_, b) = Ends(DeathArt.Stitches - 1);
            float q = Math.Min(1, (t - DeathArt.Stitches) * StitchTime / 0.10f);
            var here = b + new Vector2(12 + 40 * q * q, -8 - 34 * q * q);
            Thread(sb, b, here - new Vector2(8, -6), 1 - q);
            Needle(here, -0.68f, 1 - q);
        }
    }

    /// <summary>Golden thread, pulled tight.</summary>
    static void Thread(SpriteBatch sb, Vector2 a, Vector2 b, float alpha)
    {
        int n = Math.Max(1, (int)(Vector2.Distance(a, b) * 1.1f));
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i <= n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)n);
                int x = (int)MathF.Round(p.X), y = (int)MathF.Round(p.Y);
                if (pass == 0) sb.Fill(new Rectangle(x - 1, y, 3, 3), Hex(0x3A1008) * (0.75f * alpha));
                else
                {
                    sb.Fill(new Rectangle(x, y, 2, 1), (i % 3 == 0 ? Hex(0xFFF6C0) : Hex(0xF6C64A)) * alpha);
                    sb.Fill(new Rectangle(x, y + 1, 2, 1), Hex(0xB8761E) * alpha);
                }
            }
    }

    /// <summary>Thread that hangs down in a loop.</summary>
    static void Loose(SpriteBatch sb, Vector2 a, Vector2 b, float slack, float alpha)
    {
        var last = a;
        for (int i = 1; i <= 24; i++)
        {
            float u = i / 24f;
            var p = Vector2.Lerp(a, b, u) + new Vector2(slack * 0.7f * MathF.Sin(u * MathF.PI * 1.5f), slack * MathF.Sin(u * MathF.PI));
            for (int k = 0; k < 4; k++)
            {
                var q = Vector2.Lerp(last, p, k / 4f);
                sb.Fill(MathF.Round(q.X), MathF.Round(q.Y), 1, 1, (i % 2 == 0 ? Hex(0xFFE28A) : Hex(0xE0A63A)) * alpha);
            }
            last = p;
        }
    }

    /// <summary>The scene is done with it.</summary>
    public void Dispose() => _tape.Dispose();
}
