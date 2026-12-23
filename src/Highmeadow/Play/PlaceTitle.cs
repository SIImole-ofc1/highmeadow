using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The name of a place the farmer has just walked into. A strip of its ground draws out from the middle of the screen, what
/// grows and stands there comes up out of it, and the name rises letter by letter in between; it stands for a moment, with
/// smoke from the chimneys and petals coming down, and then a gust of wind takes it all away.
/// </summary>
public sealed class PlaceTitle
{
    const float Up = 1.25f, Leave = 3.9f, End = 4.85f;

    sealed class Card
    {
        public required string Name { get; init; }
        public string? Under { get; init; }
        public required PlaceArt.Look Look { get; init; }
        public Print Picture = null!;
        public PlaceArt.Sheet? Sheet;
        public int Px, NameW;
        public float T, Late;
        public bool Blew;
    }

    /// <summary>Something the wind has got hold of.</summary>
    struct Leaf { public Vector2 At, V; public float T, Life, Spin; public uint Color; }

    Card? _now, _next;
    readonly List<Leaf> _leaves = new();
    readonly Random _rng = new(5);

    public bool Busy => _now != null || _next != null;
    /// <summary>The name that stands there, for the bot.</summary>
    public string? Shown => _now?.Name;
    public string? Words => _now?.Under;
    public bool Whole => _now is { } c && c.T > Up && c.T < Leave;

    public void Show(string name, string? under, PlaceArt.Look look)
    {
        // As much room as there is between the map and the date.
        int most = Math.Clamp(HighmeadowGame.ViewW / 2 - 104, 90, 172);
        int px = Lettering.Knows(name) ? Lettering.Fit(name, most * 2 - 104, Math.Clamp(HighmeadowGame.ViewH / 14, 17, 26), 13) : 0;
        int wide = px > 0 ? Lettering.Measure(name, px) : Gfx.Font.Measure(name) * 2;
        // (The card first and its picture after: the painter on the other thread writes in it.)
        var card = new Card { Name = name, Under = under, Look = look, Px = px, NameW = wide };
        card.Picture = new Print(() => (card.Sheet = PlaceArt.Paint(look, wide, most)).Picture, ahead: true);
        _next?.Picture.Dispose();
        _next = card;
        // (What stands there still makes way.)
        if (_now != null && _now.T < Leave) _now.T = Leave;
    }

    /// <summary>Away with it at once.</summary>
    public void Drop()
    {
        _now?.Picture.Dispose();
        _next?.Picture.Dispose();
        (_now, _next) = (null, null);
        _leaves.Clear();
    }

    /// <summary>For a picture: so far into it.</summary>
    public void DevAt(float t)
    {
        if (_next is not { } n) return;
        _ = n.Picture.Now;
        (_now, _next) = (n, null);
        n.T = t;
    }

    /// <param name="wait">Something else has the top of the screen: a new name waits for it a while, and then is let go.</param>
    public void Update(float dt, bool wait, Action<string, float> sound)
    {
        for (int i = _leaves.Count - 1; i >= 0; i--)
        {
            var l = _leaves[i];
            l.T += dt;
            l.V += new Vector2(150, 26 * MathF.Sin(l.T * 7 + l.Spin)) * dt;
            l.At += l.V * dt;
            if (l.T > l.Life) _leaves.RemoveAt(i); else _leaves[i] = l;
        }
        if (_now == null && _next is { } n)
        {
            if (wait || n.Picture.Tex == null)
            {
                if (wait && (n.Late += dt) > 5) { n.Picture.Dispose(); _next = null; }
                return;
            }
            (_now, _next) = (n, null);
            sound(PlaceArt.Ruin(n.Look.Land) ? "placedark" : n.Look.Land == PlaceArt.Land.Village ? "placebell" : n.Look.Land is PlaceArt.Land.Lake or PlaceArt.Land.Marsh ? "placewater" : "placegrow", 0.5f);
        }
        if (_now is not { } c) return;
        // (And what stands there makes way for a new level, or a shop's new board.)
        if (wait && c.T < Leave) c.T = Leave;
        c.T += dt;
        if (c.T > Leave && !c.Blew)
        {
            c.Blew = true;
            sound("placeblow", 0.35f);
            int half = (c.Sheet?.Ground.Width ?? 200) / 2;
            for (int i = 0; i < 26; i++)
                _leaves.Add(new Leaf
                {
                    At = new Vector2(_rng.Next(-half, half), -_rng.Next(2, 34)), V = new Vector2(50 + _rng.Next(70), -14 - _rng.Next(26)), T = -0.35f * (float)_rng.NextDouble(),
                    Life = 0.7f + 0.6f * (float)_rng.NextDouble(), Spin = i, Color = PlaceArt.Blown(c.Look),
                });
        }
        if (c.T < End) return;
        c.Picture.Dispose();
        _now = null;
    }

    static float Out(float u) => 1 - MathF.Pow(1 - Math.Clamp(u, 0, 1), 3);

    public void Draw(SpriteBatch sb, float time)
    {
        int mid = HighmeadowGame.ViewW / 2, line = 63 + (HighmeadowGame.ViewH - 270) / 7;
        if (_now is { Sheet: { } sheet } c && c.Picture.Tex is { } tex)
        {
            float gone = c.T - Leave;
            // What stands behind the letters: the farthest out first, so that what's next to the name is in front.
            for (int i = sheet.Pieces.Length - 1; i >= 0; i--) if (!sheet.Pieces[i].Front) DrawPiece(sb, tex, c, sheet.Pieces[i], mid, line, time);

            // The ground, out from the middle; and in again, from its ends.
            var g = sheet.Ground;
            float open = Out(c.T / 0.5f) * (gone > 0 ? 1 - Out((gone - 0.25f) / 0.6f) : 1);
            int half = (int)MathF.Round(g.Width / 2f * open);
            if (half > 0) sb.Draw(tex, new Vector2(mid - half, line - 5), new Rectangle(g.X + g.Width / 2 - half, g.Y, half * 2, g.Height), Color.White);

            // The name stands on it.
            int left = mid - c.NameW / 2;
            if (c.Px > 0)
                Lettering.Loose(sb, c.Name, new Vector2(left, line - 2), c.Px, Lettering.Cream, i =>
                {
                    float u = Math.Clamp((c.T - 0.38f - i * 0.6f / c.Name.Length) / 0.3f, 0, 1);
                    if (gone <= 0) return (new Vector2(0, (1 - u) * 9 - MathF.Sin(u * MathF.PI) * 5), 0, Math.Min(1, u * 1.6f));
                    float w = Math.Clamp((gone - i * 0.26f / c.Name.Length) / 0.5f, 0, 1);
                    return (new Vector2(w * w * 74, -w * w * 15 - MathF.Sin(w * MathF.PI) * 5), w * 0.55f, 1 - w);
                });
            else Gfx.Font.DrawOutlined(sb, c.Name, new Vector2(left, line - 16), Hex(0xFFF3D6) * Math.Clamp((c.T - 0.4f) * 3, 0, 1) * Math.Clamp(1 - gone * 3, 0, 1), Hex(0x2A1712) * Math.Clamp((c.T - 0.4f) * 3, 0, 1) * Math.Clamp(1 - gone * 3, 0, 1), 2);
            foreach (var p in sheet.Pieces) if (p.Front) DrawPiece(sb, tex, c, p, mid, line, time);

            if (c.Under is { } under)
            {
                float a = Math.Clamp((c.T - 1.0f) / 0.35f, 0, 1) * Math.Clamp(1 - gone * 3.5f, 0, 1);
                Gfx.Font.DrawOutlined(sb, under, new Vector2(mid - Gfx.Font.Measure(under) / 2, line + 10 + (1 - a) * 3), Hex(0xFFF3D6) * a, Hex(0x2A1712) * a);
            }
            DrawDrift(sb, c, sheet, mid, line, time);
        }
        foreach (var l in _leaves)
        {
            if (l.T < 0) continue;
            float a = Math.Min(1, (l.Life - l.T) * 4);
            var at = new Vector2(MathF.Round(mid + l.At.X), MathF.Round(line + l.At.Y));
            bool flat = MathF.Sin(l.T * 13 + l.Spin) > 0;
            sb.Fill(new Rectangle((int)at.X, (int)at.Y, flat ? 3 : 2, flat ? 1 : 2), Hex(l.Color) * a);
            sb.Fill(new Rectangle((int)at.X, (int)at.Y + (flat ? 1 : 2), flat ? 2 : 1, 1), Hex(l.Color).Mul(0.6f) * a);
        }
    }

    static void DrawPiece(SpriteBatch sb, Texture2D tex, Card c, PlaceArt.Piece p, int mid, int line, float time)
    {
        float gone = c.T - Leave;
        if (gone <= 0)
        {
            // Up out of the ground, a hop when it's out, and down on its feet again.
            float u = (c.T - 0.12f - p.At * 0.6f) / 0.42f;
            if (u <= 0) return;
            int high = Math.Min(p.Src.Height, (int)MathF.Round(p.Src.Height * Out(u / 0.7f)));
            int hop = u is > 0.6f and < 1.2f ? (int)MathF.Round(MathF.Sin((u - 0.6f) / 0.6f * MathF.PI) * 3) : 0;
            if (high > 0) sb.Draw(tex, new Vector2(mid + p.X, line - high - hop), new Rectangle(p.Src.X, p.Src.Y, p.Src.Width, high), Color.White);
            if (p.Smoke is { } s && c.T > Up)
                for (int i = 0; i < 4; i++)
                {
                    float t = (time * 0.42f + i / 4f + p.X * 0.13f) % 1, size = 1.5f + t * 3;
                    var at = new Vector2(mid + p.X + s.X + MathF.Sin(t * 5 + p.X) * 1.6f + t * 5, line + p.Y + s.Y - t * 15);
                    sb.Fill(new Rectangle((int)MathF.Round(at.X - size / 2), (int)MathF.Round(at.Y - size / 2), (int)MathF.Ceiling(size), (int)MathF.Ceiling(size)), Hex(0xF4F0EA) * (0.75f * (1 - t) * Math.Min(1, (c.T - Up) * 2)));
                }
            return;
        }
        // Away with the wind, whatever stands farthest to the left first.
        float w = Math.Clamp((gone - 0.28f * Math.Clamp((p.X + 150) / 300f, 0, 1)) / 0.55f, 0, 1);
        if (w >= 1) return;
        var foot = new Vector2(p.Src.Width / 2f, p.Src.Height);
        sb.Draw(tex, new Vector2(mid + p.X + foot.X + w * w * 78, line - w * w * 20 - MathF.Sin(w * MathF.PI) * 5), p.Src, Color.White * (1 - w), w * 0.6f, foot, 1 - w * 0.15f, SpriteEffects.None, 0);
    }

    static void DrawDrift(SpriteBatch sb, Card c, PlaceArt.Sheet sheet, int mid, int line, float time)
    {
        if (PlaceArt.Drifts(c.Look) is not var (color, count, glows)) return;
        float all = Math.Clamp((c.T - 0.9f) * 2, 0, 1) * Math.Clamp(1 - (c.T - Leave) * 3, 0, 1);
        if (all <= 0) return;
        int half = sheet.Ground.Width / 2 - 8;
        for (int i = 0; i < count; i++)
        {
            if (glows)
            {
                // Little lights, wandering about and going out and on again.
                float a = all * Math.Clamp(MathF.Sin(time * 2.1f + i * 2.4f) * 1.6f, 0, 1);
                var at = new Vector2(mid + MathF.Sin(i * 2.7f + time * 0.23f) * half, line - 14 - 12 * MathF.Sin(i * 1.9f + time * 0.7f));
                sb.Fill(new Rectangle((int)at.X - 1, (int)at.Y, 3, 1), Hex(color) * (a * 0.6f));
                sb.Fill(new Rectangle((int)at.X, (int)at.Y - 1, 1, 3), Hex(color) * (a * 0.6f));
                sb.Fill(new Rectangle((int)at.X, (int)at.Y, 1, 1), Color.White * a);
                continue;
            }
            float t = (time * 0.32f + i * 0.618f) % 1, turn = MathF.Floor(time * 0.32f + i * 0.618f);
            float x = (Noise.Hash(i, (int)turn, 3) * 2 - 1) * half;
            var p = new Vector2(MathF.Round(mid + x + MathF.Sin(t * 8 + i) * 4), MathF.Round(line - 36 + t * 37));
            bool flat = MathF.Sin(t * 15 + i) > 0;
            float k = all * Math.Min(1, t * 6) * Math.Min(1, (1 - t) * 6);
            sb.Fill(new Rectangle((int)p.X, (int)p.Y, flat ? 2 : 1, flat ? 1 : 2), Hex(color) * k);
        }
    }
}
