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
/// they say who they are, and the game holds still for it. (Bosses get theirs in their entrance.)
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Somebody to talk to: who they are, where their face is, and what there is to do with them.</summary>
    sealed class Partner
    {
        public required Speaker Who { get; init; }
        /// <summary>Their face, in world pixels: the camera closes in on it.</summary>
        public required Func<Vector2> Face { get; init; }
        /// <summary>Something else to talk about.</summary>
        public required Func<string> Chat { get; init; }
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
    /// <summary>How far the box is up: it slides in after the camera, and away as the camera draws back.</summary>
    float _boxShow;

    /// <summary>The game holds still while somebody says who they are, or for a boss's entrance: monsters, their shots and wild beasts wait, and nothing can hurt the farmer.</summary>
    bool Frozen => _mode is Mode.Cutscene or Mode.BossIntro or Mode.Heart;

    /// <summary>
    /// Starts talking to somebody. The first time (by key, and if they have an introduction to give) they say who they
    /// are; with cutscenes off in Settings, and every time after, it's just a word of greeting.
    /// </summary>
    void Converse(Partner p, string key, Func<string[]>? hello, Func<string> greeting)
    {
        _with = p;
        _talking = p.Villager;
        _box.Open(p.Who, p.Options);
        var at = p.Face();
        _player.FaceTile(new Point((int)MathF.Floor(at.X / 16), (int)MathF.Floor((at.Y + 14) / 16)));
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
        if (_box.Mood != before || _box.PageNumber != page) Gesture(p, _box.Mood);

        if (scene && _box.Finished) _mode = Mode.Villager;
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
                _box.Say(p.Chat());
                break;
            case TalkChoice.Buy:
            case TalkChoice.Sell:
                p.Shop?.Invoke(what == TalkChoice.Sell);
                break;
            case TalkChoice.Land:
                StartLand();
                break;
            case TalkChoice.Give:
                OfferGift(p);
                break;
            case TalkChoice.Along or TalkChoice.Visit or TalkChoice.Lesson when p.Villager is { } friend && Bonds.Due(friend.Data) is { } chapter:
                StartChapter(friend, chapter);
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
        bool want = _with != null && TalkClose && (Conversing || _mode is Mode.Shop or Mode.Gift || _mode == Mode.Heart);
        if (want)
        {
            _closeFace = _with!.Face();
            var to = CloseUpSpot();
            _closeTo = _close <= 0 ? to : Vector2.Lerp(_closeTo, to, 1 - MathF.Exp(-dt * 8));
        }
        _close = Math.Clamp(_close + (want ? dt / 0.62f : -dt / 0.45f), 0, 1);
        _bars = Math.Clamp(_bars + (want && Conversing || chapter ? dt / 0.5f : -dt / 0.3f), 0, 1);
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
        return new Vector2(vw / 2f + aside, Math.Min(y, bottom - 14 * z));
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
    }

    // ───────────────────────── Who they are ─────────────────────────

    static readonly (string, TalkChoice)[] KeeperOptions =
        { ("Browse", TalkChoice.Buy), ("Chat", TalkChoice.Chat), ("Bye", TalkChoice.Close) };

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
        Converse(new Partner
        {
            Who = new Speaker { Name = "Bruno", Title = "the seed seller", Voice = Keepers.BrunoVoice, Face = FaceOf(Portraits.Bruno) },
            Face = () => face,
            Chat = () => Keepers.BrunoChat(_s, _rng),
            Parting = traded => Keepers.BrunoBye(traded, _rng),
            Options = KeeperOptions,
            Shop = _ => OpenShop(null),
        }, "bruno", () => Keepers.BrunoHello, () => Keepers.BrunoAgain(_s, _rng));
    }

    void TalkToWitch(WitchActor w)
    {
        bool night = _s.Clock.Minutes >= 20 * 60 || _s.Clock.Minutes < 5 * 60;
        Converse(new Partner
        {
            Who = new Speaker { Name = WitchHut.Witch, Title = "the witch of the marsh", Voice = Keepers.WitchVoice, Face = FaceOf(Portraits.Witch) },
            Face = () => w.Pos - new Vector2(0, 18),
            Chat = () => Keepers.WitchChat(_s, _rng),
            Parting = traded => Keepers.WitchBye(traded, _rng),
            Options = KeeperOptions,
            Shop = _ => OpenWitchShop(),
            Animate = dt => w.Update(dt, _player.Pos),
        }, "witch", () => Keepers.WitchHello(night), () => Keepers.WitchAgain(_s, _rng));
    }

    void TalkToMerchant(MerchantActor m)
    {
        if (_s.Merchant is not { } visit) return;
        Converse(new Partner
        {
            Who = new Speaker { Name = m.Name, Title = "a travelling merchant", Voice = Keepers.MerchantVoice(visit), Face = FaceOf(Portraits.Merchant(visit)) },
            Face = () => m.KeeperPos - new Vector2(0, 18),
            Chat = () => Keepers.MerchantChat(visit, _rng),
            Parting = traded => Keepers.MerchantBye(traded, _rng),
            Options = KeeperOptions,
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
        options.Add(("Chat", TalkChoice.Chat));
        if (!v.Passing) options.Add(("Give", TalkChoice.Give));
        if (VillagerDb.Stock(v, _s.Clock.Season).Count > 0) options.Add(("Buy", TalkChoice.Buy));
        if (v.Buys) options.Add(("Sell", TalkChoice.Sell));
        if (v.Role == VillagerRole.Elder) options.Add(("Buy land", TalkChoice.Land));
        options.Add(("Bye", TalkChoice.Close));
        bool introduces = v.KeepsShop || v.KeepsStand;
        Converse(new Partner
        {
            Who = new Speaker
            {
                Name = v.Name, Title = $"{v.Title} {(v.Passing ? "from" : "of")} {v.Village}", Voice = v.Voice,
                Face = FaceOf(Portraits.Of(v, a.Look)), Hearts = v.Passing ? null : () => v.Hearts,
            },
            Face = () => a.Pos - new Vector2(0, 18),
            Chat = () => SaysTo(a),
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
            string hello = SaysTo(a);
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
        int before = _ev.Count;
        string said = _s.TalkTo(v, _ev);
        // (A friend from before they kept a shop may have something for you.)
        if (_ev.Skip(before).Any(e => e.Kind == Fx.Pickup)) lines = lines.Append(said).ToArray();
        return lines;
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
