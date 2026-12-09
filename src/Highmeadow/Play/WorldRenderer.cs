using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>Draws the meadow: ground first, then everything that stands up, sorted by depth.</summary>
public sealed class WorldRenderer
{
    enum Kind : byte { Object, Crop, Building, Player, Goat }

    struct Item
    {
        public float SortY;
        public Kind Kind;
        public int X, Y, Index;
    }

    readonly List<Item> _items = new();
    readonly Dictionary<int, float> _shake = new();

    static readonly Color TilledRim = new(60, 38, 24, 140);
    static readonly Color Foam = new(207, 234, 248, 200);
    static readonly Color WetEdge = new(30, 60, 90, 90);

    public void Shake(World w, int x, int y) => _shake[w.Idx(x, y)] = 0.25f;

    public void Update(float dt)
    {
        foreach (var k in _shake.Keys.ToList())
        {
            _shake[k] -= dt;
            if (_shake[k] <= 0) _shake.Remove(k);
        }
    }

    static (int X0, int Y0, int X1, int Y1) Range(World w, Vector2 cam, int extraBelow)
    {
        int x0 = Math.Max(0, (int)MathF.Floor(cam.X / 16) - 2);
        int y0 = Math.Max(0, (int)MathF.Floor(cam.Y / 16) - 1);
        int x1 = Math.Min(w.Width - 1, (int)MathF.Ceiling((cam.X + HighmeadowGame.ViewW) / 16) + 2);
        int y1 = Math.Min(w.Height - 1, (int)MathF.Ceiling((cam.Y + HighmeadowGame.ViewH) / 16) + extraBelow);
        return (x0, y0, x1, y1);
    }

    public void DrawGround(SpriteBatch sb, World w, int season, Vector2 cam, float time)
    {
        var (x0, y0, x1, y1) = Range(w, cam, 1);
        int waterFrame = (int)(time * 2.5f) % 4;
        bool winter = season == 3;

        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var g = w.GroundAt(tx, ty);
                if (g == Ground.Backdrop) continue;
                var pos = new Vector2(tx * 16 - MathF.Round(cam.X), ty * 16 - MathF.Round(cam.Y));
                switch (g)
                {
                    case Ground.Grass:
                    {
                        float n = Noise.Hash(tx, ty, 11);
                        int v = n < 0.1f ? 3 : (int)(n * 3) % 3;
                        float shade = 0.92f + Noise.Smooth(tx * 0.18f, ty * 0.18f, 3) * 0.08f;
                        sb.Draw(Sprites.Grass[season][v], pos, new Color(shade, shade, shade));
                        if (ty == w.Horizon) sb.Draw(Sprites.GrassLip[season], pos - new Vector2(0, 6), Color.White);
                        break;
                    }
                    case Ground.Path:
                        sb.Draw(Sprites.PathTile[season][(tx * 7 + ty * 3) % 2], pos, Color.White);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        break;
                    case Ground.Tilled:
                    {
                        var tex = w.IsWatered(tx, ty) ? Sprites.TilledWet : winter ? Sprites.TilledFrost : Sprites.TilledDry;
                        sb.Draw(tex, pos, Color.White);
                        if (w.GroundAt(tx, ty - 1) != Ground.Tilled) sb.Fill(pos.X, pos.Y, 16, 1, TilledRim);
                        if (w.GroundAt(tx, ty + 1) != Ground.Tilled) sb.Fill(pos.X, pos.Y + 15, 16, 1, TilledRim);
                        if (w.GroundAt(tx - 1, ty) != Ground.Tilled) sb.Fill(pos.X, pos.Y, 1, 16, TilledRim);
                        if (w.GroundAt(tx + 1, ty) != Ground.Tilled) sb.Fill(pos.X + 15, pos.Y, 1, 16, TilledRim);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        break;
                    }
                    case Ground.Water:
                    {
                        sb.Draw(winter ? Sprites.Ice : Sprites.Water[waterFrame], pos, Color.White);
                        var edge = winter ? new Color(240, 248, 255, 200) : Foam;
                        if (w.GroundAt(tx, ty - 1) != Ground.Water)
                        {
                            sb.Fill(pos.X, pos.Y, 16, 2, WetEdge);
                            sb.Fill(pos.X, pos.Y + 2, 16, 1, edge);
                        }
                        if (w.GroundAt(tx, ty + 1) != Ground.Water) sb.Fill(pos.X, pos.Y + 15, 16, 1, edge);
                        if (w.GroundAt(tx - 1, ty) != Ground.Water) sb.Fill(pos.X, pos.Y, 1, 16, edge);
                        if (w.GroundAt(tx + 1, ty) != Ground.Water) sb.Fill(pos.X + 15, pos.Y, 1, 16, edge);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        if (!winter && w.ObjectAt(tx, ty).Type == ObjType.Lilypad)
                        {
                            float bob = MathF.Sin(time * 1.5f + tx) * 0.6f;
                            sb.Draw(Sprites.Lilypad[w.ObjectAt(tx, ty).Variant % 3], pos + new Vector2(0, MathF.Round(bob)), Color.White);
                        }
                        break;
                    }
                }
            }
    }

    static void DrawFringes(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        if (w.GroundAt(tx, ty - 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][0], pos, Color.White);
        if (w.GroundAt(tx, ty + 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][1], pos, Color.White);
        if (w.GroundAt(tx - 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][2], pos, Color.White);
        if (w.GroundAt(tx + 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][3], pos, Color.White);
    }

    public void DrawStanding(SpriteBatch sb, GameState s, Vector2 cam, float time, Player? player, Goat? goat, bool brunoHere)
    {
        var w = s.World;
        int season = (int)s.Clock.Season;
        var (x0, y0, x1, y1) = Range(w, cam, 4);
        _items.Clear();

        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                int i = w.Idx(tx, ty);
                var o = w.Objects[i];
                if (!o.IsEmpty && o.Type != ObjType.Lilypad && !(o.Type == ObjType.Bench && o.Variant == 1))
                    _items.Add(new Item { SortY = (ty + 1) * 16 - (IsFlat(o.Type) ? 8 : 0), Kind = Kind.Object, X = tx, Y = ty, Index = i });
                if (w.Crops[i] != null)
                    _items.Add(new Item { SortY = (ty + 1) * 16 - 3, Kind = Kind.Crop, X = tx, Y = ty, Index = i });
            }
        for (int b = 0; b < w.Buildings.Count; b++)
        {
            var bd = w.Buildings[b];
            if (bd.X * 16 > cam.X + 500 || (bd.X + bd.W) * 16 < cam.X - 20) continue;
            _items.Add(new Item { SortY = (bd.Y + bd.H) * 16, Kind = Kind.Building, Index = b });
        }
        if (player != null) _items.Add(new Item { SortY = player.Pos.Y, Kind = Kind.Player });
        if (goat != null) _items.Add(new Item { SortY = goat.Pos.Y, Kind = Kind.Goat });

        _items.Sort((a, b) => a.SortY != b.SortY ? a.SortY.CompareTo(b.SortY) : a.Kind.CompareTo(b.Kind));

        var camR = new Vector2(MathF.Round(cam.X), MathF.Round(cam.Y));
        foreach (var it in _items)
        {
            switch (it.Kind)
            {
                case Kind.Object: DrawObject(sb, w, it.X, it.Y, season, camR, time, player); break;
                case Kind.Crop: DrawCrop(sb, w.Crops[it.Index]!, it.X, it.Y, camR); break;
                case Kind.Building: DrawBuilding(sb, w.Buildings[it.Index], season, camR, time, brunoHere); break;
                case Kind.Player: player!.Draw(sb, cam); break;
                case Kind.Goat: goat!.Draw(sb, cam); break;
            }
        }
    }

    static bool IsFlat(ObjType t) => t is ObjType.Weed or ObjType.Flower or ObjType.Twig or ObjType.Forage;

    void DrawObject(SpriteBatch sb, World w, int tx, int ty, int season, Vector2 cam, float time, Player? player)
    {
        int idx = w.Idx(tx, ty);
        var o = w.Objects[idx];
        float bx = tx * 16 - cam.X, by = (ty + 1) * 16 - cam.Y;
        float shake = _shake.TryGetValue(idx, out float st) ? MathF.Sin(st * 80) * 1.5f : 0;

        switch (o.Type)
        {
            case ObjType.Pine:
            case ObjType.Birch:
            {
                var tex = o.Type == ObjType.Pine ? Sprites.Pine[season][o.Variant % 3] : Sprites.Birch[season][o.Variant % 3];
                var pos = new Vector2(bx + 8 - 16 + MathF.Round(shake), by - 48 + 1);
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 2, (int)by - 6, 20, 8), Color.Black * 0.3f);
                float alpha = 1f;
                if (player != null && player.Pos.Y < (ty + 1) * 16 - 2)
                {
                    var canopy = new Rectangle(tx * 16 - 10, (ty + 1) * 16 - 46, 36, 38);
                    if (canopy.Intersects(player.Bounds)) alpha = 0.45f;
                }
                sb.Draw(tex, pos, Color.White * alpha);
                break;
            }
            case ObjType.Stump:
                sb.Draw(Sprites.Stump[o.Variant % 2], new Vector2(bx + MathF.Round(shake), by - 16), Color.White);
                break;
            case ObjType.Rock:
                sb.Draw(Sprites.Rock[season][o.Variant % 3], new Vector2(bx + MathF.Round(shake), by - 16), Color.White);
                break;
            case ObjType.Boulder:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 6, (int)by - 6, 28, 8), Color.Black * 0.3f);
                sb.Draw(Sprites.Boulder[season], new Vector2(bx - 4 + MathF.Round(shake), by - 22 + 1), Color.White);
                break;
            case ObjType.Weed:
                sb.Draw(Sprites.Weed[season][o.Variant % 3], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Flower:
                sb.Draw(Sprites.Flower[season][o.Variant % 4], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Twig:
                sb.Draw(Sprites.Twig[o.Variant % 2], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Bush:
                sb.Draw(Sprites.Bush[season][o.Variant % 2], new Vector2(bx + MathF.Round(shake), by - 16), Color.White);
                break;
            case ObjType.Fence:
                sb.Draw(Sprites.Fence[season], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Lantern:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx + 2, (int)by - 5, 12, 6), Color.Black * 0.3f);
                sb.Draw(Sprites.Lantern[season], new Vector2(bx, by - 32), Color.White);
                break;
            case ObjType.Bench:
                sb.Draw(Sprites.Bench[season], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Forage:
            {
                float bob = MathF.Round(MathF.Sin(time * 2 + tx * 1.3f) * 1f);
                sb.Draw(Gfx.Glow, new Rectangle((int)bx + 3, (int)by - 6, 10, 4), Color.Black * 0.3f);
                sb.Draw(Sprites.Icon(o.Item ?? "wild_leek"), new Vector2(bx, by - 17 + bob), Color.White);
                break;
            }
        }
    }

    static void DrawCrop(SpriteBatch sb, Crop c, int tx, int ty, Vector2 cam)
    {
        Texture2D tex = c.Dead ? Sprites.DeadCrop : Sprites.CropStages[c.CropId][c.IsMature ? 4 : Math.Min(3, c.Stage)];
        sb.Draw(tex, new Vector2(tx * 16 - cam.X, ty * 16 - 16 - cam.Y), Color.White);
    }

    static void DrawBuilding(SpriteBatch sb, Building b, int season, Vector2 cam, float time, bool brunoHere)
    {
        float left = b.X * 16 - cam.X, bottom = (b.Y + b.H) * 16 - cam.Y;
        switch (b.Kind)
        {
            case BuildingKind.Cabin:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, 76, 16), Color.Black * 0.3f);
                sb.Draw(Sprites.Cabin[season], new Vector2(left, bottom - 64), Color.White);
                break;
            case BuildingKind.Stall:
                sb.Draw(Sprites.StallBack[season], new Vector2(left, bottom - 48), Color.White);
                if (brunoHere)
                {
                    int frame = (time % 4) < 0.15f ? 1 : 0;
                    float sway = MathF.Round(MathF.Sin(time * 1.3f) * 0.6f);
                    sb.Draw(Sprites.Bruno, new Vector2(left + 16, bottom - 40 + sway), new Rectangle(frame * 16, 0, 16, 24), Color.White);
                }
                sb.Draw(Sprites.StallFront[season], new Vector2(left, bottom - 48), Color.White);
                break;
            case BuildingKind.ShippingBin:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 2, (int)bottom - 5, 20, 6), Color.Black * 0.3f);
                sb.Draw(Sprites.ShippingBin[season], new Vector2(left - 1, bottom - 18), Color.White);
                break;
            case BuildingKind.Well:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 2, (int)bottom - 7, 36, 9), Color.Black * 0.3f);
                sb.Draw(Sprites.Well[season], new Vector2(left, bottom - 40), Color.White);
                break;
        }
    }

    /// <summary>Warm window and lantern light, drawn additively after the night overlay.</summary>
    public static void DrawLights(SpriteBatch sb, World w, Vector2 cam, float night, float time)
    {
        if (night < 0.02f) return;
        var warm = new Color(255, 196, 120);
        var (x0, y0, x1, y1) = Range(w, cam, 4);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                if (w.ObjectAt(tx, ty).Type != ObjType.Lantern) continue;
                float flicker = 0.92f + 0.08f * MathF.Sin(time * 9 + tx * 3);
                var c = new Vector2(tx * 16 + 8 - cam.X, (ty + 1) * 16 - 24 - cam.Y);
                Light(sb, c, 70 * flicker, warm * (0.55f * night));
                Light(sb, c, 14, new Color(255, 230, 170) * (0.8f * night));
            }
        var cabin = w.FindBuilding(BuildingKind.Cabin);
        if (cabin != null)
        {
            float left = cabin.X * 16 - cam.X, top = (cabin.Y + cabin.H) * 16 - 64 - cam.Y;
            sb.Draw(Sprites.CabinGlow, new Vector2(left, top), Color.White * night);
            Light(sb, new Vector2(left + 19, top + 46), 56, warm * (0.45f * night));
            Light(sb, new Vector2(left + 39, top + 46), 30, warm * (0.35f * night));
            Light(sb, new Vector2(left + 49, top + 43), 26, warm * (0.5f * night));
            Light(sb, new Vector2(left + 32, top + 25), 18, warm * (0.4f * night));
        }
    }

    static void Light(SpriteBatch sb, Vector2 center, float radius, Color c) =>
        sb.Draw(Gfx.Glow, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), c);
}
