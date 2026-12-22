using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>
    /// The bot calls on Baba Yaga: finds her hut, sees it shift on its chicken legs, opens her shop,
    /// buys the Mire-Walker Boots and walks out over deep water in them, glides in the Feather Mantle
    /// and checks the Ember Robe makes the fire whirl hit harder.
    /// </summary>
    IEnumerable<float> BotWitch()
    {
        if (_s.World.IsInterior) yield break;
        var hut = WitchHut.Nearest(_s.Outdoors, _player.Tile.X);
        BotCheck(hut != null, "found Baba Yaga's hut out in the valley");
        if (hut == null) yield break;
        var back = _player.Tile;
        var look = _s.Look.Clone();
        var (sx, sy) = WitchHut.Spot(hut);
        _player.PlaceAt(sx, sy + 1, 1);
        SnapCamera();
        _hutCheck = 0;
        for (float waited = 0; waited < 3 && !(_witch != null && _actors.Contains(_witch)); waited += 0.1f) yield return 0.1f;
        BotCheck(_witch != null && _actors.Contains(_witch), "Baba Yaga stands by her cauldron");
        BotCheck(CurrentPlace() == WitchHut.Name, $"the place there is called {WitchHut.Name}");
        bool lifted = false;
        for (float t = 0; t < 9; t += 0.25f) lifted |= WorldRenderer.HutPose(hut.Id, t).Lift >= 0;
        BotCheck(lifted, "the hut lifts one chicken leg and then the other");
        BotCheck(_s.World.IsSolid(hut.X + 1, hut.Y), "the hut's feet stand solid");

        // The first meeting: a close-up of her, talking, then her shop. A slime right beside the farmer
        // waits the whole time: the game holds still while she talks.
        var slime = MakeMonster(MonsterKind.Slime, _player.Pos + new Vector2(14, 2), forceChampion: false);
        slime.ShowNow();
        _monsters.Add(slime);
        int hp = _s.Health;
        BotCheck(Interact() && _mode == Mode.Cutscene && _with?.Who.Name == WitchHut.Witch, "meeting Baba Yaga starts her introduction");
        var slimeAt = slime.Pos;
        var moods = new HashSet<Mood>();
        for (int i = 0; i < 20; i++)
        {
            moods.Add(_box.Mood);
            yield return 0.08f;
        }
        BotCheck(WorldShader.CutZoom > 1.9f, $"the camera closed in on her (x{WorldShader.CutZoom:0.00})");
        BotCheck(_box.Shown.Length > 10, $"she speaks: \"{_box.Shown}\"");
        BotCheck(moods.Contains(Mood.Laugh), $"and her face goes with it ({string.Join(", ", moods)})");
        BotCheck(slime.Pos == slimeAt && _s.Health == hp, $"the slime beside the farmer froze and did no harm while she did (health {hp} -> {_s.Health})");
        _monsters.Remove(slime);
        foreach (var x in BotHearOut()) yield return x;
        BotCheck(_mode == Mode.Villager && WorldShader.CutZoom > 1.9f, $"she's said it all, the camera stays with her and there are things to do ({_mode}, x{WorldShader.CutZoom:0.00})");
        Choose(_with!, TalkChoice.Chat);
        yield return 0.6f;
        BotCheck(_talk != null && _box.Asking && _box.Sayable.Count > 3, $"there are {_box.Sayable.Count - 1} things to say to her");
        foreach (var x in BotPress(Microsoft.Xna.Framework.Input.Keys.Enter)) yield return x;
        for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
        foreach (var x in BotHearOut()) yield return x;
        BotCheck(_mode == Mode.Villager && _box.Shown.Length > 10 && _s.Somebody("witch")!.Bond.Told.Count == 1, $"and she answers: \"{_box.Shown}\"");
        _g.Input.Script = null;
        EndTopics();
        Choose(_with!, TalkChoice.Buy);
        yield return 0.3f;
        BotCheck(_mode == Mode.Shop && WorldShader.CutZoom > 1.9f, $"her shop opened with her still up close ({_mode}, x{WorldShader.CutZoom:0.00})");
        BackFromShop(false);
        yield return 0.1f;
        EndTalk();
        yield return 0.8f;
        BotCheck(_mode == Mode.Playing && WorldShader.CutZoom <= 1.001f, $"goodbye, and the camera eased back ({_mode}, x{WorldShader.CutZoom:0.000})");
        BotCheck(Interact() && _mode == Mode.Villager, "the next time she has a word of greeting");
        yield return 0.9f;
        BotCheck(WorldShader.CutZoom > 1.9f, $"and the camera closes in on her every time (x{WorldShader.CutZoom:0.00})");
        foreach (var x in BotHearOut()) yield return x;
        Choose(_with!, TalkChoice.Buy);
        BotCheck(_mode == Mode.Shop, "and then her shop");
        _s.Gold += 5000;
        int gold = _s.Gold;
        _s.Buy("mire_boots", 1, _ev);
        BotCheck(_s.OwnedClothes.Contains("mire_boots") && _s.Gold == gold - _s.Cost(3600), "bought the Mire-Walker Boots");
        EndTalk();
        yield return 0.1f;

        // Out onto deep water in the boots: standing on it, not swimming.
        _s.Wear("mire_boots", _ev);
        yield return 0.1f;
        BotCheck(_player.WaterWalk, "the boots let the farmer walk on water");
        var w = _s.World;
        Point? deep = null;
        for (int r = 1; r < 120 && deep == null; r++)
            for (int dy = -r; dy <= r && deep == null; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = sx + dx, y = sy + dy;
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && w.IsDeep(x, y) && w.IsDeep(x - 1, y) && w.IsDeep(x - 2, y)) { deep = new Point(x, y); break; }
                }
        BotCheck(deep != null, "found deep water to walk out on");
        if (deep is { } dp)
        {
            _player.PlaceAt(dp.X, dp.Y, 2);
            yield return 0.3f;
            BotCheck(_player.OnWater && !_player.Swimming && !_player.Wading, "standing on deep water in the Mire-Walker Boots");
            var at = _player.Pos;
            _botMove = new Vector2(-1, 0);
            yield return 0.3f;
            _botMove = null;
            BotCheck(_player.Pos.X < at.X - 8 && !_player.Swimming, $"walked {at.X - _player.Pos.X:0} px across the water without sinking");
            _s.Look.Shoes = look.Shoes;
            yield return 0.15f;
            BotCheck(!_player.WaterWalk && (_player.Swimming || _player.Wading), "without the boots the farmer is back in the water");
        }

        // The Feather Mantle: a high jump and a slow glide down.
        _player.PlaceAt(sx, sy + 2, 0);
        _s.OwnedClothes.Add("feather_mantle");
        _s.Look.Cloak = "feather_mantle";
        yield return 0.1f;
        BotCheck(_player.Glide && _player.JumpBoost > 1.5f, $"the mantle lifts a jump x{_player.JumpBoost:0.0}");
        _player.Jump();
        bool glided = false;
        for (float t = 0; t < 0.9f; t += 0.05f)
        {
            glided |= _player.Gliding;
            yield return 0.05f;
        }
        BotCheck(glided && _player.InAir, "glided slowly down on the Feather Mantle, still aloft after 0.9 s");
        _s.Look.Cloak = look.Cloak;
        for (float t = 0; t < 3 && _player.InAir; t += 0.05f) yield return 0.05f;

        // The Ember Robe: the fire whirl burns twice as hot.
        int plain = SpinDamage();
        _s.Look.Top = "ember_robe";
        BotCheck(SpinDamage() >= plain * 2 && _s.Gear(Boost.FireWard) >= 1, $"the Ember Robe: fire whirl {plain} -> {SpinDamage()}, fireproof");
        _s.Look = look;
        _player.PlaceAt(back.X, back.Y, 0);
        SnapCamera();
        yield return 0.2f;
    }
}
