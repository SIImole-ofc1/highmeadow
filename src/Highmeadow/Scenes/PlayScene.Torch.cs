using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// Torches: ordinary things in the bag. Pick them on the hotbar and the farmer holds one up, lit;
/// use one (or press G) to set it down where you aim. Nothing lights by itself.
/// </summary>
public sealed partial class PlayScene
{
    float _emberT;

    /// <summary>Dark enough to want a torch: night outdoors, or any hour down in a castle or crypt.</summary>
    bool TorchDark => _s.World.IsDungeon || !_s.World.IsInterior && DayLight.At(_s.Clock.SolarHour, _s.Weather).Night > 0.3f;

    void UpdateTorch(float dt)
    {
        bool was = _player.TorchLit;
        if (_mode == Mode.Playing && In.Pressed(Keys.G))
        {
            // Set one down where you're aiming, to light the way back.
            _s.PlaceTorch(_target.X, _target.Y, _ev);
            HandleEvents();
        }
        // Held up and lit only while torches are the thing picked on the hotbar.
        _player.TorchLit = _s.SelectedItem?.Id == Inventory.TorchId && !_player.Swimming;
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
