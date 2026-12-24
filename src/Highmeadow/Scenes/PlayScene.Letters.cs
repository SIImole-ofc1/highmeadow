using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>Letters from whoever has fallen for the farmer: they're on the step in the morning, and can be read again on her page.</summary>
public sealed partial class PlayScene
{
    readonly LetterView _letter = new();
    /// <summary>On the step, and not opened yet.</summary>
    readonly Queue<(Villager From, string Id)> _post = new();
    float _postIn = 2;
    bool _letterFromPack, _postLooked;

    /// <summary>The post has been: whatever was written yesterday is here.</summary>
    void FetchPost()
    {
        foreach (var l in Courting.Post(_s)) _post.Enqueue(l);
        _postIn = 1.6f;
    }

    /// <summary>With nothing else going on, the first of them is opened.</summary>
    void UpdatePost(float dt)
    {
        // (Left off in the morning, with one still lying there.)
        if (!_postLooked)
        {
            _postLooked = true;
            if (_s.Clock.Minutes < 9 * 60) FetchPost();
        }
        if (_post.Count == 0 || _mode != Mode.Playing || _enterFade > 0 || _fade > 0 || _fishing.Active || _courtToast.Busy || _heartToast.Busy || _levelUp.Busy || _shopNews.Busy) return;
        // (Nobody reads in the middle of a fight.)
        if (_monsters.Any(m => Microsoft.Xna.Framework.Vector2.Distance(m.Pos, _player.Pos) < 150)) return;
        _postIn -= dt;
        if (_postIn > 0) return;
        var (from, id) = _post.Dequeue();
        _postIn = 1.2f;
        OpenLetter(from, id, sealedYet: true);
    }

    void OpenLetter(Villager from, string id, bool sealedYet)
    {
        _letterFromPack = !sealedYet;
        _letter.Show(from, id, sealedYet);
        _mode = Mode.Letter;
    }

    void UpdateLetter(float dt)
    {
        Idle(dt);
        if (_letter.Update(dt, In, (n, v) => Sfx(n, v))) return;
        _useLocked = _interactUsed = true;
        _mode = _letterFromPack ? Mode.Backpack : Mode.Playing;
        if (_letterFromPack) return;
        _hud.Info("The letter is on her page now, under People.");
    }

    void DrawLetter(SpriteBatch sb, float t)
    {
        if (_letterFromPack) _backpack.Draw(sb, _s, t);
        _letter.Draw(sb, t);
    }
}
