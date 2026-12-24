using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The Guide tab: how the game is played (<see cref="Guide"/>). The chapters down the left, sorted into parts, and the open
/// one on a sheet of paper over the pack. Some of it fills itself in: the chapter about falling in love shows how far the
/// farmer has got with each of the four and what to do next, and the ones about bosses tick off whoever has been beaten.
/// </summary>
public sealed partial class Backpack
{
    const int GuideListW = 112, GuideRowH = 17, GuidePartH = 14, GuideW = 222, GuideHead = 39, GuideStep = 10;

    /// <summary>The open chapter (it stays open at the same place until the game is left), and which one the sheet was laid out for.</summary>
    int _guideSel, _guideOf = -1;
    float _guideT;
    /// <summary>How long the writing is; how far it and the list are scrolled, in rows of ten pixels, and where they're drawn.</summary>
    int _guideHigh, _guideScroll, _guideList;
    float _guideScrollF, _guideListF;
    bool _guideShow = true;

    /// <summary>The list as it stands: each part's name, and under it its chapters (Page -1: a part's name).</summary>
    static readonly (int Y, int High, int Page, string Text)[] GuideRows = LayGuide();

    static (int, int, int, string)[] LayGuide()
    {
        var rows = new List<(int, int, int, string)>();
        int y = 0;
        for (int i = 0; i < Guide.All.Count; i++)
        {
            var p = Guide.All[i];
            if (i == 0 || Guide.All[i - 1].Part != p.Part)
            {
                if (i > 0) y += 3;
                rows.Add((y, GuidePartH - 3, -1, p.Part));
                y += GuidePartH - 3;
            }
            rows.Add((y, GuideRowH, i, p.Name));
            y += GuideRowH;
        }
        return rows.ToArray();
    }

    static int GuideListHigh => GuideRows[^1].Y + GuideRows[^1].High;

    static Rectangle GuideListBox
    {
        get
        {
            var inside = Inside;
            return new Rectangle(inside.X + 3, inside.Y + 4, GuideListW, inside.Height - 9);
        }
    }

    /// <summary>The sheet: over the pack and out past its side, as high as there's room for.</summary>
    static Rectangle GuideBox
    {
        get
        {
            var inside = Inside;
            int y = inside.Y + 2;
            return new Rectangle(Math.Min(inside.X + GuideListW + 10, HighmeadowGame.ViewW - GuideW - 4), y, GuideW, Math.Min(222, HighmeadowGame.ViewH - 18 - y));
        }
    }

    static Rectangle GuideText
    {
        get
        {
            var r = GuideBox;
            return new Rectangle(r.X + 11, r.Y + GuideHead, r.Width - 25, r.Height - GuideHead - 7);
        }
    }

    bool GuideLies => _tab == Tab.Guide && _chest == null && _guideT > 0;

    /// <summary>Opens the guide at a chapter.</summary>
    public void ShowGuide(string id)
    {
        int i = Guide.All.ToList().FindIndex(p => p.Id == id);
        if (i >= 0) (_guideSel, _guideOf, _guideShow) = (i, -1, true);
    }

    /// <summary>For the self-play and for pictures: the open chapter, how long it is, and how far down it's read.</summary>
    public (string Id, int High, int Scroll) GuideAt => (Guide.All[_guideSel].Id, _guideHigh, _guideScroll);
    public void DevGuideDown(int rows) => _guideScrollF = _guideScroll = rows;

    int GuideMost => Math.Max(0, (_guideHigh - GuideText.Height + GuideStep - 1) / GuideStep);

    void UpdateGuide(GameState s, float dt)
    {
        int was = _guideSel, count = Guide.All.Count, page = Math.Max(4, GuideText.Height / GuideStep - 3);
        if (In.MenuUp) _guideSel = (_guideSel + count - 1) % count;
        if (In.MenuDown) _guideSel = (_guideSel + 1) % count;
        // Read on with the right arrow, and at the end of a chapter it turns to the next, like a book.
        if (In.MenuRight || In.Confirm && !In.LeftPressed)
        {
            if (_guideScroll < GuideMost) _guideScroll += page;
            else if (_guideSel < count - 1) _guideSel++;
        }
        if (In.MenuLeft)
        {
            if (_guideScroll > 0) _guideScroll -= page;
            else if (_guideSel > 0) _guideSel--;
        }
        if (In.Pressed(Keys.PageDown)) _guideScroll += page;
        if (In.Pressed(Keys.PageUp)) _guideScroll -= page;
        var list = GuideListBox;
        bool overPaper = GuideBox.Contains(In.Mouse), overList = !overPaper && list.Contains(In.Mouse);
        int listMost = Math.Max(0, (GuideListHigh - list.Height + GuideStep - 1) / GuideStep);
        if (In.Wheel != 0)
        {
            if (overList) _guideList -= In.Wheel * 2;
            else _guideScroll -= In.Wheel * 2;
        }
        if (In.LeftPressed && overList)
            foreach (var row in GuideRows)
                if (row.Page >= 0 && GuideRowAt(row.Y, row.High).Contains(In.Mouse)) _guideSel = row.Page;
        if (_guideSel != was) _guideShow = true;
        if (_guideOf != _guideSel)
        {
            if (_guideOf >= 0 || _openT >= 1) Sfx("page", 0.5f);
            _guideOf = _guideSel;
            _guideT = 0;
            _guideHigh = _guideScroll = 0;
            _guideScrollF = 0;
        }
        if (_guideShow)
        {
            // As far as the open one shows, and the name of its part with it.
            _guideShow = false;
            int k = Array.FindIndex(GuideRows, r => r.Page == _guideSel), top = GuideRows[k].Y, foot = top + GuideRowH;
            if (k > 0 && GuideRows[k - 1].Page < 0) top = GuideRows[k - 1].Y;
            if (top < _guideList * GuideStep) _guideList = top / GuideStep;
            else if (foot > _guideList * GuideStep + list.Height) _guideList = (foot - list.Height + GuideStep - 1) / GuideStep;
        }
        if (_openT >= 1 && _closeT <= 0) _guideT = Math.Min(1, _guideT + dt / 0.22f);
        if (_guideHigh > 0) _guideScroll = Math.Clamp(_guideScroll, 0, GuideMost);
        _guideList = Math.Clamp(_guideList, 0, listMost);
        Scroller.Ease(ref _guideScrollF, _guideScroll, dt);
        Scroller.Ease(ref _guideListF, _guideList, dt);
        if (Guide.All[_guideSel].Lines.Any(l => l.Kind == GuideKind.Girls))
            foreach (var v in s.Everybody)
                if (Courting.Of(v) != null) Prepaint.Farmer(VillagerDb.LookOf(v));
    }

    Rectangle GuideRowAt(int y, int high)
    {
        var list = GuideListBox;
        return new Rectangle(list.X, list.Y + y - (int)MathF.Round(_guideListF * GuideStep), list.Width - 6, high - 1);
    }

    void DrawGuide(SpriteBatch sb)
    {
        var f = Ui.Font;
        var list = GuideListBox;
        Scroller.BeginClip(sb, list, _xf, _within);
        foreach (var row in GuideRows)
        {
            var r = GuideRowAt(row.Y, row.High);
            if (r.Bottom < list.Y || r.Y > list.Bottom) continue;
            if (row.Page < 0)
            {
                f.Draw(sb, row.Text, new Vector2(r.X + 2, r.Y), BossRed);
                int from = r.X + f.Measure(row.Text) + 6;
                sb.Fill(new Rectangle(from, r.Y + 4, r.Right - from, 1), LiningDark);
                continue;
            }
            bool sel = row.Page == _guideSel;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
            }
            else if (r.Contains(In.Mouse) && In.MouseInView && !GuideBox.Contains(In.Mouse)) sb.Fill(r, PageShade * 0.6f);
            sb.Draw(Sprites.Icon(Guide.All[row.Page].Icon), new Vector2(r.X + 1, r.Y), Color.White);
            f.Draw(sb, Short(row.Text, r.Width - 21), new Vector2(r.X + 20, r.Y + 4), sel ? Gfx.TextDark : Ink);
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(list.Right - 4, list.Y, 3, list.Height), _guideListF, list.Height / GuideStep, (GuideListHigh + GuideStep - 1) / GuideStep);
    }

    /// <summary>The open chapter, on its sheet.</summary>
    void DrawGuideSheet(SpriteBatch sb, GameState s, float time)
    {
        if (!GuideLies || _closeT > 0) return;
        var f = Ui.Font;
        var page = Guide.All[_guideSel];
        float k = 1 - MathF.Pow(1 - _guideT, 3);
        var r = GuideBox;
        int aside = (int)MathF.Round((1 - k) * 40);
        r.X += aside;
        QuestPaper.Sheet(sb, r, k, folded: false);
        // Its picture in a little frame, its name, and what it's about.
        var frame = new Rectangle(r.X + 9, r.Y + 10, 20, 20);
        sb.Fill(frame, Hex(0x8A6A44) * k);
        sb.Fill(new Rectangle(frame.X + 1, frame.Y + 1, 18, 18), Hex(0xEBD9AE) * k);
        sb.Draw(Sprites.Icon(page.Icon), new Vector2(frame.X + 2, frame.Y + 2), Color.White * k);
        int tx = frame.Right + 7, room = r.Right - tx - 9;
        if (Lettering.Knows(page.Name)) Lettering.Draw(sb, page.Name, new Vector2(tx, r.Y + 20), Lettering.Fit(page.Name, room, 13), Lettering.Brown, k);
        else f.Draw(sb, page.Name, new Vector2(tx, r.Y + 7), Ink * k);
        f.Draw(sb, page.About, new Vector2(tx, r.Y + 25), InkFaint * k);
        for (int i = 0; i < r.Width - 20; i += 4) sb.Fill(new Rectangle(r.X + 10 + i, r.Y + GuideHead - 3, 2, 1), Hex(0xC9AE7C) * k);

        var text = GuideText;
        text.X += aside;
        var clip = new Rectangle(text.X - 2, text.Y - 1, text.Width + 6, text.Height + 2);
        Scroller.BeginClip(sb, clip);
        _guideHigh = WriteGuide(sb, s, page, text.X, text.Y + 2 - (int)MathF.Round(_guideScrollF * GuideStep), text.Width, clip, time, k);
        // Half a line at the edge fades into the paper.
        for (int i = 0; i < 7; i++)
        {
            float fade = (1 - i / 7f) * k;
            if (_guideScrollF > 0) sb.Fill(new Rectangle(clip.X, clip.Y + i, clip.Width, 1), Hex(0xF8EDD0) * fade);
            if (_guideScroll < GuideMost) sb.Fill(new Rectangle(clip.X, clip.Bottom - 1 - i, clip.Width, 1), Hex(0xF8EDD0) * fade);
        }
        Scroller.EndClip(sb);
        Scroller.Bar(sb, new Rectangle(r.Right - 9, text.Y, 3, text.Height), _guideScrollF, text.Height / GuideStep, (_guideHigh + GuideStep - 1) / GuideStep, false, k);
        // More to read: a small arrow at the foot that nods.
        if (_guideScroll < GuideMost && k >= 1)
        {
            int ay = r.Bottom - 6 + (MathF.Sin(time * 4) > 0 ? 1 : 0), ax = r.Center.X;
            for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(ax - 3 + i, ay + i, 8 - 2 * i, 1), Hex(0xB07A34));
        }
    }

    /// <summary>What a chapter says, from here down. Gives how long it is.</summary>
    int WriteGuide(SpriteBatch sb, GameState s, GuidePage page, int x, int y, int w, Rectangle clip, float time, float a)
    {
        var f = Ui.Font;
        int top = y, step = 0;
        bool Seen(int at, int high = GuideStep) => at + high > clip.Y && at < clip.Bottom;
        void Say(string text, Color ink, int indent = 0, int trim = 0)
        {
            foreach (var row in f.Wrap(PadMap.Words(Guide.Words(text)), w - indent - trim))
            {
                if (Seen(y)) f.Draw(sb, row, new Vector2(x + indent, y), ink * a);
                y += GuideStep;
            }
        }
        void Head(string text)
        {
            if (y > top + 4) y += 4;
            if (Seen(y)) f.Draw(sb, text, new Vector2(x, y), BossRed * a);
            y += GuideStep + 1;
            if (Seen(y - 2)) sb.Fill(new Rectangle(x, y - 2, w, 1), Hex(0xDCC79C) * a);
            y += 1;
        }
        void Number(int n)
        {
            if (!Seen(y - 1, 11)) return;
            var c = Hex(0xB5652A) * a;
            sb.Fill(new Rectangle(x + 1, y - 1, 9, 11), c);
            sb.Fill(new Rectangle(x, y, 11, 9), c);
            sb.Fill(new Rectangle(x + 1, y - 1, 9, 1), Hex(0xD98A44) * a);
            string t = n.ToString();
            f.Draw(sb, t, new Vector2(x + 6 - (f.Measure(t) + 1) / 2, y + 1), Hex(0xFFF3D6) * a);
        }
        // A sheet stuck on the page, a shade darker, with a line of gold down its side.
        void Card(Action write, uint edge = 0xD9A441)
        {
            int from = y;
            // (Written twice: once out of sight to learn how high it is. It's only a few words.)
            y += 4;
            (int was, bool dry) = (y, true);
            var kept = clip;
            clip = Rectangle.Empty;
            write();
            int high = y - from + 3;
            clip = kept;
            y = was;
            if (dry && Seen(from, high))
            {
                sb.Fill(new Rectangle(x - 1, from, w + 2, high), Hex(0xEEDCB0) * a);
                sb.Fill(new Rectangle(x - 1, from, 2, high), Hex(edge) * a);
                sb.Fill(new Rectangle(x + 1, from + high - 1, w, 1), Hex(0xD8C290) * a);
            }
            write();
            y = from + high + 4;
        }

        foreach (var line in page.Lines)
            switch (line.Kind)
            {
                case GuideKind.Head:
                    Head(line.Text);
                    step = 0;
                    break;
                case GuideKind.Say:
                    Say(line.Text, Ink);
                    y += 4;
                    break;
                case GuideKind.Step:
                    Number(++step);
                    Say(line.Text, Ink, 16);
                    y += 4;
                    break;
                case GuideKind.Point:
                    if (Seen(y))
                    {
                        sb.Fill(new Rectangle(x + 3, y + 3, 3, 1), BossRed * a);
                        sb.Fill(new Rectangle(x + 4, y + 2, 1, 3), BossRed * a);
                    }
                    Say(line.Text, Ink, 11);
                    y += 3;
                    break;
                case GuideKind.Tip:
                    y += 2;
                    Card(() =>
                    {
                        if (Seen(y)) sb.Draw(Sprites.NewStar, new Vector2(x + 5, y), Color.White * a);
                        Say(line.Text, Hex(0x5A4226), 18, 4);
                    });
                    break;
                case GuideKind.Key:
                    int cap = Gfx.KeyCapWidth(line.Key), at = Math.Max(44, cap + 7);
                    if (Seen(y - 1, 12)) sb.KeyCap(new Vector2(x + 1, y - 1), line.Key);
                    Say(line.Text, Ink, at);
                    y += 4;
                    break;
                case GuideKind.Girls:
                    foreach (var v in s.Everybody.Where(v => Courting.Of(v) != null).OrderBy(v => VillagerDb.Folk.ToList().FindIndex(o => o.Key == v.Folk)))
                    {
                        y += 4;
                        if (Seen(y, 19))
                        {
                            sb.Fill(new Rectangle(x, y + 18, w, 1), Hex(0xDCC79C) * a);
                            sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(v)), new Vector2(x, y + 1), new Rectangle(0, 0, Sprites.FarmerW, 17), Color.White * a);
                            if (Lettering.Knows(v.Name)) Lettering.Draw(sb, v.Name, new Vector2(x + 21, y + 14), 13, Lettering.Brown, a);
                            else f.Draw(sb, v.Name, new Vector2(x + 21, y + 5), Ink * a);
                            HeartToast.DrawRow(sb, x + w - HeartToast.RowW, y + 6, v.Hearts, love: true, a);
                        }
                        y += 22;
                        Card(() =>
                        {
                            if (Seen(y)) f.Draw(sb, "What to do next", new Vector2(x + 5, y), BossRed * a);
                            y += GuideStep;
                            Say(Courting.Next(s, v), Ink, 5, 4);
                        }, 0xD9604A);
                        if (Courting.Together(v)) continue;
                        foreach (var each in Courting.Of(v)!.Steps)
                        {
                            int have = Courting.Count(v, each);
                            bool done = have >= each.Count;
                            if (Seen(y)) QuestPaper.Box(sb, x + 2, y, done, a);
                            Say(each.Text + (done || each.Count == 1 ? "" : $" ({have} of {each.Count})"), done ? InkFaint : Ink, 14);
                            if (!done) Say(Courting.How(v.Folk!, each.Id), InkFaint, 14);
                            y += 2;
                        }
                        var loved = Courting.Favourites(v.Folk!).ToList();
                        if (loved.Count > 0)
                        {
                            y += 1;
                            if (Seen(y, 17))
                            {
                                f.Draw(sb, "Loves", new Vector2(x + 2, y + 5), InkFaint * a);
                                int px = x + 8 + f.Measure("Loves");
                                foreach (var d in loved)
                                {
                                    if (px + 17 > x + w) break;
                                    sb.Draw(Sprites.Icon(d.Id), new Vector2(px, y), Color.White * a);
                                    if (new Rectangle(px, y, 16, 16).Contains(In.Mouse) && clip.Contains(In.Mouse) && a >= 1) _prizeTip = (d.Name, d.Description, px + 8, y + 19);
                                    px += 18;
                                }
                            }
                            y += 19;
                        }
                    }
                    break;
                case GuideKind.Bosses:
                    foreach (var b in Guide.Bosses(line.Key))
                    {
                        bool beaten = s.Counter(b.Counter) > 0;
                        y += 8;
                        int right = x + w;
                        if (beaten)
                        {
                            right -= f.Measure("Beaten") + 2;
                            if (Seen(y)) f.Draw(sb, "Beaten", new Vector2(right, y + 2), Hex(0x3F8236) * a);
                            QuestPaper.Tick(sb, right - 11, y + 3, Hex(0x3F8236), Seen(y) ? a : 0);
                            right -= 14;
                        }
                        if (Seen(y - 2, 16))
                        {
                            if (Lettering.Knows(b.Name)) Lettering.Draw(sb, b.Name, new Vector2(x, y + 10), Lettering.Fit(b.Name, right - x - 4, 13), Lettering.Blood, a);
                            else f.Draw(sb, b.Name, new Vector2(x, y + 2), BossRed * a);
                        }
                        y += 17;
                        if (Summons.All.FirstOrDefault(d => d.Boss == b.Kind) is { } call)
                        {
                            // What calls it: its picture, where that's made, and of what.
                            if (Seen(y, 17)) sb.Draw(Sprites.Icon(call.Item), new Vector2(x, y), Color.White * a);
                            int from = y;
                            Say($"{call.ItemName}. Made at {(call.Station == Station.Cauldron ? "the witch's cauldron" : call.Station == Station.Furnace ? "the furnace" : "the workbench")} from {Hearsay.Needs(call.Needs)}.", InkFaint, 20);
                            y = Math.Max(y, from + 17) + 1;
                        }
                        Say(b.Fight, Ink);
                        y += 5;
                    }
                    break;
            }
        return y - top + 4;
    }
}
