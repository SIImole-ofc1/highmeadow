using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Bridges: a deck of planks laid flat over the water, one picture for each way a tile can join
/// its neighbours. Across a river the planks run with the water and the rails go along both
/// sides; a bridge going north and south turns its planks and rails the other way.
/// </summary>
public static partial class Sprites
{
    static readonly Color DeckLight = Hex(0xC79A62), Deck = Hex(0xA87A4A), DeckDark = Hex(0x86603A), DeckGap = Hex(0x4E3420);
    static readonly Color RailLight = Hex(0xD7AE76), Rail = Hex(0x9A6B3C), RailDark = Hex(0x5C3D22);

    static void BuildBridge()
    {
        var frames = new Sprite[16];
        for (int mask = 0; mask < 16; mask++) frames[mask] = Bake(MakeBridge(mask), $"placed_bridge{mask}");
        Placed["bridge"] = frames;

        // The icon: a short arched span with its rails.
        var icon = new Canvas(16, 16);
        for (int x = 1; x < 15; x++)
        {
            int lift = (int)MathF.Round(MathF.Sin((x - 1) / 13f * MathF.PI) * 3);
            icon.Rect(x, 8 - lift, 1, 4, x % 3 == 0 ? DeckDark : Deck);
            icon.Set(x, 8 - lift, DeckLight);
            icon.Set(x, 5 - lift, RailLight);
            icon.Set(x, 6 - lift, Rail);
            if (x % 4 == 1) icon.Rect(x, 5 - lift, 1, 4, RailDark);
        }
        icon.Rect(2, 12, 1, 3, RailDark);
        icon.Rect(13, 12, 1, 3, RailDark);
        icon.Outline(Outline);
        Icons["bridge"] = Bake(icon, "icon_bridge");
    }

    /// <param name="mask">Which sides join another bridge tile: 1 north, 2 east, 4 south, 8 west.</param>
    static Canvas MakeBridge(int mask)
    {
        var c = new Canvas(16, 16);
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, s = (mask & 4) != 0, wst = (mask & 8) != 0;
        // A bridge with neighbours only above and below runs north to south; anything else runs east to west.
        bool northSouth = (n || s) && !e && !wst;

        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int along = northSouth ? y : x, across = northSouth ? x : y;
                int plank = along / 4;
                bool gap = along % 4 == 3;
                float grain = H(plank, across / 3, 1201 + mask);
                Color col = gap ? DeckGap : grain < 0.2f ? DeckDark : grain > 0.85f ? DeckLight : Deck;
                if (!gap && along % 4 == 0) col = Color.Lerp(col, DeckLight, 0.45f);   // the lit edge of each plank
                c.Set(x, y, col);
            }
        // Nails where the planks cross the beams underneath.
        for (int p = 0; p < 4; p++)
        {
            int a = p * 4 + 1;
            if (northSouth)
            {
                c.Set(3, a, RailDark);
                c.Set(12, a, RailDark);
            }
            else
            {
                c.Set(a, 3, RailDark);
                c.Set(a, 12, RailDark);
            }
        }

        if (northSouth)
        {
            if (!wst) RailSide(c, 0, vertical: true);
            if (!e) RailSide(c, 13, vertical: true);
        }
        else
        {
            if (!n) RailSide(c, 0, vertical: false);
            if (!s) RailSide(c, 13, vertical: false);
        }
        return c;
    }

    /// <summary>A hand rail three pixels deep along one side, with a post every eight.</summary>
    static void RailSide(Canvas c, int at, bool vertical)
    {
        for (int i = 0; i < 16; i++)
        {
            bool post = i % 8 == 2 || i % 8 == 3;
            for (int d = 0; d < 3; d++)
            {
                Color col = d == 0 ? RailLight : d == 1 ? Rail : RailDark;
                if (post) col = d == 0 ? Rail : RailDark;
                if (vertical) c.Set(at + d, i, col);
                else c.Set(i, at + d, col);
            }
        }
    }
}
