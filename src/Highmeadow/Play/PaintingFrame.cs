using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// One of the valley's paintings filling the right of the screen with no frame: painted on another
/// thread, faded in when it's ready, drifting slowly closer, and melting softly into the dark on its left
/// (and a little at the top and bottom). Used by the loading screen and the morning page.
/// </summary>
public sealed class PaintingFrame
{
    Task<Color[]>? _job;
    Texture2D? _tex;
    int _pw, _ph, _art = -1;
    float _in, _t;
    /// <summary>The last texture, let go when the next painting is made.</summary>
    static Texture2D? _last;
    /// <summary>Soft ramps from solid to clear, across and down, for the painting's melting edges.</summary>
    static Texture2D? _rampX, _rampY;

    public int Art => _art;
    public bool Ready => _tex != null;

    /// <summary>Where the painting lies: the right of the screen from a little left of middle, top to bottom.</summary>
    public static Rectangle Region
    {
        get
        {
            int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
            int x = (int)(w * 0.42f);
            return new Rectangle(x, 0, w - x, h);
        }
    }

    /// <summary>Starts painting a picture (a random one unless given), sized for the screen.</summary>
    public void Start(int? which = null, bool now = false)
    {
        _art = ((which ?? Random.Shared.Next(Paintings.Count)) % Paintings.Count + Paintings.Count) % Paintings.Count;
        _tex = null;
        _in = 0;
        _t = 0;
        // Tall enough to cover the screen's height at full resolution (a 4:3 canvas, cropped to fit).
        var reg = Region;
        float cover = Math.Max(reg.Height, reg.Width * 3f / 4);
        _ph = Math.Clamp((int)(cover * Math.Max(2, HighmeadowGame.Scale)), 540, 960);
        _pw = _ph * 4 / 3;
        int a = _art, w = _pw, h = _ph;
        _job = now ? Task.FromResult(Paintings.Paint(a, w, h)) : Task.Run(() => Paintings.Paint(a, w, h));
    }

    public void Update(float dt, GraphicsDevice gd)
    {
        _t += dt;
        if (_tex == null && _job is { IsCompleted: true })
        {
            if (_job.IsCompletedSuccessfully)
            {
                _last?.Dispose();
                _tex = _last = new Texture2D(gd, _pw, _ph);
                GlUpload.Set(_tex, null, _job.Result);
            }
            _job = null;
        }
        if (_tex != null) _in = Math.Min(1, _in + dt * 1.2f);
    }

    /// <summary>While it paints: a faint light where it will be, so the dark isn't empty.</summary>
    public void DrawBack(SpriteBatch sb, float a)
    {
        var reg = Region;
        float k = (1 - _in) * a * (0.6f + 0.4f * MathF.Sin(_t * 2.5f));
        sb.Draw(Gfx.Glow, new Rectangle(reg.X + reg.Width / 6, reg.Height / 6, reg.Width * 5 / 6, reg.Height * 2 / 3), Hex(0x3A2E26) * k);
    }

    /// <summary>The painting at full resolution (view is where the small screen landed on the window), melting into edge on its left.</summary>
    public void DrawHiRes(SpriteBatch sb, Rectangle view, float a, Color edge)
    {
        if (_tex == null) return;
        Ramps(sb.GraphicsDevice);
        var reg = Region;
        float sx = view.Width / (float)HighmeadowGame.ViewW, sy = view.Height / (float)HighmeadowGame.ViewH;
        var dest = new Rectangle(view.X + (int)MathF.Round(reg.X * sx), view.Y + (int)MathF.Round(reg.Y * sy),
            view.Right - (view.X + (int)MathF.Round(reg.X * sx)), (int)MathF.Round(reg.Height * sy));
        // Crop the 4:3 canvas to the region's shape, then drift slowly closer.
        float aspect = dest.Width / (float)Math.Max(1, dest.Height);
        int cw = _pw, ch = _ph;
        if (aspect < _pw / (float)_ph) cw = (int)(_ph * aspect); else ch = (int)(_pw / aspect);
        float zoom = 1 + 0.07f * Math.Min(1, _t / 30f);
        cw = (int)(cw / zoom); ch = (int)(ch / zoom);
        float pan = MathF.Sin(_t * 0.05f) * 0.5f + 0.5f;
        var src = new Rectangle((int)((_pw - cw) * pan), (_ph - ch) / 2, cw, ch);
        float k = _in * a;
        sb.Draw(_tex, dest, src, Color.White * k);
        // The left edge melts into the dark; the top and bottom just a little.
        int fw = (int)(dest.Width * 0.42f), fh = (int)(dest.Height * 0.12f);
        sb.Draw(_rampX!, new Rectangle(dest.X - 1, dest.Y, fw, dest.Height), edge * k);
        sb.Draw(_rampY!, new Rectangle(dest.X, dest.Y, dest.Width, fh), edge * (0.55f * k));
        sb.Draw(_rampY!, new Rectangle(dest.X, dest.Bottom - fh, dest.Width, fh), null, edge * (0.7f * k), 0, Vector2.Zero, SpriteEffects.FlipVertically, 0);
    }

    static void Ramps(GraphicsDevice gd)
    {
        if (_rampX != null) return;
        const int n = 128;
        var data = new Color[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1), v = 1 - t * t * (3 - 2 * t);
            data[i] = Color.White * v;
        }
        _rampX = new Texture2D(gd, n, 1);
        _rampX.SetData(data);
        _rampY = new Texture2D(gd, 1, n);
        _rampY.SetData(data);
    }
}
