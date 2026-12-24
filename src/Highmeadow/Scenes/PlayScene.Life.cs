using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>Everything alive around the farmer: animals, the merchant, and the sounds and sparkles of the valley.</summary>
public sealed partial class PlayScene
{
    readonly List<FarmAnimal> _animals = new();
    readonly Dictionary<int, Building> _homes = new();
    bool _animalsOut;
    MerchantVisit? _merchantVisit;
    MerchantActor? _merchant;
    bool _merchantWasVisible;
    Vector2 _petPos;

    // Light sources that keep night monsters away, refreshed every half second.
    readonly List<(Vector2 Pos, float Radius)> _safeLights = new();
    float _lightScan;

    float _smokeTimer, _sparkleTimer, _animalCall = 6, _fireTimer = 1;

    // ───────────────────────── Animals ─────────────────────────

    /// <summary>Keeps one walking animal for each animal on the farm.</summary>
    void SyncAnimals(bool force = false)
    {
        bool same = _animals.Count == _s.Animals.Count && _animals.Zip(_s.Animals).All(p => ReferenceEquals(p.First.Data, p.Second));
        if (same && !force) return;
        _animals.Clear();
        _homes.Clear();
        foreach (var b in _s.Outdoors.Buildings.Where(b => b.HoldsAnimals)) _homes[b.Id] = b;
        int i = 0;
        foreach (var a in _s.Animals)
        {
            if (!_homes.TryGetValue(a.Home, out var home)) continue;
            var door = home.DoorFront;
            var pos = new Vector2(door.X * 16 + 8 + ((i % 3) - 1) * 12, door.Y * 16 + 10 + (i / 3) * 6);
            _animals.Add(new FarmAnimal(a, pos));
            i++;
        }
    }

    /// <summary>Animals come out to graze on fair days, from seven until dusk.</summary>
    bool AnimalsShouldBeOut(float hour) => hour >= 7 && hour < 18.5f && _s.Weather == Weather.Sunny;

    // ───────────────────────── The merchant ─────────────────────────

    MerchantActor? SyncMerchant()
    {
        if (!ReferenceEquals(_s.Merchant, _merchantVisit))
        {
            _merchantVisit = _s.Merchant;
            _merchant = _merchantVisit == null ? null : new MerchantActor(_merchantVisit, _s.Outdoors.Layout);
        }
        return _merchant;
    }

    // ───────────────────────── Each frame ─────────────────────────

    void UpdateLife(float dt, float hour)
    {
        bool inside = _s.World.IsInterior;
        int minutes = _s.Clock.Minutes;
        var outdoors = _s.Outdoors;

        _goat.Update(dt, outdoors, () => { if (!inside) Sfx("bleat", NearPlayer(_goat.Pos, 0.45f)); });

        // Farm animals.
        SyncAnimals();
        bool out_ = AnimalsShouldBeOut(hour);
        if (out_ && !_animalsOut) SyncAnimals(force: true); // they trot out of the door in the morning
        _animalsOut = out_;
        if (_animalsOut)
            foreach (var a in _animals)
                if (!FollowHost(a, dt) && _homes.TryGetValue(a.Data.Home, out var home)) a.Update(dt, outdoors, home);

        // The travelling merchant.
        var m = SyncMerchant();
        if (m != null)
        {
            m.Update(dt, _s.Clock.SmoothHour * 60);
            if (m.Visible && !_merchantWasVisible && !inside) Sfx("horse", NearPlayer(m.WagonPos, 0.5f));
            _merchantWasVisible = m.Visible;
            if (m.Visible && !inside) MerchantFx(m, dt);
        }

        UpdateWitch(dt);
        UpdateDusk(dt);
        UpdateVillagers(dt, minutes, inside);
        UpdateWalk(dt);
        UpdateRace(dt);
        UpdateShop(dt);
        UpdateHome(dt);
        UpdateCourting(dt);
        DevEvening();
        PrepaintNear(dt);
        // A cutscene or a boss's entrance holds every monster, bolt and spell still: nothing attacks meanwhile.
        if (!Frozen)
        {
            UpdateMonsters(dt, minutes, inside);
            UpdateFights(dt);
            UpdateMagic(dt);
            UpdateHomestead(dt);
            UpdateHostile(dt);
        }
        UpdateBossBar(dt);
        KeepSummonLocks(dt);
        UpdateAnims(dt);
        UpdateShreds(dt);
        UpdatePastimes(dt);
        UpdateHeirlooms(dt);
        UpdateMusicMaking(dt);
        UpdateMimicAmbush(dt);
        UpdateWeb(dt);
        UpdateBlasts(dt);
    }

    float _wagonDust, _wagonSmoke;

    /// <summary>Hooves clopping, dust from the wheels on the road, and smoke from the wagon's stove while it stands.</summary>
    void MerchantFx(MerchantActor m, float dt)
    {
        var hooves = m.WagonPos + new Vector2(Sprites.WagonW - 30 + Sprites.HorseW / 2f, 0);
        if (m.HoofFell) SfxAt("clop", hooves, 0.2f, 0.12f);
        bool snowy = _s.Clock.Season == Season.Winter;
        if (m.Speed > 6 && _s.Weather != Weather.Rain)
        {
            _wagonDust -= dt * Math.Min(1, m.Speed / 30);
            if (_wagonDust <= 0)
            {
                _wagonDust = 0.12f;
                var dust = snowy ? new Color(235, 240, 250) : new Color(226, 208, 172);
                foreach (var w in m.WheelFeet()) Parts.Dust(w, dust, -1);
                if (_rng.NextDouble() < 0.5) Parts.Dust(hooves + new Vector2(Rand(-8, 8), 0), dust, -1);
            }
        }
        if (m.Parked)
        {
            _wagonSmoke -= dt;
            if (_wagonSmoke <= 0)
            {
                _wagonSmoke = 0.55f;
                Parts.Smoke(m.ChimneyTop, snowy || _s.Weather != Weather.Sunny ? 0.8f : 0.45f);
            }
        }
    }

    /// <summary>Finds the lights near the farmer that keep night monsters off: placed lamps, torches and fires, and lit windows.</summary>
    void ScanLights()
    {
        _safeLights.Clear();
        var w = _s.Outdoors;
        int cx = (int)MathF.Floor(_player.Pos.X / 16);
        int x0 = Math.Max(w.MinX, cx - 40), x1 = Math.Min(w.Width - 1, cx + 40);
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = x0; x <= x1; x++)
            {
                var o = w.ObjectAt(x, y);
                if (o.Type != ObjType.Placed || o.Item == null || !ItemDb.Exists(o.Item)) continue;
                int light = ItemDb.Get(o.Item).Place?.Light ?? 0;
                if (light > 0) _safeLights.Add((new Vector2(x * 16 + 8, y * 16 + 8), o.Item == Heirlooms.Lighthouse ? Heirlooms.LighthouseReach : light * 0.55f));
            }
        foreach (var b in w.Buildings)
            if (b.Kind is BuildingKind.Cabin or BuildingKind.House or BuildingKind.Greenhouse or BuildingKind.Workshop or BuildingKind.Treehouse or BuildingKind.HotSpring)
                _safeLights.Add((new Vector2((b.X + b.W / 2f) * 16, (b.Y + b.H) * 16), 52));
        if (StepLamp is { } step) _safeLights.Add((step, 76));
    }

    // ───────────────────────── Drawing helpers ─────────────────────────

    void CollectActors()
    {
        _actors.Clear();
        if (!Soaking) _actors.Add(_player);
        AddFarmerActors();
        AddCompanions();
        if (_s.World.IsDungeon) _actors.AddRange(_monsters);
        if (_s.World.IsShop)
        {
            _actors.AddRange(_shopFolk.All);
            if (_shopFolk.Tool is { } tool) _actors.Add(tool);
        }
        if (_s.World.IsHome) _actors.AddRange(_homeLife.All);
        if (_s.World.IsInterior) return;
        _actors.Add(_goat);
        if (_animalsOut) _actors.AddRange(_animals);
        _actors.AddRange(_monsters);
        if (_merchant is { Visible: true }) _actors.Add(_merchant);
        if (_witch != null && !_s.World.IsInterior) _actors.Add(_witch);
        AddWildActors();
        AddMarkActors();
        AddVillagerActors();
    }

    /// <summary>The farmer's own light: a warm torch held high, or just enough to see by in the dark.</summary>
    void AddSceneLights(Lights lights, Vector2 cam, float dark, float t)
    {
        _sceneDark = Math.Clamp(dark, 0, 1);
        AddTeleportLight(lights, cam);
        AddFallLights(lights, cam);
        if (!_s.World.IsInterior) _fireworks.AddLights(lights, cam);
        AddMarkLights(lights, cam, dark);
        AddStepLampLight(lights, cam, dark, t);
        AddMonsterLights(lights, cam, dark, t);
        AddMagicLights(lights, cam);
        AddHostileLights(lights, cam, t);
        AddSpinLights(lights, cam);
        AddPowerLights(lights, cam);
        AddHeirloomLights(lights, cam, dark);
        var p = _player.Pos - cam - new Vector2(0, 14 + _player.Z);
        if (_player.TorchShown || _s.SelectedItem?.Id == "torch")
        {
            float flicker = 1 + 0.06f * MathF.Sin(t * 13) + 0.04f * MathF.Sin(t * 29 + 1);
            var at = _player.TorchShown ? _player.TorchFlame - cam : p + new Vector2(_player.Dir == 2 ? -6 : 6, -4);
            // Only as strong as the dark needs: at dusk and dawn a soft warm glow, never a pale wash.
            float k = Math.Clamp(dark * 1.15f, 0.2f, 1) * (1 - (_player.Doorway?.Depth ?? 0));
            lights.Add(at, 96 * flicker * (1 + _s.PerkBonus(Boost.NightSight)), new Color(255, 186, 110) * k, 0.22f * dark, 18);
        }
        else if (dark > 0.2f && _s.Gear(Boost.NightSight) > 0)
        {
            // The Owl-Eye Hood: a cool, clear light to see by, wide as a lantern's, with no glare.
            lights.Add(p, 70 + 50 * dark, new Color(196, 214, 255) * (0.8f * dark), 0.12f * dark);
        }
        else if (dark > 0.2f)
        {
            lights.Add(p, 40 + 14 * dark, new Color(170, 160, 200) * (0.45f * dark));
        }
        if (!_s.World.IsInterior) _merchant?.AddLights(lights, cam, dark);
    }

    // ───────────────────────── Events ─────────────────────────

    void HandleEvents()
    {
        if (_ev.Count == 0) return;
        Achievements.Observe(_s, _ev);
        var pal = Sprites.Pal[(int)_s.Clock.Season];
        foreach (var e in _ev)
        {
            var at = e.X == 0 && e.Y == 0 ? _eventOrigin : new Vector2(e.X * 16 + 8, e.Y * 16 + 10);
            switch (e.Kind)
            {
                case Fx.Tread:
                    Sfx("till", 0.45f, 0.12f);
                    Parts.Burst(at, Hex(0x6FA64A), 10, 34, 44, 2);
                    Parts.Leaves(at + new Vector2(0, 10), Hex(0x86C25A), 3);
                    break;
                case Fx.Till:
                    Sfx("till", 0.9f, 0.08f);
                    Parts.Crumbs(at, Hex(0x7A5234), 9);
                    Parts.Crumbs(at, Hex(0x4E3220), 4);
                    break;
                case Fx.Water:
                    Sfx("water", 0.7f, 0.1f);
                    Parts.Splash(at, 8);
                    break;
                case Fx.Chop:
                    Sfx("chop", 1, 0.08f);
                    // Chips of pale fresh wood and dark bark fly from the cut.
                    Parts.Splinters(at - new Vector2(0, 8), Sprites.WoodHi, Sprites.Wood, 6);
                    Parts.Pebbles(at - new Vector2(0, 8), Sprites.WoodDark, 2, 35, 50);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    break;
                case Fx.TreeFall:
                    Sfx("treefall");
                    int felled = e.Amount & 0xFF, kindOf = e.Amount >> 8;
                    var leaf = felled == (int)ObjType.Birch ? kindOf >= WorldGen.CherryVariant ? new Color(244, 166, 192) : pal.Leaf
                        : felled == (int)ObjType.Oak && kindOf >= WorldGen.WillowVariant ? new Color(141, 184, 74)
                        : felled == (int)ObjType.Oak && kindOf >= WorldGen.MapleVariant ? new Color(200, 70, 58) : pal.Pine;
                    Parts.Leaves(at - new Vector2(0, 26), pal.Snow ? Sprites.Snow : leaf, 20);
                    Parts.Splinters(at, Sprites.WoodHi, Sprites.WoodDark, 12, 55, 70);
                    StartTreeFall(e);
                    _shake = 0.3f;
                    break;
                case Fx.StumpBreak:
                    Sfx("rockbreak", 0.6f, 0.1f);
                    Parts.Splinters(at, Sprites.WoodLight, Sprites.WoodDark, 12, 50, 65);
                    Parts.Crumbs(at, Hex(0x5A3A22), 6);
                    BreakApart(Sprites.Stump[0], e.X, e.Y, 2, 2, 60);
                    break;
                case Fx.Mine:
                    Sfx("mine", 1, 0.08f);
                    // Little chips of stone fly off with each strike.
                    Parts.Pebbles(at - new Vector2(0, 4), Sprites.StoneLight, 6, 45, 60);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    break;
                case Fx.RockBreak:
                    Sfx("rockbreak", 1, 0.08f);
                    // The rock bursts into pebbles of its own stone, with a little dust.
                    Parts.Pebbles(at - new Vector2(0, 2), Sprites.Stone, e.Amount == 1 ? 20 : 12, 60, 80);
                    Parts.Pebbles(at - new Vector2(0, 2), Sprites.StoneDark, e.Amount == 1 ? 8 : 4, 50, 70);
                    Parts.Puff(at - new Vector2(0, 4), e.Amount == 1 ? 3 : 2, 6, new Color(215, 210, 200), 20, vary: true);
                    if (e.Amount == 1) _shake = 0.2f;
                    int season = (int)_s.Clock.Season;
                    if ((e.Amount & 0xFF) == 1) BreakApart(Sprites.Boulder[season], e.X, e.Y, 3, 2, 110);
                    else BreakApart(Sprites.Rock[season][(e.Amount >> 8) % 3], e.X, e.Y, 2, 2, 80);
                    break;
                case Fx.Ore:
                    Sfx("rockbreak", 1, 0.08f);
                    Sfx("coin", 0.35f, 0.2f);
                    Parts.Pebbles(at - new Vector2(0, 2), Sprites.Stone, 12, 60, 80);
                    Parts.Pebbles(at - new Vector2(0, 2), new Color(230, 180, 90), 5, 50, 80);
                    Parts.Puff(at - new Vector2(0, 4), 2, 6, new Color(215, 210, 200), 20, vary: true);
                    Parts.Sparkle(at - new Vector2(0, 8), new Color(255, 240, 200), 4);
                    if (e.ItemId != null && Sprites.OreRock.TryGetValue(e.ItemId, out var oreLook)) BreakApart(oreLook[0], e.X, e.Y, 2, 2, 80);
                    break;
                case Fx.Cut:
                    Sfx("cut", 0.8f, 0.12f);
                    // Cut blades of grass tumble away.
                    Parts.Splinters(at - new Vector2(0, 2), pal.GrassLight, pal.Grass, 8, 35, 45);
                    break;
                case Fx.Plant:
                    CrouchFor(e);
                    Sfx("plant", 0.8f, 0.1f);
                    Parts.Crumbs(at, Hex(0x7A5234), 4);
                    break;
                case Fx.Harvest:
                    CrouchFor(e, 0.42f);
                    // Pulled up out of the earth: a puff of soil and a few bits of leaf.
                    Parts.Crumbs(at + new Vector2(0, 2), Hex(0x7A5234), 7);
                    Parts.Splinters(at - new Vector2(0, 2), Hex(0x86C25A), Hex(0x4E8A34), 3, 30, 45);
                    Sfx("harvest");
                    Pop(e, at);
                    break;
                case Fx.Pickup:
                case Fx.Collect:
                    if (e.ItemId == "honey") _player.Reach(); // up on tiptoe into the hive
                    else if (e.Kind == Fx.Pickup) CrouchFor(e);
                    Sfx("pickup", 0.8f, 0.1f);
                    Pop(e, at);
                    break;
                case Fx.Refill:
                    Sfx("refill");
                    if (_s.World.GroundAt(e.X, e.Y) == Ground.Water)
                    {
                        // Kneeling at the edge and scooping: a bigger splash and drips off the can.
                        CrouchFor(e, 0.55f);
                        SfxAt("splash", at, 0.35f);
                        Parts.Splash(at, 16);
                        Parts.Splash(_player.Pos + Player.DirOffset(_player.Dir).ToVector2() * 6, 5);
                    }
                    else Parts.Splash(at - new Vector2(0, 10), 10); // up from the well's bucket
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
                    if (e.ItemId == null) Sfx("eat");
                    else if (e.ItemId == "beer") Drank(e.ItemId);
                    else StartEating(e.ItemId);
                    if (e.Amount > 0) Sfx("heal", 0.5f);
                    if (e.Text != null) _hud.Notice(e.Text, 2.2f);
                    break;
                case Fx.Loot:
                    // What a beaten monster leaves: coins from a gnome, or something that flies into the bag.
                    if (e.ItemId == null)
                    {
                        Sfx("coin", 0.7f, 0.1f);
                        Parts.Sparkle(at, Gfx.Gold, 5);
                        if (e.Text != null) _hud.Info(e.Text);
                    }
                    else
                    {
                        Sfx("pickup", 0.6f, 0.1f);
                        Pop(e, at);
                    }
                    break;
                case Fx.Buy:
                    Sfx("coin");
                    if (e.ItemId != null && ItemDb.Get(e.ItemId).Kind is not (ItemKind.Clothing or ItemKind.Animal)) _hud.Pickup(e.ItemId, e.Amount);
                    else if (e.Text != null) _hud.Notice(e.Text, 3);
                    SyncAnimals();
                    break;
                case Fx.Pet:
                    Sfx("pet");
                    Sfx(e.Amount switch { 1 => "cluck", 2 => "baa", 3 => "moo", _ => "bleat" }, 0.6f, 0.05f);
                    Parts.Hearts(_petPos - new Vector2(0, 16), 3);
                    if (e.Text != null) _hud.Notice(e.Text, 2.2f);
                    break;
                case Fx.Place when e.ItemId == Bait.Rack && e.Text != null:
                    // A fish hung up on the drying rack.
                    Sfx("hang", 0.8f, 0.1f);
                    _player.Reach();
                    Parts.Burst(at - new Vector2(0, 10), new Color(200, 225, 240), 4, 20, 20, 1);
                    _hud.Notice(e.Text, 2.5f);
                    break;
                case Fx.Place:
                    Sfx("place", 0.8f, 0.1f);
                    Parts.Burst(at, Hex(0xB89A72), 5, 25, 25, 1);
                    _lightScan = 0;
                    break;
                case Fx.Remove:
                    Sfx("remove", 0.8f, 0.1f);
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, 1);
                    _lightScan = 0;
                    break;
                case Fx.Gate:
                    Sfx("gate", 0.7f, 0.08f);
                    break;
                case Fx.Spray:
                    StartSpray(e);
                    break;
                case Fx.Stow:
                    Sfx("pickup", 0.6f);
                    if (e.Text != null) _hud.Notice(e.Text, 5f);
                    _hud.BumpTorch();
                    break;
                case Fx.Stoke:
                    // Ore and coal into the fire.
                    SfxAt("rockbreak", at, 0.3f);
                    Sfx("fire", 0.45f, 0.08f);
                    Parts.Puff(at - new Vector2(0, 2), 5, 5, new Color(120, 110, 108), 16, vary: true);
                    Parts.Sparkle(at - new Vector2(0, 2), new Color(255, 170, 70), 6);
                    if (e.Text != null) _hud.Notice(e.Text, 2.4f);
                    else if (_mode != Mode.Furnace && e.ItemId != null) _hud.Notice($"{ItemDb.Get(e.ItemId).Name}: into the furnace.", 1.8f);
                    break;
                case Fx.Craft:
                    Sfx("craft");
                    // Cooked over a campfire: the farmer crouches by it with the food on a skewer, smoke rising.
                    if (e.ItemId != null && RecipeDb.All.FirstOrDefault(r => r.Output == e.ItemId)?.Station == Station.Campfire)
                    {
                        _player.Cook();
                        var over = _player.Pos + Player.DirOffset(_player.Dir).ToVector2() * 15 - new Vector2(0, 8);
                        Parts.Puff(over, 4, 4, new Color(170, 160, 150), 12, vary: true);
                        Parts.Sparkle(over, new Color(255, 190, 90), 4);
                    }
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, e.Amount);
                    if (e.ItemId != null && Summons.IsSummon(e.ItemId)) SummonMade(e.ItemId);
                    break;
                case Fx.Build:
                    Sfx("build");
                    Parts.Burst(at, Hex(0xC9A46A), 24, 70, 60, 2);
                    Parts.Sparkle(at - new Vector2(0, 30), Gfx.Gold, 8);
                    if (e.Text != null) _hud.Notice(e.Text, 3);
                    break;
                case Fx.Catch:
                    if (e.Text != null) _hud.Notice(e.Text, 2.5f);
                    Parts.Splash(at, 12);
                    if (e.ItemId != null)
                    {
                        // A rod's catch flies out of the water on its own; anything else pops up.
                        if (_fishing.State != FishingGame.Stage.Landing) Parts.ItemPop(at - new Vector2(0, 6), e.ItemId);
                        _hud.Pickup(e.ItemId, 1);
                    }
                    break;
                case Fx.Snowman:
                    Sfx("pet", 0.7f, 0.1f);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    Parts.Burst(at - new Vector2(0, 14), Sprites.Snow, 6, 25, 30, 1);
                    if (e.Text != null) _hud.Notice(e.Text, 3);
                    break;
                case Fx.Bloom:
                    Parts.Burst(at, new Color(120, 220, 110), 6, 25, 50, 1);
                    for (int i = 0; i < 4; i++) Parts.Mote(at + new Vector2(_rng.Next(11) - 5, 0), new Color(190, 255, 150), true);
                    break;
                case Fx.Twinkle when e.ItemId is Heirlooms.Moon or Heirlooms.Whistle:
                    Sfx(e.ItemId == Heirlooms.Whistle ? "badgerwhistle" : _s.MoonShines ? "moonup" : "moondown", 0.6f);
                    Parts.Sparkle(_player.Pos - new Vector2(0, 16), e.ItemId == Heirlooms.Moon ? new Color(255, 244, 190) : new Color(230, 220, 200), 5);
                    if (e.ItemId == Heirlooms.Whistle) _player.Reach(0.55f);
                    if (e.Text != null) _hud.Notice(e.Text, 3.2f);
                    break;
                case Fx.Mill:
                    Sfx("mill", 0.6f, 0.05f);
                    Parts.Puff(at, 6, 8, new Color(238, 226, 196), 20, vary: true);
                    if (e.Text != null) _hud.Notice(e.Text, 3.5f);
                    break;
                case Fx.Soak:
                    StartSoak(e);
                    break;
                case Fx.Twinkle when e.ItemId != null && Furnishings.Talks(e.ItemId):
                    // Something that stands about, tried out: the chimes, the piano, the gnome's opinion.
                    Sfx(e.ItemId switch { "wind_chimes" => "windchimes", "piano" => "pianobars", "grandfather_clock" => "chime", "teddy_bear" => "pet", _ => "select" }, 0.55f);
                    if (e.ItemId is "wind_chimes" or "piano") Parts.Sparkle(at - new Vector2(0, 14), new Color(255, 236, 170), 4);
                    if (!string.IsNullOrEmpty(e.Text)) _hud.Notice(e.Text, 4.5f);
                    break;
                case Fx.Twinkle when e.ItemId == Heirlooms.Fiddle:
                    Sfx("sparkle", 0.6f);
                    Parts.Hearts(_player.Pos - new Vector2(0, 22), 5);
                    Parts.Sparkle(_player.Pos - new Vector2(0, 14), new Color(255, 224, 150), 12);
                    if (e.Text != null) _hud.Notice(e.Text, 4.5f);
                    break;
                case Fx.Twinkle:
                    Sfx("coin", 0.4f, 0.2f);
                    Parts.Sparkle(at - new Vector2(0, 24), new Color(255, 230, 150), 6);
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, e.Amount);
                    if (e.Text != null) _hud.Notice(e.Text, 3.5f);
                    break;
                case Fx.Keepsake when e.ItemId == ShopGrowth.MusicBox:
                    WindMusicBox(e.X, e.Y);
                    break;
                case Fx.Keepsake when e.ItemId == ShopGrowth.Telescope:
                    Sfx("lens", 0.6f);
                    _player.Reach(0.5f);
                    if (e.Text != null) _hud.Notice(e.Text, 4.5f);
                    break;
                case Fx.Keepsake:
                    // Something a friend gave: the bell rings, Bertha bubbles, the rest just makes you smile.
                    Sfx(e.ItemId switch { "hand_bell" => "clearbell", "old_bertha" => "bubble", "hunters_knife" or "wyns_sword" => "swordraise", "first_page" => "page", "half_a_tune" => "fiddle", "first_lens" => "chime", _ => "select" }, 0.5f);
                    Parts.Hearts(at - new Vector2(0, 6), 1);
                    if (e.Text != null) _hud.Notice(e.Text, 4.5f);
                    break;
                case Fx.Talk:
                    Parts.Hearts(_eventOrigin, 1);
                    break;
                case Fx.Sell:
                    Sfx("coin");
                    if (e.Text != null) _hud.Info(e.Text);
                    break;
                case Fx.Land:
                    Sfx("build");
                    Sfx("coin", 0.6f);
                    if (e.Text != null) _hud.Notice(e.Text, 3.5f);
                    Parts.Sparkle(new Vector2((e.X + 0.5f) * 16, (e.Y + 0.5f) * 16), Gfx.Gold, 10);
                    break;
                case Fx.Wear:
                    Sfx("wear", 0.8f);
                    _player.Look = _s.Look;
                    break;
                case Fx.Xp:
                    _hud.XpOrbs(e.Amount, ToScreen(at - new Vector2(0, 8)));
                    break;
                case Fx.LevelUp when _fall is { } falling:
                    falling.Loot.Add(e);   // it has a ribbon of its own: after this one
                    break;
                case Fx.LevelUp:
                    _levelUp.Start(e.Amount, _s.SkillPoints);
                    if (_s.PowersKnown.Count == 0) _sparkHint = 5;   // (once the show is over)
                    _hud.SnapGold(_s.Gold);
                    break;
            }
        }
        _ev.Clear();
        CheckAchievements();
    }

    void Pop(GameEvent e, Vector2 at)
    {
        if (e.ItemId == null) return;
        if (e.Kind == Fx.Pickup) Bits(e.ItemId, at);
        for (int i = 0; i < Math.Min(e.Amount, 4); i++) Parts.ItemPop(at - new Vector2(0, 6), e.ItemId);
        _hud.Pickup(e.ItemId, e.Amount);
        // Once it reaches the farmer, the item flies on down into its slot.
        _hud.FlyIn(e.ItemId, ToScreen(_player.Pos - new Vector2(0, 14)), 0.55f);
    }

    /// <summary>A few bits of whatever was picked up: chips of stone, splinters of wood, leaves off forage.</summary>
    void Bits(string id, Vector2 at)
    {
        var from = at - new Vector2(0, 3);
        if (id.Contains("stone") || id.Contains("ore") || id.Contains("coal") || id.Contains("crystal") || id.Contains("flint"))
            Parts.Pebbles(from, Sprites.Stone, 4, 28, 40);
        else if (id.Contains("wood") || id.Contains("branch") || id.Contains("stick") || id.Contains("log") || id.Contains("acorn") || id.Contains("cone"))
            Parts.Splinters(from, Hex(0xA9784A), Hex(0x6B4426), 4, 26, 38);
        else if (id.Contains("fiber") || id.Contains("leek") || id.Contains("herb") || id.Contains("grass") || id.Contains("weed") || id.Contains("mushroom") || id.Contains("berry") || id.Contains("flower"))
            Parts.Splinters(from, Hex(0x86C25A), Hex(0x4E8A34), 4, 24, 36);
        else Parts.Crumbs(from, Hex(0x8A6A48), 3);
    }

    /// <summary>Where a spot in the world is on the screen.</summary>
    Vector2 ToScreen(Vector2 world) => WorldShader.Closer((world - BaseCam) * RoomZoom);

    /// <summary>Crouches toward a tile the farmer just picked from or planted in.</summary>
    void CrouchFor(GameEvent e, float seconds = 0.32f)
    {
        var t = new Point(e.X, e.Y);
        if (Reach(t, _player.Tile) > GameState.Reach + 1) return;
        _player.FaceTile(t);
        _player.Crouch(seconds);
    }

    // ───────────────────────── Smoke, sparkles and sounds ─────────────────────────

    void UpdateAmbientFx(float dt, float hour)
    {
        var w = _s.World;
        bool inside = w.IsInterior;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;

        // Chimney smoke, fire on torches and campfires, and leaves on the wind (PlayScene.Nature.cs).
        UpdateNature(dt);

        // Ripe crops twinkle so they are easy to spot.
        _sparkleTimer -= dt;
        if (_sparkleTimer <= 0 && !inside)
        {
            _sparkleTimer = 0.3f;
            var cam = BaseCam;
            int x0 = Math.Max(w.MinX, (int)MathF.Floor(cam.X / 16)), x1 = Math.Min(w.Width - 1, (int)MathF.Floor((cam.X + vw) / 16));
            int y0 = Math.Max(0, (int)(cam.Y / 16)), y1 = Math.Min(w.Height - 1, (int)((cam.Y + vh) / 16));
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

        UpdateSoundscape(dt, hour);
        UpdateWildlife(dt, hour);
        UpdateSprinklers(dt);

        // The animals talk among themselves.
        _animalCall -= dt;
        if (_animalCall <= 0)
        {
            _animalCall = 6 + (float)_rng.NextDouble() * 10;
            if (!inside && _animalsOut && _animals.Count > 0)
            {
                var a = _animals[_rng.Next(_animals.Count)];
                string call = a.Data.Kind switch { AnimalKind.Chicken => "cluck", AnimalKind.Sheep => "baa", _ => "moo" };
                float v = NearPlayer(a.Pos, 0.4f);
                if (v > 0.01f) Sfx(call, v, 0.08f);
            }
        }

        // Fires crackle when you stand close.
        _fireTimer -= dt;
        if (_fireTimer <= 0)
        {
            _fireTimer = 1.1f + (float)_rng.NextDouble() * 0.8f;
            float best = 0;
            var me = _player.Tile;
            for (int y = me.Y - 5; y <= me.Y + 5; y++)
                for (int x = me.X - 5; x <= me.X + 5; x++)
                {
                    if (!w.InBounds(x, y) || w.ObjectAt(x, y) is not { Type: ObjType.Placed, Item: "campfire" or "fireplace" or "torch" or "bread_oven" or "shop_forge" or "iron_stove" or "stove" } o) continue;
                    float d = Vector2.Distance(TileCenter(new Point(x, y)), _player.Pos);
                    float v = Math.Clamp(1 - d / 90f, 0, 1) * (o.Item == "torch" ? 0.4f : 1f);
                    best = Math.Max(best, v);
                }
            if (best > 0.02f) Sfx("fire", 0.35f * best, 0.15f);
        }

        if (_view.Backdrop.DragonArrived && !inside) Sfx("dragon", 0.5f);
    }

    /// <summary>For screenshots, --menu balloon[:KIND]: some of them in the background.</summary>
    int? _devBalloon;

    void UpdateAudio(float dt, float hour)
    {
        var season = _s.Clock.Season;
        bool inside = _s.World.IsInterior;
        bool asleep = _mode is Mode.Summary || _mode == Mode.FadeOut && _fade > 0.9f;
        bool ruins = _s.World.IsDungeon;
        _g.Audio.Echo = ruins;
        if (!Conversing) _tripAhead = null;
        var music = asleep ? null : new MusicContext(false, hour, season, _s.Weather == Weather.Rain, _s.Weather == Weather.Snow, inside, ruins, ruins && _s.World.Theme is Dungeons.CryptTheme)
        {
            Ahead = _tripAhead is { } off ? new MusicContext(false, hour, season, false, false, false) { Trip = off.Id } : ruins || inside ? null : RuinAhead(hour, season),
            Place = MusicPlace(), With = Company(), Trip = _mode == Mode.Heart ? _chapter?.Trip?.Id : InPhoto ? _photo?.Id : null,
        };
        float duck = _mode switch
        {
            Mode.FadeOut => 1 - _fade,
            Mode.FadeIn => 1 - _fade,
            Mode.Pause or Mode.Controls or Mode.Settings or Mode.Achievements or Mode.Skills => 0.5f,
            // (Softly under what's being said.)
            Mode.Heart => 0.6f,
            _ => 1,
        };
        if (_dead != null) duck *= _dead.MusicDuck;
        // In a chapter's picture there's only what's heard in the picture.
        bool away = asleep || InChapterPicture || InPhoto;
        bool rain = !away && !inside && _s.Weather == Weather.Rain;
        bool wind = !away && !inside && (_s.Weather == Weather.Snow || season == Season.Winter);
        bool crickets = !away && !inside && _s.Weather == Weather.Sunny && season is Season.Summer or Season.Spring && (hour >= 20 || hour < 5);
        AskLoops(hour, away);
        duck = BossMusic(dt, duck);
        duck *= MusicBoxTick(dt);
        duck *= FiddleHush(dt) * _musicHush;
        _g.Audio.Update(dt, music, rain, wind, crickets, duck);
        if (_g.Audio.TracksStarted != _tracksSeen)
        {
            _tracksSeen = _g.Audio.TracksStarted;
            if (_g.Audio.NowPlaying is { } song) _hud.SongStarted(song.Name);
        }
    }

    int _tracksSeen;

    /// <summary>Who the farmer's out with: for a walk, in one of her chapters, or at her table.</summary>
    string? Company()
    {
        var v = _mode == Mode.Heart ? _chapter?.With.Data : (_walk is { Waiting: false } along ? along.With.Data : null) ?? (_s.World.IsHome ? _homeLife.Her?.Data : null);
        return Courting.IsOne(v) && v!.Bond.Hurt == 0 ? v.Folk : null;
    }

    /// <summary>What sort of place it is, for the music.</summary>
    string MusicPlace()
    {
        if (_s.World.IsShop) return "shop";
        if (_s.World.IsInterior) return "home";
        var l = _s.Outdoors.Layout;
        var (x, y) = (_player.Tile.X, _player.Tile.Y);
        foreach (var v in l.Villages)
            if (v.Houses.Count > 1 && Math.Abs(x - v.X) < 22) return "village";
        if (l.Owns(x, y)) return "farm";
        return l.BiomeAt(x) switch
        {
            Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood => "woods",
            Biome.Lakeland or Biome.Marsh => "water",
            Biome.Highlands or Biome.Quarry => "high",
            Biome.Flowerfield or Biome.BlossomGrove => "flowers",
            _ => "meadow",
        };
    }

    /// <summary>What music will be wanted if the farmer goes into the castle or crypt they're close to (within half a minute's walk), if there is one.</summary>
    MusicContext? RuinAhead(float hour, Season season)
    {
        const int Near = 60;
        Building? ruin = null;
        float best = Near;
        foreach (var b in _s.World.Buildings)
        {
            if (!Dungeons.IsDungeon(b.Kind)) continue;
            float d = Math.Abs(b.X + b.W / 2f - _player.Tile.X);
            if (d >= best) continue;
            best = d;
            ruin = b;
        }
        return ruin == null ? null : new MusicContext(false, hour, season, false, false, true, true, ruin.Kind == BuildingKind.Crypt);
    }

    float NearPlayer(Vector2 at, float volume)
    {
        float d = Vector2.Distance(at, _player.Pos);
        return volume * Math.Clamp(1 - (d - 60) / 200, 0, 1);
    }
}
