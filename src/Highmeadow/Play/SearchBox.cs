using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A line to write in over a list, with a glass in front of it. A click or F puts the pen on it, and from then on every
/// letter goes into it; Enter puts the pen down again, and Esc wipes it out.
/// </summary>
public sealed class SearchBox
{
    const int Most = 22;
    float _caret;

    public string Text { get; private set; } = "";
    /// <summary>The pen's on it: letters go in here and nowhere else.</summary>
    public bool Typing { get; private set; }

    public void Clear() => (Text, Typing) = ("", false);
    public void Stop() => Typing = false;
    public void Write(string text) => Text = text;

    static Rectangle Cross(Rectangle r) => new(r.Right - 13, r.Y, 13, r.Height);

    /// <summary>True if what's written has changed.</summary>
    public bool Update(Input input, Rectangle at, float dt, Action<string, float> sound)
    {
        _caret += dt;
        string was = Text;
        if (input.LeftPressed)
        {
            bool on = at.Contains(input.Mouse);
            if (on && Text.Length > 0 && Cross(at).Contains(input.Mouse)) { Clear(); sound("select", 0.5f); return true; }
            if (on && !Typing) sound("select", 0.5f);
            Typing = on;
            _caret = 0;
        }
        if (!Typing)
        {
            if (!input.Pressed(Keys.F)) return false;
            Typing = true;
            _caret = 0;
            sound("select", 0.5f);
            return false;   // (the F itself isn't meant to go in)
        }
        foreach (char c in input.Typed)
        {
            if (c == '\b') { if (Text.Length > 0) Text = Text[..^1]; }
            else if (Text.Length < Most && (char.IsLetterOrDigit(c) || c is '-' or '\'' || c == ' ' && Text.Length > 0)) Text += c;
            _caret = 0;
        }
        if (input.Pressed(Keys.Escape)) { Clear(); sound("select", 0.4f); }
        else if (input.Pressed(Keys.Enter) || input.Pressed(Keys.Tab)) { Typing = false; sound("select", 0.4f); }
        return Text != was;
    }

    /// <param name="empty">What it says while there's nothing in it.</param>
    public void Draw(SpriteBatch sb, Rectangle r, string empty, Point mouse)
    {
        var f = Gfx.Font;
        bool over = r.Contains(mouse);
        sb.Fill(r, Hex(0xFFF9E8) * (Typing ? 1 : over ? 0.85f : 0.6f));
        sb.Border(r, Typing ? Hex(0xD9A441) : Hex(0xC2A472));
        // The glass.
        var ink = Typing || Text.Length > 0 ? Hex(0x7A4A2A) : Hex(0xA88C62);
        int gx = r.X + 4, gy = r.Y + 3;
        sb.Fill(new Rectangle(gx + 1, gy, 3, 1), ink);
        sb.Fill(new Rectangle(gx + 1, gy + 4, 3, 1), ink);
        sb.Fill(new Rectangle(gx, gy + 1, 1, 3), ink);
        sb.Fill(new Rectangle(gx + 4, gy + 1, 1, 3), ink);
        sb.Fill(new Rectangle(gx + 5, gy + 5, 1, 1), ink);
        sb.Fill(new Rectangle(gx + 6, gy + 6, 1, 1), ink);
        int x = r.X + 14, y = r.Y + (r.Height - 9) / 2, room = r.Width - 14 - 14;
        string shown = Text;
        while (f.Measure(shown) > room) shown = shown[1..];
        if (shown.Length > 0) f.Draw(sb, shown, new Vector2(x, y), Gfx.TextDark);
        else if (!Typing) f.Draw(sb, empty, new Vector2(x, y), Hex(0xA08A66));
        if (Typing && _caret % 1 < 0.55f) sb.Fill(new Rectangle(x + (shown.Length == 0 ? 0 : f.Measure(shown) + 1), r.Y + 2, 1, r.Height - 4), Gfx.TextDark);
        if (Text.Length > 0)
        {
            var c = Cross(r);
            var line = c.Contains(mouse) ? Hex(0xB5452F) : Hex(0x9A7A50);
            for (int i = 0; i < 5; i++)
            {
                sb.Fill(new Rectangle(c.X + 4 + i, c.Y + 4 + i, 1, 1), line);
                sb.Fill(new Rectangle(c.X + 8 - i, c.Y + 4 + i, 1, 1), line);
            }
        }
    }
}
