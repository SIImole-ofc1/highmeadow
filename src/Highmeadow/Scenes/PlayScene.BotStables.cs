using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot goes shopping at the horse stand, takes a cat and a dog home, whistles for its horse and rides it: over a fence, into a slime, to its own
/// front door; and the cat gets stroked, and is asked to stay at home.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotStables()
    {
        if (_s.World.IsInterior) yield break;
        _s.Steeds.Clear();
        _s.Pets.Clear();
        _s.Gold = 30000;
        _s.Clock.Minutes = 9 * 60;
        _s.Weather = Weather.Sunny;
        _monsters.Clear();
        var o = _s.Outdoors;
        var home = o.Layout.Villages.FirstOrDefault(v => v.Home);
        var stand = o.Buildings.Where(b => b.Kind == BuildingKind.HorseStand).OrderBy(b => Math.Abs(b.X - o.Layout.CabinDoorX)).FirstOrDefault();
        BotCheck(home != null && stand != null, "there's a horse stand in the village");
        if (stand == null) yield break;

        foreach (var x in BotPress(Keys.LeftAlt)) yield return x;
        BotCheck(_mode == Mode.Playing && _horse == null, "whistling without a horse brings nobody");

        // Shopping: a horse, a garland for it, a cat and a dog.
        _player.PlaceAt(stand.X + 2, stand.Y + stand.H, 1);
        yield return 0.4f;
        BotPicture("stand");
        foreach (var x in BotPress(Keys.E)) yield return x;
        foreach (var x in WaitForMode(Mode.Stables, 3)) yield return x;
        BotCheck(_mode == Mode.Stables && StableWin.Now == StableMenu.Page.Horses, $"E at the stand opens it, with the horses first ({_mode})");
        foreach (var x in BotPress(Keys.Right)) yield return x;
        int purse = _s.Gold;   // (a purse this full has won a prize meanwhile)
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_s.Steeds.Count == 1 && _s.Steeds[0].Coat == Steeds.Coats[1].Id && _s.Gold == purse - Steeds.Coats[1].Price, $"bought the second one ({_s.Steeds.Count}, {_s.Gold}g left)");
        yield return 0.4f;
        BotPicture("bought");
        foreach (var x in BotPress(Keys.E)) yield return x;
        foreach (var x in BotPress(Keys.Right)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_s.Steeds[0].Barding == "barding_garland" && _s.Inventory.Count("barding_garland") == 0, $"a garland, and the horse is wearing it ({_s.Steeds[0].Barding})");
        foreach (var x in BotPress(Keys.E)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        foreach (var x in BotPress(Keys.E)) yield return x;
        foreach (var x in BotPress(Keys.Down)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_s.Pets.Count == 2 && _s.Pets[0].Def.Kind == PetKind.Cat && _s.Pets[1].Def.Kind == PetKind.Dog && _s.Pets.All(p => p.Along), $"a cat and a dog, and both come along ({string.Join(", ", _s.Pets.Select(p => p.Breed))})");
        _s.Gold = 10;
        int had = _s.Pets.Count;
        foreach (var x in BotPress(Keys.Right)) yield return x;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_s.Pets.Count == had && _s.Gold == 10, "no gold, no dog");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        BotCheck(_mode == Mode.Playing, "Esc closes it");

        // Along the road on foot, with the two of them behind.
        int rx = o.Layout.CabinDoorFront.X + 9, ry = o.Layout.RoadAt(rx) + 1;
        _player.PlaceAt(rx, ry, 3);
        yield return 0.5f;
        var from = _player.Pos;
        _botMove = new Vector2(1, 0);
        yield return 1.2f;
        float afoot = Vector2.Distance(from, _player.Pos) / 1.2f;
        _botMove = null;
        yield return 0.8f;
        BotCheck(_pets.Count == 2 && _pets.All(p => Vector2.Distance(p.Pos, _player.Pos) < 60), $"they follow at one's heels ({string.Join(", ", _pets.Select(p => $"{Vector2.Distance(p.Pos, _player.Pos):0}"))})");

        // The whistle, the saddle, and off.
        foreach (var x in BotPress(Keys.LeftAlt)) yield return x;
        BotCheck(_horse is { Coming: true }, "a tap on Alt, and the horse is coming");
        for (float t = 0; t < 6 && _horse is { Coming: true }; t += 0.1f) yield return 0.1f;
        BotCheck(_horse is { Coming: false } && HorseInReach(), "it stops right beside the farmer");
        BotPicture("whistled");
        foreach (var x in BotPress(Keys.LeftAlt)) yield return x;
        yield return 0.3f;
        BotCheck(_player.OnHorse && _horse == null && _s.Mounted != null, "and with another tap one's on it");
        _player.PlaceAt(rx, ry, 3);
        yield return 0.3f;
        from = _player.Pos;
        _botMove = new Vector2(1, 0);
        yield return 1.2f;
        float riding = Vector2.Distance(from, _player.Pos) / 1.2f;
        BotPicture("riding");
        BotCheck(riding > afoot * 1.3f, $"it's a good deal quicker than walking ({riding:0} against {afoot:0} a second)");
        _devGallop = true;
        yield return 0.8f;
        BotPicture("gallop");
        BotCheck(_player.OnHorse && _player.Running && _player.Velocity.Length() > riding, $"at a gallop even more so ({_player.Velocity.Length():0})");

        // Into a slime. (They go home by day, so it's night for a moment.)
        _s.Clock.Minutes = 22 * 60;
        var slime = MakeMonster(MonsterKind.Slime, _player.Pos + new Vector2(260, 0), forceChampion: false);
        _monsters.Add(slime);
        int hp = slime.Hp;
        for (float t = 0; t < 2.5f && slime.Hp == hp; t += 0.05f) yield return 0.05f;
        BotCheck(slime.Hp < hp, $"a slime in the way gets the worst of it ({hp} to {slime.Hp})");
        _monsters.Clear();
        _s.Clock.Minutes = 9 * 60 + 10;
        _botMove = null;
        _devGallop = false;
        yield return 0.6f;
        // (A cuckoo, too, on the way: he calls more than once.)
        var was = _s.Clock.Season;
        _s.Clock.Season = Season.Spring;
        _s.Weather = Weather.Sunny;
        _cuckoo = default;
        _cuckooT = 0;
        int called = CuckoosHeard;
        yield return 3.2f;
        BotCheck(CuckoosHeard >= called + 2, $"a cuckoo calls from the trees ({CuckoosHeard - called} times)");
        _s.Clock.Season = was;
        _botJump = true;
        yield return 0.15f;
        BotCheck(_player.OnHorse && _player.InAir, "it jumps");
        yield return 1;

        // The hoe is no tool for the saddle.
        if (BotSelect("hoe"))
        {
            foreach (var x in BotPress(Keys.C)) yield return x;
            yield return 0.3f;
            BotCheck(!_player.OnHorse && _horse != null, "for the hoe one gets down, and the horse waits");
            foreach (var x in BotPress(Keys.LeftAlt)) yield return x;
            yield return 0.4f;
            if (!_player.OnHorse) foreach (var x in BotPress(Keys.LeftAlt)) yield return x;
            yield return 0.4f;
        }
        BotCheck(_player.OnHorse, "and up again");

        // Home: the horse stays before the door, and the other two come in.
        var cabin = o.FindBuilding(BuildingKind.Cabin)!;
        _player.PlaceAt(cabin.DoorFront.X, cabin.DoorFront.Y, 1);
        yield return 0.2f;
        EnterBuilding(cabin);
        for (float t = 0; t < 6 && !_s.World.IsInterior; t += 0.1f) yield return 0.1f;
        foreach (var x in WaitForMode(Mode.Playing, 5)) yield return x;
        yield return 0.5f;
        BotCheck(_s.World.IsInterior && !_player.OnHorse && _pets.Count == 2, $"indoors on foot, with cat and dog ({_pets.Count})");
        BotPicture("indoors");
        ExitBuilding();
        for (float t = 0; t < 6 && _s.World.IsInterior; t += 0.1f) yield return 0.1f;
        foreach (var x in WaitForMode(Mode.Playing, 5)) yield return x;
        yield return 0.4f;
        BotCheck(_horse != null && Vector2.Distance(_horse.Pos, _player.Pos) < 90, "the horse is where it was left");

        // A stroke for the cat; and then it's asked to stay at home.
        var cat = _s.Pets[0];
        _player.PlaceAt(rx, ry, 3);
        yield return 0.8f;
        if (_pets.Find(p => p.Data == cat) is { } puss)
        {
            puss.Pos = TileCenter(_player.Facing) + new Vector2(0, 4);
            UpdateTarget();
            foreach (var x in BotPress(Keys.E)) yield return x;
            BotCheck(cat.Love == 6 && _s.Counter(FirstPet) == 1, $"the first stroke of the day counts ({cat.Love})");
            yield return 0.3f;
            BotPicture("stroked");
            puss.Pos = TileCenter(_player.Facing) + new Vector2(0, 4);
            foreach (var x in BotPress(Keys.E)) yield return x;
            foreach (var x in WaitForMode(Mode.Stables, 2)) yield return x;
            BotCheck(_mode == Mode.Stables && StableWin.Now == StableMenu.Page.Mine, "E again, and there's the page with all of them");
            BotPicture("yours");
            string name = cat.Name;
            foreach (var x in BotPress(Keys.R)) yield return x;
            BotCheck(cat.Name != name, $"{name} is {cat.Name} now");
            foreach (var x in BotPress(Keys.Enter)) yield return x;
            BotCheck(!cat.Along, "and stays at home");
            foreach (var x in BotPress(Keys.Escape)) yield return x;
            yield return 0.4f;
        }
        _player.PlaceAt(rx + 8, ry, 3);
        yield return 1;
        BotCheck(_pets.Find(p => p.Data == cat) is { } at && Vector2.Distance(at.Pos, TileCenter(new Point(o.Layout.CabinDoorFront.X, o.Layout.CabinDoorFront.Y))) < 130, "round the door, where it belongs");

        // Another farmer's animals: in the saddle with two dogs behind, and then standing beside it.
        var wren = new Farmhand { Id = 77, Name = "Wren", Ready = true, State = new PlayerState { X = _player.Pos.X + 60, Y = _player.Pos.Y, Dir = 3, Horse = "grey,barding_silver", Pets = "dog_pug,dog_husky" } };
        _farmers[wren.Id] = wren;
        UpdateFarmers(0);
        yield return 0.5f;
        BotCheck(wren.Actor.OnHorse && _friendPets.TryGetValue(wren.Id, out var pugs) && pugs.Pets.Count == 2 && !_friendHorses.ContainsKey(wren.Id), "a friend rides by, with two dogs");
        BotPicture("friend");
        var st = wren.State;
        st.Horse = FormattableString.Invariant($"grey,barding_silver,{(int)st.X + 24},{(int)st.Y}");
        st.Pets = null;
        wren.State = st;
        yield return 0.5f;
        BotCheck(!wren.Actor.OnHorse && _friendHorses.TryGetValue(wren.Id, out var grey) && grey.Barding == "barding_silver" && !_friendPets.ContainsKey(wren.Id), "gets down, and the horse stands there");
        _farmers.Remove(wren.Id);
        yield return 0.3f;
        BotCheck(_friendHorses.Count == 0 && _friendPets.Count == 0, "and they're gone with their farmer");

        // And everything's still there after a night's save.
        var back = SaveSystem.FromData(SaveSystem.ToData(_s));
        BotCheck(back.Steeds.Count == 1 && back.Steeds[0].Barding == "barding_garland" && back.Pets.Count == 2 && !back.Pets[0].Along && back.Pets[0].Love == 6, "a save keeps all of them");
        _s.Steeds.Clear();
        _s.Pets.Clear();
        yield return 0.2f;
        BotCheck(_horse == null && _pets.Count == 0, "and without them there's nobody about");
    }
}
