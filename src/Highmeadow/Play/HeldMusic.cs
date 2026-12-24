using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>Instruments and horns in somebody's hands, small, and moving with what's played.</summary>
public static class HeldMusic
{
    static readonly uint[] KeyInks = { 0xE8503C, 0xF0803A, 0xF2B43A, 0xE8DC50, 0x9CD04E, 0x4EBE7C, 0x46BCC8, 0x5A94E8, 0x9474E0, 0xD868C0 };

    /// <summary>Every key has its colour: on the strip, in the air and on the staff.</summary>
    public static Color Ink(int key) => Hex(KeyInks[Math.Clamp(key - 1, 0, 9)]);

    /// <param name="head">The top of the head, in the middle; its mouth is ten rows lower.</param>
    /// <param name="t">Seconds since it was taken up.</param>
    /// <param name="since">Seconds since the last note.</param>
    public static void Draw(SpriteBatch sb, string id, Vector2 head, int dir, float t, float since)
    {
        if (id == "guitar") { Emotes.DrawGuitar(sb, head, dir, t); return; }
        float hit = Math.Max(0, 1 - since / 0.16f);
        if (id == Heirlooms.Fiddle) { Emotes.DrawFiddle(sb, head + new Vector2(0, Sprites.FarmerH - 4), dir, since < 1.2f || t % 9 > 4 ? t : 0.3f); return; }
        if (dir == 1) return;
        int m = dir == 2 ? -1 : 1, hx = (int)MathF.Round(head.X), hy = (int)MathF.Round(head.Y);
        bool side = dir >= 2;
        void P(int x, int y, int w, int h, uint c) => sb.Fill(new Rectangle(m > 0 ? hx + x : hx - x - w, hy + y, w, h), Hex(c));
        void Box(int x, int y, int w, int h, uint line, uint mid, uint light)
        {
            P(x, y, w, h, line); P(x + 1, y + 1, w - 2, h - 2, mid); P(x + 1, y + 1, w - 2, 1, light);
        }
        int nod = hit > 0.4f ? 1 : 0;
        switch (id)
        {
            case "bard_lute":
            {
                int x = side ? 1 : -5;
                P(x, 15, 7, 6, 0x4A2814); P(x + 6, 14, 3, 4, 0x4A2814); P(x + 1, 16, 5, 4, 0xC07A3C); P(x + 1, 16, 4, 1, 0xE8AE68); P(x + 3, 17, 2, 2, 0x2E1A10); P(x + 6, 15, 2, 2, 0xC07A3C);
                P(x + 8, 13, 2, 2, 0x3A2216); P(x + 10, 12, 2, 2, 0x3A2216); P(x + 11, 10, 2, 2, 0x7A4622); P(x + 4, 16, 6, 1, nod > 0 ? 0xFFFFFFu : 0xF4ECD4u);
                break;
            }
            case "lap_harp":
            {
                int x = side ? 2 : -5;
                P(x, 11, 2, 10, 0xA8701E); P(x, 12, 1, 8, 0xF0BC40); P(x, 20, 9, 2, 0x7A4622); P(x + 1, 20, 7, 1, 0xC07A3C); P(x + 2, 10, 4, 1, 0xF0BC40); P(x + 6, 11, 3, 1, 0xF0BC40); P(x + 8, 12, 2, 9, 0x7A4622);
                for (int i = 0; i < 3; i++) P(x + 3 + i * 2, 12, 1, 8, (int)(t * 7) % 3 == i && hit > 0 ? 0xFFFFFFu : 0xE8DCC0u);
                break;
            }
            case "ocarina":
                Box(side ? 4 : -3, 11, side ? 6 : 8, 5, 0x143868, 0x3E88C4, 0x92D0F4);
                P(side ? 6 : -1, 13, 1, 1, 0x10284C); P(side ? 8 : 2, 13, 1, 1, nod > 0 ? 0xF2D88Au : 0x10284Cu);
                break;
            case "wooden_flute" or "shawm":
            {
                // From the mouth down and out in front.
                bool shawm = id == "shawm";
                uint dark = shawm ? 0x3A1C10u : 0x5A3218u, mid = shawm ? 0x8A4A2Au : 0xD09450u;
                for (int i = 0; i < 9; i++)
                {
                    int x = side ? 4 + i * 2 / 3 : 0, y = 10 + (side ? i * 3 / 4 + (nod == 0 ? 1 : 0) : i);
                    P(x, y, side ? 2 : 3, 2, dark); P(x + (side ? 0 : 1), y, 1, 1, i % 2 == 0 ? mid : 0xF0D8A8);
                }
                if (shawm) { int x = side ? 9 : -1, y = side ? 16 + (nod == 0 ? 1 : 0) : 18; P(x, y, 5, 3, 0x3A1C10); P(x + 1, y, 3, 2, 0xC07A3C); P(x + 1, y + 2, 3, 1, 0xF0BC40); }
                break;
            }
            case "panpipes":
            {
                int slide = (int)MathF.Round(MathF.Sin(t * 3) * (since < 0.8f ? 1.4f : 0));
                int x = (side ? 4 : -4) + (side ? 0 : slide), n = side ? 3 : 4;
                for (int i = 0; i < n; i++) { P(x + i * 2, 11, 2, 8 - i, 0x6A5020); P(x + i * 2, 11, 1, 7 - i, 0xE0C878); }
                P(x, 13, n * 2, 1, 0x4C8A3E);
                break;
            }
            case "trumpet":
                if (side)
                {
                    P(4, 9, 11, 3, 0x7A4A14); P(4, 10, 10, 1, 0xF0BC40); P(4, 9, 9, 1, 0xFFF0A0); P(14, 7, 2, 7, 0x7A4A14); P(14, 8, 1, 5, 0xFFE28A); P(7, 12, 4, 2, 0xA8701E);
                    for (int i = 0; i < 3; i++) P(7 + i * 2, 7 + (nod > 0 && i == (int)(t * 9) % 3 ? 1 : 0), 1, 2, 0xF4ECD4);
                }
                else { P(-2, 10, 7, 7, 0x7A4A14); P(-1, 10, 5, 7, 0xF0BC40); P(-2, 11, 7, 5, 0xF0BC40); P(-1, 11, 5, 5, 0xFFE28A); P(0, 12, 3, 3, 0x5A3410); }
                break;
            case "squeezebox":
            {
                int open = 3 + (int)MathF.Round((0.5f + 0.5f * MathF.Sin(t * (since < 1 ? 4.2f : 0.8f))) * 5), x = side ? 0 : -3 - open / 2;
                Box(x, 14, 4, 8, 0x4A1014, 0xC23A34, 0xEE7A5E); Box(x + 3 + open, 14, 4, 8, 0x4A1014, 0xC23A34, 0xEE7A5E);
                for (int i = 0; i < open; i++) P(x + 3 + i + 0, 15 - i % 2, 1, 6 + i % 2 * 2, i % 2 == 0 ? 0x8A6A4Au : 0xF6E8C8u);
                P(x + 1, 17, 1, 1, 0xFFF6DC); P(x + 1, 19, 1, 1, 0xFFF6DC); P(x + 5 + open, 17, 1, 1, 0xFFE28A); P(x + 5 + open, 19, 1, 1, 0xFFE28A);
                break;
            }
            case "thumb_piano":
            {
                int x = side ? 3 : -4;
                Box(x, 15, 9, 7, 0x4A2814, 0xC07A3C, 0xE8AE68);
                for (int i = 0; i < 4; i++) P(x + 1 + i * 2, 14 + (nod > 0 && i == (int)(t * 11) % 4 ? 1 : 0), 1, 4, 0xE4ECF4);
                P(x + 4, 19, 1, 1, 0x2E1A10);
                break;
            }
            case "xylophone":
            {
                int x = side ? 1 : -7, n = side ? 5 : 7;
                P(x - 1, 17, n * 2 + 1, 4, 0x4A2814);
                for (int i = 0; i < n; i++) { uint c = KeyInks[i]; P(x + i * 2, 16, 1, 5, c); }
                int a = (int)(t * 9) % n;
                P(x + a * 2, 13 + nod * 2, 1, 2, 0xE8AE68); P(x + a * 2 - 1, 15 + nod, 2, 1, 0xFFF6DC); P(x + (n - 1 - a) * 2, 13, 1, 2, 0xE8AE68); P(x + (n - 1 - a) * 2, 15 - nod, 2, 1, 0xFFF6DC);
                break;
            }
            case "hand_bells":
            {
                int shake = (int)MathF.Round(MathF.Sin(t * 40) * hit * 1.6f), x = (side ? 5 : 4) + shake;
                P(x - 1, 13, 9, 2, 0x5A3218); P(x, 13, 7, 1, 0xE8AE68);
                for (int i = 0; i < 3; i++) { int bx = x - 1 + i * 3, by = 15 + (i + (shake != 0 ? 1 : 0)) % 2; P(bx, by, 3, 4, 0x7A4A14); P(bx, by, 2, 3, 0xF0BC40); P(bx, by, 1, 1, 0xFFF6C8); P(bx + 1, by + 4, 1, 1, 0x3A2216); }
                break;
            }
            case "hand_drum":
            {
                int x = side ? 2 : -5, y = 14 + nod;
                P(x + 1, y, 8, 9, 0x5A1418); P(x, y + 1, 10, 7, 0x5A1418); P(x + 1, y + 1, 8, 7, 0xC23A34); P(x + 2, y + 1, 6, 6, 0xF6E8C8); P(x + 1, y + 2, 8, 4, 0xF6E8C8); P(x + 3, y + 5, 5, 1, 0xDCC498);
                if (hit > 0.2f) P(x + 4, y + 3, 2, 1, 0xFFFFFF);
                break;
            }
        }
    }

    /// <summary>A horn at the lips, going out and up from them.</summary>
    public static void DrawHorn(SpriteBatch sb, string id, Vector2 head, int dir, float t)
    {
        if (dir == 1 || !Minstrel.IsHorn(id)) return;
        var look = Sprites.LookOfHorn(id);
        int m = dir == 2 ? -1 : 1, hx = (int)MathF.Round(head.X), hy = (int)MathF.Round(head.Y);
        void P(int x, int y, int w, int h, uint c) => sb.Fill(new Rectangle(m > 0 ? hx + x : hx - x - w, hy + y, w, h), Hex(c));
        int from = dir >= 2 ? 4 : 1, shake = t > 0.1f ? (int)(t * 22) % 2 : 0;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < 11; i++)
            {
                float k = i / 10f, bend = look.Shape == 1 ? 0 : MathF.Sin(k * 2.6f) * 3;
                int x = from + i, y = (int)MathF.Round(11 + bend - k * (look.Shape == 1 ? 3 : 5)) + (i > 6 ? shake : 0), r = look.Shape == 1 && i < 8 ? 1 : (int)MathF.Round(1 + k * 3);
                if (pass == 0) { P(x, y - r / 2 - 1, 1, r + 2, 0x1E1410); if (i == 10) P(x + 1, y - r / 2, 1, r, 0x1E1410); continue; }
                uint c = i is 3 or 7 ? look.Band : look.Mid;
                P(x, y - r / 2, 1, r, c); P(x, y - r / 2, 1, 1, i is 3 or 7 ? look.BandLight : look.Light);
            }
    }
}
