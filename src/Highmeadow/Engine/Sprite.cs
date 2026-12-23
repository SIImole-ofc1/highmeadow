using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// A picture in one of the atlas pages: a texture and the rectangle inside it. Drawing many
/// sprites from the same page lets SpriteBatch send them to the graphics card in one go,
/// instead of one draw call per picture.
/// </summary>
public sealed class Sprite
{
    public Texture2D Texture { get; }
    public Rectangle Src { get; }
    /// <summary>
    /// The picture with all that reaches out over its edges (a roof's eaves, its outline). It's placed by its size without
    /// that, and drawn with it whenever the whole of it is drawn.
    /// </summary>
    public Rectangle Full { get; }

    public Sprite(Texture2D texture, Rectangle src, Rectangle? full = null)
    {
        Texture = texture;
        Src = src;
        Full = full ?? src;
    }

    /// <summary>How far it reaches out to the left (or, turned round, to the right), and up.</summary>
    internal Vector2 Over(SpriteEffects turned = SpriteEffects.None) => new(
        (turned & SpriteEffects.FlipHorizontally) != 0 ? Full.Right - Src.Right : Src.X - Full.X,
        (turned & SpriteEffects.FlipVertically) != 0 ? Full.Bottom - Src.Bottom : Src.Y - Full.Y);

    /// <summary>All of it, in the picture's own coordinates: from a little less than nothing to a little more than its size.</summary>
    public Rectangle Reach => new(Full.X - Src.X, Full.Y - Src.Y, Full.Width, Full.Height);

    /// <summary>The place all of it takes when the picture itself is drawn into <paramref name="dest"/>.</summary>
    internal Rectangle Spread(Rectangle dest)
    {
        if (Full == Src) return dest;
        float kx = dest.Width / (float)Src.Width, ky = dest.Height / (float)Src.Height;
        int x = (int)MathF.Round(dest.X - (Src.X - Full.X) * kx), y = (int)MathF.Round(dest.Y - (Src.Y - Full.Y) * ky);
        return new Rectangle(x, y, (int)MathF.Round(dest.Right + (Full.Right - Src.Right) * kx) - x, (int)MathF.Round(dest.Bottom + (Full.Bottom - Src.Bottom) * ky) - y);
    }

    public int Width => Src.Width;
    public int Height => Src.Height;
    public Rectangle Bounds => new(0, 0, Src.Width, Src.Height);

    /// <summary>A rectangle in sprite coordinates, moved to where it sits in the atlas page.</summary>
    public Rectangle Map(Rectangle? r) =>
        r is { } v ? new Rectangle(Src.X + v.X, Src.Y + v.Y, v.Width, v.Height) : Src;
}

/// <summary>
/// Packs every generated picture into a few large textures, shelf by shelf.
/// Pictures too big for a page get a texture of their own.
/// </summary>
public static class Atlas
{
    const int PageSize = 4096, Pad = 2, MaxPacked = 1024;

    sealed class Page
    {
        public required Texture2D Texture;
        public int X, Y, ShelfH;
    }

    static readonly List<Page> Pages = new();

    public static int PageCount => Pages.Count;

    /// <summary>How many pictures have been added so far (for performance runs).</summary>
    public static int Added { get; private set; }

    /// <summary>How many pixels of atlas the pictures packed so far take up (a picture painted over an old one's patch adds none).</summary>
    public static long PackedArea { get; private set; }

    /// <summary>For --hitches: who asked for each picture added this frame, and when.</summary>
    public static readonly List<string> Callers = new();

    /// <summary>Uploads premultiplied pixels and returns the sprite that shows them.</summary>
    public static Sprite Add(GraphicsDevice gd, Color[] data, int w, int h)
    {
        Added++;
        PackedArea += (long)w * h;
        if (Prof.On && Callers.Count < 40) Callers.Add(Prof.Caller());
        if (w > MaxPacked || h > MaxPacked)
        {
            var own = new Texture2D(gd, w, h);
            GlUpload.Set(own, null, data);
            return new Sprite(own, new Rectangle(0, 0, w, h));
        }

        var page = Pages.Count > 0 ? Pages[^1] : null;
        if (page != null && page.X + w + Pad > PageSize)
        {
            // Next shelf.
            page.X = 0;
            page.Y += page.ShelfH + Pad;
            page.ShelfH = 0;
        }
        if (page == null || page.Y + h + Pad > PageSize)
        {
            page = new Page { Texture = new Texture2D(gd, PageSize, PageSize) };
            Pages.Add(page);
        }

        var rect = new Rectangle(page.X, page.Y, w, h);
        GlUpload.Set(page.Texture, rect, data);
        page.X += w + Pad;
        page.ShelfH = Math.Max(page.ShelfH, h);
        return new Sprite(page.Texture, rect);
    }

    /// <summary>
    /// Paints new pixels, of the same size, over a sprite's patch and returns a sprite for them:
    /// for caches that let old pictures go, so their room is used again.
    /// </summary>
    public static Sprite Repaint(Sprite old, Color[] data)
    {
        Added++;
        if (Prof.On && Callers.Count < 40) Callers.Add(Prof.Caller());
        if (data.Length != old.Width * old.Height) throw new ArgumentException("Repaint needs a picture of the same size");
        GlUpload.Set(old.Texture, old.Src, data);
        return new Sprite(old.Texture, old.Src);
    }
}

/// <summary>SpriteBatch.Draw for sprites, with the same arguments as for textures.</summary>
public static class SpriteDraw
{
    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Color color) =>
        sb.Draw(s.Texture, pos - s.Over(), s.Full, color);

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Color color) =>
        sb.Draw(s.Texture, s.Spread(dest), s.Full, color);

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color)
    {
        if (src == null) sb.Draw(s, pos, color);
        else sb.Draw(s.Texture, pos, s.Map(src), color);
    }

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Rectangle? src, Color color)
    {
        if (src == null) sb.Draw(s, dest, color);
        else sb.Draw(s.Texture, dest, s.Map(src), color);
    }

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color,
        float rotation, Vector2 origin, float scale, SpriteEffects effects, float depth) =>
        sb.Draw(s, pos, src, color, rotation, origin, new Vector2(scale), effects, depth);

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color,
        float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth) =>
        sb.Draw(s.Texture, pos, src == null ? s.Full : s.Map(src), color, rotation, src == null ? origin + s.Over(effects) : origin, scale, effects, depth);

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Rectangle? src, Color color,
        float rotation, Vector2 origin, SpriteEffects effects, float depth) =>
        sb.Draw(s.Texture, dest, s.Map(src), color, rotation, origin, effects, depth);
}
