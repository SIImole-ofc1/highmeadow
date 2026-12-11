using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Where the sun is, for the shadows things cast: long and leaning west in the morning, short at
/// midday, long and leaning east in the evening. Faint under cloud, gone at night and indoors.
/// </summary>
public static class Sun
{
    /// <summary>How far a shadow leans sideways for each pixel it reaches down the screen.</summary>
    public static float Skew { get; private set; }

    /// <summary>How long a shadow is, as a share of the height of what casts it.</summary>
    public static float Length { get; private set; } = 0.4f;

    /// <summary>How dark the shadows are (0 when there are none).</summary>
    public static float Alpha { get; private set; }

    public static void Set(float solarHour, float night, Weather weather, bool sheltered)
    {
        float t = Math.Clamp((solarHour - 13f) / 7f, -1, 1);
        Skew = t * 1.1f;
        Length = 0.32f + 0.3f * MathF.Abs(t);
        float day = MathF.Pow(Math.Clamp(1 - night, 0, 1), 1.5f);
        float cloud = weather switch { Weather.Rain => 0.3f, Weather.Snow => 0.45f, _ => 1f };
        Alpha = sheltered ? 0 : 0.26f * day * cloud;
    }

    /// <summary>
    /// The shadow of a picture lying on the ground: its outline, flattened and laid down the screen
    /// from its foot, leaning with the hour. <paramref name="at"/> is where the picture's top left is
    /// drawn, <paramref name="foot"/> the screen y of the ground it stands on.
    /// </summary>
    public static void Cast(SpriteBatch sb, Sprite tex, Vector2 at, float foot, float fade = 1, Rectangle? part = null)
    {
        if (Alpha <= 0.01f) return;
        var src = part ?? tex.Bounds;
        int bottom = (int)MathF.Round(foot - at.Y) - src.Y; // rows of the picture above the ground
        bottom = Math.Min(bottom, src.Height);
        if (bottom <= 2) return;
        var col = Color.Black * (Alpha * fade);
        float len = Length;
        int rows = (int)(bottom * len);
        const int band = 2;
        for (int r = 0; r < rows; r += band)
        {
            int hi = (int)(bottom - (r + band) / len), lo = (int)(bottom - r / len);
            hi = Math.Max(0, hi);
            if (lo <= hi) continue;
            var dst = new Rectangle((int)MathF.Round(at.X + Skew * (r + 1)), (int)MathF.Round(foot) + r, src.Width, band);
            sb.Draw(tex.Texture, dst, tex.Map(new Rectangle(src.X, src.Y + hi, src.Width, lo - hi)), col, 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);
        }
    }

    /// <summary>A small walker's shadow: a soft smudge stretched the way the light falls, from the feet.</summary>
    public static void Smudge(SpriteBatch sb, Vector2 feet, float width, float height, float fade = 1)
    {
        if (Alpha <= 0.01f) return;
        float len = height * Length;
        var mid = feet + new Vector2(Skew * len * 0.5f, len * 0.5f - 1);
        sb.Draw(Gfx.Glow, new Rectangle((int)MathF.Round(mid.X - width / 2f), (int)MathF.Round(mid.Y - len / 2f), (int)width, Math.Max(3, (int)len)),
            Color.Black * (Alpha * 0.9f * fade));
    }
}
