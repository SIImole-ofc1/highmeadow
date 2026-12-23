using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>The action wheel: hold the right mouse button, point at a choice, let go.</summary>
public sealed partial class PlayScene
{
    readonly ActionWheel _wheel = new();
    Point _wheelTarget;   // the tile under the pointer when the wheel opened, for "Interact"

    void OpenWheel()
    {
        _wheelTarget = _target;
        _wheel.Open(In.Mouse.ToVector2(), _s.Favourites, _player.Sitting);
        _mode = Mode.Wheel;
        Sfx("open", 0.35f);
    }

    void UpdateWheel(float dt)
    {
        Idle(dt);
        _s.Clock.Advance(dt * 0.25f); // the valley slows down while you choose
        if (_wheel.Update(dt, In, (n, v) => Sfx(n, v)) is not { } pick) return;
        if (pick.Act == ActionWheel.Act.Emotes)
        {
            _wheel.OpenEmotes();
            Sfx("open", 0.3f);
            return;
        }
        bool pages = _wheel.OnPages;
        _mode = Mode.Playing;
        _useLocked = true;      // the click that chose shouldn't also swing a tool
        _interactUsed = true;
        if (pages) DoPage(pick.Act);
        else DoWheel(pick.Act, pick.Item);
    }

    void DoWheel(ActionWheel.Act act, string? item)
    {
        var near = _s.StationsNear(_player.Tile.X, _player.Tile.Y);
        switch (act)
        {
            case ActionWheel.Act.Interact:
                if (_player.Sitting) _player.StandUp();
                _target = _wheelTarget;
                if (Reach(_target, _player.Tile) > GameState.Reach || !Interact())
                {
                    Sfx("fail", 0.4f);
                    _hud.Notice("There's nothing to do there.", 1.6f);
                }
                break;
            case ActionWheel.Act.Bag: OpenBackpack(Backpack.Tab.Bag, near); break;
            case ActionWheel.Act.Craft: OpenBackpack(Backpack.Tab.Craft, near); break;
            case ActionWheel.Act.Build: OpenBackpack(Backpack.Tab.Build, near); break;
            case ActionWheel.Act.Clothes: OpenBackpack(Backpack.Tab.Clothes, near); break;
            case ActionWheel.Act.Sit:
                if (_player.Sitting) _player.StandUp();
                else _player.SitDown();
                break;
            case ActionWheel.Act.Wave: WaveHello(); break;
            case ActionWheel.Act.Emote: DoEmote(_wheel.Picked); break;
            case ActionWheel.Act.Menu: OpenPause(); break;
            case ActionWheel.Act.Item when item != null: SelectFavourite(item); break;
        }
    }

    /// <summary>Puts a starred item in the farmer's hands: selects it on the hotbar, or swaps it there from the bag.</summary>
    void SelectFavourite(string id)
    {
        var inv = _s.Inventory;
        int at = Array.FindIndex(inv.Slots, st => st?.Id == id);
        if (at < 0)
        {
            Sfx("fail", 0.5f);
            _hud.Notice($"You don't have any {ItemDb.Get(id).Name}.", 2f);
            return;
        }
        if (at < Inventory.HotbarSize) inv.Selected = at;
        else inv.Swap(at, inv.Selected);
        Sfx("select", 0.5f);
    }
}
