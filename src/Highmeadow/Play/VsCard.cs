using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The VS screen when a boss wakes: an old storybook. It comes flying in shut, its cover falls open, and on its two
/// pages the scenery folds up as in a pop-up book: the farm at this time of year on one, the boss's own lair on the
/// other. The farmer unfolds in front of their fields and raises their best sword; the boss drops onto its page with a
/// thump and roars; a wax seal with VS is stamped on the spine; and two quills write their names underneath. At FIGHT!
/// the book burns away from the seal outwards, and there's the boss.
///
/// Everything is painted on other threads from the moment the boss wakes (<see cref="Prepare"/>), while it's still
/// speaking, so the card never holds the game up. Where things are on it follows from the time alone.
/// </summary>
public static partial class VsCard
{
    /// <summary>Who meets whom: the boss, the farmer with their best sword, and the friends beside them.</summary>
    public sealed record Meeting(MonsterKind Kind, string Title, string Epithet, Appearance Look, string? Sword, string Name, int Level, Season Season)
    {
        public IReadOnlyList<(Appearance Look, string Name)> Friends { get; init; } = Array.Empty<(Appearance, string)>();
        /// <summary>How it ended, for the book's last page (none: it's only beginning).</summary>
        public Ending? End { get; init; }
    }

    // Moments on the card, in seconds from its start.
    const float Landed = 0.20f, Opened = 0.56f, Unfold = 0.50f, FarmerUp = 0.68f, BossIn = 0.72f;
    public const float SwordUp = 0.96f, Gleam = 1.24f, BossLand = 0.92f, Roar = 1.06f, VsLand = 1.22f, Names = 1.34f, Written = 0.62f;
    /// <summary>When the letters of FIGHT! begin to land, how far apart they do, and when it's all over.</summary>
    public const float Fight = 3.7f, LetterGap = 0.055f, Over = 5.0f;
    const float Burning = 0.85f;

    static readonly Color Ground = Hex(0xEBD9AE), Gold = Hex(0xFFD86A), Ink = Hex(0x4A1410);

    // ───────────────────────── Getting it ready ─────────────────────────

    /// <summary>Everything one card needs, for a view of one size.</summary>
    sealed class Spread : IDisposable
    {
        public readonly Meeting Of;
        public readonly BookPlan P;
        public readonly Print Book, Closed, Leaf, Seal, Tails, Quill, Farmer, Arm, Boss, BossRoar, BoxL, BoxR, NameL, NameR, LineL, LineR;
        public readonly Print[] Friends, Letters;
        public readonly Task<Picture> Farm, Lair;
        public readonly Task<byte[]> Burn;
        /// <summary>What the last page needs besides, if this is the last page.</summary>
        public readonly Last? End;
        public PicturePane? Left, Right;
        /// <summary>Where the boss's feet are across its cut-out, and how much bigger than life the two are.</summary>
        public int Feet, FarmerK, BossK;
        public Point BoxAtL, BoxAtR;
        /// <summary>The book as it was when it caught fire.</summary>
        public Color[]? Page;
        public Texture2D? Ash;
        public Rectangle PageAt;
        public readonly List<Spark> Sparks = new();

        public Spread(Meeting of, int vw, int vh, bool now)
        {
            Of = of;
            var p = P = new BookPlan(vw, vh);
            var look = of.Look.Clone();
            Farm = Paint(() => Lairs.Farm(of.Season, p.PicL.Width, p.PicL.Height, look));
            Lair = Paint(() => Lairs.Of(of.Kind, p.PicR.Width, p.PicR.Height));
            Task<T> Paint<T>(Func<T> f) => now ? Task.FromResult(f()) : Task.Run(f);
            Print Do(Func<Canvas> f) => new(f, now);

            Book = Do(() => Storybook.Open(p, of.Season));
            Closed = Do(() => Storybook.Closed(p));
            Leaf = Do(() => Storybook.Leaf(p));
            var seal = new Lazy<Canvas>(() => Storybook.Seal(p.K));
            Seal = Do(() => seal.Value);
            Tails = Do(() => Storybook.Tails(p.K));
            Quill = Do(() => Storybook.Quill(p.K));
            Burn = Paint(() => BurnTimes(p));

            // The farmer as a paper figure, their sword arm on a hinge of its own.
            FarmerK = Cutouts.Fit(Sprites.BustW, Sprites.BustH, p.PicL.Width, p.PicL.Height * 0.93f);
            int rim = FarmerK >= 4 ? 4 : FarmerK == 3 ? 3 : 2;
            Farmer = Do(() => Cutouts.Of(Bust(look), FarmerK, rim));
            Arm = Do(() => Cutouts.Of(Storybook.SwordArm(Sprites.SkinTones[Math.Clamp(look.Skin, 0, Sprites.SkinTones.Length - 1)], Hex(ClothingDb.Get(look.Top)?.Main ?? 0x5A7A3A), of.Sword == null ? null : Sprites.SwordOf(of.Sword)), FarmerK, rim));
            int small = Math.Max(1, Cutouts.Sizes.LastOrDefault(k => k < FarmerK, 1));
            Friends = of.Friends.Take(3).Select(f => { var l = f.Look.Clone(); return Do(() => Cutouts.Of(Bust(l), small, rim)); }).ToArray();

            // The boss, facing left, as big as its page allows, standing and roaring.
            var (still, feet) = Sprites.BossFrame(of.Kind, 0);
            var roar = Sprites.BossFrame(of.Kind, 1).Picture;
            var (x0, y0, x1, y1) = Storybook.Bounds(still);
            var (rx0, ry0, rx1, ry1) = Storybook.Bounds(roar);
            (x0, y0, x1, y1) = (Math.Min(x0, rx0), Math.Min(y0, ry0), Math.Max(x1, rx1), Math.Max(y1, ry1));
            BossK = Cutouts.Fit(x1 - x0, y1 - y0, p.PicR.Width * 1.10f, p.PicR.Height * 0.97f);
            Feet = (x1 - feet) * BossK + rim + BossK;
            Canvas Turned(Canvas c)
            {
                var o = new Canvas(x1 - x0, y1 - y0);
                for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++) o.Set(x, y, c.Get(x1 - 1 - x, y0 + y));
                return o;
            }
            var whole = new Lazy<Canvas>(() => Cutouts.Of(Turned(still), BossK, rim, 1, 0xFFD8A0));
            Boss = Do(() => whole.Value);
            BossRoar = Do(() => Cutouts.Of(Turned(roar), BossK, rim, 1, 0xFFC890));

            // The writing: a big painted first letter, the rest of the name, and a line under it.
            bool known = Lettering.Knows(of.Name) && of.Name.Length > 0;
            BoxL = Do(() => Storybook.Initial(p, false, known ? of.Name[0] : ' '));
            BoxR = Do(() => Storybook.Initial(p, true, of.Title[0]));
            (BoxAtL, BoxAtR) = (Storybook.InitialAt(p, false), Storybook.InitialAt(p, true));
            int box = Storybook.InitialSize(p), room = p.CapL.Width - box - (int)(9 * p.K);
            Canvas Name(string text, Ink ink) => Written(text.Length > 1 ? text[1..] : " ", Lettering.Fit(text.Length > 1 ? text[1..] : text, room, (int)(24 * p.K), 9), ink);
            Canvas Line(string text, int less = 0) => Written(text, Lettering.Fit(text, room - less, Math.Max(10, (int)(13 * p.K)), 8), Lettering.Brown);
            NameL = Do(() => known ? Name(of.Name, Lettering.Brown) : new Canvas(1, 1));
            NameR = Do(() => Name(of.Title, Lettering.Blood));
            LineL = Do(() => Line(of.End?.Tale ?? Under(of), of.End == null ? 0 : (int)(7 * p.K)));
            LineR = Do(() => Line(of.End?.When ?? of.Epithet));
            if (of.End is { } ending)
                End = new Last(ending, p, Do, () => Cutouts.Of(Bust(look, Mood.Happy), FarmerK, rim), whole, seal, 2.2f + p.K);

            int size = Lettering.Fit("FIGHT!", (int)(vw * 0.86f), (int)(vh * 0.27f), 24);
            Letters = "FIGHT!".Select(ch => Do(() => Storybook.Crop(Lettering.Paint(ch.ToString(), size, Lettering.BigGold).Picture))).ToArray();
        }

        static string Under(Meeting of) => of.Friends.Count switch
        {
            0 => $"farmer of the valley, level {of.Level}",
            1 when Lettering.Knows(of.Friends[0].Name) => $"level {of.Level}, with {of.Friends[0].Name}",
            1 => $"level {of.Level}, with a friend",
            var n => $"level {of.Level}, with {n} friends",
        };

        static Canvas Bust(Appearance look, Mood mood = Mood.Cross)
        {
            var sheet = Sprites.PaintBust(new BustLook("farmer", look, BustScene.Adventurer), mood);
            var one = new Canvas(Sprites.BustW, Sprites.BustH);
            for (int y = 0; y < one.H; y++) Array.Copy(sheet.Px, y * sheet.W, one.Px, y * one.W, one.W);
            return one;
        }

        /// <summary>A line of writing as a picture, its letters standing on a line two thirds of the way down.</summary>
        static Canvas Written(string text, int px, Ink ink)
        {
            var (pic, line) = Lettering.Paint(text, px, ink);
            int even = line + line % 2;
            var c = new Canvas(pic.W, even * 3 / 2);
            c.Blit(pic, 0, even - line);
            return c;
        }

        public IEnumerable<Print> Prints => new[] { Book, Closed, Leaf, Seal, Tails, Quill, Farmer, Arm, Boss, BossRoar, BoxL, BoxR, NameL, NameR, LineL, LineR }.Concat(Friends).Concat(Letters).Concat(End?.Prints ?? Array.Empty<Print>());

        /// <summary>Hangs a picture up as soon as it's painted; false if there was nothing to do.</summary>
        public bool Hang()
        {
            if (Left == null && Farm.IsCompletedSuccessfully) { Left = new PicturePane(Farm.Result); return true; }
            if (Right == null && Lair.IsCompletedSuccessfully) { Right = new PicturePane(Lair.Result); return true; }
            return false;
        }

        public void Dispose()
        {
            foreach (var p in Prints) p.Dispose();
            End?.Dispose();
            Left?.Dispose();
            Right?.Dispose();
            Ash?.Dispose();
        }
    }

    static Spread? _spread;
    static float _last = -1;

    /// <summary>
    /// Has the card painted while the boss is still rising. now: here and at once, for looks at it in the middle.
    /// </summary>
    public static void Prepare(Meeting of, int vw, int vh, bool now = false)
    {
        Drop();
        _spread = new Spread(of, vw, vh, now);
    }

    /// <summary>Uploads what's been painted, a piece at a time, before the card is shown.</summary>
    public static void Warm()
    {
        if (_spread is not { } s) return;
        foreach (var p in s.Prints) if (p.Waiting) { _ = p.Tex; return; }
        if (s.Hang()) return;
        if (s.Left?.Hang() == true) return;
        s.Right?.Hang();
    }

    /// <summary>Lets go of it all.</summary>
    public static void Drop()
    {
        _spread?.Dispose();
        _spread = null;
        _last = -1;
    }

    // ───────────────────────── The card ─────────────────────────

    /// <param name="k">Seconds since the card came in; from <see cref="Fight"/> on it burns, and at <see cref="Over"/> it's gone.</param>
    /// <param name="view">Where the game's view is painted, to go back to after painting the book on its own.</param>
    public static void Draw(SpriteBatch sb, int vw, int vh, float k, RenderTarget2D view)
    {
        if (_spread is not { } s) return;
        if (s.P.ViewW != vw || s.P.ViewH != vh)
        {
            // The window changed its size: the same card again, to fit.
            Prepare(s.Of, vw, vh);
            s = _spread!;
        }
        while (s.Hang()) { }
        float dt = _last < 0 ? 0 : Math.Clamp(k - _last, 0, 0.1f), fight = k - Fight;
        _last = k;
        s.Left?.Update(dt);
        s.Right?.Update(dt);

        float dim = Ease(k / 0.3f) * (fight < 0 ? 1 : 1 - Ease(fight / (Burning * 0.9f)));
        sb.Fill(new Rectangle(0, 0, vw, vh), new Color(18, 8, 14) * (0.74f * dim));
        if (fight < 0) Pages(sb, s, k);
        else
        {
            if (s.Page == null) Catch(sb, s, view, b => Pages(b, s, Fight - 0.001f));
            Burn(sb, s, fight, dt);
            Letters(sb, s, vw, vh, fight, Over - k);
        }
    }

    /// <summary>The book: flying in, falling open, and all that stands up in it.</summary>
    static void Pages(SpriteBatch sb, Spread s, float k)
    {
        var p = s.P;
        int half = p.Book.Width / 2;
        float turn = Smooth((k - Landed) / (Opened - Landed));
        // Shut, it lies in the middle; as the cover falls open the spine moves there.
        int spine = p.Book.X + half + (int)MathF.Round(-half / 2f * (1 - turn));
        int top = p.Book.Y + (int)MathF.Round((1 - OutBack(k / Landed)) * (p.ViewH - p.Book.Y + 20)) + Jolt(k);
        if (k < Opened + 0.12f)
        {
            Opening(sb, s, k, spine, top, half);
            if (k < Unfold) return;
        }
        else Shadow(sb, new Rectangle(p.Book.X, top, p.Book.Width, p.Book.Height), p.K);
        if (s.Book.Tex is not { } book) return;
        var at = new Point(p.Book.X, top);
        Rectangle picL = Moved(p.PicL, at), picR = Moved(p.PicR, at);
        bool open = k >= Opened;
        if (open)
        {
            // Under the pictures the paper is bare.
            sb.Fill(picL, Ground);
            sb.Fill(picR, Ground);
        }
        else sb.Fill(picR, Ground);

        float sway = MathF.Sin((k - Unfold) * 0.8f) * 6 * p.K;
        Func<int, float> Up(PicturePane pane, float from) => i => Pop((k - from - i * 0.26f / pane.Count) / 0.26f);
        if (open && s.Left is { } l) l.Draw(sb, picL, 0, l.Count - 1, sway, Up(l, Opened));
        // (While it swings up the sword is behind the paper, or it would sweep across the other page.)
        bool swinging = k < SwordUp + Swing;
        if (open && swinging) SwordArm(sb, s, picL, k);
        if (s.Right is { } r) r.Draw(sb, picR, 0, r.Count - 1, -sway, Up(r, Unfold));
        if (open) sb.Draw(book, new Rectangle(at.X, at.Y, book.Width, book.Height), Color.White);
        else sb.Draw(book, new Rectangle(at.X + half, at.Y, half, book.Height), new Rectangle(half, 0, half, book.Height), Color.White);

        if (open)
        {
            Farmer(sb, s, picL, k, !swinging);
            // (What hangs below the window as the arm swings up is behind the page again.)
            int low = p.PicL.Bottom;
            sb.Draw(book, new Rectangle(at.X, at.Y + low, half, book.Height - low), new Rectangle(0, low, half, book.Height - low), Color.White);
        }
        Boss(sb, s, picR, k);
        if (open && s.Left is { } lf) lf.Draw(sb, picL, lf.Count - 1, lf.Count, sway, Up(lf, Opened));
        if (s.Right is { } rf) rf.Draw(sb, picR, rf.Count - 1, rf.Count, -sway, Up(rf, Unfold));
        Shout(sb, s, picR, k);
        Captions(sb, s, at, k);
        Seal(sb, s, at, k);
        Motes(sb, s, at, k);
        if (k < Opened + 0.12f) Leaves(sb, s, k, spine, top, half);
    }

    static Rectangle Moved(Rectangle r, Point by) => new(r.X + by.X, r.Y + by.Y, r.Width, r.Height);

    /// <summary>The whole book jumps when something lands on it.</summary>
    static int Jolt(float k)
    {
        int j = 0;
        foreach (var (at, by) in new[] { (Landed, 3f), (BossLand, 5f), (VsLand, 6f) })
            if (k >= at && k < at + 0.3f) j += (int)MathF.Round(MathF.Cos((k - at) * 42) * by * (1 - (k - at) / 0.3f));
        return j;
    }

    static void Shadow(SpriteBatch sb, Rectangle book, float K)
    {
        for (int i = 3; i >= 1; i--) sb.Fill(new Rectangle(book.X - i * 2 + (int)(5 * K), book.Y + (int)(9 * K) - i * 2, book.Width + i * 4, book.Height + i * 4), Color.Black * 0.16f);
    }

    // ───────────────────────── Opening it ─────────────────────────

    static void Opening(SpriteBatch sb, Spread s, float k, int spine, int top, int half)
    {
        var p = s.P;
        if (s.Closed.Tex is not { } cover) return;
        if (k < Landed)
        {
            // Shut, spinning a little as it comes up.
            float turn = (1 - OutBack(k / Landed)) * 0.5f;
            var mid = new Vector2(spine + half / 2f, top + p.Book.Height / 2f);
            var o = new Vector2(cover.Width / 2f, cover.Height / 2f);
            sb.Draw(cover, mid + new Vector2(6, 10) * p.K, null, Color.Black * 0.4f, turn, o, 1, SpriteEffects.None, 0);
            sb.Draw(cover, mid, null, Color.White, turn, o, 1, SpriteEffects.None, 0);
            return;
        }
        Shadow(sb, new Rectangle(spine, top, half, p.Book.Height), p.K);
        if (s.Book.Tex is not { } book) return;
        // What lies under the cover: the right-hand page, still bare.
        sb.Fill(Moved(p.PicR, new Point(spine - half, top)), Ground);
        sb.Draw(book, new Rectangle(spine, top, half, book.Height), new Rectangle(half, 0, half, book.Height), Color.White);
        if (k < Unfold) Leaves(sb, s, k, spine, top, half);
    }

    /// <summary>The cover and two loose pages turning over from right to left.</summary>
    static void Leaves(SpriteBatch sb, Spread s, float k, int spine, int top, int half)
    {
        if (s.Closed.Tex is not { } cover || s.Book.Tex is not { } book || s.Leaf.Tex is not { } leaf) return;
        float Turn(float late) => Smooth((k - Landed - late) / (Opened - Landed)) * MathF.PI;
        float over = Turn(0);
        // Those that have turned past the middle lie under the ones still coming.
        void Cover()
        {
            if (over < MathF.PI / 2) Flap(sb, cover, new Rectangle(0, 0, cover.Width, cover.Height), false, spine, top, half, over, 0);
            else
            {
                Flap(sb, leaf, leaf.Bounds, true, spine, top + s.P.Cover, half - s.P.Cover - s.P.Edge, over, 0);
                Flap(sb, book, new Rectangle(0, 0, half, book.Height), true, spine, top, half, over, 0);
            }
        }
        float first = Turn(0.05f), second = Turn(0.10f);
        void Loose(float a) { if (a > 0.02f && a < MathF.PI - 0.02f) Flap(sb, leaf, leaf.Bounds, a > MathF.PI / 2, spine, top + s.P.Cover, leaf.Width, a, 0.55f); }
        if (over > MathF.PI / 2) { Cover(); Loose(first); Loose(second); }
        else { Loose(second); Loose(first); Cover(); }
    }

    /// <summary>
    /// A leaf standing at an angle to the page (0: lying on the right, pi: on the left), in strips from the spine out:
    /// what's raised is nearer, so it's bigger. bend curls a loose page.
    /// </summary>
    static void Flap(SpriteBatch sb, Texture2D t, Rectangle src, bool back, int spine, int top, int width, float angle, float bend)
    {
        const int n = 60;
        float x = spine, high = 0;
        for (int i = 0; i < n; i++)
        {
            float u = (i + 0.5f) / n, a = Math.Clamp(angle - bend * MathF.Sin(angle) * (u - 0.4f), 0, MathF.PI), step = width / (float)n;
            float near = 1 + 0.30f * high / width, to = x + MathF.Cos(a) * step * near;
            high += MathF.Sin(a) * step;
            int l = (int)MathF.Round(Math.Min(x, to)), r = Math.Max(l + 1, (int)MathF.Round(Math.Max(x, to)));
            x = to;
            int tall = (int)(src.Height * near), sx = (int)(src.Width * i / (float)n), sw = Math.Max(1, (int)(src.Width * (i + 1) / (float)n) - sx);
            if (back) sx = src.Width - sx - sw;
            float light = back ? 0.66f + 0.34f * MathF.Pow(MathF.Abs(MathF.Cos(a)), 0.6f) : 0.55f + 0.45f * MathF.Cos(a);
            sb.Draw(t, new Rectangle(l, top - (int)(high * 0.16f) - (tall - src.Height) / 2, r - l, tall), new Rectangle(src.X + sx, src.Y, sw, src.Height), new Color(light, light, light));
        }
    }

    // ───────────────────────── Who stands on the pages ─────────────────────────

    /// <summary>A cut-out standing on its lower edge, no lower than the window's: tall 1 is upright, less is folding up.</summary>
    static void Stand(SpriteBatch sb, Texture2D t, int x, int bottom, int cut, float tall, float wide, Color c)
    {
        int h = (int)(t.Height * tall), w = (int)(t.Width * wide), y = bottom - h, seen = Math.Min(h, cut - y);
        if (seen <= 0) return;
        sb.Draw(t, new Rectangle(x + (t.Width - w) / 2, y, w, seen), new Rectangle(0, 0, t.Width, (int)(seen / tall)), c);
    }

    /// <summary>The same, for those further back: they stay inside the picture.</summary>
    static void StandInside(SpriteBatch sb, Texture2D t, int x, int bottom, Rectangle pic, float tall, Color c)
    {
        int h = (int)(t.Height * tall), y = bottom - h, top = Math.Max(y, pic.Y), l = Math.Max(x, pic.X), r = Math.Min(x + t.Width, pic.Right), low = Math.Min(bottom, pic.Bottom);
        if (r <= l || low <= top) return;
        sb.Draw(t, new Rectangle(l, top, r - l, low - top), new Rectangle(l - x, (int)((top - y) / tall), r - l, (int)((low - top) / tall)), c);
    }

    const float Swing = 0.2f;

    static int Breath(float k) => MathF.Sin(k * 2.6f) > 0.2f ? 1 : 0;
    static int FarmerX(Rectangle pic, Texture2D body) => pic.X + (int)(pic.Width * 0.385f) - body.Width / 2;

    /// <summary>The arm with the sword swings up from behind them, a little too far, and back; a gleam runs along it.</summary>
    static void SwordArm(SpriteBatch sb, Spread s, Rectangle pic, float k, (float Turn, int Up)? held = null)
    {
        if (k < SwordUp || s.Arm.Tex is not { } arm || s.Farmer.Tex is not { } body) return;
        float K = s.P.K, q = (k - SwordUp) / Swing, turn = q < 1 ? MathHelper.Lerp(1.9f, -0.16f, OutQuad(q)) : -0.16f * MathF.Exp(-(q - 1) * 2.4f) * MathF.Cos((q - 1) * 3.2f);
        if (held is { } h) turn = h.Turn;
        if (MathF.Abs(turn) < 0.02f) turn = 0;
        float rim = (arm.Width - (Storybook.ArmW + 2) * s.FarmerK) / 2f;
        Vector2 On(Vector2 v) => (v + Vector2.One) * s.FarmerK + new Vector2(rim);
        var hinge = On(Storybook.Elbow);
        var at = new Vector2(FarmerX(pic, body) + (int)(body.Width * 0.77f), pic.Bottom - (int)(3 * K) - Breath(k) - (held?.Up ?? 0));
        sb.Draw(arm, at + new Vector2(5, 4) * K, null, Color.Black * 0.32f, turn, hinge, 1, SpriteEffects.None, 0);
        sb.Draw(arm, at, null, Color.White, turn, hinge, 1, SpriteEffects.None, 0);
        if (s.Of.Sword == null || held != null) return;
        var tip = at + Turned(On(Storybook.SwordTip) - hinge, turn);
        foreach (float from in new[] { Gleam, Gleam + 1.5f })
        {
            float g = (k - from) / 0.24f;
            if (g is >= 0 and < 1) Star(sb, Vector2.Lerp(at + Turned(On(new Vector2(24.5f, 35)) - hinge, turn), tip, g), 5 * K, Color.White);
            else if (g is >= 1 and < 2.6f) Star(sb, tip, (16 * K + 2) * MathF.Sin(MathF.PI * MathF.Min(1, (g - 1) / 1.6f + 0.18f)), Color.White);
        }
    }

    static void Farmer(SpriteBatch sb, Spread s, Rectangle pic, float k, bool arm)
    {
        if (s.Farmer.Tex is not { } body) return;
        float K = s.P.K, up = Pop((k - FarmerUp) / 0.24f);
        int cut = pic.Bottom, x = FarmerX(pic, body), low = cut + s.FarmerK * 2 + 4 - Breath(k);
        // Friends stand behind, at both sides.
        for (int i = 0; i < s.Friends.Length; i++)
        {
            if (s.Friends[i].Tex is not { } friend) continue;
            float fu = Pop((k - FarmerUp - 0.1f - i * 0.07f) / 0.24f);
            if (fu <= 0) continue;
            float at = i switch { 0 => 0.15f, 1 => 0.69f, _ => 0.93f };
            int fx = pic.X + (int)(pic.Width * at) - friend.Width / 2, fy = cut - (int)(pic.Height * 0.10f);
            StandInside(sb, friend, fx + (int)(4 * K), fy + 2, pic, fu, Color.Black * 0.3f);
            StandInside(sb, friend, fx, fy, pic, fu, new Color(218, 212, 224));
        }
        if (up <= 0) return;
        if (arm) SwordArm(sb, s, pic, k);
        Stand(sb, body, x + (int)(5 * K), low + 2, cut, up, 1, Color.Black * 0.32f);
        Stand(sb, body, x, low, cut, up, 1, Color.White);
    }

    static void Boss(SpriteBatch sb, Spread s, Rectangle pic, float k)
    {
        bool roars = k is >= Roar and < Roar + 0.62f || k is >= 2.75f and < 3.25f;
        if ((roars ? s.BossRoar.Tex : s.Boss.Tex) is not { } t || k < BossIn) return;
        float K = s.P.K;
        bool flies = Flies(s.Of.Kind);
        var (x, ground) = BossAt(s, pic, t);
        float fall = Math.Clamp((k - BossIn) / (BossLand - BossIn), 0, 1), drop = (1 - fall * fall) * (pic.Height + t.Height * 0.4f);
        float q = (k - BossLand) / 0.3f, squash = flies || q is < 0 or > 1 ? 0 : MathF.Cos(q * 9) * (1 - q) * 0.13f;
        int shake = roars ? (int)MathF.Round(MathF.Sin(k * 90) * 1.6f) : 0, breath = !roars && MathF.Sin(k * 2.1f + 1) > 0.3f ? 1 : 0;
        int bob = flies && k > BossLand ? (int)MathF.Round(MathF.Sin((k - BossLand) * 2.8f) * 4 * K) : 0;
        int bottom = ground - (int)drop + bob;
        // Its shadow on the page behind, then itself.
        int far = (int)((5 + drop * 0.05f) * K);
        Stand(sb, t, x - far, bottom + far / 2, pic.Bottom, 1 - squash, 1 + squash, Color.Black * 0.32f);
        Stand(sb, t, x + shake, bottom, 9999, 1 - squash + breath / (float)t.Height, 1 + squash, Color.White);
        // Dust where it came down.
        if (q is >= 0 and < 1.8f)
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1 : 1, v = 0.4f + H(i, 5), life = q / 1.8f, r = (4 + 9 * H(i, 6)) * K * (0.6f + life);
                Puff(sb, new Vector2(pic.X + pic.Width * 0.52f + side * (t.Width * 0.2f + OutQuad(life) * 90 * K * v), pic.Bottom - 6 * K - OutQuad(life) * 24 * K * H(i, 7)), r, Hex(0xE8DCC4), 0.6f * (1 - life));
            }
    }

    /// <summary>Where the boss's cut-out stands: its left edge, and the ground under it.</summary>
    static (int X, int Ground) BossAt(Spread s, Rectangle pic, Texture2D t)
    {
        int ground = pic.Bottom - (int)(pic.Height * 0.045f) + s.BossK;
        if (Flies(s.Of.Kind)) ground -= (int)(pic.Height * 0.05f);
        int x = pic.X + (int)(pic.Width * 0.52f) - s.Feet;
        // (The widest ones are as wide as the page: kept in the middle of it, so neither side is lost.)
        x = Math.Clamp(x, pic.X - (int)(pic.Width * 0.05f), Math.Max(pic.X - (int)(pic.Width * 0.05f), pic.Right + (int)(pic.Width * 0.05f) - t.Width));
        if (t.Width > pic.Width * 0.96f) x = pic.X + (pic.Width - t.Width) / 2;
        return (x, ground);
    }

    static bool Flies(MonsterKind kind) => kind is MonsterKind.StormRoc or MonsterKind.MoonMoth or MonsterKind.HiveEmpress or MonsterKind.WraithLord;

    /// <summary>The roar, as a pen would draw it: strokes of ink bursting out round the boss's head.</summary>
    static void Shout(SpriteBatch sb, Spread s, Rectangle pic, float k)
    {
        foreach (float from in new[] { Roar, 2.75f })
        {
            float q = (k - from) / 0.42f;
            if (q is < 0 or >= 1) continue;
            var c = new Vector2(pic.X + pic.Width * 0.46f, pic.Y + pic.Height * 0.42f);
            float reach = MathF.Sqrt(pic.Width * pic.Width + pic.Height * pic.Height) * 0.5f;
            for (int i = 0; i < 30; i++)
            {
                float a = (i + H(i, 3) * 0.7f) * MathF.Tau / 30, start = 0.62f + 0.22f * H(i, 4) + q * 0.4f, end = start + (0.24f + 0.2f * H(i, 8)) * (1 - q * 0.7f);
                var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
                // Thick outside, running to a point towards the head; only as far as the page goes.
                for (float t = start; t < end; t += 1.2f / reach)
                {
                    var at = c + d * t * reach;
                    int w = 1 + (int)((t - start) / (end - start) * 3.4f * s.P.K);
                    if (at.X < pic.X + 1 || at.Y < pic.Y + 1 || at.X + w > pic.Right - 1 || at.Y + w > pic.Bottom - 1) break;
                    sb.Fill(new Rectangle((int)at.X, (int)at.Y, w, w), Hex(0xFFF6DC) * (0.92f * (1 - q * q)));
                }
            }
        }
    }

    // ───────────────────────── The writing and the seal ─────────────────────────

    static void Captions(SpriteBatch sb, Spread s, Point book, float k, float? lines = null)
    {
        var p = s.P;
        float q = (k - Names) / 0.16f;
        if (q <= 0) return;
        foreach (bool right in new[] { false, true })
        {
            var box = (right ? s.BoxR : s.BoxL).Tex;
            var at = right ? s.BoxAtR : s.BoxAtL;
            if (box == null) continue;
            float grown = Pop(q);
            var mid = new Vector2(book.X + at.X + box.Width / 2f, book.Y + at.Y + box.Height / 2f);
            sb.Draw(box, mid, null, Color.White, 0, new Vector2(box.Width / 2f, box.Height / 2f), grown >= 0.98f && q > 1 ? 1 : grown, SpriteEffects.None, 0);
            // The two lines beside it, as far as the pen has got.
            int x = book.X + at.X + box.Width + (int)(5 * p.K), y = book.Y + at.Y;
            float w = lines ?? (k - Names - 0.08f) / Written, first = lines != null ? 1 : Math.Clamp(w / 0.55f, 0, 1), second = lines != null ? Math.Clamp(w, 0, 1) : Math.Clamp((w - 0.55f) / 0.45f, 0, 1);
            var name = (right ? s.NameR : s.NameL).Tex;
            var line = (right ? s.LineR : s.LineL).Tex;
            if (name == null || line == null) continue;
            // (The pictures of the writing have a margin of four pixels and room for tails.)
            int nameY = y + (int)(box.Height * 0.51f), lineY = y + box.Height - (int)p.K;
            if (!right && name.Width == 1)
            {
                // A name with letters the pen doesn't know: the game's own small letters, twice as big.
                Gfx.Font.Draw(sb, s.Of.Name, new Vector2(x, y + 4), Hex(0x3A2114) * first, 2);
            }
            else sb.Draw(name, new Vector2(x - 4, nameY - name.Height * 2 / 3), new Rectangle(0, 0, (int)(name.Width * first), name.Height), Color.White);
            sb.Draw(line, new Vector2(x - 4, lineY - line.Height * 2 / 3), new Rectangle(0, 0, (int)(line.Width * second), line.Height), Color.White);
            // The quill that writes them.
            if (s.Quill.Tex is { } quill && w < 1.5f && (lines == null || w > 0))
            {
                var ink = second <= 0 ? new Vector2(x + (name.Width - 8) * first, nameY) : new Vector2(x + (line.Width - 8) * second, lineY);
                float away = Math.Max(0, w - 1) * 2;
                ink += new Vector2(0, -MathF.Abs(MathF.Sin(k * 46)) * 4 * p.K) + new Vector2(60, -90) * (away * away * p.K);
                sb.Draw(quill, new Vector2(ink.X - 1, ink.Y - quill.Height + 2), Color.White * (1 - away));
            }
        }
    }

    static void Seal(SpriteBatch sb, Spread s, Point book, float k)
    {
        if (k < VsLand - 0.1f || s.Seal.Tex is not { } seal) return;
        var p = s.P;
        var c = new Vector2(book.X + p.Book.Width / 2, book.Y + p.PicL.Y + p.PicL.Height * 0.50f);
        float q = (k - VsLand) / 0.1f, size = q < 0 ? MathHelper.Lerp(3.4f, 1, (q + 1) * (q + 1)) : 1 - 0.10f * MathF.Exp(-q * 1.2f) * MathF.Cos(q * 2.4f);
        if (MathF.Abs(size - 1) < 0.015f) size = 1;
        var o = new Vector2(seal.Width / 2, seal.Height / 2);
        if (q >= 0 && s.Tails.Tex is { } tails)
            sb.Draw(tails, c + new Vector2(-tails.Width / 2, 14 * p.K), new Rectangle(0, 0, tails.Width, (int)(tails.Height * OutQuad(q / 2.2f))), Color.White);
        sb.Draw(seal, c + new Vector2(2, 5) * p.K * (q < 0 ? 1 - q * 2 : 1), null, Color.Black * 0.38f, 0, o, size, SpriteEffects.None, 0);
        sb.Draw(seal, c, null, Color.White * Math.Clamp(q + 1.6f, 0, 1), 0, o, size, SpriteEffects.None, 0);
        // Wax splashes out where it's pressed down.
        float w = (k - VsLand) / 0.55f;
        if (w is >= 0 and < 1)
            for (int i = 0; i < 26; i++)
            {
                float a = i * MathF.Tau / 26 + H(i, 1), far = (44 + OutQuad(w) * (22 + 60 * H(i, 2))) * p.K, r = Math.Max(1, (1 + 3 * H(i, 9)) * p.K * (1 - w));
                var at = c + new Vector2(MathF.Cos(a) * far, MathF.Sin(a) * far * 0.86f + w * w * 34 * p.K);
                sb.Fill(new Rectangle((int)at.X, (int)at.Y, (int)MathF.Ceiling(r), (int)MathF.Ceiling(r)), i % 3 == 0 ? Hex(0xE8604A) : Hex(0xA81C20));
            }
        // Now and then the gold catches the light.
        float g = (k - VsLand - 0.5f) % 1.7f / 0.34f;
        if (k > VsLand + 0.5f && g < 1) Star(sb, c + new Vector2(-24 + 12 * ((int)((k - VsLand) / 1.7f) % 4), -15) * p.K, 7 * p.K * MathF.Sin(MathF.PI * g), Color.White);
    }

    /// <summary>Specks of gold drifting up off the pages of a tale that's coming true.</summary>
    static void Motes(SpriteBatch sb, Spread s, Point book, float k)
    {
        for (int i = 0; i < 34; i++)
        {
            float born = Opened + 0.1f * H(i, 20) + (i > 18 ? H(i, 21) * 2.4f : 0), life = 1.5f + 1.6f * H(i, 22), q = (k - born) / life;
            if (q is < 0 or >= 1) continue;
            float x = book.X + s.P.Book.Width * (0.04f + 0.92f * H(i, 23)) + MathF.Sin(q * 7 + i) * 5, y = book.Y + s.P.Book.Height * (0.95f - 0.55f * H(i, 24)) - OutQuad(q) * 120 * s.P.K;
            float a = MathF.Sin(MathF.PI * q) * (0.65f + 0.35f * MathF.Sin(k * 9 + i * 2));
            sb.Fill(new Rectangle((int)x, (int)y, 1, 1), Gold * a);
            if (i % 3 == 0) { sb.Fill(new Rectangle((int)x - 1, (int)y, 3, 1), Glow(Gold) * (a * 0.6f)); sb.Fill(new Rectangle((int)x, (int)y - 1, 1, 3), Glow(Gold) * (a * 0.6f)); }
        }
    }

    // ───────────────────────── FIGHT! ─────────────────────────

    struct Spark { public Vector2 At, Vel; public float Life; public byte Tone; }

    /// <summary>When the fire reaches each spot of the book, from the seal outwards, eating faster here than there.</summary>
    static byte[] BurnTimes(BookPlan p)
    {
        var at = Around(p);
        int w = at.Width, h = at.Height;
        var map = new byte[w * h];
        float cx = p.Book.X + p.Book.Width / 2f - at.X, cy = p.Book.Y + p.PicL.Y + p.PicL.Height * 0.5f - at.Y, far = MathF.Sqrt(cx * cx + cy * cy * 1.7f);
        Parallel.For(0, h, Easel.Hands, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float dx = x - cx, dy = (y - cy) * 1.3f, d = MathF.Sqrt(dx * dx + dy * dy) / far;
                float v = d * 0.72f + (N.F(x / 46f, y / 46f, 5, 4) - 0.5f) * 0.56f + 0.13f + (N.V(x / 3f, y / 3f, 6) - 0.5f) * 0.03f;
                map[y * w + x] = (byte)Math.Clamp(v * 250, 1, 250);
            }
        });
        return map;
    }

    /// <summary>The book and what stands out over its edges.</summary>
    static Rectangle Around(BookPlan p)
    {
        int m = (int)(22 * p.K);
        return Rectangle.Intersect(new Rectangle(p.Book.X - m, p.Book.Y - m, p.Book.Width + 2 * m, p.Book.Height + 2 * m), new Rectangle(0, 0, p.ViewW, p.ViewH));
    }

    /// <summary>The moment it catches fire: the open book is painted once more, by itself, and its pixels kept to burn.</summary>
    static void Catch(SpriteBatch sb, Spread s, RenderTarget2D view, Action<SpriteBatch> paint)
    {
        var gd = sb.GraphicsDevice;
        s.PageAt = Around(s.P);
        using var layer = new RenderTarget2D(gd, s.P.ViewW, s.P.ViewH);
        sb.End();
        gd.SetRenderTarget(layer);
        gd.Clear(Color.Transparent);
        sb.Begin(samplerState: SamplerState.PointClamp);
        paint(sb);
        sb.End();
        gd.SetRenderTarget(view);
        sb.Begin(samplerState: SamplerState.PointClamp);
        s.Page = new Color[s.PageAt.Width * s.PageAt.Height];
        layer.GetData(0, s.PageAt, s.Page, 0, s.Page.Length);
        s.Ash = new Texture2D(gd, s.PageAt.Width, s.PageAt.Height);
    }

    static readonly Color[] Ember = { Hex(0xFFFBD8), Hex(0xFFE678), Hex(0xFFB030), Hex(0xF26A1C), Hex(0xB42C10), Hex(0x5E140C) };
    static Color[] _ash = Array.Empty<Color>();

    static void Burn(SpriteBatch sb, Spread s, float fight, float dt)
    {
        if (s.Page is not { } page || s.Ash is not { } tex || !s.Burn.IsCompletedSuccessfully) return;
        var map = s.Burn.Result;
        int w = s.PageAt.Width, h = s.PageAt.Height;
        float now = Math.Clamp(fight / Burning, -0.2f, 1.2f) * 268 - 6;
        if (now < 256)
        {
            if (_ash.Length != page.Length) _ash = new Color[page.Length];
            var ash = _ash;
            int flick = (int)(fight * 60);
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var c = page[i];
                    float d = map[i] - now;
                    if (c.A == 0 || d <= 0) { ash[i] = default; continue; }
                    if (d < 9)
                    {
                        // The glowing edge; the shadow round the book (half see-through) doesn't burn.
                        if (c.A < 250) { ash[i] = default; continue; }
                        ash[i] = Ember[Math.Clamp((int)(d * 0.62f + ((x * 7 + y * 13 + flick) & 3) * 0.4f), 0, 5)];
                    }
                    else if (d < 34)
                    {
                        // Browned and black beside it.
                        float q = (d - 9) / 25;
                        ash[i] = new Color((byte)(c.R * (0.16f + 0.84f * q)), (byte)(c.G * (0.08f + 0.92f * q)), (byte)(c.B * (0.06f + 0.94f * q * q)), c.A);
                    }
                    else ash[i] = c;
                }
            });
            GlUpload.Set(tex, null, ash);
            int shake = fight < 0 ? 0 : (int)MathF.Round(MathF.Sin(fight * 70) * 3 * MathF.Max(0, 1 - fight * 3));
            sb.Draw(tex, new Vector2(s.PageAt.X + shake, s.PageAt.Y), Color.White);
            // Sparks fly up from the edge of the fire.
            var r = Random.Shared;
            for (int n = 0; n < 900 && s.Sparks.Count < 260; n++)
            {
                int i = r.Next(page.Length);
                if (page[i].A < 250 || map[i] - now is < 0 or > 6) continue;
                s.Sparks.Add(new Spark { At = new Vector2(s.PageAt.X + i % w, s.PageAt.Y + i / w), Vel = new Vector2(r.NextSingle() * 60 - 30, -30 - r.NextSingle() * 90), Life = 0.4f + r.NextSingle() * 0.7f, Tone = (byte)r.Next(1, 5) });
            }
        }
        for (int i = s.Sparks.Count - 1; i >= 0; i--)
        {
            var p = s.Sparks[i];
            p.Life -= dt;
            if (p.Life <= 0) { s.Sparks.RemoveAt(i); continue; }
            p.Vel.X += (Random.Shared.NextSingle() - 0.5f) * 400 * dt;
            p.At += p.Vel * dt;
            s.Sparks[i] = p;
            int size = p.Life > 0.5f ? 2 : 1;
            sb.Fill(new Rectangle((int)p.At.X, (int)p.At.Y, size, size), Ember[p.Tone] * Math.Min(1, p.Life * 3));
        }
    }

    /// <summary>FIGHT!, a letter at a time, each slamming down from huge.</summary>
    static void Letters(SpriteBatch sb, Spread s, int vw, int vh, float fk, float left)
    {
        var letters = s.Letters.Select(l => l.Tex).ToArray();
        if (letters.Any(l => l == null)) return;
        const int gap = 2;
        float leave = Math.Clamp(1 - left / 0.3f, 0, 1), fa = 1 - leave * leave;
        int wide = letters.Sum(l => l!.Width + gap) - gap, tall = letters.Max(l => l!.Height);
        float x = vw / 2f - wide / 2f;
        for (int i = 0; i < letters.Length; i++)
        {
            var t = letters[i]!;
            var mid = new Vector2(x + t.Width / 2f, vh / 2f + (tall - t.Height) / 2f);
            x += t.Width + gap;
            float li = fk - i * LetterGap;
            if (li < 0) continue;
            float scale = li < 0.09f ? MathHelper.Lerp(2.6f, 1, li / 0.09f * (li / 0.09f)) : 1 - 0.09f * MathF.Exp(-(li - 0.09f) * 14) * MathF.Cos((li - 0.09f) * 34);
            float turn = li < 0.09f ? (1 - li / 0.09f) * (i % 2 == 0 ? -0.3f : 0.3f) : 0;
            if (li > 0.45f) scale = 1;
            scale *= 1 + leave * 0.5f;
            // They rush apart at the end.
            mid = new Vector2(vw / 2f, vh / 2f) + (mid - new Vector2(vw / 2f, vh / 2f)) * (1 + leave * 0.5f);
            mid.Y += li > 0.45f ? MathF.Round(MathF.Sin(fk * 7 + i * 0.9f) * 1.6f) : 0;
            var o = new Vector2(t.Width / 2, t.Height / 2);
            mid = new Vector2(MathF.Round(mid.X), MathF.Round(mid.Y));
            sb.Draw(t, mid + new Vector2(4, 6), null, Color.Black * (0.45f * fa), turn, o, scale, SpriteEffects.None, 0);
            sb.Draw(t, mid, null, Color.White * fa, turn, o, scale, SpriteEffects.None, 0);
        }
        // A light runs along them once they're all there.
        float shine = (fk - 0.62f) / 0.4f;
        if (shine is >= 0 and < 1) Star(sb, new Vector2(vw / 2f + (shine - 0.5f) * wide, vh / 2f - tall * 0.34f), 13 * MathF.Sin(MathF.PI * shine), Color.White);
    }

    // ───────────────────────── Little helpers ─────────────────────────

    /// <summary>A colour that adds light instead of covering (alpha 0 with premultiplied blending).</summary>
    static Color Glow(Color c) => new(c.R, c.G, c.B, (byte)0);

    static void Puff(SpriteBatch sb, Vector2 at, float r, Color c, float a)
    {
        int n = (int)MathF.Round(r);
        if (n >= 1) sb.Draw(SceneryView.Round(n, light: false), new Vector2(MathF.Round(at.X) - n, MathF.Round(at.Y) - n), c * a);
    }

    /// <summary>A four-pointed glint.</summary>
    static void Star(SpriteBatch sb, Vector2 p, float size, Color c)
    {
        int s = (int)size;
        if (s < 1) return;
        sb.Fill(new Rectangle((int)p.X - s, (int)p.Y, s * 2 + 1, 1), c);
        sb.Fill(new Rectangle((int)p.X, (int)p.Y - s, 1, s * 2 + 1), c);
        int d = s / 3;
        sb.Fill(new Rectangle((int)p.X - d, (int)p.Y - 1, d * 2 + 1, 3), c);
        sb.Fill(new Rectangle((int)p.X - 1, (int)p.Y - d, 3, d * 2 + 1), c);
    }

    static Vector2 Turned(Vector2 v, float r) => new(v.X * MathF.Cos(r) - v.Y * MathF.Sin(r), v.X * MathF.Sin(r) + v.Y * MathF.Cos(r));

    static float H(int i, int salt)
    {
        uint x = (uint)(i * 374761393 + salt * 668265263);
        x = (x ^ (x >> 13)) * 1274126177u;
        return ((x ^ (x >> 16)) & 0xFFFFFF) / 16777216f;
    }

    static float Ease(float k) => OutQuad(k);
    static float OutQuad(float k) { k = Math.Clamp(k, 0, 1); return 1 - (1 - k) * (1 - k); }
    static float Smooth(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

    /// <summary>Up past the mark and back to it.</summary>
    static float OutBack(float k)
    {
        k = Math.Clamp(k, 0, 1);
        const float c1 = 1.2f, c3 = c1 + 1;
        return 1 + c3 * MathF.Pow(k - 1, 3) + c1 * MathF.Pow(k - 1, 2);
    }

    /// <summary>A paper figure springing upright: 0 folded flat, a little past 1, then 1.</summary>
    static float Pop(float k)
    {
        if (k <= 0) return 0;
        if (k >= 1) return 1;
        const float c1 = 1.9f, c3 = c1 + 1;
        return Math.Max(0.02f, 1 + c3 * MathF.Pow(k - 1, 3) + c1 * MathF.Pow(k - 1, 2));
    }
}
