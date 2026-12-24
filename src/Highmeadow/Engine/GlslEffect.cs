using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// Builds a MonoGame <see cref="Effect"/> at run time from a GLSL pixel shader, with no effect
/// compiler. The effect is written in MonoGame's own binary effect format (MGFX version 11, the
/// OpenGL profile) and holds one pass with a pixel shader only, so SpriteBatch keeps its own
/// vertex shader and the pixel shader receives its colour and texture coordinate.
/// </summary>
/// <remarks>
/// The GLSL body sees: the sprite texture as <c>Texture</c>, each extra texture by its name, each
/// vec4 parameter by its name, and <c>vTexCoord0</c> and <c>vFrontColor</c> as varyings. It writes
/// <c>gl_FragColor</c>. Extra textures are bound to texture units 1, 2, ... in the order given;
/// their sampler states are the caller's to set on <see cref="GraphicsDevice.SamplerStates"/>.
/// </remarks>
public static class GlslEffect
{
    const int Signature = 0x5846474D; // "MGFX"
    const byte Version = 11, ProfileOpenGL = 0;
    const byte ClassVector = 1, ClassObject = 3, TypeSingle = 3, TypeTexture2D = 7;

    public static Effect Build(GraphicsDevice gd, string body, string[] vectors, string[] textures)
    {
        var bytes = Write(Source(body, vectors, textures), vectors, textures);
        var fx = new Effect(gd, bytes);
        WarmUp(gd, fx);
        return fx;
    }

    static SpriteBatch? _dab;
    static RenderTarget2D? _dish;

    /// <summary>
    /// A Mac only finishes a shader at its first draw, and that can take half a second: so each one draws a few pixels that
    /// nobody sees as soon as it's built, and not first in the middle of the game.
    /// </summary>
    static void WarmUp(GraphicsDevice gd, Effect fx)
    {
        var before = gd.GetRenderTargets();
        try
        {
            _dab ??= new SpriteBatch(gd);
            _dish ??= new RenderTarget2D(gd, 4, 4, false, SurfaceFormat.Color, DepthFormat.None);
            gd.SetRenderTarget(_dish);
            _dab.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, effect: fx);
            _dab.Draw(Gfx.Pixel, new Rectangle(0, 0, 4, 4), Color.White);
            _dab.End();
        }
        catch (Exception)
        {
            // (Then it's finished when it's first needed, as it used to be.)
        }
        finally
        {
            if (before.Length > 0) gd.SetRenderTargets(before);
            else gd.SetRenderTarget(null);
        }
    }

    /// <summary>The whole GLSL program: declarations, then names for the parameters, then the body.</summary>
    public static string Source(string body, string[] vectors, string[] textures)
    {
        var s = new StringBuilder();
        s.Append("#ifdef GL_ES\nprecision mediump float;\nprecision mediump int;\n#endif\n\n");
        if (vectors.Length > 0) s.Append($"uniform vec4 ps_uniforms_vec4[{vectors.Length}];\n");
        for (int i = 0; i <= textures.Length; i++) s.Append($"uniform sampler2D ps_s{i};\n");
        s.Append("varying vec4 vFrontColor;\nvarying vec4 vTexCoord0;\n");
        for (int i = 0; i < vectors.Length; i++) s.Append($"#define {vectors[i]} ps_uniforms_vec4[{i}]\n");
        s.Append("#define Texture ps_s0\n");
        for (int i = 0; i < textures.Length; i++) s.Append($"#define {textures[i]} ps_s{i + 1}\n");
        s.Append('\n').Append(body).Append('\n');
        return s.ToString();
    }

    /// <summary>
    /// The MGFX bytes. Parameters are numbered: the vec4s first, then "Texture" (the sprite's own,
    /// unit 0), then the extra textures.
    /// </summary>
    public static byte[] Write(string glsl, string[] vectors, string[] textures)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8);
        int nv = vectors.Length, spriteTex = nv;

        w.Write(Signature);
        w.Write(Version);
        w.Write(ProfileOpenGL);
        w.Write(Key(glsl));

        // Constant buffers: one array of vec4 uniforms, named as the GLSL declares it.
        if (nv > 0)
        {
            w.Write(1);
            w.Write("ps_uniforms_vec4");
            w.Write((short)(nv * 16));
            w.Write(nv);
            for (int i = 0; i < nv; i++)
            {
                w.Write(i);
                w.Write((ushort)(i * 16));
            }
        }
        else w.Write(0);

        // Shaders: one pixel shader.
        w.Write(1);
        w.Write(false); // pixel, not vertex
        w.Write("");     // source file
        w.Write("main"); // entry point
        var code = Encoding.ASCII.GetBytes(glsl);
        w.Write(code.Length);
        w.Write(code);
        w.Write((byte)(textures.Length + 1));
        for (int i = 0; i <= textures.Length; i++)
        {
            w.Write((byte)0);        // 2D
            w.Write((byte)i);        // texture unit
            w.Write((byte)i);        // sampler unit
            w.Write(false);          // no sampler state of its own
            w.Write($"ps_s{i}");
            w.Write((byte)(spriteTex + i)); // its parameter
        }
        if (nv > 0)
        {
            w.Write((byte)1);
            w.Write((byte)0);
        }
        else w.Write((byte)0);
        w.Write((byte)0); // no vertex attributes

        // Parameters.
        w.Write(nv + 1 + textures.Length);
        foreach (var name in vectors)
        {
            w.Write(ClassVector);
            w.Write(TypeSingle);
            w.Write(name);
            w.Write("");
            w.Write(0);       // annotations
            w.Write((byte)1); // rows
            w.Write((byte)4); // columns
            w.Write(0);       // elements
            w.Write(0);       // struct members
            for (int j = 0; j < 4; j++) w.Write(0f);
        }
        foreach (var name in textures.Prepend("Texture"))
        {
            w.Write(ClassObject);
            w.Write(TypeTexture2D);
            w.Write(name);
            w.Write("");
            w.Write(0);
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write(0);
            w.Write(0);
        }

        // Techniques: one, with one pass that sets only the pixel shader.
        w.Write(1);
        w.Write("Main");
        w.Write(0);
        w.Write(1);
        w.Write("P0");
        w.Write(0);
        w.Write(-1); // keep the vertex shader SpriteBatch set
        w.Write(0);
        w.Write(false); // blend state
        w.Write(false); // depth-stencil state
        w.Write(false); // rasterizer state

        w.Write(Signature);
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>
    /// The device caches effects by this key, so different programs need different keys and the
    /// same program the same key.
    /// </summary>
    static int Key(string glsl)
    {
        uint h = 2166136261;
        foreach (char c in glsl) h = (h ^ c) * 16777619;
        return (int)(h | 0x40000000);
    }

    public static void Set(this Effect fx, string name, Vector4 v) => fx.Parameters[name].SetValue(v);

    public static void Set(this Effect fx, string name, Texture2D t) => fx.Parameters[name].SetValue(t);
}
