using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// Where the doorway is in each building that can be gone into, in world pixels: what the farmer
/// walks into. The cabin, a house and a village shop have a wooden door that swings open, a castle a portcullis
/// that is drawn up, and a crypt's doorway stands open always. Each is centred on the building's
/// door tile.
/// </summary>
public static class Doorways
{
    /// <summary>The opening, relative to the bottom-left corner of the building's footprint.</summary>
    static Rectangle Relative(BuildingKind kind) => kind switch
    {
        BuildingKind.Cabin => new Rectangle(33, -23, 12, 17),
        BuildingKind.House => new Rectangle(35, -24, 10, 16),
        BuildingKind.VillagerHouse => new Rectangle(35, -22, 10, 14),
        BuildingKind.Greenhouse => new Rectangle(35, -27, 11, 23),
        BuildingKind.Workshop => new Rectangle(32, -26, 17, 24),
        BuildingKind.Treehouse => new Rectangle(19, -23, 11, 22),
        BuildingKind.Castle => new Rectangle(60, -32, 24, 28),
        BuildingKind.Crypt => new Rectangle(32, -30, 16, 30),
        _ => new Rectangle(34, -22, 12, 18),
    };

    public static Rectangle Opening(Building b)
    {
        var r = Relative(b.Kind);
        if (!Swings(b) && b.Kind is not (BuildingKind.Castle or BuildingKind.Crypt))
            r.X = (b.Door.X - b.X) * World.Tile + 2;
        return new Rectangle(b.X * World.Tile + r.X, (b.Y + b.H) * World.Tile + r.Y, r.Width, r.Height);
    }

    /// <summary>Where the foot of the building's front wall runs: in front of it is outside.</summary>
    public static float WallFoot(Building b) => (b.Y + b.H) * World.Tile;

    /// <summary>Whether it has a door that swings (the cabin, a house, a shop).</summary>
    public static bool Swings(Building b) => b.Kind is BuildingKind.Cabin or BuildingKind.House or BuildingKind.VillagerHouse
        or BuildingKind.Greenhouse or BuildingKind.Workshop or BuildingKind.Treehouse;

    /// <summary>Whether it has a portcullis to draw up (a castle).</summary>
    public static bool Lifts(Building b) => b.Kind == BuildingKind.Castle;

    /// <summary>Whether something has to open before the farmer can go in, and close after they come out.</summary>
    public static bool Opens(Building b) => Swings(b) || Lifts(b);

    /// <summary>How long it takes to open: a heavy portcullis is slower than a door.</summary>
    public static float OpenTime(Building b) => Lifts(b) ? 0.75f : 0.28f;
}
