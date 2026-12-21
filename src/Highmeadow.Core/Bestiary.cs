namespace Highmeadow.Core;

/// <summary>
/// One page of the journey book: a monster or a boss, where and when it's met, how to fight it, and
/// what it leaves behind. Every page is there from the start; the book counts how many you've beaten.
/// </summary>
public sealed record BeastPage(string Id, string Name, MonsterKind Kind, string Where, string When, string Fight, string Drops, string Lore)
{
    public bool Boss { get; init; }
    /// <summary>For skeletons: which kind.</summary>
    public SkeletonType? Skeleton { get; init; }
    /// <summary>How quick it is on its feet, 1 (slow) to 5 (very quick).</summary>
    public int Speed { get; init; } = 2;
    /// <summary>A shorter name for the book's list, where a long one won't fit.</summary>
    public string? Short { get; init; }
    public string ListName => Short ?? Name;

    /// <summary>The counter the game bumps each time one is beaten.</summary>
    public string Counter => Skeleton is { } t && t != SkeletonType.Club ? $"beast:skeleton:{t.ToString().ToLowerInvariant()}" : "beast:" + Kind.ToString().ToLowerInvariant();
}

public static class Bestiary
{
    public static readonly IReadOnlyList<BeastPage> All = new BeastPage[]
    {
        new("slime", "Night Slime", MonsterKind.Slime, "Anywhere in the valley after dark, and in crypts.", "From the first night.",
            "Slow and soft: it comes at you in little hops. Meet it with the sword. It keeps away from lamps and torches, so a lit yard is a safe yard.",
            "Shadow essence, and now and then a lump of coal.", "A wobbling lump of the night itself. It shrieks when it sees you.") { Speed = 1 },
        new("gnome", "Night Gnome", MonsterKind.Gnome, "The valley at night, and castles.", "From the second night.",
            "It crouches for a moment, then darts in with a thorn. Step aside when it crouches and hit it as it shoots past.",
            "A few coins from its pockets; sometimes copper or iron ore.", "A little thief in a drooping nightcap, cackling as it comes.") { Speed = 4 },
        new("skeleton", "Skeleton", MonsterKind.Skeleton, "The valley late at night; castles and crypts.", "From the fourth night, after ten (any hour from level 6).",
            "It lifts its bone club high before it swings. Back off when the club goes up, then strike while it recovers.",
            "Bones.", "Rattles as it walks, and screams when it spots you.") { Skeleton = SkeletonType.Club, Speed = 2 },
        new("skeleton_knife", "Knife Skeleton", MonsterKind.Skeleton, "The valley late at night; castles and crypts.", "From the second night (or level 2).",
            "Quick, with short stabs. Keep moving, and hit it in the moment after each stab.",
            "Bones.", "Lighter than the others, and far quicker.") { Skeleton = SkeletonType.Knife, Speed = 4, Short = "Skel. Knife" },
        new("skeleton_shield", "Shield Skeleton", MonsterKind.Skeleton, "The valley late at night; castles and crypts.", "From the second night (or level 2).",
            "Its wooden shield takes your first blow and breaks. Break it, or get round behind, and then it's an ordinary skeleton.",
            "Bones.", "Hides behind a battered round shield.") { Skeleton = SkeletonType.Shield, Speed = 2, Short = "Skel. Shield" },
        new("skeleton_archer", "Skeleton Archer", MonsterKind.Skeleton, "The valley late at night; castles and crypts.", "From the third night (or level 3).",
            "Keeps its distance and looses arrows. Close in fast in a zigzag, or roll through the arrows; up close it's frail.",
            "Bones.", "Never comes to you: you have to go to it.") { Skeleton = SkeletonType.Archer, Speed = 2, Short = "Skel. Archer" },
        new("skeleton_brute", "Skeleton Brute", MonsterKind.Skeleton, "The valley late at night; castles and crypts.", "From the fifth night (or level 5).",
            "It flashes red before it throws a bomb or a bottle of fire at your feet. Move the moment it flashes, and stay out of the flames.",
            "Plenty of bones.", "Big, slow and twice as tough.") { Skeleton = SkeletonType.Brute, Speed = 1, Short = "Skel. Brute" },
        new("bat", "Bat", MonsterKind.Bat, "The valley at night; castles and crypts.", "From the third night.",
            "It flutters round your head, then folds its wings and swoops. Swing as it comes in; it's frail.",
            "Shadow essence.", "Small, quick and hard to pin down.") { Speed = 4 },
        new("wolf", "Grey Wolf", MonsterKind.Wolf, "The valley at night, in packs of two or three.", "From the fifth night.",
            "They circle you. One drops into a crouch with a growl, then springs: jump or roll aside, and hit it as it wheels away.",
            "A bone, sometimes wool.", "Runs with its pack and comes at you from behind.") { Speed = 4 },
        new("ghost", "Crypt Ghost", MonsterKind.Ghost, "The valley late at night, and crypts.", "From the sixth night, late.",
            "Drifts through walls. When it wails, it's about to rush you. Now and then it thins almost to nothing: wait for it to come back.",
            "Shadow essence; sometimes a crystal.", "See-through and cold. It moans as it floats.") { Speed = 2 },
        new("mage", "Dark Mage", MonsterKind.Mage, "The valley late at night, and castles.", "From the seventh night (or level 5).",
            "It blinks from place to place and hurls violet bolts. Close in between blinks and hit hard; it's not tough.",
            "A purse of coins, shadow essence, sometimes a crystal.", "Laughs as it fades away.") { Speed = 3 },
        new("mimic", "Mimic", MonsterKind.Mimic, "Among the ordinary chests in castles and crypts.", "Always, down in the ruins.",
            "A chest that bites. Watch for one whose lid chatters open a crack. Awake, it gapes before it lunges: step aside, then hit it while it sits panting.",
            "A chest's worth of loot, old coins, sometimes a crystal.", "About one chest in four, more in the grander ruins.") { Speed = 3 },
        new("spider", "Spider", MonsterKind.Spider, "Crypts and castles, and forests at night.", "Always in the ruins; in the woods after dark.",
            "Quicker than any skeleton. It skitters in zigzags, bites and scuttles back. Stand your ground and hit it as it comes in.",
            "Silk, sometimes a spider eye.", "Black, brown, green, pale, crimson or violet, but just as quick.") { Speed = 5 },
        new("weaver", "Weaver Spider", MonsterKind.Weaver, "Crypts and castles, and deep forests at night.", "Always in the ruins; in the woods after dark.",
            "It hangs back. When it glows red, a web is coming in a moment and a half: get out of its line. A web holds you fast for 2 seconds. Up close it bites hard.",
            "Silk and spider eyes.", "Big, hairy, and patient.") { Speed = 2 },
        new("golem", "Stone Golem", MonsterKind.Golem, "Asleep before the great chest of some castles and crypts.", "Once; a toppled golem stays toppled.",
            "Jump the ring of heaving stone when it slams the floor, and watch for the red ring where a boulder will land. Hit it while it's slow to get up. Half beaten, it gets quicker.",
            "Stone, iron and gold ore, crystal, coal, and a lot of XP.", "A mossy mound with flowers on top, until it wakes.") { Boss = true, Speed = 1 },
        new("king", "The Hollow King", MonsterKind.King, "On the throne of every castle.", "Once; a fallen king stays fallen.",
            "He swings his great sword in wide arcs. Every so often he stops dead, blazing red, then charges: get out of the way, and if he hits a wall he's dazed. That's your moment.",
            "A hoard of gold, gold ore and crystal.", "A giant in dark plate, a crown on his helm.") { Boss = true, Speed = 2, Short = "Hollow King" },
        new("iron_golem", "Iron Golem", MonsterKind.IronGolem, VaultWhere, Once,
            "Like the stone golem it slams the floor (jump the ring) and hurls lumps of iron, but molten iron drips from its seams and burns where it falls. Half beaten it blazes red-hot: when it stops dead and glows, run, because three slams and a rain of molten iron are coming.",
            "Iron bars and ore, coal, gold ore and a ruby.", "A boxy furnace of riveted plate with two red eyes.") { Boss = true, Speed = 1 },
        new("brood_queen", "Brood Queen", MonsterKind.BroodQueen, VaultWhere, Once,
            "She pounces, and the floor heaves where she lands: watch her crouch and get clear. She spits a fan of three webs and calls her spiderlings out of the dark. Kill the little ones quickly or they swarm you.",
            "Spider silk and eyes, a ruby, and a purse of gold.", "A giant black spider with a crimson hourglass.") { Boss = true, Speed = 3, Short = "Brood Queen" },
        new("frost_widow", "Frost Widow", MonsterKind.FrostWidow, VaultWhere, Once,
            "She looses a fan of ice shards that freeze you where you stand for a moment, then pounces. Roll through the shards or get behind a pillar, and hit her after each pounce.",
            "Spider silk and eyes, sapphires and a crystal.", "Pale as frost, with blue bands and icy fangs.") { Boss = true, Speed = 3, Short = "Frost Widow" },
        new("venom_mother", "Venom Mother", MonsterKind.VenomMother, VaultWhere, Once,
            "She lobs globs of venom that burst into bubbling green pools. Watch for the red ring where each will land and keep out of the pools. She pounces, and calls spiderlings to her.",
            "Spider silk and eyes, emeralds and jade.", "Green and violet, dripping poison.") { Boss = true, Speed = 3, Short = "Venom Mother" },
        new("bone_colossus", "Bone Colossus", MonsterKind.BoneColossus, VaultWhere, Once,
            "A giant of stacked bones with a club made from a thigh bone. It smashes the floor (jump the ring), throws skulls, and charges with its head down: step aside, and if it hits a wall it's dazed. Half beaten, it raises skeletons.",
            "A great heap of bones, coal, iron and gold ore, a topaz.", "Three times as tall as a skeleton, ribs like a ship's.") { Boss = true, Speed = 2, Short = "Colossus" },
        new("slime_sovereign", "Slime Sovereign", MonsterKind.SlimeSovereign, VaultWhere, Once,
            "It squashes down and hurls itself high in the air, coming down where you were standing: keep moving, and jump the ring it makes. It splits off little slimes. Half beaten, it bounces three times in a row.",
            "Shadow essence, a gem from its crown, and its crown's gold.", "A great wobbling slime in a little gold crown.") { Boss = true, Speed = 2, Short = "Sovereign" },
        new("wraith_lord", "Wraith Lord", MonsterKind.WraithLord, VaultWhere, Once,
            "It vanishes and comes back behind you, swinging its scythe. It looses a fan of cold violet bolts and calls up ghosts. Turn round the moment it fades, and strike just after it swings.",
            "Shadow essence, crystals, amethysts and silver bars.", "A tall shadow in a tattered cloak and a crown of black iron.") { Boss = true, Speed = 3, Short = "Wraith Lord" },
        new("dire_alpha", "Dire Alpha", MonsterKind.DireAlpha, VaultWhere, Once,
            "A wolf as big as a horse. It springs on you, bites, and charges with its head low; it howls, and its pack comes running. Step aside from the charge and hit it as it turns.",
            "Meat, wool, bones and a topaz.", "Scarred and grey, with eyes like lamps.") { Boss = true, Speed = 4, Short = "Dire Alpha" },
        new("archmage", "Archmage", MonsterKind.Archmage, VaultWhere, Once,
            "It blinks about the room and looses volleys of violet bolts. It calls bats, and half beaten it brings down a rain of fire. Close in the moment it reappears and hit hard: its robes don't stop a sword.",
            "A purse of old gold, crystals, a sapphire and an amethyst; sometimes its staff.", "An old master of the dark mages, with a staff topped by a burning crystal.") { Boss = true, Speed = 2 },
    }.Concat(Summons.All.Select(Called)).ToArray();

    /// <summary>A summoned boss's page: where its summoning item is made and from what, and how to fight it.</summary>
    static BeastPage Called(SummonDef d)
    {
        var (fight, speed, shortName) = d.Boss switch
        {
            MonsterKind.PumpkinKing => ("It bounces after you on its vines and comes down hard: get out of the ring. From further off it lobs flaming pumpkins (watch the red rings) and calls night gnomes out of its leaves. Hit it as it lands.", 2, "Pumpkin King"),
            MonsterKind.ScarecrowBaron => ("It bursts into a flock of crows and comes together somewhere else, then sweeps its sickle. It flings crows at you in a fan and calls bats. Turn the moment it scatters, and hit it as it swings.", 3, "Scarecrow"),
            MonsterKind.ElderTreant => ("Slow but very tough. It drives its roots into the ground (jump the ring), hurls logs and wakes night gnomes. Keep moving round it and hit it after each slam.", 1, "Elder Treant"),
            MonsterKind.HiveEmpress => ("It hovers out of reach and looses fans of stingers, then dives at you. Step aside from the dive and hit it as it lands; roll through the stingers.", 4, "Hive Empress"),
            MonsterKind.MoleTyrant => ("It digs down out of sight and bursts up somewhere else. It slams the ground, charges with its claws out and flings rocks. Watch the earth for where it will come up.", 3, "Mole Tyrant"),
            MonsterKind.BogMonarch => ("It leaps high and comes down with a quake: keep moving. It lashes with its tongue, spits globs of bog venom that leave burning pools, and calls slimes.", 2, "Bog Monarch"),
            MonsterKind.StormRoc => ("It flies high, throws fans of lightning and dives at you. Step aside from the dive and strike as it climbs back up; roll through the lightning.", 4, "Storm Roc"),
            MonsterKind.MagmaSalamander => ("It lobs gobs of molten rock that burn where they land, charges with its head low and snaps. Keep off the burning ground and hit it after a charge.", 3, "Salamander"),
            MonsterKind.Yeti => ("It pounds the ground (jump the ring), hurls great snowballs, throws ice shards that freeze you for a moment, and charges. Hit it when it stops to pound.", 2, "Mountain Yeti"),
            MonsterKind.MushroomMatriarch => ("Slow, and it lobs clouds of spores that leave poison pools. It bursts into spores and grows back somewhere else, and calls slimes out of the ground. Keep out of the pools and close in after it regrows.", 1, "Matriarch"),
            MonsterKind.ClockworkKnight => ("It charges with its lance of a sword, slams the ground and fires brass bolts. It's very tough: step aside from the charge (into a wall it stops, dazed) and hit it then.", 2, "Clockwork Knight"),
            MonsterKind.MoonMoth => ("It flutters out of reach, throws fans of moonlit dust, vanishes and comes back somewhere else, and calls bats. Hit it whenever it comes down low.", 3, "Moon Moth"),
            MonsterKind.CrystalBasilisk => ("It throws fans of crystal shards, charges and snaps. Roll through the shards and strike it after a charge.", 3, "Basilisk"),
            MonsterKind.ShadowStag => ("It charges with its antlers down, vanishes into the dusk and steps out somewhere else, throws shadow bolts and calls ghosts. Step aside from the charge and hit it as it turns.", 4, "Shadow Stag"),
            _ => ("It springs at you and stings, lobs globs of venom that leave burning pools, and charges. Watch its tail and hit it after it springs.", 3, "Scorpion"),
        };
        string made = $"Called up out in the valley with a {d.ItemName}, made at a {StationName(d.Station)} from {List(d.Needs.Select(n => $"{n.Count} {ItemDb.Get(n.Item).Name.ToLowerInvariant()}"))}.";
        return new BeastPage(d.Kind.Replace(' ', '_'), string.Join(" ", d.Kind.Split(' ').Select(Cap)), d.Boss, made,
            "Whenever its summoning item is lifted up out in the valley. Only one of each item in the world at a time, until its boss is beaten.",
            fight, List(Summons.Hoard(d.Boss).Select(h => ItemDb.Get(h.Item).Name.ToLowerInvariant())) + ", and a purse of gold.", Cap(d.Calls) + ".")
        { Boss = true, Speed = speed, Short = shortName };
    }

    static string StationName(Station st) => st switch { Station.Cauldron => "witch's cauldron", _ => st.ToString().ToLowerInvariant() };
    static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    static string List(IEnumerable<string> items)
    {
        var l = items.ToList();
        return l.Count <= 1 ? string.Concat(l) : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[^1];
    }

    const string VaultWhere = "Asleep before the great chest of some castles and crypts: each ruin has its own boss.";
    const string Once = "Once; a beaten boss stays beaten.";

    public static BeastPage Get(string id) => All.First(p => p.Id == id);
}
