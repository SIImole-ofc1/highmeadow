using System.Diagnostics;

namespace Highmeadow.Engine;

/// <summary>
/// Times the parts of a frame during performance runs (--perf, --hitches). Each Mark closes the section
/// before it; Report lists them for a slow frame. Does nothing in normal play.
/// </summary>
public static class Prof
{
    public static bool On;
    /// <summary>What the game is doing (the scene's mode), shown beside a slow frame.</summary>
    public static string Note = "";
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

    static readonly Stopwatch Frame = Stopwatch.StartNew();

    /// <summary>Restarts the frame clock that <see cref="Caller"/> reads.</summary>
    public static void NewFrame() => Frame.Restart();

    /// <summary>The first method outside the engine on the stack, and how far into the frame it is.</summary>
    public static string Caller()
    {
        var st = new StackTrace(2, false);
        foreach (var f in st.GetFrames())
        {
            var m = f.GetMethod();
            var t = m?.DeclaringType;
            if (t == null || t.Namespace == "Highmeadow.Engine") continue;
            string type = t.DeclaringType != null ? t.DeclaringType.Name : t.Name;
            return $"{type}.{m!.Name}@{Frame.Elapsed.TotalMilliseconds:0}";
        }
        return "?";
    }

    public static string Report() =>
        string.Join(", ", Parts.Where(p => p.Ms >= 0.5).Select(p => $"{p.Name} {p.Ms:0.0}"));
}
