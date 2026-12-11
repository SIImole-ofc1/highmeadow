using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Art for magic: the five staves, each with its own head, and the mana tonic.</summary>
public static partial class Sprites
{
    static readonly Color ManaL = Hex(0xBDE6FF), ManaM = Hex(0x4C8DF0), ManaD = Hex(0x2A4CA8);
    static readonly Color EmberL = Hex(0xFFE58A), EmberM = Hex(0xFF8A2E), EmberD = Hex(0xC23A1A);

    static void BuildMagicItems()
    {
        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        // A thin wand, copper-banded, with a crackling yellow star on its tip.
        Add("spark_wand", c =>
        {
            PaintShaft(c, 3, 13, 10, 6, WoodLight, Wood, 1);
            c.Set(5, 11, CopperM);
            c.Set(6, 10, CopperL);
            c.Set(2, 14, CopperD);
            c.Ball(11.5f, 4.5f, 2, 2, Hex(0xFFFBD0), Hex(0xFFE04A), Hex(0xD9A21E));
            foreach (var (x, y) in new[] { (11, 1), (14, 4), (9, 3), (13, 7) }) c.Set(x, y, Hex(0xFFF3A0));
        });
        // Dark wood capped with a cold blue crystal.
        Add("frost_staff", c =>
        {
            PaintShaft(c, 2, 14, 10, 6, Wood, WoodDark, 2);
            c.Line(8, 9, 10, 7, IronM);
            c.Poly(CrystalM, new Vector2(10, 7), new Vector2(11, 2), new Vector2(15, 1), new Vector2(14, 6));
            c.Line(11, 5, 14, 2, CrystalL);
            c.Line(11, 7, 14, 6, CrystalD);
            c.Set(12, 3, Color.White);
        });
        // Gold prongs holding a burning red gem.
        Add("fire_staff", c =>
        {
            PaintShaft(c, 2, 14, 9, 7, Hex(0x6E4028), Hex(0x4A2816), 2);
            c.Line(8, 6, 10, 9, GoldM);
            c.Line(9, 4, 9, 7, GoldD);
            c.Line(12, 9, 9, 9, GoldM);
            c.Ball(11.5f, 5.5f, 2.5f, 2.5f, EmberL, EmberM, EmberD);
            c.Set(12, 2, EmberM);
            c.Set(13, 1, EmberL);
            c.Set(14, 3, EmberM);
            c.Set(11, 5, Color.White);
        });
        // Pale birch, ringed with leaves, a soft pink heart-stone on top.
        Add("mending_staff", c =>
        {
            PaintShaft(c, 2, 14, 10, 6, Hex(0xF2E6CC), Hex(0xC9B48C), 2);
            c.Set(6, 9, LeafG);
            c.Set(5, 11, LeafG);
            c.Set(7, 10, LeafGD);
            c.Ball(11.5f, 4.5f, 3, 3, Hex(0xFFD6E4), Hex(0xF27AA0), Hex(0xB8406A));
            c.Set(10, 3, Color.White);
            c.Set(11, 3, Hex(0xFFE8F0));
        });
        // A green, twisting branch that flowers yellow at the tip.
        Add("bloom_staff", c =>
        {
            PaintShaft(c, 2, 14, 10, 6, LeafG, LeafGD, 2);
            foreach (var (x, y) in new[] { (4, 11), (6, 9), (8, 7) }) c.Set(x, y, Hex(0xB7E07A));
            c.Set(3, 10, LeafG);
            c.Set(7, 11, LeafG);
            foreach (var (dx, dy) in new[] { (0, -2), (2, 0), (0, 2), (-2, 0) })
                c.Ball(12 + dx, 4 + dy, 1.6f, 1.6f, Hex(0xFFF6B8), Hex(0xFFD84A), Hex(0xD09A1E));
            c.Ball(12, 4, 1.2f, 1.2f, Hex(0xC8803A), Hex(0x8A4E1E), Hex(0x5E3010));
        });
        // A round blue bottle with a cork, glowing from inside.
        Add("mana_tonic", c =>
        {
            c.Ball(8, 10.5f, 5, 4.5f, ManaL, ManaM, ManaD);
            c.Rect(7, 3, 3, 4, Hex(0xC8E2F2));
            c.VLine(7, 3, 6, Hex(0xEAF6FF));
            c.Rect(6, 1, 5, 2, WoodLight);
            c.HLine(6, 10, 2, Wood);
            c.Set(5, 8, Color.White);
            c.Set(6, 7, ManaL);
            c.Set(10, 12, Hex(0xDDF2FF));
            c.Set(7, 11, Hex(0xDDF2FF));
        });
    }

    /// <summary>A diagonal staff shaft, from the butt at (x0, y0) up to (x1, y1), with a light edge.</summary>
    static void PaintShaft(Canvas c, int x0, int y0, int x1, int y1, Color l, Color d, int thick)
    {
        c.Line(x0, y0, x1, y1, d, thick);
        c.Line(x0, y0 - 1, x1, y1 - 1, l);
    }
}
