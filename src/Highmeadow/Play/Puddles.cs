using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Rain puddles. While it rains the ground slowly gets wet and puddles gather in the dips (on
/// paths most of all, where the ground is packed hard), each a little wider the longer the rain
/// goes on; raindrops ring their surfaces, and they mirror a strip of grey sky. When the rain stops
/// they shrink away again. Where the puddles lie is fixed for each spot, so they come back in the
/// same places the next time it rains.
/// </summary>
public sealed class Puddles
{
    float _wet, _time;
    readonly List<(Vector2 At, float Age, float Size)> _rings = new();
    readonly Random _rng = new();

    /// <summary>How wet the ground is, 0 (dry) to 1 (puddles at their widest).</summary>
    public float Wetness => _wet;

    /// <summary>For screenshots: the ground soaked at once.</summary>
    public void Soak() => _wet = 1;

    public void Update(float dt, World w, bool raining, Vector2 cam)
    {
        _time += dt;
        // About forty seconds of rain to fill them, two minutes to dry.
        _wet = raining && !w.IsInterior ? Math.Min(1, _wet + dt / 40f) : Math.Max(0, _wet - dt / 120f);
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.Age += dt;
            if (r.Age > 0.6f) _rings.RemoveAt(i);
            else _rings[i] = r;
        }
        if (!raining || _wet < 0.15f || w.IsInterior) return;

        // Raindrops landing in the puddles on screen.
        int x0 = (int)MathF.Floor(cam.X / World.Tile), y0 = (int)MathF.Floor(cam.Y / World.Tile);
        int tw = HighmeadowGame.ViewW / World.Tile + 2, th = HighmeadowGame.ViewH / World.Tile + 2;
        int tries = (int)(dt * 140) + (_rng.NextDouble() < dt * 140 % 1 ? 1 : 0);
        for (int i = 0; i < tries && _rings.Count < 80; i++)
        {
            int tx = x0 + _rng.Next(tw), ty = y0 + _rng.Next(th);
            if (Shape(w, tx, ty) is not { } p) continue;
            float a = (float)(_rng.NextDouble() * Math.PI * 2), d = (float)_rng.NextDouble() * 0.6f;
            var at = p.Center + new Vector2(MathF.Cos(a) * p.Rx * d, MathF.Sin(a) * p.Ry * d) * Size;
            _rings.Add((at, 0, 2 + (float)_rng.NextDouble() * 2));
        }
    }

    /// <summary>How big the puddles are just now, 0 to 1.</summary>
    float Size => Math.Clamp((_wet - 0.1f) / 0.9f, 0, 1);

    /// <summary>The puddle that gathers on a tile in the rain, if one does: its middle and half-sizes in pixels.</summary>
    static (Vector2 Center, float Rx, float Ry)? Shape(World w, int tx, int ty)
    {
        if (!w.InBounds(tx, ty)) return null;
        var g = w.GroundAt(tx, ty);
        if (g is not (Ground.Grass or Ground.Path)) return null;
        if (w.ObjectAt(tx, ty).Type != ObjType.None || w.IsSolid(tx, ty)) return null;
        uint h = Hash(tx, ty);
        float chance = g == Ground.Path ? 0.22f : 0.06f;
        if ((h & 0xFFFF) / 65535f >= chance) return null;
        float ox = ((h >> 16) & 7) - 3.5f, oy = ((h >> 19) & 7) - 3.5f;
        float rx = 5 + ((h >> 22) & 3) * 1.2f, ry = 2.5f + ((h >> 24) & 1) + rx * 0.22f;
        return (new Vector2(tx * World.Tile + 8 + ox, ty * World.Tile + 9 + oy * 0.6f), rx, ry);
    }

    static uint Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return h ^ (h >> 16);
    }

    /// <summary>True when (x, y), in pixels, is in a puddle just now.</summary>
    public bool In(World w, Vector2 p)
    {
        float k = Size;
        if (k <= 0.2f || w.IsInterior) return false;
        int tx = (int)MathF.Floor(p.X / World.Tile), ty = (int)MathF.Floor(p.Y / World.Tile);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (Shape(w, tx + dx, ty + dy) is not { } s) continue;
                var d = (p - s.Center) / new Vector2(s.Rx * k + 1, s.Ry * k + 1);
                if (d.LengthSquared() <= 1) return true;
            }
        return false;
    }

    /// <summary>The puddles on screen, laid on the ground.</summary>
    public void Draw(SpriteBatch sb, World w, Vector2 cam, bool raining)
    {
        float k = Size;
        if (k <= 0 || w.IsInterior) return;
        int x0 = (int)MathF.Floor(cam.X / World.Tile) - 1, y0 = (int)MathF.Floor(cam.Y / World.Tile) - 1;
        int x1 = x0 + HighmeadowGame.ViewW / World.Tile + 3, y1 = y0 + HighmeadowGame.ViewH / World.Tile + 3;
        var deep = new Color(52, 74, 96);
        var sky = raining ? new Color(150, 170, 188) : new Color(170, 200, 228);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                if (Shape(w, tx, ty) is not { } p) continue;
                float rx = p.Rx * k, ry = p.Ry * k;
                if (rx < 1) continue;
                float cx = p.Center.X - cam.X, cy = p.Center.Y - cam.Y;
                int rows = (int)MathF.Ceiling(ry);
                // A darker rim of wet ground, the water, then a band of sky caught in it.
                for (int dy = -rows - 1; dy <= rows + 1; dy++)
                {
                    float f = 1 - (dy * dy) / ((ry + 1.2f) * (ry + 1.2f));
                    if (f <= 0) continue;
                    float half = (rx + 1.5f) * MathF.Sqrt(f);
                    sb.Fill(MathF.Round(cx - half), MathF.Round(cy + dy), MathF.Round(half * 2), 1, Color.Black * 0.10f);
                }
                for (int dy = -rows; dy <= rows; dy++)
                {
                    float f = 1 - (dy * dy) / (ry * ry);
                    if (f <= 0) continue;
                    float half = rx * MathF.Sqrt(f);
                    float shade = (dy + ry) / (2 * ry);
                    var c = Color.Lerp(sky, deep, 0.15f + 0.6f * shade * shade);
                    sb.Fill(MathF.Round(cx - half), MathF.Round(cy + dy), MathF.Round(half * 2), 1, c * 0.78f);
                }
                // A glint of light on the far edge, shimmering a little.
                float glint = 0.5f + 0.5f * MathF.Sin(_time * 1.7f + tx * 1.3f + ty);
                sb.Fill(MathF.Round(cx - rx * 0.5f), MathF.Round(cy - ry + 1), MathF.Max(1, MathF.Round(rx * 0.6f)), 1, Color.White * (0.25f + 0.25f * glint));
            }
        foreach (var r in _rings)
        {
            float t = r.Age / 0.6f, size = r.Size * (0.4f + t * 1.6f);
            var c = new Color(210, 228, 240) * (0.75f * (1 - t));
            float x = r.At.X - cam.X, y = r.At.Y - cam.Y;
            int sx = (int)MathF.Round(size), sy = Math.Max(1, (int)MathF.Round(size * 0.45f));
            sb.Fill(MathF.Round(x - sx), MathF.Round(y), 1, 1, c);
            sb.Fill(MathF.Round(x + sx), MathF.Round(y), 1, 1, c);
            sb.Fill(MathF.Round(x - sx / 2f), MathF.Round(y - sy), MathF.Max(1, sx), 1, c);
            sb.Fill(MathF.Round(x - sx / 2f), MathF.Round(y + sy), MathF.Max(1, sx), 1, c);
        }
    }
}
