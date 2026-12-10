using Highmeadow.Art;
using Highmeadow.Audio;
using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>Everything alive around the farmer: animals, slimes, the merchant, and the sounds and sparkles of the valley.</summary>
public sealed partial class PlayScene
{
    readonly List<FarmAnimal> _animals = new();
    readonly Dictionary<int, Building> _homes = new();
    bool _animalsOut;
    readonly List<Slime> _slimes = new();
    float _slimeTimer = 4;
    MerchantVisit? _merchantVisit;
    MerchantActor? _merchant;
    bool _merchantWasVisible;
    Vector2 _petPos;

    // Light sources that keep slimes away, refreshed every half second.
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
                if (_homes.TryGetValue(a.Data.Home, out var home)) a.Update(dt, outdoors, home);

        // The travelling merchant.
        var m = SyncMerchant();
        if (m != null)
        {
            m.Update(dt, _s.Clock.SmoothHour * 60);
            if (m.Visible && !_merchantWasVisible && !inside) Sfx("horse", NearPlayer(m.WagonPos, 0.5f));
            _merchantWasVisible = m.Visible;
            if (m.Visible && !inside) MerchantFx(m, dt);
        }

        UpdateVillagers(dt, minutes, inside);
        UpdateSlimes(dt, minutes, inside);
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

    bool SlimeTime(int minutes) => _g.Settings.NightCreatures && (minutes >= 21 * 60 || minutes < 5 * 60);

    void UpdateSlimes(float dt, int minutes, bool inside)
    {
        var w = _s.Outdoors;
        _lightScan -= dt;
        if (_lightScan <= 0)
        {
            _lightScan = 0.5f;
            ScanLights();
        }
        bool avoid(Vector2 p) => _safeLights.Any(l => Vector2.DistanceSquared(p, l.Pos) < l.Radius * l.Radius);

        if (!SlimeTime(minutes) || !_g.Settings.NightCreatures)
            foreach (var sl in _slimes) sl.Leaving = true;
        else if (!inside && _mode == Mode.Playing)
        {
            _slimeTimer -= dt;
            int alive = _slimes.Count(sl => !sl.Dead && !sl.Leaving);
            int most = Math.Min(7, 3 + _s.Clock.TotalDays / 10);
            if (_slimeTimer <= 0 && alive < most)
            {
                _slimeTimer = 5 + (float)_rng.NextDouble() * 8;
                TrySpawnSlime(w, avoid);
            }
        }

        if (!inside)
        {
            var feet = _player.Pos;
            foreach (var sl in _slimes)
            {
                sl.Update(dt, w, feet, avoid);
                if (sl.Dead || sl.Leaving || _mode != Mode.Playing) continue;
                // Jumping over a slime is a fine way to dodge it.
                if (_player.HurtFlash <= 0 && _player.Z < 7 && Vector2.Distance(sl.Pos, feet) < 11) HurtBy(sl);
            }
        }
        _slimes.RemoveAll(sl => sl.Gone);
    }

    void TrySpawnSlime(World w, Func<Vector2, bool> avoid)
    {
        for (int i = 0; i < 12; i++)
        {
            float side = _rng.Next(2) == 0 ? -1 : 1;
            float x = _player.Pos.X + side * (HighmeadowGame.ViewW / 2f + 20 + _rng.Next(60));
            int ty = w.Horizon + 1 + _rng.Next(w.Height - w.Horizon - 2);
            int tx = (int)(x / 16);
            var p = new Vector2(tx * 16 + 8, ty * 16 + 10);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff || avoid(p)) continue;
            int hp = 3 + (_s.Clock.Year - 1) * 2 + _rng.Next(2);
            _slimes.Add(new Slime(p, hp, _rng.Next()));
            return;
        }
    }

    void HurtBy(Slime sl)
    {
        _s.Hurt(6);
        _player.HurtFlash = 1.1f;
        var away = _player.Pos - sl.Pos;
        if (away.LengthSquared() < 0.01f) away = new Vector2(0, 1);
        away.Normalize();
        _knock = away * 150;
        sl.Knock(_player.Pos, 60);
        _shake = Math.Max(_shake, 0.15f);
        Sfx("hurt", 0.7f, 0.08f);
        Sfx("slime", 0.6f, 0.1f);
        if (_s.SlimesDefeated == 0 && _s.Inventory.Count("wooden_sword") + _s.Inventory.Count("copper_sword") == 0)
            _hud.Notice("Ouch! Slimes come out at night. Torches keep them away, and a sword sends them packing.", 4.5f);
        if (_s.Energy <= 0) StartSleep(passedOut: true);
    }

    /// <summary>Finds the lights near the farmer: placed lamps and fires, lit windows, and a torch in hand.</summary>
    void ScanLights()
    {
        _safeLights.Clear();
        var w = _s.Outdoors;
        int cx = (int)(_player.Pos.X / 16);
        int x0 = Math.Max(0, cx - 40), x1 = Math.Min(w.Width - 1, cx + 40);
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = x0; x <= x1; x++)
            {
                var o = w.ObjectAt(x, y);
                if (o.Type != ObjType.Placed || o.Item == null || !ItemDb.Exists(o.Item)) continue;
                int light = ItemDb.Get(o.Item).Place?.Light ?? 0;
                if (light > 0) _safeLights.Add((new Vector2(x * 16 + 8, y * 16 + 8), light * 0.55f));
            }
        foreach (var b in w.Buildings)
            if (b.Kind is BuildingKind.Cabin or BuildingKind.House)
                _safeLights.Add((new Vector2((b.X + b.W / 2f) * 16, (b.Y + b.H) * 16), 52));
        if (!_s.World.IsInterior && (_player.TorchLit || _s.SelectedItem?.Id == "torch")) _safeLights.Add((_player.Pos, 56));
    }

    // ───────────────────────── Drawing helpers ─────────────────────────

    void CollectActors()
    {
        _actors.Clear();
        _actors.Add(_player);
        if (_s.World.IsInterior) return;
        _actors.Add(_goat);
        if (_animalsOut) _actors.AddRange(_animals);
        _actors.AddRange(_slimes);
        if (_merchant is { Visible: true }) _actors.Add(_merchant);
        AddWildActors();
        AddVillagerActors();
    }

    /// <summary>The farmer's own light: a warm torch held high, or just enough to see by in the dark.</summary>
    void AddSceneLights(Lights lights, Vector2 cam, float dark, float t)
    {
        AddTeleportLight(lights, cam);
        var p = _player.Pos - cam - new Vector2(0, 14 + _player.Z);
        if (_player.TorchShown || _s.SelectedItem?.Id == "torch")
        {
            float flicker = 1 + 0.06f * MathF.Sin(t * 13) + 0.04f * MathF.Sin(t * 29 + 1);
            var at = _player.TorchShown ? _player.TorchFlame - cam : p + new Vector2(_player.Dir == 2 ? -6 : 6, -4);
            lights.Add(at, 118 * flicker, new Color(255, 186, 110), 0.75f * Math.Max(dark, 0.3f));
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
                case Fx.Ore:
                    Sfx("rockbreak", 1, 0.08f);
                    Sfx("coin", 0.35f, 0.2f);
                    Parts.Burst(at, Sprites.Stone, 12, 55, 60, 2);
                    Parts.Sparkle(at - new Vector2(0, 8), new Color(255, 240, 200), 4);
                    break;
                case Fx.Cut:
                    Sfx("cut", 0.8f, 0.12f);
                    Parts.Burst(at - new Vector2(0, 2), pal.GrassLight, 7, 35, 35, 1);
                    break;
                case Fx.Plant:
                    CrouchFor(e);
                    Sfx("plant", 0.8f, 0.1f);
                    Parts.Burst(at, Hex(0x7A5234), 3, 15, 20, 1);
                    break;
                case Fx.Harvest:
                    CrouchFor(e);
                    Sfx("harvest");
                    Pop(e, at);
                    break;
                case Fx.Pickup:
                case Fx.Collect:
                    if (e.Kind == Fx.Pickup) CrouchFor(e);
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
                    Sfx("eat");
                    if (e.Text != null) _hud.Notice(e.Text, 2.2f);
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
                case Fx.Craft:
                    Sfx("craft");
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, e.Amount);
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
                        Parts.ItemPop(at - new Vector2(0, 6), e.ItemId);
                        _hud.Pickup(e.ItemId, 1);
                    }
                    break;
                case Fx.Snowman:
                    Sfx("pet", 0.7f, 0.1f);
                    _view.Renderer.Shake(_s.World, e.X, e.Y);
                    Parts.Burst(at - new Vector2(0, 14), Sprites.Snow, 6, 25, 30, 1);
                    if (e.Text != null) _hud.Notice(e.Text, 3);
                    break;
                case Fx.Twinkle:
                    Sfx("coin", 0.4f, 0.2f);
                    Parts.Sparkle(at - new Vector2(0, 24), new Color(255, 230, 150), 6);
                    if (e.ItemId != null) _hud.Pickup(e.ItemId, e.Amount);
                    if (e.Text != null) _hud.Notice(e.Text, 3.5f);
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
            }
        }
        _ev.Clear();
        CheckAchievements();
    }

    void Pop(GameEvent e, Vector2 at)
    {
        if (e.ItemId == null) return;
        for (int i = 0; i < Math.Min(e.Amount, 4); i++) Parts.ItemPop(at - new Vector2(0, 6), e.ItemId);
        _hud.Pickup(e.ItemId, e.Amount);
        // Once it reaches the farmer, the item flies on down into its slot.
        _hud.FlyIn(e.ItemId, ToScreen(_player.Pos - new Vector2(0, 14)), 0.55f);
    }

    /// <summary>Where a spot in the world is on the screen.</summary>
    Vector2 ToScreen(Vector2 world) => (world - BaseCam) * RoomZoom;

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

        if (!inside)
        {
            // Smoke curls from the chimneys, thicker on cold mornings and evenings.
            _smokeTimer -= dt;
            if (_smokeTimer <= 0)
            {
                _smokeTimer = 0.45f;
                bool cosy = hour < 9 || hour > 17 || _s.Clock.Season == Season.Winter || _s.Weather != Weather.Sunny;
                foreach (var b in w.Buildings)
                {
                    if (b.Kind == BuildingKind.Cabin)
                        Parts.Smoke(new Vector2(b.X * 16 + 49, (b.Y + b.H) * 16 - 59), cosy ? 1f : 0.5f);
                    else if (b.Kind == BuildingKind.House)
                        Parts.Smoke(new Vector2(b.X * 16 + 46, (b.Y + b.H) * 16 - 67), cosy ? 0.9f : 0.4f);
                    else if (b.Kind == BuildingKind.VillagerHouse && Math.Abs(b.X * 16 - _player.Pos.X) < 500)
                        Parts.Smoke(new Vector2(b.X * 16 + 46, (b.Y + b.H) * 16 - 60), cosy ? 0.9f : 0.4f);
                }
            }
        }

        // Ripe crops twinkle so they are easy to spot.
        _sparkleTimer -= dt;
        if (_sparkleTimer <= 0 && !inside)
        {
            _sparkleTimer = 0.3f;
            var cam = BaseCam;
            int x0 = Math.Max(0, (int)(cam.X / 16)), x1 = Math.Min(w.Width - 1, (int)((cam.X + vw) / 16));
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
                    if (!w.InBounds(x, y) || w.ObjectAt(x, y) is not { Type: ObjType.Placed, Item: "campfire" or "fireplace" or "torch" } o) continue;
                    float d = Vector2.Distance(TileCenter(new Point(x, y)), _player.Pos);
                    float v = Math.Clamp(1 - d / 90f, 0, 1) * (o.Item == "torch" ? 0.4f : 1f);
                    best = Math.Max(best, v);
                }
            if (best > 0.02f) Sfx("fire", 0.35f * best, 0.15f);
        }

        if (_view.Backdrop.DragonArrived && !inside) Sfx("dragon", 0.5f);
    }

    void UpdateAudio(float dt, float hour)
    {
        var season = _s.Clock.Season;
        bool inside = _s.World.IsInterior;
        bool asleep = _mode is Mode.Summary || _mode == Mode.FadeOut && _fade > 0.9f;
        var music = asleep ? null : new MusicContext(false, hour, season, _s.Weather == Weather.Rain, _s.Weather == Weather.Snow, inside);
        float duck = _mode switch
        {
            Mode.FadeOut => 1 - _fade,
            Mode.FadeIn => 1 - _fade,
            Mode.Pause or Mode.Controls or Mode.Settings or Mode.Achievements => 0.5f,
            _ => 1,
        };
        bool rain = !asleep && !inside && _s.Weather == Weather.Rain;
        bool wind = !asleep && !inside && (_s.Weather == Weather.Snow || season == Season.Winter);
        bool crickets = !asleep && !inside && _s.Weather == Weather.Sunny && season is Season.Summer or Season.Spring && (hour >= 20 || hour < 5);
        AskLoops(hour, asleep);
        _g.Audio.Update(dt, music, rain, wind, crickets, duck);
        if (_g.Audio.TracksStarted != _tracksSeen)
        {
            _tracksSeen = _g.Audio.TracksStarted;
            if (_g.Audio.NowPlaying is { } song) _hud.SongStarted(song.Name);
        }
    }

    int _tracksSeen;

    float NearPlayer(Vector2 at, float volume)
    {
        float d = Vector2.Distance(at, _player.Pos);
        return volume * Math.Clamp(1 - (d - 60) / 200, 0, 1);
    }
}
