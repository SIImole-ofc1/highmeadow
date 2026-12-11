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
    /// <summary>How much of the boss bar shows (it slides in when a golem wakes and out when it falls).</summary>
    float _bossBar;
    /// <summary>The health the bar shows, easing down after the real health so a blow can be seen to bite.</summary>
    float _bossShown = 1;

    Golem? AwakeGolem() =>
        _s.World.IsDungeon ? _monsters.OfType<Golem>().FirstOrDefault(g => g.Awake && Vector2.Distance(g.Pos, _player.Pos) < 300) : null;

    void UpdateBossBar(float dt)
    {
        var g = AwakeGolem();
        _bossBar = Math.Clamp(_bossBar + (g != null ? dt * 3 : -dt * 2), 0, 1);
        float real = g == null ? 0 : g.Hp / (float)g.MaxHp;
        _bossShown = g == null ? 1 : _bossShown > real ? Math.Max(real, _bossShown - dt * 0.4f) : real;
    }

    /// <summary>Half beaten, it roars: the room shakes and petals fly off it.</summary>
    void GolemRoars(Golem g)
    {
        _shake = Math.Max(_shake, 0.45f);
        foreach (var petal in new[] { 0xF48FB4, 0xF6D64A, 0xF6F2E8 })
            Parts.Burst(g.Pos - new Vector2(0, 30), Hex((uint)petal), 4, 50, 30, 1);
        Parts.Smoke(g.Pos - new Vector2(0, 10), 1);
        _hud.Notice($"{g.Title} roars, and quickens!", 2.5f);
    }

    /// <summary>The golem's name and a long health bar across the top of the screen.</summary>
    void DrawBossBar(SpriteBatch sb, float t)
    {
        if (_bossBar <= 0) return;
        var g = _monsters.OfType<Golem>().FirstOrDefault(m => !m.Dead && m.Awake);
        string title = g?.Title ?? "";
        float a = _bossBar;
        int w = 200, x = HighmeadowGame.ViewW / 2 - w / 2, y = 22 - (int)((1 - a) * 12);
        var f = Gfx.Font;
        string label = $"{title}, the stone golem";
        f.DrawShadowed(sb, label, new Vector2(HighmeadowGame.ViewW / 2 - f.Measure(label) / 2, y - 12), Hex(0xFFF3D6) * a, Hex(0x1A1214) * a);
        sb.Fill(new Rectangle(x - 2, y - 2, w + 4, 9), Hex(0x1A1214) * a);
        sb.Fill(new Rectangle(x - 1, y - 1, w + 2, 7), Hex(0x8A6A3A) * a);
        sb.Fill(new Rectangle(x, y, w, 5), Hex(0x2A1E22) * a);
        float real = g == null ? 0 : g.Hp / (float)g.MaxHp;
        // What the last blows took, in pale gold, then the health left.
        sb.Fill(new Rectangle(x, y, (int)(w * _bossShown), 5), Hex(0xF2D488) * a);
        bool angry = g is { Enraged: true };
        var fill = angry ? Color.Lerp(Hex(0xE0502E), Hex(0xFF8040), 0.5f + 0.5f * MathF.Sin(t * 8)) : Hex(0x7CC24A);
        sb.Fill(new Rectangle(x, y, (int)MathF.Ceiling(w * real), 5), fill * a);
        sb.Fill(new Rectangle(x, y, (int)MathF.Ceiling(w * real), 1), Color.White * (0.35f * a));
    }

    /// <summary>
    /// For a look at a golem: straight into the heart of a castle, the golem up and rearing back to slam,
    /// a shockwave already running out and a boulder on its way.
    /// </summary>
    void DevGolem(bool asleep)
    {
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
        g.RearUp();
        g.Hp = g.MaxHp * 2 / 3;
        _bossBar = 1;
        _bossShown = 0.8f;
        _flying.Add(new Flying { Kind = Missile.Quake, From = g.Pos + new Vector2(-50, 30), To = g.Pos + new Vector2(-50, 30), Pos = g.Pos + new Vector2(-50, 30), T = 35, Dur = 60, Damage = 0, Fuse = 1 });
        _flying.Add(new Flying { Kind = Missile.Boulder, From = g.Pos, To = _player.Pos + new Vector2(10, 6), Pos = g.Pos, T = 20, Dur = 40, Lift = 40, Damage = 12 });
    }
}
