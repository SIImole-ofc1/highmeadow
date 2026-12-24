using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Out and about with one of the four: a walk with whoever the farmer is going out with (she comes along wherever it
/// goes, has something to say about it, and waits outside of what's dark and deep), a race with Vesna to the end of the
/// village, her playing by the fountain towards evening, and Ilse's round from lamp to lamp at dusk.
/// </summary>
public sealed partial class PlayScene
{
    // ───────────────────────── A walk ─────────────────────────

    /// <summary>Somebody walking with the farmer, in their footsteps.</summary>
    sealed class Outing(VillagerActor with)
    {
        public readonly VillagerActor With = with;
        /// <summary>Where the farmer has been, the oldest first: that's the way she takes.</summary>
        public readonly List<Vector2> Trail = new();
        public readonly HashSet<string> Said = new();
        public float NextWords = 7, Gone, Standing;
        /// <summary>She's outside a door that the farmer has gone in at.</summary>
        public bool Waiting;
    }

    Outing? _walk;
    /// <summary>Who's coming along as soon as the farmer is out of her door.</summary>
    Villager? _walkFromDoor;
    const float StepsBehind = 22, WalkCounts = 45;

    /// <summary>Whether she could come for a walk just now.</summary>
    bool CanWalk(Villager v)
    {
        int m = _s.Clock.Minutes;
        if (v.KeepsShop && VillagerDb.ShopOpen(m) || m < 6 * 60 || m >= HomeBy(v) - 20) return false;
        return _s.World.IsHome || !_s.World.IsInterior;
    }

    /// <summary>When she wants to go home. (Ilse's day is only half over at ten.)</summary>
    static int HomeBy(Villager v) => v.Folk == "ilse" ? 24 * 60 : 22 * 60;

    void AskForAWalk(Partner p)
    {
        var v = p.Person;
        if (_tender is not { } t || Courting.Of(v) is not { } c) return;
        _box.Say(Told(new[] { c.Walk }, v));
        t.Back = null;
        t.Then = () =>
        {
            EndTalk();
            if (_s.World.IsHome)
            {
                _walkFromDoor = v;
                _homeClosing = true;
                if (_player.Sitting) _player.StandUp();
                ExitBuilding();
            }
            else if (p.Villager is { } a) StartWalk(a);
        };
    }

    void WalkNoFurther(Partner p)
    {
        var v = p.Person;
        if (_tender is not { } t || Courting.Of(v) is not { } c) return;
        _box.Say(Told(new[] { c.WalkEnd }, v));
        t.Back = null;
        t.Then = () =>
        {
            EndTalk();
            EndWalk(null);
            p.Villager?.Act(Emote.Wave, _player.Pos, 0.2f);
        };
    }

    void StartWalk(VillagerActor a)
    {
        EndWalk(null);
        a.Lead();
        _walk = new Outing(a);
        _walk.Trail.Add(a.Pos);
        _walk.Trail.Add(_player.Pos);
        Parts.Hearts(a.Pos - new Vector2(0, 30), 3);
    }

    /// <summary>She goes her own way again, with a word if there is one.</summary>
    void EndWalk(string? words)
    {
        if (_walk is not { } w) return;
        _walk = null;
        w.With.LetGo();
        if (words != null) Tell(w.With, words);
    }

    /// <summary>Somebody says a whole sentence, in a bubble big enough for it.</summary>
    void Tell(VillagerActor a, string words)
    {
        string text = new Speech(Talks.Fill(_s, a.Data, words)).Text;
        a.Tell(text);
        Voice(a.Data, NearPlayer(a.Pos, 0.28f), a.Pos);
    }

    void UpdateWalk(float dt)
    {
        // (Out of her door, and off.)
        if (_walkFromDoor is { } soon && !_s.World.IsInterior && _mode == Mode.Playing)
        {
            _walkFromDoor = null;
            if (_villagerActors.FirstOrDefault(x => x.Data.Id == soon.Id) is { } twin)
            {
                twin.ComeOut();
                twin.Pos = _player.Pos + new Vector2(14, 0);
                StartWalk(twin);
            }
        }
        if (_walk is not { } w) return;
        var a = w.With;
        var c = Courting.Of(a.Data)!;
        int m = _s.Clock.Minutes;
        if (_s.World.IsInterior)
        {
            if (w.Waiting) return;
            w.Waiting = true;
            a.LedStand(null);
            if (_s.World.IsDungeon) _hud.Notice($"{a.Data.Name} waits for you outside. \"{new Speech(c.Waits).Text}\"", 7);
            return;
        }
        if (a.Data.KeepsShop && VillagerDb.ShopOpen(m) && _mode == Mode.Playing) { EndWalk("{surprised}Look at the time! {happy}I've got a shop to open!"); return; }
        if (m >= HomeBy(a.Data) && _mode == Mode.Playing) { EndWalk(c.WalkLate); return; }
        // Back out of a door, or a stone's throw across the valley: she's beside the farmer.
        if (w.Waiting || Vector2.Distance(w.Trail[^1], _player.Pos) > 120)
        {
            if (Vector2.Distance(a.Pos, _player.Pos) > 60) a.Pos = Beside(_player.Pos);
            w.Trail.Clear();
            w.Trail.Add(a.Pos);
            w.Trail.Add(_player.Pos);
            w.Waiting = false;
        }
        if (Vector2.Distance(w.Trail[^1], _player.Pos) > 3) w.Trail.Add(_player.Pos);

        // How far behind she is, along the way that the farmer took.
        float behind = Vector2.Distance(a.Pos, w.Trail[0]);
        for (int i = 1; i < w.Trail.Count; i++) behind += Vector2.Distance(w.Trail[i - 1], w.Trail[i]);
        if (a.Chatting || a.Acting != Emote.None || _hold != null) a.LedStand(null);
        else if (behind > StepsBehind)
        {
            w.Standing = 0;
            w.Gone += dt;
            float step = Math.Min(behind - StepsBehind, Math.Min(330, 62 + (behind - StepsBehind) * 2.6f) * dt);
            var at = a.Pos;
            while (step > 0 && w.Trail.Count > 0)
            {
                var to = w.Trail[0];
                float far = Vector2.Distance(at, to);
                if (far <= step)
                {
                    at = to;
                    step -= far;
                    if (w.Trail.Count == 1) break;
                    w.Trail.RemoveAt(0);
                }
                else
                {
                    at += (to - at) / far * step;
                    step = 0;
                }
            }
            a.LedTo(at, dt);
        }
        else
        {
            w.Standing += dt;
            // (After a moment she looks at the farmer instead of where she was going.)
            a.LedStand(w.Standing > 1.2f ? _player.Pos : null);
        }

        if (_mode != Mode.Playing) return;
        if (w.Gone >= WalkCounts) Courting.Walked(_s, a.Data);
        w.NextWords -= dt;
        if (w.NextWords > 0 || a.Telling || AnyoneFighting()) return;
        w.NextWords = 24 + (float)_rng.NextDouble() * 22;
        if (Courting.Stroll(a.Data, AroundHere(), w.Said, _rng) is { } line) Tell(a, line);
    }

    bool AnyoneFighting() => NearestMonster(_player.Pos, 130) != null;

    /// <summary>A free spot right beside somewhere.</summary>
    Vector2 Beside(Vector2 at)
    {
        foreach (var d in new[] { new Vector2(15, 0), new Vector2(-15, 0), new Vector2(0, -14), new Vector2(0, 14) })
        {
            var p = at + d;
            if (_s.Outdoors.CanStand((int)MathF.Floor(p.X / 16), (int)MathF.Floor(p.Y / 16), _s.Outdoors.LevelAt((int)(at.X / 16), (int)(at.Y / 16)))) return p;
        }
        return at;
    }

    /// <summary>What there is to be seen round the farmer, in the words of <see cref="Courtship.Strolls"/>.</summary>
    HashSet<string> AroundHere()
    {
        var here = new HashSet<string>();
        var w = _s.Outdoors;
        int cx = (int)(_player.Pos.X / 16), cy = (int)(_player.Pos.Y / 16), trees = 0;
        if (Courting.AfterDark(_s)) here.Add("night");
        if (_s.Weather == Weather.Rain) here.Add("rain");
        if (_s.Weather == Weather.Snow || _s.Clock.Season == Season.Winter) here.Add("snow");
        for (int y = cy - 7; y <= cy + 7; y++)
            for (int x = cx - 9; x <= cx + 9; x++)
            {
                if (!w.InBounds(x, y)) continue;
                if (w.ObjectAt(x, y).Type is ObjType.Pine or ObjType.Birch or ObjType.Oak) trees++;
                if (w.GroundAt(x, y) == Ground.Water) here.Add("water");
                if (w.CropAt(x, y) != null) here.Add("farm");
            }
        if (trees >= 5) here.Add("woods");
        foreach (var b in w.Buildings)
        {
            float far = Math.Abs(b.X + b.W / 2f - cx) + Math.Abs(b.Y + b.H - cy);
            if (b.Kind is BuildingKind.Castle or BuildingKind.Crypt && far < 20) here.Add("ruin");
            if (b.Kind is BuildingKind.VillagerHouse or BuildingKind.Fountain && far < 14) here.Add("village");
            if (b.Kind is BuildingKind.Cabin or BuildingKind.Barn or BuildingKind.Coop && far < 12) here.Add("farm");
        }
        return here;
    }

    // ───────────────────────── Racing Vesna ─────────────────────────

    sealed class Race(VillagerActor with, Vector2 finish, float from)
    {
        public readonly VillagerActor With = with;
        public readonly Vector2 Finish = finish;
        /// <summary>Where the farmer set out from, and the time since the count began.</summary>
        public readonly float From = from;
        public float T = -CountDown, Over = -1;
        public bool Won, Walking;
        public Vector2 Start;
        public int Told = 9;
    }

    Race? _race;
    const float CountDown = 2.7f, HerPace = 77;

    /// <summary>The last house at the farther end of the home village: where the road passes it.</summary>
    Vector2? RaceTo(Villager v)
    {
        var site = _s.Outdoors.Layout.Villages.FirstOrDefault(x => x.Home);
        if (site == null) return null;
        var houses = site.Houses.Select(_s.Outdoors.BuildingById).OfType<Building>().ToList();
        if (houses.Count == 0) return null;
        int west = houses.Min(b => b.X) - 2, east = houses.Max(b => b.X + b.W) + 2, me = (int)(_player.Pos.X / 16);
        if (me < west - 30 || me > east + 30) return null;
        int x = Math.Abs(me - west) > Math.Abs(me - east) ? west : east;
        return Math.Abs(me - x) < 18 ? null : new Vector2(x * 16 + 8, _s.Outdoors.Layout.RoadAt(x) * 16 + 10);
    }

    bool CanRace(Villager v) => !_s.World.IsInterior && _race == null && !_player.Riding && RaceTo(v) != null;

    void StartRace(VillagerActor a)
    {
        if (RaceTo(a.Data) is not { } finish) return;
        bool walking = _walk?.With == a;
        if (walking) _walk = null;
        a.Lead();
        // Side by side on the road, both of them.
        int x = (int)(_player.Pos.X / 16);
        int road = _s.Outdoors.Layout.RoadAt(x);
        _player.PlaceAt(x, road, finish.X < _player.Pos.X ? 2 : 3);
        a.Pos = _player.Pos + new Vector2(0, 13);
        _race = new Race(a, finish + new Vector2(0, 6), _player.Pos.X) { Walking = walking, Start = _player.Pos };
        SnapCamera();
        Sfx("jump", 0.3f);
    }

    /// <summary>The farmer's feet are held at the line until it's "Go!".</summary>
    bool AtTheLine => _race is { T: < 0 };

    void UpdateRace(float dt)
    {
        if (_race is not { } r) return;
        var a = r.With;
        if (_s.World.IsInterior || _player.Riding || _mode is not (Mode.Playing or Mode.Chat))
        {
            if (_mode is Mode.Playing) EndRace(r);
            return;
        }
        r.T += dt;
        if (r.T < 0)
        {
            a.LedStand(r.Finish);
            int n = (int)MathF.Ceiling(-r.T / (CountDown / 3));
            if (n != r.Told) { r.Told = n; Sfx("select", 0.8f); }
            return;
        }
        if (r.Told != 0) { r.Told = 0; Sfx("cheer", 0.35f); }
        int way = Math.Sign(r.Finish.X - r.From);
        bool Past(float x) => way > 0 ? x >= r.Finish.X : x <= r.Finish.X;
        if (!Past(a.Pos.X))
        {
            // She's fast, and she can't help skipping: now a little faster, now a little slower.
            float pace = HerPace + 7 * MathF.Sin(r.T * 1.3f) + (r.T % 5 < 0.6f ? -16 : 0);
            float x = a.Pos.X + way * pace * dt;
            float road = _s.Outdoors.Layout.RoadAt((int)(x / 16)) * 16 + 16;
            a.LedTo(new Vector2(x, a.Pos.Y + Math.Clamp(road - a.Pos.Y, -60 * dt, 60 * dt)), dt, 1.7f);
        }
        else a.LedStand(_player.Pos);
        if (r.Over < 0)
        {
            bool me = Past(_player.Pos.X), she = Past(a.Pos.X);
            if (!me && !she && r.T < 90) return;
            r.Over = 0;
            r.Won = me;
            Sfx(me ? "victory1" : "laugh", 0.4f);
            if (me)
            {
                foreach (uint col in new[] { 0xF2C14Eu, 0xD9435Eu, 0x6A8FE0u, 0x8FE3B0u }) Parts.Burst(_player.Pos - new Vector2(0, 30), Hex(col), 7, 60, 70, 2);
                _player.DoEmote(Emote.Cheer);
            }
            else a.Act(Emote.Cheer, _player.Pos);
            return;
        }
        r.Over += dt;
        // (Until they're both there, or she's tired of waiting.)
        if (Vector2.Distance(a.Pos, _player.Pos) > 50 && r.Over < 6 || r.Over < 1.6f) return;
        string said = Courting.Raced(_s, a.Data, r.Won, _rng);
        EndRace(r);
        Tell(a, said);
        a.Act(r.Won ? Emote.Laugh : Emote.Dance, _player.Pos, 0.4f);
        HandleEvents();
    }

    void EndRace(Race r)
    {
        _race = null;
        r.With.LetGo();
        if (r.Walking) StartWalk(r.With);
    }

    /// <summary>The ribbon across the road at the end of it, between two poles.</summary>
    void DrawRaceGround(SpriteBatch sb, Vector2 cam, float t)
    {
        if (_race is not { } r) return;
        var at = r.Finish - cam;
        int x = (int)MathF.Round(at.X), y = (int)MathF.Round(at.Y);
        if (x < -20 || x > HighmeadowGame.ViewW + 20) return;
        // A chequered line on the ground, and a flag on either side.
        for (int i = 0; i < 12; i++)
            for (int j = 0; j < 2; j++)
                sb.Fill(new Rectangle(x - 4 + j * 4, y - 24 + i * 4, 4, 4), (i + j) % 2 == 0 ? Hex(0xF4ECD8) * 0.85f : Hex(0x3A2A22) * 0.75f);
        foreach (int py in new[] { y - 25, y + 24 })
        {
            sb.Fill(new Rectangle(x - 1, py - 30, 2, 31), Hex(0x5A3A20));
            sb.Fill(new Rectangle(x - 1, py - 30, 1, 31), Hex(0x9A6A3C));
            for (int i = 0; i < 14; i++)
            {
                int wave = (int)MathF.Round(MathF.Sin(t * 5 - i * 0.5f) * (i / 9f));
                sb.Fill(new Rectangle(x + 1 + i, py - 29 + wave, 1, 9 - i / 3), i % 6 < 3 ? Hex(0xD9402F) : Hex(0xF2C14E));
            }
        }
    }

    /// <summary>Three, two, one; and then how far each of them has got.</summary>
    void DrawRace(SpriteBatch sb, int vw, int vh)
    {
        if (_race is not { } r || _mode is not (Mode.Playing or Mode.Chat)) return;
        if (r.T < 0.9f)
        {
            string word = r.T >= 0 ? "Go!" : ((int)MathF.Ceiling(-r.T / (CountDown / 3))).ToString();
            float beat = r.T >= 0 ? r.T / 0.9f : 1 - (-r.T % (CountDown / 3)) / (CountDown / 3);
            int px = (int)(44 + 16 * (1 - Math.Min(1, beat * 3)));
            Lettering.Middle(sb, word, vw / 2f, vh * 0.42f, px, r.T >= 0 ? Lettering.BigGold : Lettering.Cream, Math.Clamp((1 - beat) * 3, 0, 1));
        }
        // The road as a line, with the two of them on it.
        int w = Math.Min(230, vw - 60), x = vw / 2 - w / 2, y = 20;
        sb.Fill(new Rectangle(x - 8, y - 12, w + 16, 24), Hex(0x2B1A12) * 0.72f);
        sb.Border(new Rectangle(x - 8, y - 12, w + 16, 24), Hex(0xC9963E) * 0.8f);
        sb.Fill(new Rectangle(x, y + 5, w, 2), Hex(0xB08850));
        for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(x + w - 2 + i / 2 * 2, y - 1 + i * 2, 2, 2), i % 2 == 0 ? Hex(0xF4ECD8) : Hex(0x3A2A22));
        float all = Math.Max(1, Math.Abs(r.Finish.X - r.From));
        float K(float at) => Math.Clamp(1 - Math.Abs(r.Finish.X - at) / all * (Math.Sign(r.Finish.X - at) == Math.Sign(r.Finish.X - r.From) ? 1 : 0), 0, 1);
        Head(K(r.With.Pos.X), Sprites.FarmerSheet(r.With.Look));
        Head(K(_player.Pos.X), Sprites.FarmerSheet(_s.Look));

        void Head(float k, Sprite sheet)
        {
            var f = Sprites.FarmerFrame(0, 0);
            sb.Draw(sheet, new Rectangle(x + (int)(k * (w - 8)) - 8, y - 10, f.Width, 14), new Rectangle(f.X, f.Y, f.Width, 14), Color.White);
        }
    }

    // ───────────────────────── Dusk: Ilse's lamps, and Vesna by the fountain ─────────────────────────

    const int LampsFrom = 12 * 60, LampsBy = 20 * 60 + 50, FiddleFrom = 17 * 60, FiddleTo = 18 * 60 + 50;
    int _lampDay = -1, _lampAt;
    float _lampT;
    List<Point> _lamps = new();
    readonly HashSet<int> _unlit = new();
    float _fiddleT;

    /// <summary>The lamps along the road through the home village, from one end to the other.</summary>
    List<Point> VillageLamps()
    {
        var found = new List<Point>();
        var w = _s.Outdoors;
        if (w.Layout.Villages.FirstOrDefault(x => x.Home) is not { } site) return found;
        var houses = site.Houses.Select(w.BuildingById).OfType<Building>().ToList();
        if (houses.Count == 0) return found;
        for (int x = houses.Min(b => b.X) - 6; x <= houses.Max(b => b.X + b.W) + 6; x++)
            for (int y = w.Layout.RoadAt(Math.Clamp(x, w.MinX, w.Width - 1)) - 9; y <= w.Layout.RoadAt(Math.Clamp(x, w.MinX, w.Width - 1)) + 9; y++)
                if (w.InBounds(x, y) && w.ObjectAt(x, y) is var o && (o.Type == ObjType.Lantern || o is { Type: ObjType.Placed, Item: "lamp_post" })) found.Add(new Point(x, y));
        return found;
    }

    void UpdateDusk(float dt)
    {
        int m = _s.Clock.Minutes;
        var ilse = _villagerActors.FirstOrDefault(a => a.Data.Folk == "ilse");
        var vesna = _villagerActors.FirstOrDefault(a => a.Data.Folk == "vesna");
        bool inside = _s.World.IsInterior;
        if (ilse != null)
        {
            // Every day after noon they're out, and wait for her.
            if (_lampDay != _s.Clock.TotalDays && m >= LampsFrom && m < LampsBy)
            {
                (_lampDay, _lampAt, _lampT) = (_s.Clock.TotalDays, 0, 0);
                _lamps = VillageLamps();
                // (She begins at the end that's nearer to her own door.)
                if (_lamps.Count > 1 && Math.Abs(_lamps[^1].X - ilse.Home.X) < Math.Abs(_lamps[0].X - ilse.Home.X)) _lamps.Reverse();
                _unlit.Clear();
                foreach (var l in _lamps) _unlit.Add(_s.Outdoors.Idx(l.X, l.Y));
            }
            if (_unlit.Count > 0 && (m >= LampsBy || m < LampsFrom || _lampDay != _s.Clock.TotalDays)) _unlit.Clear();
            bool working = !ilse.Led && !ilse.Indoors && _unlit.Count > 0 && _lampAt < _lamps.Count && m >= 18 * 60;
            ilse.Post = null;
            if (working)
            {
                var l = _lamps[_lampAt];
                ilse.Post = new Vector2(l.X * 16 + 8, (l.Y + 1) * 16 + 9);
                ilse.PostDir = 1;
                _lampT += dt;
                // (A lamp that can't be got at is done from where she is.)
                if (Vector2.Distance(ilse.Pos, ilse.Post.Value) < 3 || _lampT is > 30 and < 1000)
                {
                    if (_lampT < 1000) { ilse.Act(Emote.Wave, ilse.Pos - new Vector2(0, 30)); _lampT = 1000; }
                    if (_lampT > 1000.7f) LightLamp(ilse, l, inside);
                }
            }
        }
        WorldRenderer.Unlit = _unlit;

        if (vesna == null) return;
        bool plays = m is >= FiddleFrom and < FiddleTo && !vesna.Led && !vesna.Indoors && vesna.Data.Bond.Hurt == 0 && _s.Outdoors.FindBuilding(BuildingKind.Fountain) != null;
        vesna.Post = null;
        if (plays)
        {
            var f = _s.Outdoors.FindBuilding(BuildingKind.Fountain)!;
            vesna.Post = new Vector2(f.X * 16 + f.W * 8, (f.Y + f.H) * 16 + 11);
            vesna.PostDir = 0;
        }
        vesna.Fiddling = plays && vesna.AtPost && !vesna.Chatting && vesna.Acting == Emote.None;
        if (!vesna.Fiddling)
        {
            _fiddleT = Math.Min(_fiddleT, 1);
            return;
        }
        _fiddleT -= dt;
        if (_fiddleT > 0) return;
        // A quick one, and then a slow one.
        bool slow = _tunes++ % 3 == 2;
        _fiddleT = (slow ? Audio.HeartSounds.SlowTime : Audio.HeartSounds.QuickTime) + 1.6f;
        if (!inside && NearPlayer(vesna.Pos, 0.6f) is > 0.02f and var loud) SfxAt(slow ? "fiddleslow" : "fiddle", vesna.Pos, loud, 0);
        else _fiddleT = 1.5f;
    }

    int _tunes;
    float _hush = 1;

    /// <summary>The other music makes room for hers, close to the fountain.</summary>
    float FiddleHush(float dt)
    {
        bool near = !_s.World.IsInterior && _villagerActors.Any(a => a.Fiddling && Vector2.Distance(a.Pos, _player.Pos) < 190);
        _hush = Math.Clamp(_hush + (near ? -dt / 1.2f : dt / 2.5f), 0.12f, 1);
        return _hush;
    }

    void LightLamp(VillagerActor ilse, Point l, bool inside)
    {
        _unlit.Remove(_s.Outdoors.Idx(l.X, l.Y));
        _lampAt++;
        _lampT = 0;
        if (inside) return;
        var head = new Vector2(l.X * 16 + 8, (l.Y + 1) * 16 - 24);
        Parts.Sparkle(head, Hex(0xFFE9A0), 6);
        Parts.Burst(head, Hex(0xFFC860), 7, 24, 16, 1);
        SfxAt("chime", head, NearPlayer(head, 0.35f), 0.04f);
        if (Vector2.Distance(_player.Pos, head) < 84 && ilse.Data.Bond.Hurt == 0) Courting.LampLit(_s, _s.Outdoors.Idx(l.X, l.Y));
    }

    // ───────────────────────── The lamp on the farmer's step ─────────────────────────

    /// <summary>Where Ilse keeps a lamp burning for the farmer, or null.</summary>
    Vector2? StepLamp
    {
        get
        {
            if (_s.World.IsInterior || !Courting.DoorstepLamp(_s)) return null;
            var l = _s.Outdoors.Layout;
            return new Vector2(l.CabinDoorFront.X * 16 - 4, l.CabinDoorFront.Y * 16 + 4);
        }
    }

    void DrawStepLamp(SpriteBatch sb, Vector2 cam, float t)
    {
        if (StepLamp is not { } at) return;
        int x = (int)MathF.Round(at.X - cam.X), y = (int)MathF.Round(at.Y - cam.Y);
        void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(x + px, y + py, w, h), Hex(c));
        sb.Draw(Gfx.Glow, new Rectangle(x - 6, y - 2, 12, 5), Color.Black * 0.3f);
        P(-1, -13, 2, 1, 0x3A3448); P(-2, -12, 1, 2, 0x3A3448); P(1, -12, 1, 2, 0x3A3448);   // the ring
        P(-3, -10, 6, 2, 0x4A4260); P(-2, -11, 4, 1, 0x6A6288);
        P(-3, -8, 6, 6, 0x2A2438); P(-2, -8, 4, 6, 0xFFC95A);
        int lick = (int)(t * 7) % 3 == 0 ? 1 : 0;
        P(-1, -6 - lick, 2, 3 + lick, 0xFFF4C4); P(0, -7 - lick, 1, 1, 0xFFFFFF);
        P(-4, -2, 8, 2, 0x4A4260); P(-4, -2, 8, 1, 0x6A6288);
    }

    void AddStepLampLight(Lights lights, Vector2 cam, float dark, float t)
    {
        if (StepLamp is { } at) lights.Add(at - cam - new Vector2(0, 6), 58 + 2 * MathF.Sin(t * 5), Hex(0xFFC878) * (0.85f * dark), 0.4f * dark, 8);
    }
}
