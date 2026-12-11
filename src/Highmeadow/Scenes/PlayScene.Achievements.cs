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
        var got = Achievements.CheckNew(_s);
        // An older world may arrive with a pile already earned: one banner for the lot.
        if (_achFirstCheck && got.Count > 2) _achToast.AddNote("Achievements!", $"{got.Count} earned so far", got[^1].Icon);
        else foreach (var a in got) _achToast.Add(a);
        _achFirstCheck = false;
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
        if (AchievementBannerShows && _achToast.Update(dt)) Sfx("achieve", 0.7f);
    }

    /// <summary>Banners wait while a full page, a door or the night's fade is up.</summary>
    bool AchievementBannerShows =>
        _mode is not (Mode.Summary or Mode.FadeOut or Mode.FadeIn or Mode.Door or Mode.Pause or Mode.Controls
            or Mode.Settings or Mode.Achievements or Mode.Backpack or Mode.Teleport or Mode.Skills);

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
