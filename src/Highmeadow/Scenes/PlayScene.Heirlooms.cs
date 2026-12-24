using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The things there's only one of, out in the world: the broom one flies on, the stone in the pocket that goes to any
/// waystone, Wyn's shield that jumps in front of a blow, the light that comes off Dawnbreaker, the little moon by the
/// shoulder and the badger at one's heels. (Their rules are in the core, see <see cref="Heirlooms"/>.)
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>How near the little moon the night's monsters won't come.</summary>
    const float MoonReach = 46;

    readonly LittleMoon _moon = new();
    readonly Dictionary<byte, LittleMoon> _friendMoons = new();
    Badger? _badger;
    readonly Dictionary<byte, Badger> _friendBadgers = new();
    float _digDust, _broomSpark, _noLandT;

    /// <summary>Every moon that's up just now: the farmer's own and their friends'.</summary>
    IEnumerable<LittleMoon> Moons => _friendMoons.Values.Append(_moon).Where(m => m.Awake > 0.02f);

    /// <summary>Whether a spot is in the light of a little moon, where nothing small with teeth will go. Down in the ruins they don't care.</summary>
    bool Moonlit(Vector2 p) => !_s.World.IsDungeon && Moons.Any(m => m.Awake > 0.5f && Vector2.DistanceSquared(p, m.Under) < MoonReach * MoonReach);

    /// <summary>
    /// The ones that take the farmer somewhere: the travelling stone opens the list of waystones, the broom takes off.
    /// Returns false for the rest, which the core looks after.
    /// </summary>
    bool UseHeirloom(ItemDef item, bool pressed)
    {
        if (item.Kind != ItemKind.Heirloom) return false;
        if (!pressed) return true;
        switch (item.Id)
        {
            case Heirlooms.Stone:
                _useCooldown = 0.4f;
                OpenPocketStone();
                return true;
            case Heirlooms.Broom:
                _useCooldown = 0.4f;
                GetOnTheBroom();
                return true;
            case Heirlooms.Bells:
                _useCooldown = 0.5f;
                ShakeTheBells();
                return true;
            case Heirlooms.Fiddle:
                _useCooldown = 0.3f;
                if (_player.Rooted) _player.DoEmote(Emote.None);
                else if (!_player.InAir && !_player.Swimming && !_player.Busy) DoEmote(Emote.Fiddle);
                return true;
        }
        return false;
    }

    // ───────────────────────── The smallest waystone ─────────────────────────

    void OpenPocketStone()
    {
        if (_s.Waystones.Count == 0)
        {
            _hud.Notice("It hums, but there's nowhere for it to go: you haven't a waystone standing yet.", 3f);
            Sfx("fail", 0.5f);
            return;
        }
        if (_player.InAir) return;
        if (_player.Sitting) _player.StandUp();
        _stones.Open(_s, null);
        _mode = Mode.Waystones;
        Sfx("open", 0.5f);
        Parts.Sparkle(_player.Pos - new Vector2(0, 12), Sprites.RuneBright, 7);
    }

    // ───────────────────────── The broom ─────────────────────────

    void GetOnTheBroom()
    {
        if (_s.World.IsInterior)
        {
            _hud.Notice(_s.World.IsDungeon ? "Down here? It only shakes its bristles." : "Not in here! You'd take the lamp down.", 2.4f);
            Sfx("fail", 0.4f);
            return;
        }
        if (_player.InAir || _player.Swimming || _player.Busy) return;
        _player.GetOnBroom();
        Sfx("broomup", 0.7f, 0.04f);
        Parts.Puff(_player.Pos, 7, 7, new Color(225, 215, 195), 24, vary: true);
        Parts.Sparkle(_player.Pos - new Vector2(0, 6), Hex(0xD8C4FF), 8);
        if (_s.Counter(FirstFlight) == 0)
        {
            _s.Bump(FirstFlight);
            _hud.Notice("Up you go! E, Space or a click takes you down again, where there's room to stand.", 5f);
        }
        _useLocked = _interactUsed = true;
    }

    const string FirstFlight = "broom_flights";

    /// <summary>On the broom there's only flying, and getting off again where there's somewhere to put one's feet.</summary>
    void UpdateRiding(float dt)
    {
        var w = _s.World;
        var move = _botMove ?? _devFly ?? In.Move;
        _player.Update(dt, move, In.RunHeld, w, OnStep, OnLand);
        UpdateHurt(dt);
        _knock = Vector2.Zero;
        _rightHold = -1;
        UpdateTarget();
        float speed = _player.Velocity.Length() / Player.RideSpeed;
        _g.Audio.Loop("wind", 0.05f + 0.3f * Math.Min(1, speed));
        _broomSpark -= dt * (0.25f + speed);
        if (_broomSpark <= 0)
        {
            _broomSpark = 0.07f;
            Parts.Sparkle(_player.BroomTail + new Vector2(Rand(-2, 2), Rand(-2, 2)), _rng.Next(3) == 0 ? Hex(0xFFF2B8) : Hex(0xCDB6FF), 1);
        }
        _noLandT = Math.Max(0, _noLandT - dt);
        if (_useLocked && !In.UseHeld && !In.LeftDown && !In.InteractHeld && !In.JumpHeld) _useLocked = false;
        if (_useLocked || w.IsInterior && !_player.Riding) return;
        bool off = In.InteractPressed || In.UsePressed || In.JumpPressed || _botJump || In.LeftPressed && !MouseOnHud;
        _botJump = false;
        if (off) GetOffTheBroom();
    }

    void GetOffTheBroom()
    {
        var t = _player.Tile;
        var w = _s.World;
        bool room = w.InBounds(t.X, t.Y) && !w.IsSolid(t.X, t.Y) && w.BuildingAt(t.X, t.Y) == null
            && (w.GroundAt(t.X, t.Y) is not (Ground.Water or Ground.Cliff or Ground.Backdrop or Ground.Wall) || w.HasBridge(t.X, t.Y));
        if (!room)
        {
            if (_noLandT <= 0) _hud.Info("Not here: there's nowhere to put your feet.");
            _noLandT = 1.5f;
            Sfx("fail", 0.35f);
            return;
        }
        _player.GetOffBroom();
        Sfx("broomdown", 0.6f, 0.04f);
        _useLocked = _interactUsed = true;
    }

    // ───────────────────────── In a fight ─────────────────────────

    /// <summary>Something is about to hurt: Wyn's shield is there first, if it has its breath back.</summary>
    bool ShieldInTheWay(Vector2 from, float knock)
    {
        if (!_s.ShieldTakes()) return false;
        var d = from - _player.Pos;
        d = d.LengthSquared() < 0.01f ? Vector2.UnitY : Vector2.Normalize(d);
        _player.TakeOnShield(d);
        _player.HurtFlash = 0.6f;   // a breath before the next one can land
        _knock = -d * knock * 0.35f;
        var at = _player.Pos + d * 10 - new Vector2(0, 9);
        Parts.Burst(at, Hex(0xDCE8FF), 12, 70, 60, 1);
        Parts.Sparkle(at, Hex(0x9CC4FF), 6);
        _popups.Add((_player.Pos - new Vector2(0, 30), "Blocked!", Hex(0xBFD8FF), 0));
        Sfx("shieldtakes", 0.85f, 0.05f);
        _shake = Math.Max(_shake, 0.14f);
        _hitStop = Math.Max(_hitStop, 0.05f);
        return true;
    }

    /// <summary>Dawnbreaker comes round, and a bit of the morning goes with it.</summary>
    void DawnGoesOut()
    {
        var d = Player.DirOffset(_player.Dir);
        var dir = new Vector2(d.X, d.Y);
        // The way the mouse points, if that's anywhere in front.
        var aim = CastAim();
        if (Vector2.Dot(aim, dir) > 0.35f) dir = aim;
        _bolts.Add(new Bolt
        {
            Spell = Spells.Dawn, Pos = _player.Pos + dir * 10, Vel = dir * Spells.Dawn.Speed, Life = Spells.Dawn.Range / Spells.Dawn.Speed, Damage = _s.SpellDamage(Spells.Dawn),
        });
        Sfx("dawnwave", 0.5f, 0.07f);
    }

    // ───────────────────────── Vesna's: the bells, the boots and the fiddle ─────────────────────────

    /// <summary>Everything near that came to eat somebody has to dance, and so does everybody who didn't.</summary>
    void ShakeTheBells()
    {
        if (!_player.InAir && !_player.Swimming) _player.Reach(0.5f);
        if (!_s.ShakeBells())
        {
            Sfx("bellsjingle", 0.5f, 0.05f);
            _hud.Info($"Only a jingle: they want their breath back. ({(int)MathF.Ceiling(_s.BellsRest)} s)");
            return;
        }
        BellsGo(_player.Pos);
        if (_net == null) return;
        if (IsHosting) _net.Broadcast(BellsWord(_player.Pos));
        else _net.Send(BellsWord(_player.Pos));
    }

    byte[] BellsWord(Vector2 at) => Wire.Message(Op.Bells, w =>
    {
        w.Write(at.X);
        w.Write(at.Y);
        w.Write((short)_s.World.BuildingId);
    });

    /// <summary>The bells have gone somewhere: here, or where a friend is.</summary>
    void BellsGo(Vector2 at)
    {
        SfxAt("elevenbells", at, 0.9f, 0);
        for (int i = 0; i < 11; i++)
        {
            float a = i * MathF.Tau / 11;
            Parts.Sparkle(at + new Vector2(MathF.Cos(a) * 26, MathF.Sin(a) * 15 - 10), i % 2 == 0 ? Hex(0xFFD86A) : Hex(0xFF9A8A), 2);
        }
        _bellRings.Add((at, 0));
        foreach (var m in _monsters)
            if (Vector2.DistanceSquared(m.Pos, at) < Heirlooms.BellsReach * Heirlooms.BellsReach && !m.Showing && !m.Lurking)
                m.Dance(Monsters.IsBoss(m.Kind) ? Heirlooms.BellsBossDance : Heirlooms.BellsDance);
        foreach (var v in PeopleHere)
            if (v.Visible && !v.Sitting && Vector2.Distance(v.Pos, at) < Heirlooms.BellsReach) v.Act(Emote.Dance, at, 0.1f);
    }

    void TakeBells(byte from, System.IO.BinaryReader r)
    {
        var at = new Vector2(r.ReadSingle(), r.ReadSingle());
        int where = r.ReadInt16();
        if (IsHosting)
        {
            var on = Wire.Message(Op.Bells, w => { w.Write(at.X); w.Write(at.Y); w.Write((short)where); });
            foreach (var f in ReadyFarmers) if (f.Id != from) _net!.SendTo(f.Id, on);
        }
        if (where == _s.World.BuildingId) BellsGo(at);
        else if (where == 0 && _outdoorMonsters is { } outside)
            foreach (var m in outside)
                if (Vector2.DistanceSquared(m.Pos, at) < Heirlooms.BellsReach * Heirlooms.BellsReach) m.Dance(Heirlooms.BellsDance);
    }

    /// <summary>How far the sound of the bells has got: a thin ring going out over the ground.</summary>
    readonly List<(Vector2 At, float T)> _bellRings = new();

    void DrawBellRings(SpriteBatch sb, Vector2 cam)
    {
        foreach (var (at, t) in _bellRings)
        {
            float k = 1 - MathF.Pow(1 - t / 0.6f, 2), r = Heirlooms.BellsReach * k, a = 1 - t / 0.6f;
            int n = 56;
            for (int i = 0; i < n; i++)
            {
                float ang = i * MathF.Tau / n;
                var p = at - cam + new Vector2(MathF.Cos(ang) * r, MathF.Sin(ang) * r * 0.62f);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 2, 1), (i % 5 == 0 ? Hex(0xFFF2C0) : Hex(0xFFC95A)) * (0.8f * a));
            }
        }
    }

    float _bootSpark, _cloakStar, _fiddled;

    void UpdateDances(float dt)
    {
        for (int i = _bellRings.Count - 1; i >= 0; i--)
        {
            _bellRings[i] = (_bellRings[i].At, _bellRings[i].T + dt);
            if (_bellRings[i].T >= 0.6f) _bellRings.RemoveAt(i);
        }
        if (_s.RestBells(dt))
        {
            Sfx("bellsjingle", 0.4f);
            Parts.Sparkle(_player.Pos - new Vector2(0, 12), Hex(0xFFD86A), 6);
        }
        // The red boots: every few steps of a dance, a little less tired.
        bool dancing = _player.Posing == Player.Pose.Emote && _player.Emoting == Emote.Dance;
        if (dancing && _s.DanceOn(dt) is > 0 and var gives)
        {
            _popups.Add((_player.Pos - new Vector2(0, 30), $"+{gives}", Hex(0xFFE27A), 0));
            Parts.Sparkle(_player.Pos - new Vector2(0, 3), Hex(0xFFD86A), 5);
            Sfx("sparkle", 0.25f, 0.1f);
        }
        if (_s.Look.Shoes == Heirlooms.Boots && (dancing || _player.Moving && In.RunHeld) && !_player.InAir)
        {
            _bootSpark -= dt;
            if (_bootSpark <= 0)
            {
                _bootSpark = dancing ? 0.14f : 0.3f;
                Parts.Sparkle(_player.Pos + new Vector2(Rand(-4, 4), -1), _rng.Next(2) == 0 ? Hex(0xFF7A6A) : Hex(0xFFD86A), 1);
            }
        }
        // A star comes loose from the night cloak now and then, after dark.
        if (_s.Unseen && (_cloakStar -= dt) <= 0)
        {
            _cloakStar = _player.Moving ? 0.35f : 1.1f;
            Parts.Sparkle(_player.Pos - new Vector2(Rand(-6, 6), 4 + Rand(0, 12)), Hex(0xDCE6FF), 1);
        }
        // The second fiddle: the tune goes on for as long as somebody plays, and a few bars in the first one of the day does its work.
        bool fiddling = _player.Posing == Player.Pose.Emote && _player.Emoting == Emote.Fiddle;
        if (fiddling)
        {
            _g.Audio.Loop("secondfiddle", 0.75f);
            float before = _fiddled;
            _fiddled += dt;
            if (before < 3 && _fiddled >= 3)
            {
                var heard = PeopleHere.Where(v => v.Visible && Vector2.Distance(v.Pos, _player.Pos) < 110).ToList();
                if (_s.PlayFiddle(heard.Select(v => v.Data).ToList(), _player.Tile.X, _player.Tile.Y, _ev)) HandleEvents();
                foreach (var v in heard) if (!v.Fiddling) v.Act(Emote.Dance, _player.Pos, 0.1f);
            }
        }
        else _fiddled = 0;
        foreach (var f in _farmers.Values)
            if (f.Ready && f.Placed && Here(f) && f.Actor.Posing == Player.Pose.Emote && f.Actor.Emoting == Emote.Fiddle) _g.Audio.Loop("secondfiddle", NearPlayer(f.Actor.Pos, 0.7f));
    }

    // ───────────────────────── Each frame ─────────────────────────

    void UpdateHeirlooms(float dt)
    {
        UpdateDances(dt);
        if (_s.RestShield(dt))
        {
            Sfx("shieldready", 0.5f);
            Parts.Sparkle(_player.Pos - new Vector2(0, 12), Hex(0x9CC4FF), 6);
        }
        bool asleep = _player.Posing == Player.Pose.Lie || _player.Doorway != null;
        _moon.Update(dt, _player, _s.MoonShines && !asleep);
        FriendsCompanions(dt);
        UpdateBadger(dt);
    }

    void UpdateBadger(float dt)
    {
        var w = _s.World;
        if (w.IsInterior)
        {
            _badger = null;   // he waits outside, and comes up when the farmer does
            return;
        }
        if (_badger == null)
        {
            if (!_s.BadgerAlong || _mode is not (Mode.Playing or Mode.Chat)) return;
            _badger = new Badger(w, _player.Pos);
        }
        if (!_s.BadgerAlong) _badger.GoHome();
        // Nobody digs with a monster about, or when he's had enough for today.
        bool quiet = _s.DigsLeft > 0 && !_player.Riding && _mode == Mode.Playing && NearestMonster(_player.Pos, 150) == null;
        _badger.Update(dt, w, _player.Pos, quiet);
        BadgerFx(_badger, dt, w);
        if (_badger.Dug is { } spot)
        {
            Parts.Crumbs(_badger.Pos, Hex(0x7A5234), 10);
            if (_s.BadgerDigs(spot.X, spot.Y, _ev) == null) _badger.Rest(60);
            else HandleEvents();
        }
        if (_badger.Gone) _badger = null;
    }

    /// <summary>Earth flying out behind him, and his nose.</summary>
    void BadgerFx(Badger b, float dt, World w)
    {
        if (b.Sniffed) SfxAt("snuffle", b.Pos, 0.6f);
        if (b.Burrowed)
        {
            SfxAt("dig", b.Pos, 0.4f);
            Parts.Crumbs(b.Pos, Hex(0x7A5234), 8);
            Parts.Puff(b.Pos, 3, 5, new Color(200, 180, 150), 14, vary: true);
        }
        if (!b.Digging) return;
        _digDust -= dt;
        if (_digDust > 0) return;
        _digDust = 0.12f;
        Parts.Dust(b.Pos + new Vector2(b.FacesLeft ? 6 : -6, 0), Hex(0x8A6040), b.FacesLeft ? 1 : -1);
        Parts.Crumbs(b.Pos + new Vector2(b.FacesLeft ? 5 : -5, 0), Hex(0x6E4A2E), 2);
        if (_rng.Next(3) == 0) SfxAt("till", b.Pos, 0.22f, 0.2f);
    }

    /// <summary>The moons and badgers of other farmers: everybody sees them.</summary>
    void FriendsCompanions(float dt)
    {
        if (_farmers.Count == 0 && _friendMoons.Count == 0 && _friendBadgers.Count == 0) return;
        foreach (var f in _farmers.Values)
        {
            bool here = f.Ready && f.Placed && Here(f);
            bool moon = here && (f.State.Extra & 4) != 0;
            if (moon && !_friendMoons.ContainsKey(f.Id)) _friendMoons[f.Id] = new LittleMoon();
            if (_friendMoons.TryGetValue(f.Id, out var m))
            {
                m.Update(dt, f.Actor, moon);
                if (!here || m.Awake <= 0) _friendMoons.Remove(f.Id);
            }
            bool badger = here && (f.State.Extra & 16) != 0 && !_s.World.IsInterior;
            if (badger && !_friendBadgers.ContainsKey(f.Id)) _friendBadgers[f.Id] = new Badger(_s.World, f.Actor.Pos);
            if (_friendBadgers.TryGetValue(f.Id, out var b))
            {
                if (!badger) b.GoHome();
                if (!_s.World.IsInterior) b.Update(dt, _s.World, f.Actor.Pos, mayDig: false);
                if (b.Gone || !here) _friendBadgers.Remove(f.Id);
            }
        }
        foreach (var id in _friendMoons.Keys.Where(id => !_farmers.ContainsKey(id)).ToList()) _friendMoons.Remove(id);
        foreach (var id in _friendBadgers.Keys.Where(id => !_farmers.ContainsKey(id)).ToList()) _friendBadgers.Remove(id);
    }

    void AddCompanions()
    {
        foreach (var m in Moons) _actors.Add(m);
        if (_s.World.IsInterior) return;
        if (_badger != null) _actors.Add(_badger);
        foreach (var b in _friendBadgers.Values) _actors.Add(b);
    }

    /// <summary>The little moons light the night, and Dawnbreaker shines in the hand.</summary>
    void AddHeirloomLights(Lights lights, Vector2 cam, float dark)
    {
        LittleMoon.Night = dark;
        foreach (var m in Moons)
            lights.Add(m.Pos - cam, 112 * m.Awake, new Color(255, 240, 196) * (Math.Clamp(dark * 0.52f, 0.05f, 0.52f) * m.Awake), 0.03f * dark, 24);
        if (dark > 0.1f && _s.SelectedItem?.Id == Heirlooms.Dawn)
            lights.Add(_player.Pos - cam - new Vector2(0, 12 + _player.Z), 74, new Color(255, 214, 140) * (0.85f * dark), 0.24f * dark, 12);
        if (_player.Riding && dark > 0.1f)
            lights.Add(_player.BroomTail - cam, 44, new Color(206, 180, 255) * (0.7f * dark), 0.2f * dark, 10);
    }
}

// ───────────────────────── For screenshots ─────────────────────────

public sealed partial class PlayScene
{
    /// <summary>
    /// For pictures: --menu special:farm (what stands on the farm, at every size), special:broom[:N] (flying, facing N), special:bow,
    /// special:dawn, special:shield, special:moon, special:badger, special:sit (a smoke and a bite, seated), special:bag,
    /// special:lighthouse, special:bells, special:fiddle[:DIR], special:dressed[:DIR].
    /// </summary>
    void DevSpecial(string what)
    {
        var part = what.Split(':');
        var me = _player.Tile;
        void Hand(string id)
        {
            if (_s.Inventory.Count(id) == 0) _s.Inventory.Add(id, 1);
            for (int i = 0; i < _s.Inventory.Slots.Length; i++)
                if (_s.Inventory.Slots[i]?.Id == id && i < 10) _s.Inventory.Selected = i;
            if (_s.SelectedItem?.Id != id) { _s.Inventory.Slots[0] = new ItemStack(id, 1); _s.Inventory.Selected = 0; }
        }
        void Clear(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (_s.World.InBounds(x, y) && _s.World.GroundAt(x, y) is Ground.Grass or Ground.Tilled or Ground.Path) _s.World.ObjectAt(x, y) = default;
        }
        switch (part[0])
        {
            case "farm":
                Clear(me.X - 11, me.Y - 4, me.X + 11, me.Y + 4);
                for (int i = 0; i < 5; i++)
                {
                    int x = me.X - 9 + i * 2;
                    byte v = (byte)(i == 0 ? 0 : i * 2 - 1);
                    _s.World.ObjectAt(x, me.Y + 2) = WorldObject.Placed(Heirlooms.Turnip) with { Variant = i == 4 ? (byte)Heirlooms.TurnipNights : v };
                    if (i % 2 == 1) _s.World.Watered[_s.World.Idx(x, me.Y + 2)] = true;
                }
                for (int i = 0; i < 5; i++)
                    _s.World.ObjectAt(me.X + 1 + i * 2 + (i > 1 ? i - 1 : 0), me.Y + (i > 2 ? 3 : 2)) = WorldObject.Placed(Heirlooms.Bean) with { Variant = (byte)(i == 4 ? Heirlooms.StalkNights + Heirlooms.BeanNights : i) };
                _s.World.ObjectAt(me.X - 7, me.Y - 1) = WorldObject.Placed(Heirlooms.Crate);
                _s.World.ObjectAt(me.X - 4, me.Y - 1) = WorldObject.Placed(Heirlooms.Everbloom);
                break;
            case "wares":   // the fine things out of the shops, and Bruno's two rare crops at every age
            {
                Clear(me.X - 11, me.Y - 4, me.X + 11, me.Y + 4);
                int x = me.X - 8;
                foreach (var id in ShopGrowth.OwnWares.Where(i => ItemDb.Get(i).IsPlaceable))
                {
                    _s.World.ObjectAt(x, me.Y - 1) = WorldObject.Placed(id);
                    x += id == "giant_pumpkin" ? 4 : 3;
                }
                for (int st = 0; st < 5; st++)
                    foreach (var (id, y) in new[] { ("starmelon", 2), ("emberfruit", 3) })
                    {
                        _s.World.SetGround(me.X - 7 + st * 3, me.Y + y, Ground.Tilled);
                        _s.World.Crops[_s.World.Idx(me.X - 7 + st * 3, me.Y + y)] = new Crop(id) { Stage = st };
                    }
                break;
            }
            case "broom":
                Hand(Heirlooms.Broom);
                _player.GetOnBroom();
                _player.Dir = part.Length > 1 && int.TryParse(part[1], out int d) ? d : 3;
                _devFly = Player.DirOffset(_player.Dir).ToVector2();
                break;
            case "bow":
                Hand(Heirlooms.Bow);
                _botAim = part.Length > 1 && part[1] == "up" ? new Vector2(-0.6f, -0.8f) : new Vector2(0.94f, 0.34f);
                _bolts.Add(new Bolt { Spell = Spells.Arrow, Pos = _player.Pos + new Vector2(60, 6), Vel = new Vector2(8, 0.6f), Life = 99, Damage = 1 });
                Cast(ItemDb.Get(Heirlooms.Bow));
                break;
            case "dawn":
                Hand(Heirlooms.Dawn);
                _player.Dir = 3;
                _botAim = Vector2.UnitX;
                for (int i = 0; i < 3; i++)
                {
                    var sk = MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(60 + i * 26, i % 2 * 6), forceChampion: false);
                    sk.ShowNow();
                    _monsters.Add(sk);
                }
                _player.StartSlash(Heirlooms.Dawn);
                _slash = 0.02f;
                _slashDamage = 2;
                break;
            case "shield":
                _s.Inventory.Add(Heirlooms.Shield, 1);
                HurtFrom(_player.Pos + new Vector2(part.Length > 1 ? 0 : 20, part.Length > 1 ? 20 : 3), 10);
                break;
            case "moon":
                _s.Inventory.Add(Heirlooms.Moon, 1);
                break;
            case "badger":
                _s.Inventory.Add(Heirlooms.Whistle, 1);
                _s.Counters["badger_out"] = 1;
                _badger = new Badger(_s.World, _player.Pos);
                if (part.Length > 1) _badger.SmellNow();
                break;
            case "sit":
                Hand("cigarette");
                _player.SitDown();
                _player.Smoking = 60;
                _player.SinceDrag = part.Length > 1 ? 0.5f : 5;
                break;
            case "lighthouse":
                Clear(me.X - 5, me.Y - 4, me.X + 5, me.Y + 1);
                _s.World.ObjectAt(me.X + 3, me.Y - 1) = WorldObject.Placed(Heirlooms.Lighthouse);
                break;
            case "bells":
            {
                Hand(Heirlooms.Bells);
                var kinds = new[] { MonsterKind.Skeleton, MonsterKind.Slime, MonsterKind.Gnome, MonsterKind.Wolf, MonsterKind.Spider, MonsterKind.Bat };
                for (int i = 0; i < kinds.Length; i++)
                {
                    float a = i * MathF.Tau / kinds.Length + 0.3f;
                    var m = MakeMonster(kinds[i], _player.Pos + new Vector2(MathF.Cos(a) * 62, MathF.Sin(a) * 34), forceChampion: false);
                    m.ShowNow();
                    _monsters.Add(m);
                }
                ShakeTheBells();
                break;
            }
            case "fiddle":
                Hand(Heirlooms.Fiddle);
                _player.Dir = part.Length > 1 && int.TryParse(part[1], out int fd) ? fd : 0;
                DoEmote(Emote.Fiddle);
                break;
            case "dressed":   // Ilse's hat and cloak and Vesna's boots, seen from each side
                (_s.Look.Hat, _s.Look.Cloak, _s.Look.Shoes) = ("stargazer_hat", Heirlooms.Cloak, Heirlooms.Boots);
                _player.Dir = part.Length > 1 && int.TryParse(part[1], out int dd) ? dd : 0;
                break;
            case "bag":
                for (int i = 0; i < _s.Inventory.Slots.Length; i++) _s.Inventory.Slots[i] = null;
                foreach (var id in new[] { Heirlooms.Crate, Heirlooms.Turnip, Heirlooms.Gloves, Heirlooms.Everbloom, Heirlooms.Oven, Heirlooms.Loaf, Heirlooms.Bow, Heirlooms.Whistle, Heirlooms.Hammer, Heirlooms.Stone,
                    Heirlooms.Shield, Heirlooms.Dawn, Heirlooms.Satchel, Heirlooms.Bean, Heirlooms.Moon, Heirlooms.Broom, Heirlooms.GoldenTurnip, Heirlooms.GoldenBean, "golden_beans",
                    Heirlooms.Lighthouse, Heirlooms.Bells, Heirlooms.Fiddle })
                    _s.Inventory.Add(id, 1);
                OpenBackpack(Backpack.Tab.Bag, new HashSet<Station>());
                break;
        }
    }

    /// <summary>For pictures: which way the broom goes by itself.</summary>
    Vector2? _devFly;
}
