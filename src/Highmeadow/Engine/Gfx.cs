using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>Shared textures and small drawing helpers for SpriteBatch.</summary>
public static class Gfx
{
    public static Sprite Pixel { get; private set; } = null!;

    /// <summary>Soft round light, bright in the middle and fading to nothing.</summary>
    public static Sprite Glow { get; private set; } = null!;

    /// <summary>Vertical gradient from opaque white (top) to transparent (bottom).</summary>
    public static Sprite FadeDown { get; private set; } = null!;

    public static PixelFont Font { get; private set; } = null!;

    /// <summary>Adds light using the texture's own premultiplied alpha, so soft edges stay soft.</summary>

    public static readonly BlendState AddSoft = new()

    {

        ColorSourceBlend = Blend.One, ColorDestinationBlend = Blend.One,

        AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One,

    };


    public static readonly BlendState Multiply = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.Zero,
        ColorBlendFunction = BlendFunction.Add,
        // The picture keeps its own alpha: the light map's alpha holds lamp strength, not coverage.
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One,
    };

    /// <summary>The graphics device, for things made on the fly.</summary>
    public static GraphicsDevice Device { get; private set; } = null!;

    public static void Init(GraphicsDevice gd)
    {
        Device = gd;
        // A small white square: Fill stretches its middle pixel, which never touches a neighbour.
        var white = new Canvas(3, 3);
        white.ForEach((_, _, _) => Color.White);
        var w = white.ToTexture(gd);
        Pixel = new Sprite(w.Texture, new Rectangle(w.Src.X + 1, w.Src.Y + 1, 1, 1));

        const int g = 64;
        var glow = new Canvas(g, g);
        for (int y = 0; y < g; y++)
            for (int x = 0; x < g; x++)
            {
                float dx = (x + 0.5f - g / 2f) / (g / 2f), dy = (y + 0.5f - g / 2f) / (g / 2f);
                float d = MathF.Sqrt(dx * dx + dy * dy);
                float a = MathF.Max(0, 1 - d);
                a = a * a * (3 - 2 * a);
                glow.Set(x, y, new Color(255, 255, 255, (int)(a * 255)));
            }
        Glow = glow.ToTexture(gd);

        var fade = new Canvas(1, 128);
        for (int y = 0; y < 128; y++) fade.Set(0, y, new Color(255, 255, 255, 255 - y * 2));
        FadeDown = fade.ToTexture(gd);

        Font = new PixelFont(gd);
    }

    public static void Fill(this SpriteBatch sb, Rectangle r, Color c) => sb.Draw(Pixel, r, c);

    public static void Fill(this SpriteBatch sb, float x, float y, float w, float h, Color c) =>
        sb.Draw(Pixel, new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), (int)MathF.Round(w), (int)MathF.Round(h)), c);

    public static void Border(this SpriteBatch sb, Rectangle r, Color c, int t = 1)
    {
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, t), c);
        sb.Fill(new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        sb.Fill(new Rectangle(r.X, r.Y + t, t, r.Height - 2 * t), c);
        sb.Fill(new Rectangle(r.Right - t, r.Y + t, t, r.Height - 2 * t), c);
    }

    static readonly Color Ink = ColorX.Hex(0x2B1D14);
    static readonly Color WoodDark = ColorX.Hex(0x5E3A20);
    static readonly Color Wood = ColorX.Hex(0x8A5A33);
    static readonly Color WoodLight = ColorX.Hex(0xB07A45);
    public static readonly Color Parchment = ColorX.Hex(0xF4E4C1);
    public static readonly Color ParchmentDark = ColorX.Hex(0xE2CDA0);
    public static readonly Color TextDark = ColorX.Hex(0x4A2E1A);
    public static readonly Color TextMid = ColorX.Hex(0x7A5636);
    public static readonly Color Gold = ColorX.Hex(0xF2C14E);

    /// <summary>
    /// A window: an oak frame with brass on its corners, and old paper in it (or a dark plank), with a soft shadow under
    /// it (see <see cref="Art.Frames"/>). A big one's frame reaches 3 pixels over r.
    /// </summary>
    public static void Panel(this SpriteBatch sb, Rectangle r, bool parchment = true)
    {
        if (Glow != null) sb.Draw(Glow, new Rectangle(r.X - 6, r.Y - 2, r.Width + 12, r.Height + 12), Color.Black * 0.3f);
        if (r.Width < 16 || r.Height < 12 || !Art.Frames.Draw(sb, r, parchment)) Plain(sb, r, parchment);
        else if (r.Width >= 120 && r.Height >= 64 && parchment) return;
        // Brass caps on the corners, each with a rivet catching the light.
        if (r.Width > 30 && r.Height > 30)
            foreach (var (cx, cy) in new[] { (r.X, r.Y), (r.Right - 6, r.Y), (r.X, r.Bottom - 6), (r.Right - 6, r.Bottom - 6) })
            {
                sb.Fill(new Rectangle(cx + 1, cy, 4, 6), ColorX.Hex(0x7E5414));
                sb.Fill(new Rectangle(cx, cy + 1, 6, 4), ColorX.Hex(0x7E5414));
                sb.Fill(new Rectangle(cx + 1, cy + 1, 4, 4), ColorX.Hex(0xD0A044));
                sb.Fill(new Rectangle(cx + 1, cy + 1, 3, 1), ColorX.Hex(0xF2D27A));
                sb.Fill(new Rectangle(cx + 1, cy + 1, 1, 3), ColorX.Hex(0xEAC25A));
                sb.Fill(new Rectangle(cx + 2, cy + 2, 2, 2), ColorX.Hex(0x7A5420));
                sb.Fill(new Rectangle(cx + 2, cy + 2, 1, 1), ColorX.Hex(0xFFF2B4));
            }
    }

    /// <summary>A window drawn with nothing but a white pixel, while the good one is still being painted.</summary>
    static void Plain(SpriteBatch sb, Rectangle r, bool parchment)
    {
        // Outer ink line with the corners knocked off.
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Ink);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Ink);
        // Wood frame.
        var wood = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
        sb.Fill(wood, Wood);
        sb.Fill(new Rectangle(wood.X, wood.Y, wood.Width, 1), WoodLight);
        sb.Fill(new Rectangle(wood.X, wood.Y, 1, wood.Height), WoodLight);
        sb.Fill(new Rectangle(wood.X, wood.Bottom - 1, wood.Width, 1), WoodDark);
        sb.Fill(new Rectangle(wood.Right - 1, wood.Y, 1, wood.Height), WoodDark);
        // Grain along the frame.
        for (int x = wood.X + 5 + (r.Y * 7) % 11; x < wood.Right - 8; x += 9 + (x * 13) % 7)
        {
            int len = 3 + (x * 5) % 6;
            sb.Fill(new Rectangle(x, wood.Y + 1, len, 1), WoodDark * 0.6f);
            sb.Fill(new Rectangle(x + 2, wood.Bottom - 2, len, 1), WoodDark * 0.5f);
        }
        // Inner face.
        var inner = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, r.Height - 8);
        sb.Fill(new Rectangle(inner.X - 1, inner.Y - 1, inner.Width + 2, inner.Height + 2), WoodDark);
        if (parchment)
        {
            sb.Fill(inner, Parchment);
            sb.Fill(new Rectangle(inner.X, inner.Y, inner.Width, 1), ParchmentDark);
            sb.Fill(new Rectangle(inner.X, inner.Y, 1, inner.Height), ParchmentDark);
        }
        else
        {
            sb.Fill(inner, ColorX.Hex(0x6B4426));
        }
        if (parchment && inner.Width > 24 && inner.Height > 24)
        {
            // The paper darkens a touch toward its edges, and has a few fibres in it.
            var edge = ColorX.Hex(0xD9BF8C);
            for (int k = 0; k < 3; k++)
            {
                float a = 0.22f - k * 0.07f;
                sb.Fill(new Rectangle(inner.X + 1 + k, inner.Bottom - 1 - k, inner.Width - 2 - 2 * k, 1), edge * a);
                sb.Fill(new Rectangle(inner.Right - 1 - k, inner.Y + 1 + k, 1, inner.Height - 2 - 2 * k), edge * a);
            }
            for (int k = 0; k < inner.Width * inner.Height / 900; k++)
            {
                int fx = inner.X + 4 + (k * 97 + r.X * 3) % Math.Max(1, inner.Width - 8);
                int fy = inner.Y + 4 + (k * 61 + r.Y * 5) % Math.Max(1, inner.Height - 8);
                sb.Fill(new Rectangle(fx, fy, 2 + k % 3, 1), edge * 0.35f);
            }
        }
    }

    /// <summary>A single inventory-style slot.</summary>
    public static void Slot(this SpriteBatch sb, Rectangle r, bool selected)
    {
        sb.Fill(r, selected ? ColorX.Hex(0xFFE7A8) : ColorX.Hex(0xE9D3A6));
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, 1), ColorX.Hex(0xC9AE7C));
        sb.Fill(new Rectangle(r.X, r.Y, 1, r.Height), ColorX.Hex(0xC9AE7C));
        if (selected)
        {
            sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), ColorX.Hex(0xD9502F), 1);
            sb.Border(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), ColorX.Hex(0xF2C14E), 1);
        }
    }

    /// <summary>A small keyboard key cap with a letter, used in prompts.</summary>
    /// <remarks>While a controller is used, the picture of the button that does the same comes in its place.</remarks>
    public static void KeyCap(this SpriteBatch sb, Vector2 pos, string key)
    {
        if (Pads.InUse && PadMap.SignsOf(key) is { } signs)
        {
            PadSigns.Draw(sb, pos, signs);
            return;
        }
        int w = Math.Max(9, Font.Measure(key) + 5);
        var r = new Rectangle((int)pos.X, (int)pos.Y, w, 11);
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Ink);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Ink);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 3), ColorX.Hex(0xF4E4C1));
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), ColorX.Hex(0xBFA57A));
        Font.Draw(sb, key, new Vector2(r.X + (r.Width - Font.Measure(key)) / 2f, r.Y + 2), TextDark);
    }

    public static int KeyCapWidth(string key) => Pads.InUse && PadMap.SignsOf(key) is { } signs ? PadSigns.Width(signs) : Math.Max(9, Font.Measure(key) + 5);
}
