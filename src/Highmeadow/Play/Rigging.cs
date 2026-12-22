using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// Things of wood and paper that hang on ropes. Every piece is stiff, has its weight and turns about its middle; a rope
/// only pulls, once it's at its full length, and gives a little then. So what's let go falls, is caught, bounces and
/// swings until it hangs still; what hangs under it swings along, a little later.
/// It all goes in very small steps, each rope put right a little at a time (extended position-based dynamics).
/// </summary>
sealed class Rigging
{
    public const float Gravity = 1500, Step = 1 / 480f;

    public sealed class Piece
    {
        public Vector2 At, Go;
        /// <summary>How far it's turned, clockwise as it's seen, and how fast.</summary>
        public float Turn, Spin;
        public readonly float W, H;
        /// <summary>One over its weight, and over how hard it is to turn.</summary>
        internal readonly float Im, Ii;
        /// <summary>How much the air holds it, and how much hold the wind gets of it.</summary>
        public float Drag = 0.9f, Sail = 1;
        /// <summary>It's kept where it is: neither ropes nor its weight move it.</summary>
        public bool Held;
        internal Vector2 Was;
        internal float WasTurn;

        public Piece(float w, float h, float weight)
        {
            (W, H) = (w, h);
            Im = 1 / weight;
            Ii = 12 / (weight * (w * w + h * h));
        }

        /// <summary>Where a spot of it is (counted from its middle).</summary>
        public Vector2 Spot(Vector2 p)
        {
            float c = MathF.Cos(Turn), s = MathF.Sin(Turn);
            return At + new Vector2(p.X * c - p.Y * s, p.X * s + p.Y * c);
        }

        /// <summary>The other way round: which spot of it is there.</summary>
        public Vector2 Into(Vector2 p)
        {
            float c = MathF.Cos(Turn), s = MathF.Sin(Turn);
            var d = p - At;
            return new Vector2(d.X * c + d.Y * s, -d.X * s + d.Y * c);
        }

        /// <summary>A knock at a spot in space.</summary>
        public void Knock(Vector2 at, Vector2 push)
        {
            var r = at - At;
            Go += push * Im;
            Spin += (r.X * push.Y - r.Y * push.X) * Ii;
        }

        public void Put(Vector2 at, float turn = 0) => (At, Turn, Go, Spin) = (at, turn, Vector2.Zero, 0);
    }

    public sealed class Cord
    {
        /// <summary>What it hangs from: a piece, or if there's none, a fixed spot. And what hangs from it.</summary>
        public Piece? From;
        public required Piece To;
        /// <summary>Where it's tied, counted from the middle of each piece (or in space, if it hangs from nothing that moves).</summary>
        public Vector2 A, B;
        public float Length;
        /// <summary>How far it gives for so much weight on it.</summary>
        public float Give = 1.6e-4f;
        /// <summary>Not tied yet, or untied.</summary>
        public bool Off;
        /// <summary>How hard it was caught by it just now: the speed it stopped, or 0.</summary>
        public float Caught;
        internal bool Tight;

        public Vector2 Upper => From?.Spot(A) ?? A;
        public Vector2 Lower => To.Spot(B);
    }

    public readonly List<Piece> Pieces = new();
    public readonly List<Cord> Cords = new();
    /// <summary>How the wind pushes at a spot, in pixels a second every second.</summary>
    public Func<Vector2, float> Wind = _ => 0;
    float _left;

    public Piece Add(Piece p)
    {
        Pieces.Add(p);
        return p;
    }

    public Cord Tie(Piece? from, Vector2 a, Piece to, Vector2 b, float length)
    {
        var c = new Cord { From = from, A = a, To = to, B = b, Length = length };
        Cords.Add(c);
        return c;
    }

    public void Clear()
    {
        Pieces.Clear();
        Cords.Clear();
    }

    public void Update(float dt)
    {
        foreach (var c in Cords) c.Caught = 0;
        _left = Math.Min(_left + dt, 26 * Step);
        while (_left >= Step)
        {
            _left -= Step;
            Move(Step);
        }
    }

    void Move(float h)
    {
        foreach (var p in Pieces)
        {
            (p.Was, p.WasTurn) = (p.At, p.Turn);
            if (p.Held) continue;
            p.Go.Y += Gravity * h;
            p.Go.X += Wind(p.At) * p.Sail * h;
            p.Go *= 1 - p.Drag * h;
            p.Spin *= 1 - (p.Drag + 1.6f) * h;
            p.At += p.Go * h;
            p.Turn += p.Spin * h;
        }
        foreach (var c in Cords)
        {
            if (c.Off) { c.Tight = false; continue; }
            Vector2 a = c.Upper, b = c.Lower, d = b - a;
            float l = d.Length(), over = l - c.Length;
            if (over <= 0 || l < 0.001f) { c.Tight = false; continue; }
            var n = d / l;
            Piece? from = c.From is { Held: false } ? c.From : null;
            var to = c.To.Held ? null : c.To;
            float ra = from != null ? Cross(a - from.At, n) : 0, rb = to != null ? Cross(b - to.At, n) : 0;
            if (!c.Tight)
            {
                // It has just come to its end: how fast was that?
                var speed = (to != null ? to.Go + Side(b - to.At) * to.Spin : Vector2.Zero) - (from != null ? from.Go + Side(a - from.At) * from.Spin : Vector2.Zero);
                c.Caught = Math.Max(c.Caught, Vector2.Dot(speed, n));
                c.Tight = true;
            }
            float w = (from != null ? from.Im + ra * ra * from.Ii : 0) + (to != null ? to.Im + rb * rb * to.Ii : 0);
            if (w <= 0) continue;
            float pull = over / (w + c.Give / (h * h));
            if (from != null) { from.At += n * (pull * from.Im); from.Turn += ra * pull * from.Ii; }
            if (to != null) { to.At -= n * (pull * to.Im); to.Turn -= rb * pull * to.Ii; }
        }
        foreach (var p in Pieces)
        {
            if (p.Held) continue;
            p.Go = (p.At - p.Was) / h;
            p.Spin = (p.Turn - p.WasTurn) / h;
        }
        // Rope isn't rubber: some of the bounce is lost in it.
        foreach (var c in Cords)
        {
            if (!c.Tight) continue;
            Vector2 a = c.Upper, b = c.Lower, d = b - a;
            float l = d.Length();
            if (l < 0.001f) continue;
            var n = d / l;
            Piece? from = c.From is { Held: false } ? c.From : null;
            var to = c.To.Held ? null : c.To;
            var speed = (to != null ? to.Go + Side(b - to.At) * to.Spin : Vector2.Zero) - (from != null ? from.Go + Side(a - from.At) * from.Spin : Vector2.Zero);
            float along = Vector2.Dot(speed, n), ra = from != null ? Cross(a - from.At, n) : 0, rb = to != null ? Cross(b - to.At, n) : 0;
            float w = (from != null ? from.Im + ra * ra * from.Ii : 0) + (to != null ? to.Im + rb * rb * to.Ii : 0);
            if (w <= 0) continue;
            float stop = -along * MathF.Min(1, 16 * h) / w;
            if (from != null) { from.Go -= n * (stop * from.Im); from.Spin -= ra * stop * from.Ii; }
            if (to != null) { to.Go += n * (stop * to.Im); to.Spin += rb * stop * to.Ii; }
        }
    }

    static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    static Vector2 Side(Vector2 r) => new(-r.Y, r.X);
}
