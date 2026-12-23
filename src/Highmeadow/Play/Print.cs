using Highmeadow.Engine;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// A picture painted on another thread, and uploaded once it's wanted. One that's asked for ahead of time is uploaded as
/// soon as there's a frame for it (one picture a frame, so the game never stops for them).
/// </summary>
sealed class Print : IDisposable
{
    static readonly List<Print> Ahead = new();
    readonly Task<Canvas> _job;
    readonly bool _plain;
    Texture2D? _tex;

    /// <param name="plain">Its colours go up as they were painted, not multiplied by their alpha (for a shader that reads something else out of it).</param>
    public Print(Func<Canvas> paint, bool now = false, bool ahead = false, bool plain = false)
    {
        _plain = plain;
        _job = now ? Task.FromResult(paint()) : Task.Run(paint);
        if (ahead) Ahead.Add(this);
    }

    public bool Waiting => _tex == null && _job.IsCompletedSuccessfully;
    /// <summary>It's painted, whether it has been uploaded yet or not.</summary>
    public bool Done => _job.IsCompleted;

    public Texture2D? Tex
    {
        get
        {
            if (Waiting)
            {
                var c = _job.Result;
                _tex = new Texture2D(Gfx.Device, c.W, c.H);
                GlUpload.Set(_tex, null, _plain ? c.Px : c.Premultiplied());
            }
            return _tex;
        }
    }

    /// <summary>The picture, waited for if the painter isn't done with it.</summary>
    public Texture2D Now
    {
        get
        {
            _job.Wait();
            return Tex!;
        }
    }

    /// <summary>Called every frame: uploads one of the pictures that were asked for ahead of time.</summary>
    public static void UploadOne()
    {
        for (int i = 0; i < Ahead.Count; i++)
        {
            var p = Ahead[i];
            if (p._tex == null && !p._job.IsCompleted) continue;
            _ = p.Tex;
            Ahead.RemoveAt(i);
            return;
        }
    }

    public void Dispose() => _tex?.Dispose();
}
