using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow;

/// <summary>
/// Paints the app icon with the game's own renderer: the cabin under the peaks, as a rounded
/// 1024x1024 image in the shape macOS uses. Run with --icon path.png.
/// </summary>
public static class IconMaker
{
    const int Size = 1024;
    const int Crop = 160;          // pixels of the game view in the icon
    const int Scale = 5;           // each game pixel becomes 5x5
    const int Body = Crop * Scale; // 800, close to Apple's 824 grid
    const float Radius = Body * 0.2237f;

    // Where the crop sits in the 480x270 view, with the camera at the meadow's top-left.
    static readonly Point CropAt = new(32, 58);
    static readonly Vector2 Cam = new(0, 0);

    public static void Write(GraphicsDevice gd, SpriteBatch sb, string path)
    {
        var s = GameState.NewGame(77);
        s.Clock.Minutes = 10 * 60;
        var view = new MeadowView();
        view.Update(0.016f, s, Cam, Vector2.Zero);

        using var rt = new RenderTarget2D(gd, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
        gd.SetRenderTarget(rt);
        gd.Clear(Color.Black);
        view.Draw(sb, s, Cam, 0, Array.Empty<IActor>(), null, brunoHere: false);
        gd.SetRenderTarget(null);

        var scene = new Color[rt.Width * rt.Height];
        rt.GetData(scene);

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
                    int sx = CropAt.X + Math.Clamp((x - offset) / Scale, 0, Crop - 1);
                    int sy = CropAt.Y + Math.Clamp((y - offset) / Scale, 0, Crop - 1);
                    var p = scene[sy * rt.Width + sx];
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

        using var tex = new Texture2D(gd, Size, Size);
        tex.SetData(output);
        using var fs = File.Create(path);
        tex.SaveAsPng(fs, Size, Size);
        Console.WriteLine("icon: " + path);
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
