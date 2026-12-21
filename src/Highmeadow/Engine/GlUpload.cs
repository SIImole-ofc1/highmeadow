using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// Puts pixels into a texture without stopping the game. MonoGame's Texture2D.SetData waits after
/// every upload until the graphics card has finished all the drawing it has been given (a glFinish),
/// so every new sprite, and the minimap each time it moves along, froze the game for as long as the
/// card took to draw the frame so far: often 5 to 20 ms. Here the same upload is made straight to
/// OpenGL, which keeps the order of things by itself. If anything about that isn't available, it
/// falls back to SetData.
/// </summary>
public static class GlUpload
{
    const int Texture2DTarget = 0x0DE1, TextureBinding2D = 0x8069, UnpackAlignment = 0x0CF5, Rgba = 0x1908, UnsignedByte = 0x1401;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void TexSubImage2DFn(int target, int level, int x, int y, int w, int h, int format, int type, IntPtr data);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void BindTextureFn(int target, int texture);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void GetIntegervFn(int pname, out int value);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void PixelStoreiFn(int pname, int value);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate int GetErrorFn();

    static TexSubImage2DFn? _sub;
    static BindTextureFn? _bind;
    static GetIntegervFn? _get;
    static PixelStoreiFn? _store;
    static GetErrorFn? _error;
    static FieldInfo? _name;
    static bool _tried;
    static int _checks = 3;

    /// <summary>Whether uploads go straight to OpenGL (false: through SetData).</summary>
    public static bool Direct { get; private set; }

    /// <summary>Turned off with --gl-setdata, to compare.</summary>
    public static bool Allowed = true;

    static void Init()
    {
        _tried = true;
        if (!Allowed) return;
        try
        {
            var asm = typeof(Texture2D).Assembly;
            _name = typeof(Texture).GetField("glTexture", BindingFlags.NonPublic | BindingFlags.Instance);
            var sdlGl = asm.GetType("Sdl+GL");
            if (_name == null || sdlGl?.GetField("GetProcAddress", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is not Delegate gpa) return;
            T? Load<T>(string fn) where T : Delegate =>
                gpa.DynamicInvoke(fn) is IntPtr p && p != IntPtr.Zero ? Marshal.GetDelegateForFunctionPointer<T>(p) : null;
            _sub = Load<TexSubImage2DFn>("glTexSubImage2D");
            _bind = Load<BindTextureFn>("glBindTexture");
            _get = Load<GetIntegervFn>("glGetIntegerv");
            _store = Load<PixelStoreiFn>("glPixelStorei");
            _error = Load<GetErrorFn>("glGetError");
            Direct = _sub != null && _bind != null && _get != null && _store != null && _error != null;
        }
        catch (Exception)
        {
            Direct = false;
        }
    }

    /// <summary>Uploads premultiplied pixels to the whole texture, or to one rectangle of it.</summary>
    public static void Set(Texture2D tex, Rectangle? rect, Color[] data)
    {
        if (!_tried) Init();
        var r = rect ?? new Rectangle(0, 0, tex.Width, tex.Height);
        if (!Direct || tex.Format != SurfaceFormat.Color || data.Length < r.Width * r.Height
            || _name!.GetValue(tex) is not int name || name <= 0)
        {
            if (rect is { } only) tex.SetData(0, only, data, 0, r.Width * r.Height);
            else tex.SetData(data);
            return;
        }

        if (_checks > 0) for (int i = 0; i < 8 && _error!() != 0; i++) { } // clear errors left from before, so the check below is ours
        _get!(TextureBinding2D, out int was);
        _bind!(Texture2DTarget, name);
        _store!(UnpackAlignment, 4);
        var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
        try { _sub!(Texture2DTarget, 0, r.X, r.Y, r.Width, r.Height, Rgba, UnsignedByte, pin.AddrOfPinnedObject()); }
        finally { pin.Free(); }
        _bind(Texture2DTarget, was);

        // The first few uploads are checked; if OpenGL refused, go back to SetData for good.
        if (_checks > 0)
        {
            _checks--;
            if (_error!() != 0)
            {
                Direct = false;
                if (rect is { } only) tex.SetData(0, only, data, 0, r.Width * r.Height);
                else tex.SetData(data);
            }
        }
    }
}
