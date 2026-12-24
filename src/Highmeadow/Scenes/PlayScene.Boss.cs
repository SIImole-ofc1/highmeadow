using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Meeting a boss: the first time one wakes, the game stops for its entrance. It rises in a fury with the
/// screen reddening and shaking; then an old storybook opens with the farmer on one page and the boss on the
/// other (<see cref="VsCard"/>); then FIGHT!, and the fight music comes in for as long as the boss stands.
/// Also the hollow king's own business in the scene: the dust of his charge and the crash into a wall.
/// </summary>
public sealed partial class PlayScene
{
    readonly HashSet<Monster> _introduced = new();
    Monster? _introBoss;
    float _introT;
    /// <summary>0 to 1: how far the fight music has taken over from the ordinary music.</summary>
    float _bossMusic;

    /// <summary>
    /// When its entrance ends and the VS card comes in, when FIGHT! lands, and when it's all over. The boss gets up
    /// and does its show (see <see cref="Monster.StartShow"/>); with cutscenes on there's more of that: the
    /// camera closes in on it and it says its piece.
    /// </summary>
    float IntroAngry => _introSpeech ? 4.4f : 3.3f;
    float IntroFight => IntroAngry + VsCard.Fight;
    float IntroEnd => IntroAngry + VsCard.Over;
    bool _introSpeech;

    /// <summary>What each boss says as it rises.</summary>
    static string BossLine(Monster m) => m.Kind switch
    {
        MonsterKind.King => "Who dares wake the Hollow King? Kneel... or be broken!",
        MonsterKind.Golem => "STONE... WAKES. THIEF... CRUSHED.",
        _ => TitanLine(m.Kind),
    };

    /// <summary>The boss's face, in world pixels, for the close-up.</summary>
    static Vector2 BossFace(Monster m) => m.Pos - new Vector2(0, m is King ? 30 : m is Golem ? 26 : m.Height * 0.7f);

    Vector2 BossFocus(Monster m) => _introSpeech && _introT < IntroAngry + 0.3f
        ? Vector2.Lerp(_player.Pos, BossFace(m) + new Vector2(0, 18), 0.75f)
        : _player.Pos;

    /// <summary>How close the camera is on the boss: in over half a second, out as the VS card comes in.</summary>
    float BossZoom => !_introSpeech || _introBoss == null ? 1
        : _introT < IntroAngry ? 1 + 0.9f * EaseOut(_introT / 0.6f)
        : 1 + 0.9f * (1 - EaseOut((_introT - IntroAngry) / 0.3f));

    void SetBossZoom(Vector2 cam)
    {
        if (_mode != Mode.BossIntro || _introBoss is not { } m || BossZoom <= 1.001f) return;
        var at = (BossFace(m) - cam) * RoomZoom;
        WorldShader.CloseUp(BossZoom, at, at);
    }

    /// <summary>The boss that's up and near the farmer, if there is one.</summary>
    Monster? AwakeBoss() => AwakeBosses().FirstOrDefault();

    /// <summary>Every boss that's up and near the farmer.</summary>
    IEnumerable<Monster> AwakeBosses() =>
        _s.World.IsDungeon ? _monsters.Where(m => !m.Dead && m is IBoss { Awake: true } && Vector2.Distance(m.Pos, _player.Pos) < 300)
        // Out in the valley, the bosses called up with summoning items.
        : !_s.World.IsInterior ? _monsters.Where(m => !m.Dead && m.Summoned && m is IBoss { Awake: true } && Vector2.Distance(m.Pos, _player.Pos) < 360)
        : Enumerable.Empty<Monster>();

    void CheckBossIntro(Monster m)
    {
        if (m is not IBoss { Awake: true } boss || _mode != Mode.Playing || !_introduced.Add(m)) return;
        if (_net != null && m.Summoned && !_s.World.IsInterior)
        {
            // With friends the game can't stop for it: its roar and its words, and on with the fight.
            SfxAt(BossRoar(m), m.Pos, 0.8f, 0.03f);
            _hud.Notice($"{boss.Title}: \"{BossLine(m)}\"", 4.5f);
            _shake = Math.Max(_shake, 0.35f);
            // It does its show all the same before it comes at anybody.
            m.StartShow();
            return;
        }
        m.StartShow(!Settings.Current.BossIntros ? Monster.ShowTime : 99);
        if (!Settings.Current.BossIntros) return; // no card: the show, and then the fight
        _introBoss = m;
        _introT = 0;
        _introSpeech = Settings.Current.Cutscenes;
        _mode = Mode.BossIntro;
        _shake = Math.Max(_shake, 0.5f);
        // Its page is painted while it rises.
        VsCard.Prepare(MeetingWith(m), HighmeadowGame.ViewW, HighmeadowGame.ViewH);
    }

    /// <summary>For looks at the card: a boss's entrance from this long after the card came in.</summary>
    void DevVsCard(Monster m)
    {
        _introduced.Add(m);
        _introBoss = m;
        _introSpeech = false;
        _introT = IntroAngry + _g.Dev.VsAt;
        _mode = Mode.BossIntro;
        VsCard.Prepare(MeetingWith(m), HighmeadowGame.ViewW, HighmeadowGame.ViewH, now: true);
    }

    void UpdateBossIntro(float dt)
    {
        Idle(dt);
        float before = _introT;
        _introT += dt;
        if (_introBoss is { } b && _introT < IntroAngry)
        {
            // Only the boss moves: it gets up, and does its show. It doesn't fight yet.
            b.Update(dt, _s.World, _player.Pos, _ => false);
            if (b.Say != null) SfxAt(b.Say, b.Pos, 0.9f, 0.05f);
            BossShows(b);
            if (b.ShowAt <= 0) _shake = Math.Max(_shake, 0.18f);
            if (b.ShowAt <= 0 && _rng.NextDouble() < 0.25) Parts.Burst(b.Pos - new Vector2(_rng.Next(-14, 15), _rng.Next(0, 20)), Hex(0x8A8478), 2, 40, 30, 1);
        }
        if (before < IntroAngry && _introT >= IntroAngry) _introBoss?.EndShow();
        if (_introT < IntroAngry + 0.1f) VsCard.Warm();
        // The card's big moments, each with its sound and a jolt.
        bool At(float card) => before < IntroAngry + card && _introT >= IntroAngry + card;
        if (At(0)) Sfx("bookopen", 0.8f);
        if (At(VsCard.Names)) Sfx("quill", 0.55f);
        if (At(VsCard.SwordUp)) Sfx("swordraise", 0.7f);
        if (At(VsCard.BossLand))
        {
            Sfx("slam", 0.8f);
            _shake = Math.Max(_shake, 0.45f);
        }
        if (At(VsCard.Roar) && _introBoss != null) Sfx(BossRoar(_introBoss), 0.7f);
        if (At(VsCard.VsLand - 0.08f)) Sfx("vs", 0.9f);
        if (At(VsCard.VsLand)) _shake = Math.Max(_shake, 0.35f);
        if (before < IntroFight && _introT >= IntroFight)
        {
            Sfx("fight", 0.9f);
            Sfx("bookburn", 0.7f);
            _shake = Math.Max(_shake, 0.3f);
        }
        for (int i = 1; i < 6; i++)
            if (before < IntroFight + i * VsCard.LetterGap && _introT >= IntroFight + i * VsCard.LetterGap) _shake = Math.Max(_shake, 0.2f);
        // Past the fury it can be skipped; its speech can be cut short.
        bool press = In.Confirm || In.Cancel || In.InteractPressed;
        if (press && _introSpeech && _introT > 0.8f && _introT < IntroAngry) _introT = IntroAngry;
        else if (press && _introT > IntroAngry + 0.4f && _introT < IntroFight) _introT = IntroFight - 0.01f;
        if (_introT >= IntroEnd)
        {
            _mode = Mode.Playing;
            _introBoss = null;
            VsCard.Drop();
        }
    }

    /// <summary>A boss's words, typed out over the bottom bar in red and gold, with a tremor: at its entrance, and (slowly) at its end.</summary>
    /// <param name="k">Seconds since the camera went to it; the words begin at 0.5, and are gone <paramref name="until"/>.</param>
    void BossSays(SpriteBatch sb, Monster m, string line, int vw, int vh, int barH, float k, float until, bool slow = false)
    {
        if (k < 0.5f) return;
        int n = Math.Min(line.Length, (int)((k - 0.5f) * (slow ? Math.Max(20, line.Length / Math.Max(0.5f, until - 1.3f)) : 30)));
        float fade = Math.Min(1, (k - 0.5f) / 0.25f) * Math.Min(1, (until - k) / 0.2f + 0.2f);
        var f = Gfx.Font;
        string name = ((IBoss)m).Title.ToUpperInvariant();
        int w = Math.Min(vw - 24, 420), h = 20 + Math.Max(2, f.Wrap(line, Math.Min(vw - 24, 420) - 20).Count) * 10;
        var box = new Rectangle(vw / 2 - w / 2, vh - barH - h - 6, w, h);
        sb.Fill(box, Hex(0x1A0A0E) * (0.9f * fade));
        sb.Border(box, new Color(200, 40, 30) * fade);
        f.DrawShadowed(sb, name, new Vector2(box.X + 10, box.Y + 6), Hex(0xFF8A6A) * fade, Color.Black * fade);
        float jit = (_rng.Next(3) - 1) * 0.6f;
        var lines = f.Wrap(line[..n], w - 20);
        for (int i = 0; i < lines.Count; i++)
            f.DrawShadowed(sb, lines[i], new Vector2(box.X + 10 + jit, box.Y + 19 + i * 10), Hex(0xF2D488) * fade, Color.Black * fade);
    }

    static float EaseOut(float k) => 1 - (1 - Math.Clamp(k, 0, 1)) * (1 - Math.Clamp(k, 0, 1));

    void DrawBossIntro(SpriteBatch sb, int vw, int vh, float t)
    {
        if (_mode != Mode.BossIntro || _introBoss is not { } m) return;
        float k = _introT;

        // The fury: the screen pulses red.
        if (k < IntroAngry + 0.3f)
        {
            float a = Math.Min(1, k / 0.25f) * (k > IntroAngry ? 1 - (k - IntroAngry) / 0.3f : 1);
            float pulse = 0.6f + 0.4f * MathF.Sin(k * 16);
            // (Only faintly once it's up, so there's something to be seen of its show.)
            sb.Fill(new Rectangle(0, 0, vw, vh), new Color(140, 0, 0) * ((m.ShowAt > 0 ? 0.07f : 0.2f) * a * pulse));
        }
        // Black bars slide in top and bottom from the start, and make way for the book.
        float bars = Math.Min(EaseOut(k / 0.5f), 1 - EaseOut((k - IntroAngry) / 0.35f));
        int barH = (int)(vh * 0.12f * bars);
        sb.Fill(new Rectangle(0, 0, vw, barH), Color.Black);
        sb.Fill(new Rectangle(0, vh - barH, vw, barH), Color.Black);
        if (k < IntroAngry)
        {
            if (_introSpeech) BossSays(sb, m, BossLine(m), vw, vh, barH, k, IntroAngry);
            return;
        }

        // The card, then FIGHT!
        VsCard.Draw(sb, vw, vh, k - IntroAngry, _g.ViewTarget);
    }

    /// <summary>Who's on the card's two pages: the farmer with their best sword, the friends who are here, and the boss.</summary>
    VsCard.Meeting MeetingWith(Monster m)
    {
        var best = _s.Inventory.Slots.Where(st => st != null && ItemDb.Exists(st.Id) && ItemDb.Get(st.Id).Tool == ToolType.Sword)
            .Select(st => ItemDb.Get(st!.Id)).OrderByDescending(d => d.Damage).FirstOrDefault();
        var boss = (IBoss)m;
        string me = _net == null && !_g.Settings.SignedIn && _g.Settings.PlayerName is not { Length: > 0 } ? "You" : MyName;
        return new VsCard.Meeting(m.Kind, boss.Title, boss.Epithet, _s.Look, best?.Id, me, Math.Max(1, _s.Level), _s.Clock.Season)
        {
            Friends = _farmers.Values.Where(f => f.Ready && f.Placed && Here(f)).Select(f => (f.Look, f.Name))
                .Concat(Enumerable.Range(0, _g.Dev.VsFriends).Select(i => (Appearance.Random(new Random(40 + i)), new[] { "Ann", "Theo", "Mirabel" }[i % 3]))).ToList(),
        };
    }

    /// <summary>The boss music: in once the entrance is over, for as long as a boss stands near.</summary>
    float BossMusic(float dt, float duck)
    {
        bool fight = AwakeBoss() != null && _mode != Mode.BossIntro && _dead == null;
        // While a boss falls there's nothing to be heard but that, and then the horns.
        if (_fall is { } f && (f.Show.Of.Holds || f.Show.T < f.Show.BurstAt + 2.2f)) _bossMusic = 1;
        else _bossMusic = Math.Clamp(_bossMusic + (fight ? dt * 1.5f : -dt * 0.4f), 0, 1);
        if (fight) _g.Audio.Loop("bossfight", Math.Min(1, _g.Audio.MusicVolume * 1.3f) * (duck < 0.9f ? 0.5f : 1));
        return duck * (1 - _bossMusic);
    }

    /// <summary>The king's charge kicks up dust; running into a wall shakes the room and brings down grit.</summary>
    void KingMoves(King k)
    {
        if (k.Roared)
        {
            _shake = Math.Max(_shake, 0.45f);
            Parts.Smoke(k.Pos - new Vector2(0, 10), 1);
            _hud.Notice($"{k.Title} roars, and comes on faster!", 2.5f);
        }
        if (k.Crashed)
        {
            _shake = Math.Max(_shake, 0.55f);
            Parts.Burst(k.Pos + k.DashDir * 12 - new Vector2(0, 12), Hex(0x8A8478), 16, 80, 60, 2);
            Parts.Smoke(k.Pos + k.DashDir * 10, 1.5f);
            _hud.Notice($"{k.Title} crashes into the wall, dazed!", 2f);
        }
        if (k.Dashing && _rng.NextDouble() < 0.7) Parts.Dust(k.Pos, Hex(0x9A8C78), -MathF.Sign(k.DashDir.X));
        if (k.Bracing && _rng.NextDouble() < 0.35)
            Parts.Burst(k.Pos - new Vector2(_rng.Next(-12, 13), 10 + _rng.Next(30)), new Color(255, 60, 40), 1, 25, 40, 1);
    }

    /// <summary>
    /// For a look at the king: in the great hall of a castle. "king" has him bracing to charge, "kingsleep"
    /// slumped on his throne, "bossintro" catches his entrance at the VS, and "bossspeech" from its start (the close-up as he speaks).
    /// </summary>
    void DevKing(string how)
    {
        DevDungeon(BuildingKind.Castle, "hall");
        if (_monsters.OfType<King>().FirstOrDefault() is not { } k) return;
        _monsters.RemoveAll(m => m is not (King or Golem) && Vector2.Distance(m.Pos, k.Pos) < 200);
        if (how == "kingsleep") return;
        _player.PlaceAt((int)(k.Pos.X / 16) + 3, (int)(k.Pos.Y / 16) + 2, 2);
        SnapCamera();
        if (how is "bossintro" or "bossspeech")
        {
            k.WakeNow();
            if (how == "bossintro") { DevVsCard(k); return; }
            _introduced.Add(k);
            _introBoss = k;
            _introSpeech = true;
            _introT = 0;
            _mode = Mode.BossIntro;
            VsCard.Prepare(MeetingWith(k), HighmeadowGame.ViewW, HighmeadowGame.ViewH);
            return;
        }
        _introduced.Add(k);
        if (how == "kingswing") k.RaiseSword();
        else k.BraceNow();
        k.Hp = k.MaxHp * 3 / 5;
        ShowBossBar(k, 0.7f);
        if (how == "twobosses")
        {
            // A golem wakes beside him: two bosses, two bars.
            var g = new Golem(k.Pos + new Vector2(-70, 20), Monsters.MaxHp(MonsterKind.Golem, 1), 7, Monsters.GolemName(_s.World.BuildingId));
            g.WakeNow();
            g.Hp = g.MaxHp * 2 / 5;
            _monsters.Add(g);
            _introduced.Add(g);
            ShowBossBar(g, 0.55f);
        }
    }
}
