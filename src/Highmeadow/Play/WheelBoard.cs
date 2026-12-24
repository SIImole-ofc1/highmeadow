using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// What the action wheel is made of: a round board with a dished place for every button and a compass let into the middle,
/// whose needle turns to what's chosen, and a wider ring round it for the second row of buttons.
/// </summary>
static class WheelBoard
{
    /// <summary>How far the two reach from the middle.</summary>
    public const int InnerR = 60, OuterR = 94;
    const int Hub = 24;

    static readonly Print Inner = new(PaintInner, ahead: true), Outer = new(PaintOuter, ahead: true);

    /// <summary>Has the boards painted before the wheel is opened for the first time.</summary>
    public static void Warm() => _ = Inner.Done;

    /// <param name="open">How far the wheel has opened, a little over 1 as it springs.</param>
    public static void Draw(SpriteBatch sb, Vector2 center, float open, float alpha, bool outer)
    {
        var c = new Vector2(MathF.Round(center.X), MathF.Round(center.Y));
        void Board(Texture2D? tex)
        {
            if (tex == null || open <= 0.02f) return;
            int size = (int)MathF.Round(tex.Width * open) | 1, half = size / 2;
            sb.Draw(tex, new Rectangle((int)c.X - half + 2, (int)c.Y - half + 4, size, size), Color.Black * (0.35f * alpha));
            sb.Draw(tex, new Rectangle((int)c.X - half, (int)c.Y - half, size, size), Color.White * alpha);
        }
        if (outer) Board(Outer.Tex);
        Board(Inner.Tex);
    }

    /// <summary>The compass needle, at this many degrees clockwise from straight up.</summary>
    public static void Needle(SpriteBatch sb, Vector2 center, float degrees, float alpha)
    {
        int cx = (int)MathF.Round(center.X), cy = (int)MathF.Round(center.Y);
        float a = MathHelper.ToRadians(degrees);
        var to = new Vector2(MathF.Sin(a), -MathF.Cos(a));
        for (int pass = 0; pass < 2; pass++)
            for (int y = -17; y <= 17; y++)
                for (int x = -17; x <= 17; x++)
                {
                    float t = x * to.X + y * to.Y, s = x * -to.Y + y * to.X;
                    if (t is > 17 or < -12 || MathF.Abs(s) > 0.45f + 2.4f * (1 - MathF.Abs(t) / (t > 0 ? 17 : 12))) continue;
                    if (pass == 0) sb.Fill(new Rectangle(cx + x + 1, cy + y + 2, 1, 1), Color.Black * (0.3f * alpha));
                    else sb.Fill(new Rectangle(cx + x, cy + y, 1, 1), (t > 0 ? s < 0 ? Hex(0xF0644A) : Hex(0xB2302A) : s < 0 ? Hex(0xFFFFFF) : Hex(0xB8BCC8)) * alpha);
                }
        sb.Fill(new Rectangle(cx - 2, cy - 1, 5, 3), Hex(0x6E4A1C) * alpha);
        sb.Fill(new Rectangle(cx - 1, cy - 2, 3, 5), Hex(0x6E4A1C) * alpha);
        sb.Fill(new Rectangle(cx - 1, cy - 1, 3, 3), Hex(0xE8BA54) * alpha);
        sb.Fill(new Rectangle(cx - 1, cy - 1, 1, 1), Hex(0xFFF0B8) * alpha);
    }

    /// <summary>How much something raised is in the light at this side of a circle: 1 up on the left, 0 down on the right.</summary>
    static float Lit(float dx, float dy, float r) => r < 0.01f ? 0.5f : Math.Clamp(0.5f - (dx * 0.6f + dy * 0.8f) / r * 0.5f, 0, 1);

    static Color Step(float lit, Color dark, Color mid, Color light) => lit < 0.3f ? dark : lit < 0.72f ? mid : light;

    /// <summary>The angle, clockwise from straight up, in degrees.</summary>
    static float Way(float dx, float dy) => (MathHelper.ToDegrees(MathF.Atan2(dx, -dy)) + 360) % 360;

    static Vector2 Spot(float degrees, float r) => new Vector2(MathF.Sin(MathHelper.ToRadians(degrees)), -MathF.Cos(MathHelper.ToRadians(degrees))) * r;

    /// <summary>Wood in wedges like a cartwheel's, with the grain running round it.</summary>
    static Color Wood(float dx, float dy, float r, float way, Color a, Color b, int seed)
    {
        int wedge = (int)(way / 45 + 0.5f) % 8;
        var c = wedge % 2 == 0 ? a : b;
        float grain = Noise.Smooth(r * 0.75f, way * 0.045f + wedge * 7, seed);
        if (grain > 0.72f) c = c.Mul(0.86f);
        else if (grain < 0.24f) c = c.Mul(1.1f);
        // The seam between two wedges, with light catching its edge.
        float off = (way / 45 + 0.5f) % 1 * 45;
        float px = MathF.Min(off, 45 - off) * MathF.PI / 180 * r;
        if (px < 0.6f) c = c.Mul(0.55f);
        else if (px < 1.5f && off < 22) c = c.Mul(1.16f);
        return c;
    }

    /// <summary>A round dish cut in the wood for a button: its far wall lit, its near one dark.</summary>
    static bool Dish(ref Color c, float dx, float dy, Vector2 at)
    {
        float x = dx - at.X, y = dy - at.Y, d = MathF.Sqrt(x * x + y * y);
        if (d > 14.6f) return false;
        c = d > 13.4f ? Step(1 - Lit(x, y, d), Hex(0x26140B), Hex(0x3A2213), Hex(0xB07A48)) : d > 11 && y < 0 ? Hex(0x1C0F08) : Hex(0x2C190E);
        return true;
    }

    static Canvas PaintInner()
    {
        const int size = InnerR * 2 + 1;
        var c = new Canvas(size, size);
        for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float dx = px - InnerR, dy = py - InnerR, r = MathF.Sqrt(dx * dx + dy * dy), way = Way(dx, dy);
                if (r > InnerR + 0.3f) continue;
                Color col;
                if (r > InnerR - 0.9f) col = Hex(0x170C08);
                else if (r > InnerR - 4.6f) col = Step(Lit(dx, dy, r), Hex(0x6E4224), Hex(0x96602F), Hex(0xC68A4C)) is var rim && r > InnerR - 1.9f ? rim.Mul(0.8f) : rim;
                else if (r > InnerR - 5.6f) col = Hex(0x2A170D);
                else
                {
                    col = Wood(dx, dy, r, way, Hex(0x7C4C2A), Hex(0x6C4024), 631);
                    if (r > InnerR - 7) col = col.Mul(0.82f);
                    for (int i = 0; i < 8 && !Dish(ref col, dx, dy, Spot(i * 45, 40)); i++) { }
                }
                if (r < Hub + 1.2f) col = Hex(0x170C08);
                if (r < Hub) col = Step(Lit(dx, dy, r), Hex(0x8A5C24), Hex(0xC48E38), Hex(0xF8D67E));
                if (r < Hub - 2.2f) col = Hex(0x4A3014);
                if (r < Hub - 3) col = Compass(dx, dy, r, way);
                c.Set(px, py, col);
            }
        // Brass nails in the rim, at every seam.
        for (int i = 0; i < 8; i++) Nail(c, InnerR, Spot(i * 45 + 22.5f, InnerR - 9));
        return c;
    }

    static void Nail(Canvas c, int mid, Vector2 at)
    {
        int x = mid + (int)MathF.Round(at.X), y = mid + (int)MathF.Round(at.Y);
        c.Rect(x - 1, y - 1, 3, 3, Hex(0x2A170D));
        c.Rect(x - 1, y - 1, 2, 2, Hex(0xC48E38));
        c.Set(x - 1, y - 1, Hex(0xFFE9A8));
    }

    /// <summary>The face of the compass: old paper with a star of eight points on it and a tick for every way there is.</summary>
    static Color Compass(float dx, float dy, float r, float way)
    {
        var paper = r > Hub - 4.4f && dy < 0 ? Hex(0xC4AA74) : r > Hub - 5 ? Hex(0xE2CC98) : Hex(0xF4E6C2);
        float tick = MathF.Abs((way + 11.25f) % 22.5f - 11.25f) * MathF.PI / 180 * r;
        if (r > Hub - 6 && r < Hub - 3.4f && tick < 0.6f) return Hex(0x8A6840);
        foreach (var (turn, length, width, light, dark) in new[] { (0f, 16.5f, 3.6f, Hex(0xB98A52), Hex(0x6E4828)), (45f, 11f, 3.4f, Hex(0xD8B884), Hex(0xA8835A)) })
            for (int i = 0; i < 4; i++)
            {
                var u = Spot(turn + i * 90, 1);
                float t = dx * u.X + dy * u.Y, s = dx * -u.Y + dy * u.X;
                if (t > 0 && t < length && MathF.Abs(s) <= width * (1 - t / length)) return s < 0 ? light : dark;
            }
        return paper;
    }

    static Canvas PaintOuter()
    {
        const int size = OuterR * 2 + 1;
        var c = new Canvas(size, size);
        for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float dx = px - OuterR, dy = py - OuterR, r = MathF.Sqrt(dx * dx + dy * dy), way = Way(dx, dy);
                if (r > OuterR + 0.3f || r < InnerR - 3) continue;
                Color col;
                if (r > OuterR - 0.9f) col = Hex(0x170C08);
                else if (r > OuterR - 3.8f) col = Step(Lit(dx, dy, r), Hex(0x5C361C), Hex(0x7E4E28), Hex(0xA8713C));
                else if (r > OuterR - 4.7f) col = Hex(0x22120A);
                else
                {
                    // (Its wedges sit between those of the board inside it.)
                    col = Wood(dx, dy, r, (way + 22.5f) % 360, Hex(0x5A3720), Hex(0x50301B), 632);
                    if (r < InnerR + 2.4f) col = col.Mul(0.6f);
                    bool dish = false;
                    for (int i = 0; i < 8 && !dish; i++) dish = Dish(ref col, dx, dy, Spot(i * 45 + 22.5f, 76));
                    if (!dish) Leaves(ref col, dx, dy);
                }
                c.Set(px, py, col);
            }
        for (int i = 0; i < 8; i++) Nail(c, OuterR, Spot(i * 45, 76));
        return c;
    }

    /// <summary>Two leaves carved on either side of a nail, between one dish and the next.</summary>
    static void Leaves(ref Color col, float dx, float dy)
    {
        for (int i = 0; i < 8; i++)
        {
            var u = Spot(i * 45, 1);
            float out_ = dx * u.X + dy * u.Y - 76, along = dx * -u.Y + dy * u.X;
            if (MathF.Abs(out_) > 12 || MathF.Abs(along) > 9) continue;
            // (Up and down the ring, where there's the most room.)
            float t = MathF.Abs(out_) - 6.4f, w = 3.1f * (1 - t * t / 20);
            if (MathF.Abs(t) > 4.4f || MathF.Abs(along) > w) continue;
            col = MathF.Abs(along) < 0.5f ? Hex(0x3A2213) : along * (out_ > 0 ? 1 : -1) < 0 ? Hex(0xA06C3C) : Hex(0x7C5230);
            return;
        }
    }
}
