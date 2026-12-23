using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The farmer's side of a talk: their own face in a frame at the right, what there is to say on plaques beside it, and
/// the words they pick said out loud before the other one answers.
/// </summary>
public sealed partial class TalkBox
{
    /// <summary>Something the farmer can say.</summary>
    public sealed record Line(string Text)
    {
        /// <summary>What it's about: its picture. (An answer to a question has none.)</summary>
        public Subject? About { get; init; }
        /// <summary>It's never been talked about.</summary>
        public bool New { get; init; }
        /// <summary>It has been, and it isn't one for every day either.</summary>
        public bool Old { get; init; }
        /// <summary>The way out of the talk.</summary>
        public bool Leaves { get; init; }
        /// <summary>The face the farmer makes over it.</summary>
        public Mood Mood { get; init; }
        /// <summary>It's done, and not said: "(Laugh.)".</summary>
        public bool Deed => Text.StartsWith('(');
    }

    LiveFace? _me;
    float _meVoice, _meShow;
    bool _meIn;
    string _tab = "", _tabMore = "";
    bool _tabNew;

    // What they're saying just now, or have just said.
    Line? _mine;
    List<string> _mineRows = new();
    float _mineT, _mineTyped, _mineRest, _mineFade;
    Action? _then;

    /// <summary>The farmer joins in: their face comes in at the right.</summary>
    public void Together(LiveFace me, float voice)
    {
        (_me, _meVoice, _meIn, _mine, _then) = (me, voice, true, null, null);
        me.Feel(Mood.Calm);
    }

    /// <summary>And goes again, with whatever there was to say.</summary>
    public void Apart()
    {
        (_meIn, _mine, _then) = (false, null, null);
        _replies.Clear();
        _sel = 0;
    }

    /// <summary>The farmer is part of the talk.</summary>
    public bool TwoOfUs => _meIn;

    /// <summary>
    /// What there is to say once the other one has finished; on a tab over it, how much of theirs has been heard, and
    /// how much more they'd tell today (with a star, if they would).
    /// </summary>
    public void Speak(IEnumerable<Line> lines, string tab = "", int left = 0, string more = "")
    {
        _replies.Clear();
        _replies.AddRange(lines);
        (_sel, _askT, _tab, _tabNew, _tabMore) = (0, 0, tab, left > 0, more);
    }

    /// <summary>The lines there are to pick from.</summary>
    public IReadOnlyList<Line> Sayable => _replies;

    /// <summary>The farmer says it (or does it), and then something comes of it.</summary>
    public void Utter(Line line, Action then)
    {
        _replies.Clear();
        (_mine, _then, _mineT, _mineTyped, _mineRest, _mineFade) = (line, then, 0, 0, 0, 1);
        _mineRows = Gfx.Font.Wrap(line.Text, Math.Min(250, MeFrame.X - 40));
        if (line.Deed) _me?.React(line.Mood == Mood.Calm ? Mood.Happy : line.Mood, 1.8f);
        else _me?.Feel(line.Mood);
    }

    /// <summary>The farmer is talking.</summary>
    public bool Uttering => _then != null;

    /// <summary>No need to hear them out.</summary>
    public void HurryUp()
    {
        if (_mine == null || _then == null) return;
        _mineTyped = _mine.Text.Length;
        _mineRest = 0.3f;
    }

    void UpdateMine(float dt, Action<float> babble)
    {
        _meShow = Math.Clamp(_meShow + (_meIn ? dt / 0.3f : -dt / 0.2f), 0, 1);
        if (_me is not { } me) return;
        if (!_meIn && _meShow <= 0)
        {
            _me = null;
            return;
        }
        bool talking = false;
        if (_then != null && _mine is { } line)
        {
            _mineT += dt;
            if (_mineT > 0.12f)
            {
                string text = line.Text;
                int before = (int)_mineTyped;
                _mineTyped = Math.Min(text.Length, _mineTyped + dt * 58);
                int now = (int)_mineTyped;
                talking = now < text.Length && !line.Deed;
                if (talking)
                {
                    if (now / 2 != before / 2 && char.IsLetter(text[now])) babble(_meVoice + (now * 5 % 5 - 2) * 0.035f);
                    me.Say(Speech.LipsFor(text, now));
                }
                for (int i = before; i < now; i++) if (text[i] == '?') me.Tilt();
                if (now >= text.Length) _mineRest += dt;
                if (_mineRest > 0.28f)
                {
                    var then = _then;
                    _then = null;
                    then();
                }
            }
        }
        // (Their words stay up beside them while the first of the answer comes.)
        else if (Asking || _page > 0 || Finished) _mineFade = Math.Max(0, _mineFade - dt / 0.25f);
        me.Update(dt, talking);
    }

    /// <summary>The other one's mood, on the farmer's face: laughter's catching, and so is a sad story.</summary>
    public void Listen(Mood theirs) => _me?.Feel(theirs switch
    {
        Mood.Laugh => Mood.Happy,
        Mood.Happy => Mood.Happy,
        Mood.Sad => Mood.Sad,
        Mood.Surprised => Mood.Surprised,
        Mood.Cross => Mood.Surprised,
        Mood.Shy => Mood.Happy,
        _ => Mood.Calm,
    });

    // ───────────────────────── Where it is ─────────────────────────

    /// <summary>The farmer's face is as big as the other one's where there's room for it.</summary>
    static int MeZoom => HighmeadowGame.ViewH >= 330 ? 2 : 1;

    /// <summary>The frame round the farmer's face, over the right end of the box.</summary>
    static Rectangle MeFrame
    {
        get
        {
            int z = MeZoom, w = Sprites.BustW * z + 2 * Sprites.FrameEdge, h = Sprites.BustH * z + 2 * Sprites.FrameEdge;
            return new Rectangle(HighmeadowGame.ViewW - 10 - w, Box.Y - 10 - h, w, h);
        }
    }

    /// <summary>Whether a line fits its plaque even on the smallest screen, 480 wide.</summary>
    public static bool Fits(string line, bool star) =>
        Gfx.Font.Measure(line) + (star ? 46 : 32) <= 480 - 10 - (Sprites.BustW + 2 * Sprites.FrameEdge) - 8 - 12;

    // ───────────────────────── Drawing ─────────────────────────

    void DrawMine(SpriteBatch sb, float show)
    {
        if (_me is not { } me || _meShow <= 0) return;
        float k = Smooth(_meShow) * show;
        var r = MeFrame;
        r.X += (int)MathF.Round((1 - k) * (r.Width + 20));
        sb.Draw(Gfx.Glow, new Rectangle(r.X - 10, r.Y - 4, r.Width + 20, r.Height + 14), Color.Black * (0.35f * k));
        me.Draw(sb, r.X + Sprites.FrameEdge, r.Y + Sprites.FrameEdge, MeZoom);
        sb.Draw(Sprites.PortraitFrame(MeZoom), new Vector2(r.X, r.Y), Color.White);
        DrawWords(sb, r);
        if (Asking && _tab.Length > 0) DrawTab(sb);
    }

    /// <summary>What the farmer says, on a slip of paper with its corner towards their mouth.</summary>
    void DrawWords(SpriteBatch sb, Rectangle frame)
    {
        if (_mine is not { } line || _mineFade <= 0 || _mineRows.Count == 0) return;
        var f = Gfx.Font;
        float a = _mineFade, pop = Smooth(Math.Clamp(_mineT / 0.14f, 0, 1));
        int w = _mineRows.Max(x => f.Measure(x)) + 20, h = 13 + _mineRows.Count * LineStep;
        int y = frame.Y + (int)(frame.Height * 0.66f) - h / 2, right = frame.X - 9;
        int ww = (int)(w * (0.5f + 0.5f * pop)), hh = (int)(h * (0.6f + 0.4f * pop));
        var r = new Rectangle(right - ww, y + (h - hh) / 2, ww, hh);
        Color ink = Hex(0x4A2E1A) * a, paper = Hex(0xFFF6DE) * a;
        sb.Fill(new Rectangle(r.X + 1, r.Y + 3, r.Width, r.Height), Color.Black * (0.22f * a));
        // The slip, its corners cut, and its tail.
        sb.Fill(new Rectangle(r.X + 2, r.Y, r.Width - 4, r.Height), ink);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), ink);
        sb.Fill(new Rectangle(r.X, r.Y + 2, r.Width, r.Height - 4), ink);
        int ty = r.Center.Y - 4;
        for (int i = 0; i < 7; i++) sb.Fill(new Rectangle(r.Right - 1 + i, ty + i / 2, 1, 9 - i), ink);
        sb.Fill(new Rectangle(r.X + 2, r.Y + 1, r.Width - 4, r.Height - 2), paper);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 2, r.Width - 2, r.Height - 4), paper);
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(r.Right - 1 + i, ty + 1 + i / 2, 1, 7 - i), paper);
        sb.Fill(new Rectangle(r.X + 3, r.Bottom - 2, r.Width - 6, 1), Hex(0xE2CDA0) * a);
        if (pop < 1) return;
        int left = (int)_mineTyped;
        for (int i = 0; i < _mineRows.Count && left > 0; i++)
        {
            string row = _mineRows[i];
            f.Draw(sb, left >= row.Length ? row : row[..left], new Vector2(r.X + 10, r.Y + 8 + i * LineStep), (line.Deed ? Gfx.TextMid : Gfx.TextDark) * a);
            left -= row.Length + 1;
        }
    }

    /// <summary>How much of what they have to tell has been heard, on a little tab over the plaques, with a star and how much is new today.</summary>
    void DrawTab(SpriteBatch sb)
    {
        var f = Gfx.Font;
        float a = Math.Clamp((_askT - 0.15f) / 0.3f, 0, 1);
        if (a <= 0) return;
        int moreW = _tabMore.Length == 0 ? 0 : f.Measure(_tabMore) + (_tabNew ? 21 : 11);
        int w = f.Measure(_tab) + 14 + moreW, y = ReplyRect(0).Y - 15;
        var r = new Rectangle(MeFrame.X - 8 - w, y, w, 12);
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x2B1A12) * (0.92f * a));
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x2B1A12) * (0.92f * a));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0x54321C) * (0.92f * a));
        f.Draw(sb, _tab, new Vector2(r.X + 7, r.Y + 3), Hex(0xF2D49A) * a);
        if (moreW == 0) return;
        int x = r.X + 7 + f.Measure(_tab) + 5;
        sb.Fill(new Rectangle(x, r.Y + 3, 1, 6), Hex(0x8A5C36) * a);
        x += 5;
        if (_tabNew)
        {
            sb.Draw(Sprites.NewStar, new Vector2(x, r.Y + 1), Color.White * a);
            x += 11;
        }
        f.Draw(sb, _tabMore, new Vector2(x, r.Y + 3), (_tabNew ? Hex(0xFFE9A8) : Hex(0xC9A070)) * a);
    }

    /// <summary>One of the things to say, on a wooden plaque: its picture, the words, and a star if it's new.</summary>
    void DrawReply(SpriteBatch sb, int i)
    {
        var f = Gfx.Font;
        var r = ReplyRect(i);
        var line = _replies[i];
        bool sel = i == _sel;
        float a = Math.Clamp((_askT - i * 0.06f) / 0.18f, 0, 1);
        if (a <= 0) return;
        if (sel) r.X -= 4;
        // (It stands out over a picture, dark or light.)
        sb.Fill(new Rectangle(r.X - 1, r.Y + 1, r.Width + 2, r.Height + 2), Color.Black * (0.28f * a));
        Plaque(sb, r, sel, a);
        int x = r.X + 7, y = r.Y + 4;
        if (line.Leaves) DrawSign(sb, TalkChoice.Close, x + 1, y + 1, sel);
        else sb.Draw(line.Deed ? Sprites.DeedSign : line.About == Subject.Heart && _who is not { Love: true } ? Sprites.CloverSign : Sprites.SubjectSign(line.About ?? Subject.Talk), new Vector2(x, y), Color.White * a);
        var ink = sel ? Hex(0x3A2010) : line.Old || line.Leaves ? Gfx.TextMid : Gfx.TextDark;
        f.Draw(sb, line.Text, new Vector2(r.X + 23, r.Y + 6), ink * a);
        if (!line.New) return;
        // The star twinkles, each in its own time.
        float beat = MathF.Sin(_t * 2.6f + i * 1.7f);
        var at = new Vector2(r.Right - 14, r.Y + 4 - (beat > 0.75f ? 1 : 0));
        sb.Draw(Sprites.NewStar, at, Color.White * a);
        if (beat > 0.86f) sb.Fill(new Rectangle((int)at.X + 6, (int)at.Y + 1, 1, 1), Color.White * a);
    }
}
