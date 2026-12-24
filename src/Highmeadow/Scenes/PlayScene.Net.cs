using System.Diagnostics;
using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Net;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Multiplayer: up to eight farmers in one world, joined by a code through the relay. The host's game
/// runs the world (time, weather, nights, growth); each farmer has their own bag, gold and level. Every
/// game shares what changed on the land (soil, crops, trees, rocks, placed things, chests, things on the
/// ground, buildings) and where its farmer is; the host passes friends' news on to the others.
/// Night monsters, animals and villagers are still each farmer's own.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>Another farmer in the world, as this game sees them.</summary>
    sealed class Farmhand
    {
        public byte Id;
        public string Name = "";
        public string ClientId = "";
        public Appearance Look = new();
        public PlayerState State;
        /// <summary>Host: the farmer is made and the world has been sent. Guest: always.</summary>
        public bool Ready;
        public bool InBed;
        public readonly Player Actor = new();
        public bool Placed;
        public byte LastSwing;
        public byte LastEmote;
        public float LastEmoteT, LastMouthT;
        /// <summary>They've just got a level.</summary>
        public bool Grew;
        public string? Said;
        public float SaidT;
        /// <summary>The relay says this farmer is Highmeadow's owner: a gold crown over their name.</summary>
        public bool Owner;
        /// <summary>Their account, as the relay checked it.</summary>
        public string Account = "";
        /// <summary>The colour they picked for their name (the owner's is gold whatever this says).</summary>
        public int NameColor = NameColors.Default;
    }

    sealed class ChatLine
    {
        public string Name = "", Text = "";
        public float Age;
        public bool System;
        /// <summary>The owner's: said by them, or something they did.</summary>
        public bool Crown;
        /// <summary>A private message between friends, from wherever they are.</summary>
        public bool Private;
        /// <summary>Who said it, for their head beside the line (none for news).</summary>
        public Appearance? Look;
        /// <summary>The colour of their name: see <c>NameColors</c>.</summary>
        public int Color = NameColors.Default;
        /// <summary>So lines said together don't shine in step.</summary>
        public float Seed;
    }

    NetSession? _net;
    readonly WorldSync _sync = new();
    readonly Dictionary<byte, Farmhand> _farmers = new();
    readonly List<ChatLine> _chat = new();
    float _netPlayersT, _netTilesT, _netSlowT, _netClockT, _netProfileT;
    bool _clockRan;
    byte _swingCount;
    bool _wasSwinging;
    string? _guestWorld, _hostName;
    int _bedCount, _bedTotal;
    HostDawn? _hostDawn;
    int _roomWanted;
    float _roomWaitT;
    string? _chatText;          // being typed; null when the chat line is closed
    string? _inviteNote;
    int _inviteFocus;
    bool _inviteFromPause;
    float _codeCopiedT;

    bool IsGuest => _net is { IsHost: false };
    bool IsHosting => _net is { IsHost: true };

    /// <summary>Other farmers are here (or this is someone else's world): the world doesn't wait for one of them.</summary>
    bool Together => IsGuest || (IsHosting && _farmers.Values.Any(f => f.Ready));

    /// <summary>This farmer's name: their account's, checked by the relay, when playing together.</summary>
    string MyName => _net is { MyAccount.Length: > 0 } net ? net.MyAccount
        : _g.Settings.SignedIn ? _g.Settings.AccountName
        : _g.Settings.PlayerName is { Length: > 0 } n ? n : IsGuest ? "Friend" : "Host";

    IEnumerable<Farmhand> ReadyFarmers => _farmers.Values.Where(f => f.Ready);

    readonly Dictionary<byte, Vector2> _walkerLast = new();

    /// <summary>The other farmers on their feet here, for the bushes they push through.</summary>
    void GatherWalkers(List<(Vector2 Feet, Vector2 Vel, float Z)> into, float dt)
    {
        into.Clear();
        foreach (var f in ReadyFarmers)
        {
            if (!f.Placed || f.State.Location != _s.World.BuildingId) continue;
            var pos = f.Actor.Pos;
            var vel = _walkerLast.TryGetValue(f.Id, out var last) && dt > 0 ? (pos - last) / dt : Vector2.Zero;
            _walkerLast[f.Id] = pos;
            into.Add((pos, vel, f.Actor.Z));
        }
    }

    // ───────────────────────── Starting ─────────────────────────

    /// <summary>A friend's game in someone else's world, straight from the join screen.</summary>
    public static PlayScene ForGuest(HighmeadowGame g, GameState s, NetSession net, SavedSpot? spot, string world, string host, bool newFarmer)
    {
        // A friend always arrives outdoors: rooms come from the host when they walk in.
        if (spot is { Location: not 0 }) spot = null;
        var scene = new PlayScene(g, s, null, spot);
        scene._net = net;
        g.Net = net;
        scene._guestWorld = world;
        scene._hostName = host;
        s.AnimalsKeptBy = host;
        scene._sync.Reset(s.Outdoors);
        if (spot == null) scene.StepAsideFromDoor(net.MyId);
        // In the chat only: a notice would sit on top of these lines.
        scene.SayToChat(newFarmer ? $"Welcome to {world}, {host}'s valley!" : $"Welcome back to {world}!", system: true);
        if (newFarmer)
        {
            scene.SayToChat("Your bag, gold and level are your own.", system: true);
            scene.SayToChat($"The land is shared with {host}.", system: true);
        }
        return scene;
    }

    /// <summary>Friends arrive by the cabin door, each on a spot of their own.</summary>
    void StepAsideFromDoor(int n)
    {
        var door = _s.Outdoors.Layout.CabinDoorFront;
        var spots = new[] { (1, 1), (-1, 1), (2, 2), (-2, 2), (0, 2), (1, 3), (-1, 3), (0, 3) };
        for (int k = 0; k < spots.Length; k++)
        {
            var (dx, dy) = spots[(n + k) % spots.Length];
            int x = door.X + dx, y = door.Y + dy;
            if (_s.Outdoors.CanStand(x, y, _s.Outdoors.LevelAt(door.X, door.Y)) && _s.Outdoors.IsClear(x, y))
            {
                _player.PlaceAt(x, y, 0);
                SnapCamera();
                return;
            }
        }
    }

    /// <summary>Opens this world to friends: a code comes back from the relay.</summary>
    void StartHosting()
    {
        if (_net != null) return;
        if (!_g.Settings.SignedIn)
        {
            _accountPanel.Open("Sign in to open your world: friends see your account name.", StartHosting);
            return;
        }
        _net = NetSession.Host(_s.Counter(CodeKey) is > 0 and var n ? JoinCode.FromNumber(n) : _g.Dev.HostCode, _g.Settings.AccountToken);
        _g.Net = _net;
        _sync.Reset(_s.Outdoors);
        foreach (var room in _s.Interiors.Values) _sync.Reset(room);
        _inviteNote = null;
    }

    const string CodeKey = "join_code";

    void StopNet(string? why)
    {
        if (_net == null) return;
        if (IsGuest) SendProfile();
        _net.Dispose();
        if (_g.Net == _net) _g.Net = null;
        _net = null;
        _farmers.Clear();
        _minimap.Friends.Clear();
        _bedCount = _bedTotal = 0;
        _powers.Clear();
        _given.Clear();
        _voice?.Dispose();
        _voice = null;
        if (why != null) _hud.Notice(why, 5);
    }

    // ───────────────────────── Every frame ─────────────────────────

    bool _devHosted;

    void UpdateNet(float dt)
    {
        FriendsTick();
        VoiceTick(dt);
        ShopsTick();
        if (_net == null && _g.Dev.HostCode != null && !_devHosted)
        {
            _devHosted = true;
            StartHosting();
        }
        if (_net == null) return;
        while (_net != null && _net.TryNext(out var e))
        {
            switch (e.Kind)
            {
                case NetEvent.Kinds.Opened:
                    _s.Counters[CodeKey] = JoinCode.ToNumber(e.Text!);
                    SayToChat($"Your world is open. Friends join with the code {JoinCode.Pretty(e.Text!)}.", system: true);
                    break;
                case NetEvent.Kinds.FriendCame:
                    break;     // they say hello next
                case NetEvent.Kinds.FriendLeft:
                    FriendLeft(e.Id);
                    break;
                case NetEvent.Kinds.Message when e.Data is { Length: > 0 }:
                    try
                    {
                        Handle(e.Id, e.Data);
                    }
                    catch (Exception ex) when (ex is EndOfStreamException or IOException or JsonException or ArgumentException or InvalidDataException)
                    {
                        Console.WriteLine("A multiplayer message couldn't be read: " + ex.Message);
                    }
                    break;
                case NetEvent.Kinds.Closed:
                    Closed(e.Text);
                    return;
            }
        }
        if (_net == null) return;

        // A new swing is counted the moment it starts, so others see every one.
        bool swinging = _player.SwingTimer > 0;
        if (swinging && !_wasSwinging) _swingCount++;
        _wasSwinging = swinging;

        DevGuestWork(dt);
        DevAdminTest(dt);
        DevSummonTest(dt);
        DevShopTest(dt);
        UpdateFarmers(dt);
        _minimap.Friends.Clear();
        foreach (var f in _farmers.Values)
            if (f.Ready && Here(f)) _minimap.Friends.Add(new Vector2(f.State.X, f.State.Y));
        if (IsHosting) HostTick(dt);
        else GuestTick(dt);

        // Away from the world in a menu, the clock still runs for everyone.
        if (Together && !_clockRan && _mode is not (Mode.FadeOut or Mode.Summary or Mode.FadeIn or Mode.Dead) &&
            !_s.Cheats.StopClock)
        {
            _s.Clock.Advance(dt);
            // The host can't hold back the dawn by sitting in a menu.
            if (IsHosting && _s.Clock.NightOver && _mode is not (Mode.Door or Mode.SleepWait))
            {
                _mode = Mode.Playing;
                StartDawn();
            }
        }
        _clockRan = false;

        foreach (var line in _chat) line.Age += dt;
        _codeCopiedT = Math.Max(0, _codeCopiedT - dt);
    }

    void Closed(string? why)
    {
        if (_net is { SignInRefused: true })
        {
            _g.Settings.SignOut();
            _g.Settings.Save();
        }
        if (IsGuest)
        {
            _net?.Dispose();
            _g.Net = null;
            _net = null;
            _g.SwitchTo(new JoinScene(_g, new TitleStage(_g), error: why ?? "The connection closed."));
            return;
        }
        StopNet(why != null ? "Friends can't join any more: " + why : null);
        _minimap.Friends.Clear();
        _inviteNote = why;
    }

    PlayerState MyState() => new()
    {
        Location = _s.World.BuildingId,
        X = _player.Pos.X,
        Y = _player.Pos.Y,
        Dir = (byte)_player.Dir,
        Flags = (_player.Moving ? PlayerState.Bits.Moving : 0)
            | (_player.Running ? PlayerState.Bits.Running : 0)
            | (_player.InAir ? PlayerState.Bits.InAir : 0)
            | (_player.Rolling ? PlayerState.Bits.Rolling : 0)
            | (_player.TorchShown ? PlayerState.Bits.TorchLit : 0)
            | (_player.Sitting ? PlayerState.Bits.Sitting : 0)
            | (_player.Posing == Player.Pose.Lie ? PlayerState.Bits.Lying : 0)
            | (_player.HurtFlash > 0 ? PlayerState.Bits.Hurt : 0),
        Holding = _player.Plays ?? (_player.Mouth is Emote.Eat or Emote.Drink or Emote.Blow ? _player.Treat : _player.Carrying),
        SwingCount = _swingCount,
        SwingItem = _player.SwingItem,
        SwingTool = (byte)_player.SwingTool,
        Health = (byte)Math.Clamp(_s.Health / 2, 0, 255),
        MaxHealth = (byte)Math.Clamp(_s.MaxHealth / 2, 0, 255),
        Emote = (byte)(_player.Plays != null ? Emote.Play : _player.Posing == Player.Pose.Emote ? _player.Emoting : _player.Mouth),
        EmoteCount = _player.EmoteCount,
        Extra = (byte)((_player.Smoking > 0 ? 1 : 0) | (_player.Tipsy > 0 ? 2 : 0) | (_moon.Awake > 0.5f ? 4 : 0) | (_player.Riding ? 8 : 0) | (_badger != null ? 16 : 0) | (_grewT > 0 ? GrewBit : 0)),
        Horse = HorseLine(),
        Pets = PetLine(),
    };

    float _devT;

    /// <summary>A test friend (--join) tills and plants a patch beside them after a few seconds, to see it reach the host.</summary>
    void DevGuestWork(float dt)
    {
        if (!IsGuest || _g.Dev.JoinCode == null || _g.Dev.ShopTest != null || _devT < 0) return;
        _devT += dt;
        if (_devT < 4) return;
        _devT = -1;
        var t = _player.Tile;
        var w = _s.Outdoors;
        for (int dy = 2; dy <= 3; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = t.X + dx, y = t.Y + dy;
                if (!w.IsClear(x, y)) continue;
                w.SetGround(x, y, Ground.Tilled);
                w.Watered[w.Idx(x, y)] = true;
                w.Crops[w.Idx(x, y)] = new Crop("radish") { Stage = 2 };
            }
        SayToChat("Planted some radishes!", MyName, mine: true);
        _net!.Send(ChatMessage(_net.MyId, "Planted some radishes!", MyNameColor));
    }

    // ───────────────────────── The host ─────────────────────────

    void HostTick(float dt)
    {
        var net = _net!;
        // The valley grows ahead of friends exploring, too.
        if (_mode != Mode.Summary)
            foreach (var f in ReadyFarmers)
                if (f.State.Location == 0) GrowValleyAt((int)MathF.Floor(f.State.X / World.Tile));

        _netPlayersT += dt;
        if (_netPlayersT >= 1 / 12f && ReadyFarmers.Any())
        {
            _netPlayersT = 0;
            var all = ReadyFarmers.Select(f => (f.Id, f.State)).Prepend(((byte)0, MyState())).ToList();
            net.Broadcast(Wire.Message(Op.Players, w =>
            {
                w.Write((byte)all.Count);
                foreach (var (id, st) in all)
                {
                    w.Write(id);
                    st.Write(w);
                }
            }));
        }

        _netTilesT += dt;
        if (_netTilesT >= 0.1f)
        {
            _netTilesT = 0;
            ShareTiles(0, null);
        }
        _netSlowT += dt;
        if (_netSlowT >= 0.5f)
        {
            _netSlowT = 0;
            ShareThings(0);
        }
        _netClockT += dt;
        if (_netClockT >= 1)
        {
            _netClockT = 0;
            if (ReadyFarmers.Any()) net.Broadcast(ClockMessage());
            SendBedCount();
        }
        HostLife(dt);
        // Everyone in bed: the night is over.
        if (_mode == Mode.SleepWait && ReadyFarmers.All(f => f.InBed)) FallAsleep();
    }

    /// <summary>The worlds where farmers are now: the valley always, and any room someone is in.</summary>
    IEnumerable<World> Occupied()
    {
        yield return _s.Outdoors;
        var rooms = ReadyFarmers.Select(f => f.State.Location).Append(_s.World.BuildingId).Where(l => l != 0).Distinct();
        foreach (var id in rooms)
            if (_s.Interiors.TryGetValue(id, out var room)) yield return room;
    }

    /// <summary>
    /// Sends the tiles that changed. The host shares every map someone is on, everywhere on it; a friend
    /// shares only the map they're on, near themselves (the host's game runs the rest of the world).
    /// </summary>
    void ShareTiles(byte origin, (int, int, int, int)? area)
    {
        var worlds = IsHosting ? Occupied().ToList() : new List<World> { _s.World };
        foreach (var w in worlds)
        {
            var changes = _sync.TileChanges(w, area);
            for (int at = 0; at < changes.Count; at += 3000)
                Send(WorldSync.TilesMessage(origin, w.BuildingId, changes.GetRange(at, Math.Min(3000, changes.Count - at))));
        }
    }

    void ShareThings(byte origin)
    {
        var worlds = IsHosting ? Occupied().ToList() : new List<World> { _s.World };
        foreach (var w in worlds)
        {
            foreach (var (x, y, json) in _sync.ChestChanges(w))
                Send(Wire.Message(Op.Chest, m =>
                {
                    m.Write(origin);
                    m.Write(w.BuildingId);
                    m.Write(x);
                    m.Write(y);
                    m.WriteStr(json);
                }));
            if (_sync.DropsChange(w) is { } drops)
                Send(Wire.Message(Op.Drops, m =>
                {
                    m.Write(origin);
                    m.Write(w.BuildingId);
                    m.Write(drops);
                }));
        }
        if (_sync.BuildingsChange(_s.Outdoors) is { } built)
            Send(Wire.Message(Op.Buildings, m =>
            {
                m.Write(origin);
                m.Write(built);
            }));
    }

    /// <summary>To everyone else: from the host to all friends, from a friend to the host.</summary>
    void Send(byte[] msg)
    {
        if (IsHosting) _net!.Broadcast(msg);
        else _net?.Send(msg);
    }

    byte[] ClockMessage() => Wire.Message(Op.Clock, w =>
    {
        var c = _s.Clock;
        w.Write(c.Year);
        w.Write((byte)c.Season);
        w.Write(c.Day);
        w.Write(c.Minutes);
        w.Write(c.Partial);
        w.Write((byte)_s.Weather);
    });

    void SendBedCount()
    {
        if (!IsHosting || !ReadyFarmers.Any()) return;
        int inBed = ReadyFarmers.Count(f => f.InBed) + (_mode == Mode.SleepWait ? 1 : 0);
        int total = ReadyFarmers.Count() + 1;
        if (inBed == _bedCount && total == _bedTotal) return;
        _bedCount = inBed;
        _bedTotal = total;
        _net!.Broadcast(Wire.Message(Op.SleepCount, w =>
        {
            w.Write((byte)inBed);
            w.Write((byte)total);
        }));
    }

    /// <summary>The valley grows near x, and if this is the host's world, friends grow theirs the same way.</summary>
    bool GrowValleyAt(int x)
    {
        if (IsGuest) return false;
        var w = _s.Outdoors;
        int minX = w.MinX, width = w.Width;
        if (!_s.GrowValleyNear(x)) return false;
        if (IsHosting)
        {
            // East first, then west: the order the valley grew in, so friends' copies match to the last id.
            for (int i = 0; i < (w.Width - width) / WorldGen.Stretch; i++) _net!.Broadcast(Wire.Message(Op.Grow, m => m.Write(true)));
            for (int i = 0; i < (minX - w.MinX) / WorldGen.Stretch; i++) _net!.Broadcast(Wire.Message(Op.Grow, m => m.Write(false)));
        }
        return true;
    }

    void HostHello(byte from, BinaryReader r)
    {
        int protocol = r.ReadInt32();
        string version = r.ReadString(), name = r.ReadString(), client = r.ReadString();
        string mine = Updater.VersionText(Updater.CurrentVersion);
        // The relay checked who this is: their account's name is the one everyone sees.
        var (account, owner) = _net!.Accounts.TryGetValue(from, out var acct) ? acct : ("", false);
        if (account.Length > 0) name = account;
        string key = account.Length > 0 ? "acct-" + account.ToLowerInvariant() : client;
        string? no = null;
        if (protocol != Wire.Protocol || (version != mine && version != "1.0.0" && mine != "1.0.0"))
            no = $"The host has Highmeadow {mine} and you have {version}. You both need the same version: open Settings and choose Check for updates.";
        else if (_farmers.Values.Any(f => (f.ClientId == client || f.ClientId == key) && f.Id != from))
            no = "You're already in this world, from another window.";
        else if (account.Length > 0 && string.Equals(account, _net.MyAccount, StringComparison.OrdinalIgnoreCase))
            no = "That's the host's own account. Sign in with another one to join.";
        if (no != null)
        {
            _net!.SendTo(from, Wire.Message(Op.Reject, w => w.Write(no)));
            return;
        }
        // A farmer is kept by account now; one kept by computer before accounts comes along the first time.
        var kept = CanSave ? Farmhands.Load(_worldId!, key) ?? (key != client ? Farmhands.Load(_worldId!, client) : null) : null;
        _farmers[from] = new Farmhand { Id = from, Name = Trim(name), ClientId = key, Owner = owner, Account = account };
        _net!.SendTo(from, Wire.Message(Op.Accept, w =>
        {
            w.Write(_s.Name);
            w.Write(MyName);
            w.WriteStr(kept == null ? null : JsonSerializer.Serialize(kept.Farmer, SaveSystem.Options));
        }));
    }

    static string Trim(string name) => new string(name.Where(c => !char.IsControl(c)).Take(16).ToArray()).Trim() is { Length: > 0 } n ? n : "Friend";

    void HostReady(byte from, BinaryReader r)
    {
        if (!_farmers.TryGetValue(from, out var f)) return;
        var said = Trim(r.ReadString());
        if (f.Account.Length == 0) f.Name = said;
        f.Look = JsonSerializer.Deserialize<Appearance>(r.ReadString(), SaveSystem.Options) ?? new Appearance();
        f.NameColor = NameColors.Clamp(r.ReadByte());
        // Everything already changed goes out first, so the world sent now and the shared copies agree.
        ShareTiles(0, null);
        ShareThings(0);
        var net = _net!;
        foreach (var piece in Wire.Blobs(BlobKind.World, 1, Farmhands.WorldForGuest(_s))) net.SendTo(from, piece);
        net.SendTo(from, InfoMessage(0, MyName, _s.Look, IsOwner, MyNameColor));
        foreach (var other in ReadyFarmers) net.SendTo(from, InfoMessage(other.Id, other.Name, other.Look, other.Owner, other.NameColor));
        f.Ready = true;
        f.State = new PlayerState { Location = 0, X = -9999, Y = -9999 };
        net.Broadcast(InfoMessage(f.Id, f.Name, f.Look, f.Owner, f.NameColor));
        net.SendTo(from, ClockMessage());
        _lastAnimalJson = null;
        _bedTotal = 0;
        SendBedCount();
        SayToChat(f.Owner ? $"{f.Name}, the owner, arrived." : $"{f.Name} arrived.", system: true, crown: f.Owner);
        Sfx("coin", 0.5f);
        // A test host (--menu chatnet) greets each friend, to see the chat cross over.
        if (_g.Dev.Menu == "chatnet")
        {
            const string hi = "Welcome to my valley! The fountain is by my door";
            _g.Settings.ChatStay = Settings.ChatStays.Length - 1; // kept on screen for the picture
            SayToChat(hi, MyName, mine: true);
            net.Broadcast(ChatMessage(0, hi, MyNameColor));
        }
    }

    static byte[] InfoMessage(byte id, string name, Appearance look, bool owner, int nameColor) => Wire.Message(Op.PlayerInfo, w =>
    {
        w.Write(id);
        w.Write(name);
        w.Write(JsonSerializer.Serialize(look, SaveSystem.Options));
        w.Write(owner);
        w.Write((byte)NameColors.Clamp(nameColor));
    });

    /// <summary>The colour picked for this farmer's name in Settings.</summary>
    int MyNameColor => NameColors.Clamp(_g.Settings.NameColor);

    void FriendLeft(byte id)
    {
        if (!_farmers.Remove(id, out var f)) return;
        _given.RemoveWhere(g => g.Id == id);
        ForgetVoice(id);
        _net?.Broadcast(Wire.Message(Op.PlayerLeft, w => w.Write(id)));
        if (f.Ready) SayToChat($"{f.Name} went home.", system: true);
        SendBedCount();
    }

    /// <summary>A friend walks into a building: they get the room as it is in the host's world.</summary>
    void SendRoom(byte to, int buildingId)
    {
        if (_s.Outdoors.BuildingById(buildingId) is not { HasInterior: true } b) return;
        var room = _s.InteriorOf(b);
        // Changes already made in it go to everyone first, so the room sent and the shared copies agree.
        _sync.TileChanges(room);
        foreach (var w in Occupied())
            if (w == room)
                ShareTiles(0, null);
        _sync.Reset(room);
        var json = JsonSerializer.Serialize(SaveSystem.ToMap(room), SaveSystem.Options);
        foreach (var piece in Wire.Blobs(BlobKind.Room, buildingId, json)) _net!.SendTo(to, piece);
    }

    void SaveFarmhand(byte from, string json)
    {
        if (!CanSave || !_farmers.TryGetValue(from, out var f)) return;
        try
        {
            var farmer = JsonSerializer.Deserialize<SaveData>(json, SaveSystem.Options);
            if (farmer == null) return;
            Farmhands.Save(_worldId!, new FarmhandFile { ClientId = f.ClientId, Name = f.Name, LastPlayed = DateTime.Now, Farmer = farmer });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Console.WriteLine($"Couldn't keep {f.Name}'s farmer: {ex.Message}");
        }
    }

    // ───────────────────────── A friend (guest) ─────────────────────────

    void GuestTick(float dt)
    {
        var net = _net!;
        _netPlayersT += dt;
        if (_netPlayersT >= 1 / 12f)
        {
            _netPlayersT = 0;
            var me = MyState();
            net.Send(Wire.Message(Op.Player, w => me.Write(w)));
        }
        _netTilesT += dt;
        if (_netTilesT >= 0.1f && _roomWanted == 0)
        {
            _netTilesT = 0;
            var t = _player.Tile;
            ShareTiles(net.MyId, (t.X - 14, t.Y - 12, t.X + 14, t.Y + 12));
        }
        _netSlowT += dt;
        if (_netSlowT >= 0.5f && _roomWanted == 0)
        {
            _netSlowT = 0;
            ShareThings(net.MyId);
        }
        GuestLifeTick(dt);
        _netProfileT += dt;
        if (_netProfileT >= 30)
        {
            _netProfileT = 0;
            SendProfile();
        }
    }

    /// <summary>A friend's farmer goes to the host to be kept with the world.</summary>
    void SendProfile()
    {
        if (!IsGuest) return;
        var spot = new SavedSpot(_s.Inside?.Id ?? 0, _player.StandPos.X, _player.StandPos.Y);
        var json = JsonSerializer.Serialize(Farmhands.FarmerOf(_s, spot), SaveSystem.Options);
        _net!.Send(Wire.Message(Op.Profile, w => w.Write(json)));
    }

    /// <summary>A friend going through a door asks the host for the room, and waits in the dark for it.</summary>
    void AskForRoom(Building b)
    {
        if (!IsGuest || !b.HasInterior) return;
        _roomWanted = b.Id;
        _roomWaitT = 0;
        _net!.Send(Wire.Message(Op.MapRequest, w => w.Write(b.Id)));
    }

    /// <summary>True while the door holds black, waiting for the host's room to arrive.</summary>
    bool WaitingForRoom(float dt)
    {
        if (_roomWanted == 0) return false;
        _roomWaitT += dt;
        if (_roomWaitT < 8) return true;
        _roomWanted = 0;     // the host didn't answer: go in anyway
        return false;
    }

    readonly BlobAssembler _blobs = new();

    void GuestBlob(BinaryReader r)
    {
        if (_blobs.Add(r) is not { Kind: BlobKind.Room } room) return;
        var map = JsonSerializer.Deserialize<MapData>(room.Text, SaveSystem.Options);
        if (map == null) return;
        var w = SaveSystem.FromMap(map);
        _s.Interiors[room.Id] = w;
        _sync.Reset(w);
        if (_roomWanted == room.Id) _roomWanted = 0;
        else if (_s.World.BuildingId == room.Id && _s.Outdoors.BuildingById(room.Id) is { } b)
        {
            // Already inside (it came late): swap the room in where the farmer stands.
            _s.Enter(b);
            if (Physics.Collides(w, _player.Pos.X, _player.Pos.Y))
            {
                var e = WorldGen.RoomEntry(w);
                _player.PlaceAt(e.X, e.Y, 1);
            }
        }
    }

    void GuestClock(BinaryReader r)
    {
        int year = r.ReadInt32();
        var season = (Season)r.ReadByte();
        int day = r.ReadInt32(), minutes = r.ReadInt32();
        double partial = r.ReadDouble();
        _s.Weather = (Weather)r.ReadByte();
        var c = _s.Clock;
        // A new day comes with the dawn message; the clock only follows within the same day.
        if (year != c.Year || season != c.Season || day != c.Day) return;
        if (minutes != c.Minutes) c.SetTo(year, season, day, minutes, partial);
    }

    void GuestDawn(BinaryReader r)
    {
        int year = r.ReadInt32();
        var season = (Season)r.ReadByte();
        int day = r.ReadInt32();
        var weather = (Weather)r.ReadByte();
        var merchant = r.ReadStr() is { } mj ? JsonSerializer.Deserialize<MerchantVisit>(mj, SaveSystem.Options) : null;
        int since = r.ReadInt32();
        TakeStandings(r.ReadString());
        _hostDawn = new HostDawn(year, season, day, weather, merchant, since);
        if (_mode is Mode.FadeOut or Mode.Summary or Mode.FadeIn) return;
        if (_mode == Mode.SleepWait) FallAsleep();
        else
        {
            if (_mode == Mode.Dead) LeaveDeath();
            StartDawn();
        }
    }

    // ───────────────────────── Messages ─────────────────────────

    void Handle(byte from, byte[] data)
    {
        using var r = new BinaryReader(new MemoryStream(data));
        var op = (Op)r.ReadByte();
        Farmhand? f;
        switch (op)
        {
            // To the host.
            case Op.Hello when IsHosting:
                HostHello(from, r);
                break;
            case Op.Ready when IsHosting:
                HostReady(from, r);
                break;
            case Op.Player when IsHosting:
                if (_farmers.TryGetValue(from, out f) && f.Ready) f.State = PlayerState.Read(r);
                break;
            case Op.MapRequest when IsHosting:
                SendRoom(from, r.ReadInt32());
                break;
            case Op.Sleep when IsHosting:
                if (_farmers.TryGetValue(from, out f)) f.InBed = r.ReadBoolean();
                SendBedCount();
                break;
            case Op.Profile when IsHosting:
                SaveFarmhand(from, r.ReadString());
                break;

            // To a friend.
            case Op.Players when IsGuest:
                int n = r.ReadByte();
                for (int i = 0; i < n; i++)
                {
                    byte id = r.ReadByte();
                    var st = PlayerState.Read(r);
                    if (id != _net!.MyId && _farmers.TryGetValue(id, out f)) f.State = st;
                }
                break;
            case Op.PlayerInfo when IsGuest:
                byte who = r.ReadByte();
                string name = r.ReadString();
                var look = JsonSerializer.Deserialize<Appearance>(r.ReadString(), SaveSystem.Options) ?? new Appearance();
                bool isOwner = r.ReadBoolean();
                int nameColor = NameColors.Clamp(r.ReadByte());
                if (who == _net!.MyId) break;
                if (!_farmers.TryGetValue(who, out f))
                {
                    _farmers[who] = f = new Farmhand { Id = who, Ready = true, State = new PlayerState { X = -9999, Y = -9999 } };
                    if (who != 0) SayToChat(isOwner ? $"{name}, the owner, arrived." : $"{name} arrived.", system: true, crown: isOwner);
                }
                f.Name = name;
                f.Look = look;
                f.Owner = isOwner;
                f.NameColor = nameColor;
                break;
            case Op.PlayerLeft when IsGuest:
                if (_farmers.Remove(r.ReadByte(), out f))
                {
                    _given.RemoveWhere(g => g.Id == f.Id);
                    ForgetVoice(f.Id);
                    SayToChat($"{f.Name} went home.", system: true);
                }
                break;
            case Op.Clock when IsGuest:
                GuestClock(r);
                break;
            case Op.Grow when IsGuest:
                _s.GrowValleyAsHost(r.ReadBoolean());
                break;
            case Op.Blob when IsGuest:
                GuestBlob(r);
                break;
            case Op.SleepCount when IsGuest:
                _bedCount = r.ReadByte();
                _bedTotal = r.ReadByte();
                break;
            case Op.Dawn when IsGuest:
                GuestDawn(r);
                break;
            case Op.Reject when IsGuest:
                Closed(r.ReadString());
                break;

            // Both ways: the land.
            case Op.Tiles:
            {
                var (origin, location, patches) = WorldSync.ReadTiles(r);
                if (Mine(ref origin, from) || WorldAt(location) is not { } w) break;
                _sync.ApplyTiles(w, patches);
                Pass(data, origin);
                break;
            }
            case Op.Chest:
            {
                byte origin = r.ReadByte();
                int location = r.ReadInt32(), x = r.ReadInt32(), y = r.ReadInt32();
                var json = r.ReadStr();
                if (Mine(ref origin, from) || WorldAt(location) is not { } w) break;
                _sync.ApplyChest(w, x, y, json);
                Pass(data, origin);
                break;
            }
            case Op.Drops:
            {
                byte origin = r.ReadByte();
                int location = r.ReadInt32();
                var json = r.ReadString();
                if (Mine(ref origin, from) || WorldAt(location) is not { } w) break;
                _sync.ApplyDrops(w, json);
                Pass(data, origin);
                break;
            }
            case Op.Buildings:
            {
                byte origin = r.ReadByte();
                var json = r.ReadString();
                if (Mine(ref origin, from)) break;
                _sync.ApplyBuildings(_s.Outdoors, json);
                Pass(data, origin);
                break;
            }
            case Op.MonsterHit when IsHosting:
                HostMonsterHit(r);
                break;
            case Op.SummonClaim when IsHosting:
                HostSummonClaim(from, r);
                break;
            case Op.Summon when IsHosting:
                HostSummon(from, r);
                break;
            case Op.Wake when IsHosting:
                HostWake(from, r);
                break;
            case Op.Power:
                TakePower(from, r);
                break;
            case Op.Music:
                TakeMusic(from, r);
                break;
            case Op.Bells:
                TakeBells(from, r);
                break;
            case Op.Level when IsHosting:
                HostLevel(r);
                break;
            case Op.Works when IsHosting:
                HostWorks(r);
                break;
            case Op.Works when IsGuest:
                GuestWorks(r);
                break;
            case Op.Standings when IsGuest:
                TakeStandings(r.ReadString());
                break;
            case Op.Summons when IsGuest:
                GuestSummons(r);
                break;
            case Op.SummonDenied when IsGuest:
                GuestSummonDenied(r);
                break;
            case Op.PetAnimal when IsHosting:
                HostPet(r);
                break;
            case Op.Admin or Op.AdminDo or Op.Notice:
                HandleAdmin(op, from, r);
                break;
            case Op.Voice:
                HandleVoice(from, r);
                break;
            case Op.Monsters when IsGuest:
                GuestMonsters(r);
                break;
            case Op.Animals when IsGuest:
                GuestAnimals(r);
                break;
            case Op.AnimalSpots when IsGuest:
                GuestAnimalSpots(r);
                break;
            case Op.Chat:
            {
                f = null;
                byte id = r.ReadByte();
                var text = r.ReadString();
                int color = NameColors.Clamp(r.ReadByte());
                if (IsHosting) id = from;
                else if (id == _net!.MyId) break;
                text = new string(text.Where(c => !char.IsControl(c)).Take(MaxChat).ToArray());
                string speaker = id == 0 && IsGuest ? _hostName ?? "Host" : _farmers.TryGetValue(id, out f) ? f.Name : "Someone";
                if (IsGuest && id == 0) _farmers.TryGetValue(0, out f);
                // Each message carries the name's colour, so a colour changed in Settings shows at once.
                if (f != null) f.NameColor = color;
                SayToChat(text, speaker, f, crown: f?.Owner ?? false);
                if (IsHosting) _net!.Broadcast(ChatMessage(id, text, color));
                break;
            }
        }
    }

    /// <summary>
    /// Whose news this is. On the host, a friend's message is marked as theirs (whatever it says); a friend
    /// ignores their own news coming back. Returns true to ignore it.
    /// </summary>
    bool Mine(ref byte origin, byte from)
    {
        if (IsHosting)
        {
            origin = from;
            return !(_farmers.TryGetValue(from, out var f) && f.Ready);
        }
        return origin == _net!.MyId;
    }

    /// <summary>The host passes a friend's news on to everyone else, marked as theirs.</summary>
    void Pass(byte[] data, byte origin)
    {
        if (!IsHosting) return;
        var copy = (byte[])data.Clone();
        copy[1] = origin;
        _net!.Broadcast(copy);
    }

    /// <summary>A map by its place: 0 the valley, or a building's room. The host makes a room if needed; a friend only has the ones sent.</summary>
    World? WorldAt(int location)
    {
        if (location == 0) return _s.Outdoors;
        if (_s.Interiors.TryGetValue(location, out var room)) return room;
        if (IsHosting && _s.Outdoors.BuildingById(location) is { HasInterior: true } b) return _s.InteriorOf(b);
        return null;
    }

    // ───────────────────────── Other farmers ─────────────────────────

    /// <summary>Other farmers walk to where their game says they are, with the farmer's own walk.</summary>
    void UpdateFarmers(float dt)
    {
        foreach (var f in _farmers.Values)
        {
            f.SaidT = Math.Max(0, f.SaidT - dt);
            if (!f.Ready || !Here(f))
            {
                f.Placed = false;
                continue;
            }
            var st = f.State;
            var target = new Vector2(st.X, st.Y);
            var a = f.Actor;
            a.Look = f.Look;
            if (!f.Placed || Vector2.Distance(a.Pos, target) > 64)
            {
                a.PlaceAtPixel(target, st.Dir);
                f.Placed = true;
            }
            // On a chair, on the grass or in bed, the way they are in their own game; up again when they are.
            bool down = (st.Flags & (PlayerState.Bits.Sitting | PlayerState.Bits.Lying)) != 0;
            if (down) SeatFriend(a, target, st);
            else if (a.Sitting || a.Posing == Player.Pose.Lie) a.StandUp();
            if ((st.Flags & PlayerState.Bits.InAir) != 0 && !a.InAir && (st.Extra & 8) == 0) a.Jump();
            var delta = target - a.Pos;
            if ((st.Flags & PlayerState.Bits.Rolling) != 0 && !a.Rolling && delta.LengthSquared() > 1) a.Roll(Vector2.Normalize(delta));
            if (st.SwingCount != f.LastSwing)
            {
                f.LastSwing = st.SwingCount;
                if (st.SwingItem != null) a.StartSwing(st.SwingItem, (ToolType)st.SwingTool);
            }
            var move = !down && delta.Length() > 2 ? Vector2.Normalize(delta) : Vector2.Zero;
            // A new emote: act it out (and answer a high five); none any more: stop.
            if ((Emote)st.Emote == Emote.Play && st.Holding != null)
            {
                f.LastEmote = st.EmoteCount;
                if (a.Plays != st.Holding) a.TakeUp(st.Holding);
            }
            else if (st.EmoteCount != f.LastEmote && st.Emote != 0)
            {
                f.LastEmote = st.EmoteCount;
                if (Emotes.AtMouth((Emote)st.Emote))
                {
                    a.ToMouth((Emote)st.Emote, st.Holding);
                    f.LastMouthT = 0;
                }
                else a.DoEmote((Emote)st.Emote);
                f.LastEmoteT = 0;
                FriendEmoted(a, (Emote)st.Emote);
            }
            else if (st.Emote == 0 && a.Posing == Player.Pose.Emote) a.DoEmote(Emote.None);
            if ((Emote)st.Emote != Emote.Play) a.PutDown();
            a.RideAs((st.Extra & 8) != 0);
            // They've got a level: the ground answers here too.
            bool grew = (st.Extra & GrewBit) != 0;
            if (grew && !f.Grew)
            {
                Ring(a, big: false);
                SfxAt("sprout", a.Pos, 0.4f);
            }
            f.Grew = grew;
            a.Smoking = (st.Extra & 1) != 0 ? Math.Max(a.Smoking, 1) : 0;
            a.Tipsy = (st.Extra & 2) != 0 ? Math.Max(a.Tipsy, 20) : 0;
            a.Update(dt, move, (st.Flags & PlayerState.Bits.Running) != 0, _s.World, _ => { });
            // Whatever the way here looked like, end up where they really are.
            a.Pos = Vector2.Lerp(a.Pos, target, 1 - MathF.Exp(-dt * 8));
            if (move == Vector2.Zero) a.Dir = st.Dir;
            a.Carrying = (Emote)st.Emote is Emote.Eat or Emote.Drink or Emote.Blow or Emote.Play ? null : st.Holding;   // (that's at the mouth)
            a.TorchLit = (st.Flags & PlayerState.Bits.TorchLit) != 0;
            a.HurtFlash = (st.Flags & PlayerState.Bits.Hurt) != 0 ? Math.Max(a.HurtFlash, 0.2f) : Math.Max(0, a.HurtFlash - dt);
        }
    }

    /// <summary>Sits a friend down where their game has them: on the seat at that spot, in the bed, or else on the ground.</summary>
    void SeatFriend(Player a, Vector2 at, PlayerState st)
    {
        if (a.InAir) return;   // (down from a jump first)
        var t = TileAt(at);
        if ((st.Flags & PlayerState.Bits.Lying) != 0)
        {
            if (a.Posing != Player.Pose.Lie) a.LieDown(t.X, t.Y, _s.World.InBounds(t.X, t.Y) ? _s.World.ObjectAt(t.X, t.Y).Item : null);
        }
        else if (a.Sitting) return;
        else if (GameState.IsSeat(_s.World, t.X, t.Y)) a.SitOn(at, SeatFront(t), st.Dir);
        else a.SitDown();
    }

    /// <summary>A friend already sitting on the seat at a tile.</summary>
    Farmhand? FriendOnSeat(Point t) =>
        _farmers.Values.FirstOrDefault(f => f.Ready && f.Placed && Here(f) && f.Actor.Posing == Player.Pose.Sit && TileAt(f.Actor.Pos) == t);

    static Point TileAt(Vector2 p) => new((int)MathF.Floor(p.X / World.Tile), (int)MathF.Floor(p.Y / World.Tile));

    bool Here(Farmhand f) => f.State.Location == _s.World.BuildingId && f.State.X > -9000;

    void AddFarmerActors()
    {
        foreach (var f in _farmers.Values)
            if (f.Ready && f.Placed && Here(f)) _actors.Add(f.Actor);
    }

    /// <summary>Names over other farmers' heads, and what they just said.</summary>
    void DrawFarmerNames(SpriteBatch sb, Vector2 cam)
    {
        var font = Gfx.Font;
        foreach (var f in _farmers.Values)
        {
            if (!f.Ready || !f.Placed || !Here(f)) continue;
            var head = f.Actor.Pos - cam - new Vector2(0, 38 + f.Actor.Z);
            int w = font.Measure(f.Name);
            var at = new Vector2(MathF.Round(head.X - w / 2f), MathF.Round(head.Y));
            if (f.Owner)
            {
                // The owner's gold crown sits over their name, which shines.
                AccountPanel.Crown(sb, (int)MathF.Round(head.X) - 4, (int)at.Y - 9, Bounce.Clock);
                GoldText.Draw(sb, f.Name, at, 1, Bounce.Clock, 1, f.Id * 1.3f);
            }
            else font.DrawOutlined(sb, f.Name, at, NameColors.Of(f.NameColor), Hex(0x2A1E22));
            DrawTalkers(sb, f, at, w, Bounce.Clock);
            if (f.SaidT > 0 && f.Said != null)
            {
                var lines = font.Wrap(f.Said, 120);
                int bw = lines.Max(l => font.Measure(l)) + 8, bh = lines.Count * 10 + 6;
                var box = new Rectangle((int)(head.X - bw / 2f), (int)head.Y - bh - 4 - (f.Owner ? 9 : 0), bw, bh);
                float a = Math.Min(1, f.SaidT * 2);
                if (f.Owner)
                {
                    // The owner's words: gold on a dark plate.
                    sb.Fill(box, Hex(0x2A1E22) * (0.92f * a));
                    sb.Border(box, Hex(0xF2C14E) * a);
                    for (int i = 0; i < lines.Count; i++)
                        GoldText.Draw(sb, lines[i], new Vector2(box.X + 4, box.Y + 3 + i * 10), 1, Bounce.Clock, a, f.Id + i * 0.6f, glow: false);
                }
                else
                {
                    sb.Fill(box, Hex(0xFFF9EC) * a);
                    sb.Border(box, NameColors.Of(f.NameColor).Mul(0.6f) * a);
                    for (int i = 0; i < lines.Count; i++) font.Draw(sb, lines[i], new Vector2(box.X + 4, box.Y + 3 + i * 10), Gfx.TextDark * a);
                }
            }
        }
    }

    // ───────────────────────── Bed and dawn together ─────────────────────────

    /// <summary>
    /// With friends here, the night only ends when every farmer is in bed (or at 6 am). Until then the
    /// farmer lies in bed, and can get up again.
    /// </summary>
    void WaitInBed()
    {
        _mode = Mode.SleepWait;
        if (IsGuest) _net!.Send(Wire.Message(Op.Sleep, w => w.Write(true)));
        else SendBedCount();
    }

    void UpdateSleepWait(float dt)
    {
        Idle(dt);
        if (!_s.Cheats.StopClock) _s.Clock.Advance(dt);
        _clockRan = true;
        if (IsHosting && _s.Clock.NightOver)
        {
            FallAsleep();
            return;
        }
        if (!Together)
        {
            FallAsleep();      // everyone else left
            return;
        }
        if (In.Cancel || In.Pressed(Keys.W) || In.Pressed(Keys.S) || In.Pressed(Keys.A) || In.Pressed(Keys.D))
        {
            _player.StandUp();
            _mode = Mode.Playing;
            Sfx("menu");
            if (IsGuest) _net!.Send(Wire.Message(Op.Sleep, w => w.Write(false)));
            else SendBedCount();
        }
    }

    /// <summary>Everyone's in bed (or the host says the night is over): the farmer drifts off.</summary>
    void FallAsleep()
    {
        _passedOut = false;
        _mode = Mode.FadeOut;
        _fade = 0;
        _summary.Prepare(_s);
    }

    /// <summary>The host's night is over: friends get the new day.</summary>
    void ShareDawn()
    {
        if (!IsHosting || !ReadyFarmers.Any()) return;
        foreach (var f in _farmers.Values) f.InBed = false;
        string standings = StandingsJson();
        _net!.Broadcast(Wire.Message(Op.Dawn, w =>
        {
            var c = _s.Clock;
            w.Write(c.Year);
            w.Write((byte)c.Season);
            w.Write(c.Day);
            w.Write((byte)_s.Weather);
            w.WriteStr(_s.Merchant == null ? null : JsonSerializer.Serialize(_s.Merchant, SaveSystem.Options));
            w.Write(_s.DaysSinceMerchant);
            w.Write(standings);
        }));
        _bedTotal = 0;
    }

    /// <summary>
    /// Fainting with friends about doesn't end the day for everyone: a neighbour carries the farmer home
    /// to bed, where they come round with half their hearts.
    /// </summary>
    void ComeRoundAtHome()
    {
        LeaveDeath();
        int fee = _s.Rules.FaintFee(_s.Gold);
        _s.Gold -= fee;
        _s.Health = Math.Max(GameState.HeartHp, _s.MaxHealth / 2);
        _passedOut = true;
        WakeUp();
        _passedOut = false;
        ClearMagic();
        _hitStop = 0;
        SnapCamera();
        _mode = Mode.FadeIn;
        _fade = 1;
        _hud.Notice(fee > 0 ? $"A neighbour carried you home to bed. The doctor's visit cost {fee} gold." : "A neighbour carried you home to bed.", 5);
        SatchelNotice();
    }

    // ───────────────────────── The invite panel ─────────────────────────

    static Rectangle InviteBox => Ui.Center(320, 210);
    static Rectangle InviteMain => new(InviteBox.Right - 132, InviteBox.Bottom - 30, 112, 16);
    static Rectangle InviteBack => new(InviteBox.X + 20, InviteBox.Bottom - 30, 76, 16);
    static Rectangle InviteCopy => new(InviteBox.Center.X - 44, InviteBox.Y + 78, 88, 14);

    void OpenInvite(bool fromPause)
    {
        _inviteFromPause = fromPause;
        _inviteFocus = 1;
        _mode = Mode.Invite;
    }

    void UpdateInvite(float dt)
    {
        Idle(dt);
        if (_accountPanelMade is { IsOpen: true } panel)
        {
            panel.Update(dt);
            return;
        }
        if (In.Cancel || (In.LeftPressed && InviteBack.Contains(In.Mouse)))
        {
            if (_inviteFromPause) OpenPause(1);
            else _mode = Mode.Playing;
            return;
        }
        bool main = In.Pressed(Keys.Enter) || In.Confirm || (In.LeftPressed && InviteMain.Contains(In.Mouse));
        if (IsGuest)
        {
            if (main)
            {
                if (_inviteFromPause) OpenPause(1);
                else _mode = Mode.Playing;
            }
            return;
        }
        if (_net?.Code is { } code && (In.Pressed(Keys.C) || (In.LeftPressed && InviteCopy.Contains(In.Mouse))))
        {
            _codeCopiedT = CopyToClipboard(JoinCode.Pretty(code)) ? 2.5f : 0;
            Sfx(_codeCopiedT > 0 ? "coin" : "fail", 0.5f);
        }
        if (!main) return;
        Sfx("menu");
        if (_net == null) StartHosting();
        else
        {
            StopNet(null);
            SayToChat("Your world is closed to friends again.", system: true);
        }
    }

    readonly NoticeBoard _inviteBoard = new("Play together");

    void DrawInvite(SpriteBatch sb, float t)
    {
        _inviteBoard.Hang(sb, InviteBox, () => DrawInvitePage(sb, t));
        _accountPanelMade?.Draw(sb, t);
    }

    void DrawInvitePage(SpriteBatch sb, float t)
    {
        var f = Gfx.Font;
        var box = InviteBox;
        int y = box.Y + 34;
        void Line(string text, Color c)
        {
            foreach (var l in f.Wrap(text, box.Width - 40))
            {
                f.DrawCentered(sb, l, new Vector2(box.Center.X, y), c);
                y += 11;
            }
        }

        if (!IsGuest && _net == null)
        {
            Line("Open this world to friends. They choose Join a friend on the title screen and type the code you get.", Gfx.TextMid);
            y += 4;
            Line($"Up to {Wire.MaxPlayers} farmers, on Mac or Windows. The land, buildings and time are shared; each farmer keeps their own bag, gold and level.", Ui.Muted);
            if (_inviteNote != null)
            {
                y += 4;
                Line(_inviteNote, Hex(0xB0402A));
            }
        }
        else if (!IsGuest && _net!.Code == null)
        {
            y += 20;
            Line("Opening the gate" + new string('.', (int)(t * 3) % 4), Gfx.TextMid);
        }
        else if (!IsGuest)
        {
            f.DrawCentered(sb, "Your code", new Vector2(box.Center.X, y), Gfx.TextMid);
            var code = JoinCode.Pretty(_net!.Code!);
            int cw = f.Measure(code) * 3;
            f.DrawOutlined(sb, code, new Vector2(box.Center.X - cw / 2, y + 12), Hex(0xFFE7A8), Hex(0x4A2E1A), 3);
            sb.Fill(InviteCopy, InviteCopy.Contains(In.Mouse) ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
            sb.Border(InviteCopy, Hex(0x7A5636));
            f.DrawCentered(sb, _codeCopiedT > 0 ? "Copied!" : "Copy (C)", new Vector2(InviteCopy.Center.X, InviteCopy.Y + 3), Gfx.TextDark);
            y = InviteCopy.Bottom + 8;
        }

        if (_net != null && (IsGuest || _net.Code != null))
        {
            var names = new List<string> { IsGuest ? $"{_hostName} (host)" : $"{MyName} (you, the host)" };
            if (IsGuest) names.Add($"{MyName} (you)");
            names.AddRange(_farmers.Values.Where(x => x.Id != 0).Select(x => x.Ready ? x.Name : x.Name + " (making their farmer)"));
            f.DrawCentered(sb, IsGuest ? $"{names.Count} of {Wire.MaxPlayers} farmers in {_guestWorld}" : $"{names.Count} of {Wire.MaxPlayers} farmers", new Vector2(box.Center.X, y), Gfx.TextMid);
            y += 12;
            foreach (var n in names.Take(8))
            {
                f.DrawCentered(sb, n, new Vector2(box.Center.X, y), Gfx.TextDark);
                y += 10;
            }
        }

        DrawInviteButton(sb, InviteBack, "Back");
        string main = IsGuest ? "OK" : _net == null ? "Open to friends" : "Close to friends";
        DrawInviteButton(sb, InviteMain, main);
        Ui.Hints(sb, box.Right - 10, box.Bottom - 6, ("Enter", main), ("Esc", "Back"));
    }

    void DrawInviteButton(SpriteBatch sb, Rectangle r, string text)
    {
        bool hot = r.Contains(In.Mouse);
        sb.Fill(r, hot ? Hex(0xFFE7A8) : Gfx.ParchmentDark);
        sb.Border(r, hot ? Hex(0xD9502F) : Hex(0x7A5636));
        Gfx.Font.DrawCentered(sb, text, new Vector2(r.Center.X, r.Y + 4), Gfx.TextDark);
    }

    /// <summary>Puts the code on the clipboard, with the computer's own tool for it.</summary>
    static bool CopyToClipboard(string text)
    {
        try
        {
            var psi = OperatingSystem.IsWindows() ? new ProcessStartInfo("clip.exe") :
                OperatingSystem.IsMacOS() ? new ProcessStartInfo("pbcopy") : new ProcessStartInfo("xclip", "-selection clipboard");
            psi.RedirectStandardInput = true;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            using var p = Process.Start(psi);
            if (p == null) return false;
            p.StandardInput.Write(text);
            p.StandardInput.Close();
            p.WaitForExit(2000);
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
