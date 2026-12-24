using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The ten bosses of the great chambers in the scene: which one a ruin has, bringing their broods when they
/// call, the dust and sparks of their moves, what flies off them when hit, how each goes down, their glow in the
/// dark, their words as they rise and the colour of their bars; and a look at each one for screenshots.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>For screenshots and the bot: the boss every great chamber has, whatever the ruin would have.</summary>
    MonsterKind? _devVaultBoss;

    /// <summary>The boss asleep in a ruin's great chamber. Old saves keep a golem there: it's the ruin's own boss too.</summary>
    MonsterKind VaultBossOf(World w) => _devVaultBoss ?? Monsters.VaultBoss(w.BuildingId);

    /// <summary>A boss, made for the ruin the farmer is in.</summary>
    Monster MakeBoss(MonsterKind kind, Vector2 at, int hp)
    {
        int id = _s.World.BuildingId;
        return kind switch
        {
            MonsterKind.Golem => new Golem(at, hp, _rng.Next(), Monsters.GolemName(id)),
            MonsterKind.IronGolem => new Golem(at, hp, _rng.Next(), Monsters.BossName(kind, id), iron: true),
            MonsterKind.King => new King(at, hp, _rng.Next(), "King " + Monsters.KingName(id)),
            _ when Summons.ForBoss(kind) is { } sd => new Titan(kind, at, hp, _rng.Next(), sd.Name) { Summoned = true },
            _ => new Titan(kind, at, hp, _rng.Next(), Monsters.BossName(kind, id)),
        };
    }

    /// <summary>After a boss has thought: what it let fly all at once, the brood it called, and the dust and glow of its moves.</summary>
    void BossTurn(Monster m)
    {
        foreach (var l in m.Volley) Launch(m, l);
        // A friend's copy of a boss leaves its brood to the host's game, which sends them over.
        if (m.Call is { } call && !(IsGuest && m.NetId != 0)) CallBrood(m, call.Kind, call.Count);
        if (m is Golem { Iron: true, Furious: true } && _rng.NextDouble() < 0.6)
            Parts.Burst(m.Pos - new Vector2(_rng.Next(-14, 15), 10 + _rng.Next(30)), new Color(255, 140, 50), 1, 30, 50, 1);
        BossShows(m);
        if (m is not Titan t) return;
        if (t.Roared)
        {
            _shake = Math.Max(_shake, 0.45f);
            Parts.Smoke(t.Pos - new Vector2(0, 10), 1);
            Parts.Burst(t.Center, t.Glow, 10, 60, 30, 1);
            _hud.Notice($"{t.Title} rages, and comes on faster!", 2.5f);
        }
        if (t.Crashed)
        {
            _shake = Math.Max(_shake, 0.55f);
            Parts.Burst(t.Pos + t.DashDir * 14 - new Vector2(0, 12), Hex(0x8A8478), 16, 80, 60, 2);
            Parts.Smoke(t.Pos + t.DashDir * 10, 1.5f);
            _hud.Notice($"{t.Title} crashes into the wall, dazed!", 2f);
        }
        if (t.Dashing && _rng.NextDouble() < 0.7) Parts.Dust(t.Pos, Hex(0x9A8C78), -MathF.Sign(t.DashDir.X));
        if (t.Glowing && _rng.NextDouble() < 0.35)
            Parts.Burst(t.Pos - new Vector2(_rng.Next(-14, 15), 6 + _rng.Next((int)t.Height)), t.WarnGlow, 1, 25, 40, 1);
        if (t.Casting && _rng.NextDouble() < 0.5)
            Parts.Sparkle(t.Pos - new Vector2(_rng.Next(-16, 17), 8 + _rng.Next((int)t.Height)), t.Glow, 1);
    }

    /// <summary>How many of a boss's brood are about near it.</summary>
    int BroodOf(Monster boss, MonsterKind kind) =>
        _monsters.Count(o => o != boss && o.Kind == kind && !o.Dead && !o.Leaving && Vector2.DistanceSquared(o.Pos, boss.Pos) < 300 * 300);

    /// <summary>Broods called this update, brought once every monster has had its turn.</summary>
    readonly List<(Monster Boss, MonsterKind Kind, int Count)> _broods = new();

    void BringBroods()
    {
        foreach (var (boss, kind, count) in _broods) CallBroodNow(boss, kind, count);
        _broods.Clear();
    }

    void CallBrood(Monster boss, MonsterKind kind, int count) => _broods.Add((boss, kind, count));

    /// <summary>A boss calls its brood: they come up out of the floor round it in a puff, already after the farmer.</summary>
    void CallBroodNow(Monster boss, MonsterKind kind, int count)
    {
        var w = _s.World;
        int room = Math.Max(0, ((boss as Titan)?.BroodCap ?? 4) - BroodOf(boss, kind));
        count = Math.Min(count, room);
        for (int i = 0, tries = 0; i < count && tries < 40; tries++)
        {
            float a = (float)_rng.NextDouble() * MathHelper.TwoPi;
            var at = boss.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.7f) * (22 + _rng.Next(26));
            int tx = (int)MathF.Floor(at.X / 16), ty = (int)MathF.Floor(at.Y / 16);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff) continue;
            var m = MakeMonster(kind, at, forceChampion: false);
            m.Noticed = true;
            m.Summoned = boss.Summoned;   // a called boss's brood stays out in daylight as long as it does
            _monsters.Add(m);
            Parts.Smoke(at, 1);
            Parts.Burst(at - new Vector2(0, 6), kind switch
            {
                MonsterKind.Slime => Hex(0x7FD36A), MonsterKind.Skeleton => Hex(0xE8E0C8), MonsterKind.Ghost => Hex(0xBCD4FF),
                MonsterKind.Bat => Hex(0x5A3A8A), MonsterKind.Wolf => Hex(0x8C8C94), _ => Hex(0x3C5A2A),
            }, 6, 40, 30, 1);
            i++;
        }
    }

    /// <summary>What flies off a boss when it's hit. Returns false for the ones the ordinary code handles.</summary>
    bool BossChips(Monster m, Vector2 mid)
    {
        switch (m.Kind)
        {
            case MonsterKind.IronGolem:
                // Sparks off the plate, and a spit of molten iron.
                Parts.Burst(mid, Hex(0xB4BCC8), 6, 60, 40, 1);
                Parts.Burst(mid, Hex(0xFFD27A), 6, 80, 40, 1);
                Parts.Burst(mid, Hex(0xFF8A2E), 3, 50, 60, 1);
                return true;
            case MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother:
                Parts.Burst(mid, m.Kind == MonsterKind.FrostWidow ? Hex(0xBFF2FF) : m.Kind == MonsterKind.VenomMother ? Hex(0x9AE04A) : Hex(0x3C5A2A), 7, 50, 40, 1);
                Parts.Burst(mid, Hex(0xE6E6F0), 3, 35, 30, 1);
                return true;
            case MonsterKind.BoneColossus:
                Parts.Burst(mid, Hex(0xE8E0C8), 8, 55, 50, 2);
                Parts.Burst(mid, Hex(0x7AF0FF), 3, 40, 20, 1);
                return true;
            case MonsterKind.SlimeSovereign:
                Parts.Burst(mid, Hex(0x7FD36A), 10, 55, 40, 2);
                return true;
            case MonsterKind.WraithLord:
                Parts.Burst(mid, Hex(0x5E5680), 6, 45, -10, 1);
                Parts.Burst(mid, Hex(0xBCD4FF), 4, 40, -20, 1);
                return true;
            case MonsterKind.DireAlpha:
                Parts.Burst(mid, Hex(0x8C8C94), 8, 50, 40, 1);
                Parts.Burst(mid, Hex(0xC8C4BC), 4, 40, 40, 1);
                return true;
            case MonsterKind.Archmage:
                Parts.Burst(mid, Hex(0x3A2A7C), 5, 45, 40, 1);
                Parts.Sparkle(mid, Hex(0xFF8AF0), 3);
                return true;
            case var called when CalledLooks.TryGetValue(called, out var look):
                Parts.Burst(mid, look.Main, 7, 50, 40, 1);
                Parts.Burst(mid, look.Bright, 4, 40, 30, 1);
                return true;
        }
        return false;
    }

    /// <summary>The sound of a blow landing on a boss.</summary>
    static string? BossHitSound(Monster m) => m.Kind switch
    {
        MonsterKind.IronGolem => "clang",
        MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother => "spiderhurt",
        MonsterKind.BoneColossus => "bonk",
        MonsterKind.SlimeSovereign => "slime",
        MonsterKind.WraithLord => "ghosthurt",
        MonsterKind.DireAlpha => "wolfhurt",
        MonsterKind.Archmage => "magehurt",
        _ => CalledLooks.TryGetValue(m.Kind, out var look) ? look.Hit : null,
    };

    /// <summary>What flies off one of the great ones: its own colour, and the bright one in it.</summary>
    static (Color Main, Color Bright) ColoursOf(MonsterKind kind)
    {
        Color main = kind switch
        {
            MonsterKind.IronGolem => Hex(0x7C8694),
            MonsterKind.BroodQueen => Hex(0x332A46),
            MonsterKind.FrostWidow => Hex(0xB8CCE2),
            MonsterKind.VenomMother => Hex(0x5A8A30),
            MonsterKind.BoneColossus => Hex(0xD6CAAA),
            MonsterKind.SlimeSovereign => Hex(0x5CB84A),
            MonsterKind.WraithLord => Hex(0x3A3352),
            MonsterKind.DireAlpha => Hex(0x62626E),
            _ => CalledLooks.TryGetValue(kind, out var look) ? look.Main : Hex(0x3A2A7C),
        };
        Color bright = kind switch
        {
            MonsterKind.IronGolem => Hex(0xFF9A2E),
            MonsterKind.BroodQueen => Hex(0xE0383E),
            MonsterKind.FrostWidow => Hex(0xBFF2FF),
            MonsterKind.VenomMother => Hex(0xB8F05A),
            MonsterKind.BoneColossus => Hex(0x7AF0FF),
            MonsterKind.SlimeSovereign => Hex(0xF2C94C),
            MonsterKind.WraithLord => Hex(0xB4F0FF),
            MonsterKind.DireAlpha => Hex(0xFFD040),
            _ => CalledLooks.TryGetValue(kind, out var glow) ? glow.Bright : Hex(0xFF5AE0),
        };
        return (main, bright);
    }

    /// <summary>A boss of a great chamber goes down: it stays beaten, and leaves its hoard.</summary>
    void BossDefeated(Monster m)
    {
        var mid = m.Center;
        var (main, bright) = ColoursOf(m.Kind);
        string groan = m.Kind switch
        {
            MonsterKind.IronGolem => "golemdie",
            MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother => "spiderdie",
            MonsterKind.BoneColossus => "bones",
            MonsterKind.SlimeSovereign => "slimedie",
            MonsterKind.WraithLord => "ghostdie",
            MonsterKind.DireAlpha => "wolfdie",
            _ => "magedie",
        };
        if (_s.World.IsDungeon) _s.BossesBeaten.Add(_s.World.BuildingId);
        var title = (m as IBoss)?.Title ?? Monsters.Name(m.Kind);
        BossFalls(m, m.Kind switch
        {
            MonsterKind.IronGolem => $"{title} falls apart in a clatter of plate, its fire going out.",
            MonsterKind.BroodQueen => $"{title} curls up and is still. Her brood scatters.",
            MonsterKind.FrostWidow => $"{title} shatters like a winter pond.",
            MonsterKind.VenomMother => $"{title} goes down, hissing, in a pool of her own venom.",
            MonsterKind.BoneColossus => $"{title} collapses into a great heap of bones.",
            MonsterKind.SlimeSovereign => $"{title} melts away, and its crown rolls across the floor.",
            MonsterKind.WraithLord => $"{title} thins away to nothing, leaving only its crown.",
            MonsterKind.DireAlpha => $"{title} falls with a last long howl.",
            _ => $"{title} crumples, and only the robe and the staff are left.",
        }, null, main, bright, groan, () => FlyApart(m, mid, main, bright));
        // Its brood loses heart and fades back into the dark.
        foreach (var o in _monsters)
            if (o != m && !o.Dead && !Monsters.IsBoss(o.Kind) && Vector2.DistanceSquared(o.Pos, m.Pos) < 300 * 300 && o.Noticed && m is Titan)
                o.Leaving = true;
    }

    void FlyApart(Monster m, Vector2 mid, Color main, Color bright)
    {
        Parts.Burst(mid, main, 22, 90, 60, 2);
        Parts.Burst(mid - new Vector2(0, 6), bright, 14, 80, 30, 1);
        Parts.Sparkle(mid - new Vector2(0, 8), bright, 8);
        Parts.Smoke(m.Pos - new Vector2(0, 8), 2);
    }

    /// <summary>A boss's glow in the dark: an iron golem's furnace, a wraith's cold light, an archmage's crystal.</summary>
    void AddBossLights(Lights lights, Monster m, Vector2 cam, float t)
    {
        // Whatever it is, once it's up it stands in a light of its own, so that nobody has to fight a shape in the dark.
        if (m is IBoss && !m.Dead && AwakeBosses().Contains(m))
            lights.Add(m.Center - cam, 74, Color.Lerp(BossBarColor(m), new Color(255, 240, 222), 0.6f) * (0.95f * m.Shown));
        if (m is Golem { Iron: true } iron && !iron.Dead)
        {
            float pulse = iron.Furious ? 0.6f + 0.4f * MathF.Sin(t * 16) : 1;
            lights.Add(iron.Center - cam, (iron.Furious ? 64 : 46) * pulse, new Color(255, 140, 60), (iron.Furious ? 0.38f : 0.2f) * m.Shown);
        }
        if (m is not Titan ti || ti.Dead || !ti.Awake) return;
        if (ti.Glowing)
        {
            float pulse = 0.6f + 0.4f * MathF.Sin(t * 16);
            lights.Add(ti.Center - cam, 56 * pulse, ti.WarnGlow, 0.4f * pulse);
        }
        switch (ti.Kind)
        {
            case MonsterKind.WraithLord:
                lights.Add(ti.Center - cam, 48, new Color(160, 200, 255), 0.2f * m.Shown);
                break;
            case MonsterKind.Archmage:
                var staff = ti.Pos + new Vector2(ti.Eyes.X < ti.Pos.X ? -13 : 13, -44);
                lights.Add(staff - cam, ti.Casting ? 60 : 36, new Color(255, 110, 230), (ti.Casting ? 0.7f : 0.4f) * m.Shown);
                break;
            case MonsterKind.BoneColossus:
                lights.Add(ti.Pos - new Vector2(0, 30) - cam, 30, new Color(122, 240, 255), 0.3f * m.Shown);
                break;
            case MonsterKind.FrostWidow:
                lights.Add(ti.Center - cam, 44, new Color(170, 230, 255), 0.18f * m.Shown);
                break;
            case var called when CalledLooks.TryGetValue(called, out var look) && look.Light is { } glow:
                lights.Add(ti.Center - cam, look.LightSize, glow, 0.14f * m.Shown);
                break;
        }
    }

    /// <summary>What each boss says as it rises.</summary>
    static string TitanLine(MonsterKind kind) => kind switch
    {
        MonsterKind.IronGolem => "FURNACE... LIT. INTRUDER... MELTED DOWN.",
        MonsterKind.BroodQueen => "Sssso sweet, a visitor. My little ones are hungry...",
        MonsterKind.FrostWidow => "Your blood runs warm. Let me cool it, forever.",
        MonsterKind.VenomMother => "One bite, little farmer. Only one. Then sleep.",
        MonsterKind.BoneColossus => "MORE BONES... FOR THE PILE.",
        MonsterKind.SlimeSovereign => "Bow before the Sovereign! Bow, or be SQUISHED!",
        MonsterKind.WraithLord => "The living walk into my halls... and never walk out.",
        MonsterKind.DireAlpha => "*a howl that shakes dust from the ceiling*",
        MonsterKind.Archmage => "A farmer? Come to steal from me? How very amusing.",
        _ => CalledLooks.TryGetValue(kind, out var look) ? look.Line : "",
    };

    /// <summary>The roar the VS card ends on.</summary>
    static string BossRoar(Monster m) => m.Kind switch
    {
        MonsterKind.King => "kingwake",
        MonsterKind.IronGolem => "forgeroar",
        MonsterKind.Golem => "golemroar",
        MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother => "screech",
        MonsterKind.WraithLord => "wail",
        MonsterKind.DireAlpha => "howl",
        MonsterKind.Archmage => "magelaugh",
        _ => m is Titan t && Summons.IsSummoned(t.Kind) ? t.RoarSound : "titanroar",
    };

    /// <summary>The colour of a boss's health bar, before it rages.</summary>
    static Color BossBarColor(Monster m) => m.Kind switch
    {
        MonsterKind.King => Hex(0xC23040),
        MonsterKind.IronGolem => Hex(0xD8702E),
        MonsterKind.BroodQueen => Hex(0xB02A3A),
        MonsterKind.FrostWidow => Hex(0x5AB4F0),
        MonsterKind.VenomMother => Hex(0x9AD04A),
        MonsterKind.BoneColossus => Hex(0xD8CCA8),
        MonsterKind.SlimeSovereign => Hex(0x5CC84A),
        MonsterKind.WraithLord => Hex(0x8A7AD8),
        MonsterKind.DireAlpha => Hex(0xA8A8B4),
        MonsterKind.Archmage => Hex(0xD85AD0),
        _ => CalledLooks.TryGetValue(m.Kind, out var look) ? look.Bar : Hex(0x7CC24A),
    };

    /// <summary>
    /// For a look at one of the ten bosses: "boss:archmage" has it up and in the middle of one of its moves in a
    /// crypt's great chamber, its bar showing; "bosssleep:archmage" asleep there; "bossvs:archmage" at its VS card.
    /// </summary>
    void DevBoss(string menu)
    {
        var parts = menu.Split(':');
        if (parts.Length < 2 || !Enum.TryParse<MonsterKind>(parts[1], true, out var kind) || !Monsters.IsVaultBoss(kind)) return;
        _devVaultBoss = kind;
        _s.BossesBeaten.Clear();
        DevDungeon(BuildingKind.Crypt, "vault");
        var boss = _monsters.FirstOrDefault(m => m.Kind == kind);
        if (boss == null) return;
        _monsters.RemoveAll(m => m != boss && Vector2.Distance(m.Pos, boss.Pos) < 260);
        if (parts[0] == "bosssleep")
        {
            _player.PlaceAt((int)(boss.Pos.X / 16) - 1, (int)(boss.Pos.Y / 16) + 4, 1);
            SnapCamera();
            return;
        }
        _player.PlaceAt((int)(boss.Pos.X / 16) + 4, (int)(boss.Pos.Y / 16) + 1, 2);
        SnapCamera();
        if (boss is Golem g) g.WakeNow();
        if (boss is Titan t) t.WakeNow();
        if (parts[0] == "bossvs")
        {
            DevVsCard(boss);
            return;
        }
        _introduced.Add(boss);
        boss.Hp = boss.MaxHp * 3 / 5;
        ShowBossBar(boss, 0.72f);
        if (boss is Golem iron && kind == MonsterKind.IronGolem) iron.FuryNow();
        if (boss is Titan ti)
        {
            var move = parts.Length > 2 && Enum.TryParse<TitanMove>(parts[2], true, out var mv) ? mv
                : ti.Has(TitanMove.Volley) ? TitanMove.Volley : ti.Has(TitanMove.Pounce) ? TitanMove.Pounce : TitanMove.Slam;
            ti.DevMove(move);
        }
    }
}
