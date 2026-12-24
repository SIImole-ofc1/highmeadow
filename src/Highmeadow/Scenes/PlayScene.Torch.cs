using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The torch box. With torches in it, the farmer lights one in their other hand at dusk (and down
/// in castles and crypts) and puts it away at dawn; T raises or lowers it by hand until the light
/// next turns. G sets one down where you aim. Torches picked on the hotbar are held lit too.
/// </summary>
public sealed partial class PlayScene
{
    float _emberT;
    bool? _torchOverride;
    bool _torchDarkWas;

    /// <summary>Dark enough to want a torch: night outdoors, or any hour down in a castle or crypt.</summary>
    bool TorchDark => _s.World.IsDungeon || !_s.World.IsInterior && DayLight.At(_s.Clock.SolarHour, _s.Weather).Night > 0.3f;

    /// <summary>Sets one down where you're aiming, to light the way back.</summary>
    void SetTorchDown()
    {
        _s.PlaceTorch(_target.X, _target.Y, _ev);
        HandleEvents();
    }

    void UpdateTorch(float dt)
    {
        bool dark = TorchDark;
        if (dark != _torchDarkWas)
        {
            // Dusk, dawn or a door: back to lighting it by itself.
            _torchOverride = null;
            _torchDarkWas = dark;
        }
        bool was = _player.TorchLit;
        bool boxed = _s.Inventory.Torch != null;
        if (_mode == Mode.Playing && (In.Pressed(Keys.T) || In.Pressed(PadMap.TorchKey)))
        {
            if (boxed) _torchOverride = !was;
            else
            {
                _hud.Notice("Your torch box is empty. Torches are made by hand from wood and fiber.");
                Sfx("fail", 0.5f);
            }
        }
        if (_mode == Mode.Playing && In.Pressed(Keys.G))
        {
            SetTorchDown();
            boxed = _s.Inventory.Torch != null;
        }
        // Lit by itself in the dark while the torch box has torches, or held up when picked on the hotbar.
        bool picked = _s.SelectedItem?.Id == Inventory.TorchId;
        _player.TorchLit = !_player.Swimming && (picked || boxed && (_torchOverride ?? dark));
        _hud.TorchLit = _player.TorchLit;
        _player.Carrying = _s.SelectedItem is { IsTool: true } or { Id: "roasting_stick" or "beer" } || _s.SelectedItem is { } m && (Minstrel.Of(m.Id) != null || Minstrel.IsHorn(m.Id)) ? _s.SelectedItem.Id : null;
        if (_player.TorchLit != was && _mode == Mode.Playing) Sfx(_player.TorchLit ? "fire" : "swing", 0.4f, 0.1f);

        if (_player.TorchShown && _player.Doorway == null)
        {
            _emberT -= dt;
            if (_emberT <= 0)
            {
                _emberT = Rand(0.12f, 0.45f);
                Parts.Ember(_player.TorchFlame - new Microsoft.Xna.Framework.Vector2(0, 3));
            }
        }
    }
}
