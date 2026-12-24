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
    public enum Act { None, Interact, Bag, Craft, Build, Clothes, Sit, Wave, Menu, Item, Emotes, Emote,
        Quests, LevelUps, Journey, People, Friends, Chat, Songs, SetTorch, DropOne, DropAll, Tips, Mic, Cheats, Powers, Calendar, Horse, Animals }

    static readonly (Act Act, string Name)[] Ring =
    {
        (Act.Interact, "Interact"), (Act.Bag, "Backpack"), (Act.Craft, "Craft"), (Act.Build, "Build"),
        (Act.Clothes, "Clothes"), (Act.Sit, "Sit down"), (Act.Emotes, "Emotes"), (Act.Menu, "Menu"),
    };

    // The wheel of pages, for a controller: the pages in the middle, and small things to do round them.
    static readonly (Act Act, string Name)[] PageRing =
    {
        (Act.Quests, "Quests"), (Act.LevelUps, "Level-up tree"), (Act.Journey, "Journey book"), (Act.Calendar, "Calendar"),
        (Act.Songs, "Songs"), (Act.Chat, "Chat"), (Act.Friends, "Friends"), (Act.People, "People"),
    };
    readonly List<(Act Act, string Name)> _more = new();

    /// <summary>The wheel of pages is up, not the one of things to do.</summary>
    public bool OnPages { get; private set; }

    /// <summary>It stays open until something's chosen: a controller opened it, and its sticks turn it.</summary>
    bool _stays;

    const float Inner = 40, Outer = 76, OpenTime = 0.16f;
    Vector2 _center;
    float _t;
    int _hover = -1;      // 0-7 the inner ring, 8-15 the outer one
    bool _sitting;
    float _swing;

    /// <summary>Showing the emotes (inner and outer ring) instead of the actions; a click picks one.</summary>
    bool _emotes;
    readonly List<string> _favs = new();

    /// <summary>For screenshots: stays open with this choice lit, whatever the mouse does.</summary>
    public int? Pinned;

    static int ViewW => HighmeadowGame.ViewW;
    static int ViewH => HighmeadowGame.ViewH;

    public void Open(Vector2 at, IEnumerable<string> favourites, bool sitting, bool stays = false)
    {
        (OnPages, _stays) = (false, stays);
        float m = Outer + WheelPad;
        _center = new Vector2(Math.Clamp(at.X, m, Math.Max(m, ViewW - m)), Math.Clamp(at.Y, m, Math.Max(m, ViewH - m - 24)));
        _t = 0;
        _hover = -1;
        _emotes = false;
        _sitting = sitting;
        _favs.Clear();
        _favs.AddRange(favourites);
    }

    /// <summary>All the pages of the game, and what else has no button of its own.</summary>
    public void OpenPages(Vector2 at, bool mic, bool muted, bool cheats, bool tips, string? horse = null, bool animals = false)
    {
        Open(at, Array.Empty<string>(), sitting: false, stays: true);
        OnPages = true;
        _more.Clear();
        _more.Add((Act.Powers, "Superpowers"));
        if (horse != null) _more.Add((Act.Horse, horse));
        _more.Add((Act.SetTorch, "Set a torch down"));
        _more.Add((Act.DropOne, "Drop one"));
        _more.Add((Act.DropAll, "Drop them all"));
        _more.Add((Act.Tips, tips ? "Hide the tips" : "Show the tips"));
        if (mic) _more.Add((Act.Mic, muted ? "Microphone on" : "Microphone off"));
        if (cheats) _more.Add((Act.Cheats, "Cheats"));
        if (animals && _more.Count < 8) _more.Add((Act.Animals, "Your animals"));
    }

    int OuterCount => _emotes ? 8 : OnPages ? _more.Count : _favs.Count;

    /// <summary>A controller's sticks point at the rings, the left one at the inner and the right one at the outer; the cross goes from one to the next.</summary>
    void Turn(Input input)
    {
        static float Way(Vector2 v) => (MathHelper.ToDegrees(MathF.Atan2(v.X, -v.Y)) + 360) % 360;
        var (l, r) = (input.LeftStick, input.RightStick);
        if (l.Length() > 0.5f) _hover = (int)MathF.Round(Way(l) / 45) % 8;
        else if (r.Length() > 0.5f && OuterCount > 0)
        {
            // The nearest one there is.
            float way = Way(r), best = float.MaxValue;
            for (int i = 0; i < OuterCount; i++)
            {
                float off = MathF.Abs(i * 45f + 22.5f - way);
                off = Math.Min(off, 360 - off);
                if (off < best) (best, _hover) = (off, 8 + i);
            }
        }
        int step = (input.PadPressed(Pb.Right) ? 1 : 0) - (input.PadPressed(Pb.Left) ? 1 : 0);
        if (step != 0)
        {
            bool outer = _hover >= 8;
            int n = outer ? OuterCount : 8, at = _hover < 0 ? step > 0 ? -1 : 0 : outer ? _hover - 8 : _hover;
            _hover = (at + step + n) % n + (outer ? 8 : 0);
        }
        if (input.PadPressed(Pb.Up) || input.PadPressed(Pb.Down))
            _hover = _hover < 0 ? 0 : _hover >= 8 ? _hover - 8 : OuterCount > 0 ? 8 + Math.Min(_hover, OuterCount - 1) : _hover;
    }

    const float WheelPad = 19;

    public ActionWheel() => WheelBoard.Warm();

    /// <summary>The compass needle in the middle: where it points, and how fast it's turning.</summary>
    float _needle, _spin;

    void SwingNeedle(float dt, float time)
    {
        float to = _hover < 0 ? 4 * MathF.Sin(time * 1.3f) : _hover < 8 ? _hover * 45 : (_hover - 8) * 45 + 22.5f;
        float off = MathHelper.WrapAngle(MathHelper.ToRadians(to - _needle)) * 180 / MathF.PI;
        dt = Math.Min(dt, 1 / 30f);
        _spin += (off * 260 - _spin * 17) * dt;
        _needle = (_needle + _spin * dt) % 360;
    }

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
        _swing += dt;
        SwingNeedle(dt, _swing);
        if (Pinned is { } pin)
        {
            _hover = pin;
            return null;
        }
        int before = _hover;
        if (_stays && Pads.InUse) Turn(input);
        else if (input.MouseInView)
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
                    for (int i = 0; i < OuterCount; i++)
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
        bool choose = _stays ? input.LeftPressed || input.Confirm : !input.RightDown || input.LeftPressed || input.Confirm;
        if (!choose) return null;
        if (_hover < 0) return (Act.None, null);
        if (OnPages) return (_hover < 8 ? PageRing[_hover].Act : _more[_hover - 8].Act, null);
        return _hover < 8 ? (Ring[_hover].Act, null) : (Act.Item, _favs[_hover - 8]);
    }

    public void Draw(SpriteBatch sb, GameState s, float time)
    {
        float k = 1 - MathF.Pow(1 - _t, 3);       // eased opening
        float spread = k * (1 + 0.12f * MathF.Sin(k * MathF.PI)); // a little overshoot
        sb.Fill(new Rectangle(0, 0, ViewW, ViewH), Color.Black * (0.28f * k));
        WheelBoard.Draw(sb, _center, spread, Math.Min(1, k * 1.6f), OuterCount > 0);
        if (k > 0.5f) WheelBoard.Needle(sb, _center, _needle, (k - 0.5f) * 2);

        if (_emotes)
        {
            DrawEmotes(sb, k, spread);
            return;
        }
        if (OnPages)
        {
            for (int i = _more.Count - 1; i >= 0; i--) DrawAct(sb, _center + OuterSpot(i) * spread, _more[i].Act, _hover == 8 + i, k);
            for (int i = 0; i < 8; i++) DrawAct(sb, _center + InnerSpot(i) * spread, PageRing[i].Act, _hover == i, k);
            DrawName(sb, _hover < 0 ? "All the pages" : _hover < 8 ? PageRing[_hover].Name : _more[_hover - 8].Name, k);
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
            DrawAct(sb, _center + InnerSpot(i) * spread, Ring[i].Act, _hover == i, k);
        }

        string label = _hover switch
        {
            < 0 => "Choose",
            < 8 => Ring[_hover].Act == Act.Sit && _sitting ? "Stand up" : Ring[_hover].Name,
            _ => ItemName(s, _favs[_hover - 8]),
        };
        var f = Gfx.Font;
        var box = DrawName(sb, label, k);

        if (_favs.Count == 0 && k > 0.9f && !_stays)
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
        DrawName(sb, _hover >= 0 && _hover < Emotes.Wheel.Length ? Emotes.Wheel[_hover].Name : "Pick an emote", k);
    }

    /// <summary>One button of the wheel with its picture.</summary>
    static void DrawAct(SpriteBatch sb, Vector2 p, Act act, bool lit, float k)
    {
        DrawDisc(sb, p, lit, k);
        int size = Sprites.WheelIconSize, half = size / 2;
        var (sheet, at) = act switch
        {
            Act.Emotes => (Sprites.EmoteIcons, 16),
            <= Act.Menu => (Sprites.WheelIcons, (int)act - 1),
            _ => (Sprites.WheelIcons, 8 + (int)act - (int)Act.Quests),
        };
        sb.Draw(sheet, new Vector2(MathF.Round(p.X - half), MathF.Round(p.Y - half - (lit ? 1 : 0))), new Rectangle(at * size, 0, size, size), Color.White * k);
    }

    /// <summary>The name of what's chosen, on a board hung over the foot of the wheel; for a controller, what turns it, too.</summary>
    Rectangle DrawName(SpriteBatch sb, string label, float k)
    {
        var f = Gfx.Font;
        int w = Math.Max(56, f.Measure(label) + 18);
        var box = new Rectangle((int)_center.X - w / 2, (int)_center.Y + (OuterCount > 0 ? WheelBoard.OuterR - 8 : WheelBoard.InnerR - 5), w, 15);
        Ui.Plank(sb, box, k);
        f.DrawCentered(sb, label, new Vector2(_center.X, box.Y + 4), Hex(0xFFF3D6) * k);
        if (_stays && k > 0.9f)
        {
            var hints = new List<(string, string)> { ("WASD", "inner ring") };
            if (OuterCount > 0) hints.Add(("Aim", "outer ring"));
            hints.Add(("Enter", "choose"));
            hints.Add(("Esc", "close"));
            int all = hints.Sum(h => Gfx.KeyCapWidth(h.Item1) + 3 + f.Measure(h.Item2) + 8) - 8;
            Ui.Hints(sb, Math.Clamp((int)_center.X + all / 2, all + 8, ViewW - 8), Math.Min(box.Bottom + 5, ViewH - 13), hints.ToArray());
        }
        return box;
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
