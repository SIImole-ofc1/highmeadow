using Highmeadow.Core;
using Highmeadow.Engine;

namespace Highmeadow.Art;

public static partial class Sprites
{
    /// <summary>
    /// Any beast as pictures of its own, without their dark outline: a few frames of it walking, and last the one where it
    /// strikes, roars or spits. Safe on any thread.
    /// </summary>
    public static Canvas[] BeastFrames(MonsterKind kind, SkeletonType? type) => kind switch
    {
        MonsterKind.Slime => Frames(MakeSlime, 0, 1, 2, 1),
        MonsterKind.Gnome => Frames(MakeGnome, 0, 1, 2, 3, GnomeWindup),
        MonsterKind.Skeleton => Frames(f => MakeSkeleton(f, type ?? SkeletonType.Club), 0, 1, 2, 3, SkeletonWindup),
        MonsterKind.Bat => Frames(MakeBat, 0, 1, 2, 1, 0),
        MonsterKind.Wolf => Frames(MakeWolf, 0, 1, 2, 3, WolfCrouch),
        MonsterKind.Ghost => Frames(MakeGhost, 0, 1, GhostWail),
        MonsterKind.Mage => Frames(MakeMage, 0, 1, 2, 1, MageCast),
        MonsterKind.Mimic => Frames(MakeMimic, MimicGape, MimicGape, MimicGape, 1, MimicGape),
        MonsterKind.Spider => Frames(f => MakeSpider(f, 0), 0, 1, 2, 3, SpiderBite),
        MonsterKind.Weaver => Frames(MakeWeaver, 0, 1, 2, 3, WeaverRear),
        MonsterKind.Golem => Frames(MakeGolem, GolemWalk, GolemWalk + 1, GolemWalk + 2, GolemWalk + 3, GolemWindup),
        MonsterKind.IronGolem => Frames(MakeIronGolem, GolemWalk, GolemWalk + 1, GolemWalk + 2, GolemWalk + 3, GolemWindup),
        MonsterKind.King => Frames(MakeKing, KingWalk, KingWalk + 1, KingWalk + 2, KingWalk + 3, KingWindup),
        _ => Frames(TitanMakers[kind].Make, TitanWalk, TitanWalk + 1, TitanWalk + 2, TitanWalk + 3, TitanCast),
    };

    static Canvas[] Frames(Func<int, Canvas> make, params int[] which) => which.Select(make).ToArray();
}
