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

    bool MonsterTime(int minutes) => _g.Settings.NightCreatures && (minutes >= _s.Rules.MonsterHourIn(_s.Clock.Season) || minutes < 5 * 60);

    /// <summary>The map the monsters in the list belong to.</summary>
    World? _monsterWorld;
    /// <summary>The night's monsters outside, kept aside while the farmer is down in a castle or crypt.</summary>
    List<Monster>? _outdoorMonsters;

    /// <summary>How close the farmer comes before a monster lying in wait in a castle or crypt stirs.</summary>
    const float LairWake = 84;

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
        if (was != null) ClearMagic();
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
            if (!l.Guard && numbers < 1 && _rng.NextDouble() > numbers) continue;
            AddLurker(l.Kind, new Vector2(l.X * 16 + 8, l.Y * 16 + 10));
            if (numbers > 1 && _rng.NextDouble() < numbers - 1)
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (w.CanStand(l.X + dx, l.Y + dy, 0) && w.IsClear(l.X + dx, l.Y + dy))
                    {
                        AddLurker(l.Kind, new Vector2((l.X + dx) * 16 + 8, (l.Y + dy) * 16 + 10));
                        break;
                    }
        }
    }

    void AddLurker(MonsterKind kind, Vector2 at)
    {
        var m = MakeMonster(kind, at);
        m.ShowNow();
        m.WakeRange = LairWake;
        _monsters.Add(m);
    }

    void UpdateMonsters(float dt, int minutes, bool inside)
    {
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
        bool shy(Vector2 p) => lit(p) || (torch && Vector2.DistanceSquared(p, torchAt) < TorchFear * TorchFear);

        // Down there, the lairs are all there is: nothing comes or goes with the hour.
        if (!dungeon && !MonsterTime(minutes))
            foreach (var m in _monsters) m.Leaving = true;
        else if (!inside && !dungeon && _mode == Mode.Playing)
        {
            _spawnTimer -= dt;
            int alive = _monsters.Count(m => !m.Dead && !m.Leaving);
            float numbers = _s.Rules.MonsterNumbers;
            int most = Math.Max(1, (int)MathF.Round(Monsters.MostAtOnce(_s.DaysPlayed) * numbers));
            if (_spawnTimer <= 0 && alive < most)
            {
                _spawnTimer = (5 + (float)_rng.NextDouble() * 8) / numbers;
                TrySpawnMonster(w, shy, Monsters.Pick(_rng, _s.DaysPlayed, minutes, _s.Rules.NoGraceNights));
            }
        }

        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            var p = _popups[i];
            p.T += dt;
            if (p.T > 0.7f) _popups.RemoveAt(i);
            else _popups[i] = p;
        }

        if (!inside)
        {
            var feet = _player.Pos;
            foreach (var m in _monsters)
            {
                m.Update(dt, w, feet, m.Kind == MonsterKind.Slime ? shy : lit);
                if (m.Say != null) SfxAt(m.Say, m.Pos, 0.55f, 0.1f);
                if (!m.Active || _mode != Mode.Playing) continue;
                // Jumping over a monster (or its club) is a fine way to dodge it.
                if (_player.HurtFlash > 0 || _player.Z >= 7 || _player.Rolling) continue;
                int damage = m.Strike(feet);
                if (damage > 0) HurtBy(m, damage);
            }
        }
        _monsters.RemoveAll(m => m.Gone);
    }

    void TrySpawnMonster(World w, Func<Vector2, bool> avoid, MonsterKind kind)
    {
        for (int i = 0; i < 12; i++)
        {
            float side = _rng.Next(2) == 0 ? -1 : 1;
            float x = _player.Pos.X + side * (HighmeadowGame.ViewW / 2f + 20 + _rng.Next(60));
            int ty = w.Horizon + 1 + _rng.Next(w.Height - w.Horizon - 2);
            int tx = (int)MathF.Floor(x / 16);
            var p = new Vector2(tx * 16 + 8, ty * 16 + 10);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff || avoid(p)) continue;
            _monsters.Add(MakeMonster(kind, p));
            return;
        }
    }

    Monster MakeMonster(MonsterKind kind, Vector2 at, bool? forceChampion = null)
    {
        var rules = _s.Rules;
        bool champion = forceChampion ?? _rng.NextDouble() < rules.ChampionChance;
        float tough = rules.MonsterToughness * (champion ? 2 : 1);
        int hp = Math.Max(1, (int)MathF.Round((Monsters.MaxHp(kind, _s.Clock.Year) + _rng.Next(2)) * tough));
        Monster m = kind switch
        {
            MonsterKind.Gnome => new Gnome(at, hp, _rng.Next()),
            MonsterKind.Skeleton => new Skeleton(at, hp, _rng.Next()),
            _ => new Slime(at, hp, _rng.Next()),
        };
        m.Pace = rules.MonsterPace;
        m.Champion = champion;
        return m;
    }

    /// <summary>A monster's blow landed: hearts lost, a push and a flash, and fainting if that was the last of them.</summary>
    void HurtBy(Monster m, int damage)
    {
        if (m.Champion) damage = damage * 3 / 2;
        m.Landed(_player.Pos);
        bool fainted = _s.Hurt(damage);
        _player.HurtFlash = 1.1f;
        var away = _player.Pos - m.Pos;
        if (away.LengthSquared() < 0.01f) away = new Vector2(0, 1);
        away.Normalize();
        _knock = away * (m.Kind == MonsterKind.Skeleton ? 190 : 150);
        m.Knock(_player.Pos, 60);
        _shake = Math.Max(_shake, m.Kind == MonsterKind.Skeleton ? 0.22f : 0.15f);
        Sfx("hurt", 0.7f, 0.08f);
        if (m.Kind == MonsterKind.Slime) Sfx("slime", 0.6f, 0.1f);
        if (fainted)
        {
            _fainted = true;
            if (!_s.Rules.KeepItems)
            {
                _satchels = _s.DropSatchels(_player.Tile.X, _player.Tile.Y).Count;
                if (_satchels > 0) _player.Carrying = null;
            }
            StartSleep(passedOut: true);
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
    int HitMonsters(int damage, Vector2 center, float reach, float push, Vector2? from = null, Action<Monster>? also = null)
    {
        int hits = 0, kills = 0;
        foreach (var m in _monsters)
        {
            if (!m.Active || Vector2.Distance(m.Center, center) > reach + m.Radius * m.Size) continue;
            hits++;
            m.Hit(damage, from ?? _player.Pos, push);
            also?.Invoke(m);
            _popups.Add((m.Pos - new Vector2((_rng.Next(5) - 2) * 2, m.Height + 17), damage.ToString(), Hex(0xFFF3D6), 0));
            var mid = m.Center;
            switch (m.Kind)
            {
                case MonsterKind.Slime:
                    Parts.Burst(mid, Hex(0x7FD36A), 6, 45, 40, 2);
                    break;
                case MonsterKind.Gnome:
                    Parts.Burst(mid, Hex(0xE8E4DA), 5, 40, 40, 1);
                    break;
                default:
                    Parts.Burst(mid, Hex(0xE8E0C8), 6, 50, 40, 1);
                    break;
            }
            if (m.Dead)
            {
                kills++;
                Defeated(m);
            }
            else Sfx(m.Kind == MonsterKind.Skeleton ? "bonk" : "hit", 0.8f, 0.1f);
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
            default:
                Sfx("bones", 0.8f, 0.08f);
                Parts.Burst(m.Pos - new Vector2(0, 4), Hex(0xD9D1B8), 10, 45, 40, 2);
                break;
        }
        _eventOrigin = m.Pos - new Vector2(0, 6);
        _s.MonsterDefeated(m.Kind, _ev);
        if (m.Champion)
        {
            // A champion leaves twice the loot, and goes out with a flash of red and gold.
            _s.MonsterDefeated(m.Kind, _ev);
            _s.Bump(Achievements.Champions);
            Parts.Burst(mid, Hex(0xE8402E), 14, 70, 60, 2);
            Parts.Sparkle(mid - new Vector2(0, 6), Gfx.Gold, 8);
            _shake = Math.Max(_shake, 0.2f);
        }
    }

    /// <summary>Health bars over hurt monsters, drawn in the world after everything else.</summary>
    void DrawMonsterBars(SpriteBatch sb, Vector2 cam)
    {
        foreach (var m in _monsters) m.DrawBar(sb, cam);
    }

    /// <summary>A faint glow at each monster's eyes, so they can be seen coming in the dark.</summary>
    void AddMonsterLights(Lights lights, Vector2 cam, float dark)
    {
        if (dark < 0.2f || _s.World.IsInterior && !_s.World.IsDungeon) return;
        foreach (var m in _monsters)
            if (!m.Dead && !m.Leaving && m.Shown > 0)
                lights.Add(m.Eyes - cam, (m.Champion ? 12 : 7) * m.Shown, (m.Champion ? new Color(255, 70, 50) : m.EyeColor) * m.Shown, (m.Champion ? 0.5f : 0.35f) * dark * m.Shown);
    }

    /// <summary>The damage numbers, drawn over the lit world so they read in the dark.</summary>
    void DrawPopups(SpriteBatch sb)
    {
        foreach (var (at, text, color, t) in _popups)
        {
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
