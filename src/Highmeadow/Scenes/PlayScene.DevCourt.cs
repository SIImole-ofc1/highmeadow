using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>Courting for screenshots and the test bot. None of it saves.</summary>
public sealed partial class PlayScene
{
    /// <summary>Has everything done that matters to her, and her first chapters told: she can be asked.</summary>
    void DevWon(Villager v, int hearts = 8)
    {
        if (Courting.Of(v) is not { } c) return;
        v.Friendship = Math.Max(v.Friendship, hearts * 10);
        foreach (var st in c.Steps) v.Bond.Court[st.Id] = st.Count;
        foreach (var scene in Bonds.Of(v)!.Scenes.Where(x => x.Hearts <= hearts && !v.Bond.Scenes.Contains(x.Id))) v.Bond.Scenes.Add(scene.Id);
        v.Bond.CourtNews.Clear();
        _s.CourtSteps.Clear();
        _s.NewHearts.Clear();
    }

    /// <summary>
    /// "court:KEY:WHAT" is something out of falling in love with one of the four: "won" (she can be asked), "asking[:title|ask|answerN]",
    /// "us" and "hug" (together), "evening[:ask|answerN]" at her table, "two" (with a sweetheart already), "taken", "out" (it has come
    /// out), "hurt[:N]", "sorry[:N]", "part", "mended", "step", "together" (their banners), "walk", "race[:SECONDS]", "dusk" (what she does then), "till[:sell][N]" (her shop when
    /// she's cross), "letter:N[again]" and "page[:hurt|:new][LINES]".
    /// </summary>
    void DevCourt(string menu)
    {
        var words = menu.Split(':');
        string key = words.Length > 1 ? words[1] : "marigold", what = words.Length > 2 ? words[2] : "won", more = words.Length > 3 ? words[3] : "";
        int n = int.TryParse(new string(more.Where(char.IsDigit).ToArray()), out int d) ? d : -1;
        if (what == "evening")
        {
            DevHerHome($"herhome:{key}:sit", _g.Dev.Hour == null);
            if (_homeLife.Her is not { } h) return;
            TalkTo(h);
            StartCourting(_with!, TalkChoice.Evening);
            _box.HurryUp();
            _devVeil = more.Length == 0 ? 1 : more == "ask" ? 2 : 3;
            _devPick = Math.Max(0, n - 1);
            return;
        }
        if (DevFriend(key, 8) is not { } a) return;
        var v = a.Data;
        DevWon(v);
        var other = _s.Somebody(key == "marigold" ? "hanne" : "marigold")!;
        switch (what)
        {
            case "won":
                TalkTo(a);
                break;
            case "asking":
                TalkTo(a);
                var scene = Courting.Of(v)!.Asking;
                PaintChapter(a, scene, now: true);
                StartChapter(a, scene);
                var c = _chapter!;
                (c.Step, c.T) = (ChapterStep.Title, 0);
                if (more is "" or "title") break;
                (c.Step, c.T) = (ChapterStep.Tell, 0);
                _box.Open(_with!.Who);
                _box.Say(Told(scene.Say));
                _box.Ask(scene.Replies.Select(r => r.Label).ToArray());
                _box.SkipAll();
                if (more == "ask") break;
                c.Step = ChapterStep.Answer;
                c.Reply = Math.Clamp(n - 1, 0, 2);
                _box.Say(Told(scene.Replies[c.Reply].Answer.Concat(scene.End).ToArray()));
                break;
            case "us" or "hug" or "part":
                Courting.Begin(_s, v);
                TalkTo(a);
                StartCourting(_with!, TalkChoice.Us);
                _box.SkipAll();
                if (what == "hug") Hold(_with!, false);
                if (what == "part") { AskToPart(_with!); _box.SkipAll(); }
                break;
            case "two" or "taken" or "out":
                DevWon(other);
                Courting.Begin(_s, other);
                TalkTo(a);
                StartCourting(_with!, TalkChoice.AskHer);
                _box.SkipAll();
                if (what == "taken") _box.Say(Courting.Fill(Courting.Of(v)!.Taken, other.Name, v));
                if (what == "out") ComesOut(_with!, other);
                break;
            case "hurt" or "sorry":
                Courting.FoundOut(_s, v, other);
                v.Bond.Hurt = n > 0 ? n : 100;
                _s.NewHearts.Clear();
                if (more == "walk") break;
                TalkTo(a);
                if (what == "sorry") { SaySorry(_with!); _box.SkipAll(); }
                break;
            case "mended": _courtToast.Mended(v, FaceOf(BustOf(v))); break;
            case "together": Courting.Begin(_s, v); _courtToast.Together(v, FaceOf(MyBust), FaceOf(BustOf(v))); break;
            case "step":
                var step = Courting.Of(v)!.Steps[Math.Clamp(n, 0, 3)];
                v.Bond.Court[step.Id] = Math.Max(1, step.Count - 1);
                _courtToast.Step(v, step, FaceOf(BustOf(v)));
                break;
            case "walk":
                Courting.Begin(_s, v);
                StartWalk(a);
                _walk!.NextWords = 0.4f;
                break;
            case "race":
                StartRace(a);
                if (_race is { } r && n > 0) r.T = -0.1f;
                break;
            case "till":
                Courting.FoundOut(_s, v, other);
                v.Bond.Hurt = n > 0 ? n : 100;
                DevShop($"shopin:{(key == "hanne" ? "baker" : "seeds")}:{(more.Contains("sell") ? "sell" : "buy")}", _g.Dev.Hour == null);
                break;
            case "letter":
                int nth = Math.Clamp(n, 1, 5) - 1;
                string id = Courting.Of(v)!.Letters[nth].Id;
                if (!v.Bond.Letters.Contains(id)) v.Bond.Letters.Add(id);
                OpenLetter(v, id, sealedYet: !more.Contains("again"));
                break;
            case "page":
                Courting.Begin(_s, v);
                v.Bond.Letters.Clear();
                foreach (var l in Courting.Of(v)!.Letters.Take(3)) v.Bond.Letters.Add(l.Id);
                if (more.Contains("hurt")) { Courting.FoundOut(_s, v, other); v.Bond.Hurt = 70; }
                if (more.Contains("new")) { v.Bond.Since = 0; v.Bond.Letters.Clear(); v.Bond.Court.Clear(); v.Bond.Court[Courting.Of(v)!.Steps[0].Id] = 2; v.Bond.Court[Courting.Of(v)!.Steps[1].Id] = 9; }
                OpenBackpack(Backpack.Tab.People, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
                _backpack.DevPerson(_s, key);
                if (n > 0) _backpack.DevReadOn(n);
                break;
            case "dusk":
                _s.Clock.Minutes = _g.Dev.Hour == null ? key == "ilse" ? 18 * 60 + 30 : 17 * 60 + 30 : _s.Clock.Minutes;
                UpdateDusk(0.01f);
                if (a.Post is { } post) { a.Pos = post - new Vector2(4, 0); _player.PlaceAt((int)(post.X / 16) - 2, (int)(post.Y / 16), 3); SnapCamera(); }
                break;
        }
    }

    // For pictures of an evening: 1 at the table, 2 with something to say, 3 her answer.
    int _devVeil, _devPick;

    void DevEvening()
    {
        if (_devVeil == 0 || _tender is not { } t) return;
        if (_box.Uttering) { _box.HurryUp(); return; }
        if (VeilBusy) return;
        if (!_player.Sitting || t.Pick == null)
        {
            _box.SkipAll();
            if (t.Then is { } then) { t.Then = null; then(); }
            return;
        }
        if (_devVeil >= 2) _box.SkipAll();
        if (_devVeil == 3 && _box.Asking) t.Pick(_devPick);
        _devVeil = 0;
    }
}
