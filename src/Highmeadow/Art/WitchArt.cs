using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Baba Yaga's hut, out in the marsh: an old log house with a steep mossy roof, carved bone-white
/// trim and windows that glow green-gold, standing up on two great scaly chicken legs. Beside it
/// her cauldron, and the wooden mortar she flies about in.
/// </summary>
public static partial class Sprites
{
    public static Sprite[] WitchHut = null!;      // [season] the house without its legs
    public static Sprite WitchHutGlow = null!;    // its windows and lanterns lit
    public static Sprite[] ChickenLeg = null!;    // [0 planted, 1 lifted]
    public static Sprite Cauldron = null!;
    public static Sprite WitchMortar = null!;

    public const int HutW = 60, HutH = 52, LegW = 22, LegH = 34, CauldronW = 24, CauldronH = 20, MortarW = 14, MortarH = 22;

    /// <summary>The lit spots on the hut, from its top-left: two windows, the round gable window and two lanterns.</summary>
    public static readonly Point[] HutLights = { new(17, 37), new(43, 37), new(30, 17), new(3, 32), new(56, 32) };
    /// <summary>The top of the chimney, on the hut's picture (roof included).</summary>
    public static Point HutChimney;
    /// <summary>How far the hut's roof runs back above the top of its walls and gable (the picture is this much taller than HutH).</summary>
    public const int HutRise = 22;

    /// <summary>Mossy shingles in rows down the slope, moss gathering in the hollows; leaves on them in autumn.</summary>
    static RoofSkin MossShingles(bool fall)
    {
        var tiles = Shingles(ShingleDark, Shingle, ShingleLight, 818);
        return (down, back, side, x, y) =>
        {
            var col = tiles(down, back, side, x, y);
            // Moss in a few soft cushions, thickest low on the slope where the damp gathers.
            float moss = Noise.Smooth(x * 0.3f, y * 0.3f, 815) + down * 0.003f;
            if (moss > 0.74f) col = Color.Lerp(col, moss > 0.8f ? HutMossLight : HutMoss, 0.7f);
            else if (moss > 0.68f && Noise.Hash(x, y, 813) < 0.35f) col = Color.Lerp(col, HutMoss, 0.6f);
            if (fall && Noise.Hash(x, y, 816) < 0.04f) col = Noise.Hash(x, y, 817) < 0.5f ? Hex(0xD9822E) : Hex(0xB0582A);
            return col;
        };
    }
    /// <summary>Where the legs join the hut, from its left edge.</summary>
    public static readonly int[] HutLegX = { 16, 44 };

    static readonly Color HutLogDark = Hex(0x33252A), HutLog = Hex(0x56403A), HutLogLight = Hex(0x76594A), HutLogEnd = Hex(0x9C7C5C), HutLogRing = Hex(0x6A4C3C);
    static readonly Color ShingleDark = Hex(0x1C3236), Shingle = Hex(0x2B4E4C), ShingleLight = Hex(0x437064), HutMoss = Hex(0x5E8E44), HutMossLight = Hex(0x86B456);
    static readonly Color HutBone = Hex(0xEDE4CC), HutBoneShade = Hex(0xB9AE94), Teal = Hex(0x3F9C94), TealDark = Hex(0x2A6A66);
    static readonly Color HutGlass = Hex(0x23303E), HutGlassHi = Hex(0x4E7A78), SpellGlow = Hex(0xB9F4A6), SpellCore = Hex(0xF2FFD8), SpellMid = Hex(0x7FE0A0);
    static readonly Color Plum = Hex(0x4A2A4E), PlumDark = Hex(0x321C36);

    static void BuildWitch()
    {
        WitchHut = Enumerable.Range(0, 4).Select(s =>
        {
            var hut = Bake(Raised(() => MakeWitchHut(s, false), rise: HutRise), $"witchhut{s}");
            HutChimney = _chimney;
            return hut;
        }).ToArray();
        WitchHutGlow = Bake(Raised(() => MakeWitchHut(0, true), glow: true, rise: HutRise), "witchhutglow");
        ChickenLeg = new[] { Bake(MakeChickenLeg(false), "chickenleg0"), Bake(MakeChickenLeg(true), "chickenleg1") };
        Cauldron = Whole(() => MakeCauldron(), "cauldron");
        WitchMortar = Whole(() => MakeMortar(), "witchmortar");
    }

    static Canvas MakeWitchHut(int s, bool glowOnly)
    {
        var c = new Canvas(HutW, HutH);
        const int Ridge = 30, Top = 4, Eave = 28, WallTop = 29, WallBottom = 48;
        bool snow = s == 3, fall = s == 2;

        void Window(int x, int y, int w, int h)
        {
            if (glowOnly)
            {
                c.Rect(x, y, w, h, SpellGlow);
                c.Rect(x + 1, y + 1, 2, 2, SpellCore);
                return;
            }
            // Carved frames: a peaked bonnet above, a scalloped apron below, painted shutters each side.
            for (int i = 0; i <= w / 2 + 1; i++) c.HLine(x - 1 + i, x + w - i, y - 2 - i / 2, i == 0 ? HutBoneShade : HutBone);
            c.Set(x + w / 2, y - 3 - w / 4, Teal);
            c.Rect(x - 1, y - 1, w + 2, h + 2, HutBone);
            c.Rect(x, y, w, h, HutGlass);
            c.Rect(x + 1, y + 1, 2, 2, HutGlassHi);
            c.VLine(x + w / 2, y, y + h - 1, HutBoneShade);
            c.HLine(x, x + w - 1, y + h / 2, HutBoneShade);
            c.HLine(x - 2, x + w + 1, y + h + 1, HutBone);
            for (int i = x - 1; i <= x + w; i += 2) c.Set(i, y + h + 2, HutBoneShade);
            c.Rect(x - 4, y - 1, 3, h + 2, Teal);
            c.Rect(x + w + 1, y - 1, 3, h + 2, Teal);
            c.VLine(x - 3, y, y + h - 1, TealDark);
            c.VLine(x + w + 2, y, y + h - 1, TealDark);
        }

        void Lantern(int x, int y)
        {
            if (glowOnly)
            {
                c.Rect(x, y + 2, 3, 3, SpellGlow);
                c.Set(x + 1, y + 3, SpellCore);
                return;
            }
            c.VLine(x + 1, y - 2, y, Hex(0x2A2228));
            c.Rect(x - 1, y + 1, 5, 1, Hex(0x2A2228));
            c.Rect(x, y + 2, 3, 3, Hex(0x6A8A6A));
            c.Set(x + 1, y + 3, Hex(0xA8D8A0));
            c.Rect(x - 1, y + 5, 5, 1, Hex(0x2A2228));
        }

        if (!glowOnly)
        {
            // The floor beam the legs hold up, with moss hanging off it.
            for (int y = WallBottom; y < HutH; y++)
                for (int x = 3; x < 57; x++)
                    c.Set(x, y, y == WallBottom ? HutLogLight : (x + y) % 7 == 0 ? HutLogDark : HutLog);
            for (int x = 4; x < 56; x += 3)
                if (Noise.Hash(x, 1, 811) < 0.55f)
                {
                    int drip = 1 + (int)(Noise.Hash(x, 2, 812) * 3);
                    for (int i = 0; i < drip && WallBottom + 2 + i < HutH; i++) c.Set(x, WallBottom + 2 + i, i == 0 ? HutMossLight : HutMoss);
                }

            // HutLog walls: round logs, their ends sticking out at the corners.
            for (int y = WallTop; y < WallBottom; y++)
            {
                int row = (y - WallTop) % 4;
                for (int x = 5; x < 55; x++)
                {
                    var col = row == 0 ? HutLogLight : row == 3 ? HutLogDark : HutLog;
                    if (row is 1 or 2 && Noise.Hash(x / 3, y, 813) < 0.12f) col = HutLogDark;
                    c.Set(x, y, col);
                }
                if (row == 1)
                    foreach (int ex in new[] { 1, 54 })
                    {
                        c.Rect(ex, y - 1, 5, 4, HutLogEnd);
                        c.Rect(ex + 1, y, 3, 2, HutLogRing);
                        c.Set(ex + 2, y, HutLogEnd);
                    }
            }

            // The door, under a carved crescent moon.
            c.Rect(25, 34, 10, 14, HutBone);
            c.Rect(26, 35, 8, 13, Plum);
            c.HLine(27, 32, 34, HutBone);
            for (int x = 28; x < 34; x += 2) c.VLine(x, 36, 47, PlumDark);
            c.Set(32, 41, Hex(0xF2C14E));
            c.Set(29, 31, HutBone); c.Set(30, 31, HutBone); c.Set(28, 32, HutBone); c.Set(29, 33, HutBone); c.Set(30, 33, HutBone);
            c.HLine(24, 35, 48, HutBoneShade);
        }
        Window(12, 34, 9, 7);
        Window(39, 34, 9, 7);

        if (!glowOnly)
        {
            // The gable: boards inside a steep roof of mossy shingles, edged with scalloped bargeboards.
            for (int y = Top; y <= Eave; y++)
            {
                float k = (y - Top) / (float)(Eave - Top);
                int outer = (int)MathF.Round(2 + k * 28), inner = Math.Max(0, outer - 6);
                for (int x = Ridge - outer; x <= Ridge + outer; x++)
                {
                    if (x < 0 || x >= HutW) continue;
                    int d = Math.Abs(x - Ridge);
                    Color col;
                    if (d >= inner)
                    {
                        // Shingles in rows, moss gathering in the hollows.
                        int band = (y + d / 3) % 3;
                        col = band == 0 ? ShingleLight : band == 1 ? Shingle : ShingleDark;
                        float moss = Noise.Smooth(x * 0.35f, y * 0.35f, 815);
                        if (moss > 0.62f) col = moss > 0.72f ? HutMossLight : HutMoss;
                        if (fall && Noise.Hash(x, y, 816) < 0.06f) col = Noise.Hash(x, y, 817) < 0.5f ? Hex(0xD9822E) : Hex(0xB0582A);
                        if (snow && d >= outer - 1) col = Snow;
                        else if (snow && d >= outer - 2) col = SnowShade;
                    }
                    else if (d >= inner - 2)
                        col = (y + d) % 3 == 0 ? HutBoneShade : HutBone;   // the carved bargeboards
                    else
                        col = (x % 4 == 0) ? HutLogDark : Noise.Hash(x, y / 4, 818) < 0.2f ? HutLogDark : HutLog;
                    c.Set(x, y, col);
                }
            }
            // Snow lies along the eaves, icicles below them.
            if (snow)
                for (int x = 6; x < 55; x += 4) c.VLine(x, Eave + 1, Eave + 1 + (x / 4) % 3, Hex(0xCFE4F4));
            // The mossy roof running back from the gable, and the stone chimney on its right slope.
            var mossy = MossShingles(fall);
            GableRoof(c, 30, 2, 28, 30, 12, snow ? Snowed(mossy, 30) : mossy, ShingleLight, ShingleDark, 1);
            StackChimney(c, 41, 3, 8, StoneLight, StoneDark, snow);
            // A crescent moon on the ridge.
            c.Set(29, 0, HutBone); c.Set(30, 0, HutBone); c.Set(28, 1, HutBone); c.Set(28, 2, HutBone); c.Set(29, 3, HutBone); c.Set(30, 3, HutBone);
            c.Set(31, 1, Teal);
            // Bundles of drying herbs hung under the eaves.
            foreach (int hx in new[] { 9, 50 })
            {
                c.Set(hx, Eave + 1, Hex(0x2A2228));
                for (int i = 0; i < 4; i++)
                {
                    c.Set(hx - 1, Eave + 2 + i, i % 2 == 0 ? Hex(0x6A8A3A) : Hex(0x4E6A2E));
                    c.Set(hx + 1, Eave + 2 + i, i % 2 == 0 ? Hex(0x8A5AA8) : Hex(0x6A8A3A));
                    c.Set(hx, Eave + 3 + i, Hex(0x5A7A34));
                }
            }
            // Ivy up the corners, flowering violet.
            foreach (int vx in new[] { 6, 53 })
                for (int y = WallTop + 2; y < WallBottom; y++)
                    if (Noise.Hash(vx, y, 820) < 0.7f)
                    {
                        int wob = (int)(MathF.Sin(y * 0.9f + vx) * 1.2f);
                        c.Set(vx + wob, y, Noise.Hash(vx, y, 821) < 0.18f ? Hex(0xB07AD8) : Noise.Hash(vx, y, 822) < 0.5f ? HutMoss : Hex(0x3E6A30));
                    }
        }
        // The round window up in the gable.
        if (glowOnly)
        {
            c.Ellipse(30, 17, 3.2f, 3.2f, SpellGlow);
            c.Set(29, 16, SpellCore);
        }
        else
        {
            c.Ellipse(30, 17, 4.6f, 4.6f, HutBone);
            c.Ellipse(30, 17, 3.2f, 3.2f, HutGlass);
            c.Set(29, 16, HutGlassHi);
            c.VLine(30, 14, 20, HutBoneShade);
        }
        Lantern(2, 30);
        Lantern(55, 30);
        return c;
    }

    /// <summary>A great chicken leg: a ruff of rust feathers at the top, a scaly yellow shank and three clawed toes.</summary>
    static Canvas MakeChickenLeg(bool lifted)
    {
        var c = new Canvas(LegW, LegH);
        Color fDark = Hex(0x6A2E1E), f = Hex(0x9A4A2A), fLight = Hex(0xC86A3A);
        Color sDark = Hex(0xB0782A), sh = Hex(0xE2A43A), sLight = Hex(0xF2C86A), claw = Hex(0x2A2228);

        void Shank(int x0, int y0, int x1, int y1, int thick)
        {
            int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int i = 0; i <= n; i++)
            {
                float t = n == 0 ? 0 : i / (float)n;
                int x = (int)MathF.Round(x0 + (x1 - x0) * t), y = (int)MathF.Round(y0 + (y1 - y0) * t);
                for (int k = 0; k < thick; k++)
                    c.Set(x - thick / 2 + k, y, k == 0 ? sLight : k == thick - 1 ? sDark : (y % 2 == 0 ? sDark : sh));
            }
        }

        void Toe(int x0, int y0, int x1, int y1)
        {
            c.Line(x0, y0, x1, y1, sh, 2);
            c.Line(x0, y0 - 1, x1, y1 - 1, sLight);
            c.Set(x1, y1, claw);
            c.Set(x1 + Math.Sign(x1 - x0), y1, claw);
        }

        if (lifted)
        {
            // The foot drawn up, the joint bent back, the toes curled under.
            Shank(11, 10, 8, 19, 5);
            Shank(8, 19, 12, 25, 4);
            c.Ball(8, 19, 2.6f, 2.4f, sLight, sh, sDark);
            Toe(12, 25, 8, 28);
            Toe(12, 25, 13, 29);
            Toe(12, 25, 16, 28);
        }
        else
        {
            Shank(11, 10, 12, 28, 5);
            c.Ball(11.5f, 19, 3, 2.4f, sLight, sh, sDark);
            Toe(12, 28, 3, 33);
            Toe(12, 28, 13, 33);
            Toe(12, 28, 20, 33);
            c.Set(10, 29, sDark); c.Set(9, 30, claw);   // the back toe
        }

        // A ruff of feathers where the leg meets the hut.
        c.Ball(11, 5, 8, 6.5f, fLight, f, fDark);
        for (int y = 2; y < 12; y += 3)
            for (int x = 4; x < 19; x += 3)
                if (c.Has(x, y)) c.Set(x + (y / 3) % 2, y, fDark);
        for (int x = 5; x < 18; x += 2)
            if (c.Has(x, 11)) c.Set(x, 12, x % 4 == 1 ? f : fDark);
        return c;
    }

    /// <summary>An iron cauldron on three stubby legs over a few burning logs. The brew is drawn on top, alive.</summary>
    static Canvas MakeCauldron()
    {
        var c = new Canvas(CauldronW, CauldronH);
        Color iDark = Hex(0x1E1E26), iron = Hex(0x34343E), iLight = Hex(0x56566A), iHi = Hex(0x8A8AA0);
        // Logs crossed under it, ends glowing.
        c.Line(3, 19, 19, 16, WoodDark, 2);
        c.Line(5, 16, 21, 19, Wood, 2);
        c.Set(3, 18, Hex(0xF2A23A)); c.Set(21, 18, Hex(0xE8664F));
        // Legs.
        foreach (int lx in new[] { 5, 12, 18 }) c.Rect(lx, 14, 2, 4, iDark);
        // The pot.
        c.Ball(12, 10, 10.5f, 6.5f, iLight, iron, iDark, 0.45f, -0.2f);
        c.Rect(4, 7, 3, 2, iHi);
        c.Set(5, 10, iLight);
        // The rim, and the dark mouth the brew fills.
        c.Ellipse(12, 4.5f, 11, 2.6f, iLight);
        c.Ellipse(12, 4.5f, 9.6f, 1.6f, iDark);
        c.HLine(3, 8, 3, iHi);
        return c;
    }

    /// <summary>The great wooden mortar Baba Yaga flies in, its pestle leaning out of it.</summary>
    static Canvas MakeMortar()
    {
        var c = new Canvas(MortarW, MortarH);
        // The pestle first, so the mortar's rim sits in front of it.
        c.Line(8, 10, 12, 0, WoodLight, 2);
        c.Line(9, 10, 13, 1, Wood);
        c.Rect(11, 0, 3, 2, WoodDark);
        for (int y = 8; y < MortarH; y++)
        {
            float k = (y - 8) / (float)(MortarH - 9);
            int half = (int)MathF.Round(6 - k * 2), cx = 7;
            for (int x = cx - half; x < cx + half; x++)
            {
                var col = x == cx - half ? WoodLight : x == cx + half - 1 ? WoodDark : (y % 4 == 0 ? WoodDark : Wood);
                if (Noise.Hash(x, y, 830) < 0.1f) col = WoodDark;
                c.Set(x, y, col);
            }
        }
        c.HLine(1, 12, 8, WoodHi);
        c.HLine(2, 11, 9, WoodDark);
        // A band of iron round its middle.
        c.HLine(2, 11, 14, MetalDark);
        return c;
    }
}
