using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The Quests tab. Down the left the nine who ask, each with how many of their thirty are done; and over the pack lies a
/// letter from whoever is picked out: their seal on it, what's to be earned with every sixth, what they want just now with
/// boxes to tick, where to look for it and what it pays, and everything that's been done for them.
/// </summary>
public sealed partial class Backpack
{
    readonly List<Villager> _givers = new();
    /// <summary>How far the letter has come in from the right, 0 to 1, and whose it is.</summary>
    float _letterT;
    int _letterOf = -1;
    /// <summary>How long the writing on it is, and how far it's scrolled, in rows (and where it's drawn, gliding after it).</summary>
    int _letterHigh, _letterScroll;
    float _letterScrollF;
    /// <summary>The page has just been turned to: whoever's waiting for the farmer is picked out.</summary>
    bool _pickGiver = true;
    Rectangle _followBox;
    (string Name, string Text, int X, int Y)? _prizeTip;

    const int LetterW = 214, LetterHead = 61;

    static Rectangle LetterBox
    {
        get
        {
            var inside = Inside;
            int y = inside.Y + 3;
            return new Rectangle(inside.X + JourneyListW + 10, y, LetterW, Math.Min(216, HighmeadowGame.ViewH - 18 - y));
        }
    }

    static Rectangle LetterText
    {
        get
        {
            var r = LetterBox;
            return new Rectangle(r.X + 11, r.Y + LetterHead, r.Width - 25, r.Height - LetterHead - 7);
        }
    }

    bool LetterLies => _tab == Tab.Quests && _chest == null && _letterT > 0;

    void UpdateQuests(GameState s, float dt)
    {
        if (_givers.Count == 0 || _pickGiver)
        {
            _givers.Clear();
            _givers.AddRange(Quests.Givers(s));
            foreach (var g in _givers) Prepaint.Farmer(VillagerDb.LookOf(g));
        }
        if (_givers.Count == 0) return;
        int was = _listSel;
        if (_pickGiver)
        {
            _pickGiver = false;
            // Whoever has everything they asked for, or else whose quest has been on the way longest.
            int first = _givers.FindIndex(v => Quests.Ready(s, v));
            if (first < 0 && Quests.Active(s) is [var a, ..]) first = _givers.IndexOf(a.Who);
            _listSel = was = Math.Max(0, first);
        }
        if (In.MenuUp) _listSel = (_listSel + _givers.Count - 1) % _givers.Count;
        if (In.MenuDown) _listSel = (_listSel + 1) % _givers.Count;
        for (int i = 0; i < _givers.Count; i++)
            if (In.LeftPressed && JourneyRow(i).Contains(In.Mouse)) _listSel = i;
        _listSel = Math.Clamp(_listSel, 0, _givers.Count - 1);
        var who = _givers[_listSel];
        if (_letterOf != who.Id)
        {
            _letterOf = who.Id;
            _letterT = 0;
            _letterScroll = 0;
            _letterScrollF = 0;
            if (_openT >= 1) Sfx("page", 0.5f);
        }
        if (_openT >= 1 && _closeT <= 0) _letterT = Math.Min(1, _letterT + dt / 0.24f);

        int most = Math.Max(0, (_letterHigh - LetterText.Height + QuestPaper.Row - 1) / QuestPaper.Row);
        if (In.Wheel != 0) _letterScroll -= In.Wheel * 2;
        if (In.Pressed(Keys.PageDown)) _letterScroll += 5;
        if (In.Pressed(Keys.PageUp)) _letterScroll -= 5;
        _letterScroll = Math.Clamp(_letterScroll, 0, most);
        Scroller.Ease(ref _letterScrollF, _letterScroll, dt);

        // Whether it's on the list at the side of the screen.
        if (who.Bond.Quest is { } run && (In.Confirm || In.LeftPressed && LetterText.Contains(In.Mouse) && _followBox.Contains(In.Mouse)))
        {
            run.Followed = !run.Followed;
            var others = Quests.Active(s).Where(a => a.Run != run && a.Run.Followed).ToList();
            if (run.Followed && others.Count >= Quests.FollowedAtOnce) others[0].Run.Followed = false;
            Sfx("select", 0.7f);
        }
    }

    void DrawQuests(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var inside = Inside;
        f.Draw(sb, "Who wants what", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);
        for (int i = 0; i < _givers.Count; i++)
        {
            var v = _givers[i];
            var r = JourneyRow(i);
            bool met = Met(s, v);
            if (i == _listSel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
            }
            else if (r.Contains(In.Mouse)) sb.Fill(r, PageShade * 0.6f);
            sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(v)), new Vector2(r.X + 1, r.Y), new Rectangle(0, 0, Sprites.FarmerW, 17), met ? Color.White : Hex(0x5A4A3C));
            f.Draw(sb, Short(v.Name, JourneyListW - 32), new Vector2(r.X + 20, r.Y), met ? Gfx.TextDark : InkFaint);
            // How many of the thirty, in their wax.
            int done = Quests.Done(v), wide = 42;
            var bar = new Rectangle(r.X + 20, r.Y + 11, wide, 3);
            sb.Fill(bar, Hex(0xCDB78A));
            sb.Fill(new Rectangle(bar.X, bar.Y, wide * done / Quests.Each, 3), Sprites.WaxOf(v.Folk!));
            sb.Fill(new Rectangle(bar.X, bar.Y, wide * done / Quests.Each, 1), Color.White * 0.35f);
            string n = done.ToString();
            f.Draw(sb, n, new Vector2(bar.Right + 4, r.Y + 9), done == Quests.Each ? BossRed : InkFaint);
            var sign = Quests.Ready(s, v) ? QuestSign.Ready : Quests.Errands(s, v).Count > 0 ? QuestSign.Errand : Quests.Offer(s, v) != null ? QuestSign.Offer : QuestSign.None;
            if (sign != QuestSign.None)
            {
                var mark = Sprites.QuestMark(sign);
                int hop = sign == QuestSign.Ready && MathF.Sin(time * 5) > 0.6f ? 1 : 0;
                sb.Draw(mark, new Vector2(r.Right - 7 - mark.Width / 2, r.Y + 3 - hop), Color.White);
            }
            else if (v.Bond.Quest != null) f.Draw(sb, "...", new Vector2(r.Right - 12, r.Y + 1), InkFaint);
        }
        int all = _givers.Sum(Quests.Done);
        f.Draw(sb, $"{all} of {Quests.Each * Quests.Folk.Length} done", new Vector2(inside.X + 6, inside.Bottom - 12), InkFaint);
    }

    /// <summary>The letter, over the pack and out past its side.</summary>
    void DrawLetter(SpriteBatch sb, GameState s, float time)
    {
        if (!LetterLies || _closeT > 0 || _listSel >= _givers.Count) return;
        var f = Ui.Font;
        var v = _givers[_listSel];
        float k = 1 - MathF.Pow(1 - _letterT, 3);
        var r = LetterBox;
        int aside = (int)MathF.Round((1 - k) * 46);
        r.X += aside;
        QuestPaper.Sheet(sb, r, k);
        _prizeTip = null;

        // Whose it is, and how far the farmer has got with them.
        int x = r.X + 11, y = r.Y + 7;
        if (Lettering.Knows(v.Name)) Lettering.Draw(sb, v.Name, new Vector2(x, y + 14), Lettering.Fit(v.Name, 110, 16), Lettering.Brown, k);
        else f.Draw(sb, v.Name, new Vector2(x, y + 1), Ink * k, 2);
        string count = $"{Quests.Done(v)} of {Quests.Each}";
        f.Draw(sb, count, new Vector2(r.Right - 42 - f.Measure(count), y + 7), InkFaint * k);
        DrawLadder(sb, v, r.X + 13, r.Y + 28, time, k);
        for (int i = 0; i < r.Width - 24; i += 4) sb.Fill(new Rectangle(r.X + 12 + i, r.Y + LetterHead - 5, 2, 1), Hex(0xC9AE7C) * k);
        sb.Draw(Sprites.Seal(v.Folk!), new Vector2(r.Right - 31, r.Y - 9), Color.White * k);

        // What it's about just now, and what has been done.
        var text = LetterText;
        text.X += aside;
        Scroller.BeginClip(sb, new Rectangle(text.X - 1, text.Y - 2, text.Width + 4, text.Height + 3));
        _followBox = Rectangle.Empty;
        _letterHigh = Letter(sb, s, v, text.X, text.Y - (int)MathF.Round(_letterScrollF * QuestPaper.Row), text.Width, time, k);
        Scroller.EndClip(sb);
        Scroller.Bar(sb, new Rectangle(r.Right - 9, text.Y, 3, text.Height), _letterScrollF, text.Height / QuestPaper.Row, (_letterHigh + QuestPaper.Row - 1) / QuestPaper.Row, false, k);
        if (_prizeTip is { } tip) DrawPrizeTip(sb, tip.Name, tip.Text, tip.X, tip.Y);
    }

    /// <summary>Thirty little boxes in five groups, filled with their wax as they're done; and over the last of each group what it brings.</summary>
    void DrawLadder(SpriteBatch sb, Villager v, int x, int y, float time, float a)
    {
        var quests = Quests.Of(v.Folk);
        var wax = Sprites.WaxOf(v.Folk!);
        for (int i = 0; i < quests.Count; i++)
        {
            int px = x + i / 6 * 39 + i % 6 * 5, high = i % 6 == 5 ? 7 : 5;
            bool done = Quests.IsDone(v, quests[i]), on = v.Bond.Quest?.Id == quests[i].Id;
            var box = new Rectangle(px, y + 24 - high, 4, high);
            sb.Fill(box, (done ? wax.Mul(0.55f) : Hex(0xA88C62)) * a);
            sb.Fill(new Rectangle(box.X + 1, box.Y + 1, 2, high - 2), (done ? wax : on ? Color.Lerp(Hex(0xF2C14E), Hex(0xFFF0B8), 0.5f + 0.5f * MathF.Sin(time * 4)) : Hex(0xF4E6C4)) * a);
        }
        for (int g = 0; g < 5; g++)
        {
            var q = quests[g * 6 + 5];
            var pay = Quests.PayFor(q);
            bool done = Quests.IsDone(v, q);
            var cell = new Rectangle(x + g * 39 + 19, y - 1, 16, 16);
            var tint = (done ? Color.White : new Color(96, 70, 50) * 0.62f) * a;
            if (done) sb.Draw(Gfx.Glow, new Rectangle(cell.X - 5, cell.Y - 5, 26, 26), Hex(0xF2C14E) * (0.4f * a));
            if (pay.Treasure is { } t) sb.Draw(QuestPaper.Picture(t), new Vector2(cell.X, cell.Y), tint);
            else if (pay.Level)
            {
                // A whole level: up it goes.
                var (edge, face) = done ? (Hex(0x7A4412), Hex(0xF2C14E)) : (Hex(0x8C7458) * 0.8f, Hex(0xB49C74) * 0.8f);
                for (int i = 0; i < 6; i++) sb.Fill(new Rectangle(cell.X + 7 - i, cell.Y + 2 + i, 2 + 2 * i, 1), edge * a);
                sb.Fill(new Rectangle(cell.X + 5, cell.Y + 8, 6, 6), edge * a);
                for (int i = 1; i < 5; i++) sb.Fill(new Rectangle(cell.X + 8 - i, cell.Y + 2 + i, 2 * i, 1), face * a);
                sb.Fill(new Rectangle(cell.X + 6, cell.Y + 7, 4, 6), face * a);
            }
            else sb.Draw(Sprites.NewStar, new Vector2(cell.X + 4, cell.Y + 4), tint);
            if (!In.MouseInView || !new Rectangle(cell.X - 2, cell.Y - 2, 20, 27).Contains(In.Mouse)) continue;
            string what = pay.Treasure is { } own ? QuestPaper.NameOf(own) : pay.Level ? "A whole level" : "A skill point";
            string tells = done ? "Yours." : $"For the {Nth[g]} of them.";
            if (pay.Treasure is { } it) tells = QuestPaper.Does(it) + (done ? "" : " " + tells);
            if (pay.Title is { } title) tells += done ? "" : $" And they'll call you {title}.";
            _prizeTip = (what, tells, cell.Center.X, cell.Bottom + 10);
        }
    }

    static readonly string[] Nth = { "sixth", "twelfth", "eighteenth", "twenty-fourth", "thirtieth" };

    static void DrawPrizeTip(SpriteBatch sb, string name, string text, int midX, int y)
    {
        var f = Ui.Font;
        var rows = f.Wrap(text, 176);
        int w = Math.Max(f.Measure(name), rows.Max(r => f.Measure(r))) + 14, h = 15 + rows.Count * 10;
        int x = Math.Clamp(midX - w / 2, 4, HighmeadowGame.ViewW - w - 4);
        sb.Fill(new Rectangle(x + 2, y + 2, w, h), Color.Black * 0.3f);
        sb.Fill(new Rectangle(x, y, w, h), LeatherDeep);
        sb.Fill(new Rectangle(x + 1, y + 1, w - 2, h - 2), Hex(0x4A2C1A));
        f.Draw(sb, name, new Vector2(x + 7, y + 4), Hex(0xF2D49A));
        for (int i = 0; i < rows.Count; i++) f.Draw(sb, rows[i], new Vector2(x + 7, y + 14 + i * 10), Hex(0xE8D8B8));
    }

    /// <summary>What's written on the letter. Gives how long it is.</summary>
    int Letter(SpriteBatch sb, GameState s, Villager v, int x, int y, int w, float time, float a)
    {
        var f = Ui.Font;
        int top = y;
        void Say(string text, Color ink, int indent = 0)
        {
            foreach (var row in f.Wrap(Talks.Fill(s, v, text), w - indent))
            {
                f.Draw(sb, row, new Vector2(x + indent, y), ink * a);
                y += QuestPaper.Row;
            }
        }
        void Signed(QuestSign sign, string text, Color ink)
        {
            var mark = Sprites.QuestMark(sign);
            sb.Draw(mark, new Vector2(x + 5 - mark.Width / 2, y - 1), Color.White * a);
            Say(text, ink, 14);
            y += 4;
        }

        if (!Met(s, v) && v.Bond.Quest == null) Signed(QuestSign.Offer, $"You haven't met yet. {Where(s, v)}", Ink);
        foreach (var (whose, what, goal) in Quests.Errands(s, v)) Signed(QuestSign.Errand, $"{whose.Name} sends you to them: {what.Goals[goal].Text}.", Ink);
        if (Quests.Running(v) is { } q && v.Bond.Quest is { } run)
        {
            y += QuestPaper.Title(sb, q.Title, x, y + 1, w, a) + 1;
            y += QuestPaper.Goals(sb, s, q, run, x, y, w, a) + 6;
            if (Quests.Ready(s, v)) Signed(QuestSign.Ready, $"That's everything. Go back to {v.Name}!", Hex(0x3F8236));
            var pay = Quests.PayFor(q);
            QuestPaper.Pay(sb, pay, x, y - 3, a);
            y += 17;
            if (QuestPaper.Special(pay) is { } special)
            {
                QuestPaper.DrawSpecial(sb, special, x, y - 1, time, a);
                y += 20;
            }
            // Shown on the screen or not.
            _followBox = new Rectangle(x - 2, y - 2, w, 12);
            if (_followBox.Contains(In.Mouse)) sb.Fill(_followBox, PageShade * (0.7f * a));
            QuestPaper.Box(sb, x, y, run.Followed, a);
            f.Draw(sb, "Show it at the side of the screen", new Vector2(x + 12, y), Ink * a);
            y += 16;
            foreach (var part in q.Hint.Split('|')) Say(Plain(part), Gfx.TextMid);
            y += 5;
            foreach (var part in q.Ask.Split('|')) Say(Plain(part), InkFaint);
            y += 5;
        }
        else if (Quests.Done(v) >= Quests.Each)
        {
            Say($"All thirty, every last one. To {v.Name} you're the {Quests.Treasures[v.Folk!].Title}.", BossRed);
            y += 5;
        }
        else if (Quests.Offer(s, v) != null && Met(s, v)) Signed(QuestSign.Offer, $"{v.Name} has something to ask you. {Where(s, v)}", Ink);
        else if (Met(s, v))
        {
            bool today = v.Bond.QuestDay == s.Clock.TotalDays && v.Bond.QuestsToday >= Quests.ADay;
            Say(today ? $"That's all {v.Name} wants done today. Come back tomorrow." : "Nothing for now. Another season, perhaps.", InkFaint);
            y += 5;
        }

        // Everything done for them, the last one first.
        var done = v.Bond.QuestsDone.Select(Quests.Get).OfType<Quest>().Reverse().ToList();
        if (done.Count > 0)
        {
            f.Draw(sb, "Done", new Vector2(x, y), BossRed * a);
            y += QuestPaper.Row + 1;
        }
        foreach (var d in done)
        {
            sb.Draw(Sprites.SmallSeal(v.Folk!), new Vector2(x - 1, y - 2), Color.White * a);
            f.Draw(sb, Short(d.Title, w - 14), new Vector2(x + 13, y), Gfx.TextMid * a);
            y += 12;
        }
        return y - top;
    }

    /// <summary>Whose letter lies there, for the bot.</summary>
    public Villager? LetterFrom => LetterLies && _listSel < _givers.Count ? _givers[_listSel] : null;

    /// <summary>Where somebody is to be found.</summary>
    static string Where(GameState s, Villager v) => v.Folk switch
    {
        "bruno" => "He's at his seed stand by the fountain, from eight till six.",
        "witch" => WitchHut.Nearest(s.Outdoors, s.Outdoors.Farm.X) is { } hut ? $"Her hut is {Hearsay.Way(s, hut.X)}." : "Her hut is somewhere in the marsh.",
        _ => $"You'll find them in {v.Village}.",
    };

    /// <summary>A line as it's read, without the faces.</summary>
    static string Plain(string line) => new Speech(line).Text;

    /// <summary>For a screenshot or the bot: the page open at somebody's letter.</summary>
    public void DevQuests(GameState s, string key)
    {
        _givers.Clear();
        _givers.AddRange(Quests.Givers(s));
        _pickGiver = false;
        _listSel = Math.Max(0, _givers.FindIndex(v => v.Folk == key));
    }
}
