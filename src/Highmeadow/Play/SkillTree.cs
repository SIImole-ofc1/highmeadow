using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The level-up tree: four columns of perks (farming, crafting, gathering, vitality), each perk
/// needing the one above it. Every level gives a skill point to spend here.
/// </summary>
public sealed class SkillTree
{
    const int W = 304, H = 240, Tiers = 4, NodeSize = 22, TierH = 31, Top = 42;
    static readonly Color Gold = Hex(0xE8B83E), GoldDark = Hex(0xB5822A), Green = Hex(0x5AAE4A);

    int _col, _tier;
    float _t, _flash;
    int _flashCol = -1, _flashTier = -1;
    string? _note;
    float _noteTime;

    static Rectangle Box => Ui.Center(W, H);
    static int ColW => (W - 20) / Skills.Branches.Length;

    static Rectangle NodeRect(int col, int tier)
    {
        var b = Box;
        int cx = b.X + 10 + col * ColW + ColW / 2;
        return new Rectangle(cx - NodeSize / 2, b.Y + Top + tier * TierH, NodeSize, NodeSize);
    }

    static Perk? PerkAt(int col, int tier) => Skills.All.FirstOrDefault(p => p.Branch == col && p.Tier == tier);

    /// <summary>Opens on the first perk that can be learned now, or the top of the farming column.</summary>
    public void Open(GameState s)
    {
        _t = 0;
        _flash = 0;
        _note = null;
        var first = Skills.All.FirstOrDefault(s.CanLearn);
        (_col, _tier) = first != null ? (first.Branch, first.Tier) : (0, 0);
    }

    /// <summary>Moves about and learns perks. Returns false when the tree is closed.</summary>
    public bool Update(float dt, Input input, GameState s, Action<string> sound)
    {
        _t += dt;
        _flash = Math.Max(0, _flash - dt * 1.6f);
        _noteTime = Math.Max(0, _noteTime - dt);
        if (_t > 0.1f && (input.Cancel || input.RightPressed || input.Pressed(Keys.K) || input.BackpackPressed)) return false;

        int dc = 0, dt2 = 0;
        if (input.MenuLeft) dc = -1;
        if (input.MenuRight) dc = 1;
        if (input.MenuUp) dt2 = -1;
        if (input.MenuDown) dt2 = 1;
        if (dc != 0 || dt2 != 0)
        {
            int c = Math.Clamp(_col + dc, 0, Skills.Branches.Length - 1), t = Math.Clamp(_tier + dt2, 0, Tiers - 1);
            if (c != _col || t != _tier)
            {
                (_col, _tier) = (c, t);
                sound("menu");
            }
        }

        bool learn = _t > 0.15f && (input.Confirm || input.InteractPressed);
        if ((input.MouseIdle == 0 && input.MouseInView) || input.LeftPressed)
        {
            for (int c = 0; c < Skills.Branches.Length; c++)
                for (int t = 0; t < Tiers; t++)
                {
                    var r = NodeRect(c, t);
                    r.Inflate(4, 3);
                    if (!r.Contains(input.Mouse)) continue;
                    if ((c, t) != (_col, _tier) && !input.LeftPressed) sound("menu");
                    (_col, _tier) = (c, t);
                    if (input.LeftPressed) learn = true;
                }
            if (input.LeftPressed && !Box.Contains(input.Mouse)) return false;
        }

        if (learn && PerkAt(_col, _tier) is { } perk)
        {
            if (s.Learn(perk.Id))
            {
                sound("achieve");
                _flash = 1;
                (_flashCol, _flashTier) = (_col, _tier);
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

    static string WhyNot(GameState s, Perk p)
    {
        if (Skills.Before(p) is { } before && !s.Has(before.Id)) return $"Learn {before.Name} first.";
        if (s.SkillPoints <= 0) return "No skill points yet: level up to earn one.";
        return "";
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        var f = Ui.Font;
        Ui.Dim(sb, 0.5f);
        var box = Box;
        sb.Panel(box);
        f.Draw(sb, "Level-up tree", new Vector2(box.X + 14, box.Y + 9), Gfx.TextDark);
        string pts = s.SkillPoints switch { 0 => "No points to spend", 1 => "1 point to spend", var n => $"{n} points to spend" };
        string head = $"Level {s.Level} - {pts}";
        f.Draw(sb, head, new Vector2(box.Right - 14 - f.Measure(head), box.Y + 9), s.SkillPoints > 0 ? Hex(0x3E7A2A) : Gfx.TextMid);
        Ui.Rule(sb, box.X + 8, box.Y + 21, box.Width - 16);

        // How far to the next level.
        int need = Skills.XpToNext(s.Level);
        var bar = new Rectangle(box.X + 14, box.Y + 25, box.Width - 28, 3);
        sb.Fill(bar, Hex(0xD8C49A));
        sb.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(s.Xp / (float)need, 0, 1)), bar.Height), Hex(0x6CC83A));

        for (int c = 0; c < Skills.Branches.Length; c++)
        {
            int cx = box.X + 10 + c * ColW + ColW / 2;
            f.DrawCentered(sb, Skills.Branches[c], new Vector2(cx, box.Y + 31), Ui.Muted);
            // The lines joining each perk to the one below it.
            for (int t = 0; t < Tiers - 1; t++)
            {
                var a = NodeRect(c, t);
                bool lit = PerkAt(c, t) is { } p && s.Has(p.Id);
                sb.Fill(new Rectangle(cx - 1, a.Bottom, 3, TierH - NodeSize), lit ? Gold : Gfx.ParchmentDark);
            }
            for (int t = 0; t < Tiers; t++)
                if (PerkAt(c, t) is { } p) DrawNode(sb, s, p, NodeRect(c, t), (c, t) == (_col, _tier), time);
        }

        if (_flash > 0 && _flashCol >= 0)
        {
            // A ring of sparkles bursting from a perk just learned.
            var r = NodeRect(_flashCol, _flashTier);
            float k = 1 - _flash;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * MathF.Tau;
                var p = r.Center.ToVector2() + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (12 + k * 18);
                sb.Fill(new Rectangle((int)p.X, (int)p.Y, 2, 2), Color.Lerp(Color.White, Gold, k) * _flash);
            }
            sb.Draw(Gfx.Glow, new Rectangle(r.X - 10, r.Y - 10, r.Width + 20, r.Height + 20), Hex(0xFFE27A) * (0.6f * _flash));
        }

        // The chosen perk, described along the bottom.
        var info = new Rectangle(box.X + 10, box.Y + Top + Tiers * TierH - 4, box.Width - 20, 46);
        Ui.Rule(sb, info.X, info.Y, info.Width);
        if (PerkAt(_col, _tier) is { } sel)
        {
            bool has = s.Has(sel.Id), can = s.CanLearn(sel);
            f.Draw(sb, sel.Name, new Vector2(info.X + 4, info.Y + 5), Gfx.TextDark);
            string state = has ? "Learned" : can ? "Ready to learn" : Skills.Before(sel) is { } b && !s.Has(b.Id) ? $"Needs {b.Name}" : "Needs a skill point";
            var col = has ? GoldDark : can ? Hex(0x3E7A2A) : Ui.Muted;
            f.Draw(sb, state, new Vector2(info.Right - 4 - f.Measure(state), info.Y + 5), col);
            var lines = f.Wrap(sel.Description, info.Width - 8);
            for (int l = 0; l < Math.Min(2, lines.Count); l++)
                f.Draw(sb, lines[l], new Vector2(info.X + 4, info.Y + 16 + l * 9), Gfx.TextMid);
        }
        if (_noteTime > 0 && _note is { Length: > 0 })
        {
            float a = Math.Min(1, _noteTime * 3);
            f.Draw(sb, _note, new Vector2(box.X + 14, box.Bottom - 24), Hex(0xB5452F) * a);
        }
        Ui.Hints(sb, box.Right - 10, box.Bottom - 26, ("E", "learn"), ("Esc", "back"));
    }

    static void DrawNode(SpriteBatch sb, GameState s, Perk p, Rectangle r, bool selected, float time)
    {
        bool has = s.Has(p.Id), can = s.CanLearn(p);
        if (can)
        {
            // Ready to learn: a soft pulsing green ring.
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 5 + p.Branch);
            sb.Draw(Gfx.Glow, new Rectangle(r.X - 7, r.Y - 7, r.Width + 14, r.Height + 14), Hex(0x9BF04A) * (0.35f + 0.3f * pulse));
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
