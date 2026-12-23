using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// A small CPU-side bitmap used to paint pixel art in code. Everything in the game
/// (tiles, trees, characters, icons, mountains) is painted onto canvases at startup.
/// </summary>
public sealed class Canvas
{
    public readonly int W, H;
    public readonly Color[] Px;

    /// <summary>
    /// Room round the picture for what reaches out over its edges: eaves, a ridge running back, the outline. The picture
    /// is still W by H, and its corner still 0, 0; but painting goes on from X0 to X1 and Y0 to Y1. Without any (as nearly
    /// everything is painted) what goes over the edge is cut off there.
    /// </summary>
    public readonly int Room;
    readonly int _row;
    public int X0 => -Room;
    public int Y0 => -Room;
    public int X1 => W + Room;
    public int Y1 => H + Room;

    [ThreadStatic] static int _room;

    public Canvas(int w, int h)
    {
        W = w;
        H = h;
        Room = _room;
        _row = w + 2 * Room;
        Px = new Color[_row * (h + 2 * Room)];
    }

    /// <summary>Everything painted in here has this much room round it.</summary>
    public static Canvas WithRoom(int room, Func<Canvas> paint)
    {
        int was = _room;
        _room = room;
        try { return paint(); }
        finally { _room = was; }
    }

    public static void Roomy(int room, Action paint)
    {
        int was = _room;
        _room = room;
        try { paint(); }
        finally { _room = was; }
    }

    int At(int x, int y) => (y + Room) * _row + x + Room;

    public bool In(int x, int y) => x >= -Room && y >= -Room && x < W + Room && y < H + Room;
    public Color Get(int x, int y) => In(x, y) ? Px[At(x, y)] : Color.Transparent;
    public bool Has(int x, int y) => In(x, y) && Px[At(x, y)].A > 0;

    public void Set(int x, int y, Color c)
    {
        if (In(x, y)) Px[At(x, y)] = c;
    }

    /// <summary>Sets a pixel only where something is already painted.</summary>
    public void Tint(int x, int y, Color c)
    {
        if (Has(x, y)) Px[At(x, y)] = c;
    }

    public void Rect(int x, int y, int w, int h, Color c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Set(xx, yy, c);
    }

    public void HLine(int x0, int x1, int y, Color c)
    {
        if (x1 < x0) (x0, x1) = (x1, x0);
        for (int x = x0; x <= x1; x++) Set(x, y, c);
    }

    public void VLine(int x, int y0, int y1, Color c)
    {
        if (y1 < y0) (y0, y1) = (y1, y0);
        for (int y = y0; y <= y1; y++) Set(x, y, c);
    }

    public void Line(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
    {
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (thickness <= 1) Set(x0, y0, c);
            else Rect(x0 - (thickness - 1) / 2, y0 - (thickness - 1) / 2, thickness, thickness, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Color c)
    {
        for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
    }

    /// <summary>A filled ellipse lit from the upper left, in three tones.</summary>
    public void Ball(float cx, float cy, float rx, float ry, Color light, Color mid, Color dark, float lightCut = 0.35f, float darkCut = -0.3f)
    {
        for (int y = (int)MathF.Floor(cy - ry); y <= (int)MathF.Ceiling(cy + ry); y++)
            for (int x = (int)MathF.Floor(cx - rx); x <= (int)MathF.Ceiling(cx + rx); x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy > 1f) continue;
                float l = -(dx * 0.6f + dy * 0.8f);
                Set(x, y, l > lightCut ? light : l < darkCut ? dark : mid);
            }
    }

    /// <summary>Fills a polygon (even-odd, pixel centres).</summary>
    public void Poly(Color c, params Vector2[] pts)
    {
        float minY = pts.Min(p => p.Y), maxY = pts.Max(p => p.Y);
        var xs = new List<float>();
        for (int y = (int)MathF.Floor(minY); y <= (int)MathF.Ceiling(maxY); y++)
        {
            float sy = y + 0.5f;
            xs.Clear();
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Length];
                if ((a.Y <= sy && b.Y > sy) || (b.Y <= sy && a.Y > sy))
                    xs.Add(a.X + (sy - a.Y) / (b.Y - a.Y) * (b.X - a.X));
            }
            xs.Sort();
            for (int i = 0; i + 1 < xs.Count; i += 2)
                for (int x = (int)MathF.Ceiling(xs[i] - 0.5f); x <= (int)MathF.Floor(xs[i + 1] - 0.5f); x++)
                    Set(x, y, c);
        }
    }

    /// <summary>Draws a 1-pixel outline around everything painted (4-neighbour).</summary>
    public void Outline(Color c, bool corners = false)
    {
        var src = (Color[])Px.Clone();
        bool Solid(int x, int y) => In(x, y) && src[At(x, y)].A > 0;
        for (int y = Y0; y < Y1; y++)
            for (int x = X0; x < X1; x++)
            {
                if (Solid(x, y)) continue;
                bool edge = Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1);
                if (!edge && corners)
                    edge = Solid(x - 1, y - 1) || Solid(x + 1, y - 1) || Solid(x - 1, y + 1) || Solid(x + 1, y + 1);
                if (edge) Px[At(x, y)] = c;
            }
    }

    /// <summary>Paints ASCII art: each character looks up a colour; '.' and ' ' are transparent.</summary>
    public void Ascii(string[] rows, IReadOnlyDictionary<char, Color> pal, int ox = 0, int oy = 0, bool flipX = false)
    {
        for (int y = 0; y < rows.Length; y++)
        {
            string row = rows[y];
            for (int x = 0; x < row.Length; x++)
            {
                char ch = row[x];
                if (ch is '.' or ' ') continue;
                if (!pal.TryGetValue(ch, out var col)) continue;
                int px = flipX ? ox + row.Length - 1 - x : ox + x;
                Set(px, oy + y, col);
            }
        }
    }

    public void Blit(Canvas src, int dx, int dy, bool flipX = false)
    {
        for (int y = src.Y0; y < src.Y1; y++)
            for (int x = src.X0; x < src.X1; x++)
            {
                var c = src.Px[src.At(x, y)];
                if (c.A == 0) continue;
                Set(flipX ? dx + src.W - 1 - x : dx + x, dy + y, c);
            }
    }

    public void ForEach(Func<int, int, Color, Color> f)
    {
        for (int y = Y0; y < Y1; y++)
            for (int x = X0; x < X1; x++)
                Px[At(x, y)] = f(x, y, Px[At(x, y)]);
    }

    /// <summary>The pixels with alpha premultiplied, as the graphics card wants them.</summary>
    public Color[] Premultiplied()
    {
        var data = new Color[Px.Length];
        for (int i = 0; i < Px.Length; i++)
        {
            var c = Px[i];
            data[i] = c.A == 255 ? c : new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, c.A);
        }
        return data;
    }

    /// <summary>Packs the picture into the shared atlas.</summary>
    public Sprite ToTexture(GraphicsDevice gd)
    {
        if (Room == 0) return Atlas.Add(gd, Premultiplied(), W, H);
        // Only as much of the room round it as has something in it.
        int l = 0, t = 0, r = 0, b = 0;
        for (int y = Y0; y < Y1; y++)
            for (int x = X0; x < X1; x++)
            {
                if (Px[At(x, y)].A == 0) continue;
                (l, r) = (Math.Max(l, -x), Math.Max(r, x - W + 1));
                (t, b) = (Math.Max(t, -y), Math.Max(b, y - H + 1));
            }
        int w = W + l + r, h = H + t + b;
        var all = Premultiplied();
        var part = new Color[w * h];
        for (int y = 0; y < h; y++) Array.Copy(all, At(-l, y - t), part, y * w, w);
        var whole = Atlas.Add(gd, part, w, h);
        return l + t + r + b == 0 ? whole : new Sprite(whole.Texture, new Rectangle(whole.Src.X + l, whole.Src.Y + t, W, H), whole.Src);
    }
}

public static class Noise
{
    /// <summary>Deterministic hash of integer coordinates to [0, 1).</summary>
    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    /// <summary>Smooth value noise in [0, 1).</summary>
    public static float Smooth(float x, float y, int seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed);
        float c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
        return MathHelper.Lerp(MathHelper.Lerp(a, b, fx), MathHelper.Lerp(c, d, fx), fy);
    }
}

public static class ColorX
{
    public static Color Hex(uint rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    public static Color Mul(this Color c, float f) =>
        new((byte)Math.Clamp(c.R * f, 0, 255), (byte)Math.Clamp(c.G * f, 0, 255), (byte)Math.Clamp(c.B * f, 0, 255), c.A);

    public static Color Mix(this Color a, Color b, float t) => Color.Lerp(a, b, t);

    public static Color Alpha(this Color c, float a) => new(c.R, c.G, c.B, (byte)Math.Clamp(a * 255, 0, 255));

    /// <summary>Premultiplied colour with opacity, for SpriteBatch tints.</summary>
    public static Color Fade(this Color c, float a) => c * Math.Clamp(a, 0, 1);

    public static Color Multiply(this Color a, Color b) =>
        new(a.R * b.R / 255, a.G * b.G / 255, a.B * b.B / 255, a.A);
}
