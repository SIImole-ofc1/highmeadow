using Highmeadow.Core;

namespace Highmeadow.Play;

/// <summary>
/// Whether everything the game has to tell fits where it's told: every description of a thing, a building, a step on the
/// level-up tree, an achievement and a setting, measured with the letters it's written in against the room it has on its page.
/// The self-play asks (part "guide"), so that no sentence is ever cut off in the middle.
/// </summary>
static class TextFit
{
    /// <summary>Whatever is too long for its place: where, and what.</summary>
    public static List<string> TooLong(SettingsMenu settings) =>
        Backpack.TooLong()
            .Concat(ShopMenu.TooLong())
            .Concat(SkillTree.TooLong())
            .Concat(WorksMenu.TooLong())
            .Concat(AchievementsPanel.TooLong())
            .Concat(settings.TooLong())
            .Distinct().ToList();
}
