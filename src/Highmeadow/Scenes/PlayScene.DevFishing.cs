using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>Screenshots of the fishing, the drying rack and the mimic. A screenshot never saves.</summary>
public partial class PlayScene
{
    /// <summary>
    /// "fishnibble", "fishhit", "fishreel", "fishland" and "fishtrophy" stand the farmer at the nearest water
    /// with a stage of the catch on; "rack" puts down a drying rack with a fresh fish, a dried one and an empty
    /// hook; "mimic" opens a mimic down in a crypt, and "mimicfight" sets one loose there.
    /// </summary>
    void DevFishing(string menu)
    {
        _s.Clock.Minutes = 10 * 60;
        if (menu.StartsWith("mimic"))
        {
            DevDungeon(BuildingKind.Crypt, "in");
            var w = _s.World;
            var at = _player.Tile + new Point(0, -2);
            if (!w.IsClear(at.X, at.Y)) at = _player.Tile + new Point(1, -1);
            if (menu == "mimicfight")
            {
                var m = MakeMonster(MonsterKind.Mimic, new Vector2(at.X * 16 + 8, at.Y * 16 + 14), forceChampion: false);
                m.ShowNow();
                m.Noticed = true;
                _monsters.Add(m);
                return;
            }
            w.ObjectAt(at.X, at.Y) = WorldObject.Placed(Dungeons.Mimic);
            if (menu == "mimicchest") return;
            _s.Interact(at.X, at.Y, _ev);
            MimicWakes(at);
            _mimicHold = menu switch { "mimic1" => 0.3f, "mimic2" => 0.5f, "mimic3" => 0.85f, "mimic4" => 1.1f, _ => -1 };
            return;
        }
        // The nearest water with dry ground just below it to stand on.
        var o = _s.Outdoors;
        Point? stand = null, water = null;
        var me = _player.Tile;
        // Column by column outward from the farmer: the valley is long and not very tall.
        for (int i = 0; i < 600 && stand == null; i++)
        {
            int x = me.X + (i % 2 == 0 ? i / 2 : -(i / 2 + 1));
            for (int y = 1; y < o.Height - 2 && stand == null; y++)
                if (o.GroundAt(x, y) == Ground.Water && o.GroundAt(x, y + 1) == Ground.Water && o.GroundAt(x, y + 2) is Ground.Grass or Ground.Path or Ground.Sand
                    && o.GroundAt(x, y + 3) is Ground.Grass or Ground.Path or Ground.Sand && o.IsClear(x, y + 2) && o.IsClear(x, y + 3))
                {
                    stand = new Point(x, y + 2);
                    water = new Point(x, y + 1);
                }
        }
        if (menu == "rack")
        {
            var p = _player.Tile + new Point(2, 2);
            o.ObjectAt(p.X, p.Y) = WorldObject.Placed(Bait.Rack);
            var hooks = o.ChestAt(p.X, p.Y);
            hooks[0] = new ItemStack("trout", 1);
            hooks[1] = new ItemStack("perch", Bait.DryDays + 1);
            o.ObjectAt(p.X, p.Y).Variant = Bait.Look(hooks);
            var q = _player.Tile + new Point(4, 2);
            o.ObjectAt(q.X, q.Y) = WorldObject.Placed(Bait.Rack);
            var full = o.ChestAt(q.X, q.Y);
            for (int k = 0; k < Bait.Hooks; k++) full[k] = new ItemStack("carp", Bait.DryDays + 1);
            o.ObjectAt(q.X, q.Y).Variant = Bait.Look(full);
            _player.Dir = 3;
            return;
        }
        if (stand == null || water == null) return;
        _player.PlaceAt(stand.Value.X, stand.Value.Y, 1);
        SnapCamera();
        _s.Inventory.Add("fishing_rod", 1);
        _s.Inventory.Add("bread", 5);
        _s.Inventory.Selected = Array.FindIndex(_s.Inventory.Slots, st => st?.Id == "fishing_rod");
        _player.Dir = 1;
        _target = water.Value;
        StartFishing(ItemDb.Get("fishing_rod"));
        _player.FaceTile(water.Value);
        var fish = FishDb.Get("pike");
        _fishing.DevFrozen = true;
        switch (menu)
        {
            case "fishnibble": _fishing.DevStage(FishingGame.Stage.Waiting, fish, 1); break;
            case "fishhit": _fishing.DevStage(FishingGame.Stage.Hooked, fish, 0.12f); break;
            case "fishreel": _fishing.DevStage(FishingGame.Stage.Reeling, fish, 0.4f); break;
            case "fishland": _fishing.DevStage(FishingGame.Stage.Landing, fish, 0.35f); break;
            case "fishtrophy":
                _fishing.Cancel();
                _player.Holding = null;
                _player.HoldUp("pike", 99);
                break;
        }
    }
}
