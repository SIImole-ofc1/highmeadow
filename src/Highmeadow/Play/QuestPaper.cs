using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// What a quest looks like on paper: what it asks for with boxes to tick, what it pays in little pictures, and the
/// note somebody holds out while they're asking. The Quests page, the talk and the card with the pay all use it.
/// </summary>
public static class QuestPaper
{
    public const int Row = 10;
    static PixelFont F => Gfx.Font;
    static readonly Color Ink = Hex(0x3A2A1E), Faint = Hex(0x8C7458), Red = Hex(0xA8342A), Green = Hex(0x3F8236);

    /// <summary>The picture of something given: clothes have their own.</summary>
    public static Sprite Picture(string item) => item == "#seeds" ? Sprites.Icon("radish_seeds") : ClothingDb.Get(item) != null ? Sprites.ClothingIcon(item) : Sprites.Icon(item);

    public static string NameOf(string item) => item == "#seeds" ? "Seeds" : ClothingDb.Get(item)?.Name ?? ItemDb.Get(item).Name;

    public static string Does(string item) => ClothingDb.Get(item)?.Description ?? (item == "#seeds" ? "Good ones, for this season." : ItemDb.Get(item).Description);

    /// <summary>How far a goal has come, in numbers; nothing for what's either done or not.</summary>
    public static string Count(Goal g, int have) =>
        g.Kind == GoalKind.See || g.Count == 1 ? "" : $"{have:N0}/{g.Count:N0}{(g.Key is "gold" or "earned" ? "g" : "")}";

    /// <summary>A box to tick, seven pixels wide.</summary>
    public static void Box(SpriteBatch sb, int x, int y, bool done, float a = 1)
    {
        sb.Fill(new Rectangle(x, y, 7, 7), Hex(0x6A4A2E) * a);
        sb.Fill(new Rectangle(x + 1, y + 1, 5, 5), Hex(0xFFF9E8) * a);
        if (done) Tick(sb, x, y, Green, a);
    }

    /// <summary>A quick tick with the pen, over its box.</summary>
    public static void Tick(SpriteBatch sb, int x, int y, Color ink, float a = 1)
    {
        ReadOnlySpan<(int X, int Y)> dots = stackalloc (int, int)[] { (1, 3), (2, 4), (3, 5), (4, 3), (5, 1), (6, -1), (7, -2) };
        foreach (var (dx, dy) in dots) sb.Fill(new Rectangle(x + dx, y + dy, 1, 2), ink * a);
    }

    /// <summary>
    /// What it asks for, one under the other: a box, the words, and how far it's come. Gives the height (and draws
    /// nothing without a <paramref name="sb"/>).
    /// </summary>
    public static int Goals(SpriteBatch? sb, GameState s, Quest q, QuestRun run, int x, int y, int w, float a = 1)
    {
        // (A long list is written a little closer.)
        int top = y, gap = q.Goals.Length > 4 ? 1 : 2;
        for (int i = 0; i < q.Goals.Length; i++)
        {
            var g = q.Goals[i];
            int have = Quests.Have(s, run, q, i);
            bool done = have >= g.Count;
            // (What hangs on the things above it isn't told before they're done.)
            bool shut = !done && !Quests.Open(s, run, q, i);
            string count = shut ? "" : Count(g, have);
            int cw = count.Length == 0 ? 0 : F.Measure(count) + 6;
            var rows = F.Wrap(shut ? "And then...?" : g.Text, w - 12 - cw);
            if (sb != null)
            {
                Box(sb, x, y, done, a);
                for (int k = 0; k < rows.Count; k++) F.Draw(sb, rows[k], new Vector2(x + 12, y + k * Row), (done || shut ? Faint : Ink) * a);
                if (cw > 0) F.Draw(sb, count, new Vector2(x + w - cw + 6, y), (done ? Green : Red) * a);
            }
            y += rows.Count * Row + gap;
        }
        return y - top - gap;
    }

    /// <summary>What it pays, in a row: gold, experience, friendship (a heart, or a clover leaf), and what comes along with it. Gives how wide that is.</summary>
    public static int Pay(SpriteBatch? sb, QuestPay pay, bool love, int x, int y, float a = 1)
    {
        int from = x;
        void Word(string text, Color ink)
        {
            if (sb != null) F.Draw(sb, text, new Vector2(x, y + 5), ink * a);
            x += F.Measure(text);
        }
        if (sb != null) sb.Draw(Sprites.Coin, new Vector2(x, y + 4), Color.White * a);
        x += Sprites.Coin.Width + 3;
        Word($"{pay.Gold:N0}", Ink);
        x += 8;
        if (sb != null) sb.Draw(Sprites.NewStar, new Vector2(x, y + 3), Color.White * a);
        x += 11;
        Word($"{pay.Xp}", Ink);
        x += 8;
        if (sb != null) HeartToast.DrawMark(sb, love, x + 4.5f, y + 8, 1, a);
        x += 10;
        if (pay.Gift is { } gift)
        {
            x += 6;
            if (sb != null) sb.Draw(Picture(gift.Item), new Vector2(x, y), Color.White * a);
            x += 17;
            if (gift.Count > 1) Word($"×{gift.Count}", Ink);
        }
        return x - from;
    }

    /// <summary>What's special about the pay of a big one, or null.</summary>
    public static (Sprite? Picture, string Words)? Special(QuestPay pay) =>
        pay.Treasure is { } t ? (Picture(t), NameOf(t))
        : pay.Level ? (null, "A whole level")
        : pay.Point ? (null, "A skill point")
        : null;

    /// <summary>What there's to see of a big one's pay besides the gold: its picture and its name, with a glint on it.</summary>
    public static void DrawSpecial(SpriteBatch sb, (Sprite? Picture, string Words) what, int x, int y, float time, float a = 1)
    {
        sb.Draw(Gfx.Glow, new Rectangle(x - 5, y - 5, 26, 26), Hex(0xF2C14E) * (0.5f * a));
        if (what.Picture is { } pic) sb.Draw(pic, new Vector2(x, y), Color.White * a);
        else sb.Draw(Sprites.NewStar, new Vector2(x + 3, y + 3 - (MathF.Sin(time * 3) > 0.6f ? 1 : 0)), Color.White * a);
        F.Draw(sb, what.Words, new Vector2(x + 20, y + 5), Red * a);
    }

    /// <summary>A sheet of their paper: a bit uneven at the edges, with a shadow under it.</summary>
    public static void Sheet(SpriteBatch sb, Rectangle r, float a = 1, bool folded = true)
    {
        sb.Fill(new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), Color.Black * (0.26f * a));
        Color edge = Hex(0x7A5A38) * a, paper = Hex(0xF8EDD0) * a;
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), edge);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), edge);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), paper);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Hex(0xFFFBEE) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), Hex(0xDCC698) * a);
        sb.Fill(new Rectangle(r.Right - 2, r.Y + 2, 1, r.Height - 4), Hex(0xE6D4AA) * a);
        // Where it was folded, and a few fibres in it.
        for (int k = 1; k < 3; k++)
        {
            int fy = r.Y + r.Height * k / 3;
            if (r.Height < 120 || !folded) break;
            sb.Fill(new Rectangle(r.X + 2, fy, r.Width - 4, 1), Hex(0xE4D2A6) * a);
            sb.Fill(new Rectangle(r.X + 2, fy + 1, r.Width - 4, 1), Hex(0xFFF8E4) * a);
        }
        for (int i = 0; i < r.Width * r.Height / 900; i++)
        {
            int px = r.X + 4 + (i * 53 + 17) % Math.Max(1, r.Width - 10), py = r.Y + 4 + (i * 37 + 11) % Math.Max(1, r.Height - 8);
            sb.Fill(new Rectangle(px, py, 2 + i % 3, 1), Hex(0xE9DAB2) * a);
        }
        // Bitten a little here and there.
        for (int i = 0; i < r.Height; i += 5)
            if ((i * 7 + 3) % 4 == 0) sb.Fill(new Rectangle(i % 2 == 0 ? r.X : r.Right - 1, r.Y + i, 1, 2), edge);
    }

    /// <summary>A quest's name, written by hand: as big as it fits, on two lines if it must. Gives the height.</summary>
    public static int Title(SpriteBatch? sb, string title, int x, int y, int w, float a = 1, int most = 15)
    {
        if (!Lettering.Knows(title))
        {
            var rows = F.Wrap(title, w);
            for (int i = 0; sb != null && i < rows.Count; i++) F.Draw(sb, rows[i], new Vector2(x, y + 2 + i * Row), Ink * a);
            return rows.Count * Row + 3;
        }
        int px = Lettering.Fit(title, w, most, 11);
        if (Lettering.Measure(title, px) <= w)
        {
            if (sb != null) Lettering.Draw(sb, title, new Vector2(x, y + px - 1), px, Lettering.Brown, a);
            return px + px / 4 + 5;
        }
        // In two, at the gap nearest to the middle.
        int cut = Enumerable.Range(1, title.Length - 2).Where(i => title[i] == ' ').OrderBy(i => Math.Abs(i - title.Length / 2)).DefaultIfEmpty(title.Length / 2).First();
        string one = title[..cut], two = title[cut..].TrimStart();
        px = Math.Min(Lettering.Fit(one, w, most, 9), Lettering.Fit(two, w, most, 9));
        if (sb != null)
        {
            Lettering.Draw(sb, one, new Vector2(x, y + px - 1), px, Lettering.Brown, a);
            Lettering.Draw(sb, two, new Vector2(x, y + 2 * px + 3), px, Lettering.Brown, a);
        }
        return 2 * px + px / 4 + 9;
    }

    /// <summary>How big its title may be written on the note: a long one leaves less room.</summary>
    static int Big(Quest q) => q.Goals.Length > 3 ? 11 : 15;

    /// <summary>The room between the list and the line under it.</summary>
    static int Under(Quest q) => q.Goals.Length > 4 ? 3 : 5;

    /// <summary>How high such a note is.</summary>
    public static int NoteHeight(GameState s, Quest q, QuestRun run, int width) =>
        11 + Title(null, q.Title, 0, 0, width - 20, most: Big(q)) + Goals(null, s, q, run, 0, 0, width - 20) + Under(q) + 18 + (Special(Quests.PayFor(q)) != null ? 19 : 0) + 3;

    /// <summary>
    /// The note somebody holds out while they ask: what they want, and what they'd give for it. Its lower right corner
    /// is at (<paramref name="right"/>, <paramref name="bottom"/>); it's put down as <paramref name="show"/> goes to 1.
    /// </summary>
    public static void Note(SpriteBatch sb, GameState s, Quest q, QuestRun run, int right, int bottom, int width, float show, float time)
    {
        float k = 1 - MathF.Pow(1 - Math.Clamp(show, 0, 1), 3);
        if (k <= 0.01f) return;
        var pay = Quests.PayFor(q);
        var special = Special(pay);
        int w = width - 20, h = NoteHeight(s, q, run, width);
        var r = new Rectangle(right - width, bottom - h - (int)MathF.Round((1 - k) * 14), width, h);
        if (r.Y < 3) r.Y = 3;
        Sheet(sb, r, k);
        int x = r.X + 10, y = r.Y + 8;
        y += Title(sb, q.Title, x, y, w, k, Big(q));
        y += Goals(sb, s, q, run, x, y, w, k) + Under(q);
        for (int i = 0; i < w; i += 4) sb.Fill(new Rectangle(x + i, y, 2, 1), Hex(0xC9AE7C) * k);
        y += 2;
        Pay(sb, pay, Bonds.CanLove(q.Folk), x, y, k);
        if (special is { } what) DrawSpecial(sb, what, x, y + 18, time, k);
        // A pin holds it.
        int px = r.Center.X, py = r.Y - 1;
        sb.Fill(new Rectangle(px - 2, py + 3, 5, 2), Color.Black * (0.25f * k));
        sb.Fill(new Rectangle(px - 2, py - 1, 4, 4), Hex(0x7A1A1C) * k);
        sb.Fill(new Rectangle(px - 1, py - 2, 3, 4), Hex(0xC8382E) * k);
        sb.Fill(new Rectangle(px - 1, py - 2, 1, 1), Hex(0xFFB8A0) * k);
    }
}
