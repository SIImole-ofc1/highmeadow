using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Making a new world: first its name and seed, then how it plays (the season it begins in, the
/// gold to start with, how hard it is, and whether fainting costs the farmer their things), then the
/// land itself (how wide its woods are, how often there is a village, a castle, a crypt or a witch, with
/// a painted map of the very valley it will be), then the farmer: skin, hair, eyes, and a starting outfit. Fancier clothes are sold later by the
/// merchants on the road.
/// </summary>
public sealed class NewWorldScene : IScene, IPictureScene
{
    enum Page { World, Rules, Valley, Land, Farmer }

    const int MaxName = 20, MaxSeed = 12;

    readonly HighmeadowGame _g;
    readonly TitleStage _bg;
    readonly NoticeBoard _worldBoard = new("A new world"), _rulesBoard = new("How this world plays"), _valleyBoard = new("The valley"), _landBoard = new("The land");
    readonly Random _rng = new();
    readonly Appearance _look = new();
    // (Big is how every world was before there was a choice; there may be too much of a good thing.)
    readonly WorldRules _rules = new() { Villages = Often.Medium, Castles = Often.Medium, Crypts = Often.Medium, Witches = Often.Medium };
    Page _page;
    string _name = "Highmeadow";
    string _seed;
    int _focus;          // page 1: 0 name, 1 seed, 2 dice, 3 next, 4 back. page 2: rows
    float _caret;
    float _fadeOut = -1, _dark;
    /// <summary>The page that's on its way, through a moment of dark.</summary>
    Page? _to;
    float _spin;
    /// <summary>Which way the farmer faces on the page (0 front, 1 right, 2 back, 3 left), and a moment of stepping after a turn.</summary>
    int _facing;
    float _turnT;
    /// <summary>The right-hand page shows the clothes (true) or the farmer's looks.</summary>
    bool _clothesTab;
    static readonly int[] FacingDirs = { 0, 3, 1, 2 };

    static readonly ClothingSlot[] OutfitSlots =
    {
        ClothingSlot.Hat, ClothingSlot.Top, ClothingSlot.Bottom, ClothingSlot.Shoes,
        ClothingSlot.Cloak, ClothingSlot.Glasses, ClothingSlot.Neck, ClothingSlot.Wrist, ClothingSlot.Back,
    };
    /// <summary>The farmer page: the look down the left, the outfit down the right, buttons underneath.</summary>
    enum FRow { Gender, Skin, Hair, HairColour, Eyes, Marks, Lips, Shadow, Blush, Hat, Top, Bottom, Shoes, Cape, Glasses, Neck, Wrist, Pack, Welcome, Surprise, Begin, Back }

    static readonly FRow[] LookRows = { FRow.Gender, FRow.Skin, FRow.Hair, FRow.HairColour, FRow.Eyes, FRow.Marks, FRow.Lips, FRow.Shadow, FRow.Blush };
    static readonly FRow[] OutfitRows =
        { FRow.Hat, FRow.Top, FRow.Bottom, FRow.Shoes, FRow.Cape, FRow.Glasses, FRow.Neck, FRow.Wrist, FRow.Pack, FRow.Welcome };
    static readonly FRow[] ButtonRows = { FRow.Surprise, FRow.Begin, FRow.Back };

    static bool IsMakeUp(FRow r) => r is FRow.Lips or FRow.Shadow or FRow.Blush;
    static bool IsButton(FRow r) => r >= FRow.Surprise;

    /// <summary>The rows shown now, in the order Up and Down step through them. Make-up shows for a female farmer.</summary>
    List<FRow> Rows => (_clothesTab ? OutfitRows.AsEnumerable() : LookRows.Where(r => _look.Female || !IsMakeUp(r))).Concat(ButtonRows).ToList();

    static string Label(FRow r) => r switch
    {
        FRow.HairColour => "Hair colour",
        FRow.Lips => "Lipstick",
        FRow.Shadow => "Eye shadow",
        FRow.Surprise => "Surprise me",
        FRow.Pack => "Back",
        _ => r.ToString(),
    };

    public NewWorldScene(HighmeadowGame g, TitleStage bg)
    {
        _g = g;
        _bg = bg;
        _bg.Clear();
        _bg.OpenWindow();
        _seed = _rng.Next(100000, 999999).ToString();
        if (g.Dev.Menu is "creator" or "creator2") _page = Page.Farmer;
        if (g.Dev.Menu == "creator2")
        {
            // A female farmer in make-up, for checking the face and the extra rows.
            _look.Body = 1;
            _look.HairStyle = 10;
            _look.HairColor = 13;
            _look.Lips = 2;
            _look.Shadow = 1;
            _look.Blush = 1;
            _look.Marks = 1;
            _look.Hat = "";
            _look.Cloak = "cape_short_green";
            _look.Glasses = "glasses_round";
            _look.Neck = "chain_silver";
            _look.Wrist = "watch_leather";
            _look.Back = "satchel_brown";
            _focus = 6;
        }
        if (g.Dev.Menu is "valley" or "valley2" or "valley3" || g.Dev.Menu?.StartsWith("valley:") == true)
        {
            _page = g.Dev.Menu is "valley" or "valley2" ? Page.Valley : Page.Land;
            _focus = g.Dev.Menu switch { "valley2" => 5, "valley3" => 0, "valley" => 1, _ => 1 };
            if (g.Dev.Menu.StartsWith("valley:") && Enum.TryParse(g.Dev.Menu[7..].Split(':')[0], true, out BiomeSize lands)) _rules.Lands = lands;
            // valley:giant:small has few of everything in it.
            if (g.Dev.Menu.Split(':') is { Length: 3 } said && Enum.TryParse(said[2], true, out Often often))
                (_rules.Villages, _rules.Castles, _rules.Crypts, _rules.Witches, _focus) = (often, often, often, often, 3);
            if (g.Dev.Menu == "valley3") _rules.HouseRegion = HouseStyles.Ukrainian;
            _rules.CropGrowth = Growth.Fast;
            _rules.HandyStart = true;
        }
        if (g.Dev.Menu is "rules" or "rules2")
        {
            _page = Page.Rules;
            if (g.Dev.Menu == "rules2")
            {
                _focus = 3;
                _rules.Difficulty = Difficulty.Hard;
                _rules.KeepItems = false;
                _rules.StartSeason = Season.Winter;
                _rules.StartGold = 2500;
            }
        }
    }

    // Multiplayer: making a farmer to join a friend's world. Only the farmer page shows.
    readonly Action<Appearance>? _guestBegin;
    readonly Action? _guestBack;
    readonly string? _guestWorld;

    /// <summary>The farmer page alone, for a friend joining someone's world as a new farmer.</summary>
    public NewWorldScene(HighmeadowGame g, TitleStage bg, string worldName, Action<Appearance> begin, Action back) : this(g, bg)
    {
        _page = Page.Farmer;
        _focus = 0;
        _guestWorld = worldName;
        _guestBegin = begin;
        _guestBack = back;
    }

    static int Cx => HighmeadowGame.ViewW / 2;
    Rectangle Box => _page == Page.Land ? Ui.Center(372, 240) : Ui.Center(310, 228);
    // The farmer page is an open book: the farmer on the left page, the choices on the right.
    static Rectangle TurnLeft => new(CreatorRoom.LeftPage.X + 14, CreatorRoom.LeftPage.Y + 70, 20, 20);
    static Rectangle TurnRight => new(CreatorRoom.LeftPage.Right - 34, CreatorRoom.LeftPage.Y + 70, 20, 20);
    static Rectangle LookTab => new(CreatorRoom.RightPage.X + 8, CreatorRoom.RightPage.Y + 3, 80, 15);
    static Rectangle ClothesTab => new(CreatorRoom.RightPage.X + 96, CreatorRoom.RightPage.Y + 3, 80, 15);

    // ───────────────────────── Page one: the world ─────────────────────────

    Rectangle NameField => new(Box.X + 30, Box.Y + 52, Box.Width - 60, 16);
    Rectangle SeedField => new(Box.X + 30, Box.Y + 96, Box.Width - 104, 16);
    Rectangle DiceButton => new(Box.Right - 70, Box.Y + 96, 40, 16);
    Rectangle NextButton => new(Box.Right - 100, Box.Bottom - 30, 76, 16);
    Rectangle BackButton => new(Box.X + 24, Box.Bottom - 30, 76, 16);

    // ───────────── Pages two to four: how the world plays, the valley, and the land itself ─────────────

    const int FirstPageRows = 5, ValleyRows = 6, LandRows = 6;
    static readonly string[] RuleNames =
    {
        "Game mode", "Season to begin in", "Gold to begin with", "Difficulty", "Keep items when you faint",
        "Length of a day", "Crop growth", "Selling prices", "Rain and snow", "Starting kit", "Monsters grow with you",
        "Houses", "Biome size", "Villages", "Castles", "Crypts", "Witches",
    };
    /// <summary>The rows on this page (then Next, then Back), and the first of them in <see cref="RuleNames"/>.</summary>
    int RuleRows => _page switch { Page.Valley => ValleyRows, Page.Land => LandRows, _ => FirstPageRows };
    int RuleBase => _page switch { Page.Valley => FirstPageRows, Page.Land => FirstPageRows + ValleyRows, _ => 0 };
    Rectangle RuleRow(int i) => _page switch
    {
        Page.Valley => new(Box.X + 16, Box.Y + 30 + i * 15, Box.Width - 32, 14),
        // The land's are in two columns: the map wants its room.
        Page.Land => new(Box.X + 14 + i / 3 * 174, Box.Y + 28 + i % 3 * 16, 170, 15),
        _ => new(Box.X + 16, Box.Y + 32 + i * 17, Box.Width - 32, 15),
    };
    /// <summary>The middle of what a row is set to, between its two arrows.</summary>
    int ValueMid(int i) => _page == Page.Land ? RuleRow(i).Right - 48 : RuleValueX + 40;

    void UpdateRulesPage(Input input)
    {
        _g.Typing = false;
        if (input.Cancel)
        {
            Back();
            return;
        }
        int count = RuleRows + 2;
        if (input.MenuUp) Move(-1, count);
        if (input.MenuDown) Move(1, count);
        int change = _focus < RuleRows ? (input.MenuLeft ? -1 : 0) + (input.MenuRight ? 1 : 0) : 0;
        if (_focus >= RuleRows && (input.MenuLeft || input.MenuRight)) Move(_focus == RuleRows ? 1 : -1, count);

        for (int i = 0; i < RuleRows; i++)
        {
            var r = RuleRow(i);
            if (!r.Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f && _focus != i)
            {
                _focus = i;
                _g.Audio.Play("select", 0.4f);
            }
            if (input.LeftPressed) change = input.Mouse.X < ValueMid(i) ? -1 : 1;
        }
        if (input.LeftPressed)
        {
            if (NextButton.Contains(input.Mouse)) _focus = RuleRows;
            else if (BackButton.Contains(input.Mouse)) _focus = RuleRows + 1;
        }
        if (change != 0)
        {
            ChangeRule(RuleBase + _focus, change);
            _g.Audio.Play("select", 0.6f);
        }
        bool press = input.Confirm || input.InteractPressed || (input.LeftPressed && (NextButton.Contains(input.Mouse) || BackButton.Contains(input.Mouse)));
        if (!press) return;
        if (_focus < RuleRows) Move(1, count);
        else if (_focus == RuleRows)
        {
            if (_page == Page.Rules) _page = Page.Valley;
            else if (_page == Page.Valley) _page = Page.Land;
            else (_to, _dark) = (Page.Farmer, 0);
            _focus = 0;
            _g.Audio.Play("menu");
        }
        else Back();
    }

    void ChangeRule(int row, int d)
    {
        if (row == 0)
        {
            _rules.Creative = !_rules.Creative;
            return;
        }
        switch (row - 1)
        {
            case 0: _rules.StartSeason = (Season)Wrap((int)_rules.StartSeason + d, 4); break;
            case 1:
            {
                var golds = WorldRules.GoldChoices;
                int at = Math.Max(0, Array.IndexOf(golds, _rules.StartGold));
                _rules.StartGold = golds[Math.Clamp(at + d, 0, golds.Length - 1)];
                break;
            }
            case 2: _rules.Difficulty = (Difficulty)Math.Clamp((int)_rules.Difficulty + d, 0, 2); break;
            case 3: _rules.KeepItems = !_rules.KeepItems; break;
            case 4: _rules.DayMinutes = Step(WorldRules.DayChoices, _rules.DayMinutes, d); break;
            case 5: _rules.CropGrowth = (Growth)Math.Clamp((int)_rules.CropGrowth + d, 0, 2); break;
            case 6: _rules.PricePercent = Step(WorldRules.PriceChoices, _rules.PricePercent, d); break;
            case 7: _rules.Rain = (Rainfall)Math.Clamp((int)_rules.Rain + d, 0, 2); break;
            case 8: _rules.HandyStart = !_rules.HandyStart; break;
            case 9: _rules.GrowingMonsters = !_rules.GrowingMonsters; break;
            case 10: _rules.HouseRegion = Wrap(_rules.HouseRegion + 1 + d, HouseStyles.Regions.Length + 1) - 1; break;
            case 11: _rules.Lands = (BiomeSize)Math.Clamp((int)_rules.Lands + d, 0, 3); break;
            case 12: _rules.Villages = More(_rules.Villages, d); break;
            case 13: _rules.Castles = More(_rules.Castles, d); break;
            case 14: _rules.Crypts = More(_rules.Crypts, d); break;
            case 15: _rules.Witches = More(_rules.Witches, d); break;
        }
    }

    /// <summary>To the right there are more of them.</summary>
    static Often More(Often now, int d) => (Often)Math.Clamp((int)now - d, 0, 2);

    static int Step(int[] choices, int now, int d)
    {
        int at = Array.IndexOf(choices, now);
        if (at < 0) at = Array.IndexOf(choices, choices[choices.Length / 2]);
        return choices[Math.Clamp(at + d, 0, choices.Length - 1)];
    }

    string RuleValue(int row) => row == 0 ? (_rules.Creative ? "Creative" : "Survival") : RuleValueOf(row - 1);

    string RuleValueOf(int row) => row switch
    {
        0 => _rules.StartSeason.ToString(),
        1 => $"{_rules.StartGold:N0}g",
        2 => _rules.Difficulty.ToString(),
        3 => _rules.KeepItems ? "On" : "Off",
        4 => $"{_rules.DayMinutes} minutes",
        5 => _rules.CropGrowth.ToString(),
        6 => $"{_rules.PricePercent}%",
        7 => _rules.Rain switch { Rainfall.Dry => "Seldom", Rainfall.Wet => "Often", _ => "Normal" },
        8 => _rules.HandyStart ? "Handy" : "Basic",
        9 => _rules.GrowingMonsters ? "On" : "Off",
        11 => _rules.Lands.ToString(),
        12 => _rules.Villages.ToString(),
        13 => _rules.Castles.ToString(),
        14 => _rules.Crypts.ToString(),
        15 => _rules.Witches.ToString(),
        _ => _rules.HouseRegion is >= 0 and var r && r < HouseStyles.Regions.Length ? HouseStyles.Regions[r] : "Mixed",
    };

    string RuleNote(int row)
    {
        int key = row < RuleRows ? RuleBase + row : 99;
        if (key == 0)
            return _rules.Creative
                ? "Creative: everything is free and never runs out, nothing can hurt you, and / opens a cheat window: any item, any speed, flying, time, weather and more."
                : "Survival: earn your gold, gather and craft what you need, and mind your hearts.";
        return RuleNoteOf(key == 99 ? 99 : key - 1);
    }

    string RuleNoteOf(int key) => key switch
    {
        0 => _rules.StartSeason switch
        {
            Season.Spring => "The valley wakes in spring: the gentlest start. You begin with radish seeds.",
            Season.Summer => "Long warm days. You begin with sunflower seeds.",
            Season.Fall => "Harvest time, and the leaves turning. You begin with carrot seeds.",
            _ => "A hard start: long nights, and only frost kale grows in the cold. You begin with some.",
        },
        1 => "The gold in your pocket on the first morning. 500g is the usual start.",
        2 => WorldRules.Describe(_rules.Difficulty),
        3 => _rules.KeepItems
            ? "Faint, and you wake at home with everything you carried."
            : "Faint, and all you carried stays behind in a satchel where you fell. Go back for it!",
        4 => _rules.DayMinutes switch
        {
            15 => "Real minutes from waking at 6 am until 2 am. 15 is the usual pace; the small hours after 2 run on at the night's pace.",
            < 15 => "A brisk day: the clock runs faster, for a quicker game.",
            _ => "A long, unhurried day: the clock runs slower, with more time for everything.",
        },
        5 => _rules.CropGrowth switch
        {
            Growth.Slow => "Crops sometimes skip a night's growth, even watered.",
            Growth.Fast => "Watered crops often grow two steps in a night.",
            _ => "Watered crops grow a step each night.",
        },
        6 => "What the market stand pays for what you sell, next to the usual prices. Hard pays a fifth less on top.",
        7 => _rules.Rain switch
        {
            Rainfall.Dry => "Mostly clear skies: more watering, and fewer rainy-day fish.",
            Rainfall.Wet => "Rain (and snow in winter) comes often, and waters the crops for you.",
            _ => "Rain now and then, snow in winter.",
        },
        8 => _rules.HandyStart
            ? "Begin with a copper hoe (quicker and less tiring), and 30 wood and 30 stone."
            : "Begin with the plain tools, as usual.",
        9 => _rules.GrowingMonsters
            ? "Every level you gain makes the night's monsters tougher, quicker and more numerous, with more archers, shields and brutes."
            : "Monsters stay as they are, whatever your level.",
        10 => _rules.HouseRegion switch
        {
            HouseStyles.German => "Every village in the valley is German: half-timbered houses, and German names.",
            HouseStyles.Ukrainian => "Every village in the valley is Ukrainian: whitewashed cottages under thatch.",
            HouseStyles.Polish => "Every village in the valley is Polish: highland log houses.",
            HouseStyles.Dutch => "Every village in the valley is Dutch: brick houses with stepped gables.",
            HouseStyles.Nordic => "Every village in the valley is Nordic: red board houses with white trim.",
            HouseStyles.Alpine => "Every village in the valley is Alpine: chalets with wooden balconies.",
            HouseStyles.Mediterranean => "Every village in the valley is Mediterranean: stucco walls under curved clay tiles.",
            _ => "Mixed: each village has a country of its own, from German to Mediterranean. Your own village too.",
        },
        11 => _rules.Lands switch
        {
            BiomeSize.Big => "Every wood, marsh and meadow is twice as wide.",
            BiomeSize.Giant => "Four times as wide: woods to get lost in.",
            BiomeSize.Titanic => "Eight times as wide. Pack some lunch for the way.",
            _ => "The usual valley: something new to see every few steps.",
        },
        12 => _rules.Villages switch
        {
            Often.Small => "Few villages: a long way on foot from one to the next, and all the gladder for the lights at the end of it.",
            Often.Medium => "A village now and then, with some country between them.",
            _ => "Villages all along the road, one after the other.",
        },
        13 => _rules.Castles switch
        {
            Often.Small => "Castles are far apart. When there's one on the skyline, it means something.",
            Often.Medium => "A castle here and there, a good walk from the last.",
            _ => "Castles at every other bend, and somebody dreadful in each.",
        },
        14 => _rules.Crypts switch
        {
            Often.Small => "Hardly any crypts. The dead are left in peace, mostly.",
            Often.Medium => "A crypt now and then, off the road, with the door ajar.",
            _ => "Crypts wherever you look. Bring torches.",
        },
        15 => _rules.Witches switch
        {
            Often.Small => "One witch for a very long stretch of valley. Finding her is half the fun.",
            Often.Medium => "Witches keep a decent distance from each other.",
            _ => "The next witch is never very far. Mind the cauldrons.",
        },
        _ => _focus == RuleRows ? _page switch { Page.Rules => "On to the valley.", Page.Valley => "On to the land.", _ => "On to your farmer." }
            : _page switch { Page.Rules => "Back to the name and seed.", Page.Valley => "Back to how the world plays.", _ => "Back to the valley." },
    };

    int RuleValueX => Box.X + 178;

    void DrawRulesPage(SpriteBatch sb, float t)
    {
        var f = Gfx.Font;
        var box = Box;

        for (int i = 0; i < RuleRows; i++)
        {
            var r = RuleRow(i);
            bool sel = i == _focus;
            if (sel) sb.Fill(r, Hex(0xFFE7A8));
            f.Draw(sb, RuleNames[RuleBase + i], new Vector2(r.X + 6, r.Y + 4), Gfx.TextMid);
            string v = RuleValue(RuleBase + i);
            int mid = ValueMid(i), side = _page == Page.Land ? 41 : 46;
            f.Draw(sb, "◄", new Vector2(mid - side, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
            f.DrawCentered(sb, v, new Vector2(mid, r.Y + 4), Gfx.TextDark);
            f.Draw(sb, "►", new Vector2(mid + side - 6, r.Y + 4), sel ? Hex(0xD9502F) : Ui.Muted);
        }
        int y = RuleRow(RuleRows - 1).Bottom + 6;
        Ui.Rule(sb, box.X + 14, y, box.Width - 28);
        var lines = f.Wrap(RuleNote(_focus), box.Width - 32);
        for (int i = 0; i < lines.Count && i < 5; i++)
            f.DrawCentered(sb, lines[i], new Vector2(box.Center.X, y + 7 + i * 11), Gfx.TextMid);
        if (_page == Page.Land) DrawDraft(sb, new Rectangle(box.X + 16, box.Y + 113, box.Width - 32, ValleyMap.High), t);

        DrawButton(sb, BackButton, "Back", _focus == RuleRows + 1);
        DrawButton(sb, NextButton, "Next ►", _focus == RuleRows);
        Ui.Hints(sb, box.Right - 12, box.Bottom + 6, ("◄►", "Change"), ("Enter", "Next"), ("Esc", "Back"));
    }

    // The valley as it will be: made from the seed and the settings while the page is up, and painted.
    sealed class Drafted { public ValleyMap? Map; }
    (string Key, Drafted Of, Print Sheet)? _draft, _nextDraft;

    string DraftKey => $"{_seed}|{_rules.HouseRegion}|{_rules.Lands}|{_rules.Villages}|{_rules.Castles}|{_rules.Crypts}|{_rules.Witches}|{_rules.StartSeason}";

    /// <summary>Makes a new one whenever something about it has changed, one at a time and out of the way.</summary>
    void UpdateDraft()
    {
        if (_nextDraft is { } ready)
        {
            if (!ready.Sheet.Done) return;
            _draft?.Sheet.Dispose();
            (_draft, _nextDraft) = (ready, null);
        }
        string key = DraftKey;
        if (_draft?.Key == key) return;
        var rules = new WorldRules
        {
            HouseRegion = _rules.HouseRegion, Lands = _rules.Lands, StartSeason = _rules.StartSeason,
            Villages = _rules.Villages, Castles = _rules.Castles, Crypts = _rules.Crypts, Witches = _rules.Witches,
        };
        int seed = SeedNumber(_seed);
        var of = new Drafted();
        _nextDraft = (key, of, new Print(() =>
        {
            of.Map = new ValleyMap(GameState.NewGame(seed, rules: rules).Outdoors, rules.StartSeason);
            return of.Map.Paint();
        }));
    }

    /// <summary>The painted map of the valley with this seed and these settings, drifting past from end to end.</summary>
    void DrawDraft(SpriteBatch sb, Rectangle r, float t)
    {
        var f = Gfx.Font;
        sb.Fill(new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), Hex(0x2B1810));
        sb.Fill(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Hex(0x8A5A30));
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xD9A441));
        sb.Fill(r, Hex(0xEBD5A4));
        if (_draft is not { Of.Map: { } map, Sheet.Tex: { } sheet })
        {
            f.DrawCentered(sb, "Painting your valley...", new Vector2(r.Center.X, r.Center.Y - 4), Ui.Muted);
            return;
        }
        // It begins at home and goes slowly from one end to the other.
        float home = 0.5f + 0.5f * MathF.Sin(t * 0.09f), room = Math.Max(0, sheet.Width - r.Width);
        var part = new Rectangle((int)(home * room), 0, Math.Min(r.Width, sheet.Width), r.Height);
        sb.Draw(sheet, new Vector2(r.X, r.Y), part, Color.White * (_nextDraft == null ? 1 : 0.55f));
        foreach (var spot in map.Spots)
        {
            if (spot.Kind != BuildingKind.VillagerHouse) continue;
            var at = map.At(spot.X, spot.Y);
            int w = f.Measure(spot.Name), x = r.X + (int)at.X - part.X - w / 2;
            if (x > r.X + 2 && x + w < r.Right - 2) f.DrawOutlined(sb, spot.Name, new Vector2(x, r.Y + (int)at.Y + 9), Hex(0x3A2418), Hex(0xF4E4BC));
        }
        static string N(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{(n == 0 ? "no" : n)} {many}";
        string count = _nextDraft != null ? "Painting it anew..." :
            $"Round about home: {N(map.Villages, "village", "villages")}, {N(map.Castles, "castle", "castles")}, {N(map.Crypts, "crypt", "crypts")}, {N(map.Huts, "witch", "witches")}";
        f.DrawCentered(sb, count, new Vector2(r.Center.X, r.Bottom + 6), Gfx.TextMid);
    }

    // ───────────────────────── Page five: the farmer ─────────────────────────

    Rectangle FarmerRow(FRow row)
    {
        var left = CreatorRoom.LeftPage;
        var right = CreatorRoom.RightPage;
        if (IsButton(row))
        {
            int b = Array.IndexOf(ButtonRows, row);
            int[] widths = { 64, 56, 48 };
            int x = left.X + 7;
            for (int i = 0; i < b; i++) x += widths[i] + 4;
            return new Rectangle(x, left.Bottom - 21, widths[b], 16);
        }
        int k = Array.IndexOf(OutfitRows, row);
        if (k < 0) k = LookRows.Where(r => _look.Female || !IsMakeUp(r)).ToList().IndexOf(row);
        return new Rectangle(right.X + 5, right.Y + 24 + k * 15, right.Width - 12, 14);
    }

    public void Update(float dt)
    {
        _caret += dt;
        _spin += dt;
        _turnT = Math.Max(0, _turnT - dt);
        // The room's own sounds: candles burning, and the wind outside the window.
        if (_page == Page.Farmer) _g.Audio.Loop("candles", 0.6f);
        _bg.Update(dt, _fadeOut >= 0 ? 1 - _fadeOut : 1);
        var input = _g.Input;

        // In from the hill to the room with the book, or out again: through a moment of dark.
        if (_to is { } to)
        {
            _g.Typing = false;
            if ((_dark += dt * 5) < 1) return;
            (_page, _to, _dark) = (to, null, 1);
            return;
        }
        _dark = Math.Max(0, _dark - dt * 3.4f);

        if (_fadeOut >= 0)
        {
            _g.Typing = false;
            _fadeOut += dt * 2;
            if (_fadeOut >= 1)
            {
                _fadeOut = -1;
                if (_guestBegin != null)
                {
                    _guestBegin(_look.Clone());
                    return;
                }
                _g.SwitchTo(LoadingScene.Showing(_g, PlayScene.NewWorld(_g, _name.Trim(), SeedNumber(_seed), _look, _rules)));
            }
            return;
        }

        if (_page is Page.Valley or Page.Land) UpdateDraft();
        if (_page == Page.World) UpdateWorldPage(input);
        else if (_page != Page.Farmer) UpdateRulesPage(input);
        else UpdateFarmerPage(input);
    }

    static readonly PadPage FarmerPad = new(LB: Keys.Z, RB: Keys.X, Y: Keys.Tab);
    public PadPage? Pad => _page == Page.Farmer ? FarmerPad : PadPage.Menu;

    void UpdateWorldPage(Input input)
    {
        _g.Typing = _focus <= 1;
        if (input.Cancel)
        {
            Back();
            return;
        }
        if (input.Pressed(Keys.Up) || (input.Pressed(Keys.Tab) && input.Shift)) Move(-1, 5);
        else if (input.Pressed(Keys.Down) || input.Pressed(Keys.Tab)) Move(1, 5);
        else if (_focus > 1 && (input.MenuUp || input.MenuLeft)) Move(-1, 5);
        else if (_focus > 1 && (input.MenuDown || input.MenuRight)) Move(1, 5);

        // Typing into the focused field.
        if (_focus <= 1)
        {
            foreach (char c in input.Typed)
            {
                if (c == '\b')
                {
                    if (_focus == 0 && _name.Length > 0) _name = _name[..^1];
                    if (_focus == 1 && _seed.Length > 0) _seed = _seed[..^1];
                    _caret = 0;
                    continue;
                }
                if (char.IsControl(c) || !Gfx.Font.Has(c)) continue;
                if (_focus == 0 && _name.Length < MaxName && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'')) _name += c;
                if (_focus == 1 && _seed.Length < MaxSeed && (char.IsLetterOrDigit(c) || c == '-')) _seed += c;
                _caret = 0;
            }
        }

        if (input.LeftPressed)
        {
            if (NameField.Contains(input.Mouse)) Focus(0);
            else if (SeedField.Contains(input.Mouse)) Focus(1);
            else if (DiceButton.Contains(input.Mouse)) Activate(2);
            else if (NextButton.Contains(input.Mouse)) Activate(3);
            else if (BackButton.Contains(input.Mouse)) Activate(4);
        }
        if (input.Pressed(Keys.Enter) || (_focus > 1 && (input.Pressed(Keys.Space) || input.InteractPressed)))
        {
            if (_focus <= 1) Move(1, 5);
            else Activate(_focus);
        }
    }

    void Activate(int item)
    {
        _focus = item;
        switch (item)
        {
            case 2:
                _seed = _rng.Next(100000, 999999).ToString();
                _g.Audio.Play("select");
                break;
            case 3:
                if (_name.Trim().Length == 0)
                {
                    _g.Audio.Play("fail");
                    Focus(0);
                    return;
                }
                if (_seed.Trim().Length == 0) _seed = _rng.Next(100000, 999999).ToString();
                _page = Page.Rules;
                _focus = 0;
                _g.Typing = false;
                _g.Audio.Play("menu");
                break;
            case 4:
                Back();
                break;
        }
    }

    void Focus(int f)
    {
        _focus = f;
        _caret = 0;
        _g.Audio.Play("select", 0.5f);
    }

    void Move(int d, int count)
    {
        _focus = (_focus + d + count) % count;
        _caret = 0;
        _g.Audio.Play("select", 0.5f);
    }

    void Back()
    {
        _g.Typing = false;
        _g.Audio.Play("menu");
        if (_guestBack != null)
        {
            _guestBack();
            return;
        }
        if (_page == Page.Farmer)
        {
            (_to, _dark, _focus) = (Page.Land, 0, LandRows);
            return;
        }
        if (_page == Page.Land)
        {
            _page = Page.Valley;
            _focus = RuleRows;
            return;
        }
        if (_page == Page.Valley)
        {
            _page = Page.Rules;
            _focus = RuleRows;
            return;
        }
        if (_page == Page.Rules)
        {
            _page = Page.World;
            _focus = 3;
            return;
        }
        _g.SwitchTo(new TitleScene(_g, _bg));
    }

    /// <summary>Turns the seed text into a number. Words work too: the same word always makes the same valley.</summary>
    static int SeedNumber(string text)
    {
        text = text.Trim();
        if (int.TryParse(text, out int n)) return n & 0x7FFFFFFF;
        uint h = 2166136261;
        foreach (char c in text.ToLowerInvariant()) h = (h ^ c) * 16777619;
        return (int)(h & 0x7FFFFFFF);
    }

    void UpdateFarmerPage(Input input)
    {
        _g.Typing = false;
        if (input.Cancel)
        {
            Back();
            return;
        }
        var rows = Rows;
        int count = rows.Count;
        _focus = Math.Clamp(_focus, 0, count - 1);
        if (input.MenuUp) Move(-1, count);
        if (input.MenuDown) Move(1, count);
        int change = (input.MenuLeft ? -1 : 0) + (input.MenuRight ? 1 : 0);

        // Turning the farmer round, to see every side.
        int turn = (input.Pressed(Keys.Z) ? -1 : 0) + (input.Pressed(Keys.X) ? 1 : 0);
        if (input.LeftPressed && TurnLeft.Contains(input.Mouse)) turn = -1;
        if (input.LeftPressed && TurnRight.Contains(input.Mouse)) turn = 1;
        if (turn != 0)
        {
            _facing = Wrap(_facing + turn, 4);
            _turnT = 0.35f;
            _g.Audio.Play("select", 0.5f);
        }
        // The two tabs of the right-hand page.
        bool flip = input.Pressed(Keys.Tab)
            || (input.LeftPressed && (_clothesTab ? LookTab : ClothesTab).Contains(input.Mouse));
        if (flip)
        {
            _clothesTab = !_clothesTab;
            _focus = 0;
            _g.Audio.Play("page", 0.7f);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            var r = FarmerRow(rows[i]);
            if (!r.Contains(input.Mouse)) continue;
            if (input.MouseIdle < 0.1f && _focus != i)
            {
                _focus = i;
                _g.Audio.Play("select", 0.4f);
            }
            if (input.LeftPressed)
            {
                if (!IsButton(rows[i])) change = input.Mouse.X < r.Center.X + 14 ? -1 : 1;
                else Pick(rows[i]);
            }
        }
        var focused = rows[_focus];
        if (change != 0)
        {
            if (IsButton(focused))
            {
                // Left and right step along the buttons.
                int b = Math.Clamp(Array.IndexOf(ButtonRows, focused) + change, 0, ButtonRows.Length - 1);
                if (ButtonRows[b] != focused) Refocus(ButtonRows[b], true);
            }
            else
            {
                Change(focused, change);
                _g.Audio.Play("select", 0.6f);
            }
        }
        if ((input.Confirm || input.InteractPressed) && IsButton(rows[_focus])) Pick(rows[_focus]);
    }

    /// <summary>Puts the focus back on a row after the list of rows has changed shape.</summary>
    void Refocus(FRow row, bool sound = false)
    {
        _focus = Math.Max(0, Rows.IndexOf(row));
        if (sound) _g.Audio.Play("select", 0.5f);
    }

    void Pick(FRow row)
    {
        switch (row)
        {
            case FRow.Surprise:
                Surprise();
                Refocus(FRow.Surprise);
                _g.Audio.Play("wear");
                break;
            case FRow.Begin:
                _g.Audio.Play("morning");
                _fadeOut = 0;
                if (!_g.IsDevRun && _guestBegin == null) SceneryView.GetReady(_look, _rules.StartSeason, cover: GrowingRow.Room);
                break;
            case FRow.Back:
                Back();
                break;
        }
    }

    static int Wrap(int v, int n) => ((v % n) + n) % n;

    void Change(FRow row, int d)
    {
        switch (row)
        {
            case FRow.Gender:
                _look.Body = Wrap(_look.Body + d, 2);
                Refocus(FRow.Gender);
                break;
            case FRow.Skin: _look.Skin = Wrap(_look.Skin + d, Appearance.SkinCount); break;
            case FRow.Hair: _look.HairStyle = Wrap(_look.HairStyle + d, Appearance.HairStyleCount); break;
            case FRow.HairColour: _look.HairColor = Wrap(_look.HairColor + d, Appearance.HairColorCount); break;
            case FRow.Eyes: _look.Eyes = Wrap(_look.Eyes + d, Appearance.EyeCount); break;
            case FRow.Marks: _look.Marks = Wrap(_look.Marks + d, Appearance.MarkCount); break;
            case FRow.Lips: _look.Lips = Wrap(_look.Lips + d, Appearance.LipCount); break;
            case FRow.Shadow: _look.Shadow = Wrap(_look.Shadow + d, Appearance.ShadowCount); break;
            case FRow.Blush: _look.Blush = Wrap(_look.Blush + d, Appearance.BlushCount); break;
            case FRow.Welcome:
                _g.Settings.WelcomeLetter = !_g.Settings.WelcomeLetter;
                _g.SaveSettings();
                break;
            default:
                var slot = OutfitSlots[row - FRow.Hat];
                var options = Choices(slot);
                int at = options.IndexOf(_look.Worn(slot));
                _look.Wear(slot, options[Wrap(at + d, options.Count)]);
                break;
        }
    }

    /// <summary>The starting clothes for a slot. A hat, a cape and the accessories are optional.</summary>
    static List<string> Choices(ClothingSlot slot)
    {
        var list = ClothingDb.Starters(slot).Select(c => c.Id).ToList();
        if (slot is not (ClothingSlot.Top or ClothingSlot.Bottom or ClothingSlot.Shoes)) list.Insert(0, "");
        return list;
    }

    void Surprise()
    {
        _look.Body = _rng.Next(2);
        _look.Skin = _rng.Next(Appearance.SkinCount);
        _look.HairStyle = _rng.Next(Appearance.HairStyleCount);
        _look.HairColor = _rng.Next(Appearance.HairColorCount);
        _look.Eyes = _rng.Next(Appearance.EyeCount);
        _look.Marks = _rng.NextDouble() < 0.3 ? 1 + _rng.Next(Appearance.MarkCount - 1) : 0;
        int MakeUp(int count) => _rng.NextDouble() < 0.6 ? 1 + _rng.Next(count - 1) : 0;
        _look.Lips = MakeUp(Appearance.LipCount);
        _look.Shadow = MakeUp(Appearance.ShadowCount);
        _look.Blush = MakeUp(Appearance.BlushCount);
        foreach (var slot in OutfitSlots)
        {
            var options = Choices(slot);
            // The extras turn up now and then, not on everyone.
            bool extra = slot >= ClothingSlot.Cloak;
            _look.Wear(slot, extra && _rng.NextDouble() < 0.55 ? "" : options[_rng.Next(options.Count)]);
        }
    }

    string ValueText(FRow row) => row switch
    {
        FRow.Gender => _look.Female ? "Female" : "Male",
        FRow.Skin => $"Tone {_look.Skin + 1}",
        FRow.Hair => Sprites.HairStyleNames[_look.HairStyle],
        FRow.HairColour => Sprites.HairColorNames[_look.HairColor],
        FRow.Eyes => $"Colour {_look.Eyes + 1}",
        FRow.Marks => Sprites.MarkNames[_look.Marks],
        FRow.Lips => Sprites.LipNames[_look.Lips],
        FRow.Shadow => Sprites.ShadowNames[_look.Shadow],
        FRow.Blush => Sprites.BlushNames[_look.Blush],
        FRow.Welcome => _g.Settings.WelcomeLetter ? "Read the letter" : "Skip it",
        _ => ClothingDb.Get(_look.Worn(OutfitSlots[row - FRow.Hat]))?.Name ?? "None",
    };

    /// <summary>A little patch of the chosen colour beside a row, where the row picks one.</summary>
    Color? Swatch(FRow row) => row switch
    {
        FRow.Skin => Sprites.SkinTones[_look.Skin],
        FRow.HairColour => Sprites.HairColors[_look.HairColor],
        FRow.Eyes => Sprites.EyeColors[_look.Eyes],
        FRow.Lips when _look.Lips > 0 => Sprites.LipColors[_look.Lips],
        FRow.Shadow when _look.Shadow > 0 => Sprites.ShadowColors[_look.Shadow],
        FRow.Blush when _look.Blush > 0 => Sprites.BlushColors[_look.Blush],
        _ => null,
    };

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>The valley from its hill; or, once it's about the farmer, what there is of it outside the window of the room.</summary>
    public void DrawUnder(SpriteBatch sb, Rectangle view)
    {
        if (_page == Page.Farmer) _bg.DrawOutside(sb, view, 0.16f);
        else _bg.Draw(sb, view);
    }

    public void Draw(SpriteBatch sb)
    {
        float t = _bg.Time;
        sb.Begin(samplerState: SamplerState.PointClamp);
        if (_page != Page.Farmer)
        {
            if (_page == Page.World) _worldBoard.Hang(sb, Box, () => DrawWorldPage(sb, t));
            else (_page == Page.Rules ? _rulesBoard : _page == Page.Valley ? _valleyBoard : _landBoard).Hang(sb, Box, () => DrawRulesPage(sb, t));
            NoticeBoard.Finish(sb);
        }
        else
        {
            // A snug room in the evening, the valley outside its window, and the book open on the desk.
            CreatorRoom.DrawRoom(sb, t);
            CreatorRoom.DrawBook(sb, t);
            DrawFarmerPage(sb, t);
            CreatorRoom.DrawCandles(sb, t);
            sb.End();
            // The candles' light flickers over everything.
            sb.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
            CreatorRoom.DrawLight(sb, t);
            sb.End();
            sb.Begin(samplerState: SamplerState.PointClamp);
            Ui.Hints(sb, CreatorRoom.Book.Right, HighmeadowGame.ViewH - 13, ("◄►", "Change"), ("Tab", "Page"), ("Z X", "Turn"), ("Enter", "Choose"), ("Esc", "Back"));
        }
        float dark = Math.Max(_dark, _fadeOut);
        if (dark > 0) sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), Color.Black * Math.Min(1, dark));
        sb.End();
    }

    void DrawWorldPage(SpriteBatch sb, float t)
    {
        var f = Gfx.Font;
        var box = Box;

        f.Draw(sb, "Name of your valley", new Vector2(NameField.X, NameField.Y - 12), Gfx.TextMid);
        DrawField(sb, NameField, _name, _focus == 0);
        f.Draw(sb, "Seed: the same seed grows the same valley", new Vector2(SeedField.X, SeedField.Y - 12), Gfx.TextMid);
        DrawField(sb, SeedField, _seed, _focus == 1);
        DrawButton(sb, DiceButton, "Roll", _focus == 2);

        string note = "Each world keeps its own farm, house, animals and calendar.";
        var words = f.Wrap(note, box.Width - 44);
        for (int i = 0; i < words.Count; i++) f.DrawCentered(sb, words[i], new Vector2(box.Center.X, box.Y + 128 + i * 11), Ui.Muted);
        DrawButton(sb, BackButton, "Back", _focus == 4);
        DrawButton(sb, NextButton, "Next ►", _focus == 3);
        Ui.Hints(sb, box.Right - 12, box.Bottom + 6, ("Tab", "Next field"), ("Enter", "Continue"), ("Esc", "Back"));
    }

    void DrawField(SpriteBatch sb, Rectangle r, string text, bool focused)
    {
        sb.Fill(r, focused ? Hex(0xFFF9EC) : Gfx.ParchmentDark);
        sb.Border(r, focused ? Hex(0xD9502F) : Hex(0x9C8466));
        var f = Gfx.Font;
        f.Draw(sb, text, new Vector2(r.X + 5, r.Y + 4), Gfx.TextDark);
        if (focused && (_caret % 1f) < 0.55f)
            sb.Fill(new Rectangle(r.X + 6 + f.Measure(text), r.Y + 3, 1, 10), Gfx.TextDark);
    }

    static void DrawButton(SpriteBatch sb, Rectangle r, string text, bool focused)
    {
        sb.Fill(r, focused ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
        sb.Border(r, focused ? Hex(0xD9502F) : Hex(0x7A5636));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 4), Gfx.TextDark);
    }

    static readonly string[] FacingNames = { "Front", "Right side", "Back", "Left side" };

    void DrawFarmerPage(SpriteBatch sb, float t)
    {
        var f = Gfx.Font;
        var left = CreatorRoom.LeftPage;
        var mouse = _g.Input.Mouse;
        f.DrawCentered(sb, _guestWorld != null ? $"Your farmer for {_guestWorld}" : "Your farmer", new Vector2(left.Center.X, left.Y + 5), Gfx.TextDark);
        Ui.Rule(sb, left.X + 16, left.Y + 17, left.Width - 32);

        // The farmer on a round rag rug, turned whichever way the arrows say, taking a step or two as they turn.
        int cx = left.Center.X, floor = left.Y + 134;
        Rug(sb, cx, floor, 54, 11);
        int dir = FacingDirs[_facing];
        int frame = _turnT > 0 ? ((int)(_turnT * 12) % 2 == 0 ? 1 : 2) : 0;
        var src = Sprites.FarmerFrame(dir, frame);
        var flip = dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        const int scale = 4;
        var at = new Vector2(cx - src.Width * scale / 2, floor + 2 - src.Height * scale);
        sb.Draw(Gfx.Glow, new Rectangle(cx - 24, floor - 5, 48, 10), Color.Black * 0.35f);
        sb.Draw(Sprites.FarmerSheet(_look), at, src, Color.White, 0, Vector2.Zero, scale, flip, 0);
        RoundButton(sb, TurnLeft, "◄", TurnLeft.Contains(mouse));
        RoundButton(sb, TurnRight, "►", TurnRight.Contains(mouse));
        f.DrawCentered(sb, FacingNames[_facing], new Vector2(cx, floor + 15), Ui.Muted);

        // The right-hand page: its two tabs, then the choices on the open one.
        Tab(sb, LookTab, "Look", !_clothesTab);
        Tab(sb, ClothesTab, "Clothes", _clothesTab);
        var rows = Rows;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var r = FarmerRow(row);
            bool sel = i == _focus;
            if (IsButton(row))
            {
                var color = row == FRow.Begin ? Hex(0x2E6B2A) : Gfx.TextDark;
                sb.Fill(r, sel ? Hex(0xFFE7A8) : Hex(0xEAD9B4));
                sb.Border(r, sel ? Hex(0xD9502F) : Hex(0x7A5636));
                f.DrawCentered(sb, Label(row), new Vector2(r.Center.X, r.Y + 4), color);
                continue;
            }
            if (sel) sb.Fill(r, Hex(0xFFE7A8) * 0.85f);
            if (row == FRow.Welcome) Ui.Rule(sb, r.X, r.Y - 1, r.Width);
            bool look = Array.IndexOf(LookRows, row) >= 0;
            f.Draw(sb, Label(row), new Vector2(r.X + 4, r.Y + 3), IsMakeUp(row) ? Hex(0x9A4A6A) : Gfx.TextMid);
            int vx = r.X + (look ? 76 : 62);
            f.Draw(sb, "◄", new Vector2(vx - 12, r.Y + 3), sel ? Hex(0xD9502F) : Ui.Muted);
            f.Draw(sb, ValueText(row), new Vector2(vx, r.Y + 3), Gfx.TextDark);
            if (Swatch(row) is Color sw)
            {
                var patch = new Rectangle(r.Right - 22, r.Y + 3, 8, 8);
                sb.Fill(patch, sw);
                sb.Border(patch, Hex(0x5A4030));
            }
            f.Draw(sb, "►", new Vector2(r.Right - 10, r.Y + 3), sel ? Hex(0xD9502F) : Ui.Muted);
        }
    }

    /// <summary>A round rag rug, braided in rings of colour.</summary>
    static void Rug(SpriteBatch sb, int cx, int cy, int rx, int ry)
    {
        uint[] rings = { 0x7A3A2A, 0xC88A4A, 0x5A7A4A, 0xE8C88A, 0x9A4A3A, 0xD8B070 };
        for (int k = 0; k < rings.Length; k++)
        {
            float sx = rx * (1 - k * 0.15f), sy = ry * (1 - k * 0.15f);
            for (int y = -(int)sy; y <= (int)sy; y++)
            {
                float half = sx * MathF.Sqrt(Math.Max(0, 1 - (y / sy) * (y / sy)));
                sb.Fill(new Rectangle((int)MathF.Round(cx - half), cy + y, (int)MathF.Round(half * 2), 1), Hex(rings[k]));
            }
        }
    }

    /// <summary>A round red button like a wax seal, with an arrow pressed into it.</summary>
    static void RoundButton(SpriteBatch sb, Rectangle r, string glyph, bool hot)
    {
        int cx = r.Center.X, cy = r.Center.Y, rad = r.Width / 2;
        for (int y = -rad; y <= rad; y++)
        {
            float half = MathF.Sqrt(rad * rad - y * y);
            var c = y < -rad / 2 ? Hex(hot ? 0xE0645Au : 0xC0463Au) : Hex(hot ? 0xC8463Au : 0xA8322Au);
            sb.Fill(new Rectangle((int)MathF.Round(cx - half), cy + y, (int)MathF.Round(half * 2), 1), c);
        }
        Gfx.Font.DrawCentered(sb, glyph, new Vector2(cx + 1, cy - 3), Hex(0xFFF3D6));
    }

    /// <summary>A tab at the top of the page: a red ribbon when open, pale paper when not.</summary>
    static void Tab(SpriteBatch sb, Rectangle r, string text, bool on)
    {
        sb.Fill(r, on ? Hex(0xA8322A) : Hex(0xE2D0AC));
        sb.Fill(new Rectangle(r.X, r.Y, r.Width, 1), on ? Hex(0xD0584A) : Hex(0xF2E6CC));
        if (!on) sb.Border(r, Hex(0xB89A70));
        else
        {
            sb.Fill(new Rectangle(r.Center.X - 3, r.Bottom, 7, 1), Hex(0xA8322A));
            sb.Fill(new Rectangle(r.Center.X - 2, r.Bottom + 1, 5, 1), Hex(0xA8322A));
            sb.Fill(new Rectangle(r.Center.X - 1, r.Bottom + 2, 3, 1), Hex(0xA8322A));
        }
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 4), on ? Hex(0xFFF3D6) : Gfx.TextMid);
    }
}
