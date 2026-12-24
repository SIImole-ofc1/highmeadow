using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A furnace from close by: what can be smelted down the left, and on the right the furnace itself in its corner of the
/// smithy, with what goes in on one side, the fire in the middle and what comes out on the other. An arrow fills up while a
/// piece is in the fire. Time goes on while it's open, and the fire goes on when it's shut.
/// </summary>
public sealed class FurnaceMenu
{
    const int W = 388, H = 240, RowH = 18, Rows = 10, ScenW = 244, ScenH = 104;
    const float OpenTime = 0.18f;

    GameState _s = null!;
    World _w = null!;
    Point _at;
    int _sel, _scroll, _times = 1;
    float _scrollF, _t, _pop, _spark, _dry;
    int _done;
    static Print? _room;

    public Point At => _at;
    static readonly PadPage Page = new(LB: Keys.Left, RB: Keys.Right, X: Keys.F, Y: Keys.R);
    public PadPage Pad => Page;

    static Print Room => _room ??= new Print(PaintRoom);

    public void Open(GameState s, World w, Point at)
    {
        (_s, _w, _at) = (s, w, at);
        _ = Room;
        var look = Look;
        _done = look.Done;
        // It opens on what's in the fire, or else on the first thing there's ore for.
        int busy = look.Making is { } r ? Index(r) : -1;
        int can = Enumerable.Range(0, Smelting.Recipes.Count).FirstOrDefault(i => s.HasIngredients(Smelting.Recipes[i]), 0);
        _sel = busy >= 0 ? busy : can;
        _times = 1;
        _scroll = Math.Clamp(_sel - Rows + 2, 0, Math.Max(0, Smelting.Recipes.Count - Rows));
        _scrollF = _scroll;
        _t = _pop = _dry = 0;
    }

    static int Index(Recipe r) => Smelting.Recipes.ToList().IndexOf(r);

    FurnaceLook Look => Smelting.Look(_w, _at.X, _at.Y, _s.Clock);
    Recipe Chosen => Smelting.Recipes[_sel];

    /// <summary>How many of the chosen thing can go in: as far as ore, coal and room go.</summary>
    int MostNow
    {
        get
        {
            var look = Look;
            int room = Smelting.Most - look.Done - look.Left;
            int stuff = _s.IsCreative ? Smelting.Most : Chosen.Needs.Min(n => _s.Inventory.Count(n) / n.Count);
            return Math.Max(0, Math.Min(room, stuff));
        }
    }

    static Rectangle Box0 => Ui.Center(W, H);

    Rectangle Box
    {
        get
        {
            var b = Box0;
            float e = 1 - MathF.Pow(1 - Math.Clamp(_t / OpenTime, 0, 1), 3);
            b.Y += (int)MathF.Round((1 - e) * 14);
            return b;
        }
    }

    Rectangle Row(int i) => new(Box.X + 10, Box.Y + 26 + (int)MathF.Round((i - _scrollF) * RowH), 114, RowH - 1);
    Rectangle Scene => new(Box.Right - ScenW - 11, Box.Y + 26, ScenW, ScenH);
    Rectangle OutSlot => new(Scene.Right - 52, Scene.Y + 38, 32, 32);
    Rectangle InSlot(int i) => new(Scene.X + 14, Scene.Y + 24 + i * 30, 24, 24);
    Rectangle Less => new(Scene.X + 2, Box.Bottom - 40, 14, 16);
    Rectangle More => new(Scene.X + 52, Box.Bottom - 40, 14, 16);
    Rectangle PutIn => new(Scene.X + 74, Box.Bottom - 40, 80, 16);
    Rectangle Rake => new(Scene.Right - 82, Box.Bottom - 40, 80, 16);

    /// <summary>Whether it's still open.</summary>
    public bool Update(float dt, Input input, List<GameEvent> ev, Action<string, float> sound)
    {
        _t = Math.Min(OpenTime, _t + dt);
        _pop = Math.Max(0, _pop - dt * 2.4f);
        _dry = Math.Max(0, _dry - dt * 2);
        _spark += dt;
        if (!Smelting.Is(_w, _at.X, _at.Y)) return false; // (a friend took it away)
        if (input.Cancel || input.RightPressed || input.BackpackPressed)
        {
            sound("menu", 0.5f);
            return false;
        }
        var look = Look;
        if (look.Done > _done)
        {
            _pop = 1;
            sound("lighter", 0.35f);
            sound("coin", 0.3f);
        }
        _done = look.Done;

        // The list.
        int count = Smelting.Recipes.Count, before = _sel;
        if (input.MenuUp) _sel = (_sel + count - 1) % count;
        if (input.MenuDown) _sel = (_sel + 1) % count;
        if (input.Wheel != 0) _scroll = Math.Clamp(_scroll - input.Wheel, 0, Math.Max(0, count - Rows));
        else if (_sel != before) _scroll = Math.Clamp(_scroll, _sel - Rows + 1, _sel);
        Scroller.Ease(ref _scrollF, _scroll, dt);
        for (int i = _scroll; i < Math.Min(count, _scroll + Rows); i++)
            if (Row(i).Contains(input.Mouse) && input.LeftPressed) _sel = i;
        if (_sel != before)
        {
            _times = 1;
            sound("select", 0.4f);
        }

        // How many: from one up to all there's ore for, and round again.
        int most = Math.Max(1, MostNow), step = input.Shift ? 5 : 1, turn = (input.MenuRight ? step : 0) - (input.MenuLeft ? step : 0);
        if (input.LeftPressed && More.Contains(input.Mouse)) turn = step;
        if (input.LeftPressed && Less.Contains(input.Mouse)) turn = -step;
        _times = Math.Clamp(_times, 1, most);
        if (turn != 0)
        {
            int to = _times + turn;
            _times = to > most ? _times == most ? 1 : most : to < 1 ? _times == 1 ? most : 1 : to;
            sound("select", 0.5f);
        }

        if (input.Confirm || input.InteractPressed || input.LeftPressed && PutIn.Contains(input.Mouse))
        {
            // With nothing left to put in, the same key takes out what's ready.
            if (MostNow == 0 && look.Done > 0) Smelting.Fetch(_s, _w, _at.X, _at.Y, ev);
            else if (!Smelting.Load(_s, _w, _at.X, _at.Y, Chosen, _times, ev)) _dry = 1;
            _times = Math.Clamp(_times, 1, Math.Max(1, MostNow));
        }
        else if (input.Pressed(Keys.F) || input.LeftPressed && OutSlot.Contains(input.Mouse))
        {
            if (!Smelting.Fetch(_s, _w, _at.X, _at.Y, ev) && ev.Count == 0) sound("fail", 0.4f);
        }
        else if (input.Pressed(Keys.R) || input.LeftPressed && Rake.Contains(input.Mouse) && look.Burning)
        {
            if (Smelting.RakeOut(_s, _w, _at.X, _at.Y, ev)) sound("bones", 0.5f);
            else if (ev.Count == 0) sound("fail", 0.4f);
        }
        _done = Look.Done;
        return true;
    }

    /// <summary>"8 s", "1 min 20 s".</summary>
    public static string Span(float seconds)
    {
        int s = Math.Max(1, (int)MathF.Ceiling(seconds));
        return s < 60 ? $"{s} s" : s % 60 == 0 ? $"{s / 60} min" : $"{s / 60} min {s % 60} s";
    }

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        float e = Math.Clamp(_t / OpenTime, 0, 1);
        Ui.Dim(sb, 0.45f * e);
        var box = Box;
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 3, "Furnace");
        var look = Look;

        // What can be made.
        Scroller.BeginClip(sb, new Rectangle(box.X + 6, box.Y + 25, 126, Rows * RowH));
        int from = Math.Max(0, (int)MathF.Floor(_scrollF));
        for (int i = from; i < Math.Min(Smelting.Recipes.Count, from + Rows + 1); i++)
        {
            var r = Smelting.Recipes[i];
            var row = Row(i);
            bool can = _s.IsCreative || _s.HasIngredients(r), sel = i == _sel;
            if (sel)
            {
                sb.Fill(row, Ui.Highlight);
                sb.Border(row, Hex(0xD9A441));
            }
            sb.Draw(Sprites.Icon(r.Output), new Vector2(row.X + 1, row.Y), Color.White * (can ? 1 : 0.45f));
            f.Draw(sb, r.Def.Name, new Vector2(row.X + 19, row.Y + 5), can ? Gfx.TextDark : Ui.Muted);
        }
        Scroller.EndClip(sb);
        Scroller.Bar(sb, new Rectangle(box.X + 126, box.Y + 26, 3, Rows * RowH - 1), _scrollF, Rows, Smelting.Recipes.Count);

        DrawScene(sb, look, time);

        // How far it is, in words.
        var scene = Scene;
        int y = scene.Bottom + 7;
        string said = look.Burning
            ? $"{look.Making!.Def.Name}: {(look.Left == 1 ? "the last one" : look.Left + " to go")}, ready in {Span(look.AllSeconds)}"
            : look.Done > 0 ? $"Ready: {look.Done} {look.Making!.Def.Name}. Take {(look.Done == 1 ? "it" : "them")} out!"
            : "The fire's out. Put in some ore and coal.";
        f.DrawCentered(sb, said, new Vector2(scene.Center.X, y), Gfx.TextDark);

        // What it takes, for as many as are to go in.
        var cur = Chosen;
        y += 15;
        Ui.Rule(sb, scene.X, y - 3, scene.Width);
        sb.Draw(Sprites.Icon(cur.Output), new Vector2(scene.X, y), Color.White);
        f.Draw(sb, cur.Def.Name + (cur.Count > 1 ? $" x{cur.Count}" : ""), new Vector2(scene.X + 20, y), Gfx.TextDark);
        f.Draw(sb, $"{Span(Smelting.RealSeconds(cur))} each", new Vector2(scene.X + 20, y + 9), Ui.Muted);
        int x = scene.X + 108;
        foreach (var n in cur.Needs)
        {
            int have = _s.Inventory.Count(n), want = n.Count * _times;
            sb.Draw(Sprites.Icon(n.Item), new Vector2(x, y), Color.White);
            string s = _s.IsCreative ? $"{want}" : $"{Math.Min(have, 999)}/{want}";
            f.Draw(sb, s, new Vector2(x + 18, y + 5), _s.IsCreative || have >= want ? Hex(0x3F8236) : Hex(0xB5452F));
            x += 18 + f.Measure(s) + 10;
        }

        bool fits = Smelting.CantLoad(_s, _w, _at.X, _at.Y, cur, _times) == null;
        Button(sb, Less, "◄", true);
        f.DrawCentered(sb, _times.ToString(), new Vector2((Less.Right + More.X) / 2f, Less.Y + 4), Gfx.TextDark);
        Button(sb, More, "►", true);
        bool take = MostNow == 0 && look.Done > 0;
        Button(sb, PutIn, take ? "Take it out" : "Into the fire", fits || take);
        if (look.Burning) Button(sb, Rake, "Rake it out", true, Hex(0x9A6A4A));
        Ui.Hints(sb, box.Right - 12, box.Bottom - 17, ("◄►", "how many"), ("E", take ? "take out" : "put in"), ("F", "take out"), ("R", "rake out"), ("Esc", "close"));
    }

    void Button(SpriteBatch sb, Rectangle r, string text, bool on, Color? ink = null)
    {
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x2B1D14));
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x2B1D14));
        var c = on ? ink ?? Hex(0x5AAE4A) : Hex(0xA89878);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), c);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Color.Lerp(c, Color.White, 0.35f));
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), Color.Lerp(c, Color.Black, 0.25f));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X + 0.5f, r.Y + 4), on ? Color.White : Hex(0xE8DCC4));
    }

    static readonly Color[] FireInks = { Hex(0x8A1E12), Hex(0xD0421C), Hex(0xF07A24), Hex(0xFFB53E), Hex(0xFFE98A), Hex(0xFFFBE0) };

    void DrawScene(SpriteBatch sb, FurnaceLook look, float time)
    {
        var f = Gfx.Font;
        var r = Scene;
        sb.Fill(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Hex(0x2B1810));
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xD9A441));
        sb.Fill(r, Hex(0x3A2A2A));
        if (Room.Tex is { } room) sb.Draw(room, new Vector2(r.X, r.Y), Color.White);
        Scroller.BeginClip(sb, r);
        float flick = WorldRenderer.Flicker(time, 77, true);
        var mouth = new Rectangle(r.X + MouthX - MouthW / 2, r.Y + MouthY - MouthH, MouthW, MouthH);
        if (look.Burning)
        {
            // The light of it on the stones and the floor.
            sb.Draw(Gfx.Glow, new Rectangle(mouth.Center.X - 74, mouth.Center.Y - 58, 148, 116), new Color(255, 150, 60) * (0.34f * flick));
            sb.Draw(Gfx.Glow, new Rectangle(mouth.Center.X - 40, mouth.Bottom - 8, 80, 26), new Color(255, 170, 80) * (0.4f * flick));
            // The fire: every column a tongue of its own, white at the foot and red at the tip.
            for (int x = 0; x < MouthW; x++)
            {
                float mid = 1 - MathF.Abs(x - (MouthW - 1) / 2f) / (MouthW / 2f);
                float tall = MouthH * (0.24f + 0.62f * MathF.Pow(mid, 0.7f)) * (0.55f + 0.75f * Noise.Smooth(x * 0.33f + 9, time * 5.2f, 4501)) * flick;
                int roof = (int)((1 - MathF.Sqrt(Math.Max(0, 1 - MathF.Pow((x - (MouthW - 1) / 2f) / (MouthW / 2f), 2)))) * 9);
                int h = (int)Math.Min(tall, MouthH - roof - 1);
                for (int y = 0; y < h; y++)
                {
                    float k = y / Math.Max(1f, tall) + (Noise.Smooth(x * 0.5f, y * 0.4f + time * 9, 4502) - 0.5f) * 0.35f;
                    var ink = FireInks[Math.Clamp((int)((1 - k) * FireInks.Length), 0, FireInks.Length - 1)];
                    sb.Fill(new Rectangle(mouth.X + x, mouth.Bottom - 5 - y, 1, 1), ink);
                }
            }
            // Sparks, up and away.
            for (int i = 0; i < 7; i++)
            {
                float t = time * (0.5f + i * 0.06f) + i * 0.37f, k = t % 1;
                int n = (int)t * 13 + i;
                var p = new Vector2(mouth.Center.X + (Noise.Hash(n, i, 4503) - 0.5f) * 26 + MathF.Sin(t * 9 + i) * 3, mouth.Bottom - 12 - k * 46);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Color.Lerp(Hex(0xFFF0B0), Hex(0xE0501E), k) * (1 - k));
            }
        }
        else
        {
            // Embers, going grey.
            for (int x = 3; x < MouthW - 3; x++)
                if (Noise.Hash(x, 1, 4504) < 0.3f)
                    sb.Fill(new Rectangle(mouth.X + x, mouth.Bottom - 6 - x % 2, 1, 1), Hex(0xC8401E) * (0.45f + 0.35f * MathF.Sin(time * 1.6f + x)));
        }
        // The coals it lies on.
        for (int x = 1; x < MouthW - 1; x++)
        {
            float h = Noise.Hash(x, 0, 4505);
            sb.Fill(new Rectangle(mouth.X + x, mouth.Bottom - 4 - (int)(h * 2), 1, 4 + (int)(h * 2)), look.Burning && h > 0.55f ? Color.Lerp(Hex(0xE0501E), Hex(0xFFB53E), (h - 0.55f) * 2 * flick) : h > 0.3f ? Hex(0x2C2226) : Hex(0x453A3C));
        }

        // What goes in, on the left.
        var going = look.Burning ? look.Making! : Chosen;
        int k0 = 0;
        foreach (var n in going.Needs.Take(2))
        {
            var slot = InSlot(k0);
            DrawSlot(sb, slot);
            int inside = look.Burning ? n.Count * look.Left : 0;
            sb.Draw(Sprites.Icon(n.Item), new Vector2(slot.X + 4, slot.Y + 4), Color.White * (inside > 0 ? 1 : 0.35f));
            if (inside > 0) Count(sb, slot, inside);
            // A line of sparks from the slot into the fire.
            for (int i = 0; i < 6 && look.Burning; i++)
            {
                float t = (time * 0.9f + i / 6f + k0 * 0.5f) % 1;
                sb.Fill(new Rectangle((int)MathHelper.Lerp(slot.Right + 2, mouth.X - 3, t), (int)MathHelper.Lerp(slot.Center.Y, mouth.Center.Y + 4, t), 1, 1), Hex(0xFFC46A) * MathF.Sin(t * MathF.PI));
            }
            k0++;
        }

        // The arrow to the finished things, filling up.
        var outSlot = OutSlot;
        int ax = mouth.Right + 7, ay = outSlot.Center.Y, aw = outSlot.X - 5 - ax;
        for (int x = 0; x < aw; x++)
        {
            int half = x < aw - 9 ? 3 : 8 - (x - (aw - 9));
            if (half < 0) break;
            bool full = look.Burning && x < aw * look.Progress;
            sb.Fill(new Rectangle(ax + x, ay - half - 1, 1, half * 2 + 3), Hex(0x1E1214));
            sb.Fill(new Rectangle(ax + x, ay - half, 1, half * 2 + 1), full ? Color.Lerp(Hex(0xE0601E), Hex(0xFFD45A), x / (float)aw) : Hex(0x6A5A52));
            if (full) sb.Fill(new Rectangle(ax + x, ay - half, 1, 1), Hex(0xFFF0B0));
        }
        if (look.Burning) f.DrawCentered(sb, Span(look.Seconds), new Vector2(ax + aw / 2f - 2, ay + 12), Hex(0xFFE0A8));

        // What's come out.
        DrawSlot(sb, outSlot, look.Done > 0);
        var making = look.Making ?? Chosen;
        float grow = 1 + 0.35f * MathF.Sin(_pop * MathF.PI);
        int size = (int)(24 * grow);
        sb.Draw(Sprites.Icon(making.Output), new Rectangle(outSlot.Center.X - size / 2, outSlot.Center.Y - size / 2, size, size), Color.White * (look.Done > 0 ? 1 : 0.28f));
        if (look.Done > 0) Count(sb, outSlot, look.Done * making.Count);
        if (_pop > 0)
            for (int i = 0; i < 10; i++)
            {
                float a = i * MathF.Tau / 10, far = 12 + (1 - _pop) * 16;
                sb.Fill(new Rectangle((int)(outSlot.Center.X + MathF.Cos(a) * far), (int)(outSlot.Center.Y + MathF.Sin(a) * far), 1, 1), Hex(0xFFF0B0) * _pop);
            }
        Scroller.EndClip(sb);
    }

    static void Count(SpriteBatch sb, Rectangle slot, int n)
    {
        string s = n.ToString();
        Gfx.Font.DrawOutlined(sb, s, new Vector2(slot.Right - 2 - Gfx.Font.Measure(s), slot.Bottom - 9), Color.White, Hex(0x2B1D14));
    }

    static void DrawSlot(SpriteBatch sb, Rectangle r, bool bright = false)
    {
        sb.Fill(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0x1E1214));
        sb.Fill(r, bright ? Hex(0xF2C14E) : Hex(0x8A6A48));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xE8D2A2));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), Hex(0xB8986A));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, 1, r.Height - 2), Hex(0xC8AA7A));
    }

    // ───────────────────────── The corner of the smithy ─────────────────────────

    const int MouthX = 104, MouthY = 86, MouthW = 34, MouthH = 34;

    static Canvas PaintRoom()
    {
        var c = new Canvas(ScenW, ScenH);
        float H(int x, int y, int seed) => Noise.Hash(x, y, seed);
        // A wall of big dark bricks, lighter where the light falls.
        for (int y = 0; y < ScenH; y++)
            for (int x = 0; x < ScenW; x++)
            {
                int row = y / 8, bx = (x + row % 2 * 9) / 18;
                bool seam = y % 8 == 7 || (x + row % 2 * 9) % 18 == 17;
                float near = Math.Clamp(1 - Vector2.Distance(new Vector2(x, y * 1.2f), new Vector2(MouthX, 78)) / 130f, 0, 1);
                var brick = Color.Lerp(Hex(0x4A3638), Hex(0x6E4C40), H(bx, row, 4510) * 0.8f);
                if (y % 8 == 0) brick = Color.Lerp(brick, Hex(0xA07860), 0.3f);
                var ink = seam ? Hex(0x2E2226) : Color.Lerp(brick, Hex(0x584448), H(x, y, 4511) * 0.25f);
                c.Set(x, y, Color.Lerp(ink, Hex(0xC87A48), near * 0.28f));
            }
        // The floor: worn flags.
        for (int y = 86; y < ScenH; y++)
            for (int x = 0; x < ScenW; x++)
            {
                bool seam = y is 86 or 94 || (x + (y > 94 ? 13 : 0)) % 27 == 0;
                c.Set(x, y, seam ? Hex(0x2A2024) : Color.Lerp(Hex(0x6E5C54), Hex(0x8A7464), H(x / 3, y, 4512)));
            }
        // The chimney breast, up into the dark, and the hood over the fire.
        Color sl = Hex(0xB4AAA2), sm = Hex(0x8A807C), sd = Hex(0x5C5456), line = Hex(0x2A2226);
        void Stones(int x0, int y0, int x1, int y1, int bh, int bw)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int row = (y - y0) / bh, off = row % 2 * bw / 2, bx = (x - x0 + off) / bw;
                    int ix = (x - x0 + off) % bw, iy = (y - y0) % bh;
                    float h = H(bx + x0, row + y0, 4513);
                    var ink = iy == bh - 1 || ix == bw - 1 ? line : iy == 0 ? sl : ix == bw - 2 || iy == bh - 2 ? sd : Color.Lerp(sm, h > 0.5f ? sl : sd, 0.35f * h);
                    if (x == x0 || x == x1) ink = line;
                    c.Set(x, y, ink);
                }
        }
        Stones(MouthX - 19, 0, MouthX + 18, 22, 6, 12);
        for (int k = 0; k < 12; k++)
        {
            int half = 20 + k * 2;
            c.HLine(MouthX - half, MouthX + half - 1, 22 + k, k is 0 or 11 ? line : k == 1 ? sl : k > 8 ? sd : sm);
            c.Set(MouthX - half, 22 + k, line);
            c.Set(MouthX + half - 1, 22 + k, line);
            if (k % 4 == 2) for (int x = MouthX - half + 5; x < MouthX + half - 4; x += 11) c.Set(x, 22 + k, sd);
        }
        Stones(MouthX - 38, 34, MouthX + 37, 90, 8, 15);
        // Iron bands with rivets.
        foreach (int y in new[] { 37, 88 })
        {
            c.Rect(MouthX - 39, y, 78, 3, Hex(0x3A363E));
            c.HLine(MouthX - 39, MouthX + 38, y, Hex(0x7A7684));
            for (int x = MouthX - 36; x < MouthX + 38; x += 9) c.Set(x, y + 1, Hex(0xB8B4C0));
        }
        // The mouth: an arch of wedge stones round the dark.
        int mx = MouthX - MouthW / 2;
        for (int y = -6; y <= MouthH; y++)
            for (int x = -6; x < MouthW + 6; x++)
            {
                float dx = (x - (MouthW - 1) / 2f) / (MouthW / 2f), rise = 9;
                int py = MouthY - MouthH + y;
                float inTop = dx is > -1 and < 1 ? (1 - MathF.Sqrt(1 - dx * dx)) * rise : 99;
                bool inside = x >= 0 && x < MouthW && y >= inTop && y < MouthH;
                float ex = (x - (MouthW - 1) / 2f) / (MouthW / 2f + 5);
                float outTop = ex is > -1 and < 1 ? (1 - MathF.Sqrt(1 - ex * ex)) * (rise + 6) - 5 : 99;
                bool ring = !inside && y >= outTop && y < MouthH;
                if (inside) c.Set(mx + x, py, Color.Lerp(Hex(0x1A0E10), Hex(0x2E1614), y / (float)MouthH));
                else if (ring)
                {
                    float ang = MathF.Atan2(y - MouthH * 0.55f, x - MouthW / 2f);
                    int wedge = (int)MathF.Floor(ang * 5.2f);
                    bool seam = MathF.Abs(ang * 5.2f - MathF.Round(ang * 5.2f)) < 0.1f;
                    c.Set(mx + x, py, seam ? line : wedge % 2 == 0 ? Hex(0xC09A7A) : Hex(0xA07C62));
                }
            }
        c.Rect(mx - 6, MouthY, MouthW + 12, 3, Hex(0x3A363E));
        c.HLine(mx - 6, mx + MouthW + 5, MouthY, Hex(0x8A8694));
        // Tongs, a poker and a hammer on the wall, over a shelf with bars on it.
        void Hang(int x, int y, int len)
        {
            c.Set(x, y, Hex(0xC8A878));
            c.VLine(x, y + 1, y + len, Hex(0x2E2A32));
            c.VLine(x + 1, y + 1, y + len, Hex(0x6A6674));
        }
        Hang(168, 6, 22);
        Hang(174, 6, 22);
        c.Line(168, 28, 171, 33, Hex(0x4A4652));
        c.Line(175, 28, 172, 33, Hex(0x4A4652));
        Hang(184, 6, 20);
        c.Rect(181, 25, 8, 5, Hex(0x6A6674));
        c.HLine(181, 188, 25, Hex(0xA8A4B2));
        c.Rect(200, 26, 40, 3, Hex(0x7A5030));
        c.HLine(200, 239, 26, Hex(0xA87848));
        c.HLine(200, 239, 29, Hex(0x2A1A12));
        Color[] bars = { Hex(0xD98A54), Hex(0xC8CCD4), Hex(0xF2C14E) };
        for (int i = 0; i < 3; i++)
        {
            int x = 203 + i * 12;
            c.Rect(x, 22, 10, 4, bars[i]);
            c.HLine(x + 1, x + 8, 22, Color.Lerp(bars[i], Color.White, 0.5f));
            c.HLine(x, x + 9, 25, Color.Lerp(bars[i], Color.Black, 0.4f));
        }
        c.Rect(209, 18, 10, 4, bars[1]);
        c.HLine(210, 217, 18, Color.White);
        // A heap of coal by the fire, and the bellows.
        for (int i = 0; i < 26; i++)
        {
            float a = H(i, 0, 4514), b = H(i, 1, 4514);
            int x = 48 + (int)(a * 20), y = 97 - (int)(b * (1 - MathF.Abs(a - 0.5f) * 2) * 10);
            c.Rect(x, y, 3, 2, Hex(0x1E1A20));
            c.Set(x, y, Hex(0x5A5662));
        }
        c.Poly(Hex(0x8A4A2A), new Vector2(150, 92), new Vector2(166, 84), new Vector2(172, 90), new Vector2(166, 98));
        c.Line(150, 92, 143, 90, Hex(0x5A5662), 2);
        c.Line(166, 84, 178, 80, Hex(0xB07A48));
        c.Line(166, 98, 178, 99, Hex(0xB07A48));
        for (int i = 0; i < 3; i++) c.Line(156 + i * 4, 90 - i, 156 + i * 4, 95 + i, Hex(0x5A2A1A));
        return c;
    }
}
