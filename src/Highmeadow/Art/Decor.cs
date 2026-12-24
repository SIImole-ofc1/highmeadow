using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Decorations to build with: walls and floors that join up with their neighbours, and ornaments.
/// A wall or floor has 16 frames, one for each join mask (1 north, 2 east, 4 south, 8 west);
/// the hedge has 16 more for winter, with snow on top.
/// </summary>
public static partial class Sprites
{
    /// <summary>How far a wall stands up above its tile, in pixels.</summary>
    public const int WallHeight = 12;

    enum WallLook { Stone, Brick, Timber, Hedge, SnowHedge, Moonstone, Log, Plaster, Sandstone, Mossy, Marble, Glass, Ice, Obsidian }
    enum FloorLook { Cobble, Brick, Planks, Runes, Flags, Gravel, Steps, Parquet, Marble, Mosaic, Petals }

    static readonly Color BrickDark = Hex(0x7E3329), Brick = Hex(0xA8483A), BrickLight = Hex(0xC2604A), BrickHi = Hex(0xD98266);
    static readonly Color Mortar = Hex(0xD6C8B0), MortarDark = Hex(0xA89A84);
    static readonly Color HedgeDark = Hex(0x24572D), HedgeMid = Hex(0x33773A), Hedge = Hex(0x449144), HedgeLight = Hex(0x5EAD52), HedgeHi = Hex(0x8ACB68);
    static readonly Color BoneLight = Hex(0xF3ECDA), Bone = Hex(0xD8CBAA), BoneDark = Hex(0xA8987A);

    static void BuildDecor(Action<string, Canvas[]> add)
    {
        // (What joins up with its neighbours ends where they begin.)
        Canvas.Roomy(0, BuildJoined);

        add("stone_pillar", new[] { MakePillar() });
        add("owl_statue", new[] { MakeOwlStatue() });
        add("fountain", Enumerable.Range(0, 4).Select(MakeFountain).ToArray());
        add("planter", Enumerable.Range(0, 4).Select(MakePlanter).ToArray());
        add("barrel", new[] { MakeBarrel() });
        add("crate", new[] { MakeCrate() });
        add("garden_bench", new[] { MakeGardenBench() });
        add("banner", new[] { MakeBanner(0), MakeBanner(1), MakeBanner(2), MakeBanner(1) });
        add("bone_lantern", new[] { MakeBoneLantern(0), MakeBoneLantern(1) });
        add("shadow_lamp", Enumerable.Range(0, 4).Select(MakeShadowLamp).ToArray());
    }

    static void BuildJoined()
    {
        Joined("stone_wall", Masks(m => MakeWall(WallLook.Stone, m)), MakeWall(WallLook.Stone, 0, 4));
        Joined("brick_wall", Masks(m => MakeWall(WallLook.Brick, m)), MakeWall(WallLook.Brick, 0, 4));
        Joined("timber_wall", Masks(m => MakeWall(WallLook.Timber, m)), MakeWall(WallLook.Timber, 0, 4));
        Joined("hedge", Masks(m => MakeWall(WallLook.Hedge, m)).Concat(Masks(m => MakeWall(WallLook.SnowHedge, m))).ToArray(),
            MakeWall(WallLook.Hedge, 0, 4));
        Joined("cobble_floor", Masks(m => MakeFloor(FloorLook.Cobble, m)));
        Joined("brick_floor", Masks(m => MakeFloor(FloorLook.Brick, m)));
        Joined("plank_floor", Masks(m => MakeFloor(FloorLook.Planks, m)));
        Joined("moonstone_wall", Masks(m => MakeWall(WallLook.Moonstone, m)), MakeWall(WallLook.Moonstone, 0, 4));
        Joined("rune_floor", Masks(m => MakeFloor(FloorLook.Runes, m)));
    }

    static Canvas[] Masks(Func<int, Canvas> make) => Enumerable.Range(0, 16).Select(make).ToArray();

    /// <summary>Walls and floors draw their own edges, so they get no outline: neighbours meet seamlessly.</summary>
    static void Joined(string id, Canvas[] frames, Canvas? icon = null)
    {
        Placed[id] = frames.Select((f, i) => Bake(f, $"placed_{id}{i}")).ToArray();
        Icons[id] = Bake(icon ?? frames[0], "icon_" + id);
    }

    // ───────────────────────── Walls ─────────────────────────

    /// <summary>
    /// A wall piece: its top, lifted by the wall's height, over the tile; and below, its face, when
    /// nothing joins it on the south (the next piece's top covers it then).
    /// </summary>
    /// <param name="top">How deep the top is drawn: a whole tile, or less for a squat 16x16 icon.</param>
    static Canvas MakeWall(WallLook look, int mask, int top = 16)
    {
        int Hgt = top < 16 ? 16 - top : WallHeight;
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, s = (mask & 4) != 0, w = (mask & 8) != 0;
        var c = new Canvas(16, top + Hgt);
        for (int y = 0; y < top; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, BuiltWallTop(look, x, y));
        int bottom = top - 1;
        if (!s)
        {
            for (int y = 0; y < Hgt; y++)
                for (int x = 0; x < 16; x++)
                    c.Set(x, top + y, BuiltWallFace(look, x, y));
            bottom = top + Hgt - 1;
        }

        var (edge, lip) = look switch
        {
            WallLook.Stone => (Outline, StoneHi),
            WallLook.Brick => (Outline, BrickHi),
            WallLook.Timber => (Outline, WoodHi),
            WallLook.Moonstone => (Outline, Hex(0xEEE8FF)),
            WallLook.SnowHedge => (Hex(0x1C3A2A), Snow),
            >= WallLook.Log => BlockLip(look),
            _ => (Hex(0x1C3A2A), HedgeHi),
        };
        // The open sides of the top catch the light; the outline runs round the outside of the run.
        if (!n) c.HLine(0, 15, 1, lip);
        if (!w) c.VLine(1, n ? 0 : 1, top - 1, lip);
        if (!s) c.HLine(0, 15, top - 1, lip);
        if (!n) c.HLine(0, 15, 0, edge);
        if (!w) c.VLine(0, 0, bottom, edge);
        if (!e) c.VLine(15, 0, bottom, edge);
        if (!s)
        {
            c.HLine(0, 15, top, Color.Lerp(edge, BuiltWallFace(look, 0, 0), 0.5f)); // the shadow under the cap
            c.HLine(0, 15, bottom, edge);
        }

        if (look is WallLook.Hedge or WallLook.SnowHedge)
        {
            // Clipped hedges have soft corners.
            if (!n && !w) c.Set(0, 0, Color.Transparent);
            if (!n && !e) c.Set(15, 0, Color.Transparent);
            if (!s && !w) c.Set(0, bottom, Color.Transparent);
            if (!s && !e) c.Set(15, bottom, Color.Transparent);
            if (look == WallLook.SnowHedge && !s)
                for (int x = 1; x < 15; x++) // snow spilling over the front edge
                    if (H(x, 3, 91) < 0.45f) c.Set(x, top, SnowShade);
        }
        return c;
    }

    static Color BuiltWallTop(WallLook look, int x, int y)
    {
        if (look >= WallLook.Log) return BlockTop(look, x, y);
        float r = H(x, y, 31 + (int)look);
        switch (look)
        {
            case WallLook.Stone:
            {
                // Big capstones.
                bool joint = y == 7 || (y < 7 && x == 5) || (y > 7 && x == 12);
                if (joint) return Stone;
                return r < 0.1f ? StoneHi : r > 0.9f ? Stone : StoneLight;
            }
            case WallLook.Brick:
            {
                // Bricks laid flat along the top.
                int course = y / 4;
                if (y % 4 == 3 || (x + (course % 2) * 4) % 8 == 7) return MortarDark;
                return r < 0.1f ? BrickHi : H((x + (course % 2) * 4) / 8, course, 37) < 0.3f ? Brick : BrickLight;
            }
            case WallLook.Timber:
            {
                // Boards along the top.
                if (y % 4 == 3) return WoodDark;
                if (x == (y / 4 * 5 + 3) % 16) return WoodDark;
                return r < 0.12f ? WoodHi : WoodLight;
            }
            case WallLook.SnowHedge:
                return r < 0.12f ? HedgeLight : r < 0.4f ? SnowShade : Snow;
            case WallLook.Moonstone:
            {
                // Pale lilac capstones, flecked with glints.
                bool joint = y == 7 || (y < 7 && x == 9) || (y > 7 && x == 3);
                if (joint) return Hex(0x8A84A8);
                return r < 0.06f ? Color.White : r < 0.2f ? Hex(0xDCD6F2) : Hex(0xC4BEE0);
            }
            default:
                return r < 0.18f ? HedgeHi : r < 0.55f ? HedgeLight : r < 0.85f ? Hedge : HedgeMid;
        }
    }

    static Color BuiltWallFace(WallLook look, int x, int y)
    {
        if (look >= WallLook.Log) return BlockFace(look, x, y);
        float r = H(x, y, 41 + (int)look);
        float dusk = 1 - y * 0.012f; // a touch darker toward the ground
        switch (look)
        {
            case WallLook.Stone:
            {
                // Courses of dressed stone, each block bevelled on top.
                int course = y / 4, row = y % 4;
                int off = new[] { 0, 5, 2 }[course % 3];
                if (row == 3 || (x + 16 - off) % 8 == 7) return StoneDark.Mul(dusk);
                return (row == 0 ? StoneLight : r < 0.1f ? StoneLight : Stone).Mul(dusk);
            }
            case WallLook.Brick:
            {
                int course = y / 3, row = y % 3;
                if (row == 2) return Mortar.Mul(dusk);
                int bx = (x + (course % 2) * 4) / 8;
                if ((x + (course % 2) * 4) % 8 == 7) return Mortar.Mul(dusk);
                float shade = H(bx, course, 47);
                var col = shade < 0.3f ? BrickDark.Mix(Brick, 0.5f) : shade > 0.75f ? BrickLight : Brick;
                return (row == 0 ? col.Mix(BrickHi, 0.3f) : col).Mul(dusk);
            }
            case WallLook.Timber:
            {
                // Upright planks with a beam across.
                if (y is 4 or 5) return y == 4 ? Wood : WoodDark;
                if (x % 4 == 3) return WoodDark.Mul(dusk);
                if ((x % 4 == 1) && y is 2 or 8) return MetalDark; // nails
                return (x % 4 == 0 ? WoodLight : Wood).Mul(dusk);
            }
            case WallLook.Moonstone:
            {
                // Blue-grey blocks, one rune in each glowing violet.
                int course = y / 5, row = y % 5;
                int off = course % 2 * 4;
                if (row == 4 || (x + off) % 8 == 7) return Hex(0x4A4668).Mul(dusk);
                int bx = (x + off) % 8, block = (x + off) / 8;
                bool rune = row is 1 or 2 && (bx == 3 || (bx == 2 + row % 2 && H(block, course, 71) < 0.5f)) && H(block, course, 73) < 0.45f;
                if (rune) return Hex(0xC89AFF);
                return (row == 0 ? Hex(0xA8A2CC) : r < 0.08f ? Hex(0xB8B2D8) : Hex(0x8A84B0)).Mul(dusk);
            }
            default:
            {
                float d = y / (float)WallHeight;
                return r < 0.15f - d * 0.1f ? HedgeLight : r < 0.5f - d * 0.2f ? Hedge : r < 0.85f ? HedgeMid : HedgeDark;
            }
        }
    }

    // ───────────────────────── Floors ─────────────────────────

    /// <summary>A floor tile: its pattern repeats every tile, so a yard of them is seamless; open sides get a kerb.</summary>
    static Canvas MakeFloor(FloorLook look, int mask)
    {
        var c = new Canvas(16, 16);
        switch (look)
        {
            case FloorLook.Cobble:
            {
                c.Rect(0, 0, 16, 16, Hex(0x5E5A52));
                // Two rows of rounded stones, the second shifted half a stone; those on the edges carry on next door.
                foreach (var (x, y) in new[] { (4, 4), (12, 4), (0, 12), (8, 12), (16, 12), (4, 20), (12, 20), (4, -4), (12, -4) })
                {
                    float r = H(x & 15, y & 15, 61);
                    var (l, m, d) = r < 0.33f ? (StoneHi, StoneLight, Stone) : r < 0.66f ? (StoneLight, Stone, StoneDark) : (StoneLight, Hex(0x9E9888), Hex(0x6E6A62));
                    c.Ball(x, y, 3.4f, 3.2f, l, m, d);
                }
                break;
            }
            case FloorLook.Brick:
            {
                c.Rect(0, 0, 16, 16, Hex(0xBFA888));
                // Basket weave: pairs of bricks, alternately along and across.
                for (int by = 0; by < 2; by++)
                    for (int bx = 0; bx < 2; bx++)
                    {
                        bool across = (bx + by) % 2 == 0;
                        for (int k = 0; k < 2; k++)
                        {
                            var rect = across ? new Rectangle(bx * 8, by * 8 + k * 4, 7, 3) : new Rectangle(bx * 8 + k * 4, by * 8, 3, 7);
                            // Paving is a duller, browner red than the walls, worn by feet.
                            float r = H(bx * 2 + k, by, 63);
                            var col = r < 0.3f ? Hex(0x7E4234) : r > 0.7f ? Hex(0xA65E46) : Hex(0x94503C);
                            c.Rect(rect.X, rect.Y, rect.Width, rect.Height, col);
                            c.HLine(rect.X, rect.Right - 1, rect.Y, col.Mix(Hex(0xC98A6A), 0.4f));
                        }
                    }
                break;
            }
            case FloorLook.Runes:
            {
                // Dark slate flags, a ring of glowing runes in each.
                c.Rect(0, 0, 16, 16, Hex(0x3A3850));
                c.HLine(0, 15, 8, Hex(0x2A2838));
                c.VLine(8, 0, 15, Hex(0x2A2838));
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                        if (c.Get(x, y) != Hex(0x2A2838) && H(x, y, 67) < 0.12f) c.Set(x, y, Hex(0x4A4866));
                var glow = Hex(0x9A7AF0);
                foreach (var (x, y) in new[] { (4, 2), (12, 2), (2, 4), (13, 5), (2, 11), (14, 11), (5, 13), (11, 14) })
                    c.Set(x, y, glow);
                c.Ellipse(8, 8, 4.5f, 4.5f, Hex(0x6E5AB8));
                c.Ellipse(8, 8, 3.5f, 3.5f, Hex(0x3A3850));
                c.Set(8, 8, Hex(0xC8B0FF));
                break;
            }
            default:
            {
                // Boards four pixels wide, their ends staggered, nailed down at each end.
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int board = y / 4, row = y % 4, joint = (board * 5 + 3) % 16;
                        Color col = row == 3 || x == joint ? WoodDark : row == 0 ? WoodHi : H(x, y, 65) < 0.15f ? Wood : WoodLight;
                        c.Set(x, y, col);
                    }
                for (int board = 0; board < 4; board++)
                {
                    int joint = (board * 5 + 3) % 16;
                    c.Set((joint + 1) % 16, board * 4 + 1, WoodDark);
                    c.Set((joint + 15) % 16, board * 4 + 1, WoodDark);
                }
                break;
            }
        }

        var kerb = look switch { FloorLook.Cobble => Hex(0x45413B), FloorLook.Brick => Hex(0x6E2E24), FloorLook.Runes => Hex(0x1E1C2A), _ => Hex(0x4A2E18) };
        var kerbLight = look switch { FloorLook.Cobble => Stone, FloorLook.Brick => BrickLight, FloorLook.Runes => Hex(0x5A5678), _ => Wood };
        if ((mask & 1) == 0) { c.HLine(0, 15, 0, kerb); c.HLine(0, 15, 1, kerbLight); }
        if ((mask & 4) == 0) c.HLine(0, 15, 15, kerb);
        if ((mask & 8) == 0) c.VLine(0, 0, 15, kerb);
        if ((mask & 2) == 0) c.VLine(15, 0, 15, kerb);
        return c;
    }

    // ───────────────────────── Ornaments ─────────────────────────

    static Canvas MakePillar()
    {
        var c = new Canvas(12, 30);
        // Shaft, rounded by its shading, with two flutes.
        for (int y = 5; y < 26; y++)
            for (int x = 2; x < 10; x++)
                c.Set(x, y, x <= 3 ? StoneLight : x >= 8 ? StoneDark : x is 5 or 7 ? Stone.Mul(0.88f) : Stone);
        c.VLine(3, 5, 25, StoneHi);
        // Capital and base.
        c.Rect(0, 1, 12, 4, Stone);
        c.HLine(0, 11, 1, StoneHi);
        c.HLine(0, 11, 2, StoneLight);
        c.HLine(1, 10, 4, StoneDark);
        c.Rect(0, 25, 12, 5, Stone);
        c.HLine(0, 11, 25, StoneLight);
        c.HLine(1, 10, 27, StoneLight);
        c.HLine(0, 11, 29, StoneDark);
        c.VLine(11, 25, 29, StoneDark);
        return c;
    }

    /// <summary>A stone owl on a plinth, ear tufts up, big carved eyes.</summary>
    static Canvas MakeOwlStatue()
    {
        var c = new Canvas(16, 28);
        c.Rect(1, 21, 14, 7, Stone);
        c.HLine(1, 14, 21, StoneHi);
        c.HLine(1, 14, 22, StoneLight);
        c.HLine(3, 12, 24, Stone.Mul(0.86f));
        c.VLine(14, 22, 27, StoneDark);
        c.HLine(1, 14, 27, StoneDark);
        // Body and head in one.
        c.Ball(8, 13.5f, 6, 7.5f, StoneLight, Stone, StoneDark);
        // Little ear tufts, and the pale disc of the face.
        c.Poly(Stone, new Vector2(3, 4), new Vector2(6, 7), new Vector2(3, 8));
        c.Poly(StoneDark, new Vector2(13, 4), new Vector2(10, 7), new Vector2(13, 8));
        c.Ellipse(5, 9.5f, 3, 2.8f, StoneLight);
        c.Ellipse(11, 9.5f, 3, 2.8f, StoneLight);
        // Eyes: carved rings round round pupils.
        foreach (int ex in new[] { 5, 11 })
        {
            c.Ellipse(ex, 9.5f, 2.3f, 2.3f, StoneDark);
            c.Ellipse(ex, 9.5f, 1.5f, 1.5f, StoneHi);
            c.Set(ex, 10, StoneDark);
        }
        // Beak.
        c.Set(8, 11, StoneDark);
        c.Set(8, 12, StoneDark);
        c.Set(7, 11, Stone.Mul(0.8f));
        // Folded wings and chest feathers.
        c.Line(3, 13, 4, 19, StoneDark);
        c.Line(13, 13, 12, 19, StoneDark);
        foreach (var (x, y) in new[] { (7, 15), (9, 15), (8, 17), (6, 17), (10, 17) }) c.Set(x, y, Stone.Mul(0.82f));
        // Talons on the plinth.
        c.HLine(5, 6, 21, StoneDark);
        c.HLine(10, 11, 21, StoneDark);
        return c;
    }

    static readonly Color FountainWater = Hex(0x4A8FD1), FountainLight = Hex(0x8CC4F0), Foam = Hex(0xE8F6FF);

    /// <summary>A round stone basin with a little bowl on a column, water spilling over all day.</summary>
    static Canvas MakeFountain(int frame)
    {
        var c = new Canvas(22, 24);
        // Basin wall and rim.
        c.Ellipse(11, 19.5f, 10.5f, 3.6f, StoneDark);
        c.Rect(1, 15, 21, 5, Stone);
        c.VLine(1, 15, 19, StoneLight);
        c.VLine(2, 15, 19, StoneLight);
        c.VLine(21, 15, 19, StoneDark);
        c.Ellipse(11, 15, 10.5f, 3.6f, StoneLight);
        c.Ellipse(11, 15, 8.6f, 2.5f, FountainWater);
        c.Ellipse(11, 14.6f, 8, 1.6f, FountainWater.Mix(FountainLight, 0.35f));
        // Ripples spreading from where the water falls.
        float rr = 2 + frame * 1.6f;
        for (int a = 0; a < 24; a++)
        {
            float t = a / 24f * MathF.Tau;
            int x = (int)MathF.Round(11 + MathF.Cos(t) * rr), y = (int)MathF.Round(15.2f + MathF.Sin(t) * rr * 0.3f);
            if (c.Get(x, y) == FountainWater || c.Get(x, y) == FountainWater.Mix(FountainLight, 0.35f)) c.Set(x, y, FountainLight);
        }
        // Column and bowl.
        c.Rect(10, 6, 3, 9, Stone);
        c.VLine(10, 6, 14, StoneLight);
        c.VLine(12, 6, 14, StoneDark);
        c.Ellipse(11, 6, 4.5f, 1.8f, StoneLight);
        c.HLine(7, 15, 7, StoneDark);
        c.Ellipse(11, 5.6f, 3.2f, 0.9f, FountainLight);
        // The spout, bobbing.
        int top = 1 + (frame % 2);
        c.VLine(11, top, 5, Foam);
        c.Set(10, top + 1, FountainLight);
        c.Set(12, top + 1, FountainLight);
        // FountainWater falling from the bowl's lip into the basin, the drops moving down each frame.
        foreach (int x in new[] { 6, 16 })
            for (int y = 7; y < 15; y++)
                if ((y + 4 - frame * 2) % 4 != 0) c.Set(x, y, (y + frame) % 3 == 0 ? Foam : FountainLight);
        return c;
    }

    /// <summary>A wooden planter of flowers: spring, summer, fall, and evergreen sprigs with berries in winter.</summary>
    static Canvas MakePlanter(int season)
    {
        var c = new Canvas(16, 15);
        var pal = Pal[season];
        // Stems and leaves.
        var stem = season == 3 ? Hex(0x2E5A4A) : pal.LeafDark;
        var leaf = season == 3 ? Hex(0x406E58) : season == 2 ? Hex(0x6E8A3A) : Hex(0x5EA048);
        foreach (int x in new[] { 3, 6, 9, 12 })
        {
            int top = 2 + (x * 7) % 3;
            c.VLine(x, top + 1, 8, stem);
            c.Set(x - 1, top + 3, leaf);
            c.Set(x + 1, top + 4, leaf);
        }
        // Blooms, or in winter red berries and snow.
        if (season == 3)
        {
            foreach (var (x, y) in new[] { (3, 3), (6, 4), (9, 2), (12, 4), (5, 6), (11, 6) })
            {
                c.Set(x, y, Hex(0xC0392B));
                c.Set(x + 1, y - 1, Snow);
            }
        }
        else
        {
            var cols = pal.Flowers;
            int i = 0;
            foreach (int x in new[] { 3, 6, 9, 12 })
            {
                int top = 2 + (x * 7) % 3;
                var col = cols[i++ % cols.Length];
                c.Set(x, top - 1, col);
                c.Set(x - 1, top, col);
                c.Set(x + 1, top, col);
                c.Set(x, top + 1, col);
                c.Set(x, top, season == 2 ? Hex(0x6E3A1A) : Hex(0xF5D86A));
            }
        }
        // The box.
        c.Rect(1, 8, 14, 7, Wood);
        c.HLine(1, 14, 8, WoodHi);
        c.HLine(2, 13, 9, Hex(0x4A3020));
        c.HLine(1, 14, 11, WoodDark);
        c.HLine(1, 14, 14, WoodDark);
        c.VLine(1, 8, 14, WoodLight);
        c.VLine(14, 9, 14, WoodDark);
        return c;
    }

    static Canvas MakeBarrel()
    {
        var c = new Canvas(12, 16);
        for (int y = 3; y < 16; y++)
        {
            int half = y is > 5 and < 13 ? 6 : 5;
            for (int x = 6 - half; x < 6 + half; x++)
            {
                Color col = x < 3 ? WoodLight : x > 8 ? WoodDark : Wood;
                if ((x - (6 - half)) % 3 == 2) col = col.Mul(0.8f);
                c.Set(x, y, col);
            }
        }
        // Iron hoops.
        foreach (int y in new[] { 5, 12 })
        {
            c.HLine(0, 11, y, MetalDark);
            c.Set(1, y, Metal);
            c.Set(2, y, Metal);
        }
        // The lid.
        c.Ellipse(6, 3, 5, 1.7f, WoodDark);
        c.Ellipse(6, 3, 4, 1.1f, Wood);
        c.HLine(3, 8, 3, WoodLight);
        return c;
    }

    static Canvas MakeCrate()
    {
        var c = new Canvas(14, 14);
        // Top.
        c.Rect(0, 0, 14, 4, WoodLight);
        c.HLine(0, 13, 0, WoodHi);
        c.HLine(0, 13, 2, Wood);
        // Front: a frame with a diagonal brace.
        c.Rect(0, 4, 14, 10, Wood);
        c.HLine(0, 13, 4, WoodDark);
        c.HLine(0, 13, 7, Wood.Mul(0.85f));
        c.HLine(0, 13, 10, Wood.Mul(0.85f));
        c.Rect(0, 4, 2, 10, WoodLight);
        c.Rect(12, 4, 2, 10, WoodDark);
        c.HLine(0, 13, 12, WoodLight);
        c.HLine(0, 13, 13, WoodDark);
        c.Line(2, 11, 11, 5, WoodLight);
        c.Line(2, 12, 12, 5, WoodDark);
        foreach (var (x, y) in new[] { (1, 5), (12, 5), (1, 12), (12, 12) }) c.Set(x, y, MetalDark);
        return c;
    }

    static Canvas MakeGardenBench()
    {
        var c = new Canvas(20, 14);
        // Back rest: two slats on posts.
        c.VLine(2, 0, 9, WoodDark);
        c.VLine(17, 0, 9, WoodDark);
        foreach (int y in new[] { 1, 4 })
        {
            c.HLine(1, 18, y, WoodLight);
            c.HLine(1, 18, y + 1, Wood);
        }
        // Seat.
        c.Rect(0, 7, 20, 3, WoodLight);
        c.HLine(0, 19, 7, WoodHi);
        c.HLine(0, 19, 9, Wood);
        // Legs.
        foreach (int x in new[] { 1, 17 })
        {
            c.Rect(x, 10, 2, 4, WoodDark);
            c.Set(x, 10, Wood);
        }
        return c;
    }

    /// <summary>A red banner with a golden sun on a pole, fluttering.</summary>
    static Canvas MakeBanner(int frame)
    {
        var c = new Canvas(15, 30);
        Color red = Hex(0xB5452F), redLight = Hex(0xD9663E), redDark = Hex(0x7A2A22), gold = Hex(0xE8B83E), goldLight = Hex(0xFFE08A);
        // Pole, cross bar and a gold knob.
        c.VLine(1, 3, 29, WoodDark);
        c.VLine(2, 3, 29, Wood);
        c.HLine(1, 13, 4, WoodDark);
        c.Ball(1.5f, 2, 1.6f, 1.6f, goldLight, gold, Hex(0xB08020));
        // The cloth, rippling more the further it hangs.
        for (int y = 5; y < 24; y++)
        {
            float sway = MathF.Sin(y * 0.45f + frame * 2.1f) * (y - 5) / 14f;
            int dx = (int)MathF.Round(sway);
            int notch = y >= 20 ? Math.Abs(y - 19) : 0; // the swallowtail
            for (int x = 4; x < 13; x++)
            {
                if (notch > 0 && x >= 8 - notch + 1 && x <= 8 + notch - 1) continue;
                Color col = x == 4 ? redLight : x == 12 ? redDark : red;
                if (MathF.Sin(y * 0.45f + frame * 2.1f) > 0.6f && x > 6) col = col.Mix(redLight, 0.4f);
                c.Set(x + dx, y, col);
            }
        }
        // A sun in the middle.
        int sx = 8 + (int)MathF.Round(MathF.Sin(12 * 0.45f + frame * 2.1f) * 0.5f);
        c.Ellipse(sx, 12, 2.2f, 2.2f, gold);
        c.Set(sx, 12, goldLight);
        foreach (var (x, y) in new[] { (0, -4), (0, 4), (-4, 0), (4, 0), (-3, -3), (3, -3), (-3, 3), (3, 3) })
            c.Set(sx + x, 12 + y, gold);
        return c;
    }

    /// <summary>Four bones lashed into a little cage round a cold green flame.</summary>
    static Canvas MakeBoneLantern(int frame)
    {
        var c = new Canvas(12, 21);
        // A flat stone underneath.
        c.Rect(1, 18, 10, 3, StoneDark);
        c.HLine(1, 10, 18, Stone);
        // The flame first, so the bones sit in front of it.
        Color l = Hex(0xEAFFF0), m = Hex(0x8CF0B0), d = Hex(0x3CBF7A);
        float sway = frame == 0 ? -0.5f : 0.5f;
        c.Ball(6, 14, 2.8f, 3.2f, m, d, d);
        c.Ball(6 + sway, 12.8f, 1.9f, 2.8f, l, m, m);
        c.Ball(6 + sway * 1.5f, 10.8f, 1f, 1.6f, l, l, m);
        // Upright bones with knobbly ends.
        foreach (int x in new[] { 2, 9 })
        {
            c.VLine(x, 6, 17, x < 6 ? BoneLight : Bone);
            c.Set(x - 1, 6, BoneLight);
            c.Set(x + 1, 6, Bone);
            c.Set(x - 1, 17, Bone);
            c.Set(x + 1, 17, BoneDark);
        }
        // A bone across the top, and one tied round the middle.
        c.HLine(1, 10, 4, BoneLight);
        c.HLine(1, 10, 5, BoneDark);
        c.Set(0, 3, BoneLight);
        c.Set(0, 5, Bone);
        c.Set(11, 3, Bone);
        c.Set(11, 5, BoneDark);
        c.HLine(2, 9, 17, BoneDark);
        // A little loop to hang it by.
        c.Set(5, 2, BoneDark);
        c.Set(6, 2, BoneDark);
        c.Set(5, 3, BoneDark);
        c.Set(6, 3, BoneDark);
        return c;
    }

    /// <summary>A dark slate post holding a violet orb that slowly pulses.</summary>
    static Canvas MakeShadowLamp(int frame)
    {
        var c = new Canvas(12, 23);
        Color slate = Hex(0x3A3346), slateLight = Hex(0x5A4E6E), slateDark = Hex(0x241F2E);
        c.Rect(3, 10, 6, 13, slate);
        c.VLine(3, 10, 22, slateLight);
        c.VLine(8, 10, 22, slateDark);
        c.Rect(1, 20, 10, 3, slate);
        c.HLine(1, 10, 20, slateLight);
        // Claws gripping the orb.
        c.Line(3, 10, 1, 6, slateLight);
        c.Line(8, 10, 10, 6, slateDark);
        // The orb, its bright heart swelling and shrinking.
        Color l = Hex(0xF0DEFF), m = Hex(0xA66BF0), d = Hex(0x5E2E9E);
        c.Ball(6, 5.5f, 4, 4, m, Hex(0x8450D0), d);
        float core = 1.1f + (frame == 2 ? 0.9f : frame % 2 == 1 ? 0.5f : 0);
        c.Ball(5.5f, 5, core, core, l, l, m);
        c.Set(4, 3, l);
        // Motes circling it.
        float a = frame / 4f * MathF.Tau;
        c.Set((int)MathF.Round(6 + MathF.Cos(a) * 5.4f), (int)MathF.Round(5.5f + MathF.Sin(a) * 2.5f), l);
        c.Set((int)MathF.Round(6 - MathF.Cos(a) * 5.4f), (int)MathF.Round(5.5f - MathF.Sin(a) * 2.5f), m);
        return c;
    }
}
