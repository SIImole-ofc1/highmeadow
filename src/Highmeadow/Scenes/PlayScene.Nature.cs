using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// Fire, smoke and leaves: flames licking up from every torch, campfire, brazier and sconce in view (and the
/// farmer's own torch), smoke from the chimneys, and leaves dropping off the trees to lie in the grass until
/// the wind or the farmer's feet send them on. All of it leans with the wind.
/// </summary>
public sealed partial class PlayScene
{
    readonly Flames _flames = new();
    readonly Leaves _leaves = new();
    readonly List<(Vector2 Ground, float Height, Color[] Colors, float Rate)> _leafTrees = new();
    float _leafScan;
    Vector2 _lastFeet;
    World? _natureWorld;

    static readonly Color[] FallLeaves = { Hex(0xE8A030), Hex(0xD9602A), Hex(0xB83A24), Hex(0xF2C848), Hex(0x9A5A2A), Hex(0xC8782E) };
    static readonly Color[] MapleLeaves = { Hex(0xD9402A), Hex(0xB82A24), Hex(0xE8702E), Hex(0xF09A3A) };
    static readonly Color[] GreenLeaves = { Hex(0x5E9A3A), Hex(0x7AB84A), Hex(0x4A7A2E) };
    static readonly Color[] Petals = { Hex(0xF4B8C8), Hex(0xFAD4DE), Hex(0xFFFFFF) };
    static readonly Color[] Needles = { Hex(0x3E6A3A), Hex(0x6A5A3A) };

    /// <summary>How fast a placed fire burns and how high its flames start, from its foot.</summary>
    static (float Size, float Height)? FireOf(string? item) => item switch
    {
        "torch" => (0.65f, 18),
        "campfire" => (1.35f, 6),
        "brazier" => (1.05f, 13),
        "fireplace" => (1f, 8),
        Dungeons.Sconce => (0.55f, 12),
        _ => null,
    };

    float _devFell = -1;

    /// <summary>For screenshots: fells the nearest tree and breaks the nearest rock, as if by axe and pickaxe.</summary>
    void DevFell()
    {
        var w = _s.World;
        var me = _player.Tile;
        Point? tree = null, rock = null;
        for (int r = 1; r < 9 && (tree == null || rock == null); r++)
            for (int y = me.Y - r; y <= me.Y + r; y++)
                for (int x = me.X - r; x <= me.X + r; x++)
                {
                    if (!w.InBounds(x, y)) continue;
                    var t = w.ObjectAt(x, y).Type;
                    if (tree == null && t is ObjType.Oak or ObjType.Birch) tree = new Point(x, y);
                    if (rock == null && t == ObjType.Rock) rock = new Point(x, y);
                }
        if (tree is { } tp)
        {
            var o = w.ObjectAt(tp.X, tp.Y);
            w.ObjectAt(tp.X, tp.Y) = WorldObject.Of(ObjType.Stump, o.Type == ObjType.Birch ? 1 : 0, 3);
            StartTreeFall(new GameEvent(Fx.TreeFall, tp.X, tp.Y, Amount: (int)o.Type | o.Variant << 8));
        }
        if (rock is { } rp)
        {
            int v = w.ObjectAt(rp.X, rp.Y).Variant;
            w.ObjectAt(rp.X, rp.Y) = default;
            BreakApart(Art.Sprites.Rock[(int)_s.Clock.Season][v % 3], rp.X, rp.Y, 2, 2, 80);
        }
    }

    void UpdateNature(float dt)
    {
        if (_devFell > 0 && (_devFell -= dt) <= 0) DevFell();
        var w = _s.World;
        if (!ReferenceEquals(w, _natureWorld))
        {
            // A new place: last place's leaves and smoke stay behind.
            _natureWorld = w;
            _flames.Clear();
            _leaves.Clear();
            _leafTrees.Clear();
            _leafScan = 0;
        }
        bool outside = !w.IsInterior;
        float wind = outside ? _view.Ambient.WindX : 0;
        _flames.Wind = wind;
        _leaves.Wind = wind;
        WorldRenderer.Breeze = wind;
        _leaves.Gustiness = _view.Ambient.Gustiness;

        // Fires in view.
        var cam = BaseCam;
        int vw = HighmeadowGame.ViewW, vh = HighmeadowGame.ViewH;
        int x0 = Math.Max(w.MinX, (int)MathF.Floor(cam.X / 16) - 1), x1 = Math.Min(w.Width - 1, (int)MathF.Floor((cam.X + vw) / 16) + 1);
        int y0 = Math.Max(0, (int)(cam.Y / 16) - 1), y1 = Math.Min(w.Height - 1, (int)((cam.Y + vh) / 16) + 3);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var o = w.ObjectAt(x, y);
                if (o.Type != ObjType.Placed || FireOf(o.Item) is not { } fire) continue;
                _flames.Fire(new Vector2(x * 16 + 8, (y + 1) * 16 - fire.Height), fire.Size, dt);
            }
        if (_player.TorchShown && (_player.Doorway?.Depth ?? 0) < 0.35f) _flames.Fire(_player.TorchFlame + new Vector2(0, 2), 0.45f, dt);
        foreach (var ((kx, ky), kiln) in WorldRenderer.Kilns)
            if (kiln.Burning && kiln.Done == 0 && kx >= x0 && kx <= x1 && ky >= y0 && ky <= y1) _flames.Chimney(new Vector2(kx * 16 + 8, ky * 16 - 9), 0.45f, dt);
        foreach (var vent in _view.Renderer.Vents) _flames.Chimney(vent, 1, dt);
        _flames.Update(dt);

        // Leaves let go of the trees in view: lots in fall, petals in spring, a few green ones in a summer wind.
        var feet = _player.Pos;
        var feetVel = dt > 0 ? (feet - _lastFeet) / dt : Vector2.Zero;
        _lastFeet = feet;
        if (outside && !w.IsDungeon)
        {
            _leafScan -= dt;
            if (_leafScan <= 0)
            {
                bool first = _leafTrees.Count == 0 && _leaves.Count == 0;
                _leafScan = 0.6f;
                ScanLeafTrees(w, x0, x1, y0, y1);
                // Arriving in fall, the leaves of the last few days already lie about under the trees.
                if (first && _s.Clock.Season == Season.Fall)
                    foreach (var t in _leafTrees)
                        if (t.Colors != Needles) _leaves.Scatter(t.Ground, 22, 10, t.Colors);
            }
            foreach (var t in _leafTrees)
                if (_rng.NextDouble() < t.Rate * dt)
                    _leaves.Drop(t.Ground, t.Height, t.Colors[_rng.Next(t.Colors.Length)]);
        }
        if (feetVel.LengthSquared() > 250000) feetVel = Vector2.Zero; // a teleport or a door, not a step
        _leaves.Update(dt, feet, _player.Z < 2 ? feetVel : Vector2.Zero, 420);
    }

    void ScanLeafTrees(World w, int x0, int x1, int y0, int y1)
    {
        _leafTrees.Clear();
        var season = _s.Clock.Season;
        if (season == Season.Winter) return;
        float windy = Math.Clamp((-_view.Ambient.WindX - 6) / 46f, 0, 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var o = w.ObjectAt(x, y);
                if (o.Type is not (ObjType.Oak or ObjType.Birch or ObjType.Pine)) continue;
                bool maple = o.Type == ObjType.Oak && o.Variant >= WorldGen.MapleVariant && o.Variant < WorldGen.WillowVariant;
                bool cherry = o.Type == ObjType.Birch && o.Variant >= WorldGen.CherryVariant;
                Color[] colors;
                float rate;
                if (o.Type == ObjType.Pine) { colors = Needles; rate = season == Season.Fall ? 0.03f : 0.01f; }
                else if (maple) { colors = MapleLeaves; rate = 0.22f; }
                else if (cherry && season != Season.Fall) { colors = Petals; rate = season == Season.Spring ? 0.3f : 0.05f; }
                else if (season == Season.Fall) { colors = FallLeaves; rate = 0.28f; }
                else { colors = GreenLeaves; rate = 0.012f + 0.1f * windy; }
                rate *= 1 + 1.5f * windy;
                float height = o.Type == ObjType.Oak ? 34 : 28;
                _leafTrees.Add((new Vector2(x * 16 + 8, (y + 1) * 16 - 2), height, colors, rate));
            }
    }

    /// <summary>The leaf colours of a felled tree, for the shower when it hits the ground.</summary>
    Color[] LeavesOf(ObjType kind, int variant)
    {
        var season = _s.Clock.Season;
        if (kind == ObjType.Pine) return Needles;
        if (kind == ObjType.Oak && variant >= WorldGen.MapleVariant && variant < WorldGen.WillowVariant) return MapleLeaves;
        if (kind == ObjType.Birch && variant >= WorldGen.CherryVariant && season == Season.Spring) return Petals;
        return season == Season.Fall ? FallLeaves : season == Season.Winter ? Needles : GreenLeaves;
    }

    void DrawGroundLeaves(SpriteBatch sb, Vector2 cam)
    {
        _view.ExtraHeat ??= (b, c) =>
        {
            // The super swing's fire throws up a great shimmer of heat.
            if (_fire.Count < 40) return;
            float r = 30 + 20 * Math.Min(1, _fire.Count / 1500f);
            Lights.Glow(b, _player.Pos - c - new Vector2(0, 12), r, new Color(255, 0, 0) * Math.Min(1, _fire.Count / 400f));
        };
        _view.ExtraGlow ??= (b, c) =>
        {
            _flames.DrawGlow(b, c);
            _fire.DrawGlow(b, c);
        };
        _leaves.DrawGround(sb, cam);
    }

    void DrawNatureOver(SpriteBatch sb, Vector2 cam)
    {
        _flames.Draw(sb, cam);
        _leaves.DrawAir(sb, cam);
    }
}
