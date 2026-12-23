using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Names for the parts of the valley. Walking into a village, a wood or the highlands shows its
/// name for a moment, and going through a door shows where it leads while the place loads.
/// </summary>
public sealed partial class PlayScene
{
    string? _placeName;
    string? _shownPlace;
    string? _shownSub;   // "A German village", under the name
    float _placeT, _placeCheck;

    /// <summary>The name of the place at a tile outdoors: home, a village, or the kind of land.</summary>
    string PlaceAt(int x, int y)
    {
        var w = _s.Outdoors;
        var layout = w.Layout;
        if (layout.Owns(x, y) && Math.Abs(x - layout.CabinDoorX) < 40) return "Home";
        foreach (var v in layout.Villages)
            if (Math.Abs(x - v.X) < (v.Houses.Count > 1 ? 22 : 8)) return v.Name;
        if (layout.Owns(x, y)) return "Your land";
        if (_hut is { } hut && Math.Abs(x - (hut.X + WitchHut.W / 2)) < 12 && Math.Abs(y - hut.Y) < 12) return WitchHut.Name;
        return layout.BiomeAt(x) switch
        {
            Biome.PineForest => "Pine forest",
            Biome.BirchGrove => "Birch grove",
            Biome.OakWood => "Old oak wood",
            Biome.Lakeland => "Lakeland",
            Biome.Highlands => "The highlands",
            Biome.Quarry => "The quarry",
            Biome.Flowerfield => "Flower fields",
            Biome.Marsh => "The marsh",
            Biome.MapleWood => "Maple wood",
            Biome.BlossomGrove => "Blossom grove",
            _ => "Open meadow",
        };
    }

    string? CurrentPlace() => _s.World.IsInterior ? null : PlaceAt(_player.Tile.X, _player.Tile.Y);

    /// <summary>What kind of village a place is, for the line under its name.</summary>
    string? SubtitleFor(string place) =>
        place == WitchHut.Name ? "Where the witch of the marsh lives"
        : _s.Outdoors.Layout.Villages.FirstOrDefault(v => v.Name == place) is { } v ? HouseStyles.Describe(v) : null;

    /// <summary>Checks a few times a second whether the farmer has walked somewhere new.</summary>
    void UpdatePlaceName(float dt)
    {
        _placeT += dt;
        _placeCheck -= dt;
        if (_placeCheck > 0 || _mode != Mode.Playing) return;
        _placeCheck = 0.4f;
        if (!_s.World.IsInterior)
        {
            _s.Visited.Add(Achievements.PlaceKey(_s.Outdoors.Layout, _player.Tile.X));
            TellQuestsWhere();
        }
        var now = CurrentPlace();
        if (now == null || now == _placeName) return;
        _placeName = now;
        // Not on the very first look around, and not when stepping back and forth over a border.
        if (_shownPlace == null)
        {
            _shownPlace = now;
            _placeT = 99;
            return;
        }
        if (now == _shownPlace && _placeT < 8) return;
        _shownPlace = now;
        _shownSub = SubtitleFor(now);
        _placeT = 0;
    }

    /// <summary>For the quests that want somebody to go and look: what land this is, and whose village.</summary>
    void TellQuestsWhere()
    {
        var layout = _s.Outdoors.Layout;
        int x = _player.Tile.X;
        var land = layout.BiomeAt(x);
        _s.Signal("lands", 1, land.ToString());
        _s.Signal("land:" + land);
        if (land is Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood) _s.Signal("woods", 1, land.ToString());
        if (Achievements.PlaceKey(layout, x) is var key && key.StartsWith("village:") && key["village:".Length..] is var name 
            && layout.Villages.FirstOrDefault(v => v.Home)?.Name != name) _s.Signal("village", 1, name);
    }

    void DrawPlaceName(SpriteBatch sb)
    {
        if (_shownPlace == null || _placeT > 3.2f || _s.World.IsInterior) return;
        float a = Math.Min(1, _placeT * 3) * Math.Min(1, (3.2f - _placeT) * 2);
        var f = Gfx.Font;
        int w = HighmeadowGame.ViewW;
        float y = 34 - (1 - Math.Min(1, _placeT * 3)) * 4;
        int tw = f.Measure(_shownPlace) * 2;
        sb.Draw(Gfx.Glow, new Rectangle(w / 2 - tw / 2 - 30, (int)y - 10, tw + 60, 34), Color.Black * (0.35f * a));
        f.DrawCentered(sb, _shownPlace, new Vector2(w / 2f + 1, y + 1), Hex(0x2A1E22) * (0.7f * a), 2);
        f.DrawCentered(sb, _shownPlace, new Vector2(w / 2f, y), Hex(0xFFF3D6) * a, 2);
        // A thin flourish under the name.
        int lw = (int)((tw + 16) * Math.Min(1, _placeT * 2));
        sb.Fill(w / 2 - lw / 2, y + 17, lw, 1, Hex(0xE8B83E) * (0.8f * a));
        if (_shownSub != null)
        {
            f.DrawCentered(sb, _shownSub, new Vector2(w / 2f + 1, y + 21), Hex(0x2A1E22) * (0.7f * a));
            f.DrawCentered(sb, _shownSub, new Vector2(w / 2f, y + 20), Hex(0xE8DCC0) * a);
        }
    }
}
