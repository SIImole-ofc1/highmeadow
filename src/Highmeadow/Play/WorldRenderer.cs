using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>Something that walks around and is drawn in depth order with the trees and buildings.</summary>
public interface IActor
{
    /// <summary>World y of the feet: things further down the screen are drawn in front.</summary>
    float SortY { get; }

    void Draw(SpriteBatch sb, Vector2 cam);
}

/// <summary>Draws a map: ground first, then everything that stands up, sorted by depth.</summary>
public sealed partial class WorldRenderer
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
    // Plants the farmer brushes through bend away like little springs, then wobble back upright.
    readonly Dictionary<int, Vector2> _bend = new();     // X: how far the top leans, in pixels; Y: how fast
    readonly Dictionary<int, float> _bendTarget = new();

    /// <summary>The farmer's feet, how fast they're moving and how high off the ground (set by the play scene).</summary>
    public Vector2 Feet, FeetVel;
    public float FeetZ = 99;

    static bool Bends(ObjType t) => t is ObjType.TallGrass or ObjType.Fern or ObjType.Reed or ObjType.TallFlower or ObjType.Flower;

    // Bushes someone walks through wobble like jelly: squashed down and shoved over as they push in, then
    // springing back up and wobbling to and fro until they settle. Sq: how squashed (below 0) or stretched;
    // Lean: how far the top leans, in pixels.
    struct Wobble { public float Sq, SqV, Lean, LeanV; }
    readonly Dictionary<int, Wobble> _jelly = new();
    readonly Dictionary<int, float> _jellyLean = new();
    HashSet<int> _inBush = new(), _wasInBush = new();

    /// <summary>How jelly the bushes are, 0 (they stand still) to 1 (Settings, Environment).</summary>
    public float Jelly = 0.6f;
    /// <summary>The other farmers walking about here: feet, how fast they're going, how high off the ground.</summary>
    public readonly List<(Vector2 Feet, Vector2 Vel, float Z)> Walkers = new();
    /// <summary>Bushes the farmer walked into this frame, and how hard (for the rustle).</summary>
    public float Rustle;

    static bool Jiggles(ObjType t) => t is ObjType.Bush or ObjType.BerryBush;

    /// <summary>How many bushes are wobbling right now.</summary>
    public int Wobbling => _jelly.Count;

    float Lean(int idx) => _bend.TryGetValue(idx, out var b) ? b.X : 0;

    static readonly Color TilledRim = new(60, 38, 24, 140);
    static readonly Color Foam = new(207, 234, 248, 200);
    static readonly Color WetEdge = new(30, 60, 90, 90);
    static readonly Color LedgeDark = new(70, 60, 56), LedgeLight = new(120, 108, 96);
    static readonly Color Warm = new(255, 190, 115);

    public void Shake(World w, int x, int y) => _shake[w.Idx(x, y)] = 0.25f;

    World? _keyedFor;
    int _keyedGrowth;

    public void Update(float dt, World w, Vector2 farmer)
    {
        TurnSails(dt);
        // Shakes and rustles are keyed by tile index, which moves when the valley grows west.
        if (_keyedFor != w || _keyedGrowth != w.Growth)
        {
            _shake.Clear();
            _bend.Clear();
            _jelly.Clear();
            _inBush.Clear();
            _wasInBush.Clear();
            _keyedFor = w;
            _keyedGrowth = w.Growth;
        }
        foreach (var k in _shake.Keys.ToList())
        {
            _shake[k] -= dt;
            if (_shake[k] <= 0) _shake.Remove(k);
        }
        UpdateBend(dt, w);
        UpdateJelly(dt, w);
        UpdateDoors(dt);
    }

    // ───────────────────────── Doors swinging ─────────────────────────

    /// <summary>
    /// Doors on the move: building id, how far open (0 shut, 1 wide), which way it's going, and how
    /// many seconds it takes all the way.
    /// </summary>
    readonly Dictionary<int, (float Open, bool Opening, float Time)> _doors = new();

    /// <summary>Sets a building's door (or portcullis) opening or shutting over time seconds; instantly puts it there at once.</summary>
    public void SwingDoor(int buildingId, bool open, bool instantly = false, float time = 0.28f)
    {
        float now = _doors.TryGetValue(buildingId, out var d) ? d.Open : 0;
        if (instantly) now = open ? 1 : 0;
        if (now <= 0 && !open) _doors.Remove(buildingId);
        else _doors[buildingId] = (now, open, Math.Max(0.05f, time));
    }

    /// <summary>Every door shut at once (a new world, a new day).</summary>
    public void ShutDoors() => _doors.Clear();

    void UpdateDoors(float dt)
    {
        if (_doors.Count == 0) return;
        foreach (var id in _doors.Keys.ToList())
        {
            var (k, opening, time) = _doors[id];
            k = Math.Clamp(k + (opening ? dt : -dt) / time, 0, 1);
            if (k <= 0 && !opening) _doors.Remove(id);
            else _doors[id] = (k, opening, time);
        }
    }

    /// <summary>
    /// A wooden door swung in: the dark room behind it, and the door itself (its own picture, window,
    /// planks and all) turning away on its hinge, narrower and darker the further it goes.
    /// </summary>
    void DrawOpenDoor(SpriteBatch sb, Building b, Vector2 cam, Sprite art)
    {
        if (!_doors.TryGetValue(b.Id, out var d) || d.Open <= 0) return;
        var o = Doorways.Opening(b);
        var r = new Rectangle((int)MathF.Ceiling(o.X - cam.X - 0.5f), (int)MathF.Ceiling(o.Y - cam.Y - 0.5f), o.Width, o.Height);
        float k = d.Open * d.Open * (3 - 2 * d.Open);
        // The room behind: dark, a little warmer toward the floor.
        sb.Fill(r, Hex(0x1E1512));
        sb.Fill(new Rectangle(r.X, r.Bottom - 4, r.Width, 4), Hex(0x2E2018));
        sb.Fill(new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Hex(0x3E2A1E));
        // Its shadow on the floor inside, swinging round with it.
        int lw = Math.Max(2, (int)MathF.Round(r.Width * MathF.Cos(k * 1.35f)));
        sb.Fill(new Rectangle(r.X + lw, r.Bottom - 2, Math.Max(0, (int)(r.Width * 0.6f * k)), 2), Color.Black * 0.4f);
        // The door, hinged on the left, seen more and more edge-on.
        var src = new Rectangle(o.X - b.X * World.Tile + Sprites.BuildingLeft(b.Kind), art.Height + (o.Y - (int)Doorways.WallFoot(b)), o.Width, o.Height);
        sb.Draw(art, new Rectangle(r.X, r.Y, lw, r.Height), src, Color.Lerp(Color.White, new Color(110, 100, 96), k));
        sb.Fill(new Rectangle(r.X + lw - 1, r.Y, 1, r.Height), Color.White * (0.12f * (1 - k)));
    }

    /// <summary>
    /// A castle's portcullis drawn up into the gate's arch, a little slower at first as the chains take
    /// its weight; shutting, it drops.
    /// </summary>
    void DrawPortcullis(SpriteBatch sb, Building b, Vector2 cam)
    {
        if (!_doors.TryGetValue(b.Id, out var d) || d.Open <= 0) return;
        var at = Sprites.PortcullisAt;
        var r = new Rectangle((int)MathF.Ceiling(b.X * World.Tile + at.X - cam.X - 0.5f),
            (int)MathF.Ceiling(Doorways.WallFoot(b) + at.Y - cam.Y - 0.5f), at.Width, at.Height);
        float k = d.Opening ? d.Open * d.Open : d.Open;
        int lift = (int)MathF.Round(k * (at.Height - 2));
        sb.Draw(Sprites.CastleGateBack, new Vector2(r.X, r.Y), Color.White);
        // Its top slides up into the slot over the arch, out of sight.
        sb.Draw(Sprites.Portcullis, new Vector2(r.X, r.Y), new Rectangle(0, lift, at.Width, at.Height - lift), Color.White);
    }

    void UpdateJelly(float dt, World w)
    {
        Rustle = 0;
        if (Jelly <= 0)
        {
            _jelly.Clear();
            _wasInBush.Clear();
            return;
        }
        (_inBush, _wasInBush) = (_wasInBush, _inBush);
        _inBush.Clear();
        _jellyLean.Clear();
        PushBushes(w, Feet, FeetVel, FeetZ, true);
        foreach (var (feet, vel, z) in Walkers) PushBushes(w, feet, vel, z, false);
        // Walking out the far side lets it spring up tall.
        foreach (int k in _wasInBush)
            if (!_inBush.Contains(k) && _jelly.TryGetValue(k, out var j))
            {
                j.SqV += 2.6f * Jelly;
                _jelly[k] = j;
            }
        if (_jelly.Count == 0) return;
        // A soft spring: the more jelly, the less it's damped and the longer it wobbles.
        float damp = MathHelper.Lerp(18, 2.6f, Jelly), stiff = 190;
        foreach (var k in _jelly.Keys.ToList())
        {
            var j = _jelly[k];
            bool inside = _inBush.Contains(k);
            float sqTo = inside ? -0.1f * Jelly : 0, leanTo = _jellyLean.TryGetValue(k, out float lt) ? lt : 0;
            float steps = MathF.Ceiling(dt / 0.008f), h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                j.SqV += (stiff * (sqTo - j.Sq) - damp * j.SqV) * h;
                j.Sq = Math.Clamp(j.Sq + j.SqV * h, -0.42f, 0.42f);
                j.LeanV += (stiff * 0.7f * (leanTo - j.Lean) - damp * j.LeanV) * h;
                j.Lean = Math.Clamp(j.Lean + j.LeanV * h, -7, 7);
            }
            if (!inside && MathF.Abs(j.Sq) < 0.006f && MathF.Abs(j.SqV) < 0.05f && MathF.Abs(j.Lean) < 0.08f && MathF.Abs(j.LeanV) < 0.4f) _jelly.Remove(k);
            else _jelly[k] = j;
        }
    }

    /// <summary>Someone on their feet among the bushes: the ones they're in are pushed aside, and a bush walked into squashes.</summary>
    void PushBushes(World w, Vector2 feet, Vector2 vel, float z, bool farmer)
    {
        if (z >= 8) return;
        int fx = (int)MathF.Floor(feet.X / 16), fy = (int)MathF.Floor(feet.Y / 16);
        for (int y = fy - 1; y <= fy + 1; y++)
            for (int x = fx - 1; x <= fx + 1; x++)
            {
                if (!w.InBounds(x, y) || !Jiggles(w.ObjectAt(x, y).Type)) continue;
                float dx = x * 16 + 8 - feet.X, dy = y * 16 + 10 - feet.Y;
                if (MathF.Abs(dx) >= 13 || MathF.Abs(dy) >= 9) continue;
                int idx = w.Idx(x, y);
                float side = MathF.Abs(dx) < 1.5f ? MathF.Sign(vel.X) : MathF.Sign(dx);
                float push = (13 - MathF.Abs(dx)) / 13;
                _jellyLean[idx] = side * push * 3.2f * Jelly + Math.Clamp(vel.X * 0.012f, -1.2f, 1.2f) * Jelly;
                if (!_inBush.Add(idx) || _wasInBush.Contains(idx)) continue;
                // Just walked in: a squash, and a shove the way they're going.
                var j = _jelly.TryGetValue(idx, out var e) ? e : default;
                float speed = vel.Length();
                j.SqV -= (3.8f + speed * 0.032f) * Jelly;
                j.LeanV += (vel.X * 0.14f + side * 4) * Jelly;
                _jelly[idx] = j;
                if (farmer) Rustle = Math.Max(Rustle, Math.Clamp(0.4f + speed / 160f, 0, 1));
            }
    }

    /// <summary>A bush, wobbling if someone has been through it: squashed or stretched from its roots, its top leaning.</summary>
    void DrawJelly(SpriteBatch sb, Sprite tex, Vector2 at, int idx, float foot)
    {
        if (!_jelly.TryGetValue(idx, out var j) || (MathF.Abs(j.Sq) < 0.015f && MathF.Abs(j.Lean) < 0.35f))
        {
            Stand(sb, tex, at, 0, Color.White, foot);
            return;
        }
        Sun.Cast(sb, tex, at, foot, 1);
        float sy = 1 + j.Sq, sx = 1 - j.Sq * 0.85f;
        int h = tex.Height, wd = tex.Width;
        float bottom = at.Y + h, mid = at.X + wd / 2f;
        for (int y = 0; y < h; y++)
        {
            float k = 1 - (y + 0.5f) / h; // 1 at the top, 0 at the roots
            float off = MathF.Round(j.Lean * MathF.Pow(k, 1.2f));
            // The roots hold: the bottom rows spread less than the top.
            float rx = 1 + (sx - 1) * (0.4f + 0.6f * k);
            var pos = new Vector2(MathF.Round(mid - wd * rx / 2 + off), bottom - (h - y) * sy);
            sb.Draw(tex, pos, new Rectangle(0, y, wd, 1), Color.White, 0, Vector2.Zero, new Vector2(rx, sy), SpriteEffects.None, 0);
        }
    }

    void UpdateBend(float dt, World w)
    {
        _bendTarget.Clear();
        if (FeetZ < 8)
        {
            int fx = (int)MathF.Floor(Feet.X / 16), fy = (int)MathF.Floor(Feet.Y / 16);
            for (int y = fy - 1; y <= fy + 1; y++)
                for (int x = fx - 1; x <= fx + 1; x++)
                {
                    if (!w.InBounds(x, y) || !Bends(w.ObjectAt(x, y).Type)) continue;
                    float dx = x * 16 + 8 - Feet.X, dy = y * 16 + 12 - Feet.Y, reach = 11;
                    if (MathF.Abs(dx) >= reach || MathF.Abs(dy) >= 9) continue;
                    // Pushed away from the farmer, harder the closer they are, and dragged along the way they're going.
                    float side = MathF.Abs(dx) < 1.5f ? (FeetVel.X < 0 ? -1 : 1) : MathF.Sign(dx);
                    float push = (reach - MathF.Abs(dx)) / reach;
                    float target = side * push * 3.5f + Math.Clamp(FeetVel.X * 0.015f, -1.5f, 1.5f);
                    int idx = w.Idx(x, y);
                    _bendTarget[idx] = target;
                    // Walking into it gives it a flick.
                    if (!_bend.ContainsKey(idx)) _bend[idx] = new Vector2(0, FeetVel.X * 0.08f);
                }
        }
        if (_bend.Count == 0) return;
        foreach (var k in _bend.Keys.ToList())
        {
            var b = _bend[k];
            float t = _bendTarget.TryGetValue(k, out float tt) ? tt : 0;
            float steps = MathF.Ceiling(dt / 0.008f), h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                b.Y += (170f * (t - b.X) - 7f * b.Y) * h;   // a springy stem, lightly damped
                b.X = Math.Clamp(b.X + b.Y * h, -5, 5);
            }
            if (t == 0 && MathF.Abs(b.X) < 0.05f && MathF.Abs(b.Y) < 0.3f) _bend.Remove(k);
            else _bend[k] = b;
        }
    }

    /// <summary>Draws a plant leaning over by bend pixels at the top, its root staying put, one row at a time.</summary>
    static void DrawBent(SpriteBatch sb, Sprite s, Vector2 pos, float bend, Color c)
    {
        if (MathF.Abs(bend) < 0.5f) { sb.Draw(s, pos, c); return; }
        int h = s.Height;
        for (int y = 0; y < h; y++)
        {
            float k = 1 - (y + 0.5f) / h;
            float off = MathF.Round(bend * MathF.Pow(k, 1.3f));
            sb.Draw(s, new Vector2(pos.X + off, pos.Y + y), new Rectangle(0, y, s.Width, 1), c);
        }
    }

    static (int X0, int Y0, int X1, int Y1) Range(World w, Vector2 cam, int extraBelow)
    {
        int x0 = Math.Max(w.MinX, (int)MathF.Floor(cam.X / 16) - 2);
        int y0 = Math.Max(0, (int)MathF.Floor(cam.Y / 16) - 1);
        int x1 = Math.Min(w.Width - 1, (int)MathF.Ceiling((cam.X + HighmeadowGame.ViewW) / 16) + 2);
        int y1 = Math.Min(w.Height - 1, (int)MathF.Ceiling((cam.Y + HighmeadowGame.ViewH) / 16) + extraBelow);
        return (x0, y0, x1, y1);
    }

    // ───────────────────────── Ground ─────────────────────────

    /// <summary>Melting snow, buds and blossom, bare trees and fallen leaves for the current day.</summary>
    public SeasonLook Look;

    public void DrawGround(SpriteBatch sb, World w, int season, Vector2 cam, float time)
    {
        if (w.IsShop)
        {
            DrawShopRoom(sb, w, season, cam, time); // (its floor and walls are one picture)
            return;
        }
        if (w.IsHome)
        {
            DrawHomeRoom(sb, w, season, cam, time);
            return;
        }
        if (w.IsOwnHouse && House is { } house && house.Id == w.BuildingId)
        {
            DrawOwnHouse(sb, w, house, season, cam, time);
            var (l, t, r, d) = Range(w, cam, 1);
            DrawFlats(sb, w, l, t, r, d, cam, time);
            return;
        }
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
                        sb.Draw(Sprites.Grass[season][v], pos, GrassTint(w.IsInterior ? Biome.Meadow : w.Layout.BiomeAt(tx), shade));
                        if (ty == w.Horizon) sb.Draw(Sprites.GrassLip[season], pos - new Vector2(0, 6), Color.White);
                        if (!w.IsInterior) DrawSeasonCover(sb, w, tx, ty, pos, shade);
                        break;
                    }
                    case Ground.Path:
                        DrawRoad(sb, w, tx, ty, pos, season);
                        if (!DrawKerb(sb, w, tx, ty, pos, season)) DrawFringes(sb, w, tx, ty, pos, season);
                        break;
                    case Ground.Sand:
                        sb.Draw(Sprites.Gravel[season][Mod(tx * 5 + ty * 3, 2)], pos, Color.White);
                        DrawFringes(sb, w, tx, ty, pos, season);
                        if (ty == w.Horizon) sb.Draw(Sprites.GrassLip[season], pos - new Vector2(0, 6), Color.White * 0.6f);
                        break;
                    case Ground.Tilled:
                    {
                        var tex = w.IsWatered(tx, ty) ? Sprites.TilledWet : winter && !w.IsHeated(tx, ty) && !w.EverBlooms(tx, ty) ? Sprites.TilledFrost : Sprites.TilledDry;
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
                        if (!winter) DrawWaves(sb, w, tx, ty, pos, time);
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
                    case Ground.Floor when w.IsDungeon:
                    {
                        int theme = Math.Clamp(w.Theme - 1, 0, 1);
                        if ((tx, ty) == WorldGen.RoomExit(w)) sb.Draw(Sprites.DungeonExit[theme], pos, Color.White);
                        else sb.Draw(Sprites.DungeonFloor[theme][(int)(Noise.Hash(tx, ty, 17) * 4) & 3], pos, Color.White);
                        if (w.GroundAt(tx, ty - 1) == Ground.Wall) sb.Fill(pos.X, pos.Y, 16, 5, Color.Black * 0.3f);
                        if (w.GroundAt(tx - 1, ty) == Ground.Wall) sb.Fill(pos.X, pos.Y, 3, 16, Color.Black * 0.22f);
                        if (w.GroundAt(tx + 1, ty) == Ground.Wall) sb.Fill(pos.X + 13, pos.Y, 3, 16, Color.Black * 0.22f);
                        break;
                    }
                    case Ground.Wall when w.IsDungeon:
                        DrawDungeonWall(sb, w, tx, ty, pos);
                        break;
                    case Ground.Floor:
                        sb.Draw(w.IsGreenhouse ? Sprites.GlassFloor[(int)(Noise.Hash(tx, ty, 23) * 3) % 3] : Sprites.Floor[Mod(tx + ty * 3, 2)], pos, Color.White);
                        if (w.GroundAt(tx, ty - 1) == Ground.Wall) sb.Fill(pos.X, pos.Y, 16, 4, Color.Black * 0.22f);
                        if (w.GroundAt(tx - 1, ty) == Ground.Wall) sb.Fill(pos.X, pos.Y, 3, 16, Color.Black * 0.16f);
                        if (w.IsInterior && (tx, ty) == WorldGen.RoomExit(w)) sb.Draw(Sprites.DoorMat, pos, Color.White);
                        break;
                    case Ground.Wall:
                        if (w.IsGreenhouse) DrawGlassWall(sb, w, tx, ty, pos, season);
                        else DrawWall(sb, w, tx, ty, pos);
                        break;
                }
                if (g is not (Ground.Cliff or Ground.Wall)) DrawLedges(sb, w, tx, ty, pos);
            }

        // Rings on the water, under the bridges.
        if (Ripples != null && !w.IsInterior) Ripples.Draw(sb, w, cam);
        DrawFlats(sb, w, x0, y0, x1, y1, cam, time);
    }

    /// <summary>Rugs, laid floors and pipes lie flat on the ground, under everything else.</summary>
    void DrawFlats(SpriteBatch sb, World w, int x0, int y0, int x1, int y1, Vector2 cam, float time)
    {
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var o = w.ObjectAt(tx, ty);
                if (o.Type != ObjType.Placed || o.Item is not { } id || !IsFlatPlaced(id)) continue;
                var frames = Sprites.Placed[id];
                var tex = id == Irrigation.Pipe ? frames[o.Variant & 15] : frames.Length >= 16 ? frames[w.JoinMask(tx, ty, id)] : frames[0];
                var c = new Vector2(tx * 16 + 8 - MathF.Round(cam.X), ty * 16 + 8 - MathF.Round(cam.Y));
                sb.Draw(tex, new Vector2(c.X - tex.Width / 2, c.Y - tex.Height / 2), Color.White);
                if (id == Irrigation.Pipe && Irrigation.IsWet(o)) DrawChannelWater(sb, o.Variant & 15, tx, ty, c - new Vector2(8, 8), time);
            }
    }

    /// <summary>The scene's rings on the water, drawn with the ground.</summary>
    public Ripples? Ripples;

    static readonly Color DeepTint = new(18, 52, 104), ShallowTint = new(150, 214, 220);
    static readonly Color Crest = new(222, 242, 255), Trough = new(40, 92, 150), Glint = new(255, 255, 240);

    /// <summary>
    /// Life on the water: deep water darker and the shallows lighter, wave crests rolling slowly
    /// across in broken lines, foam lapping in and out along the banks, and the sun glinting.
    /// </summary>
    void DrawWaves(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, float time)
    {
        bool shallow = w.IsShallow(tx, ty);
        if (shallow) sb.Fill(pos.X, pos.Y, 16, 16, ShallowTint * 0.08f);
        else
        {
            // Deep water darkens toward its middle, fading in from the sides that meet the shallows.
            sb.Fill(pos.X, pos.Y, 16, 16, DeepTint * 0.1f);
            bool n = !w.IsShallow(tx, ty - 1), e = !w.IsShallow(tx + 1, ty), so = !w.IsShallow(tx, ty + 1), we = !w.IsShallow(tx - 1, ty);
            int l = we ? 0 : 4, r = e ? 16 : 12, t = n ? 0 : 4, b2 = so ? 16 : 12;
            sb.Fill(pos.X + l, pos.Y + t, r - l, b2 - t, DeepTint * 0.08f);
            if (r - l > 4 && b2 - t > 4) sb.Fill(pos.X + l + (we ? 0 : 2), pos.Y + t + (n ? 0 : 2), r - l - (we ? 0 : 2) - (e ? 0 : 2), b2 - t - (n ? 0 : 2) - (so ? 0 : 2), DeepTint * 0.05f);
        }

        // Crests: each one a line across the whole lake that travels down it, wobbling, broken into dashes.
        const float Gap = 22, Drift = 6.5f;
        for (int sx = 0; sx < 16; sx += 4)
        {
            float wx = tx * 16 + sx;
            float bend = 4 * MathF.Sin(wx * 0.07f + time * 0.4f) + 2 * MathF.Sin(wx * 0.19f - time * 0.7f);
            float baseY = time * Drift + bend;
            int m0 = (int)MathF.Floor((ty * 16 - baseY) / Gap), m1 = (int)MathF.Floor((ty * 16 + 16 - baseY) / Gap);
            for (int m = m0; m <= m1; m++)
            {
                float cy = m * Gap + baseY - ty * 16;
                if (cy < 0 || cy >= 15) continue;
                if (Noise.Hash((int)MathF.Floor(wx / 4), m, 733) < 0.34f) continue;   // the breaks between dashes
                float a = 0.55f + 0.3f * MathF.Sin(time * 0.9f + m * 1.7f + wx * 0.03f);
                if (a <= 0.05f) continue;
                int py = (int)cy;
                sb.Fill(pos.X + sx, pos.Y + py, 4, 1, Crest * a);
                sb.Fill(pos.X + sx + 1, pos.Y + py - 1, 2, 1, Crest * (a * 0.45f));
                sb.Fill(pos.X + sx, pos.Y + py + 1, 4, 1, Trough * (a * 0.55f));
            }
        }

        // Foam lapping up the banks and back.
        float lap = 0.5f + 0.5f * MathF.Sin(time * 2.1f + tx * 0.9f + ty * 1.3f);
        int reach = (int)MathF.Round(lap * 2);
        var foam = Crest * (0.35f + 0.35f * lap);
        if (Shore(w, tx, ty - 1)) sb.Fill(pos.X, pos.Y + 4 + reach, 16, 1, foam);
        if (Shore(w, tx, ty + 1)) sb.Fill(pos.X, pos.Y + 13 - reach, 16, 1, foam);
        if (Shore(w, tx - 1, ty)) sb.Fill(pos.X + 2 + reach, pos.Y, 1, 16, foam);
        if (Shore(w, tx + 1, ty)) sb.Fill(pos.X + 13 - reach, pos.Y, 1, 16, foam);

        // A glint now and then, swelling and fading where the sun catches a wave.
        float slot = time * 1.4f + Noise.Hash(tx, ty, 737) * 9;
        int b = (int)MathF.Floor(slot);
        if (Noise.Hash(tx, ty, b) < 0.16f)
        {
            float f = MathF.Sin((slot - b) * MathF.PI);
            int gx = 3 + (int)(Noise.Hash(tx, b, 739) * 10), gy = 3 + (int)(Noise.Hash(b, ty, 741) * 10);
            sb.Fill(pos.X + gx, pos.Y + gy, 1, 1, Glint * f);
            if (f > 0.6f)
            {
                var arm = Glint * (f - 0.5f);
                sb.Fill(pos.X + gx - 1, pos.Y + gy, 1, 1, arm);
                sb.Fill(pos.X + gx + 1, pos.Y + gy, 1, 1, arm);
                sb.Fill(pos.X + gx, pos.Y + gy - 1, 1, 1, arm);
                sb.Fill(pos.X + gx, pos.Y + gy + 1, 1, 1, arm);
            }
        }
    }

    static bool Shore(World w, int x, int y) => w.InBounds(x, y) && w.GroundAt(x, y) is not (Ground.Water or Ground.Backdrop);

    /// <summary>Water running along a channel, with glints that drift with the flow from tile to tile.</summary>
    static void DrawChannelWater(SpriteBatch sb, int mask, int tx, int ty, Vector2 at, float time)
    {
        int flow = (int)(time * 9);
        foreach (var r in Sprites.ChannelInside(mask))
        {
            sb.Fill(at.X + r.X, at.Y + r.Y, r.Width, r.Height, Sprites.ChannelWater);
            bool across = r.Width > r.Height;
            if (across)
            {
                sb.Fill(at.X + r.X, at.Y + r.Y, r.Width, 1, Sprites.ChannelWaterTop);
                for (int x = r.X; x < r.Right; x++)
                    if ((tx * 16 + x - flow) % 7 == 0) sb.Fill(at.X + x, at.Y + r.Y + 1, 2, 1, Sprites.ChannelGlint * 0.85f);
            }
            else
            {
                sb.Fill(at.X + r.X, at.Y + r.Y, 1, r.Height, Sprites.ChannelWaterTop);
                for (int y = r.Y; y < r.Bottom; y++)
                    if ((ty * 16 + y - flow) % 7 == 0) sb.Fill(at.X + r.X + 2, at.Y + y, 1, 2, Sprites.ChannelGlint * 0.85f);
            }
        }
    }

    /// <summary>Set by the scene while sprinklers are spraying, so their nozzles turn.</summary>
    public static bool SprinklersOn { get; set; }

    /// <summary>A remainder that is never negative, for columns west of the first valley.</summary>
    static int Mod(int a, int m) => (a % m + m) % m;

    static bool IsFlatPlaced(string id) => ItemDb.Exists(id) && ItemDb.Get(id).Place is { Flat: true };

    /// <summary>A wall or hedge: drawn with the frame that joins it to its neighbours.</summary>
    static bool IsJoinedWall(string? id) =>
        id != null && ItemDb.Exists(id) && ItemDb.Get(id).Place is { Joins: true, Flat: false } && Sprites.Placed.ContainsKey(id);

    static void DrawWall(SpriteBatch sb, World w, int tx, int ty, Vector2 pos)
    {
        if (tx == w.MinX || tx == w.Width - 1)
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

    /// <summary>
    /// Inside a castle or crypt: a wall shows its stone face where floor lies below it, and
    /// elsewhere the dark top of the masonry, rimmed where it meets the rooms.
    /// </summary>
    static void DrawDungeonWall(SpriteBatch sb, World w, int tx, int ty, Vector2 pos)
    {
        int theme = Math.Clamp(w.Theme - 1, 0, 1);
        bool Open(int x, int y) => w.InBounds(x, y) && w.GroundAt(x, y) != Ground.Wall;
        if (Open(tx, ty + 1))
        {
            sb.Draw(Sprites.DungeonWallFace[theme][(int)(Noise.Hash(tx, ty, 19) * 3) % 3], pos, Color.White);
            return;
        }
        sb.Draw(Sprites.DungeonWallTop[theme], pos, Color.White);
        var rim = theme == 0 ? new Color(120, 116, 132) : new Color(96, 92, 84);
        if (Open(tx, ty - 1)) sb.Fill(pos.X, pos.Y, 16, 2, rim);
        if (Open(tx - 1, ty) || Open(tx - 1, ty + 1)) sb.Fill(pos.X, pos.Y, 2, 16, rim);
        if (Open(tx + 1, ty) || Open(tx + 1, ty + 1)) sb.Fill(pos.X + 14, pos.Y, 2, 16, rim);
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

    // ───────────────────────── Roads: a surface that suits the place ─────────────────────────

    World? _roadWorld;
    int _roadVillages = -1;
    /// <summary>Columns of the valley where the road runs through a village, and is cobbled.</summary>
    bool[] _cobbled = Array.Empty<bool>();
    /// <summary>Paved places off the road: the home village's square round its fountain and the front of the market stand.</summary>
    readonly List<TileRect> _paved = new();

    enum RoadLook { Track, Dirt, Cobble, Flags, Mud, Tiles, Slabs }

    /// <summary>What the farmer has had laid with stone in the home village (see <see cref="VillageWorks.Paving"/>), from which column to which, and what colour the stone is there.</summary>
    int _laid = -1;
    (int From, int To) _stretch;
    Color _stoneTint = Color.White;

    /// <summary>Set by the scene, before the ground is drawn.</summary>
    public int Paving;

    /// <summary>The stone of the country the village is built like.</summary>
    static Color StoneOf(int region) => region switch
    {
        HouseStyles.German => new Color(255, 236, 224),
        HouseStyles.Mediterranean => new Color(255, 226, 202),
        HouseStyles.Ukrainian => new Color(255, 244, 222),
        HouseStyles.Nordic or HouseStyles.Dutch => new Color(224, 232, 246),
        HouseStyles.Alpine => new Color(236, 240, 244),
        _ => Color.White,
    };

    RoadLook LookOf(World w, int tx, int ty)
    {
        if (w.IsInterior || w.IsDungeon) return RoadLook.Track;
        int r = w.Layout.RoadAt(tx);
        if (_roadWorld != w || _roadVillages != w.Layout.Villages.Count || _laid != Paving)
        {
            _roadWorld = w;
            _roadVillages = w.Layout.Villages.Count;
            _laid = Paving;
            _stretch = VillageWorks.Stretch(w) ?? (0, 0);
            _stoneTint = StoneOf(w.Layout.Villages.FirstOrDefault(v => v.Home)?.Region ?? -1);
            _paved.Clear();
            foreach (var b in w.Buildings)
            {
                if (b.Kind == BuildingKind.Fountain) _paved.Add(new TileRect(b.X - 2, b.Y - 1, 6, 4));
                if (b.Kind == BuildingKind.Stall && w.Layout.InVillage) _paved.Add(new TileRect(b.X - 2, b.Y - 1, 7, 4));
                if (b.Kind == BuildingKind.ShippingBin && b.W >= 3) _paved.Add(new TileRect(b.X - 1, b.Y + b.H, b.W + 2, 1));
            }
            _cobbled = new bool[w.Width];
            foreach (var b in w.Buildings.Where(b => b is { Kind: BuildingKind.ShippingBin, W: >= 3 } or { Kind: BuildingKind.Fountain }))
                // (Past the fountain as far as the merchants' wagons pull up.)
                for (int x = Math.Max(0, b.X - 4); x < Math.Min(w.Width, b.X + b.W + (b.Kind == BuildingKind.Fountain && w.Layout.InVillage ? 14 : 4)); x++) _cobbled[x] = true;
            foreach (var v in w.Layout.Villages)
            {
                if (v.Houses.Count < 2) continue;
                foreach (int id in v.Houses)
                    if (w.BuildingById(id) is { } b)
                        for (int x = Math.Max(0, b.X - 3); x < Math.Min(w.Width, b.X + b.W + 3); x++) _cobbled[x] = true;
            }
        }
        if (_laid > 0 && tx >= _stretch.From && tx < _stretch.To)
        {
            if (ty == r || ty == r + 1) { if ((_laid & 1) != 0) return RoadLook.Tiles; }
            else if ((_laid & 2) != 0 && ty > r - 14 && ty < r + 8) return RoadLook.Slabs;
        }
        if (ty != r && ty != r + 1) return _paved.Any(p => p.Contains(tx, ty)) ? RoadLook.Cobble : RoadLook.Track;
        if (tx >= 0 && tx < _cobbled.Length && _cobbled[tx]) return RoadLook.Cobble;
        return w.Layout.BiomeAt(tx) switch
        {
            Biome.Highlands or Biome.Quarry => RoadLook.Flags,
            Biome.Marsh => RoadLook.Mud,
            _ => RoadLook.Dirt,
        };
    }

    /// <summary>Surfaces that look alike underfoot: a farm track and the dirt road are the same earth.</summary>
    static int Plain(RoadLook l) => l is RoadLook.Track or RoadLook.Dirt ? 0 : (int)l;
    /// <summary>Which side of a seam draws the blend: the harder surface lets the softer one creep over it.</summary>
    static int Rank(RoadLook l) => l switch { RoadLook.Tiles => 5, RoadLook.Slabs => 4, RoadLook.Cobble => 3, RoadLook.Flags => 2, RoadLook.Mud => 1, _ => 0 };

    /// <summary>
    /// A path tile: the trodden dirt of farm tracks, and along the valley road cobbles through the villages,
    /// flagstones over the high ground, churned mud in the marsh and plain trodden earth everywhere else.
    /// </summary>
    (Sprite Tex, Color Tint) Surface(RoadLook look, int season, int v) => look switch
    {
        RoadLook.Tiles => (Sprites.RoadTiles[season][v], _stoneTint),
        RoadLook.Slabs => (Sprites.RoadSlabs[season][v], _stoneTint),
        RoadLook.Cobble => (Sprites.RoadCobble[season][v], Color.White),
        RoadLook.Flags => (Sprites.RoadFlags[season][v], Color.White),
        RoadLook.Mud when season != 3 => (Sprites.PathTile[season][v], new Color(196, 178, 160)),
        _ => (Sprites.PathTile[season][v], Color.White),
    };

    void DrawRoad(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        var look = LookOf(w, tx, ty);
        int v = look is RoadLook.Tiles or RoadLook.Slabs ? (int)(Noise.Hash(tx, ty, 990) * 3) % 3 : Mod(tx * 7 + ty * 3, 2);
        var (tex, tint) = Surface(look, season, v);
        sb.Draw(tex, pos, tint);
        if (look is RoadLook.Tiles) return; // (laid in straight lines: nothing creeps over it)
        // Where the surface changes, the next one creeps in over this tile's edge in a ragged, uneven line
        // (and a few loose stones or clods stray further), so one road melts into the other.
        for (int side = -1; side <= 1; side += 2)
        {
            int nx = tx + side;
            if (w.GroundAt(nx, ty) != Ground.Path) continue;
            var other = LookOf(w, nx, ty);
            if (other == RoadLook.Tiles) continue;
            if (other == look || Plain(other) == Plain(look)) continue;
            var (otex, otint) = Surface(other, season, Mod(nx * 7 + ty * 3, 2));
            if (Rank(look) < Rank(other))
            {
                // The softer side gets only a few strays of the harder one, scattered just past the seam.
                for (int k = 0; k < 5; k++)
                {
                    if (Noise.Hash(tx * 5 + k, ty, 986 + side) < 0.4f) continue;
                    int depth = (int)(Noise.Hash(tx, ty * 5 + k, 987) * Noise.Hash(tx, ty * 5 + k, 988) * 9);
                    int px = side > 0 ? 13 - depth : depth, py = (int)(Noise.Hash(ty, tx * 5 + k, 989) * 14);
                    sb.Draw(otex, new Rectangle((int)pos.X + px, (int)pos.Y + py, 3, 2), new Rectangle(px, py, 3, 2), otint);
                }
                continue;
            }
            for (int y = 0; y < 16; y += 2)
            {
                int reach = 2 + (int)(Noise.Hash(tx * 3 + side, ty * 16 + y, 981) * 7);
                int sx = side > 0 ? 16 - reach : 0;
                sb.Draw(otex, new Rectangle((int)pos.X + sx, (int)pos.Y + y, reach, 2), new Rectangle(sx, y, reach, 2), otint);
            }
            for (int k = 0; k < 3; k++)
            {
                if (Noise.Hash(tx, ty * 4 + k, 982 + side) < 0.45f) continue;
                int px = side > 0 ? 6 + (int)(Noise.Hash(tx, k, 983) * 4) : 6 - (int)(Noise.Hash(tx, k, 983) * 4);
                int py = 1 + (int)(Noise.Hash(ty, k, 984) * 12);
                sb.Draw(otex, new Rectangle((int)pos.X + px, (int)pos.Y + py, 3, 2), new Rectangle(px, py, 3, 2), otint);
            }
        }
        // And the same where a path comes up to the road from above or below.
        for (int side = -1; side <= 1; side += 2)
        {
            int ny = ty + side;
            if (w.GroundAt(tx, ny) != Ground.Path) continue;
            var other = LookOf(w, tx, ny);
            if (other == RoadLook.Tiles) continue;
            if (other == look || Plain(other) == Plain(look) || Rank(look) < Rank(other)) continue;
            var (otex, otint) = Surface(other, season, Mod(tx * 7 + ny * 3, 2));
            for (int x = 0; x < 16; x += 2)
            {
                int reach = 2 + (int)(Noise.Hash(tx * 16 + x, ty * 3 + side, 985) * 6);
                int sy = side > 0 ? 16 - reach : 0;
                sb.Draw(otex, new Rectangle((int)pos.X + x, (int)pos.Y + sy, 2, reach), new Rectangle(x, sy, 2, reach), otint);
            }
        }
    }

    /// <summary>The kerb along the village's stone road, instead of grass growing over its edge.</summary>
    bool DrawKerb(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        if (_laid <= 0 || LookOf(w, tx, ty) != RoadLook.Tiles) return false;
        if (w.GroundAt(tx, ty - 1) != Ground.Path) sb.Draw(Sprites.RoadKerb[season][0], pos, _stoneTint);
        if (w.GroundAt(tx, ty + 1) != Ground.Path) sb.Draw(Sprites.RoadKerb[season][1], pos + new Vector2(0, 12), _stoneTint);
        return true;
    }

    static void DrawFringes(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, int season)
    {
        if (w.GroundAt(tx, ty - 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][0], pos, Color.White);
        if (w.GroundAt(tx, ty + 1) == Ground.Grass) sb.Draw(Sprites.Fringe[season][1], pos, Color.White);
        if (w.GroundAt(tx - 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][2], pos, Color.White);
        if (w.GroundAt(tx + 1, ty) == Ground.Grass) sb.Draw(Sprites.Fringe[season][3], pos, Color.White);
    }

    // ───────────────────────── Things that stand up ─────────────────────────

    /// <summary>
    /// How much room there is for a puddle on a tile (0 none, 1 plenty), whether it's a road (where the
    /// dips run along it), and how wet it stays in dry weather: the marsh always has some water standing.
    /// </summary>
    public Vector3 RoomForWater(World w, int tx, int ty) => Room(w, tx, ty);

    /// <summary>How well old snow keeps on a tile in early spring, 0 to 1: long in the grass, less on roads, where people have cleared it hardly at all.</summary>
    public float RoomForSnow(World w, int tx, int ty)
    {
        if (!w.InBounds(tx, ty)) return 0;
        var g = w.GroundAt(tx, ty);
        if (g is not (Ground.Grass or Ground.Path) || w.HasBridge(tx, ty)) return 0;
        if (g == Ground.Grass) return w.ObjectAt(tx, ty) is { Type: ObjType.Placed, Item: { } id } && IsFlatPlaced(id) ? 0.2f : 1;
        return LookOf(w, tx, ty) is RoadLook.Cobble or RoadLook.Flags or RoadLook.Tiles or RoadLook.Slabs ? 0.45f : 0.7f;
    }

    Vector3 Room(World w, int tx, int ty)
    {
        if (!w.InBounds(tx, ty)) return Vector3.Zero;
        var g = w.GroundAt(tx, ty);
        if (g is not (Ground.Grass or Ground.Path) || w.HasBridge(tx, ty) || w.BuildingAt(tx, ty) != null) return new Vector3(0, g == Ground.Path ? 1 : 0, 0);
        var o = w.ObjectAt(tx, ty);
        if (o.Type == ObjType.Placed && o.Item != null && IsFlatPlaced(o.Item)) return Vector3.Zero;
        bool marsh = w.Layout.BiomeAt(tx) == Biome.Marsh;
        if (g == Ground.Grass) return new Vector3(marsh ? 0.86f : 0.76f, 0, marsh ? 0.5f : 0);
        return LookOf(w, tx, ty) switch
        {
            RoadLook.Mud => new Vector3(1, 1, 0.62f),
            RoadLook.Cobble => new Vector3(0.9f, 1, 0),
            RoadLook.Flags => new Vector3(0.88f, 1, 0),
            RoadLook.Tiles or RoadLook.Slabs => new Vector3(0.8f, 1, 0),
            _ => new Vector3(1, 1, 0),
        };
    }

    /// <summary>True while the picture in the puddles is being painted: no shadows, smoke, names or bubbles in it.</summary>
    public static bool Mirroring { get; private set; }

    static readonly RasterizerState BothSides = new() { CullMode = CullMode.None };

    /// <summary>
    /// Everything that stands by the water, upside down from its own feet, the way still water shows it:
    /// what stands nearest to it in front. <paramref name="water"/> tells whether there's any in a stretch
    /// of the world (left, right, top, bottom), so that only what will be seen is drawn.
    /// </summary>
    public void DrawMirrored(SpriteBatch sb, GameState s, Vector2 cam, float time, IReadOnlyList<IActor> actors, bool brunoHere, Func<float, float, float, float, bool> water)
    {
        var w = s.World;
        if (_yardWorld != w) return; // (it hasn't been drawn yet)
        int season = (int)s.Clock.Season;
        var (x0, y0, x1, y1) = Range(w, cam, 0);
        y0 = Math.Max(0, y0 - 5);
        _items.Clear();
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                int i = w.Idx(tx, ty);
                var o = w.Objects[i];
                if (o.IsEmpty || o.Type is ObjType.Lilypad or ObjType.Weed or ObjType.Twig or ObjType.Flower or ObjType.Forage or ObjType.Mushroom or ObjType.SnowPile
                    || o.Type == ObjType.Bench && o.Variant == 1 || o.Type == ObjType.Placed && o.Item != null && IsFlatPlaced(o.Item)) continue;
                bool tree = o.Type is ObjType.Pine or ObjType.Birch or ObjType.Oak;
                float foot = (ty + 1) * 16, half = tree ? 20 : 8;
                if (water(tx * 16 + 8 - half, tx * 16 + 8 + half, foot - 2, foot + (tree ? 50 : 26)))
                    _items.Add(new Item { SortY = foot, Kind = Kind.Object, X = tx, Y = ty, Index = i });
            }
        for (int b = 0; b < w.Buildings.Count; b++)
        {
            var bd = w.Buildings[b];
            float left = bd.X * 16, right = (bd.X + bd.W) * 16, foot = (bd.Y + bd.H) * 16;
            if (left > cam.X + HighmeadowGame.ViewW || right < cam.X || foot > cam.Y + HighmeadowGame.ViewH || foot < cam.Y - 90) continue;
            if (water(left - 4, right + 4, foot - 2, foot + 84)) _items.Add(new Item { SortY = foot, Kind = Kind.Building, Index = b });
        }
        for (int a = 0; a < actors.Count; a++)
        {
            float foot = actors[a].SortY;
            if (foot > cam.Y + HighmeadowGame.ViewH || foot < cam.Y - 70) continue;
            if (FeetOf(actors[a]) is { } at && !water(at.X - 14, at.X + 14, foot - 2, foot + 40)) continue;
            _items.Add(new Item { SortY = foot, Kind = Kind.Actor, Index = a });
        }
        if (_items.Count == 0) return;
        _items.Sort((a, b) => a.SortY != b.SortY ? a.SortY.CompareTo(b.SortY) : a.Kind.CompareTo(b.Kind));

        var camR = new Vector2(MathF.Round(cam.X), MathF.Round(cam.Y));
        var farmer = _farmer;
        _farmer = null;
        Mirroring = true;
        float line = float.NaN;
        foreach (var it in _items)
        {
            // What stands on one line is turned over about it together.
            if (it.SortY != line)
            {
                if (!float.IsNaN(line)) sb.End();
                line = it.SortY;
                sb.Begin(samplerState: SamplerState.PointClamp, rasterizerState: BothSides,
                    transformMatrix: Matrix.CreateScale(1, -1, 1) * Matrix.CreateTranslation(0, 2 * MathF.Round(line - camR.Y), 0));
            }
            switch (it.Kind)
            {
                case Kind.Object: DrawObject(sb, w, it.X, it.Y, season, camR, time, null); break;
                case Kind.Building: DrawBuilding(sb, w.Buildings[it.Index], season, camR, time, brunoHere); break;
                case Kind.Actor: actors[it.Index].Draw(sb, camR); break;
            }
        }
        sb.End();
        Mirroring = false;
        _farmer = farmer;
    }

    /// <summary>Where somebody stands, in world pixels, for those who walk about on their own feet.</summary>
    public static Vector2? FeetOf(IActor a) => a switch
    {
        Player f => f.Pos,
        VillagerActor v => v.Pos,
        FarmAnimal an => an.Pos,
        Goat g => g.Pos,
        Critter { Dead: false } c => c.Pos,
        Monster { Dead: false } m => m.Pos,
        _ => null,
    };

    /// <summary>The lit windows, upside down below their houses (into an adding batch).</summary>
    public void DrawMirroredWindows(SpriteBatch sb, World w, Vector2 cam, float night, float time)
    {
        foreach (var b in w.Buildings)
        {
            float left = b.X * 16 - MathF.Round(cam.X), bottom = (b.Y + b.H) * 16 - MathF.Round(cam.Y);
            if (left < -120 || left > HighmeadowGame.ViewW + 60 || bottom < -90 || bottom > HighmeadowGame.ViewH) continue;
            var tex = b.Kind switch
            {
                BuildingKind.VillagerHouse => Sprites.CottageGlowOf(b.Style, b.Grown),
                _ => Sprites.GlowOf(b),
            };
            if (tex == null) continue;
            sb.Draw(tex, new Vector2(left - Sprites.BuildingLeft(b.Kind), bottom), null, Color.White * (0.85f * night * Flicker(time, b.Id * 13 + 5, false)), 0, Vector2.Zero, 1, SpriteEffects.FlipVertically, 0);
        }
    }

    public void DrawStanding(SpriteBatch sb, GameState s, Vector2 cam, float time, IReadOnlyList<IActor> actors, Player? player, bool brunoHere)
    {
        var w = s.World;
        int season = (int)s.Clock.Season;
        var (x0, y0, x1, y1) = Range(w, cam, 4);
        _items.Clear();
        Vents.Clear();
        if (_yardWorld != w) Lanterns.Clear();
        _yardWorld = w;
        _minutes = s.Clock.Minutes;
        _day = s.Clock.TotalDays;
        _farmer = player?.Pos;
        if (_shopCount != s.Villagers.Count || _shopRoles != s.Villagers.Count(v => v.Role == VillagerRole.Baker))
        {
            _shopCount = s.Villagers.Count;
            _shopRoles = s.Villagers.Count(v => v.Role == VillagerRole.Baker);
            _shops.Clear();
            foreach (var v in s.Villagers)
                if (v.KeepsShop) _shops[v.HomeId] = v;
            _standKeeper = s.Villagers.FirstOrDefault(v => v.KeepsStand);
        }
        _bruno = s.Somebody("bruno");
        _today = s.Clock.TotalDays;
        _flags = w.IsInterior ? null : VillageWorks.Line(s);
        // Fires are lit mornings and evenings, and all day once the weather turns cold.
        float hour = s.Clock.Minutes / 60f % 24;
        _smoky = !w.IsInterior && (hour < 10 || hour >= 17 || season >= 2 || s.Weather == Weather.Rain);

        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                int i = w.Idx(tx, ty);
                var o = w.Objects[i];
                if (!o.IsEmpty && o.Type != ObjType.Lilypad && !(o.Type == ObjType.Bench && o.Variant == 1)
                    && !(o.Type == ObjType.Placed && o.Item != null && IsFlatPlaced(o.Item)))
                    _items.Add(new Item { SortY = (ty + 1) * 16 - (IsFlat(o) ? 8 : 0) + (IsShopTable(o.Item) ? 0.5f : 0), Kind = Kind.Object, X = tx, Y = ty, Index = i });
                if (w.Crops[i] != null)
                    _items.Add(new Item { SortY = (ty + 1) * 16 - 3, Kind = Kind.Crop, X = tx, Y = ty, Index = i });
            }
        for (int b = 0; b < w.Buildings.Count; b++)
        {
            var bd = w.Buildings[b];
            if (bd.X * 16 > cam.X + HighmeadowGame.ViewW + 40 || (bd.X + bd.W) * 16 < cam.X - 40) continue;
            // (A pond lies flat: whoever is out on its jetty stands over all of it.)
            _items.Add(new Item { SortY = bd.Kind == BuildingKind.FishPond ? bd.Y * 16 + 1 : (bd.Y + bd.H) * 16, Kind = Kind.Building, Index = b });
        }
        for (int a = 0; a < actors.Count; a++)
            _items.Add(new Item { SortY = actors[a].SortY, Kind = Kind.Actor, Index = a });

        _items.Sort((a, b) => a.SortY != b.SortY ? a.SortY.CompareTo(b.SortY) : a.Kind.CompareTo(b.Kind));

        var camR = new Vector2(MathF.Round(cam.X), MathF.Round(cam.Y));
        _eye = player != null ? player.Pos.X - camR.X : HighmeadowGame.ViewW / 2f;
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

    /// <summary>
    /// Old snow lying in patches in early spring, melting away over the first days, and fallen
    /// leaves piling up in late fall. Snow lingers in clumps, not tile by tile.
    /// </summary>
    /// <summary>The grass takes a little colour from the land: deeper and bluer in a marsh, warmer under maples, softer in the blossom.</summary>
    static Color GrassTint(Biome b, float shade) => b switch
    {
        Biome.Marsh => new Color(shade * 0.86f, shade * 0.94f, shade * 0.9f),
        Biome.MapleWood => new Color(shade, shade * 0.94f, shade * 0.84f),
        Biome.BlossomGrove => new Color(shade, shade * 0.98f, shade),
        _ => new Color(shade, shade, shade),
    };

    void DrawSeasonCover(SpriteBatch sb, World w, int tx, int ty, Vector2 pos, float shade)
    {
        float cover = Look.SnowCover;
        if (cover > 0 && !Puddles.Available) // (with it, the old snow is drawn with the melt water)
        {
            if (Snowfield(w, tx, ty, cover))
            {
                float k = Noise.Hash(tx, ty, 11);
                sb.Draw(Sprites.Grass[3][k < 0.1f ? 3 : (int)(k * 3) % 3], pos, new Color(shade, shade, shade));
            }
            else
            {
                // Ragged edges from the snow next door, and the odd small patch left behind.
                if (Snowfield(w, tx, ty - 1, cover)) sb.Draw(Sprites.SnowFringe[0], pos, Color.White);
                if (Snowfield(w, tx, ty + 1, cover)) sb.Draw(Sprites.SnowFringe[1], pos, Color.White);
                if (Snowfield(w, tx - 1, ty, cover)) sb.Draw(Sprites.SnowFringe[2], pos, Color.White);
                if (Snowfield(w, tx + 1, ty, cover)) sb.Draw(Sprites.SnowFringe[3], pos, Color.White);
                if (SnowNoise(tx, ty) < cover - 0.13f) sb.Draw(Sprites.SnowPatch[(int)(Noise.Hash(tx, ty, 48) * 2) % 2], pos, Color.White);
            }
        }
        // Fallen maple leaves lie about in a maple wood all year but under the snow.
        float litter = Look.Litter;
        if (Look.SnowCover <= 0 && !w.IsInterior && w.Layout.BiomeAt(tx) == Biome.MapleWood) litter = Math.Max(litter, 0.22f);
        if (litter > 0 && Noise.Hash(tx, ty, 49) < litter)
            sb.Draw(Sprites.LeafLitter[(int)(Noise.Hash(tx, ty, 50) * 4) % 4], pos, Color.White);
    }

    /// <summary>Snow lingers in clumps, in the same places as it melts away day by day.</summary>
    static float SnowNoise(int tx, int ty) => Noise.Smooth(tx * 0.22f, ty * 0.22f, 9) * 0.8f + Noise.Hash(tx, ty, 47) * 0.2f;

    static bool Snowfield(World w, int tx, int ty, float cover) =>
        w.GroundAt(tx, ty) == Ground.Grass && SnowNoise(tx, ty) < cover - 0.2f;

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
                var tex = o.Type == ObjType.Pine
                    ? Sprites.Pine[Look.PineSnow ? 3 : season][o.Variant % 3]
                    : o.Variant >= WorldGen.CherryVariant ? Sprites.Cherry[season][o.Variant % 3]
                    : Look.Trees != TreeLook.Normal ? Sprites.BirchLook[(int)Look.Trees][o.Variant % 3] : Sprites.Birch[season][o.Variant % 3];
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 2, (int)by - 6, 20, 8), Color.Black * 0.3f);
                Stand(sb, tex, new Vector2(bx - 8 + sh, by - 47), 0, Color.White * CanopyAlpha(player, tx, ty, 36, 38), by - 1, sway: Sway(tx, ty, time));
                break;
            }
            case ObjType.Oak:
            {
                var tex = o.Variant >= WorldGen.WillowVariant ? Sprites.Willow[season][o.Variant % 3]
                    : o.Variant >= WorldGen.MapleVariant ? Sprites.Maple[season][o.Variant % 3]
                    : Look.Trees != TreeLook.Normal ? Sprites.OakLook[(int)Look.Trees][o.Variant % 3] : Sprites.Oak[season][o.Variant % 3];
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 8, (int)by - 7, 32, 10), Color.Black * 0.32f);
                Stand(sb, tex, new Vector2(bx - 12 + sh, by - 51), 0, Color.White * CanopyAlpha(player, tx, ty, 44, 44), by - 1, sway: Sway(tx, ty, time));
                break;
            }
            case ObjType.Stump:
                Stand(sb, Sprites.Stump[o.Variant % 2], new Vector2(bx + sh, by - 16), 0, Color.White, by - 2);
                break;
            case ObjType.Rock:
                Stand(sb, Sprites.Rock[season][o.Variant % 3], new Vector2(bx + sh, by - 16), 0, Color.White, by - 2);
                break;
            case ObjType.Ore:
            {
                var frames = o.Item != null && Sprites.OreRock.TryGetValue(o.Item, out var f) ? f : Sprites.OreRock["coal"];
                Stand(sb, frames[o.Variant % frames.Length], new Vector2(bx + sh, by - 16), 0, Color.White, by - 2);
                break;
            }
            case ObjType.Boulder:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 6, (int)by - 6, 28, 8), Color.Black * 0.3f);
                Stand(sb, Sprites.Boulder[season], new Vector2(bx - 4 + sh, by - 21), 0, Color.White, by - 2);
                break;
            case ObjType.Weed:
                sb.Draw(Sprites.Weed[season][o.Variant % 3], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Flower:
                DrawBent(sb, Sprites.Flower[season][o.Variant % Sprites.Flower[season].Length], new Vector2(bx, by - 16), Lean(idx), Color.White);
                break;
            case ObjType.TallFlower:
            {
                float sway = MathF.Round(MathF.Sin(time * 1.6f + tx * 0.7f + ty) * 0.6f);
                DrawBent(sb, Sprites.TallFlower[season][o.Variant % 4], new Vector2(bx + sway, by - 28), Lean(idx), Color.White);
                break;
            }
            case ObjType.TallGrass:
            {
                float lean = Lean(idx);
                int frame = MathF.Abs(lean) > 0.8f ? 1 : (MathF.Sin(time * 2.1f + tx * 0.9f + ty * 0.4f) > 0.2f ? 1 : 0);
                DrawBent(sb, Sprites.TallGrass[season][o.Variant % 3][frame], new Vector2(bx, by - 20), lean, Color.White);
                break;
            }
            case ObjType.Fern:
                DrawBent(sb, Sprites.Fern[season][o.Variant % 3], new Vector2(bx, by - 16), Lean(idx), Color.White);
                break;
            case ObjType.Reed:
            {
                float sway = MathF.Round(MathF.Sin(time * 1.3f + tx) * 0.7f);
                DrawBent(sb, Sprites.Reed[season][o.Variant % 3], new Vector2(bx + sway, by - 24), Lean(idx), Color.White);
                break;
            }
            case ObjType.BerryBush:
                DrawJelly(sb, o.Hp > 0 ? Sprites.BerriesOn[season][Berries.KindAt(w, tx, ty)] : Sprites.BerryBush[season], new Vector2(bx + sh, by - 16), idx, by - 2);
                break;
            case ObjType.Log:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx - 6, (int)by - 5, 28, 7), Color.Black * 0.28f);
                Stand(sb, Sprites.Log[o.Variant % 2], new Vector2(bx - 4 + sh, by - 14), 0, Color.White, by - 2);
                break;
            case ObjType.Mushroom:
                sb.Draw(Sprites.Mushroom[o.Variant % 3], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Twig:
                sb.Draw(Sprites.Twig[o.Variant % 2], new Vector2(bx, by - 16), Color.White);
                break;
            case ObjType.Bush:
                DrawJelly(sb, Sprites.Bush[season][o.Variant % Sprites.BushKinds], new Vector2(bx + sh, by - 16), idx, by - 2);
                break;
            case ObjType.Fence:
                Stand(sb, Sprites.FenceJoin[season][FenceMask(w, tx, ty)], new Vector2(bx, by - 16), 0, Color.White, by - 2);
                break;
            case ObjType.Lantern:
                sb.Draw(Gfx.Glow, new Rectangle((int)bx + 2, (int)by - 5, 12, 6), Color.Black * 0.3f);
                Stand(sb, Sprites.Lantern[season], new Vector2(bx, by - 32), 0, Color.White, by - 2);
                if (Unlit is { Count: > 0 } && !w.IsInterior && Unlit.Contains(w.Idx(tx, ty)))
                    for (int side = 0; side < 2; side++)
                    {
                        // Nobody has been round yet: dark glass, with a bit of sky in it.
                        sb.Fill(new Rectangle((int)bx + 5 + side * 4, (int)by - 27, 2, 7), ColorX.Hex(0x4A5468));
                        sb.Fill(new Rectangle((int)bx + 5 + side * 4, (int)by - 27, 1, 3), ColorX.Hex(0x7C8AA4));
                    }
                break;
            case ObjType.Bench:
                Stand(sb, Sprites.Bench[season], new Vector2(bx, by - 16), 0, Color.White, by - 2);
                break;
            case ObjType.Forage:
            {
                float bob = MathF.Round(MathF.Sin(time * 2 + tx * 1.3f) * 1f);
                sb.Draw(Gfx.Glow, new Rectangle((int)bx + 3, (int)by - 6, 10, 4), Color.Black * 0.3f);
                sb.Draw(Sprites.Icon(o.Item ?? "wild_leek"), new Vector2(bx, by - 17 + bob), Color.White);
                break;
            }
            case ObjType.Placed when IsJoinedWall(o.Item):
            {
                // Walls join up with their neighbours; the hedge wears snow in winter.
                var frames = Sprites.Placed[o.Item!];
                int frame = w.JoinMask(tx, ty, o.Item!) + (season == 3 && frames.Length > 16 ? 16 : 0);
                var tex = frames[frame];
                Stand(sb, tex, new Vector2(bx + sh, by - tex.Height), 0, Color.White, by - 2);
                break;
            }
            case ObjType.Placed when Furnishings.IsFence(o.Item):
                Stand(sb, Sprites.FenceLook(o.Item, season, FenceMask(w, tx, ty)), new Vector2(bx, by - 16), 0, Color.White, by - 2);
                break;
            case ObjType.Placed when w.IsSomebodys && ShopRooms.Fitting(o.Item) is { } fitting:
                DrawFitting(sb, w, fitting, tx, ty, bx, by, season, time);
                break;
            case ObjType.Placed:
                if (TryingBed is { } other && House != null && Beds.Is(o.Item) && HomePlans.WingAt(House.Kind, tx) == other.Wing) o = WorldObject.Placed(other.Bed);
                DrawPlaced(sb, o, bx, by, season, time, sh, wet: w.IsWatered(tx, ty), lit: Kilns.TryGetValue((tx, ty), out var kiln) && kiln.Burning);
                if (o.Item == Smelting.Furnace && !kiln.Empty && !Mirroring) DrawKiln(sb, kiln, bx, by, time);
                if (_flags is { } flags && (tx, ty) == flags.From) sb.Draw(Sprites.MarketFlags, new Vector2(bx + 8, by - 29), Color.White);
                break;
            case ObjType.SnowPile:
                sb.Draw(Sprites.SnowPile[o.Variant % 2], new Vector2(bx, by - 16), Color.White);
                break;
        }
    }

    static float CanopyAlpha(Player? player, int tx, int ty, int w, int h)
    {
        if (player == null || player.Pos.Y >= (ty + 1) * 16 - 2) return 1f;
        var canopy = new Rectangle(tx * 16 + 8 - w / 2, (ty + 1) * 16 - h - 8, w, h);
        return canopy.Intersects(player.Bounds) ? 0.45f : 1f;
    }

    /// <summary>Which neighbours a fence joins: other fences (built or placed) and gates. A lone post with no
    /// neighbours still shows its rails, so a fence started on its own looks like a fence.</summary>
    static int FenceMask(World w, int tx, int ty)
    {
        static bool Joins(World w, int x, int y) => w.InBounds(x, y) && w.ObjectAt(x, y) is var o
            && (o.Type == ObjType.Fence || o.Type == ObjType.Placed && (Furnishings.IsFence(o.Item) || Furnishings.IsGate(o.Item)));
        int m = (Joins(w, tx, ty - 1) ? 1 : 0) | (Joins(w, tx + 1, ty) ? 2 : 0) | (Joins(w, tx, ty + 1) ? 4 : 0) | (Joins(w, tx - 1, ty) ? 8 : 0);
        // Only joined up and down: a plank line. Not joined across at all and alone: the usual rails.
        return m == 0 ? 10 : m;
    }

    void DrawPlaced(SpriteBatch sb, WorldObject o, float bx, float by, int season, float time, float shake, bool wet = false, bool lit = false)
    {
        string id = o.Item ?? "";
        if (id == VillageWorks.StatueItem)
        {
            DrawStatue(sb, bx, by);
            return;
        }
        if (id == "fence")
        {
            Stand(sb, Sprites.Fence[season], new Vector2(bx, by - 16), 0, Color.White, by - 2);
            return;
        }
        if (!Sprites.Placed.TryGetValue(id, out var frames))
        {
            sb.Draw(Sprites.Icon(id), new Vector2(bx, by - 16), Color.White);
            return;
        }
        int frame = id switch
        {
            "gate" or "picket_gate" or "iron_gate" or "snowman" => Math.Min(o.Variant, frames.Length - 1),
            "flower_arch" or "flower_barrow" or "flower_vase" => season,
            "topiary" or "log_pile" => season == 3 ? 1 : 0,
            "birdhouse" => (int)(time * 0.9f + bx * 0.031f) % 9 is 3 or 4 or 6 ? 1 : 0, // somebody looks out
            "bird_bath" => (int)(time * 2.2f + bx * 0.05f) % frames.Length,
            "pinwheel" => (int)(time * (3 + MathF.Abs(Breeze) * 0.35f) + bx * 0.05f) % frames.Length,
            "paper_lanterns" or "wind_chimes" => (int)(time * (0.9f + MathF.Abs(Breeze) * 0.04f) + bx * 0.03f) % frames.Length,
            "globe" => (int)(time * 0.8f) % frames.Length,
            Smelting.Furnace => lit ? (int)(time * 6 + bx * 0.03f) % 2 : 2,
            "grandfather_clock" => (int)(time * 2) % frames.Length,
            "jack_o_lantern" or "stove" => (int)(time * 5 + bx * 0.02f) % frames.Length,
            Dungeons.TreasureChest => Math.Min(o.Variant, frames.Length - 1),
            // Now and then, for a second, the lid of a mimic chatters open a crack.
            Dungeons.Mimic => (int)(time + bx * 0.37f) % 7 == 0 && (int)(time * 9) % 2 == 0 ? 1 : 0,
            Bait.Rack => Math.Min(o.Variant, frames.Length - 1),
            Dungeons.GoldPile => (o.Variant > 0 ? 2 : 0) + ((int)(time * 1.3f + bx * 0.05f) % 5 == 0 ? 1 : 0),
            Dungeons.Cobweb or Dungeons.BonePile => o.Variant % frames.Length,
            Dungeons.Coffin or Dungeons.Throne or Dungeons.WeaponRack => 0,
            "planter" => Math.Min(season, frames.Length - 1),
            "banner" => (int)(time * 5 + bx * 0.021f) % frames.Length,
            "bed_moon" => (int)(time * 1.5f + bx * 0.017f) % frames.Length,
            "bed_dragon" => (int)(time * 2.4f + bx * 0.05f) % 13 == 12 ? 1 : 0, // it blinks
            "shadow_lamp" or "gem_lamp" => (int)(time * 3 + bx * 0.017f) % frames.Length,
            "candelabra" => (int)(time * 4 + bx * 0.03f) % frames.Length,
            "moon_lily" or "star_globe" => (int)(time * 1.6f + bx * 0.017f) % frames.Length,
            "aquarium" => (int)(time * 1.4f + bx * 0.05f) % frames.Length,
            "music_box" => BoxDancing is { } box && box.X * 16 == (int)bx && (box.Y + 1) * 16 == (int)by ? (int)(time * 4) % frames.Length : 0,
            "cauldron" or "floating_candles" or "crystal_ball" => (int)(time * 3.5f + bx * 0.02f) % frames.Length,
            "crystal_cluster" or "rune_stone" or "star_lantern" or "moon_jar" => (int)(time * 2 + bx * 0.017f) % frames.Length,
            "glow_mushrooms" or "enchanted_rose" => (int)(time * 1.2f + bx * 0.03f) % frames.Length,
            "spell_lectern" => (int)(time * 0.8f + bx * 0.02f) % 6 is var p && p < frames.Length ? p : 0, // a page turns now and then
            "owl_perch" => (int)(time * 1.5f + bx * 0.05f) % 9 == 8 ? 3 : 0,                              // the owl blinks
            "loom" => (int)(time * 0.7f + bx * 0.02f) % frames.Length,
            GameState.SatchelId => (int)(time * 5) % frames.Length,
            "bee_house" => (o.Variant >= GameState.HoneyDays ? Sprites.BeeFrames : 0) + (int)(time * 6 + bx * 0.02f) % Sprites.BeeFrames,
            Heirlooms.Turnip => (o.Variant >= Heirlooms.TurnipNights ? 4 : (o.Variant + 1) / 2) * 2 + (wet ? 1 : 0),
            Heirlooms.Bean => (Heirlooms.Ripe(o) ? 4 : Math.Min((int)o.Variant, 3)) * 2 + ((int)(time * 0.9f + bx * 0.02f) % 2),
            Heirlooms.Everbloom => (int)(time / 0.55f) % frames.Length,
            Heirlooms.Lighthouse => (int)(LighthouseAngle(time) / MathF.Tau * frames.Length) % frames.Length,
            "cuckoo_clock" => (int)(time * 2.5f) % frames.Length,
            "old_bertha" => (int)(time * 1.6f) % frames.Length, // she bubbles
            "waystone" => (int)(time * 2.2f + bx * 0.013f) % frames.Length, // the rune breathes slowly
            Irrigation.Pump => Irrigation.IsWet(o) ? (int)(time * 4) % frames.Length : 0,
            Irrigation.Sprinkler or Irrigation.IronSprinkler => SprinklersOn && Irrigation.IsWet(o) ? (int)(time * 7) % frames.Length : 0,
            _ => (int)(time * 6) % frames.Length,
        };
        var tex = frames[frame];
        float x = bx + 8 - tex.Width / 2f + shake;
        if (id == Dungeons.Cobweb)
        {
            sb.Draw(tex, new Vector2(bx, by - 16), Color.White);
            return;
        }
        if (id is "painting" or "tapestry" or "wall_mirror" or "wall_shelf" or "mounted_fish" or Dungeons.Sconce || id != "old_bertha" && Bonds.Keepsakes.Contains(id))
        {
            sb.Draw(tex, new Vector2(MathF.Round(x), by - 15), Color.White);
            return;
        }
        if (tex.Width > 12)
            sb.Draw(Gfx.Glow, new Rectangle((int)(bx + 8 - tex.Width / 2f), (int)by - 5, tex.Width, 7), Color.Black * 0.25f);
        bool low = ItemDb.Exists(id) && ItemDb.Get(id).Place is { Flat: true } or { Joins: true };
        Stand(sb, tex, new Vector2(MathF.Round(x), by - tex.Height), 0, Color.White, by - 2, shadow: !low);
        if (id == "winter_tree")
        {
            // The bulbs by day: small and coloured, unlit.
            var bulbs = Sprites.TreeBulbs;
            for (int i = 0; i < bulbs.Length; i++)
                sb.Fill(MathF.Round(x) + bulbs[i].X, by - tex.Height + bulbs[i].Y, 1, 1, BulbColors[i % BulbColors.Length] * 0.75f);
        }
    }

    /// <summary>The furnaces in sight that have something in them (the scene looks a few times a second).</summary>
    public static readonly Dictionary<(int X, int Y), FurnaceLook> Kilns = new();

    /// <summary>Over a furnace: how far the piece in the fire is, or what lies in it finished.</summary>
    static void DrawKiln(SpriteBatch sb, FurnaceLook look, float bx, float by, float time)
    {
        int x = (int)bx, y = (int)by - 29;
        if (look.Burning)
        {
            sb.Fill(new Rectangle(x, y, 16, 4), new Color(30, 18, 20));
            sb.Fill(new Rectangle(x + 1, y + 1, 14, 2), new Color(92, 74, 68));
            int w = (int)MathF.Ceiling(14 * look.Progress);
            sb.Fill(new Rectangle(x + 1, y + 1, w, 2), new Color(240, 140, 50));
            sb.Fill(new Rectangle(x + 1, y + 1, w, 1), new Color(255, 214, 120));
            y -= 4;
        }
        if (look.Done == 0) return;
        float bob = MathF.Round(MathF.Sin(time * 2.6f + bx) * 1.4f);
        sb.Draw(Gfx.Glow, new Rectangle(x - 4, y - 19 + (int)bob, 24, 24), new Color(255, 226, 150) * 0.4f);
        sb.Draw(Sprites.Icon(look.Making!.Output), new Vector2(x, y - 15 + bob), Color.White);
        int n = look.Done * look.Making.Count;
        if (n > 1) Gfx.Font.DrawOutlined(sb, n.ToString(), new Vector2(x + 17 - Gfx.Font.Measure(n.ToString()), y - 6 + bob), Color.White, new Color(43, 29, 20));
    }

    static readonly Color[] BulbColors = { new(255, 90, 80), new(255, 214, 90), new(110, 170, 255), new(120, 230, 140), new(255, 140, 210) };

    /// <summary>
    /// How bright a lamp burns right now: a gentle waver (livelier for flames), and once in a
    /// long while a quick blink or two, as if a draught caught the wick. Each lamp has its own rhythm.
    /// </summary>
    public static float Flicker(float time, int seed, bool fire)
    {
        float k = fire
            ? 0.9f + 0.07f * MathF.Sin(time * 9 + seed) + 0.04f * MathF.Sin(time * 23 + seed * 1.7f)
            : 0.96f + 0.025f * MathF.Sin(time * 2.3f + seed) + 0.015f * MathF.Sin(time * 7.1f + seed * 0.7f);
        float slot = time / 4f + (seed & 255) * 0.37f;
        int si = (int)MathF.Floor(slot);
        if (Noise.Hash(si, seed, 71) < (fire ? 0.1f : 0.07f))
        {
            float f = (slot - si) * 4; // seconds into the slot
            float start = 0.5f + Noise.Hash(si, seed, 72) * 2.5f;
            bool twice = Noise.Hash(si, seed, 73) < 0.4f;
            for (int n = 0; n < (twice ? 2 : 1); n++)
            {
                float d = (f - start - n * 0.22f) / 0.14f;
                if (d is > 0 and < 1) k *= 1 - (fire ? 0.3f : 0.5f) * MathF.Sin(d * MathF.PI);
            }
        }
        return k;
    }

    static void DrawCrop(SpriteBatch sb, Crop c, int tx, int ty, Vector2 cam)
    {
        Sprite tex = c.Dead ? Sprites.DeadCrop : Sprites.CropStages[c.CropId][c.IsMature ? 4 : Math.Min(3, c.Stage)];
        sb.Draw(tex, new Vector2(tx * 16 - cam.X, ty * 16 - 16 - cam.Y), Color.White);
    }

    void DrawBuilding(SpriteBatch sb, Building b, int season, Vector2 cam, float time, bool brunoHere)
    {
        _camNow = cam;
        float left = b.X * 16 - cam.X, bottom = (b.Y + b.H) * 16 - cam.Y;
        switch (b.Kind)
        {
            case BuildingKind.Cabin:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, 76, 16), Color.Black * 0.3f);
                var cabin = Sprites.BuildingSprite(b.Kind, season, Sprites.GrownBy(b)).Tex;
                Stand(sb, cabin, new Vector2(left, bottom - cabin.Height), 10, Color.White, bottom - 2);
                DrawOpenDoor(sb, b, cam, cabin);
                if (_smoky) DrawSmoke(sb, new Vector2(left, bottom - cabin.Height) + Sprites.CabinChimney.ToVector2(), b.Id, time);
                break;
            case BuildingKind.VillagerHouse:
            {
                int style = Math.Clamp(b.Style, 0, Sprites.CottageStyles - 1);
                var tex = Sprites.CottageOf(style, b.Grown, season);
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, tex.Width + 12, 16), Color.Black * 0.3f);
                Stand(sb, tex, new Vector2(left, bottom - tex.Height), 10, Color.White, bottom - 2);
                DrawOpenDoor(sb, b, cam, tex);
                if (_yardWorld is { IsInterior: false } && _shops.TryGetValue(b.Id, out var keeper)) DrawShopfront(sb, b, keeper, left, bottom, tex.Height, season, time);
                else if (b.ReadyOn > 0) DrawBuilders(sb, b, left, bottom, time);
                else DrawYard(sb, b, left, bottom, season, time);
                var chim = Sprites.CottageChimney[style];
                if (_smoky && b.ReadyOn == 0 && chim.X >= 0 && Noise.Hash(b.Id, (int)(time / 90), 971) < 0.8f)
                    DrawSmoke(sb, new Vector2(left, bottom - tex.Height) + chim.ToVector2(), b.Id, time);
                break;
            }
            case BuildingKind.House:
            case BuildingKind.Coop:
            case BuildingKind.Barn:
            {
                var (tex, height) = Sprites.BuildingSprite(b.Kind, season, Sprites.GrownBy(b));
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, tex.Width + 12, 16), Color.Black * 0.3f);
                Stand(sb, tex, new Vector2(left, bottom - height), 9, Color.White, bottom - 2);
                if (b.Kind == BuildingKind.House) DrawOpenDoor(sb, b, cam, tex);
                if (b.Kind == BuildingKind.House && _smoky) DrawSmoke(sb, new Vector2(left, bottom - height) + Sprites.HouseChimney.ToVector2(), b.Id, time);
                break;
            }
            case BuildingKind.Greenhouse:
            case BuildingKind.Workshop:
            case BuildingKind.Treehouse:
            case BuildingKind.Windmill:
            case BuildingKind.FishPond:
            case BuildingKind.HotSpring:
            case BuildingKind.Watchtower:
                DrawHomestead(sb, b, left, bottom, season, cam, time);
                break;
            case BuildingKind.Stall:
                DrawSeedStand(sb, left, bottom, season, time, brunoHere);
                break;
            case BuildingKind.HorseStand:
                DrawStables(sb, b, left, bottom, season, time);
                break;
            case BuildingKind.WitchHut:
                DrawWitchHut(sb, b, left, bottom, season, time);
                break;
            case BuildingKind.ShippingBin when b.W >= 3:
                DrawMarketStand(sb, b, left, bottom, season, time);
                break;
            case BuildingKind.ShippingBin:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 2, (int)bottom - 5, 20, 6), Color.Black * 0.3f);
                Stand(sb, Sprites.ShippingBin[season], new Vector2(left - 1, bottom - 18), 0, Color.White, bottom - 2);
                break;
            case BuildingKind.Fountain:
            {
                var tex = Sprites.Fountain[season][(int)(time * 6) % Sprites.FountainFrames];
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 10, (int)bottom - 10, 52, 14), Color.Black * 0.3f);
                Stand(sb, tex, new Vector2(left - 8, bottom + 2 - Sprites.FountainH), 0, Color.White, bottom - 2);
                break;
            }
            case BuildingKind.Well:
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 2, (int)bottom - 7, 36, 9), Color.Black * 0.3f);
                Stand(sb, Sprites.Well[season], new Vector2(left, bottom - Sprites.Well[season].Height), 0, Color.White, bottom - 2);
                break;
            case BuildingKind.Castle:
            {
                var tex = Sprites.Castle[Math.Clamp(Dungeons.Look(b), 0, Sprites.CastleLooks - 1)][season];
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 8, (int)bottom - 12, tex.Width + 16, 18), Color.Black * 0.32f);
                Stand(sb, tex, new Vector2(left, bottom - tex.Height), 14, Color.White, bottom - 2);
                DrawPortcullis(sb, b, cam);
                break;
            }
            case BuildingKind.Crypt:
            {
                var tex = Sprites.Crypt[Math.Clamp(Dungeons.Look(b), 0, Sprites.CryptLooks - 1)][season];
                sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, tex.Width + 12, 16), Color.Black * 0.3f);
                Stand(sb, tex, new Vector2(left, bottom - tex.Height), 10, Color.White, bottom - 2);
                break;
            }
        }
    }

    // ───────────────────────── Homes: chimney smoke and the yard ─────────────────────────

    bool _smoky;
    World? _yardWorld;
    int _minutes, _day, _shopCount = -1, _shopRoles = -1;
    Vector2? _farmer;
    Vector2 _camNow;
    readonly Dictionary<int, Villager> _shops = new();

    static int ShopIndex(VillagerRole r) => r switch
    {
        VillagerRole.Baker => 0, VillagerRole.Smith => 1, VillagerRole.Florist => 2, VillagerRole.Fisher => 3,
        VillagerRole.Butcher => 5, VillagerRole.Seeds => 6, _ => 4,
    };

    Villager? _standKeeper;

    /// <summary>
    /// Bruno's seed stand: his cabinet, then Bruno himself, then the roof and the counter in front of him.
    /// He waves when the farmer comes by. After hours the canvas is let down.
    /// </summary>
    void DrawSeedStand(SpriteBatch sb, float left, float bottom, int season, float time, bool brunoHere)
    {
        var at = new Vector2(left - Sprites.SeedStandLeft, bottom - Sprites.SeedStandH);
        var front = (brunoHere ? Sprites.SeedStandFront : Sprites.SeedStandShut)[season];
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 5, (int)bottom - 10, 60, 15), Color.Black * 0.32f);
        Sun.Cast(sb, front, at, bottom - 2, 1);
        if (brunoHere)
        {
            sb.Draw(Sprites.SeedStandBack[season], at, Color.White);
            int frame = (time % 4) < 0.15f ? 1 : 0;
            if (_farmer is { } f && Vector2.Distance(f, new Vector2(left + 24, bottom) + _camNow) is > 26 and < 92 && time % 7 < 1.7f)
                frame = (int)(time * 5) % 2 == 0 ? 2 : 3;
            float sway = MathF.Round(MathF.Sin(time * 1.3f) * 0.6f);
            sb.Draw(Sprites.Bruno, new Vector2(left + 16, bottom - 40 + sway), new Rectangle(frame * 16, 0, 16, 24), Color.White);
        }
        sb.Draw(front, at, Color.White);
        TrimStand(sb, _bruno, 0, left, bottom, 48, 48, Sprites.SeedStandH - 2, season, time);
    }

    /// <summary>The horse stand: the shed, two horses at the rail (others every few days), and what's in front of them. Close by, what's chalked on the board.</summary>
    void DrawStables(SpriteBatch sb, Building b, float left, float bottom, int season, float time)
    {
        var at = new Vector2(left - Sprites.StableLeft, bottom - Sprites.StableH + 3);
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 6, (int)bottom - 10, 108, 16), Color.Black * 0.3f);
        Sun.Cast(sb, Sprites.StableBack[season], at, bottom - 2, 1);
        sb.Draw(Sprites.StableBack[season], at, Color.White);
        var (a, c) = Stables.Tied(b, _day);
        int Pose(float off)
        {
            float t = (time + off + b.Id * 3) % 13;
            return t is > 4 and < 9.5f ? Sprites.SteedGraze + (int)(t * 1.7f) % 2 : t is > 1 and < 1.4f or > 11 and < 11.4f ? Sprites.SteedSwish : 0;
        }
        HorseActor.DrawAt(sb, Sprites.SteedSheet(a.Id, null), Pose(0), new Vector2(left + 31, bottom - 8), left: false);
        HorseActor.DrawAt(sb, Sprites.SteedSheet(c.Id, null), Pose(6), new Vector2(left + 66, bottom - 8), left: true);
        sb.Draw(Sprites.StableFront[season], at, Color.White);
        if (_farmer is not { } f || Vector2.Distance(f, new Vector2(left + 48, bottom) + _camNow) > 70) return;
        string name = Stables.Name, board = Stables.Board(_day);
        var font = Gfx.Font;
        int wN = font.Measure(name), wH = font.Measure(board), wBox = Math.Max(wN, wH) + 8;
        var box = new Rectangle((int)(left + 48 - wBox / 2), (int)at.Y - 24, wBox, 22);
        sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x2A1E22) * 0.82f);
        sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x2A1E22) * 0.82f);
        font.Draw(sb, name, new Vector2(box.X + (wBox - wN) / 2, box.Y + 2), Hex(0xFFF3D6));
        font.Draw(sb, board, new Vector2(box.X + (wBox - wH) / 2, box.Y + 12), Hex(0xC8DCD0));
    }

    /// <summary>
    /// The home village's market stand, with Tobiah's stool beside it. Walk up close and its name and
    /// hours show above it, the way they do over a shop.
    /// </summary>
    void DrawMarketStand(SpriteBatch sb, Building b, float left, float bottom, int season, float time)
    {
        var tex = Sprites.MarketStand[season];
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 4, (int)bottom - 9, Sprites.StandSpriteW + 6, 14), Color.Black * 0.3f);
        Stand(sb, tex, new Vector2(left, bottom - Sprites.StandSpriteH), 0, Color.White, bottom - 2);
        TrimStand(sb, _standKeeper, 6, left, bottom, 48, 38, Sprites.StandSpriteH - 1, season, time, rightPot: 23);
        if (_farmer is not { } f || Vector2.Distance(f, new Vector2(left + 28, bottom) + _camNow) > 60) return;
        bool open = VillagerDb.StandOpen(_minutes);
        string name = _standKeeper is { } k ? $"{k.Name}'s {ShopGrowth.SignOf(k)}" : "Market Stand";
        string hours = open ? "Buying till 7 pm" : "Leave things in the crate";
        var font = Gfx.Font;
        int wN = font.Measure(name), wH = font.Measure(hours), wBox = Math.Max(wN, wH) + 8;
        var box = new Rectangle((int)(left + 28 - wBox / 2), (int)(bottom - Sprites.StandSpriteH - (_standKeeper is { } far && ShopGrowth.Rank(far) >= 4 ? 40 : 24)), wBox, 22);
        sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x2A1E22) * 0.82f);
        sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x2A1E22) * 0.82f);
        font.Draw(sb, name, new Vector2(box.X + (wBox - wN) / 2, box.Y + 2), Hex(0xFFF3D6));
        font.Draw(sb, hours, new Vector2(box.X + (wBox - wH) / 2, box.Y + 12), open ? Hex(0x9FE08A) : Hex(0xF0C080));
    }

    /// <summary>
    /// A shopkeeper's cottage dressed as their shop: a striped awning over the shop window (rolled up when it's
    /// shut), goods set out on the counter beneath it, a painted sign hung out on a bracket, and a chalkboard by
    /// the door. Walk up close and the shop's name and hours show over the sign.
    /// </summary>
    void DrawShopfront(SpriteBatch sb, Building b, Villager keeper, float left, float bottom, float height, int season, float time)
    {
        int k = ShopIndex(keeper.Role);
        bool open = VillagerDb.ShopOpen(_minutes);
        float top = bottom - 64;
        if (open)
        {
            sb.Draw(Sprites.ShopGoods[k], new Vector2(left + 44, top + 47), Color.White);
            sb.Draw(Gfx.Glow, new Rectangle((int)left + 44, (int)top + 38, 20, 5), Color.Black * 0.22f); // the awning's shade
            sb.Draw(Sprites.ShopAwning[k], new Vector2(left + 44, top + 31), Color.White);
            if (k == 0)
                // Warm steam curling off the fresh bread.
                for (int i = 0; i < 3; i++)
                {
                    float a = (time * 0.6f + i / 3f + b.Id * 0.13f) % 1f;
                    var p = new Vector2(left + 48 + i * 5 + MathF.Sin(a * 6 + i) * 1.5f, top + 49 - a * 10);
                    sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), 1, 2, Color.White * (0.5f * (1 - a) * Math.Min(1, a * 5)));
                }
        }
        else sb.Draw(Sprites.ShopAwningRolled[k], new Vector2(left + 44, top + 32), Color.White);
        TrimShop(sb, b, keeper, left, bottom, height, season, time);
        // The sign swings a touch in the breeze.
        var sign = (ShopGrowth.Rank(keeper) >= 3 ? Sprites.ShopSignGilt : Sprites.ShopSign)[k];
        float swing = MathF.Sin(time * 1.6f + b.Id) * 0.05f;
        sb.Draw(sign, new Vector2(MathF.Round(left - 6), MathF.Round(top + 26)), null, Color.White, swing, Vector2.Zero, 1, SpriteEffects.None, 0);
        var board = open ? Sprites.ShopBoardOpen : Sprites.ShopBoardClosed;
        var at = new Vector2(MathF.Round(left + 16 - board.Width / 2f), bottom - board.Height + 1);
        sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 1, (int)bottom - 3, board.Width + 2, 4), Color.Black * 0.3f);
        sb.Draw(board, at, Color.White);
        if (_farmer is { } f && Vector2.Distance(f, new Vector2(left + 32, bottom) + _camNow) < 56)
        {
            string name = ShopGrowth.Rank(keeper) == 1 ? $"{keeper.Village} {keeper.ShopName}" : $"{keeper.Village}'s {ShopGrowth.SignOf(keeper)}";
            string hours = open ? "Open, come in!" : "Closed. Open 8 am to 5 pm";
            var font = Gfx.Font;
            int wN = font.Measure(name), wH = font.Measure(hours), wBox = Math.Max(wN, wH) + 8;
            var box = new Rectangle((int)(left + 32 - wBox / 2), (int)top + (ShopGrowth.Rank(keeper) >= 4 ? -14 : 2), wBox, 22); // (over the stars)
            sb.Fill(new Rectangle(box.X + 1, box.Y, box.Width - 2, box.Height), Hex(0x2A1E22) * 0.82f);
            sb.Fill(new Rectangle(box.X, box.Y + 1, box.Width, box.Height - 2), Hex(0x2A1E22) * 0.82f);
            font.Draw(sb, name, new Vector2(box.X + (wBox - wN) / 2, box.Y + 2), Hex(0xFFF3D6));
            font.Draw(sb, hours, new Vector2(box.X + (wBox - wH) / 2, box.Y + 12), open ? Hex(0x9FE08A) : Hex(0xF0A080));
        }
    }

    /// <summary>The chimneys smoking this frame, in world pixels: the scene breathes smoke out of them (see Flames).</summary>
    public readonly List<Vector2> Vents = new();

    /// <summary>A chimney that is smoking: noted for the scene's smoke, which rises and leans with the wind.</summary>
    void DrawSmoke(SpriteBatch sb, Vector2 top, int seed, float time)
    {
        if (Mirroring) return;
        if (Vents.Count < 64) Vents.Add(top + _camNow);
    }

    /// <summary>
    /// How the witch's hut stands at a moment: which foot is up (-1 neither), which way the house leans
    /// as its weight goes onto the other foot, and its slow breathing, in pixels (up is negative).
    /// </summary>
    public static (int Lift, int Lean, float Bob) HutPose(int id, float time)
    {
        float t = time + id * 3.7f;
        float cyc = t % 8f;
        int lift = -1, lean = 0;
        float bob = MathF.Round(MathF.Sin(t * 1.3f) * 1.2f);
        if (cyc < 1.1f)
        {
            lift = (int)(t / 8f) % 2;
            lean = lift == 0 ? 1 : -1;
            bob -= cyc < 0.15f || cyc > 0.95f ? 1 : 2;   // it rises a little as the foot comes up
        }
        return (lift, lean, bob);
    }

    /// <summary>The underside of the hut's floor beam, on screen, for a hut whose footprint ends at <paramref name="bottom"/>.</summary>
    public static float HutBase(float bottom, float bob) => MathF.Round(bottom - 4 - Sprites.LegH + 5 + bob);

    /// <summary>Where a hut's cauldron is drawn, from its footprint's left and bottom.</summary>
    public static Vector2 CauldronAt(float left, float bottom) => new(left + 70, bottom - 4 - Sprites.CauldronH + 2);

    /// <summary>
    /// Baba Yaga's hut up on its chicken legs: it breathes, and every few seconds lifts one foot and
    /// sets it down again. Her mortar stands by the left foot and her cauldron bubbles on the right.
    /// </summary>
    void DrawWitchHut(SpriteBatch sb, Building b, float left, float bottom, int season, float time)
    {
        var (lift, lean, bob) = HutPose(b.Id, time);
        float ground = bottom - 4;
        float hutBase = HutBase(bottom, bob);
        sb.Draw(Gfx.Glow, new Rectangle((int)left + 2, (int)ground - 5, 64, 10), Color.Black * 0.32f);
        // The mortar by the left foot.
        sb.Draw(Gfx.Glow, new Rectangle((int)left - 3, (int)ground - 3, 15, 5), Color.Black * 0.3f);
        sb.Draw(Sprites.WitchMortar, new Vector2(left - 2, ground - Sprites.MortarH + 1), Color.White);
        // The legs, the right one a mirror of the left. A planted foot stays put while the house moves above it.
        for (int i = 0; i < 2; i++)
        {
            bool up = lift == i;
            int top = (int)hutBase - 5;
            int h = up ? Sprites.LegH - 2 : (int)MathF.Round(ground) - top;
            var dest = new Rectangle((int)MathF.Round(left + 2 + Sprites.HutLegX[i] - Sprites.LegW / 2f), top, Sprites.LegW, h);
            sb.Draw(Sprites.ChickenLeg[up ? 1 : 0], dest, null, Color.White, 0, Vector2.Zero, i == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
        sb.Draw(Sprites.WitchHut[season], new Vector2(left + 2 + lean, hutBase - Sprites.HutH - Sprites.HutRise), Color.White);

        // The cauldron: flames licking round it and a green brew heaving and popping.
        var cp = CauldronAt(left, bottom);
        sb.Draw(Gfx.Glow, new Rectangle((int)cp.X - 1, (int)cp.Y + Sprites.CauldronH - 5, Sprites.CauldronW + 2, 7), Color.Black * 0.3f);
        for (int i = 0; i < 4; i++)
        {
            float fl = Noise.Hash(i, (int)(time * 12), b.Id);
            int fh = 2 + (int)(fl * 4), fx = (int)cp.X + 5 + i * 4, fy = (int)cp.Y + 17 - fh;
            sb.Fill(fx, fy, 2, fh, new Color(255, 160, 60));
            sb.Fill(fx, fy + fh - 2, 2, 2, new Color(255, 228, 140));
        }
        sb.Draw(Sprites.Cauldron, cp, Color.White);
        float shine = 0.85f + 0.15f * MathF.Sin(time * 3);
        for (int x = 4; x <= 20; x++)
        {
            float dx = (x - 12) / 9f;
            if (MathF.Abs(dx) > 1) continue;
            int heave = MathF.Sin(time * 4 + x * 0.9f) > 0.6f ? -1 : 0;
            sb.Fill((int)cp.X + x, (int)cp.Y + 4 + heave, 1, MathF.Abs(dx) > 0.8f ? 1 : 2,
                (x % 3 == 0 ? new Color(160, 244, 140) : new Color(86, 196, 98)) * shine);
        }
        for (int i = 0; i < 3; i++)
        {
            float run = time * 0.9f + i * 0.37f + b.Id * 0.13f, ph = run % 1f;
            int bx = (int)cp.X + 7 + (int)(Noise.Hash(i, (int)run, 77) * 10);
            int r = ph < 0.8f ? 1 : 2;
            sb.Fill(bx, (int)cp.Y + 3 - (int)(ph * 2), r, r, new Color(206, 255, 186));
        }
    }

    /// <summary>The old drawn smoke: soft grey puffs curling up from a chimney and drifting off with the breeze.</summary>
    static void DrawSmokePuffs(SpriteBatch sb, Vector2 top, int seed, float time)
    {
        const int Puffs = 7;
        float phase = Noise.Hash(seed, 3, 972);
        for (int i = 0; i < Puffs; i++)
        {
            float a = (time * 0.2f + phase + i / (float)Puffs) % 1f;
            var p = top + new Vector2(MathF.Sin(a * 5 + seed) * 1.5f + a * a * 16, -a * 30);
            int r = (int)(1.5f + a * 3.5f);
            float alpha = (1 - a) * Math.Min(1, a * 8) * 0.95f;
            var col = Color.Lerp(new Color(110, 106, 104), new Color(190, 190, 198), a) * alpha;
            // A chunky pixel puff: a square with its corners cut, and a soft halo round it.
            int px = (int)MathF.Round(p.X), py = (int)MathF.Round(p.Y);
            sb.Draw(Gfx.Glow, new Rectangle(px - r * 2, py - r * 2, r * 4, r * 4), col * 0.5f);
            sb.Fill(px - r + 1, py - r, r * 2 - 2, r * 2, col);
            sb.Fill(px - r, py - r + 1, r * 2, r * 2 - 2, col);
        }
    }

    /// <summary>The builders' scaffolding, and what they've left lying about; by day there's hammering, and dust comes down.</summary>
    void DrawBuilders(SpriteBatch sb, Building b, float left, float bottom, float time)
    {
        var tex = Sprites.Scaffold;
        sb.Draw(tex, new Vector2(left - Sprites.ScaffoldLeft, bottom - tex.Height + 2), Color.White);
        var planks = Sprites.WoodPile;
        sb.Draw(Gfx.Glow, new Rectangle((int)left + 51, (int)bottom - 1, planks.Width + 2, 5), Color.Black * 0.3f);
        sb.Draw(planks, new Vector2(left + 52, bottom + 2 - planks.Height), Color.White);
        if (_minutes is < 7 * 60 or >= 19 * 60) return;
        for (int i = 0; i < 5; i++)
        {
            float t = (time * 0.5f + i * 0.37f) % 1;
            float x = left + 8 + Noise.Hash(i, (int)(time * 0.5f + i * 0.37f), 977) * 48;
            sb.Fill(MathF.Round(x), MathF.Round(bottom - 52 + t * 46), 1, 1, new Color(232, 214, 176) * (0.8f * (1 - t)));
        }
    }

    /// <summary>
    /// The odds and ends a household keeps by its front wall, either side of the door: a woodpile, barrels and
    /// crates, a planter, a water butt and bucket, sacks or a bench; and now and then a washing line beside it.
    /// Each cottage keeps its own, picked by where it stands.
    /// </summary>
    void DrawYard(SpriteBatch sb, Building b, float left, float bottom, int season, float time)
    {
        void Put(Sprite tex, float cx, float lift = 0)
        {
            var at = new Vector2(MathF.Round(cx - tex.Width / 2f), bottom - tex.Height - lift);
            sb.Draw(Gfx.Glow, new Rectangle((int)at.X - 1, (int)bottom - 3, tex.Width + 2, 4), Color.Black * 0.3f);
            sb.Draw(tex, at, Color.White);
        }
        void Slot(int pick, float cx)
        {
            switch (pick)
            {
                case 0: Put(Sprites.WoodPile, cx); break;
                case 1: Put(Sprites.Placed["barrel"][0], cx - 4); Put(Sprites.Placed["crate"][0], cx + 6); break;
                case 2: Put(Sprites.Placed["planter"][season % Sprites.Placed["planter"].Length], cx); break;
                case 3: Put(Sprites.WaterButt, cx - 3); Put(Sprites.Bucket, cx + 7); break;
                case 4: Put(Sprites.Sacks, cx); break;
                case 5: Put(Sprites.ChopBlock, cx - 4); Put(Sprites.Bucket, cx + 6); break;
                case 6: Put(Sprites.Placed["barrel"][0], cx - 5); Put(Sprites.Placed["barrel"][0], cx + 6); break;
            }
        }
        const int Picks = 8; // the last is nothing at all
        int a = (int)(Noise.Hash(b.X, b.Y, 973) * Picks), c = (int)(Noise.Hash(b.X, b.Y, 974) * Picks);
        if (c == a) c = (c + 3) % Picks;
        if (a == Picks - 1 && c == Picks - 1) a = 0;
        Slot(a, left + 12);
        Slot(c, left + b.W * 16 - 12);
        // A washing line out to one side, on fine days, if the ground there is open.
        var w = _yardWorld;
        if (w == null || Noise.Hash(b.X, b.Y, 975) > 0.4f || season == 3) return;
        int ty = b.Y + b.H - 1, tx = b.X + b.W;
        for (int x = tx; x < tx + 2; x++)
            if (!w.InBounds(x, ty) || w.BuildingAt(x, ty) != null || !w.Objects[w.Idx(x, ty)].IsEmpty || w.GroundAt(x, ty) != Ground.Grass) return;
        var line = Sprites.WashLine[(int)(Noise.Hash(b.X, b.Y, 976) * 3) % 3][(int)(time * 2 + b.Id) % 2];
        var lat = new Vector2(left + b.W * 16 + 1, bottom - line.Height);
        sb.Draw(Gfx.Glow, new Rectangle((int)lat.X, (int)bottom - 3, line.Width, 4), Color.Black * 0.25f);
        sb.Draw(line, lat, Color.White);
    }

    // ───────────────────────── Depth: shadows and side faces ─────────────────────────

    /// <summary>The screen x the valley is seen from: the farmer, or the middle of the view.</summary>
    float _eye;

    /// <summary>The widest a side face gets, by the time a thing stands this far to one side of the farmer.</summary>
    const float FullSide = 110;

    /// <summary>
    /// Something that stands up: its shadow on the ground, then, for houses, castles and crypts, the
    /// side of it the farmer can see from where they stand (the left wall of a house to their right,
    /// the right wall of one to their left; none when it's straight ahead), then the thing itself.
    /// </summary>
    void Stand(SpriteBatch sb, Sprite tex, Vector2 at, int depth, Color color, float foot, bool shadow = true, float sway = 0)
    {
        float fade = color.A / 255f;
        if (shadow) Sun.Cast(sb, tex, at, foot, fade);
        if (depth > 0 && SideFaces) Side(sb, tex, at, depth, fade);
        if (MathF.Abs(sway) < 0.5f || Mirroring) { sb.Draw(tex, at, color); return; }
        // Swaying in the wind: the crown moves most, the trunk not at all, a band of rows at a time.
        int h = tex.Height;
        var all = tex.Reach;
        for (int y = all.Y; y < all.Bottom; y += 2)
        {
            float k = Math.Max(0, 1 - (y + 1f) / (h * 0.8f));
            float off = MathF.Round(sway * k * k);
            sb.Draw(tex, new Vector2(at.X + all.X + off, at.Y + y), new Rectangle(all.X, y, all.Width, Math.Min(2, all.Bottom - y)), color);
        }
    }

    /// <summary>The breeze across the valley (from the weather; leaves and smoke go with it), set by the play scene.</summary>
    public static float Breeze;

    /// <summary>How far a tree's crown leans in the wind just now, in pixels: each tree on its own beat.</summary>
    static float Sway(int tx, int ty, float time)
    {
        float wind = Math.Min(1, MathF.Abs(Breeze) / 40f);
        float swing = MathF.Sin(time * (1.1f + 0.4f * wind) + tx * 0.37f + ty * 0.21f) * (0.7f + 1.3f * wind);
        return Math.Clamp(swing + Breeze / 30f, -3, 3);
    }

    /// <summary>The side walls on houses, castles and crypts: off for now (the buildings are drawn flat).</summary>
    public static bool SideFaces = false;

    void Side(SpriteBatch sb, Sprite tex, Vector2 at, int depth, float fade)
    {
        float half = tex.Width / 2f, dx = at.X + half - _eye;
        float off = MathF.Abs(dx) - half * 0.4f;
        if (off <= 0) return;
        int n = (int)MathF.Round(depth * Math.Min(1, off / FullSide));
        if (n <= 0) return;
        var (left, right) = Sprites.Faces(tex);
        bool seeLeft = dx > 0;
        var face = seeLeft ? left : right;
        int dir = seeLeft ? -1 : 1;
        // The side facing the sun is lit, the other in shade.
        bool sunny = Sun.Alpha > 0.02f && (dir > 0) == (Sun.Skew < 0);
        float lit = sunny ? 0.86f : 0.66f;
        // The far edge first, dark, then the face from the back forward.
        sb.Draw(face, new Vector2(at.X + dir * (n + 1), at.Y - Rise(n + 1)), new Color(0.28f, 0.24f, 0.26f) * fade);
        for (int i = n; i >= 1; i--)
        {
            float k = lit - 0.1f * (i - 1) / n;
            sb.Draw(face, new Vector2(at.X + dir * i, at.Y - Rise(i)), new Color(k, k, k) * fade);
        }
    }

    /// <summary>The side runs back and a little up the screen.</summary>
    static float Rise(int i) => MathF.Round(i * 0.35f);

    // ───────────────────────── Light ─────────────────────────

    /// <summary>Lamps out in the valley that haven't been lit yet this evening, by their tile.</summary>
    public static HashSet<int>? Unlit;

    /// <summary>Which way a small lighthouse's light looks at a moment (0 to the right, a quarter turn towards the viewer): they all go round together.</summary>
    public static float LighthouseAngle(float time) => time / Heirlooms.LighthouseTurn % 1 * MathF.Tau;

    /// <summary>The small lighthouse at night: a lit lamp room, a soft light round its foot, and one long soft beam that goes round over the fields.</summary>
    static void LighthouseBeam(Lights lights, Vector2 foot, float night, float time)
    {
        var lamp = foot - new Vector2(0, Sprites.LighthouseLight);
        float a = LighthouseAngle(time);
        lights.Add(lamp, 34, new Color(255, 236, 190) * Math.Max(night, 0.1f), 0.22f * night, Sprites.LighthouseLight);
        if (night < 0.05f) return;
        lights.Add(foot - new Vector2(0, 8), 74, new Color(255, 226, 170) * (0.95f * night), 0, 8);
        // Out along the ground, wider and fainter the further it gets. (The ground lies at a slant, so up and down it's shorter.)
        var way = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.62f);
        for (int i = 1; i <= 11; i++)
        {
            float far = i / 11f;
            lights.Add(foot + way * (10 + far * 190), 22 + far * 34, new Color(255, 240, 200) * (night * (1.05f - far * 0.6f)));
        }
    }

    /// <summary>Lamps, torches, fires, lit windows and glowing mushrooms on this map.</summary>
    public static void AddLights(Lights lights, World w, Vector2 cam, float night, float time)
    {
        var (x0, y0, x1, y1) = Range(w, cam, 6);
        x0 = Math.Max(w.MinX, x0 - 6);
        x1 = Math.Min(w.Width - 1, x1 + 6);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var o = w.ObjectAt(tx, ty);
                var foot = new Vector2(tx * 16 + 8 - cam.X, (ty + 1) * 16 - cam.Y);
                if (Unlit is { Count: > 0 } && !w.IsInterior && Unlit.Contains(w.Idx(tx, ty))) continue;
                switch (o.Type)
                {
                    case ObjType.Lantern:
                    {
                        float fl = Flicker(time, tx * 31 + ty * 7, true);
                        lights.Add(foot - new Vector2(0, 24), 78 * fl, Warm * (night * fl), 0.6f * night * fl, 24);
                        break;
                    }
                    case ObjType.Mushroom when o.Variant == 2:
                        lights.Add(foot - new Vector2(0, 6), 18, new Color(110, 190, 255) * night, 0.5f * night);
                        break;
                    case ObjType.Placed when o.Item != null && ItemDb.Exists(o.Item) && ItemDb.Get(o.Item).Place is { Light: > 0 } place:
                    {
                        float height = o.Item switch { "torch" => 20, "lamp_post" => 28, "floor_lamp" => 24, "fireplace" => 10, "furnace" => 6, "brazier" => 14, "winter_tree" => 20, "bone_lantern" => 9, "shadow_lamp" => 17, "gem_lamp" => 17, "candelabra" => 18, "moon_lily" => 20, "star_globe" => 18, "aquarium" => 12, Dungeons.Sconce => 13,
                            "bread_oven" or "shop_forge" => 22, "iron_stove" => 14, "home_night" => 24, "home_table" => 20, "home_lens" => 20, "boat_shelf" => 44, "lantern_stand" => 26, "paper_lanterns" => 20, "stove" => 7, "jack_o_lantern" => 6, _ => 8 };
                        bool fire = o.Item is "torch" or "campfire" or "fireplace" or "furnace" or "brazier" or Dungeons.Sconce or "bread_oven" or "shop_forge" or "iron_stove" or "stove" or "jack_o_lantern";
                        if (w.IsSomebodys && ShopRooms.Fitting(o.Item) is { } fitting) foot.X += (fitting.W - 1) * 8; // (from the middle of a wide one)
                        float fl = Flicker(time, tx * 31 + ty * 7, fire);
                        float r = place.Light * fl;
                        if (o.Item == "waystone") height = 16;
                        if (o.Item == Smelting.Furnace && !(Kilns.TryGetValue((tx, ty), out var kiln) && kiln.Burning)) (r, fl) = (r * 0.4f, fl * 0.35f); // (only embers)
                        var col = fire ? new Color(255, 170, 90) : o.Item == "winter_tree" ? new Color(255, 200, 170)
                            : o.Item == "waystone" ? new Color(120, 235, 225)
                            : o.Item == "bone_lantern" ? new Color(140, 255, 185)
                            : o.Item == "shadow_lamp" ? new Color(190, 120, 255)
                            : o.Item == "gem_lamp" ? new Color(215, 170, 255)
                            : o.Item is "moon_lily" or "star_globe" ? new Color(170, 195, 255)
                            : o.Item == "aquarium" ? new Color(120, 205, 240)
                            : o.Item == "ice_wall" ? new Color(150, 215, 255)
                            : o.Item == "obsidian_wall" ? new Color(200, 120, 255) : Warm;
                        if (Sprites.MagicGlow.TryGetValue(o.Item, out var magic)) (col, height) = (magic.Col, magic.Height);
                        if (o.Item == Heirlooms.Everbloom) (col, height) = (Sprites.BloomColor(time), 18);
                        if (o.Item == Heirlooms.Lighthouse)
                        {
                            LighthouseBeam(lights, foot, night, time);
                            break;
                        }
                        // Indoors the lights burn all day; outside they only matter after dark.
                        float k = (w.IsInterior ? 1 : Math.Max(night, 0.15f)) * fl;
                        lights.Add(foot - new Vector2(0, height), r, col * k, (fire ? 0.7f : 0.5f) * k, height);
                        break;
                    }
                }
            }

        foreach (var b in w.Buildings)
        {
            if (b.Kind == BuildingKind.WitchHut)
            {
                // Spell-green light from the windows and lanterns, and the cauldron's fire.
                float hl = b.X * 16 - cam.X, hb = (b.Y + b.H) * 16 - cam.Y;
                if (hl < -140 || hl > HighmeadowGame.ViewW + 60 || hb < -40 || hb > HighmeadowGame.ViewH + 120) continue;
                var (_, lean, bob) = HutPose(b.Id, time);
                float hutTop = HutBase(hb, bob) - Sprites.HutH;
                float lit = night * Flicker(time, b.Id * 13 + 5, false);
                for (int i = 0; i < Sprites.HutLights.Length; i++)
                {
                    var p = Sprites.HutLights[i];
                    lights.Add(new Vector2(hl + 2 + lean + p.X, hutTop + p.Y), i == 2 ? 24 : 34, new Color(150, 240, 160) * (0.55f * lit), 0.1f * lit);
                }
                var cp = CauldronAt(hl, hb);
                lights.Add(cp + new Vector2(12, 12), 58, new Color(255, 170, 90) * (0.9f * night * Flicker(time, b.Id * 7 + 1, true)), 0.4f * night);
                continue;
            }
            if (b.Kind == BuildingKind.Stall)
            {
                // The lantern on Bruno's stand burns all night.
                float fl = Flicker(time, b.Id * 11 + 3, true);
                var lamp = new Vector2(b.X * 16 - Sprites.SeedStandLeft + Sprites.SeedStandLamp.X, (b.Y + b.H) * 16 - Sprites.SeedStandH + Sprites.SeedStandLamp.Y) - cam;
                lights.Add(lamp, 66 * fl, Warm * (0.95f * night * fl), 0.55f * night * fl, Sprites.SeedStandH - Sprites.SeedStandLamp.Y);
                continue;
            }
            if (b.Kind == BuildingKind.HorseStand)
            {
                float fl = Flicker(time, b.Id * 11 + 3, true);
                var lamp = new Vector2(b.X * 16 - Sprites.StableLeft + Sprites.StableLamp.X, (b.Y + b.H) * 16 - Sprites.StableH + 3 + Sprites.StableLamp.Y) - cam;
                lights.Add(lamp, 74 * fl, Warm * (0.95f * night * fl), 0.55f * night * fl, Sprites.StableH - Sprites.StableLamp.Y);
                continue;
            }
            if (HomesteadLights(lights, b, cam, night, time)) continue;
            if (b.Kind is not (BuildingKind.Cabin or BuildingKind.House or BuildingKind.VillagerHouse)) continue;
            float left = b.X * 16 - cam.X, top = (b.Y + b.H) * 16 - 64 - cam.Y;
            if (left < -120 || left > HighmeadowGame.ViewW + 60 || top < -120 || top > HighmeadowGame.ViewH + 40) continue;
            // Lamplight behind the windows wavers a little, and now and then blinks.
            float night0 = night;
            night *= Flicker(time, b.Id * 13 + 5, false);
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
                if (b.Grown > 0)
                {
                    lights.Add(new Vector2(left + 13, bottom - 46), 38, Warm * (0.75f * night), 0.28f * night);
                    lights.Add(new Vector2(left + 51, bottom - 46), 38, Warm * (0.75f * night), 0.28f * night);
                }
                if (LanternAt(b)) lights.Add(new Vector2(left + 25, bottom - 20), 44, Warm * (0.95f * night), 0.5f * night, 18);
            }
            else
            {
                float bottom = (b.Y + b.H) * 16 - cam.Y;
                lights.Add(new Vector2(left + 13, bottom - 23), 50, Warm * (0.9f * night), 0.35f * night);
                lights.Add(new Vector2(left + 53, bottom - 23), 50, Warm * (0.9f * night), 0.35f * night);
            }
            night = night0;
        }
    }

    /// <summary>Things lit from inside: windows at night, and the bulbs on the Christmas tree.</summary>
    public static void DrawGlowing(SpriteBatch sb, World w, Vector2 cam, float night, float time)
    {
        if (night < 0.02f) return;
        foreach (var b in w.Buildings)
        {
            float left = b.X * 16 - cam.X, bottom = (b.Y + b.H) * 16 - cam.Y;
            if (left < -120 || left > HighmeadowGame.ViewW + 60) continue;
            var glow = Color.White * (night * Flicker(time, b.Id * 13 + 5, false));
            if (Sprites.GlowOf(b) is { } lit) sb.Draw(lit, new Vector2(left - Sprites.BuildingLeft(b.Kind), bottom - lit.Height), glow);
            else if (b.Kind == BuildingKind.VillagerHouse)
            {
                var g = Sprites.CottageGlowOf(b.Style, b.Grown);
                sb.Draw(g, new Vector2(left, bottom - g.Height), glow);
            }
            else if (b.Kind == BuildingKind.WitchHut)
            {
                var (_, lean, bob) = HutPose(b.Id, time);
                sb.Draw(Sprites.WitchHutGlow, new Vector2(left + 2 + lean, HutBase(bottom, bob) - Sprites.HutH - Sprites.HutRise), glow * 0.85f);
                // The fire under the cauldron and the brew in it shine in the dark.
                var cp = CauldronAt(left, bottom);
                for (int i = 0; i < 4; i++)
                {
                    float fl = Noise.Hash(i, (int)(time * 12), b.Id);
                    int fh = 2 + (int)(fl * 4), fx = (int)cp.X + 5 + i * 4, fy = (int)cp.Y + 17 - fh;
                    sb.Fill(fx, fy, 2, fh, new Color(230, 96, 24) * (0.55f * night));
                    sb.Fill(fx, fy + fh - 2, 2, 2, new Color(255, 170, 60) * (0.6f * night));
                }
                for (int x = 5; x <= 19; x++)
                    sb.Fill((int)cp.X + x, (int)cp.Y + 4 + (MathF.Sin(time * 4 + x * 0.9f) > 0.6f ? -1 : 0), 1, 1, new Color(90, 200, 90) * (0.5f * night));
            }
        }
        if (w.IsInterior) return;

        var (x0, y0, x1, y1) = Range(w, cam, 3);

        // Waystone runes glow in the dark, breathing slowly.
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                if (w.ObjectAt(tx, ty) is not { Type: ObjType.Placed, Item: "waystone" }) continue;
                float breathe = 0.65f + 0.35f * MathF.Sin(time * 2.2f + tx * 0.7f);
                var c = new Vector2(tx * 16 - cam.X, (ty + 1) * 16 - 30 - cam.Y) + Sprites.RuneCentre;
                sb.Draw(Gfx.Glow, new Rectangle((int)c.X - 9, (int)c.Y - 11, 18, 22), Sprites.RuneMid * (0.55f * breathe * night));
            }

        // Christmas tree bulbs: each twinkles on its own beat, with a slow wave running up the tree.
        var bulbs = Sprites.TreeBulbs;
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                if (w.ObjectAt(tx, ty) is not { Type: ObjType.Placed, Item: "winter_tree" }) continue;
                float left = MathF.Round(tx * 16 + 8 - 12 - cam.X), top = (ty + 1) * 16 - 40 - cam.Y;
                for (int i = 0; i < bulbs.Length; i++)
                {
                    float beat = MathF.Sin(time * (1.7f + i % 3 * 0.6f) + i * 2.1f) * 0.5f + 0.5f;
                    float wave = MathF.Sin(time * 2.4f - bulbs[i].Y * 0.25f) * 0.5f + 0.5f;
                    float on = Math.Clamp(0.25f + beat * 0.5f + wave * 0.4f, 0, 1) * night;
                    var col = BulbColors[i % BulbColors.Length];
                    var p = new Vector2(left + bulbs[i].X, top + bulbs[i].Y);
                    sb.Draw(Gfx.Glow, new Rectangle((int)p.X - 4, (int)p.Y - 4, 9, 9), col * (0.45f * on));
                    sb.Fill(p.X, p.Y, 1, 1, Color.Lerp(col, Color.White, 0.4f) * on);
                }
                // The star.
                float star = 0.7f + 0.3f * MathF.Sin(time * 3.1f + tx);
                sb.Draw(Gfx.Glow, new Rectangle((int)left + 7, (int)top - 3, 11, 11), new Color(255, 230, 150) * (0.6f * star * night));
            }
    }
}
