using Highmeadow.Art;
using Highmeadow.Art.Scenery;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

public sealed partial class Journal
{
    static readonly Color Dark = Hex(0x2A1610), Faint = Hex(0x6A4626), Red = Hex(0x8A1E18), RedDark = Hex(0x4E0E0C);

    public void Draw(SpriteBatch sb, GameState s)
    {
        if (_t < 0 || _made == null) return;
        if (_gone >= 0) { FallAway(sb, s); return; }
        var o = Corner;
        if (_t < Settled) { FallOpen(sb, s, o); DrawDust(sb); return; }
        if (_turn >= 0) TurnOver(sb, s, o);
        else
        {
            Shadow(sb, o, 1);
            Hangings(sb);
            Spread(sb, s, _at, _open, _read, o);
        }
        DrawDust(sb);
    }

    // ───────────────────────── In motion ─────────────────────────

    static readonly BlendState Alpha = BlendState.AlphaBlend;

    void Shadow(SpriteBatch sb, Point o, float a, int wide = 0)
    {
        const int M = TomePlan.Margin;
        var t = _made!.Open.Now;
        // Its own shape, dark, a little down and to the right.
        foreach (int k in new[] { 3, 6 })
            sb.Draw(t, new Rectangle(o.X + k + wide, o.Y + k, Plan.W - wide * 2, Plan.H), new Rectangle(M, M, Plan.W, Plan.H), Color.Black * (0.26f * a));
    }

    /// <summary>One side of a leaf (or a board): a picture, and where on it that side is.</summary>
    readonly record struct Side(Texture2D Tex, Rectangle At);

    Side Blank(bool right)
    {
        var r = right ? Plan.PageR : Plan.PageL;
        r.Offset(TomePlan.Margin, TomePlan.Margin);
        return new Side(_made!.Open.Now, r);
    }

    Side PageOf(Texture2D layer, bool right, Point o)
    {
        var r = right ? Plan.PageR : Plan.PageL;
        r.Offset(o.X, o.Y);
        return new Side(layer, r);
    }

    /// <summary>
    /// Something that turns about the fold: over is how far it has got from the right (0) to the left (1); lag bends its
    /// free edge back against the way it goes. The right side is what's to be seen of it lying on the right.
    /// </summary>
    void Leaf(GraphicsDevice gd, int fold, int top, float over, float lag, Side right, Side left, float thick = 0)
    {
        const int n = 14, down = 5;
        float turn = MathF.PI * over, wide = right.At.Width, high = right.At.Height, x = 0, z = thick;
        var at = new Vector3[n + 1];
        var angle = new float[n + 1];
        for (int i = 0; i <= n; i++)
        {
            angle[i] = turn - lag * (i / (float)n) * MathF.Sin(turn);
            at[i] = new Vector3(fold + x, 0, z);
            x += MathF.Cos(angle[i]) * wide / n;
            z += MathF.Sin(angle[i]) * wide / n;
        }
        bool? first = null;
        for (int i = 0; i < n; i++)
        {
            Vector3 S(int k, float v) => _solid.See(new Vector3(at[k].X, top + high * v, at[k].Z));
            bool front = S(i + 1, 0.5f).X >= S(i, 0.5f).X;
            first ??= front;
            var side = front ? right : left;
            var to = front ? _solid : _back;
            float u0 = i / (float)n, u1 = (i + 1) / (float)n;
            float U(float u) => (front ? side.At.X + u * side.At.Width : side.At.Right - u * side.At.Width) / side.Tex.Width;
            float V(float v) => (side.At.Y + v * side.At.Height) / side.Tex.Height;
            // Lit from the upper left: a leaf that stands up is darker on its right, brighter as it comes over.
            float Lit(float a) => front ? 1 - 0.42f * MathF.Sin(a) : 1 - 0.20f * MathF.Sin(a) + 0.10f * MathF.Max(0, MathF.Sin(a * 2 - MathF.PI));
            float l0 = Lit(angle[i]), l1 = Lit(angle[i + 1]);
            for (int j = 0; j < down; j++)
            {
                float v0 = j / (float)down, v1 = (j + 1) / (float)down;
                Vector3 a = S(i, v0), b = S(i + 1, v0), c = S(i + 1, v1), d = S(i, v1);
                to.Triangle(a, b, c, new Vector2(U(u0), V(v0)), new Vector2(U(u1), V(v0)), new Vector2(U(u1), V(v1)), l0, l1, l1);
                to.Triangle(a, c, d, new Vector2(U(u0), V(v0)), new Vector2(U(u1), V(v1)), new Vector2(U(u0), V(v1)), l0, l1, l0);
            }
        }
        if (first == true) { _solid.Draw(gd, right.Tex); _back.Draw(gd, left.Tex); }
        else { _back.Draw(gd, left.Tex); _solid.Draw(gd, right.Tex); }
    }

    /// <summary>The shadow a leaf throws on the page it's over.</summary>
    void Under(GraphicsDevice gd, int fold, int top, int high, float wide, float over)
    {
        float a = MathF.PI * over, reach = MathF.Abs(MathF.Cos(a)) * wide + 34 * MathF.Sin(a), dark = 0.46f * MathF.Sin(a);
        if (dark < 0.02f) return;
        float dir = over < 0.5f ? 1 : -1, edge = fold + dir * Math.Min(reach, wide);
        _solid.Shade(new(fold, top), new(edge, top), new(edge, top + high), new(fold, top + high), dark, dark * 0.12f, dark * 0.12f, dark);
        _solid.Draw(gd, _made!.Open.Now);   // (any picture will do that is solid in its middle)
    }

    static float Eased(float k) { k = Math.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

    void TurnOver(SpriteBatch sb, GameState s, Point o)
    {
        if (!_snapped)
        {
            _before.Paint(sb, () => Spread(sb, s, _from, 99, _wasRead, o));
            _snapped = true;
        }
        var after = _after.Paint(sb, () => Spread(sb, s, _at, 0, _read, o));
        var before = _before.Tex!;
        int fold = o.X + Plan.Mid, vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH, top = o.Y + Plan.PageL.Y;
        bool on = _at > _from;
        Shadow(sb, o, 1);
        Hangings(sb);
        // Where the leaves come from, the new page is there already; where they go, the old one is until they lie on it.
        Rectangle l = new(0, 0, fold, vh), r = new(fold, 0, vw - fold, vh);
        sb.Draw(on ? before : after, l, l, Color.White);
        sb.Draw(on ? after : before, r, r, Color.White);
        sb.End();
        var gd = sb.GraphicsDevice;
        _solid.Middle = _back.Middle = new Vector2(fold, o.Y + Plan.H * 0.42f);
        float Over(int i) { float k = Eased((_turn - i * Gap) / LeafTime); return on ? k : 1 - k; }
        float most = Over(0);
        for (int i = 0; i < _leaves; i++) if (MathF.Abs(Over(i) - 0.5f) < MathF.Abs(most - 0.5f)) most = Over(i);
        Under(gd, fold, top, Plan.PageL.Height, Plan.PageL.Width, most);
        // The first to go carries the old page on its upper side, the last the new one on its lower.
        void One(int i)
        {
            bool first = i == 0, last = i == _leaves - 1;
            var right = on ? first ? PageOf(before, true, o) : Blank(true) : last ? PageOf(after, true, o) : Blank(true);
            var left = on ? last ? PageOf(after, false, o) : Blank(false) : first ? PageOf(before, false, o) : Blank(false);
            Leaf(gd, fold, top, Over(i), on ? 0.95f : -0.95f, right, left);
        }
        // Those still on the side they come from lie under each other, those that are over lie on each other.
        for (int i = _leaves - 1; i >= 0; i--) if (Over(i) < 0.5f == on) One(i);
        for (int i = 0; i < _leaves; i++) if (Over(i) < 0.5f != on) One(i);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    void FallOpen(SpriteBatch sb, GameState s, Point o)
    {
        var after = _after.Paint(sb, () => Spread(sb, s, _at, 0, 0, o));
        var gd = sb.GraphicsDevice;
        int W = Plan.Mid, H = Plan.H, vh = HighmeadowGame.ViewH;
        float k = _t - Fall, cover = Math.Clamp(k / Cover, 0, 1), slide = Eased((k - 0.02f) / (Cover + 0.10f));
        // Shut, it's in the middle; it moves over as it opens.
        int fold = o.X + W - (int)MathF.Round(W / 2f * (1 - slide));
        var front = _made!.Front.Now;
        if (_t < Fall)
        {
            // Down it comes, turning flat as it lands.
            float q = _t / Fall, far = 1 - q * q;
            Vector2 mid = new(fold + W / 2f, o.Y + H / 2f);
            float dark = 0.12f + 0.42f * q * q;
            for (int i = 0; i < 4; i++) sb.Fill(new Rectangle((int)(mid.X - W / 2f - 8 * far * i), (int)(mid.Y - H / 2f + 8 - 6 * far * i), (int)(W + 16 * far * i), (int)(H + 12 * far * i)), Color.Black * (dark * 0.3f));
            sb.End();
            _solid.Middle = mid;
            float lift = 60 + 420 * far, roll = 0.16f * far, tip = 0.5f * far;
            Vector3 P(float x, float y)
            {
                float a = x * MathF.Cos(roll) - y * MathF.Sin(roll), b = x * MathF.Sin(roll) + y * MathF.Cos(roll);
                return new Vector3(mid.X + a, mid.Y + b * MathF.Cos(tip) - 70 * far, (lift - 60) - b * MathF.Sin(tip));
            }
            _solid.Face(P(-W / 2f, -H / 2f), P(W / 2f, -H / 2f), P(W / 2f, H / 2f), P(-W / 2f, H / 2f), 1 + 0.12f * far, 8, 8);
            _solid.Draw(gd, front);
            sb.Begin(samplerState: SamplerState.PointClamp);
            return;
        }
        // It gives a little where it has landed.
        int jolt = k < 0.07f ? (int)MathF.Round(2.4f * MathF.Sin(k / 0.07f * MathF.PI)) : 0;
        int top = o.Y + jolt;
        // The right half, as it will lie there; the left board once the cover is down.
        int shift = fold - (o.X + W);
        foreach (int d in new[] { 3, 6 }) sb.Fill(new Rectangle(fold - (cover >= 1 ? W : 0) + d, top + d, W + (cover >= 1 ? W : 0), H), Color.Black * 0.26f);
        sb.Draw(after, new Rectangle(fold, jolt, HighmeadowGame.ViewW - fold, vh), new Rectangle(fold - shift, 0, HighmeadowGame.ViewW - fold, vh), Color.White);
        sb.End();
        _solid.Middle = _back.Middle = new Vector2(fold, top + H * 0.42f);
        // The cover: quicker and quicker, and a bounce as it strikes.
        float over = cover * cover * (2.2f - 1.2f * cover), after_ = k - Cover;
        if (after_ is > 0 and < 0.12f) over = 1 - 0.035f * MathF.Sin(after_ / 0.12f * MathF.PI);
        Under(gd, fold, top, H, W, Math.Min(over, 0.5f));
        // Leaves that haven't left yet lie flat under the cover; those on their way come after it.
        float Over(int i) => Eased((k - LeafAfter - i * LeafGap) / LeafOpening);
        void One(int i) => Leaf(gd, fold, top + Plan.PageL.Y, Over(i), 0.8f, Blank(true), i == 2 ? PageOf(after, false, o) : Blank(false));
        for (int i = 2; i >= 0; i--) if (Over(i) is > 0 and < 0.5f) One(i);
        Leaf(gd, fold, top, over, 0, new Side(front, front.Bounds), new Side(_made.Inside.Now, _made.Inside.Now.Bounds));
        for (int i = 0; i < 3; i++) if (Over(i) >= 0.5f) One(i);
        sb.Begin(samplerState: SamplerState.PointClamp);
    }

    void FallAway(SpriteBatch sb, GameState s)
    {
        var o = Corner;
        if (!_snapped)
        {
            _before.Paint(sb, () => { Hangings(sb); Spread(sb, s, _at, 99, _read, o); });
            _snapped = true;
        }
        float t = _gone, y = -90 * t + 0.5f * 11000 * t * t;
        var mid = new Vector2(o.X + Plan.W / 2f, o.Y + Plan.H / 2f);
        sb.Draw(_before.Tex!, mid + new Vector2(0, MathF.Round(y)), null, Color.White, t * 0.42f, mid, 1 + t * 0.2f, SpriteEffects.None, 0);
    }

    // ───────────────────────── What hangs from it ─────────────────────────

    static readonly Color[] Silk = { Hex(0x3E0A12), Hex(0x6E141A), Hex(0x94221F), Hex(0xB83A2C), Hex(0x6E141A), Hex(0x3E0A12) };

    void Hangings(SpriteBatch sb)
    {
        // The chain: a link lying flat, a link on its edge, by turns.
        for (int i = 0; i + 1 < _chain.At.Length; i++)
        {
            var (a, b) = (_chain.At[i], _chain.At[i + 1]);
            var t = i % 2 == 0 ? _link!.Now : _linkEdge!.Now;
            float turn = MathF.Atan2(b.Y - a.Y, b.X - a.X) - MathF.PI / 2;
            if (MathF.Abs(turn) < 0.12f) turn = 0;
            var m = (a + b) / 2;
            sb.Draw(t, new Vector2(MathF.Round(m.X), MathF.Round(m.Y)), null, Color.White, turn, new Vector2(t.Width / 2, t.Height / 2), 1, SpriteEffects.None, 0);
        }
        // The ribbon, row by row, its end cut like a swallow's tail.
        var p = _ribbon.At;
        float end = p[^1].Y;
        for (int i = 0; i + 1 < p.Length; i++)
        {
            int y0 = (int)MathF.Round(p[i].Y), y1 = (int)MathF.Round(p[i + 1].Y);
            if (y1 <= y0) y1 = y0 + 1;
            float lean = (p[i + 1].X - p[i].X) / Math.Max(1, y1 - y0);
            for (int y = y0; y < y1; y++)
            {
                int x = (int)MathF.Round(MathHelper.Lerp(p[i].X, p[i + 1].X, (y - y0) / (float)(y1 - y0))) - 3;
                for (int q = 0; q < 6; q++)
                {
                    float tail = 4 - MathF.Abs(q - 2.5f) * 1.6f;
                    if (end - y < tail) continue;
                    var c = Silk[q];
                    if (q is > 0 and < 5) c = Color.Lerp(c, lean > 0 ? Hex(0xE07050) : Hex(0x4A0E14), Math.Min(0.5f, MathF.Abs(lean) * 0.8f));
                    sb.Fill(new Rectangle(x + q, y, 1, 1), c);
                }
            }
        }
    }

    void DrawDust(SpriteBatch sb)
    {
        foreach (var d in _dust)
        {
            int n = Math.Max(1, (int)MathF.Round(d.Size * (1 - 0.4f * d.Age / d.Life)));
            sb.Fill(new Rectangle((int)d.P.X, (int)d.P.Y, n, n), d.C * (0.8f * (1 - d.Age / d.Life)));
        }
    }

    // ───────────────────────── The pages ─────────────────────────

    /// <summary>The open book with one pair of its pages: open is how long they've been lying there.</summary>
    void Spread(SpriteBatch sb, GameState s, int at, float open, float read, Point o)
    {
        const int M = TomePlan.Margin;
        sb.Draw(_made!.Open.Now, new Vector2(o.X - M, o.Y - M), Color.White);
        int part = at >= Parts[3] ? 3 : at >= Parts[2] ? 2 : at >= 1 ? 1 : 0;
        for (int i = 0; i < 4; i++)
        {
            var r = MarkRect(i);
            r.X = o.X + Plan.W - TomePlan.Board - (part == i || r.Contains(_g.Input.Mouse) && _g.Input.MouseInView ? 6 : 10);
            sb.Fill(new Rectangle(r.X + 2, r.Bottom, r.Width - 6, 1), Color.Black * 0.4f);
            sb.Draw(_marks![i].Now, new Vector2(r.X, r.Y), part == i ? Color.White : new Color(205, 200, 196));
        }
        if (at == 0) Contents(sb, s, o);
        else Pages(sb, s, at, open, read, o);
    }

    void Contents(SpriteBatch sb, GameState s, Point o)
    {
        var f = Ui.Font;
        var p = Plan;
        Rectangle l = p.InL, r = p.InR;
        l.Offset(o);
        r.Offset(o);
        string big = Lettering.Gothic("Beasts"), small = Lettering.Gothic("of the long night");
        Lettering.Middle(sb, big, l.Center.X, l.Y + 17, 19, Lettering.Blood);
        Lettering.Middle(sb, small, l.Center.X, l.Y + 31, 10, Lettering.Brown);
        int lords = Parts[2] - 1, called = Parts[3] - 1, h = CellSize(p, lords).Y;
        Lettering.Middle(sb, Lettering.Gothic("Lords of the ruins"), r.Center.X, r.Y + 12, 12, Lettering.Blood);
        Lettering.Middle(sb, Lettering.Gothic("Those that are called"), r.Center.X, r.Y + PartH + 2 * h + 12, 12, Lettering.Blood);
        var (mw, mh) = MiniBox(p);
        var minis = _made!.Small.Now;
        int done = 0;
        for (int i = 0; i < All.Count; i++)
        {
            var c = Cell(i);
            c.Inflate(-1, -1);
            bool beaten = s.Counter(All[i].Counter) > 0, chosen = i == _pick;
            if (beaten) done++;
            sb.Fill(c, chosen ? Red * 0.20f : Dark * 0.09f);
            sb.Border(c, chosen ? Red : Dark * 0.42f);
            sb.Fill(new Rectangle(c.X + 1, c.Bottom - 3, c.Width - 2, 2), Dark * 0.16f);
            // (It hops when it's chosen.)
            int hop = chosen ? (int)MathF.Round(2 * MathF.Abs(MathF.Sin(_time * 5))) : 0;
            sb.Draw(minis, new Vector2(c.Center.X - mw / 2, c.Bottom - 2 - mh - hop), new Rectangle(i * mw, 0, mw, mh), beaten || chosen ? Color.White : new Color(204, 184, 160));
            if (!beaten) continue;
            // A dab of wax on those that have been beaten.
            sb.Fill(new Rectangle(c.Right - 5, c.Y + 1, 4, 4), RedDark);
            sb.Fill(new Rectangle(c.Right - 5, c.Y + 1, 3, 3), Hex(0xB02A22));
            sb.Fill(new Rectangle(c.Right - 5, c.Y + 1, 1, 1), Hex(0xF08A64));
        }
        var of = All[Math.Clamp(_pick, 0, All.Count - 1)];
        string name = Lettering.Gothic(of.Name);
        int px = Lettering.Fit(name, l.Width, 13, 9);
        Lettering.Middle(sb, name, l.Center.X, l.Bottom - 2, px, of.Boss ? Lettering.Blood : Lettering.Brown);
        f.DrawCentered(sb, $"Beaten {done} of {All.Count}", new Vector2(r.Center.X, r.Bottom - 6), Faint);
        Arrow(sb, new Rectangle(o.X + p.InR.Right - 22, o.Y + p.PageR.Bottom - 22, 30, 20), "►", true);
    }

    void Arrow(SpriteBatch sb, Rectangle r, string sign, bool there)
    {
        if (!there) return;
        bool over = _g.Input.MouseInView && r.Contains(_g.Input.Mouse);
        Ui.Font.Draw(sb, sign, new Vector2(r.Center.X - 3 + (over ? sign == "►" ? 1 : -1 : 0), r.Center.Y - 3), over ? Red : Faint * 0.8f);
    }

    void Pages(SpriteBatch sb, GameState s, int at, float open, float read, Point o)
    {
        var page = All[at - 1];
        var f = Ui.Font;
        var p = Plan;
        Rectangle l = p.InL, r = p.InR, pic = p.Pic;
        l.Offset(o);
        r.Offset(o);
        pic.Offset(o);
        int beaten = s.Counter(page.Counter);

        // Its name, in red for a boss; the others have only their first letter red.
        string name = Lettering.Gothic(page.Name);
        int px = Lettering.Fit(name, l.Width - 2, 20, 11);
        var from = new Vector2(l.Center.X - Lettering.Measure(name, px) / 2, l.Y + 16);
        Lettering.Draw(sb, name, from, px, page.Boss ? Lettering.Blood : Lettering.Brown);
        if (!page.Boss) Lettering.Draw(sb, name[..1], from, px, Lettering.Blood);

        Picture(sb, page, pic, open, beaten > 0);
        sb.Draw(_made!.Frame.Now, new Vector2(pic.X - TomePlan.Around, pic.Y - TomePlan.Around), Color.White);
        if (beaten > 0) sb.Draw(_seal!.Now, new Vector2(pic.Right - 20, pic.Y - 14), Color.White);

        // What's said of it, and its numbers.
        int numbers = l.Bottom - 22, y = pic.Bottom + 15;
        var said = f.Wrap(page.Lore, l.Width - 4);
        int room = Math.Max(1, (numbers - y - 2) / 9);
        if (said.Count < room) y += Math.Min(5, (numbers - y - said.Count * 9) / 3);
        for (int i = 0; i < said.Count && i < room; i++) f.DrawCentered(sb, said[i], new Vector2(l.Center.X, y + i * 9), Faint);
        var (hp, hit) = Numbers(s, page);
        for (int i = 0; i < 4; i++)
        {
            var d = _drawings![i].Now;
            int cx = l.X + (int)(l.Width * (i + 0.5f) / 4);
            string v = i switch { 0 => page.Boss ? $"{hp}+" : $"{hp}", 1 => $"{hit}", _ => $"{beaten}" };
            int w = d.Width + 3 + (i == 2 ? 19 : f.Measure(v)), x = cx - w / 2;
            sb.Draw(d, new Vector2(x, numbers), Color.White);
            if (i == 2) for (int k = 0; k < 5; k++) sb.Fill(new Rectangle(x + d.Width + 3 + k * 4, numbers + 9 - k, 3, 3 + k), k < page.Speed ? Red : Dark * 0.25f);
            else f.Draw(sb, v, new Vector2(x + d.Width + 3, numbers + 3), Dark);
            f.DrawCentered(sb, i switch { 0 => "Health", 1 => "Hits for", 2 => "Speed", _ => "Beaten" }, new Vector2(cx, numbers + 14), Faint);
        }

        // The other page: where it's met, how to beat it, what it leaves.
        sb.Draw(_made.Vine.Now, new Vector2(r.Right - 1, r.Y - 2), Color.White);
        var text = new Rectangle(r.X, r.Y - 1, r.Width - 3, r.Height - 9);
        var rows = RowsOf(page, text.Width, text.Height);
        int high = rows.Sum(x => x.High);
        int more = Math.Max(0, high - text.Height);
        if (at == _at) _more = more;
        // (Where there's room to spare the parts stand further from each other.)
        int spare = Math.Clamp((text.Height - high) / 3, 0, 9);
        if (more > 0) Scroller.BeginClip(sb, text);
        float ty = text.Y - MathF.Round(Math.Min(read, more));
        foreach (var row in rows)
        {
            if (ty > text.Bottom) break;
            if (ty + row.High >= text.Y)
            {
                if (row.Head) Lettering.Draw(sb, row.Text, new Vector2(text.X, ty + 12), 12, Lettering.Blood);
                else if (row.Things != null) DrawThings(sb, row.Things, text.X, (int)ty);
                else f.Draw(sb, row.Text, new Vector2(text.X, ty + 1), Dark);
            }
            ty += row.High + (row.High <= 3 ? spare : 0);
        }
        if (more > 0)
        {
            Scroller.EndClip(sb);
            // What goes on above or below fades into the paper.
            const int fade = 9;
            for (int i = 0; i < fade; i++)
            {
                void Paper(int y, float a) => sb.Draw(_made!.Open.Now, new Rectangle(text.X - 1, y, text.Width + 1, 1), new Rectangle(text.X - 1 - o.X + TomePlan.Margin, y - o.Y + TomePlan.Margin, text.Width + 1, 1), Color.White * a);
                if (read < more - 1) Paper(text.Bottom - fade + i, (i + 1f) / fade);
                if (read > 1) Paper(text.Y + fade - 1 - i, (i + 1f) / fade);
            }
            Scroller.Bar(sb, new Rectangle(text.Right, text.Y + 4, 2, text.Height - 8), read, text.Height, high);
        }
        f.DrawCentered(sb, $"{at}", new Vector2(r.Center.X, r.Bottom - 5), Faint);
        Arrow(sb, new Rectangle(o.X + p.InR.Right - 22, o.Y + p.PageR.Bottom - 22, 30, 20), "►", at < All.Count);
        Arrow(sb, new Rectangle(o.X + p.PageL.X - 3, o.Y + p.PageL.Bottom - 20, 30, 20), "◄", true);
    }

    sealed record Row(string Text, int High, bool Head = false, List<(ItemDef Def, int Count)>? Things = null);

    readonly Dictionary<(string, int, int), List<Row>> _rows = new();

    /// <summary>What the right page says, line by line: headings, words, and the things it speaks of.</summary>
    List<Row> RowsOf(BeastPage page, int width, int room)
    {
        if (_rows.TryGetValue((page.Id, width, room), out var have)) return have;
        var rows = RowsOf(page, width, false);
        // (A long page is written closer together.)
        if (rows.Sum(r => r.High) > room) rows = RowsOf(page, width, true);
        return _rows[(page.Id, width, room)] = rows;
    }

    static List<Row> RowsOf(BeastPage page, int width, bool close)
    {
        var rows = new List<Row>();
        void Say(string head, string words, List<(ItemDef, int)>? things = null)
        {
            if (rows.Count > 0) rows.Add(new Row("", close ? 1 : 3));
            rows.Add(new Row(Lettering.Gothic(head), close ? 15 : 17, true));
            foreach (var line in Ui.Font.Wrap(words, width - 2)) rows.Add(new Row(line, 9));
            if (things is { Count: > 0 }) rows.Add(new Row("", close ? 20 : 21, false, things));
        }
        var def = Summons.All.FirstOrDefault(d => d.Boss == page.Kind);
        Say("Where and when", page.Where + " " + page.When, def == null ? null : def.Needs.Select(n => (ItemDb.Get(n.Item), n.Count)).Prepend((ItemDb.Get(def.Item), 0)).ToList());
        Say("How to fight it", page.Fight);
        Say("What it leaves", page.Drops, Things(page.Drops).Select(d => (d, 1)).ToList());
        return rows;
    }

    /// <summary>Things in a row, each in a little inked frame; one with no number is made of those after it.</summary>
    static void DrawThings(SpriteBatch sb, List<(ItemDef Def, int Count)> things, int x, int y)
    {
        foreach (var (d, n) in things)
        {
            var box = new Rectangle(x, y + 2, 18, 18);
            sb.Fill(box, Dark * 0.12f);
            sb.Border(box, n == 0 ? Red : Dark * 0.5f);
            sb.Draw(Sprites.Icon(d.Id), new Vector2(x + 1, y + 3), Color.White);
            if (n > 1) Ui.Font.DrawOutlined(sb, n.ToString(), new Vector2(x + 18 - Ui.Font.Measure(n.ToString()), y + 13), Color.White, Dark);
            x += 21;
            if (n != 0) continue;
            Ui.Font.Draw(sb, "=", new Vector2(x, y + 8), Faint);
            x += 8;
        }
    }

    // ───────────────────────── The picture ─────────────────────────

    /// <summary>What's already painted here is kept only where the next thing drawn is solid.</summary>
    static readonly BlendState Keep = new() { ColorSourceBlend = Blend.Zero, ColorDestinationBlend = Blend.SourceAlpha, AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.SourceAlpha };

    Texture2D? _wet;
    float[] _reach = Array.Empty<float>();
    Color[] _soak = Array.Empty<Color>();

    /// <summary>How far the colour has run, as a picture: solid where it's wet. It creeps out from the middle, unevenly.</summary>
    Texture2D Wet(int w, int h, float k)
    {
        if (_wet == null || _wet.Width != w || _wet.Height != h)
        {
            _wet?.Dispose();
            _wet = new Texture2D(Gfx.Device, w, h);
            _reach = new float[w * h];
            _soak = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    _reach[y * w + x] = MathF.Sqrt((x - w * 0.5f) * (x - w * 0.5f) + (y - h * 0.62f) * (y - h * 0.62f) * 1.5f) + (N.F(x / 17f, y / 17f, 611, 4) - 0.5f) * 74 + 12;
        }
        float far = k * (MathF.Sqrt(w * w + h * h * 1.5f) * 0.62f + 50);
        for (int i = 0; i < _soak.Length; i++) _soak[i] = _reach[i] < far - (i % w + i / w) % 2 * 2 ? Color.White : Color.Transparent;
        GlUpload.Set(_wet, null, _soak);
        return _wet;
    }

    /// <summary>
    /// A beast where it lives. The place is in ink; once one of its kind has been beaten, its colours run into the picture
    /// when it has been open for a moment.
    /// </summary>
    void Picture(SpriteBatch sb, BeastPage page, Rectangle pic, float open, bool beaten)
    {
        var sc = SceneOf(page);
        sb.Fill(pic, Hex(0x3E2616));
        if (!sc.Ready()) return;
        sc.Shown = true;
        float wet = beaten ? Math.Clamp((open - 0.12f) / 0.75f, 0, 1) : 0;
        if (beaten && open is > 0.12f and < 1 && _said != page.Id) { _said = page.Id; Sfx("tomeink", 0.4f); }
        float sway = MathF.Sin(_time * 0.4f) * 5;
        int last = sc.Ink!.Count - 1;
        void Sheets(int a, int b)
        {
            if (wet < 1) sc.Ink!.Draw(sb, pic, a, b, sway, _ => 1);
            if (wet >= 1) sc.Colour!.Draw(sb, pic, a, b, sway, _ => 1);
            else if (wet > 0)
            {
                var mask = Wet(pic.Width, pic.Height, Eased(wet));
                var dyed = _dye.Paint(sb, () =>
                {
                    sc.Colour!.Draw(sb, pic, a, b, sway, _ => 1);
                    sb.End();
                    sb.Begin(blendState: Keep, samplerState: SamplerState.PointClamp);
                    sb.Draw(mask, pic, Color.White);
                });
                sb.Draw(dyed, pic, pic, Color.White);
            }
        }
        Sheets(0, last);
        Beast(sb, page, sc, pic);
        Sheets(last, last + 1);
    }

    string? _said;

    /// <summary>It goes to and fro, stops, shows its teeth, and turns round.</summary>
    void Beast(SpriteBatch sb, BeastPage page, Scene sc, Rectangle pic)
    {
        var t = sc.Beast!;
        int many = sc.Job.Result.Many, w = t.Width / many;
        float room = Math.Max(0, Math.Min((pic.Width - w) / 2f - 5, pic.Width * 0.26f)), speed = 9 + 6 * page.Speed;
        bool paces = room >= 6;
        float walk = paces ? 2 * room / speed : 2.4f, stand = 1.3f, k = (_time + walk / 2) % (2 * (walk + stand));
        bool back = k >= walk + stand;
        if (back) k -= walk + stand;
        bool goes = k < walk;
        float x = paces ? -room + 2 * room * Math.Min(1, k / walk) : 0, q = k - walk;
        bool left = paces && (goes ? back : q > stand * 0.86f ? !back : back);
        if (back) x = -x;
        bool strikes = !goes && q is > 0.35f and < 0.85f;
        int frame = strikes ? many - 1 : goes ? (int)(_time * (3.5f + page.Speed * 0.9f)) % (many - 1) : page.Kind is MonsterKind.Bat or MonsterKind.Ghost ? (int)(_time * 7) % (many - 1) : 0;
        int ground = pic.Bottom - Math.Max(4, pic.Height / 18), up = 0;
        if (Flies(page.Kind)) up = (int)MathF.Round(pic.Height * (page.Boss ? 0.05f : 0.20f) + 3 * MathF.Sin(_time * 2.6f));
        if (strikes) x += MathF.Round(MathF.Sin(q * 80) * 1.2f);
        int px = (int)MathF.Round(pic.X + pic.Width / 2f + x - w / 2f);
        // Its shadow on the ground, then itself.
        int sw = (int)(w * 0.72f) - up / 2;
        for (int i = 0; i < 3; i++) sb.Fill(new Rectangle(px + w / 2 - sw / 2 + i * 3, ground - 2 - i + 1, sw - i * 6, 2 + i * 2 - 1), Color.Black * 0.20f);
        var to = new Rectangle(px, ground - t.Height - up + 1, w, t.Height);
        var seen = Rectangle.Intersect(to, pic);
        var src = new Rectangle(frame * w + (left ? to.Right - seen.Right : seen.X - to.X), seen.Y - to.Y, seen.Width, seen.Height);
        sb.Draw(t, seen, src, Color.White, 0, Vector2.Zero, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
