using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot has a talk, with keys only: everything Tobiah has to tell in a day, with his questions answered; then
/// Bruno, who gets a present; a merchant; and a look into the crystal ball.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotTalks()
    {
        // Every line there is fits its plaque on the smallest screen there is.
        var everyone = Talks.Everybody.Select(k => (Who: k, All: Talks.For(_s.Somebody(k)!)))
            .Concat(_s.RoadFolk.Select(v => (Who: v.Name, All: Talks.For(v))))
            .Concat(Enum.GetValues<VillagerRole>().Select(r => (Who: r.ToString(), All: Talks.For(new Villager { Id = 5, Role = r }))))
            .Append((Who: "a traveller", All: Talks.For(new Villager { Id = VillagerDb.TravellerIds + 1 })));
        foreach (var (who, all) in everyone)
        {
            var wide = all.Select(t => t.Say.Replace("{village}", "Sonnenbergen")).Where(l => !TalkBox.Fits(l, star: true))
                .Concat(all.SelectMany(t => t.Back ?? Array.Empty<Reply>()).Select(r => r.Label).Where(l => !TalkBox.Fits(l, star: false))).ToList();
            BotCheck(wide.Count == 0, $"{who}: {all.Count} things to talk about, and every line fits its plaque {string.Join(" / ", wide)}");
        }

        SyncVillagers();
        int clock = _s.Clock.Minutes;
        if (DevFriend("tobiah", 2) is not { } a)
        {
            BotCheck(false, "found Tobiah in the village");
            yield break;
        }
        var v = a.Data;
        v.Bond.Told.Clear();
        v.Bond.Scenes.AddRange(Bonds.Of(v)!.Scenes.Select(c => c.Id));
        TalkTo(a);
        yield return 0.3f;
        BotCheck(_mode == Mode.Villager && _with?.Person == v, $"talking to Tobiah ({_mode})");
        foreach (var x in BotSay(TalkChoice.Chat)) yield return x;
        yield return 0.8f;
        BotCheck(_talk != null && _box.TwoOfUs && _box.Asking && _box.Sayable.Count == Conversation.Shown + 1 && _box.Sayable[^1].Leaves, $"\"Talk\" brings {_box.Sayable.Count} things to say");
        BotCheck(_closeTo.X < HighmeadowGame.ViewW * 0.42f, $"the two of them stand at the left ({_closeTo.X:0} of {HighmeadowGame.ViewW})");
        BotPicture("talk");
        yield return 0.1f;

        // The second line, with its number.
        var second = _talk!.Lines[1];
        foreach (var x in BotPress(Keys.D2)) yield return x;
        BotCheck(_box.Uttering && !v.Bond.Told.ContainsKey(second.Id), $"2 has the farmer say \"{second.Say}\"");
        yield return 0.5f;
        BotPicture("saying");
        for (float t = 0; t < 4 && _box.Uttering; t += 0.1f) yield return 0.1f;
        BotCheck(!_box.Uttering && v.Bond.Told.ContainsKey(second.Id) && _box.Shown.Length > 0, "and Tobiah answers");
        BotCheck(_mode == Mode.Villager && _s.Counter(Achievements.Heard) > 0, "which counts as something heard");

        // Everything else he has to tell today: the first new line each time, the last answer to each of his questions.
        int said = 0, asked = 0, hearts = v.Friendship;
        for (int i = 0; i < 40; i++)
        {
            for (int k = 0; k < 30 && !_box.Asking; k++)
                foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.35f;
            if (_talk == null) break;
            if (_talk.Asked is { } q)
            {
                if (asked++ == 0) BotPicture("asked");
                foreach (var x in BotPress(Keys.Up)) yield return x;
                foreach (var x in BotPress(Keys.Enter)) yield return x;
                for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
                BotCheck(Talks.SaidTo(v, q.Id) == q.Back!.Length - 1, $"told him \"{q.Back[^1].Label}\", and he'll remember it");
                continue;
            }
            if (_talk.NewToday == 0) break;
            int next = _talk.Lines.ToList().FindIndex(t => _talk.IsNew(t) && !t.Always);
            if (next < 0) break;
            foreach (var x in BotPress(Keys.D1 + next)) yield return x;
            foreach (var x in BotPress(Keys.E)) yield return x; // (his patience is longer than the bot's)
            for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
            said++;
        }
        BotCheck(said is > 3 and <= Conversation.NewADay && v.Bond.ChatNew == Conversation.NewADay, $"{v.Bond.ChatNew} new things in a day, and {asked} questions of his");
        BotCheck(v.Bond.ChatPoints <= Conversation.PointsADay && v.Friendship >= hearts, $"worth {v.Bond.ChatPoints} points of friendship");
        BotPicture("tomorrow");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.3f;
        BotCheck(_talk == null && _mode == Mode.Villager && !_box.TwoOfUs, $"Esc goes back to what else there is to do ({_mode})");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        BotCheck(_mode == Mode.Playing, $"where the marker waits on \"Bye\" ({_mode})");
        yield return 0.6f;

        // Bruno: a present over the counter, and a talk.
        var bruno = _s.Somebody("bruno")!;
        (bruno.Friendship, bruno.Bond.GivenToday, bruno.Bond.GiftsThisWeek) = (24, false, 0);
        _s.Clock.Minutes = 10 * 60;
        _s.Inventory.Add("mushroom_soup", 1);
        _s.Bump("met:bruno");
        var stall = _s.Outdoors.FindBuilding(BuildingKind.Stall)!;
        _player.PlaceAt(stall.X + 1, stall.Y + stall.H, 1);
        SnapCamera();
        yield return 0.2f;
        TalkToBruno();
        yield return 0.4f;
        BotCheck(_with?.Person == bruno && bruno.TalkedToday && bruno.Friendship >= 25, $"a word with Bruno makes a friend of him ({bruno.Friendship})");
        foreach (var x in BotSay(TalkChoice.Give)) yield return x;
        BotCheck(_mode == Mode.Gift, $"he takes presents ({_mode})");
        for (int i = 0; i < 40 && _gifts.Selected?.Id != "mushroom_soup"; i++)
            foreach (var x in BotPress(Keys.Right)) yield return x;
        int was = bruno.Friendship;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.8f;
        BotPicture("bruno");
        BotCheck(_mode == Mode.Villager && _s.Inventory.Count("mushroom_soup") == 0 && bruno.Friendship >= was + Bonds.PointsFor(Taste.Loves), $"and loves soup ({was} to {bruno.Friendship}): \"{_box.Shown}\"");
        foreach (var x in BotSay(TalkChoice.Chat)) yield return x;
        yield return 0.6f;
        BotCheck(_talk != null && _box.Asking, "and there's plenty to ask him");
        foreach (var x in BotPress(Keys.Enter)) yield return x;
        for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
        BotCheck(bruno.Bond.Told.Count == 1, $"Bruno: \"{_box.Shown}\"");
        EndTalk();
        yield return 0.6f;

        // A merchant remembers, too.
        _s.Merchant ??= MerchantVisit.Roll(new Random(7), 99, _s.OwnedClothes, _s.Clock.Season);
        _s.Clock.Minutes = 12 * 60;
        if (SyncMerchant() is { } m)
        {
            m.Update(0.01f, _s.Clock.Minutes);
            _player.PlaceAt((int)(m.KeeperPos.X / 16), (int)(m.KeeperPos.Y / 16) + 1, 1);
            SnapCamera();
            _s.Bump("met:merchant:" + m.Name);
            TalkToMerchant(m);
            foreach (var x in BotSay(TalkChoice.Chat)) yield return x;
            yield return 0.6f;
            foreach (var x in BotPress(Keys.D1)) yield return x;
            for (float t = 0; t < 6 && _box.Uttering; t += 0.1f) yield return 0.1f;
            BotCheck(_s.Driver is { } d && d.Bond.Told.Count > 0 && _with?.Person == d, $"{m.Name}: \"{_box.Shown}\"");
            EndTalk();
            yield return 0.6f;
        }
        else BotCheck(false, "a merchant came to talk with");

        // Bruno's page.
        OpenBackpack(Backpack.Tab.People, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
        _backpack.DevPerson(_s, "bruno");
        yield return 0.9f;
        BotPicture("brunospage");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 3)) yield return x;

        // Tomorrow, in the crystal ball.
        var at = _player.Tile;
        _s.Outdoors.ObjectAt(at.X + 1, at.Y) = WorldObject.Placed("crystal_ball");
        _ev.Clear();
        _s.Interact(at.X + 1, at.Y, _ev);
        BotCheck(_ev.Any(e => e.Text?.Contains("tomorrow", StringComparison.OrdinalIgnoreCase) == true), $"the crystal ball: \"{_ev.LastOrDefault(e => e.Text != null).Text}\"");
        _ev.Clear();
        _s.Outdoors.ObjectAt(at.X + 1, at.Y) = default;
        _g.Input.Script = null;
        _s.Clock.Minutes = clock;
    }
}
