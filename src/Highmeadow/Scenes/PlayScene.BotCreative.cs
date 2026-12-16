using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>
    /// The bot tries a creative world for a moment: endless gold and things that never run out,
    /// crafting from nothing, the cheat window, a stack of anything, faster feet, flying straight
    /// over a house, and blows that don't hurt. Then it's a survival world again.
    /// </summary>
    IEnumerable<float> BotCreative()
    {
        if (_s.World.IsInterior) yield break;
        var rules = _s.Rules;
        int gold = _s.Gold;
        var back = _player.Tile;
        var creative = rules.Clone();
        creative.Creative = true;
        _s.Rules = creative;
        yield return 0.1f;
        BotCheck(_s.Gold >= Creative.Gold, "a creative world has endless gold");

        // Used up, and still there.
        int slot = Array.FindIndex(_s.Inventory.Slots, st => st != null);
        int had = _s.Inventory.Slots[slot]!.Count;
        _s.Inventory.RemoveFromSlot(slot, 1);
        BotCheck(_s.Inventory.Slots[slot]?.Count == had, "nothing used up leaves the bag");
        int chests = _s.Inventory.Count("chest");
        _s.Craft(RecipeDb.All.First(r => r.Output == "chest"), new HashSet<Station> { Station.Hand }, _ev);
        HandleEvents();
        BotCheck(_s.Inventory.Count("chest") > chests, "crafted a chest from nothing");
        BotCheck(Achievements.CheckNew(_s).Count == 0, "a creative world earns no achievements");

        // The cheat window: a stack of diamonds.
        OpenCheats();
        BotCheck(_mode == Mode.Cheats, "/ opens the cheat window");
        int gems = _s.Inventory.Count("diamond");
        Creative.Give(_s, ItemDb.Get("diamond"), one: false);
        BotCheck(_s.Inventory.Count("diamond") >= gems + Inventory.MaxStack, "the cheat window hands out a full stack");
        yield return 0.1f;
        CloseCheats();

        // Faster, and flying straight over the cabin.
        _s.Cheats.Speed = 3;
        _s.Cheats.Fly = true;
        var w = _s.Outdoors;
        var cabin = w.Buildings.First(b => b.Kind == BuildingKind.Cabin);
        _player.PlaceAt(cabin.X - 2, cabin.Y + cabin.H / 2, 3);
        SnapCamera();
        yield return 0.1f;
        BotCheck(_player.Ghost, "flying");
        _botMove = new Vector2(1, 0);
        yield return 0.5f;
        _botMove = null;
        BotCheck(_player.Tile.X > cabin.X + cabin.W, $"flew straight over the cabin ({cabin.X}..{cabin.X + cabin.W}) to column {_player.Tile.X}");

        // Blows don't land.
        int hp = _s.Health;
        HurtFrom(_player.Pos + new Vector2(10, 0), 30);
        BotCheck(_s.Health == hp, "nothing hurts in a creative world");

        _s.Cheats = new Cheats();
        _s.Rules = rules;
        _s.Gold = gold;
        _player.PlaceAt(back.X, back.Y, 0);
        SnapCamera();
        yield return 0.1f;
        BotCheck(!_player.Ghost && !_s.Inventory.Endless, "back to a survival world");
    }
}
