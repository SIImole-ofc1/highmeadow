using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// One of the painted pictures seen through a small window: a page of a book, say. Its sheets slide past each other and
/// what lives in it moves, as in <see cref="SceneryView"/>, but nothing shows outside the window, and the sheets can be
/// folded up from its lower edge one after another, like the scenery in a pop-up book.
/// </summary>
public sealed class PicturePane : IStroke, IDisposable
{
    readonly Picture _pic;
    readonly List<Texture2D> _sheets = new();
    readonly Dictionary<Frames, Texture2D> _frames = new();

    /// <summary>The same picture's sheets in other colours, and how the colours of what moves in it change with them.</summary>
    readonly IReadOnlyList<Color[]>? _others;
    readonly Func<Color, Color>? _tone;

    public int Count => _pic.Sheets.Count;

    public PicturePane(Picture pic, IReadOnlyList<Color[]>? others = null, Func<Color, Color>? tone = null) => (_pic, _others, _tone) = (pic, others, tone);

    /// <summary>Uploads one more of its sheets; false once they're all up. (All at once would hold a frame up.)</summary>
    public bool Hang()
    {
        if (_sheets.Count < _pic.Sheets.Count)
        {
            _sheets.Add(Upload(_pic.W, _pic.H, _others?[_sheets.Count] ?? _pic.Sheets[_sheets.Count].Px!));
            return true;
        }
        foreach (var f in _pic.Life.OfType<Frames>())
        {
            if (_frames.ContainsKey(f)) continue;
            // All its frames side by side.
            int n = f.Px.Length;
            var px = new Color[f.W * n * f.H];
            for (int i = 0; i < n; i++)
                for (int y = 0; y < f.H; y++) Array.Copy(f.Px[i], y * f.W, px, y * f.W * n + i * f.W, f.W);
            if (_tone != null) for (int i = 0; i < px.Length; i++) px[i] = _tone(px[i]);
            _frames[f] = Upload(f.W * n, f.H, px);
            return true;
        }
        return false;
    }

    static Texture2D Upload(int w, int h, Color[] px)
    {
        var t = new Texture2D(Gfx.Device, w, h);
        GlUpload.Set(t, null, px);
        return t;
    }

    public void Update(float dt)
    {
        foreach (var s in _pic.Life) s.Update(Math.Min(dt, 0.05f));
    }

    public void Dispose()
    {
        foreach (var t in _sheets) t.Dispose();
        foreach (var t in _frames.Values) t.Dispose();
        _sheets.Clear();
        _frames.Clear();
    }

    SpriteBatch _sb = null!;
    Rectangle _win;
    float _dx;

    /// <summary>
    /// Draws the sheets from one to another (the last one not) through the window. sway is how far the nearest has slid,
    /// in pixels; up says how far each sheet stands (1: upright, a little more: it swings past).
    /// </summary>
    public void Draw(SpriteBatch sb, Rectangle window, int from, int to, float sway, Func<int, float> up)
    {
        while (Hang()) { }
        (_sb, _win) = (sb, window);
        for (int i = from; i < to; i++)
        {
            float stands = up(i);
            if (stands <= 0.01f) continue;
            _dx = MathF.Round(sway * (0.08f + 0.92f * _pic.Sheets[i].Depth)) - Easel.Margin;
            int from_ = (int)-_dx;
            if (stands >= 1)
            {
                // Past upright it's a little too tall: its top is cut off by the window.
                int h = (int)(_pic.H / stands);
                sb.Draw(_sheets[i], window, new Rectangle(from_, _pic.H - h, window.Width, h), Color.White);
            }
            else
            {
                int h = (int)(window.Height * stands);
                float dark = 0.62f + 0.38f * stands;
                sb.Draw(_sheets[i], new Rectangle(window.X, window.Bottom - h, window.Width, h), new Rectangle(from_, 0, window.Width, _pic.H), new Color(dark, dark, dark));
            }
            if (stands < 0.99f) continue;
            foreach (var s in _pic.Life)
                if (s.After == i) { _dx = MathF.Round(sway * (0.08f + 0.92f * s.Depth)) - Easel.Margin; s.Draw(this); }
        }
    }

    /// <summary>Draws what of a texture's part lies inside the window.</summary>
    void Clip(Texture2D t, Rectangle src, float x, float y, Color c)
    {
        var at = new Rectangle(_win.X + (int)MathF.Round(x + _dx), _win.Y + (int)MathF.Round(y), src.Width, src.Height);
        var seen = Rectangle.Intersect(at, _win);
        if (seen.Width <= 0 || seen.Height <= 0) return;
        _sb.Draw(t, seen, new Rectangle(src.X + seen.X - at.X, src.Y + seen.Y - at.Y, seen.Width, seen.Height), c);
    }

    void IStroke.Dab(float x, float y, float w, float h, Color c, float a)
    {
        if (a <= 0) return;
        if (_tone != null) c = _tone(c);
        var at = Rectangle.Intersect(new Rectangle(_win.X + (int)MathF.Round(x + _dx), _win.Y + (int)MathF.Round(y), Math.Max(1, (int)MathF.Round(w)), Math.Max(1, (int)MathF.Round(h))), _win);
        if (at.Width > 0 && at.Height > 0) _sb.Draw(Gfx.Pixel, at, c * Math.Min(1, a));
    }

    void IStroke.Light(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1 || _tone != null) return;   // (ink doesn't shine)
        int n = (int)MathF.Round(r);
        var t = SceneryView.Round(n, light: true);
        var add = c * Math.Min(1, a);
        add.A = 0;
        Clip(t, t.Bounds, MathF.Round(x) - n, MathF.Round(y) - n, add);
    }

    void IStroke.Puff(float x, float y, float r, Color c, float a)
    {
        if (a <= 0.004f || r < 1) return;
        if (_tone != null) c = _tone(c);
        int n = (int)MathF.Round(r);
        var t = SceneryView.Round(n, light: false);
        Clip(t, t.Bounds, MathF.Round(x) - n, MathF.Round(y) - n, c * Math.Min(1, a));
    }

    void IStroke.Frame(Frames of, int which, float x, float y, float a)
    {
        if (!_frames.TryGetValue(of, out var t)) return;
        which = (which % of.Px.Length + of.Px.Length) % of.Px.Length;
        Clip(t, new Rectangle(which * of.W, 0, of.W, of.H), x, y, Color.White * a);
    }
}
