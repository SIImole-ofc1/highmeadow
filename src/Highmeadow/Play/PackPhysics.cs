using Highmeadow.Art;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// The weight of the rucksack. It's swung up, turning to face us, hangs in the air for a moment, comes down on its foot
/// and gives a little under its own weight. Its flap is a piece of heavy cloth: two hands take it by the buckles and lift
/// its lower edge, and the rest follows as it will, folds over the top and settles behind. Whatever hangs from the pack
/// or stands in its pockets is moved by all this, and by nothing else. A chest's lid is thrown back and bounces.
/// Everything is in the view's pixels (the pack, 60 cm high, is 270 of them): x from the pack's middle, y down from the
/// top of its opening, z towards us.
/// </summary>
sealed class PackPhysics
{
    /// <summary>How fast things fall, in pixels a second every second.</summary>
    public const float G = 4600;
    const float Step = 1 / 240f, Hop = 9, Apex = 0.145f;
    /// <summary>When the pack comes down, its buckles are undone, and the hands let go of the flap, in seconds from the start.</summary>
    public static readonly float Landing = Apex + MathF.Sqrt(2 * Hop / G);
    public static readonly float Unbuckled = Landing + 0.045f;
    public const float Lifting = 0.26f;
    /// <summary>Sent away: how long the flap takes to come down over it, and when it's gone.</summary>
    public const float Covering = 0.20f, Gone = 0.45f;

    readonly bool _chest;
    readonly Random _rng = new();
    float _left, _t, _way, _yaw0;
    bool _landed, _leaving, _undone;

    /// <summary>Seconds since it was sent for, or sent away.</summary>
    public float T => _t;
    public bool Leaving => _leaving;
    /// <summary>How far below its place it is, and how it's turned: about the upright, sideways, and leaning back; and how much it's pressed together.</summary>
    public float Below { get; private set; }
    public float Yaw { get; private set; }
    public float Roll { get; private set; }
    public float Pitch { get; private set; }
    public float Squash { get; private set; }
    float _vBelow, _vYaw, _vRoll, _vPitch, _vSquash;

    /// <summary>The flap has begun to lift: from here on what's inside may be seen.</summary>
    public bool Showing => _chest || _undone;
    /// <summary>The flap (or the lid) is shut over it again.</summary>
    public bool Shut => _leaving && (_t >= Covering || !_undone);
    /// <summary>It faces us squarely, just as it was painted (though perhaps not at its place yet).</summary>
    public bool Flat => Yaw == 0 && Roll == 0 && Pitch == 0 && Squash == 0;
    /// <summary>How far the flap has been thrown over, 0 to 1: its hinge gives a little as it goes.</summary>
    public float Thrown => _leaving ? 1 - Math.Clamp(_t / Covering, 0, 1) : Math.Clamp((_t - Unbuckled) / Lifting, 0, 1);

    public PackPhysics(bool chest, float way)
    {
        _chest = chest;
        _way = way;
        Below = way;
        _yaw0 = chest ? 0 : _rng.Next(2) == 0 ? 0.62f : -0.62f;
        Yaw = _yaw0;
        Roll = chest ? 0 : -MathF.Sign(_yaw0) * 0.12f;
        Pitch = chest ? 0 : -0.24f;
        if (!chest) Flap = new Sheet();
        Lantern = new Bob(new Vector2(-Rucksack.W / 2f - Rucksack.Side + 24.5f, 137), 17);
        Rope = new Bob(new Vector2(Rucksack.W / 2f + 22, 142), 30);
        Begin();
    }

    void Begin()
    {
        foreach (var b in new[] { Lantern, Rope }) b.Hang(Place(b.Hook));
        _wasLeft = _wasRight = Place(new Vector2(0, 100));
    }

    /// <summary>Everything as it is after a long while: for a picture of it at rest.</summary>
    public void Settle()
    {
        for (int i = 0; i < 60 * 4; i++) Update(1 / 60f);
    }

    /// <summary>It's put away: the flap comes down over it, and it's swung out of sight.</summary>
    public void Leave(float way)
    {
        _leaving = true;
        _way = way;
        _t = _undone ? 0 : Covering;
        Flap?.Grab();
    }

    /// <summary>A knock from the side, as when a page is turned: only what hangs from it cares.</summary>
    public void Nudge(float x)
    {
        Lantern.Push(new Vector2(x, 0));
        Rope.Push(new Vector2(x * 0.7f, 0));
        _vLeft += x * 0.010f;
        _vRight += x * 0.010f;
    }

    public void Update(float dt)
    {
        _left = Math.Min(_left + dt, 12 * Step);
        while (_left >= Step)
        {
            _left -= Step;
            Move(Step);
        }
    }

    /// <summary>A spring that lets itself be slowed down; it comes to rest for good when it hardly moves any more.</summary>
    internal static void Spring(ref float x, ref float v, float to, float stiff, float drag, float still, float h)
    {
        v += (-(x - to) * stiff - v * drag) * h;
        x += v * h;
        if (MathF.Abs(x - to) < still && MathF.Abs(v) < still * 30) (x, v) = (to, 0);
    }

    void Move(float h)
    {
        _t += h;
        float below = Below, yaw = Yaw, roll = Roll, pitch = Pitch, squash = Squash, was = Below;
        if (_leaving)
        {
            float t = _t - Covering;
            if (t > 0 || !_undone)
            {
                // Down out of sight, turning away as it's slung back over a shoulder.
                float k = Math.Clamp(t / (Gone - Covering), 0, 1);
                below = _way * k * k;
                yaw = -_yaw0 * 0.9f * k * k;
                roll = MathF.Sign(_yaw0) * 0.10f * k * k;
                squash = 0;
            }
        }
        else if (_t < Apex)
        {
            float k = 1 - _t / Apex;
            below = -Hop + (_way + Hop) * k * k * k;
        }
        else if (!_landed)
        {
            _vBelow += G * h;
            below += _vBelow * h;
            if (below >= 0)
            {
                Landed = true;
                if (_chest && _vBelow > 90)
                {
                    // A chest is hard: it knocks on the ground and hops.
                    (below, _vBelow) = (0, -_vBelow * 0.42f);
                    goto down;
                }
                // It comes down on its foot.
                _landed = true;
                if (!_chest)
                {
                    _vSquash = _vBelow * 0.0085f;
                    _vRoll -= MathF.Sign(roll == 0 ? 1 : roll) * 0.5f;
                }
                (below, _vBelow) = (0, 0);
            }
        down:;
        }
        if (!_leaving)
        {
            Spring(ref yaw, ref _vYaw, 0, 760, 34, 0.004f, h);
            Spring(ref roll, ref _vRoll, 0, 900, 30, 0.002f, h);
            Spring(ref pitch, ref _vPitch, 0, 640, 36, 0.003f, h);
            if (_landed) Spring(ref squash, ref _vSquash, 0, 1700, 22, 0.0018f, h);
            if (!_undone && _t >= Unbuckled) _undone = true;
        }
        (Below, Yaw, Roll, Pitch, Squash) = (below, yaw, roll, pitch, squash);
        float speed = (below - was) / h;

        Flap?.Move(h, _t, _leaving, _undone, speed - _speed);
        if (_chest) MoveLid(h);
        MoveHanging(h);
        MoveDust(h);
        _speed = speed;
    }

    float _speed;

    /// <summary>Set the moment it comes down (whoever makes the dust clears it).</summary>
    public bool Landed;

    /// <summary>Where a spot on the front of the pack is just now, from the place it stands in.</summary>
    public Vector2 Place(Vector2 p, float z = -35)
    {
        var q = Stand(new Vector3(p, z));
        return new Vector2(q.X, q.Y);
    }

    /// <summary>
    /// A spot of the pack, pressed, turned and moved as the pack is now. The third part is how much nearer it is than it
    /// would be with the pack at rest, so that at rest everything is seen just as it was painted.
    /// </summary>
    public Vector3 Stand(Vector3 p)
    {
        const float foot = Rucksack.H + 8, back = -Rucksack.Deep / 2f;
        float up = foot - p.Y, x = p.X, z = p.Z - back;
        if (Squash != 0)
        {
            // Pressed together it goes out at the sides, most of all at its belly.
            float belly = MathF.Sin(Math.Clamp(up / foot, 0, 1) * MathF.PI * 0.9f + 0.2f);
            x *= 1 + Squash * 0.75f * belly;
            up *= 1 - Squash;
        }
        if (Yaw != 0) (x, z) = (x * MathF.Cos(Yaw) + z * MathF.Sin(Yaw), -x * MathF.Sin(Yaw) + z * MathF.Cos(Yaw));
        if (Pitch != 0) (up, z) = (up * MathF.Cos(Pitch) - z * MathF.Sin(Pitch) * 0.5f, z + up * MathF.Sin(Pitch));
        if (Roll != 0) (x, up) = (x * MathF.Cos(Roll) + up * MathF.Sin(Roll), up * MathF.Cos(Roll) - x * MathF.Sin(Roll));
        return new Vector3(x, foot - up + Below, z + back - p.Z);
    }

    // ───────────────────────── What hangs from it, and what stands in its pockets ─────────────────────────

    /// <summary>Something heavy on a short string.</summary>
    public sealed class Bob
    {
        public readonly Vector2 Hook;
        readonly float _long;
        Vector2 _at, _was;
        public float Angle { get; private set; }

        public Bob(Vector2 hook, float length) => (Hook, _long) = (hook, length);

        public void Hang(Vector2 from) => _at = _was = from + new Vector2(0, _long);
        public void Push(Vector2 by) => _was -= by * Step;

        public void Move(Vector2 from, float h)
        {
            var go = (_at - _was) * (1 - 4.2f * h);
            _was = _at;
            _at += go + new Vector2(0, G * 0.55f * h * h);
            var d = _at - from;
            float len = d.Length();
            if (len < 0.01f) d = new Vector2(0, 1); else d /= len;
            // The pocket it hangs against keeps it from flying right out.
            if (d.Y < 0.82f)
            {
                d = new Vector2(MathF.CopySign(0.572f, d.X), 0.82f);
                _was = from + d * _long;
            }
            _at = from + d * _long;
            Angle = MathF.Atan2(-d.X, d.Y);
        }
    }

    public readonly Bob Lantern, Rope;
    /// <summary>How far the two side pockets lean out, and how far the maps and the flask have jumped out of them.</summary>
    public float LeftLean, RightLean, MapsUp, FlaskUp;
    float _vLeft, _vRight, _vMaps, _vFlask;
    Vector2 _wasLeft, _wasRight, _goLeft, _goRight;

    void MoveHanging(float h)
    {
        int down = _chest ? 24 : 0;
        Lantern.Move(Place(Lantern.Hook + new Vector2(0, down)), h);
        Rope.Move(Place(Rope.Hook + new Vector2(0, down)), h);
        // The pockets are sewn on by their inner edge: when the pack is stopped, they'd go on.
        Vector2 left = Place(new Vector2(-Rucksack.W / 2f - 20, 170)), right = Place(new Vector2(Rucksack.W / 2f + 20, 170));
        Vector2 goL = (left - _wasLeft) / h, goR = (right - _wasRight) / h, jerkL = goL - _goLeft, jerkR = goR - _goRight;
        if (_t > 3 * h && !(_leaving && _t > Covering && _t < Covering + 3 * h))
        {
            _vLeft += Math.Clamp(jerkL.Y * 0.0036f, -0.5f, 0.5f);
            _vRight -= Math.Clamp(jerkR.Y * 0.0036f, -0.5f, 0.5f);
            // What stands in them only leaves the bottom when that falls away under it faster than it falls itself.
            Jump(ref MapsUp, ref _vMaps, jerkL.Y, h);
            Jump(ref FlaskUp, ref _vFlask, jerkR.Y, h);
        }
        (_wasLeft, _wasRight, _goLeft, _goRight) = (left, right, goL, goR);
        Spring(ref LeftLean, ref _vLeft, 0, 700, 13, 0.0025f, h);
        Spring(ref RightLean, ref _vRight, 0, 640, 13, 0.0025f, h);
        LeftLean = Math.Clamp(LeftLean, -0.03f, 0.055f);
        RightLean = Math.Clamp(RightLean, -0.055f, 0.03f);
    }

    static void Jump(ref float up, ref float v, float jerk, float h)
    {
        v += Math.Min(jerk * 0.16f, 260);     // up is positive: the pocket stops, it goes on
        v -= G * 0.6f * h;
        up += v * h;
        if (up <= 0) (up, v) = (0, v < -60 ? -v * 0.28f : 0);
        if (up > 15) (up, v) = (15, Math.Min(v, 0));
    }

    // ───────────────────────── The flap ─────────────────────────

    public readonly Sheet? Flap;

    /// <summary>
    /// The flap: a net of points with threads between them that hardly stretch and don't like to be bent, held along its
    /// upper edge. It can't go through the pack, nor through the blanket on top of it.
    /// </summary>
    public sealed class Sheet
    {
        public const int Cols = 13, Rows = 15;
        public const float Dx = Rucksack.FlapW / (Cols - 1f), Dy = Rucksack.FlapTall / (Rows - 1f);
        const float Front = 1;
        /// <summary>The rows the hands hold it by: where the buckles are.</summary>
        const int Held = 12;
        static readonly float Shear = MathF.Sqrt(Dx * Dx + Dy * Dy);

        public readonly Vector3[] P = new Vector3[Cols * Rows];
        readonly Vector3[] _v = new Vector3[Cols * Rows], _was = new Vector3[Cols * Rows];
        float _asleep, _from, _far;
        bool _let;

        /// <summary>It has come to rest where it was thrown.</summary>
        public bool AtRest { get; private set; }

        public Sheet()
        {
            for (int i = 0; i < Rows; i++)
                for (int j = 0; j < Cols; j++) P[i * Cols + j] = new Vector3(-Rucksack.FlapW / 2f + j * Dx, i * Dy, Front);
        }

        /// <summary>Taken hold of again, wherever it is.</summary>
        public void Grab()
        {
            AtRest = false;
            _asleep = 0;
            var p = P[Held * Cols + Cols / 2];
            // Its place as an angle about the hinge: 0 straight down in front, a quarter turn towards us, a half straight up, and on over the back.
            _from = MathF.Atan2(p.Z, p.Y);
            if (_from < 0) _from += MathF.Tau;
            _far = new Vector2(p.Y, p.Z).Length();
        }

        public void Move(float h, float t, bool leaving, bool undone, float jerk)
        {
            if (AtRest || !undone && !leaving && MathF.Abs(jerk) < 0.01f && t > 9) return;
            float pull = -1, angle = 0, far = 0;
            if (leaving)
            {
                float k = Math.Clamp(t / (Covering * 0.92f), 0, 1), e = k * k * (3 - 2 * k);
                pull = 1;
                angle = _from * (1 - e);
                far = MathHelper.Lerp(_far, Held * Dy, e) - 70 * MathF.Sin(e * MathF.PI) * (_from > 1 ? 1 : 0);
            }
            else if (!undone)
            {
                // Buckled down at the foot.
                pull = 1;
                far = Held * Dy;
            }
            else if (t < Unbuckled + Lifting)
            {
                // Lifted by the buckles, out towards us, up, and thrown over the top.
                float k = (t - Unbuckled) / Lifting * 0.86f, e = k * k * (3 - 2 * k) / 0.947f;
                pull = 1;
                angle = e * 3.42f;
                far = Held * Dy - 62 * MathF.Sin(Math.Min(1, e * 1.15f) * MathF.PI * 0.62f);
            }
            else if (!_let) _let = true;
            float since = t - Unbuckled - Lifting;
            bool free = _let && !leaving;
            float drag = free && since > 0.35f ? 7f : 1.4f;
            for (int n = Cols; n < P.Length; n++)
            {
                _was[n] = P[n];
                _v[n].Y += G * h;
                // The pack is stopped or jerked, the cloth goes on.
                if (!undone && !leaving) _v[n].Z += Math.Abs(jerk) * 0.05f * (n / Cols) / Rows;
                _v[n] *= 1 - drag * h;
                P[n] += _v[n] * h;
            }
            var hold = pull > 0 ? new Vector2(far * MathF.Cos(angle), Math.Max(Front, far * MathF.Sin(angle) * 0.82f + Front)) : default;
            if (pull > 0 && angle > MathF.PI) hold.Y = far * MathF.Sin(angle) * 0.82f;
            for (int k = 0; k < 5; k++)
            {
                for (int i = 0; i < Rows; i++)
                    for (int j = 0; j < Cols; j++)
                    {
                        int n = i * Cols + j;
                        if (j + 1 < Cols && i > 0) Keep(n, n + 1, Dx, 1);
                        if (i + 1 < Rows)
                        {
                            Keep(n, n + Cols, Dy, 1);
                            if (j + 1 < Cols) { Keep(n, n + Cols + 1, Shear, 0.5f); Keep(n + 1, n + Cols, Shear, 0.5f); }
                        }
                        // Canvas and leather don't fold sharply.
                        if (i + 2 < Rows) Unbend(n, n + 2 * Cols, 2 * Dy, i < 3 || i > 10 ? 0.34f : 0.16f);
                        if (j + 2 < Cols && i > 0) Unbend(n, n + 2, 2 * Dx, i > 11 ? 0.9f : 0.5f);
                    }
                if (pull > 0)
                    foreach (int j in Hands)
                    {
                        ref var p = ref P[Held * Cols + j];
                        p = new Vector3(-Rucksack.FlapW / 2f + j * Dx, hold.X, hold.Y);
                    }
                // Its first part is stiffened: thrown back, it stands up against the blanket and leans on it.
                if (free)
                {
                    float firm = Math.Clamp(since / 0.22f, 0, 1) * 0.30f;
                    for (int i = 1; i * Dy <= Rucksack.Fold + 1; i++)
                        for (int j = 0; j < Cols; j++)
                        {
                            ref var p = ref P[i * Cols + j];
                            float far1 = i * Dy;
                            p = Vector3.Lerp(p, new Vector3(-Rucksack.FlapW / 2f + j * Dx, -far1 * 0.965f, -far1 * 0.26f), firm);
                        }
                }
                for (int n = Cols; n < P.Length; n++) Out(ref P[n]);
            }
            float fastest = 0;
            for (int n = Cols; n < P.Length; n++)
            {
                _v[n] = (P[n] - _was[n]) / h;
                if (n / Cols * Dy <= Rucksack.Fold + 30) fastest = Math.Max(fastest, _v[n].LengthSquared());
            }
            if (free && since > 0.4f)
            {
                _asleep = fastest < 30 * 30 ? _asleep + h : 0;
                if (_asleep > 0.12f || since > 1.8f) AtRest = true;
            }
        }

        static readonly int[] Hands = { 1, 2, 3, 9, 10, 11 };

        void Keep(int a, int b, float rest, float k)
        {
            var d = P[b] - P[a];
            float len = d.Length();
            if (len < 0.001f) return;
            float wa = a < Cols ? 0 : 1, wb = b < Cols ? 0 : 1, w = wa + wb;
            if (w == 0) return;
            d *= (len - rest) / len * k / w;
            P[a] += d * wa;
            P[b] -= d * wb;
        }

        void Unbend(int a, int b, float rest, float k)
        {
            if ((P[b] - P[a]).LengthSquared() < rest * rest) Keep(a, b, rest, k);
        }

        /// <summary>Not through the pack, and not through the blanket.</summary>
        static void Out(ref Vector3 p)
        {
            if (p.Y > 0 && p.Z < Front && p.Z > -Rucksack.Deep)
            {
                float front = Front - p.Z, back = p.Z + Rucksack.Deep;
                if (front <= back && front < p.Y + 14) p.Z = Front;
                else if (p.Y < back) p.Y = 0;
                else p.Z = -Rucksack.Deep;
            }
            const float by = -17, bz = -44, r = 20;
            float dy = p.Y - by, dz = p.Z - bz, d2 = dy * dy + dz * dz;
            if (d2 >= r * r || d2 < 0.01f) return;
            float d = MathF.Sqrt(d2);
            p.Y = by + dy / d * r;
            p.Z = bz + dz / d * r;
        }
    }

    // ───────────────────────── The lid of a chest ─────────────────────────

    /// <summary>How far the lid is over, 0 shut to 1 thrown back.</summary>
    public float Lid { get; private set; }
    float _vLid;

    void MoveLid(float h)
    {
        if (_leaving)
        {
            float k = Math.Clamp(_t / Covering, 0, 1);
            Lid = Math.Min(Lid, 1 - k * k * k);
            return;
        }
        if (_t < Unbuckled) return;
        _vLid += (Lid < 0.35f ? 46 : 26) * h;
        Lid += _vLid * h;
        if (Lid < 1) return;
        // It strikes its chain and comes back a little.
        Lid = 1;
        _vLid = _vLid > 0.7f ? -_vLid * 0.30f : 0;
    }

    // ───────────────────────── Dust ─────────────────────────

    public struct Puff
    {
        public Vector2 At, Go;
        public float Age, Life, Size;
    }

    public readonly List<Puff> Dust = new();

    /// <summary>What the pack had on its foot, puffed out to the sides as it comes down.</summary>
    public void PuffUp()
    {
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, r = (float)_rng.NextDouble();
            Dust.Add(new Puff
            {
                At = new Vector2(side * (Rucksack.W / 2f - 60 * r), Rucksack.H + 7),
                Go = new Vector2(side * (50 + 170 * (1 - r)) * (0.6f + (float)_rng.NextDouble() * 0.6f), -20 - 60 * (float)_rng.NextDouble()),
                Life = 0.35f + 0.45f * (float)_rng.NextDouble(),
                Size = 7 + 11 * (float)_rng.NextDouble(),
            });
        }
    }

    void MoveDust(float h)
    {
        for (int i = Dust.Count - 1; i >= 0; i--)
        {
            var p = Dust[i];
            p.Age += h;
            if (p.Age >= p.Life) { Dust.RemoveAt(i); continue; }
            p.Go *= 1 - 5.5f * h;
            p.Go.Y -= 26 * h;
            p.At += p.Go * h;
            p.Size += 16 * h;
            Dust[i] = p;
        }
    }
}
