using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot sees that only two people ask at a time, does a quest for Hanne from the asking to the pay, takes another
/// and gives it up, runs an errand to Brannock, reads the page of quests and one of the fifty on it, asks Bruno and Baba
/// Yaga what they want, goes looking for hidden things (one lies there, one is sat on, on one a great one sleeps), and
/// writes in the search box over the crafting list.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotQuests()
    {
        // Whatever the farmer can say fits its plaque on the smallest screen there is.
        var wide = Quests.All.Where(q => !TalkBox.Fits(q.Yes, star: false)).Select(q => $"{q.Id}: {q.Yes}").ToList();
        BotCheck(wide.Count == 0, $"every yes to the {Quests.All.Count()} quests fits its plaque {string.Join(" / ", wide)}");
        // And every note stays on it, too, beside the plaques or over them.
        var high = Quests.All.Select(q => (q.Id, High: QuestPaper.NoteHeight(_s, q, new QuestRun { Id = q.Id, Have = new int[q.Goals.Length] }, 226))).MaxBy(n => n.High);
        BotCheck(high.High <= 137, $"the longest note is {high.High} high ({high.Id})");

        SyncVillagers();
        int clock = _s.Clock.Minutes;
        if (DevFriend("hanne", 2) is not { } a)
        {
            BotCheck(false, "found Hanne in the village");
            yield break;
        }
        var v = a.Data;
        void Afresh(Villager who, int done)
        {
            var b = who.Bond;
            (b.Quest, b.QuestDay, b.QuestsToday, b.QuestTurn, b.QuestHad) = (null, -1, 0, 0, 0);
            b.QuestsDone.Clear();
            b.QuestsDropped.Clear();
            b.QuestsDone.AddRange(Quests.Of(who.Folk).Take(done).Select(q => q.Id));
            if (Bonds.Of(who) is { } nature) b.Scenes.AddRange(nature.Scenes.Select(c => c.Id));
            _notNow.Clear();
            _questsT = 0;
        }
        // (All the experience there's been, levels and all.)
        int Earned() => Enumerable.Range(0, _s.Level).Sum(Skills.XpToNext) + _s.Xp;
        foreach (var one in Quests.Givers(_s)) Afresh(one, 0);
        yield return 0.5f;
        var first = Quests.Asking(_s).Select(o => o.Folk).ToList();
        int signs = Quests.Givers(_s).Count(o => SignOf(o) == QuestSign.Offer);
        BotCheck(first.Count == 2 && first.Contains("tobiah") && first.Contains("bruno") && signs == 2, $"two of them have something to ask, and no more: {string.Join(" and ", first)} ({signs} with a !)");
        Quests.GiveTurn(_s, v);
        yield return 0.5f;
        BotCheck(SignOf(v) == QuestSign.Offer && _slips.Count == 0 && Quests.Asking(_s).Count == 2, $"it's Hanne's turn: there's a ! over her ({SignOf(v)}), and nothing on the list");
        DevFriend("hanne", 2);
        BotPicture("questsign");
        yield return 0.2f;

        // She asks. (She has work to do, so she's fetched back each time.)
        DevFriend("hanne", 2);
        TalkTo(a);
        yield return 0.3f;
        var q1 = Quests.Offer(_s, v)!;
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.4f;
        BotCheck(_box.Selected == 0, "her quest is the first thing there is to do with her");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_ask is { Step: AskStep.Telling } && _ask.What == q1 && _box.TwoOfUs, $"she tells of \"{q1.Title}\"");
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.8f;
        BotCheck(_box.Asking && _box.Sayable.Count == 3 && _ask is { Note: > 0.95f }, $"and holds out a note, with {_box.Sayable.Count} things to say to it");
        BotPicture("questasked");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.D2)) yield return x;
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        foreach (var x in BotHearOut()) yield return x;
        BotCheck(_ask is { Hinted: true }, $"asked where: \"{_box.Shown}\"");
        yield return 0.5f;
        foreach (var x in BotPress(Keys.D1)) yield return x;
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        BotCheck(Quests.Running(v) == q1 && v.Bond.Quest is { Followed: true }, $"taken on: \"{_box.Shown}\"");
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.4f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.4f;
        BotCheck(_ask == null && _mode == Mode.Villager && !_box.TwoOfUs, $"and that's settled ({_mode})");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.8f;
        BotCheck(_mode == Mode.Playing && _slips is [{ } slip] && slip.What == q1 && !_questBox.IsEmpty, $"it stands at the side of the screen ({_slips.Count})");
        BotCheck(SignOf(v) == QuestSign.None, $"and there's no sign over her while it's on the way ({SignOf(v)})");

        // Done, a goal at a time.
        for (int i = 0; i < q1.Goals.Length; i++) DevDo(v, q1, i, 1);
        _s.QuestSteps.Enqueue((v, q1, 0));
        yield return 0.5f;
        BotCheck(SignOf(v) == QuestSign.Ready && _slips is [{ Ready: true }] && _hud.Noticing, "everything's there: a ?, a word about it, and the list says to go back");
        BotPicture("questready");
        yield return 0.1f;

        // Handed in.
        int gold = _s.Gold, xp = Earned(), friends = v.Friendship;
        DevFriend("hanne", 2);
        friends = v.Friendship;
        TalkTo(a);
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.4f;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_ask is { Step: AskStep.Handing }, "\"Done!\" comes first now");
        for (int i = 0; i < 40 && _pay == null; i++)
        {
            yield return 0.15f;
            foreach (var x in BotPress(Keys.E)) yield return x;
        }
        var paid = Quests.PayFor(q1);
        BotCheck(_pay != null && Quests.Done(v) == 1, "she takes it and pays");
        yield return 1.5f;
        BotPicture("questpaid");
        yield return 0.1f;
        for (int i = 0; i < 6 && _pay != null; i++)
        {
            foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.3f;
        }
        int spent = q1.Goals.Where(g => g is { Kind: GoalKind.Bring, Key: "gold" }).Sum(g => g.Count);
        BotCheck(_pay == null && _ask == null && _s.Gold >= gold + paid.Gold - spent, $"{paid.Gold} gold ({gold} to {_s.Gold})");
        BotCheck(Earned() > xp && v.Friendship > friends, $"experience ({xp} to {Earned()}) and friendship ({friends} to {v.Friendship})");

        // Somebody else gets their turn; and when it's hers again the same day, that one's given up.
        _questsT = 0;
        yield return 0.4f;
        BotCheck(Quests.Offer(_s, v) == null && SignOf(v) == QuestSign.None && Quests.Asking(_s).Count == 2, $"that was her turn: now it's {string.Join(" and ", Quests.Asking(_s).Select(o => o.Name))}");
        EndTalk();
        yield return 0.5f;
        Quests.GiveTurn(_s, v);
        DevFriend("hanne", 2);
        TalkTo(a);
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.4f;
        var q2 = Quests.Offer(_s, v);
        BotCheck(q2 != null && q2 != q1, $"there's a second one today (\"{q2?.Title}\")");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_ask is { Step: AskStep.Telling } && _ask.What == q2, "which she tells of at once");
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.5f;
        foreach (var x in BotPress(Keys.D1)) yield return x;
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.3f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.3f;
        foreach (var x in BotSay(TalkChoice.Asked)) yield return x;
        BotCheck(_ask is { Step: AskStep.Running }, "asked how it's going");
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.5f;
        foreach (var x in BotPress(Keys.D3)) yield return x;
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        BotCheck(Quests.Running(v) == null && v.Bond.QuestsDropped.Count == 1, $"given up: \"{_box.Shown}\"");
        EndTalk();
        yield return 0.6f;

        // To somebody else, with something from her.
        var errand = Quests.Of("hanne").First(q => q.Goals[0] is { Kind: GoalKind.See, After: false });
        int nth = Quests.Of("hanne").ToList().IndexOf(errand);
        Afresh(v, nth);
        Quests.Accept(_s, v, errand, _ev);
        HandleEvents();
        int see = Array.FindIndex(errand.Goals, g => g.Kind == GoalKind.See);
        if (see >= 0 && DevFriend(errand.Goals[see].Key, 2) is { } b)
        {
            _questsT = 0;
            yield return 0.5f;
            BotCheck(SignOf(b.Data) == QuestSign.Errand, $"there's a parcel over {b.Data.Name}");
            DevFriend(b.Data.Folk!, 2);
            TalkTo(b);
            foreach (var x in BotHearOut()) yield return x;
            yield return 0.4f;
            foreach (var x in BotPress(Keys.Enter)) yield return x;
            BotCheck(_ask is { Step: AskStep.Errand } && _box.Uttering, "\"For Hanne\" comes first");
            for (float t = 0; t < 5 && _box.Uttering; t += 0.1f) yield return 0.1f;
            BotCheck(Quests.Met(_s, v.Bond.Quest!, errand, see) && _handed.Count > 0, $"it's handed over: \"{_box.Shown}\"");
            yield return 0.25f;
            BotPicture("questerrand");
            foreach (var x in BotHearOut()) yield return x;
            foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.3f;
            BotCheck(_ask == null, "and that's that");
            EndTalk();
            yield return 0.6f;
        }
        else BotCheck(false, "one of Hanne's sends the farmer to somebody");

        // The page.
        foreach (var x in BotPress(Keys.L)) yield return x;
        yield return 1.2f;
        BotCheck(_mode == Mode.Backpack && _backpack.LetterFrom?.Folk == "hanne", $"L opens the page of quests at Hanne's letter ({_mode}, {_backpack.LetterFrom?.Name})");
        BotPicture("questpage");
        yield return 0.1f;
        bool followed = v.Bond.Quest!.Followed;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotPicture("questpage2");
        yield return 0.1f;
        BotCheck(_backpack.QuestRow == nth, $"and goes into the fifty, to the one that's running ({_backpack.QuestRow + 1})");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        yield return 0.4f;
        BotCheck(_backpack.Reading == errand, $"Enter once more: all there is to know about it (\"{_backpack.Reading?.Title}\")");
        BotPicture("questread");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.F)) yield return x;
        BotCheck(v.Bond.Quest.Followed != followed, "F takes it off the list at the side");
        foreach (var x in BotPress(Keys.Left)) yield return x;
        yield return 0.3f;
        foreach (var x in BotPress(Keys.Left)) yield return x;
        BotCheck(_backpack.Reading == null && _backpack.QuestRow < 0, "and Left twice is back at the letters");
        foreach (var x in BotPress(Keys.Down)) yield return x;
        yield return 0.4f;
        BotCheck(_backpack.LetterFrom?.Folk == "brannock", $"and Down turns to the next letter ({_backpack.LetterFrom?.Name})");
        foreach (var x in BotPress(Keys.L)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 3)) yield return x;
        yield return 0.8f;
        BotCheck(_slips.Count == 0, $"the side of the screen is empty again ({_slips.Count})");

        // Bruno has things to ask, too, and so has the witch.
        _s.Clock.Minutes = 10 * 60;
        _s.Bump("met:bruno");
        Quests.GiveTurn(_s, _s.Somebody("bruno")!);
        var stall = _s.Outdoors.FindBuilding(BuildingKind.Stall)!;
        _player.PlaceAt(stall.X + 1, stall.Y + stall.H, 1);
        SnapCamera();
        yield return 0.3f;
        TalkToBruno();
        foreach (var x in BotHearOut()) yield return x;
        foreach (var x in BotSay(TalkChoice.Quest)) yield return x;
        BotCheck(_ask is { What.Folk: "bruno" }, $"Bruno wants something done (\"{_ask?.What.Title}\")");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        foreach (var x in BotHearOut()) yield return x;
        yield return 0.5f;
        foreach (var x in BotPress(Keys.D3)) yield return x;
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        BotCheck(_notNow.ContainsKey(_s.Somebody("bruno")!.Id) && Quests.Running(_s.Somebody("bruno")!) == null, $"\"Not now\": \"{_box.Shown}\"");
        EndTalk();
        yield return 0.5f;
        Quests.GiveTurn(_s, _s.Somebody("witch")!);
        BotCheck(Quests.Offer(_s, _s.Somebody("witch")!) is { }, "and Baba Yaga too");
        foreach (var one in Quests.Givers(_s)) Afresh(one, 0);
        foreach (var x in BotSeeks()) yield return x;
        foreach (var x in BotSearchBox()) yield return x;
        foreach (var one in Quests.Givers(_s)) Afresh(one, 0);
        _g.Input.Script = null;
        _s.Clock.Minutes = clock;
    }

    /// <summary>Takes one of somebody's fifty on and stands the farmer beside the first place it's about.</summary>
    HuntMark? BotGoSeek(string id)
    {
        var quest = Quests.Get(id)!;
        var who = _s.Somebody(quest.Folk)!;
        (who.Bond.Quest, who.Bond.QuestDay, who.Bond.QuestsToday) = (null, -1, 0);
        Quests.Accept(_s, who, quest, _ev);
        HandleEvents();
        if (who.Bond.Quest is not { } run) return null;
        for (int i = 0; i < 6 && Quests.SpotOf(run, 0) == null; i++)
        {
            _s.GrowValleyAsHost(i % 2 == 0);
            Quests.PlaceHunts(_s);
        }
        if (Quests.SpotOf(run, 0) is not { } at) return null;
        LookAtQuests();
        _monsters.Clear();
        ClearHostile();
        _player.PlaceAt(at.X - 1, at.Y, 3);
        SnapCamera();
        return _hidden.FirstOrDefault(m => m.At == at);
    }

    IEnumerable<float> BotSeeks()
    {
        if (_s.World.IsInterior)
        {
            ExitBuilding();
            foreach (var x in WaitForMode(Mode.Playing)) yield return x;
        }
        _s.Clock.Minutes = 11 * 60;

        // One that just lies there.
        if (BotGoSeek("tobiah.wheel") is not { } nest)
        {
            BotCheck(false, "the lost wheel has its place in the valley");
            yield break;
        }
        int far = Math.Abs(nest.At.X - _s.Outdoors.Layout.CabinDoorX);
        yield return 0.4f;
        BotCheck(far >= 35 && _minimap.Rings.Count == 1 && nest.Near > 0.5f, $"what Tobiah has lost lies {far} tiles from the cabin, with a ring round it on the map, and glints when the farmer's near");
        BotPicture("hunt");
        yield return 0.15f;
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_search != null, "E: down on their knees, looking");
        for (float t = 0; t < 3 && !nest.At.Found; t += 0.1f) yield return 0.1f;
        yield return 0.6f;
        BotCheck(nest.At.Found && _found.Says != null && Quests.Ready(_s, nest.Who), $"found: \"{_found.Says}\"");
        BotPicture("huntfound");
        yield return 0.15f;
        BotCheck(MarkInReach() == null, "and there's nothing more to be found there");
        _found.Drop();

        // One with somebody sitting on it.
        if (BotGoSeek("tobiah.moonlight") is { } crate)
        {
            _s.Health = _s.MaxHealth;
            yield return 0.3f;
            foreach (var x in BotPress(Keys.E)) yield return x;
            for (float t = 0; t < 3 && !crate.At.Woken; t += 0.1f) yield return 0.1f;
            yield return 0.3f;
            int up = _monsters.Count(m => m.Kind == MonsterKind.Gnome);
            BotCheck(crate.At.Woken && !crate.At.Found && up == 2 && _found.Says != null, $"{up} gnomes were sitting on the crate: \"{_found.Says}\"");
            BotPicture("huntwake");
            yield return 0.15f;
            _s.Health = _s.MaxHealth;
            foreach (var x in BotPress(Keys.E)) yield return x;
            BotCheck(_search == null, "with them about there's no looking");
            foreach (var m in _monsters.Where(m => m.Kind == MonsterKind.Gnome).ToList())
            {
                m.Hp = 1;
                HitMonsters(5, m.Center, 6, 0);
            }
            yield return 1.2f;
            _found.Drop();
            _player.PlaceAt(crate.At.X - 1, crate.At.Y, 3);
            yield return 0.2f;
            foreach (var x in BotPress(Keys.E)) yield return x;
            for (float t = 0; t < 3 && !crate.At.Found; t += 0.1f) yield return 0.1f;
            BotCheck(crate.At.Found && crate.Who.Bond.Quest!.Have[0] == 1, "and when they're beaten, the first of the three crates is found");
            _questsT = 0;
            yield return 0.4f;
            BotCheck(_hidden.Count(m => m.Who == crate.Who && !m.At.Found) == 1, "and the next one has its place");
            _found.Drop();
        }
        else BotCheck(false, "the crates have their place in the valley");

        // And one where a great one sleeps.
        if (BotGoSeek("hanne.pudding") is { } lair)
        {
            _s.Health = _s.MaxHealth;
            yield return 0.3f;
            foreach (var x in BotPress(Keys.E)) yield return x;
            Monster? boss = null;
            for (float t = 0; t < 7 && boss == null; t += 0.05f)
            {
                boss = ValleyMonsters.FirstOrDefault(m => m.Kind == MonsterKind.SlimeSovereign);
                yield return 0.05f;
            }
            BotCheck(boss is Titan && lair.At.Woken && !lair.At.Found, $"looking at the wobbling puddle wakes {(boss as Titan)?.Title}");
            if (boss is Titan titan)
            {
                for (float t = 0; t < 2 && _mode != Mode.BossIntro; t += 0.05f) yield return 0.05f;
                foreach (var x in BotWatchShow(titan)) yield return x;
                _found.Drop();
                titan.Hp = 1;
                HitMonsters(5, titan.Center, 6, 0);
                for (float t = 0; t < 12 && (!lair.At.Found || _found.Says == null); t += 0.1f) yield return 0.1f;
                BotCheck(titan.Dead && lair.At.Found && Quests.Ready(_s, lair.Who), $"beaten, and that's what Hanne was after: \"{_found.Says}\"");
                BotPicture("huntbeaten");
                yield return 0.15f;
            }
            _found.Drop();
        }
        else BotCheck(false, "the pudding has its place in the valley");
        _monsters.Clear();
        ClearHostile();
        _s.Health = _s.MaxHealth;
        foreach (var x in WaitForMode(Mode.Playing, 8)) yield return x;
    }

    /// <summary>The search box: what's written there sorts the list, and the letters open no pages.</summary>
    IEnumerable<float> BotSearchBox()
    {
        OpenBackpack(Backpack.Tab.Craft, new HashSet<Station> { Station.Hand, Station.Workbench });
        yield return 1f;
        _g.Input.Script = Array.Empty<Keys>();
        foreach (var x in BotPress(Keys.F)) yield return x;
        foreach (char c in "chest")
        {
            _g.Input.AddChar(c);
            yield return 0.05f;
        }
        yield return 0.2f;
        BotCheck(_mode == Mode.Backpack && _backpack.Finding == "chest", $"F, and what's written stands in the search box (\"{_backpack.Finding}\")");
        // (C closes the pack otherwise, and E turns to the next page.)
        foreach (var x in BotPress(Keys.E)) yield return x;
        BotCheck(_mode == Mode.Backpack && _backpack.OpenTab == Backpack.Tab.Craft, "while it's being written in, E turns no page");
        BotPicture("search");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        BotCheck(_mode == Mode.Backpack && _backpack.Finding == "", "Esc wipes it out");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 3)) yield return x;
        yield return 0.5f;
    }
}
