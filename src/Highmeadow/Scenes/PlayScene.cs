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

/// <summary>The farm: walking, farming, the shop, menus, and going to bed.</summary>
public sealed partial class PlayScene : IScene
{
    enum Mode { Playing, Dialogue, Shop, Pause, Controls, Settings, SleepConfirm, FadeOut, Summary, FadeIn }

    /// <summary>How far below the top of the view the farmer stands, so the peaks stay in sight.</summary>
    const float CamOffsetY = 168;
    const float ImpactDelay = 0.13f;

    readonly HighmeadowGame _g;
    readonly GameState _s;
    readonly bool _canSave;
    readonly MeadowView _view = new();
    readonly Player _player = new();
    readonly Goat _goat = new();
    readonly Hud _hud = new();
    readonly ShopMenu _shop = new();
    readonly ChoiceBox _choice = new();
    readonly DialogueBox _dialogue = new();
    readonly SummaryPanel _summary = new();
    readonly SettingsMenu _settings;
    readonly List<GameEvent> _ev = new();
    readonly Random _rng = new();

    Mode _mode = Mode.Playing;
    Vector2 _cam;
    float _shake;
    float _fade;          // black over the screen while going to bed and waking up
    float _enterFade = 1; // fade in from the title screen
    bool _passedOut;
    Point _target;
    float _impact = -1;   // time until a tool swing lands
    Point _impactTile;
    float _useCooldown;
    Vector2 _eventOrigin;
    float _smokeTimer, _sparkleTimer, _chirpTimer = 3;
    bool _warnedLate, _warnedVeryLate;
    bool _tipsTouched;
    bool _useLocked;      // a button still held from closing a menu must be let go before it swings a tool

    Input In => _g.Input;
    Particles Parts => _view.Fx;
    void Sfx(string name) => _g.Audio.Play(name);
    void Sfx(string name, float volume, float jitter = 0) => _g.Audio.Play(name, volume, jitter);

    PlayScene(HighmeadowGame g, GameState s, bool canSave)
    {
        _g = g;
        _s = s;
        _canSave = canSave;
        _settings = new SettingsMenu(g, inGame: true);
        _player.PlaceAt(WorldGen.CabinDoorFront.X, WorldGen.CabinDoorFront.Y, 0);
        PlaceGoat();
        _hud.SnapGold(s.Gold);
        _hud.ShowTips = s.Clock.TotalDays == 1;
        _warnedLate = s.Clock.Minutes >= 24 * 60;
        _warnedVeryLate = s.Clock.Minutes >= 25 * 60;
        SnapCamera();
        _view.Ambient.Reset(_cam);
    }

    // ───────────────────────── Starting ─────────────────────────

    public static PlayScene NewGame(HighmeadowGame g)
    {
        var scene = new PlayScene(g, GameState.NewGame(Environment.TickCount & 0x7FFFFF), canSave: true);
        scene._dialogue.Show("A letter on the door",
            "Welcome to Highmeadow! The little cabin under the peaks is yours now, along with the meadow around it.",
            "The soil next to the cabin is already tilled. Plant your radish seeds there and water them every day.",
            "Bruno sells seeds at his stall down the path to the east, from 9 am to 6 pm.",
            "Put crops in the shipping bin by the cabin. They sell overnight, while you sleep.",
            "And say hello to Pebble the goat. She loves a scratch behind the ears. Enjoy the mountain air!");
        scene._mode = Mode.Dialogue;
        return scene;
    }

    public static PlayScene Continue(HighmeadowGame g)
    {
        var scene = new PlayScene(g, SaveSystem.Load(), canSave: true);
        scene.MorningNotice();
        return scene;
    }

    /// <summary>A scene set up from the command line, for screenshots and testing. Never saves.</summary>
    public static PlayScene ForDev(HighmeadowGame g)
    {
        var d = g.Dev;
        var s = GameState.NewGame(1234);
        if (d.Season is { } season) s.Clock.Season = season;
        if (d.Day is { } day) s.Clock.Day = Math.Clamp(day, 1, GameClock.DaysPerSeason);
        if (d.Hour is { } hour) s.Clock.Minutes = (int)(hour * 6) * 10;
        if (d.Weather is { } weather)
        {
            s.Weather = weather;
            if (weather == Weather.Rain) DayCycle.WaterAllSoil(s.World);
        }
        if (d.Demo) PlantDemo(s);
        if (d.HoldItem is { } item && ItemDb.Exists(item))
        {
            if (s.Inventory.Count(item) == 0) s.Inventory.Add(item, ItemDb.Get(item).IsTool ? 1 : 12);
            s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == item);
        }

        var scene = new PlayScene(g, s, canSave: false) { _enterFade = 0 };
        if (d.Pos is { } p) scene._player.PlaceAt(p.X, p.Y, d.Facing ?? 0);
        else if (d.Facing is { } f) scene._player.Dir = f;
        if (d.Demo) scene._hud.ShowTips = false;
        scene.SnapCamera();
        scene._view.Ambient.Reset(scene._cam);

        if (d.Bot) scene._bot = scene.BotScript();

        switch (d.Menu)
        {
            case "shop": scene.OpenShop(); break;
            case "pause": scene.OpenPause(); break;
            case "controls": scene.OpenPause(); scene._mode = Mode.Controls; break;
            case "settings": scene.OpenPause(); scene._settings.Open(); scene._mode = Mode.Settings; break;
            case "sleep": scene.AskSleep(); break;
            case "dialogue": scene._dialogue.Show("A letter on the door", "Welcome to Highmeadow! The little cabin under the peaks is yours now, along with the meadow around it."); scene._mode = Mode.Dialogue; break;
            case "summary":
                s.Inventory.Add("radish", 10);
                s.Shipped.Add(new ItemStack("radish", 12));
                s.Shipped.Add(new ItemStack("wild_leek", 3));
                s.Shipped.Add(new ItemStack("wood", 20));
                var report = DayCycle.EndDay(s, passedOut: false);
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
        var w = s.World;
        var crops = CropDb.All.Where(c => c.GrowsIn(s.Clock.Season)).ToList();
        for (int y = 12; y <= 15; y++)
            for (int x = 16; x <= 29; x++)
            {
                if (w.BuildingAt(x, y) != null) continue;
                w.ObjectAt(x, y) = default;
                w.SetGround(x, y, Ground.Tilled);
                int i = w.Idx(x, y);
                w.Watered[i] = (x + y) % 3 != 0;
                if (y == 15) continue;
                var def = crops[(y - 12) % crops.Count];
                int stage = Math.Min(def.Stages, (x - 16) / 2);
                w.Crops[i] = new Crop(def.Id) { Stage = stage };
            }
    }

    void PlaceGoat()
    {
        var w = _s.World;
        var a = _goat.Area;
        for (int r = 0; r < 12; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = 22 + dx, y = 25 + dy;
                    if (x < a.X || y < a.Y || x >= a.X + a.W || y >= a.Y + a.H || w.IsSolid(x, y)) continue;
                    _goat.PlaceAt(x, y);
                    return;
                }
        _goat.PlaceAt(22, 25);
    }

    // ───────────────────────── Update ─────────────────────────

    public void Update(float dt)
    {
        _enterFade = Math.Max(0, _enterFade - dt * 2);
        UpdateBot(dt);
        float hour = _s.Clock.SmoothHour;
        bool worldRuns = _mode is not (Mode.Pause or Mode.Controls or Mode.Settings or Mode.Summary);

        if (worldRuns)
        {
            _view.Update(dt, _s, BaseCam, _player.Pos - new Vector2(0, 12));
            _goat.Update(dt, _s.World, () => Sfx("bleat", NearPlayer(_goat.Pos, 0.45f)));
            UpdateAmbientFx(dt, hour);
        }
        _hud.Update(dt, _s);
        UpdateAudio(dt, hour);

        if (_mode != Mode.Playing) _useLocked = true;

        switch (_mode)
        {
            case Mode.Playing:
                UpdatePlaying(dt);
                break;
            case Mode.Dialogue:
                _player.Update(dt, Vector2.Zero, _s.World, _ => { });
                if (!_dialogue.Update(dt, In, n => Sfx(n, 0.6f))) _mode = Mode.Playing;
                break;
            case Mode.Shop:
                if (!_shop.Update(dt, In, _s, _ev, Sfx)) _mode = Mode.Playing;
                HandleEvents();
                break;
            case Mode.Pause:
                UpdatePause();
                break;
            case Mode.Controls:
                if (In.Cancel || In.Confirm || In.InteractPressed || In.LeftPressed || In.RightPressed)
                {
                    Sfx("menu");
                    OpenPause(2);
                }
                break;
            case Mode.Settings:
                if (!_settings.Update(dt)) OpenPause(1);
                break;
            case Mode.SleepConfirm:
                int c = _choice.Update(In, Sfx);
                if (c == 0) StartSleep(passedOut: false);
                else if (c != -1) _mode = Mode.Playing;
                break;
            case Mode.FadeOut:
                _fade = Math.Min(1, _fade + dt / (_passedOut ? 1.8f : 1.2f));
                if (_fade >= 1) EndDay();
                break;
            case Mode.Summary:
                if (!_summary.Update(dt, In)) StartMorning();
                break;
            case Mode.FadeIn:
                _fade = Math.Max(0, _fade - dt / 1.2f);
                if (_fade < 0.5f) UpdatePlaying(dt);
                else _player.Update(dt, Vector2.Zero, _s.World, _ => { });
                if (_fade <= 0 && _mode == Mode.FadeIn) _mode = Mode.Playing;
                break;
        }

        var target = CamTarget();
        _cam = Vector2.Lerp(_cam, target, 1 - MathF.Exp(-dt * 7));
        if (Vector2.DistanceSquared(_cam, target) < 0.01f) _cam = target;
        _shake = Math.Max(0, _shake - dt);
    }

    void UpdatePlaying(float dt)
    {
        var w = _s.World;
        if (In.PausePressed)
        {
            OpenPause();
            return;
        }
        if (In.Pressed(Keys.H))
        {
            _hud.ShowTips = !_hud.ShowTips;
            _tipsTouched = true;
        }

        // The clock only runs while you are out on the meadow.
        _s.Clock.Advance(dt);
        int m = _s.Clock.Minutes;
        if (m >= 24 * 60 && !_warnedLate)
        {
            _warnedLate = true;
            _hud.Notice("It's midnight. Time to head home to bed.", 4);
        }
        if (m >= 25 * 60 && !_warnedVeryLate)
        {
            _warnedVeryLate = true;
            _hud.Notice("You can barely keep your eyes open...", 4);
        }
        if (_s.Clock.IsPastPassOut)
        {
            StartSleep(passedOut: true);
            return;
        }

        // Hotbar. Locked mid-swing so the tool can't change under the farmer's hands.
        bool clickedHud = false;
        if (!_player.Busy && _impact < 0)
        {
            int before = _s.Inventory.Selected;
            int k = In.SlotKey();
            if (k >= 0) _s.Inventory.Selected = k;
            if (In.NextSlot || In.Wheel < 0) _s.Inventory.Selected++;
            if (In.PrevSlot || In.Wheel > 0) _s.Inventory.Selected--;
            if (In.LeftPressed && In.MouseInView && Hud.Hotbar.Contains(In.Mouse))
            {
                clickedHud = true;
                int slot = Hud.SlotAt(In.Mouse);
                if (slot >= 0) _s.Inventory.Selected = slot;
            }
            if (_s.Inventory.Selected != before) Sfx("select", 0.5f);
        }

        _player.Update(dt, In.Move, w, g => Sfx("step", g == Ground.Path ? 0.35f : 0.22f, 0.15f));
        UpdateTarget();

        // Using the held item.
        _useCooldown -= dt;
        if (_useLocked && !In.UseHeld && !In.LeftDown) _useLocked = false;
        var item = _s.SelectedItem;
        bool mouseOnHud = In.MouseInView && Hud.Hotbar.Contains(In.Mouse);
        bool canHold = item != null && (item.IsTool || item.Kind == ItemKind.Seed);
        bool use = canHold
            ? In.UseHeld || (In.LeftDown && !mouseOnHud && !clickedHud)
            : In.UsePressed || (In.LeftPressed && !mouseOnHud);
        if (use && !_useLocked && item != null && !_player.Busy && _impact < 0 && _useCooldown <= 0)
        {
            _player.FaceTile(_target);
            if (item.IsTool)
            {
                _player.StartSwing(item.Id, item.Tool);
                _impact = ImpactDelay;
                _impactTile = _target;
                Sfx("swing", 0.35f, 0.1f);
            }
            else
            {
                _eventOrigin = _player.Pos;
                _s.UseSelected(_target.X, _target.Y, _ev);
                _useCooldown = item.Kind == ItemKind.Seed ? 0.12f : 0.35f;
            }
        }
        if (_impact >= 0)
        {
            _impact -= dt;
            if (_impact < 0) _s.UseSelected(_impactTile.X, _impactTile.Y, _ev);
        }

        // Interacting.
        bool interact = In.InteractPressed || (In.RightPressed && In.MouseInView);
        if (interact && !_player.Busy) Interact();

        HandleEvents();
    }

    void Interact()
    {
        if (GoatInReach())
        {
            _player.FaceTile(new Point((int)(_goat.Pos.X / 16), (int)(_goat.Pos.Y / 16)));
            _goat.Stop();
            _eventOrigin = _goat.Pos;
            _s.PetGoat(_ev);
            return;
        }
        _player.FaceTile(_target);
        switch (_s.Interact(_target.X, _target.Y, _ev))
        {
            case InteractResult.OpenShop: OpenShop(); break;
            case InteractResult.AskSleep: AskSleep(); break;
        }
    }

    bool GoatInReach() =>
        Vector2.Distance(_goat.Pos, TileCenter(_target)) < 13 || Vector2.Distance(_goat.Pos, _player.Pos) < 15;

    static Vector2 TileCenter(Point t) => new(t.X * 16 + 8, t.Y * 16 + 8);

    /// <summary>The tile the farmer will work on: the one under the mouse if it's next to them, otherwise the one in front.</summary>
    void UpdateTarget()
    {
        var pt = _player.Tile;
        _target = _player.Facing;
        if (!In.MouseInView || In.MouseIdle > 3f || Hud.Hotbar.Contains(In.Mouse)) return;
        var cam = BaseCam;
        var mt = new Point((int)MathF.Floor((In.Mouse.X + cam.X) / 16f), (int)MathF.Floor((In.Mouse.Y + cam.Y) / 16f));
        if (Math.Abs(mt.X - pt.X) <= 1 && Math.Abs(mt.Y - pt.Y) <= 1) _target = mt;
    }

    void HandleEvents()
    {
        if (_ev.Count == 0) return;
        var pal = Sprites.Pal[(int)_s.Clock.Season];
        foreach (var e in _ev)
        {
            var at = e.X == 0 && e.Y == 0 ? _eventOrigin : new Vector2(e.X * 16 + 8, e.Y * 16 + 10);
            switch (e.Kind)
            {
                case Fx.Till:
                    Sfx("till", 0.9f, 0.08f);
                    Parts.Burst(at, Hex(0x7A5234), 8, 30, 40, 2);
                    break;
                case Fx.Water:
                    Sfx("water", 0.7f, 0.1f);
                    Parts.Splash(at, 8);
                    break;
                case Fx.Chop:
                    Sfx("chop", 1, 0.08f);
                    Parts.Burst(at - new Vector2(0, 8), Sprites.WoodHi, 5, 40, 50, 2);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    break;
                case Fx.TreeFall:
                    Sfx("treefall");
                    var leaf = e.Amount == (int)ObjType.Birch ? pal.Leaf : pal.Pine;
                    Parts.Leaves(at - new Vector2(0, 26), pal.Snow ? Sprites.Snow : leaf, 20);
                    Parts.Burst(at, Sprites.WoodLight, 8, 45, 55, 2);
                    _shake = 0.3f;
                    break;
                case Fx.StumpBreak:
                    Sfx("rockbreak", 0.6f, 0.1f);
                    Parts.Burst(at, Sprites.Wood, 10, 50, 55, 2);
                    break;
                case Fx.Mine:
                    Sfx("mine", 1, 0.08f);
                    Parts.Burst(at - new Vector2(0, 4), Sprites.StoneLight, 5, 45, 50, 2);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    break;
                case Fx.RockBreak:
                    Sfx("rockbreak", 1, 0.08f);
                    Parts.Burst(at, Sprites.Stone, e.Amount == 1 ? 16 : 9, 55, 60, 2);
                    if (e.Amount == 1) _shake = 0.2f;
                    break;
                case Fx.Cut:
                    Sfx("cut", 0.8f, 0.12f);
                    Parts.Burst(at - new Vector2(0, 2), pal.GrassLight, 7, 35, 35, 1);
                    break;
                case Fx.Plant:
                    Sfx("plant", 0.8f, 0.1f);
                    Parts.Burst(at, Hex(0x7A5234), 3, 15, 20, 1);
                    break;
                case Fx.Harvest:
                    Sfx("harvest");
                    Pop(e, at);
                    break;
                case Fx.Pickup:
                    Sfx("pickup", 0.8f, 0.1f);
                    Pop(e, at);
                    break;
                case Fx.Refill:
                    Sfx("refill");
                    Parts.Splash(at, 10);
                    if (e.Text != null) _hud.Notice(e.Text, 1.6f);
                    break;
                case Fx.Fail:
                    Sfx("fail", 0.6f);
                    if (e.Text != null) _hud.Notice(e.Text);
                    break;
                case Fx.Message:
                    if (e.Text != null) _hud.Notice(e.Text);
                    break;
                case Fx.Ship:
                    Sfx("ship");
                    if (e.Text != null) _hud.Info(e.Text);
                    Parts.Sparkle(at - new Vector2(0, 8), Gfx.Gold, 4);
                    break;
                case Fx.Eat:
                    Sfx("eat");
                    if (e.Text != null) _hud.Notice(e.Text, 2.2f);
                    break;
                case Fx.Buy:
                    Sfx("coin");
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, e.Amount);
                    break;
                case Fx.Pet:
                    Sfx("pet");
                    Sfx("bleat", 0.6f, 0.05f);
                    Parts.Hearts(_goat.Pos - new Vector2(0, 16), 3);
                    if (e.Text != null) _hud.Notice(e.Text, 2.2f);
                    break;
            }
        }
        _ev.Clear();
    }

    void Pop(GameEvent e, Vector2 at)
    {
        if (e.ItemId == null) return;
        for (int i = 0; i < Math.Min(e.Amount, 4); i++) Parts.ItemPop(at - new Vector2(0, 6), e.ItemId);
        _hud.Pickup(e.ItemId, e.Amount);
    }

    void UpdateAmbientFx(float dt, float hour)
    {
        var w = _s.World;
        var cabin = w.FindBuilding(BuildingKind.Cabin);
        _smokeTimer -= dt;
        if (cabin != null && _smokeTimer <= 0)
        {
            _smokeTimer = 0.45f;
            float top = (cabin.Y + cabin.H) * 16 - 64;
            bool cosy = hour < 9 || hour > 17 || _s.Clock.Season == Season.Winter || _s.Weather != Weather.Sunny;
            Parts.Smoke(new Vector2(cabin.X * 16 + 49, top + 5), cosy ? 1f : 0.5f);
        }

        // Ripe crops twinkle so they are easy to spot.
        _sparkleTimer -= dt;
        if (_sparkleTimer <= 0)
        {
            _sparkleTimer = 0.3f;
            var cam = BaseCam;
            int x0 = Math.Max(0, (int)(cam.X / 16)), x1 = Math.Min(w.Width - 1, (int)((cam.X + 480) / 16));
            int y0 = Math.Max(0, (int)(cam.Y / 16)), y1 = Math.Min(w.Height - 1, (int)((cam.Y + 270) / 16));
            var ripe = new List<Point>();
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (w.CropAt(x, y) is { IsMature: true }) ripe.Add(new Point(x, y));
            if (ripe.Count > 0)
            {
                var p = ripe[_rng.Next(ripe.Count)];
                Parts.Sparkle(new Vector2(p.X * 16 + 3 + _rng.Next(10), p.Y * 16 - 6 + _rng.Next(10)), new Color(255, 250, 210));
            }
        }

        // Morning birdsong.
        _chirpTimer -= dt;
        if (_chirpTimer <= 0)
        {
            _chirpTimer = 5 + (float)_rng.NextDouble() * 9;
            if (hour > 5.8f && hour < 11 && _s.Weather == Weather.Sunny && _s.Clock.Season != Season.Winter)
                Sfx("chirp", 0.3f, 0.15f);
        }
    }

    void UpdateAudio(float dt, float hour)
    {
        var season = _s.Clock.Season;
        bool asleep = _mode is Mode.Summary || _mode == Mode.FadeOut && _fade > 0.9f;
        var mood = hour >= 6 && hour < 19.5f ? MusicMood.Day : MusicMood.Night;
        float duck = _mode switch
        {
            Mode.FadeOut => 1 - _fade,
            Mode.Summary => 0,
            Mode.FadeIn => 1 - _fade,
            Mode.Pause or Mode.Controls or Mode.Settings => 0.5f,
            _ => 1,
        };
        bool rain = !asleep && _s.Weather == Weather.Rain;
        bool wind = !asleep && (_s.Weather == Weather.Snow || season == Season.Winter);
        bool crickets = !asleep && _s.Weather == Weather.Sunny && season is Season.Summer or Season.Spring && (hour >= 20 || hour < 5);
        _g.Audio.Update(dt, mood, rain, wind, crickets, duck);
    }

    float NearPlayer(Vector2 at, float volume)
    {
        float d = Vector2.Distance(at, _player.Pos);
        return volume * Math.Clamp(1 - (d - 60) / 200, 0, 1);
    }

    // ───────────────────────── Menus and the end of the day ─────────────────────────

    void OpenShop()
    {
        _shop.Open(_s);
        _mode = Mode.Shop;
        Sfx("door", 0.5f);
    }

    void OpenPause(int selected = 0)
    {
        _choice.Open("Paused", selected, "Resume", "Settings", "Controls", "Quit to title", "Quit game");
        _mode = Mode.Pause;
        if (selected == 0) Sfx("menu");
    }

    void UpdatePause()
    {
        switch (_choice.Update(In, Sfx))
        {
            case -2:
            case 0:
                _mode = Mode.Playing;
                break;
            case 1:
                _settings.Open();
                _mode = Mode.Settings;
                break;
            case 2:
                _mode = Mode.Controls;
                break;
            case 3:
                _g.SwitchTo(new TitleScene(_g));
                break;
            case 4:
                _g.Exit();
                break;
        }
    }

    void AskSleep()
    {
        string title = _s.Clock.Minutes < 18 * 60 ? "Go to bed early?" : "Go to bed for the night?";
        _choice.Open(title, 0, "Sleep", "Not yet");
        _mode = Mode.SleepConfirm;
    }

    void StartSleep(bool passedOut)
    {
        _passedOut = passedOut;
        _mode = Mode.FadeOut;
        _fade = 0;
        _impact = -1;
        Sfx(passedOut ? "fail" : "door", 0.6f);
        if (!passedOut) Sfx("sleep");
    }

    void EndDay()
    {
        var report = DayCycle.EndDay(_s, _passedOut);
        string? note = null;
        if (_canSave)
        {
            try
            {
                SaveSystem.Save(_s);
                note = "Game saved.";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                note = "Couldn't save: " + ex.Message;
            }
        }
        _summary.Show(report, note);
        _mode = Mode.Summary;
    }

    void StartMorning()
    {
        _player.PlaceAt(WorldGen.CabinDoorFront.X, WorldGen.CabinDoorFront.Y, 0);
        PlaceGoat();
        SnapCamera();
        _view.Ambient.Reset(_cam);
        _warnedLate = _warnedVeryLate = false;
        if (!_tipsTouched) _hud.ShowTips = false; // the keys are learned by now
        _mode = Mode.FadeIn;
        _fade = 1;
        Sfx("morning", 0.8f);
        MorningNotice();
    }

    void MorningNotice()
    {
        string? text = _s.Weather switch
        {
            Weather.Rain => "It's raining. The crops are watered today.",
            Weather.Snow => "Snow fell overnight. The peaks are glowing.",
            _ => null,
        };
        if (_s.Clock.Day == 1) text = $"The first day of {_s.Clock.Season}! Bruno has new seeds.";
        if (text != null) _hud.Notice(text, 4);
    }

    // ───────────────────────── Camera ─────────────────────────

    Vector2 CamTarget()
    {
        var w = _s.World;
        float x = Math.Clamp(_player.Pos.X - HighmeadowGame.ViewW / 2f, 0, w.Width * World.Tile - HighmeadowGame.ViewW);
        float y = Math.Clamp(_player.Pos.Y - CamOffsetY, 0, w.Height * World.Tile - HighmeadowGame.ViewH);
        return new Vector2(x, y);
    }

    void SnapCamera() => _cam = CamTarget();

    Vector2 BaseCam => new(MathF.Round(_cam.X), MathF.Round(_cam.Y));

    Vector2 DrawCam
    {
        get
        {
            var c = BaseCam;
            if (_shake > 0)
            {
                float k = 2 * _shake / 0.3f;
                c += new Vector2(MathF.Round(((float)_rng.NextDouble() * 2 - 1) * k), MathF.Round(((float)_rng.NextDouble() * 2 - 1) * k));
            }
            return c;
        }
    }

    // ───────────────────────── Drawing ─────────────────────────

    public void Draw(SpriteBatch sb)
    {
        float t = _g.Time;
        if (_mode != Mode.Summary)
        {
            var cam = DrawCam;
            _view.Draw(sb, _s, cam, t, _player, _goat, _s.StallOpen,
                _mode == Mode.Playing ? b => DrawTarget(b, cam, t) : null);
        }

        sb.Begin(samplerState: SamplerState.PointClamp);
        if (_mode != Mode.Summary) _hud.Draw(sb, _s, t);
        switch (_mode)
        {
            case Mode.Dialogue:
                _dialogue.Draw(sb, t);
                break;
            case Mode.Shop:
                _shop.Draw(sb, _s, t);
                break;
            case Mode.Pause:
                _choice.Draw(sb, t, 0.5f);
                Gfx.Font.DrawCentered(sb, "Your farm is saved each night when you sleep.", new Vector2(240, 214), Hex(0xFFF3D6));
                break;
            case Mode.Controls:
                ControlsPanel.Draw(sb);
                break;
            case Mode.Settings:
                _settings.Draw(sb, t);
                break;
            case Mode.SleepConfirm:
                _choice.Draw(sb, t, 0.25f);
                break;
        }
        float fade = Math.Max(_fade, _enterFade);
        if (fade > 0) sb.Fill(new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH), Color.Black * fade);
        if (_mode == Mode.Summary) _summary.Draw(sb, t);
        sb.End();
    }

    void DrawTarget(SpriteBatch sb, Vector2 cam, float t)
    {
        var tile = new Vector2(_target.X * 16 - cam.X, _target.Y * 16 - cam.Y);
        bool canInteract = _s.CanInteract(_target.X, _target.Y);
        bool goat = GoatInReach();
        var item = _s.SelectedItem;
        if (item != null && (item.IsTool || item.Kind == ItemKind.Seed || In.MouseIdle < 3))
            Hud.DrawCursor(sb, tile, t, canInteract ? Gfx.Gold : Color.White);
        if (goat)
            Hud.DrawPrompt(sb, new Vector2(_goat.Pos.X - cam.X, _goat.Pos.Y - cam.Y - 16), t);
        else if (canInteract)
            Hud.DrawPrompt(sb, new Vector2(tile.X + 8, tile.Y - 6), t);
    }
}
