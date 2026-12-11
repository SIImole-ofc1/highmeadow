using Highmeadow.Core;

namespace Highmeadow.Scenes;

/// <summary>Castles and crypts, for the screenshots and the bot: finding one and stepping inside.</summary>
public sealed partial class PlayScene
{
    /// <summary>The castle or crypt nearest the farmer, growing the valley east until there is one.</summary>
    Building? FindDungeon(BuildingKind kind)
    {
        for (int i = 0; i < 60; i++)
        {
            var b = _s.Outdoors.Buildings.Where(x => x.Kind == kind).MinBy(x => Math.Abs(x.X - _player.Tile.X));
            if (b != null) return b;
            if (!_s.GrowValleyNear(_s.Outdoors.Width)) return null;
        }
        return null;
    }

    /// <summary>
    /// "castle" or "crypt" stands at its door outside; with "in" just inside the entrance, and with
    /// "vault" in front of the great chest at the far end. "castle2" or "crypt0" shows that look of it, and "castlehall" the great hall.
    /// </summary>
    void DevDungeon(BuildingKind kind, string where, int? look = null)
    {
        var b = FindDungeon(kind);
        if (b == null) return;
        if (look is { } l) b.Style = Dungeons.Tier(b) * 4 + l; // a look at each kind of ruin; a screenshot never saves
        if (where == "")
        {
            _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y + 2, 1);
            SnapCamera();
            _view.Ambient.Reset(_cam);
            return;
        }
        _s.Enter(b);
        var w = _s.World;
        var e = WorldGen.RoomEntry(w);
        _player.PlaceAt(e.X, e.Y, 1);
        if (where == "vault")
            for (int y = 0; y < w.Height; y++)
                for (int x = 0; x < w.Width; x++)
                    if (w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: Dungeons.TreasureChest, Variant: >= 2 })
                        foreach (var (dx, dy) in new[] { (0, 2), (0, 1), (1, 1), (-1, 1) })
                            if (w.CanStand(x + dx, y + dy, 0) && w.IsClear(x + dx, y + dy))
                            {
                                _player.PlaceAt(x + dx, y + dy, 1);
                                goto placed;
                            }
        if (where == "hall" && FindPlaced(w, Dungeons.Throne) is { } throne) _player.PlaceAt(throne.X, throne.Y + 4, 1);
        placed:
        MonstersFollowWorld();
        SnapCamera();
    }

    /// <summary>
    /// For screenshots of the cottages: "houses3" builds the biggest village in the Dutch style and
    /// stands in front of it ("houses3b" shows the second colouring), and "houses" gives each of its
    /// houses a different region. A screenshot never saves.
    /// </summary>
    void DevHouses(int? region, bool second)
    {
        var w = _s.Outdoors;
        var v = w.Layout.Villages.OrderByDescending(x => x.Houses.Count).ThenBy(x => Math.Abs(x.X - _player.Tile.X)).FirstOrDefault();
        if (v == null) return;
        var houses = v.Houses.Select(id => w.BuildingById(id)).OfType<Building>().OrderBy(b => b.Y).ThenBy(b => b.X).ToList();
        for (int i = 0; i < houses.Count; i++)
            houses[i].Style = region is { } r ? HouseStyles.Of(r, second ? 1 : i % 2) : HouseStyles.Of(i % HouseStyles.Regions.Length, second ? 1 : 0);
        if (region is { } rr) v.Region = rr;
        var front = houses.Where(b => b.Y == houses.Max(h => h.Y)).ToList();
        int cx = front.Count > 0 ? (front.Min(b => b.X) + front.Max(b => b.X + b.W)) / 2 : v.X;
        _player.PlaceAt(cx, w.Layout.RoadAt(cx) + 1, 1);
        SnapCamera();
        _view.Ambient.Reset(_cam);
    }
}
