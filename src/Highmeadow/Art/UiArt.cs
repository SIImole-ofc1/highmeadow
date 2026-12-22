using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Carved and gilded things for the panels: the frame a portrait hangs in.</summary>
public static partial class Sprites
{
    /// <summary>How wide the wood of a portrait's frame is, on every side.</summary>
    public const int FrameEdge = 6;

    static readonly Dictionary<int, Sprite> PortraitFrames = new();

    /// <summary>A carved wooden frame, open in the middle, round a portrait drawn this many times its size.</summary>
    public static Sprite PortraitFrame(int scale)
    {
        if (PortraitFrames.TryGetValue(scale, out var have)) return have;
        return PortraitFrames[scale] = PaintFrame(BustW * scale, BustH * scale).ToTexture(_gd);
    }

    static Canvas PaintFrame(int iw, int ih)
    {
        int e = FrameEdge, w = iw + 2 * e, h = ih + 2 * e;
        var c = new Canvas(w, h);
        Color ink = Hex(0x2B1A12), dark = Hex(0x54321C), mid = Hex(0x80522E), light = Hex(0xA8713F), pale = Hex(0xCC9558), gold = Hex(0xE8BC5A), shine = Hex(0xFFE9A8);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int d = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                if (d >= e) continue;
                // The outside corners are rounded off.
                int cx = Math.Min(x, w - 1 - x), cy = Math.Min(y, h - 1 - y);
                if (cx + cy < 2) continue;
                bool top = d == y || d == x && !(d == h - 1 - y);
                bool lit = d == y || d == x;
                int along = d == y || d == h - 1 - y ? x : y;
                var col = d switch
                {
                    0 => ink,
                    1 => lit ? pale : dark,
                    2 => lit ? light : mid,
                    // A rope carved along the middle of it.
                    3 => (along + (lit ? 0 : 2)) % 5 is 0 or 1 ? (lit ? light : mid) : (along + (lit ? 0 : 2)) % 5 == 4 ? ink : dark,
                    4 => lit ? gold.Mul(0.86f) : gold,
                    _ => ink,
                };
                if (cx + cy == 2 && d > 0) col = ink;
                if (d == 4 && (along * 7) % 23 == 0) col = shine;
                c.Set(x, y, col);
            }
        // A brass flower at each corner.
        foreach (var (fx, fy) in new[] { (4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5) })
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    int r2 = x * x + y * y;
                    if (r2 > 18) continue;
                    var col = r2 > 12 ? ink : x == 0 && y == 0 ? shine : r2 <= 2 ? Hex(0xB0402E) : (x == 0 || y == 0) ? gold : Math.Abs(x) == Math.Abs(y) ? Hex(0xA87A30) : x + y < 0 ? Hex(0xF2D27A) : Hex(0xC8963E);
                    c.Set(fx + x, fy + y, col);
                }
        // A sprig of leaves with berries carved at the top, and a smaller one at the foot.
        void Sprig(int cx, int cy, int up, int half)
        {
            for (int x = -half; x <= half; x++)
            {
                int bend = (int)MathF.Round(MathF.Cos(x / (float)half * 1.5f) * 2 * up);
                for (int t = -1; t <= 1; t++)
                {
                    if (t != 0 && Math.Abs(x) % 4 is 0) continue;
                    int px = cx + x, py = cy - bend + t;
                    c.Set(px, py, t == -1 ? Hex(0x9CC46A) : t == 0 ? Hex(0x6E9E48) : Hex(0x47702E));
                }
            }
            foreach (int bx in new[] { -1, 0, 1 })
                for (int y = 0; y < 2; y++) c.Set(cx + bx, cy - 2 * up - 1 + y + (bx == 0 ? -1 : 0), y == 0 && bx == 0 ? Hex(0xF08A6A) : Hex(0xC8382E));
        }
        Sprig(w / 2, 4, 1, 13);
        Sprig(w / 2, h - 4, -1, 7);
        return c;
    }
}
