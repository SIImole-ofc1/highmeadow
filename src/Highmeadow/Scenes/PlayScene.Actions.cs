using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>What the farmer does with their hands: tools, watering, seeds, fishing, the sword, interacting and building.</summary>
public sealed partial class PlayScene
{
    Point _target;
    bool _mouseAim;
    float _impact = -1;   // time until a tool swing lands
    Point _impactTile;
    float _useCooldown;
    Vector2 _eventOrigin;
    bool _useLocked;      // a button still held from closing a menu must be let go before it does anything
    bool _interactUsed;   // E went to opening or talking to something, so holding it doesn't water too
    float _slash = -1;    // time until a sword swing lands
    int _slashDamage;
    Vector2 _knock;       // a monster's push on the farmer, fading out
    float _rightHold = -1; // how long the right button has been held, or -1
    const float WheelDelay = 0.22f;

    // Placing a new building.
    Blueprint? _placing;
    Point _ghost;
    bool _ghostMouse;

    static Vector2 TileCenter(Point t) => new(t.X * 16 + 8, t.Y * 16 + 8);

    static int Reach(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    Point MouseTile()
    {
        var cam = BaseCam;
        float z = RoomZoom;
        return new Point((int)MathF.Floor((In.Mouse.X / z + cam.X) / 16f), (int)MathF.Floor((In.Mouse.Y / z + cam.Y) / 16f));
    }

    bool _devHoldJump; // dev shots: jump as if the key were held

    /// <summary>The farmer's feet came down from a jump: a thump, and bare tilled soil trodden back to grass.</summary>
    void OnLand()
    {
        // A harder landing squashes deeper and throws up more dust.
        float hard = Math.Clamp(_player.LandSpeed / 140f, 0.5f, 1.6f);
        _player.Bounce.Kick(-2.8f * hard);
        if (hard > 1.05f && !_player.Wading && !_player.Swimming && !_player.OnIce) Parts.Puff(_player.Pos, (int)(4 * hard), 6, new Color(225, 215, 195), 16, vary: true);
        if (SplashLanding())
        {
            var at = _player.Tile;
            if (_s.TreadDown(at.X, at.Y, _ev)) HandleEvents();
            return;
        }
        Sfx("land", 0.4f, 0.1f);
        if (!_player.Wading) Parts.Puff(_player.Pos, 5, 7, new Color(225, 215, 195), 22, vary: true);
        if (_player.HighLanding)
        {
            // Down from a double jump: a thump and a ring of dust.
            Sfx("bigland", 0.5f, 0.1f);
            Parts.Burst(_player.Pos, new Color(170, 150, 120), 10, 50, 15, 1);
            _shake = Math.Max(_shake, 0.08f);
        }
        var t = _player.Tile;
        if (_s.TreadDown(t.X, t.Y, _ev)) HandleEvents();
    }

    bool MouseOnHud => In.MouseInView && !Pads.InUse && _hud.Covers(In.Mouse);

    // ───────────────────────── Each frame ─────────────────────────

    void UpdateActions(float dt)
    {
        var w = _s.World;
        if (Ambushed) return;   // a mimic has the farmer in its jaws
        if (Webbed) return;     // stuck fast in a weaver's web
        if (Soaking) return;    // up to the neck in hot water
        if (_player.Riding)
        {
            UpdateRiding(dt);
            return;
        }

        // Hotbar. Locked mid-swing so the tool can't change under the farmer's hands.
        bool clickedHud = false;
        if (!_player.Busy && _impact < 0 && !_fishing.Active && !MakingMusic)
        {
            int before = _s.Inventory.Selected;
            int k = In.SlotKey();
            if (k >= 0) _s.Inventory.Selected = k;
            if (In.NextSlot || In.Wheel < 0) _s.Inventory.Selected++;
            if (In.PrevSlot || In.Wheel > 0) _s.Inventory.Selected--;
            if (In.LeftPressed && MouseOnHud)
            {
                clickedHud = true;
                int slot = _hud.SlotUnder(In.Mouse);
                if (slot >= 0) _s.Inventory.Selected = slot;
            }
            if (_s.Inventory.Selected != before) Sfx("select", 0.5f);
        }

        // Walking and jumping. Moving while the line is out reels it in.
        var move = _botMove ?? In.Move;
        if (_fishing.Active && _fishing.State is FishingGame.Stage.Casting or FishingGame.Stage.Waiting && move.LengthSquared() > 0.3f)
            StopFishing();
        if (_fishing.Active) move = Vector2.Zero;
        // (Eating, drinking, smoking and making music all go on the run.)
        bool still = AtTheLine;
        if (still) move = Vector2.Zero;
        bool jump = (In.JumpPressed || _botJump) && !still;
        _botJump = false;
        _player.CanDouble = _s.Has("light_feet");
        if (_player.OnHorse) _player.CanDouble = false;
        if (jump && !_fishing.Active && !Spinning && _player.Jump())
        {
            _s.Signal("jumped");
            if (_player.DoubleJumped)
            {
                // The second jump: a puff of magic under the feet, and up over the treetops.
                Sfx("doublejump", 0.6f, 0.08f);
                var feet = _player.Pos - new Vector2(0, _player.Z);
                Parts.Burst(feet, Hex(0xBFE8FF), 10, 45, 10, 1);
                Parts.Sparkle(feet, Hex(0xFFF4C0), 4);
            }
            else
            {
                Sfx("jump", 0.45f, 0.1f);
                _player.Bounce.Kick(2.2f);
                if (!_player.Wading) Parts.Puff(_player.Pos, 4, 5, new Color(225, 215, 195), 14, vary: true);
            }
        }
        bool roll = (In.RollPressed || _botRoll) && !still && !MakingMusic;
        _botRoll = false;
        if (roll && !_fishing.Active && !_player.OnHorse && _player.Roll(move))
        {
            _s.Signal("rolled");
            Sfx("swing", 0.5f, 0.1f);
            Parts.Dust(_player.Pos, new Color(170, 150, 120), -1);
            _slash = -1;
            _cast = -1;
        }
        PowerKeys(still);
        if (Spinning || _dash != null) move = Vector2.Zero;
        _player.JumpHeld = _bot != null || _devHoldJump || In.JumpHeld;
        _player.Update(dt, move, In.RunHeld || _devRun != null || _devGallop, w, OnStep, OnLand);
        if (_player.Skidded)
        {
            // Heels dug in: a spray of dust (or ice chips) thrown back the way they were going.
            var back = -Vector2.Normalize(_player.Velocity);
            Parts.Dust(_player.Pos + back * 3, _player.OnIce ? new Color(220, 236, 248) : new Color(170, 150, 120), back.X < 0 ? -1 : 1);
            Parts.Puff(_player.Pos, 3, 5, new Color(225, 215, 195), 10, vary: true);
            _g.Audio.Play(_player.OnIce ? "step_stone" : "step_dirt", 0.45f, 0.2f);
        }
        UpdateWater(dt);
        UpdateHurt(dt);
        UpdateSpin(dt);
        UpdatePowers(dt);
        if (_player.HopStarted) Sfx("jump", 0.3f, 0.15f);
        if (_knock.LengthSquared() > 1)
        {
            _player.Push(w, _knock * dt);
            _knock *= MathF.Pow(0.02f, dt);
        }
        UpdateTarget();
        CheckDoors(move);
        if (_mode != Mode.Playing && _mode != Mode.FadeIn) return;
        if (Spinning) return;   // no tools or blows mid-whirl

        if (_fishing.Active)
        {
            UpdateFishing(dt);
            return;
        }

        _useCooldown -= dt;
        if (_useLocked && !In.UseHeld && !In.LeftDown && !In.InteractHeld) _useLocked = false;
        if (!In.InteractHeld) _interactUsed = false;

        // The right mouse button: a quick click interacts, holding it opens the action wheel.
        bool rightClick = false;
        if (In.RightPressed && In.MouseInView && !MouseOnHud) _rightHold = 0;
        if (_rightHold >= 0)
        {
            if (In.RightDown)
            {
                _rightHold += dt;
                if (_rightHold >= WheelDelay)
                {
                    _rightHold = -1;
                    OpenWheel();
                    return;
                }
            }
            else
            {
                rightClick = true;
                _rightHold = -1;
            }
        }

        // Interacting comes first: E on a door, a chest, a crop or an animal does that, not the tool.
        bool interact = In.InteractPressed || rightClick;
        if (still || MakingMusic || _putDown) return;   // (and the hands are busy)
        // Something to eat, to drink or to smoke is best sitting down: no need to get up for it.
        bool comfy = _player.Sitting && !interact && _s.SelectedItem is { } treat && (treat.Kind == ItemKind.Food || treat.Id == "cigarette" || Minstrel.Of(treat.Id) != null || Minstrel.IsHorn(treat.Id));
        // Nor for a word with somebody.
        if (_player.Sitting && interact && !_useLocked && TalkToSomebody())
        {
            _interactUsed = true;
            return;
        }
        if (_player.Sitting && !comfy && (interact || In.UsePressed || (In.LeftPressed && !clickedHud)))
        {
            // Any button gets the farmer back on their feet first.
            _player.StandUp();
            _useLocked = true;
            _interactUsed = true;
            return;
        }
        if (interact && !_player.Busy && !_useLocked && Interact())
        {
            _interactUsed = true;
            return;
        }

        UseHeldItem(clickedHud, interact);

        if (_impact >= 0)
        {
            _impact -= dt;
            if (_impact < 0) Impact();
        }
        if (_slash >= 0)
        {
            _slash -= dt;
            if (_slash < 0) SlashLands();
        }
        if (_cast >= 0)
        {
            _cast -= dt;
            if (_cast < 0) CastLands();
        }
    }


    /// <summary>
    /// The tile the farmer works on: the one under the mouse when it's within reach (up to four tiles),
    /// otherwise the one in front of them.
    /// </summary>
    void UpdateTarget()
    {
        var pt = _player.Tile;
        _target = _player.Facing;
        _mouseAim = false;
        if (_bot != null && In.PadScript == null || !In.MouseInView || In.MouseIdle > 3f || MouseOnHud) return;
        var mt = MouseTile();
        if (Reach(mt, pt) <= GameState.Reach)
        {
            _target = mt;
            _mouseAim = true;
        }
    }

    // ───────────────────────── Using the held item ─────────────────────────

    void UseHeldItem(bool clickedHud, bool interactPressed)
    {
        var item = _s.SelectedItem;
        if (item == null || _useLocked || _player.Busy || _impact >= 0 || _slash >= 0 || _cast >= 0 || _useCooldown > 0) return;

        bool click = In.LeftPressed && !MouseOnHud && !clickedHud;
        bool clickHeld = In.LeftDown && !MouseOnHud && !clickedHud;
        bool pressed = In.UsePressed || click;
        bool held = In.UseHeld || clickHeld;
        if (_player.Swimming)
        {
            if (pressed) _hud.Info("Not while swimming: get back on the bank first.");
            return;
        }

        if (UseBarding(item, pressed)) return;
        // Eating and drinking are done in the saddle; for everything else it's down on one's feet.
        if (_player.OnHorse && pressed && item.Kind != ItemKind.Food)
        {
            GetOffTheHorse();
            _useCooldown = 0.12f;
            return;
        }
        if (_player.OnHorse && item.Kind != ItemKind.Food) return;
        if (UsePastime(item, pressed) || UseSummon(item, pressed) || UseHeirloom(item, pressed)) return;
        switch (item)
        {
            case { Tool: ToolType.WateringCan }:
                // Hold C, E or the mouse button: the can moves from dry patch to dry patch by itself.
                bool ePressed = interactPressed && !_interactUsed;
                bool eHeld = In.InteractHeld && !_interactUsed;
                Water(item, pressed || ePressed, held || eHeld);
                return;
            case { Tool: ToolType.FishingRod }:
                if (pressed && !_player.InAir) StartFishing(item);
                return;
            case { IsStaff: true }:
                if (pressed || held) Cast(item);
                return;
            case { Kind: ItemKind.Weapon }:
                if (pressed || held) Slash(item);
                return;
            case { IsTool: true }:
                if (_player.InAir) return;
                if (pressed || held) Swing(item, _target);
                return;
            case { Kind: ItemKind.Seed }:
                if (!(pressed || held)) return;
                var spot = SoilToSow(item);
                if (spot == null)
                {
                    if (pressed) _s.UseSelected(_target.X, _target.Y, _ev);
                    _useCooldown = 0.15f;
                    return;
                }
                _player.FaceTile(spot.Value);
                _eventOrigin = TileCenter(spot.Value);
                _s.UseSelected(spot.Value.X, spot.Value.Y, _ev);
                _useCooldown = 0.12f;
                return;
            case { IsPlaceable: true }:
                // Hold to lay a row of fences or torches; the reason it won't go somewhere shows on a press.
                if (pressed || (held && _s.CantPlace(item, _target.X, _target.Y) == null))
                {
                    _player.FaceTile(_target);
                    _s.UseSelected(_target.X, _target.Y, _ev);
                    _useCooldown = 0.18f;
                }
                return;
            default:
                if (!pressed || item.Kind == ItemKind.Food && _player.Chewing) return;
                _eventOrigin = _player.Pos;
                _s.UseSelected(_target.X, _target.Y, _ev);
                _useCooldown = 0.35f;
                return;
        }
    }

    void Swing(ItemDef item, Point tile)
    {
        _player.FaceTile(tile);
        // The Swift Can perk: watering swings go twice as quick.
        // (And a better hoe is quicker than a plain one.)
        float speed = item.Tool == ToolType.WateringCan && _s.Has("swift_can") ? 2 : item.Tool == ToolType.Hoe ? GameState.HoeSpeed(item) : 1;
        _player.StartSwing(item.Id, item.Tool, speed);
        _impact = ImpactDelay / speed;
        _impactTile = tile;
        Sfx("swing", 0.35f, 0.1f);
    }

    void Impact()
    {
        var item = _s.SelectedItem;
        _eventOrigin = TileCenter(_impactTile);
        _s.UseSelected(_impactTile.X, _impactTile.Y, _ev);
        if (item?.Tool == ToolType.Scythe) ScytheMonsters(_impactTile);
    }

    /// <summary>
    /// Watering: every patch of dry soil gets water once, and the can stops there. Holding the button
    /// carries on to the next dry patch within reach, the one aimed at first, then the nearest.
    /// </summary>
    void Water(ItemDef can, bool pressed, bool held)
    {
        if (!(pressed || held) || _player.InAir) return;
        var t = _target;

        if (pressed && _s.CanRefillAt(t.X, t.Y))
        {
            Swing(can, t);
            return;
        }

        (int X, int Y)? spot = _s.NeedsWater(t.X, t.Y)
            ? (t.X, t.Y)
            : _s.NextDrySoil(_player.Tile.X, _player.Tile.Y, t.X, t.Y);
        if (spot == null)
        {
            if (pressed)
            {
                _hud.Notice(_s.World.IsInterior && !_s.World.IsGreenhouse ? "Nothing in here needs water." : "Every patch of soil in reach is watered.", 1.6f);
                _useCooldown = 0.4f;
            }
            return;
        }
        if (_s.Water <= 0 || _s.Energy < 1f)
        {
            // Let the game say why, once per press, instead of every swing.
            if (pressed) _s.UseSelected(spot.Value.X, spot.Value.Y, _ev);
            _useCooldown = 0.4f;
            return;
        }
        Swing(can, new Point(spot.Value.X, spot.Value.Y));
    }

    /// <summary>Holding seeds plants the aimed tile, then the nearest empty soil within reach.</summary>
    Point? SoilToSow(ItemDef seed)
    {
        var w = _s.World;
        var crop = seed.CropId != null ? CropDb.Get(seed.CropId) : null;
        // Out of season, seeds only go where it's warm: next to a fire in winter.
        bool cold = crop != null && !crop.GrowsIn(_s.Clock.Season);
        bool Empty(int x, int y) => w.InBounds(x, y) && w.GroundAt(x, y) == Ground.Tilled && w.IsClear(x, y) && w.CropAt(x, y) == null
            && (crop == null || _s.GrowsHere(crop, x, y));
        if (Empty(_target.X, _target.Y) || (cold && w.InBounds(_target.X, _target.Y) && w.GroundAt(_target.X, _target.Y) == Ground.Tilled
            && w.IsClear(_target.X, _target.Y) && w.CropAt(_target.X, _target.Y) == null)) return _target;
        if (!In.UseHeld && !In.LeftDown) return null;
        if (cold && _s.Clock.Season != Season.Winter && !w.EverBlooms(_target.X, _target.Y)) return null;
        var me = _player.Tile;
        Point? best = null;
        float bestScore = float.MaxValue;
        for (int y = me.Y - GameState.Reach; y <= me.Y + GameState.Reach; y++)
            for (int x = me.X - GameState.Reach; x <= me.X + GameState.Reach; x++)
            {
                if (!Empty(x, y)) continue;
                float score = Vector2.Distance(new Vector2(x, y), new Vector2(_target.X, _target.Y)) + 0.5f * Reach(new Point(x, y), me);
                if (score < bestScore) (best, bestScore) = (new Point(x, y), score);
            }
        return best;
    }

    // ───────────────────────── Fishing ─────────────────────────

    void StartFishing(ItemDef rod)
    {
        var w = _s.World;
        if (PondAhead() is { } own)
        {
            CastInPond(rod, own);
            return;
        }
        Point? water = null;
        if (w.GroundAt(_target.X, _target.Y) == Ground.Water && _target != _player.Tile) water = _target;
        else
        {
            var d = Player.DirOffset(_player.Dir);
            for (int i = 1; i <= GameState.Reach && water == null; i++)
            {
                var p = _player.Tile + new Point(d.X * i, d.Y * i);
                if (w.GroundAt(p.X, p.Y) == Ground.Water) water = p;
            }
        }
        if (water == null)
        {
            _hud.Notice("Face a pond or the stream to cast your line.", 2f);
            Sfx("fail", 0.4f);
            _useCooldown = 0.4f;
            return;
        }
        // The line goes out over open water, up to three tiles, not just into the edge.
        {
            var d = Player.DirOffset(_player.Dir);
            var at = water.Value;
            for (int i = 0; i < 2; i++)
            {
                var next = at + new Point(d.X, d.Y);
                if (w.GroundAt(next.X, next.Y) != Ground.Water || Vector2.Distance(_player.Pos, new Vector2(next.X * 16 + 8, next.Y * 16 + 8)) > 56) break;
                at = next;
            }
            water = at;
        }
        _fishedPond = 0;
        CastLine(rod, water.Value, new Vector2(water.Value.X * 16 + 8, water.Value.Y * 16 + 9), null);
    }

    /// <summary>The pond of the farmer's own that the line would fall into: the one aimed at, or the first straight ahead.</summary>
    (Building Pond, Point At)? PondAhead()
    {
        var w = _s.World;
        if (w.IsInterior) return null;
        if (_target != _player.Tile && w.BuildingAt(_target.X, _target.Y) is { Kind: BuildingKind.FishPond } aimed) return (aimed, _target);
        var d = Player.DirOffset(_player.Dir);
        for (int i = 1; i <= GameState.Reach; i++)
        {
            var p = _player.Tile + new Point(d.X * i, d.Y * i);
            if (w.BuildingAt(p.X, p.Y) is { Kind: BuildingKind.FishPond } ahead) return (ahead, p);
        }
        return null;
    }

    /// <summary>The pond the line is out in (its id), or 0.</summary>
    int _fishedPond;

    /// <summary>A line out into the farmer's own pond: whoever lives there bites, and if nobody does, something wild.</summary>
    void CastInPond(ItemDef rod, (Building Pond, Point At) own)
    {
        bool ice = _s.Clock.Season == Season.Winter;
        var (x, y) = Homestead.PondCast(own.Pond, own.At.X, own.At.Y, ice);
        if (Vector2.Distance(new Vector2(x, y), _player.Pos) > 76)
        {
            _hud.Notice(ice ? "It's frozen over. There's a hole in the ice off the end of the jetty: walk out there." : "Too far from the water. Walk out on the jetty!", 2.4f);
            Sfx("fail", 0.4f);
            _useCooldown = 0.4f;
            return;
        }
        int id = own.Pond.Id;
        _fishedPond = id;
        CastLine(rod, own.At, new Vector2(x, y), () => _s.Outdoors.BuildingById(id) is { } pond ? Homestead.Biting(pond, _rng) : null);
    }

    /// <summary>Out goes the line. Every cast takes a bait from the bag.</summary>
    void CastLine(ItemDef rod, Point toward, Vector2 water, Func<FishDef?>? kept)
    {
        var bait = _s.TakeBait(_ev);
        if (bait == null)
        {
            Sfx("fail", 0.4f);
            _useCooldown = 0.5f;
            return;
        }
        _player.FaceTile(toward);
        _player.StartSwing(rod.Id, ToolType.FishingRod);
        _player.Holding = rod.Id;
        _fishing.Cast(_player.RodTip, water, bait, rod.Id == ShopGrowth.SilverRod ? 1 : rod.Tier, kept);
        Sfx("swing", 0.4f, 0.1f);
        int left = _s.Inventory.Count(bait);
        _hud.Notice($"Baited with {ItemDb.Get(bait).Name.ToLowerInvariant()}{(left > 0 ? $" ({left} left)" : ", the last of it")}.", 1.6f);
    }

    /// <summary>A fish just landed, to hold up high once it's flown out of the water.</summary>
    string? _trophy;

    void UpdateFishing(float dt)
    {
        bool held = In.UseHeld || In.LeftDown || In.InteractHeld;
        bool pressed = In.UsePressed || In.LeftPressed || In.InteractPressed;
        var fish = _fishing.Update(dt, held, pressed, _s, (n, v) => Sfx(n, v), text => _hud.Notice(text, 2.5f));
        _player.RodBend = _fishing.Bend;
        if (_fishing.Splash > 0) Parts.Splash(_fishing.Bobber, _fishing.Splash);
        _view.Renderer.PondFloat = _fishedPond != 0 && _fishing.State is FishingGame.Stage.Waiting or FishingGame.Stage.Bite ? _fishing.Bobber : null;
        if (_fishing.State == FishingGame.Stage.Hooked && _fishing.Splash >= 10)
        {
            _shake = Math.Max(_shake, 0.12f);
            _hud.Hush();   // (what bait it was doesn't matter any more, and the reel's hint stands there)
        }
        if (fish != null)
        {
            _eventOrigin = _fishing.Bobber;
            int had = _s.Inventory.Count(fish.Id);
            // (Out of the farmer's own pond it's one fewer in there, unless a friend was quicker with the last one.)
            if (_fishedPond != 0 && _s.Outdoors.BuildingById(_fishedPond) is { } pond) Homestead.Land(pond, fish.Id);
            _s.Catch(fish, _ev);
            if (_s.Inventory.Count(fish.Id) > had) _trophy = fish.Id;
        }
        if (!_fishing.Active)
        {
            _player.Holding = null;
            _player.RodBend = 0;
            _useCooldown = 0.3f;
            if (_trophy != null)
            {
                _player.HoldUp(_trophy);
                Sfx("trophy", 0.8f);
                Parts.Sparkle(_player.Pos - new Vector2(0, 34), Gfx.Gold, 6);
                _trophy = null;
            }
        }
    }

    void StopFishing()
    {
        if (!_fishing.Active && _player.Holding == null) return;
        _fishing.Cancel();
        _view.Renderer.PondFloat = null;
        _player.Holding = null;
        _player.RodBend = 0;
        _trophy = null;
    }

    // ───────────────────────── The sword ─────────────────────────

    /// <summary>
    /// Swings the sword. Held down, it slashes again as soon as each swing ends, back and forth, and
    /// the farmer can walk while doing it. It turns to face the mouse, else the way the keys point,
    /// else a monster close by.
    /// </summary>
    void Slash(ItemDef sword)
    {
        var move = _botMove ?? In.Move;
        if (_mouseAim) _player.FaceTile(_target);
        else if (move.LengthSquared() > 0.1f) _player.FaceMove(move);
        else if (NearestMonster(_player.Pos, 36) is { } m) _player.FaceToward(m.Center);
        float slow = sword.Enchant switch { Enchant.Quick => 0.55f, Enchant.Wide => 1.6f, _ => 1 };
        _player.StartSlash(sword.Id, slow);
        _slash = 0.08f * slow;
        _blade = sword.Enchant;
        _slashDamage = Math.Max(1, sword.Damage) + (_s.Has("swordplay") ? 1 : 0) + (int)_s.Bonus(Boost.MeleeDamage);
        Sfx("swing", 0.5f, 0.15f);
    }

    /// <summary>The blade comes round: everything in front of the farmer gets hit.</summary>
    void SlashLands()
    {
        var d = Player.DirOffset(_player.Dir);
        var center = _player.Pos + new Vector2(d.X * 13, d.Y * 13 - 6);
        // A greatsword reaches further round, and shoves harder.
        float reach = _blade == Enchant.Wide ? 24 : 13, push = _blade == Enchant.Wide ? 190 : 130;
        int hits;
        if (_blade == Enchant.Sun)
        {
            // Whatever belongs to the dark takes half as much again.
            var once = new HashSet<object>();
            hits = HitMonsters(_slashDamage + (_slashDamage + 1) / 2, center, reach, push, sword: true, once: once, only: m => HatesTheSun(m.Kind), also: m => Parts.Sparkle(m.Center, new Color(255, 236, 150), 5));
            hits += HitMonsters(_slashDamage, center, reach, push, sword: true, once: once);
        }
        else hits = HitMonsters(_slashDamage, center, reach, push, sword: true, also: _blade switch
        {
            Enchant.Frost => m => { m.Chill = Spells.ChillSeconds; Parts.Burst(m.Center, new Color(215, 240, 255), 4, 30, 40, 1); },
            Enchant.Ember => m => SetAlight(m),
            _ => null,
        });
        if (_blade == Enchant.Thorn && hits > 0 && _s.Health < _s.MaxHealth && _rng.NextDouble() < 0.25)
        {
            _s.Health = Math.Min(_s.MaxHealth, _s.Health + GameState.HeartHp / 2);
            for (int i = 0; i < 5; i++) Parts.Mote(_player.Pos + new Vector2(_rng.Next(11) - 5, 0), new Color(140, 235, 130), true);
        }
        HitCritters(_slashDamage, center, reach, _player.Pos);
        if (_player.SwingItem == Heirlooms.Dawn) DawnGoesOut();
    }

    Monster? NearestMonster(Vector2 from, float within)
    {
        Monster? best = null;
        float bestD = within;
        foreach (var m in _monsters)
        {
            if (!m.Active) continue;
            float dd = Vector2.Distance(m.Center, from - new Vector2(0, 6));
            if (dd < bestD) (best, bestD) = (m, dd);
        }
        return best;
    }

    // ───────────────────────── Interacting ─────────────────────────

    /// <summary>Talks to whoever is in reach, on their feet or sitting down. Returns false if there's nobody.</summary>
    bool TalkToSomebody()
    {
        var w = _s.World;
        var aim = TileCenter(_target);
        if (!w.IsInterior)
        {
            if (_merchant is { Parked: true } m && (m.InReach(_player.Pos) || (_mouseAim && m.InReach(aim))))
            {
                TalkToMerchant(m);
                return true;
            }
            if (WitchInReach(aim) && _witch is { } witch)
            {
                TalkToWitch(witch);
                return true;
            }
        }
        if (VillagerInReach() is { } va)
        {
            TalkTo(va);
            return true;
        }
        // (On their feet, the farmer gets to Bruno by way of his counter.)
        if (_player.Sitting && !w.IsInterior && w.BuildingAt(_target.X, _target.Y) is { Kind: BuildingKind.Stall } && _s.StallOpen)
        {
            TalkToBruno();
            return true;
        }
        return false;
    }

    /// <summary>Talks to, opens, picks or pets whatever is at the target. Returns false if there was nothing.</summary>
    bool Interact()
    {
        var w = _s.World;
        if (TalkToSomebody()) return true;
        if (SearchMark()) return true;
        if (!w.IsInterior)
        {
            if (GoatInReach())
            {
                _player.FaceTile(new Point((int)MathF.Floor(_goat.Pos.X / 16), (int)MathF.Floor(_goat.Pos.Y / 16)));
                _goat.Stop();
                _eventOrigin = _goat.Pos;
                _petPos = _goat.Pos;
                _s.PetGoat(_ev);
                return true;
            }
            if (AnimalInReach() is { } a)
            {
                a.Stop();
                _eventOrigin = a.Pos;
                _petPos = a.Pos;
                _s.Pet(a.Data, _ev);
                TellHostPet(a.Data);
                return true;
            }
        }
        if (PetInReach() is { } pet)
        {
            StrokePet(pet);
            return true;
        }
        if (!_player.OnHorse && HorseInReach() && !_s.CanInteract(_target.X, _target.Y))
        {
            GetOnTheHorse();
            return true;
        }

        // E at a pond with a rod in hand does what C does.
        if (_s.SelectedItem is { Tool: ToolType.FishingRod } line && !_player.InAir && !w.IsInterior && w.BuildingAt(_target.X, _target.Y) is { Kind: BuildingKind.FishPond })
        {
            StartFishing(line);
            return true;
        }
        var result = _s.Interact(_target.X, _target.Y, _ev);
        if (result != InteractResult.None) _player.FaceTile(_target);
        switch (result)
        {
            case InteractResult.None:
                if (_found.Next()) return true;
                if (!_player.OnHorse) return false;
                GetOffTheHorse();
                return true;
            case InteractResult.OpenShop:
                TalkToBruno();
                break;
            case InteractResult.AskLoft:
                if (w.BuildingAt(_target.X, _target.Y) is { HoldsAnimals: true } pen) AskLoft(pen);
                break;
            case InteractResult.AskSleep:
                _bedTile = _target;
                AskSleep();
                break;
            case InteractResult.Enter:
                if (w.BuildingAt(_target.X, _target.Y) is { } b) EnterBuilding(b);
                break;
            case InteractResult.Exit:
                ExitBuilding();
                break;
            case InteractResult.Mimic:
                MimicWakes(_target);
                break;
            case InteractResult.OpenChest:
                Sfx("open", 0.6f);
                OpenBackpack(Backpack.Tab.Bag, _s.StationsNear(_target.X, _target.Y), _s.ChestAt(_target.X, _target.Y));
                break;
            case InteractResult.OpenCrafting:
                OpenBackpack(Backpack.Tab.Craft, _s.StationsNear(_target.X, _target.Y));
                break;
            case InteractResult.OpenWardrobe:
                OpenBackpack(Backpack.Tab.Clothes, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
                break;
            case InteractResult.Sit:
                SitOn(_target);
                break;
            case InteractResult.OpenFurnace:
                OpenFurnace(_target);
                break;
            case InteractResult.OpenWaystones:
                OpenWaystones(_target);
                break;
            case InteractResult.OpenStables:
                OpenStables(shop: true);
                break;
            case InteractResult.DoUp:
                OpenFitter();
                break;
            case InteractResult.PetCat:
                PetShopCat(_target);
                break;
        }
        return true;
    }

    /// <summary>Sits down on the bench or chair at a tile, with the hips on its seat.</summary>
    void SitOn(Point t)
    {
        if (FriendOnSeat(t) != null || _s.World.IsShop && _shopFolk.SeatTaken(t) || _s.World.IsHome && _homeLife.SeatTaken(t))
        {
            _hud.Notice("That seat's taken.", 1.8f);
            return;
        }
        if (_s.World.ObjectAt(t.X, t.Y).Item is ShopRooms.ChairRight or ShopRooms.ChairLeft)
        {
            SitInShop(t);
            return;
        }
        bool bench = _s.World.ObjectAt(t.X, t.Y).Type == ObjType.Bench;
        float seatTop = t.Y * 16 + (bench ? 9 : 6);
        _player.SitOn(new Vector2(t.X * 16 + 8, seatTop + 1), SeatFront(t), 0);
        Sfx("place", 0.3f, 0.1f);
        _s.Bump(Achievements.Sat);
    }

    /// <summary>Where somebody on the seat at a tile comes in the drawing order: just in front of it (and behind the table, in a shop).</summary>
    float SeatFront(Point t) => (t.Y + 1) * World.Tile + (_s.World.IsSomebodys ? 0.25f : 0.5f);

    /// <summary>Standing in a room's doorway, where sitting would block the way out.</summary>
    bool InDoorway
    {
        get
        {
            if (!_s.World.IsInterior) return false;
            var (ex, ey) = WorldGen.RoomExit(_s.World);
            return Math.Abs(_player.Tile.X - ex) <= 1 && _player.Tile.Y >= ey - 1;
        }
    }

    /// <summary>Waves hello; villagers close by stop and wave back.</summary>
    void WaveHello()
    {
        _player.DoEmote(Emote.Wave);
        _lastEmoteT = 0;
        TellQuests(Emote.Wave);
        Sfx("pet", 0.35f, 0.1f);
        foreach (var v in PeopleHere)
            if (v.Visible && Vector2.Distance(v.Pos, _player.Pos) < 110)
            {
                v.Greet(_player.Pos);
                Voice(v.Data, 0.4f, v.Pos);
                if (_s.Counter(Achievements.Waved) == 0) _s.Bump(Achievements.Waved);
            }
    }

    bool GoatInReach() =>
        !_s.World.IsInterior &&
        (Vector2.Distance(_goat.Pos, TileCenter(_target)) < 13 || Vector2.Distance(_goat.Pos, _player.Pos) < 16);

    FarmAnimal? AnimalInReach()
    {
        if (!_animalsOut || _s.World.IsInterior) return null;
        var aim = TileCenter(_target);
        return _animals.Where(a => a.Near(aim, 13) || a.Near(_player.Pos, 18))
            .OrderBy(a => Vector2.Distance(a.Pos, _player.Pos)).FirstOrDefault();
    }

    void DrawTarget(SpriteBatch sb, Vector2 cam, float t)
    {
        if (MakingMusic || Soaking) return;   // (the hands are full, and E puts it away)
        var tile = new Vector2(_target.X * 16 - cam.X, _target.Y * 16 - cam.Y);
        bool canInteract = _s.CanInteract(_target.X, _target.Y);
        var item = _s.SelectedItem;

        // The patch the watering can would go to next.
        if (item?.Tool == ToolType.WateringCan && !_s.CanRefillAt(_target.X, _target.Y) && !_s.NeedsWater(_target.X, _target.Y)
            && _s.NextDrySoil(_player.Tile.X, _player.Tile.Y, _target.X, _target.Y) is { } next)
        {
            var n = new Vector2(next.X * 16 - cam.X, next.Y * 16 - cam.Y);
            Hud.DrawCursor(sb, n, t, new Color(120, 190, 255) * 0.8f);
        }
        if (item != null && (item.IsTool || item.Kind == ItemKind.Seed || item.IsPlaceable || In.MouseIdle < 3))
        {
            var color = canInteract ? Gfx.Gold : Color.White;
            if (item.IsPlaceable && _s.CantPlace(item, _target.X, _target.Y) != null && !canInteract) color = new Color(255, 130, 110);
            Hud.DrawCursor(sb, tile, t, color);
            if (item.IsPlaceable && !canInteract && _s.CantPlace(item, _target.X, _target.Y) == null)
                sb.Draw(Sprites.Icon(item.Id), tile, Color.White * 0.5f);
        }

        if (!_s.World.IsInterior && _merchant is { Parked: true } m && m.InReach(_player.Pos))
            Hud.DrawPrompt(sb, new Vector2(m.KeeperPos.X - cam.X, m.KeeperPos.Y - cam.Y - 30), t);
        else if (_witch != null && !_s.World.IsInterior && _witch.InReach(_player.Pos))
            Hud.DrawPrompt(sb, new Vector2(_witch.Pos.X - cam.X, _witch.Pos.Y - cam.Y - 34), t);
        else if (VillagerInReach() is { } va)
            Hud.DrawPrompt(sb, new Vector2(va.Pos.X - cam.X, va.Pos.Y - cam.Y - 34), t);
        else if (_search != null) { }
        else if (MarkInReach() is { } hidden)
            Hud.DrawPrompt(sb, new Vector2(hidden.Foot.X - cam.X, hidden.Foot.Y - cam.Y - 34), t);
        else if (GoatInReach())
            Hud.DrawPrompt(sb, new Vector2(_goat.Pos.X - cam.X, _goat.Pos.Y - cam.Y - 16), t);
        else if (AnimalInReach() is { } a)
            Hud.DrawPrompt(sb, new Vector2(a.Pos.X - cam.X, a.Pos.Y - cam.Y - 20), t);
        else if (PetInReach() is { } pet)
            Hud.DrawPrompt(sb, new Vector2(pet.Pos.X - cam.X, pet.Pos.Y - cam.Y - 20), t);
        else if (!canInteract && !_player.OnHorse && _horse is { Coming: false } horse && HorseInReach())
            Hud.DrawPrompt(sb, new Vector2(horse.Pos.X - cam.X, horse.Pos.Y - cam.Y - 38), t);
        else if (canInteract)
            Hud.DrawPrompt(sb, new Vector2(tile.X + 8, tile.Y - 6), t);
    }

    // ───────────────────────── Building ─────────────────────────

    void StartBuilding(Blueprint bp)
    {
        if (_s.World.IsInterior)
        {
            _hud.Notice("Step outside to choose where it goes.", 2.5f);
            _mode = Mode.Playing;
            return;
        }
        _placing = bp;
        var pt = _player.Tile;
        _ghost = new Point(pt.X - bp.W / 2, pt.Y - bp.H - 1);
        _ghostMouse = false;
        _mode = Mode.Building;
        Sfx("open", 0.5f);
    }

    Vector2 GhostCenter => _placing is { } bp
        ? new Vector2((_ghost.X + bp.W / 2f) * 16, (_ghost.Y + bp.H) * 16)
        : _player.Pos;

    void UpdateBuilding(float dt)
    {
        if (_placing is not { } bp)
        {
            _mode = Mode.Playing;
            return;
        }
        if (In.Cancel || In.RightPressed || In.BackpackPressed)
        {
            _placing = null;
            _mode = Mode.Playing;
            Sfx("menu");
            return;
        }
        // Move the plan with the keys, or point at the ground with the mouse.
        if (In.MenuLeft) { _ghost.X--; _ghostMouse = false; }
        if (In.MenuRight) { _ghost.X++; _ghostMouse = false; }
        if (In.MenuUp) { _ghost.Y--; _ghostMouse = false; }
        if (In.MenuDown) { _ghost.Y++; _ghostMouse = false; }
        if (In.MouseInView && In.MouseIdle < 0.05f) _ghostMouse = true;
        if (_ghostMouse && In.MouseInView)
        {
            var mt = MouseTile();
            _ghost = new Point(mt.X - bp.W / 2, mt.Y - bp.H + 1);
        }
        var w = _s.Outdoors;
        _ghost.X = Math.Clamp(_ghost.X, w.MinX, w.Width - bp.W);
        _ghost.Y = Math.Clamp(_ghost.Y, w.Horizon, w.Height - bp.H);

        if (In.UsePressed || In.Confirm || In.InteractPressed || (In.LeftPressed && In.MouseInView))
        {
            if (_s.Build(bp, _ghost.X, _ghost.Y, _ev))
            {
                _placing = null;
                _mode = Mode.Playing;
                _shake = 0.25f;
                SyncAnimals(force: true);
            }
        }
    }

    void DrawGhost(SpriteBatch sb, Vector2 cam, float t)
    {
        if (_placing is not { } bp) return;
        string? why = _s.CantBuild(bp, _ghost.X, _ghost.Y);
        bool afford = _s.CanAfford(bp);
        var ok = why == null && afford;
        var tint = ok ? new Color(150, 255, 160) : new Color(255, 140, 120);
        float pulse = 0.55f + 0.15f * MathF.Sin(t * 5);

        for (int y = _ghost.Y; y < _ghost.Y + bp.H + 1; y++)
            for (int x = _ghost.X; x < _ghost.X + bp.W; x++)
            {
                bool front = y == _ghost.Y + bp.H;
                if (front && x != _ghost.X + bp.W / 2) continue;
                var r = new Rectangle(x * 16 - (int)cam.X, y * 16 - (int)cam.Y, 16, 16);
                sb.Fill(r, tint * (front ? 0.18f : 0.28f));
                sb.Fill(new Rectangle(r.X, r.Y, 16, 1), tint * 0.6f);
                sb.Fill(new Rectangle(r.X, r.Y, 1, 16), tint * 0.6f);
            }
        var (tex, height) = Sprites.BuildingSprite(bp.Kind, (int)_s.Clock.Season);
        var at = new Vector2(_ghost.X * 16 - Sprites.BuildingLeft(bp.Kind) - cam.X, (_ghost.Y + bp.H) * 16 - height - cam.Y);
        var see = Color.Lerp(Color.White, tint, 0.35f) * pulse;
        sb.Draw(tex, at, see);
        if (bp.Kind == BuildingKind.Windmill) sb.Draw(Sprites.MillSails[2], at + Sprites.MillHub.ToVector2() - new Vector2(Sprites.SailSize / 2), see);
    }

    void DrawBuildingBanner(SpriteBatch sb, float t)
    {
        if (_placing is not { } bp) return;
        var f = Gfx.Font;
        string? why = _s.CantBuild(bp, _ghost.X, _ghost.Y) ?? (_s.CanAfford(bp) ? null : "You can't afford it yet.");
        string cost = $"{bp.Gold}g, " + string.Join(", ", bp.Needs.Select(n => $"{n.Count} {n.Name}"));
        string title = $"Where should the {bp.Name.ToLowerInvariant()} go?";
        string hint = Pads.InUse ? $"The left stick moves it  ·  {PadMap.Said(PadMap.Yes)} builds  ·  {PadMap.Said(PadMap.Back)} cancels" : "Arrows or mouse move it  ·  C or click builds  ·  Esc cancels";
        int w = Math.Max(f.Measure(title), Math.Max(f.Measure(hint), f.Measure(cost))) + 20;
        var box = new Rectangle(HighmeadowGame.ViewW / 2 - w / 2, 6, w, why != null ? 50 : 40);
        sb.Panel(box);
        f.DrawCentered(sb, title, new Vector2(box.Center.X, box.Y + 6), Gfx.TextDark);
        f.DrawCentered(sb, cost, new Vector2(box.Center.X, box.Y + 16), Gfx.TextMid);
        f.DrawCentered(sb, hint, new Vector2(box.Center.X, box.Y + 26), Gfx.TextMid);
        if (why != null) f.DrawCentered(sb, why, new Vector2(box.Center.X, box.Y + 37), Hex(0xC0392B));
    }
}
