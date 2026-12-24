using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>The Journey tab: the book of beasts (<see cref="Journal"/>) lying open over the pack.</summary>
public sealed partial class Backpack
{
    readonly Journal _journal;
    /// <summary>The Album tab: the photographs from the farmer's travels, lying on it the same way.</summary>
    readonly Album _album;

    /// <summary>How far down the book's upper edge is: right under the tabs.</summary>
    static int JournalTop => Box.Y + Highmeadow.Art.Rucksack.Cloth + 1;

    /// <summary>Whether something at this place belongs to the open pack (or the book on it).</summary>
    bool OnPack(Point at) => Box.Contains(at) || _journal.Lying && _journal.Bounds.Contains(at) || _album.Lying && _album.Bounds.Contains(at) || LetterLies && LetterBox.Contains(at) || GuideLies && GuideBox.Contains(at);

    void UpdateJournal(GameState s, float dt)
    {
        _journal.Update(dt, s, In, _tab == Tab.Journey && _openT >= 1 && _closeT <= 0, JournalTop);
        _album.Update(dt, s, In, _tab == Tab.Album && _openT >= 1 && _closeT <= 0, JournalTop);
        if (!(_journal.Thumped | _album.Thumped)) return;
        _pack.PuffUp();
        _pack.Nudge(70);
    }

    /// <summary>A photograph was picked in the album, to be looked at as large as the screen.</summary>
    public Trip? WantsPhoto { get { var t = _album.Wants; _album.Wants = null; return t; } }

    /// <summary>The album is opened at this photograph.</summary>
    public void ShowPhoto(Trip t) => _album.Show(t);

    /// <summary>For a picture: the album open at one of its eight pairs of pages.</summary>
    public void DevAlbum(int spread) => _album.Show(spread);

    /// <summary>For a screenshot: the book open at one beast's page, or at the page that says what's in it.</summary>
    public void DevPage(string id) => _journal.Show(id);

    /// <summary>For a film: turned to this page once it lies open.</summary>
    public void DevTurn(int to) => _journal.DevTurn(to);

    // ───────────────────────── The page with a list beside it (People) ─────────────────────────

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

    /// <summary>A name cut short with dots if it won't fit.</summary>
    static string Short(string name, int width)
    {
        var f = Ui.Font;
        if (f.Measure(name) <= width) return name;
        while (name.Length > 1 && f.Measure(name + "..") > width) name = name[..^1];
        return name.TrimEnd() + "..";
    }
}
