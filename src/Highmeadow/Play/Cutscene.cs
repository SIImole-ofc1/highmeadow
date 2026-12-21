using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A little cutscene for meeting someone who matters: black bars slide in, the camera eases in close
/// on them, and they talk, a line at a time, typed out in their own voice. E (or Enter, or a click)
/// finishes a line or goes on to the next; Esc skips the lot. When it's over the camera eases back
/// out and whatever comes next (their shop, usually) opens.
/// </summary>
public sealed class Cutscene
{
    public const float ZoomIn = 0.75f, ZoomOut = 0.45f, Close = 2f, TypeSpeed = 42;

    readonly string[] _lines;
    readonly float _voice;
    readonly Action<SpriteBatch, Rectangle, float, bool> _portrait;
    float _t, _typed, _out = -1, _blink;
    int _line;

    /// <summary>Who is talking, and what they are, under the name.</summary>
    public string Name { get; }
    public string Title { get; }
    /// <summary>The speaker's face, in world pixels: the camera closes in on it.</summary>
    public Func<Vector2> Focus { get; }
    /// <summary>What happens when it's over, such as their shop opening.</summary>
    public Action? Then { get; set; }
    /// <summary>Keeps the speaker moving while they talk.</summary>
    public Action<float>? Animate { get; set; }

    public Cutscene(string name, string title, Func<Vector2> focus, float voice, Action<SpriteBatch, Rectangle, float, bool> portrait, params string[] lines)
    {
        Name = name;
        Title = title;
        Focus = focus;
        _voice = voice;
        _portrait = portrait;
        _lines = lines.Length == 0 ? new[] { "..." } : lines;
    }

    /// <summary>A portrait of someone drawn like the farmer, from their look.</summary>
    public static Action<SpriteBatch, Rectangle, float, bool> Person(Appearance look) =>
        (sb, r, _, _) => sb.Draw(Sprites.FarmerSheet(look), new Rectangle(r.X + 4, r.Y - 2, 32, 56), Sprites.FarmerFrame(0, 0), Color.White);

    /// <summary>Someone's portrait, head and shoulders, moving their mouth while they talk.</summary>
    public static Action<SpriteBatch, Rectangle, float, bool> Bust(BustLook b) =>
        (sb, r, time, talking) => Portraits.Draw(sb, r, b, time, talking);

    public bool Done => _out >= ZoomOut;
    public bool Leaving => _out >= 0;
    public int Line => _line;
    public string Shown => _lines[_line][..(int)_typed];
    public bool Typing => _typed < _lines[_line].Length;

    static float Ease(float k)
    {
        k = Math.Clamp(k, 0, 1);
        return k * k * (3 - 2 * k);
    }

    /// <summary>0 at the start and end, 1 while they talk: the bars and the zoom follow it.</summary>
    public float Amount => _out >= 0 ? 1 - Ease(_out / ZoomOut) : Ease(_t / ZoomIn);

    /// <summary>How much bigger the world is drawn: up to twice its size.</summary>
    public float Zoom => 1 + (Close - 1) * Amount;

    /// <summary>Goes on to the next line, or finishes the one being typed (for the bot, and for a click).</summary>
    public void Next()
    {
        if (_out >= 0) return;
        if (Typing) _typed = _lines[_line].Length;
        else if (_line + 1 < _lines.Length)
        {
            _line++;
            _typed = 0;
        }
        else _out = 0;
    }

    public void Skip()
    {
        if (_out < 0) _out = 0;
    }

    public void Update(float dt, Input input, Action<string> sound, Action<float> babble)
    {
        _t += dt;
        _blink += dt;
        Animate?.Invoke(dt);
        if (_out >= 0)
        {
            _out += dt;
            return;
        }
        if (input.Cancel)
        {
            sound("menu");
            Skip();
            return;
        }
        // The words start as the camera settles.
        if (_t < ZoomIn * 0.7f) return;
        string line = _lines[_line];
        int before = (int)_typed;
        _typed = Math.Min(line.Length, _typed + dt * TypeSpeed);
        if ((int)_typed / 2 != before / 2 && (int)_typed < line.Length && char.IsLetter(line[(int)_typed]))
            babble(_voice + ((int)_typed * 7 % 5 - 2) * 0.04f);
        if (input.Confirm || input.InteractPressed || input.LeftPressed)
        {
            if (!Typing) sound("select");
            Next();
        }
    }

    public void Draw(SpriteBatch sb, int vw, int vh, float time)
    {
        float a = Amount;
        // Black bars, top and bottom.
        int bar = (int)MathF.Round(vh * 0.1f * a);
        sb.Fill(new Rectangle(0, 0, vw, bar), Color.Black);
        sb.Fill(new Rectangle(0, vh - bar, vw, bar), Color.Black);
        if (a < 0.6f) return;
        float fade = Math.Clamp((a - 0.6f) / 0.4f, 0, 1);

        // The speech panel: a portrait in a frame, the name and what they're saying.
        var f = Ui.Font;
        int w = Math.Min(vw - 24, 440), h = 70;
        var box = new Rectangle(vw / 2 - w / 2, vh - bar - h - 6 + (int)((1 - fade) * 10), w, h);
        sb.Fill(new Rectangle(box.X + 2, box.Y + 3, box.Width, box.Height), Color.Black * (0.35f * fade));
        sb.Fill(box, Hex(0x2A1E22) * (0.92f * fade));
        sb.Border(box, Hex(0xD9A441) * fade);
        var frame = new Rectangle(box.X + 8, box.Y + 8, 40, 54);
        sb.Fill(frame, Hex(0x3A2E3A) * fade);
        sb.Fill(new Rectangle(frame.X, frame.Bottom - 14, frame.Width, 14), Hex(0x4A5A3A) * fade);
        if (fade > 0.99f) _portrait(sb, frame, time, Typing && _out < 0);
        sb.Border(frame, Hex(0x8A6A3E) * fade);

        int tx = frame.Right + 10;
        f.DrawShadowed(sb, Name, new Vector2(tx, box.Y + 8), Hex(0xF2C14E) * fade, Color.Black * fade);
        if (Title.Length > 0)
            f.DrawShadowed(sb, Title, new Vector2(tx + f.Measure(Name) + 8, box.Y + 8), Hex(0xB9AE94) * fade, Color.Black * fade);
        var lines = f.Wrap(Shown, box.Right - 12 - tx);
        for (int i = 0; i < lines.Count && i < 4; i++)
            f.DrawShadowed(sb, lines[i], new Vector2(tx, box.Y + 22 + i * 10), Hex(0xF4EEDC) * fade, Color.Black * fade);

        // A bobbing arrow once the line is out; the last line shows what comes next.
        if (!Typing && _out < 0)
        {
            string hint = _line + 1 < _lines.Length ? "E" : "E  ok";
            float bob = MathF.Round(MathF.Sin(_blink * 6));
            f.Draw(sb, hint, new Vector2(box.Right - 8 - f.Measure(hint), box.Bottom - 12 + bob), Hex(0xD9A441) * fade);
        }
        string skip = "Esc  skip";
        f.Draw(sb, skip, new Vector2(vw - 8 - f.Measure(skip), Math.Max(2, bar / 2 - 4)), Hex(0x8A8078) * fade);
    }
}
