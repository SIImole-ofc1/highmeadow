using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Footprints: each step in snow, sand, mud or freshly dug soil leaves a print, left and right foot
/// in turn, pointing the way the farmer was going. They fade away over half a minute (a minute in
/// snow), and belong to the place they were made in.
/// </summary>
public sealed class Footprints
{
    public enum Kind { Snow, Sand, Mud, Soil }

    struct Print
    {
        public Vector2 At;
        public bool Across;   // walking left or right: the print lies sideways
        public float Age, Life;
        public Kind Kind;
    }

    const int Max = 180;
    readonly List<Print> _prints = new();
    World? _world;
    bool _left;

    /// <summary>Leaves a print for a step at the feet, going the way vel points.</summary>
    public void Step(World w, Vector2 feet, Vector2 vel, Kind kind)
    {
        if (_world != w) { _prints.Clear(); _world = w; }
        if (vel.LengthSquared() < 1) return;
        var dir = Vector2.Normalize(vel);
        _left = !_left;
        // Side by side: the left foot a little to the left of the line of travel.
        var side = new Vector2(-dir.Y, dir.X) * (_left ? -1.5f : 1.5f);
        if (_prints.Count >= Max) _prints.RemoveAt(0);
        _prints.Add(new Print
        {
            At = feet + side + new Vector2(0, 1), Across = MathF.Abs(dir.X) > MathF.Abs(dir.Y),
            Life = kind == Kind.Snow ? 60 : 30, Kind = kind,
        });
    }

    public void Update(float dt)
    {
        for (int i = _prints.Count - 1; i >= 0; i--)
        {
            var p = _prints[i];
            p.Age += dt;
            if (p.Age >= p.Life) _prints.RemoveAt(i);
            else _prints[i] = p;
        }
    }

    static readonly Color SnowPrint = new(120, 140, 175), SandPrint = new(150, 118, 76), MudPrint = new(58, 42, 30), SoilPrint = new(52, 34, 22);

    public void Draw(SpriteBatch sb, World w, Vector2 cam)
    {
        if (_world != w) return;
        foreach (var p in _prints)
        {
            float fade = 1 - p.Age / p.Life;
            fade = MathF.Min(1, fade * 3); // holds, then fades over the last third
            var (c, a) = p.Kind switch
            {
                Kind.Snow => (SnowPrint, 0.55f),
                Kind.Sand => (SandPrint, 0.5f),
                Kind.Mud => (MudPrint, 0.4f),
                _ => (SoilPrint, 0.35f),
            };
            float x = MathF.Round(p.At.X - cam.X), y = MathF.Round(p.At.Y - cam.Y);
            // A heel and a sole: two little blocks along the line of travel.
            if (p.Across)
            {
                sb.Fill(x - 2, y - 1, 2, 2, c * (a * fade));
                sb.Fill(x + 1, y - 1, 1, 2, c * (a * 0.8f * fade));
            }
            else
            {
                sb.Fill(x - 1, y - 2, 2, 2, c * (a * fade));
                sb.Fill(x - 1, y + 1, 2, 1, c * (a * 0.8f * fade));
            }
        }
    }
}
