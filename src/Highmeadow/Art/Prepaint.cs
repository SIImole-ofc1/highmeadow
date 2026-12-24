using System.Collections.Concurrent;
using System.Diagnostics;
using Highmeadow.Core;
using Highmeadow.Engine;

namespace Highmeadow.Art;

/// <summary>
/// Paints people's sheets and portraits on worker threads before they're wanted, so that a village
/// coming into view, a merchant's wagon or a friend in new clothes doesn't stop the game for the
/// milliseconds each one takes to paint. What's finished is uploaded a little at a time, at the
/// start of a frame. Anything drawn before its turn comes is simply painted then, as before.
/// </summary>
public static class Prepaint
{
    enum Kind { Farmer, Bust, Backdrop, Room }

    static readonly ConcurrentQueue<(Kind Kind, string Key, Canvas? Picture)> Done = new();
    // Being painted now; touched only on the main thread.
    static readonly HashSet<string> Asked = new();
    const int MaxAsked = 32;

    /// <summary>How many pictures were painted ahead of time (for the perf run).</summary>
    public static int Painted { get; private set; }

    public static void Farmer(Appearance look)
    {
        var key = look.Key;
        if (Sprites.HasFarmerSheet(key) || !Ask("f" + key)) return;
        var copy = look.Clone();
        Task.Run(() => Finish(Kind.Farmer, key, () => Sprites.PaintFarmerSheet(copy)));
    }

    /// <summary>Someone's portrait in one mood.</summary>
    public static void Bust(BustLook b, Mood mood = Mood.Calm)
    {
        var key = Sprites.BustKey(b, mood);
        if (Sprites.HasBust(b, mood) || !Ask("b" + key)) return;
        var copy = b with { Look = b.Look.Clone() };
        Task.Run(() => Finish(Kind.Bust, key, () => Sprites.PaintBust(copy, mood)));
    }

    /// <summary>The pictures behind the portraits: few, so they're all painted once, early.</summary>
    public static void Backdrops()
    {
        foreach (var scene in Enum.GetValues<BustScene>())
        {
            if (Sprites.HasBustBackdrop(scene) || !Ask("s" + scene)) continue;
            var s = scene;
            Task.Run(() => Finish(Kind.Backdrop, s.ToString(), () => Sprites.PaintBustScene(s)));
        }
    }

    /// <summary>The inside of a shop the farmer is close to.</summary>
    public static void ShopRoom(VillagerRole role, bool mirrored, int look, int rank)
    {
        var key = Sprites.ShopRoomKey(role, mirrored, look, rank);
        if (Sprites.HasShopRoom(key) || !Ask("r" + key)) return;
        Task.Run(() => Finish(Kind.Room, key, () => Sprites.PaintShopRoom(role, mirrored, look, rank)));
    }

    /// <summary>The home of one of the four who can be courted.</summary>
    public static void HomeRoom(int who)
    {
        var key = Sprites.HomeKey(who);
        if (Sprites.HasShopRoom(key) || !Ask("r" + key)) return;
        Task.Run(() => Finish(Kind.Room, key, () => Sprites.PaintHomeRoom(who)));
    }

    static bool Ask(string key) => Asked.Count < MaxAsked && Asked.Add(key);

    static void Finish(Kind kind, string key, Func<Canvas> paint)
    {
        Canvas? picture = null;
        try { picture = paint(); }
        catch (Exception) { /* it's painted when it's first drawn instead */ }
        Done.Enqueue((kind, key, picture));
    }

    /// <summary>Once a frame, on the main thread: uploads what's finished, for at most about a millisecond.</summary>
    public static void Upload()
    {
        if (Done.IsEmpty) return;
        long start = Stopwatch.GetTimestamp();
        while (Done.TryDequeue(out var d))
        {
            Asked.Remove(d.Kind switch { Kind.Farmer => "f", Kind.Bust => "b", Kind.Room => "r", _ => "s" } + d.Key);
            if (d.Picture == null) continue;
            switch (d.Kind)
            {
                case Kind.Farmer: Sprites.KeepFarmerSheet(d.Key, d.Picture); break;
                case Kind.Bust: Sprites.KeepBust(d.Key, d.Picture); break;
                case Kind.Room: Sprites.KeepShopRoom(d.Key, d.Picture); break;
                default: Sprites.KeepBustBackdrop(Enum.Parse<BustScene>(d.Key), d.Picture); break;
            }
            Painted++;
            if (Stopwatch.GetElapsedTime(start).TotalMilliseconds > 1) break;
        }
    }
}
