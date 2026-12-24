using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Magic. A wand or staff casts its spell where the farmer aims (the mouse, the way they're walking,
/// the nearest monster, or straight ahead), paid for with mana that trickles back by itself. Sparks,
/// frost shards and fireballs fly across the ground and hit the first monster in their way; a fireball
/// bursts on everything near it. Mending and blooming work on the spot.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>A spell flying across the ground. Pos is the spot on the ground under it; it's drawn Lift above.</summary>
    sealed class Bolt
    {
        public required SpellDef Spell;
        public Vector2 Pos, Vel;
        public float Life, Age;
        public int Damage;
        public bool Done;
        /// <summary>Only to be seen: a wooden archer's arrow in a friend's valley, where the friend's own game does the hitting.</summary>
        public bool ForShow;
        /// <summary>Shot from high up: over walls and treetops.</summary>
        public bool Over;
        /// <summary>Whoever a piercing one has been through already.</summary>
        public HashSet<object>? Through;
    }

    const float BoltLift = 11;

    readonly List<Bolt> _bolts = new();
    float _cast = -1;          // time until the spell leaves the staff
    ItemDef? _castStaff;
    Vector2 _castDir;
    float _manaFlash;          // the mana bar blinks when there isn't enough for a spell

    /// <summary>For the HUD: blinks the mana bar after a spell couldn't be paid for.</summary>
    public float ManaFlash => _manaFlash;

    Vector2 MouseWorld()
    {
        var cam = BaseCam;
        float z = RoomZoom;
        return new Vector2(In.Mouse.X / z + cam.X, In.Mouse.Y / z + cam.Y);
    }

    /// <summary>Which way a spell goes: at the mouse, else the way the farmer walks, else the nearest monster, else ahead.</summary>
    Vector2 CastAim()
    {
        var chest = _player.Pos - new Vector2(0, BoltLift);
        if (_botAim is { } bot) return bot;
        if (In.MouseInView && In.MouseIdle < 3f && !MouseOnHud)
        {
            var d = MouseWorld() - chest;
            if (d.LengthSquared() > 25) return Vector2.Normalize(d);
        }
        var move = _botMove ?? In.Move;
        if (move.LengthSquared() > 0.1f) return Vector2.Normalize(move);
        if (NearestMonster(_player.Pos, 170) is { } m) return Vector2.Normalize(m.Center - chest + new Vector2(0.01f, 0));
        var f = Player.DirOffset(_player.Dir);
        return new Vector2(f.X, f.Y);
    }

    /// <summary>
    /// For a screenshot: every staff in the bag, a fireball just leaving the staff at a champion skeleton,
    /// a frost shard on its way to a chilled gnome, and a spark heading off past them.
    /// </summary>
    void DevMagic()
    {
        foreach (var id in new[] { "fire_staff", "frost_staff", "spark_wand", "mending_staff", "bloom_staff", "mana_tonic" })
            if (_s.Inventory.Count(id) == 0) _s.Inventory.Add(id, id == "mana_tonic" ? 3 : 1);
        for (int i = 0; i < _s.Inventory.Slots.Length; i++)
            if (_s.Inventory.Slots[i]?.Id == "fire_staff") _s.Inventory.Selected = i;
        _s.Mana = _s.MaxMana * 0.55f;
        var champ = MakeMonster(MonsterKind.Skeleton, _player.Pos + new Vector2(78, -4), forceChampion: true);
        champ.ShowNow();
        _monsters.Add(champ);
        var gnome = MakeMonster(MonsterKind.Gnome, _player.Pos + new Vector2(-70, 22), forceChampion: false);
        gnome.ShowNow();
        gnome.Chill = 99;
        _monsters.Add(gnome);
        // Drifting slowly, so a still picture catches each one in the air.
        _bolts.Add(new Bolt { Spell = Spells.Fireball, Pos = _player.Pos + new Vector2(42, -1), Vel = new Vector2(9, 0), Life = 9, Damage = 5 });
        _bolts.Add(new Bolt { Spell = Spells.Frost, Pos = _player.Pos + new Vector2(-36, 14), Vel = new Vector2(-9, 3), Life = 9, Damage = 3 });
        _bolts.Add(new Bolt { Spell = Spells.Spark, Pos = _player.Pos + new Vector2(6, 44), Vel = new Vector2(6, 4), Life = 9, Damage = 3 });
        _player.Dir = 3;
        _mouseAim = false;
        _botAim = Vector2.UnitX;
        Cast(ItemDb.Get("fire_staff"));
    }

    /// <summary>For the bot: aim spells this way instead of at the mouse.</summary>
    Vector2? _botAim;

    /// <summary>Raises the staff; the spell goes off a moment later, if there's mana for it.</summary>
    void Cast(ItemDef staff)
    {
        if (Spells.Get(staff.Spell) is not { } spell) return;
        if (_s.Mana < _s.ManaCost(spell))
        {
            if (_manaFlash <= 0)
            {
                _hud.Notice($"Not enough mana for {spell.Name} ({_s.ManaCost(spell)}). It fills back up by itself, or drink a mana tonic.", 2.5f);
                Sfx("nomana", 0.6f);
            }
            _manaFlash = 0.8f;
            _useCooldown = 0.35f;
            return;
        }
        if (spell == Spells.Mend && _s.Health >= _s.MaxHealth)
        {
            _hud.Notice("You're not hurt.", 1.5f);
            _useCooldown = 0.35f;
            return;
        }
        _castDir = spell.Flies ? CastAim() : Vector2.Zero;
        if (spell.Flies) _player.FaceToward(_player.Pos + _castDir * 20);
        else if (spell == Spells.Bloom && _mouseAim) _player.FaceTile(_target);
        bool bow = staff.IsBow;
        _player.AimAngle = MathF.Atan2(_castDir.Y, _castDir.X);
        _player.StartCast(staff.Id, bow ? Player.ShotDuration : Player.CastDuration);
        _castStaff = staff;
        _cast = bow ? Player.ShotLoose : 0.11f;
        _useCooldown = bow ? 0.1f : spell.Flies ? 0.12f : 0.3f;
        if (bow) Sfx("creak", 0.1f, 0.25f);
    }

    /// <summary>The staff comes down: the spell goes off.</summary>
    void CastLands()
    {
        if (_castStaff == null) return;
        var spell = Spells.Get(_castStaff.Spell)!;
        _castStaff = null;
        // Bloom needs something to grow before it takes the mana.
        if (spell == Spells.Bloom)
        {
            var grown = new List<GameEvent>();
            int n = _s.BloomSpell(_target.X, _target.Y, grown);
            if (n == 0)
            {
                _hud.Notice("Nothing here can grow any more today. Aim at growing crops (each blooms once a day).", 2.5f);
                Sfx("fail", 0.4f);
                return;
            }
            _s.SpendMana(spell);
            _ev.AddRange(grown);
            Sfx("bloom", 0.8f, 0.05f);
            return;
        }
        if (!_s.SpendMana(spell)) return;
        var tip = _player.Pos + _castDir * 9;
        if (spell == Spells.Mend)
        {
            int healed = _s.MendSpell();
            Sfx("mend", 0.8f, 0.05f);
            for (int i = 0; i < 10; i++) Parts.Mote(_player.Pos + new Vector2((_rng.Next(13) - 6), 0), new Color(140, 255, 170), true);
            Parts.Hearts(_player.Pos - new Vector2(0, 18), 2);
            _hud.Notice($"+{GameState.HeartsText(healed)}", 1.5f);
            return;
        }
        _bolts.Add(new Bolt
        {
            Spell = spell, Pos = tip, Vel = _castDir * spell.Speed, Life = spell.Range / spell.Speed, Damage = _s.SpellDamage(spell),
        });
        Sfx(spell.Id, 0.7f, 0.08f);
        if (spell.Magic) Parts.Sparkle(tip - new Vector2(0, BoltLift), BoltColor(spell), 3);
    }

    static Color BoltColor(SpellDef s) =>
        s == Spells.Arrow ? new Color(226, 200, 156) : s == Spells.Dawn ? new Color(255, 222, 130) : s == Spells.Fireball ? new Color(255, 150, 60) : s == Spells.Frost ? new Color(150, 225, 255) : new Color(200, 170, 255);

    /// <summary>Mana trickles back; spells in flight move on, and burst on whatever they meet.</summary>
    void UpdateMagic(float dt)
    {
        _s.RefillMana(dt);
        _s.Regen(dt);
        _manaFlash = Math.Max(0, _manaFlash - dt);
        _hud.ManaFlash = _manaFlash;
        if (_bolts.Count == 0) return;
        var w = _s.World.IsDungeon ? _s.World : _s.World.IsInterior ? null : _s.Outdoors;
        foreach (var b in _bolts)
        {
            if (b.Done) continue;
            b.Age += dt;
            // Two half steps a frame, so a quick spark doesn't skip past a small slime.
            for (int step = 0; step < 2 && !b.Done; step++)
            {
                b.Pos += b.Vel * dt / 2;
                var air = b.Pos - new Vector2(0, BoltLift);
                if (b.Spell.Pierces)
                {
                    // The morning goes on through one after the other, and only stops at a wall.
                    b.Through ??= new();
                    HitMonsters(b.Damage, air, 9, 80, b.Pos - b.Vel * 0.1f, once: b.Through);
                    HitCritters(b.Damage, air, 7, b.Pos - b.Vel * 0.1f, b.Through);
                    if (w == null || Physics.StopsMissile(w, (int)MathF.Floor(b.Pos.X / 16), (int)MathF.Floor(b.Pos.Y / 16))) b.Done = true;
                    continue;
                }
                var hit = _monsters.FirstOrDefault(m => m.Active && Vector2.Distance(m.Center, air) < m.Radius * m.Size + 3);
                var prey = hit == null ? CritterAt(air) : null;
                int tx = (int)MathF.Floor(b.Pos.X / 16), ty = (int)MathF.Floor(b.Pos.Y / 16);
                // Spells fly over anything low enough to jump (fences, rocks, bushes, chests) and over water.
                bool wall = w == null || !b.Over && Physics.StopsMissile(w, tx, ty);
                if (hit != null || prey != null || wall) Burst(b, hit != null || prey != null);
            }
            if (b.Spell.Pierces && (b.Done || b.Age >= b.Life))
            {
                b.Done = true;
                Parts.Sparkle(b.Pos - new Vector2(0, BoltLift), BoltColor(b.Spell), 5);
                continue;
            }
            if (!b.Done && b.Age >= b.Life) Burst(b, false);
            if (b.Done || b.Spell == Spells.Arrow) continue;
            // A trail of sparks behind it.
            if (_rng.NextDouble() < 0.6)
            {
                var at = b.Pos - new Vector2(0, BoltLift);
                if (b.Spell == Spells.Fireball) Parts.Ember(at);
                else Parts.Sparkle(at + new Vector2(0, 4), BoltColor(b.Spell));
            }
        }
        _bolts.RemoveAll(b => b.Done);
    }

    /// <summary>A spell hits something, or runs out of flight: sparks fly and nearby monsters are hurt.</summary>
    void Burst(Bolt b, bool onMonster)
    {
        b.Done = true;
        var air = b.Pos - new Vector2(0, BoltLift);
        var from = b.Pos - b.Vel * 0.1f;
        if (b.Spell == Spells.Fireball)
        {
            HitMonsters(b.Damage, air, b.Spell.Blast, 160, from);
            HitCritters(b.Damage, air, b.Spell.Blast, from);
            Sfx("boom", 0.8f, 0.1f);
            Parts.Burst(b.Pos, new Color(255, 140, 50), 14, 70, 60, 2);
            Parts.Burst(b.Pos, new Color(255, 220, 120), 8, 50, 70, 1);
            Parts.Smoke(b.Pos, 1);
            _blasts.Add((b.Pos, 0f));
            _shake = Math.Max(_shake, 0.12f);
            return;
        }
        if (b.Spell == Spells.Arrow)
        {
            // Home, or into a tree, or down in the grass at the end of its way.
            if (onMonster && !b.ForShow)
            {
                HitMonsters(b.Damage, air, 4, 90, from);
                HitCritters(b.Damage, air, 4, from);
            }
            SfxAt("arrowhit", b.Pos, onMonster ? 0.7f : 0.4f, 0.1f);
            Parts.Splinters(air, Hex(0xE8D2A0), Hex(0x8A5428), onMonster ? 4 : 3, 30, 40);
            return;
        }
        if (onMonster)
        {
            bool frost = b.Spell == Spells.Frost;
            HitMonsters(b.Damage, air, 4, frost ? 60 : 100, from, frost ? m => m.Chill = Spells.ChillSeconds : null);
            HitCritters(b.Damage, air, 4, from);
            if (frost) Sfx("shatter", 0.5f, 0.1f);
        }
        else Sfx("fizzle", 0.4f, 0.1f);
        Parts.Burst(b.Pos, BoltColor(b.Spell), 6, 40, 40, 1);
        if (b.Spell == Spells.Frost) Parts.Burst(b.Pos, new Color(235, 248, 255), 5, 30, 50, 1);
    }

    /// <summary>Fireball bursts: a flash of light that swells and fades.</summary>
    readonly List<(Vector2 At, float T)> _blasts = new();

    void UpdateBlasts(float dt)
    {
        for (int i = _blasts.Count - 1; i >= 0; i--)
        {
            var (at, t) = _blasts[i];
            t += dt;
            if (t > 0.4f) _blasts.RemoveAt(i);
            else _blasts[i] = (at, t);
        }
    }

    void DrawBolts(SpriteBatch sb, Vector2 cam, float time)
    {
        foreach (var (at, t) in _blasts)
        {
            float k = t / 0.4f;
            int r = (int)(10 + 40 * k);
            var p = at - cam - new Vector2(0, 6);
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - r, (int)p.Y - r * 2 / 3, r * 2, r * 4 / 3), new Color(255, 150, 60, 0) * (1 - k));
        }
        foreach (var b in _bolts)
        {
            var p = b.Pos - cam;
            var air = p - new Vector2(0, BoltLift);
            var col = BoltColor(b.Spell);
            // Its shadow on the ground, then a soft halo and a bright core.
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 2, 8, 4), Color.Black * 0.3f);
            if (b.Spell == Spells.Arrow)
            {
                DrawArrow(sb, air, Vector2.Normalize(b.Vel));
                continue;
            }
            if (b.Spell == Spells.Dawn)
            {
                DrawDawn(sb, air, Vector2.Normalize(b.Vel), b.Age / b.Life);
                continue;
            }
            bool fire = b.Spell == Spells.Fireball;
            int halo = fire ? 16 : 11;
            float flick = 1 + 0.15f * MathF.Sin(time * 40 + b.Age * 7);
            int h = (int)(halo * flick);
            sb.Draw(Gfx.Glow, new Rectangle((int)air.X - h / 2, (int)air.Y - h / 2, h, h), new Color((int)col.R, col.G, col.B, 0) * 0.9f);
            // A plain tint too, so the halo still shows on bright ground in the day.
            sb.Draw(Gfx.Glow, new Rectangle((int)air.X - h / 3, (int)air.Y - h / 3, h * 2 / 3, h * 2 / 3), col * 0.35f);
            var dir = b.Vel.LengthSquared() > 1 ? Vector2.Normalize(b.Vel) : Vector2.UnitX;
            var side = new Vector2(-dir.Y, dir.X);
            if (fire)
            {
                // A tail of flame licking back from a round, burning head.
                for (int i = 5; i >= 1; i--)
                {
                    float wob = MathF.Sin(time * 30 + i * 1.7f) * 0.8f;
                    Px(sb, air - dir * (i * 1.7f + 1) + side * wob, i > 3 ? 1 : 2, i > 3 ? new Color(200, 50, 30) : new Color(240, 110, 40));
                }
                Px(sb, air, 6, new Color(220, 80, 30));
                Px(sb, air + new Vector2(0, -1), 4, new Color(255, 170, 60));
                Px(sb, air + new Vector2(-1, -1), 2, new Color(255, 245, 200));
            }
            else if (b.Spell == Spells.Frost)
            {
                // A pointed shard of ice, edged darker on one side.
                for (int k = -4; k <= 3; k++)
                {
                    var q = air + dir * k;
                    Px(sb, q, 1, k < -1 ? new Color(120, 190, 245) : k < 3 ? new Color(220, 245, 255) : Color.White);
                    if (k is >= -2 and <= 1) Px(sb, q + side, 1, new Color(70, 140, 220));
                    if (k is >= -1 and <= 0) Px(sb, q - side, 1, new Color(170, 225, 255));
                }
            }
            else
            {
                // A crackling star: a bright heart, four short arms, and a stray spark or two.
                var c = new Vector2(MathF.Round(air.X), MathF.Round(air.Y));
                foreach (var o in new[] { new Vector2(2, 0), new Vector2(-2, 0), new Vector2(0, 2), new Vector2(0, -2) })
                    Px(sb, c + o, 1, new Color(170, 120, 255));
                Px(sb, c, 2, Color.White);
                int seed = (int)(time * 24) + (int)(b.Age * 1000);
                for (int i = 0; i < 2; i++)
                {
                    int hsh = (seed * 31 + i * 17) & 0xFF;
                    Px(sb, c + new Vector2(hsh % 9 - 4, (hsh / 9) % 9 - 4), 1, new Color(255, 240, 170));
                }
            }
        }
    }

    /// <summary>A farmer's arrow: a straight pale shaft, an iron tip, and two goose feathers.</summary>
    static void DrawArrow(SpriteBatch sb, Vector2 at, Vector2 dir)
    {
        var side = new Vector2(-dir.Y, dir.X);
        for (int k = -6; k <= 4; k++) Px(sb, at + dir * k + new Vector2(0, 1), 1, Hex(0x3A2416) * 0.55f);
        for (int k = -6; k <= 3; k++) Px(sb, at + dir * k, 1, k % 3 == 0 ? Hex(0xC89A5E) : Hex(0xE8C88C));
        Px(sb, at + dir * 4, 2, Hex(0xC8D0DC));
        Px(sb, at + dir * 6, 1, Color.White);
        for (int k = -7; k <= -5; k++)
        {
            Px(sb, at + dir * k + side, 1, Hex(0xF4EEE2));
            Px(sb, at + dir * k - side, 1, Hex(0xD8CEBC));
        }
    }

    /// <summary>A bit of the morning: a crescent of light standing across its way, widening and thinning as it goes.</summary>
    static void DrawDawn(SpriteBatch sb, Vector2 at, Vector2 dir, float k)
    {
        float fade = Math.Min(1, (1 - k) * 2.2f), wide = 9 + 7 * k;
        var side = new Vector2(-dir.Y, dir.X);
        int halo = (int)(wide * 3.2f);
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - halo / 2, (int)at.Y - halo / 2, halo, halo), new Color(255, 206, 110, 0) * (0.55f * fade));
        // Rows of it from the bright front edge back to a rosy tail.
        var rows = new[] { (0f, new Color(255, 255, 244), 2), (-2f, new Color(255, 236, 160), 2), (-4f, new Color(255, 190, 110), 2), (-6f, new Color(244, 140, 130), 1) };
        foreach (var (back, col, size) in rows)
        {
            float w = wide + back * 0.5f;
            for (float s = -w; s <= w; s += 1)
            {
                float bend = s / w;
                float thin = 1 - bend * bend;
                if (thin < 0.12f && size > 1) continue;
                Px(sb, at + side * s + dir * (back * thin - 5 * bend * bend), size, col * (fade * (0.45f + 0.55f * thin)));
            }
        }
    }

    static void Px(SpriteBatch sb, Vector2 at, int size, Color c) =>
        sb.Fill(new Rectangle((int)MathF.Round(at.X) - size / 2, (int)MathF.Round(at.Y) - size / 2, size, size), c);

    /// <summary>Spells light the dark as they fly; fireballs light it up when they burst.</summary>
    void AddMagicLights(Lights lights, Vector2 cam)
    {
        foreach (var b in _bolts.Where(b => b.Spell != Spells.Arrow))
            lights.Add(b.Pos - cam - new Vector2(0, BoltLift), b.Spell == Spells.Fireball ? 46 : b.Spell == Spells.Dawn ? 58 : 26, BoltColor(b.Spell), 0.5f, BoltLift);
        foreach (var (at, t) in _blasts)
            lights.Add(at - cam - new Vector2(0, 6), 40 + 60 * (t / 0.4f), new Color(255, 160, 70), 0.8f * (1 - t / 0.4f));
    }

    void ClearMagic()
    {
        _bolts.Clear();
        _blasts.Clear();
        _cast = -1;
        _castStaff = null;
    }
}
