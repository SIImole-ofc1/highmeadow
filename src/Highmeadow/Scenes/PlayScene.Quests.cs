using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Quests: somebody asks, holding out a note with what they want and what they'd give for it, and the farmer says yes, not
/// now, or "where would I find that?". Going about it, what's still to do stands at the right of the screen; and when it's
/// all there it's handed over, and the pay comes up on a letter with their seal. Over people's heads a "!" says that they've
/// something to ask, a "?" that they're waiting for the farmer, and a parcel that somebody else has sent them something.
/// </summary>
public sealed partial class PlayScene
{
    // ───────────────────────── Asking ─────────────────────────

    enum AskStep { Telling, Running, Handing, Errand }

    /// <summary>A talk about a quest.</summary>
    sealed class Asked
    {
        public required Quest What { get; init; }
        public required AskStep Step;
        /// <summary>What there is on the note: the quest as it stands, or as it would.</summary>
        public required QuestRun Run;
        /// <summary>They've said where to look.</summary>
        public bool Hinted;
        /// <summary>How far the note is held out.</summary>
        public float Note;
        /// <summary>What comes when they've said what they're saying.</summary>
        public Action? Then;
    }

    Asked? _ask;
    PayCard? _pay;
    readonly List<GameEvent> _payEv = new();
    /// <summary>Who has been told "not now", and when: they don't press it on the farmer again that day.</summary>
    readonly Dictionary<int, int> _notNow = new();

    /// <summary>What there is to do with somebody, with whatever there is about quests in its place among it.</summary>
    (string Label, TalkChoice Pick)[] OptionsFor(Partner p)
    {
        var all = p.Options.ToList();
        var v = p.Person;
        if (v.Folk == null || v.Passing) return p.Options;
        int chapter = all.Count > 0 && all[0].Pick is TalkChoice.Along or TalkChoice.Visit or TalkChoice.Lesson ? 1 : 0, last = Math.Max(0, all.Count - 1);
        if (Quests.Running(v) != null && !Quests.Ready(_s, v)) all.Insert(last, ("The quest", TalkChoice.Asked));
        else if (Quests.Offer(_s, v) != null)
        {
            bool later = _notNow.TryGetValue(v.Id, out int day) && day == _s.Clock.TotalDays;
            all.Insert(later ? last : chapter, ("Quest", TalkChoice.Quest));
        }
        CourtOptions(all, v, chapter);
        if (Minstrel.Teaches(_s, v.BondKey) != null) all.Insert(Math.Min(all.Count, chapter + 1), ("A song", TalkChoice.Song));
        if (Quests.Errands(_s, v) is [var first, ..]) all.Insert(0, ($"For {first.For.Name}", TalkChoice.Errand));
        if (Quests.Ready(_s, v)) all.Insert(0, ("Done!", TalkChoice.Done));
        return all.ToArray();
    }

    /// <summary>"Quest", "Done!" and "For Hanne": the farmer's face comes in, and they talk about it.</summary>
    void StartQuest(Partner p, TalkChoice what)
    {
        var v = p.Person;
        string Of(string line) => Talks.Fill(_s, v, line);
        switch (what)
        {
            case TalkChoice.Errand when Quests.Errands(_s, v) is [var (whose, wants, goal), ..]:
            {
                var g = wants.Goals[goal];
                _ask = new Asked { What = wants, Step = AskStep.Errand, Run = whose.Bond.Quest! };
                _box.Together(FaceOf(MyBust), MyVoice);
                _box.Utter(new TalkBox.Line(Of(g.Say)) { Mood = FaceFor(g.Say, Mood.Calm) }, () =>
                {
                    if (g.Parcel is { } parcel) HandOver(p, new[] { parcel });
                    var answer = Quests.Deliver(_s, whose, goal);
                    _box.Say(answer.SelectMany(l => l.Split('|')).Select(Of).ToArray());
                    if (_ask != null) _ask.Then = () => EndAsk(p);
                });
                break;
            }
            case TalkChoice.Done when Quests.Running(v) is { } done && Quests.Ready(_s, v):
            {
                _ask = new Asked { What = done, Step = AskStep.Handing, Run = v.Bond.Quest! };
                _box.Together(FaceOf(MyBust), MyVoice);
                bool brings = done.Goals.Any(g => g.Kind == GoalKind.Bring);
                _box.Utter(new TalkBox.Line(brings ? "Here you are!" : "It's done!") { Mood = Mood.Happy }, () => TakeIt(p, done));
                break;
            }
            case TalkChoice.Asked when Quests.Running(v) is { } on:
                _ask = new Asked { What = on, Step = AskStep.Running, Run = v.Bond.Quest! };
                _box.Together(FaceOf(MyBust), MyVoice);
                _box.Say(Of(Pick(Quests.WaysOf(v.Folk!).How)));
                PutAnswers();
                break;
            case TalkChoice.Quest when Quests.Offer(_s, v) is { } q:
                _ask = new Asked { What = q, Step = AskStep.Telling, Run = new QuestRun { Id = q.Id, Have = new int[q.Goals.Length] } };
                _box.Together(FaceOf(MyBust), MyVoice);
                _box.Say(q.Ask.Split('|').Select(Of).ToArray());
                PutAnswers();
                break;
        }
    }

    string Pick(string[] lines) => lines[_rng.Next(lines.Length)];

    /// <summary>What the farmer can say to it.</summary>
    void PutAnswers()
    {
        if (_ask is not { } a) return;
        var lines = new List<TalkBox.Line>();
        if (a.Step == AskStep.Telling)
        {
            lines.Add(new TalkBox.Line(a.What.Yes) { Mood = Mood.Happy, About = Subject.Talk });
            string where = a.What.Goals[0].Kind switch { GoalKind.Bring => "Where would I find that?", GoalKind.See => "Where would I find them?", GoalKind.Find => "Where should I look?", _ => "How would I do that?" };
            lines.Add(a.Hinted ? new TalkBox.Line("Say that again?") { Mood = Mood.Thinking, About = Subject.Ask } : new TalkBox.Line(where) { Mood = Mood.Thinking, About = Subject.Place });
            lines.Add(new TalkBox.Line("Not now.") { Mood = Mood.Shy, Leaves = true });
        }
        else
        {
            lines.Add(new TalkBox.Line("I'm on it!") { Mood = Mood.Happy, Leaves = true });
            lines.Add(new TalkBox.Line("Tell me about it again.") { Mood = Mood.Thinking, About = Subject.Ask });
            lines.Add(new TalkBox.Line("I can't do this one.") { Mood = Mood.Sad, About = Subject.Secret });
        }
        _box.Speak(lines);
    }

    void UpdateAsk(Partner p, Asked a, float dt)
    {
        bool press = In.Confirm || In.InteractPressed || In.LeftPressed;
        if (_pay is { } card)
        {
            card.Update(dt, press || In.Cancel, (n, v) => Sfx(n, v));
            if (card.JustStamped) _shake = Math.Max(_shake, 0.12f);
            if (!card.Over) return;
            _pay = null;
            _ev.AddRange(_payEv);
            _payEv.Clear();
            HandleEvents();
            EndAsk(p);
            return;
        }
        // The note comes out with the last of what they've got to say, and goes when it's settled.
        bool note = a.Step == AskStep.Running && a.Then == null || a.Step == AskStep.Telling && a.Then == null && (_box.Finished || a.Note > 0);
        if (note && a.Note <= 0) Sfx("page", 0.5f);
        a.Note = Math.Clamp(a.Note + (note ? dt / 0.28f : -dt / 0.18f), 0, 1);

        if (_box.Uttering)
        {
            if (press || In.Cancel) _box.HurryUp();
            return;
        }
        if (_box.Asking)
        {
            if (In.Cancel)
            {
                Sfx("menu");
                if (a.Step == AskStep.Telling) _notNow[p.Person.Id] = _s.Clock.TotalDays;
                EndAsk(p);
                return;
            }
            int i = _box.Answer(In, n => Sfx(n));
            if (i >= 0) AnswerQuest(p, a, i);
            return;
        }
        if (In.Cancel)
        {
            Sfx("menu");
            _box.SkipAll();
            if (a.Then is { } now) Go(now);
        }
        else if (press)
        {
            if (_box.Next()) Sfx("select", 0.5f);
            else if (a.Then is { } then) Go(then);
        }

        void Go(Action then)
        {
            a.Then = null;
            then();
        }
    }

    void AnswerQuest(Partner p, Asked a, int i)
    {
        var v = p.Person;
        var line = _box.Sayable[i];
        var ways = Quests.WaysOf(v.Folk!);
        string Of(string text) => Talks.Fill(_s, v, text);
        string[] Boxes(string text) => text.Split('|').Select(Of).ToArray();
        _box.Utter(line, () =>
        {
            switch (a.Step, i)
            {
                case (AskStep.Telling, 0):
                    Quests.Accept(_s, v, a.What, _ev);
                    _box.Say(Of(Pick(ways.Good)));
                    a.Then = () => EndAsk(p);
                    p.Villager?.Act(Emote.Happy, _player.Pos);
                    Sfx("questnew", 0.6f);
                    _questsT = 0;
                    if (a.What.Hands is { } h) HandOver(p, new[] { h.Item }, back: true);
                    HandleEvents();
                    break;
                case (AskStep.Telling, 1):
                    _box.Say(Boxes(a.Hinted ? a.What.Ask : a.What.Hint));
                    a.Hinted = !a.Hinted;
                    PutAnswers();
                    break;
                case (AskStep.Telling, _):
                    _notNow[v.Id] = _s.Clock.TotalDays;
                    _box.Say(Of(Pick(ways.Later)));
                    a.Then = () => EndAsk(p);
                    break;
                case (_, 0):
                    EndAsk(p);
                    break;
                case (_, 1):
                    _box.Say(Boxes(a.What.Ask + "|" + a.What.Hint));
                    PutAnswers();
                    break;
                default:
                    Quests.Drop(_s, v);
                    _box.Say(Of(Pick(ways.Never)));
                    a.Then = () => EndAsk(p);
                    p.Villager?.Act(Emote.Shrug, _player.Pos);
                    _questsT = 0;
                    break;
            }
        });
    }

    /// <summary>It's all there: what was to be brought goes over to them, they say what they think of it, and then they pay.</summary>
    void TakeIt(Partner p, Quest q)
    {
        HandOver(p, q.Goals.Where(g => g.Kind == GoalKind.Bring).Select(g => g.Key == "gold" ? "gold"
            : _s.Inventory.Slots.FirstOrDefault(x => x != null && new Need(g.Key, 1).Matches(x.Def))?.Id ?? "wood"));
        _box.Say(q.Thanks.Split('|').Select(t => Talks.Fill(_s, p.Person, t)).ToArray());
        p.Villager?.Act(q.Big ? Emote.Cheer : Emote.Clap, _player.Pos);
        Parts.Fondness(p.Face() - new Vector2(0, 6), 5, Bonds.CanLove(p.Person));
        if (_ask is not { } a) return;
        a.Then = () =>
        {
            _payEv.Clear();
            if (Quests.HandIn(_s, p.Person, _payEv) is not { } pay)
            {
                _box.Say("{thinking}Wait a moment. {calm}There's something missing after all.");
                a.Then = () => EndAsk(p);
                return;
            }
            _pay = new PayCard(q, pay, p.Person);
            _questsT = 0;
        };
    }

    /// <summary>And that's settled: back to what else there is to do with them.</summary>
    void EndAsk(Partner p)
    {
        bool paid = _ask?.Step is AskStep.Handing or AskStep.Errand;
        _ask = null;
        _box.Apart();
        var options = OptionsFor(p);
        _box.Offers(options);
        // One more thing they'd like, or somebody else's errand to them; or it's time to go.
        _box.Offer(options[0].Pick is TalkChoice.Done or TalkChoice.Errand || paid && options[0].Pick == TalkChoice.Quest ? options[0].Pick : TalkChoice.Close);
    }

    /// <summary>The talk's over, or another begins: nothing more about a quest. (What was paid is told of, if the card hadn't got to it.)</summary>
    void DropAsk()
    {
        _ask = null;
        _pay = null;
        if (_payEv.Count == 0) return;
        _ev.AddRange(_payEv);
        _payEv.Clear();
    }

    /// <summary>The note they hold out, above what there is to say to it, and the letter with the pay.</summary>
    void DrawAsk(SpriteBatch sb, int vw, int vh)
    {
        if (_ask is { Note: > 0 } a && _boxShow > 0)
        {
            int wide = vw >= 600 ? 236 : 226, tall = QuestPaper.NoteHeight(_s, a.What, a.Run, wide);
            var (over, beside) = _box.NoteSpot(3);
            // (On a small screen a long one is held out at the other side of the plaques.)
            var at = over.Bottom - tall >= 3 ? over : beside;
            QuestPaper.Note(sb, _s, a.What, a.Run, at.Right, at.Bottom, Math.Min(wide, at.Right - 6), a.Note * _boxShow, _g.Time);
        }
        _pay?.Draw(sb, vw, vh, _g.Time);
    }

    // ───────────────────────── From hand to hand ─────────────────────────

    readonly List<Handed> _handed = new();
    sealed class Handed
    {
        public required Sprite Picture;
        public required Vector2 From, To;
        public float T;
        public bool Off;
    }
    const float HandTime = 0.5f;

    /// <summary>Things go over from the farmer to them, one after the other (or <paramref name="back"/> from them to the farmer).</summary>
    void HandOver(Partner p, IEnumerable<string> things, bool back = false)
    {
        Vector2 mine = _player.Pos - new Vector2(0, 15), theirs = p.Face() + new Vector2(0, 9);
        int n = 0;
        foreach (var id in things.Take(6))
            _handed.Add(new Handed { Picture = id == "gold" ? Sprites.Coin : QuestPaper.Picture(id), From = back ? theirs : mine, To = back ? mine : theirs, T = -0.14f * n++ });
    }

    void UpdateHanded(float dt)
    {
        for (int i = _handed.Count - 1; i >= 0; i--)
        {
            var h = _handed[i];
            h.T += dt;
            if (h.T >= 0 && !h.Off)
            {
                h.Off = true;
                Sfx("pickup", 0.3f, 0.12f);
            }
            if (h.T < HandTime) continue;
            Parts.Sparkle(h.To, Hex(0xFFF1B8), 4);
            _handed.RemoveAt(i);
        }
    }

    void DrawHanded(SpriteBatch sb, Vector2 cam)
    {
        foreach (var h in _handed)
        {
            if (h.T < 0) continue;
            float k = Math.Clamp(h.T / HandTime, 0, 1), e = k * k * (3 - 2 * k);
            var at = Vector2.Lerp(h.From, h.To, e) - new Vector2(0, MathF.Sin(k * MathF.PI) * 16) - cam;
            sb.Draw(h.Picture, new Vector2(MathF.Round(at.X - h.Picture.Width / 2f), MathF.Round(at.Y - h.Picture.Height / 2f)), Color.White);
        }
    }

    // ───────────────────────── Signs over their heads ─────────────────────────

    readonly Dictionary<int, QuestSign> _signs = new();

    /// <summary>What's to be seen over somebody's head about quests.</summary>
    QuestSign SignOf(Villager v) => _signs.GetValueOrDefault(v.Id);

    /// <summary>A small paper bubble over somebody's head, with a sign in it that hops now and then.</summary>
    static void QuestBubble(SpriteBatch sb, Vector2 feet, float t, int beat, QuestSign sign)
    {
        float bob = MathF.Round(MathF.Sin(t * 3 + beat));
        int x = (int)MathF.Round(feet.X), y = (int)(MathF.Round(feet.Y) - 45 + bob);
        BubblePaper(sb, x, y);
        var pic = Sprites.QuestMark(sign);
        float hop = MathF.Max(0, MathF.Sin(t * (sign == QuestSign.Ready ? 6 : 3.4f) + beat * 1.3f) - 0.6f) * 4;
        sb.Draw(pic, new Vector2(x - pic.Width / 2, y + 2 - (int)MathF.Round(hop)), Color.White);
    }

    // ───────────────────────── What's still to do ─────────────────────────

    /// <summary>A quest on the list at the right of the screen.</summary>
    sealed class Slip
    {
        public required Villager Who;
        public required Quest What;
        public required QuestRun Run;
        public required int[] Have;
        public required float[] Pulse;
        /// <summary>How far it has come in from the edge, and how long since something happened with it.</summary>
        public float In, Still;
        public bool Ready, Going;
    }

    readonly List<Slip> _slips = new();
    float _questsT, _listY = -1;

    /// <summary>Where the list is just now, for whatever keeps clear of it.</summary>
    Rectangle _questBox;

    /// <summary>
    /// Keeps up with the quests: who wants what, how far everything has come, and a word when something's all there. (It
    /// looks a few times a second, and at once when something was done.)
    /// </summary>
    void UpdateQuests(float dt)
    {
        UpdateHanded(dt);
        if (_s.QuestSteps.Count > 0)
        {
            _s.QuestSteps.Clear();
            _questsT = 0;
        }
        if ((_questsT -= dt) <= 0)
        {
            _questsT = 0.3f;
            LookAtQuests();
        }
        foreach (var slip in _slips)
        {
            slip.In = Math.Clamp(slip.In + (slip.Going ? -dt / 0.25f : dt / 0.35f), 0, 1);
            slip.Still += dt;
            for (int i = 0; i < slip.Pulse.Length; i++) slip.Pulse[i] = Math.Max(0, slip.Pulse[i] - dt / 0.9f);
        }
        _slips.RemoveAll(x => x.Going && x.In <= 0);
        float to = Hud.StackTop + 3 + (_achToast.Busy && AchievementBannerShows ? 36 : 0) + (_hud.SongShows ? 20 : 0);
        _listY = _listY < 0 ? to : _listY + (to - _listY) * Math.Min(1, dt * 10);
    }

    void LookAtQuests()
    {
        LookAtMarks();
        // Whoever's turn it is now says so.
        if (Quests.Deal(_s) is { Count: > 0 } called && _mode is Mode.Playing or Mode.Chat && _g.Dev.Menu == null)
            _hud.Notice($"{string.Join(" and ", called.Select(v => v.Name))} {(called.Count == 1 ? "has" : "have")} something to ask you.", 5f);
        _signs.Clear();
        foreach (var v in Quests.Givers(_s))
        {
            var sign = Quests.Ready(_s, v) ? QuestSign.Ready : Quests.Errands(_s, v).Count > 0 ? QuestSign.Errand : Quests.Offer(_s, v) != null ? QuestSign.Offer : QuestSign.None;
            if (sign != QuestSign.None) _signs[v.Id] = sign;
        }
        var active = Quests.Active(_s);
        foreach (var (who, what, run) in active)
        {
            bool ready = Quests.Ready(_s, who);
            if (!ready) run.Rung = false;
            else if (!run.Rung && _mode == Mode.Playing && _enterFade <= 0)
            {
                run.Rung = true;
                _hud.Notice($"{what.Title}: all there! Go back to {who.Name}.", 4.5f);
                Sfx("questready", 0.5f);
            }
        }
        // The followed ones, as they were, with what's new about them.
        var shown = active.Where(a => a.Run.Followed).Take(Quests.FollowedAtOnce).ToList();
        foreach (var slip in _slips) slip.Going = !shown.Any(a => a.What == slip.What && a.Run == slip.Run);
        foreach (var (who, what, run) in shown)
        {
            var have = Enumerable.Range(0, what.Goals.Length).Select(i => Quests.Have(_s, run, what, i)).ToArray();
            var slip = _slips.FirstOrDefault(x => x.What == what && x.Run == run);
            if (slip == null)
            {
                _slips.Add(new Slip { Who = who, What = what, Run = run, Have = have, Pulse = new float[have.Length], Ready = Quests.Ready(_s, who) });
                continue;
            }
            for (int i = 0; i < have.Length; i++)
            {
                if (have[i] == slip.Have[i]) continue;
                slip.Still = 0;
                if (have[i] < slip.Have[i]) continue;
                slip.Pulse[i] = 1;
                var g = what.Goals[i];
                bool all = have[i] >= g.Count;
                if (_mode == Mode.Playing && (all || g.Kind == GoalKind.Do && g.Count <= 12)) Sfx("queststep", all ? 0.5f : 0.28f);
            }
            slip.Have = have;
            slip.Ready = Quests.Ready(_s, who);
        }
    }

    /// <summary>The list at the right, under the hearts: up to three quests, each with the head of whoever asked.</summary>
    void DrawQuestList(SpriteBatch sb, int vw, int vh, float t)
    {
        _questBox = Rectangle.Empty;
        if (!_g.Settings.QuestList || _slips.Count == 0) return;
        var f = Gfx.Font;
        bool low = vh < 300;
        int w = vw >= 600 ? 158 : 134, tw = w - 25, y = (int)MathF.Round(_listY), top = y, foot = vh - 108;
        foreach (var slip in _slips)
        {
            var title = f.Wrap(slip.What.Title, tw);
            var rows = new List<(int Goal, List<string> Text, string Count, string? Way)>();
            if (!slip.Ready)
                for (int i = 0; i < slip.What.Goals.Length; i++)
                {
                    var g = slip.What.Goals[i];
                    bool met = slip.Have[i] >= g.Count;
                    if (met && (low || slip.What.Goals.Length > 4) && slip.Pulse[i] <= 0) continue;
                    if (!met && !Quests.Open(_s, slip.Run, slip.What, i))
                    {
                        // What comes after it isn't told yet.
                        rows.Add((-1, new List<string> { "And then...?" }, "", null));
                        break;
                    }
                    string count = met ? "" : QuestPaper.Count(g, slip.Have[i]);
                    rows.Add((i, f.Wrap(g.Text, tw - 10 - (count.Length > 0 ? f.Measure(count) + 5 : 0)), count, met ? null : WayTo(slip, i)));
                }
            // (Only the first few of a long one.)
            int most = low ? 2 : 5, more = rows.Count - most;
            if (more > 0) rows.RemoveRange(most, more);
            int h = 7 + title.Count * 10 + (slip.Ready ? 12 : rows.Sum(r => r.Text.Count * 9 + (r.Way != null ? 9 : 0) + (r.Count.Length > 0 ? 4 : 2))) + (more > 0 ? 9 : 0);
            h = Math.Max(h, 23);
            if (y + h > foot && y > top) break;
            float k = 1 - MathF.Pow(1 - slip.In, 3), a = k * (slip.Still < 5 ? 1 : 0.86f);
            int x = vw - 4 - w + (int)MathF.Round((1 - k) * (w + 10));
            sb.Fill(new Rectangle(x + 1, y, w - 2, h), new Color(30, 22, 20) * (0.62f * a));
            sb.Fill(new Rectangle(x, y + 1, w, h - 2), new Color(30, 22, 20) * (0.62f * a));
            // A strip of their wax down the side, and their head.
            sb.Fill(new Rectangle(x + w - 2, y + 2, 1, h - 4), Sprites.WaxOf(slip.What.Folk) * a);
            sb.Draw(Sprites.FarmerSheet(VillagerDb.LookOf(slip.Who)), new Vector2(x + 2, y + 2), new Rectangle(0, 0, Sprites.FarmerW, 17), Color.White * a);
            int tx = x + 21, ty = y + 4;
            foreach (var row in title)
            {
                f.Draw(sb, row, new Vector2(tx, ty), Hex(0xF6D58A) * a);
                ty += 10;
            }
            if (slip.Ready)
            {
                var mark = Sprites.QuestMark(QuestSign.Ready);
                sb.Draw(mark, new Vector2(tx - 1, ty - (MathF.Sin(t * 5) > 0.5f ? 1 : 0)), Color.White * a);
                f.Draw(sb, $"Go back to {slip.Who.Name}", new Vector2(tx + 11, ty + 1), Hex(0xBFE8A0) * a);
            }
            foreach (var (i, text, count, way) in rows)
            {
                if (i < 0)
                {
                    f.Draw(sb, text[0], new Vector2(tx + 9, ty), Hex(0xB9A88A) * a);
                    ty += 11;
                    continue;
                }
                var g = slip.What.Goals[i];
                bool met = slip.Have[i] >= g.Count;
                float pulse = slip.Pulse[i];
                var ink = Color.Lerp(met ? Hex(0xA9C99A) : Hex(0xFFF3D6), Hex(0xFFE27A), pulse) * a;
                if (pulse > 0) sb.Fill(new Rectangle(tx - 2, ty - 1, tw + 1, text.Count * 9 + (count.Length > 0 ? 3 : 1)), Hex(0xF2C14E) * (0.28f * pulse * a));
                if (met) QuestPaper.Tick(sb, tx - 1, ty, Hex(0x8FD06A), a);
                else
                {
                    sb.Fill(new Rectangle(tx, ty + 1, 5, 5), Hex(0xD9C49A) * (0.85f * a));
                    sb.Fill(new Rectangle(tx + 1, ty + 2, 3, 3), new Color(44, 32, 28) * a);
                }
                for (int k2 = 0; k2 < text.Count; k2++) f.Draw(sb, text[k2], new Vector2(tx + 9, ty + k2 * 9), ink);
                if (count.Length > 0)
                {
                    f.Draw(sb, count, new Vector2(x + w - 5 - f.Measure(count), ty), Color.Lerp(Hex(0xE8C27A), Color.White, pulse) * a);
                    ty += text.Count * 9;
                    int bar = tw - 11;
                    sb.Fill(new Rectangle(tx + 9, ty, bar, 1), Color.White * (0.16f * a));
                    sb.Fill(new Rectangle(tx + 9, ty, (int)MathF.Round(bar * (slip.Have[i] / (float)g.Count)), 1), Color.Lerp(Hex(0xE8A83A), Color.White, pulse) * a);
                    ty += 4;
                }
                else ty += text.Count * 9 + 2;
                if (way == null) continue;
                f.Draw(sb, way, new Vector2(tx + 9, ty - 2), Hex(0xE8C27A) * a);
                ty += 9;
            }
            if (more > 0) f.Draw(sb, $"and {more} more", new Vector2(tx + 9, ty), Hex(0xC9B48C) * a);
            y += (int)MathF.Round((h + 3) * Math.Clamp(k * 1.5f, 0, 1));
        }
        if (y > top) _questBox = new Rectangle(vw - 4 - w, top, w, y - top);
    }

    /// <summary>Which way something hidden lies, from where the farmer is.</summary>
    string? WayTo(Slip slip, int goal)
    {
        if (slip.What.Goals[goal].Kind != GoalKind.Find) return null;
        return Quests.SpotOf(slip.Run, goal) is { } at ? Quests.Bearing(_outX, at.X) : "further than you've been";
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>
    /// "quest:KEY:N" talks to somebody (one of the eleven) who's about to ask for the Nth of their fifty; ":ask" has it told,
    /// ":hint" says where to look, ":yes" takes it on, ":run" comes back halfway, ":ready" with everything, ":thanks" hands
    /// it over and ":pay" shows the pay. "quest:KEY:N:errand" goes to see whoever it sends the farmer to. "questlist" is
    /// the list at the right with three on the way, "questsigns" the signs over heads, "quests:KEY" the page in the backpack.
    /// </summary>
    void DevQuest(string menu)
    {
        var words = menu.Split(':');
        string key = words.Length > 1 ? words[1] : "hanne", more = words.Length > 3 ? words[3] : "";
        int n = words.Length > 2 && int.TryParse(words[2], out int h) ? Math.Clamp(h, 1, Quests.Each) : 1;
        if (words[0] is "quests" or "questlist" or "questsigns")
        {
            DevHome("home", _g.Dev.Hour == null);
            int i = 0;
            foreach (var v in Quests.Givers(_s).ToList())
            {
                foreach (var done in Quests.Of(v.Folk).Take(2 + i * 3)) v.Bond.QuestsDone.Add(done.Id);
                if (i++ >= 2 || Quests.Wants(_s, v) is not { } q) continue;
                Quests.Accept(_s, v, q, _ev);
                for (int g = 0; g < q.Goals.Length; g++) DevDo(v, q, g, i == 1 ? 1 : 0.4f);
            }
            if (words[0] == "questsigns")
                foreach (var a in _villagerActors.Where(a => a.Data.Folk != null).Take(6).Select((a, at) => (a, at)))
                {
                    a.a.ComeOut();
                    a.a.Pos = _player.Pos + new Vector2(-60 + a.at * 26, a.at % 2 * 14 - 18);
                }
            LookAtQuests();
            foreach (var slip in _slips) slip.In = 1;
            if (words[0] != "quests") return;
            foreach (var v in Quests.Givers(_s)) if (v.Folk != "witch") _s.Bump(v.Folk == "bruno" ? "met:bruno" : "met:v" + v.Id);
            if (n > 1 && _s.Somebody(key) is { } picked)
            {
                picked.Bond.QuestsDone.Clear();
                picked.Bond.QuestsDone.AddRange(Quests.Of(key).Take(n - 1).Select(q => q.Id));
                picked.Bond.Quest = null;
                if (more == "offer")
                {
                    foreach (var v in Quests.Givers(_s)) v.Bond.Quest = null;
                    Quests.GiveTurn(_s, picked);
                }
                else if (Quests.Wants(_s, picked) is { } next)
                {
                    Quests.Accept(_s, picked, next, _ev);
                    for (int g = 0; g < next.Goals.Length; g++) DevDo(picked, next, g, more == "ready" ? 1 : 0.5f);
                }
            }
            OpenBackpack(Backpack.Tab.Quests, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            _backpack.DevQuests(_s, key);
            if (words.Length > 4 && int.TryParse(words[3], out int open)) _backpack.DevRead(_s, key, open, int.TryParse(words[4], out int down) ? down : 0);
            return;
        }
        if (_s.Somebody(key) is not { } who) return;
        who.Bond.QuestsDone.AddRange(Quests.Of(key).Take(n - 1).Select(q => q.Id));
        if (_s.Clock.Season is var now && !Quests.Of(key)[n - 1].Fits(now)) while (!Quests.Of(key)[n - 1].Fits(_s.Clock.Season)) _s.Clock.NextDay();
        var quest = Quests.Of(key)[n - 1];
        Quests.GiveTurn(_s, who);
        if (more is "run" or "ready" or "thanks" or "pay" or "errand")
        {
            Quests.Accept(_s, who, quest, _ev);
            for (int g = 0; g < quest.Goals.Length; g++) DevDo(who, quest, g, more == "run" ? 0.5f : more == "errand" ? 0 : 1);
        }
        string to = more == "errand" ? quest.Goals.FirstOrDefault(g => g.Kind == GoalKind.See)?.Key ?? key : key;
        if (to is "bruno" or "witch") DevTalk("talk" + to);
        else if (DevFriend(to, 4) is { } a)
        {
            if (Bonds.Of(a.Data) is { } nature) a.Data.Bond.Scenes.AddRange(nature.Scenes.Select(c => c.Id));
            TalkTo(a);
        }
        if (_with is not { } p) return;
        _mode = Mode.Villager;
        if (more == "") return;
        StartQuest(p, more switch { "run" => TalkChoice.Asked, "ready" => TalkChoice.None, "thanks" or "pay" => TalkChoice.Done, "errand" => TalkChoice.Errand, _ => TalkChoice.Quest });
        if (_ask is not { } ask) return;
        if (more is "ask" or "run")
        {
            _box.SkipAll();
            ask.Note = 1;
        }
        if (more is "hint" or "yes")
        {
            _box.SkipAll();
            AnswerQuest(p, ask, more == "yes" ? 0 : 1);
        }
        if (more != "pay") return;
        TakeIt(p, quest);
        _box.SkipAll();
        ask.Then!();
        _pay?.DevShow();
    }

    /// <summary>Does so much of a goal, the quick way.</summary>
    void DevDo(Villager v, Quest q, int i, float much)
    {
        var g = q.Goals[i];
        int n = (int)MathF.Floor(g.Count * much);
        if (n <= 0 || v.Bond.Quest is not { } run) return;
        if (g.Kind != GoalKind.Bring) run.Have[i] = n;
        else if (g.Key == "gold") _s.Gold += n;
        else if (ItemDb.All.FirstOrDefault(d => new Need(g.Key, 1).Matches(d)) is { } item) _s.Inventory.Add(item.Id, n);
    }
}
