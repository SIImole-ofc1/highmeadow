using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The big sun and moon that cross the sky behind the mountains, in sizes from small to giant (picked
/// in Settings, Environment). The moon is lit from the upper left: grey seas, craters with a shadowed
/// rim on the lit side and a bright one opposite, darker towards its edge. The sun is a disc of warm
/// rings, white-hot in the middle and orange at the rim, its surface a little mottled.
/// </summary>
public static partial class Sprites
{
    /// <summary>Across, in pixels, for each size: hidden, small, normal, big, giant.</summary>
    public static readonly int[] SunSizes = { 0, 16, 28, 44, 72 }, MoonSizes = { 0, 14, 26, 46, 84 };

    /// <summary>[size] (index 0 is hidden and holds the smallest picture).</summary>
    public static Sprite[] BigSun = null!, BigMoon = null!;

    static void BuildHeavens()
    {
        BigSun = SunSizes.Select((d, i) => Bake(MakeSun(Math.Max(d, SunSizes[1])), $"bigsun{i}")).ToArray();
        BigMoon = MoonSizes.Select((d, i) => Bake(MakeMoon(Math.Max(d, MoonSizes[1])), $"bigmoon{i}")).ToArray();
    }

    // The moon's craters, on a disc of radius 1: centre and size. The small ones show only on a big moon.
    static readonly (float X, float Y, float R)[] Craters =
    {
        (-0.38f, -0.18f, 0.16f), (0.32f, 0.3f, 0.19f), (0.12f, -0.5f, 0.1f), (-0.12f, 0.44f, 0.12f),
        (0.52f, -0.16f, 0.09f), (-0.56f, 0.3f, 0.08f), (0.02f, 0.06f, 0.07f), (-0.3f, -0.6f, 0.06f),
        (0.6f, 0.42f, 0.05f), (0.28f, -0.28f, 0.05f), (-0.62f, -0.05f, 0.05f), (0.08f, 0.7f, 0.06f),
    };

    static Canvas MakeMoon(int d)
    {
        var c = new Canvas(d, d);
        float r = d / 2f;
        var tones = new[] { Hex(0x6E7486), Hex(0x8E93A2), Hex(0xB2B4BC), Hex(0xD2D2CE), Hex(0xEDEBE0), Hex(0xFBF8EE) };
        var light = Vector3.Normalize(new Vector3(-0.55f, -0.6f, 0.6f));
        int craters = d < 20 ? 3 : d < 40 ? 7 : Craters.Length;
        for (int y = 0; y < d; y++)
            for (int x = 0; x < d; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r, rr = nx * nx + ny * ny;
                if (rr > 1) continue;
                float nz = MathF.Sqrt(1 - rr);
                float lit = 0.55f + 0.45f * Math.Max(0, Vector3.Dot(new Vector3(nx, ny, nz), light));
                // The seas: soft grey patches, the same on every size of moon.
                float sea = Noise.Smooth((nx + 1) * 2.2f, (ny + 1) * 2.2f, 931) * 0.7f + Noise.Smooth((nx + 1) * 5f, (ny + 1) * 5f, 932) * 0.3f;
                if (sea > 0.56f) lit -= 0.16f;
                else if (sea > 0.5f) lit -= 0.07f;
                // Craters: the wall nearest the light in shadow, the far wall catching it, the floor a little dark.
                for (int k = 0; k < craters; k++)
                {
                    var (cx, cy, cr) = Craters[k];
                    float dx = nx - cx, dy = ny - cy, dd = MathF.Sqrt(dx * dx + dy * dy) / cr;
                    if (dd > 1.15f) continue;
                    float toward = -(dx * light.X + dy * light.Y) / (MathF.Sqrt(dx * dx + dy * dy) + 0.001f);
                    if (dd > 1) { if (toward < -0.2f) lit += 0.08f; continue; }   // the raised rim, lit on the far side
                    if (dd > 0.6f) lit += toward > 0.2f ? -0.22f : toward < -0.3f ? 0.12f : -0.05f;
                    else lit -= 0.08f;
                }
                // Darker towards the edge, and a thin cool rim to part it from the glow.
                lit -= (1 - nz) * 0.18f;
                if (rr > 0.86f && d >= 20) lit -= 0.08f;
                lit += (Noise.Hash(x, y, 933) - 0.5f) * 0.05f;
                int tone = Math.Clamp((int)MathF.Floor(lit * tones.Length - 0.6f), 0, tones.Length - 1);
                c.Set(x, y, tones[tone]);
            }
        return c;
    }

    static Canvas MakeSun(int d)
    {
        var c = new Canvas(d, d);
        float r = d / 2f;
        var rings = new[] { Hex(0xFFFDF0), Hex(0xFFF2B8), Hex(0xFFE07A), Hex(0xFFC54E), Hex(0xF79A32) };
        for (int y = 0; y < d; y++)
            for (int x = 0; x < d; x++)
            {
                float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r, rr = nx * nx + ny * ny;
                if (rr > 1) continue;
                // Warm rings outwards from a white-hot middle sitting a touch up and left, a little mottled.
                float dist = MathF.Sqrt((nx + 0.12f) * (nx + 0.12f) + (ny + 0.12f) * (ny + 0.12f));
                float v = dist * 0.92f + (Noise.Smooth(x * 0.45f, y * 0.45f, 941) - 0.5f) * (d > 30 ? 0.16f : 0.06f);
                int ring = Math.Clamp((int)(v * rings.Length), 0, rings.Length - 1);
                if (rr > 0.88f) ring = rings.Length - 1;
                c.Set(x, y, rings[ring]);
            }
        return c;
    }
}
