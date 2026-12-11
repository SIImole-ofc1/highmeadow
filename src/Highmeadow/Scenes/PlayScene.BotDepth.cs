using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Play;

namespace Highmeadow.Scenes;

/// <summary>The bot's checks of the sun's shadows and the side faces of things that stand up.</summary>
public sealed partial class PlayScene
{
    IEnumerable<float> BotDepth()
    {
        Sun.Set(8, 0, Weather.Sunny, false);
        float morning = Sun.Skew, morningLen = Sun.Length, sunny = Sun.Alpha;
        Sun.Set(13, 0, Weather.Sunny, false);
        float noonLen = Sun.Length;
        Sun.Set(18, 0, Weather.Sunny, false);
        float evening = Sun.Skew;
        BotCheck(morning < 0 && evening > 0 && noonLen < morningLen,
            $"shadows lean west in the morning ({morning:0.00}), east in the evening ({evening:0.00}) and are shortest at noon");
        Sun.Set(13, 0, Weather.Rain, false);
        float rainy = Sun.Alpha;
        Sun.Set(13, 1, Weather.Sunny, false);
        float night = Sun.Alpha;
        Sun.Set(13, 0, Weather.Sunny, true);
        float indoors = Sun.Alpha;
        BotCheck(sunny > 0.2f && rainy < sunny && night == 0 && indoors == 0, $"shadows are faint in rain ({rainy:0.00}), gone at night and indoors");

        // The cabin's side walls: each row one colour, the colour at the wall's edge.
        var cabin = Sprites.Cabin[0];
        var (left, right) = Sprites.Faces(cabin);
        BotCheck(left.Width == cabin.Width && right.Height == cabin.Height, "the cabin has left and right side faces");
        yield return 0.05f;
    }
}
