using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A heart won, or a clover leaf from those who are friends and nothing else: a strip of parchment comes down from the top of the screen with the friend's face in a little frame,
/// what the farmer is to them now, the new one beating in its row, and what the friendship brings from now on.
/// </summary>
public sealed class HeartToast
{
    const float In = 0.4f, Out = 0.35f;
    Villager? _who;
    LiveFace? _face;
    int _hearts;
    float _t, _for;
    string _stage = "";
    bool _newStage;
    string? _brings;

    public bool Busy => _who != null;

    public void Show(Villager who, int hearts, LiveFace face)
    {
        (_who, _hearts, _face, _t) = (who, hearts, face, 0);
        _stage = Bonds.StageAt(who, hearts);
        _newStage = hearts % 2 == 0;
        var favour = Bonds.FavoursOf(who).FirstOrDefault(f => f.Hearts == hearts);
        _brings = favour != null ? favour.Text
            : Bonds.Of(who)?.Scenes.FirstOrDefault(c => c.Hearts == hearts && !who.Bond.Scenes.Contains(c.Id)) != null ? $"{who.Name} would like a word with you."
            : null;
        _for = _brings != null ? 5.6f : 3.8f;
        face.React(Mood.Happy, 2.5f);
    }

    /// <summary>Takes the banner down at once.</summary>
    public void Drop() => _who = null;

    public void Update(float dt)
    {
        if (_who == null) return;
        _t += dt;
        _face!.Update(dt);
        if (_t > _for) _who = null;
    }

    public void Draw(SpriteBatch sb, int top, float time)
    {
        if (_who is not { } who || _face is not { } face) return;
        var f = Gfx.Font;
        const int faceW = Sprites.BustW + 2, faceH = 46;
        int px = Lettering.Knows(who.Name) ? 14 : 0;
        int nameW = px > 0 ? Lettering.Measure(who.Name, px) : f.Measure(who.Name) * 2;
        int textW = Math.Max(160, Math.Max(nameW + RowW + 14, f.Measure($"You're now: {_stage}") + 6));
        var brings = _brings != null ? f.Wrap(_brings, textW) : new List<string>();
        int w = faceW + 30 + textW, h = Math.Max(faceH + 12, 40 + brings.Count * 10 + (brings.Count > 0 ? 5 : 0));
        float k = _t < In ? _t / In : _t > _for - Out ? (_for - _t) / Out : 1;
        k = Math.Clamp(k, 0, 1);
        k = 1 - (1 - k) * (1 - k) * (1 - k);
        var box = new Rectangle(HighmeadowGame.ViewW / 2 - w / 2, top - (int)MathF.Round((1 - k) * (h + top + 8)), w, h);

        Parchment(sb, box);
        var frame = new Rectangle(box.X + 7, box.Y + (box.Height - faceH) / 2, faceW, faceH);
        FaceIn(sb, frame, face);

        int x = frame.Right + 9, line = box.Y + 21;
        if (px > 0) Lettering.Draw(sb, who.Name, new Vector2(x, line), px, Lettering.Brown);
        else f.Draw(sb, who.Name, new Vector2(x, line - 14), Gfx.TextDark, 2);

        // The ten hearts; the new one springs up out of its place, and beats.
        int hx = box.Right - 11 - RowW, hy = box.Y + 11;
        float pop = Math.Clamp((_t - In - 0.1f) / 0.35f, 0, 1);
        bool love = Bonds.CanLove(who);
        DrawRow(sb, hx, hy, _hearts - 1, love);
        if (pop > 0) DrawMark(sb, love, hx + (_hearts - 1) * RowPitch + 3.5f, hy + 3, pop < 1 ? 0.8f + MathF.Sin(pop * MathF.PI) * 1.2f : 0.8f + 0.2f * MathF.Max(0, MathF.Sin(_t * 6)));
        if (pop is > 0 and < 1)
        {
            // Sparks off it.
            var at = new Vector2(hx + (_hearts - 1) * RowPitch + 3.5f, hy + 3);
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.Tau / 6 + 0.3f, r = 4 + pop * 11;
                sb.Fill(new Rectangle((int)(at.X + MathF.Cos(a) * r), (int)(at.Y + MathF.Sin(a) * r), 1, 1), (love ? Hex(0xE8503C) : Hex(0x5DAE3E)) * (1 - pop));
            }
        }

        string stage = _newStage ? $"You're now: {_stage}" : _stage;
        f.Draw(sb, stage, new Vector2(x, box.Y + 27), _newStage ? love ? Hex(0xB23A28) : Hex(0x3A7A2C) : Gfx.TextMid);
        if (brings.Count > 0)
        {
            Ui.Rule(sb, x, box.Y + 38, box.Right - 11 - x);
            for (int i = 0; i < brings.Count; i++) f.Draw(sb, brings[i], new Vector2(x, box.Y + 42 + i * 10), Gfx.TextDark);
        }
    }

    /// <summary>The strip of parchment, a little torn at both ends.</summary>
    public static void Parchment(SpriteBatch sb, Rectangle box)
    {
        sb.Fill(new Rectangle(box.X + 2, box.Y + 3, box.Width, box.Height), Color.Black * 0.25f);
        sb.Fill(box, Hex(0x5A3A20));
        sb.Fill(new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2), Hex(0xF4E4C1));
        sb.Fill(new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, 1), Hex(0xFFF8E4));
        sb.Fill(new Rectangle(box.X + 1, box.Bottom - 2, box.Width - 2, 1), Hex(0xD8BE8A));
        for (int y = 0; y < box.Height; y += 3)
        {
            int bite = (y * 7 + 3) % 5 == 0 ? 2 : (y * 5) % 3 == 0 ? 1 : 0;
            if (bite == 0) continue;
            sb.Fill(new Rectangle(box.X, box.Y + y, bite, 2), Hex(0x5A3A20) * 0.9f);
            sb.Fill(new Rectangle(box.Right - bite, box.Y + y, bite, 2), Hex(0x5A3A20) * 0.9f);
        }
        sb.Border(new Rectangle(box.X + 3, box.Y + 3, box.Width - 6, box.Height - 6), Hex(0xC9A86C) * 0.7f);
    }

    /// <summary>A face in a little gilt frame, down to the collar.</summary>
    public static void FaceIn(SpriteBatch sb, Rectangle frame, LiveFace face, int zoom = 1)
    {
        sb.Fill(new Rectangle(frame.X - 1, frame.Y - 1, frame.Width + 2, frame.Height + 2), Hex(0x4A2E1A));
        sb.Fill(frame, Hex(0xD9A441));
        Scroller.BeginClip(sb, new Rectangle(frame.X + 1, frame.Y + 1, frame.Width - 2, frame.Height - 2));
        face.Draw(sb, frame.X + 1, frame.Y + 1, zoom);
        Scroller.EndClip(sb);
    }

    public const int RowPitch = 8, RowW = 10 * RowPitch - 1;

    /// <summary>The ten hearts of a friendship in a row, this many of them won; or ten clover leaves.</summary>
    public static void DrawRow(SpriteBatch sb, int x, int y, int hearts, bool love, float a = 1)
    {
        for (int i = 0; i < 10; i++)
        {
            bool full = i < hearts;
            int hx = x + i * RowPitch;
            void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(hx + px, y + py, w, h), Hex(c) * a);
            if (!love)
            {
                // Four leaves round a middle, and a stalk.
                SmallLeaf(sb, hx, y, full ? 0x4FA334u : 0xD9C698u, full ? 0x23561Cu : 0xBCA47Cu, full ? 0xA9DE78u : 0xE6D7AEu, a);
                continue;
            }
            uint line = full ? 0x7A1A16u : 0xB59C74u, fill = full ? 0xD9402Fu : 0xE2D0A4u;
            P(1, 0, 2, 1, line); P(4, 0, 2, 1, line); P(0, 1, 7, 3, line); P(1, 4, 5, 1, line); P(2, 5, 3, 1, line); P(3, 6, 1, 1, line);
            P(1, 1, 2, 3, fill); P(4, 1, 2, 3, fill); P(3, 2, 1, 4, fill); P(2, 4, 3, 1, fill);
            if (full) P(1, 1, 1, 1, 0xFFB09A);
        }
    }

    /// <summary>A clover leaf seven pixels wide and eight high.</summary>
    public static void SmallLeaf(SpriteBatch sb, int x, int y, uint leaf, uint vein, uint shine, float a = 1)
    {
        void P(int px, int py, int w, int h, uint c) => sb.Fill(new Rectangle(x + px, y + py, w, h), Hex(c) * a);
        P(1, 0, 2, 3, leaf); P(0, 1, 3, 2, leaf); P(4, 0, 2, 3, leaf); P(4, 1, 3, 2, leaf);
        P(0, 4, 3, 2, leaf); P(1, 4, 2, 3, leaf); P(4, 4, 3, 2, leaf); P(4, 4, 2, 3, leaf);
        P(3, 2, 1, 5, vein); P(2, 3, 3, 1, vein); P(4, 7, 1, 1, vein);
        P(1, 1, 1, 1, shine); P(5, 1, 1, 1, shine);
    }

    /// <summary>What a friendship is counted in: a heart about nine pixels wide round a middle, or a clover leaf.</summary>
    public static void DrawMark(SpriteBatch sb, bool love, float cx, float cy, float scale = 1, float alpha = 1)
    {
        if (love) DrawHeart(sb, cx, cy, 2, scale, alpha);
        else sb.Draw(Sprites.CloverSign, new Vector2(MathF.Round(cx), MathF.Round(cy)), null, Color.White * alpha, 0, new Vector2(5.5f, 5.5f), scale, SpriteEffects.None, 0);
    }

    /// <summary>A heart nine pixels wide round a middle: empty, half or full.</summary>
    public static void DrawHeart(SpriteBatch sb, float cx, float cy, int halves, float scale = 1, float alpha = 1)
    {
        // Row by row: where the outline and the inside begin and end.
        ReadOnlySpan<(int A, int B)> rows = stackalloc (int, int)[] { (1, 3), (0, 4), (0, 4), (0, 4), (1, 4), (2, 4), (3, 4), (4, 4) };
        float u = scale;
        void P(float x, float y, float w, float h, uint c)
        {
            // From edge to edge, so that no gaps open between its pixels at any size.
            static int At(float v) => (int)MathF.Floor(v + 0.5f);
            int x0 = At(cx + (x - 4.5f) * u), x1 = At(cx + (x + w - 4.5f) * u);
            int y0 = At(cy + (y - 4) * u), y1 = At(cy + (y + h - 4) * u);
            if (x1 > x0 && y1 > y0) sb.Fill(new Rectangle(x0, y0, x1 - x0, y1 - y0), Hex(c) * alpha);
        }
        for (int y = 0; y < rows.Length; y++)
        {
            var (a, b) = rows[y];
            for (int side = 0; side < 2; side++)
            {
                bool full = halves > side;
                for (int i = a; i <= b; i++)
                {
                    int x = side == 0 ? i : 8 - i;
                    if (side == 1 && i == 4) continue;
                    bool edge = i == a || y == 0 || y >= 5 && i == a || y == rows.Length - 1 || y == 1 && i == 4;
                    P(x, y, 1, 1, edge ? full ? 0x7A1A16u : 0x9C8260u : full ? y < 3 ? 0xE8503Cu : 0xC8342Au : 0xDCC898u);
                }
            }
        }
        if (halves > 0) P(1, 2, 1, 1, 0xFFB8A0);
    }

    /// <summary>One half of a heart, split down the middle in a zigzag, round where the middle of the whole one would be.</summary>
    public static void DrawHalf(SpriteBatch sb, float cx, float cy, bool left, float scale = 1, float alpha = 1, bool torn = true)
    {
        ReadOnlySpan<(int A, int B)> rows = stackalloc (int, int)[] { (1, 3), (0, 4), (0, 4), (0, 4), (1, 4), (2, 4), (3, 4), (4, 4) };
        static int At(float v) => (int)MathF.Floor(v + 0.5f);
        for (int y = 0; y < rows.Length; y++)
        {
            var (a, b) = rows[y];
            // (The middle column goes to one half or the other, row by row.)
            bool mine = y % 2 == 0 == left;
            for (int i = a; i <= b; i++)
            {
                if (i == 4 && !(y > 0 && mine)) continue;
                int x = left ? i : 8 - i;
                bool edge = i == a || y == 0 || y == rows.Length - 1 || y == 1 && i == 4 || torn && (i == 4 || i == 3 && !mine);
                uint c = edge ? 0x7A1A16u : y < 3 ? 0xE8503Cu : 0xC8342Au;
                int x0 = At(cx + (x - 4.5f) * scale), x1 = At(cx + (x - 3.5f) * scale), y0 = At(cy + (y - 4) * scale), y1 = At(cy + (y - 3) * scale);
                if (x1 > x0 && y1 > y0) sb.Fill(new Rectangle(x0, y0, x1 - x0, y1 - y0), Hex(c) * alpha);
            }
        }
    }
}
