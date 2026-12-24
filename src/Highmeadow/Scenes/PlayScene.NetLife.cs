using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// Monsters and farm animals with friends. The host's game brings the night's monsters for everyone:
/// each goes for the nearest farmer, and their places and health go out ten times a second. A friend's
/// game keeps a copy of each that moves and swings on its own but is drawn to where the host has it;
/// a friend's blows go to the host, and only blows at a game's own farmer hurt there. Whoever lands the
/// last blow gets the loot. The farm animals belong to the host's farm: friends see them where the host's
/// game has them, and can pet them.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A monster beaten in another game: seen to go, without loot or credit here.</summary>
    bool _quietKill;
    int _monsterIds;
    float _netMonstersT, _netAnimalsT, _netAnimalDataT, _monstersHeardT, _animalSpotsT = 99;
    string? _lastAnimalJson;
    readonly Dictionary<int, Vector2> _netMonsterAt = new();
    readonly Dictionary<int, Vector2> _animalSpots = new();

    /// <summary>Host: a friend is out in the valley (so the night goes on there even with the host indoors).</summary>
    bool FriendsOutside => IsHosting && ReadyFarmers.Any(f => f.State.Location == 0);

    /// <summary>Where a monster heads: the nearest farmer in the valley (on the host), this game's farmer otherwise.</summary>
    Vector2 Chase(Monster m, Vector2? me)
    {
        // Whoever's in the night cloak after dark isn't seen until it's nearly on their toes.
        bool hidden = me.HasValue && _s.Unseen && !Sees(m, me.Value);
        var best = hidden ? Astray(m) : me ?? m.Pos;
        float bestD = me.HasValue && !hidden ? Vector2.DistanceSquared(m.Pos, me.Value) : float.MaxValue;
        if (!IsHosting) return best;
        foreach (var f in ReadyFarmers)
        {
            if (f.State.Location != 0) continue;
            var p = new Vector2(f.State.X, f.State.Y);
            float d = Vector2.DistanceSquared(m.Pos, p);
            if (d >= bestD) continue;
            if (f.Look.Cloak == Heirlooms.Cloak && _s.Clock.IsNight && !Sees(m, p))
            {
                if (bestD == float.MaxValue) best = Astray(m);
                continue;
            }
            (best, bestD) = (p, d);
        }
        return best;
    }

    /// <summary>A boss sees through the night cloak, and so does anything that's just been hit, or that's right there.</summary>
    static bool Sees(Monster m, Vector2 farmer) =>
        Monsters.IsBoss(m.Kind) || m.SinceHit < 8 || Vector2.DistanceSquared(m.Pos, farmer) < Heirlooms.CloakSight * Heirlooms.CloakSight;

    /// <summary>Nobody there, as far as it can see: it wanders off, this way for a while and then that way.</summary>
    Vector2 Astray(Monster m)
    {
        float a = ((m.Seed & 1023) * 0.37f + MathF.Floor((_g.Time + (m.Seed & 7)) / 3.5f) * 2.4f) % MathF.Tau;
        return m.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * 420;
    }

    /// <summary>Monsters come in around a farmer in the valley, any of them.</summary>
    float SpawnAround()
    {
        var xs = new List<float>();
        if (!_s.World.IsInterior) xs.Add(_player.Pos.X);
        if (IsHosting)
            foreach (var f in ReadyFarmers)
                if (f.State.Location == 0) xs.Add(f.State.X);
        return xs.Count == 0 ? _player.Pos.X : xs[_rng.Next(xs.Count)];
    }

    /// <summary>A friend's copy of a monster is drawn to where the host's game has it.</summary>
    void FollowHost(Monster m, float dt)
    {
        if (!IsGuest || m.NetId == 0 || !_netMonsterAt.TryGetValue(m.NetId, out var at)) return;
        if (Vector2.DistanceSquared(m.Pos, at) > 48 * 48) m.Pos = at;
        else m.Pos = Vector2.Lerp(m.Pos, at, 1 - MathF.Exp(-dt * 10));
    }

    /// <summary>A friend's farm animal walks where the host's game has it. False when there's no word from the host.</summary>
    bool FollowHost(FarmAnimal a, float dt)
    {
        if (!IsGuest || _animalSpotsT > 1.5f || !_animalSpots.TryGetValue(a.Data.Id, out var p)) return false;
        a.Follow(dt, p);
        return true;
    }

    void TellHostHit(Monster m, int damage, Vector2 from, float push)
    {
        if (!IsGuest || m.NetId == 0) return;
        _net!.Send(Wire.Message(Op.MonsterHit, w =>
        {
            w.Write(m.NetId);
            w.Write((short)damage);
            w.Write(from.X);
            w.Write(from.Y);
            w.Write(push);
        }));
    }

    void TellHostPet(Animal a)
    {
        if (IsGuest) _net!.Send(Wire.Message(Op.PetAnimal, w => w.Write(a.Id)));
    }

    // ───────────────────────── The host ─────────────────────────

    void HostLife(float dt)
    {
        var net = _net!;
        bool someoneOut = FriendsOutside;
        _netMonstersT += dt;
        // Down in a castle or crypt the night outside waits, so there's nothing to tell.
        if (_netMonstersT >= 0.1f && someoneOut && _outdoorMonsters == null && !_s.World.IsDungeon)
        {
            _netMonstersT = 0;
            // The bosses of the ruins stay with whoever went down there; the ones called up in the valley are everyone's.
            var list = _monsters.Where(m => (!Monsters.IsBoss(m.Kind) || m.Summoned) && !m.Gone).ToList();
            foreach (var m in list)
                if (m.NetId == 0) m.NetId = ++_monsterIds;
            net.Broadcast(Wire.Message(Op.Monsters, w =>
            {
                w.Write((ushort)list.Count);
                foreach (var m in list)
                {
                    w.Write(m.NetId);
                    w.Write((byte)m.Kind);
                    w.Write((byte)((m as Skeleton)?.Type ?? SkeletonType.Club));
                    w.Write(m.Pos.X);
                    w.Write(m.Pos.Y);
                    w.Write((short)Math.Max(0, m.Hp));
                    w.Write((short)m.MaxHp);
                    w.Write(m.Seed);
                    w.Write((byte)((m.Champion ? 1 : 0) | (m.Leaving ? 2 : 0) | (m.Summoned ? 4 : 0) | (m.Lair ? 8 : 0)));
                }
            }));
        }

        _netAnimalsT += dt;
        if (_netAnimalsT >= 0.125f && someoneOut && _animalsOut)
        {
            _netAnimalsT = 0;
            net.Broadcast(Wire.Message(Op.AnimalSpots, w =>
            {
                w.Write((ushort)_animals.Count);
                foreach (var a in _animals)
                {
                    w.Write(a.Data.Id);
                    w.Write(a.Pos.X);
                    w.Write(a.Pos.Y);
                }
            }));
        }
        _netAnimalDataT += dt;
        if (_netAnimalDataT >= 2 && ReadyFarmers.Any())
        {
            _netAnimalDataT = 0;
            var json = JsonSerializer.Serialize(_s.Animals, SaveSystem.Options);
            if (json != _lastAnimalJson)
            {
                _lastAnimalJson = json;
                net.Broadcast(Wire.Message(Op.Animals, w => w.Write(json)));
            }
        }
    }

    void HostMonsterHit(System.IO.BinaryReader r)
    {
        int id = r.ReadInt32();
        int damage = r.ReadInt16();
        var from = new Vector2(r.ReadSingle(), r.ReadSingle());
        float push = r.ReadSingle();
        if (_outdoorMonsters != null) return;
        var m = _monsters.FirstOrDefault(q => q.NetId == id);
        if (m is not { Active: true }) return;
        m.Hit(Math.Clamp(damage, 0, 999), from, push);
        if (!m.Dead || _s.World.IsInterior) return;
        _quietKill = true;
        Defeated(m);
        _quietKill = false;
    }

    void HostPet(System.IO.BinaryReader r)
    {
        int id = r.ReadInt32();
        var a = _s.Animals.FirstOrDefault(x => x.Id == id);
        if (a == null || a.PettedToday) return;
        _s.Pet(a, new List<GameEvent>());
        _lastAnimalJson = null;
        _netAnimalDataT = 2;
    }

    // ───────────────────────── A friend ─────────────────────────

    void GuestLifeTick(float dt)
    {
        _animalSpotsT += dt;
        _monstersHeardT += dt;
        // No word for a while (the host went down into a castle, say): the copies wander off.
        if (_monstersHeardT > 2)
            foreach (var m in _monsters)
                if (m.NetId != 0) m.Leaving = true;
    }

    void GuestMonsters(System.IO.BinaryReader r)
    {
        // Down in a castle or crypt a friend has the lair's monsters of their own.
        if (_s.World.IsDungeon || _outdoorMonsters != null) return;
        _monstersHeardT = 0;
        int n = r.ReadUInt16();
        var seen = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            int id = r.ReadInt32();
            var kind = (MonsterKind)r.ReadByte();
            var type = (SkeletonType)r.ReadByte();
            var at = new Vector2(r.ReadSingle(), r.ReadSingle());
            int hp = r.ReadInt16(), max = r.ReadInt16(), seed = r.ReadInt32();
            byte flags = r.ReadByte();
            seen.Add(id);
            _netMonsterAt[id] = at;
            var m = _monsters.FirstOrDefault(q => q.NetId == id);
            if (m == null)
            {
                if (hp <= 0 || (flags & 2) != 0) continue;
                m = Puppet(kind, type, at, Math.Max(1, max), seed);
                m.NetId = id;
                m.Champion = (flags & 1) != 0;
                m.Summoned = (flags & 4) != 0;
                m.Lair = (flags & 8) != 0;
                _monsters.Add(m);
            }
            if (m.Dead) continue;
            m.Leaving = (flags & 2) != 0;
            // A blow of our own may not have reached the host yet: keep the lower health a moment.
            m.Hp = m.SinceHit < 0.6f ? Math.Min(m.Hp, hp) : hp;
            if (m.Hp <= 0)
            {
                _quietKill = true;
                Defeated(m);
                _quietKill = false;
            }
        }
        foreach (var m in _monsters)
            if (m.NetId != 0 && !seen.Contains(m.NetId)) m.Leaving = true;
        foreach (var id in _netMonsterAt.Keys.Where(k => !seen.Contains(k)).ToList()) _netMonsterAt.Remove(id);
    }

    /// <summary>A friend's copy of one of the host's monsters, from the same seed so it looks the same.</summary>
    static Monster Puppet(MonsterKind kind, SkeletonType type, Vector2 at, int hp, int seed) => kind switch
    {
        _ when Summons.ForBoss(kind) is { } sd => new Titan(kind, at, hp, seed, sd.Name),
        MonsterKind.Gnome => new Gnome(at, hp, seed),
        MonsterKind.Skeleton => new Skeleton(at, hp, seed, type),
        MonsterKind.Bat => new Bat(at, hp, seed),
        MonsterKind.Wolf => new Wolf(at, hp, seed),
        MonsterKind.Ghost => new Ghost(at, hp, seed),
        MonsterKind.Mage => new Mage(at, hp, seed),
        MonsterKind.Mimic => new Mimic(at, hp, seed),
        MonsterKind.Spider => new Spider(at, hp, seed),
        MonsterKind.Weaver => new Weaver(at, hp, seed),
        _ => new Slime(at, hp, seed),
    };

    void GuestAnimals(System.IO.BinaryReader r)
    {
        var list = JsonSerializer.Deserialize<List<Animal>>(r.ReadString(), SaveSystem.Options) ?? new();
        // The same animals keep the same objects, so the ones walking about stay where they are.
        var had = _s.Animals.ToDictionary(a => a.Id);
        _s.Animals.Clear();
        foreach (var a in list)
        {
            if (had.TryGetValue(a.Id, out var old))
            {
                foreach (var p in typeof(Animal).GetProperties())
                    if (p.CanWrite && p.CanRead) p.SetValue(old, p.GetValue(a));
                _s.Animals.Add(old);
            }
            else _s.Animals.Add(a);
        }
    }

    void GuestAnimalSpots(System.IO.BinaryReader r)
    {
        int n = r.ReadUInt16();
        _animalSpots.Clear();
        for (int i = 0; i < n; i++) _animalSpots[r.ReadInt32()] = new Vector2(r.ReadSingle(), r.ReadSingle());
        _animalSpotsT = 0;
    }
}
