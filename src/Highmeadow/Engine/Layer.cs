using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Engine;

/// <summary>
/// A clear sheet as big as the view. What's drawn on it can be laid on the picture afterwards, moved or turned as a whole.
/// </summary>
public sealed class Layer : IDisposable
{
    RenderTarget2D? _sheet;

    /// <summary>What was drawn on it last.</summary>
    public Texture2D? Tex => _sheet;

    /// <summary>
    /// Draws something on it, in the middle of a picture (between its Begin and End): the picture goes on as it was.
    /// </summary>
    public Texture2D Paint(SpriteBatch sb, Action draw)
    {
        var gd = sb.GraphicsDevice;
        var picture = gd.GetRenderTargets();
        sb.End();
        if (_sheet == null || _sheet.Width != HighmeadowGame.ViewW || _sheet.Height != HighmeadowGame.ViewH)
        {
            _sheet?.Dispose();
            _sheet = new RenderTarget2D(gd, HighmeadowGame.ViewW, HighmeadowGame.ViewH, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        }
        gd.SetRenderTarget(_sheet);
        gd.Clear(Color.Transparent);
        sb.Begin(samplerState: SamplerState.PointClamp);
        draw();
        sb.End();
        if (picture.Length > 0) gd.SetRenderTargets(picture);
        else gd.SetRenderTarget(null);
        sb.Begin(samplerState: SamplerState.PointClamp);
        return _sheet;
    }

    public void Dispose() => _sheet?.Dispose();
}
