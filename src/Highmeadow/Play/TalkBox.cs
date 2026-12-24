using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>What there is to do with somebody you're talking to.</summary>
public enum TalkChoice { None, Chat, Buy, Sell, Land, Close, Give, Along, Visit, Lesson, Quest, Asked, Done, Errand, Works, AskHer, Us, Evening, Sorry, Pastime, Travel, Song }

/// <summary>Somebody talking: their name and what they are, their voice, their face, and (for a villager) how good a friend they are.</summary>
public sealed class Speaker
{
    public required string Name { get; init; }
    public required string Title { get; init; }
    public required LiveFace Face { get; init; }
    public float Voice { get; init; }
    /// <summary>Hearts out of ten, or null for somebody who doesn't keep count.</summary>
    public Func<int>? Hearts { get; init; }
    /// <summary>They're counted in hearts; other friendships in clover leaves.</summary>
    public bool Love { get; init; }
}

/// <summary>
/// The box people talk in: a sheet of parchment along the bottom of the screen with their portrait in a carved
/// frame at its left, alive, their name on a ribbon, and their words written out in their own voice, a page at a
/// time. When they've said it all, what there is to do with them comes up underneath.
/// </summary>
public sealed partial class TalkBox
{
    public const float TypeSpeed = 46;
    const int Height = 96, Lines = 4, LineStep = 11, Zoom = 2;

    sealed record Page(Speech Speech, int From, string Text, List<string> Rows);

    readonly List<Page> _pages = new();
    readonly List<(string Label, TalkChoice Pick)> _options = new();
    /// <summary>What the farmer can answer, on plaques of their own above the box.</summary>
    readonly List<Line> _replies = new();
    float _askT;
    Speaker? _who;
    int _page, _sel;
    float _typed, _wait, _t, _since;
    Mood _mood;

    /// <summary>Set while the letters are held back: until the camera has settled.</summary>
    public bool Hold;

    /// <summary>The mood of what's being said, and seconds since it changed: for the bubble over their head.</summary>
    public Mood Mood => _mood;
    public float MoodT { get; private set; }

    public Speaker? Who => _who;
    public int Selected { get => _sel; set => _sel = _options.Count == 0 ? 0 : Math.Clamp(value, 0, _options.Count - 1); }
    public int PageNumber => _page;
    public bool Typing => _pages.Count > 0 && _typed < _pages[_page].Text.Length;
    /// <summary>Everything has been said.</summary>
    public bool Finished => _pages.Count > 0 && _page == _pages.Count - 1 && !Typing;
    /// <summary>What can be read of the page so far.</summary>
    public string Shown => _pages.Count == 0 ? "" : _pages[_page].Text[..(int)_typed];

    // ───────────────────────── Where things are ─────────────────────────

    /// <summary>The parchment, for a view of this size.</summary>
    public static Rectangle BoxFor(int vw, int vh)
    {
        int w = Math.Min(vw - 16, 460);
        return new Rectangle(vw / 2 - w / 2, vh - Height - 8, w, Height);
    }

    static Rectangle FrameFor(Rectangle box)
    {
        int w = Sprites.BustW * Zoom + 2 * Sprites.FrameEdge, h = Sprites.BustH * Zoom + 2 * Sprites.FrameEdge;
        return new Rectangle(box.X + 7, box.Bottom - 7 - h, w, h);
    }

    static Rectangle Box => BoxFor(HighmeadowGame.ViewW, HighmeadowGame.ViewH);
    static int TextX => FrameFor(Box).Right + 11;
    static int TextW => Box.Right - 13 - TextX;

    // ───────────────────────── Saying things ─────────────────────────

    public void Open(Speaker who, params (string Label, TalkChoice Pick)[] options)
    {
        _who = who;
        _options.Clear();
        _replies.Clear();
        _options.AddRange(options);
        _sel = 0;
        _t = 0;
        _mood = Mood.Calm;
        (_me, _meIn, _meShow, _mine, _then) = (null, false, 0, null, null);
    }

    /// <summary>Changes what there is to do with them from now on.</summary>
    public void Offers(params (string Label, TalkChoice Pick)[] options)
    {
        _options.Clear();
        _options.AddRange(options);
        _sel = Math.Clamp(_sel, 0, Math.Max(0, _options.Count - 1));
    }

    /// <summary>Has them wait for an answer once they've said what they have to say.</summary>
    public void Ask(params string[] replies)
    {
        _replies.Clear();
        _replies.AddRange(replies.Select(r => new Line(r)));
        (_sel, _askT, _tab, _tabNew, _tabMore) = (0, 0, "", false, "");
    }

    /// <summary>There's an answer to pick.</summary>
    public bool Asking => Finished && _replies.Count > 0;

    /// <summary>Has them say something, one line after the other, each on as many pages as it needs.</summary>
    public void Say(params string[] lines)
    {
        _pages.Clear();
        _replies.Clear();
        foreach (var line in lines)
        {
            var speech = new Speech(line);
            _who?.Face.GetReady(speech);
            Paginate(speech);
        }
        if (_pages.Count == 0) Paginate(new Speech("..."));
        _page = 0;
        Begin();
    }

    void Begin()
    {
        _typed = _wait = _since = 0;
        SetMood(_pages[_page].Speech.MoodAt(_pages[_page].From));
    }

    void SetMood(Mood m)
    {
        if (m != _mood || _since == 0) MoodT = 0;
        _mood = m;
        _who?.Face.Feel(m);
    }

    /// <summary>Breaks a speech into pages that fit the box, at the ends of sentences wherever that works.</summary>
    void Paginate(Speech speech)
    {
        var f = Gfx.Font;
        string text = speech.Text;
        int at = 0;
        while (at < text.Length)
        {
            string rest = text[at..];
            if (f.Wrap(rest, TextW).Count <= Lines)
            {
                Add(at, text.Length);
                break;
            }
            // As many whole sentences as fit; or, if not even one does, as many words.
            int best = 0;
            for (int i = 0; i < rest.Length - 1; i++)
                if (rest[i] is '.' or '!' or '?' && rest[i + 1] == ' ' && f.Wrap(rest[..(i + 1)], TextW).Count <= Lines) best = i + 1;
            if (best == 0)
                for (int i = 0; i < rest.Length; i++)
                    if (rest[i] == ' ')
                    {
                        if (f.Wrap(rest[..i], TextW).Count > Lines) break;
                        best = i;
                    }
            if (best == 0) best = rest.Length;
            Add(at, at + best);
            at += best;
            while (at < text.Length && text[at] == ' ') at++;
        }

        void Add(int from, int to)
        {
            string t = text[from..to].TrimEnd();
            if (t.Length > 0) _pages.Add(new Page(speech, from, t, f.Wrap(t, TextW)));
        }
    }

    /// <summary>Finishes the page being written, or turns to the next. False when there's nothing more.</summary>
    public bool Next()
    {
        if (_pages.Count == 0) return false;
        if (Typing)
        {
            _typed = _pages[_page].Text.Length;
            SetMood(_pages[_page].Speech.MoodAt(_pages[_page].From + (int)_typed - 1));
            return true;
        }
        if (_page + 1 >= _pages.Count) return false;
        _page++;
        Begin();
        return true;
    }

    /// <summary>Straight to the end of what they had to say.</summary>
    public void SkipAll()
    {
        if (_pages.Count == 0) return;
        if (_page < _pages.Count - 1)
        {
            _page = _pages.Count - 1;
            Begin();
        }
        if (Typing) Next();
    }

    /// <summary>Time passing: letters come out, the mouth follows them, and the voice is heard (babble gets its pitch).</summary>
    public void Update(float dt, Action<float> babble)
    {
        _t += dt;
        _since += dt;
        MoodT += dt;
        UpdateMine(dt, babble);
        if (_who == null || _pages.Count == 0) return;
        var page = _pages[_page];
        var face = _who.Face;
        bool talking = Typing && !Hold;
        if (Asking) _askT += dt;
        if (talking)
        {
            float left = dt;
            if (_wait > 0)
            {
                left = Math.Max(0, dt - _wait);
                _wait -= dt;
            }
            int before = (int)_typed;
            _typed = Math.Min(page.Text.Length, _typed + left * TypeSpeed);
            int now = (int)_typed;
            for (int i = before; i < now; i++)
            {
                if (_wait <= 0 && Speech.PauseAfter(page.Text, i) is > 0 and var rest)
                {
                    // A breath after a comma or a sentence.
                    _wait = rest / TypeSpeed;
                    _typed = now = i + 1;
                }
                if (page.Text[i] == '?') face.Tilt();
                else if (page.Text[i] is '.' or '!' && _mood is not Mood.Laugh) face.Nod();
            }
            if (now != before && now < page.Text.Length)
            {
                var mood = page.Speech.MoodAt(page.From + now);
                if (mood != _mood) SetMood(mood);
            }
            if (now / 2 != before / 2 && now < page.Text.Length && char.IsLetter(page.Text[now])) babble(_who.Voice + (now * 7 % 5 - 2) * 0.04f);
            face.Say(_wait > 0 || now >= page.Text.Length ? Lips.Rest : Speech.LipsFor(page.Text, now));
        }
        face.Update(dt, talking && _wait <= 0);
    }

    // ───────────────────────── Choosing ─────────────────────────

    bool OptionsUp => Finished && _options.Count > 0 && _replies.Count == 0 && !_meIn;

    const int ReplyH = 18, ReplyGap = 5;

    /// <summary>How far above the box the answers stand, if somebody in the picture behind them shouldn't be hidden.</summary>
    public int ReplyLift;

    /// <summary>
    /// The plaque of an answer: one above the other at the right edge of the view (or beside the farmer's face, if that's
    /// there), the last one nearest to the box.
    /// </summary>
    Rectangle ReplyRect(int i)
    {
        int right = _me != null ? MeFrame.X - 8 : HighmeadowGame.ViewW - 10, bottom = _me != null ? MeFrame.Bottom + ReplyGap - 1 : Box.Y - 13 - ReplyLift;
        int w = Math.Min(Math.Min(Box.Width - 20, right - 12), _replies.Max(r => Gfx.Font.Measure(r.Text) + (r.New ? 46 : 32)));
        // They come in from the side, one after another.
        float k = Smooth(Math.Clamp((_askT - i * 0.06f) / 0.24f, 0, 1));
        return new Rectangle(right - w + (int)MathF.Round((1 - k) * 40), bottom - (_replies.Count - i) * (ReplyH + ReplyGap), w, ReplyH);
    }

    /// <summary>Where a note held out to the farmer has its lower right corner, over so many plaques; and where else, if there's not the height for it there.</summary>
    public ((int Right, int Bottom) Over, (int Right, int Bottom) Beside) NoteSpot(int plaques)
    {
        var me = MeFrame;
        int widest = _replies.Count == 0 ? 170 : _replies.Max(r => Gfx.Font.Measure(r.Text) + 32);
        return ((me.X - 8, me.Bottom + ReplyGap - 7 - plaques * (ReplyH + ReplyGap)), (me.X - 16 - Math.Max(170, widest), FrameFor(Box).Y - 5));
    }

    static float Smooth(float k) => k * k * (3 - 2 * k);

    /// <summary>Moves about the answers. Gives the number of the one picked, or -1.</summary>
    public int Answer(Input input, Action<string> sound)
    {
        if (!Asking) return -1;
        if (input.MenuUp || input.MenuLeft) { _sel = (_sel + _replies.Count - 1) % _replies.Count; sound("select"); }
        if (input.MenuDown || input.MenuRight) { _sel = (_sel + 1) % _replies.Count; sound("select"); }
        // (Not the very press that ended their last sentence.)
        bool pick = _askT > 0.3f && (input.Confirm || input.InteractPressed);
        if (input.SlotKey() is >= 0 and var number && number < _replies.Count && _askT > 0.1f) (_sel, pick) = (number, true);
        for (int i = 0; i < _replies.Count; i++)
            if (ReplyRect(i).Contains(input.Mouse))
            {
                if (_sel != i && input.MouseIdle < 0.1f) { _sel = i; sound("select"); }
                if (input.LeftPressed && _askT > 0.3f) { _sel = i; pick = true; }
            }
        if (_me != null && !pick) _me.Feel(_replies[_sel].Mood);
        if (!pick) return -1;
        sound("menu");
        return _sel;
    }

    /// <summary>Moves about the choices. Gives the one picked, or None.</summary>
    public TalkChoice Choose(Input input, Action<string> sound)
    {
        if (!OptionsUp) return TalkChoice.None;
        if (input.MenuLeft || input.MenuUp) { _sel = (_sel + _options.Count - 1) % _options.Count; sound("select"); }
        if (input.MenuRight || input.MenuDown) { _sel = (_sel + 1) % _options.Count; sound("select"); }
        bool pick = input.Confirm || input.InteractPressed;
        for (int i = 0; i < _options.Count; i++)
            if (OptionRect(i).Contains(input.Mouse))
            {
                if (_sel != i && input.MouseIdle < 0.1f) { _sel = i; sound("select"); }
                if (input.LeftPressed) { _sel = i; pick = true; }
            }
        if (!pick) return TalkChoice.None;
        sound("menu");
        return _options[_sel].Pick;
    }

    /// <summary>Puts the marker on a choice (Bye, once the shopping is done).</summary>
    public void Offer(TalkChoice c)
    {
        int i = _options.FindIndex(o => o.Pick == c);
        if (i >= 0) _sel = i;
    }

    Rectangle OptionRect(int i)
    {
        int x = TextX - 2;
        for (int k = 0; k < i; k++) x += OptionW(k) + 5;
        return new Rectangle(x, Box.Bottom - 22, OptionW(i), 15);
    }

    /// <summary>With more choices than there's room for, only the one picked out shows its name; the others are down to their little pictures.</summary>
    int OptionW(int i) => i != _sel && Tight ? 19 : Gfx.Font.Measure(_options[i].Label) + 24;
    bool Tight => _options.Sum(o => Gfx.Font.Measure(o.Label) + 29) - 5 > TextW + 6;

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>Draws the box, <paramref name="show"/> 0 (gone) to 1 (up). In a scene, Esc skips.</summary>
    public void Draw(SpriteBatch sb, int vw, int vh, float show, bool scene)
    {
        if (_who == null || show <= 0.01f || _pages.Count == 0) return;
        DrawMine(sb, show);
        var f = Gfx.Font;
        float k = show * show * (3 - 2 * show);
        var box = Box;
        box.Y += (int)MathF.Round((1 - k) * (Height + 44));
        var frame = FrameFor(box);

        sb.Panel(box);
        // The portrait, and the frame over its edges.
        sb.Draw(Gfx.Glow, new Rectangle(frame.X - 10, frame.Y - 4, frame.Width + 20, frame.Height + 14), Color.Black * 0.35f);
        _who.Face.Draw(sb, frame.X + Sprites.FrameEdge, frame.Y + Sprites.FrameEdge, Zoom);
        sb.Draw(Sprites.PortraitFrame(Zoom), new Vector2(frame.X, frame.Y), Color.White);

        // The name on its ribbon across the top edge, what they are beside it, and their hearts.
        int tx = frame.Right + 11, right = box.Right - 13;
        int nameW = Ui.BannerW(_who.Name) + 4;
        Ui.Banner(sb, tx + 8 + nameW / 2, box.Y - 5, _who.Name);
        string title = _who.Title;
        int room = right - (_who.Hearts != null ? HeartToast.RowW + 8 : 0) - (tx + nameW + 26);
        while (f.Measure(title) > room && title.Contains(' ')) title = title[..title.LastIndexOf(' ')];
        if (title.EndsWith(" of") || title.EndsWith(" from")) title = title[..title.LastIndexOf(' ')];
        f.Draw(sb, title, new Vector2(tx + nameW + 26, box.Y + 9), Gfx.TextMid);
        if (_who.Hearts is { } hearts) HeartToast.DrawRow(sb, right - HeartToast.RowW, box.Y + 9, hearts(), _who.Love);
        Ui.Rule(sb, tx, box.Y + 20, right - tx);
        for (int i = 0; i < 3; i++) sb.Fill(new Rectangle(right - (i + 1) / 2 - 1, box.Y + 19 + i, 1 + i % 2 * 2, 1), Hex(0xC9963E));

        // Their words.
        var page = _pages[_page];
        int left = (int)_typed;
        for (int i = 0; i < page.Rows.Count && left > 0; i++)
        {
            string row = page.Rows[i];
            string part = left >= row.Length ? row : row[..left];
            f.Draw(sb, part, new Vector2(tx, box.Y + 26 + i * LineStep), Gfx.TextDark);
            left -= row.Length + 1;   // and the space the line was broken at
        }

        if (OptionsUp)
        {
            for (int i = 0; i < _options.Count; i++) DrawOption(sb, i, box.Y - Box.Y);
        }
        else if (Asking)
        {
            for (int i = 0; i < _replies.Count; i++) DrawReply(sb, i);
        }
        else if (!Typing && !Uttering)
        {
            // More to come: a little arrow, bobbing.
            int ax = right - 8, ay = box.Bottom - 17 + (int)MathF.Round(MathF.Sin(_t * 6));
            sb.KeyCap(new Vector2(ax - 13, box.Bottom - 20), "E");
            for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(ax + i, ay + i, 7 - 2 * i, 1), Hex(0xB0402E));
        }
        if (scene && !Finished)
        {
            string skip = PadMap.Words("Esc  skip");
            f.DrawOutlined(sb, skip, new Vector2(vw - 8 - f.Measure(skip), 6), Hex(0xB9AE94) * k, Color.Black * (0.8f * k));
        }
    }

    void DrawOption(SpriteBatch sb, int i, int down)
    {
        var f = Gfx.Font;
        var r = OptionRect(i);
        bool sel = i == _sel;
        r.Y += down - (sel ? 1 : 0);
        Plaque(sb, r, sel, 1);
        DrawSign(sb, _options[i].Pick, r.X + 5, r.Y + 3, sel);
        if (sel || !Tight) f.Draw(sb, _options[i].Label, new Vector2(r.X + 18, r.Y + 4), sel ? Hex(0x3A2010) : Gfx.TextDark);
    }

    /// <summary>A little wooden plaque, lit when it's the one.</summary>
    public static void Plaque(SpriteBatch sb, Rectangle r, bool lit, float a)
    {
        sb.Fill(new Rectangle(r.X + 1, r.Y + 2, r.Width, r.Height), Color.Black * (0.18f * a));
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x4A2E1A) * a);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x4A2E1A) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), (lit ? Hex(0xF2C45E) : Hex(0xDDBE88)) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), (lit ? Hex(0xFFEBB0) : Hex(0xF0DAB0)) * a);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), (lit ? Hex(0xC98A2E) : Hex(0xB8935C)) * a);
    }

    /// <summary>The little picture on a choice: a speech bubble, a coin, a basket, a deed, a present, a heart, boots, sticks, a door.</summary>
    static void DrawSign(SpriteBatch sb, TalkChoice c, int x, int y, bool lit)
    {
        void P(int px, int py, int w, int h, uint col) => sb.Fill(new Rectangle(x + px, y + py, w, h), Hex(col));
        switch (c)
        {
            case TalkChoice.Chat:
                P(1, 0, 7, 6, 0x4A2E1A); P(0, 1, 9, 4, 0x4A2E1A); P(2, 6, 2, 2, 0x4A2E1A);
                P(1, 1, 7, 4, 0xFFF8E6);
                P(2, 2, 1, 1, 0xB0402E); P(4, 2, 1, 1, 0xB0402E); P(6, 2, 1, 1, 0xB0402E);
                break;
            case TalkChoice.Buy:
                P(2, 0, 5, 9, 0x6A4412); P(1, 1, 7, 7, 0x6A4412); P(0, 2, 9, 5, 0x6A4412);
                P(2, 1, 5, 7, 0xF2C14E); P(1, 2, 7, 5, 0xF2C14E);
                P(2, 1, 3, 1, 0xFFF0B0); P(1, 2, 1, 3, 0xFFF0B0); P(4, 3, 1, 3, 0xB07A20);
                break;
            case TalkChoice.Sell:
                P(2, 0, 5, 1, 0x6A4224); P(1, 1, 1, 2, 0x6A4224); P(7, 1, 1, 2, 0x6A4224);
                P(0, 3, 9, 6, 0x6A4224); P(1, 4, 7, 4, 0xC8904A);
                P(1, 5, 7, 1, 0x9A6630); P(2, 4, 1, 4, 0xE0B070); P(5, 4, 1, 4, 0xE0B070);
                P(3, 1, 2, 2, 0xD84A34); P(5, 2, 1, 1, 0x5E9A42);
                break;
            case TalkChoice.Give:
                // A box with a ribbon.
                P(0, 2, 9, 3, 0x5A1A16); P(1, 4, 7, 5, 0x5A1A16);
                P(1, 3, 7, 1, 0xE86A4E); P(2, 5, 5, 3, 0xC8402E); P(4, 3, 1, 5, 0xF8D878);
                P(2, 0, 2, 2, 0xE0A83A); P(5, 0, 2, 2, 0xE0A83A); P(4, 1, 1, 1, 0xF8D878);
                break;
            case TalkChoice.Along:
                // A heart: she'd like you to come along.
                P(1, 0, 3, 1, 0x6A1412); P(5, 0, 3, 1, 0x6A1412); P(0, 1, 9, 4, 0x6A1412); P(1, 5, 7, 1, 0x6A1412); P(2, 6, 5, 1, 0x6A1412); P(3, 7, 3, 1, 0x6A1412); P(4, 8, 1, 1, 0x6A1412);
                P(1, 1, 3, 3, 0xE8503C); P(5, 1, 3, 3, 0xE8503C); P(4, 2, 1, 4, 0xD9402F); P(2, 4, 5, 1, 0xD9402F); P(3, 5, 3, 1, 0xC03028); P(4, 6, 1, 1, 0xC03028);
                P(2, 1, 1, 1, 0xFFB8A0);
                break;
            case TalkChoice.Visit:
                // A pair of boots: a friend would like your company.
                P(1, 0, 3, 7, 0x3A2010); P(0, 5, 4, 4, 0x3A2010); P(5, 0, 4, 7, 0x3A2010); P(4, 5, 5, 4, 0x3A2010);
                P(2, 1, 1, 5, 0xA8713F); P(1, 6, 2, 2, 0xA8713F); P(6, 1, 2, 5, 0xC08850); P(5, 6, 3, 2, 0xC08850);
                P(1, 1, 3, 1, 0xE8CFA0); P(6, 1, 2, 1, 0xE8CFA0); P(5, 6, 1, 1, 0xE0B47C);
                break;
            case TalkChoice.Song:
                // Two notes, joined.
                P(2, 0, 7, 3, 0x2A1A3A); P(2, 0, 3, 8, 0x2A1A3A); P(6, 0, 3, 8, 0x2A1A3A); P(0, 5, 4, 4, 0x2A1A3A); P(4, 5, 4, 4, 0x2A1A3A);
                P(3, 1, 5, 1, 0xB48AF0); P(3, 1, 1, 6, 0xB48AF0); P(7, 1, 1, 6, 0xB48AF0); P(1, 6, 2, 2, 0xD8B8FF); P(5, 6, 2, 2, 0xD8B8FF);
                break;
            case TalkChoice.Lesson:
                // Two practice sticks, crossed.
                for (int i = 0; i < 9; i++) { P(i, i, 1, 1, 0x4A2E1A); P(8 - i, i, 1, 1, 0x4A2E1A); }
                for (int i = 0; i < 8; i++) { P(i + 1, i, 1, 1, 0xD8A868); P(7 - i, i, 1, 1, 0xF0CC94); }
                P(0, 7, 2, 2, 0xB0402E); P(7, 7, 2, 2, 0xB0402E);
                break;
            case TalkChoice.Quest or TalkChoice.Errand:
            {
                // What's to be seen over their head as well: a "!", or somebody's parcel.
                var mark = Sprites.QuestMark(c == TalkChoice.Quest ? QuestSign.Offer : QuestSign.Errand);
                sb.Draw(mark, new Vector2(x + 5 - (mark.Width + 1) / 2, y - 1), Color.White);
                break;
            }
            case TalkChoice.Asked:
                // The note, with a pin in it.
                P(1, 1, 7, 8, 0x6A4224); P(2, 2, 5, 6, 0xFFF3D6); P(3, 4, 3, 1, 0xA8875A); P(3, 6, 2, 1, 0xA8875A);
                P(3, 0, 3, 2, 0x7A1A1C); P(4, 0, 1, 1, 0xF07A60);
                break;
            case TalkChoice.Done:
                // Ticked off.
                for (int i = 0; i < 3; i++) P(i, 4 + i, 3, 3, 0x24451C);
                for (int i = 0; i < 6; i++) P(2 + i, 6 - i, 3, 3, 0x24451C);
                for (int i = 0; i < 3; i++) P(1 + i, 5 + i, 1, 1, 0x8FE06A);
                for (int i = 0; i < 5; i++) P(3 + i, 7 - i, 1, 1, 0x8FE06A);
                break;
            case TalkChoice.Works:
                // A little fountain.
                P(1, 6, 8, 3, 0x5A5560); P(2, 6, 6, 1, 0x7CC4F0); P(2, 7, 6, 1, 0xB4AEB4); P(4, 2, 1, 4, 0xD8D3D2); P(5, 2, 1, 4, 0x8C8590);
                P(4, 0, 2, 1, 0xDFF4FF); P(2, 2, 1, 3, 0x9AD4F6); P(7, 2, 1, 3, 0x9AD4F6); P(3, 1, 1, 1, 0xDFF4FF); P(6, 1, 1, 1, 0xDFF4FF);
                break;
            case TalkChoice.AskHer:
                // A red rose.
                P(2, 0, 5, 1, 0x6A1412); P(1, 1, 7, 3, 0x6A1412); P(2, 4, 5, 1, 0x6A1412); P(2, 1, 5, 3, 0xD9402F); P(3, 1, 3, 1, 0xF07A60); P(4, 2, 2, 1, 0x8E1E1A); P(3, 3, 1, 1, 0x8E1E1A);
                P(4, 5, 1, 4, 0x2F6A2A); P(5, 6, 3, 1, 0x4FA334); P(1, 7, 3, 1, 0x4FA334); P(6, 5, 1, 1, 0x4FA334);
                break;
            case TalkChoice.Us:
                // Two hearts, one leaning on the other.
                P(0, 2, 6, 3, 0x6A1412); P(1, 5, 4, 1, 0x6A1412); P(2, 6, 2, 1, 0x6A1412); P(1, 2, 1, 2, 0xF07A60); P(2, 3, 3, 2, 0xD9402F); P(4, 2, 1, 1, 0xD9402F); P(3, 2, 1, 1, 0x6A1412);
                P(4, 3, 5, 3, 0x6A1412); P(5, 6, 3, 1, 0x6A1412); P(6, 7, 1, 1, 0x6A1412); P(5, 4, 3, 2, 0xF2935C); P(6, 6, 1, 1, 0xF2935C); P(6, 3, 1, 1, 0x4A0E0C); P(5, 4, 1, 1, 0xFFD0A8);
                break;
            case TalkChoice.Evening:
                // A candle, burning.
                P(2, 4, 5, 4, 0x8A7A5A); P(3, 4, 3, 4, 0xFFF3D6); P(1, 8, 7, 1, 0x5A3A20); P(4, 0, 1, 1, 0xFFC860); P(3, 1, 3, 2, 0xFFA83A); P(4, 1, 1, 2, 0xFFF3B0); P(4, 3, 1, 1, 0x3A2010);
                break;
            case TalkChoice.Sorry:
                // A heart with a plaster on it.
                P(1, 0, 3, 1, 0x6A1412); P(5, 0, 3, 1, 0x6A1412); P(0, 1, 9, 4, 0x6A1412); P(1, 5, 7, 1, 0x6A1412); P(2, 6, 5, 1, 0x6A1412); P(3, 7, 3, 1, 0x6A1412); P(4, 8, 1, 1, 0x6A1412);
                P(1, 1, 3, 3, 0xB8686A); P(5, 1, 3, 3, 0xB8686A); P(4, 2, 1, 4, 0xA85658); P(2, 4, 5, 1, 0xA85658); P(3, 5, 3, 1, 0x984A4C);
                P(1, 3, 7, 2, 0xF2DDB4); P(3, 3, 3, 2, 0xFFF3DC); P(4, 3, 1, 1, 0xC9A878);
                break;
            case TalkChoice.Travel:
                // A suitcase with a heart on it.
                P(3, 0, 3, 1, 0x4A2A16); P(3, 1, 1, 1, 0x4A2A16); P(5, 1, 1, 1, 0x4A2A16); P(0, 2, 9, 7, 0x4A2A16); P(1, 3, 7, 5, 0xB07840); P(1, 3, 7, 1, 0xD8A468);
                P(3, 4, 1, 1, 0xE0503C); P(5, 4, 1, 1, 0xE0503C); P(3, 5, 3, 1, 0xE0503C); P(4, 6, 1, 1, 0xE0503C); P(1, 5, 1, 1, 0xFFE08A); P(7, 5, 1, 1, 0xFFE08A);
                break;
            case TalkChoice.Pastime:
                // An hourglass.
                P(1, 0, 7, 1, 0x5A3A20); P(1, 8, 7, 1, 0x5A3A20); P(2, 1, 5, 2, 0xBFE0EE); P(3, 3, 3, 1, 0xBFE0EE); P(4, 4, 1, 1, 0xF2C14E); P(3, 5, 3, 1, 0xBFE0EE); P(2, 6, 5, 2, 0xBFE0EE);
                P(3, 2, 3, 1, 0xF2C14E); P(4, 3, 1, 1, 0xF2C14E); P(2, 7, 5, 1, 0xF2C14E); P(3, 6, 3, 1, 0xF2C14E);
                break;
            case TalkChoice.Land:
                P(1, 0, 7, 9, 0x6A4224); P(2, 1, 5, 7, 0xFFF3D6); P(3, 2, 3, 1, 0xA8875A); P(3, 4, 3, 1, 0xA8875A);
                P(5, 6, 2, 2, 0xC8382E);
                break;
            default:
                // A door left ajar.
                P(1, 0, 7, 9, 0x4A2E1A); P(2, 1, 5, 8, 0x2A1A12); P(2, 1, 3, 8, 0xA8713F); P(4, 5, 1, 1, 0xF2C14E);
                break;
        }
    }
}
