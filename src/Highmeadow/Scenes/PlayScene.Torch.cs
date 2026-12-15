using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The carried torch. With torches in the torch slot, the farmer lights one in their other hand
/// at dusk and puts it away at dawn; T raises or lowers it by hand until the light next turns.
/// </summary>
public sealed partial class PlayScene
{
    bool? _torchOverride;
    bool _torchDarkWas;
    float _emberT;

    /// <summary>Dark enough to want a torch: night outdoors, or any hour down in a castle or crypt.</summary>
    bool TorchDark => _s.World.IsDungeon || !_s.World.IsInterior && DayLight.At(_s.Clock.SolarHour, _s.Weather).Night > 0.3f;

    void UpdateTorch(float dt)
    {
        bool dark = TorchDark;
        if (dark != _torchDarkWas)
        {
            // Dusk, dawn or a door: back to lighting it by itself.
            _torchOverride = null;
            _torchDarkWas = dark;
        }
        bool has = _s.Inventory.Torch != null;
        bool was = _player.TorchLit;
        if (_mode == Mode.Playing && In.Pressed(Keys.T))
        {
            if (has) _torchOverride = !was;
            else
            {
                _hud.Notice("Your torch slot is empty. Torches are made by hand from wood and fiber.");
                Sfx("fail", 0.5f);
            }
        }
        if (_mode == Mode.Playing && In.Pressed(Keys.G))
        {
            // Set one down where you're aiming, to light the way back.
            _s.PlaceTorch(_target.X, _target.Y, _ev);
            HandleEvents();
            has = _s.Inventory.Torch != null;
        }
        _player.TorchLit = has && (_torchOverride ?? dark);
        _hud.TorchLit = _player.TorchLit;
        _player.Carrying = _s.SelectedItem is { IsTool: true } tool ? tool.Id : null;
        if (_player.TorchLit != was && _mode == Mode.Playing) Sfx(_player.TorchLit ? "fire" : "swing", 0.4f, 0.1f);

        if (_player.TorchShown)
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
