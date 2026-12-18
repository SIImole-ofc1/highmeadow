using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using Highmeadow.Core.Net;

namespace Highmeadow.Net;

/// <summary>Something that came in from the relay, handled on the game's thread.</summary>
public readonly record struct NetEvent(NetEvent.Kinds Kind, byte Id = 0, byte[]? Data = null, string? Text = null)
{
    public enum Kinds
    {
        /// <summary>Host: the world is open, with this code (Text).</summary>
        Opened,
        /// <summary>Guest: in, with this id.</summary>
        Joined,
        /// <summary>Host: a friend (Id) connected.</summary>
        FriendCame,
        /// <summary>Host: a friend (Id) left.</summary>
        FriendLeft,
        /// <summary>A game message (Data), from friend Id (on the host) or from the host.</summary>
        Message,
        /// <summary>The connection is over, and why (Text).</summary>
        Closed,
    }
}

/// <summary>
/// One multiplayer session: this game's connection to the relay, as the host of a world or as a friend
/// in someone else's. Messages arrive on a background task and wait in a queue for the game to take them.
/// </summary>
public sealed class NetSession : IDisposable
{
    /// <summary>
    /// Where the relay lives. HIGHMEADOW_RELAY can point somewhere else (ws://localhost:8787 to try a
    /// relay running on this computer with "npx wrangler dev").
    /// </summary>
    public static string RelayUrl =>
        Environment.GetEnvironmentVariable("HIGHMEADOW_RELAY") is { Length: > 0 } url ? url.TrimEnd('/') : DefaultRelay;

    public const string DefaultRelay = "wss://highmeadow-relay.makar-boss-makar.workers.dev";

    readonly ClientWebSocket _ws = new();
    readonly ConcurrentQueue<NetEvent> _in = new();
    readonly BlockingCollection<(byte[] Data, bool Text)> _out = new();
    readonly CancellationTokenSource _stop = new();
    volatile bool _closed;

    public bool IsHost { get; }

    /// <summary>This farmer's id: 0 for the host, 1 to 7 for friends.</summary>
    public byte MyId { get; private set; }

    /// <summary>The host's join code, once the world is open.</summary>
    public string? Code { get; private set; }

    public bool Open { get; private set; }
    public bool Closed => _closed;
    public string? CloseReason { get; private set; }

    /// <summary>The relay turned the sign-in down: the account needs signing in again.</summary>
    public bool SignInRefused { get; private set; }

    /// <summary>This farmer's account name and owner flag, as the relay checked them.</summary>
    public string MyAccount { get; private set; } = "";
    public bool MyOwner { get; private set; }

    /// <summary>Host: each friend's account, as the relay checked it. Names can't be faked.</summary>
    public readonly ConcurrentDictionary<byte, (string Name, bool Owner)> Accounts = new();

    NetSession(bool host) => IsHost = host;

    /// <summary>Opens a world to friends, asking for the code it had last time. Needs an account's sign-in.</summary>
    public static NetSession Host(string? wantedCode, string token)
    {
        var s = new NetSession(true);
        s.Start($"{RelayUrl}/host?code={Uri.EscapeDataString(wantedCode ?? "")}&token={Uri.EscapeDataString(token)}");
        return s;
    }

    /// <summary>Joins a friend's world by its code. Needs an account's sign-in.</summary>
    public static NetSession Join(string code, string token)
    {
        var s = new NetSession(false);
        s.Start($"{RelayUrl}/join/{code}?token={Uri.EscapeDataString(token)}");
        return s;
    }

    void Start(string url) => _ = Task.Run(() => Run(new Uri(url)));

    async Task Run(Uri uri)
    {
        try
        {
            _ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await _ws.ConnectAsync(uri, timeout.Token);
            }
            _ = Task.Run(SendLoop);
            var buffer = new byte[64 * 1024];
            using var ms = new MemoryStream();
            while (!_stop.IsCancellationRequested && _ws.State == WebSocketState.Open)
            {
                var r = await _ws.ReceiveAsync(buffer, _stop.Token);
                if (r.MessageType == WebSocketMessageType.Close)
                {
                    Close(_ws.CloseStatusDescription switch
                    {
                        "nocode" => null,      // the text message before it said why
                        "full" => null,
                        "signin" => null,
                        "kicked" => null,
                        { Length: > 0 } d => d,
                        _ => "The connection closed.",
                    });
                    return;
                }
                ms.Write(buffer, 0, r.Count);
                if (!r.EndOfMessage) continue;
                var data = ms.ToArray();
                ms.SetLength(0);
                if (r.MessageType == WebSocketMessageType.Text) Control(System.Text.Encoding.UTF8.GetString(data));
                else if (IsHost && data.Length > 0) _in.Enqueue(new NetEvent(NetEvent.Kinds.Message, data[0], data[1..]));
                else if (!IsHost) _in.Enqueue(new NetEvent(NetEvent.Kinds.Message, 0, data));
            }
            Close("The connection closed.");
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or HttpRequestException)
        {
            Close(_stop.IsCancellationRequested ? null : "Couldn't reach the meadow post (the multiplayer relay). Are you online?");
        }
    }

    /// <summary>The relay's own notes: the code, who came, who left, why not.</summary>
    void Control(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            switch (root.GetProperty("t").GetString())
            {
                case "room":
                    Code = root.GetProperty("code").GetString();
                    Me(root);
                    Open = true;
                    _in.Enqueue(new NetEvent(NetEvent.Kinds.Opened, Text: Code));
                    break;
                case "joined":
                    MyId = (byte)root.GetProperty("id").GetInt32();
                    Me(root);
                    Open = true;
                    _in.Enqueue(new NetEvent(NetEvent.Kinds.Joined, MyId));
                    break;
                case "join":
                {
                    var id = (byte)root.GetProperty("id").GetInt32();
                    Accounts[id] = (Str(root, "name"), Bool(root, "owner"));
                    _in.Enqueue(new NetEvent(NetEvent.Kinds.FriendCame, id));
                    break;
                }
                case "leave":
                    _in.Enqueue(new NetEvent(NetEvent.Kinds.FriendLeft, (byte)root.GetProperty("id").GetInt32()));
                    break;
                case "error":
                    var reason = root.GetProperty("reason").GetString();
                    if (reason == "signin") SignInRefused = true;
                    Close(reason switch
                    {
                        "full" => $"That world is full: {Wire.MaxPlayers} farmers are already there.",
                        "signin" => "Your sign-in has run out. Sign in again: Settings, Account.",
                        _ => "No world is open with that code right now. Check it with your friend.",
                    });
                    break;
                case "kicked":
                    Close(Str(root, "text") is { Length: > 0 } why ? why : "The owner sent you home.");
                    break;
                case "closed":
                    Close("The host closed their world.");
                    break;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
        }
    }

    void Me(JsonElement root)
    {
        MyAccount = Str(root, "name");
        MyOwner = Bool(root, "owner");
    }

    static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    static bool Bool(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;

    /// <summary>Host: sends a friend home through the relay, with a word on why.</summary>
    public void Kick(byte id, string text)
    {
        if (!IsHost || id == 0 || _closed) return;
        var json = JsonSerializer.Serialize(new { t = "kick", id = (int)id, text });
        try { _out.Add((System.Text.Encoding.UTF8.GetBytes(json), true)); }
        catch (InvalidOperationException) { }
    }

    async Task SendLoop()
    {
        try
        {
            foreach (var (data, text) in _out.GetConsumingEnumerable(_stop.Token))
            {
                if (_ws.State != WebSocketState.Open) break;
                await _ws.SendAsync(data, text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, _stop.Token);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            Close(_stop.IsCancellationRequested ? null : "The connection broke.");
        }
    }

    void Close(string? reason)
    {
        if (_closed) return;
        _closed = true;
        Open = false;
        CloseReason ??= reason;
        _in.Enqueue(new NetEvent(NetEvent.Kinds.Closed, Text: CloseReason ?? "The connection closed."));
    }

    public bool TryNext(out NetEvent e) => _in.TryDequeue(out e);

    void Put(byte[] frame)
    {
        if (_closed) return;
        try { _out.Add((frame, false)); }
        catch (InvalidOperationException) { }
    }

    /// <summary>Guest: a message to the host.</summary>
    public void Send(byte[] msg)
    {
        if (!IsHost) Put(msg);
    }

    /// <summary>Host: a message to one friend.</summary>
    public void SendTo(byte id, byte[] msg)
    {
        if (!IsHost || id == 0) return;
        var frame = new byte[msg.Length + 1];
        frame[0] = id;
        msg.CopyTo(frame, 1);
        Put(frame);
    }

    /// <summary>Host: a message to every friend.</summary>
    public void Broadcast(byte[] msg)
    {
        if (!IsHost) return;
        var frame = new byte[msg.Length + 1];
        msg.CopyTo(frame, 1);
        Put(frame);
    }

    /// <summary>Says goodbye: closes the connection. Messages already queued are given a moment to go.</summary>
    public void Dispose()
    {
        if (_stop.IsCancellationRequested) return;
        _out.CompleteAdding();
        var ws = _ws;
        _ = Task.Run(async () =>
        {
            try
            {
                for (int i = 0; i < 20 && _out.Count > 0; i++) await Task.Delay(50);
                if (ws.State == WebSocketState.Open)
                {
                    using var t = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", t.Token);
                }
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
            {
            }
            _stop.Cancel();
            ws.Dispose();
        });
        Close(null);
    }
}
