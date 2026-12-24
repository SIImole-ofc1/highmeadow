using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Beating a boss. Its last moment is a show of its own (<see cref="VictoryShow"/>): the world stands still in ink, light
/// breaks out of the boss, it bursts, and the colours come back. After a good fight the game goes straight on, with a
/// ribbon and a tag to tell of it; a hard one is held still for: the camera goes to the boss, the hardest say something
/// at the end, VICTORY stands in gold, and the storybook of the entrance opens once more for its last page.
/// With friends nothing is held up: everybody sees it, and goes on.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>How the fight with one boss has gone so far.</summary>
    sealed class FightNote { public float T; public int Lost, Low = int.MaxValue; }

    readonly Dictionary<Monster, FightNote> _fights = new();

    /// <summary>A piece of a boss that has burst.</summary>
    sealed class Shred
    {
        public required Sprite Sheet;
        public Rectangle Src;
        public SpriteEffects Flip;
        public Vector2 Pos, Vel;
        public float Z, VZ, Angle, Spin, Size, Life, T;
        public Color Glow;
    }

    readonly List<Shred> _shreds = new();

    sealed class Fall
    {
        public required Monster Boss;
        public required World World;
        public required VictoryShow Show;
        public required Action Burst;
        public string? Groan, Last, After;
        /// <summary>The middle of the boss, where it stands, how tall it is, and the way the last blow went.</summary>
        public Vector2 Mid, Feet, From;
        public float Tall;
        /// <summary>It has burst.</summary>
        public bool Gone;
        /// <summary>What it leaves: handed over when it bursts, or once the book is shut.</summary>
        public readonly List<GameEvent> Loot = new();
        /// <summary>How far VICTORY has made way for the book, seconds on the book's last page (-1: not open yet), and how far it's shut.</summary>
        public float Leaving, PageT = -1, Shut;
    }

    Fall? _fall;
    /// <summary>For the self-play, which has fifty bosses to beat: no shows but where they're what's being checked.</summary>
    bool _noFalls;
    /// <summary>A breath after a boss's fall in which nothing hurts the farmer.</summary>
    float _spared;
    /// <summary>Seconds the world has fallen behind in slow motion, so that grass and water don't run on.</summary>
    float _timeLost;
    /// <summary>How dark it is where the farmer is: what counts as black in a drawing of it.</summary>
    float _sceneDark;
    /// <summary>For looks at it: this size whatever the fight was like, this many seconds on, and as it is with friends.</summary>
    int _devFallSize;
    float _devAhead;
    bool _devFallFriends;

    // ───────────────────────── The fight ─────────────────────────

    /// <summary>Keeps the record of every fight that's on.</summary>
    void UpdateFights(float dt)
    {
        foreach (var m in AwakeBosses())
        {
            if (!_fights.TryGetValue(m, out var n))
            {
                _fights[m] = n = new FightNote();
                VictoryShow.Ahead();
            }
            n.T += dt;
            n.Low = Math.Min(n.Low, _s.Health);
        }
        if (_fights.Count > 0 && _fights.Keys.FirstOrDefault(m => m.Gone) is { } over) _fights.Remove(over);
    }

    /// <summary>The farmer lost this much health; the bosses that are up get the credit.</summary>
    void NoteHurt(int lost)
    {
        if (lost <= 0) return;
        foreach (var m in AwakeBosses())
            if (_fights.TryGetValue(m, out var n)) (n.Lost, n.Low) = (n.Lost + lost, Math.Min(n.Low, _s.Health));
        if (_s.Health <= 0) _fights.Clear();   // beaten: next time is a new fight
    }

    /// <summary>What the hardest of them say at the very end.</summary>
    static string? LastWords(MonsterKind kind) => kind switch
    {
        MonsterKind.King => "At last... the crown... is so... heavy.",
        MonsterKind.Golem => "STONE... SLEEPS.",
        MonsterKind.IronGolem => "FIRE... OUT. IRON... COLD.",
        MonsterKind.BroodQueen => "My children... will remember... your step...",
        MonsterKind.FrostWidow => "So this... is... spring...",
        MonsterKind.VenomMother => "Bitter... you taste... so bitter...",
        MonsterKind.BoneColossus => "A hundred... of us... and you... just one...",
        MonsterKind.SlimeSovereign => "Blub... my crown... my lovely crown...",
        MonsterKind.WraithLord => "Ahh... the door... it was open... all along...",
        MonsterKind.DireAlpha => "Arrr-ooo... run on... my pack... run on...",
        MonsterKind.Archmage => "Impossible! I had... one more... page...",
        MonsterKind.PumpkinKing => "Hee... hee... who blew... out my light...",
        MonsterKind.ScarecrowBaron => "Caw... the crows... were right... about you...",
        MonsterKind.ElderTreant => "Plant... an acorn... for me... little one...",
        MonsterKind.HiveEmpress => "Bzz... tell the bees... tell the bees...",
        MonsterKind.MoleTyrant => "*sniff*... dig me... a deep one...",
        MonsterKind.BogMonarch => "Rrrib... bit... that was... no fly...",
        MonsterKind.StormRoc => "Skree... the sky... so far up...",
        MonsterKind.MagmaSalamander => "Hsss... cold... so this is... cold...",
        MonsterKind.Yeti => "Hrrr... good fight... little one... warm...",
        MonsterKind.MushroomMatriarch => "Oh dear... tuck me... in... dearie...",
        MonsterKind.ClockworkKnight => "*tick*... WELL... FOUGHT... *tick*...",
        MonsterKind.MoonMoth => "The light... it is... so near now...",
        MonsterKind.CrystalBasilisk => "I looked... too long... into your eyes...",
        MonsterKind.ShadowStag => "Dusk... is yours... now. Keep it... well...",
        MonsterKind.AmberScorpion => "Click... back to sleep... click...",
        _ => null,
    };

    // ───────────────────────── The fall ─────────────────────────

    /// <summary>A friend's last blow is a show here too, if it's near enough to be seen.</summary>
    bool ShowsFall(Monster m) =>
        Settings.Current.BossVictories && !_noFalls && _fall == null && _dead == null && !_fainted && _mode is Mode.Playing or Mode.Chat
        && (!_quietKill || !_s.World.IsInterior && Vector2.Distance(m.Pos, _player.Pos) < 420);

    /// <summary>A boss has had its last blow.</summary>
    /// <param name="words">What became of it; <paramref name="after"/>: something more to know, later.</param>
    /// <param name="groan">The sound of its fall.</param>
    /// <param name="burst">What flies off it when it goes.</param>
    void BossFalls(Monster m, string words, string? after, Color main, Color bright, string? groan, Action burst)
    {
        if (!ShowsFall(m))
        {
            if (groan != null) Sfx(groan, 1f, 0.03f);
            burst();
            _shake = Math.Max(_shake, 0.5f);
            _hitStop = Math.Max(_hitStop, 0.15f);
            _hud.Notice(after == null ? words : $"{words} {after}", after == null ? 4 : 5);
            return;
        }
        var boss = (IBoss)m;
        var note = _fights.GetValueOrDefault(m) ?? new FightNote();
        // (Down in a ruin everybody has bosses of their own.)
        int friends = _s.World.IsDungeon ? 0 : _farmers.Values.Count(f => f.Ready && f.Placed && Here(f) && Vector2.Distance(new Vector2(f.State.X, f.State.Y), m.Pos) < 420);
        var fight = new FightRecord(note.T, m.Struck, note.Lost, Math.Min(note.Low, _s.Health), friends);
        int before = _s.Counter("beast:" + m.Kind.ToString().ToLowerInvariant());
        int size = Victories.Size(m.Kind, _s.Rules.Difficulty, _quietKill ? Math.Max(1, before) : before, fight, _s.MaxHealth);
        if (_devFallSize > 0) size = _devFallSize;
        // The game stands still for a great one, but not with friends about, or with another boss still on the farmer's heels.
        bool holds = size >= Victories.Great && _mode == Mode.Playing && (_net == null || _s.World.IsDungeon) && AwakeBoss() == null && !_devFallFriends;
        string? last = holds && size >= Victories.Legend && Settings.Current.Cutscenes ? LastWords(m.Kind) : null;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        var tale = new FallTale(size, holds, last != null, main, bright, boss.Title, boss.Epithet, words, Victories.Verdict(fight, size, _s.MaxHealth), Victories.Tale(fight));
        _levelUp.Cut();
        m.Held = true;
        m.BlazeColor = Color.Lerp(bright, Hex(0xFFF3C8), 0.4f);
        _fall = new Fall
        {
            Boss = m, World = _s.World, Show = new VictoryShow(tale, vw, vh), Burst = burst, Groan = groan, Last = last, After = after,
            Mid = m.Center, Feet = m.Pos, From = m.Pos - _player.Pos, Tall = m.Height * m.Size,
        };
        if (holds)
        {
            _mode = Mode.BossFall;
            StopFishing();
            var c = _s.Clock;
            VsCard.PrepareLast(MeetingWith(m) with { End = new VsCard.Ending(tale.Tale, $"beaten, {c.Season} {c.Day}, year {c.Year}", tale.Verdict, size >= Victories.Legend) }, vw, vh, now: _g.Dev.IsShot);
        }
        Sfx("lastblow", 1f);
        _shake = Math.Max(_shake, 0.12f + 0.08f * size);
    }

    /// <summary>What the farmer got for it waits for the right moment.</summary>
    void HoldLoot(Monster m, int from)
    {
        if (_fall is not { } f || f.Boss != m || f.Gone || _ev.Count <= from) return;
        f.Loot.AddRange(_ev.Skip(from));
        _ev.RemoveRange(from, _ev.Count - from);
    }

    void GiveLoot(Fall f, bool levels)
    {
        // (A new level has a ribbon of its own: that waits until this one's gone.)
        var now = f.Loot.Where(e => levels || e.Kind != Fx.LevelUp).ToList();
        if (now.Count == 0) return;
        f.Loot.RemoveAll(now.Contains);
        _eventOrigin = f.Feet - new Vector2(0, 6);
        _ev.AddRange(now);
        HandleEvents();
    }

    /// <summary>Moves a boss's fall on, in real time. Gives back how much of that time the rest of the world gets.</summary>
    float UpdateFall(float dt)
    {
        _spared = Math.Max(0, _spared - dt);
        if (_fall is not { } f) return dt;
        var show = f.Show;
        // Behind a page that stops the game, it stops too.
        if (_mode is Mode.Pause or Mode.Controls or Mode.Settings or Mode.Achievements or Mode.Skills or Mode.Summary) return dt;
        // Something else took over (a door, the night's end): that's the end of it.
        if (show.Of.Holds && _mode != Mode.BossFall || !f.Gone && _s.World != f.World || _dead != null)
        {
            EndFall();
            return dt;
        }
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        if (show.Of.Holds) SkipFall(f);
        float before = show.T;
        show.Update(dt, vw, vh);
        float t = show.T;
        bool At(float when) => before < when && t >= when;

        if (At(show.Freeze + 0.02f) && f.Groan != null) Sfx(f.Groan, 0.9f, 0.03f);
        for (int i = 0; i < show.Cracks; i++)
        {
            if (!At(show.CrackAt(i))) continue;
            _g.Audio.PlayAt("bosscrack", 0.55f + 0.35f * i / show.Cracks, -0.25f + 0.7f * i / show.Cracks);
            _shake = Math.Max(_shake, 0.14f + 0.03f * i);
            Parts.Burst(f.Mid, show.Of.Bright, 6, 70, 40, 1);
            Parts.Burst(f.Mid, show.Of.Main, 5, 60, 50, 2);
        }
        if (At(show.BurstAt - 0.46f)) Sfx("bossgather", 0.8f);
        if (t < show.BurstAt)
        {
            // It goes down by degrees while the light eats its way out of it.
            if (t > show.Freeze) f.Boss.FallOn(dt * 0.68f / (show.BurstAt - show.Freeze));
            f.Boss.Blaze = 0.60f * show.Glow;
            f.Boss.Tremble = t < show.Freeze ? 0 : 0.8f + 1.5f * show.Glow;
        }
        else if (!f.Gone) Bursts(f);
        if (At(show.FanfareAt)) Sfx("victory" + (show.Tagged ? Math.Min(show.Of.Size, Victories.Great) : show.Of.Size), 0.95f);
        if (show.Sings)
            for (int i = 0; i < 7; i++)
                if (At(show.LettersAt + i * VictoryShow.LetterGap + 0.08f))
                {
                    _g.Audio.PlayAt("letterfall", 0.5f + 0.05f * i, -0.15f + 0.04f * i);
                    _shake = Math.Max(_shake, 0.16f);
                }
        if (show.Tagged)
        {
            if (At(show.RibbonAt)) Sfx("ribbon", 0.7f);
            if (At(show.RibbonAt + 1.02f)) Sfx("seal", 0.6f);
            if (show.Over) EndFall();
        }
        else Page(f, dt);

        if (_fall == null || Together) return dt;
        float mine = dt * show.Pace;
        _timeLost += dt - mine;
        return mine;
    }

    /// <summary>A key goes on to the next moment: the burst, the book, everything in it, and out.</summary>
    void SkipFall(Fall f)
    {
        if (In.Confirm || In.Cancel || In.InteractPressed || In.LeftPressed) SkipOn(f);
    }

    void SkipOn(Fall f)
    {
        var show = f.Show;
        if (show.T < 0.6f) return;
        if (show.T < show.BurstAt - 0.45f)
        {
            f.Boss.FallOn(0.68f * (show.BurstAt - 0.45f - show.T) / (show.BurstAt - show.Freeze));
            show.SkipTo(show.BurstAt - 0.45f);
        }
        else if (f.PageT < 0 && show.T > show.BurstAt + 0.4f && show.T < show.BookAt - 0.3f) show.SkipTo(show.BookAt - 0.3f);
        else if (f.PageT >= 0 && f.PageT < VsCard.Shown) f.PageT = VsCard.Shown;
        else if (f.PageT >= VsCard.Shown + 0.15f && f.Shut <= 0) ShutBook(f);
    }

    /// <summary>The storybook's last page: opened once it's painted and VICTORY has made way, and shut when it has been read.</summary>
    void Page(Fall f, float dt)
    {
        var show = f.Show;
        if (f.PageT < 0)
        {
            VsCard.Warm();
            if (show.T < show.BookAt - 0.3f || !VsCard.Ready) return;
            f.Leaving = Math.Min(1, f.Leaving + dt / 0.3f);
            if (f.Leaving < 1) return;
            f.PageT = 0;
            Sfx("bookmend", 0.85f);
            return;
        }
        float before = f.PageT;
        f.PageT += dt;
        bool At(float when) => before < when && f.PageT >= when;
        if (At(VsCard.DrawBack)) Sfx("swordraise", 0.7f);
        if (At(VsCard.Strike - 0.05f))
        {
            Sfx("bigswing", 0.8f);
            Sfx("papercut", 0.95f);
        }
        if (At(VsCard.CrossedOut)) Sfx("quill", 0.5f);
        if (At(VsCard.Told)) Sfx("quill", 0.6f);
        if (At(VsCard.Stamped)) Sfx("seal", 1f);
        if (At(VsCard.Crowned)) Sfx("ribbon", 0.8f);
        if (f.Shut <= 0 && f.PageT >= VsCard.Resting) ShutBook(f);
        if (f.Shut > 0 && (f.Shut += dt / VsCard.Shutting) >= 1) EndFall();
    }

    void ShutBook(Fall f)
    {
        f.Shut = 0.001f;
        Sfx("bookshut", 0.85f);
    }

    /// <summary>It goes, in a thousand pieces, and the world has its colours back.</summary>
    void Bursts(Fall f)
    {
        f.Gone = true;
        int size = f.Show.Of.Size;
        Shatter(f.Boss, f.Show.Of.Bright, size);
        f.Boss.Vanish();
        f.Burst();
        Sfx("bossburst", 1f);
        _shake = Math.Max(_shake, 0.36f + 0.12f * size);
        // What it threw falls out of the air and goes out.
        if (AwakeBoss() == null)
        {
            foreach (var x in _flying) Parts.Smoke(x.Pos, 0.6f);
            foreach (var x in _fires) Parts.Smoke(x.Pos, 0.6f);
            ClearHostile();
        }
        _spared = f.Show.Calm - f.Show.BurstAt + 1.5f;
        if (!_player.Busy && !_player.Riding && _mode is Mode.Playing or Mode.BossFall) _player.DoEmote(Emote.Cheer);
        if (!f.Show.Of.Holds) GiveLoot(f, levels: false);
    }

    void EndFall()
    {
        if (_fall is not { } f) return;
        if (!f.Gone) Bursts(f);
        _fall = null;
        WorldShader.Ink = default;
        if (f.Show.Of.Holds)
        {
            VsCard.Drop();
            if (_mode == Mode.BossFall) _mode = Mode.Playing;
            _spared = Math.Max(_spared, 1.5f);
            _hud.Notice(f.After == null ? f.Show.Of.Words : $"{f.Show.Of.Words} {f.After}", 5);
        }
        else if (f.After != null) _hud.Notice(f.After, 4);
        GiveLoot(f, levels: true);
        f.Show.Dispose();
    }

    // ───────────────────────── The pieces ─────────────────────────

    /// <summary>Breaks the picture it was last seen in into little squares that fly out from the middle, bounce, and fade.</summary>
    void Shatter(Monster m, Color bright, int size)
    {
        if (m.Last is not { } last) return;
        const int piece = 7;
        float k = m.Size, force = 62 + 22 * size;
        var mid = new Vector2(last.Origin.X, last.Src.Height * 0.55f);
        for (int y = 0; y < last.Src.Height; y += piece)
            for (int x = 0; x < last.Src.Width; x += piece)
            {
                var src = new Rectangle(last.Src.X + x, y, Math.Min(piece, last.Src.Width - x), Math.Min(piece, last.Src.Height - y));
                // (A picture that's drawn the other way round has its pieces the other way round.)
                float px = last.Flip ? last.Src.Width - x - src.Width / 2f : x + src.Width / 2f, py = y + src.Height / 2f;
                var off = new Vector2(px, py) - last.Origin;
                var away = new Vector2(px, py) - mid;
                away = away.LengthSquared() < 1 ? new Vector2(Rand(-1, 1), -1) : Vector2.Normalize(away);
                float far = Rand(0.35f, 1.25f);
                _shreds.Add(new Shred
                {
                    Sheet = last.Sheet, Src = src, Flip = last.Flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, Size = k,
                    Pos = new Vector2(last.Feet.X + off.X * k, last.Feet.Y + Rand(-3, 5)), Z = Math.Max(0, -off.Y * k),
                    Vel = new Vector2(away.X * force * far, Rand(-16, 22) + away.Y * force * 0.22f), VZ = 40 + force * Rand(0.35f, 1.5f) - away.Y * 40,
                    Spin = Rand(-9, 9), Life = Rand(1.0f, 2.1f), Glow = bright,
                });
            }
    }

    void UpdateShreds(float dt)
    {
        for (int i = _shreds.Count - 1; i >= 0; i--)
        {
            var p = _shreds[i];
            p.T += dt;
            if (p.T >= p.Life)
            {
                _shreds.RemoveAt(i);
                continue;
            }
            p.Pos += p.Vel * dt;
            p.VZ -= 330 * dt;
            p.Z += p.VZ * dt;
            p.Angle += p.Spin * dt;
            if (p.Z > 0) continue;
            p.Z = 0;
            p.VZ = p.VZ < -50 ? -p.VZ * 0.34f : 0;
            p.Vel *= 0.6f;
            p.Spin *= 0.5f;
        }
    }

    void DrawShreds(SpriteBatch sb, Vector2 cam)
    {
        foreach (var p in _shreds)
        {
            float fade = Math.Min(1, (p.Life - p.T) / 0.45f), hot = Math.Max(0, 1 - p.T / 0.9f);
            var at = p.Pos - new Vector2(0, p.Z) - cam;
            at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
            var o = new Vector2(p.Src.Width / 2f, p.Src.Height / 2f);
            sb.Draw(p.Sheet, at, p.Src, Color.White * fade, p.Angle, o, p.Size, p.Flip, 0);
            if (hot > 0) sb.Draw(p.Sheet, at, p.Src, new Color(p.Glow.R, p.Glow.G, p.Glow.B, (byte)0) * (0.9f * hot * fade), p.Angle, o, p.Size, p.Flip, 0);
        }
    }

    // ───────────────────────── The picture ─────────────────────────

    /// <summary>The camera goes most of the way to the boss while it falls, and back to the farmer after it.</summary>
    Vector2 FallFocus(Fall f) => f.Gone ? _player.Pos : Vector2.Lerp(_player.Pos, f.Mid + new Vector2(0, 14), 0.62f);

    /// <summary>The close-up and the ink, for this frame's camera.</summary>
    void SetFallLook(Vector2 cam)
    {
        if (_fall is not { } f)
        {
            WorldShader.Ink = default;
            return;
        }
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        var at = (f.Mid - cam) * RoomZoom;
        float zoom = f.Show.Zoom;
        if (zoom > 1.001f) WorldShader.CloseUp(zoom, at, at);
        var (amount, radius, wave) = f.Show.World;
        // The round is measured in the picture as it is before the close-up makes it bigger.
        WorldShader.Ink = amount <= 0 ? default
            : new WorldShader.InkLook(amount, new Vector2(at.X / vw, at.Y / vh), radius, wave, Color.Lerp(f.Show.Of.Bright, Hex(0xFFE9A8), 0.4f),
                MathHelper.Lerp(0.14f, 0.02f, _sceneDark), MathHelper.Lerp(0.74f, 0.34f, _sceneDark));
    }

    /// <summary>What's drawn over the world but under everything written on the screen.</summary>
    void DrawFallUnder(SpriteBatch sb, int vw, int vh)
    {
        if (_fall is not { } f || _s.World != f.World) return;
        f.Show.DrawUnder(sb, vw, vh, ToScreen(f.Mid), ToScreen(f.Feet), f.Tall * f.Show.Zoom * RoomZoom, f.From);
    }

    /// <summary>What's drawn over everything: the bars, the last words, VICTORY or the ribbon, and the storybook.</summary>
    void DrawFallOver(SpriteBatch sb, int vw, int vh)
    {
        if (_fall is not { } f || _mode is not (Mode.Playing or Mode.Chat or Mode.BossFall)) return;
        var show = f.Show;
        if (show.Of.Holds)
        {
            float bars = Math.Min(EaseOut(show.T / 0.30f), 1 - f.Leaving);
            int barH = (int)(vh * 0.12f * bars);
            sb.Fill(new Rectangle(0, 0, vw, barH), Color.Black);
            sb.Fill(new Rectangle(0, vh - barH, vw, barH), Color.Black);
            if (f.Last is { } words && show.T < show.BurstAt) BossSays(sb, f.Boss, words, vw, vh, barH, show.T - show.Freeze + 0.35f, show.BurstAt - show.Freeze + 0.35f, slow: true);
        }
        // Under another boss's bar, if there's one up.
        show.DrawOver(sb, vw, vh, _bossBar > 0.05f && AwakeBoss() != null ? BossPlate.Bottom(_bossBars.Count) : 8, f.Leaving);
        if (f.PageT >= 0) VsCard.DrawLast(sb, vw, vh, f.PageT, Math.Min(1, f.Shut), _g.ViewTarget);
    }

    /// <summary>A light out of the boss while it cracks, and a great one as it goes.</summary>
    void AddFallLights(Lights lights, Vector2 cam)
    {
        if (_fall is not { } f || _s.World != f.World) return;
        float after = f.Show.T - f.Show.BurstAt, glow = after < 0 ? f.Show.Glow : Math.Max(0, 1 - after / 1.8f);
        if (glow <= 0) return;
        var c = Color.Lerp(f.Show.Of.Bright, Hex(0xFFE9B8), 0.45f);
        lights.Add(f.Mid - cam, after < 0 ? 40 + 70 * glow : 110 + 90 * glow, c * glow, 0.22f * glow);
    }

    // ───────────────────────── For looks at it ─────────────────────────

    /// <summary>
    /// "victory:king" has a boss take its last blow; "victory:king:3" as the greatest fight of all (1 a good one, 2 a
    /// great one); "victory:king:3:4.5" starts four and a half seconds later, and "victory:king:3:0:friends" is how it goes
    /// when nobody may be held up. Bosses that are called fall out in the valley.
    /// </summary>
    void DevVictory(string menu)
    {
        var parts = menu.Split(':');
        if (parts.Length < 2 || !Enum.TryParse<MonsterKind>(parts[1], true, out var kind) || !Monsters.IsBoss(kind)) return;
        if (kind == MonsterKind.King) DevKing("king");
        else if (kind == MonsterKind.Golem) DevGolem(asleep: false);
        else if (Summons.IsSummoned(kind)) DevCalled("called:" + parts[1]);
        else DevBoss("boss:" + parts[1]);
        if (AwakeBoss() is not { } m) return;
        ClearHostile();
        _devFallSize = parts.Length > 2 && int.TryParse(parts[2], out int size) ? size : 0;
        _devAhead = parts.Length > 3 && float.TryParse(parts[3], System.Globalization.CultureInfo.InvariantCulture, out float s) ? s : 0;
        _devFallFriends = parts.Length > 4 && parts[4] == "friends";
        _hud.ShowTips = false;
        VictoryShow.Ahead();
        _fights[m] = new FightNote { T = 74, Lost = 31, Low = 14 };
        for (int i = 0; i < 26; i++) m.Hit(0, _player.Pos, 0);
        m.Hp = 1;
        _player.FaceTile(new Point((int)MathF.Floor(m.Pos.X / 16), (int)MathF.Floor(m.Pos.Y / 16)));
        m.Hit(12, _player.Pos, 90);
        Defeated(m);
    }
}
