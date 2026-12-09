namespace Highmeadow.Core;

/// <summary>
/// Tile collision for things that walk around. Positions are the centre of the feet, in pixels;
/// the collision box is a small rectangle around the feet.
/// </summary>
public static class Physics
{
    public const float HalfWidth = 5f;
    public const float HalfHeight = 3f;
    const float CornerAssist = 6f;

    public static bool Collides(World w, float x, float y)
    {
        int x0 = (int)MathF.Floor((x - HalfWidth) / World.Tile);
        int x1 = (int)MathF.Floor((x + HalfWidth - 0.01f) / World.Tile);
        int y0 = (int)MathF.Floor((y - HalfHeight) / World.Tile);
        int y1 = (int)MathF.Floor((y + HalfHeight - 0.01f) / World.Tile);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
                if (w.IsSolid(tx, ty)) return true;
        return false;
    }

    /// <summary>
    /// Moves by (dx, dy), stopping at walls. When walking straight into a corner,
    /// slides the walker sideways a little so they slip past it.
    /// </summary>
    public static (float X, float Y) Move(World w, float x, float y, float dx, float dy)
    {
        float nx = Sweep(w, x, y, dx, horizontal: true);
        bool blockedX = MathF.Abs(nx - (x + dx)) > 0.001f;
        float ny = Sweep(w, nx, y, dy, horizontal: false);
        bool blockedY = MathF.Abs(ny - (y + dy)) > 0.001f;

        if (blockedX && dy == 0 && dx != 0)
            ny = Nudge(w, nx, ny, MathF.Sign(dx), horizontal: true, MathF.Abs(dx));
        else if (blockedY && dx == 0 && dy != 0)
            nx = Nudge(w, nx, ny, MathF.Sign(dy), horizontal: false, MathF.Abs(dy));

        return (nx, ny);
    }

    static float Sweep(World w, float x, float y, float d, bool horizontal)
    {
        float remaining = d;
        while (MathF.Abs(remaining) > 0.0001f)
        {
            float step = MathF.Abs(remaining) > 1f ? MathF.Sign(remaining) : remaining;
            float tx = horizontal ? x + step : x;
            float ty = horizontal ? y : y + step;
            if (Collides(w, tx, ty)) break;
            x = tx;
            y = ty;
            remaining -= step;
        }
        return horizontal ? x : y;
    }

    // Returns the new perpendicular coordinate after nudging around a corner.
    static float Nudge(World w, float x, float y, float dir, bool horizontal, float speed)
    {
        for (int k = 1; k <= CornerAssist; k++)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float px = horizontal ? x + dir : x + side * k;
                float py = horizontal ? y + side * k : y + dir;
                if (Collides(w, px, py)) continue;
                // Make sure the lane between here and there is open.
                float sx = horizontal ? x : x + side * k;
                float sy = horizontal ? y + side * k : y;
                if (Collides(w, sx, sy)) continue;
                float step = MathF.Min(speed, k);
                return horizontal ? y + side * step : x + side * step;
            }
        }
        return horizontal ? y : x;
    }
}
