using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// Talking to people, all of them the same way: the camera closes in on whoever it is, every time, black bars slide
/// in, and they talk in the box at the bottom, with their face alive in its frame. The first time the farmer meets
/// somebody who matters (Baba Yaga by her cauldron, Bruno at his stall, each merchant of the road, every shopkeeper)
/// they say who they are, and the game holds still for it. (Bosses get theirs in their entrance.) "Talk" makes it a
/// talk between two: the farmer's own face comes in at the right, with what there is to say beside it.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Somebody to talk to: who they are, where their face is, and what there is to do with them.</summary>
    sealed class Partner
    {
        public required Speaker Who { get; init; }
        /// <summary>Who that is: they remember what's been talked about, and how good a friend the farmer is.</summary>
        public required Villager Person { get; init; }
        /// <summary>Their face, in world pixels: the camera closes in on it.</summary>
        public required Func<Vector2> Face { get; init; }
        /// <summary>Back from the goods: a parting word, whether or not anything changed hands.</summary>
        public required Func<bool, string> Parting { get; init; }
        public required (string Label, TalkChoice Pick)[] Options { get; init; }
        /// <summary>Opens their shop, to buy or to sell.</summary>
        public Action<bool>? Shop { get; init; }
        /// <summary>Keeps them turned to the farmer, and moving, while they talk.</summary>
        public Action<float>? Animate { get; init; }
        /// <summary>The villager they are, if they are one.</summary>
        public VillagerActor? Villager { get; init; }
    }

    readonly TalkBox _box = new();
    Partner? _with;
    /// <summary>What they're talking about, once the farmer has something to say too.</summary>
    Conversation? _talk;
    /// <summary>How far the box is up: it slides in after the camera, and away as the camera draws back.</summary>
    float _boxShow;

    /// <summary>The game holds still while somebody says who they are, or for a boss's entrance and its fall: monsters, their shots and wild beasts wait, and nothing can hurt the farmer.</summary>
    bool Frozen => _mode is Mode.Cutscene or Mode.BossIntro or Mode.BossFall or Mode.Heart;

    /// <summary>
    /// Starts talking to somebody. The first time (by key, and if they have an introduction to give) they say who they
    /// are; with cutscenes off in Settings, and every time after, it's just a word of greeting.
    /// </summary>
    void Converse(Partner p, string key, Func<string[]>? hello, Func<string> greeting)
    {
        _with = p;
        _talking = p.Villager;
        _talk = null;
        _tender = null;
        DropAsk();
        _box.Open(p.Who, OptionsFor(p));
        PrepaintMe();
        var at = p.Face();
        if (_player.Sitting) _player.TurnInSeat(at);
        else _player.FaceTile(new Point((int)MathF.Floor(at.X / 16), (int)MathF.Floor((at.Y + 14) / 16)));
        _eventOrigin = at - new Vector2(0, 8);
        string counter = "met:" + key;
        if (hello != null && Settings.Current.Cutscenes && _s.Counter(counter) == 0)
        {
            _s.Bump(counter);
            _box.Say(hello());
            _mode = Mode.Cutscene;
        }
        else
        {
            _box.Say(greeting());
            _mode = Mode.Villager;
        }
        Sfx("open", 0.35f);
        HandleEvents();
    }

    void UpdateTalk(float dt)
    {
        Idle(dt);
        if (_with is not { } p)
        {
            _mode = Mode.Playing;
            return;
        }
        bool scene = _mode == Mode.Cutscene;
        if (!scene) _s.Clock.Advance(dt * 0.25f); // time runs slowly while you chat
        p.Animate?.Invoke(dt);
        // The words start as the camera settles.
        _box.Hold = _close < 0.55f && TalkClose || _boxShow < 0.8f;
        var before = _box.Mood;
        int page = _box.PageNumber;
        _box.Update(dt, pitch => _g.Audio.PlayAt($"babble{_rng.Next(5)}", 0.3f, pitch));
        if (_box.Mood != before || _box.PageNumber != page)
        {
            Gesture(p, _box.Mood);
            if (_box.TwoOfUs && !_box.Uttering) _box.Listen(_box.Mood);
        }

        if (scene && _box.Finished) _mode = Mode.Villager;
        if (_ask is { } ask)
        {
            UpdateAsk(p, ask, dt);
            return;
        }
        if (_talk is { } talk)
        {
            UpdateTopics(p, talk);
            return;
        }
        if (_tender is { } tender)
        {
            UpdateTender(p, tender);
            return;
        }
        if (In.Cancel)
        {
            Sfx("menu");
            if (scene) _box.SkipAll();
            else EndTalk();
            return;
        }
        bool press = In.Confirm || In.InteractPressed || In.LeftPressed;
        if (press && _box.Next())
        {
            Sfx("select", 0.5f);
            return;
        }
        if (!scene) Choose(p, _box.Choose(In, n => Sfx(n)));
    }

    /// <summary>One of the things there is to do with them.</summary>
    void Choose(Partner p, TalkChoice what)
    {
        switch (what)
        {
            case TalkChoice.Chat:
                StartTopics(p);
                break;
            case TalkChoice.Buy:
            case TalkChoice.Sell:
                p.Shop?.Invoke(what == TalkChoice.Sell);
                break;
            case TalkChoice.Land:
                StartLand();
                break;
            case TalkChoice.Song:
                TeachSong(p);
                break;
            case TalkChoice.Works:
                EndTalk();
                OpenWorks();
                return;
            case TalkChoice.Give:
                OfferGift(p);
                break;
            case TalkChoice.Along or TalkChoice.Visit or TalkChoice.Lesson when p.Villager is { } friend && Bonds.Due(friend.Data) is { } chapter:
                // (With a heart to it, it's worth a thought whether there's somebody else.)
                if (what == TalkChoice.Along) Carefully(p, () => StartChapter(friend, chapter));
                else StartChapter(friend, chapter);
                break;
            case TalkChoice.AskHer or TalkChoice.Us or TalkChoice.Evening or TalkChoice.Sorry or TalkChoice.Pastime or TalkChoice.Travel:
                StartCourting(p, what);
                break;
            case TalkChoice.Quest or TalkChoice.Asked or TalkChoice.Done or TalkChoice.Errand:
                StartQuest(p, what);
                break;
            case TalkChoice.Close:
                EndTalk();
                break;
        }
        HandleEvents();
    }

    void EndTalk()
    {
        // A picture painted for a chapter they didn't say yes to: it'll be painted again.
        if (_chapter == null) _chapterPic.Drop();
        _mode = Mode.Playing;
        _with = null;
        _talking = null;
        _talk = null;
        _tender = null;
        DropAsk();
        _box.Apart();
        _player.TurnInSeat(null);
    }

    // ───────────────────────── Talking about things ─────────────────────────

    /// <summary>The farmer's own portrait, in what they're wearing now.</summary>
    BustLook MyBust => new("farmer", _s.Look, BustScene.Adventurer);

    /// <summary>How the farmer's voice sounds: by their build, and a little by their name.</summary>
    float MyVoice => (_s.Look.Female ? 0.17f : -0.06f) + (_s.FarmerName.Aggregate(5, (h, c) => unchecked(h * 31 + c)) & 0x7fffffff) % 5 * 0.025f - 0.05f;

    /// <summary>The faces the farmer makes in a talk, painted on other cores while the two are still saying hello.</summary>
    void PrepaintMe()
    {
        var me = MyBust;
        foreach (var mood in new[] { Mood.Calm, Mood.Happy, Mood.Thinking, Mood.Laugh, Mood.Surprised, Mood.Shy, Mood.Wink, Mood.Sad }) Prepaint.Bust(me, mood);
    }

    /// <summary>"Talk": the farmer's face comes in, with what there is to say beside it.</summary>
    void StartTopics(Partner p)
    {
        // (Not a word, while it's this bad.)
        if (Courting.Refuses(p.Person) && Courting.Of(p.Person) is { } hers)
        {
            _box.Say(hers.Refuses);
            p.Villager?.Act(Emote.Angry, _player.Pos);
            return;
        }
        _talk = new Conversation(_s, p.Person, _rng);
        _box.Together(FaceOf(MyBust), MyVoice);
        PutLines();
    }

    /// <summary>And that's all for now: back to what else there is to do with them.</summary>
    void EndTopics()
    {
        _talk = null;
        _box.Apart();
        _box.Offer(TalkChoice.Close);
    }

    /// <summary>What there is to say just now: an answer, if they've asked something, or things to ask and tell them.</summary>
    void PutLines()
    {
        if (_talk is not { } talk || _with is not { } p) return;
        if (talk.Asked is { Back: { } back })
        {
            _box.Speak(back.Select(r => new TalkBox.Line(r.Label) { Mood = FaceFor(r.Label, Mood.Calm) }));
            return;
        }
        var lines = talk.Lines.Select(t => new TalkBox.Line(Talks.Fill(_s, p.Person, t.Say))
        {
            About = t.About, New = talk.IsNew(t), Old = !talk.IsNew(t) && !t.Always,
            Mood = FaceFor(t.Say, t.About switch
            {
                Subject.Joke or Subject.Food or Subject.Farm or Subject.Talk => Mood.Happy,
                Subject.Secret => Mood.Wink,
                Subject.Heart => Mood.Shy,
                Subject.Sky or Subject.People or Subject.Ask => Mood.Thinking,
                _ => Mood.Calm,
            }),
        }).Append(new TalkBox.Line("That's all for now.") { Leaves = true, Mood = Mood.Happy });
        var (heard, all) = Conversation.Known(p.Person);
        int fresh = talk.NewToday;
        _box.Speak(lines, $"{heard} of {all} heard", fresh, fresh > 0 ? $"{fresh} new today" : talk.Later);
    }

    /// <summary>The face that goes with a line, from how it's written.</summary>
    static Mood FaceFor(string line, Mood otherwise) =>
        line.StartsWith('(') ? line.Contains("augh") ? Mood.Laugh : Mood.Happy
        : line.EndsWith('!') ? Mood.Happy
        : line.Contains("...") ? Mood.Shy
        : otherwise == Mood.Calm && line.EndsWith('?') ? Mood.Thinking
        : otherwise;

    void UpdateTopics(Partner p, Conversation talk)
    {
        bool press = In.Confirm || In.InteractPressed || In.LeftPressed;
        if (_box.Uttering)
        {
            // (The farmer's own words needn't be heard out.)
            if (press || In.Cancel) _box.HurryUp();
            return;
        }
        if (_box.Asking)
        {
            if (In.Cancel)
            {
                Sfx("menu");
                if (talk.Asked == null)
                {
                    EndTopics();
                    return;
                }
                talk.Shrug();
                _box.Say(_rng.Next(3) switch { 0 => "{calm}Never mind. {happy}It'll keep.", 1 => "{thinking}Think about it. {happy}I'll ask you again.", _ => "{calm}No? Well. {happy}Some other time." });
                PutLines();
                return;
            }
            int i = _box.Answer(In, n => Sfx(n));
            if (i >= 0) SayTo(p, talk, i);
            return;
        }
        if (In.Cancel)
        {
            Sfx("menu");
            _box.SkipAll();
        }
        else if (press && _box.Next()) Sfx("select", 0.5f);
    }

    /// <summary>The farmer says one of the lines there are, and is answered.</summary>
    void SayTo(Partner p, Conversation talk, int i)
    {
        var line = _box.Sayable[i];
        if (line.Leaves)
        {
            EndTopics();
            return;
        }
        if (talk.Asked != null) _box.Utter(line, () => Hear(p, talk.Reply(i, _ev)));
        else
        {
            var topic = talk.Lines[i];
            _box.Utter(line, () => Hear(p, talk.Say(topic, _ev)));
        }
    }

    /// <summary>What they say to it, with everything else about them that says it too.</summary>
    void Hear(Partner p, Heard h)
    {
        _box.Say(h.Lines);
        PutLines();
        if (h.Points > 0)
        {
            Parts.Fondness(p.Face() - new Vector2(0, 6), Math.Min(5, h.Points), Bonds.CanLove(p.Person));
            if (h.Points >= 3)
            {
                Sfx("heartup", 0.25f);
                p.Villager?.Act(Emote.Happy, _player.Pos);
            }
        }
        else if (h.Points < 0)
        {
            Sfx("error", 0.3f);
            p.Villager?.Act(Emote.Shrug, _player.Pos);
        }
        if (h.Gift is { } gift)
        {
            _view.Fx.ItemPop(p.Face() - new Vector2(0, 8), gift);
            Sfx("unwrap", 0.6f);
        }
        HandleEvents();
    }

    /// <summary>Back from their goods to the person, who has something to say about it.</summary>
    void BackFromShop(bool traded)
    {
        if (_with is not { } p)
        {
            _mode = Mode.Playing;
            return;
        }
        _box.Say(p.Parting(traded));
        _box.Offer(TalkChoice.Close);
        _mode = Mode.Villager;
    }

    /// <summary>What they say goes into their hands as well: a wave, a shrug, laughter.</summary>
    void Gesture(Partner p, Mood mood)
    {
        if (p.Villager is not { } a) return;
        if (a.Acting != Emote.None) return;
        var e = mood switch
        {
            Mood.Laugh => Emote.Laugh,
            Mood.Thinking when _rng.NextDouble() < 0.5 => Emote.Think,
            Mood.Surprised when _rng.NextDouble() < 0.5 => Emote.Shrug,
            Mood.Happy when _rng.NextDouble() < 0.35 => Emote.Clap,
            Mood.Cross when _rng.NextDouble() < 0.6 => Emote.Angry,
            _ => Emote.None,
        };
        if (e != Emote.None) a.Act(e, _player.Pos);
    }

    /// <summary>The mood of what they're saying, floating over the head of whoever it is, out in the world.</summary>
    void DrawTalkMood(SpriteBatch sb, Vector2 cam)
    {
        if (_mode is not (Mode.Cutscene or Mode.Villager) || _with is not { } p) return;
        var head = p.Face() - cam - new Vector2(0, 8);
        if (p.Person.Bond.Hurt > 0)
        {
            StormCloud.Draw(sb, p.Face() - cam + new Vector2(0, 27), p.Person.Bond.Hurt, _g.Time, p.Person.Id);
            return;
        }
        if (p.Villager is not { Acting: not Emote.None }) Emotes.DrawMood(sb, _box.Mood, _box.MoodT, new Vector2(MathF.Round(head.X), MathF.Round(head.Y)));
    }

    // ───────────────────────── The close-up ─────────────────────────

    float _close;           // 0 the ordinary view, 1 right up close
    Vector2 _closeFace;     // whose face it's on, in world pixels
    Vector2 _closeTo;       // and where in the view that face is brought to
    float _bars;            // the black bars, top and bottom

    /// <summary>The camera closes in for every talk, unless that's turned off in Settings.</summary>
    static bool TalkClose => Settings.Current.TalkCloseUp;

    bool Conversing => _mode is Mode.Cutscene or Mode.Villager;

    void UpdateCloseUp(float dt)
    {
        bool chapter = _chapter is { Step: not (ChapterStep.Dark or ChapterStep.Over) };
        bool song = _with == null && SongScene;
        bool want = song || _with != null && TalkClose && (Conversing || _mode is Mode.Shop or Mode.Gift || _mode == Mode.Heart);
        if (song)
        {
            _closeFace = _player.Pos - new Vector2(0, 14);
            _closeTo = new Vector2(HighmeadowGame.ViewW / 2f, HighmeadowGame.ViewH * 0.59f);
        }
        else if (want)
        {
            _closeFace = _with!.Face();
            var to = CloseUpSpot();
            _closeTo = _close <= 0 ? to : Vector2.Lerp(_closeTo, to, 1 - MathF.Exp(-dt * 8));
        }
        _close = Math.Clamp(_close + (want ? dt / 0.62f : -dt / 0.45f), 0, 1);
        _bars = Math.Clamp(_bars + (want && Conversing || song || chapter ? dt / 0.5f : -dt / 0.3f), 0, 1);
        bool talk = Conversing || _chapter is { Step: ChapterStep.Tell or ChapterStep.Answer };
        _boxShow = Math.Clamp(_boxShow + (_with != null && talk ? dt / 0.34f : -dt / 0.2f), 0, 1);
    }

    static float Smooth(float k) => k * k * (3 - 2 * k);

    static int BarH(int vh) => (int)MathF.Round(vh * 0.085f);

    /// <summary>
    /// Where in the view the face belongs: the two of them together in the middle of the room over the talk box
    /// (or just the face, if they stand too far apart), or beside the shop's shelves.
    /// </summary>
    Vector2 CloseUpSpot()
    {
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        if (_mode is Mode.Shop or Mode.Gift) return new Vector2(Math.Max(40, (_mode == Mode.Gift ? GiftTray.LeftEdge : ShopMenu.LeftEdge) / 2f), vh * 0.44f);
        float top = BarH(vh), bottom = TalkBox.BoxFor(vw, vh).Y, z = CloseZoom * RoomZoom;
        var me = _player.Pos;
        // From the top of the higher hat to the lower pair of boots.
        float high = Math.Min(_closeFace.Y - 16, me.Y - 30), low = Math.Max(_closeFace.Y + 24, me.Y + 7);
        float spare = bottom - top - (low - high) * z;
        float y = spare >= 0
            ? top + spare / 2 + (_closeFace.Y - high) * z
            : Math.Max(top + 18 * z, bottom - (low - _closeFace.Y) * z);
        float aside = Math.Clamp((_closeFace.X - me.X) / 2 * z, -vw * 0.16f, vw * 0.16f);
        // (With things to say at the right, the two of them stand at the left.)
        return new Vector2(vw * (_box.TwoOfUs ? 0.25f : 0.5f) + aside, Math.Min(y, bottom - 14 * z));
    }

    /// <summary>How many times bigger the world gets, so that somebody fills the picture on any size of screen.</summary>
    float CloseZoom
    {
        get
        {
            int whole = Math.Clamp((int)MathF.Round(HighmeadowGame.ViewH / 135f), 2, 4);
            return Math.Max(whole, RoomZoom + 1) / (float)RoomZoom;
        }
    }

    /// <summary>Hands the close-up to the picture: how big, about whose face, and where that face goes.</summary>
    void SetCloseUp(Vector2 cam)
    {
        if (_close <= 0) return;
        float k = Smooth(_close), z = 1 + (CloseZoom - 1) * k;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        var at = (_closeFace - cam) * RoomZoom;
        var to = Vector2.Lerp(at, _closeTo, k);
        // Never so far over that the edge of the picture comes into view.
        to.X = Math.Clamp(to.X, Math.Min(vw - (vw - at.X) * z, at.X * z), Math.Max(vw - (vw - at.X) * z, at.X * z));
        to.Y = Math.Clamp(to.Y, Math.Min(vh - (vh - at.Y) * z, at.Y * z), Math.Max(vh - (vh - at.Y) * z, at.Y * z));
        WorldShader.CloseUp(z, at, to);
    }

    void DrawTalk(SpriteBatch sb, int vw, int vh)
    {
        if (_bars > 0 && !InChapterPicture)
        {
            int bar = (int)MathF.Round(BarH(vh) * Smooth(_bars));
            sb.Fill(new Rectangle(0, 0, vw, bar), Color.Black);
            sb.Fill(new Rectangle(0, vh - bar, vw, bar), Color.Black);
        }
        if (_boxShow > 0) _box.Draw(sb, vw, vh, _boxShow, _mode is Mode.Cutscene or Mode.Heart);
        DrawAsk(sb, vw, vh);
    }

    // ───────────────────────── Who they are ─────────────────────────

    static readonly (string, TalkChoice)[] KeeperOptions =
        { ("Browse", TalkChoice.Buy), ("Talk", TalkChoice.Chat), ("Give", TalkChoice.Give), ("Bye", TalkChoice.Close) };
    static readonly (string, TalkChoice)[] MerchantOptions =
        { ("Browse", TalkChoice.Buy), ("Talk", TalkChoice.Chat), ("Bye", TalkChoice.Close) };

    readonly Dictionary<string, LiveFace> _faces = new();

    /// <summary>Somebody's face: the same one each time, so it doesn't start over with every word.</summary>
    LiveFace FaceOf(BustLook b)
    {
        if (_faces.TryGetValue(b.SheetKey, out var have)) return have;
        if (_faces.Count > 40) _faces.Clear();
        return _faces[b.SheetKey] = new LiveFace(b);
    }

    void TalkToBruno()
    {
        var stall = _s.World.FindBuilding(BuildingKind.Stall);
        var face = stall == null ? _player.Pos - new Vector2(0, 40) : new Vector2(stall.X * World.Tile + 24, (stall.Y + stall.H) * World.Tile - 30);
        var bruno = _s.Somebody("bruno")!;
        Converse(new Partner
        {
            Who = new Speaker { Name = "Bruno", Title = ShopGrowth.Rank(bruno) == 1 ? "the seed seller" : "the " + ShopGrowth.TitleOf(bruno, "").ToLowerInvariant(), Voice = Keepers.BrunoVoice, Face = FaceOf(Portraits.Bruno), Hearts = () => bruno.Hearts },
            Person = bruno,
            Face = () => face,
            Parting = traded => Keepers.BrunoBye(traded, _rng),
            Options = KeeperOptions,
            Shop = _ => OpenShop(null),
        }, "bruno", () => FirstWords(bruno, Keepers.BrunoHello), () => Greeting(bruno, () => _s.TalkTo(bruno, _ev)));
    }

    /// <summary>Somebody says who they are, which counts as the day's first word with them.</summary>
    string[] FirstWords(Villager v, string[] lines)
    {
        int before = _ev.Count;
        string said = _s.TalkTo(v, _ev);
        // (A friend from before they kept a shop may have something for you.)
        return _ev.Skip(before).Any(e => e.Kind == Fx.Pickup) ? lines.Append(said).ToArray() : lines;
    }

    void TalkToWitch(WitchActor w)
    {
        bool night = _s.Clock.Minutes >= 20 * 60 || _s.Clock.Minutes < 5 * 60;
        var yaga = _s.Somebody("witch")!;
        Converse(new Partner
        {
            Who = new Speaker { Name = WitchHut.Witch, Title = ShopGrowth.Rank(yaga) == 1 ? "the witch of the marsh" : "the " + ShopGrowth.TitleOf(yaga, "").ToLowerInvariant(), Voice = Keepers.WitchVoice, Face = FaceOf(Portraits.Witch), Hearts = () => yaga.Hearts },
            Person = yaga,
            Face = () => w.Pos - new Vector2(0, 18),
            Parting = traded => Keepers.WitchBye(traded, _rng),
            Options = KeeperOptions,
            Shop = _ => OpenWitchShop(),
            Animate = dt => w.Update(dt, _player.Pos),
        }, "witch", () => FirstWords(yaga, Keepers.WitchHello(night)), () => Greeting(yaga, () => _s.TalkTo(yaga, _ev)));
    }

    void TalkToMerchant(MerchantActor m)
    {
        if (_s.Merchant is not { } visit || _s.Driver is not { } driver) return;
        Converse(new Partner
        {
            Who = new Speaker { Name = m.Name, Title = "a travelling merchant", Voice = Keepers.MerchantVoice(visit), Face = FaceOf(Portraits.Merchant(visit)) },
            Person = driver,
            Face = () => m.KeeperPos - new Vector2(0, 18),
            Parting = traded => Keepers.MerchantBye(traded, _rng),
            Options = MerchantOptions,
            Shop = _ => OpenShop(m),
        }, "merchant:" + m.Name, () => Keepers.MerchantHello(visit), () => Keepers.MerchantAgain(visit, _rng));
    }

    /// <summary>A villager, in the street or in a shop.</summary>
    void TalkTo(VillagerActor a)
    {
        var v = a.Data;
        a.Hush();
        a.Chat(_player.Pos);
        // A chapter of the story waiting to be had: they ask the farmer along, and its picture is painted meanwhile.
        var chapter = Bonds.Due(v);
        if (chapter != null) PaintChapter(a, chapter);
        var options = new List<(string, TalkChoice)>();
        // (The heart is only for those the farmer can fall in love with; friends and teachers ask in their own way.)
        if (chapter != null) options.Add((chapter.Yes, Bonds.Of(v) is { Love: true } ? TalkChoice.Along : chapter.Lesson ? TalkChoice.Lesson : TalkChoice.Visit));
        options.Add(("Talk", TalkChoice.Chat));
        if (!v.Passing) options.Add(("Give", TalkChoice.Give));
        if (VillagerDb.Stock(v, _s.Clock.Season).Count > 0) options.Add(("Buy", TalkChoice.Buy));
        if (v.Buys) options.Add(("Sell", TalkChoice.Sell));
        if (v.Role == VillagerRole.Elder) options.Add(("Buy land", TalkChoice.Land));
        if (v.Folk == "aldous" && VillageWorks.Open(_s)) options.Add(("For the village", TalkChoice.Works));
        options.Add(("Bye", TalkChoice.Close));
        bool introduces = v.KeepsShop || v.KeepsStand;
        Converse(new Partner
        {
            Who = new Speaker
            {
                Name = v.Name, Title = $"{v.Title} {(v.Passing ? "from" : "of")} {v.Village}", Voice = v.Voice,
                Face = FaceOf(Portraits.Of(v, a.Look)), Hearts = v.Passing ? null : () => v.Hearts, Love = Bonds.CanLove(v),
            },
            Person = v,
            Face = () => a.Pos - new Vector2(0, 18),
            Parting = traded => Keepers.ShopBye(traded, _rng),
            Options = options.ToArray(),
            Shop = selling =>
            {
                if (selling && VillagerDb.WouldBuy(v, _s.Inventory).Count == 0)
                {
                    _box.Say(Keepers.NothingForMe(v.Role));
                    return;
                }
                _shop.OpenVillager(_s, v, FaceOf(Portraits.Of(v, a.Look)), selling);
                _mode = Mode.Shop;
            },
            Animate = _ => a.Chat(_player.Pos), // they keep facing you while you talk
            Villager = a,
        }, "v" + v.Id, introduces ? () => Introduction(v) : null, () =>
        {
            string hello = Greeting(v, () => SaysTo(a));
            return chapter == null ? hello : chapter.Ask.Replace("{village}", v.Village);
        });
        // Waving hello, if they've a hand free.
        if (!introduces || _mode == Mode.Cutscene) a.Act(Emote.Wave, _player.Pos, 0.3f);
    }

    /// <summary>How a shopkeeper introduces themselves (which counts as the day's first chat, too).</summary>
    string[] Introduction(Villager v)
    {
        string bakes = "Out of the oven this morning: " + string.Join(", ", VillagerDb.TodaysBakes(v, _s.Clock.Season, _s.Clock.TotalDays)
            .Where(ItemDb.Exists).Select(id => ItemDb.Get(id).Name.ToLowerInvariant()).DefaultIfEmpty("bread")) + ". And bread, always bread.";
        // The home village's people say hello in their own words.
        string[]? own = VillagerDb.FolkOf(v) is { } f ? v.Role switch
        {
            VillagerRole.Buyer => new[]
            {
                f.Hello,
                "Here's how it works. Hand me anything and I'll pay you right away. After seven I've gone home, so drop it in the crate and the city cart pays you overnight.",
            },
            VillagerRole.Seeds => new[] { f.Hello, VillagerDb.SowingTip(_s.Clock.Season) },
            VillagerRole.Baker => new[] { f.Hello, bakes },
            VillagerRole.Butcher => new[] { f.Hello, "And if you'd rather not hunt for your supper, I've venison, boar and the best salami this side of the mountains." },
            _ => new[] { f.Hello },
        } : null;
        var lines = own?.Select(l => l.Replace("{village}", v.Village)).ToArray() ?? v.Role switch
        {
            VillagerRole.Baker => new[]
            {
                $"{{surprised}}Mind the flour! {{happy}}Welcome to the {v.Village} bakery. I'm {v.Name}, and I've been up since before the sun.",
                bakes,
                "Bring me eggs, milk and good vegetables from your farm, and I'll pay you well for them. {happy}Now, what smells good to you?",
            },
            VillagerRole.Smith => new[]
            {
                $"{{laugh}}Hah! A new face. {{calm}}{v.Name}, smith of {v.Village}. Mind the sparks.",
                "Tools, blades, bars, hinges for your gates. {happy}Bring me ore and coal and I'll make it worth the walk.",
            },
            VillagerRole.Florist => new[]
            {
                $"{{surprised}}Oh, hello! {{happy}}Welcome to my flower shop. I'm {v.Name}. Everything here grew in {v.Village}'s own gardens.",
                "Bulbs and blossoms, and seeds for the prettiest beds in the valley. {happy}And I'll always buy the flowers you find out wild!",
            },
            VillagerRole.Fisher => new[]
            {
                $"{{cross}}Shh, you'll scare the fish. {{laugh}}Ha! Only joking. {{happy}}{v.Name}, of the {v.Village} tackle shop.",
                "Rods, bait, all you need. {happy}Bring me your catch, the bigger the better, and I'll pay a fair price.",
            },
            _ => new[]
            {
                $"{{happy}}Welcome, welcome! {v.Name}'s general store, the best in {v.Village}. I've a bit of everything.",
                "And if you've anything to sell, I'll take most things. {wink}Not for much, mind!",
            },
        };
        return FirstWords(v, lines);
    }

    // ───────────────────────── For screenshots ─────────────────────────

    /// <summary>
    /// "cutwitch", "cutbruno", "cutmerchant" and "cutbaker" meet that person for the first time, and "talkwitch",
    /// "talkbruno" and "talkmerchant" every time after ("cutmerchant:3" is the fourth of the merchants); "mood:sad"
    /// has Bruno say something in that mood. A screenshot never saves.
    /// </summary>
    /// <summary>Puts the farmer on the nearest free tile beside somebody, facing them.</summary>
    void StandBeside(Vector2 who)
    {
        int cx = (int)(who.X / 16), cy = (int)(who.Y / 16);
        foreach (var (dx, dy, dir) in new[] { (1, 0, 2), (-1, 0, 3), (0, 1, 1), (0, -1, 0), (1, 1, 2), (-1, 1, 3) })
        {
            if (_s.World.IsSolid(cx + dx, cy + dy)) continue;
            _player.PlaceAt(cx + dx, cy + dy, dir);
            SnapCamera();
            return;
        }
    }

    void DevTalk(string menu)
    {
        var words = menu.Split(':');
        string who = words[0];
        if (who.StartsWith("talk"))
            foreach (var key in new[] { "witch", "bruno" }.Concat(VillagerDb.Merchants.Select(m => "merchant:" + m.Name))) _s.Bump("met:" + key);
        switch (who)
        {
            case "cutwitch" or "talkwitch":
                DevWitch("witch");
                if (_witch is { } w) TalkToWitch(w);
                break;
            case "cutbruno" or "talkbruno" or "mood":
                if (_s.World.FindBuilding(BuildingKind.Stall) is { } stall)
                {
                    _s.Clock.Minutes = 10 * 60;
                    _player.PlaceAt(stall.X + 1, stall.Y + stall.H + 1, 1);
                    SnapCamera();
                }
                TalkToBruno();
                if (who == "mood")
                {
                    _mode = Mode.Villager;
                    _box.Say("{" + (words.Length > 1 ? words[1] : "calm") + "}I had a farm once, you know. Then I had a flood. Now I have a stall. A stall floats, and that's worth something.");
                }
                break;
            case "cutmerchant" or "talkmerchant":
            {
                _s.Merchant ??= MerchantVisit.Roll(new Random(7), 99, _s.OwnedClothes, _s.Clock.Season);
                if (words.Length > 1 && int.TryParse(words[1], out int n)) _s.Merchant.Name = VillagerDb.Merchants[n % VillagerDb.Merchants.Count].Name;
                _s.Clock.Minutes = 12 * 60;
                if (SyncMerchant() is { } m)
                {
                    m.Update(0.01f, _s.Clock.Minutes);
                    _player.PlaceAt((int)(m.KeeperPos.X / 16), (int)(m.KeeperPos.Y / 16) + 1, 1);
                    SnapCamera();
                    TalkToMerchant(m);
                }
                break;
            }
            case "cutbaker":
                DevShop("shopin:baker:meet", true);
                break;
        }
    }
}
