using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Going away for a day with a sweetheart: she names three places, the farmer picks one, and the two of them are there, in
/// one of the big pictures. Before they go home somebody takes a photograph, and that's in the album from then on, where
/// it can be opened as large as the screen. What it all means is in <see cref="Journeys"/>.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>"Go travelling": where to?</summary>
    void AskToTravel(Partner p)
    {
        var v = p.Person;
        if (Journeys.Of(v) is not { } her) return;
        var t = _tender ?? StartTender(p);
        t.Back = null;
        _box.Utter(Says("Let's go away for a day, just the two of us!", Mood.Happy, Subject.Place), () =>
        {
            if (Journeys.WhyNot(_s, v) is { } no || p.Villager == null)
            {
                _box.Say(Journeys.WhyNot(_s, v) ?? her.TooLate);
                t.Then = () => EndTender(p);
                return;
            }
            var places = Journeys.Offers(_s, v);
            _box.Say(Journeys.Where(_s, v));
            _box.Speak(places.Select(x => Says(x.Title + (Journeys.Seen(v, x) > 0 ? ", again!" : "!"), Mood.Happy, Subject.Place)).Append(Says("Another day.", Mood.Calm, Subject.Talk, leaves: true)), "Where to?");
            t.Pick = i =>
            {
                if (i >= places.Count)
                {
                    _box.Say(her.Another);
                    t.Then = () => EndTender(p);
                    return;
                }
                var trip = places[i];
                // (It's painted while she's still talking about it.)
                PaintChapter(p.Villager, Journeys.Scene(v, trip));
                _tripAhead = trip;
                _box.Say(Told(Journeys.Off(_s, v, trip), v));
                t.Then = () => SetOff(p.Villager, trip);
            };
        });
    }

    /// <summary>Where the two are about to go: its music can be written by then.</summary>
    Trip? _tripAhead;

    void SetOff(VillagerActor a, Trip trip)
    {
        _tripAhead = null;
        _tender = null;
        _box.Apart();
        StartChapter(a, Journeys.Scene(a.Data, trip));
        _chapter!.Trip = trip;
    }

    /// <summary>Home again, later that day; true if what they brought along is in the bag.</summary>
    bool HomeFrom(Trip trip, Chapter c)
    {
        var v = c.With.Data;
        bool first = Journeys.Seen(v, trip) == 0;
        // (With friends in the valley it's their day as well: it goes on as it was.)
        bool handed = Journeys.Finish(_s, v, trip, c.Reply, skip: !Together, _ev);
        string time = GameClock.FormatTime(_s.Clock.Minutes);
        _hud.Notice(first ? $"Home again: it's {time}. There's a new photograph in your album ({Journeys.SeenInAll(_s)} of {Journeys.Places})." : $"Home again: it's {time}. It was just as good the second time.", 6);
        return handed;
    }

    // ───────────────────────── Somebody takes a photograph ─────────────────────────

    const float FlashAt = 0.55f, PhotoTime = 4.2f;

    /// <summary>"Hold still!" A flash, and the picture has a white border, with where it was and when written under it.</summary>
    void DrawSnapshot(SpriteBatch sb, Chapter c, int vw, int foot)
    {
        var f = Gfx.Font;
        float t = c.T - FlashAt;
        if (t < 0)
        {
            string hold = "Hold still...";
            f.DrawOutlined(sb, hold, new Vector2(vw / 2 - f.Measure(hold) / 2, foot - 22), Hex(0xFFF3D6) * Math.Clamp(c.T * 5, 0, 1), Hex(0x1A0E10));
            return;
        }
        float k = Eased(t / 0.5f);
        // The border comes in from the edges, and round it it's dark.
        int h = foot - 30, w = Math.Min(vw - 60, h * 8 / 5), x = (vw - w) / 2, y = 10, off = (int)((1 - k) * 40);
        var inner = new Rectangle(x - off, y - off, w + 2 * off, h - 14 + 2 * off);
        var card = new Rectangle(inner.X - 6, inner.Y - 6, inner.Width + 12, inner.Height + 12 + 20);
        Around(sb, new Rectangle(0, 0, vw, foot), card, Hex(0x120C10) * (0.72f * k));
        Around(sb, card, inner, Hex(0xF4EAD4));
        sb.Border(new Rectangle(inner.X - 1, inner.Y - 1, inner.Width + 2, inner.Height + 2), Hex(0xC8B898));
        string title = c.Scene.Title;
        int px = Lettering.Fit(title, inner.Width * 3 / 5, 12), line = inner.Bottom + 18;
        float write = Math.Clamp((t - 0.7f) / 0.8f, 0, 1);
        Lettering.Draw(sb, title, new Vector2(inner.X + 2, line), px, Lettering.Brown, 1, write);
        string date = Journeys.DateOf(_s.Clock.TotalDays + 1);
        f.Draw(sb, date, new Vector2(inner.Right - 2 - f.Measure(date), line - 8), Hex(0x8A6A4C) * Math.Clamp((t - 1.5f) / 0.4f, 0, 1));
        // (A short, soft one: it's a flash, and not the sun.)
        if (t < 0.35f) sb.Fill(new Rectangle(0, 0, vw, foot), Hex(0xFFFBEC) * (0.8f * (1 - Eased(t / 0.35f))));
    }

    static float Eased(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

    static void Around(SpriteBatch sb, Rectangle all, Rectangle hole, Color c)
    {
        hole = Rectangle.Intersect(all, hole);
        sb.Fill(new Rectangle(all.X, all.Y, all.Width, hole.Y - all.Y), c);
        sb.Fill(new Rectangle(all.X, hole.Bottom, all.Width, all.Bottom - hole.Bottom), c);
        sb.Fill(new Rectangle(all.X, hole.Y, hole.X - all.X, hole.Height), c);
        sb.Fill(new Rectangle(hole.Right, hole.Y, all.Right - hole.Right, hole.Height), c);
    }

    // ───────────────────────── A photograph out of the album ─────────────────────────

    readonly SceneryView _photoPic = new();
    Trip? _photo;
    float _photoT;

    bool InPhoto => _mode == Mode.Photo;

    /// <summary>Those there are, in the order of the album.</summary>
    List<(Trip Trip, Villager With)> PhotosTaken() => Journeys.All
        .SelectMany(a => a.Trips.Select(t => (Trip: t, With: _s.Somebody(a.Key)))).Where(x => x.With != null && Journeys.Seen(x.With, x.Trip) > 0).Select(x => (x.Trip, x.With!)).ToList();

    void OpenPhoto(Trip t, bool now = false)
    {
        var with = PhotosTaken().FirstOrDefault(x => x.Trip == t).With;
        if (with == null) return;
        (_photo, _photoT) = (t, 0);
        _photoPic.Start(_s.Look, Scenery.Find(t.Title), now: now, friend: VillagerDb.LookOf(with));
        _mode = Mode.Photo;
    }

    void UpdatePhoto(float dt)
    {
        Idle(dt);
        _photoT += dt;
        _photoPic.Update(dt, In.MouseInView ? In.Mouse : null);
        if (_photoPic.Ready)
            foreach (var (loop, volume) in Scenery.Every[_photoPic.Which].Sounds) _g.Audio.Loop(loop, volume * Math.Min(1, _photoT));
        if (In.Cancel || In.BackpackPressed || In.RightPressed || _photoT > 0.4f && (In.Confirm || In.InteractPressed) && !In.LeftPressed)
        {
            _photoPic.Drop();
            if (_photo is { } last) _backpack.ShowPhoto(last);
            _photo = null;
            _useLocked = _interactUsed = true;
            _mode = Mode.Backpack;
            Sfx("page", 0.5f);
            return;
        }
        int by = In.MenuRight || In.Wheel < 0 || In.LeftPressed && In.Mouse.X > HighmeadowGame.ViewW * 2 / 3 ? 1 : In.MenuLeft || In.Wheel > 0 || In.LeftPressed && In.Mouse.X < HighmeadowGame.ViewW / 3 ? -1 : 0;
        var all = PhotosTaken();
        if (by == 0 || all.Count < 2 || _photoT < 0.25f) return;
        int at = all.FindIndex(x => x.Trip == _photo);
        OpenPhoto(all[(at + by + all.Count) % all.Count].Trip);
        Sfx("page", 0.5f);
    }

    void DrawPhoto(SpriteBatch sb, int vw, int vh, float time)
    {
        if (_photo is not { } t) return;
        var f = Gfx.Font;
        var all = PhotosTaken();
        int at = all.FindIndex(x => x.Trip == t);
        // A white border all round, with its name at the foot of it.
        const int edge = 7, low = 30;
        var inner = new Rectangle(edge, edge, vw - 2 * edge, vh - edge - low);
        Around(sb, new Rectangle(0, 0, vw, vh), inner, Hex(0xF4EAD4));
        sb.Border(new Rectangle(inner.X - 1, inner.Y - 1, inner.Width + 2, inner.Height + 2), Hex(0xC8B898));
        if (!_photoPic.Ready)
        {
            string wait = "Getting it out" + new string('.', 1 + (int)(time * 3) % 3);
            f.DrawCentered(sb, wait, new Vector2(vw / 2, vh / 2), Hex(0xD8C8A8));
        }
        int px = Lettering.Fit(t.Title, vw / 2, 16);
        Lettering.Draw(sb, t.Title, new Vector2(edge + 2, vh - 10), px, Lettering.Brown);
        if (at < 0) return;
        string with = $"With {all[at].With.Name}, {Journeys.DateOf(Journeys.Seen(all[at].With, t))}";
        f.Draw(sb, with, new Vector2(edge + 4 + Lettering.Measure(t.Title, px) + 14, vh - 20), Hex(0x8A6A4C));
        if (_photoT > 0.3f) Ui.Hints(sb, vw - edge - 4, vh - 21, all.Count > 1 ? new[] { ("◄►", $"{at + 1} of {all.Count}"), ("Esc", "Album") } : new[] { ("Esc", "Album") });
    }

    // ───────────────────────── For pictures ─────────────────────────

    /// <summary>
    /// "travel:KEY[:ask|title|tell|photo|gift][:N]": going away with one of the four (to her Nth place); "album[:PAGE][:COUNT]": the
    /// album at one of its eight pairs of pages, with this many photographs of each of them in it; "photo:NAME": one of them, opened.
    /// </summary>
    void DevTravel(string menu)
    {
        var words = menu.Split(':');
        int Num(int i, int or) => words.Length > i && int.TryParse(words[i], out int n) ? n : or;
        if (words[0] is "album" or "photo")
        {
            int count = words[0] == "photo" ? 11 : Num(2, 7);
            foreach (var a in Journeys.All)
                if (_s.Somebody(a.Key) is { } v)
                    for (int i = 0; i < count; i++) v.Bond.Trips[a.Trips[i * 7 % 11].Id] = 6 + i * 9;
            OpenBackpack(Backpack.Tab.Album, _s.StationsNear(_player.Tile.X, _player.Tile.Y));
            _backpack.DevAlbum(Num(1, 1) - 1);
            if (words[0] == "photo") OpenPhoto(Journeys.All.SelectMany(a => a.Trips).First(t => t.Title.Contains(words[1], StringComparison.OrdinalIgnoreCase)), now: true);
            return;
        }
        string key = words.Length > 1 ? words[1] : "marigold", what = words.Length > 2 ? words[2] : "ask";
        if (DevFriend(key, 8) is not { } her) return;
        DevWon(her.Data);
        Courting.Begin(_s, her.Data);
        _s.Clock.Minutes = _g.Dev.Hour == null ? 10 * 60 : _s.Clock.Minutes;
        TalkTo(her);
        if (what == "menu") return;
        if (what == "ask")
        {
            AskToTravel(_with!);
            _box.HurryUp();
            _devVeil = -1;
            return;
        }
        var trip = Journeys.Of(her.Data)!.Trips[Math.Clamp(Num(3, 1) - 1, 0, 10)];
        PaintChapter(her, Journeys.Scene(her.Data, trip), now: true);
        SetOff(her, trip);
        var c = _chapter!;
        c.Step = what switch { "tell" => ChapterStep.Tell, "photo" => ChapterStep.Photo, "gift" => ChapterStep.Gift, _ => ChapterStep.Title };
        if (what != "tell") return;
        _box.Open(_with!.Who);
        _box.Say(Told(trip.Say));
        _box.Ask(trip.Replies.Select(r => r.Label).ToArray());
        _box.SkipAll();
    }
}
