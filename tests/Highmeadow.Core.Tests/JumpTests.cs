using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Jumping: over low things and ledges but not trees, and treading bare soil back to grass.</summary>
public class JumpTests
{
    const int T = World.Tile;

    static bool Open(World w, int x, int y, int level) =>
        w.InBounds(x, y) && w.IsClear(x, y) && !w.IsSolid(x, y) && w.LevelAt(x, y) == level && w.GroundAt(x, y) is Ground.Grass or Ground.Path;

    /// <summary>A tile holding something matching, with open ground on the same level either side of it, east to west.</summary>
    static (int X, int Y) FindBetweenOpen(World w, Func<WorldObject, bool> match)
    {
        for (int y = w.Horizon + 2; y < w.Height - 2; y++)
            for (int x = 2; x < w.Width - 2; x++)
            {
                if (!match(w.ObjectAt(x, y))) continue;
                int level = w.LevelAt(x, y);
                if (Open(w, x - 1, y, level) && Open(w, x + 1, y, level) && Open(w, x + 2, y, level)
                    && w.LevelAt(x - 1, y - 1) == level && w.LevelAt(x + 1, y + 1) == level && !w.IsSolid(x - 1, y - 1) && !w.IsSolid(x - 1, y + 1))
                    return (x, y);
            }
        throw new InvalidOperationException("nothing like that in the world");
    }

    [Fact]
    public void A_jump_carries_over_a_log_that_blocks_walking()
    {
        var w = GameState.NewGame(1234).Outdoors;
        var (bx, by) = FindBetweenOpen(w, o => o.Type is ObjType.Log or ObjType.Stump);
        float px = (bx - 1) * T + 8, py = by * T + 8;
        var f = Physics.Footing.At(w, px, py);
        var (mx, _) = Physics.Move(w, px, py, 24, 0, ref f);
        Assert.True(mx + Physics.HalfWidth <= bx * T + 0.01f, "walking stops at the log");

        var hop = Physics.HopTarget(w, mx, py, 1, 0, f);
        Assert.NotNull(hop);
        Assert.True(hop.Value.X - Physics.HalfWidth >= (bx + 1) * T, "lands past the log");
        Assert.Equal(f.Level, hop.Value.Foot.Level);
    }

    [Theory]
    [InlineData(ObjType.Bush)]
    [InlineData(ObjType.BerryBush)]
    [InlineData(ObjType.Rock)]
    public void Bushes_and_small_rocks_are_walked_straight_through(ObjType type)
    {
        var w = GameState.NewGame(1234).Outdoors;
        var (bx, by) = FindBetweenOpen(w, o => o.Type == ObjType.None);
        w.ObjectAt(bx, by) = WorldObject.Of(type, 0, 1);
        Assert.False(w.IsSolid(bx, by));
        float px = (bx - 1) * T + 8, py = by * T + 8;
        var f = Physics.Footing.At(w, px, py);
        var (mx, _) = Physics.Move(w, px, py, 2 * T, 0, ref f);
        Assert.True(mx - Physics.HalfWidth >= (bx + 1) * T - 0.01f, $"walked through the {type} to {mx}");
    }

    [Fact]
    public void Trees_stop_a_jump()
    {
        var w = GameState.NewGame(1234).Outdoors;
        var (tx, ty) = FindBetweenOpen(w, o => o.Type is ObjType.Pine or ObjType.Oak or ObjType.Birch);
        float px = tx * T - Physics.HalfWidth - 0.5f, py = ty * T + 8;
        var f = Physics.Footing.At(w, px, py);
        Assert.Null(Physics.HopTarget(w, px, py, 1, 0, f));
    }

    [Fact]
    public void A_double_jump_sails_over_a_tree_but_never_a_building()
    {
        var w = GameState.NewGame(1234).Outdoors;
        var (tx, ty) = FindBetweenOpen(w, o => o.Type is ObjType.Pine or ObjType.Oak or ObjType.Birch);
        float px = tx * T - Physics.HalfWidth - 0.5f, py = ty * T + 8;
        var f = Physics.Footing.At(w, px, py);
        var hop = Physics.HopTarget(w, px, py, 1, 0, f, high: true);
        Assert.NotNull(hop);
        Assert.True(hop.Value.X - Physics.HalfWidth >= (tx + 1) * T, "lands past the tree");

        // Straight at the cabin's wall, even a double jump finds nowhere to go.
        var cabin = w.Buildings.First();
        float cx = cabin.X * T - Physics.HalfWidth - 0.5f, cy = (cabin.Y + cabin.H - 1) * T + 8;
        var at = Physics.Footing.At(w, cx, cy);
        Assert.Null(Physics.HopTarget(w, cx, cy, 1, 0, at, high: true));
    }

    [Fact]
    public void A_jump_drops_off_a_ledge_and_climbs_back_up()
    {
        var w = GameState.NewGame(1234).Outdoors;
        (int X, int Y)? cliff = null;
        for (int y = w.Horizon + 2; y < w.Height - 2 && cliff == null; y++)
            for (int x = 3; x < w.Width - 3 && cliff == null; x++)
            {
                if (w.GroundAt(x, y) != Ground.Cliff) continue;
                int low = w.LevelAt(x, y);
                bool ok = true;
                for (int dx = -1; dx <= 1; dx++)
                    ok &= w.GroundAt(x + dx, y) == Ground.Cliff && Open(w, x + dx, y - 1, low + 1) && Open(w, x + dx, y + 1, low);
                if (ok) cliff = (x, y);
            }
        Assert.NotNull(cliff);
        var (cx, cy) = cliff.Value;
        int lower = w.LevelAt(cx, cy);

        // Down: from the top edge, heading south.
        float px = cx * T + 8, top = cy * T - Physics.HalfHeight - 0.5f;
        var up = Physics.Footing.At(w, px, top);
        Assert.Equal(lower + 1, up.Level);
        var down = Physics.HopTarget(w, px, top, 0, 1, up);
        Assert.NotNull(down);
        Assert.Equal(lower, down.Value.Foot.Level);
        Assert.True(down.Value.Y - Physics.HalfHeight >= (cy + 1) * T, "lands below the cliff face");

        // Up: from the foot of the cliff, heading north.
        float bottom = (cy + 1) * T + Physics.HalfHeight + 0.5f;
        var foot = Physics.Footing.At(w, px, bottom);
        var climb = Physics.HopTarget(w, px, bottom, 0, -1, foot);
        Assert.NotNull(climb);
        Assert.Equal(lower + 1, climb.Value.Foot.Level);
        Assert.True(climb.Value.Y + Physics.HalfHeight <= cy * T, "lands on top of the ledge");
    }

    [Fact]
    public void Landing_on_bare_tilled_soil_treads_it_back_to_grass()
    {
        var s = GameState.NewGame(1234);
        var w = s.Outdoors;
        var (x, y) = FindTilled(w, clear: true);
        var ev = new List<GameEvent>();
        Assert.True(s.TreadDown(x, y, ev));
        Assert.Equal(Ground.Grass, w.GroundAt(x, y));
        Assert.Contains(ev, e => e.Kind == Fx.Tread && e.X == x && e.Y == y);

        // Planted soil and plain grass are left alone.
        var (px, py) = FindTilled(w, clear: true);
        w.Crops[w.Idx(px, py)] = new Crop("radish");
        Assert.False(s.TreadDown(px, py, ev));
        Assert.Equal(Ground.Tilled, w.GroundAt(px, py));
        Assert.False(s.TreadDown(x, y, ev));
    }

    static (int X, int Y) FindTilled(World w, bool clear)
    {
        for (int y = 0; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
                if (w.GroundAt(x, y) == Ground.Tilled && (!clear || w.IsClear(x, y))) return (x, y);
        throw new InvalidOperationException("no tilled soil");
    }
}
