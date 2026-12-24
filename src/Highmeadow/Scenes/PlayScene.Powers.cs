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
/// The superpowers (see <see cref="Core.Powers"/>) in the farmer's hands: the four keys, the rest each one wants, what each does to
/// monsters, to the fields and to friends, and how friends see it.
/// </summary>
public sealed partial class PlayScene
{
    readonly PowersPage _powersPage = new();
    /// <summary>The page of superpowers hangs where the level-up tree does: one is turned over for the other.</summary>
    bool _onPowers;

    /// <summary>Seconds each still has to rest.</summary>
    readonly float[] _powerWait = new float[Powers.All.Length];
    readonly List<PowerShow> _shows = new();
    /// <summary>For so long nothing can hurt the farmer: they're of stone.</summary>
    float _stoneT, _bladeWait, _sparkHint = 4;
    PowerShow? _dash;
    World? _powersWorld;
    /// <summary>The self-play uses this one next.</summary>
    Power? _botPower;

    /// <summary>What a blow of it does, from the best sword carried.</summary>
    int PowerDamage(Power p) => Math.Max(1, (int)MathF.Round(SwordPower() * Powers.Might(p, _s.Strength(p))));

    float RestOf(Power p) => _s.RestOf(p) / (1 + (p == Power.Fire ? _s.Gear(Boost.SpinRecharge) : 0));

    /// <summary>The four keys.</summary>
    void PowerKeys(bool still)
    {
        if (still || _fishing.Active) { _botPower = null; return; }
        if (_botPower is { } asked) { _botPower = null; UsePower(asked); return; }
        for (int i = 0; i < Powers.Slots; i++)
            if (In.PowerPressed(i))
            {
                if (_s.PowerSlots[i] is { } p) UsePower(p);
                else if (i == 0 && _s.PowersKnown.Count == 0) SparkWord();
                return;
            }
    }

    /// <summary>What to tell somebody who has none yet.</summary>
    void SparkWord() => _hud.Notice(_s.Sparks switch
    {
        0 => "You've no superpower yet. Your second level brings a spark to learn the first with.",
        1 => "You've a spark! Press P and choose your first superpower.",
        var n => $"You've {n} sparks! Press P and choose your superpowers.",
    }, 4.5f);

    bool UsePower(Power p)
    {
        if (!_s.Knows(p) || Spinning || _dash != null || _player.Rolling || _player.Riding) return false;
        if (_powerWait[(int)p] > 0)
        {
            _hud.ShakePower(p);
            Sfx("fail", 0.25f);
            return false;
        }
        int strong = _s.Strength(p);
        var def = Powers.Def(p);
        if (def.Outside && _s.World.IsInterior)
        {
            _hud.Info($"{def.Name} wants the open sky over it");
            Sfx("fail", 0.25f);
            return false;
        }
        var show = new PowerShow { Kind = p, Strong = strong, At = _player.Pos, Mine = true };
        if (p is Power.Bolt or Power.Stars && !FindPrey(show))
        {
            _hud.Info("There's nothing here to strike");
            Sfx("fail", 0.25f);
            return false;
        }
        if (p == Power.Dash && !FindWay(show))
        {
            Sfx("fail", 0.25f);
            return false;
        }
        if (_player.Sitting) _player.StandUp();
        if (_player.Rooted) _player.DoEmote(Emote.None);
        _slash = _cast = -1;
        _powerWait[(int)p] = RestOf(p);
        _hud.PowerUsed(p);
        _s.Signal("spun");
        TellPower(show);
        Begin(show, () => _player.Pos);
        return true;
    }

    /// <summary>The monsters it goes for: the nearest first, and for the lightning each time the next one nearest to the last.</summary>
    bool FindPrey(PowerShow show)
    {
        float reach = Powers.Reach(show.Kind, show.Strong);
        int most = Powers.Many(show.Kind, show.Strong);
        var near = _monsters.Where(m => m.Active && !m.Lurking && !m.Showing && Vector2.Distance(m.Center, _player.Pos) < reach).ToList();
        if (near.Count == 0) return false;
        if (show.Kind == Power.Bolt)
        {
            show.Marks.Add(_player.Pos - new Vector2(0, 26));
            var from = _player.Pos;
            while (near.Count > 0 && show.Prey.Count < most)
            {
                var next = near.MinBy(m => Vector2.DistanceSquared(m.Center, from))!;
                if (show.Prey.Count > 0 && Vector2.Distance(next.Center, from) > 90) break;
                near.Remove(next);
                show.Prey.Add(next);
                show.Marks.Add(from = next.Center);
            }
            return true;
        }
        near.Sort((a, b) => Vector2.DistanceSquared(a.Center, _player.Pos).CompareTo(Vector2.DistanceSquared(b.Center, _player.Pos)));
        for (int i = 0; i < most; i++)
        {
            var m = near[i % near.Count];
            show.Prey.Add(m);
            show.Marks.Add(m.Pos);
        }
        return true;
    }

    /// <summary>How far the shadow gets: outside right over fences and through trees, as long as there's ground to stand on at the end; between walls as far as the first one.</summary>
    bool FindWay(PowerShow show)
    {
        var w = _s.World;
        var way = _botMove ?? In.Move;
        way = way.LengthSquared() > 0.05f ? Vector2.Normalize(way) : Player.DirOffset(_player.Dir).ToVector2();
        var here = _player.Tile;
        int level = w.LevelAt(here.X, here.Y);
        bool Stand(Vector2 p)
        {
            var t = TileAt(p);
            return w.InBounds(t.X, t.Y) && !w.IsSolid(t.X, t.Y) && w.LevelAt(t.X, t.Y) == level && w.GroundAt(t.X, t.Y) is not (Ground.Cliff or Ground.Water);
        }
        float far = 0;
        for (float d = 6; d <= Powers.Reach(Power.Dash, show.Strong); d += 3)
        {
            if (Stand(_player.Pos + way * d)) far = d;
            else if (w.IsInterior) break;
        }
        if (far < 14) return false;
        show.Dir = way * far;
        return true;
    }

    // ───────────────────────── What it does ─────────────────────────

    /// <summary>It begins: here, or beside a friend. What it does to monsters goes the same way in everybody's game; the blows come from whoever used it.</summary>
    void Begin(PowerShow show, Func<Vector2> with)
    {
        var at = show.At;
        float reach = Powers.Reach(show.Kind, show.Strong), lasts = Powers.Lasts(show.Kind, show.Strong);
        bool mine = show.Mine;
        if (show.Kind is Power.Stone or Power.Heal or Power.Blades or Power.Hush or Power.Fire) show.With = with;
        _shows.Add(show);
        void Shake(float s) { if (Vector2.Distance(at, _player.Pos) < 200) _shake = Math.Max(_shake, s); }
        switch (show.Kind)
        {
            case Power.Fire:
                if (mine) StartSpin();
                else
                {
                    SfxAt("superswing", at, 0.8f, 0.04f);
                    _fire.Blast(at - new Vector2(0, 4), 120);
                }
                break;
            case Power.Frost:
                SfxAt("pfrost", at, 0.9f, 0.04f);
                Shake(0.12f);
                if (mine) { _player.Reach(0.45f); Smite(PowerDamage(Power.Frost), at, reach, 20); }
                Daze(_monsters, at, reach, m => m.Freeze(ForHim(m, lasts)));
                break;
            case Power.Bolt:
                SfxAt("pbolt", at, 0.95f, 0.05f);
                Shake(0.2f);
                if (mine)
                {
                    _player.Reach(0.4f);
                    foreach (var m in show.Prey) if (m is { Active: true }) HitMonsters(PowerDamage(Power.Bolt), m.Center, 1, 90, at, once: show.Hit);
                }
                foreach (var p in show.Marks.Skip(1)) Parts.Sparkle(p, Hex(0xE8DCFF), 7);
                break;
            case Power.Quake:
                SfxAt("pquake", at, 1f, 0.04f);
                Shake(0.5f);
                Parts.Ring(at, new Color(205, 180, 145), 26, 95);
                Parts.Pebbles(at, Hex(0x9A7A54), 22, 110, 120);
                if (mine)
                {
                    _player.Reach(0.5f);
                    _player.Bounce.Kick(-4.5f);
                    foreach (var m in _monsters) if (m is Skeleton { Shielded: true } s && Vector2.Distance(s.Pos, at) < reach) s.SplitShield();
                    Smite(PowerDamage(Power.Quake), at, reach, 240);
                }
                Daze(_monsters, at, reach, m => m.Stun(ForHim(m, lasts)));
                break;
            case Power.Dash:
                SfxAt("pdash", at, 0.85f, 0.06f);
                Parts.Puff(at, 6, 6, new Color(110, 84, 160), 26, vary: true);
                if (mine) _dash = show;
                break;
            case Power.Stone:
                SfxAt("pstone", at, 0.9f, 0.04f);
                Parts.Pebbles(at, Hex(0x9AA0A6), 10, 40, 60);
                if (mine) _stoneT = lasts;
                break;
            case Power.Heal:
            {
                SfxAt("pheal", at, 0.9f, 0);
                if (!mine && Vector2.Distance(at, _player.Pos) > reach) break;
                int got = _s.Mend(Powers.Mends(show.Strong));
                Parts.Hearts(_player.Pos - new Vector2(0, 16), 4);
                if (got > 0) _popups.Add((_player.Pos - new Vector2(0, 30), $"+{MathF.Round(got * 10f / GameState.HeartHp) / 10:0.#} hearts", Hex(0xFFC0D0), 0));
                break;
            }
            case Power.Blades:
                SfxAt("pblades", at, 0.9f, 0.03f);
                if (mine) _bladeWait = 0.15f;
                break;
            case Power.Stars:
                SfxAt("pstars", at, 0.9f, 0);
                if (mine) _player.Reach(0.6f);
                break;
            case Power.Hush:
                SfxAt("phush", at, 0.9f, 0);
                Daze(_monsters, at, reach, m => m.Slow(ForHim(m, lasts)));
                break;
            case Power.Rain:
                SfxAt("prain", at, 0.9f, 0.02f);
                if (mine)
                {
                    _player.Reach(0.6f);
                    var (x, y) = (_player.Tile.X, _player.Tile.Y);
                    int wet = _s.RainSong(x, y, (int)reach, _ev);
                    HandleEvents();
                    _hud.Info(wet > 0 ? $"Watered {wet} bed{(wet == 1 ? "" : "s")}" : "Nothing dry here, but it was a nice shower");
                }
                break;
            case Power.Wind:
                SfxAt("pwind", at, 0.95f, 0.03f);
                if (mine)
                {
                    _player.Reach(0.6f);
                    int picked = _s.WindHarvest(_player.Tile.X, _player.Tile.Y, (int)reach, _ev);
                    int came = _ground.Call(_s.World, at, reach * 16);
                    HandleEvents();
                    if (picked == 0 && came == 0) _hud.Info("Nothing ripe here, and nothing lying about");
                }
                break;
        }
    }

    static float ForHim(Monster m, float seconds) => seconds * (Monsters.IsBoss(m.Kind) ? Powers.ForBosses : 1);

    static void Daze(List<Monster> all, Vector2 at, float reach, Action<Monster> how)
    {
        foreach (var m in all)
            if (Vector2.Distance(m.Pos, at) < reach + m.Radius && !m.Showing && !m.Lurking) how(m);
    }

    int Smite(int damage, Vector2 at, float reach, float push, HashSet<object>? once = null) =>
        HitMonsters(damage, at, reach, push, sword: true, once: once) + HitCritters(damage, at, reach, at, once);

    void UpdatePowers(float dt)
    {
        for (int i = 0; i < _powerWait.Length; i++)
            if (_powerWait[i] > 0 && (_powerWait[i] = Math.Max(0, _powerWait[i] - dt)) == 0 && Array.IndexOf(_s.PowerSlots, (Power)i) >= 0) Sfx("spinready", 0.45f);
        _stoneT = Math.Max(0, _stoneT - dt);
        // In a new place nothing of it is left behind.
        if (_powersWorld != _s.World) { _powersWorld = _s.World; PowersLeft(); }
        for (int i = _shows.Count - 1; i >= 0; i--)
        {
            var show = _shows[i];
            show.T += dt;
            Work(show, dt);
            if (show.Over) _shows.RemoveAt(i);
        }
        if (_s.PowersKnown.Count == 0 && _s.Sparks > 0 && _sparkHint > 0 && _mode == Mode.Playing && (_sparkHint -= dt) <= 0) SparkWord();
        for (int i = 0; i < Powers.Slots; i++)
            _hud.PowerKeys[i] = _s.PowerSlots[i] is { } p ? (p, _powerWait[(int)p], RestOf(p)) : null;
        _hud.PowerTilt = In.PowerTilt;
    }

    void Work(PowerShow show, float dt)
    {
        switch (show.Kind)
        {
            case Power.Fire when !show.Mine:
            {
                float k = Math.Min(1, show.T / SpinTime), a = (1 - (1 - k) * (1 - k)) * MathF.Tau * 1.25f;
                _fire.Whirl(show.Middle, a, SpinRadius * (0.55f + 0.45f * Math.Min(1, k * 2.2f)), dt);
                if (k >= 1 && show.Landed++ == 0) _fire.Blast(show.Middle, 500);
                break;
            }
            case Power.Dash when show.Mine && _dash == show:
            {
                float k = Math.Min(1, show.T / PowerShow.DashTime);
                var to = show.At + show.Dir * k;
                _player.PlaceAtPixel(to, _player.Dir);
                Smite(PowerDamage(Power.Dash), to - new Vector2(0, 6), 20, 120, show.Hit);
                if (k >= 1)
                {
                    _dash = null;
                    Parts.Puff(to, 6, 6, new Color(110, 84, 160), 26, vary: true);
                }
                break;
            }
            case Power.Blades when show.Mine:
                if ((_bladeWait -= dt) > 0) break;
                _bladeWait = 0.4f;
                if (Smite(PowerDamage(Power.Blades), _player.Pos - new Vector2(0, 8), Powers.Reach(Power.Blades, show.Strong) + 6, 70) > 0) Sfx("swing", 0.35f, 0.2f);
                break;
            case Power.Stars:
                // They go where the monster is by then.
                for (int i = 0; i < show.Marks.Count; i++)
                    if (show.T < i * PowerShow.StarGap + PowerShow.StarFalls * 0.7f && i < show.Prey.Count && show.Prey[i] is { Active: true } m) show.Marks[i] = m.Pos;
                while (show.Landed < show.Marks.Count && show.T >= show.Landed * PowerShow.StarGap + PowerShow.StarFalls)
                {
                    var at = show.Marks[show.Landed++];
                    SfxAt("pstarhit", at, 0.6f, 0.12f);
                    Parts.Sparkle(at - new Vector2(0, 4), Hex(0xFFE27A), 7);
                    Parts.Burst(at, Hex(0xFFF2C0), 6, 60, 60, 1);
                    if (show.Mine) Smite(PowerDamage(Power.Stars), at - new Vector2(0, 6), 14, 70);
                }
                break;
        }
    }

    /// <summary>A blow against stone. True if that was all it was.</summary>
    bool OfStone(Vector2 from)
    {
        if (_dash != null) return true;
        if (_stoneT <= 0) return false;
        _player.HurtFlash = 0.35f;
        _popups.Add((_player.Pos - new Vector2(0, 30), "Clink!", Hex(0xE4E8EA), 0));
        Parts.Pebbles(_player.Pos - new Vector2(0, 8), Hex(0x9AA0A6), 4, 45, 40);
        Sfx("pclink", 0.6f, 0.12f);
        return true;
    }

    /// <summary>Into another place: what was going on here is over (what stays with the farmer comes along).</summary>
    void PowersLeft()
    {
        _shows.RemoveAll(s => s.With == null || !s.Mine);
        _dash = null;
    }

    // ───────────────────────── With friends ─────────────────────────

    void TellPower(PowerShow show)
    {
        if (_net == null) return;
        var word = PowerWord(show, MyNetId, _s.World.BuildingId);
        if (IsHosting) _net.Broadcast(word);
        else _net.Send(word);
    }

    static byte[] PowerWord(PowerShow show, byte who, int where) => Wire.Message(Op.Power, w =>
    {
        w.Write(who);
        w.Write((short)where);
        w.Write((byte)show.Kind);
        w.Write((byte)show.Strong);
        w.Write(show.At.X); w.Write(show.At.Y);
        w.Write(show.Dir.X); w.Write(show.Dir.Y);
        w.Write((byte)show.Marks.Count);
        foreach (var m in show.Marks) { w.Write(m.X); w.Write(m.Y); }
    });

    void TakePower(byte from, BinaryReader r)
    {
        byte who = r.ReadByte();
        int where = r.ReadInt16();
        var kind = (Power)r.ReadByte();
        int strong = r.ReadByte();
        var show = new PowerShow { Kind = kind, Strong = Math.Min(strong, Powers.MostStrong), At = new(r.ReadSingle(), r.ReadSingle()), Dir = new(r.ReadSingle(), r.ReadSingle()) };
        for (int n = r.ReadByte(); n > 0; n--) show.Marks.Add(new(r.ReadSingle(), r.ReadSingle()));
        if (!Enum.IsDefined(kind)) return;
        if (IsHosting)
        {
            who = from;
            var on = PowerWord(show, who, where);
            foreach (var f in ReadyFarmers) if (f.Id != from) _net!.SendTo(f.Id, on);
        }
        if (where == _s.World.BuildingId)
        {
            var actor = _farmers.GetValueOrDefault(who)?.Actor;
            Begin(show, () => actor?.Pos ?? show.At);
        }
        else if (where == 0 && _outdoorMonsters is { } outside)
        {
            // The host is indoors, and out there it's still the host's monsters.
            float reach = Powers.Reach(kind, show.Strong), lasts = Powers.Lasts(kind, show.Strong);
            if (kind == Power.Frost) Daze(outside, show.At, reach, m => m.Freeze(ForHim(m, lasts)));
            if (kind == Power.Quake) Daze(outside, show.At, reach, m => m.Stun(ForHim(m, lasts)));
            if (kind == Power.Hush) Daze(outside, show.At, reach, m => m.Slow(ForHim(m, lasts)));
        }
    }

    // ───────────────────────── Seen ─────────────────────────

    void DrawPowerGround(SpriteBatch sb, Vector2 cam)
    {
        foreach (var s in _shows) s.DrawGround(sb, cam);
        foreach (var s in _shows) s.Draw(sb, cam, back: true);
    }

    void DrawPowers(SpriteBatch sb, Vector2 cam)
    {
        foreach (var s in _shows) s.Draw(sb, cam, back: false);
    }

    void AddPowerLights(Lights lights, Vector2 cam)
    {
        foreach (var s in _shows) s.AddLights(lights, cam);
    }

    /// <summary>
    /// --menu power:ID[:STRONG]: that power used at night with monsters round about (rain and wind in a field by day);
    /// --menu powers[:ID][:new|:old|:rich]: its page, as it is for a beginner, with a few learned, or with plenty to spend.
    /// </summary>
    void DevPowers(string menu)
    {
        var part = menu.Split(':');
        var def = Powers.Get(part.ElementAtOrDefault(1));
        if (part[0] == "powers")
        {
            string how = part.Last();
            _s.Level = how == "new" ? 2 : how == "rich" ? 40 : 14;
            if (how != "new") foreach (var p in new[] { Power.Fire, Power.Bolt, Power.Heal, Power.Rain }) _s.LearnPower(p);
            if (how != "new") { _s.Quicken(Power.Fire); _s.Quicken(Power.Fire); _s.Strengthen(Power.Fire); }
            OpenPowers(fromPause: false);
            if (def != null) _powersPage.Show(def.Kind);
            return;
        }
        if (def == null) return;
        _s.Level = 60;
        int strong = part.Length > 2 && int.TryParse(part[2], out int n) ? n : 0;
        foreach (var p in new[] { Power.Fire, Power.Frost, Power.Bolt }.Where(p => p != def.Kind).Prepend(def.Kind)) _s.LearnPower(p);
        for (int i = 0; i < strong; i++) _s.Strengthen(def.Kind);
        if (def.Outside)
        {
            _s.Clock.Minutes = 11 * 60;
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = _player.Tile.X + dx, y = _player.Tile.Y + dy;
                    if (!_s.World.InBounds(x, y) || !_s.World.IsClear(x, y)) continue;
                    _s.World.SetGround(x, y, Ground.Tilled);
                    if ((dx + dy) % 2 == 0) _s.World.Crops[_s.World.Idx(x, y)] = Crop.Ripe(CropDb.All[Math.Abs(dx * 3 + dy) % 4]);
                }
        }
        else
        {
            _s.Clock.Minutes = 22 * 60;
            _s.Health = _s.MaxHealth / 3;
            int i = 0;
            foreach (var off in new[] { new Vector2(44, 6), new Vector2(-42, 14), new Vector2(8, -40), new Vector2(-20, 42), new Vector2(70, -26) })
            {
                var m = MakeMonster(new[] { MonsterKind.Skeleton, MonsterKind.Slime, MonsterKind.Wolf, MonsterKind.Gnome, MonsterKind.Skeleton }[i++], _player.Pos + off, forceChampion: false);
                m.ShowNow();
                _monsters.Add(m);
            }
        }
        _botPower = def.Kind;
    }

    void OpenPowers(bool fromPause)
    {
        StopFishing();
        _powersPage.Open(_s);
        _treeFromPause = fromPause;
        _onPowers = true;
        _mode = Mode.Skills;
    }
}
