using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Art;

/// <summary>For a look at the loading screen's gallery: every painting on one sheet, or one painting large.</summary>
public static class PaintingSheet
{
    public static void Write(GraphicsDevice gd, string path, int? one)
    {
        int tw = one == null ? 320 : 960, th = tw * 3 / 4;
        int n = one == null ? Paintings.Count : 1, cols = one == null ? 8 : 1, rows = (n + cols - 1) / cols;
        var sheet = new Color[cols * tw * rows * th];
        Parallel.For(0, n, i =>
        {
            var px = Paintings.Paint(one ?? i, tw, th);
            int ox = (i % cols) * tw, oy = (i / cols) * th;
            for (int y = 0; y < th; y++) Array.Copy(px, y * tw, sheet, (oy + y) * cols * tw + ox, tw);
        });
        using var tex = new Texture2D(gd, cols * tw, rows * th);
        tex.SetData(sheet);
        using var fs = File.Create(path);
        tex.SaveAsPng(fs, tex.Width, tex.Height);
        Console.WriteLine("paintings: " + path);
    }
}
