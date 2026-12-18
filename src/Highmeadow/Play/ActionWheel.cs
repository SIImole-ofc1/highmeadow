using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The action wheel, opened by holding the right mouse button. The inner ring has things to do:
/// interact, open the bag, craft, build, change clothes, sit, wave, or open the menu. The outer
/// ring holds the items starred in the backpack, to put one in your hands quickly.
/// Let go of the button over a choice to pick it.
/// </summary>
public sealed class ActionWheel
{
    public enum Act { None, Interact, Bag, Craft, Build, Clothes, Sit, Wave, Menu, Item, Emotes, Emote }

    static readonly (Act Act, string Name)[] Ring =
    {
        (Act.Interact, "Interact"), (Act.Bag, "Backpack"), (Act.Craft, "Craft"), (Act.Build, "Build"),
        (Act.Clothes, "Clothes"), (Act.Sit, "Sit down"), (Act.Emotes, "Emotes"), (Act.Menu, "Menu"),
    };

    const float Inner = 40, Outer = 76, OpenTime = 0.16f;
    Vector2 _center;
    float _t;
    int _hover = -1;      // 0-7 the inner ring, 8-15 the outer one
    bool _sitting;

    /// <summary>Showing the emotes (inner and outer ring) instead of the actions; a click picks one.</summary>
    bool _emotes;
    readonly List<string> _favs = new();

    /// <summary>For screenshots: stays open with this choice lit, whatever the mouse does.</summary>
    public int? Pinned;

    static int ViewW => HighmeadowGame.ViewW;
    static int ViewH => HighmeadowGame.ViewH;

    public void Open(Vector2 at, IEnumerable<string> favourites, bool sitting)
    {
        float m = Outer + WheelPad;
        _center = new Vector2(Math.Clamp(at.X, m, Math.Max(m, ViewW - m)), Math.Clamp(at.Y, m, Math.Max(m, ViewH - m - 24)));
        _t = 0;
        _hover = -1;
        _emotes = false;
        _sitting = sitting;
        _favs.Clear();
        _favs.AddRange(favourites);
    }

    const float WheelPad = 16;

    /// <summary>Turns the open wheel into the emote wheel, in place.</summary>
    public void OpenEmotes()
    {
        _emotes = true;
        _t = 0;
        _hover = -1;
    }

    /// <summary>The emote picked last, after an <see cref="Act.Emote"/>.</summary>
    public Emote Picked { get; private set; }

    static Vector2 InnerSpot(int i) => Dir(i * 45f) * Inner;
    static Vector2 OuterSpot(int i) => Dir(i * 45f + 22.5f) * Outer;

    /// <summary>A direction on the wheel, with 0 straight up and turning clockwise.</summary>
    static Vector2 Dir(float deg)
    {
        float r = MathHelper.ToRadians(deg - 90);
        return new Vector2(MathF.Cos(r), MathF.Sin(r));
    }

    /// <summary>
    /// Returns the choice once one is made: an action, an item from the outer ring,
    /// or None if the wheel was closed without choosing. Null while it stays open.
    /// </summary>
    public (Act Act, string? Item)? Update(float dt, Input input, Action<string, float> sound)
    {
        _t = Math.Min(1, _t + dt / OpenTime);
        if (Pinned is { } pin)
        {
            _hover = pin;
            return null;
        }
        int before = _hover;
        if (input.MouseInView)
        {
            var d = input.Mouse.ToVector2() - _center;
            float len = d.Length();
            _hover = -1;
            if (len > 16)
            {
                // The nearest button to the pointer, inner or outer.
                float best = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    float di = Vector2.Distance(d, InnerSpot(i));
                    if (di < best && len < (Inner + Outer) / 2 + 4) { best = di; _hover = i; }
                }
                if (len >= (Inner + Outer) / 2 + 4)
                    for (int i = 0; i < (_emotes ? 8 : _favs.Count); i++)
                    {
                        float di = Vector2.Distance(d, OuterSpot(i));
                        if (di < best) { best = di; _hover = 8 + i; }
                    }
            }
        }
        if (_hover != before && _hover >= 0) sound("blip", 0.5f);

        if (input.Cancel) return (Act.None, null);
        if (_emotes)
        {
            // The button that opened the wheel is up by now: a click picks.
            if (!(input.LeftPressed || input.RightPressed || input.Confirm)) return null;
            if (_hover < 0) return (Act.None, null);
            Picked = Emotes.Wheel[Math.Clamp(_hover, 0, Emotes.Wheel.Length - 1)].Id;
            return (Act.Emote, null);
        }
        bool choose = !input.RightDown || input.LeftPressed || input.Confirm;
        if (!choose) return null;
        if (_hover < 0) return (Act.None, null);
        return _hover < 8 ? (Ring[_hover].Act, null) : (Act.Item, _favs[_hover - 8]);
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        float k = 1 - MathF.Pow(1 - _t, 3);       // eased opening
        float spread = k * (1 + 0.12f * MathF.Sin(k * MathF.PI)); // a little overshoot
        sb.Fill(new Rectangle(0, 0, ViewW, ViewH), Color.Black * (0.28f * k));
        sb.Draw(Gfx.Glow, new Rectangle((int)(_center.X - 110), (int)(_center.Y - 110), 220, 220), Color.Black * (0.35f * k));

        if (_emotes)
        {
            DrawEmotes(sb, k, spread);
            return;
        }
        // The outer ring first, so the inner buttons sit on top.
        for (int i = 0; i < _favs.Count; i++)
        {
            var p = _center + OuterSpot(i) * spread;
            bool lit = _hover == 8 + i;
            DrawDisc(sb, p, lit, k);
            bool have = s.Inventory.Count(_favs[i]) > 0;
            sb.Draw(Sprites.Icon(_favs[i]), new Vector2(MathF.Round(p.X - 8), MathF.Round(p.Y - 8 - (lit ? 1 : 0))), Color.White * (k * (have ? 1 : 0.35f)));
        }
        for (int i = 0; i < 8; i++)
        {
            var p = _center + InnerSpot(i) * spread;
            bool lit = _hover == i;
            DrawDisc(sb, p, lit, k);
            var src = new Rectangle(i * Sprites.WheelIconSize, 0, Sprites.WheelIconSize, Sprites.WheelIconSize);
            int half = Sprites.WheelIconSize / 2;
            var sheet = Sprites.WheelIcons;
            if (Ring[i].Act == Act.Emotes) { sheet = Sprites.EmoteIcons; src.X = 16 * Sprites.WheelIconSize; }
            sb.Draw(sheet, new Vector2(MathF.Round(p.X - half), MathF.Round(p.Y - half - (lit ? 1 : 0))), src, Color.White * k);
        }

        // A small hub in the middle, and the name of what's under the pointer just below the wheel.
        sb.Fill(new Rectangle((int)_center.X - 1, (int)_center.Y - 1, 3, 3), Hex(0xFFF3D6) * (0.8f * k));
        string label = _hover switch
        {
            < 0 => "Choose",
            < 8 => Ring[_hover].Act == Act.Sit && _sitting ? "Stand up" : Ring[_hover].Name,
            _ => ItemName(s, _favs[_hover - 8]),
        };
        var f = Gfx.Font;
        int w = f.Measure(label) + 10;
        var box = new Rectangle((int)_center.X - w / 2, (int)(_center.Y + Outer + 12), w, 14);
        sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x2B1D14) * (0.85f * k));
        sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x2B1D14) * (0.85f * k));
        f.DrawCentered(sb, label, new Vector2(_center.X, box.Y + 3), Hex(0xFFF3D6) * k);

        if (_favs.Count == 0 && k > 0.9f)
        {
            const string hint = "Star items in your backpack with F to keep them here";
            f.DrawOutlined(sb, hint, new Vector2(_center.X - f.Measure(hint) / 2f, box.Bottom + 4), Hex(0xFFF3D6), Hex(0x2B1D14));
        }
    }

    void DrawEmotes(SpriteBatch sb, float k, float spread)
    {
        int size = Sprites.WheelIconSize, half = size / 2;
        for (int i = 0; i < Emotes.Wheel.Length; i++)
        {
            var p = _center + (i < 8 ? InnerSpot(i) : OuterSpot(i - 8)) * spread;
            bool lit = _hover == i;
            DrawDisc(sb, p, lit, k);
            sb.Draw(Sprites.EmoteIcons, new Vector2(MathF.Round(p.X - half), MathF.Round(p.Y - half - (lit ? 1 : 0))),
                new Rectangle(i * size, 0, size, size), Color.White * k);
        }
        sb.Fill(new Rectangle((int)_center.X - 1, (int)_center.Y - 1, 3, 3), Hex(0xFFF3D6) * (0.8f * k));
        string label = _hover >= 0 && _hover < Emotes.Wheel.Length ? Emotes.Wheel[_hover].Name : "Pick an emote";
        var f = Gfx.Font;
        int w = f.Measure(label) + 10;
        var box = new Rectangle((int)_center.X - w / 2, (int)(_center.Y + Outer + 12), w, 14);
        sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x2B1D14) * (0.85f * k));
        sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x2B1D14) * (0.85f * k));
        f.DrawCentered(sb, label, new Vector2(_center.X, box.Y + 3), Hex(0xFFF3D6) * k);
    }

    static string ItemName(GameState s, string id)
    {
        string name = ItemDb.Get(id).Name;
        int n = s.Inventory.Count(id);
        return n > 0 ? $"{name} ({n})" : $"{name} (none)";
    }

    static void DrawDisc(SpriteBatch sb, Vector2 p, bool lit, float alpha)
    {
        int size = Sprites.WheelDiscSize;
        var src = new Rectangle(lit ? size : 0, 0, size, size);
        sb.Draw(Sprites.WheelDisc, new Vector2(MathF.Round(p.X - size / 2f), MathF.Round(p.Y - size / 2f - (lit ? 1 : 0))), src, Color.White * alpha);
    }
}
