using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// The insides of the village shops: the painted room with the day going by outside its windows, a
/// clock that tells the time, and the furniture.
/// </summary>
public sealed partial class WorldRenderer
{
    /// <summary>The sky over the valley just now and the time of day, for the windows and the clock of a shop.</summary>
    public (Lighting Light, float Hour, Weather Weather, int Minutes) Outside;

    /// <summary>How long ago the shop's cat was petted, in seconds (it lifts its tail), and whether someone is close by.</summary>
    public float CatPetted = 99;
    public bool CatWatched;

    /// <summary>Somebody's standing close to the bag with the mice in it.</summary>
    public bool MiceShy;

    /// <summary>The butcher has the cleaver in hand: it isn't standing in the block.</summary>
    public bool CleaverOut;

    /// <summary>Which of its trade's colourings a shop has.</summary>
    public static int ShopLook(int buildingId) => (int)((unchecked((uint)buildingId * 2654435761u) >> 23) & 1);

    /// <summary>Which cat a shop has.</summary>
    static int CatLook(int buildingId) => (int)((unchecked((uint)buildingId * 2654435761u) >> 25) % Sprites.CatLooks);

    void DrawShopRoom(SpriteBatch sb, World w, int season, Vector2 cam, float time)
    {
        var at = new Vector2(-MathF.Round(cam.X), -MathF.Round(cam.Y));
        bool mirrored = ShopRooms.Mirrored(w.BuildingId);
        var windows = Sprites.ShopWindows(w.ShopRole, mirrored);
        for (int i = 0; i < windows.Length; i++)
        {
            var r = windows[i];
            r.Offset((int)at.X, (int)at.Y);
            DrawWindowView(sb, r, w.BuildingId * 3 + i, season, time);
        }
        sb.Draw(Sprites.ShopRoom(w.ShopRole, mirrored, ShopLook(w.BuildingId), w.ShopRank), at, Color.White);
        var clock = Sprites.ShopClock(w.ShopRole, mirrored);
        DrawHands(sb, (int)at.X + clock.X, (int)at.Y + clock.Y, Outside.Minutes);
        foreach (var r in windows) DrawSunPatch(sb, new Rectangle(r.X + (int)at.X, r.Y + (int)at.Y, r.Width, r.Height), at.Y + ShopRooms.FloorTop * 16);
    }

    void DrawHomeRoom(SpriteBatch sb, World w, int season, Vector2 cam, float time)
    {
        var at = new Vector2(-MathF.Round(cam.X), -MathF.Round(cam.Y));
        int who = w.Theme - HomeRooms.ThemeBase;
        var windows = Sprites.HomeWindows(who);
        for (int i = 0; i < windows.Length; i++)
        {
            var r = windows[i];
            r.Offset((int)at.X, (int)at.Y);
            DrawWindowView(sb, r, w.BuildingId * 3 + i, season, time);
        }
        sb.Draw(Sprites.HomeRoom(who), at, Color.White);
        var clock = Sprites.HomeClock(who);
        DrawHands(sb, (int)at.X + clock.X, (int)at.Y + clock.Y, Outside.Minutes);
        foreach (var r in windows) DrawSunPatch(sb, new Rectangle(r.X + (int)at.X, r.Y + (int)at.Y, r.Width, r.Height), at.Y + ShopRooms.FloorTop * 16);
    }

    static readonly Color[] WindowGrass = { Hex(0x82BE5C), Hex(0x62A848), Hex(0xB8893E), Hex(0xEAF1F7) };
    static readonly Color[] Coats = { Hex(0x9A4A42), Hex(0x4A6E9A), Hex(0x5E8A52), Hex(0xB8863E), Hex(0x7A5A8C), Hex(0x8A7A66) };
    static readonly Color[] WindowTree = { Hex(0xE8A8BE), Hex(0x3F7E3A), Hex(0xC8642E), Hex(0xD6E2EC) };

    /// <summary>
    /// What there is to see through a window: sky, mountains, a tree and grass in the colours of the
    /// season, clouds, rain or snow, and now and then somebody going by. Whatever sticks out past the
    /// panes is covered by the wall, which is drawn over it.
    /// </summary>
    void DrawWindowView(SpriteBatch sb, Rectangle r, int seed, int season, float time)
    {
        var (light, _, weather, _) = Outside;
        float day = 1 - light.Night * 0.8f;
        for (int y = 0; y < r.Height; y++)
            sb.Fill(r.X, r.Y + y, r.Width, 1, Color.Lerp(light.SkyTop, light.SkyHorizon, Math.Min(1, (y + 1) / (r.Height * 0.7f))));

        if (light.Night > 0.4f && weather == Weather.Sunny)
            for (int i = 0; i < 5; i++)
                sb.Fill(r.X + 1 + (int)(Noise.Hash(seed, i, 811) * (r.Width - 2)), r.Y + 1 + (int)(Noise.Hash(seed, i, 812) * r.Height * 0.5f), 1, 1,
                    Color.White * ((light.Night - 0.4f) * (0.6f + 0.4f * MathF.Sin(time * 2 + i * 2))));

        // Clouds sailing by.
        var cloud = Color.Lerp(Color.White, light.SkyHorizon, 0.25f).Mul(weather == Weather.Sunny ? 1 : 0.86f);
        for (int i = 0; i < 2; i++)
        {
            float span = r.Width + 34;
            int x = r.X - 14 + (int)((time * (0.9f + i * 0.5f) + seed * 17 + i * 23) % span), y = r.Y + 3 + i * 4;
            if (x + 11 > r.Right + 6) continue;
            sb.Fill(Math.Max(r.X, x + 2), y - 1, Math.Max(0, Math.Min(r.Right, x + 7) - Math.Max(r.X, x + 2)), 1, cloud);
            sb.Fill(Math.Max(r.X, x), y, Math.Max(0, Math.Min(r.Right, x + 10) - Math.Max(r.X, x)), 2, cloud * 0.95f);
        }

        // The mountains, with snow on top, then the rolling grass and a tree.
        var rock = Color.Lerp(Hex(0x6E88AC).Mul(day), light.SkyHorizon, 0.45f);
        var snow = Color.Lerp(Color.White.Mul(day), light.SkyHorizon, 0.3f);
        var grass = WindowGrass[season].Mul(day);
        var far = Color.Lerp(grass, light.SkyHorizon, 0.4f);
        for (int x = 0; x < r.Width; x++)
        {
            float wx = x + seed * 41;
            int peak = 7 + (int)(3.5f * MathF.Sin(wx * 0.21f) + 2 * MathF.Sin(wx * 0.47f + 1)), hill = 4 + (int)(1.6f * MathF.Sin(wx * 0.17f + 2));
            sb.Fill(r.X + x, r.Bottom - peak, 1, peak, rock);
            if (peak >= 9) sb.Fill(r.X + x, r.Bottom - peak, 1, 2, snow);
            sb.Fill(r.X + x, r.Bottom - hill, 1, hill, far);
            sb.Fill(r.X + x, r.Bottom - 3, 1, 3, grass);
        }
        int tx = r.X + 3 + (int)(Noise.Hash(seed, 3, 813) * (r.Width - 8));
        var crown = WindowTree[season].Mul(day);
        sb.Fill(tx + 2, r.Bottom - 6, 1, 4, Hex(0x5C4030).Mul(day));
        sb.Fill(tx + 1, r.Bottom - 12, 3, 7, crown);
        sb.Fill(tx, r.Bottom - 11, 5, 5, crown);
        sb.Fill(tx + 1, r.Bottom - 11, 2, 1, Color.Lerp(crown, Color.White, 0.25f));

        // Somebody walking past, their head and shoulders at the bottom of the glass.
        const float Every = 21, Walk = 7;
        float slot = time / Every + seed * 0.31f;
        int n = (int)MathF.Floor(slot);
        float went = (slot - n) * Every;
        if (went < Walk && Noise.Hash(n, seed, 814) < 0.55f)
        {
            float p = went / Walk;
            if (Noise.Hash(n, seed, 815) < 0.5f) p = 1 - p;
            int px = r.X - 7 + (int)(p * (r.Width + 14)), py = r.Bottom - 9 + ((int)(time * 5) & 1);
            var coat = Coats[(int)(Noise.Hash(n, seed, 816) * Coats.Length) % Coats.Length].Mul(day);
            var hair = (Noise.Hash(n, seed, 817) switch { < 0.3f => Hex(0x4A3020), < 0.55f => Hex(0x8A5A30), < 0.75f => Hex(0xC89048), _ => Hex(0x9A9490) }).Mul(day);
            Clip(px - 2, py + 5, 8, 5, coat);
            Clip(px, py, 5, 5, Hex(0xE8B890).Mul(day));
            Clip(px, py - 1, 5, 2, hair);
            Clip(p > 0.5f == (Noise.Hash(n, seed, 815) < 0.5f) ? px + 4 : px, py, 1, 4, hair);
        }

        if (weather != Weather.Sunny)
            for (int i = 0; i < r.Width / 3; i++)
            {
                bool rain = weather == Weather.Rain;
                float fall = (time * (rain ? 34 : 7) + Noise.Hash(i, seed, 818) * 40) % (r.Height + 4);
                int x = r.X + (int)(Noise.Hash(i, seed, 819) * r.Width + (rain ? 0 : MathF.Sin(time + i) * 1.5f));
                if (x < r.X || x >= r.Right) continue;
                int y0 = Math.Max(r.Y, r.Y + (int)fall - (rain ? 3 : 1)), y1 = Math.Min(r.Bottom, r.Y + (int)fall);
                if (y1 > y0) sb.Fill(x, y0, 1, y1 - y0, rain ? new Color(200, 220, 240) * 0.55f : Color.White * 0.9f);
            }

        void Clip(int x, int y, int cw, int ch, Color c)
        {
            int x0 = Math.Max(r.X, x), x1 = Math.Min(r.Right, x + cw), y0 = Math.Max(r.Y, y), y1 = Math.Min(r.Bottom, y + ch);
            if (x1 > x0 && y1 > y0) sb.Fill(x0, y0, x1 - x0, y1 - y0, c);
        }
    }

    /// <summary>The hands of the shop's clock, at the right time.</summary>
    static void DrawHands(SpriteBatch sb, int cx, int cy, int minutes)
    {
        void Hand(float turn, float length, Color c)
        {
            float dx = MathF.Sin(turn * MathF.Tau), dy = -MathF.Cos(turn * MathF.Tau);
            for (float t = 0; t <= length; t += 0.5f)
                sb.Fill(cx + (int)MathF.Round(dx * t), cy + (int)MathF.Round(dy * t), 1, 1, c);
        }
        Hand(minutes % 60 / 60f, 4.2f, Hex(0x6A5A50));
        Hand(minutes % 720 / 720f, 2.6f, Hex(0x2A2020));
        sb.Fill(cx, cy, 1, 1, Hex(0xC04A34));
    }

    /// <summary>On a fine day the sun comes through each window and lies on the floor, moving round with the hours.</summary>
    void DrawSunPatch(SpriteBatch sb, Rectangle pane, float floorY)
    {
        if (Outside.Weather != Weather.Sunny || Outside.Light.Night > 0.7f) return;
        float a = 0.11f * (1 - Outside.Light.Night / 0.7f), lean = Math.Clamp((Outside.Hour - 13) / 7, -1, 1);
        int panes = pane.Width > 18 ? 3 : 2, each = pane.Width / panes;
        for (int y = 0; y < 26; y++)
        {
            if (y is 12 or 13) continue; // the bar across
            float x = pane.X + lean * (y + 10) * 0.9f;
            var c = new Color(255, 236, 178) * (a * (1 - y / 40f));
            for (int i = 0; i < panes; i++) sb.Fill(MathF.Round(x + i * each) + 1, floorY + 2 + y, each - 1, 1, c);
        }
    }

    // ───────────────────────── Furniture ─────────────────────────

    World? _countedFor;
    readonly Dictionary<int, int> _nth = new();

    /// <summary>How many things of the same kind come before this one in its shop: so two alike next to each other differ.</summary>
    int Nth(World w, int tx, int ty)
    {
        if (_countedFor != w)
        {
            _countedFor = w;
            _nth.Clear();
            var seen = new Dictionary<string, int>();
            foreach (var (id, x, y) in (w.IsHome ? HomeRooms.PlanFor(w) : ShopRooms.PlanFor(w)).Things)
            {
                seen.TryGetValue(id, out int n);
                seen[id] = n + 1;
                _nth[w.Idx(x, y)] = n;
            }
        }
        return _nth.GetValueOrDefault(w.Idx(tx, ty));
    }

    /// <summary>Which of a fitting's pictures to draw: some flicker or move, some come in several looks, flowers go by the season.</summary>
    int FittingFrame(string id, int count, World w, int tx, int ty, int season, float time)
    {
        if (count <= 1) return 0;
        int look = Nth(w, tx, ty) + (w.BuildingId & 0xFF);
        switch (id)
        {
            case "home_mice":
                // They look out when nobody's near, one after the other, and are gone when somebody comes.
                float quiet = Noise.Hash((int)(time / 2.4f), tx, 825);
                return MiceShy ? 0 : quiet < 0.4f ? 0 : quiet < 0.7f ? 1 : 2;
            case "home_bertha":
                return (int)(time / 1.6f) % 2;
            case var _ when w.IsHome && id.StartsWith("home_"):
                return w.Theme - HomeRooms.ThemeBase;
            case "bread_oven" or "shop_forge" or "iron_stove":
                return Noise.Hash((int)(time * 6), tx, 821) < 0.5f ? 0 : 1;
            case "fish_barrel":
                // Something turns over in the water now and then.
                float slot = time / 5.5f + tx * 0.37f;
                return Noise.Hash((int)slot, tx, 822) < 0.6f && slot % 1 < 0.07f ? 1 : 0;
            case "chopping_block":
                return CleaverOut ? 1 : 0;
            case "counter_florist":
                return season;
            case "flower_stand" or "flower_bucket":
                return season + 4 * (look % 3);
            case ShopRooms.Cat:
                int cat = CatLook(w.BuildingId) * Sprites.CatFrames;
                if (CatPetted < 2.4f) return cat + ((int)(CatPetted * 4) % 2 == 0 ? 3 : 2);
                if (CatWatched && Noise.Hash((int)(time / 3), 5, 823) < 0.7f) return cat + 2;
                if (Noise.Hash((int)(time / 1.2f), 6, 824) < 0.06f) return cat + 3;
                return cat + (int)(time / 1.3f) % 2;
            default:
                return look % count;
        }
    }

    /// <summary>A case of glass and brass with the pride of the house in it, on velvet; now and then a light runs over the glass.</summary>
    static void DrawShowcase(SpriteBatch sb, VillagerRole role, int rank, float x, float by, float time)
    {
        var (back, glass) = (Sprites.Placed[ShopRooms.Showcase][0], Sprites.ShowcaseGlass);
        var at = new Vector2(x, by - back.Height);
        sb.Draw(Gfx.Glow, new Rectangle((int)x - 2, (int)by - 5, back.Width + 4, 8), Color.Black * 0.32f);
        sb.Draw(back, at, Color.White);
        if (ShopGrowth.Pride(role, rank) is { } id)
        {
            var shine = Rare.Shine(ShopGrowth.RarityOf(ItemDb.Get(id)));
            sb.Draw(Gfx.Glow, new Rectangle((int)x - 1, (int)at.Y + 1, back.Width + 2, 20), new Color(shine.R, shine.G, shine.B, (byte)0) * (0.35f + 0.1f * MathF.Sin(time * 1.8f + rank)));
            sb.Draw(Sprites.Icon(id), new Vector2(MathF.Round(x + back.Width / 2f - 8), at.Y + 3), Color.White);
        }
        sb.Draw(glass, at, Color.White);
        float run = (time * 0.35f + rank * 0.3f) % 1 * 4;
        if (run < 1)
            for (int i = 0; i < 14; i++)
            {
                int gx = (int)(run * 22) - i / 2;
                if (gx is > 1 and < 15) sb.Fill(new Rectangle((int)x + gx + 1, (int)at.Y + 4 + i, 1, 1), new Color(255, 255, 255, 0) * 0.55f);
            }
    }

    /// <summary>A table: whoever sits at it has their knees under it, so it's drawn after them.</summary>
    static bool IsShopTable(string? id) => id is "shop_table" or "barrel_table" or "checker_barrel" or "home_table";

    void DrawFitting(SpriteBatch sb, World w, ShopFitting f, int tx, int ty, float bx, float by, int season, float time)
    {
        if (f.Id == ShopRooms.Filler || !Sprites.Placed.TryGetValue(f.Id, out var frames)) return;
        var tex = frames[Math.Clamp(FittingFrame(f.Id, frames.Length, w, tx, ty, season, time), 0, frames.Length - 1)];
        float x = MathF.Round(bx + f.W * 8 - tex.Width / 2f);
        if (f.Id == ShopRooms.Showcase)
        {
            DrawShowcase(sb, w.ShopRole, w.ObjectAt(tx, ty).Variant, x, by, time);
            return;
        }
        sb.Draw(Gfx.Glow, new Rectangle((int)x - 1, (int)by - 5, tex.Width + 2, 8), Color.Black * 0.3f);
        sb.Draw(tex, new Vector2(x, by - tex.Height), Color.White);
    }
}
