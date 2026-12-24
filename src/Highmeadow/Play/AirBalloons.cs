using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Play;

/// <summary>
/// Hot-air balloons in the background: they go by now and then between the ranges of mountains, some of them far off and
/// tiny, some nearer, and are never part of the valley itself. Whenever one sinks too far its burner is opened: then it
/// climbs, and by night it lights up from inside, and a little of the sky and the mountains with it. They only fly in
/// fine weather.
/// </summary>
public sealed class AirBalloons
{
    /// <summary>One of them. X is along the horizon (it moves with the mountains of its depth), High is how far above it.</summary>
    sealed class Balloon
    {
        public int Size, Kind;
        public float X, High, Go, Up, Climb, Phase, Burn, Firing, Rest, In = 1;
    }

    /// <summary>For each size, the nearest first: how fast it slides with the camera, how fast it flies, how high, and how much of the air is before it.</summary>
    static readonly (float Slide, float Fast, float Low, float High, float Air)[] Depths = { (0.34f, 9, 92, 138, 0.10f), (0.22f, 6.5f, 122, 176, 0.22f), (0.12f, 4.2f, 158, 212, 0.38f) };

    readonly List<Balloon> _all = new();
    readonly Random _rng = new();
    float _next = 4, _t, _away;

    float Next() => (float)_rng.NextDouble();

    /// <summary>How many there are; and for the self-play, how brightly the brightest of them shines.</summary>
    public int Count => _all.Count;
    public float Brightest => _all.Count == 0 ? 0 : _all.Max(b => b.Burn * b.In);

    /// <param name="fine">The weather is good enough to fly.</param>
    /// <param name="night">0 by day, 1 in the middle of the night.</param>
    /// <param name="sky">The sky is in view.</param>
    public void Update(float dt, bool fine, float night, bool sky, Vector2 cam)
    {
        _t += dt;
        int w = HighmeadowGame.ViewW;
        // Whoever comes to where the sky is after a while often doesn't have to wait for the next one.
        if (!sky) _away += dt;
        else
        {
            if (_away > 20 && Next() < 0.7f) _next = Math.Min(_next, 1 + 6 * Next());
            _away = 0;
        }
        if (fine && (_next -= dt) <= 0)
        {
            _next = 45 + 85 * Next();
            // One, or a few together that go the same way.
            int n = Next() < 0.22f ? 3 : Next() < 0.4f ? 2 : 1, way = Next() < 0.5f ? 1 : -1;
            for (int i = 0; i < n; i++) Add(cam, way, -0.10f - i * (0.10f + 0.10f * Next()), Next() < 0.4f ? 0 : Next() < 0.6f ? 1 : 2);
        }
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            var b = _all[i];
            Fly(b, dt, night);
            b.X += b.Go * dt;
            float x = b.X - cam.X * Depths[b.Size].Slide;
            // (One that's been left far behind is gone.)
            if (x < -w * 0.6f || x > w * 1.6f || b.In <= 0 && !fine) { _all.RemoveAt(i); continue; }
            b.In = Math.Clamp(b.In + (fine ? dt : -dt * 0.4f), 0, 1);
        }
    }

    void Add(Vector2 cam, int way, float from, int size, float? high = null, int? kind = null)
    {
        var d = Depths[size];
        int w = HighmeadowGame.ViewW;
        _all.Add(new Balloon
        {
            Size = size, Kind = kind ?? _rng.Next(Sprites.BalloonKinds), Phase = Next() * 6, Rest = 3 * Next(),
            X = cam.X * d.Slide + (way > 0 ? from : 1 - from) * w, High = MathHelper.Lerp(d.Low, d.High, high ?? Next()), Go = way * d.Fast * (0.85f + 0.3f * Next()),
        });
    }

    /// <summary>For screenshots and the self-play: some of each size, where the view is.</summary>
    public void Show(Vector2 cam, int kind = 0)
    {
        _all.Clear();
        for (int i = 0; i < 5; i++) Add(cam, 1, 0.16f + 0.17f * i, i switch { 0 => 1, 1 => 2, 2 => 0, 3 => 2, _ => 1 }, (i * 0.37f + 0.3f) % 1, (kind + i) % Sprites.BalloonKinds);
    }

    /// <summary>The burner, and what it does: it's opened when the balloon has sunk a little, and burns for a second or two.</summary>
    void Fly(Balloon b, float dt, float night)
    {
        b.Rest -= dt;
        if (b.Firing > 0) b.Firing -= dt;
        else if (b.Rest <= 0 && b.Up + b.Climb * 1.5f < 0) (b.Firing, b.Rest) = (1.1f + 1.1f * Next(), 3.4f + 2.4f * Next());
        // (By night a flame is left burning, so that the cloth glows all the time.)
        float low = 0.10f + 0.62f * night;
        b.Climb += ((b.Firing > 0 ? 9 : -2.6f) - b.Climb * 0.55f) * dt;
        b.Up += b.Climb * dt;
        b.Burn += ((b.Firing > 0 ? 1 + 0.3f * night : low) - b.Burn) * Math.Min(1, dt * (b.Firing > 0 ? 9 : 1.4f));
    }

    static Sprite Look(Balloon b) => Sprites.Balloons[b.Size][b.Kind];
    float Flicker(Balloon b) => b.In * b.Burn * (0.90f + 0.06f * MathF.Sin(_t * 17 + b.Phase) + 0.04f * MathF.Sin(_t * 41 + b.Phase * 3));

    Point Place(Balloon b, Vector2 cam, float horizon, float squash)
    {
        var s = Look(b);
        float up = b.Up * (b.Size == 0 ? 0.55f : b.Size == 1 ? 0.4f : 0.25f);
        return new((int)MathF.Round(b.X - cam.X * Depths[b.Size].Slide - s.Width / 2f), (int)MathF.Round(horizon - b.High * squash - up - s.Height / 2f));
    }

    /// <summary>The ones of one size: they come between the ranges of mountains, the smallest behind all but the farthest.</summary>
    public void Draw(SpriteBatch sb, Vector2 cam, int size, Lighting light, float horizon, float squash)
    {
        foreach (var b in _all)
        {
            if (b.Size != size) continue;
            var at = Place(b, cam, horizon, squash);
            sb.Draw(Look(b), at.ToVector2(), Color.Lerp(Color.White, light.SkyHorizon, Depths[size].Air) * b.In);
            if (b.Firing <= 0) continue;
            var f = at.ToVector2() + Sprites.BalloonFlame(size);
            int high = size == 0 ? 4 + (MathF.Sin(_t * 31) > 0 ? 1 : 0) : size == 1 ? 2 : 1;
            sb.Fill((int)f.X, (int)f.Y - high + 1, 1, high, Hex(0xFFE08A) * b.In);
            if (size == 0) { sb.Fill((int)f.X - 1, (int)f.Y - 1, 3, 2, Hex(0xFFA840) * b.In); sb.Fill((int)f.X, (int)f.Y - 1, 1, 2, Hex(0xFFF4C0) * b.In); }
        }
    }

    /// <summary>The next stretch of a column of the screen that no balloon is in front of, from a row on and up to another; null: none is left.</summary>
    public (int From, int To)? Clear(int x, int from, int to, Vector2 cam, float horizon, float squash)
    {
        bool moved = true;
        int end = to;
        while (moved)
        {
            moved = false;
            end = to;
            foreach (var b in _all)
            {
                var at = Place(b, cam, horizon, squash);
                var rows = Sprites.BalloonRows[b.Size];
                if (b.In < 0.5f || x < at.X || x >= at.X + rows.Length) continue;
                var (y0, y1) = (at.Y + rows[x - at.X].From, at.Y + rows[x - at.X].To);
                if (y1 <= from || y0 >= to || y0 == y1) continue;
                if (y0 <= from) { from = y1; moved = true; } else end = Math.Min(end, y0);
            }
        }
        return from < end ? (from, end) : null;
    }

    /// <summary>What they shine with by night: each of them in its own shape, and a little on the air round it.</summary>
    public void AddLights(Lights lights, Vector2 cam, float horizon, float squash)
    {
        if (horizon <= -10) return;
        foreach (var b in _all)
        {
            var at = Place(b, cam, horizon, squash).ToVector2();
            float k = Flicker(b);
            var s = Sprites.BalloonsLit[b.Size][b.Kind];
            lights.AddShape(at, s, new Rectangle(0, 0, s.Width, s.Height), Color.White * MathF.Min(1, k));
            lights.Add(at + new Vector2(s.Width / 2f, s.Height * 0.55f), b.Size switch { 0 => 74, 1 => 46, _ => 26 }, new Color(255, 176, 96) * (0.42f * k), 0.8f * k);
        }
    }
}
