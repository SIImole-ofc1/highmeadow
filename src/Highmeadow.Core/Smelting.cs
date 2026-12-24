namespace Highmeadow.Core;

/// <summary>What a furnace is doing: what it's making, how many are finished and still to come, and how far on the one in the fire is.</summary>
public readonly record struct FurnaceLook(Recipe? Making, int Done, int Left, float Progress, float Seconds, float AllSeconds)
{
    public bool Burning => Left > 0;
    public bool Empty => Making == null;
}

/// <summary>
/// Smelting takes time. Ore and coal go into a furnace, piece after piece comes out of the fire, and the finished ones lie in
/// it until somebody fetches them. The fire burns by the valley's clock, so it goes on while the farmer's away or asleep.
///
/// What's in a furnace is kept as a chest's things are (and so saved and shared with friends like them): in the first slot what
/// it makes and how many are still to come, in the second how many are finished, and in the third (as a pile of coal) the moment
/// the one in the fire began. Nothing ticks: how far it is follows from the clock.
/// </summary>
public static class Smelting
{
    public const string Furnace = "furnace";
    /// <summary>The most pieces of work a furnace takes at once.</summary>
    public const int Most = 50;
    const int Coming = 0, Ready = 1, Began = 2;

    /// <summary>The valley's time in seconds since its very beginning.</summary>
    public static double Now(GameClock c) => c.TotalDays * 86400.0 + c.SmoothHour * 3600.0;

    /// <summary>How long one piece takes, in minutes of the valley's day. (Ten of them are about seven seconds.)</summary>
    public static double Minutes(Recipe r) => r.Output switch
    {
        "copper_bar" => 14,
        "bronze_bar" => 17,
        "iron_bar" => 20,
        "silver_bar" => 23,
        "gold_bar" => 26,
        "mithril_bar" => 42,
        _ => r.Output.EndsWith("_bar") ? 24 : 9,
    };

    /// <summary>The same in seconds of the valley's day, whatever pace the world's clock has: a slow day doesn't make a slow fire.</summary>
    static double Takes(Recipe r, GameClock c) => Minutes(r) * 60 / Math.Max(0.1, c.Pace);

    /// <summary>About how many real seconds one piece takes.</summary>
    public static float RealSeconds(Recipe r) => (float)(Minutes(r) / 10 * 7.15);

    public static readonly IReadOnlyList<Recipe> Recipes = RecipeDb.All.Where(r => r.Station == Station.Furnace)
        .OrderBy(r => r.Output.EndsWith("_bar") ? 0 : 1).ThenBy(r => Minutes(r)).ToList();

    static Recipe? Of(string id) => Recipes.FirstOrDefault(r => r.Output == id);

    public static bool Is(World w, int x, int y) => w.InBounds(x, y) && w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: Furnace };

    public static FurnaceLook Look(World w, int x, int y, GameClock clock)
    {
        if (!Is(w, x, y) || !w.Chests.TryGetValue(w.Idx(x, y), out var slots) || slots.Length <= Began) return default;
        var r = Of(slots[Coming]?.Id ?? slots[Ready]?.Id ?? "");
        if (r == null) return default;
        int left = slots[Coming]?.Count ?? 0, done = slots[Ready]?.Count ?? 0;
        if (left == 0) return new(r, done, 0, 0, 0, 0);
        double takes = Takes(r, clock), been = Math.Max(0, Now(clock) - (slots[Began]?.Count ?? 0));
        int more = (int)Math.Min(left, Math.Floor(been / takes));
        left -= more;
        done += more;
        if (left == 0) return new(r, done, 0, 0, 0, 0);
        float k = (float)(been / takes - more), one = RealSeconds(r);
        return new(r, done, left, k, one * (1 - k), one * (left - k));
    }

    /// <summary>Writes down how things stand now: so many finished, so many to come, and since when the one in the fire has been in it.</summary>
    static void Write(World w, int x, int y, GameClock clock, Recipe? r, int done, int left, float progress)
    {
        int i = w.Idx(x, y);
        if (r == null || done + left == 0)
        {
            w.Chests.Remove(i);
            return;
        }
        var slots = w.ChestAt(x, y);
        slots[Coming] = left > 0 ? new ItemStack(r.Output, left) : null;
        slots[Ready] = done > 0 ? new ItemStack(r.Output, done) : null;
        slots[Began] = left > 0 ? new ItemStack("coal", Math.Max(1, (int)(Now(clock) - progress * Takes(r, clock)))) : null;
    }

    /// <summary>Why so many of these can't go into this furnace just now, or null if they can.</summary>
    public static string? CantLoad(GameState s, World w, int x, int y, Recipe r, int times)
    {
        var look = Look(w, x, y, s.Clock);
        if (look.Making is { } other && other != r)
            return look.Left > 0 ? $"It's busy with something else ({other.Def.Name}). One thing at a time." : $"There's something in it still ({other.Def.Name}). Take that out first.";
        if (look.Done + look.Left + times > Most) return $"It's full. {Most} is all that goes in.";
        return s.IsCreative || r.Needs.All(n => s.Inventory.Count(n) >= n.Count * times) ? null : "You don't have everything for that yet.";
    }

    /// <summary>Puts ore and coal in for so many of these. A thrifty farmer now and then gets by without some of it.</summary>
    public static bool Load(GameState s, World w, int x, int y, Recipe r, int times, List<GameEvent> ev)
    {
        if (CantLoad(s, w, x, y, r, times) is { } why)
        {
            ev.Add(new(Fx.Fail, x, y, why));
            return false;
        }
        int spared = 0;
        for (int i = 0; i < times; i++)
        {
            if (s.Spares()) spared++;
            else if (!s.IsCreative) foreach (var n in r.Needs) s.Inventory.Remove(n);
        }
        var look = Look(w, x, y, s.Clock);
        Write(w, x, y, s.Clock, r, look.Done, look.Left + times, look.Progress);
        ev.Add(new(Fx.Stoke, x, y, spared > 0 ? "Some of the ore was enough for one more!" : null, r.Output, times));
        return true;
    }

    /// <summary>Takes out what's finished. The fire goes on with the rest.</summary>
    public static bool Fetch(GameState s, World w, int x, int y, List<GameEvent> ev)
    {
        var look = Look(w, x, y, s.Clock);
        if (look.Making is not { } r || look.Done == 0) return false;
        int took = 0, extra = 0;
        while (took < look.Done && s.Inventory.CanAdd(r.Output, r.Count))
        {
            int more = s.Extra(r);
            if (more > 0 && !s.Inventory.CanAdd(r.Output, r.Count + more)) more = 0;
            s.Inventory.Add(r.Output, r.Count + more);
            extra += more;
            took++;
        }
        if (took == 0)
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return false;
        }
        Write(w, x, y, s.Clock, r, look.Done - took, look.Left, look.Progress);
        int made = took * r.Count + extra;
        ev.Add(new(Fx.Craft, x, y, $"Made {(made > 1 ? made + " " : "")}{r.Def.Name}{(extra > 0 ? $" ({extra} extra!)" : "")}", r.Output, made));
        s.GainXp(2 * took, x, y, ev);
        return true;
    }

    /// <summary>Rakes the fire out: what hasn't been smelted yet goes back into the backpack as ore and coal.</summary>
    public static bool RakeOut(GameState s, World w, int x, int y, List<GameEvent> ev)
    {
        var look = Look(w, x, y, s.Clock);
        if (look.Making is not { } r || look.Left == 0) return false;
        int back = 0;
        while (back < look.Left && r.Needs.All(n => n.IsTag || s.Inventory.CanAdd(n.Item, n.Count)))
        {
            foreach (var n in r.Needs) if (!n.IsTag) s.Inventory.Add(n.Item, n.Count);
            back++;
        }
        if (back == 0)
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return false;
        }
        Write(w, x, y, s.Clock, r, look.Done, look.Left - back, 0);
        ev.Add(new(Fx.Message, x, y, "You rake it out again: ore and coal, a bit sooty."));
        return true;
    }
}
