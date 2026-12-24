using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// Achievements: counting what happens, checking once a second for goals just reached,
/// the banner that slides in when one is, and the page in the pause menu.
/// </summary>
public sealed partial class PlayScene
{
    readonly AchievementsPanel _achPanel = new();
    readonly AchievementToast _achToast = new();
    float _achCheck;
    bool _achFirstCheck = true;

    /// <summary>Marks the achievements just reached and lines up a banner for each.</summary>
    void CheckAchievements()
    {
        bool first = _achFirstCheck;
        _achFirstCheck = false; // before HandleEvents below, which checks again
        var got = Achievements.CheckNew(_s);
        // Prizes: for those just reached, and for any reached before there were prizes.
        var owed = Achievements.All.Where(a => _s.Achieved.ContainsKey(a.Id) && !_s.PrizeClaimed(a.Id)).ToList();
        var prizes = new Dictionary<string, Prize>();
        foreach (var a in owed) prizes[a.Id] = _s.ClaimPrize(a, _ev);
        if (owed.Count > 0)
        {
            HandleEvents();
            _hud.SnapGold(_s.Gold - prizes.Values.Sum(p => p.Gold)); // the gold counter rolls up to the new total
        }
        var earlier = owed.Where(a => !got.Contains(a)).ToList();
        if (earlier.Count > 0)
        {
            int gold = earlier.Sum(a => prizes[a.Id].Gold), points = earlier.Sum(a => prizes[a.Id].Points);
            _achToast.AddNote("Prizes!", $"for {earlier.Count} achievement{(earlier.Count > 1 ? "s" : "")} already earned", "gold_bar",
                $"{gold:N0}g" + (points > 0 ? $" and {points} skill point{(points > 1 ? "s" : "")}" : "") + ", and more");
        }
        // An older world may arrive with a pile already earned: one banner for the lot.
        if (first && got.Count > 2) _achToast.AddNote("Achievements!", $"{got.Count} earned so far", got[^1].Icon);
        else foreach (var a in got) _achToast.Add(a, prizes.TryGetValue(a.Id, out var pr) ? pr.Text : null);
    }

    void UpdateAchievements(float dt)
    {
        if (_mode == Mode.Playing)
        {
            _achCheck -= dt;
            if (_achCheck <= 0)
            {
                _achCheck = 1;
                CheckAchievements();
            }
        }
        if (AchievementBannerShows && _achToast.Update(dt, wait: _fall != null)) Sfx("achieve", 0.7f);
    }

    /// <summary>Banners wait while a full page, a door or the night's fade is up.</summary>
    bool AchievementBannerShows =>
        _mode is not (Mode.Summary or Mode.FadeOut or Mode.FadeIn or Mode.Door or Mode.Pause or Mode.Controls
            or Mode.Settings or Mode.Achievements or Mode.Backpack or Mode.Teleport or Mode.Skills or Mode.Heart or Mode.Photo or Mode.BossFall);

    void DrawAchievementBanner(SpriteBatch sb, float t)
    {
        if (AchievementBannerShows) _achToast.Draw(sb, t);
    }

    void OpenAchievements(int page = 0)
    {
        CheckAchievements();
        _achPanel.Open(page);
        _mode = Mode.Achievements;
    }
}
