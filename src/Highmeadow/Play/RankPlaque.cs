using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>How rare something is, shown: a small cut stone, and a name in its colour.</summary>
static class Rare
{
    static readonly (Color L, Color M, Color D, Color Ink)[] Stones =
    {
        (Hex(0xE8DCC0), Hex(0xB8A888), Hex(0x7A6A50), Gfx.TextDark),
        (Hex(0xC4F0A0), Hex(0x5CA84A), Hex(0x2E6A2C), Hex(0x3A6A26)),
        (Hex(0xB8DCFF), Hex(0x4A86E0), Hex(0x24489A), Hex(0x2A54A0)),
        (Hex(0xEAC4FF), Hex(0xA65AD8), Hex(0x5E2A8E), Hex(0x7A34A4)),
        (Hex(0xFFF6B8), Hex(0xF2A81E), Hex(0xA8501A), Hex(0xAE5A0C)),
    };

    public static Color Ink(Rarity r) => Stones[(int)r].Ink;
    public static Color Shine(Rarity r) => Stones[(int)r].M;

    /// <summary>A stone 7 wide and 7 high, with a glint that runs over it now and then.</summary>
    public static void Gem(SpriteBatch sb, int x, int y, Rarity r, float a = 1, float time = 0)
    {
        var (l, m, d, _) = Stones[(int)r];
        for (int row = 0; row < 7; row++)
        {
            int half = row < 2 ? 1 + row : 6 - row, w = half * 2 + 1;
            if (half < 0) continue;
            sb.Fill(new Rectangle(x + 3 - half, y + row, w, 1), Hex(0x2A1712) * a);
            if (row is 0 or 6 || w <= 2) continue;
            sb.Fill(new Rectangle(x + 4 - half, y + row, w - 2, 1), (row < 3 ? m : d) * a);
            sb.Fill(new Rectangle(x + 4 - half, y + row, Math.Max(1, half), 1), (row < 3 ? l : m) * a);
        }
        if (r >= Rarity.Precious && time % 3.1f < 0.35f) sb.Fill(new Rectangle(x + 1 + (int)(time % 3.1f * 14), y + 1, 1, 3), Color.White * a);
    }

    /// <summary>A little cloth tag with a word on it.</summary>
    public static void Tag(SpriteBatch sb, int x, int y, string word, Color cloth)
    {
        int w = Gfx.Font.Measure(word) + 7;
        sb.Fill(new Rectangle(x, y + 1, w, 11), cloth.Mul(0.55f));
        sb.Fill(new Rectangle(x, y + 1, w, 10), cloth);
        sb.Fill(new Rectangle(x, y + 1, w, 1), cloth.Mix(Color.White, 0.35f));
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(x + w, y + 1 + i, 5 - i, 1), cloth);
        for (int i = 0; i < 5; i++) sb.Fill(new Rectangle(x + w, y + 6 + i, 1 + i, 1), cloth);
        Gfx.Font.Draw(sb, word, new Vector2(x + 4, y + 2), Hex(0xFFF6DC));
    }
}

/// <summary>
/// The small wooden board that hangs under a keeper's portrait: what the shop is called by now, five stars for the five
/// ranks, the level of the farmer at which it grows next and how near that is, and the shapes of the things it will bring.
/// </summary>
static class RankPlaque
{
    static readonly Color Gold = Hex(0xF6C84A), GoldL = Hex(0xFFF0A8), GoldD = Hex(0xA8661E), Hole = Hex(0x26140C), Cream = Hex(0xFFF3D6), Soft = Hex(0xD8B888);

    static readonly string[] StarShape = { "...#...", "..###..", "#######", ".#####.", ".#####.", "##...##", "......." };

    /// <summary>A star seven wide: burnt into the wood, or of brass.</summary>
    static void Star(SpriteBatch sb, int x, int y, bool lit, float shine)
    {
        for (int r = 0; r < 7; r++)
            for (int i = 0; i < 7; i++)
            {
                if (StarShape[r][i] != '#') continue;
                sb.Fill(new Rectangle(x + i, y + r, 1, 1), !lit ? Hole : (r < 2 || i < 2 && r < 4 ? GoldL : r > 3 ? GoldD : Gold).Mix(Color.White, shine));
            }
    }

    /// <summary>Five in a row, 47 wide round cx. On paper each has a dark edge, so the brass shows.</summary>
    public static void Stars(SpriteBatch sb, int cx, int y, int rank, float time, bool paper = false)
    {
        for (int i = 0; i < ShopGrowth.MaxRank; i++)
        {
            if (paper && i < rank)
                for (int r = 0; r < 6; r++)
                    for (int k = 0; k < 7; k++)
                        if (StarShape[r][k] == '#') sb.Fill(new Rectangle(cx - 24 + i * 10 + k, y - 1 + r, 3, 3), Hex(0x6A3A12));
        }
        for (int i = 0; i < ShopGrowth.MaxRank; i++)
            if (paper && i >= rank)
            {
                for (int r = 0; r < 6; r++)
                    for (int k = 0; k < 7; k++)
                        if (StarShape[r][k] == '#') sb.Fill(new Rectangle(cx - 23 + i * 10 + k, y + r, 1, 1), Hex(0xCDB78C));
            }
            else Star(sb, cx - 23 + i * 10, y, i < rank, i < rank ? Math.Max(0, 0.7f - MathF.Abs((time * 0.7f) % 4 * 5 - i - 1) * 0.5f) : 0);
    }

    /// <summary>A groove with sap in it: how far it is to the next rank.</summary>
    public static void Bar(SpriteBatch sb, Rectangle r, float full, float time)
    {
        sb.Fill(r, Hex(0xB59C74));
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Hex(0xE2D0A4));
        int w = (int)MathF.Round((r.Width - 2) * Math.Clamp(full, 0, 1));
        if (w <= 0) return;
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, w, r.Height - 2), Gold);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, w, 1), GoldL);
        sb.Fill(new Rectangle(r.X + w, r.Y + 1, 1, r.Height - 2), Color.White * (0.5f + 0.4f * MathF.Sin(time * 4)));
    }

    public static void Hang(SpriteBatch sb, Villager v, GameState s, Rectangle room, float time)
    {
        var f = Ui.Font;
        int rank = ShopGrowth.Rank(v), cx = room.Center.X;
        var name = f.Wrap(ShopGrowth.SignOf(v), room.Width - 8).ToList();
        var next = ShopGrowth.When(s, v);
        bool top = next == null;
        var coming = top ? new List<string>() : ShopGrowth.Coming(v).Where(ItemDb.Exists).Take(4).ToList();
        var words = top ? f.Wrap("The finest there is", room.Width - 10).ToList()
            : f.Wrap(next!, room.Width - 10).Concat(coming.Count == 0 ? f.Wrap(ShopGrowth.Promise(v), room.Width - 10) : Array.Empty<string>()).ToList();
        int h = 7 + name.Count * 10 + 10 + (top ? 0 : 8) + 3 + words.Count * 10 + (coming.Count > 0 ? 21 : 0) + 3;
        var r = new Rectangle(room.X, room.Y + 9, room.Width, Math.Min(h, room.Height - 9));

        // Two short chains from the frame above.
        foreach (int x in new[] { r.X + 10, r.Right - 12 })
            for (int y = room.Y - 2; y < r.Y + 2; y += 3)
            {
                sb.Fill(new Rectangle(x, y, 2, 2), Hole);
                sb.Fill(new Rectangle(x, y, 1, 1), Hex(0xC8A878));
            }
        // The board: plain wood first, then with an edge of brass, and lacquered at last.
        var (wood, light, dark, grain) = rank >= 5 ? (Hex(0x6A1E2A), Hex(0xA84450), Hex(0x3E0E18), Hex(0x5A1722))
            : rank == 4 ? (Hex(0x1F4A4E), Hex(0x4A8A8A), Hex(0x0E2A30), Hex(0x193E42)) : (Hex(0x5A3620), Hex(0x8E603A), Hex(0x341C10), Hex(0x4A2B18));
        sb.Fill(new Rectangle(r.X + 2, r.Y + 3, r.Width, r.Height), Color.Black * 0.3f);
        sb.Fill(new Rectangle(r.X + 1, r.Y, r.Width - 2, r.Height), Hole);
        sb.Fill(new Rectangle(r.X, r.Y + 1, r.Width, r.Height - 2), Hole);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), wood);
        for (int i = 0; i < r.Height / 5; i++)
            sb.Fill(new Rectangle(r.X + 4 + i * 17 % 30, r.Y + 4 + i * 5, Math.Min(26 + i * 11 % 24, r.Width - 38), 1), grain);
        sb.Fill(new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 1), light);
        sb.Fill(new Rectangle(r.X + 1, r.Bottom - 2, r.Width - 2, 1), dark);
        if (rank >= 3)
        {
            var edge = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
            sb.Border(edge, GoldD);
            sb.Fill(new Rectangle(edge.X, edge.Y, edge.Width, 1), Gold);
            if (rank >= 4) foreach (var (x, y) in new[] { (edge.X, edge.Y), (edge.Right - 3, edge.Y), (edge.X, edge.Bottom - 3), (edge.Right - 3, edge.Bottom - 3) }) sb.Fill(new Rectangle(x, y, 3, 3), Gold);
        }
        int ty = r.Y + 6;
        foreach (var line in name)
        {
            f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, ty + 1), Hole);
            f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, ty), rank >= 3 ? GoldL : Cream);
            ty += 10;
        }
        ty += 1;
        Stars(sb, cx, ty, rank, time);
        ty += 9;
        if (!top)
        {
            Bar(sb, new Rectangle(r.X + 9, ty, r.Width - 18, 5), ShopGrowth.ToNext(s, v), time);
            ty += 8;
        }
        ty += 2;
        foreach (var line in words)
        {
            f.Draw(sb, line, new Vector2(cx - f.Measure(line) / 2, ty), Soft);
            ty += 10;
        }
        if (coming.Count == 0) return;
        // Only their shapes: what they are shows when they're there.
        int w = coming.Count * 19 - 1, sx = cx - w / 2;
        for (int i = 0; i < coming.Count; i++)
        {
            var slot = new Rectangle(sx + i * 19, ty, 18, 18);
            sb.Fill(slot, Hole);
            sb.Fill(new Rectangle(slot.X + 1, slot.Y + 1, 16, 16), Hex(0xC8A878));
            sb.Fill(new Rectangle(slot.X + 1, slot.Y + 1, 16, 1), Hex(0x9A7A50));
            sb.Draw(Sprites.Icon(coming[i]), new Vector2(slot.X + 1, slot.Y + 1), Hex(0x3A2418));
        }
    }
}
