using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The weather over somebody's head when the farmer has hurt her: a black cloud with lightning in it while it's fresh, a
/// grey one that rains when the worst is over, and in the end a small white one that's nearly gone.
/// </summary>
public static class StormCloud
{
    /// <summary>The bumps along its top: where, how wide and how high.</summary>
    static readonly (int X, int Y, int R)[] Bumps = { (-7, 1, 4), (-2, -2, 5), (4, -1, 5), (9, 2, 3) };

    /// <param name="feet">Where she stands, on the screen.</param>
    /// <param name="hurt">From 100 down to 1.</param>
    public static void Draw(SpriteBatch sb, Vector2 feet, int hurt, float t, int seed = 0)
    {
        if (hurt <= 0) return;
        bool storm = hurt > 66, rain = hurt > 33;
        int x = (int)MathF.Round(feet.X + MathF.Sin(t * 0.9f + seed) * 2), y = (int)MathF.Round(feet.Y) - 45 + (int)MathF.Round(MathF.Sin(t * 1.7f + seed));
        var (dark, mid, light) = storm ? (Hex(0x2A2438), Hex(0x4A4260), Hex(0x716A8C)) : rain ? (Hex(0x4C5468), Hex(0x7C879C), Hex(0xAAB4C4)) : (Hex(0x8790A2), Hex(0xC2CAD6), Hex(0xEEF2F6));
        float small = storm ? 1 : rain ? 0.86f : 0.64f;
        // A stroke of lightning every few seconds, and the cloud lit by it from inside.
        float beat = (t * 0.55f + seed * 0.37f) % 1;
        bool lit = storm && beat is < 0.045f or > 0.075f and < 0.12f && storm;

        // What comes down out of it.
        if (rain)
            for (int i = 0; i < 6; i++)
            {
                float fall = (t * (storm ? 2.1f : 1.4f) + i * 0.37f + seed) % 1;
                int dx = -8 + i * 3 + (i % 2), dy = 6 + (int)(fall * 17);
                sb.Fill(new Rectangle(x + dx, y + dy, 1, storm ? 3 : 2), Hex(0x8CC4F0) * (0.9f * (1 - fall * fall)));
            }
        if (lit)
        {
            Span<Point> bolt = stackalloc Point[] { new(1, 6), new(0, 7), new(-1, 8), new(-2, 9), new(-1, 10), new(0, 10), new(-1, 11), new(-2, 12), new(-3, 13), new(-4, 14) };
            foreach (var p in bolt)
            {
                sb.Fill(new Rectangle(x + p.X - 1, y + p.Y, 3, 1), Hex(0xFFD85A) * 0.55f);
                sb.Fill(new Rectangle(x + p.X, y + p.Y, 2, 1), Hex(0xFFF9D8));
            }
        }

        // The cloud: an edge, the body, and the light on its back.
        foreach (var (bx, by, r) in Bumps) Ball(bx, by, r + 1, dark);
        Slab(-11, 3, 23, 4, dark);
        foreach (var (bx, by, r) in Bumps) Ball(bx, by, r, lit ? Hex(0xB8AEE0) : mid);
        Slab(-10, 3, 21, 3, lit ? Hex(0x9A90C4) : mid);
        foreach (var (bx, by, r) in Bumps) Slab(bx - r / 2, by - r + 1, r, 1, lit ? Hex(0xFFFBE8) : light);
        Slab(-9, 5, 19, 1, dark * 0.5f);

        void Ball(int cx, int cy, int r, Color c)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int half = (int)MathF.Round(MathF.Sqrt(r * r - dy * dy + 0.5f));
                Slab(cx - half, cy + dy, half * 2 + 1, 1, c);
            }
        }

        void Slab(int px, int py, int w, int h, Color c)
        {
            int x0 = (int)MathF.Floor(px * small), x1 = (int)MathF.Ceiling((px + w) * small), y0 = (int)MathF.Floor(py * small), y1 = (int)MathF.Ceiling((py + h) * small);
            sb.Fill(new Rectangle(x + x0, y + y0, x1 - x0, y1 - y0), c);
        }
    }
}
