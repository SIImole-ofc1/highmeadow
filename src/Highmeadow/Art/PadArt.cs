using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>A picture of the controller that's used, for the Controls page: its shape, its colours, and where each button sits on it.</summary>
public static class PadArt
{
    public const int W = 156, H = 112;
    static readonly Sprite?[] Made = new Sprite?[4];

    public static Sprite Get(GraphicsDevice gd, PadKind kind) => Made[(int)kind] ??= Paint(kind).ToTexture(gd);

    /// <summary>An Xbox or Switch controller has the left stick on top and the cross below; the others have both sticks below.</summary>
    static bool Stagger(PadKind k) => k is PadKind.Xbox or PadKind.Nintendo;

    static Vector2 Stick(PadKind k, bool right) => right ? new(96, 64) : Stagger(k) ? new(43, 42) : new(60, 64);
    static Vector2 Cross(PadKind k) => Stagger(k) ? new(61, 64) : new(41, 43);
    static readonly Vector2 Face = new(114, 43);

    /// <summary>The spot of a button (see <see cref="Pb"/>; from 16 on the sticks and the cross as a whole).</summary>
    public static Vector2 Spot(PadKind k, int sign) => sign switch
    {
        // On a Switch controller A and B, and X and Y, have changed places.
        (int)Pb.A => Face + (k == PadKind.Nintendo ? new Vector2(10, 0) : new Vector2(0, 10)),
        (int)Pb.B => Face + (k == PadKind.Nintendo ? new Vector2(0, 10) : new Vector2(10, 0)),
        (int)Pb.X => Face + (k == PadKind.Nintendo ? new Vector2(0, -10) : new Vector2(-10, 0)),
        (int)Pb.Y => Face + (k == PadKind.Nintendo ? new Vector2(-10, 0) : new Vector2(0, -10)),
        (int)Pb.LB => new(42, 18), (int)Pb.RB => new(114, 18), (int)Pb.LT => new(40, 7), (int)Pb.RT => new(116, 7),
        (int)Pb.Back => Stagger(k) ? new(68, 42) : new(56, 30),
        (int)Pb.Start => Stagger(k) ? new(88, 42) : new(100, 30),
        (int)Pb.LS or PadMap.LeftStick => Stick(k, false),
        (int)Pb.RS or PadMap.RightStick => Stick(k, true),
        _ => Cross(k),
    };

    static Canvas Paint(PadKind kind)
    {
        var (body, grip, plate) = kind switch
        {
            PadKind.Xbox => (Hex(0x4A4654), Hex(0x3A3644), Hex(0x2C2834)),
            PadKind.PlayStation => (Hex(0xEDE8E6), Hex(0xD8D0D2), Hex(0x3A3644)),
            PadKind.Nintendo => (Hex(0x55525E), Hex(0x403D49), Hex(0x2C2834)),
            // One nobody knows the make of: carved from a good piece of wood.
            _ => (Hex(0xB07A46), Hex(0x8E5C34), Hex(0x5C3A22)),
        };
        // The triggers and the shoulders look out from behind.
        var c = new Canvas(W, H);
        foreach (int side in new[] { -1, 1 })
        {
            float mx = W / 2f;
            for (int y = 2; y < 26; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - mx) * side;
                    bool trigger = y < 14 && dx > 26 + (14 - y) * 0.35f && dx < 51 - Math.Max(0, 6 - y) * 1.4f;
                    bool shoulder = y is >= 13 && dx > 20 && dx < 58 - Math.Max(0, 17 - y) * 2;
                    if (shoulder) c.Set(x, y, y <= 14 ? plate.Mix(Color.White, 0.3f) : plate.Mix(body, 0.25f));
                    else if (trigger) c.Set(x, y, y <= 3 ? plate.Mix(Color.White, 0.25f) : plate);
                }
        }
        c.Outline(Hex(0x17121C));

        // The body: a broad middle and two grips that lean outwards.
        bool In(float x, float y)
        {
            float dx = MathF.Abs(x - W / 2f);
            float top = 20 + dx * dx * 0.0022f, bottom = 79 - dx * dx * 0.0035f;
            if (dx < 62 && y >= top && y <= bottom) return true;
            // A grip: an ellipse turned a little, from the shoulder down.
            float gx = dx - 51, gy = y - 64, t = 0.30f;
            float rx = gx * MathF.Cos(t) - gy * MathF.Sin(t), ry = gx * MathF.Sin(t) + gy * MathF.Cos(t);
            return rx * rx / (20f * 20) + ry * ry / (44f * 44) <= 1 && y > 24;
        }
        var b = new Canvas(W, H);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!In(x + 0.5f, y + 0.5f)) continue;
                float dx = MathF.Abs(x - W / 2f);
                bool low = y > 66 + (56 - dx) * 0.5f && dx > 34;
                Color col = low ? grip : body;
                if (!In(x + 0.5f, y - 1.5f)) col = body.Mix(Color.White, kind == PadKind.PlayStation ? 0.8f : 0.32f);
                else if (!In(x + 0.5f, y + 3.5f)) col = col.Mul(0.72f);
                else if (!In(x + (x < W / 2 ? -2f : 3f), y + 0.5f)) col = col.Mul(0.86f);
                else if (y < 31 - dx * 0.05f && kind != PadKind.PlayStation) col = col.Mix(Color.White, 0.08f);
                if (kind == PadKind.Other && (y * 3 + (int)(MathF.Sin(x * 0.11f) * 5)) % 13 == 0) col = col.Mul(0.88f);
                b.Set(x, y, col);
            }
        b.Outline(Hex(0x17121C));
        c.Blit(b, 0, 0, false);

        var ink = Hex(0x17121C);
        void Disc(Vector2 at, float r, Color col)
        {
            c.Ellipse(at.X, at.Y, r + 1, r + 1, ink);
            c.Ellipse(at.X, at.Y, r, r, col);
        }
        // The middle: a maker's light, a touchpad, a lantern of the meadow's own.
        if (kind == PadKind.PlayStation)
        {
            for (int y = 24; y < 47; y++)
                for (int x = 62; x < 94; x++)
                {
                    int side = Math.Min(x - 62, 93 - x), end = Math.Min(y - 24, 46 - y);
                    if (side + end < 2) continue;
                    c.Set(x, y, side == 0 || end == 0 ? Hex(0x9C94A0) : y < 27 ? Color.White : Hex(0xF6F2F0));
                }
            c.HLine(63, 92, 48, Hex(0x5CB8FF));
        }
        else if (Stagger(kind))
        {
            var eye = new Vector2(78, 30);
            Disc(eye, 5, kind == PadKind.Xbox ? Hex(0xE8E4EC) : Hex(0x8A8694));
            if (kind == PadKind.Xbox) { c.Line(75, 27, 81, 33, Hex(0x58B03C)); c.Line(81, 27, 75, 33, Hex(0x58B03C)); }
            else { c.Rect(76, 28, 5, 1, Hex(0xF4F0F4)); c.Rect(75, 29, 7, 3, Hex(0xF4F0F4)); c.Rect(76, 32, 5, 1, Hex(0xF4F0F4)); }
        }
        else
        {
            // A little flower, burnt into the wood.
            foreach (var (x, y) in new[] { (78, 34), (74, 38), (82, 38), (78, 42) }) c.Ellipse(x + 0.5f, y + 0.5f, 2.6f, 2.6f, Hex(0xF4D8A8));
            c.Ellipse(78.5f, 38.5f, 2, 2, Hex(0xE8A83C));
        }
        // Back and start.
        foreach (var pb in new[] { Pb.Back, Pb.Start })
        {
            var at = Spot(kind, (int)pb);
            c.Rect((int)at.X - 3, (int)at.Y - 2, 7, 5, ink);
            c.Rect((int)at.X - 2, (int)at.Y - 1, 5, 3, kind == PadKind.PlayStation ? Hex(0xB8B0B8) : Hex(0xC8C2CE));
        }
        // The sticks, each in its well.
        foreach (bool right in new[] { false, true })
        {
            var at = Stick(kind, right);
            Disc(at, 12, plate.Mul(0.8f));
            Disc(at, 8.5f, Hex(0x3A3644));
            c.Ellipse(at.X, at.Y - 1.5f, 6.5f, 5.5f, Hex(0x5C586A));
            c.Ellipse(at.X, at.Y - 0.5f, 5f, 4.2f, Hex(0x4A4656));
        }
        // The cross.
        var cr = Cross(kind);
        Disc(cr, 12, plate.Mul(kind == PadKind.PlayStation ? 2.6f : 0.9f));
        int cx = (int)cr.X, cy = (int)cr.Y;
        c.Rect(cx - 9, cy - 4, 19, 9, ink); c.Rect(cx - 4, cy - 9, 9, 19, ink);
        c.Rect(cx - 8, cy - 3, 17, 7, Hex(0x5C586A)); c.Rect(cx - 3, cy - 8, 7, 17, Hex(0x5C586A));
        c.Rect(cx - 8, cy - 3, 17, 1, Hex(0x8A8698)); c.Rect(cx - 3, cy - 8, 7, 1, Hex(0x8A8698));
        c.Rect(cx - 1, cy - 1, 3, 3, Hex(0x3A3644));
        // The four round ones.
        uint[] faces = kind switch
        {
            PadKind.Xbox => new[] { 0x58B03Cu, 0xD83C34u, 0x3478D8u, 0xE0A818u },
            PadKind.PlayStation => new[] { 0x8CC0FFu, 0xFF8080u, 0xF4A0DCu, 0x7CE0B4u },
            PadKind.Nintendo => new[] { 0xE4E0E8u, 0xE4E0E8u, 0xE4E0E8u, 0xE4E0E8u },
            _ => new[] { 0xF4D8A8u, 0xF4D8A8u, 0xF4D8A8u, 0xF4D8A8u },
        };
        for (int i = 0; i < 4; i++)
        {
            var at = Spot(kind, i);
            Disc(at, 5, Hex(faces[i]));
            c.Ellipse(at.X, at.Y - 1.5f, 3.5f, 2.2f, Hex(faces[i]).Mix(Color.White, 0.4f));
        }
        return c;
    }
}
