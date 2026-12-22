using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// Baba Yaga's hut out in the marsh: the witch by her cauldron, who sells clothes stitched with
/// spells; green smoke from the crooked chimney, vapour off the brew, wisps drifting round the hut
/// at night, and a thump when the hut sets a foot down. Worn magic clothes glitter now and then.
/// </summary>
public sealed partial class PlayScene
{
    Building? _hut;          // the nearest witch's hut, while outdoors
    WitchActor? _witch;
    float _hutCheck, _hutSmoke, _hutWisp, _magicGlint;
    int _hutLift = -1;

    static readonly Color SpellGreen = new(150, 240, 160);

    void UpdateWitch(float dt)
    {
        _hutCheck -= dt;
        if (_hutCheck <= 0)
        {
            _hutCheck = 1;
            _hut = _s.World.IsInterior ? null : WitchHut.Nearest(_s.Outdoors, _player.Tile.X);
            if (_hut != null && Math.Abs(_hut.X - _player.Tile.X) > 70) _hut = null;
            if (_hut == null) _witch = null;
            else if (_witch?.Hut != _hut) _witch = new WitchActor(_hut);
        }
        UpdateMagicGlint(dt);
        if (_witch == null || _hut == null) return;
        _witch.Update(dt, _player.Pos);

        // Only the hut on screen smokes and glimmers.
        float left = _hut.X * World.Tile, bottom = (_hut.Y + _hut.H) * World.Tile;
        var cam = DrawCam;
        if (left - cam.X > HighmeadowGame.ViewW + 40 || left - cam.X < -140) return;
        float time = _g.Time;
        var (lift, lean, bob) = WorldRenderer.HutPose(_hut.Id, time);
        float hutTop = WorldRenderer.HutBase(bottom, bob) - Sprites.HutH;
        _hutSmoke -= dt;
        if (_hutSmoke <= 0)
        {
            _hutSmoke = 0.32f;
            Parts.Smoke(new Vector2(left + 2 + lean + Sprites.HutChimney.X, hutTop - Sprites.HutRise + Sprites.HutChimney.Y), 0.8f, new Color(120, 210, 140));
            var cp = WorldRenderer.CauldronAt(left, bottom);
            Parts.Mote(cp + new Vector2(6 + Random.Shared.Next(12), 4), SpellGreen, rising: true);
        }
        // At night, wisps drift about the hut.
        _hutWisp -= dt;
        if (_hutWisp <= 0 && DayLight.At(_s.Clock.SolarHour, _s.Weather).Night > 0.3f)
        {
            _hutWisp = 0.25f;
            var at = new Vector2(left + Random.Shared.Next(-20, 110), bottom - Random.Shared.Next(0, 90));
            Parts.Mote(at, Random.Shared.Next(3) == 0 ? new Color(190, 150, 240) : SpellGreen, rising: true);
        }
        // A foot coming down: a thump and a puff of marsh dust.
        if (_hutLift >= 0 && lift < 0)
        {
            var foot = new Vector2(left + 2 + Sprites.HutLegX[_hutLift], bottom - 4);
            Parts.Puff(foot, 4, 6, new Color(170, 160, 130), 14, vary: true);
            if (Vector2.Distance(foot, _player.Pos) < 200) Sfx("land", 0.25f, 0.2f);
        }
        _hutLift = lift;
    }

    /// <summary>Magic clothes being worn give off a glint now and then, in their own colour.</summary>
    void UpdateMagicGlint(float dt)
    {
        _magicGlint -= dt;
        if (_magicGlint > 0 || _player.Swimming) return;
        _magicGlint = 0.45f;
        var worn = Enum.GetValues<ClothingSlot>().Select(slot => ClothingDb.Get(_s.Look.Worn(slot))).Where(c => c is { Magic: true }).ToList();
        if (worn.Count == 0) return;
        var c = worn[Random.Shared.Next(worn.Count)]!;
        float y = c.Slot switch
        {
            ClothingSlot.Hat => 22, ClothingSlot.Glasses => 18, ClothingSlot.Neck => 14,
            ClothingSlot.Top or ClothingSlot.Cloak or ClothingSlot.Back => 14, ClothingSlot.Wrist => 10, ClothingSlot.Bottom => 8, _ => 2,
        };
        var trim = new Color((byte)(c.Trim >> 16), (byte)(c.Trim >> 8), (byte)c.Trim);
        Parts.Sparkle(_player.Pos + new Vector2(Random.Shared.Next(-6, 7), -y - _player.Z), trim);
        // The Feather Mantle sheds a feather as it glides (and the dragonfly wings shimmer).
        if (_player.Gliding) Parts.Mote(_player.Pos - new Vector2(Random.Shared.Next(-6, 7), 18 + _player.Z), new Color(240, 236, 226), rising: false);
    }

    bool WitchInReach(Vector2 aim) => _witch != null && !_s.World.IsInterior && (_witch.InReach(_player.Pos) || (_mouseAim && _witch.InReach(aim)));

    void OpenWitchShop()
    {
        if (_hut == null) return;
        _shop.OpenWitch(_s, _hut, FaceOf(Portraits.Witch));
        _mode = Mode.Shop;
        Sfx("bloom", 0.5f);
        _s.Bump("witch_visits");
    }

    /// <summary>
    /// For screenshots: "witch" stands in front of the nearest hut (by day), "witchnight" the same at
    /// night, and "witchshop" opens her shop. A screenshot never saves.
    /// </summary>
    void DevWitch(string menu)
    {
        var hut = WitchHut.Nearest(_s.Outdoors, _player.Tile.X);
        if (hut == null) return;
        if (menu == "witchnight") _s.Clock.Minutes = 22 * 60;
        else _s.Clock.Minutes = 11 * 60;
        _player.PlaceAt(hut.X + 2, hut.Y + hut.H + 3, 1);
        SnapCamera();
        _view.Ambient.Reset(_cam);
        _hutCheck = 0;
        UpdateWitch(0.01f);
        if (menu == "witchshop")
        {
            _s.Gold = Math.Max(_s.Gold, 9000);
            OpenWitchShop();
        }
    }
}
