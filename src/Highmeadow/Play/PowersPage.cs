using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The page of superpowers: twelve gems in a night sky over the hills, the four keys under them, and beside them a paper that tells
/// what the chosen one does, how soon it comes back and how strong it is. Sparks are spent here.
/// </summary>
public sealed class PowersPage
{
    const int W = 400, H = 252, SkyX = 10, SkyY = 42, SkyW = 228, SkyH = 142, Cols = 4, PaperX = 244, PaperY = 42, PaperW = 147, PaperH = 192;
    static readonly Color Ink = Hex(0x3A2A1E), Green = Hex(0x3E7A2A), Red = Hex(0xB5452F), Gold = Hex(0xFFD45A);

    /// <summary>The controller's buttons here.</summary>
    public static readonly PadPage Pad = new(LB: Keys.K, RB: Keys.K, X: Keys.G, Y: Keys.T);

    int _sel;
    float _t, _newT = 9, _noteT;
    string _note = "";
    readonly NoticeBoard _board = new("Superpowers");
    static Print? _sky;

    static Rectangle Box => Ui.Center(W, H);
    static Rectangle Paper => new(Box.X + PaperX, Box.Y + PaperY, PaperW, PaperH);
    static Rectangle Quicker => new(Paper.X + 8, Paper.Bottom - 47, PaperW - 16, 19);
    static Rectangle Stronger => new(Paper.X + 8, Paper.Bottom - 25, PaperW - 16, 19);
    static Rectangle KeyBox(int i) => new(Box.X + 78 + i * 40, Box.Y + 194, 24, 24);
    static Vector2 GemAt(int i) => new(Box.X + SkyX + 32 + i % Cols * 55 + (i / Cols % 2 == 0 ? -3 : 3), Box.Y + SkyY + 24 + i / Cols * 42 + (i % 2 == 0 ? 0 : 4));

    public Power Chosen => (Power)_sel;
    public void Show(Power p) => _sel = (int)p;

    public static void GetReady()
    {
        NoticeBoard.GetReady("Superpowers", Box);
        _sky ??= new Print(() => Sprites.PowerSky(SkyW, SkyH), ahead: true);
    }

    public void Open(GameState s)
    {
        GetReady();
        _t = 0;
        _newT = 9;
        _noteT = 0;
    }

    /// <summary>What happened on it: still open, closed, or turned over to the level-up tree.</summary>
    public enum Did { Nothing, Close, Tree }

    public Did Update(float dt, Input input, GameState s, Action<string> sound)
    {
        _t += dt;
        _newT += dt;
        _noteT = Math.Max(0, _noteT - dt);
        if (_t > 0.1f && input.Pressed(Keys.K)) return Did.Tree;
        if (_t > 0.1f && (input.Cancel || input.RightPressed || input.Pressed(Keys.P) || input.BackpackPressed)) return Did.Close;

        int was = _sel, n = Powers.All.Length;
        if (input.MenuLeft) _sel = _sel % Cols == 0 ? _sel + Cols - 1 : _sel - 1;
        if (input.MenuRight) _sel = _sel % Cols == Cols - 1 ? _sel - Cols + 1 : _sel + 1;
        if (input.MenuUp) _sel = (_sel - Cols + n) % n;
        if (input.MenuDown) _sel = (_sel + Cols) % n;

        bool learn = _t > 0.15f && (input.Confirm || input.Pressed(Keys.E)), better = input.Pressed(Keys.G);
        int key = input.SlotKey();
        if (input.Pressed(Keys.T))
        {
            // Round the keys, one after another, and off again.
            int at = Array.IndexOf(s.PowerSlots, (Power?)Chosen);
            key = at == Powers.Slots - 1 ? at : at + 1;
        }
        if (input.LeftPressed || input.MouseIdle == 0 && input.MouseInView)
        {
            for (int i = 0; i < n; i++)
                if (Vector2.Distance(GemAt(i), input.Mouse.ToVector2()) < 17 && input.LeftPressed) _sel = i;
            if (input.LeftPressed)
            {
                if (Quicker.Contains(input.Mouse)) learn = true;
                else if (Stronger.Contains(input.Mouse)) better = true;
                for (int i = 0; i < Powers.Slots; i++) if (KeyBox(i).Contains(input.Mouse)) key = i;
                if (_t > 0.15f && !Box.Contains(input.Mouse)) return Did.Close;
            }
        }
        if (was != _sel) { sound("menu"); _noteT = 0; }

        var p = Chosen;
        if (learn)
        {
            bool had = s.Knows(p);
            if (had ? s.Quicken(p) : s.LearnPower(p)) Done(sound);
            else No(sound, had && Powers.QuickCost(s.Quickness(p)) == 0 ? "It can't come back any quicker" : "Not enough sparks");
        }
        else if (better)
        {
            if (s.Strengthen(p)) Done(sound);
            else No(sound, !s.Knows(p) ? "Learn it first" : Powers.StrongCost(s.Strength(p)) == 0 ? "It's as strong as can be" : "Not enough sparks");
        }
        else if (key is >= 0 and < Powers.Slots)
        {
            if (s.PutOnKey(p, key)) sound("select");
            else No(sound, "Learn it first");
        }
        return Did.Nothing;
    }

    void Done(Action<string> sound)
    {
        sound("plearn");
        _newT = 0;
        _noteT = 0;
    }

    void No(Action<string> sound, string why)
    {
        sound("fail");
        (_note, _noteT) = (why, 2.2f);
    }

    // ───────────────────────── Drawing it ─────────────────────────

    /// <summary>A spark: a small star with four points.</summary>
    public static void Spark(SpriteBatch sb, Vector2 at, Color c, bool bright = true)
    {
        int x = (int)at.X, y = (int)at.Y;
        sb.Fill(new Rectangle(x, y - 3, 1, 7), c);
        sb.Fill(new Rectangle(x - 3, y, 7, 1), c);
        sb.Fill(new Rectangle(x - 1, y - 1, 3, 3), c);
        if (bright) sb.Fill(new Rectangle(x, y, 1, 1), Color.White);
    }

    public void Draw(SpriteBatch sb, GameState s, float time) => _board.Hang(sb, Box, () => DrawPage(sb, s, time));

    void DrawPage(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var box = Box;
        int sparks = s.Sparks;
        Spark(sb, new Vector2(box.X + 17, box.Y + 30), sparks > 0 ? Hex(0xE09A1E) : Ui.Muted);
        f.Draw(sb, sparks switch { 0 => "No sparks to spend", 1 => "1 spark to spend", _ => $"{sparks} sparks to spend" }, new Vector2(box.X + 25, box.Y + 26), sparks > 0 ? Green : Gfx.TextMid);
        const string from = "One with each level, one with each new boss";
        f.Draw(sb, from, new Vector2(box.Right - 11 - f.Measure(from), box.Y + 26), Ui.Muted);

        // ── The sky with the twelve of them ──
        var sky = new Rectangle(box.X + SkyX, box.Y + SkyY, SkyW, SkyH);
        sb.Fill(new Rectangle(sky.X - 2, sky.Y - 2, sky.Width + 4, sky.Height + 4), Hex(0x4A2C16));
        sb.Fill(new Rectangle(sky.X - 1, sky.Y - 1, sky.Width + 2, sky.Height + 2), Hex(0xB07A3C));
        if (_sky?.Tex is { } night) sb.Draw(night, new Vector2(sky.X, sky.Y), Color.White);
        else sb.Fill(sky, Hex(0x1A2048));
        // A thread of light from one to the next that's known, like a constellation.
        var known = Enumerable.Range(0, Powers.All.Length).Where(i => s.Knows((Power)i)).ToList();
        for (int i = 0; i + 1 < known.Count; i++)
        {
            Vector2 a = GemAt(known[i]), b = GemAt(known[i + 1]);
            int steps = (int)(Vector2.Distance(a, b) / 4);
            for (int j = 0; j <= steps; j++)
            {
                var p = Vector2.Lerp(a, b, j / (float)steps);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Hex(0xD8E0FF) * (0.55f + 0.35f * MathF.Sin(time * 2 - j * 0.5f)));
            }
        }
        for (int i = 0; i < Powers.All.Length; i++)
        {
            var p = (Power)i;
            var def = Powers.Def(p);
            bool has = s.Knows(p);
            var c = GemAt(i);
            float hop = i == _sel ? MathF.Round(MathF.Sin(time * 3.2f)) : 0;
            if (has) sb.Draw(Gfx.Glow, new Rectangle((int)c.X - 27, (int)c.Y - 27, 54, 54), Hex(def.Colour) * (0.34f + 0.08f * MathF.Sin(time * 2 + i)));
            var gem = Sprites.Gem(p, has);
            sb.Draw(gem, new Vector2((int)c.X - Sprites.GemSize / 2, (int)c.Y - Sprites.GemSize / 2 + hop), Color.White);
            if (i == _sel)
                for (int k = 0; k < 40; k++)
                {
                    float a = k * MathF.Tau / 40 + time * 0.5f;
                    if (k % 5 < 3) sb.Fill(new Rectangle((int)MathF.Round(c.X + MathF.Cos(a) * 18), (int)MathF.Round(c.Y + hop + MathF.Sin(a) * 18), 1, 1), Hex(0xFFF0B8));
                }
            if (!has && sparks > 0) Spark(sb, c + new Vector2(11, -11), Gold * (0.6f + 0.4f * MathF.Sin(time * 4 + i)));
            // Its key, on a small plate.
            if (Array.IndexOf(s.PowerSlots, (Power?)p) is >= 0 and var on)
            {
                string key = Input.PowerNames[on];
                int w = f.Measure(key) + 4;
                var plate = new Rectangle((int)c.X - w / 2, (int)c.Y + 12, w, 9);
                sb.Fill(new Rectangle(plate.X - 1, plate.Y - 1, plate.Width + 2, plate.Height + 2), Hex(0x3A2212));
                sb.Fill(plate, Hex(0xF6E4B8));
                f.Draw(sb, key, new Vector2(plate.X + 2, plate.Y), Ink);
            }
        }
        if (_newT < 0.8f)
        {
            float k = _newT / 0.8f;
            var c = GemAt(_sel);
            for (int i = 0; i < 48; i++)
            {
                float a = i * MathF.Tau / 48, r = 14 + 34 * (1 - (1 - k) * (1 - k));
                sb.Fill(new Rectangle((int)(c.X + MathF.Cos(a) * r), (int)(c.Y + MathF.Sin(a) * r), i % 4 == 0 ? 3 : 1, i % 4 == 0 ? 3 : 1), (i % 2 == 0 ? Color.White : Hex(Powers.All[_sel].Colour)) * (1 - k));
            }
        }

        // ── The four keys ──
        f.Draw(sb, "On your", new Vector2(box.X + 18, box.Y + 197), Gfx.TextMid);
        f.Draw(sb, "keys", new Vector2(box.X + 18, box.Y + 207), Gfx.TextMid);
        for (int i = 0; i < Powers.Slots; i++)
        {
            var r = KeyBox(i);
            sb.Panel(r, parchment: false);
            var inner = new Rectangle(r.X + 3, r.Y + 3, 18, 18);
            if (s.PowerSlots[i] is { } p) sb.Draw(Sprites.PowerIcon(p), new Vector2(inner.X, inner.Y), Color.White);
            else sb.Fill(inner, Hex(0x2A1A10) * 0.6f);
            if (s.PowerSlots[i] == Chosen) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Hex(0xE0AE48));
            // (With a controller: which way to tilt the stick.)
            if (Pads.InUse) Hud.Arrow(sb, new Vector2(r.Right + 6, r.Center.Y), i, Ink);
            else f.Draw(sb, Input.PowerNames[i], new Vector2(r.Right + 4, r.Y + 8), Ink);
        }

        DrawPaper(sb, s, time);
        var known1 = s.Knows(Chosen);
        var hints = new List<(string, string)> { ("E", known1 ? "quicker" : "learn") };
        if (known1) { hints.Add(("G", "stronger")); hints.Add(Pads.InUse ? ("T", "its key") : ("1-4", "its key")); }
        hints.Add(("K", "level-up tree"));
        hints.Add(("Esc", "back"));
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, hints.ToArray());
    }

    void DrawPaper(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var r = Paper;
        var p = Chosen;
        var def = Powers.Def(p);
        bool has = s.Knows(p);
        int quick = s.Quickness(p), strong = s.Strength(p), cx = r.Center.X, w = r.Width - 16;
        QuestPaper.Sheet(sb, r);
        sb.Draw(Gfx.Glow, new Rectangle(cx - 26, r.Y - 2, 52, 52), Hex(def.Colour) * (has ? 0.45f : 0.15f));
        sb.Draw(Sprites.Gem(p, has), new Vector2(cx - Sprites.GemSize / 2, r.Y + 8), Color.White);
        int y = r.Y + 43;
        if (Lettering.Knows(def.Name))
        {
            int px = Lettering.Fit(def.Name, w, 14);
            Lettering.Draw(sb, def.Name, new Vector2(cx - Lettering.Measure(def.Name, px) / 2, y + 12), px, Lettering.Brown);
        }
        else f.DrawCentered(sb, def.Name, new Vector2(cx, y + 7), Ink);
        y += 20;
        foreach (var line in f.Wrap(Powers.Says(p, strong), w))
        {
            f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, y), Ink);
            y += 10;
        }

        // ── How soon, and how strong ──
        y = Quicker.Y - 26;
        sb.Fill(new Rectangle(r.X + 12, y - 4, r.Width - 24, 1), Hex(0xD6BE8C));
        void Pips(int x, int row, int have, int most, Color c)
        {
            for (int i = 0; i < most; i++)
            {
                var at = new Rectangle(x + i * 7, row + 2, 5, 5);
                sb.Fill(at, Hex(0x8A6A42));
                sb.Fill(new Rectangle(at.X + 1, at.Y + 1, 3, 3), i < have ? c : Hex(0xE4D2A4));
            }
        }
        string rest = $"Back in {Powers.Rests[quick]} s";
        f.Draw(sb, rest, new Vector2(r.X + 10, y), Ink);
        Pips(r.Right - 12 - 7 * Powers.MostQuick, y, quick, Powers.MostQuick, Hex(0x5AA0E0));
        f.Draw(sb, "Strength", new Vector2(r.X + 10, y + 11), Ink);
        Pips(r.Right - 12 - 7 * Powers.MostStrong, y + 11, strong, Powers.MostStrong, Hex(0xE07A3A));

        // ── What a spark can do for it ──
        if (!has) Button(sb, s, Quicker, "E", "Learn it", Powers.LearnPrice, time);
        else
        {
            Button(sb, s, Quicker, "E", Powers.QuickCost(quick) > 0 ? $"{Powers.Rests[quick + 1]} seconds" : "As quick as can be", Powers.QuickCost(quick), time);
            Button(sb, s, Stronger, "G", Powers.StrongCost(strong) > 0 ? Powers.Stronger(p, strong) : "As strong as can be", Powers.StrongCost(strong), time);
        }
        if (_noteT > 0 || !has)
        {
            string note = _noteT > 0 ? _note : s.Sparks > 0 ? "Then it's yours for good." : "You need a spark for it.";
            int x = cx - f.Measure(note) / 2 + (_noteT > 1.9f ? (int)(MathF.Sin(_noteT * 70) * 2) : 0);
            var at = has ? new Vector2(x, Quicker.Y - 38) : new Vector2(x, Stronger.Y + 5);
            f.Draw(sb, note, at, _noteT > 0 ? Red : Ui.Muted);
        }
    }

    static void Button(SpriteBatch sb, GameState s, Rectangle r, string key, string text, int cost, float time)
    {
        var f = Ui.Font;
        bool can = cost > 0 && s.Sparks >= cost;
        Color face = can ? Hex(0x5E9438) : Hex(0xB9A888), light = can ? Hex(0x92C45A) : Hex(0xCFC0A0), dark = can ? Hex(0x2E5A1E) : Hex(0x8E7E62);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), dark);
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), dark);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 3), face);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), light);
        var ink = can ? Color.White : Hex(0x6A5A44);
        int right = r.Right - 5;
        if (cost > 0)
        {
            Spark(sb, new Vector2(right - 3, r.Center.Y - 1), can ? Gold : Hex(0x8E7E62), can);
            string n = cost.ToString();
            right -= 9 + f.Measure(n);
            f.Draw(sb, n, new Vector2(right, r.Y + 5), ink);
            right -= 3;
        }
        f.Draw(sb, f.Measure(text) > right - r.X - 5 ? text[..Math.Max(1, text.Length * (right - r.X - 5) / f.Measure(text) - 1)] : text, new Vector2(r.X + 5, r.Y + 5), ink);
    }
}
