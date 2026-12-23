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
/// The hidden places people send the farmer out to look for: seen only by whoever is looking for them, with a glint when
/// they're near. E searches one. Some have somebody sitting on them; in others one of the great ones is asleep, and
/// looking wakes it.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A hidden place, as it stands in the valley.</summary>
    sealed class HuntMark : IActor
    {
        public required Villager Who;
        public required Quest What;
        public required int Goal;
        public required QuestSpot At;
        public required Hunt Hunt;
        public int Season;
        /// <summary>How near the farmer is, 0 to 1; how long it has been there to be seen; and how long it has been shaking.</summary>
        public float Near, T, Shake;
        public Vector2 Foot => new(At.X * World.Tile + 8, At.Y * World.Tile + 14);
        public float SortY => Foot.Y;

        public void Draw(SpriteBatch sb, Vector2 cam)
        {
            if (MarkArt.Of(Hunt.Mark, At.Found, Season).Tex is not { } tex) return;
            var at = new Vector2(MathF.Round(Foot.X - cam.X) - MarkArt.Mid, MathF.Round(Foot.Y - cam.Y) - MarkArt.Foot);
            if (Shake > 0) at.X += MathF.Round(MathF.Sin(Shake * 60));
            sb.Fill(new Rectangle((int)at.X + 7, (int)at.Y + MarkArt.Foot, MarkArt.W - 14, 2), Color.Black * 0.16f);
            sb.Draw(tex, at, Color.White * Math.Min(1, T / 0.4f));
            if (At.Found || Near <= 0) return;
            // Three glints, each somewhere else every time.
            for (int i = 0; i < 3; i++)
            {
                float turn = T * 0.62f + i / 3f;
                int n = (int)turn;
                float u = turn - n;
                if (u > 0.42f) continue;
                float big = MathF.Sin(u / 0.42f * MathF.PI) * Near;
                var g = at + new Vector2(9 + Noise.Hash(n, i, 5) * 30, MarkArt.Foot - 5 - Noise.Hash(n, i, 6) * 20);
                int len = (int)MathF.Round(big * 3);
                var c = Hex(0xFFF6C8) * big;
                sb.Fill(new Rectangle((int)g.X - len, (int)g.Y, len * 2 + 1, 1), c);
                sb.Fill(new Rectangle((int)g.X, (int)g.Y - len, 1, len * 2 + 1), c);
            }
        }
    }

    readonly List<HuntMark> _hidden = new();
    readonly FoundCard _found = new();
    /// <summary>The farmer on their knees, looking.</summary>
    (HuntMark At, Vector2 From, float T, float Need)? _search;
    float _searchDust;
    /// <summary>Where the farmer was when they were last out in the valley, for whoever asks which way it is.</summary>
    int _outX;

    /// <summary>Looks which places there are (a few times a second, with the rest about quests).</summary>
    void LookAtMarks()
    {
        Quests.PlaceHunts(_s);
        var now = Quests.Hidden(_s).ToList();
        _hidden.RemoveAll(m => !now.Any(n => n.At == m.At && n.What == m.What));
        foreach (var (who, what, goal, at, hunt) in now)
        {
            if (_hidden.Any(m => m.At == at)) continue;
            _hidden.Add(new HuntMark { Who = who, What = what, Goal = goal, At = at, Hunt = hunt });
            // (Painted before the farmer gets there, as it is and as it will be.)
            MarkArt.Of(hunt.Mark, false, (int)_s.Clock.Season);
            MarkArt.Of(hunt.Mark, true, (int)_s.Clock.Season);
        }
        _minimap.Rings.Clear();
        foreach (var m in _hidden)
        {
            m.Season = (int)_s.Clock.Season;
            // (The ring isn't quite round the place: there's still some looking to do.)
            if (!m.At.Found) _minimap.Rings.Add((new Vector2(m.At.X + (Noise.Hash(m.At.X, 1, 9) - 0.5f) * 7, m.At.Y + (Noise.Hash(m.At.Y, 2, 9) - 0.5f) * 5), Sprites.WaxOf(m.What.Folk)));
        }
    }

    void UpdateHunts(float dt, float real)
    {
        if (!_s.World.IsInterior) _outX = _player.Tile.X;
        if (_s.LateEvents.Count > 0)
        {
            _ev.AddRange(_s.LateEvents);
            _s.LateEvents.Clear();
        }
        foreach (var m in _hidden)
        {
            m.T += dt;
            m.Shake = Math.Max(0, m.Shake - dt);
            float d = Vector2.Distance(m.Foot, _player.Pos);
            float near = _s.World.IsInterior ? 0 : Math.Clamp((150 - d) / 60, 0, 1);
            if (near > 0 && m.Near <= 0 && !m.At.Found && _mode == Mode.Playing) Sfx("sparkle", 0.35f);
            m.Near = near;
        }
        UpdateSearch(dt);
        bool wait = _mode != Mode.Playing || _fall != null || _enterFade > 0;
        while (_s.QuestFinds.Count > 0 && !wait)
        {
            var find = _s.QuestFinds.Dequeue();
            _found.Show(new FoundCard.Sheet(find.What.Title, find.Tells, find.Thing, find.What.Folk));
        }
        _found.Update(real, wait, (n, v) => Sfx(n, v));
    }

    /// <summary>The place in reach that hasn't been searched yet.</summary>
    HuntMark? MarkInReach()
    {
        if (_s.World.IsInterior || _hidden.Count == 0) return null;
        var aim = TileCenter(_target);
        return _hidden.Where(m => !m.At.Found && (Near(m, _player.Pos, 25, 20) || _mouseAim && Near(m, aim, 18, 20) && Near(m, _player.Pos, 40, 36)))
            .OrderBy(m => Vector2.DistanceSquared(m.Foot, _player.Pos)).FirstOrDefault();

        static bool Near(HuntMark m, Vector2 p, float dx, float dy) => MathF.Abs(m.Foot.X - p.X) < dx && MathF.Abs(m.Foot.Y - p.Y) < dy;
    }

    /// <summary>E at a hidden place: down on their knees, and look.</summary>
    bool SearchMark()
    {
        if (_search != null) return true;
        if (MarkInReach() is not { } m) return false;
        if (_player.InAir || _player.Riding) return true;
        if (Foes(m))
        {
            _hud.Info(m.At.Woken ? "Not while they're still about!" : "Not with something after you!");
            Sfx("fail", 0.4f);
            return true;
        }
        _player.FaceTile(new Point(m.At.X, m.At.Y));
        float need = m.Hunt.Boss != null || m.Hunt.Guards != null && !m.At.Woken ? 0.75f : 1.5f;
        _search = (m, _player.Pos, 0, need);
        _player.Crouch(need + 0.1f);
        _searchDust = 0;
        return true;
    }

    /// <summary>Whether anything that bites is too near to go on looking.</summary>
    bool Foes(HuntMark m) => _monsters.Any(x => x.Active && !x.Lurking && x.Noticed && (Vector2.Distance(x.Pos, m.Foot) < 130 || Vector2.Distance(x.Pos, _player.Pos) < 90));

    void UpdateSearch(float dt)
    {
        if (_search is not var (m, from, t, need)) return;
        if (_mode != Mode.Playing) return;
        if (_s.World.IsInterior || m.At.Found || Vector2.Distance(from, _player.Pos) > 5 || _player.Posing != Player.Pose.Crouch && t < need - 0.05f)
        {
            _search = null;
            return;
        }
        t += dt;
        _search = (m, from, t, need);
        if ((_searchDust -= dt) <= 0)
        {
            _searchDust = 0.24f;
            m.Shake = 0.12f;
            Parts.Dust(m.Foot + new Vector2(_rng.Next(-9, 10), 2), Hex(0x9A7A54), _rng.Next(2) == 0 ? -1 : 1);
            Parts.Burst(m.Foot - new Vector2(0, 3), Hex(0x7A5636), 2, 30, 50, 1);
            Sfx("bushrustle", 0.3f, 0.2f);
        }
        if (t < need) return;
        _search = null;
        if (m.Hunt.Boss is { } boss) WakeLair(m, boss);
        else if (m.Hunt.Guards is { } guards && !m.At.Woken) WakeGuards(m, guards.Kind, guards.Count);
        else FindIt(m);
    }

    void FindIt(HuntMark m)
    {
        Quests.Found(_s, m.Who, m.Goal, _ev);
        if (m.Hunt.Thing is { } thing && ItemDb.Exists(thing)) _player.HoldUp(thing, 1.6f);
        Parts.Sparkle(m.Foot - new Vector2(0, 10), Hex(0xFFF1B8), 14);
        Parts.Burst(m.Foot - new Vector2(0, 4), Hex(0x7A5636), 10, 55, 60, 1);
        Sfx("questfind", 0.7f);
        Pads.Rumble(0.2f, 0.4f, 0.15f);
        _questsT = 0;
        HandleEvents();
    }

    /// <summary>They've been sitting on it: up they come, all round.</summary>
    void WakeGuards(HuntMark m, MonsterKind kind, int count)
    {
        m.At.Woken = true;
        if (m.Hunt.Wakes.Length > 0) _found.Show(new FoundCard.Sheet("You're not alone here", new[] { m.Hunt.Wakes }, null, m.What.Folk, Dark: true));
        _shake = Math.Max(_shake, 0.2f);
        Sfx("queststir", 0.6f);
        if (IsGuest && _monstersHeardT < 2) SendWake(kind, count, m.Foot);
        else RaiseGuards(kind, count, m.Foot);
    }

    void RaiseGuards(MonsterKind kind, int count, Vector2 round)
    {
        var w = _s.Outdoors;
        for (int i = 0, tries = 0; i < count && tries < 60; tries++)
        {
            float a = (i + (float)_rng.NextDouble() * 0.7f) * MathF.Tau / count + tries * 0.4f, far = 44 + _rng.Next(26);
            var at = round + new Vector2(MathF.Cos(a) * far, MathF.Sin(a) * far * 0.7f);
            int tx = (int)MathF.Floor(at.X / 16), ty = (int)MathF.Floor(at.Y / 16);
            if (!w.InBounds(tx, ty) || ty <= w.Horizon + 1 || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff) continue;
            var foe = MakeMonster(kind, at, forceChampion: false);
            foe.Noticed = true;
            foe.Summoned = true;   // (they don't mind the daylight: it's their place)
            ValleyMonsters.Add(foe);
            if (!_s.World.IsInterior)
            {
                Parts.Smoke(at, 1);
                Parts.Dust(at, Hex(0x9A8C78), 1);
            }
            i++;
        }
    }

    /// <summary>One of the great ones was asleep there.</summary>
    void WakeLair(HuntMark m, MonsterKind kind)
    {
        if (CalledUp(kind))
        {
            _hud.Info("It isn't in there: it's out in the valley already!");
            Sfx("fail", 0.5f);
            return;
        }
        var at = SummonSpot(_player.Pos) ?? m.Foot;
        if (m.Hunt.Wakes.Length > 0) _found.Show(new FoundCard.Sheet("Something wakes", new[] { m.Hunt.Wakes }, null, m.What.Folk, Dark: true));
        m.At.Woken = true;
        if (IsGuest && _monstersHeardT < 2)
        {
            SendWake(kind, 0, at);
            _rites.Add(new Rite { Kind = kind, At = at, Show = true });
            SfxAt("summon", at, 0.9f, 0.02f);
        }
        else BeginLair(kind, at);
    }

    void BeginLair(MonsterKind kind, Vector2 at)
    {
        if (_s.World.IsInterior)
        {
            RaiseLair(kind, at);
            return;
        }
        _rites.Add(new Rite { Kind = kind, At = at });
        SfxAt("summon", at, 0.9f, 0.02f);
        _shake = Math.Max(_shake, 0.15f);
    }

    static string LairName(MonsterKind kind, int seed) => Summons.ForBoss(kind)?.Name ?? Monsters.BossName(kind, seed);

    void RaiseLair(MonsterKind kind, Vector2 at)
    {
        string name = LairName(kind, _s.Seed + _s.Clock.TotalDays);
        var t = RaiseTitan(kind, name, at);
        t.Lair = true;
        if (_net != null) Announce($"{name}, {Monsters.Epithet(kind)}, has been woken!", crown: false, banner: true);
    }

    // ───────────────────────── With friends ─────────────────────────

    /// <summary>A friend's quest: the host's game brings what was woken, so that everybody can help.</summary>
    void SendWake(MonsterKind kind, int count, Vector2 at) => _net!.Send(Wire.Message(Op.Wake, w =>
    {
        w.Write((byte)kind);
        w.Write((byte)count);
        w.Write(at.X);
        w.Write(at.Y);
    }));

    void HostWake(byte from, System.IO.BinaryReader r)
    {
        var kind = (MonsterKind)r.ReadByte();
        int count = Math.Min((int)r.ReadByte(), 6);
        var at = new Vector2(r.ReadSingle(), r.ReadSingle());
        if (!_farmers.ContainsKey(from) || !Enum.IsDefined(kind)) return;
        var w = _s.Outdoors;
        int tx = (int)MathF.Floor(at.X / World.Tile), ty = (int)MathF.Floor(at.Y / World.Tile);
        if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty)) return;
        if (count == 0)
        {
            if ((Monsters.IsVaultBoss(kind) && kind is not (MonsterKind.Golem or MonsterKind.IronGolem) || Summons.IsSummoned(kind)) && !CalledUp(kind)) BeginLair(kind, at);
        }
        else if (!Monsters.IsBoss(kind)) RaiseGuards(kind, count, at);
    }

    // ───────────────────────── To be seen ─────────────────────────

    void AddMarkActors()
    {
        float left = _cam.X - 60, right = _cam.X + HighmeadowGame.ViewW + 60;
        foreach (var m in _hidden) if (m.Foot.X > left && m.Foot.X < right) _actors.Add(m);
    }

    void AddMarkLights(Lights lights, Vector2 cam, float dark)
    {
        if (_s.World.IsInterior || dark < 0.15f) return;
        foreach (var m in _hidden)
            if (!m.At.Found && MarkArt.Light(m.Hunt.Mark) is var (light, size, high)) lights.Add(m.Foot - new Vector2(0, high) - cam, size, light * (0.7f * dark), 0.10f * dark);
    }

    /// <summary>How far the farmer has got with looking: a ring of dots over their head that fills.</summary>
    void DrawSearch(SpriteBatch sb, Vector2 cam)
    {
        if (_search is not var (_, _, t, need)) return;
        var mid = _player.Pos - cam - new Vector2(0, 40);
        for (int i = 0; i < 12; i++)
        {
            float a = i * MathF.Tau / 12 - MathF.PI / 2;
            bool on = i / 12f < t / need;
            var at = new Vector2(MathF.Round(mid.X + MathF.Cos(a) * 6.4f), MathF.Round(mid.Y + MathF.Sin(a) * 6.4f));
            sb.Fill(at.X - 1, at.Y - 1, 3, 3, Hex(0x2A1E1C) * 0.75f);
            sb.Fill(at.X, at.Y, 1, 1, on ? Hex(0xFFE27A) : Hex(0x9A8A72));
        }
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>
    /// "hunt:KEY:N" stands the farmer by the hidden place of somebody's Nth quest; ":search" has them looking, ":found" shows
    /// what they find, ":wake" what was sitting on it (or sleeping in it), ":left" what's left of the place.
    /// </summary>
    void DevHunt(string menu)
    {
        var words = menu.Split(':');
        string key = words.Length > 1 ? words[1] : "tobiah", more = words.Length > 3 ? words[3] : "";
        int n = words.Length > 2 && int.TryParse(words[2], out int h) ? Math.Clamp(h, 1, Quests.Each) : 1;
        if (_s.Somebody(key) is not { } who) return;
        who.Bond.QuestsDone.Clear();
        who.Bond.Quest = null;
        // (The next one from there on that has something hidden in it.)
        while (n < Quests.Each && !Quests.Of(key)[n - 1].Goals.Any(g => g.Hunt != null)) n++;
        var quest = Quests.Of(key)[n - 1];
        who.Bond.QuestsDone.AddRange(Quests.Of(key).Take(n - 1).Select(q => q.Id));
        for (int i = 0; i < 112 && !quest.Fits(_s.Clock.Season); i++) _s.Clock.NextDay();
        Quests.Accept(_s, who, quest, _ev);
        int goal = Array.FindIndex(quest.Goals, g => g.Hunt != null);
        if (goal < 0 || who.Bond.Quest is not { } run) return;
        for (int g = 0; g < goal; g++) DevDo(who, quest, g, 1);
        for (int i = 0; i < 6 && Quests.SpotOf(run, goal) == null; i++)
        {
            Quests.PlaceHunts(_s);
            if (Quests.SpotOf(run, goal) == null) _s.GrowValleyAsHost(i % 2 == 0);
        }
        if (Quests.SpotOf(run, goal) is not { } at) return;
        LookAtQuests();
        foreach (var slip in _slips) slip.In = 1;
        _player.PlaceAt(at.X - 1, at.Y, 3);
        _outX = at.X - 1;
        SnapCamera();
        _monsters.Clear();
        if (_hidden.FirstOrDefault(m => m.At == at) is not { } mark) return;
        mark.T = 2;
        _ = MarkArt.Of(mark.Hunt.Mark, false, (int)_s.Clock.Season).Now;
        _ = MarkArt.Of(mark.Hunt.Mark, true, (int)_s.Clock.Season).Now;
        if (more == "search") SearchMark();
        if (more is "found" or "left") FindIt(mark);
        if (more == "left") _found.Drop();
        if (more == "wake" && mark.Hunt.Boss is { } boss) WakeLair(mark, boss);
        else if (more == "wake" && mark.Hunt.Guards is { } guards) WakeGuards(mark, guards.Kind, guards.Count);
    }
}
