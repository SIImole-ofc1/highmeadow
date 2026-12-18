using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Highmeadow.Net;

/// <summary>A friend, as the meadow post last told it.</summary>
public sealed record FriendInfo(string Name, bool Star, bool Online, string World, string Code);

/// <summary>A private message between two friends.</summary>
public sealed record FriendMessage(long Id, string From, string Text, DateTime Sent);

/// <summary>
/// Friends, kept on the meadow post (the relay) with the accounts: who they are, who's starred, who's
/// online and in which world (with its join code when friends may join), requests both ways, and private
/// messages that reach a friend wherever they are. Asks the post every few seconds while signed in, off
/// the game's thread; anything new waits in <see cref="News"/> for the game to show.
/// </summary>
public sealed class FriendsService
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    static string Base => NetSession.RelayUrl.Replace("wss://", "https://").Replace("ws://", "http://");

    readonly Settings _settings;
    readonly object _lock = new();
    List<FriendInfo> _friends = new();
    List<string> _incoming = new(), _outgoing = new();
    readonly Dictionary<string, List<FriendMessage>> _talk = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, int> _unread = new(StringComparer.OrdinalIgnoreCase);
    long _lastId = -1;
    float _wait;
    bool _busy, _first = true;
    string _token = "";

    /// <summary>Lines for the game to show: a message came, a request, a friend came online.</summary>
    public readonly ConcurrentQueue<(string Text, string? From)> News = new();

    /// <summary>The world this farmer is in, and its join code when friends may come (set by the game).</summary>
    public string World = "", Code = "";

    /// <summary>The friends window is open: ask more often.</summary>
    public bool Watching;

    /// <summary>The meadow post answered at least once since signing in.</summary>
    public bool Ready { get; private set; }

    public string? Problem { get; private set; }

    public FriendsService(Settings settings) => _settings = settings;

    public IReadOnlyList<FriendInfo> Friends { get { lock (_lock) return _friends.ToList(); } }
    public IReadOnlyList<string> Incoming { get { lock (_lock) return _incoming.ToList(); } }
    public IReadOnlyList<string> Outgoing { get { lock (_lock) return _outgoing.ToList(); } }

    public int Unread(string name) { lock (_lock) return _unread.GetValueOrDefault(name); }
    public int UnreadAll { get { lock (_lock) return _unread.Values.Sum(); } }

    public IReadOnlyList<FriendMessage> Talk(string name)
    {
        lock (_lock) return _talk.TryGetValue(name, out var list) ? list.ToList() : new List<FriendMessage>();
    }

    public void MarkRead(string name) { lock (_lock) _unread.Remove(name); }

    /// <summary>Every frame: asks the post now and then.</summary>
    public void Update(float dt)
    {
        if (!_settings.SignedIn)
        {
            if (_token.Length > 0) Forget();
            return;
        }
        if (_settings.AccountToken != _token)
        {
            Forget();
            _token = _settings.AccountToken;
        }
        _wait -= dt;
        if (_wait > 0 || _busy) return;
        _wait = Watching ? 3 : 10;
        _busy = true;
        var token = _token;
        long after = Math.Max(0, _lastId);
        string world = World, code = Code;
        _ = Task.Run(async () =>
        {
            try
            {
                var a = await Post("sync", new { token, world, code, after });
                if (token == _token) Take(a);
            }
            finally { _busy = false; }
        });
    }

    void Forget()
    {
        lock (_lock)
        {
            _friends = new();
            _incoming = new();
            _outgoing = new();
            _talk.Clear();
            _unread.Clear();
        }
        _lastId = -1;
        _first = true;
        _token = "";
        Ready = false;
    }

    void Take(AccountAnswer a)
    {
        if (!a.Ok)
        {
            Problem = a.Error;
            return;
        }
        Problem = null;
        var friends = (a.Body["friends"] as JsonArray ?? new()).OfType<JsonObject>()
            .Select(f => new FriendInfo(S(f, "name"), B(f, "star"), B(f, "online"), S(f, "world"), S(f, "code"))).ToList();
        var incoming = (a.Body["incoming"] as JsonArray ?? new()).Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0).ToList();
        var outgoing = (a.Body["outgoing"] as JsonArray ?? new()).Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0).ToList();
        lock (_lock)
        {
            if (!_first)
            {
                foreach (var f in friends)
                    if (f.Online && _friends.FirstOrDefault(o => o.Name == f.Name) is { Online: false })
                        News.Enqueue(($"{f.Name} is online{(f.World.Length > 0 ? ", in " + f.World : "")}.", null));
                foreach (var n in incoming.Except(_incoming)) News.Enqueue(($"{n} wants to be friends. Open Friends to answer.", null));
                foreach (var f in friends.Where(f => _outgoing.Contains(f.Name) && !_friends.Any(o => o.Name == f.Name)))
                    News.Enqueue(($"{f.Name} is your friend now!", null));
            }
            _friends = friends;
            _incoming = incoming;
            _outgoing = outgoing;
            foreach (var m in (a.Body["messages"] as JsonArray ?? new()).OfType<JsonObject>())
            {
                long id = m["id"]?.GetValue<long>() ?? 0;
                if (id <= _lastId) continue;
                var msg = new FriendMessage(id, S(m, "sender"), S(m, "text"), DateTimeOffset.FromUnixTimeMilliseconds(m["sent"]?.GetValue<long>() ?? 0).LocalDateTime);
                Add(msg.From, msg);
                _lastId = Math.Max(_lastId, id);
                // Messages from before the game started are waiting, not news.
                if (_first) continue;
                _unread[msg.From] = _unread.GetValueOrDefault(msg.From) + 1;
                News.Enqueue(($"{msg.From}: {msg.Text}", msg.From));
            }
            if (_first && _lastId < 0) _lastId = 0;
        }
        _first = false;
        Ready = true;
    }

    void Add(string with, FriendMessage m)
    {
        if (!_talk.TryGetValue(with, out var list)) _talk[with] = list = new();
        if (list.Any(x => x.Id == m.Id && m.Id != 0)) return;
        list.Add(m);
        if (list.Count > 80) list.RemoveAt(0);
    }

    static string S(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    static bool B(JsonObject o, string k) => o[k] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    static async Task<AccountAnswer> Post(string path, object body)
    {
        try
        {
            using var res = await Http.PostAsJsonAsync($"{Base}/friends/{path}", body);
            var json = JsonNode.Parse(await res.Content.ReadAsStringAsync()) as JsonObject ?? new JsonObject();
            return res.IsSuccessStatusCode ? new AccountAnswer(true, null, json)
                : new AccountAnswer(false, json["error"]?.GetValue<string>() ?? "The meadow post said no.", json);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            return new AccountAnswer(false, "Couldn't reach the meadow post. Are you online?", new JsonObject());
        }
    }

    /// <summary>Asks again soon, after a change.</summary>
    void Soon() => _wait = Math.Min(_wait, 0.3f);

    public async Task<AccountAnswer> Add(string name)
    {
        var a = await Post("add", new { token = _token, name });
        Soon();
        return a;
    }

    public async Task<AccountAnswer> Accept(string name) { var a = await Post("accept", new { token = _token, name }); Soon(); return a; }
    public async Task<AccountAnswer> Decline(string name) { var a = await Post("decline", new { token = _token, name }); Soon(); return a; }
    public async Task<AccountAnswer> Remove(string name) { var a = await Post("remove", new { token = _token, name }); Soon(); return a; }

    public async Task<AccountAnswer> Star(string name, bool star)
    {
        lock (_lock) _friends = _friends.Select(f => f.Name == name ? f with { Star = star } : f).ToList();
        var a = await Post("star", new { token = _token, name, star });
        Soon();
        return a;
    }

    /// <summary>Sends a private message, and keeps it in the talk at once.</summary>
    public async Task<AccountAnswer> Send(string name, string text)
    {
        var a = await Post("send", new { token = _token, name, text });
        if (a.Ok)
            lock (_lock) Add(name, new FriendMessage(0, _settings.AccountName, text, DateTime.Now));
        return a;
    }

    /// <summary>Fetches the last messages with a friend (both ways), for the talk window.</summary>
    public async Task LoadHistory(string name)
    {
        var a = await Post("history", new { token = _token, name });
        if (!a.Ok) return;
        var list = (a.Body["messages"] as JsonArray ?? new()).OfType<JsonObject>()
            .Select(m => new FriendMessage(m["id"]?.GetValue<long>() ?? 0, S(m, "sender"), S(m, "text"),
                DateTimeOffset.FromUnixTimeMilliseconds(m["sent"]?.GetValue<long>() ?? 0).LocalDateTime)).ToList();
        lock (_lock) _talk[name] = list;
    }
}
