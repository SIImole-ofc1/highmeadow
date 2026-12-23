using System.Text.Json.Serialization;

namespace Highmeadow.Core;

/// <summary>What there is to be seen of a hidden place out in the valley.</summary>
public enum Mark
{
    Mound, Log, Satchel, Bottle, Nest, Bones, Grave, Cart, Tent, Stump, Stone, Crate, Shrine, Boat, Basket, Flowers, Pot, Post, Fire, Hollow,
    // Where the great ones sleep.
    Pumpkins, Scarecrow, Roots, Hive, Burrow, Lily, Feathers, Embers, Ice, Mushrooms, Gears, Lantern, Crystals, Antlers, Amber, Cocoon, Slime, Den, Circle,
}

/// <summary>
/// Something hidden for a quest: what marks the place, what the farmer finds there, and what guards it. (The place itself
/// is picked out in the farmer's own valley when it's time to look for it, see <see cref="QuestSpot"/>.)
/// </summary>
/// <param name="Found">What there is to tell of it, a box at a time ('|' between two); for more than one, a box for each.</param>
public sealed record Hunt(Mark Mark, string Found)
{
    /// <summary>The picture of what's found: an item.</summary>
    public string? Thing { get; init; }
    /// <summary>What goes into the farmer's bag with it.</summary>
    public (string Item, int Count)? Keep { get; init; }
    /// <summary>What's lying in wait, and what the farmer sees of it first.</summary>
    public (MonsterKind Kind, int Count)? Guards { get; init; }
    /// <summary>One of the great ones sleeps here: whoever goes looking wakes it, and it's found when it's beaten.</summary>
    public MonsterKind? Boss { get; init; }
    public string Wakes { get; init; } = "";
}

/// <summary>Where something hidden for a quest lies, in this valley.</summary>
public sealed class QuestSpot
{
    public int Goal { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    /// <summary>It's been found: only the traces are left.</summary>
    public bool Found { get; set; }
    /// <summary>Whatever guards it has been woken.</summary>
    public bool Woken { get; set; }
}

/// <summary>Something has been found: for whom, which of the goals, and what there is to tell of it.</summary>
public sealed record QuestFind(Villager Who, Quest What, int Goal, string[] Tells, string? Thing, bool Boss);

public static partial class Quests
{
    /// <summary>How far from the village something is hidden, in tiles, by how hard the quest is; and from the last place on a trail.</summary>
    static readonly (int Near, int Far)[] Reach = { (35, 150), (60, 230), (90, 320), (130, 430), (170, 560) };
    static readonly (int Near, int Far) NextReach = (45, 210);

    // ───────────────────────── Short ways of writing them down ─────────────────────────

    /// <summary>Something hidden out in the valley: in what kind of land, what marks it, and what's found there.</summary>
    static Goal Find(string where, Mark mark, string words, string found, string? thing = null, int count = 1) =>
        new(GoalKind.Find, where, count, words) { Hunt = new Hunt(mark, found) { Thing = thing } };

    /// <summary>One of the great ones, asleep out in the valley until somebody goes looking.</summary>
    static Goal Lair(string where, Mark mark, MonsterKind boss, string words, string wakes, string beaten, string? thing = null) =>
        new(GoalKind.Find, where, 1, words) { Hunt = new Hunt(mark, beaten) { Thing = thing, Boss = boss, Wakes = wakes } };

    // ───────────────────────── One after the other ─────────────────────────

    /// <summary>A goal can be gone after: those that hang on others wait until everything above them is done.</summary>
    public static bool Open(GameState s, QuestRun run, Quest q, int i)
    {
        if (!q.Goals[i].After) return true;
        for (int k = 0; k < i; k++) if (!Met(s, run, q, k)) return false;
        return true;
    }

    // ───────────────────────── Where it lies ─────────────────────────

    /// <summary>The place a goal is about just now, if there is one.</summary>
    public static QuestSpot? SpotOf(QuestRun run, int goal) => run.Spots.Find(x => x.Goal == goal && !x.Found);

    /// <summary>
    /// Sees to it that everything there is to look for has its place in the valley: when a quest is taken on, when the next
    /// part of a trail opens, when the valley has grown, or when something has been built where it was.
    /// </summary>
    public static void PlaceHunts(GameState s)
    {
        foreach (var (who, q, run) in Active(s)) PlaceHunts(s, q, run);
    }

    static void PlaceHunts(GameState s, Quest q, QuestRun run)
    {
        for (int i = 0; i < q.Goals.Length && i < run.Have.Length; i++)
        {
            var g = q.Goals[i];
            if (g.Kind != GoalKind.Find || run.Have[i] >= g.Count || !Open(s, run, q, i)) continue;
            var w = s.Outdoors;
            if (SpotOf(run, i) is { } there)
            {
                if (StillGood(w, there)) continue;
                run.Spots.Remove(there);
                run.Tried = 0;
            }
            int wide = w.Width - w.MinX + i * 100000;
            if (run.Tried == wide) continue; // (nothing like it in the valley, as far as it's known)
            var last = run.Spots.LastOrDefault(x => x.Found);
            bool on = last != null && (g.After || run.Have[i] > 0);
            var (near, far) = on ? NextReach : Reach[q.Tier];
            int seed = Seeds.Mix(s.Seed, Hash(q.Id), i * 37 + run.Have[i]);
            var taken = Active(s).SelectMany(a => a.Run.Spots).Select(x => (x.X, x.Y)).ToList();
            if (Look(s, g.Key, on ? last!.X : w.Layout.CabinDoorX, near, far, seed, taken) is { } at)
                run.Spots.Add(new QuestSpot { Goal = i, X = at.X, Y = at.Y });
            else run.Tried = wide;
        }
    }

    static int Hash(string text)
    {
        uint h = 2166136261;
        foreach (char c in text) h = (h ^ c) * 16777619;
        return (int)(h & 0x7FFFFFFF);
    }

    /// <summary>Looks for a good place: in the right kind of land, as far off as it should be, or as near to that as there is.</summary>
    static (int X, int Y)? Look(GameState s, string where, int from, int near, int far, int seed, List<(int X, int Y)> taken)
    {
        var w = s.Outdoors;
        var rng = new Random(seed);
        var ranges = Ranges(s, where);
        var cols = new List<(int X, int Off)>();
        for (int x = w.MinX + 8; x < w.Width - 8; x++)
        {
            if (!InLand(w, where, ranges, x)) continue;
            int d = Math.Abs(x - from);
            cols.Add((x, d < near ? near - d : Math.Max(0, d - far)));
        }
        // (Among those just as good, any of them; the others only if none of these has room.)
        foreach (var (x, _) in cols.Select(c => (c, Dice: rng.Next())).OrderBy(c => c.c.Off == 0 ? 0 : 1 + c.c.Off / 24).ThenBy(c => c.Dice).Select(c => c.c))
        {
            if (taken.Any(t => Math.Abs(t.X - x) < 14)) continue;
            var rows = Enumerable.Range(w.Horizon + 2, w.Height - w.Horizon - 5).Where(y => Fits(w, where, x, y)).ToList();
            if (rows.Count > 0) return (x, rows[rng.Next(rows.Count)]);
        }
        return null;
    }

    static readonly string[] Woods = { "PineForest", "BirchGrove", "OakWood", "MapleWood" };

    /// <summary>For places by a building or a village: the columns they reach to on either side.</summary>
    static List<(int From, int To)>? Ranges(GameState s, string where)
    {
        var l = s.Outdoors.Layout;
        // ("crypt/woods": by a crypt, or anywhere in the woods.)
        if (where.Contains('/'))
        {
            var parts = where.Split('/').Select(part => (Part: part, By: Ranges(s, part))).ToList();
            if (parts.All(p => p.By == null)) return null;
            string land = string.Join('/', parts.Where(p => p.By == null).Select(p => p.Part));
            var w = s.Outdoors;
            var open = land.Length == 0 ? new List<(int, int)>() : Enumerable.Range(w.MinX, w.Width - w.MinX).Where(x => InLand(w, land, null, x)).Select(x => (x, x)).ToList();
            return parts.Where(p => p.By != null).SelectMany(p => p.By!).Concat(open).ToList();
        }
        List<(int, int)> By(IEnumerable<Building> all, int close, int off) =>
            all.SelectMany(b => new[] { (b.X - off, b.X - close), (b.X + b.W + close, b.X + b.W + off) }).ToList();
        return where switch
        {
            "castle" => By(s.Outdoors.Buildings.Where(b => b.Kind == BuildingKind.Castle), 3, 13),
            "crypt" => By(s.Outdoors.Buildings.Where(b => b.Kind == BuildingKind.Crypt), 3, 12),
            "hut" => By(s.Outdoors.Buildings.Where(b => b.Kind == BuildingKind.WitchHut), 4, 16),
            "village" => l.Villages.Where(v => !v.Home && v.Houses.Count > 1).SelectMany(v =>
            {
                var own = s.Outdoors.Buildings.Where(b => v.Houses.Contains(b.Id)).ToList();
                if (own.Count == 0) return Array.Empty<(int, int)>();
                int a = own.Min(b => b.X), b = own.Max(b => b.X + b.W);
                return new[] { (a - 18, a - 4), (b + 4, b + 18) };
            }).ToList(),
            _ => null,
        };
    }

    static bool InLand(World w, string where, List<(int From, int To)>? ranges, int x)
    {
        if (ranges != null) return ranges.Any(r => x >= r.From && x <= r.To);
        string land = w.Layout.BiomeAt(x).ToString();
        return where.Split('/').Any(part => part is "any" or "shore" || land == part || part == "woods" && Woods.Contains(land));
    }

    /// <summary>Open ground that can be walked to from the road, clear of houses, fields and other people's things.</summary>
    static bool Fits(World w, string where, int x, int y)
    {
        var l = w.Layout;
        if (w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand) || w.LevelAt(x, y) != 0 || !w.ObjectAt(x, y).IsEmpty || !w.IsClear(x, y)) return false;
        if (w.IsSolid(x, y + 1) || w.IsSolid(x - 1, y) && w.IsSolid(x + 1, y)) return false;
        if (l.Owns(x, y) || w.Farm.Contains(x, y) || w.IsNearBuildingOrPath(x, y, 2)) return false;
        int road = l.RoadAt(x);
        for (int k = Math.Min(road, y); k <= Math.Max(road, y); k++)
            if (w.GroundAt(x, k) is Ground.Water or Ground.Cliff or Ground.Wall or Ground.Backdrop) return false;
        if (!where.EndsWith("shore") || where.Length > 5 && InLand(w, where[..^6], null, x)) return true;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -3; dx <= 3; dx++)
                if (w.GroundAt(x + dx, y + dy) == Ground.Water) return true;
        return false;
    }

    static bool StillGood(World w, QuestSpot at) =>
        w.InBounds(at.X, at.Y) && w.BuildingAt(at.X, at.Y) == null && w.GroundAt(at.X, at.Y) is not (Ground.Water or Ground.Cliff or Ground.Wall)
        && !w.IsSolid(at.X, at.Y) && w.ObjectAt(at.X, at.Y).Type != ObjType.Placed;

    // ───────────────────────── Looking for it ─────────────────────────

    /// <summary>Everything hidden that this farmer is looking for, and what's left of what they've found; only what's to be seen at this hour.</summary>
    public static IEnumerable<(Villager Who, Quest What, int Goal, QuestSpot At, Hunt Hunt)> Hidden(GameState s)
    {
        foreach (var (who, q, run) in Active(s))
            foreach (var at in run.Spots)
                if (at.Goal < q.Goals.Length && q.Goals[at.Goal] is { Hunt: { } hunt } g && (at.Found || Now(s, g.When))) yield return (who, q, at.Goal, at, hunt);
    }

    /// <summary>The farmer has found what's hidden there (or beaten what slept there).</summary>
    public static void Found(GameState s, Villager v, int goal, List<GameEvent> ev)
    {
        if (v.Bond.Quest is not { } run || Get(run.Id) is not { } q || goal >= run.Have.Length || q.Goals[goal] is not { Hunt: { } hunt } g || run.Have[goal] >= g.Count) return;
        if (SpotOf(run, goal) is { } at) at.Found = true;
        int n = run.Have[goal]++;
        run.Tried = 0;
        var boxes = hunt.Found.Split('|');
        s.QuestFinds.Enqueue(new QuestFind(v, q, goal, g.Count > 1 ? new[] { boxes[Math.Min(n, boxes.Length - 1)] } : boxes, hunt.Thing, hunt.Boss != null));
        s.QuestSteps.Enqueue((v, q, goal));
        if (hunt.Keep is { } keep) Bonds.Hand(s, v, keep.Item, keep.Count, ev);
        s.Bump(Achievements.HiddenFound);
        // Going to look is worth something by itself.
        s.GainXp(8 + 9 * q.Tier, 0, 0, ev);
        PlaceHunts(s, q, run);
    }

    /// <summary>One of the great ones has fallen: whoever was after it has found what they were looking for.</summary>
    static void Beaten(GameState s, string key)
    {
        if (!key.StartsWith("beast:", StringComparison.Ordinal)) return;
        foreach (var (who, q, run) in Active(s))
            for (int i = 0; i < q.Goals.Length && i < run.Have.Length; i++)
                if (q.Goals[i].Hunt?.Boss is { } boss && key == BeastKey(boss) && run.Have[i] < q.Goals[i].Count && Open(s, run, q, i))
                    Found(s, who, i, s.LateEvents);
    }

    public static string BeastKey(MonsterKind kind) => "beast:" + kind.ToString().ToLowerInvariant();

    // ───────────────────────── In words ─────────────────────────

    /// <summary>What kind of place it is: "in a marsh".</summary>
    public static string LandWords(string where) => where switch
    {
        "any" => "somewhere out in the valley", "shore" => "by the water", "woods" => "in the woods", "castle" => "in sight of a castle", "crypt" => "close by a crypt",
        "village" => "just outside another village", "hut" => "near the witch's hut", "Meadow" => "in the open meadow", "PineForest" => "in a pine forest",
        "BirchGrove" => "in a birch grove", "OakWood" => "in an oak wood", "MapleWood" => "in a maple wood", "BlossomGrove" => "in a blossom grove",
        "Lakeland" => "in the lake country", "Highlands" => "in the highlands", "Quarry" => "in a quarry", "Flowerfield" => "in a flower field", "Marsh" => "in a marsh",
        _ => string.Join(" or ", where.Split('/').Select(LandWords)),
    };

    /// <summary>What to look out for: "a hollow log".</summary>
    public static string MarkWords(Mark m) => m switch
    {
        Mark.Mound => "a mound of fresh earth", Mark.Log => "a hollow log", Mark.Satchel => "an old satchel", Mark.Bottle => "a bottle", Mark.Nest => "a nest on the ground",
        Mark.Bones => "a heap of old bones", Mark.Grave => "a lone headstone", Mark.Cart => "a broken cart", Mark.Tent => "a torn little tent", Mark.Stump => "a stump with marks cut in it",
        Mark.Stone => "a standing stone", Mark.Crate => "a crate, half sunk in the ground", Mark.Shrine => "a small stone shrine", Mark.Boat => "a rowing boat, keel up", Mark.Basket => "a basket",
        Mark.Flowers => "a ring of flowers", Mark.Pot => "an iron pot", Mark.Post => "a crooked signpost", Mark.Fire => "a cold fireplace", Mark.Hollow => "a hollow under a flat stone",
        Mark.Pumpkins => "a pumpkin patch where nobody planted one", Mark.Scarecrow => "a scarecrow without a field", Mark.Roots => "a knot of great roots", Mark.Hive => "a hive as big as a barrel",
        Mark.Burrow => "a burrow you could fall into", Mark.Lily => "a lily pad as big as a table", Mark.Feathers => "a ring of blue feathers", Mark.Embers => "stones that still glow",
        Mark.Ice => "ice that doesn't melt", Mark.Mushrooms => "a ring of purple mushrooms", Mark.Gears => "a heap of brass wheels", Mark.Lantern => "a lantern that burns silver",
        Mark.Crystals => "crystals, growing out of the ground", Mark.Antlers => "a pair of black antlers", Mark.Amber => "a lump of amber as big as a cat", Mark.Cocoon => "something wrapped in web",
        Mark.Slime => "a puddle that wobbles", Mark.Den => "a den dug under a rock", _ => "a circle of burnt runes",
    };

    /// <summary>How far and which way something is from where somebody stands: "a long way east".</summary>
    public static string Bearing(int from, int to)
    {
        int d = Math.Abs(to - from);
        string side = to >= from ? "east" : "west";
        return d switch { < 11 => "right round here", < 32 => $"close by, to the {side}", < 85 => $"a little way {side}", < 210 => $"a good way {side}", < 420 => $"a long way {side}", _ => $"far, far {side}" };
    }
}
