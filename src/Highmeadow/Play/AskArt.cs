using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>The pictures over the little questions: the bedroom with the evening in its window, and a coop as it is and as it could be.</summary>
static class AskArt
{
    public const int BedW = 164, BedH = 58;
    static readonly Rectangle Pane = new(20, 9, 34, 24);
    static Print? _room;
    static readonly Print?[] Cats = new Print?[2];

    /// <summary>The bedroom: the sky as it is outside, a candle, and the cat, who's in bed already.</summary>
    public static void Bedroom(SpriteBatch sb, Rectangle r, GameState s, float time, bool yes)
    {
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x4A2C18));
        var pane = new Rectangle(r.X + Pane.X, r.Y + Pane.Y, Pane.Width, Pane.Height);
        float night = SkyDial.Sky(sb, pane, s, time);
        sb.Fill(new Rectangle(pane.X, pane.Bottom - 5, pane.Width, 5), Color.Lerp(Hex(0x5E9E44), Hex(0x1C2A48), night));
        SkyDial.Falling(sb, pane, s, time);
        var tint = Color.Lerp(Color.White, Hex(0xA8A4CC), night * 0.75f);
        if ((_room ??= new Print(Room)).Tex is { } room) sb.Draw(room, new Vector2(r.X, r.Y), tint);
        int breath = MathF.Sin(time * 1.7f) > 0.2f ? 1 : 0;
        if ((Cats[breath] ??= new Print(() => Cat(breath))).Tex is { } cat) sb.Draw(cat, new Vector2(r.X + 90, r.Y + 15), Color.Lerp(tint, Color.White, 0.4f));
        // The candle: lit in the evening, blown out once it's decided.
        int cx = r.X + 68, cy = r.Y + 24;
        if (night > 0.2f)
        {
            int lean = MathF.Sin(time * 9) + MathF.Sin(time * 5.3f) > 0.9f ? 1 : 0;
            sb.Fill(new Rectangle(cx, cy - 1, 2, 3), Hex(0xFFB03A));
            sb.Fill(new Rectangle(cx + lean, cy - 3, 1, 2), Hex(0xFFD86A));
            sb.Fill(new Rectangle(cx, cy, 1, 1), Hex(0xFFF6D0));
        }
        // Snoring, if the answer looks like being yes.
        if (yes)
            for (int i = 0; i < 3; i++)
            {
                float life = (time * 0.4f + i / 3f) % 1;
                Gfx.Font.Draw(sb, "z", new Vector2(r.X + 100 + MathF.Round(life * 9 + MathF.Sin(life * 7 + i) * 2), r.Y + 13 - MathF.Round(life * 14)), Color.White * (MathF.Sin(life * MathF.PI) * 0.9f));
            }
    }

    /// <summary>A coop or barn as it stands, and beside it with a loft more.</summary>
    public static void Loft(SpriteBatch sb, Rectangle r, Building b, int season)
    {
        int feet = r.Bottom - 7;
        sb.Fill(r, season == 3 ? Hex(0xC4DCEE) : Hex(0xA6DCF2));
        for (int y = 0; y < 18; y += 3) sb.Fill(new Rectangle(r.X, feet - 21 + y, r.Width, 3), Color.Lerp(season == 3 ? Hex(0xC4DCEE) : Hex(0xA6DCF2), Hex(0xFFF4D8), y / 18f));
        var grass = season switch { 0 => Hex(0x8CC85A), 1 => Hex(0x6CB848), 2 => Hex(0xC8A24A), _ => Hex(0xEEF4FA) };
        sb.Fill(new Rectangle(r.X, feet - 5, r.Width, r.Bottom - feet + 5), grass);
        sb.Fill(new Rectangle(r.X, feet - 5, r.Width, 1), Color.Lerp(grass, Color.White, 0.3f));
        for (int i = 0; i < r.Width / 5; i++) sb.Fill(new Rectangle(r.X + 2 + i * 5 + i * 3 % 4, feet - 2 + i * 7 % 6, 2, 1), grass.Mul(0.85f));
        void House(int grown, int cx)
        {
            var (tex, height) = Sprites.BuildingSprite(b.Kind, season, grown);
            sb.Fill(new Rectangle(cx - tex.Width / 2 + 2, feet - 1, tex.Width - 2, 3), Color.Black * 0.18f);
            sb.Draw(tex, new Vector2(cx - tex.Width / 2, feet - tex.Height), Color.White);
        }
        House(b.Lofts, r.X + r.Width / 4);
        House(b.Lofts + 1, r.Right - r.Width / 4);
        var at = new Point(r.Center.X, feet - 18);
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(at.X + 2 + i, at.Y - 4 + i, 1, 9 - i * 2), Hex(0xD9502F));
        sb.Fill(new Rectangle(at.X - 6, at.Y - 1, 8, 3), Hex(0xD9502F));
        sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x4A2C18));
    }

    /// <summary>How high the picture has to be for the taller of the two.</summary>
    public static Point LoftSize(Building b, int season)
    {
        var tex = Sprites.BuildingSprite(b.Kind, season, b.Lofts + 1).Tex;
        return new Point(tex.Width * 2 + 34, tex.Height + 14);
    }

    static Canvas Room()
    {
        var c = new Canvas(BedW, BedH);
        const int floor = 45;
        for (int y = 0; y < floor; y++)
            for (int x = 0; x < BedW; x++)
            {
                int log = y / 7;
                var wood = (y % 7) switch { 0 => Hex(0x5E3A20), 1 => Hex(0xB47E4A), 6 => Hex(0x7E5230), _ => Hex(0x9A6839) };
                if (y % 7 > 1 && Noise.Smooth(x * 0.13f, y * 1.3f, 641) > 0.7f) wood = wood.Mul(0.92f);
                if (y % 7 != 0 && (x + log * 53) % 97 == 0) wood = Hex(0x5E3A20);
                c.Set(x, y, wood);
            }
        for (int y = floor; y < BedH; y++)
            for (int x = 0; x < BedW; x++)
                c.Set(x, y, y == floor ? Hex(0x3E2614) : (y - floor) % 4 == 0 || (x + (y - floor) / 4 * 31) % 47 == 0 ? Hex(0x6A4224) : Hex(0x86562F));
        // The rug.
        for (int y = 49; y < 56; y++)
        {
            int slant = 55 - y;
            for (int x = 22 + slant; x < 78 + slant; x++) c.Set(x, y, y is 49 or 55 ? Hex(0x7E2A30) : y is 50 or 54 ? Hex(0xE8D6A8) : (x + y) % 8 < 2 ? Hex(0xE0A83C) : Hex(0xB8433F));
            if (y % 2 == 0) { c.HLine(20 + slant, 21 + slant, y, Hex(0xE8D6A8)); c.HLine(78 + slant, 79 + slant, y, Hex(0xE8D6A8)); }
        }

        // The window: a frame with a cross in it, curtains, and a pot of flowers on the sill.
        var w = Pane;
        c.Rect(w.X - 3, w.Y - 3, w.Width + 6, w.Height + 6, Hex(0x4E301C));
        c.Rect(w.X - 2, w.Y - 2, w.Width + 4, w.Height + 4, Hex(0xE6D2A6));
        for (int y = w.Y; y < w.Bottom; y++) for (int x = w.X; x < w.Right; x++) c.Set(x, y, Color.Transparent);
        c.VLine(w.X + w.Width / 2, w.Y, w.Bottom - 1, Hex(0xE6D2A6)); c.HLine(w.X, w.Right - 1, w.Y + 11, Hex(0xE6D2A6));
        c.Rect(w.X - 5, w.Bottom + 1, w.Width + 10, 3, Hex(0xCFAE78)); c.HLine(w.X - 5, w.Right + 4, w.Bottom + 4, Hex(0x4E301C));
        c.HLine(w.X - 7, w.Right + 6, w.Y - 5, Hex(0x4E301C)); c.HLine(w.X - 7, w.Right + 6, w.Y - 4, Hex(0xC48E38));
        for (int y = w.Y - 3; y < w.Bottom + 1; y++)
        {
            // Tied back two thirds of the way down.
            float k = (y - w.Y + 3) / (float)(w.Height + 4);
            int wide = (int)(9 - 5.5f * MathF.Sin(Math.Min(1, k / 0.68f) * MathF.PI / 2) + (k > 0.68f ? (k - 0.68f) * 11 : 0));
            for (int i = 0; i <= wide; i++)
            {
                var cloth = MathF.Abs(k - 0.68f) < 0.03f ? Hex(0xF0C860) : i % 3 == 2 ? Hex(0x9E3440) : Hex(0xC84C52);
                c.Set(w.X - 4 + i, y, cloth); c.Set(w.Right + 3 - i, y, cloth);
            }
        }
        c.Rect(35, 29, 6, 5, Hex(0xB8623A)); c.HLine(34, 41, 29, Hex(0xD67E4C));
        foreach (var (x, y, col) in new[] { (35, 26, 0xF6D34Au), (38, 24, 0xF08AB0u), (41, 26, 0xF6D34Au) }) { c.VLine(x, y + 1, 28, Hex(0x4E8A3C)); c.Rect(x - 1, y - 1, 2, 2, Hex(col)); }

        // The table with the candle.
        c.Rect(61, 32, 16, 3, Hex(0xB07844)); c.HLine(61, 76, 31, Hex(0xD49A5C)); c.HLine(61, 76, 35, Hex(0x4E301C));
        c.Rect(63, 36, 12, 7, Hex(0x8A5A30)); c.Rect(68, 38, 2, 2, Hex(0xF0C860)); c.Rect(63, 43, 2, 4, Hex(0x5E3A20)); c.Rect(73, 43, 2, 4, Hex(0x5E3A20));
        c.Rect(68, 26, 2, 4, Hex(0xF6EED8)); c.HLine(66, 71, 30, Hex(0xC48E38));

        // A picture of the farm over the bed.
        c.Rect(122, 5, 24, 16, Hex(0x5E3A20)); c.Rect(123, 6, 22, 14, Hex(0xE0B050));
        for (int y = 8; y < 18; y++)
            for (int x = 125; x < 143; x++)
                c.Set(x, y, y > 14 + MathF.Sin(x * 0.4f) * 1.4f ? Hex(0x6CB848) : y > 11 + MathF.Abs(x - 131) * 0.6f ? Hex(0x8AA4C4) : Hex(0x9CD4EE));
        c.Rect(137, 13, 4, 3, Hex(0xB07844)); c.HLine(136, 141, 12, Hex(0xB8433F)); c.HLine(137, 140, 11, Hex(0xB8433F));

        // The bed: head and foot of turned wood, a thick pillow and a quilt of many colours.
        c.Rect(85, 46, 66, 5, Hex(0x3A2212)); // (what's dark under it)
        c.Rect(84, 41, 67, 6, Hex(0x7A4A2A)); c.HLine(84, 150, 41, Hex(0xC48E50)); c.HLine(84, 150, 46, Hex(0x4E301C));
        for (int x = 143; x < 151; x++) c.VLine(x, 21 + (150 - x) / 3, 41, x % 3 == 0 ? Hex(0x5E3A20) : Hex(0x8A5A30));
        c.Rect(88, 33, 62, 8, Hex(0xF6F0E2)); c.HLine(88, 149, 40, Hex(0xC8BCA4)); c.HLine(128, 149, 33, Color.White);
        c.Ball(140, 30, 9, 4.6f, Hex(0xFFFFFF), Hex(0xEEF0F6), Hex(0xBEC4D6)); c.HLine(133, 147, 34, Hex(0xC4C2CC));
        uint[] patch = { 0xC84C52, 0xF0C860, 0x5C8AB8, 0x6CA85A, 0xE8D6B8, 0xA86AA0 };
        for (int x = 87; x < 130; x++)
            for (int y = 28 + (x < 90 ? 90 - x : x > 126 ? (x - 126) / 2 : 0); y < 45; y++)
            {
                int px = (x - 87) / 7, py = (y - 26) / 6;
                var q = Hex(patch[(px * 2 + py * 5 + px / 3) % patch.Length]);
                if ((x - 87) % 7 == 0 || (y - 26) % 6 == 0) q = q.Mul(0.82f);
                else if ((x - 87) % 7 == 3 && (y - 26) % 6 == 3) q = Color.Lerp(q, Color.White, 0.55f);
                if (y == 28) q = Color.Lerp(q, Color.White, 0.3f);
                if (y > 42) q = q.Mul(0.8f);
                c.Set(x, y, q);
            }
        foreach (var (x, top) in new[] { (82, 24), (150, 16) })
        {
            c.Rect(x, top, 5, 51 - top, Hex(0x7A4A2A)); c.VLine(x + 1, top, 50, Hex(0xB07844)); c.VLine(x + 4, top, 50, Hex(0x4E301C)); c.VLine(x - 1, top, 50, Hex(0x4E301C));
            c.Ellipse(x + 2.5f, top - 1.5f, 3, 2.6f, Hex(0xC48E50)); c.Set(x + 1, top - 3, Hex(0xE8B878));
        }
        return c;
    }

    /// <summary>A ginger cat, curled up with its tail round it. (1 = breathing in.)</summary>
    static Canvas Cat(int breath)
    {
        var c = new Canvas(26, 17);
        Color fur = Hex(0xE8944A), light = Hex(0xF8B878), dark = Hex(0xB8622C);
        c.Ball(12.5f, 10.5f - breath * 0.5f, 10, 5 + breath * 0.5f, light, fur, dark);
        for (int i = 0; i < 4; i++) c.VLine(10 + i * 3, 5 - breath + (i == 3 ? 1 : 0), 8 - breath, dark);
        // The head on its paws, and the tail coming round to it.
        c.Ellipse(5.5f, 10, 4.6f, 3.9f, fur);
        c.Set(2, 6, fur); c.Set(2, 5, fur); c.Set(3, 6, Hex(0xF0A8A0)); c.Set(8, 5, fur); c.Set(8, 6, fur); c.Set(7, 6, Hex(0xF0A8A0));
        c.HLine(3, 4, 10, Hex(0x5A2E18)); c.HLine(7, 8, 10, Hex(0x5A2E18)); c.Set(5, 11, Hex(0xD0605A)); c.HLine(4, 6, 12, Hex(0xFBE8D0));
        c.HLine(8, 20, 15, dark); c.HLine(9, 20, 14, light); c.Set(8, 14, Hex(0xFBE8D0)); c.Set(7, 14, Hex(0xFBE8D0));
        c.Outline(Hex(0x4A2414));
        return c;
    }
}
