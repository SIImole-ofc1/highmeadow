using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;
using V3 = System.Numerics.Vector3;

namespace Highmeadow.Play;

/// <summary>
/// The photograph album, as it lies open over the backpack: two pairs of pages for each of the four, with a photograph of
/// every place she and the farmer have been to (see <see cref="Journeys"/>), and in pencil the ones she's still dreaming of.
/// A photograph that's picked is opened as large as the screen, and is alive then.
/// </summary>
public sealed class Album
{
    const float Fall = 0.16f, Cover = 0.26f, TurnTime = 0.30f, Gone = 0.27f;
    const int Spreads = 8;

    readonly HighmeadowGame _g;
    readonly Layer _before = new(), _after = new();
    readonly LiveFace?[] _faces = new LiveFace?[4];
    int _top, _at, _from, _pick = 1;
    float _time, _t = -1, _gone = -1, _turn = -1, _wheelRest;
    bool _snapped, _thumped;

    public Album(HighmeadowGame g) => _g = g;

    void Sfx(string n, float v = 1) => _g.Audio.Play(n, v);

    public bool Lying => _t >= 0 && _gone < 0;
    /// <summary>True once, when it has landed on the pack.</summary>
    public bool Thumped { get { bool t = _thumped; _thumped = false; return t; } }

    /// <summary>A photograph was picked, to be looked at properly.</summary>
    public Trip? Wants;

    // ───────────────────────── What it's made of ─────────────────────────

    static AlbumPlan? _plan;
    static Print? _open, _front, _inside;

    static (int W, int H) Size(int top)
    {
        int h = Math.Clamp((HighmeadowGame.ViewH - top - 14) / 4 * 4, 200, 280);
        return (Math.Clamp((int)(h * 1.87f) / 4 * 4, 412, Math.Min(500, Math.Max(412, HighmeadowGame.ViewW - 48))), h);
    }

    /// <summary>Has the album painted ahead of time, to lie with its upper edge at this height.</summary>
    public static void GetReady(int top)
    {
        var (w, h) = Size(top);
        if (_plan is { } have && have.W == w && have.H == h) return;
        foreach (var old in new[] { _open, _front, _inside }) old?.Dispose();
        var p = _plan = new AlbumPlan(w, h);
        _open = new Print(() => AlbumArt.Open(p), ahead: true);
        _front = new Print(() => AlbumArt.Front(p), ahead: true);
        _inside = new Print(() => AlbumArt.Inside(p), ahead: true);
    }

    static AlbumPlan Plan => _plan!;
    Point Corner => new((HighmeadowGame.ViewW - Plan.W) / 2, _top);
    public Point HintsAt => new(Corner.X + Plan.W - 14, Math.Min(Corner.Y + Plan.H + 3, HighmeadowGame.ViewH - 14));
    public Rectangle Bounds => new(Corner.X - 6, Corner.Y - 4, Plan.W + 24, Plan.H + 8);

    // ───────────────────────── What's on which page ─────────────────────────

    static Travels With(int spread) => Journeys.All[spread / 2];

    /// <summary>What's in a place on a pair of pages: one of the trips, or null for the card that says who with.</summary>
    static Trip? In(int spread, int slot)
    {
        int n = spread % 2 == 0 ? slot - 1 : slot + 5;
        return n < 0 ? null : With(spread).Trips[n];
    }

    static int NumberOf(Trip t) => Journeys.All.SelectMany(a => a.Trips).TakeWhile(x => x != t).Count();
    static int PictureOf(Trip t) => Scenery.Find(t.Title);

    /// <summary>Opens it where this photograph is.</summary>
    public void Show(Trip t)
    {
        int n = NumberOf(t), who = n / 11, of = n % 11;
        _at = _from = who * 2 + (of < 5 ? 0 : 1);
        _pick = of < 5 ? of + 1 : of - 5;
    }

    /// <summary>For a picture: one of the eight pairs of pages.</summary>
    public void Show(int spread) => (_at, _from, _pick) = (Math.Clamp(spread, 0, Spreads - 1), Math.Clamp(spread, 0, Spreads - 1), spread % 2 == 0 ? 1 : 0);

    // ───────────────────────── The photographs ─────────────────────────

    static readonly Dictionary<string, Print> Photos = new();

    static string KeyOf(Trip t, bool large, bool seen, string look)
    {
        var r = Plan.Slot(large ? 0 : 1);
        return $"{t.Id} {r.Width}x{r.Height} {(seen ? look : "")}";
    }

    /// <summary>One after another is painted: first those that lie open, then the pages after them.</summary>
    void Develop(GameState s)
    {
        int busy = Photos.Values.Count(p => !p.Done);
        foreach (int spread in new[] { _at, _at + 1, _at - 1 })
        {
            if (spread is < 0 or >= Spreads) continue;
            var girl = s.Somebody(With(spread).Key);
            for (int i = 0; i < AlbumPlan.Slots; i++)
            {
                if (busy >= (_g.Dev.IsShot ? 99 : 2)) return;
                if (In(spread, i) is not { } t) continue;
                bool seen = Journeys.Seen(girl, t) > 0, large = AlbumPlan.Large(i);
                string key = KeyOf(t, large, seen, s.Look.Key);
                if (Photos.ContainsKey(key)) continue;
                // (Another coat, another set of photographs: those of the old one go.)
                foreach (var old in Photos.Where(p => p.Key.StartsWith(t.Id + " ") && p.Value.Done).ToList())
                {
                    old.Value.Dispose();
                    Photos.Remove(old.Key);
                }
                var r = Plan.Slot(i);
                int w = r.Width - 2 * AlbumPlan.White, h = r.Height - 2 * AlbumPlan.White, which = PictureOf(t);
                var (me, her) = (s.Look.Clone(), girl == null ? null : VillagerDb.LookOf(girl).Clone());
                Photos[key] = new Print(() => Photo(which, w, h, large ? 2 : 3, me, her, seen), ahead: true, now: _g.Dev.IsShot);
                busy++;
            }
        }
    }

    /// <summary>
    /// A place as a photograph with the two of them in it, painted larger and made smaller so that it's as fine as can be;
    /// or as a drawing in white pencil, with nobody in it yet.
    /// </summary>
    static Canvas Photo(int which, int w, int h, int k, Appearance me, Appearance? her, bool seen)
    {
        var px = Proof.Show(Scenery.Paint(which, w * k, h * k, me, friend: her), w * k, h * k, 4);
        var o = new Canvas(w, h);
        var grey = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var sum = V3.Zero;
                for (int q = 0; q < k * k; q++) { var c = px[(y * k + q / k) * w * k + x * k + q % k]; sum += new V3(c.R, c.G, c.B); }
                sum /= k * k;
                grey[y * w + x] = (sum.X * 0.3f + sum.Y * 0.59f + sum.Z * 0.11f) / 255;
                o.Px[y * w + x] = new Color((int)sum.X, (int)sum.Y, (int)sum.Z);
            }
        if (seen) return o;
        var sorted = grey.OrderBy(v => v).ToArray();
        float lo = sorted[sorted.Length / 20], hi = Math.Max(lo + 0.05f, sorted[sorted.Length * 19 / 20]);
        var (dark, light) = (Hex(0x3A3036), Hex(0x8C8078));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float G(int xx, int yy) => grey[Math.Clamp(yy, 0, h - 1) * w + Math.Clamp(xx, 0, w - 1)];
                float t = Math.Clamp((G(x, y) - lo) / (hi - lo), 0, 1), edge = MathF.Abs(G(x + 1, y) - G(x - 1, y)) + MathF.Abs(G(x, y + 1) - G(x, y - 1));
                float hatch = (x + y) % 3 == 0 ? 0.10f : 0;
                o.Px[y * w + x] = dark.Mix(light, Math.Clamp(t * 0.55f + hatch * t + edge / (hi - lo) * 0.40f, 0, 1));
            }
        return o;
    }

    // ───────────────────────── Its life ─────────────────────────

    /// <summary>here: it should be lying open, with its upper edge at top.</summary>
    public void Update(float dt, GameState s, Input input, bool here, int top)
    {
        _top = top;
        if (here && !Lying) PutDown(s);
        if (!here && Lying) TakeAway();
        Settle(dt);
        if (!Lying) return;
        Develop(s);
        if (With(_at) is { } a && FaceFor(s, a) is { } face) face.Update(dt);
        if (_t > Fall + Cover) Look(s, input);
    }

    bool _opened;

    void PutDown(GameState s)
    {
        GetReady(_top);
        (_t, _gone, _turn, _thumped) = (0, -1, -1, false);
        // The first time it opens at whoever the farmer is going out with.
        if (!_opened && Courting.Sweetheart(s) is { } own && Journeys.Of(own) is { } a) Show(Journeys.All.ToList().IndexOf(a) * 2);
        _opened = true;
        Sfx("tomefall", 0.6f);
    }

    public void TakeAway()
    {
        if (!Lying) return;
        (_gone, _snapped, _turn) = (0, false, -1);
        Sfx("tomeaway", 0.5f);
    }

    public void Settle(float dt)
    {
        _time += dt;
        if (_t < 0) return;
        if (_gone >= 0)
        {
            _gone += dt;
            if (_gone > Gone) (_t, _gone) = (-1, -1);
            return;
        }
        if (_t < Fall && _t + dt >= Fall) _thumped = true;
        _t += dt;
        if (_turn >= 0 && (_turn += dt) >= TurnTime) _turn = -1;
        _wheelRest -= dt;
    }

    void Go(int to, int pick)
    {
        to = Math.Clamp(to, 0, Spreads - 1);
        if (to == _at) return;
        (_from, _at, _turn, _snapped, _pick) = (_at, to, 0, false, pick);
        Sfx(to % 2 == 0 ? "tomepage" : "tomepage2", 0.6f);
    }

    Rectangle SlotAt(int i) { var r = Plan.Slot(i); r.Offset(Corner); return r; }
    Rectangle Ribbon(int i) => new(Corner.X + Plan.W - 4 - (_at / 2 == i ? 0 : 4), Corner.Y + 22 + i * 24, 18, 16);
    Rectangle Next => new(Corner.X + Plan.W - 26, Corner.Y + Plan.H - 24, 22, 20);
    Rectangle Back => new(Corner.X + 4, Corner.Y + Plan.H - 24, 22, 20);

    void Look(GameState s, Input input)
    {
        var m = input.Mouse;
        for (int i = 0; i < 4; i++)
            if (input.LeftPressed && Ribbon(i).Contains(m)) { Go(i * 2, 1); return; }
        if (input.LeftPressed && Next.Contains(m)) { Go(_at + 1, 0); return; }
        if (input.LeftPressed && Back.Contains(m)) { Go(_at - 1, 5); return; }
        if (input.Pressed(Keys.PageDown) || input.Wheel < 0 && _wheelRest <= 0) { _wheelRest = 0.14f; Go(_at + 1, 0); return; }
        if (input.Pressed(Keys.PageUp) || input.Wheel > 0 && _wheelRest <= 0) { _wheelRest = 0.14f; Go(_at - 1, 0); return; }
        if (input.Pressed(Keys.Home)) { Go(0, 1); return; }
        int was = _pick;
        bool open = input.Confirm && !input.LeftPressed;
        // Big one on top of two on the left, two over a big one on the right.
        if (input.MenuRight) switch (_pick) { case 0: _pick = 3; break; case 1: _pick = 2; break; case 2: _pick = 5; break; case 3: _pick = 4; break; default: if (_at < Spreads - 1) { Go(_at + 1, 0); return; } break; }
        if (input.MenuLeft) switch (_pick) { case 5: _pick = 2; break; case 4: _pick = 3; break; case 3: _pick = 0; break; case 2: _pick = 1; break; default: if (_at > 0) { Go(_at - 1, 5); return; } break; }
        if (input.MenuDown) _pick = _pick switch { 0 => 1, 3 or 4 => 5, _ => _pick };
        if (input.MenuUp) _pick = _pick switch { 1 or 2 => 0, 5 => 3, _ => _pick };
        for (int i = 0; i < AlbumPlan.Slots; i++)
            if (input.MouseInView && SlotAt(i).Contains(m))
            {
                if (input.MouseIdle < 0.1f || input.LeftPressed) _pick = i;
                open |= input.LeftPressed;
            }
        // (The card that says whose pages these are isn't a photograph.)
        if (In(_at, _pick) == null) _pick = was == 0 ? 1 : was;
        if (_pick != was) Sfx("select", 0.35f);
        if (!open || In(_at, _pick) is not { } trip) return;
        if (Journeys.Seen(s.Somebody(With(_at).Key), trip) == 0) { Sfx("fail", 0.4f); return; }
        Wants = trip;
        Sfx("page", 0.6f);
    }

    // ───────────────────────── Drawing ─────────────────────────

    static readonly Color White = Hex(0xF4EAD2), Pencil = Hex(0xA2968A), CardDark = Hex(0x2A2228);

    public void Draw(SpriteBatch sb, GameState s)
    {
        if (_t < 0 || _plan == null) return;
        var o = Corner;
        if (_gone >= 0)
        {
            if (!_snapped)
            {
                _before.Paint(sb, () => Spread(sb, s, _at, o, false));
                _snapped = true;
            }
            float t = _gone, y = -90 * t + 0.5f * 11000 * t * t;
            var mid = new Vector2(o.X + Plan.W / 2f, o.Y + Plan.H / 2f);
            sb.Draw(_before.Tex!, mid + new Vector2(0, MathF.Round(y)), null, Color.White, -t * 0.42f, mid, 1 + t * 0.2f, SpriteEffects.None, 0);
        }
        else if (_t < Fall + Cover) FallOpen(sb, s, o);
        else if (_turn >= 0) TurnOver(sb, s, o);
        else Spread(sb, s, _at, o, true);
    }

    static void Shade(SpriteBatch sb, Rectangle r) { foreach (int k in new[] { 3, 6 }) sb.Fill(new Rectangle(r.X + k, r.Y + k, r.Width, r.Height), Color.Black * 0.24f); }

    /// <summary>It comes down shut, and its cover goes over to the left while it slides to the middle.</summary>
    void FallOpen(SpriteBatch sb, GameState s, Point o)
    {
        int W = Plan.Mid, H = Plan.H;
        if (_t < Fall)
        {
            float far = 1 - _t / Fall * (_t / Fall), k = 1 + 0.35f * far;
            var r = new Rectangle((int)(o.X + Plan.W / 2f - W * k / 2), (int)(o.Y + H / 2f - H * k / 2 - 90 * far), (int)(W * k), (int)(H * k));
            sb.Fill(new Rectangle(o.X + Plan.W / 2 - W / 2 + 6, o.Y + 6, W, H), Color.Black * (0.4f * (1 - far)));
            sb.Draw(_front!.Now, r, Color.White);
            return;
        }
        float t = (_t - Fall) / Cover, slide = Eased(t), over = t * t * (2.2f - 1.2f * t);
        int fold = o.X + W - (int)MathF.Round(W / 2f * (1 - slide)), shift = fold - (o.X + W);
        var open = _after.Paint(sb, () => Spread(sb, s, _at, o, false));
        Shade(sb, new Rectangle(fold, o.Y, W, H));
        sb.Draw(open, new Rectangle(fold, 0, HighmeadowGame.ViewW - fold, HighmeadowGame.ViewH), new Rectangle(fold - shift, 0, HighmeadowGame.ViewW - fold, HighmeadowGame.ViewH), Color.White);
        float c = MathF.Cos(over * MathF.PI);
        int wide = (int)MathF.Round(MathF.Abs(c) * W);
        if (c >= 0) sb.Draw(_front!.Now, new Rectangle(fold, o.Y, wide, H), Grey(0.62f + 0.38f * c));
        else
        {
            Shade(sb, new Rectangle(fold - wide, o.Y, wide, H));
            // (The board's inside, and then the first page on it.)
            if (t < 0.86f) sb.Draw(_inside!.Now, new Rectangle(fold - wide, o.Y, wide, H), Grey(0.62f - 0.38f * c));
            else sb.Draw(open, new Rectangle(fold - wide, 0, wide, HighmeadowGame.ViewH), new Rectangle(o.X, 0, W, HighmeadowGame.ViewH), Color.White);
        }
    }

    static Color Grey(float v) => new(v, v, v);
    static float Eased(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

    void TurnOver(SpriteBatch sb, GameState s, Point o)
    {
        if (!_snapped)
        {
            _before.Paint(sb, () => Spread(sb, s, _from, o, false));
            _snapped = true;
        }
        var after = _after.Paint(sb, () => Spread(sb, s, _at, o, false));
        var before = _before.Tex!;
        int fold = o.X + Plan.Mid, vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH, reach = Plan.PageL.Width;
        bool on = _at > _from;
        Rectangle l = new(0, 0, fold, vh), r = new(fold, 0, vw - fold, vh);
        sb.Draw(on ? before : after, l, l, Color.White);
        sb.Draw(on ? after : before, r, r, Color.White);
        // One leaf goes over: narrower and narrower, and then wider on the other side.
        float c = MathF.Cos(Eased(_turn / TurnTime) * MathF.PI) * (on ? 1 : -1);
        int wide = (int)MathF.Round(MathF.Abs(c) * reach), y = o.Y + Plan.PageL.Y, h = Plan.PageL.Height;
        bool right = c > 0;
        var leaf = right ? on ? before : after : on ? after : before;
        float dark = 1 - MathF.Abs(c);
        sb.Fill(right ? new Rectangle(fold + wide, y, Math.Min(26, reach - wide), h) : new Rectangle(fold - wide - Math.Min(26, reach - wide), y, Math.Min(26, reach - wide), h), Color.Black * (0.3f * dark));
        sb.Draw(leaf, right ? new Rectangle(fold, y, wide, h) : new Rectangle(fold - wide, y, wide, h), right ? new Rectangle(fold, y, reach, h) : new Rectangle(fold - reach, y, reach, h), Grey(1 - 0.36f * dark));
    }

    LiveFace? FaceFor(GameState s, Travels a)
    {
        int i = Journeys.All.ToList().IndexOf(a);
        if (_faces[i] == null && s.Somebody(a.Key) is { } v)
        {
            _faces[i] = new LiveFace(Portraits.Of(v, VillagerDb.LookOf(v)));
            _faces[i]!.Feel(v.Hearts >= 5 ? Mood.Happy : Mood.Calm);
        }
        return _faces[i];
    }

    /// <summary>One pair of pages with what's on them. live: the chosen photograph is lifted a little.</summary>
    void Spread(SpriteBatch sb, GameState s, int at, Point o, bool live)
    {
        const int M = AlbumPlan.Margin;
        var f = Gfx.Font;
        // The ribbons come out from under the pages.
        for (int i = 0; i < 4; i++)
        {
            var r = Ribbon(i);
            var tone = Hex(AlbumArt.Ribbons[i]);
            bool on = at / 2 == i;
            sb.Fill(new Rectangle(r.X + 1, r.Y + 2, r.Width, r.Height), Color.Black * 0.35f);
            sb.Fill(r, on ? tone : tone.Mul(0.72f));
            sb.Fill(new Rectangle(r.X, r.Y, r.Width, 1), tone.Mul(1.4f));
            sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), tone.Mul(0.5f));
            string initial = Journeys.All[i].Key[..1].ToUpperInvariant();
            f.Draw(sb, initial, new Vector2(r.Right - 9, r.Y + 5), White * (on ? 1 : 0.75f));
        }
        Shade(sb, new Rectangle(o.X, o.Y, Plan.W, Plan.H));
        sb.Draw(_open!.Now, new Vector2(o.X - M, o.Y - M), Color.White);
        var girl = s.Somebody(With(at).Key);
        for (int i = 0; i < AlbumPlan.Slots; i++)
        {
            var r = SlotAt(i);
            if (In(at, i) is not { } t)
            {
                // (The card's as wide as the page allows.)
                int left = SlotAt(1).X + 2, right = SlotAt(2).Right - 2;
                WhoCard(sb, s, With(at), girl, new Rectangle(left, r.Y, right - left, r.Height));
                continue;
            }
            bool seen = Journeys.Seen(girl, t) > 0, chosen = live && i == _pick, large = AlbumPlan.Large(i);
            var caption = new Vector2(r.Center.X, r.Bottom + 3);
            if (chosen && seen) r.Y -= 1;
            var inner = new Rectangle(r.X + AlbumPlan.White, r.Y + AlbumPlan.White, r.Width - 2 * AlbumPlan.White, r.Height - 2 * AlbumPlan.White);
            if (seen)
            {
                sb.Fill(new Rectangle(r.X + 2, r.Y + (chosen ? 4 : 2), r.Width, r.Height), Color.Black * 0.42f);
                sb.Fill(r, chosen ? Hex(0xFFFBEE) : Hex(0xEFE4CC));
                sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Hex(0xC8B898));
            }
            else sb.Border(r, Pencil * (chosen ? 0.9f : 0.4f));
            if (Photos.TryGetValue(KeyOf(t, large, seen, s.Look.Key), out var p) && p.Tex is { } tex) sb.Draw(tex, inner, seen || chosen ? Color.White : Grey(0.88f));
            else
            {
                sb.Fill(inner, CardDark);
                int x = (int)(_time * 60 + i * 23) % (inner.Width + 24) - 16;
                sb.Fill(Rectangle.Intersect(inner, new Rectangle(inner.X + x, inner.Y, 12, inner.Height)), Color.White * 0.06f);
            }
            if (chosen) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xF0C050));
            // What holds it: four corners of gold paper.
            foreach (int fx in new[] { 0, 1 })
                foreach (int fy in new[] { 0, 1 })
                    for (int q = 0; q < 6; q++)
                        sb.Fill(new Rectangle(fx == 0 ? r.X - 1 : r.Right + 1 - (6 - q), fy == 0 ? r.Y - 1 + q : r.Bottom - q, 6 - q, 1), q == 5 ? Hex(0x8A6428) : seen ? Hex(0xC89A48) : Hex(0x6E5A48));
            // Its name in white ink; or in pencil, with the time of year for it.
            var ink = seen ? White : Pencil;
            var lines = f.Wrap(t.Title, r.Width + 4);
            for (int q = 0; q < Math.Min(2, lines.Count); q++) f.DrawCentered(sb, lines[q], caption + new Vector2(0, 4 + q * 8), ink);
        }
        Arrow(sb, Back, "◄", at > 0, live);
        Arrow(sb, Next, "►", at < Spreads - 1, live);
    }

    void Arrow(SpriteBatch sb, Rectangle r, string sign, bool there, bool live)
    {
        if (!there) return;
        bool over = live && _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
        Gfx.Font.DrawCentered(sb, sign, new Vector2(r.Center.X, r.Center.Y), over ? Hex(0xF0C050) : Pencil);
    }

    /// <summary>The card at the front of somebody's pages: her portrait, her name, and how many of her places they've seen.</summary>
    void WhoCard(SpriteBatch sb, GameState s, Travels a, Villager? v, Rectangle r)
    {
        var f = Gfx.Font;
        sb.Fill(new Rectangle(r.X + 2, r.Y + 2, r.Width, r.Height), Color.Black * 0.42f);
        sb.Fill(r, Hex(0xF0E2C2));
        sb.Border(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), Hex(0xC8A468));
        if (v == null) return;
        const int fw = Sprites.BustW + 2, fh = Sprites.BustH + 2;
        var frame = new Rectangle(r.X + 9, r.Center.Y - fh / 2, fw, fh);
        sb.Fill(new Rectangle(frame.X - 1, frame.Y - 1, fw + 2, fh + 2), Hex(0x3E2414));
        sb.Fill(frame, Hex(0xD9A441));
        FaceFor(s, a)?.Draw(sb, frame.X + 1, frame.Y + 1, 1);
        sb.Border(frame, Hex(0xD9A441));
        int x = frame.Right + 9, wide = r.Right - 8 - x, seen = a.Trips.Count(t => Journeys.Seen(v, t) > 0);
        Lettering.Draw(sb, v.Name, new Vector2(x, r.Y + 24), Lettering.Fit(v.Name, wide, 17), Lettering.Brown);
        var dream = f.Wrap(a.Dream, wide);
        for (int i = 0; i < dream.Count; i++) f.Draw(sb, dream[i], new Vector2(x, r.Y + 32 + i * 9), Hex(0x6A4A30));
        int y = r.Y + 38 + dream.Count * 9;
        f.Draw(sb, seen == 0 ? "Nowhere yet" : $"{seen} of {a.Trips.Length} places", new Vector2(x, y), Hex(0x3A2A1E));
        for (int i = 0; i < a.Trips.Length; i++) sb.Fill(new Rectangle(x + i * 6, y + 11, 4, 4), i < seen ? Hex(0xD9402F) : Hex(0xCDB78C));
    }
}
