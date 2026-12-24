using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The farmer's animals out in the world: the horse that comes when it's whistled for and is ridden, and the cats and dogs
/// at one's heels or about the door. (What they are and what they do for their farmer is in the core: <see cref="Steeds"/>, <see cref="Pets"/>.)
/// </summary>
public sealed partial class PlayScene
{
    StableMenu? _stablesMade;
    StableMenu StableWin => _stablesMade ??= new StableMenu();

    /// <summary>The farmer's horse where it's standing, with nobody on it; null while it's out with the herd, or being ridden.</summary>
    HorseActor? _horse;
    int _horseId;
    float _neighIn = -1, _ramRest;
    readonly HashSet<object> _rammed = new();
    readonly Dictionary<byte, HorseActor> _friendHorses = new();

    readonly List<PetActor> _pets = new();
    World? _petWorld;
    Pet? _stroked;
    float _strokedAgo = 9;
    bool _devGallop;
    readonly Dictionary<byte, (string Who, World Where, List<PetActor> Pets)> _friendPets = new();

    const string FirstRide = "horse_rides", FirstPet = "pet_strokes";

    void OpenStables(bool shop, Pet? pet = null)
    {
        StopFishing();
        StableWin.Open(_s, shop, pet?.Id);
        _mode = Mode.Stables;
        Sfx(shop ? "neigh" : "open", shop ? 0.35f : 0.45f);
    }

    // ───────────────────────── The horse ─────────────────────────

    /// <summary>A tap on Alt: off the horse, onto it if it's here, and otherwise a whistle. In a room it's the page with one's animals.</summary>
    void WhistleOrMount()
    {
        void No(string why)
        {
            _hud.Notice(why, 2.6f);
            Sfx("fail", 0.4f);
        }
        if (_player.OnHorse) { GetOffTheHorse(); return; }
        if (_player.Riding || _player.InAir || _player.Busy || Ambushed || Webbed || Soaking || _player.Doorway != null) return;
        // Indoors there's no whistling: it's the page with all of one's animals.
        if (_s.Steeds.Count + _s.Pets.Count > 0 && (_s.World.IsInterior || _s.Steeds.Count == 0)) { OpenStables(shop: false); return; }
        if (Steeds.Now(_s) is not { } steed)
        {
            No("You've no horse to whistle for. The horse stand has them, in the villages.");
            return;
        }
        if (_player.Swimming) { No($"{steed.Name} won't come in. Get back on the bank first."); return; }
        if (HorseInReach()) { GetOnTheHorse(); return; }
        StopFishing();
        if (MakingMusic) PutAway();
        if (_player.Sitting) _player.StandUp();
        if (_horse == null || _horseId != steed.Id) _horse = new HorseActor(steed.Coat, steed.Barding, _player.Pos + new Vector2(_player.Dir == 2 ? 900 : -900, 0), left: false);
        _horseId = steed.Id;
        _horse.Come(_player.Pos, HighmeadowGame.ViewW / 2f + 46);
        Sfx("fingers", 0.55f, 0.04f);
        _neighIn = 0.7f;
    }

    bool HorseInReach() => _horse is { } h && !_s.World.IsInterior && (h.Near(_player.Pos, 20) || !_player.Swimming && h.Near(TileCenter(_target), 8));

    void GetOnTheHorse()
    {
        if (_horse is not { } h || Steeds.Now(_s) is not { } steed || _player.InAir || _player.Swimming || _player.Busy || _player.Riding) return;
        StopFishing();
        if (MakingMusic) PutAway();
        if (_player.Sitting) _player.StandUp();
        // Up on it where it stands, unless that's no place for a farmer.
        var t = TileAt(h.Pos);
        int dir = _player.Dir;
        if (StandsClear(t.X, t.Y) && Vector2.Distance(h.Pos, _player.Pos) < 44) _player.PlaceAtPixel(h.Pos, h.FacesLeft ? 2 : 3);
        else _player.Dir = dir;
        _player.GetOnHorse(steed.Coat, steed.Barding);
        _horse = null;
        _useLocked = _interactUsed = true;
        Sfx("saddle", 0.5f, 0.05f);
        Parts.Puff(_player.Pos, 4, 6, new Color(225, 215, 195), 16, vary: true);
        if (_s.Counter(FirstRide) == 0) _hud.Notice($"Up you go! Shift is a gallop, Space jumps. Alt takes you down again, and {steed.Name} waits there.", 6f);
        _s.Bump(FirstRide);
    }

    bool StandsClear(int x, int y)
    {
        var w = _s.World;
        return w.InBounds(x, y) && !w.IsSolid(x, y) && w.BuildingAt(x, y) == null && w.GroundAt(x, y) is not (Ground.Water or Ground.Cliff or Ground.Backdrop);
    }

    /// <summary>Down on one's own feet, and the horse stays where it is. At a door, or when something else comes between, the farmer keeps their place and it's the horse that makes room.</summary>
    void GetOffTheHorse(bool stay = false)
    {
        if (!_player.OnHorse) return;
        var (coat, barding) = _player.Horse!.Value;
        var at = _player.Pos;
        bool left = _player.Dir == 2;
        _player.GetOffHorse();
        _s.Mounted = null;
        _horseId = Steeds.Now(_s)?.Id ?? 0;
        if (_s.World.IsInterior) { _horse = null; return; }
        var t = TileAt(at);
        int side = left ? 1 : -1;
        if (stay)
        {
            foreach (int dx in new[] { 2 * side, -2 * side, 3 * side, -3 * side })
                if (StandsClear(t.X + dx, t.Y)) { at = new Vector2((t.X + dx) * World.Tile + 8, t.Y * World.Tile + 10); break; }
        }
        else foreach (var (dx, dy) in new[] { (0, 1), (side, 0), (-side, 0), (side, 1), (-side, 1), (0, -1) })
            if (StandsClear(t.X + dx, t.Y + dy) && !Physics.Collides(_s.World, (t.X + dx) * World.Tile + 8, (t.Y + dy) * World.Tile + 9))
            {
                int dir = _player.Dir;
                _player.PlaceAtPixel(new Vector2((t.X + dx) * World.Tile + 8, (t.Y + dy) * World.Tile + 9), dir);
                break;
            }
        _horse = new HorseActor(coat, barding, at, left);
        Sfx("saddle", 0.35f, 0.08f);
    }

    /// <summary>Anything that isn't done on horseback: the horse is left standing first.</summary>
    bool OffHorseback => _s.World.IsInterior || _player.Riding || _player.Sitting || _player.Posing == Player.Pose.Lie || _player.Swimming || _fishing.Active || _player.Doorway != null
        || MakingMusic || Soaking || Ambushed || Webbed || _mode is Mode.Dead or Mode.Cutscene or Mode.FadeOut or Mode.Summary;

    void UpdateHorse(float dt)
    {
        var now = Steeds.Now(_s);
        if (_player.OnHorse && (now == null || OffHorseback)) GetOffTheHorse(stay: true);
        if (_s.World.IsInterior && _horse is { Coming: true }) _horse = null;
        if (_horse != null && (now == null || now.Id != _horseId && !_horse.Coming)) _horse = null;
        if (now != null)
        {
            if (_horse != null) (_horse.Coat, _horse.Barding) = (now.Coat, now.Barding);
            if (_player.OnHorse) { _player.HorseAs((now.Coat, now.Barding)); _horseId = now.Id; }
        }
        _s.Mounted = _player.OnHorse ? now : null;
        if (_neighIn > 0 && (_neighIn -= dt) <= 0 && _horse != null) SfxAt("neigh", Vector2.Lerp(_horse.Pos, _player.Pos, 0.5f), 0.45f, 0.08f);
        if (_horse != null)
        {
            _horse.Update(dt);
            if (_horse.Hoofbeat && !_s.World.IsInterior) HoofFx(_horse.Pos, 0.3f, _horse.FacesLeft);
        }
        _player.StepHorse(dt);
        if (!_player.OnHorse) return;
        if (_player.Hoofbeat) HoofFx(_player.Pos, _player.Running ? 0.34f : 0.2f, _player.Dir == 2);
        Ram(dt);
    }

    void HoofFx(Vector2 at, float volume, bool left)
    {
        var t = TileAt(at);
        bool hard = _s.World.InBounds(t.X, t.Y) && (_s.World.GroundAt(t.X, t.Y) is Ground.Path or Ground.Stairs || _s.World.HasBridge(t.X, t.Y));
        SfxAt(hard ? "clop" : "hoof", at, hard ? volume * 0.8f : volume, 0.12f);
        if (volume > 0.25f) Parts.Dust(at, _s.Clock.Season == Season.Winter ? new Color(236, 242, 248) : new Color(170, 150, 120), left ? 1 : -1);
    }

    /// <summary>At a gallop, whatever's in the way gets the horse, and as much armour as it's wearing.</summary>
    void Ram(float dt)
    {
        _ramRest -= dt;
        if (_ramRest <= 0)
        {
            _ramRest = 0.7f;
            _rammed.Clear();
        }
        if (!_player.Running || _player.Velocity.Length() < 110 || Frozen) return;
        var way = Vector2.Normalize(_player.Velocity);
        int hits = HitMonsters(_s.Mounted?.Wears?.Ram ?? 1, _player.Pos + way * 14 - new Vector2(0, 8), 13, 210, once: _rammed);
        if (hits == 0) return;
        _shake = Math.Max(_shake, 0.1f);
        Sfx("bigland", 0.35f, 0.15f);
    }

    /// <summary>Armour in the hand goes onto the horse that's here.</summary>
    bool UseBarding(ItemDef item, bool pressed)
    {
        if (!Steeds.IsBarding(item.Id)) return false;
        if (!pressed) return true;
        _useCooldown = 0.4f;
        if (Steeds.Now(_s) is not { } steed)
        {
            _hud.Notice("It won't fit you. The horse stand in a village has somebody it would.", 2.8f);
            Sfx("fail", 0.4f);
        }
        else if (steed.Barding == item.Id)
        {
            _hud.Notice($"{steed.Name} is wearing one of those.", 2.2f);
            Sfx("fail", 0.4f);
        }
        else if (Steeds.Dress(_s, steed, item.Id))
        {
            _hud.Notice(_horse != null || _player.OnHorse ? $"{steed.Name} stands still for it, more or less. It fits!" : $"Put by for {steed.Name}, who'll come wearing it.", 2.8f);
            Sfx("saddle", 0.7f);
            if (_horse != null) Parts.Sparkle(_horse.Pos - new Vector2(0, 18), Gfx.Gold, 8);
        }
        return true;
    }

    // ───────────────────────── Cats and dogs ─────────────────────────

    /// <summary>The nights and the rain they spend indoors.</summary>
    bool PetsInside => _s.Clock.Minutes is < 6 * 60 + 30 or > 20 * 60 || _s.Weather is Weather.Rain or Weather.Snow;

    /// <summary>Where the ones that stay at home are just now, in the world the farmer's in; null if that's somewhere else.</summary>
    Vector2? PetHome()
    {
        var w = _s.World;
        if (!w.IsInterior)
        {
            if (PetsInside) return null;
            var door = w.Layout.CabinDoorFront;
            return new Vector2(door.X * World.Tile + 8, door.Y * World.Tile + 12);
        }
        if (!PetsInside || _s.Inside is not { Kind: BuildingKind.Cabin }) return null;
        var e = WorldGen.RoomEntry(w);
        return new Vector2(e.X * World.Tile + 8, (e.Y - 3) * World.Tile + 8);
    }

    void UpdatePets(float dt)
    {
        var w = _s.World;
        _strokedAgo += dt;
        if (_petWorld != w)
        {
            _petWorld = w;
            _pets.Clear();
        }
        var home = _s.Pets.Count > 0 ? PetHome() : null;
        bool Here(Pet p) => _s.Pets.Contains(p) && (p.Along || home != null);
        _pets.RemoveAll(a => !Here(a.Data!));
        if (_s.Pets.Count == 0) return;
        int heel = 0;
        for (int i = 0; i < _s.Pets.Count; i++)
        {
            var p = _s.Pets[i];
            if (!Here(p)) continue;
            var a = _pets.Find(q => q.Data == p);
            if (a == null) _pets.Add(a = new PetActor(p.Breed, w, p.Along ? _player.Pos : home!.Value, i, p));
            if (p.Along) a.Follow(dt, w, _player.Pos, _player.Velocity.Length(), heel++);
            else a.Potter(dt, w, home!.Value, night: _s.Clock.Minutes is < 7 * 60 or > 21 * 60);
            if (a.Spoke && _mode == Mode.Playing) SfxAt(a.Cat ? "meow" : "woof", a.Pos, 0.16f, 0.2f);
        }
    }

    /// <summary>The one the farmer's looking at. (They're always underfoot: a crop or a door comes first, and so does a can of water.)</summary>
    PetActor? PetInReach()
    {
        if (_pets.Count == 0 || _s.CanInteract(_target.X, _target.Y) || _s.SelectedItem?.Tool == ToolType.WateringCan && !_mouseAim) return null;
        var aim = TileCenter(_target);
        return _pets.Where(p => p.Near(aim, 12) && Vector2.Distance(p.Pos, _player.Pos) < 44).OrderBy(p => Vector2.Distance(p.Pos, aim)).FirstOrDefault();
    }

    void StrokePet(PetActor a)
    {
        var p = a.Data!;
        _player.FaceToward(a.Pos);
        // A hand on its head, and with another E the page with all of them.
        if (_stroked == p && _strokedAgo < 4) { OpenStables(shop: false, p); return; }
        (_stroked, _strokedAgo) = (p, 0);
        if (!_player.OnHorse) _player.Crouch(0.7f);
        a.Stroked(_player.Pos);
        int hearts = p.Hearts;
        bool first = Pets.Stroke(_s, p);
        Parts.Hearts(a.Pos - new Vector2(0, 14), first ? 5 : 2);
        Sfx(a.Cat ? _rng.Next(4) == 0 ? "meow" : "purr" : _rng.Next(3) == 0 ? "woof" : "pant", 0.45f, 0.08f);
        string[] says = a.Cat
            ? new[] { $"{p.Name} purrs.", $"{p.Name} pushes against your hand.", $"{p.Name} rolls over, and it's a trap.", $"{p.Name} allows it." }
            : new[] { $"{p.Name} leans on your leg.", $"{p.Name} is wagging from the shoulders back.", $"{p.Name} has never been so happy, since this morning.", $"{p.Name} offers you a paw." };
        string more = _s.Counter(FirstPet) < 3 ? $" (E again: along with you, or at home.)" : "";
        _s.Bump(FirstPet);
        _hud.Notice((p.Hearts > hearts ? $"{p.Name} is fonder of you: {p.Hearts} {(p.Hearts == 1 ? "heart" : "hearts")}." : says[_rng.Next(says.Length)]) + more, 2.8f);
    }

    // ───────────────────────── For pictures ─────────────────────────

    /// <summary>
    /// --menu stables[:PAGE[:N]] (the horse stand's page: horses, armour, cats, dogs, mine), animals:SHEET[:FRAME] (all of cats, dogs, coats or armour,
    /// or one armour by name from all sides), riding[:COAT[:ARMOUR[:DIR[:run|jump|stand]]]] (with three pets at one's heels), and riding:stand (before a horse stand).
    /// </summary>
    void DevAnimals(string[] part)
    {
        _s.Gold = Math.Max(_s.Gold, 25000);
        string At(int i, string or) => part.Length > i && part[i].Length > 0 ? part[i] : or;
        if (part[0] == "animals")
        {
            OpenStables(shop: true);
            StableWin.DevSheet = (At(1, "cats"), int.Parse(At(2, "0")));
            return;
        }
        if (_s.Steeds.Count == 0)
        {
            Steeds.Buy(_s, Steeds.CoatOf(part[0] == "riding" ? At(1, "bay") : "palomino"));
            // (Not when it's the rider that's looked at: they'd stand in the way.)
            if (part[0] != "riding") foreach (string b in new[] { "dog_collie", "cat_ginger", "dog_beagle" }) Pets.Buy(_s, Pets.Of(b));
        }
        if (part[0] == "stables")
        {
            OpenStables(shop: At(1, "horses") != "mine");
            StableWin.DevShow(At(1, "horses") switch { "armour" => StableMenu.Page.Armour, "cats" => StableMenu.Page.Cats, "dogs" => StableMenu.Page.Dogs, "mine" => StableMenu.Page.Mine, _ => StableMenu.Page.Horses }, int.Parse(At(2, "0")));
            return;
        }
        if (_s.Outdoors.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.HorseStand) is { } stand && At(1, "") == "stand") _player.PlaceAt(stand.X + stand.W / 2, stand.Y + stand.H, 1);
        if (At(1, "") == "stand") return;
        var steed = _s.Steeds[0];
        steed.Barding = Steeds.BardingOf("barding_" + At(2, "none"))?.Id;
        _horseId = steed.Id;
        // (On the road, clear of the house.)
        int rx = _s.Outdoors.Layout.CabinDoorFront.X + 9;
        _player.PlaceAt(rx, _s.Outdoors.Layout.RoadAt(rx) + 1, int.Parse(At(3, "3")));
        string how = At(4, "stand");
        if (int.TryParse(At(5, ""), out int dressed)) _player.Look = _s.Look = Appearance.Random(new Random(dressed));
        if (how == "whistle") { _horse = null; WhistleOrMount(); return; }
        _player.GetOnHorse(steed.Coat, steed.Barding);
        if (how is "run" or "walk") _botMove = _player.Dir switch { 0 => new Vector2(0, 1), 1 => new Vector2(0, -1), 2 => new Vector2(-1, 0), _ => new Vector2(1, 0) };
        _devGallop = how == "run";
    }

    // ───────────────────────── Everybody else's ─────────────────────────

    /// <summary>What the others are told about this farmer's horse.</summary>
    string? HorseLine()
    {
        if (_player.Horse is { } on) return $"{on.Coat},{on.Barding}";
        return _horse is { } h && !_s.World.IsInterior ? FormattableString.Invariant($"{h.Coat},{h.Barding},{(int)h.Goal.X},{(int)h.Goal.Y}") : null;
    }

    string? PetLine() => _s.Pets.Any(p => p.Along) ? string.Join(',', _s.Pets.Where(p => p.Along).Select(p => p.Breed)) : null;

    static (string Coat, string? Barding, Vector2? At)? ReadHorse(string? line)
    {
        if (line?.Split(',') is not { Length: >= 2 } part) return null;
        string? on = part[1].Length > 0 ? part[1] : null;
        if (part.Length < 4) return (part[0], on, null);
        return int.TryParse(part[2], out int x) && int.TryParse(part[3], out int y) ? (part[0], on, new Vector2(x, y)) : null;
    }

    void UpdateFriendsAnimals(float dt)
    {
        if (_farmers.Count == 0 && _friendHorses.Count == 0 && _friendPets.Count == 0) return;
        foreach (var f in _farmers.Values)
        {
            bool here = f.Ready && f.Placed && Here(f);
            var horse = f.Ready && !_s.World.IsInterior ? ReadHorse(f.State.Horse) : null;
            f.Actor.HorseAs(here && horse is { At: null } on ? (on.Coat, on.Barding) : null);
            f.Actor.StepHorse(dt);
            if (here && f.Actor.Hoofbeat) SfxAt("hoof", f.Actor.Pos, 0.2f, 0.12f);
            if (horse is { At: { } at } stands)
            {
                if (!_friendHorses.TryGetValue(f.Id, out var h)) _friendHorses[f.Id] = h = new HorseActor(stands.Coat, stands.Barding, at, left: at.X > f.Actor.Pos.X);
                (h.Coat, h.Barding) = (stands.Coat, stands.Barding);
                h.GoTo(at);
                h.Update(dt);
            }
            else _friendHorses.Remove(f.Id);

            string? who = here ? f.State.Pets : null;
            if (who == null) { _friendPets.Remove(f.Id); continue; }
            if (!_friendPets.TryGetValue(f.Id, out var theirs) || theirs.Who != who || theirs.Where != _s.World)
                _friendPets[f.Id] = theirs = (who, _s.World, who.Split(',').Take(Pets.MostAlong).Where(Pets.Exists).Select((b, i) => new PetActor(b, _s.World, f.Actor.Pos, i)).ToList());
            for (int i = 0; i < theirs.Pets.Count; i++) theirs.Pets[i].Follow(dt, _s.World, f.Actor.Pos, f.Actor.Velocity.Length(), i);
        }
        foreach (var id in _friendHorses.Keys.Where(id => !_farmers.ContainsKey(id)).ToList()) _friendHorses.Remove(id);
        foreach (var id in _friendPets.Keys.Where(id => !_farmers.ContainsKey(id)).ToList()) _friendPets.Remove(id);
    }

    void AddAnimalActors()
    {
        _actors.AddRange(_pets);
        foreach (var (_, _, theirs) in _friendPets.Values) _actors.AddRange(theirs);
        if (_s.World.IsInterior) return;
        if (_horse != null) _actors.Add(_horse);
        _actors.AddRange(_friendHorses.Values);
    }
}
