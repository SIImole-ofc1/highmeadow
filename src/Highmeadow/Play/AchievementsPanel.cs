using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>The achievements page from the pause menu: this world's list, eight to a page.</summary>
public sealed class AchievementsPanel
{
    const int PerPage = 8, Cols = 2, RowH = 45, W = 404, H = 236;
    static readonly Color Gold = Hex(0xE8B83E), GoldDark = Hex(0xB5822A), Ink = Hex(0x2A1E22);

    int _page;
    float _t, _turn;

    static int Pages => (Achievements.All.Count + PerPage - 1) / PerPage;
    static Rectangle Box => Ui.Center(W, H);
    /// <summary>How wide the words in a cell are (as DrawCell lays them out), and whatever has more to say than its two lines.</summary>
    const int WordsW = (W - 24) / Cols - 35;
    internal static IEnumerable<string> TooLong() =>
        Achievements.All.Where(a => Gfx.Font.Wrap(a.Description, WordsW).Count > 2).Select(a => $"achievements, {a.Id}: {a.Description}")
            .Concat(Achievements.All.Where(a => Gfx.Font.Measure(a.Name) > WordsW).Select(a => $"achievements, the name of {a.Id}: {a.Name}"));

    static Rectangle LeftArrow => new(Box.X + 10, Box.Bottom - 25, 14, 12);
    static Rectangle RightArrow => new(LeftArrow.Right + 8 + Pages * 7, Box.Bottom - 25, 14, 12);

    /// <summary>Opens on a page (the first, unless a screenshot wants another).</summary>
    public void Open(int page = 0)
    {
        _page = Math.Clamp(page, 0, Pages - 1);
        _t = 0;
        _turn = 0;
    }

    /// <summary>Turns pages. Returns false when the page is closed.</summary>
    public bool Update(float dt, Input input, Action<string> sound)
    {
        _t += dt;
        _turn = Math.Max(0, _turn - dt * 6);
        int dir = 0;
        if (input.MenuLeft || input.Pressed(Microsoft.Xna.Framework.Input.Keys.Q)) dir = -1;
        if (input.MenuRight || input.Pressed(Microsoft.Xna.Framework.Input.Keys.E) || input.Pressed(Microsoft.Xna.Framework.Input.Keys.R)) dir = 1;
        if (input.LeftPressed)
        {
            if (LeftArrow.Contains(input.Mouse)) dir = -1;
            else if (RightArrow.Contains(input.Mouse)) dir = 1;
            else if (!Box.Contains(input.Mouse)) return false;
        }
        if (input.Wheel != 0) dir = input.Wheel > 0 ? -1 : 1;
        if (dir != 0)
        {
            int next = Math.Clamp(_page + dir, 0, Pages - 1);
            if (next != _page)
            {
                _page = next;
                _turn = 1;
                sound("menu");
            }
        }
        return !(input.Cancel || input.RightPressed || (_t > 0.2f && input.Confirm));
    }

    readonly NoticeBoard _board = new("Achievements");
    public static void GetReady() => NoticeBoard.GetReady("Achievements", Box);

    public void Draw(SpriteBatch sb, GameState s, float time) => _board.Hang(sb, Box, () => DrawPage(sb, s, time));

    void DrawPage(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var box = Box;
        int got = Achievements.All.Count(a => s.Achieved.ContainsKey(a.Id));
        string count = $"{got} of {Achievements.All.Count} in {s.Name}";
        f.Draw(sb, count, new Vector2(box.Right - 14 - f.Measure(count), LeftArrow.Y + 2), Gfx.TextMid);

        int colW = (box.Width - 24) / Cols;
        float slide = _turn * _turn * 10;
        for (int i = 0; i < PerPage; i++)
        {
            int n = _page * PerPage + i;
            if (n >= Achievements.All.Count) break;
            var a = Achievements.All[n];
            int col = i % Cols, row = i / Cols;
            var cell = new Rectangle(box.X + 10 + col * (colW + 4), box.Y + 25 + row * RowH, colW, RowH - 3);
            DrawCell(sb, s, a, new Rectangle(cell.X + (int)slide, cell.Y, cell.Width, cell.Height), time);
        }

        // Page arrows and dots.
        DrawArrow(sb, LeftArrow, -1, _page > 0);
        DrawArrow(sb, RightArrow, 1, _page < Pages - 1);
        for (int p = 0; p < Pages; p++)
        {
            int x = LeftArrow.Right + 6 + p * 7, y = LeftArrow.Y + 4;
            sb.Fill(new Rectangle(x, y, 4, 4), p == _page ? GoldDark : Gfx.ParchmentDark);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("A/D", "page"), ("Esc", "back"));
    }

    static void DrawArrow(SpriteBatch sb, Rectangle r, int dir, bool on)
    {
        var c = on ? Gfx.TextDark : Gfx.ParchmentDark;
        int cx = r.Center.X, cy = r.Center.Y;
        for (int i = 0; i < 4; i++)
        {
            int x = dir < 0 ? cx - 2 + i : cx + 1 - i;
            sb.Fill(new Rectangle(x, cy - i, 1, i * 2 + 1), c);
        }
    }

    static void DrawCell(SpriteBatch sb, GameState s, Achievement a, Rectangle r, float time)
    {
        var f = Ui.Font;
        bool done = s.Achieved.TryGetValue(a.Id, out int day);
        var (have, goal) = a.Progress(s);

        // A soft card; earned ones get a gold edge.
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), done ? Hex(0xFBEFC8) : Hex(0xF1E2BE));
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), done ? Hex(0xFBEFC8) : Hex(0xF1E2BE));
        if (done)
        {
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, 1), Gold);
            sb.Fill(new Rectangle(r.X + 1, r.Bottom - 1, r.Width - 2, 1), GoldDark);
            sb.Fill(new Rectangle(r.X, r.Y + 1, 1, r.Height - 2), Gold);
            sb.Fill(new Rectangle(r.Right - 1, r.Y + 1, 1, r.Height - 2), GoldDark);
        }

        // The badge: a round plate with the icon, dark until earned.
        var badge = new Rectangle(r.X + 4, r.Y + 6, 22, 22);
        DrawBadge(sb, badge, a.Icon, done, time);

        int tx = badge.Right + 5, tw = r.Right - 4 - tx;
        f.Draw(sb, a.Name, new Vector2(tx, r.Y + 3), done ? Gfx.TextDark : Gfx.TextMid);
        var lines = f.Wrap(a.Description, tw);
        for (int l = 0; l < Math.Min(2, lines.Count); l++)
            f.Draw(sb, lines[l], new Vector2(tx, r.Y + 12 + l * 8), Ui.Muted);

        int by = r.Bottom - 6;
        if (done)
        {
            string when = WhenText(day);
            f.Draw(sb, when, new Vector2(r.Right - 4 - f.Measure(when), by - 3), GoldDark);
        }
        else if (goal > 1)
        {
            // How far along: a little bar and the count.
            string txt = $"{Math.Min(have, goal):N0}/{goal:N0}";
            int bw = tw - f.Measure(txt) - 4;
            var bar = new Rectangle(tx, by, bw, 3);
            sb.Fill(bar, Hex(0xD8C49A));
            sb.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(have / (float)goal, 0, 1)), bar.Height), Hex(0x7FA04E));
            f.Draw(sb, txt, new Vector2(r.Right - 4 - f.Measure(txt), by - 3), Ui.Muted);
        }
    }

    /// <summary>A round plate with the achievement's picture; grey until it's earned.</summary>
    public static void DrawBadge(SpriteBatch sb, Rectangle r, string icon, bool lit, float time)
    {
        var rim = lit ? Gold : Hex(0xB9A483);
        var face = lit ? Hex(0x5B3A2A) : Hex(0xCDB894);
        sb.Fill(new Rectangle(r.X + 3, r.Y, r.Width - 6, r.Height), rim);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), rim);
        sb.Fill(new Rectangle(r.X, r.Y + 3, r.Width, r.Height - 6), rim);
        sb.Fill(new Rectangle(r.X + 4, r.Y + 2, r.Width - 8, r.Height - 4), face);
        sb.Fill(new Rectangle(r.X + 2, r.Y + 4, r.Width - 4, r.Height - 8), face);
        sb.Fill(new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), face);
        DrawIcon(sb, icon, new Vector2(r.Center.X, r.Center.Y), lit ? Color.White : Color.White * 0.42f);
        if (lit)
        {
            // A glint that crosses the plate now and then.
            float g = (time * 0.5f + r.X * 0.013f) % 3f;
            if (g < 0.4f)
            {
                int gx = r.X + 3 + (int)(g / 0.4f * (r.Width - 6));
                sb.Fill(new Rectangle(gx, r.Y + 3, 1, r.Height - 6), Color.White * 0.45f);
            }
        }
    }

    /// <summary>Draws an item's icon (or that of something to wear), or one of the action wheel's pictures, centred on a point.</summary>
    public static void DrawIcon(SpriteBatch sb, string icon, Vector2 center, Color tint)
    {
        if (icon.StartsWith("wheel:") && int.TryParse(icon.AsSpan(6), out int frame))
        {
            int size = Sprites.WheelIconSize;
            var src = new Rectangle(frame * size, 0, size, size);
            sb.Draw(Sprites.WheelIcons, new Vector2(MathF.Round(center.X - size / 2f), MathF.Round(center.Y - size / 2f)), src, tint);
            return;
        }
        sb.Draw(QuestPaper.Picture(icon), new Vector2(MathF.Round(center.X - 8), MathF.Round(center.Y - 8)), tint);
    }

    static string WhenText(int totalDays)
    {
        int d = Math.Max(0, totalDays - 1);
        int year = d / (GameClock.DaysPerSeason * 4) + 1;
        var season = (Season)(d / GameClock.DaysPerSeason % 4);
        int day = d % GameClock.DaysPerSeason + 1;
        return year > 1 ? $"{season} {day}, Y{year}" : $"{season} {day}";
    }
}

/// <summary>The banner that slides in under the clock when an achievement is reached.</summary>
public sealed class AchievementToast
{
    const float Show = 4.2f, In = 0.35f, Out = 0.4f;
    static readonly Color Gold = Hex(0xE8B83E), Ink = Hex(0x2A1E22);

    readonly Queue<(string Title, string Name, string Icon, string? Prize)> _queue = new();
    (string Title, string Name, string Icon, string? Prize)? _now;
    float _t;

    public bool Busy => _now != null || _queue.Count > 0;

    public void Add(Achievement a, string? prize = null) => _queue.Enqueue(("Achievement!", a.Name, a.Icon, prize));

    public void AddNote(string title, string text, string icon, string? prize = null) => _queue.Enqueue((title, text, icon, prize));

    /// <summary>Moves the banner along. Returns true on the frame a new one appears, for its sound.</summary>
    /// <param name="wait">Something bigger is being told just now: no new one until that's over.</param>
    public bool Update(float dt, bool wait = false)
    {
        if (_now == null)
        {
            if (wait || _queue.Count == 0) return false;
            _now = _queue.Dequeue();
            _t = 0;
            return true;
        }
        _t += dt;
        if (_t > Show) _now = null;
        return false;
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (_now is not { } n) return;
        var f = Gfx.Font;
        string? prize = n.Prize != null ? "Prize: " + n.Prize : null;
        int w = Math.Max(118, Math.Max(Math.Max(f.Measure(n.Name), f.Measure(n.Title)), prize != null ? f.Measure(prize) : 0) + 40), h = prize != null ? 41 : 30;
        float slide = _t < In ? 1 - EaseOut(_t / In) : _t > Show - Out ? EaseIn((_t - (Show - Out)) / Out) : 0;
        int x = HighmeadowGame.ViewW - 4 - w + (int)MathF.Round(slide * (w + 8)), y = Hud.StackTop; // under the clock, the gold and the hearts
        var r = new Rectangle(x, y, w, h);

        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Ink);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Ink);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0x4A3428));
        sb.Fill(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), Hex(0x3A2A22));
        sb.Fill(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, 1), Gold * 0.8f);

        // A sweep of light across the banner as it lands.
        float sweep = (_t - In) / 0.6f;
        if (sweep is > 0 and < 1)
        {
            int sx = r.X + (int)(sweep * r.Width);
            sb.Draw(Gfx.Glow, new Rectangle(sx - 14, r.Y, 28, r.Height), Gold * (0.35f * (1 - sweep)));
        }

        AchievementsPanel.DrawBadge(sb, new Rectangle(r.X + 5, r.Y + 4, 22, 22), n.Icon, true, time);
        f.Draw(sb, n.Title, new Vector2(r.X + 31, r.Y + 5), Gold);
        f.Draw(sb, n.Name, new Vector2(r.X + 31, r.Y + 16), Hex(0xFFF3D6));
        if (prize != null) f.Draw(sb, prize, new Vector2(r.X + 31, r.Y + 27), Hex(0x9BE27A));
    }

    static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
    static float EaseIn(float t) => t * t;
}
