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
    public readonly record struct Light(Vector2 Pos, float Radius, Color Color, float Halo);

    readonly List<Light> _items = new();
    public IReadOnlyList<Light> Items => _items;

    public void Clear() => _items.Clear();

    /// <param name="halo">How strong the glow drawn on top is, 0 for none.</param>
    public void Add(Vector2 pos, float radius, Color color, float halo = 0)
    {
        if (radius <= 0.5f) return;
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        if (pos.X + radius < 0 || pos.Y + radius < 0 || pos.X - radius > w || pos.Y - radius > h) return;
        _items.Add(new Light(pos, radius, color, halo));
    }

    public static void Glow(SpriteBatch sb, Vector2 center, float radius, Color c) =>
        sb.Draw(Gfx.Glow, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), c);
}
