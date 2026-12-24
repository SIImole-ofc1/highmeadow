using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>What's to be seen of the music: the ten keys over the toolbar, the sheet with the songs, and the staff that comes through the air.</summary>
public static class TuneBar
{
    const int KeyW = 17, KeyH = 21;

    /// <summary>The controller's button for each of the ten notes, by <see cref="Pb"/>.</summary>
    public static readonly Pb[] Buttons = { Pb.Down, Pb.Left, Pb.Up, Pb.Right, Pb.A, Pb.X, Pb.Y, Pb.B, Pb.LT, Pb.RT };

    static int Left => HighmeadowGame.ViewW / 2 - (KeyW * 10 + 40) / 2;
    static int Top => Hud.XpBar.Y - KeyH - 5;
    public static Rectangle KeyRect(int key) => new(Left + 20 + (key - 1) * KeyW, Top, KeyW - 1, KeyH);
    public static Rectangle Lower => new(Left, Top + 3, 17, KeyH - 6);
    public static Rectangle Higher => new(Left + 21 + KeyW * 10 + 1, Top + 3, 17, KeyH - 6);
    public static bool Covers(Point p) => new Rectangle(Left - 3, Top - 3, KeyW * 10 + 46, KeyH + 6).Contains(p);

    /// <summary>The key under a point, 1 to 10, or 0.</summary>
    public static int KeyAt(Point p)
    {
        for (int k = 1; k <= Minstrel.Keys; k++) if (KeyRect(k).Contains(p)) return k;
        return 0;
    }

    /// <param name="down">How long ago each key was let go; zero while it's held.</param>
    public static void DrawKeys(SpriteBatch sb, Instrument on, int octave, float[] down, string? song)
    {
        var f = Gfx.Font;
        var board = new Rectangle(Left - 3, Top - 3, KeyW * 10 + 46, KeyH + 6);
        sb.Fill(board, Hex(0x2A1810));
        sb.Fill(new Rectangle(board.X + 1, board.Y + 1, board.Width - 2, board.Height - 2), Hex(0x8A5A30));
        sb.Fill(new Rectangle(board.X + 1, board.Y + 1, board.Width - 2, 1), Hex(0xC08A50));
        sb.Fill(new Rectangle(board.X + 1, board.Bottom - 2, board.Width - 2, 1), Hex(0x5E3A1E));
        for (int k = 1; k <= Minstrel.Keys; k++)
        {
            var r = KeyRect(k);
            float lit = Math.Clamp(1 - down[k - 1] / 0.35f, 0, 1);
            int sink = down[k - 1] <= 0 ? 2 : 0;
            sb.Fill(new Rectangle(r.X, r.Y, r.Width, r.Height), Hex(0x2A1810));
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1 + sink, r.Width - 2, r.Height - 3 - sink), Color.Lerp(Hex(0xF6EAD0), HeldMusic.Ink(k), lit * 0.8f));
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1 + sink, r.Width - 2, 1), Color.White);
            sb.Fill(new Rectangle(r.X + 1, r.Bottom - 3, r.Width - 2, 1), Hex(0xC4AC84));
            sb.Fill(new Rectangle(r.X + 3, r.Bottom - 6, r.Width - 6, 2), HeldMusic.Ink(k));
            if (Pads.InUse) PadSigns.Draw(sb, new Vector2(r.X + (r.Width - PadSigns.Width((int)Buttons[k - 1])) / 2, r.Y + 3 + sink), (int)Buttons[k - 1]);
            else
            {
                string s = k == 10 ? "0" : k.ToString();
                f.Draw(sb, s, new Vector2(r.X + (r.Width - f.Measure(s)) / 2f, r.Y + 4 + sink), Hex(0x4A2C1A));
            }
        }
        void Side(Rectangle r, string sign, bool can)
        {
            sb.Fill(r, Hex(0x2A1810));
            sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), can ? Hex(0xE0B878) : Hex(0x9A7850));
            f.Draw(sb, sign, new Vector2(r.X + (r.Width - f.Measure(sign)) / 2f, r.Y + 4), Hex(0x4A2C1A) * (can ? 1 : 0.4f));
        }
        Side(Lower, "-", octave > -Minstrel.Shift);
        Side(Higher, "+", octave < Minstrel.Shift);
        string name = song ?? on.Name + (octave == 0 ? "" : octave > 0 ? ", an octave up" : ", an octave down");
        f.DrawOutlined(sb, name, new Vector2(board.X + 2, board.Y - 11), song != null ? Hex(0xFFE28A) : Hex(0xFFF6DC), Hex(0x2A1810));
        if (song == null) Ui.Hints(sb, board.Right, board.Y - 13, ("Tab", "Songs"), ("E", "Stop"));
        else Ui.Hints(sb, board.Right, board.Y - 13, ("E", "To the end"));
    }

    /// <summary>The songs the farmer knows, each with the notes that call it up.</summary>
    public static void DrawSheet(SpriteBatch sb, GameState s, IReadOnlyList<int> last)
    {
        var f = Gfx.Font;
        var known = Minstrel.Songs.Where(x => Minstrel.Knows(s, x)).ToList();
        int line = Pads.InUse ? 22 : 20, w = 128, rows = known.Count, cols = 1;
        int room = Top - 60;
        if (rows * line + 26 > room) { cols = 2; rows = (known.Count + 1) / 2; }
        int h = rows * line + (known.Count < Minstrel.Songs.Length ? 30 : 21);
        var r = new Rectangle(5, Math.Max(40, Top - 18 - h), w * cols + 8, h);
        sb.Panel(r);
        f.Draw(sb, "Songs you know", new Vector2(r.X + 8, r.Y + 5), Hex(0x8A4A22));
        for (int i = 0; i < known.Count; i++)
        {
            var song = known[i];
            int x = r.X + 8 + i / rows * w, y = r.Y + 16 + i % rows * line;
            bool fresh = s.SongFresh(song);
            f.Draw(sb, song.Name, new Vector2(x, y), fresh ? Hex(0x3A2418) : Hex(0x9A8468));
            var keys = song.Opening;
            // How far into it the last notes already are.
            int into = 0;
            for (int n = Math.Min(keys.Length, last.Count); n > 0 && into == 0; n--)
                if (keys.Take(n).SequenceEqual(last.Skip(last.Count - n))) into = n;
            int kx = x;
            for (int k = 0; k < keys.Length; k++)
            {
                if (Pads.InUse)
                {
                    int sign = (int)Buttons[keys[k] - 1];
                    PadSigns.Draw(sb, new Vector2(kx, y + 9), sign, k < into ? 1 : 0.75f);
                    kx += PadSigns.Width(sign) + 1;
                    continue;
                }
                sb.Fill(new Rectangle(kx, y + 9, 11, 10), Hex(0x5A3A22));
                sb.Fill(new Rectangle(kx + 1, y + 10, 9, 8), k < into ? HeldMusic.Ink(keys[k]) : Hex(0xF6EAD0));
                string d = keys[k] == 10 ? "0" : keys[k].ToString();
                f.Draw(sb, d, new Vector2(kx + (11 - f.Measure(d)) / 2f, y + 11), Hex(0x3A2418));
                kx += 12;
            }
        }
        if (known.Count < Minstrel.Songs.Length)
            f.Draw(sb, cols > 1 ? $"{Minstrel.Songs.Length - known.Count} more: ask your friends for a song." : "Friends know more: ask.", new Vector2(r.X + 8, r.Bottom - 12), Hex(0x8A6A48));
    }

    // ───────────────────────── The scene of a song ─────────────────────────

    /// <summary>What comes through the air with a song: its colours, and whether it falls or rises.</summary>
    static (uint A, uint B, int Kind) AirOf(string song) => song switch
    {
        "rooster" => (0xFFE28A, 0xFFB04A, 2), "rain" => (0x9AD4F6, 0xDFF4FF, 0), "home" => (0xFFC87A, 0xFFF0C0, 2), "hammer" => (0xFF8A3A, 0xFFD86A, 2),
        "comeby" => (0xF6EAD0, 0xE8C890, 1), "eleven" => (0xE8705A, 0xFFD86A, 1), "ground" => (0x9ABCE8, 0xF2ECEC, 2), "lullaby" => (0xFFF6C8, 0xB8C8FF, 3),
        "thursday" => (0xF4A0DC, 0xFFD86A, 1), "grow" => (0x8CD45A, 0xD8F0A0, 1), "marsh" => (0x7CE0B4, 0xC8F89A, 2), _ => (0xFFE28A, 0xF8A0B8, 1),
    };

    /// <param name="k">How far the scene has come in, 0 to 1.</param>
    /// <param name="at">How far the song has got, in eighths.</param>
    public static void DrawScene(SpriteBatch sb, Song song, string on, float at, float t, float k, int vw, int vh)
    {
        // What it brings with it, near and far.
        var (a, b, kind) = AirOf(song.Id);
        for (int i = 0; i < 64; i++)
        {
            float h1 = Noise.Hash(i, 3, 7), h2 = Noise.Hash(i, 5, 11), h3 = Noise.Hash(i, 9, 2), near = 0.5f + h3;
            float speed = kind switch { 0 => 1.5f, 2 => -0.10f, 3 => 0.02f, _ => 0.11f } * near;
            float y = ((h2 + t * speed) % 1 + 1) % 1 * vh, x = ((h1 + (kind == 0 ? -t * 0.12f : MathF.Sin(t * (0.5f + h3) + i) * 0.025f)) % 1 + 1) % 1 * vw;
            var c = Hex(i % 3 == 0 ? b : a) * (k * (0.35f + 0.5f * h3) * (kind == 3 ? 0.4f + 0.6f * MathF.Abs(MathF.Sin(t * 1.5f + i)) : 1));
            switch (kind)
            {
                case 0: sb.Fill(new Rectangle((int)x, (int)y, 1, 4 + (int)(near * 4)), c); break;
                case 1: sb.Fill(new Rectangle((int)x, (int)y, 2, 1), c); sb.Fill(new Rectangle((int)x + (int)(t * 4 + i) % 2, (int)y + 1, 2, 1), c); break;
                case 2: sb.Fill(new Rectangle((int)x, (int)y, 1, 2), c); if (h3 > 0.6f) sb.Fill(new Rectangle((int)x, (int)y, 2, 2), c); break;
                default: sb.Fill(new Rectangle((int)x - 1, (int)y, 3, 1), c); sb.Fill(new Rectangle((int)x, (int)y - 1, 1, 3), c); break;
            }
        }
        // The staff: five lines waving through the air, over the farmer's head, and the song running along them.
        float baseY = vh * 0.27f;
        const float Step = 13;
        float now = vw * 0.5f;
        float Wave(float x) => MathF.Sin(x * 0.021f + t * 1.6f) * 5 + MathF.Sin(x * 0.047f - t * 1.1f) * 2;
        float Edge(float x) => Math.Clamp(Math.Min(x, vw - x) / (vw * 0.22f), 0, 1);
        // (On a ribbon of night, so that it can be read over snow and at noon.)
        for (int x = 0; x < vw; x += 2)
        {
            float e = Edge(x) * k;
            int y = (int)MathF.Round(baseY + Wave(x));
            sb.Fill(new Rectangle(x, y - 26, 2, 52), Hex(0x1E1630) * (0.62f * e));
            sb.Fill(new Rectangle(x, y - 27, 2, 1), Hex(0xF2C14E) * (0.8f * e));
            sb.Fill(new Rectangle(x, y + 26, 2, 1), Hex(0xF2C14E) * (0.8f * e));
        }
        for (int l = 0; l < 5; l++)
            for (int x = 0; x < vw; x += 2)
            {
                float e = Edge(x) * k;
                if (e <= 0.02f) continue;
                sb.Fill(new Rectangle(x, (int)MathF.Round(baseY + (l - 2) * 7 + Wave(x)), 2, 1), Hex(0xFFF0C0) * (0.55f * e));
            }
        foreach (var n in song.Notes)
        {
            float x = now + (n.Start - at) * Step;
            if (x < 0 || x > vw) continue;
            float since = at - n.Start, e = Edge(x) * k, lit = since is >= 0 and < 2.5f ? 1 - since / 2.5f : 0;
            int y = (int)MathF.Round(baseY + 17.5f - n.Key * 3.5f + Wave(x) - lit * 3), ix = (int)x;
            var ink = Color.Lerp(since >= 0 ? HeldMusic.Ink(n.Key) : Hex(0xFFFBEA), Color.White, lit * 0.5f) * e;
            var edge = Hex(0x2A1810) * (0.75f * e);
            sb.Fill(new Rectangle(ix - 3, y - 2, 8, 6), edge);
            sb.Fill(new Rectangle(ix + 2, y - 13, 3, 12), edge);
            sb.Fill(new Rectangle(ix - 2, y, 6, 2), ink); sb.Fill(new Rectangle(ix - 1, y - 1, 5, 4), ink);
            if (n.Length >= 4) sb.Fill(new Rectangle(ix, y, 2, 1), edge);
            sb.Fill(new Rectangle(ix + 3, y - 12, 1, 11), ink);
            if (n.Length == 1) { sb.Fill(new Rectangle(ix + 4, y - 12, 2, 2), ink); sb.Fill(new Rectangle(ix + 6, y - 10, 1, 3), ink); }
        }
        // What it's called, written out while it begins.
        string title = Lettering.Knows(song.Name) ? song.Name : "";
        int size = Lettering.Fit(title, vw - 60, 22);
        Lettering.Middle(sb, title, vw / 2f, vh - BarOf(vh) - 9, size, Lettering.Gold, k, Math.Clamp(at / 7, 0, 1));
        Gfx.Font.DrawCentered(sb, on, new Vector2(vw / 2f, vh - BarOf(vh) + 6), Hex(0xE8D4A8) * k);
    }

    static int BarOf(int vh) => (int)MathF.Round(vh * 0.085f);
}
