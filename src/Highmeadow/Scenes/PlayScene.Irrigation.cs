using Highmeadow.Core;
using Highmeadow.Play;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Scenes;

/// <summary>
/// Sprinklers at work: from dawn until half past seven, every sprinkler with water throws arcs of
/// drops over the soil it waters, its nozzle turning, with the hiss and tick of the spray close by.
/// One that has just got water gives a short first spray.
/// </summary>
public sealed partial class PlayScene
{
    readonly Dictionary<Point, float> _sprayBurst = new();
    readonly List<(Vector2 Foot, int Reach, float Angle, float Height)> _jets = new();
    float _sprayAngle;

    bool MorningSpray(float hour) => !_s.World.IsInterior && hour >= 6 && hour < 7.5f && _s.Weather != Weather.Rain;

    void StartSpray(GameEvent e)
    {
        _sprayBurst[new Point(e.X, e.Y)] = 2.8f;
        var at = new Vector2(e.X * 16 + 8, e.Y * 16 + 12);
        SfxAt("water", at, 0.7f);
        Parts.Splash(at, 6);
    }

    void UpdateSprinklers(float dt)
    {
        var w = _s.World;
        bool morning = MorningSpray(_s.Clock.SmoothHour);
        foreach (var key in _sprayBurst.Keys.ToList())
            if ((_sprayBurst[key] -= dt) <= 0) _sprayBurst.Remove(key);
        WorldRenderer.SprinklersOn = !w.IsInterior && (morning || _sprayBurst.Count > 0);
        _jets.Clear();
        if (!WorldRenderer.SprinklersOn) return;

        _sprayAngle += dt * 3.4f;
        var view = ViewRect();
        view.Inflate(48, 48);
        int x0 = Math.Max(w.MinX, (int)Math.Floor(view.Left / 16.0)), x1 = Math.Min(w.Width - 1, (int)Math.Floor(view.Right / 16.0));
        int y0 = Math.Max(0, view.Top / 16), y1 = Math.Min(w.Height - 1, view.Bottom / 16);
        float nearest = float.MaxValue;
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                var o = w.ObjectAt(tx, ty);
                if (!Irrigation.IsSprinkler(o.Item) || !Irrigation.IsWet(o)) continue;
                if (!morning && !_sprayBurst.ContainsKey(new Point(tx, ty))) continue;
                int reach = Irrigation.Reach(o.Item);
                var foot = new Vector2(tx * 16 + 8, ty * 16 + 14);
                nearest = Math.Min(nearest, Vector2.Distance(foot, _player.Pos));
                float height = reach == 1 ? 10 : 13;
                float jet = _sprayAngle * (reach == 1 ? 1 : 0.75f) + tx * 1.7f + ty * 0.9f;
                _jets.Add((foot, reach, jet, height));
                if (reach > 1) _jets.Add((foot, reach, jet + MathF.PI, height));   // the iron one throws two ways
                float rate = reach == 1 ? 70 : 120, want = rate * dt;
                int n = (int)want + (Rand(0, 1) < want - (int)want ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    // Drops shaken off the jet, landing anywhere out to the edge of its reach.
                    float a = jet + Rand(-0.45f, 0.45f) + (reach > 1 && Rand(0, 1) < 0.5f ? MathF.PI : 0);
                    float dist = (reach * 16 + 6) * MathF.Sqrt(Rand(0.1f, 1f));
                    var to = foot + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.72f) * dist;
                    Parts.Spray(foot, height, to, 0.3f + dist / 16f * 0.08f, Rand(0, 1) < 0.3f ? 2 : 1);
                }
            }
        if (nearest < 220) _g.Audio.Loop("sprinkler", 0.55f * (1 - nearest / 220));
    }

    /// <summary>A fine mist over each bed being watered, and the jet itself arcing out from the nozzle.</summary>
    void DrawSprinklerJets(SpriteBatch sb, Vector2 cam, float t)
    {
        foreach (var (foot, reach, angle, height) in _jets)
        {
            var at = foot - cam;
            int size = (reach * 2 + 1) * 16;
            float pulse = 0.07f + 0.02f * MathF.Sin(t * 3 + foot.X);
            sb.Draw(Gfx.Glow, new Rectangle((int)(at.X - size / 2f), (int)(at.Y - 6 - size * 0.36f), size, (int)(size * 0.72f)), Color.White * pulse);
            var dir = new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.72f);
            float dist = reach * 16 + 6, arc = 5 + reach * 3;
            const int Steps = 14;
            for (int i = 1; i <= Steps; i++)
            {
                float k = i / (float)Steps;
                float z = height * (1 - k) + arc * 4 * k * (1 - k);
                var p = at + dir * dist * k - new Vector2(0, z);
                float a = 0.85f - 0.55f * k;
                sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), k < 0.35f ? 2 : 1, 1, new Color(225, 242, 255) * a);
            }
        }
    }
}

public sealed partial class PlayScene
{
    /// <summary>
    /// For screenshots: a pump at the farm's well, a channel along to the tilled patch, a copper
    /// sprinkler in the patch and an iron one in a bigger bed beside it, all with crops.
    /// </summary>
    void DevSprinklers()
    {
        var w = _s.Outdoors;
        var p = w.Layout.PreTilled;
        var well = w.Buildings.Where(b => b.Kind == BuildingKind.Well).OrderBy(b => Math.Abs(b.X - p.X)).FirstOrDefault();
        if (well == null) return;
        // Open ground; weeds and tufts in the way are cleared.
        bool Free(int x, int y)
        {
            if (!w.InBounds(x, y) || w.BuildingAt(x, y) != null || w.CropAt(x, y) != null) return false;
            if (w.GroundAt(x, y) is not (Ground.Grass or Ground.Path or Ground.Sand or Ground.Tilled)) return false;
            var o = w.ObjectAt(x, y);
            return o.IsEmpty || !World.IsSolidObject(o) && o.Type != ObjType.Placed;
        }
        void Clear(int x, int y) => w.ObjectAt(x, y) = default;
        // The pump: the first free tile beside the well.
        (int X, int Y)? pump = null;
        for (int y = well.Y; y < well.Y + well.H && pump == null; y++)
            foreach (int x in new[] { well.X - 1, well.X + well.W })
                if (Free(x, y)) { pump = (x, y); break; }
        if (pump == null) return;
        var copper = (X: p.X + 1, Y: p.Y + 1);
        var iron = (X: p.X + 6, Y: p.Y + 1);
        foreach (var (cx, cy, r) in new[] { (copper.X, copper.Y, 1), (iron.X, iron.Y, 2) })
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (w.InBounds(x, y)) w.Crops[w.Idx(x, y)] = null;
                    if (Free(x, y)) { Clear(x, y); w.SetGround(x, y, Ground.Tilled); }
                }
        // The shortest way from the pump to the copper sprinkler, over open ground.
        var from = new Dictionary<(int, int), (int, int)>();
        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue(pump.Value);
        from[pump.Value] = pump.Value;
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            if (c == copper) break;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = (c.X + dx, c.Y + dy);
                if (from.ContainsKey(n) || !(n == copper || Free(n.Item1, n.Item2))) continue;
                from[n] = c;
                queue.Enqueue(n);
            }
        }
        if (!from.ContainsKey(copper)) return;
        void Lay(int x, int y, string id)
        {
            w.Crops[w.Idx(x, y)] = null;
            w.ObjectAt(x, y) = WorldObject.Placed(id);
        }
        for (var c = from[copper]; c != pump.Value; c = from[c]) Lay(c.Item1, c.Item2, Irrigation.Pipe);
        w.ObjectAt(pump.Value.X, pump.Value.Y) = WorldObject.Placed(Irrigation.Pump);
        w.ObjectAt(copper.X, copper.Y) = WorldObject.Placed(Irrigation.Sprinkler);
        for (int x = copper.X + 1; x < iron.X; x++) Lay(x, copper.Y, Irrigation.Pipe);
        w.ObjectAt(iron.X, iron.Y) = WorldObject.Placed(Irrigation.IronSprinkler);
        Irrigation.Refresh(w);
        // Crops in the wet soil.
        var seeds = CropDb.All.Where(c => c.GrowsIn(_s.Clock.Season)).ToList();
        int k = 0;
        foreach (var (cx, cy, r) in new[] { (copper.X, copper.Y, 1), (iron.X, iron.Y, 2) })
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (w.GroundAt(x, y) == Ground.Tilled && w.IsClear(x, y) && seeds.Count > 0)
                        w.Crops[w.Idx(x, y)] = new Crop(seeds[k++ % seeds.Count].Id) { Stage = 1 + k % 3 };
        Irrigation.WaterSoil(w);
        _player.PlaceAt(copper.X + 2, copper.Y + 3);
        SnapCamera();
    }
}
