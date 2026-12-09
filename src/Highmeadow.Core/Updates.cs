using System.Text.Json;

namespace Highmeadow.Core;

/// <summary>A published version of the game, as listed on GitHub.</summary>
public sealed record ReleaseInfo(Version Version, string Tag, string? DownloadUrl, long Size, string? Sha256, string Notes);

/// <summary>Reads GitHub's "latest release" answer and compares versions.</summary>
public static class ReleaseFeed
{
    /// <summary>
    /// Reads the JSON from api.github.com/repos/OWNER/REPO/releases/latest.
    /// <paramref name="assetName"/> is the download this computer needs. Returns null if the answer can't be understood.
    /// </summary>
    public static ReleaseInfo? Parse(string json, string assetName)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tag_name", out var tagEl)) return null;
            string tag = tagEl.GetString() ?? "";
            if (!TryParseVersion(tag, out var version)) return null;

            string notes = root.TryGetProperty("body", out var body) && body.ValueKind == JsonValueKind.String
                ? body.GetString() ?? ""
                : "";

            string? url = null, sha = null;
            long size = 0;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assets.EnumerateArray())
                {
                    if (!a.TryGetProperty("name", out var name) || name.GetString() != assetName) continue;
                    url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                    size = a.TryGetProperty("size", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64() : 0;
                    if (a.TryGetProperty("digest", out var d) && d.GetString() is { } digest &&
                        digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                        sha = digest["sha256:".Length..].ToLowerInvariant();
                }
            }
            return new ReleaseInfo(version, tag, url, size, sha, notes);
        }
    }

    /// <summary>Reads "v1.0.12", "1.0.12" or "1.0.12.0".</summary>
    public static bool TryParseVersion(string text, out Version version)
    {
        text = text.Trim().TrimStart('v', 'V');
        int cut = text.IndexOfAny(['+', '-', ' ']);
        if (cut >= 0) text = text[..cut];
        if (Version.TryParse(text, out var v))
        {
            version = Normalize(v);
            return true;
        }
        version = new Version(0, 0, 0);
        return false;
    }

    /// <summary>Treats 1.0.5 and 1.0.5.0 as the same version.</summary>
    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    public static bool IsNewer(Version candidate, Version current) => Normalize(candidate) > Normalize(current);

    /// <summary>The first few lines of release notes, without list markers, for showing in the game.</summary>
    public static IReadOnlyList<string> NoteLines(string notes, int max) =>
        notes.Split('\n')
            .Select(l => l.Trim().TrimStart('-', '*', '•').Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Take(max)
            .ToList();
}
