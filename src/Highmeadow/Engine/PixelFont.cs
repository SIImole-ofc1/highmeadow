using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// A hand-drawn proportional pixel font (capitals 7 px tall, with descenders),
/// baked into a texture at startup.
/// </summary>
public sealed class PixelFont
{
    public const int LineHeight = 10;
    const int Cell = 10;

    static readonly Dictionary<char, string> Glyphs = new()
    {
        ['A'] = ".###./#...#/#...#/#####/#...#/#...#/#...#",
        ['B'] = "####./#...#/#...#/####./#...#/#...#/####.",
        ['C'] = ".###./#...#/#..../#..../#..../#...#/.###.",
        ['D'] = "####./#...#/#...#/#...#/#...#/#...#/####.",
        ['E'] = "#####/#..../#..../####./#..../#..../#####",
        ['F'] = "#####/#..../#..../####./#..../#..../#....",
        ['G'] = ".###./#...#/#..../#.###/#...#/#...#/.####",
        ['H'] = "#...#/#...#/#...#/#####/#...#/#...#/#...#",
        ['I'] = "###/.#./.#./.#./.#./.#./###",
        ['J'] = "..###/...#./...#./...#./#..#./#..#./.##..",
        ['K'] = "#...#/#..#./#.#../##.../#.#../#..#./#...#",
        ['L'] = "#..../#..../#..../#..../#..../#..../#####",
        ['M'] = "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#",
        ['N'] = "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#",
        ['O'] = ".###./#...#/#...#/#...#/#...#/#...#/.###.",
        ['P'] = "####./#...#/#...#/####./#..../#..../#....",
        ['Q'] = ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#",
        ['R'] = "####./#...#/#...#/####./#.#../#..#./#...#",
        ['S'] = ".####/#..../#..../.###./....#/....#/####.",
        ['T'] = "#####/..#../..#../..#../..#../..#../..#..",
        ['U'] = "#...#/#...#/#...#/#...#/#...#/#...#/.###.",
        ['V'] = "#...#/#...#/#...#/#...#/#...#/.#.#./..#..",
        ['W'] = "#...#/#...#/#...#/#.#.#/#.#.#/#.#.#/.#.#.",
        ['X'] = "#...#/#...#/.#.#./..#../.#.#./#...#/#...#",
        ['Y'] = "#...#/#...#/.#.#./..#../..#../..#../..#..",
        ['Z'] = "#####/....#/...#./..#../.#.../#..../#####",

        ['a'] = "...../...../.###./....#/.####/#...#/.####",
        ['b'] = "#..../#..../####./#...#/#...#/#...#/####.",
        ['c'] = "...../...../.###./#..../#..../#...#/.###.",
        ['d'] = "....#/....#/.####/#...#/#...#/#...#/.####",
        ['e'] = "...../...../.###./#...#/#####/#..../.###.",
        ['f'] = "..##/.#../####/.#../.#../.#../.#..",
        ['g'] = "...../...../.####/#...#/#...#/#...#/.####/....#/.###.",
        ['h'] = "#..../#..../####./#...#/#...#/#...#/#...#",
        ['i'] = "#/./#/#/#/#/#",
        ['j'] = "..#/.../..#/..#/..#/..#/..#/#.#/.#.",
        ['k'] = "#.../#.../#..#/#.#./##../#.#./#..#",
        ['l'] = "#./#./#./#./#./#./.#",
        ['m'] = "...../...../##.#./#.#.#/#.#.#/#.#.#/#.#.#",
        ['n'] = "...../...../####./#...#/#...#/#...#/#...#",
        ['o'] = "...../...../.###./#...#/#...#/#...#/.###.",
        ['p'] = "...../...../####./#...#/#...#/#...#/####./#..../#....",
        ['q'] = "...../...../.####/#...#/#...#/#...#/.####/....#/....#",
        ['r'] = "...../...../#.##./##..#/#..../#..../#....",
        ['s'] = "...../...../.####/#..../.###./....#/####.",
        ['t'] = ".#../.#../####/.#../.#../.#../..##",
        ['u'] = "...../...../#...#/#...#/#...#/#...#/.####",
        ['v'] = "...../...../#...#/#...#/#...#/.#.#./..#..",
        ['w'] = "...../...../#...#/#...#/#.#.#/#.#.#/.#.#.",
        ['x'] = "...../...../#...#/.#.#./..#../.#.#./#...#",
        ['y'] = "...../...../#...#/#...#/#...#/#...#/.####/....#/.###.",
        ['z'] = "...../...../#####/...#./..#../.#.../#####",

        ['0'] = ".###./#...#/#..##/#.#.#/##..#/#...#/.###.",
        ['1'] = ".#./##./.#./.#./.#./.#./###",
        ['2'] = ".###./#...#/....#/...#./..#../.#.../#####",
        ['3'] = "#####/...#./..#../...#./....#/#...#/.###.",
        ['4'] = "...#./..##./.#.#./#..#./#####/...#./...#.",
        ['5'] = "#####/#..../####./....#/....#/#...#/.###.",
        ['6'] = "..##./.#.../#..../####./#...#/#...#/.###.",
        ['7'] = "#####/....#/...#./..#../.#.../.#.../.#...",
        ['8'] = ".###./#...#/#...#/.###./#...#/#...#/.###.",
        ['9'] = ".###./#...#/#...#/.####/....#/...#./.##..",

        ['.'] = "././././././#",
        [','] = "../../../../../.#/.#/#.",
        [':'] = "././#/././#/.",
        [';'] = "../../.#/../../.#/.#/#.",
        ['!'] = "#/#/#/#/#/./#",
        ['?'] = ".###./#...#/....#/...#./..#../...../..#..",
        ['\''] = "#/#/./././././.",
        ['"'] = "#.#/#.#/.../.../.../.../...",
        ['-'] = "..../..../..../####/..../..../....",
        ['+'] = "...../...../..#../.###./..#../...../.....",
        ['/'] = "....#/...#./...#./..#../.#.../.#.../#....",
        ['('] = ".#/#./#./#./#./#./.#",
        [')'] = "#./.#/.#/.#/.#/.#/#.",
        ['%'] = "##..#/##.#./...#./..#../.#.../.#.##/#..##",
        ['$'] = "..#../.####/#.#../.###./..#.#/####./..#..",
        ['#'] = ".#.#./#####/.#.#./.#.#./.#.#./#####/.#.#.",
        ['&'] = ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#",
        ['*'] = "...../#.#.#/.###./#####/.###./#.#.#/.....",
        ['<'] = "...#/..#./.#../#.../.#../..#./...#",
        ['>'] = "#.../.#../..#./...#/..#./.#../#...",
        ['='] = "..../..../####/..../####/..../....",
        ['['] = "##/#./#./#./#./#./##",
        [']'] = "##/.#/.#/.#/.#/.#/##",
        ['_'] = "...../...../...../...../...../...../#####",
        ['~'] = "...../...../.#.../#.#.#/...#./...../.....",
        ['@'] = ".###./#...#/#.###/#.#.#/#.##./#..../.###.",
        // A few symbols the HUD uses: heart, arrow, middle dot, multiplication sign.
        ['♥'] = "...../.#.#./#####/#####/.###./..#../.....",
        ['♣'] = "...../##.##/##.##/..#../##.##/##.##/...#.",
        ['►'] = "#.../##../###./####/###./##../#...",
        ['◄'] = "...#/..##/.###/####/.###/..##/...#",
        ['·'] = "./././#/./././.",
        ['×'] = "...../...../#...#/.#.#./..#../.#.#./#...#",
        ['♪'] = "..#../..##./..#.#/..#../###../###../.....",
        ['★'] = "..#../..#../#####/.###./.#.#./#...#/.....",
    };

    readonly Sprite _atlas;
    readonly Dictionary<char, Rectangle> _src = new();
    readonly Dictionary<char, int> _width = new();

    public PixelFont(GraphicsDevice gd)
    {
        int cols = 16, rows = (Glyphs.Count + cols - 1) / cols;
        var canvas = new Canvas(cols * Cell, rows * Cell);
        int i = 0;
        foreach (var (ch, data) in Glyphs)
        {
            var lines = data.Split('/');
            int w = lines.Max(l => l.Length);
            // Trim empty columns on both sides so the font is proportional.
            int left = 0, right = w - 1;
            while (left < w && lines.All(l => left >= l.Length || l[left] != '#')) left++;
            while (right > left && lines.All(l => right >= l.Length || l[right] != '#')) right--;
            int gw = Math.Max(1, right - left + 1);

            int cx = i % cols * Cell, cy = i / cols * Cell;
            for (int y = 0; y < lines.Length; y++)
                for (int x = left; x <= right && x < lines[y].Length; x++)
                    if (lines[y][x] == '#') canvas.Set(cx + x - left, cy + y, Color.White);

            _src[ch] = new Rectangle(cx, cy, gw, Cell);
            _width[ch] = gw;
            i++;
        }
        _atlas = canvas.ToTexture(gd);
    }

    /// <summary>True if the font can draw this character, for text typed into name fields.</summary>
    public bool Has(char c) => c == ' ' || _src.ContainsKey(c);

    int Advance(char c) => c == ' ' ? 3 : (_width.TryGetValue(c, out int w) ? w : _width['?']) + 1;

    /// <summary>How far the pen moves after this character, in font pixels.</summary>
    public int AdvanceOf(char c) => Advance(c);

    /// <summary>How many columns of pixels this character has (0 for a space).</summary>
    public int GlyphWidth(char c) => c == ' ' ? 0 : _width.TryGetValue(c, out int w) ? w : _width['?'];

    /// <summary>
    /// Part of one character: columns <paramref name="col"/> on, <paramref name="cols"/> wide, rows <paramref name="row"/>
    /// on, <paramref name="rows"/> high. For text coloured pixel by pixel, such as gold that shines.
    /// </summary>
    public void DrawPart(SpriteBatch sb, char c, Vector2 pos, Color color, int scale, int col, int cols, int row, int rows)
    {
        if (c == ' ') return;
        var src = _src.TryGetValue(c, out var r) ? r : _src['?'];
        cols = Math.Min(cols, src.Width - col);
        rows = Math.Min(rows, src.Height - row);
        if (cols <= 0 || rows <= 0) return;
        sb.Draw(_atlas, new Rectangle((int)pos.X + col * scale, (int)pos.Y + row * scale, cols * scale, rows * scale),
            new Rectangle(src.X + col, src.Y + row, cols, rows), color);
    }

    public int Measure(string text)
    {
        int best = 0, cur = 0;
        foreach (char c in text)
        {
            if (c == '\n')
            {
                best = Math.Max(best, cur);
                cur = 0;
                continue;
            }
            cur += Advance(c);
        }
        return Math.Max(best, cur) - (text.Length > 0 ? 1 : 0);
    }

    public void Draw(SpriteBatch sb, string text, Vector2 pos, Color color, int scale = 1)
    {
        float x = pos.X, y = pos.Y;
        foreach (char c in text)
        {
            if (c == '\n')
            {
                x = pos.X;
                y += LineHeight * scale;
                continue;
            }
            if (c != ' ')
            {
                var src = _src.TryGetValue(c, out var r) ? r : _src['?'];
                sb.Draw(_atlas, new Rectangle((int)x, (int)y, src.Width * scale, src.Height * scale), src, color);
            }
            x += Advance(c) * scale;
        }
    }

    public void DrawShadowed(SpriteBatch sb, string text, Vector2 pos, Color color, Color shadow, int scale = 1)
    {
        Draw(sb, text, pos + new Vector2(scale, scale), shadow, scale);
        Draw(sb, text, pos, color, scale);
    }

    public void DrawOutlined(SpriteBatch sb, string text, Vector2 pos, Color color, Color outline, int scale = 1)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    Draw(sb, text, pos + new Vector2(dx * scale, dy * scale), outline, scale);
        Draw(sb, text, pos, color, scale);
    }

    /// <summary>
    /// One line of text turned and scaled about its centre, for a title that tilts and breathes. Each pixel of the
    /// font becomes <paramref name="scale"/> screen pixels; draw it with point sampling to keep the pixels crisp.
    /// An outline goes round it when <paramref name="outline"/> is given.
    /// </summary>
    public void DrawTurned(SpriteBatch sb, string text, Vector2 center, float scale, float turn, Color color, Color? outline = null)
    {
        float w = Measure(text), h = 7;
        var right = new Vector2(MathF.Cos(turn), MathF.Sin(turn));
        var down = new Vector2(-right.Y, right.X);
        void Pass(Vector2 nudge, Color col)
        {
            float x = 0;
            foreach (char c in text)
            {
                if (c != ' ')
                {
                    var src = _src.TryGetValue(c, out var r) ? r : _src['?'];
                    var local = new Vector2(x - w / 2, -h / 2) + nudge;
                    var at = center + (right * local.X + down * local.Y) * scale;
                    sb.Draw(_atlas, at, src, col, turn, Vector2.Zero, scale, SpriteEffects.None, 0);
                }
                x += Advance(c);
            }
        }
        if (outline is { } o)
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) Pass(new Vector2(dx, dy), o);
        Pass(Vector2.Zero, color);
    }

    public void DrawCentered(SpriteBatch sb, string text, Vector2 center, Color color, int scale = 1)
    {
        int w = Measure(text) * scale;
        Draw(sb, text, new Vector2(MathF.Round(center.X - w / 2f), center.Y), color, scale);
    }

    /// <summary>Breaks text into lines no wider than maxWidth pixels.</summary>
    public List<string> Wrap(string text, int maxWidth)
    {
        var lines = new List<string>();
        foreach (var para in text.Split('\n'))
        {
            var line = "";
            foreach (var word in para.Split(' '))
            {
                var attempt = line.Length == 0 ? word : line + " " + word;
                if (Measure(attempt) > maxWidth && line.Length > 0)
                {
                    lines.Add(line);
                    line = word;
                }
                else line = attempt;
            }
            lines.Add(line);
        }
        return lines;
    }
}
