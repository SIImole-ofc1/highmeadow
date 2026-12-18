using Highmeadow.Core;
using Highmeadow.Core.Net;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// The chat (T or Enter while playing together; private messages to friends with @Name). Each message shows
/// the head of the farmer who said it and their name in the colour they picked; the owner's name and words are
/// gold and shine. Messages fade a few seconds after they come (5 by default), and the chat's size, width,
/// lines, fading, backing and heads are all set in Settings → Online. It's drawn at full resolution, so every
/// size stays crisp.
/// </summary>
public sealed partial class PlayScene
{
    const int MaxChat = 80;
    const float ChatFade = 0.8f, ChatSlide = 0.22f;

    /// <summary>The head of a farmer's front-facing frame: hat, hair and face.</summary>
    static readonly Rectangle HeadCrop = new(2, 3, 12, 12);

    static byte[] ChatMessage(byte id, string text, int color) => Wire.Message(Op.Chat, w =>
    {
        w.Write(id);
        w.Write(text);
        w.Write((byte)NameColors.Clamp(color));
    });

    void AddChat(ChatLine line)
    {
        line.Seed = _chat.Count * 0.37f + (float)_rng.NextDouble() * 5;
        _chat.Add(line);
        if (_chat.Count > 40) _chat.RemoveAt(0);
    }

    /// <summary>A line in the chat. <paramref name="who"/> is the farmer who said it (their head, colour and speech bubble); <paramref name="mine"/> marks this farmer's own.</summary>
    void SayToChat(string text, string? name = null, Farmhand? who = null, bool system = false, bool crown = false, bool mine = false)
    {
        var line = new ChatLine { Name = name ?? "", Text = text, System = system, Crown = crown };
        if (who != null)
        {
            line.Look = who.Look;
            line.Color = who.NameColor;
            who.Said = text;
            who.SaidT = 5;
        }
        else if (mine)
        {
            line.Look = _player.Look;
            line.Color = MyNameColor;
            line.Crown = IsOwner;
        }
        AddChat(line);
        if (!system) Sfx("select", 0.4f);
    }

    /// <summary>A farmer here with this name, for a friend's private message: their head, if they're about.</summary>
    Farmhand? FarmerNamed(string name) =>
        _farmers.Values.FirstOrDefault(f => f.Ready && string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));

    void OpenChat()
    {
        _chatText = "";
        _mode = Mode.Chat;
        _g.Typing = true;
    }

    void UpdateChat(float dt)
    {
        Idle(dt);
        foreach (char c in In.Typed)
        {
            if (c == '\b')
            {
                if (_chatText!.Length > 0) _chatText = _chatText[..^1];
                continue;
            }
            if (char.IsControl(c) || !Gfx.Font.Has(c) || _chatText!.Length >= MaxChat) continue;
            _chatText += c;
        }
        if (In.Cancel)
        {
            CloseChat();
            return;
        }
        if (In.Pressed(Keys.Enter))
        {
            var text = _chatText!.Trim();
            CloseChat();
            // The owner's "!" lines are for everyone, in big letters.
            if (text.StartsWith('!') && IsOwner)
            {
                if (text.Length > 1) AskAdmin(AdminAction.Announce, 255, 0, text[1..].Trim());
                return;
            }
            if (PrivateFromChat(text) || text.Length == 0 || _net == null) return;
            SayToChat(text, MyName, mine: true);
            if (IsHosting) _net.Broadcast(ChatMessage(0, text, MyNameColor));
            else _net.Send(ChatMessage(_net.MyId, text, MyNameColor));
        }
    }

    void CloseChat()
    {
        _chatText = null;
        _g.Typing = false;
        _mode = Mode.Playing;
        _useLocked = true;
    }

    /// <summary>Notices for playing together, in the view: waiting for the others to sleep, fetching a room.</summary>
    void DrawChat(SpriteBatch sb, int vw, int vh)
    {
        var font = Gfx.Font;
        if (_mode == Mode.SleepWait && _bedTotal > 0)
        {
            string text = $"Waiting for everyone to go to bed ({Math.Max(1, _bedCount)}/{_bedTotal}). Esc to get up.";
            font.DrawOutlined(sb, text, new Vector2(vw / 2 - font.Measure(text) / 2, vh / 2 + 40), Hex(0xFFF3D6), Hex(0x2A1E22));
        }
        if (_mode == Mode.Door && _roomWanted != 0 && _roomWaitT > 0.6f)
        {
            string text = "Fetching the room from the host...";
            font.DrawOutlined(sb, text, new Vector2(vw / 2 - font.Measure(text) / 2, vh / 2 + 30), Hex(0xFFF3D6), Hex(0x2A1E22));
        }
    }

    /// <summary>The chat shows while the valley is in view, with nothing open over it.</summary>
    bool ChatShows => _mode is Mode.Playing or Mode.Chat or Mode.SleepWait or Mode.Door or Mode.FadeIn or Mode.FadeOut or Mode.Teleport;

    /// <summary>How much of the screen a fade or a door has covered (0 to 1).</summary>
    float CoverFade()
    {
        float door = _mode == Mode.Door ? (_doorT < DoorIn ? _doorT : _doorT < DoorHold ? 1 : (DoorEnd - _doorT) / (DoorEnd - DoorHold)) : 0;
        return Math.Clamp(Math.Max(Math.Max(_fade, _enterFade), door), 0, 1);
    }

    /// <summary>How visible a line is: whole for its time, then fading away (whole again while typing).</summary>
    float ChatAlpha(ChatLine line, bool typing)
    {
        if (typing) return 1;
        int stay = Settings.ChatStays[Math.Clamp(_g.Settings.ChatStay, 0, Settings.ChatStays.Length - 1)];
        float a = stay == 0 ? 1 : Math.Clamp((stay + ChatFade - line.Age) / ChatFade, 0, 1);
        return a * Math.Clamp(line.Age / ChatSlide, 0, 1);
    }

    /// <summary>
    /// The chat, bottom left, at full resolution: each font pixel is a whole number of screen pixels, so it stays
    /// crisp at every size. Newest at the bottom, over the line being typed.
    /// </summary>
    void DrawChatHiRes(SpriteBatch sb, Rectangle view)
    {
        bool typing = _mode == Mode.Chat;
        if (!ChatShows || (_net == null && _chat.Count == 0 && !typing)) return;
        float shown = 1 - CoverFade();
        if (shown <= 0.01f) return;
        var st = _g.Settings;
        var font = Gfx.Font;
        float k = view.Width / (float)HighmeadowGame.ViewW;
        int u = Math.Max(1, (int)MathF.Round(k * Settings.ChatSizes[Math.Clamp(st.ChatSize, 0, Settings.ChatSizes.Length - 1)] / 100f, MidpointRounding.AwayFromZero));
        int left = view.X + (int)MathF.Round((_hud.ShowTips ? 136 : 8) * k);
        int bottom = view.Y + (int)MathF.Round((HighmeadowGame.ViewH - 34) * k);
        // Under the minimap when it's above the chat; else nearly to the top.
        bool mapAbove = st.Minimap && st.MinimapCorner == 0 && left < view.X + 112 * k;
        int ceiling = view.Y + (int)MathF.Round((mapAbove ? 62 : 10) * k);
        // Its width, in font pixels: as set, but clear of the clock, gold and energy down the right.
        int width = Math.Min(Settings.ChatWidths[Math.Clamp(st.ChatWidth, 0, Settings.ChatWidths.Length - 1)], (view.X + (int)((HighmeadowGame.ViewW - 112) * k) - left) / u);
        if (width < 40) return;
        float t = Bounce.Clock;
        var ink = Hex(0x2A1E22);
        var cream = Hex(0xFFF3D6);

        sb.End();
        sb.Begin(samplerState: SamplerState.PointClamp);

        // The line being typed (its room is kept when not typing, so the messages don't jump).
        int boxH = 12 * u;
        if (typing)
        {
            var box = new Rectangle(left - 2 * u, bottom - boxH, (width + 4) * u, boxH);
            Plate(sb, box, ink * (0.85f * shown), u);
            var edge = IsOwner ? Hex(0xF2C14E) : NameColors.Of(MyNameColor);
            sb.Border(box, edge * shown, u);
            string say = "Say: ";
            int sayW = font.Measure("Say:") + 4;
            string caret = (int)(t * 2) % 2 == 0 ? "_" : " ";
            string typed = _chatText ?? "";
            // A long line scrolls: the end of it stays in view.
            while (typed.Length > 0 && font.Measure(typed + "_") > width - sayW - 2) typed = typed[1..];
            var at = new Vector2(box.X + 3 * u, box.Y + 2 * u);
            font.Draw(sb, say, at, Hex(0x9C8466) * shown, u);
            font.Draw(sb, typed + caret, at + new Vector2(sayW * u, 0), cream * shown, u);
            if (_chatText!.Length == 0)
                font.Draw(sb, _net == null ? "@Name and a message, for a friend" : "(@Name: only to a friend)",
                    at + new Vector2((sayW + font.Measure("_ ")) * u, 0), Hex(0x9C8466) * (0.8f * shown), u);
        }
        bottom -= boxH + 3 * u;

        // Who's here.
        if (_net != null)
        {
            string who = IsHosting
                ? _net.Code is { } code ? $"Friends join with {JoinCode.Pretty(code)}  ·  {ReadyFarmers.Count() + 1} of {Wire.MaxPlayers} farmers" : "Opening your world to friends..."
                : $"In {_guestWorld} with {_farmers.Count} other farmer{(_farmers.Count == 1 ? "" : "s")}";
            font.DrawOutlined(sb, who, new Vector2(left, bottom - 8 * u), Hex(0xCFE8A9) * (0.9f * shown), ink * (0.9f * shown), u);
            bottom -= 12 * u;
        }

        int lines = Math.Clamp(st.ChatLines, Settings.MinChatLines, Settings.MaxChatLines), drawn = 0;
        for (int i = _chat.Count - 1; i >= 0 && drawn < lines; i--)
        {
            var line = _chat[i];
            float a = ChatAlpha(line, typing) * shown;
            if (a <= 0)
            {
                if (!typing) break; // older ones have faded too
                continue;
            }
            int h = DrawChatLine(sb, line, left, bottom, ceiling, width, u, a, t, st);
            if (h <= 0) break;
            bottom -= h + 2 * u;
            drawn++;
        }

        sb.End();
        sb.Begin(samplerState: SamplerState.LinearClamp);
    }

    /// <summary>One message, its foot at <paramref name="bottom"/>. Returns its height in screen pixels, or 0 if it would reach above <paramref name="ceiling"/>.</summary>
    int DrawChatLine(SpriteBatch sb, ChatLine line, int left, int bottom, int ceiling, int width, int u, float a, float t, Settings st)
    {
        var font = Gfx.Font;
        var ink = Hex(0x2A1E22);
        bool head = st.ChatHeads && !line.System && (line.Look != null || line.Private);
        int headW = head ? 16 : 0;
        // The owner's crown sits on their head, so their line has room above it.
        int crownPad = head && line.Crown ? 4 : 0;
        bool named = !line.System && line.Name.Length > 0;
        string prefix = named ? line.Name + ":" : "";
        int prefixW = named ? font.Measure(prefix) + 4 : 0;
        if (line.Crown && named && !head) prefixW += 11; // the crown before the name
        var rows = WrapChat(line.Text, width - headW - prefixW, width - headW);
        int textH = rows.Count * 9 + 1;
        int entryH = Math.Max(head ? 14 + crownPad : 0, textH + (head ? 3 : 0) + crownPad);
        int top = bottom - entryH * u;
        if (top - u < ceiling) return 0;
        // New lines slide in from the left.
        float slide = Math.Clamp(line.Age / ChatSlide, 0, 1);
        int x = left - (int)MathF.Round((1 - slide) * (1 - slide) * 10 * u);

        // The backing: a soft dark plate the width of the message.
        if (st.ChatBacking > 0)
        {
            int widest = 0;
            for (int r = 0; r < rows.Count; r++) widest = Math.Max(widest, font.Measure(rows[r]) + (r == 0 ? prefixW : 0));
            var plate = new Rectangle(x - 2 * u, top - u, (headW + widest + 5) * u, entryH * u + 2 * u);
            Plate(sb, plate, Hex(0x1A1216) * ((st.ChatBacking == 1 ? 0.4f : 0.7f) * a), u);
        }

        var nameCol = line.Private ? Hex(0xF4A8CF) : NameColors.Of(line.Color);
        if (head)
        {
            // A little framed portrait: a ring in their name's colour, their head inside.
            var plate = new Rectangle(x, top + crownPad * u, 14 * u, 14 * u);
            var ring = line.Crown ? Hex(0xF2C14E) : nameCol;
            Plate(sb, plate, ring * (0.8f * a), u);
            Plate(sb, new Rectangle(plate.X + u, plate.Y + u, plate.Width - 2 * u, plate.Height - 2 * u), Hex(0x3A2A30) * a, u);
            if (line.Look != null)
            {
                var frame = Art.Sprites.FarmerFrame(0, 0);
                var src = new Rectangle(frame.X + HeadCrop.X, frame.Y + HeadCrop.Y, HeadCrop.Width, HeadCrop.Height);
                sb.Draw(Art.Sprites.FarmerSheet(line.Look), new Rectangle(plate.X + u, plate.Y + u, HeadCrop.Width * u, HeadCrop.Height * u), src, Color.White * a);
            }
            else Envelope(sb, plate.X + 2 * u, plate.Y + 4 * u, u, nameCol * a, ink * a);
            if (line.Crown) AccountPanel.Crown(sb, plate.X + (14 - 9) * u / 2, plate.Y - 5 * u, t, u, a);
        }

        int tx = x + headW * u, ty = top + ((head ? 3 : 1) + crownPad) * u;
        if (named)
        {
            int nx = tx;
            if (line.Crown && !head)
            {
                AccountPanel.Crown(sb, nx, ty, t, u, a);
                nx += 11 * u;
            }
            if (line.Crown) GoldText.Draw(sb, line.Name, new Vector2(nx, ty), u, t, a, line.Seed);
            else font.DrawOutlined(sb, line.Name, new Vector2(nx, ty), nameCol * a, ink * a, u);
            font.DrawOutlined(sb, ":", new Vector2(nx + font.Measure(line.Name) * u + u, ty), Hex(0xFFF3D6) * a, ink * a, u);
        }
        var textCol = line.System ? Hex(0xCFE8A9) : line.Private ? Hex(0xFBD3E6) : Hex(0xFFF3D6);
        for (int r = 0; r < rows.Count; r++)
        {
            var at = new Vector2(tx + (r == 0 ? prefixW * u : 0), ty + r * 9 * u);
            if (line.Crown && !line.System) GoldText.Draw(sb, rows[r], at, u, t, a, line.Seed + r * 0.6f);
            else if (line.Crown) GoldText.Draw(sb, rows[r], at, u, t, a, line.Seed + r * 0.6f, glow: false);
            else font.DrawOutlined(sb, rows[r], at, textCol * a, ink * a, u);
        }
        return entryH * u;
    }

    /// <summary>A rectangle with its corners cut by <paramref name="cut"/>, filled.</summary>
    static void Plate(SpriteBatch sb, Rectangle r, Color c, int cut)
    {
        sb.Fill(new Rectangle(r.X + cut, r.Y, r.Width - 2 * cut, r.Height), c);
        sb.Fill(new Rectangle(r.X, r.Y + cut, cut, r.Height - 2 * cut), c);
        sb.Fill(new Rectangle(r.Right - cut, r.Y + cut, cut, r.Height - 2 * cut), c);
    }

    /// <summary>A little letter, beside a friend's private message when their head isn't known.</summary>
    static void Envelope(SpriteBatch sb, int x, int y, int u, Color paper, Color ink)
    {
        sb.Fill(new Rectangle(x, y, 9 * u, 7 * u), paper);
        for (int i = 0; i < 4; i++)
        {
            sb.Fill(new Rectangle(x + i * u, y + i * u, u, u), ink);
            sb.Fill(new Rectangle(x + (8 - i) * u, y + i * u, u, u), ink);
        }
    }

    /// <summary>Breaks a message into rows: the first is <paramref name="first"/> font pixels wide (after the name), the rest <paramref name="rest"/>.</summary>
    static List<string> WrapChat(string text, int first, int rest)
    {
        var font = Gfx.Font;
        var rows = new List<string>();
        var cur = "";
        int limit = Math.Max(20, first);
        foreach (var word in text.Split(' '))
        {
            string tryLine = cur.Length == 0 ? word : cur + " " + word;
            if (font.Measure(tryLine) <= limit)
            {
                cur = tryLine;
                continue;
            }
            if (cur.Length > 0)
            {
                rows.Add(cur);
                limit = Math.Max(20, rest);
                cur = "";
            }
            // A word longer than a whole row is cut.
            var w = word;
            while (font.Measure(w) > limit)
            {
                int n = w.Length - 1;
                while (n > 1 && font.Measure(w[..n]) > limit) n--;
                rows.Add(w[..n]);
                limit = Math.Max(20, rest);
                w = w[n..];
            }
            cur = w;
        }
        if (cur.Length > 0 || rows.Count == 0) rows.Add(cur);
        return rows;
    }
}

public sealed partial class PlayScene
{
    /// <summary>For screenshots: three friends about, a few messages (one from the owner), at a size.</summary>
    void DevChat(string menu)
    {
        _s.Clock.Minutes = 11 * 60;
        var st = _g.Settings;
        if (menu == "chatbig") { st.ChatSize = 6; st.ChatWidth = 3; st.ChatBacking = 2; }
        if (menu == "chatsmall") { st.ChatSize = 0; st.ChatWidth = 0; st.ChatBacking = 0; }
        var looks = new[]
        {
            new Appearance { Body = 1, HairStyle = 6, HairColor = 4, Skin = 0, Hat = "", Top = "dress_blue" },
            new Appearance { HairStyle = 2, HairColor = 9, Skin = 3, Hat = "straw_hat", Top = "overalls" },
            new Appearance { HairStyle = 11, HairColor = 0, Skin = 2, Hat = "", Top = "tunic_green", Cloak = "cape_red" },
        };
        var who = new[] { ("Wren", 1, false), ("Bramble", 5, false), ("Admin", 0, true) };
        var me = _player.Pos;
        for (int i = 0; i < who.Length; i++)
        {
            var (name, color, owner) = who[i];
            var f = new Farmhand
            {
                Id = (byte)(i + 1), Name = name, NameColor = color, Owner = owner, Look = looks[i], Ready = true,
                State = new PlayerState { Location = _s.World.BuildingId, X = me.X + (i - 1) * 40, Y = me.Y + 26 + (i == 1 ? 10 : 0), Dir = 0 },
            };
            _farmers[f.Id] = f;
        }
        UpdateFarmers(0);
        SayToChat("Wren, Bramble and Admin are here.", system: true);
        SayToChat("Morning! Has anyone seen my goat?", "Wren", _farmers[1]);
        SayToChat("She went past the bakery, toward the river by the old mill", "Bramble", _farmers[2]);
        SayToChat("Welcome to Highmeadow, everyone!", "Admin", _farmers[3], crown: true);
        if (menu == "chatowner") SayToChat("Market day tomorrow: bring your best pumpkins", MyName, mine: true);
        else SayToChat("On my way, bringing radishes", MyName, mine: true);
        AddChat(new ChatLine { Name = "Juniper", Text = "see you at the fountain later?", Private = true });
        foreach (var line in _chat) line.Age = 1;
        if (menu == "chattyping")
        {
            OpenChat();
            _chatText = "Shall we go fishing at the lake";
        }
    }
}
