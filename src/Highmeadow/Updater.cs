using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Highmeadow.Core;

namespace Highmeadow;

public enum UpdateStage { Idle, Checking, UpToDate, Available, Downloading, Installing, Restarting, Failed }

/// <summary>
/// Checks GitHub for a newer version of the game and installs it. The new app is swapped in by a small
/// script after the game quits, and then started again. Only the version number goes to GitHub.
/// </summary>
public sealed class Updater
{
    /// <summary>The GitHub repository the releases are published to.</summary>
    public const string Repo = "SIImole-ofc1/highmeadow";

    static readonly HttpClient Http = CreateClient();

    readonly object _lock = new();
    UpdateStage _stage;
    string _message = "";
    float _progress;
    ReleaseInfo? _latest;
    bool _quiet;

    public UpdateStage Stage { get { lock (_lock) return _stage; } }
    public string Message { get { lock (_lock) return _message; } }
    public float Progress { get { lock (_lock) return _progress; } }
    public ReleaseInfo? Latest { get { lock (_lock) return _latest; } }
    public bool Busy => Stage is UpdateStage.Checking or UpdateStage.Downloading or UpdateStage.Installing or UpdateStage.Restarting;

    /// <summary>Set once the new version is ready: the game should quit so it can be swapped in.</summary>
    public bool ReadyToQuit => Stage == UpdateStage.Restarting;

    public static Version CurrentVersion =>
        ReleaseFeed.Normalize(Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0));

    public static string VersionText(Version v) => $"{v.Major}.{v.Minor}.{v.Build}";

    /// <summary>The Windows installer, which also does updates when run quietly.</summary>
    public const string WindowsSetup = "Highmeadow-Windows-Setup.exe";

    /// <summary>The download made for this computer: the Windows installer, or the zip for this kind of Mac.</summary>
    public static string AssetName => OperatingSystem.IsWindows() ? WindowsSetup :
        $"Highmeadow-mac-{(RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64")}.zip";

    /// <summary>On Windows, the folder the installer put the game in, or null (started from the code, say).</summary>
    public static string? WindowsInstallDir
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return null;
            var dir = AppContext.BaseDirectory.TrimEnd('\\', '/');
            return File.Exists(Path.Combine(dir, "Uninstall Highmeadow.exe")) ? dir : null;
        }
    }

    /// <summary>The Highmeadow.app the game is running from, or null (for example when started with dotnet run).</summary>
    public static string? AppBundlePath
    {
        get
        {
            if (!OperatingSystem.IsMacOS()) return null;
            var macOs = AppContext.BaseDirectory.TrimEnd('/');
            var contents = Path.GetDirectoryName(macOs);
            var app = contents == null ? null : Path.GetDirectoryName(contents);
            if (Path.GetFileName(macOs) != "MacOS" || Path.GetFileName(contents) != "Contents" ||
                app == null || !app.EndsWith(".app", StringComparison.Ordinal))
                return null;
            return app;
        }
    }

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd($"Highmeadow/{VersionText(CurrentVersion)}");
        return c;
    }

    void Set(UpdateStage stage, string message, float progress = 0)
    {
        lock (_lock)
        {
            _stage = stage;
            _message = message;
            _progress = progress;
        }
    }

    // ───────────────────────── Checking ─────────────────────────

    /// <summary>Looks for a newer version in the background. A quiet check says nothing if it fails.</summary>
    public void Check(bool quiet = false)
    {
        if (Busy) return;
        lock (_lock) _quiet = quiet;
        Set(UpdateStage.Checking, "Checking for updates...");
        _ = Task.Run(CheckAsync);
    }

    async Task CheckAsync()
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repo}/releases/latest");
            req.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var resp = await Http.SendAsync(req, cts.Token);
            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                Fail("No versions have been published yet.");
                return;
            }
            if (resp.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                Fail("GitHub asked us to wait. Try again in a little while.");
                return;
            }
            if (!resp.IsSuccessStatusCode)
            {
                Fail($"GitHub answered with an error ({(int)resp.StatusCode}). Try again later.");
                return;
            }

            var info = ReleaseFeed.Parse(await resp.Content.ReadAsStringAsync(cts.Token), AssetName);
            if (info == null)
            {
                Fail("Couldn't read the list of versions.");
                return;
            }
            lock (_lock) _latest = info;

            var current = CurrentVersion;
            if (!ReleaseFeed.IsNewer(info.Version, current))
                Set(UpdateStage.UpToDate, $"You have the newest version ({VersionText(current)}).");
            else if (info.DownloadUrl == null)
                Fail($"Version {VersionText(info.Version)} is out, but there's no download for this computer yet.");
            else
                Set(UpdateStage.Available, $"Version {VersionText(info.Version)} is ready to install.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            Fail("Couldn't reach GitHub. Are you online?");
        }
    }

    void Fail(string message)
    {
        bool quiet;
        lock (_lock) quiet = _quiet;
        if (quiet) Set(UpdateStage.Idle, "");
        else Set(UpdateStage.Failed, message);
    }

    // ───────────────────────── Installing ─────────────────────────

    /// <summary>Why the update can't be installed into this copy of the game, or null if it can.</summary>
    public static string? CantInstallReason()
    {
        if (OperatingSystem.IsWindows())
            return WindowsInstallDir == null
                ? "Updates install into a copy of Highmeadow put there by its installer. Download the installer from the releases page."
                : null;
        var app = AppBundlePath;
        if (app == null)
            return "Updates install into the Highmeadow app. This copy was started from the code, so it can't update itself.";
        if (app.Contains("/AppTranslocation/", StringComparison.Ordinal) || app.StartsWith("/Volumes/", StringComparison.Ordinal))
            return "Move Highmeadow into your Applications folder first, then update.";
        try
        {
            var probe = Path.Combine(Path.GetDirectoryName(app)!, $".highmeadow-write-test-{Environment.ProcessId}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "The game isn't allowed to change the folder it's in. Move it to your Applications folder.";
        }
        return null;
    }

    /// <summary>Downloads and unpacks the new version in the background, then asks the game to quit.</summary>
    public void Install()
    {
        var info = Latest;
        if (Busy || info?.DownloadUrl == null) return;
        if (CantInstallReason() is { } reason)
        {
            Set(UpdateStage.Failed, reason);
            return;
        }
        lock (_lock) _quiet = false;
        Set(UpdateStage.Downloading, $"Downloading version {VersionText(info.Version)}...");
        _ = Task.Run(() => InstallAsync(info));
    }

    async Task InstallAsync(ReleaseInfo info)
    {
        var work = Path.Combine(Path.GetTempPath(), $"highmeadow-update-{VersionText(info.Version)}");
        try
        {
            if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
            Directory.CreateDirectory(work);
            var zip = Path.Combine(work, OperatingSystem.IsWindows() ? WindowsSetup : "update.zip");

            // Download, with progress.
            using (var resp = await Http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                long total = resp.Content.Headers.ContentLength ?? info.Size;
                await using var src = await resp.Content.ReadAsStreamAsync();
                await using var dst = File.Create(zip);
                var buffer = new byte[81920];
                long done = 0;
                int n;
                while ((n = await src.ReadAsync(buffer)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, n));
                    done += n;
                    if (total > 0)
                        Set(UpdateStage.Downloading, $"Downloading version {VersionText(info.Version)}...", Math.Min(1, done / (float)total));
                }
            }

            // Make sure the download is exactly what was published.
            if (info.Sha256 != null)
            {
                await using var f = File.OpenRead(zip);
                var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(f));
                if (hash != info.Sha256)
                {
                    Set(UpdateStage.Failed, "The download was damaged on the way. Try again.");
                    return;
                }
            }

            if (OperatingSystem.IsWindows())
            {
                StartWindowsSetup(zip);
                Set(UpdateStage.Restarting, $"Restarting into version {VersionText(info.Version)}...", 1);
                return;
            }

            var app = AppBundlePath!;
            Set(UpdateStage.Installing, "Unpacking...", 1);
            var unpacked = Path.Combine(work, "unpacked");
            if (Run("/usr/bin/ditto", "-x", "-k", zip, unpacked) != 0)
            {
                Set(UpdateStage.Failed, "Couldn't unpack the new version.");
                return;
            }
            var newApp = Path.Combine(unpacked, "Highmeadow.app");
            if (!File.Exists(Path.Combine(newApp, "Contents", "MacOS", "Highmeadow")))
            {
                Set(UpdateStage.Failed, "The download didn't contain the game.");
                return;
            }
            Run("/usr/bin/xattr", "-dr", "com.apple.quarantine", newApp);

            // A little script swaps the apps once the game has quit, then starts the new one.
            var script = Path.Combine(work, "install.sh");
            await File.WriteAllTextAsync(script, SwapScript);
            var psi = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
            foreach (var a in new[] { script, Environment.ProcessId.ToString(), app, newApp, Path.Combine(work, "install.log") })
                psi.ArgumentList.Add(a);
            Process.Start(psi);

            Set(UpdateStage.Restarting, $"Restarting into version {VersionText(info.Version)}...", 1);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            Set(UpdateStage.Failed, "The download didn't finish. Check your connection and try again.");
        }
    }

    /// <summary>
    /// Once the game has quit, runs the new installer quietly over this copy (/S), and it starts the new
    /// version when it's done (/RUN). PowerShell waits for the game, in a hidden window.
    /// </summary>
    static void StartWindowsSetup(string setup)
    {
        static string Quote(string s) => "'" + s.Replace("'", "''") + "'";
        // The installer finds this copy's folder in the registry, where it noted it last time.
        var command =
            $"Wait-Process -Id {Environment.ProcessId} -Timeout 60 -ErrorAction SilentlyContinue; " +
            $"Start-Process -FilePath {Quote(setup)} -ArgumentList '/S','/RUN'";
        var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in new[] { "-NoProfile", "-NonInteractive", "-WindowStyle", "Hidden", "-Command", command })
            psi.ArgumentList.Add(a);
        Process.Start(psi);
    }

    const string SwapScript = """
        #!/bin/sh
        # Waits for Highmeadow to quit, puts the new version in place of the old one, and starts it.
        PID="$1"; APP="$2"; NEW="$3"; LOG="$4"
        exec >"$LOG" 2>&1
        i=0
        while kill -0 "$PID" 2>/dev/null && [ "$i" -lt 600 ]; do sleep 0.1; i=$((i+1)); done
        OLD="$APP.old-$$"
        if mv "$APP" "$OLD"; then
          if mv "$NEW" "$APP"; then
            rm -rf "$OLD"
            echo "updated"
          else
            mv "$OLD" "$APP"
            echo "couldn't move the new version in; kept the old one"
          fi
        fi
        open "$APP"
        """;

    static int Run(string file, params string[] args)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode;
    }

    // ───────────────────────── From the command line ─────────────────────────

    /// <summary>Highmeadow --update: checks, installs if there's something newer, and restarts. Prints what happens.</summary>
    public static int RunFromCommandLine()
    {
        Console.WriteLine($"Highmeadow {VersionText(CurrentVersion)}");
        var u = new Updater();
        u.Check();
        var last = "";
        while (true)
        {
            Thread.Sleep(100);
            var stage = u.Stage;
            var msg = u.Message;
            if (stage == UpdateStage.Downloading) msg += $" {(int)(u.Progress * 100)}%";
            if (msg != last && (stage != UpdateStage.Downloading || msg.EndsWith("0%") || msg.EndsWith("100%")))
            {
                Console.WriteLine(msg);
                last = msg;
            }
            switch (stage)
            {
                case UpdateStage.Available:
                    u.Install();
                    break;
                case UpdateStage.UpToDate:
                    return 0;
                case UpdateStage.Failed:
                    return 1;
                case UpdateStage.Restarting:
                    return 0;
            }
        }
    }
}
