using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A shop has grown overnight: in the morning its old board comes down on two ropes, turns over on its axle, and on the
/// other side is the new one, with the shop's new name; bunting flies, and a paper under it says what's new and shows it.
/// It plays over the game without stopping it, and waits while there's a boss about or a page is open.
/// </summary>
public sealed class ShopNews
{
    const float Delay = 1.1f, Down = 0.34f, TurnAt = 1.25f, Turned = 2.15f, PaperAt = 2.35f, Leave = 7.2f, End = 7.7f, Turns = 1.5f;

    sealed class Item : IDisposable
    {
        public readonly string Name, Mark, Text;
        public readonly List<string> Goods;
        public readonly Print Old, New;
        public Item(Villager v, int day)
        {
            int rank = ShopGrowth.Rank(v);
            string was = ShopGrowth.SignOf(v, Math.Max(1, rank - 1)), now = Name = ShopGrowth.SignOf(v);
            Mark = ShopSigns.Mark(v);
            Text = ShopGrowth.News(v);
            Goods = CropDb.All.Where(c => v.Folk == "bruno" && c.Rank == rank).Select(c => c.SeedId)
                .Concat(ShopGrowth.OffersOf(v).Where(o => o.Rank == rank).OrderByDescending(o => VillagerDb.PriceAt(v, ItemDb.Get(o.Id))).Select(o => o.Id)).Where(ItemDb.Exists).Take(6).ToList();
            Old = new Print(() => ShopSigns.Board(was, Math.Max(1, rank - 1)), ahead: true);
            New = new Print(() => ShopSigns.Board(now, rank), ahead: true);
        }
        public bool Ready => Old.Done && New.Done;
        public void Dispose() { Old.Dispose(); New.Dispose(); }
    }

    struct Bit { public Vector2 P, V; public float Life, Phase; public Color C; public bool Spark; }

    static readonly Color[] Cloth = { Hex(0xD9435E), Hex(0xF2C14E), Hex(0x4E8AC8), Hex(0x5CA84A), Hex(0xFFF6DC) };

    readonly Queue<Item> _wait = new();
    readonly List<Bit> _bits = new();
    readonly Random _rng = new();
    Item? _now;
    float _t;

    /// <summary>Plays a sound: set by the scene.</summary>
    public Action<string, float>? Sound { get; set; }

    public bool Busy => _now != null || _wait.Count > 0;
    /// <summary>The board is on the screen.</summary>
    public bool Hanging => _now != null && _t is >= 0 and < End;
    /// <summary>The new name on it, once it has turned over (for the test bot).</summary>
    public string? Shown => _now != null && _t is >= Turned and < Leave ? _now.Name : null;

    public void Add(Villager v, int day) => _wait.Enqueue(new Item(v, day));

    /// <summary>Something bigger has begun: it's over at once.</summary>
    public void Cut()
    {
        _now?.Dispose();
        _now = null;
        while (_wait.TryDequeue(out var w)) w.Dispose();
        _bits.Clear();
    }

    /// <summary>For looks at it: straight to this moment.</summary>
    public void Skip(float to)
    {
        for (int i = 0; i < 400 && (_now == null || _t < to); i++)
        {
            Update(1 / 60f, false);
            if (_now is { Ready: false }) Thread.Sleep(5);
        }
    }

    float R(float lo, float hi) => lo + (float)_rng.NextDouble() * (hi - lo);

    public void Update(float dt, bool wait)
    {
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i];
            b.V.Y += (b.Spark ? 150 : 60) * dt;
            if (!b.Spark) b.V = new Vector2(b.V.X * (1 - 1.6f * dt) + MathF.Sin(_t * 5 + b.Phase) * 30 * dt, Math.Min(b.V.Y, 34));
            b.P += b.V * dt;
            b.Life -= dt;
            if (b.Life <= 0) _bits.RemoveAt(i);
            else _bits[i] = b;
        }
        if (_now == null)
        {
            if (wait || !_wait.TryDequeue(out _now)) return;
            _t = -Delay;
        }
        if (wait && _t < Leave)
        {
            if (_t < 0) { _t = -Delay; return; }
            _t = _t < Turned ? End : Leave;     // it makes way
            Sound?.Invoke("sliceup", 0.3f);
        }
        float before = _t;
        if (_t + dt < 0 || _now.Ready || _t >= 0) _t += dt;
        bool At(float when) => before < when && _t >= when;
        if (At(0)) Sound?.Invoke("slicefall", 0.5f);
        if (At(Down)) Sound?.Invoke("slicecatch", 0.45f);
        if (At(TurnAt)) Sound?.Invoke("slicespin", 0.5f);
        if (At(Turned))
        {
            Sound?.Invoke("shopgrew", 0.7f);
            for (int i = 0; i < 64; i++)
            {
                bool spark = i % 3 == 0;
                float a = R(-MathF.PI, 0);
                _bits.Add(new Bit { P = new Vector2(R(-90, 90), R(-12, 12)), V = new Vector2(MathF.Cos(a) * R(30, 110), MathF.Sin(a) * R(30, 100)), Life = spark ? R(0.4f, 1) : R(1.6f, 3.4f), Phase = R(0, 6.3f), Spark = spark, C = spark ? Hex(0xFFE890) : Cloth[_rng.Next(Cloth.Length)] });
            }
        }
        if (At(PaperAt)) Sound?.Invoke("page", 0.5f);
        if (At(Leave)) Sound?.Invoke("sliceup", 0.4f);
        if (_t < End) return;
        _now.Dispose();
        _now = null;
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (_now is not { } it || _t is < 0 or >= End || it.Old.Tex is not { } old || it.New.Tex is not { } fresh) return;
        int cx = HighmeadowGame.ViewW / 2;
        float q = _t - Down, away = Math.Max(0, _t - Leave);
        const int rest = 40;
        float y = rest, x = cx;
        if (q < 0) y -= (rest + 50) * (1 - _t / Down * (_t / Down));
        else
        {
            y += 7 * MathF.Exp(-6 * q) * MathF.Sin(19 * q);
            x += 4 * MathF.Exp(-1.4f * q) * MathF.Sin(3.4f * q);
        }
        y += 4 * MathF.Sin(MathF.Min(1, away / 0.12f) * MathF.PI) - 900 * MathF.Pow(MathF.Max(0, away - 0.08f), 2);

        // How far round it is: it gathers way, whirls, and clicks home with a small shake.
        float u = Math.Clamp((_t - TurnAt) / (Turned - TurnAt), 0, 1);
        float turn = (u * u * (3 - 2 * u)) * Turns * MathF.Tau;
        if (_t > Turned) turn += 0.35f * MathF.Exp(-5 * (_t - Turned)) * MathF.Sin(16 * (_t - Turned));
        float cos = MathF.Cos(turn);
        bool front = _t < TurnAt || cos > 0 && turn < MathF.Tau * 0.75f;   // the old face shows for the first turn
        var tex = front ? old : fresh;
        bool back = cos < 0 && turn < (Turns - 0.5f) * MathF.Tau;           // the bare back of it, in between
        if (_t >= Turned) (tex, back) = (fresh, false);
        float flat = MathF.Abs(cos);

        int half = Math.Max(old.Width, fresh.Width) / 2 + 3, ix = (int)MathF.Round(x), iy = (int)MathF.Round(y);
        // The ropes, and the iron axle through the middle.
        foreach (int s in new[] { -1, 1 })
        {
            int rx = ix + s * half;
            for (int ry = 0; ry < iy; ry++)
            {
                sb.Fill(new Rectangle(rx - 1, ry, 3, 1), Hex(0x2A1712));
                sb.Fill(new Rectangle(rx - 1 + (ry / 2 + 40) % 3, ry, 1, 1), Hex(0xE4C48C));
                sb.Fill(new Rectangle(rx - 1 + (ry / 2 + 41) % 3, ry, 1, 1), Hex(0xA8824E));
            }
        }
        sb.Fill(new Rectangle(ix - half - 3, iy - 2, half * 2 + 7, 4), Hex(0x1E1A20));
        sb.Fill(new Rectangle(ix - half - 2, iy - 1, half * 2 + 5, 1), Hex(0x8E92A4));
        foreach (int s in new[] { -1, 1 })
        {
            sb.Fill(new Rectangle(ix + s * half - 3, iy - 3, 7, 6), Hex(0x1E1A20));
            sb.Fill(new Rectangle(ix + s * half - 2, iy - 2, 5, 2), Hex(0xB8BCCC));
        }
        // The paper hangs behind the board and slides out under it.
        if (_t > PaperAt) DrawPaper(sb, it, ix, iy, time, away);
        // The board: squeezed to a line as it goes round.
        float mid = ShopSigns.Top + ShopSigns.BoardH / 2f;
        var tint = Color.White.Mul(back ? 0.42f : 0.72f + 0.28f * flat);
        if (_t > Turned) tint = Color.White;
        sb.Draw(tex, new Vector2(ix + 2, iy + 4), null, Color.Black * 0.26f, 0, new Vector2(tex.Width / 2, mid), new Vector2(1, flat), SpriteEffects.None, 0);
        sb.Draw(tex, new Vector2(ix, iy), null, tint, 0, new Vector2(tex.Width / 2, mid), new Vector2(1, Math.Max(0.06f, flat)), back ? SpriteEffects.FlipVertically : SpriteEffects.None, 0);
        if (!back && flat > 0.3f)
        {
            var icon = Sprites.Icon(it.Mark);
            sb.Draw(icon, new Vector2(ix - tex.Width / 2 + ShopSigns.MarkAt.X, iy), null, tint, 0, new Vector2(8, 8), new Vector2(1.5f, 1.5f * flat), SpriteEffects.None, 0);
        }
        // A light that runs over the new one.
        float gleam = (_t - Turned) / 0.7f;
        if (gleam is > 0 and < 1)
            for (int i = 0; i < ShopSigns.BoardH - 8; i++)
            {
                int gx = ix - tex.Width / 2 + 10 + (int)(gleam * (tex.Width - 34)) - i / 3 + 8;
                sb.Fill(new Rectangle(gx, iy - ShopSigns.BoardH / 2 + 4 + i, 5, 1), new Color(255, 250, 220, 0) * (0.5f * MathF.Sin(gleam * MathF.PI)));
            }
        foreach (var b in _bits)
        {
            int bx = cx + (int)b.P.X, by = rest + (int)b.P.Y;
            float a = Math.Min(1, b.Life * 2.5f);
            if (b.Spark) sb.Fill(new Rectangle(bx, by, 1, 1), new Color(b.C.R, b.C.G, b.C.B, (byte)0) * a);
            else sb.Fill(new Rectangle(bx, by, 1 + (int)(1.5f + 1.5f * MathF.Sin(b.Phase + _t * 9)), 2), b.C * a);
        }
    }

    /// <summary>What it's about, in ink, and under that what's new in the shop.</summary>
    void DrawPaper(SpriteBatch sb, Item it, int cx, int cy, float time, float away)
    {
        var f = Gfx.Font;
        var lines = f.Wrap(it.Text, 190).ToList();
        int w = Math.Max(lines.Max(f.Measure), it.Goods.Count * 21) + 18, h = 17 + lines.Count * 10 + (it.Goods.Count > 0 ? 24 : 0);
        float k = Math.Clamp((_t - PaperAt) / 0.32f, 0, 1);
        k = 1 - (1 - k) * (1 - k);
        int top = cy + ShopSigns.BoardH / 2 - 4, y = top - (int)((1 - k) * h);
        // (It comes out from behind the board: what's still behind it isn't drawn.)
        int cut = Math.Max(0, top - y);
        var r = new Rectangle(cx - w / 2, y, w, h);
        void Fill(Rectangle q, Color c)
        {
            int from = Math.Max(q.Y, top);
            if (q.Bottom > from) sb.Fill(new Rectangle(q.X, from, q.Width, q.Bottom - from), c);
        }
        Fill(new Rectangle(r.X + 2, r.Y + 2, r.Width, r.Height), Color.Black * 0.25f);
        Fill(r, Hex(0x4A2C1A));
        Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xF6E8C4));
        Fill(new Rectangle(r.X + 1, r.Bottom - 4, r.Width - 2, 3), Hex(0xE4CF9C));
        Fill(new Rectangle(r.X + 3, r.Bottom - 6, r.Width - 6, 1), Hex(0xD8BE88));
        int ty = r.Y + 12;
        foreach (var line in lines)
        {
            if (ty >= top - 1) f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, ty), Hex(0x4A2C1A));
            ty += 10;
        }
        if (cut > 0 || it.Goods.Count == 0) return;
        ty += 1;
        int x = cx - (it.Goods.Count * 21 - 3) / 2;
        for (int i = 0; i < it.Goods.Count; i++, x += 21)
        {
            float pop = Math.Clamp((_t - PaperAt - 0.36f - i * 0.09f) / 0.2f, 0, 1);
            if (pop <= 0) continue;
            var rare = ShopGrowth.RarityOf(ItemDb.Get(it.Goods[i]));
            var slot = new Rectangle(x, ty, 18, 18);
            sb.Fill(slot, Rare.Shine(rare).Mul(0.7f) * pop);
            sb.Fill(new Rectangle(slot.X + 1, slot.Y + 1, 16, 16), Hex(0xFFF6DC) * pop);
            float s = 1 + 0.5f * MathF.Sin(pop * MathF.PI);
            sb.Draw(Sprites.Icon(it.Goods[i]), new Vector2(x + 9, ty + 9), null, Color.White * pop, 0, new Vector2(8, 8), s, SpriteEffects.None, 0);
        }
    }
}
