using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// Things with a third dimension in the view: textured triangles in space (x to the right, y down, z towards us, in the
/// view's own pixels), drawn with perspective, the farthest first. What lies flat at z = 0 comes out pixel for pixel, so
/// that something painted can lift off the page, turn and bend, and lie down again as the picture it was.
/// Between SpriteBatch.End and Begin: put the triangles in, then Draw.
/// </summary>
public sealed class Solid : IDisposable
{
    struct Tri
    {
        public VertexPositionColorTexture A, B, C;
        public float Z;
    }

    Tri[] _tris = new Tri[1024];
    int[] _order = new int[1024];
    float[] _keys = new float[1024];
    VertexPositionColorTexture[] _out = new VertexPositionColorTexture[3072];
    int _n;
    BasicEffect? _fx;

    /// <summary>Where on the screen everything far away draws together, and how far our eye is from the screen.</summary>
    public Vector2 Middle;
    public float Eye = 900;

    /// <summary>Where a place in space is on the screen; its Z stays.</summary>
    public Vector3 See(Vector3 p)
    {
        float k = Eye / Math.Max(60, Eye - p.Z);
        return new Vector3(Middle.X + (p.X - Middle.X) * k, Middle.Y + (p.Y - Middle.Y) * k, p.Z);
    }

    static VertexPositionColorTexture At(Vector3 seen, Vector2 uv, Color c) => new(new Vector3(seen.X, seen.Y, 0), c, uv);

    /// <summary>
    /// A triangle of places already seen. Light: 1 is as painted; what's more than 1 is laid on once more on top.
    /// </summary>
    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, float la, float lb, float lc, float nearer = 0)
    {
        static Color Base(float l) { l = Math.Clamp(l, 0, 1); return new Color(l, l, l, 1f); }
        static Color More(float l) { l = Math.Clamp(l - 1, 0, 1); return new Color(l, l, l, 0f); }
        float z = (a.Z + b.Z + c.Z) / 3 + nearer;
        Put(new Tri { A = At(a, ua, Base(la)), B = At(b, ub, Base(lb)), C = At(c, uc, Base(lc)), Z = z });
        if (la > 1.004f || lb > 1.004f || lc > 1.004f) Put(new Tri { A = At(a, ua, More(la)), B = At(b, ub, More(lb)), C = At(c, uc, More(lc)), Z = z + 0.001f });
    }

    /// <summary>Shadow on the page: a piece with these corners (already seen), this dark at each of them.</summary>
    public void Shade(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float da, float db, float dc, float dd)
    {
        static VertexPositionColorTexture V(Vector2 p, float dark) => new(new Vector3(p, 0), new Color(0f, 0f, 0f, Math.Clamp(dark, 0, 1)), new Vector2(0.5f, 0.5f));
        Put(new Tri { A = V(a, da), B = V(b, db), C = V(c, dc) });
        Put(new Tri { A = V(a, da), B = V(c, dc), C = V(d, dd) });
    }

    void Put(Tri t)
    {
        if (_n == _tris.Length)
        {
            Array.Resize(ref _tris, _n * 2);
            Array.Resize(ref _order, _n * 2);
            Array.Resize(ref _keys, _n * 2);
        }
        _tris[_n++] = t;
    }

    /// <summary>
    /// A flat piece with these corners in space (top left, top right, bottom right, bottom left), showing the whole
    /// picture or a part of it, cut into cells so that the picture stays straight on it as it turns.
    /// </summary>
    public void Face(Vector3 tl, Vector3 tr, Vector3 br, Vector3 bl, float light = 1, int across = 6, int down = 6, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1)
    {
        Vector3 Spot(float u, float v) => See(Vector3.Lerp(Vector3.Lerp(tl, tr, u), Vector3.Lerp(bl, br, u), v));
        for (int j = 0; j < down; j++)
            for (int i = 0; i < across; i++)
            {
                float a = i / (float)across, b = (i + 1) / (float)across, c = j / (float)down, d = (j + 1) / (float)down;
                Vector3 p = Spot(a, c), q = Spot(b, c), r = Spot(b, d), s = Spot(a, d);
                Vector2 T(float u, float v) => new(MathHelper.Lerp(u0, u1, u), MathHelper.Lerp(v0, v1, v));
                Triangle(p, q, r, T(a, c), T(b, c), T(b, d), light, light, light);
                Triangle(p, r, s, T(a, c), T(b, d), T(a, d), light, light, light);
            }
    }

    /// <summary>Draws what's been put in, with this picture on it, and starts afresh.</summary>
    public void Draw(GraphicsDevice gd, Texture2D tex)
    {
        if (_n == 0) return;
        for (int i = 0; i < _n; i++) (_order[i], _keys[i]) = (i, _tris[i].Z);
        Array.Sort(_keys, _order, 0, _n);
        if (_out.Length < _n * 3) _out = new VertexPositionColorTexture[_n * 3 + 600];
        for (int i = 0; i < _n; i++)
        {
            ref var t = ref _tris[_order[i]];
            (_out[i * 3], _out[i * 3 + 1], _out[i * 3 + 2]) = (t.A, t.B, t.C);
        }
        _fx ??= new BasicEffect(gd) { TextureEnabled = true, VertexColorEnabled = true, LightingEnabled = false };
        var vp = gd.Viewport;
        _fx.Projection = Matrix.CreateOrthographicOffCenter(0, vp.Width, vp.Height, 0, 0, -1);
        _fx.Texture = tex;
        gd.BlendState = BlendState.AlphaBlend;
        gd.DepthStencilState = DepthStencilState.None;
        gd.RasterizerState = RasterizerState.CullNone;
        gd.SamplerStates[0] = SamplerState.PointClamp;
        foreach (var pass in _fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            gd.DrawUserPrimitives(PrimitiveType.TriangleList, _out, 0, _n);
        }
        _n = 0;
    }

    public void Dispose() => _fx?.Dispose();
}
