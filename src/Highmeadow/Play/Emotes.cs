using Highmeadow.Art;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>What a farmer or a villager is acting out. The last few are pastimes with something in hand.</summary>
public enum Emote : byte
{
    None, Wave, Dance, Cheer, Happy, HighFive, Clap, Laugh, Love, Bow, Salute, Shrug, Think, Cry, Angry, Flex, Doze,
    Drink, Puff, Guitar, Eat, Fiddle, Blow, Play,
}

/// <summary>
/// Emotes: which pose each frame of one is, how the body moves (hops, sways, shakes), what floats
/// above the head (notes, hearts, tears, confetti, Zzz), and the sounds along the way. All of it is
/// worked out from the seconds since the emote began, so the farmer, other players and villagers
/// act the same one alike with no state of their own.
/// </summary>
public static class Emotes
{
    public sealed record Def(Emote Id, string Name, float Length, bool Loops = false);

    /// <summary>The emote wheel: the inner ring, then the outer one.</summary>
    public static readonly Def[] Wheel =
    {
        new(Emote.Wave, "Wave", 1.5f), new(Emote.Dance, "Dance", 6f, Loops: true), new(Emote.Cheer, "Cheer", 2.0f),
        new(Emote.Happy, "Happy", 2.4f), new(Emote.HighFive, "High five", 1.4f), new(Emote.Clap, "Clap", 2.0f),
        new(Emote.Laugh, "Laugh", 2.2f), new(Emote.Love, "Love", 2.6f),
        new(Emote.Bow, "Bow", 1.7f), new(Emote.Salute, "Salute", 1.7f), new(Emote.Shrug, "Shrug", 1.4f),
        new(Emote.Think, "Think", 3.0f), new(Emote.Cry, "Cry", 3.0f), new(Emote.Angry, "Angry", 2.2f),
        new(Emote.Flex, "Flex", 2.0f), new(Emote.Doze, "Doze off", 6f, Loops: true),
    };

    static readonly Def[] Pastimes =
    {
        new(Emote.Drink, "Drink", 1.9f), new(Emote.Puff, "Smoke", 1.6f), new(Emote.Guitar, "Play the guitar", 4f, Loops: true),
        new(Emote.Eat, "Eat", 0.8f), new(Emote.Fiddle, "Play the fiddle", 4f, Loops: true),
        new(Emote.Blow, "Blow a horn", 2.6f), new(Emote.Play, "Play", 4f, Loops: true),
    };

    /// <summary>A bite, a sip, a drag: one hand is at the mouth, and the feet go wherever they like meanwhile.</summary>
    public static bool AtMouth(Emote e) => e is Emote.Eat or Emote.Drink or Emote.Puff or Emote.Blow;

    public static Def Get(Emote e) => Wheel.FirstOrDefault(d => d.Id == e) ?? Pastimes.FirstOrDefault(d => d.Id == e) ?? Wheel[0];

    /// <summary>Whether the hands are free to hold a tool during it (they aren't, mostly).</summary>
    public static bool HandsBusy(Emote e) => e != Emote.None;

    /// <summary>The frame of the farmer sheet at <paramref name="t"/> seconds in; 0 means simply standing.</summary>
    public static int FrameOf(Emote e, float t)
    {
        int Alt(float hz, int a, int b) => (int)(t * hz) % 2 == 0 ? a : b;
        return e switch
        {
            Emote.Wave => Alt(6, Sprites.PoseWaveA, Sprites.PoseWaveB),
            Emote.Dance => ((int)(t * 4) % 4) switch { 0 => Sprites.PoseDanceA, 1 => Sprites.PoseCheerA, 2 => Sprites.PoseDanceB, _ => Sprites.PoseCheerB },
            Emote.Cheer => Alt(7, Sprites.PoseCheerA, Sprites.PoseCheerB),
            Emote.Happy => Alt(5, Sprites.PoseClap, Sprites.PoseCheerA),
            Emote.HighFive => t < 0.22f ? Sprites.PoseWaveA : t < 0.75f ? Sprites.PoseWaveB : 0,
            Emote.Clap => Alt(8, Sprites.PoseClap, Sprites.PoseClapOpen),
            Emote.Laugh => t < 0.7f ? Sprites.PoseMouth : Sprites.PoseHips,
            Emote.Love => Sprites.PoseClap,
            Emote.Bow => t is > 0.2f and < 1.35f ? Sprites.PoseBow : 0,
            Emote.Salute => t is > 0.12f and < 1.5f ? Sprites.PoseBrow : 0,
            Emote.Shrug => t is > 0.1f and < 1.2f ? Sprites.PoseShrug : 0,
            Emote.Think => Sprites.PoseMouth,
            Emote.Cry => Alt(2, Sprites.PoseBrow, Sprites.PoseMouth),
            Emote.Angry => Sprites.PoseHips,
            Emote.Flex => Alt(2.2f, Sprites.PoseFlex, Sprites.PoseCheerB),
            Emote.Doze => Sprites.PoseBlink,
            Emote.Drink => t is > 0.25f and < 1.5f ? Sprites.PoseMouth : 0,
            Emote.Puff => t is > 0.15f and < 1.0f ? Sprites.PoseMouth : 0,
            Emote.Eat => t < 0.74f ? Sprites.PoseMouth : 0,
            Emote.Blow => Sprites.PoseMouth,
            Emote.Guitar or Emote.Fiddle => Sprites.PoseHold,
            _ => 0,
        };
    }

    /// <summary>How the body moves, in pixels (up is negative): hops, sways and shakes.</summary>
    public static Vector2 Offset(Emote e, float t)
    {
        float Hop(float hz, float h) => -MathF.Abs(MathF.Sin(t * MathF.PI * hz)) * h;
        return e switch
        {
            Emote.Dance => new Vector2(MathF.Round(MathF.Sin(t * MathF.PI * 2) * 1.6f), MathF.Round(Hop(4, 2))),
            Emote.Cheer => new Vector2(0, MathF.Round(Hop(3, 4))),
            Emote.Happy => new Vector2(0, MathF.Round(Hop(2.5f, 5))),
            Emote.HighFive => new Vector2(0, t is > 0.22f and < 0.45f ? -2 : 0),
            Emote.Laugh => new Vector2(0, -((int)(t * 12) % 2)),
            Emote.Love => new Vector2(MathF.Round(MathF.Sin(t * 5) * 1), 0),
            Emote.Shrug => new Vector2(0, t is > 0.3f and < 0.5f or > 0.7f and < 0.9f ? -1 : 0),
            Emote.Cry => new Vector2(0, -((int)(t * 5) % 2)),
            Emote.Angry => new Vector2(t < 1.4f ? (int)(t * 16) % 2 * 2 - 1 : 0, 0),
            Emote.Doze => new Vector2(MathF.Round(MathF.Sin(t * 1.3f) * 1.2f), 0),
            Emote.Guitar => new Vector2(0, -((int)(t * 4) % 2)),
            Emote.Fiddle => new Vector2(0, -((int)(t * 3.9f) % 3 == 0 ? 1 : 0)),
            Emote.Flex => new Vector2(0, (int)(t * 2.2f) % 2 == 0 ? 0 : -1),
            _ => Vector2.Zero,
        };
    }

    /// <summary>Sounds due between two moments of an emote (a clap on every clap, a slap at the high five).</summary>
    public static IEnumerable<(string Name, float Volume)> SoundsBetween(Emote e, float t0, float t1)
    {
        bool Crossed(float at) => t0 < at && t1 >= at;
        bool Every(float hz, float from = 0)
        {
            if (t1 < from) return false;
            return (int)((t0 - from) * hz) != (int)((t1 - from) * hz) || Crossed(from);
        }
        switch (e)
        {
            case Emote.Clap: if (Every(4)) yield return ("clap", 0.5f); break;
            case Emote.HighFive: if (Crossed(0.22f)) yield return ("highfive", 0.55f); break;
            case Emote.Cheer: if (Crossed(0.05f)) yield return ("cheer", 0.45f); break;
            case Emote.Happy: if (Crossed(0.1f)) yield return ("sparkle", 0.35f); break;
            case Emote.Laugh: if (Crossed(0.05f) || Crossed(1.1f)) yield return ("laugh", 0.4f); break;
            case Emote.Love: if (Crossed(0.1f)) yield return ("sparkle", 0.3f); break;
            case Emote.Cry: if (Every(0.8f, 0.3f)) yield return ("sniff", 0.35f); break;
            case Emote.Angry: if (Crossed(0.05f)) yield return ("grumble", 0.45f); break;
            case Emote.Doze: if (Every(0.4f, 0.8f)) yield return ("snore", 0.3f); break;
            case Emote.Flex: if (Crossed(0.5f)) yield return ("sparkle", 0.3f); break;
            case Emote.Think: if (Crossed(2.4f)) yield return ("select", 0.35f); break;
            case Emote.Drink: if (Crossed(0.4f)) yield return ("gulp", 0.5f); if (Crossed(1.55f)) yield return ("ahh", 0.4f); break;
            case Emote.Puff: if (Crossed(1.0f)) yield return ("exhale", 0.35f); break;
            case Emote.Eat: if (Crossed(0.01f)) yield return ("eat", 1f); break;
        }
    }

    // ───────────────────────── Above the head ─────────────────────────

    const int Heart = 0, Note = 1, Notes = 2, Star = 3, Tear = 4, Anger = 5, Zed = 6, Dot = 7, Bang = 8, Ask = 9, Puff = 10, Bulb = 11, Sweat = 12;

    static void Bit(SpriteBatch sb, int bit, Vector2 at, float alpha = 1, float scale = 1)
    {
        var src = new Rectangle(bit * Sprites.EmoteBitSize, 0, Sprites.EmoteBitSize, Sprites.EmoteBitSize);
        sb.Draw(Sprites.EmoteBits, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), src, Color.White * alpha, 0,
            new Vector2(Sprites.EmoteBitSize / 2f), scale, SpriteEffects.None, 0);
    }

    static float Fade(float age, float life) => Math.Clamp(Math.Min(age * 6, (life - age) * 3), 0, 1);

    /// <summary>
    /// What floats round the head at <paramref name="t"/> seconds in. <paramref name="head"/> is the
    /// top of the head on screen; <paramref name="dir"/> the way they face (2 left, 3 right).
    /// </summary>
    public static void DrawOver(SpriteBatch sb, Emote e, float t, Vector2 head, int dir, int seed = 0)
    {
        float side = dir == 2 ? -1 : 1;
        switch (e)
        {
            case Emote.Dance or Emote.Guitar or Emote.Fiddle:
                // A note rises every 0.6 seconds, swaying, from alternate sides.
                for (int i = Math.Max(0, (int)(t / 0.6f) - 2); i <= (int)(t / 0.6f); i++)
                {
                    float age = t - i * 0.6f;
                    if (age is < 0 or > 1.4f) continue;
                    float sx = (i % 2 == 0 ? -7 : 7) + MathF.Sin(age * 5 + i) * 2;
                    Bit(sb, i % 3 == 2 ? Notes : Note, head + new Vector2(sx, -3 - age * 14), Fade(age, 1.4f));
                }
                break;
            case Emote.Cheer:
            {
                // A burst of confetti.
                var rng = new Random(seed * 31 + 7);
                Color[] cols = { Hex(0xF2C14E), Hex(0xD9435E), Hex(0x6A8FE0), Hex(0x8FE3B0), Hex(0xF4A8CF), Hex(0xFFF3D6) };
                for (int i = 0; i < 18; i++)
                {
                    float vx = (float)(rng.NextDouble() * 2 - 1) * 34, vy = -40 - (float)rng.NextDouble() * 40;
                    float age = t - 0.08f;
                    if (age < 0) break;
                    var p = head + new Vector2(vx * age, vy * age + 70 * age * age);
                    float a = Math.Clamp(1.6f - age, 0, 1);
                    bool wide = (int)(age * 10 + i) % 2 == 0;
                    sb.Fill(new Rectangle((int)p.X, (int)p.Y, wide ? 2 : 1, wide ? 1 : 2), cols[i % cols.Length] * a);
                }
                if (t < 0.6f) Bit(sb, Bang, head + new Vector2(0, -6 - t * 6), Fade(t, 0.6f));
                break;
            }
            case Emote.Happy:
                for (int i = 0; i < 3; i++)
                {
                    float ph = t * 3 + i * 2.1f;
                    float tw = 0.5f + 0.5f * MathF.Sin(ph * 2.4f);
                    var p = head + new Vector2(MathF.Cos(ph) * 10, -4 + MathF.Sin(ph) * 4);
                    Bit(sb, Star, p, tw * Fade(t, 2.4f));
                }
                break;
            case Emote.HighFive when t is > 0.22f and < 0.75f:
            {
                // A star burst where the hands meet.
                float age = t - 0.22f;
                var hand = head + new Vector2(dir >= 2 ? side * 7 : 7, 2);
                for (int i = 0; i < 6; i++)
                {
                    float ang = i / 6f * MathHelper.TwoPi + 0.3f;
                    var p = hand + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (3 + age * 26);
                    sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Hex(0xFFF3D6) * Math.Clamp(1 - age * 2, 0, 1));
                }
                Bit(sb, Star, hand + new Vector2(0, -2), Math.Clamp(1 - age * 1.8f, 0, 1), 1 + age * 1.5f);
                break;
            }
            case Emote.Clap:
            {
                // Little lines flicking out from the hands on each clap.
                float ph = t * 4 % 1;
                if (ph < 0.35f)
                {
                    var hands = head + new Vector2(dir >= 2 ? side * 4 : 0, 14);
                    float a = 1 - ph / 0.35f;
                    int r = 3 + (int)(ph * 12);
                    sb.Fill(new Rectangle((int)hands.X - r, (int)hands.Y - 2, 1, 2), Hex(0xFFF3D6) * a);
                    sb.Fill(new Rectangle((int)hands.X + r, (int)hands.Y - 2, 1, 2), Hex(0xFFF3D6) * a);
                    sb.Fill(new Rectangle((int)hands.X, (int)hands.Y - r - 1, 1, 2), Hex(0xFFF3D6) * a);
                }
                break;
            }
            case Emote.Laugh:
                for (int i = 0; i < 3; i++)
                {
                    float age = t - i * 0.55f;
                    if (age is < 0 or > 1f) continue;
                    var f = Gfx.Font;
                    var p = head + new Vector2((i % 2 == 0 ? -9 : 9) - 5, -8 - age * 10);
                    f.DrawOutlined(sb, "HA", new Vector2(MathF.Round(p.X), MathF.Round(p.Y)), Hex(0xFFF3D6) * Fade(age, 1), Hex(0x2B1D14) * Fade(age, 1));
                }
                break;
            case Emote.Love:
                for (int i = 0; i < 4; i++)
                {
                    float age = t - i * 0.45f;
                    if (age is < 0 or > 1.4f) continue;
                    var p = head + new Vector2(MathF.Sin(age * 4 + i * 2) * 5 + (i - 1.5f) * 3, -2 - age * 16);
                    Bit(sb, Heart, p, Fade(age, 1.4f), 0.8f + age * 0.3f);
                }
                break;
            case Emote.Bow when t > 1.2f:
                Bit(sb, Star, head + new Vector2(side * 6, -2), Fade(t - 1.2f, 0.5f));
                break;
            case Emote.Salute when t is > 0.2f and < 0.8f:
                Bit(sb, Star, head + new Vector2(dir >= 2 ? side * 6 : 5, 4), Fade(t - 0.2f, 0.6f), 0.8f);
                break;
            case Emote.Shrug:
                Bit(sb, Ask, head + new Vector2(0, -6 - Math.Min(t, 0.3f) * 10), Fade(t, 1.4f));
                break;
            case Emote.Think:
                if (t < 2.4f)
                    for (int i = 0; i < 3; i++)
                        if (t > 0.3f + i * 0.6f) Bit(sb, Dot, head + new Vector2(-6 + i * 6, -6), 1, 0.7f);
                if (t >= 2.4f) Bit(sb, Bulb, head + new Vector2(0, -8 - MathF.Min(t - 2.4f, 0.15f) * 20), Fade(t - 2.4f, 0.6f));
                break;
            case Emote.Cry:
                // Tears falling from both eyes (one from the side).
                for (int i = 0; i < 6; i++)
                {
                    float age = (t + i * 0.25f) % 0.9f;
                    float ex = dir >= 2 ? side * 4 : (i % 2 == 0 ? -2 : 2);
                    var p = head + new Vector2(ex + (i % 2 == 0 ? -1 : 1) * age * 6, 9 + age * 16 + 22 * age * age);
                    sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 2), Hex(0x7FC4F2) * (1 - age / 0.9f) * Fade(t, 3));
                }
                break;
            case Emote.Angry:
            {
                float pulse = 0.85f + 0.25f * MathF.Sin(t * 14);
                Bit(sb, Anger, head + new Vector2(dir >= 2 ? side * 6 : 6, -2), Fade(t, 2.2f), pulse);
                for (int i = 0; i < 3; i++)
                {
                    float age = (t * 1.4f + i * 0.33f) % 1f;
                    var p = head + new Vector2((i - 1) * 6 + MathF.Sin(age * 6) * 2, -4 - age * 12);
                    Bit(sb, Puff, p, (1 - age) * 0.8f * Fade(t, 2.2f), 0.6f + age * 0.6f);
                }
                break;
            }
            case Emote.Flex:
            {
                float tw = (int)(t * 2.2f) % 2 == 0 ? 1 : 0.4f;
                Bit(sb, Star, head + new Vector2(-8, 6), tw * Fade(t, 2), 0.7f);
                Bit(sb, Star, head + new Vector2(8, 6), (1.4f - tw) * Fade(t, 2), 0.7f);
                break;
            }
            case Emote.Doze:
                for (int i = 0; i < 3; i++)
                {
                    float age = (t * 0.6f + i / 3f) % 1f;
                    var p = head + new Vector2(4 + age * 10 + MathF.Sin(age * 6) * 2, -4 - age * 14);
                    Bit(sb, Zed, p, Math.Clamp(Math.Min(age * 5, (1 - age) * 3), 0, 1), 0.6f + age * 0.6f);
                }
                break;
            case Emote.Drink when t > 1.5f:
                for (int i = 0; i < 3; i++)
                {
                    float age = t - 1.5f - i * 0.08f;
                    if (age < 0) continue;
                    var p = head + new Vector2(dir >= 2 ? side * 8 : 6 + i * 2, 6 - age * 12 - i * 2);
                    sb.Fill(new Rectangle((int)p.X, (int)p.Y, 1, 1), Hex(0xFFF3D6) * Math.Clamp(1 - age * 2.5f, 0, 1));
                }
                break;
        }
    }

    /// <summary>What somebody feels as they talk, floating over their head: a heart, a note, an exclamation mark, a tear.</summary>
    public static void DrawMood(SpriteBatch sb, Core.Mood mood, float t, Vector2 head)
    {
        // It pops up with a little bounce, hangs there, and fades.
        float pop = t < 0.12f ? t / 0.12f * 1.25f : t < 0.2f ? 1.25f - (t - 0.12f) / 0.08f * 0.25f : 1;
        float a = Math.Clamp((2.1f - t) * 3, 0, 1);
        if (a <= 0 && mood is not (Core.Mood.Sleepy or Core.Mood.Thinking)) return;
        var at = head + new Vector2(0, -8 - MathF.Round(MathF.Sin(t * 3) * 0.8f));
        switch (mood)
        {
            case Core.Mood.Happy: Bit(sb, Note, at, a, pop); break;
            case Core.Mood.Laugh: DrawOver(sb, Emote.Laugh, t, head, 0); break;
            case Core.Mood.Sad: Bit(sb, Tear, at, a, pop); break;
            case Core.Mood.Surprised: Bit(sb, Bang, at, a, pop); break;
            case Core.Mood.Cross: Bit(sb, Anger, at, a, pop * (0.9f + 0.15f * MathF.Sin(t * 14))); break;
            case Core.Mood.Shy: Bit(sb, Sweat, at + new Vector2(6, 3), a, pop); break;
            case Core.Mood.Wink: Bit(sb, Star, at + new Vector2(4, 1), a, pop); break;
            case Core.Mood.Thinking: DrawOver(sb, Emote.Think, t % 3.4f, head, 0); break;
            case Core.Mood.Sleepy: DrawOver(sb, Emote.Doze, t, head, 0); break;
        }
    }

    /// <summary>A drink in hand: the mug held at the mouth (or at the side between sips), foam on top.</summary>
    public static void DrawMug(SpriteBatch sb, Vector2 head, int dir, float t, bool atMouth)
    {
        float side = dir == 2 ? -1 : 1;
        var at = atMouth
            ? head + new Vector2(dir >= 2 ? side * 6 : dir == 1 ? 9 : 3, 9)   // (from behind it's beside the head)
            : head + new Vector2(dir >= 2 ? side * 5 : 7, 17);
        float tilt = atMouth ? side * (dir == 1 ? 0 : 0.6f) : 0;
        sb.Draw(Sprites.EmoteBits, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)),
            new Rectangle(13 * Sprites.EmoteBitSize, 0, Sprites.EmoteBitSize, Sprites.EmoteBitSize), Color.White, tilt,
            new Vector2(Sprites.EmoteBitSize / 2f), 1, dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>
    /// Something out of the bag at the mouth, small. Food goes bite by bite; a bottle or a cup is tipped up
    /// and stays whole. Nothing shows of it from behind.
    /// </summary>
    public static void DrawTreat(SpriteBatch sb, Vector2 head, int dir, float t, string item, bool drink)
    {
        if (dir == 1) return;
        float side = dir switch { 2 => -1, 3 => 1, _ => 0 };
        const float Small = 0.625f;
        if (drink)
        {
            bool up = FrameOf(Emote.Drink, t) != 0;
            var at = up ? head + new Vector2(side == 0 ? 3 : side * 6, side == 0 ? 12 : 9) : head + new Vector2(side == 0 ? 7 : side * 5, 17);
            float tilt = up ? (side == 0 ? 0.5f : -side * 0.7f) : 0;
            sb.Draw(Sprites.Icon(item), new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), null, Color.White, tilt, new Vector2(8, 8), Small,
                dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            return;
        }
        int w = 16 - Math.Min(3, (int)(t / 0.25f)) * 4;
        if (w <= 0) return;
        float bob = MathF.Abs(MathF.Sin(t * 25)) * 1.5f;
        var bite = head + new Vector2(side * 4 - 5, (side == 0 ? 6 : 4) + bob);
        sb.Draw(Sprites.Icon(item), new Vector2(MathF.Round(bite.X), MathF.Round(bite.Y)), new Rectangle(0, 0, w, 16), Color.White, 0, Vector2.Zero, Small, SpriteEffects.None, 0);
    }

    /// <summary>The guitar held across the body, the strumming hand bobbing on the strings.</summary>
    public static void DrawGuitar(SpriteBatch sb, Vector2 head, int dir, float t)
    {
        if (dir == 1)
        {
            // From behind only the head of the neck shows over a shoulder.
            sb.Draw(Sprites.Guitar, head + new Vector2(-9, 4), new Rectangle(0, 0, 6, 6), Color.White);
            return;
        }
        var fx = dir == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float side = dir == 2 ? -1 : 1;
        var center = dir >= 2 ? head + new Vector2(side * 4, 17) : head + new Vector2(1, 17);
        float rot = dir >= 2 ? side * -0.5f : -0.75f;
        sb.Draw(Sprites.Guitar, new Vector2(MathF.Round(center.X), MathF.Round(center.Y)), null, Color.White, rot,
            new Vector2(Sprites.Guitar.Width * 0.62f, Sprites.Guitar.Height * 0.5f), 1, fx, 0);
    }

    /// <summary>
    /// A fiddle under the chin and the bow going back and forth over it. <paramref name="feet"/> is where they
    /// stand on screen; from behind only the end of the neck and the tip of the bow show.
    /// </summary>
    public static void DrawFiddle(SpriteBatch sb, Vector2 feet, int dir, float t, float alpha = 1)
    {
        int x = (int)feet.X, y = (int)feet.Y - Sprites.FarmerH, m = dir == 2 ? -1 : 1;
        void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(m > 0 ? x + px : x - px - w, y + py, w, h), Hex(c) * alpha);
        int bow = (int)MathF.Round(MathF.Sin(t * 9) * 4);
        if (dir == 1)
        {
            P(6, 12, 3, 2, 0x2E1A10); P(9, 11, 2, 2, 0x6A3A1C);
            P(-9 + bow / 2, 14 - bow / 3, 4, 1, 0xF2E6C8);
            return;
        }
        // The body, the neck out to the side, the strings.
        P(-1, 13, 5, 4, 0x4A1E0E); P(0, 13, 4, 3, 0xB4602A); P(1, 13, 2, 1, 0xD98A48); P(2, 15, 1, 1, 0x4A1E0E);
        P(4, 13, 5, 2, 0x2E1A10); P(9, 12, 2, 2, 0x6A3A1C); P(1, 14, 8, 1, 0xE8DCC0);
        for (int i = 0; i < 12; i++) P(-5 + bow / 2 + i, 18 - i / 2 + bow / 3, 1, 1, i is 0 or 11 ? 0x4A2E1Au : 0xF2E6C8u);
    }

    /// <summary>A lit cigarette at the lips: a glowing tip and a thin curl of smoke rising from it.</summary>
    public static void DrawCigarette(SpriteBatch sb, Vector2 head, int dir, float t, bool inHand, int seed, Vector2 wind = default)
    {
        if (dir == 1) { DrawSmoke(sb, head + new Vector2(4, 6), t, seed, 0.6f, wind); return; }
        float side = dir == 2 ? -1 : 1;
        Vector2 a, b;
        if (inHand) { a = head + new Vector2(dir >= 2 ? side * 9 : 9, 9); b = a + new Vector2(dir >= 2 ? side * 3 : 3, -1); }
        else if (dir >= 2) { a = head + new Vector2(side * 4, 10); b = a + new Vector2(side * 4, 1); }
        else { a = head + new Vector2(1, 10); b = a + new Vector2(4, 1); }
        // The paper, then the ember at the end, breathing brighter now and then.
        var paper = Hex(0xF4F0E6);
        int n = (int)MathF.Max(MathF.Abs(b.X - a.X), 1);
        for (int i = 0; i < n; i++)
        {
            var p = Vector2.Lerp(a, b, i / (float)n);
            sb.Fill(new Rectangle((int)MathF.Round(p.X), (int)MathF.Round(p.Y), 1, 1), i == 0 ? Hex(0xC8963E) : paper);
        }
        float glow = 0.6f + 0.4f * MathF.Sin(t * 3.1f + seed);
        sb.Fill(new Rectangle((int)MathF.Round(b.X), (int)MathF.Round(b.Y), 1, 1), Color.Lerp(Hex(0xB3261E), Hex(0xFFB347), glow));
        sb.Draw(Gfx.Glow, new Rectangle((int)b.X - 3, (int)b.Y - 3, 7, 7), Hex(0xFF7A2E) * (0.25f * glow));
        DrawSmoke(sb, b, t, seed, 1, wind);
    }

    /// <summary>A thin ribbon of smoke curling up from a point and thinning out; the wind of walking draws it out behind.</summary>
    public static void DrawSmoke(SpriteBatch sb, Vector2 from, float t, int seed, float amount, Vector2 wind = default)
    {
        for (int i = 0; i < 9; i++)
        {
            float age = (t * 0.55f + i / 9f + seed * 0.13f) % 1f;
            float sway = MathF.Sin(age * 7 + t * 1.3f + i) * (1 + age * 4);
            var p = from + new Vector2(sway + age * 3, -1 - age * 20) + wind * age;
            float a = (1 - age) * 0.5f * amount * Math.Min(1, age * 8);
            int size = age > 0.55f ? 2 : 1;
            sb.Fill(new Rectangle((int)MathF.Round(p.X), (int)MathF.Round(p.Y), size, size), Hex(0xD8D8DC) * a);
        }
    }

    /// <summary>A breath of smoke blown out: a soft cloud drifting off and spreading.</summary>
    public static void DrawExhale(SpriteBatch sb, Vector2 mouth, int dir, float age, Vector2 wind = default)
    {
        if (age is < 0 or > 1.6f) return;
        float side = dir == 2 ? -1 : 1;
        for (int i = 0; i < 6; i++)
        {
            float k = age + i * 0.05f;
            var p = mouth + new Vector2((dir >= 2 ? side : (i % 2 == 0 ? -0.4f : 0.4f)) * (4 + k * 14) + MathF.Sin(k * 5 + i) * 2, -k * 10 - i) + wind * k;
            float a = Math.Clamp(1 - age / 1.6f, 0, 1) * 0.45f;
            sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 3 - (int)(k * 4), (int)p.Y - 3 - (int)(k * 3), 6 + (int)(k * 8), 6 + (int)(k * 6)), Hex(0xE4E4EA) * a);
        }
    }
}
