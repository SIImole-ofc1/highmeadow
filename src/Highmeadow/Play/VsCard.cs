using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The VS card when a boss wakes, worked out from the time alone, so it keeps no state of its own.
/// The two panels slam in from the sides, the farmer's blue and the boss's red, split by a burning
/// slash, with arrows racing along their edges toward the middle. Speed lines turn round each fighter
/// and sparks rise; flames lick along the bottom of the boss's side and lightning cracks over it.
/// The farmer dashes in trailing blue afterimages, skids to a stop in a puff of dust, swings their
/// sword up high (a gleam runs up the blade and flares at the tip) and stands ready, breathing, in a
/// blue aura. The boss leaps in from the right, lands with a crack in the ground and roars, rings of
/// sound rolling off it. VS drops in huge with a flash, a shockwave and sparks, and the names slide
/// in on ribbons. Then FIGHT!: the panels tear apart, top and bottom, and the letters slam down one
/// after another.
/// </summary>
public static class VsCard
{
    /// <summary>What the card shows of a boss: its sheet, frame size, walking frames, the roaring frame, its name.</summary>
    public readonly record struct BossLook(Sprite Sheet, int W, int H, int Walk, int WalkFrames, int Roar, string Title, string Epithet);

    /// <summary>The farmer's side: their sheet, their best sword (if any), their name and level.</summary>
    public readonly record struct FarmerLook(Sprite Sheet, Sprite? Sword, string Name, int Level);

    // Moments on the card, in seconds from its start.
    public const float RunIn = 0.05f, Arrive = 0.42f, SwordUp = 0.52f, Gleam = 0.8f;
    public const float BossIn = 0.12f, BossLand = 0.46f, Roar = 0.58f, VsLand = 0.66f, Names = 0.74f;
    /// <summary>How far apart the letters of FIGHT! land.</summary>
    public const float LetterGap = 0.055f;

    static readonly Color Blue = Hex(0x5A9BFF), Ice = Hex(0xCFE2FF), Red = Hex(0xFF3A28), Gold = Hex(0xFFD86A), Cream = Hex(0xFFF3D6);

    /// <param name="k">Seconds since the card came in.</param>
    /// <param name="fight">Seconds since FIGHT! (below 0 before it).</param>
    /// <param name="left">Seconds until it's all over.</param>
    /// <param name="t">The game's clock, for things that keep moving.</param>
    public static void Draw(SpriteBatch sb, int vw, int vh, float k, float fight, float left, float t, in FarmerLook you, in BossLook boss)
    {
        float cin = EaseOut(k / 0.28f);
        float tear = fight < 0 ? 0 : EaseIn(fight / 0.42f);
        float show = fight < 0 ? 1 : 1 - Math.Clamp(fight / 0.4f, 0, 1);
        int bandH = Math.Min(180, vh - 40), top = vh / 2 - bandH / 2;
        float slide = (1 - cin) * vw * 0.6f;
        float open = tear * (bandH / 2 + 40);
        var ground = top + bandH - 12;

        sb.Fill(new Rectangle(0, 0, vw, vh), Color.Black * (0.62f * cin * (1 - tear)));
        if (tear < 1)
        {
            Panels(sb, vw, top, bandH, k, t, slide, open);
            if (show > 0)
            {
                var youAt = new Vector2(vw / 4f + 6, ground);
                var bossAt = new Vector2(vw * 3 / 4f + 4, ground);
                SpeedLines(sb, vw, top, bandH, youAt - new Vector2(0, 56), t, true, show * cin);
                SpeedLines(sb, vw, top, bandH, bossAt - new Vector2(0, 60), t, false, show * cin);
                Lightning(sb, vw, top, bandH, t, show * cin);
                Sparks(sb, vw, top, bandH, t, show * cin);
                Flames(sb, vw, top + bandH + (int)open, t, show * cin);
                Farmer(sb, you, youAt - new Vector2(slide, 0), k, t, show * cin, bandH);
                Boss(sb, boss, bossAt + new Vector2(slide, 0), k, t, show * cin, bandH);
                Slash(sb, vw, top, bandH, k, t, open);
                Plates(sb, vw, top, bandH, k, you, boss, show);
                Versus(sb, vw, vh, k, t, show);
            }
            Edges(sb, vw, top, bandH, t, cin, open);
        }
        if (fight >= 0) Fight(sb, vw, vh, fight, left);
    }

    // ───────────────────────── The panels ─────────────────────────

    static int EdgeAt(int vw, int bandH, int y) => vw / 2 + (int)((bandH / 2 - y) * 0.35f);

    static void Panels(SpriteBatch sb, int vw, int top, int bandH, float k, float t, float slide, float open)
    {
        for (int y = 0; y < bandH; y += 2)
        {
            int edge = EdgeAt(vw, bandH, y);
            float mid = 1 - MathF.Abs(y - bandH / 2f) / (bandH / 2f);
            int sy = top + y + (int)(y < bandH / 2 ? -open : open);
            var blue = Color.Lerp(Hex(0x080C20), Hex(0x223A78), mid * mid);
            var red = Color.Lerp(Hex(0x1A0406), Hex(0x701420), mid * mid);
            // A slow shimmer through each side.
            float wave = 0.5f + 0.5f * MathF.Sin(y * 0.09f - t * 2.4f);
            blue = Color.Lerp(blue, Hex(0x2E52A0), 0.12f * wave * mid);
            red = Color.Lerp(red, Hex(0x9A2418), 0.14f * (1 - wave) * mid);
            sb.Fill(new Rectangle(-(int)slide, sy, edge, 2), blue);
            sb.Fill(new Rectangle(edge + (int)slide, sy, vw - edge, 2), red);
        }
    }

    /// <summary>The burning slash between the panels, growing out from the middle.</summary>
    static void Slash(SpriteBatch sb, int vw, int top, int bandH, float k, float t, float open)
    {
        float grow = EaseOut((k - 0.12f) / 0.32f);
        for (int y = 0; y < bandH; y += 2)
        {
            if (MathF.Abs(y - bandH / 2) > grow * bandH / 2) continue;
            int edge = EdgeAt(vw, bandH, y);
            int sy = top + y + (int)(y < bandH / 2 ? -open : open);
            float flick = 0.5f + 0.5f * MathF.Sin(y * 0.31f + t * 23f) * MathF.Sin(y * 0.13f - t * 11f);
            int w = 7 + (int)(flick * 6);
            sb.Fill(new Rectangle(edge - w / 2, sy, w, 2), Glow(new Color(255, 70, 30)) * 0.4f);
            sb.Fill(new Rectangle(edge - 2, sy, 5, 2), Hex(0xFF7A3A));
            sb.Fill(new Rectangle(edge - 1, sy, 2, 2), Hex(0xFFF0C0));
        }
    }

    /// <summary>Bright lines along the top and bottom of the band, with arrows racing in toward the middle.</summary>
    static void Edges(SpriteBatch sb, int vw, int top, int bandH, float t, float a, float open)
    {
        foreach (int y in new[] { top - 4 - (int)open, top + bandH + 1 + (int)open })
        {
            sb.Fill(new Rectangle(0, y, vw / 2, 3), Blue * (0.9f * a));
            sb.Fill(new Rectangle(vw / 2, y, vw - vw / 2, 3), Red * (0.9f * a));
            sb.Fill(new Rectangle(0, y + 1, vw, 1), Cream * (0.5f * a));
            float run = t * 60 % 18;
            for (float x = -18 + run; x < vw / 2 - 8; x += 18) Chevron(sb, (int)x, y - 2, 1, Ice * (0.8f * a));
            for (float x = vw + 18 - run; x > vw / 2 + 8; x -= 18) Chevron(sb, (int)x, y - 2, -1, Hex(0xFFC0A0) * (0.8f * a));
        }
    }

    static void Chevron(SpriteBatch sb, int x, int y, int dir, Color c)
    {
        for (int i = 0; i < 4; i++)
        {
            sb.Fill(new Rectangle(x + dir * i, y + i, 2, 1), c);
            sb.Fill(new Rectangle(x + dir * i, y + 6 - i, 2, 1), c);
        }
    }

    /// <summary>Lines turning slowly round a fighter, kept to their own side.</summary>
    static void SpeedLines(SpriteBatch sb, int vw, int top, int bandH, Vector2 at, float t, bool left, float a)
    {
        var col = left ? new Color(140, 190, 255) : new Color(255, 120, 90);
        for (int i = 0; i < 34; i++)
        {
            float ang = H(i, left ? 1 : 2) * MathF.Tau + t * (left ? 0.35f : -0.35f);
            float r0 = 46 + H(i, 3) * 24 + MathF.Sin(t * 5 + i) * 4;
            float len = 18 + H(i, 4) * 46;
            var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
            var p0 = at + dir * r0;
            var p1 = at + dir * (r0 + len);
            if (!Inside(vw, top, bandH, p0, left) || !Inside(vw, top, bandH, p1, left)) continue;
            Line(sb, p0, p1, col * (a * (0.12f + 0.2f * H(i, 5))), 1);
        }
    }

    static bool Inside(int vw, int top, int bandH, Vector2 p, bool left)
    {
        int y = (int)p.Y - top;
        if (y < 2 || y > bandH - 2) return false;
        int edge = EdgeAt(vw, bandH, y);
        return left ? p.X < edge - 6 && p.X > 0 : p.X > edge + 6 && p.X < vw;
    }

    /// <summary>Blue sparks rising on the farmer's side, embers on the boss's.</summary>
    static void Sparks(SpriteBatch sb, int vw, int top, int bandH, float t, float a)
    {
        for (int i = 0; i < 70; i++)
        {
            bool left = i < 30;
            float p = Frac(t * (left ? 0.3f : 0.45f) * (0.6f + H(i, 6)) + H(i, 7));
            float x = (left ? vw * 0.02f : vw * 0.52f) + H(i, 8) * vw * 0.46f + MathF.Sin(t * 2 + i) * 5;
            float y = top + bandH - p * bandH;
            if (!Inside(vw, top, bandH, new Vector2(x, y), left)) continue;
            float fade = MathF.Sin(p * MathF.PI);
            var c = left ? Color.Lerp(Ice, Blue, H(i, 9)) : Color.Lerp(Gold, Red, H(i, 9));
            int s = H(i, 10) > 0.7f ? 2 : 1;
            sb.Fill(new Rectangle((int)x, (int)y, s, s), Glow(c) * (a * fade));
        }
    }

    /// <summary>Flames licking along the bottom of the boss's side.</summary>
    static void Flames(SpriteBatch sb, int vw, int bottom, float t, float a)
    {
        for (int x = vw / 2 - 30; x < vw; x += 2)
        {
            float h = 6 + 16 * (0.5f + 0.5f * MathF.Sin(x * 0.13f + t * 7)) * (0.6f + 0.4f * MathF.Sin(x * 0.047f - t * 3.1f));
            int hi = (int)h;
            sb.Fill(new Rectangle(x, bottom - hi, 2, hi), Hex(0x8A1A10) * (0.85f * a));
            sb.Fill(new Rectangle(x, bottom - (int)(h * 0.65f), 2, (int)(h * 0.65f)), Hex(0xE0501E) * (0.9f * a));
            sb.Fill(new Rectangle(x, bottom - (int)(h * 0.3f), 2, (int)(h * 0.3f)), Glow(Hex(0xFFC860)) * a);
        }
    }

    /// <summary>Every so often a bolt cracks down over the boss's side, and the panel flashes.</summary>
    static void Lightning(SpriteBatch sb, int vw, int top, int bandH, float t, float a)
    {
        const float every = 1.25f;
        float phase = t % every;
        if (phase > 0.16f) return;
        int seed = (int)(t / every);
        float fade = 1 - phase / 0.16f;
        float x = vw * 0.56f + H(seed, 11) * vw * 0.38f, y = top;
        sb.Fill(new Rectangle(vw / 2, top, vw / 2, bandH), new Color(255, 220, 255, 0) * (0.1f * fade * a));
        var p = new Vector2(x, y);
        for (int i = 0; i < 9; i++)
        {
            var next = p + new Vector2((H(seed * 13 + i, 12) - 0.5f) * 26, bandH * 0.07f);
            Line(sb, p, next, Glow(new Color(200, 120, 255)) * (0.45f * fade * a), 3);
            Line(sb, p, next, Color.White * (fade * a), 1);
            p = next;
        }
    }

    // ───────────────────────── The fighters ─────────────────────────

    static void Farmer(SpriteBatch sb, in FarmerLook you, Vector2 feet, float k, float t, float a, int bandH)
    {
        int s = bandH >= 150 ? 4 : 3;
        var origin = new Vector2(Sprites.FarmerW / 2f, Sprites.FarmerH);
        float run = Math.Clamp((k - RunIn) / (Arrive - RunIn), 0, 1);
        float X(float kk) => MathHelper.Lerp(-60, feet.X, EaseOut(Math.Clamp((kk - RunIn) / (Arrive - RunIn), 0, 1)));
        if (k < RunIn) return;

        // Running in: the walking frames, fast, with blue ghosts behind.
        if (run < 1)
        {
            var src = Sprites.FarmerFrame(3, 1 + (int)(k * 16) % 2);
            for (int i = 4; i >= 1; i--)
            {
                float kk = k - i * 0.035f;
                if (kk < RunIn) continue;
                sb.Draw(you.Sheet, new Vector2(X(kk), feet.Y), src, Glow(Blue) * (a * 0.4f * (1 - i / 5f)), 0, origin, s, SpriteEffects.None, 0);
            }
            sb.Draw(you.Sheet, new Vector2(X(k), feet.Y), src, Color.White * a, 0, origin, s, SpriteEffects.None, 0);
            return;
        }

        // The skid: crouched low, dust thrown up behind.
        float skid = (k - Arrive) / 0.35f;
        if (skid < 1)
            for (int j = 0; j < 7; j++)
            {
                float q = Math.Clamp(skid + H(j, 13) * 0.2f, 0, 1);
                float px = feet.X - 10 - j * 6 * q - H(j, 14) * 8, py = feet.Y - 3 - q * (6 + H(j, 15) * 10);
                int r = 2 + (int)(q * 6);
                sb.Fill(new Rectangle((int)px - r / 2, (int)py - r / 2, r, r), Hex(0xCBBCA0) * (a * 0.6f * (1 - q)));
            }

        // The aura and its wisps.
        float pulse = 0.5f + 0.5f * MathF.Sin(t * 6);
        float breathe = 1 + 0.02f * MathF.Sin(t * 3.2f);
        var scale = new Vector2(s, s * breathe);
        bool crouch = k < SwordUp;
        var body = Sprites.FarmerFrame(3, crouch ? Sprites.PoseCrouch : 0);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    sb.Draw(you.Sheet, feet + new Vector2(dx * 2, dy * 2), body, Glow(Blue) * (a * (0.28f + 0.22f * pulse)), 0, origin, scale, SpriteEffects.None, 0);
        for (int i = 0; i < 16; i++)
        {
            float p = Frac(t * 0.9f * (0.7f + H(i, 16)) + H(i, 17));
            float x = feet.X + (H(i, 18) - 0.5f) * Sprites.FarmerW * s * 1.3f;
            float y = feet.Y - p * Sprites.FarmerH * s * 1.1f;
            int sz = p < 0.5f ? 2 : 1;
            sb.Fill(new Rectangle((int)x, (int)y, sz, sz * 2), Glow(Color.Lerp(Ice, Blue, p)) * (a * (1 - p) * 0.8f));
        }
        sb.Draw(you.Sheet, feet + new Vector2(3, 0), body, Color.Black * (a * 0.45f), 0, origin, scale, SpriteEffects.None, 0);
        sb.Draw(you.Sheet, feet, body, Color.White * a, 0, origin, scale, SpriteEffects.None, 0);

        // The sword, swung up from low behind to high in front, then held ready.
        if (you.Sword is not { } sword || crouch) return;
        float up = EaseOutBack((k - SwordUp) / 0.26f);
        float rot = MathHelper.Lerp(2.5f, -0.62f, up) + 0.04f * MathF.Sin(t * 3.2f);
        var hand = feet + new Vector2(6.5f * s, -8.5f * s * breathe);
        var grip = new Vector2(3, 13);
        if (up < 0.95f)
            for (int i = 3; i >= 1; i--)
            {
                float back = MathHelper.Lerp(2.5f, -0.62f, EaseOutBack((k - SwordUp - i * 0.03f) / 0.26f));
                sb.Draw(sword, hand, null, Glow(Ice) * (a * 0.3f / i), back, grip, s, SpriteEffects.None, 0);
            }
        sb.Draw(sword, hand, null, Color.White * a, rot, grip, s, SpriteEffects.None, 0);

        // A gleam runs up the blade and flares at the tip, again every few seconds.
        float g = (k - Gleam) % 2.4f;
        if (k < Gleam) return;
        var tipDir = Rotate(new Vector2(10.5f, -10.5f), rot) * s;
        if (g < 0.2f) Star(sb, hand + tipDir * (g / 0.2f), 3 + g * 10, Color.White * a);
        else if (g < 0.5f)
        {
            float f = (g - 0.2f) / 0.3f;
            Star(sb, hand + tipDir, 6 + 16 * EaseOut(f), Glow(Cream) * (a * (1 - f)));
        }
    }

    static void Boss(SpriteBatch sb, in BossLook boss, Vector2 feet, float k, float t, float a, int bandH)
    {
        if (k < BossIn) return;
        int s = Math.Clamp((int)MathF.Floor((bandH - 20) / (float)boss.H), 1, 3);
        var origin = new Vector2(boss.W / 2f, boss.H);
        const SpriteEffects flip = SpriteEffects.FlipHorizontally;

        // A great leap in from the right.
        float jump = Math.Clamp((k - BossIn) / (BossLand - BossIn), 0, 1);
        if (jump < 1)
        {
            float x = MathHelper.Lerp(feet.X + 260, feet.X, EaseOut(jump));
            float y = feet.Y - MathF.Sin(jump * MathF.PI) * 34;
            var src = new Rectangle((boss.Walk + (int)(k * 10) % boss.WalkFrames) * boss.W, 0, boss.W, boss.H);
            sb.Draw(boss.Sheet, new Vector2(x, y), src, Color.White * a, 0, origin, s, flip, 0);
            return;
        }

        // Landing: the ground cracks, glowing, and dust bursts out both ways.
        float land = k - BossLand;
        float glow = 0.6f + 0.4f * MathF.Sin(t * 5);
        for (int c = 0; c < 5; c++)
        {
            var p = feet + new Vector2(0, -1);
            float dir = c % 2 == 0 ? -1 : 1, grow = EaseOut(land / 0.25f);
            for (int i = 0; i < 5; i++)
            {
                var next = p + new Vector2(dir * (8 + H(c * 7 + i, 19) * 10), (H(c * 7 + i, 20) - 0.5f) * 6) * grow;
                Line(sb, p, next, Glow(Hex(0xFF6A20)) * (a * 0.5f * glow), 3);
                Line(sb, p, next, Hex(0xFFD080) * a, 1);
                p = next;
            }
        }
        if (land < 0.5f)
            for (int j = 0; j < 14; j++)
            {
                float q = Math.Clamp(land / 0.5f + H(j, 21) * 0.15f, 0, 1);
                float dir = j % 2 == 0 ? -1 : 1;
                float px = feet.X + dir * (10 + q * (30 + H(j, 22) * 40)), py = feet.Y - 4 - q * (4 + H(j, 23) * 14);
                int r = 3 + (int)(q * 8);
                sb.Fill(new Rectangle((int)px - r / 2, (int)py - r / 2, r, r), Hex(0x9A8C78) * (a * 0.55f * (1 - q)));
            }

        // Roaring, then breathing hard; every so often another snarl.
        bool roaring = (k > Roar && k < Roar + 0.75f) || (k > Roar + 2f && (k - Roar) % 1.7f < 0.35f);
        float breathe = 1 + 0.025f * MathF.Sin(t * 2.6f);
        var scale = new Vector2(s, s * breathe);
        var frame = new Rectangle((roaring ? boss.Roar : 0) * boss.W, 0, boss.W, boss.H);
        var at = feet + (roaring ? new Vector2(Random.Shared.Next(-1, 2), Random.Shared.Next(-1, 2)) : Vector2.Zero);
        float rage = 0.5f + 0.5f * MathF.Sin(t * 9);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    sb.Draw(boss.Sheet, at + new Vector2(dx * 2, dy * 2), frame, Glow(Red) * (a * (0.3f + 0.25f * rage)), 0, origin, scale, flip, 0);
        sb.Draw(boss.Sheet, at + new Vector2(-3, 0), frame, Color.Black * (a * 0.45f), 0, origin, scale, flip, 0);
        sb.Draw(boss.Sheet, at, frame, Color.White * a, 0, origin, scale, flip, 0);
        sb.Draw(boss.Sheet, at, frame, Glow(new Color(255, 30, 20)) * (a * 0.22f * rage), 0, origin, scale, flip, 0);

        // Rings of sound rolling off the roar.
        if (k > Roar && k < Roar + 0.9f)
        {
            var mouth = feet - new Vector2(boss.W * s * 0.18f, boss.H * s * 0.72f);
            for (int r = 0; r < 3; r++)
            {
                float q = (k - Roar - r * 0.15f) / 0.6f;
                if (q is < 0 or > 1) continue;
                Ring(sb, mouth, 10 + q * 90, Glow(Hex(0xFF9070)) * (a * 0.7f * (1 - q)), 2);
            }
        }
    }

    // ───────────────────────── Words ─────────────────────────

    /// <summary>The names, on ribbons sliding in from each side.</summary>
    static void Plates(SpriteBatch sb, int vw, int top, int bandH, float k, in FarmerLook you, in BossLook boss, float a)
    {
        var f = Gfx.Font;
        float inL = EaseOut((k - Names) / 0.3f), inR = EaseOut((k - Names - 0.08f) / 0.3f);
        if (inL > 0)
        {
            int y = top + 6, w = vw / 2 - 40;
            int dx = (int)((1 - inL) * -w);
            Ribbon(sb, dx - 10, y, w + 10, 26, Hex(0x0A1434) * (0.88f * a), Blue * a, 1);
            string name = you.Name.ToUpperInvariant();
            int ns = f.Measure(name) * 2 <= w - 40 ? 2 : 1;
            f.DrawShadowed(sb, name, new Vector2(dx + 12, y + 3), Ice * a, Color.Black * a, ns);
            f.DrawShadowed(sb, $"LEVEL {you.Level} FARMER", new Vector2(dx + 12, y + 4 + 9 * ns), Gold * a, Color.Black * a);
        }
        if (inR > 0)
        {
            int w = vw / 2 - 40, y = top + 6;
            int x = vw / 2 + 40 + (int)((1 - inR) * w);
            Ribbon(sb, x, y, w + 10, 28, Hex(0x2A0608) * (0.88f * a), Red * a, -1);
            string them = boss.Title.ToUpperInvariant();
            int ts = f.Measure(them) * 2 <= w - 24 ? 2 : 1;
            int tx = x + w - 10 - f.Measure(them) * ts;
            f.Draw(sb, them, new Vector2(tx + 1, y + 4 + ts), Color.Black * a, ts);
            f.Draw(sb, them, new Vector2(tx, y + 4), Hex(0xFF8A6A) * a, ts);
            f.DrawShadowed(sb, boss.Epithet, new Vector2(x + w - 10 - f.Measure(boss.Epithet), y + 5 + 9 * ts), Gold * a, Color.Black * a);
        }
    }

    /// <summary>A slanted ribbon with a bright edge along its top.</summary>
    static void Ribbon(SpriteBatch sb, int x, int y, int w, int h, Color fill, Color edge, int lean)
    {
        for (int r = 0; r < h; r++)
        {
            int shift = lean * (h - r) / 2;
            sb.Fill(new Rectangle(x + (lean > 0 ? 0 : shift), y + r, w + (lean > 0 ? shift : -shift), 1), fill);
        }
        sb.Fill(new Rectangle(x, y, w + (lean > 0 ? h / 2 : 0), 1), edge);
        sb.Fill(new Rectangle(x, y + h - 1, w, 1), edge * 0.6f);
    }

    /// <summary>VS: dropped in huge, landing with a flash, a shockwave and sparks, then glowing.</summary>
    static void Versus(SpriteBatch sb, int vw, int vh, float k, float t, float a)
    {
        float vk = k - VsLand;
        if (vk < -0.14f) return;
        var f = Gfx.Font;
        var c = new Vector2(vw / 2f, vh / 2f);
        float scale = vk < 0 ? MathHelper.Lerp(18, 7, EaseIn((vk + 0.14f) / 0.14f)) : 7 + 0.35f * MathF.Sin(t * 4);
        float turn = -0.1f + (vk < 0 ? (vk + 0.14f) * 1.2f : 0.02f * MathF.Sin(t * 2.5f));
        if (vk >= 0)
        {
            // The flash, the shockwave, and sparks flying out.
            if (vk < 0.12f) sb.Fill(new Rectangle(0, 0, vw, vh), Color.White * (0.55f * (1 - vk / 0.12f)));
            for (int r = 0; r < 2; r++)
            {
                float q = (vk - r * 0.08f) / 0.5f;
                if (q is >= 0 and < 1) Ring(sb, c, 16 + q * 170, Glow(Gold) * (a * (1 - q)), 3 - r);
            }
            if (vk < 0.55f)
                for (int i = 0; i < 22; i++)
                {
                    float q = vk / 0.55f;
                    float ang = H(i, 24) * MathF.Tau;
                    var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    var p0 = c + dir * (20 + q * (80 + H(i, 25) * 90));
                    Line(sb, p0, p0 + dir * (12 * (1 - q) + 2), Glow(Color.Lerp(Cream, Hex(0xFF8A3A), H(i, 26))) * (a * (1 - q)), 2);
                }
            // A warm glow behind the letters.
            float pulse = 0.5f + 0.5f * MathF.Sin(t * 5);
            for (int i = 0; i < 4; i++)
            {
                var off = new Vector2(MathF.Cos(i * MathF.PI / 2), MathF.Sin(i * MathF.PI / 2)) * 3;
                f.DrawTurned(sb, "VS", c + off, scale, turn, Glow(Hex(0xFF5A20)) * (a * (0.3f + 0.2f * pulse)));
            }
        }
        if (vk is >= 0 and < 0.22f)
        {
            float j = 4 * (1 - vk / 0.22f);
            f.DrawTurned(sb, "VS", c + new Vector2(-j, 0), scale, turn, Glow(new Color(255, 40, 40)) * (a * 0.8f));
            f.DrawTurned(sb, "VS", c + new Vector2(j, 0), scale, turn, Glow(new Color(60, 160, 255)) * (a * 0.8f));
        }
        f.DrawTurned(sb, "VS", c + new Vector2(scale * 0.6f, scale * 0.6f), scale, turn, Color.Black * a);
        f.DrawTurned(sb, "VS", c, scale, turn, Gold * a, Hex(0x5A0A08) * a);
        // The upper half catches the light: a paler copy, nudged up.
        f.DrawTurned(sb, "VS", c - new Vector2(0, scale * 0.5f), scale, turn, Cream * (a * 0.35f));
    }

    /// <summary>FIGHT!, a letter at a time, each slamming down from huge.</summary>
    static void Fight(SpriteBatch sb, int vw, int vh, float fk, float left)
    {
        var f = Gfx.Font;
        const string text = "FIGHT!";
        float fa = Math.Clamp(left / 0.45f, 0, 1);
        float baseScale = Math.Min(7, (vw - 40) / (float)f.Measure(text));
        if (fk < 0.1f) sb.Fill(new Rectangle(0, 0, vw, vh), Color.White * (0.7f * (1 - fk / 0.1f)));
        var c = new Vector2(vw / 2f, vh / 2f);
        for (int r = 0; r < 3; r++)
        {
            float q = (fk - r * 0.1f) / 0.6f;
            if (q is >= 0 and < 1) Ring(sb, c, 20 + q * 220, Glow(Hex(0xFF7030)) * (fa * (1 - q)), 3);
        }
        float x = -f.Measure(text) / 2f;
        for (int i = 0; i < text.Length; i++)
        {
            string ch = text[i].ToString();
            float w = f.Measure(ch);
            float li = fk - i * LetterGap;
            float cx = x + w / 2;
            x += w + 1;
            if (li < 0) continue;
            float sc = li < 0.09f ? MathHelper.Lerp(baseScale * 2.4f, baseScale, EaseIn(li / 0.09f)) : baseScale;
            float jit = li is > 0.09f and < 0.2f ? (Random.Shared.Next(3) - 1) * 1.5f : 0;
            var at = c + new Vector2(cx * baseScale + jit, MathF.Sin(fk * 6 + i) * (li > 0.3f ? 1.5f : 0));
            f.DrawTurned(sb, ch, at + new Vector2(sc * 0.6f, sc * 0.7f), sc, -0.06f, Color.Black * fa);
            f.DrawTurned(sb, ch, at + new Vector2(-2, 0), sc, -0.06f, Glow(new Color(220, 20, 20)) * (fa * 0.8f));
            f.DrawTurned(sb, ch, at, sc, -0.06f, Gold * fa, Hex(0x5A0A08) * fa);
            f.DrawTurned(sb, ch, at - new Vector2(0, sc * 0.5f), sc, -0.06f, Cream * (fa * 0.35f));
        }
    }

    // ───────────────────────── Little helpers ─────────────────────────

    /// <summary>A colour that adds light instead of covering (alpha 0 with premultiplied blending).</summary>
    static Color Glow(Color c) => new(c.R, c.G, c.B, (byte)0);

    static void Line(SpriteBatch sb, Vector2 a, Vector2 b, Color c, int width)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 0.5f) return;
        sb.Draw(Gfx.Pixel, a, null, c, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(len, width), SpriteEffects.None, 0);
    }

    static void Ring(SpriteBatch sb, Vector2 c, float r, Color col, int width)
    {
        int n = 16 + (int)(r * 0.9f);
        for (int i = 0; i < n; i++)
        {
            float ang = i * MathF.Tau / n;
            sb.Fill(new Rectangle((int)(c.X + MathF.Cos(ang) * r), (int)(c.Y + MathF.Sin(ang) * r * 0.8f), width, width), col);
        }
    }

    /// <summary>A four-pointed glint.</summary>
    static void Star(SpriteBatch sb, Vector2 p, float size, Color c)
    {
        int s = (int)size;
        sb.Fill(new Rectangle((int)p.X - s, (int)p.Y, s * 2 + 1, 1), c);
        sb.Fill(new Rectangle((int)p.X, (int)p.Y - s, 1, s * 2 + 1), c);
        int d = s / 3;
        sb.Fill(new Rectangle((int)p.X - d, (int)p.Y - 1, d * 2 + 1, 3), c * 0.6f);
        sb.Fill(new Rectangle((int)p.X - 1, (int)p.Y - d, 3, d * 2 + 1), c * 0.6f);
    }

    static Vector2 Rotate(Vector2 v, float r) => new(v.X * MathF.Cos(r) - v.Y * MathF.Sin(r), v.X * MathF.Sin(r) + v.Y * MathF.Cos(r));

    static float H(int i, int salt)
    {
        uint x = (uint)(i * 374761393 + salt * 668265263);
        x = (x ^ (x >> 13)) * 1274126177u;
        return ((x ^ (x >> 16)) & 0xFFFFFF) / 16777216f;
    }

    static float Frac(float x) => x - MathF.Floor(x);
    static float EaseOut(float k) { k = Math.Clamp(k, 0, 1); return 1 - (1 - k) * (1 - k); }
    static float EaseIn(float k) { k = Math.Clamp(k, 0, 1); return k * k; }

    static float EaseOutBack(float k)
    {
        k = Math.Clamp(k, 0, 1);
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * MathF.Pow(k - 1, 3) + c1 * MathF.Pow(k - 1, 2);
    }
}
