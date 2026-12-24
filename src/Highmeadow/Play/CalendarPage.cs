using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The calendar on the wall: a painted picture for the season over its twenty-eight days, with the birthdays, the turn of
/// the seasons, the moon, what will be ripe and whatever else there is to look forward to. The days gone by are crossed out,
/// today has a red ring round it, and the page beside it says what's on the day that's chosen. The sheets turn over the rings.
/// </summary>
public sealed class CalendarPage
{
    const int W = 300, H = 244, PicH = 86, Ring = 8, CellW = 41, CellH = 27, NoteW = 156;
    static readonly string[] Days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
    static readonly string[] Week = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    /// <summary>What hangs over each season, another one every year.</summary>
    static readonly string[][] Pictures =
    {
        new[] { "Orchard in blossom", "Balloons over the valley", "Market morning" },
        new[] { "Lavender evening", "The lighthouse", "Early bite" },
        new[] { "The bridge in the gorge", "Harvest at the old mill", "The castle over the falls" },
        new[] { "Northern lights", "First snow at the bakery", "Above the clouds" },
    };

    /// <summary>The season's colours: the band with its name, the light one for Saturday and Sunday, and the ink of the week.</summary>
    static readonly (Color Band, Color Pale, Color Deep)[] Tints =
    {
        (Hex(0x5E9A4C), Hex(0xE4EFC8), Hex(0x3A6A30)), (Hex(0xD9962E), Hex(0xFBECC0), Hex(0x945A12)),
        (Hex(0xB9552B), Hex(0xF8DDC0), Hex(0x7E3216)), (Hex(0x4A7FB0), Hex(0xDCEAF4), Hex(0x2C5480)),
    };

    public static readonly PadPage Pad = new(RB: Keys.E);

    readonly HighmeadowGame _g;
    readonly Dictionary<string, Print> _prints = new();
    IReadOnlyDictionary<int, List<(CropDef, int)>> _harvests = new Dictionary<int, List<(CropDef, int)>>();
    Appearance _look = new();
    /// <summary>The sheet that shows, counted in seasons from the first spring; and the one that's being turned over.</summary>
    int _sheet, _from, _day;
    float _open, _turn = 1;
    bool _shut;

    /// <summary>What there is on each day of a sheet, looked up once.</summary>
    readonly Dictionary<int, List<DayNote>[]> _notes = new();
    List<DayNote> NotesOn(GameState s, int sheet, int day)
    {
        if (!_notes.TryGetValue(sheet, out var all))
            all = _notes[sheet] = Enumerable.Range(1, GameClock.DaysPerSeason).Select(d => Almanac.On(s, sheet / 4 + 1, (Season)(sheet % 4), d, _harvests)).ToArray();
        return all[day - 1];
    }

    Input In => _g.Input;
    public CalendarPage(HighmeadowGame g) => _g = g;

    /// <summary>What's shown, for the self-play.</summary>
    public (Season Season, int Year, int Day) At => ((Season)(_sheet % 4), _sheet / 4 + 1, _day);

    public void Open(GameState s)
    {
        _sheet = _from = (s.Clock.Year - 1) * 4 + (int)s.Clock.Season;
        _day = s.Clock.Day;
        _look = s.Look.Clone();
        _harvests = Almanac.Harvests(s);
        _notes.Clear();
        (_open, _turn, _shut) = (0, 1, false);
        Picture(_sheet);
    }

    public void DevShow(int turn, int day)
    {
        _sheet = _from = Math.Max(0, _sheet + turn);
        if (day > 0) _day = Math.Min(day, GameClock.DaysPerSeason);
        _open = 1;
    }

    /// <summary>The picture of a sheet, painted on another thread the first time it's wanted; the last few are kept while it's open.</summary>
    Print Picture(int sheet)
    {
        var names = Pictures[sheet % 4];
        string name = names[sheet / 4 % names.Length];
        if (_prints.TryGetValue(name, out var p)) return p;
        var look = _look;
        return _prints[name] = new Print(() => Paint(name, look), now: _g.Dev.IsShot);
    }

    static Canvas Paint(string name, Appearance look)
    {
        // The whole picture, painted at twice the size and made smaller, and then a strip of it: the sky's the part to lose.
        const int k = 2, w = W - 8, whole = 150;
        int which = Math.Max(0, Scenery.Find(name));
        var px = Proof.Show(Scenery.Paint(which, w * k, whole * k, look), w * k, whole * k, 3);
        var o = Canvas.WithRoom(0, () => new Canvas(w, PicH));
        int from = (whole - PicH) * 5 / 8;
        for (int y = 0; y < PicH; y++)
            for (int x = 0; x < w; x++)
            {
                int r = 0, g = 0, b = 0;
                for (int q = 0; q < k * k; q++) { var c = px[((y + from) * k + q / k) * w * k + x * k + q % k]; (r, g, b) = (r + c.R, g + c.G, b + c.B); }
                o.Set(x, y, new Color(r / (k * k), g / (k * k), b / (k * k)));
            }
        return o;
    }

    void Close()
    {
        foreach (var p in _prints.Values) p.Dispose();
        _prints.Clear();
    }

    // ───────────────────────── Leafing through it ─────────────────────────

    static Rectangle Sheet => new((HighmeadowGame.ViewW - W - NoteW - 8) / 2, Math.Max(4, (HighmeadowGame.ViewH - H - 16) / 2), W, H);
    static Rectangle CellAt(Rectangle r, int day) => new(r.X + 7 + (day - 1) % 7 * CellW, r.Y + PicH + Ring + 32 + (day - 1) / 7 * CellH, CellW - 1, CellH - 1);
    static Rectangle Arrow(Rectangle r, int side) => new(side < 0 ? r.X + 8 : r.Right - 24, r.Y + PicH + Ring + 4, 16, 14);

    /// <summary>False once it's put away.</summary>
    public bool Update(float dt, Action<string, float> sfx)
    {
        _open = Math.Min(1, _open + dt * 5 * (_shut ? -1.4f : 1));
        _turn = Math.Min(1, _turn + dt * 2.6f);
        if (_shut)
        {
            if (_open > 0) return true;
            Close();
            return false;
        }
        if (In.Cancel || In.BackpackPressed || In.RightPressed || In.Pressed(Keys.X))
        {
            _shut = true;
            sfx("close", 0.4f);
            return true;
        }
        var r = Sheet;
        int turn = (In.Pressed(Keys.E) || In.Pressed(Keys.PageDown) || In.Wheel < 0 ? 1 : 0) - (In.Pressed(Keys.Q) || In.Pressed(Keys.PageUp) || In.Wheel > 0 ? 1 : 0);
        if (In.LeftPressed) for (int side = -1; side <= 1; side += 2) if (Arrow(r, side).Contains(In.Mouse)) turn = side;
        int step = (In.MenuRight ? 1 : 0) - (In.MenuLeft ? 1 : 0) + (In.MenuDown ? 7 : 0) - (In.MenuUp ? 7 : 0);
        if (step != 0 && turn == 0)
        {
            // Past the end of the season it goes on in the next one.
            int day = _day + step;
            if (day > GameClock.DaysPerSeason) (day, turn) = (day - GameClock.DaysPerSeason, 1);
            else if (day < 1) (day, turn) = (day + GameClock.DaysPerSeason, -1);
            if (turn >= 0 || _sheet > 0) _day = day;
            if (turn == 0) sfx("select", 0.35f);
        }
        if (turn != 0 && _sheet + turn >= 0)
        {
            (_from, _sheet, _turn) = (_sheet, _sheet + turn, 0);
            Picture(_sheet);
            sfx("page", 0.6f);
        }
        if (In.MouseIdle < 0.05f && In.MouseInView && _turn >= 1)
            for (int d = 1; d <= GameClock.DaysPerSeason; d++)
                if (CellAt(r, d).Contains(In.Mouse) && d != _day) { _day = d; sfx("select", 0.2f); }
        return true;
    }

    // ───────────────────────── Drawing ─────────────────────────

    static readonly Color Ink = Hex(0x43291A), Faded = Hex(0x9A7C58), Paper = Hex(0xFBF3DE), Line = Hex(0xDCC9A0), Red = Hex(0xC8372C);

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        float k = 1 - MathF.Pow(1 - Math.Clamp(_open, 0, 1), 3);
        sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), Hex(0x120A10) * (0.55f * k));
        var r = Sheet;
        r.Y -= (int)MathF.Round((1 - k) * (H + 20));

        // The string it hangs by, its shadow, and the sheets still under this one.
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(r.X + 3 + i, r.Y + 4 + i, r.Width, r.Height), Color.Black * 0.07f);
        for (int i = 3; i > 0; i--)
        {
            sb.Fill(new Rectangle(r.X + i - 1, r.Y + PicH + Ring, r.Width, r.Height - PicH - Ring + i), Hex(0x6E5232));
            sb.Fill(new Rectangle(r.X + i, r.Y + PicH + Ring, r.Width - 2, r.Height - PicH - Ring + i - 1), i % 2 == 0 ? Hex(0xEADBB8) : Hex(0xF4E8CB));
        }

        // The sheet that's being turned lifts from its foot, up and over the rings, and the other lies under it.
        bool turning = _turn < 1;
        float lift = turning ? _turn * _turn * (3 - 2 * _turn) : 1;
        bool back = _sheet < _from;
        // (Going back it's the same the other way round: last season's comes down over this one.)
        int top = r.Y, foot = r.Bottom, edge = top + (int)MathF.Round((back ? lift : 1 - lift) * r.Height);
        if (!turning) DrawSheet(sb, s, _sheet, r, time, true);
        else
        {
            DrawSheet(sb, s, back ? _from : _sheet, r, time, false);
            Scroller.BeginClip(sb, new Rectangle(r.X - 2, top - 6, r.Width + 4, Math.Max(1, edge - top + 6)));
            DrawSheet(sb, s, back ? _sheet : _from, r, time, false);
            Scroller.EndClip(sb);
            // The roll of paper at the edge, with its shadow on the days below.
            int fat = 3 + (int)MathF.Round(MathF.Sin(lift * MathF.PI) * 7);
            for (int i = 0; i < 8; i++) if (edge + i < foot) sb.Fill(new Rectangle(r.X, edge + i, r.Width, 1), Color.Black * (0.26f * (1 - i / 8f)));
            for (int i = 0; i < fat; i++)
                sb.Fill(new Rectangle(r.X - 1, edge - i, r.Width + 2, 1), Color.Lerp(Hex(0xC9B486), Hex(0xFFFBEE), MathF.Sin((i + 0.5f) / fat * MathF.PI)));
        }
        Rings(sb, r);

        DrawNote(sb, s, r, k, time);
        int hint = Math.Min(HighmeadowGame.ViewH - 13, r.Bottom + 7);
        Ui.Hints(sb, r.X + W + NoteW + 8, hint, ("Arrows", "days"), ("Q E", "seasons"), ("X", "close"));
    }

    /// <summary>The wire that holds the sheets, between the picture and the days, and the nail.</summary>
    static void Rings(SpriteBatch sb, Rectangle r)
    {
        int y = r.Y + PicH;
        for (int x = r.X + 9; x < r.Right - 8; x += 9)
        {
            sb.Fill(new Rectangle(x, y + 1, 3, 1), Hex(0x3A2A20)); sb.Fill(new Rectangle(x, y + Ring - 1, 3, 1), Hex(0x3A2A20));
            sb.Fill(new Rectangle(x + 1, y - 1, 1, Ring + 1), Hex(0x8C8E98)); sb.Fill(new Rectangle(x + 2, y - 1, 1, Ring + 1), Hex(0xE8EAF0));
        }
        int cx = r.Center.X;
        for (int i = 0; i < 12; i++) { sb.Fill(new Rectangle(cx - 12 + i, r.Y - 1 - i / 3, 1, 1), Hex(0x6E5232)); sb.Fill(new Rectangle(cx + 12 - i, r.Y - 1 - i / 3, 1, 1), Hex(0x6E5232)); }
        sb.Fill(new Rectangle(cx - 1, r.Y - 6, 3, 3), Hex(0x2A2028)); sb.Fill(new Rectangle(cx - 1, r.Y - 6, 1, 1), Hex(0xC8CCD8));
    }

    void DrawSheet(SpriteBatch sb, GameState s, int sheet, Rectangle r, float time, bool live)
    {
        var f = Gfx.Font;
        var season = (Season)(sheet % 4);
        int year = sheet / 4 + 1;
        var tint = Tints[(int)season];
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x4A3020));
        sb.Fill(r, Paper);
        // The picture, in a thin frame.
        var pic = new Rectangle(r.X + 4, r.Y + 4, r.Width - 8, PicH - 4);
        sb.Fill(pic, tint.Band);
        if (Picture(sheet).Tex is { } tex) sb.Draw(tex, new Vector2(pic.X, pic.Y), new Rectangle(0, 0, pic.Width, pic.Height), Color.White);
        sb.Border(pic, Ink * 0.5f);

        // The band with the season's name, and the year.
        var band = new Rectangle(r.X + 4, r.Y + PicH + Ring + 2, r.Width - 8, 17);
        sb.Fill(band, tint.Band);
        sb.Fill(new Rectangle(band.X, band.Y, band.Width, 1), Color.Lerp(tint.Band, Color.White, 0.35f));
        sb.Fill(new Rectangle(band.X, band.Bottom - 1, band.Width, 1), tint.Deep);
        string name = season.ToString(), of = $"Year {year}";
        int nw = (int)Lettering.Measure(name, 12), all = nw + 12 + 8 + f.Measure(of), nx = band.Center.X - all / 2;
        sb.Draw(Sprites.SeasonIcon[(int)season], new Vector2(nx - 2, band.Y + 4), Color.White);
        Lettering.Draw(sb, name, new Vector2(nx + 13, band.Y + 13), 12, Lettering.Cream);
        f.Draw(sb, of, new Vector2(nx + 13 + nw + 8, band.Y + 5), Hex(0xFFF8E4) * 0.85f);
        for (int side = -1; side <= 1; side += 2)
        {
            if (side < 0 && sheet == 0) continue;
            var a = Arrow(r, side);
            bool on = a.Contains(In.Mouse);
            for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(side < 0 ? a.X + 4 + i : a.X + 11 - i, a.Center.Y - i, 1, i * 2 + 1), on ? Gfx.Gold : Hex(0xFFF8E4));
        }
        int wy = band.Bottom + 2;
        for (int i = 0; i < 7; i++) f.DrawCentered(sb, Week[i], new Vector2(r.X + 7 + i * CellW + CellW / 2, wy), i > 4 ? Red : tint.Deep);

        int today = s.Clock.TotalDays;
        for (int d = 1; d <= GameClock.DaysPerSeason; d++)
        {
            var c = CellAt(r, d);
            int total = Almanac.Total(year, season, d);
            bool gone = total < today, now = total == today, chosen = live && d == _day;
            sb.Fill(new Rectangle(c.X - 1, c.Y - 1, c.Width + 2, c.Height + 2), Line);
            sb.Fill(c, chosen ? Hex(0xFFE9A8) : now ? Hex(0xFFF6D6) : (d - 1) % 7 > 4 ? tint.Pale : Hex(0xFFFBF0));
            f.Draw(sb, d.ToString(), new Vector2(c.X + 3, c.Y + 2), gone ? Faded : (d - 1) % 7 > 4 ? Red : Ink);
            DrawMarks(sb, s, NotesOn(s, sheet, d), season, d, c, gone ? 0.45f : 1, time);
            if (gone)
                // Crossed out by hand, one line at a time.
                for (int i = 0; i < 9; i++) { sb.Fill(new Rectangle(c.X + 2 + i, c.Y + 2 + i * 8 / 9, 1, 1), Red * 0.55f); sb.Fill(new Rectangle(c.X + 10 - i, c.Y + 2 + i * 8 / 9, 1, 1), Red * 0.55f); }
            if (now) RedRing(sb, new Rectangle(c.X, c.Y, f.Measure(d.ToString()) + 6, 12));
            if (chosen) sb.Border(new Rectangle(c.X - 1, c.Y - 1, c.Width + 2, c.Height + 2), Hex(0xD98A1E));
        }
    }

    static void RedRing(SpriteBatch sb, Rectangle r)
    {
        const int n = 34;
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * MathF.Tau * 1.06f - 0.6f, swell = 1 + i / (float)n * 0.12f;
            sb.Fill(new Rectangle((int)MathF.Round(r.X + r.Width / 2f + MathF.Cos(a) * (r.Width / 2f + 1) * swell), (int)MathF.Round(r.Y + r.Height / 2f + MathF.Sin(a) * (r.Height / 2f) * swell), 1, 1), Red);
        }
    }

    /// <summary>What's on a day, as small pictures from the right: heads for birthdays, and things for the rest.</summary>
    void DrawMarks(SpriteBatch sb, GameState s, List<DayNote> notes, Season season, int day, Rectangle c, float a, float time)
    {
        int x = c.Right - 17, y = c.Bottom - 18;
        foreach (var n in notes)
        {
            if (n.Kind == DayMark.Moon)
            {
                // The full moon: a pale disc beside the number.
                foreach (var (dy, w) in new[] { (0, 3), (1, 5), (2, 5), (3, 5), (4, 3) }) sb.Fill(new Rectangle(c.X + 21 - w / 2, c.Y + 3 + dy, w, 1), Hex(0xE8C65A) * a);
                continue;
            }
            if (x < c.X) break;
            switch (n.Kind)
            {
                case DayMark.Birthday when s.Somebody(n.Folk!) is { } v:
                    // A head with a candle's light over it.
                    sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(v)), new Vector2(x, y), new Rectangle(0, 0, Sprites.FarmerW, 17), Color.White * a);
                    sb.Fill(new Rectangle(x - 3, c.Bottom - 6, 5, 4), Hex(0xF0B0BE) * a); sb.Fill(new Rectangle(x - 3, c.Bottom - 6, 5, 1), Color.White * a);
                    sb.Fill(new Rectangle(x - 1, c.Bottom - 9, 1, 3), Hex(0x5AA0D8) * a); sb.Fill(new Rectangle(x - 1, c.Bottom - 11 + (int)(time * 5 + day) % 2, 1, 1), Hex(0xFFC23A) * a);
                    break;
                case DayMark.Together:
                    Heart(sb, x + 3, y + 5, a);
                    break;
                case DayMark.Season:
                    sb.Draw(Sprites.SeasonIcon[(int)(day == 1 ? season : season.Next())], new Vector2(x + 3, y + 5), Color.White * (day == 1 ? a : a * 0.6f));
                    break;
                case DayMark.Merchant:
                    sb.Draw(Sprites.Coin, new Vector2(x + 3, y + 5), Color.White * a);
                    break;
                default:
                    if (n.Icon != null) sb.Draw(Sprites.Icon(n.Icon), new Vector2(x, y + 1), Color.White * a);
                    break;
            }
            x -= 17;
        }
    }

    static void Heart(SpriteBatch sb, int x, int y, float a)
    {
        foreach (var (dy, x0, w) in new[] { (0, 1, 3), (0, 6, 3), (1, 0, 10), (2, 0, 10), (3, 0, 10), (4, 1, 8), (5, 2, 6), (6, 3, 4), (7, 4, 2) }) sb.Fill(new Rectangle(x + x0, y + dy, w, 1), Hex(0xE0405A) * a);
        sb.Fill(new Rectangle(x + 2, y + 1, 2, 2), Hex(0xFFB4C0) * a);
    }

    /// <summary>The slip of paper beside it, about the day that's chosen.</summary>
    void DrawNote(SpriteBatch sb, GameState s, Rectangle sheet, float k, float time)
    {
        var f = Gfx.Font;
        var (season, year, day) = At;
        int total = Almanac.Total(year, season, day), today = s.Clock.TotalDays;
        var notes = NotesOn(s, _sheet, day);
        int inner = NoteW - 20, high = 48;
        if (notes.Count == 0) high += 12;
        foreach (var n in notes) high += f.Wrap(n.Title, inner - 20).Count * 10 + 2 + f.Wrap(n.Text, inner - 20).Count * 10 + 8;
        if (total == today) high += 14;
        high = Math.Min(high, H - 20);
        var r = new Rectangle(sheet.Right + 8 + (int)MathF.Round((1 - k) * 60), sheet.Y + 14, NoteW, high);
        QuestPaper.Sheet(sb, r, k, folded: false);
        // A pin through the top of it.
        sb.Fill(new Rectangle(r.Center.X - 2, r.Y - 3, 5, 5), Hex(0x7E1A18) * k); sb.Fill(new Rectangle(r.Center.X - 2, r.Y - 3, 4, 4), Red * k); sb.Fill(new Rectangle(r.Center.X - 1, r.Y - 2, 1, 1), Color.White * k);
        int x = r.X + 10, y = r.Y + 8;
        Lettering.Draw(sb, $"{season} {day}", new Vector2(x, y + 12), 14, Lettering.Brown, k);
        int away = total - today;
        string when = away == 0 ? "Today" : away == 1 ? "Tomorrow" : away == -1 ? "Yesterday" : away > 0 ? $"In {away} days" : $"{-away} days ago";
        y += 18;
        f.Draw(sb, Days[(day - 1) % 7], new Vector2(x, y), Ink * k);
        f.Draw(sb, when, new Vector2(r.Right - 10 - f.Measure(when), y), (away == 0 ? Red : Faded) * k);
        y += 12;
        sb.Fill(new Rectangle(x, y, inner, 1), Line * k);
        y += 5;
        if (total == today)
        {
            f.Draw(sb, s.Weather switch { Weather.Rain => "Rain all day", Weather.Snow => "Snow", _ => "Dry and bright" }, new Vector2(x, y), Faded * k);
            y += 14;
        }
        if (notes.Count == 0) f.Draw(sb, "Nothing's written here.", new Vector2(x, y), Faded * k);
        foreach (var n in notes)
        {
            var (head, lines) = (f.Wrap(n.Title, inner - 20), f.Wrap(n.Text, inner - 20));
            if (y + 2 + (head.Count + lines.Count) * 10 > r.Bottom - 4) break;
            var at = new Vector2(x - 1, y - 2);
            if (n.Folk != null && n.Kind == DayMark.Birthday && s.Somebody(n.Folk) is { } v) sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(v)), at, new Rectangle(0, 0, Sprites.FarmerW, 17), Color.White * k);
            else if (n.Kind == DayMark.Together) Heart(sb, x + 2, y + 2, k);
            else if (n.Kind == DayMark.Season) sb.Draw(Sprites.SeasonIcon[(int)(day == 1 ? season : season.Next())], at + new Vector2(3, 3), Color.White * k);
            else if (n.Kind == DayMark.Merchant) sb.Draw(Sprites.Coin, at + new Vector2(3, 3), Color.White * k);
            else if (n.Kind == DayMark.Moon) for (int i = -5; i <= 5; i++) { int w = (int)MathF.Sqrt(30 - i * i); sb.Fill(new Rectangle(x + 7 - w, y + 6 + i, w * 2 + 1, 1), Hex(0xF2D67C) * k); }
            else if (n.Icon != null) sb.Draw(Sprites.Icon(n.Icon), at, Color.White * k);
            foreach (var l in head) { f.Draw(sb, l, new Vector2(x + 20, y), Ink * k); y += 10; }
            y += 2;
            foreach (var l in lines) { f.Draw(sb, l, new Vector2(x + 20, y), Faded * k); y += 10; }
            y += 8;
        }
    }
}
