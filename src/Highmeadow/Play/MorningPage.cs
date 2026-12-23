using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The page between two days: on the left a sheet of the farm's ledger, with what was sold and how the new day begins;
/// beside it one of the big pictures, of the season and the weather it is that morning (see <see cref="SceneryView"/>).
/// </summary>
public sealed class MorningPage
{
    DayReport? _r;
    string? _saveNote;
    float _t, _out;
    bool _hover, _now, _leaving;
    Appearance _look = new();
    readonly SceneryView _pic = new();
    Task<(Canvas Paper, Canvas Sketch)>? _job;
    Texture2D? _paper, _sketch;
    int _w, _h;
    Season _season;

    static int PageW => Math.Clamp((int)(HighmeadowGame.ViewW * 0.37f), 206, 252);
    /// <summary>The picture begins behind the page, so that most of it can be seen beside it.</summary>
    static Inset Room => new(PageW / 2, 0);

    /// <summary>
    /// Gets the picture and the paper ready while the farmer drifts off. It's a guess that tomorrow is dry, and right
    /// most times.
    /// </summary>
    public void Prepare(GameState s, bool now = false)
    {
        (_r, _now, _look) = (null, now, s.Look.Clone());
        var season = s.Clock.Day >= GameClock.DaysPerSeason ? s.Clock.Season.Next() : s.Clock.Season;
        _pic.Start(_look, null, season, Weather.Sunny, now, Room);
        MakePaper(season);
    }

    public void Show(DayReport r, string? saveNote)
    {
        var season = r.NewSeason ? r.Season.Next() : r.Season;
        if (_pic.Which < 0 || !SceneryView.Suits(_pic.Which, season, r.Tomorrow)) _pic.Start(_look, null, season, r.Tomorrow, _now, Room);
        if (_paper == null && _job == null || season != _season) MakePaper(season);
        (_r, _saveNote, _t, _out, _leaving) = (r, saveNote, 0, 0, false);
    }

    void MakePaper(Season season)
    {
        (_w, _h, _season) = (PageW, HighmeadowGame.ViewH, season);
        int w = _w, h = _h;
        (Canvas, Canvas) Make() => (Paper(w, h), Sketches.Of(season));
        _job = _now ? Task.FromResult(Make()) : Task.Run(Make);
    }

    static Texture2D Load(Canvas c)
    {
        var t = new Texture2D(Gfx.Device, c.W, c.H);
        GlUpload.Set(t, null, c.Premultiplied());
        return t;
    }

    /// <summary>Everything the picture took goes when the day begins.</summary>
    void Close()
    {
        _pic.Drop();
        _paper?.Dispose();
        _sketch?.Dispose();
        _paper = _sketch = null;
    }

    Rectangle Button => new(_w / 2 - 54, HighmeadowGame.ViewH - 40, 108, 20);

    /// <summary>False once the player goes on to the new day.</summary>
    public bool Update(float dt, Input input, AudioHand audio)
    {
        _t += dt;
        _pic.Update(dt, input.MouseInView ? input.Mouse : null);
        if (_job is { IsCompletedSuccessfully: true } done)
        {
            _job = null;
            _paper?.Dispose();
            _sketch?.Dispose();
            (_paper, _sketch) = (Load(done.Result.Paper), Load(done.Result.Sketch));
        }
        if (_job == null && (_w != PageW || _h != HighmeadowGame.ViewH)) MakePaper(_season);
        if (_pic.Ready)
            foreach (var (loop, volume) in Scenery.All[_pic.Which].Sounds) audio(loop, volume);
        _hover = input.MouseInView && Button.Contains(input.Mouse);
        if (_leaving)
        {
            // The page slides away and the picture goes dark before the day begins.
            _out = Math.Min(1, _out + dt * 3.6f);
            if (_out < 1) return true;
            Close();
            return false;
        }
        if (_t >= 0.6f && (input.Confirm || input.InteractPressed || input.LeftPressed && _hover)) _leaving = true;
        return true;
    }

    /// <summary>Asks for one of the looping nature sounds, this loud.</summary>
    public delegate void AudioHand(string loop, float volume);

    // ───────────────────────── Drawing ─────────────────────────

    public void DrawUnder(SpriteBatch sb, Rectangle view)
    {
        if (_r != null) _pic.Draw(sb, view, Math.Min(1, _t * 1.4f) * (1 - _out));
    }

    static readonly Color Ink = Hex(0x43291A), Faded = Hex(0x8A6844), Red = Hex(0xB23A28), Green = Hex(0x3E6E2C);

    public void Draw(SpriteBatch sb, float time)
    {
        if (_r is not { } r) return;
        var f = Gfx.Font;
        int vh = HighmeadowGame.ViewH;
        float k = 1 - Math.Clamp(_t * 2.2f, 0, 1);
        int slide = (int)MathF.Round(-(k * k + _out * _out) * (_w + 20));

        // The page, with its shadow on the picture.
        for (int i = 0; i < 9; i++) sb.Fill(new Rectangle(slide + _w - 6 + i, 0, 1, vh), Color.Black * (0.34f * (1 - i / 9f)));
        if (_paper != null) sb.Draw(_paper, new Vector2(slide, 0), Color.White);
        else sb.Fill(new Rectangle(slide, 0, _w - 4, vh), Hex(0xF2E2BC));

        int x = slide + 18, right = slide + _w - 20, y = 17;
        string title = $"{r.Season} {r.Day}";
        f.Draw(sb, title, new Vector2(x, y), Ink, 2);
        string year = $"Year {r.Year}";
        f.Draw(sb, year, new Vector2(right - f.Measure(year), y + 8), Faded);
        y += 22;
        Flourish(sb, x, right, y);
        y += 9;

        // What there is to say about the night and the new day, so that it's known how much room that takes.
        var season = r.NewSeason ? r.Season.Next() : r.Season;
        string? night = !(r.PassedOut || r.StayedUp) ? null
            : r.StayedUp ? "You stayed up all night. Your hearts haven't mended, and you're running on what energy is left (at least half)."
            : r.Fainted ? $"The night monsters wore you out and you fainted. A kind neighbour carried you home and took {r.GoldLost}g for the trouble."
            : $"You fell asleep outside. A kind neighbour carried you home and took {r.GoldLost}g for the trouble.";
        var notes = new List<(string Text, Color Color, Action<Vector2>? Sign)>
        {
            (r.Tomorrow switch
            {
                Weather.Rain => "Rain this morning. No watering needed!",
                Weather.Snow => "Snow this morning. Bundle up.",
                _ => "Clear skies this morning.",
            }, Ink, at => sb.Draw(Sprites.WeatherIcon[(int)r.Tomorrow], at, Color.White)),
        };
        foreach (var line in r.Friends.Take(3))
            notes.Add((line, line.Contains("birthday") ? Red : Ink, line.Contains("birthday")
                ? at => GiftTray.DrawCake(sb, (int)at.X - 1, (int)at.Y - 2, time)
                : at => HeartToast.DrawHeart(sb, at.X + 5, at.Y + 5, 2)));
        foreach (var v in r.Grown.Take(2))
            notes.Add((ShopGrowth.News(v), Green, at => sb.Draw(Sprites.Icon(ShopSigns.Mark(v)), new Rectangle((int)at.X - 2, (int)at.Y - 3, 16, 16), Color.White)));
        if (r.Merchant != null) notes.Add(($"{r.Merchant} is on the road today.", Hex(0x8A5A14), at => sb.Draw(Sprites.Coin, at, Color.White)));
        if (r.Produce > 0) notes.Add(($"{r.Produce} eggs, wool and milk are waiting in the barns.", Ink, null));
        int High(string text, bool sign) => f.Wrap(text, right - x - (sign ? 17 : 0)).Count() * 10;
        int gap = 5, room = vh - 48 - 48 - 37 - 16 - (r.NewSeason ? 21 : 0) - (night != null ? High(night, false) + 5 : 0) - notes.Sum(n => High(n.Text, n.Sign != null));
        if (room - notes.Count * gap < 48) gap = 2;

        // What was sold, a line each, with dots from the name to the price.
        int lines = Math.Max(2, (room - notes.Count * gap) / 16), shown = 0;
        if (r.Sales.Count == 0) { f.Draw(sb, "Nothing was sold today.", new Vector2(x, y + 3), Faded); y += 16; }
        foreach (var line in r.Sales)
        {
            if (shown >= lines - 1 && r.Sales.Count > lines)
            {
                f.Draw(sb, $"and {r.Sales.Count - shown} more", new Vector2(x + 20, y + 4), Faded);
                string rest = $"{r.Sales.Skip(shown).Sum(l => l.Total)}g";
                f.Draw(sb, rest, new Vector2(right - f.Measure(rest), y + 4), Faded);
                y += 16;
                break;
            }
            // Each is written in after the one before.
            float a = Math.Clamp((_t - 0.45f - shown * 0.09f) * 5, 0, 1);
            shown++;
            string name = $"{ItemDb.Get(line.ItemId).Name}{(line.Count > 1 ? $" × {line.Count}" : "")}", price = $"{line.Total}g";
            int px = right - f.Measure(price), nx = x + 20 + f.Measure(name);
            sb.Draw(Sprites.Icon(line.ItemId), new Vector2(x - 1, y - (1 - a) * 5), Color.White * a);
            f.Draw(sb, name, new Vector2(x + 20, y + 4), Ink * a);
            for (int dx = px - 5; dx > nx + 2; dx -= 3) sb.Fill(dx, y + 11, 1, 1, Faded * (0.55f * a));
            f.Draw(sb, price, new Vector2(px, y + 4), Ink * a);
            y += 16;
        }

        // The sum, under a double line, counting up.
        y += 2;
        sb.Fill(new Rectangle(x, y, right - x, 1), Ink * 0.7f);
        y += 6;
        f.Draw(sb, "Earned", new Vector2(x, y + 3), Ink);
        string total = $"{(int)MathF.Round(r.Earned * Math.Clamp((_t - 0.6f) / 1.1f, 0, 1))}g";
        int tw = f.Measure(total) * 2;
        f.Draw(sb, total, new Vector2(right - tw, y - 1), r.Earned > 0 ? Green : Faded, 2);
        sb.Draw(Sprites.Coin, new Vector2(right - tw - 12, y + 3), Color.White);
        y += 18;
        sb.Fill(new Rectangle(right - tw, y, tw, 1), Ink * 0.6f);
        sb.Fill(new Rectangle(right - tw, y + 2, tw, 1), Ink * 0.6f);
        y += 11;

        void Note(string text, Color c, Action<Vector2>? sign, int after)
        {
            int inset = sign == null ? 0 : 17;
            sign?.Invoke(new Vector2(x + 1, y - 2));
            foreach (var l in f.Wrap(text, right - x - inset))
            {
                f.Draw(sb, l, new Vector2(x + inset, y), c);
                y += 10;
            }
            y += after;
        }

        if (night != null) Note(night, Red, null, 5);

        // How the new day begins.
        string morning = $"The morning of {season} {(r.NewSeason ? 1 : r.Day + 1)}";
        int mw = f.Measure(morning), mid = (x + right) / 2;
        f.Draw(sb, morning, new Vector2(mid - mw / 2, y), Faded);
        sb.Fill(new Rectangle(x, y + 4, mid - mw / 2 - 6 - x, 1), Faded * 0.5f);
        sb.Fill(new Rectangle(mid + mw / 2 + 6, y + 4, right - mid - mw / 2 - 6, 1), Faded * 0.5f);
        y += 16;
        if (r.NewSeason)
        {
            float beat = 0.5f + 0.5f * MathF.Sin(time * 3);
            var band = new Rectangle(x - 5, y - 4, right - x + 10, 17);
            var (cloth, edge) = season switch
            {
                Season.Spring => (Hex(0xD8708A), Hex(0x8E3550)), Season.Summer => (Hex(0x4E9A4A), Hex(0x27602E)),
                Season.Fall => (Hex(0xD0702C), Hex(0x84381A)), _ => (Hex(0x5A8CC0), Hex(0x2E5484)),
            };
            sb.Fill(new Rectangle(band.X, band.Y + 1, band.Width, band.Height), edge);
            sb.Fill(new Rectangle(band.X, band.Y, band.Width, band.Height - 2), cloth);
            sb.Fill(new Rectangle(band.X, band.Y + 1, band.Width, 1), Color.White * (0.25f + 0.2f * beat));
            sb.Draw(Sprites.SeasonIcon[(int)season], new Vector2(band.X + 5, band.Y + 3), Color.White);
            f.Draw(sb, $"{season} is here!", new Vector2(band.X + 19, band.Y + 4), Hex(0xFFF8E4));
            y += 21;
        }
        foreach (var (text, color, sign) in notes) Note(text, color, sign, gap);

        // Somebody drew in the empty part of the page.
        int bottom = Button.Y - 8;
        if (_sketch != null && bottom - y >= Sketches.H)
            sb.Draw(_sketch, new Vector2(slide + (_w - Sketches.W) / 2, y + (bottom - y - Sketches.H) * 3 / 5), Color.White);

        // On to the day.
        if (_t <= 0.6f) return;
        float ba = Math.Min(1, (_t - 0.6f) * 4);
        var b = Button;
        b.X += slide;
        if (_hover) b.Y--;
        sb.Fill(new Rectangle(b.X + 1, b.Y + 3, b.Width, b.Height), Color.Black * (0.22f * ba));
        sb.Fill(new Rectangle(b.X + 1, b.Y, b.Width - 2, b.Height), Hex(0x4A2E1A) * ba);
        sb.Fill(new Rectangle(b.X, b.Y + 1, b.Width, b.Height - 2), Hex(0x4A2E1A) * ba);
        sb.Fill(new Rectangle(b.X + 1, b.Y + 1, b.Width - 2, b.Height - 2), (_hover ? Hex(0xF6CE70) : Hex(0xE8B850)) * ba);
        sb.Fill(new Rectangle(b.X + 1, b.Y + 1, b.Width - 2, 1), Hex(0xFFEDB4) * ba);
        sb.Fill(new Rectangle(b.X + 1, b.Bottom - 3, b.Width - 2, 2), Hex(0xBE8430) * ba);
        const string on = "Next day", key = "Enter";
        int bw = f.Measure(on) + 7 + Gfx.KeyCapWidth(key), bx = b.Center.X - bw / 2;
        f.Draw(sb, on, new Vector2(bx, b.Y + 6), Hex(0x3A2010) * ba);
        if (ba >= 1) sb.KeyCap(new Vector2(bx + f.Measure(on) + 7, b.Y + 4), key);
        if (_saveNote != null) f.Draw(sb, _saveNote, new Vector2(slide + _w / 2 - f.Measure(_saveNote) / 2, vh - 13), Faded * ba);
    }

    /// <summary>A line drawn with a pen, with a leaf in the middle.</summary>
    static void Flourish(SpriteBatch sb, int x0, int x1, int y)
    {
        int mid = (x0 + x1) / 2;
        sb.Fill(new Rectangle(x0, y, mid - 11 - x0, 1), Faded);
        sb.Fill(new Rectangle(mid + 12, y, x1 - mid - 12, 1), Faded);
        sb.Fill(new Rectangle(x0 + 6, y + 2, mid - 24 - x0, 1), Faded * 0.4f);
        sb.Fill(new Rectangle(mid + 18, y + 2, x1 - mid - 24, 1), Faded * 0.4f);
        foreach (int sd in new[] { -1, 1 })
            for (int i = 0; i < 7; i++)
            {
                int h = i is 0 or 6 ? 1 : i is 1 or 5 ? 2 : 3;
                sb.Fill(new Rectangle(mid + sd * (2 + i), y - h / 2 - (i > 2 ? 1 : 0), 1, h), i == 3 ? Hex(0x86A84E) : Hex(0x5E8438));
            }
        sb.Fill(new Rectangle(mid - 1, y - 1, 3, 3), Hex(0xC04A34));
        sb.Fill(new Rectangle(mid, y - 1, 1, 1), Hex(0xF09A7C));
    }

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    /// <summary>A sheet of old paper as high as the screen: worn and torn along its right side, blotched, darker towards the edges.</summary>
    static Canvas Paper(int w, int h)
    {
        var c = new Canvas(w, h);
        var r = new Ramp(0x7A5230, 0xB88A54, 0xDDBE88, 0xEFDDB2, 0xF8ECCC, 0xFFFAEA);
        for (int y = 0; y < h; y++)
        {
            float tear = w - 4 - 5.5f * N.F(y / 13f, 1, 5, 4) - 5 * MathF.Max(0, N.V(y / 31f, 2, 6) - 0.72f) * 3.4f;
            for (int x = 0; x < w; x++)
            {
                float d = tear - x;
                if (d < 0) break;
                float t = 0.80f + (N.F(x / 46f, y / 34f, 7, 4) - 0.5f) * 0.30f + (N.V(x / 1.7f, y / 1.7f, 9) - 0.5f) * 0.05f;
                t -= 0.34f * MathF.Exp(-d / 2.6f) + 0.10f * MathF.Exp(-d / 16f) + 0.16f * MathF.Exp(-x / 9f) + 0.10f * MathF.Exp(-MathF.Min(y, h - 1 - y) / 12f);
                // The torn lip itself catches the light.
                if (d < 1.2f) t = 0.86f;
                float dot = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16, step = Math.Clamp(MathF.Floor(Math.Clamp(t, 0, 1) * 22 + dot) / 22, 0, 1);
                var v = r[step];
                c.Set(x, y, new Color((byte)(v.X * 255), (byte)(v.Y * 255), (byte)(v.Z * 255)));
            }
        }
        // Where a cup once stood.
        float cx = w * 0.80f, cy = h * 0.80f;
        for (float a = 0; a < MathF.Tau; a += 0.02f)
        {
            if (N.V(a * 2.2f, 3, 8) < 0.34f) continue;
            for (int q = 0; q < 2; q++)
            {
                int px = (int)(cx + MathF.Cos(a) * (19 - q)), py = (int)(cy + MathF.Sin(a) * (18 - q));
                if (c.Has(px, py)) c.Set(px, py, c.Get(px, py).Mix(Hex(0xA8743C), q == 0 ? 0.30f : 0.16f));
            }
        }
        return c;
    }
}
