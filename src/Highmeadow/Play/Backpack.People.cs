using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The people the farmer knows, each with a page: their living portrait, what the farmer is to them, their birthday,
/// what wins them over, the presents tried on them so far, what the friendship brings, how far their story has got,
/// and what there is to know about them. The home village's seven come first, then Bruno and Baba Yaga, then anybody
/// else met.
/// </summary>
public sealed partial class Backpack
{
    readonly List<Villager> _people = new();
    LiveFace? _personFace;
    int _personFor = -1;
    int _peopleSeen = -1;

    /// <summary>Where the writing about somebody goes: under their portrait and birthday.</summary>
    Rectangle PersonText => new(PageText.X, PageText.Y + 5, PageText.Width, PageText.Height - 5);

    /// <summary>Everybody with a page.</summary>
    static IEnumerable<Villager> PeopleOf(GameState s)
    {
        var home = s.Villagers.Where(v => v.Folk != null).OrderBy(v => VillagerDb.Folk.ToList().FindIndex(f => f.Key == v.Folk));
        var met = s.Villagers.Where(v => v.Folk == null && !v.Passing && v.Bond.Any).OrderByDescending(v => v.Friendship);
        return home.Concat(s.Loners).Concat(met);
    }

    void LookUpPeople(GameState s)
    {
        if (_peopleSeen == s.Clock.TotalDays && _people.Count > 0) return;
        _peopleSeen = s.Clock.TotalDays;
        _people.Clear();
        _people.AddRange(PeopleOf(s));
        foreach (var v in _people.Take(12)) Prepaint.Farmer(VillagerDb.LookOf(v));
    }

    static bool Met(GameState s, Villager v) => v.Bond.Any || s.Counter(VillagerDb.IsLoner(v) ? "met:" + v.Folk : "met:v" + v.Id) > 0;

    void UpdatePeople(GameState s, float dt)
    {
        LookUpPeople(s);
        if (_people.Count == 0) return;
        int was = _listSel;
        if (In.MenuUp) _listSel = (_listSel + _people.Count - 1) % _people.Count;
        if (In.MenuDown) _listSel = (_listSel + 1) % _people.Count;
        bool overPage = PersonText.Contains(In.Mouse);
        if (In.Wheel != 0 && !overPage) _listScroll = Math.Clamp(_listScroll - In.Wheel, 0, Math.Max(0, _people.Count - JourneyRows));
        else if (In.MenuUp || In.MenuDown)
        {
            if (_listSel < _listScroll) _listScroll = _listSel;
            if (_listSel >= _listScroll + JourneyRows) _listScroll = _listSel - JourneyRows + 1;
        }
        for (int row = 0; row < JourneyRows && _listScroll + row < _people.Count; row++)
            if (In.LeftPressed && JourneyRow(row).Contains(In.Mouse)) _listSel = _listScroll + row;
        _listSel = Math.Clamp(_listSel, 0, _people.Count - 1);
        if (_listSel != was)
        {
            Sfx("page", 0.45f);
            _pageScroll = 0;
            _pageScrollF = 0;
        }
        var v = _people[_listSel];
        if (_personFor != v.Id || _personFace == null)
        {
            _personFor = v.Id;
            _personFace = new LiveFace(Portraits.Of(v, VillagerDb.LookOf(v)));
            _personFace.Feel(v.Hearts >= 6 ? Mood.Happy : Mood.Calm);
        }
        _personFace.Update(dt);
        // Their letters are read again with a click, or (the newest) with Enter.
        if (v.Bond.Letters.Count > 0 && (_letterOver != null && In.LeftPressed && PersonText.Contains(In.Mouse) || In.Confirm && !In.LeftPressed))
            WantsLetter = (v, _letterOver ?? v.Bond.Letters[^1]);
        int most = Math.Max(0, _pageLines - PersonText.Height / JourneyLine);
        if (In.Wheel != 0 && overPage) _pageScroll = Math.Clamp(_pageScroll - In.Wheel * 2, 0, most);
        if (In.Pressed(Keys.PageDown)) _pageScroll = Math.Min(most, _pageScroll + 4);
        if (In.Pressed(Keys.PageUp)) _pageScroll = Math.Max(0, _pageScroll - 4);
        Scroller.Ease(ref _pageScrollF, _pageScroll, dt);
    }

    /// <summary>One line of the writing on a page: words, or a row of things with what somebody thinks of them.</summary>
    readonly record struct Written(string Text, Color Color, List<(ItemDef Item, Taste Taste)>? Things = null, int Hearts = -1, bool Shut = false, int Indent = 0, bool Dot = false, Villager? Rank = null,
        bool? Tick = null, float Bar = -1, string? Letter = null);

    /// <summary>A letter of theirs was picked to be read again: whose, and which.</summary>
    public (Villager From, string Id)? WantsLetter;
    string? _letterOver;

    void DrawPeople(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var inside = Inside;
        LookUpPeople(s);
        f.Draw(sb, "People", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);
        if (_people.Count == 0)
        {
            f.Draw(sb, "Nobody yet. Go and say hello!", new Vector2(inside.X + 6, inside.Y + 22), Ui.Muted);
            return;
        }

        // The list down the left: a face, a name, and how many hearts.
        var top = JourneyRow(0);
        Scroller.BeginClip(sb, new Rectangle(top.X - 1, top.Y - 1, top.Width + 2, JourneyRows * JourneyRowH + 1), _xf, _within);
        int from = Math.Max(0, (int)MathF.Floor(_listScrollF));
        for (int i = from; i < Math.Min(_people.Count, from + JourneyRows + 1); i++)
        {
            var p = _people[i];
            var r = JourneyRow(0);
            r.Y += (int)MathF.Round((i - _listScrollF) * JourneyRowH);
            bool sel = i == _listSel, met = Met(s, p);
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
            }
            else if (r.Contains(In.Mouse)) sb.Fill(r, PageShade * 0.6f);
            // Head and hat, off the top of their sheet.
            sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(p)), new Vector2(r.X + 1, r.Y), new Rectangle(0, 0, Sprites.FarmerW, 17), met ? Color.White : Hex(0x5A4A3C));
            f.Draw(sb, Short(p.Name, JourneyListW - 22), new Vector2(r.X + 20, r.Y + 1), met ? Gfx.TextDark : InkFaint);
            for (int k = 0; k < 10; k++) SmallMark(sb, r.X + 20 + k * 6, r.Y + 10, k < p.Hearts, Bonds.CanLove(p));
            if (Bonds.IsBirthday(p, s.Clock)) GiftTray.DrawCake(sb, r.Right - 13, r.Y, time);
            else if (Bonds.Due(p) != null) HeartToast.DrawMark(sb, Bonds.CanLove(p), r.Right - 6.5f, r.Y + 5, 1 + 0.25f * MathF.Max(0, MathF.Sin(time * 5)));
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(top.Right + 1, top.Y, 3, JourneyRows * JourneyRowH - 1), _listScrollF, JourneyRows, _people.Count);
        int friends = s.Everybody.Count(v => v.Hearts >= 4);
        f.Draw(sb, friends == 1 ? "1 friend" : $"{friends} friends", new Vector2(inside.X + 6, inside.Bottom - 12), InkFaint);

        // Their page.
        var who = _people[Math.Clamp(_listSel, 0, _people.Count - 1)];
        int x = PageX, right = inside.Right - 8, y = inside.Y + 4;
        sb.Fill(new Rectangle(x - 6, inside.Y + 4, 1, inside.Height - 8), LiningDark);
        const int faceW = Sprites.BustW + 2, faceH = Sprites.BustH + 2;
        var frame = new Rectangle(x, y, faceW, faceH);
        sb.Fill(new Rectangle(frame.X - 1, frame.Y - 1, faceW + 2, faceH + 2), LeatherDeep);
        sb.Fill(frame, Hex(0xD9A441));
        if (_personFace != null && _personFor == who.Id) _personFace.Draw(sb, frame.X + 1, frame.Y + 1, 1);
        // (They may lean a little over the edge: the frame goes on again.)
        sb.Border(frame, Hex(0xD9A441));
        sb.Border(new Rectangle(frame.X - 1, frame.Y - 1, faceW + 2, faceH + 2), LeatherDeep);

        int tx = frame.Right + 8;
        int px = Lettering.Knows(who.Name) ? Lettering.Fit(who.Name, right - tx, 15) : 0;
        if (px > 0) Lettering.Draw(sb, who.Name, new Vector2(tx, y + 14), px, Lettering.Brown);
        else f.Draw(sb, who.Name, new Vector2(tx, y + 1), Ink, 2);
        string title = who.Village.Length > 0 ? $"{who.Title} of {who.Village}" : who.Title;
        if (f.Measure(title) > right - tx) title = who.Title;
        // (A long title takes two lines, and the rest moves down a little.)
        var called = f.Wrap(title, right - tx).Take(2).ToList();
        if (called.Count > 1) y -= 1;
        foreach (var line in called)
        {
            f.Draw(sb, line, new Vector2(tx, y + 20), InkFaint);
            y += 9;
        }
        y -= 9;
        if (called.Count > 1) y -= 1;
        bool love = Bonds.CanLove(who);
        HeartToast.DrawRow(sb, tx, y + 30, who.Hearts, love);
        // How far to the next.
        if (who.Friendship < 100)
        {
            sb.Fill(new Rectangle(tx, y + 38, HeartToast.RowW, 1), LiningDark);
            sb.Fill(new Rectangle(tx, y + 38, HeartToast.RowW * (who.Friendship % 10) / 10, 1), love ? Hex(0xD9604A) : Hex(0x55A838));
        }
        f.Draw(sb, Bonds.Stage(who), new Vector2(tx, y + 42), love ? BossRed : CloverInk);
        var (season, day) = Bonds.BirthdayOf(who);
        int days = Bonds.DaysToBirthday(who, s.Clock);
        string when = $"{season} {day}";
        // (As much of it as there's room for.)
        foreach (var soon in days == 0 ? new[] { ", today!" } : days == 1 ? new[] { ", tomorrow", ": 1 day" } : days < 15 ? new[] { $", in {days} days", $": {days} days" } : Array.Empty<string>())
            if (f.Measure(when + soon) <= right - tx - 14)
            {
                when += soon;
                break;
            }
        GiftTray.DrawCake(sb, tx, y + 49, time);
        f.Draw(sb, when, new Vector2(tx + 14, y + 52), days == 0 ? BossRed : Ink);

        // The writing.
        var text = PersonText;
        var lines = PageOf(s, who, text.Width - 6);
        int rows = lines.Sum(l => l.Things != null ? 2 : 1);
        _pageLines = rows;
        Scroller.BeginClip(sb, new Rectangle(text.X - 1, text.Y - 1, text.Width + 2, text.Height + 2), _xf, _within);
        float ly = text.Y + 1 - _pageScrollF * JourneyLine;
        _letterOver = null;
        foreach (var l in lines)
        {
            float step = l.Things != null ? JourneyLine * 2 : JourneyLine;
            if (ly > text.Y - step - 1 && ly < text.Bottom)
            {
                int at = text.X, yy = (int)MathF.Round(ly);
                if (l.Things != null)
                    foreach (var (item, taste) in l.Things)
                    {
                        var cell = new Rectangle(at, yy, 16, 16);
                        sb.Draw(Sprites.Icon(item.Id), new Vector2(at, yy), Color.White);
                        GiftTray.Mark(sb, at + 10, yy, taste, love);
                        if (cell.Contains(In.Mouse) && text.Contains(In.Mouse)) (_personTip, _personTipAt) = (item.Name, new Point(at + 8, yy));
                        at += 18;
                    }
                else
                {
                    if (l.Hearts >= 0)
                    {
                        // What it takes: a number and a heart, or a leaf.
                        string n = l.Hearts.ToString();
                        f.Draw(sb, n, new Vector2(at + 10 - f.Measure(n), yy), l.Shut ? InkFaint : love ? BossRed : CloverInk);
                        SmallMark(sb, at + 12, yy + 1, !l.Shut, love);
                    }
                    if (l.Dot)
                    {
                        sb.Fill(new Rectangle(at + 1, yy + 3, 3, 1), BossRed);
                        sb.Fill(new Rectangle(at + 2, yy + 2, 1, 3), BossRed);
                    }
                    if (l.Tick is { } ticked) QuestPaper.Box(sb, at, yy, ticked);
                    if (l.Bar >= 0)
                    {
                        // How cross they still are.
                        sb.Fill(new Rectangle(at, yy + 1, 100, 6), Hex(0x6A4A2E));
                        sb.Fill(new Rectangle(at + 1, yy + 2, 98, 4), Hex(0xEBDDB8));
                        sb.Fill(new Rectangle(at + 1, yy + 2, (int)(98 * l.Bar), 4), BossRed);
                        sb.Fill(new Rectangle(at + 1, yy + 2, (int)(98 * l.Bar), 1), Hex(0xE07A62));
                    }
                    if (l.Letter is { } letter)
                    {
                        var row = new Rectangle(at - 1, yy - 1, text.Width - 6, JourneyLine);
                        if (row.Contains(In.Mouse) && text.Contains(In.Mouse))
                        {
                            sb.Fill(row, PageShade);
                            _letterOver = letter;
                        }
                        var wax = LetterArt.Of(who.Folk ?? "").Wax;
                        sb.Fill(new Rectangle(at, yy, 12, 8), Hex(0x8A6A44));
                        sb.Fill(new Rectangle(at + 1, yy + 1, 10, 6), Hex(0xFFF8E6));
                        for (int k = 0; k < 5; k++) { sb.Fill(new Rectangle(at + 1 + k, yy + 1 + k * 3 / 4, 1, 1), Hex(0xB79A6C)); sb.Fill(new Rectangle(at + 10 - k, yy + 1 + k * 3 / 4, 1, 1), Hex(0xB79A6C)); }
                        sb.Fill(new Rectangle(at + 5, yy + 3, 2, 2), wax);
                    }
                    if (l.Rank is { } r)
                    {
                        // The stars of their shop, and how far it is to the next.
                        RankPlaque.Stars(sb, at + 25, yy, ShopGrowth.Rank(r), time, paper: true);
                        if (ShopGrowth.Rank(r) < ShopGrowth.MaxRank) RankPlaque.Bar(sb, new Rectangle(at + 58, yy + 1, 60, 5), ShopGrowth.ToNext(s, r), time);
                    }
                    f.Draw(sb, l.Text, new Vector2(at + l.Indent, yy), l.Color);
                }
            }
            ly += step;
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(text.Right - 2, text.Y, 3, text.Height), _pageScrollF, text.Height / JourneyLine, rows);
        if (_personTip is { } tip)
        {
            int w = f.Measure(tip) + 8, bx = Math.Clamp(_personTipAt.X - w / 2, inside.X + 2, inside.Right - w - 2);
            var plate = new Rectangle(bx, _personTipAt.Y - 13, w, 12);
            sb.Fill(plate, LeatherDeep);
            f.Draw(sb, tip, new Vector2(plate.X + 4, plate.Y + 3), Lining);
            _personTip = null;
        }
    }

    string? _personTip;
    Point _personTipAt;

    /// <summary>What's written about somebody, broken into lines this wide.</summary>
    static List<Written> PageOf(GameState s, Villager v, int width)
    {
        var f = Ui.Font;
        var page = new List<Written>();
        var n = Bonds.Of(v);
        void Head(string text)
        {
            if (page.Count > 0) page.Add(new("", Ink));
            page.Add(new(text, BossRed));
        }
        void Body(string text, Color c, int hearts = -1, bool shut = false, bool dot = false, bool? tick = null)
        {
            bool first = true;
            int indent = hearts >= 0 ? 22 : tick != null ? 11 : dot ? 8 : 0;
            foreach (var l in f.Wrap(text, width - indent))
            {
                page.Add(new(l, c, null, first ? hearts : -1, shut, indent, dot && first, Tick: first ? tick : null));
                first = false;
            }
        }

        if (Bonds.Due(v) is { } due)
        {
            page.Add(new("A new chapter", BossRed));
            Body(due.Lesson ? $"{v.Name} has a lesson for you. Go and see them." : $"{v.Name} would like a word with you. Go and see them.", Ink);
        }

        if (Courting.Of(v) is { } court)
        {
            // One of the four: what to do next, first of all; how things stand between the two of them, what she's like to win,
            // and what she has written.
            Head("What to do next");
            Body(Courting.Next(s, v), Ink);
            if (Courting.IsHurt(v))
            {
                Head($"{v.Name} is hurt");
                Body($"You went out with {v.Bond.HurtOver ?? "somebody else"} as well. {(v.KeepsShop ? $"She charges you {Courting.Dearer(v) * 100:0}% more, and pays {Courting.PaysLess(v) * 100:0}% less. " : "")}It gets better with every night, with a present she likes, with a quest done for her, and when you say sorry and mean it.", Ink);
                page.Add(new("", Ink, Bar: v.Bond.Hurt / (float)Courting.Hurts));
            }
            else if (Courting.Together(v))
            {
                Head("You and her");
                int days = Courting.DaysTogether(s, v);
                Body(days == 0 ? "Since today!" : days == 1 ? "Since yesterday." : $"For {days} days.", Ink);
                Body("Hold her, or go for a walk: it's under \"Us\" when you talk to her. In the evening she'll have you to supper.", InkFaint);
                int been = Journeys.Of(v)!.Trips.Count(t => Journeys.Seen(v, t) > 0);
                Body(Journeys.Can(s, v) ? "She'd go travelling with you today: ask her before three in the afternoon." : "Every few days she'll go travelling with you, if you ask her before three in the afternoon.", InkFaint);
                Body(been == 0 ? "There are eleven places she'd like to show you." : $"In the album: {been} of the {Journeys.Of(v)!.Trips.Length} places she'd like to show you.", InkFaint);
            }
            Head("What wins her over");
            Body(court.Manner, Ink);
            foreach (var step in court.Steps)
            {
                int have = Courting.Count(v, step);
                bool done = have >= step.Count;
                Body(step.Text + (done || step.Count == 1 ? "" : $" ({have} of {step.Count})"), done ? InkFaint : Ink, tick: done);
                if (!done && !Courting.Together(v))
                    foreach (var row in f.Wrap(PadMap.Words(Courting.How(v.Folk!, step.Id)), width - 11)) page.Add(new(row, InkFaint, Indent: 11));
            }
            if (!Courting.Together(v) && Courting.Missing(v) is { } missing) Body(missing, Courting.CanAsk(s, v) ? BossRed : InkFaint);
            if (v.Bond.Letters.Count > 0)
            {
                Head("Her letters");
                foreach (string id in v.Bond.Letters)
                {
                    string first = (Courting.LetterText(v, id) ?? "").Split('\n').Where(p => p.Length > 0).Skip(1).FirstOrDefault() ?? "";
                    string shown = f.Wrap(first, width - 32)[0];
                    page.Add(new(shown + (shown.Length < first.Length ? "..." : ""), Ink, Indent: 17, Letter: id));
                }
            }
        }
        else
        {
            Head("What wins them over");
            Body(n?.Way ?? "A word every day, and a present now and then.", Ink);
        }

        if (ShopGrowth.Has(v))
        {
            Head(v.Folk is "aldous" or "ysolde" ? "How they're getting on" : ShopGrowth.SignOf(v));
            page.Add(new("", Ink, Rank: v));
            if (ShopGrowth.Does(v) is { } does) Body(does, Ink);
            if (ShopGrowth.Rank(v) >= ShopGrowth.MaxRank) Body("There's nobody better for miles.", InkFaint);
            else
            {
                int coming = ShopGrowth.Coming(v).Count(ItemDb.Exists);
                Body("Next: " + (coming > 0 ? $"{coming} new {(coming == 1 ? "thing" : "things")} to buy." : ShopGrowth.Promise(v).ToLowerInvariant() + "."), InkFaint);
                if (ShopGrowth.When(s, v) is { } when) Body(when + ".", Ink);
            }
        }

        Head("Presents");
        int left = Bonds.GiftsLeft(v, s.Clock);
        Body(v.Bond.GivenToday ? "They've had one today." : left == 0 ? "No more this week." : left == 1 ? "One more this week." : $"{left} more this week.", InkFaint);
        var tried = v.Bond.Known.Where(ItemDb.Exists).Select(ItemDb.Get).Select(d => (Item: d, Taste: Bonds.TasteFor(v, d))).OrderByDescending(t => t.Taste).ToList();
        if (tried.Count == 0) Body("You haven't given them anything yet.", InkFaint);
        int across = Math.Max(1, width / 18);
        for (int i = 0; i < tried.Count; i += across) page.Add(new("", Ink, tried.Skip(i).Take(across).ToList()));

        Head("What it brings you");
        foreach (var favour in Bonds.FavoursOf(v))
            Body(favour.Text, v.Hearts >= favour.Hearts ? Ink : InkFaint, favour.Hearts, v.Hearts < favour.Hearts);

        Head("What you've talked about");
        var (heard, all) = Conversation.Known(v);
        if (heard == 0) Body("Nothing yet. Ask them something!", InkFaint);
        else Body(heard == all ? $"Everything there is: all {all} things they have to tell." : $"{heard} of the {all} things they have to tell.", Ink);
        if (heard < all)
        {
            var talk = new Conversation(s, v, new Random(1));
            Body(talk.NewToday is > 0 and var more ? $"{more} new {(more == 1 ? "one" : "ones")} today." : Hearsay.Cap(talk.Later) + ".", InkFaint);
        }

        if (n == null) return page;
        if (n.Scenes.Length > 0) Head("Your story together");
        for (int i = 0; i < n.Scenes.Length; i++)
        {
            var c = n.Scenes[i];
            bool had = v.Bond.Scenes.Contains(c.Id);
            Body(had ? c.Title : "Not told yet.", had ? Ink : InkFaint, c.Hearts, !had);
        }

        Head("What you know about them");
        foreach (var (hearts, line) in n.About)
            if (v.Hearts >= hearts) Body(line, Ink, dot: true);
        if (v.Hearts < 10) Body("There's more to find out.", InkFaint);
        return page;
    }

    static readonly Color CloverInk = Hex(0x3A7A2C);

    /// <summary>A heart five pixels wide, for lists and lines of writing; or a clover leaf.</summary>
    static void SmallMark(SpriteBatch sb, int x, int y, bool full, bool love)
    {
        if (!love)
        {
            var leaf = full ? Hex(0x4C9C34) : Hex(0xCDB78C);
            foreach (var (lx, ly) in new[] { (0, 0), (3, 0), (0, 3), (3, 3) }) sb.Fill(new Rectangle(x + lx, y + ly, 2, 2), leaf);
            sb.Fill(new Rectangle(x + 2, y + 2, 1, 1), full ? Hex(0x2A6322) : leaf);
            if (full) sb.Fill(new Rectangle(x, y, 1, 1), Hex(0xB4E583));
            return;
        }
        var c = full ? Hex(0xD9402F) : Hex(0xCDB78C);
        sb.Fill(new Rectangle(x, y, 2, 1), c);
        sb.Fill(new Rectangle(x + 3, y, 2, 1), c);
        sb.Fill(new Rectangle(x, y + 1, 5, 2), c);
        sb.Fill(new Rectangle(x + 1, y + 3, 3, 1), c);
        sb.Fill(new Rectangle(x + 2, y + 4, 1, 1), c);
        if (full) sb.Fill(new Rectangle(x, y, 1, 1), Hex(0xF59A84));
    }

    /// <summary>For a screenshot or the bot: opens somebody's page.</summary>
    public void DevPerson(GameState s, string key)
    {
        _peopleSeen = -1;
        LookUpPeople(s);
        _listSel = Math.Max(0, _people.FindIndex(p => p.Folk == key));
        _listScroll = Math.Max(0, _listSel - JourneyRows + 1);
        _listScrollF = _listScroll;
    }

    /// <summary>For a screenshot: the page scrolled this many lines down.</summary>
    public void DevReadOn(int lines) => _pageScrollF = _pageScroll = lines;
}
