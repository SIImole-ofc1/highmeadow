using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Engine;

/// <summary>
/// The game's mouse pointer: a chunky white pixel mitten with a dark outline and a soft shadow, set as the
/// system cursor (so it never lags behind the mouse) at the game's pixel size; and a burst of sparks and a
/// little star wherever you click.
/// </summary>
public static class Pointer
{
    // O outline, W white, S shade, D shadow under it.
    static readonly string[] Art =
    {
        ".OO..........",
        "OWWO.........",
        "OWWWOO.......",
        "OWWWWWOO.....",
        "OWWWWWWWO....",
        "OWWWWWWWWO...",
        "OWWWWWWWWWO..",
        "OWWWWWWWWWWO.",
        "OWWWWWWWWWSO.",
        "OWWWWOWWWSSO.",
        "OWWWSOOWWSSO.",
        ".OWSO..OSSO..",
        "..OO....OO...",
    };

    static int _scale = -1;
    static MouseCursor? _cursor;

    /// <summary>The game's pointer, or the system's own when turned off in Settings.</summary>
    public static void Use(GraphicsDevice gd, bool custom, int scale)
    {
        if (custom) { Apply(gd, scale); return; }
        _scale = -1;
        try { Mouse.SetCursor(MouseCursor.Arrow); } catch (InvalidOperationException) { }
    }

    static float _reassertT;

    /// <summary>
    /// Puts the game's pointer back. The system can quietly swap in its own arrow (a new scene after a
    /// world loads, the window getting focus back, a resize), so this is called at those moments and
    /// every couple of seconds besides.
    /// </summary>
    public static void Reassert(float dt, bool now)
    {
        _reassertT -= dt;
        if (_cursor == null || _scale < 0 || (!now && _reassertT > 0)) return;
        _reassertT = 2;
        try { Mouse.SetCursor(_cursor); } catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException) { }
    }

    /// <summary>Makes the pointer at this pixel size (only when the size changed).</summary>
    public static void Apply(GraphicsDevice gd, int scale)
    {
        scale = Math.Clamp(scale, 1, 4);
        if (scale == _scale) return;
        _scale = scale;
        int aw = Art[0].Length, ah = Art.Length;
        int w = (aw + 1) * scale, h = (ah + 1) * scale;
        var px = new Color[w * h];
        void Put(int ax, int ay, Color c)
        {
            for (int y = 0; y < scale; y++)
                for (int x = 0; x < scale; x++)
                {
                    int i = (ay * scale + y) * w + ax * scale + x;
                    if (i >= 0 && i < px.Length) px[i] = c;
                }
        }
        // The soft shadow first, one pixel down and right.
        for (int y = 0; y < ah; y++)
            for (int x = 0; x < aw; x++)
                if (Art[y][x] != '.') Put(x + 1, y + 1, new Color(0, 0, 0, 90));
        for (int y = 0; y < ah; y++)
            for (int x = 0; x < aw; x++)
            {
                var c = Art[y][x] switch
                {
                    'O' => new Color(34, 28, 40),
                    'W' => new Color(255, 255, 255),
                    'S' => new Color(196, 204, 220),
                    _ => Color.Transparent,
                };
                if (c.A > 0) Put(x, y, c);
            }
        using var tex = new Texture2D(gd, w, h);
        tex.SetData(px);
        try
        {
            var old = _cursor;
            _cursor = MouseCursor.FromTexture2D(tex, scale / 2, scale / 2);
            Mouse.SetCursor(_cursor);
            old?.Dispose();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            // Some systems won't take a custom cursor: keep the usual one.
        }
    }

    static Sprite? _mitten;

    /// <summary>The pointer a controller moves: the same mitten, drawn by the game, its tip at this spot of the window.</summary>
    public static void DrawAt(SpriteBatch sb, Vector2 tip, int scale)
    {
        if (_mitten == null)
        {
            var c = new Canvas(Art[0].Length + 1, Art.Length + 1);
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < Art.Length; y++)
                    for (int x = 0; x < Art[0].Length; x++)
                        if (Art[y][x] != '.')
                            c.Set(x + 1 - pass, y + 1 - pass, pass == 0 ? new Color(0, 0, 0, 90) : Art[y][x] switch { 'O' => new Color(34, 28, 40), 'W' => Color.White, _ => new Color(196, 204, 220) });
            _mitten = c.ToTexture(sb.GraphicsDevice);
        }
        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(_mitten, tip, null, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
        sb.End();
    }

    struct Spark { public Vector2 Pos, Vel; public float Life, Max; public Color Col; public int Size; }
    static readonly List<Spark> Sparks = new();
    static readonly List<(Vector2 At, float T)> Stars = new();
    static readonly Random Rng = new();

    /// <summary>A click at this point (in window pixels): sparks fly out and a little star flashes.</summary>
    public static void Click(Vector2 at, int scale, bool right)
    {
        Stars.Add((at, 0));
        int n = 10;
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * MathF.Tau + Rng.NextSingle() * 0.5f;
            float sp = (60 + Rng.NextSingle() * 70) * scale;
            var col = Rng.Next(3) switch { 0 => new Color(255, 255, 255), 1 => right ? new Color(150, 220, 255) : new Color(255, 230, 140), _ => right ? new Color(120, 170, 255) : new Color(255, 190, 90) };
            float life = 0.25f + Rng.NextSingle() * 0.2f;
            Sparks.Add(new Spark { Pos = at, Vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * sp, Life = life, Max = life, Col = col, Size = Rng.Next(2) + 1 });
        }
    }

    public static void Update(float dt)
    {
        for (int i = Sparks.Count - 1; i >= 0; i--)
        {
            var s = Sparks[i];
            s.Life -= dt;
            if (s.Life <= 0) { Sparks.RemoveAt(i); continue; }
            s.Pos += s.Vel * dt;
            s.Vel *= MathF.Pow(0.02f, dt);
            s.Vel.Y += 120 * dt;
            Sparks[i] = s;
        }
        for (int i = Stars.Count - 1; i >= 0; i--)
        {
            var st = Stars[i];
            st.T += dt;
            if (st.T > 0.3f) Stars.RemoveAt(i);
            else Stars[i] = st;
        }
    }

    /// <summary>Draws the sparks over everything, in window pixels.</summary>
    public static void Draw(SpriteBatch sb, int scale)
    {
        if (Sparks.Count == 0 && Stars.Count == 0) return;
        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var s in Sparks)
        {
            float a = s.Life / s.Max;
            int sz = s.Size * scale;
            sb.Draw(Gfx.Pixel, new Rectangle((int)s.Pos.X - sz / 2, (int)s.Pos.Y - sz / 2, sz, sz), s.Col * a);
        }
        foreach (var (at, t) in Stars)
        {
            // A four-pointed twinkle that grows and fades.
            float k = t / 0.3f, a = 1 - k;
            int arm = (int)((2 + k * 5) * scale), thick = scale;
            var c = Color.White * a;
            sb.Draw(Gfx.Pixel, new Rectangle((int)at.X - arm, (int)at.Y - thick / 2, arm * 2, thick), c);
            sb.Draw(Gfx.Pixel, new Rectangle((int)at.X - thick / 2, (int)at.Y - arm, thick, arm * 2), c);
            int r = (int)(k * 6 * scale);
            sb.Draw(Gfx.Glow, new Rectangle((int)at.X - r - 4 * scale, (int)at.Y - r - 4 * scale, (r + 4 * scale) * 2, (r + 4 * scale) * 2), new Color(255, 240, 200) * (0.5f * a));
        }
        sb.End();
    }
}
