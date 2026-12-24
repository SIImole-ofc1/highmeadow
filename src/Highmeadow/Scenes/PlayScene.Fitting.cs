using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>Doing up one's own house: wallpaper, floors, windows and new rooms (E at the back wall, or the Build page indoors).</summary>
public sealed partial class PlayScene
{
    HomeFitter? _fitterMade;
    HomeFitter _fitter => _fitterMade ??= new HomeFitter(_g);

    /// <summary>The house the farmer is in, if it's one they can do up.</summary>
    Building? OwnHouse => _s.World.IsOwnHouse && _s.Inside is { } b && HomePlans.Has(b.Kind) ? b : null;

    void OpenFitter(HomeFitter.Page page = HomeFitter.Page.Paper)
    {
        if (OwnHouse is not { } b)
        {
            _mode = Mode.Playing;
            return;
        }
        StopFishing();
        _fitter.Open(_s, b, HomePlans.WingAt(b.Kind, _player.Tile.X), page);
        _mode = Mode.Fitting;
        Sfx("open", 0.5f);
    }

    void UpdateFitting(float dt)
    {
        if (OwnHouse is not { } b)
        {
            _mode = Mode.Playing;
            return;
        }
        switch (_fitter.Update(dt, _s, _s.World, MouseWorld()))
        {
            case HomeFitter.Result.Close: _mode = Mode.Playing; Sfx("menu"); break;
            case HomeFitter.Result.Chose: Sfx("menu", 0.35f, 0.1f); break;
            case HomeFitter.Result.Turned: Sfx("menu", 0.6f); break;
            case HomeFitter.Result.Papered: Sfx("place", 0.7f, 0.1f); DustAlong(b, _fitter.Room, _fitter.Now == HomeFitter.Page.Floor); break;
            case HomeFitter.Result.Bedded: Sfx("place", 0.7f, 0.1f); DustBeds(b); break;
            case HomeFitter.Result.Hung: Sfx("place", 0.8f, 0.1f); break;
            case HomeFitter.Result.TookUp: Sfx("pickup", 0.7f, 0.1f); break;
            case HomeFitter.Result.TookDown: Sfx("break", 0.5f, 0.1f); break;
            case HomeFitter.Result.Refused: Sfx("fail", 0.5f); break;
            case HomeFitter.Result.Built:
                Sfx("build", 0.9f);
                _shake = 0.3f;
                DustAlong(b, _fitter.Fresh, floor: true);
                break;
        }
    }

    /// <summary>
    /// For screenshots, --menu fit:HOUSE[:ROOMS[:PAGE[:N]]]: the inside of the cabin, a house, workshop or treehouse with so many
    /// rooms added, each done up differently, and (with a page: paper, floor, windows or rooms) the board for doing it up. With coop or barn, the
    /// question about building a loft on (:1 for the second).
    /// </summary>
    void DevFit(string what)
    {
        var parts = what.Split(':');
        if (Enum.TryParse<BuildingKind>(parts.ElementAtOrDefault(1), true, out var pen) && pen is BuildingKind.Coop or BuildingKind.Barn)
        {
            // (These aren't done up inside: here it's the question about a loft.)
            var home = _s.Outdoors.FindBuilding(pen) ?? Raise(pen, _s.Outdoors.Farm.X + 4, _s.Outdoors.Farm.Y + 2);
            home.Style = parts.ElementAtOrDefault(2) == "1" ? 1 : 0;
            AskLoft(home);
            return;
        }
        var kind = Enum.TryParse<BuildingKind>(parts.ElementAtOrDefault(1) ?? "Cabin", true, out var k) && HomePlans.Has(k) ? k : BuildingKind.Cabin;
        var b = _s.Outdoors.FindBuilding(kind) ?? Raise(kind, _s.Outdoors.Farm.X + 4, _s.Outdoors.Farm.Y + 2);
        _s.Enter(b);
        _s.Gold = 60000;
        int rooms = int.TryParse(parts.ElementAtOrDefault(2), out int n) ? n : 0;
        var looks = new[] { ("rose_sprig", "ash_boards", "lace"), ("lemon", "check", "flowers"), ("stars", "blue_carpet", "round"), ("birch", "grass", "arch") };
        foreach (var (wing, i) in HomePlans.Wings(kind).Take(rooms).Select((w, i) => (w, i)))
        {
            Array.Clear(_s.Inventory.Slots);
            foreach (var need in HomePlans.Cost(kind, i).Needs) _s.Inventory.Add(need.Item, need.Count);
            HomePlans.Build(_s, b, wing, _s.World);
            var fit = HomePlans.Edit(b).Of(wing)!;
            (fit.Paper, fit.Floor) = (looks[i].Item1, looks[i].Item2);
            foreach (var w in fit.Windows) w.Style = looks[i].Item3;
        }
        _s.Gold = 6000;
        var door = WorldGen.RoomEntry(_s.World);
        _player.Pos = new Vector2(door.X * 16 + 8, (HomePlans.WallRows + 4) * 16);
        if (parts.Length <= 3 || !Enum.TryParse<HomeFitter.Page>(parts[3], true, out var page)) return;
        OpenFitter(page);
        _fitter.DevShow(int.TryParse(parts.ElementAtOrDefault(4), out int sel) ? sel : 0);
    }

    /// <summary>The coop or barn the farmer thinks of building a loft on to.</summary>
    int _loftOn;

    void AskLoft(Building b)
    {
        var (gold, needs) = GameState.LoftCost(b);
        int n = _s.Animals.Count(a => a.Home == b.Id);
        string who = b.Kind == BuildingKind.Coop ? "chickens" : "animals";
        string note = n == 0 ? $"Nobody lives here yet. There's room for {b.AnimalRoom} {who}." : $"{n} of {b.AnimalRoom} places taken. Nothing to collect just now.";
        _loftOn = b.Id;
        int season = (int)_s.Clock.Season;
        _choice.Open(b.Kind == BuildingKind.Coop ? "The coop" : "The barn", 0, "Leave it as it is", $"Build a loft on, for {Animal.PerBuilding} more: {gold}g, " + string.Join(", ", needs.Select(x => $"{x.Count} {ItemDb.Get(x.Item).Name.ToLowerInvariant()}")));
        _choice.Show(AskArt.LoftSize(b, season), (sb, r, _, _) => AskArt.Loft(sb, r, b, season), note);
        _mode = Mode.LoftConfirm;
    }

    void UpdateLoft()
    {
        int c = _choice.Update(In, Sfx);
        if (c == -1) return;
        _mode = Mode.Playing;
        if (c != 1 || _s.Outdoors.Buildings.FirstOrDefault(x => x.Id == _loftOn) is not { } b) return;
        if (_s.CantAddLoft(b) is { } why) { _hud.Notice(why); Sfx("fail", 0.5f); return; }
        _s.AddLoft(b);
        Sfx("build", 0.9f);
        _shake = 0.3f;
        for (int i = 0; i < 24; i++) Parts.Puff(new Vector2((b.X + _rng.NextSingle() * b.W) * 16, (b.Y + b.H) * 16 - _rng.NextSingle() * 60), 2, 6, new Color(236, 224, 200), 12, vary: true);
        _hud.Notice($"A loft more: there's room for {b.AnimalRoom} now.");
    }

    /// <summary>A little dust along the foot of the wall, or all over the floor.</summary>
    void DustBeds(Building b)
    {
        foreach (var (x, y) in Beds.In(_s.World, b.Kind)) Parts.Puff(new Vector2(x * 16 + 8, y * 16 + 8), 6, 8, new Color(250, 246, 236), 16, vary: true);
    }

    void DustAlong(Building b, Wing wing, bool floor)
    {
        var (x, w) = HomePlans.Inner(b.Kind, wing);
        for (int i = 0; i < w; i++)
            for (int k = 0; k < (floor ? 3 : 1); k++)
                Parts.Puff(new Vector2((x + i) * 16 + 8, (HomePlans.WallRows + k * 2.4f) * 16 + 2), 2, 6, new Color(236, 224, 200), 12, vary: true);
    }
}
