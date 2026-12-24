using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>
    /// The bot tries the witch's craft: checks her stock has more than clothes, buys a cauldron and sets
    /// it down, brews a Swift Draught in it and drinks it (faster, and the bottle shows under the hearts),
    /// then tills nine patches with the Moonsilver Hoe, one at a stroke, and waters them with the Rain Can. It tidies up after.
    /// </summary>
    IEnumerable<float> BotBrews()
    {
        if (_s.World.IsInterior) yield break;
        var w = _s.World;
        if (WitchHut.Nearest(_s.Outdoors, _player.Tile.X) is { } hut)
        {
            var stock = WitchHut.Stock(_s.Seed, hut);
            BotCheck(stock.Contains(Witchcraft.Cauldron) && stock.Count(id => Witchcraft.Potion(id) != null) == 1 && stock.Any(Witchcraft.Tools.Contains),
                $"Baba Yaga sells a cauldron, a potion and an enchanted tool as well as clothes ({stock.Count} things)");
        }

        // Open ground on the farmer's own land (no water, no buildings), cleared to grass for the
        // tries and put back as it was afterwards.
        Point? spot = null;
        var at = _player.Tile;
        bool Open(int x, int y) =>
            w.InBounds(x, y) && w.Layout.Owns(x, y) && w.BuildingAt(x, y) == null && w.CropAt(x, y) == null
            && w.GroundAt(x, y) is Ground.Grass or Ground.Path or Ground.Sand or Ground.Tilled
            && w.ObjectAt(x, y).Type != ObjType.Placed;
        // Nearest first, over the whole farm.
        foreach (var (x, y) in Enumerable.Range(w.Farm.Y, w.Farm.H).SelectMany(y => Enumerable.Range(w.Farm.X, w.Farm.W).Select(x => (x, y)))
                     .OrderBy(t => Math.Abs(t.x - at.X) + Math.Abs(t.y - at.Y)))
        {
            bool ok = true;
            for (int yy = -2; yy <= 3 && ok; yy++)
                for (int xx = -2; xx <= 2 && ok; xx++)
                    ok = Open(x + xx, y + yy);
            if (ok) { spot = new Point(x, y); break; }
        }
        BotCheck(spot != null, "found open ground to try the witchcraft on");
        if (spot is not { } p) yield break;
        var saved = new List<(int X, int Y, Ground G, WorldObject O)>();
        for (int yy = -2; yy <= 3; yy++)
            for (int xx = -2; xx <= 2; xx++)
            {
                int x = p.X + xx, y = p.Y + yy;
                saved.Add((x, y, w.GroundAt(x, y), w.ObjectAt(x, y)));
                w.SetGround(x, y, Ground.Grass);
                w.ObjectAt(x, y) = default;
            }
        var back = _player.Tile;
        _player.PlaceAt(p.X, p.Y + 3, 0);
        SnapCamera();
        yield return 0.1f;

        // The cauldron: bought, set down, and a draught brewed in it.
        _s.Gold += 2000;
        BotCheck(_s.Buy(Witchcraft.Cauldron, 1, _ev) && BotSelect(Witchcraft.Cauldron), "bought a cauldron");
        var pot = new Point(p.X + 2, p.Y - 2);
        _s.UseSelected(pot.X, pot.Y, _ev);
        BotCheck(w.ObjectAt(pot.X, pot.Y).Item == Witchcraft.Cauldron, "set the cauldron down");
        var near = _s.StationsNear(pot.X, pot.Y + 1);
        BotCheck(near.Contains(Station.Cauldron), "the cauldron is somewhere to brew");
        var recipe = RecipeDb.All.First(r => r.Output == "swift_draught");
        foreach (var n in recipe.Needs) _s.Inventory.Add(n.Item == Berries.Any ? "bilberry" : n.Item, n.Count);
        BotCheck(_s.Craft(recipe, near, _ev) && _s.Inventory.Count("swift_draught") > 0, "brewed a Swift Draught in it");
        yield return 0.3f;

        // Drunk: the farmer is faster, and the bottle shows under the hearts with its time left.
        float speed = _player.SpeedBoost;
        int stackTop = Hud.StackTop;
        BotSelect("swift_draught");
        _s.UseSelected(p.X, p.Y, _ev);
        yield return 0.2f;
        BotCheck(_s.BrewLeft("swift_draught") == 180 && _player.SpeedBoost > speed + 0.2f,
            $"the Swift Draught speeds the farmer up (x{speed:0.00} -> x{_player.SpeedBoost:0.00}) for {_s.BrewLeft("swift_draught")} min");
        BotCheck(Hud.StackTop > stackTop, "its bottle and the time left show under the hearts");

        // The Moonsilver Hoe tills one patch at a stroke, for nothing, and leaves it wet; the Rain Can waters nine without emptying.
        var mid = new Point(p.X - 1, p.Y);
        _s.Energy = _s.MaxEnergy;
        _s.Inventory.Add("moon_hoe", 1);
        BotSelect("moon_hoe");
        float fresh = _s.Energy;
        _s.UseSelected(mid.X, mid.Y, _ev);
        yield return 0.2f;
        int tilled = 0, wet = 0;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (w.GroundAt(mid.X + dx, mid.Y + dy) == Ground.Tilled) tilled++;
        BotCheck(tilled == 1 && w.IsWatered(mid.X, mid.Y) && _s.Energy >= fresh - 0.1f, $"the Moonsilver Hoe tilled {tilled} patch in one stroke, wet with dew, for {fresh - _s.Energy:0.0} energy");
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                _s.UseSelected(mid.X + dx, mid.Y + dy, _ev);
                w.Watered[w.Idx(mid.X + dx, mid.Y + dy)] = false;
            }
        _s.Inventory.Add("rain_can", 1);
        BotSelect("rain_can");
        int water = _s.Water;
        _s.UseSelected(mid.X, mid.Y, _ev);
        yield return 0.2f;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (w.IsWatered(mid.X + dx, mid.Y + dy)) wet++;
        BotCheck(wet == 9 && _s.Water == water, $"the Rain Can watered {wet} of 9 patches and never ran dry");

        // Tidy up: the later checks want the farmer at their own pace and the grass as it was.
        _s.Brews.Clear();
        w.ObjectAt(pot.X, pot.Y) = default;
        foreach (var (x, y, g, o) in saved)
        {
            w.SetGround(x, y, g);
            w.ObjectAt(x, y) = o;
            w.Watered[w.Idx(x, y)] = false;
        }
        _s.Inventory.Remove("moon_hoe", 1);
        _s.Inventory.Remove("rain_can", 1);
        _player.PlaceAt(back.X, back.Y, 0);
        SnapCamera();
        yield return 0.2f;
    }
}
