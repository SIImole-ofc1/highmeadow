using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// Hot-air balloons for the background, in three sizes, as they are nearer or farther off. Every one comes twice: as it
/// looks, and as it shines when the burner lights it up from inside.
/// </summary>
public static partial class Sprites
{
    /// <summary>The kinds: striped, with a zigzag, a rainbow, one with a sunflower, a piece of the night sky, and a strawberry.</summary>
    public const int BalloonKinds = 6;
    /// <summary>How big their round part is: half its width, the nearest first.</summary>
    static readonly int[] BalloonR = { 20, 12, 6 };
    /// <summary>[size][kind]</summary>
    public static readonly Sprite[][] Balloons = new Sprite[3][], BalloonsLit = new Sprite[3][];

    /// <summary>[size][column]: from which row of the picture to which there's balloon (every kind has the same shape).</summary>
    public static readonly (int From, int To)[][] BalloonRows = new (int, int)[3][];

    /// <summary>In the picture of one of this size: where its flame is.</summary>
    public static Vector2 BalloonFlame(int size) => new(BalloonR[size] + 2, BalloonR[size] * 2.58f + 1);

    static void BuildBalloons()
    {
        for (int size = 0; size < 3; size++)
        {
            Balloons[size] = new Sprite[BalloonKinds];
            BalloonsLit[size] = new Sprite[BalloonKinds];
            for (int kind = 0; kind < BalloonKinds; kind++)
            {
                var (day, lit) = MakeBalloon(kind, BalloonR[size], size);
                if (kind == 0)
                    BalloonRows[size] = Enumerable.Range(0, day.W).Select(x =>
                    {
                        var rows = Enumerable.Range(0, day.H).Where(y => day.Px[y * day.W + x].A != 0).ToArray();
                        return rows.Length == 0 ? (0, 0) : (rows[0], rows[^1] + 1);
                    }).ToArray();
                Balloons[size][kind] = Bake(day, $"balloon{size}_{kind}");
                BalloonsLit[size][kind] = Bake(lit, $"balloonlit{size}_{kind}");
            }
        }
    }

    static (Canvas Day, Canvas Lit) MakeBalloon(int kind, int r, int size)
    {
        float mouth = r * 2.42f, cx = r + 2, rim = mouth + r * 0.46f, bw = MathF.Max(2, r * 0.25f), bh = MathF.Max(2, r * 0.32f);
        int w = 2 * r + 5, h = (int)(rim + bh) + 4;
        Canvas day = new(w, h), lit = new(w, h);
        static Color[] Cloth(params uint[] c) => Rucksack.Steps(c);
        Color[] red = Cloth(0x5C1424, 0xA82C34, 0xDC5044, 0xF88C64, 0xFFD0A0), cream = Cloth(0x8C7468, 0xD0B898, 0xF4E4C4, 0xFFF8E4, 0xFFFFF8),
            blue = Cloth(0x183064, 0x2C5CA4, 0x4C90D4, 0x8CC8F0, 0xD8F4FF), gold = Cloth(0x8C5414, 0xD08C24, 0xF8C044, 0xFFE088, 0xFFF8D0),
            green = Cloth(0x14443C, 0x2C7C50, 0x58B064, 0xA0DC84, 0xE4F8BC), violet = Cloth(0x1C1444, 0x34287C, 0x5448AC, 0x8878D8, 0xC8BCF8),
            orange = Cloth(0x7C3010, 0xD0601C, 0xF89038, 0xFFC068, 0xFFE8B0), leaf = Cloth(0x1C4420, 0x3C7C2C, 0x6CB040, 0xB4DC68, 0xE8F8B0), brown = Cloth(0x34180C, 0x64341C, 0x94582C, 0xC88848, 0xF0C080);
        float Half(float y) => y < r ? MathF.Sqrt(MathF.Max(0, r * r - (r - y) * (r - y))) : r * (1 - 0.80f * MathF.Pow((y - r) / (mouth - r), 1.75f));
        for (int y = 0; y < mouth; y++)
        {
            float half = Half(y + 0.5f);
            for (int x = (int)MathF.Ceiling(cx - half); x <= cx + half; x++)
            {
                float u = (x - cx) / (half + 0.01f), v = (y - r) / (float)r, turn = MathF.Asin(Math.Clamp(u, -1, 1)) / MathF.PI + 0.5f;
                float gore = turn * 6, seam = gore - MathF.Floor(gore);
                // (Curved: a ring round it hangs lower in the middle than at its sides.)
                float ring = y + r * 0.20f * MathF.Sqrt(MathF.Max(0, 1 - u * u)) * (y < r ? 1 : MathF.Max(0.2f, 1 - (y - r) / (mouth - r)));
                Color[] c;
                switch (kind)
                {
                    case 0: c = (int)MathF.Floor(gore) % 2 == 0 ? red : cream; break;
                    case 1:
                        float zig = MathF.Abs(turn * 9 - MathF.Round(turn * 9)) * r * 0.42f;
                        float b = ring - r * 0.94f + zig;
                        c = b > 0 && b < r * 0.34f ? gold : b > r * 0.46f && b < r * 0.58f ? cream : blue;
                        break;
                    case 2: c = ((int)MathF.Max(0, (ring - r * 0.10f) / (r * 0.36f)) % 6) switch { 0 => red, 1 => orange, 2 => gold, 3 => green, 4 => blue, _ => violet }; break;
                    case 3:
                        // A sunflower on its side that's turned to us.
                        float fx = u * half / r, fy = (y - r * 0.98f) / r, fd = MathF.Sqrt(fx * fx + fy * fy), petal = 0.46f + 0.10f * MathF.Cos(MathF.Atan2(fy, fx) * 12);
                        c = fd < 0.20f ? brown : fd < petal ? gold : ring < r * 0.30f || ring > mouth * 0.90f ? cream : green;
                        break;
                    case 4:
                        float mx = u * half / r + 0.18f, my = (y - r * 0.80f) / r;
                        bool moon = mx * mx + my * my < 0.075f && (mx - 0.13f) * (mx - 0.13f) + (my + 0.05f) * (my + 0.05f) > 0.055f;
                        // (Small stars with four points, some of them only a dot.)
                        float high = r * 0.30f;
                        int gx = (int)MathF.Floor(turn * 9), gy = (int)MathF.Floor(y / high);
                        float big = Noise.Hash(gx, gy, 5), ox = MathF.Abs(MathF.Round((turn * 9 - gx - 0.3f - 0.4f * Noise.Hash(gx, gy, 6)) * r * 0.35f)), oy = MathF.Abs(MathF.Round(y - (gy + 0.3f + 0.4f * Noise.Hash(gx, gy, 8)) * high));
                        bool star = size > 0 ? Noise.Hash(x, y, 7) < 0.05f : big < 0.55f && ox + oy == 0 || big < 0.30f && ox + oy <= 1;
                        c = moon || star && y > r * 0.2f ? gold : ring > mouth * 0.88f ? gold : violet;
                        break;
                    default:
                        // A strawberry: seeds all over it, and green leaves on its top.
                        float lobe = r * (0.42f + 0.26f * MathF.Cos(turn * MathF.PI * 2 * 5));
                        int row = (int)MathF.Floor(ring / (r * 0.24f));
                        float sx = turn * 10 + (row % 2) * 0.5f, sy = ring / (r * 0.24f) - row;
                        c = ring < lobe ? leaf : size == 0 && MathF.Abs(sx - MathF.Floor(sx) - 0.5f) < 0.16f && MathF.Abs(sy - 0.5f) < 0.26f ? gold : red;
                        break;
                }
                float tone = 0.53f - u * 0.24f - Math.Clamp(v, -1, 1) * 0.22f - u * u * 0.12f - (size < 2 && seam < 0.09f && MathF.Abs(u) < 0.97f ? 0.09f : 0);
                // Light on its shoulder.
                tone += 0.22f * MathF.Exp(-((u + 0.42f) * (u + 0.42f) * 9 + (v + 0.42f) * (v + 0.42f) * 7));
                day.Set(x, y + 1, Rucksack.Of(c, tone + Rucksack.Dot(x, y) * 0.05f));
                float inner = (0.44f + 0.56f * MathF.Exp(-MathF.Pow((y - mouth * 0.82f) / (r * 1.15f), 2))) * (1 - 0.30f * u * u) * (seam < 0.09f && size < 2 ? 0.8f : 1);
                inner = MathF.Round(inner * 9 + Rucksack.Dot(x, y)) / 9;
                lit.Set(x, y + 1, new Color(inner, inner * 0.80f, inner * 0.52f, 1));
            }
        }
        Color rope = Hex(0x3A2A24), glow = new(0.8f, 0.6f, 0.36f, 1);
        void Dot(int x, int y, Color c, float shine = 1) { day.Set(x, y + 1, c); lit.Set(x, y + 1, new Color((int)(glow.R * shine), (int)(glow.G * shine), (int)(glow.B * shine), 255)); }
        for (float t = 0; t <= 1; t += 0.5f / r)
            foreach (int q in size == 2 ? new[] { 0 } : new[] { -1, 1 }) Dot((int)MathF.Round(cx + q * MathHelper.Lerp(r * 0.19f, bw * 0.92f, t)), (int)(mouth + (rim - mouth) * t), rope, 0.7f);
        if (size == 0)
        {
            // The skirt, the burner, and two people.
            for (int x = -4; x <= 4; x++) Dot((int)cx + x, (int)mouth, rope);
            for (int x = -1; x <= 1; x++) Dot((int)cx + x, (int)(mouth + r * 0.24f), Hex(0x8C9098));
            foreach (var (at, hair, shirt) in new[] { (-3, 0x8C3C24u, 0x4C78B8u), (2, 0xE8C060u, 0xB84858u) })
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 2; x++) Dot((int)cx + at + x, (int)rim - 4 + y, Hex(y == 0 ? hair : y == 1 ? 0xF0C09C : shirt));
        }
        for (int y = 0; y < bh; y++)
            for (int x = (int)-bw; x <= bw; x++)
            {
                float weave = ((x + (y / 2) % 2 * 2) & 3) < 2 ? 0.08f : -0.10f, t = y < MathF.Max(1, bh * 0.2f) ? 0.86f : 0.52f + weave - x / bw * 0.16f - y / bh * 0.12f;
                if (y >= bh - 1 && MathF.Abs(x) > bw - 1) continue;
                Dot((int)cx + x, (int)rim + y, Rucksack.Of(brown, t), y < 2 ? 1 : 0.6f);
            }
        if (size < 2)
        {
            // A line round all of it, a paler one the farther off it is.
            var ink = size == 0 ? Hex(0x382C40) : Hex(0x4A4458);
            var was = (Color[])day.Px.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (was[y * w + x].A != 0) continue;
                    if (x > 0 && was[y * w + x - 1].A != 0 || x < w - 1 && was[y * w + x + 1].A != 0 || y > 0 && was[(y - 1) * w + x].A != 0 || y < h - 1 && was[(y + 1) * w + x].A != 0) day.Set(x, y, ink);
                }
        }
        return (day, lit);
    }
}
