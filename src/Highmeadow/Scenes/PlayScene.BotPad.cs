using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot with a controller in its hands and nothing else: it walks, runs, jumps, rolls, aims and works with it, sorts the
/// backpack, buys, writes, picks from both wheels, gives a button another job, and has it unplugged.
/// </summary>
public sealed partial class PlayScene
{
    static PadState PadOf(Vector2 left = default, Vector2 right = default, params Pb[] held)
    {
        var p = new PadState { Left = left, Right = right };
        foreach (var b in held) p.Set(b, true);
        return p;
    }

    IEnumerable<float> BotPad(Pb b, params Pb[] with)
    {
        if (with.Length > 0) { In.PadScript = PadOf(held: with); yield return 0.05f; }
        In.PadScript = PadOf(held: with.Append(b).ToArray());
        yield return 0.05f;
        In.PadScript = PadOf(held: with);
        yield return 0.05f;
        if (with.Length > 0) { In.PadScript = PadOf(); yield return 0.03f; }
    }

    IEnumerable<float> BotStick(Vector2 left, Vector2 right, float seconds)
    {
        In.PadScript = PadOf(left, right);
        yield return seconds;
        In.PadScript = PadOf();
        yield return 0.05f;
    }

    IEnumerable<float> BotPad()
    {
        _monsters.Clear();
        ClearHostile();
        _levelUp.Cut();
        _s.Clock.Minutes = 10 * 60;
        StandAtFightSpot();
        Pads.Pretend(PadKind.Xbox);
        In.Script = Array.Empty<Keys>();
        In.PadScript = PadOf();
        yield return 0.3f;
        BotCheck(Pads.InUse && PadMap.Page == null, "the controller plays, out in the valley");

        // ── On foot ──
        var from = _player.Pos;
        foreach (var x in BotStick(new(1, 0), default, 0.6f)) yield return x;
        float walked = _player.Pos.X - from.X;
        BotCheck(walked > 15, $"the left stick walks ({walked:0} px)");
        StandAtFightSpot();
        from = _player.Pos;
        foreach (var x in BotStick(new(0.45f, 0), default, 0.6f)) yield return x;
        float strolled = _player.Pos.X - from.X;
        BotCheck(strolled > 4 && strolled < walked * 0.75f, $"pushed half way, slower ({strolled:0} px)");
        StandAtFightSpot();
        foreach (var x in BotPad(Pb.LS)) yield return x;
        from = _player.Pos;
        foreach (var x in BotStick(new(1, 0), default, 0.6f)) yield return x;
        BotCheck(_player.Pos.X - from.X > walked * 1.2f, $"the stick pressed in: running ({_player.Pos.X - from.X:0} px)");
        StandAtFightSpot();
        yield return 0.6f;
        In.PadScript = PadOf(held: Pb.Y);
        yield return 0.12f;
        BotCheck(_player.InAir, "Y jumps");
        In.PadScript = PadOf();
        yield return 0.9f;
        In.PadScript = PadOf(new(1, 0), held: Pb.B);
        yield return 0.1f;
        BotCheck(_player.Rolling, "B rolls");
        In.PadScript = PadOf();
        yield return 0.8f;

        // ── What's in the hands, and what they do ──
        StandAtFightSpot();
        _s.Inventory.Selected = 3;
        foreach (var x in BotPad(Pb.RB)) yield return x;
        BotCheck(_s.Inventory.Selected == 4, "RB: the next item");
        foreach (var x in BotPad(Pb.LB)) yield return x;
        foreach (var x in BotPad(Pb.LB)) yield return x;
        BotCheck(_s.Inventory.Selected == 2, "LB: the one before");
        BotSelect("hoe");
        _s.Energy = _s.MaxEnergy;
        foreach (var way in new[] { new Vector2(1, 0), new Vector2(0, 0.8f), new Vector2(-0.6f, -0.6f) })
        {
            In.PadScript = PadOf(right: way);
            yield return 0.1f;
            var aim = _target - _player.Tile;
            BotCheck(_mouseAim && aim.X * way.X + aim.Y * way.Y > 1.5f && Reach(_target, _player.Tile) <= GameState.Reach, $"the right stick aims ({way.X}, {way.Y}): {aim.X}, {aim.Y} tiles from the farmer");
        }
        // On the farmer's own land, and the patch three steps away from them.
        In.PadScript = PadOf();
        var w = _s.Outdoors;
        var clear = Point.Zero;
        bool Bare(int x, int y) => w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y) && w.Layout.Owns(x, y);
        foreach (var land in w.Layout.Owned)
            for (int y = land.Y + 1; y < land.Y + land.H && clear == Point.Zero; y++)
                for (int x = land.X + 1; x < land.X + land.W && clear == Point.Zero; x++)
                    foreach (var d in new[] { new Point(3, 0), new Point(-3, 0), new Point(0, 3) })
                        if (w.IsClear(x, y) && w.IsClear(x, y - 1) && Bare(x + d.X, y + d.Y))
                        {
                            clear = d;
                            _player.PlaceAt(x, y, 0);
                            break;
                        }
        yield return 0.6f;
        BotCheck(clear != Point.Zero, "found a patch of our own to hoe");
        if (clear != Point.Zero)
        {
            var spot = _player.Tile + clear;
            var push = clear.ToVector2() / GameState.Reach;
            In.PadScript = PadOf(right: push);
            yield return 0.08f;
            In.PadScript = PadOf(right: push, held: Pb.X);
            yield return 0.1f;
            In.PadScript = PadOf(right: push);
            yield return 0.6f;
            BotCheck(_s.Outdoors.GroundAt(spot.X, spot.Y) == Ground.Tilled, $"X hoed the patch it aimed at, {clear.X}, {clear.Y} away ({_s.SelectedItem?.Id}, {_target - _player.Tile}, {_s.Outdoors.GroundAt(spot.X, spot.Y)}, {_hud.LastNotice})");
        }
        BotPicture("pad-valley");
        In.PadScript = PadOf();
        StandAtFightSpot();
        yield return 0.1f;
        bool lit = _player.TorchLit;
        foreach (var x in BotPad(Pb.Left)) yield return x;
        BotCheck(_s.Inventory.Torch == null || _player.TorchLit != lit, "left on the cross: the torch");
        foreach (var x in BotPad(Pb.Left)) yield return x;

        // ── The backpack ──
        _s.Inventory.Slots[9] = new ItemStack("wood", 9);
        _s.Inventory.Slots[10] = null;
        _s.Inventory.Slots[11] = null;
        foreach (var x in BotPad(Pb.Back)) yield return x;
        BotCheck(_mode == Mode.Backpack, "the small button on the left opens the backpack");
        yield return 1.4f;
        foreach (var x in BotPad(Pb.RB)) yield return x;
        BotCheck(_backpack.OpenTab == Backpack.Tab.Craft, "RB: its next page");
        foreach (var x in BotPad(Pb.LB)) yield return x;
        BotCheck(_backpack.OpenTab == Backpack.Tab.Bag, "LB: back");
        yield return 0.4f;
        for (int i = 0; i < 9; i++) foreach (var x in BotPad(Pb.Right)) yield return x;
        BotCheck(_backpack.Chosen(_s)?.Id == "wood", $"nine to the right, on the wood ({_backpack.Chosen(_s)?.Id ?? "nothing"})");
        yield return 0.5f;
        BotPicture("pad-bag");
        foreach (var x in BotPad(Pb.X)) yield return x;
        foreach (var x in BotPad(Pb.Right)) yield return x;
        yield return 0.2f;
        BotPicture("pad-bag-lifted");
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_s.Inventory.Slots[9]?.Count == 4 && _s.Inventory.Slots[10]?.Count == 5, $"X took half, A put it down beside it ({_s.Inventory.Slots[9]?.Count} and {_s.Inventory.Slots[10]?.Count})");
        foreach (var x in BotPad(Pb.A)) yield return x;
        foreach (var x in BotPad(Pb.Left)) yield return x;
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_s.Inventory.Slots[9]?.Count == 9 && _s.Inventory.Slots[10] == null, "and back together again");
        int stars = _s.Favourites.Count;
        foreach (var x in BotPad(Pb.Y)) yield return x;
        BotCheck(_s.Favourites.Count == stars + 1, "Y gave it a star");
        foreach (var x in BotPad(Pb.RT)) yield return x;
        BotCheck(_s.Inventory.Slots[9] == null, "RT threw it away");
        // With the pointer, to a tab.
        In.PadScript = PadOf(right: new(0.3f, -0.9f));
        yield return 0.12f;
        BotCheck(In.Pointing && In.MouseInView, "the right stick brings out a pointer");
        In.PadScript = PadOf();
        yield return 0.1f;
        foreach (var x in BotPad(Pb.Down)) yield return x;
        BotCheck(!In.Pointing, "the cross puts it away");
        foreach (var x in BotPad(Pb.B)) yield return x;
        yield return 0.2f;
        BotCheck(_mode == Mode.Playing, "B closes it");
        yield return 1.2f;

        // ── The wheels ──
        foreach (var x in BotPad(Pb.Up)) yield return x;
        yield return 0.4f;
        BotCheck(_mode == Mode.Wheel && !_wheel.OnPages, "up on the cross: the action wheel, and it stays");
        foreach (var x in BotStick(new(-1, 0), default, 0.1f)) yield return x;
        BotPicture("pad-wheel");
        foreach (var x in BotPad(Pb.A)) yield return x;
        yield return 0.3f;
        foreach (var x in BotStick(default, new(0.4f, -0.9f), 0.1f)) yield return x;
        BotPicture("pad-emotes");
        _lastEmoteT = 99;
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_mode == Mode.Playing && _lastEmoteT < 1, $"an emote from its outer ring ({_wheel.Picked})");
        yield return 1.5f;
        _player.StandUp();
        yield return 0.3f;
        foreach (var x in BotPad(Pb.Down)) yield return x;
        yield return 0.4f;
        BotCheck(_mode == Mode.Wheel && _wheel.OnPages, "down on the cross: the wheel of pages");
        foreach (var x in BotPad(Pb.Right)) yield return x;
        foreach (var x in BotPad(Pb.Right)) yield return x;
        BotPicture("pad-pages");
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_mode == Mode.Skills, "two steps round it: the level-up tree");
        yield return 0.6f;
        foreach (var x in BotPad(Pb.B)) yield return x;
        BotCheck(_mode == Mode.Playing, "and B goes back to the valley");
        foreach (var x in BotPad(Pb.Down)) yield return x;
        yield return 0.3f;
        foreach (var x in BotPad(Pb.B)) yield return x;
        BotCheck(_mode == Mode.Playing, "B closes a wheel, too, and nothing's done");
        foreach (var x in BotPad(Pb.Down)) yield return x;
        yield return 0.4f;
        foreach (var x in BotStick(default, new(0.4f, -0.9f), 0.1f)) yield return x;
        BotPicture("pad-pages-outer");
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_mode == Mode.Skills && _onPowers, $"up with the right stick, and A: the page of superpowers ({_mode})");
        yield return 0.6f;
        BotPicture("pad-powers");
        foreach (var x in BotPad(Pb.B)) yield return x;
        BotCheck(_mode == Mode.Playing, "B goes back again");
        yield return 0.3f;

        // ── The shop ──
        _s.Gold = 5000;
        OpenShop(null);
        yield return 0.4f;
        int gold = _s.Gold, had = _s.Inventory.Count("radish_seeds");
        foreach (var x in BotPad(Pb.A)) yield return x;
        BotCheck(_s.Inventory.Count("radish_seeds") == had + 1 && _s.Gold != gold, $"A buys one ({_s.Inventory.Count("radish_seeds") - had}, for {gold - _s.Gold}g)");
        foreach (var x in BotPad(Pb.A, Pb.LT)) yield return x;
        BotCheck(_s.Inventory.Count("radish_seeds") == had + 6, "with LT held, five");
        foreach (var x in BotPad(Pb.B)) yield return x;
        BotCheck(_mode == Mode.Playing, "B leaves the shop");
        yield return 0.3f;

        // ── Writing ──
        OpenChat();
        yield return 0.3f;
        BotCheck(In.Board.Open, "the letters come up with the chat");
        foreach (var b in new[] { Pb.Right, Pb.A, Pb.Right, Pb.Right, Pb.Up, Pb.A, Pb.Y, Pb.X }) foreach (var x in BotPad(b)) yield return x;
        BotPicture("pad-letters");
        BotCheck(_chatText == "hi", $"h, i, a space and one back: \"{_chatText}\"");
        foreach (var x in BotPad(Pb.B)) yield return x;
        yield return 0.2f;
        BotCheck(_mode == Mode.Playing && !In.Board.Open, "B puts the letters away, and the chat with them");

        // ── The pause menu, and another job for a button ──
        foreach (var x in BotPad(Pb.Start)) yield return x;
        BotCheck(_mode == Mode.Pause, "the small button on the right pauses");
        yield return 0.5f;
        foreach (var x in BotPad(Pb.B)) yield return x;
        yield return 0.8f;
        _settings.Open();
        _mode = Mode.Settings;
        yield return 0.6f;
        for (int i = 0; i < SettingsMenu.ControllerTab; i++) foreach (var x in BotPad(Pb.RB)) yield return x;
        for (int i = 0; i < 7; i++) foreach (var x in BotPad(Pb.Down)) yield return x;
        var a = PadMap.World[(int)Pb.A];
        foreach (var x in BotPad(Pb.Right)) yield return x;
        BotPicture("pad-settings");
        BotCheck(PadMap.World[(int)Pb.A] == a + 1, $"A does something else now: {PadMap.Name(PadMap.World[(int)Pb.A])}");
        foreach (var x in BotPad(Pb.Left)) yield return x;
        BotCheck(PadMap.World[(int)Pb.A] == a, "and what it did before again");
        _g.Settings.PadButtons = new();
        _g.ApplyPadSettings();
        foreach (var x in BotPad(Pb.B)) yield return x;
        foreach (var x in BotPad(Pb.B)) yield return x;
        yield return 0.8f;
        BotCheck(_mode == Mode.Playing, $"back out to the valley ({_mode})");

        // ── Yes and back the other way round: the buttons and their signs ──
        _g.Settings.PadSwapYes = true;
        _g.ApplyPadSettings();
        foreach (var x in BotPad(Pb.Start)) yield return x;
        yield return 0.8f;
        BotCheck(PadMap.SignsOf("Enter") is [(int)Pb.B] && PadMap.SignsOf("Esc") is [(int)Pb.A], "swapped: the signs are, too");
        foreach (var x in BotPad(Pb.A)) yield return x;
        yield return 0.8f;
        BotCheck(_mode == Mode.Playing && PadMap.SignsOf("E") is [(int)Pb.A], $"A goes back now, and in the valley all is as it was ({_mode})");
        _g.Settings.PadSwapYes = false;
        _g.ApplyPadSettings();

        // ── What it's called, and how it shakes ──
        BotCheck(PadMap.Words("Press E to talk, hold C or E to water") == "Press A to talk, hold X to water", $"the texts name its buttons: {PadMap.Words("Press E to talk, hold C or E to water")}");
        foreach (var kind in Enum.GetValues<PadKind>())
        {
            Pads.Pretend(kind);
            var wide = Tips.All.Select(PadMap.Words).Where(t => Gfx.Font.Wrap(t, 300).Count > 4).ToList();
            BotCheck(wide.Count == 0 && PadMap.SignsOf("E") is { Length: 1 } && PadMap.SignsOf("K") != null, $"{kind}: signs for every key, and the tips still fit");
        }
        Pads.Pretend(PadKind.Xbox);
        yield return 0.6f;
        _player.HurtFlash = 0.3f;
        _shake = 0.4f;
        yield return 0.04f;
        BotCheck(Pads.Shaking > 0.3f, $"a blow shakes it ({Pads.Shaking:0.0})");
        yield return 0.7f;
        BotCheck(Pads.Shaking <= 0, "and it's still again");

        // ── Pulled out in the middle of it, and the keys take over ──
        Pads.DropOut();
        yield return 0.1f;
        BotCheck(Together || _mode == Mode.Pause, "unplugged: the game waits");
        In.PadScript = null;
        yield return 0.6f;
        foreach (var x in BotPress(Keys.Escape)) yield return x;
        yield return 0.6f;
        BotCheck(_mode == Mode.Playing && !Pads.InUse && PadMap.SignsOf("E") != null && Gfx.KeyCapWidth("E") == Math.Max(9, Gfx.Font.Measure("E") + 5), "a key, and the keys are back on the screen");
        In.Script = null;
        _s.Inventory.Slots[9] = null;
    }
}
