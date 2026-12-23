using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What stands round the name of a castle or a crypt: broken towers and fire, or graves, dead trees and a green light behind a door.</summary>
public static partial class PlaceArt
{
    static readonly uint[] Dark = { 0x231D2E, 0x3A3348, 0x5A5268, 0x837A8E, 0xB2A9B8 }, Grave = { 0x26302F, 0x40504C, 0x64776F, 0x8FA397, 0xC0CFC0 },
        Slate = { 0x1A1626, 0x2E2740, 0x4A3F62, 0x6E6088 };
    const uint Fire = 0xFF8A2A, FireUp = 0xFFD25A, Ghost = 0x7CF0A4, GhostUp = 0xD8FFE0;

    /// <summary>Old masonry: rows of stones, lit from the left, with here and there one gone.</summary>
    static void Wall(Canvas c, int x0, int x1, int y0, int y1, uint[] ramp, int seed)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float u = (x - x0) / (float)Math.Max(1, x1 - x0);
                int row = (y - y0) / 4, along = x + (row % 2) * 3;
                bool joint = (y - y0) % 4 == 3 || along % 6 == 5;
                float tone = 0.84f - u * 0.52f + (H(along / 6, row, seed) - 0.5f) * 0.22f - (joint ? 0.2f : 0);
                c.Set(x, y, Of(ramp, tone));
            }
    }

    static void Slit(Canvas c, int x, int y, int h, uint light, uint up)
    {
        c.VLine(x - 1, y, y + h, Hex(0x1A1420));
        c.VLine(x + 1, y, y + h, Hex(0x1A1420));
        for (int i = 0; i <= h; i++) c.Set(x, y + i, Hex(i < h / 2 ? up : light));
        c.Set(x, y - 1, Hex(0x1A1420));
    }

    /// <summary>A round tower: battlements or a steep roof, a slit with fire behind it; a broken one has lost its top on one side.</summary>
    static Canvas Tower(int w, int h, bool roof, bool broken, int seed)
    {
        int roofH = roof ? w + 3 : 0;
        var c = new Canvas(w + 4, h);
        int top = roof ? roofH - 1 : 5;
        Wall(c, 2, w + 1, top, h - 1, Dark, seed);
        // A ledge under the top, a little wider than the shaft.
        for (int x = 0; x < w + 4; x++) for (int y = top; y < top + 3; y++) c.Set(x, y, Of(Dark, 0.95f - x / (w + 4f) * 0.5f - (y - top) * 0.14f));
        if (roof)
            for (int y = 0; y < roofH; y++)
            {
                float half = 0.6f + (w / 2f + 1.6f) * MathF.Pow(y / (float)roofH, 1.12f), mid = (w + 3) / 2f;
                for (int x = (int)MathF.Ceiling(mid - half); x <= mid + half; x++)
                    c.Set(x, y, Of(Slate, 0.92f - (x - mid + half) / (2 * half + 1) * 0.75f - ((y + (x % 4 == 0 ? 1 : 0)) % 4 == 3 ? 0.2f : 0)));
            }
        else
            for (int x = 0; x < w + 4; x++) if (x / 3 % 2 == 0) for (int y = 0; y < top; y++) c.Set(x, y, Of(Dark, 0.95f - x / (w + 4f) * 0.5f));
        Slit(c, w / 2 + 1, top + 8, 5, Fire, FireUp);
        if (h - top > 26) Slit(c, w / 2 + 3, top + 19, 4, Fire, FireUp);
        if (broken)
            for (int x = 0; x < w + 4; x++)
            {
                float cut = top + 2 + (x - w * 0.35f) * 1.15f + (H(x / 2, 3, seed) - 0.5f) * 5;
                for (int y = 0; y < Math.Min(h - 8, cut); y++) c.Set(x, y, Color.Transparent);
            }
        return c;
    }

    /// <summary>A gate between two stout little towers, its portcullis half down, with firelight in the yard behind.</summary>
    static Canvas Gate(int seed)
    {
        const int W = 34, H0 = 29;
        var c = new Canvas(W, H0);
        Wall(c, 6, 27, 8, H0 - 1, Dark, seed);
        for (int x = 6; x < 28; x++) if ((x - 6) / 3 % 2 == 0) for (int y = 5; y < 8; y++) c.Set(x, y, Of(Dark, 0.8f - (x - 6) / 40f));
        foreach (int x0 in new[] { 0, 25 })
        {
            Wall(c, x0, x0 + 8, 5, H0 - 1, Dark, seed + x0);
            for (int x = x0; x < x0 + 9; x++) if ((x - x0) / 2 % 2 == 0) for (int y = 2; y < 5; y++) c.Set(x, y, Of(Dark, 0.92f - (x - x0) / 16f));
            Slit(c, x0 + 4, 11, 3, Fire, FireUp);
        }
        for (int x = 11; x <= 22; x++)
        {
            float u = (x - 16.5f) / 6f;
            int arch = 13 + (int)MathF.Round(6 * (1 - MathF.Sqrt(Math.Max(0, 1 - u * u))));
            for (int y = arch; y < H0; y++) c.Set(x, y, Hex(y > H0 - 5 ? 0xC8641Eu : y > H0 - 8 ? 0x7A3418u : 0x1E1420u));
            for (int y = arch; y < H0 - 7; y++) if (x % 3 == 0 || (y - 14) % 4 == 0) c.Set(x, y, Hex(0x8C8496));
            if (x % 3 == 0) c.Set(x, H0 - 7, Hex(0xC8C0CC));
        }
        return c;
    }

    /// <summary>An iron basket on three legs with a good fire in it.</summary>
    static Canvas Brazier(int h)
    {
        var c = new Canvas(11, h);
        int rim = h - 11;
        for (int y = 0; y < rim + 1; y++)
        {
            float half = 3.6f * MathF.Pow(y / (float)rim, 0.7f), sway = MathF.Sin(y * 0.8f) * 1.1f * (1 - y / (float)rim);
            for (int x = 0; x < 11; x++)
            {
                float d = MathF.Abs(x - 5 - sway);
                if (d <= half) c.Set(x, y, Hex(d < half * 0.4f && y > rim * 0.45f ? 0xFFF2B4u : d < half * 0.75f ? FireUp : Fire));
            }
        }
        c.HLine(1, 9, rim, Hex(0x5A5268));
        c.HLine(1, 9, rim + 1, Hex(0x3A3348));
        c.HLine(2, 8, rim + 2, Hex(0x2C2638));
        c.HLine(3, 7, rim + 3, Hex(0x2C2638));
        foreach (var (x, lean) in new[] { (5, 0), (3, -1), (7, 1) })
            for (int y = rim + 4; y < h; y++) c.Set(x + lean * (y - rim - 4) / 3, y, Hex(lean <= 0 ? 0x5A5268u : 0x3A3348u));
        return c;
    }

    /// <summary>A torn banner on a pole, with a crown on it that nobody wears any more.</summary>
    static Canvas Pennant(int h)
    {
        var c = new Canvas(14, h);
        c.VLine(1, 0, h - 1, Hex(0x8A5A34));
        c.VLine(2, 1, h - 1, Hex(0x4E301C));
        c.Set(1, 0, Hex(FireUp));
        for (int x = 3; x < 13; x++)
        {
            int len = 17 - (x * 5 % 7) - x / 3;
            for (int y = 2; y < Math.Min(h - 3, 2 + len); y++) c.Set(x, y, Hex(x % 5 == 0 ? 0x5E1420u : y < 4 ? 0xB43038u : 0x8E1E2Au));
        }
        foreach (int x in new[] { 5, 7, 9 }) c.Set(x, 7, Hex(FireUp));
        c.HLine(5, 9, 8, Hex(0xD89A34));
        c.HLine(5, 9, 9, Hex(0xD89A34));
        return c;
    }

    /// <summary>A little house for the dead: steps, two pillars, and a door that stands open a crack, with a light behind it that isn't fire.</summary>
    static Canvas Mausoleum(int seed)
    {
        const int W = 34, H0 = 32;
        var c = new Canvas(W, H0);
        for (int y = 0; y < 10; y++)
        {
            float half = 1 + y * 1.75f;
            for (int x = (int)(16.5f - half); x <= 16.5f + half; x++) if (x is >= 0 and < W) c.Set(x, y, Of(Grave, 0.9f - x / (float)W * 0.45f - (y > 7 ? 0.2f : 0)));
        }
        c.Rect(16, 4, 2, 4, Hex(0x26302F));
        c.HLine(15, 18, 5, Hex(0x26302F));
        Wall(c, 3, 30, 10, H0 - 4, Grave, seed);
        c.HLine(1, 32, 10, Of(Grave, 0.95f));
        c.HLine(1, 32, 11, Of(Grave, 0.4f));
        foreach (int x in new[] { 5, 25 })
        {
            for (int y = 12; y < H0 - 3; y++) for (int i = 0; i < 4; i++) c.Set(x + i, y, Of(Grave, 0.98f - i * 0.2f));
            c.HLine(x - 1, x + 4, 12, Of(Grave, 0.9f));
            c.HLine(x - 1, x + 4, H0 - 4, Of(Grave, 0.55f));
        }
        for (int x = 11; x <= 22; x++)
        {
            float u = (x - 16.5f) / 6f;
            int arch = 14 + (int)MathF.Round(4 * (1 - MathF.Sqrt(Math.Max(0, 1 - u * u))));
            for (int y = arch; y < H0 - 3; y++) c.Set(x, y, Hex(x is >= 16 and <= 18 ? x == 17 ? GhostUp : Ghost : x is 15 or 19 ? 0x2E6E50u : 0x18201Eu));
        }
        for (int i = 0; i < 3; i++) c.HLine(2 - i, W - 3 + i, H0 - 3 + i, Of(Grave, 0.92f - i * 0.22f));
        // Moss, down from the ledge.
        for (int x = 2; x < W - 2; x++) for (int y = 0; y < (int)(H(x / 2, 7, seed) * 4 - 1); y++) c.Set(x, 11 + y, Hex(y == 0 ? 0x5E8A48u : 0x3E6636u));
        return c;
    }

    /// <summary>A gravestone: round-headed, a cross, or a slab that has sunk to one side.</summary>
    static Canvas Headstone(int h, int kind, int seed)
    {
        int w = kind == 1 ? 9 : 11;
        var c = new Canvas(w + 3, h);
        if (kind == 1)
        {
            for (int y = 0; y < h; y++) for (int x = 3; x < 6; x++) c.Set(x, y, Of(Grave, 0.95f - (x - 3) * 0.22f));
            for (int x = 0; x < w; x++) for (int y = h / 4; y < h / 4 + 3; y++) c.Set(x, y, Of(Grave, 0.95f - (y - h / 4) * 0.2f - x * 0.02f));
        }
        else
            for (int y = 0; y < h; y++)
            {
                float lean = kind == 2 ? (h - y) * 0.16f : 0, u = Math.Min(1, (y + 0.6f) / (w * 0.42f)), half = w / 2f * MathF.Sqrt(1 - (1 - u) * (1 - u));
                for (int x = 0; x < w; x++)
                {
                    float d = x + 0.5f - w / 2f;
                    if (MathF.Abs(d) > half) continue;
                    c.Set((int)(x + lean), y, Of(Grave, 0.82f - d / w * 0.6f + (H(x / 2, y / 2, seed) - 0.5f) * 0.2f));
                }
            }
        if (kind != 1) foreach (int y in new[] { h / 3, h / 3 + 3 }) c.HLine(3 + (kind == 2 ? 1 : 0), w - 4, y, Of(Grave, 0.15f));
        for (int x = 0; x < c.W; x++) if (c.Has(x, h - 1) && H(x, 4, seed) < 0.7f) { c.Set(x, h - 1, Hex(0x3E6636)); if (H(x, 5, seed) < 0.4f) c.Set(x, h - 2, Hex(0x5E8A48)); }
        return c;
    }

    /// <summary>A skull with a candle burnt down on it.</summary>
    static Canvas Skull(bool candle)
    {
        var c = new Canvas(9, candle ? 14 : 8);
        int y0 = c.H - 8;
        c.Ascii(new[] { ".bbbbbb.", "bwwwwbbs", "bwwwwbbs", "bkkwkkbs", "bkkwkkbs", ".bwkwbs.", "..bbbs..", "..b.b..." }, new Dictionary<char, Color>
            { ['b'] = Hex(0xD8CBAA), ['w'] = Hex(0xF3ECDA), ['s'] = Hex(0xA8987A), ['k'] = Hex(0x2A2030) }, 0, y0);
        if (!candle) return c;
        c.Rect(3, y0 - 3, 2, 4, Hex(0xE8E0CC));
        c.Set(5, y0 - 1, Hex(0xE8E0CC));
        c.Set(3, y0 - 5, Hex(Ghost));
        c.Set(4, y0 - 5, Hex(GhostUp));
        c.Set(3, y0 - 6, Hex(GhostUp));
        c.Set(3, y0 - 4, Hex(GhostUp));
        return c;
    }
}
