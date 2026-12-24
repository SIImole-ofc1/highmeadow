using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>Whatever grows or stands on a piece of land, gone (for screenshots and the bot).</summary>
    void ClearLand(int cx, int cy, int cw, int ch)
    {
        var w = _s.Outdoors;
        for (int y = cy; y < cy + ch; y++)
            for (int x = cx; x < cx + cw; x++)
            {
                if (!w.InBounds(x, y) || w.BuildingAt(x, y) != null) continue;
                w.ObjectAt(x, y) = default;
                w.Crops[w.Idx(x, y)] = null;
                if (w.GroundAt(x, y) is Ground.Tilled) w.SetGround(x, y, Ground.Grass);
            }
    }

    Building Raise(BuildingKind kind, int x, int y)
    {
        var bp = BlueprintDb.Get(kind);
        ClearLand(x - 1, y - 1, bp.W + 2, bp.H + 2);
        var b = new Building(kind, x, y, bp.W, bp.H);
        _s.Outdoors.AddBuilding(b);
        return b;
    }

    /// <summary>
    /// For screenshots, --menu homestead[:WHAT]: every building of a farm in a row; or things (all that can be set
    /// down outside), fences, walls, soak, pond and archer; or grown-KIND, one kind of building in every size it can have; or from inside: glass, workshop, treehouse and rooms (what's for indoors).
    /// </summary>
    void DevHomestead(string what)
    {
        var w = _s.Outdoors;
        var f = w.Farm;
        int x0 = f.X, y0 = f.Y + 1;
        void Put(int x, int y, string id, int variant = 0)
        {
            if (!w.InBounds(x, y)) return;
            var o = WorldObject.Placed(id);
            o.Variant = (byte)variant;
            w.ObjectAt(x, y) = o;
        }
        void Stand(int x, int y) => _player.Pos = new Vector2(x * World.Tile + 8, y * World.Tile + 10);

        ClearLand(x0 - 2, y0 - 2, 34, 18);
        switch (what)
        {
            case "things":
            {
                var all = Furnishings.Placed.Where(id => !Furnishings.IsFence(id) && !Furnishings.IsGate(id) && !id.EndsWith("_wall") && !id.EndsWith("_floor") && id != "stepping_stones"
                    && ItemDb.Get(id).Place is { Where: not (PlaceWhere.Indoors or PlaceWhere.Wall) }).ToList();
                for (int i = 0; i < all.Count; i++) Put(x0 + i % 9 * 2, y0 + 1 + i / 9 * 3, all[i]);
                Stand(x0 + 9, y0 + 9);
                break;
            }
            case "fences":
            {
                int i = 0;
                foreach (string id in Furnishings.Fences)
                {
                    int x = x0 + i % 3 * 7, y = y0 + i / 3 * 6;
                    string gate = id switch { "picket_fence" or "rose_fence" => "picket_gate", "iron_fence" => "iron_gate", _ => "gate" };
                    for (int k = 0; k < 6; k++) { Put(x + k, y, id); Put(x + k, y + 3, k == 2 ? gate : id, k == 2 && i % 2 == 1 ? 1 : 0); }
                    for (int k = 1; k < 3; k++) { Put(x, y + k, id); Put(x + 5, y + k, id); }
                    i++;
                }
                Stand(x0 + 10, y0 + 5);
                break;
            }
            case "walls":
            {
                int i = 0;
                foreach (string id in Furnishings.Placed.Where(id => id.EndsWith("_wall")))
                {
                    int x = x0 + i % 4 * 5, y = y0 + 1 + i / 4 * 5;
                    for (int k = 0; k < 4; k++) Put(x + k, y, id);
                    Put(x, y + 1, id); Put(x, y + 2, id); Put(x + 2, y + 2, id);
                    i++;
                }
                i = 0;
                foreach (string id in Furnishings.Placed.Where(id => id.EndsWith("_floor") || id == "stepping_stones"))
                {
                    int x = x0 + i % 7 * 3, y = y0 + 11;
                    for (int k = 0; k < 6; k++) if (k != 5) Put(x + k % 2, y + k / 2, id);
                    i++;
                }
                Stand(x0 + 10, y0 + 9);
                break;
            }
            case "glass" or "workshop" or "treehouse" or "rooms":
            {
                var b = Raise(what switch { "glass" => BuildingKind.Greenhouse, "treehouse" => BuildingKind.Treehouse, _ => BuildingKind.Workshop }, x0 + 4, y0 + 1);
                _s.Enter(b);
                var room = _s.World;
                if (what == "glass")
                {
                    var crops = new[] { "tomato", "strawberry", "pumpkin", "corn", "blueberry" };
                    int n = 0;
                    for (int y = 0; y < room.Height; y++)
                        for (int x = 0; x < room.Width; x++)
                            if (room.GroundAt(x, y) == Ground.Tilled && CropDb.All.FirstOrDefault(c => c.Id == crops[(y - 4) % crops.Length]) is { } def)
                                room.Crops[room.Idx(x, y)] = new Crop(def.Id) { Stage = Math.Min(def.Stages, n++ % 6) };
                    _player.Pos = new Vector2(7.5f * 16 + 8, 7 * 16);
                }
                else if (what == "rooms")
                {
                    var all = Furnishings.Placed.Where(id => ItemDb.Get(id).Place is { Where: PlaceWhere.Indoors }).ToList();
                    int x1 = HomePlans.Inner(b.Kind, Wing.Main).X;
                    var hung = Furnishings.Placed.Where(id => ItemDb.Get(id).Place is { Where: PlaceWhere.Wall }).ToList();
                    for (int i = 0; i < all.Count; i++) room.ObjectAt(x1 + 1 + i % 8 * 2, 5 + i / 8 * 3) = WorldObject.Placed(all[i]);
                    for (int i = 0; i < hung.Count; i++) room.ObjectAt(x1 + 6 + i * 2, 2) = WorldObject.Placed(hung[i]);
                    _player.Pos = new Vector2((x1 + 8) * 16 + 8, 9 * 16);
                }
                else
                {
                    var exit = WorldGen.RoomExit(room);
                    _player.Pos = new Vector2(exit.X * 16 + 8, (exit.Y - 2) * 16);
                }
                break;
            }
            case "soak":
            {
                var b = Raise(BuildingKind.HotSpring, x0 + 6, y0 + 3);
                Stand(b.Door.X, b.Y + b.H);
                Homestead.Use(_s, b, b.Door.X, b.Y + b.H - 1, _ev);
                break;
            }
            case "pond":
            {
                var b = Raise(BuildingKind.FishPond, x0 + 6, y0 + 3);
                foreach (var (id, n) in new[] { ("goldfish", 3), ("snow_koi", 2), ("ember_koi", 2), ("golden_koi", 1), ("tench", 2), ("moonlight_koi", 1) }) Homestead.Put(b, id, n);
                Stand(b.Door.X, b.Door.Y - 1);
                _s.Inventory.Add("bread", 4);
                _s.Inventory.Slots[_s.Inventory.Selected] = new ItemStack("fishing_rod", 1);
                _player.FaceTile(new Point(b.Door.X, b.Door.Y - 2));
                CastInPond(ItemDb.Get("fishing_rod"), (b, new Point(b.Door.X, b.Door.Y - 2)));
                break;
            }
            case "archer":
            {
                var b = Raise(BuildingKind.Watchtower, x0 + 8, y0 + 5);
                Stand(b.X + 1, b.Y + b.H + 1);
                foreach (int dx in new[] { -90, 100 })
                {
                    var m = MakeMonster(MonsterKind.Wolf, new Vector2(b.X * 16 + dx, (b.Y + 2) * 16), forceChampion: false);
                    m.ShowNow();
                    m.Summoned = true;
                    _monsters.Add(m);
                }
                break;
            }
            case var _ when what.StartsWith("grown"):
            {
                // One kind in every size it can have: grown-cabin, grown-house, grown-workshop, grown-treehouse, grown-coop, grown-barn.
                var kind = Enum.TryParse<BuildingKind>(what.Split('-').ElementAtOrDefault(1) ?? "", true, out var k) ? k : BuildingKind.House;
                int wide = kind == BuildingKind.Cabin ? 4 : BlueprintDb.Get(kind).W, x = x0;
                for (int g = 0; g <= Highmeadow.Art.Sprites.MostGrown; g++, x += wide + 1)
                {
                    Building b;
                    if (kind == BuildingKind.Cabin) { ClearLand(x - 1, y0 + 4, 6, 5); _s.Outdoors.AddBuilding(b = new Building(kind, x, y0 + 5, 4, 3)); }
                    else b = Raise(kind, x, y0 + 5);
                    if (b.HoldsAnimals) { b.Style = Math.Min(g, Building.MostLofts); if (g >= Building.MostLofts) break; }
                    else foreach (var wing in HomePlans.Wings(kind).Take(g)) HomePlans.Edit(b).Rooms.Add(new RoomFit { Wing = wing });
                    if (kind == BuildingKind.Treehouse && g == 2) break;
                }
                Stand(x0 + 6, y0 + 9);
                break;
            }
            default:
            {
                Raise(BuildingKind.Greenhouse, x0, y0 + 2);
                Raise(BuildingKind.Workshop, x0 + 7, y0 + 2);
                Raise(BuildingKind.Treehouse, x0 + 14, y0 + 2);
                Raise(BuildingKind.Windmill, x0 + 19, y0 + 2);
                var pond = Raise(BuildingKind.FishPond, x0 + 1, y0 + 8);
                Raise(BuildingKind.HotSpring, x0 + 7, y0 + 8);
                Raise(BuildingKind.Watchtower, x0 + 14, y0 + 9);
                Stand(what == "right" ? x0 + 17 : x0 + 6, y0 + 7);
                break;
            }
        }
    }
}
