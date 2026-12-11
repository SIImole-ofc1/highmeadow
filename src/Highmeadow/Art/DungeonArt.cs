using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Old castles and crypts: the buildings out in the valley, the stone floors and walls inside, and
/// what's in them: wall torches, treasure chests, piles of gold, cobwebs, bones, coffins, a throne.
/// </summary>
public static partial class Sprites
{
    public const int CastleLooks = 3, CryptLooks = 2;
    public const int CastleHeight = 112, CryptHeight = 64;

    public static Sprite[][] Castle = null!;          // [look][season] 144x112
    public static Sprite[][] Crypt = null!;           // [look][season] 80x64
    public static Sprite[][] DungeonFloor = null!;    // [theme - 1][variant]
    public static Sprite[][] DungeonWallFace = null!; // [theme - 1][variant]
    public static Sprite[] DungeonWallTop = null!;    // [theme - 1]
    public static Sprite[] DungeonExit = null!;       // [theme - 1]

    static readonly Color KeepL = Hex(0xB9B6BE), KeepM = Hex(0x96939E), KeepD = Hex(0x716E7B), KeepMortar = Hex(0x585562);
    static readonly Color TombL = Hex(0x9A968A), TombM = Hex(0x7A766C), TombD = Hex(0x5C5952), TombMortar = Hex(0x44413C);
    static readonly Color Gloom = Hex(0x141014), GloomMid = Hex(0x2A2228);

    static readonly (Color Cloth, Color ClothDark, Color Mark)[] BannerColors =
    {
        (Hex(0xB5452F), Hex(0x7E2A22), Hex(0xF2C14E)),
        (Hex(0x3F6FB0), Hex(0x2B4E82), Hex(0xE6EEF7)),
        (Hex(0x4E7A3A), Hex(0x335427), Hex(0xF2C14E)),
    };

    static void BuildDungeons()
    {
        Castle = new Sprite[CastleLooks][];
        for (int look = 0; look < CastleLooks; look++)
            Castle[look] = Enumerable.Range(0, 4).Select(s => Bake(MakeCastle(look, s), $"castle{look}_{s}")).ToArray();
        Crypt = new Sprite[CryptLooks][];
        for (int look = 0; look < CryptLooks; look++)
            Crypt[look] = Enumerable.Range(0, 4).Select(s => Bake(MakeCrypt(look, s), $"crypt{look}_{s}")).ToArray();

        DungeonFloor = new[]
        {
            Enumerable.Range(0, 4).Select(v => Bake(MakeKeepFloor(v), $"keep_floor{v}")).ToArray(),
            Enumerable.Range(0, 4).Select(v => Bake(MakeTombFloor(v), $"tomb_floor{v}")).ToArray(),
        };
        DungeonWallFace = new[]
        {
            Enumerable.Range(0, 3).Select(v => Bake(MakeDungeonWall(true, v), $"keep_wall{v}")).ToArray(),
            Enumerable.Range(0, 3).Select(v => Bake(MakeDungeonWall(false, v), $"tomb_wall{v}")).ToArray(),
        };
        DungeonWallTop = new[] { Bake(MakeWallTop(true), "keep_top"), Bake(MakeWallTop(false), "tomb_top") };
        DungeonExit = new[] { Bake(MakeDungeonExit(true), "keep_exit"), Bake(MakeDungeonExit(false), "tomb_exit") };
    }

    /// <summary>Courses of stone blocks over a rectangle, each block a little different, lit along the top.</summary>
    static void Blocks(Canvas c, int x0, int y0, int w, int h, Color light, Color mid, Color dark, Color mortar, int seed, int bw = 8, int bh = 5)
    {
        for (int y = y0; y < y0 + h; y++)
        {
            int row = (y - y0) / bh, ry = (y - y0) % bh;
            int off = row % 2 == 0 ? 0 : bw / 2;
            for (int x = x0; x < x0 + w; x++)
            {
                if (!c.In(x, y)) continue;
                int bx = (x - x0 + off) / bw, rx = (x - x0 + off) % bw;
                Color col;
                if (ry == bh - 1 || rx == 0) col = mortar;
                else
                {
                    float v = Noise.Hash(bx, row, seed);
                    col = v < 0.28f ? dark : v < 0.82f ? mid : light;
                    if (ry == 0) col = Color.Lerp(col, light, 0.55f);
                    if (rx == bw - 1) col = Color.Lerp(col, dark, 0.45f);
                }
                c.Set(x, y, col);
            }
        }
    }

    /// <summary>Shades a stretch of wall like a round tower: lit on the left, dark on the right.</summary>
    static void Round(Canvas c, int x0, int y0, int w, int h)
    {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                if (!c.Has(x, y)) continue;
                float k = (x - x0 + 0.5f) / w;
                var col = c.Get(x, y);
                if (k < 0.2f) c.Set(x, y, Color.Lerp(col, Color.White, 0.12f * (1 - k / 0.2f)));
                else if (k > 0.65f) c.Set(x, y, Color.Lerp(col, Hex(0x2A2630), 0.38f * (k - 0.65f) / 0.35f));
            }
    }

    /// <summary>Battlements along the top of a wall: square stones with gaps, from x0 to x1 at y.</summary>
    static void Merlons(Canvas c, int x0, int x1, int y, Color light, Color mid, Color dark, bool snow, int broken = 0)
    {
        for (int x = x0, i = 0; x + 4 <= x1; x += 7, i++)
        {
            if (broken > 0 && Noise.Hash(i, broken, 9) < 0.45f) continue;
            c.Rect(x, y, 5, 5, mid);
            c.HLine(x, x + 4, y, light);
            c.VLine(x + 4, y + 1, y + 4, dark);
            if (snow)
            {
                c.HLine(x, x + 4, y, Snow);
                c.Set(x + 1, y + 1, SnowShade);
            }
        }
    }

    static Canvas MakeCastle(int look, int s)
    {
        var c = new Canvas(144, CastleHeight);
        var p = Pal[s];
        bool snow = p.Snow;
        var (cloth, clothDark, mark) = BannerColors[look];

        // The curtain wall between the towers.
        Blocks(c, 22, 46, 100, 66, KeepL, KeepM, KeepD, KeepMortar, 101 + look);
        Merlons(c, 23, 46, 41, KeepL, KeepM, KeepD, snow);
        Merlons(c, 99, 121, 41, KeepL, KeepM, KeepD, snow);
        c.HLine(22, 121, 46, KeepD);

        // The towers either side, round and taller, with arrow slits. One look has a tumbled top.
        foreach (int tx in new[] { 0, 112 })
        {
            bool ruined = look == 2 && tx == 112;
            int top = ruined ? 18 : 9;
            Blocks(c, tx, top, 32, CastleHeight - top, KeepL, KeepM, KeepD, KeepMortar, 7 + tx);
            Round(c, tx, top, 32, CastleHeight - top);
            if (ruined)
            {
                // Jagged broken stonework instead of battlements.
                for (int x = tx; x < tx + 32; x++)
                {
                    int drop = (int)(Noise.Hash(x / 3, 4, 77) * 7);
                    for (int y = top; y < top + drop; y++) c.Set(x, y, Color.Transparent);
                    if (snow) c.Set(x, top + drop, Snow);
                }
            }
            else
            {
                c.Rect(tx - 1, top - 1, 34, 3, KeepM);
                c.HLine(tx - 1, tx + 32, top - 1, KeepL);
                Merlons(c, tx, tx + 33, top - 6, KeepL, KeepM, KeepD, snow);
            }
            foreach (int sy in new[] { 36, 66 })
            {
                c.Rect(tx + 14, sy, 3, 9, Gloom);
                c.Set(tx + 15, sy - 1, Gloom);
                c.VLine(tx + 13, sy, sy + 8, KeepL);
            }
        }

        // The gatehouse in the middle, tallest of all, with two arched windows.
        Blocks(c, 46, 22, 52, 90, KeepL, KeepM, KeepD, KeepMortar, 55 + look);
        Merlons(c, 46, 99, 17, KeepL, KeepM, KeepD, snow);
        c.HLine(46, 97, 22, KeepL);
        foreach (int wx in new[] { 58, 81 })
        {
            c.Rect(wx, 36, 5, 9, Gloom);
            c.HLine(wx + 1, wx + 3, 35, Gloom);
            c.HLine(wx, wx + 4, 45, KeepL);
            if (snow) c.HLine(wx, wx + 4, 45, Snow);
        }
        // A pennant on a pole above it.
        c.VLine(72, 2, 17, Iron);
        c.Poly(cloth, new Vector2(73, 3), new Vector2(84, 6), new Vector2(73, 9));
        c.HLine(73, 78, 5, clothDark);

        // Banners hanging either side of the gate.
        foreach (int bx in new[] { 50, 86 })
        {
            c.HLine(bx - 1, bx + 9, 50, Iron);
            c.Rect(bx, 51, 9, 22, cloth);
            c.VLine(bx + 8, 51, 72, clothDark);
            c.Poly(cloth, new Vector2(bx, 73), new Vector2(bx + 4.5f, 77), new Vector2(bx + 9, 73));
            c.Set(bx + 4, 73, Color.Transparent);
            c.Set(bx + 4, 74, Color.Transparent);
            // A sun, a star or a tree, by look.
            int mx = bx + 4, my = 60;
            if (look == 0)
            {
                c.Rect(mx - 1, my - 1, 3, 3, mark);
                foreach (var (dx, dy) in new[] { (0, -3), (0, 3), (-3, 0), (3, 0) }) c.Set(mx + dx, my + dy, mark);
            }
            else if (look == 1)
            {
                c.VLine(mx, my - 3, my + 3, mark);
                c.HLine(mx - 3, mx + 3, my, mark);
                c.Set(mx - 1, my - 1, mark); c.Set(mx + 1, my + 1, mark);
            }
            else
            {
                c.VLine(mx, my, my + 4, mark);
                c.Poly(mark, new Vector2(mx - 3, my + 1), new Vector2(mx + 0.5f, my - 4), new Vector2(mx + 4, my + 1));
            }
        }

        // The gate: a deep arch with the portcullis drawn up.
        int gx = 60, gw = 24, gy = 74, cx = 72;
        for (int y = gy; y < CastleHeight; y++)
            for (int x = gx - 2; x < gx + gw + 2; x++)
            {
                float dy = y - (gy + 12f), dx = x + 0.5f - cx;
                bool inArch = y >= gy + 12 || dx * dx + dy * dy < 12.5f * 12.5f;
                bool rim = !inArch && (y >= gy + 12 ? x < gx || x >= gx + gw : dx * dx + dy * dy < 15f * 15f);
                if (rim && (x < gx - 2 || x >= gx + gw + 2)) continue;
                if (inArch && x >= gx && x < gx + gw) c.Set(x, y, Color.Lerp(GloomMid, Gloom, Math.Clamp((y - gy) / 26f, 0, 1)));
                else if (rim) c.Set(x, y, (x + y) % 5 == 0 ? KeepMortar : KeepL);
            }
        for (int x = gx + 1; x < gx + gw; x += 4) c.VLine(x, gy + 2, gy + 16, Iron);
        foreach (int y in new[] { gy + 8, gy + 14 }) c.HLine(gx + 1, gx + gw - 2, y, Iron);
        for (int x = gx + 1; x < gx + gw; x += 4) c.Set(x, gy + 17, IronLight);
        // Worn steps up to it.
        c.Rect(gx - 3, CastleHeight - 3, gw + 6, 3, KeepM);
        c.HLine(gx - 3, gx + gw + 2, CastleHeight - 3, KeepL);

        // Ivy climbing the walls: green in spring and summer, red in fall, bare stems in winter.
        var leaf = s == 2 ? Hex(0xB0582A) : p.Leaf;
        var leafDark = s == 2 ? Hex(0x7E3A1E) : p.LeafDark;
        foreach (var (ix, height) in new[] { (26, 34), (40, 22), (104, 28), (5, 40), (124, 30) })
        {
            int x = ix;
            for (int y = CastleHeight - 1; y > CastleHeight - height; y--)
            {
                x += Noise.Hash(ix, y, 3) < 0.3f ? -1 : Noise.Hash(ix, y, 4) < 0.3f ? 1 : 0;
                c.Set(x, y, Hex(0x4A3A2A));
                if (s == 3) continue;
                if (Noise.Hash(x, y, 5) < 0.55f) c.Set(x - 1, y, leaf);
                if (Noise.Hash(x, y, 6) < 0.5f) c.Set(x + 1, y, leafDark);
                if (Noise.Hash(x, y, 8) < 0.25f) c.Set(x + 2, y - 1, leaf);
            }
        }
        if (snow)
        {
            // Snow along the top of the curtain wall and the window ledges.
            c.HLine(22, 121, 46, Snow);
            c.HLine(46, 97, 22, Snow);
            c.HLine(gx - 3, gx + gw + 2, CastleHeight - 3, Snow);
        }
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeCrypt(int look, int s)
    {
        var c = new Canvas(80, CryptHeight);
        var p = Pal[s];
        bool snow = p.Snow;
        int dx0 = 32, dw = 16; // the doorway, over the door tile

        if (look == 1)
        {
            // A barrow: a long grassy mound with a doorway of great stones.
            for (int y = 18; y < CryptHeight; y++)
                for (int x = 0; x < 80; x++)
                {
                    float ex = (x - 39.5f) / 40f, ey = (y - 62f) / 44f;
                    if (ex * ex + ey * ey > 1) continue;
                    float lit = ex * -0.6f - ey * 0.8f;
                    var col = lit > 0.55f ? p.GrassHi : lit > 0.3f ? p.GrassLight : lit > -0.1f ? p.Grass : p.GrassDark;
                    if (Noise.Hash(x, y, 31) < 0.12f) col = p.GrassDark;
                    c.Set(x, y, col);
                }
            if (!snow)
                for (int i = 0; i < 6; i++)
                {
                    int fx = 10 + (int)(Noise.Hash(i, 1, 33) * 60), fy = 30 + (int)(Noise.Hash(i, 2, 33) * 20);
                    c.Set(fx, fy, p.Flowers[i % 4]);
                }
            // Two standing stones and a lintel across them.
            Blocks(c, 24, 32, 8, 32, TombL, TombM, TombD, TombMortar, 61, 8, 8);
            Blocks(c, 48, 32, 8, 32, TombL, TombM, TombD, TombMortar, 62, 8, 8);
            Blocks(c, 20, 25, 40, 8, TombL, TombM, TombD, TombMortar, 63, 10, 8);
            c.HLine(20, 59, 25, TombL);
            if (snow) c.HLine(20, 59, 25, Snow);
            // Runes cut in the lintel.
            foreach (int rx in new[] { 28, 34, 40, 46, 52 }) c.VLine(rx, 27, 30, TombD);
        }
        else
        {
            // A small stone mausoleum: a plinth, walls, two columns and a pointed roof.
            Blocks(c, 4, 54, 72, 10, TombL, TombM, TombD, TombMortar, 71);
            Blocks(c, 10, 26, 60, 28, TombL, TombM, TombD, TombMortar, 72);
            c.Poly(TombM, new Vector2(4, 27), new Vector2(40, 6), new Vector2(76, 27));
            c.Line(4, 27, 40, 6, TombL);
            c.Line(40, 6, 76, 27, TombD);
            c.Rect(3, 25, 74, 4, TombL);
            c.HLine(3, 76, 28, TombD);
            // A skull carved in the gable.
            c.Ball(40, 18, 3.5f, 3f, Hex(0xE8E2D0), Hex(0xD2CAB4), Hex(0xAFA690));
            c.Set(39, 18, Gloom); c.Set(41, 18, Gloom);
            c.HLine(39, 41, 21, Hex(0xD2CAB4));
            foreach (int colX in new[] { 15, 59 })
            {
                c.Rect(colX, 29, 6, 25, TombL);
                c.VLine(colX + 4, 29, 53, TombM);
                c.VLine(colX + 5, 29, 53, TombD);
                c.Rect(colX - 1, 29, 8, 2, TombL);
                c.Rect(colX - 1, 52, 8, 2, TombM);
            }
            if (snow)
            {
                c.Line(5, 26, 40, 7, Snow);
                c.Line(40, 7, 75, 26, Snow);
                c.HLine(3, 76, 25, Snow);
            }
            else
            {
                // Moss along the roof and the plinth.
                for (int x = 6; x < 74; x++)
                {
                    if (Noise.Hash(x, 1, 41) < 0.35f) c.Set(x, 25, p.GrassDark);
                    if (Noise.Hash(x, 2, 41) < 0.3f) c.Set(x, 54, p.Grass);
                }
            }
        }

        // The doorway: steps going down into the dark.
        for (int y = 34; y < CryptHeight; y++)
            for (int x = dx0; x < dx0 + dw; x++)
            {
                float ax = x + 0.5f - (dx0 + dw / 2f), ay = y - 42f;
                if (y < 42 && ax * ax + ay * ay > 8f * 8f) continue;
                c.Set(x, y, Color.Lerp(Gloom, GloomMid, Math.Clamp((y - 40) / 24f, 0, 1)));
            }
        for (int i = 0; i < 4; i++)
        {
            int y = CryptHeight - 2 - i * 4;
            var step = Color.Lerp(TombM, Gloom, i / 4f);
            c.HLine(dx0 + 1, dx0 + dw - 2, y, step);
            c.HLine(dx0 + 1, dx0 + dw - 2, y + 1, Color.Lerp(step, Gloom, 0.4f));
        }
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeKeepFloor(int v)
    {
        var c = new Canvas(16, 16);
        Color l = Hex(0x8E8A96), m = Hex(0x7E7A87), d = Hex(0x6E6A77), mortar = Hex(0x55525E);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int sx = (x + (y / 8 % 2) * 4 + v * 3) / 8, sy = y / 8;
                bool line = y % 8 == 7 || (x + (y / 8 % 2) * 4 + v * 3) % 8 == 7;
                float n = Noise.Hash(sx, sy + v * 5, 91);
                var col = line ? mortar : n < 0.33f ? d : n < 0.75f ? m : l;
                if (!line && Noise.Hash(x, y, 92 + v) < 0.06f) col = Color.Lerp(col, mortar, 0.5f);
                c.Set(x, y, col);
            }
        if (v == 3) c.Line(3, 2, 7, 6, mortar);
        return c;
    }

    static Canvas MakeTombFloor(int v)
    {
        var c = new Canvas(16, 16);
        Color l = Hex(0x6C685F), m = Hex(0x5E5A52), d = Hex(0x4E4B45), mortar = Hex(0x393631);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int row = y / 5;
                int off = (row * 3 + v * 2) % 6;
                bool line = y % 5 == 4 || (x + off) % 6 == 5;
                float n = Noise.Hash((x + off) / 6, row + v * 7, 95);
                var col = line ? mortar : n < 0.35f ? d : n < 0.8f ? m : l;
                if (!line && Noise.Hash(x, y, 96 + v) < 0.07f) col = Color.Lerp(col, Hex(0x4A5A3A), 0.6f); // moss
                c.Set(x, y, col);
            }
        return c;
    }

    static Canvas MakeDungeonWall(bool keep, int v)
    {
        var c = new Canvas(16, 16);
        if (keep) Blocks(c, 0, 0, 16, 16, KeepL, KeepM, KeepD, KeepMortar, 120 + v, 8, 4);
        else Blocks(c, 0, 0, 16, 16, TombL.Mul(0.85f), TombM.Mul(0.85f), TombD.Mul(0.85f), TombMortar, 130 + v, 6, 4);
        // A dark foot where the wall meets the floor, and a lit top edge.
        c.HLine(0, 15, 15, keep ? Hex(0x3E3B46) : Hex(0x2A2825));
        c.HLine(0, 15, 14, keep ? KeepMortar : TombMortar);
        if (v == 1) c.Line(5, 3, 8, 8, keep ? KeepMortar : TombMortar);
        if (v == 2 && !keep)
            for (int x = 0; x < 16; x++)
                if (Noise.Hash(x, 0, 133) < 0.5f) c.Set(x, 13 - (int)(Noise.Hash(x, 1, 133) * 3), Hex(0x4A5A3A));
        return c;
    }

    static Canvas MakeWallTop(bool keep)
    {
        var c = new Canvas(16, 16);
        Color a = keep ? Hex(0x34313C) : Hex(0x1E1C1A), b = keep ? Hex(0x2C2934) : Hex(0x181614);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, Noise.Hash(x, y, keep ? 141 : 142) < 0.4f ? b : a);
        return c;
    }

    static Canvas MakeDungeonExit(bool keep)
    {
        var c = keep ? MakeKeepFloor(0) : MakeTombFloor(0);
        // Daylight falling in from outside, brightest at the door.
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, Color.Lerp(c.Get(x, y), Hex(0xFFE7A8), 0.12f + 0.3f * y / 15f));
        if (!keep)
            for (int i = 0; i < 4; i++)
            {
                int y = 3 + i * 4;
                c.HLine(1, 14, y, Color.Lerp(TombL, Hex(0xFFE7A8), 0.2f + i * 0.15f));
            }
        else
        {
            c.Rect(3, 0, 10, 16, Color.Lerp(Hex(0x8A2A22), Hex(0xFFE7A8), 0.15f));
            c.VLine(3, 0, 15, Hex(0xC9A040));
            c.VLine(12, 0, 15, Hex(0xC9A040));
        }
        return c;
    }

    // ───────────────────────── What's inside ─────────────────────────

    static void BuildDungeonThings(Action<string, Canvas[]> add)
    {
        add(Core.Dungeons.TreasureChest, new[] { MakeTreasureChest(false, false), MakeTreasureChest(false, true), MakeTreasureChest(true, false), MakeTreasureChest(true, true) });
        add(Core.Dungeons.GoldPile, new[] { MakeGoldPile(false, false), MakeGoldPile(false, true), MakeGoldPile(true, false), MakeGoldPile(true, true) });
        add(Core.Dungeons.Sconce, new[] { MakeSconce(0), MakeSconce(1) });
        add(Core.Dungeons.Cobweb, new[] { MakeCobweb(false), MakeCobweb(true) });
        add(Core.Dungeons.BonePile, new[] { MakeBonePile(0), MakeBonePile(1), MakeBonePile(2) });
        add(Core.Dungeons.Coffin, new[] { MakeCoffin() });
        add(Core.Dungeons.Throne, new[] { MakeThrone() });
        add(Core.Dungeons.WeaponRack, new[] { MakeWeaponRack() });
    }

    /// <summary>An iron-bound chest; the great one bigger, with gold trim and a red gem. Open, it glitters.</summary>
    static Canvas MakeTreasureChest(bool great, bool open)
    {
        int w = great ? 20 : 16, h = great ? 18 : 15;
        var c = new Canvas(w, h);
        Color wood = Hex(0x6E3F22), woodL = Hex(0x8E5A32), woodD = Hex(0x4A2814);
        Color band = great ? GoldM : Iron, bandL = great ? GoldL : IronLight;
        int body = h - 9;
        // The box.
        c.Rect(1, h - body - 1, w - 2, body, wood);
        c.HLine(1, w - 2, h - body - 1, woodL);
        c.HLine(1, w - 2, h - 2, woodD);
        if (open)
        {
            // The lid tipped back, and treasure heaped inside.
            c.Rect(1, 1, w - 2, 5, woodD);
            c.HLine(1, w - 2, 1, wood);
            c.Rect(2, h - body - 3, w - 4, 3, GoldM);
            for (int x = 2; x < w - 2; x += 2) c.Set(x, h - body - 3, GoldL);
            c.Set(w / 2, h - body - 4, GoldL);
            if (great) c.Set(w / 2 - 3, h - body - 3, Hex(0xE04A5A));
        }
        else
        {
            // A rounded lid.
            c.Rect(1, h - body - 6, w - 2, 5, woodL);
            c.HLine(2, w - 3, h - body - 7, woodL);
            c.HLine(2, w - 3, h - body - 6, WoodHi);
            c.HLine(1, w - 2, h - body - 2, woodD);
        }
        // Bands and a lock.
        foreach (int bx in new[] { 3, w - 4 })
        {
            c.VLine(bx, open ? h - body - 1 : h - body - 6, h - 2, band);
            c.Set(bx, open ? h - body - 1 : h - body - 6, bandL);
        }
        c.Rect(w / 2 - 1, h - body - 2, 3, 3, band);
        c.Set(w / 2, h - body - 1, Gloom);
        if (great && !open) c.Set(w / 2, h - body - 4, Hex(0xE04A5A));
        return c;
    }

    static Canvas MakeGoldPile(bool big, bool glint)
    {
        var c = new Canvas(16, 12);
        int n = big ? 16 : 9;
        for (int i = 0; i < n; i++)
        {
            float a = Noise.Hash(i, big ? 2 : 1, 151), r = Noise.Hash(i, 3, 151);
            int x = 8 + (int)((a - 0.5f) * (big ? 12 : 8)), y = 10 - (int)(r * (big ? 6 : 4)) + Math.Abs(x - 8) / 3;
            c.Rect(x - 1, y, 3, 2, GoldM);
            c.Set(x - 1, y, GoldL);
            c.Set(x + 1, y + 1, GoldD);
        }
        if (glint)
        {
            int gx = big ? 6 : 8, gy = big ? 4 : 6;
            c.Set(gx, gy, Color.White);
            c.Set(gx - 1, gy, GoldL); c.Set(gx + 1, gy, GoldL);
            c.Set(gx, gy - 1, GoldL); c.Set(gx, gy + 1, GoldL);
        }
        return c;
    }

    /// <summary>An iron bracket on the wall holding a burning torch.</summary>
    static Canvas MakeSconce(int frame)
    {
        var c = new Canvas(16, 15);
        c.Rect(6, 10, 4, 3, Iron);
        c.HLine(6, 9, 10, IronLight);
        c.Line(8, 12, 8, 14, Iron);
        c.Rect(7, 6, 2, 5, Wood);
        c.Set(7, 6, WoodLight);
        PaintFlame(c, 8, 7, 0.8f, frame);
        return c;
    }

    /// <summary>A cobweb strung across a corner of the room: top-left, or top-right.</summary>
    static Canvas MakeCobweb(bool right)
    {
        var c = new Canvas(16, 16);
        var silk = new Color(230, 230, 240) * 0.7f;
        var faint = new Color(230, 230, 240) * 0.4f;
        for (int i = 0; i < 4; i++)
        {
            float a = i / 3f * MathHelper.PiOver2;
            c.Line(0, 0, (int)(MathF.Cos(a) * 15), (int)(MathF.Sin(a) * 15), silk);
        }
        for (int r = 4; r <= 13; r += 4)
            for (int k = 0; k <= 12; k++)
            {
                float a = k / 12f * MathHelper.PiOver2;
                float rr = r - MathF.Sin(a * 2) * 1.2f;
                c.Set((int)(MathF.Cos(a) * rr), (int)(MathF.Sin(a) * rr), faint);
            }
        if (!right) return c;
        var flipped = new Canvas(16, 16);
        flipped.Blit(c, 0, 0, flipX: true);
        return flipped;
    }

    static Canvas MakeBonePile(int v)
    {
        var c = new Canvas(16, 10);
        Color bone = Hex(0xE8E2D0), boneD = Hex(0xB9B09A);
        // A few bones crossed every which way.
        var lines = v switch
        {
            0 => new[] { (2, 8, 12, 5), (4, 4, 13, 9) },
            1 => new[] { (1, 7, 9, 8), (6, 5, 14, 7), (3, 9, 8, 4) },
            _ => new[] { (3, 6, 13, 8) },
        };
        foreach (var (x0, y0, x1, y1) in lines)
        {
            c.Line(x0, y0, x1, y1, bone);
            c.Set(x0, y0 - 1, bone); c.Set(x1, y1 - 1, bone);
            c.Set(x0, y0 + 1, boneD); c.Set(x1, y1 + 1, boneD);
        }
        if (v != 1)
        {
            // A skull.
            int sx = v == 0 ? 10 : 6;
            c.Ball(sx, 4, 2.8f, 2.6f, bone, bone, boneD);
            c.Set(sx - 1, 4, Gloom); c.Set(sx + 1, 4, Gloom);
            c.HLine(sx - 1, sx + 1, 7, boneD);
        }
        return c;
    }

    static Canvas MakeCoffin()
    {
        var c = new Canvas(14, 22);
        Color wood = Hex(0x5A3420), woodL = Hex(0x7A4A2C), woodD = Hex(0x3A2014);
        c.Poly(wood, new Vector2(3, 0), new Vector2(11, 0), new Vector2(13.5f, 6), new Vector2(11, 21), new Vector2(3, 21), new Vector2(0.5f, 6));
        c.Line(3, 0, 0, 6, woodL);
        c.Line(0, 6, 3, 21, woodL);
        c.Line(13, 6, 10, 21, woodD);
        // A cross of iron on the lid.
        c.VLine(7, 4, 14, Iron);
        c.HLine(5, 9, 7, Iron);
        c.Set(7, 4, IronLight);
        return c;
    }

    static Canvas MakeThrone()
    {
        var c = new Canvas(18, 28);
        Color oak = Hex(0x6E3F22), oakL = Hex(0x9A6236), velvet = Hex(0x8A2433), velvetL = Hex(0xB5384A);
        // The tall back, with gold finials.
        c.Rect(2, 2, 14, 18, oak);
        c.Rect(4, 4, 10, 14, velvet);
        c.VLine(4, 4, 17, velvetL);
        c.Set(2, 1, GoldM); c.Set(15, 1, GoldM);
        c.Set(2, 0, GoldL); c.Set(15, 0, GoldL);
        c.Poly(GoldM, new Vector2(7, 2), new Vector2(9, -1), new Vector2(11, 2));
        // Seat and arms.
        c.Rect(1, 17, 16, 5, oakL);
        c.Rect(3, 17, 12, 3, velvetL);
        c.Rect(0, 14, 3, 8, oakL);
        c.Rect(15, 14, 3, 8, oak);
        c.HLine(0, 2, 14, GoldM);
        c.HLine(15, 17, 14, GoldM);
        // Legs.
        c.Rect(1, 22, 3, 6, oak);
        c.Rect(14, 22, 3, 6, oak);
        c.Rect(4, 22, 10, 2, oak);
        return c;
    }

    static Canvas MakeWeaponRack()
    {
        var c = new Canvas(16, 24);
        // The frame.
        c.Rect(1, 20, 14, 3, Wood);
        c.HLine(1, 14, 20, WoodLight);
        c.Rect(1, 6, 14, 2, Wood);
        c.VLine(2, 6, 22, WoodDark);
        c.VLine(13, 6, 22, WoodDark);
        // Two spears and a sword.
        foreach (int x in new[] { 5, 10 })
        {
            c.VLine(x, 2, 21, WoodLight);
            c.Poly(MetalLight, new Vector2(x - 1, 3), new Vector2(x + 0.5f, -1), new Vector2(x + 2, 3));
        }
        c.VLine(8, 4, 19, MetalLight);
        c.HLine(6, 10, 15, GoldD);
        c.Rect(7, 16, 3, 3, WoodDark);
        // A round shield hung on the front.
        c.Ball(8, 13, 3.5f, 3.5f, Hex(0xB5452F), Hex(0x8A2A22), Hex(0x5E1A14));
        c.Set(8, 13, GoldL);
        return c;
    }
}
