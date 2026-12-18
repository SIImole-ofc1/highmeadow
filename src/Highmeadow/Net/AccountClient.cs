using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Highmeadow.Net;

/// <summary>What the account server said: a body on success, or why not.</summary>
public sealed record AccountAnswer(bool Ok, string? Error, JsonObject Body)
{
    public string? Text(string key) => Body[key]?.GetValue<string>();
    public bool Flag(string key) => Body[key] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
}

/// <summary>
/// Accounts for playing together, kept by the relay (see server/relay): a name and a password, a token
/// the game keeps once signed in, and the owner's flag. Every call runs off the game's thread.
/// </summary>
public static class AccountClient
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// <summary>The relay's address, as https rather than wss.</summary>
    static string Base => NetSession.RelayUrl.Replace("wss://", "https://").Replace("ws://", "http://");

    static async Task<AccountAnswer> Post(string path, object body)
    {
        try
        {
            using var res = await Http.PostAsJsonAsync($"{Base}/account/{path}", body);
            var text = await res.Content.ReadAsStringAsync();
            var json = JsonNode.Parse(text) as JsonObject ?? new JsonObject();
            if (res.IsSuccessStatusCode) return new AccountAnswer(true, null, json);
            return new AccountAnswer(false, json["error"]?.GetValue<string>() ?? "The meadow post said no.", json);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            return new AccountAnswer(false, "Couldn't reach the meadow post. Are you online?", new JsonObject());
        }
    }

    public static Task<AccountAnswer> Create(string name, string password, string code) =>
        Post("create", new { name, password, code });

    public static Task<AccountAnswer> Login(string name, string password) => Post("login", new { name, password });

    public static Task<AccountAnswer> Me(string token) => Post("me", new { token });

    public static Task<AccountAnswer> Logout(string token) => Post("logout", new { token });

    public static Task<AccountAnswer> ChangePassword(string token, string old, string password) =>
        Post("password", new { token, old, password });

    public static Task<AccountAnswer> Claim(string token, string code) => Post("claim", new { token, code });

    public static Task<AccountAnswer> Reset(string token, string name, string password) =>
        Post("reset", new { token, name, password });

    /// <summary>
    /// At start: asks whether the saved sign-in still holds, and keeps the name and owner flag up to date.
    /// Offline, the saved ones stand.
    /// </summary>
    public static void Refresh(Settings s)
    {
        if (s.AccountToken.Length == 0) return;
        var token = s.AccountToken;
        _ = Task.Run(async () =>
        {
            var a = await Me(token);
            if (s.AccountToken != token) return;
            if (a.Ok)
            {
                s.AccountName = a.Text("name") ?? s.AccountName;
                s.AccountOwner = a.Flag("owner");
                s.Save();
            }
            else if (a.Body.ContainsKey("error"))
            {
                // The server answered, and the token is no good any more (the password changed).
                s.SignOut();
                s.Save();
            }
        });
    }
}
