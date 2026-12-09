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

    /// <summary>Uploads premultiplied pixels and returns the sprite that shows them.</summary>
    public static Sprite Add(GraphicsDevice gd, Color[] data, int w, int h)
    {
        Added++;
        if (w > MaxPacked || h > MaxPacked)
        {
            var own = new Texture2D(gd, w, h);
            own.SetData(data);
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
        page.Texture.SetData(0, rect, data, 0, data.Length);
        page.X += w + Pad;
        page.ShelfH = Math.Max(page.ShelfH, h);
        return new Sprite(page.Texture, rect);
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
