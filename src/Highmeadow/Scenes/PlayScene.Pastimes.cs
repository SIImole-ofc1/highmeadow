using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Emotes and pastimes. The emote wheel's sixteen (dance, cheer, a high five with whoever is
/// close, and the rest); villagers nearby join in or answer. A beer drunk from the mug leaves
/// the farmer a little tipsy; a cigarette stays between the lips, smoke curling up, with a drag
/// now and then, on the run too; the guitar strums chord after chord until the farmer puts it
/// down; and raw meat on a roasting stick held by a campfire browns, cooks and at last chars.
/// </summary>
public sealed partial class PlayScene
{
    const float HighFiveReach = 30, JoinInReach = 70;
    float _lastEmoteT;
    float _strumT;
    int _strumBeat, _song;
    float _sizzleT, _hicT = 6;
    int _lastHighFiveDay = -1;
    readonly HashSet<int> _highFived = new();

    static readonly int[][] Progressions =
    {
        new[] { 0, 1, 2, 3 }, new[] { 2, 3, 0, 1 }, new[] { 1, 5, 4, 0 }, new[] { 5, 7, 1, 5 },
        new[] { 2, 6, 2, 6 }, new[] { 4, 0, 1, 5 }, new[] { 0, 2, 3, 1 }, new[] { 3, 0, 1, 2 },
    };

    // Down, rest, down, up, rest, up, down, up: one bar of eighths, two seconds long.
    static readonly int[] StrumPattern = { 1, 0, 1, 2, 0, 2, 1, 2 };

    /// <summary>The farmer acts out an emote picked on the wheel.</summary>
    void DoEmote(Emote e)
    {
        if (e == Emote.Wave)
        {
            WaveHello();
            return;
        }
        if (e == Emote.HighFive && HighFivePartner() is { } partner)
        {
            // Face each other first, then up go the hands.
            var d = partner - _player.Pos;
            _player.Dir = Math.Abs(d.X) >= Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        }
        _player.DoEmote(e);
        _lastEmoteT = 0;
        TellQuests(e);
        if (e == Emote.Guitar) StartSong();
        foreach (var v in PeopleHere)
        {
            if (!v.Visible) continue;
            float dist = Vector2.Distance(v.Pos, _player.Pos);
            if (e == Emote.HighFive)
            {
                if (dist > HighFiveReach || v.Sitting) continue;
                v.Act(Emote.HighFive, _player.Pos);
                Voice(v.Data, 0.45f, v.Pos);
                // A high five a day warms a neighbour to you.
                if (_lastHighFiveDay != _s.Clock.Day) { _highFived.Clear(); _lastHighFiveDay = _s.Clock.Day; }
                if (_highFived.Add(v.Data.Id)) _s.Befriend(v.Data, 4);
                break;
            }
            // Others nearby join in with the merry ones, and bow back.
            if (dist > JoinInReach) continue;
            var answer = e switch
            {
                Emote.Dance => Emote.Dance, Emote.Cheer => Emote.Clap, Emote.Clap => Emote.Clap, Emote.Bow => Emote.Bow,
                Emote.Laugh => Emote.Laugh, Emote.Happy => Emote.Clap, Emote.Love => Emote.Happy, Emote.Salute => Emote.Salute,
                Emote.Flex => Emote.Clap, Emote.Cry => Emote.Shrug, Emote.Angry => Emote.Shrug, Emote.Guitar or Emote.Fiddle => Emote.Dance,
                _ => Emote.None,
            };
            if (answer == Emote.None) continue;
            v.Act(answer, _player.Pos, 0.35f + (v.Data.Id % 5) * 0.12f);
        }
    }

    /// <summary>Who's near enough to have seen it: some quests want a dance with somebody, or a song for them.</summary>
    void TellQuests(Emote e)
    {
        if (e == Emote.Fiddle) e = Emote.Guitar;   // (a song's a song)
        _s.Signal("emote:" + e);
        float reach = e == Emote.HighFive ? HighFiveReach : JoinInReach;
        foreach (var v in PeopleHere)
            if (v.Visible && Vector2.Distance(v.Pos, _player.Pos) <= reach) _s.Signal($"emote:{e}@{v.Data.BondKey}");
        if (!_s.World.IsInterior && _witch != null && Vector2.Distance(_witch.Pos, _player.Pos) <= reach) _s.Signal($"emote:{e}@witch");
    }

    /// <summary>Where the nearest farmer or villager close enough for a high five stands, or null.</summary>
    Vector2? HighFivePartner()
    {
        Vector2? best = null;
        float bestD = HighFiveReach;
        foreach (var f in _farmers.Values)
        {
            if (!f.Ready || !f.Placed || !Here(f)) continue;
            float d = Vector2.Distance(f.Actor.Pos, _player.Pos);
            if (d < bestD) { bestD = d; best = f.Actor.Pos; }
        }
        foreach (var v in PeopleHere)
        {
            if (!v.Visible || v.Sitting) continue;
            float d = Vector2.Distance(v.Pos, _player.Pos);
            if (d < bestD) { bestD = d; best = v.Pos; }
        }
        return best;
    }

    /// <summary>
    /// A friend's farmer started an emote: if it's a high five and our farmer stands right there
    /// with nothing to do, up goes our hand too.
    /// </summary>
    void FriendEmoted(Player friend, Emote e)
    {
        if (e != Emote.HighFive || _mode != Mode.Playing) return;
        if (Vector2.Distance(friend.Pos, _player.Pos) > HighFiveReach + 4) return;
        if (_player.Posing == Player.Pose.Emote || _player.Busy || _player.InAir || _player.Moving) return;
        var d = friend.Pos - _player.Pos;
        _player.Dir = Math.Abs(d.X) >= Math.Abs(d.Y) ? (d.X < 0 ? 2 : 3) : (d.Y < 0 ? 1 : 0);
        _player.DoEmote(Emote.HighFive);
        _lastEmoteT = 0;
    }

    /// <summary>
    /// Using a pastime item in hand: a cigarette, the guitar or the roasting stick. (Beer is drunk
    /// like food; see <see cref="Drank"/>.) Returns true if the item was one of them.
    /// </summary>
    bool UsePastime(ItemDef item, bool pressed)
    {
        switch (item.Id)
        {
            case "cigarette":
                if (!pressed) return true;
                if (_player.Smoking > 0)
                {
                    _hud.Notice("You've one lit already.", 1.4f);
                    return true;
                }
                _s.Inventory.RemoveFromSlot(_s.Inventory.Selected, 1);
                _player.Smoking = 75;
                _player.SinceDrag = 99;
                Sfx("lighter", 0.45f);
                TakeDrag();
                _useCooldown = 0.5f;
                return true;
            case "guitar":
                if (!pressed) return true;
                if (_player.Posing == Player.Pose.Emote && _player.Emoting == Emote.Guitar) _player.DoEmote(Emote.None);
                else DoEmote(Emote.Guitar);
                _useCooldown = 0.3f;
                return true;
            case "roasting_stick":
                if (!pressed) return true;
                UseRoastingStick();
                _useCooldown = 0.3f;
                return true;
        }
        return false;
    }

    void UseRoastingStick()
    {
        if (_player.Skewer == null)
        {
            // Spear the first raw meat in the bag.
            var meat = _s.Inventory.Slots.FirstOrDefault(st => st != null && ItemDb.Get(st.Id).Kind == ItemKind.Meat);
            if (meat == null)
            {
                Sfx("fail", 0.5f);
                _hud.Notice("You've no raw meat to roast. Hunt in the woods, or buy some from Brannock.", 2.4f);
                return;
            }
            _s.Inventory.Remove(meat.Id, 1);
            _player.Skewer = meat.Id;
            _player.Roast = 0;
            Sfx("pickup", 0.5f);
            _hud.Notice($"{ItemDb.Get(meat.Id).Name} on the stick. Hold it by a campfire.", 2.2f);
            return;
        }
        string got;
        int count = 1;
        if (_player.Roast < 0.35f) got = _player.Skewer;
        else if (_player.Roast < 1) { got = "roast_meat"; }
        else if (_player.Roast < Player.Burnt)
        {
            got = _player.Skewer switch { "venison" => "steak", "boar_meat" => "roast_meat", _ => "roast_meat" };
            if (_player.Skewer == "boar_meat") count = 2;
        }
        else got = "charred_meat";
        if (_s.Inventory.Add(got, count) == count)
        {
            _hud.Notice("Your bag is full.", 1.6f);
            return;
        }
        if (_player.Roast is >= 1 and < Player.Burnt) _s.Signal("roasted", 1, got);
        string note = got == _player.Skewer ? "Still raw: back in the bag it goes."
            : got == "charred_meat" ? "Charred black. Oh well."
            : _player.Roast < 1 ? "A little underdone, but it'll do." : $"Roasted just right: {ItemDb.Get(got).Name}!";
        _player.Skewer = null;
        _player.Roast = 0;
        Sfx(got == "charred_meat" ? "fail" : "pickup", 0.6f);
        Parts.ItemPop(_player.Pos - new Vector2(0, 16), got);
        _hud.Notice(note, 2f);
    }

    /// <summary>A beer went down: the mug at the lips, a gulp, an "ahh", and a little sway for a while.</summary>
    void Drank(string item)
    {
        StartEating(item);
        _player.Tipsy = Math.Min(180, _player.Tipsy + 50);
        _hicT = 8;
    }

    /// <summary>How far along the farmer's bite, sip or drag was last frame, for its sounds.</summary>
    float _lastMouthT;

    /// <summary>A drag on the cigarette: hand to the mouth, or, with the hands full or sitting comfortably, without one.</summary>
    void TakeDrag()
    {
        _player.ToMouth(Emote.Puff);
        _lastMouthT = 0;
    }

    float _songHintT;

    /// <summary>
    /// Keeps the farmer in place while they play the guitar: a song goes on until a button says otherwise. Eating,
    /// drinking and smoking keep nobody from running. Returns true while they stand still.
    /// </summary>
    bool HoldStill(float dt, Vector2 move)
    {
        _songHintT = Math.Max(0, _songHintT - dt);
        if (!_player.Rooted) return false;
        bool stop = In.InteractPressed || In.UsePressed || In.JumpPressed || In.RollPressed || In.LeftPressed && !MouseOnHud;
        if (stop && !_useLocked)
        {
            _player.DoEmote(Emote.None);
            _useLocked = _interactUsed = true;
            _useCooldown = 0.3f;
        }
        else if (move.LengthSquared() > 0.3f && _songHintT <= 0)
        {
            _songHintT = 5;
            _hud.Notice($"You're playing. Press E to put the {(_player.Emoting == Emote.Fiddle ? "fiddle" : "guitar")} down.", 2.2f);
        }
        return true;
    }

    void StartSong()
    {
        _song = _rng.Next(Progressions.Length);
        _strumT = 0;
        _strumBeat = 0;
    }

    /// <summary>For screenshots: the farmer running one way (0 to 3), eating, drinking or smoking over and over.</summary>
    void DevOnTheGo(string what, int dir)
    {
        _botMove = Player.DirOffset(dir).ToVector2();
        _devRun = what;
        _player.Smoking = what == "smoke" ? 60 : 0;
        _s.Inventory.Selected = Math.Max(0, Array.FindIndex(_s.Inventory.Slots, st => st == null));
        _s.Clock.Minutes = 11 * 60;
    }

    string? _devRun;
    bool _devEmoteLoop;

    /// <summary>For screenshots: a crowd of farmers, each acting out one of the emotes over and over, and the farmer smoking and strumming.</summary>
    void DevEmotes(string menu)
    {
        _s.Clock.Minutes = 11 * 60;
        var me = _player.Pos;
        var list = Emotes.Wheel.Select(d => d.Id).Concat(new[] { Emote.Drink, Emote.Puff, Emote.Guitar }).ToArray();
        int cols = 5;
        me += new Vector2(60, 0);
        for (int i = 0; i < list.Length; i++)
        {
            var look = Appearance.Random(new Random(i * 7 + 3));
            var f = new Farmhand
            {
                Id = (byte)(i + 1), Name = Emotes.Get(list[i]).Name, NameColor = i % NameColors.Count, Look = look, Ready = true,
                State = new PlayerState { Location = _s.World.BuildingId, X = me.X + (i % cols - 2) * 40 - 60, Y = me.Y - 70 + i / cols * 46, Dir = (byte)(i % 4 == 3 ? 3 : 0), Emote = (byte)list[i], EmoteCount = 1, Extra = (byte)(list[i] == Emote.Puff ? 1 : 0) },
            };
            _farmers[f.Id] = f;
        }
        _player.Pos = me + new Vector2(80, 40);
        _devEmoteLoop = true;
        if (menu == "emotewheel")
        {
            OpenWheel();
            _wheel.OpenEmotes();
            _wheel.Pinned = 3;
        }
        if (menu == "roast")
        {
            _s.Inventory.Add("roasting_stick", 1);
            _s.Inventory.Add("venison", 2);
            _s.Inventory.Selected = Array.FindIndex(_s.Inventory.Slots, st => st?.Id == "roasting_stick");
            _player.Skewer = "venison";
            _player.Roast = 0.8f;
            _player.Dir = 3;
            int tx = (int)(_player.Pos.X / World.Tile) + 1, ty = (int)(_player.Pos.Y / World.Tile);
            _s.World.ObjectAt(tx, ty) = WorldObject.Placed("campfire");
        }
    }

    void UpdatePastimes(float dt)
    {
        if (_devRun != null && _player.Mouth == Emote.None)
        {
            if (_devRun == "smoke") { if (_player.SinceDrag > 1.7f) TakeDrag(); }
            else StartEating(_devRun switch { "beer" => "beer", "potion" => "swift_draught", _ => "bread" });
        }
        if (_devEmoteLoop)
        {
            foreach (var f in _farmers.Values)
                if (f.Actor.Posing != Player.Pose.Emote && f.Actor.Mouth == Emote.None && f.State.Emote != 0) f.State.EmoteCount++;
            UpdateFarmers(dt);
        }
        // The farmer's own emote sounds.
        if (_player.Posing == Player.Pose.Emote)
        {
            float t = _player.EmoteT;
            foreach (var (name, vol) in Emotes.SoundsBetween(_player.Emoting, _lastEmoteT, t)) Sfx(name, vol, 0.06f);
            if (_player.Emoting == Emote.Guitar) Strum(dt, _player.Pos, 1f);
            _lastEmoteT = t;
        }
        // What's at the mouth: bites with crumbs, gulps, a breath of smoke let out.
        if (_player.Mouth != Emote.None)
        {
            float t = _player.MouthT;
            foreach (var (name, vol) in Emotes.SoundsBetween(_player.Mouth, _lastMouthT, t)) Sfx(name, vol, 0.06f);
            if (_player.Mouth == Emote.Puff && _lastMouthT < 1.0f && t >= 1.0f && _rng.Next(8) == 0) Sfx("cough", 0.4f);
            if (_player.Mouth == Emote.Eat && (int)(_lastMouthT / 0.25f) != (int)(t / 0.25f)) Crumbs(_player);
            _lastMouthT = t;
        }
        // A drag now and then with a cigarette lit, whatever the feet are doing.
        if (_player.Smoking > 1 && _player.SinceDrag > 7 && _player.Mouth == Emote.None && !_player.Swimming
            && _player.Posing is not (Player.Pose.Emote or Player.Pose.Wave or Player.Pose.Lie)) TakeDrag();
        if (_player.Smoking is > 0 and < 0.05f) _hud.Notice("The cigarette's burnt down.", 1.6f);
        // A hiccup or two after a few beers.
        if (_player.Tipsy > 40)
        {
            _hicT -= dt;
            if (_hicT <= 0)
            {
                _hicT = 5 + (float)_rng.NextDouble() * 6;
                Sfx("hic", 0.45f, 0.1f);
                _player.Bounce.Kick(1.4f);
            }
        }
        UpdateRoast(dt);
        // Other farmers' guitars, heard where they stand.
        foreach (var f in _farmers.Values)
            if (f.Ready && f.Placed && Here(f) && f.Actor.Posing == Player.Pose.Emote)
            {
                float t0 = f.LastEmoteT, t1 = f.Actor.EmoteT;
                foreach (var (name, vol) in Emotes.SoundsBetween(f.Actor.Emoting, t0, t1)) SfxAt(name, f.Actor.Pos, vol);
                f.LastEmoteT = t1;
            }
            else if (f.Ready && f.Placed && Here(f) && f.Actor.Mouth != Emote.None)
            {
                float t0 = f.LastMouthT, t1 = f.Actor.MouthT;
                foreach (var (name, vol) in Emotes.SoundsBetween(f.Actor.Mouth, t0, t1)) SfxAt(name, f.Actor.Pos, vol * 0.6f);
                if (f.Actor.Mouth == Emote.Eat && (int)(t0 / 0.25f) != (int)(t1 / 0.25f)) Crumbs(f.Actor);
                f.LastMouthT = t1;
            }
        // Villagers' claps and laughs.
        foreach (var v in _villagerActors)
        {
            if (v.Acting == Emote.None) continue;
            foreach (var (name, vol) in Emotes.SoundsBetween(v.Acting, v.ActT - dt, v.ActT)) SfxAt(name, v.Pos, vol * 0.7f);
        }
    }

    /// <summary>Crumbs from a bite.</summary>
    void Crumbs(Player who) => Parts.Burst(who.Pos - new Vector2(0, 14 + who.Z), Hex(0xE8C890), 4, 25, 30, 1);

    /// <summary>Plays the guitar's strums on the beat: a chord a bar, down and up strokes.</summary>
    void Strum(float dt, Vector2 at, float volume)
    {
        _strumT += dt;
        while (_strumT >= 0.25f)
        {
            _strumT -= 0.25f;
            var prog = Progressions[_song % Progressions.Length];
            int chord = prog[(_strumBeat / 8) % prog.Length];
            int stroke = StrumPattern[_strumBeat % 8];
            if (stroke == 1) SfxAt($"strum{chord}", at, 0.55f * volume, 0.01f);
            else if (stroke == 2) SfxAt($"strumup{chord}", at, 0.4f * volume, 0.01f);
            _strumBeat++;
            if (_strumBeat % 32 == 0 && _rng.Next(3) == 0) _song = _rng.Next(Progressions.Length);
        }
    }

    /// <summary>Meat on the stick cooks while its tip is over a campfire: it browns, sizzles and smokes, then chars.</summary>
    void UpdateRoast(float dt)
    {
        if (_player.Skewer == null || _s.SelectedItem?.Id != "roasting_stick" || _player.Posing == Player.Pose.Emote) return;
        var tip = _player.StickTip;
        if (!NearFire(tip)) return;
        float before = _player.Roast;
        _player.Roast += dt / 8f;
        _sizzleT -= dt;
        if (_sizzleT <= 0)
        {
            _sizzleT = 1.1f;
            SfxAt("sizzle", tip, 0.4f);
        }
        if (_rng.NextDouble() < dt * 6) Parts.Smoke(tip - new Vector2(0, 2), _player.Roast > 1.3f ? 0.9f : 0.5f, _player.Roast > 1.3f ? Hex(0x5A5A60) : null);
        if (_rng.NextDouble() < dt * 3) Parts.Ember(tip);
        if (before < 1 && _player.Roast >= 1)
        {
            Sfx("select", 0.5f);
            Parts.Sparkle(tip - new Vector2(0, 4), Hex(0xFFD860), 3);
            _hud.Notice("Roasted! Press C to take it off the stick.", 2.4f);
        }
        if (before < Player.Burnt - 0.25f && _player.Roast >= Player.Burnt - 0.25f) _hud.Notice("It's starting to burn!", 1.6f);
        if (before < Player.Burnt && _player.Roast >= Player.Burnt) Sfx("fail", 0.5f);
    }

    /// <summary>Whether a point (in world pixels) is over or right beside a campfire or a hearth.</summary>
    bool NearFire(Vector2 p)
    {
        int tx = (int)(p.X / World.Tile), ty = (int)(p.Y / World.Tile);
        var w = _s.World;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = tx + dx, y = ty + dy;
                if (!w.InBounds(x, y)) continue;
                var o = w.ObjectAt(x, y);
                if (o.Type != ObjType.Placed || o.Item is not ("campfire" or "fireplace" or "brazier")) continue;
                var fire = new Vector2(x * World.Tile + 8, y * World.Tile + 6);
                if (Vector2.Distance(fire, p) < 20) return true;
            }
        return false;
    }

    /// <summary>The roasting stick's doneness, as a little bar over the farmer's head while it's on.</summary>
    void DrawRoastMeter(Microsoft.Xna.Framework.Graphics.SpriteBatch sb)
    {
        if (_player.Skewer == null || _s.SelectedItem?.Id != "roasting_stick") return;
        var at = ToScreen(_player.Pos - new Vector2(10, 40 + _player.Z));
        var r = new Rectangle((int)MathF.Round(at.X), (int)MathF.Round(at.Y), 20, 4);
        sb.Fill(r, Hex(0x2B1D14));
        float k = Math.Clamp(_player.Roast / Player.Burnt, 0, 1);
        // Raw, the sweet spot (cooked), then burnt.
        int cooked = (int)(18 / Player.Burnt), burnt = (int)(18 * (Player.Burnt - 0.25f) / Player.Burnt);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, cooked, 2), Hex(0x8A3A3A));
        sb.Fill(new Rectangle(r.X + 1 + cooked, r.Y + 1, burnt - cooked, 2), Hex(0x6E9A3A));
        sb.Fill(new Rectangle(r.X + 1 + burnt, r.Y + 1, 18 - burnt, 2), Hex(0x3A2A22));
        int x = r.X + 1 + (int)(k * 17);
        sb.Fill(new Rectangle(x, r.Y - 1, 1, 6), Hex(0xFFF3D6));
    }
}
