using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The little window in the clock: the valley with the sky over it as it is now. The sun goes across it from six in the
/// morning, the moon after it (waxing and waning through the month), it rains and snows in it, the mountains wear the
/// season, and at night the cabin's window is lit. Bruno's stall stands in it, open or shuttered.
/// </summary>
static class SkyDial
{
    public const int W = 96, H = 27;

    static readonly Print?[] Lands = new Print?[4];
    static Print? _sun, _cloud;
    static readonly Print?[] Moons = new Print?[8];

    /// <summary>The sky at some hours: its top, its foot, and how dark the land is.</summary>
    static readonly (float Hour, Color Top, Color Foot, float Night)[] Hours =
    {
        (4.5f, Hex(0x10163A), Hex(0x24305E), 1), (5.6f, Hex(0x2C3A74), Hex(0xB8788A), 0.7f), (6.5f, Hex(0x5C7CBC), Hex(0xFFC890), 0.2f),
        (8.5f, Hex(0x4E9EE0), Hex(0xBCE6F6), 0), (16, Hex(0x4696DC), Hex(0xC6E8F2), 0), (18, Hex(0x5A80C0), Hex(0xFFD694), 0.08f),
        (19.5f, Hex(0x4A4A90), Hex(0xFF9464), 0.35f), (20.8f, Hex(0x262C62), Hex(0x90527E), 0.75f), (22, Hex(0x10163A), Hex(0x2A3668), 1), (30, Hex(0x0C1130), Hex(0x1E284E), 1),
    };

    static (Color Top, Color Foot, float Night) At(float hour)
    {
        for (int i = 1; i < Hours.Length; i++)
        {
            var (a, b) = (Hours[i - 1], Hours[i]);
            if (hour > b.Hour) continue;
            float k = Math.Clamp((hour - a.Hour) / (b.Hour - a.Hour), 0, 1);
            return (Color.Lerp(a.Top, b.Top, k), Color.Lerp(a.Foot, b.Foot, k), MathHelper.Lerp(a.Night, b.Night, k));
        }
        return (Hours[^1].Top, Hours[^1].Foot, 1);
    }

    /// <summary>Only the sky, in a window of any size. Returns how much of a night it is, 0 to 1.</summary>
    public static float Sky(SpriteBatch sb, Rectangle r, GameState s, float time) => Sky(sb, r, s, time, out _, out _);

    static float Sky(SpriteBatch sb, Rectangle r, GameState s, float time, out Color foot, out Color dull)
    {
        float hour = s.Clock.Minutes / 60f;
        (var top, foot, float night) = At(hour);
        float grey = s.Weather == Weather.Sunny ? 0 : 0.78f;
        dull = Color.Lerp(s.Weather == Weather.Snow ? Hex(0xB4C0D0) : Hex(0x76869A), Hex(0x1C2238), night);
        (top, foot) = (Color.Lerp(top, dull, grey), Color.Lerp(foot, Color.Lerp(dull, Color.White, 0.12f * (1 - night)), grey));
        // Bands, as it's painted everywhere else.
        for (int y = 0; y < r.Height; y += 3) sb.Fill(new Rectangle(r.X, r.Y + y, r.Width, Math.Min(3, r.Height - y)), Color.Lerp(top, foot, MathF.Min(1, y / (r.Height * 0.74f))));

        if (night > 0.3f && grey == 0)
            for (int i = 0; i < 18; i++)
            {
                float a = (night - 0.3f) / 0.7f * (0.55f + 0.45f * MathF.Sin(time * (1.2f + i % 5 * 0.4f) + i * 2.1f));
                sb.Fill(new Rectangle(r.X + 3 + (int)(Noise.Hash(i, 1, 611) * (r.Width - 6)), r.Y + 1 + (int)(Noise.Hash(i, 2, 611) * r.Height * 0.52f), 1, 1), Hex(0xFFF6DA) * a);
            }

        // The sun from six till half past eight in the evening, the moon from half past seven till morning.
        void Cross(Texture2D? tex, float k, float a)
        {
            if (tex == null || k is < 0 or > 1) return;
            var p = new Vector2(r.X + 4 + k * (r.Width - 8), r.Bottom - 2 - MathF.Pow(MathF.Sin(k * MathF.PI), 0.8f) * (r.Height - 9));
            Clip(sb, tex, (int)MathF.Round(p.X - tex.Width / 2f), (int)MathF.Round(p.Y - tex.Height / 2f), r, Color.White * a);
        }
        float shine = 1 - grey * 1.3f;
        Cross((_sun ??= new Print(Sun)).Tex, (hour - 5.8f) / 14.6f, shine);
        int phase = ((s.Clock.Day - 1) * 8 / GameClock.DaysPerSeason) % 8;
        Cross((Moons[phase] ??= new Print(() => Moon(phase))).Tex, (hour - 19.2f) / 11.5f, Math.Min(1, shine + 0.1f));

        // Clouds going by: a couple on a fine day, a lid of them in the rain.
        if ((_cloud ??= new Print(Cloud)).Tex is { } cloud)
        {
            int n = grey > 0 ? 6 : 2;
            var tint = Color.Lerp(Color.Lerp(Color.White, foot, 0.25f), Hex(0x2A3258), night * 0.8f);
            if (grey > 0) tint = Color.Lerp(tint, dull, 0.45f);
            for (int i = 0; i < n; i++)
            {
                float span = r.Width + 34, x = (time * (1.1f + i % 3 * 0.35f) + i * span / n + i * 7) % span - 28;
                Clip(sb, cloud, r.X + (int)x, r.Y + 1 + i * 5 % 9, r, tint * (grey > 0 ? 0.95f : 0.9f));
            }
        }

        return night;
    }

    public static void Draw(SpriteBatch sb, Rectangle r, GameState s, float time)
    {
        float night = Sky(sb, r, s, time, out var foot, out _);
        int season = (int)s.Clock.Season;
        if ((Lands[season] ??= new Print(() => Land(season))).Tex is { } land)
        {
            var tint = Color.Lerp(Color.Lerp(Color.White, foot, 0.12f), Hex(0x3A4478), night * 0.92f);
            if (s.Weather != Weather.Sunny) tint = Color.Lerp(tint, new Color(tint.R * 3 / 4, tint.G * 3 / 4, tint.B * 4 / 5), 0.8f);
            sb.Draw(land, new Vector2(r.X, r.Y), tint);
        }
        // The cabin's window and its smoke, and the stall: a lamp in it while it's open, boards when it isn't.
        if (night > 0.25f)
        {
            sb.Fill(new Rectangle(r.X + 72, r.Y + 21, 2, 2), Hex(0xFFD874) * night);
            sb.Fill(new Rectangle(r.X + 71, r.Y + 20, 4, 4), Hex(0xFFB040) * (0.25f * night));
        }
        for (int i = 0; i < 3; i++)
        {
            float life = (time * 0.35f + i / 3f) % 1;
            sb.Fill(new Rectangle(r.X + 77 + (int)(life * 4), r.Y + 15 - (int)(life * 7), 1 + (i & 1), 1), Color.Lerp(Color.White, foot, 0.3f) * ((1 - life) * (0.6f - 0.3f * night)));
        }
        if (s.World.IsInterior || s.World.FindBuilding(BuildingKind.Stall) != null)
        {
            var front = new Rectangle(r.X + 20, r.Y + 21, 6, 3);
            sb.Fill(front, s.StallOpen ? Hex(0xFFE08A) : Color.Lerp(Hex(0x5A3A24), Hex(0x141428), night * 0.7f));
            if (s.StallOpen) { sb.Fill(new Rectangle(front.X + 1, front.Y + 1, 1, 1), Hex(0xD8483A)); sb.Fill(new Rectangle(front.X + 3, front.Y + 1, 1, 1), Hex(0x4E9A3C)); }
        }

        Falling(sb, r, s, time);

        // Set back in its frame: a line of dark wood round it, and the frame's shadow along the top.
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, 1), Hex(0x1A1020) * 0.45f);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, 1), Hex(0x1A1020) * 0.18f);
        sb.Fill(new Rectangle(r.X, r.Y, 1, r.Height), Hex(0x1A1020) * 0.3f);
        sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x4A2C18));
    }

    /// <summary>The rain or the snow that's coming down.</summary>
    public static void Falling(SpriteBatch sb, Rectangle r, GameState s, float time)
    {
        if (s.Weather == Weather.Rain)
            for (int i = 0; i < r.Width / 3; i++)
            {
                float k = (time * (1.7f + i % 4 * 0.2f) + Noise.Hash(i, 3, 612)) % 1;
                int x = (int)(Noise.Hash(i, 4, 612) * (r.Width + 6) - k * 5), y = (int)(k * (r.Height + 3)) - 3;
                for (int d = 0; d < 3; d++) if (x - d / 2 >= 0 && x - d / 2 < r.Width && y + d >= 0 && y + d < r.Height) sb.Fill(new Rectangle(r.X + x - d / 2, r.Y + y + d, 1, 1), Hex(0xE2F0FC) * 0.8f);
            }
        else if (s.Weather == Weather.Snow)
            for (int i = 0; i < r.Width / 4; i++)
            {
                float k = (time * (0.22f + i % 4 * 0.05f) + Noise.Hash(i, 5, 613)) % 1;
                int x = (int)(Noise.Hash(i, 6, 613) * r.Width + MathF.Sin(time + i) * 2), y = (int)(k * r.Height);
                if (x >= 0 && x < r.Width) sb.Fill(new Rectangle(r.X + x, r.Y + y, 1, 1), Color.White * 0.9f);
            }
    }

    /// <summary>As much of a picture as is inside the window.</summary>
    static void Clip(SpriteBatch sb, Texture2D tex, int x, int y, Rectangle within, Color color)
    {
        var part = Rectangle.Intersect(new Rectangle(x, y, tex.Width, tex.Height), within);
        if (part.Width > 0 && part.Height > 0) sb.Draw(tex, part, new Rectangle(part.X - x, part.Y - y, part.Width, part.Height), color);
    }

    static Canvas Sun()
    {
        var c = new Canvas(17, 17);
        for (int i = 0; i < 8; i++)
        {
            var d = new Vector2(MathF.Cos(i * MathF.PI / 4), MathF.Sin(i * MathF.PI / 4)) * (i % 2 == 0 ? 7.5f : 6.4f);
            c.Set((int)(8.5f + d.X), (int)(8.5f + d.Y), Hex(0xFFE48A));
        }
        c.Ellipse(8.5f, 8.5f, 5.4f, 5.4f, Hex(0xFFC23C));
        c.Ellipse(8.5f, 8.5f, 4.4f, 4.4f, Hex(0xFFDE6A));
        c.Ellipse(7.8f, 7.6f, 2.6f, 2.6f, Hex(0xFFF6C4));
        return c;
    }

    /// <summary>The moon, from new (a thin rim) round to full and back.</summary>
    static Canvas Moon(int phase)
    {
        var c = new Canvas(11, 11);
        // How much of it is lit, from the right as it grows, from the left as it goes.
        float lit = new[] { 0.18f, 0.35f, 0.55f, 0.8f, 1, 0.8f, 0.55f, 0.35f }[phase];
        bool growing = phase <= 4;
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 11; x++)
            {
                float dx = (x + 0.5f - 5.5f) / 4.6f, dy = (y + 0.5f - 5.5f) / 4.6f;
                if (dx * dx + dy * dy > 1) continue;
                float half = MathF.Sqrt(1 - dy * dy), edge = half * (1 - 2 * lit), from = growing ? dx : -dx;
                bool on = from >= edge;
                bool crater = (x, y) is (4, 4) or (5, 4) or (7, 6) or (4, 7) or (6, 8);
                c.Set(x, y, on ? crater ? Hex(0xD6CDB0) : Hex(0xFFF8DC) : Hex(0x3A4470).Alpha(0.75f));
            }
        return c;
    }

    static Canvas Cloud()
    {
        var c = new Canvas(26, 9);
        foreach (var (x, y, rx, ry) in new[] { (13f, 6f, 12f, 2.6f), (9f, 4.4f, 5f, 3.2f), (16f, 3.8f, 5.6f, 3.6f), (21f, 5.4f, 4f, 2.6f) }) c.Ellipse(x, y, rx, ry, Hex(0xF2F4FA));
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 26; x++)
                if (c.Has(x, y)) c.Set(x, y, !c.Has(x, y - 1) ? Color.White : y > 6 ? Hex(0xC4CCE0) : Hex(0xF2F4FA));
        return c;
    }

    /// <summary>The land under the sky: peaks, a wood, the meadow with the road, the stall and the cabin, as the season has them.</summary>
    static Canvas Land(int s)
    {
        var c = new Canvas(W, H);
        var (grass, dark, tree, leaf) = s switch
        {
            0 => (Hex(0x8CC85A), Hex(0x5E9E44), Hex(0x3E7A48), Hex(0xF2A8C4)),
            1 => (Hex(0x6CB848), Hex(0x43903C), Hex(0x2A6A3C), Hex(0x57A848)),
            2 => (Hex(0xC8A24A), Hex(0x9A7636), Hex(0x6A6A38), Hex(0xE07A34)),
            _ => (Hex(0xEEF4FA), Hex(0xC4D4E4), Hex(0x4A7268), Hex(0xE6F0F8)),
        };
        float Ridge(int x, float at, float size, int seed) => at - size * (MathF.Abs((x * 0.045f + seed * 0.37f) % 1 * 2 - 1) * 0.65f + Noise.Smooth(x * 0.16f, seed, 620) * 0.45f);
        for (int x = 0; x < W; x++)
        {
            int far = (int)Ridge(x, 19, 11, 3), near = (int)Ridge(x + 9, 22, 7, 8), hill = (int)(21.5f + MathF.Sin(x * 0.07f + 1) * 1.6f), field = (int)(24 + MathF.Sin(x * 0.05f + 3) * 0.9f);
            for (int y = Math.Max(0, far); y < H; y++)
            {
                bool lit = Ridge(x + 1, 19, 11, 3) <= Ridge(x, 19, 11, 3);
                c.Set(x, y, y < far + (s == 3 ? 6 : 3) + Noise.Hash(x, 5, 621) * 2 ? (lit ? Hex(0xFFFFFF) : Hex(0xD2DEEE)) : lit ? Hex(0x9CB0CC) : Hex(0x7E92B4));
            }
            for (int y = near; y < H; y++) c.Set(x, y, y == near && s == 3 ? Hex(0xE8F0F8) : Hex(0x5E7E8E));
            for (int y = hill; y < H; y++) c.Set(x, y, y == hill ? Color.Lerp(grass, Color.White, 0.2f) : dark);
            for (int y = field; y < H; y++) c.Set(x, y, y == field ? Color.Lerp(grass, Color.White, 0.25f) : grass);
        }
        // Firs along the hill, and two round trees that have the season's colour.
        foreach (int x in new[] { 3, 8, 34, 39, 45, 58, 90 })
        {
            int h = 5 + x % 3, foot = (int)(22.5f + MathF.Sin(x * 0.07f + 1) * 1.6f);
            for (int i = 0; i < h; i++) c.HLine(x - i / 2, x + i / 2, foot - h + i, i < 2 && s == 3 ? Hex(0xF4F8FC) : i % 2 == 0 ? tree : Color.Lerp(tree, Color.Black, 0.22f));
        }
        foreach (int x in new[] { 14, 64, 84 })
        {
            c.VLine(x, 21, 24, Hex(0x5A3C26));
            c.Ball(x + 0.5f, 19.5f, 3.4f, 3, Color.Lerp(leaf, Color.White, 0.3f), leaf, Color.Lerp(leaf, Hex(0x2A2440), 0.32f));
        }
        // The road.
        for (int x = 0; x < W; x++) c.Set(x, 25 + (int)MathF.Round(MathF.Sin(x * 0.09f) * 0.7f), s == 3 ? Hex(0xD0C6B8) : Hex(0xD6B27C));
        // The stall: posts and a striped awning. (Its front is drawn over it, open or shut.)
        c.Rect(19, 20, 8, 5, Hex(0x6E4428));
        for (int x = 18; x < 28; x++) { var stripe = x % 4 < 2 ? Hex(0xD8483A) : Hex(0xFAF0DC); c.Set(x, 18, Color.Lerp(stripe, Color.White, 0.2f)); c.Set(x, 19, stripe); }
        // The cabin, with its green roof running back.
        c.Rect(69, 20, 9, 5, Hex(0xB07844)); c.HLine(69, 77, 22, Hex(0x8A5A30)); c.Rect(75, 22, 2, 3, Hex(0x4E301C)); c.Rect(72, 21, 2, 2, Hex(0x9CCCE0));
        for (int i = 0; i < 5; i++) c.HLine(73 - i - 1, 73 + i + 1, 15 + i, s == 3 ? Hex(0xF4F8FC) : i == 4 ? Hex(0x2A5A2C) : Hex(0x4A9240));
        c.Rect(76, 14, 2, 3, Hex(0x8A8680));
        return c;
    }
}
