using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Where a new world and its farmer are made: a snug cabin room in the evening. A curtained window
/// looks out on the mountains and the pines, an old book lies open on the desk in front of it, and
/// three candles burn beside the book, their flames swaying and their warm light flickering over the
/// pages and the planks.
/// </summary>
public static class CreatorRoom
{
    static int W => HighmeadowGame.ViewW;
    static int H => HighmeadowGame.ViewH;

    /// <summary>The open book, both pages and the cover round them.</summary>
    public static Rectangle Book => new((W - 404) / 2, H - 214, 404, 196);
    public static Rectangle LeftPage => new(Book.X + 10, Book.Y + 7, 186, Book.Height - 15);
    public static Rectangle RightPage => new(Book.X + 208, Book.Y + 7, 186, Book.Height - 15);

    /// <summary>The window's glass; its lower part is behind the book.</summary>
    static Rectangle Window => new(W / 2 - 150, 8, 300, Book.Y + 30);
    static int DeskTop => H - 30;

    /// <summary>The candles: where each stands on the desk, how tall and how wide.</summary>
    static (int X, int Height, int Width)[] Candles => new[]
    {
        (Book.X - 26, 64, 12),
        (Book.Right + 6, 52, 11),
        (Book.Right + 21, 34, 10),
    };

    /// <summary>How a flame is doing now: -1 low and leaning to one side, 1 tall and leaning to the other.</summary>
    static float Flick(float t, int i) =>
        0.45f * MathF.Sin(t * (7.3f + i * 1.7f) + i * 2.1f)
        + 0.35f * MathF.Sin(t * (13.1f + i * 2.9f) + i)
        + 0.2f * MathF.Sin(t * (29f + i * 4.3f) + i * 0.6f);

    /// <summary>The tip of a candle's wick.</summary>
    static Vector2 Wick(int i)
    {
        var c = Candles[i];
        return new Vector2(c.X + c.Width / 2f, DeskTop - c.Height - 6);
    }

    // ───────────────────────── The room ─────────────────────────

    /// <summary>The wall, window, curtains and desk. The valley outside is drawn first, by the backdrop.</summary>
    public static void DrawRoom(SpriteBatch sb, float t)
    {
        var win = Window;
        var hole = new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, win.Height + 8);
        // Log wall: wide planks with knots, darker toward the floor.
        for (int x = 0, n = 0; x < W; x += 16, n++)
        {
            var col = Hex(n % 3 == 0 ? 0x34221Au : n % 3 == 1 ? 0x2F1F17u : 0x2B1B14u);
            Around(sb, new Rectangle(x, 0, 16, H), col, hole);
            Around(sb, new Rectangle(x, 0, 1, H), Hex(0x1A0F0B), hole);
            Around(sb, new Rectangle(x + 1, 0, 1, H), Hex(0x3E2A1E), hole);
            for (int k = 0; k < 3; k++)
            {
                int ky = (n * 61 + k * 89) % Math.Max(1, H - 8);
                var knot = new Rectangle(x + 5 + (n * 5 + k * 3) % 6, ky, 3, 2);
                Around(sb, knot, Hex(0x1F140F), hole);
            }
        }
        sb.Draw(Gfx.FadeDown, new Rectangle(0, H / 2, W, H / 2), null, Color.Black * 0.35f, 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);

        // Pines just outside, close enough that their tops show over the book, swaying a little.
        var pines = new (int X, int Tall, uint Col)[]
        {
            (win.X + 14, 70, 0x2C5236), (win.X + 40, 52, 0x355E3C), (win.X + 64, 38, 0x3E6A44),
            (win.Right - 70, 44, 0x3E6A44), (win.Right - 44, 62, 0x355E3C), (win.Right - 16, 76, 0x2C5236),
        };
        for (int i = 0; i < pines.Length; i++) Pine(sb, pines[i].X, win.Bottom, pines[i].Tall, Hex(pines[i].Col), t, i);

        // The evening light of the valley on the wall round the window.
        sb.Draw(Gfx.Glow, new Rectangle(win.X - 70, win.Y - 30, win.Width + 140, win.Height + 80), Hex(0xFFE6C0) * 0.06f);

        // The window frame, its bars and a glint on the glass.
        sb.Fill(new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, 8), Hex(0x6A4C34));
        sb.Fill(new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, 1), Hex(0x8A6A4A));
        sb.Fill(new Rectangle(win.X - 8, win.Y, 8, win.Height), Hex(0x5A3E2A));
        sb.Fill(new Rectangle(win.Right, win.Y, 8, win.Height), Hex(0x4A3222));
        sb.Fill(new Rectangle(win.X, win.Y, win.Width, 3), Color.Black * 0.35f);
        int mid = win.X + win.Width / 2 - 2;
        sb.Fill(new Rectangle(mid, win.Y, 4, win.Height), Hex(0x6A4C34));
        sb.Fill(new Rectangle(mid, win.Y, 1, win.Height), Hex(0x8A6A4A));
        int bar = win.Y + 30;
        sb.Fill(new Rectangle(win.X, bar, win.Width, 4), Hex(0x6A4C34));
        sb.Fill(new Rectangle(win.X, bar, win.Width, 1), Hex(0x8A6A4A));
        for (int i = 0; i < 2; i++)
        {
            int gx = win.X + 18 + i * (win.Width / 2);
            for (int k = 0; k < 20; k++) sb.Fill(new Rectangle(gx + k, win.Y + 26 - k, 2, 1), Color.White * 0.07f);
        }

        // Curtains, gathered at the sides and stirring a little in the draught.
        Curtain(sb, win.X - 30, win.Y - 10, win.Height + 30, t, false);
        Curtain(sb, win.Right + 4, win.Y - 10, win.Height + 30, t, true);
        // The pole they hang from.
        sb.Fill(new Rectangle(win.X - 40, win.Y - 14, win.Width + 80, 4), Hex(0x6A4426));
        sb.Fill(new Rectangle(win.X - 40, win.Y - 14, win.Width + 80, 1), Hex(0x9A6E44));
        sb.Fill(new Rectangle(win.X - 44, win.Y - 15, 5, 6), Hex(0xC89A4A));
        sb.Fill(new Rectangle(win.Right + 39, win.Y - 15, 5, 6), Hex(0xC89A4A));

        // The desk: a thick top with the grain running along it.
        int top = DeskTop;
        sb.Fill(new Rectangle(0, top, W, H - top), Hex(0x5C3A22));
        sb.Fill(new Rectangle(0, top, W, 2), Hex(0x8A5A34));
        for (int y = top + 5, k = 0; y < H; y += 5, k++)
            sb.Fill(new Rectangle((k * 37) % 23, y, W, 1), Hex(0x4C2E1A) * 0.8f);
        sb.Fill(new Rectangle(0, top + 2, W, 3), Color.Black * 0.15f);
    }

    /// <summary>A pine in tiers, darker on its shaded side, its top swaying in the wind.</summary>
    static void Pine(SpriteBatch sb, int cx, int foot, int tall, Color col, float t, int i)
    {
        var shade = Color.Lerp(col, Color.Black, 0.25f);
        var lit = Color.Lerp(col, Hex(0xBFE0A0), 0.15f);
        sb.Fill(new Rectangle(cx - 1, foot - tall / 4, 3, tall / 4), Hex(0x4A3424));
        const int tiers = 4;
        for (int k = 0; k < tiers; k++)
        {
            int tierTop = foot - tall + k * tall / (tiers + 1);
            int tierH = tall / (tiers - 1);
            for (int y = 0; y < tierH; y++)
            {
                float u = y / (float)tierH;
                int half = (int)(1 + u * (4 + k * 3));
                float sway = MathF.Sin(t * 0.9f + i * 1.7f) * 1.5f * (1 - (tierTop + y - (foot - tall)) / (float)tall);
                int x0 = cx - half + (int)sway;
                sb.Fill(new Rectangle(x0, tierTop + y, half, 1), lit);
                sb.Fill(new Rectangle(x0 + half, tierTop + y, half + 1, 1), shade);
            }
        }
    }

    static void Curtain(SpriteBatch sb, int x, int y, int h, float t, bool right)
    {
        const int w = 26;
        for (int i = 0; i < w; i++)
        {
            // Folds: light and shade in stripes, with a check woven through.
            float fold = 0.5f + 0.5f * MathF.Sin(i * 0.9f + (right ? 1.3f : 0));
            var baseCol = Color.Lerp(Hex(0x6E2A24), Hex(0xA4463A), fold);
            float sway = MathF.Sin(t * 0.8f + i * 0.15f) * 1.2f * (i / (float)w);
            int gather = (int)(h * 0.55f);
            for (int yy = 0; yy < h; yy += 4)
            {
                // Pulled in toward the tie-back, then falling free below it.
                float pinch = yy < gather ? yy / (float)gather : 1 - (yy - gather) / (float)(h - gather) * 0.5f;
                int inset = (int)(pinch * 9 * (right ? 1 - i / (float)w : i / (float)w));
                int px = right ? x + i + inset : x + i - inset + 9;
                var col = ((yy / 8 + i / 6) % 2 == 0) ? baseCol : Color.Lerp(baseCol, Hex(0xE8C8A0), 0.18f);
                sb.Fill(new Rectangle(px + (int)sway, y + yy, 1, 4), col);
            }
        }
        // The tie-back.
        int ty = y + (int)(h * 0.55f);
        sb.Fill(new Rectangle(right ? x + 2 : x + 12, ty, 14, 3), Hex(0xD8A84A));
        sb.Fill(new Rectangle(right ? x + 2 : x + 12, ty, 14, 1), Hex(0xF2D27A));
    }

    static void Around(SpriteBatch sb, Rectangle r, Color c, Rectangle hole)
    {
        if (!r.Intersects(hole)) { sb.Fill(r, c); return; }
        if (r.Y < hole.Y) sb.Fill(new Rectangle(r.X, r.Y, r.Width, hole.Y - r.Y), c);
        if (r.Bottom > hole.Bottom) sb.Fill(new Rectangle(r.X, hole.Bottom, r.Width, r.Bottom - hole.Bottom), c);
        int y0 = Math.Max(r.Y, hole.Y), y1 = Math.Min(r.Bottom, hole.Bottom);
        if (r.X < hole.X) sb.Fill(new Rectangle(r.X, y0, Math.Min(r.Right, hole.X) - r.X, y1 - y0), c);
        if (r.Right > hole.Right) sb.Fill(new Rectangle(Math.Max(r.X, hole.Right), y0, r.Right - Math.Max(r.X, hole.Right), y1 - y0), c);
    }

    // ───────────────────────── The book ─────────────────────────

    /// <summary>The open book: a leather cover with gilt corners, the pages' edges, cream pages shaded toward the spine, and a ribbon.</summary>
    public static void DrawBook(SpriteBatch sb, float t)
    {
        var b = Book;
        // Its shadow on the desk.
        sb.Draw(Gfx.Glow, new Rectangle(b.X - 14, b.Bottom - 14, b.Width + 28, 30), Color.Black * 0.55f);
        // The cover.
        sb.Fill(b, Hex(0x5E2420));
        sb.Fill(new Rectangle(b.X, b.Y, b.Width, 1), Hex(0x8A3A30));
        sb.Fill(new Rectangle(b.X, b.Bottom - 2, b.Width, 2), Hex(0x3A1412));
        foreach (var (cx, cy) in new[] { (b.X, b.Y), (b.Right - 9, b.Y), (b.X, b.Bottom - 9), (b.Right - 9, b.Bottom - 9) })
        {
            sb.Fill(new Rectangle(cx, cy, 9, 9), Hex(0xB8893A));
            sb.Fill(new Rectangle(cx + 2, cy + 2, 5, 5), Hex(0xE2BA5E));
            sb.Fill(new Rectangle(cx + 4, cy + 4, 1, 1), Hex(0x7A5420));
        }
        // The pages' edges, stacked under each page.
        for (int k = 0; k < 3; k++)
        {
            var lp = LeftPage;
            var rp = RightPage;
            sb.Fill(new Rectangle(lp.X - 3 + k, lp.Y + 2 + k, lp.Width + 4, lp.Height), Hex(k % 2 == 0 ? 0xD8C8A4u : 0xC4B28C));
            sb.Fill(new Rectangle(rp.X - 1 - k, rp.Y + 2 + k, rp.Width + 4, rp.Height), Hex(k % 2 == 0 ? 0xD8C8A4u : 0xC4B28C));
        }
        Page(sb, LeftPage, toRight: true);
        Page(sb, RightPage, toRight: false);
        // The spine between them.
        int spine = b.X + b.Width / 2;
        sb.Fill(new Rectangle(spine - 1, LeftPage.Y, 2, LeftPage.Height), Hex(0x8C7A5C));
        // A red ribbon down the middle, its end lifting in the draught.
        float lift = MathF.Sin(t * 1.1f) * 1.5f;
        sb.Fill(new Rectangle(spine + 3, b.Y - 4, 4, b.Height + 2), Hex(0xA8322A));
        sb.Fill(new Rectangle(spine + 3, b.Y - 4, 1, b.Height + 2), Hex(0xD0584A));
        sb.Fill(new Rectangle(spine + 3 + (int)lift, b.Bottom - 2, 4, 9), Hex(0xA8322A));
        sb.Fill(new Rectangle(spine + 3 + (int)lift, b.Bottom + 7, 2, 2), Hex(0xA8322A));
        sb.Fill(new Rectangle(spine + 5 + (int)lift, b.Bottom + 7, 2, 1), Hex(0xA8322A));
    }

    static void Page(SpriteBatch sb, Rectangle p, bool toRight)
    {
        sb.Fill(p, Hex(0xF4E9CF));
        // Shade toward the spine, as the page curves down into it.
        for (int i = 0; i < 14; i++)
        {
            int x = toRight ? p.Right - 1 - i : p.X + i;
            sb.Fill(new Rectangle(x, p.Y, 1, p.Height), Hex(0x8C7450) * (0.32f * (1 - i / 14f) * (1 - i / 14f)));
        }
        // Age: a faint warm wash at the outer edge, and a few freckles of foxing.
        int ox = toRight ? p.X : p.Right - 10;
        sb.Fill(new Rectangle(ox, p.Y, 10, p.Height), Hex(0xE2CFA6) * 0.35f);
        for (int k = 0; k < 7; k++)
        {
            int fx = p.X + 12 + (k * 53 + (toRight ? 7 : 31)) % (p.Width - 24);
            int fy = p.Y + 10 + (k * 71 + (toRight ? 13 : 41)) % (p.Height - 20);
            sb.Fill(new Rectangle(fx, fy, 1, 1), Hex(0xC8AE80) * 0.6f);
        }
    }

    // ───────────────────────── The candles ─────────────────────────

    /// <summary>The candles themselves: brass dishes, wax with drips, wicks and swaying flames.</summary>
    public static void DrawCandles(SpriteBatch sb, float t)
    {
        var all = Candles;
        for (int i = 0; i < all.Length; i++)
        {
            var (x, h, w) = all[i];
            int top = DeskTop - h;
            // The brass dish.
            sb.Draw(Gfx.Glow, new Rectangle(x - 10, DeskTop - 3, w + 20, 10), Color.Black * 0.5f);
            sb.Fill(new Rectangle(x - 5, DeskTop - 4, w + 10, 4), Hex(0xA8783A));
            sb.Fill(new Rectangle(x - 5, DeskTop - 4, w + 10, 1), Hex(0xE8B85E));
            sb.Fill(new Rectangle(x - 3, DeskTop, w + 6, 2), Hex(0x6A4420));
            // The wax: lit on the side facing the book, with drips running down from the rim.
            sb.Fill(new Rectangle(x, top, w, h - 4), Hex(0xF2E4C2));
            sb.Fill(new Rectangle(x + w - 3, top, 3, h - 4), Hex(0xD6C29A));
            sb.Fill(new Rectangle(x + 1, top, 2, h - 4), Hex(0xFFF6E2));
            for (int d = 0; d < 3; d++)
            {
                int dx = x + 2 + (d * 4 + i) % Math.Max(1, w - 3);
                int dl = 4 + (d * 7 + i * 3) % 11;
                sb.Fill(new Rectangle(dx, top, 2, dl), Hex(0xFFF2D6));
                sb.Fill(new Rectangle(dx, top + dl, 2, 1), Hex(0xE8D6AE));
            }
            // A little pool of melted wax at the top, glowing from the flame above.
            sb.Fill(new Rectangle(x + 1, top, w - 2, 2), Hex(0xFFE2A0));
            var wick = Wick(i);
            sb.Fill(new Rectangle((int)wick.X, top - 4, 1, 4), Hex(0x2A1E18));
            Flame(sb, wick, t, i);
        }
    }

    static void Flame(SpriteBatch sb, Vector2 wick, float t, int i)
    {
        float f = Flick(t, i);
        float tall = 15 + f * 2.5f;
        float lean = MathF.Sin(t * 1.7f + i * 1.3f) * 1.2f + f * 0.8f;
        // A soft halo first, then the flame in layers: deep orange outside, gold, a white heart and a blue foot.
        sb.Draw(Gfx.Glow, new Rectangle((int)(wick.X - 12), (int)(wick.Y - tall - 6), 24, (int)tall + 16), Hex(0xFF9A40) * 0.45f);
        Teardrop(sb, wick, tall, 4.2f, lean, Hex(0xE8602A));
        Teardrop(sb, wick + new Vector2(0, -1), tall * 0.78f, 3.2f, lean * 0.8f, Hex(0xFFA83A));
        Teardrop(sb, wick + new Vector2(0, -2), tall * 0.55f, 2.2f, lean * 0.6f, Hex(0xFFE27A));
        Teardrop(sb, wick + new Vector2(0, -2), tall * 0.3f, 1.2f, lean * 0.4f, Hex(0xFFFFF0));
        sb.Fill(new Rectangle((int)wick.X - 1, (int)wick.Y - 2, 3, 2), Hex(0x6A8AE0) * 0.8f);
        // Now and then, when the flame dips, a wisp of smoke curls up from its tip.
        float wisp = (t * 0.7f + i * 0.37f) % 3f;
        if (wisp < 1.2f)
        {
            float k = wisp / 1.2f;
            var p = wick + new Vector2(lean + MathF.Sin(k * 9 + i) * 2.5f, -tall - 4 - k * 22);
            sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 2), Hex(0xB8B0A8) * (0.35f * (1 - k)));
        }
    }

    /// <summary>A flame shape: round at the bottom, drawing up to a tip that leans with the draught.</summary>
    static void Teardrop(SpriteBatch sb, Vector2 bottom, float tall, float width, float lean, Color c)
    {
        for (int y = 0; y < (int)tall; y++)
        {
            float k = y / tall;
            float half = width * (k < 0.25f ? MathF.Sqrt(k / 0.25f) : 1 - (k - 0.25f) / 0.75f * 0.95f);
            float cx = bottom.X + 0.5f + lean * k * k;
            int x0 = (int)MathF.Round(cx - half), x1 = (int)MathF.Round(cx + half);
            if (x1 <= x0) x1 = x0 + 1;
            sb.Fill(new Rectangle(x0, (int)(bottom.Y - y), x1 - x0, 1), c);
        }
    }

    /// <summary>
    /// The candles' light, drawn adding: a warm pool round each flame that breathes with it, reaching
    /// over the book and the wall. Call between a Begin with additive blending and its End.
    /// </summary>
    public static void DrawLight(SpriteBatch sb, float t)
    {
        for (int i = 0; i < Candles.Length; i++)
        {
            var wick = Wick(i);
            float f = Flick(t, i);
            float r = 120 + f * 8;
            sb.Draw(Gfx.Glow, new Rectangle((int)(wick.X - r), (int)(wick.Y - r * 0.8f), (int)(r * 2), (int)(r * 1.8f)), Hex(0xFF9A48) * (0.16f + 0.03f * f));
            float r2 = 40 + f * 4;
            sb.Draw(Gfx.Glow, new Rectangle((int)(wick.X - r2), (int)(wick.Y - r2), (int)(r2 * 2), (int)(r2 * 2)), Hex(0xFFC870) * (0.14f + 0.03f * f));
        }
    }
}
