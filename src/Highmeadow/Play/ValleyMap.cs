using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The whole valley as somebody with a paintbox would put it on a long sheet of old paper: the peaks along the top, the lands
/// washed in their own colours, every wood, lake and road where it is, and the villages, castles, crypts and the witch's hut as
/// little pictures. A pixel is a tile. What's needed of the world is written down at once; the painting can be done elsewhere.
/// </summary>
public sealed class ValleyMap
{
    /// <summary>How much of the sheet is peaks and sky, and how high it is altogether.</summary>
    public const int Peaks = 24, High = Peaks + WorldGen.Height - WorldGen.Horizon + 5;

    public readonly record struct Spot(int X, int Y, BuildingKind Kind, string Name);

    enum Mark : byte { None, Pine, Round, Pale, Blossom, Maple, Willow, Bush, Rock, Ore, Flower, Reed, Lamp }

    readonly int _start, _wide, _rows, _horizon;
    readonly byte[] _ground, _land, _level;
    readonly Mark[] _marks;
    readonly Season _season;
    readonly List<(Rectangle At, BuildingKind Kind, int Id)> _buildings = new();

    /// <summary>The villages, by name, and what else is worth a name on a map.</summary>
    public readonly List<Spot> Spots = new();
    public readonly int Villages, Castles, Crypts, Huts;
    public int Wide => _wide;

    public ValleyMap(World w, Season season)
    {
        _start = w.MinX;
        _wide = w.Width - w.MinX;
        _horizon = w.Horizon;
        _rows = Math.Min(WorldGen.Height - WorldGen.Horizon, w.Height - w.Horizon);
        _season = season;
        _ground = new byte[_wide * _rows];
        _level = new byte[_wide * _rows];
        _marks = new Mark[_wide * _rows];
        _land = new byte[_wide];
        for (int x = 0; x < _wide; x++) _land[x] = (byte)w.Layout.BiomeAt(x + _start);
        for (int y = 0; y < _rows; y++)
            for (int x = 0; x < _wide; x++)
            {
                int i = y * _wide + x, tx = x + _start, ty = y + _horizon;
                _ground[i] = (byte)w.GroundAt(tx, ty);
                _level[i] = (byte)Math.Clamp(w.LevelAt(tx, ty), 0, 200);
                var o = w.ObjectAt(tx, ty);
                _marks[i] = o.Type switch
                {
                    ObjType.Pine => Mark.Pine,
                    ObjType.Oak => o.Variant >= WorldGen.WillowVariant ? Mark.Willow : o.Variant >= WorldGen.MapleVariant ? Mark.Maple : Mark.Round,
                    ObjType.Birch => o.Variant >= WorldGen.CherryVariant ? Mark.Blossom : Mark.Pale,
                    ObjType.Bush or ObjType.BerryBush => Mark.Bush,
                    ObjType.Rock or ObjType.Boulder => Mark.Rock,
                    ObjType.Ore => Mark.Ore,
                    ObjType.Flower or ObjType.TallFlower => Mark.Flower,
                    ObjType.Reed => Mark.Reed,
                    ObjType.Lantern => Mark.Lamp,
                    _ => Mark.None,
                };
            }
        foreach (var b in w.Buildings)
        {
            _buildings.Add((new Rectangle(b.X, b.Y, b.W, b.H), b.Kind, b.Id));
            if (b.Kind is BuildingKind.Castle or BuildingKind.Crypt) Spots.Add(new(b.X + b.W / 2, b.Y, b.Kind, Dungeons.Name(b)));
            else if (b.Kind == BuildingKind.WitchHut) Spots.Add(new(b.X + b.W / 2, b.Y, b.Kind, "The witch's hut"));
            Castles += b.Kind == BuildingKind.Castle ? 1 : 0;
            Crypts += b.Kind == BuildingKind.Crypt ? 1 : 0;
            Huts += b.Kind == BuildingKind.WitchHut ? 1 : 0;
        }
        foreach (var v in w.Layout.Villages)
        {
            if (v.Houses.Count < 2) continue; // (a lone cottage is no village)
            Villages++;
            Spots.Add(new(v.X, v.Y, BuildingKind.VillagerHouse, v.Name));
        }
    }

    /// <summary>Where a tile is on the sheet.</summary>
    public Vector2 At(float tx, float ty) => new(tx - _start, Peaks + ty - _horizon);

    static readonly Color Paper = Hex(0xEBD5A4), PaperDark = Hex(0xCBA76C), Ink = Hex(0x4A3020);

    static Color LandInk(Biome b) => b switch
    {
        Biome.PineForest => Hex(0x6E9A62),
        Biome.BirchGrove => Hex(0xA8C468),
        Biome.OakWood => Hex(0x86A850),
        Biome.Lakeland => Hex(0x88BC8C),
        Biome.Highlands => Hex(0xB4B27A),
        Biome.Quarry => Hex(0xB2A894),
        Biome.Flowerfield => Hex(0xC4CC6A),
        Biome.Marsh => Hex(0x7E9472),
        Biome.MapleWood => Hex(0xC89A5A),
        Biome.BlossomGrove => Hex(0xDCB2B4),
        _ => Hex(0xA6C868),
    };

    Color Seasoned(Color c, float much = 1) => _season switch
    {
        Season.Fall => Color.Lerp(c, Hex(0xD0924A), 0.3f * much),
        Season.Winter => Color.Lerp(c, Hex(0xF4F6FA), 0.62f * much),
        Season.Summer => Color.Lerp(c, Hex(0x7EA83C), 0.12f * much),
        _ => c,
    };

    static float H(int x, int y, int seed) => Noise.Hash(x, y, seed);

    public Canvas Paint()
    {
        var c = new Canvas(_wide, High);
        Sky(c);
        Lands(c);
        // From the back to the front, so what's nearer stands before what's further off.
        var houses = _buildings.ToLookup(b => b.At.Bottom - 1 - _horizon);
        for (int y = 0; y < _rows; y++)
        {
            for (int x = 0; x < _wide; x++) Growing(c, x, y);
            foreach (var (at, kind, id) in houses[y]) House(c, at.Center.X - _start, Peaks + y, kind, id);
        }
        return c;
    }

    void Sky(Canvas c)
    {
        for (int y = 0; y < High; y++)
            for (int x = 0; x < _wide; x++)
            {
                float n = Noise.Smooth(x * 0.05f, y * 0.12f, 4401) * 0.5f + H(x, y, 4402) * 0.12f;
                c.Set(x, y, Color.Lerp(Paper, PaperDark, n * 0.45f));
            }
        // Two rows of peaks, the far one paler, with the light from the left and snow on top.
        for (int row = 0; row < 2; row++)
        {
            Color lit = row == 0 ? Hex(0xC9C2B4) : Hex(0xB4A48C), dark = row == 0 ? Hex(0xA49C98) : Hex(0x7E6E62), edge = row == 0 ? Hex(0x8E847E) : Hex(0x5A4638);
            int step = row == 0 ? 23 : 29;
            for (int k = -1; k <= _wide / step + 1; k++)
            {
                float hx = k * step + H(k, row, 4410) * step * 0.7f;
                var land = (Biome)_land[Math.Clamp((int)hx, 0, _wide - 1)];
                float tall = (row == 0 ? 13 : 9) + H(k, row, 4411) * 7 + (land is Biome.Highlands or Biome.Quarry ? 3 : 0);
                float half = tall * (1.25f + H(k, row, 4412) * 0.5f);
                int foot = Peaks + 1, top = foot - (int)tall;
                for (int y = Math.Max(1, top); y <= foot; y++)
                {
                    float w = half * (y - top) / tall;
                    float ridge = hx + (Noise.Smooth(y * 0.5f, k, 4413) - 0.5f) * 4;
                    int a = (int)(hx - w), b = (int)(hx + w);
                    for (int x = Math.Max(0, a); x <= Math.Min(_wide - 1, b); x++)
                    {
                        bool left = x < ridge;
                        var ink = left ? lit : dark;
                        float snow = tall * (_season == Season.Winter ? 0.75f : 0.36f) + (H(x, k, 4414) - 0.5f) * 3;
                        if (y - top < snow) ink = left ? Hex(0xFBF6EA) : Hex(0xD3CFD2);
                        else if (!left && (x + y) % 3 == 0) ink = Color.Lerp(ink, edge, 0.35f);
                        if (x == a || x == b) ink = edge;
                        c.Set(x, y, ink);
                    }
                }
            }
        }
    }

    void Lands(Canvas c)
    {
        Color water = Hex(0x74AEC4), deep = Hex(0x4C86A6), road = Hex(0xE2C48C);
        bool Is(int x, int y, Ground g) => x >= 0 && y >= 0 && x < _wide && y < _rows && (Ground)_ground[y * _wide + x] == g;
        for (int y = 0; y < _rows + 5; y++)
            for (int x = 0; x < _wide; x++)
            {
                int py = Peaks + y;
                // One land runs into the next in blots, not along a ruler.
                int from = Math.Clamp(x + (int)((Noise.Smooth(x * 0.16f, y * 0.16f, 4420) - 0.5f) * 13 + (H(x, y, 4421) - 0.5f) * 4), 0, _wide - 1);
                var land = Seasoned(LandInk((Biome)_land[from]));
                float n = Noise.Smooth(x * 0.09f, y * 0.13f, 4422);
                var ink = Color.Lerp(land, Paper, 0.14f + n * 0.3f);
                if (H(x, y, 4423) < 0.05f) ink = Color.Lerp(ink, Ink, 0.12f);
                // The near edge of the sheet is bare paper with a frayed wash.
                if (y >= _rows - 1 + (int)(Noise.Smooth(x * 0.3f, 0, 4424) * 3)) { c.Set(x, py, Color.Lerp(c.Get(x, py), land, 0.16f)); continue; }
                if (y >= _rows) { c.Set(x, py, ink); continue; }
                int i = y * _wide + x;
                switch ((Ground)_ground[i])
                {
                    case Ground.Water:
                        bool shore = !Is(x, y - 1, Ground.Water) || !Is(x - 1, y, Ground.Water) || !Is(x + 1, y, Ground.Water);
                        ink = _season == Season.Winter ? Color.Lerp(water, Color.White, 0.5f) : water;
                        if (shore) ink = Color.Lerp(deep, Ink, 0.25f);
                        else if (y % 3 == 0 && (x + y * 5) % 7 < 3) ink = Color.Lerp(ink, Color.White, 0.45f);
                        else if (!Is(x, y - 2, Ground.Water)) ink = Color.Lerp(ink, deep, 0.6f);
                        break;
                    case Ground.Path or Ground.Stairs or Ground.Floor:
                        ink = Color.Lerp(road, Paper, n * 0.4f);
                        if (!Is(x, y + 1, Ground.Path) && !Is(x, y + 1, Ground.Stairs)) ink = Color.Lerp(ink, Ink, 0.42f);
                        break;
                    case Ground.Cliff:
                        ink = x % 2 == 0 ? Hex(0x8A7258) : Hex(0xA48C6C);
                        break;
                    case Ground.Tilled:
                        ink = y % 2 == 0 ? Hex(0x8E6238) : Hex(0xA87A4A);
                        break;
                    case Ground.Sand:
                        ink = Hex(0xEAD9A0);
                        break;
                    default:
                        if (_level[i] > 0) ink = Color.Lerp(ink, Hex(0xFFF6DC), Math.Min(0.3f, _level[i] * 0.08f));
                        break;
                }
                c.Set(x, py, ink);
            }
    }

    /// <summary>One of the trees, bushes, rocks and flowers. Of a wood only every third tree is put in, or it would be a blot.</summary>
    void Growing(Canvas c, int x, int y)
    {
        var m = _marks[y * _wide + x];
        if (m == Mark.None) return;
        int py = Peaks + y;
        float h = H(x, y, 4430);
        void Tree(Color l, Color mid, Color d, bool pointed)
        {
            if (h > 0.4f) return;
            c.Set(x, py, Ink);
            (l, mid, d) = (Seasoned(l, 0.8f), Seasoned(mid, 0.7f), Seasoned(d, 0.4f));
            if (pointed)
            {
                c.HLine(x - 2, x + 2, py - 1, d);
                c.HLine(x - 1, x + 1, py - 2, mid);
                c.HLine(x - 1, x + 1, py - 3, d);
                c.Set(x, py - 4, mid);
                c.Set(x, py - 5, l);
                c.Set(x - 1, py - 2, l);
                c.Set(x - 2, py - 1, mid);
            }
            else
            {
                c.Rect(x - 1, py - 4, 3, 4, mid);
                c.VLine(x - 2, py - 3, py - 2, mid);
                c.VLine(x + 2, py - 3, py - 2, d);
                c.HLine(x - 1, x + 2, py - 1, d);
                c.Set(x - 1, py - 4, l);
                c.Set(x, py - 4, l);
                c.Set(x - 1, py - 3, l);
            }
        }
        bool fall = _season == Season.Fall;
        switch (m)
        {
            case Mark.Pine: Tree(Hex(0x6E9E6A), Hex(0x3E7050), Hex(0x27503C), true); break;
            case Mark.Round: Tree(fall ? Hex(0xE8A848) : Hex(0x9CC05C), fall ? Hex(0xC07832) : Hex(0x64933E), fall ? Hex(0x8A4E22) : Hex(0x446E30), false); break;
            case Mark.Pale: Tree(fall ? Hex(0xF6DC70) : Hex(0xC8DC80), fall ? Hex(0xE0B440) : Hex(0x98BC54), fall ? Hex(0xAC7E28) : Hex(0x6C9040), false); break;
            case Mark.Blossom: Tree(Hex(0xFFDCE6), Hex(0xF2A8C0), Hex(0xC87898), false); break;
            case Mark.Maple: Tree(Hex(0xF08A50), Hex(0xC84A34), Hex(0x8C2C28), false); break;
            case Mark.Willow: Tree(Hex(0xC2D478), Hex(0x90AC4C), Hex(0x647E38), false); break;
            case Mark.Bush when h < 0.5f:
                c.HLine(x - 1, x + 1, py, Seasoned(Hex(0x5E8A40), 0.7f));
                c.Set(x, py - 1, Seasoned(Hex(0x86AE54), 0.7f));
                break;
            case Mark.Rock when h < 0.6f:
                c.HLine(x, x + 1, py, Hex(0x7A7068));
                c.Set(x, py - 1, Hex(0xB8AEA0));
                break;
            case Mark.Ore:
                c.HLine(x - 1, x + 1, py, Hex(0x5E544E));
                c.HLine(x - 1, x, py - 1, Hex(0xA89C90));
                c.Set(x + 1, py - 1, Hex(0xF2C14E));
                break;
            case Mark.Flower when _season != Season.Winter && h < 0.6f:
                c.Set(x, py, h < 0.15f ? Hex(0xF4F0E0) : h < 0.3f ? Hex(0xE86A6A) : h < 0.45f ? Hex(0xF2C83E) : Hex(0x9A78D0));
                break;
            case Mark.Reed when h < 0.5f:
                c.VLine(x, py - 2, py, Hex(0x8A8A44));
                break;
            case Mark.Lamp:
                c.Set(x, py - 1, Hex(0xF2B53A));
                c.Set(x, py, Ink);
                break;
        }
    }

    static readonly Color[] Roofs = { Hex(0xC8502E), Hex(0xB06A34), Hex(0x8C4A3A), Hex(0xD07A3A), Hex(0x6A7A8A) };

    static void House(Canvas c, int x, int foot, BuildingKind kind, int id)
    {
        var cream = Hex(0xF6E8C8);
        var shade = Hex(0xD6BE94);
        // A gable from the front: walls, a door, a roof with its dark edge.
        void Small(int half, int walls, int roof, Color tiles, Color wall)
        {
            c.Rect(x - half, foot - walls + 1, half * 2 + 1, walls, wall);
            c.VLine(x + half, foot - walls + 1, foot, Color.Lerp(wall, Ink, 0.25f));
            for (int k = 0; k < roof; k++)
            {
                int w = half + 1 - k * (half + 1) / roof;
                c.HLine(x - w, x + w, foot - walls - k, k == 0 ? Color.Lerp(tiles, Ink, 0.35f) : tiles);
                c.Set(x - w, foot - walls - k, Color.Lerp(tiles, Color.White, 0.25f));
            }
            c.VLine(x, foot - Math.Min(1, walls - 1), foot, Ink);
        }
        switch (kind)
        {
            case BuildingKind.Cabin:
                Small(4, 4, 4, Hex(0xD9502F), cream);
                c.Set(x - 2, foot - 2, Hex(0xF2B53A));
                c.Set(x + 2, foot - 2, Hex(0xF2B53A));
                c.Rect(x + 2, foot - 9, 2, 3, Hex(0x8A7258));
                break;
            case BuildingKind.VillagerHouse or BuildingKind.House:
                Small(3, 3, 3, Roofs[(id * 7 + 3) % Roofs.Length], cream);
                break;
            case BuildingKind.Castle:
            {
                Color stone = Hex(0xB4ACB4), lit = Hex(0xDCD6D8), dark = Hex(0x7C7480);
                c.Rect(x - 8, foot - 8, 17, 9, stone);
                c.Rect(x - 10, foot - 13, 5, 14, stone);
                c.Rect(x + 6, foot - 13, 5, 14, stone);
                c.Rect(x - 3, foot - 15, 7, 10, stone);
                foreach (int tx in new[] { x - 10, x + 6, x - 3 }) c.VLine(tx, foot - 13, foot, lit);
                foreach (int tx in new[] { x - 6, x + 10, x + 3 }) c.VLine(tx, foot - 13, foot, dark);
                for (int k = -10; k <= 10; k += 2) c.Set(x + k, foot - (Math.Abs(k) > 5 ? 14 : Math.Abs(k) <= 3 ? 16 : 9), dark);
                c.Rect(x - 1, foot - 4, 3, 5, Hex(0x2A1E22));
                c.Set(x, foot - 5, Hex(0x2A1E22));
                c.Set(x - 8, foot - 9, Hex(0x2A1E22));
                c.Set(x + 8, foot - 9, Hex(0x2A1E22));
                c.Set(x, foot - 11, Hex(0xF2B53A));
                c.VLine(x, foot - 21, foot - 17, Ink);
                c.Rect(x + 1, foot - 21, 4, 2, Hex(0xB02A30));
                c.HLine(x + 1, x + 2, foot - 19, Hex(0xB02A30));
                break;
            }
            case BuildingKind.Crypt:
                c.Rect(x - 4, foot - 5, 9, 6, Hex(0x8E8A84));
                c.HLine(x - 5, x + 5, foot - 6, Hex(0x5E5A58));
                c.HLine(x - 3, x + 3, foot - 7, Hex(0xACA69C));
                c.HLine(x - 1, x + 1, foot - 8, Hex(0xACA69C));
                c.VLine(x, foot - 12, foot - 9, Ink);
                c.HLine(x - 1, x + 1, foot - 11, Ink);
                c.Rect(x - 1, foot - 3, 3, 4, Hex(0x1E1820));
                c.Set(x, foot - 1, Hex(0x8AE0A0));
                c.VLine(x - 7, foot - 2, foot, Hex(0x7A7670));
                c.VLine(x + 7, foot - 3, foot, Hex(0x7A7670));
                break;
            case BuildingKind.WitchHut:
                Small(3, 4, 7, Hex(0x6E4A94), Hex(0x9A7A5A));
                c.Set(x + 1, foot - 12, Hex(0x6E4A94));
                c.Set(x + 2, foot - 12, Hex(0x54367A));
                c.Set(x - 1, foot - 2, Hex(0x9AF070));
                break;
            case BuildingKind.Stall:
                c.Rect(x - 3, foot - 2, 7, 3, Hex(0xA87A48));
                for (int k = -4; k <= 4; k++) c.VLine(x + k, foot - 5, foot - 3, (k & 1) == 0 ? Hex(0xD9502F) : cream);
                break;
            case BuildingKind.Well or BuildingKind.Fountain:
                c.Rect(x - 1, foot - 2, 3, 3, Hex(0x9A968E));
                c.Set(x, foot - 2, Hex(0x74AEC4));
                break;
            case BuildingKind.HorseStand:
                c.Rect(x - 4, foot - 2, 9, 3, Hex(0x8B5A33));
                c.HLine(x - 5, x + 5, foot - 4, Hex(0xE2BC6A));
                c.HLine(x - 4, x + 4, foot - 5, Hex(0xF0D48A));
                c.HLine(x - 5, x + 5, foot - 3, Hex(0xB98A40));
                break;
            case BuildingKind.ShippingBin:
                c.Rect(x - 1, foot - 1, 3, 2, Hex(0x8B6A3E));
                break;
            case BuildingKind.Greenhouse:
                Small(4, 4, 3, Hex(0x9ED4CC), Hex(0xD8F2EC));
                break;
            case BuildingKind.Windmill:
                Small(2, 6, 3, Hex(0xB06A34), cream);
                c.Line(x - 4, foot - 11, x + 4, foot - 3, shade);
                c.Line(x + 4, foot - 11, x - 4, foot - 3, shade);
                break;
            case BuildingKind.Watchtower:
                c.VLine(x - 2, foot - 7, foot, Ink);
                c.VLine(x + 2, foot - 7, foot, Ink);
                c.Rect(x - 3, foot - 10, 7, 3, Hex(0xA87A48));
                c.HLine(x - 2, x + 2, foot - 11, Hex(0x8C4A3A));
                break;
            case BuildingKind.FishPond or BuildingKind.HotSpring:
                c.Ellipse(x, foot - 1, 4, 2, kind == BuildingKind.HotSpring ? Hex(0x9AE0D8) : Hex(0x74AEC4));
                break;
            case BuildingKind.Treehouse:
                c.Ball(x, foot - 7, 5, 4, Hex(0x9CC05C), Hex(0x64933E), Hex(0x446E30));
                c.VLine(x, foot - 3, foot, Ink);
                c.Rect(x - 2, foot - 7, 5, 3, Hex(0xA87A48));
                break;
            default:
                Small(4, 3, 3, kind == BuildingKind.Barn ? Hex(0x9A3A30) : Hex(0x8B6A3E), shade);
                break;
        }
    }
}
