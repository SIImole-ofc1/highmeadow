using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The play bot makes friends, with keys only: a talk with Hanne, a present out of the tray, a second one she won't
/// take, two chapters of her story from "come along" to the way back, and her page in the backpack.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotFriends()
    {
        foreach (var n in Bonds.All)
        {
            var missing = n.Scenes.Where(c => Scenery.All.All(p => p.Name != c.Picture)).Select(c => c.Id).ToList();
            BotCheck(missing.Count == 0, $"{n.Key}'s {n.Scenes.Length} chapters all have a painted picture {string.Join(' ', missing)}");
            var wide = n.Scenes.SelectMany(c => c.Replies).Where(r => Ui.Font.Measure(r.Label) > 190).Select(r => r.Label).ToList();
            BotCheck(wide.Count == 0, $"and answers that fit on their plaques {string.Join(" / ", wide)}");
        }

        SyncVillagers();
        int clock = _s.Clock.Minutes;
        if (DevFriend("hanne", 2) is not { } a)
        {
            BotCheck(false, "found Hanne in the village");
            yield break;
        }
        var v = a.Data;
        v.TalkedToday = v.GiftToday = false;
        _s.NewHearts.Clear();

        // (By day Hanne is in her bakery: she's called out onto the road again whenever it's her turn.)
        void Meet()
        {
            a.ComeOut();
            a.Pos = _player.Pos + new Vector2(20, -1);
            TalkTo(a);
        }

        // A word every day.
        int was = v.Friendship;
        Meet();
        yield return 0.3f;
        BotCheck(_mode == Mode.Villager && v.TalkedToday && v.Friendship == was + Bonds.ForTalking(v), $"a talk with Hanne counts ({was} to {v.Friendship})");
        foreach (var x in BotSay(TalkChoice.Give)) yield return x;
        BotCheck(_mode == Mode.Villager && _box.Shown.Contains("empty") == (Bonds.Givable(_s.Inventory).Count == 0) || _mode == Mode.Gift, "asked what she'd like");
        if (_mode == Mode.Gift)
            foreach (var x in BotPress(Keys.Escape)) yield return x;

        // A present, picked out of the tray with the arrow keys.
        foreach (var id in new[] { "coal", "trout", "honey", "bread" }) _s.Inventory.Add(id, 2);
        foreach (var x in BotSay(TalkChoice.Give)) yield return x;
        BotCheck(_mode == Mode.Gift, $"the tray of presents came up ({_mode})");
        for (int i = 0; i < 40 && _gifts.Selected?.Id != "honey"; i++)
            foreach (var x in BotPress(Keys.Right)) yield return x;
        yield return 0.4f;
        BotPicture("presents");
        yield return 0.1f;
        was = v.Friendship;
        foreach (var x in BotPress(Keys.E)) yield return x;
        yield return 0.5f;
        BotCheck(_s.Inventory.Count("honey") == 1 && v.Bond.Known.Contains("honey") && v.Friendship >= was + Bonds.PointsFor(Taste.Loves),
            $"gave her honey, which she loves ({was} to {v.Friendship}): \"{_box.Shown}\"");
        yield return 1.2f;
        BotPicture("thanks");
        yield return 0.1f;
        foreach (var x in BotSay(TalkChoice.Give)) yield return x;
        yield return 0.3f;
        BotCheck(_mode == Mode.Villager && _s.Inventory.Count("honey") == 1 && v.Bond.GivenToday, "and won't take a second one today");
        for (float t = 0; t < 4 && !_heartToast.Busy; t += 0.1f) yield return 0.1f;
        BotCheck(_heartToast.Busy, $"the third heart has its banner ({v.Hearts} hearts)");
        yield return 0.8f;
        BotPicture("heart");
        yield return 0.1f;
        EndTalk();
        yield return 0.8f;

        // The first chapter, with the first answer, and the last one, with its keepsake and a bag that has no room for it.
        foreach (var (hearts, down) in new[] { (3, 0), (9, 1) })
        {
            v.Friendship = Math.Max(v.Friendship, hearts * 10);
            if (hearts > 3) v.Bond.Scenes.AddRange(Bonds.Of(v)!.Scenes.Where(c => c.Hearts < hearts && !v.Bond.Scenes.Contains(c.Id)).Select(c => c.Id));
            _s.NewHearts.Clear();
            if (Bonds.Due(v) is not { } c)
            {
                BotCheck(false, $"there's a chapter at {hearts} hearts");
                continue;
            }
            bool full = hearts == 9 && c.Gift != null;
            if (full)
                for (int i = 0; i < 80 && _s.Inventory.CanAdd("stone", 1); i++) _s.Inventory.Add("stone", 99);
            int had = c.Gift == null ? 0 : _s.Inventory.Count(c.Gift);
            Meet();
            foreach (var x in BotHearOut()) yield return x;
            BotPicture($"ask{hearts}");
            foreach (var x in BotSay(TalkChoice.Along)) yield return x;
            BotCheck(_mode == Mode.Heart, $"went along for \"{c.Title}\" ({_mode})");
            for (float t = 0; t < 30 && _chapter is { Step: ChapterStep.Dark or ChapterStep.Title } s; t += 0.1f)
            {
                if (s.Step == ChapterStep.Title && MathF.Abs(s.T - 2.4f) < 0.06f) BotPicture($"title{hearts}");
                yield return 0.1f;
            }
            BotCheck(_chapter?.Step == ChapterStep.Tell && _chapterPic.Ready && Scenery.All[_chapterPic.Which].Name == c.Picture, $"in the picture \"{c.Picture}\"");
            for (int i = 0; i < 60 && _mode == Mode.Heart && !_box.Asking; i++)
                foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.5f;
            BotPicture($"answers{hearts}");
            yield return 0.1f;
            for (int i = 0; i < down; i++)
                foreach (var x in BotPress(Keys.Down)) yield return x;
            foreach (var x in BotPress(Keys.Enter)) yield return x;
            BotCheck(_chapter is { Step: ChapterStep.Answer } at && at.Reply == down, $"answered \"{c.Replies[down].Label}\"");
            for (int i = 0; i < 60 && _chapter?.Step == ChapterStep.Answer; i++)
                foreach (var x in BotPress(Keys.E)) yield return x;
            if (c.Gift != null)
            {
                BotCheck(_chapter?.Step == ChapterStep.Gift, "and was given something");
                yield return 1.2f;
                BotPicture($"gift{hearts}");
                yield return 0.1f;
                foreach (var x in BotPress(Keys.E)) yield return x;
            }
            foreach (var x in WaitForMode(Mode.Playing, 4)) yield return x;
            BotCheck(_mode == Mode.Playing && _chapter == null && v.Bond.Scenes.Contains(c.Id) && Bonds.Due(v)?.Id != c.Id, "and back in the valley");
            BotCheck(v.Friendship == Math.Min(100, hearts * 10 + c.Replies[down].Points) || hearts == 3, $"the answer counted ({v.Friendship})");
            yield return 0.6f;
            BotPicture($"back{hearts}");
            if (c.Gift == null) continue;
            if (!full) BotCheck(_s.Inventory.Count(c.Gift) == had + c.Count, $"with {c.Count} {c.Gift} in the bag");
            else
            {
                BotCheck(v.Bond.Holding.Any(h => h.Id == c.Gift), "she keeps it while the bag is full");
                for (int i = 0; i < 80 && _s.Inventory.Count("stone") > 0; i++) _s.Inventory.Remove("stone", 99);
                Meet();
                yield return 0.8f;
                BotCheck(v.Bond.Holding.Count == 0 && _s.Inventory.Count(c.Gift) == had + c.Count, $"and hands it over later: \"{_box.Shown}\"");
                EndTalk();
                yield return 0.4f;
            }
        }

        // Her page in the backpack.
        OpenBackpack(Backpack.Tab.People, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
        _backpack.DevPerson(_s, "hanne");
        yield return 0.9f;
        BotPicture("page");
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Down)) yield return x;
        foreach (var x in BotPress(Keys.PageDown)) yield return x;
        yield return 0.3f;
        BotCheck(_mode == Mode.Backpack, $"turned the pages about people ({_mode})");
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 3)) yield return x;
        BotCheck(_mode == Mode.Playing, "and closed the backpack");
        _g.Input.Script = null;
        _s.Clock.Minutes = clock;
    }

    /// <summary>Hears them out, goes to one of the things there is to say, and presses Enter on it.</summary>
    IEnumerable<float> BotSay(TalkChoice what)
    {
        foreach (var x in BotHearOut()) yield return x;
        _box.Offer(what);
        yield return 0.1f;
        foreach (var x in BotPress(Keys.Enter)) yield return x;
    }
}
