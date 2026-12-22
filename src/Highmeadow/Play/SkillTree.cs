using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The level-up tree: ten branches on tabs along the top, each a page of four paths with five perks
/// down each, every perk needing the one above it. The chosen perk is described on the right. Every
/// level gives a skill point to spend here (two every fifth level).
/// </summary>
public sealed class SkillTree
{
    const int W = 400, H = 252, NodeSize = 22, TierH = 32, TabH = 22;
    const int TabsTop = 31, GridTop = 81, GridW = 216, InfoX = 234;
    static readonly Color Gold = Hex(0xE8B83E), GoldDark = Hex(0xB5822A), Green = Hex(0x5AAE4A), DarkGreen = Hex(0x3E7A2A);

    int _branch, _path, _tier;
    float _t, _flash, _turn;
    int _flashBranch = -1, _flashPath, _flashTier;
    string? _note;
    float _noteTime;

    static Rectangle Box => Ui.Center(W, H);
    static int Branches => Skills.Branches.Length;
    static int TabW => (W - 20) / Branches;
    static int ColW => GridW / Skills.Paths;

    static Rectangle TabRect(int b) => new(Box.X + 11 + b * TabW, Box.Y + TabsTop, TabW - 2, TabH);

    static Rectangle NodeRect(int path, int tier)
    {
        var b = Box;
        int cx = b.X + 10 + path * ColW + ColW / 2;
        return new Rectangle(cx - NodeSize / 2, b.Y + GridTop + tier * TierH, NodeSize, NodeSize);
    }

    Perk? Selected => Skills.At(_branch, _path, _tier);

    /// <summary>Opens on the first perk that can be learned now, or where it was left.</summary>
    public void Open(GameState s)
    {
        _t = 0;
        _flash = 0;
        _note = null;
        if (Skills.All.FirstOrDefault(s.CanLearn) is { } first) (_branch, _path, _tier) = (first.Branch, first.Path, first.Tier);
    }

    /// <summary>Turns to a page and picks a perk on it (for the dev views).</summary>
    public void Show(int branch, int path, int tier) => (_branch, _path, _tier) = (branch, path, tier);

    /// <summary>Moves about and learns perks. Returns false when the tree is closed.</summary>
    public bool Update(float dt, Input input, GameState s, Action<string> sound)
    {
        _t += dt;
        _flash = Math.Max(0, _flash - dt * 1.6f);
        _noteTime = Math.Max(0, _noteTime - dt);
        _turn = Math.Max(0, _turn - dt * 6);
        if (_t > 0.1f && (input.Cancel || input.RightPressed || input.Pressed(Keys.K) || input.BackpackPressed)) return false;

        // Turning the page: Q and R, the shoulder buttons, the number keys or the mouse wheel.
        int page = 0;
        if (input.PrevSlot) page = -1;
        if (input.Pressed(Keys.R) || input.NextSlot) page = 1;
        if (input.Wheel != 0 && input.MouseInView) page = -input.Wheel;
        if (page != 0) Turn(_branch + page, sound);
        if (input.SlotKey() is var key and >= 0 && key < Branches && key != _branch) Turn(key, sound);

        int dc = 0, dr = 0;
        if (input.MenuLeft) dc = -1;
        if (input.MenuRight) dc = 1;
        if (input.MenuUp) dr = -1;
        if (input.MenuDown) dr = 1;
        if (dc != 0)
        {
            // Off either edge of the page goes on to the next branch.
            int p = _path + dc;
            if (p < 0) { Turn(_branch - 1, sound); _path = Skills.Paths - 1; }
            else if (p >= Skills.Paths) { Turn(_branch + 1, sound); _path = 0; }
            else { _path = p; sound("menu"); }
        }
        if (dr != 0)
        {
            int t = Math.Clamp(_tier + dr, 0, Skills.Tiers - 1);
            if (t != _tier)
            {
                _tier = t;
                sound("menu");
            }
        }

        bool learn = _t > 0.15f && (input.Confirm || input.InteractPressed);
        if ((input.MouseIdle == 0 && input.MouseInView) || input.LeftPressed)
        {
            for (int b = 0; b < Branches; b++)
                if (TabRect(b).Contains(input.Mouse) && input.LeftPressed && b != _branch) Turn(b, sound);
            for (int p = 0; p < Skills.Paths; p++)
                for (int t = 0; t < Skills.Tiers; t++)
                {
                    var r = NodeRect(p, t);
                    r.Inflate(5, 3);
                    if (!r.Contains(input.Mouse)) continue;
                    if ((p, t) != (_path, _tier) && !input.LeftPressed) sound("menu");
                    (_path, _tier) = (p, t);
                    if (input.LeftPressed) learn = true;
                }
            if (input.LeftPressed && !Box.Contains(input.Mouse)) return false;
        }

        if (learn && Selected is { } perk)
        {
            if (s.Learn(perk.Id))
            {
                sound("achieve");
                _flash = 1;
                (_flashBranch, _flashPath, _flashTier) = (_branch, _path, _tier);
                _note = $"Learned {perk.Name}!";
                _noteTime = 2.5f;
            }
            else if (!s.Has(perk.Id))
            {
                sound("fail");
                _note = WhyNot(s, perk);
                _noteTime = 2.5f;
            }
        }
        return true;
    }

    void Turn(int branch, Action<string> sound)
    {
        _branch = ((branch % Branches) + Branches) % Branches;
        _turn = 1;
        sound("page");
    }

    static string WhyNot(GameState s, Perk p)
    {
        if (Skills.Before(p) is { } before && !s.Has(before.Id)) return $"Learn {before.Name} first.";
        if (s.SkillPoints <= 0) return "No skill points yet: level up to earn one.";
        return "";
    }

    readonly NoticeBoard _board = new("Level-up tree");
    public static void GetReady() => NoticeBoard.GetReady("Level-up tree", Box);

    public void Draw(SpriteBatch sb, GameState s, float time) => _board.Hang(sb, Box, () => DrawPage(sb, s, time));

    void DrawPage(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        var box = Box;
        // The level and what there is to spend, to the left and right of the board's name.
        f.Draw(sb, $"Level {s.Level}", new Vector2(box.X + 12, box.Y + 15), Gfx.TextDark);
        string pts = s.SkillPoints switch { 0 => "No points to spend", 1 => "1 point to spend", var n => $"{n} points to spend" };
        f.Draw(sb, pts, new Vector2(box.Right - 12 - f.Measure(pts), box.Y + 15), s.SkillPoints > 0 ? DarkGreen : Gfx.TextMid);

        // How far to the next level.
        int need = Skills.XpToNext(s.Level);
        var bar = new Rectangle(box.X + 11, box.Y + 25, box.Width - 22, 3);
        sb.Fill(bar, Hex(0xD8C49A));
        sb.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(s.Xp / (float)need, 0, 1)), bar.Height), Hex(0x6CC83A));

        for (int b = 0; b < Branches; b++) DrawTab(sb, s, b, time);

        // The page: the branch's name, how much of it is learned, and its four paths.
        int learned = Skills.All.Count(p => p.Branch == _branch && s.Has(p.Id));
        int left = box.X + 12, gridRight = box.X + 10 + GridW;
        f.Draw(sb, Skills.Branches[_branch], new Vector2(left, box.Y + 59), Gfx.TextDark);
        string count = $"{learned} of {Skills.Paths * Skills.Tiers} learned";
        f.Draw(sb, count, new Vector2(gridRight - 2 - f.Measure(count), box.Y + 59), Ui.Muted);
        int slide = (int)(_turn * _turn * 10);
        for (int p = 0; p < Skills.Paths; p++)
        {
            int cx = box.X + 10 + p * ColW + ColW / 2 + slide;
            f.DrawCentered(sb, Skills.PathNames[_branch][p], new Vector2(cx, box.Y + 70), Ui.Muted);
            // The lines joining each perk to the one below it.
            for (int t = 0; t < Skills.Tiers - 1; t++)
            {
                var a = NodeRect(p, t);
                bool lit = Skills.At(_branch, p, t) is { } up && s.Has(up.Id);
                sb.Fill(new Rectangle(cx - 1, a.Bottom, 3, TierH - NodeSize), lit ? Gold : Gfx.ParchmentDark);
            }
            for (int t = 0; t < Skills.Tiers; t++)
                if (Skills.At(_branch, p, t) is { } perk)
                {
                    var r = NodeRect(p, t);
                    r.X += slide;
                    DrawNode(sb, s, perk, r, (p, t) == (_path, _tier), time);
                }
        }

        if (_flash > 0 && _flashBranch == _branch)
        {
            // A ring of sparkles bursting from a perk just learned.
            var r = NodeRect(_flashPath, _flashTier);
            float k = 1 - _flash;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * MathF.Tau;
                var p = r.Center.ToVector2() + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (12 + k * 18);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 2, 2), Color.Lerp(Color.White, Gold, k) * _flash);
            }
            sb.Draw(Gfx.Glow, new Rectangle(r.X - 10, r.Y - 10, r.Width + 20, r.Height + 20), Hex(0xFFE27A) * (0.6f * _flash));
        }

        DrawInfo(sb, s, new Rectangle(box.X + InfoX, box.Y + 56, box.Right - 11 - (box.X + InfoX), 172));

        if (_noteTime > 0 && _note is { Length: > 0 })
        {
            float a = Math.Min(1, _noteTime * 3);
            f.Draw(sb, _note, new Vector2(box.X + 12, box.Bottom - 14), Hex(0xB5452F) * a);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Q R", "branch"), ("E", "learn"), ("Esc", "back"));
    }

    /// <summary>A branch's tab: its picture, a bar for how much is learned, and a green dot when a perk is ready.</summary>
    void DrawTab(SpriteBatch sb, GameState s, int b, float time)
    {
        var r = TabRect(b);
        bool on = b == _branch;
        if (on)
        {
            sb.Fill(new Rectangle(r.X, r.Y - 2, r.Width, r.Height + 2), Hex(0xFFF4D8));
            sb.Border(new Rectangle(r.X, r.Y - 2, r.Width, r.Height + 2), GoldDark);
        }
        else
        {
            sb.Fill(r, Gfx.ParchmentDark);
            sb.Border(r, Hex(0xC9B083));
        }
        AchievementsPanel.DrawIcon(sb, Skills.BranchIcons[b], new Vector2(r.Center.X, r.Y + 10), on ? Color.White : Color.White * 0.7f);
        int done = Skills.All.Count(p => p.Branch == b && s.Has(p.Id));
        var track = new Rectangle(r.X + 3, r.Bottom - 4, r.Width - 6, 2);
        sb.Fill(track, Hex(0xC9B083));
        sb.Fill(new Rectangle(track.X, track.Y, track.Width * done / (Skills.Paths * Skills.Tiers), 2), Gold);
        if (s.SkillPoints > 0 && Skills.All.Any(p => p.Branch == b && s.CanLearn(p)))
        {
            float pulse = 0.6f + 0.4f * MathF.Sin(time * 5 + b);
            sb.Fill(new Rectangle(r.Right - 6, r.Y + 2, 4, 4), Green * pulse);
        }
    }

    /// <summary>The chosen perk, described in the panel on the right.</summary>
    void DrawInfo(SpriteBatch sb, GameState s, Rectangle r)
    {
        var f = Ui.Font;
        sb.Fill(r, Hex(0xEAD7AE));
        sb.Border(r, Hex(0xC9B083));
        if (Selected is not { } sel) return;
        int x = r.X + 6, y = r.Y + 6, w = r.Width - 12;
        var badge = new Rectangle(x, y, NodeSize, NodeSize);
        AchievementsPanel.DrawBadge(sb, badge, sel.Icon, s.Has(sel.Id), 0);
        int tx = badge.Right + 6;
        foreach (var line in f.Wrap(sel.Name, r.Right - 6 - tx).Take(2))
        {
            f.Draw(sb, line, new Vector2(tx, y + 2), Gfx.TextDark);
            y += 9;
        }
        y = Math.Max(y + 2, badge.Bottom + 4);
        string where = $"{Skills.PathNames[sel.Branch][sel.Path]}, step {sel.Tier + 1} of {Skills.Tiers}";
        f.Draw(sb, where, new Vector2(x, y), Ui.Muted);
        y += 10;

        bool has = s.Has(sel.Id), can = s.CanLearn(sel);
        string state = has ? "Learned" : can ? "Ready to learn" : Skills.Before(sel) is { } b && !s.Has(b.Id) ? $"Needs {b.Name}" : "Needs a skill point";
        var col = has ? GoldDark : can ? DarkGreen : Hex(0xB5452F);
        foreach (var line in f.Wrap(state, w))
        {
            f.Draw(sb, line, new Vector2(x, y), col);
            y += 9;
        }
        y += 3;
        Ui.Rule(sb, x, y, w);
        y += 5;
        foreach (var line in f.Wrap(sel.Description, w))
        {
            if (y > r.Bottom - 20) break;
            f.Draw(sb, line, new Vector2(x, y), Gfx.TextMid);
            y += 9;
        }
        if (sel.Capstone)
            f.Draw(sb, "The last and biggest step on its path.", new Vector2(x, r.Bottom - 13), GoldDark);
        else if (sel.Boost != Boost.None && s.PerkBonus(sel.Boost) > 0)
        {
            // What all the perks of this kind add up to so far.
            string sum = Total(sel.Boost, s.PerkBonus(sel.Boost));
            f.Draw(sb, sum, new Vector2(x, r.Bottom - 13), DarkGreen);
        }
    }

    static string Total(Boost b, float a) => b switch
    {
        Boost.WaterCan or Boost.MaxHealth or Boost.MaxEnergy or Boost.MaxMana or Boost.SpellPower or Boost.MendPower
            or Boost.MeleeDamage or Boost.Lifesteal or Boost.Friendship or Boost.HealthRegen => $"So far: +{a:0} in all",
        _ => $"So far: {MathF.Round(a * 100):0}% in all",
    };

    static void DrawNode(SpriteBatch sb, GameState s, Perk p, Rectangle r, bool selected, float time)
    {
        bool has = s.Has(p.Id), can = s.CanLearn(p);
        if (can)
        {
            // Ready to learn: a soft pulsing green ring.
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 5 + p.Path);
            sb.Draw(Gfx.Glow, new Rectangle(r.X - 7, r.Y - 7, r.Width + 14, r.Height + 14), Hex(0x9BF04A) * (0.35f + 0.3f * pulse));
        }
        if (p.Capstone)
        {
            // The last step on a path gets a gold frame of its own.
            var c = has ? Gold : Hex(0xC9A86A);
            sb.Fill(new Rectangle(r.X + 4, r.Y - 3, r.Width - 8, 2), c);
            sb.Fill(new Rectangle(r.X + 4, r.Bottom + 1, r.Width - 8, 2), c);
            sb.Fill(new Rectangle(r.X - 3, r.Y + 4, 2, r.Height - 8), c);
            sb.Fill(new Rectangle(r.Right + 1, r.Y + 4, 2, r.Height - 8), c);
        }
        AchievementsPanel.DrawBadge(sb, r, p.Icon, has, time);
        if (can) sb.Border(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Green);
        if (selected)
        {
            sb.Border(new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Hex(0xD9502F), 1);
            sb.Border(new Rectangle(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), Hex(0xF2C14E), 1);
        }
        if (!has && !can)
        {
            // A little padlock in the corner.
            int x = r.Right - 6, y = r.Bottom - 6;
            sb.Fill(new Rectangle(x, y + 2, 6, 5), Hex(0x6E5A44));
            sb.Fill(new Rectangle(x + 1, y, 1, 2), Hex(0x6E5A44));
            sb.Fill(new Rectangle(x + 4, y, 1, 2), Hex(0x6E5A44));
            sb.Fill(new Rectangle(x + 2, y - 1, 2, 1), Hex(0x6E5A44));
            sb.Fill(new Rectangle(x + 2, y + 4, 2, 1), Hex(0xE8D4A8));
        }
    }
}
