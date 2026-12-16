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
/// screen reddening and shaking; then the farmer and the boss face each other across a red slash with a
/// great VS between them; then FIGHT!, and the fight music comes in for as long as the boss stands.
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
    /// When the fury ends and the VS card comes in, when FIGHT! lands, and when it's all over. With
    /// cutscenes on, the fury is longer: the camera closes in on the boss and it says its piece.
    /// </summary>
    float IntroAngry => _introSpeech ? 3.1f : 1.3f;
    float IntroFight => IntroAngry + 2.4f;
    float IntroEnd => IntroAngry + 3.5f;
    bool _introSpeech;

    /// <summary>What each boss says as it rises.</summary>
    static string BossLine(Monster m) => m is King
        ? "Who dares wake the Hollow King? Kneel... or be broken!"
        : "STONE... WAKES. THIEF... CRUSHED.";

    /// <summary>The boss's face, in world pixels, for the close-up.</summary>
    static Vector2 BossFace(Monster m) => m.Pos - new Vector2(0, m is King ? 30 : 26);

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
        WorldShader.CutZoom = BossZoom;
        WorldShader.CutFocus = (BossFace(m) - cam) * RoomZoom;
    }

    /// <summary>The boss that's up and near the farmer, if there is one.</summary>
    Monster? AwakeBoss() => AwakeBosses().FirstOrDefault();

    /// <summary>Every boss that's up and near the farmer.</summary>
    IEnumerable<Monster> AwakeBosses() =>
        _s.World.IsDungeon ? _monsters.Where(m => !m.Dead && m is IBoss { Awake: true } && Vector2.Distance(m.Pos, _player.Pos) < 300) : Enumerable.Empty<Monster>();

    void CheckBossIntro(Monster m)
    {
        if (m is not IBoss { Awake: true } || _mode != Mode.Playing || !_introduced.Add(m)) return;
        if (!Settings.Current.BossIntros) return; // straight into the fight
        _introBoss = m;
        _introT = 0;
        _introSpeech = Settings.Current.Cutscenes;
        _mode = Mode.BossIntro;
        _shake = Math.Max(_shake, 0.5f);
    }

    void UpdateBossIntro(float dt)
    {
        Idle(dt);
        float before = _introT;
        _introT += dt;
        if (_introBoss is { } b && _introT < IntroAngry)
        {
            // Only the boss moves: rising, roaring, shaking the room.
            b.Update(dt, _s.World, _player.Pos, _ => false);
            if (b.Say != null) SfxAt(b.Say, b.Pos, 0.9f, 0.05f);
            _shake = Math.Max(_shake, 0.18f);
            if (_rng.NextDouble() < 0.25) Parts.Burst(b.Pos - new Vector2(_rng.Next(-14, 15), _rng.Next(0, 20)), Hex(0x8A8478), 2, 40, 30, 1);
        }
        if (before < IntroAngry && _introT >= IntroAngry) Sfx("vs", 0.9f);
        if (before < IntroFight && _introT >= IntroFight)
        {
            Sfx("fight", 0.9f);
            _shake = Math.Max(_shake, 0.3f);
        }
        // Past the fury it can be skipped; its speech can be cut short.
        bool press = In.Confirm || In.Cancel || In.InteractPressed;
        if (press && _introSpeech && _introT > 0.8f && _introT < IntroAngry) _introT = IntroAngry;
        else if (press && _introT > IntroAngry + 0.4f && _introT < IntroFight) _introT = IntroFight - 0.01f;
        if (_introT >= IntroEnd)
        {
            _mode = Mode.Playing;
            _introBoss = null;
        }
    }

    /// <summary>The boss's words, typed out over the bottom bar in red and gold, with a tremor.</summary>
    void DrawBossSpeech(SpriteBatch sb, Monster m, int vw, int vh, int barH, float k)
    {
        if (k < 0.5f) return;
        string line = BossLine(m);
        int n = Math.Min(line.Length, (int)((k - 0.5f) * 30));
        float fade = Math.Min(1, (k - 0.5f) / 0.25f) * Math.Min(1, (IntroAngry - k) / 0.2f + 0.2f);
        var f = Gfx.Font;
        string name = ((IBoss)m).Title.ToUpperInvariant();
        int w = Math.Min(vw - 24, 420), h = 40;
        var box = new Rectangle(vw / 2 - w / 2, vh - barH - h - 6, w, h);
        sb.Fill(box, Hex(0x1A0A0E) * (0.9f * fade));
        sb.Border(box, new Color(200, 40, 30) * fade);
        f.DrawShadowed(sb, name, new Vector2(box.X + 10, box.Y + 6), Hex(0xFF8A6A) * fade, Color.Black * fade);
        float jit = (_rng.Next(3) - 1) * 0.6f;
        var lines = f.Wrap(line[..n], w - 20);
        for (int i = 0; i < lines.Count && i < 2; i++)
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
            sb.Fill(new Rectangle(0, 0, vw, vh), new Color(140, 0, 0) * (0.22f * a * pulse));
        }
        // Black bars slide in top and bottom from the start, and out again at the end.
        float bars = Math.Min(EaseOut(k / 0.5f), EaseOut((IntroEnd - k) / 0.4f));
        int barH = (int)(vh * 0.12f * bars);
        sb.Fill(new Rectangle(0, 0, vw, barH), Color.Black);
        sb.Fill(new Rectangle(0, vh - barH, vw, barH), Color.Black);
        if (k < IntroAngry)
        {
            if (_introSpeech) DrawBossSpeech(sb, m, vw, vh, barH, k);
            return;
        }

        // The card: in fast, held, and out as FIGHT! lands.
        float cin = EaseOut((k - IntroAngry) / 0.3f), cout = EaseOut((IntroFight + 0.25f - k) / 0.25f);
        float card = Math.Min(cin, cout);
        if (card > 0)
        {
            sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * (0.55f * card));
            int bandH = Math.Min(150, vh - 60), top = vh / 2 - bandH / 2;
            float slide = (1 - cin) * vw * 0.6f + (1 - cout) * vw * 0.6f;
            float grow = EaseOut((k - IntroAngry - 0.15f) / 0.35f);
            // Two panels split by a slanted line: the farmer's in blue on the left, the boss's in red on the right.
            for (int y = 0; y < bandH; y += 2)
            {
                int edge = vw / 2 + (int)((bandH / 2 - y) * 0.35f);
                sb.Fill(new Rectangle(-(int)slide, top + y, edge, 2), Hex(0x18203A) * card);
                sb.Fill(new Rectangle(edge + (int)slide, top + y, vw - edge, 2), Hex(0x3A0E16) * card);
                // The red slash, growing out from the middle.
                if (MathF.Abs(y - bandH / 2) <= grow * bandH / 2)
                {
                    sb.Fill(new Rectangle(edge - 3, top + y, 7, 2), new Color(255, 40, 30) * (0.35f * card));
                    sb.Fill(new Rectangle(edge - 1, top + y, 3, 2), new Color(255, 70, 50) * card);
                }
            }
            sb.Fill(new Rectangle(0, top - 2, vw, 2), new Color(200, 30, 30) * (card * grow));
            sb.Fill(new Rectangle(0, top + bandH, vw, 2), new Color(200, 30, 30) * (card * grow));

            // The farmer, facing out, and the boss, turned towards them.
            const int fs = 3;
            var src = Sprites.FarmerFrame(0, 0);
            var fat = new Vector2(vw / 4 - Sprites.FarmerW * fs / 2 - slide, vh / 2 - Sprites.FarmerH * fs / 2 - 6);
            sb.Draw(Sprites.FarmerSheet(_s.Look), fat + new Vector2(3, 3), src, Color.Black * (0.6f * card), 0, Vector2.Zero, fs, SpriteEffects.None, 0);
            sb.Draw(Sprites.FarmerSheet(_s.Look), fat, src, Color.White * card, 0, Vector2.Zero, fs, SpriteEffects.None, 0);
            var (sheet, w, h, frame) = m is King ? (Sprites.King, Sprites.KingW, Sprites.KingH, Sprites.KingWindup) : (Sprites.Golem, Sprites.GolemW, Sprites.GolemH, Sprites.GolemWindup);
            int bs = Math.Max(1, (int)MathF.Floor((bandH - 10) / (float)h));
            var bat = new Vector2(vw * 3 / 4 - w * bs / 2 + slide, top + bandH - h * bs - 4);
            var bsrc = new Rectangle(frame * w, 0, w, h);
            float rage = 0.5f + 0.5f * MathF.Sin(t * 10);
            sb.Draw(sheet, bat + new Vector2(-3, 3), bsrc, Color.Black * (0.6f * card), 0, Vector2.Zero, bs, SpriteEffects.FlipHorizontally, 0);
            sb.Draw(sheet, bat, bsrc, Color.White * card, 0, Vector2.Zero, bs, SpriteEffects.FlipHorizontally, 0);
            sb.Draw(sheet, bat, bsrc, new Color(255, 30, 20, 0) * (0.25f * rage * card), 0, Vector2.Zero, bs, SpriteEffects.FlipHorizontally, 0);

            // Names along the bottom of each panel.
            var boss = (IBoss)m;
            var f = Gfx.Font;
            string you = "YOU";
            f.DrawShadowed(sb, you, new Vector2(vw / 4 - f.Measure(you) - slide + f.Measure(you) / 2, top + bandH - 12), Hex(0xBFD4FF) * card, Color.Black * card);
            string them = boss.Title.ToUpperInvariant();
            int ts = f.Measure(them) * 2 <= vw / 2 - 16 ? 2 : 1;
            var tat = new Vector2(vw * 3 / 4 - f.Measure(them) * ts / 2 + slide, top + 6);
            f.Draw(sb, them, tat + new Vector2(0, ts), Color.Black * card, ts);
            f.Draw(sb, them, tat, Hex(0xFF8A6A) * card, ts);
            string ep = boss.Epithet;
            f.DrawShadowed(sb, ep, new Vector2(vw * 3 / 4 - f.Measure(ep) / 2 + slide, tat.Y + 9 * ts + 2), Hex(0xF2D488) * card, Color.Black * card);

            // VS, punched in big and settling.
            float vk = k - IntroAngry - 0.3f;
            if (vk > 0)
            {
                int vs = vk < 0.05f ? 9 : vk < 0.1f ? 7 : vk < 0.15f ? 6 : 5;
                const string text = "VS";
                var at = new Vector2(vw / 2 - f.Measure(text) * vs / 2, vh / 2 - 4 * vs);
                float jit = vk < 0.2f ? (_rng.Next(3) - 1) * 2 : 0;
                f.Draw(sb, text, at + new Vector2(vs, vs), Color.Black * card, vs);
                f.Draw(sb, text, at + new Vector2(jit - 2, 0), new Color(255, 40, 30) * (0.7f * card), vs);
                f.Draw(sb, text, at + new Vector2(jit, 0), Hex(0xFFF3D6) * card, vs);
            }
        }

        // FIGHT!
        if (k >= IntroFight)
        {
            float fk = k - IntroFight, fa = Math.Clamp((IntroEnd - k) / 0.4f, 0, 1);
            if (fk < 0.08f) sb.Fill(new Rectangle(0, 0, vw, vh), Color.White * (0.5f * (1 - fk / 0.08f)));
            int fs = fk < 0.05f ? 10 : fk < 0.1f ? 8 : 6;
            const string text = "FIGHT!";
            var f = Gfx.Font;
            if (f.Measure(text) * fs > vw - 20) fs = Math.Max(2, (vw - 20) / f.Measure(text));
            var at = new Vector2(vw / 2 - f.Measure(text) * fs / 2, vh / 2 - 4 * fs);
            f.Draw(sb, text, at + new Vector2(fs / 2, fs / 2 + 1), Color.Black * fa, fs);
            f.Draw(sb, text, at + new Vector2(-2, 0), new Color(200, 20, 20) * fa, fs);
            f.Draw(sb, text, at, Hex(0xFFD86A) * fa, fs);
        }
    }

    /// <summary>The boss music: in once the entrance is over, for as long as a boss stands near.</summary>
    float BossMusic(float dt, float duck)
    {
        bool fight = AwakeBoss() != null && _mode != Mode.BossIntro && _dead == null;
        _bossMusic = Math.Clamp(_bossMusic + (fight ? dt * 1.5f : -dt * 0.4f), 0, 1);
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
            _introduced.Add(k);
            _introBoss = k;
            _introSpeech = how == "bossspeech";
            _introT = _introSpeech ? 0 : IntroAngry + 1.2f;
            _mode = Mode.BossIntro;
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
