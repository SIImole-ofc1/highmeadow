using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// The lights of one frame, in screen pixels. They are painted into a light map that darkens
/// everything they don't reach, and bright ones also get a soft halo on top.
/// </summary>
public sealed class Lights
{
    public readonly record struct Light(Vector2 Pos, float Radius, Color Color, float Halo, Sprite? Shape = null, Rectangle Source = default, float Rise = 0);

    readonly List<Light> _items = new();
    public IReadOnlyList<Light> Items => _items;

    public void Clear() => _items.Clear();

    /// <param name="halo">How strong the glow drawn on top is, 0 for none.</param>
    /// <param name="rise">How far above the ground it burns, for its reflection in the puddles; 0 for none.</param>
    public void Add(Vector2 pos, float radius, Color color, float halo = 0, float rise = 0)
    {
        if (radius <= 0.5f) return;
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        if (pos.X + radius < 0 || pos.Y + radius < 0 || pos.X - radius > w || pos.Y - radius > h) return;
        _items.Add(new Light(pos, radius, color, halo, Rise: rise));
    }

    /// <summary>
    /// Light in the shape of part of a picture (source), its top-left at pos, evenly over all of it: the
    /// moon, which the night mustn't dim, a column at a time down to where the mountains hide it.
    /// </summary>
    public void AddShape(Vector2 pos, Sprite shape, Rectangle source, Color color)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        if (source.Width <= 0 || source.Height <= 0 || pos.X + source.Width < 0 || pos.Y + source.Height < 0 || pos.X > w || pos.Y > h) return;
        _items.Add(new Light(pos, Math.Max(source.Width, source.Height) / 2f, color, 0, shape, source));
    }

    public static void Glow(SpriteBatch sb, Vector2 center, float radius, Color c) =>
        sb.Draw(Gfx.Glow, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), c);
}
