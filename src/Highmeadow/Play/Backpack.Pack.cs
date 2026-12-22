using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The pack itself, painted in Art/Rucksack. The closed pack swings up, its buckles click, and the flap is lifted by its
/// lower edge, up and over the top, so that what you have shows from the bottom of the pack upwards; putting it away is
/// the same the other way round. With a chest open the chest stands above the bag, and its lid is thrown back.
/// </summary>
public sealed partial class Backpack
{
    // Opening, in seconds from the key: the closed pack is up (Up), its buckles click, and the flap goes up and over.
    const float Up = 0.18f, FlapFrom = 0.16f, FlapTo = 0.56f;
    // Closing: the flap comes down over it, and the pack drops out of sight.
    const float FlapShut = 0.24f, DropFrom = 0.23f;
    const float OpenTime = 0.58f, CloseTime = 0.43f;

    sealed class Look
    {
        public readonly Print Open = Of(Rucksack.Open), Roll = Of(Rucksack.Roll), Flap = Of(Rucksack.Flap), Back = Of(Rucksack.Back);
        public readonly Print Chest = Of(Rucksack.ChestOpen), Lid = Of(Rucksack.Lid), LidBack = Of(Rucksack.LidBack);
        public readonly Print Pocket = Of(() => Rucksack.Slot(false)), Hole = Of(() => Rucksack.Slot(true)), Chosen = Of(Rucksack.Chosen);
        public readonly Print[] Photo = Enumerable.Range(0, 4).Select(i => Of(() => Rucksack.Photo(i))).ToArray();
        public readonly Print[] BigPhoto = Enumerable.Range(0, 4).Select(i => Of(() => Rucksack.Photo(i, 68, 96))).ToArray();
        public readonly Print[] Lantern = { Of(() => Rucksack.Lantern(0.5f)), Of(() => Rucksack.Lantern(1)), Of(() => Rucksack.Lantern(1.5f)) };
        static Print Of(Func<Canvas> paint) => new(paint, ahead: true);
    }

    static Look? _painted;

    /// <summary>Has the pack painted, on other threads: done as the game starts, so that it's there when it's wanted.</summary>
    public static void GetReady() => _painted ??= new Look();

    static Look Art
    {
        get
        {
            GetReady();
            return _painted!;
        }
    }

    /// <summary>
    /// The room inside the pack. On a screen that's high enough it stands a little below the middle, so that the flap
    /// and the blanket over it are to be seen as well.
    /// </summary>
    static Rectangle Box
    {
        get
        {
            const int over = Rucksack.BackH + 8, under = 28;
            int vh = HighmeadowGame.ViewH, y = Math.Max((vh - H) / 2, Math.Min((vh - over - H - under) / 2 + over, vh - H - under));
            return new Rectangle(HighmeadowGame.ViewW / 2 - W / 2, y, W, H);
        }
    }

    static float Between(float from, float to, float t) => Math.Clamp((t - from) / (to - from), 0, 1);
    static float Smooth(float k) => k * k * (3 - 2 * k);

    /// <summary>
    /// How the pack stands at this moment: how far below its place it is, how far its flap (or the chest's lid) is over,
    /// 0 shut to 1 hanging open, and how dark the world behind it is.
    /// </summary>
    (float Below, float Flap, float Dim) Pose()
    {
        float way = HighmeadowGame.ViewH - Box.Y + 46;
        if (_closeT > 0)
        {
            float t = ClosedFor, k = Between(DropFrom, CloseTime, t), shut = Between(0, FlapShut, t);
            return (k * k * way, 1 - shut * shut * (2.2f - 1.2f * shut), 1 - k);
        }
        if (_openT >= 1) return (0, 1, 1);
        float up = 1 - Between(0, Up, _sinceOpen), below = up * up * up * way;
        // It lands with a little give.
        float since = _sinceOpen - Up * 0.86f;
        if (since > 0) below += 3.2f * MathF.Sin(since * 26) * MathF.Exp(-since * 13);
        return (below, MathF.Pow(Smooth(Between(FlapFrom, FlapTo, _sinceOpen)), 1.15f), Math.Min(1, _sinceOpen / 0.2f));
    }

    /// <summary>When what's in the pack starts to show, in seconds after opening: from its foot upwards, as the flap lifts.</summary>
    const float Arrive = FlapFrom + 0.09f;

    /// <summary>
    /// A piece that turns on a hinge along its edge at hingeY, drawn row by row so that what comes towards us grows
    /// wider. It lies down from the hinge (or up from it), lifted by the angle off that; foot: its last row is at the hinge.
    /// </summary>
    static void Hinged(SpriteBatch sb, Texture2D tex, int midX, int hingeY, bool up, float angle, bool foot)
    {
        if (angle <= 0.001f)
        {
            sb.Draw(tex, new Vector2(midX - tex.Width / 2, up ? hingeY - tex.Height : hingeY), Color.White);
            return;
        }
        float cos = MathF.Cos(angle), sin = MathF.Sin(angle);
        if (cos <= 0.01f) return;
        float light = 0.72f + 0.28f * cos;
        var tint = new Color(light, light, light);
        for (int i = 0; i < 600; i++)
        {
            float d = (i + 0.5f) * Eye / (Eye * cos + (i + 0.5f) * sin);
            if (d >= tex.Height) break;
            int row = foot ? tex.Height - 1 - (int)d : (int)d, w = (int)(tex.Width * Eye / (Eye - d * sin));
            sb.Draw(tex, new Rectangle(midX - w / 2, up ? hingeY - 1 - i : hingeY + i, w, 1), new Rectangle(0, row, tex.Width, 1), tint);
        }
    }

    /// <summary>How far off we stand from what turns on its hinge, in pixels.</summary>
    const float Eye = 980;

    /// <summary>How far down (or up) from its hinge a piece this high reaches on the screen, lifted by this angle.</summary>
    static int Reach(int high, float angle) => (int)(high * MathF.Cos(angle) * Eye / (Eye - high * MathF.Sin(angle)));

    /// <summary>What's behind the pages: the pack lying open, its flap over the top with the blanket behind it, or the chest and its lid.</summary>
    void DrawPack(SpriteBatch sb, float flap)
    {
        var b = Box;
        int mid = b.X + b.Width / 2;
        float turn = flap * MathF.PI;
        if (_chest == null)
        {
            // The blanket on top is pushed up by the flap as that goes over.
            float over = flap > 0.5f ? -MathF.Cos(turn) * Rucksack.BackH : 0;
            sb.Draw(Art.Roll.Now, new Vector2(mid - Art.Roll.Now.Width / 2, MathF.Round(b.Y - Math.Max(34, over + 6))), Color.White);
        }
        if (flap > 0.5f) Hinged(sb, (_chest != null ? Art.LidBack : Art.Back).Now, mid, b.Y, up: true, MathF.PI - turn, foot: true);
        sb.Draw((_chest != null ? Art.Chest : Art.Open).Now, new Vector2(b.X - Rucksack.Side, b.Y - Rucksack.Over), Color.White);
        DrawLantern(sb);
    }

    /// <summary>What closes over the pages: the flap, or the chest's lid, with its shadow on what lies under it.</summary>
    void DrawShut(SpriteBatch sb, float flap)
    {
        if (flap >= 0.5f) return;
        var b = Box;
        var tex = (_chest != null ? Art.Lid : Art.Flap).Now;
        int hinge = b.Y - 8 + (int)(8 * flap), edge = hinge + Reach(tex.Height, flap * MathF.PI);
        int foot = _chest != null ? b.Y + Rucksack.BoardTop : Inside.Bottom;
        if (flap > 0.01f)
            for (int i = 0; i < 34; i++)
                if (edge + i < foot && edge + i > b.Y) sb.Fill(new Rectangle(Inside.X, edge + i, Inside.Width, 1), Color.Black * (0.42f * (1 - i / 34f) * (1 - i / 34f)));
        Hinged(sb, tex, b.X + b.Width / 2, hinge, up: false, flap * MathF.PI, foot: false);
    }

    /// <summary>The lantern on its strap: it swings when the pack lands, then only a little.</summary>
    void DrawLantern(SpriteBatch sb)
    {
        float since = _closeT > 0 ? 9 : Math.Max(0, _sinceOpen - Up);
        float swing = 0.05f * MathF.Sin(_time * 1.8f) + 0.5f * MathF.Exp(-since * 2.6f) * MathF.Sin(since * 9);
        float flicker = MathF.Sin(_time * 11) + MathF.Sin(_time * 17.3f) * 0.8f;
        var tex = Art.Lantern[flicker > 0.7f ? 2 : flicker < -0.8f ? 0 : 1].Now;
        sb.Draw(tex, new Vector2(Box.X - Rucksack.Side + 24.5f, Box.Y + 137 + (_chest != null ? 24 : 0)), null, Color.White, swing, new Vector2(8.5f, 1), 1, SpriteEffects.None, 0);
    }

    /// <summary>The page's name in the leather along the top, written by hand, and the gold in its purse.</summary>
    void DrawBand(SpriteBatch sb, GameState s)
    {
        var b = Box;
        string gold = s.IsCreative ? "Endless gold" : $"{s.Gold}g";
        int w = Ui.Font.Measure(gold), y = _chest != null ? b.Y + 22 : b.Y + 11, right = b.Right - (_chest != null ? 22 : 20);
        Ui.Font.DrawOutlined(sb, gold, new Vector2(right - w, y), Hex(0xFFE9A8), Hex(0x24110A));
        sb.Draw(Sprites.Coin, new Vector2(right - w - 11, y), Color.White);
        string title = _chest != null ? "Chest" : _tab switch { Tab.Bag => "Backpack", Tab.Craft => "Crafting", Tab.Decor => "Decorations", Tab.Build => "Building", _ => TabNames[(int)_tab] };
        Lettering.Draw(sb, title, new Vector2(b.X + 20, _chest != null ? b.Y + 32 : b.Y + 21), 13, Lettering.Cream);
    }

    /// <summary>The tabs, leather tags standing in the pack's mouth; the open page's is cut from the same linen as the page.</summary>
    void DrawTabs(SpriteBatch sb)
    {
        var f = Ui.Font;
        for (int t = 0; t < TabCount; t++)
        {
            var r = TabRect(t);
            bool on = (int)_tab == t, over = !on && r.Contains(In.Mouse) && In.MouseInView;
            if (over) r = new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 1);
            int foot = r.Bottom + (on ? 1 : 0);
            var line = Hex(0x170B06);
            sb.Fill(new Rectangle(r.X + 2, r.Y, r.Width - 4, 1), line);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), line);
            sb.Fill(new Rectangle(r.X, r.Y + 2, r.Width, foot - r.Y - 2), line);
            var face = on ? Hex(0xEAD9B2) : over ? LeatherLight : Leather;
            sb.Fill(new Rectangle(r.X + 2, r.Y + 1, r.Width - 4, 1), on ? Hex(0xFBF0D2) : Hex(0xC08A50));
            sb.Fill(new Rectangle(r.X + 1, r.Y + 2, r.Width - 2, foot - r.Y - 2), face);
            sb.Fill(new Rectangle(r.X + 1, r.Y + 2, 1, foot - r.Y - 2), on ? Hex(0xF6E9C8) : Hex(0xA46C3C));
            sb.Fill(new Rectangle(r.Right - 2, r.Y + 2, 1, foot - r.Y - 2), on ? Hex(0xCDB78A) : Hex(0x4A2A16));
            if (!on)
            {
                for (int x = r.X + 3; x < r.Right - 4; x += 4) sb.Fill(new Rectangle(x, r.Y + 2, 2, 1), Stitch * 0.7f);
                sb.Fill(new Rectangle(r.X + 1, r.Bottom - 4, r.Width - 2, 4), Color.Black * 0.22f);
            }
            var tint = on || over ? Color.White : new Color(0.86f, 0.82f, 0.78f);
            if (TabIcons[t] != "") sb.Draw(Sprites.Icon(TabIcons[t]), new Vector2(r.X + 3, r.Y + 2), tint);
            else HeartToast.DrawHeart(sb, r.X + 11, r.Y + 10, 2, 1);
            if (on) f.Draw(sb, TabNames[t], new Vector2(r.X + 21, r.Y + 7), Gfx.TextDark);
        }
        // The name of the one under the mouse, on a little tag above it.
        for (int t = 0; t < TabCount; t++)
        {
            var r = TabRect(t);
            if ((int)_tab == t || !r.Contains(In.Mouse) || !In.MouseInView) continue;
            int tw = f.Measure(TabNames[t]) + 8;
            var tag = new Rectangle(r.X + r.Width / 2 - tw / 2, r.Y - 13, tw, 12);
            sb.Fill(new Rectangle(tag.X + 1, tag.Y, tag.Width - 2, tag.Height), Hex(0x170B06));
            sb.Fill(new Rectangle(tag.X, tag.Y + 1, tag.Width, tag.Height - 2), Hex(0x170B06));
            sb.Fill(new Rectangle(tag.X + 1, tag.Y + 1, tag.Width - 2, tag.Height - 2), Hex(0xF4E6C6));
            f.Draw(sb, TabNames[t], new Vector2(tag.X + 4, tag.Y + 2), Gfx.TextDark);
        }
    }
}
