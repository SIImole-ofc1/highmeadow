using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>Something that walks around and is drawn in depth order with the trees and buildings.</summary>
public interface IActor
{
    /// <summary>World y of the feet: things further down the screen are drawn in front.</summary>
    float SortY { get; }

    void Draw(SpriteBatch sb, Vector2 cam);
}

/// <summary>Draws a map: ground first, then everything that stands up, sorted by depth.</summary>
public sealed class WorldRenderer
{
    enum Kind : byte { Object, Crop, Building, Actor }

    struct Item
    {
        public float SortY;
        public Kind Kind;
        public int X, Y, Index;
    }

    readonly List<Item> _items = new();
    readonly Dictionary<int, float> _shake = new();
    readonly Dictionary<int, float> _rustle = new(); // tall grass pushed aside by the farmer

    static readonly Color TilledRim = new(60, 38, 24, 140);
    static readonly Color Foam = new(207, 234, 248, 200);
    static readonly Color WetEdge = new(30, 60, 90, 90);
    static readonly Color LedgeDark = new(70, 60, 56), LedgeLight = new(120, 108, 96);
    static readonly Color Warm = new(255, 190, 115);

    public void Shake(World w, int x, int y) => _shake[w.Idx(x, y)] = 0.25f;

    public void Update(float dt, World w, Vector2 farmer)
    {
        foreach (var k in _shake.Keys.ToList())
        {
            _shake[k] -= dt;
            if (_shake[k] <= 0) _shake.Remove(k);
        }
        foreach (var k in _rustle.Keys.ToList())
        {
            _rustle[k] -= dt;
            if (_rustle[k] <= 0) _rustle.Remove(k);
        }
        int tx = (int)MathF.Floor(farmer.X / 16), ty = (int)MathF.Floor(farmer.Y / 16);
        if (w.InBounds(tx, ty) && w.ObjectAt(tx, ty).Type is ObjType.TallGrass or ObjType.Reed or ObjType.Fern)
            _rustle[w.Idx(tx, ty)] = 0.5f;
    }

    static (int X0, int Y0, int X1, int Y1) Range(World w, Vector2 cam, int extraBelow)
    {
        int x0 = Math.Max(0, (int)MathF.Floor(cam.X / 16) - 2);
        int y0 = Math.Max(0, (int)MathF.Floor(cam.Y / 16) - 1);
        int x1 = Math.Min(w.Width - 1, (int)MathF.Ceiling((cam.X + HighmeadowGame.ViewW) / 16) + 2);
        int y1 = Math.Min(w.Height - 1, (int)MathF.Ceiling((cam.Y + HighmeadowGame.ViewH) / 16) + extraBelow);
        return (x0, y0, x1, y1);
    }

    // ───────────────────────── Ground ─────────────────────────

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
                        if (w.LevelAt(tx, ty) > 0) shade = Math.Min(1, shade + 0.04f * w.LevelAt(tx, ty));
                        sb.Draw(Sprites.Grass[season][v], pos, new Color(shade, shade, shade));
                        if (ty == w.Horizon) sb.Draw(Sprites.GrassLip[season], pos - new Vector2(0, 6), Color.White);
                        break;
                    }
                    case Ground.Path:
                        sb.Draw(Sprites.PathTile[season][(tx * 7 + ty * 3) % 2], pos, Color.White);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        break;
                    case Ground.Sand:
                        sb.Draw(Sprites.Gravel[season][(tx * 5 + ty * 3) % 2], pos, Color.White);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        if (ty == w.Horizon) sb.Draw(Sprites.GrassLip[season], pos - new Vector2(0, 6), Color.White * 0.6f);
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
                    case Ground.Cliff:
                        sb.Draw(Sprites.Cliff[season][(int)(Noise.Hash(tx, ty, 21) * 3)], pos, Color.White);
                        break;
                    case Ground.Stairs:
                        sb.Draw(Sprites.Stairs[season], pos, Color.White);
                        break;
                    case Ground.Floor:
                        sb.Draw(Sprites.Floor[(tx + ty * 3) % 2], pos, Color.White);
                        if (w.GroundAt(tx, ty - 1) == Ground.Wall) sb.Fill(pos.X, pos.Y, 16, 4, Color.Black * 0.22f);
                        if (w.GroundAt(tx - 1, ty) == Ground.Wall) sb.Fill(pos.X, pos.Y, 3, 16, Color.Black * 0.16f);
                        if (w.IsInterior && (tx, ty) == WorldGen.RoomExit(w)) sb.Draw(Sprites.DoorMat, pos, Color.White);
                        break;
                    case Ground.Wall:
                        DrawWall(sb, w, tx, ty, pos);
                        break;
                }
                if (g is not (Ground.Cliff or Ground.Wall)) DrawLedges(sb, w, tx, ty, pos);
            }

        // Rugs lie flat on the floor, under everything else.
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var o = w.ObjectAt(tx, ty);
                if (o.Type != ObjType.Placed || o.Item is not { } id || !IsFlatPlaced(id)) continue;
                var tex = Sprites.Placed[id][0];
                var c = new Vector2(tx * 16 + 8 - MathF.Round(cam.X), ty * 16 + 8 - MathF.Round(cam.Y));
                sb.Draw(tex, new Vector2(c.X - tex.Width / 2, c.Y - tex.Height / 2), Color.White);
            }
    }

    static bool IsFlatPlaced(string id) => ItemDb.Exists(id) && ItemDb.Get(id).Place is { Flat: true };

    static void DrawWall(SpriteBatch sb, World w, int tx, int ty, Vector2 pos)
    {
        if (tx == 0 || tx == w.Width - 1)
        {
            sb.Draw(Sprites.WallSide, pos, Color.White);
            return;
        }
        if (ty == 0 || ty == w.Height - 1)
        {
            sb.Draw(Sprites.WallTop, pos, Color.White);
            return;
        }
        bool window = tx % 4 == 2 && w.ObjectAt(tx, ty + 1).Type != ObjType.Placed;
        sb.Draw(window ? Sprites.WallWindow : Sprites.WallFace, pos, Color.White);
    }

    /// <summary>The side edges of raised ground, where a plateau meets lower grass.</summary>
    static void DrawLedges(SpriteBatch sb, World w, int tx, int ty, Vector2 pos)
    {
        int level = w.LevelAt(tx, ty);
        bool Lower(int x, int y) => w.InBounds(x, y) && w.LevelAt(x, y) < level && w.GroundAt(x, y) is not (Ground.Cliff or Ground.Stairs);
        if (level > 0 && w.GroundAt(tx, ty) != Ground.Stairs)
        {
            if (Lower(tx - 1, ty))
            {
                sb.Fill(pos.X, pos.Y, 2, 16, LedgeDark);
                sb.Fill(pos.X + 2, pos.Y, 1, 16, LedgeLight);
            }
            if (Lower(tx + 1, ty))
            {
                sb.Fill(pos.X + 14, pos.Y, 2, 16, LedgeDark);
                sb.Fill(pos.X + 13, pos.Y, 1, 16, LedgeLight);
            }
        }
        // Shadows cast by higher ground beside or above this tile.
        int myLevel = w.GroundAt(tx, ty) == Ground.Cliff ? level - 1 : level;
        if (w.GroundAt(tx, ty - 1) == Ground.Cliff) sb.Fill(pos.X, pos.Y, 16, 5, Color.Black * 0.2f);
        if (w.LevelAt(tx - 1, ty) > myLevel && w.GroundAt(tx - 1, ty) is not (Ground.Cliff or Ground.Stairs) && w.GroundAt(tx, ty) != Ground.Stairs)
            sb.Fill(pos.X, pos.Y, 4, 16, Color.Black * 0.16f);
        if (w.LevelAt(tx + 1, ty) > myLevel && w.GroundAt(tx + 1, ty) is not (Ground.Cliff or Ground.Stairs) && w.GroundAt(tx, ty) != Ground.Stairs)
            sb.Fill(pos.X + 12, pos.Y, 4, 16, Color.Black * 0.16f);
    }

    static void DrawFringes(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        if (w.GroundAt(tx, ty - 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][0], pos, Color.White);
        if (w.GroundAt(tx, ty + 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][1], pos, Color.White);
        if (w.GroundAt(tx - 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][2], pos, Color.White);
        if (w.GroundAt(tx + 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][3], pos, Color.White);
    }

    // ───────────────────────── Things that stand up ─────────────────────────

    public void DrawStanding(SpriteBatch sb, GameState s, Vector2 cam, float time, IReadOnlyList<IActor> actors, Player? player, bool brunoHere)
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
                if (!o.IsEmpty && o.Type != ObjType.Lilypad && !(o.Type == ObjType.Bench && o.Variant == 1)
                    && !(o.Type == ObjType.Placed && o.Item != null && IsFlatPlaced(o.Item)))
                    _items.Add(new Item { SortY = (ty + 1) * 16 - (IsFlat(o) ? 8 : 0), Kind = Kind.Object, X = tx, Y = ty, Index = i });
                if (w.Crops[i] != null)
                    _items.Add(new Item { SortY = (ty + 1) * 16 - 3, Kind = Kind.Crop, X = tx, Y = ty, Index = i });
            }
        for (int b = 0; b < w.Buildings.Count; b++)
        {
            var bd = w.Buildings[b];
            if (bd.X * 16 > cam.X + HighmeadowGame.ViewW + 40 || (bd.X + bd.W) * 16 < cam.X - 40) continue;
            _items.Add(new Item { SortY = (bd.Y + bd.H) * 16, Kind = Kind.Building, Index = b });
        }
        for (int a = 0; a < actors.Count; a++)
            _items.Add(new Item { SortY = actors[a].SortY, Kind = Kind.Actor, Index = a });

        _items.Sort((a, b) => a.SortY != b.SortY ? a.SortY.CompareTo(b.SortY) : a.Kind.CompareTo(b.Kind));

        var camR = new Vector2(MathF.Round(cam.X), MathF.Round(cam.Y));
        foreach (var it in _items)
        {
            switch (it.Kind)
            {
                case Kind.Object: DrawObject(sb, w, it.X, it.Y, season, camR, time, player); break;
                case Kind.Crop: DrawCrop(sb, w.Crops[it.Index]!, it.X, it.Y, camR); break;
                case Kind.Building: DrawBuilding(sb, w.Buildings[it.Index], season, camR, time, brunoHere); break;
                case Kind.Actor: actors[it.Index].Draw(sb, camR); break;
            }
        }
    }

    static bool IsFlat(in WorldObject o) => o.Type is ObjType.Weed or ObjType.Flower or ObjType.Twig or ObjType.Forage or ObjType.Mushroom;

    void DrawObject(SpriteBatch sb, World w, int tx, int ty, int season, Vector2 cam, float time, Player? player)
    {
        int idx = w.Idx(tx, ty);
        var o = w.Objects[idx];
        float bx = tx * 16 - cam.X, by = (ty + 1) * 16 - cam.Y;
        float shake = _shake.TryGetValue(idx, out float st) ? MathF.Sin(st * 80) * 1.5f : 0;
        float sh = MathF.Round(shake);

        switch (o.Type)
        {
            case ObjType.Pine:
            case ObjType.Birch:
            {
                var tex = o.Type == ObjType.Pine ? Sprites.Pine[season][o.Variant % 3] : Sprites.Birch[season][o.Variant % 3];
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 2, (int)by - 6, 20, 8), Color.Black * 0.3f);
                sb.Draw(tex, new Vector2(bx - 8 + sh, by - 47), Color.White * CanopyAlpha(player, tx, ty, 36, 38));
                break;
            }
            case ObjType.Oak:
            {
                var tex = Sprites.Oak[season][o.Variant % 3];
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 8, (int)by - 7, 32, 10), Color.Black * 0.32f);
                sb.Draw(tex, new Vector2(bx - 12 + sh, by - 51), Color.White * CanopyAlpha(player, tx, ty, 44, 44));
                break;
            }
            case ObjType.Stump:
                sb.Draw(Sprites.Stump[o.Variant % 2], new Vector2(bx + sh, by - 16), Color.White);
                break;
            case ObjType.Rock:
                sb.Draw(Sprites.Rock[season][o.Variant % 3], new Vector2(bx + sh, by - 16), Color.White);
                break;
            case ObjType.Ore:
            {
                var frames = o.Item != null && Sprites.OreRock.TryGetValue(o.Item, out var f) ? f : Sprites.OreRock["coal"];
                sb.Draw(frames[o.Variant % frames.Length], new Vector2(bx + sh, by - 16), Color.White);
                break;
            }
            case ObjType.Boulder:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 6, (int)by - 6, 28, 8), Color.Black * 0.3f);
                sb.Draw(Sprites.Boulder[season], new Vector2(bx - 4 + sh, by - 21), Color.White);
                break;
            case ObjType.Weed:
                sb.Draw(Sprites.Weed[season][o.Variant % 3], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Flower:
                sb.Draw(Sprites.Flower[season][o.Variant % Sprites.Flower[season].Length], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.TallFlower:
            {
                float sway = MathF.Round(MathF.Sin(time * 1.6f + tx * 0.7f + ty) * 0.6f);
                sb.Draw(Sprites.TallFlower[season][o.Variant % 4], new Vector2(bx + sway, by - 28), Color.White);
                break;
            }
            case ObjType.TallGrass:
            {
                bool pushed = _rustle.ContainsKey(idx);
                int frame = pushed ? 1 : (MathF.Sin(time * 2.1f + tx * 0.9f + ty * 0.4f) > 0.2f ? 1 : 0);
                sb.Draw(Sprites.TallGrass[season][o.Variant % 3][frame], new Vector2(bx + (pushed ? 1 : 0), by - 20), Color.White);
                break;
            }
            case ObjType.Fern:
                sb.Draw(Sprites.Fern[season][o.Variant % 3], new Vector2(bx + (_rustle.ContainsKey(idx) ? 1 : 0), by - 16), Color.White);
                break;
            case ObjType.Reed:
            {
                float sway = MathF.Round(MathF.Sin(time * 1.3f + tx) * 0.7f);
                sb.Draw(Sprites.Reed[season][o.Variant % 3], new Vector2(bx + sway, by - 24), Color.White);
                break;
            }
            case ObjType.BerryBush:
                sb.Draw(Sprites.BerryBush[season][o.Hp > 0 ? 1 : 0], new Vector2(bx + sh, by - 16), Color.White);
                break;
            case ObjType.Log:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 6, (int)by - 5, 28, 7), Color.Black * 0.28f);
                sb.Draw(Sprites.Log[o.Variant % 2], new Vector2(bx - 4 + sh, by - 14), Color.White);
                break;
            case ObjType.Mushroom:
                sb.Draw(Sprites.Mushroom[o.Variant % 3], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Twig:
                sb.Draw(Sprites.Twig[o.Variant % 2], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Bush:
                sb.Draw(Sprites.Bush[season][o.Variant % 2], new Vector2(bx + sh, by - 16), Color.White);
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
            case ObjType.Placed:
                DrawPlaced(sb, o, bx, by, season, time, sh);
                break;
        }
    }

    static float CanopyAlpha(Player? player, int tx, int ty, int w, int h)
    {
        if (player == null || player.Pos.Y >= (ty + 1) * 16 - 2) return 1f;
        var canopy = new Rectangle(tx * 16 + 8 - w / 2, (ty + 1) * 16 - h - 8, w, h);
        return canopy.Intersects(player.Bounds) ? 0.45f : 1f;
    }

    static void DrawPlaced(SpriteBatch sb, WorldObject o, float bx, float by, int season, float time, float shake)
    {
        string id = o.Item ?? "";
        if (id == "fence")
        {
            sb.Draw(Sprites.Fence[season], new Vector2(bx, by - 16), Color.White);
            return;
        }
        if (!Sprites.Placed.TryGetValue(id, out var frames))
        {
            sb.Draw(Sprites.Icon(id), new Vector2(bx, by - 16), Color.White);
            return;
        }
        int frame = id == "gate" ? Math.Min(o.Variant, frames.Length - 1) : (int)(time * 6) % frames.Length;
        var tex = frames[frame];
        float x = bx + 8 - tex.Width / 2f + shake;
        if (id == "painting")
        {
            sb.Draw(tex, new Vector2(MathF.Round(x), by - 15), Color.White);
            return;
        }
        if (tex.Width > 12)
            sb.Draw(Gfx.Glow, new Rectangle((int)(bx + 8 - tex.Width / 2f), (int)by - 5, tex.Width, 7), Color.Black * 0.25f);
        sb.Draw(tex, new Vector2(MathF.Round(x), by - tex.Height), Color.White);
    }

    static void DrawCrop(SpriteBatch sb, Crop c, int tx, int ty, Vector2 cam)
    {
        Sprite tex = c.Dead ? Sprites.DeadCrop : Sprites.CropStages[c.CropId][c.IsMature ? 4 : Math.Min(3, c.Stage)];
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
            case BuildingKind.VillagerHouse:
            {
                var tex = Sprites.Cottage[Math.Clamp(b.Style, 0, Sprites.CottageStyles - 1)][season];
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, tex.Width + 12, 16), Color.Black * 0.3f);
                sb.Draw(tex, new Vector2(left, bottom - 64), Color.White);
                break;
            }
            case BuildingKind.House:
            case BuildingKind.Coop:
            case BuildingKind.Barn:
            {
                var (tex, height) = Sprites.BuildingSprite(b.Kind, season);
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, tex.Width + 12, 16), Color.Black * 0.3f);
                sb.Draw(tex, new Vector2(left, bottom - height), Color.White);
                break;
            }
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

    // ───────────────────────── Light ─────────────────────────

    /// <summary>Lamps, torches, fires, lit windows and glowing mushrooms on this map.</summary>
    public static void AddLights(Lights lights, World w, Vector2 cam, float night, float time)
    {
        var (x0, y0, x1, y1) = Range(w, cam, 6);
        x0 = Math.Max(0, x0 - 6);
        x1 = Math.Min(w.Width - 1, x1 + 6);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var o = w.ObjectAt(tx, ty);
                float flicker = 0.9f + 0.1f * MathF.Sin(time * 9 + tx * 3 + ty);
                var foot = new Vector2(tx * 16 + 8 - cam.X, (ty + 1) * 16 - cam.Y);
                switch (o.Type)
                {
                    case ObjType.Lantern:
                        lights.Add(foot - new Vector2(0, 24), 78 * flicker, Warm * night, 0.6f * night);
                        break;
                    case ObjType.Mushroom when o.Variant == 2:
                        lights.Add(foot - new Vector2(0, 6), 18, new Color(110, 190, 255) * night, 0.5f * night);
                        break;
                    case ObjType.Placed when o.Item != null && ItemDb.Exists(o.Item) && ItemDb.Get(o.Item).Place is { Light: > 0 } place:
                    {
                        float height = o.Item switch { "torch" => 20, "lamp_post" => 28, "floor_lamp" => 24, "fireplace" => 10, "furnace" => 6, _ => 8 };
                        bool fire = o.Item is "torch" or "campfire" or "fireplace" or "furnace";
                        float r = place.Light * (fire ? flicker : 1);
                        var col = fire ? new Color(255, 170, 90) : Warm;
                        // Indoors the lights burn all day; outside they only matter after dark.
                        float k = w.IsInterior ? 1 : Math.Max(night, 0.15f);
                        lights.Add(foot - new Vector2(0, height), r, col * k, (fire ? 0.7f : 0.5f) * k);
                        break;
                    }
                }
            }

        foreach (var b in w.Buildings)
        {
            if (b.Kind is not (BuildingKind.Cabin or BuildingKind.House or BuildingKind.VillagerHouse)) continue;
            float left = b.X * 16 - cam.X, top = (b.Y + b.H) * 16 - 64 - cam.Y;
            if (left < -120 || left > HighmeadowGame.ViewW + 60 || top < -120 || top > HighmeadowGame.ViewH + 40) continue;
            if (b.Kind == BuildingKind.Cabin)
            {
                lights.Add(new Vector2(left + 19, top + 46), 56, Warm * (0.9f * night), 0.35f * night);
                lights.Add(new Vector2(left + 49, top + 43), 30, Warm * (0.9f * night), 0.35f * night);
            }
            else if (b.Kind == BuildingKind.VillagerHouse)
            {
                float bottom = (b.Y + b.H) * 16 - cam.Y;
                lights.Add(new Vector2(left + 12, bottom - 22), 46, Warm * (0.85f * night), 0.32f * night);
                lights.Add(new Vector2(left + 53, bottom - 22), 46, Warm * (0.85f * night), 0.32f * night);
                lights.Add(new Vector2(left + 50, bottom - 16), 26, Warm * (0.8f * night), 0.4f * night);
            }
            else
            {
                float bottom = (b.Y + b.H) * 16 - cam.Y;
                lights.Add(new Vector2(left + 13, bottom - 23), 50, Warm * (0.9f * night), 0.35f * night);
                lights.Add(new Vector2(left + 53, bottom - 23), 50, Warm * (0.9f * night), 0.35f * night);
            }
        }
    }

    /// <summary>Things lit from inside: the cabin windows at night.</summary>
    public static void DrawGlowing(SpriteBatch sb, World w, Vector2 cam, float night)
    {
        if (night < 0.02f) return;
        foreach (var b in w.Buildings)
        {
            float left = b.X * 16 - cam.X, bottom = (b.Y + b.H) * 16 - cam.Y;
            if (b.Kind == BuildingKind.Cabin) sb.Draw(Sprites.CabinGlow, new Vector2(left, bottom - 64), Color.White * night);
            else if (b.Kind == BuildingKind.House) sb.Draw(Sprites.HouseGlow, new Vector2(left, bottom - 72), Color.White * night);
            else if (b.Kind == BuildingKind.VillagerHouse) sb.Draw(Sprites.CottageGlow, new Vector2(left, bottom - 64), Color.White * night);
        }
    }
}
