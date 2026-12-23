using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The tale's end. The storybook that burned at FIGHT! comes back together out of its ashes, open at the same two pages.
/// The farmer draws back their sword and strikes clean across the book: the seal between them breaks, the boss of paper
/// is cut in two, its upper half slides off and out of the book, the rest folds away. Then the quill crosses out the
/// name and writes how it went, a seal with a skull is pressed onto the empty lair, a ribbon comes down over the page,
/// and the book shuts.
/// </summary>
public static partial class VsCard
{
    /// <summary>How the tale ended: what's written under the two names, what's on the ribbon, and whether the skull wears a crown.</summary>
    public sealed record Ending(string Tale, string When, string Verdict, bool Crown);

    // Moments on the last page, in seconds from its start.
    const float Mended = 0.90f;
    public const float DrawBack = 1.08f, Strike = 1.46f, CrossedOut = 1.95f, Told = 2.25f, Stamped = 3.15f, Crowned = 3.5f;
    /// <summary>Everything's there, it has been looked at for long enough, and how long the book takes to shut.</summary>
    public const float Shown = 3.95f, Resting = 6.9f, Shutting = 0.62f;
    const float Telling = 0.72f;

    /// <summary>What only the last page needs.</summary>
    sealed class Last : IDisposable
    {
        public readonly Ending Of;
        public readonly Print Glad, Upper, Lower, SealL, SealR, Skull, Ribbon, Rays, Stroke;

        public Last(Ending of, BookPlan p, Func<Func<Canvas>, Print> make, Func<Canvas> glad, Lazy<Canvas> boss, Lazy<Canvas> seal, float rim)
        {
            Of = of;
            Glad = make(glad);
            Upper = make(() => VictoryArt.Half(boss.Value, true, rim));
            Lower = make(() => VictoryArt.Half(boss.Value, false, rim));
            SealL = make(() => Broken(seal.Value, true));
            SealR = make(() => Broken(seal.Value, false));
            Skull = make(() => VictoryArt.Seal(p.K, of.Crown));
            int px = Lettering.Fit(of.Verdict, (int)(p.Book.Width * 0.56f), (int)(27 * p.K), 11);
            Ribbon = make(() => VictoryArt.Ribbon(of.Verdict, px, (int)(9 * p.K)));
            Rays = make(() => VictoryArt.Sunburst((int)(p.PicL.Width * 1.9f)));
            Stroke = make(() => VictoryArt.Stroke((int)(p.PicR.Width * 1.2f), (int)(40 * p.K), 3));
        }

        public IEnumerable<Print> Prints => new[] { Glad, Upper, Lower, SealL, SealR, Skull, Ribbon, Rays, Stroke };

        public void Dispose()
        {
            foreach (var p in Prints) p.Dispose();
        }
    }

    /// <summary>One half of the seal, cracked from top to bottom.</summary>
    static Canvas Broken(Canvas c, bool left)
    {
        var o = new Canvas(c.W, c.H);
        for (int y = 0; y < c.H; y++)
        {
            float crack = c.W * 0.5f + (y - c.H * 0.5f) * -0.30f + (N.F(y / 7f, 3, 88, 3) - 0.5f) * c.W * 0.22f;
            for (int x = 0; x < c.W; x++)
            {
                if (!c.Has(x, y) || (left ? x >= crack : x < crack)) continue;
                o.Set(x, y, MathF.Abs(x - crack) < 1.6f ? Hex(0x3A060C) : c.Get(x, y));
            }
        }
        return o;
    }

    /// <summary>Has the last page painted, while the boss is still falling.</summary>
    public static void PrepareLast(Meeting of, int vw, int vh, bool now = false) => Prepare(of, vw, vh, now);

    /// <summary>Everything on it is painted: it can be opened.</summary>
    public static bool Ready => _spread is { } s && s.Farm.IsCompleted && s.Lair.IsCompleted && s.Burn.IsCompleted && s.Prints.All(p => p.Done);

    /// <param name="e">Seconds since the ashes began to come together.</param>
    /// <param name="shut">0 while it's open, up to 1 as it shuts and is gone.</param>
    public static void DrawLast(SpriteBatch sb, int vw, int vh, float e, float shut, RenderTarget2D view)
    {
        if (_spread is not { End: { } end } s) return;
        if (s.P.ViewW != vw || s.P.ViewH != vh)
        {
            Prepare(s.Of, vw, vh);
            s = _spread!;
            end = s.End!;
        }
        while (s.Hang()) { }
        float dt = _last < 0 ? 0 : Math.Clamp(e - _last, 0, 0.1f);
        _last = e;
        s.Left?.Update(dt);
        s.Right?.Update(dt);
        sb.Fill(new Rectangle(0, 0, vw, vh), new Color(18, 8, 14) * (0.74f * Ease(e / 0.6f) * (1 - Ease(shut))));
        if (e < Mended)
        {
            if (s.Page == null) Catch(sb, s, view, b => LastPages(b, s, end, 3.4f, 0));
            Homing(sb, s, e);
            // The same fire as at FIGHT!, run backwards.
            Burn(sb, s, Burning * (1.02f - e / Mended * 1.22f), dt);
            return;
        }
        LastPages(sb, s, end, shut > 0 ? 1.12f * (1 - shut) : 3.4f + e, e);
    }

    /// <summary>Ash and embers coming back to the book from all round.</summary>
    static void Homing(SpriteBatch sb, Spread s, float e)
    {
        var mid = s.P.Book.Center.ToVector2();
        for (int i = 0; i < 130; i++)
        {
            float q = (e - H(i, 60) * 0.42f) / 0.46f;
            if (q is < 0 or >= 1) continue;
            float a = i * 2.399f, reach = (0.62f + 0.5f * H(i, 61)) * s.P.ViewW * 0.6f;
            var to = mid + new Vector2((H(i, 62) - 0.5f) * s.P.Book.Width * 0.94f, (H(i, 63) - 0.5f) * s.P.Book.Height * 0.9f);
            var at = to + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.8f + 0.5f) * reach * (1 - q) * (1 - q) + new Vector2(MathF.Sin(q * 9 + i) * 7 * (1 - q), 0);
            int size = H(i, 64) < 0.3f ? 2 : 1;
            sb.Fill(new Rectangle((int)at.X, (int)at.Y, size, size), i % 4 == 0 ? Hex(0x2A1A16) * 0.9f : Ember[1 + i % 4] * MathF.Min(1, q * 4));
        }
    }

    /// <summary>How far the arm with the sword is turned: raised, drawn back, down across the book, and up again.</summary>
    static float SwordTurn(float e)
    {
        if (e < DrawBack) return 0;
        if (e < Strike - 0.05f) return MathHelper.Lerp(0, -0.62f, Smooth((e - DrawBack) / (Strike - 0.05f - DrawBack)));
        if (e < Strike + 0.08f) { float q = (e - Strike + 0.05f) / 0.13f; return MathHelper.Lerp(-0.62f, 1.22f, q * (0.4f + 0.6f * q)); }
        if (e < Strike + 0.62f) return 1.22f - 0.07f * Smooth((e - Strike - 0.08f) / 0.5f);
        float up = (e - Strike - 0.62f) / 0.42f;
        return up >= 1 ? 0 : MathHelper.Lerp(1.15f, 0, OutBack(up));
    }

    static int Shudder(float e)
    {
        int j = 0;
        foreach (var (at, by) in new[] { (Mended, 3f), (Strike, 7f), (Stamped, 6f) })
            if (e >= at && e < at + 0.32f) j += (int)MathF.Round(MathF.Cos((e - at) * 42) * by * (1 - (e - at) / 0.32f));
        return j;
    }

    static void LastPages(SpriteBatch sb, Spread s, Last end, float k, float e)
    {
        var p = s.P;
        int half = p.Book.Width / 2;
        float turn = Smooth((k - Landed) / (Opened - Landed));
        int spine = p.Book.X + half + (int)MathF.Round(-half / 2f * (1 - turn));
        int top = p.Book.Y + (int)MathF.Round((1 - OutBack(k / Landed)) * (p.ViewH - p.Book.Y + 20)) + (k >= Opened ? Shudder(e) : 0);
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
        if (open) sb.Fill(picL, Ground);
        sb.Fill(picR, Ground);

        float sway = MathF.Sin((k - Unfold) * 0.8f) * 6 * p.K, won = Smooth((e - Strike - 0.25f) / 0.5f);
        Func<int, float> Up(PicturePane pane, float from) => i => Pop((k - from - i * 0.26f / pane.Count) / 0.26f);
        if (open && s.Left is { } l)
        {
            l.Draw(sb, picL, 0, l.Count - 1, sway, Up(l, Opened));
            float sun = won * Math.Clamp((k - Opened) / 0.45f, 0, 1);
            if (sun > 0 && end.Rays.Tex is { } rays)
            {
                // The sun behind the one who won.
                Scroller.BeginClip(sb, picL);
                var from = new Vector2(picL.X + picL.Width * 0.42f, picL.Y + picL.Height * 0.52f);
                sb.Draw(rays, from, null, Glow(Hex(0xFFD884)) * (0.62f * sun), e * 0.13f, new Vector2(rays.Width / 2f, rays.Height / 2f), 1, SpriteEffects.None, 0);
                Scroller.EndClip(sb);
            }
        }
        if (s.Right is { } r)
        {
            r.Draw(sb, picR, 0, r.Count - 1, -sway, Up(r, Unfold));
            // With its master gone, the lair lies in quieter light.
            if (won > 0) sb.Fill(picR, Hex(0xE8C890) * (0.24f * won));
        }
        if (open) sb.Draw(book, new Rectangle(at.X, at.Y, book.Width, book.Height), Color.White);
        else sb.Draw(book, new Rectangle(at.X + half, at.Y, half, book.Height), new Rectangle(half, 0, half, book.Height), Color.White);

        Slain(sb, s, end, picR, k, e, behind: true);
        if (s.Right is { } rf) rf.Draw(sb, picR, rf.Count - 1, rf.Count, -sway, Up(rf, Unfold));
        if (open)
        {
            Winner(sb, s, end, picL, k, e);
            int low = p.PicL.Bottom;
            sb.Draw(book, new Rectangle(at.X, at.Y + low, half, book.Height - low), new Rectangle(0, low, half, book.Height - low), Color.White);
        }
        if (open && s.Left is { } lf) lf.Draw(sb, picL, lf.Count - 1, lf.Count, sway, Up(lf, Opened));
        if (open)
        {
            Captions(sb, s, at, 3.4f + e, Math.Clamp((e - Told) / Telling, 0, 1.6f));
            CrossOut(sb, s, end, at, e);
            BrokenSeal(sb, s, end, at, k, e);
            SkullSeal(sb, s, end, picR, e);
        }
        Slain(sb, s, end, picR, k, e, behind: false);
        if (open) Swoosh(sb, s, end, picL, picR, e);
        Motes(sb, s, at, e < 1 ? k : 0.4f + (e - 1) * 0.8f);
        if (k < Opened + 0.12f) Leaves(sb, s, k, spine, top, half);
        else Verdict(sb, s, end, at, k, e);
    }

    /// <summary>Where the elbow is that the sword swings round, and how far out its point is.</summary>
    static (Vector2 Hinge, float Reach, float Lean) SwordAt(Spread s, Rectangle pic)
    {
        int body = s.Farmer.Tex?.Width ?? 0;
        var hinge = new Vector2(pic.X + (int)(pic.Width * 0.385f) - body / 2 + (int)(body * 0.77f), pic.Bottom - 3 * s.P.K);
        var blade = (Storybook.SwordTip - Storybook.Elbow) * s.FarmerK;
        return (hinge, blade.Length(), MathF.Atan2(blade.Y, blade.X));
    }

    /// <summary>The farmer: grim until the blow has landed, and then not grim at all.</summary>
    static void Winner(SpriteBatch sb, Spread s, Last end, Rectangle pic, float k, float e)
    {
        bool glad = e > Strike + 0.34f;
        if ((glad ? end.Glad.Tex ?? s.Farmer.Tex : s.Farmer.Tex) is not { } body) return;
        float K = s.P.K, up = Pop((k - FarmerUp) / 0.24f), turn = SwordTurn(e);
        // They lean into the blow, and hop for joy after it.
        float lean = e < Strike - 0.05f ? -5 * Smooth((e - DrawBack) / 0.3f) : 14 * MathF.Exp(-MathF.Max(0, e - Strike) * 3.2f), joy = e - Strike - 1.05f;
        int hop = joy is > 0 and < 0.9f ? (int)(MathF.Abs(MathF.Sin(joy / 0.45f * MathF.PI)) * 9 * K * (1 - joy / 0.9f * 0.5f)) : 0;
        int cut = pic.Bottom, x = FarmerX(pic, body) + (int)(lean * K), low = cut + s.FarmerK * 2 + 4 - Breath(k) - hop;
        for (int i = 0; i < s.Friends.Length; i++)
        {
            if (s.Friends[i].Tex is not { } friend) continue;
            float fu = Pop((k - FarmerUp - 0.1f - i * 0.07f) / 0.24f), at = i switch { 0 => 0.15f, 1 => 0.69f, _ => 0.93f }, late = joy - 0.12f - i * 0.09f;
            if (fu <= 0) continue;
            int fh = late is > 0 and < 0.9f ? (int)(MathF.Abs(MathF.Sin(late / 0.45f * MathF.PI)) * 7 * K) : 0;
            int fx = pic.X + (int)(pic.Width * at) - friend.Width / 2, fy = cut - (int)(pic.Height * 0.10f) - fh;
            StandInside(sb, friend, fx + (int)(4 * K), fy + 2, pic, fu, Color.Black * 0.3f);
            StandInside(sb, friend, fx, fy, pic, fu, new Color(218, 212, 224));
        }
        if (up <= 0) return;
        // (As the book shuts the sword goes down behind them first, and then they fold away.)
        float lowered = Smooth((SwordUp + Swing - k) / Swing);
        if (up >= 1 && lowered < 1) SwordArm(sb, s, new Rectangle(pic.X + (int)(lean * K), pic.Y, pic.Width, pic.Height), Math.Max(k, SwordUp), (turn + (1.9f - turn) * lowered, hop));
        Stand(sb, body, x + (int)(5 * K), low + 2, cut, up, 1, Color.Black * 0.32f);
        Stand(sb, body, x, low, cut, up, 1, Color.White);
        // The blade catches the light when it's up again.
        if (s.Of.Sword == null) return;
        foreach (float when in new[] { Strike + 1.12f, Strike + 2.9f })
        {
            float g = (e - when) / 0.5f;
            if (g is < 0 or >= 1) continue;
            var (hinge, reach, angle) = SwordAt(s, pic);
            Star(sb, hinge + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach * 0.97f - new Vector2(0, hop), (18 * K + 2) * MathF.Sin(MathF.PI * g), Color.White);
        }
    }

    /// <summary>The boss of paper: whole, cut through, and then its two halves going their own ways (the upper one in front of everything).</summary>
    static void Slain(SpriteBatch sb, Spread s, Last end, Rectangle pic, float k, float e, bool behind)
    {
        if (s.Boss.Tex is not { } t || end.Upper.Tex is not { } upper || end.Lower.Tex is not { } lower || k < BossLand) return;
        float K = s.P.K, q = e - Strike;
        var (x, ground) = BossAt(s, pic, t);
        if (q < 0)
        {
            if (!behind) return;
            // It shivers when the sword is drawn back.
            int fear = e > DrawBack ? (int)MathF.Round(MathF.Sin(e * 85) * 1.4f) : 0;
            Stand(sb, t, x - (int)(5 * K), ground + (int)(3 * K), pic.Bottom, 1, 1, Color.Black * 0.32f);
            Stand(sb, t, x + fear, ground, 9999, 1 + (MathF.Sin(k * 2.1f) > 0.3f ? 1f / t.Height : 0), 1, Color.White);
            return;
        }
        if (behind)
        {
            // What's left standing folds away.
            float fold = 1 - Smooth((q - 0.52f) / 0.34f);
            if (fold <= 0.02f) return;
            Stand(sb, lower, x - (int)(5 * K), ground + (int)(3 * K), pic.Bottom, fold, 1, Color.Black * 0.32f);
            Stand(sb, lower, x, ground, 9999, fold, 1, Color.White);
            return;
        }
        // The upper half slides along the cut, tips over, and falls out of the book.
        float slide = Smooth(q / 0.42f), fall = MathF.Max(0, q - 0.36f);
        if (fall > 1.3f) return;
        var pivot = new Vector2(t.Width * 0.52f, t.Height * 0.30f);
        var pos = new Vector2(x, ground - t.Height) + pivot + VictoryArt.CutWay * (30 * K * slide) + new Vector2(70 * K * fall, 980 * K * fall * fall);
        float turn = 0.03f * slide + 1.9f * fall * fall + 0.35f * fall;
        sb.Draw(upper, pos + new Vector2(6, 9) * K, null, Color.Black * 0.34f, turn, pivot, 1, SpriteEffects.None, 0);
        sb.Draw(upper, pos, null, Color.White, turn, pivot, 1, SpriteEffects.None, 0);
        // Scraps of paper along the cut.
        var mid = new Vector2(x + t.Width * 0.5f, ground - t.Height * 0.54f);
        for (int i = 0; i < 34; i++)
        {
            float life = 0.6f + 0.7f * H(i, 71), v = q / life;
            if (v >= 1) continue;
            var o = mid + VictoryArt.CutWay * ((H(i, 70) - 0.5f) * t.Width * 0.9f) + new Vector2((H(i, 72) - 0.4f) * 150, -120 * H(i, 73) - 30) * K * q + new Vector2(MathF.Sin(q * 11 + i) * 4, 300 * K * q * q);
            int w = Math.Max(1, (int)(MathF.Abs(MathF.Sin(q * 13 + i)) * 4 * K) + 1);
            sb.Fill(new Rectangle((int)o.X, (int)o.Y, w, (int)(1 + 2 * K * H(i, 74))), (i % 3 == 0 ? Hex(0xD8C4A0) : Hex(0xFFF6E2)) * MathF.Min(1, (1 - v) * 3));
        }
    }

    /// <summary>The blow: a crescent of light behind the blade, and the stroke that goes on across the other page.</summary>
    static void Swoosh(SpriteBatch sb, Spread s, Last end, Rectangle picL, Rectangle picR, float e)
    {
        float q = e - Strike + 0.05f, K = s.P.K;
        if (q is < 0 or > 0.62f) return;
        var (hinge, reach, lean) = SwordAt(s, picL);
        float to = lean + SwordTurn(Math.Min(e, Strike + 0.08f)), from = lean - 0.55f, fade = 1 - Smooth((q - 0.10f) / 0.26f);
        if (fade > 0 && to > from) Crescent(sb, hinge, reach, from, to, fade);
        // Across the boss.
        if (end.Stroke.Tex is not { } stroke) return;
        float run = Math.Clamp((q - 0.06f) / 0.07f, 0, 1), gone = 1 - Smooth((q - 0.24f) / 0.34f);
        if (run <= 0 || gone <= 0) return;
        float angle = MathF.Atan2(VictoryArt.CutWay.Y, VictoryArt.CutWay.X);
        var start = new Vector2(picR.X + picR.Width * 0.50f, picR.Y + picR.Height * 0.50f) - VictoryArt.CutWay * stroke.Width * 0.52f;
        var src = new Rectangle(0, 0, (int)(stroke.Width * run), stroke.Height);
        var o = new Vector2(0, stroke.Height * 0.5f);
        sb.Draw(stroke, start, src, Hex(0xFFE9B0) * gone, angle, o, 1, SpriteEffects.None, 0);
        sb.Draw(stroke, start + new Vector2(0, stroke.Height * 0.02f), src, Color.White * gone, angle, new Vector2(-stroke.Width * 0.03f, stroke.Height * 0.5f), new Vector2(0.95f, 0.46f), SpriteEffects.None, 0);
    }

    /// <summary>The light a blade leaves behind it: a thin edge where its point went, broader and stronger towards where it is now.</summary>
    static void Crescent(SpriteBatch sb, Vector2 hinge, float reach, float from, float to, float a)
    {
        int R = (int)(reach * 1.03f) + 1, hx = (int)hinge.X, hy = (int)hinge.Y;
        // 0 nothing, then in steps: faint gold, gold, light, and the white edge.
        int At(int x, int y)
        {
            float d = MathF.Sqrt(x * x + y * y) / reach;
            if (d is > 1.03f or < 0.5f) return 0;
            float t = (MathF.Atan2(y, x) - from) / (to - from);
            if (t is < 0 or > 1) return 0;
            float thick = 0.46f * MathF.Pow(t, 0.8f);
            if (d > 1.03f - 0.035f * (0.4f + t)) return t > 0.25f ? 4 : 3;
            return d > 1 - thick * 0.38f ? (t > 0.5f ? 3 : 2) : d > 1 - thick ? (t > 0.55f ? 2 : 1) : 0;
        }
        var tones = new[] { Color.Transparent, Hex(0xFFC860) * (0.20f * a), Hex(0xFFD884) * (0.44f * a), Hex(0xFFF0C0) * (0.72f * a), Color.White * a };
        for (int y = -R; y <= R; y++)
        {
            int run = 0, was = 0;
            for (int x = -R; x <= R + 1; x++)
            {
                int now = x > R ? 0 : At(x, y);
                if (now == was) { run++; continue; }
                if (was > 0) sb.Fill(new Rectangle(hx + x - run, hy + y, run, 1), tones[was]);
                (was, run) = (now, 1);
            }
        }
    }

    // ───────────────────────── The writing, the seals, the ribbon ─────────────────────────

    /// <summary>A stroke of red ink through the boss's name.</summary>
    static void CrossOut(SpriteBatch sb, Spread s, Last end, Point book, float e)
    {
        float q = Smooth((e - CrossedOut) / 0.16f);
        if (q <= 0 || end.Stroke.Tex is not { } stroke || s.NameR.Tex is not { } name || s.BoxR.Tex is not { } box) return;
        var p = s.P;
        int x = book.X + s.BoxAtR.X + box.Width + (int)(5 * p.K), y = book.Y + s.BoxAtR.Y + (int)(box.Height * 0.40f);
        float wide = (name.Width - 8 + 12 * p.K) / stroke.Width, tall = 7.5f * p.K / stroke.Height;
        sb.Draw(stroke, new Vector2(x - 4 * p.K, y), new Rectangle(0, 0, (int)(stroke.Width * q), stroke.Height), Hex(0xB4141C) * 0.92f, -0.018f, new Vector2(0, stroke.Height * 0.5f), new Vector2(wide, tall), SpriteEffects.None, 0);
    }

    /// <summary>The seal between the two, broken by the blow.</summary>
    static void BrokenSeal(SpriteBatch sb, Spread s, Last end, Point book, float k, float e)
    {
        float q = e - Strike;
        if (q < 0) { Seal(sb, s, book, k); return; }
        if (end.SealL.Tex is not { } left || end.SealR.Tex is not { } right) return;
        var p = s.P;
        var c = new Vector2(book.X + p.Book.Width / 2, book.Y + p.PicL.Y + p.PicL.Height * 0.50f);
        var o = new Vector2(left.Width / 2, left.Height / 2);
        if (s.Tails.Tex is { } tails) sb.Draw(tails, c + new Vector2(-tails.Width / 2, 14 * p.K), Color.White);
        // The left half stays, a little turned; the right one drops off.
        float slip = OutQuad(q / 0.16f), fall = MathF.Max(0, q - 0.12f);
        sb.Draw(left, c + new Vector2(-3 * slip, 5) * p.K, null, Color.Black * 0.38f, -0.07f * slip, o, 1, SpriteEffects.None, 0);
        sb.Draw(left, c + new Vector2(-4 * slip, 0) * p.K, null, Color.White, -0.07f * slip, o, 1, SpriteEffects.None, 0);
        if (fall < 1.2f)
        {
            var at = c + new Vector2(7 * slip + 60 * fall, 900 * fall * fall) * p.K;
            sb.Draw(right, at, null, Color.White, 0.10f * slip + 1.6f * fall, o, 1, SpriteEffects.None, 0);
        }
        float w = q / 0.6f;
        if (w < 1)
            for (int i = 0; i < 24; i++)
            {
                float a = i * MathF.Tau / 24 + H(i, 31), far = (10 + OutQuad(w) * (40 + 80 * H(i, 32))) * p.K, r = Math.Max(1, (1.5f + 3 * H(i, 39)) * p.K * (1 - w));
                var at = c + new Vector2(MathF.Cos(a) * far, MathF.Sin(a) * far + w * w * 70 * p.K);
                sb.Fill(new Rectangle((int)at.X, (int)at.Y, (int)MathF.Ceiling(r), (int)MathF.Ceiling(r)), i % 3 == 0 ? Hex(0xE8604A) : Hex(0xA81C20));
            }
    }

    static void SkullSeal(SpriteBatch sb, Spread s, Last end, Rectangle pic, float e)
    {
        if (e < Stamped - 0.12f || end.Skull.Tex is not { } seal) return;
        var p = s.P;
        var c = new Vector2(pic.X + pic.Width * 0.52f, pic.Y + pic.Height * 0.55f);
        float q = (e - Stamped) / 0.1f, size = q < 0 ? MathHelper.Lerp(3.6f, 1, (q + 1.2f) / 1.2f * ((q + 1.2f) / 1.2f)) : 1 - 0.12f * MathF.Exp(-q * 1.1f) * MathF.Cos(q * 2.4f);
        if (MathF.Abs(size - 1) < 0.015f) size = 1;
        var o = new Vector2(seal.Width / 2, seal.Height / 2);
        sb.Draw(seal, c + new Vector2(2, 6) * p.K * (q < 0 ? 1 - q * 2 : 1), null, Color.Black * 0.42f, -0.09f, o, size, SpriteEffects.None, 0);
        sb.Draw(seal, c, null, Color.White * Math.Clamp(q + 1.8f, 0, 1), -0.09f, o, size, SpriteEffects.None, 0);
        float w = (e - Stamped) / 0.6f;
        if (w is >= 0 and < 1)
            for (int i = 0; i < 34; i++)
            {
                float a = i * MathF.Tau / 34 + H(i, 41), far = (50 + OutQuad(w) * (22 + 74 * H(i, 42))) * p.K, r = Math.Max(1, (1 + 3.4f * H(i, 49)) * p.K * (1 - w));
                var at = c + new Vector2(MathF.Cos(a) * far, MathF.Sin(a) * far * 0.9f + w * w * 40 * p.K);
                sb.Fill(new Rectangle((int)at.X, (int)at.Y, (int)MathF.Ceiling(r), (int)MathF.Ceiling(r)), i % 3 == 0 ? Hex(0xE8604A) : Hex(0xA81C20));
            }
        float g = (e - Stamped - 0.6f) % 1.9f / 0.36f;
        if (e > Stamped + 0.6f && g < 1) Star(sb, c + new Vector2(-30 + 14 * ((int)((e - Stamped) / 1.9f) % 4), -26) * p.K, 7 * p.K * MathF.Sin(MathF.PI * g), Color.White);
    }

    /// <summary>The verdict, on silk across the top of the book: it runs out from its middle to both sides, and swings a little.</summary>
    static void Verdict(SpriteBatch sb, Spread s, Last end, Point book, float k, float e)
    {
        float q = (e - Crowned) / 0.30f;
        if (q <= 0 || end.Ribbon.Tex is not { } t) return;
        float up = Math.Clamp((k - Opened) / 0.3f, 0, 1);   // away first, as the book shuts
        float run = OutBack(q) * up;
        int w = Math.Min(t.Width, (int)(t.Width * run)) / 2 * 2;
        if (w < 4) return;
        int x = book.X + s.P.Book.Width / 2 - w / 2, y = Math.Max(3, book.Y - (int)(9 * s.P.K)) + (int)MathF.Round(MathF.Sin(e * 2.2f) * 1.2f);
        var src = new Rectangle((t.Width - w) / 2, 0, w, t.Height);
        sb.Draw(t, new Vector2(x + 2, y + 5 * s.P.K), src, Color.Black * 0.34f);
        sb.Draw(t, new Vector2(x, y), src, Color.White);
        // A glint running along the gold.
        float shine = (e - Crowned - 0.5f) / 0.5f;
        if (shine is >= 0 and < 1) Star(sb, new Vector2(book.X + s.P.Book.Width / 2f + (shine - 0.5f) * t.Width * 0.7f, y + t.Height * 0.32f), 9 * s.P.K * MathF.Sin(MathF.PI * shine), Color.White);
    }
}
