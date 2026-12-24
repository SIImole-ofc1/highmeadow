using Highmeadow.Audio;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Making music. With an instrument in hand the number keys are its notes, and the feet go wherever they like: walking,
/// running, jumping, or sitting on a bench. The first notes of a song the farmer knows call up the rest of it, which is a
/// scene of its own for whoever stands still, and does what it's said to do. And there are the horns.
/// </summary>
public sealed partial class PlayScene
{
    const float HearReach = 130, LullReach = 180, LullTime = 8, LullRest = 25;

    int _octave, _notesPlayed;
    readonly int[] _tone = new int[Minstrel.Keys], _toneMidi = new int[Minstrel.Keys];
    readonly float[] _keyUp = Enumerable.Repeat(9f, Minstrel.Keys).ToArray();
    readonly List<int> _lastKeys = new();
    float _silence, _joinT, _stoodT, _hornRest, _lullRest, _hintAgain, _musicHush = 1;
    bool _songSheet = true, _told, _byItself, _putDown;
    int _clickedKey;

    /// <summary>A song that's playing: the farmer began it, and it goes on by itself.</summary>
    sealed class Tune
    {
        public required Song Song;
        public required Instrument On;
        public float T;
        public int Next, Beat = -1;
        public readonly List<(int Tone, int Midi, float At)> Ends = new();
        public float At => T / Song.Eighth;
    }

    Tune? _tune;
    /// <summary>The last song, while its scene still goes away, and how far that has come in.</summary>
    (Song Song, string On, float At)? _tuneShown;
    float _tuneShow;

    bool MakingMusic => _player.Plays != null;

    /// <summary>The camera is with the music: a song is on, and the farmer stands or sits still for it.</summary>
    bool SongScene => _tune != null && _stoodT > 0.35f && _mode == Mode.Playing && TalkClose;

    void TakeUp(Instrument i)
    {
        if (_player.Swimming || _player.Riding || _player.Busy) return;
        _g.Audio.Band.TakeUp(i);
        _g.Audio.Band.TakeUp(Along(i));
        _player.TakeUp(i.Id);
        _octave = _notesPlayed = 0;
        _told = _byItself = false;
        _silence = _joinT = _fiddled = 0;
        _lastKeys.Clear();
        Sfx("pickup", 0.3f, 0.05f);
        StartSong();
    }

    /// <summary>What goes along with it softly: the harp, or, with the harp itself, the lute.</summary>
    static Instrument Along(Instrument i) => Minstrel.Of(i.Id == "lap_harp" ? "bard_lute" : "lap_harp")!;

    void PutAway()
    {
        if (!MakingMusic) return;
        LetGo();
        _tune = null;
        _player.PutDown();
        Sfx("swing", 0.2f, 0.05f);
    }

    /// <summary>Every key comes up, and what still sounds dies away.</summary>
    void LetGo()
    {
        for (int k = 0; k < _tone.Length; k++) if (_tone[k] != 0) Release(k + 1, hush: true);
        if (_tune == null) return;
        foreach (var (tone, midi, _) in _tune.Ends) { _g.Audio.Band.Hush(tone); Tell(Tones.Off, _tune.On, midi, 0); }
        _tune.Ends.Clear();
    }

    /// <summary>The keys while there's an instrument out. Returns whether there is one (the pages wait, then).</summary>
    bool PlayKeys()
    {
        _putDown = false;
        if (!MakingMusic) return false;
        if (_player.Swimming || _player.Riding || _player.Doorway != null) { PutAway(); return true; }
        if (In.PausePressed || In.InteractPressed || In.UsePressed || In.RightPressed || In.LeftPressed && !TuneBar.Covers(In.Mouse) && !SongScene)
        {
            if (_tune != null) FinishTune();
            else PutAway();
            _putDown = _useLocked = _interactUsed = true;
            _useCooldown = 0.3f;
            return true;
        }
        if (_tune != null && In.LeftPressed) { FinishTune(); _useLocked = true; return true; }
        if (In.Pressed(Keys.Tab)) { _songSheet = !_songSheet; Sfx("menu", 0.4f); }
        int shift = (In.Pressed(Keys.OemPlus) || In.Pressed(Keys.Add) || In.Wheel > 0 || In.LeftPressed && TuneBar.Higher.Contains(In.Mouse) ? 1 : 0)
            - (In.Pressed(Keys.OemMinus) || In.Pressed(Keys.Subtract) || In.Wheel < 0 || In.LeftPressed && TuneBar.Lower.Contains(In.Mouse) ? 1 : 0);
        if (shift != 0) _octave = Math.Clamp(_octave + shift, -Minstrel.Shift, Minstrel.Shift);
        if (In.LeftPressed && In.MouseInView) _clickedKey = TuneBar.KeyAt(In.Mouse);
        if (!In.LeftDown) _clickedKey = 0;
        for (int k = 1; k <= Minstrel.Keys; k++)
        {
            Keys row = k == 10 ? Keys.D0 : Keys.D0 + k, pad = k == 10 ? Keys.NumPad0 : Keys.NumPad0 + k;
            bool down = In.Down(row) || In.Down(pad) || _clickedKey == k;
            if (down && _keyUp[k - 1] > 0) PressKey(k);
            else if (!down && _keyUp[k - 1] <= 0) Release(k);
        }
        return true;
    }

    /// <summary>One of the ten keys goes down: a note, and perhaps the last one that a song was waiting for.</summary>
    void PressKey(int key)
    {
        if (Minstrel.Of(_player.Plays) is not { } on) return;
        _keyUp[key - 1] = 0;
        // One breath, one note.
        if (on.Blown) for (int k = 0; k < _tone.Length; k++) if (_tone[k] != 0) { _g.Audio.Band.Hush(_tone[k]); Tell(Tones.Off, on, _toneMidi[k], 0); _tone[k] = 0; }
        int midi = on.Root + _octave * 12 + Minstrel.Steps(key);
        _tone[key - 1] = _g.Audio.NoteOn(on, midi, 0.85f);
        _toneMidi[key - 1] = midi;
        Sounded(on, midi, key, 0.85f);
        if (_silence > 2.5f) _lastKeys.Clear();
        _silence = 0;
        _byItself = false;
        if (++_notesPlayed == 1) { _s.NotePlayed(on.Id); HandleEvents(); }
        if (_notesPlayed >= 4) PeopleHear();
        if (_tune != null) return;   // (somebody's playing along with themselves)
        _lastKeys.Add(key);
        if (_lastKeys.Count > 14) _lastKeys.RemoveAt(0);
        if (Minstrel.Begun(_lastKeys) is not { } song) return;
        if (Minstrel.Knows(_s, song)) StartTune(song, on);
        else if (_hintAgain <= 0)
        {
            _hintAgain = 12;
            string who = song.Teacher == "witch" ? "The witch" : _s.Somebody(song.Teacher)?.Name ?? "Somebody";
            _hud.Notice($"That's the beginning of something... {who} might know how it goes on.", 4);
        }
    }

    void Release(int key, bool hush = false)
    {
        int tone = _tone[key - 1];
        _keyUp[key - 1] = Math.Max(_keyUp[key - 1], 0.001f);
        if (tone == 0) return;
        if (hush) _g.Audio.Band.Hush(tone);
        else _g.Audio.Band.Off(tone);
        if (Minstrel.Of(_player.Plays) is { } on) Tell(Tones.Off, on, _toneMidi[key - 1], 0);
        _tone[key - 1] = 0;
    }

    /// <summary>A note of the farmer's: to be seen here, and heard by the friends.</summary>
    void Sounded(Instrument on, int midi, int key, float loud)
    {
        _player.Strike();
        ToneRises(_player.Pos - new Vector2(0, _player.Z), key);
        Tell(Tones.On, on, midi, loud);
    }

    /// <summary>Whoever is near dances, and a quest that wanted a song has had one.</summary>
    void PeopleHear()
    {
        if (!_told)
        {
            _told = true;
            TellQuests(Emote.Guitar);
            HandleEvents();
        }
        if (_joinT > 0) return;
        _joinT = 5;
        foreach (var v in PeopleHere)
            if (v.Visible && !v.Sitting && !v.Fiddling && Vector2.Distance(v.Pos, _player.Pos) < (_tune != null ? HearReach : JoinInReach))
                v.Act(Emote.Dance, _player.Pos, 0.2f + v.Data.Id % 5 * 0.13f);
    }

    // ───────────────────────── Songs ─────────────────────────

    void StartTune(Song song, Instrument on)
    {
        _lastKeys.Clear();
        var last = song.Notes[song.Opens - 1];
        _tune = new Tune { Song = song, On = on, T = last.Start * song.Eighth, Next = song.Opens, Beat = last.Start };
        _joinT = 0;
        Sfx("sparkle", 0.35f);
        Parts.Sparkle(_player.Pos - new Vector2(0, 22), Hex(0xFFE28A), 8);
    }

    void UpdateTune(Tune u, float dt)
    {
        var song = u.Song;
        u.T += dt;
        for (int i = u.Ends.Count - 1; i >= 0; i--)
            if (u.At >= u.Ends[i].At)
            {
                _g.Audio.Band.Off(u.Ends[i].Tone);
                Tell(Tones.Off, u.On, u.Ends[i].Midi, 0);
                u.Ends.RemoveAt(i);
            }
        while (u.Next < song.Notes.Count && song.Notes[u.Next].Start <= u.At)
        {
            var n = song.Notes[u.Next++];
            int midi = u.On.Root + _octave * 12 + Minstrel.Steps(n.Key);
            u.Ends.Add((_g.Audio.NoteOn(u.On, midi, 0.85f), midi, n.Start + n.Length - 0.15f));
            _keyUp[n.Key - 1] = 0.01f;
            Sounded(u.On, midi, n.Key, 0.85f);
        }
        // The chords under it, a note to every other eighth.
        int beat = (int)u.At;
        if (beat > u.Beat && beat < song.Length)
        {
            u.Beat = beat;
            int bar = beat / song.BarLength, at = beat % song.BarLength;
            if (at % 2 == 0)
            {
                var along = Along(u.On);
                int chord = song.ChordKeys[Math.Min(bar, song.ChordKeys.Length - 1)] - 1, low = 48 + u.On.Root % 12 - (u.On.Root % 12 > 7 ? 12 : 0);
                int step = song.BarLength == 6 ? new[] { 0, 4, 9 }[at / 2] : new[] { 0, 4, 9, 7 }[at / 2 % 4];
                int midi = low + Minstrel.Degree(chord + step);
                _g.Audio.NoteOn(along, midi, 0.42f);
                Tell(Tones.On, along, midi, 0.42f);
            }
        }
        _silence = 0;
        PeopleHear();
        if (u.At >= song.Length + 2) FinishTune();
    }

    /// <summary>The last note has been played, or somebody couldn't wait for it: the song does what it does.</summary>
    void FinishTune()
    {
        if (_tune is not { } u) return;
        LetGo();
        _tune = null;
        _silence = 0;
        var song = u.Song;
        var heard = PeopleHere.Where(v => v.Visible && Vector2.Distance(v.Pos, _player.Pos) < HearReach).Select(v => v.Data).ToList();
        bool did = _s.Perform(song, _player.Tile.X, _player.Tile.Y, heard, _ev);
        if (_player.Plays == Heirlooms.Fiddle) _fiddled = Math.Max(_fiddled, 2.99f);
        HandleEvents();
        switch (song.Id)
        {
            case "home":
                GoHomeByEar();
                return;
            case "lullaby":
                if (_lullRest > 0) { _hud.Info($"They've only just been asleep. ({(int)MathF.Ceiling(_lullRest)} s)"); return; }
                _lullRest = LullRest;
                Lull(_player.Pos);
                Send(Tones.Lullaby, 0, 0, 0, _player.Pos);
                break;
        }
        if (did)
        {
            Sfx("levelup", 0.3f);
            _hornRings.Add((_player.Pos, 0, 150, Hex(0xFFE9A0)));
            for (int i = 0; i < 10; i++) Parts.Sparkle(_player.Pos + new Vector2(Rand(-26, 26), Rand(-34, 4)), HeldMusic.Ink(i + 1), 2);
        }
        else if (!_s.SongFresh(song)) _hud.Info($"{song.Name} has done its work for today. It's still a good song.");
    }

    /// <summary>The Long Way Home: at the end of it the farmer stands at their own door.</summary>
    void GoHomeByEar()
    {
        var door = _s.Outdoors.Layout.CabinDoorFront;
        PutAway();
        StartTeleport(new Waystone { X = door.X, Y = door.Y, Name = "Home" });
        _tpLand = new Point(door.X, door.Y);
    }

    /// <summary>Everything near with teeth falls asleep on its feet.</summary>
    void Lull(Vector2 at)
    {
        _hornRings.Add((at, 0, LullReach, Hex(0xB8C8FF)));
        SfxAt("sparkle", at, 0.4f);
        foreach (var m in _monsters)
            if (Vector2.Distance(m.Pos, at) < LullReach && !m.Showing && !m.Lurking)
            {
                m.Stun(Monsters.IsBoss(m.Kind) ? 2.5f : LullTime);
                Parts.Sparkle(m.Pos - new Vector2(0, 14), Hex(0xB8C8FF), 3);
            }
    }

    // ───────────────────────── Horns ─────────────────────────

    /// <summary>How far each blast has got: rings going out over the ground.</summary>
    readonly List<(Vector2 At, float T, float Reach, Color Tint)> _hornRings = new();

    static string CallOf(string horn) => "call:" + horn;

    void BlowHorn(Horn horn)
    {
        if (_hornRest > 0)
        {
            _hud.Info($"You need your breath back first. ({(int)MathF.Ceiling(_hornRest)} s)");
            return;
        }
        _hornRest = Minstrel.HornRest;
        _player.ToMouth(Emote.Blow, horn.Id);
        _lastMouthT = 0;
        HornGoes(_player.Pos, horn, mine: true);
        Send(Tones.Horn, (byte)Array.IndexOf(Minstrel.Horns, horn), 0, 0, _player.Pos);
        _hud.Notice(horn.Name, 2.4f);
        _s.HornBlown(horn.Id);
        HandleEvents();
    }

    /// <summary>A horn's call goes over the land, from here or from wherever a friend stands.</summary>
    void HornGoes(Vector2 at, Horn horn, bool mine)
    {
        float far = Vector2.Distance(at, _player.Pos), loud = MathF.Pow(Math.Clamp(1 - far / Minstrel.HornReach, 0, 1), 1.4f);
        if (loud <= 0.01f) return;
        _g.Audio.PlayMade(CallOf(horn.Id), () => HornCalls.Make(horn.Id), 0.95f * loud, mine ? 0 : Math.Clamp((at.X - _player.Pos.X) / 500f, -0.85f, 0.85f));
        _musicHush = Math.Min(_musicHush, 0.35f);
        if (far > 700) return;
        var look = Art.Sprites.LookOfHorn(horn.Id);
        for (int i = 0; i < 3; i++) _hornRings.Add((at, -i * 0.28f, 330, Hex(look.Light)));
        if (far < 200) _shake = Math.Max(_shake, 0.16f);
        foreach (var c in _wild.All)
            if (!c.Dead && Vector2.Distance(c.Pos, at) < 260) c.Hear(_s.World, at, SfxAt3);
        foreach (var v in PeopleHere)
            if (v.Visible && !v.Sitting && Vector2.Distance(v.Pos, at) < 170)
                v.Act(((v.Data.Id + horn.Id.Length) % 3) switch { 0 => Emote.Laugh, 1 => Emote.Cheer, _ => Emote.Salute }, at, 0.7f + v.Data.Id % 4 * 0.15f);
    }

    void SfxAt3(string name, Vector2 at, float volume) => SfxAt(name, at, volume);

    void DrawHornRings(SpriteBatch sb, Vector2 cam)
    {
        foreach (var (at, t, reach, tint) in _hornRings)
        {
            if (t < 0) continue;
            float k = t / 1.5f, r = reach * (1 - (1 - k) * (1 - k)), a = (1 - k) * 0.75f;
            int n = (int)Math.Clamp(r * 1.1f, 24, 200);
            for (int i = 0; i < n; i++)
            {
                float ang = i * MathF.Tau / n;
                sb.Fill(new Rectangle((int)(at.X - cam.X + MathF.Cos(ang) * r), (int)(at.Y - cam.Y + MathF.Sin(ang) * r * 0.62f), 2, 1), tint * a);
            }
        }
    }

    // ───────────────────────── Notes in the air ─────────────────────────

    readonly List<(Vector2 At, float T, int Key, float Sway)> _tones = new();

    void ToneRises(Vector2 feet, int key) => _tones.Add((feet + new Vector2(Rand(-5, 7), -22), 0, key, Rand(0, 6)));

    void DrawTones(SpriteBatch sb, Vector2 cam)
    {
        foreach (var (at, t, key, sway) in _tones)
        {
            float a = Math.Clamp((1.5f - t) * 2.2f, 0, 1) * Math.Clamp(t * 14, 0, 1);
            int x = (int)MathF.Round(at.X - cam.X + MathF.Sin(t * 4 + sway) * 4 + (sway - 3) * t * 4), y = (int)MathF.Round(at.Y - cam.Y - t * 24);
            var ink = HeldMusic.Ink(key) * a;
            var line = Hex(0x2A1810) * a;
            sb.Fill(new Rectangle(x - 1, y + 3, 5, 5), line);
            sb.Fill(new Rectangle(x + 2, y - 2, 5, 7), line);
            sb.Fill(new Rectangle(x, y + 4, 3, 3), ink);
            sb.Fill(new Rectangle(x + 3, y - 1, 1, 7), ink);
            sb.Fill(new Rectangle(x + 4, y - 1, 2, 2), ink);
        }
    }

    // ───────────────────────── Each frame ─────────────────────────

    void UpdateMusicMaking(float dt)
    {
        _hornRest = Math.Max(0, _hornRest - dt);
        _hintAgain = Math.Max(0, _hintAgain - dt);
        if (_lullRest > 0) _lullRest = Math.Max(0, _lullRest - dt);
        for (int i = _hornRings.Count - 1; i >= 0; i--)
        {
            _hornRings[i] = _hornRings[i] with { T = _hornRings[i].T + dt };
            if (_hornRings[i].T >= 1.5f) _hornRings.RemoveAt(i);
        }
        for (int i = _tones.Count - 1; i >= 0; i--)
        {
            _tones[i] = _tones[i] with { T = _tones[i].T + dt };
            if (_tones[i].T >= 1.5f) _tones.RemoveAt(i);
        }
        // A horn in hand is one that has been found, and its call is got ready before anybody blows it.
        if (Minstrel.Of(_s.SelectedItem?.Id) is { } next)
        {
            _g.Audio.Band.TakeUp(next);
            _g.Audio.Band.TakeUp(Along(next));
        }
        if (_s.SelectedItem is { } held && Minstrel.HornOf(held.Id) is { } horn)
        {
            _g.Audio.GetReady(CallOf(horn.Id), () => HornCalls.Make(horn.Id));
            _s.FoundHorn(horn.Id);
        }
        if (MakingMusic && _mode is not Mode.Playing) PutAway();
        for (int k = 0; k < _keyUp.Length; k++) if (_keyUp[k] > 0) _keyUp[k] += dt;
        _stoodT = _player.Moving || _player.InAir ? 0 : _stoodT + dt;
        _silence += dt;
        _joinT = Math.Max(0, _joinT - dt);
        if (_tune is { } u) UpdateTune(u, dt);
        else if (MakingMusic) ByItself(dt);
        UpdateTeach(dt);

        if (_tune is { } on) _tuneShown = (on.Song, "on the " + on.On.Name, on.At);
        else if (_tuneShown is { } gone) _tuneShown = gone with { At = gone.At + dt / gone.Song.Eighth };
        _tuneShow = Math.Clamp(_tuneShow + (SongScene ? dt / 0.6f : -dt / 0.4f), 0, 1);
        if (_tuneShow <= 0 && _tune == null) _tuneShown = null;

        // Friends who have nothing to play just now, but an instrument out.
        foreach (var f in _farmers.Values)
        {
            if (!f.Ready || !f.Placed || !Here(f) || f.Actor.Plays is not { } plays || f.Actor.NoteT < 4) continue;
            if (plays == Heirlooms.Fiddle) _g.Audio.Loop("secondfiddle", NearPlayer(f.Actor.Pos, 0.7f));
        }
        bool playing = _tune != null || MakingMusic && (_silence < 2 || _byItself);
        _musicHush = Math.Clamp(_musicHush + (playing ? -dt / 0.8f : _player.Mouth == Emote.Blow ? 0 : dt / 2.5f), 0.12f, 1);
    }

    /// <summary>Nobody presses a key: the hands go on by themselves on a guitar and on the second fiddle, as they always did.</summary>
    void ByItself(float dt)
    {
        bool idle = _silence > (_notesPlayed == 0 ? 1.2f : 5);
        bool fiddle = _player.Plays == Heirlooms.Fiddle;
        if (idle && (fiddle || _player.Plays == "guitar"))
        {
            if (!_byItself) StartSong();
            _byItself = true;
            if (fiddle) _g.Audio.Loop("secondfiddle", 0.75f);
            else Strum(dt, _player.Pos, 1);
            if (_player.NoteT > 0.6f) { _player.Strike(); ToneRises(_player.Pos - new Vector2(0, _player.Z), 1 + _rng.Next(10)); }
            PeopleHear();
        }
        else _byItself = false;
        if (!fiddle || !_byItself && _silence > 1.5f) return;
        // The first tune of the day on the second fiddle does its work after a few bars.
        float before = _fiddled;
        _fiddled += dt;
        if (before >= 3 || _fiddled < 3) return;
        var heard = PeopleHere.Where(v => v.Visible && Vector2.Distance(v.Pos, _player.Pos) < 110).ToList();
        if (_s.PlayFiddle(heard.Select(v => v.Data).ToList(), _player.Tile.X, _player.Tile.Y, _ev)) HandleEvents();
        foreach (var v in heard) if (!v.Fiddling) v.Act(Emote.Dance, _player.Pos, 0.1f);
    }

    /// <summary>The strip of keys and the sheet of songs (screen space).</summary>
    void DrawMusic(SpriteBatch sb)
    {
        if (!MakingMusic || _mode != Mode.Playing || SongScene || _close > 0 || Minstrel.Of(_player.Plays) is not { } on) return;
        // (The signs of the buttons are those of the instrument, not of the valley.)
        bool valley = PadMap.InValley;
        PadMap.InValley = false;
        if (_songSheet && _tune == null) TuneBar.DrawSheet(sb, _s, _lastKeys);
        TuneBar.DrawKeys(sb, on, _octave, _keyUp, _tune?.Song.Name);
        PadMap.InValley = valley;
    }

    void DrawSongScene(SpriteBatch sb, int vw, int vh)
    {
        if (_tuneShow > 0 && _tuneShown is { } s) TuneBar.DrawScene(sb, s.Song, s.On, s.At, _g.Time, Smooth(_tuneShow), vw, vh);
    }

    // ───────────────────────── Learning a song ─────────────────────────

    (Song Song, Instrument On, float T, int Next)? _teach;

    /// <summary>Somebody shows the farmer how a song begins, and plays it to them while they talk.</summary>
    void TeachSong(Partner p)
    {
        if (Minstrel.Teaches(_s, p.Person.BondKey) is not { } song) return;
        Minstrel.Learn(_s, song);
        var on = Minstrel.Instruments.First(i => _s.Inventory.Count(i.Id) > 0);
        if (on.Voice == "drum") on = Minstrel.Of("bard_lute")!;
        _g.Audio.Band.TakeUp(on);
        _teach = (song, on, -1.4f, 0);
        string keys = string.Join(" ", song.Opening.Select(k => k == 10 ? "0" : k.ToString()));
        _box.Say(song.Taught.Append($"(You know {song.Name} now: {keys}. {song.Does})").ToArray());
        _box.Offers(OptionsFor(p));
        Sfx("sparkle", 0.4f);
    }

    void UpdateTeach(float dt)
    {
        if (_teach is not { } lesson) return;
        if (!Conversing) { _teach = null; return; }
        lesson.T += dt;
        while (lesson.Next < lesson.Song.Opens && lesson.Song.Notes[lesson.Next].Start * lesson.Song.Eighth * 1.25f <= lesson.T)
        {
            var n = lesson.Song.Notes[lesson.Next++];
            int tone = _g.Audio.NoteOn(lesson.On, lesson.On.Root + Minstrel.Steps(n.Key), 0.6f);
            if (lesson.On.Holds) _g.Audio.Band.OffIn(tone, n.Length * lesson.Song.Eighth * 1.15f);
            if (_with != null) _tones.Add((_with.Face() - new Vector2(0, 6), 0, n.Key, Rand(0, 6)));
        }
        _teach = lesson.Next < lesson.Song.Opens ? lesson : null;
    }

    // ───────────────────────── With friends ─────────────────────────

    void Tell(Tones what, Instrument on, int midi, float loud) =>
        Send(what, (byte)Array.IndexOf(Minstrel.Instruments, on), (byte)Math.Clamp(midi, 0, 127), (byte)(loud * 200), _player.Pos);

    void Send(Tones what, byte which, byte midi, byte loud, Vector2 at)
    {
        if (_net == null) return;
        var word = MusicWord(IsHosting ? (byte)0 : _net.MyId, what, which, midi, loud, at, _s.World.BuildingId);
        if (IsHosting) _net.Broadcast(word);
        else _net.Send(word);
    }

    static byte[] MusicWord(byte who, Tones what, byte which, byte midi, byte loud, Vector2 at, int where) => Wire.Message(Op.Music, w =>
    {
        w.Write(who); w.Write((byte)what); w.Write(which); w.Write(midi); w.Write(loud); w.Write(at.X); w.Write(at.Y); w.Write((short)where);
    });

    /// <summary>The notes of friends that still sound, by who plays them and which they are.</summary>
    readonly Dictionary<(byte Who, byte Midi), int> _friendTones = new();

    void TakeMusic(byte from, System.IO.BinaryReader r)
    {
        byte who = r.ReadByte();
        var what = (Tones)r.ReadByte();
        byte which = r.ReadByte(), midi = r.ReadByte(), loud = r.ReadByte();
        var at = new Vector2(r.ReadSingle(), r.ReadSingle());
        int where = r.ReadInt16();
        if (IsHosting)
        {
            who = from;
            var on = MusicWord(who, what, which, midi, loud, at, where);
            foreach (var f in ReadyFarmers) if (f.Id != from) _net!.SendTo(f.Id, on);
        }
        if (what == Tones.Off)
        {
            if (_friendTones.Remove((who, midi), out int tone)) _g.Audio.Band.Off(tone);
            return;
        }
        if (where != _s.World.BuildingId) return;
        switch (what)
        {
            case Tones.On when which < Minstrel.Instruments.Length:
                var i = Minstrel.Instruments[which];
                _g.Audio.Band.TakeUp(i);
                if (_friendTones.Remove((who, midi), out int old)) _g.Audio.Band.Hush(old);
                int now = _g.Audio.NoteOn(i, midi, NearPlayer(at, loud / 200f), Math.Clamp((at.X - _player.Pos.X) / 240f, -0.8f, 0.8f));
                if (now != 0) _friendTones[(who, midi)] = now;
                if (_farmers.TryGetValue(who, out var friend) && friend.Actor.Plays == i.Id)
                {
                    friend.Actor.Strike();
                    ToneRises(friend.Actor.Pos, 1 + midi % 10);
                }
                break;
            case Tones.Horn when which < Minstrel.Horns.Length: HornGoes(at, Minstrel.Horns[which], mine: false); break;
            case Tones.Lullaby: Lull(at); break;
        }
    }
}
