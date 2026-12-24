using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Friendships: giving presents, and the chapters of each story. For a chapter the valley goes dark, its title is
/// written across one of the big painted pictures, with the farmer and the friend standing in it, and the two of them
/// talk there; what the farmer answers counts.
/// </summary>
public sealed partial class PlayScene
{
    // ───────────────────────── Presents ─────────────────────────

    readonly GiftTray _gifts = new();

    /// <summary>"Give": the tray comes up, or they say why not today.</summary>
    void OfferGift(Partner p)
    {
        if (Bonds.WhyNot(p.Person, _s.Clock) is { } no)
        {
            _box.Say(no);
            return;
        }
        if (Bonds.Givable(_s.Inventory).Count == 0)
        {
            _box.Say("{surprised}For me? {laugh}Your hands are empty! {happy}It's the thought, I suppose.");
            return;
        }
        _gifts.Open(_s, p.Person, p.Who.Face);
        _mode = Mode.Gift;
        Sfx("open", 0.5f);
    }

    void UpdateGift(float dt)
    {
        Idle(dt);
        if (_with is not { } p)
        {
            _mode = Mode.Playing;
            return;
        }
        p.Animate?.Invoke(dt);
        switch (_gifts.Update(dt, In, n => Sfx(n)))
        {
            case GiftTray.Move.Back:
                _mode = Mode.Villager;
                _box.Say("{wink}What have you got behind your back? {happy}Nothing? Very well.");
                break;
            case GiftTray.Move.Give when _gifts.Selected is { } def:
                GiveTo(p, def.Id);
                break;
        }
    }

    /// <summary>Hands a present over: what they say to it, and everything about them that says it too.</summary>
    void GiveTo(Partner p, string id)
    {
        _mode = Mode.Villager;
        if (Bonds.Give(_s, p.Person, id, _ev) is not { } got)
        {
            _box.Say("{thinking}Hm? Oh, never mind.");
            return;
        }
        _view.Fx.ItemPop(p.Face() - new Vector2(0, 8), id);
        Sfx("unwrap", 0.6f);
        if (got.Taste >= Taste.Likes)
        {
            Parts.Fondness(p.Face() - new Vector2(0, 6), got.Taste == Taste.Loves || got.Birthday ? 7 : 4, Bonds.CanLove(p.Person));
            Sfx(got.Taste == Taste.Loves ? "cheer" : "select", 0.4f);
        }
        p.Villager?.Act(got.Taste switch { Taste.Loves => Bonds.CanLove(p.Person) ? Emote.Love : Emote.Cheer, Taste.Likes => Emote.Happy, Taste.Fine => Emote.Bow, Taste.Dislikes => Emote.Shrug, _ => Emote.Angry }, _player.Pos);
        _box.Say(got.Line);
        HandleEvents();
    }

    // ───────────────────────── The chapters ─────────────────────────

    enum ChapterStep { Dark, Title, Tell, Answer, Photo, Gift, Over }

    /// <summary>A chapter of a friendship, while it's being played.</summary>
    sealed class Chapter
    {
        public required VillagerActor With { get; init; }
        public required HeartScene Scene { get; init; }
        public ChapterStep Step;
        /// <summary>Seconds into the step, and since the picture came up.</summary>
        public float T, Lit;
        public int Reply = -1;
        /// <summary>It isn't a chapter of her story, but one of the places the two have gone to for a day.</summary>
        public Trip? Trip;
        public bool Snapped;
        /// <summary>One, two, three.</summary>
        public int Number;
    }

    readonly SceneryView _chapterPic = new();
    Chapter? _chapter;
    const float ChapterDark = 0.55f, TitleTime = 3.6f, OverTime = 0.8f;
    /// <summary>The picture ends this far above the bottom of the view, so that the talk box doesn't hide who's standing in it.</summary>
    static readonly Inset ChapterRoom = new(0, 72);

    /// <summary>The picture has the screen to itself: the valley isn't drawn, and isn't heard.</summary>
    bool InChapterPicture => _mode == Mode.Heart && _chapter is { Step: not ChapterStep.Dark };

    /// <summary>Has a chapter's picture painted, with the friend in it, while they're still asking the farmer along.</summary>
    void PaintChapter(VillagerActor a, HeartScene c, bool now = false) =>
        _chapterPic.Start(_s.Look, Scenery.Find(c.Picture), now: now, cover: ChapterRoom, friend: a.Look);

    void StartChapter(VillagerActor a, HeartScene c)
    {
        _chapter = new Chapter { With = a, Scene = c, Number = Array.IndexOf(Bonds.Of(a.Data)!.Scenes, c) + 1 };
        if (!_chapterPic.Ready && _chapterPic.Which < 0) PaintChapter(a, c);
        // (On the way home in the rain, the two of them stand where the answers would be.)
        _box.ReplyLift = c.Picture == "Homeward in the rain" ? (int)(HighmeadowGame.ViewH * 0.2f) : 0;
        // Whatever the banner still had to say about them is old news by the time they're back.
        _heartToast.Drop();
        _mode = Mode.Heart;
        Sfx("page", 0.6f);
    }

    string[] Told(string[] lines) => lines.Select(l => l.Replace("{village}", _chapter!.With.Data.Village)).ToArray();

    void UpdateChapter(float dt)
    {
        if (_chapter is not { } c || _with is not { } p)
        {
            _mode = Mode.Playing;
            return;
        }
        Idle(dt);
        c.T += dt;
        if (c.Step != ChapterStep.Dark)
        {
            _chapterPic.Update(dt, In.MouseInView ? In.Mouse : null);
            if (_chapterPic.Ready)
            {
                c.Lit += dt;
                float loud = c.Step == ChapterStep.Over ? Math.Max(0, 1 - c.T / OverTime) : Math.Min(1, c.Lit);
                foreach (var (loop, volume) in Scenery.Every[_chapterPic.Which].Sounds) _g.Audio.Loop(loop, volume * loud);
            }
        }
        bool press = In.Confirm || In.InteractPressed || In.LeftPressed;
        switch (c.Step)
        {
            case ChapterStep.Dark:
                if (c.T < ChapterDark) break;
                (c.Step, c.T) = (ChapterStep.Title, 0);
                Sfx("chapter", 0.55f);
                break;
            case ChapterStep.Title:
                // The title stays until the picture is there to be seen.
                if (!_chapterPic.Ready && c.T > 1.6f && c.T < 20) c.T = 1.6f;
                if (_chapterPic.Ready && c.T > 0.9f && c.T < TitleTime - 0.5f && (press || In.Cancel)) c.T = TitleTime - 0.5f;
                if (c.T < TitleTime) break;
                (c.Step, c.T) = (ChapterStep.Tell, 0);
                _box.Open(p.Who);
                _box.Say(Told(c.Scene.Say));
                _box.Ask(c.Scene.Replies.Select(r => r.Label).ToArray());
                break;
            case ChapterStep.Tell or ChapterStep.Answer:
                _box.Hold = _boxShow < 0.8f;
                _box.Update(dt, pitch => _g.Audio.PlayAt($"babble{_rng.Next(5)}", 0.3f, pitch));
                if (_box.Asking)
                {
                    int r = _box.Answer(In, n => Sfx(n));
                    if (r < 0) break;
                    c.Reply = r;
                    (c.Step, c.T) = (ChapterStep.Answer, 0);
                    _box.Say(Told(c.Scene.Replies[r].Answer.Concat(c.Scene.End).ToArray()));
                    if (c.Scene.Replies[r].Points >= 8) Sfx("heartup", 0.35f);
                    break;
                }
                if (In.Cancel && !_box.Finished)
                {
                    Sfx("menu");
                    _box.SkipAll();
                    break;
                }
                if (!press && !In.Cancel) break;
                if (_box.Next())
                {
                    Sfx("select", 0.5f);
                    break;
                }
                if (c.Step == ChapterStep.Tell) break;
                if (c.Trip != null) (c.Step, c.T) = (ChapterStep.Photo, 0);
                else AfterChapter(c);
                break;
            case ChapterStep.Photo:
                if (!c.Snapped && c.T >= FlashAt)
                {
                    c.Snapped = true;
                    Sfx("shutter", 0.7f);
                }
                if (c.T > FlashAt + 0.7f && (press || In.Cancel) || c.T > PhotoTime) AfterChapter(c);
                break;
            case ChapterStep.Gift:
                if (c.T > 0.8f && (press || In.Cancel)) (c.Step, c.T) = (ChapterStep.Over, 0);
                break;
            case ChapterStep.Over:
                if (c.T >= OverTime) EndChapter(c);
                break;
        }
    }

    /// <summary>All said: what there is to take home, or straight back.</summary>
    void AfterChapter(Chapter c)
    {
        (c.Step, c.T) = (c.Scene.Gift != null ? ChapterStep.Gift : ChapterStep.Over, 0);
        if (c.Scene.Gift != null) Sfx("trophy", 0.5f);
    }

    /// <summary>Back in the valley, where the two of them stood.</summary>
    void EndChapter(Chapter c)
    {
        var a = c.With;
        bool handed = c.Trip is { } trip ? HomeFrom(trip, c) : Bonds.Finish(_s, a.Data, c.Scene, c.Reply, _ev);
        if (IsAsking(c.Scene)) NowTogether(a.Data);
        if (!handed && c.Scene.Gift != null) _hud.Notice($"Your bag is full. {a.Data.Name} keeps it for you until there's room.", 5);
        _chapterPic.Drop();
        _chapter = null;
        EndTalk();
        _close = _bars = _boxShow = 0;
        _enterFade = 1;
        a.Act(Emote.Wave, _player.Pos, 0.6f);
        HandleEvents();
    }

    // ───────────────────────── Drawing ─────────────────────────

    /// <summary>The picture, under everything else.</summary>
    void DrawChapterUnder(SpriteBatch sb, Rectangle view)
    {
        if (_chapter is not { } c) return;
        // Half in the dark while the title's across it.
        float a = c.Step switch
        {
            ChapterStep.Title => 0.62f * Math.Clamp((c.T - 0.3f) / 1.4f, 0, 1) + 0.38f * Smooth(Math.Clamp((c.T - (TitleTime - 0.5f)) / 0.5f, 0, 1)),
            ChapterStep.Over => 1 - Smooth(Math.Clamp(c.T / (OverTime - 0.1f), 0, 1)),
            ChapterStep.Gift => 1 - 0.35f * Math.Clamp(c.T * 3, 0, 1),
            _ => 1,
        };
        _chapterPic.Draw(sb, view, a);
    }

    void DrawChapter(SpriteBatch sb, int vw, int vh, float time)
    {
        var c = _chapter!;
        // The page under the picture: dark, with a gilt edge.
        int foot = vh - ChapterRoom.Bottom;
        sb.Fill(new Rectangle(0, foot, vw, vh - foot), Hex(0x171012));
        float up = c.Step == ChapterStep.Title ? Math.Clamp((c.T - 0.3f) / 1.4f, 0, 1) : c.Step == ChapterStep.Over ? Math.Clamp(1 - c.T / 0.4f, 0, 1) : 1;
        sb.Fill(new Rectangle(0, foot, vw, 1), Hex(0x3A2014) * up);
        sb.Fill(new Rectangle(0, foot + 1, vw, 1), Hex(0xC9923C) * up);
        sb.Fill(new Rectangle(0, foot + 2, vw, 1), Hex(0x6E4418) * up);
        sb.Fill(new Rectangle(0, foot + 5, vw, 1), Hex(0x6E4418) * (0.6f * up));
        if (c.Step == ChapterStep.Title) DrawChapterTitle(sb, c, vw, foot);
        if (c.Step == ChapterStep.Photo) DrawSnapshot(sb, c, vw, foot);
        DrawTalk(sb, vw, vh);
        if (c.Step == ChapterStep.Gift && c.Scene.Gift is { } gift) DrawChapterGift(sb, c, gift, vw, vh, time);
    }

    static readonly string[] Numbers = { "", "The first chapter", "The second chapter", "The third chapter" };

    /// <summary>The title, written across the picture, with whose story it is over it and when it is under it.</summary>
    void DrawChapterTitle(SpriteBatch sb, Chapter c, int vw, int vh)
    {
        var f = Gfx.Font;
        float a = Math.Clamp((TitleTime - 0.1f - c.T) / 0.45f, 0, 1), write = Math.Clamp((c.T - 0.35f) / 1.1f, 0, 1), late = Math.Clamp((c.T - 1.3f) / 0.5f, 0, 1);
        int px = Lettering.Fit(c.Scene.Title, vw - 60, Math.Clamp(vh / 11, 20, 44)), mid = vw / 2, line = (int)(vh * 0.47f);
        string over = c.Number == 0 ? $"{c.With.Data.Name} and {(string.IsNullOrWhiteSpace(_s.FarmerName) ? "you" : _s.FarmerName)}" : $"{c.With.Data.Name}  ·  {Numbers[Math.Clamp(c.Number, 0, 3)]}";
        f.DrawOutlined(sb, over, new Vector2(mid - f.Measure(over) / 2, line - px - 24), Hex(0xF2D49A) * (a * Math.Clamp(c.T * 2, 0, 1)), Hex(0x1A0E10) * (0.85f * a));
        Lettering.Middle(sb, c.Scene.Title, mid, line, px, Lettering.Cream, a, write);
        // A pen's flourish under it, growing out from a heart (or a clover leaf) in the middle.
        int wide = (int)(Math.Min(vw - 80, Lettering.Measure(c.Scene.Title, px) + 30) / 2 * Smooth(write)), y = line + px / 2 + 3;
        var gold = Hex(0xE8B850) * a;
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 12; i < wide; i++)
            {
                int dy = i > wide - 7 ? -(int)MathF.Round((i - wide + 7) * 0.5f) : 0;
                sb.Fill(new Rectangle(mid + side * i, y + 1 + dy, 1, 2), Hex(0x1A0E10) * (0.7f * a));
                sb.Fill(new Rectangle(mid + side * i, y + dy, 1, 1), gold);
            }
            if (wide > 30) sb.Fill(new Rectangle(mid + side * (wide - 14) - 1, y - 3, 3, 3), gold);
        }
        float beat = 1 + MathF.Max(0, MathF.Sin(c.T * 5) - 0.7f);
        var mark = MarkOf(c.With.Data);
        sb.Draw(mark, new Vector2(mid, y + 1), null, Color.White * a, 0, new Vector2(mark.Width / 2f, mark.Height / 2f), beat, SpriteEffects.None, 0);
        f.DrawOutlined(sb, c.Scene.When, new Vector2(mid - f.Measure(c.Scene.When) / 2, y + 13), Hex(0xFFF3D6) * (a * late), Hex(0x1A0E10) * (0.85f * a * late));
    }

    /// <summary>What the friend gives, on a card of its own.</summary>
    void DrawChapterGift(SpriteBatch sb, Chapter c, string gift, int vw, int vh, float time)
    {
        var f = Gfx.Font;
        var def = ItemDb.Get(gift);
        float k = Math.Clamp(c.T / 0.3f, 0, 1);
        k = 1 - (1 - k) * (1 - k);
        string name = c.Scene.Count > 1 ? $"{def.Name} × {c.Scene.Count}" : def.Name;
        int w = Math.Clamp(Lettering.Knows(name) ? Lettering.Measure(name, 15) + 100 : f.Measure(name) * 2 + 100, 256, vw - 30);
        var lines = f.Wrap(def.Description, w - 96);
        int h = Math.Max(78, 62 + lines.Count * 10);
        var box = new Rectangle(vw / 2 - w / 2, (int)(vh * 0.42f) - h / 2 + (int)((1 - k) * 26), w, h);
        sb.Panel(box);
        var plate = new Rectangle(box.X + 11, box.Y + h / 2 - 28, 56, 56);
        sb.Fill(plate, Hex(0xE9D3A6));
        sb.Border(plate, Hex(0xB08850));
        sb.Border(new Rectangle(plate.X + 2, plate.Y + 2, plate.Width - 4, plate.Height - 4), Hex(0xD8BC84));
        sb.Draw(Sprites.Icon(gift), new Rectangle(plate.X + 4, plate.Y + 4 - (int)MathF.Round(MathF.Sin(time * 3)), 48, 48), Color.White);
        // A glint going round its edge.
        for (int i = 0; i < 3; i++)
        {
            float u = (c.T * 0.32f + i / 3f) % 1 * 4;
            var at = u < 1 ? new Vector2(plate.X + u * 56, plate.Y) : u < 2 ? new Vector2(plate.Right, plate.Y + (u - 1) * 56) : u < 3 ? new Vector2(plate.Right - (u - 2) * 56, plate.Bottom) : new Vector2(plate.X, plate.Bottom - (u - 3) * 56);
            sb.Fill(new Rectangle((int)at.X - 1, (int)at.Y, 3, 1), Hex(0xFFF6D0));
            sb.Fill(new Rectangle((int)at.X, (int)at.Y - 1, 1, 3), Hex(0xFFF6D0));
        }
        int tx = plate.Right + 12, ty = box.Y + 13;
        f.Draw(sb, $"From {c.With.Data.Name}", new Vector2(tx, ty), Gfx.TextMid);
        if (Lettering.Knows(name)) Lettering.Draw(sb, name, new Vector2(tx, ty + 27), Lettering.Fit(name, box.Right - 14 - tx, 15), Lettering.Brown);
        else f.Draw(sb, name, new Vector2(tx, ty + 14), Gfx.TextDark, 2);
        for (int i = 0; i < lines.Count; i++) f.Draw(sb, lines[i], new Vector2(tx, ty + 36 + i * 10), Gfx.TextMid);
        if (c.T > 0.8f) sb.KeyCap(new Vector2(box.Center.X - 4, box.Bottom - 5), "E");
    }

    // ───────────────────────── Hearts won ─────────────────────────

    readonly HeartToast _heartToast = new();

    /// <summary>A banner for each heart won: not over the big pages, nor while another banner or the name of a place is up.</summary>
    bool HeartToastShows => _mode is Mode.Playing or Mode.Villager or Mode.Dialogue && _pay == null;

    void UpdateHeartToast(float dt)
    {
        if (!HeartToastShows) return;
        if (!_heartToast.Busy && !_courtToast.Busy && _placeTitle.Shown == null && _s.NewHearts.Count > 0 && _enterFade <= 0 && _fade <= 0)
        {
            var (who, hearts) = _s.NewHearts.Dequeue();
            // (Several at once, from a birthday present: only the last of them.)
            while (_s.NewHearts.Count > 0 && _s.NewHearts.Peek().Who == who) hearts = _s.NewHearts.Dequeue().Hearts;
            var look = _villagerActors.FirstOrDefault(a => a.Data.Id == who.Id)?.Look ?? VillagerDb.LookOf(who);
            _heartToast.Show(who, hearts, FaceOf(Portraits.Of(who, look)));
            Sfx("heartup", 0.6f);
        }
        _heartToast.Update(dt);
    }

    void DrawHeartToast(SpriteBatch sb, int vh, float t)
    {
        // In a talk it hangs from under the black bar.
        if (!HeartToastShows) return;
        int top = _bars > 0 ? (int)(BarH(vh) * Smooth(_bars)) + 5 : 6;
        _heartToast.Draw(sb, top, t);
        if (!Conversing) _courtToast.Draw(sb, top, t);
    }

    /// <summary>
    /// Over the heads of the home village's people: what there is about quests (see <see cref="QuestBubble"/>), a heart or a
    /// clover leaf for a chapter waiting to be had, a cake on their birthday.
    /// </summary>
    void DrawFriendSigns(SpriteBatch sb, Vector2 cam, float t)
    {
        if (_mode is not (Mode.Playing or Mode.Dialogue or Mode.Chat) || _s.World.IsInterior && !_s.World.IsSomebodys) return;
        // (Whoever is close enough to talk to has the key to press over their head: the sign goes above it.)
        var near = _mode == Mode.Playing && !_fishing.Active && !_player.Riding ? VillagerInReach()?.Data : null;
        if (!_s.World.IsInterior)
        {
            // (Bruno and Baba Yaga have birthdays, too.)
            if (_s.StallOpen && _s.World.FindBuilding(BuildingKind.Stall) is { } stall && _s.Somebody("bruno") is { } bruno)
                Over(bruno, new Vector2(stall.X * World.Tile + 24, (stall.Y + stall.H) * World.Tile - 11), 2);
            if (_witch is { } w && _s.Somebody("witch") is { } yaga)
            {
                if (_mode == Mode.Playing && w.InReach(_player.Pos)) near = yaga;
                Over(yaga, w.Pos, 3);
            }
        }
        foreach (var a in PeopleHere)
            if (!a.Data.Passing && a.Visible && a.Acting == Emote.None && Vector2.DistanceSquared(a.Pos, _player.Pos) <= 190 * 190) Over(a.Data, a.Pos, a.Data.Id);

        // One sign each: a quest that only wants handing in, their own story, their birthday, a parcel for them, and what they'd like done.
        void Over(Villager v, Vector2 at, int beat)
        {
            var quest = SignOf(v);
            if (v == near) at.Y -= 14;
            if (v.Bond.Hurt > 0)
            {
                StormCloud.Draw(sb, at - cam, v.Bond.Hurt, t, v.Id);
                return;
            }
            if (quest == QuestSign.Ready) QuestBubble(sb, at - cam, t, beat, quest);
            // (Whoever is going out with somebody isn't beckoned by the others.)
            else if ((Bonds.Due(v) != null || Courting.CanAsk(_s, v)) && Courting.Behind(_s, v) == null) HeadSign(sb, at - cam, t, beat, MarkOf(v));
            else if (Bonds.IsBirthday(v, _s.Clock)) HeadSign(sb, at - cam, t, beat, null);
            else if (quest != QuestSign.None) QuestBubble(sb, at - cam, t, beat, quest);
        }
    }

    /// <summary>What their friendship is counted in.</summary>
    static Sprite MarkOf(Villager v) => Bonds.CanLove(v) ? Sprites.Heart : Sprites.Clover;

    /// <summary>A small paper bubble over somebody's head, with a cake in it, or a heart or a leaf. (<paramref name="feet"/>: where they stand.)</summary>
    static void HeadSign(SpriteBatch sb, Vector2 feet, float t, int beat, Sprite? mark)
    {
        float bob = MathF.Round(MathF.Sin(t * 3 + beat));
        int x = (int)MathF.Round(feet.X), y = (int)(MathF.Round(feet.Y) - 45 + bob);
        BubblePaper(sb, x, y);
        if (mark == null) GiftTray.DrawCake(sb, x - 5, y + 2, t);
        else sb.Draw(mark, new Vector2(x + 0.5f, y + 7.5f), null, Color.White, 0, new Vector2(mark.Width / 2f, mark.Height / 2f), 1 + 0.2f * MathF.Max(0, MathF.Sin(t * 5)), SpriteEffects.None, 0);
    }

    /// <summary>The empty bubble, 17 wide, its point down at whoever it's about.</summary>
    static void BubblePaper(SpriteBatch sb, int x, int y)
    {
        var ink = Hex(0x4A2E1A);
        var paper = Hex(0xFFF6DE);
        sb.Fill(new Rectangle(x - 8, y + 1, 17, 13), ink);
        sb.Fill(new Rectangle(x - 7, y, 15, 15), ink);
        sb.Fill(new Rectangle(x - 7, y + 1, 15, 13), paper);
        sb.Fill(new Rectangle(x - 2, y + 14, 5, 2), ink);
        sb.Fill(new Rectangle(x - 1, y + 13, 3, 2), paper);
        sb.Fill(new Rectangle(x, y + 16, 1, 1), ink);
    }
}
