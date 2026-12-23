using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// What flies about while a boss shows off before its first fight (<see cref="Monster.StartShow"/>): jelly all over the
/// place, stones out of the floor, sparks off a sword, leaves, bones, snow. All of it is only for show.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Something wet that has hit the glass of the screen, on its way down it (a place from 0 to 1 across and down).</summary>
    struct OnGlass { public float X, Y, Speed, Life, Size; public Color Color; }
    readonly List<OnGlass> _onGlass = new();

    void ThrowAtGlass(int count, Color color)
    {
        for (int i = 0; i < count; i++)
            _onGlass.Add(new OnGlass
            {
                X = 0.08f + 0.84f * (float)_rng.NextDouble(), Y = 0.12f + 0.45f * (float)_rng.NextDouble(), Life = 2.6f, Size = 3 + _rng.Next(5),
                Color = Color.Lerp(color, Color.White, (float)_rng.NextDouble() * 0.15f),
            });
    }

    void UpdateOnGlass(float dt)
    {
        for (int i = _onGlass.Count - 1; i >= 0; i--)
        {
            var g = _onGlass[i];
            g.Life -= dt;
            // It sticks for a moment, then slides, faster and faster.
            if (g.Life < 2.2f) g.Speed += dt * (0.05f + g.Size * 0.012f);
            g.Y += g.Speed * dt;
            if (g.Life <= 0 || g.Y > 1.1f) _onGlass.RemoveAt(i);
            else _onGlass[i] = g;
        }
    }

    void DrawOnGlass(SpriteBatch sb, int vw, int vh)
    {
        foreach (var g in _onGlass)
        {
            float a = Math.Min(1, g.Life * 1.4f) * 0.88f;
            int x = (int)(g.X * vw), y = (int)(g.Y * vh), n = (int)g.Size;
            var dark = Color.Lerp(g.Color, Color.Black, 0.35f) * a;
            // The trail it leaves, the drop, and the light on it.
            int trail = Math.Min(26, (int)(g.Speed * 120));
            for (int d = 0; d < trail; d++) sb.Fill(new Rectangle(x - (d < trail / 2 ? 1 : 0), y - n / 2 - d, d < trail / 2 ? 3 : 1, 1), g.Color * (a * 0.45f * (1 - d / (float)trail)));
            for (int r = -n; r <= n; r++)
            {
                float k = r / (n + 0.5f);
                int w = (int)MathF.Round(MathF.Sqrt(1 - k * k) * n * (r < 0 ? 0.8f + 0.2f * (1 + k) : 1));
                sb.Fill(new Rectangle(x - w, y + r, w * 2 + 1, 1), r > n / 2 ? dark : g.Color * a);
            }
            sb.Fill(new Rectangle(x - n / 2, y - n / 2, Math.Max(1, n / 3), Math.Max(1, n / 3)), Color.White * (a * 0.85f));
        }
    }

    /// <summary>
    /// For a look at a boss's show: "bossshow:king" is its entrance from the start, wherever that boss lives, the close-up and all.
    /// "bossshow:king:plain" has it without the speech, "bossshow:king:off" without any card.
    /// </summary>
    void DevShow(string menu)
    {
        var parts = menu.Split(':');
        if (!Enum.TryParse<MonsterKind>(parts[1], true, out var kind) || !Monsters.IsBoss(kind)) return;
        if (kind == MonsterKind.King) DevKing("kingsleep");
        else if (kind == MonsterKind.Golem)
        {
            DevDungeon(BuildingKind.Castle, "hall");
            if (_monsters.OfType<King>().FirstOrDefault() is not { } seat) return;
            var at = seat.Pos;
            _monsters.Clear();
            _monsters.Add(new Golem(at + new Vector2(0, 24), Monsters.MaxHp(MonsterKind.Golem, 1), 7, Monsters.GolemName(_s.World.BuildingId)));
        }
        else if (Monsters.IsVaultBoss(kind)) DevBoss("bosssleep:" + parts[1]);
        else if (Summons.ForBoss(kind) is { } sd)
        {
            _monsters.Clear();
            _player.Dir = 3;
            RaiseCalled(sd, SummonSpot(_player.Pos) ?? _player.Pos + new Vector2(64, 0), null);
        }
        if (_monsters.FirstOrDefault(m => m.Kind == kind) is not { } boss) return;
        if (_s.World.IsInterior)
        {
            _player.PlaceAt((int)(boss.Pos.X / 16) + 4, (int)(boss.Pos.Y / 16) + 1, 2);
            SnapCamera();
        }
        if (boss is Golem g) g.WakeNow();
        if (boss is King k) k.WakeNow();
        if (boss is Titan t) t.WakeNow();
        string how = parts.Length > 2 ? parts[2] : "";
        if (how == "off") _g.Settings.BossIntros = false;
        _mode = Mode.Playing;
        CheckBossIntro(boss);
        _introSpeech = how == "" ;
    }

    /// <summary>
    /// The bot stands and watches a boss's entrance to the end, card and all: it has to show off, keep its place, and
    /// leave the farmer alone until it's over (and for a breath after that).
    /// </summary>
    IEnumerable<float> BotWatchShow(Monster boss)
    {
        var from = boss.Pos;
        int hp = _s.Health = _s.MaxHealth, thrown = 0;
        float shown = 0, moved = 0;
        bool card = _mode == Mode.BossIntro;
        for (float t = 0; t < 20 && (_mode == Mode.BossIntro || boss.Showing); t += 0.05f)
        {
            shown = Math.Max(shown, boss.ShowAt);
            moved = Math.Max(moved, Vector2.Distance(from, boss.Pos));
            thrown = Math.Max(thrown, _flying.Count);
            yield return 0.05f;
        }
        yield return 0.4f;
        BotCheck(_mode == Mode.Playing && shown > 1.4f && boss.Beats >= 2,
            $"{((IBoss)boss).Title} showed off for {shown:0.0} s{(card ? " before the VS card" : " with the card switched off")} ({boss.Beats} beats)");
        BotCheck(_s.Health >= hp && thrown == 0 && _flying.Count == 0 && moved < 3,
            $"and didn't touch the farmer until it was over (moved {moved:0} px, threw {thrown}, {_s.Health}/{hp} hearts)");
    }

    /// <summary>Called for every boss after each of its updates: the mess its show makes.</summary>
    void BossShows(Monster m)
    {
        if (!m.Showing || m.ShowAt <= 0) return;
        bool big = m.Beat == ShowBeat.Big, small = m.Beat == ShowBeat.Small;
        var feet = m.Pos + m.ShowOff;
        var mid = m.Center + m.ShowOff;
        var top = m.Pos + m.ShowOff - new Vector2(0, m.Height);
        var (main, bright) = m.Kind switch
        {
            MonsterKind.Golem => (Hex(0x8A8478), Hex(0x7CA05A)),
            MonsterKind.King => (Hex(0x9AA2B4), Hex(0xFFE9A8)),
            _ => ColoursOf(m.Kind),
        };
        bool Often(double chance) => _rng.NextDouble() < chance;
        Vector2 About(int wide, int up) => feet + new Vector2(_rng.Next(-wide, wide + 1), -_rng.Next(up + 1));
        void Jolt(float much) => _shake = Math.Max(_shake, much);
        var dust = _s.World.IsDungeon ? Hex(0xA8A094) : Hex(0xC8B48C);

        switch (m.Kind)
        {
            case MonsterKind.SlimeSovereign:
                // Jelly, everywhere: over the floor, the walls and the glass.
                if (big)
                {
                    Parts.Gobs(feet, main, 20, 120, 150, 5);
                    Parts.Burst(feet, Color.Lerp(main, Color.White, 0.35f), 14, 90, 40, 1);
                    ThrowAtGlass(3, main);
                    Jolt(0.3f);
                }
                else if (small) Parts.Gobs(feet, main, 5, 40, 60, 3);
                break;

            case MonsterKind.BogMonarch:
                if (big)
                {
                    Parts.Gobs(feet, Hex(0x5E6A34), 14, 100, 130, 4);
                    Parts.Splash(feet, 10);
                    Parts.Ring(feet, Hex(0x8A9460), 12, 60);
                    ThrowAtGlass(2, Hex(0x6E7A3C));
                    Jolt(0.35f);
                }
                break;

            case MonsterKind.PumpkinKing:
                if (big)
                {
                    Parts.Burst(feet, Hex(0xFFB040), 12, 80, 70, 2);
                    Parts.Gobs(feet, Hex(0xE07A1E), 8, 80, 110, 3);
                    Parts.Ring(feet, dust, 10, 50);
                    Jolt(0.3f);
                }
                if (Often(0.5)) Parts.Ember(top + new Vector2(_rng.Next(-8, 9), 8));
                break;

            case MonsterKind.Golem or MonsterKind.IronGolem:
            {
                // Its fists on the floor: stones jump out, a ring of dust runs off, and grass and petals (or sparks) fly.
                if (!big) break;
                bool iron = m.Kind == MonsterKind.IronGolem;
                var fists = m.Pos + new Vector2(m.Eyes.X < m.Pos.X ? -14 : 14, 0);
                Parts.Pebbles(fists, _s.World.IsDungeon ? Hex(0x8A8478) : Hex(0x7A6A54), 14, 90, 120);
                Parts.Ring(fists, dust, 16, 85);
                Parts.Smoke(fists, 0.8f);
                if (iron)
                {
                    Parts.Burst(fists, Hex(0xFFD27A), 14, 110, 90, 1);
                    Parts.Gobs(fists, Hex(0xFF7A1E), 8, 80, 110, 2.5f);
                }
                else
                {
                    Parts.Splinters(mid, Hex(0x9ACB62), Hex(0x4E7A34), 8, 50, 50);
                    Parts.Burst(mid, Hex(0xF48FB4), 4, 50, 40, 1);
                }
                Jolt(0.45f);
                break;
            }

            case MonsterKind.King:
                if (small && m.ShowAt < 0.95f)
                {
                    // The point grinding out of the stones.
                    var hole = m.Pos + new Vector2(m.Eyes.X < m.Pos.X ? -11 : 11, 0);
                    Parts.Pebbles(hole, Hex(0x8A8478), 8, 50, 80);
                    Parts.Burst(hole, Hex(0xFFE08A), 12, 70, 90, 1);
                    Jolt(0.2f);
                }
                else if (big)
                {
                    Parts.Burst(top - new Vector2(0, 8), bright, 14, 60, 30, 1);
                    Parts.Ring(feet, dust, 14, 70);
                    Jolt(0.25f);
                }
                else if (small) Parts.Dust(feet, dust, m.Eyes.X < m.Pos.X ? -1 : 1);
                break;

            case MonsterKind.ClockworkKnight:
                if (small) Parts.Burst(mid, Hex(0xFFE08A), 5, 50, 40, 1);
                if (big)
                {
                    Parts.Burst(top, Hex(0xBFF4FF), 14, 60, 30, 1);
                    Parts.Sparkle(top - new Vector2(0, 4), Color.White, 4);
                    Jolt(0.2f);
                }
                break;

            case MonsterKind.BoneColossus:
                if (big)
                {
                    Parts.Pebbles(feet, main, 14, 80, 120);
                    Parts.Burst(mid, bright, 8, 50, 30, 1);
                    Parts.Ring(feet, dust, 14, 75);
                    Jolt(0.4f);
                }
                break;

            case MonsterKind.Yeti:
                if (big)
                {
                    Parts.Burst(feet, Color.White, 16, 90, 90, 2);
                    Parts.Ring(feet, Hex(0xE8F2FC), 14, 75);
                    Jolt(0.38f);
                }
                if (Often(0.6)) Parts.Leaves(About(60, 60), Color.White, 1);
                break;

            case MonsterKind.ElderTreant:
                if (big)
                {
                    Parts.Crumbs(feet, Hex(0x6A4E34), 12);
                    Parts.Splinters(feet, Hex(0xB08A5A), Hex(0x6A4E34), 8, 70, 90);
                    Parts.Ring(feet, dust, 14, 70);
                    Jolt(0.42f);
                }
                if (big || Often(0.25)) Parts.Leaves(top + new Vector2(0, 16), Often(0.5) ? Hex(0x92C258) : Hex(0x5CA83A), big ? 12 : 1);
                break;

            case MonsterKind.MushroomMatriarch:
                if (big)
                {
                    for (int i = 0; i < 9; i++) Parts.Smoke(About(26, 34), 0.8f, i % 2 == 0 ? Hex(0xC8FF8A) : Hex(0xC79AF0));
                    Parts.Sparkle(mid, bright, 8);
                    Jolt(0.2f);
                }
                break;

            case MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother:
                if (small) Parts.Crumbs(feet + new Vector2(_rng.Next(-22, 23), 0), dust, 4);
                if (!big) break;
                Jolt(0.25f);
                Parts.Ring(feet, dust, 12, 60);
                if (m.Kind == MonsterKind.FrostWidow)
                {
                    Parts.Pebbles(mid, Hex(0xBFF2FF), 14, 90, 110);
                    Parts.Sparkle(mid, Color.White, 6);
                }
                else if (m.Kind == MonsterKind.VenomMother)
                {
                    Parts.Gobs(feet, Hex(0x9AE04A), 12, 90, 120, 3, 16);
                    ThrowAtGlass(1, Hex(0x9AE04A));
                }
                else Parts.Splinters(mid, Color.White, Hex(0xC8C8D8), 16, 90, 130);
                break;

            case MonsterKind.AmberScorpion:
                if (small) Parts.Crumbs(feet + new Vector2(_rng.Next(-22, 23), 0), dust, 4);
                if (big)
                {
                    Parts.Gobs(feet, Hex(0xF0B840), 8, 80, 110, 3, 16);
                    Parts.Sparkle(top, bright, 6);
                    Parts.Ring(feet, dust, 12, 60);
                    Jolt(0.25f);
                }
                break;

            case MonsterKind.DireAlpha:
                if (big)
                {
                    // A howl that brings the dust down.
                    Jolt(0.4f);
                    Parts.Ring(feet, dust, 18, 95);
                    for (int i = 0; i < 12; i++) Parts.Dust(About(90, 80), dust, 0);
                }
                if (small) Parts.Dust(feet + new Vector2(0, 2), dust, m.Eyes.X < m.Pos.X ? 1 : -1);
                break;

            case MonsterKind.ShadowStag:
                if (big) Jolt(0.35f);
                if (small)
                {
                    Parts.Crumbs(feet, dust, 6);
                    Parts.Dust(feet, dust, m.Eyes.X < m.Pos.X ? 1 : -1);
                }
                if (Often(0.6)) Parts.Sparkle(top + new Vector2(_rng.Next(-16, 17), _rng.Next(-4, 10)), bright, 1);
                break;

            case MonsterKind.CrystalBasilisk:
                if (big || Often(0.45)) Parts.Sparkle(About(24, 24), Often(0.5) ? bright : Color.White, big ? 8 : 1);
                if (small) Parts.Pebbles(mid, main, 9, 70, 100);
                if (big) Jolt(0.3f);
                break;

            case MonsterKind.MagmaSalamander:
            {
                // A fountain of fire out of its open mouth.
                var mouth = m.Eyes;
                if (m.ShowAt % 2.2f < 1.36f)
                {
                    for (int i = 0; i < 2; i++) Parts.Ember(mouth + new Vector2(_rng.Next(-3, 4), -_rng.Next(26)));
                    if (Often(0.3)) Parts.Gobs(new Vector2(mouth.X, feet.Y), Hex(0xFF7A1E), 1, 50, 130, 2, feet.Y - mouth.Y);
                }
                if (big) Jolt(0.3f);
                break;
            }

            case MonsterKind.WraithLord:
                if (Often(0.6)) Parts.Mote(About(20, 6), bright, rising: true);
                if (big)
                {
                    for (int i = 0; i < 6; i++) Parts.Smoke(About(18, 40), 0.7f, Hex(0x8A7AD8));
                    Parts.Burst(mid, bright, 12, 60, 10, 1);
                }
                break;

            case MonsterKind.ScarecrowBaron:
                if (big) Parts.Leaves(mid, Hex(0xE8C25A), 14);
                // Where it comes apart, crows.
                if (m.ShowAt % 1.6f is > 0.5f and < 1.0f)
                    for (int i = 0; i < 2; i++) Parts.Splinters(About(18, 44), Hex(0x3A3444), Hex(0x18141E), 1, 110, 120);
                break;

            case MonsterKind.HiveEmpress:
                if (Often(0.8)) Parts.Sparkle(mid + new Vector2(_rng.Next(-10, 11), _rng.Next(-8, 9)), Often(0.4) ? Hex(0x2A2020) : bright, 1);
                break;

            case MonsterKind.MoonMoth:
                if (Often(0.8)) Parts.Mote(mid - new Vector2(_rng.Next(-14, 15), -34), Often(0.5) ? bright : main, rising: false);
                break;

            case MonsterKind.StormRoc:
                if (small) Parts.Ring(feet, dust, 12, 80);
                if (big)
                {
                    Parts.Burst(mid, bright, 20, 130, 60, 1);
                    Parts.Leaves(mid, Hex(0xC8D8F8), 8);
                    Jolt(0.4f);
                }
                break;

            case MonsterKind.MoleTyrant:
                Parts.Crumbs(feet + new Vector2(m.Eyes.X < m.Pos.X ? -16 : 16, 0), Hex(0x6A4E34), m.Beat != ShowBeat.None ? 7 : 0);
                if (big)
                {
                    Parts.Pebbles(feet, Hex(0x7A6A54), 6, 100, 140);
                    Parts.Dust(feet, dust, m.Eyes.X < m.Pos.X ? 1 : -1);
                    Jolt(0.2f);
                }
                break;

            default:
            {
                // The archmage: sparks run round the head of the staff, wider and wider, and burst.
                float t = m.ShowAt % 1.5f, r = 4 + t * 16;
                var staff = m.Pos + new Vector2(m.Eyes.X < m.Pos.X ? -13 : 13, -46);
                for (int i = 0; i < 2 && t < 1.05f; i++)
                {
                    float a = m.ShowAt * 9 + i * MathF.PI;
                    Parts.Sparkle(staff + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.6f), i == 0 ? bright : Hex(0x9AE8FF), 1);
                }
                if (big)
                {
                    Parts.Burst(staff, bright, 18, 100, 40, 1);
                    Jolt(0.25f);
                }
                break;
            }
        }
    }
}
