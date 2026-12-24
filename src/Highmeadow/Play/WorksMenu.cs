using System.Globalization;
using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Aldous's list of what the village has always wanted. On the left a row for each of the works with how far it is; on
/// the right the chosen one: a picture of what it will look like, what it is and what good it does, what it still needs,
/// and how much to give. (The picture shows the village as it is now with that one thing more.)
/// </summary>
public sealed class WorksMenu
{
    public enum Result { Open, Close, Give }

    const int W = 458, H = 256, RowH = 27, ListW = 160, PicH = 126;
    const float OpenTime = 0.18f;
    /// <summary>What can be handed over in one go. 0: whatever is needed that's in the backpack.</summary>
    static readonly int[] Sums = { 0, 100, 1_000, 10_000, int.MaxValue };

    GameState _s = null!;
    int _sel, _sum = 2, _season;
    float _t;
    /// <summary>The bars, filling up after what's been given.</summary>
    readonly float[] _bars = new float[VillageWorks.All.Count];
    readonly float[] _shine = new float[VillageWorks.All.Count];

    public VillageWork Chosen => VillageWorks.All[_sel];
    /// <summary>How much is to be given, once <see cref="Result.Give"/> comes back: 0 for things, not gold.</summary>
    public int Gold => Sums[_sum];

    static readonly PadPage Page = new(LB: Keys.Left, RB: Keys.Right);
    public PadPage Pad => Page;

    public void Open(GameState s)
    {
        _s = s;
        _t = 0;
        _season = (int)s.Clock.Season;
        _sel = Math.Max(0, VillageWorks.All.ToList().FindIndex(w => !VillageWorks.Closed(s, w.Id)));
        for (int i = 0; i < _bars.Length; i++) (_bars[i], _shine[i]) = (VillageWorks.Part(_s, VillageWorks.All[i].Id), 0);
        Settle();
    }

    /// <summary>For screenshots and the bot: open with this row chosen.</summary>
    public void Pin(int row, bool gold = true)
    {
        (_sel, _t) = (Math.Clamp(row, 0, _bars.Length - 1), OpenTime);
        Settle();
        if (gold) _sum = 2;
    }

    bool HasNeeds => VillageWorks.NeedsOf(_s, Chosen.Id).Length > 0;

    /// <summary>Another row: things first where things are wanted and there are some to give, otherwise a thousand.</summary>
    void Settle() => _sum = VillageWorks.NeedsOf(_s, Chosen.Id).Any(n => VillageWorks.Lacks(_s, Chosen.Id, n.Item) > 0 && (_s.IsCreative || _s.Inventory.Count(n.Item) > 0)) ? 0 : 2;

    static string G(int n) => n.ToString("N0", CultureInfo.InvariantCulture) + "g";

    /// <summary>What the chosen one is; for the houses, whose turn it is.</summary>
    static string What(GameState? s, VillageWork w)
    {
        if (w.Id != VillageWorks.Houses || s == null) return w.What;
        if (HouseGrowth.AtWork(s) is { } at) return $"The builders are at {HouseGrowth.Whose(s, at)}. They'll be done {HouseGrowth.When(s, at)}.";
        return HouseGrowth.Next(s) is { } b ? $"Next is {HouseGrowth.Whose(s, b)}: {HouseGrowth.What(b)}. The builders take two days." : "Every house is as big and as pretty as it gets.";
    }

    /// <summary>Whatever has more to tell than the four lines there's room for.</summary>
    internal static IEnumerable<string> TooLong() =>
        VillageWorks.All.Where(w => Gfx.Font.Wrap(w.What, TextW).Count + Gfx.Font.Wrap(w.Does, TextW).Count > 4).Select(w => $"village works, {w.Id}: {w.What} {w.Does}")
            .Concat(VillageWorks.All.Where(w => Gfx.Font.Measure(w.Name) > ListW - 32).Select(w => $"village works, the name of {w.Id}: {w.Name}"));

    const int TextW = W - ListW - 34;

    Rectangle Box
    {
        get
        {
            var b = Ui.Center(W, H);
            float e = 1 - MathF.Pow(1 - Math.Clamp(_t / OpenTime, 0, 1), 3);
            b.Y += (int)MathF.Round((1 - e) * 14);
            return b;
        }
    }

    Rectangle Row(int i) => new(Box.X + 8, Box.Y + 22 + i * RowH, ListW, RowH - 2);
    int RightX => Box.X + ListW + 16;
    Rectangle Picture => new(RightX, Box.Y + 22, W - ListW - 26, PicH);
    int First => HasNeeds ? 0 : 1;
    Rectangle Chip(int i)
    {
        int n = Sums.Length - First, wide = (W - ListW - 26 + 4) / n;
        return new(RightX + (i - First) * wide, Box.Bottom - 35, wide - 4, 15);
    }
    string Said(int i) => Sums[i] switch { 0 => "Materials", int.MaxValue => "All of it", var g => G(g) };

    public Result Update(float dt, Input input, Action<string, float> sound)
    {
        _t = Math.Min(OpenTime, _t + dt);
        for (int i = 0; i < _bars.Length; i++)
        {
            float to = VillageWorks.Part(_s, VillageWorks.All[i].Id);
            if (_bars[i] < to) _shine[i] = 1;
            _bars[i] = _bars[i] < to ? Math.Min(to, _bars[i] + dt * Math.Max(0.12f, (to - _bars[i]) * 4)) : to;
            _shine[i] = Math.Max(0, _shine[i] - dt * 1.5f);
        }
        if (input.Cancel || input.RightPressed)
        {
            sound("menu", 0.5f);
            return Result.Close;
        }
        int sel = _sel, sum = _sum, n = VillageWorks.All.Count;
        if (input.MenuUp) _sel = (_sel + n - 1) % n;
        if (input.MenuDown) _sel = (_sel + 1) % n;
        if (input.MenuLeft) _sum = Math.Max(First, _sum - 1);
        if (input.MenuRight) _sum = Math.Min(Sums.Length - 1, _sum + 1);
        bool give = input.Pressed(Keys.E) || input.Confirm;
        for (int i = 0; i < n; i++)
            if (Row(i).Contains(input.Mouse) && input.LeftPressed) _sel = i;
        if (sel != _sel) Settle();
        else
            for (int i = First; i < Sums.Length; i++)
                if (Chip(i).Contains(input.Mouse) && input.LeftPressed && !VillageWorks.Closed(_s, Chosen.Id))
                {
                    // One click chooses it, a click on the one that's chosen gives it.
                    give = _sum == i;
                    _sum = i;
                }
        if (sel != _sel || sum != _sum) sound("select", 0.5f);
        return give ? Result.Give : Result.Open;
    }

    /// <summary>After something was given: if there's nothing more to bring, gold is next.</summary>
    public void Gave()
    {
        if (Sums[_sum] == 0) Settle();
    }

    /// <summary>For pictures: every style of villager's house at this size, side by side (4: their lit windows, too).</summary>
    public (int Size, int Season)? DevSheet;

    void DrawSheet(SpriteBatch sb, int size, int season)
    {
        var all = new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
        sb.Fill(all, size >= 4 ? Hex(0x2A2F58) : Hex(0x9CCB74));
        for (int st = 0; st < HouseStyles.Count; st++)
        {
            int x = 8 + st % 9 * 70, y = 150 + st / 9 * 170, grown = size % 4;
            sb.Draw(Sprites.CottageOf(st, grown, season), new Vector2(x, y - Sprites.CottageOf(st, grown, season).Height), size >= 4 ? new Color(110, 116, 170) : Color.White);
            if (size >= 4) sb.Draw(Sprites.CottageGlowOf(st, grown), new Vector2(x, y - Sprites.CottageGlowOf(st, grown).Height), Color.White);
        }
    }

    public void Draw(SpriteBatch sb, float time)
    {
        if (DevSheet is { } dev) { DrawSheet(sb, dev.Size, dev.Season); return; }
        var f = Gfx.Font;
        Ui.Dim(sb, 0.45f * Math.Clamp(_t / OpenTime, 0, 1));
        var box = Box;
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 3, "For the Village");
        for (int i = 0; i < VillageWorks.All.Count; i++) DrawRow(sb, i);
        sb.Fill(new Rectangle(RightX - 5, box.Y + 22, 1, H - 34), Gfx.ParchmentDark);

        var it = Chosen;
        DrawPicture(sb, Picture, it, time);
        bool closed = VillageWorks.Closed(_s, it.Id);
        int y = Picture.Bottom + 6;
        foreach (var line in f.Wrap(What(_s, it), TextW))
        {
            f.Draw(sb, line, new Vector2(RightX + 2, y), Gfx.TextDark);
            y += 10;
        }
        foreach (var line in f.Wrap(it.Does, TextW))
        {
            f.Draw(sb, line, new Vector2(RightX + 2, y), Hex(0x3F8236));
            y += 10;
        }
        if (!closed)
        {
            DrawNeeds(sb, it, box.Bottom - 57);
            for (int i = First; i < Sums.Length; i++)
            {
                var c = Chip(i);
                bool on = i == _sum, can = _s.IsCreative || (Sums[i] == 0
                    ? VillageWorks.NeedsOf(_s, it.Id).Any(n => VillageWorks.Lacks(_s, it.Id, n.Item) > 0 && _s.Inventory.Count(n.Item) > 0)
                    : _s.Gold >= (Sums[i] == int.MaxValue ? 1 : Math.Min(Sums[i], VillageWorks.Missing(_s, it.Id))));
                sb.Fill(c, on ? Hex(0xF2C14E) : Hex(0xE6D2A6));
                sb.Border(c, on ? Hex(0x7A4A1C) : Gfx.ParchmentDark);
                f.DrawCentered(sb, Said(i), new Vector2(c.Center.X, c.Y + 4), can ? Gfx.TextDark : Hex(0xB5452F));
            }
        }
        if (!_s.IsCreative) f.Draw(sb, $"You have {G(_s.Gold)}", new Vector2(RightX + 2, box.Bottom - 15), Ui.Muted);
        if (closed) Ui.Hints(sb, box.Right - 12, box.Bottom - 18, ("Esc", "back"));
        else Ui.Hints(sb, box.Right - 12, box.Bottom - 18, ("A/D", "what"), ("E", "give"), ("Esc", "back"));
    }

    void DrawRow(SpriteBatch sb, int i)
    {
        var f = Gfx.Font;
        var w = VillageWorks.All[i];
        var r = Row(i);
        bool done = VillageWorks.Done(_s, w.Id), sel = i == _sel;
        if (sel) { sb.Fill(r, Ui.Highlight); sb.Border(r, Hex(0xD9A63E)); }
        var tint = done || sel ? Color.White : Color.White * 0.85f;
        // (The statue: as much of it as fits.)
        if (w.Icon == VillageWorks.StatueItem) sb.Draw(Sprites.Placed[w.Icon][0], new Vector2(r.X + 2, r.Y + 1), new Rectangle(0, 2, Sprites.StatueW, 21), tint);
        else if (w.Id == VillageWorks.Houses) sb.Draw(Sprites.SmallHouse, new Vector2(r.X + 4, r.Y + 3), tint);
        else if (w.Id is VillageWorks.Road or VillageWorks.Paths) sb.Draw((w.Id == VillageWorks.Road ? Sprites.RoadTiles : Sprites.RoadSlabs)[0][0], new Vector2(r.X + 4, r.Y + 3), tint);
        else sb.Draw(Sprites.Icon(w.Icon), new Vector2(r.X + 4, r.Y + 3), tint);
        f.Draw(sb, w.Name, new Vector2(r.X + 25, r.Y + 3), sel ? Gfx.TextDark : Gfx.TextMid);
        var bar = new Rectangle(r.X + 25, r.Y + 14, r.Width - 30, 6);
        sb.Fill(bar, Hex(0x6A4A2C));
        var hole = new Rectangle(bar.X + 1, bar.Y + 1, bar.Width - 2, bar.Height - 2);
        sb.Fill(hole, Hex(0xD9C39A));
        int wide = (int)MathF.Round(hole.Width * _bars[i]);
        var gold = done ? Hex(0x6FB04A) : Hex(0xE8AE3A);
        sb.Fill(new Rectangle(hole.X, hole.Y, wide, hole.Height), Color.Lerp(gold, Color.White, 0.6f * _shine[i]));
        sb.Fill(new Rectangle(hole.X, hole.Y, wide, 1), Color.White * 0.35f);
    }

    /// <summary>What it still needs: the gold and each of the things, with how much of it is there.</summary>
    void DrawNeeds(SpriteBatch sb, VillageWork w, int y)
    {
        var f = Gfx.Font;
        int x = RightX + 2;
        void One(Sprite icon, int have, int of, string unit)
        {
            string t = $"{have.ToString("N0", CultureInfo.InvariantCulture)}/{of.ToString("N0", CultureInfo.InvariantCulture)}{unit}";
            sb.Draw(icon, new Vector2(x, y + 8 - icon.Height / 2), Color.White);
            f.Draw(sb, t, new Vector2(x + icon.Width + 2, y + 5), have >= of ? Hex(0x3F8236) : Gfx.TextDark);
            x += icon.Width + 8 + f.Measure(t);
        }
        One(Sprites.Coin, VillageWorks.Given(_s, w.Id), VillageWorks.CostOf(_s, w.Id), "g");
        foreach (var (item, count) in VillageWorks.NeedsOf(_s, w.Id)) One(Sprites.Icon(item), VillageWorks.Brought(_s, w.Id, item), count, "");
    }

    // ───────────────────────── The picture ─────────────────────────

    /// <summary>A corner of the village as it would be: a house, the path from its door, the road, and whatever the chosen work puts there.</summary>
    void DrawPicture(SpriteBatch sb, Rectangle p, VillageWork w, float time)
    {
        string id = w.Id;
        bool night = id == VillageWorks.Fireworks, winter = _season == 3;
        bool Has(string other) => id == other || VillageWorks.Done(_s, other);
        sb.Fill(new Rectangle(p.X - 1, p.Y - 1, p.Width + 2, p.Height + 2), Hex(0x4A2C18));
        // The sky, a far ridge and the grass.
        var (hi, lo) = night ? (Hex(0x141A44), Hex(0x3C3A78)) : winter ? (Hex(0xA8CBE4), Hex(0xE8F0F6)) : (Hex(0x84C8EE), Hex(0xF4EFD6));
        int ground = p.Bottom - 40;
        for (int y = p.Y; y < ground; y += 3) sb.Fill(new Rectangle(p.X, y, p.Width, 3), Color.Lerp(hi, lo, (y - p.Y) / (float)(ground - p.Y)));
        var hill = night ? Hex(0x222A58) : winter ? Hex(0xC4D4E4) : _season == 2 ? Hex(0xC09A5C) : Hex(0x8CC49A);
        for (int x = 0; x < p.Width; x += 2)
        {
            int h = 12 + (int)(MathF.Sin(x * 0.031f + 1) * 7 + MathF.Sin(x * 0.083f) * 3);
            sb.Fill(new Rectangle(p.X + x, ground - h, 2, h + 1), hill);
        }
        var dim = night ? new Color(120, 124, 178) : Color.White;
        Clip(sb, Sprites.Grass[_season][0], p, p.X, ground, p.Width, 40, dim);
        // The road, along the front, and the path up to the door.
        int road = p.Bottom - 22, doorX = p.X + 96;
        bool tiles = Has(VillageWorks.Road), slabs = Has(VillageWorks.Paths);
        var path = slabs ? Sprites.RoadSlabs[_season] : Sprites.PathTile[_season];
        foreach (int door in id == VillageWorks.Houses ? new[] { p.X + 24 + 32, p.Right - 96 + 32 } : new[] { doorX, p.Right - 70 + 32 }) Clip(sb, path[0], p, door, road - 14, 16, 14, dim, 2);
        for (int x = 0; x < p.Width; x += 16)
            for (int r = 0; r < 2; r++)
            {
                var tex = tiles ? Sprites.RoadTiles[_season][(x / 16 + r) % 3] : Sprites.RoadCobble[_season][(x / 16 + r) % 2];
                Clip(sb, tex, p, p.X + x, road + r * 16, 16, 16, dim);
            }
        if (tiles) for (int x = 0; x < p.Width; x += 16) Clip(sb, Sprites.RoadKerb[_season][0], p, p.X + x, road, 16, 4, dim);

        // The house: whose turn it is, or Aldous's. For the houses, as it is and as it will be.
        var ours = HouseGrowth.Ours(_s);
        var home = id == VillageWorks.Houses ? HouseGrowth.AtWork(_s) ?? HouseGrowth.Next(_s) ?? ours.FirstOrDefault() : ours.FirstOrDefault();
        int feet = road - (id == VillageWorks.Houses ? 5 : 12);
        void House(int left, int style, int grown)
        {
            var tex = Sprites.CottageOf(style, grown, _season);
            Clipped(sb, tex, p, left, feet - tex.Height, dim);
            if (night) Clipped(sb, Sprites.CottageGlowOf(style, grown), p, left, feet - Sprites.CottageGlowOf(style, grown).Height, Color.White);
        }
        int look = home?.Style ?? 0, big = home?.Grown ?? 0;
        if (id == VillageWorks.Houses)
        {
            House(p.X + 24, look, big);
            House(p.Right - 96, look, Math.Min(HouseGrowth.Most, big + 1));
            if (home != null && big < HouseGrowth.Most)
            {
                var at = new Point(p.Center.X, feet - 22);
                sb.Fill(new Rectangle(at.X - 10, at.Y - 2, 13, 5), Hex(0xFFF3D6)); sb.Fill(new Rectangle(at.X - 9, at.Y - 1, 12, 3), Hex(0xD9502F));
                for (int i = 0; i < 6; i++) { sb.Fill(new Rectangle(at.X + 3 + i, at.Y - 6 + i, 1, 13 - i * 2), Hex(0xFFF3D6)); if (i < 5) sb.Fill(new Rectangle(at.X + 3 + i, at.Y - 5 + i, 1, 11 - i * 2), Hex(0xD9502F)); }
            }
            return;
        }
        House(doorX - 32, look, big);
        var side = ours.Skip(1).FirstOrDefault() ?? home;
        House(p.Right - 70, side?.Style ?? 1, side?.Grown ?? 0);
        void Stand(Sprite tex, int cx, int foot)
        {
            sb.Draw(Gfx.Glow, new Rectangle(cx - tex.Width / 2, foot - 3, tex.Width, 5), Color.Black * 0.25f);
            Clipped(sb, tex, p, cx - tex.Width / 2, foot - tex.Height, dim);
        }
        if (Has(VillageWorks.Garden))
            foreach (int x in new[] { 20, 44, 148, 172 }) Stand(Sprites.Placed["planter"][_season % Sprites.Placed["planter"].Length], p.X + x, road - 2);
        if (Has(VillageWorks.Lamps))
            foreach (int x in new[] { 8, 130 })
            {
                Stand(Sprites.Lantern[_season], p.X + x + 6, road + 1);
                if (night) sb.Draw(Gfx.Glow, new Rectangle(p.X + x - 12, road - 40, 36, 36), Hex(0xFFC860) * 0.5f);
            }
        if (Has(VillageWorks.Market))
        {
            Stand(Sprites.Placed["lamp_post"][0], p.X + 24, road + 12); Stand(Sprites.Placed["lamp_post"][0], p.X + 24 + 80, road + 12);
            Clipped(sb, Sprites.MarketFlags, p, p.X + 24, road + 12 - 29, dim);
        }
        if (Has(VillageWorks.Statue)) Stand(Sprites.Placed[VillageWorks.StatueItem][0], p.X + 140 + 12, road + 10);
        if (night)
            for (int k = 0; k < 4; k++)
            {
                float life = (time * 0.45f + k * 0.27f) % 1;
                int turn = (int)(time * 0.45f + k * 0.27f);
                var mid = new Vector2(p.X + 20 + Noise.Hash(k, turn, 61) * (p.Width - 40), p.Y + 10 + Noise.Hash(k, turn, 62) * 16);
                var col = (k % 4) switch { 0 => Hex(0xFFD66A), 1 => Hex(0xFF7A9A), 2 => Hex(0x7AD8FF), _ => Hex(0xB8F07A) };
                for (int i = 0; i < 18; i++)
                {
                    float a = i * MathF.Tau / 18, far = MathF.Sqrt(life) * (13 + i % 3 * 3);
                    var at = mid + new Vector2(MathF.Cos(a) * far, MathF.Sin(a) * far + life * life * 5);
                    if (p.Contains((int)at.X, (int)at.Y)) sb.Fill(MathF.Round(at.X), MathF.Round(at.Y), 1, 1, col * (1 - life));
                }
            }
    }

    /// <summary>A tile laid over a stretch, no further than the picture goes.</summary>
    static void Clip(SpriteBatch sb, Sprite tex, Rectangle p, int x0, int y0, int w, int h, Color tint, int from = 0)
    {
        for (int y = y0; y < y0 + h; y += tex.Height)
            for (int x = x0; x < x0 + w; x += tex.Width)
            {
                int wide = Math.Min(Math.Min(tex.Width, x0 + w - x), p.Right - x), high = Math.Min(Math.Min(tex.Height, y0 + h - y), p.Bottom - y);
                if (wide > 0 && high > 0) sb.Draw(tex, new Vector2(x, y), new Rectangle(0, from % tex.Height, wide, Math.Min(high, tex.Height - from % tex.Height)), tint);
            }
    }

    /// <summary>A picture, without whatever of it reaches out over the edges.</summary>
    static void Clipped(SpriteBatch sb, Sprite tex, Rectangle p, int x, int y, Color tint)
    {
        var all = tex.Reach;
        int l = Math.Max(all.X, p.X - x), t = Math.Max(all.Y, p.Y - y), r = Math.Min(all.Right, p.Right - x), b = Math.Min(all.Bottom, p.Bottom - y);
        if (r > l && b > t) sb.Draw(tex, new Vector2(x + l, y + t), new Rectangle(l, t, r - l, b - t), tint);
    }
}
