using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The farmer's look: body, the newer hair, make-up and marks.</summary>
public class AppearanceTests
{
    [Fact]
    public void The_people_already_in_a_valley_keep_their_looks()
    {
        // Merchants and villagers are drawn from a seed; the newer hair and faces must not change them.
        for (int seed = 0; seed < 600; seed++)
        {
            var a = Appearance.Random(new Random(seed));
            Assert.InRange(a.HairStyle, 0, 8);
            Assert.InRange(a.HairColor, 0, 10);
            Assert.Equal(0, a.Body);
            Assert.Equal(0, a.Lips + a.Shadow + a.Blush + a.Marks);
        }
    }

    [Fact]
    public void Make_up_shows_only_on_a_female_farmer()
    {
        var a = new Appearance { Lips = 2, Shadow = 3, Blush = 1, Marks = 1 };
        Assert.Equal(0, a.LipsShown + a.ShadowShown + a.BlushShown);
        a.Body = 1;
        Assert.True(a.Female);
        Assert.Equal((2, 3, 1), (a.LipsShown, a.ShadowShown, a.BlushShown));
    }

    [Fact]
    public void Every_part_of_the_face_changes_the_picture_key()
    {
        var a = new Appearance();
        var keys = new HashSet<string> { a.Key };
        a.Body = 1; Assert.True(keys.Add(a.Key));
        a.Lips = 1; Assert.True(keys.Add(a.Key));
        a.Shadow = 1; Assert.True(keys.Add(a.Key));
        a.Blush = 1; Assert.True(keys.Add(a.Key));
        a.Marks = 1; Assert.True(keys.Add(a.Key));
        a.HairStyle = Appearance.HairStyleCount - 1; Assert.True(keys.Add(a.Key));
    }

    [Fact]
    public void The_new_look_is_kept_in_the_save()
    {
        var look = new Appearance { Body = 1, HairStyle = 18, HairColor = 19, Lips = 7, Shadow = 4, Blush = 2, Marks = 3 };
        var s = GameState.NewGame(7, "Fernbrook", look);
        var back = SaveSystem.FromData(SaveSystem.ToData(s)).Look;
        Assert.Equal(look.Key, back.Key);
    }
}
