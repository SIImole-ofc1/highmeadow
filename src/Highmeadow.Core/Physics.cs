namespace Highmeadow.Core;

/// <summary>
/// Tile collision for things that walk around. Positions are the centre of the feet, in pixels;
/// the collision box is a small rectangle around the feet. Walkers stay on their own height level
/// and only change level by taking the stairs.
/// </summary>
public static class Physics
{
    public const float HalfWidth = 5f;
    public const float HalfHeight = 3f;
    const float CornerAssist = 6f;

    /// <summary>Where a walker stands: their level, and the level of the stairs under them (or -1).</summary>
    public struct Footing
    {
        public int Level;
        public int Stairs;
        /// <summary>A swimmer: open water is as good as ground (see <see cref="World.Swimmable"/>).</summary>
        public bool Swim;

        public static Footing At(World w, float x, float y)
        {
            int tx = (int)MathF.Floor(x / World.Tile), ty = (int)MathF.Floor(y / World.Tile);
            var f = new Footing { Level = w.LevelAt(tx, ty), Stairs = -1 };
            if (w.GroundAt(tx, ty) == Ground.Stairs) f.Stairs = f.Level;
            return f;
        }

        /// <summary>Updates the footing after a step to (x, y).</summary>
        public void Step(World w, float x, float y)
        {
            int tx = (int)MathF.Floor(x / World.Tile), ty = (int)MathF.Floor(y / World.Tile);
            if (w.GroundAt(tx, ty) == Ground.Stairs)
            {
                Stairs = w.LevelAt(tx, ty);
            }
            else
            {
                Stairs = -1;
                Level = w.LevelAt(tx, ty);
            }
        }
    }

    public static bool Collides(World w, float x, float y) => Collides(w, x, y, Footing.At(w, x, y));

    public static bool Collides(World w, float x, float y, Footing f)
    {
        int x0 = (int)MathF.Floor((x - HalfWidth) / World.Tile);
        int x1 = (int)MathF.Floor((x + HalfWidth - 0.01f) / World.Tile);
        int y0 = (int)MathF.Floor((y - HalfHeight) / World.Tile);
        int y1 = (int)MathF.Floor((y + HalfHeight - 0.01f) / World.Tile);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
                if (!w.CanStand(tx, ty, f.Level, f.Stairs) && !(f.Swim && w.Swimmable(tx, ty, f.Level))) return true;
        return false;
    }

    /// <summary>Moves by (dx, dy) on flat ground, stopping at walls.</summary>
    public static (float X, float Y) Move(World w, float x, float y, float dx, float dy)
    {
        var f = Footing.At(w, x, y);
        return Move(w, x, y, dx, dy, ref f);
    }

    /// <summary>
    /// Moves by (dx, dy), stopping at walls and cliff edges. When walking straight into a corner,
    /// slides the walker sideways a little so they slip past it.
    /// </summary>
    public static (float X, float Y) Move(World w, float x, float y, float dx, float dy, ref Footing f)
    {
        float nx = Sweep(w, x, y, dx, horizontal: true, ref f);
        bool blockedX = MathF.Abs(nx - (x + dx)) > 0.001f;
        float ny = Sweep(w, nx, y, dy, horizontal: false, ref f);
        bool blockedY = MathF.Abs(ny - (y + dy)) > 0.001f;

        if (blockedX && dy == 0 && dx != 0)
            ny = Nudge(w, nx, ny, MathF.Sign(dx), horizontal: true, MathF.Abs(dx), f);
        else if (blockedY && dx == 0 && dy != 0)
            nx = Nudge(w, nx, ny, MathF.Sign(dy), horizontal: false, MathF.Abs(dy), f);

        f.Step(w, nx, ny);
        return (nx, ny);
    }

    static float Sweep(World w, float x, float y, float d, bool horizontal, ref Footing f)
    {
        float remaining = d;
        while (MathF.Abs(remaining) > 0.0001f)
        {
            float step = MathF.Abs(remaining) > 1f ? MathF.Sign(remaining) : remaining;
            float tx = horizontal ? x + step : x;
            float ty = horizontal ? y : y + step;
            if (Collides(w, tx, ty, f)) break;
            x = tx;
            y = ty;
            f.Step(w, x, y);
            remaining -= step;
        }
        return horizontal ? x : y;
    }

    // ───────────────────────── Jumping ─────────────────────────

    /// <summary>The furthest a hop carries a jumper, in pixels: two tiles of bushes, or down (or up) one cliff.</summary>
    public const float HopReach = 44f;

    /// <summary>
    /// Where a jump carries someone heading in direction dir from (x, y) when the way is blocked:
    /// over low things (bushes, rocks, fences, logs), across a narrow stream, down off a ledge or
    /// up onto one, to the first spot past it where they can stand. Null when there's no such spot
    /// in reach, or something tall (a tree, a wall, a building) is in the way, or the level changes
    /// by more than one.
    /// </summary>
    public static (float X, float Y, Footing Foot)? HopTarget(World w, float x, float y, float dirX, float dirY, Footing f, bool high = false)
    {
        float len = MathF.Sqrt(dirX * dirX + dirY * dirY);
        if (len < 0.01f) return null;
        dirX /= len;
        dirY /= len;
        bool crossed = false;
        for (float d = 2; d <= (high ? HighHopReach : HopReach); d += 2)
        {
            float px = x + dirX * d, py = y + dirY * d;
            if (!AirPassable(w, px, py, high)) return null;
            var at = Footing.At(w, px, py);
            if (w.GroundAt((int)MathF.Floor(px / World.Tile), (int)MathF.Floor(py / World.Tile)) == Ground.Stairs) at.Level = f.Level;
            if (Math.Abs(at.Level - f.Level) > 1) return null;
            if (Collides(w, px, py, at))
            {
                crossed = true;
                continue;
            }
            // A free spot: worth hopping to only if something was cleared on the way (or the level changed).
            if (crossed || at.Level != f.Level) return (px, py, at);
        }
        return null;
    }

    /// <summary>
    /// How far a double jump's hop carries a jumper: high enough to clear trees, boulders and big
    /// rocks (but never a building or a wall), up to four tiles of them.
    /// </summary>
    public const float HighHopReach = 68f;

    /// <summary>
    /// True when nothing tall is under a jumper's feet box here: only open ground, low things, cliff
    /// edges or water. A high jumper (a double jump) also passes over trees, boulders and the like.
    /// </summary>
    /// <summary>
    /// Whether something thrown stops at this tile. An arrow flies low: walls, cliffs, buildings and
    /// anything tall stop it. A lobbed bomb or boulder sails over trees and fences, but not through walls.
    /// Water stops neither.
    /// </summary>
    public static bool StopsMissile(World w, int tx, int ty, bool lobbed = false)
    {
        if (!w.InBounds(tx, ty)) return true;
        var g = w.GroundAt(tx, ty);
        if (g is Ground.Wall or Ground.Backdrop) return true;
        if (w.BuildingAt(tx, ty) is { } b && b.Kind != BuildingKind.FishPond) return true;
        if (lobbed) return false;
        if (g == Ground.Cliff) return true;
        var o = w.ObjectAt(tx, ty);
        return World.IsSolidObject(o) && !World.IsLowObject(o);
    }

    /// <summary>
    /// What's in the way of somebody on a broom, a little above the ground: walls, buildings and anything too tall to
    /// jump, such as trees. Water, fences, bushes and the edges of the terraces aren't.
    /// </summary>
    public static bool StopsFlight(World w, int tx, int ty) =>
        !w.InBounds(tx, ty) || w.GroundAt(tx, ty) != Ground.Cliff && StopsMissile(w, tx, ty)
        || w.BuildingAt(tx, ty) != null && !w.OnJetty(tx, ty) || World.IsSolidObject(w.ObjectAt(tx, ty)) && !World.IsLowObject(w.ObjectAt(tx, ty));

    /// <summary>Whether a monster at one spot can see (and so shoot or throw at) another: nothing stops a missile between them.</summary>
    public static bool ClearShot(World w, float ax, float ay, float bx, float by, bool lobbed = false)
    {
        float dx = bx - ax, dy = by - ay;
        int steps = Math.Max(1, (int)(MathF.Sqrt(dx * dx + dy * dy) / 4));
        int endX = (int)MathF.Floor(bx / World.Tile), endY = (int)MathF.Floor(by / World.Tile);
        for (int i = 1; i < steps; i++)
        {
            int tx = (int)MathF.Floor((ax + dx * i / steps) / World.Tile), ty = (int)MathF.Floor((ay + dy * i / steps) / World.Tile);
            if (tx == endX && ty == endY) continue;
            if (StopsMissile(w, tx, ty, lobbed)) return false;
        }
        return true;
    }

    static bool AirPassable(World w, float x, float y, bool high = false)
    {
        int x0 = (int)MathF.Floor((x - HalfWidth) / World.Tile);
        int x1 = (int)MathF.Floor((x + HalfWidth - 0.01f) / World.Tile);
        int y0 = (int)MathF.Floor((y - HalfHeight) / World.Tile);
        int y1 = (int)MathF.Floor((y + HalfHeight - 0.01f) / World.Tile);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                if (!w.InBounds(tx, ty)) return false;
                var g = w.GroundAt(tx, ty);
                if (g is Ground.Backdrop or Ground.Wall) return false;
                if (w.BuildingAt(tx, ty) != null && !w.OnJetty(tx, ty)) return false;
                ref var o = ref w.ObjectAt(tx, ty);
                if (World.IsSolidObject(o) && !World.IsLowObject(o) && !(high && o.Type != ObjType.Placed)) return false;
            }
        return true;
    }

    // Returns the new perpendicular coordinate after nudging around a corner.
    static float Nudge(World w, float x, float y, float dir, bool horizontal, float speed, Footing f)
    {
        for (int k = 1; k <= CornerAssist; k++)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float px = horizontal ? x + dir : x + side * k;
                float py = horizontal ? y + side * k : y + dir;
                if (Collides(w, px, py, f)) continue;
                // Make sure the lane between here and there is open.
                float sx = horizontal ? x : x + side * k;
                float sy = horizontal ? y + side * k : y;
                if (Collides(w, sx, sy, f)) continue;
                float step = MathF.Min(speed, k);
                return horizontal ? y + side * step : x + side * step;
            }
        }
        return horizontal ? y : x;
    }
}
