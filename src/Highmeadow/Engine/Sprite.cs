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

    public Sprite(Texture2D texture, Rectangle src)
    {
        Texture = texture;
        Src = src;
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
        sb.Draw(s.Texture, pos, s.Src, color);

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Color color) =>
        sb.Draw(s.Texture, dest, s.Src, color);

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color) =>
        sb.Draw(s.Texture, pos, s.Map(src), color);

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Rectangle? src, Color color) =>
        sb.Draw(s.Texture, dest, s.Map(src), color);

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color,
        float rotation, Vector2 origin, float scale, SpriteEffects effects, float depth) =>
        sb.Draw(s.Texture, pos, s.Map(src), color, rotation, origin, scale, effects, depth);

    public static void Draw(this SpriteBatch sb, Sprite s, Vector2 pos, Rectangle? src, Color color,
        float rotation, Vector2 origin, Vector2 scale, SpriteEffects effects, float depth) =>
        sb.Draw(s.Texture, pos, s.Map(src), color, rotation, origin, scale, effects, depth);

    public static void Draw(this SpriteBatch sb, Sprite s, Rectangle dest, Rectangle? src, Color color,
        float rotation, Vector2 origin, SpriteEffects effects, float depth) =>
        sb.Draw(s.Texture, dest, s.Map(src), color, rotation, origin, effects, depth);
}
