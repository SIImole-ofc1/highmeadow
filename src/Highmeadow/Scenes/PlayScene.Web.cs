using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// A weaver's web. It flies straight as a pale ball of silk; one that catches the farmer wraps them up
/// and holds them fast for two seconds (they can do nothing at all), stuck to a web spread on the ground,
/// straining against the strands, until it tears and they're free.
/// </summary>
public partial class PlayScene
{
    /// <summary>Seconds left stuck in a web (0: free).</summary>
    float _webbed;
    int _webSeed;
    bool _toldWeb;

    /// <summary>For a screenshot: the web held on without running out.</summary>
    bool _webHold;

    /// <summary>Held fast in ice from a frost widow's shard, not a web.</summary>
    bool _iced;
    bool _toldIce;

    bool Webbed => _webbed > 0;

    static readonly Color Silk = new(238, 238, 246), SilkShade = new(176, 178, 196);

    /// <summary>A web ball has reached the farmer.</summary>
    void WebbedBy(Flying f)
    {
        int before = _s.Health;
        HurtFrom(f.Pos - f.Vel * 0.1f, f.Damage, knock: 20, shake: 0.12f);
        // Dodged, unharmed, or down already: no web.
        if (_s.Health >= before || _fainted) return;
        Stick(Monsters.WebHold);
    }

    /// <summary>An ice shard has reached the farmer: it stings, and freezes them where they stand for a moment.</summary>
    void FrozenBy(Flying f)
    {
        int before = _s.Health;
        HurtFrom(f.Pos - f.Vel * 0.1f, f.Damage, knock: 30, shake: 0.14f);
        if (_s.Health >= before || _fainted) return;
        Stick(Monsters.FrostHold, ice: true);
    }

    void Stick(float seconds, bool ice = false)
    {
        StopFishing();
        _webbed = seconds;
        _iced = ice;
        _webSeed = _rng.Next(1000);
        _knock = Vector2.Zero;
        if (ice)
        {
            Sfx("icecrack", 0.9f, 0.1f);
            Parts.Burst(_player.Pos - new Vector2(0, 10), IceLight, 12, 50, 30, 1);
            if (!_toldIce)
            {
                _toldIce = true;
                _hud.Notice("Frozen solid! Roll through the ice shards, or get behind something.", 4f);
            }
            return;
        }
        Sfx("webhit", 0.9f, 0.1f);
        Parts.Burst(_player.Pos - new Vector2(0, 10), Silk, 12, 50, 30, 1);
        if (!_toldWeb)
        {
            _toldWeb = true;
            _hud.Notice("Caught in a web! When a weaver glows red, roll or step out of the way.", 4f);
        }
    }

    void UpdateWeb(float dt)
    {
        if (_webbed <= 0 || _webHold) return;
        if (_fainted || _mode is not (Mode.Playing or Mode.Chat))
        {
            _webbed = 0;
            return;
        }
        _webbed -= dt;
        // Straining against it: a tug every so often, a little stronger near the end.
        if (_rng.NextDouble() < dt * 3) _player.Bounce.Kick(_rng.NextDouble() < 0.5 ? 0.8f : -0.8f);
        if (_webbed > 0) return;
        _webbed = 0;
        if (_iced)
        {
            // The ice shatters.
            Sfx("icecrack", 0.8f, 0.1f);
            Parts.Burst(_player.Pos - new Vector2(0, 10), IceLight, 16, 70, 50, 1);
            Parts.Burst(_player.Pos - new Vector2(0, 4), IceShade, 8, 50, 40, 2);
            return;
        }
        Sfx("webbreak", 0.8f, 0.1f);
        Parts.Burst(_player.Pos - new Vector2(0, 10), Silk, 14, 60, 40, 1);
        Parts.Burst(_player.Pos - new Vector2(0, 2), SilkShade, 6, 40, 20, 1);
    }

    static readonly Color IceLight = new(200, 240, 255), IceShade = new(110, 180, 230);

    /// <summary>The web spread on the ground under a stuck farmer, drawn before them.</summary>
    void DrawWebGround(SpriteBatch sb, Vector2 cam)
    {
        if (_webbed <= 0) return;
        float a = Math.Min(1, _webbed * 3);
        var c = _player.Pos - cam;
        if (_iced)
        {
            // Frost spread out over the floor round the farmer's feet.
            sb.Draw(Gfx.Glow, new Rectangle((int)c.X - 20, (int)c.Y - 7, 40, 14), new Color(180, 230, 255) * (0.55f * a));
            var rr = new Random(_webSeed);
            for (int i = 0; i < 8; i++)
            {
                float ang = (float)rr.NextDouble() * MathHelper.TwoPi;
                Line(sb, c, c + new Vector2(MathF.Cos(ang) * 16, MathF.Sin(ang) * 7), IceLight * (0.8f * a));
            }
            return;
        }
        const int Spokes = 9;
        var r = new Random(_webSeed);
        var tips = new Vector2[Spokes];
        for (int i = 0; i < Spokes; i++)
        {
            float ang = i / (float)Spokes * MathHelper.TwoPi + (float)r.NextDouble() * 0.3f;
            float len = 17 + (float)r.NextDouble() * 6;
            tips[i] = new Vector2(MathF.Cos(ang) * len, MathF.Sin(ang) * len * 0.5f);
            Line(sb, c, c + tips[i], SilkShade * (0.8f * a));
        }
        // Rings of silk between the spokes.
        foreach (float k in new[] { 0.35f, 0.62f, 0.9f })
            for (int i = 0; i < Spokes; i++)
                Line(sb, c + tips[i] * k, c + tips[(i + 1) % Spokes] * k, Silk * (0.7f * a));
    }

    /// <summary>Strands wound round the farmer, over them.</summary>
    void DrawWebbed(SpriteBatch sb, Vector2 cam, float time)
    {
        if (_webbed <= 0) return;
        float a = Math.Min(1, _webbed * 3);
        var feet = _player.Pos - cam;
        if (_iced)
        {
            // A block of ice round the farmer: pale and see-through, with bright edges and glints.
            var box = new Rectangle((int)feet.X - 9, (int)feet.Y - 28, 18, 29);
            sb.Fill(box, new Color(170, 225, 255) * (0.45f * a));
            sb.Fill(new Rectangle(box.X, box.Y, box.Width, 1), Color.White * (0.85f * a));
            sb.Fill(new Rectangle(box.X, box.Y, 1, box.Height), new Color(230, 248, 255) * (0.8f * a));
            sb.Fill(new Rectangle(box.Right - 1, box.Y, 1, box.Height), new Color(90, 160, 220) * (0.8f * a));
            sb.Fill(new Rectangle(box.X, box.Bottom - 1, box.Width, 1), new Color(90, 160, 220) * (0.8f * a));
            Line(sb, new Vector2(box.X + 3, box.Y + 4), new Vector2(box.X + 8, box.Y + 12), Color.White * (0.7f * a));
            Line(sb, new Vector2(box.Right - 5, box.Y + 15), new Vector2(box.Right - 3, box.Y + 19), Color.White * (0.6f * a));
            float leftIce = _webbed / Monsters.FrostHold;
            sb.Fill(new Rectangle((int)feet.X - 10, (int)feet.Y - 36, 20, 4), new Color(20, 16, 28) * (0.7f * a));
            sb.Fill(new Rectangle((int)feet.X - 9, (int)feet.Y - 35, (int)MathF.Ceiling(18 * Math.Min(1, leftIce)), 2), IceLight * a);
            return;
        }
        // A little shake as they strain.
        var jig = new Vector2((int)(time * 14) % 3 - 1, 0);
        var r = new Random(_webSeed + 1);
        // Loops of silk wrapped round from the shins to the shoulders.
        for (int i = 0; i < 6; i++)
        {
            float y = -3 - i * 3.6f - (float)r.NextDouble();
            float half = i is 0 or 5 ? 5 : 7;
            float tilt = ((float)r.NextDouble() - 0.5f) * 4;
            var left = feet + jig + new Vector2(-half, y + tilt);
            var right = feet + jig + new Vector2(half, y - tilt);
            Line(sb, left + new Vector2(0, 1), right + new Vector2(0, 1), SilkShade * (0.6f * a));
            Line(sb, left, right, Silk * (0.9f * a));
        }
        // A few strands pulled out to the ground web.
        for (int i = 0; i < 4; i++)
        {
            float ang = (float)r.NextDouble() * MathHelper.TwoPi;
            var from = feet + jig + new Vector2(((float)r.NextDouble() - 0.5f) * 10, -6 - (float)r.NextDouble() * 12);
            var to = feet + new Vector2(MathF.Cos(ang) * 16, MathF.Sin(ang) * 7);
            Line(sb, from, to, Silk * (0.55f * a));
        }
        // Clumps of silk.
        for (int i = 0; i < 5; i++)
        {
            var at = feet + jig + new Vector2(((float)r.NextDouble() - 0.5f) * 12, -4 - (float)r.NextDouble() * 18);
            sb.Fill(new Rectangle((int)at.X, (int)at.Y, 2, 2), Silk * a);
        }
        // How long is left: a thin bar of silk above the head, tearing away.
        float left2 = _webbed / Monsters.WebHold;
        var bar = feet + new Vector2(-9, -36);
        sb.Fill(new Rectangle((int)bar.X - 1, (int)bar.Y - 1, 20, 4), new Color(20, 16, 28) * (0.7f * a));
        sb.Fill(new Rectangle((int)bar.X, (int)bar.Y, (int)MathF.Ceiling(18 * left2), 2), Silk * a);
    }

    /// <summary>The web in flight: a pale ball of silk with strands trailing and turning.</summary>
    static void DrawWebBall(SpriteBatch sb, Vector2 p, Flying f, float time)
    {
        var air = new Vector2(MathF.Round(p.X), MathF.Round(p.Y - f.Lift));
        sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 2, 8, 4), Color.Black * 0.3f);
        sb.Draw(Gfx.Glow, new Rectangle((int)air.X - 8, (int)air.Y - 8, 16, 16), new Color(230, 230, 255, 0) * 0.35f);
        float spin = f.T * 9;
        for (int i = 0; i < 4; i++)
        {
            float ang = spin + i * MathHelper.PiOver2;
            var tip = air + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 5;
            Line(sb, air, tip, SilkShade);
        }
        var back = air - Vector2.Normalize(f.Vel) * 6;
        Line(sb, air, back, Silk * 0.5f);
        Px(sb, air, 4, Silk);
        Px(sb, air + new Vector2(1, 1), 2, SilkShade);
    }

    /// <summary>A one pixel line, plotted pixel by pixel.</summary>
    static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color c)
    {
        var d = b - a;
        int n = (int)MathF.Max(MathF.Abs(d.X), MathF.Abs(d.Y));
        if (n == 0)
        {
            sb.Fill(new Rectangle((int)MathF.Round(a.X), (int)MathF.Round(a.Y), 1, 1), c);
            return;
        }
        for (int i = 0; i <= n; i++)
        {
            var q = a + d * (i / (float)n);
            sb.Fill(new Rectangle((int)MathF.Round(q.X), (int)MathF.Round(q.Y), 1, 1), c);
        }
    }
}
