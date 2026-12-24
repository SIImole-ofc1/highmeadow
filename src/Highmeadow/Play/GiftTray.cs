using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Picking a present for somebody out of the bag: a tray with everything that would do, beside whoever it's for. What
/// the farmer has found out about their taste is marked on each thing, and their face says it too.
/// </summary>
public sealed class GiftTray
{
    const int Cols = 8, Rows = 4, Pitch = 21, Cell = 19;
    const int BoxW = Cols * Pitch + 28, BoxH = 206;
    const int FrameW = Sprites.BustW * 2 + 2 * Sprites.FrameEdge, FrameH = Sprites.BustH * 2 + 2 * Sprites.FrameEdge, Overlap = 5;

    /// <summary>Like a shop's list: over to the right, so that whoever it's for can be seen on the left.</summary>
    static Rectangle Box
    {
        get
        {
            int vw = HighmeadowGame.ViewW, whole = FrameW - Overlap + BoxW;
            int left = Math.Max((vw - whole) / 2, Math.Min(vw - whole - 24, vw / 2 - 90));
            return new Rectangle(Math.Max(4, left) + FrameW - Overlap, HighmeadowGame.ViewH / 2 - BoxH / 2, BoxW, BoxH);
        }
    }

    static Rectangle Frame => new(Box.X + Overlap - FrameW, Box.Y + 6, FrameW, FrameH);
    public static int LeftEdge => Frame.X;

    static int GridX => Box.X + 13;
    static int GridY => Box.Y + 45;

    Villager _who = new();
    LiveFace _face = new(Portraits.Bruno);
    List<ItemDef> _things = new();
    readonly Scroller _scroll = new();
    int _sel, _left;
    bool _birthday;
    float _t, _in;

    /// <summary>What happened: nothing yet, the farmer thought better of it, or picked something.</summary>
    public enum Move { None, Back, Give }

    /// <summary>The thing picked out.</summary>
    public ItemDef? Selected => _sel < _things.Count ? _things[_sel] : null;

    public void Open(GameState s, Villager who, LiveFace face)
    {
        (_who, _face, _sel, _t, _in) = (who, face, 0, 0, 0);
        // What they're known to love first, then what isn't known yet, and what they can't stand last.
        _things = Bonds.Givable(s.Inventory).OrderByDescending(d => Known(d) is { } t ? t switch { Taste.Loves => 6, Taste.Likes => 5, Taste.Fine => 3, Taste.Dislikes => 1, _ => 0 } : 4).ToList();
        _left = Bonds.GiftsLeft(who, s.Clock);
        _birthday = Bonds.IsBirthday(who, s.Clock);
        _scroll.Reset();
        Mind();
    }

    /// <summary>What they think of a thing, if the farmer has found out.</summary>
    Taste? Known(ItemDef d) => _who.Bond.Known.Contains(d.Id) ? Bonds.TasteFor(_who, d) : null;

    /// <summary>Their face at the sight of what's picked out, as far as the farmer knows them.</summary>
    void Mind() => _face.Feel(Selected is { } d && Known(d) is { } t
        ? t switch { Taste.Loves => Mood.Laugh, Taste.Likes => Mood.Happy, Taste.Fine => Mood.Calm, Taste.Dislikes => Mood.Thinking, _ => Mood.Cross }
        : Mood.Calm);

    Rectangle CellRect(int i) => new(GridX + i % Cols * Pitch, GridY + (int)MathF.Round((i / Cols - _scroll.Pos) * Pitch), Cell, Cell);
    static Rectangle Track => new(Box.Right - 12, GridY, 3, Rows * Pitch - 2);

    public Move Update(float dt, Input input, Action<string> sound)
    {
        _t += dt;
        _in = Math.Min(1, _in + dt * 5);
        _face.Update(dt);
        int rows = (_things.Count + Cols - 1) / Cols, was = _sel;
        if (input.Cancel || input.RightPressed || input.LeftPressed && input.MouseInView && !Box.Contains(input.Mouse) && !Frame.Contains(input.Mouse))
        {
            sound("menu");
            return Move.Back;
        }
        if (input.MenuLeft) _sel = (_sel + _things.Count - 1) % _things.Count;
        if (input.MenuRight) _sel = (_sel + 1) % _things.Count;
        if (input.MenuUp && _sel >= Cols) _sel -= Cols;
        if (input.MenuDown && _sel / Cols < rows - 1) _sel = Math.Min(_things.Count - 1, _sel + Cols);
        if (_sel != was) _scroll.Show(_sel / Cols, Rows, rows);
        if (input.Wheel != 0) _scroll.First -= input.Wheel;
        _scroll.Update(dt, input, Track, Rows, rows);
        bool give = _t > 0.2f && (input.Confirm || input.InteractPressed);
        var grid = new Rectangle(GridX, GridY, Cols * Pitch, Rows * Pitch);
        if (input.MouseInView && grid.Contains(input.Mouse) && !_scroll.Dragging)
            for (int i = 0; i < _things.Count; i++)
                if (CellRect(i).Contains(input.Mouse))
                {
                    if (input.MouseIdle < 0.1f) _sel = i;
                    if (input.LeftPressed) { _sel = i; give = true; }
                }
        if (_sel != was)
        {
            sound("select");
            Mind();
        }
        return give && Selected != null ? Move.Give : Move.None;
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        var box = Box;
        var frame = Frame;
        int slide = (int)MathF.Round((1 - _in) * (1 - _in) * 60);
        box.X += slide;
        sb.Panel(box);

        // The heading in a good hand, and how many presents they'd still take.
        string title = $"For {_who.Name}";
        int px = Lettering.Knows(title) ? Lettering.Fit(title, box.Width - 30, 15) : 0;
        if (px > 0) Lettering.Draw(sb, title, new Vector2(box.X + 14, box.Y + 25), px, Lettering.Brown);
        else f.Draw(sb, title, new Vector2(box.X + 14, box.Y + 12), Gfx.TextDark, 2);
        string left = _birthday ? "It's their birthday today!" : _left == 1 ? "one more present this week" : $"{_left} presents this week";
        if (_birthday) DrawCake(sb, box.X + 14, box.Y + 31, time);
        f.Draw(sb, left, new Vector2(box.X + (_birthday ? 27 : 14), box.Y + 32), _birthday ? Hex(0xB23A28) : Gfx.TextMid);

        // The tray.
        var well = new Rectangle(box.X + 11, GridY - 2, Cols * Pitch + 2, Rows * Pitch + 2);
        sb.Fill(well, Hex(0xD9C08C));
        sb.Fill(new Rectangle(well.X, well.Y, well.Width, 1), Hex(0xA8885A));
        sb.Fill(new Rectangle(well.X, well.Y, 1, well.Height), Hex(0xA8885A));
        Scroller.BeginClip(sb, new Rectangle(well.X + 1, well.Y + 1, well.Width - 1, well.Height - 1));
        for (int i = 0; i < _things.Count; i++)
        {
            var r = CellRect(i);
            r.X += slide;
            if (r.Bottom < well.Y || r.Y > well.Bottom) continue;
            bool sel = i == _sel;
            sb.Fill(r, sel ? Hex(0xFFE7A8) : Hex(0xEEDDB4));
            sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), sel ? Hex(0xD9A441) : Hex(0xC9AE7C));
            if (sel) sb.Border(r, Hex(0xD9502F));
            var def = _things[i];
            float bob = sel ? MathF.Round(MathF.Abs(MathF.Sin(_t * 4)) * 2) : 0;
            sb.Draw(Sprites.Icon(def.Id), new Vector2(r.X + 1, r.Y + 1 - bob), Color.White);
            if (Known(def) is { } taste) Mark(sb, r.Right - 8, r.Y, taste, Bonds.CanLove(_who));
        }
        Scroller.EndClip(sb);
        int rows = (_things.Count + Cols - 1) / Cols;
        var track = Track;
        track.X += slide;
        _scroll.DrawBar(sb, track, Rows, rows);

        // What's picked out, and what's known of what they think of it.
        int y = GridY + Rows * Pitch + 6;
        if (Selected is { } cur)
        {
            sb.Draw(Sprites.Icon(cur.Id), new Rectangle(box.X + 12, y + 1, 32, 32), Color.White);
            f.Draw(sb, cur.Name, new Vector2(box.X + 50, y + 2), Gfx.TextDark);
            var know = Known(cur);
            string says = know switch
            {
                Taste.Loves => $"{_who.Name} loves this.", Taste.Likes => $"{_who.Name} likes this.", Taste.Fine => $"{_who.Name} doesn't mind this.",
                Taste.Dislikes => $"{_who.Name} doesn't care for it.", Taste.Hates => $"{_who.Name} can't stand this.",
                _ => $"Will {_who.Name} like it? You'll find out.",
            };
            if (_who.Bond.LastGift == cur.Id) says += " It was your last present, too.";
            var lines = f.Wrap(says, box.Width - 62);
            for (int i = 0; i < lines.Count; i++)
                f.Draw(sb, lines[i], new Vector2(box.X + 50, y + 13 + i * (lines.Count > 2 ? 9 : 10)), know is Taste.Loves or Taste.Likes ? Hex(0xB23A28) : Gfx.TextMid);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 21, ("E", "give"), ("Esc", "not now"));

        sb.Draw(Gfx.Glow, new Rectangle(frame.X - 10, frame.Y - 4, frame.Width + 20, frame.Height + 16), Color.Black * 0.4f);
        _face.Draw(sb, frame.X + Sprites.FrameEdge, frame.Y + Sprites.FrameEdge, 2);
        sb.Draw(Sprites.PortraitFrame(2), new Vector2(frame.X, frame.Y), Color.White);
    }

    /// <summary>What somebody thinks of a thing, as a sign seven pixels wide: a heart, a pale heart, a dash or a cross. (From a friend and nothing else, clover leaves.)</summary>
    public static void Mark(SpriteBatch sb, int x, int y, Taste t, bool love)
    {
        void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(x + px, y + py, w, h), Hex(c));
        switch (t)
        {
            case Taste.Loves or Taste.Likes when !love:
                sb.Fill(new Rectangle(x, y, 7, 7), Hex(0xFFF8E4) * 0.7f);
                if (t == Taste.Loves) HeartToast.SmallLeaf(sb, x, y, 0x3F9428, 0x1C4A16, 0xA9DE78);
                else HeartToast.SmallLeaf(sb, x, y, 0xA9CF8C, 0x7CA562, 0xD6EFC0);
                break;
            case Taste.Loves or Taste.Likes:
            {
                uint line = t == Taste.Loves ? 0x7A1A16u : 0xA8685A, fill = t == Taste.Loves ? 0xE8402Eu : 0xF4B8A0, shine = t == Taste.Loves ? 0xFFB09Au : 0xFFE6D8;
                P(1, 0, 2, 1, line); P(4, 0, 2, 1, line); P(0, 1, 7, 3, line); P(1, 4, 5, 1, line); P(2, 5, 3, 1, line); P(3, 6, 1, 1, line);
                P(1, 1, 2, 3, fill); P(4, 1, 2, 3, fill); P(3, 2, 1, 4, fill); P(2, 4, 3, 1, fill);
                P(1, 1, 1, 1, shine);
                break;
            }
            case Taste.Fine:
                P(0, 2, 7, 3, 0x6A5238); P(1, 3, 5, 1, 0xF4E4C1);
                break;
            default:
            {
                uint line = t == Taste.Hates ? 0x4A1412u : 0x5A5048, fill = t == Taste.Hates ? 0xC03A2Eu : 0xA89C88;
                for (int i = 0; i < 6; i++) { P(i, i, 2, 2, line); P(5 - i, i, 2, 2, line); }
                for (int i = 1; i < 6; i++) { P(i, i, 1, 1, fill); P(6 - i, i, 1, 1, fill); }
                break;
            }
        }
    }

    /// <summary>A little cake with a candle: somebody's birthday.</summary>
    public static void DrawCake(SpriteBatch sb, int x, int y, float time, float a = 1)
    {
        void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(x + px, y + py, w, h), Hex(c) * a);
        P(0, 5, 11, 5, 0x5A2E1A); P(1, 4, 9, 1, 0x5A2E1A);
        P(1, 5, 9, 1, 0xFFF3E0); P(1, 6, 9, 3, 0xE8A0A0); P(2, 6, 1, 1, 0xFFF3E0); P(5, 6, 1, 2, 0xFFF3E0); P(8, 6, 1, 1, 0xFFF3E0);
        P(5, 2, 1, 3, 0xF4F0E0);
        bool flick = (int)(time * 7) % 3 == 0;
        P(5, flick ? 0 : 1, 1, 1, 0xFFE070); P(5, 1, 1, 1, 0xFF9A30);
    }
}
