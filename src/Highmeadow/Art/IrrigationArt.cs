using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// The watering kit: wooden water channels that join their neighbours, a cast-iron hand pump,
/// and copper and iron sprinklers whose nozzles turn as they spray.
/// </summary>
public static partial class Sprites
{
    static readonly Color ChannelIn = Hex(0x3A2416), Copper = Hex(0xC8743A), CopperLight = Hex(0xEDA25E), CopperDark = Hex(0x8A4A26);
    static readonly Color Iron = Hex(0x4A4E58), IronLight = Hex(0x7A808C), IronDark = Hex(0x2E3038);
    public static readonly Color ChannelWater = Hex(0x3F7FBF), ChannelWaterTop = Hex(0x6FA8DC), ChannelGlint = Hex(0xD6ECFA);

    /// <summary>
    /// Where the water runs inside a channel tile, for each way it joins (1 north, 2 east, 4 south, 8 west).
    /// The drawing of the wood and the water laid in it each frame both use these.
    /// </summary>
    public static Rectangle[] ChannelInside(int mask)
    {
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, s = (mask & 4) != 0, w = (mask & 8) != 0;
        bool across = e || w || !(n || s), down = n || s;
        var list = new List<Rectangle>();
        if (across)
        {
            int left = w ? 0 : down ? 6 : 5, right = e ? 15 : down ? 9 : 10;
            list.Add(new Rectangle(left, 6, right - left + 1, 3));
        }
        if (down)
        {
            int top = n ? 0 : 6, bottom = s ? 15 : 8;
            list.Add(new Rectangle(6, top, 4, bottom - top + 1));
        }
        return list.ToArray();
    }

    /// <summary>The outside of the channel: the wooden walls around the water.</summary>
    static Rectangle[] ChannelBody(int mask)
    {
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, s = (mask & 4) != 0, w = (mask & 8) != 0;
        bool across = e || w || !(n || s), down = n || s;
        var list = new List<Rectangle>();
        if (across)
        {
            int left = w ? 0 : down ? 4 : 3, right = e ? 15 : down ? 11 : 12;
            list.Add(new Rectangle(left, 5, right - left + 1, 7));
        }
        if (down)
        {
            int top = n ? 0 : 4, bottom = s ? 15 : 11;
            list.Add(new Rectangle(4, top, 8, bottom - top + 1));
        }
        return list.ToArray();
    }

    static Canvas MakeChannel(int mask, bool water = false)
    {
        var c = new Canvas(16, 16);
        var inside = ChannelInside(mask);
        var body = ChannelBody(mask);
        bool In(int x, int y) => inside.Any(r => r.Contains(x, y));
        bool Body(int x, int y) => body.Any(r => r.Contains(x, y));
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                if (!Body(x, y)) continue;
                if (In(x, y))
                {
                    c.Set(x, y, water ? (In(x, y - 1) ? ChannelWater : ChannelWaterTop) : ChannelIn);
                    continue;
                }
                // Wood: lit on the rim above the water, darker on the faces below and to the right.
                Color col;
                if (In(x, y + 1)) col = WoodHi;
                else if (In(x, y - 1)) col = WoodLight;
                else if (In(x + 1, y)) col = WoodLight;
                else if (In(x - 1, y)) col = WoodDark;
                else if (In(x, y - 2) || In(x, y - 3)) col = y == 11 || !Body(x, y + 1) ? WoodDark : Wood;
                else col = Wood;
                // Plank seams along the sides.
                if (col == Wood && (x * 7 + y * 3) % 11 == 0) col = WoodDark;
                c.Set(x, y, col);
            }
        // Copper bands strapped over the walls near each open end.
        void BandAcross(int x)
        {
            for (int y = 5; y <= 11; y++)
                if (Body(x, y) && !In(x, y)) c.Set(x, y, y <= 5 ? CopperLight : y >= 10 ? CopperDark : Copper);
        }
        void BandDown(int y)
        {
            for (int x = 4; x <= 11; x++)
                if (Body(x, y) && !In(x, y)) c.Set(x, y, x <= 5 ? CopperLight : x >= 10 ? CopperDark : Copper);
        }
        if ((mask & 8) != 0) BandAcross(1);
        if ((mask & 2) != 0) BandAcross(14);
        if ((mask & 1) != 0) BandDown(1);
        if ((mask & 4) != 0) BandDown(14);
        return c;
    }

    /// <summary>A cast-iron hand pump on a stone footing. Frames move the handle down and back up.</summary>
    static Canvas MakePump(int frame)
    {
        var c = new Canvas(16, 26);
        // Stone footing.
        c.Rect(2, 21, 12, 5, Stone);
        c.HLine(2, 13, 21, StoneHi);
        c.HLine(2, 13, 25, StoneDark);
        c.VLine(7, 22, 24, StoneDark);
        c.VLine(13, 22, 25, StoneDark);
        // The barrel.
        c.Rect(5, 8, 6, 13, Iron);
        c.VLine(5, 8, 20, IronLight);
        c.VLine(10, 8, 20, IronDark);
        c.HLine(4, 11, 8, IronLight);
        c.HLine(4, 11, 20, IronDark);
        c.HLine(5, 10, 14, Copper);
        c.HLine(5, 10, 15, CopperDark);
        // A cap on top.
        c.Rect(6, 6, 4, 2, IronLight);
        c.Set(7, 5, IronLight);
        c.Set(8, 5, Iron);
        // The spout, pointing left over the channel.
        c.Rect(1, 15, 4, 2, Iron);
        c.HLine(1, 4, 15, IronLight);
        c.Set(1, 17, IronDark);
        // The handle: a lever pivoting on the right of the cap.
        int[] tipY = { 1, 3, 6, 3 };
        int ty = tipY[frame % 4];
        c.Line(9, 6, 15, ty, IronDark);
        c.Line(9, 5, 15, ty - 1, IronLight);
        c.Set(15, ty, Wood);
        c.Set(15, ty - 1, WoodLight);
        // A drip falling from the spout while the handle is down.
        if (frame % 4 == 2) c.Set(1, 19, ChannelWaterTop);
        if (frame % 4 == 3) c.Set(1, 20, ChannelWaterTop);
        return c;
    }

    /// <summary>
    /// A sprinkler: a metal riser with a head on top and a nozzle arm that swings round, a quarter turn
    /// each frame. The iron one is taller, with a copper band and an arm each way.
    /// </summary>
    static Canvas MakeSprinkler(int frame, bool iron)
    {
        int w = iron ? 16 : 14, h = iron ? 18 : 16;
        var c = new Canvas(w, h);
        int cx = w / 2 - 1;
        Color m = iron ? Iron : Copper, ml = iron ? IronLight : CopperLight, md = iron ? IronDark : CopperDark;
        // A little ring of earth round the foot.
        c.HLine(cx - 3, cx + 4, h - 1, Hex(0x5A3C24));
        c.HLine(cx - 2, cx + 3, h - 2, Hex(0x6E4A2C));
        // The riser.
        int headY = iron ? 4 : 4;
        for (int y = headY + 3; y < h - 1; y++)
        {
            c.Set(cx, y, ml);
            c.Set(cx + 1, y, md);
        }
        c.HLine(cx - 1, cx + 2, h - 4, md);
        c.Set(cx - 1, h - 4, m);
        if (iron)
        {
            c.HLine(cx - 1, cx + 2, headY + 6, Copper);
            c.Set(cx - 1, headY + 6, CopperLight);
        }
        // The head.
        c.Rect(cx - 1, headY, 4, 3, m);
        c.HLine(cx - 1, cx + 2, headY, ml);
        c.VLine(cx + 2, headY, headY + 2, md);
        c.Set(cx, headY - 1, ml);
        c.Set(cx + 1, headY - 1, m);
        // The nozzle arm: right, back, left, front, round and round.
        void Arm(int f)
        {
            (int dx, int dy)[] tips = { (5, -1), (2, -3), (-5, -1), (-1, 2) };
            var (dx, dy) = tips[f % 4];
            int ox = cx + (dx > 0 ? 2 : dx < 0 ? -1 : 0), oy = headY + 1;
            c.Line(ox, oy, ox + dx, oy + dy, md);
            c.Line(ox, oy - 1, ox + dx, oy + dy - 1, m);
            c.Set(ox + dx, oy + dy - 1, ml);
        }
        Arm(frame);
        if (iron) Arm(frame + 2);
        return c;
    }

    static void BuildIrrigation(Action<string, Canvas[]> add)
    {
        // Channels: one picture for each way they can join, drawn flat and without an outline at the joins.
        var channels = new Sprite[16];
        for (int mask = 0; mask < 16; mask++)
        {
            var ch = Canvas.WithRoom(0, () => MakeChannel(mask));
            ch.Outline(Outline);
            channels[mask] = Bake(ch, $"placed_pipe{mask}");
        }
        Placed["pipe"] = channels;
        var icon = MakeChannel(2 | 8, water: true);
        icon.Outline(Outline);
        Icons["pipe"] = Bake(icon, "icon_pipe");

        add("pump", Enumerable.Range(0, 4).Select(MakePump).ToArray());
        add("sprinkler", Enumerable.Range(0, 4).Select(f => MakeSprinkler(f, false)).ToArray());
        add("iron_sprinkler", Enumerable.Range(0, 4).Select(f => MakeSprinkler(f, true)).ToArray());
    }
}
