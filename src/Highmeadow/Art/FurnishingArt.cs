using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>Fences, blocks, paving, ornaments, swords, tools and presents (see <see cref="Furnishings"/>).</summary>
public static partial class Sprites
{
    /// <summary>The other fences: by item, [season][join mask].</summary>
    public static readonly Dictionary<string, Sprite[][]> Fences = new();

    /// <summary>A fence of any sort as it stands at a place, by which neighbours it joins.</summary>
    public static Sprite FenceLook(string? item, int season, int mask) =>
        item != null && Fences.TryGetValue(item, out var f) ? f[season][mask] : FenceJoin[season][mask];

    static void BuildFurnishings(Action<string, Canvas[]> add)
    {
        Canvas.Roomy(0, () =>
        {
            foreach (var id in Core.Furnishings.Fences)
            {
                if (id == "fence") continue;
                Fences[id] = Enumerable.Range(0, 4).Select(s => Enumerable.Range(0, 16).Select(m => Bake(MakeFenceOf(id, s, m), $"{id}{s}_{m}")).ToArray()).ToArray();
                Icons[id] = Bake(MakeFenceOf(id, 0, 10), "icon_" + id);
            }
            add("picket_gate", new[] { MakePicketGate(false), MakePicketGate(true) });
            add("iron_gate", new[] { MakeIronGate(false), MakeIronGate(true) });
            foreach (var (id, look) in new[] { ("log_wall", WallLook.Log), ("plaster_wall", WallLook.Plaster), ("sandstone_wall", WallLook.Sandstone), ("mossy_wall", WallLook.Mossy),
                ("marble_wall", WallLook.Marble), ("glass_wall", WallLook.Glass), ("ice_wall", WallLook.Ice), ("obsidian_wall", WallLook.Obsidian) })
                Joined(id, Masks(m => MakeWall(look, m)), MakeWall(look, 0, 4));
            foreach (var (id, look) in new[] { ("flagstone_floor", FloorLook.Flags), ("gravel_floor", FloorLook.Gravel), ("stepping_stones", FloorLook.Steps), ("parquet_floor", FloorLook.Parquet),
                ("marble_floor", FloorLook.Marble), ("mosaic_floor", FloorLook.Mosaic), ("petal_floor", FloorLook.Petals) })
                Joined(id, Masks(m => MakeFloorOf(look, m)));
        });

        add("garden_gnome", new[] { MakeGnome() });
        add("birdhouse", new[] { MakeBirdhouse(false), MakeBirdhouse(true) });
        add("bird_bath", Enumerable.Range(0, 3).Select(MakeBirdBath).ToArray());
        add("flower_arch", Enumerable.Range(0, 4).Select(MakeFlowerArch).ToArray());
        add("pinwheel", Enumerable.Range(0, 4).Select(MakePinwheel).ToArray());
        add("sundial", new[] { MakeSundial() });
        add("hay_bale", new[] { MakeHayBale() });
        add("log_pile", new[] { MakeLogPile(false), MakeLogPile(true) });
        add("flower_barrow", Enumerable.Range(0, 4).Select(MakeFlowerBarrow).ToArray());
        add("topiary", new[] { MakeClippedBox(false), MakeClippedBox(true) });
        add("jack_o_lantern", new[] { MakeJack(0), MakeJack(1) });
        add("parasol_table", new[] { MakeParasolTable() });
        add("mailbox", new[] { MakeMailbox() });
        add("paper_lanterns", new[] { MakePaperLanterns(0), MakePaperLanterns(1), MakePaperLanterns(0), MakePaperLanterns(2) });
        add("wind_chimes", new[] { MakeWindChimes(0), MakeWindChimes(1), MakeWindChimes(0), MakeWindChimes(-1) });
        add("armchair", new[] { MakeArmchair() });
        add("globe", Enumerable.Range(0, 4).Select(MakeGlobe).ToArray());
        add("grandfather_clock", new[] { MakeGrandfather(-1), MakeGrandfather(0), MakeGrandfather(1), MakeGrandfather(0) });
        add("piano", new[] { MakePiano() });
        add("teddy_bear", new[] { MakeTeddy() });
        add("stove", new[] { MakeStove(0), MakeStove(1) });
        add("flower_vase", Enumerable.Range(0, 4).Select(MakeVase).ToArray());
        add("round_rug", new[] { MakeRoundRug() });
        add("tapestry", new[] { MakeTapestry() });
        add("wall_mirror", new[] { MakeMirror() });
        add("wall_shelf", new[] { MakeShelf() });
        add("mounted_fish", new[] { MakeMountedFish() });
    }

    // ───────────────────────── Fences ─────────────────────────

    static readonly Color Lime = Hex(0xF8F6EE), LimeM = Hex(0xDCDCD2), LimeD = Hex(0xA8ACA8), WroughtL = Hex(0x6A7080), Wrought = Hex(0x3C404C), WroughtD = Hex(0x24262E);

    static Canvas MakeFenceOf(string id, int s, int mask)
    {
        var c = new Canvas(16, 16);
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, so = (mask & 4) != 0, w = (mask & 8) != 0, snow = Pal[s].Snow;
        int l = w ? 0 : 6, r = e ? 15 : 8;
        bool across = w || e;
        switch (id)
        {
            case "picket_fence":
                if (across)
                {
                    foreach (int y in new[] { 6, 11 }) { c.HLine(l, r, y, LimeM); c.HLine(l, r, y + 1, LimeD); }
                    for (int x = 1; x < 16; x += 4)
                    {
                        if (x < l || x + 1 > r) continue;
                        c.Rect(x, 3, 2, 12, Lime);
                        c.VLine(x + 1, 3, 14, LimeM);
                        c.Set(x, 2, Lime);
                    }
                }
                if (n) { c.Rect(6, 0, 3, 5, LimeM); c.VLine(6, 0, 4, Lime); }
                if (so) { c.Rect(6, 13, 3, 3, LimeM); c.VLine(6, 13, 15, Lime); }
                if (n || so || !across) { c.Rect(6, 3, 3, 12, LimeM); c.VLine(6, 3, 14, Lime); c.VLine(8, 3, 14, LimeD); c.Set(7, 2, Lime); }
                break;
            case "iron_fence":
                if (across)
                {
                    foreach (int y in new[] { 5, 12 }) c.HLine(l, r, y, Wrought);
                    c.HLine(l, r, 4, WroughtL);
                    for (int x = 1; x < 16; x += 4)
                    {
                        if (x < l || x > r) continue;
                        c.VLine(x, 2, 14, Wrought);
                        c.Set(x, 1, WroughtL);
                    }
                }
                if (n) { c.VLine(7, 0, 4, Wrought); c.VLine(6, 0, 4, WroughtL); }
                if (so) { c.VLine(7, 12, 15, Wrought); c.VLine(6, 12, 15, WroughtL); }
                if (n || so || !(w && e))
                {
                    c.Rect(6, 2, 3, 13, Wrought); c.VLine(6, 2, 14, WroughtL); c.VLine(8, 2, 14, WroughtD);
                    c.Ball(7.5f, 1.5f, 1.6f, 1.6f, Hex(0xF0D080), GoldM, GoldD);
                }
                break;
            case "rope_fence":
            {
                Color ropeL = Hex(0xE8CC92), rope = Hex(0xBE9A60), ropeD = Hex(0x84643A);
                for (int x = l; x <= r; x++)
                {
                    if (!across) break;
                    // Slack between the posts: lowest halfway, which is the edge of the tile.
                    float d = MathF.Abs(x + 0.5f - 7.5f) / 8f, sag = d * (2 - d) * 3;
                    foreach (int y0 in new[] { 4, 9 })
                    {
                        int y = y0 + (int)MathF.Round(sag);
                        c.Set(x, y, x % 3 == 0 ? rope : ropeL);
                        c.Set(x, y + 1, x % 3 == 1 ? ropeD : rope);
                    }
                }
                if (n) { c.VLine(6, 0, 4, ropeL); c.VLine(7, 0, 4, rope); }
                if (so) { c.VLine(6, 11, 15, ropeL); c.VLine(7, 11, 15, rope); }
                c.Rect(5, 2, 4, 13, Wood); c.VLine(5, 2, 14, WoodHi); c.VLine(8, 2, 14, WoodDark); c.HLine(5, 8, 1, WoodLight);
                c.HLine(5, 8, 5, rope); c.HLine(5, 8, 10, rope);
                break;
            }
            case "wattle_fence":
            {
                Color tl = Hex(0xC4A070), tm = Hex(0x94703F), td = Hex(0x5E4426);
                if (across)
                {
                    for (int y = 4; y < 14; y++)
                        for (int x = l; x <= r; x++)
                            c.Set(x, y, ((x / 4 + y / 2) & 1) == 0 ? (y % 2 == 0 ? tl : tm) : y % 2 == 0 ? tm : td);
                    for (int x = 2; x < 16; x += 4) if (x >= l && x <= r) { c.VLine(x, 2, 4, tl); c.VLine(x, 13, 14, td); }
                }
                if (n) for (int y = 0; y < 6; y++) c.HLine(6, 8, y, y % 2 == 0 ? tl : td);
                if (so) for (int y = 11; y < 16; y++) c.HLine(6, 8, y, y % 2 == 0 ? tl : td);
                if (n || so || !across) { c.Rect(6, 2, 3, 13, tm); c.VLine(6, 2, 14, tl); c.VLine(8, 2, 14, td); }
                break;
            }
            default:
            {
                // The rose trellis: a lattice with something climbing on it.
                if (across)
                {
                    for (int y = 2; y < 15; y++)
                        for (int x = l; x <= r; x++)
                            if ((x + y) % 5 == 0) c.Set(x, y, Hex(0xE0C89C));
                            else if ((x - y + 40) % 5 == 0) c.Set(x, y, Hex(0xB89A68));
                    c.HLine(l, r, 2, Hex(0xF0DCB4)); c.HLine(l, r, 14, Hex(0x94764A));
                }
                if (n || so || !(w && e))
                {
                    c.Rect(6, n ? 0 : 1, 3, so ? 16 : 14, Hex(0xC8AC78)); c.VLine(6, n ? 0 : 1, 14, Hex(0xF0DCB4)); c.VLine(8, n ? 0 : 1, 14, Hex(0x94764A));
                }
                var (gl, gd, bloom, bloomL) = s switch
                {
                    0 => (Hex(0x8CCB5C), Hex(0x3F8A44), Hex(0xF08AB0), Hex(0xFFD0E0)),
                    1 => (Hex(0x6CB850), Hex(0x2F7440), Hex(0xE0405E), Hex(0xFF98A4)),
                    2 => (Hex(0xD8A24A), Hex(0x8A5A2E), Hex(0xC23E3A), Hex(0xF08A6A)),
                    _ => (Hex(0x8A6A4A), Hex(0x5A4230), Hex(0x8A6A4A), Hex(0x8A6A4A)),
                };
                for (int i = 0; i < 22; i++)
                {
                    int x = (int)(H(i, 1, 5201) * 16), y = 1 + (int)(H(i, 2, 5201) * 13);
                    if (!c.Has(x, y) && !c.Has(x + 1, y) && !c.Has(x, y + 1)) continue;
                    if (x < l || x > r) continue;
                    c.Set(x, y, gl);
                    if (s < 3) c.Set(Math.Min(x + 1, r), y, gd);
                    if (s < 3 && y < 14) c.Set(x, y + 1, gd);
                }
                if (s < 3)
                    foreach (var (x, y) in new[] { (2, 4), (7, 8), (12, 5), (4, 11), (13, 11), (8, 2) })
                    {
                        if (x < l || x + 1 > r || s == 2 && x > 7) continue;
                        c.Rect(x, y, 2, 2, bloom); c.Set(x, y, bloomL);
                    }
                break;
            }
        }
        if (id != "iron_fence") c.Outline(Outline); // (its bars are as thin as an outline, and one would close the gaps)
        if (snow) SnowCap(c, 0, 0.25f, 5202);
        return c;
    }

    static Canvas MakePicketGate(bool open)
    {
        var c = new Canvas(16, 16);
        foreach (int x in new[] { 0, 14 }) { c.Rect(x, 2, 2, 14, LimeM); c.VLine(x, 2, 15, Lime); }
        if (open)
        {
            c.Rect(2, 4, 3, 11, Lime); c.VLine(4, 4, 14, LimeD); c.HLine(2, 4, 7, LimeM); c.HLine(2, 4, 11, LimeM);
            return c;
        }
        foreach (int y in new[] { 7, 12 }) { c.HLine(2, 13, y, LimeM); c.HLine(2, 13, y + 1, LimeD); }
        foreach (var (x, top) in new[] { (3, 5), (6, 3), (9, 3), (12, 5) }) { c.VLine(x, top, 14, Lime); if (x + 1 < 14) c.VLine(x + 1, top + 1, 14, LimeM); }
        c.Rect(11, 9, 2, 1, MetalDark);
        return c;
    }

    static Canvas MakeIronGate(bool open)
    {
        var c = new Canvas(16, 16);
        foreach (int x in new[] { 0, 14 }) { c.Rect(x, 2, 2, 14, Wrought); c.VLine(x, 2, 15, WroughtL); c.Set(x, 1, GoldM); c.Set(x + 1, 1, GoldD); }
        if (open)
        {
            c.VLine(2, 4, 15, Wrought); c.VLine(4, 3, 15, WroughtL); c.HLine(2, 4, 5, Wrought); c.HLine(2, 4, 13, Wrought);
            return c;
        }
        c.HLine(2, 13, 6, WroughtL); c.HLine(2, 13, 13, Wrought);
        for (int x = 3; x < 14; x += 2) c.VLine(x, 5, 15, Wrought);
        // A scroll at the top.
        c.Line(2, 5, 7, 1, Wrought); c.Line(13, 5, 8, 1, Wrought); c.Set(7, 0, GoldM); c.Set(8, 0, GoldM); c.Set(6, 4, WroughtL); c.Set(9, 4, WroughtL); c.Rect(7, 9, 2, 2, GoldM);
        return c;
    }

    // ───────────────────────── Blocks ─────────────────────────

    /// <summary>The line round a wall of blocks, and its bright upper edge.</summary>
    static (Color Edge, Color Lip) BlockLip(WallLook look) => look switch
    {
        WallLook.Log => (Outline, Hex(0xE8BE86)),
        WallLook.Plaster => (Outline, WoodLight),
        WallLook.Sandstone => (Hex(0x5E4228), Hex(0xFFF0C4)),
        WallLook.Mossy => (Hex(0x2A3428), Hex(0xA8D278)),
        WallLook.Marble => (Hex(0x5A5E70), Color.White),
        WallLook.Glass => (Hex(0x3A7470), Hex(0xF0FFFA)),
        WallLook.Ice => (Hex(0x4A7EB0), Color.White),
        _ => (Hex(0x0E0A14), Hex(0x9A86B4)),
    };

    static Color BlockTop(WallLook look, int x, int y)
    {
        float r = H(x, y, 5210 + (int)look);
        switch (look)
        {
            case WallLook.Log:
                return y % 5 == 4 ? WoodDark : y % 5 == 0 ? WoodHi : r < 0.12f ? Wood : WoodLight;
            case WallLook.Plaster:
                return y % 8 == 7 || x % 8 == 0 ? Timber : r < 0.15f ? Wood : WoodLight;
            case WallLook.Sandstone:
                return y == 7 || (y < 7 ? x == 6 : x == 11) ? Hex(0xC09458) : r < 0.12f ? Hex(0xFBE6B0) : r > 0.88f ? Hex(0xD8B070) : Hex(0xE9CB8C);
            case WallLook.Mossy:
            {
                if (y == 7 || (y < 7 ? x == 5 : x == 12)) return Hex(0x4A6A3C);
                float moss = Noise.Smooth(x * 0.35f, y * 0.35f, 5211);
                return moss > 0.5f ? (r < 0.3f ? Hex(0x8CC25C) : Hex(0x649A48)) : r < 0.12f ? StoneHi : StoneLight;
            }
            case WallLook.Marble:
                return y == 7 || x == (y < 7 ? 15 : 7) ? Hex(0xB4B8C8) : (x * 2 + y * 3) % 23 == 0 ? Hex(0xCED2DE) : Hex(0xF6F6FA);
            case WallLook.Glass:
                return x % 8 == 7 || y % 8 == 7 ? Hex(0x7CBCB2) : (x + y) % 9 == 2 ? Hex(0xF4FFFC) : Hex(0xC2EDE4);
            case WallLook.Ice:
                return y == 8 || x == (y < 8 ? 10 : 4) ? Hex(0x8CC2EA) : (x + y * 2) % 19 < 2 ? Color.White : r < 0.15f ? Hex(0xBCE0F8) : Hex(0xD8F0FF);
            default:
            {
                float v = Noise.Smooth(x * 0.5f, y * 0.5f, 5212);
                return MathF.Abs(v - 0.5f) < 0.035f ? Hex(0xE8502E) : r < 0.08f ? Hex(0x7A6A92) : r < 0.3f ? Hex(0x3E3450) : Hex(0x2C2438);
            }
        }
    }

    static Color BlockFace(WallLook look, int x, int y)
    {
        float r = H(x, y, 5220 + (int)look), dusk = 1 - y * 0.012f;
        switch (look)
        {
            case WallLook.Log:
            {
                int row = y % 4;
                if (row == 3) return WoodDark.Mul(dusk);
                return (row == 0 ? WoodHi : r < 0.12f ? Wood : row == 1 ? WoodLight : Wood).Mul(dusk);
            }
            case WallLook.Plaster:
                // A dark frame with a slanting brace.
                if (y <= 1 || y >= WallHeight - 1 || x is 0 or 15) return y == 0 ? Wood : Timber;
                if (Math.Abs((x - 1) - (WallHeight - 1 - y) * 1.3f) < 1.1f) return Timber;
                return (r < 0.1f ? PlasterShade : Plaster).Mul(dusk);
            case WallLook.Sandstone:
            {
                int course = y / 4, row = y % 4;
                if (row == 3 || (x + course % 2 * 4) % 8 == 7) return Hex(0xA87C48).Mul(dusk);
                return (row == 0 ? Hex(0xF2D89E) : r < 0.14f ? Hex(0xC89C5E) : Hex(0xDDB876)).Mul(dusk);
            }
            case WallLook.Mossy:
            {
                int course = y / 4, row = y % 4;
                if (row == 3 || (x + new[] { 0, 5, 2 }[course % 3]) % 8 == 7) return Hex(0x3C5234).Mul(dusk);
                float moss = Noise.Smooth(x * 0.4f, y * 0.4f, 5221) + (y < 3 ? 0.18f : 0) + (y > 8 ? 0.12f : 0);
                return (moss > 0.6f ? (r < 0.3f ? Hex(0x82B656) : Hex(0x578A40)) : row == 0 ? StoneLight : Stone).Mul(dusk);
            }
            case WallLook.Marble:
                if (y is 0 or 1 || y >= WallHeight - 2) return (y == 0 ? Color.White : Hex(0xC8CCDA)).Mul(dusk);
                if (x % 8 == 7) return Hex(0xAEB2C4).Mul(dusk);
                return ((x * 3 + y * 5 + (int)(H(x / 4, y / 4, 5222) * 3)) % 26 == 0 ? Hex(0xB8BED0) : Hex(0xEDEEF4)).Mul(dusk);
            case WallLook.Glass:
            {
                int bx = x % 8, by = y % 6;
                if (bx == 7 || by == 5) return Hex(0x5C9A92).Mul(dusk);
                if (bx + by is 3 or 4) return Hex(0xE8FFF8);
                return (bx == 0 || by == 0 ? Hex(0xB4E4DA) : by == 4 ? Hex(0x74B4AA) : Hex(0x92CEC4)).Mul(dusk);
            }
            case WallLook.Ice:
            {
                if (y == 6 || x == (y < 6 ? 9 : 5)) return Hex(0x6CAEE0);
                int slant = (x + y) % 11;
                return slant < 2 ? Hex(0xF0FAFF) : r < 0.12f ? Hex(0x9CD0F2) : Color.Lerp(Hex(0xC4E6FA), Hex(0x8CC4EC), y / 12f);
            }
            default:
            {
                float v = Noise.Smooth(x * 0.42f + 3, y * 0.42f, 5223), d = MathF.Abs(v - 0.5f);
                if (d < 0.03f) return Hex(0xFF9A4A);
                if (d < 0.06f) return Hex(0xC23A24);
                return (x + y * 2) % 13 == 0 ? Hex(0x6E5E86) : r < 0.2f ? Hex(0x352C46) : Hex(0x221C2E);
            }
        }
    }

    // ───────────────────────── Paving ─────────────────────────

    static Canvas MakeFloorOf(FloorLook look, int mask)
    {
        var c = new Canvas(16, 16);
        bool n = (mask & 1) != 0, e = (mask & 2) != 0, s = (mask & 4) != 0, w = (mask & 8) != 0;
        // How far a pixel is from an open side: loose stuff frays out there.
        int Rim(int x, int y) => Math.Min(Math.Min(n ? 99 : y, s ? 99 : 15 - y), Math.Min(w ? 99 : x, e ? 99 : 15 - x));
        switch (look)
        {
            case FloorLook.Flags:
            {
                Color joint = Hex(0x5E7A48);
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int slab = y < 7 ? (x < 9 ? 0 : 1) : y < 8 ? -1 : x < 5 ? 2 : x < 6 ? -1 : 3;
                        if (y < 7 && x == 9 || y == 15 || slab == 1 && x == 15 || slab == 3 && x == 15) slab = -1;
                        if (slab < 0) { c.Set(x, y, H(x, y, 5231) < 0.3f ? Hex(0x7CA458) : joint); continue; }
                        var col = slab switch { 0 => Hex(0xB2AEA2), 1 => Hex(0x9E9A92), 2 => Hex(0xA6A49C), _ => Hex(0xBAB4A4) };
                        bool lit = y is 0 or 8 || slab is 0 or 2 && x == 0;
                        if (lit) col = Lit(col, 1.25f); else if (y is 6 or 14) col = Lit(col, 0.82f);
                        else if (H(x, y, 5232) < 0.06f) col = Lit(col, 0.86f);
                        c.Set(x, y, col);
                    }
                break;
            }
            case FloorLook.Gravel:
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int rim = Rim(x, y);
                        if (rim < 2 && H(x, y, 5233) < (rim == 0 ? 0.65f : 0.25f)) continue;
                        float r = H(x, y, 5234);
                        c.Set(x, y, r < 0.16f ? Hex(0xF0E8D8) : r < 0.42f ? Hex(0xD2C8B4) : r < 0.72f ? Hex(0xB8AC98) : r < 0.9f ? Hex(0x968C7C) : Hex(0x746A60));
                    }
                break;
            case FloorLook.Steps:
                foreach (var (x, y, rx, ry) in new[] { (4.4f, 4.2f, 3.6f, 3f), (11.6f, 8f, 3.4f, 2.8f), (5f, 12.2f, 3.8f, 2.9f) })
                {
                    c.Ellipse(x + 0.4f, y + 0.9f, rx + 0.4f, ry + 0.3f, Hex(0x3C4A34));
                    c.Ball(x, y, rx, ry, StoneHi, StoneLight, Stone);
                }
                break;
            case FloorLook.Parquet:
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        // Herringbone: blocks four wide and eight long, alternately leaning each way.
                        int a = (x + y) & 15, b = (x - y + 32) & 15, strip = x / 8;
                        int across = strip == 0 ? a : b, along = across % 4, block = across / 4;
                        var col = along == 3 ? Hex(0x5A3218) : block % 2 == 0 ? Hex(0xB07840) : Hex(0x966030);
                        if (along == 0) col = Lit(col, 1.18f);
                        else if (along < 3 && H(x, y, 5235) < 0.1f) col = Lit(col, 0.88f);
                        if (x % 8 == 0) col = Hex(0x5A3218);
                        c.Set(x, y, col);
                    }
                break;
            case FloorLook.Marble:
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        bool white = (x / 8 + y / 8) % 2 == 0;
                        var col = white ? Hex(0xF2F0EC) : Hex(0x3A3844);
                        if ((x * 2 + y * 3 + (white ? 0 : 7)) % 21 == 0) col = white ? Hex(0xCCCCD6) : Hex(0x5E5C6C);
                        if (x % 8 == 0 || y % 8 == 0) col = Lit(col, white ? 1.3f : 1.12f);
                        if (x % 8 == 7 || y % 8 == 7) col = Lit(col, 0.86f);
                        c.Set(x, y, col);
                    }
                break;
            case FloorLook.Mosaic:
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int tx = x / 2, ty = y / 2;
                        float d = MathF.Abs(tx - 3.5f) + MathF.Abs(ty - 3.5f);
                        var col = d < 1.5f ? GoldM : d < 2.5f ? Hex(0xF0ECE0) : d < 4.5f ? Hex(0x2F6FB0) : d < 5.5f ? Hex(0x7CC0DC) : Hex(0xF0ECE0);
                        float r = H(tx, ty, 5236);
                        col = r < 0.25f ? Lit(col, 0.88f) : r > 0.8f ? Lit(col, 1.2f) : col;
                        c.Set(x, y, x % 2 == 1 && y % 2 == 1 ? Lit(col, 0.72f) : col);
                    }
                break;
            default:
                // Petals: more of them in the middle of the path.
                for (int i = 0; i < 40; i++)
                {
                    int x = (int)(H(i, 1, 5237) * 16), y = (int)(H(i, 2, 5237) * 16);
                    if (Rim(x, y) < 2 && i % 3 != 0) continue;
                    var col = (i % 5) switch { 0 => Hex(0xFFE4EE), 1 => Hex(0xF7A8C8), 2 => Hex(0xF0789E), 3 => Hex(0xFFD0A8), _ => Hex(0xFBC4DA) };
                    c.Set(x, y, col);
                    if (i % 2 == 0) c.Set(Math.Min(15, x + 1), y, Lit(col, 0.88f));
                }
                break;
        }
        if (look is FloorLook.Steps or FloorLook.Petals or FloorLook.Gravel) return c;
        var kerb = look switch { FloorLook.Flags => Hex(0x5A5650), FloorLook.Parquet => Hex(0x3E2412), FloorLook.Marble => Hex(0x4E4C5A), _ => Hex(0x1E3A66) };
        if (!n) { c.HLine(0, 15, 0, kerb); c.HLine(0, 15, 1, Lit(kerb, 1.35f)); }
        if (!s) c.HLine(0, 15, 15, kerb);
        if (!w) c.VLine(0, 0, 15, kerb);
        if (!e) c.VLine(15, 0, 15, kerb);
        return c;
    }

    // ───────────────────────── For the garden ─────────────────────────

    static readonly Color[] Bunch = { Hex(0xE0533D), Hex(0xF2C14E), Hex(0xF08AC0), Hex(0x8A7AE0), Hex(0xFFFFFF), Hex(0xF0904A) };

    static Canvas MakeGnome()
    {
        var c = new Canvas(14, 21);
        c.Poly(Hex(0xD23A36), new Vector2(3, 8), new Vector2(8, -1), new Vector2(11.5f, 8));
        c.Line(5, 6, 7, 1, Hex(0xF27A62)); c.VLine(10, 5, 7, Hex(0x96242A)); c.HLine(3, 11, 7, Hex(0x96242A));
        c.Rect(4, 8, 7, 4, Hex(0xF2C39A)); c.Set(5, 9, Outline); c.Set(9, 9, Outline); c.Rect(7, 9, 2, 2, Hex(0xE08A72));
        c.Rect(2, 13, 11, 5, Hex(0x3F76B4)); c.VLine(2, 13, 17, Hex(0x6AA0D8)); c.VLine(12, 13, 17, Hex(0x2A5080)); c.HLine(2, 12, 17, Hex(0x5E3A20)); c.Set(7, 17, GoldM);
        c.Ball(7.5f, 13, 4, 3.4f, Color.White, Hex(0xEDEDE8), Hex(0xC2C4C8)); c.Set(7, 16, Hex(0xEDEDE8));
        c.Rect(2, 18, 4, 3, Hex(0x5E3A20)); c.Rect(9, 18, 4, 3, Hex(0x5E3A20)); c.HLine(2, 5, 18, Hex(0x8A5A33)); c.HLine(9, 12, 18, Hex(0x8A5A33));
        return c;
    }

    static Canvas MakeBirdhouse(bool home)
    {
        var c = new Canvas(16, 32);
        c.Rect(7, 15, 2, 17, Wood); c.VLine(7, 15, 31, WoodLight);
        c.Rect(3, 6, 10, 10, Hex(0x8AC0D8)); c.VLine(3, 6, 15, Hex(0xB4E0EE)); c.VLine(12, 6, 15, Hex(0x5A8EAC)); c.HLine(3, 12, 15, Hex(0x5A8EAC));
        c.Poly(Hex(0xC9543E), new Vector2(0, 8), new Vector2(8, -0.5f), new Vector2(16, 8)); c.Line(1, 6, 7, 1, Hex(0xEE8A66)); c.HLine(1, 14, 7, Hex(0x8A3428));
        c.Ellipse(8, 11, 2.6f, 2.6f, Hex(0x2A1A18));
        if (home) { c.Ball(8, 11, 2.2f, 2, Hex(0xF2C96A), Hex(0xD89A3C), Hex(0x9A6424)); c.Set(7, 10, Outline); c.Set(9, 10, Outline); c.Set(8, 11, Hex(0xE8642A)); }
        c.HLine(7, 9, 14, WoodDark);
        return c;
    }

    static Canvas MakeBirdBath(int f)
    {
        var c = new Canvas(20, 24);
        c.Rect(8, 13, 4, 8, Stone); c.VLine(8, 13, 20, StoneHi); c.VLine(11, 13, 20, StoneDark);
        c.Rect(5, 21, 10, 3, Stone); c.HLine(5, 14, 21, StoneHi); c.HLine(5, 14, 23, StoneDark);
        c.Ball(10, 10, 9.4f, 4, StoneHi, StoneLight, Stone); c.Ellipse(10, 8.6f, 7.6f, 2.3f, Hex(0x3F86BC)); c.HLine(5, 9, 8, Hex(0x9ADCF2));
        // The sparrow: having a look, splashing, and shaking it all off.
        int by = f == 1 ? 6 : 5;
        c.Ball(13, by, 2.6f, 2.2f, Hex(0xC89A6A), Hex(0x94683E), Hex(0x5E4028)); c.Ball(f == 2 ? 10.4f : 11, by - 2, 1.7f, 1.6f, Hex(0xD8B084), Hex(0xA4784A), Hex(0x6E4A2C));
        c.Set(f == 2 ? 8 : 9, by - 2, Hex(0xF2C14E)); c.Set(11, by - 2, Outline); c.Line(15, by - 1, 17, by - 2, Hex(0x5E4028));
        if (f == 1) foreach (var (x, y) in new[] { (7, 3), (9, 1), (16, 2), (18, 5), (5, 5) }) c.Set(x, y, Hex(0xBFE8FA));
        return c;
    }

    static Canvas MakeFlowerArch(int s)
    {
        var c = new Canvas(34, 44);
        foreach (int x in new[] { 1, 29 }) { c.Rect(x, 11, 4, 33, Hex(0xE8E0CE)); c.VLine(x, 11, 43, Lime); c.VLine(x + 3, 11, 43, Hex(0xA49C88)); for (int y = 15; y < 42; y += 5) c.Line(x, y + 3, x + 3, y, Hex(0xB8AE98)); }
        for (int x = 1; x < 33; x++)
        {
            float u = (x + 0.5f - 17) / 16f, y = 11 - 9 * MathF.Sqrt(Math.Max(0, 1 - u * u));
            for (int i = 0; i < 4; i++) c.Set(x, (int)y + i, i == 0 ? Lime : i == 3 ? Hex(0xA49C88) : Hex(0xE8E0CE));
        }
        var (l, m, d) = s switch { 0 => (Hex(0xA8DC74), Hex(0x5CAE4C), Hex(0x347C3E)), 1 => (Hex(0x84C658), Hex(0x3F9444), Hex(0x22603A)), 2 => (Hex(0xE8B04E), Hex(0xB8783A), Hex(0x7E4A2A)), _ => (Hex(0xB09678), Hex(0x7E6248), Hex(0x553E2E)) };
        for (int i = 0; i < 46; i++)
        {
            float t = i / 45f, x, y;
            if (t < 0.28f) (x, y) = (3, 40 - t / 0.28f * 28);
            else if (t > 0.72f) (x, y) = (31, 12 + (t - 0.72f) / 0.28f * 28);
            else { float a = MathF.PI * (1 - (t - 0.28f) / 0.44f); (x, y) = (17 + MathF.Cos(a) * 14.5f, 12 - MathF.Sin(a) * 8.5f); }
            x += (H(i, 1, 5241) - 0.5f) * 4; y += (H(i, 2, 5241) - 0.5f) * 3;
            if (s == 3) { if (i % 2 == 0) c.Ball(x, y, 1.2f, 1, l, m, d); continue; }
            c.Ball(x, y, 2.3f, 1.9f, l, m, d);
        }
        if (s < 3)
            for (int i = 0; i < (s == 2 ? 9 : 19); i++)
            {
                float t = (i + 0.5f) / (s == 2 ? 9 : 19), x, y;
                if (t < 0.28f) (x, y) = (3, 38 - t / 0.28f * 26);
                else if (t > 0.72f) (x, y) = (30, 12 + (t - 0.72f) / 0.28f * 26);
                else { float a = MathF.PI * (1 - (t - 0.28f) / 0.44f); (x, y) = (16.5f + MathF.Cos(a) * 14, 11 - MathF.Sin(a) * 8.5f); }
                var col = s == 1 ? (i % 3 == 0 ? Hex(0xFFF0F0) : Hex(0xE64A6A)) : s == 2 ? Hex(0xD24A3A) : i % 3 == 0 ? Hex(0xFFE9A8) : Hex(0xF792B8);
                int px = (int)(x + (H(i, 3, 5242) - 0.5f) * 3), py = (int)(y + (H(i, 4, 5242) - 0.5f) * 2);
                c.Rect(px, py, 2, 2, col); c.Set(px, py, Lit(col, 1.35f)); c.Set(px + 1, py + 1, Lit(col, 0.8f));
            }
        else SnowCap(c, 0, 0.2f, 5243);
        return c;
    }

    static Canvas MakePinwheel(int f)
    {
        var c = new Canvas(16, 26);
        c.VLine(8, 8, 25, Hex(0xE8E0CE)); c.VLine(9, 8, 25, Hex(0xA49C88));
        for (int k = 0; k < 4; k++)
        {
            float a = f * MathHelper.PiOver2 / 4 + k * MathHelper.PiOver2;
            var col = Bunch[k is 0 ? 0 : k is 1 ? 1 : k is 2 ? 3 : 2];
            Vector2 mid = new(8.5f, 7.5f), tip = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 7.5f, side = mid + new Vector2(MathF.Cos(a + 0.75f), MathF.Sin(a + 0.75f)) * 5.6f;
            c.Poly(col, mid, tip, side);
            c.Line((int)mid.X, (int)mid.Y, (int)tip.X, (int)tip.Y, Lit(col, 1.35f));
        }
        c.Rect(8, 7, 2, 2, GoldM);
        return c;
    }

    static Canvas MakeSundial()
    {
        var c = new Canvas(18, 19);
        c.Rect(6, 8, 6, 8, StoneLight); c.VLine(6, 8, 15, StoneHi); c.VLine(11, 8, 15, StoneDark); c.VLine(8, 9, 14, Stone);
        c.Rect(4, 16, 10, 3, Stone); c.HLine(4, 13, 16, StoneHi); c.HLine(4, 13, 18, StoneDark);
        c.Ball(9, 7, 8.4f, 3.6f, StoneHi, StoneLight, Stone); c.Ellipse(9, 6.2f, 6.6f, 2.5f, Hex(0xE6D8B4));
        foreach (var (x, y) in new[] { (3, 6), (5, 4), (9, 4), (13, 4), (14, 6), (12, 8), (6, 8) }) c.Set(x, y, Hex(0x8A6A3A));
        c.Poly(CopperM, new Vector2(8, 7), new Vector2(12.5f, 0), new Vector2(12.5f, 6.5f)); c.Line(8, 6, 12, 1, CopperL);
        for (int x = 4; x < 9; x++) c.Set(x, 7, Hex(0xA48E64));
        return c;
    }

    static Canvas MakeHayBale()
    {
        var c = new Canvas(20, 15);
        for (int y = 0; y < 15; y++)
            for (int x = 0; x < 20; x++)
            {
                float r = H(x / 2, y, 5251);
                c.Set(x, y, y < 5 ? (r < 0.4f ? Hex(0xFBE28C) : Hex(0xECC868)) : r < 0.2f ? Hex(0xA47C30) : r < 0.6f ? Hex(0xD0A448) : Hex(0xDFB858));
            }
        c.HLine(0, 19, 5, Hex(0xA47C30));
        foreach (int x in new[] { 5, 14 }) { c.VLine(x, 0, 14, Hex(0xB5452F)); c.Set(x, 5, Hex(0x7A2A22)); }
        c.Set(0, 0, Color.Transparent); c.Set(19, 0, Color.Transparent); c.Line(1, 3, -1, 1, Hex(0xECC868)); c.Line(18, 12, 20, 13, Hex(0xD0A448));
        return c;
    }

    static Canvas MakeLogPile(bool snow)
    {
        var c = new Canvas(24, 17);
        foreach (var (x, y) in new[] { (4, 13), (12, 13), (20, 13), (8, 7), (16, 7), (12, 2) })
        {
            c.Ball(x, y, 4, 3.8f, TrunkLight, Trunk, TrunkDark);
            c.Ellipse(x, y, 3, 2.8f, Hex(0xE6C08A)); c.Ellipse(x, y, 1.7f, 1.6f, Hex(0xC89A60)); c.Ellipse(x, y, 0.8f, 0.8f, Hex(0xE6C08A));
        }
        c.Line(15, 1, 22, 6, MetalLight, 2); c.Line(20, 4, 23, 0, Wood);
        if (snow) { c.Outline(Outline); SnowCap(c, 0, 0.5f, 5252); }
        return c;
    }

    static Canvas MakeFlowerBarrow(int s)
    {
        var c = new Canvas(28, 19);
        c.Line(18, 9, 27, 7, Wood, 2); c.Line(18, 14, 21, 18, WoodDark, 2);
        c.Poly(Hex(0x4E8A9A), new Vector2(3, 7), new Vector2(21, 7), new Vector2(18, 14), new Vector2(7, 14)); c.HLine(3, 20, 7, Hex(0x8AC4CE)); c.HLine(7, 17, 13, Hex(0x2F5E6C));
        c.Ball(5, 15, 3.6f, 3.6f, Metal, MetalDark, Hex(0x24262E)); c.Ellipse(5, 15, 1.6f, 1.6f, WoodLight);
        if (s == 3)
        {
            c.Ball(12, 5, 8, 3.2f, Snow, Snow, SnowShade); c.Line(9, 3, 7, -1, Hex(0x2F6A44), 2); c.Line(13, 2, 13, -2, Hex(0x3F8452), 2); c.Rect(15, 1, 2, 2, Hex(0xD23A36)); c.Set(10, 1, Hex(0xD23A36));
            return c;
        }
        for (int i = 0; i < 9; i++) c.Ball(4.5f + i * 1.9f, 5 - H(i, 1, 5253) * 2, 2.2f, 2, Hex(0x9AD468), Hex(0x4FA04A), Hex(0x2E7040));
        for (int i = 0; i < 8; i++)
        {
            int x = 3 + i * 2 + (int)(H(i, 2, 5253) * 2), y = 1 + (int)(H(i, 3, 5253) * 4);
            var col = s == 2 ? new[] { Hex(0xE0733A), Hex(0xF2C14E), Hex(0xB5452F) }[i % 3] : Bunch[(i + s) % Bunch.Length];
            c.Rect(x, y, 2, 2, col); c.Set(x, y, Lit(col, 1.35f));
        }
        return c;
    }

    static Canvas MakeClippedBox(bool snow)
    {
        var c = new Canvas(18, 30);
        c.Rect(4, 24, 10, 6, Hex(0xC4714A)); c.HLine(3, 14, 23, Hex(0xE09468)); c.VLine(13, 24, 29, Hex(0x8A4630));
        void Bush(float x, float y, float rx, float ry) => c.Ball(x, y, rx, ry, HedgeHi, Hedge, HedgeMid);
        Bush(9, 18, 6, 6); Bush(9, 9.5f, 4.4f, 4.2f); Bush(6, 3, 1.9f, 4.2f); Bush(12, 3, 1.9f, 4.2f); Bush(4, 16, 2, 3); Bush(14, 16, 2, 3);
        for (int i = 0; i < 40; i++) c.Tint(3 + (int)(H(i, 1, 5254) * 13), (int)(H(i, 2, 5254) * 24), H(i, 3, 5254) < 0.5f ? HedgeLight : HedgeMid);
        c.Set(7, 9, HedgeDark); c.Set(11, 9, HedgeDark); c.Set(9, 11, Hex(0xF08AB0));
        if (snow) { c.Outline(Outline); SnowCap(c, 0, 0.5f, 5255); }
        return c;
    }

    static Canvas MakeJack(int f)
    {
        var c = new Canvas(18, 16);
        foreach (var (x, rx) in new[] { (4.5f, 4f), (13.5f, 4f), (9f, 5f) }) c.Ball(x, 9.5f, rx, 6, Hex(0xFFB45A), Hex(0xE8782A), Hex(0xA84A1C));
        c.VLine(6, 5, 14, Hex(0xC45E22)); c.VLine(12, 5, 14, Hex(0xC45E22));
        c.Rect(8, 1, 3, 3, Hex(0x5C8F3E)); c.Set(11, 0, Hex(0x7DB35A));
        var glow = f == 0 ? Hex(0xFFE27A) : Hex(0xFFF2B0);
        c.Poly(glow, new Vector2(4, 9), new Vector2(6, 6), new Vector2(8, 9)); c.Poly(glow, new Vector2(10, 9), new Vector2(12, 6), new Vector2(14, 9));
        c.HLine(4, 13, 11, glow); c.HLine(5, 12, 12, glow); c.HLine(7, 10, 13, glow); c.Set(6, 11, Hex(0xE8782A)); c.Set(10, 11, Hex(0xE8782A)); c.Set(8, 13, Hex(0xE8782A));
        return c;
    }

    static Canvas MakeParasolTable()
    {
        var c = new Canvas(36, 40);
        c.VLine(17, 8, 38, Hex(0xE8E0CE)); c.VLine(18, 8, 38, Hex(0xA49C88));
        for (int y = 0; y < 14; y++)
            for (int x = 0; x < 36; x++)
            {
                float u = (x + 0.5f - 18) / 18f, top = 12 - 11.5f * MathF.Sqrt(Math.Max(0, 1 - u * u)), hem = 11.5f + MathF.Abs(MathF.Sin(x * 0.52f)) * 2;
                if (y < top || y > hem) continue;
                // Stripes that run together at the top.
                float lean = u / Math.Max(0.12f, MathF.Sqrt(Math.Clamp((y + 1.5f) / 13f, 0, 1)));
                bool red = ((int)MathF.Floor(lean * 3.5f + 20)) % 2 == 0;
                var col = red ? Hex(0xE0574A) : Hex(0xFFF6E6);
                c.Set(x, y, Lit(col, u < -0.45f ? 1.1f : u > 0.45f ? 0.8f : u > 0.1f ? 0.92f : 1));
            }
        c.Rect(17, 0, 2, 1, GoldM);
        c.Ball(18, 26, 11, 3.6f, Hex(0xF6EEDC), Hex(0xE2D6BC), Hex(0xB0A284)); c.HLine(9, 26, 29, Hex(0x8C7E62));
        c.Line(11, 29, 9, 39, Hex(0xB0A284), 2); c.Line(25, 29, 27, 39, Hex(0x8C7E62), 2);
        foreach (var (x, col) in new[] { (12, 0xF2A83Au), (22, 0x8ACB5Au) }) { c.Rect(x, 20, 3, 6, Hex(col)); c.VLine(x, 20, 25, Lit(Hex(col), 1.45f)); c.HLine(x, x + 2, 19, Hex(0xE4F8F6)); c.Line(x + 2, 19, x + 3, 16, Hex(0xE0574A)); }
        return c;
    }

    static Canvas MakeMailbox()
    {
        var c = new Canvas(16, 24);
        c.Rect(7, 11, 3, 13, Wood); c.VLine(7, 11, 23, WoodHi); c.VLine(9, 11, 23, WoodDark);
        for (int y = 2; y < 12; y++) for (int x = 1; x < 15; x++) if (y > 3 || x is > 2 and < 13) c.Set(x, y, y < 4 ? Hex(0x7CB4E0) : y > 9 ? Hex(0x2C5A8A) : Hex(0x4884BC));
        c.Rect(1, 5, 5, 6, Hex(0x3A6EA4)); c.Rect(2, 6, 3, 1, Hex(0x1E3A5E));
        c.Rect(2, 7, 5, 3, Hex(0xF8F2E2)); c.Set(3, 8, Hex(0xB5452F));
        c.Rect(12, -1 + 1, 1, 7, MetalLight); c.Rect(12, 0, 4, 3, Hex(0xE0403A)); c.HLine(12, 15, 0, Hex(0xFF8A7A));
        return c;
    }

    static Canvas MakePaperLanterns(int f)
    {
        var c = new Canvas(26, 38);
        c.Rect(12, 4, 2, 34, Wood); c.VLine(12, 4, 37, WoodHi); c.HLine(2, 23, 5, WoodLight); c.HLine(2, 23, 6, WoodDark); c.Rect(10, 36, 6, 2, WoodDark); c.Ball(13, 3, 1.6f, 1.6f, GoldL, GoldM, GoldD);
        foreach (var (x, y, col, k) in new[] { (4, 13, 0xE8483Cu, 1), (13, 18, 0xF2B43Cu, -1), (22, 12, 0x4A8AD8u, 1) })
        {
            int sway = f == 1 ? k : f == 2 ? -k : 0;
            c.VLine(x, 7, y - 5, MetalDark);
            var mid = Hex(col);
            c.Ball(x + sway + 0.5f, y, 3.9f, 4.4f, Color.Lerp(mid, Hex(0xFFF6D0), 0.75f), Color.Lerp(mid, Hex(0xFFE08A), 0.3f), mid, 0.2f, -0.45f);
            c.HLine(x + sway - 1, x + sway + 1, y - 5, WoodDark); c.HLine(x + sway - 1, x + sway + 1, y + 4, WoodDark); c.VLine(x + sway, y + 5, y + 7, GoldM);
            for (int i = -2; i <= 2; i += 2) for (int px = -3; px <= 3; px++) Shade(c, x + sway + px, y + i, 0.9f);
        }
        return c;
    }

    static Canvas MakeWindChimes(int swing)
    {
        var c = new Canvas(18, 32);
        c.Rect(2, 2, 2, 30, Wood); c.VLine(2, 2, 31, WoodHi); c.HLine(2, 14, 2, WoodLight); c.HLine(2, 14, 3, WoodDark); c.Line(3, 8, 8, 4, Wood);
        c.VLine(12, 4, 6, MetalDark); c.Ellipse(12.5f, 8, 4.4f, 1.6f, WoodLight); c.HLine(9, 15, 9, WoodDark);
        for (int i = 0; i < 4; i++) { int x = 9 + i * 2, len = new[] { 9, 12, 10, 7 }[i]; c.Line(x, 10, x + swing * (i % 2 == 0 ? 1 : 0), 10 + len, i % 2 == 0 ? GoldL : GoldM); }
        c.VLine(12 + swing, 10, 20, MetalDark); c.Ball(12.5f + swing, 25, 1.6f, 1.6f, Hex(0xF27A62), Hex(0xC23E3A), Hex(0x7E2428));
        return c;
    }

    // ───────────────────────── For the parlour ─────────────────────────

    static Canvas MakeArmchair()
    {
        var c = new Canvas(22, 23);
        Color l = Hex(0xE07A66), m = Hex(0xB5453A), d = Hex(0x7A2A2A);
        c.Ball(11, 6, 8.5f, 6.5f, l, m, d); c.Rect(3, 6, 16, 9, m); c.VLine(3, 6, 14, l); c.VLine(18, 6, 14, d);
        foreach (var (x, y) in new[] { (7, 5), (11, 4), (15, 5), (9, 9), (13, 9) }) c.Set(x, y, d);
        c.Rect(4, 13, 14, 5, l); c.HLine(4, 17, 13, Hex(0xF4A48C)); c.HLine(4, 17, 17, m);
        foreach (int x in new[] { 0, 17 }) { c.Rect(x, 10, 5, 10, m); c.Ball(x + 2.5f, 10.5f, 2.7f, 2.2f, Hex(0xF4A48C), l, m); c.VLine(x + 4, 12, 19, d); }
        c.Rect(4, 18, 14, 3, d); c.Rect(1, 20, 3, 3, WoodDark); c.Rect(18, 20, 3, 3, WoodDark);
        return c;
    }

    static Canvas MakeGlobe(int f)
    {
        var c = new Canvas(18, 24);
        c.Rect(8, 17, 2, 4, Wood); c.Rect(4, 21, 10, 3, Wood); c.HLine(4, 13, 21, WoodHi); c.HLine(4, 13, 23, WoodDark);
        for (int a = 0; a < 40; a++) { float t = -0.6f + a / 39f * 3.6f; c.Set((int)(9 + MathF.Cos(t) * 8.4f), (int)(9 + MathF.Sin(t) * 8.4f), GoldM); }
        for (int y = 2; y < 17; y++)
            for (int x = 1; x < 17; x++)
            {
                float dx = (x + 0.5f - 9) / 7, dy = (y + 0.5f - 9) / 7, r = dx * dx + dy * dy;
                if (r > 1) continue;
                float land = Noise.Smooth((dx / MathF.Sqrt(Math.Max(0.05f, 1 - dy * dy)) + f * 0.5f) * 2.2f, dy * 2.6f, 5261);
                var col = land > 0.52f ? Hex(0x7CB85A) : Hex(0x4A9ACC);
                c.Set(x, y, Lit(col, dx + dy < -0.6f ? 1.35f : dx + dy > 0.7f ? 0.72f : 1));
            }
        return c;
    }

    static Canvas MakeGrandfather(int swing)
    {
        var c = new Canvas(16, 37);
        Color l = Hex(0x9A5E36), m = Hex(0x74401F), d = Hex(0x4A2614);
        c.Rect(3, 13, 10, 18, m); c.VLine(3, 13, 30, l); c.VLine(12, 13, 30, d);
        c.Rect(1, 30, 14, 7, m); c.HLine(1, 14, 30, l); c.HLine(1, 14, 36, d); c.Rect(4, 32, 8, 3, d);
        c.Rect(1, 3, 14, 11, m); c.VLine(1, 3, 13, l); c.VLine(14, 3, 13, d); c.HLine(1, 14, 13, d); c.HLine(0, 15, 3, l); c.Poly(m, new Vector2(1, 3), new Vector2(8, -1), new Vector2(15, 3)); c.Set(7, 0, GoldM); c.Set(8, 0, GoldM);
        c.Ellipse(8, 8.5f, 4.6f, 4.4f, GoldM); c.Ellipse(8, 8.5f, 3.7f, 3.5f, Hex(0xFAF4E2)); c.Line(8, 8, 8, 6, Outline); c.Line(8, 8, 10, 9, Outline);
        c.Rect(5, 16, 6, 13, Hex(0x2A1810)); c.Line(8, 16, 8 + swing, 24, GoldD); c.Ball(8 + swing + 0.5f, 25.5f, 1.8f, 1.8f, GoldL, GoldM, GoldD);
        return c;
    }

    static Canvas MakePiano()
    {
        var c = new Canvas(30, 28);
        Color l = Hex(0x8A5236), m = Hex(0x5E3222), d = Hex(0x3A1E16);
        c.Rect(1, 3, 28, 12, m); c.HLine(0, 29, 2, l); c.HLine(0, 29, 3, Lit(l, 1.2f)); c.VLine(1, 4, 14, l); c.VLine(28, 4, 14, d);
        c.Rect(4, 6, 9, 6, d); c.Rect(17, 6, 9, 6, d); c.Rect(12, 5, 6, 7, Hex(0xFBF4E0)); c.HLine(13, 16, 7, Hex(0x5A5A66)); c.HLine(13, 16, 9, Hex(0x5A5A66)); c.Set(14, 6, Outline); c.Set(16, 8, Outline);
        c.Rect(0, 15, 30, 3, Hex(0xFBF6EA)); for (int x = 1; x < 30; x += 2) c.VLine(x, 15, 17, x % 4 == 1 ? Hex(0xD8D0C0) : Hex(0xFBF6EA)); for (int x = 2; x < 29; x += 3) if (x % 9 != 8) c.Rect(x, 15, 1, 2, Outline);
        c.Rect(0, 18, 30, 2, m); c.HLine(0, 29, 18, l); c.Rect(2, 20, 26, 6, d); c.Rect(1, 20, 2, 8, m); c.Rect(27, 20, 2, 8, m); c.Rect(13, 24, 1, 3, GoldM); c.Rect(16, 24, 1, 3, GoldM);
        c.Rect(3, 0, 1, 2, Hex(0xF8F0DC)); c.Set(3, -1 + 1, FlameM); c.Rect(25, 0, 3, 2, Hex(0xE0733A));
        return c;
    }

    static Canvas MakeTeddy()
    {
        var c = new Canvas(16, 16);
        Color l = Hex(0xE0AE72), m = Hex(0xB98048), d = Hex(0x80522C);
        c.Ball(4, 2.5f, 2, 2, l, m, d); c.Ball(12, 2.5f, 2, 2, l, m, d); c.Ball(8, 11, 4.6f, 4.4f, l, m, d); c.Ball(8, 5, 4.6f, 4, l, m, d);
        c.Ball(3.4f, 10, 1.7f, 2.4f, l, m, d); c.Ball(12.6f, 10, 1.7f, 2.4f, l, m, d); c.Ball(4.4f, 14, 2.3f, 1.8f, l, m, d); c.Ball(11.6f, 14, 2.3f, 1.8f, l, m, d);
        c.Ellipse(8, 6.4f, 1.9f, 1.4f, Hex(0xF4DCB4)); c.Set(6, 4, Outline); c.Set(10, 4, Outline); c.Set(8, 6, Outline); c.Ellipse(8, 11.5f, 2.2f, 2.2f, Hex(0xF4DCB4));
        c.Rect(6, 8, 2, 2, Hex(0xD23A36)); c.Rect(9, 8, 2, 2, Hex(0xD23A36)); c.Set(8, 8, Hex(0x96242A));
        return c;
    }

    static Canvas MakeStove(int f)
    {
        var c = new Canvas(20, 34);
        c.Rect(12, 0, 4, 14, MetalDark); c.VLine(12, 0, 13, Metal); c.Rect(11, 5, 6, 2, Metal);
        c.Rect(1, 14, 18, 16, Hex(0x3C404C)); c.HLine(0, 19, 13, MetalLight); c.HLine(0, 19, 14, Metal); c.VLine(1, 15, 29, Metal); c.VLine(18, 15, 29, Hex(0x24262E));
        c.Rect(4, 18, 12, 8, MetalDark); c.Rect(5, 19, 10, 6, Hex(0x2A1210));
        for (int x = 5; x < 15; x++) { int h = 2 + (int)(H(x, f, 5262) * 4); c.VLine(x, 25 - h, 24, h > 3 ? FlameM : FlameD); if (h > 4) c.Set(x, 24, FlameL); }
        c.VLine(8, 19, 24, MetalDark); c.VLine(11, 19, 24, MetalDark);
        c.Rect(2, 30, 3, 4, MetalDark); c.Rect(15, 30, 3, 4, MetalDark); c.HLine(6, 13, 16, GoldM);
        // A pot of something on top.
        c.Rect(2, 8, 8, 5, Hex(0xC8573E)); c.HLine(2, 9, 8, Hex(0xF08A66)); c.VLine(9, 9, 12, Hex(0x8A3428)); c.HLine(1, 10, 7, Hex(0x8A3428)); c.Set(5, 6, GoldM); c.Set(6, 6, GoldM);
        return c;
    }

    static Canvas MakeVase(int s)
    {
        var c = new Canvas(14, 20);
        Color[] cols = s switch { 0 => new[] { Hex(0xF792B8), Hex(0xFFE27A), Hex(0xFFFFFF) }, 1 => new[] { Hex(0xE64A5A), Hex(0xF2C14E), Hex(0x6A8AE8) }, 2 => new[] { Hex(0xE0733A), Hex(0xD8A24A), Hex(0xA83A3A) }, _ => new[] { Hex(0xD23A36), Hex(0xFFFFFF), Hex(0xB8D8F0) } };
        var leaf = s == 2 ? Hex(0xA48A3C) : s == 3 ? Hex(0x2F6A44) : Hex(0x4FA04A);
        foreach (var (x, y) in new[] { (3, 5), (7, 2), (11, 5), (5, 8), (9, 8) }) c.Line(7, 12, x, y, leaf);
        int i = 0;
        foreach (var (x, y) in new[] { (3, 4), (7, 2), (11, 4), (5, 7), (9, 7) }) { var col = cols[i++ % 3]; c.Ball(x + 0.5f, y + 0.5f, 2.1f, 2, Lit(col, 1.3f), col, Lit(col, 0.75f)); c.Set(x, y, s == 0 && i == 3 ? Hex(0xF2C14E) : Lit(col, 1.5f)); }
        c.Ball(7, 15.5f, 4, 4, Hex(0xE8F4FF), Hex(0x6A9ED8), Hex(0x3A6AA8)); c.Rect(5, 11, 5, 2, Hex(0x9AC4EE)); c.HLine(4, 10, 15, Color.White); c.Set(7, 17, Color.White);
        return c;
    }

    static Canvas MakeRoundRug()
    {
        var c = new Canvas(34, 24);
        Color[] rings = { Hex(0x2C4E7E), Hex(0x4A7AB4), Hex(0xF2EADA), Hex(0x4A7AB4), Hex(0x8AB4DC), Hex(0xF2EADA), Hex(0x2C4E7E) };
        for (int y = 0; y < 24; y++)
            for (int x = 0; x < 34; x++)
            {
                float dx = (x + 0.5f - 17) / 16.5f, dy = (y + 0.5f - 12) / 11.5f, r = MathF.Sqrt(dx * dx + dy * dy);
                if (r >= 1) continue;
                int ring = (int)((1 - r) * 7);
                bool braid = ((int)(MathF.Atan2(dy, dx) * (3 + 7 * r) * 1.6f + 60) + ring) % 2 == 0;
                c.Set(x, y, braid ? rings[ring] : Lit(rings[ring], 0.88f));
            }
        return c;
    }

    static Canvas MakeTapestry()
    {
        var c = new Canvas(16, 16);
        c.HLine(0, 15, 0, WoodHi); c.HLine(0, 15, 1, WoodDark);
        c.Rect(1, 2, 14, 12, Hex(0x2F5A48)); c.Rect(2, 3, 12, 10, Hex(0x3E7458)); c.HLine(1, 14, 2, GoldM); c.VLine(1, 2, 13, GoldM); c.VLine(14, 2, 13, GoldD); c.HLine(1, 14, 13, GoldD);
        foreach (int x in new[] { 3, 12 }) { c.VLine(x, 4, 12, Hex(0x24483A)); c.Ellipse(x + 0.5f, 5, 1.6f, 2, Hex(0x6CA868)); }
        // The stag.
        c.Rect(6, 8, 5, 2, Hex(0xFBF6EA)); c.VLine(6, 10, 12, Hex(0xE0D8C4)); c.VLine(10, 10, 12, Hex(0xE0D8C4)); c.Rect(5, 6, 2, 2, Hex(0xFBF6EA)); c.Set(4, 4, GoldL); c.Set(5, 5, GoldL); c.Set(6, 4, GoldL); c.Set(7, 5, GoldL);
        for (int x = 1; x < 15; x += 2) c.Set(x, 14, GoldM);
        return c;
    }

    static Canvas MakeMirror()
    {
        var c = new Canvas(14, 15);
        c.Ellipse(7, 7.5f, 6.6f, 7.2f, GoldD); c.Ellipse(6.8f, 7.2f, 6, 6.6f, GoldM); c.Ellipse(7, 7.5f, 4.8f, 5.4f, Hex(0x9CC4DC));
        c.Line(5, 10, 10, 4, Hex(0xE8F8FF), 2); c.Line(4, 7, 7, 3, Hex(0xC8E6F4)); c.Set(7, 0, GoldL); c.Set(6, 1, GoldL); c.Set(7, 14, GoldL);
        return c;
    }

    static Canvas MakeShelf()
    {
        var c = new Canvas(16, 13);
        c.Rect(0, 10, 16, 2, WoodLight); c.HLine(0, 15, 10, WoodHi); c.HLine(0, 15, 11, WoodDark); c.Set(2, 12, WoodDark); c.Set(13, 12, WoodDark);
        c.Rect(1, 5, 3, 5, Hex(0x8A3A5E)); c.HLine(1, 3, 4, Hex(0xF2EADA)); c.Rect(5, 6, 3, 4, Hex(0xE0943A)); c.HLine(5, 7, 5, Hex(0xF2EADA));
        c.Rect(9, 3, 2, 7, Hex(0x3E6EA8)); c.Set(9, 5, GoldM); c.Rect(12, 8, 3, 2, Hex(0xC4714A)); c.Rect(12, 4, 3, 4, Hex(0x4FA04A)); c.VLine(12, 4, 7, Hex(0x8AD07A)); c.Set(13, 3, Hex(0xF08AC0));
        return c;
    }

    static Canvas MakeMountedFish()
    {
        var c = new Canvas(18, 13);
        c.Ellipse(9, 6.5f, 8.8f, 6.2f, WoodDark); c.Ellipse(9, 6.2f, 7.8f, 5.2f, Wood); c.Ellipse(9, 5.8f, 7, 4.4f, WoodLight);
        c.Ball(8.5f, 6, 5.4f, 2.8f, Hex(0xC8E0D8), Hex(0x6AA0A4), Hex(0x3A6470)); c.Poly(Hex(0x4A8088), new Vector2(13, 6), new Vector2(17, 2.5f), new Vector2(17, 9.5f)); c.Poly(Hex(0x4A8088), new Vector2(7, 4), new Vector2(10, 1.5f), new Vector2(11, 4));
        c.Set(5, 5, Outline); c.Line(3, 7, 5, 7, Hex(0x3A6470)); c.Set(8, 7, Hex(0xE8F8F0)); c.Set(10, 6, Hex(0xE8F8F0)); c.HLine(7, 11, 11, GoldM);
        return c;
    }

    // ───────────────────────── Swords, tools and presents ─────────────────────────

    static void BuildFurnishingIcons()
    {
        void Add(string id, Action<Canvas> paint)
        {
            var c = new Canvas(16, 16);
            paint(c);
            KnowSword(id, c);
            c.Outline(Outline);
            Icons[id] = Bake(c, "icon_" + id);
        }

        Add("candy_sword", c =>
        {
            PaintSword(c, Color.White, Hex(0xF4ECEC), Hex(0xC8C0CC), Hex(0x3E8A4A));
            for (int i = 0; i < 5; i++) { int x = 6 + i * 2, y = 9 - i * 2; c.Set(x, y, Hex(0xE23A48)); c.Set(x + 1, y, Hex(0xE23A48)); c.Set(x + 1, y + 1, Hex(0xB02438)); }
            c.Line(2, 8, 7, 13, Hex(0x4FA85A), 2); c.Set(4, 10, Hex(0xE23A48));
        });
        Add("fish_sword", c =>
        {
            PaintSword(c, Hex(0xD8ECF4), Hex(0x7FA8C4), Hex(0x43688A), Hex(0x43688A));
            c.Ball(7, 9, 4, 3.4f, Hex(0xBCDCEC), Hex(0x6A98BC), Hex(0x3A5E84)); c.Poly(Hex(0x4E7CA4), new Vector2(0, 11), new Vector2(5, 11), new Vector2(4, 16)); c.Set(8, 7, Outline); c.Set(8, 6, Color.White); c.Line(5, 5, 7, 7, Hex(0x4E7CA4));
            c.Set(3, 13, Hex(0x43688A));
        });
        Add("rapier_sword", c =>
        {
            c.Line(5, 10, 14, 1, IronL); c.Line(6, 10, 14, 2, IronM);
            c.Ball(4.6f, 11, 2.8f, 2.8f, GoldL, GoldM, GoldD); c.Ellipse(4.8f, 10.8f, 1.2f, 1.2f, Outline); c.Line(2, 14, 4, 12, Hex(0x7A2A3A), 2); c.Set(1, 15, GoldM);
            SwordColours["rapier_sword"] = (IronL, IronL, IronM, Hex(0x7A2A3A));
        });
        Add("thorn_sword", c =>
        {
            PaintSword(c, Hex(0xC4F09A), Hex(0x5CAE4C), Hex(0x2A6A3A), Hex(0x6E4426));
            foreach (var (x, y) in new[] { (6, 6), (9, 3), (10, 9), (13, 6) }) c.Set(x, y, Hex(0x2A6A3A));
            c.Rect(3, 9, 2, 2, Hex(0xE64A6A)); c.Set(3, 9, Hex(0xFFA8B8)); c.Line(2, 8, 2, 7, Hex(0x5CAE4C)); c.Line(7, 13, 8, 14, Hex(0x5CAE4C));
        });
        Add("frost_sword", c =>
        {
            PaintSword(c, Color.White, Hex(0x9ADCF8), Hex(0x3E86C8), Hex(0x2A3A7A));
            foreach (var (x, y) in new[] { (4, 4), (12, 10), (2, 2), (14, 13) }) { c.Set(x, y, Color.White); }
            c.Line(2, 8, 7, 13, Hex(0xBCD4E8), 2); c.Set(4, 10, Hex(0x3E86C8));
        });
        Add("great_sword", c =>
        {
            c.Line(5, 10, 13, 2, IronM, 3); c.Line(5, 8, 12, 1, IronL); c.Line(7, 12, 15, 4, IronD); c.Set(15, 1, IronL); c.Set(14, 1, IronL); c.Line(6, 10, 13, 3, Hex(0x8A98AC));
            c.Line(1, 7, 8, 14, GoldM, 2); c.Line(1, 7, 8, 14, GoldL); c.Line(1, 15, 4, 12, Hex(0x4A2A4A), 2); c.Set(0, 15, GoldM);
            SwordColours["great_sword"] = (IronL, IronM, IronD, Hex(0x4A2A4A));
        });
        Add("ember_sword", c =>
        {
            PaintSword(c, Hex(0xFFF2A8), Hex(0xFF8A3A), Hex(0xB8301E), Hex(0x2A2028));
            c.Set(8, 7, FlameL); c.Set(11, 1, FlameM); c.Set(15, 4, FlameM); c.Set(7, 5, FlameD); c.Set(12, 8, FlameD);
            c.Line(2, 8, 7, 13, Hex(0x4A3A44), 2); c.Set(4, 10, FlameM);
        });
        Add("sun_sword", c =>
        {
            PaintSword(c, Color.White, Hex(0xFFE27A), Hex(0xE89A2E), Hex(0xB5452F));
            c.Ball(4.5f, 10.5f, 2.4f, 2.4f, Color.White, GoldL, GoldM); foreach (var (x, y) in new[] { (1, 10), (2, 7), (5, 7), (8, 11), (8, 13), (5, 14) }) c.Set(x, y, GoldM);
        });
        Add("great_axe", c =>
        {
            c.Line(4, 15, 9, 3, WoodLight); c.Line(5, 15, 10, 3, Wood);
            c.Poly(IronM, new Vector2(9, 2), new Vector2(14, 0), new Vector2(16, 9), new Vector2(10, 7)); c.VLine(15, 1, 8, IronL); c.VLine(14, 1, 8, IronL);
            c.Poly(IronM, new Vector2(9, 3), new Vector2(3, 0), new Vector2(1, 7), new Vector2(8, 7)); c.VLine(2, 1, 6, IronL); c.Rect(8, 2, 3, 5, GoldM); c.Set(8, 2, GoldL); c.Rect(4, 12, 2, 2, Hex(0x7A2A22));
        });
        Add("sledgehammer", c =>
        {
            c.Line(4, 15, 9, 5, WoodLight); c.Line(5, 15, 10, 5, Wood);
            c.Rect(4, 1, 12, 6, IronM); c.HLine(4, 15, 1, IronL); c.VLine(4, 1, 6, IronL); c.HLine(4, 15, 6, IronD); c.VLine(15, 2, 6, IronD); c.Rect(9, 1, 2, 6, IronD); c.Rect(4, 13, 2, 2, Hex(0x2C3F8A));
        });
        Add("harvest_sickle", c =>
        {
            c.Line(2, 15, 6, 11, Hex(0xB5452F), 2); c.Set(2, 14, Hex(0xE07A66));
            for (int i = 0; i < 26; i++) { float a = 2.4f - i / 25f * 3.6f; int x = (int)(8.5f + MathF.Cos(a) * 5.6f), y = (int)(7 - MathF.Sin(a) * -5.4f); c.Set(x, y, IronM); c.Set((int)(8.5f + MathF.Cos(a) * 4.7f), (int)(7 + MathF.Sin(a) * 4.5f), IronL); }
            c.Rect(6, 10, 2, 2, GoldM); c.Line(12, 14, 14, 9, Hex(0xE8C86A)); c.Set(14, 8, Hex(0xFBE28C)); c.Set(15, 9, Hex(0xFBE28C)); c.Set(13, 9, Hex(0xD0A448));
        });
        Add("gold_rod", c =>
        {
            c.Line(2, 14, 13, 1, GoldM); c.Line(3, 14, 13, 2, GoldD); c.Line(6, 9, 12, 2, GoldL);
            c.Rect(2, 12, 3, 3, Hex(0x7A1E34)); c.Set(2, 12, Hex(0xD8607A)); c.Ball(5, 11, 1.8f, 1.8f, GoldL, GoldM, GoldD); c.VLine(14, 2, 9, Hex(0xE8F0F4));
            c.Ball(14, 11, 1.4f, 1.6f, Hex(0xFFC0C8), Hex(0xD9304A), Hex(0x7A1028)); c.Set(4, 4, Color.White); c.Set(8, 12, Color.White);
        });

        Add("chocolate_box", c =>
        {
            c.Rect(1, 6, 14, 8, Hex(0x8A2A3A)); c.HLine(1, 14, 6, Hex(0xC85A66)); c.Rect(2, 7, 12, 5, Hex(0xF8ECD8));
            foreach (var (x, y, k) in new[] { (3, 7, 0), (6, 7, 1), (9, 7, 2), (12, 7, 0), (3, 10, 2), (6, 10, 0), (9, 10, 1), (12, 10, 2) }) { c.Rect(x, y, 2, 2, new[] { Hex(0x5A2E1A), Hex(0x7E4628), Hex(0xF2DFC0) }[k]); c.Set(x, y, new[] { Hex(0x9A6040), Hex(0xB8764A), Color.White }[k]); }
            c.Poly(Hex(0xB83A4C), new Vector2(2, 5), new Vector2(4, 1), new Vector2(15, 1), new Vector2(14, 5)); c.HLine(4, 14, 1, Hex(0xE8808C)); c.Line(9, 1, 8, 5, GoldM, 2);
        });
        Add("wildflower_posy", c =>
        {
            foreach (int x in new[] { 6, 8, 10 }) c.Line(8, 11, x, 15, Hex(0x4FA04A)); c.Rect(6, 10, 5, 2, Hex(0xF2C14E));
            c.Ball(8, 7, 6, 4, Hex(0x9AD468), Hex(0x4FA04A), Hex(0x2E7040));
            int i = 0; foreach (var (x, y) in new[] { (3, 5), (6, 2), (10, 2), (13, 5), (8, 5), (5, 8), (11, 8) }) { var col = Bunch[i++ % Bunch.Length]; c.Ball(x + 0.5f, y + 0.5f, 1.9f, 1.8f, Lit(col, 1.35f), col, Lit(col, 0.78f)); c.Set(x, y, Hex(0xFFF0B0)); }
        });
        Add("scented_candle", c =>
        {
            c.Rect(4, 7, 9, 8, Hex(0xC8E4C0)); c.VLine(4, 7, 14, Hex(0xF0FFE8)); c.VLine(12, 7, 14, Hex(0x86B080)); c.HLine(4, 12, 7, Hex(0xF8FFF0)); c.Rect(6, 10, 5, 3, Hex(0xFBF4E0)); c.Set(8, 11, Hex(0x4FA04A)); c.VLine(8, 5, 6, Outline);
            c.Ball(8.5f, 3, 1.6f, 2.6f, FlameL, FlameM, FlameD);
        });
        Add("tea_tin", c =>
        {
            c.Rect(3, 4, 10, 11, Hex(0x3F7E6A)); c.VLine(3, 4, 14, Hex(0x7CC0A4)); c.VLine(12, 4, 14, Hex(0x28544A)); c.Rect(2, 2, 12, 3, GoldM); c.HLine(2, 13, 2, GoldL); c.HLine(2, 13, 4, GoldD); c.Rect(7, 0, 2, 2, GoldM);
            c.Ellipse(8, 10, 3.4f, 3.2f, Hex(0xF8F0DC)); c.Line(6, 11, 9, 8, Hex(0x4FA04A), 2); c.Set(9, 11, Hex(0xC23E3A));
        });
        Add("wooden_fox", c =>
        {
            c.Ball(7, 11, 4.6f, 3.6f, Hex(0xE8A060), Hex(0xC47838), Hex(0x86481E)); c.Ball(12.6f, 9, 2, 4, Hex(0xE8A060), Hex(0xC47838), Hex(0x86481E)); c.Rect(12, 4, 2, 2, Hex(0xF6E4C4));
            c.Ball(6, 5.5f, 4, 3, Hex(0xE8A060), Hex(0xC47838), Hex(0x86481E)); c.Poly(Hex(0xC47838), new Vector2(2, 4), new Vector2(3, 0), new Vector2(6, 3)); c.Poly(Hex(0xC47838), new Vector2(7, 3), new Vector2(10, 0), new Vector2(10, 5)); c.Set(4, 5, Outline); c.Set(8, 5, Outline); c.Set(6, 7, Outline); c.HLine(4, 8, 8, Hex(0xF6E4C4)); c.HLine(5, 8, 13, Hex(0xF6E4C4));
        });
        Add("warm_socks", c =>
        {
            foreach (var (x, dy) in new[] { (2, 0), (8, 1) })
            {
                for (int y = 1; y < 12; y++) c.HLine(x + 1, x + 5, y + dy, y % 4 < 2 ? Hex(0xE0574A) : Hex(0xF8F0E0));
                c.Rect(x - 1, 10 + dy, 7, 4, Hex(0xE0574A)); c.HLine(x - 1, x + 1, 10 + dy, Hex(0xF08A78)); c.Rect(x - 1, 11 + dy, 2, 3, Hex(0xF8F0E0)); c.VLine(x + 5, 1 + dy, 13 + dy, Hex(0xA83A34)); c.HLine(x + 1, x + 5, 1 + dy, Color.White);
            }
        });
        Add("winter_jar", c =>
        {
            c.Ball(8, 7, 6.4f, 6.2f, Hex(0xEAF8FF), Hex(0xA8D4EE), Hex(0x6AA0CC)); c.Ellipse(8, 10, 5.4f, 2.6f, Snow); c.Poly(Hex(0x3F8452), new Vector2(3.5f, 10), new Vector2(6, 4), new Vector2(8.5f, 10)); c.Rect(9, 7, 4, 3, Hex(0xB5653E)); c.Poly(Snow, new Vector2(8, 7), new Vector2(11, 4), new Vector2(14, 7)); c.Set(10, 8, Hex(0xFFE27A));
            foreach (var (x, y) in new[] { (5, 3), (9, 2), (12, 4), (3, 6), (8, 5) }) c.Set(x, y, Color.White); c.Rect(3, 13, 11, 2, Wood); c.HLine(3, 13, 13, WoodHi);
        });
        Add("silver_comb", c =>
        {
            var (l, m, d) = Stones["silver"]; for (int x = 1; x < 15; x++) { int y = 5 + (int)MathF.Round(MathF.Sin(x * 0.9f) * 1.3f); c.VLine(x, y, 8, m); c.Set(x, y, l); } c.HLine(1, 14, 8, d);
            for (int x = 1; x < 15; x += 2) { c.VLine(x, 9, 14, m); c.Set(x, 14, d); } c.Set(4, 7, Hex(0x3A5FD0)); c.Set(8, 7, Hex(0x3A5FD0)); c.Set(12, 7, Hex(0x3A5FD0)); c.Set(3, 3, Color.White);
        });
        Add("pocket_compass", c =>
        {
            c.Ball(8, 9, 6.4f, 6.2f, GoldL, GoldM, GoldD); c.Ellipse(8, 9, 4.8f, 4.6f, Hex(0xFAF4E2)); c.Ellipse(8.5f, 1.5f, 1.8f, 1.6f, GoldM); c.Set(8, 1, Outline); c.Poly(Hex(0xE0403A), new Vector2(7, 9), new Vector2(10, 5), new Vector2(9.5f, 10)); c.Poly(Hex(0x3E6EA8), new Vector2(7, 8.5f), new Vector2(9.6f, 9.5f), new Vector2(6, 13)); c.Set(8, 9, Outline);
        });
        Add("lucky_horseshoe", c =>
        {
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float dx = (x + 0.5f - 8) / 6.8f, dy = (y + 0.5f - 8) / 7f, r = MathF.Sqrt(dx * dx + dy * dy); if (r is > 0.55f and < 1f && !(dy < -0.35f && MathF.Abs(dx) < 0.42f)) c.Set(x, y, dx + dy < -0.4f ? IronL : dx + dy > 0.6f ? IronD : IronM); }
            foreach (var (x, y) in new[] { (2, 5), (3, 10), (6, 13), (10, 13), (12, 10), (13, 5) }) c.Set(x, y, Outline); c.Set(14, 1, GoldL); c.Set(1, 14, GoldL);
        });
        Add("picnic_basket", c =>
        {
            for (int a = 0; a < 20; a++) { float t = a / 19f * MathF.PI; c.Set((int)(8 + MathF.Cos(t) * 5.5f), (int)(7 - MathF.Sin(t) * 6), Hex(0xB8864A)); }
            for (int y = 8; y < 15; y++) for (int x = 2; x < 14; x++) c.Set(x, y, ((x / 2 + y / 2) & 1) == 0 ? Hex(0xDCAE6A) : Hex(0xA87A40)); c.HLine(1, 14, 7, Hex(0xE8C07E)); c.HLine(2, 13, 14, Hex(0x7E5A2E));
            for (int x = 3; x < 12; x++) for (int y = 5; y < 10; y++) if (y - 5 < 5 - Math.Abs(x - 7)) c.Set(x, y, ((x + y) & 1) == 0 ? Hex(0xE0574A) : Hex(0xFFF6F0)); c.Ball(11.5f, 5.5f, 2, 1.8f, Hex(0xF2D09A), Hex(0xD0964E), Hex(0x8E5A2A));
        });
        Add("obsidian_cat", c =>
        {
            Color l = Hex(0x8A7AA8), m = Hex(0x2E2840), d = Hex(0x16121E); c.Ball(8, 11, 4, 4.6f, l, m, d); c.Ball(8, 5, 3.6f, 3.2f, l, m, d); c.Poly(m, new Vector2(4, 4), new Vector2(5, 0), new Vector2(7, 3)); c.Poly(m, new Vector2(9, 3), new Vector2(11.5f, 0), new Vector2(12, 4)); c.Line(12, 14, 14, 9, m, 2); c.Set(6, 5, Hex(0xF2C14E)); c.Set(10, 5, Hex(0xF2C14E)); c.HLine(6, 10, 8, Hex(0xE0403A)); c.Set(8, 9, GoldM);
        });
    }
}
