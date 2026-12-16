using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The title screen's room, dim and warm: a tall bookshelf on the left whose big books are the menu, with
/// the game's logo standing on its top shelf; a wide window on the right looking out on the valley; and on
/// the sill, candles, a sleeping cat and a pot plant.
/// </summary>
public static class TitleRoom
{
    const int ShelfX = 8;
    static int W => HighmeadowGame.ViewW;
    static int H => HighmeadowGame.ViewH;
    static int ShelfRight => Math.Max(150, (int)(W * 0.36f));

    /// <summary>The window's glass, where the valley shows through.</summary>
    public static Rectangle Window => new(ShelfRight + 22, 12, W - ShelfRight - 22 - 16, H - 12 - 66);

    /// <summary>The top shelves, where things from the valley stand on show.</summary>
    public static Rectangle Logo(int books)
    {
        int colW = ShelfRight - ShelfX - 12;
        int size = Math.Max(60, Math.Min(colW, H - 24 - 8 - books * 24 - 14));
        return new Rectangle(ShelfX + 6 + (colW - size) / 2, 8, size, size);
    }

    static int RowH(int books) => Math.Min(30, (H - 24 - (Logo(books).Bottom + 10)) / Math.Max(1, books));

    /// <summary>Book i of the menu, lying on its own shelf.</summary>
    public static Rectangle Book(int i, int books)
    {
        int top = Logo(books).Bottom + 10, rh = RowH(books);
        return new Rectangle(ShelfX + 6, top + i * rh, (int)((ShelfRight - ShelfX - 12) * 0.88f), rh - 5);
    }

    static readonly uint[] BookCols = { 0x3F6B3A, 0x34507A, 0x7A3030, 0x6A4A2A, 0x5A3A6A };
    static readonly uint[] SpineCols = { 0x8A3A2A, 0x2E4E6A, 0x4A6A34, 0x9A7A3A, 0x5A2E4A, 0x3A3A44, 0x7A5A2A, 0x2E5A54 };

    /// <summary>The wall, the window and its sill, and the bookshelf with the menu's books (pull: how far each is drawn out).</summary>
    public static void Draw(SpriteBatch sb, float t, IReadOnlyList<string> labels, int sel, float[] pull, bool active, int sky = 0)
    {
        var f = Gfx.Font;
        var win = Window;
        if (sky == 1) Rain(sb, win, t);
        if (sky == 2) Frost(sb, win, t);
        // Plank wall all round the window.
        for (int x = 0, n = 0; x < W; x += 14, n++)
        {
            var col = Hex(n % 3 == 0 ? 0x2E1E16u : n % 3 == 1 ? 0x2A1A13u : 0x271811u);
            Wall(sb, new Rectangle(x, 0, 14, H), col, win);
            Wall(sb, new Rectangle(x, 0, 1, H), Hex(0x170E0A), win);
            for (int k = 0; k < 3; k++)
            {
                int ky = (int)((n * 53 + k * 97) % Math.Max(1, H - 6));
                Wall(sb, new Rectangle(x + 4 + (n * 7 + k * 3) % 7, ky, 2, 2), Hex(0x1C120D), win);
            }
        }
        // Daylight from the window on the wall around it.
        sb.Draw(Gfx.Glow, new Rectangle(win.X - 60, win.Y - 30, win.Width + 120, win.Height + 90), Hex(0xFFF0D0) * 0.07f);

        // The window: a deep frame, two bars, a glint on the glass.
        sb.Fill(new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, 8), Hex(0x6A4C34));
        sb.Fill(new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, 1), Hex(0x8A6A4A));
        sb.Fill(new Rectangle(win.X - 8, win.Y, 8, win.Height), Hex(0x5A3E2A));
        sb.Fill(new Rectangle(win.Right, win.Y, 8, win.Height), Hex(0x4A3222));
        sb.Fill(new Rectangle(win.X, win.Y, win.Width, 3), Color.Black * 0.35f);
        sb.Fill(new Rectangle(win.X, win.Y, 3, win.Height), Color.Black * 0.25f);
        int midX = win.X + win.Width / 2 - 2, midY = win.Y + (int)(win.Height * 0.42f);
        sb.Fill(new Rectangle(midX, win.Y, 4, win.Height), Hex(0x6A4C34));
        sb.Fill(new Rectangle(midX, win.Y, 1, win.Height), Hex(0x8A6A4A));
        sb.Fill(new Rectangle(win.X, midY, win.Width, 4), Hex(0x6A4C34));
        sb.Fill(new Rectangle(win.X, midY, win.Width, 1), Hex(0x8A6A4A));
        sb.Fill(new Rectangle(win.X, midY + 4, win.Width, 1), Hex(0x3A2618));
        for (int i = 0; i < 2; i++)
        {
            int gx = win.X + 20 + i * (win.Width / 2);
            for (int k = 0; k < 26; k++)
                sb.Fill(new Rectangle(gx + k, win.Y + 40 - k, 2, 1), Color.White * 0.07f);
        }

        // The sill, with what stands on it.
        int sill = win.Bottom;
        sb.Fill(new Rectangle(win.X - 14, sill, win.Width + 28, 7), Hex(0x7A5A3E));
        sb.Fill(new Rectangle(win.X - 14, sill, win.Width + 28, 1), Hex(0xA08060));
        sb.Fill(new Rectangle(win.X - 14, sill + 7, win.Width + 28, 2), Hex(0x3A2618));
        sb.Fill(new Rectangle(win.X - 10, sill + 9, win.Width + 20, 6), Color.Black * 0.25f);
        Candles(sb, win.X + 6, sill, t);
        Cat(sb, win.Right - 70, sill, t);
        Plant(sb, win.Right - 24, sill, t);

        // The bookshelf.
        int sx = ShelfX, sw = ShelfRight - ShelfX;
        sb.Fill(new Rectangle(sx - 3, 0, sw + 6, H), Hex(0x3A2418));
        sb.Fill(new Rectangle(sx - 3, 0, 2, H), Hex(0x5A3A22));
        sb.Fill(new Rectangle(sx + 2, 0, sw - 4, H), Hex(0x1A100B));
        sb.Fill(new Rectangle(sx + sw + 3, 0, 4, H), Color.Black * 0.35f);
        int books = labels.Count;
        var logo = Logo(books);
        Curios(sb, logo, sx, sw, t);
        Board(sb, logo.Bottom + 3, sx, sw);
        for (int i = 0; i < books; i++)
        {
            var r = Book(i, books);
            Spines(sb, r.Right + 10, sx + sw - 4, r.Bottom, r.Height + 2, i * 7 + 3);
            DrawBook(sb, r, labels[i], BookCols[i % BookCols.Length], i == sel && active, pull[i], t);
            Board(sb, r.Bottom + 1, sx, sw);
        }
        // Below the last shelf, a last row of spines down to the floor.
        int last = Book(books - 1, books).Bottom + 5;
        if (H - last > 10) Spines(sb, sx + 4, sx + sw - 4, H - 2, Math.Min(22, H - last - 4), 99);

        // A little darkness in the far corners, and candle warmth.
        sb.Draw(Gfx.FadeDown, new Rectangle(0, H - 40, W, 40), null, Color.Black * 0.35f, 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);
    }

    /// <summary>Rain on the glass: a grey wash, beads of water that gather and now and then run down, leaving a trail.</summary>
    static void Rain(SpriteBatch sb, Rectangle win, float t)
    {
        sb.Fill(win, new Color(40, 50, 70) * 0.22f);
        var bead = new Color(215, 230, 245); var dark = new Color(60, 75, 95);
        // Beads that come and go, each living a few seconds where it landed.
        for (int i = 0; i < 110; i++)
        {
            float life = 4 + Hash(i, 3) * 5, age = (t + Hash(i, 7) * life) % life;
            int gen = (int)((t + Hash(i, 7) * life) / life);
            int x = win.X + 2 + (int)(Hash(i, gen * 13 + 1) * (win.Width - 4));
            int y = win.Y + 2 + (int)(Hash(i, gen * 13 + 2) * (win.Height - 6));
            float a = Math.Min(1, age * 3) * Math.Min(1, (life - age) * 2);
            int big = Hash(i, 11) > 0.7f ? 2 : 1;
            sb.Fill(new Rectangle(x, y, big, big), bead * (0.7f * a));
            sb.Fill(new Rectangle(x, y + big, big, 1), dark * (0.35f * a));
        }
        // Drops running down, quick then slow, each dragging a thin wet trail.
        for (int i = 0; i < 14; i++)
        {
            float speed = 18 + Hash(i, 21) * 30, span = win.Height + 40;
            float run = (t * speed + Hash(i, 22) * span) % span;
            int x = win.X + 4 + (int)(Hash(i, (int)((t * speed + Hash(i, 22) * span) / span) + 23) * (win.Width - 8));
            int y = win.Y - 10 + (int)run;
            int trail = 10 + (int)(Hash(i, 24) * 14);
            for (int k = 0; k < trail; k++)
            {
                int ty = y - k;
                if (ty < win.Y || ty >= win.Bottom) continue;
                int wob = (int)(MathF.Sin((ty + i * 7) * 0.3f) * 0.6f);
                sb.Fill(new Rectangle(x + wob, ty, 1, 1), bead * (0.28f * (1 - k / (float)trail)));
            }
            if (y >= win.Y && y < win.Bottom - 2)
            {
                sb.Fill(new Rectangle(x, y, 2, 2), bead * 0.8f);
                sb.Fill(new Rectangle(x, y + 2, 2, 1), dark * 0.5f);
            }
        }
    }

    static Texture2D? _frost;
    static Point _frostSize;

    /// <summary>Frost on the glass when it snows: feathery white creeping in from the edges of each pane, a cold mist over the rest.</summary>
    static void Frost(SpriteBatch sb, Rectangle win, float t)
    {
        if (_frost == null || _frostSize != win.Size)
        {
            _frost?.Dispose();
            _frostSize = win.Size;
            int w = win.Width, h = win.Height, midX = w / 2 - 2, midY = (int)(h * 0.42f);
            var data = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Distance to the nearest edge of this pane (the bars split the glass in four).
                    int left = x < midX ? x : x - (midX + 4), right = x < midX ? midX - x : w - x;
                    int top = y < midY ? y : y - (midY + 4), bottom = y < midY ? midY - y : h - y;
                    float d = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
                    if (d < 0) continue;
                    // Corners and the bottom gather the most; the edge wanders in feathery fronds.
                    float reach = 10 + 14 * Hash(x / 3, y / 3) * Hash(x / 7 + 40, y / 7) + (bottom < top ? 8 : 0)
                                + (Math.Min(left, right) < 14 && Math.Min(top, bottom) < 14 ? 10 : 0);
                    float k = Math.Clamp(1 - d / reach, 0, 1);
                    float sparkle = Hash(x, y) > 0.93f ? 0.25f : 0;
                    float a = Math.Clamp(k * k * (0.55f + 0.4f * Hash(x / 2, y / 2)) + sparkle * k, 0, 0.85f);
                    data[y * w + x] = new Color(230, 240, 255) * a;
                }
            _frost = new Texture2D(sb.GraphicsDevice, w, h);
            _frost.SetData(data);
        }
        sb.Fill(win, new Color(220, 230, 245) * 0.1f);
        sb.Draw(_frost, win, Color.White * (0.92f + 0.08f * MathF.Sin(t * 0.7f)));
        // A little snow banked against the bottom of each pane outside.
        int mid = win.Y + (int)(win.Height * 0.42f);
        sb.Fill(new Rectangle(win.X, mid - 3, win.Width, 3), new Color(240, 245, 255) * 0.9f);
        sb.Fill(new Rectangle(win.X, win.Bottom - 4, win.Width, 4), new Color(240, 245, 255) * 0.95f);
    }

    static float Hash(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    /// <summary>Fills the part of r that isn't the window.</summary>
    static void Wall(SpriteBatch sb, Rectangle r, Color c, Rectangle win)
    {
        var hole = new Rectangle(win.X - 8, win.Y - 8, win.Width + 16, win.Height + 8);
        if (!r.Intersects(hole)) { sb.Fill(r, c); return; }
        if (r.Y < hole.Y) sb.Fill(new Rectangle(r.X, r.Y, r.Width, hole.Y - r.Y), c);
        if (r.Bottom > hole.Bottom) sb.Fill(new Rectangle(r.X, hole.Bottom, r.Width, r.Bottom - hole.Bottom), c);
        if (r.X < hole.X) sb.Fill(new Rectangle(r.X, Math.Max(r.Y, hole.Y), Math.Min(r.Right, hole.X) - r.X, Math.Min(r.Bottom, hole.Bottom) - Math.Max(r.Y, hole.Y)), c);
        if (r.Right > hole.Right) sb.Fill(new Rectangle(Math.Max(r.X, hole.Right), Math.Max(r.Y, hole.Y), r.Right - Math.Max(r.X, hole.Right), Math.Min(r.Bottom, hole.Bottom) - Math.Max(r.Y, hole.Y)), c);
    }

    /// <summary>
    /// Two shelves of keepsakes from the valley above the menu: an axe, a pickaxe and a spark wand that glints now
    /// and then, a pot of honey; below, a little cow that shifts about, a loaf, a pumpkin pie and a honey cake.
    /// </summary>
    static void Curios(SpriteBatch sb, Rectangle area, int sx, int sw, float t)
    {
        int mid = area.Y + area.Height / 2;
        Board(sb, mid, sx, sw);
        var cowSize = Sprites.AnimalSize[2][0];
        int frame = (int)(t / 1.3f) % 2;
        var top = new List<(Sprite Tex, Rectangle? Src, float Tilt)>
        {
            (Sprites.Icon("iron_axe"), null, -0.12f),
            (Sprites.Icon("spark_wand"), null, 0.1f),
            (Sprites.Icon("iron_pickaxe"), null, 0.08f),
            (Sprites.Icon("honey"), null, 0),
        };
        var low = new List<(Sprite Tex, Rectangle? Src, float Tilt)>
        {
            (Sprites.Animal[2][0], new Rectangle(frame * cowSize.X, 0, cowSize.X, cowSize.Y), 0),
            (Sprites.Icon("bread"), null, 0),
            (Sprites.Icon("pumpkin_pie"), null, 0),
            (Sprites.Icon("honey_cake"), null, 0),
        };
        static int Wide(List<(Sprite Tex, Rectangle? Src, float Tilt)> l) => l.Sum(th => th.Src?.Width ?? th.Tex.Width);
        // One whole-pixel scale for both shelves: as big as the shelf height allows, as long as every row fits across.
        int want = Math.Clamp((area.Height / 2 - 8) / 18, 1, 4);
        int Fit(List<(Sprite Tex, Rectangle? Src, float Tilt)> l) => Math.Max(1, (area.Width - 6 * (l.Count + 1)) / Math.Max(1, Wide(l)));
        while (Fit(low) < Math.Min(want, 2) && low.Count > 3) low.RemoveAt(low.Count - 1);
        while (Fit(top) < Math.Min(want, 2) && top.Count > 3) top.RemoveAt(top.Count - 1);
        int scale = Math.Min(want, Math.Min(Fit(top), Fit(low)));

        List<Rectangle> Row(int bottom, List<(Sprite Tex, Rectangle? Src, float Tilt)> things)
        {
            var spots = new List<Rectangle>();
            int gap = Math.Max(2, (area.Width - Wide(things) * scale) / (things.Count + 1));
            int x = area.X + gap;
            foreach (var (tex, src, tilt) in things)
            {
                int w = (src?.Width ?? tex.Width) * scale, h = (src?.Height ?? tex.Height) * scale;
                sb.Draw(Gfx.Glow, new Rectangle(x - 2, bottom - 3, w + 4, 5), Color.Black * 0.45f); // its shadow on the board
                if (tilt == 0) sb.Draw(tex, new Rectangle(x, bottom - h, w, h), src, Color.White);
                else sb.Draw(tex, new Vector2(x + w / 2f, bottom), src, Color.White, tilt,
                    new Vector2((src?.Width ?? tex.Width) / 2f, src?.Height ?? tex.Height), scale, SpriteEffects.None, 0);
                spots.Add(new Rectangle(x, bottom - h, w, h));
                x += w + gap;
            }
            return spots;
        }
        var upper = Row(mid, top);
        Row(area.Bottom, low);
        // The wand's tip catches the light every few seconds.
        float glint = (t * 0.4f) % 1f;
        if (glint < 0.12f && upper.Count > 1)
        {
            var wand = upper[1];
            float k = 1 - MathF.Abs(glint - 0.06f) / 0.06f;
            var tip = new Vector2(wand.X + wand.Width * 0.75f, wand.Y + wand.Height * 0.2f);
            int r = 5 * scale;
            sb.Draw(Gfx.Glow, new Rectangle((int)tip.X - r, (int)tip.Y - r, r * 2, r * 2), new Color(255, 240, 180) * (0.7f * k));
        }
    }

    static void Board(SpriteBatch sb, int y, int sx, int sw)
    {
        sb.Fill(new Rectangle(sx - 1, y, sw + 2, 4), Hex(0x5A3A22));
        sb.Fill(new Rectangle(sx - 1, y, sw + 2, 1), Hex(0x7A5232));
        sb.Fill(new Rectangle(sx - 1, y + 4, sw + 2, 2), Color.Black * 0.4f);
    }

    /// <summary>Books standing upright between x0 and x1, their feet on the shelf at bottom.</summary>
    static void Spines(SpriteBatch sb, int x0, int x1, int bottom, int tall, int seed)
    {
        int x = x0, n = seed;
        while (x < x1 - 3)
        {
            int bw = Math.Min(x1 - x, 4 + (n * 5) % 4);
            int bh = Math.Max(6, tall - (n * 3) % 6);
            var c = Hex(SpineCols[n % SpineCols.Length]);
            if ((n * 7) % 9 == 4 && x + bh < x1)
            {
                // One lying on its side.
                sb.Fill(new Rectangle(x, bottom - bw, bh, bw), c);
                sb.Fill(new Rectangle(x, bottom - bw, bh, 1), c * 1.3f);
                x += bh + 1;
            }
            else
            {
                sb.Fill(new Rectangle(x, bottom - bh, bw, bh), c);
                sb.Fill(new Rectangle(x + bw - 1, bottom - bh, 1, bh), Color.Black * 0.35f);
                sb.Fill(new Rectangle(x, bottom - bh + 3, bw - 1, 1), Hex(0xC8A050) * 0.8f);
                sb.Fill(new Rectangle(x, bottom - 5, bw - 1, 1), Hex(0xC8A050) * 0.6f);
                x += bw + ((n * 11) % 5 == 0 ? 2 : 0);
            }
            n++;
        }
    }

    /// <summary>A big book lying on its shelf, its title on the spine; picked, it slides out and its title glows.</summary>
    static void DrawBook(SpriteBatch sb, Rectangle r, string label, uint hex, bool picked, float pull, float t)
    {
        var f = Gfx.Font;
        int dx = (int)MathF.Round(pull * 7), dy = -(int)MathF.Round(pull * 1);
        r.Offset(dx, dy);
        var c = Hex(hex) * (1 + pull * 0.25f);
        c.A = 255;
        sb.Fill(new Rectangle(r.X + 2, r.Bottom, r.Width, 2), Color.Black * 0.45f);
        sb.Fill(r, c);
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, 2), Color.Lerp(c, Color.White, 0.22f));
        sb.Fill(new Rectangle(r.X, r.Bottom - 2, r.Width, 2), Color.Lerp(c, Color.Black, 0.35f));
        sb.Fill(new Rectangle(r.Right - 4, r.Y + 2, 3, r.Height - 4), Hex(0xE8DCC0));
        sb.Fill(new Rectangle(r.Right - 4, r.Y + 3, 3, 1), Hex(0xB8A888));
        sb.Fill(new Rectangle(r.Right - 4, r.Bottom - 4, 3, 1), Hex(0xB8A888));
        foreach (int bx in new[] { r.X + 5, r.Right - 11 })
        {
            sb.Fill(new Rectangle(bx, r.Y, 2, r.Height), Hex(0xC8A050));
            sb.Fill(new Rectangle(bx, r.Y, 1, r.Height), Hex(0xF0D890));
        }
        int scale = f.Measure(label) * 2 <= r.Width - 18 ? 2 : 1;
        int tw = f.Measure(label) * scale, th = 7 * scale;
        var at = new Vector2(r.X + 8 + (r.Width - 20 - tw) / 2, r.Y + (r.Height - th) / 2 + (scale == 2 ? 0 : 1));
        if (picked) sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 10, (int)at.Y - 8, tw + 20, th + 16), Hex(0xFFD870) * (0.35f + 0.1f * MathF.Sin(t * 4)));
        f.Draw(sb, label, at + new Vector2(1, 1), Color.Black * 0.5f, scale);
        f.Draw(sb, label, at, picked ? Hex(0xFFE08A) : Hex(0xF2E4C4), scale);
    }

    /// <summary>Three candles of different heights, their flames flickering, their light on the wall.</summary>
    static void Candles(SpriteBatch sb, int x, int sill, float t)
    {
        int[] tall = { 20, 13, 8 };
        for (int i = 0; i < 3; i++)
        {
            int cx = x + i * 9, top = sill - tall[i];
            float flick = MathF.Sin(t * (9 + i * 2.3f) + i) * 0.5f + MathF.Sin(t * (23 + i * 5) + i * 2) * 0.5f;
            sb.Draw(Gfx.Glow, new Rectangle(cx - 22, top - 26, 49, 46), Hex(0xFFB050) * (0.22f + 0.05f * flick));
            sb.Fill(new Rectangle(cx, top, 5, tall[i]), Hex(0xF2E6C8));
            sb.Fill(new Rectangle(cx + 3, top, 2, tall[i]), Hex(0xD8C8A4));
            sb.Fill(new Rectangle(cx + 1, top, 1, 3 + i), Hex(0xFFF8E8));
            sb.Fill(new Rectangle(cx + 2, top - 2, 1, 2), Hex(0x2A2020));
            int fx = cx + 2 + (flick > 0.6f ? 1 : flick < -0.6f ? -1 : 0);
            int fh = 4 + (flick > 0 ? 1 : 0);
            sb.Fill(new Rectangle(fx - 1, top - 2 - fh, 3, fh), Hex(0xFF9A30));
            sb.Fill(new Rectangle(fx, top - 3 - fh, 1, fh), Hex(0xFFE070));
            sb.Fill(new Rectangle(fx, top - 2 - fh / 2, 1, 2), Hex(0xFFFFF0));
        }
    }

    /// <summary>A grey tabby asleep in a loaf on the sill, breathing slowly, its tail tip lifting now and then.</summary>
    static void Cat(SpriteBatch sb, int x, int sill, float t)
    {
        var fur = Hex(0x7E7C86); var dark = Hex(0x4E4C56); var light = Hex(0xA4A2AC); var pink = Hex(0xE0A0A0);
        int b = MathF.Sin(t * 1.6f) > 0.2f ? 1 : 0;
        // The body: a loaf, rounded at the ends, rising as it breathes.
        string[] body =
        {
            "....oooooooooooooo....",
            "..oooooooooooooooooo..",
            ".oooooooooooooooooooo.",
            "oooooooooooooooooooooo",
            "oooooooooooooooooooooo",
            "oooooooooooooooooooooo",
            "oooooooooooooooooooooo",
            "oooooooooooooooooooooo",
            ".oooooooooooooooooooo.",
        };
        int top = sill - body.Length - b;
        sb.Fill(new Rectangle(x + 1, sill - 1, 34, 1), Color.Black * 0.35f);
        for (int r = 0; r < body.Length; r++)
            for (int c = 0; c < body[r].Length; c++)
                if (body[r][c] == 'o') sb.Fill(new Rectangle(x + c, top + r + (r >= 4 ? b : 0), 1, 1), r == 0 ? light : fur);
        if (b == 1) sb.Fill(new Rectangle(x, top + 4, 22, 1), fur);
        for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(x + 5 + i * 4, top + 1, 2, 4), dark);
        // The tail curled round the front, its tip lifting now and then.
        sb.Fill(new Rectangle(x + 2, sill - 2, 20, 2), dark);
        bool flick = (t % 6f) > 5.3f;
        sb.Fill(new Rectangle(x, sill - (flick ? 5 : 3), 3, flick ? 3 : 2), dark);
        // The head on the right, tucked down: ears up, eyes shut, a pale muzzle.
        string[] head =
        {
            "o.......o.",
            "oo.....oo.",
            "ooooooooo.",
            "ooooooooooo",
            "ooooooooooo",
            "ooooooooooo",
            "ooooooooooo",
            ".ooooooooo.",
        };
        int hx = x + 18, hy = sill - head.Length - 3 - b;
        for (int r = 0; r < head.Length; r++)
            for (int c = 0; c < head[r].Length; c++)
                if (head[r][c] == 'o') sb.Fill(new Rectangle(hx + c, hy + r, 1, 1), r == 2 ? light : fur);
        sb.Fill(new Rectangle(hx + 1, hy + 1, 1, 1), pink); sb.Fill(new Rectangle(hx + 7, hy + 1, 1, 1), pink);
        sb.Fill(new Rectangle(hx + 2, hy + 4, 2, 1), Hex(0x2A2830)); sb.Fill(new Rectangle(hx + 7, hy + 4, 2, 1), Hex(0x2A2830));
        sb.Fill(new Rectangle(hx + 4, hy + 5, 3, 2), Hex(0xD8D6DC));
        sb.Fill(new Rectangle(hx + 5, hy + 5, 1, 1), pink);
        sb.Fill(new Rectangle(hx + 4, hy, 3, 1), dark);
        if ((t % 7f) < 3.5f)
        {
            float zt = (t % 7f) / 3.5f;
            Gfx.Font.Draw(sb, "z", new Vector2(hx + 12 + zt * 5, hy - 6 - zt * 10), Hex(0xE8DCC0) * (1 - zt));
        }
    }

    static void Plant(SpriteBatch sb, int x, int sill, float t)
    {
        sb.Fill(new Rectangle(x, sill - 9, 12, 9), Hex(0xB8643A));
        sb.Fill(new Rectangle(x - 1, sill - 10, 14, 3), Hex(0xC8744A));
        sb.Fill(new Rectangle(x + 8, sill - 9, 4, 9), Hex(0x8A4A2A));
        float sway = MathF.Sin(t * 0.9f);
        var leaf = Hex(0x4E8A34); var lit = Hex(0x7CB84C);
        int[] lx = { -5, -2, 2, 6, 9, 4 }, ly = { 14, 20, 24, 19, 13, 28 };
        for (int i = 0; i < lx.Length; i++)
        {
            int tx = x + 6 + lx[i] + (int)MathF.Round(sway * (ly[i] / 14f)), ty = sill - 10 - ly[i];
            sb.Fill(new Rectangle(Math.Min(tx, x + 6), ty + 2, 1, sill - 10 - ty - 2), Hex(0x3A6A2A));
            sb.Fill(new Rectangle(tx - 2, ty, 5, 3), leaf);
            sb.Fill(new Rectangle(tx - 1, ty, 3, 1), lit);
        }
    }

    static Texture2D? _logo;

    /// <summary>The logo, with smaller copies of itself so it stays smooth drawn small.</summary>
    public static Texture2D LogoTexture(GraphicsDevice gd)
    {
        if (_logo != null) return _logo;
        using var stream = typeof(TitleRoom).Assembly.GetManifestResourceStream("Highmeadow.logo.png")!;
        using var src = Texture2D.FromStream(gd, stream);
        int w = src.Width, h = src.Height;
        var data = new Color[w * h];
        src.GetData(data);
        var tex = new Texture2D(gd, w, h, true, SurfaceFormat.Color);
        tex.SetData(0, null, data, 0, data.Length);
        for (int level = 1; w > 1 && h > 1 && level < tex.LevelCount; level++)
        {
            int nw = w / 2, nh = h / 2;
            var next = new Color[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {
                    var a = data[2 * y * w + 2 * x].ToVector4() + data[2 * y * w + 2 * x + 1].ToVector4()
                          + data[(2 * y + 1) * w + 2 * x].ToVector4() + data[(2 * y + 1) * w + 2 * x + 1].ToVector4();
                    next[y * nw + x] = new Color(a / 4);
                }
            tex.SetData(level, null, next, 0, next.Length);
            data = next; w = nw; h = nh;
        }
        return _logo = tex;
    }
}
