using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A quest's done: a letter comes up with its name on it, the gold is counted out, what else there is lies beside it,
/// and then their seal is pressed down on the corner, with how many that makes.
/// </summary>
public sealed class PayCard
{
    const float Rise = 0.32f, Counting = 0.7f, Stamp = 0.95f, StampTime = 0.16f, Rest = 1.25f, Away = 0.2f;

    readonly Quest _q;
    readonly QuestPay _pay;
    readonly string _who;
    readonly int _made;
    readonly bool _love;
    float _t, _away = -1;
    bool _stamped, _shown;
    int _coins = -1;

    public PayCard(Quest q, QuestPay pay, Villager who)
    {
        (_q, _pay, _who, _made, _love) = (q, pay, who.Name, Quests.Done(who), Bonds.CanLove(who));
    }

    /// <summary>It has been read and put away.</summary>
    public bool Over => _away >= Away;

    /// <summary>For a screenshot: all there at once.</summary>
    public void DevShow() => (_t, _stamped, _shown) = (Rest + 0.2f, true, true);

    /// <summary>A jolt goes through the picture as the seal comes down.</summary>
    public bool JustStamped { get; private set; }

    public void Update(float dt, bool press, Action<string, float> sound)
    {
        JustStamped = false;
        if (_away >= 0)
        {
            _away += dt;
            return;
        }
        if (!_shown)
        {
            _shown = true;
            sound("questdone", 0.6f);
        }
        _t += dt;
        // The coins, a few at a time.
        int coins = (int)(Math.Clamp((_t - Rise) / Counting, 0, 1) * 8);
        if (coins != _coins)
        {
            _coins = coins;
            if (coins > 0) sound("tick", 0.25f);
        }
        if (_t >= Stamp + StampTime && !_stamped)
        {
            _stamped = JustStamped = true;
            sound("seal", 0.8f);
            if (_pay.Treasure != null) sound("trophy", 0.45f);
        }
        if (!press) return;
        if (_t < Rest) _t = Math.Max(_t, Stamp);
        else
        {
            _away = 0;
            sound("page", 0.5f);
        }
    }

    static float Ease(float k) => 1 - MathF.Pow(1 - Math.Clamp(k, 0, 1), 3);

    public void Draw(SpriteBatch sb, int vw, int vh, float time)
    {
        var f = Gfx.Font;
        float k = Ease(_t / Rise), gone = _away < 0 ? 0 : Math.Clamp(_away / Away, 0, 1), a = k * (1 - gone);
        if (a <= 0) return;
        Ui.Dim(sb, 0.3f * a);

        // How big it has to be.
        const int w = 268, side = 16;
        var special = QuestPaper.Special(_pay);
        string? thing = _pay.Treasure ?? _pay.Gift?.Item;
        bool big = _pay.Treasure != null;
        string words = big ? QuestPaper.Does(thing!) : "";
        int textW = w - 2 * side - 66;
        var tells = big ? f.Wrap(words, textW) : new List<string>();
        string? title = _pay.Title;
        int thingH = big ? Math.Max(60, 26 + tells.Count * 10 + 4) : _pay.Level || _pay.Point ? 40 : 0;
        int h = 22 + 20 + 26 + thingH + (title != null ? 24 : 0) + 22;
        var r = new Rectangle(vw / 2 - w / 2, (int)(vh * 0.44f) - h / 2 + (int)((1 - k) * 34) + (int)(gone * 20), w, h);
        r.Y = Math.Max(16, r.Y);

        // Rays behind it for the big ones, turning slowly.
        if (big || _pay.Level) Rays(sb, r.Center.ToVector2(), 150 + 8 * MathF.Sin(time * 2), time, 0.32f * a);
        QuestPaper.Sheet(sb, r, a);
        if (a > 0.6f) Ui.Banner(sb, r.Center.X, r.Y - 6, _pay.Title != null ? "The last of the fifty" : "Quest done");

        int y = r.Y + 16;
        int px = Lettering.Knows(_q.Title) ? Lettering.Fit(_q.Title, w - 40, 18, 11) : 0;
        if (px > 0) Lettering.Middle(sb, _q.Title, r.Center.X, y + 15, px, Lettering.Brown, a);
        else f.DrawCentered(sb, _q.Title, new Vector2(r.Center.X, y + 6), Gfx.TextDark * a);
        y += 24;
        for (int i = 0; i < w - 40; i += 4) sb.Fill(new Rectangle(r.X + 20 + i, y, 2, 1), Hex(0xC9AE7C) * a);

        // The pay, counted out.
        float count = Ease((_t - Rise) / Counting);
        var shown = _pay with { Gold = (int)MathF.Round(_pay.Gold * count), Xp = (int)MathF.Round(_pay.Xp * count) };
        int payW = QuestPaper.Pay(null, _pay, _love, 0, 0);
        QuestPaper.Pay(sb, shown, _love, r.Center.X - payW / 2, y + 4, a);
        y += 24;

        if (big)
        {
            var plate = new Rectangle(r.X + side, y + 2, 54, 54);
            sb.Fill(plate, Hex(0xE9D3A6) * a);
            sb.Border(plate, Hex(0xB08850) * a);
            sb.Border(new Rectangle(plate.X + 2, plate.Y + 2, plate.Width - 4, plate.Height - 4), Hex(0xD8BC84) * a);
            sb.Draw(Gfx.Glow, new Rectangle(plate.X - 6, plate.Y - 6, 66, 66), Hex(0xFFE08A) * (0.45f * a));
            float pop = Ease((_t - 0.25f) / 0.35f), size = 48 * (0.6f + 0.4f * pop) + 3 * MathF.Max(0, MathF.Sin(pop * MathF.PI));
            var pic = QuestPaper.Picture(thing!);
            var at = new Vector2(plate.Center.X, plate.Center.Y - MathF.Round(MathF.Sin(time * 3)));
            float scale = size > 40 ? 3 : 2;
            sb.Draw(pic, at, null, Color.White * a, 0, new Vector2(pic.Width / 2f, pic.Height / 2f), scale, SpriteEffects.None, 0);
            int tx = plate.Right + 12;
            string name = QuestPaper.NameOf(thing!);
            if (Lettering.Knows(name)) Lettering.Draw(sb, name, new Vector2(tx, y + 13), Lettering.Fit(name, textW, 15, 10), Lettering.Blood, a);
            else f.Draw(sb, name, new Vector2(tx, y + 4), Hex(0xA8342A) * a);
            for (int i = 0; i < tells.Count; i++) f.Draw(sb, tells[i], new Vector2(tx, y + 22 + i * 10), Gfx.TextMid * a);
            y += thingH;
        }
        else if (thingH > 0)
        {
            string says = _pay.Level ? "A whole level!" : "One skill point!", under = _pay.Level ? "And its skill point with it. (K)" : "Spend it on the level-up tree. (K)";
            float beat = 1 + 0.12f * MathF.Max(0, MathF.Sin(time * 4));
            var star = Sprites.NewStar;
            int lw = Lettering.Measure(says, 16);
            foreach (int d in new[] { -1, 1 })
                sb.Draw(star, new Vector2(r.Center.X + d * (lw / 2 + 16), y + 12), null, Color.White * a, d * 0.2f * MathF.Sin(time * 2), new Vector2(4.5f, 4.5f), 2 * beat, SpriteEffects.None, 0);
            Lettering.Middle(sb, says, r.Center.X, y + 17, 16, Lettering.Blood, a);
            f.DrawCentered(sb, under, new Vector2(r.Center.X, y + 25), Gfx.TextMid * a);
            y += thingH;
        }
        if (title != null)
        {
            string called = $"They call you {title} now.";
            f.DrawCentered(sb, called, new Vector2(r.Center.X, y + 5), Hex(0xA8342A) * a);
            y += 24;
        }

        // The seal, from high up down onto the corner.
        float down = Math.Clamp((_t - Stamp) / StampTime, 0, 1);
        var seal = Sprites.Seal(_q.Folk);
        var corner = new Vector2(r.Right - 20, r.Bottom - 14);
        if (down > 0)
        {
            float big2 = 1 + (1 - down) * (1 - down) * 2.2f;
            if (down < 1) sb.Draw(Gfx.Glow, new Rectangle((int)corner.X - 22, (int)corner.Y - 14, 44, 34), Color.Black * (0.4f * down * a));
            sb.Draw(seal, corner - new Vector2(0, (1 - down) * 40), null, Color.White * (a * Math.Min(1, down * 3)), -0.12f, new Vector2(Sprites.SealSize / 2f, Sprites.SealSize / 2f), big2, SpriteEffects.None, 0);
        }
        if (_stamped)
        {
            f.Draw(sb, $"{_made} of {Quests.Each} for {_who}", new Vector2(r.X + side, r.Bottom - 15), Hex(0x8C7458) * a);
            // Crumbs of wax, flying off.
            float since = _t - Stamp - StampTime;
            if (since < 0.4f)
                for (int i = 0; i < 10; i++)
                {
                    float turn = i * MathF.Tau / 10 + 0.2f, far = 14 + since * 70;
                    sb.Fill(new Rectangle((int)(corner.X + MathF.Cos(turn) * far), (int)(corner.Y + MathF.Sin(turn) * far + since * since * 90), 2, 1), Sprites.WaxOf(_q.Folk) * (1 - since / 0.4f));
                }
        }
        if (_t > Rest && _away < 0) sb.KeyCap(new Vector2(r.Center.X - 4, r.Bottom - 6), "E");
    }

    /// <summary>Long soft rays of light, going round behind something worth having.</summary>
    static void Rays(SpriteBatch sb, Vector2 mid, float far, float time, float a)
    {
        const int n = 9;
        for (int i = 0; i < n; i++)
        {
            float turn = time * 0.16f + i * MathF.Tau / n;
            sb.Draw(Gfx.Glow, mid + new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * far * 0.55f, null, new Color(255, 214, 120, 0) * a, turn,
                new Vector2(Gfx.Glow.Width / 2f, Gfx.Glow.Height / 2f), new Vector2(far * 1.5f / Gfx.Glow.Width, 26f / Gfx.Glow.Height), SpriteEffects.None, 0);
        }
    }
}
