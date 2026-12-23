using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// What the farmer finds when they've searched a hidden place: a paper slides up over the hotbar with a picture of it and
/// the story of it, a box at a time, and goes again by itself. It never stops the game. What wakes when somebody goes
/// looking where they shouldn't has a dark one.
/// </summary>
public sealed class FoundCard
{
    const float In = 0.35f, Out = 0.28f;
    readonly Queue<Sheet> _next = new();
    Sheet? _now;
    int _page;
    float _t, _pageT, _gone;

    /// <param name="Folk">Whose quest it's for: their wax is on it.</param>
    public sealed record Sheet(string Head, string[] Pages, string? Thing, string Folk, bool Dark = false);

    public bool Busy => _now != null || _next.Count > 0;
    /// <summary>What it says just now.</summary>
    public string? Says => _now?.Pages[_page];

    public void Show(Sheet sheet)
    {
        // (Something waking doesn't wait until the last thing has been read.)
        if (sheet.Dark) { _next.Clear(); _now = null; }
        _next.Enqueue(sheet);
    }

    public void Drop()
    {
        _next.Clear();
        _now = null;
    }

    static float ReadFor(string text) => 2.2f + text.Length * 0.052f;

    /// <summary>Whoever has read it presses on: the next box, or away with it.</summary>
    public bool Next()
    {
        if (_now is not { } n || _gone > 0 || _t < 0.5f) return false;
        if (_page < n.Pages.Length - 1) (_page, _pageT) = (_page + 1, 0);
        else _gone = 0.001f;
        return true;
    }

    public void Update(float dt, bool wait, Action<string, float> sound)
    {
        if (_now == null)
        {
            if (wait || _next.Count == 0) return;
            _now = _next.Dequeue();
            (_page, _t, _pageT, _gone) = (0, 0, 0, 0);
            sound(_now.Dark ? "creak" : "page", 0.6f);
        }
        if (wait) return;
        _t += dt;
        if (_gone > 0)
        {
            if ((_gone += dt) > Out) _now = null;
            return;
        }
        if ((_pageT += dt) <= ReadFor(_now.Pages[_page])) return;
        if (_page < _now.Pages.Length - 1)
        {
            (_page, _pageT) = (_page + 1, 0);
            sound("page", 0.35f);
        }
        else _gone = 0.001f;
    }

    public void Draw(SpriteBatch sb, int vw, float time, string? key)
    {
        if (_now is not { } n) return;
        var f = Gfx.Font;
        float k = _gone > 0 ? 1 - _gone / Out : Math.Min(1, _t / In);
        k = 1 - MathF.Pow(1 - Math.Clamp(k, 0, 1), 3);
        int plate = n.Thing != null ? 44 : 0, w = Math.Min(n.Dark ? 270 : 316, vw - 100);
        int tw = w - 22 - plate - (plate > 0 ? 8 : 0);
        // As high as the longest box wants it, so it doesn't jump.
        var pages = n.Pages.Select(p => f.Wrap(p, tw)).ToArray();
        int h = Math.Max(plate + 16, 31 + pages.Max(p => p.Count) * 10 + (n.Pages.Length > 1 ? 4 : 0));
        int foot = Hud.Hotbar.Y - 19;
        var r = new Rectangle(vw / 2 - w / 2, foot - h + (int)MathF.Round((1 - k) * 34), w, h);
        if (n.Dark)
        {
            sb.Fill(new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), Color.Black * (0.3f * k));
            sb.Fill(r, Hex(0x140D12) * k);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0x33212A) * k);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Hex(0x5E3A42) * k);
            // Its edge isn't quite still.
            for (int i = 0; i < r.Width; i += 6)
                if ((i * 7 + (int)(time * 9)) % 5 < 2) sb.Fill(new Rectangle(r.X + i, i % 12 == 0 ? r.Y - 1 : r.Bottom, 3, 1), Hex(0x140D12) * k);
        }
        else QuestPaper.Sheet(sb, r, k);
        Color ink = (n.Dark ? Hex(0xF2DDCB) : Hex(0x3A2A1E)) * k, faint = (n.Dark ? Hex(0xD0605A) : Hex(0xA8342A)) * k;
        int x = r.X + 11, y = r.Y + 8;
        if (n.Thing is { } thing)
        {
            var at = new Rectangle(x, r.Y + (h - plate) / 2, plate, plate);
            sb.Fill(at, Hex(0xE4CFA0) * k);
            sb.Border(at, Hex(0xA8834E) * k);
            sb.Border(new Rectangle(at.X + 2, at.Y + 2, at.Width - 4, at.Height - 4), Hex(0xD2B47C) * k);
            float hop = MathF.Max(0, 1 - _t / 0.7f) * MathF.Abs(MathF.Sin(_t * 13)) * 7;
            sb.Draw(QuestPaper.Picture(thing), new Rectangle(at.X + 6, at.Y + 6 - (int)MathF.Round(hop), 32, 32), Color.White * k);
            // A glint goes over it.
            float g = _t % 2.6f / 0.5f;
            if (g < 1) sb.Fill(new Rectangle(at.X + 5 + (int)(g * 32), at.Y + 8 + (int)((1 - g) * 22), 2, 2), Color.White * (0.8f * k * MathF.Sin(g * MathF.PI)));
            x = at.Right + 9;
        }
        f.Draw(sb, n.Head, new Vector2(x, y), faint);
        sb.Fill(new Rectangle(x, y + 11, r.Right - 11 - x, 1), (n.Dark ? Hex(0x5E3A42) : Hex(0xD8C08C)) * k);
        y += 16;
        // The words come one after another, as if they were being read out.
        int shown = (int)(_pageT * 95), row = 0;
        foreach (var line in pages[_page])
        {
            if (shown <= 0) break;
            f.Draw(sb, shown >= line.Length ? line : line[..shown], new Vector2(x, y + row * 10), ink);
            shown -= line.Length;
            row++;
        }
        for (int i = 0; n.Pages.Length > 1 && i < n.Pages.Length; i++)
            sb.Fill(new Rectangle(r.Right - 12 - (n.Pages.Length - i) * 6, r.Bottom - 7, 3, 2), (i == _page ? Hex(0xA8342A) : Hex(0xCDB382)) * k);
        if (!n.Dark) sb.Draw(Sprites.SmallSeal(n.Folk), new Vector2(r.Right - 17, r.Y + 5), Color.White * k);
        if (key != null && _pageT > 1.2f && _gone <= 0) sb.KeyCap(new Vector2(r.Right - 7, r.Bottom - 9), key);
    }
}
