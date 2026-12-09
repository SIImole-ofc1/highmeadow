using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// A scripted player for testing (run with --scene play --bot). It farms for several days through
/// the same code paths as a real player: swings, events, menus, sleeping, passing out and waking up.
/// It never saves.
/// </summary>
public sealed partial class PlayScene
{
    IEnumerator<float>? _bot;
    float _botWait;

    void UpdateBot(float dt)
    {
        if (_bot == null) return;
        _botWait -= dt;
        if (_botWait > 0) return;
        if (!_bot.MoveNext())
        {
            _bot = null;
            Console.WriteLine($"bot: done. {_s.Clock.Season} {_s.Clock.Day}, gold {_s.Gold}, " +
                              $"radish {_s.Inventory.Count("radish")}, wood {_s.Inventory.Count("wood")}, goat hearts {_s.GoatHearts}");
            _g.Exit();
            return;
        }
        _botWait = _bot.Current;
    }

    bool BotSelect(string id)
    {
        int i = Array.FindIndex(_s.Inventory.Slots, st => st?.Id == id);
        if (i < 0) return false;
        _s.Inventory.Selected = i;
        return true;
    }

    void BotSwing(Point t)
    {
        var item = _s.SelectedItem!;
        _player.FaceTile(t);
        _player.StartSwing(item.Id, item.Tool);
        _impact = ImpactDelay;
        _impactTile = t;
    }

    void BotInteract(Point t)
    {
        _target = t;
        Interact();
    }

    IEnumerable<float> WaitForMode(Mode mode)
    {
        while (_mode != mode) yield return 0.1f;
    }

    IEnumerator<float> BotScript()
    {
        var w = _s.World;
        var field = WorldGen.PreTilled;
        int days = 0;

        while (days < 6)
        {
            foreach (var x in WaitForMode(Mode.Playing)) yield return x;
            if (_s.Clock.Minutes < 9 * 60) _s.Clock.Minutes = 9 * 60;
            Console.WriteLine($"bot: morning of {_s.Clock.Season} {_s.Clock.Day}, weather {_s.Weather}");

            // Refill at the well.
            var well = w.FindBuilding(BuildingKind.Well)!;
            _player.PlaceAt(well.X, well.Y + 1, 1);
            BotSelect("watering_can");
            BotInteract(new Point(well.X, well.Y));
            yield return 0.2f;

            // Work the starter field.
            for (int y = field.Y; y < field.Y + field.H; y++)
                for (int x = field.X; x < field.X + field.W; x++)
                {
                    var t = new Point(x, y);
                    _player.PlaceAt(x, y - 1, 0);
                    if (w.CropAt(x, y) is { IsMature: true })
                    {
                        BotInteract(t);
                        yield return 0.1f;
                    }
                    if (w.CropAt(x, y) == null)
                    {
                        BotSelect("hoe");
                        BotSwing(t);
                        yield return 0.32f;
                        if (BotSelect("radish_seeds") || BotSelect("potato_seeds"))
                        {
                            _s.UseSelected(x, y, _ev);
                            yield return 0.05f;
                        }
                    }
                    BotSelect("watering_can");
                    BotSwing(t);
                    yield return 0.32f;
                }

            if (days == 0)
            {
                // Chop the nearest pine down to nothing, break a rock, and ship the wood.
                var tree = Nearest(ObjType.Pine, _player.Tile);
                if (tree is { } tr)
                {
                    _player.PlaceAt(tr.X, tr.Y + 1, 1);
                    BotSelect("axe");
                    for (int i = 0; i < 20 && w.ObjectAt(tr.X, tr.Y).Type != ObjType.None; i++)
                    {
                        BotSwing(tr);
                        yield return 0.32f;
                    }
                    Console.WriteLine($"bot: tree cleared, wood {_s.Inventory.Count("wood")}");
                }
                var rock = Nearest(ObjType.Rock, _player.Tile);
                if (rock is { } rk)
                {
                    _player.PlaceAt(rk.X, rk.Y + 1, 1);
                    BotSelect("pickaxe");
                    BotSwing(rk);
                    yield return 0.4f;
                }
                var bin = w.FindBuilding(BuildingKind.ShippingBin)!;
                _player.PlaceAt(bin.X, bin.Y + 1, 1);
                if (BotSelect("wood")) BotInteract(new Point(bin.X, bin.Y));
                yield return 0.3f;

                // Visit Bruno and buy potatoes.
                var stall = w.FindBuilding(BuildingKind.Stall)!;
                _player.PlaceAt(stall.X + 1, stall.Y + stall.H, 1);
                BotInteract(new Point(stall.X + 1, stall.Y + stall.H - 1));
                yield return 0.5f;
                Console.WriteLine($"bot: shop open = {_mode == Mode.Shop}");
                _s.Buy("potato_seeds", 3, _ev);
                HandleEvents();
                yield return 0.5f;
                _mode = Mode.Playing;

                // The pause menu and the controls page.
                OpenPause();
                yield return 0.3f;
                _mode = Mode.Controls;
                yield return 0.3f;
                _mode = Mode.Playing;
            }

            // Pet Pebble.
            _player.Pos = _goat.Pos + new Vector2(0, 10);
            _target = _player.Facing;
            Interact();
            yield return 0.4f;

            // Eat something on day two.
            if (days == 1 && BotSelect("hot_cocoa"))
            {
                _s.Energy = 50;
                _s.UseSelected(0, 0, _ev);
                yield return 0.3f;
            }

            if (days == 2)
            {
                // Stay out far too late.
                _s.Clock.Minutes = GameClock.PassOutTime - 10;
                Console.WriteLine("bot: staying up late");
            }
            else
            {
                var cabin = w.FindBuilding(BuildingKind.Cabin)!;
                _player.PlaceAt(WorldGen.CabinDoorFront.X, WorldGen.CabinDoorFront.Y, 1);
                BotInteract(_player.Facing);
                Console.WriteLine($"bot: asked to sleep = {_mode == Mode.SleepConfirm}");
                yield return 0.3f;
                StartSleep(passedOut: false);
            }

            foreach (var x in WaitForMode(Mode.Summary)) yield return x;
            yield return 0.8f;
            StartMorning();
            days++;
        }
    }

    Point? Nearest(ObjType type, Point from)
    {
        var w = _s.World;
        Point? best = null;
        int bestD = int.MaxValue;
        for (int y = w.Horizon; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
            {
                if (w.ObjectAt(x, y).Type != type || w.IsSolid(x, y + 1)) continue;
                int d = Math.Abs(x - from.X) + Math.Abs(y - from.Y);
                if (d < bestD) (best, bestD) = (new Point(x, y), d);
            }
        return best;
    }
}
