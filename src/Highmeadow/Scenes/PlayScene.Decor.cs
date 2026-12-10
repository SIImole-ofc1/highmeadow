using Highmeadow.Core;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>For shots: three little yards on the farm, built from every decoration, the farmer in front.</summary>
    void DevDecor()
    {
        var w = _s.Outdoors;
        string[] plan =
        {
            "SSSSSSS..BBBBBB..HHHHH",
            "ScccccS..BbbbbB..HpppH",
            "ScFcccS..BbbObB..HpRpH",
            "ScccccS..BbbbbB..HpppH",
            "SScccSS..BBbbBB..HHpHH",
            "NPcccPY..L.bb.Z..XGpX.",
        };
        var ids = new Dictionary<char, string>
        {
            ['S'] = "stone_wall", ['B'] = "brick_wall", ['T'] = "timber_wall", ['H'] = "hedge",
            ['c'] = "cobble_floor", ['b'] = "brick_floor", ['p'] = "plank_floor",
            ['P'] = "stone_pillar", ['O'] = "owl_statue", ['F'] = "fountain", ['L'] = "planter",
            ['R'] = "barrel", ['X'] = "crate", ['G'] = "garden_bench", ['N'] = "banner",
            ['Y'] = "bone_lantern", ['Z'] = "shadow_lamp",
        };
        int x0 = w.Farm.X + 1, y0 = w.Farm.Y + 1;
        for (int y = 0; y < plan.Length; y++)
            for (int x = 0; x < plan[y].Length; x++)
            {
                int tx = x0 + x, ty = y0 + y;
                if (!w.InBounds(tx, ty) || w.BuildingAt(tx, ty) != null) continue;
                w.Crops[w.Idx(tx, ty)] = null;
                w.ObjectAt(tx, ty) = default;
                if (w.GroundAt(tx, ty) is Ground.Tilled) w.SetGround(tx, ty, Ground.Grass);
                if (ids.TryGetValue(plan[y][x], out var id)) w.ObjectAt(tx, ty) = WorldObject.Placed(id);
            }
        // A timber wall run along the bottom, to show its face.
        for (int x = 0; x < 6; x++)
        {
            int tx = x0 + 23 + x, ty = y0 + 2 + (x < 3 ? 0 : 1);
            if (!w.InBounds(tx, ty) || w.BuildingAt(tx, ty) != null) continue;
            w.Crops[w.Idx(tx, ty)] = null;
            w.ObjectAt(tx, ty) = WorldObject.Placed("timber_wall");
            if (x == 2) w.ObjectAt(tx, ty + 1) = WorldObject.Placed("timber_wall");
        }
        _player.PlaceAt(x0 + 11, y0 + 7, 0);
        SnapCamera();
    }
}
