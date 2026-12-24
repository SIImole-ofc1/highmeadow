namespace Highmeadow.Core;

/// <summary>Winning somebody's heart, said plainly: what's to be done next, and how.</summary>
public static partial class Courting
{
    /// <summary>How one of the things that matter to her is done.</summary>
    public static string How(string who, string step) => (who, step) switch
    {
        ("marigold", "daylight") => "Talk to her between nine and five. It counts once a day.",
        ("marigold", "beds") => "Any five kinds from your field. Each kind counts once.",
        ("marigold", "flowers") => "Talk to her, choose Give and pick a flower: a sunflower, an edelweiss, a potted plant...",
        ("marigold", "light") => "Set a torch or a lamp down within five steps of her front door.",
        ("hanne", "early") => "Talk to her between five and nine in the morning.",
        ("hanne", "eat") => "Buy four different things at her bakery, choose each in your bar and press C.",
        ("hanne", "cook") => "Cook at a campfire or a stove, a soup or a stew say, then talk to her and choose Give.",
        ("hanne", "wash") => "Knock at her house after half past five (you need 4 hearts), talk to her and choose \"Wash up\".",
        ("ilse", "night") => "Talk to her after seven in the evening.",
        ("ilse", "quiet") => "After dark, talk to her and choose \"(Say nothing.)\".",
        ("ilse", "crystal") => "Crystals are in the quarry, and bosses and mages leave them. Then talk to her and choose Give.",
        ("ilse", "lamps") => "Stay close to her at dusk, while she goes from lamp to lamp with her ladder.",
        ("vesna", "dance") => "Stand near her, hold the right mouse button, and choose Emotes, then Dance.",
        ("vesna", "race") => "Talk to her outside, choose \"Race you!\", and hold Shift all the way.",
        ("vesna", "story") => "Beat a boss, or open a chest in a castle or a crypt, and then go and talk to her.",
        ("vesna", "play") => "After five, stand near her with a guitar in your hand and press C.",
        _ => "",
    };

    /// <summary>What to do next about one of the four, in a sentence or two.</summary>
    public static string Next(GameState s, Villager v)
    {
        if (Of(v) is not { } c) return "";
        if (v.Bond.Hurt > 0) return "She's hurt. Say sorry every day, give her presents she likes, and be patient.";
        if (Together(v)) return Journeys.Can(s, v) ? "You're together! Today she'd go travelling with you: ask her before three." : "You're together! Talk to her and choose \"Us\".";
        if (!v.Bond.Any && s.Counter("met:v" + v.Id) == 0) return "Go and say hello. " + Quests.WhereIs(s, v);
        if (CanAsk(s, v)) return "Now! Talk to her and choose \"Ask her out\".";
        if (Bonds.Due(v) != null) return "She has something to tell you. Go and talk to her.";
        if (c.Steps.FirstOrDefault(x => !Done(v, x)) is { } step) return $"{step.Text}. {How(v.Folk!, step.Id)}";
        int hearts = AskFrom - v.Hearts;
        return hearts > 0 ? $"{(hearts == 1 ? "One more heart" : $"{hearts} more hearts")}: talk to her every day, and give her two presents a week that she loves."
            : "Hear the rest of her story: go on talking to her.";
    }

    /// <summary>What she loves to be given.</summary>
    public static IEnumerable<ItemDef> Favourites(string who) => (Bonds.ByFolk(who)?.Loves ?? Array.Empty<string>()).Where(ItemDb.Exists).Select(ItemDb.Get);
}
