using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Art.Rucksack;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The board along the bottom of the screen, with the torch, the tools and the superpowers in it: one piece of oak from end
/// to end. Its rails run all the way round and meet in every corner, carved posts stand between its parts, and in the
/// middle it's higher, with the bar of experience let into it. It's painted once, longer than it's ever wanted, and put
/// together from slices of that, so that the grain stays where it is while the board grows and shrinks under the pointer.
/// </summary>
public static class Toolbelt
{
    /// <summary>How high the board is, and by how much its middle stands out above that.</summary>
    public const int High = 28, Crown = 9;
    const int Rail = 5, All = 1000, From = 160, To = 800, End = 8, Bend = 14, PostW = 5, Row2 = Crown + High + 2;

    static Play.Print? _sheet;

    /// <summary>Starts painting it, on another thread.</summary>
    public static void GetReady() => _sheet ??= new Play.Print(Paint, ahead: true);

    // ───────────────────────── Painting it ─────────────────────────

    static Canvas Paint()
    {
        var c = new Canvas(All, Row2 + Crown + High + 1);
        // One whose middle is higher, with an end on either side; and below it one that's as high as that up to its right end.
        Board(c, 0, From, To, 1511);
        Board(c, Row2, From, All, 1512);
        // A post: two beads of oak with a brass stud between them.
        int y0 = Row2 + Crown + Rail, x0 = 40;
        for (int y = 0; y < High - 2 * Rail; y++)
            for (int x = 0; x < PostW; x++)
            {
                float t = x switch { 1 => 0.74f, 2 => 0.58f, 3 => 0.40f, _ => -1 };
                c.Set(x0 + x, y0 + y, t < 0 ? Hex(0x1E1009) : Of(Oak, t + (N.F(y / 9f, x / 1.2f, 1513, 2) - 0.5f) * 0.3f + (y is 0 or High - 2 * Rail - 1 ? -0.2f : 0)));
            }
        int sy = y0 + High / 2 - Rail - 2;
        for (int y = 0; y < 5; y++) for (int x = 0; x < PostW; x++) if (y is > 0 and < 4 || x is > 0 and < 4) c.Set(x0 + x, sy + y, Hex(0x1E1009));
        for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) c.Set(x0 + 1 + x, sy + 1 + y, Of(Brass, 0.95f - 0.17f * x - 0.21f * y));
        return c;
    }

    static void Board(Canvas c, int y0, int from, int to, int seed)
    {
        // The board's outline: long and low, higher from from to to, all its corners rounded and the two inner ones filled.
        bool In(int x, int y)
        {
            static bool Round(int x, int y, int l, int t, int r, int b, int cut)
            {
                if (x < l || x >= r || y < t || y >= b) return false;
                int dx = Math.Min(x - l, r - 1 - x), dy = Math.Min(y - t, b - 1 - y);
                return dx >= cut || dy >= cut || (cut - dx) * (cut - dx) + (cut - dy) * (cut - dy) <= cut * cut + 1;
            }
            if (x < 0 || x >= All) return false;
            if (Round(x, y, 0, Crown, All, Crown + High, 2) || Round(x, y, from, 0, to, Crown + 12, 3)) return true;
            int o = x < from ? from - 1 - x : x - to;
            return o is >= 0 and < 3 && y < Crown && Crown - 1 - y + o < 3 && !(o == 2 && y < Crown - 1);
        }
        for (int y = 0; y < Crown + High; y++)
            for (int x = 0; x < All; x++)
            {
                if (!In(x, y)) continue;
                // How far it is to the nearest spot outside, and which way.
                float best = 99, nx = 0, ny = 0;
                for (int j = -6; j <= 6; j++)
                    for (int i = -6; i <= 6; i++)
                        if (i * i + j * j < best && !In(x + i, y + j)) (best, nx, ny) = (i * i + j * j, i, j);
                float d = MathF.Sqrt(best);
                bool crown = x >= from + 3 && x < to - 3 && y < Crown + Rail;
                Color put;
                if (d < 1.2f) put = Hex(0x1E1009);
                else
                {
                    float len = MathF.Max(1, MathF.Sqrt(nx * nx + ny * ny)), light = (-nx * 0.34f - ny * 0.94f) / len, t;
                    bool up = d < 6 && MathF.Abs(nx) > MathF.Abs(ny);
                    float grain = up ? (N.F(y / 26f, x / 1.4f, seed, 3) - 0.5f) * 0.34f : (N.F(x / 34f, y / 1.4f, seed + 1, 3) - 0.5f) * 0.36f + (N.V(x / 80f, 3, seed + 2) - 0.5f) * 0.10f;
                    if (crown && d >= 2.2f || crown && !up)
                    {
                        // The high part: a rail as broad as the bar of experience and what's round it, with a groove for the bar.
                        t = y switch { 1 => 0.84f, 2 => 0.62f, <= 7 => 0.44f, 8 => 0.74f, 9 => 0.60f, 10 => 0.55f, 11 => 0.50f, 12 => 0.40f, _ => -1 };
                    }
                    else t = d switch { < 2.2f => 0.54f + 0.30f * light, < 3.2f => 0.53f + 0.09f * light, < 4.2f => 0.46f + 0.04f * light, < 5.2f => -1, _ => -2 };
                    if (t > 0) put = Of(Oak, t + grain + Dot(x, y) * 0.05f);
                    else if (t > -1.5f) put = Hex(0x2C180C);
                    else
                    {
                        // The plank between the rails, in their shadow.
                        float deep = y - Crown - Rail;
                        put = Of(Oak, 0.27f + (N.F(x / 40f, y / 1.7f, seed + 5, 3) - 0.5f) * 0.18f - 0.10f * MathF.Exp(-deep / 1.6f) + Dot(x, y) * 0.05f);
                    }
                }
                c.Set(x, y0 + y, put);
            }
    }

    // ───────────────────────── Putting it together ─────────────────────────

    /// <summary>
    /// Draws the board from left to right with its top at top; it's higher from high0 to high1 (up to its right end, if
    /// that's no further), and posts says where a post stands. still is a spot that stays where it is while it grows.
    /// False if it isn't painted yet.
    /// </summary>
    public static bool Draw(SpriteBatch sb, int left, int right, int top, int high0, int high1, int still, ReadOnlySpan<int> posts)
    {
        GetReady();
        if (_sheet!.Tex is not { } tex) return false;
        int y = top - Crown, h = High + Crown;
        bool toEnd = high1 >= right - End;
        sb.Draw(Gfx.Glow, new Rectangle(left - 6, top - 2, right - left + 12, High + 12), Color.Black * 0.3f);
        void Slice(int x, int w, int from, int row = 0) { if (w > 0) sb.Draw(tex, new Vector2(x, y), new Rectangle(from, row, w, h), Color.White); }
        // The left end, the low part as far as the bend, the bend, and the high part.
        int bend = high0 - Bend / 2;
        Slice(left, End, 0);
        Slice(left + End, bend - left - End, End + 4);
        Slice(bend, Bend, From - Bend / 2);
        int high = bend + Bend, last = toEnd ? right - End : high1 - Bend / 2, mid = (From + To) / 2;
        Slice(high, last - high, mid + high - still);
        if (toEnd) Slice(last, End, All - End, Row2);
        else
        {
            Slice(last, Bend, To - Bend / 2);
            Slice(last + Bend, right - End - last - Bend, To + Bend);
            Slice(right - End, End, All - End);
        }
        foreach (int x in posts) sb.Draw(tex, new Vector2(x, top + Rail), new Rectangle(40, Row2 + Crown + Rail, PostW, High - 2 * Rail), Color.White);
        return true;
    }

    /// <summary>A pocket let into the board, with old paper at its bottom: any size, its corners a little round.</summary>
    public static void Pocket(SpriteBatch sb, Rectangle r, bool chosen, int bit)
    {
        Rim(sb, r);
        if (!Frames.Paper(sb, r, bit)) sb.Fill(r, Hex(0xE9D3A6));
        if (chosen) sb.Fill(r, Hex(0xFFE49A) * 0.55f);
        // The rim's shadow in it, and its corners.
        var shade = Hex(0x5A3818);
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, 1), shade * 0.50f);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, 1), shade * 0.16f);
        sb.Fill(new Rectangle(r.X, r.Y + 1, 1, r.Height - 1), shade * 0.34f);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 1, r.Width - 1, 1), Color.White * 0.22f);
        Corners(sb, r, Hex(0x1E1009));
    }

    /// <summary>The dark edge round a pocket, with the light on its lower lip.</summary>
    public static void Rim(SpriteBatch sb, Rectangle r)
    {
        var ink = Hex(0x1E1009);
        sb.Fill(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), ink);
        sb.Fill(new Rectangle(r.X - 1, r.Y, r.Width + 2, r.Height), ink);
    }

    /// <summary>One pixel in each corner.</summary>
    public static void Corners(SpriteBatch sb, Rectangle r, Color c)
    {
        sb.Fill(new Rectangle(r.X, r.Y, 1, 1), c);
        sb.Fill(new Rectangle(r.Right - 1, r.Y, 1, 1), c);
        sb.Fill(new Rectangle(r.X, r.Bottom - 1, 1, 1), c);
        sb.Fill(new Rectangle(r.Right - 1, r.Bottom - 1, 1, 1), c);
    }

    /// <summary>A line round something, without its corners.</summary>
    public static void Ring(SpriteBatch sb, Rectangle r, Color c)
    {
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, 1), c);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 1, r.Width - 2, 1), c);
        sb.Fill(new Rectangle(r.X, r.Y + 1, 1, r.Height - 2), c);
        sb.Fill(new Rectangle(r.Right - 1, r.Y + 1, 1, r.Height - 2), c);
    }
}
