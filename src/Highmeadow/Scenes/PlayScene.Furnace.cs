using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// Furnaces that take their time: the window at one, and how they look from outside: lit while something's in the fire, with
/// a little bar over them, and what's finished showing above till it's fetched.
/// </summary>
public sealed partial class PlayScene
{
    readonly FurnaceMenu _oven = new();
    float _kilnScan;
    readonly Dictionary<(int X, int Y), int> _wasDone = new();

    void OpenFurnace(Point at)
    {
        if (_player.Sitting) _player.StandUp();
        _oven.Open(_s, _s.World, at);
        _mode = Mode.Furnace;
        Sfx("open", 0.5f);
    }

    void UpdateFurnace(float dt)
    {
        Idle(dt);
        _s.Clock.Advance(dt);
        bool open = _oven.Update(dt, In, _ev, (n, v) => Sfx(n, v));
        HandleEvents();
        if (open) return;
        _useLocked = _interactUsed = true;
        _mode = Mode.Playing;
    }

    /// <summary>Looks what the furnaces in sight are doing, a few times a second, and says so when a piece is finished.</summary>
    void UpdateKilns(float dt)
    {
        var kilns = WorldRenderer.Kilns;
        if ((_kilnScan -= dt) > 0) return;
        _kilnScan = 0.1f;
        kilns.Clear();
        var w = _s.World;
        if (w.Chests.Count == 0) return;
        var me = _player.Tile;
        foreach (int i in w.Chests.Keys)
        {
            int x = i % w.Span + w.MinX, y = i / w.Span;
            if (Math.Abs(x - me.X) > 26 || Math.Abs(y - me.Y) > 18 || !Smelting.Is(w, x, y)) continue;
            var look = Smelting.Look(w, x, y, _s.Clock);
            if (look.Empty) continue;
            kilns[(x, y)] = look;
            if (_wasDone.TryGetValue((x, y), out int was) && look.Done > was && _mode != Mode.Furnace)
            {
                var at = new Vector2(x * 16 + 8, y * 16);
                SfxAt("coin", at, 0.35f);
                Parts.Sparkle(at - new Vector2(0, 12), new Color(255, 214, 120), 6);
                if (look.Left == 0 && Vector2.Distance(at, _player.Pos) < 160)
                    _hud.Notice($"The furnace is done: {look.Done} {look.Making!.Def.Name}.", 2.4f);
            }
            _wasDone[(x, y)] = look.Done;
        }
        foreach (var gone in _wasDone.Keys.Where(k => !kilns.ContainsKey(k)).ToList()) _wasDone.Remove(gone);
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>furnace: the window, with copper in the fire; furnace:world: three furnaces, one cold, one burning and one done; furnace:empty.</summary>
    void DevFurnace(string what)
    {
        var w = _s.Outdoors;
        int x0 = w.Farm.X + 6, y0 = w.Farm.Y + 4;
        ClearLand(x0 - 4, y0 - 4, 14, 10);
        for (int i = 0; i < 3; i++) w.ObjectAt(x0 + i * 2, y0) = WorldObject.Placed(Smelting.Furnace);
        foreach (var (id, n) in new[] { ("copper_ore", 60), ("coal", 60), ("iron_ore", 24), ("gold_ore", 8), ("sand", 5) })
            if (ItemDb.Exists(id)) _s.Inventory.Add(id, n);
        var copper = RecipeDb.All.First(r => r.Output == "copper_bar");
        var iron = RecipeDb.All.First(r => r.Output == "iron_bar");
        _player.PlaceAt(x0 + 2, y0 + (what == "world" ? 3 : 1), 1);
        SnapCamera();
        if (what != "empty")
        {
            Smelting.Load(_s, w, x0 + 2, y0, copper, 7, _ev);
            Smelting.Load(_s, w, x0 + 4, y0, iron, 1, _ev);
            _s.Clock.Advance(26);
        }
        _ev.Clear();
        if (what != "world") OpenFurnace(new Point(x0 + 2, y0));
    }
}
