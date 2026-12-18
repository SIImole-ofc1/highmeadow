using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;

namespace Highmeadow.Scenes;

/// <summary>
/// The owner: the account the relay marks as Highmeadow's owner has the cheat window in every world, and
/// its Admin tab: gold, items, powers, healing, monsters, trips and sending home, for any farmer in the
/// world. With friends about it's all done openly: every command is told to everyone in the chat. The
/// host's game carries commands out, and only for the farmer the relay says is the owner.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Powers the owner gave this farmer, until they go home.</summary>
    readonly HashSet<AdminPower> _powers = new();

    /// <summary>On the owner's game: the powers handed out, so the Admin tab can offer to take them back.</summary>
    readonly HashSet<(byte Id, AdminPower Power)> _given = new();

    /// <summary>This farmer is the owner: as the relay says when playing together, as the saved sign-in says alone.</summary>
    bool IsOwner => _net is { Open: true } net ? net.MyOwner : _g.Settings.SignedIn && _g.Settings.AccountOwner;

    /// <summary>The cheat window opens: a creative world, the owner, or a farmer the owner gave it to.</summary>
    bool CheatsOn => _s.IsCreative || IsOwner || _powers.Contains(AdminPower.Cheats);

    /// <summary>Nothing hurts this farmer: the cheat window's switch, or the owner's gift.</summary>
    bool Unhurt => (CheatsOn && _s.Cheats.Unhurt) || _powers.Contains(AdminPower.Unhurt);

    byte MyNetId => _net?.MyId ?? 0;

    AccountPanel? _accountPanelMade;
    /// <summary>Signing in from the invite panel, to open the world to friends.</summary>
    AccountPanel _accountPanel => _accountPanelMade ??= new AccountPanel(_g);

    static readonly string[] PowerTitles = { "flying", "double speed", "can't-be-hurt", "the cheat window" };

    IReadOnlyList<CheatWindow.Farmer> AdminFarmers()
    {
        var list = new List<CheatWindow.Farmer> { new(MyNetId, MyName, IsOwner, true, !IsGuest) };
        foreach (var f in ReadyFarmers.OrderBy(f => f.Id))
            list.Add(new(f.Id, f.Name, f.Owner, false, IsGuest && f.Id == 0));
        return list;
    }

    string NameOf(byte id) => id == MyNetId ? MyName : _farmers.TryGetValue(id, out var f) ? f.Name : "someone";

    /// <summary>The cheat window asked for a command: done here, or sent to the host to do.</summary>
    void AskAdmin(AdminAction a, byte target, int arg, string text = "")
    {
        if (a == AdminAction.Give) text = _s.SelectedItem?.Id ?? "";
        if (a == AdminAction.Bring && arg == 0)
        {
            GoTo(target);
            return;
        }
        if (a == AdminAction.Power)
        {
            var p = (AdminPower)arg;
            bool on = !_given.Contains((target, p));
            if (on) _given.Add((target, p));
            else _given.Remove((target, p));
            arg = (int)p | (on ? 0x100 : 0);
        }
        if (IsGuest)
        {
            // The world's switches show at once here; the host's game makes them so for everyone.
            if (a == AdminAction.StopClock) _s.Cheats.StopClock = arg != 0;
            if (a == AdminAction.NoMonsters) _s.Cheats.NoMonsters = arg != 0;
            _net!.Send(Wire.Message(Op.Admin, w =>
            {
                w.Write((byte)a);
                w.Write(target);
                w.Write(arg);
                w.Write(text);
            }));
            return;
        }
        HostAdmin(MyNetId, a, target, arg, text);
    }

    /// <summary>
    /// The host's game carries out a command, if the farmer who sent it is the owner (or it's a creative
    /// world's own switch), and tells everyone.
    /// </summary>
    void HostAdmin(byte by, AdminAction a, byte target, int arg, string text)
    {
        bool world = target == 255;
        bool owner = by == MyNetId ? IsOwner : _farmers.TryGetValue(by, out var sender) && sender.Owner;
        if (!owner && !(world && _s.IsCreative && a != AdminAction.Announce)) return;
        string who = NameOf(by);
        bool told = Together;
        if (world)
        {
            string? news = WorldCommand(a, arg, text, who);
            if (IsHosting) _net!.Broadcast(ClockMessage());
            if (news != null && told) Announce(news, crown: owner);
            return;
        }
        string them = NameOf(target);
        switch (a)
        {
            case AdminAction.Spawn:
            {
                var kind = (MonsterKind)arg;
                var (pos, outdoors) = target == MyNetId ? (_player.Pos, _s.World.BuildingId == 0)
                    : _farmers.TryGetValue(target, out var tf) ? (new Vector2(tf.State.X, tf.State.Y), tf.State.Location == 0) : (Vector2.Zero, false);
                if (!outdoors || !SummonNear(pos, kind))
                {
                    if (by == MyNetId) _hud.Notice($"{them} needs to be out in the valley for that.");
                    return;
                }
                if (told) Announce($"{who} summoned a {kind.ToString().ToLowerInvariant()} beside {them}!");
                else _hud.Notice($"A {kind.ToString().ToLowerInvariant()} appears!");
                return;
            }
            case AdminAction.Kick:
                if (!IsHosting || target == 0 || !_farmers.ContainsKey(target)) return;
                _net!.Kick(target, $"{who} sent you home.");
                Announce($"{who} sent {them} home.");
                return;
        }
        // Bringing: to where the owner is standing.
        var at = by == MyNetId ? (_player.Pos, _s.World.BuildingId)
            : _farmers.TryGetValue(by, out var bf) ? (new Vector2(bf.State.X, bf.State.Y), bf.State.Location) : (Vector2.Zero, -1);
        if (target == MyNetId) ApplyAdmin(a, arg, text, at.Item1, at.Item2, who);
        else if (IsHosting && _farmers.ContainsKey(target))
            _net!.SendTo(target, Wire.Message(Op.AdminDo, w =>
            {
                w.Write((byte)a);
                w.Write(arg);
                w.Write(text);
                w.Write(at.Item1.X);
                w.Write(at.Item1.Y);
                w.Write(at.Item2);
                w.Write(who);
            }));
        else return;
        if (!told) return;
        string? line = a switch
        {
            AdminAction.Gold => $"{who} gave {them} {arg:N0} gold.",
            AdminAction.Give when ItemDb.Exists(text) => $"{who} gave {them} a stack of {ItemDb.Get(text).Name}.",
            AdminAction.Power => (arg & 0x100) != 0
                ? $"{who} gave {them} {PowerTitles[Math.Clamp(arg & 0xFF, 0, 3)]}."
                : $"{who} took {PowerTitles[Math.Clamp(arg & 0xFF, 0, 3)]} back from {them}.",
            AdminAction.Heal => $"{who} healed {them}.",
            AdminAction.LevelUp => $"{who} gave {them} a level.",
            AdminAction.Bring => $"{who} brought {them} over.",
            _ => null,
        };
        if (line != null) Announce(line);
    }

    /// <summary>A change to the world itself. Returns what to tell everyone.</summary>
    string? WorldCommand(AdminAction a, int arg, string text, string who)
    {
        var c = _s.Cheats;
        switch (a)
        {
            case AdminAction.Hour:
            {
                // An hour at a time, round the clock from 6 am to 5 am.
                int step = Math.Sign(arg) == 0 ? 1 : Math.Sign(arg);
                int hour = (_s.Clock.Minutes / 60 + step - 6 + 24) % 24 + 6;
                _s.Clock.Minutes = Math.Clamp(hour * 60, GameClock.DayStart, GameClock.NightEnd - GameClock.MinutesPerTick);
                int h = _s.Clock.Minutes / 60 % 24;
                return $"{who} turned the clock to {(h % 12 == 0 ? 12 : h % 12)} {(h < 12 ? "am" : "pm")}.";
            }
            case AdminAction.StopClock:
                c.StopClock = arg != 0;
                return c.StopClock ? $"{who} stopped the clock." : $"{who} started the clock again.";
            case AdminAction.Weather:
                _s.Weather = (Weather)(((int)_s.Weather + (arg < 0 ? 2 : 1)) % 3);
                return _s.Weather switch
                {
                    Weather.Rain => $"{who} called the rain.",
                    Weather.Snow => $"{who} called the snow.",
                    _ => $"{who} cleared the sky.",
                };
            case AdminAction.NoMonsters:
                c.NoMonsters = arg != 0;
                return c.NoMonsters ? $"{who} sent the night monsters away." : $"{who} let the night monsters back.";
            case AdminAction.GrowCrops:
            {
                int n = GrowAllCrops();
                _hud.Notice(n > 0 ? $"{n} crops are ready to harvest." : "Nothing is growing in the ground yet.");
                Sfx(n > 0 ? "bloom" : "fail", 0.6f);
                return n > 0 ? $"{who} ripened every crop." : null;
            }
            case AdminAction.Announce:
            {
                var clean = new string(text.Where(ch => !char.IsControl(ch)).Take(MaxChat).ToArray()).Trim();
                if (clean.Length == 0) return null;
                Announce($"{who}: {clean}", banner: true);
                return null;
            }
        }
        return null;
    }

    /// <summary>The owner did something for this farmer.</summary>
    void ApplyAdmin(AdminAction a, int arg, string text, Vector2 at, int location, string by)
    {
        bool self = by == MyName;
        switch (a)
        {
            case AdminAction.Gold:
                _s.Gold += Math.Max(0, arg);
                _hud.Notice(self ? $"+{arg:N0} gold" : $"{by} gave you {arg:N0} gold!");
                Sfx("coin", 0.8f);
                break;
            case AdminAction.Give:
                if (!ItemDb.Exists(text)) return;
                var d = ItemDb.Get(text);
                int got = Creative.Give(_s, d, one: false);
                _hud.Notice(got > 0 ? (self ? $"+{got} {d.Name}" : $"{by} gave you {got} {d.Name}!") : "Your backpack is full.");
                Sfx(got > 0 ? "pickup" : "fail", 0.7f);
                break;
            case AdminAction.Power:
            {
                var p = (AdminPower)(arg & 0xFF);
                bool on = (arg & 0x100) != 0;
                if (on) _powers.Add(p);
                else _powers.Remove(p);
                string title = PowerTitles[Math.Clamp((int)p, 0, 3)];
                _hud.Notice(on
                    ? (self ? $"You have {title}." : $"{by} gave you {title}!") + (p == AdminPower.Cheats ? " Press / to open it." : "")
                    : self ? $"No more {title}." : $"{by} took {title} back.", 4);
                Sfx(on ? "levelup" : "menu", 0.6f);
                break;
            }
            case AdminAction.Heal:
                _s.Health = _s.MaxHealth;
                _s.Energy = _s.MaxEnergy;
                _s.Mana = _s.MaxMana;
                _hud.Notice(self ? "Healed." : $"{by} healed you.");
                Sfx("heal", 0.7f);
                Parts.Sparkle(_player.Pos - new Vector2(0, 10), new Color(255, 120, 140), 12);
                break;
            case AdminAction.LevelUp:
                _s.GainXp(Math.Max(1, Skills.XpToNext(_s.Level) - _s.Xp), _player.Tile.X, _player.Tile.Y, _ev);
                HandleEvents();
                break;
            case AdminAction.Bring:
                if (location != 0 || _s.World.BuildingId != 0)
                {
                    _hud.Notice($"{by} wanted to bring you over: step outdoors first.");
                    return;
                }
                MoveTo(at);
                break;
        }
    }

    /// <summary>The owner goes straight to a farmer out in the valley.</summary>
    void GoTo(byte target)
    {
        if (!_farmers.TryGetValue(target, out var f) || f.State.Location != 0 || _s.World.BuildingId != 0)
        {
            _hud.Notice("You both need to be out in the valley for that.");
            Sfx("fail", 0.5f);
            return;
        }
        MoveTo(new Vector2(f.State.X + 16, f.State.Y));
        CloseCheats();
    }

    void MoveTo(Vector2 at)
    {
        var w = _s.Outdoors;
        var tile = new Point((int)MathF.Floor(at.X / World.Tile), (int)MathF.Floor(at.Y / World.Tile));
        if (Standable(w, tile) is not { } spot) return;
        _s.GrowValleyNear(spot.X);
        _player.PlaceAt(spot.X, spot.Y, 0);
        SnapCamera();
        _view.Ambient.Reset(_cam);
        _placeName = CurrentPlace();
        Sfx("arrive", 0.8f);
        Parts.Sparkle(_player.Pos - new Vector2(0, 8), Color.White, 10);
    }

    /// <summary>A monster the owner called up, a few steps from a farmer. It stays out in daylight.</summary>
    bool SummonNear(Vector2 at, MonsterKind kind)
    {
        var w = _s.Outdoors;
        var list = _outdoorMonsters ?? _monsters;
        for (int i = 0; i < 24; i++)
        {
            float angle = (float)(_rng.NextDouble() * Math.PI * 2), d = 40 + (float)_rng.NextDouble() * 40;
            var p = at + new Vector2(MathF.Cos(angle) * d, MathF.Sin(angle) * d * 0.7f);
            int tx = (int)MathF.Floor(p.X / 16), ty = (int)MathF.Floor(p.Y / 16);
            if (!w.InBounds(tx, ty) || w.IsSolid(tx, ty) || w.GroundAt(tx, ty) is Ground.Water or Ground.Cliff) continue;
            var m = MakeMonster(kind, new Vector2(tx * 16 + 8, ty * 16 + 10));
            m.Summoned = true;
            list.Add(m);
            if (_s.World.BuildingId == 0) Parts.Sparkle(m.Pos - new Vector2(0, 8), new Color(190, 120, 255), 14);
            return true;
        }
        return false;
    }

    /// <summary>A line for everyone's chat, from the host's game: the owner's doings carry their crown.</summary>
    void Announce(string text, bool crown = true, bool banner = false)
    {
        SayToChat(text, system: true, crown: crown);
        if (banner) _hud.Notice(text, 6);
        if (IsHosting)
            _net!.Broadcast(Wire.Message(Op.Notice, w =>
            {
                w.Write((byte)((crown ? 1 : 0) | (banner ? 2 : 0)));
                w.Write(text);
            }));
    }

    float _adminTestT;

    /// <summary>A test run (--admintest): a few seconds after a friend arrives, the owner gives, powers up, summons and announces.</summary>
    void DevAdminTest(float dt)
    {
        if (!_g.Dev.AdminTest || !IsHosting || _adminTestT < 0 || ReadyFarmers.FirstOrDefault(f => f.State.X > -9000) is not { } f) return;
        _adminTestT += dt;
        if (_adminTestT < 3) return;
        _adminTestT = -1;
        AskAdmin(AdminAction.Gold, f.Id, 1000);
        AskAdmin(AdminAction.Power, f.Id, (int)AdminPower.Fly);
        AskAdmin(AdminAction.Spawn, f.Id, (int)MonsterKind.Slime);
        AskAdmin(AdminAction.Announce, 255, 0, "Welcome to the valley!");
    }

    /// <summary>The messages of this file, on either side.</summary>
    bool HandleAdmin(Op op, byte from, BinaryReader r)
    {
        switch (op)
        {
            case Op.Admin when IsHosting:
            {
                var a = (AdminAction)r.ReadByte();
                byte target = r.ReadByte();
                int arg = r.ReadInt32();
                string text = r.ReadString();
                HostAdmin(from, a, target, arg, text);
                return true;
            }
            case Op.AdminDo when IsGuest:
            {
                var a = (AdminAction)r.ReadByte();
                int arg = r.ReadInt32();
                string text = r.ReadString();
                var at = new Vector2(r.ReadSingle(), r.ReadSingle());
                int location = r.ReadInt32();
                string by = r.ReadString();
                ApplyAdmin(a, arg, text, at, location, by);
                return true;
            }
            case Op.Notice when IsGuest:
            {
                byte flags = r.ReadByte();
                string text = r.ReadString();
                SayToChat(text, system: true, crown: (flags & 1) != 0);
                if ((flags & 2) != 0) _hud.Notice(text, 6);
                return true;
            }
        }
        return false;
    }
}
