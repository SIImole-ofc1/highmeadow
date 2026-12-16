using Highmeadow.Art;
using Highmeadow.Core;

namespace Highmeadow.Scenes;

public sealed partial class PlayScene
{
    /// <summary>
    /// The bot tries on every hair style for a frame, half of them as a female farmer in make-up
    /// with freckles or a beauty mark, under a hat and without, then puts its own look back.
    /// </summary>
    IEnumerable<float> BotLooks()
    {
        var own = _s.Look.Clone();
        int painted = 0;
        for (int style = 0; style < Appearance.HairStyleCount; style++)
        {
            var look = own.Clone();
            look.HairStyle = style;
            look.HairColor = style % Appearance.HairColorCount;
            look.Body = style % 2;
            look.Lips = style % Appearance.LipCount;
            look.Shadow = (style + 1) % Appearance.ShadowCount;
            look.Blush = style % Appearance.BlushCount;
            look.Marks = style % Appearance.MarkCount;
            look.Hat = style % 3 == 0 ? "" : "straw_hat";
            _s.Look = look;
            _player.Look = look;
            yield return 0.02f;
            var sheet = Sprites.FarmerSheet(look);
            if (sheet.Width == Sprites.FarmerW * Sprites.FarmerFrames) painted++;
        }
        BotCheck(painted == Appearance.HairStyleCount, $"wore all {Appearance.HairStyleCount} hair styles ({painted})");
        BotCheck(Sprites.HairStyleNames.Length == Appearance.HairStyleCount && Sprites.HairColorNames.Length == Appearance.HairColorCount
            && Sprites.LipNames.Length == Appearance.LipCount && Sprites.ShadowNames.Length == Appearance.ShadowCount
            && Sprites.BlushNames.Length == Appearance.BlushCount && Sprites.MarkNames.Length == Appearance.MarkCount,
            "every look choice has a name");
        _s.Look = own;
        _player.Look = own;
    }
}
