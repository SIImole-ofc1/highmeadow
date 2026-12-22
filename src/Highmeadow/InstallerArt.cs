using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow;

/// <summary>
/// Paints the pictures the installers show, from the game's own big pictures (see <see cref="Scenery"/>): the Mac installer
/// window's background, the Windows installer's side picture and header strip, and the Windows icon.
/// Run with --installer-art folder.
/// </summary>
public static class InstallerArt
{
    static readonly Color Ink = ColorX.Hex(0x4A2E1A);
    static readonly Color InkSoft = ColorX.Hex(0x7A5636);
    static readonly Color Cream = ColorX.Hex(0xFBF1DC);
    static readonly Color Paper = ColorX.Hex(0xF4E4C1);
    static readonly Color PaperDark = ColorX.Hex(0xE2CDA0);

    /// <summary>The Windows installer's background colour, the paper of its pages.</summary>
    public const string PageColour = "F6EBD5";

    public static void Write(GraphicsDevice gd, SpriteBatch sb, string dir)
    {
        Directory.CreateDirectory(dir);
        DmgBackground(gd, sb, dir);
        Welcome(gd, sb, Path.Combine(dir, "welcome.bmp"));
        Header(Path.Combine(dir, "header.bmp"));
        Ico(gd, Path.Combine(dir, "Highmeadow.ico"));
        Console.WriteLine("installer art: " + dir);
    }

    /// <summary>One of the big pictures as it looks a few seconds in.</summary>
    static Color[] Picture(string name, int w, int h) =>
        Proof.Show(Scenery.Paint(Math.Max(0, Scenery.Find(name)), w, h, new Appearance()), w, h, 4);

    // ───────────────────────── The Mac installer window ─────────────────────────

    /// <summary>Where the game and the Applications folder sit in the 660x400 window, in window points.</summary>
    public const int DmgWidth = 660, DmgHeight = 400, AppX = 165, AppsX = 495, IconsY = 292;

    /// <summary>
    /// Harvest at the old mill at the top, torn off onto warm paper at the bottom, where the
    /// game and the Applications folder sit with a dotted arrow between them. Drawn at twice the size
    /// for Retina screens and halved for the others: dmg-background.png and dmg-background@2x.png.
    /// </summary>
    static void DmgBackground(GraphicsDevice gd, SpriteBatch sb, string dir)
    {
        const int k = 2, W = DmgWidth * k, H = DmgHeight * k, PaintH = 250 * k;
        var art = Picture("Harvest at the old mill", DmgWidth, PaintH / k);
        var px = new Color[W * H];
        var rng = new Random(11);

        // The paper's torn top edge, a little uneven.
        var edge = new int[W];
        for (int x = 0; x < W; x++)
            edge[x] = (int)(236 * k + 5 * k * MathF.Sin(x * 0.011f) + 3 * k * MathF.Sin(x * 0.037f + 1.3f) + rng.Next(0, 3));

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int e = edge[x];
                Color c;
                if (y < e)
                {
                    c = art[Math.Min(y, PaintH - 1) / k * DmgWidth + x / k];
                    // The paper's soft shadow on the picture just above it.
                    float shade = Math.Clamp((y - (e - 16 * k)) / (16f * k), 0, 1);
                    c = c.Mul(1 - 0.35f * shade * shade);
                }
                else
                {
                    // Warm paper with a faint grain, darker towards the corners.
                    float grain = N.V(x * 0.09f, y * 0.09f, 5) * 0.035f + N.V(x * 0.6f, y * 0.6f, 9) * 0.02f;
                    float dx = (x - W / 2f) / (W / 2f), dy = (y - H) / (float)H;
                    float corner = Math.Clamp(dx * dx * 0.5f + dy * dy * 0.25f, 0, 1) * 0.08f;
                    c = Paper.Mul(0.985f + grain - corner);
                    if (y - e < k) c = Cream;                              // a lighter lip along the tear
                    // Soft hollows where the two icons rest.
                    foreach (int ix in new[] { AppX, AppsX })
                    {
                        float ex = (x - ix * k) / (78f * k), ey = (y - (IconsY + 6) * k) / (64f * k);
                        float d = ex * ex + ey * ey;
                        if (d < 1) c = Color.Lerp(c, PaperDark, 0.28f * (1 - d) * (1 - d));
                    }
                }
                c.A = 255;
                px[y * W + x] = c;
            }

        using var baseTex = new Texture2D(gd, W, H);
        baseTex.SetData(px);
        using var rt = new RenderTarget2D(gd, W, H);
        gd.SetRenderTarget(rt);
        gd.Clear(Color.Transparent);
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(baseTex, Vector2.Zero, Color.White);

        // Little flowers along the tear.
        var petals = new[] { ColorX.Hex(0xF7A8C4), ColorX.Hex(0xFFE27A), Color.White, ColorX.Hex(0xB9A2F0) };
        for (int x = 14 * k; x < W - 14 * k; x += rng.Next(34, 70) * k / 2)
        {
            int y = edge[x] - 3 * k, p = k * 3;
            if (y < 0) continue;
            sb.Fill(new Rectangle(x + p / 4, y, p / 2, 7 * k), ColorX.Hex(0x5E8C3A));  // stem
            sb.Fill(new Rectangle(x + p / 4 + p / 2, y + 3 * k, p / 2, k * 2), ColorX.Hex(0x7FA84A)); // leaf
            var col = petals[rng.Next(petals.Length)];
            sb.Fill(new Rectangle(x - p + p / 4, y - p, p, p), col);
            sb.Fill(new Rectangle(x + p / 4, y - p * 2, p, p), col);
            sb.Fill(new Rectangle(x + p - p / 4, y - p, p, p), col);
            sb.Fill(new Rectangle(x + p / 4, y, p, p), col);
            sb.Fill(new Rectangle(x + p / 4, y - p, p, p), ColorX.Hex(0xE8A13A));     // middle
        }

        var font = Gfx.Font;
        void Centered(string text, int cx, int y, int scale, Color fill, Color? outline)
        {
            int w = font.Measure(text) * scale;
            var pos = new Vector2((cx - w / 2) / 2 * 2, y);
            if (outline is { } o)
            {
                font.Draw(sb, text, pos + new Vector2(0, scale * 2), Ink * 0.45f, scale);   // drop shadow
                font.DrawOutlined(sb, text, pos, fill, o, scale);
            }
            else font.Draw(sb, text, pos, fill, scale);
        }
        // Beside the mill, clear of its sails.
        Centered("Highmeadow", 222 * k, 34 * k, 6 * k, Cream, Ink);
        Centered("a cozy farm in the mountains", 222 * k, 88 * k, 2 * k, Cream, Ink);

        // A dotted arrow from the game to Applications, curving up a little.
        Vector2 a = new((AppX + 70) * k, (IconsY - 4) * k), b = new((AppsX - 74) * k, (IconsY - 4) * k);
        var mid = (a + b) / 2 - new Vector2(0, 22 * k);
        int dots = 13, dot = 4 * k;
        for (int i = 0; i <= dots; i++)
        {
            float t = i / (float)dots;
            var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
            sb.Fill(new Rectangle((int)p.X - dot / 2, (int)p.Y - dot / 2, dot, dot), InkSoft);
        }
        // Its head: two short strokes of dots back from the tip.
        var tip = b + new Vector2(3 * k, 1 * k);
        var back = Vector2.Normalize(b - mid);
        foreach (float turn in new[] { 0.75f, -0.75f })
        {
            var way = Vector2.Transform(-back, Matrix.CreateRotationZ(turn));
            for (int i = 0; i < 4; i++)
            {
                var p = tip + way * (i * 4.5f * k);
                sb.Fill(new Rectangle((int)p.X - dot / 2, (int)p.Y - dot / 2, dot, dot), InkSoft);
            }
        }
        Centered("drag to install", (AppX + AppsX) / 2 * k, (IconsY - 46) * k, 2 * k, Ink, null);
        Centered("Then open it from Applications. Have a cozy time!", W / 2, 381 * k, k, InkSoft, null);
        sb.End();
        gd.SetRenderTarget(null);

        var big = new Color[W * H];
        rt.GetData(big);
        for (int i = 0; i < big.Length; i++) big[i].A = 255;
        SavePng(gd, big, W, H, Path.Combine(dir, "dmg-background@2x.png"));
        SavePng(gd, Shrink(big, W, H, DmgWidth, DmgHeight), DmgWidth, DmgHeight, Path.Combine(dir, "dmg-background.png"));
    }

    // ───────────────────────── The Windows installer ─────────────────────────

    /// <summary>The tall picture on the welcome and finish pages: 164x314, the castle over its falls.</summary>
    static void Welcome(GraphicsDevice gd, SpriteBatch sb, string path)
    {
        const int W = 164, H = 314, Wide = 460, Left = 279;
        // The pictures are made for wide frames: paint a wide one and keep the part with the castle.
        var wide = Picture("The castle over the falls", Wide, H);
        var art = new Color[W * H];
        for (int y = 0; y < H; y++)
            Array.Copy(wide, y * Wide + Left, art, y * W, W);
        // Dusk at the bottom, so the name reads.
        for (int y = 0; y < H; y++)
        {
            float t = Smooth(H * 0.70f, H * 0.94f, y) * 0.86f;
            for (int x = 0; x < W; x++)
            {
                var c = Color.Lerp(art[y * W + x], ColorX.Hex(0x1C1220), t);
                c.A = 255;
                art[y * W + x] = c;
            }
        }
        using var baseTex = new Texture2D(gd, W, H);
        baseTex.SetData(art);
        using var rt = new RenderTarget2D(gd, W, H);
        gd.SetRenderTarget(rt);
        gd.Clear(Color.Black);
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(baseTex, Vector2.Zero, Color.White);
        var font = Gfx.Font;
        void Line(string text, int y, int scale, Color c) =>
            font.DrawOutlined(sb, text, new Vector2((W - font.Measure(text) * scale) / 2, y), c, Ink, scale);
        Line("Highmeadow", H - 46, 2, Cream);
        Line("a cozy farm in the mountains", H - 20, 1, Paper);
        sb.End();
        gd.SetRenderTarget(null);
        var big = new Color[W * H];
        rt.GetData(big);
        SaveBmp(big, W, H, path);
    }

    static float Smooth(float a, float b, float x)
    {
        x = Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    /// <summary>The strip in the top right of the other pages: 150x57, an orchard in blossom fading into the page.</summary>
    static void Header(string path)
    {
        const int W = 150, H = 57, Wide = 300, Tall = 150, Left = 96, Top = 40;
        var whole = Picture("Orchard in blossom", Wide, Tall);
        var art = new Color[W * H];
        var page = ColorX.Hex(Convert.ToUInt32(PageColour, 16));
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                // Fades into the page colour on the left.
                var c = Color.Lerp(whole[(y + Top) * Wide + x + Left], page, 1 - Smooth(0, W * 0.45f, x));
                c.A = 255;
                art[y * W + x] = c;
            }
        SaveBmp(art, W, H, path);
    }

    /// <summary>The app icon as a Windows .ico, holding 256, 64, 48, 32 and 16 pixel pictures.</summary>
    static void Ico(GraphicsDevice gd, string path)
    {
        var full = IconMaker.Render(gd);
        int src = (int)Math.Sqrt(full.Length);
        var pngs = new List<(int Size, byte[] Data)>();
        foreach (int size in new[] { 256, 64, 48, 32, 16 })
        {
            var small = Shrink(full, src, src, size, size, straightAlpha: true);
            using var tex = new Texture2D(gd, size, size);
            tex.SetData(small);
            using var ms = new MemoryStream();
            tex.SaveAsPng(ms, size, size);
            pngs.Add((size, ms.ToArray()));
        }
        using var bw = new BinaryWriter(File.Create(path));
        bw.Write((short)0);
        bw.Write((short)1);
        bw.Write((short)pngs.Count);
        int offset = 6 + 16 * pngs.Count;
        foreach (var (size, data) in pngs)
        {
            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((short)1);
            bw.Write((short)32);
            bw.Write(data.Length);
            bw.Write(offset);
            offset += data.Length;
        }
        foreach (var (_, data) in pngs) bw.Write(data);
    }

    // ───────────────────────── Helpers ─────────────────────────

    /// <summary>
    /// Scales a picture down by averaging the pixels under each new one. With straight alpha the colours
    /// are weighted by how solid each pixel is, so see-through edges don't go dark.
    /// </summary>
    static Color[] Shrink(Color[] src, int sw, int sh, int dw, int dh, bool straightAlpha = false)
    {
        var dst = new Color[dw * dh];
        for (int y = 0; y < dh; y++)
        {
            int y0 = y * sh / dh, y1 = Math.Max(y0 + 1, (y + 1) * sh / dh);
            for (int x = 0; x < dw; x++)
            {
                int x0 = x * sw / dw, x1 = Math.Max(x0 + 1, (x + 1) * sw / dw);
                float r = 0, g = 0, b = 0, a = 0;
                int n = 0;
                for (int yy = y0; yy < y1; yy++)
                    for (int xx = x0; xx < x1; xx++)
                    {
                        var c = src[yy * sw + xx];
                        float w = straightAlpha ? c.A / 255f : 1;
                        r += c.R * w; g += c.G * w; b += c.B * w; a += c.A;
                        n++;
                    }
                float div = straightAlpha ? Math.Max(a / 255f, 1e-4f) : n;
                dst[y * dw + x] = new Color((byte)Math.Clamp(r / div, 0, 255), (byte)Math.Clamp(g / div, 0, 255),
                    (byte)Math.Clamp(b / div, 0, 255), (byte)Math.Clamp(a / n, 0, 255));
            }
        }
        return dst;
    }

    static void SavePng(GraphicsDevice gd, Color[] px, int w, int h, string path)
    {
        using var tex = new Texture2D(gd, w, h);
        tex.SetData(px);
        using var fs = File.Create(path);
        tex.SaveAsPng(fs, w, h);
    }

    /// <summary>A plain 24-bit Windows bitmap, the kind the installer's pages take.</summary>
    static void SaveBmp(Color[] px, int w, int h, string path)
    {
        int row = (w * 3 + 3) & ~3;
        using var bw = new BinaryWriter(File.Create(path));
        bw.Write((byte)'B');
        bw.Write((byte)'M');
        bw.Write(54 + row * h);
        bw.Write(0);
        bw.Write(54);
        bw.Write(40);
        bw.Write(w);
        bw.Write(h);
        bw.Write((short)1);
        bw.Write((short)24);
        bw.Write(0);
        bw.Write(row * h);
        bw.Write(2835);
        bw.Write(2835);
        bw.Write(0);
        bw.Write(0);
        var line = new byte[row];
        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                var c = px[y * w + x];
                line[x * 3] = c.B;
                line[x * 3 + 1] = c.G;
                line[x * 3 + 2] = c.R;
            }
            bw.Write(line);
        }
    }
}
