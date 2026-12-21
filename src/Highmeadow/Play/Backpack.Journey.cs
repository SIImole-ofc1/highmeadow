using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The journey book: every monster and boss in the valley, each on its own page with a picture of it
/// walking, how tough it is and how hard it hits in this world, how quick it is, where and when it turns
/// up, how to beat it, what it leaves behind, and how many you've beaten.
/// </summary>
public sealed partial class Backpack
{
    const int JourneyRows = 9, JourneyRowH = 18, JourneyListW = 92, JourneyLine = 9;
    /// <summary>How far the page's writing is scrolled, in lines (and where it's drawn, gliding after it).</summary>
    int _pageScroll;
    float _pageScrollF;
    int _pageLines;

    static readonly Color Ink = Hex(0x3A2A1E), InkFaint = Hex(0x8C7458), BossRed = Hex(0xA8342A), PageShade = Hex(0xDCC79C);

    Rectangle JourneyRow(int row)
    {
        var inside = Inside;
        return new Rectangle(inside.X + 4, inside.Y + 16 + row * JourneyRowH, JourneyListW, JourneyRowH - 1);
    }

    int PageX => Inside.X + JourneyListW + 12;
    Rectangle PageText => new(PageX, Inside.Y + 66, Inside.Right - PageX - 8, Inside.Bottom - Inside.Y - 70);

    void UpdateJourney(GameState s, float dt)
    {
        var all = Bestiary.All;
        int was = _listSel;
        if (In.MenuUp) _listSel = (_listSel + all.Count - 1) % all.Count;
        if (In.MenuDown) _listSel = (_listSel + 1) % all.Count;
        bool overPage = PageText.Contains(In.Mouse);
        if (In.Wheel != 0 && !overPage) _listScroll = Math.Clamp(_listScroll - In.Wheel, 0, Math.Max(0, all.Count - JourneyRows));
        else if (In.MenuUp || In.MenuDown)
        {
            if (_listSel < _listScroll) _listScroll = _listSel;
            if (_listSel >= _listScroll + JourneyRows) _listScroll = _listSel - JourneyRows + 1;
        }
        for (int row = 0; row < JourneyRows && _listScroll + row < all.Count; row++)
        {
            if (!JourneyRow(row).Contains(In.Mouse)) continue;
            if (In.LeftPressed) _listSel = _listScroll + row;
        }
        _listSel = Math.Clamp(_listSel, 0, all.Count - 1);
        if (_listSel != was)
        {
            Sfx("page", 0.45f);
            _pageScroll = 0;
            _pageScrollF = 0;
        }
        // The writing on the page scrolls with the wheel over it, or Page Up and Page Down.
        int most = Math.Max(0, _pageLines - PageText.Height / JourneyLine);
        if (In.Wheel != 0 && overPage) _pageScroll = Math.Clamp(_pageScroll - In.Wheel * 2, 0, most);
        if (In.Pressed(Keys.PageDown)) _pageScroll = Math.Min(most, _pageScroll + 4);
        if (In.Pressed(Keys.PageUp)) _pageScroll = Math.Max(0, _pageScroll - 4);
        Scroller.Ease(ref _pageScrollF, _pageScroll, dt);
    }

    /// <summary>One frame of a beast's sheet, and how many walking frames it has, for its picture.</summary>
    static (Sprite Sheet, int W, int H, int First, int Frames) Picture(BeastPage p) => p.Kind switch
    {
        MonsterKind.Slime => (Sprites.Slime, Sprites.SlimeW, Sprites.SlimeH, 0, 3),
        MonsterKind.Gnome => (Sprites.Gnome, Sprites.GnomeW, Sprites.GnomeH, 0, 4),
        MonsterKind.Skeleton => (Sprites.Skeletons[(int)(p.Skeleton ?? SkeletonType.Club)], Sprites.SkeletonW, Sprites.SkeletonH, 0, 4),
        MonsterKind.Bat => (Sprites.Bat, Sprites.BatW, Sprites.BatH, 0, 3),
        MonsterKind.Wolf => (Sprites.Wolf, Sprites.WolfW, Sprites.WolfH, 0, 4),
        MonsterKind.Ghost => (Sprites.Ghost, Sprites.GhostW, Sprites.GhostH, 0, 2),
        MonsterKind.Mage => (Sprites.Mage, Sprites.MageW, Sprites.MageH, 0, 3),
        MonsterKind.Mimic => (Sprites.Mimic, Sprites.MimicW, Sprites.MimicH, Sprites.MimicGape, 1),
        MonsterKind.Spider => (Sprites.Spiders[0], Sprites.SpiderW, Sprites.SpiderH, 0, 4),
        MonsterKind.Weaver => (Sprites.Weaver, Sprites.WeaverW, Sprites.WeaverH, 0, 4),
        MonsterKind.Golem => (Sprites.Golem, Sprites.GolemW, Sprites.GolemH, Sprites.GolemWalk, 4),
        MonsterKind.King => (Sprites.King, Sprites.KingW, Sprites.KingH, Sprites.KingWalk, 4),
        MonsterKind.IronGolem => (Sprites.IronGolem, Sprites.GolemW, Sprites.GolemH, Sprites.GolemWalk, 4),
        _ when Monsters.IsVaultBoss(p.Kind) || Summons.IsSummoned(p.Kind) => (Sprites.Titan(p.Kind).Sheet, Sprites.Titan(p.Kind).W, Sprites.Titan(p.Kind).H, Sprites.TitanWalk, 4),
        _ => (Sprites.Slime, Sprites.SlimeW, Sprites.SlimeH, 0, 3),
    };

    /// <summary>Draws a beast standing in a box, as big as fits in whole pixels (or shrunk to fit, for the list).</summary>
    static void DrawBeast(SpriteBatch sb, BeastPage p, Rectangle box, float time, bool walk)
    {
        var (sheet, w, h, first, frames) = Picture(p);
        int frame = first + (walk ? (int)(time * 6) % frames : 0);
        float scale = Math.Min(box.Width / (float)w, box.Height / (float)h);
        if (scale >= 1) scale = MathF.Floor(scale);
        int dw = (int)(w * scale), dh = (int)(h * scale);
        var dest = new Rectangle(box.X + (box.Width - dw) / 2, box.Bottom - dh, dw, dh);
        sb.Draw(sheet, dest, new Rectangle(frame * w, 0, w, h), Color.White);
    }

    /// <summary>How tough one is in this world just now: the year, the world's rules, and the farmer's level if monsters grow.</summary>
    static (int Hp, int Hit) Numbers(GameState s, BeastPage p)
    {
        int level = s.Rules.GrowingMonsters ? s.Level : 0;
        float tough = s.Rules.MonsterToughness * Monsters.HealthGrowth(level) * (p.Skeleton is { } t ? Monsters.Toughness(t) : 1);
        int hp = Math.Max(1, (int)MathF.Round(Monsters.MaxHp(p.Kind, s.Clock.Year) * tough));
        int hit = p.Skeleton is { } t2 ? Monsters.Damage(t2) : Monsters.Damage(p.Kind);
        hit = Math.Max(1, (int)MathF.Round(hit * Monsters.DamageGrowth(level)));
        return (hp, hit);
    }

    void DrawJourney(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var inside = Inside;
        var all = Bestiary.All;
        f.Draw(sb, "Journey book", new Vector2(inside.X + 6, inside.Y + 4), Gfx.TextMid);

        // The list down the left: a little picture of each, and its name.
        var top = JourneyRow(0);
        Scroller.BeginClip(sb, new Rectangle(top.X - 1, top.Y - 1, top.Width + 2, JourneyRows * JourneyRowH + 1), _xf, _within);
        int from = Math.Max(0, (int)MathF.Floor(_listScrollF));
        for (int i = from; i < Math.Min(all.Count, from + JourneyRows + 1); i++)
        {
            var p = all[i];
            var r = JourneyRow(0);
            r.Y += (int)MathF.Round((i - _listScrollF) * JourneyRowH);
            bool sel = i == _listSel;
            if (sel)
            {
                sb.Fill(r, Ui.Highlight);
                sb.Border(r, Hex(0xD9A441));
            }
            else if (r.Contains(In.Mouse)) sb.Fill(r, PageShade * 0.6f);
            DrawBeast(sb, p, new Rectangle(r.X + 1, r.Y + 1, 16, 15), time, sel);
            bool beaten = s.Counter(p.Counter) > 0;
            f.Draw(sb, Short(p.ListName, JourneyListW - 22), new Vector2(r.X + 20, r.Y + 5), p.Boss ? BossRed : beaten ? Gfx.TextDark : Gfx.TextMid);
            if (p.Boss) sb.Fill(new Rectangle(r.Right - 4, r.Y + 7, 2, 2), Buckle);
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(top.Right + 1, top.Y, 3, JourneyRows * JourneyRowH - 1), _listScrollF, JourneyRows, all.Count);
        int kinds = all.Count(p => s.Counter(p.Counter) > 0);
        f.Draw(sb, $"Beaten {kinds} of {all.Count}", new Vector2(inside.X + 6, inside.Bottom - 12), InkFaint);

        // The page on the right.
        var page = all[Math.Clamp(_listSel, 0, all.Count - 1)];
        int x = PageX, y = inside.Y + 4;
        sb.Fill(new Rectangle(x - 6, inside.Y + 4, 1, inside.Height - 8), LiningDark);
        f.Draw(sb, page.Name, new Vector2(x, y), Ink);
        if (page.Boss)
        {
            int bx = x + f.Measure(page.Name) + 5;
            var badge = new Rectangle(bx, y - 1, f.Measure("BOSS") + 6, 10);
            sb.Fill(badge, BossRed);
            sb.Border(badge, Hex(0x5A1A14));
            f.Draw(sb, "BOSS", new Vector2(bx + 3, y), Hex(0xFFE2A0));
        }

        // Its picture, walking, on a patch of ground.
        var pic = new Rectangle(x, y + 12, 62, 48);
        sb.Fill(pic, PageShade);
        sb.Fill(new Rectangle(pic.X, pic.Bottom - 8, pic.Width, 8), Hex(0xC4AE82));
        sb.Border(pic, LiningDark);
        sb.Draw(Gfx.Glow, new Rectangle(pic.X + 12, pic.Bottom - 10, pic.Width - 24, 5), Color.Black * 0.25f);
        DrawBeast(sb, page, new Rectangle(pic.X + 3, pic.Y + 3, pic.Width - 6, pic.Height - 7), time, true);

        // The numbers beside it.
        var (hp, hit) = Numbers(s, page);
        int sx = pic.Right + 6, sy = pic.Y + 1;
        void Stat(string label, string value, int row)
        {
            f.Draw(sb, label, new Vector2(sx, sy + row * 11), InkFaint);
            f.Draw(sb, value, new Vector2(inside.Right - 8 - f.Measure(value), sy + row * 11), Ink);
        }
        Stat("Health", page.Boss ? $"{hp}+" : hp.ToString(), 0);
        Stat("Hits for", hit.ToString(), 1);
        f.Draw(sb, "Speed", new Vector2(sx, sy + 22), InkFaint);
        for (int i = 0; i < 5; i++)
        {
            var dot = new Rectangle(inside.Right - 8 - (5 - i) * 6 + 1, sy + 24, 4, 4);
            sb.Fill(dot, i < page.Speed ? Hex(0xC8783A) : LiningDark);
        }
        Stat("Beaten", s.Counter(page.Counter).ToString(), 3);

        // The writing: where, when, how to fight it, what it drops, and a word about it.
        var text = PageText;
        var lines = new List<(string Text, Color Color, bool Head)>();
        void Section(string head, string body, Color color)
        {
            if (lines.Count > 0) lines.Add(("", Ink, false));
            lines.Add((head, BossRed, true));
            foreach (var l in f.Wrap(body, text.Width - 6)) lines.Add((l, color, false));
        }
        Section("Where", page.Where, Ink);
        Section("When", page.When, Ink);
        Section("How to fight it", page.Fight, Ink);
        Section("Drops", page.Drops, Ink);
        lines.Add(("", Ink, false));
        foreach (var l in f.Wrap(page.Lore, text.Width - 6)) lines.Add((l, InkFaint, false));
        _pageLines = lines.Count;
        int shown = text.Height / JourneyLine;
        Scroller.BeginClip(sb, new Rectangle(text.X - 1, text.Y - 1, text.Width + 2, text.Height + 2), _xf, _within);
        float off = _pageScrollF * JourneyLine;
        for (int i = 0; i < lines.Count; i++)
        {
            float ly = text.Y + i * JourneyLine - off;
            if (ly < text.Y - JourneyLine || ly > text.Bottom) continue;
            f.Draw(sb, lines[i].Text, new Vector2(text.X, MathF.Round(ly)), lines[i].Color);
        }
        Scroller.EndClip(sb, _xf, _within);
        Scroller.Bar(sb, new Rectangle(text.Right - 2, text.Y, 3, text.Height), _pageScrollF, shown, lines.Count);
    }

    /// <summary>For a screenshot: the book open at one beast's page.</summary>
    public void DevPage(string id)
    {
        _listSel = Math.Max(0, Bestiary.All.ToList().FindIndex(p => p.Id == id));
        _listScroll = Math.Max(0, _listSel - JourneyRows + 1);
        _listScrollF = _listScroll;
    }

    /// <summary>A name cut short with dots if it won't fit.</summary>
    static string Short(string name, int width)
    {
        var f = Ui.Font;
        if (f.Measure(name) <= width) return name;
        while (name.Length > 1 && f.Measure(name + "..") > width) name = name[..^1];
        return name.TrimEnd() + "..";
    }
}
