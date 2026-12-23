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
}

/// <summary>
/// What a farmer with more gold than they need can do for the village: five works, each dearer than the last, that
/// anybody can put any amount towards, in any order. When one is paid for it's there at once, to be seen by everybody,
/// and does the farm some good for ever after. They're the world's: friends who play together save up for the same ones.
/// </summary>
public static class VillageWorks
{
    public const string Lamps = "lamps", Garden = "garden", Market = "market", Statue = "statue", Fireworks = "fireworks";
    /// <summary>What the statue is as a thing standing on a tile.</summary>
    public const string StatueItem = "hero_statue";

    /// <summary>Every seventh day there are fireworks, at nine in the evening, for an hour.</summary>
    public const int FeteEvery = 7, FeteFrom = 21 * 60, FeteTo = 22 * 60;

    public static readonly IReadOnlyList<VillageWork> All = new VillageWork[]
    {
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

    public static int Given(GameState s, string id) => Math.Min(s.Works.GetValueOrDefault(id), Get(id).Cost);
    public static int Missing(GameState s, string id) => Get(id).Cost - Given(s, id);
    public static bool Done(GameState s, string id) => s.Works.Count > 0 && Missing(s, id) == 0;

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

    /// <summary>One of them has just been paid for: it's put up, and the whole village is fond of whoever did it.</summary>
    public static void Finish(GameState s, string id, Appearance look, string name)
    {
        if (id == Statue) (s.StatueOf, s.StatueName) = (look.Clone(), name);
        PutUp(s, id);
        foreach (var v in s.Everybody.Where(v => v.Folk != null)) s.Befriend(v, 5);
    }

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

    sealed record Word(Dictionary<string, int> Given, Appearance? Of, string? Name);

    /// <summary>How far they all are, for a friend's game.</summary>
    public static string Tell(GameState s) => JsonSerializer.Serialize(new Word(s.Works, s.StatueOf, s.StatueName), SaveSystem.Options);

    /// <summary>The host's word on how far they all are. Returns those that are done now and weren't before.</summary>
    public static List<VillageWork> Take(GameState s, string json)
    {
        var news = new List<VillageWork>();
        if (JsonSerializer.Deserialize<Word>(json, SaveSystem.Options) is not { Given: { } given } word) return news;
        var before = All.Where(w => Done(s, w.Id)).ToList();
        s.Works = new Dictionary<string, int>(given.Where(g => g.Value > 0 && All.Any(w => w.Id == g.Key)));
        (s.StatueOf, s.StatueName) = (word.Of, word.Name ?? "");
        foreach (var w in All)
            if (Done(s, w.Id) && !before.Contains(w)) news.Add(w);
        PutUpAll(s);
        return news;
    }
}
