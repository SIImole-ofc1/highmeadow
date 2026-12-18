using Highmeadow.Core.Net;
using Highmeadow.Play;

namespace Highmeadow.Scenes;

/// <summary>
/// Friends while playing: the friends window (O, or the pause menu), private messages showing in the chat
/// (and "@Name hello" in the chat to answer), and telling friends which world this is, with its join
/// code while it's open to friends.
/// </summary>
public sealed partial class PlayScene
{
    FriendsPanel? _friendsMade;
    bool _friendsFromPause;

    FriendsPanel FriendsWin => _friendsMade ??= new FriendsPanel(_g) { JoinWorld = JoinFriendWorld };

    MusicPanel? _songsMade;
    /// <summary>The song list (J).</summary>
    MusicPanel SongsWin => _songsMade ??= new MusicPanel(_g);

    void OpenFriends(bool fromPause, string? talkTo = null)
    {
        StopFishing();
        _friendsFromPause = fromPause;
        FriendsWin.Open(talkTo);
        _mode = Mode.Friends;
        Sfx("menu");
    }

    void UpdateFriends(float dt)
    {
        Idle(dt);
        if (FriendsWin.Update(dt) || _mode != Mode.Friends) return;
        if (_friendsFromPause) OpenPause(2);
        else _mode = Mode.Playing;
    }

    /// <summary>Every frame: where this farmer is, for friends; and anything new from them.</summary>
    void FriendsTick()
    {
        var friends = _g.Friends;
        friends.World = IsGuest ? _guestWorld ?? "" : _s.Name;
        friends.Code = IsHosting && _net!.Code is { } code ? code : IsGuest ? _g.Settings.LastCode : "";
        while (friends.News.TryDequeue(out var news))
        {
            if (news.From != null)
            {
                var here = FarmerNamed(news.From);
                AddChat(new ChatLine { Name = news.From, Text = news.Text[(news.From.Length + 2)..], Private = true, Look = here?.Look, Crown = here?.Owner ?? false });
                _hud.Notice($"Message from {news.From}: O to answer.", 4);
                Sfx("select", 0.6f);
            }
            else _hud.Notice(news.Text, 4);
        }
    }

    /// <summary>"@Robin see you at the river": a private message from the chat line. Returns true if it was one.</summary>
    bool PrivateFromChat(string text)
    {
        if (!text.StartsWith('@') || !_g.Settings.SignedIn) return false;
        int space = text.IndexOf(' ');
        string to = space < 0 ? text[1..] : text[1..space], said = space < 0 ? "" : text[(space + 1)..].Trim();
        if (to.Length == 0) return false;
        var friend = _g.Friends.Friends.FirstOrDefault(f => string.Equals(f.Name, to, StringComparison.OrdinalIgnoreCase));
        if (friend == null)
        {
            _hud.Notice($"{to} isn't one of your friends. Press O to add them.");
            Sfx("fail", 0.5f);
            return true;
        }
        if (said.Length == 0) return true;
        AddChat(new ChatLine { Name = "to " + friend.Name, Text = said, Private = true, Look = _player.Look });
        var send = _g.Friends.Send(friend.Name, said);
        _ = send.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully && !t.Result.Ok) _g.Friends.News.Enqueue(("Not sent: " + t.Result.Error, null));
        });
        return true;
    }

    /// <summary>Off to a friend's world: this one is saved (or this farmer kept by the host) and left.</summary>
    void JoinFriendWorld(string code)
    {
        SaveNow();
        StopNet(null);
        _g.SwitchTo(new JoinScene(_g, new TitleBackdrop(_g), code));
    }
}
