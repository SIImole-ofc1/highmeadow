using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Rings spreading over open water: round wading legs, where something lands with a splash,
/// under the raindrops, behind a paddling duck. Each ring is clipped to the water it is on.
/// </summary>
public sealed class Ripples
{
    struct Ring
    {
        public Vector2 Pos;
        public float Age, Life, Size, Strength;
    }

    const int Max = 180;
    readonly List<Ring> _rings = new();
    readonly Random _rng = new();
    float _rain;

    public int Count => _rings.Count;

    static readonly Color Bright = new(226, 244, 255), Dim = new(150, 200, 235);

    /// <param name="size">How wide the ring spreads, in pixels from its middle.</param>
    public void Add(Vector2 at, float size = 10, float life = 0.9f, float strength = 1)
    {
        if (_rings.Count >= Max) _rings.RemoveAt(0);
        _rings.Add(new Ring { Pos = at, Size = size, Life = life, Strength = strength });
    }

    /// <summary>A splash: two rings, one quick and one slow, for something landing in the water.</summary>
    public void Splash(Vector2 at, float size = 14)
    {
        Add(at, size, 0.8f, 1);
        Add(at, size * 1.6f, 1.4f, 0.6f);
    }

    public void Clear() => _rings.Clear();

    public void Update(float dt, World w, Rectangle view, bool raining, bool frozen)
    {
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var r = _rings[i];
            r.Age += dt;
            if (r.Age >= r.Life) _rings.RemoveAt(i);
            else _rings[i] = r;
        }
        if (w.IsInterior || frozen)
        {
            _rings.Clear();
            return;
        }
        if (!raining) return;
        // Raindrops on the water in view: a few dozen rings a second where there's water to hit.
        _rain += dt * 40;
        while (_rain >= 1)
        {
            _rain -= 1;
            var p = new Vector2(view.X + (float)_rng.NextDouble() * view.Width, view.Y + (float)_rng.NextDouble() * view.Height);
            int tx = (int)MathF.Floor(p.X / World.Tile), ty = (int)MathF.Floor(p.Y / World.Tile);
            if (OpenWater(w, tx, ty)) Add(p, 3 + (float)_rng.NextDouble() * 3, 0.5f, 0.75f);
        }
    }

    static bool OpenWater(World w, int tx, int ty) =>
        w.GroundAt(tx, ty) == Ground.Water && !w.HasBridge(tx, ty);

    public void Draw(SpriteBatch sb, World w, Vector2 cam)
    {
        foreach (var r in _rings)
        {
            float k = r.Age / r.Life;
            float grow = 1 - (1 - k) * (1 - k);
            float rx = r.Size * (0.2f + 0.8f * grow), ry = rx * 0.45f;
            float alpha = MathF.Pow(1 - k, 1.4f) * r.Strength;
            Ellipse(sb, w, cam, r.Pos, rx, ry, alpha);
            if (r.Size >= 10 && k < 0.7f) Ellipse(sb, w, cam, r.Pos, rx * 0.55f, ry * 0.55f, alpha * 0.55f);
        }
    }

    /// <summary>A ring of single pixels, bright on the far side where it catches the sky and dimmer near.</summary>
    static void Ellipse(SpriteBatch sb, World w, Vector2 cam, Vector2 at, float rx, float ry, float alpha)
    {
        if (alpha < 0.03f || rx < 1) return;
        int n = Math.Clamp((int)(rx * 1.7f), 8, 40);
        int lastX = int.MinValue, lastY = int.MinValue;
        for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n;
            float wx = at.X + MathF.Cos(a) * rx, wy = at.Y + MathF.Sin(a) * ry;
            int px = (int)MathF.Round(wx - cam.X), py = (int)MathF.Round(wy - cam.Y);
            if (px == lastX && py == lastY) continue;
            lastX = px;
            lastY = py;
            if (!OpenWater(w, (int)MathF.Floor(wx / World.Tile), (int)MathF.Floor(wy / World.Tile))) continue;
            var c = MathF.Sin(a) < 0 ? Bright : Dim;
            sb.Fill(px, py, 1, 1, c * alpha);
        }
    }
}
