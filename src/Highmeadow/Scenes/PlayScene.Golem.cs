using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The stone golems at the heart of castles and crypts: a boss health bar with the golem's name across
/// the top of the screen while one is up, the room shaking when it roars, and a look at one for screenshots.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>One boss's bar: how far it has slid in, and the health it shows (easing down after the real health so a blow can be seen to bite).</summary>
    sealed class BossBar { public float Slide, Shown = 1; }
    /// <summary>A bar for every boss that's up, in the order they woke; two bosses at once get two bars.</summary>
    readonly List<(Monster Boss, BossBar Bar)> _bossBars = new();
    /// <summary>How much of the top boss bar shows (0 when none is up).</summary>
    float _bossBar => _bossBars.Count == 0 ? 0 : _bossBars.Max(b => b.Bar.Slide);

    void UpdateBossBar(float dt)
    {
        foreach (var m in AwakeBosses())
            if (!_bossBars.Any(b => b.Boss == m)) _bossBars.Add((m, new BossBar()));
        var up = AwakeBosses().ToHashSet();
        for (int i = _bossBars.Count - 1; i >= 0; i--)
        {
            var (m, bar) = _bossBars[i];
            bool on = up.Contains(m);
            bar.Slide = Math.Clamp(bar.Slide + (on ? dt * 3 : -dt * 2), 0, 1);
            float real = m.Dead ? 0 : m.Hp / (float)m.MaxHp;
            bar.Shown = bar.Shown > real ? Math.Max(real, bar.Shown - dt * 0.4f) : real;
            if (!on && bar.Slide <= 0) _bossBars.RemoveAt(i);
        }
    }

    /// <summary>For screenshots: the boss's bar already in, showing a blow just landed.</summary>
    void ShowBossBar(Monster m, float shown)
    {
        _bossBars.RemoveAll(b => b.Boss == m);
        _bossBars.Add((m, new BossBar { Slide = 1, Shown = shown }));
    }

    /// <summary>Half beaten, it roars: the room shakes and petals fly off it.</summary>
    void GolemRoars(Golem g)
    {
        _shake = Math.Max(_shake, 0.45f);
        if (g.Iron)
        {
            // Sparks and embers burst out of its seams, and the furnace in its chest flares.
            Parts.Burst(g.Pos - new Vector2(0, 30), Hex(0xFFD27A), 12, 80, 40, 1);
            Parts.Burst(g.Pos - new Vector2(0, 24), Hex(0xFF8A2E), 10, 60, 50, 1);
        }
        else foreach (var petal in new[] { 0xF48FB4, 0xF6D64A, 0xF6F2E8 })
            Parts.Burst(g.Pos - new Vector2(0, 30), Hex((uint)petal), 4, 50, 30, 1);
        Parts.Smoke(g.Pos - new Vector2(0, 10), 1);
        _hud.Notice($"{g.Title} roars, and quickens!", 2.5f);
    }

    /// <summary>Each boss's name and a long health bar across the top of the screen, one under another.</summary>
    void DrawBossBar(SpriteBatch sb, float t)
    {
        int row = 0;
        foreach (var (g, bar) in _bossBars)
        {
            if (bar.Slide <= 0) continue;
            var boss = (IBoss)g;
            float a = bar.Slide;
            bool two = _bossBars.Count > 1;
            int w = two ? 170 : 200, x = HighmeadowGame.ViewW / 2 - w / 2, y = 22 + row * 21 - (int)((1 - a) * 12);
            row++;
            var f = Gfx.Font;
            string label = $"{boss.Title}, {boss.Epithet}";
            f.DrawShadowed(sb, label, new Vector2(HighmeadowGame.ViewW / 2 - f.Measure(label) / 2, y - 12), Hex(0xFFF3D6) * a, Hex(0x1A1214) * a);
            sb.Fill(new Rectangle(x - 2, y - 2, w + 4, 9), Hex(0x1A1214) * a);
            sb.Fill(new Rectangle(x - 1, y - 1, w + 2, 7), Hex(0x8A6A3A) * a);
            sb.Fill(new Rectangle(x, y, w, 5), Hex(0x2A1E22) * a);
            float real = g.Dead ? 0 : g.Hp / (float)g.MaxHp;
            // What the last blows took, in pale gold, then the health left.
            sb.Fill(new Rectangle(x, y, (int)(w * bar.Shown), 5), Hex(0xF2D488) * a);
            bool angry = boss.Enraged;
            var fill = angry ? Color.Lerp(Hex(0xE0502E), Hex(0xFF8040), 0.5f + 0.5f * MathF.Sin(t * 8)) : BossBarColor(g);
            sb.Fill(new Rectangle(x, y, (int)MathF.Ceiling(w * real), 5), fill * a);
            sb.Fill(new Rectangle(x, y, (int)MathF.Ceiling(w * real), 1), Color.White * (0.35f * a));
        }
    }

    /// <summary>
    /// For a look at a golem: straight into the heart of a castle, the golem up and rearing back to slam,
    /// a shockwave already running out and a boulder on its way.
    /// </summary>
    void DevGolem(bool asleep)
    {
        _devVaultBoss = MonsterKind.Golem;
        DevDungeon(BuildingKind.Castle, "vault");
        if (_monsters.OfType<Golem>().FirstOrDefault() is not { } g) return;
        if (asleep)
        {
            _player.PlaceAt((int)(g.Pos.X / 16) - 1, (int)(g.Pos.Y / 16) + 4, 1);
            SnapCamera();
            return;
        }
        _player.PlaceAt((int)(g.Pos.X / 16) + 2, (int)(g.Pos.Y / 16) + 1, 2);
        SnapCamera();
        _introduced.Add(g);
        g.RearUp();
        g.Hp = g.MaxHp * 2 / 3;
        ShowBossBar(g, 0.8f);
        _flying.Add(new Flying { Kind = Missile.Quake, From = g.Pos + new Vector2(-50, 30), To = g.Pos + new Vector2(-50, 30), Pos = g.Pos + new Vector2(-50, 30), T = 35, Dur = 60, Damage = 0, Fuse = 1 });
        _flying.Add(new Flying { Kind = Missile.Boulder, From = g.Pos, To = _player.Pos + new Vector2(10, 6), Pos = g.Pos, T = 20, Dur = 40, Lift = 40, Damage = 12 });
    }
}
