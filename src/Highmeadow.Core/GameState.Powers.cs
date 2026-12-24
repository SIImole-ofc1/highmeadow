namespace Highmeadow.Core;

/// <summary>The farmer's superpowers (see <see cref="Core.Powers"/>): which they know, how far each has come, and which are on the keys.</summary>
public sealed partial class GameState
{
    /// <summary>The powers learned: how often each has been made quicker, and how often stronger.</summary>
    public Dictionary<Power, (int Quick, int Strong)> PowersKnown { get; } = new();

    /// <summary>What's on each of the four keys.</summary>
    public Power?[] PowerSlots { get; } = new Power?[Core.Powers.Slots];

    /// <summary>Kinds of boss beaten at least once.</summary>
    int BossKinds => Enum.GetValues<MonsterKind>().Count(k => Monsters.IsBoss(k) && Counter("beast:" + k.ToString().ToLowerInvariant()) > 0);

    /// <summary>Every spark so far: one with each level from the second on, and one for the first boss of every kind.</summary>
    public int SparksEarned => Math.Max(0, Level - 1) + BossKinds;

    /// <summary>Those that haven't been spent.</summary>
    public int Sparks => Math.Max(0, SparksEarned - PowersKnown.Values.Sum(p => Core.Powers.Spent(p.Quick, p.Strong)));

    public bool Knows(Power p) => PowersKnown.ContainsKey(p);
    public int Quickness(Power p) => PowersKnown.TryGetValue(p, out var k) ? k.Quick : 0;
    public int Strength(Power p) => PowersKnown.TryGetValue(p, out var k) ? k.Strong : 0;

    /// <summary>The seconds it rests between one use and the next.</summary>
    public float RestOf(Power p) => Core.Powers.Rests[Quickness(p)];

    /// <summary>Learns a power for a spark, and puts it on the first key that's free.</summary>
    public bool LearnPower(Power p)
    {
        if (Knows(p) || Sparks < Core.Powers.LearnPrice) return false;
        PowersKnown[p] = (0, 0);
        if (Array.IndexOf(PowerSlots, null) is >= 0 and var free) PowerSlots[free] = p;
        return true;
    }

    /// <summary>Makes a power come back sooner.</summary>
    public bool Quicken(Power p)
    {
        if (!PowersKnown.TryGetValue(p, out var k) || Core.Powers.QuickCost(k.Quick) is not (> 0 and var cost) || Sparks < cost) return false;
        PowersKnown[p] = (k.Quick + 1, k.Strong);
        return true;
    }

    /// <summary>Makes a power work harder.</summary>
    public bool Strengthen(Power p)
    {
        if (!PowersKnown.TryGetValue(p, out var k) || Core.Powers.StrongCost(k.Strong) is not (> 0 and var cost) || Sparks < cost) return false;
        PowersKnown[p] = (k.Quick, k.Strong + 1);
        return true;
    }

    /// <summary>
    /// Puts a power on a key. If it was on another one, what was here goes there: nothing is ever on two. Put where it is already, it comes off.
    /// </summary>
    public bool PutOnKey(Power p, int slot)
    {
        if (!Knows(p) || slot < 0 || slot >= PowerSlots.Length) return false;
        int was = Array.IndexOf(PowerSlots, p);
        if (was == slot) { PowerSlots[slot] = null; return true; }
        if (was >= 0) PowerSlots[was] = PowerSlots[slot];
        PowerSlots[slot] = p;
        return true;
    }

    /// <summary>The healing light: a share of all the hearts. Returns how much it gave back.</summary>
    public int Mend(float share)
    {
        int had = Health;
        Health = Math.Min(MaxHealth, Health + Math.Max(1, (int)MathF.Round(MaxHealth * share)));
        return Health - had;
    }

    /// <summary>The rain song: every dry bed so many tiles round. Returns how many it watered.</summary>
    public int RainSong(int x, int y, int reach, List<GameEvent> ev) => World.IsInterior ? 0 : RainOn(x, y, reach, ev);

    /// <summary>The harvest wind: picks every ripe crop so many tiles round, as far as there's room in the bag. Returns how many.</summary>
    public int WindHarvest(int x, int y, int reach, List<GameEvent> ev)
    {
        int picked = 0;
        for (int r = 0; r <= reach; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || dx * dx + dy * dy > reach * reach + reach) continue;
                    if (!World.InBounds(x + dx, y + dy) || World.CropAt(x + dx, y + dy) is not { IsMature: true, Dead: false }) continue;
                    if (!Harvest(x + dx, y + dy, ev)) return picked;
                    picked++;
                }
        return picked;
    }

    /// <summary>For saves: "fire:2:1", what it is and how far it has come.</summary>
    internal List<string> PowersAsText() => PowersKnown.Select(p => $"{Core.Powers.Def(p.Key).Id}:{p.Value.Quick}:{p.Value.Strong}").ToList();
    internal List<string> SlotsAsText() => PowerSlots.Select(p => p is { } k ? Core.Powers.Def(k).Id : "").ToList();

    internal void TakePowers(List<string>? known, List<string>? slots)
    {
        PowersKnown.Clear();
        Array.Clear(PowerSlots);
        foreach (var text in known ?? new())
        {
            var part = text.Split(':');
            if (Core.Powers.Get(part[0]) is not { } def) continue;
            int Step(int i, int most) => part.Length > i && int.TryParse(part[i], out int n) ? Math.Clamp(n, 0, most) : 0;
            PowersKnown[def.Kind] = (Step(1, Core.Powers.MostQuick), Step(2, Core.Powers.MostStrong));
        }
        for (int i = 0; i < PowerSlots.Length && i < (slots?.Count ?? 0); i++)
            if (Core.Powers.Get(slots![i]) is { } def && Knows(def.Kind) && !PowerSlots.Contains(def.Kind)) PowerSlots[i] = def.Kind;
    }
}
