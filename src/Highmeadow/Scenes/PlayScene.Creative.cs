using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// A creative world: gold, energy, water and mana stay full, nothing used up leaves the bag, and /
/// opens the cheat window (see <see cref="CheatWindow"/>) for any item, speed, flying, the hour,
/// the weather and quick trips.
/// </summary>
public sealed partial class PlayScene
{
    readonly CheatWindow _cheatWin = new();

    bool CheatKey => CheatsOn && (In.Pressed(Keys.OemQuestion) || In.Pressed(Keys.Divide));

    void OpenCheats()
    {
        // The first time the owner opens it in a survival world, the creative "can't be hurt" starts off.
        if (!_s.IsCreative && !_s.Cheats.Used)
        {
            _s.Cheats.Used = true;
            _s.Cheats.Unhurt = false;
        }
        _cheatWin.Open(_s.IsCreative, IsOwner, AdminFarmers, (id, p) => _given.Contains((id, p)));
        _mode = Mode.Cheats;
        _g.Typing = true;
        Sfx("menu", 0.6f);
    }

    void CloseCheats()
    {
        _g.Typing = false;
        _mode = Mode.Playing;
    }

    /// <summary>
    /// Every frame: the cheat window's switches (for a creative world, the owner, or a farmer given it) and
    /// the owner's gifts applied; in a creative world, everything kept full.
    /// </summary>
    void UpdateCreative()
    {
        var c = _s.Cheats;
        bool on = CheatsOn;
        _player.SpeedBoost *= (on ? c.Speed : 1) * (_powers.Contains(AdminPower.Fast) ? 2 : 1);
        _player.Ghost = ((on && c.Fly) || _powers.Contains(AdminPower.Fly)) && !_s.World.IsInterior;
        if (Unhurt) _s.Health = _s.MaxHealth;
        if (!_s.IsCreative) return;
        _s.Gold = Math.Max(_s.Gold, Creative.Gold);
        _s.Energy = _s.MaxEnergy;
        _s.Water = _s.CanCapacity;
        _s.Mana = _s.MaxMana;
    }

    void UpdateCheats(float dt)
    {
        Idle(dt);
        switch (_cheatWin.Update(dt, In, _s, (n, v) => Sfx(n, v)))
        {
            case CheatWindow.Ask.Close:
                CloseCheats();
                break;
            case CheatWindow.Ask.Admin:
                AskAdmin(_cheatWin.Action, _cheatWin.Target, _cheatWin.Arg);
                break;
            case CheatWindow.Ask.Announce:
                CloseCheats();
                OpenChat();
                _chatText = "!";
                break;
            case CheatWindow.Ask.LevelUp:
                _s.GainXp(Math.Max(1, Skills.XpToNext(_s.Level) - _s.Xp), _player.Tile.X, _player.Tile.Y, _ev);
                HandleEvents();
                break;
            case CheatWindow.Ask.Travel:
                if (TravelTo(_cheatWin.Destination)) CloseCheats();
                break;
        }
    }

    /// <summary>Makes every crop in the ground ready at once. Returns how many there were.</summary>
    int GrowAllCrops()
    {
        int n = 0;
        foreach (var w in new[] { _s.Outdoors, _s.World }.Distinct())
            foreach (var crop in w.Crops)
            {
                if (crop == null || crop.Dead || crop.IsMature) continue;
                crop.Stage = crop.Def.Stages;
                crop.DaysInStage = 0;
                n++;
            }
        return n;
    }

    /// <summary>Takes the farmer straight to a place from the cheat window. Only from outdoors.</summary>
    bool TravelTo(string place)
    {
        if (_s.World.IsInterior)
        {
            _hud.Notice("Step outdoors first: trips start from the open valley.");
            Sfx("fail", 0.5f);
            return false;
        }
        var w = _s.Outdoors;
        int x = _player.Tile.X;
        Point? to = place switch
        {
            "Home" => new Point(w.Layout.CabinDoorFront.X, w.Layout.CabinDoorFront.Y + 1),
            "Village" => w.Layout.Villages.Count == 0 ? null
                : w.Layout.Villages.OrderBy(v => Math.Abs(v.X - x) < 20 ? int.MaxValue : Math.Abs(v.X - x)).Select(v => new Point(v.X, v.Y + 2)).First(),
            "Baba Yaga" => WitchHut.Nearest(w, x) is { } hut ? new Point(WitchHut.Spot(hut).X - 1, WitchHut.Spot(hut).Y + 2) : null,
            "Castle" => Ruin(BuildingKind.Castle),
            _ => Ruin(BuildingKind.Crypt),
        };
        if (to is not { } p || Standable(w, p) is not { } spot)
        {
            _hud.Notice($"There's no {place.ToLowerInvariant()} in this valley yet. Walk on: the valley grows as you go.");
            Sfx("fail", 0.5f);
            return false;
        }
        _player.PlaceAt(spot.X, spot.Y, 0);
        _s.GrowValleyNear(spot.X);
        SnapCamera();
        _view.Ambient.Reset(_cam);
        _placeName = CurrentPlace();
        Sfx("arrive", 0.8f);
        Parts.Sparkle(_player.Pos - new Vector2(0, 8), Color.White, 10);
        return true;

        Point? Ruin(BuildingKind kind) =>
            w.Buildings.Where(b => b.Kind == kind).OrderBy(b => Math.Abs(b.X - x) < 12 ? int.MaxValue : Math.Abs(b.X - x))
                .Select(b => (Point?)new Point(b.X + b.W / 2, b.Y + b.H + 1)).FirstOrDefault();
    }

    /// <summary>The nearest tile round p the farmer can stand on.</summary>
    static Point? Standable(World w, Point p)
    {
        for (int r = 0; r < 8; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int tx = p.X + dx, ty = p.Y + dy;
                    if (w.InBounds(tx, ty) && w.CanStand(tx, ty, 0) && w.GroundAt(tx, ty) != Ground.Water) return new Point(tx, ty);
                }
        return null;
    }

    /// <summary>For screenshots: a creative world with the cheat window open on a tab. A screenshot never saves.</summary>
    void DevCheats(string menu)
    {
        if (menu != "cheatsadmin")
        {
            var rules = _s.Rules.Clone();
            rules.Creative = true;
            _s.Rules = rules;
        }
        OpenCheats();
        _cheatWin.DevShow(menu switch
            {
                "cheatsplayer" => CheatWindow.Tab.Player, "cheatsworld" => CheatWindow.Tab.World, "cheatsadmin" => CheatWindow.Tab.Admin,
                _ => CheatWindow.Tab.Items,
            },
            menu == "cheatssearch" ? "wood" : "");
    }
}
