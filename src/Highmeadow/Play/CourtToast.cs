using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// News of the heart, on the same parchment as a heart won: something was done that matters to her, the two are going
/// out together, it has come out that there were two of them, they've parted, or it's all right again.
/// </summary>
public sealed class CourtToast
{
    public enum News { Step, Together, Broken, Parted, Mended }

    sealed record Item(News What, string Title, string Text, LiveFace Left, LiveFace? Right, int Have, int Of);

    const float In = 0.42f, Out = 0.35f;
    readonly Queue<Item> _next = new();
    Item? _now;
    float _t, _for;

    public bool Busy => _now != null;
    public bool Waiting => _next.Count > 0;
    /// <summary>What's up just now (for the test bot), and the sound that goes with whatever has just come up.</summary>
    public News? Shown => _now?.What;
    public string? Sound { get; private set; }

    public void Step(Villager who, CourtStep step, LiveFace face)
    {
        int have = Courting.Count(who, step);
        // (Lamp after lamp: only the latest is worth telling.)
        if (_next.Any(i => i.What == News.Step && i.Text == step.Text)) return;
        _next.Enqueue(new Item(News.Step, have >= step.Count ? $"{who.Name} will remember that" : $"That matters to {who.Name}", step.Text, face, null, have, step.Count));
    }

    public void Together(Villager who, LiveFace farmer, LiveFace her) =>
        _next.Enqueue(new Item(News.Together, "Going out together", $"You and {who.Name} are a couple. Go for a walk, or hold her for a while: it's all under \"Us\" when you talk to her. She'll write to you, too, and some mornings she'll have been over to help.", farmer, her, 0, 0));

    public void Broken(Villager one, Villager other, LiveFace face, LiveFace face2) =>
        _next.Enqueue(new Item(News.Broken, "It has come out", $"{one.Name} and {other.Name} have talked to each other. Neither has a kind word for you now, and both will charge you more. Say sorry, bring them what they like, and help them out: it mends, in time.", face, face2, 0, 0));

    public void Parted(Villager who, LiveFace farmer, LiveFace her) =>
        _next.Enqueue(new Item(News.Parted, "Two roads", $"You and {who.Name} have parted, and without a hard word. She'll be sad for a few days, and then she'll be your friend.", farmer, her, 0, 0));

    public void Mended(Villager who, LiveFace face) =>
        _next.Enqueue(new Item(News.Mended, $"{who.Name} forgives you", "It's all right again between you, and her prices are what they used to be.", face, null, 0, 0));

    public void Clear() => (_now, _t) = (null, 0);

    /// <summary><paramref name="may"/>: nothing else is up there just now.</summary>
    public void Update(float dt, bool may)
    {
        Sound = null;
        if (_now == null)
        {
            if (!may || _next.Count == 0) return;
            _now = _next.Dequeue();
            _t = 0;
            _for = _now.What switch { News.Step => _now.Have >= _now.Of ? 4.6f : 3.2f, News.Together => 9, News.Broken => 10, _ => 6.5f };
            Sound = _now.What switch { News.Step => _now.Have >= _now.Of ? "heartup" : "select", News.Together => "heartmend", News.Broken => "heartbreak", News.Mended => "heartmend", _ => "page" };
            var mood = _now.What switch { News.Broken => Mood.Cross, News.Parted => Mood.Sad, _ => Mood.Happy };
            _now.Left.React(mood, _for);
            _now.Right?.React(mood, _for);
            return;
        }
        _t += dt;
        _now.Left.Update(dt);
        _now.Right?.Update(dt);
        if (_t > _for) _now = null;
    }

    public void Draw(SpriteBatch sb, int top, float time)
    {
        if (_now is not { } n) return;
        float k = Math.Clamp(_t < In ? _t / In : _t > _for - Out ? (_for - _t) / Out : 1, 0, 1);
        k = 1 - (1 - k) * (1 - k) * (1 - k);
        if (n.What is News.Step or News.Mended) DrawSlip(sb, n, top, k, time);
        else DrawPair(sb, n, top, k, time);
    }

    /// <summary>One face, what it's about, and how far it has come.</summary>
    void DrawSlip(SpriteBatch sb, Item n, int top, float k, float time)
    {
        var f = Gfx.Font;
        const int faceW = Sprites.BustW + 2, faceH = 46;
        bool step = n.What == News.Step;
        var lines = f.Wrap(n.Text, Math.Max(170, f.Measure(n.Title) + 6));
        int textW = Math.Max(f.Measure(n.Title), Math.Max(lines.Max(l => f.Measure(l)), step ? n.Of * 13 : 0));
        int w = faceW + 32 + textW, h = Math.Max(faceH + 12, 28 + lines.Count * 10 + (step ? 18 : 0));
        var box = new Rectangle(HighmeadowGame.ViewW / 2 - w / 2, top - (int)MathF.Round((1 - k) * (h + top + 8)), w, h);
        HeartToast.Parchment(sb, box);
        var frame = new Rectangle(box.X + 7, box.Y + (box.Height - faceH) / 2, faceW, faceH);
        HeartToast.FaceIn(sb, frame, n.Left);
        int x = frame.Right + 9, y = box.Y + 10;
        f.Draw(sb, n.Title, new Vector2(x, y), step && n.Have < n.Of ? Gfx.TextDark : Hex(0xB23A28));
        for (int i = 0; i < lines.Count; i++) f.Draw(sb, lines[i], new Vector2(x, y + 13 + i * 10), Gfx.TextMid);
        if (!step)
        {
            HeartToast.DrawHeart(sb, box.Right - 12, box.Y + 13, 2, 1 + 0.25f * MathF.Max(0, MathF.Sin(time * 5)));
            return;
        }
        // A small heart for each time it's to be done; the newest springs up out of its place.
        float pop = Math.Clamp((_t - In - 0.1f) / 0.35f, 0, 1);
        for (int i = 0; i < n.Of; i++)
        {
            bool full = i < n.Have, fresh = i == n.Have - 1;
            float s = fresh ? pop <= 0 ? 0 : pop < 1 ? 1 + MathF.Sin(pop * MathF.PI) : 1 : 1;
            var at = new Vector2(x + 5 + i * 13, y + 13 + lines.Count * 10 + 7);
            HeartToast.DrawHeart(sb, at.X, at.Y, 0);
            if (full && s > 0) HeartToast.DrawHeart(sb, at.X, at.Y, 2, s);
        }
    }

    /// <summary>Two faces, and the heart between them.</summary>
    void DrawPair(SpriteBatch sb, Item n, int top, float k, float time)
    {
        var f = Gfx.Font;
        const int faceW = Sprites.BustW * 2 + 2, faceH = 92, mid = 236;
        var lines = f.Wrap(n.Text, mid - 8);
        int w = faceW * 2 + mid + 34, h = Math.Max(faceH + 16, 72 + lines.Count * 10);
        if (w > HighmeadowGame.ViewW - 8) w = HighmeadowGame.ViewW - 8;
        int vw = HighmeadowGame.ViewW;
        var box = new Rectangle(vw / 2 - w / 2, top - (int)MathF.Round((1 - k) * (h + top + 8)), w, h);
        HeartToast.Parchment(sb, box);
        bool love = n.What == News.Together, broken = n.What == News.Broken;
        // They turn away from each other, or stand close.
        int lean = love ? (int)MathF.Round(4 * Math.Clamp((_t - 0.6f) / 0.6f, 0, 1)) : 0;
        var left = new Rectangle(box.X + 9 + lean, box.Y + (h - faceH) / 2, faceW, faceH);
        var right = new Rectangle(box.Right - 9 - faceW - lean, left.Y, faceW, faceH);
        HeartToast.FaceIn(sb, left, n.Left, 2);
        if (n.Right is { } r) HeartToast.FaceIn(sb, right, r, 2);
        if (broken)
        {
            StormCloud.Draw(sb, new Vector2(left.Center.X, left.Y + 50), 100, time);
            StormCloud.Draw(sb, new Vector2(right.Center.X, right.Y + 50), 100, time + 0.8f, 3);
        }

        int cx = box.Center.X, line = box.Y + 47;
        // The heart: it grows out of a small one and beats; or it cracks, and its halves fall apart.
        float grow = Math.Clamp((_t - In) / 0.5f, 0, 1), crack = Math.Clamp((_t - 1.1f) / 0.5f, 0, 1);
        if (broken || n.What == News.Parted)
        {
            float gap = broken ? crack * crack * 5 : crack * 3, drop = broken ? crack * 3 : 0;
            float a = n.What == News.Parted ? 1 - 0.35f * crack : 1;
            HeartToast.DrawHalf(sb, cx - gap, box.Y + 17 + drop, true, 2 * grow, a, broken && crack > 0);
            HeartToast.DrawHalf(sb, cx + gap, box.Y + 17 + drop * 1.6f, false, 2 * grow, a, broken && crack > 0);
            if (broken && crack is > 0 and < 1)
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * MathF.Tau / 8, rr = 5 + crack * 15;
                    sb.Fill(new Rectangle((int)(cx + MathF.Cos(ang) * rr), (int)(box.Y + 17 + MathF.Sin(ang) * rr), 1, 1), Hex(0xC8342A) * (1 - crack));
                }
        }
        else
        {
            float beat = 1 + 0.12f * MathF.Max(0, MathF.Sin(time * 5));
            HeartToast.DrawHeart(sb, cx, box.Y + 17, 2, (grow < 1 ? 0.6f + MathF.Sin(grow * MathF.PI * 0.75f) * 2 : 2) * beat);
            for (int i = 0; i < 6; i++)
            {
                // Little ones going up on both sides.
                float u = (_t * 0.45f + i / 6f) % 1;
                int side = i % 2 == 0 ? -1 : 1;
                if (_t > 0.9f) HeartToast.DrawHeart(sb, cx + side * (22 + i * 8 + MathF.Sin(u * 7 + i) * 2), box.Y + 26 - u * 16, 2, 0.55f, MathF.Sin(u * MathF.PI));
            }
        }
        int px = Lettering.Fit(n.Title, mid - 6, 15);
        Lettering.Middle(sb, n.Title, cx, line, px, Lettering.Brown);
        Ui.Rule(sb, cx - mid / 2 + 12, line + 7, mid - 24);
        for (int i = 0; i < lines.Count; i++) f.DrawCentered(sb, lines[i], new Vector2(cx, line + 12 + i * 10), Gfx.TextMid);
    }
}
