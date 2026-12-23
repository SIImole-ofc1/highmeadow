using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Engine;

/// <summary>
/// A board of letters for typing with a controller: names, messages, join codes. The cross or the left stick goes over the
/// letters, and what's chosen is typed as if it came from the keyboard, so it works in every field there is.
/// </summary>
public sealed class PadBoard
{
    static readonly string[][] Pages =
    {
        new[] { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.?" },
        new[] { "1234567890", "QWERTYUIOP", "ASDFGHJKL'", "ZXCVBNM,.!" },
        new[] { "1234567890", "@#&-_+=*/%", "()[]:;\"!?~", "$<>{}|^,.'" },
    };
    const int KeyW = 25, KeyH = 16, Cols = 10, Rows = 5;
    // The last row: which columns each of its keys takes.
    static readonly (int From, int To, string Name)[] Last = { (0, 1, "Abc"), (2, 3, "#&!"), (4, 6, "Space"), (7, 7, "\b"), (8, 9, "Done") };

    int _page, _x, _y = 1;
    float _t, _press = 9;
    bool _once;   // capitals for one letter
    public bool Open { get; private set; }

    /// <summary>What a press on it means: keys the page gets to feel, besides the letters.</summary>
    public enum Does { Nothing, Enter, Close }

    public void Show() { if (!Open) (Open, _page, _x, _y, _t) = (true, 0, 4, 2, 0); }
    public void Hide() => Open = false;

    public void Tick(float dt) { _t = Math.Clamp(_t + (Open ? dt : -dt) / 0.14f, 0, 1); _press += dt; }
    public bool Shown => _t > 0;

    static int Key(int col) => Array.FindIndex(Last, k => col >= k.From && col <= k.To);

    /// <summary>One press of a button. Letters go to type.</summary>
    public Does Press(Pb b, Action<char> type)
    {
        switch (b)
        {
            case Pb.Left: _x = _y == Rows - 1 ? Last[(Key(_x) + Last.Length - 1) % Last.Length].From : (_x + Cols - 1) % Cols; break;
            case Pb.Right: _x = _y == Rows - 1 ? Last[(Key(_x) + 1) % Last.Length].From : (_x + 1) % Cols; break;
            case Pb.Up: _y = (_y + Rows - 1) % Rows; break;
            case Pb.Down: _y = (_y + 1) % Rows; break;
            case Pb.X: type('\b'); break;
            case Pb.Y: type(' '); break;
            case Pb.LB or Pb.LS: Caps(); break;
            case Pb.RB or Pb.RS: Signs(); break;
            case Pb.Start or Pb.RT: Open = false; return Does.Enter;
            case Pb.B: Open = false; return Does.Close;
            case Pb.A:
                _press = 0;
                if (_y < Rows - 1)
                {
                    type(Pages[_page][_y][_x]);
                    if (_once) (_page, _once) = (0, false);
                    break;
                }
                switch (Key(_x))
                {
                    case 0: Caps(); break;
                    case 1: Signs(); break;
                    case 2: type(' '); break;
                    case 3: type('\b'); break;
                    default: Open = false; return Does.Enter;
                }
                break;
        }
        return Does.Nothing;
    }

    // Once for one capital, twice for all of them, and once more for small ones.
    void Caps() => (_page, _once) = _page != 1 ? (1, true) : _once ? (1, false) : (0, false);
    void Signs() => (_page, _once) = (_page == 2 ? 0 : 2, false);

    public Rectangle Box(int lift) => new((HighmeadowGame.ViewW - Cols * KeyW - 14) / 2, HighmeadowGame.ViewH - lift - Rows * KeyH - 34, Cols * KeyW + 14, Rows * KeyH + 28);

    public void Draw(SpriteBatch sb, int lift)
    {
        if (_t <= 0) return;
        float a = _t * _t * (3 - 2 * _t);
        var box = Box(lift);
        box.Y += (int)((1 - a) * 30);
        // A board of dark wood, with the letters on squares of parchment.
        sb.Fill(new Rectangle(box.X + 2, box.Y + 3, box.Width, box.Height), Color.Black * (0.35f * a));
        sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x170C08) * a);
        sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x170C08) * a);
        sb.Fill(new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2), Hex(0x4A2D1A) * a);
        sb.Fill(new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, 1), Hex(0x8A5E38) * a);
        sb.Fill(new Rectangle(box.X + 1, box.Bottom - 3, box.Width - 2, 2), Hex(0x2A170D) * a);
        for (int i = 0; i < 26; i++) sb.Fill(new Rectangle(box.X + 5 + i * 53 % (box.Width - 24), box.Y + 4 + i * 31 % (box.Height - 8), 6 + i * 5 % 12, 1), Hex(0x3A2214) * a);
        var f = Gfx.Font;
        void Cap(Rectangle r, string text, bool on)
        {
            bool down = on && _press < 0.09f;
            if (down) r.Y++;
            sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x170C08) * a);
            sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x170C08) * a);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), (on ? Hex(0xFFE08A) : Hex(0xF4E4C1)) * a);
            sb.Fill(new Rectangle(r.X + 1, r.Bottom - 3, r.Width - 2, 2), (on ? Hex(0xD89A34) : Hex(0xBFA57A)) * a);
            if (text == "\b")
            {
                // An arrow back.
                int mx = r.Center.X, my = r.Y + 6;
                for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(mx - 4 + i, my - i, 1, i * 2 + 1), Hex(0x4A2D1A) * a);
                sb.Fill(new Rectangle(mx, my - 1, 5, 3), Hex(0x4A2D1A) * a);
            }
            else f.Draw(sb, text, new Vector2(r.X + (r.Width - f.Measure(text)) / 2, r.Y + 3), Hex(0x4A2D1A) * a);
        }
        int left = box.X + 7, top = box.Y + 5;
        for (int y = 0; y < Rows - 1; y++)
            for (int x = 0; x < Cols; x++)
                Cap(new Rectangle(left + x * KeyW, top + y * KeyH, KeyW - 2, KeyH - 2), Pages[_page][y][x].ToString(), Open && _x == x && _y == y);
        for (int i = 0; i < Last.Length; i++)
        {
            var (from, to, name) = Last[i];
            if (i == 0) name = _page == 1 ? _once ? "Abc" : "ABC" : "abc";
            Cap(new Rectangle(left + from * KeyW, top + (Rows - 1) * KeyH, (to - from + 1) * KeyW - 2, KeyH - 2), name, Open && _y == Rows - 1 && Key(_x) == i);
        }
        // What the buttons do, along its lower edge.
        int hx = left, hy = box.Bottom - 15;
        foreach (var (b, what) in new[] { (PadMap.Yes, "type"), (Pb.X, "back"), (Pb.Y, "space"), (Pb.LB, "Abc"), (Pb.Start, "done"), (PadMap.Back, "close") })
        {
            PadSigns.Draw(sb, new Vector2(hx, hy), (int)b, a);
            hx += PadSigns.Width((int)b) + 2;
            f.Draw(sb, what, new Vector2(hx, hy + 2), Hex(0xFFF3D6) * a);
            hx += f.Measure(what) + 7;
        }
    }
}
