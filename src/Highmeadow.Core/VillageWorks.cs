using System.Text.Json;

namespace Highmeadow.Core;

/// <summary>Something the home village has always wanted and could never pay for.</summary>
/// <param name="What">What it is, as Aldous puts it.</param>
/// <param name="Does">What good it does from then on.</param>
/// <param name="Icon">The item whose picture stands for it.</param>
/// <param name="Thanks">What's cried out over the square when it's there.</param>
public sealed record VillageWork(string Id, string Name, int Cost, string What, string Does, string Icon, string Thanks)
{
    public Boost Boost { get; init; }
    public float Amount { get; init; }
    /// <summary>What has to be brought for it besides gold.</summary>
    public (string Item, int Count)[] Needs { get; init; } = Array.Empty<(string, int)>();
}

/// <summary>
/// What a farmer can do for the village: works that anybody can put any amount towards, in any order. Some take wood and
/// stone besides gold: a second floor for one house after another, and stone on the roads. When one has all it needs it's
/// there at once (only houses take a couple of days), to be seen by everybody, and does the farm some good for ever after.
/// They're the world's: friends who play together save up for the same ones.
/// </summary>
public static class VillageWorks
{
    public const string Houses = "houses", Road = "road", Paths = "paths";
    public const string Lamps = "lamps", Garden = "garden", Market = "market", Statue = "statue", Fireworks = "fireworks";
    /// <summary>What the statue is as a thing standing on a tile.</summary>
    public const string StatueItem = "hero_statue";

    /// <summary>Every seventh day there are fireworks, at nine in the evening, for an hour.</summary>
    public const int FeteEvery = 7, FeteFrom = 21 * 60, FeteTo = 22 * 60;

    public static readonly IReadOnlyList<VillageWork> All = new VillageWork[]
    {
        // (What the houses cost depends on whose turn it is: see HouseGrowth.)
        new(Houses, "Bigger Houses", 0, "A second floor for one house after another, then a balcony, a porch and roses.",
            "Whoever lives there likes you a whole heart better.", "wood", ""),
        new(Road, "Stone Tiles down the Road", 4_000, "Cut stone with a kerb on both sides, from one end of the village to the other.",
            "You're a tenth quicker on your feet on it.", "stone", "No more mud! The road is laid with stone!") { Needs = new[] { ("stone", 150) } },
        new(Paths, "A Path to Every Door", 8_000, "Stone up to every doorstep, and all over the square.",
            "You're quicker there, too, and everything you do tires you a twentieth less.", "stone_path", "There's stone right up to every door!")
            { Needs = new[] { ("stone", 200), ("coal", 20) }, Boost = Boost.EnergySaver, Amount = 0.05f },
        new(Lamps, "Lamps down the Road", 6_000, "A lamp every few steps, from one end of the village to the other.",
            "The small things of the night keep out of their light.", "lamp_post", "The lamps are lit, all the way down the road!"),
        new(Garden, "Flowers on the Square", 15_000, "Flowerbeds and planters all round the fountain.",
            "Everybody likes you a little more each time you talk or trade.", "planter", "The square is in flower!") { Boost = Boost.Friendship, Amount = 1 },
        new(Market, "A Proper Market", 35_000, "Lamp posts and flags on the square, and word sent out to every town around.",
            "They buy half as much again of a thing before they've had their fill.", "banner", "The flags are up! There's a market on!"),
        new(Statue, "A Golden Statue", 80_000, "The farmer who did all this, in gold, by the fountain. Aldous won't be talked out of it.",
            "You learn a tenth more from everything you do.", StatueItem, "Three cheers for the farmer!") { Boost = Boost.XpGain, Amount = 0.1f },
        new(Fireworks, "Fireworks", 150_000, "Every seventh evening, from nine till ten, over the fountain.",
            "On those days everybody pays a tenth more.", "star_globe", "Tonight we'll have FIREWORKS!") { Boost = Boost.SellPrice, Amount = 0.1f },
    };

    public static VillageWork Get(string id) => All.First(w => w.Id == id);

    /// <summary>There's a home village with a square to do things for.</summary>
    public static bool Open(GameState s) => Square(s.Outdoors) != null;

    /// <summary>What it takes in gold; for the houses, what the next one takes.</summary>
    public static int CostOf(GameState s, string id) => id == Houses ? HouseGrowth.Next(s) is { } b ? HouseGrowth.Costs[b.Grown].Gold : 0 : Get(id).Cost;
    /// <summary>And what has to be brought for it.</summary>
    public static (string Item, int Count)[] NeedsOf(GameState s, string id) =>
        id == Houses ? HouseGrowth.Next(s) is { } b ? HouseGrowth.Costs[b.Grown].Needs : Array.Empty<(string, int)>() : Get(id).Needs;

    static string Key(string id, string item) => $"{id}:{item}";

    public static int Given(GameState s, string id) => Math.Min(s.Works.GetValueOrDefault(id), CostOf(s, id));
    public static int Missing(GameState s, string id) => CostOf(s, id) - Given(s, id);
    /// <summary>How many of a thing have been brought for it.</summary>
    public static int Brought(GameState s, string id, string item) => Math.Min(s.Works.GetValueOrDefault(Key(id, item)), NeedsOf(s, id).FirstOrDefault(n => n.Item == item).Count);
    public static int Lacks(GameState s, string id, string item) => NeedsOf(s, id).FirstOrDefault(n => n.Item == item).Count - Brought(s, id, item);
    /// <summary>All the gold and all the things are there: it can be put up (for the houses: the builders can come).</summary>
    public static bool Ready(GameState s, string id) =>
        s.Works.Count > 0 && Missing(s, id) == 0 && NeedsOf(s, id).All(n => Lacks(s, id, n.Item) == 0) && (id != Houses || HouseGrowth.Next(s) != null);
    /// <summary>It's there. (The houses: every one of them is as big as it gets.)</summary>
    public static bool Done(GameState s, string id) => id == Houses
        ? s.Works.Count > 0 && HouseGrowth.Ours(s) is { Count: > 0 } ours && ours.All(b => b.Grown >= HouseGrowth.Most)
        : Ready(s, id);
    /// <summary>Nothing can be given for it just now: it's there, or the builders are at work.</summary>
    public static bool Closed(GameState s, string id) => id == Houses ? HouseGrowth.AtWork(s) != null || HouseGrowth.Next(s) == null : Done(s, id);

    /// <summary>How far it is, 0 to 1. The houses: of all of them together.</summary>
    public static float Part(GameState s, string id)
    {
        if (id == Houses)
        {
            var ours = HouseGrowth.Ours(s);
            if (ours.Count == 0) return 0;
            float steps = ours.Sum(b => b.Grown + (b.ReadyOn > 0 ? 1 : 0)) + (HouseGrowth.AtWork(s) == null && HouseGrowth.Next(s) != null ? Step(s, id) : 0);
            return Math.Min(1, steps / (ours.Count * HouseGrowth.Most));
        }
        return Step(s, id);
    }

    /// <summary>Gold counts for as much as all the things together.</summary>
    static float Step(GameState s, string id)
    {
        var needs = NeedsOf(s, id);
        float gold = CostOf(s, id) is var c and > 0 ? Given(s, id) / (float)c : 1;
        return needs.Length == 0 ? gold : (gold + needs.Average(n => Brought(s, id, n.Item) / (float)n.Count)) / 2;
    }

    /// <summary>How much of the village is laid with stone: 0 nothing, 1 the road, 2 the paths and the square, too.</summary>
    public static int Paving(GameState s) => s.Works.Count == 0 ? 0 : (Done(s, Road) ? 1 : 0) + (Done(s, Paths) ? 2 : 0);

    /// <summary>The columns the village goes from and to, for whoever lays the road.</summary>
    public static (int From, int To)? Stretch(World w)
    {
        if (Square(w) is not { } q || w.Layout.Villages.FirstOrDefault(v => v.Home) is not { } site) return null;
        int from = q.X - 2, to = q.X + q.W + 12;
        foreach (int id in site.Houses)
            if (w.BuildingById(id) is { } b) (from, to) = (Math.Min(from, b.X - 3), Math.Max(to, b.X + b.W + 3));
        return (Math.Max(from, w.MinX), Math.Min(to, w.Width));
    }

    /// <summary>There's the village's new stone underfoot.</summary>
    public static bool OnStone(GameState s, int x, int y)
    {
        int laid = Paving(s);
        if (laid == 0 || s.World != s.Outdoors || Stretch(s.Outdoors) is not { } r || x < r.From || x >= r.To || s.Outdoors.GroundAt(x, y) != Ground.Path) return false;
        bool road = s.Outdoors.Layout.RoadAt(x) is var at && (y == at || y == at + 1);
        return road ? (laid & 1) != 0 : (laid & 2) != 0 && y > at - 14 && y < at + 8;
    }

    /// <summary>It's a day with fireworks in the evening.</summary>
    public static bool FeteToday(GameState s) => Done(s, Fireworks) && s.Clock.Day % FeteEvery == 0;

    /// <summary>What the works that are done add to a boost.</summary>
    public static float Bonus(GameState s, Boost b)
    {
        if (s.Works.Count == 0) return 0;
        float sum = 0;
        foreach (var w in All)
            if (w.Boost == b && b != Boost.None && Done(s, w.Id) && (w.Id != Fireworks || FeteToday(s))) sum += w.Amount;
        return sum;
    }

    // ───────────────────────── Paying ─────────────────────────

    /// <summary>
    /// Puts gold out of the farmer's own purse towards one of them: no more than they have, and no more than is missing.
    /// Returns how much it was. (Call <see cref="Finish"/> when that was the last of it.)
    /// </summary>
    public static int Give(GameState s, string id, int gold)
    {
        int give = Math.Min(gold, Missing(s, id));
        if (!s.IsCreative) give = Math.Min(give, s.Gold);
        if (give <= 0) return 0;
        if (!s.IsCreative) s.Gold -= give;
        s.Works[id] = Given(s, id) + give;
        return give;
    }

    /// <summary>Hands over whatever it still needs that's in the farmer's backpack. Returns what that was.</summary>
    public static List<(string Item, int Count)> Bring(GameState s, string id)
    {
        var gave = new List<(string, int)>();
        foreach (var (item, _) in NeedsOf(s, id))
        {
            int n = Lacks(s, id, item);
            if (!s.IsCreative) n = Math.Min(n, s.Inventory.Count(item));
            if (n <= 0 || !s.IsCreative && !s.Inventory.Remove(item, n)) continue;
            s.Works[Key(id, item)] = Brought(s, id, item) + n;
            gave.Add((item, n));
        }
        return gave;
    }

    /// <summary>A friend's share, at the host's: gold (<paramref name="item"/> null) or things. No more than was missing.</summary>
    public static void Credit(GameState s, string id, string? item, int n)
    {
        if (item == null) s.Works[id] = Given(s, id) + Math.Clamp(n, 0, Missing(s, id));
        else if (Lacks(s, id, item) is var lacks and > 0) s.Works[Key(id, item)] = Brought(s, id, item) + Math.Clamp(n, 0, lacks);
    }

    /// <summary>For tests and pictures: everything it needs is there.</summary>
    public static void Fill(GameState s, string id)
    {
        s.Works[id] = CostOf(s, id);
        foreach (var (item, count) in NeedsOf(s, id)) s.Works[Key(id, item)] = count;
    }

    /// <summary>At a friend's, who has given the last of it: it isn't there until the host says so.</summary>
    public static void HoldBack(GameState s, string id)
    {
        if (!Ready(s, id)) return;
        if (CostOf(s, id) > 0) s.Works[id] = CostOf(s, id) - 1;
        else if (NeedsOf(s, id) is [var first, ..]) s.Works[Key(id, first.Item)] = first.Count - 1;
    }

    /// <summary>One of them has just been paid for: it's put up, and the whole village is fond of whoever did it. Returns what's cried out over the square.</summary>
    public static string Finish(GameState s, string id, Appearance look, string name)
    {
        if (id == Houses)
        {
            if (HouseGrowth.Begin(s) is not { } b) return "";
            foreach (var key in s.Works.Keys.Where(k => k == Houses || k.StartsWith(Houses + ":")).ToList()) s.Works.Remove(key);
            s.Works[Houses] = 0;
            return $"The builders are here! {Capital(HouseGrowth.Whose(s, b))} gets {HouseGrowth.What(b)}.";
        }
        if (id == Statue) (s.StatueOf, s.StatueName) = (look.Clone(), name);
        PutUp(s, id);
        foreach (var v in s.Everybody.Where(v => v.Folk != null)) s.Befriend(v, 5);
        return Get(id).Thanks;
    }

    static string Capital(string t) => char.ToUpperInvariant(t[0]) + t[1..];

    // ───────────────────────── In the world ─────────────────────────

    /// <summary>The cobbled square, by its fountain; null where there's none.</summary>
    public static TileRect? Square(World w) =>
        !w.IsInterior && w.Layout.Villages.Any(v => v.Home) && w.FindBuilding(BuildingKind.Fountain) is { } f ? new TileRect(f.X - 2, f.Y - 1, 6, 4) : null;

    static bool Free(World w, int x, int y) => w.InBounds(x, y) && w.GroundAt(x, y) is Ground.Grass or Ground.Path && w.BuildingAt(x, y) == null
        && w.Crops[w.Idx(x, y)] == null && !w.Layout.Owns(x, y)
        && w.ObjectAt(x, y).Type is ObjType.None or ObjType.Flower or ObjType.TallFlower or ObjType.TallGrass or ObjType.Weed or ObjType.Twig
            or ObjType.Rock or ObjType.Fern or ObjType.Forage or ObjType.Mushroom or ObjType.SnowPile;

    /// <summary>The two lamp posts of the market, with the flags hung between them.</summary>
    static (int X, int Y)[] Posts(TileRect q) => new[] { (q.X, q.Y), (q.X + q.W - 1, q.Y) };
    static (int X, int Y)[] Planters(TileRect q) => new[] { (q.X - 1, q.Y + 3), (q.X + q.W, q.Y + 3), (q.X - 1, q.Y - 1), (q.X + q.W, q.Y - 1) };

    /// <summary>
    /// Puts up what has been paid for, wherever there's room (so it may be done again, every morning: a flower that was
    /// picked grows back). Every game that plays together does it for itself, and it comes out the same.
    /// </summary>
    public static void PutUp(GameState s, string id)
    {
        var w = s.Outdoors;
        if (Square(w) is not { } q) return;
        switch (id)
        {
            case Lamps:
            {
                if (w.Layout.Villages.First(v => v.Home) is not { } site) return;
                int side = 0;
                for (int x = Math.Max(w.MinX + 3, site.X - 14); x <= Math.Min(w.Width - 4, q.X + q.W + 9); x += 5, side++)
                {
                    int road = w.Layout.RoadAt(x);
                    // One side and then the other; not where there's a light already, or somebody's door.
                    foreach (int y in side % 2 == 0 ? new[] { road - 1, road + 2 } : new[] { road + 2, road - 1 })
                    {
                        if (!Free(w, x, y) || w.GroundAt(x, y) != Ground.Grass || LightNear(w, x, y, 3)) continue;
                        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Lantern);
                        break;
                    }
                }
                break;
            }
            case Garden:
                foreach (var (x, y) in Planters(q)) if (Free(w, x, y)) Stand(w, x, y, "planter");
                for (int x = q.X - 1; x <= q.X + q.W; x++) Flower(w, x, q.Y + q.H);
                for (int y = q.Y; y < q.Y + 3; y++)
                {
                    Flower(w, q.X - 1, y);
                    Flower(w, q.X + q.W, y);
                }
                break;
            case Market:
                foreach (var (x, y) in Posts(q)) if (Free(w, x, y)) Stand(w, x, y, "lamp_post");
                break;
            case Statue:
                if (StatueAt(w) != null) return;
                foreach (var (dx, dy) in new[] { (q.W + 1, 2), (q.W + 1, 1), (q.W + 2, 2), (q.W + 1, 3), (q.W + 2, 1), (-2, 2), (-2, 1), (-3, 2), (-2, 3), (-3, 1), (2, 3), (3, 3) })
                    if (Free(w, q.X + dx, q.Y + dy))
                    {
                        Stand(w, q.X + dx, q.Y + dy, StatueItem);
                        return;
                    }
                break;
        }
    }

    /// <summary>Everything that's done, put up again where it's missing.</summary>
    public static void PutUpAll(GameState s)
    {
        if (s.Works.Count == 0) return;
        foreach (var w in All) if (Done(s, w.Id)) PutUp(s, w.Id);
    }

    static void Stand(World w, int x, int y, string item) => w.ObjectAt(x, y) = new WorldObject { Type = ObjType.Placed, Item = item };

    static void Flower(World w, int x, int y)
    {
        if (Free(w, x, y) && w.GroundAt(x, y) == Ground.Grass) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Flower, (x * 3 + y * 5) & 7);
    }

    static bool LightNear(World w, int x, int y, int far)
    {
        for (int ty = y - 3; ty <= y + 3; ty++)
            for (int tx = x - far; tx <= x + far; tx++)
                if (w.InBounds(tx, ty) && w.ObjectAt(tx, ty) is { } o && (o.Type == ObjType.Lantern || o is { Type: ObjType.Placed, Item: "lamp_post" })) return true;
        return false;
    }

    /// <summary>Where the statue stands.</summary>
    public static (int X, int Y)? StatueAt(World w)
    {
        if (Square(w) is not { } q) return null;
        for (int y = q.Y; y < q.Y + q.H; y++)
            for (int x = q.X - 3; x <= q.X + q.W + 2; x++)
                if (w.InBounds(x, y) && w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: StatueItem }) return (x, y);
        return null;
    }

    /// <summary>Both of the market's lamp posts are up: that's where the flags hang.</summary>
    public static ((int X, int Y) From, (int X, int Y) To)? Line(GameState s)
    {
        if (!Done(s, Market) || Square(s.Outdoors) is not { } q) return null;
        var p = Posts(q);
        return p.All(t => s.Outdoors.ObjectAt(t.X, t.Y) is { Type: ObjType.Placed, Item: "lamp_post" }) ? (p[0], p[1]) : null;
    }

    /// <summary>What stands on this tile was given to the village, and isn't anybody's to carry off.</summary>
    public static bool Owns(GameState s, int x, int y)
    {
        if (s.Works.Count == 0 || s.World != s.Outdoors || Square(s.Outdoors) is not { } q) return false;
        return s.Outdoors.ObjectAt(x, y).Item switch
        {
            StatueItem => true,
            "planter" => Done(s, Garden) && Planters(q).Contains((x, y)),
            "lamp_post" => Done(s, Market) && Posts(q).Contains((x, y)),
            _ => false,
        };
    }

    // ───────────────────────── Playing together ─────────────────────────

    sealed record Word(Dictionary<string, int> Given, Appearance? Of, string? Name, string? Say = null);

    /// <summary>How far they all are, for a friend's game.</summary>
    /// <param name="say">What's cried out over the square just now.</param>
    public static string Tell(GameState s, string? say = null) => JsonSerializer.Serialize(new Word(s.Works, s.StatueOf, s.StatueName, say), SaveSystem.Options);

    /// <summary>What the host has everybody hear, if anything.</summary>
    public static string? Said(string json) => JsonSerializer.Deserialize<Word>(json, SaveSystem.Options)?.Say is { Length: > 0 } t ? t : null;

    /// <summary>The host's word on how far they all are. Returns those that are done now and weren't before.</summary>
    public static List<VillageWork> Take(GameState s, string json)
    {
        var news = new List<VillageWork>();
        if (JsonSerializer.Deserialize<Word>(json, SaveSystem.Options) is not { Given: { } given } word) return news;
        var before = All.Where(w => Done(s, w.Id)).ToList();
        s.Works = new Dictionary<string, int>(given.Where(g => g.Value > 0 && All.Any(w => w.Id == g.Key.Split(':')[0])));
        (s.StatueOf, s.StatueName) = (word.Of, word.Name ?? "");
        foreach (var w in All)
            if (Done(s, w.Id) && !before.Contains(w)) news.Add(w);
        PutUpAll(s);
        return news;
    }
}
