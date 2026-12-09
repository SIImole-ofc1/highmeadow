using System.Diagnostics;

namespace Highmeadow.Engine;

/// <summary>
/// Times the parts of a frame during performance runs (--perf). Each Mark closes the section
/// before it; Report lists them for a slow frame. Does nothing in normal play.
/// </summary>
public static class Prof
{
    public static bool On;
    static readonly Stopwatch Watch = new();
    static readonly List<(string Name, double Ms)> Parts = new();

    public static void Start()
    {
        if (!On) return;
        Parts.Clear();
        Watch.Restart();
    }

    public static void Mark(string name)
    {
        if (!On) return;
        Parts.Add((name, Watch.Elapsed.TotalMilliseconds));
        Watch.Restart();
    }

    public static string Report() =>
        string.Join(", ", Parts.Where(p => p.Ms >= 0.5).Select(p => $"{p.Name} {p.Ms:0.0}"));
}
