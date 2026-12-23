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
    public static Sprite CastleGateBack = null!;      // the inside of the gate's arch where the portcullis hangs
    public static Sprite Portcullis = null!;          // the portcullis on its own, to be drawn up

    const int GateX = 60, GateW = 24, GateY = 80, GateMid = 72;

    /// <summary>Where the portcullis hangs in the castle's picture: from its left, and up from the foot of its wall.</summary>
    public static readonly Rectangle PortcullisAt = new(GateX + 4, GateY + 3 - CastleHeight, GateW - 8, 15);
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
            Castle[look] = Enumerable.Range(0, 4).Select(s => Whole(() => TallCastle(look, s), $"castle{look}_{s}")).ToArray();
        var gateBack = new Canvas(PortcullisAt.Width, PortcullisAt.Height);
        int gx0 = PortcullisAt.X, gy0 = CastleHeight + PortcullisAt.Y;
        for (int y = 0; y < gateBack.H; y++)
            for (int x = 0; x < gateBack.W; x++)
                gateBack.Set(x, y, GateGloom(gx0 + x, gy0 + y));
        CastleGateBack = Bake(gateBack, "castle_gate_back");
        var bars = new Canvas(PortcullisAt.Width, PortcullisAt.Height);
        PaintPortcullis(bars, -gx0, -gy0);
        Portcullis = Bake(bars, "portcullis");
        Crypt = new Sprite[CryptLooks][];
        for (int look = 0; look < CryptLooks; look++)
            Crypt[look] = Enumerable.Range(0, 4).Select(s => Bake(Raised(() => MakeCrypt(look, s), rise: 22), $"crypt{look}_{s}")).ToArray();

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

    /// <summary>How much further back up the picture a castle runs behind its front wall.</summary>
    const int CastleRise = 44;

    /// <summary>
    /// A castle seen from above at an angle: its front (towers, curtain wall and gatehouse), and behind it,
    /// running back up the picture, the walks along the side walls, the courtyard, the great keep, and the
    /// back wall with towers at its corners.
    /// </summary>
    static Canvas TallCastle(int look, int s)
    {
        var body = MakeCastle(look, s);
        var c = new Canvas(body.W, body.H + CastleRise);
        CastleBack(c, look, s);
        c.Blit(body, 0, CastleRise);
        c.Outline(Outline);
        return c;
    }

    static void CastleBack(Canvas c, int look, int s)
    {
        var p = Pal[s];
        bool snow = p.Snow;
        var (cloth, _, _) = BannerColors[look];
        var (rd, rm, rl) = look switch
        {
            0 => (Hex(0x2C3A52), Hex(0x3E5274), Hex(0x5A7298)),
            1 => (Hex(0x5E2420), Hex(0x8A3A2E), Hex(0xB0503C)),
            _ => (Hex(0x2E3238), Hex(0x3E434C), Hex(0x50565F)),
        };
        int R = CastleRise;
        // The courtyard, down between the walls, mostly in their shade.
        for (int y = 38; y < R + 40; y++)
            for (int x = 22; x < 122; x++)
            {
                var g = snow ? Snow : Noise.Hash(x / 2, y / 2, 160) < 0.3f ? p.GrassDark : p.Grass;
                if ((x * 7 + y * 3) % 23 == 0 && !snow) g = Hex(0x8A8478);
                c.Set(x, y, Lit(g, 0.62f + 0.2f * (y - 38) / (R + 2f)));
            }
        // The back wall: its walk on top behind a parapet, and its inner face towards us.
        Parapet(c, 10, 133, 8, snow);
        Walkway(c, 10, 133, 15, 21, snow);
        Blocks(c, 10, 22, 124, 16, KeepL, KeepM, KeepD, KeepMortar, 170 + look);
        Bevel(c, 10, 22, 124, 16, 8, 5, 171);
        Overhang(c, 10, 133, 22, 3, 0.6f);
        // The side walls' walks, running back from the front towers to the back corners.
        foreach (int x0 in new[] { 6, 122 })
        {
            for (int y = 15; y < R + 40; y++)
                for (int x = x0; x < x0 + 16; x++)
                {
                    int row = (y - 15) / 4;
                    bool joint = (y - 15) % 4 == 3 || (x + row * 3) % 8 == 0;
                    var col = joint ? KeepMortar : Noise.Hash((x + row * 3) / 8, row, 161) < 0.3f ? KeepM : Lit(KeepL, 1.04f);
                    if (snow) col = Noise.Hash(x, y, 162) < 0.12f ? SnowShade : Snow;
                    c.Set(x, y, col);
                }
            // Merlons along the outer edge, their tops lit.
            int ox = x0 == 6 ? x0 : x0 + 12;
            for (int y = 18; y < R + 36; y += 7)
            {
                c.Rect(ox, y, 4, 5, KeepM);
                c.HLine(ox, ox + 3, y, snow ? Snow : Lit(KeepL, 1.2f));
                c.VLine(ox, y, y + 4, Lit(KeepL, 1.05f));
                c.VLine(ox + 3, y + 1, y + 4, KeepD);
                c.HLine(ox, ox + 3, y + 5, KeepD);
            }
            // The inner edge drops away to the courtyard.
            int ix = x0 == 6 ? x0 + 15 : x0;
            c.VLine(ix, 15, R + 39, KeepD);
        }
        // The great keep behind the gatehouse, square and tall, under a pyramid roof.
        int kx = 52, kw = 40, kFace = 30;
        Blocks(c, kx, kFace, kw, R + 14 - kFace, KeepL, KeepM, KeepD, KeepMortar, 180 + look);
        Bevel(c, kx, kFace, kw, R + 14 - kFace, 8, 5, 181);
        Solid(c, kx, kx + kw - 1, kFace, R + 13, 0);
        foreach (int wx in new[] { kx + 9, kx + kw - 13 })
        {
            c.Rect(wx, kFace + 8, 4, 7, Gloom);
            c.HLine(wx + 1, wx + 2, kFace + 7, Gloom);
        }
        // Its roof: four slopes up to a point; the front one faces us, the left is in the sun.
        float cxk = kx + kw / 2f;
        for (int y = 0; y <= kFace; y++)
        {
            float t = y / (float)kFace;
            float half = 1 + t * (kw / 2f + 1);
            for (int x = (int)(cxk - half); x <= (int)(cxk + half); x++)
            {
                float dx = x + 0.5f - cxk;
                bool front = MathF.Abs(dx) < half * 0.55f + (y - kFace * 0.45f) * 0.6f;
                int side = front ? 0 : dx < 0 ? -1 : 1;
                int course = y / 3;
                var col = y % 3 == 2 ? rd : Noise.Hash((x + course * 2) / 4, course, 182) < 0.3f ? rl : rm;
                if (snow) col = Noise.Hash(x, y, 183) < 0.15f ? SnowShade : Snow;
                c.Set(x, y, Lit(col, side < 0 ? 1.08f : side > 0 ? 0.7f : 0.92f));
            }
        }
        c.Set((int)cxk, 0, Gfx.Gold);
        c.HLine(kx - 2, kx + kw + 1, kFace, rd);
        Overhang(c, kx, kx + kw - 1, kFace + 1, 3, 0.6f);
        // Towers at the back corners.
        foreach (int tx in new[] { 0, 112 })
        {
            bool spire = look != 2;
            int top = spire ? 22 : 12;
            Blocks(c, tx, top, 32, 40 - top, KeepL, KeepM, KeepD, KeepMortar, 190 + tx);
            Bevel(c, tx, top, 32, 40 - top, 8, 5, 191 + tx, 1.1f, 0.8f);
            Round(c, tx, top, 32, 40 - top);
            if (spire) Spire(c, tx + 16, 0, top, 16, rd, rm, rl, cloth, snow);
            else RoundBattlements(c, tx + 16, top, 17, snow);
        }
    }

    /// <summary>The inside of the castle gate's arch: the far wall dark, the jambs and the vault turning toward us.</summary>
    static Color GateGloom(int x, int y)
    {
        float dy = y - (GateY + 12f), dx = x + 0.5f - GateMid;
        float r2 = dx * dx + dy * dy;
        var col = Color.Lerp(GloomMid, Gloom, Math.Clamp((y - GateY) / 26f, 0, 1));
        if (x >= GateX + GateW - 4 && y >= GateY + 6) col = Color.Lerp(KeepD, KeepM, (x - (GateX + GateW - 4)) / 4f);   // lit jamb
        else if (x < GateX + 3 && y >= GateY + 6) col = Color.Lerp(Gloom, GloomMid, (x - GateX) / 3f);                  // shaded jamb
        else if (y < GateY + 12 && r2 > 9.5f * 9.5f) col = Lit(KeepD, 0.7f);                                           // the vault
        return col;
    }

    /// <summary>The portcullis hanging in the gate, half drawn up, its spikes over the way in.</summary>
    static void PaintPortcullis(Canvas c, int ox, int oy)
    {
        int gx = GateX + ox, gw = GateW, gy = GateY + oy;
        for (int x = gx + 4; x < gx + gw - 4; x += 4) c.VLine(x, gy + 3, gy + 15, Iron);
        foreach (int y in new[] { gy + 7, gy + 13 }) c.HLine(gx + 4, gx + gw - 5, y, Iron);
        for (int x = gx + 4; x < gx + gw - 4; x += 4) { c.Set(x, gy + 16, IronLight); c.Set(x, gy + 17, Iron); }
    }

    static Canvas MakeCastle(int look, int s)
    {
        var c = new Canvas(144, CastleHeight);
        var p = Pal[s];
        bool snow = p.Snow;
        var (cloth, clothDark, mark) = BannerColors[look];
        var (rd, rm, rl) = look switch
        {
            0 => (Hex(0x2C3A52), Hex(0x3E5274), Hex(0x5A7298)),   // blue slate
            1 => (Hex(0x5E2420), Hex(0x8A3A2E), Hex(0xB0503C)),   // red tiles
            _ => (Hex(0x2E3238), Hex(0x3E434C), Hex(0x50565F)),
        };

        // The curtain wall between the towers: its walkway seen from above behind the parapet, then its face.
        Walkway(c, 22, 121, 35, 45, snow);
        Blocks(c, 22, 46, 100, 66, KeepL, KeepM, KeepD, KeepMortar, 101 + look);
        Bevel(c, 22, 46, 100, 66, 8, 5, 101);
        Parapet(c, 22, 121, 39, snow);
        Overhang(c, 22, 121, 46, 3, 0.62f);

        // The towers either side, round, with arrow slits: spires on two looks, battlements on the third,
        // one of them tumbled down.
        foreach (int tx in new[] { 0, 112 })
        {
            bool ruined = look == 2 && tx == 112;
            bool spire = look != 2;
            int top = spire ? 36 : ruined ? 24 : 16;
            Blocks(c, tx, top, 32, CastleHeight - top, KeepL, KeepM, KeepD, KeepMortar, 7 + tx);
            Bevel(c, tx, top, 32, CastleHeight - top, 8, 5, 7 + tx, 1.1f, 0.8f);
            Round(c, tx, top, 32, CastleHeight - top);
            if (ruined)
            {
                // Jagged broken stonework, each broken edge lit, the dark inside showing through the gaps.
                for (int x = tx; x < tx + 32; x++)
                {
                    int drop = (int)(Noise.Hash(x / 3, 4, 77) * 7);
                    for (int y = top; y < top + drop; y++) c.Set(x, y, Color.Transparent);
                    c.Set(x, top + drop, snow ? Snow : Lit(KeepL, 1.2f));
                    c.Set(x, top + drop + 1, Lit(KeepM, 1.05f));
                    if (drop > 4 && x > tx + 3 && x < tx + 28) c.Set(x, top + drop + 2, GloomMid);
                }
            }
            else if (spire) Spire(c, tx + 16, 3, top, 18, rd, rm, rl, cloth, snow);
            else RoundBattlements(c, tx + 16, top, 17, snow);
            foreach (int sy in spire ? new[] { 54, 78 } : new[] { 38, 68 })
            {
                c.Rect(tx + 14, sy, 3, 9, Gloom);
                c.Set(tx + 15, sy - 1, Gloom);
                c.VLine(tx + 13, sy, sy + 8, Lit(KeepL, 1.15f));
                c.VLine(tx + 17, sy, sy + 8, KeepD);
                c.HLine(tx + 13, tx + 17, sy + 9, Lit(KeepL, 1.1f));
            }
        }

        // The gatehouse in the middle, tallest of all, with its own walk on top and two arched windows.
        Walkway(c, 46, 97, 12, 22, snow);
        Blocks(c, 46, 23, 52, 89, KeepL, KeepM, KeepD, KeepMortar, 55 + look);
        Bevel(c, 46, 23, 52, 89, 8, 5, 55);
        Parapet(c, 46, 97, 16, snow);
        Solid(c, 46, 97, 23, CastleHeight - 1, 0);
        Overhang(c, 46, 97, 23, 3, 0.62f);
        foreach (int wx in new[] { 58, 81 })
        {
            c.Rect(wx, 38, 5, 9, Gloom);
            c.HLine(wx + 1, wx + 3, 37, Gloom);
            c.VLine(wx + 4, 38, 46, GloomMid);
            Ledge(c, wx - 1, wx + 5, 47, snow ? Snow : KeepL, KeepD, 1);
        }
        // A pennant on a pole above it.
        c.VLine(72, 0, 13, Iron);
        c.Set(72, 0, IronLight);
        c.Poly(cloth, new Vector2(73, 1), new Vector2(84, 4), new Vector2(73, 7));
        c.HLine(73, 78, 3, clothDark);

        // Banners hanging either side of the gate.
        foreach (int bx in new[] { 50, 86 })
        {
            c.HLine(bx - 1, bx + 9, 52, Iron);
            c.Rect(bx, 53, 9, 22, cloth);
            c.VLine(bx, 53, 74, Lit(cloth, 1.15f));
            c.VLine(bx + 8, 53, 74, clothDark);
            c.Poly(cloth, new Vector2(bx, 75), new Vector2(bx + 4.5f, 79), new Vector2(bx + 9, 75));
            c.Set(bx + 4, 75, Color.Transparent);
            c.Set(bx + 4, 76, Color.Transparent);
            for (int y = 53; y < 76; y++) Shade(c, bx + 9, y, 0.66f);
            // A sun, a star or a tree, by look.
            int mx = bx + 4, my = 62;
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

        // The gate: a deep arch, its right side lit and its left in shadow, the portcullis drawn up inside.
        int gx = GateX, gw = GateW, gy = GateY, cx = GateMid;
        for (int y = gy - 4; y < CastleHeight; y++)
            for (int x = gx - 3; x < gx + gw + 3; x++)
            {
                float dy = y - (gy + 12f), dx = x + 0.5f - cx;
                float r2 = dx * dx + dy * dy;
                bool inArch = y >= gy + 12 ? x >= gx && x < gx + gw : r2 < 12.5f * 12.5f;
                bool rim = !inArch && (y >= gy + 12 ? (x >= gx - 3 && x < gx + gw + 3) : r2 < 15.5f * 15.5f);
                if (inArch) c.Set(x, y, GateGloom(x, y));
                else if (rim) c.Set(x, y, (x + y) % 5 == 0 ? KeepMortar : r2 < 13.5f * 13.5f || x == gx - 1 || x == gx + gw ? Lit(KeepL, 1.12f) : KeepL);
            }
        PaintPortcullis(c, 0, 0);
        // A keystone over the arch, and worn steps up to it.
        c.Rect(cx - 2, gy - 4, 4, 4, KeepL);
        c.HLine(cx - 2, cx + 1, gy - 4, Lit(KeepL, 1.2f));
        c.VLine(cx + 1, gy - 3, gy - 1, KeepD);
        Steps(c, gx - 2, gx + gw + 1, CastleHeight - 4, 2, KeepM);

        // A battered plinth all along the bottom, its top lit.
        foreach (var (x0, x1) in new[] { (0, gx - 4), (gx + gw + 4, 143) })
            Ledge(c, x0, x1, CastleHeight - 7, KeepL, KeepM, 1, 0.8f);
        for (int x = 0; x < 144; x++) { Shade(c, x, CastleHeight - 1, 0.65f); Shade(c, x, CastleHeight - 2, 0.82f); }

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
        if (snow) c.HLine(gx - 4, gx + gw + 3, CastleHeight - 4, Snow);
        c.Outline(Outline);
        return c;
    }

    /// <summary>The walk along the top of a wall, seen from above: flagstones from the back edge at y0 to the parapet at y1.</summary>
    static void Walkway(Canvas c, int x0, int x1, int y0, int y1, bool snow)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int row = (y - y0) / 3;
                bool joint = (y - y0) % 3 == 2 || (x + row * 4) % 9 == 0;
                var col = joint ? KeepMortar : Noise.Hash((x + row * 4) / 9, row, 150) < 0.3f ? KeepM : Lit(KeepL, 1.08f);
                if (snow) col = Noise.Hash(x, y, 151) < 0.12f ? SnowShade : Snow;
                c.Set(x, y, col);
            }
        // The back edge: a low wall, its top lit, its face shading the first flags.
        c.HLine(x0, x1, y0, snow ? Snow : Lit(KeepL, 1.18f));
        c.HLine(x0, x1, y0 + 1, KeepD);
        for (int x = x0; x <= x1; x++) Shade(c, x, y0 + 2, 0.8f);
    }

    /// <summary>The parapet along a wall's front edge: a low wall with merlons rising from it, each with its top in the sun.</summary>
    static void Parapet(Canvas c, int x0, int x1, int y, bool snow)
    {
        // The low wall between the merlons, its top a lit ledge.
        c.Rect(x0, y + 4, x1 - x0 + 1, 3, KeepM);
        c.HLine(x0, x1, y + 3, snow ? Snow : Lit(KeepL, 1.12f));
        c.HLine(x0, x1, y + 6, KeepD);
        for (int x = x0, i = 0; x + 4 <= x1; x += 7, i++)
        {
            c.Rect(x, y + 2, 5, 5, KeepM);
            c.VLine(x, y + 2, y + 6, Lit(KeepL, 1.05f));
            c.VLine(x + 4, y + 2, y + 6, KeepD);
            // The merlon's top, seen from above.
            c.HLine(x, x + 4, y, snow ? Snow : Lit(KeepL, 1.2f));
            c.HLine(x, x + 4, y + 1, snow ? SnowShade : KeepL);
            c.Set(x + 4, y + 1, KeepM);
            // Its shadow falling to the right on the walk behind.
            for (int yy = y; yy < y + 3; yy++) Shade(c, x + 5, yy, 0.72f);
        }
    }

    /// <summary>A conical slate spire on a round tower, seen from a little above, with a gilded finial and a flag.</summary>
    static void Spire(Canvas c, int cx, int apex, int baseY, int rx, Color dark, Color mid, Color light, Color flag, bool snow)
    {
        const float ry = 5;
        float h = baseY - apex;
        for (int y = apex; y <= baseY + (int)ry; y++)
            for (int x = cx - rx - 1; x <= cx + rx + 1; x++)
            {
                float t = (y - apex) / h;                                   // 0 at the tip, 1 at the base
                float w = rx * Math.Min(1, t);
                float dx = x + 0.5f - cx;
                if (MathF.Abs(dx) > w) continue;
                float u = w > 0 ? dx / w : 0;                               // -1 left edge, 1 right edge
                float bottom = baseY + ry * MathF.Sqrt(Math.Max(0, 1 - u * u)); // the front of the eave, curving toward us
                if (y > bottom) continue;
                // Courses of slates follow the curve of the cone.
                float course = y - ry * MathF.Sqrt(Math.Max(0, 1 - u * u)) * t;
                var col = ((int)course % 3 == 2) ? dark : Noise.Hash((int)(u * 6 + 6), (int)course / 3, 152) < 0.3f ? Color.Lerp(mid, light, 0.4f) : mid;
                if (snow && ((int)course % 3 != 2 || Noise.Hash(x, (int)course, 153) < 0.55f)) col = u > 0.4f ? SnowShade : Snow;
                // Round: lit on the left, turning into shade on the right.
                float k = u < -0.35f ? 1.18f - (u + 1) * 0.1f : u > 0.3f ? 0.95f - (u - 0.3f) * 0.5f : 1.02f - u * 0.15f;
                c.Set(x, y, Lit(col, k));
                if (y >= (int)bottom - 1) c.Set(x, y, Lit(dark, k * 0.8f));  // the eave
            }
        // The shadow the eave throws on the tower.
        for (int x = cx - rx; x <= cx + rx; x++)
        {
            float u = (x + 0.5f - cx) / rx;
            int by = (int)(baseY + ry * MathF.Sqrt(Math.Max(0, 1 - u * u)));
            for (int i = 1; i <= 3; i++) Shade(c, x, by + i, 0.55f + i * 0.12f);
        }
        // A gilded ball on the tip, and a little flag.
        c.Set(cx, apex - 1, Hex(0xF2C14E));
        c.Set(cx - 1, apex - 1, Hex(0xB8862E));
        c.VLine(cx, apex - 3, apex - 2, Iron);
        c.Rect(cx + 1, apex - 3, 4, 2, flag);
        c.Set(cx + 5, apex - 3, flag);
    }

    /// <summary>The top of a round tower: a stone platform seen from above, with merlons round its rim.</summary>
    static void RoundBattlements(Canvas c, int cx, int top, int rx, bool snow)
    {
        const float ry = 5;
        float cy = top;
        // The merlons along the back of the rim, standing up behind the platform.
        for (int i = 0; i < 7; i++)
        {
            float a = MathF.PI + (i + 0.5f) / 7f * MathF.PI;
            int x = (int)(cx + MathF.Cos(a) * (rx - 1)) - 1, y = (int)(cy + MathF.Sin(a) * ry);
            c.Rect(x, y - 4, 3, 4, KeepD);
            c.HLine(x, x + 2, y - 4, snow ? Snow : KeepM);
        }
        // The platform.
        for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                float ex = (x + 0.5f - cx) / rx, ey = (y + 0.5f - cy) / ry;
                if (ex * ex + ey * ey > 1) continue;
                var col = snow ? Snow : (x + y / 3 * 4) % 7 == 0 || y % 3 == 2 ? KeepMortar : Lit(KeepL, 1.05f);
                if (ex * ex + ey * ey > 0.7f) col = Lit(KeepM, ey < 0 ? 0.8f : 1.0f);
                c.Set(x, y, col);
            }
        // The merlons along the front of the rim, nearest us.
        for (int i = 0; i < 6; i++)
        {
            float a = (i + 0.5f) / 6f * MathF.PI;
            int x = (int)(cx - MathF.Cos(a) * (rx - 1)) - 2, y = (int)(cy + MathF.Sin(a) * ry);
            float k = 1.12f - i * 0.07f;
            c.Rect(x, y - 3, 5, 6, Lit(KeepM, k));
            c.HLine(x, x + 4, y - 3, snow ? Snow : Lit(KeepL, k + 0.08f));
            c.VLine(x + 4, y - 2, y + 2, KeepD);
        }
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
            // Two standing stones and a lintel across them, each block standing out, the lintel's top in the sun.
            Blocks(c, 24, 32, 8, 32, TombL, TombM, TombD, TombMortar, 61, 8, 8);
            Blocks(c, 48, 32, 8, 32, TombL, TombM, TombD, TombMortar, 62, 8, 8);
            Bevel(c, 24, 32, 8, 32, 8, 8, 61);
            Bevel(c, 48, 32, 8, 32, 8, 8, 62);
            Blocks(c, 20, 25, 40, 8, TombL, TombM, TombD, TombMortar, 63, 10, 8);
            Bevel(c, 20, 25, 40, 8, 10, 8, 63);
            c.Rect(20, 22, 40, 3, Lit(TombL, 1.12f));
            c.HLine(20, 59, 22, Lit(TombL, 1.25f));
            c.HLine(20, 59, 24, TombM);
            Overhang(c, 24, 55, 33, 3, 0.6f);
            if (snow) { c.HLine(20, 59, 22, Snow); c.HLine(20, 59, 23, Snow); }
            // Runes cut in the lintel.
            foreach (int rx in new[] { 28, 34, 40, 46, 52 }) c.VLine(rx, 27, 30, TombD);
        }
        else
        {
            // A small stone mausoleum: a plinth, walls, two columns, and a roof of stone slabs whose slopes run
            // back from the pediment.
            Blocks(c, 4, 54, 72, 10, TombL, TombM, TombD, TombMortar, 71);
            Bevel(c, 4, 54, 72, 10, 8, 5, 71);
            Ledge(c, 4, 75, 54, TombL, TombM, 1, 0.8f);
            Blocks(c, 10, 26, 60, 28, TombL, TombM, TombD, TombMortar, 72);
            Bevel(c, 10, 26, 60, 28, 8, 5, 72);
            Solid(c, 10, 69, 26, 53, 0);
            UnderRake(c, 40, 8, 27, 38, 4, 75, 26, (x, y) => Noise.Hash(x, y, 73) < 0.1f ? TombD : TombM);
            var slabs = Tiles(TombD, TombM, TombL, 5, 8, 74);
            GableRoof(c, 40, 8, 27, 38, 7, snow ? Snowed(slabs, 38) : slabs, TombL, TombD, 2, 0.6f);
            // The cornice under the pediment: a lit top, a shaded front.
            c.Rect(3, 25, 74, 4, TombL);
            c.HLine(3, 76, 25, Lit(TombL, 1.2f));
            c.HLine(3, 76, 27, TombM);
            c.HLine(3, 76, 28, TombD);
            Overhang(c, 10, 69, 29, 3, 0.6f);
            // A skull carved in the gable.
            c.Ball(40, 18, 3.5f, 3f, Hex(0xE8E2D0), Hex(0xD2CAB4), Hex(0xAFA690));
            c.Set(39, 18, Gloom); c.Set(41, 18, Gloom);
            c.HLine(39, 41, 21, Hex(0xD2CAB4));
            foreach (int colX in new[] { 15, 59 })
            {
                // Round columns: lit on the left, turning into shade on the right, with a capital and a base.
                for (int x = colX; x < colX + 6; x++)
                {
                    float k = x == colX ? 1.25f : x == colX + 1 ? 1.12f : x < colX + 4 ? 0.98f : x == colX + 4 ? 0.8f : 0.62f;
                    c.VLine(x, 29, 53, Lit(TombL, k));
                }
                for (int y = 31; y < 52; y += 4) c.Set(colX + 2, y, Lit(TombL, 0.9f));
                c.Rect(colX - 1, 29, 8, 2, Lit(TombL, 1.1f));
                c.HLine(colX - 1, colX + 6, 30, TombM);
                c.Rect(colX - 1, 52, 8, 2, TombM);
                c.HLine(colX - 1, colX + 6, 52, Lit(TombL, 1.1f));
                for (int y = 31; y < 52; y++) Shade(c, colX + 6, y, 0.7f);
            }
            if (snow) c.HLine(3, 76, 25, Snow);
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

        // The doorway: steps going down into the dark, its right side lit, its left in shadow.
        for (int y = 34; y < CryptHeight; y++)
            for (int x = dx0; x < dx0 + dw; x++)
            {
                float ax = x + 0.5f - (dx0 + dw / 2f), ay = y - 42f;
                if (y < 42 && ax * ax + ay * ay > 8f * 8f) continue;
                var col = Color.Lerp(Gloom, GloomMid, Math.Clamp((y - 40) / 24f, 0, 1));
                if (x >= dx0 + dw - 3 && y > 40) col = Color.Lerp(TombD, TombM, (x - (dx0 + dw - 3)) / 3f * Math.Clamp((y - 40) / 12f, 0, 1));
                c.Set(x, y, col);
            }
        for (int y = 34; y < CryptHeight; y++)
            foreach (int x in new[] { dx0 - 1, dx0 + dw })
            {
                float ax = x + 0.5f - (dx0 + dw / 2f), ay = y - 42f;
                if (y < 42 && ax * ax + ay * ay > 9.5f * 9.5f) continue;
                c.Set(x, y, x < dx0 ? Lit(TombL, 1.15f) : TombD);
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
        // Each flagstone's top-left edge catches the torchlight, its bottom-right edge sinks into shadow.
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int rx = (x + (y / 8 % 2) * 4 + v * 3) % 8, ry = y % 8;
                if (rx == 7 || ry == 7) continue;
                if (rx == 0 || ry == 0) Shade(c, x, y, 1.14f);
                else if (rx == 6 || ry == 6) Shade(c, x, y, 0.82f);
            }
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
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int row = y / 5, off = (row * 3 + v * 2) % 6;
                int rx = (x + off) % 6, ry = y % 5;
                if (rx == 5 || ry == 4) continue;
                if (rx == 0 || ry == 0) Shade(c, x, y, 1.12f);
                else if (rx == 4 || ry == 3) Shade(c, x, y, 0.84f);
            }
        return c;
    }

    static Canvas MakeDungeonWall(bool keep, int v)
    {
        var c = new Canvas(16, 16);
        if (keep) Blocks(c, 0, 0, 16, 16, KeepL, KeepM, KeepD, KeepMortar, 120 + v, 8, 4);
        else Blocks(c, 0, 0, 16, 16, TombL.Mul(0.85f), TombM.Mul(0.85f), TombD.Mul(0.85f), TombMortar, 130 + v, 6, 4);
        if (keep) Bevel(c, 0, 0, 16, 16, 8, 4, 120 + v, 1.16f, 0.72f);
        else Bevel(c, 0, 0, 16, 16, 6, 4, 130 + v, 1.14f, 0.74f);
        // The top edge of the wall, lit, then the face darkening toward a deep shadow where it meets the floor.
        c.HLine(0, 15, 0, keep ? Lit(KeepL, 1.25f) : Lit(TombL.Mul(0.85f), 1.2f));
        for (int y = 9; y < 14; y++)
            for (int x = 0; x < 16; x++) Shade(c, x, y, 1 - (y - 8) * 0.05f);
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
            {
                bool joint = y % 8 == 7 || (x + (y / 8 % 2) * 4) % 8 == 7;
                var col = Noise.Hash(x, y, keep ? 141 : 142) < 0.4f ? b : a;
                if (joint) col = Color.Lerp(col, Color.Black, 0.3f);
                else if (y % 8 == 0 || (x + (y / 8 % 2) * 4) % 8 == 0) col = Color.Lerp(col, Color.White, 0.06f);
                c.Set(x, y, col);
            }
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
