using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The colours a farmer can pick for their name in the chat and over their head. Gold isn't one of them:
/// it belongs to Highmeadow's owner, whose name and words shine (see <see cref="GoldText"/>).
/// </summary>
public static class NameColors
{
    public static readonly string[] Names =
        { "Cream", "Mint", "Sky", "Rose", "Lilac", "Coral", "Leaf", "Teal", "Blue", "Violet", "Pink", "Red", "Orange", "Silver" };
    static readonly uint[] Colors =
        { 0xFFF3D6, 0x8FE3B0, 0x8CC8FF, 0xF4A8CF, 0xC8A8F4, 0xFF9A7A, 0xA6DC6E, 0x5FD8C8, 0x7C9CFF, 0xB884F2, 0xFF7EB8, 0xFF6A64, 0xFF9F4A, 0xC9D3DE };

    public const int Default = 2;
    public static int Count => Colors.Length;
    public static int Clamp(int i) => Math.Clamp(i, 0, Colors.Length - 1);
    public static Color Of(int i) => Hex(Colors[Clamp(i)]);
}

/// <summary>
/// The owner's words in gold: a warm glow that breathes round the letters, the letters shaded like polished
/// metal (light at the top, deep at the foot), a band of light sweeping across now and then, and little
/// sparkles winking on and off over them. Works at any whole-number scale, in the view or at full resolution.
/// </summary>
public static class GoldText
{
    static readonly Color Light = Hex(0xFFF0B0), Bright = Hex(0xFFD66A), Mid = Hex(0xF2B53A), Deep = Hex(0xC9861E);
    static readonly Color Glow = Hex(0xFFB22E), Edge = Hex(0x3A220E);

    /// <summary>
    /// Draws <paramref name="text"/> at <paramref name="pos"/>, each font pixel <paramref name="scale"/> pixels.
    /// <paramref name="t"/> is the clock (seconds); <paramref name="seed"/> keeps several lines from shining in step.
    /// </summary>
    public static void Draw(SpriteBatch sb, string text, Vector2 pos, int scale, float t, float alpha = 1, float seed = 0, bool glow = true)
    {
        if (text.Length == 0 || alpha <= 0) return;
        var f = Gfx.Font;
        int width = f.Measure(text);
        pos = new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y));

        // The glow: the letters again, spread wide and soft, breathing slowly.
        if (glow)
        {
            float breathe = 0.5f + 0.5f * MathF.Sin(t * 2.6f + seed * 1.7f);
            float ga = (0.16f + 0.16f * breathe) * alpha;
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int d = Math.Abs(dx) + Math.Abs(dy);
                    if (d < 2 || d > 4) continue;
                    float fall = d == 2 ? 1f : d == 3 ? 0.55f : 0.25f;
                    f.Draw(sb, text, pos + new Vector2(dx * scale, dy * scale), Glow * (ga * fall), scale);
                }
        }
        // A dark edge, so it reads on snow and sand.
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0) f.Draw(sb, text, pos + new Vector2(dx * scale, dy * scale), Edge * alpha, scale);

        // The band of light: crosses the text, rests, crosses again. It leans, so its top runs ahead.
        float period = 2.8f, sweep = 1.1f;
        float phase = ((t + seed * 0.9f) % period + period) % period;
        float band = phase < sweep ? -10 + (width + 20) * (phase / sweep) : -1000;

        float x = pos.X;
        foreach (char c in text)
        {
            int gw = f.GlyphWidth(c);
            float cx = (x - pos.X) / scale;
            for (int col = 0; col < gw; col++)
                for (int band3 = 0; band3 < 3; band3++)
                {
                    // Polished: pale at the top, gold through the middle, deep at the foot (and in the tails).
                    int row = band3 switch { 0 => 0, 1 => 3, _ => 5 }, rows = band3 switch { 0 => 3, 1 => 2, _ => 5 };
                    var col0 = band3 switch { 0 => Bright, 1 => Mid, _ => Deep };
                    float lean = (cx + col) + (row + rows * 0.5f) * 0.6f;
                    float shine = Math.Clamp(1 - MathF.Abs(lean - band) / 4.5f, 0, 1);
                    var colr = Color.Lerp(col0, Light, shine * 0.95f);
                    if (shine > 0.75f) colr = Color.Lerp(colr, Color.White, (shine - 0.75f) * 3);
                    f.DrawPart(sb, c, new Vector2(x, pos.Y), colr * alpha, scale, col, 1, row, rows);
                }
            x += f.AdvanceOf(c) * scale;
        }

        // Sparkles: now and then a little star winks over a letter.
        int letters = text.Length;
        for (int k = 0; k < 2; k++)
        {
            float life = 0.9f, at = t * (1 / life) + seed * 3.1f + k * 0.5f;
            int n = (int)MathF.Floor(at);
            float u = at - n;
            uint h = (uint)(n * 2654435761u + (uint)k * 40503u + (uint)(seed * 977));
            if ((h >> 3) % 3 == 0) continue; // not every beat
            int i = (int)(h % (uint)letters);
            if (text[i] == ' ') continue;
            float sx = pos.X + (f.Measure(text[..i]) + 1 + f.GlyphWidth(text[i]) / 2f) * scale;
            float sy = pos.Y + ((h >> 8) % 2 == 0 ? 0 : 5) * scale;
            float size = MathF.Sin(u * MathF.PI);
            Star(sb, new Vector2(sx, sy), scale, size, alpha);
        }
    }

    /// <summary>A four-pointed twinkle: a bright centre with arms that grow and shrink with <paramref name="size"/> (0 to 1).</summary>
    public static void Star(SpriteBatch sb, Vector2 center, int scale, float size, float alpha)
    {
        if (size <= 0.05f) return;
        int arm = (int)MathF.Round(size * 3.2f);
        int x = (int)center.X - scale / 2, y = (int)center.Y - scale / 2;
        var core = Color.White * (alpha * Math.Min(1, size * 1.6f));
        var ray = Light * (alpha * size * 0.9f);
        sb.Fill(new Rectangle(x, y, scale, scale), core);
        for (int a = 1; a <= arm; a++)
        {
            var c = a == arm ? ray * 0.6f : ray;
            sb.Fill(new Rectangle(x - a * scale, y, scale, scale), c);
            sb.Fill(new Rectangle(x + a * scale, y, scale, scale), c);
            sb.Fill(new Rectangle(x, y - a * scale, scale, scale), c);
            sb.Fill(new Rectangle(x, y + a * scale, scale, scale), c);
        }
    }
}
