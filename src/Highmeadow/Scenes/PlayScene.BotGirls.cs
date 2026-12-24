using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot falls in love: asks Vesna out, holds her, goes for a walk and a race with her, travels to the sea with her, spends an evening at hers,
/// finds a letter on the step, asks Hanne out as well without a word about Vesna, has two people to say sorry to and pays
/// more in the bakery for it, and starts to make it good again. Then it tries what Ilse and Vesna give for their quests.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotGirls()
    {
        foreach (var c in Courting.All)
        {
            var wide = c.Asking.Replies.Concat(c.Evenings.SelectMany(e => e.Replies)).Concat(c.Sorry).Where(r => !TalkBox.Fits(r.Label, star: false)).Select(r => r.Label).ToList();
            BotCheck(wide.Count == 0, $"{c.Key}: whatever there is to say to her fits its plaque {string.Join(" / ", wide)}");
        }
        foreach (var c in Journeys.All)
        {
            var wide = c.Trips.SelectMany(t => t.Replies.Select(r => r.Label).Append(t.Title + ", again!")).Where(l => !TalkBox.Fits(l, star: false)).ToList();
            BotCheck(wide.Count == 0, $"{c.Key}: so does all there is to say on a journey {string.Join(" / ", wide)}");
            var none = c.Trips.Where(t => Scenery.Travels.FirstOrDefault(p => p.Name == t.Title) is not { } p || !p.Seasons.Order().SequenceEqual(t.Seasons.Order())).Select(t => t.Title).ToList();
            BotCheck(none.Count == 0, $"{c.Key}: each of her {c.Trips.Length} places has its picture, in the same seasons {string.Join(" / ", none)}");
        }
        SyncVillagers();
        int clock = _s.Clock.Minutes;
        _s.Clock.Minutes = 18 * 60 + 40;   // (the shops are shut)
        if (DevFriend("vesna", 8) is not { } a || DevFriend("hanne", 8) is not { } h)
        {
            BotCheck(false, "found Vesna and Hanne in the village");
            yield break;
        }
        var (v, hanne) = (a.Data, h.Data);
        h.Pos += new Vector2(300, 0);
        void Meet(VillagerActor who)
        {
            who.ComeOut();
            who.Pos = _player.Pos + new Vector2(20, -1);
            TalkTo(who);
        }
        // On through whatever she's saying, until there's something to choose (or it's over).
        IEnumerable<float> Listen(Func<bool> until, float seconds = 30)
        {
            for (float t = 0; t < seconds && !until(); t += 0.15f)
            {
                foreach (var x in BotPress(Keys.E)) yield return x;
                yield return 0.1f;
            }
        }
        IEnumerable<float> Choose(int n)
        {
            foreach (var x in Listen(() => _box.Asking)) yield return x;
            yield return 0.3f;
            foreach (var x in BotPress(Keys.D1 + n)) yield return x;
            for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
        }

        // Asking her: not before she's fond of the farmer, and then with a picture.
        Meet(a);
        yield return 0.3f;
        BotCheck(!OptionsFor(_with!).Any(o => o.Item2 == TalkChoice.AskHer), "there's no asking Vesna out before she's fallen for the farmer");
        EndTalk();
        DevWon(v);
        yield return 0.3f;
        Meet(a);
        BotCheck(OptionsFor(_with!).Any(o => o.Item2 == TalkChoice.AskHer), "there is when she has");
        foreach (var x in BotSay(TalkChoice.AskHer)) yield return x;
        foreach (var x in Listen(() => _chapter != null)) yield return x;
        BotCheck(_chapter != null, "she takes the farmer to a place of her own for it");
        for (float t = 0; t < 40 && _chapter != null; t += 0.2f)
        {
            if (_box.Asking) BotPicture("asking");
            foreach (var x in BotPress(_box.Asking ? Keys.Enter : Keys.E)) yield return x;
            yield return 0.1f;
        }
        BotCheck(Courting.Together(v) && _chapter == null, "and that was a yes");
        yield return 2.2f;
        BotPicture("together");
        yield return 2.5f;
        if (Conversing) EndTalk();
        yield return 3;
        BotPicture("couple");
        yield return 3;

        // The two of them.
        Meet(a);
        foreach (var x in BotSay(TalkChoice.Us)) yield return x;
        yield return 0.5f;
        BotCheck(_tender != null && _box.Sayable.Count >= 4, $"\"Us\" has {_box.Sayable.Count} things to do in it");
        foreach (var x in Choose(0)) yield return x;
        yield return 0.6f;
        BotCheck(_hold != null && Courting.DoneToday(_s, v, "hug"), "she's held for a while");
        BotPicture("hug");
        yield return 2.4f;
        int walk = _box.Sayable.ToList().FindIndex(l => l.Text.Contains("walk"));
        BotCheck(walk >= 0, "and can be asked along");
        foreach (var x in Choose(Math.Max(0, walk))) yield return x;
        foreach (var x in Listen(() => _walk != null, 12)) yield return x;
        BotCheck(_walk?.With == a && !Conversing, $"Vesna comes along ({_mode})");
        float from = _player.Pos.X;
        _botMove = new Vector2(-1, 0);
        yield return 3;
        _botMove = null;
        BotCheck(Math.Abs(_player.Pos.X - from) > 60 && Vector2.Distance(a.Pos, _player.Pos) < 70, $"in the farmer's footsteps ({Vector2.Distance(a.Pos, _player.Pos):0} px behind after {Math.Abs(_player.Pos.X - from):0})");
        BotPicture("walk");
        EndWalk(null);

        // Race you!
        DevFriend("vesna", 8);
        Meet(a);
        bool race = OptionsFor(_with!).Any(o => o.Item2 == TalkChoice.Pastime);
        BotCheck(race, "Vesna wants to race");
        if (race)
        {
            foreach (var x in BotSay(TalkChoice.Pastime)) yield return x;
            foreach (var x in Listen(() => _race != null, 12)) yield return x;
            BotCheck(_race != null, "and they stand at the line");
            yield return CountDown + 0.4f;
            if (_race is { } r) _botMove = new Vector2(Math.Sign(r.Finish.X - _player.Pos.X), 0);
            yield return 2;
            BotPicture("race");
            for (float t = 0; t < 60 && _race != null; t += 0.25f)
            {
                if (_race.Over >= 0) _botMove = null;
                yield return 0.25f;
            }
            _botMove = null;
            BotCheck(_race == null, "somebody won, and it's over");
        }

        // Away for a day, with a photograph to show for it.
        yield return 0.5f;
        DevFriend("vesna", 8);
        _s.Clock.Minutes = 16 * 60;   // (DevFriend makes it morning)
        Meet(a);
        BotCheck(!OptionsFor(_with!).Any(o => o.Item2 == TalkChoice.Travel) && Journeys.WhyNot(_s, v) != null, "in the afternoon it's too late to go travelling");
        EndTalk();
        _s.Clock.Minutes = 10 * 60;
        yield return 0.3f;
        Meet(a);
        BotCheck(OptionsFor(_with!).Any(o => o.Item2 == TalkChoice.Travel), "in the morning it isn't");
        foreach (var x in BotSay(TalkChoice.Travel)) yield return x;
        foreach (var x in Listen(() => _box.Sayable.Count == Journeys.AtATime + 1, 15)) yield return x;
        yield return 0.4f;
        var offers = Journeys.Offers(_s, v);
        BotCheck(_box.Sayable.Count == offers.Count + 1 && offers.Count == Journeys.AtATime, $"she has {_box.Sayable.Count - 1} places to choose from");
        BotPicture("whereto");
        var trip = offers[1];
        int had = _s.Inventory.Count(trip.Gift), left = _s.Clock.Minutes;
        foreach (var x in Choose(1)) yield return x;
        foreach (var x in Listen(() => _chapter != null, 20)) yield return x;
        BotCheck(_chapter?.Trip == trip, $"and off they go: {trip.Title}");
        bool told = false, snapped = false, given = false;
        string? tune = null;
        for (float t = 0; t < 60 && _chapter is { } c; t += 0.2f)
        {
            if (_box.Asking && !told)
            {
                told = true;
                BotCheck(_chapterPic.Ready && Scenery.Every[_chapterPic.Which].Name == trip.Title, "they're in the right picture");
                BotPicture("away");
            }
            if (c.Step == ChapterStep.Photo && !snapped)
            {
                yield return 2.6f;
                snapped = c.Snapped;
                BotPicture("snapshot");
            }
            given |= c.Step == ChapterStep.Gift;
            if (_g.Audio.Setting == "trip:" + trip.Id && _g.Audio.NowPlaying is { } on) tune = on.Name;
            foreach (var x in BotPress(_box.Asking ? Keys.Enter : Keys.E)) yield return x;
            yield return 0.1f;
        }
        BotCheck(told && snapped && given && _chapter == null, $"talked ({told}), had their picture taken ({snapped}), were given something ({given}) and came home");
        if (_g.Audio.Works) BotCheck(tune != null && Highmeadow.Audio.Music.Outings.All.Any(o => o.Name == tune), $"with a tune of its own to it ({tune ?? "none"})");
        BotCheck(Journeys.Seen(v, trip) > 0 && _s.Inventory.Count(trip.Gift) == had + trip.Count, $"with {trip.Count} x {trip.Gift} in the bag");
        BotCheck(_s.Clock.Minutes >= left + Journeys.Away && _s.Clock.Minutes < left + Journeys.Away + 30, $"five hours later ({GameClock.FormatTime(left)} to {GameClock.FormatTime(_s.Clock.Minutes)})");
        yield return 1;
        if (Conversing) EndTalk();
        _s.Clock.Minutes = 10 * 60;
        BotCheck(!Journeys.Can(_s, v) && Journeys.WhyNot(_s, v) != null, $"not again on the same day: \"{Journeys.WhyNot(_s, v)}\"");

        // It's in the album, and can be opened there.
        yield return 0.5f;
        foreach (var x in BotPress(Keys.Tab)) yield return x;
        foreach (var x in WaitForMode(Mode.Backpack, 4)) yield return x;
        yield return 0.6f;
        foreach (var x in BotPress(Keys.D9)) yield return x;
        _backpack.ShowPhoto(trip);
        yield return 2.5f;
        BotPicture("album");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        foreach (var x in WaitForMode(Mode.Photo, 4)) yield return x;
        yield return 2;
        BotCheck(_mode == Mode.Photo && _photo == trip && _photoPic.Ready, $"the photograph is in the album, and opens ({_mode})");
        BotPicture("photograph");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.5f;
        BotCheck(_mode == Mode.Backpack, $"and goes back in ({_mode})");
        foreach (var x in BotPress(Keys.Tab)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 4)) yield return x;
        BotCheck(_mode == Mode.Playing, $"the pack is shut ({_mode})");

        // A word with her from the grass, without getting up.
        yield return 0.5f;
        DevFriend("vesna", 8);
        _player.SitDown();
        yield return 0.3f;
        a.Pos = _player.Pos + new Vector2(30, 2);
        foreach (var x in BotPress(Keys.E)) yield return x;
        for (float t = 0; t < 3 && !_box.Asking; t += 0.2f) yield return 0.2f;
        BotCheck(Conversing && _player.Sitting && _player.Dir == 3, $"she can be talked to sitting down (talking {Conversing}, sitting {_player.Sitting})");
        BotPicture("seated");
        EndTalk();
        yield return 0.8f;
        BotCheck(_player.Sitting && _mode == Mode.Playing && _player.Dir == 0, "and the farmer is still sitting there afterwards");
        a.Pos = _player.Pos + new Vector2(120, 0);
        yield return 0.2f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.3f;
        BotCheck(!_player.Sitting, "and gets up when there's nobody to talk to");

        // An evening at hers.
        yield return 0.5f;
        _s.Clock.Minutes = (Courting.Of(v)!.AtHome.From + Courting.Of(v)!.AtHome.To) / 2;
        BotCheck(Courting.Receives(_s, v), "she's at home in the evening");
        var home = _s.Outdoors.BuildingById(v.HomeId)!;
        a.Pos = TileCenter(new Point(home.DoorFront.X, home.DoorFront.Y));
        _player.PlaceAt(home.DoorFront.X, home.DoorFront.Y + 1, 1);
        SnapCamera();
        yield return 0.2f;
        EnterBuilding(home);
        for (float t = 0; t < 8 && !(_s.World.IsHome && _mode == Mode.Playing && _homeLife.Her != null); t += 0.2f) yield return 0.2f;
        yield return 1;
        BotCheck(_s.World.IsHome && _homeLife.Her != null, "in at her door");
        if (_homeLife.Her is { } her)
        {
            BotPicture("herhome");
            int evenings = v.Bond.Evenings.Count, minutes = _s.Clock.Minutes;
            StandBeside(her.Pos);
            TalkTo(her);
            BotCheck(!OptionsFor(_with!).Any(o => o.Item2 is TalkChoice.Buy or TalkChoice.Sell), "nobody talks shop there");
            foreach (var x in BotSay(TalkChoice.Evening)) yield return x;
            foreach (var x in Listen(() => _box.Asking, 25)) yield return x;
            yield return 0.4f;
            BotCheck(_box.Asking && _player.Sitting, "the two of them are at the table");
            BotPicture("evening");
            foreach (var x in Choose(0)) yield return x;
            foreach (var x in Listen(() => v.Bond.Evenings.Count > evenings, 30)) yield return x;
            BotCheck(v.Bond.Evenings.Count == evenings + 1 && _s.Clock.Minutes >= minutes + 60, $"and it got late ({GameClock.FormatTime(minutes)} to {GameClock.FormatTime(_s.Clock.Minutes)})");
            yield return 1;
            EndTalk();
            if (_player.Sitting) _player.StandUp();
            _s.Clock.Minutes = 19 * 60;
            ExitBuilding();
            for (float t = 0; t < 6 && _s.World.IsInterior; t += 0.2f) yield return 0.2f;
        }
        BotCheck(!_s.World.IsInterior, "and out into the evening again");
        yield return 0.8f;

        // A letter on the step.
        foreach (var m in _monsters) m.Leaving = true;
        _courtToast.Clear();
        v.Bond.Letters.Add(Courting.Of(v)!.Letters[0].Id);
        _post.Enqueue((v, Courting.Of(v)!.Letters[0].Id));
        _postIn = 0;
        foreach (var x in WaitForMode(Mode.Letter, 12)) yield return x;
        BotCheck(_mode == Mode.Letter, $"there's a letter on the step ({_mode})");
        for (float t = 0; t < 10 && _mode == Mode.Letter; t += 0.6f)
        {
            yield return 0.5f;
            foreach (var x in BotPress(Keys.E)) yield return x;
        }
        BotCheck(_mode == Mode.Playing, $"read, and put away ({_mode})");

        // Hanne as well, and not a word about Vesna.
        _s.Clock.Minutes = 19 * 60;
        DevFriend("vesna", 8);
        DevFriend("hanne", 8);
        DevWon(hanne);
        a.Pos = _player.Pos + new Vector2(-60, 0);
        int before = _s.Cost(1000, hanne);
        Meet(h);
        foreach (var x in BotSay(TalkChoice.AskHer)) yield return x;
        yield return 0.5f;
        BotCheck(_box.Sayable.Count == 2 && _box.Sayable[0].Text.Contains("Vesna"), "the farmer is asked what about Vesna");
        foreach (var x in Choose(1)) yield return x;
        foreach (var x in Listen(() => hanne.Bond.Hurt > 0, 15)) yield return x;
        yield return 0.3f;
        BotPicture("out");
        BotCheck(Courting.IsHurt(v) && Courting.IsHurt(hanne) && !Courting.Together(v), "it comes out, and neither of them will have it");
        yield return 1.5f;
        BotPicture("clouds");
        int after = _s.Cost(1000, hanne);
        BotCheck(after > before * 1.3f, $"the bakery is dearer now ({before} before, {after} after)");
        yield return 3;

        // Sorry.
        if (Conversing) EndTalk();
        Meet(h);
        BotCheck(!OptionsFor(_with!).Any(o => o.Item2 is TalkChoice.AskHer or TalkChoice.Us), "nobody asks her out now");
        int hurt = hanne.Bond.Hurt, best = Array.IndexOf(Courting.Of(hanne)!.Sorry, Courting.Of(hanne)!.Sorry.MaxBy(r => r.Points));
        foreach (var x in BotSay(TalkChoice.Sorry)) yield return x;
        yield return 0.4f;
        BotPicture("sorry");
        foreach (var x in Choose(best)) yield return x;
        yield return 0.5f;
        BotCheck(hanne.Bond.Hurt < hurt, $"sorry helps a little ({hurt} to {hanne.Bond.Hurt})");
        foreach (var x in Listen(() => _tender == null, 12)) yield return x;
        EndTalk();
        foreach (var one in new[] { v, hanne }) (one.Bond.Hurt, one.Bond.Since) = (0, 0);
        _wereHurt.Clear();
        _courtToast.Clear();
        yield return 0.3f;

        foreach (var x in BotGirlsGifts()) yield return x;
        _s.Clock.Minutes = clock;
    }

    /// <summary>The eleven bells, the second fiddle, the red boots, the night cloak and the small lighthouse.</summary>
    IEnumerable<float> BotGirlsGifts()
    {
        var look = _s.Look;
        var (cloak, shoes) = (look.Cloak, look.Shoes);
        _s.Clock.Minutes = 23 * 60;
        var layout = _s.Outdoors.Layout;
        // Out on the farm, away from every lamp.
        var farm = _s.Outdoors.Farm;
        int x0 = farm.X + farm.W / 2, y0 = farm.Y + farm.H / 2;
        _player.PlaceAt(x0, y0, 0);
        SnapCamera();
        foreach (var m in _monsters) m.Leaving = true;
        ScanLights();
        yield return 0.3f;
        (_s.Health, _s.Energy) = (_s.MaxHealth, _s.MaxEnergy);
        _s.Inventory.Add(Heirlooms.Bells, 1);
        Monster Bring(MonsterKind kind, Vector2 at)
        {
            var m = MakeMonster(kind, _player.Pos + at, forceChampion: false);
            m.ShowNow();
            m.Summoned = true;
            _monsters.Add(m);
            return m;
        }
        var round = new[] { Bring(MonsterKind.Skeleton, new(46, 0)), Bring(MonsterKind.Gnome, new(-44, 8)), Bring(MonsterKind.Wolf, new(10, 40)) };
        ShakeTheBells();
        yield return 0.4f;
        var stood = round.Select(m => m.Pos).ToArray();
        BotPicture("bells");
        yield return 3;
        BotCheck(round.All(m => m.Dancing > 0) && round.Select((m, i) => Vector2.Distance(m.Pos, stood[i])).Max() < 6 && _s.Health == _s.MaxHealth,
            $"the bells go, and a skeleton, a gnome and a wolf have to dance ({string.Join(", ", round.Select(m => $"{m.Dancing:0.0}"))} s left, {_s.Health}/{_s.MaxHealth} hearts)");
        ShakeTheBells();
        BotCheck(_s.BellsRest > 30, $"and only jingle when they're shaken again ({_s.BellsRest:0} s)");
        foreach (var m in _monsters) m.Leaving = true;
        yield return 1.5f;

        // Under the night cloak nobody sees the farmer until they're close.
        look.Cloak = Heirlooms.Cloak;
        var seeker = Bring(MonsterKind.Skeleton, new(110, 0));
        BotCheck(_s.Unseen && Chase(seeker, _player.Pos) != _player.Pos, "a skeleton looks straight past the night cloak");
        look.Cloak = "";
        BotCheck(Chase(seeker, _player.Pos) == _player.Pos, "but not past a farmer without it");
        look.Cloak = Heirlooms.Cloak;
        seeker.Hit(1, _player.Pos, 10);
        BotCheck(Chase(seeker, _player.Pos) == _player.Pos, "nor when it's just been hit");
        look.Cloak = cloak;
        foreach (var m in _monsters) m.Leaving = true;

        // The lighthouse, and what stays away from it.
        var was = _s.Outdoors.ObjectAt(x0 + 3, y0);
        _s.Outdoors.ObjectAt(x0 + 3, y0) = WorldObject.Placed(Heirlooms.Lighthouse);
        ScanLights();
        BotCheck(_safeLights.Any(l => l.Radius == Heirlooms.LighthouseReach), "everything with teeth goes round the lighthouse");
        yield return 1.2f;
        BotPicture("lighthouse");
        yield return 0.2f;
        _s.Outdoors.ObjectAt(x0 + 3, y0) = was;
        ScanLights();

        // The second fiddle, and a dance in the boots.
        _s.Inventory.Add(Heirlooms.Fiddle, 1);
        _s.Energy = 10;
        DoEmote(Emote.Fiddle);
        yield return 1;
        BotPicture("fiddle");
        yield return 3.6f;
        BotCheck(MakingMusic && !_s.FiddleFresh && _s.Energy >= _s.MaxEnergy - 1, $"the first tune of the day fills you up ({_s.Energy:0} energy)");
        PutAway();
        look.Shoes = Heirlooms.Boots;
        _s.Energy = 40;
        DoEmote(Emote.Dance);
        yield return Heirlooms.DanceSeconds + 0.6f;
        BotCheck(_s.Energy > 42, $"and a dance in the red boots is as good as a rest ({_s.Energy:0} energy)");
        _player.DoEmote(Emote.None);
        look.Shoes = shoes;
        _s.Inventory.Remove(Heirlooms.Bells, 1);
        _s.Inventory.Remove(Heirlooms.Fiddle, 1);
        _s.Brews.Clear();
        yield return 0.3f;
    }
}
