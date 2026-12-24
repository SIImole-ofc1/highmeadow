using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// Visiting the four who can be courted at home: whoever knows one of them well enough is let in at the hours when
/// she's there, and she sees them to the door again when it's late.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Whoever the farmer is visiting at home.</summary>
    readonly HomeLife _homeLife = new();
    bool _homeClosing;

    /// <summary>For how much longer than a friend somebody she's going out with may stay, in minutes of the day.</summary>
    const int LateFor = 90;

    /// <summary>Whose home a door leads to just now: that of one of the four, when it isn't her shop's opening hours.</summary>
    Villager? HomeBehind(Building b) =>
        _s.HostessOf(b) is { } her && !(her.KeepsShop && VillagerDb.ShopOpen(_s.Clock.Minutes)) ? her : null;

    /// <summary>Whether she lets the farmer in just now; if not, what there is to hear at her door.</summary>
    bool LetIn(Villager her)
    {
        string? why = null;
        if (!Courting.Receives(_s, her))
        {
            // (Somebody who only knows her from the shop is told about the shop.)
            why = her.KeepsShop && her.Hearts < Courting.HomeFrom && her.Bond.Hurt == 0
                ? $"The {ShopSign(her)} is closed. It opens at 8 am." : Courting.AtTheDoor(_s, her);
        }
        else if (_villagerActors.FirstOrDefault(a => a.Data.Id == her.Id) is { Visible: true } out_ && Vector2.Distance(out_.Pos, _player.Pos) < 260
                 && Vector2.Distance(out_.Pos, TileCenter(new Point(out_.Home.DoorFront.X, out_.Home.DoorFront.Y))) > 40)
            why = $"{her.Name} isn't in. She's just over there!";
        if (why == null) return true;
        if (_shutNoticeT <= 0)
        {
            _shutNoticeT = 4;
            _hud.Notice(why, 4);
            Sfx("gate", 0.35f);
        }
        return false;
    }

    /// <summary>Keeps her going about her evening while the farmer is there, however they got in or out.</summary>
    void UpdateHome(float dt)
    {
        var w = _s.World;
        if (!w.IsHome || _s.Inside is not { } home || _s.HostessOf(home) is not { } her)
        {
            if (_homeLife.Room != null) _homeLife.Close();
            return;
        }
        if (_homeLife.Room != w)
        {
            SyncVillagers();
            _homeLife.Open(w, home, her, _villagerActors.FirstOrDefault(a => a.Data.Id == her.Id));
            _homeClosing = false;
            _view.Renderer.CatPetted = 99;
        }
        _homeLife.Update(dt, _player.Pos, _player.Sitting, _s.Clock.Minutes);
        foreach (var (sound, at, volume) in _homeLife.Heard)
        {
            if (sound == "voice") Voice(her, volume, at);
            else SfxAt(sound, at, volume, 0.05f);
        }
        _homeLife.Heard.Clear();
        _view.Renderer.CatPetted += dt;
        _view.Renderer.CatWatched = CatTile(w) is { } cat && Vector2.Distance(TileCenter(cat), _player.Pos) < 34;
        _view.Renderer.MiceShy = HomeRooms.PlanFor(w).Things.Any(t => t.Id == "home_mice" && Vector2.Distance(TileCenter(new Point(t.X, t.Y)), _player.Pos) < 30);

        // It's getting late.
        int to = Courting.Of(her)!.AtHome.To + (Courting.Together(her) ? LateFor : 0);
        if (_s.Clock.Minutes >= to && !_homeClosing && _mode == Mode.Playing)
        {
            _homeClosing = true;
            if (_player.Sitting) _player.StandUp();
            _hud.Notice($"It's late. {her.Name} sees you to the door. \"{HomeRooms.GoodNight(her.Folk!)}\"", 5);
            ExitBuilding();
        }
    }

    /// <summary>For screenshots and test runs: into somebody's home, however well she knows the farmer. "herhome:ilse", and ":sit", ":talk" or ":stand" after it.</summary>
    void DevHerHome(string menu, bool setHour)
    {
        var words = menu.Split(':');
        if (_s.Somebody(words[1]) is not { } v || Courting.Of(v) is not { } c || _s.Outdoors.BuildingById(v.HomeId) is not { } b) return;
        if (setHour) _s.Clock.Minutes = (c.AtHome.From + c.AtHome.To) / 2;
        DevFriend(words[1], Math.Max(v.Hearts, 5));
        _s.Visit(b, v);
        var e = WorldGen.RoomEntry(_s.World);
        _player.PlaceAt(e.X, e.Y, 1);
        UpdateHome(0);
        switch (words.Length > 2 ? words[2] : "")
        {
            case "sit":
                var (mine, hers) = _homeLife.Chairs(_player.Pos);
                _player.PlaceAt(mine.X, mine.Y, mine.Dir);
                SitInShop(new Point(mine.X, mine.Y));
                _homeLife.SitDown(hers);
                break;
            case "talk":
                StandBeside(_homeLife.Her!.Pos);
                TalkTo(_homeLife.Her);
                break;
        }
        SnapCamera();
    }
}
