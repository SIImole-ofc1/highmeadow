using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// One of the valley's paintings in a gilt frame: painted on another thread, faded in when it's ready,
/// drifting slowly closer, with its name on a brass plate. The frame is drawn on the small screen; the
/// painting itself at full resolution over it.
/// </summary>
public sealed class PaintingFrame
{
    Task<Color[]>? _job;
    Texture2D? _tex;
    int _pw, _ph, _art = -1;
    float _in, _t;
    /// <summary>The last texture, let go when the next painting is made.</summary>
    static Texture2D? _last;

    public int Art => _art;
    public bool Ready => _tex != null;

    /// <summary>Starts painting a picture (a random one unless given), sized for the screen.</summary>
    public void Start(int? which = null, bool now = false)
    {
        _art = ((which ?? Random.Shared.Next(Paintings.Count)) % Paintings.Count + Paintings.Count) % Paintings.Count;
        _tex = null;
        _in = 0;
        _t = 0;
        _pw = Math.Clamp(260 * Math.Max(2, HighmeadowGame.Scale), 520, 1100);
        _ph = _pw * 3 / 4;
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
                _tex.SetData(_job.Result);
            }
            _job = null;
        }
        if (_tex != null) _in = Math.Min(1, _in + dt * 1.5f);
    }

    /// <summary>The frame, a placeholder while it paints, and the name plate under it (alpha a).</summary>
    public void DrawFrame(SpriteBatch sb, Rectangle fr, float a)
    {
        var f = Gfx.Font;
        sb.Fill(new Rectangle(fr.X - 3, fr.Y + 1, fr.Width + 10, fr.Height + 8), Color.Black * (0.5f * a));
        sb.Fill(new Rectangle(fr.X - 6, fr.Y - 6, fr.Width + 12, fr.Height + 12), Hex(0x3A2418) * a);
        sb.Fill(new Rectangle(fr.X - 6, fr.Y - 6, fr.Width + 12, 1), Hex(0x6A4A30) * a);
        sb.Fill(new Rectangle(fr.X - 3, fr.Y - 3, fr.Width + 6, fr.Height + 6), Hex(0xC89A40) * a);
        sb.Fill(new Rectangle(fr.X - 2, fr.Y - 2, fr.Width + 4, fr.Height + 4), Hex(0x5A3A20) * a);
        sb.Fill(fr, Hex(0x221A16) * a);
        if (_in < 1)
        {
            float k = (1 - _in) * a;
            for (int i = 0; i < 6; i++)
            {
                float y = fr.Y + 20 + i * (fr.Height - 40) / 6f, run = (_t * 0.6f + i * 0.17f) % 1;
                sb.Fill(new Rectangle(fr.X + 20, (int)y, (int)((fr.Width - 40) * run), 2), Hex(0x3A2E26) * k);
            }
        }
        if (_art < 0) return;
        string name = Paintings.All[_art].Name;
        int nw = f.Measure(name) + 14;
        var plate = new Rectangle(fr.Center.X - nw / 2, fr.Bottom + 8, nw, 13);
        sb.Fill(plate, Hex(0x8A6A30) * a);
        sb.Fill(new Rectangle(plate.X + 1, plate.Y + 1, plate.Width - 2, plate.Height - 2), Hex(0xC8A050) * a);
        sb.Fill(new Rectangle(plate.X + 1, plate.Y + 1, plate.Width - 2, 1), Hex(0xF0D890) * a);
        f.Draw(sb, name, new Vector2(plate.Center.X - f.Measure(name) / 2, plate.Y + 2), Hex(0x3A2410) * a);
    }

    /// <summary>The painting at full resolution into the frame (fr in small-screen pixels; view is where the small screen landed).</summary>
    public void DrawHiRes(SpriteBatch sb, Rectangle view, Rectangle fr, float a)
    {
        if (_tex == null) return;
        float sx = view.Width / (float)HighmeadowGame.ViewW, sy = view.Height / (float)HighmeadowGame.ViewH;
        var dest = new Rectangle(view.X + (int)MathF.Round(fr.X * sx), view.Y + (int)MathF.Round(fr.Y * sy),
            (int)MathF.Round(fr.Width * sx), (int)MathF.Round(fr.Height * sy));
        float zoom = 1 + 0.07f * Math.Min(1, _t / 30f);
        int cw = (int)(_pw / zoom), ch = (int)(_ph / zoom);
        float pan = MathF.Sin(_t * 0.05f) * 0.5f + 0.5f;
        var src = new Rectangle((int)((_pw - cw) * pan), (_ph - ch) / 2, cw, ch);
        sb.Draw(_tex, dest, src, Color.White * (_in * a));
    }

    /// <summary>A painting frame filling the right of the screen, beside a column 204 wide on the left.</summary>
    public static Rectangle RightOfColumn(int bottomRoom = 75)
    {
        int w = HighmeadowGame.ViewW, h = HighmeadowGame.ViewH;
        int fw = Math.Min(w - 204 - 16, (int)((h - bottomRoom) * 4f / 3)), fh = fw * 3 / 4;
        int fx = 204 + (w - 204 - 16 - fw) / 2, fy = 22 + Math.Max(0, (h - bottomRoom - fh) / 2);
        return new Rectangle(fx, fy, fw, fh);
    }
}
