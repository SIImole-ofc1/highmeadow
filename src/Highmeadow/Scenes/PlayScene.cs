using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The valley: walking, jumping, farming, fishing, building, the houses, the backpack,
/// the animals and night creatures, menus, saving, and going to bed.
/// The work is split over several files: this one runs the modes, the day and the camera.
/// </summary>
public sealed partial class PlayScene : IScene, IHiResScene, IPictureScene
{
    enum Mode { Playing, Dialogue, Shop, Backpack, Building, Pause, Controls, Settings, SleepConfirm, Door, FadeOut, Summary, FadeIn, Villager, Land, Wheel, Achievements, Waystones, Teleport, Skills, Dead, BossIntro, BossFall, Cutscene, Cheats, SleepWait, Chat, Invite, Friends, Songs, Gift, Heart, Works, Letter, Photo, Fitting, LoftConfirm, Furnace, Calendar, Stables }

    const float ImpactDelay = 0.13f;

    readonly HighmeadowGame _g;
    readonly GameState _s;

    /// <summary>Whose farm it is and what time of year and weather it is there, for the picture on the way in.</summary>
    public (Appearance Look, Season? Season, Weather? Weather) Setting => (_s.Look, _s.Clock.Season, _s.Weather);
    readonly string? _worldId;
    readonly MeadowView _view = new();
    readonly Player _player = new();
    readonly Goat _goat = new();
    readonly Hud _hud = new();
    readonly ShopMenu _shop = new();
    readonly ChoiceBox _choice = new();
    readonly SignMenu _sign = new();
    readonly DialogueBox _dialogue = new();
    readonly MorningPage _summary = new();
    readonly SettingsMenu _settings;
    readonly Backpack _backpack;
    readonly FishingGame _fishing = new();
    readonly List<GameEvent> _ev = new();
    readonly List<IActor> _actors = new();
    readonly Random _rng = new();

    Mode _mode = Mode.Playing;
    Vector2 _cam;
    readonly Minimap _minimap = new();
    readonly SkillTree _tree = new();
    readonly LevelUpShow _levelUp = new();
    bool _treeFromPause;
    float _shake;
    float _fade;          // black over the screen while going to bed and waking up
    float _enterFade = 1; // fade in from the title screen
    bool _passedOut;
    bool _stayedUp;      // the night ran out with the farmer still up: the day turns over where they stand
    bool _dozed;         // left alone at night, the farmer nodded off: walked home to bed
    /// <summary>Left untouched this long at night, the farmer nods off and sleeps till morning.</summary>
    const float DozeAfter = 120;
    bool _warnedLate, _warnedVeryLate;
    bool _tipsTouched;
    string? _pauseNote;

    // Going through a door: the screen dips to black, the world changes, and it comes back.
    Action? _doorAction;
    float _doorT;
    string? _doorLabel;   // where the door leads, shown while the screen is dark

    // The door: fade to black, hold a moment on the place's name while it loads, fade back in.

    Input In => _g.Input;
    Particles Parts => _view.Fx;
    void Sfx(string name) => _g.Audio.Play(name);
    void Sfx(string name, float volume, float jitter = 0) => _g.Audio.Play(name, volume, jitter);

    /// <summary>True when this world is written to disk: a real game, not a test run.</summary>
    bool CanSave => _worldId != null && !_g.IsDevRun;

    PlayScene(HighmeadowGame g, GameState s, string? worldId, SavedSpot? spot)
    {
        _g = g;
        _s = s;
        _worldId = worldId;
        _settings = new SettingsMenu(g, inGame: true);
        _backpack = new Backpack(g);
        _player.Look = s.Look;
        PlaceFromSpot(spot);
        PlaceGoat();
        _hud.SnapGold(s.Gold);
        _hud.Sound = (n, v) => Sfx(n, v, 0.12f);
        _levelUp.Sound = (n, v) => Sfx(n, v, 0.03f);
        _levelUp.Grown = SpringUp;
        _shopNews.Sound = (n, v) => Sfx(n, v, 0.03f);
        _hud.ShowTips = s.DaysPlayed == 1;
        _warnedLate = s.Clock.Minutes >= 24 * 60;
        _warnedVeryLate = s.Clock.Minutes >= 25 * 60;
        if (s.Weather == Weather.Rain && s.Clock.Minutes > 7 * 60) _puddles.Soak(0.8f); // it's been raining all morning
        DayCycle.ApplySeasonDecor(s);
        SyncAnimals(force: true);
        SyncVillagers();
        SnapCamera();
        _view.Ambient.Reset(_cam);
    }

    // ───────────────────────── Starting ─────────────────────────

    /// <summary>Makes a brand new world, saves it right away, and starts it with a welcome letter.</summary>
    public static PlayScene NewWorld(HighmeadowGame g, string name, int seed, Appearance look, WorldRules rules)
    {
        var s = GameState.NewGame(seed, name, look, rules);
        string? id = null;
        if (!g.IsDevRun)
        {
            id = Worlds.NewId(name);
            try
            {
                Worlds.Save(s, id);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine("Couldn't save the new world: " + ex.Message);
            }
        }
        var scene = new PlayScene(g, s, id, null);
        if (!g.Settings.WelcomeLetter) return scene;
        scene._dialogue.Show("A letter on the door",
            $"Welcome to {name}! The little cabin on the village square is yours now, along with the meadow behind it.",
            "The soil next to the cabin is already tilled. Plant your radish seeds there, then hold E or C with the watering can to water every patch that's dry.",
            "Bruno sells seeds at his stand by the fountain, right across from your door, from 8 am to 6 pm. Merchants with wagons stop by the fountain too.",
            "The road runs the whole length of the valley, past villages and lone cottages. Say hello to the folk there: they trade, and each village elder sells land if you need more room to farm.",
            "Press Tab for your backpack: craft torches, furniture and fences, plan new buildings, and change your clothes.",
            "And whenever you wonder how something is done, press U. That's the guide: it tells you what to do first, how to beat each boss, how to win somebody's heart, and a good deal more.",
            "Fires burn on the mountains at night and the dark gets deep. Lamps and fires keep the night monsters away.",
            "And say hello to Pebble the goat. She loves a scratch behind the ears. Enjoy the mountain air!");
        scene._mode = Mode.Dialogue;
        return scene;
    }

    /// <summary>Loads a saved world from the world list.</summary>
    public static PlayScene LoadWorld(HighmeadowGame g, string id)
    {
        var s = Worlds.Load(id, out var spot);
        var scene = new PlayScene(g, s, id, spot);
        scene.MorningNotice();
        if (s.MovedIn) scene.TellOfTheMove();
        return scene;
    }

    /// <summary>
    /// The first time a farm from before the village square is opened: its cabin has come down to the
    /// square, and the neighbours have left a letter to say so.
    /// </summary>
    void TellOfTheMove()
    {
        var layout = _s.Outdoors.Layout;
        string village = layout.Villages.Find(v => v.Home)?.Name is { Length: > 0 } its ? its : "the village";
        bool left = _s.Outdoors.FindBuilding(BuildingKind.Stall) is not { } stall || _s.Outdoors.FindBuilding(BuildingKind.Fountain) is not { } fountain || stall.X < fountain.X;
        _dialogue.Show("A letter on your door",
            $"Dear {(_s.FarmerName.Length > 0 ? _s.FarmerName : "neighbour")}, don't be alarmed! Last night all of us in {village} put your cabin on rollers and brought it down to the square. It stands right across from the fountain now.",
            "Everything inside is just as you left it, and your fields are where they've always been, up behind the house. Whatever stood in our way we set down close by, chests and all. Any paving and fence posts we had to lift are lying by your door.",
            $"Bruno got tired of walking up that path too. His seed stand is by the fountain now, on the {(left ? "left" : "right")}, and the merchants' wagons will stop to the right of it.",
            $"You're one of us, so your door ought to be on our street. Welcome home! Your neighbours in {village}");
        _mode = Mode.Dialogue;
    }

    /// <summary>Where the save left the farmer: indoors or out. Falls back to the cabin door.</summary>
    void PlaceFromSpot(SavedSpot? spot)
    {
        // (A farmer who was outdoors when the neighbours moved the cabin wakes up at its new door.)
        if (spot is { } sp && !(_s.MovedIn && sp.Location == 0))
        {
            if (sp.Location != 0 && _s.Outdoors.BuildingById(sp.Location) is { } b && _s.CanGoInto(b)) _s.Enter(b);
            else _s.GoOutside();
            if (_s.World.InBounds((int)MathF.Floor(sp.X / World.Tile), (int)MathF.Floor(sp.Y / World.Tile)) && !Physics.Collides(_s.World, sp.X, sp.Y))
            {
                _player.PlaceAtPixel(new Vector2(sp.X, sp.Y));
                return;
            }
            if (_s.World.IsInterior)
            {
                var e = WorldGen.RoomEntry(_s.World);
                _player.PlaceAt(e.X, e.Y, 1);
                return;
            }
        }
        _s.GoOutside();
        _player.PlaceAt(_s.Outdoors.Layout.CabinDoorFront.X, _s.Outdoors.Layout.CabinDoorFront.Y, 0);
    }

    /// <summary>A scene set up from the command line, for screenshots and testing. Never saves.</summary>
    public static PlayScene ForDev(HighmeadowGame g)
    {
        var d = g.Dev;
        SavedSpot? spot = null;
        var s = d.WorldFile is { } file ? SaveSystem.Load(file, out spot) : GameState.NewGame(1234);
        if (d.Season is { } season) s.Clock.Season = season;
        if (d.Day is { } day) s.Clock.Day = Math.Clamp(day, 1, GameClock.DaysPerSeason);
        if (d.Shops is { } far)
        {
            int rank = Math.Clamp(far[0] - '0', 1, ShopGrowth.MaxRank);
            foreach (var v in s.Everybody.Where(ShopGrowth.Has)) (v.Standing.Rank, v.Standing.GrewOn) = (rank, far.EndsWith(":new") ? s.Clock.TotalDays : -1);
            // (And the farmer is as far as that takes.)
            s.Level = s.ShopLevel = s.ShopGoal = Math.Max(s.Level, (rank - 1) * ShopGrowth.Turns.Count * ShopGrowth.EveryLevels);
        }
        if (d.Hour is { } hour) s.Clock.Minutes = (int)(hour * 6) * 10;
        if (d.Weather is { } weather)
        {
            s.Weather = weather;
            if (weather == Weather.Rain) DayCycle.WaterAllSoil(s.World);
        }
        if (d.Demo) PlantDemo(s);
        if (d.Farm) DevFarm(s);
        if (s.Clock.Season == Season.Winter)
        {
            // A snowman and a few drifts by the cabin, to see them in screenshots.
            DayCycle.ApplySeasonDecor(s);
            var door = s.Outdoors.Layout.CabinDoorFront;
            int placed = 0;
            for (int dx = -7; dx <= 7 && placed < 4; dx++)
            {
                int x = door.X + dx, y = door.Y + 3 + Math.Abs(dx) % 2;
                if (Math.Abs(dx) < 2 || !s.Outdoors.IsClear(x, y) || s.Outdoors.GroundAt(x, y) != Ground.Grass) continue;
                s.Outdoors.ObjectAt(x, y) = placed == 0 ? WorldObject.Placed("snowman") : WorldObject.Of(ObjType.SnowPile, placed % 2);
                if (placed == 0) s.Outdoors.ObjectAt(x, y).Variant = 1;
                placed++;
                dx += 2;
            }
        }
        if (d.Merchant) s.Merchant = new MerchantVisit { Name = "Mira the Tailor", LookSeed = 5, Stock = { "wizard_hat", "cloak_shadow", "robe_night", "crystal", "lamp_post", "painting" } };
        if (d.HoldItem is { } item && ItemDb.Exists(item))
        {
            if (s.Inventory.Count(item) == 0) s.Inventory.Add(item, ItemDb.Get(item).IsTool ? 1 : 12);
            s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == item);
        }

        if (d.Inside && s.Outdoors.FindBuilding(BuildingKind.Cabin) is { } cabin)
        {
            var room = s.InteriorOf(cabin);
            var e = WorldGen.RoomEntry(room);
            spot = new SavedSpot(cabin.Id, e.X * 16 + 8, (e.Y - 2) * 16 + 10);
        }
        var scene = new PlayScene(g, s, null, spot) { _enterFade = 0 };
        if (d.Pos is { } p && !d.Inside)
        {
            // A spot out past the ends: grow the valley out to it first, as walking there would.
            while (scene._s.GrowValleyNear(p.X)) { }
            scene._player.PlaceAt(p.X, p.Y, d.Facing ?? 0);
        }
        else if (d.Merchant && !d.Inside)
        {
            // Stand a little way along the road from where the wagon stops, to watch it come and go.
            var l = s.Outdoors.Layout;
            scene._player.PlaceAt(l.MerchantStopX - 2, l.MerchantStopY + 2, d.Facing ?? 0);
        }
        else if (d.Facing is { } f) scene._player.Dir = f;
        if (d.Demo) scene._hud.ShowTips = false;
        scene.SyncAnimals(force: true);
        scene.SnapCamera();
        scene._view.Ambient.Reset(scene._cam);
        if (d.Dragon) scene._view.Backdrop.SummonDragon(scene._cam.X, HighmeadowGame.ViewW, 0.45f);
        if (d.Slimes)
            for (int i = 0; i < 3; i++)
                scene._monsters.Add(new Slime(scene._player.Pos + new Vector2(-50 + i * 45, 34 + (i % 2) * 14), 4, i));
        if (d.Monsters)
        {
            // One of each, around the farmer, for a look at them.
            var kinds = new[] { MonsterKind.Slime, MonsterKind.Gnome, MonsterKind.Skeleton, MonsterKind.Gnome };
            var spots = new[] { new Vector2(-52, -18), new Vector2(-24, -44), new Vector2(30, -30), new Vector2(58, -6) };
            for (int i = 0; i < kinds.Length; i++)
                scene._monsters.Add(scene.MakeMonster(kinds[i], scene._player.Pos + spots[i]));
        }
        if (d.Health is { } hp) s.Health = Math.Clamp(hp, 0, s.MaxHealth);
        if (d.MinimapCorner is { } mc)
        {
            g.Settings.Minimap = true;
            g.Settings.MinimapCorner = mc;
        }

        if (d.Bot) scene._bot = scene.BotScript();
        scene._noFalls = d.Bot;

        var near = s.StationsNear(scene._player.Tile.X, scene._player.Tile.Y);
        // "achievements3" opens the achievements on their third page, "settings5" the settings at their fifth tab.
        int Nth(string page) => d.Menu is { } menu && menu.StartsWith(page) && int.TryParse(menu.AsSpan(page.Length), out int n) ? n - 1 : 0;
        int achPage = Nth("achievements"), setTab = Nth("settings");
        if (achPage > 0) d.Menu = "achievements";
        if (setTab > 0) d.Menu = "settings";
        switch (d.Menu)
        {
            case "shop": scene.OpenShop(null); break;
            case "merchant":
                scene._s.Merchant ??= MerchantVisit.Roll(new Random(7), 99, scene._s.OwnedClothes, scene._s.Clock.Season);
                if (scene.SyncMerchant() is { } m) scene.OpenShop(m); break;
            case "atstall": // in front of Bruno's stand, with nothing over it
                if (s.Outdoors.FindBuilding(BuildingKind.Stall) is { } stall)
                {
                    scene._player.PlaceAt(stall.X + stall.W + 1, stall.Y + stall.H, 1);
                    scene.SnapCamera();
                }
                scene._hud.ShowTips = false;
                break;
            case "moved": scene.TellOfTheMove(); break; // the neighbours' letter about the cabin
            case "pause": scene.OpenPause(); break;
            case "pauseat": // back from the settings: it's standing there already
                scene.OpenPause(6);
                break;
            case "pausenews": // with something to spend, and somebody who wrote
                s.SkillPoints = 3;
                scene.OpenPause();
                scene._sign.Open("Menu", 2, there: true, (int)s.Clock.Season, scene.PauseEntries().Select((e, i) => i switch { 1 => e with { Name = "Farmers here", Count = 4 }, 2 => e with { Count = 12, Help = "12 new from your friends." }, _ => e }).ToArray());
                break;
            case "pauseleave": // pulled out again
                scene.OpenPause(6);
                scene._sign.Leave();
                scene._mode = Mode.Playing;
                break;
            case "controls": scene.OpenPause(); scene._mode = Mode.Controls; break;
            case "padwheel" or "padpages": // the wheels as a controller opens them (with --pad)
                scene._wheel.Pinned = d.Menu == "padwheel" ? 6 : 0;
                scene.In.AimFrom = new Microsoft.Xna.Framework.Vector2(HighmeadowGame.ViewW / 2, HighmeadowGame.ViewH / 2);
                scene.OpenPadWheel(pages: d.Menu == "padpages");
                break;
            case "padchat": scene.OpenChat(); break;
            case "padpoint": // the right stick moving the pointer over the pause menu
                scene.OpenPause();
                g.Input.PadScript = new PadState { Right = new Microsoft.Xna.Framework.Vector2(0.1f, 0.05f) };
                break;
            case "achievements":
                // A few earned and a few on the way, for a screenshot.
                s.Bump(Achievements.Planted);
                s.Bump(Achievements.Harvested, 31);
                s.Bump(Achievements.Watered, 100);
                s.Bump(Achievements.Trees, 9);
                s.Bump(Achievements.Built);
                scene.OpenPause();
                scene.OpenAchievements(achPage);
                break;
            case "fight":
                // Mid-slash at a skeleton, already hurt: the trail, the flash, the bar and the number.
                if (scene._s.Inventory.Slots.FirstOrDefault(st => st?.Def is { Kind: ItemKind.Weapon, IsStaff: false }) is { } sword)
                {
                    var sk = scene.MakeMonster(MonsterKind.Skeleton, scene._player.Pos + new Vector2(17, 0));
                    sk.ShowNow();
                    scene._monsters.Add(sk);
                    scene._player.Dir = 3;
                    scene._mouseAim = false;
                    scene.Slash(sword.Def);
                }
                break;
            case "sprinklers": scene.DevSprinklers(); break;
            case "magic": scene.DevMagic(); break;
            case { } special when special.StartsWith("special:"): scene.DevSpecial(special["special:".Length..]); break;
            case "foes": scene.DevFoes(); break;
            case "beasts":
                // The night's newer foes round the farmer, mid-move: a bat swooping, wolves, a ghost and a mage casting.
                s.Clock.Minutes = 22 * 60;
                foreach (var (kind, off) in new[] { (MonsterKind.Bat, new Vector2(26, -14)), (MonsterKind.Wolf, new Vector2(-40, 8)),
                    (MonsterKind.Wolf, new Vector2(-30, 30)), (MonsterKind.Ghost, new Vector2(36, 22)), (MonsterKind.Mage, new Vector2(64, -6)) })
                {
                    var foe = scene.MakeMonster(kind, scene._player.Pos + off, forceChampion: false);
                    foe.ShowNow();
                    scene._monsters.Add(foe);
                }
                break;
            case "golem": scene.DevGolem(asleep: false); break;
            case string show when show.StartsWith("bossshow:"): scene.DevShow(show); break;
            case string bm when bm.StartsWith("boss") && bm.Contains(':'): scene.DevBoss(bm); break;
            case string vm when vm.StartsWith("victory:"): scene.DevVictory(vm); break;
            case string cm when cm.StartsWith("called") && cm.Contains(':'): scene.DevCalled(cm); break;
            case string hm when hm.StartsWith("hunt:"): scene.DevHunt(hm); break;
            case "golemsleep": scene.DevGolem(asleep: true); break;
            case "king" or "kingsleep" or "kingswing" or "bossintro" or "bossspeech" or "twobosses": scene.DevKing(d.Menu); break;
            case "roll": scene._player.Roll(Vector2.UnitX); break; // caught mid-tumble
            case "spin":
                // The super swing at night, slimes all round, caught as the flames come round.
                s.Clock.Minutes = 22 * 60;
                foreach (var off in new[] { new Vector2(34, 4), new Vector2(-30, 10), new Vector2(6, -30), new Vector2(-12, 32) })
                {
                    var slime = scene.MakeMonster(MonsterKind.Slime, scene._player.Pos + off, forceChampion: false);
                    slime.ShowNow();
                    scene._monsters.Add(slime);
                }
                scene._s.Level = 9;
                scene._s.LearnPower(Power.Fire);
                scene.UsePower(Power.Fire);
                scene._spinT = SpinTime * 0.5f;
                scene._spinHit = true;
                break;
            case "soar":
                // A double jump over a tree, caught at the top.
                if (scene.TreeToJump() is { } tree)
                {
                    scene._player.PlaceAt(tree.X - 1, tree.Y, 3);
                    scene.SnapCamera();
                    scene._player.CanDouble = true;
                    scene._player.Jump();
                    scene._player.Jump();
                    scene._botMove = new Vector2(1, 0);
                }
                break;
            case string mu when mu.StartsWith("play:") || mu.StartsWith("blow:"): scene.DevMusic(mu); break;
            case string pw when pw.Split(':')[0] is "power" or "powers": scene.DevPowers(pw); break;
            case string air when air.StartsWith("balloon"): scene._devBalloon = air.Length > 8 ? int.Parse(air[8..]) : 0; break;
            case "castle": scene.DevDungeon(BuildingKind.Castle, ""); break;
            case "castlein": scene.DevDungeon(BuildingKind.Castle, "in"); break;
            case "castlevault": scene.DevDungeon(BuildingKind.Castle, "vault"); break;
            case "castlehall": scene.DevDungeon(BuildingKind.Castle, "hall"); break;
            case "crypt": scene.DevDungeon(BuildingKind.Crypt, ""); break;
            case "castle0" or "castle1" or "castle2": scene.DevDungeon(BuildingKind.Castle, "", d.Menu[^1] - '0'); break;
            case "crypt0" or "crypt1": scene.DevDungeon(BuildingKind.Crypt, "", d.Menu[^1] - '0'); break;
            case "cryptin": scene.DevDungeon(BuildingKind.Crypt, "in"); break;
            case "cryptvault": scene.DevDungeon(BuildingKind.Crypt, "vault"); break;
            case "decor": scene.DevDecor(); break;
            case "witch" or "witchnight" or "witchshop": scene.DevWitch(d.Menu); break;
            case string tm when tm.Split(':')[0] is "cutwitch" or "cutbruno" or "cutmerchant" or "cutbaker" or "talkwitch" or "talkbruno" or "talkmerchant" or "mood":
                scene.DevTalk(tm);
                break;
            case "waystones": scene.DevWaystones(); break;
            case string fu when fu.Split(':')[0] == "furnace": scene.DevFurnace(fu.Length > 8 ? fu[8..] : ""); break;
            case string wk when wk == "works" || wk.StartsWith("works:"): scene.DevWorks(wk); break;
            case "cheats" or "cheatsplayer" or "cheatsworld" or "cheatssearch" or "cheatsadmin": scene.DevCheats(d.Menu); break;
            case "rename": scene.DevWaystones(); scene._stones.Pin(1, "Sunny hill"); break;
            case "teleport":
            case "arrive":
                scene.DevWaystones();
                if (s.Waystones.Count > 1)
                {
                    scene.StartTeleport(Waystones.Ordered(s).Last());
                    // Shots count frames from here: start part-way through the journey.
                    scene._tpT = d.Menu == "teleport" ? 0.35f : TpBack + 0.1f;
                    if (d.Menu == "arrive") scene.UpdateTeleport(0);
                }
                break;
            case "achieve":
                scene._achFirstCheck = false;
                scene._achToast.Add(Achievements.Get("green_thumb")!, Achievements.PrizeFor("green_thumb").Text);
                break;
            case "settings":
                scene.OpenPause();
                scene._settings.Open();
                if (setTab > 0) scene._settings.DevTab(setTab);
                scene._mode = Mode.Settings;
                break;
            case "pageopen": // from the signpost up to a page
                scene.OpenPause();
                for (int i = 0; i < 90; i++) scene._sign.Update(1 / 60f, new Input(), (_, _) => { });
                scene._sign.Sink();
                scene._settings.Open();
                scene._mode = Mode.Settings;
                break;
            case "pageback": // and from a page down to it again
                scene._settings.Open();
                scene._mode = Mode.Settings;
                scene._devBack = 1;
                break;
            case "invite": scene.OpenInvite(fromPause: false); break;
            case "friendlist": scene.OpenFriends(fromPause: false); break;
            case "songs": scene.SongsWin.Open(); scene._mode = Mode.Songs; break;
            case "songscalm": scene.SongsWin.Open(); scene.SongsWin.DevTab("calm"); scene._mode = Mode.Songs; break;
            case "skills":
                // A farmer a few levels in, with points to spend.
                s.Level = s.ShopLevel = s.ShopGoal = 4;
                s.SkillPoints = 2;
                s.Xp = 55;
                foreach (var id in new[] { "swift_can", "deep_can", "garden_plans" }) s.Perks.Add(id);
                scene.OpenTree(fromPause: false);
                break;
            case string lm when lm.Split(':')[0] == "levelup": scene.DevLevelUp(lm); break;
            case string sk when sk.Split(':')[0] == "skills2":
                // Further along: a level-23 farmer with a good part of the Combat page learned.
                s.Level = s.ShopLevel = s.ShopGoal = 23;
                s.Xp = 120;
                s.SkillPoints = 40;
                foreach (var id in new[] { "keen_blade", "precision", "titan_slayer", "second_breath", "swift_can", "rich_soil", "woodcutter",
                             "tough", "stamina", "deep_well", "padded_coat", "nimble", "fireproof", "haggler", "curious", "bright_torch" })
                {
                    var chain = new Stack<Perk>();
                    for (var q = Skills.Get(id); q != null; q = Skills.Before(q)) chain.Push(q);
                    while (chain.Count > 0) s.Learn(chain.Pop().Id);
                }
                s.SkillPoints = 3;
                scene.OpenTree(fromPause: false);
                scene._tree.Show(Array.IndexOf(Skills.Branches, "Combat"), 1, 3);
                scene._tree.Dev = sk.Split(':') is [_, var act] ? act : null;
                break;
            case string sm when sm.StartsWith("shopin:"): scene.DevShop(sm, d.Hour == null); break;
            case string hh when hh.StartsWith("herhome:"): scene.DevHerHome(hh, d.Hour == null); break;
            case string ct when ct.StartsWith("court:"): scene.DevCourt(ct); break;
            case string sf when sf.StartsWith("shopfront:"): scene.DevShopfront(sf[10..]); break;
            case string sn when sn.StartsWith("shopnews"): scene.DevShopNews(sn); break;
            case "song": scene._hud.SongStarted(Audio.Music.Library.Tracks[0].Name); break;
            case "sleep": scene.AskSleep(); break;
            case "door": scene.DevDoorDark(); break;
            case "markers": scene.DevMarkers(); break;
            case "doorin": scene.DevDoor(goingIn: true); break;
            case "doorout": scene.DevDoor(goingIn: false); break;
            case "castledoorin": scene.DevDoor(true, BuildingKind.Castle); break;
            case "castledoorout": scene.DevDoor(false, BuildingKind.Castle); break;
            case "cryptdoorin": scene.DevDoor(true, BuildingKind.Crypt); break;
            case "cryptdoorout": scene.DevDoor(false, BuildingKind.Crypt); break;
            case "housedoorin": scene.DevDoor(true, BuildingKind.House); break;
            case "housedoorout": scene.DevDoor(false, BuildingKind.House); break;
            case "shopdoorin": scene.DevDoor(true, BuildingKind.VillagerHouse); break;
            case "shopdoorout": scene.DevDoor(false, BuildingKind.VillagerHouse); break;
            case "sit": scene._player.SitDown(); break;
            case "beds": // all of them, in two rows on the grass
            {
                var t = scene._player.Tile;
                for (int i = 0; i < Beds.All.Count; i++)
                    for (int k = 0; k < 6; k++) scene._s.World.ObjectAt(t.X - 8 + i % 8 * 2 + k % 2, t.Y - 3 + i / 8 * 3 + k / 2) = k == 2 ? WorldObject.Placed(Beds.All[i].Id) : default;
                break;
            }
            case string ib when ib.Split(':')[0] == "inbed": // the farmer tucked into a bed set down beside them; inbed:moon in that one
            {
                string kind = ib.Contains(':') ? "bed_" + ib.Split(':')[1] : Beds.Plain;
                var t = scene._player.Tile;
                scene._s.World.ObjectAt(t.X + 1, t.Y) = WorldObject.Placed(kind);
                scene._player.LieDown(t.X + 1, t.Y, kind);
                break;
            }
            case "cook": scene._player.Cook(99); break;
            case "satchel":
            {
                // A satchel just right of the farmer, as if they had fainted there.
                var t = scene._player.Tile;
                var w = s.Outdoors;
                w.ObjectAt(t.X + 2, t.Y) = WorldObject.Placed(GameState.SatchelId);
                var bag = w.ChestAt(t.X + 2, t.Y);
                bag[0] = new ItemStack("wood", 40);
                bag[1] = new ItemStack("hoe", 1);
                scene._satchels = 1;
                scene.SatchelNotice();
                break;
            }
            case "wave": scene.WaveHello(); break;
            case "wheel":
                foreach (var fav in new[] { "watering_can", "hoe", "radish_seeds", "torch" })
                    if (ItemDb.Exists(fav)) s.Favourites.Add(fav);
                scene.OpenWheel();
                scene._wheel.Pinned = 9;
                break;
            case "bench":
            {
                // Sit on the nearest bench, for a screenshot.
                var w = s.World;
                var me = scene._player.Tile;
                for (int r = 0; r < 80; r++)
                    for (int y = Math.Max(0, me.Y - r); y <= Math.Min(w.Height - 1, me.Y + r); y++)
                        foreach (int x in new[] { me.X - r, me.X + r })
                            if (w.InBounds(x, y) && w.ObjectAt(x, y).Type == ObjType.Bench)
                            {
                                scene._player.PlaceAt(x, y + 1);
                                scene.SitOn(new Point(x, y));
                                scene.SnapCamera();
                                goto sat;
                            }
                sat:
                break;
            }
            case "wildlife":
                scene._wildFor = scene._s.World;
                scene._wild.Showcase(scene._s.World, scene._player.Pos, s.Clock.Season);
                break;
            case string where when where == "place" || where.StartsWith("place:"): scene.DevPlace(where); break;
            case { } hm when hm.StartsWith("houses"): scene.DevHouses(hm.Length > 6 ? hm[6] - '0' : null, hm.EndsWith("b")); break;
            case "bakery" or "smithy": // in front of the nearest bakery (or smithy) mid-morning
            {
                var w = scene._s.Outdoors;
                s.Clock.Minutes = 10 * 60;
                var role = d.Menu == "bakery" ? VillagerRole.Baker : VillagerRole.Smith;
                var keeper = s.Villagers.Where(v => v.Role == role && w.BuildingById(v.HomeId) != null)
                    .OrderBy(v => Math.Abs(w.BuildingById(v.HomeId)!.X * 16 - scene._player.Pos.X)).FirstOrDefault();
                if (keeper != null)
                {
                    var home = w.BuildingById(keeper.HomeId)!;
                    var front = home.DoorFront;
                    scene._player.Pos = new Vector2(front.X * 16 + 8, (front.Y + 2) * 16 + 4);
                    scene._player.Dir = 1;
                }
                break;
            }
            case "puddles" or "puddlewalk": // a rainy afternoon in the village (or --weather, --season and --hour) with the puddles at their widest (and the farmer walking through one)
                if (d.Weather == null) s.Weather = Weather.Rain;
                if (d.Season == null) s.Clock.Season = Season.Summer;
                if (d.Hour == null) s.Clock.Minutes = 14 * 60;
                if (d.Pos == null)
                {
                    var front = s.Outdoors.Layout.CabinDoorFront;
                    scene._player.PlaceAt(front.X + 1, front.Y + 2, 0);
                    if (d.Menu == "puddlewalk")
                    {
                        scene._player.PlaceAt(front.X - 6, front.Y + 1, 2);
                        scene._botMove = new Vector2(-1, 0);
                    }
                    scene.SnapCamera();
                }
                scene._hud.ShowTips = false;
                scene._puddles.Soak();
                break;
            case "swim": // out in the middle of the nearest lake, swimming, and a dive off the bank
            {
                var w = s.Outdoors;
                var me = scene._player.Tile;
                Point? best = null;
                for (int r = 1; r < 80 && best == null; r++)
                    for (int dy = -r; dy <= r && best == null; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = me.X + dx, y = me.Y + dy;
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && w.IsDeep(x, y) && w.IsDeep(x + 1, y) && w.IsDeep(x - 1, y) && w.IsDeep(x, y + 1)) { best = new Point(x, y); break; }
                        }
                if (best is { } b) scene._player.PlaceAt(b.X, b.Y, 2);
                scene._botMove = new Vector2(-0.4f, 0);
                break;
            }
            case "storm": // a thunderstorm, caught as the lightning strikes
                s.Weather = Weather.Rain;
                s.Clock.Minutes = 15 * 60;
                Skies.Force = "storm";
                scene._view.Ambient.DevBoltIn = d.Frames / 60f - 0.02f;
                break;
            case "wintermorning" or "winternight": // snow at 7 am (or 9 pm) with a torch in hand and a placed one nearby
            {
                s.Clock.Season = Season.Winter;
                s.Clock.Day = 8;
                s.Weather = Weather.Sunny;
                s.Clock.Minutes = d.Menu == "wintermorning" ? 7 * 60 : 21 * 60;
                var w = scene._s.Outdoors;
                var me = scene._player.Tile;
                if (w.InBounds(me.X + 3, me.Y) && w.IsClear(me.X + 3, me.Y)) w.ObjectAt(me.X + 3, me.Y) = WorldObject.Placed("torch");
                int ts = Array.FindIndex(s.Inventory.Slots, 0, Inventory.HotbarSize, st => st?.Id == "torch");
                if (ts >= 0) s.Inventory.Selected = ts;
                break;
            }
            case "autumn" or "autumnnight": // a windy fall day in the woods: leaves falling and blowing, a campfire and a torch burning
            {
                s.Clock.Season = Season.Fall;
                s.Weather = Weather.Sunny;
                s.Clock.Minutes = d.Menu == "autumn" ? 16 * 60 : 21 * 60;
                Skies.Force = "wind";
                var w = scene._s.Outdoors;
                var me = scene._player.Tile;
                for (int dx = 2; dx <= 4; dx += 2)
                    if (w.InBounds(me.X + dx, me.Y) && w.IsClear(me.X + dx, me.Y))
                        w.ObjectAt(me.X + dx, me.Y) = WorldObject.Placed(dx == 2 ? "torch" : "campfire");
                break;
            }
            case "fell": // a tree going over and a rock bursting apart, caught mid-way
                s.Clock.Season = Season.Fall;
                s.Clock.Minutes = 12 * 60;
                scene._devFell = d.Frames / 60f - 0.75f;
                break;
            case "rainbow": // the rainbow bars and every number on, a level gained, and things lying on the ground
            {
                scene._g.Settings.XpStyle = 1;
                scene._g.Settings.EnergyStyle = 1;
                scene._g.Settings.HealthNumber = true;
                scene._s.GainXp(30, scene._player.Tile.X, scene._player.Tile.Y, scene._ev);
                foreach (var (id, dx) in new[] { ("iron_ore", 20), ("wood", -22), ("diamond", 10) })
                {
                    var gd = scene._s.Drop(id, 3, scene._player.Pos.X + dx, scene._player.Pos.Y + 12);
                    scene._ground.Toss(gd, new Vector2(dx, 30), 9);
                }
                break;
            }
            case "fences": // fences running every way: a pen with a gate, and an L
            {
                var w = scene._s.Outdoors;
                var me = scene._player.Tile;
                void Put(int x, int y, string id) { if (w.InBounds(x, y)) w.ObjectAt(x, y) = WorldObject.Placed(id); }
                for (int x = 2; x <= 6; x++) { Put(me.X + x, me.Y - 1, "fence"); Put(me.X + x, me.Y + 3, x == 4 ? "gate" : "fence"); }
                for (int y = 0; y <= 2; y++) { Put(me.X + 2, me.Y + y, "fence"); Put(me.X + 6, me.Y + y, "fence"); }
                for (int y = -1; y <= 3; y++) Put(me.X - 3, me.Y + y, "fence");
                Put(me.X - 4, me.Y + 3, "fence");
                Put(me.X - 5, me.Y + 3, "fence");
                s.Clock.Minutes = 12 * 60;
                break;
            }
            case "fog": // a misty morning
                s.Weather = Weather.Sunny;
                s.Clock.Minutes = 7 * 60;
                Skies.Force = "fog";
                break;
            case "village" or "villagesnow": // the farmer on the road through the nearest village: cobbles, yards and chimney smoke
            {
                var w = scene._s.Outdoors;
                if (d.Menu == "villagesnow") s.Clock.Season = Season.Winter;
                s.Clock.Minutes = 8 * 60;
                if (w.Layout.Villages.Where(v => v.Houses.Count > 1).OrderBy(v => Math.Abs(v.X - scene._player.Pos.X / 16)).FirstOrDefault() is { } vil)
                {
                    int vx = vil.Houses.Select(id => w.BuildingById(id)).Where(b => b != null).Select(b => b!.X + b.W / 2).DefaultIfEmpty(vil.X).First() + 2;
                    scene._player.Pos = new Vector2(vx * 16 + 8, (w.Layout.RoadAt(vx) - 1) * 16 + 10);
                }
                break;
            }
            case "vignette" or "vignettefog" or "vignetteplain": // a strong ember vignette with blur (and fog)
                scene._g.Settings.Vignette = 7;
                scene._g.Settings.VignetteReach = 6;
                scene._g.Settings.VignetteBlur = 7;
                scene._g.Settings.VignetteFog = d.Menu == "vignette" ? 0 : 7;
                scene._g.Settings.VignetteColor = d.Menu == "vignette" ? 2 : 5;
                if (d.Menu == "vignetteplain") WorldShader.Enabled = false;
                break;
            case string go when go.StartsWith("onthego"):   // onthego:eat|beer|potion|smoke[:DIR]: running with something at the mouth
            {
                var part = go.Split(':');
                scene.DevOnTheGo(part.Length > 1 ? part[1] : "eat", part.Length > 2 && int.TryParse(part[2], out int way) ? way : 3);
                break;
            }
            case "emotes" or "emotewheel" or "roast":
                scene.DevEmotes(d.Menu);
                break;
            case "fishnibble" or "fishhit" or "fishreel" or "fishland" or "fishtrophy" or "rack" or "mimic" or "mimicfight" or "mimicchest" or "mimic1" or "mimic2" or "mimic3" or "mimic4":
                scene.DevFishing(d.Menu);
                break;
            case "spiders" or "weaverwarn" or "webshot" or "webbed":
                scene.DevSpiders(d.Menu);
                break;
            case "chat" or "chattyping" or "chatbig" or "chatsmall" or "chatowner":
                scene.DevChat(d.Menu);
                break;
            case "home" or "homenight" or "homeback" or "tobiah" or "cuttobiah" or "butcher" or "seedshop":
                scene.DevHome(d.Menu, setHour: d.Hour == null);
                break;
            case string vm when vm.Split(':')[0] == "villager":
            case "land":
            {
                // villager:N talks to the Nth nearest neighbour, for a look at different faces.
                int nth = d.Menu.Split(':') is { Length: > 1 } bits && int.TryParse(bits[1], out int which) ? which : 0;
                if (scene._villagerActors.Where(v => d.Menu != "land" ? !v.Data.KeepsShop : v.Data.Role == VillagerRole.Elder)
                        .OrderBy(v => Vector2.Distance(v.Pos, scene._player.Pos)).Skip(nth).FirstOrDefault() is { } va)
                {
                    if (d.Hour == null) s.Clock.Minutes = 11 * 60;
                    va.ComeOut();
                    scene.StandBeside(va.Pos);
                    scene.TalkTo(va);
                    if (d.Menu == "land") scene.StartLand();
                }
                break;
            }
            case "backpack": scene.OpenBackpack(Backpack.Tab.Bag, near); break;
            case "tools": // every tier of tool side by side, to tell them apart
                foreach (var id in new[] { "copper_axe", "iron_axe", "gold_axe", "copper_pickaxe", "iron_pickaxe", "copper_hoe", "iron_hoe", "iron_scythe", "iron_sword" })
                    s.Inventory.Add(id, 1);
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                break;
            case "treasures": // the new ores, gems, bars, jewellery and tools in the bag
                for (int i = 0; i < s.Inventory.Slots.Length; i++) s.Inventory.Slots[i] = null;
                foreach (var id in new[] { "diamond_sword", "diamond_pickaxe", "mithril_pickaxe", "mithril_sword", "gold_can", "diamond_scythe", "ruby_sword", "obsidian_blade", "silver_sword", "mithril_axe",
                    "tin_ore", "silver_ore", "mithril_ore", "quartz", "amethyst", "topaz", "jade", "ruby", "sapphire", "emerald", "diamond", "obsidian",
                    "bronze_bar", "silver_bar", "mithril_bar", "diamond_ring", "ruby_amulet", "sapphire_brooch", "emerald_circlet", "amethyst_pendant", "loom", "gem_lamp", "candelabra", "wool" })
                    s.Inventory.Add(id, 1);
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                break;
            case "wares": // what only a shop that has come far sells
                for (int i = 0; i < s.Inventory.Slots.Length; i++) s.Inventory.Slots[i] = null;
                foreach (var id in ShopGrowth.OwnWares) s.Inventory.Add(id, 1);
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                break;
            case "jumpfall": // a full jump on the spot, caught on the way down (side view)
                scene._player.Dir = 3;
                scene._devHoldJump = true;
                scene._botJump = true;
                break;
            case "grassbend": // walking into tall grass, which bends away and wobbles
            {
                var w = scene._s.World;
                var t = scene._player.Tile;
                Point? found = null;
                for (int r = 1; r < 60 && found == null; r++)
                    for (int y = t.Y - r; y <= t.Y + r && found == null; y++)
                        for (int x = t.X - r; x <= t.X + r; x++)
                            if (w.InBounds(x - 2, y) && w.InBounds(x + 1, y) && w.ObjectAt(x, y).Type == ObjType.TallGrass
                                && w.ObjectAt(x + 1, y).Type == ObjType.TallGrass && w.CanStand(x - 2, y, 0) && w.ObjectAt(x - 2, y).Type == ObjType.None)
                            { found = new Point(x, y); break; }
                if (found is { } gt)
                {
                    scene._player.PlaceAt(gt.X - 2, gt.Y, 3);
                    scene._botMove = new Vector2(1, 0);
                }
                break;
            }
            case "bushjelly": // walking through a bush, which squashes and wobbles like jelly
                if (scene.BushToJump(bushOnly: true) is { } jb)
                {
                    scene._player.PlaceAt(jb.X - 1, jb.Y, 3);
                    scene.SnapCamera();
                    scene._botMove = new Vector2(1, 0);
                }
                break;
            case "hop": // jumping over a rock, caught in the air
                if (scene.BushToJump() is { } rock)
                {
                    scene._player.PlaceAt(rock.X - 1, rock.Y, 3);
                    scene._botMove = new Vector2(1, 0);
                    scene._botJump = true;
                }
                break;
            case "bagmove": // the watering can sent down into the bag, caught mid-glide
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                scene._backpack.DevMove(0.5f, 1, shift: true);
                break;
            case "baghand": // a stack in the hand, carried to and fro
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                scene._backpack.DevSwing = true;
                scene._backpack.DevMove(0.6f, 0, shift: false);
                break;
            case "bagquick": // sent away again while it's still being lifted
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                scene._backpack.DevClose(0.36f);
                break;
            case "bagquicker": // and before it has even come down
                scene.OpenBackpack(Backpack.Tab.Bag, near);
                scene._backpack.DevClose(0.10f);
                break;
            case "bagclose": // the pack dropping away
            case "craftclose": // the same on the Craft tab: its page and list drop with the pack
                scene.OpenBackpack(d.Menu == "bagclose" ? Backpack.Tab.Bag : Backpack.Tab.Craft, near);
                scene._backpack.DevClose(0.5f);
                break;
            case "craft":
            case "decortab":
                near.Add(Station.Workbench);
                near.Add(Station.Furnace);
                if (d.Menu == "decortab") s.Inventory.Add("stone", 30);
                scene.OpenBackpack(d.Menu == "craft" ? Backpack.Tab.Craft : Backpack.Tab.Decor, near);
                break;
            case { } find when find.StartsWith("craft:") || find.StartsWith("decortab:"): // the same with something looked for: "craft:iron"
                near.Add(Station.Workbench);
                scene.OpenBackpack(find.StartsWith("craft:") ? Backpack.Tab.Craft : Backpack.Tab.Decor, near);
                scene._backpack.DevFind(find[(find.IndexOf(':') + 1)..]);
                break;
            case "depthl": // stepped off to one side of the cabin, to see its side wall and the trees' sides
            case "depthr":
            {
                var door = scene._s.Outdoors.Layout.CabinDoorFront;
                scene._player.PlaceAt(door.X + (d.Menu == "depthl" ? -7 : 7), door.Y + 2, 0);
                scene.SnapCamera();
                break;
            }
            case "marsh" or "maples" or "blossom": // into the middle of the nearest stretch of one of the newer lands
            {
                var w = scene._s.Outdoors;
                var want = d.Menu == "marsh" ? Biome.Marsh : d.Menu == "maples" ? Biome.MapleWood : Biome.BlossomGrove;
                int home = w.Layout.CabinDoorX, best = -1;
                for (int x = w.MinX + 10; x < w.Width - 10; x++)
                    if (w.Layout.BiomeAt(x) == want && w.Layout.BiomeAt(x + 8) == want && (best < 0 || Math.Abs(x - home) < Math.Abs(best - home))) best = x + 8;
                if (best < 0) break;
                int ry = w.Layout.RoadAt(best);
                scene._player.PlaceAt(best, ry, 0);
                scene.SnapCamera();
                break;
            }
            case "anims": // a maple caught going over and the farmer halfway through a loaf of bread
            {
                var t = scene._player.Tile;
                scene.StartTreeFall(new GameEvent(Fx.TreeFall, t.X + 2, t.Y - 1, Amount: (int)ObjType.Oak | WorldGen.MapleVariant << 8));
                scene._fallingTrees[0].T = TreeFallTime * 0.7f;
                scene._player.ToMouth(Emote.Eat, "bread", 0.3f);
                scene._player.Dir = 0;
                scene.Parts.Puff(scene._player.Pos + new Vector2(-30, 0), 4, 6, new Color(235, 228, 212), 0);
                break;
            }
            case "newtrees": // the trees of the new lands side by side: maples, cherries and willows, with reeds
            {
                var w = scene._s.Outdoors;
                var door = w.Layout.CabinDoorFront;
                int x0 = door.X + 6, y0 = w.Layout.RoadAt(door.X + 10) + 3;
                var rng = new Random(5);
                for (int y = y0 - 1; y < y0 + 9; y++)
                    for (int x = x0 - 1; x < x0 + 16; x++)
                        if (w.InBounds(x, y) && w.GroundAt(x, y) == Ground.Grass) w.ObjectAt(x, y) = default;
                for (int i = 0; i < 3; i++)
                {
                    w.ObjectAt(x0 + 1 + i * 5, y0 + 2) = WorldObject.Of(ObjType.Oak, WorldGen.MapleVariant + i, 8);
                    w.ObjectAt(x0 + 3 + i * 5, y0 + 4) = WorldObject.Of(ObjType.Birch, WorldGen.CherryVariant + i, 5);
                    w.ObjectAt(x0 + 1 + i * 5, y0 + 7) = WorldObject.Of(ObjType.Oak, WorldGen.WillowVariant + i, 8);
                    w.ObjectAt(x0 + 3 + i * 5, y0 + 7) = WorldObject.Of(ObjType.Reed, i, 1);
                }
                for (int i = 0; i < Sprites.BushKinds; i++) w.ObjectAt(x0 + 2 + i * 2, y0) = WorldObject.Of(ObjType.Bush, i, 1);
                scene._player.PlaceAt(x0 + 7, y0 + 5, 0);
                scene.SnapCamera();
                break;
            }
            case "river": // a river beside the farmer: wading in its shallows, a bridge over it, a duck on it
            {
                var w = scene._s.Outdoors;
                var door = w.Layout.CabinDoorFront;
                int x0 = door.X + 14;
                int cx = WorldGen.River(w, 1234, x0 - 12, x0 + 30, -1000, 1);
                if (cx < 0) break;
                int ry = w.Layout.RoadAt(cx) - 3;
                int left = cx - 3;
                while (left < cx + 8 && w.GroundAt(left, ry) != Ground.Water) left++;
                for (int x = left + 1; x < left + 4; x++)
                    if (w.GroundAt(x, ry - 1) == Ground.Water) w.ObjectAt(x, ry - 1) = WorldObject.Placed(World.Bridge);
                scene._player.PlaceAt(left, ry + 1, 3);
                s.Inventory.Add("bridge", 4);
                scene._wild.Spawn(CritterKind.Duck, w, new Vector2((left + 2) * World.Tile + 8, (ry + 4) * World.Tile + 10));
                scene.SnapCamera();
                break;
            }
            case "cookbook": // the Craft tab sorted to food, with the makings of a few meat dishes
                near.Add(Station.Campfire);
                foreach (var (id, n) in new[] { ("venison", 3), ("boar_meat", 2), ("bread", 2), ("tomato", 3), ("flour", 2), ("milk", 4) })
                    s.Inventory.Add(id, n);
                scene._backpack.Category = CraftCat.Food;
                scene.OpenBackpack(Backpack.Tab.Craft, near);
                break;
            case "hunt": // a boar in a temper, a stunned deer and a rabbit, around the farmer
            {
                scene._wildFor = scene._s.World;
                scene._wild.Clear();
                var hw = scene._s.World;
                var me = scene._player.Pos;
                var boar = scene._wild.Spawn(CritterKind.Boar, hw, me + new Vector2(48, 34));
                boar.Hit(1, me, (_, _, _) => { });
                var deer = scene._wild.Spawn(CritterKind.Deer, hw, me + new Vector2(-62, 40));
                deer.Hit(1, me, (_, _, _) => { });
                scene._wild.Spawn(CritterKind.Rabbit, hw, me + new Vector2(-18, 46));
                break;
            }
            case string jm when jm.StartsWith("journey:"):
                // Any page of the journey book by its id ("journey:pumpkin_king"), once met.
                scene.OpenBackpack(Backpack.Tab.Journey, near);
                // "journey:ID:new": none of it has been beaten yet; "journey:in": the page that says what's in the book;
                // for a film "journey:ID:turnN" turns to page N, and "journey:ID:away" closes the pack.
                string[] said = jm.Split(':');
                if (said[^1] != "new" && Bestiary.All.FirstOrDefault(p => p.Id == said[1]) is { } page) scene._s.Counters[page.Counter] = 1;
                foreach (var some in new[] { "slime", "bat", "spider", "wolf", "skeleton", "skeleton_knife", "golem", "pumpkin_king" })
                    if (said[^1] != "new") scene._s.Bump(Bestiary.Get(some).Counter, 3);
                scene._backpack.DevPage(said[1]);
                if (said[^1].StartsWith("turn")) scene._backpack.DevTurn(int.Parse(said[^1][4..]));
                if (said[^1] == "away") scene._backpack.DevClose(1.6f);
                break;
            case string bt when bt.Split(':')[0] == "build": // build[:N]: the page of buildings, with the Nth chosen
                scene.OpenBackpack(Backpack.Tab.Build, near);
                if (bt.Contains(':') && int.TryParse(bt.Split(':')[1], out int plan)) scene._backpack.DevChoose(plan);
                break;
            case "clothes": scene.OpenBackpack(Backpack.Tab.Clothes, near); break;
            case "journey" or "journeyweaver" or "journeyboss" or "journeyalpha" or "journeycolossus":
                scene.OpenBackpack(Backpack.Tab.Journey, near);
                scene._s.Counters["beast:slime"] = 14;
                scene._s.Counters["beast:spider"] = 3;
                scene._backpack.DevPage(d.Menu switch { "journeyweaver" => "weaver", "journeyboss" => "king", "journeyalpha" => "dire_alpha", "journeycolossus" => "bone_colossus", _ => "slime" });
                break;
            case "wardrobe": // every piece owned, to see the grid full and scrolling
                foreach (var cl in ClothingDb.All) s.OwnedClothes.Add(cl.Id);
                s.Look.Hat = "alpine_hat";
                s.Look.Top = "embroidered_shirt";
                s.Look.Bottom = "long_skirt_red";
                s.Look.Shoes = "clogs";
                scene.OpenBackpack(Backpack.Tab.Clothes, near);
                break;
            case "chest":
                var chest = new ItemStack?[Inventory.ChestSize];
                chest[0] = new ItemStack("wood", 60);
                chest[1] = new ItemStack("copper_ore", 14);
                chest[5] = new ItemStack("trout", 3);
                scene.OpenBackpack(Backpack.Tab.Bag, near, chest);
                break;
            case "placing":
                s.Gold = 5000;
                s.Inventory.Add("wood", 400);
                s.Inventory.Add("stone", 200);
                scene.StartBuilding(BlueprintDb.Get(BuildingKind.Coop));
                break;
            case string fm when fm.Split(':')[0] is "gift" or "given" or "heart" or "chapter" or "toast" or "people" or "friendmorning" or "keepsakes": scene.DevFriends(fm); break;
            case string tk when tk.Split(':')[0] == "talk": scene.DevTopics(tk); break;
            case string hs when hs.Split(':')[0] == "homestead": scene.DevHomestead(hs.Contains(':') ? hs.Split(':')[1] : ""); break;
            case string fp when fp.Split(':')[0] == "fit": scene.DevFit(fp); break;
            case string gd when gd.Split(':')[0] == "guide": // guide[:CHAPTER[:ROWS]]: the guide, read this far down
                scene.OpenBackpack(Backpack.Tab.Guide, s.StationsNear(scene._player.Tile.X, scene._player.Tile.Y));
                if (gd.Split(':') is [_, var chapter, ..]) scene._backpack.ShowGuide(chapter);
                scene._devGuide = gd.Split(':') is [_, _, var rows] ? int.Parse(rows) : 0;
                break;
            case string st when st.Split(':')[0] is "stables" or "animals" or "riding": scene.DevAnimals(st.Split(':')); break;
            case string cd when cd.Split(':')[0] == "calendar": // calendar[:SHEETS ON[:DAY]]
                scene.OpenCalendar();
                scene._calendar.DevShow(cd.Split(':') is [_, var on, ..] ? int.Parse(on) : 0, cd.Split(':') is [_, _, var dayOf] ? int.Parse(dayOf) : 0);
                break;
            case string tm when tm.Split(':')[0] is "travel" or "album" or "photo": scene.DevTravel(tm); break;
            case string qm when qm.Split(':')[0] is "quest" or "quests" or "questlist" or "questsigns": scene.DevQuest(qm); break;
            case "dialogue": scene._dialogue.Show("A letter on the door", "Welcome to Highmeadow! The little cabin under the peaks is yours now, along with the meadow around it."); scene._mode = Mode.Dialogue; break;
            case "lowhp": // badly hurt: blood at the screen's edges
                s.Health = s.MaxHealth / 10;
                break;
            case string dm when dm.Split(':') is ["dead" or "deadplain", .. var rest]: // the death screen; "dead:3:0.5" is three seconds on, and half a second into the mending; "deadplain" is it without shaders
                DeathTape.Plain = dm.StartsWith("deadplain");
                scene._devDead = rest.Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                break;
            case "fainted":
                s.Shipped.Add(new ItemStack("radish", 4));
                scene._summary.Prepare(s, now: true);
                scene._summary.Show(DayCycle.EndDay(s, passedOut: true, fainted: true), "Game saved.");
                scene._mode = Mode.Summary;
                scene._fade = 1;
                break;
            case "summary":
                s.Inventory.Add("radish", 10);
                s.Shipped.Add(new ItemStack("radish", 12));
                s.Shipped.Add(new ItemStack("wild_leek", 3));
                s.Shipped.Add(new ItemStack("wood", 20));
                var report = DayCycle.EndDay(s, passedOut: false);
                scene._summary.Prepare(s, now: true);
                scene._summary.Show(report, "Game saved.");
                scene._mode = Mode.Summary;
                scene._fade = 1;
                break;
        }
        return scene;
    }

    /// <summary>Fills the starter field with crops at every stage, for screenshots.</summary>
    static void PlantDemo(GameState s)
    {
        var w = s.Outdoors;
        var crops = CropDb.All.Where(c => c.GrowsIn(s.Clock.Season)).ToList();
        var f = w.Farm;
        int rows = Math.Min(crops.Count, 6); // a row of each crop in season, then a bare one
        for (int y = f.Y + 1; y <= f.Y + rows + 1; y++)
            for (int x = f.X + 2; x <= f.X + 15; x++)
            {
                if (w.BuildingAt(x, y) != null || w.GroundAt(x, y) is not (Ground.Grass or Ground.Path or Ground.Tilled)) continue;
                w.ObjectAt(x, y) = default;
                w.SetGround(x, y, Ground.Tilled);
                int i = w.Idx(x, y);
                w.Watered[i] = (x + y) % 3 != 0;
                if (y == f.Y + rows + 1) continue;
                var def = crops[(y - f.Y - 1) % crops.Count];
                int stage = Math.Min(def.Stages, (x - f.X - 2) / 2);
                w.Crops[i] = new Crop(def.Id) { Stage = stage };
            }
    }

    /// <summary>A farm a few seasons in: a coop and a barn with animals, fences and lamps.</summary>
    static void DevFarm(GameState s)
    {
        var w = s.Outdoors;
        var f = w.Farm;
        var coop = new Building(BuildingKind.Coop, f.X + 17, f.Y + 1, 3, 2);
        var barn = new Building(BuildingKind.Barn, f.X + 17, f.Y + 5, 4, 3);
        foreach (var b in new[] { coop, barn })
        {
            for (int y = b.Y; y < b.Y + b.H + 1; y++)
                for (int x = b.X; x < b.X + b.W; x++)
                    if (w.InBounds(x, y)) w.ObjectAt(x, y) = default;
            w.AddBuilding(b);
        }
        string[] names = { "Clover", "Pip", "Bramble", "Moss", "Juniper", "Hazel" };
        int id = 1;
        foreach (var (kind, home) in new[] { (AnimalKind.Chicken, coop), (AnimalKind.Chicken, coop), (AnimalKind.Sheep, barn), (AnimalKind.Cow, barn), (AnimalKind.Sheep, barn) })
            s.Animals.Add(new Animal { Id = id, Kind = kind, Name = names[id - 1], Home = home.Id, Days = id == 2 ? 0 : 5 });
        for (int x = f.X + 15; x < f.X + 23; x++)
            if (w.IsClear(x, f.Y + 9)) w.ObjectAt(x, f.Y + 9) = WorldObject.Placed(x == f.X + 19 ? "gate" : "fence");
        if (w.IsClear(f.X + 14, f.Y + 4)) w.ObjectAt(f.X + 14, f.Y + 4) = WorldObject.Placed("lamp_post");
        if (w.IsClear(f.X + 1, f.Y + 6)) w.ObjectAt(f.X + 1, f.Y + 6) = WorldObject.Placed("campfire");
        if (w.IsClear(f.X + 6, f.Y + 7)) w.ObjectAt(f.X + 6, f.Y + 7) = WorldObject.Placed("torch");
    }

    void PlaceGoat()
    {
        var w = _s.Outdoors;
        var a = _goat.Area;
        int cx = a.X + a.W / 2, cy = a.Y + a.H / 2;
        for (int r = 0; r < 12; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < a.X || y < a.Y || x >= a.X + a.W || y >= a.Y + a.H || w.IsSolid(x, y)) continue;
                    _goat.PlaceAt(x, y);
                    return;
                }
        _goat.PlaceAt(cx, cy);
    }

    // ───────────────────────── Update ─────────────────────────

    public void Update(float dt)
    {
        Prof.Start();
        if (Prof.On) Prof.Note = _mode + (_s.World.IsDungeon ? " (ruin)" : _s.World.IsInterior ? " (indoors)" : "");
        if (_mode == Mode.Playing) Bounce.Clock += dt;
        if (_mode != Mode.Door && _player.Doorway != null) _player.Doorway = null; // a door cut short (a new day, a faint)
        _enterFade = Math.Max(0, _enterFade - dt * 2);
        UpdateVeil(dt);
        if (_devDead is { } far && --_devDeadIn <= 0)
        {
            StartFaint();
            _dead!.Skip(far.Length > 0 ? far[0] : 0, far.Length > 1 ? far[1] : -1);
            _devDead = null;
        }
        // The morning's fade always finishes, even if the farmer walks out of the door or opens the
        // backpack before it has (left behind, it kept the whole screen dim for the rest of the session).
        if (_fade > 0 && _mode is not (Mode.FadeOut or Mode.Summary or Mode.FadeIn)) _fade = Math.Max(0, _fade - dt / 1.2f);
        UpdateBot(dt);
        Prof.Mark("bot");
        UpdateNet(dt);
        UpdateMarkers(dt);
        Prof.Mark("net");
        if (_devAhead > 0)
        {
            // For a look at something later on: all that's before it at once.
            int frames = (int)(_devAhead * 60);
            _devAhead = 0;
            for (int i = 0; i < frames; i++) Update(1 / 60f);
            _timeLost = 0;
        }
        // A boss's fall slows the world down; the screen, the music and the camera go on as ever.
        float real = dt;
        dt = UpdateFall(dt);
        float hour = _s.Clock.SmoothHour, sky = _s.Clock.SolarHour; // the clock, and the light
        bool worldRuns = _mode is not (Mode.Pause or Mode.Controls or Mode.Settings or Mode.Summary or Mode.Achievements or Mode.Skills)
            && !(_mode is Mode.Friends or Mode.Songs && !Together);

        if (worldRuns)
        {
            _view.Renderer.Feet = _player.Pos;
            _view.Renderer.House = OwnHouse;
            _view.Renderer.Trying = _mode == Mode.Fitting ? _fitter.Trying : null;
            _view.Renderer.TryingBed = _mode == Mode.Fitting ? _fitter.TryingBed : null;
            _view.Renderer.FeetVel = _player.Velocity;
            _view.Renderer.FeetZ = _player.Z;
            _view.Renderer.Jelly = _g.Settings.BushJelly / (float)Settings.MaxLevel;
            _view.Backdrop.Look = SkyLook.From(_g.Settings);
            GatherWalkers(_view.Renderer.Walkers, dt);
            Prof.Mark("walkers");
            if (_devBalloon is { } air) { _view.Backdrop.Balloons.Show(BaseCam, air); _devBalloon = null; }
            _view.Update(dt, _s, BaseCam, _player.Pos - new Vector2(0, 12));
            if (_view.Renderer.Rustle > 0) Sfx("bushrustle", 0.25f + 0.3f * _view.Renderer.Rustle * _view.Renderer.Jelly);
            Prof.Mark("view");
            UpdateLife(dt, hour);
            UpdateOnGlass(dt);
            Prof.Mark("life");
            UpdateAmbientFx(dt, sky);
            Prof.Mark("ambient");
        }
        UpdateCloseUp(dt);
        if (_mode != Mode.Backpack) _backpack.Settle(dt);
        if (_mode != Mode.Pause) _sign.Settle(dt);
        if (_signSeason != _s.Clock.Season) PaintSign();
        PaintBoards(dt);
        if (_devBack > 0 && (_devBack -= dt) <= 0) OpenPause(6);
        // The HUD eases away when a big panel opens and eases back once it has gone, instead of snapping.
        bool hudWanted = !HudHidden && !_backpack.Closing && !_sign.Closing && !NoticeBoard.Any;
        _hudShow = Math.Clamp(_hudShow + (hudWanted ? real / 0.3f : -real / 0.14f), 0, 1);
        _hud.Pointer = In.MouseInView && !(Pads.InUse && Pad == null) && _mode is not (Mode.Backpack or Mode.Summary) ? In.Mouse.ToVector2() : null;
        _hud.Update(real, _s);
        UpdateGrowth(dt);
        WorksTick(dt);
        bool notNow = _fall != null || AwakeBoss() != null || _mode is not (Mode.Playing or Mode.Chat);
        _levelUp.Update(real, wait: notNow || _shopNews.Hanging && !_levelUp.Hanging);
        _shopNews.Update(real, wait: notNow || _levelUp.Busy && !_shopNews.Hanging);
        if (_g.Settings.Minimap) _minimap.Update(dt, _s, _player.Pos);
        UpdateTorch(dt);
        UpdateKilns(dt);
        UpdateDrops(dt);
        UpdateAchievements(real);
        UpdateHeartToast(real);
        UpdateCourtToast(real);
        UpdateQuests(dt);
        UpdateHunts(dt, real);
        UpdateAudio(real, sky);
        Prof.Mark("hud+audio");
        _player.HurtFlash = Math.Max(0, _player.HurtFlash - dt);

        if (_mode != Mode.Playing) _useLocked = true;

        switch (_mode)
        {
            case Mode.Playing:
                if (!Settings.Current.HitPause) _hitStop = 0;
                if (_hitStop > 0)
                {
                    // A blow just landed: everything holds still for a beat.
                    _hitStop -= dt;
                    break;
                }
                UpdatePlaying(dt);
                Prof.Mark("playing");
                break;
            case Mode.Dialogue:
                Idle(dt);
                if (!_dialogue.Update(dt, In, n => Sfx(n, 0.6f))) _mode = Mode.Playing;
                break;
            case Mode.Shop:
                Idle(dt);
                if (!_shop.Update(dt, In, _s, _ev, Sfx, pitch => _g.Audio.PlayAt($"babble{_rng.Next(5)}", 0.3f, pitch)))
                {
                    BackFromShop(_shopTraded || _ev.Count > 0);
                    _shopTraded = false;
                }
                else if (_ev.Count > 0) _shopTraded = true;
                HandleEvents();
                break;
            case Mode.Villager:
            case Mode.Cutscene:
                UpdateTalk(dt);
                break;
            case Mode.Gift:
                UpdateGift(dt);
                break;
            case Mode.Heart:
                UpdateChapter(dt);
                break;
            case Mode.Wheel:
                UpdateWheel(dt);
                break;
            case Mode.Waystones:
                UpdateWaystoneMenu(dt);
                break;
            case Mode.Works:
                UpdateWorks(dt);
                break;
            case Mode.Furnace:
                UpdateFurnace(dt);
                break;
            case Mode.Letter:
                UpdateLetter(dt);
                break;
            case Mode.Photo:
                UpdatePhoto(dt);
                break;
            case Mode.Teleport:
                UpdateTeleport(dt);
                break;
            case Mode.Land:
                Idle(dt);
                UpdateLand(dt);
                break;
            case Mode.Backpack:
                Idle(dt);
                if (_devGuide > 0 && _backpack.GuideAt.High > 0)
                {
                    _backpack.DevGuideDown(_devGuide);
                    _devGuide = 0;
                }
                if (!_backpack.Update(dt, _s, _ev))
                {
                    _s.TidySatchels();
                    if (_backpack.WantsFitting) OpenFitter(HomeFitter.Page.Rooms);
                    else if (_backpack.ChosenBlueprint is { } bp) StartBuilding(bp);
                    else _mode = Mode.Playing;
                }
                _player.Look = _s.Look;
                HandleEvents();
                if (_backpack.WantsLetter is { } again)
                {
                    _backpack.WantsLetter = null;
                    if (_mode == Mode.Backpack) OpenLetter(again.From, again.Id, sealedYet: false);
                }
                if (_mode == Mode.Backpack && _backpack.WantsPhoto is { } wanted) OpenPhoto(wanted);
                break;
            case Mode.Building:
                Idle(dt);
                UpdateBuilding(dt);
                HandleEvents();
                break;
            case Mode.Fitting:
                Idle(dt);
                UpdateFitting(dt);
                break;
            case Mode.Pause:
                UpdatePause(dt);
                break;
            case Mode.Controls:
                if (In.Cancel || In.Confirm || In.InteractPressed || In.LeftPressed || In.RightPressed) OpenPause(7);
                break;
            case Mode.Achievements:
                if (!_achPanel.Update(dt, In, Sfx)) OpenPause(4);
                break;
            case Mode.Skills:
                if (_onPowers)
                {
                    var did = _powersPage.Update(dt, In, _s, Sfx);
                    if (did == PowersPage.Did.Tree) OpenTree(_treeFromPause);
                    else if (did == PowersPage.Did.Close && _treeFromPause) OpenPause(5);
                    else if (did == PowersPage.Did.Close) _mode = Mode.Playing;
                    break;
                }
                if (In.Pressed(Keys.P))
                {
                    OpenPowers(_treeFromPause);
                    break;
                }
                if (!_tree.Update(dt, In, _s, Sfx))
                {
                    if (_treeFromPause) OpenPause(5);
                    else _mode = Mode.Playing;
                }
                break;
            case Mode.Settings:
                if (!_settings.Update(dt)) OpenPause(6);
                break;
            case Mode.Cheats:
                UpdateCheats(dt);
                break;
            case Mode.SleepWait:
                UpdateSleepWait(dt);
                break;
            case Mode.Chat:
                UpdateChat(dt);
                break;
            case Mode.Invite:
                UpdateInvite(dt);
                break;
            case Mode.Friends:
                UpdateFriends(dt);
                break;
            case Mode.Calendar:
                Idle(dt);
                if (!_calendar.Update(dt, (name, volume) => Sfx(name, volume))) _mode = Mode.Playing;
                break;
            case Mode.Stables:
                Idle(dt);
                if (!StableWin.Update(dt, In, (name, volume) => Sfx(name, volume))) _mode = Mode.Playing;
                break;
            case Mode.Songs:
                Idle(dt);
                if (!SongsWin.Update(dt)) _mode = Mode.Playing;
                break;
            case Mode.SleepConfirm:
                Idle(dt);
                int c = _choice.Update(In, Sfx);
                if (c == 0) StartSleep(passedOut: false);
                else if (c == 2) OpenFitter(HomeFitter.Page.Beds);
                else if (c != -1) _mode = Mode.Playing;
                break;
            case Mode.LoftConfirm:
                Idle(dt);
                UpdateLoft();
                break;
            case Mode.Door:
                UpdateDoor(dt);
                break;
            case Mode.Dead:
                UpdateDead(dt);
                break;
            case Mode.BossIntro:
                UpdateBossIntro(dt);
                break;
            case Mode.BossFall:
                Idle(dt);
                break;
            case Mode.FadeOut:
                Idle(dt);
                _fade = Math.Min(1, _fade + dt / (_passedOut ? 1.8f : 1.2f));
                if (_fade >= 1) EndDay();
                break;
            case Mode.Summary:
                if (!_summary.Update(dt, In, _g.Audio.Loop)) StartMorning();
                break;
            case Mode.FadeIn:
                _fade = Math.Max(0, _fade - dt / 1.2f);
                if (_fade < 0.5f) UpdatePlaying(dt);
                else Idle(dt);
                if (_fade <= 0 && _mode == Mode.FadeIn) _mode = Mode.Playing;
                break;
        }
        Prof.Mark("mode");

        var target = CamTarget();
        _cam = Vector2.Lerp(_cam, target, 1 - MathF.Exp(-real * Settings.Current.Camera switch { 0 => 16f, 2 => 3.5f, _ => 7f }));
        if (Vector2.DistanceSquared(_cam, target) < 0.01f) _cam = target;
        UpdatePadFeel(real);
        _shake = Math.Max(0, _shake - real);
    }

    /// <summary>The farmer stands still (finishing a jump or a swing) while a menu is open.</summary>
    void Idle(float dt) => _player.Update(dt, Vector2.Zero, false, _s.World, _ => { });

    /// <summary>The keys that open something. Returns whether one did.</summary>
    bool PageKeys()
    {
        if (_fishing.Active && (In.PausePressed || In.BackpackPressed))
        {
            StopFishing();
            return true;
        }
        if (In.PausePressed)
        {
            OpenPause();
            return true;
        }
        if (In.BackpackPressed && !_player.Busy)
        {
            OpenBackpack(Backpack.Tab.Bag, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            return true;
        }
        if (In.Pressed(Keys.L) && !_player.Busy)
        {
            OpenBackpack(Backpack.Tab.Quests, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            return true;
        }
        if (In.Pressed(Keys.U) && !_player.Busy)
        {
            OpenBackpack(Backpack.Tab.Guide, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            return true;
        }
        // The calendar hangs behind the clock in the corner: X, or a click on it.
        if ((In.Pressed(Keys.X) || In.LeftPressed && In.MouseInView && Hud.ClockArea.Contains(In.Mouse)) && !_player.Busy)
        {
            OpenCalendar();
            return true;
        }
        if (In.WhistlePressed) WhistleOrMount();
        if (In.Pressed(Keys.H)) ToggleTips();
        if (UpdatePadKeys()) return true;
        if (In.Pressed(Keys.K) && !_player.Busy)
        {
            OpenTree(fromPause: false);
            return true;
        }
        if (In.Pressed(Keys.P) && !_player.Busy)
        {
            OpenPowers(fromPause: false);
            return true;
        }
        if (CheatKey)
        {
            OpenCheats();
            return true;
        }
        if ((_net != null && (In.Pressed(Keys.Enter) || In.Pressed(Keys.T))) || (_g.Settings.SignedIn && In.Pressed(Keys.Enter)))
        {
            OpenChat();
            return true;
        }
        if (In.Pressed(Keys.O) && !_player.Busy)
        {
            OpenFriends(fromPause: false);
            return true;
        }
        if (In.Pressed(Keys.J) && !_player.Busy)
        {
            StopFishing();
            SongsWin.Open();
            _mode = Mode.Songs;
            return true;
        }
        return false;
    }

    void UpdatePlaying(float dt)
    {
        if (!PlayKeys() && PageKeys()) return;
        _s.Facing = _player.Dir;
        _player.SpeedBoost = (_s.Has("fleet_foot") ? 1.15f : 1) * (1 + _s.Capped(Boost.MoveSpeed, 0.25f)) * (VillageWorks.OnStone(_s, _player.Tile.X, _player.Tile.Y) ? 1.1f : 1);
        _player.RollRestScale = Math.Max(0.15f, 1 - _s.Capped(Boost.RollRest, 0.6f));
        _player.SwimSpeed = 0.62f + _s.Capped(Boost.SwimSpeed, 0.6f);
        _player.JumpBoost = 1 + _s.Capped(Boost.JumpPower, 0.4f);
        // The witch's magic clothes.
        _player.WaterWalk = _s.Gear(Boost.WaterWalk) > 0;
        _player.Glide = _s.Gear(Boost.Glide) > 0;
        UpdateCreative();

        if (!AdvanceClock(dt)) return;
        // The endless valley: more of it grows ahead whenever the farmer nears an end.
        if (!_s.World.IsInterior) GrowValleyAt(_player.Tile.X);
        UpdatePlaceName(dt);
        UpdateActions(dt);
        HandleEvents();
        // Standing about for a while, the farmer sits down to rest: on the grass outdoors, on the floor at home.
        if (_player.IdleTime > 25 && !_fishing.Active && _bot == null && !InDoorway && !_player.Riding && !_player.OnHorse) _player.SitDown();
    }

    void ToggleTips()
    {
        _hud.ShowTips = !_hud.ShowTips;
        _tipsTouched = true;
    }

    /// <summary>Runs the clock and the late-night warnings. Returns false when the farmer passes out.</summary>
    bool AdvanceClock(float dt)
    {
        if (!_s.Cheats.StopClock) _s.Clock.Advance(dt);
        _clockRan = true;
        int m = _s.Clock.Minutes;
        if (m >= 24 * 60 && !_warnedLate)
        {
            _warnedLate = true;
            _hud.Notice("It's midnight. Bed is waiting whenever you're ready (staying up all night won't mend your hearts).", 4);
        }
        if (m >= 29 * 60 && !_warnedVeryLate)
        {
            _warnedVeryLate = true;
            _hud.Notice("The sky is paling. Dawn is coming.", 4);
        }
        if (_s.Clock.NightOver)
        {
            if (IsGuest) return true;   // the host's dawn message turns the day
            StartDawn();
            return false;
        }
        // Away from the game for a couple of minutes at night: the farmer nods off and sleeps till morning.
        if (In.Idle >= DozeAfter && _s.Clock.IsNight && _bot == null && !Together && !_g.Dev.IsShot && _g.Dev.Perf == 0)
        {
            _dozed = true;
            StartSleep(passedOut: false);
            return false;
        }
        return true;
    }

    // ───────────────────────── Doors ─────────────────────────

    void EnterBuilding(Building b)
    {
        if (!_s.CanGoInto(b) || !DoorOpens(b)) return;
        GetOffTheHorse(stay: true);
        var hostess = HomeBehind(b);
        AskForRoom(b);
        DoorTransition(() =>
        {
            _view.Renderer.SwingDoor(b.Id, false, instantly: true);
            if (hostess != null) _s.Visit(b, hostess);
            else _s.Enter(b);
            var e = WorldGen.RoomEntry(_s.World);
            _player.PlaceAt(e.X, e.Y, 1);
            SnapCamera();
            if (OwnHouse is { Home: null } && _s.Counter(FittingTip) == 0)
            {
                _s.Bump(FittingTip);
                _hud.Notice("It's yours to do up. Press E at the back wall for wallpaper, floors and windows, and to build more rooms on.", 7f);
            }
            if (Dungeons.IsDungeon(b.Kind) && _s.Counter(DungeonVisits) == 0)
                _hud.Notice(b.Kind == BuildingKind.Castle
                    ? "An old castle. Monsters keep its halls, and its great chest lies in the furthest room. Bring a sword!"
                    : "A crypt. Monsters lie waiting in the dark, and the great chest is at the very bottom. Bring a sword!", 6f);
            if (Dungeons.IsDungeon(b.Kind))
            {
                _s.Bump(DungeonVisits);
                _s.Signal(b.Kind == BuildingKind.Castle ? "in:castle" : "in:crypt", 1, b.Id.ToString());
            }
        }, b.Kind switch
        {
            BuildingKind.Cabin => "Your cabin",
            BuildingKind.Castle or BuildingKind.Crypt => Dungeons.Name(b),
            BuildingKind.Greenhouse => "Your greenhouse",
            BuildingKind.Workshop => "Your workshop",
            BuildingKind.Treehouse => "Your treehouse",
            BuildingKind.VillagerHouse when hostess != null => $"At {hostess.Name}'s",
            BuildingKind.VillagerHouse when _s.ShopKeeperOf(b) is { } keeper => ShopSign(keeper),
            _ => "Your house",
        }, b, goingIn: true);
    }

    const string DungeonVisits = "dungeon_visits", FittingTip = "fitting_tip";

    void ExitBuilding()
    {
        var b = _s.Inside;
        DoorTransition(() =>
        {
            _s.GoOutside();
            if (b != null) _player.PlaceAt(b.DoorFront.X, b.DoorFront.Y, 0);
            else _player.PlaceAt(_s.Outdoors.Layout.CabinDoorFront.X, _s.Outdoors.Layout.CabinDoorFront.Y, 0);
            SnapCamera();
            _view.Ambient.Reset(_cam);
        }, PlaceAt(b?.DoorFront.X ?? _s.Outdoors.Layout.CabinDoorX, b?.DoorFront.Y ?? _s.Outdoors.Layout.CabinDoorY), b, goingIn: false);
    }

    /// <summary>Walking into a door goes through it, without pressing anything.</summary>
    void CheckDoors(Vector2 move)
    {
        if (_player.Busy || _player.InAir) return;
        var w = _s.World;
        var pt = _player.Tile;
        if (w.IsInterior)
        {
            var entry = WorldGen.RoomEntry(w);
            if (pt.X == entry.X && pt.Y == entry.Y && move.Y > 0.6f && _player.Pos.Y > pt.Y * 16 + 11) ExitBuilding();
            return;
        }
        if (move.Y < -0.6f && w.BuildingAt(pt.X, pt.Y - 1) is { } b && b.Door == (pt.X, pt.Y - 1) && _s.CanGoInto(b)
            && _player.Pos.Y < pt.Y * 16 + 6)
            EnterBuilding(b);
    }

    // ───────────────────────── Menus and the end of the day ─────────────────────────

    void OpenShop(MerchantActor? merchant)
    {
        _shop.Open(_s, FaceOf(merchant != null && _s.Merchant is { } visit ? Portraits.Merchant(visit) : Portraits.Bruno), merchant);
        _mode = Mode.Shop;
        Sfx(merchant != null ? "horse" : "door", 0.5f);
    }

    void OpenBackpack(Backpack.Tab tab, ISet<Station> near, ItemStack?[]? chest = null)
    {
        StopFishing();
        _backpack.Open(tab, near, canBuild: true, chest);
        _mode = Mode.Backpack;
    }

    Season? _signSeason;

    /// <summary>Has the pause menu's signpost painted for this season before anybody asks for it.</summary>
    void PaintSign()
    {
        _signSeason = _s.Clock.Season;
        SignMenu.GetReady((int)_s.Clock.Season, PauseTitle, PauseEntries().Select(e => e.Name).ToArray());
        NoticeBoard.Season = (int)_s.Clock.Season;
        _boardsToPaint = 0;
        _boardWait = 1.5f;
    }

    int _boardsToPaint;
    float _boardWait, _devBack;

    /// <summary>The boards of the pages, dressed for the season: painted one after another, so nothing else has to wait for them.</summary>
    void PaintBoards(float dt)
    {
        if (_boardsToPaint >= PageBoards.Length || (_boardWait -= dt) > 0) return;
        PageBoards[_boardsToPaint++]();
        _boardWait = 0.4f;
    }

    static readonly Action[] PageBoards =
    {
        SettingsMenu.GetReady, SkillTree.GetReady, PowersPage.GetReady, AchievementsPanel.GetReady, ControlsPanel.GetReady, FriendsPanel.GetReady, DeathScreen.GetReady,
        () => NoticeBoard.GetReady("Play together", InviteBox),
    };

    string PauseTitle => Together ? "Menu" : "Paused";

    /// <summary>The boards of the signpost that is the pause menu, in the order UpdatePause knows them by.</summary>
    SignMenu.Entry[] PauseEntries()
    {
        int unread = _g.Friends.UnreadAll + _g.Friends.Incoming.Count, got = Achievements.All.Count(a => _s.Achieved.ContainsKey(a.Id));
        return new SignMenu.Entry[]
        {
            new("Resume", Together ? "Back to the farm. The world goes on while you're here." : "Back to the farm.", 0),
            IsGuest ? new("Farmers here", "Who is on this farm with you.", 1, _farmers.Count + 1)
                : _net != null ? new("Farmers here", "Who is here, and the code to let more friends in.", 1, ReadyFarmers.Count() + 1)
                : new("Invite friends", "Open your world to your friends and play together.", 1),
            new("Friends", unread > 0 ? $"{unread} new from your friends." : "Your friends, and what they've written to you.", 2, unread),
            IsGuest ? new("Save my farmer", $"Your farmer is kept in {_hostName}'s world.", 3)
                : new("Save game", CanSave ? "Your world saves each night, and whenever you save here." : "This is a test run: nothing is saved.", 3),
            new("Achievements", $"{got} of {Achievements.All.Count} so far.", 4),
            new("Level-up tree", _s.SkillPoints switch { 0 => "What you've learned, and what comes next.", 1 => "You have a point to spend.", _ => $"You have {_s.SkillPoints} points to spend." }, 5, _s.SkillPoints),
            new("Settings", "Sound, picture, light and weather, game, controller, online, updates.", 6),
            new("Controls", Pads.InUse ? "What every button does." : "Every key, and the controller.", 7),
            IsGuest ? new("To the title", "Leaves this farm. Your farmer is kept here for you.", 8) : new("To the title", CanSave ? "Saves your world first." : "Leaves this test run.", 8),
            IsGuest ? new("Quit the game", "Leaves this farm. Your farmer is kept here for you.", 9) : new("Quit the game", CanSave ? "Saves your world first. Sleep well!" : "Leaves this test run.", 9),
        };
    }

    void OpenPause(int selected = 0)
    {
        _sign.Open(PauseTitle, selected, there: selected > 0, (int)_s.Clock.Season, PauseEntries());
        _mode = Mode.Pause;
        _pauseNote = null;
        // (From here it's one step to the title: its view is painted meanwhile, if it has changed.)
        if (!_g.IsDevRun) TitleStage.GetReady(_g, IsGuest ? null : _player.Look, IsGuest ? null : _s.Clock.Season);
        if (selected == 0) Sfx("signdown", 0.7f);
    }

    void UpdatePause(float dt)
    {
        int was = _sign.Selected, c = _sign.Update(dt, In, (name, volume) => Sfx(name, volume));
        if (_sign.Selected != was) _pauseNote = null;
        if (c == -1) return;
        if (c == -2 || c == 0)
        {
            _sign.Leave();
            Sfx("signup", 0.6f);
            _mode = Mode.Playing;
            return;
        }
        if (c is 8 or 9) _sign.Shut();
        else if (c != 3) _sign.Sink();
        switch (c)
        {
            case 1:
                OpenInvite(fromPause: true);
                break;
            case 2:
                OpenFriends(fromPause: true);
                break;
            case 3:
                _pauseNote = SaveNow() ?? "Game saved.";
                _mode = Mode.Pause;
                Sfx(_pauseNote is "Game saved." || IsGuest ? "coin" : "fail", 0.6f);
                break;
            case 4:
                OpenAchievements();
                break;
            case 5:
                OpenTree(fromPause: true);
                break;
            case 6:
                _settings.Open();
                _mode = Mode.Settings;
                break;
            case 7:
                _mode = Mode.Controls;
                break;
            case 8:
                SaveNow();
                StopNet(null);
                _g.SwitchTo(new TitleScene(_g));
                break;
            case 9:
                SaveNow();
                StopNet(null);
                _g.Exit();
                break;
        }
    }

    /// <summary>Opens the level-up tree, from the K key or the pause menu.</summary>
    void OpenTree(bool fromPause)
    {
        StopFishing();
        _tree.Open(_s);
        _onPowers = false;
        _treeFromPause = fromPause;
        _mode = Mode.Skills;
    }

    /// <summary>Saves the world where the farmer stands. Returns why it couldn't, or null when it worked.</summary>
    string? SaveNow()
    {
        if (IsGuest)
        {
            SendProfile();
            return $"Your farmer is kept in {_hostName}'s world.";
        }
        if (!CanSave) return "This is a test run, so nothing is saved.";
        try
        {
            Worlds.Save(_s, _worldId!, new SavedSpot(_s.Inside?.Id ?? 0, _player.StandPos.X, _player.StandPos.Y));
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Couldn't save: " + ex.Message;
        }
    }

    CalendarPage? _calendarMade;
    CalendarPage _calendar => _calendarMade ??= new CalendarPage(_g);

    void OpenCalendar()
    {
        StopFishing();
        _calendar.Open(_s);
        _mode = Mode.Calendar;
        Sfx("open", 0.45f);
    }

    void AskSleep()
    {
        string title = _s.Clock.Minutes < 18 * 60 ? "Go to bed early?" : "Go to bed for the night?";
        // In a house of one's own there are other beds to be had.
        if (OwnHouse != null) _choice.Open(title, 0, "Sleep", "Not yet", "Choose another bed");
        else _choice.Open(title, 0, "Sleep", "Not yet");
        _choice.Show(new Point(AskArt.BedW, AskArt.BedH), (sb, r, sel, time) => AskArt.Bedroom(sb, r, _s, time, yes: sel == 0));
        _mode = Mode.SleepConfirm;
    }

    /// <summary>The faint screen showing, from the last heart running out until the heart is mended.</summary>
    DeathScreen? _dead;

    /// <summary>For looks at the death screen: how far into it, and how far into the mending. It begins once there's a picture to keep.</summary>
    float[]? _devDead;
    int _devDeadIn = 20;

    void StartFaint()
    {
        _impact = -1;
        StopFishing();
        _player.GetOffBroom();
        _dead = new DeathScreen();
        _mode = Mode.Dead;
    }

    void LeaveDeath()
    {
        _dead?.Dispose();
        _dead = null;
    }

    void UpdateDead(float dt)
    {
        _dead!.Update(dt, In, HighmeadowGame.ViewW, HighmeadowGame.ViewH, (n, v) =>
        {
            Sfx(n, v);
            if (n is "deathsting" or "rip") Pads.Rumble(0.9f, 0.6f, 0.5f);
            else if (n == "stitch") Pads.Rumble(0, 0.35f, 0.08f);
            else if (n == "heartmend") Pads.Rumble(0.5f, 0.3f, 0.4f);
        });
        if (!_dead.Done) return;
        if (Together)
        {
            ComeRoundAtHome();
            return;
        }
        // Mended: the picture is already dark, so straight on to the night's end.
        LeaveDeath();
        _passedOut = true;
        _summary.Prepare(_s);
        _mode = Mode.FadeOut;
        _fade = 1;
    }

    public void DrawHiRes(SpriteBatch sb, Rectangle view) => DrawChatHiRes(sb, view);

    /// <summary>The morning page's picture, under the view.</summary>
    public void DrawUnder(SpriteBatch sb, Rectangle view)
    {
        if (_mode == Mode.Summary) _summary.DrawUnder(sb, view);
        if (InChapterPicture) DrawChapterUnder(sb, view);
        if (InPhoto) _photoPic.Draw(sb, view, 1);
    }

    /// <summary>The bed the farmer last asked to sleep in, to climb into when they say yes.</summary>
    Point? _bedTile;

    void StartSleep(bool passedOut)
    {
        _passedOut = passedOut;
        _player.GetOffBroom();
        if (!passedOut && !_dozed && _bedTile is { } bed) _player.LieDown(bed.X, bed.Y, _s.World.ObjectAt(bed.X, bed.Y).Item);
        _bedTile = null;
        if (!passedOut && Together)
        {
            StopFishing();
            Sfx("sleep");
            WaitInBed();
            return;
        }
        _mode = Mode.FadeOut;
        _fade = 0;
        _impact = -1;
        StopFishing();
        Sfx(passedOut ? "fail" : "door", 0.6f);
        if (!passedOut) Sfx("sleep");
        _summary.Prepare(_s);
    }

    /// <summary>For the walkthrough: to bed from wherever the farmer stands, the day it is, and whether the morning page is up.</summary>
    public void TestSleep() => StartSleep(passedOut: false);
    public int Today => _s.Clock.TotalDays;
    public bool OnMorningPage => _mode == Mode.Summary;

    /// <summary>6 am, and the farmer never went to bed: a short fade, the day's summary, and on from where they stand.</summary>
    void StartDawn()
    {
        _stayedUp = true;
        _passedOut = false;
        _summary.Prepare(_s);
        _mode = Mode.FadeOut;
        _fade = 0;
        _impact = -1;
        StopFishing();
    }

    void EndDay()
    {
        var report = DayCycle.EndDay(_s, _passedOut, _fainted, _stayedUp, IsGuest ? _hostDawn : null);
        _hostDawn = null;
        ShareDawn();
        _fainted = false;
        _warnedHurt = false;
        if (_stayedUp)
        {
            // Morning comes where the farmer stands: the night's monsters are gone, nothing else moves.
            if (!_s.World.IsDungeon) _monsters.Clear();
            _outdoorMonsters = null;
            _popups.Clear();
            _hitStop = 0;
            ClearMagic();
            ClearHostile();
        }
        else WakeUp();
        _stayedUp = false;
        string? note = null;
        if (CanSave) note = SaveNow() ?? "Game saved.";
        if (IsGuest)
        {
            SendProfile();
            note = $"Your farmer is kept in {_hostName}'s world.";
        }
        _summary.Show(report, note);
        _mode = Mode.Summary;
    }

    /// <summary>
    /// The farmer wakes beside the bed they slept in. After passing out somewhere, they wake in the cabin:
    /// a neighbour must have carried them home.
    /// </summary>
    void WakeUp()
    {
        _monsters.Clear();
        _outdoorMonsters = null;
        _popups.Clear();
        ClearHostile();
        _hitStop = 0;
        var home = !_passedOut && !_dozed && _s.Inside != null ? _s.Inside : _s.Outdoors.FindBuilding(BuildingKind.Cabin);
        if (home == null)
        {
            _s.GoOutside();
            _player.PlaceAt(_s.Outdoors.Layout.CabinDoorFront.X, _s.Outdoors.Layout.CabinDoorFront.Y, 0);
            return;
        }
        _s.Enter(home);
        var room = _s.World;
        var spot = WorldGen.RoomEntry(room);
        for (int y = 0; y < room.Height; y++)
            for (int x = 0; x < room.Width; x++)
            {
                if (room.ObjectAt(x, y) is not { Type: ObjType.Placed } o || !Beds.Is(o.Item)) continue;
                foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (1, 1) })
                    if (room.CanStand(x + dx, y + dy, 0) && room.IsClear(x + dx, y + dy))
                    {
                        spot = (x + dx, y + dy);
                        goto found;
                    }
            }
        found:
        _player.PlaceAt(spot.X, spot.Y, 0);
    }

    void StartMorning()
    {
        _puddles.Morning();
        PlaceGoat();
        SyncAnimals(force: true);
        SnapCamera();
        _view.Ambient.Reset(_cam);
        _warnedLate = _warnedVeryLate = false;
        if (!_tipsTouched) _hud.ShowTips = false; // the keys are learned by now
        _mode = Mode.FadeIn;
        _fade = 1;
        Sfx("morning", 0.8f);
        MorningNotice();
        FetchPost();
        if (_dozed) _hud.Notice("You nodded off out there. A neighbour found you dozing and walked you home to bed.", 5f);
        _dozed = false;
        SatchelNotice();
    }

    /// <summary>After a faint that cost the farmer their things: where to find them.</summary>
    void SatchelNotice()
    {
        if (_satchels <= 0) return;
        _hud.Notice(_satchels == 1
            ? "Your things are in a satchel where you fainted. Go back and open it to take them home. (It shows pink on the minimap.)"
            : "Your things are in satchels where you fainted. Go back and open them to take them home. (They show pink on the minimap.)", 7f);
        _satchels = 0;
    }

    void MorningNotice()
    {
        string? text = _s.Weather switch
        {
            Weather.Rain => "It's raining. The crops are watered today.",
            Weather.Snow => "Snow fell overnight. The peaks are glowing.",
            _ => null,
        };
        if (_s.Merchant != null) text = $"{_s.Merchant.Name}'s wagon is coming down the valley road today.";
        if (_s.Clock.Day == 1) text = $"The first day of {_s.Clock.Season}! Bruno has new seeds.";
        if (text != null) _hud.Notice(text, 4);
    }

    // ───────────────────────── Camera ─────────────────────────

    /// <summary>
    /// How many times bigger a room is drawn, so a small cabin fills a big screen instead of
    /// floating in the dark. The valley outside is always 1.
    /// </summary>
    int RoomZoom
    {
        get
        {
            var w = _s.World;
            if (!w.IsInterior) return 1;
            // (A house of one's own is as big on the screen as its first room makes it, however many it has.)
            int across = OwnHouse is { } own ? HomePlans.MainW(own.Kind) : w.Width;
            int zx = HighmeadowGame.ViewW / (across * World.Tile + 48);
            int zy = HighmeadowGame.ViewH / (w.Height * World.Tile + 64);
            return Math.Max(1, Math.Min(zx, zy));
        }
    }

    /// <summary>The size of the world view in world pixels: the screen, or less when a room is zoomed in.</summary>
    (int W, int H) WorldView
    {
        get
        {
            int z = RoomZoom;
            return ((HighmeadowGame.ViewW + z - 1) / z, (HighmeadowGame.ViewH + z - 1) / z);
        }
    }

    Vector2 CamTarget()
    {
        var w = _s.World;
        var (vw, vh) = WorldView;
        float worldW = w.Width * World.Tile, worldH = w.Height * World.Tile;
        var focus = _mode switch
        {
            Mode.Building => GhostCenter,
            Mode.Land => LandCenter,
            Mode.BossIntro when _introBoss != null => BossFocus(_introBoss),
            Mode.BossFall when _fall != null => FallFocus(_fall),
            _ => _player.Pos,
        };

        // Down in a castle or crypt the farmer stays in the middle, with the dark beyond the walls.
        if (w.IsDungeon) return new Vector2(MathF.Round(focus.X - vw / 2f), MathF.Round(focus.Y - CenterFromTop(vh)));

        if (OwnHouse is { } house)
        {
            // Between the outer walls of the rooms there are; while it's being done up, above the board that's for that.
            var walls = HomePlans.Of(house).Rooms.Select(r => HomePlans.Inner(house.Kind, r.Wing)).ToList();
            float left0 = (walls.Min(r => r.X) - 1) * World.Tile, wide = (walls.Max(r => r.X + r.W) + 1) * World.Tile - left0;
            float board = _mode == Mode.Fitting ? HomeFitter.Height / (float)RoomZoom : 0, at = _mode == Mode.Fitting ? _fitter.FocusX(house) : focus.X;
            float hx = wide <= vw ? left0 + (wide - vw) / 2 : Math.Clamp(at - vw / 2f, left0, left0 + wide - vw);
            float hy = worldH <= vh - board ? (worldH - vh + board) / 2 - (board > 0 ? 0 : 8) : board > 0 ? -4 : Math.Clamp(focus.Y - vh / 2f, 0, worldH - vh);
            return new Vector2(MathF.Round(hx), MathF.Round(hy));
        }

        if (w.IsInterior)
        {
            float rx = worldW <= vw ? (worldW - vw) / 2 : Math.Clamp(focus.X - vw / 2f, 0, worldW - vw);
            float ry = worldH <= vh ? (worldH - vh) / 2 - 8 : Math.Clamp(focus.Y - vh / 2f, 0, worldH - vh);
            return new Vector2(MathF.Round(rx), MathF.Round(ry));
        }

        // Outdoors the farmer stays in the middle of the screen. The valley grows at both ends, so
        // the camera stops at whichever end there is right now; it shows no more than a strip of sky
        // over the peaks, and nothing below the valley floor.
        float left = w.MinX * World.Tile;
        float x = Math.Clamp(focus.X - vw / 2f, left, Math.Max(left, worldW - vw));
        float horizon = w.Horizon * World.Tile;
        float y = focus.Y - CenterFromTop(vh);
        y = Math.Min(y, worldH - vh);
        y = Math.Max(y, horizon - vh * 0.62f);
        return new Vector2(x, y);
    }

    /// <summary>How far below the top of the screen the farmer's feet sit, so their middle is in the middle.</summary>
    static float CenterFromTop(int vh) => vh / 2f + 8;

    void SnapCamera() => _cam = CamTarget();

    Vector2 BaseCam => new(MathF.Round(_cam.X), MathF.Round(_cam.Y));

    Vector2 DrawCam
    {
        get
        {
            var c = BaseCam;
            if (_shake > 0)
            {
                float k = 2 * _shake / 0.3f * Settings.Current.Shake / 2f;
                c += new Vector2(MathF.Round(((float)_rng.NextDouble() * 2 - 1) * k), MathF.Round(((float)_rng.NextDouble() * 2 - 1) * k));
            }
            return c;
        }
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb)
    {
        float t = Math.Max(0, _g.Time - _timeLost);
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        if (_mode == Mode.Summary)
        {
            // The morning page has the screen to itself, and its picture shows through from under the view.
            sb.Begin(samplerState: SamplerState.PointClamp);
            _summary.Draw(sb, t);
            sb.End();
            return;
        }
        if (InChapterPicture)
        {
            // So has a chapter of a friendship.
            sb.Begin(samplerState: SamplerState.PointClamp);
            DrawChapter(sb, vw, vh, t);
            DrawChat(sb, vw, vh);
            DrawMic(sb, vh, t);
            sb.End();
            return;
        }
        if (InPhoto)
        {
            // And a photograph out of the album.
            sb.Begin(samplerState: SamplerState.PointClamp);
            DrawPhoto(sb, vw, vh, t);
            DrawChat(sb, vw, vh);
            DrawMic(sb, vh, t);
            sb.End();
            return;
        }
        Vignette.Apply(_g.Settings);
        var cam = DrawCam;
        SetCloseUp(cam);
        SetBossZoom(cam);
        SetFallLook(cam);
        CollectActors();
        int zoom = RoomZoom;
        if (zoom > 1 || !WorldShader.On && WorldShader.CutZoom > 1.001f)
        {
            // Rooms are drawn small, then scaled up into the view (and without shaders, so is a close-up).
            var gd = sb.GraphicsDevice;
            var (rw, rh) = WorldView;
            if (_roomTarget == null || _roomTarget.Width != rw || _roomTarget.Height != rh)
            {
                _roomTarget?.Dispose();
                _roomTarget = new RenderTarget2D(gd, rw, rh, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            }
            gd.SetRenderTarget(_roomTarget);
            gd.Clear(new Color(16, 11, 12));
            WorldShader.Zoom = zoom;
            DrawWorld(sb, cam, t);
            WorldShader.Zoom = 1;
            gd.SetRenderTarget(_g.ViewTarget);
            sb.Begin(samplerState: SamplerState.PointClamp);
            sb.Draw(_roomTarget, WorldShader.Closer(new Rectangle(0, 0, rw * zoom, rh * zoom), Vector2.Zero, 1), Color.White);
            sb.End();
        }
        else DrawWorld(sb, cam, t);
        Prof.Mark("world");
        if (!WorldShader.On)
        {
            sb.Begin(samplerState: SamplerState.LinearClamp);
            Vignette.DrawPlain(sb, vw, vh, t, _g.Settings);
            sb.End();
        }

        sb.Begin(samplerState: SamplerState.PointClamp);
        if (!_s.World.IsInterior && _fireworks.Busy) _fireworks.Draw(sb, cam);
        DrawHurt(sb, vw, vh, t);
        DrawFallUnder(sb, vw, vh);
        if (_mode is not (Mode.FadeOut or Mode.Dead) && !HudHidden) _levelUp.DrawUnder(sb);
        if (_hudShow > 0 && _mode != Mode.Dead)
        {
            // Part-way faded: drawn on a layer of its own, then laid over the picture see-through.
            bool layered = _hudShow < 1;
            if (layered)
            {
                sb.End();
                var gd = sb.GraphicsDevice;
                if (_hudLayer == null || _hudLayer.Width != vw || _hudLayer.Height != vh)
                {
                    _hudLayer?.Dispose();
                    _hudLayer = new RenderTarget2D(gd, vw, vh);
                }
                gd.SetRenderTarget(_hudLayer);
                gd.Clear(Color.Transparent);
                sb.Begin(samplerState: SamplerState.PointClamp);
            }
            // The tips step aside while a banner or a conversation needs the room.
            bool tips = _hud.ShowTips;
            if (_mode is Mode.Building or Mode.Land or Mode.Villager or Mode.Cutscene or Mode.Shop or Mode.Gift or Mode.Wheel || _close > 0 || MakingMusic) _hud.ShowTips = false;
            _hud.TipsAside = _placeTitle.Busy || _bossBar > 0;
            _hud.SongMovesDown = _achToast.Busy && AchievementBannerShows;
            Hud.MinimapShown = _g.Settings.Minimap && !_s.World.IsInterior;
            Minimap.Corner = (Minimap.Place)Math.Clamp(_g.Settings.MinimapCorner, 0, 3);
            _hud.Draw(sb, _s, t);
            Prof.Mark("hud");
            if (Hud.MinimapShown) _minimap.Draw(sb, _s.World, _player.Pos, BaseCam, t);
            Prof.Mark("minimap");
            if (_close <= 0 && _mode is not (Mode.BossIntro or Mode.BossFall or Mode.Building or Mode.Land)) DrawQuestList(sb, vw, vh, t);
            else _questBox = Rectangle.Empty;
            if (_mode is Mode.Playing or Mode.Chat && _fall == null) _found.Draw(sb, vw, t, _mode == Mode.Playing ? "E" : null);
            if (_close <= 0 && _mode is not (Mode.BossIntro or Mode.BossFall)) DrawMarkers(sb, t);
            _hud.ShowTips = tips;
            if (layered)
            {
                sb.End();
                sb.GraphicsDevice.SetRenderTarget(_g.ViewTarget);
                sb.Begin(samplerState: SamplerState.PointClamp);
                float a = _hudShow * _hudShow * (3 - 2 * _hudShow);
                sb.Draw(_hudLayer!, Vector2.Zero, Color.White * a);
            }
        }
        if ((!_s.World.IsInterior || _s.World.IsDungeon) && _mode is not (Mode.Backpack or Mode.Dead or Mode.BossIntro or Mode.BossFall or Mode.Cutscene or Mode.Villager or Mode.Gift or Mode.Heart))
        {
            DrawPopups(sb);
            DrawRoastMeter(sb);
            DrawBossBar(sb, t);
        }
        DrawMusic(sb);
        if (_fishing.Fighting)
            _fishing.DrawMeter(sb, _player.Pos - BaseCam, t);
        DrawMimicAmbush(sb, t);
        if (_mode != Mode.Pause && _sign.Sinking) _sign.Draw(sb, t);
        switch (_mode)
        {
            case Mode.Dialogue:
                _dialogue.Draw(sb, t);
                break;
            case Mode.Shop:
                _shop.Draw(sb, _s, t);
                break;
            case Mode.Gift:
                _gifts.Draw(sb, t);
                break;
            case Mode.Backpack:
                _backpack.Draw(sb, _s, t);
                break;
            case Mode.Building:
                DrawBuildingBanner(sb, t);
                break;
            case Mode.Fitting:
                _fitter.Draw(sb, _s, _s.World);
                break;
            case Mode.Wheel:
                _wheel.Draw(sb, _s, t);
                break;
            case Mode.Waystones:
                _stones.Draw(sb, t);
                break;
            case Mode.Works:
                _worksMenu.Draw(sb, t);
                break;
            case Mode.Furnace:
                _oven.Draw(sb, t);
                break;
            case Mode.Letter:
                DrawLetter(sb, t);
                break;
            case Mode.Land:
                DrawLandBanner(sb);
                break;
            case Mode.Pause:
                _sign.Draw(sb, t, _pauseNote);
                break;
            case Mode.Controls:
                ControlsPanel.Draw(sb);
                break;
            case Mode.Achievements:
                _achPanel.Draw(sb, _s, t);
                break;
            case Mode.Skills:
                if (_onPowers) _powersPage.Draw(sb, _s, t);
                else _tree.Draw(sb, _s, t);
                break;
            case Mode.Settings:
                _settings.Draw(sb, t);
                break;
            case Mode.SleepConfirm:
            case Mode.LoftConfirm:
                _choice.Draw(sb, t, 0.25f);
                break;
            case Mode.Cheats:
                _cheatWin.Draw(sb, _s, In, t);
                break;
            case Mode.Invite:
                DrawInvite(sb, t);
                break;
            case Mode.Friends:
                FriendsWin.Draw(sb, t);
                break;
            case Mode.Calendar:
                _calendar.Draw(sb, _s, t);
                break;
            case Mode.Stables:
                StableWin.Draw(sb, t);
                break;
            case Mode.Songs:
                SongsWin.Draw(sb, t);
                break;
        }
        NoticeBoard.Finish(sb);
        DrawChat(sb, vw, vh);
        DrawMic(sb, vh, t);
        if (_mode != Mode.Backpack && _backpack.Closing) _backpack.Draw(sb, _s, t); // still dropping out of sight
        if (_mode != Mode.Pause && _sign.Closing) _sign.Draw(sb, t);
        if (_mode is not (Mode.FadeOut or Mode.Dead) && !HudHidden) _levelUp.Draw(sb, t);
        if (_mode is not (Mode.FadeOut or Mode.Dead) && !HudHidden) _shopNews.Draw(sb, t);
        Prof.Mark("pages");
        _dead?.Draw(sb, In, vw, vh, t);
        Prof.Mark("dead");
        DrawOnGlass(sb, vw, vh);
        Prof.Mark("glass");
        DrawBossIntro(sb, vw, vh, t);
        DrawFallOver(sb, vw, vh);
        DrawOutcry(sb, vw, vh);
        DrawRace(sb, vw, vh);
        DrawTalk(sb, vw, vh);
        DrawSongScene(sb, vw, vh);
        DrawTeleportFlash(sb);
        DrawHeartToast(sb, vh, t);
        Prof.Mark("shows");
        float fade = Math.Max(Math.Max(_fade, _enterFade), Smooth(_veil));
        if (_mode == Mode.Heart && _chapter is { Step: ChapterStep.Dark } dim) fade = Math.Max(fade, Smooth(Math.Clamp(dim.T / (ChapterDark - 0.05f), 0, 1)));
        if (fade > 0) sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * fade);
        DoorWipe();
        if (_mode == Mode.Playing) DrawPlaceName(sb);
        DrawAchievementBanner(sb, t);
        sb.End();
    }

    RenderTarget2D? _roomTarget;
    RenderTarget2D? _hudLayer;
    float _hudShow = 1;

    /// <summary>Modes with a big panel or a scene of their own, where the HUD steps out of the way.</summary>
    bool HudHidden => _mode is Mode.Summary or Mode.Fitting or Mode.Backpack or Mode.Pause or Mode.Settings or Mode.Controls or Mode.Achievements or Mode.Skills or Mode.Friends or Mode.Songs or Mode.Calendar or Mode.Stables or Mode.Invite or Mode.Dead or Mode.BossIntro or Mode.BossFall or Mode.Cutscene or Mode.Villager or Mode.Gift or Mode.Heart or Mode.Letter or Mode.Photo || SongScene;

    void DrawWorld(SpriteBatch sb, Vector2 cam, float t) =>
        _view.Draw(sb, _s, cam, t, _actors, _player, _s.StallOpen && !_s.World.IsInterior,
            b => DrawOverlay(b, cam, t), (lights, dark) => AddSceneLights(lights, cam, dark, t),
            b =>
            {
                _prints.Draw(b, _s.World, cam);
                DrawGroundLeaves(b, cam);
                DrawDropsGround(b, cam);
                DrawRaceGround(b, cam, t);
                DrawStepLamp(b, cam, t);
                DrawPowerGround(b, cam);
                DrawSpinBack(b, cam);
                DrawGrowthGround(b, cam);
                if (!_s.World.IsInterior || _s.World.IsDungeon) DrawFires(b, cam, t);
                DrawWebGround(b, cam);
            });

    void DrawOverlay(SpriteBatch sb, Vector2 cam, float t)
    {
        DrawSprinklerJets(sb, cam, t);
        DrawTeleportBeam(sb, cam, t);
        _fishing.DrawWorld(sb, cam, _player.RodTip, t);
        DrawMimicStandIn(sb, cam);
        DrawWebbed(sb, cam, t);
        DrawBather(sb, cam, t);
        DrawTalkMood(sb, cam);
        DrawFriendSigns(sb, cam, t);
        foreach (var a in PeopleHere) if (a.Telling) a.DrawWords(sb, cam);
        DrawHanded(sb, cam);
        DrawSearch(sb, cam);
        if (_mode == Mode.Building)
        {
            DrawOwnedLand(sb, cam, t);
            DrawGhost(sb, cam, t);
        }
        else if (_mode == Mode.Land) DrawLandPlot(sb, cam, t);
        else if (_mode == Mode.Fitting) _fitter.DrawInRoom(sb, _s, _s.World, cam);
        else if (_mode == Mode.Playing && !_fishing.Active && !_player.Riding) DrawTarget(sb, cam, t);
        DrawSpin(sb, cam, t);
        DrawPowers(sb, cam);
        DrawGrowthAir(sb, cam);
        DrawAnims(sb, cam);
        DrawShreds(sb, cam);
        DrawDropsAir(sb, cam);
        DrawNatureOver(sb, cam);
        DrawFarmerNames(sb, cam);
        DrawTones(sb, cam);
        DrawHornRings(sb, cam);
        if (!_s.World.IsInterior || _s.World.IsDungeon)
        {
            DrawFlying(sb, cam, t);
            DrawBolts(sb, cam, t);
            DrawBellRings(sb, cam);
            DrawMonsterBars(sb, cam);
        }
    }
}
