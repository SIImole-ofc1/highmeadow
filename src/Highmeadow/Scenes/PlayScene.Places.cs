using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Names for the parts of the valley. Walking into a village, a wood or the highlands makes its name
/// grow up out of the ground for a moment (see <see cref="PlaceTitle"/>), and going through a door shows where it leads while the place loads.
/// </summary>
public sealed partial class PlayScene
{
    string? _placeName;
    string? _shownPlace;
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
        UpdatePlaceTitle(dt);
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
        _placeT = 0;
        _placeTitle.Show(now, SubtitleFor(now), LookOf(now, _player.Tile.X));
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

    /// <summary>What grows up round the name of a place.</summary>
    PlaceArt.Look LookOf(string place, int x)
    {
        var w = _s.Outdoors;
        int season = (int)_s.Clock.Season, seed = Seeds.Mix(_s.Seed, x / 60, 77) % 1000;
        bool night = _s.Clock.IsNight;
        if (w.Layout.Villages.FirstOrDefault(v => v.Name == place) is { } v)
            return new(PlaceArt.Land.Village, season, night, v.Region, v.Houses.Count <= 1, v.X & 1023);
        var land = place == "Home" ? PlaceArt.Land.Home : place == "Your land" ? PlaceArt.Land.Fields : place == WitchHut.Name ? PlaceArt.Land.Hut : w.Layout.BiomeAt(x) switch
        {
            Biome.PineForest => PlaceArt.Land.Pines, Biome.BirchGrove => PlaceArt.Land.Birches, Biome.OakWood => PlaceArt.Land.Oaks, Biome.Lakeland => PlaceArt.Land.Lake,
            Biome.Highlands => PlaceArt.Land.Highlands, Biome.Quarry => PlaceArt.Land.Quarry, Biome.Flowerfield => PlaceArt.Land.Flowers, Biome.Marsh => PlaceArt.Land.Marsh,
            Biome.MapleWood => PlaceArt.Land.Maples, Biome.BlossomGrove => PlaceArt.Land.Blossom, _ => PlaceArt.Land.Meadow,
        };
        return new(land, season, night, Seed: seed);
    }

    readonly PlaceTitle _placeTitle = new();

    /// <summary>The name of a place: not over a boss's name, and not while the farmer's new level or a friend's banner comes down there.</summary>
    void UpdatePlaceTitle(float dt)
    {
        if (_s.World.IsInterior || _bossBar > 0.05f || _mode is not (Mode.Playing or Mode.Chat)) { if (_placeTitle.Busy) _placeTitle.Drop(); return; }
        _placeTitle.Update(dt, _heartToast.Busy || _levelUp.Busy || _shopNews.Busy || _enterFade > 0, (n, v) => Sfx(n, v));
    }

    void DrawPlaceName(SpriteBatch sb)
    {
        if (!_s.World.IsInterior) _placeTitle.Draw(sb, _g.Time);
    }

    /// <summary>
    /// For a picture: "place" shows the name of where the farmer stands, "place:LAND[:SECONDS]" one of the kinds of land or
    /// "village0" to "village6" ("cottage0" for a single house), so far into it.
    /// </summary>
    void DevPlace(string menu)
    {
        var words = menu.Split(':');
        float t = words.Length > 2 && float.TryParse(words[2], System.Globalization.CultureInfo.InvariantCulture, out float at) ? at : 2.2f;
        string kind = words.Length > 1 ? words[1] : "", name = CurrentPlace() ?? "Home";
        var look = LookOf(name, _player.Tile.X);
        if (kind.StartsWith("village") || kind.StartsWith("cottage"))
        {
            int region = kind[^1] is >= '0' and <= '6' ? kind[^1] - '0' : 0;
            name = HouseStyles.NamesOf(region)[2];
            look = look with { Land = PlaceArt.Land.Village, Region = region, Lone = kind[0] == 'c' };
            _placeTitle.Show(name, $"{(HouseStyles.Regions[region][0] is 'A' or 'E' or 'I' or 'O' or 'U' ? "An" : "A")} {HouseStyles.Regions[region]} {(look.Lone ? "cottage" : "village")}", look);
        }
        else
        {
            if (Enum.TryParse<PlaceArt.Land>(kind, true, out var land)) (look, name) = (look with { Land = land }, land == PlaceArt.Land.Highlands ? "The highlands" : land.ToString());
            _placeTitle.Show(name, SubtitleFor(name), look);
        }
        _shownPlace = _placeName = CurrentPlace();
        _placeTitle.DevAt(t);
    }
}
