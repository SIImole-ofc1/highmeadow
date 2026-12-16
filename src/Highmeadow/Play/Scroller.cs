using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Smooth scrolling for a list of rows. <see cref="First"/> is the first whole row in view (where the list
/// is going); <see cref="Pos"/> eases after it, so rows glide instead of jumping, and rows half out of the
/// list fade at its edges. A bar down the side shows where you are: drag its handle, or click the track.
/// </summary>
public sealed class Scroller
{
    public int First;
    public float Pos;
    bool _drag;
    float _grab;

    public void Reset() { First = 0; Pos = 0; _drag = false; }

    public void Clamp(int visible, int count) => First = Math.Clamp(First, 0, Math.Max(0, count - visible));

    /// <summary>Scrolls just enough to show row sel.</summary>
    public void Show(int sel, int visible, int count)
    {
        if (sel < First) First = sel;
        if (sel >= First + visible) First = sel - visible + 1;
        Clamp(visible, count);
    }

    /// <summary>Eases toward First, and lets the mouse drag the bar (the track is where the bar is drawn).</summary>
    public void Update(float dt, Input input, Rectangle track, int visible, int count)
    {
        Clamp(visible, count);
        if (count > visible)
        {
            var thumb = Thumb(track, visible, count);
            var grabArea = new Rectangle(track.X - 3, track.Y, track.Width + 6, track.Height);
            if (input.LeftPressed && input.MouseInView && grabArea.Contains(input.Mouse))
            {
                _drag = true;
                _grab = thumb.Contains(new Point(thumb.X, input.Mouse.Y)) ? input.Mouse.Y - thumb.Y : thumb.Height / 2f;
            }
            if (_drag)
            {
                if (!input.LeftDown) _drag = false;
                else
                {
                    float span = Math.Max(1, track.Height - thumb.Height);
                    float k = Math.Clamp((input.Mouse.Y - _grab - track.Y) / span, 0, 1);
                    First = (int)MathF.Round(k * (count - visible));
                }
            }
        }
        else _drag = false;
        Pos += (First - Pos) * (1 - MathF.Exp(-dt * 16));
        if (MathF.Abs(First - Pos) < 0.003f) Pos = First;
    }

    /// <summary>Whether a drag on the bar is going on (so a click there isn't also a click on a row).</summary>
    public bool Dragging => _drag;

    /// <summary>The row's slot from the top of the list (fractional while gliding).</summary>
    public float Slot(int i) => i - Pos;

    /// <summary>How much of row i shows: 1 inside the list, fading out as it slides past either edge.</summary>
    public float Fade(int i, int visible)
    {
        float s = i - Pos;
        if (s <= -1 || s >= visible) return 0;
        if (s < 0) return 1 + s;
        if (s > visible - 1) return visible - s;
        return 1;
    }

    static Rectangle Thumb(Rectangle track, int visible, int count)
    {
        int h = Math.Max(10, track.Height * visible / Math.Max(1, count));
        return new Rectangle(track.X, track.Y, track.Width, h);
    }

    /// <summary>Eases a list's drawn scroll position toward where it's scrolled to.</summary>
    public static void Ease(ref float pos, int target, float dt)
    {
        pos += (target - pos) * (1 - MathF.Exp(-dt * 16));
        if (MathF.Abs(target - pos) < 0.003f) pos = target;
    }

    static readonly RasterizerState ClipState = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    /// <summary>
    /// From here until <see cref="EndClip"/>, only what falls inside r shows (rows gliding past the list's edges are cut off cleanly).
    /// A panel drawn moved (the backpack sliding up or down) passes its transform: the cut-off moves with it, and
    /// <paramref name="within"/> is a cut-off already in force (screen pixels) that this one stays inside.
    /// </summary>
    public static void BeginClip(SpriteBatch sb, Rectangle r, Matrix? transform = null, Rectangle? within = null)
    {
        sb.End();
        var gd = sb.GraphicsDevice;
        var m = transform ?? Matrix.Identity;
        r.Offset((int)MathF.Round(m.Translation.X), (int)MathF.Round(m.Translation.Y));
        var bound = within ?? new Rectangle(0, 0, HighmeadowGame.ViewW, HighmeadowGame.ViewH);
        gd.ScissorRectangle = Rectangle.Intersect(r, bound);
        sb.Begin(samplerState: SamplerState.PointClamp, rasterizerState: ClipState, transformMatrix: m);
    }

    /// <summary>Back to drawing as before <see cref="BeginClip"/>: with the same transform and outer cut-off, if any.</summary>
    public static void EndClip(SpriteBatch sb, Matrix? transform = null, Rectangle? within = null)
    {
        sb.End();
        if (within is { } w)
        {
            sb.GraphicsDevice.ScissorRectangle = w;
            sb.Begin(samplerState: SamplerState.PointClamp, rasterizerState: ClipState, transformMatrix: transform);
        }
        else sb.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
    }

    /// <summary>A scroll bar for a list scrolled to pos (in rows).</summary>
    public static void Bar(SpriteBatch sb, Rectangle track, float pos, int visible, int count, bool active = false, float alpha = 1)
    {
        if (count <= visible) return;
        sb.Fill(track, Hex(0x8A6A48) * (0.35f * alpha));
        var t = Thumb(track, visible, count);
        float k = pos / Math.Max(1, count - visible);
        t.Y = track.Y + (int)MathF.Round((track.Height - t.Height) * Math.Clamp(k, 0, 1));
        sb.Fill(t, (active ? Hex(0xE8B040) : Hex(0xC8903A)) * alpha);
        sb.Fill(new Rectangle(t.X, t.Y, 1, t.Height), Hex(0xF0D08A) * alpha);
        sb.Fill(new Rectangle(t.X, t.Bottom - 1, t.Width, 1), Hex(0x8A5A2A) * alpha);
    }

    /// <summary>The scroll bar: a groove and a handle sized to how much of the list shows.</summary>
    public void DrawBar(SpriteBatch sb, Rectangle track, int visible, int count, float alpha = 1)
    {
        Bar(sb, track, Pos, visible, count, _drag, alpha);
    }
}
