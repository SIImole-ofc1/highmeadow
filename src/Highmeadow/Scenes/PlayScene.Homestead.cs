using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>What the farm's bigger buildings do while the farmer's about: the wooden archer shoots, the hot spring is got into. And what goes on burning after an Emberblade.</summary>
public sealed partial class PlayScene
{
    // ───────────────────────── The swords' own tricks ─────────────────────────

    /// <summary>What the sword just swung can do besides cut.</summary>
    Enchant _blade;

    readonly List<(Monster M, float Left, float Tick)> _burning = new();

    /// <summary>What belongs to the dark: the Sunblade does it half as much harm again.</summary>
    static bool HatesTheSun(MonsterKind k) => k is MonsterKind.Skeleton or MonsterKind.King or MonsterKind.Bat or MonsterKind.Ghost or MonsterKind.Mage
        or MonsterKind.BoneColossus or MonsterKind.WraithLord or MonsterKind.Archmage or MonsterKind.PumpkinKing or MonsterKind.ShadowStag or MonsterKind.MoonMoth;

    void SetAlight(Monster m)
    {
        _burning.RemoveAll(b => b.M == m);
        _burning.Add((m, 3.05f, 1));
        Parts.Burst(m.Center, new Color(255, 160, 70), 6, 40, 50, 1);
    }

    void UpdateBurning(float dt)
    {
        for (int i = _burning.Count - 1; i >= 0; i--)
        {
            var (m, left, tick) = _burning[i];
            left -= dt;
            tick -= dt;
            if (left <= 0 || !m.Active || !_monsters.Contains(m))
            {
                _burning.RemoveAt(i);
                continue;
            }
            if (_rng.NextDouble() < dt * 22) Parts.Ember(m.Center + new Vector2(_rng.Next(11) - 5, _rng.Next(9) - 4));
            if (tick <= 0)
            {
                tick += 1;
                HitMonsters(2, m.Center, 1, 0, only: x => x == m);
            }
            _burning[i] = (m, left, tick);
        }
    }

    // ───────────────────────── The watchtower ─────────────────────────

    const float ArcherSees = 168, ArcherRests = 1.6f, ArcherSpeed = 300;
    const int ArcherHurts = 4;
    readonly Dictionary<int, float> _archerRest = new();
    /// <summary>What each archer has its eye on, where that was a moment ago, and how fast it's going.</summary>
    readonly Dictionary<int, (Monster Prey, Vector2 At, Vector2 Going)> _archerEye = new();

    void UpdateHomestead(float dt)
    {
        UpdateBurning(dt);
        if (_soak > 0) UpdateSoak(dt);
        var archers = _view.Renderer.Archers;
        if (_s.World.IsInterior) return;
        foreach (var b in _s.Outdoors.Buildings)
        {
            if (b.Kind != BuildingKind.Watchtower) continue;
            var foot = new Vector2((b.X + b.W / 2f) * World.Tile, (b.Y + b.H) * World.Tile);
            var eye = new Vector2(b.X * World.Tile - Sprites.BuildingLeft(b.Kind) + Sprites.ArcherAt.X, foot.Y - Sprites.Watchtower[0].Height + Sprites.ArcherAt.Y - 8);
            float rest = _archerRest.GetValueOrDefault(b.Id) - dt;
            Monster? prey = null;
            float near = ArcherSees;
            foreach (var m in _monsters)
            {
                if (!m.Active) continue;
                float d = Vector2.Distance(m.Center, foot);
                if (d < near) (prey, near) = (m, d);
            }
            if (prey == null)
            {
                _archerRest[b.Id] = Math.Max(rest, 0.4f);
                archers.Remove(b.Id);
                _archerEye.Remove(b.Id);
                continue;
            }
            var going = Vector2.Zero;
            if (dt > 0 && _archerEye.TryGetValue(b.Id, out var was) && was.Prey == prey)
            {
                var step = (prey.Center - was.At) / dt;
                if (step.Length() > 160) step *= 160 / step.Length();   // (knocked back or jumped: not a pace it'll keep up)
                going = Vector2.Lerp(was.Going, step, Math.Min(1, dt * 10));
            }
            _archerEye[b.Id] = (prey, prey.Center, going);
            bool left = prey.Center.X < eye.X;
            if (rest <= 0)
            {
                rest = ArcherRests;
                // Aimed at where it's going to be, over the roofs and the treetops.
                var to = prey.Center + going * (Vector2.Distance(prey.Center, eye) / ArcherSpeed) - eye;
                float far = Math.Max(1, to.Length());
                _bolts.Add(new Bolt
                {
                    Spell = Spells.Arrow, Pos = eye + new Vector2(0, BoltLift), Vel = to / far * ArcherSpeed, Life = (far + 24) / ArcherSpeed, Damage = ArcherHurts,
                    Over = true, ForShow = IsGuest,
                });
                SfxAt(Spells.Arrow.Id, foot, 0.6f);
            }
            _archerRest[b.Id] = rest;
            archers[b.Id] = (left, rest is > 0 and < 0.9f ? rest : 0);
        }
    }

    // ───────────────────────── The hot spring ─────────────────────────

    const float SoakSeconds = 4.2f;
    float _soak;
    Building? _spring;
    string? _soakWords;

    /// <summary>Whether the farmer is up to their neck in hot water: nobody at the edge, and a head in the pool.</summary>
    bool Soaking => _soak > 0;

    void StartSoak(GameEvent e)
    {
        _spring = _s.World.BuildingAt(e.X, e.Y);
        _soakWords = e.Text;
        _soak = SoakSeconds;
        var mid = SpringMiddle;
        Sfx("splash", 0.7f);
        Parts.Splash(mid, 22);
        Parts.Puff(mid, 6, 14, new Color(240, 250, 250), 20, vary: true);
    }

    Vector2 SpringMiddle => _spring is { } b ? new Vector2((b.X + b.W / 2f) * World.Tile, (b.Y + b.H) * World.Tile - 22) : _player.Pos;

    void UpdateSoak(float dt)
    {
        float before = _soak;
        _soak -= dt;
        var mid = SpringMiddle;
        if (before > SoakSeconds - 0.8f && _soak <= SoakSeconds - 0.8f)
        {
            Sfx("heal", 0.6f);
            Parts.Hearts(mid - new Vector2(0, 18), 3);
            if (_soakWords != null) _hud.Notice(_soakWords, 3.4f);
        }
        if (_rng.NextDouble() < dt * 3) Parts.Mote(mid + new Vector2(_rng.Next(25) - 12, 2), new Color(255, 255, 255), true);
        if (_soak > 0) return;
        _soak = 0;
        Sfx("splash", 0.5f);
        Parts.Splash(mid + new Vector2(0, 8), 12);
        Parts.Splash(_player.Pos, 6);
        _player.DoEmote(Emote.Happy);
    }

    /// <summary>Head and shoulders in the water, bobbing, with rings going out from them.</summary>
    void DrawBather(SpriteBatch sb, Vector2 cam, float t)
    {
        if (!Soaking) return;
        var mid = SpringMiddle - cam;
        float bob = MathF.Round(MathF.Sin(t * 2.1f) * 0.8f);
        int x = (int)MathF.Round(mid.X), y = (int)MathF.Round(mid.Y + bob);
        for (int i = 0; i < 2; i++)
        {
            float k = (t * 0.45f + i * 0.5f) % 1;
            int rx = 8 + (int)(k * 9), ry = 3 + (int)(k * 4);
            for (int a = 0; a < 28; a++)
            {
                if (a % 4 == 0) continue;
                float w = a / 28f * MathF.Tau;
                sb.Fill(x + (int)(MathF.Cos(w) * rx), y + (int)(MathF.Sin(w) * ry), 1, 1, new Color(230, 255, 250) * (0.75f * (1 - k)));
            }
        }
        var frame = Sprites.FarmerFrame(0, 0);
        const int shown = 15;
        // (Their cheeks go red, their eyes shut.)
        sb.Draw(Sprites.FarmerSheet(_s.Look), new Vector2(x - frame.Width / 2, y - shown), new Rectangle(frame.X, frame.Y + SoakTop, frame.Width, shown), Color.White);
        sb.Fill(x - 7, y - 1, 14, 1, new Color(206, 246, 240));
        sb.Fill(x - 6, y, 12, 1, new Color(150, 226, 220) * 0.8f);
    }

    /// <summary>How far down the farmer's frame their hair begins.</summary>
    const int SoakTop = 3;
}
