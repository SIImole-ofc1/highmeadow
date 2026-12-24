using Highmeadow.Core;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// Putting things down: Z drops one of what's in hand (Shift and Z the whole stack) and a stack
/// held in the backpack and clicked outside it is dropped too. Dropped things fly out in front of
/// the farmer, bounce and settle, and are picked up again by walking over them.
/// </summary>
public partial class PlayScene
{
    readonly GroundItems _ground = new();

    void UpdateDrops(float dt)
    {
        // Out of the backpack.
        foreach (var st in _backpack.Dropped)
        {
            // Not on a shop's floor: back into the bag (or, with no room for it, outside the door).
            int left = _s.World.IsSomebodys ? _s.Inventory.Add(st.Id, st.Count) : st.Count;
            if (_s.World.IsSomebodys) _hud.Info(NoLitter);
            if (left > 0) DropStack(st.Id, left);
        }
        _backpack.Dropped.Clear();

        // From the hand.
        if (_mode == Mode.Playing && In.Pressed(Keys.Z)) DropHeld(all: In.Shift);

        bool canPick = _mode is Mode.Playing && !_player.InAir && !_player.Hopping;
        if (_ground.Update(dt, _s, _player.Pos, canPick) is { } got)
        {
            if (got.Took > 0)
            {
                _hud.Pickup(got.Drop.Id, got.Took);
                Sfx("pickup", 0.5f, 0.1f);
                _s.Bump("picked_up", got.Took);
            }
            else _hud.Notice("Your bag is full.");
        }
        foreach (var at in _ground.Landed)
            Parts.Puff(at, 2, 3, new Color(225, 215, 195), 8, vary: true);
    }

    string NoLitter => _s.World.IsHome ? "Not on her floor!" : "Not on the shop floor!";

    /// <summary>Puts down what's in the farmer's hand: one of it, or all of it.</summary>
    void DropHeld(bool all)
    {
        if (_s.Inventory.SelectedStack is not { } held) return;
        // A summoning item stays in the bag until it's used.
        if (held.Def.Bound) _hud.Info($"The {held.Def.Name} stays in your bag. Lift it up out in the valley to call its boss.");
        else if (ItemDb.IsUnique(held.Id)) _hud.Info($"There's only one of those: {held.Def.Name} stays with you. (It may go in a chest.)");
        else if (_s.World.IsSomebodys) _hud.Info(NoLitter);
        else
        {
            int n = all ? held.Count : 1;
            held.Count -= n;
            if (held.Count <= 0) _s.Inventory.Slots[_s.Inventory.Selected] = null;
            DropStack(held.Id, n);
        }
    }

    /// <summary>Tosses a stack out in front of the farmer, where it lands and stays.</summary>
    void DropStack(string id, int count)
    {
        if (count <= 0) return;
        var d = Player.DirOffset(_player.Dir);
        var dir = new Vector2(d.X, d.Y);
        if (dir == Vector2.Zero) dir = new Vector2(0, 1);
        var from = _player.Pos + dir * 4;
        var drop = _s.Drop(id, count, from.X, from.Y);
        if (_s.World.IsSomebodys) return; // (it's waiting outside the door)
        float spread = ((float)Random.Shared.NextDouble() - 0.5f) * 30;
        _ground.Toss(drop, dir * 46 + new Vector2(-dir.Y, dir.X) * spread, mine: true);
        Sfx("swing", 0.4f, 0.15f);
    }

    void DrawDropsGround(SpriteBatch sb, Vector2 cam) => _ground.DrawGround(sb, _s.World, cam);

    void DrawDropsAir(SpriteBatch sb, Vector2 cam) => _ground.DrawAir(sb, _s.World, cam);
}
