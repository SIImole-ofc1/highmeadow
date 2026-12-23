using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Scenes;

/// <summary>
/// What a new level does to the ground: flowers (or berries, or what the snow lets grow) spring up in a ring round the
/// farmer, grow, and come along wherever they go until they wither; and leaves whirl up round them. Friends see it round whoever has got a level; they're told by one bit of
/// their state (<see cref="Core.Net.PlayerState.Extra"/>).
/// </summary>
public sealed partial class PlayScene
{
    sealed class FlowerRing
    {
        public required World World;
        /// <summary>The one it's for: the flowers and the leaves go wherever they go.</summary>
        public required Player Of;
        public Vector2 At;
        public float T;
        public bool Big;
        public int Season;
        /// <summary>From the back to the front: how far round, how far out, which plant, how high, and when it comes up.</summary>
        public required (float Angle, float Far, int Kind, int High, float When)[] Plants;
        /// <summary>Where each of them is by now, how fast it's going, how far on it is in its hopping, and how much of it is to be seen (not in walls, nor in water).</summary>
        public required (Vector2 Foot, Vector2 Going, float Hop, float There)[] Now;
        /// <summary>What springs up where the farmer has been: where, when and which.</summary>
        public readonly List<(Vector2 At, float T, int Kind)> Trail = new();
        public Vector2 Last;
    }

    const float RingStands = 6.4f, TrailStands = 1.5f;
    const byte GrewBit = 32;
    readonly List<FlowerRing> _rings = new();
    /// <summary>For so long the friends are still told of it.</summary>
    float _grewT;

    /// <summary>The farmer has got a level: the ground answers.</summary>
    void SpringUp(bool big)
    {
        Ring(_player, big);
        _grewT = 1.5f;
    }

    void Ring(Player who, bool big)
    {
        var rng = new Random();
        int n = big ? 26 : 17;
        var plants = new List<(float Angle, float Far, int Kind, int High, float When)>();
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f * (float)rng.NextDouble()) / n * MathF.Tau, far = (big && i % 2 == 1 ? 33 : 23) + 5 * ((float)rng.NextDouble() - 0.5f);
            plants.Add((a, far, rng.Next(3), 2 + rng.Next(5), 0.04f + 0.45f * i / n + 0.05f * (float)rng.NextDouble()));
        }
        var ring = plants.OrderBy(p => MathF.Sin(p.Angle)).ToArray();
        _rings.Add(new FlowerRing
        {
            World = _s.World, Of = who, At = who.Pos, Last = who.Pos, Big = big, Season = (int)_s.Clock.Season, Plants = ring,
            Now = ring.Select(p => (PlaceOf(who, p.Angle, p.Far), Vector2.Zero, (float)rng.NextDouble() * 6, RoomFor(who, PlaceOf(who, p.Angle, p.Far)) ? 1f : 0f)).ToArray(),
        });
        LevelUpShow.GetReady();
    }

    static Vector2 PlaceOf(Player who, float angle, float far) => who.Pos + new Vector2(MathF.Cos(angle) * far, MathF.Sin(angle) * far * 0.58f);

    /// <summary>Whether a flower can stand there: not in walls, nor in water.</summary>
    bool RoomFor(Player who, Vector2 at)
    {
        var t = TileAt(at);
        return !who.Swimming && !_s.World.IsSolid(t.X, t.Y) && _s.World.GroundAt(t.X, t.Y) != Ground.Water;
    }

    void UpdateGrowth(float dt)
    {
        _grewT = Math.Max(0, _grewT - dt);
        for (int i = _rings.Count - 1; i >= 0; i--)
            if ((_rings[i].T += dt) > RingStands + 1.2f || _rings[i].World != _s.World) _rings.RemoveAt(i);
            else Follow(_rings[i], dt);
    }

    /// <summary>The flowers come along: each hurries after its place in the ring, a little behind, hopping as it goes.</summary>
    void Follow(FlowerRing r, float dt)
    {
        if (dt <= 0) return;
        bool far = Vector2.DistanceSquared(r.Last, r.Of.Pos) > 90 * 90;   // (carried off somewhere: they're simply there, too)
        for (int i = 0; i < r.Plants.Length; i++)
        {
            var p = r.Plants[i];
            var (foot, _, hop, there) = r.Now[i];
            var to = PlaceOf(r.Of, p.Angle, p.Far);
            var next = far ? to : Vector2.Lerp(foot, to, 1 - MathF.Exp(-(7.5f + i * 5 % 4) * dt));
            var going = far ? Vector2.Zero : (next - foot) / dt;
            float fast = going.Length();
            // (It lands before it stands still.)
            hop = fast > 9 ? hop + dt * (9 + fast * 0.07f) : MathF.Ceiling(hop / MathF.PI) * MathF.PI is var down && down - hop > 0.01f ? Math.Min(down, hop + dt * 11) : hop;
            there = Math.Clamp(there + (RoomFor(r.Of, next) ? dt : -dt) / 0.16f, 0, 1);
            r.Now[i] = (next, going, hop, there);
        }
        for (int i = r.Trail.Count - 1; i >= 0; i--) if (r.T - r.Trail[i].T > TrailStands) r.Trail.RemoveAt(i);
        if (Vector2.DistanceSquared(r.Last, r.Of.Pos) < 13 * 13) return;
        // Small ones stay behind for a moment where the farmer has been.
        var side = r.Of.Pos - r.Last;
        side = new Vector2(-side.Y, side.X) / Math.Max(1, side.Length()) * (r.Trail.Count % 2 == 0 ? 5 : -5);
        if (!far && r.T < RingStands && RoomFor(r.Of, r.Last + side)) r.Trail.Add((r.Last + side, r.T, _rng.Next(3)));
        r.Last = r.Of.Pos;
    }

    /// <summary>On the ground, under everybody: the plants, the ring of light that runs out, and the leaves behind the farmer.</summary>
    void DrawGrowthGround(SpriteBatch sb, Vector2 cam)
    {
        foreach (var r in _rings)
        {
            var at = r.At - cam;
            float run = r.T / 0.55f;
            if (run < 1)
            {
                float far = 5 + (r.Big ? 62 : 44) * (1 - (1 - run) * (1 - run));
                int dots = (int)(far * 3.2f);
                for (int i = 0; i < dots; i++)
                {
                    float a = i * MathF.Tau / dots;
                    sb.Fill(MathF.Round(at.X + MathF.Cos(a) * far), MathF.Round(at.Y + MathF.Sin(a) * far * 0.58f), 2, 1, (i % 3 == 0 ? Hex(0xFFFBE0) : Hex(0xFFD86A)) * (0.85f * (1 - run)));
                }
            }
            Whirl(sb, r, cam, back: true);
            if (LevelUpShow.LeavesOf(r.Season).Tex is not { } leaves || LevelUpShow.BloomsOf(r.Season).Tex is not { } blooms) continue;
            var stem = r.Season switch { 2 => Hex(0x7A4A1E), 3 => Hex(0x1C4E3C), _ => Hex(0x2C6A2C) };
            foreach (var (where, when, kind) in r.Trail)
            {
                float age = r.T - when, up = Math.Min(age / 0.2f, (TrailStands - age) / 0.4f);
                if (up <= 0) continue;
                var foot = where - cam;
                (foot.X, foot.Y) = (MathF.Round(foot.X), MathF.Round(foot.Y));
                LevelUpShow.Leaf(sb, leaves, foot, -1.9f + kind * 0.4f, kind, Math.Min(1, up) * 0.5f, Color.White);
                if (up > 0.5f) LevelUpShow.Bloom(sb, blooms, foot - new Vector2(0, 2), kind, Math.Min(1, up) * 0.6f, Color.White);
            }
            for (int i = 0; i < r.Plants.Length; i++)
            {
                var p = r.Plants[i];
                var (stands, going, hop, there) = r.Now[i];
                float fade = (r.T - RingStands - p.When) / 0.35f, up = Math.Min(Math.Min((r.T - p.When) / 0.26f, 1 - fade), there);
                if (up <= 0) continue;
                var foot = stands - cam;
                (foot.X, foot.Y) = (MathF.Round(foot.X), MathF.Round(foot.Y));
                sb.Fill(foot.X - 3, foot.Y, 7, 1, Color.Black * (0.20f * Math.Min(1, up)));
                foot.Y -= MathF.Round(MathF.Abs(MathF.Sin(hop)) * 3.4f);
                // They grow as long as they're there, lean back when they hurry, and nod when they stand.
                int high = (int)MathF.Round((p.High + 3 * Math.Clamp((r.T - 0.8f) / 3.5f, 0, 1)) * Math.Min(1, up));
                float lean = Math.Clamp(-going.X / 26, -4, 4), nod = MathF.Sin(r.T * 2.3f + i) * 0.6f;
                LevelUpShow.Leaf(sb, leaves, foot, -2.45f + lean * 0.06f, p.Kind, up * 0.62f, Color.White);
                LevelUpShow.Leaf(sb, leaves, foot, -0.70f + lean * 0.06f, (p.Kind + 1) % 3, up * 0.62f, Color.White);
                for (int y = 0; y <= high; y++) sb.Fill(foot.X + MathF.Round(lean * y * y / Math.Max(1, high * high)), foot.Y - y - 1, 1, 1, stem);
                float open = Math.Min(Math.Min((r.T - p.When - 0.14f) / 0.32f, 1 - fade), there);
                if (open > 0) LevelUpShow.Bloom(sb, blooms, foot + new Vector2(MathF.Round(lean + nod), -high - 3), p.Kind, open, Color.White);
            }
        }
    }

    /// <summary>And the leaves in front of them.</summary>
    void DrawGrowthAir(SpriteBatch sb, Vector2 cam)
    {
        foreach (var r in _rings) Whirl(sb, r, cam, back: false);
    }

    static readonly uint[][] WhirlTints =
    {
        new uint[] { 0x9AD65A, 0x78C048, 0xF8B4CC, 0xFFFDF4 }, new uint[] { 0x4E9A3A, 0x8CC84A, 0xFFE25A, 0x6CB444 },
        new uint[] { 0xE0702A, 0xF0B43C, 0xB83A1E, 0xE8AC34 }, new uint[] { 0xFFFFFF, 0xDCEAF6, 0x4C906A, 0xFFFFFF },
    };

    void Whirl(SpriteBatch sb, FlowerRing r, Vector2 cam, bool back)
    {
        int n = r.Big ? 40 : 24;
        const float life = 1.35f;
        if (r.T > life + n * 0.022f) return;
        var at = r.Of.Pos - cam - new Vector2(0, 2);
        for (int i = 0; i < n; i++)
        {
            float u = (r.T - i * 0.022f) / life;
            if (u is <= 0 or >= 1) continue;
            float a = i * 2.4f + u * 8.5f, far = 8 + 10 * MathF.Sin(u * MathF.PI) + i % 3 * 2, deep = MathF.Sin(a);
            if ((deep < 0) != back) continue;
            var p = at + new Vector2(MathF.Cos(a) * far, deep * far * 0.36f - u * (34 + i % 5 * 5));
            float turn = MathF.Sin(u * 17 + i);
            var c = Hex(WhirlTints[r.Season & 3][i % 4]);
            if (turn < 0) c = c.Mul(0.78f);
            c *= Math.Min(1, (1 - u) * 3.5f);
            int across = Math.Max(1, (int)MathF.Round(MathF.Abs(turn) * 3));
            sb.Fill(MathF.Round(p.X), MathF.Round(p.Y), across, 2, c);
            sb.Fill(MathF.Round(p.X) + across, MathF.Round(p.Y) - 1, 1, 1, c);
        }
    }

    /// <summary>"levelup[:LEVEL[:SECONDS]]": a new level, this many seconds on.</summary>
    void DevLevelUp(string menu)
    {
        var part = menu.Split(':');
        NoticeBoard.Season = (int)_s.Clock.Season;
        int level = part.Length > 1 && int.TryParse(part[1], out int l) ? Math.Max(1, l) : 5;
        _s.Level = level - 1;
        _s.SkillPoints = Skills.PointsFor(level) + Achievements.GiftFor(level).Points;
        _s.Xp = 55;
        _hud.XpOrbs(12, new Vector2(HighmeadowGame.ViewW / 2, HighmeadowGame.ViewH / 2 - 20));
        _s.Level = _s.ShopLevel = _s.ShopGoal = level;
        _levelUp.Start(level, _s.SkillPoints);
        if (part.Length > 2 && float.TryParse(part[2], System.Globalization.CultureInfo.InvariantCulture, out float when)) _levelUp.Skip(when);
    }
}
