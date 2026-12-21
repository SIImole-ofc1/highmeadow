using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// Pictures painted when first wanted and kept by key. When there are too many, the one used
/// longest ago gives up its place, and its patch of the atlas is painted over by the next picture
/// of the same size: so a cache that sees many keys (the character creator, a valley full of
/// villagers) neither fills the atlas nor makes what's on screen be painted again.
/// </summary>
public sealed class PaintedCache
{
    sealed class Entry
    {
        public required Sprite Sprite;
        public long Used;
    }

    readonly Dictionary<string, Entry> _have = new();
    readonly int _cap;
    long _clock;

    public PaintedCache(int cap) => _cap = cap;

    public int Count => _have.Count;

    public bool Has(string key) => _have.ContainsKey(key);

    public bool TryGet(string key, out Sprite sprite)
    {
        if (_have.TryGetValue(key, out var e))
        {
            e.Used = ++_clock;
            sprite = e.Sprite;
            return true;
        }
        sprite = null!;
        return false;
    }

    /// <summary>Uploads a painted picture and keeps it under this key.</summary>
    public Sprite Keep(GraphicsDevice gd, string key, Canvas picture)
    {
        if (_have.TryGetValue(key, out var had))
        {
            had.Used = ++_clock;
            return had.Sprite;
        }
        Sprite? sprite = null;
        if (_have.Count >= _cap)
        {
            string oldest = "";
            long first = long.MaxValue;
            foreach (var (k, e) in _have)
                if (e.Used < first) { first = e.Used; oldest = k; }
            var old = _have[oldest].Sprite;
            _have.Remove(oldest);
            if (old.Width == picture.W && old.Height == picture.H) sprite = Atlas.Repaint(old, picture.Premultiplied());
        }
        sprite ??= picture.ToTexture(gd);
        _have[key] = new Entry { Sprite = sprite, Used = ++_clock };
        return sprite;
    }
}
