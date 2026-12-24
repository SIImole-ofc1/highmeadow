using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// A small map of the valley around the farmer, in whichever corner the settings choose: a pixel
/// a tile, the whole valley from the foot of the peaks to the bottom and 96 tiles across. The
/// farmer is a blinking dot and a faint frame shows what's on screen. Hidden indoors.
/// </summary>
public sealed class Minimap
{
    public const int Cols = 96, Rows = WorldGen.Height - WorldGen.Horizon;

    /// <summary>The corners the map can sit in, as chosen in Settings.</summary>
    public enum Place { TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>Which corner the map sits in: set by the scene from the settings.</summary>
    public static Place Corner = Place.TopLeft;

    public static readonly string[] PlaceNames = { "Top left", "Top right", "Bottom left", "Bottom right" };

    /// <summary>
    /// Where the map's panel goes. Top right, it hangs under the hearts. Along the bottom it keeps
    /// clear of the hotbar and the torch slot (rising above them on a narrow screen), and on the
    /// right of the energy and mana bars.
    /// </summary>
    public static Rectangle Box
    {
        get
        {
            int w = Cols + 8, h = Rows + 8, vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
            var hotbar = Hud.Hotbar;
            var low = new Rectangle(Hud.TorchBox.X, hotbar.Y - 14, hotbar.Right - Hud.TorchBox.X, vh - hotbar.Y + 14);
            Rectangle r;
            switch (Corner)
            {
                case Place.TopRight:
                    return new Rectangle(vw - 4 - w, Hud.HeartsBottom + 3, w, h);
                case Place.BottomLeft:
                    r = new Rectangle(4, vh - 4 - h, w, h);
                    break;
                case Place.BottomRight:
                    r = new Rectangle(vw - 42 - w, vh - 4 - h, w, h);
                    break;
                default:
                    return new Rectangle(4, 4, w, h);
            }
            if (r.Intersects(low)) r.Y = low.Y - 3 - h;
            return r;
        }
    }

    readonly Color[] _px = new Color[Cols * Rows];
    Texture2D? _tex;
    bool _dirty;
    float _refresh;
    int _x0 = int.MinValue, _top;
    World? _world;

    /// <summary>Redraws the map now and then, and straight away when the farmer has moved it along.</summary>
    public void Update(float dt, GameState s, Vector2 farmer)
    {
        var w = s.World;
        if (w.IsInterior) return;
        int x0 = Math.Clamp((int)MathF.Floor(farmer.X / World.Tile) - Cols / 2, w.MinX, Math.Max(w.MinX, w.Width - Cols));
        _refresh -= dt;
        if (_refresh > 0 && x0 == _x0 && w == _world) return;
        _refresh = 0.4f;
        _x0 = x0;
        _world = w;
        _top = w.Horizon;
        Paint(w, s.Clock.Season);
        _dirty = true;
    }

    void Paint(World w, Season season)
    {
        var grass = season switch
        {
            Season.Summer => Hex(0x5A9E3E),
            Season.Fall => Hex(0xA99A48),
            Season.Winter => Hex(0xDCE6EC),
            _ => Hex(0x6DB04A),
        };
        for (int r = 0; r < Rows; r++)
        {
            int y = _top + r;
            for (int c = 0; c < Cols; c++)
            {
                int x = _x0 + c;
                _px[r * Cols + c] = w.InBounds(x, y) ? TileColor(w, x, y, grass, season) : Hex(0x2A1E22);
            }
        }
        foreach (var b in w.Buildings)
        {
            var roof = b.Kind switch
            {
                BuildingKind.Cabin => Hex(0xC4532F),
                BuildingKind.VillagerHouse or BuildingKind.House => Hex(0x9E5A3A),
                BuildingKind.Well => Hex(0x8C96A0),
                BuildingKind.Castle => Hex(0xB8B4C2),
                BuildingKind.Crypt => Hex(0x6E6A62),
                BuildingKind.WitchHut => Hex(0x7A4A9A),
                BuildingKind.Greenhouse => Hex(0xB8E0E0),
                BuildingKind.Workshop => Hex(0x6E7E8A),
                BuildingKind.Treehouse => Hex(0x4E8A44),
                BuildingKind.Windmill => Hex(0xE8DCC0),
                BuildingKind.FishPond => Hex(0x4A8CC0),
                BuildingKind.HotSpring => Hex(0x7CC8C8),
                BuildingKind.Watchtower => Hex(0xA87A48),
                BuildingKind.HorseStand => Hex(0xD9A441),
                _ => Hex(0x8B6A3E),
            };
            for (int y = b.Y; y < b.Y + b.H; y++)
                for (int x = b.X; x < b.X + b.W; x++)
                {
                    int c = x - _x0, r = y - _top;
                    if (c >= 0 && c < Cols && r >= 0 && r < Rows)
                        _px[r * Cols + c] = y == b.Y + b.H - 1 ? roof.Mul(0.75f) : roof;
                }
        }
    }

    static Color TileColor(World w, int x, int y, Color grass, Season season)
    {
        ref var o = ref w.ObjectAt(x, y);
        Color? thing = o.Type switch
        {
            ObjType.Pine => Hex(0x2C5A38),
            ObjType.Oak => o.Variant >= WorldGen.WillowVariant ? Hex(0x7AA83E) : o.Variant >= WorldGen.MapleVariant ? Hex(0xB8382E) : Hex(0x3A6A2C),
            ObjType.Birch => o.Variant >= WorldGen.CherryVariant ? Hex(0xEC98B8) : season == Season.Fall ? Hex(0xD9B040) : Hex(0x88AE5A),
            ObjType.Bush or ObjType.BerryBush => Hex(0x467E36),
            ObjType.Stump or ObjType.Log => Hex(0x7A5A3A),
            ObjType.Rock or ObjType.Boulder => Hex(0x8E8C88),
            ObjType.Ore => Hex(0xA89A86),
            ObjType.Fence => Hex(0x9A7A50),
            ObjType.Lantern => Hex(0xF2C14E),
            ObjType.Placed when o.Item == "waystone" => Hex(0x7FF3E6),
            ObjType.Placed when o.Item == GameState.SatchelId => Hex(0xE45AE8),
            ObjType.Placed => Hex(0xC9B48A),
            _ => null,
        };
        if (thing is { } t) return t;
        if (w.CropAt(x, y) != null) return Hex(0x9ACD32);

        var ground = w.GroundAt(x, y) switch
        {
            Ground.Path => Hex(0xC9A26B),
            Ground.Tilled => w.IsWatered(x, y) ? Hex(0x5E3F28) : Hex(0x7A5233),
            Ground.Water => Hex(0x4B90C2),
            Ground.Cliff => Hex(0x6E5C4A),
            Ground.Stairs => Hex(0xA08A6A),
            Ground.Sand => Hex(0xE0CC8E),
            Ground.Floor => Hex(0xB9AE9E),
            Ground.Wall => Hex(0x5A4A40),
            Ground.Backdrop => Hex(0x9FB6C8),
            _ => grass,
        };
        // Higher terraces are a little paler, so the slopes show.
        int level = w.LevelAt(x, y);
        return level > 0 ? Color.Lerp(ground, Color.White, Math.Min(0.3f, level * 0.07f)) : ground;
    }

    /// <summary>Other farmers on this map, in multiplayer: shown as blue dots.</summary>
    public readonly List<Vector2> Friends = new();

    /// <summary>Round about where something hidden lies, in tiles, and the colour of whoever asked for it.</summary>
    public readonly List<(Vector2 At, Color Ink)> Rings = new();

    public void Draw(SpriteBatch sb, World w, Vector2 farmer, Vector2 cam, float time)
    {
        if (w.IsInterior || w != _world) return;
        _tex ??= new Texture2D(sb.GraphicsDevice, Cols, Rows);
        if (_dirty) GlUpload.Set(_tex, null, _px);
        _dirty = false;
        var box = Box;
        sb.Panel(box);
        var inner = new Rectangle(box.X + 4, box.Y + 4, Cols, Rows);
        sb.Draw(_tex, inner, Color.White);

        // What's on screen right now.
        int vx = (int)MathF.Floor(cam.X / World.Tile) - _x0, vy = (int)MathF.Floor(cam.Y / World.Tile) - _top;
        int vw = HighmeadowGame.ViewW / World.Tile, vh = HighmeadowGame.ViewH / World.Tile;
        var view = Rectangle.Intersect(new Rectangle(inner.X + vx, inner.Y + vy, vw, vh), inner);
        if (view.Width > 2 && view.Height > 2) sb.Border(view, Color.White * 0.45f);

        foreach (var (at, ink) in Rings)
        {
            int rx = inner.X + (int)MathF.Round(at.X) - _x0, ry = Math.Clamp(inner.Y + (int)MathF.Round(at.Y) - _top, inner.Y + 4, inner.Bottom - 5);
            if (rx < inner.X || rx >= inner.Right)
            {
                // Off the map: an arrow at its edge, on the side where it is.
                bool west = rx < inner.X;
                int ax = west ? inner.X + 1 + (int)(time * 2) % 2 : inner.Right - 2 - (int)(time * 2) % 2;
                for (int i = 0; i < 4; i++) sb.Fill(new Rectangle(ax + (west ? i : -i), ry - i, 1, 2 * i + 1), i == 3 ? Hex(0x2A1E22) : Hex(0xFFE9A0));
                sb.Fill(new Rectangle(ax + (west ? 1 : -1), ry, 1, 1), ink);
                continue;
            }
            float beat = 6 + MathF.Sin(time * 3) * 0.7f;
            for (int i = 0; i < 26; i++)
            {
                float a = i * MathF.Tau / 26 + time * 0.4f;
                var p = new Point(rx + (int)MathF.Round(MathF.Cos(a) * beat), ry + (int)MathF.Round(MathF.Sin(a) * beat));
                if (inner.Contains(p)) sb.Fill(new Rectangle(p.X, p.Y, 1, 1), i % 13 < 9 ? Hex(0xFFE9A0) : ink);
            }
        }

        foreach (var f in Friends)
        {
            int fx = inner.X + (int)MathF.Floor(f.X / World.Tile) - _x0, fy = inner.Y + (int)MathF.Floor(f.Y / World.Tile) - _top;
            if (!inner.Contains(fx, fy)) continue;
            sb.Fill(new Rectangle(fx - 2, fy - 2, 5, 5), Hex(0x2A1E22));
            sb.Fill(new Rectangle(fx - 1, fy - 1, 3, 3), Hex(0x5AB4FF));
        }

        // The farmer.
        int px = inner.X + (int)MathF.Floor(farmer.X / World.Tile) - _x0, py = inner.Y + (int)MathF.Floor(farmer.Y / World.Tile) - _top;
        if (!inner.Contains(px, py)) return;
        bool bright = time % 0.9f < 0.6f;
        sb.Fill(new Rectangle(px - 2, py - 2, 5, 5), Hex(0x2A1E22));
        sb.Fill(new Rectangle(px - 1, py - 1, 3, 3), bright ? Hex(0xFF5A3C) : Hex(0xB5452F));
    }
}
