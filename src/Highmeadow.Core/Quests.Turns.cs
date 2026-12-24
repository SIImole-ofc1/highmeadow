namespace Highmeadow.Core;

/// <summary>
/// Whose turn it is to ask. They don't all come at once: at most two of them have a quest for the farmer at a time,
/// counting those that are under way. When one is done (or given up, or nobody has come to hear it for a couple of days)
/// it's the turn of whoever has been waiting longest.
/// </summary>
public static partial class Quests
{
    /// <summary>How many have a quest for the farmer at the same time.</summary>
    public const int AtOnce = 2;
    /// <summary>For how many days somebody holds on to their turn when the farmer doesn't come, or says "not now".</summary>
    public const int Patience = 2;

    /// <summary>The first two in a new valley: what they want is learnt on the way.</summary>
    static readonly string[] Firsts = { "tobiah", "bruno" };

    /// <summary>It's their turn to ask.</summary>
    static bool HasTurn(Villager v) => v.Bond.QuestTurn > 0;

    /// <summary>What they ask the farmer for now, if it's their turn. Null while one is running, or when that's enough for one day.</summary>
    public static Quest? Offer(GameState s, Villager v) => HasTurn(v) ? Wants(s, v) : null;

    /// <summary>Those who have something to ask at the moment.</summary>
    public static List<Villager> Asking(GameState s) => Givers(s).Where(v => Offer(s, v) != null).ToList();

    /// <summary>Whether the farmer could go and hear what they want. (Nobody is sent to the witch before they've found her.)</summary>
    /// <remarks>(And somebody who won't even speak to the farmer doesn't ask them for anything.)</remarks>
    static bool Around(GameState s, Villager v) => !Courting.Refuses(v) && (v.Folk != "witch" || v.Bond.Any || s.Counter("met:witch") > 0);

    /// <summary>Their turn is over: they go to the end of the line.</summary>
    static void EndTurn(GameState s, Villager v) => (v.Bond.QuestTurn, v.Bond.QuestHad) = (0, s.Clock.TotalDays + 1);

    /// <summary>For tests and pictures: it's this one's turn, whoever else has been waiting.</summary>
    public static void GiveTurn(GameState s, Villager v)
    {
        int busy = Givers(s).Count(o => o != v && o.Bond.Quest != null);
        foreach (var o in Givers(s).Where(o => o != v && o.Bond.Quest == null && HasTurn(o)).Skip(Math.Max(0, AtOnce - 1 - busy))) o.Bond.QuestTurn = 0;
        v.Bond.QuestTurn = s.Clock.TotalDays + 1;
    }

    /// <summary>Sees to it that two have something to ask, or one if a quest is under way, and none with two of those. Returns whose turn has just come.</summary>
    public static List<Villager> Deal(GameState s)
    {
        int today = s.Clock.TotalDays + 1;
        var all = Givers(s).ToList();
        int room = AtOnce - all.Count(v => v.Bond.Quest != null);
        var asking = all.Where(v => HasTurn(v) && v.Bond.Quest == null).OrderBy(v => v.Bond.QuestTurn).ToList();
        foreach (var v in asking.Where(v => Wants(s, v) == null).ToList())
        {
            EndTurn(s, v);
            asking.Remove(v);
        }
        // (More on hand than there should be, from an older farm: they keep their place in the line.)
        foreach (var v in asking.Skip(Math.Max(0, room)).ToList())
        {
            v.Bond.QuestTurn = 0;
            asking.Remove(v);
        }
        var called = new List<Villager>();
        if (room <= 0 || asking.Count >= room && asking.All(v => today - v.Bond.QuestTurn < Patience)) return called;

        bool fresh = all.All(v => v.Bond is { QuestHad: 0, Quest: null, QuestsDone.Count: 0 });
        int Place(Villager v) => fresh && Array.IndexOf(Firsts, v.Folk) is >= 0 and var first ? first - Firsts.Length : 0;
        var waiting = new Queue<Villager>(all.Where(v => !HasTurn(v) && v.Bond.Quest == null && Around(s, v) && Wants(s, v) != null)
            .OrderBy(Place).ThenBy(v => v.Bond.QuestHad).ThenBy(v => Seeds.Mix(s.Seed, today, Array.IndexOf(Folk, v.Folk))));
        foreach (var v in asking.Where(v => today - v.Bond.QuestTurn >= Patience).ToList())
        {
            if (waiting.Count < room - asking.Count + 1) break;
            EndTurn(s, v);
            asking.Remove(v);
        }
        for (; asking.Count < room && waiting.TryDequeue(out var next); called.Add(next))
        {
            next.Bond.QuestTurn = today;
            asking.Add(next);
        }
        return called;
    }
}
