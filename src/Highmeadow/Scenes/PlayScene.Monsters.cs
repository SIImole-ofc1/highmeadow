using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The night monsters: slimes, gnomes and skeletons come out after nine and keep away from light.
/// Their blows take the farmer's hearts; when the hearts run out, the farmer faints. The sword
/// sends them packing, with a moment's freeze on each hit so it lands with a thump.
/// </summary>
public sealed partial class PlayScene
{
    readonly List<Monster> _monsters = new();
    float _spawnTimer = 4;
    float _hitStop;        // the world holds still for a moment when a blow lands
    bool _fainted;         // the night's passing out was the monsters' doing
    bool _warnedHurt;      // told the farmer they're badly hurt, once a night
    int _satchels;         // satchels left behind at the last faint, to mention on waking

    /// <summary>Numbers that float up from a monster when it's hit, in world pixels.</summary>
    readonly List<(Vector2 At, string Text, Color Color, float T)> _popups = new();

    /// <summary>How far slimes keep from a torch in the farmer's hand.</summary>
    const float TorchFear = 52;

    bool MonsterTime(int minutes) => _g.Settings.NightCreatures && !_s.Cheats.NoMonsters && (minutes >= _s.Rules.MonsterHourIn(_s.Clock.Season) || minutes < 5 * 60);

    /// <summary>The map the monsters in the list belong to.</summary>
    World? _monsterWorld;
    /// <summary>The night's monsters outside, kept aside while the farmer is down in a castle or crypt.</summary>
    List<Monster>? _outdoorMonsters;

    /// <summary>How close the farmer comes before a monster lying in wait in a castle or crypt stirs.</summary>
    const float LairWake = 84;

    /// <summary>The farmer's level, as far as the monsters care: nothing, if the world doesn't let them grow.</summary>
    int MonsterLevel => _s.Rules.GrowingMonsters ? _s.Level : 0;

    /// <summary>
    /// Through a door into a castle or crypt, the monsters outside stay outside and the ones living down
    /// there come out of their lairs, fresh every visit. Back out, the night's monsters are where they were.
    /// </summary>
    void MonstersFollowWorld()
    {
        var w = _s.World;
        if (w == _monsterWorld) return;
        var was = _monsterWorld;
        _monsterWorld = w;
        if (was != null)
        {
            ClearMagic();
            ClearHostile();
        }
        if (was is { IsDungeon: true })
        {
            _monsters.Clear();
            _popups.Clear();
            if (_outdoorMonsters != null) _monsters.AddRange(_outdoorMonsters);
            _outdoorMonsters = null;
        }
        if (!w.IsDungeon) return;
        _outdoorMonsters = new List<Monster>(_monsters);
        _monsters.Clear();
        SpawnLairs(w);
    }

    void SpawnLairs(World w)
    {
        // Gentler games leave some lairs empty; harder ones put a second monster in some.
        float numbers = _s.Rules.MonsterNumbers;
        foreach (var l in w.Lairs)
        {
            // The great chamber's boss (an old save's golem is the ruin's own boss now); a beaten one stays beaten.
            var kind = Monsters.IsVaultBoss(l.Kind) ? VaultBossOf(w) : l.Kind;
            if (Monsters.IsVaultBoss(kind) && _s.BossesBeaten.Contains(w.BuildingId)) continue;
            if (kind == MonsterKind.King && _s.BossesBeaten.Contains(Monsters.KingKey(w.BuildingId))) continue;
            if (!l.Guard && numbers < 1 && _rng.NextDouble() > numbers) continue;
            AddLurker(kind, new Vector2(l.X * 16 + 8, l.Y * 16 + 10));
            if (!Monsters.IsBoss(kind) && numbers > 1 && _rng.NextDouble() < numbers - 1)
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (w.CanStand(l.X + dx, l.Y + dy, 0) && w.IsClear(l.X + dx, l.Y + dy))
                    {
                        AddLurker(kind, new Vector2((l.X + dx) * 16 + 8, (l.Y + dy) * 16 + 10));
                        break;
                    }
        }
    }

    void AddLurker(MonsterKind kind, Vector2 at)
    {
        var m = MakeMonster(kind, at);
        m.ShowNow();
        m.WakeRange = Monsters.IsVaultBoss(kind) ? GolemWake : kind == MonsterKind.King ? KingWake : LairWake;
        _monsters.Add(m);
    }

    /// <summary>How close the farmer comes before a sleeping golem stirs: it has the whole chamber to itself.</summary>
    const float GolemWake = 112;
    /// <summary>The king stirs once the farmer is well up the hall towards his throne.</summary>
    const float KingWake = 128;

    const float NoticeRange = 120;
    float _screamChance = 0.4f;   // not every monster shrieks on seeing the farmer: some come on quietly
    float _screamWait;
    int _screams;

    /// <summary>
    /// The first time a monster comes near enough to see the farmer, now and then it shrieks
    /// (a slime's gurgling squeal, a gnome's cackle, a skeleton's rattling scream), with a "!" over it.
    /// </summary>
    void Notice(Monster m, Vector2 farmer)
    {
        if (m.Noticed || m.Lurking || Vector2.DistanceSquared(m.Pos, farmer) > NoticeRange * NoticeRange) return;
        m.Noticed = true;
        if (Monsters.IsBoss(m.Kind) || _screamWait > 0 || _rng.NextDouble() >= _screamChance) return;
        _screamWait = 2.5f;
        _screams++;
        string cry = m.Kind switch
        {
            MonsterKind.Slime => "slimeshriek", MonsterKind.Gnome => "gnomecackle", MonsterKind.Bat => "batshriek",
            MonsterKind.Wolf => "howl", MonsterKind.Ghost => "ghost", MonsterKind.Mage => "magelaugh",
            MonsterKind.Spider or MonsterKind.Weaver => "spiderhiss", _ => "bonescream",
        };
        SfxAt(cry, m.Pos, 0.6f, m is Skeleton { Type: SkeletonType.Brute } ? 0.02f : 0.12f);
        _popups.Add((m.Pos - new Vector2(0, m.Height * m.Size + 20), "!", Hex(0xFF6A4A), 0));
    }

    void UpdateMonsters(float dt, int minutes, bool inside)
    {
        _screamWait = Math.Max(0, _screamWait - dt);
        MonstersFollowWorld();
        // Down in a castle or crypt the monsters there are about at any hour, torch or not.
        bool dungeon = _s.World.IsDungeon;
        if (dungeon) inside = false;
        var w = _s.World.IsDungeon ? _s.World : _s.Outdoors;
        _lightScan -= dt;
        if (_lightScan <= 0)
        {
            _lightScan = 0.5f;
            ScanLights();
        }
        // Lamps, fires and lit windows keep every monster out. The torch in the farmer's hand only scares slimes
        // (gnomes and skeletons are bolder), and on Hard not even them.
        bool lit(Vector2 p) => !dungeon && _safeLights.Any(l => Vector2.DistanceSquared(p, l.Pos) < l.Radius * l.Radius);
        bool torch = !inside && !dungeon && _s.Rules.TorchScares && (_player.TorchLit || _s.SelectedItem?.Id == "torch");
        var torchAt = _player.Pos;
        // The little moon keeps all but the great ones off, as a lamp does.
        bool small(Vector2 p) => lit(p) || Moonlit(p);
        bool shy(Vector2 p) => small(p) || (torch && Vector2.DistanceSquared(p, torchAt) < TorchFear * TorchFear);

        // Down there, the lairs are all there is: nothing comes or goes with the hour.
        if (!dungeon && !MonsterTime(minutes))
        {
            foreach (var m in _monsters)
                if (!m.Summoned) m.Leaving = true;
        }
        // With friends, the host's game brings the night's monsters for everyone; friends' games follow along.
        else if ((!inside || FriendsOutside) && !dungeon && !IsGuest && _mode is Mode.Playing or Mode.Chat or Mode.Invite)
        {
            _spawnTimer -= dt;
            int alive = _monsters.Count(m => !m.Dead && !m.Leaving);
            float numbers = _s.Rules.MonsterNumbers;
            int most = Math.Max(1, (int)MathF.Round(Monsters.MostAtOnce(_s.DaysPlayed) * numbers)) + Monsters.NumbersGrowth(MonsterLevel);
            if (_spawnTimer <= 0 && alive < most)
            {
                _spawnTimer = (5 + (float)_rng.NextDouble() * 8) / numbers;
                TrySpawnMonster(w, shy, SpawnAround(), Monsters.Pick(_rng, _s.DaysPlayed, minutes, _s.Rules.NoGraceNights, MonsterLevel,
                    forest: Monsters.Forest(_s.Outdoors.Layout.BiomeAt(_player.Tile.X)), wolves: Quests.Wanted(_s, "beast:wolf")));
            }
        }

        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            var p = _popups[i];
            p.T += dt;
            if (p.T > 0.7f) _popups.RemoveAt(i);
            else _popups[i] = p;
        }

        if (!inside || FriendsOutside)
        {
            var me = _player.Pos;
            _flankTimer -= dt;
            if (_flankTimer <= 0)
            {
                _flankTimer = 0.25f;
                AssignFlanks();
            }
            foreach (var m in _monsters)
            {
                // Each goes for the nearest farmer; only blows at this game's own farmer hurt here.
                var feet = inside ? Chase(m, null) : Chase(m, me);
                bool mine = !inside && feet == me;
                if (m is Titan brooding) m.Minions = BroodOf(m, brooding.BroodKind);
                m.Update(dt, w, feet, m.Kind == MonsterKind.Slime ? shy : Monsters.IsBoss(m.Kind) ? lit : small);
                FollowHost(m, dt);
                if (m.Say != null) SfxAt(m.Say, m.Pos, Monsters.IsBoss(m.Kind) ? 0.9f : 0.55f, 0.1f);
                if (m is Golem { Roared: true } golem) GolemRoars(golem);
                if (m is King king) KingMoves(king);
                if (Monsters.IsBoss(m.Kind)) BossTurn(m);
                CheckBossIntro(m);
                if (m.Throw is { } launch) Launch(m, launch);
                if (!m.Active || m.Helpless || _mode is not (Mode.Playing or Mode.Chat)) continue;
                if (!mine)
                {
                    m.Strike(feet);
                    continue;
                }
                Notice(m, feet);
                // Jumping over a monster (or its club) is a fine way to dodge it.
                if (_player.HurtFlash > 0 || _player.Z >= 7 || _player.Rolling) continue;
                int damage = m.Showing ? 0 : m.Strike(feet);
                if (damage > 0) HurtBy(m, damage);
            }
        }
        _monsters.RemoveAll(m => m.Gone);
        BringBroods();
    }

    void TrySpawnMonster(World w, Func<Vector2, bool> avoid, float aroundX, MonsterKind kind)
    {
        for (int i = 0; i < 12; i++)
        {
            float side = _rng.Next(2) == 0 ? -1 : 1;
            float x = aroundX + side * (HighmeadowGame.ViewW / 2f + 20 + _rng.Next(60));
            int ty = w.Horizon + 1 + _rng.Next(w.Height - w.Horizon - 2);
            int tx = (int)MathF.Floor(x / 16);
            var p = new Vector2(tx * 16 + 8, ty * 16 + 10);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff || avoid(p)) continue;
            _monsters.Add(MakeMonster(kind, p));
            // Wolves run in packs: one or two more lope in close behind the first.
            if (kind == MonsterKind.Wolf)
                for (int k = 1 + _rng.Next(2); k > 0; k--)
                {
                    var q = p + new Vector2(_rng.Next(-24, 25), _rng.Next(-20, 21));
                    int qx = (int)MathF.Floor(q.X / 16), qy = (int)MathF.Floor(q.Y / 16);
                    if (w.InBounds(qx, qy) && !w.IsSolid(qx, qy) && w.GroundAt(qx, qy) is not (Ground.Water or Ground.Cliff) && !avoid(q))
                        _monsters.Add(MakeMonster(kind, q));
                }
            return;
        }
    }

    /// <summary>
    /// A new monster, as tough and quick as the world's rules and the farmer's level make it. Skeletons
    /// come in kinds; the higher the level, the more of the harder ones.
    /// </summary>
    Monster MakeMonster(MonsterKind kind, Vector2 at, bool? forceChampion = null, SkeletonType? type = null)
    {
        var rules = _s.Rules;
        int level = MonsterLevel;
        bool champion = !Monsters.IsBoss(kind) && (forceChampion ?? _rng.NextDouble() < rules.ChampionChance + Monsters.ChampionGrowth(level));
        var sort = type ?? Monsters.PickSkeleton(_rng, _s.DaysPlayed, level, rules.NoGraceNights);
        float tough = rules.MonsterToughness * (champion ? 2 : 1) * Monsters.HealthGrowth(kind, level)
            * (kind == MonsterKind.Skeleton ? Monsters.Toughness(sort) : 1)
            * (Monsters.IsBoss(kind) ? Monsters.GolemToughness(_s.Inside is { } ruin ? Dungeons.Tier(ruin) : 0) : 1);
        int hp = Math.Max(1, (int)MathF.Round((Monsters.MaxHp(kind, _s.Clock.Year) + _rng.Next(2)) * tough));
        Monster m = kind switch
        {
            _ when Monsters.IsBoss(kind) => MakeBoss(kind, at, hp),
            MonsterKind.Gnome => new Gnome(at, hp, _rng.Next()),
            MonsterKind.Skeleton => new Skeleton(at, hp, _rng.Next(), sort),
            MonsterKind.Bat => new Bat(at, hp, _rng.Next()),
            MonsterKind.Wolf => new Wolf(at, hp, _rng.Next()),
            MonsterKind.Ghost => new Ghost(at, hp, _rng.Next()),
            MonsterKind.Mage => new Mage(at, hp, _rng.Next()),
            MonsterKind.Mimic => new Mimic(at, hp, _rng.Next()),
            MonsterKind.Spider => new Spider(at, hp, _rng.Next()),
            MonsterKind.Weaver => new Weaver(at, hp, _rng.Next()),
            _ => new Slime(at, hp, _rng.Next()),
        };
        m.Pace = rules.MonsterPace * Monsters.PaceGrowth(level);
        m.Champion = champion;
        return m;
    }

    float _flankTimer;
    /// <summary>The monster keeping the farmer busy in front while the others go round. It keeps the job until it's beaten or drifts off.</summary>
    Monster? _front;

    /// <summary>
    /// Monsters gang up: with two or more on the farmer, one keeps them busy in front while the rest make
    /// for their back and sides, where the sword isn't. One alone comes straight on, until it takes a
    /// blow; then it tries to get round behind too. Archers and brutes keep their distance.
    /// </summary>
    void AssignFlanks()
    {
        var feet = _player.Pos;
        var facing = Player.DirOffset(_player.Dir).ToVector2();
        var near = _monsters.Where(m => m.Active && !m.Lurking && m.Melee && Vector2.DistanceSquared(m.Pos, feet) < 120 * 120)
            .OrderBy(m => Vector2.DistanceSquared(m.Pos, feet)).ToList();
        foreach (var m in _monsters) m.Flank = Vector2.Zero;
        if (near.Count == 0)
        {
            _front = null;
            return;
        }
        if (near.Count == 1)
        {
            _front = near[0];
            if (near[0].SinceHit < 4) near[0].Flank = -facing;
            return;
        }
        // A new one to keep the farmer busy: whoever is closest, counting those they face as closer still.
        if (_front == null || !near.Contains(_front))
            _front = near.OrderBy(m =>
            {
                var to = m.Pos - feet;
                float d = to.Length();
                return d * (1.6f - (d > 0.01f ? Vector2.Dot(facing, to / d) : 0));
            }).First();
        // The rest take the spots straight behind, and behind to either side.
        var back = -facing;
        var spots = new List<Vector2> { back, Rotate(back, 0.9f), Rotate(back, -0.9f) };
        foreach (var m in near)
        {
            if (m == _front || spots.Count == 0) continue;
            var bearing = m.Pos - feet;
            float now = MathF.Atan2(bearing.Y, bearing.X);
            // Whichever free spot is the shortest way round from where it is.
            var best = spots.OrderBy(s => MathF.Abs(MathHelper.WrapAngle(MathF.Atan2(s.Y, s.X) - now))).First();
            spots.Remove(best);
            m.Flank = best;
        }
    }

    static Vector2 Rotate(Vector2 v, float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
    }

    /// <summary>A monster's blow landed: champions hit half as hard again, and the monster is bumped back.</summary>
    void HurtBy(Monster m, int damage)
    {
        if (m.Champion) damage = damage * 3 / 2;
        m.Landed(_player.Pos);
        m.Knock(_player.Pos, 60);
        bool heavy = m.Kind == MonsterKind.Skeleton || Monsters.IsBoss(m.Kind);
        if (m is King { Dashing: true } or Titan { Dashing: true }) HurtFrom(m.Pos, damage, 300, 0.4f);   // bowled right over
        else HurtFrom(m.Pos, damage, heavy ? 190 : 150, heavy ? 0.22f : 0.15f);
        if (m.Kind == MonsterKind.Slime) Sfx("slime", 0.6f, 0.1f);
        if (m.Kind is MonsterKind.Spider or MonsterKind.Weaver) Sfx("spiderbite", 0.7f, 0.1f);
    }

    /// <summary>
    /// Something at <paramref name="from"/> hurt the farmer (a blow, an arrow, a bomb, flames): hearts lost (more
    /// as the farmer's level goes up, if monsters grow), a push away and a flash, and fainting if that was the last of them.
    /// </summary>
    void HurtFrom(Vector2 from, int damage, float knock = 150, float shake = 0.15f, bool burnt = false, Boost ward = Boost.None)
    {
        if (Frozen || _spared > 0 || _fall is { Gone: false }) return;   // nobody is hurt during a cutscene, nor by a boss that's beaten
        if (Unhurt || OfStone(from)) return;
        if (_s.Bonus(Boost.Dodge) > 0 && _rng.NextDouble() < _s.Capped(Boost.Dodge, 0.35f))
        {
            // The Evasion path: a step aside at the last moment, and a breath before the next blow can land.
            _player.HurtFlash = 0.45f;
            _popups.Add((_player.Pos - new Vector2(0, 30), "Dodged!", Hex(0xBFE8FF), 0));
            Sfx("swing", 0.4f, 0.2f);
            return;
        }
        float warded = ward == Boost.None ? 1 : 1 - Math.Min(1, _s.Capped(ward, 0.6f));
        if (warded <= 0.001f)
        {
            // The Ember Robe: the flames lick round the farmer and do no harm at all.
            _popups.Add((_player.Pos - new Vector2(0, 30), "Fireproof!", Hex(0xFFC87A), 0));
            _fire.Blast(_player.Pos - new Vector2(0, 8), 40);
            return;
        }
        if (ShieldInTheWay(from, knock)) return;
        PutAway();   // that's the end of the song
        damage = Math.Max(1, (int)MathF.Round(damage * Monsters.DamageGrowth(MonsterLevel) * warded));
        int had = _s.Health;
        bool fainted = _s.Hurt(damage);
        NoteHurt(had - _s.Health);
        _player.HurtFlash = 1.1f;
        _player.Bounce.Kick(-2.4f);
        var away = _player.Pos - from;
        if (away.LengthSquared() < 0.01f) away = new Vector2(0, 1);
        away.Normalize();
        _knock = away * knock;
        _shake = Math.Max(_shake, shake);
        Sfx("hurt", 0.7f, 0.08f);
        if (burnt)
        {
            Sfx("flames", 0.4f, 0.1f);
            Parts.Burst(_player.Pos - new Vector2(0, 8), new Color(255, 140, 50), 6, 40, 60, 1);
        }
        if (fainted)
        {
            _fainted = true;
            if (!_s.Rules.KeepItems)
            {
                _satchels = _s.DropSatchels(_player.Tile.X, _player.Tile.Y).Count;
                if (_satchels > 0) _player.Carrying = null;
            }
            StartFaint();
            return;
        }
        if (_s.Counter(Achievements.Monsters) == 0 && !_hud.Noticing)
            _hud.Notice(_s.World.IsDungeon
                ? "Ouch! A sword sends monsters packing, and food mends your hearts. The way out is back the way you came."
                : "Ouch! Monsters come out at night. Lamps and fires keep them away, a sword sends them packing, and food mends your hearts.", 5f);
        else if (_s.Health <= 2 * GameState.HeartHp && !_warnedHurt)
        {
            _warnedHurt = true;
            _hud.Notice("You're badly hurt! Eat something, or get home to bed.", 4f);
        }
    }

    /// <summary>
    /// Hits the monsters within reach of a spot (in front of the farmer for the sword, around a tile for the
    /// scythe). Each is pushed back and flashes; beaten ones leave their loot. Returns how many were hit.
    /// </summary>
    int HitMonsters(int damage, Vector2 center, float reach, float push, Vector2? from = null, Action<Monster>? also = null, bool sword = false, HashSet<object>? once = null, Func<Monster, bool>? only = null)
    {
        int hits = 0, kills = 0, dealt = damage;
        foreach (var m in _monsters)
        {
            if (!m.Active || Vector2.Distance(m.Center, center) > reach + m.Radius * m.Size) continue;
            if (only != null && !only(m) || once != null && !once.Add(m)) continue;
            hits++;
            var mid = m.Center;
            var over = m.Pos - new Vector2((_rng.Next(5) - 2) * 2, m.Height * m.Size + 17);
            bool crit = false;
            damage = dealt;
            if (sword)
            {
                // Combat perks: big foes take more, a lucky blow lands double, and a shield may split clean through.
                bool big = Monsters.IsBoss(m.Kind) || m.Champion || m is Skeleton { Type: SkeletonType.Brute };
                if (big && _s.Bonus(Boost.BossDamage) > 0) damage = (int)MathF.Round(damage * (1 + _s.Bonus(Boost.BossDamage)));
                crit = _s.Bonus(Boost.CritChance) > 0 && _rng.NextDouble() < _s.Bonus(Boost.CritChance);
                if (crit) damage *= 2;
                if (m is Skeleton { Shielded: true } sk && _s.Bonus(Boost.ShieldBreak) > 0 && _rng.NextDouble() < _s.Bonus(Boost.ShieldBreak))
                {
                    sk.SplitShield();
                    _popups.Add((over - new Vector2(0, 8), "Split!", Hex(0xE8C27A), 0));
                    Parts.Burst(mid, Hex(0xB07A44), 10, 60, 50, 2);
                }
            }
            if (!m.Hit(damage, from ?? _player.Pos, push))
            {
                // Caught on a shield: it splits apart, and the next blow will get through.
                _popups.Add((over, "Shield!", Hex(0xE8C27A), 0));
                Parts.Burst(mid, Hex(0xB07A44), 10, 60, 50, 2);
                Parts.Burst(mid, Hex(0x6E4422), 6, 50, 50, 1);
                Sfx("shieldbreak", 0.8f, 0.08f);
                continue;
            }
            also?.Invoke(m);
            TellHostHit(m, damage, from ?? _player.Pos, push);
            _popups.Add((over, crit ? damage + "!" : damage.ToString(), crit ? Hex(0xFFD45A) : Hex(0xFFF3D6), 0));
            if (crit) Parts.Sparkle(mid, Hex(0xFFE27A), 4);
            switch (m.Kind)
            {
                case MonsterKind.Slime:
                    Parts.Burst(mid, Hex(0x7FD36A), 6, 45, 40, 2);
                    break;
                case MonsterKind.Gnome:
                    Parts.Burst(mid, Hex(0xE8E4DA), 5, 40, 40, 1);
                    break;
                case MonsterKind.Golem:
                    // Chips of stone and tufts of moss.
                    Parts.Burst(mid, Hex(0x9A988C), 7, 50, 50, 2);
                    Parts.Burst(mid - new Vector2(0, 8), Hex(0x6C9C3A), 4, 40, 50, 1);
                    break;
                case MonsterKind.King:
                    // Sparks off the plate.
                    Parts.Burst(mid, Hex(0xB4C0D4), 6, 60, 40, 1);
                    Parts.Burst(mid, Hex(0xFFD27A), 4, 70, 40, 1);
                    break;
                case MonsterKind.Bat:
                    Parts.Burst(mid, Hex(0x4A3A5C), 5, 50, 30, 1);
                    break;
                case MonsterKind.Wolf:
                    // Tufts of grey fur.
                    Parts.Burst(mid, Hex(0x8C8C94), 6, 45, 40, 1);
                    Parts.Burst(mid, Hex(0xC8C4BC), 3, 35, 40, 1);
                    break;
                case MonsterKind.Ghost:
                    Parts.Burst(mid, Hex(0xBCD4FF), 6, 40, -20, 1);
                    break;
                case MonsterKind.Mage:
                    Parts.Burst(mid, Hex(0x5A3A8A), 5, 45, 40, 1);
                    Parts.Sparkle(mid, Hex(0xC89AFF), 3);
                    break;
                case MonsterKind.Spider or MonsterKind.Weaver:
                    // Dark ichor and a few tufts of silk.
                    Parts.Burst(mid, Hex(0x3C5A2A), 5, 45, 40, 1);
                    Parts.Burst(mid, Hex(0xE6E6F0), 3, 35, 30, 1);
                    break;
                case MonsterKind.Mimic:
                    // Chips of old wood, and a coin or two shaken loose.
                    Parts.Splinters(mid, Hex(0x8E5A32), Hex(0x4A2814), 6);
                    if (_rng.NextDouble() < 0.4) Parts.Sparkle(mid, Gfx.Gold, 2);
                    break;
                default:
                    if (!BossChips(m, mid)) Parts.Burst(mid, Hex(0xE8E0C8), 6, 50, 40, 1);
                    break;
            }
            if (m.Dead)
            {
                kills++;
                Defeated(m);
            }
            else Sfx(BossHitSound(m) ?? m.Kind switch { MonsterKind.Mimic => "chop", MonsterKind.Spider or MonsterKind.Weaver => "spiderhurt", MonsterKind.Skeleton => "bonk", MonsterKind.Golem => "stonehit", MonsterKind.King => "kinghit", MonsterKind.Ghost => "ghosthurt", _ => "hit" }, 0.8f, 0.1f);
        }
        if (hits > 0)
        {
            // Freeze for a beat so the blow lands; a little longer for the last one.
            _hitStop = Math.Max(_hitStop, kills > 0 ? 0.075f : 0.045f);
            _shake = Math.Max(_shake, kills > 0 ? 0.12f : 0.05f);
        }
        return hits;
    }

    void Defeated(Monster m)
    {
        var mid = m.Center;
        switch (m.Kind)
        {
            case MonsterKind.Slime:
                Sfx("slimedie", 0.8f, 0.1f);
                Parts.Burst(mid, Hex(0x3E2A5A), 10, 55, 50, 2);
                break;
            case MonsterKind.Gnome:
                Sfx("gnomedie", 0.8f, 0.1f);
                Parts.Smoke(mid, 1);
                Parts.Burst(mid, Hex(0x4A50AE), 8, 50, 50, 2);
                Parts.Sparkle(mid - new Vector2(0, 4), Gfx.Gold, 4);
                break;
            case MonsterKind.Bat:
                Sfx("batdie", 0.8f, 0.1f);
                Parts.Burst(mid, Hex(0x3A2C4A), 9, 55, 60, 1);
                Parts.Smoke(mid, 1);
                break;
            case MonsterKind.Wolf:
                Sfx("wolfdie", 0.8f, 0.08f);
                Parts.Burst(mid, Hex(0x8C8C94), 12, 55, 50, 2);
                Parts.Smoke(mid, 1);
                break;
            case MonsterKind.Ghost:
                // It thins out into a wisp of cold mist that rises and is gone.
                Sfx("ghostdie", 0.8f, 0.06f);
                Parts.Burst(mid, Hex(0xBCD4FF), 14, 45, -40, 2);
                Parts.Sparkle(mid - new Vector2(0, 6), Hex(0xE0ECFF), 6);
                break;
            case MonsterKind.Spider:
                // A squelch, and it curls up into a puff of dark ichor.
                Sfx("spiderdie", 0.7f, 0.12f);
                Parts.Burst(mid, Hex(0x3C5A2A), 8, 50, 50, 1);
                Parts.Burst(mid, Hex(0x2A2030), 5, 40, 50, 1);
                break;
            case MonsterKind.Weaver:
                // It thrashes and bursts, and its silk drifts down.
                Sfx("spiderdie", 0.9f, 0.04f);
                Parts.Burst(mid, Hex(0x3C5A2A), 14, 60, 50, 2);
                Parts.Burst(mid, Hex(0x2A2030), 8, 50, 50, 2);
                Parts.Burst(mid - new Vector2(0, 4), Hex(0xEEEEF6), 10, 45, -10, 1);
                Parts.Smoke(mid, 1);
                _shake = Math.Max(_shake, 0.12f);
                break;
            case MonsterKind.Mimic:
                // It bursts apart into planks and iron bands, and its hoard spills out in a glitter of gold.
                Sfx("mimicdie", 0.9f, 0.06f);
                Parts.Splinters(mid, Hex(0x8E5A32), Hex(0x4A2814), 18, 70, 80);
                Parts.Burst(mid, Hex(0x5A5A64), 6, 60, 60, 2);
                Parts.Sparkle(mid - new Vector2(0, 4), Gfx.Gold, 10);
                Parts.Smoke(mid, 1);
                _shake = Math.Max(_shake, 0.15f);
                break;
            case MonsterKind.Mage:
                // A crack of violet light, and only the robe left to fall.
                Sfx("magedie", 0.9f, 0.06f);
                Parts.Burst(mid, Hex(0x5A3A8A), 12, 60, 50, 2);
                Parts.Burst(mid, Hex(0xC89AFF), 10, 80, 20, 1);
                Parts.Sparkle(mid, Hex(0xE8D4FF), 8);
                Parts.Smoke(mid, 1);
                _shake = Math.Max(_shake, 0.15f);
                break;
            case MonsterKind.Golem:
                // It comes apart in a rumble of falling rock and a burst of petals, and stays down for good.
                _s.BossesBeaten.Add(_s.World.BuildingId);
                BossFalls(m, $"{((Golem)m).Title} crumbles! Its heart was full of ore and crystal.", null, Hex(0x9A988C), Hex(0xC8F07A), "golemdie", () =>
                {
                    Parts.Burst(m.Pos - new Vector2(0, 12), Hex(0x9A988C), 24, 90, 60, 2);
                    Parts.Burst(m.Pos - new Vector2(0, 20), Hex(0x6C9C3A), 12, 70, 60, 2);
                    foreach (var petal in new[] { 0xF48FB4, 0xF6D64A, 0xF6F2E8, 0x86AEF0, 0xB58AE8 })
                        Parts.Burst(m.Pos - new Vector2(0, 26), Hex((uint)petal), 5, 60, 30, 1);
                    Parts.Smoke(m.Pos - new Vector2(0, 8), 2);
                });
                break;
            case MonsterKind.King:
                // Down he goes in a crash of plate, and the crown rolls off across the floor.
                _s.BossesBeaten.Add(Monsters.KingKey(_s.World.BuildingId));
                BossFalls(m, $"{((King)m).Title} falls, and his crown rolls away across the floor.", null, Hex(0x9AA2B4), Hex(0xFFD27A), "kingdie", () =>
                {
                    Parts.Burst(m.Pos - new Vector2(0, 14), Hex(0x9AA2B4), 20, 90, 60, 2);
                    Parts.Burst(m.Pos - new Vector2(0, 20), Hex(0xA02636), 12, 70, 60, 2);
                    Parts.Sparkle(m.Pos - new Vector2(0, 24), Gfx.Gold, 10);
                    Parts.Smoke(m.Pos - new Vector2(0, 6), 2);
                });
                break;
            case var boss when Monsters.IsVaultBoss(boss):
                BossDefeated(m);
                break;
            case var called when Summons.IsSummoned(called):
                CalledDefeated(m);
                break;
            default:
                Sfx("bones", 0.8f, 0.08f);
                Parts.Burst(m.Pos - new Vector2(0, 4), Hex(0xD9D1B8), 10, 45, 40, 2);
                break;
        }
        // Beaten by a friend: they get the loot and the credit, this game only sees it go.
        if (_quietKill)
        {
            // (Whoever was in the fight and is after it for a quest has done what they were asked.)
            if (Monsters.IsBoss(m.Kind) && Vector2.Distance(m.Pos, _player.Pos) < 420)
            {
                _s.Signal(Quests.BeastKey(m.Kind));
                _s.Signal("boss", 1, m.Kind.ToString());
                if (Monsters.IsVaultBoss(m.Kind)) _s.Signal("vault", 1, m.Kind.ToString());
                if (Summons.IsSummoned(m.Kind)) _s.Signal("summoned", 1, m.Kind.ToString());
            }
            return;
        }
        _eventOrigin = m.Pos - new Vector2(0, 6);
        if (_s.Bonus(Boost.Lifesteal) > 0 && _s.Heal((int)_s.Bonus(Boost.Lifesteal)) is > 0 and var healed)
        {
            // The Warrior path: a win puts a little fight back in the farmer.
            _popups.Add((_player.Pos - new Vector2(0, 30), "+" + healed, Hex(0x7FE06A), 0));
            Parts.Sparkle(_player.Pos - new Vector2(0, 14), Hex(0x9BF04A), 3);
        }
        var type = (m as Skeleton)?.Type ?? SkeletonType.Club;
        int got = _ev.Count;
        _s.MonsterDefeated(m.Kind, _ev, type);
        if (m.Champion)
        {
            // A champion leaves twice the loot, and goes out with a flash of red and gold.
            _s.MonsterDefeated(m.Kind, _ev, type);
            _s.Bump(Achievements.Champions);
            Parts.Burst(mid, Hex(0xE8402E), 14, 70, 60, 2);
            Parts.Sparkle(mid - new Vector2(0, 6), Gfx.Gold, 8);
            _shake = Math.Max(_shake, 0.2f);
        }
        HoldLoot(m, got);
    }

    /// <summary>Health bars over hurt monsters, drawn in the world after everything else.</summary>
    void DrawMonsterBars(SpriteBatch sb, Vector2 cam)
    {
        foreach (var m in _monsters)
        {
            m.DrawNotes(sb, cam);
            m.DrawSpell(sb, cam);
            m.DrawBar(sb, cam);
        }
    }

    /// <summary>A faint glow at each monster's eyes, so they can be seen coming in the dark.</summary>
    void AddMonsterLights(Lights lights, Vector2 cam, float dark, float t)
    {
        if (dark < 0.2f || _s.World.IsInterior && !_s.World.IsDungeon) return;
        foreach (var m in _monsters)
        {
            if (m.Dead || m.Leaving || m.Shown <= 0) continue;
            // (Showing off, a boss throws its head about: its painted eyes do on their own then.)
            if (!m.Showing || m.ShowAt <= 0)
                lights.Add(m.Eyes - cam, (m.Champion ? 12 : 7) * m.Shown, (m.Champion ? new Color(255, 70, 50) : m.EyeColor) * m.Shown, (m.Champion ? 0.5f : 0.35f) * dark * m.Shown);
            AddBossLights(lights, m, cam, t);
            // Spiders are as dark as the walls they come along: enough light to see all of their legs by.
            if (m is Spider or Weaver) lights.Add(m.Center - cam, m is Weaver ? 34 : 22, Color.Lerp(m.EyeColor, new Color(255, 236, 214), 0.7f) * (0.62f * m.Shown));
            // A golem's chest glows green (orange once it's roused), lighting it up in the dark of its chamber.
            if (m is Golem { Up: true, Iron: false } golem)
                lights.Add(golem.Center - cam, 56, golem.Enraged ? new Color(255, 180, 120) : new Color(205, 240, 175), 0.15f * m.Shown);
            // The king blazes red while he gathers himself to charge.
            if (m is King { Bracing: true })
            {
                float pulse = 0.6f + 0.4f * MathF.Sin(t * 16);
                lights.Add(m.Center - cam, 64 * pulse, new Color(255, 40, 30), 0.75f * pulse);
            }
            // A brute about to throw blazes red, so the warning shows in the dark too.
            if (m is Skeleton { Warning: true })
            {
                float pulse = 0.6f + 0.4f * MathF.Sin(t * 16);
                lights.Add(m.Center - cam, 44 * pulse, new Color(255, 50, 30), 0.7f * pulse);
            }
        }
    }

    /// <summary>The damage numbers, drawn over the lit world so they read in the dark.</summary>
    void DrawPopups(SpriteBatch sb)
    {
        foreach (var (at, text, color, t) in _popups)
        {
            if (!Settings.Current.DamageNumbers && text.Length > 0 && char.IsDigit(text[0])) continue;
            float k = t / 0.7f;
            var p = ToScreen(at - new Vector2(0, 8 * (1 - (1 - k) * (1 - k))));
            float a = k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f;
            Gfx.Font.DrawShadowed(sb, text, new Vector2(MathF.Round(p.X - Gfx.Font.Measure(text) / 2f), MathF.Round(p.Y)),
                color * a, new Color(18, 10, 28) * a);
        }
    }

    /// <summary>The scythe catches monsters round the tile it cuts, gently.</summary>
    void ScytheMonsters(Point tile) => HitMonsters(1, TileCenter(tile), 12, 90);
}
