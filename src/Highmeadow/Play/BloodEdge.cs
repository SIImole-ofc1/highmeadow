using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Blood creeping in from the edges of the screen when the farmer is badly hurt: blocky red
/// pixels, thickest in the corners, with drips running down from the top, throbbing with the
/// heartbeat. The worse the hurt, the further in it reaches.
/// </summary>
public sealed class BloodEdge
{
    const int Px = 3;          // one blood pixel, in screen pixels
    const int Reach = 26;      // how many blood pixels in from the edge it can reach

    readonly List<(short X, short Y, float Rank, byte Shade)> _cells = new();
    readonly List<(short X, float Len, float Speed)> _drips = new();
    int _w, _h;

    static readonly Color[] Shades = { new(92, 0, 8), new(128, 4, 14), new(168, 14, 24), new(205, 28, 36) };

    void Build(int vw, int vh)
    {
        _w = vw;
        _h = vh;
        _cells.Clear();
        _drips.Clear();
        int cols = vw / Px + 1, rows = vh / Px + 1;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                int edge = Math.Min(Math.Min(x, cols - 1 - x), Math.Min(y, rows - 1 - y));
                if (edge >= Reach) continue;
                // Corners reach further in; ragged by noise so it looks splashed, not drawn with a ruler.
                float cx = Math.Min(x, cols - 1 - x) / (float)Reach, cy = Math.Min(y, rows - 1 - y) / (float)Reach;
                float corner = MathF.Min(1, MathF.Sqrt(cx * cy) * 1.4f);
                float n = Noise.Hash(x, y, 1301) * 0.35f + Noise.Smooth(x * 0.21f, y * 0.21f, 1302) * 0.45f;
                float rank = edge / (float)Reach * 0.75f + corner * 0.35f + n * 0.5f - 0.15f;
                byte shade = (byte)Math.Clamp((int)((1 - edge / (float)Reach) * 3.2f + Noise.Hash(x, y, 1303) * 1.2f), 0, 3);
                _cells.Add(((short)(x * Px), (short)(y * Px), rank, shade));
            }
        for (int x = 4; x < vw - 4; x += 5 + (int)(Noise.Hash(x, 0, 1304) * 26))
            _drips.Add(((short)x, 10 + Noise.Hash(x, 1, 1305) * 50, 0.6f + Noise.Hash(x, 2, 1306) * 1.4f));
    }

    /// <param name="amount">0 for none, 1 for the screen nearly closed in.</param>
    /// <param name="time">Seconds, for the drips and the throb.</param>
    public void Draw(SpriteBatch sb, int vw, int vh, float amount, float time, float beat)
    {
        if (amount <= 0.001f) return;
        if (vw != _w || vh != _h) Build(vw, vh);
        float reach = amount * (0.55f + 0.12f * beat);
        float alpha = Math.Clamp(0.55f + 0.45f * amount, 0, 1);
        foreach (var (x, y, rank, shade) in _cells)
        {
            if (rank > reach) continue;
            // The innermost pixels of the blood are thinner.
            float a = rank > reach - 0.06f ? alpha * 0.55f : alpha;
            sb.Fill(x, y, Px, Px, Shades[shade] * a);
        }
        // Drips running down from the top, longer the worse it is.
        foreach (var (x, len, speed) in _drips)
        {
            float l = len * amount * (0.6f + 0.4f * (0.5f + 0.5f * MathF.Sin(time * speed + x)));
            if (l < 3) continue;
            sb.Fill(x, 0, Px, MathF.Round(l / Px) * Px, Shades[1] * alpha);
            sb.Fill(x, MathF.Round(l / Px) * Px, Px, Px, Shades[3] * alpha);   // the bead at the end
        }
    }

    /// <summary>A heartbeat: two quick throbs, then a rest. 0 at rest, up to 1 on a beat.</summary>
    public static float Beat(float time, float bpm)
    {
        float p = time * bpm / 60f % 1f;
        float one = MathF.Max(0, 1 - MathF.Abs(p - 0.05f) / 0.07f);
        float two = MathF.Max(0, 1 - MathF.Abs(p - 0.25f) / 0.07f) * 0.7f;
        return MathF.Max(one, two);
    }
}
