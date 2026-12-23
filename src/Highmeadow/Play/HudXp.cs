using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

// ───────────────────────── The XP bar ─────────────────────────
// A thin green bar along the top of the hotbar, with the level burnt into a small slice of wood in the middle of it.
// XP comes in as little glowing orbs that fly from where it was earned into the bar, and the bar fills as they land;
// with a new level it sprouts for a while.
public sealed partial class Hud
{
    sealed class Orb
    {
        public Vector2 From;
        public float T;        // runs from minus the delay up to 1
        public int Value;
        public float Bend;     // which way the orb's path bows
    }

    readonly List<Orb> _orbs = new();
    readonly Random _orbRng = new();
    const float OrbTime = 0.75f;
    const int MaxOrbs = 40;

    /// <summary>How far the item-name label and notices sit above the hotbar, clear of the XP bar.</summary>
    const int LabelLift = 33;

    float _xpShown = -1;   // total XP the bar shows, counted from level 0, catching up with the real total
    int _levelShown = -1;
    float _levelPulse, _barFlash, _chimeWait;
    const float SproutTime = 4.2f;
    /// <summary>How long the leaves on the bar have been out; they're gone after a while.</summary>
    float _sprouted = SproutTime;
    static readonly Print?[] Medals = new Print?[2];
    static Print Medal(bool wide) => Medals[wide ? 1 : 0] ??= new Print(() => GrowthArt.Medal(wide), ahead: true);

    /// <summary>Plays a sound: set by the scene, which owns the audio.</summary>
    public Action<string, float>? Sound { get; set; }

    /// <summary>The XP bar, just above the hotbar.</summary>
    public static Rectangle XpBar => new(Hotbar.X + 4, Hotbar.Y - 6, Hotbar.Width - 8, 5);

    /// <summary>Sends XP orbs from a spot on the screen into the bar.</summary>
    public void XpOrbs(int amount, Vector2 from)
    {
        int n = Math.Clamp(amount / 3 + 1, 1, 6);
        int each = amount / n, left = amount;
        for (int i = 0; i < n && _orbs.Count < MaxOrbs; i++)
        {
            int v = i == n - 1 ? left : each;
            left -= v;
            var jitter = new Vector2((float)_orbRng.NextDouble() * 12 - 6, (float)_orbRng.NextDouble() * 8 - 4);
            _orbs.Add(new Orb { From = from + jitter, T = -i * 0.07f / OrbTime, Value = v, Bend = (float)_orbRng.NextDouble() * 2 - 1 });
        }
    }

    static int TotalXp(int level, int xp)
    {
        int t = xp;
        for (int l = 0; l < level; l++) t += Skills.XpToNext(l);
        return t;
    }

    static (int Level, float Xp) Split(float total)
    {
        int l = 0;
        while (total >= Skills.XpToNext(l))
        {
            total -= Skills.XpToNext(l);
            l++;
        }
        return (l, total);
    }

    void UpdateXp(float dt, GameState s)
    {
        int target = TotalXp(s.Level, s.Xp);
        // A game just loaded shows where it is at once; XP never goes down otherwise.
        if (_xpShown < 0 || _xpShown > target) _xpShown = target;
        _chimeWait = Math.Max(0, _chimeWait - dt);

        int flying = 0;
        for (int i = _orbs.Count - 1; i >= 0; i--)
        {
            var o = _orbs[i];
            o.T += dt / OrbTime;
            if (o.T < 1)
            {
                flying += o.Value;
                continue;
            }
            _xpShown += o.Value;
            _barFlash = 1;
            if (_chimeWait <= 0)
            {
                Sound?.Invoke("xp", 0.35f);
                _chimeWait = 0.05f;
            }
            _orbs.RemoveAt(i);
        }
        // Whatever no orb is carrying creeps in by itself.
        float settled = target - flying;
        if (_xpShown < settled) _xpShown = Math.Min(settled, _xpShown + Math.Max(30, (settled - _xpShown) * 4) * dt);
        _xpShown = Math.Min(_xpShown, target);

        int level = Split(_xpShown).Level;
        if (_levelShown >= 0 && level > _levelShown)
        {
            _levelPulse = 1;
            if (_sprouted > 1) _sprouted = 0;
        }
        _levelShown = level;
        _sprouted = Math.Min(SproutTime, _sprouted + dt);
        _levelPulse = Math.Max(0, _levelPulse - dt * 1.2f);
        _barFlash = Math.Max(0, _barFlash - dt * 4);
    }

    /// <summary>Where along the bar the fill ends, on the screen: where the orbs head for.</summary>
    Vector2 XpTip()
    {
        var r = XpBar;
        var (lv, xp) = Split(Math.Max(0, _xpShown));
        float k = xp / Skills.XpToNext(lv);
        return new Vector2(r.X + 1 + (r.Width - 2) * k, r.Center.Y);
    }

    /// <summary>The bar's colours for each style: middle, light (top edge and flashes) and dark (bottom edge). Rainbow is drawn on its own.</summary>
    static readonly (Color Mid, Color Light, Color Dark)[] XpColours =
    {
        (Hex(0x6CC83A), Hex(0xC8F77A), Hex(0x3E8A22)),
        (Hex(0x6CC83A), Hex(0xC8F77A), Hex(0x3E8A22)),
        (Hex(0xE0A932), Hex(0xFFE58A), Hex(0x9A6A16)),
        (Hex(0x3C9BE0), Hex(0x9ADCFF), Hex(0x1E5A94)),
        (Hex(0xE0602E), Hex(0xFFB070), Hex(0x8E2E12)),
        (Hex(0x9A5CE0), Hex(0xD6A8FF), Hex(0x5A2A94)),
    };

    void DrawXp(SpriteBatch sb, GameState s, float time)
    {
        var r = XpBar;
        var (lv, xp) = Split(Math.Max(0, _xpShown));
        float k = xp / Skills.XpToNext(lv);

        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hex(0x1B140F));
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hex(0x1B140F));
        var inner = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
        sb.Fill(inner, Hex(0x34402A));
        int fill = (int)MathF.Round(inner.Width * k);
        if (fill > 0)
        {
            float glow = _barFlash * 0.6f + _levelPulse * 0.4f;
            int style = Math.Clamp(Settings.Current.XpStyle, 0, XpStyles.Length - 1);
            if (style == 1)
            {
                // Rainbow: the colours flow along the bar, brighter when experience comes in.
                for (int x = 0; x < fill; x++)
                {
                    var c = Hue(x / (float)inner.Width - time * 0.25f, 0.82f - 0.3f * glow, 0.97f);
                    sb.Fill(new Rectangle(inner.X + x, inner.Y, 1, inner.Height), c);
                    sb.Fill(new Rectangle(inner.X + x, inner.Y, 1, 1), Color.Lerp(c, Color.White, 0.55f));
                    sb.Fill(new Rectangle(inner.X + x, inner.Bottom - 1, 1, 1), Color.Lerp(c, Color.Black, 0.35f));
                }
                // A glint running along it now and then.
                float glint = (time * 0.6f % 1.6f) * inner.Width;
                if (glint < fill) sb.Draw(Gfx.Glow, new Rectangle(inner.X + (int)glint - 5, inner.Y - 3, 10, inner.Height + 6), Color.White * 0.5f);
            }
            else
            {
                var (mid, light, dark) = XpColours[style];
                sb.Fill(new Rectangle(inner.X, inner.Y, fill, inner.Height), Color.Lerp(mid, light, glow));
                sb.Fill(new Rectangle(inner.X, inner.Y, fill, 1), Color.Lerp(light, Color.White, 0.3f));
                sb.Fill(new Rectangle(inner.X, inner.Bottom - 1, fill, 1), dark);
            }
        }
        // Notches, ten to the bar.
        for (int i = 1; i < 10; i++)
        {
            int x = inner.X + inner.Width * i / 10;
            sb.Fill(new Rectangle(x, inner.Y, 1, inner.Height), Hex(0x1B140F) * 0.55f);
        }
        if (_barFlash > 0 && fill > 0)
            sb.Draw(Gfx.Glow, new Rectangle(inner.X + fill - 6, inner.Y - 5, 12, 12), Hex(0xC8F77A) * (0.6f * _barFlash));

        DrawSprouts(sb, r, (int)s.Clock.Season, time);

        // The level, burnt into a slice of wood in the middle of the bar, and a reminder when there are points to spend.
        if (lv <= 0 && s.SkillPoints <= 0) return;
        string n = lv.ToString();
        if (Medal(n.Length > 2).Tex is not { } medal) return;
        int nw = Font.Measure(n);
        float hop = MathF.Sin(Math.Min(1, (1 - _levelPulse) * 3) * MathF.PI) * 4 * (_levelPulse > 0 ? 1 : 0);
        int mx = r.Center.X, my = r.Y - 4 - (int)MathF.Round(hop);
        if (_levelPulse > 0) sb.Draw(Gfx.Glow, new Rectangle(mx - 20, my - 20, 41, 41), Hex(0xFFC45A) * (0.6f * _levelPulse));
        sb.Draw(medal, new Vector2(mx - medal.Width / 2, my - medal.Height / 2), Color.White);
        var at = new Vector2(mx - nw / 2, my - 3);
        Font.Draw(sb, n, at + new Vector2(1, 1), Hex(0xFFF6DA) * 0.8f);
        Font.Draw(sb, n, at, Color.Lerp(Hex(0x3A1C0C), Hex(0xFF9A2E), _levelPulse));
        if (s.SkillPoints > 0)
        {
            // A blinking key: K opens the level-up tree.
            float blink = 0.6f + 0.4f * MathF.Sin(time * 5);
            int x = mx + medal.Width / 2 + 3, y = r.Y - 12;
            sb.Draw(Gfx.Glow, new Rectangle(x - 5, y - 4, 19, 19), Hex(0xFFE27A) * (0.45f * blink));
            sb.KeyCap(new Vector2(x, y), "K");
            string pts = s.SkillPoints > 1 ? $"+{s.SkillPoints}" : "+";
            Font.DrawOutlined(sb, pts, new Vector2(x + 11, y + 2), Hex(0xFFE27A), Hex(0x3A2410));
        }
    }

    /// <summary>With a new level the bar comes into leaf, from its middle outwards, and a few flowers open on it.</summary>
    void DrawSprouts(SpriteBatch sb, Rectangle r, int season, float time)
    {
        if (_sprouted >= SproutTime || LevelUpShow.LeavesOf(season).Tex is not { } leaves || LevelUpShow.BloomsOf(season).Tex is not { } blooms) return;
        for (int i = 0; i * 7 + 6 < r.Width - 4; i++)
        {
            int x = r.X + 5 + i * 7 + i * 5 % 3;
            float far = MathF.Abs(x - r.Center.X) / (r.Width / 2f), g = Math.Min((_sprouted - 0.15f - far * 0.8f) / 0.3f, (SproutTime - 0.05f - (1 - far) * 0.5f - _sprouted) / 0.3f);
            if (g <= 0) continue;
            float way = -MathF.PI / 2 + (i * 3 % 5 - 2) * 0.36f + 0.16f * MathF.Sin(time * 2.4f + i);
            LevelUpShow.Leaf(sb, leaves, new Vector2(x, r.Y + 1), way, i % 3, Math.Min(i % 3 == 1 ? 0.49f : 0.24f, g * 0.5f), Color.White);
            if (i % 5 == 2 && g > 0.6f) LevelUpShow.Bloom(sb, blooms, new Vector2(x + 2, r.Y - 4), i % 3, Math.Min(0.49f, g - 0.6f), Color.White);
        }
    }

    void DrawOrbs(SpriteBatch sb, float time)
    {
        if (_orbs.Count == 0) return;
        var to = XpTip();
        foreach (var o in _orbs)
        {
            if (o.T <= 0) continue;
            float k = o.T * o.T;   // slow out of the ground, quick into the bar
            var mid = new Vector2((o.From.X + to.X) / 2 + o.Bend * 40, Math.Min(o.From.Y, to.Y) - 24 - 10 * Math.Abs(o.Bend));
            var p = Vector2.Lerp(Vector2.Lerp(o.From, mid, k), Vector2.Lerp(mid, to, k), k);
            float pulse = 0.5f + 0.5f * MathF.Sin(time * 14 + o.Bend * 9);
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 5, (int)p.Y - 5, 11, 11), Hex(0xB8FF6A) * (0.55f + 0.25f * pulse));
            var core = Color.Lerp(Hex(0x8FEA3C), Hex(0xF4FFB0), pulse);
            int x = (int)MathF.Round(p.X), y = (int)MathF.Round(p.Y);
            sb.Fill(new Rectangle(x - 1, y - 1, 3, 3), core);
            sb.Fill(new Rectangle(x - 2, y, 1, 1), core * 0.7f);
            sb.Fill(new Rectangle(x + 2, y, 1, 1), core * 0.7f);
            sb.Fill(new Rectangle(x, y - 2, 1, 1), core * 0.7f);
            sb.Fill(new Rectangle(x, y + 2, 1, 1), core * 0.7f);
            sb.Fill(new Rectangle(x, y, 1, 1), Color.White);
        }
    }
}
