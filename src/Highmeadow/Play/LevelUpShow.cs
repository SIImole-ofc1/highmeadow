using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A new level: a slice of a tree trunk, with a year ring for every level so far, drops down on a rope, spins like a coin
/// and shows its new number, burnt in and still glowing. Its rings light up from the pith to the bark, and there the
/// leaves, flowers or berries of the season sprout all round it; a ribbon runs out across it, and a paper tag tells what
/// there is to spend and what came with it. Petals (or leaves, or snow) come down, and paper lanterns go up for every
/// fifth level. It plays over the game without stopping it, and waits while there's a boss about.
/// </summary>
public sealed class LevelUpShow
{
    // When what happens, in seconds from the moment it lets go up there.
    const float Delay = 0.45f, Caught = 0.24f, SpinEnd = 1.02f, BrandAt = 1.06f, LeavesAt = 1.36f, RibbonAt = 1.46f, TagAt = 1.78f, Leave = 5.9f, End = 6.4f;
    const float Turns = 2.75f, Thick = 5;

    /// <summary>The pictures of one season (and, the ribbon, for this size of the view), painted ahead.</summary>
    sealed class Kit
    {
        public readonly int Season, Px;
        public readonly Print Leaves, Blooms, Ribbon, Lanterns;
        public const string Words = "Level up!";
        public static int Size => Math.Clamp((int)(HighmeadowGame.ViewH * 0.062f), 16, 24);
        public Kit(int season)
        {
            Season = season;
            Leaves = LeavesOf(season);
            Blooms = BloomsOf(season);
            int px = Px = Size;
            Ribbon = new Print(() => VictoryArt.Ribbon(Words, px, px * 2 / 5, silk: VictoryArt.Meadow), ahead: true);
            Lanterns = new Print(GrowthArt.Lanterns, ahead: true);
        }
    }

    static Kit? _kit;
    static readonly Print?[] LeafSheets = new Print?[4], BloomSheets = new Print?[4];

    /// <summary>The leaves and the flowers of a season, for everything here that grows.</summary>
    internal static Print LeavesOf(int season) => LeafSheets[season & 3] ??= new Print(() => GrowthArt.Leaves(season & 3), ahead: true);
    internal static Print BloomsOf(int season) => BloomSheets[season & 3] ??= new Print(() => GrowthArt.Blooms(season & 3), ahead: true);

    /// <summary>Has what every level needs painted ahead, on another thread.</summary>
    public static void GetReady()
    {
        int season = Math.Max(0, NoticeBoard.Season);
        if (_kit is { } had && had.Season == season && had.Px == Kit.Size) return;
        var old = _kit;
        _kit = new Kit(season);
        old?.Ribbon.Dispose();
        old?.Lanterns.Dispose();
    }

    /// <summary>The pictures of one slice: with the number it had, and the one it gets.</summary>
    sealed class Disc : IDisposable
    {
        public readonly int R, Level;
        public readonly Print Face, Back, Edge, Brand, Hot, Pulse;
        public Disc(int level, int season)
        {
            Level = level;
            int r = R = GrowthArt.SliceSize(HighmeadowGame.ViewH, level);
            Face = new Print(() => GrowthArt.Slice(r, level, season), ahead: true);
            Back = new Print(() => GrowthArt.Slice(r, level, season, back: true), ahead: true);
            Edge = new Print(() => GrowthArt.SliceEdge(r), ahead: true);
            Brand = new Print(() => GrowthArt.Brand(r, level, hot: false), ahead: true);
            Hot = new Print(() => GrowthArt.Brand(r, level, hot: true), ahead: true);
            Pulse = new Print(() => GrowthArt.Pulse(r, level), ahead: true);
        }

        public bool Ready => Face.Done && Back.Done && Edge.Done && Brand.Done && Hot.Done && Pulse.Done;
        public void Dispose() { foreach (var p in new[] { Face, Back, Edge, Brand, Hot, Pulse }) p.Dispose(); }
    }

    struct Petal { public Vector2 P; public float Fall, Phase, Turn; public int Size; public Color C; }
    struct Lantern { public Vector2 P; public float Up, Phase; public int Kind; }
    struct Spark { public Vector2 P, V; public float Life, Max; public Color C; }

    static readonly uint[][] Tints =
    {
        new uint[] { 0xFFE6EE, 0xF8B4CC, 0xFFFDF4, 0xF096B4 }, new uint[] { 0xFFE25A, 0xFFFFF6, 0x8CC84A, 0xF2BE36 },
        new uint[] { 0xE0702A, 0xF0B43C, 0xB83A1E, 0xFBE080 }, new uint[] { 0xFFFFFF, 0xE2EEF8, 0xC4DAF0, 0xFFFFFF },
    };

    static readonly string[] Sayings =
    {
        "One more ring in the wood", "Deeper roots", "A good year", "Taller than last week", "Sun and rain did you good", "Still growing",
        "Stronger wood", "New leaves on the old tree", "The valley noticed", "Rooted here now", "A harder bark", "Up towards the light",
    };

    readonly List<Petal> _petals = new();
    readonly List<Lantern> _lanterns = new();
    readonly List<Spark> _sparks = new();
    readonly Random _rng = new();
    Disc? _disc;
    Print? _oldBrand;
    int _old, _points, _season, _petalsLeft, _lanternsLeft;
    float _t = End, _petalWait, _lanternWait;
    Prize _gift;
    string _saying = "";
    bool _again, _standing;
    (int Level, int Points)? _next;

    /// <summary>Plays a sound: set by the scene.</summary>
    public Action<string, float>? Sound { get; set; }
    /// <summary>The number has been burnt in: what happens round the farmer begins (true for the big levels).</summary>
    public Action<bool>? Grown { get; set; }

    /// <summary>True while any of it is still on the screen.</summary>
    public bool Busy => _t < End || _petals.Count > 0 || _lanterns.Count > 0;
    /// <summary>The slice has come down, and hasn't gone yet.</summary>
    public bool Hanging => _t is >= 0 and < End;
    /// <summary>Whether the slice hangs there with its new number.</summary>
    public bool Shown => _t is > BrandAt and < Leave;
    public int Level => _disc?.Level ?? 0;
    static bool Big(int level) => level % 5 == 0;

    /// <summary>Starts the show for a level just reached, with this many skill points waiting.</summary>
    public void Start(int level, int points)
    {
        // A second level right after the first: the slice takes another spin.
        if (_t < Leave - 0.2f && _disc != null)
        {
            if (_t < Caught) { _points = points; Take(level); }
            else _next = (level, points);
            return;
        }
        _t = -Delay;
        _again = _standing = false;
        _points = points;
        _old = level - 1;
        Take(level);
    }

    void Take(int level)
    {
        GetReady();
        _season = Math.Max(0, NoticeBoard.Season);
        if (_disc?.Level != level)
        {
            _disc?.Dispose();
            _disc = new Disc(level, _season);
        }
        int r = _disc!.R, old = _old;
        _oldBrand?.Dispose();
        _oldBrand = old > 0 ? new Print(() => GrowthArt.Brand(r, old, hot: false), ahead: true) : null;
        _gift = Achievements.GiftFor(level);
        _saying = Big(level) ? $"{level} rings strong" : Sayings[(level * 7 + level / 12) % Sayings.Length];
        _petalsLeft = Big(level) ? 64 : 36;
        _lanternsLeft = level % 10 == 0 ? 22 : Big(level) ? 11 : 0;
        (_petalWait, _lanternWait) = (0, 0);
    }

    /// <summary>Something bigger has begun: it's over at once.</summary>
    public void Cut()
    {
        _t = End;
        _next = null;
        _petalsLeft = _lanternsLeft = 0;
        _petals.Clear();
        _lanterns.Clear();
        _sparks.Clear();
    }

    /// <summary>For looks at it: straight to this moment.</summary>
    public void Skip(float to) { while (_t < to) Update(1 / 60f, false); }

    float R(float lo, float hi) => lo + (float)_rng.NextDouble() * (hi - lo);
    static float Smooth(float q) { q = Math.Clamp(q, 0, 1); return q * q * (3 - 2 * q); }
    static float OutBack(float q) { q = Math.Clamp(q, 0, 1) - 1; return 1 + 2.7f * q * q * q + 1.7f * q * q; }

    /// <param name="wait">There's a boss about, or a page is open: it isn't begun yet, and if it has begun, it makes way.</param>
    public void Update(float dt, bool wait)
    {
        if (!Busy) return;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        if (_t < End)
        {
            if (wait && _t is >= 0 and < Leave)
            {
                _t = _t < TagAt ? End : Leave;
                _petalsLeft = _lanternsLeft = 0;
                _next = null;
                Sound?.Invoke("sliceup", 0.35f);
            }
            float before = _t;
            // Not before it has been painted.
            if (_t + dt < 0 || !wait && _disc is { Ready: true } || _t >= 0) _t += dt;
            bool At(float when) => before < when && _t >= when;
            if (At(0) && !_again) Sound?.Invoke("slicefall", 0.6f);
            if (At(Caught)) Sound?.Invoke(_again ? "slicespin" : "slicecatch", 0.6f);
            if (At(BrandAt))
            {
                Sound?.Invoke("brand", 0.55f);
                Sound?.Invoke(Big(Level) ? "levelup5" : "levelup", 0.75f);
                Grown?.Invoke(Big(Level));
                Embers(26);
            }
            if (At(LeavesAt) && !_standing) Sound?.Invoke("sprout", 0.5f);
            if (At(RibbonAt) && !_standing) Sound?.Invoke("ribbon", 0.4f);
            if (At(Leave)) Sound?.Invoke("sliceup", 0.45f);
            if (_next is { } next && _t > TagAt + 1.1f && _t < Leave)
            {
                _old = Level;
                _points = next.Points;
                _next = null;
                Take(next.Level);
                _again = _standing = true;
                _t = Caught - 0.02f;
            }
            if (_t >= End) _next = null;
        }
        if (_t > BrandAt && _t < Leave)
        {
            // Petals and lanterns, spread over the first seconds.
            _petalWait -= dt;
            while (_petalsLeft > 0 && _petalWait <= 0)
            {
                _petalsLeft--;
                _petalWait += Big(Level) ? 0.045f : 0.07f;
                _petals.Add(new Petal { P = new Vector2(R(-10, vw + 50), R(-14, -4)), Fall = R(22, 50) * (_season == 3 ? 0.8f : 1), Phase = R(0, 6.3f), Turn = R(3, 7), Size = 2 + _rng.Next(vh > 330 ? 3 : 2), C = Hex(Tints[_season][_rng.Next(4)]) });
            }
            _lanternWait -= dt;
            while (_lanternsLeft > 0 && _lanternWait <= 0)
            {
                _lanternsLeft--;
                _lanternWait += 0.12f;
                _lanterns.Add(new Lantern { P = new Vector2(R(10, vw - 10), vh + R(12, 60)), Up = R(26, 46), Phase = R(0, 6.3f), Kind = _rng.Next(GrowthArt.LanternKinds) });
            }
        }
        for (int i = _petals.Count - 1; i >= 0; i--)
        {
            var p = _petals[i];
            p.P += new Vector2(MathF.Sin(_t * 1.7f + p.Phase) * 20 - 8, p.Fall) * dt;
            if (p.P.Y > vh + 6) _petals.RemoveAt(i);
            else _petals[i] = p;
        }
        for (int i = _lanterns.Count - 1; i >= 0; i--)
        {
            var l = _lanterns[i];
            l.Phase += dt;
            l.P += new Vector2(MathF.Sin(l.Phase * 0.9f) * 7, -l.Up) * dt;
            if (l.P.Y < -30) _lanterns.RemoveAt(i);
            else _lanterns[i] = l;
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.V.Y += 130 * dt;
            s.P += s.V * dt;
            s.Life -= dt;
            if (s.Life <= 0) _sparks.RemoveAt(i);
            else _sparks[i] = s;
        }
        // (Petals still falling when it's over need the clock too.)
        if (_t >= End) _t += dt;
    }

    /// <summary>Sparks off the hot iron, counted from the middle of the slice.</summary>
    void Embers(int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = R(0, MathF.Tau), life = R(0.35f, 0.95f);
            _sparks.Add(new Spark { P = new Vector2(MathF.Cos(a) * R(2, 14), MathF.Sin(a) * R(2, 9)), V = new Vector2(MathF.Cos(a) * R(20, 85), MathF.Sin(a) * R(20, 60) - R(20, 60)), Life = life, Max = life, C = _rng.Next(3) == 0 ? Hex(0xFFF3B4) : Hex(0xFFA83A) });
        }
    }

    // ───────────────────────── Drawing it ─────────────────────────

    /// <summary>What comes down and goes up, behind everything written on the screen.</summary>
    public void DrawUnder(SpriteBatch sb)
    {
        if (!Busy) return;
        if (_kit?.Lanterns.Tex is { } sheet)
            foreach (var l in _lanterns)
            {
                int x = (int)MathF.Round(l.P.X), y = (int)MathF.Round(l.P.Y);
                float flame = 0.85f + 0.15f * MathF.Sin(l.Phase * 9) * MathF.Sin(l.Phase * 5.3f), a = Math.Clamp(l.P.Y / 50, 0, 1);
                sb.Draw(Gfx.Glow, new Rectangle(x - 20, y - 16, 40, 40), Lit(Hex(0xFFA84A)) * (0.34f * flame * a));
                sb.Draw(sheet, new Vector2(x, y), new Rectangle(l.Kind * GrowthArt.LanternW, 0, GrowthArt.LanternW, GrowthArt.LanternH), Color.White * a, MathF.Cos(l.Phase * 0.9f) * 0.08f, new Vector2(GrowthArt.LanternW / 2, 9), 1, SpriteEffects.None, 0);
            }
        foreach (var p in _petals)
        {
            float w = MathF.Sin(_t * p.Turn + p.Phase);
            int across = Math.Max(1, (int)MathF.Round(MathF.Abs(w) * p.Size)), x = (int)p.P.X, y = (int)p.P.Y;
            if (_season == 3) across = p.Size - 1;
            var c = w > 0 || _season == 3 ? p.C : p.C.Mul(0.80f);
            sb.Fill(new Rectangle(x, y, across, _season == 3 ? across : p.Size), c);
            if (_season != 3) sb.Fill(new Rectangle(x + across, y - 1, 1, 1), c);
        }
    }

    static Color Lit(Color c) => new(c.R, c.G, c.B, (byte)0);

    public void Draw(SpriteBatch sb, float time)
    {
        if (_t is < 0 or >= End || _disc is not { } disc || _kit is not { } kit) return;
        if (disc.Face.Tex is not { } face || disc.Back.Tex is not { } back || disc.Edge.Tex is not { } edge || disc.Brand.Tex is not { } brand || disc.Hot.Tex is not { } hot || disc.Pulse.Tex is not { } pulse) return;
        int vw = HighmeadowGame.ViewW, r = disc.R, top = 7 + r / 6;
        float q = _t - Caught, away = MathF.Max(0, _t - Leave), swing = _again ? 0.35f : 1;

        // ── Where it hangs: caught by its rope it gives, swings, and turns to and fro on it until it hangs still ──
        float x = vw / 2, y = top + r;
        if (q < 0) y -= (y + r + 10) * (1 - (_t / Caught) * (_t / Caught)) * (_again ? 0 : 1);
        else
        {
            y += 8 * swing * MathF.Exp(-6 * q) * MathF.Sin(19 * q);
            x += 6 * swing * MathF.Exp(-1.2f * q) * MathF.Sin(3.6f * q) + 0.8f * MathF.Sin(_t * 1.4f);
        }
        // (A little down first, then up and away.)
        y += 5 * MathF.Sin(MathF.Min(1, away / 0.12f) * MathF.PI) - 1500 * MathF.Pow(MathF.Max(0, away - 0.10f), 2);
        float lean = -(x - vw / 2) / 62f;
        const float slow = 5;
        float left = SpinEnd - _t, from = _again ? Caught : 0, all = SpinEnd - from, bend = (Turns * MathF.Tau - slow * all) / (all * all);
        float turn = left > 0 ? -(slow * MathF.Min(left, all) + bend * MathF.Min(left, all) * MathF.Min(left, all)) : slow / 8 * MathF.Exp(-2.4f * -left) * MathF.Sin(8 * -left);
        if (away > 0) turn += 60 * away * away;
        float cos = MathF.Cos(turn), sin = MathF.Sin(turn);

        // ── The rope, and the iron ring it's tied to ──
        var rope = BoughMenu.Cord();
        var hook = new Vector2(x, y) + new Vector2(MathF.Sin(lean) * (r + 3), -MathF.Cos(lean) * (r + 3));
        if (hook.Y > 0)
        {
            int len = Math.Min(rope.Height, (int)hook.Y + 10);
            sb.Draw(rope, new Vector2(MathF.Round(hook.X), MathF.Round(hook.Y)), new Rectangle(0, rope.Height - len, rope.Width, len), Color.White, lean * 0.6f, new Vector2(rope.Width / 2, len), 1, SpriteEffects.None, 0);
            int hx = (int)MathF.Round(hook.X), hy = (int)MathF.Round(hook.Y);
            int wide = Math.Max(1, (int)MathF.Round(3 * MathF.Abs(cos)));
            sb.Fill(new Rectangle(hx - wide, hy - 1, wide * 2 + 1, 6), Hex(0x15171C));
            sb.Fill(new Rectangle(hx - wide + 1, hy, Math.Max(1, wide * 2 - 1), 4), Hex(0x868E96));
            if (wide > 2) sb.Fill(new Rectangle(hx - wide + 2, hy + 1, wide * 2 - 3, 2), Hex(0x2A1E16));
        }

        float leaves = _standing ? 9 : _t - LeavesAt;
        var mid = new Vector2(MathF.Round(x), MathF.Round(y));
        // The light the iron throws on it all, for a moment.
        float heat = _t < BrandAt ? 0 : MathF.Exp(-(_t - BrandAt) * 2.1f), flash = _t < BrandAt ? 0 : MathF.Exp(-(_t - BrandAt) * 9);
        if (flash > 0.02f) sb.Draw(Gfx.Glow, new Rectangle((int)mid.X - r * 2, (int)mid.Y - r * 2, r * 4, r * 4), Lit(Hex(0xFFB04A)) * (0.8f * flash));

        // ── The slice: as thick as a hand, so its bark is seen when it's turned ──
        var o = new Vector2(face.Width / 2, face.Height / 2);
        var size = new Vector2(MathF.Max(0.03f, MathF.Abs(cos)), 1);
        // A ring more than it had: it swells a little as the light gets to the bark.
        float swell = 1 + 0.07f * MathF.Exp(-MathF.Pow((_t - LeavesAt) / 0.10f, 2));
        size *= swell;
        Vector2 Off(float z) => new(z * sin * MathF.Cos(lean), z * sin * MathF.Sin(lean));
        sb.Draw(edge, mid + new Vector2(3, 5), null, Color.Black * 0.30f, lean, o, size, SpriteEffects.None, 0);
        bool front = cos > 0;
        int steps = Math.Max(1, (int)MathF.Ceiling(Thick * MathF.Abs(sin)));
        for (int i = 0; i <= steps; i++) sb.Draw(edge, mid + Off((front ? 1 : -1) * (Thick * i / steps - Thick / 2)), null, Color.White, lean, o, size, SpriteEffects.None, 0);
        var at = mid + Off((front ? 1 : -1) * Thick / 2);
        float lit = 1 - 0.38f * MathF.Abs(sin);
        var shade = new Color(lit, lit, lit);
        sb.Draw(front ? face : back, at, null, shade, lean, o, size, SpriteEffects.None, 0);
        if (front)
        {
            // Till its last half turn it's the old number that comes round.
            bool fresh = turn > -MathF.PI;
            if (!fresh) { if (_oldBrand?.Tex is { } was) sb.Draw(was, at, null, shade, lean, o, size, SpriteEffects.None, 0); }
            else if (_t >= BrandAt)
            {
                sb.Draw(brand, at, null, shade, lean, o, size, SpriteEffects.None, 0);
                if (heat > 0.01f) sb.Draw(hot, at, null, Color.White * MathF.Min(1, heat * 1.25f), lean, o, size, SpriteEffects.None, 0);
                float run = (_t - BrandAt) / (LeavesAt - BrandAt + 0.12f);
                if (run < 1)
                {
                    // The heat runs outwards through the rings.
                    float k = run * (GrowthArt.PulseSteps - 1);
                    int w = pulse.Width / GrowthArt.PulseSteps;
                    for (int i = (int)k; i <= Math.Min((int)k + 1, GrowthArt.PulseSteps - 1); i++)
                        sb.Draw(pulse, at, new Rectangle(i * w, 0, w, pulse.Height), Lit(Hex(0xFFC45A)) * (0.95f * (1 - MathF.Abs(k - i))), lean, o, size, SpriteEffects.None, 0);
                }
            }
            // A glint as it turns past the light.
            float glint = MathF.Exp(-MathF.Pow((MathF.IEEERemainder(turn, MathF.Tau) + 0.45f) / 0.16f, 2));
            if (glint > 0.03f && _t < SpinEnd) sb.Draw(face, at, null, Lit(Color.White) * (0.6f * glint), lean, o, size, SpriteEffects.None, 0);
        }

        if (leaves > 0) Wreath(sb, kit, mid, r, cos, leaves, time);
        foreach (var s in _sparks)
        {
            var p = mid + s.P;
            sb.Fill(new Rectangle((int)p.X, (int)p.Y, s.Life > s.Max * 0.6f ? 2 : 1, 1), s.C * Math.Min(1, s.Life / s.Max * 2));
        }
        if (_standing || _t > RibbonAt) Banner(sb, kit, vw, (int)(mid.Y + r * 0.50f), mid.X - vw / 2, _standing ? 9 : _t - RibbonAt, _standing ? 9 : _t - TagAt);
    }

    /// <summary>The leaves and flowers round it: they sprout at its foot, on both sides, and meet at the top.</summary>
    static void Wreath(SpriteBatch sb, Kit kit, Vector2 mid, int r, float cos, float t, float time)
    {
        if (kit.Leaves.Tex is not { } leaves || kit.Blooms.Tex is not { } blooms) return;
        int n = (int)MathF.Round(r * 0.54f);
        const float gap = 0.030f;
        (Vector2 At, float Way) Spot(int side, float k, float lean, float outside)
        {
            float a = MathF.PI / 2 - side * (0.30f + k / (n - 1f) * (MathF.PI - 0.30f - 0.24f)), c = MathF.Cos(a), s = MathF.Sin(a);
            // Along the bark, upwards, and more or less away from it.
            var way = new Vector2(s, -c) * side + new Vector2(c, s) * lean;
            return (mid + new Vector2(c * cos * (r + outside), s * (r + outside)), MathF.Atan2(way.Y, way.X * cos));
        }
        for (int layer = 0; layer < 2; layer++)
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < n; k++)
                {
                    if ((k % 2 == 0) != (layer == 0)) continue;
                    float g = (t - k * gap) / 0.18f;
                    if (g <= 0) continue;
                    var (at, way) = Spot(side, k, layer == 0 ? 1.15f : k % 4 == 1 ? 0.10f : -0.35f, layer == 0 ? -1 : 1);
                    // (They stir a little in the wind.)
                    way += 0.13f * MathF.Sin(time * 2.1f + k * 0.8f + side);
                    Leaf(sb, leaves, at, way, (k + (side > 0 ? 1 : 0)) % GrowthArt.LeafKinds, g, Color.White);
                }
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                float k = n * (0.24f + 0.235f * i) + (side > 0 ? 0.6f : 0), g = (t - 0.10f - k * gap) / 0.26f;
                if (g <= 0) continue;
                var (at, _) = Spot(side, k, 0, 1.5f);
                Bloom(sb, blooms, at, (i + (side > 0 ? 1 : 0)) % GrowthArt.BloomKinds, g, Color.White);
            }
    }

    /// <summary>One leaf with its foot here, pointing this way; grown: 0 a bud, 1 and more all of it.</summary>
    internal static void Leaf(SpriteBatch sb, Texture2D sheet, Vector2 foot, float way, int kind, float grown, Color tint)
    {
        const int cell = GrowthArt.LeafCell;
        int step = Math.Clamp((int)(grown * GrowthArt.LeafSteps), 0, GrowthArt.LeafSteps - 1);
        int turn = ((int)MathF.Round(way / MathF.Tau * GrowthArt.LeafTurns) % GrowthArt.LeafTurns + GrowthArt.LeafTurns) % GrowthArt.LeafTurns;
        sb.Draw(sheet, new Vector2(MathF.Round(foot.X) - cell / 2, MathF.Round(foot.Y) - cell / 2), new Rectangle((step * GrowthArt.LeafTurns + turn) * cell, kind * cell, cell, cell), tint);
    }

    internal static void Bloom(SpriteBatch sb, Texture2D sheet, Vector2 mid, int kind, float grown, Color tint)
    {
        const int cell = GrowthArt.BloomCell;
        int step = Math.Clamp((int)(grown * GrowthArt.BloomSteps), 0, GrowthArt.BloomSteps - 1);
        sb.Draw(sheet, new Vector2(MathF.Round(mid.X) - cell / 2, MathF.Round(mid.Y) - cell / 2), new Rectangle(step * cell, kind * cell, cell, cell), tint);
    }

    /// <summary>The ribbon across its foot, and the tag that hangs from it.</summary>
    void Banner(SpriteBatch sb, Kit kit, int vw, int y, float off, float t, float tag)
    {
        if (kit.Ribbon.Tex is not { } ribbon) return;
        int cx = vw / 2 + (int)MathF.Round(off * 0.6f);
        if (tag > 0) Tag(sb, cx, y + ribbon.Height * 3 / 5, ribbon.Height * 2 / 5, tag);
        int rw = Math.Min(ribbon.Width, (int)(ribbon.Width * OutBack(t / 0.28f))) / 2 * 2;
        if (rw < 4) return;
        var src = new Rectangle((ribbon.Width - rw) / 2, 0, rw, ribbon.Height);
        sb.Draw(ribbon, new Vector2(cx - rw / 2 + 2, y + 4), src, Color.Black * 0.32f);
        sb.Draw(ribbon, new Vector2(cx - rw / 2, y), src, Color.White);
        float shine = (t - 0.45f) / 0.5f;
        if (shine is >= 0 and < 1) Star(sb, new Vector2(cx + (shine - 0.5f) * ribbon.Width * 0.62f, y + ribbon.Height * 0.32f), 7 * MathF.Sin(MathF.PI * shine));
    }

    /// <summary>What there is to spend, and what came with the level.</summary>
    /// <param name="under">So much of its top is hidden behind the ends of the ribbon.</param>
    void Tag(SpriteBatch sb, int cx, int y, int under, float t)
    {
        var f = Gfx.Font;
        string points = _points == 1 ? "A skill point to spend" : $"{_points} skill points to spend";
        string gold = $"{_gift.Gold:N0}g";
        const int say = 10;
        int capW = Gfx.KeyCapWidth("K"), leftW = Math.Max(f.Measure(points) + 5 + capW, Lettering.Measure(_saying, say));
        bool item = _gift.Item != null;
        int rightW = Math.Max(f.Measure(gold) + Sprites.Coin.Width + 3, item ? 16 + (_gift.Count > 1 ? 14 : 0) : 0);
        int w = leftW + rightW + 35, h = under + 28;
        float drop = OutBack(t / 0.30f);
        int down = (int)((h + 5) * MathF.Max(0, drop));
        if (down < 4) return;
        // It slides out from behind the ribbon.
        var clip = new Rectangle(cx - w / 2 - 6, y, w + 12, down + 60);
        Scroller.BeginClip(sb, clip);
        var r = new Rectangle(cx - w / 2, y + down - h, w, h);
        QuestPaper.Sheet(sb, r);
        int lx = r.X + 10;
        Lettering.Draw(sb, _saying, new Vector2(lx + (leftW - Lettering.Measure(_saying, say)) / 2, r.Y + under + 11), say, Lettering.Brown);
        int px = lx + (leftW - f.Measure(points) - 5 - capW) / 2;
        f.Draw(sb, points, new Vector2(px, r.Y + under + 16), Hex(0x3F7A2A));
        sb.KeyCap(new Vector2(px + f.Measure(points) + 5, r.Y + under + 14), "K");
        // A fold, and beside it the gift.
        int fold = r.Right - rightW - 16;
        for (int i = 0; i < h - 8; i += 3) sb.Fill(new Rectangle(fold, r.Y + 5 + i, 1, 2), Hex(0xCDB483));
        int gx = fold + 8, gy = r.Y + under + (item ? -1 : 8);
        sb.Draw(Sprites.Coin, new Vector2(gx, gy - 1), Color.White);
        f.Draw(sb, gold, new Vector2(gx + Sprites.Coin.Width + 3, gy), Hex(0x8A5A14));
        if (item)
        {
            sb.Draw(Sprites.Icon(_gift.Item!), new Vector2(gx, gy + 8), Color.White);
            if (_gift.Count > 1) f.Draw(sb, $"x{_gift.Count}", new Vector2(gx + 18, gy + 13), Hex(0x4A2C1A));
        }
        Scroller.EndClip(sb);
    }

    /// <summary>A four-pointed glint.</summary>
    static void Star(SpriteBatch sb, Vector2 p, float size)
    {
        int n = (int)MathF.Round(size), x = (int)MathF.Round(p.X), y = (int)MathF.Round(p.Y);
        if (n < 1) return;
        sb.Fill(new Rectangle(x - n, y, n * 2 + 1, 1), Color.White * 0.9f);
        sb.Fill(new Rectangle(x, y - n, 1, n * 2 + 1), Color.White * 0.9f);
        int m = n / 3;
        sb.Fill(new Rectangle(x - m, y - 1, m * 2 + 1, 3), Color.White * 0.9f);
        sb.Fill(new Rectangle(x - 1, y - m, 3, m * 2 + 1), Color.White * 0.9f);
    }
}
