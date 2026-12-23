using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot does a quest for Hanne from the asking to the pay, takes another and gives it up, runs an errand to
/// Brannock, reads the page of quests, and asks Bruno and Baba Yaga what they want.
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
            (b.Quest, b.QuestDay, b.QuestsToday) = (null, -1, 0);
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
        BotCheck(SignOf(v) == QuestSign.Offer && _slips.Count == 0, $"there's a ! over Hanne ({SignOf(v)}), and nothing on the list");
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

        // Another the same day, and it's given up again.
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

        // To Brannock, with two loaves from her.
        Afresh(v, 2);
        var errand = Quests.Of("hanne")[2];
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
        else BotCheck(false, "the third of Hanne's sends the farmer to somebody");

        // The page.
        foreach (var x in BotPress(Keys.L)) yield return x;
        yield return 1.2f;
        BotCheck(_mode == Mode.Backpack && _backpack.LetterFrom?.Folk == "hanne", $"L opens the page of quests at Hanne's letter ({_mode}, {_backpack.LetterFrom?.Name})");
        BotPicture("questpage");
        yield return 0.1f;
        bool followed = v.Bond.Quest!.Followed;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(v.Bond.Quest.Followed != followed, "Enter takes it off the list");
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
        BotCheck(Quests.Offer(_s, _s.Somebody("witch")!) is { }, "and Baba Yaga too");
        foreach (var one in Quests.Givers(_s)) Afresh(one, 0);
        _g.Input.Script = null;
        _s.Clock.Minutes = clock;
    }
}
