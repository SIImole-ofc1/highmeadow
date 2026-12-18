using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// What the skeletons throw and shoot: archers' arrows fly straight and stick in the first wall they
/// meet; a brute's bombs arc over, land at the farmer's feet and go off a moment later; its fire
/// bottles smash and leave a patch of flames that burns whoever stands in it. A roll gets the farmer
/// through any of it, and bombs and flames hurt monsters just the same.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>An arrow in flight, a bomb or fire bottle in the air, or a bomb fizzing on the ground.</summary>
    sealed class Flying
    {
        public Missile Kind;
        public Vector2 From, To, Pos, Vel; // on the ground below it
        public float T, Dur, Lift;         // time so far, time in the air, how high above the ground
        public int Damage;
        public float Fuse = -1;            // a bomb on the ground: seconds until it goes off
        public bool Done;
    }

    /// <summary>A patch of burning ground left by a fire bottle.</summary>
    sealed class Fire
    {
        public Vector2 Pos;
        public float Age, Tick;
        public int Damage;
        public int Seed;
    }

    readonly List<Flying> _flying = new();
    readonly List<Fire> _fires = new();

    const float ArrowSpeed = 170, ArrowRange = 230, ArrowLift = 11;
    const float BoltSpeed = 115, BoltRange = 260;
    const float WebSpeed = 150, WebRange = 210;
    const float LobTime = 0.75f, LobHeight = 30, BombFuse = 0.75f, BombBlast = 30;
    const float FireRadius = 20, FireLasts = 4.5f, FireEvery = 0.7f;
    const float BoulderBlast = 20, QuakeTime = 0.45f;

    /// <summary>A monster let something fly: send it on its way. Champions' missiles hurt half as much again.</summary>
    void Launch(Monster m, Launch l)
    {
        int damage = m.Champion ? l.Damage * 3 / 2 : l.Damage;
        if (l.Kind == Missile.Quake)
        {
            // A golem's fists hit the floor: a ring of heaving stone runs out from them.
            _flying.Add(new Flying { Kind = l.Kind, From = l.From, To = l.From, Pos = l.From, Dur = QuakeTime, Damage = damage });
            _shake = Math.Max(_shake, 0.35f);
            Parts.Burst(l.From - new Vector2(0, 2), Hex(0x8E8C80), 12, 70, 30, 2);
            Parts.Smoke(l.From, 1);
            return;
        }
        if (l.Kind is Missile.Arrow or Missile.Bolt or Missile.Web)
        {
            var dir = l.To - l.From;
            dir = dir.LengthSquared() < 0.01f ? Vector2.UnitX : Vector2.Normalize(dir);
            bool bolt = l.Kind == Missile.Bolt, web = l.Kind == Missile.Web;
            float speed = bolt ? BoltSpeed : web ? WebSpeed : ArrowSpeed, range = bolt ? BoltRange : web ? WebRange : ArrowRange;
            _flying.Add(new Flying { Kind = l.Kind, From = l.From, To = l.From + dir * range, Pos = l.From, Vel = dir * speed,
                Dur = range / speed, Lift = (bolt ? 18 : web ? 9 : ArrowLift) * m.Size, Damage = damage });
            if (bolt) SfxAt("bolt", l.From, 0.5f, 0.1f);
            return;
        }
        // Lobbed: a little longer in the air the further it has to go.
        float far = Vector2.Distance(l.From, l.To);
        _flying.Add(new Flying { Kind = l.Kind, From = l.From, To = l.To, Pos = l.From, Dur = LobTime * (0.7f + far / 300),
            Lift = l.Kind == Missile.Boulder ? 40 : 24 * m.Size, Damage = damage });
    }

    /// <summary>Can the farmer be hurt just now? Not while rolling, high in a jump, or still reeling from the last blow.</summary>
    bool FarmerOpen => _mode == Mode.Playing && _player.HurtFlash <= 0 && _player.Z < 7 && !_player.Rolling;

    void UpdateHostile(float dt)
    {
        if (_flying.Count == 0 && _fires.Count == 0) return;
        var w = _s.World.IsDungeon ? _s.World : _s.World.IsInterior ? null : _s.Outdoors;
        if (w == null)
        {
            ClearHostile();
            return;
        }
        foreach (var f in _flying)
        {
            if (f.Done) continue;
            f.T += dt;
            if (f.Kind == Missile.Quake) Shockwave(f);
            else if (f.Kind is Missile.Arrow or Missile.Bolt or Missile.Web) FlyArrow(f, w, dt);
            else if (f.Fuse >= 0)
            {
                f.Fuse -= dt;
                if (_rng.NextDouble() < 0.5) Parts.Ember(f.Pos - new Vector2(0, 5));
                if (f.Fuse <= 0) Explode(f);
            }
            else
            {
                float k = Math.Min(1, f.T / f.Dur);
                var was = f.Pos;
                f.Pos = Vector2.Lerp(f.From, f.To, k);
                // Thrown at a wall, it hits the wall and drops there.
                if (Physics.StopsMissile(w, (int)MathF.Floor(f.Pos.X / 16), (int)MathF.Floor(f.Pos.Y / 16), lobbed: true))
                {
                    f.Pos = was;
                    Land(f);
                }
                else if (k >= 1) Land(f);
            }
        }
        _flying.RemoveAll(f => f.Done);

        for (int i = _fires.Count - 1; i >= 0; i--)
        {
            var fire = _fires[i];
            fire.Age += dt;
            fire.Tick -= dt;
            if (_rng.NextDouble() < dt * 14)
            {
                float a = (float)_rng.NextDouble() * MathHelper.TwoPi, r = (float)_rng.NextDouble() * FireRadius * 0.8f;
                Parts.Ember(fire.Pos + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f - 3));
            }
            if (fire.Tick <= 0)
            {
                fire.Tick = FireEvery;
                // Burns whatever stands in it: the farmer, and monsters too.
                if (FarmerOpen && InFire(fire, _player.Pos)) HurtFrom(fire.Pos, fire.Damage, knock: 90, shake: 0.1f, burnt: true, ward: Boost.FireWard);
                HitMonsters(Math.Max(1, fire.Damage / 2), fire.Pos - new Vector2(0, 6), FireRadius - 4, 20, fire.Pos);
            }
            if (fire.Age >= FireLasts) _fires.RemoveAt(i);
        }
    }

    static bool InFire(Fire fire, Vector2 at)
    {
        var d = at - fire.Pos;
        d.Y *= 1.5f; // the patch is wider than it is deep
        return d.LengthSquared() < FireRadius * FireRadius;
    }

    void FlyArrow(Flying f, World w, float dt)
    {
        bool bolt = f.Kind == Missile.Bolt, web = f.Kind == Missile.Web;
        if (web && _rng.NextDouble() < 0.35) Parts.Burst(f.Pos - new Vector2(0, f.Lift), new Color(236, 236, 244), 1, 8, 20, 1);
        if (bolt)
        {
            // A bolt bends a little toward the farmer as it goes, and trails violet sparks.
            var want = _player.Pos - f.Pos;
            if (want.LengthSquared() > 1 && f.T < f.Dur * 0.6f)
            {
                var turn = Vector2.Normalize(want) * BoltSpeed;
                f.Vel = Vector2.Normalize(Vector2.Lerp(f.Vel, turn, Math.Min(1, dt * 1.2f))) * BoltSpeed;
            }
            if (_rng.NextDouble() < 0.6) Parts.Burst(f.Pos - new Vector2(0, f.Lift), Hex(0xC89AFF), 1, 12, -10, 1);
        }
        // Two half steps a frame, so it can't skip past the farmer.
        for (int step = 0; step < 2 && !f.Done; step++)
        {
            f.Pos += f.Vel * dt / 2;
            int tx = (int)MathF.Floor(f.Pos.X / 16), ty = (int)MathF.Floor(f.Pos.Y / 16);
            if (Physics.StopsMissile(w, tx, ty))
            {
                f.Done = true;
                if (web)
                {
                    SfxAt("webhit", f.Pos, 0.4f, 0.1f);
                    Parts.Burst(f.Pos - new Vector2(0, f.Lift), new Color(230, 230, 238), 6, 30, 30, 1);
                    return;
                }
                SfxAt(bolt ? "boltpop" : "arrowhit", f.Pos, 0.4f, 0.1f);
                Parts.Burst(f.Pos - new Vector2(0, f.Lift), bolt ? Hex(0xC89AFF) : Hex(0xC9A46A), bolt ? 8 : 4, bolt ? 50 : 30, 40, 1);
                return;
            }
            if (FarmerOpen && Vector2.Distance(f.Pos, _player.Pos) < (web ? 9 : 7))
            {
                f.Done = true;
                if (web)
                {
                    WebbedBy(f);
                    return;
                }
                Sfx(bolt ? "boltpop" : "arrowhit", 0.6f, 0.1f);
                if (bolt) Parts.Burst(_player.Pos - new Vector2(0, 10), Hex(0xC89AFF), 10, 60, 30, 1);
                HurtFrom(f.Pos - f.Vel * 0.1f, f.Damage, knock: bolt ? 140 : 110, shake: bolt ? 0.18f : 0.12f, ward: bolt ? Boost.FireWard : Boost.ArrowWard);
                return;
            }
        }
        if (f.T >= f.Dur) f.Done = true;
    }

    /// <summary>
    /// The ring of a golem's slam running out along the floor: it knocks the farmer flat as it passes under
    /// them, unless they're in the air (a jump clears it) or rolling.
    /// </summary>
    void Shockwave(Flying f)
    {
        float r = Golem.ShockRadius * Math.Min(1, f.T / f.Dur);
        if (_rng.NextDouble() < 0.7)
        {
            float a = (float)_rng.NextDouble() * MathHelper.TwoPi;
            Parts.Dust(f.Pos + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f), new Color(150, 140, 120), 0);
        }
        if (f.Fuse < 0 && _mode == Mode.Playing && _player.HurtFlash <= 0 && !_player.Rolling && _player.Z < 3)
        {
            var d = _player.Pos - f.Pos;
            d.Y /= 0.6f;
            float dist = d.Length();
            if (dist < r + 4 && dist > r - 12)
            {
                f.Fuse = 1; // it has hit: once is enough
                HurtFrom(f.Pos, f.Damage, knock: 220, shake: 0.3f);
            }
        }
        if (f.T >= f.Dur) f.Done = true;
    }

    /// <summary>A lobbed bomb, bottle or boulder comes down.</summary>
    void Land(Flying f)
    {
        f.Pos = f.To;
        if (f.Kind == Missile.Boulder)
        {
            // It smashes to pieces where it lands.
            f.Done = true;
            SfxAt("rockbreak", f.Pos, 1f, 0.1f);
            Parts.Burst(f.Pos - new Vector2(0, 4), Hex(0x908E82), 14, 70, 60, 2);
            Parts.Burst(f.Pos - new Vector2(0, 6), Hex(0x6C9C3A), 5, 50, 60, 1);
            Parts.Dust(f.Pos, new Color(150, 140, 120), 0);
            _shake = Math.Max(_shake, Vector2.Distance(_player.Pos, f.Pos) < 100 ? 0.25f : 0.1f);
            if (FarmerOpen && Vector2.Distance(_player.Pos, f.Pos) < BoulderBlast) HurtFrom(f.Pos, f.Damage, knock: 200, shake: 0.3f, ward: Boost.ArrowWard);
            HitMonsters(f.Damage, f.Pos - new Vector2(0, 6), BoulderBlast - 6, 150, f.Pos);
            return;
        }
        if (f.Kind == Missile.Bomb)
        {
            f.Fuse = BombFuse;
            SfxAt("arrowhit", f.Pos, 0.5f, 0.1f);
            Parts.Dust(f.Pos, new Color(170, 150, 120), 0);
            return;
        }
        // A fire bottle smashes and the ground goes up in flames.
        f.Done = true;
        SfxAt("glass", f.Pos, 0.7f, 0.1f);
        SfxAt("flames", f.Pos, 0.7f, 0.1f);
        Parts.Burst(f.Pos - new Vector2(0, 3), Hex(0x9AD8A0), 6, 40, 50, 1);
        Parts.Burst(f.Pos - new Vector2(0, 4), Hex(0xFF9A3C), 12, 55, 60, 2);
        // A champion's bottle (it hits harder) burns hotter too.
        bool fierce = f.Damage > Monsters.Damage(SkeletonType.Brute);
        _fires.Add(new Fire { Pos = f.Pos, Damage = fierce ? Monsters.FireDamage * 3 / 2 : Monsters.FireDamage, Seed = _rng.Next(1000) });
    }

    void Explode(Flying f)
    {
        f.Done = true;
        SfxAt("boom", f.Pos, 1f, 0.1f);
        Parts.Burst(f.Pos - new Vector2(0, 4), new Color(255, 140, 50), 16, 80, 60, 2);
        Parts.Burst(f.Pos - new Vector2(0, 4), new Color(255, 230, 140), 10, 60, 70, 1);
        Parts.Smoke(f.Pos, 2);
        _blasts.Add((f.Pos, 0f));
        float near = Vector2.Distance(_player.Pos, f.Pos);
        _shake = Math.Max(_shake, near < 120 ? 0.3f : 0.12f);
        if (FarmerOpen && near < BombBlast) HurtFrom(f.Pos, f.Damage, knock: 230, shake: 0.35f, ward: Boost.FireWard);
        HitMonsters(f.Damage, f.Pos - new Vector2(0, 6), BombBlast, 200, f.Pos);
    }

    /// <summary>
    /// For a look at them: one of each kind of skeleton round the farmer, the brute glowing red, an arrow
    /// on its way, a bomb fizzing, a fire bottle in the air and a patch of flames. All drift slowly, so a
    /// still picture catches them.
    /// </summary>
    void DevFoes()
    {
        var at = _player.Pos;
        (SkeletonType Type, Vector2 Off)[] ring =
        {
            (SkeletonType.Club, new(-34, -6)), (SkeletonType.Knife, new(32, 2)), (SkeletonType.Shield, new(-22, 30)),
            (SkeletonType.Archer, new(-92, -18)), (SkeletonType.Brute, new(78, 22)),
        };
        foreach (var (type, off) in ring)
        {
            var m = (Skeleton)MakeMonster(MonsterKind.Skeleton, at + off, forceChampion: false, type: type);
            m.ShowNow();
            if (type == SkeletonType.Brute) m.StartWarning(0.5f);
            _monsters.Add(m);
        }
        _flying.Add(new Flying { Kind = Missile.Arrow, From = at + new Vector2(-80, -14), Pos = at + new Vector2(-60, -12), Vel = new Vector2(8, 1.2f), Dur = 99, Lift = ArrowLift, Damage = 5 });
        _flying.Add(new Flying { Kind = Missile.Bomb, From = at + new Vector2(30, 40), To = at + new Vector2(30, 40), Pos = at + new Vector2(30, 40), Fuse = 99, Damage = 15 });
        _flying.Add(new Flying { Kind = Missile.Molotov, From = at + new Vector2(76, 20), To = at + new Vector2(4, 4), Pos = at, T = 20, Dur = 40, Lift = 34, Damage = 15 });
        _fires.Add(new Fire { Pos = at + new Vector2(-48, 34), Age = 1, Damage = Monsters.FireDamage, Tick = 99, Seed = 7 });
        _player.Dir = 3;
    }

    void ClearHostile()
    {
        _flying.Clear();
        _fires.Clear();
    }

    /// <summary>Burning ground, drawn under everything standing on it.</summary>
    void DrawFires(SpriteBatch sb, Vector2 cam, float time)
    {
        foreach (var fire in _fires)
        {
            float life = Math.Min(1, Math.Min(fire.Age * 6, (FireLasts - fire.Age) * 1.5f));
            var p = fire.Pos - cam;
            // Scorched ground, then a ring of flickering tongues of flame.
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 24, (int)p.Y - 9, 48, 18), new Color(30, 14, 8) * (0.55f * life));
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 28, (int)p.Y - 14, 56, 26), new Color(255, 110, 30, 0) * (0.5f * life));
            var r = new Random(fire.Seed);
            var spots = new List<(Vector2 At, float Phase, float Size)>();
            for (int i = 0; i < 13; i++)
            {
                float a = (float)r.NextDouble() * MathHelper.TwoPi, rad = (float)Math.Sqrt(r.NextDouble()) * (FireRadius - 4);
                spots.Add((p + new Vector2(MathF.Cos(a) * rad, MathF.Sin(a) * rad * 0.6f), (float)r.NextDouble() * 6, 0.7f + (float)r.NextDouble() * 0.6f));
            }
            // Back ones first, so the nearer tongues overlap them.
            foreach (var (at, phase, size) in spots.OrderBy(s => s.At.Y))
                Flame(sb, at, (6 + 4 * (0.5f + 0.5f * MathF.Sin(time * 9 + phase * 3))) * size * life, time + phase);
        }
    }

    /// <summary>One tongue of flame: wide and red at the root, narrowing up through orange to a yellow tip, with a pale heart.</summary>
    static void Flame(SpriteBatch sb, Vector2 root, float height, float time)
    {
        int h = (int)height;
        if (h < 2) return;
        int x = (int)MathF.Round(root.X), y = (int)MathF.Round(root.Y);
        for (int k = 0; k < h; k++)
        {
            float f = k / (float)h; // 0 at the root, 1 at the tip
            int w = f < 0.3f ? 4 : f < 0.65f ? 3 : f < 0.85f ? 2 : 1;
            int sway = (int)MathF.Round(MathF.Sin(time * 11 + k * 0.7f) * f * 1.5f);
            var col = f < 0.3f ? new Color(214, 64, 30) : f < 0.7f ? new Color(250, 130, 40) : new Color(255, 206, 84);
            sb.Fill(new Rectangle(x - w / 2 + sway, y - k, w, 1), col);
            if (f is > 0.1f and < 0.55f) sb.Fill(new Rectangle(x + sway, y - k, 1, 1), new Color(255, 236, 150));
        }
    }

    /// <summary>Arrows, and bombs and bottles in the air (with a red ring where they'll land), or fizzing on the ground.</summary>
    void DrawFlying(SpriteBatch sb, Vector2 cam, float time)
    {
        foreach (var f in _flying)
        {
            var p = f.Pos - cam;
            if (f.Kind == Missile.Arrow)
            {
                var dir = Vector2.Normalize(f.Vel);
                var air = p - new Vector2(0, f.Lift);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 1, 8, 3), Color.Black * 0.25f);
                for (int i = -4; i <= 3; i++) Px(sb, air + dir * i + new Vector2(0, 1), 1, new Color(40, 26, 20) * 0.8f); // a dark edge, to stand out
                for (int i = -4; i <= 3; i++) Px(sb, air + dir * i, 1, new Color(170, 120, 66));  // the shaft
                Px(sb, air + dir * 4, 1, new Color(210, 214, 224));                                 // the head
                Px(sb, air + dir * 5, 1, new Color(150, 156, 170));
                var side = new Vector2(-dir.Y, dir.X);
                Px(sb, air - dir * 4 + side, 1, new Color(236, 232, 220));                          // the fletching
                Px(sb, air - dir * 4 - side, 1, new Color(236, 232, 220));
                continue;
            }
            if (f.Kind == Missile.Quake)
            {
                DrawQuake(sb, p, f, time);
                continue;
            }
            if (f.Kind == Missile.Web)
            {
                DrawWebBall(sb, p, f, time);
                continue;
            }
            if (f.Kind == Missile.Bolt)
            {
                // A ball of violet fire with a white-hot heart, flickering as it flies.
                var air = new Vector2(MathF.Round(p.X), MathF.Round(p.Y - f.Lift));
                float flick = 0.85f + 0.15f * MathF.Sin(time * 40);
                sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 2, 8, 4), Color.Black * 0.3f);
                sb.Draw(Gfx.Glow, new Rectangle((int)air.X - 10, (int)air.Y - 10, 20, 20), new Color(170, 100, 255, 0) * (0.7f * flick));
                var back = air - Vector2.Normalize(f.Vel) * 3;
                Px(sb, back, 3, new Color(110, 60, 170) * 0.8f);
                Px(sb, air, 4, new Color(170, 110, 240));
                Px(sb, air + new Vector2(-1, -1), 2, new Color(236, 220, 255));
                continue;
            }
            float k = f.Fuse >= 0 ? 1 : Math.Min(1, f.T / f.Dur);
            // Where it's coming down: a red ring the size of the blast, growing bolder as it falls.
            float ring = f.Kind switch { Missile.Bomb => BombBlast, Missile.Boulder => BoulderBlast, _ => FireRadius };
            if (f.Fuse >= 0 || k > 0.05f) DrawLandingRing(sb, f.To - cam, ring, 0.25f + 0.5f * k, time);
            float lift = f.Fuse >= 0 ? 0 : MathHelper.Lerp(f.Lift, 0, k) + LobHeight * 4 * k * (1 - k);
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 2, 8, 4), Color.Black * 0.35f);
            var at = new Vector2(MathF.Round(p.X), MathF.Round(p.Y - 3 - lift));
            if (f.Kind == Missile.Boulder)
            {
                // A tumbling lump of mossy rock.
                Px(sb, at, 9, new Color(144, 142, 130));
                Px(sb, at + new Vector2(-1, -1), 5, new Color(184, 182, 168));
                Px(sb, at + new Vector2(2, 2), 4, new Color(104, 102, 93));
                Px(sb, at + new Vector2((int)(f.T * 12) % 2 == 0 ? -2 : 1, -3), 3, new Color(108, 156, 58));
            }
            else if (f.Kind == Missile.Bomb)
            {
                // A round black bomb, its fuse sparking (faster as it burns down).
                bool blink = f.Fuse >= 0 && (int)(time * (f.Fuse < 0.3f ? 24 : 12)) % 2 == 0;
                Px(sb, at, 6, blink ? new Color(120, 40, 36) : new Color(38, 38, 46));
                Px(sb, at + new Vector2(-1, -1), 2, new Color(110, 110, 126));
                Px(sb, at + new Vector2(2, -4), 1, new Color(154, 122, 74));
                Px(sb, at + new Vector2(3, -5), 2, (int)(time * 20) % 2 == 0 ? new Color(255, 230, 120) : new Color(255, 140, 40));
            }
            else
            {
                // A green glass bottle with a burning rag, turning over as it flies.
                bool up = (int)(f.T * 10) % 2 == 0;
                var neck = up ? new Vector2(0, -3) : new Vector2(3, 0);
                Px(sb, at, 4, new Color(70, 140, 90));
                Px(sb, at + new Vector2(-1, -1), 1, new Color(170, 230, 180));
                Px(sb, at + neck, 2, new Color(50, 100, 66));
                Px(sb, at + neck * 1.6f, 2, (int)(time * 20) % 2 == 0 ? new Color(255, 200, 80) : new Color(255, 110, 40));
            }
        }
    }

    /// <summary>The slam's ring: a band of heaved-up, cracking stone running outwards, fading as it goes.</summary>
    static void DrawQuake(SpriteBatch sb, Vector2 at, Flying f, float time)
    {
        float k = Math.Min(1, f.T / f.Dur);
        float r = Golem.ShockRadius * k, fade = 1 - k * 0.7f;
        sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - r), (int)(at.Y - r * 0.6f), (int)(r * 2), (int)(r * 1.2f)), new Color(60, 50, 40) * (0.25f * fade));
        for (int i = 0; i < 48; i++)
        {
            float a = i / 48f * MathHelper.TwoPi;
            var q = at + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f);
            int lift = (int)(Noise.Hash(i, (int)(time * 20), 5) * 3);
            Px(sb, q - new Vector2(0, lift), 2, (i % 3 == 0 ? new Color(236, 226, 196) : new Color(170, 156, 130)) * fade);
        }
    }

    static void DrawLandingRing(SpriteBatch sb, Vector2 at, float radius, float alpha, float time)
    {
        float pulse = 0.75f + 0.25f * MathF.Sin(time * 14);
        var col = new Color(240, 56, 36) * Math.Min(1, alpha * pulse * 1.3f);
        sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - radius), (int)(at.Y - radius * 0.6f), (int)(radius * 2), (int)(radius * 1.2f)), new Color(240, 60, 40) * (0.18f * alpha));
        // A dashed ellipse on the ground, turning slowly.
        for (int i = 0; i < 40; i++)
        {
            if (i % 4 == 3) continue;
            float a = i / 40f * MathHelper.TwoPi + time * 0.8f;
            Px(sb, at + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius * 0.6f), 2, col);
        }
    }

    /// <summary>Bombs fizz and fire glows in the dark.</summary>
    void AddHostileLights(Lights lights, Vector2 cam, float time)
    {
        foreach (var fire in _fires)
        {
            float life = Math.Min(1, (FireLasts - fire.Age) * 1.5f);
            float flick = 1 + 0.12f * MathF.Sin(time * 17 + fire.Seed);
            lights.Add(fire.Pos - cam - new Vector2(0, 6), 52 * flick, new Color(255, 130, 50), 0.6f * life);
        }
        foreach (var f in _flying)
        {
            // The slam's ring throws up a pale dusty light as it runs out, so it can be seen (and jumped) in the dark.
            if (f.Kind != Missile.Quake) continue;
            float r = Golem.ShockRadius * Math.Min(1, f.T / f.Dur);
            lights.Add(f.Pos - cam, r + 30, new Color(230, 210, 170), 0);
        }
        foreach (var f in _flying)
            if (f.Kind is Missile.Bomb or Missile.Molotov or Missile.Boulder)
            {
                if (f.Kind != Missile.Boulder) lights.Add(f.Pos - cam - new Vector2(0, 6), 18, new Color(255, 170, 70), 0.45f);
                // A dim red glow where it will land, so the ring can be seen at night.
                lights.Add(f.To - cam, 34, new Color(255, 70, 50), 0);
            }
    }
}
