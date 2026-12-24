using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Falling in love, in the talk box: asking her out, the two of them together ("Us": hold her, go for a walk, part),
/// evenings at her table, the small things that only she likes to do; and, for whoever tries it with two at once, how it
/// comes out, and saying sorry. What it all means is in <see cref="Courting"/>.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A talk with a heart in it: what comes when she has said what she's saying.</summary>
    sealed class Tender
    {
        public Action? Then;
        /// <summary>The farmer has said one of the lines there were.</summary>
        public Action<int>? Pick;
        /// <summary>Esc, while there's something to say (nothing: it has to be answered).</summary>
        public Action? Back;
    }

    Tender? _tender;
    readonly CourtToast _courtToast = new();

    // The dark between two moments: it comes down, something changes, and it lifts again.
    float _veil, _veilRest;
    Action? _veilThen;
    bool VeilBusy => _veilThen != null || _veilRest > 0;

    void Veil(Action then, float rest = 0.25f)
    {
        _veilThen = then;
        _veilRest = rest;
    }

    void UpdateVeil(float dt)
    {
        if (_veilThen is { } then)
        {
            _veil = Math.Min(1, _veil + dt / 0.45f);
            if (_veil < 1) return;
            _veilThen = null;
            then();
            return;
        }
        if (_veilRest > 0) _veilRest -= dt;
        else _veil = Math.Max(0, _veil - dt / 0.55f);
    }

    // ───────────────────────── What there is to do ─────────────────────────

    /// <summary>Adds what there is to do with one of the four, by how things stand between her and the farmer.</summary>
    void CourtOptions(List<(string Label, TalkChoice Pick)> all, Villager v, int at)
    {
        if (!Courting.IsOne(v)) return;
        bool home = _s.World.IsHome;
        // (She's got nothing to sell at home, and doesn't want to hear about it either.)
        if (home) all.RemoveAll(o => o.Pick is TalkChoice.Buy or TalkChoice.Sell);
        if (v.Bond.Hurt > 0)
        {
            if (!Courting.DoneToday(_s, v, "sorry")) all.Insert(0, ("Say sorry", TalkChoice.Sorry));
            return;
        }
        if (Courting.CanAsk(_s, v)) all.Insert(at++, ("Ask her out", TalkChoice.AskHer));
        if (Courting.Together(v)) all.Insert(at++, ("Us", TalkChoice.Us));
        if (Journeys.Can(_s, v)) all.Insert(at++, ("Go travelling", TalkChoice.Travel));
        if (home && Courting.NextEvening(_s, v) != null) all.Insert(at++, ("Stay a while", TalkChoice.Evening));
        if (Courting.Pastime(_s, v) is { } what && (v.Folk != "vesna" || CanRace(v))) all.Insert(at, (what, TalkChoice.Pastime));
    }

    void StartCourting(Partner p, TalkChoice what)
    {
        switch (what)
        {
            case TalkChoice.AskHer: Carefully(p, () => AskOut(p)); break;
            case TalkChoice.Evening: Carefully(p, () => StayTheEvening(p)); break;
            case TalkChoice.Us: StartTender(p); PutUs(p); break;
            case TalkChoice.Travel: Carefully(p, () => AskToTravel(p)); break;
            case TalkChoice.Sorry: SaySorry(p); break;
            case TalkChoice.Pastime: PassTheTime(p); break;
        }
    }

    Tender StartTender(Partner p)
    {
        var t = new Tender();
        _tender = t;
        _box.Together(FaceOf(MyBust), MyVoice);
        return t;
    }

    /// <summary>That's settled: back to what else there is to do with her.</summary>
    void EndTender(Partner p)
    {
        _tender = null;
        _box.Apart();
        _box.Offers(OptionsFor(p));
        _box.Offer(TalkChoice.Close);
    }

    void UpdateTender(Partner p, Tender t)
    {
        if (VeilBusy) return;
        bool press = In.Confirm || In.InteractPressed || In.LeftPressed;
        if (_box.Uttering)
        {
            if (press || In.Cancel) _box.HurryUp();
            return;
        }
        if (_box.Asking)
        {
            if (In.Cancel && t.Back is { } back)
            {
                Sfx("menu");
                back();
                return;
            }
            int i = _box.Answer(In, n => Sfx(n));
            if (i < 0 || t.Pick is not { } pick) return;
            var line = _box.Sayable[i];
            _box.Utter(line, () => pick(i));
            return;
        }
        if (In.Cancel)
        {
            Sfx("menu");
            _box.SkipAll();
        }
        else if (press)
        {
            if (_box.Next()) Sfx("select", 0.5f);
            else if (t.Then is { } then)
            {
                t.Then = null;
                then();
            }
        }
    }

    /// <summary>Things for the farmer to say, and what comes of each.</summary>
    static TalkBox.Line Says(string text, Mood mood, Subject about, bool leaves = false) => new(text) { Mood = mood, About = about, Leaves = leaves };

    // ───────────────────────── One at a time ─────────────────────────

    /// <summary>
    /// Something with a heart to it. If the farmer is going out with somebody else, that's the moment to think of her:
    /// they're asked, once, and whoever says nothing about it has two people to say sorry to.
    /// </summary>
    void Carefully(Partner p, Action then)
    {
        var v = p.Person;
        if (Courting.Behind(_s, v) is not { } own || Courting.Of(v) is not { } c)
        {
            then();
            return;
        }
        var t = StartTender(p);
        _box.Say(v.Folk switch
        {
            "marigold" => "{shy}Just the two of us? {thinking}You're sure that nobody's waiting for you?",
            "hanne" => "{happy}Just you and me, then? {thinking}Nobody keeping your supper warm somewhere else?",
            "ilse" => "{shy}...Just us? {thinking}You looked over your shoulder just now.",
            _ => "{wink}Just you and me? {thinking}What are you making that face for?",
        });
        _box.Speak(new[]
        {
            Says($"I'm going out with {own.Name}. I'd better not.", Mood.Calm, Subject.Heart),
            Says($"(Don't tell her about {own.Name}.)", Mood.Shy, Subject.Secret),
        });
        t.Back = () => EndTender(p);
        t.Pick = i =>
        {
            if (i == 0)
            {
                _box.Say(Courting.Fill(new[] { c.Loyal }, own.Name, v));
                _s.Befriend(v, 1);
                t.Then = () => EndTender(p);
                return;
            }
            Sfx("heartbeat", 0.6f);
            p.Villager?.Act(Emote.Think, _player.Pos);
            _box.Say(Courting.Fill(c.Taken, own.Name, v));
            t.Then = () => ComesOut(p, own);
        };
    }

    // Seconds left of the clap of thunder when it comes out.
    float _outcry;
    const float OutcryTime = 1.6f;

    /// <summary>She goes and tells the other one. Neither of them wants anything to do with the farmer now.</summary>
    void ComesOut(Partner p, Villager own)
    {
        var v = p.Person;
        var a = p.Villager;
        Courting.FoundOut(_s, v, own);
        EndTalk();
        _outcry = OutcryTime;
        _shake = Math.Max(_shake, 0.35f);
        Sfx("thunderclap", 0.55f);
        if (_walk?.With.Data == own) EndWalk(null);
        foreach (var x in _villagerActors.Where(x => (x.Data == own || x.Data == v) && x.Visible))
        {
            x.Act(Emote.Angry, _player.Pos, 0.2f);
            Parts.Puff(x.Pos - new Vector2(0, 28), 7, 6, Hex(0x4A4260), 22, vary: true);
        }
        if (a is ShopPerson) a.Act(Emote.Angry, _player.Pos, 0.2f);
        _courtToast.Broken(v, own, FaceOf(BustOf(v)), FaceOf(BustOf(own)));
        // In her own room there's only one thing left to do.
        if (_s.World.IsHome)
        {
            _homeClosing = true;
            if (_player.Sitting) _player.StandUp();
            ExitBuilding();
        }
        HandleEvents();
    }

    BustLook BustOf(Villager v) => Portraits.Of(v, _villagerActors.FirstOrDefault(a => a.Data.Id == v.Id)?.Look ?? VillagerDb.LookOf(v));

    // ───────────────────────── Asking her ─────────────────────────

    /// <summary>The question: she takes the farmer to a place of her own for it.</summary>
    void AskOut(Partner p)
    {
        if (p.Villager is not { } a || Courting.Of(p.Person) is not { } c) return;
        var t = StartTender(p);
        PaintChapter(a, c.Asking);
        _box.Utter(Says("There's something I'd like to ask you.", Mood.Shy, Subject.Heart), () =>
        {
            _box.Say(Told(c.Asking.Ask.Split('|'), p.Person));
            t.Then = () =>
            {
                _tender = null;
                _box.Apart();
                StartChapter(a, c.Asking);
            };
        });
    }

    /// <summary>And that was a yes.</summary>
    void NowTogether(Villager v)
    {
        Courting.Begin(_s, v);
        _courtToast.Together(v, FaceOf(MyBust), FaceOf(BustOf(v)));
        _courtNews = 0.6f;
    }

    static bool IsAsking(HeartScene c) => Courting.All.Any(x => x.Asking.Id == c.Id);

    // ───────────────────────── The two of them ─────────────────────────

    /// <summary>What there is to do for two who are going out.</summary>
    void PutUs(Partner p)
    {
        if (_tender is not { } t) return;
        var v = p.Person;
        bool walking = _walk?.With.Data == v;
        var lines = new List<(TalkBox.Line Line, Action Do)>
        {
            (Says("(Hold her for a while.)", Mood.Happy, Subject.Heart), () => Hold(p, false)),
            (Says("(Give her a kiss.)", Mood.Shy, Subject.Heart), () => Hold(p, true)),
        };
        if (walking) lines.Add((Says("That's far enough for today.", Mood.Calm, Subject.Place), () => WalkNoFurther(p)));
        else if (CanWalk(v)) lines.Add((Says("Come for a walk with me!", Mood.Happy, Subject.Place), () => AskForAWalk(p)));
        // (When they can go, it has a place of its own beside "Us"; when they can't, she says why.)
        if (!Journeys.Can(_s, v)) lines.Add((Says("Shall we go away for a day?", Mood.Happy, Subject.Place), () => AskToTravel(p)));
        lines.Add((Says("I think we should part.", Mood.Sad, Subject.Talk), () => AskToPart(p)));
        lines.Add((Says("That's all for now.", Mood.Happy, Subject.Talk, leaves: true), () => EndTender(p)));
        int days = Courting.DaysTogether(_s, v);
        _box.Speak(lines.Select(l => l.Line), days == 0 ? "Together since today" : days == 1 ? "Together for a day" : $"Together for {days} days");
        t.Back = () => EndTender(p);
        t.Pick = i => lines[i].Do();
    }

    /// <summary>A hug, or a kiss on the cheek.</summary>
    void Hold(Partner p, bool kiss)
    {
        var v = p.Person;
        bool first = !Courting.DoneToday(_s, v, kiss ? "kiss" : "hug");
        string said = Courting.Hug(_s, v, _rng, kiss);
        if (p.Villager is { Sitting: false } a && !_player.Sitting) _hold = new Holding(a, a.Pos);
        Parts.Hearts(p.Face() - new Vector2(0, 6), kiss ? 7 : 5);
        Sfx("heartup", first ? 0.45f : 0.25f);
        _box.Say(said);
        PutUs(p);
        HandleEvents();
    }

    /// <summary>The two of them in each other's arms: she steps close, and back again when they've let go.</summary>
    sealed class Holding(VillagerActor with, Vector2 from)
    {
        public readonly VillagerActor With = with;
        public readonly Vector2 From = from;
        public float T;
    }

    Holding? _hold;
    const float HoldTime = 2.6f;

    void UpdateHold(float dt)
    {
        if (_hold is not { } h) return;
        h.T += dt;
        float side = h.From.X < _player.Pos.X ? -1 : 1;
        var close = _player.Pos + new Vector2(side * 6, 0.4f);
        float k = h.T < 0.35f ? h.T / 0.35f : h.T > HoldTime - 0.35f ? (HoldTime - h.T) / 0.35f : 1;
        h.With.Pos = Vector2.Lerp(h.From, close, Smooth(Math.Clamp(k, 0, 1)));
        _player.FaceToward(h.With.Pos - new Vector2(0, 8));
        if (h.T < HoldTime) return;
        h.With.Pos = h.From;
        _hold = null;
    }

    void AskToPart(Partner p)
    {
        if (_tender is not { } t || Courting.Of(p.Person) is not { } c) return;
        var v = p.Person;
        _box.Say("{surprised}... {sad}You mean that?");
        _box.Speak(new[] { Says("Yes. I'm sorry.", Mood.Sad, Subject.Talk), Says("No! I don't know why I said it.", Mood.Surprised, Subject.Heart) });
        t.Back = null;
        t.Pick = i =>
        {
            if (i == 1)
            {
                _box.Say("{calm}... {shy}Don't do that to me. {calm}Come here.");
                PutUs(p);
                return;
            }
            _box.Say(Told(c.Parting, v));
            t.Then = () =>
            {
                if (_walk?.With.Data == v) EndWalk(null);
                Courting.Part(_s, v);
                EndTalk();
                _courtToast.Parted(v, FaceOf(MyBust), FaceOf(BustOf(v)));
                _courtNews = 0.4f;
                p.Villager?.Act(Emote.Cry, _player.Pos, 0.3f);
                HandleEvents();
            };
        };
    }

    // ───────────────────────── Saying sorry ─────────────────────────

    void SaySorry(Partner p)
    {
        var v = p.Person;
        if (Courting.Of(v) is not { } c) return;
        var t = StartTender(p);
        _box.Say("{cross}...{sad}Well?");
        _box.Speak(c.Sorry.Select(r => Says(r.Label, FaceFor(r.Label, Mood.Sad), Subject.Heart)).Append(Says("Never mind.", Mood.Sad, Subject.Talk, leaves: true)));
        t.Back = () => EndTender(p);
        t.Pick = i =>
        {
            if (i >= c.Sorry.Length || Courting.SaySorry(_s, v, i) is not { } answer)
            {
                EndTender(p);
                return;
            }
            _box.Say(answer);
            // (Something helped, or it made it worse: a puff off the cloud, or a grumble in it.)
            if (c.Sorry[i].Points >= 10)
            {
                Parts.Puff(p.Face() - new Vector2(0, 26), 6, 6, Hex(0xAAB4C4), 16, vary: true);
                Sfx("heartup", 0.2f);
            }
            else
            {
                Sfx("grumble", 0.4f);
                p.Villager?.Act(Emote.Angry, _player.Pos);
            }
            t.Then = () => EndTender(p);
        };
    }

    // ───────────────────────── An evening at hers ─────────────────────────

    void StayTheEvening(Partner p)
    {
        var v = p.Person;
        if (Courting.Of(v) is not { } c || Courting.NextEvening(_s, v) is not { } evening || _homeLife.Her == null)
        {
            _tender = null;
            _box.Apart();
            return;
        }
        var t = StartTender(p);
        t.Back = null;
        _box.Utter(Says("Could I stay for a while?", Mood.Happy, Subject.Heart), () =>
        {
            _box.Say(Told(new[] { c.Stay }, v));
            t.Then = () => Veil(() =>
            {
                // At the table, the two of them, with the lamp lit.
                var (mine, hers) = _homeLife.Chairs(_player.Pos);
                if (_player.Sitting) _player.StandUp();
                _player.PlaceAt(mine.X, mine.Y, mine.Dir);
                SitInShop(new Point(mine.X, mine.Y));
                _homeLife.SitDown(hers);
                SnapCamera();
                _box.Say(Told(evening.Say, v));
                _box.Speak(evening.Replies.Select(r => Says(r.Label, FaceFor(r.Label, Mood.Happy), Subject.Heart)));
                t.Pick = i =>
                {
                    var reply = evening.Replies[i];
                    if (reply.Points >= 5)
                    {
                        Parts.Hearts(p.Face() - new Vector2(0, 6), 4);
                        Sfx("heartup", 0.3f);
                    }
                    _box.Say(Told(reply.Answer.Concat(evening.End).ToArray(), v));
                    t.Then = () => Veil(() =>
                    {
                        Courting.FinishEvening(_s, v, evening, i, _ev);
                        _s.Clock.Minutes = Math.Min(_s.Clock.Minutes + 90, Math.Max(_s.Clock.Minutes, 24 * 60 + 30));
                        _box.Say(GameClock.FormatTime(_s.Clock.Minutes) is var time && _s.Clock.Minutes >= 22 * 60
                            ? $"{{surprised}}Is it {time} already? {{happy}}Where does it go?" : $"{{calm}}{time}. {{happy}}That was nice. Wasn't it?");
                        EndTender(p);
                        HandleEvents();
                    });
                };
            });
        });
    }

    string[] Told(IEnumerable<string> lines, Villager v) => lines.Select(l => Talks.Fill(_s, v, l)).ToArray();

    // ───────────────────────── What only she likes to do ─────────────────────────

    void PassTheTime(Partner p)
    {
        var v = p.Person;
        var t = StartTender(p);
        t.Back = null;
        switch (v.Folk)
        {
            case "vesna":
                _box.Utter(Says("Race you!", Mood.Happy, Subject.Joke), () =>
                {
                    _box.Say(Courting.RaceStart(_rng));
                    t.Then = () =>
                    {
                        EndTalk();
                        if (p.Villager is { } a) StartRace(a);
                    };
                });
                break;
            case "ilse":
                _box.Utter(Says("(Say nothing.)", Mood.Calm, Subject.Sky), () =>
                {
                    _box.Say(Courting.PassTime(_s, v, _rng) ?? "{calm}...");
                    t.Then = () => EndTender(p);
                    HandleEvents();
                });
                break;
            default:
                _box.Utter(Says("Let me help you wash up.", Mood.Happy, Subject.Food), () =>
                {
                    _box.Say("{happy}Sleeves up, then!");
                    t.Then = () =>
                    {
                        Sfx("splash", 0.4f);
                        Veil(() =>
                        {
                            Sfx("splash", 0.3f);
                            _box.Say(Courting.PassTime(_s, v, _rng) ?? "{happy}All done!");
                            t.Then = () => EndTender(p);
                            HandleEvents();
                        }, 0.8f);
                    };
                });
                break;
        }
    }

    // ───────────────────────── News, and the weather over her head ─────────────────────────

    /// <summary>Seconds until the next piece of news may come down.</summary>
    float _courtNews;
    /// <summary>Who was still hurt a moment ago.</summary>
    readonly HashSet<int> _wereHurt = new();

    void UpdateCourting(float dt)
    {
        UpdateHold(dt);
        UpdatePost(dt);
        _outcry = Math.Max(0, _outcry - dt);
        while (_s.CourtSteps.Count > 0)
        {
            var (who, step) = _s.CourtSteps.Dequeue();
            _courtToast.Step(who, step, FaceOf(BustOf(who)));
        }
        foreach (var v in _s.Villagers)
        {
            if (!Courting.IsOne(v)) continue;
            if (v.Bond.Hurt > 0) _wereHurt.Add(v.Id);
            else if (_wereHurt.Remove(v.Id)) _courtToast.Mended(v, FaceOf(BustOf(v)));
        }
    }

    void UpdateCourtToast(float dt)
    {
        if (!HeartToastShows || Conversing || _enterFade > 0 || _fade > 0 || _veil > 0) return;   // (it doesn't hang over a talk: it waits)
        _courtNews -= dt;
        _courtToast.Update(dt, _courtNews <= 0 && _mode != Mode.Dialogue && !_heartToast.Busy && !_levelUp.Busy && !_shopNews.Busy && _placeTitle.Shown == null);
        if (_courtToast.Sound is { } sound) Sfx(sound, 0.55f);
        if (_courtToast.Busy) _courtNews = 0.5f;
    }

    /// <summary>It has come out: for a moment there's nothing but that.</summary>
    void DrawOutcry(SpriteBatch sb, int vw, int vh)
    {
        if (_outcry <= 0) return;
        float t = OutcryTime - _outcry;
        sb.Fill(new Rectangle(0, 0, vw, vh), Hex(0x14101E) * (0.62f * Smooth(Math.Clamp(_outcry / 1.1f, 0, 1))));
        // (Two short strokes of lightning, and not a white screen.)
        if (t is < 0.07f or > 0.15f and < 0.24f) sb.Fill(new Rectangle(0, 0, vw, vh), Hex(0xC8C4F0) * 0.45f);
    }
}
