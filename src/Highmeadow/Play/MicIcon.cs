using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The microphone in the bottom-left corner while playing together. Idle, it breathes softly and its
/// little meter shows what the mic hears; talking, it brightens, bobs with the voice and sends waves out
/// to both sides; muted, it's dim with a red line through it. Its colour is picked in Settings.
/// </summary>
public static class MicIcon
{
    public static readonly string[] ColorNames = { "Cream", "Gold", "Mint", "Sky", "Rose", "Lilac", "Coral" };
    static readonly uint[] Colors = { 0xFFF3D6, 0xF2C14E, 0x8FE3B0, 0x8CC8FF, 0xF4A8CF, 0xC8A8F4, 0xFF9A7A };

    public static Color ColorOf(int i) => Hex(Colors[Math.Clamp(i, 0, Colors.Length - 1)]);

    /// <summary>Where it sits: the bottom-left corner of the view.</summary>
    public static Rectangle Spot(int vh) => new(6, vh - 26, 22, 22);

    /// <summary>
    /// Draws the mic. <paramref name="level"/> is what the mic hears (0 to 1), <paramref name="talking"/>
    /// whether the voice is going out, <paramref name="talkT"/> how long it has been talking or quiet.
    /// </summary>
    public static void Draw(SpriteBatch sb, int vh, int colorIndex, float level, bool talking, bool muted, bool pushToTalk, float time, float talkT, string? key)
    {
        var spot = Spot(vh);
        var tint = ColorOf(colorIndex);
        var outline = Hex(0x2A1E22);
        // A soft round plate behind, so it reads on grass and snow alike.
        var plate = new Rectangle(spot.X, spot.Y, spot.Width, spot.Height);
        sb.Fill(new Rectangle(plate.X + 2, plate.Y, plate.Width - 4, plate.Height), outline * 0.55f);
        sb.Fill(new Rectangle(plate.X, plate.Y + 2, plate.Width, plate.Height - 4), outline * 0.55f);
        if (talking) sb.Border(new Rectangle(plate.X + 1, plate.Y + 1, plate.Width - 2, plate.Height - 2), tint * (0.5f + 0.5f * MathF.Abs(MathF.Sin(time * 6))));

        // Idle it breathes; talking it bobs with the voice.
        float breathe = muted ? 0.45f : talking ? 1f : 0.7f + 0.15f * MathF.Sin(time * 2.2f);
        int bob = talking ? -(int)MathF.Round(level * 2.5f) : 0;
        var body = tint * breathe;
        int cx = spot.Center.X, top = spot.Y + 4 + bob;

        // The capsule: rounded at top and bottom, with a grille.
        sb.Fill(new Rectangle(cx - 3, top, 6, 10), outline);
        sb.Fill(new Rectangle(cx - 4, top + 1, 8, 8), outline);
        sb.Fill(new Rectangle(cx - 2, top + 1, 4, 8), body);
        sb.Fill(new Rectangle(cx - 3, top + 2, 6, 6), body);
        for (int g = 0; g < 3; g++) sb.Fill(new Rectangle(cx - 2, top + 3 + g * 2, 4, 1), outline * 0.35f);
        // A glint.
        sb.Fill(new Rectangle(cx - 2, top + 2, 1, 2), Color.White * (0.6f * breathe));
        // The holder: a cup round the bottom, a stem and a foot.
        int cy = spot.Y + 11;
        sb.Fill(new Rectangle(cx - 6, cy, 1, 3), body);
        sb.Fill(new Rectangle(cx + 5, cy, 1, 3), body);
        sb.Fill(new Rectangle(cx - 5, cy + 3, 10, 1), body);
        sb.Fill(new Rectangle(cx, cy + 4, 1, 3), body);
        sb.Fill(new Rectangle(cx - 3, cy + 7, 7, 1), body);

        if (muted)
        {
            // A red line, corner to corner.
            for (int i = 0; i < 16; i++) sb.Fill(new Rectangle(spot.X + 3 + i, spot.Y + 3 + i, 2, 1), Hex(0xE0483A));
        }
        else if (talking)
        {
            // Waves going out to both sides, the louder the further.
            for (int w = 0; w < 3; w++)
            {
                float phase = (time * 2.5f + w / 3f) % 1f;
                float a = (1 - phase) * Math.Clamp(level * 2 + 0.3f, 0, 1);
                int r = 6 + (int)(phase * 6);
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = cx + side * (r + 1);
                    sb.Fill(new Rectangle(x, top + 3, 1, 4), tint * a);
                    sb.Fill(new Rectangle(x - side, top + 1, 1, 2), tint * (a * 0.8f));
                    sb.Fill(new Rectangle(x - side, top + 7, 1, 2), tint * (a * 0.8f));
                }
            }
        }
        else
        {
            // The quiet meter under it: three dots that light with what the mic hears.
            for (int d = 0; d < 3; d++)
            {
                bool lit = level > 0.08f + d * 0.18f;
                sb.Fill(new Rectangle(spot.Right + 2, spot.Bottom - 5 - d * 5, 2, 3), lit ? tint : tint * 0.25f);
            }
        }
        if (key != null)
        {
            var f = Gfx.Font;
            string text = muted ? $"{key}: unmute" : pushToTalk ? $"hold {key}" : "";
            if (text.Length > 0) f.DrawOutlined(sb, text, new Vector2(spot.Right + 7, spot.Y + 7), muted ? Hex(0xF4A8A0) : Hex(0xFFF3D6) * 0.8f, outline);
        }
    }

    /// <summary>Little waves by the name of a farmer who is talking.</summary>
    public static void Talking(SpriteBatch sb, int x, int y, float level, float time, Color tint)
    {
        for (int w = 0; w < 2; w++)
        {
            float phase = (time * 3 + w * 0.5f) % 1f;
            float a = (1 - phase) * Math.Clamp(level * 2 + 0.4f, 0, 1);
            int r = 2 + (int)(phase * 4);
            sb.Fill(new Rectangle(x + r, y + 2, 1, 4), tint * a);
            sb.Fill(new Rectangle(x + r - 1, y + 1, 1, 1), tint * (a * 0.7f));
            sb.Fill(new Rectangle(x + r - 1, y + 6, 1, 1), tint * (a * 0.7f));
        }
    }
}
