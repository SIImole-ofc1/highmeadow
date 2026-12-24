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
/// Aldous's list of what the village has always wanted: a row for each of the works with how much has been given
/// towards it, and under them what the chosen one is, what good it does, and how much to give.
/// </summary>
public sealed class WorksMenu
{
    public enum Result { Open, Close, Give }

    const int W = 340, H = 246, RowH = 26;
    const float OpenTime = 0.18f;
    static readonly int[] Sums = { 100, 1_000, 10_000, int.MaxValue };

    GameState _s = null!;
    int _sel, _sum = 1;
    float _t;
    /// <summary>The bars, filling up after what's been given.</summary>
    readonly float[] _bars = new float[VillageWorks.All.Count];
    readonly float[] _shine = new float[VillageWorks.All.Count];

    public VillageWork Chosen => VillageWorks.All[_sel];
    /// <summary>How much is to be given, once <see cref="Result.Give"/> comes back.</summary>
    public int Gold => Sums[_sum];

    static readonly PadPage Page = new(LB: Keys.Left, RB: Keys.Right);
    public PadPage Pad => Page;

    public void Open(GameState s)
    {
        _s = s;
        _t = 0;
        _sel = Math.Max(0, VillageWorks.All.ToList().FindIndex(w => !VillageWorks.Done(s, w.Id)));
        for (int i = 0; i < _bars.Length; i++) (_bars[i], _shine[i]) = (Part(i), 0);
    }

    /// <summary>For screenshots: open with this row chosen.</summary>
    public void Pin(int row) => (_sel, _t) = (Math.Clamp(row, 0, _bars.Length - 1), OpenTime);

    float Part(int i) => VillageWorks.Given(_s, VillageWorks.All[i].Id) / (float)VillageWorks.All[i].Cost;

    static string G(int n) => n.ToString("N0", CultureInfo.InvariantCulture) + "g";

    /// <summary>Whatever has more to tell than the four lines there's room for.</summary>
    internal static IEnumerable<string> TooLong() =>
        VillageWorks.All.Where(w => Gfx.Font.Wrap(w.What, W - 28).Count + Gfx.Font.Wrap(w.Does, W - 28).Count > 4).Select(w => $"village works, {w.Id}: {w.What} {w.Does}");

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

    Rectangle Row(int i) => new(Box.X + 8, Box.Y + 24 + i * RowH, W - 16, RowH - 2);
    Rectangle Chip(int i) => new(Box.X + 12 + i * 79, Box.Bottom - 40, 76, 15);
    string Said(int i) => Sums[i] == int.MaxValue ? "All of it" : G(Sums[i]);

    public Result Update(float dt, Input input, Action<string, float> sound)
    {
        _t = Math.Min(OpenTime, _t + dt);
        for (int i = 0; i < _bars.Length; i++)
        {
            float to = Part(i);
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
        if (input.MenuLeft) _sum = Math.Max(0, _sum - 1);
        if (input.MenuRight) _sum = Math.Min(Sums.Length - 1, _sum + 1);
        bool give = input.Pressed(Keys.E) || input.Confirm;
        for (int i = 0; i < n; i++)
            if (Row(i).Contains(input.Mouse) && input.LeftPressed) _sel = i;
        for (int i = 0; i < Sums.Length; i++)
            if (Chip(i).Contains(input.Mouse) && input.LeftPressed)
            {
                // One click chooses it, a click on the one that's chosen gives it.
                give = _sum == i;
                _sum = i;
            }
        if (sel != _sel || sum != _sum) sound("select", 0.5f);
        return give ? Result.Give : Result.Open;
    }

    public void Draw(SpriteBatch sb, float time)
    {
        var f = Gfx.Font;
        Ui.Dim(sb, 0.45f * Math.Clamp(_t / OpenTime, 0, 1));
        var box = Box;
        sb.Panel(box);
        Ui.Banner(sb, box.Center.X, box.Y - 3, "For the Village");
        for (int i = 0; i < VillageWorks.All.Count; i++)
        {
            var w = VillageWorks.All[i];
            var r = Row(i);
            bool done = VillageWorks.Done(_s, w.Id), sel = i == _sel;
            if (sel) sb.Fill(r, Ui.Highlight);
            var tint = done || sel ? Color.White : Color.White * 0.85f;
            // (The statue: as much of it as fits.)
            if (w.Icon == VillageWorks.StatueItem) sb.Draw(Sprites.Placed[w.Icon][0], new Vector2(r.X + 2, r.Y + 1), new Rectangle(0, 2, Sprites.StatueW, 22), tint);
            else sb.Draw(Sprites.Icon(w.Icon), new Vector2(r.X + 4, r.Y + 4), tint);
            f.Draw(sb, w.Name, new Vector2(r.X + 26, r.Y + 3), sel ? Gfx.TextDark : Gfx.TextMid);
            string how = done ? "It's there!" : $"{G(VillageWorks.Given(_s, w.Id))} of {G(w.Cost)}";
            f.Draw(sb, how, new Vector2(r.Right - 5 - f.Measure(how), r.Y + 3), done ? Hex(0x3F8236) : Ui.Muted);
            var bar = new Rectangle(r.X + 26, r.Y + 14, r.Width - 31, 6);
            sb.Fill(bar, Hex(0x6A4A2C));
            var hole = new Rectangle(bar.X + 1, bar.Y + 1, bar.Width - 2, bar.Height - 2);
            sb.Fill(hole, Hex(0xD9C39A));
            int wide = (int)MathF.Round(hole.Width * _bars[i]);
            var gold = done ? Hex(0x6FB04A) : Hex(0xE8AE3A);
            sb.Fill(new Rectangle(hole.X, hole.Y, wide, hole.Height), Color.Lerp(gold, Color.White, 0.6f * _shine[i]));
            sb.Fill(new Rectangle(hole.X, hole.Y, wide, 1), Color.White * 0.35f);
        }
        int y = box.Y + 24 + VillageWorks.All.Count * RowH + 3;
        Ui.Rule(sb, box.X + 8, y, W - 16);
        var it = Chosen;
        y += 5;
        foreach (var line in f.Wrap(it.What, W - 28))
        {
            f.Draw(sb, line, new Vector2(box.X + 14, y), Gfx.TextDark);
            y += 10;
        }
        foreach (var line in f.Wrap(it.Does, W - 28))
        {
            f.Draw(sb, line, new Vector2(box.X + 14, y), Hex(0x3F8236));
            y += 10;
        }
        bool all = VillageWorks.Done(_s, it.Id);
        for (int i = 0; i < Sums.Length && !all; i++)
        {
            var c = Chip(i);
            bool on = i == _sum, can = _s.IsCreative || _s.Gold >= (Sums[i] == int.MaxValue ? 1 : Math.Min(Sums[i], VillageWorks.Missing(_s, it.Id)));
            sb.Fill(c, on ? Hex(0xF2C14E) : Hex(0xE6D2A6));
            sb.Border(c, on ? Hex(0x7A4A1C) : Gfx.ParchmentDark);
            f.DrawCentered(sb, Said(i), new Vector2(c.Center.X, c.Y + 4), can ? Gfx.TextDark : Hex(0xB5452F));
        }
        f.Draw(sb, _s.IsCreative ? "" : $"You have {G(_s.Gold)}", new Vector2(box.X + 14, box.Bottom - 17), Ui.Muted);
        if (all) Ui.Hints(sb, box.Right - 12, box.Bottom - 20, ("Esc", "back"));
        else Ui.Hints(sb, box.Right - 12, box.Bottom - 20, ("A/D", "how much"), ("E", "give"), ("Esc", "back"));
    }
}
