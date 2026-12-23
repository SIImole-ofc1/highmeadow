using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The fifteen bosses called up out in the valley. A summoning item lifted up out in the open starts a rite: the
/// ground glows and trembles a few steps ahead, then the boss climbs up out of it and rages. Only one of each item
/// is in the world at a time: the host's game keeps the record of who holds which and which bosses are up, frees an
/// item once its boss is beaten (or gone), and tells every friend, each told which of the items are theirs.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>How a called boss looks in the scene: its bar, what flies off it, its sound when hit, how it falls, what it says as it rises, its glow.</summary>
    sealed record CalledLook(Color Bar, Color Main, Color Bright, string Hit, string Fall, string Line, Color? Light = null, float LightSize = 0);

    static readonly Dictionary<MonsterKind, CalledLook> CalledLooks = new()
    {
        [MonsterKind.PumpkinKing] = new(Hex(0xF08A2A), Hex(0xE07A1E), Hex(0xFFD040), "chop",
            "{0} splits open with a last cackle, and its candle gutters out.",
            "Hee hee hee! Who lit my lantern? Now YOU'LL be the one to burn!", new Color(255, 170, 60), 44),
        [MonsterKind.ScarecrowBaron] = new(Hex(0xA23A2E), Hex(0x7A2E26), Hex(0xE8C25A), "bushrustle",
            "{0} comes apart in a heap of straw and rags, and its crows fly off.",
            "Caw... caw... The crows said you'd come. Stay a while. Stay FOREVER."),
        [MonsterKind.ElderTreant] = new(Hex(0x5CA83A), Hex(0x6A4E34), Hex(0x92C258), "chop",
            "{0} falls with a groan like a whole forest coming down.",
            "Little axe-swinger... how many of my kin have you felled? Now I fell YOU."),
        [MonsterKind.HiveEmpress] = new(Hex(0xF2C230), Hex(0x2A2020), Hex(0xFFD84A), "hit",
            "{0} drops out of the air, and her buzzing stops.",
            "Bzzzz... You smell of MY honey, thief. My stingers will have it back."),
        [MonsterKind.MoleTyrant] = new(Hex(0x9A8A9A), Hex(0x5A4E5E), Hex(0xF4A6B8), "hit",
            "{0} rolls over in a cloud of dust, and digs no more.",
            "*sniff sniff* Who's been digging in MY earth? I'll bury you so deep..."),
        [MonsterKind.BogMonarch] = new(Hex(0x8AB23C), Hex(0x708A34), Hex(0xF6BCD8), "slime",
            "{0} rolls belly up with a last croak, and its lily floats free.",
            "RRRIBBIT! A fly! A big juicy fly, come right to the King of the Bog!"),
        [MonsterKind.StormRoc] = new(Hex(0x6A8AD8), Hex(0x46628E), Hex(0xFFF09A), "hit",
            "{0} crashes down out of the sky, and the thunder rolls away.",
            "SKREEEEE! The storm answers to ME, groundling. Feel it strike!", new Color(255, 240, 150), 40),
        [MonsterKind.MagmaSalamander] = new(Hex(0xE8602A), Hex(0x3A2A24), Hex(0xFF9A2E), "hit",
            "{0} cools to black stone, its fire hissing out.",
            "Hssss... Cold little thing. Come closer. Let me WARM you.", new Color(255, 130, 50), 46),
        [MonsterKind.Yeti] = new(Hex(0xB8D4F0), Hex(0xD4DEEE), Hex(0x80F0FF), "hit",
            "{0} topples into the snow with a long, rumbling groan.",
            "HRRRAAAAGH! The mountain is cold... and so will YOU be!"),
        [MonsterKind.MushroomMatriarch] = new(Hex(0xA070D8), Hex(0x8A54B8), Hex(0xC8FF8A), "slime",
            "{0} wilts, and her great cap tumbles off.",
            "Mmm... a visitor in my garden. Lie down, dearie. My spores will tuck you in.", new Color(200, 255, 140), 36),
        [MonsterKind.ClockworkKnight] = new(Hex(0xD8B050), Hex(0xB08A3A), Hex(0x80F0FF), "clang",
            "{0} winds down with a long whirr, and falls in a clatter of brass.",
            "*tick* *tick* *tick* CHALLENGER. DETECTED. EN GARDE!", new Color(120, 240, 255), 30),
        [MonsterKind.MoonMoth] = new(Hex(0xD8D0FF), Hex(0xC8C0F0), Hex(0xFFF8C8), "hit",
            "{0} flutters down like a falling leaf, and her light goes out.",
            "You lit my lantern, little moth... and every moth must fly into the light.", new Color(220, 215, 255), 50),
        [MonsterKind.CrystalBasilisk] = new(Hex(0xB86AF0), Hex(0x5A6478), Hex(0xE8A8FF), "clang",
            "{0} cracks apart in a shower of glittering shards.",
            "Look at me, farmer. Look into my eyes... and turn to GLASS.", new Color(220, 160, 255), 34),
        [MonsterKind.ShadowStag] = new(Hex(0x5AE0B0), Hex(0x2E2A44), Hex(0x7AFFC8), "ghosthurt",
            "{0} fades into the dusk, its antlers last of all.",
            "The dusk is mine, and all who wander in it. Run, little thing. RUN.", new Color(120, 255, 200), 36),
        [MonsterKind.AmberScorpion] = new(Hex(0xE8A83A), Hex(0xC88A2A), Hex(0xFFD87A), "spiderhurt",
            "{0} curls up, and its sting droops at last.",
            "Click... click... Ages I slept in amber. I woke up HUNGRY."),
    };

    /// <summary>A summoning under way: where the boss will come up, and how long until it does. A friend's is only for show: the host's game calls it.</summary>
    sealed class Rite
    {
        /// <summary>What comes up, and the item that called it (or nothing: it slept there, and somebody woke it).</summary>
        public required MonsterKind Kind;
        public SummonDef? Def;
        public Vector2 At;
        public float T;
        public string? By;
        public bool Show;
    }

    readonly List<Rite> _rites = new();
    const float RiteTime = 1.8f;
    /// <summary>A friend's own mark on the records the host sends: "this one is yours".</summary>
    const string GuestMe = "me";
    float _summonLocksT, _summonsSendT;
    bool _summonLocksChecked;

    /// <summary>The list the valley's monsters are in: put aside while the farmer is down in a castle or crypt.</summary>
    List<Monster> ValleyMonsters => _outdoorMonsters ?? _monsters;

    /// <summary>A called boss of this kind is up in the valley (or on its way up).</summary>
    bool CalledUp(MonsterKind kind) =>
        ValleyMonsters.Any(m => m.Kind == kind && !m.Dead && !m.Gone) || _rites.Any(r => r.Kind == kind);

    /// <summary>Lifting a summoning item up: out in the open valley only, and one of each boss at a time.</summary>
    bool UseSummon(ItemDef item, bool pressed)
    {
        if (Summons.Of(item.Id) is not { } sd) return false;
        if (!pressed) return true;
        _useCooldown = 0.4f;
        if (_s.World.IsInterior)
        {
            _hud.Info($"The {sd.ItemName} only works out in the open valley.");
            Sfx("fail", 0.5f);
            return true;
        }
        if (CalledUp(sd.Boss) || _s.SummonLocks.TryGetValue(item.Id, out var rec) && rec.Up)
        {
            _hud.Info($"{sd.Name} is already out in the valley!");
            Sfx("fail", 0.5f);
            return true;
        }
        if (_player.InAir) return true;
        if (SummonSpot(_player.Pos) is not { } at)
        {
            _hud.Info("There's no room here for what would come up. Find open ground.");
            Sfx("fail", 0.5f);
            return true;
        }
        _s.Inventory.RemoveFromSlot(_s.Inventory.Selected, 1);
        _player.HoldUp(item.Id, 1.6f);
        if (IsGuest)
        {
            // The host's game calls it up, for everyone; here it's only the show.
            _net!.Send(Wire.Message(Op.Summon, w =>
            {
                w.Write(sd.Item);
                w.Write(at.X);
                w.Write(at.Y);
            }));
            _rites.Add(new Rite { Kind = sd.Boss, Def = sd, At = at, Show = true });
            SfxAt("summon", at, 0.9f, 0.02f);
        }
        else BeginRite(sd, at, null);
        _hud.Notice($"You lift the {sd.ItemName} up high...", 2f);
        return true;
    }

    /// <summary>Open ground a few steps in front of the farmer for it to come up on: straight ahead first, then swinging round.</summary>
    Vector2? SummonSpot(Vector2 from)
    {
        var w = _s.Outdoors;
        var ahead = Player.DirOffset(_player.Dir).ToVector2();
        if (ahead == Vector2.Zero) ahead = new Vector2(1, 0);
        bool Open(int tx, int ty)
        {
            if (ty <= w.Horizon + 1) return false;
            for (int dy = -1; dy <= 0; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = tx + dx, y = ty + dy;
                    if (!w.InBounds(x, y) || w.IsSolid(x, y) || w.GroundAt(x, y) is Ground.Water or Ground.Cliff) return false;
                }
            return true;
        }
        foreach (float dist in new[] { 64f, 80f, 48f, 96f })
            for (int k = 0; k < 9; k++)
            {
                float turn = (k + 1) / 2 * 0.42f * (k % 2 == 0 ? 1 : -1);
                var p = from + Rotate(ahead, turn) * dist;
                int tx = (int)MathF.Floor(p.X / World.Tile), ty = (int)MathF.Floor(p.Y / World.Tile);
                if (Open(tx, ty)) return new Vector2(tx * World.Tile + 8, ty * World.Tile + 10);
            }
        return null;
    }

    /// <summary>The rite begins (in the host's game, or one's own): the item's boss is up, as far as the records go.</summary>
    void BeginRite(SummonDef sd, Vector2 at, string? by)
    {
        Summons.Raised(_s, sd.Item);
        SummonsChanged();
        if (_s.World.IsInterior)
        {
            // The host is indoors (a friend called it): no show here, it simply comes.
            RaiseCalled(sd, at, by);
            return;
        }
        _rites.Add(new Rite { Kind = sd.Boss, Def = sd, At = at, By = by });
        SfxAt("summon", at, 0.9f, 0.02f);
        _shake = Math.Max(_shake, 0.15f);
    }

    /// <summary>The ground glowing and trembling where it will come, then up it comes.</summary>
    void UpdateRites(float dt)
    {
        for (int i = _rites.Count - 1; i >= 0; i--)
        {
            var r = _rites[i];
            r.T += dt;
            var look = ColoursOf(r.Kind);
            bool here = !_s.World.IsInterior;
            if (here)
            {
                float k = Math.Min(1, r.T / RiteTime);
                if (_rng.NextDouble() < 0.4 + 0.5 * k)
                {
                    float a = (float)_rng.NextDouble() * MathHelper.TwoPi, d = 4 + (float)_rng.NextDouble() * 18;
                    Parts.Sparkle(r.At + new Vector2(MathF.Cos(a) * d, MathF.Sin(a) * d * 0.5f - 2), look.Bright, 1);
                }
                if (_rng.NextDouble() < 0.25 + 0.4 * k) Parts.Burst(r.At + new Vector2(_rng.Next(-16, 17), _rng.Next(-5, 6)), look.Main, 1, 25, 40, 1);
                if (_rng.NextDouble() < 0.15 * k) Parts.Dust(r.At + new Vector2(_rng.Next(-14, 15), 2), Hex(0x9A8C78), _rng.Next(2) == 0 ? -1 : 1);
                if (r.T > RiteTime * 0.4f) _shake = Math.Max(_shake, 0.06f + 0.12f * k);
            }
            if (r.T < RiteTime && here) continue;
            _rites.RemoveAt(i);
            if (!r.Show && r.Def == null) RaiseLair(r.Kind, r.At);
            else if (!r.Show) RaiseCalled(r.Def!, r.At, r.By);
            else if (here)
            {
                // A friend's own show ends as the host's boss comes up.
                Parts.Burst(r.At - new Vector2(0, 4), look.Main, 14, 70, 60, 2);
                Parts.Smoke(r.At, 1.5f);
                _shake = Math.Max(_shake, 0.4f);
            }
        }
    }

    /// <summary>
    /// Up it comes, out of the ground in a burst of earth: tougher with friends about to share the fight. It stays
    /// out in daylight until it's beaten. In a game alone its entrance follows; with friends there's only a roar.
    /// </summary>
    Monster RaiseCalled(SummonDef sd, Vector2 at, string? by)
    {
        var t = RaiseTitan(sd.Boss, sd.Name, at);
        if (_net != null)
            Announce(by == null ? $"{MyName} lifts the {sd.ItemName}, and {sd.Name}, {sd.Epithet}, rises!"
                : $"{by} lifts the {sd.ItemName}, and {sd.Name}, {sd.Epithet}, rises!", crown: false, banner: true);
        return t;
    }

    /// <summary>One of the great ones comes up out in the valley, called or woken.</summary>
    Titan RaiseTitan(MonsterKind kind, string name, Vector2 at)
    {
        var rules = _s.Rules;
        float party = 1 + 0.6f * (IsHosting ? ReadyFarmers.Count(f => f.State.Location == 0) : 0);
        int hp = Math.Max(1, (int)MathF.Round((Monsters.MaxHp(kind, _s.Clock.Year) + _rng.Next(2)) * rules.MonsterToughness
            * Monsters.HealthGrowth(kind, MonsterLevel) * party));
        var t = new Titan(kind, at, hp, _rng.Next(), name)
        {
            Summoned = true,
            Pace = rules.MonsterPace * Monsters.PaceGrowth(MonsterLevel),
        };
        t.ShowNow();
        t.Emerge();
        ValleyMonsters.Add(t);
        if (!_s.World.IsInterior)
        {
            var look = ColoursOf(kind);
            Parts.Burst(at - new Vector2(0, 4), Hex(0x8A7A5E), 18, 80, 60, 2);
            Parts.Burst(at - new Vector2(0, 10), look.Main, 14, 80, 50, 2);
            Parts.Burst(at - new Vector2(0, 14), look.Bright, 12, 70, 30, 1);
            Parts.Smoke(at, 2);
            _shake = Math.Max(_shake, 0.5f);
            SfxAt("slam", at, 0.7f, 0.05f);
        }
        return t;
    }

    /// <summary>A called boss is beaten: it goes down in its own way, its brood scatters, and its item can be made again.</summary>
    void CalledDefeated(Monster m)
    {
        var sd = Summons.ForBoss(m.Kind)!;
        var look = CalledLooks[m.Kind];
        var mid = m.Center;
        var title = (m as IBoss)?.Title ?? sd.Name;
        BossFalls(m, string.Format(look.Fall, title), m.Lair ? null : $"The {sd.ItemName} can be made again.", look.Main, look.Bright, null, () => FlyApart(m, mid, look.Main, look.Bright));
        // Its brood loses heart: the ones near it, and the ones it called that would stay out in daylight.
        var brood = (m as Titan)?.BroodKind;
        foreach (var o in ValleyMonsters)
            if (o != m && !o.Dead && !Monsters.IsBoss(o.Kind)
                && (o.Noticed && Vector2.DistanceSquared(o.Pos, m.Pos) < 300 * 300 || o.Summoned && o.Kind == brood))
                o.Leaving = true;
        if (!IsGuest && !m.Lair && Summons.Free(_s, sd.Item)) SummonsChanged();
    }

    /// <summary>
    /// Every update: who this farmer is on the records; then, in the host's game (or a game alone), once a second,
    /// a record whose boss is gone is freed (beaten in a friend's game, or left behind when the game was closed), and
    /// every few seconds the friends hear the records again in case they missed some.
    /// </summary>
    void KeepSummonLocks(float dt)
    {
        _s.FarmerId = IsGuest ? GuestMe : "";
        _s.FarmerName = MyName;
        if (!Frozen) UpdateRites(dt);
        if (IsGuest) return;
        if (!_summonLocksChecked)
        {
            _summonLocksChecked = true;
            CheckHeldSummons();
        }
        _summonLocksT -= dt;
        if (_summonLocksT > 0) return;
        _summonLocksT = 1;
        bool changed = false;
        foreach (var r in _s.SummonLocks.Values.ToList())
        {
            if (Summons.Of(r.Item) is not { } sd)
            {
                _s.SummonLocks.Remove(r.Item);
                changed = true;
                continue;
            }
            if (!r.Up || CalledUp(sd.Boss)) continue;
            Summons.Free(_s, r.Item);
            changed = true;
        }
        if (changed) SummonsChanged();
        else if (IsHosting && (_summonsSendT -= 1) <= 0)
        {
            _summonsSendT = 5;
            SendSummons();
        }
    }

    /// <summary>
    /// On loading the world: the bosses that were up are gone with the game, and an item that can't be found any more
    /// (in the farmer's bag, or in a friend's kept farmer) is freed so it can be made again.
    /// </summary>
    void CheckHeldSummons()
    {
        bool changed = false;
        foreach (var r in _s.SummonLocks.Values.ToList())
        {
            bool still = r.Up ? Summons.Of(r.Item) is { } sd && CalledUp(sd.Boss)
                : r.Who.Length == 0 ? _s.Inventory.Count(r.Item) > 0
                : FriendKeeps(r.Who, r.Item);
            if (still) continue;
            Summons.Free(_s, r.Item);
            changed = true;
        }
        if (changed) SummonsChanged();
    }

    /// <summary>Whether a friend's farmer, as this world keeps it, has the item in their bag. Unsure means yes.</summary>
    bool FriendKeeps(string who, string item)
    {
        if (!CanSave) return true;
        try
        {
            return Farmhands.Load(_worldId!, who) is not { } kept || kept.Farmer.Slots.Any(st => st?.Id == item);
        }
        catch (Exception)
        {
            return true;
        }
    }

    /// <summary>A summoning item was made here: a friend tells the host (who may say someone was first); the host tells everyone.</summary>
    void SummonMade(string item)
    {
        if (IsGuest) _net!.Send(Wire.Message(Op.SummonClaim, w => w.Write(item)));
        else SummonsChanged();
    }

    void SummonsChanged()
    {
        if (!IsHosting) return;
        _summonsSendT = 5;
        SendSummons();
    }

    /// <summary>The host tells each friend the records, each marked if it's theirs.</summary>
    void SendSummons()
    {
        foreach (var f in ReadyFarmers)
            _net!.SendTo(f.Id, Wire.Message(Op.Summons, w =>
            {
                w.Write((byte)_s.SummonLocks.Count);
                foreach (var r in _s.SummonLocks.Values)
                {
                    w.Write(r.Item);
                    w.Write(r.WhoName);
                    w.Write(r.Up);
                    w.Write(r.Who == f.ClientId);
                }
            }));
    }

    void GuestSummons(System.IO.BinaryReader r)
    {
        int n = r.ReadByte();
        _s.SummonLocks.Clear();
        for (int i = 0; i < n; i++)
        {
            string item = r.ReadString(), name = r.ReadString();
            bool up = r.ReadBoolean(), mine = r.ReadBoolean();
            _s.SummonLocks[item] = new SummonRecord { Item = item, Who = mine ? GuestMe : "host", WhoName = name, Up = up };
        }
    }

    /// <summary>A friend made a summoning item: theirs, unless somebody has one already.</summary>
    void HostSummonClaim(byte from, System.IO.BinaryReader r)
    {
        string item = r.ReadString();
        if (!_farmers.TryGetValue(from, out var f) || !Summons.IsSummon(item)) return;
        if (Summons.Locked(_s, item, f.ClientId) is { } why)
        {
            _net!.SendTo(from, Wire.Message(Op.SummonDenied, w =>
            {
                w.Write(item);
                w.Write(why);
            }));
            return;
        }
        Summons.Claim(_s, item, f.ClientId, f.Name);
        SummonsChanged();
    }

    /// <summary>Somebody was first: the item made here comes apart again, and what it was made from comes back.</summary>
    void GuestSummonDenied(System.IO.BinaryReader r)
    {
        string item = r.ReadString(), why = r.ReadString();
        if (!_s.Inventory.Remove(item, 1)) return;
        if (RecipeDb.All.FirstOrDefault(x => x.Output == item) is { } recipe)
            foreach (var need in recipe.Needs.Where(n => !n.IsTag))
            {
                int left = _s.Inventory.Add(need.Item, need.Count);
                if (left > 0) DropStack(need.Item, left);
            }
        _hud.Notice($"{why} Yours came apart again, and you have back what it was made from.", 5f);
        Sfx("fail", 0.6f);
    }

    /// <summary>A friend lifted a summoning item: the rite begins where they stood, unless its boss is up already.</summary>
    void HostSummon(byte from, System.IO.BinaryReader r)
    {
        string item = r.ReadString();
        var at = new Vector2(r.ReadSingle(), r.ReadSingle());
        if (!_farmers.TryGetValue(from, out var f) || Summons.Of(item) is not { } sd || CalledUp(sd.Boss)) return;
        var w = _s.Outdoors;
        int tx = (int)MathF.Floor(at.X / World.Tile), ty = (int)MathF.Floor(at.Y / World.Tile);
        if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty)) return;
        BeginRite(sd, at, f.Name);
    }

    /// <summary>
    /// For a look at a called boss out in the valley: "called:yeti" has it up and in the middle of one of its moves,
    /// its bar showing ("called:yeti:slam" for a given move); "calledrise:yeti" the rite, the ground glowing; "calledvs:yeti" its VS card.
    /// </summary>
    void DevCalled(string menu)
    {
        var parts = menu.Split(':');
        if (parts.Length < 2 || !Enum.TryParse<MonsterKind>(parts[1], true, out var kind) || Summons.ForBoss(kind) is not { } sd) return;
        _monsters.Clear();
        _player.Dir = 3;
        var at = SummonSpot(_player.Pos) ?? _player.Pos + new Vector2(64, 0);
        if (parts[0] == "calledrise")
        {
            _player.HoldUp(sd.Item, 99);
            BeginRite(sd, at, null);
            _rites[^1].T = RiteTime * 0.75f;
            return;
        }
        var boss = RaiseCalled(sd, at, null);
        if (boss is not Titan t) return;
        t.WakeNow();
        _introduced.Add(boss);
        if (parts[0] == "calledvs")
        {
            DevVsCard(boss);
            return;
        }
        boss.Hp = boss.MaxHp * 3 / 5;
        ShowBossBar(boss, 0.72f);
        var move = parts.Length > 2 && Enum.TryParse<TitanMove>(parts[2], true, out var mv) ? mv
            : t.Has(TitanMove.Volley) ? TitanMove.Volley : t.Has(TitanMove.Lob) ? TitanMove.Lob : t.Has(TitanMove.Slam) ? TitanMove.Slam : TitanMove.Bite;
        t.DevMove(move);
    }
}
