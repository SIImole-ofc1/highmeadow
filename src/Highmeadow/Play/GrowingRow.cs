using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The loading bar: the farm's own soil, cut through, along the bottom of the screen. The player's farmer walks along
/// it with the watering can, and wherever they've been the seeds come up; when everything is loaded the row is ripe from
/// end to end, the lamp at the gate goes on and the farmer jumps for joy. If loading stalls they put the can down and
/// look about, yawn, or sit. The soil underneath is where the words go.
/// </summary>
public sealed class GrowingRow
{
    /// <summary>How much of the bottom of the screen the soil takes.</summary>
    public const int Height = 46;
    /// <summary>The room to leave a picture behind it: all but a little of what the soil hides is left out.</summary>
    public static Inset Room => new(0, Height - HighmeadowGame.ViewH / 16);
    /// <summary>Grass standing up from the soil's top, on its picture.</summary>
    const int Over = 7;
    const int First = 27, Step = 14, Gate = 25;

    sealed record Art(int W, Canvas Ground, Canvas Crops, Canvas Farmer, Canvas Things);

    struct Plant
    {
        public int X, Kind;
        /// <summary>Seconds since it was watered (below 0: not yet), and how quick a grower it is.</summary>
        public float T, Quick;
    }

    struct Drop { public float X, Y, Vx, Vy; public bool On; }

    readonly Appearance _look;
    readonly string[] _kinds;
    readonly Random _rng = new();
    readonly Drop[] _drops = new Drop[48];
    Plant[] _plants = Array.Empty<Plant>();
    Task<Art>? _job;
    Texture2D? _ground, _crops, _farmer, _things;
    int _w;
    float _t, _x = First - 12, _still, _done, _hop, _hopV, _pour, _in, _speed;
    int _hops;
    bool _walking;

    static readonly Rectangle Can = new(0, 0, 14, 10), CanDown = new(0, 11, 14, 9), Lamp = new(16, 0, 20, 40);

    static int Top => HighmeadowGame.ViewH - Height;
    static int End => HighmeadowGame.ViewW - Gate - 24;

    /// <summary>Where words can go in the soil: beside each other a wide part on the left and a narrow one on the right.</summary>
    public static Rectangle Words => new(16, Top + 12, HighmeadowGame.ViewW - 32, Height - 16);

    public GrowingRow(Appearance look, Season? season, bool now = false)
    {
        _look = look.Clone();
        // What grows this season, a few of each kind beside each other; any season's if it isn't known.
        var fit = CropDb.All.Where(c => season == null || c.Seasons.Contains(season.Value)).Select(c => c.Id).OrderBy(_ => _rng.Next()).ToArray();
        _kinds = fit.Length > 0 ? fit : new[] { "wheat" };
        Paint(now);
    }

    void Paint(bool now)
    {
        _w = HighmeadowGame.ViewW;
        int w = _w;
        Art Make() => new(w, Ground(w), Sprites.PaintCropRows(_kinds), Sprites.PaintFarmerSheet(_look), Things());
        _job = now ? Task.FromResult(Make()) : Task.Run(Make);
        var was = _plants;
        int n = Math.Max(0, (End - 6 - First) / Step + 1);
        _plants = new Plant[n];
        int kind = 0, left = 0;
        for (int i = 0; i < n; i++)
        {
            if (left-- <= 0) { kind = (kind + 1) % _kinds.Length; left = 2 + _rng.Next(3); }
            _plants[i] = new Plant { X = First + i * Step, Kind = kind, T = i < was.Length ? was[i].T : -1, Quick = 0.8f + 0.5f * (float)_rng.NextDouble() };
        }
    }

    // ───────────────────────── Every frame ─────────────────────────

    /// <summary>shown: how much is loaded, 0 to 1. ready: all of it, and the player may go on.</summary>
    public void Update(float dt, float shown, bool ready)
    {
        _t += dt;
        if (_job is { IsCompleted: true } done)
        {
            _job = null;
            if (done.IsCompletedSuccessfully)
            {
                LetGo();
                var a = done.Result;
                (_ground, _crops, _farmer, _things) = (Hang(a.Ground), Hang(a.Crops), Hang(a.Farmer), Hang(a.Things));
            }
            else Console.WriteLine("Couldn't paint the row: " + done.Exception?.GetBaseException());
        }
        if (_job == null && _w != HighmeadowGame.ViewW) Paint(false);
        if (_ground != null) _in = Math.Min(1, _in + dt * 2.5f);

        // Along the row to where the loading has got: at a walk, or quicker to keep up.
        float goal = First - 12 + (End - First + 12) * shown, gap = goal - _x;
        _walking = MathF.Abs(gap) > 0.6f && !ready;
        if (_walking)
        {
            float step = (34 + MathF.Abs(gap) * 3.6f) * dt;
            float go = Math.Clamp(gap, -step, step);
            _x += go;
            _speed = go / Math.Max(dt, 1e-4f);
            _still = 0;
        }
        else (_still, _speed) = (_still + dt, 0);
        _pour = Math.Clamp(_pour + (_walking ? dt * 6 : -dt * 4), 0, 1);

        // Whatever the water has reached comes up. (At the end, all of it.)
        for (int i = 0; i < _plants.Length; i++)
        {
            ref var p = ref _plants[i];
            if (p.T >= 0) p.T += dt * p.Quick;
            else if (_x + 14 >= p.X && _in > 0 || ready) p.T = 0;
        }
        if (_walking && _pour > 0.5f)
            for (int k = 0; k < 2; k++)
            {
                int i = Array.FindIndex(_drops, d => !d.On);
                if (i >= 0 && _rng.NextDouble() < 0.6)
                    _drops[i] = new Drop { On = true, X = _x + 16 + _rng.Next(3), Y = Top - 5, Vx = _speed + 10 + 22 * (float)_rng.NextDouble(), Vy = 4 + 16 * (float)_rng.NextDouble() };
            }
        for (int i = 0; i < _drops.Length; i++)
        {
            ref var d = ref _drops[i];
            if (!d.On) continue;
            d.Vy += 190 * dt;
            d.X += d.Vx * dt;
            d.Y += d.Vy * dt;
            if (d.Y > Top + 1) d.On = false;
        }

        if (!ready) return;
        // Two jumps for joy.
        if (_done == 0) _hopV = -96;
        _done += dt;
        if (_hopV != 0 || _hop < 0)
        {
            _hopV += 390 * dt;
            _hop += _hopV * dt;
            if (_hop >= 0) (_hop, _hopV) = (0, _hops++ < 1 ? -74 : 0);
        }
    }

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>light is the colour of the light in the picture behind.</summary>
    public void Draw(SpriteBatch sb, Color light, float a)
    {
        a *= _in;
        if (_ground == null || a <= 0) return;
        int top = Top;
        var tint = light * a;
        // A little dark behind the row, so it stands out from any picture.
        sb.Draw(Gfx.FadeDown, new Rectangle(0, top - 34, _w, 34), null, Hex(0x0A0708) * (0.42f * a), 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);

        // The lamp at the end of the row, lit when it's time.
        int gx = HighmeadowGame.ViewW - Gate;
        sb.Draw(_things!, new Vector2(gx - 10, top - 38), Lamp, tint);
        float on = Math.Min(1, _done * 3);
        if (on > 0)
        {
            float f = 0.86f + 0.14f * MathF.Sin(_t * 9) * MathF.Sin(_t * 5.3f);
            sb.Fill(gx - 7, top - 28, 5, 6, Hex(0xFFE9A0) * (on * a));
            var glow = Hex(0xFFB04A) * (0.55f * on * f * a);
            glow.A = 0;
            sb.Draw(Gfx.Glow, new Rectangle(gx - 5 - 34, top - 25 - 34, 68, 68), glow);
        }

        foreach (var p in _plants) DrawPlant(sb, p, top, tint, a);
        sb.Draw(_ground, new Vector2(0, top - Over), tint);
        foreach (var p in _plants) DrawRoots(sb, p, top, a);
        // Wet soil as far as the water has got.
        int wet = (int)Math.Clamp(_x + 18, 0, _w);
        sb.Fill(new Rectangle(0, top + 1, wet, 4), Hex(0x0C0608) * (0.34f * a));

        foreach (var d in _drops)
            if (d.On) sb.Fill(d.X, d.Y, 1, 2, Hex(0x9AD4F4) * a);
        DrawFarmer(sb, top, tint, a);
        if (_done > 0) DrawButterflies(sb, top, a);
    }

    static float Grown(float t) => t < 0 ? 0 : t < 0.16f ? 0 : t < 0.5f ? 1 : t < 0.95f ? 2 : t < 1.5f ? 3 : 4;

    void DrawPlant(SpriteBatch sb, Plant p, int top, Color tint, float a)
    {
        int stage = (int)Grown(p.T);
        // It springs up with a little stretch each time it grows.
        float since = p.T - (stage switch { 1 => 0.16f, 2 => 0.5f, 3 => 0.95f, 4 => 1.5f, _ => -9f });
        float up = since is >= 0 and < 0.24f ? 0.72f + 0.5f * MathF.Sin(since / 0.24f * MathF.PI * 0.78f) : 1;
        var src = new Rectangle(stage * 16, p.Kind * 32, 16, 32);
        sb.Draw(_crops!, new Vector2(p.X, top + 1), src, tint, 0, new Vector2(8, 28), new Vector2(2 - MathF.Min(1.2f, up), up), SpriteEffects.None, 0);
        if (stage < 4) return;
        // Ripe ones catch the light now and then, and all of them one after another when the row is done.
        float w = (_t * 0.31f + p.X * 0.137f) % 1, wave = _done > 0 ? 1 - MathF.Abs(_done * 330 - p.X) / 40 : 0;
        float shine = Math.Max(w < 0.08f ? MathF.Sin(w / 0.08f * MathF.PI) * 0.8f : 0, wave);
        if (shine <= 0.05f) return;
        int sx = p.X - 3 + p.X * 7 % 7, sy = top - 12 - p.X * 5 % 8;
        var c = Hex(0xFFF6CC) * (shine * a);
        sb.Fill(sx, sy, 1, 1, Color.White * (shine * a));
        sb.Fill(sx - 1, sy, 1, 1, c); sb.Fill(sx + 1, sy, 1, 1, c);
        sb.Fill(sx, sy - 1, 1, 1, c); sb.Fill(sx, sy + 1, 1, 1, c);
    }

    /// <summary>What goes on underneath: pale roots reaching down as the plant comes up.</summary>
    void DrawRoots(SpriteBatch sb, Plant p, int top, float a)
    {
        if (p.T < 0.16f) return;
        int len = (int)Math.Min(8, 2 + p.T * 4);
        var c = Hex(0xD8B88C) * (0.5f * a);
        int x = p.X;
        for (int q = 0; q < len; q++)
        {
            if (N.H(p.X, q, 3) < 0.3f) x += N.H(p.X, q, 4) < 0.5f ? 1 : -1;
            sb.Fill(x, top + 2 + q, 1, 1, c * (1 - q / 11f));
            if (q is 3 or 6) { int sd = N.H(p.X, q, 5) < 0.5f ? 1 : -1; sb.Fill(x + sd, top + 3 + q, 1, 1, c * 0.7f); sb.Fill(x + sd * 2, top + 4 + q, 1, 1, c * 0.5f); }
        }
    }

    void DrawFarmer(SpriteBatch sb, int top, Color tint, float a)
    {
        int x = (int)MathF.Round(_x), y = top + (int)MathF.Round(_hop);
        int dir = 3, frame;
        bool canDown = false, flip = false;
        string? over = null;
        if (_done > 0)
        {
            canDown = true;
            dir = 0;
            float d = _done - 0.9f;
            // Arms up through the jumps, then a dance, a wave, a dance.
            frame = d < 0 ? ((int)(_t * 8) % 2 == 0 ? Sprites.PoseCheerA : Sprites.PoseCheerB)
                : (int)(d / 2.4f) % 2 == 0 ? ((int)(_t * 4) % 2 == 0 ? Sprites.PoseDanceA : Sprites.PoseDanceB)
                : (int)(_t * 5) % 2 == 0 ? Sprites.PoseWaveA : Sprites.PoseWaveB;
        }
        else if (_walking || _still < 0.7f)
        {
            int[] cycle = { 0, 1, 0, 2 };
            frame = Sprites.PoseTorch + (_walking ? cycle[(int)(_t * 9) % 4] : 0);
        }
        else
        {
            // Nothing to water just now: the can goes down.
            canDown = true;
            float idle = _still - 0.7f, at = idle % 3.4f;
            dir = 0;
            switch ((int)(idle / 3.4f) % 5)
            {
                case 0: dir = at < 1.1f ? 0 : at < 2.2f ? 3 : 2; frame = 0; break;
                case 1: frame = Sprites.PoseHips; break;
                case 2: dir = 3; frame = Sprites.PoseBrow; break;
                case 3: frame = at is > 0.5f and < 2.2f ? Sprites.PoseMouth : 0; break;
                default: frame = Sprites.PoseCrouch; if (at > 1) over = "z"; break;
            }
            if (frame == 0 && _t % 3.1f < 0.13f && dir < 2) frame = Sprites.PoseBlink;
        }
        flip = dir == 2;
        if (canDown) sb.Draw(_things!, new Vector2(x + 9, top - 7), CanDown, tint);
        sb.Draw(_farmer!, new Vector2(x - 8, y - 26), Sprites.FarmerFrame(dir, frame), tint, 0, Vector2.Zero, 1, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        if (!canDown)
        {
            int bob = frame is Sprites.PoseTorch + 1 or Sprites.PoseTorch + 2 ? 1 : 0;
            sb.Draw(_things!, new Vector2(x + 2, y - 14 + bob), _pour > 0.4f ? Can : CanDown, tint);
        }
        if (over != null)
        {
            float zt = _t % 1.6f;
            Gfx.Font.Draw(sb, over, new Vector2(x + 6 + zt * 4, y - 30 - zt * 7), Hex(0xE8DCC0) * (a * (1 - zt / 1.6f)));
        }
    }

    void DrawButterflies(SpriteBatch sb, int top, float a)
    {
        for (int i = 0; i < 5; i++)
        {
            float t = _t * (0.22f + 0.05f * i) + i * 7;
            float x = First + (N.V(t * 0.5f, i, 3) * 1.4f - 0.2f) * (End - First), y = top - 26 - 16 * N.V(t * 1.4f, i, 9) - MathF.Sin(t * 9) * 2;
            bool open = (int)(_t * 11 + i * 3) % 2 == 0;
            var c = Hex(new uint[] { 0xF8D860, 0xF4F0E4, 0xF09858, 0x88B8F0, 0xE890B8 }[i]) * (Math.Min(1, _done) * a);
            int ix = (int)MathF.Round(x), iy = (int)MathF.Round(y);
            sb.Fill(ix, iy, 1, 2, Hex(0x3A2A20) * a);
            if (open) { sb.Fill(ix - 2, iy - 1, 2, 2, c); sb.Fill(ix + 1, iy - 1, 2, 2, c); }
            else { sb.Fill(ix - 1, iy - 2, 1, 3, c); sb.Fill(ix + 1, iy - 2, 1, 3, c); }
        }
    }

    // ───────────────────────── Painting its parts ─────────────────────────

    static Texture2D Hang(Canvas c)
    {
        var t = new Texture2D(Gfx.Device, c.W, c.H);
        GlUpload.Set(t, null, c.Premultiplied());
        return t;
    }

    /// <summary>Lets go of the row's textures.</summary>
    public void LetGo()
    {
        foreach (var t in new[] { _ground, _crops, _farmer, _things }) t?.Dispose();
        _ground = _crops = _farmer = _things = null;
    }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    /// <summary>The soil from the side: grass on top, dark earth and then brown, stones, and a few things somebody lost long ago.</summary>
    static Canvas Ground(int w)
    {
        var c = new Canvas(w, Height + Over);
        var soil = new Ramp(0x0E0808, 0x1A100E, 0x2C1C16, 0x452C1E, 0x64432B, 0x86603C);
        var grass = new Ramp(0x0E1E16, 0x1C3A20, 0x36602C, 0x628C3A, 0xA0BC54, 0xD8DC84);
        var stone = new Ramp(0x16110F, 0x2A2220, 0x453A34, 0x685A4E, 0x92826E);
        Color Of(Ramp r, float t, int x, int y)
        {
            // In steps, with a dither from one to the next.
            float dot = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16, k = Math.Clamp(MathF.Floor(Math.Clamp(t, 0, 1) * 13 + dot) / 13, 0, 1);
            var v = r[k];
            return new Color((byte)(v.X * 255), (byte)(v.Y * 255), (byte)(v.Z * 255));
        }
        for (int x = 0; x < w; x++)
            for (int y = 0; y < Height; y++)
            {
                float clod = N.F(x / 11f, y / 6f, 7, 3) - 0.5f, crumb = N.V(x / 2.2f, y / 1.7f, 9) - 0.5f;
                float t = (y < 5 ? 0.34f + y * 0.05f : 0.60f - (y - 5) / (float)Height * 0.52f) + clod * 0.62f + crumb * 0.16f;
                c.Set(x, y + Over, Of(soil, t, x, y));
            }
        // Stones, with light on their tops.
        var rng = new Random(23);
        for (int i = 0; i < w / 17; i++)
        {
            float cx = rng.Next(w), cy = Over + 10 + rng.Next(Height - 14), rx = 2.5f + 4.5f * MathF.Pow((float)rng.NextDouble(), 1.6f), ry = rx * (0.5f + 0.25f * (float)rng.NextDouble());
            for (int y = (int)(cy - ry); y <= cy + ry; y++)
                for (int x = (int)(cx - rx); x <= cx + rx; x++)
                {
                    float u = (x - cx) / rx, v = (y - cy) / ry, d = u * u + v * v + (N.V(x / 2f, y / 2f, i) - 0.5f) * 0.5f;
                    if (d < 1) c.Set(x, y, Of(stone, 0.44f - v * 0.34f - u * 0.12f + (N.V(x / 1.6f, y / 1.6f, i + 40) - 0.5f) * 0.2f - (cy - Over) / Height * 0.22f, x, y));
                }
        }
        // A shell turned to stone, a bone, and a coin.
        var pale = new[] { Hex(0x8A7458), Hex(0x6A563E), Hex(0x4A3A2A) };
        int fx = (int)(w * 0.80f), fy = Over + 27;
        if (w > 560) for (float a = 0; a < 15; a += 0.12f) { float r = 0.6f + a * 0.42f; c.Set((int)MathF.Round(fx + MathF.Cos(a) * r), (int)MathF.Round(fy + MathF.Sin(a) * r * 0.86f), pale[MathF.Sin(a) < -0.2f ? 0 : 1]); }
        int bx = (int)(w * 0.70f), by = Over + 37;
        c.Line(bx, by, bx + 11, by - 3, pale[1]); c.Line(bx, by - 1, bx + 11, by - 4, pale[0]);
        foreach (var (ex, ey) in new[] { (bx - 1, by - 2), (bx - 2, by + 1), (bx + 12, by - 6), (bx + 13, by - 3) }) c.Rect(ex, ey, 2, 2, pale[0]);
        int kx = (int)(w * 0.91f), ky = Over + 36;
        c.Ellipse(kx + 0.5f, ky + 0.5f, 3, 3, Hex(0x8A6420)); c.Ellipse(kx, ky, 2, 2, Hex(0xC8983C)); c.Set(kx - 1, ky - 1, Hex(0xF4D47C));
        // Grass along the top, in tufts, with fine roots under it.
        for (int x = 0; x < w; x++)
        {
            float tuft = N.V(x / 5.5f, 1, 11);
            int h = (int)(1 + 5.2f * tuft * N.H(x, 2, 12)), under = 1 + (int)(2.4f * N.H(x, 3, 13));
            for (int y = -h; y < under; y++)
                c.Set(x + (y < -2 && N.H(x, 4, 14) < 0.4f ? 1 : 0), Over + y, Of(grass, 0.40f - y * 0.075f + (N.H(x, 5, 15) - 0.5f) * 0.34f - (y >= 0 ? 0.16f : 0), x, y + 40));
        }
        return c;
    }

    /// <summary>The watering can (pouring, and standing) and the lamp by the gate.</summary>
    static Canvas Things()
    {
        var c = new Canvas(40, 42);
        var steel = new Dictionary<char, Color>
        {
            ['o'] = Hex(0x222A36), ['b'] = Hex(0x50677E), ['m'] = Hex(0x7E98AC), ['l'] = Hex(0xBCD0DA), ['h'] = Hex(0x3A4858), ['r'] = Hex(0xD0A048), ['R'] = Hex(0x8A6428),
        };
        c.Ascii(new[]
        {
            "...ooo........",
            "..oh.hoo......",
            ".oh..oblo.....",
            ".oh.obmllo....",
            ".ooobbmlmo....",
            "..obbbmmmoo...",
            "..oobbbmoobo..",
            "....oobo.oobRo",
            "......o....orR",
            "............oo",
        }, steel, 0, 0);
        c.Ascii(new[]
        {
            "...oooo.......",
            "..oh..ho......",
            "..h....h...oRo",
            ".ooooooo..obro",
            ".oblmmbo.obo..",
            ".oblmmboobo...",
            ".oblmmbbbo....",
            ".obbmbbboo....",
            "..oooooo......",
        }, steel, 0, 11);
        // The post, an arm, and a lantern hanging from it.
        Color ink = Hex(0x20140E), dark = Hex(0x4A3020), wood = Hex(0x7A5434), pale = Hex(0xA87A4A), iron = Hex(0x2A2A32), glass = Hex(0x5A5040);
        int ox = 16;
        c.Rect(ox + 13, 3, 4, 37, ink); c.Rect(ox + 14, 4, 2, 36, wood); c.VLine(ox + 14, 4, 39, pale); c.VLine(ox + 16, 6, 39, dark);
        c.Rect(ox + 12, 2, 6, 2, ink); c.HLine(ox + 13, ox + 16, 2, pale);
        c.Rect(ox + 3, 6, 11, 2, ink); c.HLine(ox + 4, ox + 13, 6, wood);
        c.Line(ox + 9, 8, ox + 13, 12, ink);
        c.VLine(ox + 5, 7, 8, iron);
        c.Rect(ox + 2, 9, 7, 9, iron); c.Rect(ox + 3, 10, 5, 6, glass); c.HLine(ox + 1, ox + 9, 17, iron); c.HLine(ox + 3, ox + 7, 8, iron);
        c.VLine(ox + 3, 10, 15, Hex(0x7A6E58));
        return c;
    }
}
