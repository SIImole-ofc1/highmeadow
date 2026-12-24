using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot makes music: on the run and on the ground, a song by its first notes and through to its end, a song learned from a
/// friend, and every horn there is.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotNotes(params int[] keys)
    {
        foreach (int k in keys)
            foreach (var x in BotPress(k == 10 ? Keys.D0 : Keys.D0 + k)) yield return x;
    }

    IEnumerable<float> BotMusic()
    {
        if (_s.World.IsInterior) yield break;
        var bag = _s.Inventory.Slots.ToArray();
        int selected = _s.Inventory.Selected;
        var from = _player.Tile;
        var w = _s.World;
        _s.Clock.Minutes = 11 * 60;
        var saved = Enumerable.Range(from.X - 1, 12).Where(x => w.InBounds(x, from.Y)).Select(x => (X: x, Was: w.ObjectAt(x, from.Y))).ToList();
        foreach (var (x, _) in saved) if (w.ObjectAt(x, from.Y).Type != ObjType.Placed) w.ObjectAt(x, from.Y) = default;

        // Each instrument is taken up with C, and sounds.
        for (int i = 0; i < _s.Inventory.Slots.Length; i++) _s.Inventory.Slots[i] = null;
        int sounded = 0, heard = 0;
        foreach (var on in Minstrel.Instruments)
        {
            _s.Inventory.Slots[0] = new ItemStack(on.Id, 1);
            _s.Inventory.Selected = 0;
            yield return 0.35f;
            foreach (var x in BotPress(Keys.C)) yield return x;
            if (_player.Plays != on.Id) { BotCheck(false, $"took up the {on.Name}"); continue; }
            sounded++;
            for (int t = 0; t < 240 && _g.Audio.Works && !_g.Audio.Band.Ready(on); t++) yield return 0.05f;
            _player.Dir = 3;
            foreach (var x in BotNotes(1, 3)) yield return x;
            if (!_g.Audio.Works || _g.Audio.Band.Sounding > 0) heard++;
            else BotCheck(false, $"the {on.Name} is heard");
            BotPicture("play_" + on.Id);
            yield return 0.05f;
            foreach (var x in BotPress(Keys.E)) yield return x;
            if (MakingMusic) BotCheck(false, $"put the {on.Name} away again");
        }
        BotCheck(sounded == Minstrel.Instruments.Length, $"{sounded} instruments can be taken up and put away");
        BotCheck(heard == sounded && _s.Counter(Achievements.InstrumentsPlayed) >= sounded, $"and each has notes of its own ({heard})");

        // On the run: the feet go on, the toolbar stays where it is, and the notes come all the same.
        _s.Inventory.Slots[0] = new ItemStack("wooden_flute", 1);
        _s.Inventory.Slots[4] = new ItemStack("bread", 1);
        _player.PlaceAt(from.X, from.Y, 3);
        SnapCamera();
        yield return 0.4f;
        foreach (var x in BotPress(Keys.C)) yield return x;
        float x1 = _player.Pos.X;
        _botMove = new Vector2(1, 0);
        foreach (var x in BotNotes(5, 2)) yield return x;
        BotPicture("music_on_the_run");
        yield return 0.4f;
        BotCheck(MakingMusic && _player.Pos.X > x1 + 25 && _notesPlayed == 2 && _s.Inventory.Selected == 0, $"plays on the run ({_player.Pos.X - x1:0} pixels, {_notesPlayed} notes)");
        _botJump = true;
        yield return 0.12f;
        BotCheck(MakingMusic && _player.InAir, "and in the middle of a jump");
        _botMove = null;
        yield return 0.6f;

        // Sitting down: it's taken up without getting to one's feet, and played there.
        PutAway();
        _player.SitDown();
        yield return 0.45f;
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotCheck(MakingMusic && _player.Sitting, "takes the flute up sitting in the grass");
        var song = Minstrel.SongOf("nobody")!;
        yield return 0.2f;
        foreach (var x in BotNotes(song.Opening)) yield return x;
        BotCheck(_tune?.Song == song && _player.Sitting, "the first notes of a song call up the rest of it");
        yield return 2.6f;
        BotCheck(SongScene && _close > 0.9f && _tuneShow > 0.9f && HudHidden, "and the camera comes close for it");
        BotPicture("song_sitting");
        yield return 0.1f;
        float left = song.Seconds;
        for (float t = 0; t < left + 2 && _tune != null; t += 0.25f) yield return 0.25f;
        BotCheck(_tune == null && MakingMusic && _s.Counter("played:nobody") > 0, "it plays to its end");
        yield return 0.8f;
        BotCheck(_close <= 0 && !HudHidden, "and the camera goes back");
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(!MakingMusic && _player.Sitting, "E puts the flute away, and one stays sitting");
        _player.StandUp();

        // A song nobody has taught them yet: only a hint. Then Hanne does teach it, and it works.
        _s.Counters.Remove("song:rooster");
        if (DevFriend("hanne", 3) is { } hanne)
        {
            yield return 0.4f;
            TakeUp(Minstrel.Of("wooden_flute")!);
            yield return 0.2f;
            var rooster = Minstrel.SongOf("rooster")!;
            foreach (var x in BotNotes(rooster.Opening)) yield return x;
            BotCheck(_tune == null && _hintAgain > 0, "a song that hasn't been learned only gets a hint");
            PutAway();
            TalkTo(hanne);
            yield return 0.6f;
            BotCheck(OptionsFor(_with!).Any(o => o.Pick == TalkChoice.Song), "Hanne would show the farmer a song");
            Choose(_with!, TalkChoice.Song);
            yield return 1.6f;
            BotPicture("learning_a_song");
            yield return 0.1f;
            BotCheck(Minstrel.Knows(_s, rooster) && OptionsFor(_with!).All(o => o.Pick != TalkChoice.Song), "and now they know it");
            EndTalk();
            yield return 0.8f;
            _s.Energy = 20;
            TakeUp(Minstrel.Of("squeezebox")!);
            yield return 0.3f;
            foreach (var x in BotNotes(rooster.Opening)) yield return x;
            yield return 1.5f;
            BotPicture("song_standing");
            yield return 0.1f;
            foreach (var x in BotPress(Keys.E)) yield return x;
            BotCheck(_s.Energy >= 20 + GameState.SongEnergy - 1 && MakingMusic, $"E goes to the end of it, and it's as good as a nap ({_s.Energy:0} energy)");
            PutAway();
        }

        // With a controller: the cross and the buttons are the notes, and the stick still walks.
        TakeUp(Minstrel.Of("bard_lute")!);
        yield return 0.2f;
        int notes = _notesPlayed;
        foreach (var b in TuneBar.Buttons) foreach (var x in BotPad(b)) yield return x;
        BotPicture("music_pad");
        BotCheck(MakingMusic && _notesPlayed == notes + 10, $"ten notes on the controller ({_notesPlayed - notes})");
        foreach (var x in BotPad(Engine.Pb.RB)) yield return x;
        BotCheck(_octave == 1, "and an octave higher with the shoulder button");
        x1 = _player.Pos.X;
        foreach (var x in BotStick(new Vector2(1, 0), Vector2.Zero, 0.5f)) yield return x;
        BotCheck(MathF.Abs(_player.Pos.X - x1) > 10 && MakingMusic, $"the stick still walks ({_player.Pos.X - x1:0} pixels)");
        foreach (var x in BotPad(Engine.Pb.Start)) yield return x;
        BotCheck(!MakingMusic && _mode == Mode.Playing, "Start puts the lute away and opens nothing");
        In.PadScript = null;
        Engine.Pads.InUse = false;

        // Every horn, one after the other: on the run, too, and never before there's breath for it.
        _s.Inventory.Slots[0] = new ItemStack("horn_bellow", 1);
        _hornRest = 0;
        yield return 0.4f;
        var hare = _wild.Spawn(CritterKind.Rabbit, w, _player.Pos + new Vector2(90, 0));
        _botMove = new Vector2(-1, 0);
        foreach (var x in BotPress(Keys.C)) yield return x;
        yield return 0.3f;
        BotCheck(_player.Mouth == Emote.Blow && _player.Moving && _hornRest > 6, "blows a horn on the run");
        BotPicture("horn_run");
        BotCheck(hare.Fleeing, "and whatever's wild runs from it");
        _botMove = null;
        int blown = _s.Counter(Achievements.HornsBlown);
        foreach (var x in BotPress(Keys.C)) yield return x;
        BotCheck(_s.Counter(Achievements.HornsBlown) == blown, "twice in a row there's no breath for");
        foreach (var horn in Minstrel.Horns)
        {
            _hornRest = 0;
            BlowHorn(horn);
            for (int t = 0; t < 60 && _g.Audio.Works && !_g.Audio.Has(CallOf(horn.Id)); t++) yield return 0.05f;
            yield return 0.25f;
            if (_g.Audio.Works && !_g.Audio.Has(CallOf(horn.Id)) || _player.Mouth != Emote.Blow) BotCheck(false, $"{horn.Name} sounds");
            if (Array.IndexOf(Minstrel.Horns, horn) % 4 == 3) BotPicture(horn.Id);
        }
        BotCheck(_s.Counter(Achievements.HornsBlown) == Minstrel.Horns.Length && _s.Counter(Achievements.HornsFound) == Minstrel.Horns.Length, $"{_s.Counter(Achievements.HornsBlown)} horns have been blown");

        // The lullaby, and the long way home.
        var gnome = MakeMonster(MonsterKind.Gnome, _player.Pos + new Vector2(60, 0), forceChampion: false);
        gnome.ShowNow();
        gnome.Summoned = true;
        _monsters.Add(gnome);
        Lull(_player.Pos);
        yield return 0.4f;
        BotCheck(gnome is { Dazed: > 5 }, "a lullaby sends them to sleep on their feet");
        BotPicture("lullaby");
        yield return 0.1f;
        foreach (var m in _monsters) m.Leaving = true;
        Minstrel.Learn(_s, Minstrel.SongOf("home")!);
        TakeUp(Minstrel.Of("lap_harp")!);
        StartTune(Minstrel.SongOf("home")!, Minstrel.Of("lap_harp")!);
        yield return 0.4f;
        FinishTune();
        BotCheck(_mode == Mode.Teleport, "the Long Way Home takes the farmer along");
        foreach (var x in WaitForMode(Mode.Playing, 6)) yield return x;
        var door = _s.Outdoors.Layout.CabinDoorFront;
        BotCheck(Math.Abs(_player.Tile.X - door.X) <= 1 && Math.Abs(_player.Tile.Y - door.Y) <= 1, "to their own door");

        foreach (var (x, was) in saved) _s.Outdoors.ObjectAt(x, from.Y) = was;
        Array.Copy(bag, _s.Inventory.Slots, bag.Length);
        _s.Inventory.Selected = selected;
        _s.Brews.Clear();
        _s.Energy = _s.MaxEnergy;
        yield return 0.3f;
    }

    /// <summary>For pictures: "play:ITEM[:run|sit|stand][:SONG[:SECONDS]]", "blow:HORN[:run]", and "blow:all" for all there is, in the bag.</summary>
    void DevMusic(string menu)
    {
        var p = menu.Split(':');
        _s.Clock.Minutes = 11 * 60;
        for (int i = 0; i < 12; i++) _s.Inventory.Slots[i] = null;
        if (p[1] == "all")
        {
            int at = 0;
            foreach (string id in Minstrel.Instruments.Select(i => i.Id).Concat(Minstrel.Horns.Select(h => h.Id))) if (at < _s.Inventory.Slots.Length) _s.Inventory.Slots[at++] = new ItemStack(id, 1);
            OpenBackpack(Backpack.Tab.Bag, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            return;
        }
        _s.Inventory.Slots[0] = new ItemStack(p[1], 1);
        _s.Inventory.Selected = 0;
        foreach (var s in Minstrel.Songs.Take(p.Length > 4 ? 12 : 5)) Minstrel.Learn(_s, s);
        string how = p.Length > 2 ? p[2] : "stand";
        if (how == "sit") _player.SitDown();
        if (how == "run") _botMove = new Vector2(1, 0);
        if (p[0] == "blow") { _player.Dir = 3; BlowHorn(Minstrel.HornOf(p[1])!); return; }
        var on = Minstrel.Of(p[1])!;
        TakeUp(on);
        if (how == "right") _player.Dir = 3;
        if (p.Length <= 3 || Minstrel.SongOf(p[3]) is not { } song) return;
        StartTune(song, on);
        if (p.Length > 4) { _tune!.T = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture); _tune.Next = song.Notes.Count(n => n.Start < _tune.At); }
        (_stoodT, _close, _tuneShow, _bars) = (1, 1, 1, 1);
    }
}
