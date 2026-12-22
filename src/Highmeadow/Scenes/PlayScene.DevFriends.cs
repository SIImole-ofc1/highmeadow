using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>Friendships for screenshots and the test bot. None of it saves.</summary>
public sealed partial class PlayScene
{
    /// <summary>Somebody of the home village out on the road by the square, the farmer beside them, and this good a friend.</summary>
    VillagerActor? DevFriend(string key, int hearts)
    {
        DevHome("home", _g.Dev.Hour == null);
        if (_villagerActors.FirstOrDefault(a => a.Data.Folk == key) is not { } a) return null;
        a.ComeOut();
        a.Pos = _player.Pos + new Vector2(20, -1);
        a.Data.Friendship = hearts * 10;
        a.Data.TalkedToday = true;
        a.Data.GiftToday = true;
        _s.RefreshFriends();
        _s.Bump("met:v" + a.Data.Id);
        return a;
    }

    /// <summary>
    /// "gift:KEY" picks a present for somebody (tobiah, hanne ...), "given:KEY:ITEM" gives it; "heart:KEY:N" talks to them with
    /// the chapter of N hearts due, and "chapter:KEY:N:title", ":tell", ":ask", ":answer1" to ":answer3" and ":gift" are in it;
    /// "toast:KEY:N" shows the banner of the Nth heart, "people:KEY" their page in the backpack, "friendmorning" the morning
    /// page with news of them, and "keepsakes" the seven keepsakes up in the cabin.
    /// </summary>
    void DevFriends(string menu)
    {
        var words = menu.Split(':');
        string key = words.Length > 1 ? words[1] : "hanne", more = words.Length > 3 ? words[3] : "";
        int n = words.Length > 2 && int.TryParse(words[2], out int h) ? h : 3;
        if (words[0] == "people")
        {
            DevPeople(key);
            if (words.Length > 2) _backpack.DevReadOn(n);
            return;
        }
        if (words[0] == "friendmorning")
        {
            foreach (var (id, count) in new[] { ("radish", 12), ("wild_leek", 3), ("honey", 2), ("egg", 6), ("trout", 1), ("wood", 20), ("bread", 2), ("copper_ore", 9) }) _s.Shipped.Add(new ItemStack(id, count));
            foreach (var f in _s.Villagers) f.Friendship = 40;
            var report = DayCycle.EndDay(_s, passedOut: false);
            _summary.Prepare(_s, now: true);
            _summary.Show(report with { Friends = report.Friends.Append("Marigold left some honey on your step.").ToList(), Produce = 7 }, "Game saved.");
            (_mode, _fade) = (Mode.Summary, 1);
            return;
        }
        if (words[0] == "keepsakes")
        {
            _s.Enter(_s.Outdoors.Buildings.First(b => b.Kind == BuildingKind.Cabin));
            var map = _s.World;
            int wall = 1;
            foreach (var k in Bonds.Keepsakes)
            {
                bool hangs = ItemDb.Get(k).Place!.Where == PlaceWhere.Wall;
                for (int i = hangs ? map.Width + wall : map.Width * 4 + 6; i < map.Width * map.Height; i++)
                {
                    if (_s.CantPlace(ItemDb.Get(k), i % map.Width, i / map.Width) != null) continue;
                    map.ObjectAt(i % map.Width, i / map.Width) = WorldObject.Placed(k);
                    if (hangs) wall = i % map.Width + 1;
                    break;
                }
            }
            _player.PlaceAt(map.Width / 2, map.Height / 2 + 1, 1);
            SnapCamera();
            return;
        }
        if (DevFriend(key, n) is not { } a) return;
        var v = a.Data;
        var scenes = Bonds.Of(v)!.Scenes;
        switch (words[0])
        {
            case "gift" or "given":
                foreach (var id in new[] { "honey", "sunflower", "beer", "bread", "copper_ore", "radish", "trout", "egg", "cheese", "ruby", "wood", "cigarette", "strawberry_cake", "gold_ring",
                    "fish_soup", "wild_berries", "pumpkin", "mint", "potted_plant", "coal", "wool", "roast_duck", "hot_cocoa", "bone" }) _s.Inventory.Add(id, 3);
                foreach (var id in new[] { "honey", "bread", "radish", "beer", "cigarette", "egg" }) v.Bond.Known.Add(id);
                v.Bond.Scenes.AddRange(scenes.Select(c => c.Id));
                TalkTo(a);
                if (words[0] == "given") GiveTo(_with!, words.Length > 2 ? words[2] : "honey");
                else OfferGift(_with!);
                break;
            case "heart":
                v.Bond.Scenes.AddRange(scenes.Where(c => c.Hearts < n).Select(c => c.Id));
                TalkTo(a);
                break;
            case "chapter":
                v.Bond.Scenes.AddRange(scenes.Where(c => c.Hearts < n).Select(c => c.Id));
                TalkTo(a);
                if (Bonds.Due(v) is not { } due) break;
                PaintChapter(a, due, now: true);
                StartChapter(a, due);
                var c = _chapter!;
                (c.Step, c.T) = (ChapterStep.Title, 0);
                if (more is "" or "title") break;
                (c.Step, c.T) = (ChapterStep.Tell, 0);
                _box.Open(_with!.Who);
                _box.Say(Told(due.Say));
                _box.Ask(due.Replies.Select(r => r.Label).ToArray());
                if (more == "tell") break;
                _box.SkipAll();
                if (more == "ask") break;
                c.Step = ChapterStep.Answer;
                int r = more.StartsWith("answer") ? Math.Clamp(more[^1] - '1', 0, due.Replies.Length - 1) : 0;
                c.Reply = r;
                _box.Say(Told(due.Replies[r].Answer.Concat(due.End).ToArray()));
                if (more == "gift") (c.Step, c.T) = (ChapterStep.Gift, 0);
                break;
            case "toast":
                v.Friendship = n * 10 - 1;
                _s.NewHearts.Clear();
                _s.Befriend(v, 1);
                break;
        }
    }

    /// <summary>
    /// "talk:KEY:N" has a talk with somebody (one of the village's nine, "merchant", "stranger" or "passing") who's a
    /// friend of N hearts, with what there is to say; "talk:KEY:N:TOPIC" has the farmer say that, ":TOPIC:said" is the
    /// answer to it, ":TOPIC:ask" what they ask back, and ":TOPIC:reply1" what they say to the first answer.
    /// </summary>
    void DevTopics(string menu)
    {
        var words = menu.Split(':');
        string key = words.Length > 1 ? words[1] : "hanne", topic = words.Length > 3 ? words[3] : "", more = words.Length > 4 ? words[4] : "";
        int n = words.Length > 2 && int.TryParse(words[2], out int h) ? h : 3;
        if (_s.Somebody(key) is { } known) (known.Friendship, known.TalkedToday, known.GiftToday) = (n * 10, true, true);
        if (key is "bruno" or "witch" or "merchant") DevTalk("talk" + key);
        else
        {
            var a = DevFriend(VillagerDb.FolkByKey(key) != null ? key : "hanne", n);
            if (key is "stranger" or "passing" && a != null)
            {
                // Somebody of another village, or somebody on the way to one.
                SyncPassing();
                if (_villagerActors.FirstOrDefault(x => x.Data.Folk == null && x.Data.Passing == (key == "passing")) is not { } other) return;
                other.ComeOut();
                other.Pos = a.Pos;
                a.Pos += new Vector2(0, -60);
                a = other;
            }
            if (a == null) return;
            if (Bonds.Of(a.Data) is { } nature) a.Data.Bond.Scenes.AddRange(nature.Scenes.Select(c => c.Id));
            TalkTo(a);
        }
        if (_with is not { } p) return;
        // (Something's been said before, so that not everything has a star.)
        var all = Talks.For(p.Person);
        foreach (var t in all.Take(all.Count / 4)) if (t.Id != topic) p.Person.Bond.Told[t.Id] = Talks.Remembered(_s.Clock.TotalDays - 2, 0);
        _mode = Mode.Villager;
        StartTopics(p);
        _box.SkipAll();
        if (topic == "" || all.FirstOrDefault(t => t.Id == topic) is not { } it || _talk is not { } talk) return;
        if (more == "")
        {
            _box.Utter(new TalkBox.Line(Talks.Fill(_s, p.Person, it.Say)) { About = it.About }, () => Hear(p, talk.Say(it, _ev)));
            return;
        }
        Hear(p, talk.Say(it, _ev));
        if (more == "said") return;
        _box.SkipAll();
        if (more.StartsWith("reply")) Hear(p, talk.Reply(more[^1] - '1', _ev));
    }

    void DevPeople(string key)
    {
        int nth = 0;
        foreach (var v in _s.Villagers.Where(v => v.Folk != null))
        {
            v.Friendship = v.Folk == key ? 74 : 12 + nth++ * 11;
            _s.Bump("met:v" + v.Id);
            var scenes = Bonds.Of(v)!.Scenes;
            v.Bond.Scenes.AddRange(scenes.Where(c => c.Hearts <= v.Hearts && (v.Folk == key || nth % 3 != 0)).Select(c => c.Id));
            if (v.Folk == key) v.Bond.Known.AddRange(new[] { "honey", "bread", "radish", "beer", "cigarette", "egg", "trout", "sunflower", "pumpkin", "copper_ore", "cheese" });
        }
        foreach (var v in _s.Villagers.Where(v => v.Folk == null).Take(4)) v.Friendship = 14 + v.Id % 30;
        OpenBackpack(Backpack.Tab.People, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
        _backpack.DevPerson(_s, key);
    }
}
