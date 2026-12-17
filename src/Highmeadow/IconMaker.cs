using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow;

/// <summary>
/// Makes the app icon from the game's logo (Assets/logo.png): the logo in the rounded square macOS
/// uses, 1024x1024 with a soft shadow. Run with --icon path.png.
/// </summary>
public static class IconMaker
{
    const int Size = 1024;
    const int Body = 824;          // Apple's icon grid
    const float Radius = Body * 0.2237f;

    public static void Write(GraphicsDevice gd, SpriteBatch sb, string path)
    {
        var output = Render(gd);
        using var tex = new Texture2D(gd, Size, Size);
        tex.SetData(output);
        using var fs = File.Create(path);
        tex.SaveAsPng(fs, Size, Size);
        Console.WriteLine("icon: " + path);
    }

    /// <summary>The icon, 1024x1024, in plain (not premultiplied) colour.</summary>
    public static Color[] Render(GraphicsDevice gd)
    {
        using var stream = typeof(IconMaker).Assembly.GetManifestResourceStream("Highmeadow.logo.png")!;
        using var logo = Texture2D.FromStream(gd, stream);
        int lw = logo.Width, lh = logo.Height;
        var px = new Color[lw * lh];
        logo.GetData(px);
        // Bilinear sample of the logo at (u, v) in 0..1.
        Color Sample(float u, float v)
        {
            float fx = Math.Clamp(u * lw - 0.5f, 0, lw - 1), fy = Math.Clamp(v * lh - 0.5f, 0, lh - 1);
            int x0 = (int)fx, y0 = (int)fy, x1 = Math.Min(lw - 1, x0 + 1), y1 = Math.Min(lh - 1, y0 + 1);
            float tx = fx - x0, ty = fy - y0;
            var top = Vector4.Lerp(px[y0 * lw + x0].ToVector4(), px[y0 * lw + x1].ToVector4(), tx);
            var bot = Vector4.Lerp(px[y1 * lw + x0].ToVector4(), px[y1 * lw + x1].ToVector4(), tx);
            return new Color(Vector4.Lerp(top, bot, ty));
        }

        var output = new Color[Size * Size];
        int offset = (Size - Body) / 2;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // Soft shadow under the rounded square.
                float shadowD = RoundedDistance(x + 0.5f - offset, y + 0.5f - offset - 14);
                float shadow = 0.32f * Math.Clamp(1 - (shadowD + 4) / 26f, 0, 1);
                var c = new Color(0, 0, 0) * shadow;

                float d = RoundedDistance(x + 0.5f - offset, y + 0.5f - offset);
                float cover = Math.Clamp(0.5f - d, 0, 1);
                if (cover > 0)
                {
                    var p = Sample((x + 0.5f - offset) / Body, (y + 0.5f - offset) / Body);
                    // Over the shadow, with the edge pixels partly covered.
                    c = new Color(
                        (byte)(p.R * cover + c.R * (1 - cover)),
                        (byte)(p.G * cover + c.G * (1 - cover)),
                        (byte)(p.B * cover + c.B * (1 - cover)),
                        (byte)(255 * cover + c.A * (1 - cover)));
                }
                // PNGs store plain (not premultiplied) colour.
                if (c.A > 0 && c.A < 255)
                    c = new Color((byte)Math.Min(255, c.R * 255 / c.A), (byte)Math.Min(255, c.G * 255 / c.A), (byte)Math.Min(255, c.B * 255 / c.A), c.A);
                output[y * Size + x] = c;
            }
        return output;
    }

    /// <summary>Distance outside the rounded square (negative inside), in output pixels.</summary>
    static float RoundedDistance(float x, float y)
    {
        float half = Body / 2f;
        float qx = Math.Abs(x - half) - (half - Radius);
        float qy = Math.Abs(y - half) - (half - Radius);
        float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
        return MathF.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - Radius;
    }
}
