using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Little painted scenes for loading screens, drawn straight from shapes so they need none of
/// the game's art: dawn over the peaks, a campfire under the stars, a snowy cabin, rain on the
/// fields, fireflies by a lake, and an autumn wind. Each one moves gently.
/// </summary>
public static class LoadingArt
{
    public static readonly string[] Names =
    {
        "Dawn over the peaks", "A fire under the stars", "Snow on the cabin", "Rain on the fields", "Fireflies by the lake", "Autumn wind",
    };

    public static int Count => Names.Length;

    public static readonly string[] Tips =
    {
        "Hold C or E with the watering can and it waters every dry patch in reach.",
        "Keep a torch in your torch slot: the farmer lights it at dusk, and slimes keep away from it.",
        "Gnomes and skeletons are bolder than slimes. Only lamps, fires and lit windows keep them off.",
        "Hold the sword button to keep slashing, and keep walking while you do. Hit a skeleton while its club is up to knock it off balance.",
        "Food mends your hearts as well as your energy. A night's sleep mends them all.",
        "Press E at the waystone by your cabin to travel. Make more at the workbench and set them wherever you roam.",
        "In winter only frost kale grows in the cold. Keep other crops warm with a brazier or a campfire.",
        "Village elders sell land. Wild land is cheaper than land near a village.",
        "Talk to villagers every day. Good friends sometimes have a little gift for you.",
        "Bakers pay well for crops, smiths for ore, fishers for fish, florists for wild flowers.",
        "Summer days are long and winter nights are longer. Plan your day by the season.",
        "Pet your animals every day, and they'll give twice as much.",
        "Snowballs come from the drifts around your home in winter. Three make a snowman.",
        "Travelling merchants bring clothes you can't find anywhere else.",
        "Copper is in the highlands. Iron, gold and crystal are up in the quarry. Mined ore grows back in a few nights.",
        "The backpack's Decor tab makes walls, floors and ornaments. Walls join up, and monsters can't get past them.",
        "The valley never ends. Keep walking east or west and new land, lakes and villages grow ahead of you.",
        "Rain waters your crops for you. Enjoy a day off!",
        "Press H to show or hide the controls.",
        "A present waits under the Christmas tree from the 25th of winter.",
    };

    /// <summary>
    /// Paints scene number which. The scene is laid out in the top part of the screen, so the
    /// fire, the cabin and the trees stay clear of the words along the bottom; the ground carries
    /// on down to the edge.
    /// </summary>
    public static void Draw(SpriteBatch sb, int which, float t, int w, int fullH, int seed)
    {
        int h = (int)(fullH * 0.84f);
        switch (which % Count)
        {
            case 0: Dawn(sb, t, w, h, seed); break;
            case 1: Campfire(sb, t, w, h, seed); break;
            case 2: SnowyCabin(sb, t, w, h, seed); break;
            case 3: RainyFields(sb, t, w, h, seed); break;
            case 4: Fireflies(sb, t, w, h, seed); break;
            default: AutumnWind(sb, t, w, h, seed); break;
        }
    }

    // ───────────────────────── Building blocks ─────────────────────────

    /// <summary>Tall enough to reach the bottom of any screen.</summary>
    const int Below = 2000;

    static void Sky(SpriteBatch sb, int w, int h, Color top, Color bottom)
    {
        for (int y = 0; y < h; y += 2) sb.Fill(0, y, w, 2, Color.Lerp(top, bottom, y / (float)h));
        sb.Fill(0, h, w, Below, bottom);
    }

    /// <summary>A mountain or hill ridge, filled down to the bottom of the screen. Snow on the high parts.</summary>
    static void Ridge(SpriteBatch sb, int w, int h, float baseY, float amp, float freq, int seed, Color col, float drift = 0, Color? snow = null)
    {
        for (int x = 0; x < w; x += 2)
        {
            float fx = (x + drift) * freq;
            float n = Noise.Smooth(fx, 0, seed) * 0.7f + Noise.Smooth(fx * 2.9f, 3, seed + 1) * 0.3f;
            float top = MathF.Round(baseY - n * amp);
            sb.Fill(x, top, 2, Below, col);
            if (snow is { } s && n > 0.6f) sb.Fill(x, top, 2, MathF.Round((n - 0.6f) * amp * 0.8f) + 1, s);
        }
    }

    /// <summary>A row of pine silhouettes along a line.</summary>
    static void Pines(SpriteBatch sb, int w, float baseY, int seed, Color col, float minH = 10, float maxH = 22, int gap = 7)
    {
        for (int i = 0, x = -4; x < w + 8; i++, x += gap + (int)(Noise.Hash(i, 1, seed) * gap))
        {
            float th = minH + Noise.Hash(i, 2, seed) * (maxH - minH);
            float bottom = baseY + Noise.Hash(i, 3, seed) * 4;
            for (int k = 0; k < th; k++)
            {
                int half = (int)(k * 0.36f) + (k % 4 == 3 ? 1 : 0);
                sb.Fill(x - half, bottom - th + k, half * 2 + 1, 1, col);
            }
        }
    }

    /// <summary>A round blob (tree crown, smoke puff) from horizontal strips.</summary>
    static void Blob(SpriteBatch sb, float cx, float cy, float r, Color col)
    {
        for (int dy = (int)-r; dy <= (int)r; dy++)
        {
            float half = MathF.Sqrt(Math.Max(0, r * r - dy * dy));
            sb.Fill(MathF.Round(cx - half), MathF.Round(cy + dy), MathF.Round(half * 2), 1, col);
        }
    }

    static void Glow(SpriteBatch sb, float x, float y, float r, Color col) =>
        sb.Draw(Gfx.Glow, new Rectangle((int)(x - r), (int)(y - r), (int)(r * 2), (int)(r * 2)), col);

    static void Stars(SpriteBatch sb, float t, int w, int h, int seed, int count, float maxY)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Noise.Hash(i, 10, seed) * w, y = Noise.Hash(i, 11, seed) * maxY;
            float tw = 0.45f + 0.55f * (MathF.Sin(t * (1.2f + Noise.Hash(i, 12, seed) * 2) + i) * 0.5f + 0.5f);
            sb.Fill(MathF.Round(x), MathF.Round(y), 1, 1, Color.White * tw * (0.4f + Noise.Hash(i, 13, seed) * 0.6f));
        }
    }

    // ───────────────────────── The scenes ─────────────────────────

    static void Dawn(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x2A3A6E), Hex(0xF6B98A));
        float sunY = h * 0.6f - MathF.Min(t, 6) * 2.5f;
        Glow(sb, w * 0.64f, sunY, 120, new Color(255, 214, 160) * 0.7f);
        Glow(sb, w * 0.64f, sunY, 30, new Color(255, 246, 220) * 0.9f);
        Blob(sb, w * 0.64f, sunY, 9, Hex(0xFFF2C2));
        Ridge(sb, w, h, h * 0.64f, 90, 0.012f, seed, Hex(0xA493B4), t * 0.5f, Hex(0xE8D6DE));
        Ridge(sb, w, h, h * 0.74f, 60, 0.018f, seed + 5, Hex(0x75709A), t * 1.2f, Hex(0xC9C0D8));
        Ridge(sb, w, h, h * 0.84f, 28, 0.03f, seed + 9, Hex(0x45506E), t * 2.5f);
        Pines(sb, w, h * 0.93f, seed, Hex(0x1E2A38), 14, 30, 6);
        sb.Fill(0, h * 0.93f + 3, w, h, Hex(0x1E2A38));
        // A few birds crossing.
        for (int i = 0; i < 4; i++)
        {
            float x = (w * 0.2f + i * 23 + t * 18) % (w + 40) - 20, y = h * 0.3f + i % 2 * 9 + MathF.Sin(t * 2 + i) * 2;
            bool up = ((int)(t * 6) + i) % 2 == 0;
            sb.Fill(x, y + (up ? 0 : 1), 2, 1, Hex(0x2E3440));
            sb.Fill(x + 2, y + 1, 1, 1, Hex(0x2E3440));
            sb.Fill(x + 3, y + (up ? 0 : 1), 2, 1, Hex(0x2E3440));
        }
    }

    static void Campfire(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x070B1E), Hex(0x243058));
        Stars(sb, t, w, h, seed, 110, h * 0.6f);
        Glow(sb, w * 0.2f, h * 0.2f, 26, new Color(200, 210, 255) * 0.4f);
        Blob(sb, w * 0.2f, h * 0.2f, 6, Hex(0xF2F0E6));
        Ridge(sb, w, h, h * 0.66f, 80, 0.012f, seed + 2, Hex(0x1E2646), 0, Hex(0x3A4470));
        Ridge(sb, w, h, h * 0.78f, 34, 0.025f, seed + 4, Hex(0x141A30));
        Pines(sb, w, h * 0.84f, seed + 1, Hex(0x0C1020), 12, 26, 8);
        sb.Fill(0, h * 0.84f + 3, w, h, Hex(0x0C1020));

        // The fire: a warm pool of light, flames, and sparks drifting up.
        float fx = w * 0.5f, fy = h * 0.88f;
        float flick = 0.85f + 0.1f * MathF.Sin(t * 11) + 0.05f * MathF.Sin(t * 27);
        Glow(sb, fx, fy - 6, 110 * flick, new Color(255, 130, 50) * 0.35f);
        Glow(sb, fx, fy - 6, 40 * flick, new Color(255, 180, 90) * 0.6f);
        sb.Fill(fx - 10, fy, 20, 2, Hex(0x3E2716));
        sb.Fill(fx - 8, fy - 1, 16, 1, Hex(0x5A3B24));
        for (int i = 0; i < 5; i++)
        {
            float fh = 6 + 5 * (MathF.Sin(t * (9 + i) + i * 2) * 0.5f + 0.5f) + (i == 2 ? 6 : 0);
            float x = fx - 6 + i * 3;
            sb.Fill(x, fy - fh, 3, fh, Hex(0xE8642A));
            sb.Fill(x + 1, fy - fh * 0.7f, 1, fh * 0.7f, Hex(0xFFC24A));
        }
        for (int i = 0; i < 16; i++)
        {
            float p = (t * 0.5f + i * 0.137f) % 1;
            float x = fx + MathF.Sin(i * 3.1f + p * 6) * 10 * p, y = fy - 8 - p * 70;
            sb.Fill(MathF.Round(x), MathF.Round(y), 1, 1, new Color(255, 200, 120) * (1 - p));
        }
        // Someone sitting by the fire.
        float sx = fx - 26, sy = fy;
        sb.Fill(sx - 4, sy - 9, 8, 9, Hex(0x0A0C16));
        Blob(sb, sx, sy - 12, 3.5f, Hex(0x0A0C16));
        sb.Fill(sx + 3, sy - 9, 1, 8, new Color(255, 150, 80) * (0.5f * flick));
    }

    static void SnowyCabin(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x26305A), Hex(0x8E9CC8));
        Stars(sb, t, w, h, seed, 40, h * 0.35f);
        Ridge(sb, w, h, h * 0.66f, 80, 0.012f, seed + 3, Hex(0x6A78A6), 0, Hex(0xDCE4F2));
        Ridge(sb, w, h, h * 0.76f, 40, 0.022f, seed + 6, Hex(0x4E5C8A), 0, Hex(0xBAC6E0));
        Pines(sb, w, h * 0.8f, seed + 2, Hex(0x24304E), 10, 22, 7);
        sb.Fill(0, h * 0.8f + 3, w, h, Hex(0xB4C0DC));
        sb.Fill(0, h * 0.8f + 3, w, 2, Hex(0xD8E0F0));

        // The cabin: dark logs, a snowy roof, two warm windows, smoke from the chimney.
        float cx = w * 0.42f, cy = h * 0.86f;
        int cw = 70, chh = 34;
        sb.Fill(cx - cw / 2, cy - chh, cw, chh, Hex(0x3A2A2E));
        for (int k = 0; k < 22; k++) sb.Fill(cx - cw / 2 - 6 + k, cy - chh - k, cw + 12 - k * 2, 1, k < 3 ? Hex(0x2A2026) : Hex(0xE6EEF8));
        sb.Fill(cx + 16, cy - chh - 26, 7, 14, Hex(0x4A3A3E));
        float glow = 0.85f + 0.1f * MathF.Sin(t * 3) + (MathF.Sin(t * 0.9f) > 0.98f ? -0.4f : 0);
        foreach (float wx in new[] { cx - 24f, cx + 8f })
        {
            Glow(sb, wx + 6, cy - 18, 30, new Color(255, 190, 110) * (0.45f * glow));
            sb.Fill(wx, cy - 24, 12, 11, new Color(255, 205, 120) * glow);
            sb.Fill(wx + 5, cy - 24, 2, 11, Hex(0x3A2A2E));
            sb.Fill(wx, cy - 19, 12, 1, Hex(0x3A2A2E));
        }
        sb.Fill(cx - 6, cy - 16, 10, 16, Hex(0x2A1E22));
        for (int i = 0; i < 6; i++)
        {
            float p = (t * 0.25f + i / 6f) % 1;
            Blob(sb, cx + 19 + MathF.Sin(p * 5 + i) * 4 + p * 14, cy - chh - 30 - p * 50, 3 + p * 5, new Color(220, 226, 240) * (0.5f * (1 - p)));
        }
        // Falling snow.
        for (int i = 0; i < 160; i++)
        {
            float speed = 10 + Noise.Hash(i, 20, seed) * 16;
            float x = (Noise.Hash(i, 21, seed) * w + MathF.Sin(t * 0.8f + i) * 6) % w;
            float y = (Noise.Hash(i, 22, seed) * h + t * speed) % h;
            sb.Fill(MathF.Round(x), MathF.Round(y), i % 5 == 0 ? 2 : 1, i % 5 == 0 ? 2 : 1, Color.White * 0.85f);
        }
    }

    static void RainyFields(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x3E4858), Hex(0x8A96A6));
        Ridge(sb, w, h, h * 0.62f, 60, 0.014f, seed + 7, Hex(0x6E7E8A));
        Ridge(sb, w, h, h * 0.72f, 30, 0.02f, seed + 8, Hex(0x4E6A5E));
        // Fields in rows, darker as they come closer.
        for (int row = 0; row < 8; row++)
        {
            float y0 = h * 0.74f + row * row * 1.8f + row * 3;
            var col = Color.Lerp(Hex(0x5E8A58), Hex(0x2E5034), row / 7f);
            sb.Fill(0, y0, w, Below, col);
            for (int x = (row * 7) % 11; x < w; x += 9 + row * 2) sb.Fill(x, y0 + 1, 3 + row, 1, Color.Lerp(col, Hex(0x1E3424), 0.4f));
        }
        // A lamp post glowing in the wet.
        float lx = w * 0.72f, ly = h * 0.9f;
        sb.Fill(lx, ly - 36, 2, 36, Hex(0x1E1E24));
        sb.Fill(lx - 3, ly - 40, 8, 5, Hex(0x2A2A30));
        float lg = 0.85f + 0.08f * MathF.Sin(t * 5);
        Glow(sb, lx + 1, ly - 37, 50 * lg, new Color(255, 196, 120) * 0.4f);
        sb.Fill(lx - 1, ly - 38, 4, 3, Hex(0xFFD98A));
        // Rain: slanted streaks.
        for (int i = 0; i < 260; i++)
        {
            float speed = 220 + Noise.Hash(i, 30, seed) * 90;
            float y = (Noise.Hash(i, 31, seed) * (h + 20) + t * speed) % (h + 20) - 10;
            float x = (Noise.Hash(i, 32, seed) * (w + 40) - y * 0.25f + w) % (w + 40) - 20;
            var c = new Color(200, 215, 235) * 0.45f;
            sb.Fill(MathF.Round(x), MathF.Round(y), 1, 3, c);
            sb.Fill(MathF.Round(x - 1), MathF.Round(y + 3), 1, 3, c);
        }
    }

    static void Fireflies(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x181634), Hex(0x7A4E7E));
        Stars(sb, t, w, h, seed, 60, h * 0.4f);
        Ridge(sb, w, h, h * 0.62f, 70, 0.013f, seed + 11, Hex(0x3E3060), 0, Hex(0x6A5A8A));
        Ridge(sb, w, h, h * 0.7f, 30, 0.024f, seed + 12, Hex(0x2A2448));
        // The lake mirrors the sky, with soft ripples.
        float top = h * 0.72f, bottom = h * 0.86f;
        for (float y = top; y < bottom; y += 2)
            sb.Fill(0, y, w, 2, Color.Lerp(Hex(0x7A4E7E), Hex(0x2A2448), (y - top) / (bottom - top)));
        for (int i = 0; i < 30; i++)
        {
            float y = top + 2 + Noise.Hash(i, 40, seed) * (bottom - top - 4);
            float x = (Noise.Hash(i, 41, seed) * w + MathF.Sin(t * 0.7f + i) * 10) % w;
            sb.Fill(MathF.Round(x), MathF.Round(y), 6 + i % 4 * 3, 1, Hex(0xB490C0) * 0.5f);
        }
        sb.Fill(0, bottom, w, Below, Hex(0x141228));
        for (int x = 2; x < w; x += 3 + (x * 7 % 5))
        {
            float rh = 6 + Noise.Hash(x, 42, seed) * 12;
            float sway = MathF.Sin(t * 1.3f + x * 0.2f);
            sb.Fill(x + (sway > 0.5f ? 1 : 0), bottom - rh + 4, 1, rh, Hex(0x141228));
        }
        // Fireflies drifting and pulsing.
        for (int i = 0; i < 46; i++)
        {
            float x = Noise.Hash(i, 43, seed) * w + MathF.Sin(t * 0.4f + i * 1.7f) * 22;
            float y = h * 0.5f + Noise.Hash(i, 44, seed) * h * 0.42f + MathF.Sin(t * 0.6f + i) * 10;
            float pulse = MathF.Max(0, MathF.Sin(t * (1.5f + i % 3 * 0.4f) + i * 2.3f));
            if (pulse < 0.05f) continue;
            Glow(sb, x, y, 7, new Color(220, 255, 140) * (0.5f * pulse));
            sb.Fill(MathF.Round(x), MathF.Round(y), 1, 1, new Color(240, 255, 180) * pulse);
        }
    }

    static void AutumnWind(SpriteBatch sb, float t, int w, int h, int seed)
    {
        Sky(sb, w, h, Hex(0x5E6EA8), Hex(0xF6C17E));
        Glow(sb, w * 0.3f, h * 0.55f, 100, new Color(255, 190, 120) * 0.55f);
        Blob(sb, w * 0.3f, h * 0.55f, 10, Hex(0xFFE3A6));
        Ridge(sb, w, h, h * 0.66f, 70, 0.012f, seed + 13, Hex(0x9A7A8A), 0, Hex(0xE6D2CC));
        Ridge(sb, w, h, h * 0.76f, 30, 0.02f, seed + 14, Hex(0xA8643A));
        // Round trees in orange and red on the rolling hill.
        Color[] crowns = { Hex(0xD9822E), Hex(0xC0502A), Hex(0xE8B04A), Hex(0x9A4A26) };
        for (int i = 0; i < 9; i++)
        {
            float x = (i + 0.5f) * w / 9f + (Noise.Hash(i, 50, seed) - 0.5f) * 30, y = h * 0.8f + Noise.Hash(i, 51, seed) * 6;
            float r = 8 + Noise.Hash(i, 52, seed) * 7;
            sb.Fill(x - 1, y - 4, 3, 10, Hex(0x4A2E1E));
            var c = crowns[i % crowns.Length];
            Blob(sb, x, y - 4 - r, r, c);
            Blob(sb, x - r * 0.3f, y - 6 - r * 1.2f, r * 0.55f, Color.Lerp(c, Color.White, 0.2f));
        }
        sb.Fill(0, h * 0.84f, w, h, Hex(0x7A5A2E));
        sb.Fill(0, h * 0.84f, w, 2, Hex(0x9A7A3A));
        // Leaves blowing past.
        for (int i = 0; i < 60; i++)
        {
            float speed = 40 + Noise.Hash(i, 53, seed) * 50;
            float x = (Noise.Hash(i, 54, seed) * (w + 40) + t * speed) % (w + 40) - 20;
            float y = Noise.Hash(i, 55, seed) * h + MathF.Sin(t * 2 + i) * 8 + t * 6 % h;
            y %= h;
            sb.Fill(MathF.Round(x), MathF.Round(y), 2, 1, crowns[i % crowns.Length]);
            if (((int)(t * 4) + i) % 2 == 0) sb.Fill(MathF.Round(x) + 1, MathF.Round(y) + 1, 1, 1, crowns[(i + 1) % crowns.Length]);
        }
    }
}
