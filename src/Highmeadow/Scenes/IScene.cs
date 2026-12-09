using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>One screen of the game: the title or the farm.</summary>
public interface IScene
{
    void Update(float dt);

    /// <summary>Draws into the 480x270 view. The scene begins and ends its own sprite batches.</summary>
    void Draw(SpriteBatch sb);
}
