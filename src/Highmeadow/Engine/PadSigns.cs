using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Engine;

/// <summary>
/// The little pictures of a controller's buttons, as high as a key cap, for each kind of controller: the coloured letters
/// of an Xbox one, the cross, circle, square and triangle of a PlayStation one, the plain letters of a Switch one.
/// </summary>
public static class PadSigns
{
    public const int H = 11;
    const int Cell = 17;

    static Sprite? _sheet;
    static readonly int[,] Wide = new int[4, PadMap.Signs];

    static readonly Dictionary<char, string[]> Letters = new()
    {
        ['A'] = new[] { ".##.", "#..#", "####", "#..#", "#..#" }, ['B'] = new[] { "###.", "#..#", "###.", "#..#", "###." },
        ['X'] = new[] { "#..#", "#..#", ".##.", "#..#", "#..#" }, ['Y'] = new[] { "#.#", "#.#", ".#.", ".#.", ".#." },
        ['L'] = new[] { "#..", "#..", "#..", "#..", "###" }, ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" },
        ['Z'] = new[] { "###", "..#", ".#.", "#..", "###" }, ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." },
        ['b'] = new[] { "##.", "#.#", "##.", "#.#", "##." }, ['1'] = new[] { ".#", "##", ".#", ".#", ".#" },
        ['2'] = new[] { "##.", "..#", ".#.", "#..", "###" }, ['3'] = new[] { "##.", "..#", ".#.", "..#", "##." },
        ['+'] = new[] { "..#..", "..#..", "#####", "..#..", "..#.." }, ['-'] = new[] { "....", "....", "####", "....", "...." },
        // Signs: cross, circle, square, triangle, a menu's three lines, two sheets.
        ['x'] = new[] { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" }, ['o'] = new[] { ".###.", "#...#", "#...#", "#...#", ".###." },
        ['s'] = new[] { "#####", "#...#", "#...#", "#...#", "#####" }, ['t'] = new[] { "...#...", "..#.#..", "..#.#..", ".#...#.", "#######" },
        ['='] = new[] { "#####", ".....", "#####", ".....", "#####" }, ['v'] = new[] { "###..", "#.###", "###.#", "..#.#", "..###" },
        ['^'] = new[] { "#.#.#", "#.#.#", ".....", ".###.", "....." },
    };

    static int Write(Canvas c, string text, int mid, int y, Color ink, bool paint = true)
    {
        int w = -1;
        foreach (char ch in text) w += Letters[ch][0].Length + 1;
        int x = mid - w / 2;
        foreach (char ch in text)
        {
            var rows = Letters[ch];
            for (int r = 0; r < rows.Length && paint; r++)
                for (int k = 0; k < rows[r].Length; k++)
                    if (rows[r][k] == '#') c.Set(x + k, y + r, ink);
            x += rows[0].Length + 1;
        }
        return w;
    }

    static readonly Color Ink = Hex(0x1A1420), Dark = Hex(0x3A3444), Lit = Hex(0x6A6276), White = Hex(0xFFF6E2);

    static void Disc(Canvas c, int ox, uint face, string sign, Color ink)
    {
        // Eleven across: a rim of ink, a shine above, a shadow below.
        Color f = Hex(face);
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 11; x++)
            {
                float d = MathF.Sqrt((x - 5) * (x - 5) + (y - 5) * (y - 5));
                if (d > 5.6f) continue;
                c.Set(ox + x, y, d > 4.5f ? Ink : y <= 2 ? f.Mix(Color.White, 0.35f) : y >= 8 ? f.Mul(0.72f) : f);
            }
        Write(c, sign, ox + 5, 3, ink);
    }

    static void Tab(Canvas c, int ox, int w, bool trigger, string sign)
    {
        // A shoulder is rounded at the top, a trigger at the bottom.
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < w; x++)
            {
                int side = Math.Min(x, w - 1 - x), end = trigger ? 10 - y : y, other = trigger ? y : 10 - y;
                if (side + end < 3 || side + other < 1) continue;
                bool rim = side == 0 || y == 0 || y == 10 || side + end < 4;
                c.Set(ox + x, y, rim ? Ink : y == 1 ? Lit : y == 9 ? Dark.Mul(0.75f) : Dark);
            }
        Write(c, sign, ox + w / 2, 3, White);
    }

    static void Stick(Canvas c, int ox, string sign, bool pressed)
    {
        Disc(c, ox, 0x4A4456, sign, White);
        // Pressed in: a mark under it. Pushed about: a point at each side.
        if (pressed) { c.HLine(ox + 3, ox + 7, 9, Hex(0xF2C14E)); return; }
        foreach (var (x, y) in new[] { (5, 0), (5, 10), (0, 5), (10, 5) }) c.Set(ox + x, y, Hex(0xF2C14E));
    }

    static void CrossSign(Canvas c, int ox, int lit)
    {
        // lit: 0 up, 1 down, 2 left, 3 right, 4 both sides, 5 up and down, 6 all
        for (int y = 0; y < 11; y++)
            for (int x = 0; x < 11; x++)
            {
                bool v = x is >= 3 and <= 7, h = y is >= 3 and <= 7;
                if (!v && !h) continue;
                bool rim = v && !h && (x is 3 or 7 || y is 0 or 10) || h && !v && (y is 3 or 7 || x is 0 or 10);
                bool on = lit switch { 0 => y < 4, 1 => y > 6, 2 => x < 4, 3 => x > 6, 4 => x is < 4 or > 6, 5 => y is < 4 or > 6, _ => x is not (4 or 5 or 6) || y is not (4 or 5 or 6) };
                c.Set(ox + x, y, rim ? Ink : on ? (y < 5 ? Hex(0xFFE28A) : Hex(0xF2C14E)) : Dark);
            }
    }

    static Canvas Paint()
    {
        var c = new Canvas(Cell * PadMap.Signs, H * 4);
        for (int kind = 0; kind < 4; kind++)
        {
            var row = new Canvas(Cell * PadMap.Signs, H);
            for (int i = 0; i < PadMap.Signs; i++)
            {
                int ox = i * Cell, w = 11;
                var k = (PadKind)kind;
                switch (i)
                {
                    case (int)Pb.A or (int)Pb.B or (int)Pb.X or (int)Pb.Y:
                        if (k == PadKind.PlayStation) Disc(row, ox, 0x2E2A3A, "xost"[i].ToString(), Hex(new[] { 0x8CC0FFu, 0xFF8080u, 0xF4A0DCu, 0x7CE0B4u }[i]));
                        else if (k == PadKind.Xbox) Disc(row, ox, new[] { 0x58B03Cu, 0xD83C34u, 0x3478D8u, 0xE0A818u }[i], "ABXY"[i].ToString(), Color.White);
                        else Disc(row, ox, k == PadKind.Nintendo ? 0x4A4456u : 0xE4CC9Cu, "ABXY"[i].ToString(), k == PadKind.Nintendo ? White : Hex(0x3A2418));
                        break;
                    case (int)Pb.LB or (int)Pb.RB or (int)Pb.LT or (int)Pb.RT:
                        bool left = i is (int)Pb.LB or (int)Pb.LT, trigger = i >= (int)Pb.LT;
                        string s = left ? "L" : "R";
                        s = k switch { PadKind.Xbox => s + (trigger ? "T" : "b"), PadKind.Nintendo => trigger ? "Z" + s : s, _ => s + (trigger ? "2" : "1") };
                        w = s.Length == 1 ? 11 : 13;
                        Tab(row, ox, w, trigger, s);
                        break;
                    case (int)Pb.Back: Disc(row, ox, 0x4A4456, k switch { PadKind.Xbox => "v", PadKind.PlayStation => "^", _ => "-" }, White); break;
                    case (int)Pb.Start: Disc(row, ox, 0x4A4456, k == PadKind.Nintendo ? "+" : "=", White); break;
                    case (int)Pb.LS or PadMap.LeftStick: Stick(row, ox, "L", i == (int)Pb.LS); break;
                    case (int)Pb.RS or PadMap.RightStick: Stick(row, ox, "R", i == (int)Pb.RS); break;
                    case (int)Pb.Up or (int)Pb.Down or (int)Pb.Left or (int)Pb.Right: CrossSign(row, ox, i - (int)Pb.Up); break;
                    case PadMap.CrossSide: CrossSign(row, ox, 4); break;
                    case PadMap.CrossUp: CrossSign(row, ox, 5); break;
                    default: CrossSign(row, ox, 6); break;
                }
                Wide[kind, i] = w;
            }
            c.Blit(row, 0, kind * H);
        }
        return c;
    }

    /// <summary>Paints them. Once, before the first is needed.</summary>
    public static void Load(GraphicsDevice gd) => _sheet ??= Paint().ToTexture(gd);

    public static int Width(int sign) => Wide[(int)Pads.Kind, sign];
    public static int Width(int[] signs) { int w = signs.Length - 1; foreach (int s in signs) w += Width(s); return w; }

    public static void Draw(SpriteBatch sb, Vector2 pos, int sign, float alpha = 1)
    {
        if (_sheet != null) sb.Draw(_sheet, new Vector2((int)pos.X, (int)pos.Y), new Rectangle(sign * Cell, (int)Pads.Kind * H, Width(sign), H), Color.White * alpha);
    }

    public static void Draw(SpriteBatch sb, Vector2 pos, int[] signs, float alpha = 1)
    {
        foreach (int s in signs) { Draw(sb, pos, s, alpha); pos.X += Width(s) + 1; }
    }

    /// <summary>Highmeadow --padsigns OUT.png: all of them, big, to look at while working on them.</summary>
    public static int Proof(string[] args)
    {
        var c = Paint();
        const int s = 5;
        var o = new Canvas(c.W * s + 20, (c.H + 12) * s);
        for (int i = 0; i < o.Px.Length; i++) o.Px[i] = Hex(0x6E8E5C);
        for (int y = 0; y < o.H; y++)
            for (int x = 0; x < o.W; x++)
            {
                int row = y / s / (H + 3), py = y / s - row * (H + 3) - 1, px = (x - 10) / s;
                if (row < 4 && py >= 0 && py < H && px >= 0 && px < c.W && c.Has(px, row * H + py)) o.Set(x, y, c.Get(px, row * H + py));
            }
        Highmeadow.Art.Scenery.Proof.Save(args.Length > 1 ? args[1] : "padsigns.png", o.W, o.H, o.Px);
        return 0;
    }
}
